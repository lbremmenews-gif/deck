// La mouche du titre (20 décembre, polir : « trop austère ») : quand la souris ne bouge plus, une mouche à la plume vient tourner
// autour du grand œil de la page de titre, et l'œil la suit au lieu de la souris. Deux images (ailes hautes, ailes basses).
//   mouche_a, mouche_b   48 x 40 (toile x2)
// node mouche.js <Resources/Ui> [apercu.png]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const out = await p.evaluate(() => {
    const K = window.inkKit, INK = K.INK, S = 2;
    function draw(up) {
      const W = 48, H = 40, c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S);
      K.setAmp(0.5);
      // ailes : deux gouttes pâles, hautes ou basses
      if (up) {
        K.blob(x, K.rnd(9901), 19, 11, 7, 9, 'rgba(225,235,240,0.9)', 2);
        K.blob(x, K.rnd(9902), 28, 10, 7, 9, 'rgba(225,235,240,0.9)', 2);
      } else {   // ailes rabattues en arrière, à plat sur le dos
        K.blob(x, K.rnd(9901), 12, 17, 10, 5, 'rgba(225,235,240,0.9)', 2);
        K.blob(x, K.rnd(9902), 15, 21, 10, 5, 'rgba(225,235,240,0.9)', 2);
      }
      // corps et tête
      K.blob(x, K.rnd(9903), 22, 24, 11, 7, INK, 0);
      K.blob(x, K.rnd(9904), 35, 23, 6, 6, INK, 0);
      K.blob(x, K.rnd(9905), 37, 21, 2.4, 2.4, K.RED, 0);
      // pattes
      for (let i = 0; i < 3; i++) K.line(x, K.rnd(9910 + i), [[17 + i * 6, 29], [14 + i * 7, 35]], 1.5, INK, 0.3);
      return c.toDataURL('image/png');
    }
    return { mouche_a: draw(true), mouche_b: draw(false) };
  });
  for (const [name, url] of Object.entries(out)) {
    const f = path.join(outU, name + '.png'); fs.writeFileSync(f, Buffer.from(url.split(',')[1], 'base64'));
    if (!fs.existsSync(f + '.meta')) {
      const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
      fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
    }
    console.log(name);
  }
  if (preview) {
    const p2 = await b.newPage({ viewport: { width: 300, height: 140 } });
    await p2.setContent(`<body style="margin:0;background:#cfe0e0">${Object.values(out).map(u => `<img src="${u}" style="width:120px;margin:10px">`).join('')}</body>`);
    await p2.screenshot({ path: preview });
  }
  await b.close();
})();
