#!/usr/bin/env python3
"""The in-app guide, measured in a real browser (since HTML v1.27.0).

CLAUDE.md's standard for the HTML app is "measure the layout, don't eyeball it", at 1280x900 and at
390x844. This does that for the guide, and works it the way a person would, offline and in Demo mode:

  - it opens from the Guide pill and from the ? key, and ? typed into a text box stays text;
  - every chapter fits: nothing scrolls sideways except a wide table inside its own box;
  - contents list on a desktop, chapter menu on a phone, and touch-sized controls there;
  - search finds, marks and brings the first match into view;
  - "Run a demo scan now" fills the grid, and Escape over the detail panel closes only the guide;
  - the page's icons open at the sizes they claim, and the rail ends with the author's name;
  - the cards and the detail panel fit with momentum and the pattern's record on them, and the momentum
    filter redraws in place;
  - the self-check has green Guide and Momentum rows, and nothing reached the console or the network.

  python TW/smoke/guide_layout.py [folder for screenshots]

It exits 1 on any fault. Like the capture scripts it uses headless Edge, or Chromium when
TIDEWATCH_BROWSER=chromium.
"""
import os
import pathlib
import sys

from playwright.sync_api import sync_playwright

ROOT = pathlib.Path(__file__).resolve().parents[2]
HTML = ROOT / "tidewatch-elliott-scanner.html"
SIZES = {"desktop": (1280, 900), "phone": (390, 844)}
TOUCH = 44   # px, the size the rest of the phone layout uses for its controls


def launch_browser(pw):
    if os.environ.get("TIDEWATCH_BROWSER", "msedge").lower() == "chromium":
        return pw.chromium.launch(headless=True, executable_path=os.environ.get("TIDEWATCH_CHROMIUM") or None)
    return pw.chromium.launch(channel="msedge", headless=True)


# Everything in the open chapter that reaches past the article's right edge, tables' own boxes aside.
MEASURE = """() => {
  const art = document.querySelector('#guideart'), box = document.querySelector('#guidebox').getBoundingClientRect();
  const right = art.getBoundingClientRect().left + art.clientWidth;
  const out = [...art.querySelectorAll('*')].filter(e => !e.closest('.g-tw table') && e.getBoundingClientRect().right > right + 1)
    .map(e => e.tagName + ' ' + e.textContent.trim().slice(0, 40));
  return { box: [box.left, box.top, box.right, box.bottom].map(Math.round), artW: art.clientWidth, artScroll: art.scrollWidth,
    artH: art.clientHeight, page: document.documentElement.scrollWidth, over: out.slice(0, 3),
    wide: [...art.querySelectorAll('.g-tw')].filter(t => t.scrollWidth > t.clientWidth + 1).length,
    text: art.textContent.trim().length };
}"""


