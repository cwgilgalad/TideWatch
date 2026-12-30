/* ================= EWT ENGINE (validated in node) ================= */
// ============================================================
// Elliott Wave engine — core logic (testable in node, portable to browser)
// ============================================================

// --- deterministic PRNG so demo tickers are stable & varied ---
function mulberry32(a) {
  return function () {
    a |= 0; a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}
function seedFromString(s) {
  let h = 2166136261;
  for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619); }
  return h >>> 0;
}

// --- demo data: explicit wave pivots -> detectable structure ---
const PHASES = ['up_complete','down_complete','up_approach5','down_approach5','up_forming3','down_forming3','up_abc','down_abc','choppy'];
function jitterPath(a, b, steps, rnd) {
  // piecewise path from a to b with sub-threshold wobble
  const pts = [];
  for (let i = 1; i <= steps; i++) {
    const f = i / steps;
    let v = a + (b - a) * f;
    v *= 1 + (rnd() - 0.5) * 0.018; // wobble below zigzag threshold
    pts.push(v);
  }
  return pts;
}
function generateDemoSeries(symbol) {
  const rnd = mulberry32(seedFromString(symbol));
  const phase = PHASES[seedFromString(symbol) % PHASES.length];
  const base = 40 + rnd() * 160;
  const j = () => 0.85 + rnd() * 0.3;
  // build a bullish impulse as multipliers; invert for bearish
  function impulseUp(p0) {
    const w1 = p0 * (0.26 * j());
    const p1 = p0 + w1;
    const p2 = p1 - w1 * (0.5 * j());          // retrace ~50%, stays > p0
    const w3 = w1 * (1.7 * j());
    const p3 = p2 + w3;
    const p4 = p3 - w3 * (0.35 * j());          // stays above p1
    const p5 = p4 + w1 * (1.05 * j());
    return [p0, p1, p2, p3, p4, p5];
  }
  let pivotPrices, dir = 1, keep = 6;
  if (phase.startsWith('down')) dir = -1;
  let imp = impulseUp(base);
  if (dir === -1) imp = imp.map(v => 2 * base - v); // mirror to bearish
  if (phase.includes('forming3')) { pivotPrices = imp.slice(0, 3); }       // only 0,1,2
  else if (phase.includes('approach5')) {                                  // 0,1,2,3,4 + partial (in-progress) wave 5
    const partial = imp[4] + (imp[5] - imp[4]) * 0.5 * j();
    pivotPrices = [imp[0], imp[1], imp[2], imp[3], imp[4], partial];
  }
  else if (phase.includes('abc')) {
    const p5 = imp[5];
    const A = p5 - (imp[5] - imp[4]) * 1.1 * j();   // correction leg A, against the wave-5 direction
    const B = A + (p5 - A) * 0.55 * j();
    const C = B - (p5 - A) * 1.0 * j();
    pivotPrices = [...imp, A, B, C];
  }
  else if (phase === 'choppy') {
    pivotPrices = [base, base*(1+0.07*j()), base*(1-0.02*j()), base*(1+0.05*j()), base*(1-0.04*j())];
  }
  else { // complete: wave 5 done, plus a small reversal so the 5th-wave pivot is confirmed
    const rev = imp[5] - (imp[5] - imp[4]) * 0.55 * j();   // pull back ~55% of wave 5, against its direction
    pivotPrices = [...imp, rev];
  }

  // expand pivots into a price series. Sub-wave wobble is kept BELOW the 6% main threshold but ABOVE
  // the ~2.7% recursion threshold, so the main pass sees only the 5 main waves while recursion finds sub-waves.
  // Build each main leg as genuinely fractal structure, so the recursion (and the depth
  // slider) have something real to find. Pullback sizes are tuned to threshold bands:
  //   level-1 pullbacks 3.2–4.6% of price → visible to recursion pass 1 (2.7%), invisible to the main pass (6%)
  //   level-2 pullbacks 1.5–2.1%          → visible to recursion pass 2 (1.215%), invisible to pass 1
  //   micro-noise ≤0.4%                    → invisible to every pass
  function legPivots(a, b, lo, hi) {
    const net = b - a, dirn = Math.sign(net) || 1;
    if (Math.abs(net) / Math.abs(a) < hi * 2.6) return [a, b];   // too small to structure — stay linear
    const f1 = 0.38 + rnd() * 0.12, f2 = 0.72 + rnd() * 0.12;    // where the two pushes end
    const p1 = a + net * f1;
    const p2 = p1 - dirn * Math.abs(p1) * (lo + rnd() * (hi - lo));  // pullback 1
    const p3 = a + net * f2;
    const p4 = p3 - dirn * Math.abs(p3) * (lo + rnd() * (hi - lo));  // pullback 2
    return [a, p1, p2, p3, p4, b];
  }
  function drawSeg(series, a, b) {           // finest level: short segment with micro-noise
    const steps = 2 + (rnd() * 3 | 0);
    for (let i = 1; i <= steps; i++) {
      let v = a + (b - a) * (i / steps);
      v *= 1 + (rnd() - 0.5) * 0.004;
      series.push({ t: series.length, price: Math.max(1, v) });
    }
  }
  function appendLeg(series, a, b) {
    const L1 = legPivots(a, b, 0.032, 0.046);
    for (let i = 1; i < L1.length; i++) {
      const L2 = legPivots(L1[i - 1], L1[i], 0.015, 0.021);
      for (let j = 1; j < L2.length; j++) drawSeg(series, L2[j - 1], L2[j]);
    }
  }
  const series = [];
  series.push({ t: 0, price: pivotPrices[0] });
  for (let k = 1; k < pivotPrices.length; k++) appendLeg(series, pivotPrices[k - 1], pivotPrices[k]);
  return series;
}

