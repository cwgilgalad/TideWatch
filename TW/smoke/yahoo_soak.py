#!/usr/bin/env python3
"""Soak the JS analysis engine against REAL market data, until it stops failing.

The existing suites test the engine against itself: `make_fixtures.py` captures what the JS
engine says and `Smoke.cs` checks the C# port agrees, and the fuzz sweep feeds both engines
synthetic series. Both answer "do the two apps agree?" — neither answers "is the engine sound
on data nobody generated for it?" Real price history has gaps, splits, halts, flat stretches,
limit moves and dead penny-stock tape, none of which the demo generator produces.

So: pull daily closes from Yahoo's public chart endpoint, feed them to `window.EWT.analyze`
in a headless browser, and assert the invariants that must hold for ANY input — there is no
oracle for "the right Elliott count", but there is a great deal that must be true regardless
of what the count turns out to be.

It is a soak, not a fixed suite: every round takes a fresh random slice of each symbol's
history and a fresh random parameter set, and it keeps going until N consecutive rounds find
nothing. A bug that needs one particular window to show itself gets found by running more
windows, so the stopping rule is "quiet for a while", not "ran once".

    py TW/smoke/yahoo_soak.py                 # default: quiet for 3 rounds, ~40 symbols
    py TW/smoke/yahoo_soak.py --rounds 12 --quiet-rounds 4
    py TW/smoke/yahoo_soak.py --cache-only    # re-run on the cached tape, no network

Network is required for the first run only; tape is cached under TW/smoke/.yahoo_cache/.
"""
from __future__ import annotations
import argparse, json, math, pathlib, random, sys, time, urllib.error, urllib.request


def launch_browser(pw):
    """Headless Edge on the Windows laptop, as always. On Linux and in CI set TIDEWATCH_BROWSER=chromium
    (and TIDEWATCH_CHROMIUM=<path> to use an installed Chromium rather than Playwright's own).
    Chromium's V8 is Edge's V8, so what the engine computes is identical either way."""
    import os
    if os.environ.get("TIDEWATCH_BROWSER", "msedge").lower() == "chromium":
        return pw.chromium.launch(headless=True, executable_path=os.environ.get("TIDEWATCH_CHROMIUM") or None)
    return pw.chromium.launch(channel="msedge", headless=True)

ROOT = pathlib.Path(__file__).resolve().parents[2]
HTML = ROOT / "tidewatch-elliott-scanner.html"
CACHE = pathlib.Path(__file__).with_name(".yahoo_cache")

# Deliberately mixed: mega-cap, dead-flat utility, meme volatility, a low-priced name where
# tick size is a large fraction of price, and an index proxy.
SYMBOLS = [
    "AAPL", "MSFT", "NVDA", "AMZN", "GOOGL", "META", "TSLA", "JPM", "V", "WMT",
    "XOM", "CVX", "KO", "PG", "JNJ", "MRK", "HD", "MCD", "BA", "CAT",
    "IBM", "INTC", "CSCO", "DIS", "NKE", "VZ", "T", "F", "GE", "PFE",
    "GME", "AMC", "PLTR", "COIN", "RIVN", "SOFI", "NIO", "BBAI", "SPY", "QQQ",
]

UA = ("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
      "(KHTML, like Gecko) Chrome/124.0 Safari/537.36")


# ---------------------------------------------------------------- tape

