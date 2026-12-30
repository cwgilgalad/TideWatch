using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tidewatch;

// Settings + opt-in API-key cache, persisted under %APPDATA%\Tidewatch.
// Saved keys are encrypted with Windows DPAPI for the current user (since v1.17.0); keys
// written before then are moved over the first time they are read. See Protect below.
public class Prefs
{
    public string Tickers { get; set; } = "AAPL, TSLA, NVDA, MSFT, GME, AMZN, F, PLTR, KO, XOM";
    public string Custom { get; set; } = "";
    public string Src { get; set; } = "demo";
    public double Thr { get; set; } = 6;
    public int Depth { get; set; } = 2;
    public string Universe { get; set; } = "dow30";
    public string Stage { get; set; } = "any";
    public string Sort { get; set; } = "signal";
    public bool[] Sig { get; set; } = { true, true, false };   // BUY, SELL, HOLD
    public bool[] Str { get; set; } = { true, true, true };    // strong, moderate, low
    public int StrV { get; set; }          // 2 = Str saved under the measured-evidence meaning (v1.16.0+)
    public double MinLiq { get; set; } = 250000;   // the liquidity filter, median dollar volume (v1.18.0+); 0 = any
    public bool NoJumps { get; set; }              // hide charts with a one-day jump (v1.18.0+)
    public string MomAgainst { get; set; } = "market";      // rank momentum against the US market, or "scan" (v1.25.0+)
    public bool[] Mom { get; set; } = { true, true, true, true };   // top fifth, middle, bottom fifth, no rank
    public bool LiveQuotes { get; set; }           // a live quote on each card after a scan (v1.22.0+)
    public string ExSym { get; set; } = "AAPL";
    public int Offset { get; set; }        // Discover resume cursor — survives restarts
    public int WinW { get; set; }
    public int WinH { get; set; }
    public bool WinMax { get; set; }
    public int RailW { get; set; }              // the settings rail's dragged width; 0 = never touched
    public bool RailHidden { get; set; }        // folded away with Ctrl+B

    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; set; }
}

// Per-provider request counts for the current local day. Free tiers are metered
// per calendar day, so a per-run counter (what the app used to keep) silently
// undercounts across a day of scanning — this survives restarts and rolls over
// at local midnight.
public class QuotaLog
{
    public string Date { get; set; } = "";
    public Dictionary<string, int> Counts { get; set; } = new();

    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; set; }
}

public static class Storage
{
    public static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tidewatch");
    static string PrefsPath => Path.Combine(Dir, "prefs.json");
    static string KeysPath => Path.Combine(Dir, "keys.json");
    static string QuotaPath => Path.Combine(Dir, "quota.json");
    static string ScansPath => Path.Combine(Dir, "scans.json");
    static string PennyPath => Path.Combine(Dir, "penny.json");
    static string MarketPath => Path.Combine(Dir, "market.json");
    static string CommonPath => Path.Combine(Dir, "common.json");