// --- ZigZag pivot detection (percentage reversal) ---
function zigzag(series, pct) {
  const thr = pct / 100;
  if (series.length < 2) return [];
  const pivots = [];
  let extIdx = 0, extPrice = series[0].price;
  let dir = series[1].price >= series[0].price ? 1 : -1; // commit immediately
  for (let i = 1; i < series.length; i++) {
    const p = series[i].price;
    if (dir === 1) {
      if (p >= extPrice) { extPrice = p; extIdx = i; }
      else if (p <= extPrice * (1 - thr)) {
        pivots.push({ i: extIdx, price: extPrice, type: 'H' });
        dir = -1; extPrice = p; extIdx = i;
      }
    } else {
      if (p <= extPrice) { extPrice = p; extIdx = i; }
      else if (p >= extPrice * (1 + thr)) {
        pivots.push({ i: extIdx, price: extPrice, type: 'L' });
        dir = 1; extPrice = p; extIdx = i;
      }
    }
  }
  pivots.push({ i: extIdx, price: extPrice, type: dir === 1 ? 'H' : 'L' });
  if (pivots.length && pivots[0].i !== 0) {
    // The opening pivot is the stretch's own extreme, not simply bar 0. Bar 0 is wherever the
    // provider's window happened to start; when the tape wandered further before the first swing
    // confirmed, seeding at bar 0 drew an "L" above a lower bar (or an "H" below a higher one) and
    // checked the rules against a price that was not the swing's end. Measured on the pinned real
    // tape at the app's defaults: 32% of analyses, a median 1.4% and up to 9.9% off. Strictly-
    // greater/less keeps the earliest bar on ties, so a flat lead-in still seeds at bar 0.
    const first = pivots[0], wantHigh = first.type === 'L';
    let si = 0, sp = series[0].price;
    for (let k = 1; k < first.i; k++) {
      const v = series[k].price;
      if (wantHigh ? v > sp : v < sp) { sp = v; si = k; }
    }
    pivots.unshift({ i: si, price: sp, type: wantHigh ? 'H' : 'L' });
  }
  const clean = [];
  for (const pv of pivots) {
    const prev = clean[clean.length - 1];
    if (prev && prev.type === pv.type) {
      if ((pv.type === 'H' && pv.price > prev.price) || (pv.type === 'L' && pv.price < prev.price)) clean[clean.length - 1] = pv;
    } else clean.push(pv);
  }
  // the last pivot is the running extreme at the end of data — not yet confirmed by a reversal
  if (clean.length) clean[clean.length - 1] = { ...clean[clean.length - 1], provisional: true };
  return clean;
}

const fib = (a, b) => (b === 0 ? 0 : a / b);

// One price formatter for the whole app (since v1.21.0). Every price used to print with two
// decimals, so anything under a cent printed "$0.00" — price, stop, target and all five Fibonacci
// levels at once — while the analysis behind them was exactly right (the engine is scale-free).
// Two decimals at $1 and up; four below $1, where US quotes move in $0.0001; four significant
// figures below a cent. Core.cs `Fmt` is the same arithmetic, so both apps print the same string.
function fmtNum(p) {
  const a = Math.abs(p);
  if (!isFinite(a)) return '—';
  if (a >= 1 || a === 0) return a.toFixed(2);
  if (a >= 0.01) return a.toFixed(4);
  return a.toFixed(Math.min(10, 3 - Math.floor(Math.log10(a))));
}
const fmtPrice = p => (p < 0 ? '-$' : '$') + fmtNum(p);

// --- score how close a ratio is to a target fib level ---
function fibCloseness(ratio, targets) {
  let best = 0;
  for (const t of targets) {
    const err = Math.abs(ratio - t) / t;
    best = Math.max(best, Math.max(0, 1 - err * 2.2)); // within ~45% counts
  }
  return best;
}

// --- try to label a 5-wave impulse from a window of 6 pivots ---
function evalImpulseWindow(p6) {
  const [p0, p1, p2, p3, p4, p5] = p6;
  const up = p0.type === 'L';
  const seqOK = up
    ? (p0.type==='L'&&p1.type==='H'&&p2.type==='L'&&p3.type==='H'&&p4.type==='L'&&p5.type==='H')
    : (p0.type==='H'&&p1.type==='L'&&p2.type==='H'&&p3.type==='L'&&p4.type==='H'&&p5.type==='L');
  if (!seqOK) return null;
  const w1=Math.abs(p1.price-p0.price), w2=Math.abs(p2.price-p1.price), w3=Math.abs(p3.price-p2.price),
        w4=Math.abs(p4.price-p3.price), w5=Math.abs(p5.price-p4.price);
  const rules = [];
  const r1 = up ? p2.price>p0.price : p2.price<p0.price;
  rules.push({ name:'Wave 2 holds above wave 1 origin', pass:r1 });
  const r2 = !(w3<w1 && w3<w5);
  rules.push({ name:'Wave 3 is not the shortest impulse', pass:r2 });
  const r3 = up ? p4.price>p1.price : p4.price<p1.price;
  rules.push({ name:'Wave 4 stays clear of wave 1 territory', pass:r3 });
  const hardValid = r1 && r2 && r3;
  const g = [
    fibCloseness(fib(w2,w1),[0.382,0.5,0.618]),
    fibCloseness(fib(w3,w1),[1.618,2.618,1.0]),
    fibCloseness(fib(w4,w3),[0.236,0.382,0.5]),
    fibCloseness(fib(w5,w1),[0.618,1.0,1.618]),
  ];
  const fibScore = g.reduce((a,b)=>a+b,0)/g.length;
  return { type:'impulse', direction: up?'bullish':'bearish', pivots:p6,
           waves:{w1,w2,w3,w4,w5}, rules, hardValid, fibScore };
}
function labelImpulse(p) {
  if (p.length < 6) return null;
  let best = null, bestScore = -1, candidates = 0;
  // The runner-up is kept, not discarded: no Elliott analyst works with one count. The
  // preferred count is whichever window scored highest, and knowing what came second — and
  // by how little — is the difference between a read and a conviction. It is carried on the
  // winner as `alt` and never consulted by the scoring, so the preferred count is unchanged.
  let alt = null, altScore = -1;
  for (let i = 0; i + 6 <= p.length; i++) {
    const cand = evalImpulseWindow(p.slice(i, i + 6));
    if (!cand) continue;
    candidates++;                      // count valid windows → multiple-comparisons exposure
    // prefer valid + good fib + recency
    const recency = (i + 6) / p.length;
    const score = (cand.hardValid ? 1 : 0) * 2 + cand.fibScore + recency * 0.6;
    if (score > bestScore) { alt = best; altScore = bestScore; bestScore = score; best = cand; }
    else if (score > altScore) { alt = cand; altScore = score; }
  }
  if (best) { best.candidates = candidates; best.alt = alt; best.altGap = alt ? bestScore - altScore : null; }
  return best;
}

