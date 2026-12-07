// node strikesheet.js <dossier de sortie> [contact.png] [noms] : une planche 4 x 4 (16 images de 640 x 800) par coup, coup_<nom>.png ; et une planche contact pour vérifier.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'strikes.js') });
  const only = process.argv[4] ? process.argv[4].split(',') : null;
  const names = (await p.evaluate(() => window.strikeNames)).filter(n => !only || only.indexOf(n) >= 0);
  if (process.argv[2] && process.argv[2] !== '-') { fs.mkdirSync(process.argv[2], { recursive: true });
    for (const n of names) { const d = await p.evaluate(n => { const c = document.createElement('canvas'); c.width = 2560; c.height = 3200; const x = c.getContext('2d'); for (let f = 0; f < 16; f++) { x.save(); x.translate((f % 4) * 640, Math.floor(f / 4) * 800); x.beginPath(); x.rect(0, 0, 640, 800); x.clip(); window.drawStrike(x, n, f); x.restore(); } return c.toDataURL('image/png'); }, n);
      fs.writeFileSync(path.join(process.argv[2], 'coup_' + n + '.png'), Buffer.from(d.split(',')[1], 'base64')); } }
  if (process.argv[3]) { const d = await p.evaluate(names => { const w = 150, h = 188, c = document.createElement('canvas'); c.width = 12 * w; c.height = names.length * h; const x = c.getContext('2d'); x.fillStyle = '#e9dfc6'; x.fillRect(0, 0, c.width, c.height);
      names.forEach((n, j) => { for (let i = 0; i < 12; i++) { const f = i < 10 ? i : i === 10 ? 11 : 13; x.save(); x.translate(i * w, j * h); x.beginPath(); x.rect(0, 0, w, h); x.clip(); x.scale(w / 640, h / 800); x.fillStyle = 'rgba(40,36,46,0.18)'; x.fillRect(195, 275, 250, 390); window.drawStrike(x, n, f); x.restore(); } }); return c.toDataURL('image/png'); }, names);
    fs.writeFileSync(process.argv[3], Buffer.from(d.split(',')[1], 'base64')); }
  await b.close(); console.log(names.length + ' coups');
})();
