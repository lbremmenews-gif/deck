// node artsheet.js <contact.png> [dossier] [échelle] : planche contact des illustrations de cartes, et une image par carte (<id>.png) dans le dossier.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'familiersanim.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'cardart.js') }); // les familiers des cartes viennent des bêtes animées
  const only = process.argv[5] ? process.argv[5].split(',') : null;
  const names = (await p.evaluate(() => window.cardArtNames)).filter(n => !only || only.indexOf(n) >= 0);
  const d = await p.evaluate(names => { const cols = 4, rows = Math.ceil(names.length / cols), c = document.createElement('canvas'); c.width = cols * 324; c.height = rows * 244; const x = c.getContext('2d'); x.fillStyle = '#8a8478'; x.fillRect(0, 0, c.width, c.height);
    names.forEach((n, i) => { x.save(); x.translate((i % cols) * 324, Math.floor(i / cols) * 244); window.drawCardArt(x, n); x.fillStyle = '#fff'; x.font = '14px sans-serif'; x.fillText(n, 8, 238); x.restore(); }); return c.toDataURL('image/png'); }, names);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64'));
  if (process.argv[3]) { const k = parseFloat(process.argv[4] || '1.5'); fs.mkdirSync(process.argv[3], { recursive: true });
    for (const n of names) { const s = await p.evaluate(([n, k]) => { const c = document.createElement('canvas'); c.width = Math.round(324 * k); c.height = Math.round(224 * k); const x = c.getContext('2d'); x.scale(k, k); window.drawCardArt(x, n); return c.toDataURL('image/png'); }, [n, k]); fs.writeFileSync(path.join(process.argv[3], n + '.png'), Buffer.from(s.split(',')[1], 'base64')); } }
  await b.close(); console.log(names.length + ' illustrations');
})();
