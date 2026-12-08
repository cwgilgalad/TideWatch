# The Graphite redesign: canvas sources

These three files are the source of the redesign canvas you approved on 2026-11-24:
<https://claude.ai/artifact/2YijfKk4Tk4FNKsgGdd1Fq> (private until you share it from its Share menu).
They are kept here so the spec survives in git. Until 2026-11-25 they existed only in the cloud
session's scratch space.

| File | Board | Size |
|---|---|---|
| `Main.dc.html` | Desktop at 1440: header, the *Scan setup* rail, the results table, the docked detail | 40 KB |
| `Phone.dc.html` | Phone at 390: the results list | 10 KB |
| `PhoneDetail.dc.html` | Phone at 390: one setup's detail, trade plan first | 14 KB |

**They are a spec, not app code.** They do not render on their own: they load a canvas runtime
(`support.js`) that is not here, and Inter from Google Fonts. Read them as text. Every colour, size
and spacing is an inline style, which is the point. `{{accent}}` is `#4C8DFF`, and `sc-for` /
`{{r.…}}` are template loops over the demo rows in the script at the bottom of `Main.dc.html`.

The plan for building it into the app, and what was measured for it, is [`PLAN.md`](PLAN.md) in this
folder. Delete the folder once the redesign has shipped and CLAUDE.md's palette and layout sections
describe it.
