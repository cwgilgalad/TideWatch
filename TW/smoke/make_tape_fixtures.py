#!/usr/bin/env python3
"""Capture DATA-CHECK ground truth from the JavaScript engine's `tapeCheck` (since v1.22.0).

The tape checks are facts about the data, not about the count: one-day jumps the size of a split,
the median dollar volume, zero-volume days, the penny line. analyze() never reads them, so the two
engine fixture sets cannot see them and are not re-captured for them. They still decide what a
person is shown and what a filter hides, so the two apps must agree about them exactly: this file
is that agreement, replayed by TapeSuite.cs.

Every input is built here from a fixed seed and stored in the file, so the C# side replays exactly
what the JS saw. The corpus aims at the edges rather than the middle:
  * random walks with splits planted at every standard ratio, forward and reverse, with and
    without a large move on the split day itself;
  * the jump threshold hit exactly (x1.4 and 1/1.4), and missed by a hair either way;
  * volume reported on every bar, on none, on some, as zero (a halt), as a negative number
    (invalid, ignored), and over odd and even counts (the median's two branches);
  * dates present, absent and empty; one-bar and two-bar series; penny prices and sub-cent prices.
It also pins the UI's words for a jump, a dollar volume and a split, so the two apps print them alike,
and (since v1.24.0 / v1.20.0) the scan memory: `scanRecord` on demo symbols run through the real
`analyze`, dated and undated, and `scanDelta` on every branch, words included. Since v1.26.0 /
v1.22.0 it also pins the provider parsers added with Massive and live quotes: Massive's day bars and
the penny universe built from its grouped daily, every source's quote reply (the Twelve Data and Alpha
Vantage samples are real replies to their published demo keys), the Massive URL window, the demo quote,
and `quoteRead`, a live price against the count's own levels.

Re-run only if `tapeCheck`, or the words, change.
"""
import json, math, pathlib, random
from playwright.sync_api import sync_playwright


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
OUT = pathlib.Path(__file__).with_name("tape_fixtures.json")

FWD = [1.5, 2, 3, 4, 5, 10, 20]                       # N-for-1 splits: the price falls
REV = [2, 3, 4, 5, 8, 10, 15, 20, 25, 30, 40, 50]     # 1-for-N reverse splits: it rises

rnd = random.Random(20261123)
cases = []


def walk(n, p0, vol=0.02):
    out, p = [], p0
    for _ in range(n):
        out.append(round(p, 6))
        p *= math.exp(rnd.gauss(0, vol))
    return out


def dates(n, start=(2024, 1, 2)):
    import datetime
    d = datetime.date(*start)
    out = []
    while len(out) < n:
        if d.weekday() < 5:
            out.append(d.isoformat())
        d += datetime.timedelta(days=1)
    return out


def add(cid, prices, vols=None, ds=None):
    cases.append({"id": cid, "prices": prices, "vols": vols, "dates": ds})


# 1. planted splits at every ratio, on random walks with and without a hostile same-day move
for k, f in enumerate(FWD + REV):
    rev = k >= len(FWD)
    for shock in (0.0, -0.3, 0.25):
        n = rnd.randint(60, 260)
        p = walk(n, rnd.uniform(0.5, 300))
        d = rnd.randint(1, n - 1)
        p = [round((x / f if rev else x * f) if i < d else x, 6) for i, x in enumerate(p)]
        p[d] = round(p[d] * (1 + shock), 6)
        vols = [rnd.choice([None, 0, rnd.randint(1, 5_000_000)]) if i % 7 == 0 else rnd.randint(1000, 9_000_000)
                for i in range(n)]
        add(f"split_{'1:' + str(f) if rev else str(f) + ':1'}_shock{shock:+.2f}", p, vols, dates(n))

# 2. the threshold itself: exactly x1.4 and 1/1.4, and a hair either side
for cid, a, b in [("exact_up", 100, 140), ("exact_down", 140, 100), ("hair_under_up", 100, 139.9999),
                  ("hair_over_up", 100, 140.0001), ("hair_under_down", 140, 100.0001), ("hair_over_down", 140, 99.9999),
                  ("tiny_exact_up", 0.0005, 0.0007), ("big_exact_down", 7000, 5000)]:
    add(cid, [a, b, b], [100, 100, 100], None)

