// Les deux panneaux de choix du menu (Jouer seul / à plusieurs, Créer / Rejoindre une table ; 20 décembre, polir) : avant, des
// rectangles crème tout plats. Maintenant une feuille du papier du Livre (outils/papier.png), bords tremblés à l'encre, ombre courte ;
// au survol, la même feuille cernée d'un trait ocre. Mêmes tailles que les anciens dessins (le code ne change pas) :
//   panneau_mode         400 x 640 (feuille 380 x 620 au centre)
//   panneau_mode_survol  424 x 664 (même feuille, trait ocre autour)
//   node panneaux.js <Art/UI>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname;
(async () => {
  const outA = process.argv[2];
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.join(HERE, 'outils/papier.png')).toString('base64');
  const out = await p.evaluate(async (paper) => {
    const K = window.inkKit, INK = K.INK, YELLOW = K.YELLOW;
    const im = new Image(); im.src = paper; await im.decode();
    const S = 2, PW = 380, PH = 620;
    const draw = (W, H, hover) => {
      const c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S);
      const L = (W - PW) / 2, T = (H - PH) / 2, edge = [[L, T], [L + PW, T], [L + PW, T + PH], [L, T + PH]];
      K.setAmp(1.4);
      x.save(); x.shadowColor = 'rgba(40,20,10,0.38)'; x.shadowBlur = 8; x.shadowOffsetX = 2; x.shadowOffsetY = 4; K.shape(x, K.rnd(9601), edge, '#ece2c8', 0); x.restore();
      x.save(); K.wobblyPath(x, edge, K.rnd(9601), 1.4, true); x.clip();
      x.drawImage(im, 700, 60, 380 * 1.6, 620 * 1.6, L, T, PW, PH); // reste dans papier.png (1920 x 1080)
      x.fillStyle = 'rgba(246,238,214,0.5)'; x.fillRect(L, T, PW, PH);
      const g = x.createRadialGradient(L + PW / 2, T + PH / 2, PW * 0.35, L + PW / 2, T + PH / 2, PH * 0.62);
      g.addColorStop(0, 'rgba(120,84,40,0)'); g.addColorStop(1, 'rgba(120,84,40,0.2)'); x.fillStyle = g; x.fillRect(L, T, PW, PH);
      const r = K.rnd(9602);
      for (let i = 0; i < 6; i++) { const px = L + 20 + r() * (PW - 40), py = T + 20 + r() * (PH - 40), rad = 5 + r() * 12; const o = x.createRadialGradient(px, py, 0, px, py, rad); o.addColorStop(0, 'rgba(150,104,52,0.09)'); o.addColorStop(1, 'rgba(150,104,52,0)'); x.fillStyle = o; x.fillRect(px - rad, py - rad, 2 * rad, 2 * rad); }
      x.restore();
      K.shape(x, K.rnd(9603), edge, null, 4);
      const a = 11; K.line(x, K.rnd(9604), [[L + a, T + a], [L + PW - a, T + a], [L + PW - a, T + PH - a], [L + a, T + PH - a], [L + a, T + a]], 1.2, INK, 0.8);
      if (hover) { K.setAmp(1.8); x.save(); x.strokeStyle = YELLOW; x.lineWidth = 7; x.lineJoin = 'round'; K.wobblyPath(x, [[L - 5, T - 5], [L + PW + 5, T - 5], [L + PW + 5, T + PH + 5], [L - 5, T + PH + 5]], K.rnd(9605), 1.8, true); x.stroke(); x.restore(); }
      return c.toDataURL('image/png');
    };
    return [draw(400, 640, false), draw(424, 664, true)];
  }, paper);
  await b.close();
  ['panneau_mode', 'panneau_mode_survol'].forEach((n, i) => fs.writeFileSync(path.join(outA, n + '.png'), Buffer.from(out[i].split(',')[1], 'base64')));
  console.log('panneau_mode, panneau_mode_survol');
})();
