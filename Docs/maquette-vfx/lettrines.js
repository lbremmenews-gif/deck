// node lettrines.js <dossier de sortie> <police.ttf> [planche.png] : les lettrines des titres de cartes.
// Une tuile par majuscule : carré rouge au trait du jeu, quatre points d'or, lettre gothique crème cernée d'encre.
// Fichiers lettrine_<code Unicode en 4 chiffres hexadécimaux>.png, 128 × 128, fond transparent (le carré fait 46 unités sur 53).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const LETTERS = 'ABCDEFGHIJKLMNOPQRSTUVWXYZÉÈÊÀÂÎÔŒÇÙ';
(async () => {
  const out = process.argv[2], font = process.argv[3], sheet = process.argv[4];
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><head><style>@font-face{font-family:"Lettrine";src:url(data:font/ttf;base64,' + fs.readFileSync(font).toString('base64') + ');}</style></head><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  await p.evaluate(async () => { await document.fonts.load('40px "Lettrine"'); await document.fonts.ready; });
  const tiles = await p.evaluate(([LETTERS, process_k]) => {
    const K = window.inkKit, S = 128, U = 53, k = S / U, bs = 46, o = (U - bs) / 2;
    return LETTERS.split('').map((L, i) => {
      const c = document.createElement('canvas'); c.width = S; c.height = S; const x = c.getContext('2d'); x.scale(k, k);
      const r = K.rnd(L.charCodeAt(0) * 7 + 3);
      K.shape(x, r, [[o, o], [o + bs, o], [o + bs, o + bs], [o, o + bs]], K.RED, 3.5);
      [[5, 5], [bs - 5, 5], [5, bs - 5], [bs - 5, bs - 5]].forEach(q => K.blob(x, r, o + q[0], o + q[1], 2.2, 2.2, K.YELLOW, 0));
      let fs2 = bs * (parseFloat(process_k) || 0.92), m, w, asc, desc, l, rr;
      x.textAlign = 'left'; x.textBaseline = 'alphabetic';
      // la lettre tient dans le carré : on la réduit tant que son encre dépasse (M, W, Œ, lettres accentuées)
      do { x.font = fs2 + 'px "Lettrine"'; m = x.measureText(L); l = m.actualBoundingBoxLeft; rr = m.actualBoundingBoxRight; asc = m.actualBoundingBoxAscent; desc = m.actualBoundingBoxDescent; w = l + rr; fs2 -= 1; } while ((w > bs - 9 || asc + desc > bs - 8) && fs2 > 14);
      const tx = o + (bs - w) / 2 + l, ty = o + bs / 2 + (asc - desc) / 2;   // la lettre est centrée sur son encre, pas sur sa ligne de base
      x.lineWidth = 2.5; x.strokeStyle = K.INK; x.lineJoin = 'round'; x.strokeText(L, tx, ty); x.fillStyle = K.CREAM; x.fillText(L, tx, ty);
      return [L, c.toDataURL('image/png')];
    });
  }, [LETTERS, process.argv[5] || '']);
  fs.mkdirSync(out, { recursive: true });
  for (const [L, d] of tiles) fs.writeFileSync(path.join(out, 'lettrine_' + L.codePointAt(0).toString(16).toUpperCase().padStart(4, '0') + '.png'), Buffer.from(d.split(',')[1], 'base64'));
  if (sheet) {
    const d = await p.evaluate(tiles => new Promise(res => { const cols = 12, c = document.createElement('canvas'); c.width = cols * 136 + 8; c.height = Math.ceil(tiles.length / cols) * 136 + 8; const x = c.getContext('2d'); x.fillStyle = '#efe5cd'; x.fillRect(0, 0, c.width, c.height); let n = 0;
      tiles.forEach((t, i) => { const im = new Image(); im.onload = () => { x.drawImage(im, 8 + (i % cols) * 136, 8 + Math.floor(i / cols) * 136); if (++n === tiles.length) res(c.toDataURL('image/png')); }; im.src = t[1]; }); }), tiles);
    fs.writeFileSync(sheet, Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close(); console.log(tiles.length + ' lettrines');
})();
