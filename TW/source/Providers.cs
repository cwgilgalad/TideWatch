using System.Globalization;
using System.Text.Json;

namespace Tidewatch;

public record OhlcBar(string? Date, double O, double H, double L, double C, double V);

public class ProviderInfo
{
    public string Key = "", Label = "", Help = "";
    public int PaceMs;
    public int? PerMin;                  // null = unlimited
    public int? Daily;                   // null = unlimited
    public int Batch;
    public bool NeedsKey;
}

// Data providers, ported from the HTML app. Keys are sent only to the chosen
// provider over HTTPS; never anywhere else.
public static class Providers
{
    public static readonly ProviderInfo[] All = {
        new() { Key="demo", Label="Demo", PaceMs=0, PerMin=null, Daily=null, Batch=50, NeedsKey=false,
                Help="No key needed. Generates wave structures locally." },
        new() { Key="twelvedata", Label="Twelve Data", PaceMs=7500, PerMin=8, Daily=800, Batch=8, NeedsKey=true,
                Help="Free: 800 requests/day, 8/min. Best free choice for screening a universe." },
        new() { Key="massive", Label="Massive", PaceMs=12500, PerMin=5, Daily=null, Batch=5, NeedsKey=true,
                Help="Free Stocks Basic: 5 requests/min, no daily cap, end-of-day, 2 years, split-adjusted. A saved Massive key also builds the Penny stocks universe and the market list momentum is ranked against." },
        new() { Key="fmp", Label="Financial Modeling Prep", PaceMs=400, PerMin=null, Daily=250, Batch=25, NeedsKey=true,
                Help="Free: 250 requests/day, ~5 years of end-of-day US history. Good for mid-size screens." },
        new() { Key="alphavantage", Label="Alpha Vantage", PaceMs=12500, PerMin=5, Daily=25, Batch=5, NeedsKey=true,
                Help="Free: 25 requests/day, latest 100 sessions only, not split-adjusted (full history is premium). A short watchlist at most." },
        new() { Key="finnhub", Label="Finnhub", PaceMs=1100, PerMin=55, Daily=null, Batch=10, NeedsKey=true,
                Help="Historical candles now need a paid Finnhub plan — a free key gets 403 (only live quotes are free). Kept for paid keys; the self-check confirms yours." },
    };

    public static ProviderInfo Get(string key) => All.First(p => p.Key == key);

    static readonly HttpClient Http = BuildHttp();

    static HttpClient BuildHttp()
    {
        var h = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        // Some provider edges and corporate proxies reject header-less clients outright.
        h.DefaultRequestHeaders.UserAgent.ParseAdd($"Tidewatch/{AppInfo.AppVersion} (+desktop)");
        h.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return h;
    }

    // Free-tier terms, endpoints, and plan gating all drift over months. When a
    // request fails, say *why* in words the user can act on instead of a bare
    // "no data" — a revoked key, a plan downgrade, and a blown daily cap all
    // used to look identical from the UI.
    static string HttpMessage(int code, string? providerMsg)
    {
        string s = code switch
        {
            400 => "400 bad request — the provider rejected the symbol or date range",
            401 => "401 unauthorized — the API key was rejected (rotated, revoked, or mistyped)",
            403 => "403 forbidden — this endpoint isn't included in your plan (free tiers get restricted over time)",
            404 => "404 not found — unknown symbol, or the provider moved this endpoint",
            429 => "429 rate limited — too many requests, or the daily cap is spent",
            >= 500 => $"{code} provider server error — their side, try again later",
            _ => $"HTTP {code}",
        };
        return providerMsg is { Length: > 0 } ? $"{s} · {providerMsg}" : s;
    }

    static async Task<JsonDocument> GetJson(string url, CancellationToken ct)
    {
        HttpResponseMessage res;
        try { res = await Http.GetAsync(url, ct); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        { throw new Exception("timed out after 20s — the provider did not respond"); }
        catch (HttpRequestException ex)
        { throw new Exception($"network error — {ex.Message}"); }

        using (res)
        {
            string body = await res.Content.ReadAsStringAsync(ct);
            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(body); } catch { }
            if (!res.IsSuccessStatusCode)
            {
                string? m = doc != null && doc.RootElement.ValueKind == JsonValueKind.Object
                    ? FirstMsg(doc.RootElement, "message", "Error Message", "error", "Information", "Note", "detail")
                    : null;
                doc?.Dispose();
                throw new Exception(HttpMessage((int)res.StatusCode, m));
            }
            return doc ?? throw new Exception(
                $"HTTP {(int)res.StatusCode} but the body wasn't JSON — often a captive portal, proxy, or outage page");
        }
    }

    static string Enc(string s) => Uri.EscapeDataString(s);
    static string Today() => DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // keep only points within [from,to] (yyyy-MM-dd); date-less points survive
    static List<SeriesPoint> ClampByDate(List<SeriesPoint> series, string? from, string? to)
    {
        IEnumerable<SeriesPoint> s = series;
        if (!string.IsNullOrEmpty(from)) s = s.Where(p => p.Date == null || string.CompareOrdinal(p.Date, from) >= 0);
        if (!string.IsNullOrEmpty(to)) s = s.Where(p => p.Date == null || string.CompareOrdinal(p.Date, to) <= 0);
        return s.ToList();
    }

