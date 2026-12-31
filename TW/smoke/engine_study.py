#!/usr/bin/env python3
"""Does the engine know anything? A statistical study of the JS engine on the pinned real tape.

The other suites ask whether the engine is CORRECT: does it agree with its C# port, does it
contradict itself, does it find a structure planted where the answer is known. None of them asks
whether its output is WORTH ANYTHING — whether a bullish pattern is followed by anything different
from what follows a coin flip. That is the question a person putting money behind a scan is
actually asking, and it has an empirical answer. This tool measures it, four ways:

  1. Base rates vs a null model. How often does the scanner find "approaching" and "complete"
     setups on real tape — and how often on zero-drift random walks of similar
     volatility? If the two match, the detector cannot tell market structure from noise.
  2. Walk-forward forward returns. At every sampled day, analyze ONLY the trailing window a scan
     would have seen (no look-ahead), then measure what price did over the next 5/20/60 bars,
     signed by the call. Means are taken per symbol first, then across symbols, so one name
     cannot carry a result; the ± is the standard error across symbols.
  3. Trading the app's own levels. Every live setup the practitioner layer quotes (stop, target)
     is entered at that day's close and exited at its own stop, its own target, or after 60 bars,
     on closes. Win rate and mean R.
  4. Repaint. How often a CONFIRMED pivot changes when exactly one more bar arrives — the property
     a trader relies on when they act on yesterday's scan.

It reads the 40 stocks the engine was built with, so nothing here can show an edge. That takes
TW/signal-test/ (its README has the two rounds), and the rule for it is in CLAUDE.md.

It is a REPORT, not a pass/fail suite: an engine change that moves these numbers is a finding,
not a failure. Read the caveats it prints — 40 symbols chosen in 2026 are survivors, five years is
one regime, and samples every 5 bars against 20/60-bar horizons overlap.

    py TW/smoke/engine_study.py               # needs the pinned tape in TW/smoke/.yahoo_cache/
    py TW/smoke/engine_study.py --window 240 --step 5
"""
from __future__ import annotations
import argparse, json, math, pathlib, sys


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

