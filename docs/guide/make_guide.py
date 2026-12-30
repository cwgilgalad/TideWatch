#!/usr/bin/env python3
"""Build TideWatch's in-app guide for both apps from docs/guide/guide.md.

  python3 docs/guide/make_guide.py            # rewrite both outputs
  python3 docs/guide/make_guide.py --check    # exit 1 if either output is out of date

Outputs
  tidewatch-elliott-scanner.html   the GUIDE array between  /* GUIDE:BEGIN */ and /* GUIDE:END */
  TW/source/GuideContent.cs        the chapters for the Windows Help ▸ Investing 101 guide window

Standard library only, so it runs anywhere Python 3.8+ does. The syntax is described at the top of
guide.md. Lines marked @web or @win go to one app only; {TOKENS} become each app's own wording.
"""
import html
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "docs" / "guide" / "guide.md"
HTML_FILE = ROOT / "tidewatch-elliott-scanner.html"
CS_FILE = ROOT / "TW" / "source" / "GuideContent.cs"
BEGIN, END = "/* GUIDE:BEGIN */", "/* GUIDE:END */"

# Words that differ between the two apps. Values may use the same inline markup as guide.md.
TOKENS = {
    "web": {
        "UNI": "Universe",
        "EXP": "Explore",
        "SRC": "The **Sources & self-check** section of the rail",
        "ALT": "Alternate count",
        "LEVELS": "**Fifth-wave price projections** (or **Retracement levels, as prices** for a completed five)",
        "EXPORT": "The **Export these matches as CSV** link under the results",
        "BATCH": "Per batch",
        "DATED": "Dated after / before",
        "CHAN": "channel target",
        "KEYS": "",
    },
    "win": {
        "UNI": "Scan a Universe",
        "EXP": "Explore a Stock",
        "SRC": "**Scan ▸ Data sources and API keys…** (or the rail's **Data sources & free limits · self-check** button)",
        "ALT": "The other count",
        "LEVELS": "**Fibonacci levels**",
        "EXPORT": "The **Export CSV** button (or **Ctrl+E**)",
        "BATCH": "Names per batch",
        "DATED": "Pattern dated after / before",
        "CHAN": "channel rail",
        "KEYS": "",
    },
}
TRY_ACTS = {"demo", "explore", "sources"}


class GuideError(Exception):
    pass


def parse(text, app):
    """Return [(part, id, title, blocks)] for one app. A block is (kind, payload)."""
    text = re.sub(r"<!--.*?-->", "", text, flags=re.S)
    chapters, part, cur = [], None, None
    para, lst, table, call = [], None, None, None

    def flush():
        nonlocal para, lst, table, call
        if para:
            cur[3].append(("p", " ".join(para)))
        if lst:
            cur[3].append(lst)
        if table:
            cur[3].append(("table", table))
        if call:
            cur[3].append(call)
        para, lst, table, call = [], None, None, None

    def sub(s):
        def rep(m):
            k = m.group(1)
            if k not in TOKENS[app]:
                raise GuideError(f"unknown token {{{k}}}")
            return TOKENS[app][k]
        return re.sub(r"\{([A-Z]+)\}", rep, s)

    for n, raw in enumerate(text.splitlines(), 1):
        line = raw.rstrip()
        if line.startswith("@web ") or line.startswith("@win "):
            if line[1:4] != app:
                continue
            line = line[5:]
        if not line.strip():
            if cur:
                flush()
            continue
        if line.startswith("% "):
            if cur:
                flush()
            part = line[2:].strip()
            continue
        if line.startswith("# "):
            if cur:
                flush()
            m = re.match(r"# ([a-z0-9]+) \| (.+)$", line)
            if not m or part is None:
                raise GuideError(f"line {n}: a chapter needs '# id | Title' inside a % part")
            cur = (part, m.group(1), sub(m.group(2)), [])
            chapters.append(cur)
            continue
        if cur is None:
            raise GuideError(f"line {n}: text before the first chapter")
        if line.strip() == "{KEYS}":
            flush()
            cur[3].append(("keys", ""))
            continue
        line = sub(line)
        if line.startswith("## "):
            flush()
            cur[3].append(("h", line[3:].strip()))
        elif line.startswith("- "):
            if lst is None or lst[0] != "ul":
                flush()
                lst = ("ul", [])
            lst[1].append(line[2:].strip())
        elif re.match(r"\d+\. ", line):
            if lst is None or lst[0] != "ol":
                flush()
                lst = ("ol", [])
            lst[1].append(line.split(". ", 1)[1].strip())
        elif line.startswith("|"):
            cells = [c.strip() for c in line.strip().strip("|").split("|")]
            if table is None:
                flush()
                table = []
            elif len(cells) != len(table[0]):
                raise GuideError(f"line {n}: table row has {len(cells)} cells, header has {len(table[0])}")
            table.append(cells)
        elif line.startswith("> ") or line.startswith("! "):
            kind = "key" if line[0] == ">" else "caution"
            if call is None or call[0] != kind:
                flush()
                call = (kind, line[2:].strip())
            else:
                call = (kind, call[1] + " " + line[2:].strip())
        elif line.startswith("[[try:"):
            m = re.match(r"\[\[try:([a-z]+)\|(.+)\]\]$", line)
            if not m or m.group(1) not in TRY_ACTS:
                raise GuideError(f"line {n}: bad try button")
            flush()
            if app == "web":
                cur[3].append(("try", (m.group(1), m.group(2))))
        else:
            if lst is not None or table is not None or call is not None:
                flush()
            para.append(line.strip())
    if cur:
        flush()
    ids = [c[1] for c in chapters]
    dup = {i for i in ids if ids.count(i) > 1}
    if dup:
        raise GuideError(f"duplicate chapter ids: {sorted(dup)}")
    return chapters


