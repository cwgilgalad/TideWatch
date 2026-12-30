// stdin: one JSON job per line {tape, at, opts}. stdout: one JSON line {sym, rows} per job.
const fs = require('fs'), rl = require('readline'), core = require('./engine_core.js');
const E = core.loadEngine(fs.readFileSync(process.argv[2], 'utf8').replace(/\r\n/g, '\n'));
rl.createInterface({ input: process.stdin }).on('line', line => {
  const j = JSON.parse(line);
  if (j.live) process.stdout.write(JSON.stringify({ sym: j.tape.sym, live: core.liveRead(E, j.tape, j.opts) }) + '\n');
  else process.stdout.write(JSON.stringify({ sym: j.tape.sym, rows: core.sampleTape(E, j.tape, j.at, j.opts) }) + '\n');
});
