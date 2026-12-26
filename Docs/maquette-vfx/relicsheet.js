// node relicsheet.js <contact.png> [dossier] [taille] [id] : planche des reliques, et une image par relique (<id>.png, fond transparent) dans le dossier.
// Avec un id en dernier, seule cette relique est écrite dans le dossier (pour en ajouter une sans réécrire les autres).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'relics.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const names = await p.evaluate(() => window.relicNames);
  const d = await p.evaluate(names => { const cols = 8, rows = Math.ceil(names.length / cols), c = document.createElement('canvas'); c.width = cols * 220; c.height = rows * 240; const x = c.getContext('2d'); x.fillStyle = '#e9dfc6'; x.fillRect(0, 0, c.width, c.height);
    names.forEach((n, i) => { x.save(); x.translate((i % cols) * 220 + 10, Math.floor(i / cols) * 240 + 6); window.drawRelic(x, n); x.fillStyle = '#15131a'; x.font = '15px Georgia, serif'; x.textAlign = 'center'; x.fillText(n, 100, 222); x.restore(); });
    return c.toDataURL('image/png'); }, names);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64'));
  if (process.argv[3]) { const size = parseInt(process.argv[4] || '256', 10); fs.mkdirSync(process.argv[3], { recursive: true });
    for (const n of names) { if (process.argv[5] && n !== process.argv[5]) continue; const s = await p.evaluate(([n, size]) => { const c = document.createElement('canvas'); c.width = size; c.height = size; const x = c.getContext('2d'); x.scale(size / 200, size / 200); window.drawRelic(x, n); return c.toDataURL('image/png'); }, [n, size]); fs.writeFileSync(path.join(process.argv[3], n + '.png'), Buffer.from(s.split(',')[1], 'base64')); } }
  await b.close(); console.log(names.length + ' reliques');
})();