// --- "approaching wave 5": waves 1-4 confirmed, wave 5 not yet printed ---
// Evaluates the 5 most recent CONFIRMED pivots as 0-1-2-3-4 and checks price has turned into wave 5.
// A quarter-of-a-pivot reversal beyond the wave-4 pivot is required to call the turn into
// wave 5 — filters a single-bar tick above/below q4, which is pure noise at this degree.
// (Kept below one full threshold, so it stays in the "no new pivot has printed yet" regime.)
const TURN_CONFIRM_FRAC = 0.33;
function labelApproaching(confirmed, currentPrice, pct) {
  if (confirmed.length < 5) return null;
  const [q0, q1, q2, q3, q4] = confirmed.slice(-5);
  const up = q0.type === 'L'; // bullish setup ends on a wave-4 low; bearish on a wave-4 high
  const seqOK = up
    ? (q0.type==='L'&&q1.type==='H'&&q2.type==='L'&&q3.type==='H'&&q4.type==='L')
    : (q0.type==='H'&&q1.type==='L'&&q2.type==='H'&&q3.type==='L'&&q4.type==='H');
  if (!seqOK) return null;
  const w1=Math.abs(q1.price-q0.price), w2=Math.abs(q2.price-q1.price),
        w3=Math.abs(q3.price-q2.price), w4=Math.abs(q4.price-q3.price);
  const rules = [];
  const r1 = up ? q2.price>q0.price : q2.price<q0.price;
  rules.push({ name:'Wave 2 holds above wave 1 origin', pass:r1 });
  const r2 = w3 >= w1 * 0.95;                     // wave 3 at least as long as wave 1 (extension expected)
  rules.push({ name:'Wave 3 extended (≥ wave 1)', pass:r2 });
  const r3 = up ? q4.price>q1.price : q4.price<q1.price;
  rules.push({ name:'Wave 4 stays clear of wave 1 territory', pass:r3 });
  // price must have turned in the wave-5 direction off the wave-4 pivot by a meaningful margin
  const buf = q4.price * (pct/100) * TURN_CONFIRM_FRAC;
  const turning = up ? currentPrice > q4.price + buf : currentPrice < q4.price - buf;
  rules.push({ name:'Price turning into wave 5', pass:turning });
  if (!(r1 && r2 && r3 && turning)) return null;
  const g = [
    fibCloseness(fib(w2,w1),[0.382,0.5,0.618]),
    fibCloseness(fib(w3,w1),[1.618,2.618,1.0]),
    fibCloseness(fib(w4,w3),[0.236,0.382,0.5]),
  ];
  const fibScore = g.reduce((a,b)=>a+b,0)/g.length;
  // projected wave-5 target: classic wave 5 ≈ wave 1, or ~0.618 of wave 3
  let ext = Math.max(w1, 0.618*w3);
  // The 0.95 tolerance above lets a wave 3 slightly SHORTER than wave 1 through. That count is
  // legal only while wave 5 stays shorter than wave 3 — otherwise wave 3 is the shortest, the
  // one rule no count survives. `max(w1, …)` projected a wave 5 of exactly wave 1, i.e. it
  // quoted a target that would invalidate its own count (1.6% of approaching setups on the real
  // tape). Cap the projection at wave 3's length: the boundary is still legal, beyond it is not.
  const capped = w3 < w1 && ext > w3;
  if (capped) ext = w3;
  const w5target = up ? q4.price + ext : q4.price - ext;
  return { type:'approaching', direction: up?'bullish':'bearish',
           pivots:[q0,q1,q2,q3,q4], waves:{w1,w2,w3,w4}, rules, fibScore, w5target, w5capped: capped };
}

// --- try to label an A-B-C correction from 4 pivots (after a 5th wave high/low) ---
function labelCorrection(p) {
  if (p.length < 4) return null;
  const [a0, a, b, c] = p.slice(-4);
  // corrective down after an up-impulse: H,L,H,L
  const down = a0.type === 'H' && a.type === 'L' && b.type === 'H' && c.type === 'L';
  const upC = a0.type === 'L' && a.type === 'H' && b.type === 'L' && c.type === 'H';
  if (!down && !upC) return null;
  const A = Math.abs(a.price - a0.price);
  const B = Math.abs(b.price - a.price);
  const C = Math.abs(c.price - b.price);
  const bRetrace = fibCloseness(fib(B, A), [0.5, 0.618, 0.786]);
  const cRel = fibCloseness(fib(C, A), [1.0, 1.618, 0.618]);
  // Which correction is it? "A-B-C" is a family, and the members behave differently: a zigzag
  // is a sharp, trend-interrupting move, a flat is a sideways pause, and an expanded flat makes
  // a new extreme in B before resolving. Elliott's own classification, read off the two ratios
  // already computed. Advisory only — nothing downstream branches on it.
  const bR = fib(B, A), cR = fib(C, A);
  const pattern = bR <= 0.81 ? 'zigzag (5-3-5) — sharp, counter-trend'
                : bR <= 1.05 ? (cR < 0.9 ? 'running flat (3-3-5) — trend pressure' : 'flat (3-3-5) — sideways')
                : 'expanded flat (3-3-5) — B overshoots A';
  return {
    type: 'correction', direction: down ? 'down' : 'up',
    pivots: [a0, a, b, c], fibScore: (bRetrace + cRel) / 2,
    pattern, bOverA: bR, cOverA: cR,
  };
}

// --- turn structure into a trading signal hypothesis ---
function signalFromStructure(imp, corr, lastPivot, currentPrice, pivots) {
  // Position within the count drives the call.
  // NOTE: the `strength` returned here is advisory intent only; the authoritative
  // Strong/Moderate/Low label is re-derived from the final confidence in analyze().
  if (imp && imp.hardValid) {
    const { direction } = imp;
    const recent = imp.pivots[imp.pivots.length - 1]; // p5
    // Freshness: how many pivots have printed since the wave-5 pivot?
    // 0-1 → the impulse just completed (actionable). 2+ → a whole new structure has
    // developed since; the "end of wave 5" read is stale and should not drive a call.
    const pivotsAfter = (pivots || []).filter(pv => pv.i > recent.i).length;
    const fresh = pivotsAfter <= 1;
    if (!fresh) {
      return {
        signal: 'HOLD', strength: 'low', basis: 'impulse',
        wavePosition: direction === 'bullish' ? 'Past 5-wave advance (stale)' : 'Past 5-wave decline (stale)',
        rationale: 'A valid five-wave structure exists in this window, but price has printed multiple new swings since it ended. The completed impulse is history, not an active setup — no current edge.',
      };
    }
    if (direction === 'bullish') {
      // After wave 5 up → expect ABC down → distribution
      return {
        signal: 'SELL', strength: 'strong', basis: 'impulse',
        wavePosition: 'End of impulse wave 5 (up)',
        rationale: 'A completed five-wave advance typically gives way to an A-B-C correction. Trend exhaustion favors taking profit / reducing exposure.',
      };
    } else {
      // bearish impulse complete → expect corrective bounce → accumulation
      return {
        signal: 'BUY', strength: 'strong', basis: 'impulse',
        wavePosition: 'End of impulse wave 5 (down)',
        rationale: 'A completed five-wave decline typically precedes a corrective rally. Favorable risk/reward for initiating a position.',
      };
    }
  }
  // partial impulse: detect we are entering wave 3 (strongest) — pivots end at p2 of an up impulse
  if (imp && !imp.hardValid && corr && corr.fibScore > 0.45) {
    return {
      signal: corr.direction === 'down' ? 'BUY' : 'SELL', strength: 'moderate', basis: 'correction',
      wavePosition: corr.direction === 'down' ? 'Maturing A-B-C pullback' : 'Maturing A-B-C bounce',
      rationale: 'Corrective structure is well-formed; a completing correction often resolves back in the direction of the larger trend.',
    };
  }
  // Forming impulse: last 3 pivots imply we are about to start wave 3
  if (pivots && pivots.length >= 3) {
    const [a, b, c] = pivots.slice(-3);
    if (a.type === 'L' && b.type === 'H' && c.type === 'L' && c.price > a.price) {
      return { signal: 'BUY', strength: 'moderate', basis: 'wave2', wavePosition: 'Completing wave 2 — wave 3 ahead',
        rationale: 'Price held above the wave 1 origin on the pullback. The next leg is typically wave 3, the strongest impulse — a favorable entry.' };
    }
    if (a.type === 'H' && b.type === 'L' && c.type === 'H' && c.price < a.price) {
      return { signal: 'SELL', strength: 'moderate', basis: 'wave2', wavePosition: 'Completing wave 2 — wave 3 ahead (down)',
        rationale: 'Bounce failed below the prior high. A third-wave decline — typically the strongest — is the higher-probability path.' };
    }
  }
  return {
    signal: 'HOLD', strength: 'low', basis: 'none',
    wavePosition: 'No high-confidence count',
    rationale: 'Price action does not currently fit a clean Elliott structure at this degree. Insufficient edge to act.',
  };
}

