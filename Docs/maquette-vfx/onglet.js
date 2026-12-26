// Les onglets de la Collection (20 décembre, polir) : avant, une rangée de mots nus soulignés. Maintenant de vrais intercalaires
// de classeur en papier, posés sur le trait de la page : bords tremblés à l'encre, bas ouvert (il se fond dans la page).
//   onglet_papier  120 x 72 (toile x2), presque blanc : le jeu le teinte (ouvert : blanc ; fermés : papier plus sombre).
//                  Neuf tranches : spriteBorder {x: 44, y: 20, z: 44, w: 44} (gauche, bas, droite, haut, en px de la toile x2),
//                  l'Image prend pixelsPerUnitMultiplier = 2.
//   node onglet.js <Resources/Ui>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const outU = process.argv[2];
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const url = await p.evaluate(() => {
    const K = window.inkKit, INK = K.INK, S = 2, W = 120, H = 72;
    const c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S);
    const r = K.rnd(9501);
    const pts = [[4, H + 2], [7, 16]];
    for (let i = 1; i <= 6; i++) { const a = Math.PI + i / 6 * Math.PI / 2; pts.push([18 + Math.cos(a) * 11, 16 + Math.sin(a) * 11]); }
    pts.push([W - 18, 5]);
    for (let i = 1; i <= 6; i++) { const a = -Math.PI / 2 + i / 6 * Math.PI / 2; pts.push([W - 18 + Math.cos(a) * 11, 16 + Math.sin(a) * 11]); }
    pts.push([W - 4, H + 2]);
    K.setAmp(1.2);
    K.shape(x, K.rnd(9502), pts, '#fbf7ec', 0, true);
    // un peu de grain et le bas qui s'enfonce sous la page
    for (let i = 0; i < 260; i++) { x.fillStyle = 'rgba(120,90,50,' + (0.03 + r() * 0.05) + ')'; x.fillRect(8 + r() * (W - 16), 8 + r() * (H - 10), 1, 1); }
    const g = x.createLinearGradient(0, H - 16, 0, H); g.addColorStop(0, 'rgba(90,60,30,0)'); g.addColorStop(1, 'rgba(90,60,30,0.10)');
    x.save(); K.wobblyPath(x, pts, K.rnd(9502), 1.2, true); x.clip(); x.fillStyle = g; x.fillRect(0, H - 16, W, 16); x.restore();
    K.line(x, K.rnd(9503), pts, 2.4, INK, 1.0);
    return c.toDataURL('image/png');
  });
  await b.close();
  const f = path.join(outU, 'onglet_papier.png'); fs.writeFileSync(f, Buffer.from(url.split(',')[1], 'base64'));
  if (!fs.existsSync(f + '.meta')) {
    const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
    fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')).replace(/spriteBorder: \{[^}]*\}/, 'spriteBorder: {x: 44, y: 20, z: 44, w: 44}'));
  }
  console.log('onglet_papier');
})();
