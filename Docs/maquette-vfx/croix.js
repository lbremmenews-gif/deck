// La croix sur l'œil d'un héros tombé (demande de Loïc, 9 décembre : « leur carte tombe sur le côté avec des croix sur les yeux »).
// Un rond de papier qui recouvre l'œil, cerné d'encre, barré d'une croix à l'encre. Une seule idée lisible : l'œil en croix.
//   node croix.js <dossier>   exporte croix_oeil.png (128 x 128, fond transparent)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const d = await p.evaluate(() => {
    const K = window.inkKit, c = document.createElement('canvas'); c.width = 128; c.height = 128; const x = c.getContext('2d'); x.lineJoin = 'round'; x.lineCap = 'round';
    const r = K.rnd(31);
    x.translate(64, 64);
    K.blob(x, r, 0, 0, 50, 50, '#f1e7cf', 7);
    K.line(x, r, [[-27, -29], [-8, -9], [10, 9], [28, 27]], 15, K.INK, 0.8);
    K.line(x, r, [[27, -28], [9, -8], [-9, 10], [-28, 28]], 15, K.INK, 0.8);
    return c.toDataURL('image/png');
  });
  fs.writeFileSync(path.join(out, 'croix_oeil.png'), Buffer.from(d.split(',')[1], 'base64'));
  await b.close(); console.log('croix_oeil.png');
})();
