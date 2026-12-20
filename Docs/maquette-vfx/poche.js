// La poche vide d'une fiole (20 décembre) : avant, un carré de tirets faits de petits rectangles (on aurait dit un gabarit oublié).
// Maintenant, la silhouette d'un flacon à l'encre, en tirets tremblés, comme un emplacement dessiné dans le Livre.
//   poche_vide  64 x 64, encre ; le jeu la teinte en crème sur fond sombre.
//   sablier     48 x 64, en blanc : le sablier des « En attente des autres… » (UI/WaitDots.cs), teint à la couleur du texte.
//   node poche.js <Resources/Ui> [apercu.png]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const out = await p.evaluate(() => {
    const K = window.inkKit, INK = K.INK, S = 3;
    const c = document.createElement('canvas'); c.width = 64 * S; c.height = 64 * S; const x = c.getContext('2d'); x.scale(S, S);
    const r = K.rnd(9401);
    // le flacon : col, épaules, panse ronde
    const pts = [];
    pts.push([27, 8], [37, 8], [37, 18]);
    for (let i = 0; i <= 28; i++) { const a = -Math.PI / 2 + 0.55 + i / 28 * (Math.PI * 2 - 1.1); pts.push([32 + Math.cos(a) * 19, 38 + Math.sin(a) * 18]); }
    pts.push([27, 18], [27, 8]);
    // en tirets : on trace un segment sur deux le long du contour
    let acc = 0, on = true, seg = [pts[0]];
    for (let i = 1; i < pts.length; i++) {
      const [ax, ay] = pts[i - 1], [bx, by] = pts[i], L = Math.hypot(bx - ax, by - ay);
      let t = 0;
      while (t < L) {
        const step = Math.min(L - t, 5 - acc); t += step; acc += step;
        const q = [ax + (bx - ax) * t / L, ay + (by - ay) * t / L];
        if (on) seg.push(q);
        if (acc >= 5) { if (on && seg.length > 1) K.line(x, r, seg, 2.2, INK, 0.5); on = !on; acc = 0; seg = [q]; }
      }
    }
    if (on && seg.length > 1) K.line(x, r, seg, 2.2, INK, 0.5);
    // le bouchon, plein mais pâle
    x.globalAlpha = 0.5; K.shape(x, r, [[25, 4], [39, 4], [39, 8], [25, 8]], null, 1.8); x.globalAlpha = 1;
    const poche = c.toDataURL('image/png');
    // le sablier des attentes (WaitDots) : dessiné en blanc, le jeu le teinte à la couleur du texte ; 48 x 64
    const g = document.createElement('canvas'); g.width = 48 * S; g.height = 64 * S; const y = g.getContext('2d'); y.scale(S, S);
    const q = K.rnd(9402), W = '#ffffff';
    K.line(y, q, [[6, 5], [42, 5]], 3.2, W, 0.6); K.line(y, q, [[6, 59], [42, 59]], 3.2, W, 0.6);
    K.line(y, q, [[11, 6], [12, 20], [22, 31], [12, 43], [11, 58]], 2.4, W, 0.6);
    K.line(y, q, [[37, 6], [36, 20], [26, 31], [36, 43], [37, 58]], 2.4, W, 0.6);
    y.globalAlpha = 0.75; K.shape(y, q, [[15, 22], [33, 22], [24, 30]], W, 0); K.shape(y, q, [[13, 57], [35, 57], [24, 47]], W, 0);
    K.line(y, q, [[24, 31], [24, 47]], 1.2, W, 0.3); y.globalAlpha = 1;
    return [poche, g.toDataURL('image/png')];
  });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  ['poche_vide', 'sablier'].forEach((n, i) => {
    const buf = Buffer.from(out[i].split(',')[1], 'base64');
    const f = path.join(outU, n + '.png'); fs.writeFileSync(f, buf);
    if (preview) fs.writeFileSync(preview.replace(/\.png$/, '_' + n + '.png'), buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  });
  console.log('poche_vide, sablier');
})();