    static double Num(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Number => e.GetDouble(),
        JsonValueKind.String => double.TryParse(e.GetString(), CultureInfo.InvariantCulture, out var d) ? d : double.NaN,
        _ => double.NaN,
    };

    // A volume the tape checks can trust: a finite, non-negative share count, or NaN (never a guess).
    static double VolOk(double v) => double.IsFinite(v) && v >= 0 ? v : double.NaN;
    static double VolOf(JsonElement obj, string prop) => obj.TryGetProperty(prop, out var e) ? VolOk(Num(e)) : double.NaN;

    static List<SeriesPoint> ParseTDValues(JsonElement obj)
    {
        if (obj.ValueKind != JsonValueKind.Object ||
            (obj.TryGetProperty("status", out var st) && st.GetString() == "error") ||
            !obj.TryGetProperty("values", out var values))
        {
            string msg = obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty("message", out var m)
                ? m.GetString() ?? "no data" : "no data";
            throw new Exception(msg);
        }
        var rows = values.EnumerateArray().Reverse()
            .Select(v => new SeriesPoint(Num(v.GetProperty("close")), v.GetProperty("datetime").GetString(), VolOf(v, "volume")))
            .Where(r => double.IsFinite(r.Price)).ToList();
        return rows;
    }

    // Alpha Vantage made outputsize=full premium-only: on a free key it answers 200 with an
    // "Information" notice instead of data, so EVERY ranged request failed for every free user.
    // Try `full` once per session; on the premium notice remember it and serve `compact` (the
    // latest 100 sessions — all a free key can have) from then on. The HTML app charges that one
    // empty probe to the daily ledger; here the ledger lives on the UI thread and the provider runs
    // off it, so this one request per session goes uncounted rather than racing it.
    static bool? _avFullOk;      // null = untested this session · true = premium · false = free key

    static async Task<JsonDocument> AvDaily(string symbol, string key, bool wantFull, CancellationToken ct)
    {
        string Url(string size) =>
            $"https://www.alphavantage.co/query?function=TIME_SERIES_DAILY&symbol={Enc(symbol)}&outputsize={size}&apikey={Enc(key)}";
        if (wantFull && _avFullOk != false)
        {
            var j = await GetJson(Url("full"), ct);
            var root = j.RootElement;
            bool isObj = root.ValueKind == JsonValueKind.Object;   // TryGetProperty throws on anything else
            bool hasData = isObj && root.TryGetProperty("Time Series (Daily)", out _);
            bool premium = isObj && !hasData
                           && (FirstMsg(root, "Information") ?? "").Contains("premium", StringComparison.OrdinalIgnoreCase);
            if (!premium) { if (hasData) _avFullOk = true; return j; }
            j.Dispose();
            _avFullOk = false;
        }
        return await GetJson(Url("compact"), ct);
    }

    // FMP retired its /api/v3 routes: a key created after 2025-08-31 gets 403 "Legacy Endpoint" on
    // /api/v3/historical-price-full, so FMP had stopped working for every new user. /stable is the
    // documented replacement — split-adjusted daily bars as a flat, newest-first array, which
    // FmpHistorical already accepts. No `timeseries=N` there, so an unranged pull asks for the
    // last ~400 calendar days (≈260 sessions, what timeseries=260 returned).
    static string FmpUrl(string symbol, string key, string? from, string? to)
    {
        string? f = from ?? (to == null
            ? DateTime.Today.AddDays(-400).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null);
        return $"https://financialmodelingprep.com/stable/historical-price-eod/full?symbol={Enc(symbol)}" +
               (f != null ? $"&from={f}" : "") + (to != null ? $"&to={to}" : "") + $"&apikey={Enc(key)}";
    }

