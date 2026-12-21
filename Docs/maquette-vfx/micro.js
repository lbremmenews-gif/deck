// Le micro des consignes de vocal (Loïc, 22 décembre, devant « COUPEZ VOS MICROS » des Backrooms : « ça devrait être en rouge bien voyant »,
// « ou même un popup qui dit au début de couper les micros »).
//   micro_coupe    le micro barré d'un gros trait rouge (Resources/Ui, 320 x 320) : le message du début, le rappel dans la règle, la Veillée
//   micro_ouvert   le même, avec ses ondes : « rallumez vos micros », à la fin
//   node micro.js <Resources/Ui>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
(async () => {
  const outU = process.argv[2];
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, INK = K.INK, CREAM = '#f0e5c9', RED = '#c2412b', YELLOW = '#e0ac35', GREY = '#8d8998';
    const res = {};
    const mk = (name, fn) => { const c = document.createElement('canvas'); c.width = c.height = 320; fn(c.getContext('2d')); res[name] = c.toDataURL('image/png'); };
    const oval = (cx, cy, rx, ry, n) => Array.from({ length: n }, (_, i) => [cx + rx * Math.cos(i / n * 2 * Math.PI), cy + ry * Math.sin(i / n * 2 * Math.PI)]);
    const mic = c => {
      c.save(); c.translate(160, 160); c.rotate(0.42); K.setAmp(2.4);
      K.shape(c, K.rnd(7301), [[-31, 0], [31, 0], [20, 122], [-20, 122]], '#3b3743', 9);          // le manche
      K.shape(c, K.rnd(7302), [[-11, 30], [11, 30], [11, 54], [-11, 54]], YELLOW, 5);             // l'interrupteur
      K.shape(c, K.rnd(7303), oval(0, -58, 56, 60, 26), CREAM, 9);                                // la boule
      c.save(); K.wobblyPath(c, oval(0, -58, 50, 54, 26), K.rnd(7303), 1, true); c.clip();
      for (let i = -3; i <= 3; i++) { K.line(c, K.rnd(7310 + i), [[-70, -58 + i * 19], [70, -58 + i * 19]], 4, GREY, 1.2); K.line(c, K.rnd(7320 + i), [[i * 19, -130], [i * 19, 10]], 4, GREY, 1.2); }
      c.restore();
      K.shape(c, K.rnd(7304), [[-50, -10], [50, -10], [40, 14], [-40, 14]], YELLOW, 8);           // la bague
      c.restore();
    };
    mk('micro_coupe', c => {
      mic(c);
      K.line(c, K.rnd(7331), [[42, 48], [278, 272]], 46, INK, 2); K.line(c, K.rnd(7331), [[42, 48], [278, 272]], 28, RED, 2);
    });
    mk('micro_ouvert', c => {
      c.save(); c.translate(-26, 22); mic(c); c.restore();
      [[58, 7], [88, 8]].forEach(([r, w], i) => { const pts = []; for (let a = -1.15; a <= 0.35; a += 0.15) pts.push([190 + (r + 22) * Math.cos(a), 122 + (r + 22) * Math.sin(a)]); K.line(c, K.rnd(7340 + i), pts, w + 9, INK, 1.5); K.line(c, K.rnd(7340 + i), pts, w, CREAM, 1.5); });
    });
    return res;
  });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  for (const k in files) {
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, Buffer.from(files[k].split(',')[1], 'base64'));
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'images');
})();
