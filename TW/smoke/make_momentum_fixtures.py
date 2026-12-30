#!/usr/bin/env python3
"""Capture MOMENTUM ground truth from the JavaScript (since HTML v1.29.0 / Windows v1.25.0).

Momentum sits beside the wave count and never feeds it, so the engine fixtures cannot see it and are
not re-captured for it: their passing unchanged is the proof that adding it moved no count. It still
decides what a person is told about a stock, so the two apps must agree about it exactly. This file is
that agreement, replayed by MomentumSuite.cs:
  * the year's return and the latest month, at the lengths where the rule changes (252, 253, 254);
  * every reason a stock has no rank, and every word both apps print about one;
  * ranks at the edges of the fifths, ties, and the top and bottom of a list;
  * Demo's made-up earlier year and made-up market, on the 40 demo symbols;
  * the exchange calendar for 2020 to 2035, and the sessions counted back on it;
  * the market list built from Massive's replies (documented shapes), and the ticker list's paging;
  * what each source's prices, or the market list instead of them, say about one stock.

Re-run only if the momentum code, or its words, change.
"""
import json, pathlib, random
from playwright.sync_api import sync_playwright


def launch_browser(pw):
    """Headless Edge on the Windows laptop; TIDEWATCH_BROWSER=chromium on Linux and in CI."""
    import os
    if os.environ.get("TIDEWATCH_BROWSER", "msedge").lower() == "chromium":
        return pw.chromium.launch(headless=True, executable_path=os.environ.get("TIDEWATCH_CHROMIUM") or None)
    return pw.chromium.launch(channel="msedge", headless=True)


ROOT = pathlib.Path(__file__).resolve().parents[2]
HTML = ROOT / "tidewatch-elliott-scanner.html"
OUT = pathlib.Path(__file__).with_name("momentum_fixtures.json")

rnd = random.Random(20261230)


def walk(n, p0, vol=0.02):
    out, p = [], p0
    for _ in range(n):
        out.append(round(p, 4))
        p *= 1 + rnd.uniform(-vol, vol)
    return out


CLOSES = [walk(n, rnd.uniform(1, 300)) for n in (0, 1, 100, 252, 253, 254, 260, 412)]
CLOSES.append([100.0] * 253)                                      # flat: +0%
CLOSES.append([0.0] + walk(252, 5))                               # a zero where the year starts
CLOSES.append(walk(300, 0.0042, 0.06))                            # sub-cent prices

RET = [-0.95, -0.5, -0.005, 0, 0.004, 0.005, 0.125, 0.345, 0.85, 1.25, 9.995]
READINGS = [{"have": 300, "ret": r, "last": l, "asOf": "2026-12-29"} for r, l in zip(RET, [0.0125, -0.0005, 0, 0.1] * 3)]
READINGS += [
    None,
    {"have": 118, "ret": None, "last": None, "asOf": "2026-12-29"},
    {"have": 100, "ret": None, "last": None, "unadj": True, "asOf": "2026-12-29"},
    {"have": 300, "ret": 0.34, "last": -0.02, "past": True, "asOf": "2026-06-30"},
    {"have": 300, "ret": 0.34, "last": -0.02, "past": True, "asOf": None},
]
MARKET = {"returns": [round(-0.6 + 1.8 * i / 999, 6) for i in range(1000)], "session": "2026-12-29"}
POOLS = [None, [], [0.34], [i / 100 for i in range(19)], [i / 100 for i in range(20)], [0.0] * 25, [-0.95, 9.995] * 12]
CONTEXTS = [{"against": "market", "market": MARKET, "pool": POOLS[4], "busy": False},
            {"against": "market", "market": {**MARKET, "session": None, "demo": True}, "pool": POOLS[4], "busy": True}]
CONTEXTS += [{"against": a, "market": None if a == "market" else MARKET, "pool": p, "busy": b}
             for a in ("market", "scan") for p in POOLS for b in ((False, True) if p and len(p) == 20 else (False,))]