STUDY = r"""
({tapes, win, step, walks, seed}) => {
  const E = window.EWT, out = {};
  const mean = a => a.reduce((x, y) => x + y, 0) / a.length;
  const across = bySym => {                     // per-symbol mean, then mean ± s.e. across symbols
    const m = Object.values(bySym).filter(a => a.length).map(mean);
    if (!m.length) return null;
    const mu = mean(m), se = m.length > 1 ? Math.sqrt(m.reduce((x, v) => x + (v - mu) ** 2, 0) / (m.length - 1) / m.length) : null;
    return { mu, se, syms: m.length, n: Object.values(bySym).reduce((x, a) => x + a.length, 0) };
  };

  // ---- 1. base rates: real tape vs zero-drift random walks ----
  const tally = () => ({ n: 0, approaching: 0, complete: 0, call: 0, conf: 0 });
  const add = (T, r) => { T.n++; if (r.stage !== 'other') T[r.stage]++; if (r.signal !== 'HOLD') T.call++;
                          T.conf += r.confidence; };
  const real = tally(), noise = tally();
  for (const tape of Object.values(tapes))
    for (let t = win + 20; t <= tape.length; t += step) add(real, E.analyze(tape.slice(t - win, t), { pct: 6 }));
  let s = seed >>> 0;
  const rnd = () => { s = (s + 0x6D2B79F5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s);
                      t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
  const gauss = () => { let u = 0; while (!u) u = rnd(); return Math.sqrt(-2 * Math.log(u)) * Math.cos(2 * Math.PI * rnd()); };
  for (let k = 0; k < walks; k++) {
    const sig = [0.008, 0.015, 0.025, 0.04][k % 4]; let p = 50; const w = [];
    for (let i = 0; i < win; i++) { p *= Math.exp(sig * gauss() - sig * sig / 2); w.push({ price: p }); }
    add(noise, E.analyze(w, { pct: 6 }));
  }
  out.baseRates = { real, noise };

  // ---- 2 + 3. walk-forward ----
  const H = [5, 20, 60], groups = {}, trades = {};
  const put = (g, sym, v) => { const G = groups[g] ||= {}; for (const h of H) ((G[h] ||= {})[sym] ||= []).push(v[h]); };
  for (const [sym, tape] of Object.entries(tapes)) {
    for (let t = win + 20; t + 60 <= tape.length; t += step) {
      const r = E.analyze(tape.slice(t - win, t), { pct: 6 });
      const p0 = tape[t - 1].price, fwd = {}; for (const h of H) fwd[h] = tape[t - 1 + h].price / p0 - 1;
      const sgn = r.signal === 'BUY' ? 1 : r.signal === 'SELL' ? -1 : 0;
      const adj = {}; for (const h of H) adj[h] = sgn ? sgn * fwd[h] : fwd[h];
      put('buy-and-hold baseline', sym, fwd);
      put(r.signal, sym, adj);
      if (sgn) put(`${r.signal} · ${r.evidence.setup}`, sym, adj);
      if (r.stage !== 'other') put(`stage ${r.stage} · ${r.signal}`, sym, adj);
      const k = r.risk;
      if (k && k.live && k.rr) {
        const risk = Math.abs(p0 - k.stop); let R = null;
        for (let j = 1; j <= 60; j++) { const px = tape[t - 1 + j].price;
          if (k.tradeUp ? px <= k.stop : px >= k.stop) { R = -Math.abs(px - p0) / risk; break; }
          if (k.tradeUp ? px >= k.target : px <= k.target) { R = Math.abs(px - p0) / risk; break; } }
        if (R === null) { const px = tape[t + 59].price; R = (k.tradeUp ? px - p0 : p0 - px) / risk; }
        (trades[`${r.stage} · ${k.tradeUp ? 'long' : 'short'}`] ||= []).push(R);
        (trades['every live setup'] ||= []).push(R);
      }
    }
  }
  out.walk = {};
  for (const [g, byH] of Object.entries(groups)) { out.walk[g] = {}; for (const h of H) out.walk[g][h] = across(byH[h]); }
  out.trades = {};
  for (const [g, R] of Object.entries(trades)) {
    const sorted = R.slice().sort((a, b) => a - b);
    out.trades[g] = { n: R.length, win: R.filter(x => x > 0).length / R.length, meanR: mean(R), medianR: sorted[Math.floor(R.length / 2)] };
  }

  // ---- 4. repaint: confirmed pivots, one bar later ----
  const ck = pv => pv.filter(p => !p.provisional).map(p => p.i + p.type);
  let steps = 0, grow = 0, roll = 0, flip = 0;
  for (const tape of Object.values(tapes)) {
    for (let t = win + 60; t < tape.length; t += 3) {
      steps++;
      const a0 = ck(E.analyze(tape.slice(t - win - 60, t), { pct: 6 }).pivots);
      const a1 = ck(E.analyze(tape.slice(t - win - 60, t + 1), { pct: 6 }).pivots).slice(0, a0.length);
      if (a0.join() !== a1.join()) grow++;
      const r0 = E.analyze(tape.slice(t - win, t), { pct: 6 }), r1 = E.analyze(tape.slice(t - win + 1, t + 1), { pct: 6 });
      const absC = (r, off) => r.pivots.filter(p => !p.provisional).map(p => (p.i + off) + p.type);
      const k0 = absC(r0, t - win).filter(x => parseInt(x) > t - win + 40 && parseInt(x) < t - 1);
      const k1 = absC(r1, t - win + 1).filter(x => parseInt(x) > t - win + 40 && parseInt(x) < t - 1);
      if (k0.join() !== k1.join()) roll++;
      if (r0.stage !== r1.stage || r0.signal !== r1.signal) flip++;
    }
  }
  out.repaint = { steps, grow, roll, flip };

  // ---- 5. evidence calibration: the counts the engines' CALIBRATION tables must hold ----
  // Did price move one swing threshold in the call's direction before one swing against it?
  // Log-symmetric barriers (a random walk scores 50%), 40 bars, else the sign of the move.
  const barrier = (tape, t0, dir, b) => {
    const p0 = tape[t0].price, up = Math.exp(b), dn = Math.exp(-b);
    for (let j = 1; j <= 40; j++) { const x = tape[t0 + j].price / p0;
      if (x >= up) return dir > 0 ? 1 : 0;
      if (x <= dn) return dir > 0 ? 0 : 1; }
    const last = tape[t0 + 40].price / p0;
    return (dir > 0 ? last > 1 : last < 1) ? 1 : 0;
  };
  // Counted per half — samples ending before 2024 [n1, k1], from 2024 on [n2, k2] — because one
  // regime can make an edge.
  const cal = { base: [0, 0, 0, 0], setups: {} };
  for (const k of Object.keys(E.CALIBRATION.setups)) cal.setups[k] = [0, 0, 0, 0];
  for (const tape of Object.values(tapes)) {
    for (let t = win + 20; t + 40 <= tape.length; t += step) {
      const s = tape.slice(t - win, t), r = E.analyze(s, { pct: 6 });
      const b = Math.log(1 + E.adaptiveThreshold(s, 6) / 100);
      const h = tape[t - 1].date < '2024-01-01' ? 0 : 2;
      cal.base[h]++; cal.base[h + 1] += barrier(tape, t - 1, +1, b);
      const key = r.evidence && r.evidence.setup;
      if (!key) continue;
      const c = cal.setups[key] ||= [0, 0, 0, 0];
      c[h]++; c[h + 1] += barrier(tape, t - 1, r.signal === 'BUY' ? 1 : -1, b);
    }
  }
  out.cal = cal;
  out.embedded = E.CALIBRATION;

  // ---- 6. subdivision: does a labeled wave carry its own five (or three) at the next degree? ----
  // Each wave of every labeled setup is re-read with zigzag at 0.45x the effective threshold, the
  // factor the engine's own `subdivide` uses, and its internal legs counted. Elliott's claim: motive
  // waves (1, 3, 5) in five, corrective waves (2, 4) in three. Real tape against the same zero-drift
  // walks as section 1.
  const legsOf = (s, piv, th) => piv.slice(0, -1).map((p, k) => {
    const seg = s.slice(p.i, piv[k + 1].i + 1);
    return seg.length < 3 ? 1 : Math.max(1, E.zigzag(seg, th * 0.45).length - 1);
  });
  const subT = () => ({ n: 0, textbook: 0, w3: 0, straight: 0, legs: [0, 0, 0, 0, 0], legN: [0, 0, 0, 0, 0] });
  const subAdd = (T, s, r) => {
    const st = r.displayStruct; if (!st || r.stage === 'other') return null;
    const L = legsOf(s, st.pivots, E.adaptiveThreshold(s, 6));
    const motive = L.filter((_, k) => k % 2 === 0), corr = L.filter((_, k) => k % 2 === 1);
    const tb = motive.every(x => x === 5) && corr.every(x => x === 3);
    T.n++; if (tb) T.textbook++; if (L[2] >= 5) T.w3++; if (L.includes(1)) T.straight++;
    L.forEach((x, k) => { T.legs[k] += x; T.legN[k]++; });
    return { tb, w3: L[2] >= 5 };
  };
  const sub = { real: subT(), noise: subT(), w3: { yes: [0, 0], no: [0, 0] } };
  for (const tape of Object.values(tapes))
    for (let t = win + 20; t + 40 <= tape.length; t += step) {
      const s = tape.slice(t - win, t), r = E.analyze(s, { pct: 6 });
      const f = subAdd(sub.real, s, r);
      if (!f || r.signal === 'HOLD') continue;
      const o = sub.w3[f.w3 ? 'yes' : 'no'];
      o[0]++; o[1] += barrier(tape, t - 1, r.signal === 'BUY' ? 1 : -1, Math.log(1 + E.adaptiveThreshold(s, 6) / 100));
    }
  s = (seed ^ 0x5EED) >>> 0;
  for (let k = 0; k < walks; k++) {
    const sig = [0.008, 0.015, 0.025, 0.04][k % 4]; let p = 50; const w = [];
    for (let i = 0; i < win; i++) { p *= Math.exp(sig * gauss() - sig * sig / 2); w.push({ price: p }); }
    subAdd(sub.noise, w, E.analyze(w, { pct: 6 }));
  }
  out.sub = sub;
  return out;
}
"""


