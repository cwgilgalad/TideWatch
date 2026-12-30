// Random-walk panels with a shared market, moving volatility and fat tails, with or without a planted edge.
// argv: engine.js seed stocks bars plantedSetup driftPerBar. Prints one JSON line per tape.
const fs = require('fs'), core = require('./engine_core.js');
const E = core.loadEngine(fs.readFileSync(process.argv[2], 'utf8').replace(/\r\n/g, '\n'));
const [seed, S, N] = process.argv.slice(3, 6).map(Number), plant = process.argv[6] || '', drift = Number(process.argv[7] || 0);
let s = seed >>> 0;
const rnd = () => { s = (s + 0x6D2B79F5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
const g = () => { let u = 0; while (!u) u = rnd(); return Math.sqrt(-2 * Math.log(u)) * Math.cos(2 * Math.PI * rnd()); };
const fat = () => g() * (rnd() < 0.05 ? 2.5 : 0.85);
const dates = []; for (let d = new Date('1990-01-01T00:00:00Z'); dates.length < N; d = new Date(+d + 864e5)) if (d.getUTCDay() % 6) dates.push(d.toISOString().slice(0, 10));
const mkt = []; let lv = 0;
for (let i = 0; i < N; i++) { lv = 0.98 * lv + 0.12 * g(); mkt.push(0.0002 + 0.009 * Math.exp(lv) * fat()); }
const sign = plant.endsWith('long') ? 1 : -1;
for (let k = 0; k < S; k++) {
  const beta = 0.5 + rnd(), iv = 0.007 + 0.018 * rnd(), a = 0.0002 * g(), p = [100], ser = [{ price: 100, date: dates[0] }]; let until = -1;
  for (let i = 1; i < N; i++) {
    const x = p[i - 1] * Math.exp(beta * mkt[i] + a + iv * fat() + (i <= until ? sign * drift * iv : 0));
    p.push(x); ser.push({ price: x, date: dates[i] });
    if (drift && i % 5 === 0 && i >= 239 && i > until) {
      const r = E.analyze(ser.slice(i - 239), { pct: 6 });
      if (r.evidence && r.evidence.setup === plant) until = i + 40;
    }
  }
  console.log(JSON.stringify({ sym: 'S' + k, dates, p, ended: false }));
}