# ranks at the edges: x of these are below the reading, so the percentile sits on or beside a fifth
RANKS = [[below, n] for n in (20, 24, 30, 1000) for below in sorted({0, 1, n // 5 - 1, n // 5, n * 2 // 5, n * 4 // 5 - 1, n * 4 // 5, n - 1, n})]
PCT = [[x, d] for x in (0, -0.0004, 0.0005, 0.005, -0.005, 0.015, 0.025, 1.005, -0.98765, 12.3456) for d in (0, 1)]
GROUP = [0, 20, 999, 1000, 1234567]
SYMS = ["AAPL", "MSFT", "NVDA", "AMZN", "GOOGL", "META", "TSLA", "JPM", "V", "UNH", "XOM", "MA", "COST", "HD", "PG", "KO", "PEP",
        "WMT", "DIS", "NFLX", "CRM", "BA", "CAT", "GE", "F", "GM", "PLTR", "GME", "COIN", "SHOP", "UBER", "T", "VZ", "INTC", "AMD",
        "BRK.B", "ZZZZ", "A", "QVRN", "MU"]
BACK = [["2026-12-29", 0], ["2026-12-27", 0], ["2026-12-29", 21], ["2026-12-29", 252], ["2027-01-01", 0], ["2025-01-02", 1],
        ["2024-12-31", 252], ["2026-07-04", 0], ["2026-07-06", 1], ["2021-12-31", 0], ["2022-01-03", 1], ["2023-06-20", 252]]


def grouped(rows):
    return {"status": "OK", "resultsCount": len(rows), "results": rows}


T = ["AAA", "BBB", "CCC", "DDD", "SPY", "LOW", "NEWB", "OTCX", "BRK.B", "TIEA", "TIEB", "NOV"]
LATEST = grouped([{"T": t, "c": c, "v": v, **({"otc": True} if t == "OTCX" else {})} for t, c, v in zip(
    T, [120.5, 60, 9.99, 5, 600, 4.99, 80, 50, 500.25, 20, 40, 33], [1e6, 2e6, 3e7, 8e5, 9e7, 9e9, 4e6, 1e6, 5e5, 2e6, 1e6, 0])])
MID = grouped([{"T": t, "c": c, "v": 1} for t, c in zip(T, [110, 66, 8, 5.5, 590, 5, 70, 40, 480, 22, 44, 30]) if t != "DDD"])
YEAR = grouped([{"T": t, "c": c, "v": 1} for t, c in zip(T, [55, 88, 0, 4, 500, 4, 1, 20, 400, 11, 22, 10]) if t not in ("NEWB", "CCC")])
BIG = [f"{chr(65 + i // 676)}{chr(65 + i // 26 % 26)}{chr(65 + i % 26)}" for i in range(1100)]
MARKETS = [
    {"latest": LATEST, "mid": MID, "year": YEAR, "common": [t for t in T if t != "SPY"]},
    {"latest": LATEST, "mid": MID, "year": YEAR, "common": []},
    {"latest": {"status": "ERROR", "error": "Unknown API Key"}, "mid": MID, "year": YEAR, "common": T},
    {"latest": LATEST, "mid": MID, "year": {"status": "OK", "resultsCount": 0, "results": []}, "common": T},
    {"latest": grouped([{"T": t, "c": 5 + i % 97, "v": 1000 + i * 7 % 1013} for i, t in enumerate(BIG)]),
     "mid": grouped([{"T": t, "c": 5 + i % 89, "v": 1} for i, t in enumerate(BIG)]),
     "year": grouped([{"T": t, "c": 5 + i % 83, "v": 1} for i, t in enumerate(BIG)]), "common": BIG},      # more than the list holds
]
PAGES = [
    {"status": "OK", "count": 3, "next_url": "https://api.massive.com/v3/reference/tickers?cursor=YWN0aXZlPXRydWU%3D&limit=1000",
     "results": [{"ticker": "AAPL", "type": "CS"}, {"ticker": "SPY", "type": "ETF"}, {"ticker": "BRK.B", "type": "CS"}, {"ticker": "X"}]},
    {"status": "OK", "next_url": "https://elsewhere.example/steal?cursor=abc", "results": [{"ticker": "A", "type": "CS"}]},
    {"status": "OK", "results": [{"ticker": "ZTS", "type": "CS"}]},
    {"status": "OK", "next_url": "not a url", "results": [{"ticker": "Z", "type": "CS"}]},
    {"status": "NOT_AUTHORIZED", "message": "Your plan doesn't include this."},
]
LISTED = {"session": "2099-01-05", "names": [["KO", 0.21, -0.03], ["F", -0.4, 0.05]]}
ONE = [[src, sym, n, to] for src in ("twelvedata", "massive", "fmp", "finnhub", "alphavantage") for sym, n in (("KO", 100), ("KO", 270), ("QQQ", 100), ("QQQ", 270))
       for to in ("", "2020-06-30", "2099-06-30")]
BARS = walk(270, 40)
WAVE = [[src, n, r] for src in ("twelvedata", "massive", "demo") for n in (100, 240, 260) for r in (False, True)]

JS = """([a]) => {
  const E = window.EWT, tryIt = f => { try { return {ok: true, value: f()}; } catch (e) { return {ok: false, error: e.message}; } };
  const words = v => ({have: v.have, ret: v.ret, last: v.last, rank: v.rank, fifth: v.fifth, scope: v.scope, n: v.n, session: v.session, why: v.why,
    band: E.momentumBand(v), note: E.momentumNote(v), against: E.momentumAgainst(v), sentence: E.momentumSentence(v),
    side: ['BUY', 'SELL', 'HOLD'].map(s => E.momentumSide(v, s))});
  const market = E.demoMarket();
  const out = {
    of: a.closes.map(c => E.momentumOf(c)),
    views: a.contexts.map(c => a.readings.map(m => words(E.momentumView(m, c)))),
    ranks: a.ranks.map(([below, n]) => { const r = E.momentumRank(1, Array.from({length: n}, (_, i) => i < below ? 0 : 1)); return [below, n, r, E.momentumFifth(r)]; }),
    pct: a.pct.map(([x, d]) => [x, d, E.momentumPct(x, d)]),
    group: a.group.map(n => [n, E.groupNum(n)]),
    fifths: E.MOM.FIFTHS, limits: [E.MOM.NEED, E.MOM.SKIP, E.MOM.MIN, E.MOM.TOP, E.MOM.FLOOR],
    demoMarket: market,
    demo: a.syms.map(sym => { const y = demoYear(sym).map(p => p.price), m = E.momentumOf(y);
      return {sym, bars: y.length, first: y[0], lead: E.demoLead(sym, 50, 5), ret: m.ret, last: m.last, rank: E.momentumRank(m.ret, market)}; }),
    holidays: Array.from({length: 16}, (_, i) => [2020 + i, E.marketHolidays(2020 + i)]),
    back: a.back.map(([d, n]) => [d, n, E.sessionBack(d, n)]),
    markets: a.markets.map(m => tryIt(() => marketFromGrouped(m.latest, m.mid, m.year, new Set(m.common)))),
    pages: a.pages.map(p => tryIt(() => commonFromPage(p))),
    wave: a.wave.map(([src, n, ranged]) => { const s = a.bars.slice(0, n).map(price => ({price})), w = waveBars(src, s, ranged); return [src, n, ranged, w.length, w[0].price]; }),
  };
  MARKET = {...a.listed, returns: a.listed.names.map(x => x[1])};
  out.one = a.one.map(([src, sym, n, to]) => { const m = momentumFor(src, sym, a.bars.slice(-n).map((price, i) => ({price, date: 'd' + i})), to);
    return [src, sym, n, to, {have: m.have, ret: m.ret, last: m.last, past: m.past, unadj: !!m.unadj, asOf: m.asOf, listed: !!m.listed,
      bars: m.bars ? [m.bars.length, m.bars[0].date] : null}]; });
  return out;
}"""

with sync_playwright() as pw:
    b = launch_browser(pw)
    page = b.new_page()
    page.goto(HTML.resolve().as_uri())
    page.wait_for_function("() => window.EWT && window.EWT.momentumOf")
    inputs = {"closes": CLOSES, "readings": READINGS, "contexts": CONTEXTS, "ranks": RANKS, "pct": PCT, "group": GROUP, "syms": SYMS,
              "back": BACK, "markets": MARKETS, "pages": PAGES, "listed": LISTED, "one": ONE, "bars": BARS, "wave": WAVE}
    got = page.evaluate(JS, [inputs])
    b.close()

doc = {"inputs": {k: inputs[k] for k in ("closes", "readings", "contexts", "markets", "pages", "listed", "bars")}, "expect": got}
OUT.write_text(json.dumps(doc, ensure_ascii=False, separators=(",", ":")).replace('],"', '],\n"').replace('},{', '},\n{') + "\n", encoding="utf-8")
print(f"wrote {OUT.name}: {sum(len(v) for v in got['views'])} worded readings, {len(got['demo'])} demo symbols, "
      f"{len(got['markets'])} market lists, {OUT.stat().st_size // 1024} KB")
