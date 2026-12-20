// La poche vide d'une fiole (20 décembre) : avant, un carré de tirets faits de petits rectangles (on aurait dit un gabarit oublié).
// Maintenant, la silhouette d'un flacon à l'encre, en tirets tremblés, comme un emplacement dessiné dans le Livre.
//   poche_vide  64 x 64, encre ; le jeu la teinte en crème sur fond sombre.
//   sablier     48 x 64, en blanc : le sablier des « En attente des autres… » (UI/WaitDots.cs), teint à la couleur du texte.
//   poche_petite 32 x 32, trait plein : la même poche en 19 px sous les portraits des autres joueurs.
//   fiole_poche_vide 136 x 120, crème : la poche vide de la barre du haut (couture en tirets, rabat, ombre d'un flacon).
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
    // la poche vide en tout petit (19 px sous les portraits des autres joueurs) : un flacon qui remplit sa case,
    // trait continu et épais, panse à peine teintée ; les tirets fins de poche_vide s'y effaçaient (revue PC 20 du 20 déc.)
    const h = document.createElement('canvas'); h.width = 32 * 4; h.height = 32 * 4; const z = h.getContext('2d'); z.scale(4, 4);
    const u = K.rnd(9403), fl = [];
    fl.push([13, 3], [19, 3], [19, 9]);
    for (let i = 0; i <= 22; i++) { const a = -Math.PI / 2 + 0.5 + i / 22 * (Math.PI * 2 - 1.0); fl.push([16 + Math.cos(a) * 12.5, 19 + Math.sin(a) * 11.5]); }
    fl.push([13, 9], [13, 3]);
    z.globalAlpha = 0.22; K.shape(z, u, fl, INK, 0); z.globalAlpha = 1;
    K.line(z, u, fl, 2.4, INK, 0.25);
    K.line(z, u, [[11, 2.5], [21, 2.5]], 2.6, INK, 0.2);
    // la poche vide de la barre du haut (fiole_poche_vide, 136 x 120, sur la barre sombre) : avant, un carré de tirets crème.
    // Maintenant la même poche que fiole_poche, mais en couture crème (tirets tremblés), son rabat, et l'ombre pâle d'un flacon dedans.
    const v = document.createElement('canvas'); v.width = 136 * 3; v.height = 120 * 3; const w = v.getContext('2d'); w.scale(3, 3);
    const q2 = K.rnd(9404), CR = '#efe3c8';
    const dashed = (pts, lw, alpha) => {
      let acc = 0, on = true, seg = [pts[0]];
      for (let i = 1; i < pts.length; i++) {
        const [ax, ay] = pts[i - 1], [bx, by] = pts[i], L = Math.hypot(bx - ax, by - ay); let t = 0;
        while (t < L) { const st = Math.min(L - t, (on ? 9 : 6) - acc); t += st; acc += st; const q = [ax + (bx - ax) * t / L, ay + (by - ay) * t / L]; if (on) seg.push(q);
          if (acc >= (on ? 9 : 6)) { if (on && seg.length > 1) { w.globalAlpha = alpha; K.line(w, q2, seg, lw, CR, 0.6); w.globalAlpha = 1; } on = !on; acc = 0; seg = [q]; } }
      }
      if (on && seg.length > 1) { w.globalAlpha = alpha; K.line(w, q2, seg, lw, CR, 0.6); w.globalAlpha = 1; }
    };
    dashed([[10, 12], [126, 9], [125, 110], [11, 111], [10, 12]], 3.2, 0.85);
    dashed([[16, 28], [68, 33], [120, 27]], 2.4, 0.7);
    // l'ombre du flacon attendu
    const fl2 = [[62, 46], [74, 46], [74, 56]];
    for (let i = 0; i <= 20; i++) { const a = -Math.PI / 2 + 0.55 + i / 20 * (Math.PI * 2 - 1.1); fl2.push([68 + Math.cos(a) * 20, 78 + Math.sin(a) * 19]); }
    fl2.push([62, 56], [62, 46]);
    w.globalAlpha = 0.16; K.shape(w, q2, fl2, CR, 0); w.globalAlpha = 0.4; K.line(w, q2, fl2, 2, CR, 0.4); w.globalAlpha = 1;
    return [poche, g.toDataURL('image/png'), h.toDataURL('image/png'), v.toDataURL('image/png')];
  });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  ['poche_vide', 'sablier', 'poche_petite', 'fiole_poche_vide'].forEach((n, i) => {
    const buf = Buffer.from(out[i].split(',')[1], 'base64');
    const f = path.join(outU, n + '.png'); fs.writeFileSync(f, buf);
    if (preview) fs.writeFileSync(preview.replace(/\.png$/, '_' + n + '.png'), buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  });
  console.log('poche_vide, sablier, poche_petite, fiole_poche_vide');
})();
