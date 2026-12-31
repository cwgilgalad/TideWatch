#!/usr/bin/env python3
"""Capture what both apps SAY about a pattern (since HTML v1.30.0 / Windows v1.26.0).

Neither engine fixture set can see any of this, because none of it feeds the count: the word for the way
a pattern points, the two test records of each kind of setup with every sentence made from them, and the
200-day trend. RecordSuite.cs replays the file against Core.cs, so the two apps print the same figures in
the same words, and checks the 1990 to 2015 figures against the test's own results file.

Re-run only if a record, its words or the trend change.
"""
import json, pathlib, random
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
OUT = pathlib.Path(__file__).with_name("record_fixtures.json")

rnd = random.Random(20261230)
def walk(n, p0, vol):
    out, p = [], p0
    for _ in range(n):
        out.append(round(p, 6))
        p *= 1 + rnd.uniform(-vol, vol)
    return out

# the edges: one close short of a reading, exactly enough, more than enough, level with its own average
# (which is not above it), and prices from a few thousand dollars to under a cent
TRENDS = {
    "empty": [], "one": [10.0], "short_199": walk(199, 50, .02), "exact_200": walk(200, 50, .02),
    "long_260": walk(260, 120, .02), "flat": [25.0] * 240, "just_above": [25.0] * 239 + [25.01],
    "just_below": [25.0] * 239 + [24.99], "big": walk(252, 4200, .015), "penny": walk(252, 0.8, .05),
    "sub_cent": walk(252, 0.004, .05),
}

JS = """(trends) => {
  const E = window.EWT, setups = Object.keys(E.CALIBRATION.setups);
  return {
    words: Object.fromEntries(['BUY', 'SELL', 'HOLD'].map(s => [s, E.patternWord(s)])),
    limits: E.RECORD_LIMITS,
    setups: setups.map(k => ({ setup: k, long: E.LONG_RECORD[k], found: E.recordFound(k),
                               recent: E.recordRecent(E.evidenceFor(k)), longText: E.recordLong(k) })),
    // a kind that never came up, and one with too few to read, whatever the tables hold today
    none: E.recordRecent({ setup: 'abc long', n: 0 }),
    few: E.recordRecent({ setup: 'abc short', n: 12, rate: 0.5, base: 0.457, lo: 0.25, hi: 0.75 }),
    trends: Object.fromEntries(Object.entries(trends).map(([k, c]) => {
      const t = E.trendOf(c); return [k, { closes: c, read: t, text: E.trendSentence(t, false) }]; })),
    unadjusted: E.trendSentence(E.trendOf([]), true),
  };
}"""

with sync_playwright() as pw:
    b = launch_browser(pw)
    page = b.new_page()
    page.goto(HTML.resolve().as_uri())
    page.wait_for_function("() => window.EWT && window.EWT.recordLong")
    got = page.evaluate(JS, TRENDS)
    b.close()

OUT.write_text(json.dumps(got, indent=1, ensure_ascii=False), encoding="utf-8")
print(f"wrote {OUT.name}: {len(got['setups'])} kinds of setup, {len(got['trends'])} trends")