# 3. volume: none, all, some, halts, invalid, odd and even counts
for cid, vgen in [
    ("no_volume", lambda n: None),
    ("all_volume", lambda n: [rnd.randint(1, 3_000_000) for _ in range(n)]),
    ("some_volume", lambda n: [None if i % 3 else rnd.randint(1, 3_000_000) for i in range(n)]),
    ("halts_in_tail", lambda n: [0 if i in (n - 1, n - 4) else rnd.randint(10, 50_000) for i in range(n)]),
    ("negative_volume", lambda n: [-5 if i % 2 else rnd.randint(1, 900_000) for i in range(n)]),
    ("odd_tail", lambda n: [rnd.randint(1, 900_000) if i >= n - 19 else None for i in range(n)]),
    ("even_tail", lambda n: [rnd.randint(1, 900_000) if i >= n - 18 else None for i in range(n)]),
    ("thin_line", lambda n: [round(250000 / 2.5) for _ in range(n)]),
]:
    n = rnd.randint(25, 120)
    p = [2.5] * n if cid == "thin_line" else walk(n, rnd.uniform(1, 80))
    add(cid, p, vgen(n), dates(n))

# 4. short series, odd dates, penny and sub-cent prices
add("one_bar", [3.2], [1000], ["2025-05-05"])
add("two_bars_jump", [1.0, 2.0], [10, 10], ["2025-05-05", "2025-05-06"])
add("empty_dates", [10, 20, 30], [5, 5, 5], ["", "", ""])
add("penny_line", [5.0, 5.0, 4.99], [1e6, 1e6, 1e6], None)
add("subcent", walk(80, 0.004, 0.08), [rnd.randint(1_000_000, 900_000_000) for _ in range(80)], dates(80))
add("zero_and_negative_prices", [10, 0, 12, -3, 20, 30], [1, 1, 1, 1, 1, 1], None)
for i in range(12):                                   # plain random walks, some wild
    n = rnd.randint(30, 300)
    add(f"walk_{i}", walk(n, rnd.uniform(0.01, 500), rnd.choice([0.01, 0.04, 0.12, 0.3])),
        [rnd.randint(0, 2_000_000) for _ in range(n)] if i % 2 else None, dates(n) if i % 3 else None)

WORDS = {
    "pct": [10.32, 0.0988, 1.4, 0.7142857142857143, 1.005, 0.5, 2, 7.3333, 0.025, 1.0049999],
    "dollars": [0, 12, 999.4, 999.5, 1000, 37250, 249999, 250000, 999499, 999500, 1_234_567,
                84_250_000, 999_949_999, 999_950_000, 3.2e9],
    "split": ["2:1", "1:10", "3:2", "50:1", "1:50"],
}

# the scan memory: records from real analyses, and deltas on every branch
SCAN_SYMS = ["AAPL", "TSLA", "NVDA", "KO", "GME", "PLTR", "XOM", "MSFT"]
DELTAS = [
    {"id": "no_previous", "prev": None,
     "cur": {"d": "2026-11-20", "stage": "approaching", "signal": "BUY", "pos": "Approaching wave 5", "piv": ["2026-01-02", "2026-02-03"]}},
    {"id": "same", "prev": {"d": "2026-11-19", "stage": "approaching", "signal": "BUY", "pos": "Approaching wave 5", "piv": ["a", "b"]},
     "cur": {"d": "2026-11-20", "stage": "approaching", "signal": "BUY", "pos": "Approaching wave 5", "piv": ["a", "b"]}},
    {"id": "signal_changed", "prev": {"d": "2026-11-19", "stage": "approaching", "signal": "BUY", "pos": "Approaching wave 5", "piv": ["a"]},
     "cur": {"d": "2026-11-20", "stage": "approaching", "signal": "HOLD", "pos": "Approaching wave 5 (target reached)", "piv": ["a"]}},
    {"id": "stage_changed", "prev": {"d": "2026-11-19", "stage": "approaching", "signal": "BUY", "pos": "Approaching wave 5", "piv": ["a"]},
     "cur": {"d": "2026-11-20", "stage": "complete", "signal": "BUY", "pos": "Wave 5 complete", "piv": ["a", "b"]}},
    {"id": "redrawn", "prev": {"d": "2026-11-19", "stage": "complete", "signal": "SELL", "pos": "Wave 5 complete", "piv": ["a", "b", "c"]},
     "cur": {"d": "2026-11-20", "stage": "complete", "signal": "SELL", "pos": "Wave 5 complete", "piv": ["a", "x", "c"]}},
    {"id": "pivots_gained", "prev": {"d": "2026-11-19", "stage": "other", "signal": "HOLD", "pos": "No high-confidence count", "piv": []},
     "cur": {"d": "2026-11-20", "stage": "other", "signal": "HOLD", "pos": "No high-confidence count", "piv": ["a"]}},
]

