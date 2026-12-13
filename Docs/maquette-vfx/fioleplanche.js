// node fioleplanche.js <sortie.png> <catalogue.json> : la planche des fioles pour Loïc (flacon, nom, usage, effet).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const cat = JSON.parse(fs.readFileSync(process.argv[3], 'utf8')).fioles;
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'fioles.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const d = await p.evaluate(async ([cat, paper]) => {
    const names = window.fioleNames, cols = 6, rows = Math.ceil(names.length / cols), CW = 320, CH = 380, c = document.createElement('canvas');
    c.width = cols * CW; c.height = rows * CH + 110; const x = c.getContext('2d');
    const img = new Image(); await new Promise(r => { img.onload = r; img.src = paper; });
    for (let yy = 0; yy < c.height; yy += img.height) for (let xx = 0; xx < c.width; xx += img.width) x.drawImage(img, xx, yy);
    x.fillStyle = '#15131a'; x.textAlign = 'center'; x.font = 'bold 44px Georgia, serif'; x.fillText('Les fioles', c.width / 2, 62);
    x.font = 'italic 20px Georgia, serif'; x.fillText('Trois en poche. On les boit, on les tend à un allié ou on les lance sur un ange. Elles ne coûtent pas d\'énergie.', c.width / 2, 94);
    const wrap = (t, cx, y, w, lh) => { const ws = t.split(' '); let l = ''; for (const wd of ws) { if (x.measureText(l + wd).width > w && l) { x.fillText(l.trim(), cx, y); y += lh; l = ''; } l += wd + ' '; } x.fillText(l.trim(), cx, y); return y; };
    names.forEach((n, i) => { const f = cat[n] || { name: n, text: '', aim: 'None' }; const ox = (i % cols) * CW, oy = 110 + Math.floor(i / cols) * CH;
      x.save(); x.translate(ox + 60, oy + 4); window.drawFiole(x, n); x.restore();
      x.fillStyle = '#15131a'; x.font = 'bold 21px Georgia, serif'; x.fillText(f.name, ox + CW / 2, oy + 232);
      const use = f.aim === 'Enemy' ? 'à lancer sur un ange' : f.aim === 'Ally' ? 'à boire ou à tendre' : 'à déboucher';
      x.font = 'italic 16px Georgia, serif'; x.fillStyle = f.louche ? '#6b3f8f' : f.rare ? '#a8741a' : '#5b5560';
      x.fillText(use + (f.rare ? ' · rare' : '') + (f.louche ? ' · louche' : ''), ox + CW / 2, oy + 256);
      x.fillStyle = '#15131a'; x.font = '17px Georgia, serif'; wrap(f.text, ox + CW / 2, oy + 284, CW - 44, 22); });
    return c.toDataURL('image/png'); }, [cat, paper]);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64'));
  await b.close();
})();
