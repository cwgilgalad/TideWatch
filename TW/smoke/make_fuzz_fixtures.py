#!/usr/bin/env python3
"""Capture ground-truth FUZZ fixtures from the original JavaScript engine.

Complements make_fixtures.py (which covers the 40 seeded demo symbols). This
generates a large, reproducible set of RANDOM and adversarial price series in
Python, runs each through window.EWT.analyze in headless Edge, and writes
fuzz_fixtures.json. The C# smoke suite replays it, so JS<->C# parity is checked
across hundreds of inputs — including cases near the zigzag threshold boundaries
that the 40 demo symbols never exercise.

Deterministic: the series come from a fixed RNG seed, so re-running reproduces
the same set. Re-run only when the JS engine itself changes.
"""
import datetime, json, math, pathlib, random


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
OUT = pathlib.Path(__file__).with_name("fuzz_fixtures.json")

SEED = 20260714
SETTINGS = [(6, 2), (3, 1), (10, 3), (6, 1), (4, 2)]  # cycled across cases


def random_walk(rng, n, start, vol, drift):
    """A multiplicative random walk, floored at 1 (matches the app's price floor)."""
    out, p = [], start
    for _ in range(n):
        p *= 1 + drift + (rng.random() - 0.5) * 2 * vol
        out.append(round(max(1.0, p), 4))
    return out


def build_cases():
    rng = random.Random(SEED)
    cases = []

    # --- random walks across a wide range of length / volatility / drift ---
    for i in range(140):
        n = rng.randint(8, 400)
        start = rng.uniform(3, 600)
        vol = rng.uniform(0.003, 0.08)          # spans below and well above the 6% threshold
        drift = rng.uniform(-0.01, 0.01)
        pct, depth = SETTINGS[i % len(SETTINGS)]
        cases.append({"id": f"walk{i:03d}", "series": random_walk(rng, n, start, vol, drift),
                      "pct": pct, "depth": depth})

    # --- adversarial / degenerate cases (all within the supported >=2-point domain) ---
    def add(id_, series, pct=6, depth=2):
        cases.append({"id": id_, "series": [round(float(x), 4) for x in series],
                      "pct": pct, "depth": depth})

    add("const50", [100.0] * 50)                                    # flat line — no pivots
    add("two_up", [100.0, 101.0])                                   # minimal up
    add("two_down", [100.0, 99.0])                                  # minimal down
    add("three", [100.0, 108.0, 101.0])
    add("ramp_up", [50 + k for k in range(60)])                     # strict monotonic
    add("ramp_down", [110 - k for k in range(60)])
    add("spike", [100.0] * 20 + [180.0] + [100.0] * 20)            # single outlier bar
    add("sawtooth", [100 + (12 if k % 2 else -12) for k in range(40)])
    add("tiny_vol", random_walk(random.Random(SEED + 1), 200, 100, 0.001, 0))   # below threshold
    add("huge_vol", random_walk(random.Random(SEED + 2), 200, 100, 0.15, 0))    # way above
    add("near_thresh", [100 * (1 + 0.059 * math.sin(k / 3)) for k in range(120)])  # oscillate ~5.9% vs 6%
    add("clean_impulse", [100, 126, 113, 157, 143, 190, 165])      # textbook 5-up + retrace, pct=6
    add("clean_impulse_fine", [100, 126, 113, 157, 143, 190, 165], pct=3, depth=3)

    # Draw a pivot path as fine multiplicative steps (~per_bar each) so the series' realized
    # volatility ≈ per_bar and the adaptive threshold lands near the app default (~6%). Needed
    # for cases that must be detected at a specific degree, since fix #3 normalizes the threshold
    # by volatility (a sparse path of huge bars would clamp to the 2x ceiling and coarsen away).
    def stepped(pivot_prices, per_bar=0.010):
        out = [round(pivot_prices[0], 4)]
        for a, b in zip(pivot_prices, pivot_prices[1:]):
            n = max(1, round(abs(math.log(b / a)) / math.log(1 + per_bar)))
            for k in range(1, n + 1):
                out.append(round(a * (b / a) ** (k / n), 4))
        return out

    # Waves 1-4 up; the wave-4 low (140) is confirmed by a ~6.4% rebound to 149, then price pulls
    # back to 141.5 — only +1.1% above q4, inside the turn buffer. Drawn as fine ~1% steps so the
    # adaptive threshold stays ~5.7%. Exercises fix #4: this must NOT register as "approaching"
    # (a marginal tick above q4 is not a confirmed turn into wave 5). Without the buffer it would.
    add("marginal_turn", stepped([100, 130, 115, 160, 140, 149, 141.5]), pct=6, depth=2)

    # --- DATED cases (2026-11-20) -------------------------------------------------------
    # Every case above is undated, so until now no fixture exercised a single date: not the
    # wave-4/wave-5 dates, not the runner-up's span, and not the calendar-anchored volatility
    # window the adaptive threshold now reads (volWindow / VolWindow). These carry business-day
    # dates. They use their OWN generator, appended after everything above, so every earlier
    # case stays byte-identical — the proof that the dated path changed nothing undated.
    drng = random.Random(SEED + 1120)

    def bdays(end_iso, n):
        """n business days ending on end_iso (inclusive), oldest first."""
        d = datetime.date.fromisoformat(end_iso)
        out = []
        while len(out) < n:
            if d.weekday() < 5:
                out.append(d.isoformat())
            d -= datetime.timedelta(days=1)
        return out[::-1]

    def add_dated(id_, series, dates, pct=6, depth=2):
        assert len(series) == len(dates)
        cases.append({"id": id_, "series": [round(float(x), 4) for x in series], "dates": dates,
                      "pct": pct, "depth": depth})

    ends = ["2026-11-20", "2026-11-02", "2026-10-30", "2026-06-01", "2026-02-27", "2025-12-31"]
    for i in range(18):
        n = drng.randint(70, 520)
        start = drng.choice([0.37, 2.4, 7.5, 38, 140, 410]) * drng.uniform(0.8, 1.25)
        vol = drng.uniform(0.006, 0.05)
        drift = drng.uniform(-0.004, 0.004)
        pct, depth = SETTINGS[i % len(SETTINGS)]
        prices, p = [], start
        for _ in range(n):
            p *= 1 + drift + (drng.random() - 0.5) * 2 * vol
            prices.append(max(0.01, p))
        add_dated(f"dated{i:02d}", prices, bdays(ends[i % len(ends)], n), pct, depth)

    # the edges of the volatility window itself
    base = [100 * (1 + 0.09 * math.sin(k / 6)) * (1 + 0.002 * k) for k in range(260)]
    add_dated("dated_month_day1", base, bdays("2026-12-01", 260))           # current month = 1 bar
    add_dated("dated_two_months", base[:55], bdays("2026-11-20", 55))      # too short: whole-window fallback
    june = [d for d in bdays("2026-11-20", 200) if d >= "2026-06-01"]          # starts ON a month's first bar
    add_dated("dated_starts_on_1st", base[:len(june)], june)
    hole = bdays("2026-11-20", 200)
    hole[120] = None                                                        # a date-less bar mid-series
    add_dated("dated_hole", base[:200], hole)
    add_dated("dated_penny", [b / 1000 for b in base], bdays("2026-11-20", 260))
    # textbook structures on real calendar dates, so the stage-defining dates have a cross-engine check
    ap = stepped([100, 130, 115, 160, 140, 153])
    add_dated("dated_approach", ap, bdays("2026-11-20", len(ap)))
    cp = stepped([100, 130, 115, 165, 145, 182, 166])
    add_dated("dated_complete", cp, bdays("2026-11-20", len(cp)))

    return cases