    public static async Task<List<SeriesPoint>> FetchSeries(string source, string symbol, string key,
        string? from = null, string? to = null, CancellationToken ct = default)
    {
        bool ranged = !string.IsNullOrEmpty(from) || !string.IsNullOrEmpty(to);
        switch (source)
        {
            case "demo":
            {
                // The demo's volume is the Explore tab's synthetic volume, so the two tabs agree.
                var s = Engine.WithDemoDates(Engine.GenerateDemoSeries(symbol));
                var o = OhlcFromCloses(s);
                for (int i = 0; i < s.Count; i++) s[i] = s[i] with { V = o[i].V };
                return ranged ? ClampByDate(s, from, to) : s;
            }
            case "massive":
            {
                var bars = await MassiveBars(symbol, key, from, to, ct);
                var s = bars.Select(b => new SeriesPoint(b.C, b.Date, VolOk(b.V))).ToList();
                return ranged ? ClampByDate(s, from, to) : s;
            }
            case "alphavantage":
            {
                using var j = await AvDaily(symbol, key, ranged, ct);
                if (!j.RootElement.TryGetProperty("Time Series (Daily)", out var ts))
                    throw new Exception(FirstMsg(j.RootElement, "Note", "Information", "Error Message") ?? "no data / quota");
                var s = ts.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal)
                    .Select(p => new SeriesPoint(Num(p.Value.GetProperty("4. close")), p.Name, VolOf(p.Value, "5. volume")))
                    .Where(r => double.IsFinite(r.Price)).ToList();
                return ranged ? ClampByDate(s, from, to) : s;
            }
            case "twelvedata":
            {
                string range = ranged
                    ? $"&start_date={from ?? "1990-01-01"}&end_date={to ?? Today()}&outputsize=5000"
                    : $"&outputsize={TdAsk}";
                using var j = await GetJson($"https://api.twelvedata.com/time_series?symbol={Enc(symbol)}&interval=1day{range}&apikey={Enc(key)}", ct);
                var s = ParseTDValues(j.RootElement);
                return ranged ? ClampByDate(s, from, to) : s;
            }
            case "fmp":
            {
                using var j = await GetJson(FmpUrl(symbol, key, from, to), ct);
                var h = FmpHistorical(j.RootElement);
                var s = h.EnumerateArray().Reverse()
                    .Select(d => new SeriesPoint(Num(d.GetProperty("close")), d.GetProperty("date").GetString(), VolOf(d, "volume")))
                    .Where(r => double.IsFinite(r.Price)).ToList();
                return ranged ? ClampByDate(s, from, to) : s;
            }
            case "finnhub":
            {
                var rows = await FinnhubCandles(symbol, key, from, to, ct);
                var s = rows.Select(r => new SeriesPoint(r.C, r.Date, VolOk(r.V))).Where(r => double.IsFinite(r.Price)).ToList();
                if (s.Count == 0) throw new Exception("no data / quota");
                return s;
            }
            default: throw new Exception("unknown source");
        }
    }

    static string? FirstMsg(JsonElement root, params string[] keys)
    {
        if (root.ValueKind != JsonValueKind.Object) return null;   // TryGetProperty throws on an array (FMP's empty answer)
        foreach (var k in keys)
            if (root.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String) return v.GetString();
        return null;
    }

    static JsonElement FmpHistorical(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Error Message", out var em))
            throw new Exception(em.GetString() ?? "provider error");
        JsonElement h = default; bool has = false;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("historical", out var hh)
            && hh.ValueKind == JsonValueKind.Array) { h = hh; has = true; }
        else if (root.ValueKind == JsonValueKind.Array) { h = root; has = true; }
        if (!has || h.GetArrayLength() == 0) throw new Exception("no data / quota");
        return h;
    }

    // Finnhub daily candles, oldest→newest. Throws a clear message on access/quota errors.
    static async Task<List<OhlcBar>> FinnhubCandles(string symbol, string key, string? from, string? to, CancellationToken ct)
    {
        long today = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        // dates arrive as ISO yyyy-MM-dd — parse them as such regardless of the
        // machine's locale or calendar, not with the ambient culture
        static DateTime Iso(string s) =>
            DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None);
        long f = from != null ? new DateTimeOffset(Iso(from), TimeSpan.Zero).ToUnixTimeSeconds() : today - 400L * 86400;
        long t = to != null ? new DateTimeOffset(Iso(to), TimeSpan.Zero).AddDays(1).AddSeconds(-1).ToUnixTimeSeconds() : today;
        using var j = await GetJson($"https://finnhub.io/api/v1/stock/candle?symbol={Enc(symbol)}&resolution=D&from={f}&to={t}&token={Enc(key)}", ct);
        var root = j.RootElement;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("error", out var err) && err.ValueKind == JsonValueKind.String)
            throw new Exception(err.GetString() ?? "provider error");
        string? status = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("s", out var sv) ? sv.GetString() : null;
        if (status == "no_data") throw new Exception("no data for this symbol/range");
        if (status != "ok" || !root.TryGetProperty("c", out var closes) || closes.ValueKind != JsonValueKind.Array)
            throw new Exception("unexpected Finnhub response — possibly no candle access on this plan");
        var times = root.GetProperty("t"); var opens = root.GetProperty("o");
        var highs = root.GetProperty("h"); var lows = root.GetProperty("l");
        bool hasVol = root.TryGetProperty("v", out var vols) && vols.ValueKind == JsonValueKind.Array;
        // Finnhub returns parallel arrays; a truncated one would index out of range,
        // so walk only as far as every array actually goes.
        int len = new[] { closes, times, opens, highs, lows }.Min(a => a.GetArrayLength());
        if (hasVol) len = Math.Min(len, vols.GetArrayLength());
        var outp = new List<OhlcBar>(len);
        for (int i = 0; i < len; i++)
        {
            string date = DateTimeOffset.FromUnixTimeSeconds(times[i].GetInt64()).UtcDateTime
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            outp.Add(new OhlcBar(date, Num(opens[i]), Num(highs[i]), Num(lows[i]), Num(closes[i]),
                                 hasVol ? Num(vols[i]) : 0));
        }
        return outp;
    }

    // Twelve Data multi-symbol batch: one request, per-symbol series or error
    public static async Task<Dictionary<string, (List<SeriesPoint>? Series, string? Error)>> FetchTDBatch(
        IReadOnlyList<string> symbols, string key, CancellationToken ct = default)
    {
        string syms = string.Join(",", symbols.Select(Enc));
        using var j = await GetJson($"https://api.twelvedata.com/time_series?symbol={syms}&interval=1day&outputsize={TdAsk}&apikey={Enc(key)}", ct);
        var outp = new Dictionary<string, (List<SeriesPoint>?, string?)>();
        if (symbols.Count == 1)
        {
            outp[symbols[0]] = TryParse(j.RootElement);
            return outp;
        }
        foreach (var s in symbols)
        {
            outp[s] = j.RootElement.ValueKind == JsonValueKind.Object && j.RootElement.TryGetProperty(s, out var sub)
                ? TryParse(sub) : (null, "no data");
        }
        return outp;

        static (List<SeriesPoint>?, string?) TryParse(JsonElement e)
        {
            try { return (ParseTDValues(e), null); }
            catch (Exception ex) { return (null, ex.Message); }
        }
    }

    // ================= MASSIVE (formerly Polygon.io), since v1.22.0 =================
    // Daily bars, split-adjusted, oldest first; the HTML app's massive* functions. The free Stocks
    // Basic plan serves end-of-day data and two years of history at 5 requests a minute. A good answer
    // is status "OK" (or "DELAYED") with a `results` array; a bad one is {status:"ERROR"|
    // "NOT_AUTHORIZED", error|message}. Daily bars date to the UTC day of `t`: the per-ticker endpoint
    // stamps the session's start and the grouped one its end, the same calendar day either way.
    const string MassiveHost = "https://api.massive.com";

    static string IsoDay(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The results array, or throws with Massive's own words; an empty array when the
    /// answer is OK but holds no bars (a weekend, for the grouped endpoint).</summary>
    public static List<JsonElement> MassiveCheck(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) throw new Exception("Massive: no response");
        if (root.TryGetProperty("results", out var res) && res.ValueKind == JsonValueKind.Array && res.GetArrayLength() > 0)
            return res.EnumerateArray().ToList();
        string? why = FirstMsg(root, "error", "message");
        if (why == null && root.TryGetProperty("status", out var st) && st.ValueKind == JsonValueKind.String
            && st.GetString() is string sv && sv != "OK" && sv != "DELAYED") why = sv;
        if (why != null) throw new Exception("Massive: " + why);
        return new List<JsonElement>();
    }

    public static List<OhlcBar> ParseMassiveBars(JsonElement root) =>
        MassiveCheck(root)
            .Select(b => new OhlcBar(IsoDay((long)Num(b.GetProperty("t"))), Num(b.GetProperty("o")), Num(b.GetProperty("h")),
                                     Num(b.GetProperty("l")), Num(b.GetProperty("c")), VolOf(b, "v")))
            .Where(b => double.IsFinite(b.C) && b.C > 0).ToList();

    // An unranged pull asks for ~400 calendar days; a ranged one reaches back as far as the free
    // plan's two years go, and never past them.
    public static string MassiveRangeUrl(string symbol, string key, string? from, string? to, DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        string Day(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string floor = Day(now.AddDays(-730)), today = Day(now);
        bool ranged = !string.IsNullOrEmpty(from) || !string.IsNullOrEmpty(to);
        string f = !string.IsNullOrEmpty(from) ? from! : ranged ? floor : Day(now.AddDays(-400));
        if (string.CompareOrdinal(f, floor) < 0) f = floor;
        string t = !string.IsNullOrEmpty(to) && string.CompareOrdinal(to, today) < 0 ? to! : today;
        return $"{MassiveHost}/v2/aggs/ticker/{Enc(symbol)}/range/1/day/{f}/{t}?adjusted=true&sort=asc&limit=50000&apiKey={Enc(key)}";
    }

    static async Task<List<OhlcBar>> MassiveBars(string symbol, string key, string? from, string? to, CancellationToken ct)
    {
        using var j = await GetJson(MassiveRangeUrl(symbol, key, from, to), ct);
        var bars = ParseMassiveBars(j.RootElement);
        if (bars.Count == 0) throw new Exception("no data / quota");
        return bars;
    }

    // ---- The penny-stock universe (since v1.22.0) ----
    // Massive's grouped daily answers every US-listed stock's session in ONE request, OTC excluded.
    // Kept: common-stock tickers (one to five capitals, and not a five-letter warrant, unit or right),
    // a close under the $5 penny line, and at least $250k traded that day; most liquid first, the top
    // 250. The HTML app's pennyFromGrouped, same rule and the same tie-break.
    public const int PennyMax = 250;
    static readonly System.Text.RegularExpressions.Regex CommonTicker = new("^[A-Z]{1,5}$");
    static readonly System.Text.RegularExpressions.Regex FifthLetterCode = new("^[A-Z]{4}[WUR]$");

    public static List<string> PennyFromGrouped(JsonElement root) =>
        MassiveCheck(root)
            .Select(b => (T: b.TryGetProperty("T", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString()! : "",
                          C: b.TryGetProperty("c", out var c) ? Num(c) : double.NaN,
                          V: b.TryGetProperty("v", out var v) ? Num(v) : double.NaN,
                          Otc: b.TryGetProperty("otc", out var o) && o.ValueKind == JsonValueKind.True))
            .Where(b => CommonTicker.IsMatch(b.T) && !FifthLetterCode.IsMatch(b.T) && !b.Otc
                        && b.C > 0 && b.C < Tape.PennyBelow && b.C * b.V >= Tape.ThinBelow)
            .OrderByDescending(b => b.C * b.V).ThenBy(b => b.T, StringComparer.Ordinal)
            .Take(PennyMax).Select(b => b.T).ToList();

    public sealed record PennyList(string Session, List<string> Tickers, int Listed);

    /// <summary>The latest finished session's penny list. The free plan publishes a session after
    /// midnight ET, so this starts from yesterday and steps back over weekends and holidays, 5 a
    /// minute.</summary>
    public static async Task<PennyList> BuildPennyUniverse(string key, Action<int>? spend, CancellationToken ct)
    {
        Exception? last = null;
        for (int back = 1; back <= 6; back++)
        {
            ct.ThrowIfCancellationRequested();
            if (back > 1) await Task.Delay(12500, ct);
            _massiveAt = DateTime.UtcNow;
            string date = DateTime.UtcNow.AddDays(-back).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            spend?.Invoke(1);
            try
            {
                using var j = await GetJson($"{MassiveHost}/v2/aggs/grouped/locale/us/market/stocks/{date}?adjusted=true&include_otc=false&apiKey={Enc(key)}", ct);
                var root = j.RootElement;
                if (!(root.TryGetProperty("results", out var res) && res.ValueKind == JsonValueKind.Array && res.GetArrayLength() > 0))
                {
                    MassiveCheck(root);      // throws on an error; an OK with no bars was no session
                    continue;
                }
                return new PennyList(date, PennyFromGrouped(root), res.GetArrayLength());
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception e)
            {
                last = e;
                if (e.Message.Contains("Unknown API Key", StringComparison.OrdinalIgnoreCase)
                    || e.Message.Contains("not provided", StringComparison.OrdinalIgnoreCase)) break;
            }
        }
        throw last ?? new Exception("Massive returned no session in the last six days");
    }

    // ---- The market list momentum is ranked against (since v1.25.0) ----
    // The same grouped daily, for three sessions: the latest, 21 sessions before it and 252 before it.
    // That is a year's return for every listed stock in three requests a day. Kept: common stock only,
    // $5 or more, a price on all three days, and then the 1,000 with the most dollars traded that day.
    // Which tickers are common stock (and not funds, warrants, units or preferreds) is Massive's own
    // list, about six requests, kept for 30 days. The HTML app's marketFromGrouped and commonFromPage.
    public sealed record MarketRow(string Ticker, double Ret, double Last);
    public sealed record MarketList(string Session, string Mid, string Base, List<MarketRow> Names);

    static (string T, double C, double V, bool Otc) GroupedRow(JsonElement b) =>
        (b.TryGetProperty("T", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString()! : "",
         b.TryGetProperty("c", out var c) ? Num(c) : double.NaN,
         b.TryGetProperty("v", out var v) ? Num(v) : double.NaN,
         b.TryGetProperty("otc", out var o) && o.ValueKind == JsonValueKind.True);

    public static List<MarketRow> MarketFromGrouped(JsonElement latest, JsonElement mid, JsonElement year, ICollection<string> common)
    {
        static Dictionary<string, double> Closes(JsonElement root)
        {
            var m = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var e in MassiveCheck(root)) { var r = GroupedRow(e); if (r.T.Length > 0 && r.C > 0) m[r.T] = r.C; }
            return m;
        }
        Dictionary<string, double> M = Closes(mid), B = Closes(year);
        return MassiveCheck(latest).Select(GroupedRow)
            .Where(b => common.Contains(b.T) && !b.Otc && b.C >= Momentum.Floor && b.V > 0 && M.ContainsKey(b.T) && B.ContainsKey(b.T))
            .OrderByDescending(b => b.C * b.V).ThenBy(b => b.T, StringComparer.Ordinal).Take(Momentum.Top)
            .Select(b => new MarketRow(b.T, M[b.T] / B[b.T] - 1, b.C / M[b.T] - 1))
            .OrderByDescending(r => r.Ret).ThenBy(r => r.Ticker, StringComparer.Ordinal).ToList();
    }

    /// <summary>One page of the ticker list: its tickers, and where the next page starts. Only the
    /// cursor is taken from next_url, never the address, so the key goes to Massive's host and nowhere
    /// else.</summary>
    public static (List<string> Tickers, string? Next) CommonFromPage(JsonElement root)
    {
        string? next = null;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("next_url", out var nu) && nu.ValueKind == JsonValueKind.String
            && Uri.TryCreate(nu.GetString(), UriKind.Absolute, out var u))
            foreach (string part in u.Query.TrimStart('?').Split('&'))
                if (part.StartsWith("cursor=", StringComparison.Ordinal)) { next = Uri.UnescapeDataString(part[7..].Replace('+', ' ')); break; }
        var tickers = MassiveCheck(root)
            .Where(t => t.ValueKind == JsonValueKind.Object && t.TryGetProperty("type", out var ty) && ty.ValueKind == JsonValueKind.String && ty.GetString() == "CS"
                        && t.TryGetProperty("ticker", out var tk) && tk.ValueKind == JsonValueKind.String)
            .Select(t => t.GetProperty("ticker").GetString()!).ToList();
        return (tickers, string.IsNullOrEmpty(next) ? null : next);
    }

    static DateTime _massiveAt = DateTime.MinValue;      // when the last list request went out, so two builds keep the pace

    static async Task<JsonDocument> MassiveListGet(string path, string key, Action<int>? spend, CancellationToken ct)
    {
        var wait = _massiveAt.AddMilliseconds(12500) - DateTime.UtcNow;
        if (wait > TimeSpan.Zero) await Task.Delay(wait, ct);
        _massiveAt = DateTime.UtcNow;
        spend?.Invoke(1);
        return await GetJson($"{MassiveHost}{path}&apiKey={Enc(key)}", ct);
    }

    /// <summary>Every US-listed common stock's ticker, from Massive's own list.</summary>
    public static async Task<HashSet<string>> CommonStocks(string key, Action<int>? spend, Action<string>? note, CancellationToken ct)
    {
        var all = new HashSet<string>(StringComparer.Ordinal);
        string? cursor = null;
        for (int page = 1; page <= 15; page++)
        {
            note?.Invoke($"which tickers are common stock, page {page}");
            using var j = await MassiveListGet("/v3/reference/tickers?market=stocks&type=CS&active=true&limit=1000" +
                                               (cursor != null ? $"&cursor={Enc(cursor)}" : ""), key, spend, ct);
            var (tickers, next) = CommonFromPage(j.RootElement);
            all.UnionWith(tickers);
            if (next == null) break;
            cursor = next;
        }
        if (all.Count == 0) throw new Exception("Massive sent no list of common stocks");
        return all;
    }

    public static async Task<MarketList> BuildMarket(string key, ICollection<string> common, Action<int>? spend, Action<string>? note, CancellationToken ct)
    {
        // a planned session that turns out empty was an unplanned closure, or is not published yet
        async Task<(string D, JsonDocument J)> Day(string from, string what)
        {
            string d = from;
            for (int k = 0; k < 4; k++, d = Momentum.SessionBack(d, 1))
            {
                note?.Invoke(what);
                var j = await MassiveListGet($"/v2/aggs/grouped/locale/us/market/stocks/{d}?adjusted=true&include_otc=false", key, spend, ct);
                bool has = false;
                try { has = MassiveCheck(j.RootElement).Count > 0; } finally { if (!has) j.Dispose(); }
                if (has) return (d, j);
            }
            throw new Exception("Massive returned no session near " + from);
        }
        string yesterday = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var l = await Day(Momentum.SessionBack(yesterday, 0), "the latest session");
        using var lj = l.J;
        var m = await Day(Momentum.SessionBack(l.D, Momentum.Skip), "a month ago");
        using var mj = m.J;
        var b = await Day(Momentum.SessionBack(l.D, Momentum.Need - 1), "a year ago");
        using var bj = b.J;
        var names = MarketFromGrouped(lj.RootElement, mj.RootElement, bj.RootElement, common);
        if (names.Count < Momentum.Min) throw new Exception("Massive\u2019s sessions had too few stocks in common to rank");
        return new MarketList(l.D, m.D, b.D, names);
    }

    // ---- One stock's momentum (since v1.25.0) ----
    // A scan used to ask Twelve Data for 240 sessions, 13 short of a year. It asks for 260 now, at the
    // same one credit, and the wave engine still reads the last 240, so every count is what it was.
    public const int TdAsk = 260, TdWave = 240;

    public static List<SeriesPoint> WaveBars(string source, List<SeriesPoint> s, bool ranged) =>
        source == "twelvedata" && !ranged && s.Count > TdWave ? s.GetRange(s.Count - TdWave, TdWave) : s;

    /// <summary>What one stock's prices say about its year, or the market list when they cannot.
    /// <paramref name="to"/> is the date the prices were asked to end at, if any: a past one gets its
    /// return and no market rank.</summary>
    public static MomentumFacts MomentumFor(string source, string symbol, List<SeriesPoint> bars, string? to, MarketList? market, DateTime? localToday = null)
    {
        string today = (localToday ?? DateTime.Now).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        bool past = !string.IsNullOrEmpty(to) && string.CompareOrdinal(to, today) < 0;
        bool unadj = TapeWords.Adjusted(source) == false;
        var all = bars;
        if (source == "demo")
        {
            all = Momentum.DemoYear(symbol, localToday);
            if (!string.IsNullOrEmpty(to)) all = all.Where(p => string.CompareOrdinal(p.Date, to) <= 0).ToList();
        }
        var m = Momentum.Of(all.Select(p => p.Price).ToList());
        string? end = all.Count > 0 ? all[^1].Date : null;
        if (m.Ret != null && !unadj)
            return new MomentumFacts { Have = m.Have, Ret = m.Ret, Last = m.Last, Past = past, AsOf = end, Bars = all.GetRange(all.Count - Momentum.Need, Momentum.Need) };
        // too few closes, or closes no year can be read from: the market list may still have the stock
        if (!past && source != "demo" && market?.Names.FirstOrDefault(r => r.Ticker == symbol) is { } hit)
            return new MomentumFacts { Have = m.Have, Ret = hit.Ret, Last = hit.Last, AsOf = market.Session, Listed = true };
        return new MomentumFacts { Have = m.Have, Unadjusted = unadj, Past = past, AsOf = end };
    }

    // ================= LIVE QUOTES (since v1.22.0, opt in) =================
    // The HTML app's QUOTE_URL / QUOTE_PARSE. Each source's shape was checked live: Twelve Data and
    // Alpha Vantage with their published demo keys, FMP and Finnhub against their error replies.
    // Massive's free plan is end-of-day only, so it has no live quote to give.
    public sealed record Quote(double Price, double? Prev, long? AtMs, bool Demo = false);

    public static bool QuotesAvailable(string src) => src is "demo" or "twelvedata" or "fmp" or "alphavantage" or "finnhub";

    static string QuoteUrl(string src, string sym, string key) => src switch
    {
        "twelvedata" => $"https://api.twelvedata.com/quote?symbol={Enc(sym)}&apikey={Enc(key)}",
        "fmp" => $"https://financialmodelingprep.com/stable/quote?symbol={Enc(sym)}&apikey={Enc(key)}",
        "alphavantage" => $"https://www.alphavantage.co/query?function=GLOBAL_QUOTE&symbol={Enc(sym)}&apikey={Enc(key)}",
        "finnhub" => $"https://finnhub.io/api/v1/quote?symbol={Enc(sym)}&token={Enc(key)}",
        _ => throw new Exception("no live quotes on this source"),
    };

    static double? QNum(JsonElement obj, string prop) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(prop, out var e) && double.IsFinite(Num(e)) ? Num(e) : null;

    public static Quote ParseQuote(string src, JsonElement j)
    {
        switch (src)
        {
            case "twelvedata":
            {
                if (j.ValueKind != JsonValueKind.Object || (j.TryGetProperty("status", out var st) && st.GetString() == "error") || j.TryGetProperty("code", out _))
                    throw new Exception(FirstMsg(j, "message") ?? "no quote");
                double? price = QNum(j, "close");
                if (!(price > 0)) throw new Exception("no quote");
                double? at = QNum(j, "last_quote_at") is double lq && lq != 0 ? lq : QNum(j, "timestamp");
                return new Quote(price!.Value, QNum(j, "previous_close"), at is double a && a != 0 ? (long)(a * 1000) : null);
            }
            case "fmp":
            {
                if (j.ValueKind != JsonValueKind.Array || j.GetArrayLength() == 0 || !(QNum(j[0], "price") > 0))
                    throw new Exception(FirstMsg(j, "Error Message") ?? "no quote");
                var q = j[0];
                double? at = QNum(q, "timestamp");
                return new Quote(QNum(q, "price")!.Value, QNum(q, "previousClose"), at is double a && a != 0 ? (long)(a * 1000) : null);
            }
            case "alphavantage":
            {
                double? price = j.ValueKind == JsonValueKind.Object && j.TryGetProperty("Global Quote", out var gq) ? QNum(gq, "05. price") : null;
                if (!(price > 0)) throw new Exception(FirstMsg(j, "Note", "Information", "Error Message") ?? "no quote");
                return new Quote(price!.Value, QNum(j.GetProperty("Global Quote"), "08. previous close"), null);
            }
            case "finnhub":
            {
                double? price = QNum(j, "c");
                if (!(price > 0)) throw new Exception(FirstMsg(j, "error") ?? "no quote");
                double? at = QNum(j, "t");
                return new Quote(price!.Value, QNum(j, "pc"), at is double a && a != 0 ? (long)(a * 1000) : null);
            }
            default: throw new Exception("no live quotes on this source");
        }
    }

    /// <summary>Demo's quote is synthetic and labelled so: the last close moved by a deterministic
    /// ±1%, new each day. The HTML app's demoQuote, same hash.</summary>
    public static Quote DemoQuote(string sym, double lastClose, string localDay)
    {
        uint h = 0;
        foreach (char ch in sym + localDay) h = unchecked(h * 31 + ch);
        return new Quote(lastClose * (1 + ((int)(h % 201) - 100) / 10000.0), lastClose, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), true);
    }

    public static async Task<Quote> FetchQuote(string src, string sym, string key, CancellationToken ct)
    {
        using var j = await GetJson(QuoteUrl(src, sym, key), ct);
        return ParseQuote(src, j.RootElement);
    }

    // ---- OHLCV (candlesticks + volume) for the Explore tab ----

    // deterministic sin-hash noise, exact port of _pn
    static double Pn(int i, double c, double salt)
    {
        double x = Math.Sin((i + 1) * 12.9898 + c * 0.07333 + salt * 7.13) * 43758.5453;
        return x - Math.Floor(x);
    }

    static double R2(double v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    // synthesize plausible, deterministic candles + volume from a demo close series
    public static List<OhlcBar> OhlcFromCloses(IReadOnlyList<SeriesPoint> series)
    {
        var outp = new List<OhlcBar>(series.Count);
        for (int i = 0; i < series.Count; i++)
        {
            double c = series[i].Price, pc = i > 0 ? series[i - 1].Price : c;
            double open = pc + (c - pc) * 0.2;
            double r1 = Pn(i, c, 1), r2 = Pn(i, c, 2), r3 = Pn(i, c, 3);
            double rng = c * (0.006 + r1 * 0.02);
            double hi = Math.Max(open, c) + rng * (0.4 + r2 * 0.6);
            double lo = Math.Max(0.01, Math.Min(open, c) - rng * (0.4 + r3 * 0.6));
            double chg = Math.Abs(c - pc) / (pc == 0 ? 1 : pc);
            double vol = Math.Round((1 + chg * 18) * (0.7 + r2 * 0.6) * 1e6, MidpointRounding.AwayFromZero);   // JS Math.round
            outp.Add(new OhlcBar(series[i].Date, R2(open), R2(hi), R2(lo), R2(c), vol));
        }
        return outp;
    }

    public static async Task<List<OhlcBar>> FetchOhlc(string source, string symbol, string key,
        string? from = null, string? to = null, CancellationToken ct = default)
    {
        bool ranged = !string.IsNullOrEmpty(from) || !string.IsNullOrEmpty(to);
        List<OhlcBar> Clip(List<OhlcBar> s) => !ranged ? s
            : s.Where(r => (from == null || string.CompareOrdinal(r.Date, from) >= 0)
                        && (to == null || string.CompareOrdinal(r.Date, to) <= 0)).ToList();
        List<OhlcBar> Reindex(List<OhlcBar> s) => s.Where(r => double.IsFinite(r.C)).ToList();

        switch (source)
        {
            case "demo":
            {
                var s = Engine.WithDemoDates(Engine.GenerateDemoSeries(symbol));
                if (ranged) s = ClampByDate(s, from, to);
                return OhlcFromCloses(s);
            }
            case "massive":
            {
                var bars = await MassiveBars(symbol, key, from, to, ct);
                var clipped = bars.Where(b => (string.IsNullOrEmpty(from) || string.CompareOrdinal(b.Date, from) >= 0)
                                           && (string.IsNullOrEmpty(to) || string.CompareOrdinal(b.Date, to) <= 0)).ToList();
                return clipped.Select(b => b with { V = double.IsFinite(b.V) ? b.V : 0 }).ToList();
            }
            case "alphavantage":
            {
                using var j = await AvDaily(symbol, key, ranged, ct);
                if (!j.RootElement.TryGetProperty("Time Series (Daily)", out var ts))
                    throw new Exception(FirstMsg(j.RootElement, "Note", "Information", "Error Message") ?? "no data / quota");
                var s = ts.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal)
                    .Select(p => new OhlcBar(p.Name, Num(p.Value.GetProperty("1. open")), Num(p.Value.GetProperty("2. high")),
                        Num(p.Value.GetProperty("3. low")), Num(p.Value.GetProperty("4. close")), Num(p.Value.GetProperty("5. volume"))))
                    .ToList();
                return Reindex(Clip(s));
            }
            case "twelvedata":
            {
                string range = ranged
                    ? $"&start_date={from ?? "1990-01-01"}&end_date={to ?? Today()}&outputsize=5000"
                    : "&outputsize=400";
                using var j = await GetJson($"https://api.twelvedata.com/time_series?symbol={Enc(symbol)}&interval=1day{range}&apikey={Enc(key)}", ct);
                var root = j.RootElement;
                if (root.ValueKind != JsonValueKind.Object ||
                    (root.TryGetProperty("status", out var st) && st.GetString() == "error") ||
                    !root.TryGetProperty("values", out var values))
                    throw new Exception(FirstMsg(root, "message") ?? "no data");
                var s = values.EnumerateArray().Reverse()
                    .Select(v => new OhlcBar(v.GetProperty("datetime").GetString(), Num(v.GetProperty("open")),
                        Num(v.GetProperty("high")), Num(v.GetProperty("low")), Num(v.GetProperty("close")),
                        v.TryGetProperty("volume", out var vv) ? Num(vv) : 0))
                    .ToList();
                return Reindex(Clip(s));
            }
            case "fmp":
            {
                using var j = await GetJson(FmpUrl(symbol, key, from, to), ct);
                var h = FmpHistorical(j.RootElement);
                var s = h.EnumerateArray().Reverse()
                    .Select(d => new OhlcBar(d.GetProperty("date").GetString(), Num(d.GetProperty("open")),
                        Num(d.GetProperty("high")), Num(d.GetProperty("low")), Num(d.GetProperty("close")),
                        d.TryGetProperty("volume", out var dv) ? Num(dv) : 0))
                    .ToList();
                return Reindex(Clip(s));
            }
            case "finnhub":
            {
                var s = (await FinnhubCandles(symbol, key, from, to, ct)).Where(r => double.IsFinite(r.C)).ToList();
                if (s.Count == 0) throw new Exception("no data / quota");
                return s;
            }
            default: throw new Exception("unknown source");
        }
    }
}