# provider replies: real ones where a public demo key allowed, the documented shape otherwise
TD_QUOTE = {"symbol": "AAPL", "name": "Apple Inc.", "exchange": "NASDAQ", "mic_code": "XNGS", "currency": "USD",
            "datetime": "2026-11-24", "timestamp": 1795530600, "last_quote_at": 1795553940, "open": "348.12000",
            "high": "354.36899", "low": "345.88000", "close": "354.070007", "volume": "39865848",
            "previous_close": "349.079987", "change": "4.99002", "percent_change": "1.42948", "is_market_open": False}
AV_QUOTE = {"Global Quote": {"01. symbol": "IBM", "02. open": "232.5600", "03. high": "235.9100", "04. low": "231.5950",
            "05. price": "235.6200", "06. volume": "3076550", "07. latest trading day": "2026-11-24",
            "08. previous close": "233.0000", "09. change": "2.6200", "10. change percent": "1.1245%"}}
QUOTES = [
    ["twelvedata", TD_QUOTE],
    ["twelvedata", {"code": 401, "message": "**apikey** parameter is incorrect or not specified.", "status": "error"}],
    ["twelvedata", {**TD_QUOTE, "last_quote_at": None}],
    ["alphavantage", AV_QUOTE],
    ["alphavantage", {"Note": "Thank you for using Alpha Vantage! Our standard API rate limit is 25 requests per day."}],
    ["alphavantage", {"Global Quote": {}}],
    ["fmp", [{"symbol": "AAPL", "name": "Apple Inc.", "price": 232.8, "changePercentage": 2.1008, "change": 4.79,
              "previousClose": 228.01, "timestamp": 1738702801}]],
    ["fmp", {"Error Message": "Invalid API KEY. Feel free to create a Free API Key."}],
    ["fmp", []],
    ["finnhub", {"c": 261.74, "d": 0.12, "dp": 0.0459, "h": 263.31, "l": 260.68, "o": 261.07, "pc": 261.62, "t": 1582641000}],
    ["finnhub", {"error": "Please use an API key."}],
    ["finnhub", {"c": 0, "d": None, "dp": None, "h": 0, "l": 0, "o": 0, "pc": 0, "t": 0}],
]
MASSIVE_BARS = [
    {"adjusted": True, "queryCount": 2, "request_id": "6a7e", "resultsCount": 2, "status": "OK", "ticker": "AAPL",
     "results": [{"c": 75.0875, "h": 75.15, "l": 73.7975, "n": 1, "o": 74.06, "t": 1577941200000, "v": 135647456, "vw": 74.6099},
                 {"c": 74.3575, "h": 75.145, "l": 74.125, "n": 1, "o": 74.2875, "t": 1578027600000, "vw": 74.7026}]},
    {"status": "ERROR", "request_id": "120e", "error": "Unknown API Key"},
    {"status": "NOT_AUTHORIZED", "request_id": "9b1c", "message": "Your plan doesn't include this data timeframe."},
    {"status": "OK", "resultsCount": 0, "results": []},
    {"status": "OK", "results": [{"c": 0, "o": 1, "h": 1, "l": 1, "t": 1578027600000, "v": 5}, {"c": 2.5, "o": 2, "h": 3, "l": 2, "t": 1578114000000, "v": 9}]},
]
GROUPED = [
    {"status": "OK", "resultsCount": 12, "results": [
        {"T": "BBAI", "c": 3.1, "v": 9e6}, {"T": "NIO", "c": 4.5, "v": 2e7}, {"T": "TINY", "c": 0.5, "v": 1000},
        {"T": "ABCDW", "c": 0.2, "v": 5e7}, {"T": "KIMpL", "c": 2, "v": 5e6}, {"T": "OTCX", "c": 1, "v": 9e6, "otc": True},
        {"T": "AMC", "c": 4.99, "v": 1e6}, {"T": "AAPL", "c": 230, "v": 5e7}, {"T": "SOFI", "c": 5, "v": 9e7},
        {"T": "TIEB", "c": 2, "v": 2e6}, {"T": "TIEA", "c": 4, "v": 1e6}, {"T": "NOVOL", "c": 1}]},
    {"status": "OK", "resultsCount": 0, "results": []},
    {"status": "ERROR", "error": "API Key was not provided"},
]
RISKS = [
    {"tradeUp": True, "stop": 90, "invalid": 80, "target": 120},
    {"tradeUp": True, "stop": 90, "invalid": None, "target": None},
    {"tradeUp": False, "stop": 110, "invalid": 125, "target": 70},
]
PRICES = [60, 80, 85, 90, 100, 119.99, 120, 130, 110, 125, 70, 0, -3]
URLS = [["AAPL", None, None], ["BRK.B", "2026-01-15", None], ["MSFT", None, "2025-01-31"], ["NVDA", "2020-01-01", "2030-01-01"]]
NOW_MS = 1795564800000          # 2026-11-25T00:00:00Z, so the window is fixed