def pct(x: float) -> str:
    return f"{x * 100:6.2f}%"


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--window", type=int, default=240, help="bars a scan sees (Twelve Data's default is 240)")
    ap.add_argument("--step", type=int, default=5, help="sample every N bars")
    ap.add_argument("--walks", type=int, default=8000, help="random walks for the null model")
    ap.add_argument("--seed", type=int, default=20261120)
    ap.add_argument("--check", action="store_true",
                    help="exit 1 if the engines' CALIBRATION table no longer matches what this tape measures (for CI)")
    ap.add_argument("--calibrate", action="store_true",
                    help="print the CALIBRATION blocks to paste into the JS engine and Core.cs")
    args = ap.parse_args()

    tapes = {p.stem: json.loads(p.read_text()) for p in sorted(CACHE.glob("*.json"))}
    if not tapes:
        print(f"no pinned tape in {CACHE} — run yahoo_soak.py once with network to fill it")
        return 2
    bars = sum(len(t) for t in tapes.values())
    print(f"tape: {len(tapes)} symbols, {bars:,} real daily bars · window {args.window} · every {args.step} bars · pct 6\n", flush=True)

    from playwright.sync_api import sync_playwright
    with sync_playwright() as pw:
        b = launch_browser(pw)
        page = b.new_page()
        page.goto(HTML.resolve().as_uri())
        page.wait_for_function("() => window.EWT && window.EWT.analyze")
        res = page.evaluate(STUDY, {"tapes": tapes, "win": args.window, "step": args.step,
                                    "walks": args.walks, "seed": args.seed})
        b.close()

    def rates(T):
        n = T["n"]
        return (f"approaching {pct(T['approaching'] / n)} · complete {pct(T['complete'] / n)} · "
                f"BUY/SELL {pct(T['call'] / n)} · mean confidence {T['conf'] / n:.3f}")
    print("1. BASE RATES — does the detector tell market structure from noise?")
    print(f"   real tape     {rates(res['baseRates']['real'])}  (n={res['baseRates']['real']['n']:,})")
    print(f"   random walks  {rates(res['baseRates']['noise'])}  (n={res['baseRates']['noise']['n']:,})\n")

    print("2. WALK-FORWARD — return over the next N bars, signed by the call (BUY +, SELL −).")
    print("   Positive = the call was right. Per-symbol means, then mean ± s.e. across symbols.")
    print(f"   {'group':<34}{'n':>6}   {'5 bars':>17}   {'20 bars':>17}   {'60 bars':>17}")
    order = sorted(res["walk"], key=lambda g: (g != "buy-and-hold baseline", g))
    for g in order:
        row = res["walk"][g]
        n = row["5"]["n"] if row.get("5") else 0
        cols = []
        for h in ("5", "20", "60"):
            c = row.get(h)
            cols.append(f"{pct(c['mu'])} ± {c['se'] * 100:4.2f}%" if c and c["se"] is not None else f"{'—':>17}")
        print(f"   {g:<34}{n:>6}   " + "   ".join(cols))
    print()

    print("3. TRADING THE APP'S OWN LEVELS — enter at the scan's close, exit at its stop / target / 60 bars.")
    for g, t in sorted(res["trades"].items()):
        print(f"   {g:<24} n={t['n']:>5}   win {t['win'] * 100:5.1f}%   mean R {t['meanR']:+.3f}   median R {t['medianR']:+.3f}")
    print()

    rp = res["repaint"]
    print("4. REPAINT — one more bar arrives; did history change?")
    print(f"   confirmed pivots changed, growing window        {rp['grow'] / rp['steps'] * 100:5.2f}% of {rp['steps']:,} steps"
          "   (only the adaptive threshold moves here)")
    print(f"   confirmed pivots changed, rolling {args.window}-bar window {rp['roll'] / rp['steps'] * 100:5.2f}%"
          "   (what a daily re-scan of the latest bars sees)")
    print(f"   stage or signal changed day to day               {rp['flip'] / rp['steps'] * 100:5.2f}%\n")

    cal, emb = res["cal"], res["embedded"]
    B = cal["base"]
    bn, bk = B[0] + B[2], B[1] + B[3]
    print("5. EVIDENCE — what each kind of setup did next (the 2021–26 record on every card).")
    print(f"   base: price moved one swing UP before one swing down {bk / bn * 100:.1f}% of the time (n={bn:,});"
          f" a long call must beat that, a short call {100 - bk / bn * 100:.1f}%."
          f"  By half: {B[1] / B[0] * 100:.1f}% before 2024, {B[3] / B[2] * 100:.1f}% from 2024")
    for key in sorted(cal["setups"]):
        n1, k1, n2, k2 = cal["setups"][key]
        n, k = n1 + n2, k1 + k2
        long_ = key.endswith(" long")
        dirb = lambda nn, kk: kk / nn if long_ else 1 - kk / nn
        base = dirb(bn, bk)
        if n:
            z, p = 1.96, k / n
            d, c = 1 + z * z / n, p + z * z / (2 * n)
            h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n))
            lo, hi = (c - h) / d, (c + h) / d
            held = n1 > 0 and n2 > 0 and k1 / n1 > dirb(B[0], B[1]) and k2 / n2 > dirb(B[2], B[3])
            verdict = ("too few" if n < 100 else "above the market" if lo > base and held
                       else "above, within the noise" if p > base else "not above the market")
            halves = (f"  [{k1 / n1 * 100 if n1 else 0:4.1f}% · {k2 / n2 * 100 if n2 else 0:4.1f}% by half"
                      f"{'' if held else ', did not beat the market in both'}]")
            print(f"   {key:<18} n={n:>5}  right way first {p * 100:5.1f}%  [{lo * 100:4.1f}–{hi * 100:4.1f}]  vs {base * 100:4.1f}%  → {verdict:<23}{halves}")
        else:
            print(f"   {key:<18} n=    0  (never called on this tape)")
    stale = [kk for kk in cal["setups"] if cal["setups"][kk] != emb["setups"].get(kk)] + (["base"] if cal["base"] != emb["base"] else [])
    print("   the engines' CALIBRATION table is " + ("CURRENT" if not stale else
          "STALE for " + ", ".join(stale) + " — re-run with --calibrate and paste the blocks into both engines"))
    print()
    if args.calibrate:
        rows = ",\n".join(f"    '{kk}': [{v[0]}, {v[1]}, {v[2]}, {v[3]}]" for kk, v in sorted(cal["setups"].items()))
        print("---- paste into the HTML engine (const CALIBRATION) ----")
        print(f"  base: [{B[0]}, {B[1]}, {B[2]}, {B[3]}],\n  setups: {{\n{rows},\n  }},")
        crows = ",\n".join(f'            ["{kk}"] = ({v[0]}, {v[1]}, {v[2]}, {v[3]})' for kk, v in sorted(cal["setups"].items()))
        print("---- paste into Core.cs (Calibration) ----")
        print(f"        public static readonly (int N1, int K1, int N2, int K2) Base = ({B[0]}, {B[1]}, {B[2]}, {B[3]});")
        print(f"        public static readonly Dictionary<string, (int N1, int K1, int N2, int K2)> Setups = new()\n        {{\n{crows},\n        }};")
        print()

    sb = res["sub"]
    print("6. SUBDIVISION — does a labeled wave carry its own five (or three) one degree down?")
    print("   Each wave re-read at 0.45x the threshold (the engine's `subdivide` factor), legs counted.")
    for name in ("real", "noise"):
        T = sb[name]
        n = T["n"] or 1
        legs = " ".join(f"{T['legs'][k] / T['legN'][k]:.2f}" if T["legN"][k] else "-" for k in range(5))
        print(f"   {'real tape' if name == 'real' else 'random walks':<13} n={T['n']:>5}  textbook 5-3-5-3-5 {T['textbook'] / n * 100:4.1f}%"
              f"  wave 3 in five or more {T['w3'] / n * 100:5.1f}%  some wave with no internal swing {T['straight'] / n * 100:5.1f}%"
              f"  mean legs per wave {legs}")
    yes, no = sb["w3"]["yes"], sb["w3"]["no"]
    if yes[0] and no[0]:
        print(f"   calls whose wave 3 subdivides moved the right way first {yes[1] / yes[0] * 100:.1f}% (n={yes[0]}),"
              f" the rest {no[1] / no[0] * 100:.1f}% (n={no[0]})")
    print("   Measured 2026-11-23, and at 0.382x, 0.3x and 0.2x too: no separation from noise and no outcome gain,")
    print("   so the engine does not require subdivision. Re-run this after any engine change before revisiting.\n")

    if args.check and stale:
        print("CHECK FAILED — the calibration table is stale: run with --calibrate, paste both blocks, re-capture the fixtures")
        return 1

    print("CAVEATS: 40 symbols picked in 2026 are survivors; five years is one (mostly rising) regime;")
    print("a kind above the market here still has to pass TW/signal-test on prices the engine never saw;")
    print("samples every few bars against 20/60-bar horizons overlap, so the ± understates the noise;")
    print("closes only, no costs, no slippage. A difference smaller than ~2 s.e. is not a finding.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