// --- recursive sub-wave analysis (the fractal core) ---
// Each level re-scans every leg at a finer reversal threshold (0.45× the level above).
// depth 1 = one pass; depth 2 = each sub-leg is re-scanned again; and so on.
function subdivide(series, pivots, depth, basePct, level = 1) {
  if (depth <= 0 || pivots.length < 2) return [];
  const out = [];
  const finer = basePct * 0.45;
  for (let k = 1; k < pivots.length; k++) {
    const a = pivots[k - 1], b = pivots[k];
    const slice = series.slice(a.i, b.i + 1);
    if (slice.length < 8) continue;
    const sub = zigzag(slice, finer);
    if (sub.length >= 4) {
      // reindex to absolute
      const abs = sub.map(s => ({ ...s, i: s.i + a.i }));
      out.push({ parent: [k - 1, k], pivots: abs, level });
      // recurse: scan each of THIS group's legs at a still-finer degree
      if (depth > 1) out.push(...subdivide(series, abs, depth - 1, finer, level + 1));
    }
  }
  return out;
}

/* ================= MEASURED EVIDENCE (since v1.20.0) =================
   Strong / Moderate / Low used to be read off `confidence`, a hand-blended pattern-fit score.
   Walked forward on real tape, that score predicted nothing: short calls with fit ≥ 0.65 did
   WORST of all. So strength now comes from what each KIND of setup actually did afterwards.

   The test is symmetric on purpose. From the scan's last close, did price move one swing
   threshold (the symbol's own adaptive threshold, at the default 6%) IN the call's direction
   before it moved one swing AGAINST it, within 40 bars? The barriers sit at ±ln(1 + thr) in log
   space, so a random walk scores exactly 50%. If neither is hit, the sign of the 40-bar move
   decides. The market's own tendency is the bar to clear, not 50%: on this tape price went one
   swing up before one swing down 54.4% of the time, so a long call must beat 54.4% and a short
   call 45.6%.

     strong    the setup type's 95% Wilson LOWER bound beats the base, on at least 200 samples,
               AND it beat the base in each half of the history on its own (2021–23 and 2024–26)
     moderate  its rate beats the base, on at least 100 samples
     low       otherwise — no measured edge, or not enough history to say

   The each-half condition is there because one regime can manufacture an edge. Measured that
   way, completed-impulse longs and shorts beat the market handsomely in 2024–26 and LOST to it
   in 2021–23, so they top out at moderate. A-B-C pullback longs and wave-2 shorts beat it in both.

   `confidence` is untouched and stays what it always was: how cleanly the pattern fits.
   The UI calls it "Fit". It no longer decides the tier.

   CALIBRATION holds the raw counts per half, [n1, k1, n2, k2]: k of n calls of that type moved the
   right way first, in samples ending before 2024 (1) and from 2024 on (2).
   They are measured, never tuned. `py TW/smoke/engine_study.py --calibrate` re-measures them and
   prints this block. Re-run it after ANY engine change, because the counts describe the engine
   that produced them. The study also says when this table has gone stale. Source: the pinned
   tape (40 US stocks, 2021–26, survivors), 240-bar windows every 5 bars, at the default degree. */
const CALIBRATION = {
  base: [2747, 1486, 4919, 2678],   // every sample: one swing UP before one swing down, [n1, k1, n2, k2]
  setups: {
    'abc long': [281, 167, 366, 218],
    'abc short': [333, 153, 573, 239],
    'approaching long': [54, 28, 240, 124],
    'approaching short': [48, 21, 67, 30],
    'complete long': [92, 40, 237, 152],
    'complete short': [51, 19, 212, 120],
    'impulse long': [5, 2, 27, 13],
    'impulse short': [5, 5, 24, 10],
    'wave2 long': [213, 106, 406, 220],
    'wave2 short': [216, 109, 309, 166],
  },
};
// The setup a call belongs to, from the structure that MADE it (sig.basis) and the stage.
function setupKey(stage, signal, basis) {
  if (signal !== 'BUY' && signal !== 'SELL') return null;
  const kind = stage === 'approaching' ? 'approaching' : stage === 'complete' ? 'complete'
             : basis === 'correction' ? 'abc' : basis === 'wave2' ? 'wave2' : 'impulse';
  return kind + (signal === 'BUY' ? ' long' : ' short');
}
// Wilson score interval (95%) for k successes in n trials.
function wilson(k, n) {
  const z = 1.96, p = k / n, d = 1 + z * z / n, c = p + z * z / (2 * n), h = z * Math.sqrt(p * (1 - p) / n + z * z / (4 * n * n));
  return [(c - h) / d, (c + h) / d];
}
function evidenceFor(key) {
  const e = key ? CALIBRATION.setups[key] : null;
  if (!e || !(e[0] + e[2] > 0)) return key ? { setup: key, n: 0, rate: null, base: null, lo: null, hi: null, held: false } : null;
  const B = CALIBRATION.base, long = key.endsWith(' long');
  const dirBase = (n, k) => long ? k / n : 1 - k / n;       // the market's own rate for this direction
  const n = e[0] + e[2], k = e[1] + e[3], base = dirBase(B[0] + B[2], B[1] + B[3]);
  const [lo, hi] = wilson(k, n);
  // did it beat the market in EACH half, on that half's own base?
  const held = e[0] > 0 && e[2] > 0 && e[1] / e[0] > dirBase(B[0], B[1]) && e[3] / e[2] > dirBase(B[2], B[3]);
  return { setup: key, n, rate: k / n, base, lo, hi, held };
}
function strengthFromEvidence(ev) {
  if (!ev || ev.n < 100) return 'low';
  if (ev.n >= 200 && ev.lo > ev.base && ev.held) return 'strong';
  return ev.rate > ev.base ? 'moderate' : 'low';
}

