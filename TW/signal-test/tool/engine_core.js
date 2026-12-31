// Runs the frozen engine over one price series. Pure functions: no I/O, no clock, no randomness.
// Used from Node and from a browser page, so the numbers cannot differ between the two.
function loadEngine(code) {
  const window = {};
  (new Function('window', code))(window);
  return window.EWT;
}

// The study's barrier test (engine_study.py section 5), written to also report where it ended.
// `p` are closes, `i0` the entry bar, `b` the log barrier, `H` the horizon.
// Returns [up, dn, exitBar, exitRatio]: up = a long was right, dn = a short was right.
function barrier(p, i0, b, H) {
  const p0 = p[i0], hi = Math.exp(b), lo = Math.exp(-b), end = Math.min(i0 + H, p.length - 1);
  for (let j = i0 + 1; j <= end; j++) {
    const x = p[j] / p0;
    if (x >= hi) return [1, 0, j, x];
    if (x <= lo) return [0, 1, j, x];
  }
  const x = p[end] / p0;                       // neither barrier: the sign of the move decides
  return [x > 1 ? 1 : 0, x < 1 ? 1 : 0, end, x];
}

// tape: {sym, dates[], p[], ended}. ended = the stock stopped trading before the dataset did.
// at: indexes of the bars to sample (the scan's last visible bar).
// Returns rows: [date, setup, b, up, dn, bars, ratio, lagUp, lagDn, lagRatio, swing]
function sampleTape(E, tape, at, o) {
  const { win, H, pct, floor } = o, out = [], n = tape.p.length;
  const ser = tape.p.map((price, i) => ({ price, date: tape.dates[i] }));
  for (const t of at) {
    if (t < win - 1) continue;
    if (t >= n - 1) continue;                               // no later price at all
    if (t + H > n - 1 && !tape.ended) continue;             // the dataset, not the stock, ran out
    const s = ser.slice(t - win + 1, t + 1);
    if (floor && s.some(x => x.price < floor)) continue;
    const r = E.analyze(s, { pct }), b = Math.log(1 + E.adaptiveThreshold(s, pct) / 100);
    const key = r.evidence ? r.evidence.setup : '';
    const m = barrier(tape.p, t, b, H);
    const l = t + 1 < n - 1 ? barrier(tape.p, t + 1, b, H) : [m[0], m[1], m[2], 1];
    const last = r.pivots.length ? r.pivots[r.pivots.length - 1].type : '';
    out.push([tape.dates[t], key, b, m[0], m[1], m[2] - t, m[3], l[0], l[1], l[3], last]);
  }
  return out;
}
// What the engine says about the newest bar. For the forward log.
function liveRead(E, tape, o) {
  const s = tape.p.map((price, i) => ({ price, date: tape.dates[i] })).slice(-o.win);
  const r = E.analyze(s, { pct: o.pct });
  return { date: s[s.length - 1].date, price: s[s.length - 1].price, bars: s.length,
           b: Math.log(1 + E.adaptiveThreshold(s, o.pct) / 100),
           setup: r.evidence ? r.evidence.setup : '', signal: r.signal, stage: r.stage,
           tentative: !!r.tentative, swing: r.pivots.length ? r.pivots[r.pivots.length - 1].type : '', wavePosition: r.wavePosition };
}
if (typeof module !== 'undefined') module.exports = { loadEngine, barrier, sampleTape, liveRead };
