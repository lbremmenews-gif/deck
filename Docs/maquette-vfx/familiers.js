// node familiers.js <dossier Unity Resources/Familiers> <planche.png> : les trois familiers du Serpent, seuls, sur fond transparent.
// Par familier : familier_<id>.png (au repos) et familier_<id>_mord.png (il se jette sur l'ange). Carré 256 × 256, pieds en (128, 226), exporté à 2×.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'cardart.js') });
  const out = process.argv[2]; if (out) fs.mkdirSync(out, { recursive: true });
  const names = await p.evaluate(() => window.familiarNames);
  for (const n of names) for (const bite of [false, true]) {
    const d = await p.evaluate(([n, bite]) => { const c = document.createElement('canvas'); c.width = 512; c.height = 512; const x = c.getContext('2d'); x.scale(2, 2); window.drawFamiliar(x, n, bite); return c.toDataURL('image/png'); }, [n, bite]);
    if (out) fs.writeFileSync(path.join(out, 'familier_' + n + (bite ? '_mord' : '') + '.png'), Buffer.from(d.split(',')[1], 'base64'));
  }
  if (process.argv[3]) { const d = await p.evaluate(names => { const c = document.createElement('canvas'); c.width = 256 * 3; c.height = 256 * 2; const x = c.getContext('2d'); x.fillStyle = '#efe6d2'; x.fillRect(0, 0, c.width, c.height);
    names.forEach((n, i) => [false, true].forEach((bite, j) => { x.save(); x.translate(i * 256, j * 256); window.drawFamiliar(x, n, bite); x.restore(); })); return c.toDataURL('image/png'); }, names);
    fs.writeFileSync(process.argv[3], Buffer.from(d.split(',')[1], 'base64')); }
  await b.close(); console.log(names.length + ' familiers');
})();
