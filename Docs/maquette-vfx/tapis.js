// Le tapis de jeu sous le deck, la pioche et la défausse (24 décembre) : un feutre blanc cousu, teinté par le jeu (UI/CombatScreen.Piles.cs).
//   tapis_cartes : l'ourlet d'encre, la couture, un losange piqué et un grand œil ton sur ton au milieu.
//   node tapis.js <Resources/Ui>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project');
(async () => {
  const [outU] = process.argv.slice(2), b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const url = await p.evaluate(() => {
    const K = window.inkKit, c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d'), INK = '#15131a', D = '#dedede', L = '#ececec';
    const box = d => [[d, d], [1920 - d, d], [1920 - d, 1080 - d], [d, 1080 - d]];
    x.fillStyle = '#ffffff'; x.fillRect(0, 0, 1920, 1080);
    // le losange piqué : de petites croix, une rangée sur deux décalée
    x.strokeStyle = D; x.lineWidth = 3; x.lineCap = 'round'; const r = K.rnd(7301);
    for (let j = 0; j < 14; j++) for (let i = 0; i < 25; i++) { const px = 60 + i * 80 + (j % 2) * 40 + (r() - .5) * 5, py = 62 + j * 80 + (r() - .5) * 5, s = 6; x.beginPath(); x.moveTo(px - s, py); x.lineTo(px + s, py); x.moveTo(px, py - s); x.lineTo(px, py + s); x.stroke(); }
    // l'œil au milieu, ton sur ton, dans son rond de rayons
    x.save(); x.translate(960, 640); x.fillStyle = '#ffffff'; x.beginPath(); x.arc(0, 0, 330, 0, 7); x.fill(); x.fillStyle = L;
    for (let k = 0; k < 24; k++) { const a = k * Math.PI / 12, w = .07; x.beginPath(); x.moveTo(Math.cos(a - w) * 215, Math.sin(a - w) * 215); x.lineTo(Math.cos(a) * (k % 2 ? 285 : 318), Math.sin(a) * (k % 2 ? 285 : 318)); x.lineTo(Math.cos(a + w) * 215, Math.sin(a + w) * 215); x.fill(); }
    x.strokeStyle = D; x.lineWidth = 7; x.beginPath(); x.arc(0, 0, 198, 0, 7); x.stroke();
    x.beginPath(); x.moveTo(-160, 0); x.quadraticCurveTo(0, -125, 160, 0); x.quadraticCurveTo(0, 125, -160, 0); x.closePath(); x.fillStyle = L; x.fill(); x.stroke();
    x.fillStyle = D; x.beginPath(); x.arc(0, 0, 46, 0, 7); x.fill(); x.fillStyle = '#ffffff'; x.beginPath(); x.arc(-13, -14, 13, 0, 7); x.fill(); x.restore();
    // l'ourlet : une bande plus sombre, un trait d'encre, et la couture en petits points
    x.fillStyle = '#c4c4c4'; x.beginPath(); x.rect(0, 0, 1920, 1080); x.rect(30, 30, 1860, 1020); x.fill('evenodd');
    K.setAmp(2); K.wobblyPath(x, box(30), K.rnd(7302), 2, true); x.strokeStyle = INK; x.lineWidth = 7; x.stroke();
    x.setLineDash([20, 13]); K.wobblyPath(x, box(48), K.rnd(7303), 1, true); x.strokeStyle = D; x.lineWidth = 4; x.stroke(); x.setLineDash([]);
    return c.toDataURL();
  });
  await b.close(); if (outU === '-') return;
  const f = path.join(outU, 'tapis_cartes.png'); fs.writeFileSync(f, Buffer.from(url.split(',')[1], 'base64'));
  if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
})();