def run(browser, name, w, h, shots):
    fails, notes = [], []

    def ok(cond, what):
        if not cond:
            fails.append(f"{name}: {what}")

    ctx = browser.new_context(viewport={"width": w, "height": h}, is_mobile=name == "phone", has_touch=name == "phone")
    page = ctx.new_page()
    page.set_default_timeout(8000)
    noise = []
    page.on("console", lambda m: noise.append(f"console {m.type}: {m.text}") if m.type in ("error", "warning") else None)
    page.on("pageerror", lambda e: noise.append(f"page error: {e}"))
    page.on("request", lambda r: noise.append(f"request: {r.url[:80]}") if r.url.startswith("http") else None)

    def shot(tag):
        if shots:
            page.screenshot(path=str(shots / f"{name}-{tag}.png"))

    def is_open():
        return page.evaluate("() => document.querySelector('#guidescrim').classList.contains('open')")

    page.goto(HTML.resolve().as_uri())
    page.wait_for_function("() => window.EWT && document.querySelector('#guidepill')")
    page.evaluate("() => document.fonts.ready.then(() => true)")
    shot("0-first-screen")
    pill, ver = page.locator("#guidepill").bounding_box(), page.locator("#verpill").bounding_box()
    ok(pill["x"] >= 0 and pill["x"] + pill["width"] <= w, f"the Guide pill is off the screen {pill}")
    ok(pill["x"] + pill["width"] <= ver["x"] + 1 or pill["y"] + pill["height"] <= ver["y"] + 1, "the Guide pill overlaps the version pill")
    ok(page.evaluate("() => document.documentElement.scrollWidth") <= w, "the first screen scrolls sideways")

    # the icon and the author's name (since HTML v1.28.0): every embedded picture opens at the size its
    # link claims, and the credit is the last line of the rail, on one line, clear of the Scan bar
    icons = page.evaluate("""async () => Promise.all([...document.querySelectorAll('link[rel=icon],link[rel=apple-touch-icon]')].map(async l => {
        const i = new Image(); i.src = l.href; try { await i.decode(); } catch (_) {} return [l.sizes.value, i.naturalWidth + 'x' + i.naturalHeight]; }))""")
    ok(len(icons) == 5 and all(a == b for a, b in icons), f"the page's icons: {icons}")
    credit = page.locator("#credit")
    credit.evaluate("e => e.scrollIntoView({block: 'center'})")
    line, act = credit.bounding_box(), page.locator(".rail-act").bounding_box()
    ok("Varangian Forge" in credit.inner_text(), "the rail does not name the author")
    ok(line["x"] >= 0 and line["x"] + line["width"] <= w and line["height"] <= 40, f"the author's line does not fit: {line}")
    ok(line["y"] + line["height"] <= act["y"] + 1, f"the author's line is under the Scan bar: {line} {act}")
    notes.append(f"{len(icons)} icons, author's line {[round(line[k]) for k in ('x', 'y', 'width', 'height')]}")
    shot("0-author")
    page.evaluate("() => { window.scrollTo(0, 0); document.querySelector('.rail').scrollTop = 0; }")

    # the ways in, and Escape
    page.click("#guidepill")
    ok(is_open(), "the Guide pill does not open the guide")
    shot("1-start")
    page.keyboard.press("Escape")
    ok(not is_open(), "Escape does not close the guide")
    page.keyboard.press("?")
    ok(is_open(), "the ? key does not open the guide")
    page.click("#guideclose")
    ok(not is_open(), "the close button does not close the guide")
    box = page.locator("input[type=text]:visible, textarea:visible").first
    box.focus()
    page.keyboard.press("?")
    ok(not is_open() and "?" in box.input_value(), "? typed into a text box did not stay text")
    page.keyboard.press("Backspace")

    # every chapter, measured
    page.click("#guidepill")
    count = page.evaluate("() => GUIDE.length")
    ok(page.locator("#guidesel").is_visible() == (name == "phone"), "the chapter menu shows at the wrong size")
    ok(page.locator("#guidetoc").is_visible() == (name == "desktop"), "the contents list shows at the wrong size")
    while not page.locator("#guideprev").is_disabled():
        page.click("#guideprev")
    wide = 0
    for i in range(count):
        m = page.evaluate(MEASURE)
        cid = page.evaluate("i => GUIDE[i].id", i)
        ok(m["text"] > 100, f"'{cid}' shows no text")
        ok(m["artScroll"] <= m["artW"] + 1 and not m["over"], f"'{cid}' runs past the right edge: {m['over']}")
        ok(m["page"] <= w, f"the page scrolls sideways at '{cid}'")
        ok(m["box"][0] >= 0 and m["box"][1] >= 0 and m["box"][2] <= w and m["box"][3] <= h, f"the guide is bigger than the screen at '{cid}': {m['box']}")
        wide += m["wide"]
        if cid in ("impulse", "record", "sources", "invalidation"):
            shot(f"2-{cid}")
        if cid == "record":
            page.evaluate("() => [...document.querySelectorAll('#guideart h4')].find(e => e.textContent.includes('What the tests found')).scrollIntoView()")
            shot("2-record-findings")
        if i < count - 1:
            page.click("#guidenext")
    ok(page.locator("#guidenext").is_disabled(), "Next is still offered on the last chapter")
    notes.append(f"{count} chapters, guide {m['box']}, text column {m['artW']}x{m['artH']}, {wide} tables scroll in their own box")
    small = page.evaluate("""() => [...document.querySelectorAll('#guidebox button, #guidebox input, #guidebox select')]
        .filter(e => e.offsetParent).map(e => [e.id || e.textContent.trim().slice(0, 24), Math.round(e.getBoundingClientRect().height)])""")
    if name == "phone":
        ok(all(s[1] >= TOUCH for s in small), f"controls under {TOUCH}px tall: {[s for s in small if s[1] < TOUCH][:6]}")
        page.select_option("#guidesel", index=0)
        ok(page.locator("#guidepos").inner_text().startswith("1 of"), "the chapter menu does not change the chapter")
    else:
        page.click("#guidetoc button >> nth=2")
        ok(page.locator("#guidepos").inner_text().startswith("3 of"), "the contents list does not change the chapter")

    # search
    page.fill("#guidesearch", "truncated")
    found = page.locator("#guidefound").inner_text()
    seen = page.evaluate("""() => { const m = document.querySelector('#guideart mark'); if (!m) return null;
        const a = document.querySelector('#guideart').getBoundingClientRect(), r = m.getBoundingClientRect(); return r.top >= a.top && r.bottom <= a.bottom; }""")
    ok("mention" in found and not found.startswith("Nothing"), f"searching 'truncated' says {found!r}")
    ok(seen is True, "the first match is not marked and in view")
    ok(page.evaluate("() => document.documentElement.scrollWidth") <= w, "search results scroll the page sideways")
    if name == "phone":
        low = page.evaluate("() => Math.min(...[...document.querySelectorAll('#guidetoc button')].map(e => Math.round(e.getBoundingClientRect().height)))")
        ok(low >= TOUCH, f"search results are {low}px tall")
    shot("3-search")
    page.fill("#guidesearch", "zzqx")
    ok(page.locator("#guidefound").inner_text().startswith("Nothing"), "a search with no match does not say so")
    page.fill("#guidesearch", "")
    notes.append(found)

    # do what the first chapter says, then open the guide over the detail panel
    page.evaluate("() => showGuideChapter(0)")
    page.click("[data-guide-act=demo]")
    ok(not is_open(), "the demo button leaves the guide open")
    page.wait_for_selector(".card")
    page.wait_for_function("() => !document.querySelector('#run').dataset.busy")
    # momentum on the results (since HTML v1.29.0): one line on every card, nothing past an edge
    cards = page.evaluate("""() => [...document.querySelectorAll('.card')].map(c => { const m = c.querySelector('.mom'), C = c.getBoundingClientRect();
        return { sym: c.querySelector('.sym').textContent, rank: +m.querySelector('b').textContent, h: Math.round(m.getBoundingClientRect().height),
                 out: [...m.children].some(e => e.getBoundingClientRect().right > C.right - 4) }; })""")
    ok(len(cards) > 5 and all(not c["out"] and c["h"] <= 34 for c in cards), f"the momentum line does not fit its card: {[c for c in cards if c['out'] or c['h'] > 34][:3]}")
    ok(page.evaluate("() => document.documentElement.scrollWidth") <= w, "the results scroll the page sideways")
    shot("5-cards")
    page.evaluate("""() => { const c = document.querySelector('#momchips input[value=middle]'); c.checked = false; c.dispatchEvent(new Event('change', { bubbles: true })); }""")
    left = page.locator(".card").count()
    ok(left == sum(1 for c in cards if c["rank"] >= 80 or c["rank"] < 20), f"the Middle chip left {left} of {len(cards)} cards")
    ok("by momentum" in page.locator("#scanmeta").inner_text(), "the scan line does not count what the momentum filter hid")
    page.evaluate("""() => { const c = document.querySelector('#momchips input[value=middle]'); c.checked = true; c.dispatchEvent(new Event('change', { bubbles: true })); }""")
    notes.append(f"{len(cards)} cards, momentum lines {sorted({c['h'] for c in cards})}px tall")
    # the record of each kind of pattern (since HTML v1.30.0): on every card with a pattern, in full
    rec = page.evaluate("""() => [...document.querySelectorAll('.card')].map(c => { const m = c.querySelector('.record'), C = c.getBoundingClientRect();
        return { sym: c.querySelector('.sym').textContent, word: c.querySelector('.badge').textContent, rec: m ? m.innerText : null,
                 out: m ? [...m.children].some(e => e.getBoundingClientRect().right > C.right - 4 || e.scrollWidth > e.clientWidth + 1) : false }; })""")
    ok(all(c["word"] in ("Bullish", "Bearish", "No setup") for c in rec), f"a card's badge says something else: {[c['word'] for c in rec]}")
    ok(any(c["rec"] for c in rec) and all((c["rec"] is None) == (c["word"] == "No setup") for c in rec), f"a pattern has no record, or a card without one has it: {rec[:3]}")
    ok(not any(c["out"] for c in rec), f"the record runs past its card: {[c for c in rec if c['out']][:3]}")
    ok(all("1990–2015" in c["rec"] and "Surviving stocks only" in c["rec"] for c in rec if c["rec"]), "a record is missing its longer test or its limit")
    page.locator(".card").first.click()
    page.wait_for_selector("#drawer.open")
    page.wait_for_timeout(400)   # the panel slides in
    over = page.evaluate("""() => { const d = document.querySelector('#drawer'), R = d.getBoundingClientRect().left + d.clientWidth;
        return [...d.querySelectorAll('.half, .mhead, .mhead *, .sidebyside, .momt, .still svg, .badge')].filter(e => e.getBoundingClientRect().right > R + 1).map(e => e.className || e.tagName).slice(0, 3); }""")
    ok(not over and page.locator("#drawer .still svg").count() == 1, f"momentum in the detail panel runs past its edge: {over}")
    titles = page.evaluate("() => [...document.querySelectorAll('#drawer .section-t')].map(e => e.textContent)")
    ok("Track record of this kind of pattern" in titles and "Background: the 200-day trend" in titles, f"the detail panel has no record or no trend: {titles}")
    shot("6-detail")
    page.evaluate("() => [...document.querySelectorAll('#drawer .section-t')].find(e => e.textContent.startsWith('Track record')).scrollIntoView()")
    shot("7-detail-record")
    page.evaluate("() => { document.querySelector('#drawer').scrollTop = 0; }")
    page.click("#drawer [data-guide=detail]")
    ok(is_open() and page.evaluate("() => GUIDE[GUIDE_AT].id") == "detail", "'How to read this view' does not open its chapter")
    shot("4-over-detail")
    page.keyboard.press("Escape")
    ok(not is_open() and page.locator("#drawer.open").count() == 1, "Escape over the detail panel did not close only the guide")
    page.keyboard.press("Escape")
    ok(page.locator("#drawer.open").count() == 0, "a second Escape does not close the detail panel")
    ok(not noise, f"console or network: {noise[:4]}")

    # last, because the self-check is allowed to look at the providers
    page.evaluate("() => { document.querySelector('#srctable').open = true; }")
    page.click("#selfcheckbtn")
    for label in ("Momentum", "Guide"):
        row = page.locator("#selfcheck-results .scrow", has=page.locator(".lbl", has_text=label)).first
        row.wait_for()
        ok("ok" in (row.get_attribute("class") or "").split(), f"the self-check's {label} row: {row.inner_text()}")
    ctx.close()
    return fails, notes


def main():
    shots = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else None
    if shots:
        shots.mkdir(parents=True, exist_ok=True)
    bad = []
    with sync_playwright() as pw:
        b = launch_browser(pw)
        for name, (w, h) in SIZES.items():
            fails, notes = run(b, name, w, h, shots)
            print(f"{name} {w}x{h}: " + "; ".join(notes))
            bad += fails
        b.close()
    for f in bad:
        print("FAIL " + f)
    print("PASS: the guide fits and works at both sizes" if not bad else f"{len(bad)} faults")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
