"""TideWatch's icon: one drawing, written everywhere the program shows an icon.

    py docs/icon/make_icon.py            # draw the files and put the web copies into the HTML app
    py docs/icon/make_icon.py --check    # fail if any of them is not what this script draws

The mark is the thing the program looks for: waves 1 to 4 in cyan, wave 5 still to come in magenta,
and the tide under them. An original drawing by Varangian Forge, under the repository's MIT licence.

It is drawn here rather than in a paint program, so that the sizes cannot drift apart. The shapes
below are the ONE source. Edit them, run the script, look at preview.png, commit the lot. It uses
the standard library only: no image package, no browser.

Three cuts, because one drawing does not survive every size:
  large  (40 px and up)  five legs, the endpoint, two swells
  small  (20 to 39 px)   five legs, heavier, one swell
  tiny   (under 20 px)   five legs placed on the pixel grid by hand, flat water
"""
import base64
import math
import re
import struct
import sys
import zlib
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
HTML = REPO / "tidewatch-elliott-scanner.html"
ICO = REPO / "TW" / "source" / "Tidewatch.ico"

# The app's own palette (:root in the HTML, Theme.cs): violet-black ground, --trace, --neon.
TOP, BOTTOM = (0x2A, 0x1F, 0x4D), (0x0C, 0x08, 0x18)
EDGE = (0x54, 0x46, 0x86)
CYAN, NEON = (0x2A, 0xE0, 0xF0), (0xFF, 0x2D, 0x8F)

# Every measure is a fraction of the icon's side; y grows downward.
CUTS = {
    "large": dict(pts=[(.140, .640), (.300, .400), (.420, .535), (.625, .235), (.740, .375), (.850, .175)],
                  w=.074, radius=.225, edge=.012, dot=.062,
                  tide=[(.715, .040, .00, .34), (.800, .036, .42, .42)]),
    "small": dict(pts=[(.140, .660), (.310, .385), (.430, .550), (.625, .215), (.745, .390), (.860, .150)],
                  w=.092, radius=.205, edge=.0, dot=0,
                  tide=[(.790, .040, .10, .62)]),
    "tiny": dict(pts=[(1.9, 10.6), (4.6, 5.9), (7.0, 9.0), (9.9, 3.4), (12.0, 6.4), (14.1, 1.9)],
                 grid=16, w=1.75 / 16, radius=.19, edge=.0, dot=0,
                 tide=[(.815, .0, .0, .62)]),
}
for _c in CUTS.values():
    _g = _c.get("grid", 1)
    _c["pts"] = [(x / _g, y / _g) for x, y in _c["pts"]]

ICO_SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]


def cut_for(size):
    return CUTS["tiny" if size < 20 else "small" if size < 40 else "large"]


# ---------------------------------------------------------------- the drawing, pixel by pixel

