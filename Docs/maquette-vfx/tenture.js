// La tenture de l'élection (24 décembre) : le drap rouge à rayons, sa tringle dorée et ses franges, derrière la couronne et les cartes des candidats.
//   node tenture.js <Resources/Ui | -> [maquette.png <capture unity_election>]
// Mesures : UI/CombatScreen.GridElect.cs (ElectCloth…).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
(async () => {
  const [outU, preview, shot] = process.argv.slice(2), C = {}; for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.GridElect.cs'), 'utf8').matchAll(/\b(Elect\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const im = shot ? 'data:image/jpeg;base64,' + fs.readFileSync(shot).toString('base64') : null;
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ im, C }) => {
    const K = window.inkKit, W = C.ElectClothW, H = C.ElectClothH, RED = '#a63a2c', RAY = '#b44635', DARK = '#8c2f24', OCHRE = '#e0a92e';
    const c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d'); let s = 7400;
    // le drap : bords un peu rentrés, bas festonné sous le sol ocre
    K.setAmp(2.2); const cloth = [[26, 26], [W - 26, 26], [W - 34, H * .5], [W - 24, H - 8], [24, H - 8], [34, H * .5]];
    K.shape(x, K.rnd(s++), cloth, RED, 7);
    x.save(); x.beginPath(); x.moveTo(30, 30); x.lineTo(W - 30, 30); x.lineTo(W - 38, H * .5); x.lineTo(W - 28, H - 12); x.lineTo(28, H - 12); x.lineTo(38, H * .5); x.closePath(); x.clip();
    const cy = C.ElectCrownY - C.ElectClothY; x.fillStyle = RAY; for (let i = 0; i < 16; i++) { const a = i * Math.PI / 8 + .1, w = Math.PI / 24; x.beginPath(); x.moveTo(W / 2, cy); x.lineTo(W / 2 + 900 * Math.cos(a - w), cy + 900 * Math.sin(a - w)); x.lineTo(W / 2 + 900 * Math.cos(a + w), cy + 900 * Math.sin(a + w)); x.fill(); }
    x.restore();
    [[64, 60], [92, 40], [W - 64, 60], [W - 92, 40]].forEach(([q, d]) => K.line(x, K.rnd(s++), [[q, 40], [q + (q < W / 2 ? 5 : -5), H * .5], [q, H - d]], 3.5, DARK));
    // la frange dorée, puis la tringle et ses boules
    for (let i = 0; i < 22; i++) { const q = 38 + i * (W - 76) / 21; K.shape(x, K.rnd(s++), [[q - 13, 32], [q + 13, 32], [q + 9, 50], [q, 58], [q - 9, 50]], OCHRE, 4); }
    K.shape(x, K.rnd(s++), [[14, 14], [W - 14, 14], [W - 14, 34], [14, 34]], OCHRE, 6); K.blob(x, K.rnd(s++), 15, 24, 13, 13, OCHRE, 6); K.blob(x, K.rnd(s++), W - 15, 24, 13, 13, OCHRE, 6);
    const out = { election_tenture: c.toDataURL() };
    if (im) {
      const i = new Image(); i.src = im; await i.decode(); const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const g = m.getContext('2d'); g.drawImage(i, 0, 0, 1920, 1080);
      const k = i.width / 1920, put = (a, b2, w, h) => g.drawImage(i, a * k, b2 * k, w * k, h * k, a, b2, w, h); g.drawImage(c, 1413 - W / 2, C.ElectClothY);
      [[985, 276, 170, 276], [1216, 276, 172, 274], [1445, 276, 172, 276], [1680, 276, 172, 274], [960, 556, 912, 66]].forEach(q => put(...q));
      g.fillStyle = '#e0a92e'; [[962, 482, 22, 74], [1158, 482, 56, 74], [1390, 482, 54, 74], [1619, 482, 60, 74], [1854, 482, 18, 74]].forEach(q => g.fillRect(...q)); put(1384, 190, 62, 56);
      out.__vue = m.toDataURL();
    }
    return out;
  }, { im, C });
  await b.close();
  for (const [n, u] of Object.entries(files)) {
    const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; }
    if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
