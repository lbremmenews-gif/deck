const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.resolve(__dirname, '../cards.js') });
  const names = process.argv[2].split(',');
  for (const n of names) { const d = await p.evaluate(n => { const c = document.createElement('canvas'); c.width = 512; c.height = 800; const x = c.getContext('2d'); const P = { an: 0, st: 0, act: 0, hop: 0, t: 0, f: 0 }; window.drawCard(n, x, 'idle', -0.001, 0, 0); return c.toDataURL('image/png'); }, n);
    for (const dir of process.argv.slice(3)) fs.writeFileSync(path.join(dir, 'carte_' + n + '.png'), Buffer.from(d.split(',')[1], 'base64')); }
  await b.close();
})();