def _seg(px, py, a, b):
    """Distance from a point to the segment a-b."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    t = max(0.0, min(1.0, ((px - a[0]) * dx + (py - a[1]) * dy) / (dx * dx + dy * dy)))
    return math.hypot(px - a[0] - t * dx, py - a[1] - t * dy)


def _cover(d):
    """How much of a pixel lies inside an edge that is d pixels away (negative is inside)."""
    return max(0.0, min(1.0, 0.5 - d))


def _mix(under, over, a):
    return tuple(u + (o - u) * a for u, o in zip(under, over))


def draw(size, square=False):
    """RGBA rows for one icon. square=True fills the corners: a phone cuts its own."""
    c, s = cut_for(size), float(size)
    pts = [(x * s, y * s) for x, y in c["pts"]]
    half, r, edge = c["w"] * s / 2, c["radius"] * s, max(c["edge"] * s, 1.0 if c["edge"] else 0)
    rows = []
    for j in range(size):
        row, y = bytearray(), j + 0.5
        for i in range(size):
            x = i + 0.5
            # the tile: a rounded square, distance to its edge
            qx, qy = abs(x - s / 2) - (s / 2 - r), abs(y - s / 2) - (s / 2 - r)
            tile = math.hypot(max(qx, 0), max(qy, 0)) + min(max(qx, qy), 0) - r
            alpha = 1.0 if square else _cover(tile)
            if alpha <= 0:
                row += b"\0\0\0\0"
                continue
            col = _mix(TOP, BOTTOM, y / s)
            # the tide: swells across the foot of the tile, each (level, height, phase, strength)
            for level, height, phase, strength in c["tide"]:
                top = _swell(level, height, phase, x / s) * s
                col = _mix(col, CYAN, strength * _cover(top - y) * (1 - .55 * max(0.0, (y - top) / (s - top))))
            if edge and not square:
                col = _mix(col, EDGE, _cover(-tile - edge))
            # wave 5 first, so waves 1 to 4 keep a clean round end where the two meet
            d5, d4 = _seg(x, y, pts[4], pts[5]), min(_seg(x, y, pts[k], pts[k + 1]) for k in range(4))
            if size >= 40 or d5 < d4:   # small sizes: one colour per pixel, or the join goes grey
                col = _mix(col, NEON, _cover(d5 - half))
            if c["dot"]:
                col = _mix(col, NEON, _cover(math.hypot(x - pts[5][0], y - pts[5][1]) - c["dot"] * s))
            if size >= 40 or d4 <= d5:
                col = _mix(col, CYAN, _cover(d4 - half))
            row += bytes(int(v + 0.5) for v in col) + bytes([int(alpha * 255 + 0.5)])
        rows.append(bytes(row))
    return rows


def _swell(level, height, phase, x):
    """The water line at x: one and a quarter waves across the tile."""
    return level + height * math.sin(2 * math.pi * (1.25 * x + phase))


def svg():
    """The large cut as SVG, for anywhere that takes one (the README, a web page, print)."""
    c, s = CUTS["large"], 512
    n = lambda v: f"{v * s:.1f}".rstrip("0").rstrip(".")
    rgb = lambda t: "#%02x%02x%02x" % t
    line = lambda pts: "M" + " L".join(f"{n(x)} {n(y)}" for x, y in pts)
    water = fades = ""
    for k, (level, height, phase, strength) in enumerate(c["tide"]):
        top = [(i / 48, _swell(level, height, phase, i / 48)) for i in range(49)]
        water += (f'  <path d="{line(top)} V{s} H0 Z" fill="url(#w{k})"/>\n')
        fades += (f'    <linearGradient id="w{k}" gradientUnits="userSpaceOnUse" x1="0" y1="{n(level)}" x2="0" y2="{s}">'
                  f'<stop stop-color="{rgb(CYAN)}" stop-opacity="{strength}"/>'
                  f'<stop offset="1" stop-color="{rgb(CYAN)}" stop-opacity="{strength * .45:.3f}"/></linearGradient>\n')
    e = c["edge"]
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {s} {s}" role="img" aria-label="TideWatch">
  <!-- TideWatch's icon, by Varangian Forge (MIT). Written by docs/icon/make_icon.py: edit that, not this. -->
  <defs>
    <linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop stop-color="{rgb(TOP)}"/><stop offset="1" stop-color="{rgb(BOTTOM)}"/></linearGradient>
{fades}    <clipPath id="t"><rect width="{s}" height="{s}" rx="{n(c["radius"])}"/></clipPath>
  </defs>
  <g clip-path="url(#t)">
  <rect width="{s}" height="{s}" fill="url(#g)"/>
{water}  </g>
  <rect x="{n(e / 2)}" y="{n(e / 2)}" width="{n(1 - e)}" height="{n(1 - e)}" rx="{n(c["radius"] - e / 2)}" fill="none" stroke="{rgb(EDGE)}" stroke-width="{n(e)}"/>
  <g fill="none" stroke-width="{n(c["w"])}" stroke-linecap="round" stroke-linejoin="round">
    <path d="{line(c["pts"][4:])}" stroke="{rgb(NEON)}"/>
    <path d="{line(c["pts"][:5])}" stroke="{rgb(CYAN)}"/>
  </g>
  <circle cx="{n(c["pts"][5][0])}" cy="{n(c["pts"][5][1])}" r="{n(c["dot"])}" fill="{rgb(NEON)}"/>
</svg>
'''


# ---------------------------------------------------------------- the file formats

def png(rows):
    """RGBA rows as a PNG. Every row uses the Up filter, which suits a vertical gradient."""
    width, raw, above = len(rows[0]) // 4, bytearray(), bytes(len(rows[0]))
    for row in rows:
        raw += b"\x02" + bytes((a - b) & 255 for a, b in zip(row, above))
        above = row

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, len(rows), 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + chunk(b"IEND", b""))


def unpng(data):
    """The pixels of a PNG that png() wrote."""
    at, packed, width = 8, b"", 0
    while at < len(data):
        n, kind = struct.unpack(">I4s", data[at:at + 8])
        if kind == b"IHDR":
            width = struct.unpack(">I", data[at + 8:at + 12])[0]
        if kind == b"IDAT":
            packed += data[at + 8:at + 8 + n]
        at += n + 12
    raw, step, out, above = zlib.decompress(packed), width * 4 + 1, bytearray(), bytes(width * 4)
    for k in range(0, len(raw), step):
        if raw[k] != 2:
            raise ValueError("not written by this script")
        above = bytes((a + b) & 255 for a, b in zip(raw[k + 1:k + step], above))
        out += above
    return bytes(out)


def ico(pictures):
    """A Windows icon. Up to 64 px as bitmaps, which every reader takes; PNG above that."""
    head, body = struct.pack("<HHH", 0, 1, len(pictures)), b""
    offset = 6 + 16 * len(pictures)
    for size, rows in pictures:
        if size > 64:
            data = png(rows)
        else:
            flipped = b"".join(bytes(b for i in range(0, len(r), 4) for b in (r[i + 2], r[i + 1], r[i], r[i + 3]))
                               for r in reversed(rows))
            mask = bytes((size + 31) // 32 * 4 * size)   # the alpha channel does the masking
            data = struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, len(flipped) + len(mask), 0, 0, 0, 0) + flipped + mask
        head += struct.pack("<BBBBHHII", size & 255, size & 255, 0, 0, 1, 32, len(data), offset + len(body))
        body += data
    return head + body


def unico(data):
    """Every picture's bytes, with the PNG ones unpacked."""
    out = b""
    for k in range(struct.unpack("<H", data[4:6])[0]):
        n, at = struct.unpack("<II", data[6 + 16 * k + 8:6 + 16 * k + 16])
        part = data[at:at + n]
        out += unpng(part) if part[:4] == b"\x89PNG" else part
    return out


