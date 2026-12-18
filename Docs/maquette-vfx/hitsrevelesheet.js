// node hitsrevelesheet.js <dossier de sortie|-> [contact.png] [noms] [carte visée] [images] : une planche 5 x 4 (20 images de 640 x 800) par coup du révélé,
// touche_revele_<nom>.png ; et une planche contact (une ligne de 20 images par coup, posées sur une carte de héros) pour vérifier.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'hits.js', 'hitsrevele.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const only = process.argv[4] && process.argv[4] !== '-' ? process.argv[4].split(',') : null, victim = process.argv[5] || 'hibou';
  const names = (await p.evaluate(() => window.revealedHitNames)).filter(n => !only || only.indexOf(n) >= 0);
  if (process.argv[2] && process.argv[2] !== '-') { fs.mkdirSync(process.argv[2], { recursive: true });
    for (const n of names) { const d = await p.evaluate(n => { const c = document.createElement('canvas'); c.width = 3200; c.height = 3200; const x = c.getContext('2d'); for (let f = 0; f < 20; f++) { x.save(); x.translate((f % 5) * 640, Math.floor(f / 5) * 800); x.beginPath(); x.rect(0, 0, 640, 800); x.clip(); window.drawRevealedHit(x, n, f); x.restore(); } return c.toDataURL('image/png'); }, n);
      fs.writeFileSync(path.join(process.argv[2], 'touche_revele_' + n + '.png'), Buffer.from(d.split(',')[1], 'base64')); } }
  if (process.argv[3]) { const frames = process.argv[6] ? process.argv[6].split(',').map(Number) : null;   // [images] : seulement celles-là, en grand
    const d = await p.evaluate(a => { const [names, victim, frames] = a; const fr = frames || Array.from({ length: 20 }, (_, i) => i), per = frames ? frames.length : 10, w = frames ? 448 : 256, h = w * 1.25, rows = Math.ceil(fr.length / per);
      const c = document.createElement('canvas'); c.width = per * w; c.height = names.length * rows * h; const x = c.getContext('2d'); x.fillStyle = '#e9dfc6'; x.fillRect(0, 0, c.width, c.height);
      const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(victim, one.getContext('2d'), 'idle', 0.3, 0, 0);
      names.forEach((n, j) => fr.forEach((f, i) => { const X = (i % per) * w, Y = (j * rows + Math.floor(i / per)) * h; x.save(); x.translate(X, Y); x.beginPath(); x.rect(0, 0, w, h); x.clip(); x.scale(w / 640, h / 800); x.drawImage(one, 195, 275, 250, 390); window.drawRevealedHit(x, n, f); x.restore();
        x.fillStyle = '#15131a'; x.font = '13px sans-serif'; x.fillText(n + ' ' + f, X + 5, Y + 14); }));
      return c.toDataURL('image/jpeg', 0.9); }, [names, victim, frames]);
    fs.writeFileSync(process.argv[3], Buffer.from(d.split(',')[1], 'base64')); }
  await b.close(); console.log(names.length + ' coups du révélé');
})();