# ---------- web ----------
def inline_html(s):
    s = html.escape(s, quote=False)
    s = re.sub(r"`([^`]+)`", r"<code>\1</code>", s)
    s = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", s)
    s = re.sub(r"(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])", r"<i>\1</i>", s)
    return s


def block_html(kind, pay):
    if kind == "p":
        return f"<p>{inline_html(pay)}</p>"
    if kind == "h":
        return f"<h4>{inline_html(pay)}</h4>"
    if kind in ("ul", "ol"):
        return f"<{kind}>" + "".join(f"<li>{inline_html(i)}</li>" for i in pay) + f"</{kind}>"
    if kind == "table":
        head = "".join(f"<th>{inline_html(c)}</th>" for c in pay[0])
        rows = "".join("<tr>" + "".join(f"<td>{inline_html(c)}</td>" for c in r) + "</tr>" for r in pay[1:])
        return f'<div class="g-tw"><table><thead><tr>{head}</tr></thead><tbody>{rows}</tbody></table></div>'
    if kind == "key":
        return f'<p class="g-call g-key"><b>Key idea</b> {inline_html(pay)}</p>'
    if kind == "caution":
        return f'<p class="g-call g-caution"><b>Caution</b> {inline_html(pay)}</p>'
    if kind == "try":
        act, label = pay
        return f'<p class="g-try"><button type="button" data-guide-act="{act}">{inline_html(label)}</button></p>'
    if kind == "keys":
        return ""
    raise GuideError(kind)


def web_js(chapters):
    items = []
    for part, cid, title, blocks in chapters:
        items.append({"id": cid, "part": part, "title": inline_html(title).replace("<b>", "").replace("</b>", ""),
                      "html": "".join(block_html(k, p) for k, p in blocks)})
    body = json.dumps(items, ensure_ascii=False, indent=0, separators=(",", ":"))
    # Keep "</" out of the inline script so no chapter can close the <script> element.
    body = body.replace("</", "<\\/")
    return f"{BEGIN}\nconst GUIDE={body};\n{END}"


# ---------- Windows ----------
def cs_str(s):
    return '"' + s.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n") + '"'


def cs_block(kind, pay):
    k = {"p": "Para", "h": "Heading", "ul": "Bullets", "ol": "Steps", "table": "Table",
         "key": "KeyIdea", "caution": "Caution", "keys": "Shortcuts"}[kind]
    if kind in ("ul", "ol"):
        text = "\n".join(pay)
    elif kind == "table":
        for r in pay:
            for c in r:
                if "\t" in c:
                    raise GuideError("tab in a table cell")
        text = "\n".join("\t".join(r) for r in pay)
    else:
        text = pay
    return f"new(BlockKind.{k}, {cs_str(text)})"


def win_cs(chapters):
    out = [
        "// <auto-generated>",
        "// Built by docs/guide/make_guide.py from docs/guide/guide.md. Do not edit by hand:",
        "// change guide.md, run the script, and commit all three files.",
        "// </auto-generated>",
        "namespace Tidewatch;",
        "",
        "static class GuideContent",
        "{",
        "    public static readonly GuideChapter[] Chapters =",
        "    {",
    ]
    for part, cid, title, blocks in chapters:
        out.append(f"        new({cs_str(cid)}, {cs_str(part)}, {cs_str(title)}, new GuideBlock[]")
        out.append("        {")
        for k, p in blocks:
            out.append(f"            {cs_block(k, p)},")
        out.append("        }),")
    out += ["    };", "}", ""]
    return "\n".join(out)


def main():
    check = "--check" in sys.argv
    text = SRC.read_text(encoding="utf-8")
    web, win = parse(text, "web"), parse(text, "win")
    if [c[1] for c in web] != [c[1] for c in win]:
        raise GuideError("the two apps must have the same chapters")

    page = HTML_FILE.read_text(encoding="utf-8")
    a, b = page.find(BEGIN), page.find(END)
    if a < 0 or b < a:
        raise GuideError(f"{HTML_FILE.name} has no {BEGIN} … {END} block")
    new_page = page[:a] + web_js(web) + page[b + len(END):]
    new_cs = win_cs(win)

    stale = []
    if new_page != page:
        stale.append(HTML_FILE)
    if not CS_FILE.exists() or CS_FILE.read_text(encoding="utf-8") != new_cs:
        stale.append(CS_FILE)
    if check:
        for f in stale:
            print(f"out of date: {f.relative_to(ROOT)}")
        return 1 if stale else 0
    if HTML_FILE in stale:
        HTML_FILE.write_text(new_page, encoding="utf-8", newline="\n")
    if CS_FILE in stale:
        CS_FILE.write_text(new_cs, encoding="utf-8", newline="\n")
    print(f"{len(web)} chapters; updated: {', '.join(str(f.relative_to(ROOT)) for f in stale) or 'nothing'}")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except GuideError as e:
        print(f"guide: {e}", file=sys.stderr)
        sys.exit(2)