    static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    // ------------------------------------------------------------------
    // Durable writes. Every settings file goes out through WriteAtomic: a
    // temp file is fully written and flushed, then swapped into place with
    // File.Replace, which also leaves the previous good copy as a .bak. A
    // crash or a kill mid-write can therefore never leave a half-written
    // prefs.json behind — the old failure mode silently reset the watchlist
    // and every filter back to defaults.
    // ------------------------------------------------------------------
    static void WriteAtomic(string path, string text)
    {
        Directory.CreateDirectory(Dir);
        string tmp = path + ".tmp";
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var sw = new StreamWriter(fs, new UTF8Encoding(false)))
        {
            sw.Write(text);
            sw.Flush();
            fs.Flush(flushToDisk: true);
        }
        if (File.Exists(path)) File.Replace(tmp, path, path + ".bak", ignoreMetadataErrors: true);
        else File.Move(tmp, path);
    }

    // Read `path`, falling back to the .bak left by the last successful swap.
    static T? ReadJson<T>(string path) where T : class
    {
        foreach (string p in new[] { path, path + ".bak" })
        {
            try
            {
                if (File.Exists(p))
                {
                    var v = JsonSerializer.Deserialize<T>(File.ReadAllText(p));
                    if (v != null) return v;
                }
            }
            catch { /* corrupt — try the backup, then fall through to defaults */ }
        }
        return null;
    }

    // ------------------------------------------------------------------
    // Prefs — debounced so that typing in the watchlist box doesn't rewrite
    // the whole settings file on every keystroke (it used to).
    // ------------------------------------------------------------------

    const int DebounceMs = 900;
    static readonly object Gate = new();
    static System.Threading.Timer? _flushTimer;
    static string? _pendingPrefs;

    public static Prefs LoadPrefs() => ReadJson<Prefs>(PrefsPath) ?? new Prefs();

    // ---- the penny-stock universe (since v1.22.0): built from Massive at most once a day ----
    public sealed class PennyCache
    {
        public string Built { get; set; } = "";       // the local day it was built
        public string Session { get; set; } = "";     // the market session it lists
        public List<string> Tickers { get; set; } = new();
        public int Listed { get; set; }
    }
    public static PennyCache? LoadPenny() => ReadJson<PennyCache>(PennyPath);
    public static void SavePenny(PennyCache c)
    {
        try { WriteAtomic(PennyPath, JsonSerializer.Serialize(c, JsonOpts)); } catch { /* best-effort */ }
    }

    // ---- the market list momentum is ranked against (since v1.25.0) ----
    // market.json holds the 1,000 most-traded stocks' year for one session, rebuilt at most once a day;
    // common.json holds which tickers are common stock, kept for 30 days. Deleting either only costs the
    // next scan the requests that build it again.
    public sealed class MarketCache
    {
        public string Built { get; set; } = "";
        public string Session { get; set; } = "";
        public string Mid { get; set; } = "";
        public string Base { get; set; } = "";
        public string Tickers { get; set; } = "";              // comma-separated, best year first
        public double[] Ret { get; set; } = Array.Empty<double>();
        public double[] Last { get; set; } = Array.Empty<double>();
    }
    public sealed class CommonCache
    {
        public string Built { get; set; } = "";
        public string Tickers { get; set; } = "";
    }
    static readonly JsonSerializerOptions Compact = new();
    public static (string Built, Providers.MarketList List)? LoadMarket()
    {
        if (ReadJson<MarketCache>(MarketPath) is not { } c) return null;
        var t = (c.Tickers ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (t.Length == 0 || c.Ret?.Length != t.Length || c.Last?.Length != t.Length) return null;
        return (c.Built, new Providers.MarketList(c.Session, c.Mid, c.Base, t.Select((s, i) => new Providers.MarketRow(s, c.Ret[i], c.Last[i])).ToList()));
    }
    public static void SaveMarket(string built, Providers.MarketList m)
    {
        var c = new MarketCache
        {
            Built = built, Session = m.Session, Mid = m.Mid, Base = m.Base, Tickers = string.Join(",", m.Names.Select(r => r.Ticker)),
            Ret = m.Names.Select(r => r.Ret).ToArray(), Last = m.Names.Select(r => r.Last).ToArray(),
        };
        try { WriteAtomic(MarketPath, JsonSerializer.Serialize(c, Compact)); } catch { /* best-effort */ }
    }
    public static CommonCache? LoadCommon() => ReadJson<CommonCache>(CommonPath) is { Tickers.Length: > 0 } c ? c : null;
    public static void SaveCommon(CommonCache c)
    {
        try { WriteAtomic(CommonPath, JsonSerializer.Serialize(c, Compact)); } catch { /* best-effort */ }
    }

    // ---- the scan memory (since v1.20.0): each symbol's last call, per source and settings ----
    // Keyed by source, threshold, depth and symbol, so moving a slider or switching provider starts a
    // fresh comparison instead of flagging every card. Capped at the newest 2,000. Deleting
    // scans.json only forgets what the last scans said.
    static Dictionary<string, ScanRecord>? _scans;
    public static Dictionary<string, ScanRecord> LoadScans() =>
        _scans ??= ReadJson<Dictionary<string, ScanRecord>>(ScansPath) ?? new Dictionary<string, ScanRecord>();
    public static void SaveScans(Dictionary<string, ScanRecord> m)
    {
        if (m.Count > 2000)
            foreach (var k in m.OrderBy(kv => kv.Value.At ?? "", StringComparer.Ordinal).Take(m.Count - 2000).Select(kv => kv.Key).ToList())
                m.Remove(k);
        _scans = m;
        try { WriteAtomic(ScansPath, JsonSerializer.Serialize(m, JsonOpts)); } catch { /* best-effort */ }
    }

    /// <summary>Queue a prefs write. Serialization happens now (on the caller's
    /// thread, so the Prefs object is never read off-thread); the disk write is
    /// coalesced and happens up to ~1s later.</summary>
    public static void SavePrefs(Prefs p)
    {
        string json;
        try { json = JsonSerializer.Serialize(p, JsonOpts); }
        catch { return; }
        lock (Gate)
        {
            _pendingPrefs = json;
            _flushTimer ??= new System.Threading.Timer(_ => FlushPrefs(), null, Timeout.Infinite, Timeout.Infinite);
            _flushTimer.Change(DebounceMs, Timeout.Infinite);
        }
    }

    /// <summary>Write any queued prefs immediately. Called on shutdown.</summary>
    public static void FlushPrefs()
    {
        string? json;
        lock (Gate)
        {
            json = _pendingPrefs;
            _pendingPrefs = null;
            _flushTimer?.Change(Timeout.Infinite, Timeout.Infinite);
        }
        if (json == null) return;
        try { WriteAtomic(PrefsPath, json); } catch { /* best-effort */ }
    }

    // --- API keys (per provider, opt-in) ---

    const string Salt = "tw7";

    static string Obfuscate(string s)
    {
        var sb = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++) sb.Append((char)(s[i] ^ Salt[i % Salt.Length]));
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(sb.ToString()));
    }

    static string Deobfuscate(string b64)
    {
        try
        {
            string o = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
            var sb = new StringBuilder(o.Length);
            for (int i = 0; i < o.Length; i++) sb.Append((char)(o[i] ^ Salt[i % Salt.Length]));
            return sb.ToString();
        }
        catch { return ""; }
    }

    // Cached so the key file isn't re-read and re-parsed on every keystroke and
    // every SyncForgetBtn call; the app is the only writer.
    static Dictionary<string, string>? _keys;

    static Dictionary<string, string> LoadKeyFile() =>
        _keys ??= ReadJson<Dictionary<string, string>>(KeysPath) ?? new();

    static void SaveKeyFile(Dictionary<string, string> d)
    {
        try { WriteAtomic(KeysPath, JsonSerializer.Serialize(d, JsonOpts)); } catch { }
    }

    // Keys are encrypted with Windows DPAPI under the CURRENT USER (since v1.17.0). Until then they
    // were XOR-obfuscated with a constant salt for parity with the HTML app's localStorage — which
    // stops a glance, not a reader: anyone who could read keys.json could decode it. DPAPI ties the
    // ciphertext to this Windows account on this machine; another account, another machine, or a
    // copied file gets nothing. Entries written before carry no prefix and are decoded the old way
    // once, then re-saved under DPAPI, so an upgrade keeps every key the user had remembered.
    const string DpapiPrefix = "dpapi:";
    static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Tidewatch API key v1");

    static string Protect(string key) =>
        DpapiPrefix + Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(
            Encoding.UTF8.GetBytes(key), Entropy, System.Security.Cryptography.DataProtectionScope.CurrentUser));

    static string Unprotect(string stored)
    {
        try
        {
            return Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(
                Convert.FromBase64String(stored[DpapiPrefix.Length..]), Entropy,
                System.Security.Cryptography.DataProtectionScope.CurrentUser));
        }
        catch { return ""; }   // another user, another machine, or a damaged entry: no key, not a crash
    }

    public static string LoadKey(string src)
    {
        var d = LoadKeyFile();
        if (!d.TryGetValue(src, out var v)) return "";
        if (v.StartsWith(DpapiPrefix, StringComparison.Ordinal)) return Unprotect(v);
        string key = Deobfuscate(v);                       // written before v1.17.0
        if (key.Length > 0)
        {
            try { d[src] = Protect(key); SaveKeyFile(d); } catch { /* keep the old entry readable */ }
        }
        return key;
    }

    public static bool HasKey(string src) => LoadKeyFile().ContainsKey(src);

    public static void SaveKey(string src, string key)
    {
        var d = LoadKeyFile();
        // DPAPI output is randomized, so compare what is stored, not the ciphertext: no-op writes stay free.
        if (d.TryGetValue(src, out var cur) && cur.StartsWith(DpapiPrefix, StringComparison.Ordinal) && Unprotect(cur) == key) return;
        d[src] = Protect(key);
        SaveKeyFile(d);
    }

    public static void ClearKey(string src)
    {
        var d = LoadKeyFile();
        if (d.Remove(src)) SaveKeyFile(d);
    }

    // ------------------------------------------------------------------
    // Daily quota ledger
    // ------------------------------------------------------------------

    static QuotaLog? _quota;

    static string TodayKey() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    static QuotaLog Quota()
    {
        _quota ??= ReadJson<QuotaLog>(QuotaPath) ?? new QuotaLog();
        if (_quota.Date != TodayKey())        // rolled over local midnight
        {
            _quota.Date = TodayKey();
            _quota.Counts.Clear();
        }
        return _quota;
    }

    /// <summary>Requests already spent against <paramref name="src"/> today.</summary>
    public static int QuotaUsedToday(string src) =>
        Quota().Counts.TryGetValue(src, out var n) ? n : 0;

    /// <summary>Record <paramref name="n"/> requests against a provider's daily budget.</summary>
    public static void AddQuota(string src, int n)
    {
        if (n <= 0 || src == "demo") return;
        var q = Quota();
        q.Counts[src] = (q.Counts.TryGetValue(src, out var cur) ? cur : 0) + n;
        try { WriteAtomic(QuotaPath, JsonSerializer.Serialize(q, JsonOpts)); } catch { }
    }

    /// <summary>Clear today's tally for one provider (after a plan upgrade, or a
    /// bad count from a run that errored out before spending anything).</summary>
    public static void ResetQuota(string src)
    {
        var q = Quota();
        if (q.Counts.Remove(src))
            try { WriteAtomic(QuotaPath, JsonSerializer.Serialize(q, JsonOpts)); } catch { }
    }
}