def fetch(sym: str, rng: str = "5y") -> list[dict] | None:
    """Daily closes from Yahoo's public chart endpoint, cached on disk."""
    CACHE.mkdir(exist_ok=True)
    hit = CACHE / f"{sym.replace('^','_')}.json"
    if hit.exists():
        return json.loads(hit.read_text())
    url = (f"https://query1.finance.yahoo.com/v8/finance/chart/{sym}"
           f"?range={rng}&interval=1d&includePrePost=false")
    req = urllib.request.Request(url, headers={"User-Agent": UA, "Accept": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=25) as r:
            doc = json.load(r)
    except (urllib.error.URLError, urllib.error.HTTPError, TimeoutError, json.JSONDecodeError) as e:
        print(f"  ! {sym}: {e}")
        return None
    try:
        res = doc["chart"]["result"][0]
        stamps = res["timestamp"]
        closes = res["indicators"]["quote"][0]["close"]
    except (KeyError, IndexError, TypeError):
        print(f"  ! {sym}: unexpected payload")
        return None
    out = []
    for t, c in zip(stamps, closes):
        if c is None or not math.isfinite(c):
            continue                                  # Yahoo emits nulls on halted sessions
        out.append({"price": float(c), "date": time.strftime("%Y-%m-%d", time.gmtime(t))})
    if len(out) < 60:
        return None
    hit.write_text(json.dumps(out))
    return out


# ---------------------------------------------------------------- invariants
#
# Everything below must hold for ANY series. There is no ground truth for the count itself,
# so the checks are all internal-consistency ones: does the engine contradict itself, produce
# a number it could not have meant, or point at a bar that isn't there?

INVARIANTS = r"""
(payload) => {
  const {series, opts, sym} = payload;
  const fail = [];
  const bad = (m) => fail.push(m);
  const fin = (v) => typeof v === 'number' && isFinite(v);

  let r;
  try { r = window.EWT.analyze(series, opts); }
  catch (e) { return [`analyze threw: ${e && e.message || e}`]; }
  if (!r) return ['analyze returned nothing'];

  // --- determinism: same input, same output. A scanner that repaints on a re-render is
  //     worse than useless, because you cannot tell a new signal from a redraw.
  const again = window.EWT.analyze(series, opts);
  const strip = (x) => JSON.stringify(x, (k, v) => (k === 'series' ? undefined : v));
  if (strip(r) !== strip(again)) bad('analyze is not deterministic on identical input');

  // --- pivots index real bars, alternate, and advance
  const n = series.length;
  let prev = null;
  for (const p of r.pivots) {
    if (!Number.isInteger(p.i) || p.i < 0 || p.i >= n) { bad(`pivot index ${p.i} outside 0..${n-1}`); break; }
    if (p.price !== series[p.i].price) bad(`pivot at ${p.i} claims ${p.price}, bar is ${series[p.i].price}`);
    if (p.type !== 'H' && p.type !== 'L') bad(`pivot type ${p.type}`);
    if (prev) {
      if (p.i <= prev.i) bad(`pivots not strictly advancing (${prev.i} then ${p.i})`);
      if (p.type === prev.type) bad(`two ${p.type} pivots in a row at ${prev.i},${p.i}`);
      // Non-strict on purpose. A halted or dead-flat tape gives zigzag nothing to reverse
      // against, so it seeds a synthetic opening pivot at bar 0 and closes with the running
      // extreme — both at the same price. Equal is degenerate; INVERTED would be the bug.
      if (p.type === 'H' && p.price < prev.price) bad(`high pivot at ${p.i} below the low before it`);
      if (p.type === 'L' && p.price > prev.price) bad(`low pivot at ${p.i} above the high before it`);
    }
    prev = p;
  }
  // only the last pivot may be provisional — anything earlier is confirmed by definition
  r.pivots.forEach((p, k) => { if (p.provisional && k !== r.pivots.length - 1) bad(`provisional pivot at position ${k} of ${r.pivots.length}`); });

  // --- the conviction number and its label can never disagree
  if (!fin(r.confidence) || r.confidence < 0.1 || r.confidence > 0.95) bad(`confidence ${r.confidence} outside 0.10..0.95`);
  // Since v1.20.0 the tier comes from the measured evidence for the call's setup type, not from
  // confidence. Both the type and the rule are re-derived here, independently of the engine.
  const ev = r.evidence;
  if ((ev == null) !== (r.signal === 'HOLD')) bad(`evidence ${ev ? ev.setup : 'missing'} on a ${r.signal}`);
  if (ev) {
    const kind = r.stage === 'approaching' ? 'approaching' : r.stage === 'complete' ? 'complete'
      : /^Maturing A-B-C/.test(r.wavePosition) ? 'abc' : /^Completing wave 2/.test(r.wavePosition) ? 'wave2' : 'impulse';
    const want = kind + (r.signal === 'BUY' ? ' long' : ' short');
    if (ev.setup !== want) bad(`evidence for "${ev.setup}" on a call that is "${want}"`);
    if (ev.n > 0 && !(ev.lo >= 0 && ev.lo <= ev.rate && ev.rate <= ev.hi && ev.hi <= 1)) bad(`evidence interval ${ev.lo}..${ev.hi} around ${ev.rate}`);
  }
  const expect = !ev || ev.n < 100 ? 'low' : (ev.n >= 200 && ev.lo > ev.base && ev.held) ? 'strong' : ev.rate > ev.base ? 'moderate' : 'low';
  if (r.strength !== expect) bad(`strength "${r.strength}" but the evidence (${ev ? ev.setup + ' n=' + ev.n : 'none'}) says "${expect}"`);
  if (!['BUY','SELL','HOLD'].includes(r.signal)) bad(`signal "${r.signal}"`);
  // Any HOLD, approaching included: since the engine audit of 2026-11-20 an approaching setup whose
  // own target is already behind price is a HOLD, and it must not keep setup-grade confidence.
  if (r.signal === 'HOLD' && r.confidence > 0.3 + 1e-12) bad('a HOLD carries setup-grade confidence');
  if (!['complete','approaching','other'].includes(r.stage)) bad(`stage "${r.stage}"`);
  if (!fin(r.currentPrice) || r.currentPrice !== series[n-1].price) bad('currentPrice is not the last bar');

  // --- stage claims must be backed by the structure they name
  if (r.stage === 'approaching') {
    const a = r.approaching;
    if (!a) bad('stage=approaching with no approaching structure');
    else {
      if (a.pivots.length !== 5) bad('approaching structure without 5 pivots');
      if (!fin(r.w5target)) bad('approaching with no finite wave-5 target');
      const up = a.direction === 'bullish';
      const q4 = a.pivots[4].price;
      if (up ? r.w5target <= q4 : r.w5target >= q4) bad('wave-5 target on the wrong side of the wave-4 pivot');
      for (const rule of a.rules) if (!rule.pass) bad(`approaching stage with a failed rule: ${rule.name}`);
    }
  }
  if (r.stage === 'complete') {
    if (!r.impulse || !r.impulse.hardValid) bad('stage=complete without a rule-valid impulse');
    if (!r.w5date) bad('stage=complete with no wave-5 date');
  }
  for (const rule of (r.rules || [])) if (typeof rule.pass !== 'boolean') bad(`rule "${rule.name}" pass is not boolean`);

  // --- the engine audit of 2026-11-20: five bug families, each measured on this tape, each a
  //     contract now. Every one failed on the engine as it stood before the audit.
  const confd = r.pivots.filter(p => !p.provisional), lastC = confd[confd.length - 1];
  if (r.stage === 'complete') {
    const ds = r.displayStruct;
    if (!ds || !lastC || ds.pivots[5].i !== lastC.i) bad('complete stage shows a structure other than the one that set it');
    else if (!((ds.direction === 'bullish' && r.signal === 'SELL') || (ds.direction === 'bearish' && r.signal === 'BUY')))
      bad(`complete stage whose call (${r.signal}) is not the reversal of its own impulse`);
  }
  if (r.stage === 'approaching' && r.approaching && fin(r.w5target)) {
    const a = r.approaching, up = a.direction === 'bullish', q4 = a.pivots[4].price, w = a.waves;
    const met = up ? r.currentPrice >= r.w5target : r.currentPrice <= r.w5target;
    if (met && r.signal !== 'HOLD') bad('approaching: a live call whose own target is already behind price');
    if (!met && r.signal === 'HOLD') bad('approaching: HOLD while the target is still ahead');
    if (w.w3 < w.w1 && Math.abs(r.w5target - q4) > w.w3 * (1 + 1e-9)) bad('approaching: the projected wave 5 would make wave 3 the shortest');
    for (const l of (r.fibLevels || []))
      if (w.w3 < w.w1 && Math.abs(l.price - q4) > w.w3 * (1 + 1e-9)) bad(`fifth-wave level "${l.name}" would make wave 3 the shortest`);
  }
  // a call is scored by the structure that made it
  if (/^Maturing A-B-C/.test(r.wavePosition) && r.correction
      && Math.abs(r.confidence - Math.max(0.1, Math.min(0.95, 0.3 + r.correction.fibScore * 0.3))) > 1e-12)
    bad('an A-B-C call not scored by its own correction');
  if (/^Completing wave 2/.test(r.wavePosition) && Math.abs(r.confidence - 0.45) > 1e-12) bad('a wave-2 call not scored as a wave-2 count');
  // the opening pivot is the extreme of the stretch before the next pivot, not bar 0 by default
  if (r.pivots.length) {
    const hi = r.pivots.length > 1 ? r.pivots[1].i : n - 1; let mx = -Infinity, mn = Infinity;
    for (let j = 0; j <= hi; j++) { mx = Math.max(mx, series[j].price); mn = Math.min(mn, series[j].price); }
    const p0 = r.pivots[0];
    if (p0.type === 'H' ? series[p0.i].price < mx : series[p0.i].price > mn) bad('the opening pivot is not the extreme of its stretch');
  }

  // --- the labeled impulse must actually obey what it claims to obey
  const imp = r.impulse;
  if (imp) {
    if (imp.pivots.length !== 6) bad('impulse without 6 pivots');
    const up = imp.direction === 'bullish', P = imp.pivots.map(p => p.price);
    if (imp.hardValid) {
      if (up ? !(P[2] > P[0]) : !(P[2] < P[0])) bad('hardValid impulse whose wave 2 breaks the wave-1 origin');
      if (up ? !(P[4] > P[1]) : !(P[4] < P[1])) bad('hardValid impulse whose wave 4 enters wave-1 territory');
      const w = imp.waves;
      if (w.w3 < w.w1 && w.w3 < w.w5) bad('hardValid impulse whose wave 3 is the shortest');
    }
    if (!fin(imp.fibScore) || imp.fibScore < 0 || imp.fibScore > 1) bad(`impulse fibScore ${imp.fibScore}`);
  }

  // --- the practitioner layer
  const k = r.risk;
  if ((r.stage === 'approaching' || r.stage === 'complete') && r.displayStruct && !k) bad('an actionable stage with no levels');
  if (k) {
    if (!fin(k.stop)) bad(`risk.stop is ${k.stop}`);
    if (k.invalid != null && !fin(k.invalid)) bad('risk.invalid is not finite');
    if (k.stop <= 0) bad('a stop at or below zero');
    // A withheld target is the CONTRACT now, not a fault: a fifth-wave projection is a distance
    // beyond wave 4, and on a name most of the way to zero that distance exceeds the price. This
    // check is what found that, on real BBAI tape, so the two halves are kept explicit — a null
    // target must come with `belowZero` and a `projected` figure that really is <= 0, and any
    // other null is still a fault. (`k.target <= 0` alone would not do: in JS `null <= 0` is true.)
    if (k.target === null) {
      if (!k.belowZero) bad('risk.target withheld with no reason given');
      else if (!(fin(k.projected) && k.projected <= 0)) bad(`belowZero claimed but projected is ${k.projected}`);
      if (k.live) bad('a setup with no target still reports itself live');
      if (k.rr != null) bad('a setup with no target still reports a ratio');
    } else {
      if (!fin(k.target)) bad(`risk.target is ${k.target}`);
      if (k.target <= 0) bad('a level at or below zero');
      if (k.belowZero) bad('belowZero flagged on a setup that has a target');
      if (r.stage === 'approaching' && k.target !== r.w5target) bad('risk target and w5target disagree');
    }
    if (k.live) {
      if (k.tradeUp ? !(k.stop < r.currentPrice && k.target > r.currentPrice)
                    : !(k.stop > r.currentPrice && k.target < r.currentPrice)) bad('live setup with price outside stop/target');
      if (!fin(k.rr) || k.rr <= 0) bad(`live setup with risk/reward ${k.rr}`);
    } else if (k.rr != null) bad('non-live setup still reports a ratio');
  }
  for (const l of (r.fibLevels || [])) {
    if (!fin(l.price)) bad(`fib level "${l.name}" is ${l.price}`);
    if (l.price <= 0) bad(`fib level "${l.name}" is a price at or below zero`);
    if (!l.name) bad('a fib level with no name');
  }
  if (r.channelTarget != null && !(fin(r.channelTarget) && r.channelTarget > 0))
    bad(`channelTarget is ${r.channelTarget}`);
  for (const g of (r.guidelines || [])) if (typeof g.pass !== 'boolean') bad(`guideline "${g.name}" pass is not boolean`);
  const m = r.momentum;
  if (m) {
    for (const f of ['rsi3','rsi5']) {
      if (!fin(m[f])) bad(`momentum.${f} is ${m[f]}`);
      else if (m[f] < 0 || m[f] > 100) bad(`momentum.${f} = ${m[f]} outside 0..100`);
    }
    if (m.diverging && !m.priceExtends) bad('divergence claimed without price extending');
  }
  if (r.channel) {
    for (const f of ['i2','p2','slope','off']) if (!fin(r.channel[f])) bad(`channel.${f} is ${r.channel[f]}`);
  }
  if (r.channelTarget != null && !fin(r.channelTarget)) bad('channelTarget is not finite');
  if (r.altCount) {
    if (!fin(r.altCount.fibScore)) bad('altCount fibScore is not finite');
    if (r.altCount.gap != null && r.altCount.gap < 0) bad('the alternate count outscored the preferred one');
  }
  if (r.correction && r.correction.pattern && typeof r.correction.pattern !== 'string') bad('correction pattern is not a string');

  // --- the whole card must render without throwing, on whatever this turned out to be
  try { r.sym = sym; r.series = series; window.__renderProbe(r); }
  catch (e) { bad(`rendering threw: ${e && e.message || e}`); }

  return fail;
}
"""

# The renderers are the other half of the engine: a field that is null on one path and a number
# on another shows up here, not in the numbers. Installed once per page.
RENDER_PROBE = r"""
() => {
  window.__renderProbe = (r) => {
    const html = [cardHTML(r, 0), rulesHTML(r), fibHTML(r), riskHTML(r), momentumHTML(r),
                  structureHTML(r), guidelinesHTML(r), levelsHTML(r), waveTimeHTML(r), altHTML(r), evidenceHTML(r),
                  chartSVG(r, null, {labels:true, subwaves:true, fib:true, channel:true}, 900),
                  sparkSVG(r)].join('');
    // A positive price printing as "$0.00" is the two-decimal formatter the v1.21.0 one replaced;
    // the penny slice above is the case that showed it.
    if (/\$0\.00(?![0-9])/.test(html) && r.series.every(p => p.price > 0)) {
      const at = html.search(/\$0\.00(?![0-9])/);
      throw new Error('a positive price printed as $0.00: ' + html.slice(Math.max(0, at - 30), at + 10));
    }
    if (/undefined|NaN|\[object Object\]/.test(html)) {
      const at = html.search(/undefined|NaN|\[object Object\]/);
      throw new Error('rendered output contains ' + html.slice(at, at + 40));
    }
    return html.length;
  };
}
"""


# The data checks (since v1.22.0), on the same tape: one fixed pass, not a random one. The rule is a
# threshold, so the oracle is exact. A split planted at bar d must be flagged at d whenever the rule
# says so, must not raise a flag anywhere the clean tape had none, and must be named by its own
# ratio when the split day's own move is under 9% (half the gap between 25:1 and 30:1).
TAPE_FWD = [1.5, 2, 3, 4, 5, 10, 20]                       # N-for-1: the price falls
TAPE_REV = [2, 3, 4, 5, 8, 10, 15, 20, 25, 30, 40, 50]     # 1-for-N: it rises
TAPE_PROBE = r"""({tape, plants}) => {
  const bad = []; let found = 0;
  const T = window.EWT.TAPE, own = new Set(window.EWT.tapeCheck(tape).jumps.map(j => j.i));
  for (const [d, f, rev] of plants) {
    const s = tape.map((p, i) => ({price: i < d ? (rev ? p.price / f : p.price * f) : p.price, date: p.date}));
    const t = window.EWT.tapeCheck(s);
    const R = s[d].price / s[d - 1].price, want = R >= T.JUMP || R <= 1 / T.JUMP;
    const at = t.jumps.find(j => j.i === d), code = f === 1.5 ? '3:2' : rev ? '1:' + f : f + ':1';
    if (at) found++;
    if (want !== !!at) bad.push(`a ${code} split at bar ${d} was ${want ? 'missed' : 'flagged though under the line'}`);
    if (t.jumps.some(j => j.i !== d && !own.has(j.i))) bad.push(`a ${code} split at bar ${d} raised a flag on another bar`);
    const g = Math.log(tape[d].price / tape[d - 1].price);
    if (at && Math.abs(g) < Math.log(1.09) && at.split !== code) bad.push(`a ${code} split at bar ${d} was named ${at.split}`);
  }
  return {bad, found, own: own.size};
}"""


def tape_pass(page, tapes: dict[str, list[dict]], failures: list[str]) -> None:
    trnd = random.Random(20261123)
    planted = found = clean = 0
    for sym, tape in tapes.items():
        plants = []
        for _ in range(10):
            d = trnd.randrange(1, len(tape))
            plants += [[d, f, False] for f in TAPE_FWD] + [[d, f, True] for f in TAPE_REV]
        res = page.evaluate(TAPE_PROBE, {"tape": tape, "plants": plants})
        planted += len(plants); found += res["found"]; clean += res["own"]
        failures.extend(f"{sym} data check: {m}" for m in res["bad"])
    if set(tapes) == set(SYMBOLS) and clean != 16:
        failures.append(f"data check: the clean tape flags {clean} days; the rule was measured at 16")
    print(f"data checks: {planted:,} splits planted, {found / max(1, planted) * 100:.2f}% flagged, "
          f"{clean} flags on the clean tape", flush=True)


def slices(tape: list[dict], rnd: random.Random, count: int) -> list[list[dict]]:
    """Random sub-windows of a real tape, plus the degenerate shapes at the edges."""
    out = [tape]
    n = len(tape)
    for _ in range(count):
        w = rnd.randint(30, min(n, 900))
        a = rnd.randint(0, n - w)
        out.append(tape[a:a + w])
    out.append(tape[:2])                                     # the documented minimum
    out.append(tape[-3:])
    flat = [{"price": tape[0]["price"], "date": d["date"]} for d in tape[:120]]
    out.append(flat)                                         # dead-flat tape: no pivot can form
    step = [dict(d, price=round(d["price"], 0) or 1.0) for d in tape[-200:]]
    out.append(step)                                         # heavy ties from rounding
    penny = [dict(d, price=d["price"] / 1000) for d in tape[-300:]]
    out.append(penny)                                        # the same chart under a cent: must still print real prices
    return out


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--rounds", type=int, default=40, help="hard cap on rounds")
    ap.add_argument("--quiet-rounds", type=int, default=3, help="stop after this many clean rounds in a row")
    ap.add_argument("--slices", type=int, default=6, help="random windows per symbol per round")
    ap.add_argument("--seed", type=int, default=20260808)
    ap.add_argument("--cache-only", action="store_true")
    ap.add_argument("--symbols", default="")
    args = ap.parse_args()

    from playwright.sync_api import sync_playwright

    syms = [s.strip().upper() for s in args.symbols.split(",") if s.strip()] or SYMBOLS
    print(f"tape: {len(syms)} symbols", flush=True)
    tapes: dict[str, list[dict]] = {}
    for s in syms:
        if args.cache_only:
            hit = CACHE / f"{s}.json"
            if hit.exists():
                tapes[s] = json.loads(hit.read_text())
            continue
        t = fetch(s)
        if t:
            tapes[s] = t
            time.sleep(0.25)                                  # be a polite client
    if not tapes:
        print("no tape available (network blocked and cache empty)")
        return 2
    bars = sum(len(t) for t in tapes.values())
    print(f"  {len(tapes)} symbols, {bars:,} real daily bars", flush=True)

    rnd = random.Random(args.seed)
    failures: list[str] = []
    checks = 0
    quiet = 0

    with sync_playwright() as pw:
        b = launch_browser(pw)
        page = b.new_page()
        page.on("pageerror", lambda e: failures.append(f"page error: {e}"))
        page.goto(HTML.resolve().as_uri())
        page.wait_for_function("() => window.EWT && window.EWT.analyze")
        page.evaluate(RENDER_PROBE)
        tape_pass(page, tapes, failures)

        for rd in range(1, args.rounds + 1):
            found = 0
            for sym, tape in tapes.items():
                for series in slices(tape, rnd, args.slices):
                    opts = {"pct": round(rnd.uniform(2, 12) * 2) / 2, "depth": rnd.randint(0, 3)}
                    checks += 1
                    for msg in page.evaluate(INVARIANTS, {"series": series, "opts": opts, "sym": sym}):
                        found += 1
                        failures.append(f"{sym} n={len(series)} pct={opts['pct']} depth={opts['depth']}: {msg}")
            quiet = 0 if found else quiet + 1
            print(f"round {rd:>2}: {found} failure(s) · {checks:,} analyses so far"
                  + ("" if found else f" · quiet {quiet}/{args.quiet_rounds}"), flush=True)
            if found:
                for f in failures[-min(found, 8):]:
                    print(f"    {f}")
            if quiet >= args.quiet_rounds:
                break
        b.close()

    print()
    if failures:
        print(f"FAIL — {len(failures)} finding(s) over {checks:,} analyses of real market data")
        seen = set()
        for f in failures:
            key = f.split(": ", 1)[-1][:70]
            if key in seen:
                continue
            seen.add(key)
            print("  " + f)
        return 1
    print(f"PASS — {checks:,} analyses of {bars:,} real daily bars across {len(tapes)} symbols, "
          f"{quiet} consecutive clean rounds, no invariant broken")
    return 0


if __name__ == "__main__":
    sys.exit(main())