CASES = build_cases()

JS = """(cases) => cases.map(c => {
  const series = c.series.map((p, i) => (c.dates ? {price: p, date: c.dates[i]} : {price: p}));
  const a = window.EWT.analyze(series, {pct: c.pct, depth: c.depth});
  return {
    id: c.id, pct: c.pct, depth: c.depth, series: c.series, ...(c.dates ? {dates: c.dates} : {}),
    w5date: a.w5date == null ? null : a.w5date, w4date: a.w4date == null ? null : a.w4date,
    pivots: a.pivots.map(p => ({i: p.i, price: p.price, type: p.type, prov: !!p.provisional})),
    stage: a.stage, signal: a.signal, strength: a.strength,
    evidenceSetup: a.evidence ? a.evidence.setup : null,
    confidence: a.confidence, wavePosition: a.wavePosition, tentative: !!a.tentative,
    subwaveGroups: a.subwaves.length,
    w5target: a.w5target == null ? null : a.w5target,
    rules: a.rules.map(r => ({name: r.name, pass: r.pass})),
  };
})"""

from playwright.sync_api import sync_playwright

with sync_playwright() as pw:
    b = launch_browser(pw)
    page = b.new_page()
    page.goto(HTML.resolve().as_uri())
    page.wait_for_function("() => window.EWT && window.EWT.analyze")
    rows = page.evaluate(JS, CASES)
    b.close()

OUT.write_text(json.dumps(rows, indent=1, ensure_ascii=False), encoding="utf-8")
stages, signals = {}, {}
for r in rows:
    stages[r["stage"]] = stages.get(r["stage"], 0) + 1
    signals[r["signal"]] = signals.get(r["signal"], 0) + 1
print(f"wrote {len(rows)} fuzz fixtures -> {OUT.name}")
print(f"  stages:  {stages}")
print(f"  signals: {signals}")
