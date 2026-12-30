# The signal test: two rounds before the app may claim anything

A new setup type, filter, score or combination has to pass both rounds here before TideWatch calls it
strong, better, likely or an edge. The rule is in `CLAUDE.md`, under *How I like to work*. This folder
holds the rules written before each result, the frozen engine, the tools and what they found.

This is evidence about a tool, not advice on what to buy or sell.

## What it has found so far (2026-12-30)

| Question | Prices | Answer | Where |
|---|---|---|---|
| Do the four edges the app used to claim hold up? | 466 large US stocks, 1990–2015 | None of the four | `results/panel-a.txt` |
| Does any of 14 ideas beat the average stock after costs? The 200-day trend check and plain momentum are among them. | the same | One of 14 went on: the unconfirmed impulse, long | `results/gate1.txt` |
| Does that one hold on prices it was not chosen on? | other US stocks 2018–2023, and UK, euro area and Hong Kong stocks 2000–2023 | No: +0.9% a trade, 95% range −0.7% to +2.6% | `results/final.txt` |

The app prints the first of these on every card. `PatternRecord.Long` in `Core.cs` and `LONG_RECORD` in the
HTML engine are copied from `results/panel-a.json`, and the smoke suite fails when they differ.

**Every stock in all of this survived.** Companies that failed are missing, which flatters patterns that
buy a fall.

## Testing a new idea

1. **Write the rule down first.** Copy `PROTOCOL-IDEAS.md` to a new file, say what the idea is in one fixed
   rule, how many variants there are, and what counts as a pass. Commit it before any run.
2. **Add it to `IDEAS` in `tool/ideas.py`** as a new entry: side, wave call or `None`, rule, words. Leave the
   old ones in, so the correction for trying many ideas counts them too.
3. **Get the prices.** They are public and are not in this repository. Unpack the CRAN source package
   `qrmdata`, clone `skfolio-datasets`, then, from `tool/`:

       pip install rdata numpy
       python prepare_fresh_panels.py <qrmdata> <skfolio-datasets> <panels folder>

4. **Round one, screening:** `python run_ideas.py gate1 <panels folder> <a new results folder>`.
   To go on, it needs at least 200 trades, a gain above the average stock after costs that luck does not
   explain, the same sign in both halves of the period, and to be right more often than average. A wave idea
   also has to add something to plain price signals.
5. **Round two, once:** `python run_ideas.py final <panels folder> <the same results folder>`. It takes only
   what passed round one, and refuses to run twice into the same folder. It has to be above zero after costs
   in the US part *and* abroad.
6. **Report it either way.** Put the results in `results/`, and say in `CHANGELOG.md` what was tried.

**What each set has been used for.** Panel A has now screened 14 ideas, so it can only rule an idea out. The
round-two prices have been opened once, for the unconfirmed impulse. They stay closed for the 13 ideas that
failed round one, and a new idea gets one look. After a few looks they are no longer fresh, and new prices
are needed.

## If the wave engine changes

The records on the cards describe the engine that made them: v1.26.2, frozen in `engine/` with its hash.
Every wave count since is the same, and the fixtures prove it. After a change that moves a count:

1. Move `engine/` aside and run `python tool/freeze.py <the HTML app> --write`.
2. Run `python tool/study.py <panels folder>/panel_a.json --name "Panel A" --out results/panel-a`.
3. Copy the figures into both apps, fix the words where the answer changed, and re-capture
   `TW/smoke/make_record_fixtures.py`.

`tool/preflight.json` holds the old engine's answers on two made-up charts, and has to be made again too.

## The overnight run, with companies that failed

    py tool\overnight.py

This is the test that would settle it: 450 US stocks drawn at random, dead ones included. It needs a free
Tiingo key, typed only when the tool asks on your own computer. The key isn't shown or saved. It takes about
9.5 hours, nearly all of it waiting for Tiingo's free limits, and it can stop and restart. The rules are in
`PROTOCOL-PANEL-C.md` and `PROTOCOL-PANEL-C-IDEAS.md`. Keep `panel-c/` off GitHub: Tiingo's free data is for
your own use, and `.gitignore` leaves it out. **Not yet run by anyone.** Tested on Linux with a pretend
Tiingo, not on Windows, with Edge or with a real key.

## What is here

| Path | What it is |
|---|---|
| `PROTOCOL.md`, `PROTOCOL-PANEL-C.md` | the first test's rules, and the sample with dead companies |
| `PROTOCOL-IDEAS.md`, `PROTOCOL-PANEL-C-IDEAS.md` | the fourteen ideas, and the two that also run overnight |
| `engine/` | the frozen engine and its hash; the tools refuse to run if it changes |
| `tool/study.py`, `stats.py`, `runner.py` | the first test |
| `tool/ideas.py`, `run_ideas.py` | the two rounds for ideas |
| `tool/prepare_*.py` | build the price sets from the public packages |
| `tool/overnight.py`, `tiingo_study.py` | the overnight run |
| `tool/forward_log.py` | a weekly log of calls written down before their result is known; not scheduled |
| `tool/selftest*.py`, `luck.py`, `survivor_bias.py` | proof on made-up prices, and how often luck alone passes |
| `tests/` | the tools against a pretend provider, run in CI |
| `results/` | what the runs printed, and an independent check of round one |

The SHA-256 of `PROTOCOL.md` was recorded as `efe044ab…a789` before the first result, and that of
`PROTOCOL-IDEAS.md` as `a8ed43d6…6668` before the second. Both files are unchanged since.