# ---------------------------------------------------------------- where it goes

BEGIN, END = "<!-- ICON:BEGIN (written by docs/icon/make_icon.py) -->", "<!-- ICON:END -->"


def web_links(pngs):
    """The HTML app is one self-contained file, so its icons travel inside it."""
    tag = lambda rel, n, data: (f'<link rel="{rel}" ' + ('type="image/png" ' if rel == "icon" else "")
                                + f'sizes="{n}x{n}" href="data:image/png;base64,{base64.b64encode(data).decode()}">')
    return "\n".join([tag("icon", n, pngs[n]) for n in (16, 32, 48, 192)]
                     + [tag("apple-touch-icon", 180, pngs["phone"])])


def preview():
    """Every size, actual and enlarged, on a light and a dark ground: the sheet to look at."""
    sizes, width, band = [16, 20, 24, 32, 48], 1180, 300
    sheet = [bytearray(bytes(g) * width) for g in [(255, 255, 255, 255)] * band + [(32, 32, 32, 255)] * band]

    def put(rows, left, top, times=1):
        for j, row in enumerate(r for r in rows for _ in range(times)):
            line = sheet[top + j]
            for i in range(len(row) // 4):
                *rgb, a = row[4 * i:4 * i + 4]
                for t in range(times):
                    at = 4 * (left + i * times + t)
                    line[at:at + 3] = bytes(int(u + (o - u) * a / 255 + .5) for u, o in zip(line[at:at + 3], rgb))
    big, small = draw(256), [(n, draw(n)) for n in sizes]
    for top in (0, band):
        put(big, 22, top + 22)
        left = 310
        for n, rows in small:
            times = 160 // n
            put(rows, left, top + 22)
            put(rows, left, top + 100, times)
            left += n * times + 12
    return [bytes(r) for r in sheet]


def build():
    pics = {n: draw(n) for n in sorted({*ICO_SIZES, 192, 512})}
    pngs = {n: png(pics[n]) for n in (16, 32, 48, 192, 512)}
    pngs["phone"] = png(draw(180, square=True))
    html = HTML.read_bytes().decode("utf-8")
    newline = "\r\n" if "\r\n" in html else "\n"
    block = re.compile(re.escape(BEGIN) + ".*?" + re.escape(END), re.S)
    if len(block.findall(html)) != 1:
        sys.exit(f"{HTML.name}: expected one {BEGIN} ... {END}")
    html_new = block.sub(lambda _: (BEGIN + "\n" + web_links(pngs) + "\n" + END).replace("\n", newline), html)
    return {
        HERE / "tidewatch.svg": svg().encode(),
        HERE / "tidewatch-512.png": pngs[512],
        HERE / "preview.png": png(preview()),
        ICO: ico([(n, pics[n]) for n in ICO_SIZES]),
        HTML: html_new.encode("utf-8"),
    }


def plain(path, data):
    """What to compare: pixels, not compressed bytes, because zlib builds pack differently."""
    if path.suffix == ".png":
        return unpng(data)
    if path.suffix == ".ico":
        return unico(data)
    if path == HTML:
        text = data.decode("utf-8")
        block = text[text.index(BEGIN):text.index(END)]
        found = re.findall(r'rel="([a-z-]+)".*?sizes="(\d+)x\d+" href="data:image/png;base64,([^"]+)"', block)
        return b"".join(f"{rel}{n}".encode() + unpng(base64.b64decode(b)) for rel, n, b in found)
    return data.replace(b"\r\n", b"\n")


def same(a, b):
    """Equal, give or take one step of one colour channel (another machine's rounding)."""
    return len(a) == len(b) and all(abs(x - y) <= 1 for x, y in zip(a, b))


def main():
    check, stale = "--check" in sys.argv[1:], []
    for path, data in build().items():
        name = path.relative_to(REPO).as_posix()
        if not check:
            path.write_bytes(data)
            print(f"wrote {name} ({len(data):,} bytes)")
        elif not path.exists() or not same(plain(path, path.read_bytes()), plain(path, data)):
            stale.append(name)
    if stale:
        sys.exit("STALE: " + ", ".join(stale) + "\nRun: py docs/icon/make_icon.py")
    if check:
        print("icon: every copy matches docs/icon/make_icon.py")


if __name__ == "__main__":
    main()