JS = """([cases, words, scanSyms, deltas, dated, prov]) => {
  const out = cases.map(c => {
    const series = c.prices.map((p, i) => {
      const o = {price: p};
      if (c.dates) o.date = c.dates[i];
      if (c.vols && c.vols[i] != null) o.v = c.vols[i];
      return o;
    });
    const t = window.EWT.tapeCheck(series);
    return {id: c.id, jumps: t.jumps.map(j => ({i: j.i, date: j.date, ratio: j.ratio, split: j.split})),
            dollarVol: t.dollarVol, zeroVol: t.zeroVol, volDays: t.volDays,
            lastDate: t.lastDate, lastPrice: t.lastPrice, thin: t.thin, penny: t.penny};
  });
  const records = [];
  for (const [k, sym] of scanSyms.entries()) {
    const raw = window.EWT.generateDemoSeries(sym), useDates = k % 4 !== 3;     // every fourth undated
    const series = raw.map((p, i) => useDates ? {price: p.price, date: dated[i]} : {price: p.price});
    const a = window.EWT.analyze(series, {pct: 6, depth: 2});
    records.push({sym, dated: useDates, record: window.EWT.scanRecord(a, series)});
  }
  const tryQ = (src, j) => { try { const q = QUOTE_PARSE[src](j); return {ok: true, price: q.price, prev: q.prev, at: q.at}; }
                             catch (e) { return {ok: false, error: e.message}; } };
  const tryM = (fn, j) => { try { return {ok: true, value: fn(j)}; } catch (e) { return {ok: false, error: e.message}; } };
  const providers = {
    quotes: prov.quotes.map(([src, j]) => ({src, reply: j, expect: tryQ(src, j)})),
    bars: prov.bars.map(j => ({reply: j, expect: tryM(x => massiveBarsParse(x).map(b => ({...b, v: b.v ?? null})), j)})),
    grouped: prov.grouped.map(j => ({reply: j, expect: tryM(pennyFromGrouped, j)})),
    urls: prov.urls.map(([sym, from, to]) => ({sym, from, to, now: prov.now, expect: massiveRangeUrl(sym, 'KEY', from || '', to || '', prov.now)})),
    demo: scanSyms.map(sym => { const s = window.EWT.generateDemoSeries(sym), q = demoQuote({sym, series: s}, '2026-11-24');
                                return {sym, last: s[s.length - 1].price, day: '2026-11-24', expect: {price: q.price, prev: q.prev}}; }),
    reads: prov.risks.flatMap(k => prov.prices.map(p => ({risk: k, price: p, expect: window.EWT.quoteRead(k, p)}))),
  };
  return {
    cases: out,
    providers,
    scan: {
      records,
      deltas: deltas.map(d => ({id: d.id, prev: d.prev, cur: d.cur, expect: window.EWT.scanDelta(d.prev, d.cur)})),
    },
    words: {
      pct: words.pct.map(r => [r, pctMove(r)]),
      dollars: words.dollars.map(v => [v, fmtDollars(v)]),
      split: words.split.map(c => [c, splitName(c)]),
    },
  };
}"""

with sync_playwright() as pw:
    b = launch_browser(pw)
    page = b.new_page()
    page.goto(HTML.resolve().as_uri())
    page.wait_for_function("() => window.EWT && window.EWT.tapeCheck")
    got = page.evaluate(JS, [cases, WORDS, SCAN_SYMS, DELTAS, dates(1000),
                             {"quotes": QUOTES, "bars": MASSIVE_BARS, "grouped": GROUPED, "urls": URLS,
                              "risks": RISKS, "prices": PRICES, "now": NOW_MS}])
    b.close()

rows = []
for c, r in zip(cases, got["cases"]):
    assert c["id"] == r["id"]
    rows.append({**c, "expect": {k: v for k, v in r.items() if k != "id"}})
doc = {"cases": rows, "words": got["words"], "scan": {"dates": dates(1000), **got["scan"]}, "providers": got["providers"]}
OUT.write_text(json.dumps(doc, indent=1, ensure_ascii=False), encoding="utf-8")
flagged = sum(1 for r in rows if r["expect"]["jumps"])
print(f"wrote {OUT.name}: {len(rows)} cases ({flagged} with a jump), "
      f"{sum(len(v) for v in got['words'].values())} worded values")