// Volatility-normalized reversal threshold. A flat % threshold detects different-degree waves on
// a calm utility vs a volatile growth name, so a cross-sectional screen compares apples to oranges.
// Scale the user's threshold by the square root of the series' per-bar volatility (median |%move|)
// relative to a reference (~1.1%/bar, the demo median), clamped to [0.5x, 2x] so it stays bounded
// and a flat series can't drive it to zero. sqrt is IEEE-754 correctly-rounded → JS/C# bit-identical.
//
// WHICH bars it is measured on matters as much as how. Measured over the whole window, the median
// moved with every new bar, so the swing threshold moved with it and a pivot confirmed yesterday
// could vanish today: 2.2% of days on the pinned real tape, 6.9% under the app's rolling 240-bar
// window. So the volatility is measured over the last VOL_MONTHS COMPLETE calendar months before
// the latest bar's month, and the threshold now changes once a month. A month counts as complete
// only when the bar before it is in the window too, so a window that starts mid-month never
// contributes its torn first month. Undated series, and spans too short to hold VOL_MIN_MONTHS
// complete months, fall back to the whole window — the old behaviour, and how the demo and fuzz
// fixtures (which carry no dates) are read.
const REF_VOL = 0.011, VOL_MONTHS = 6, VOL_MIN_MONTHS = 3, VOL_MIN_MOVES = 60;
function volWindow(series) {
  const n = series.length, mk = i => { const d = series[i].date; return (typeof d === 'string' && d.length >= 7) ? d.slice(0, 7) : null; };
  const cur = mk(n - 1);
  if (cur === null) return null;
  let hi = n;
  while (hi > 0 && mk(hi - 1) === cur) hi--;                 // [hi, n) is the current month: left out
  let lo = hi, months = 0;
  while (lo > 0 && months < VOL_MONTHS) {
    const m = mk(lo - 1);
    if (m === null) break;
    let s = lo - 1;
    while (s > 0 && mk(s - 1) === m) s--;                    // [s, lo) is month m
    if (s === 0) break;                                      // runs into the window start: may be torn
    lo = s; months++;
  }
  return (months >= VOL_MIN_MONTHS && hi - lo - 1 >= VOL_MIN_MOVES) ? [lo, hi] : null;
}
function adaptiveThreshold(series, pct) {
  if (series.length < 3) return pct;
  const [lo, hi] = volWindow(series) || [0, series.length];
  const moves = [];
  for (let i = lo + 1; i < hi; i++) { const pc = series[i - 1].price; if (pc) moves.push(Math.abs(series[i].price / pc - 1)); }
  if (!moves.length) return pct;
  moves.sort((a, b) => a - b);
  const medVol = moves[Math.floor(moves.length / 2)];
  const ratio = Math.min(2, Math.max(0.5, Math.sqrt(medVol / REF_VOL)));
  return pct * ratio;
}

/* ================= THE PRACTITIONER LAYER =================
   A count on its own is an opinion. What an Elliott analyst actually needs beside it is:
   where the idea stops being true, what it pays if it is, whether momentum agrees, and what
   the second-best reading was. Everything below reads the labeled structure and reports —
   it is strictly additive. Nothing here feeds signal, strength, confidence, stage or rules,
   which is what keeps the two apps' analytical outputs comparable. */

// Wilder's RSI over closes, aligned to the series (null until enough history).
function rsiSeries(series, period = 14) {
  const n = series.length, out = new Array(n).fill(null);
  if (n < period + 1) return out;
  let ag = 0, al = 0;
  for (let i = 1; i <= period; i++) { const d = series[i].price - series[i - 1].price; if (d >= 0) ag += d; else al -= d; }
  ag /= period; al /= period;
  out[period] = al === 0 ? 100 : 100 - 100 / (1 + ag / al);
  for (let i = period + 1; i < n; i++) {
    const d = series[i].price - series[i - 1].price;
    ag = (ag * (period - 1) + Math.max(0, d)) / period;
    al = (al * (period - 1) + Math.max(0, -d)) / period;
    out[i] = al === 0 ? 100 : 100 - 100 / (1 + ag / al);
  }
  return out;
}

// Momentum divergence between wave 3 and wave 5 — the oldest confirmation in the practice.
// A fifth wave that makes a new extreme on weaker momentum than the third is the textbook
// exhaustion signature; one that carries momentum with it is not finished.
function momentumRead(series, st, stage) {
  if (!st || !st.pivots || st.pivots.length < 4) return null;
  const rsi = rsiSeries(series);
  const up = st.direction === 'bullish';
  const i3 = st.pivots[3].i;
  const i5 = stage === 'approaching' ? series.length - 1 : (st.pivots[5] ? st.pivots[5].i : null);
  if (i5 == null) return null;
  const r3 = rsi[i3], r5 = rsi[i5];
  if (r3 == null || r5 == null) return null;
  const p3 = series[i3].price, p5 = series[i5].price;
  const priceExtends = up ? p5 > p3 : p5 < p3;
  const momentumFades = up ? r5 < r3 : r5 > r3;
  return { rsi3: r3, rsi5: r5, at: stage === 'approaching' ? 'the current price' : 'the wave-5 extreme',
           priceExtends, diverging: priceExtends && momentumFades };
}

// Where the idea is wrong, and what it pays if it isn't.
// Two different levels, deliberately: the THESIS stop (this particular setup failed) and the
// RULE invalidation (the count itself is illegal past here). Conflating them is how a analyst
// talks themselves out of a stop.
function riskRead(stage, st, currentPrice) {
  if (!st || !st.pivots) return null;
  const pv = st.pivots, up = st.direction === 'bullish';
  let stop, stopLabel, invalid = null, invalidLabel = null, target, targetLabel, tradeUp;
  if (stage === 'approaching') {
    tradeUp = up;
    stop = pv[4].price;
    stopLabel = 'the wave-4 pivot — past it, the turn into wave 5 never happened';
    invalid = pv[1].price;
    invalidLabel = 'wave-1 territory — a fourth wave may not enter it, so the count dies here';
    target = st.w5target;
    targetLabel = st.w5capped
      ? "projected fifth-wave objective, capped at wave 3's length — wave 3 is shorter than wave 1, so wave 5 must be shorter still"
      : 'projected fifth-wave objective';
  } else if (stage === 'complete') {
    tradeUp = !up;                                  // the call is the reversal, not the impulse
    stop = pv[5].price;
    stopLabel = 'the wave-5 extreme — past it the fifth is still extending, not finished';
    target = pv[4].price;
    targetLabel = 'wave-4 territory — where corrections of one larger degree usually end';
  } else return null;
  if (target == null || !isFinite(target)) return null;
  // A projected price at or below zero is the model running out of road, not a target. Fibonacci
  // projects a fifth wave as a DISTANCE below wave 4, and on a name that has already fallen most
  // of the way to zero that distance is larger than the price itself. Found by `yahoo_soak.py` on
  // real BBAI tape on its first run: a bearish count off $11.10 with price at $1.74 projected a
  // wave-5 objective of −$2.03, and this function reported it as a LIVE setup paying 3.77 to 1 —
  // which the new risk/reward sort would then have ranked first in the whole scan.
  //
  // The count is not wrong and the arithmetic is not wrong; there is simply no price there. So the
  // levels that ARE real (the stop and the rule invalidation, both of them pivot prices that were
  // actually traded) are still reported, and the target is withheld with a reason. Not clamped to a
  // cent: a floor would be an invented target, which is the failure this whole layer exists to
  // avoid. Deliberately fixed HERE and not in `w5target`, which is engine output the C# port and
  // both fixture sets are pinned to — the projection stays what Fibonacci says, and the layer that
  // promises "something you can put an order at" stops promising it when there is nothing to put.
  if (!(target > 0) || !(stop > 0)) {
    return { tradeUp, stop, stopLabel, invalid, invalidLabel, target: null, targetLabel,
             live: false, riskPct: 0, rewardPct: 0, rr: null, belowZero: true, projected: target };
  }
  const risk = Math.abs(currentPrice - stop), reward = Math.abs(target - currentPrice);
  const live = tradeUp ? (currentPrice > stop && target > currentPrice)
                       : (currentPrice < stop && target < currentPrice);
  return { tradeUp, stop, stopLabel, invalid, invalidLabel, target, targetLabel, live,
           riskPct: currentPrice ? risk / currentPrice : 0,
           rewardPct: currentPrice ? reward / currentPrice : 0,
           rr: (live && risk > 1e-9) ? reward / risk : null };
}

