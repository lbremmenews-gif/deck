// node hitsheet.js <dossier de sortie|-> [contact.png] [noms] : une planche 4 x 3 (12 images de 640 x 800) par coup de héros, touche_<nom>.png ; et une planche contact pour vérifier.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'hits.js') });
  const only = process.argv[4] ? process.argv[4].split(',') : null;
  const names = (await p.evaluate(() => window.hitNames)).filter(n => !only || only.indexOf(n) >= 0);
  if (process.argv[2] && process.argv[2] !== '-') { fs.mkdirSync(process.argv[2], { recursive: true });
    for (const n of names) { const d = await p.evaluate(n => { const c = document.createElement('canvas'); c.width = 2560; c.height = 2400; const x = c.getContext('2d'); for (let f = 0; f < 12; f++) { x.save(); x.translate((f % 4) * 640, Math.floor(f / 4) * 800); x.beginPath(); x.rect(0, 0, 640, 800); x.clip(); window.drawHit(x, n, f); x.restore(); } return c.toDataURL('image/png'); }, n);
      fs.writeFileSync(path.join(process.argv[2], 'touche_' + n + '.png'), Buffer.from(d.split(',')[1], 'base64')); } }
  if (process.argv[3]) { const d = await p.evaluate(names => { const w = 160, h = 200, c = document.createElement('canvas'); c.width = 12 * w; c.height = names.length * h; const x = c.getContext('2d'); x.fillStyle = '#e9dfc6'; x.fillRect(0, 0, c.width, c.height);
      names.forEach((n, j) => { for (let f = 0; f < 12; f++) { x.save(); x.translate(f * w, j * h); x.beginPath(); x.rect(0, 0, w, h); x.clip(); x.scale(w / 640, h / 800); x.fillStyle = 'rgba(40,36,46,0.18)'; x.fillRect(195, 275, 250, 390); window.drawHit(x, n, f); x.restore(); } x.fillStyle = '#15131a'; x.font = '15px sans-serif'; x.fillText(n, 6, j * h + 16); });
      return c.toDataURL('image/png'); }, names);
    fs.writeFileSync(process.argv[3], Buffer.from(d.split(',')[1], 'base64')); }
  await b.close(); console.log(names.length + ' coups de héros');
})();
