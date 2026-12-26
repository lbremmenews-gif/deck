// Les petites réactions des héros (20 décembre, polir : les bêta-testeurs trouvent le jeu « parfois un peu trop austère »).
// Les signes de la bande dessinée (gouttes de sueur, cri hérissé, étincelles, « Z », spirale) tracés à la même plume que les cartes.
// Le jeu les fait sauter autour des cartes : CombatScreen.Emanata.cs.
//   emo_goutte   40 x 56   goutte de sueur bleu pâle cernée d'encre
//   emo_cri      96 x 96   bulle hérissée crème, « ! » rouge
//   emo_eclat    48 x 48   étincelle à quatre branches, or
//   emo_z        48 x 48   un « Z » de dormeur à la plume
//   emo_spirale  64 x 64   spirale d'étourdi
// node emanata.js <Resources/Ui> [apercu.png]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const out = await p.evaluate(() => {
    const K = window.inkKit, INK = K.INK, S = 2;
    function canvas(w, h) { const c = document.createElement('canvas'); c.width = w * S; c.height = h * S; const x = c.getContext('2d'); x.scale(S, S); return [c, x]; }
    const res = {};
    // goutte : pointe en haut, ventre rond, reflet blanc
    {
      const [c, x] = canvas(40, 56); K.setAmp(0.9);
      const pts = [[20, 4]];
      for (let i = 0; i <= 14; i++) { const a = -0.35 + i / 14 * (Math.PI + 0.7); pts.push([20 + Math.cos(a) * 14, 36 + Math.sin(a) * 15]); }
      pts.reverse(); pts.unshift([20, 4]);
      K.shape(x, K.rnd(9601), pts.map(q => [q[0], q[1]]), '#a9cbe6', 3, true);
      K.line(x, K.rnd(9602), [[13, 34], [14, 41], [18, 45]], 2.6, 'rgba(255,255,255,0.9)', 0.4);
      res.emo_goutte = c.toDataURL('image/png');
    }
    // cri : bulle hérissée, « ! » rouge
    {
      const [c, x] = canvas(96, 96); K.setAmp(1.4);
      const pts = []; const n = 22;
      for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2 - Math.PI / 2, r = i % 2 ? 26 : 44 - (i % 4 === 0 ? 4 : 0); pts.push([48 + Math.cos(a) * r, 48 + Math.sin(a) * r]); }
      K.shape(x, K.rnd(9611), pts, '#fbf3dc', 3.2, true);
      K.shape(x, K.rnd(9612), [[42, 24], [55, 24], [51, 56], [46, 56]], K.RED, 2.4, true);
      K.blob(x, K.rnd(9613), 48.5, 66, 5.5, 5.5, K.RED, 2.4);
      res.emo_cri = c.toDataURL('image/png');
    }
    // étincelle : quatre branches effilées
    {
      const [c, x] = canvas(48, 48); K.setAmp(0.7);
      const pts = [];
      for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2 - Math.PI / 2, r = i % 2 ? 5 : 21; pts.push([24 + Math.cos(a) * r, 24 + Math.sin(a) * r]); }
      K.shape(x, K.rnd(9621), pts, K.YELLOW, 2.4, true);
      res.emo_eclat = c.toDataURL('image/png');
    }
    // Z
    {
      const [c, x] = canvas(48, 48);
      K.line(x, K.rnd(9631), [[10, 11], [37, 9], [11, 38], [39, 37]], 5, INK, 1.4);
      res.emo_z = c.toDataURL('image/png');
    }
    // spirale
    {
      const [c, x] = canvas(64, 64);
      const pts = []; for (let i = 0; i <= 60; i++) { const t = i / 60, a = t * Math.PI * 5.2, r = 3 + t * 25; pts.push([32 + Math.cos(a) * r, 32 + Math.sin(a) * r * 0.82]); }
      K.line(x, K.rnd(9641), pts, 3.4, INK, 0.8);
      res.emo_spirale = c.toDataURL('image/png');
    }
    return res;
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
    const p2 = await (await chromium.launch()).newPage({ viewport: { width: 700, height: 200 } });
    const imgs = Object.values(out).map(u => `<img src="${u}" style="height:${120}px;margin:20px">`).join('');
    await p2.setContent(`<body style="margin:0;background:#efe4cc">${imgs}</body>`);
    await p2.screenshot({ path: preview }); await p2.context().browser().close();
  }
  await b.close();
})();