// Fibonacci as PRICES, not ratios. "Wave 5 = 0.618 × wave 3" is a fact about the past;
// "$214.80" is something you can put an order at.
function fibPrices(stage, st) {
  if (!st || !st.pivots) return [];
  const pv = st.pivots, w = st.waves, sgn = st.direction === 'bullish' ? 1 : -1;
  const out = [];
  if (stage === 'approaching') {
    const base = pv[4].price, net = Math.abs(pv[3].price - pv[0].price);
    out.push(['Wave 5 = wave 1 (equality)', base + sgn * w.w1, 'the default when wave 3 extended']);
    out.push(['Wave 5 = 0.618 × wave 3', base + sgn * 0.618 * w.w3, '']);
    out.push(['Wave 5 = 1.000 × wave 3', base + sgn * w.w3, 'wave 3 was not the extended one']);
    out.push(['Wave 5 = 1.618 × wave 1', base + sgn * 1.618 * w.w1, 'a fifth-wave extension']);
    out.push(['0.618 × waves 1–3, off wave 4', base + sgn * 0.618 * net, 'the whole-move projection']);
    // When wave 3 came out shorter than wave 1, wave 5 must stay shorter than wave 3 or the count
    // breaks the one rule it cannot — so a projection past wave 3's length is not a level, it is
    // where this count dies. The engine's own target honours the same cap (labelApproaching).
    if (w.w3 < w.w1)
      for (let k = out.length - 1; k >= 0; k--) if (Math.abs(out[k][1] - base) > w.w3 * (1 + 1e-9)) out.splice(k, 1);
  } else if (st.waves && w.w5 != null) {
    const end = pv[5].price, span = end - pv[0].price;
    [[0.236, ''], [0.382, 'typical wave-A end'], [0.5, ''], [0.618, 'typical wave-C end'], [0.786, 'deep — count at risk']]
      .forEach(([f, note]) => out.push([`${(f * 100).toFixed(1)}% retracement of waves 1–5`, end - span * f, note]));
    out.push(['Wave-4 territory', pv[4].price, 'the usual floor of a correction']);
  }
  // `p > 0` for the same reason the risk read refuses a target below zero: a projection under a
  // dollar-zero floor is not a level anybody can work with. On the BBAI window that found this,
  // ALL FIVE fifth-wave projections were negative, so the table would have been five impossible
  // prices presented as orders. Dropping them can empty the list, which levelsHTML now says
  // plainly rather than blaming a missing impulse.
  return out.filter(([, p]) => isFinite(p) && p > 0).map(([name, price, note]) => ({ name, price, note }));
}

// The guidelines — Elliott's tendencies, kept strictly apart from the three hard RULES.
// A count that misses guidelines is still legal; a count that misses a rule is not one.
function guidelinesFor(st) {
  if (!st || !st.waves) return [];
  const w = st.waves, g = [];
  const r2 = fib(w.w2, w.w1), r4 = fib(w.w4, w.w3), w5 = w.w5;
  g.push({ name: 'Alternation — waves 2 and 4 differ in character', pass: Math.abs(r2 - r4) >= 0.2,
           note: `2 retraced ${(r2 * 100).toFixed(0)}% of wave 1 · 4 retraced ${(r4 * 100).toFixed(0)}% of wave 3` });
  g.push({ name: 'Wave 3 is the longest impulse', pass: w5 == null ? w.w3 > w.w1 : (w.w3 > w.w1 && w.w3 > w5),
           note: 'the third wave is the extended one in most impulses' });
  g.push({ name: 'Wave 2 retraces 0.5–0.618 of wave 1', pass: r2 >= 0.45 && r2 <= 0.70, note: `observed ${r2.toFixed(3)}` });
  g.push({ name: 'Wave 4 retraces ~0.382 of wave 3', pass: r4 >= 0.20 && r4 <= 0.50, note: `observed ${r4.toFixed(3)}` });
  if (w5 != null && w.w3 >= w.w1 * 1.618)
    g.push({ name: 'Waves 1 and 5 tend to equality when 3 extends', pass: Math.abs(fib(w5, w.w1) - 1) <= 0.25,
             note: `wave 5 ÷ wave 1 = ${fib(w5, w.w1).toFixed(3)}` });
  return g;
}

// Two structural facts a count is judged on that the rule checks don't cover.
function structureRead(stage, st) {
  if (!st || !st.waves) return null;
  const w = st.waves, pv = st.pivots, up = st.direction === 'bullish';
  let extended = null;
  if (w.w5 != null) {
    const legs = [['1', w.w1], ['3', w.w3], ['5', w.w5]].slice().sort((a, b) => b[1] - a[1]);
    if (legs[0][1] >= legs[1][1] * 1.618) extended = legs[0][0];
  } else if (w.w3 >= w.w1 * 1.618) extended = '3';
  const truncated = stage === 'complete' && (up ? pv[5].price <= pv[3].price : pv[5].price >= pv[3].price);
  return { extended, truncated };
}

// Elliott's trend channel: a base line through the wave-2 and wave-4 pivots, a parallel through
// wave 3. Where the fifth wave meets the parallel is the oldest wave-5 target there is —
// older than the Fibonacci projections, and independent of them, which is why it's worth having
// both. Anchors only; the line math is shared with the chart so the two can't disagree.
function channelRead(st) {
  if (!st || !st.pivots || st.pivots.length < 5) return null;
  const q2 = st.pivots[2], q3 = st.pivots[3], q4 = st.pivots[4];
  const di = (q4.i - q2.i) || 1;
  const slope = (q4.price - q2.price) / di;
  const base = q2.price + slope * (q3.i - q2.i);
  return { i2: q2.i, p2: q2.price, slope, off: q3.price - base };
}
const channelBase = (ch, i) => ch.p2 + ch.slope * (i - ch.i2);
const channelUpper = (ch, i) => channelBase(ch, i) + ch.off;

