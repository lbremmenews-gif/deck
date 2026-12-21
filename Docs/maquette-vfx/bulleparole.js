// La bulle de parole des héros (20 décembre, polir : « trop austère ») : au choix du héros, la grande carte lance une petite phrase.
//   bulle_parole        160 x 100 (toile x2), crème, bord d'encre tremblé ; neuf tranches spriteBorder 44 partout (pixelsPerUnitMultiplier 2)
//   bulle_parole_queue   48 x 44, la pointe : son haut crème (8 px) recouvre le bord bas de la bulle, ses deux côtés sont encrés
//   bulle_parole_queue_droite 48 x 44, la pointe qui sort du bord droit vers la droite (sa gauche crème recouvre le bord)
// node bulleparole.js <Resources/Ui> [apercu.png]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const out = await p.evaluate(() => {
    const K = window.inkKit, INK = K.INK, S = 2, FILL = '#fbf5e4';
    const res = {};
    {
      const W = 160, H = 100, c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S);
      const r = 16, m = 4, pts = [];
      const corner = (cx, cy, a0) => { for (let i = 0; i <= 5; i++) { const a = a0 + i / 5 * Math.PI / 2; pts.push([cx + Math.cos(a) * r, cy + Math.sin(a) * r]); } };
      corner(W - m - r, H - m - r, 0); corner(m + r, H - m - r, Math.PI / 2); corner(m + r, m + r, Math.PI); corner(W - m - r, m + r, -Math.PI / 2);
      K.setAmp(1.0); K.shape(x, K.rnd(9801), pts, FILL, 3, true);
      res.bulle_parole = c.toDataURL('image/png');
    }
    {
      const W = 48, H = 44, c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S);
      const tri = [[6, 0], [30, 0], [40, 40]];
      K.setAmp(0.6); K.shape(x, K.rnd(9811), [[4, 0], [32, 0], [40, 40]], FILL, 0, true);
      x.fillStyle = FILL; x.fillRect(2, 0, 34, 9);
      K.line(x, K.rnd(9812), [[6, 7], [40, 40]], 3, INK, 0.6);
      K.line(x, K.rnd(9813), [[30, 7], [40, 40]], 3, INK, 0.6);
      res.bulle_parole_queue = c.toDataURL('image/png');
    }
    {
      // la pointe qui sort du bord droit et file vers la droite (vers la carte) : sa gauche crème (9 px) recouvre le bord droit de la bulle
      const W = 48, H = 44, c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S);
      K.setAmp(0.6); K.shape(x, K.rnd(9821), [[0, 4], [0, 30], [44, 38]], FILL, 0, true);
      x.fillStyle = FILL; x.fillRect(0, 2, 9, 30);
      K.line(x, K.rnd(9822), [[7, 6], [44, 38]], 3, INK, 0.6);
      K.line(x, K.rnd(9823), [[7, 28], [44, 38]], 3, INK, 0.6);
      res.bulle_parole_queue_droite = c.toDataURL('image/png');
    }
    return res;
  });
  for (const [name, url] of Object.entries(out)) {
    const f = path.join(outU, name + '.png'); fs.writeFileSync(f, Buffer.from(url.split(',')[1], 'base64'));
    if (!fs.existsSync(f + '.meta')) {
      let meta = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex'));
      if (name === 'bulle_parole') meta = meta.replace(/spriteBorder: \{[^}]*\}/, 'spriteBorder: {x: 44, y: 44, z: 44, w: 44}');
      fs.writeFileSync(f + '.meta', meta);
    }
    console.log(name);
  }
  if (preview) {
    const p2 = await b.newPage({ viewport: { width: 420, height: 200 } });
    await p2.setContent(`<body style="margin:0;background:#e8dcc0;position:relative"><img src="${out.bulle_parole}" style="position:absolute;left:40px;top:20px;width:320px;height:110px"><img src="${out.bulle_parole_queue}" style="position:absolute;left:250px;top:${20 + 110 - 9}px;width:48px;height:44px"></body>`);
    await p2.screenshot({ path: preview });
  }
  await b.close();
})();
