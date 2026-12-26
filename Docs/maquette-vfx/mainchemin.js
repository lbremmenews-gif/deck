// node mainchemin.js <dossier Art/UI> <aperçu.png> : la main du chemin, seule, sur fond transparent (512 × 800, poignet en haut).
// main_chemin.png (ouverte, au repos), main_chemin_levee.png (elle prend son élan, l'œil rouge), main_chemin_abattue.png (elle vient de frapper).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const shots = [['main_chemin', 0.4, 0], ['main_chemin_levee', 0.6, 0.62], ['main_chemin_abattue', 0.93, 0.95]];
  const out = process.argv[2]; if (out) fs.mkdirSync(out, { recursive: true });
  const all = [];
  for (const s of shots) { const d = await p.evaluate(s => { const c = document.createElement('canvas'); c.width = 512; c.height = 800; window.drawGodHand(c.getContext('2d'), 5, s[1], s[2], 0); return c.toDataURL('image/png'); }, s);
    all.push(d); if (out) fs.writeFileSync(path.join(out, s[0] + '.png'), Buffer.from(d.split(',')[1], 'base64')); }
  if (process.argv[3]) { const d = await p.evaluate(async all => { const c = document.createElement('canvas'); c.width = 512 * all.length; c.height = 800; const x = c.getContext('2d'); x.fillStyle = '#efe6d2'; x.fillRect(0, 0, c.width, c.height);
    for (let i = 0; i < all.length; i++) { const im = new Image(); im.src = all[i]; await im.decode(); x.drawImage(im, i * 512, 0); } return c.toDataURL('image/png'); }, all);
    fs.writeFileSync(process.argv[3], Buffer.from(d.split(',')[1], 'base64')); }
  await b.close(); console.log(shots.length + ' mains');
})();