function analyze(series, opts = {}) {
  const pct = opts.pct ?? 6;
  const depth = opts.depth ?? 1;
  const effPct = adaptiveThreshold(series, pct);   // per-symbol, volatility-normalized
  const pivots = zigzag(series, effPct);
  const confirmed = pivots.filter(p => !p.provisional);
  const lastC = confirmed[confirmed.length - 1] || null;
  const imp = labelImpulse(pivots);
  const corr = labelCorrection(pivots);
  const lastPivot = pivots[pivots.length - 1] || { i: series.length - 1 };
  const currentPrice = series[series.length - 1].price;

  // --- stage: is the most recent CONFIRMED structure a finished wave 5, or waves 1-4 with wave 5 pending? ---
  const impC = labelImpulse(confirmed);
  const apprC = labelApproaching(confirmed, currentPrice, effPct);
  let stage = 'other';
  if (impC && impC.hardValid && lastC && impC.pivots[5].i === lastC.i) stage = 'complete';
  else if (apprC && lastC && apprC.pivots[4].i === lastC.i) stage = 'approaching';

  // The structure that SET the stage is the one the card shows, trades and scores. `imp` is the
  // best window over ALL pivots and `impC` the best over CONFIRMED ones. They usually coincide,
  // but recency is weighted by position over pivot count, and the two lists differ in length by
  // one — so they can crown different windows. When they did, a card read "Wave 5 complete" over
  // an older impulse with a stale HOLD and that impulse's levels (0.6% of complete stages on the
  // pinned real tape). For a `complete` stage, impC is that structure by definition.
  const coreImp = stage === 'complete' ? impC : imp;
  let sig = signalFromStructure(coreImp, corr, lastPivot, currentPrice, pivots);

  // override for an approaching setup — the actionable read is "wave 5 likely ahead"
  if (stage === 'approaching') {
    const up = apprC.direction === 'bullish';
    // ...unless wave 5 has already carried price through its own objective. Then the move the setup
    // pointed at has happened, the risk read already reports it as not live, and "a fifth wave
    // toward ~X" names a price that is behind it. That was a quarter of all approaching setups on
    // the real tape, and walking it forward they returned less than doing nothing. The structure
    // still stands (the stage stays `approaching`); there is just no entry left in it.
    const met = up ? currentPrice >= apprC.w5target : currentPrice <= apprC.w5target;
    sig = met ? {
      signal: 'HOLD', basis: 'approaching',
      wavePosition: up ? 'Wave 5 up under way — target already reached' : 'Wave 5 down under way — target already reached',
      rationale: `Waves 1–4 are in place and the fifth wave has already carried price through its ~${fmtPrice(apprC.w5target)} objective. The move this setup pointed at has happened, so there is no fresh entry left in it — watch for the fifth wave to finish instead.`,
    } : {
      signal: up ? 'BUY' : 'SELL', basis: 'approaching',
      wavePosition: up ? 'Waves 1–4 in place — wave 5 up likely ahead' : 'Waves 1–4 in place — wave 5 down likely ahead',
      rationale: up
        ? `A valid 1-through-4 structure is complete and price has turned up off the wave-4 low. A fifth wave toward ~${fmtPrice(apprC.w5target)} is the higher-probability next move.`
        : `A valid 1-through-4 decline is complete and price has turned down off the wave-4 high. A fifth wave toward ~${fmtPrice(apprC.w5target)} is the higher-probability next move.`,
    };
  }

  // Repaint guard: the actionable call is "tentative" when it hinges on the still-forming
  // (provisional) last pivot — i.e. the same signal computed on CONFIRMED pivots only differs.
  // The stage read already uses confirmed pivots; this exposes when the *signal* would repaint.
  const corrC = labelCorrection(confirmed);
  const sigStable = signalFromStructure(impC, corrC, lastC, currentPrice, confirmed);
  const tentative = sig.signal !== 'HOLD' && stage !== 'approaching' && sigStable.signal !== sig.signal;
  let wavePosition = sig.wavePosition;
  if (tentative) wavePosition += ' · unconfirmed';

  // confidence — a call is scored by the structure that MADE it. The A-B-C and wave-2 calls used
  // to fall through to the impulse branch whenever any 6-pivot window existed, so they inherited
  // the fit of whichever impulse window scored best — usually one that breaks a hard rule, often
  // nowhere near the swings the call is about — and their Strong/Moderate/Low tier described a
  // different structure from the one on the card (35% of real-tape analyses). The two formulas
  // below are the ones the engine already applied to those structures when no window existed.
  let conf = 0.25;
  if (stage === 'approaching') conf = 0.4 + apprC.fibScore * 0.4;
  else if (sig.basis === 'correction') conf = 0.3 + corr.fibScore * 0.3;
  else if (sig.basis === 'wave2') conf = 0.45;     // a forming wave-2 count — moderate, not baseline
  else if (coreImp) {
    // data-snooping discount: the impulse is the best of `candidates` valid windows, so the
    // more windows that qualified, the more likely the winner is a lucky fit. Bonferroni-ish:
    // each doubling of candidates costs 0.05 confidence, capped at 0.15. One candidate → no cost.
    const snoop = Math.min(0.15, 0.05 * Math.log2(Math.max(1, coreImp.candidates || 1)));
    conf = (coreImp.hardValid ? 0.55 : 0.35) + coreImp.fibScore * 0.4 - snoop;
  }
  else if (corr) conf = 0.3 + corr.fibScore * 0.3;
  // Any HOLD — a stale impulse, no count at all, or a setup whose target is already behind it —
  // must not carry setup-grade confidence. (Approaching was exempt only because it never held.)
  if (sig.signal === 'HOLD') conf = Math.min(conf, 0.3);
  conf = Math.max(0.1, Math.min(0.95, conf));
  // The tier comes from the measured track record of this kind of setup, not from the fit.
  const evidence = sig.signal === 'HOLD' ? null : evidenceFor(setupKey(stage, sig.signal, sig.basis));
  const strength = strengthFromEvidence(evidence);

  // structure used for chart + sub-waves + rules + fib
  const displayStruct = stage === 'approaching' ? apprC : coreImp;
  const subwaves = displayStruct ? subdivide(series, displayStruct.pivots, depth, effPct) : [];
  const dateAt = idx => (series[idx] && series[idx].date) || null;
  const chan = channelRead(displayStruct);

  return {
    pivots, impulse: coreImp, approaching: stage === 'approaching' ? apprC : null,
    displayStruct, stage, subwaves,
    signal: sig.signal, strength, evidence, tentative,
    wavePosition, rationale: sig.rationale,
    confidence: conf, currentPrice,
    rules: displayStruct ? displayStruct.rules : [],
    w5date: (coreImp && coreImp.hardValid) ? dateAt(coreImp.pivots[5].i) : null,
    w4date: stage === 'approaching' ? dateAt(apprC.pivots[4].i) : null,
    w5target: stage === 'approaching' ? apprC.w5target : null,
    // --- practitioner layer (additive; none of it feeds signal / strength / confidence) ---
    risk: riskRead(stage, displayStruct, currentPrice),
    fibLevels: fibPrices(stage, displayStruct),
    guidelines: guidelinesFor(displayStruct),
    momentum: momentumRead(series, displayStruct, stage),
    structure: structureRead(stage, displayStruct),
    correction: corr,
    channel: chan,
    // Positive-only, for the same reason the risk target is: a trend channel extended far enough
    // to the right crosses zero, and a rail below zero is a line on a chart rather than a price.
    channelTarget: (chan && stage === 'approaching')
      ? (t => (isFinite(t) && t > 0 ? t : null))(channelUpper(chan, series.length - 1)) : null,
    altCount: (coreImp && coreImp.alt) ? {
      direction: coreImp.alt.direction, hardValid: coreImp.alt.hardValid, fibScore: coreImp.alt.fibScore,
      gap: coreImp.altGap, from: dateAt(coreImp.alt.pivots[0].i), to: dateAt(coreImp.alt.pivots[5].i),
    } : null,
  };
}


/* ---- Tape checks (since v1.22.0) ------------------------------------------------------------
   Facts about the DATA, never inputs to the count. analyze() does not read them, so they cannot
   move a fixture or the calibration table; they decide card badges and two filters.
   The jump rule was measured before it was written, on the pinned tape (40 symbols, 50,094 day
   pairs, split-adjusted). A close-to-close move of x1.4 either way (+40% or -28.6%) flags 16 of
   those days, all in AMC, BBAI and GME. Planted back into the same tape as UNADJUSTED splits, it
   catches 99.9% of them from 3:2 to 1:50, and 97.6% when the split day also falls 30% (only 1:2
   reverse splits slip through). It flags and never "fixes": a halving is a 2-for-1 split or a
   halving, and only the data source knows which. */
const TAPE_JUMP = 1.4;              // one-day close-to-close ratio, either way
const TAPE_DAYS = 20;               // sessions in the liquidity read
const TAPE_THIN = 250000;           // a median dollar volume under this reads as thin
const TAPE_PENNY = 5;               // the SEC's penny-stock line
const SPLIT_FACTORS = [1.5, 2, 3, 4, 5, 8, 10, 15, 20, 25, 30, 40, 50];
// The standard split that would explain a move by itself, if one is within 15%. '10:1' is a
// 10-for-1 split (the price falls), '1:10' a 1-for-10 reverse split (it rises), '3:2' the odd one.
// There is no '2:3': a 2-for-3 reverse split is so rare that naming it would only mislabel a real
// +40% to +72% day.
function splitShape(ratio) {
  const x = Math.abs(Math.log(ratio));
  let best = 0, gap = Infinity;
  for (const f of SPLIT_FACTORS) { const d = Math.abs(x - Math.log(f)); if (d < gap) { gap = d; best = f; } }
  if (!(gap <= Math.log(1.15))) return null;
  if (best === 1.5) return ratio < 1 ? '3:2' : null;
  return ratio < 1 ? best + ':1' : '1:' + best;
}
function tapeCheck(series) {
  const n = series ? series.length : 0, jumps = [];
  for (let i = 1; i < n; i++) {
    const a = series[i - 1].price, b = series[i].price;
    if (!(a > 0 && b > 0)) continue;
    const r = b / a;
    if (r >= TAPE_JUMP || r <= 1 / TAPE_JUMP) jumps.push({ i, date: series[i].date || null, ratio: r, split: splitShape(r) });
  }
  // liquidity: the median of close x volume over the last TAPE_DAYS sessions that report a volume
  const dv = []; let zeroVol = 0;
  for (let i = Math.max(0, n - TAPE_DAYS); i < n; i++) {
    const p = series[i];
    if (typeof p.v !== 'number' || !isFinite(p.v) || p.v < 0 || !(p.price > 0)) continue;
    dv.push(p.price * p.v);
    if (p.v === 0) zeroVol++;
  }
  dv.sort((x, y) => x - y);
  const m = dv.length >> 1;
  const dollarVol = !dv.length ? null : dv.length % 2 ? dv[m] : (dv[m - 1] + dv[m]) / 2;
  const last = n ? series[n - 1] : null, lastPrice = last ? last.price : null;
  return {
    jumps, dollarVol, zeroVol, volDays: dv.length,
    lastDate: last ? (last.date || null) : null, lastPrice,
    thin: dollarVol != null && (dollarVol < TAPE_THIN || zeroVol > 0),
    penny: lastPrice > 0 && lastPrice < TAPE_PENNY,
  };
}

/* ---- What changed since your last scan (since v1.24.0) ------------------------------------------
   engine_study's repaint finding: under a rolling window, 5-6% of confirmed pivots still move when
   one more bar arrives, and no engine change ends it, because the window's start moves every day.
   The cure is to say when it happened. A scan records each symbol's call; the next scan of the same
   symbol, from the same source at the same settings, compares. Like the tape checks, a fact about
   the analysis that never feeds it. */
function scanRecord(a, series) {
  const n = series.length, dateAt = i => (series[i] && series[i].date) || null, st = a.displayStruct;
  return {
    d: n ? dateAt(n - 1) : null, stage: a.stage, signal: a.signal, pos: a.wavePosition,
    // the count's identity is its pivots by DATE: a rolling window shifts every index daily
    piv: st ? st.pivots.map(p => dateAt(p.i) || '#' + (n - 1 - p.i)) : [],
  };
}
function scanDelta(prev, cur) {
  if (!prev || !cur) return null;
  if (prev.stage !== cur.stage || prev.signal !== cur.signal)
    return { kind: 'call', text: `was “${prev.pos} · ${prev.signal}”, now “${cur.pos} · ${cur.signal}”` };
  if ((prev.piv || []).join('|') !== (cur.piv || []).join('|'))
    return { kind: 'redrawn', text: 'same call, but the count was redrawn: its pivots moved' };
  return null;
}

/* ---- A live price against the count's own levels (since v1.26.0) ----------------------------------
   A card's stop, target and invalidation were read off the last daily close; a live quote can already
   be past one of them. Practitioner output like the risk read it reads: it never feeds the analysis.
   The invalidation is tested first because it is the furthest level and the gravest news. */
function quoteRead(k, price) {
  if (!k || !(price > 0)) return null;
  const up = !!k.tradeUp;
  if (k.invalid != null && (up ? price <= k.invalid : price >= k.invalid))
    return { state: 'invalid', text: 'past the invalidation level, so by the rules this count is broken' };
  if (up ? price <= k.stop : price >= k.stop) return { state: 'stopped', text: 'past the stop' };
  if (k.target != null && (up ? price >= k.target : price <= k.target)) return { state: 'target', text: 'at or past the target' };
  return { state: 'between', text: 'between the stop and the target' };
}

window.EWT = { generateDemoSeries, zigzag, analyze, adaptiveThreshold, CALIBRATION, fmtPrice, tapeCheck,
  scanRecord, scanDelta, quoteRead,
  TAPE: { JUMP: TAPE_JUMP, DAYS: TAPE_DAYS, THIN: TAPE_THIN, PENNY: TAPE_PENNY } };
