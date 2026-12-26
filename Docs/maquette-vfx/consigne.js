// La consigne des mini-jeux : le but en une phrase, et une souris par geste, deux au plus (26 décembre ; avant, trois étapes numérotées).
//   consigne_rond (64, à teinter) : la pastille des étapes ; souris_g, _t, _m, _d, _n, _x (68 x 72) : cliquer, garder enfoncé, bouger, clic droit, lâcher, ne pas toucher ; consigne_clic (80) : le clic d'une patte.
//   node consigne.js <Resources/Ui | ->
// La feuille : UI/CombatScreen.LiveBrief.cs ; ses phrases : ArcanaGame.Live.cs. Pour la voir : Docs/outils/clic-du-nuage (clic.sh, lot MJ).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const [outU] = process.argv.slice(2);
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, { INK, RED } = K, BLUE = '#2b4f8f', res = {};
    const mk = (name, w, h, fn) => { const s = 3, c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); x.lineJoin = x.lineCap = 'round'; K.setAmp(0.7); fn(x); K.setAmp(2.2); res[name] = c.toDataURL('image/png'); };
    mk('consigne_rond', 64, 64, c => K.blob(c, K.rnd(9601), 32, 32, 27, 27, '#ffffff', 4));
    const souris = (code, gauche, droite, autour) => mk('souris_' + code, 68, 72, c => {
      const r = K.rnd(9610), corps = new Path2D('M34 14 C50 14 54 25 54 38 C54 56 47 66 34 66 C21 66 14 56 14 38 C14 25 18 14 34 14 Z');
      c.fillStyle = '#fbf5e4'; c.fill(corps); c.save(); c.clip(corps);
      if (gauche) { c.fillStyle = gauche; c.fillRect(10, 10, 24, 26); } if (droite) { c.fillStyle = droite; c.fillRect(34, 10, 24, 26); }
      c.restore(); c.strokeStyle = INK; c.lineWidth = 4; c.stroke(corps);
      K.line(c, r, [[15, 36], [53, 36]], 3, INK, 1); K.line(c, r, [[34, 15], [34, 35]], 3, INK, 1); K.blob(c, r, 34, 26, 3.6, 6, INK, 0);
      autour(c, r);
    });
    const traits = (c, r, L) => L.forEach(l => K.line(c, r, l, 3.4, INK, 1));
    souris('g', RED, null, (c, r) => traits(c, r, [[[13, 16], [6, 9]], [[21, 10], [18, 2]], [[8, 25], [1, 22]]]));
    souris('d', null, BLUE, (c, r) => traits(c, r, [[[55, 16], [62, 9]], [[47, 10], [50, 2]], [[60, 25], [67, 22]]]));
    souris('t', RED, null, (c, r) => { K.line(c, r, [[24, 0], [24, 8]], 4, RED, 1); K.shape(c, r, [[17, 5], [31, 5], [24, 13]], RED, 0); traits(c, r, [[[4, 44], [4, 60]], [[4, 60], [10, 66]]]); });
    souris('m', null, null, (c, r) => { [[7, -1], [61, 1]].forEach(q => K.shape(c, r, [[q[0], 32], [q[0] + q[1] * 6, 40], [q[0], 48]], INK, 0)); K.shape(c, r, [[27, 9], [34, 2], [41, 9]], INK, 0); });
    souris('n', null, null, (c, r) => { K.line(c, r, [[24, 6], [24, 11]], 4, BLUE, 1); K.shape(c, r, [[17, 8], [31, 8], [24, 0]], BLUE, 0); });
    souris('x', '#d9d2bf', '#d9d2bf', (c, r) => { K.line(c, r, [[10, 60], [58, 12]], 10, INK, 0.6); K.line(c, r, [[10, 60], [58, 12]], 5, RED, 0.6); });
    // le clic d'une patte, dans la scène derrière la feuille : huit traits qui jaillissent
    mk('consigne_clic', 80, 80, c => { const r = K.rnd(9620); for (let i = 0; i < 8; i++) { const a = Math.PI * (i / 4 + 0.125), p = q => [40 + Math.cos(a) * q, 40 + Math.sin(a) * q], l = i % 2 ? 33 : 37; K.line(c, r, [p(21), p(l)], 8, INK, 0.5); K.line(c, r, [p(22), p(l - 1)], 3.6, '#fff3c4', 0.5); } });
    return res;
  });
  await b.close();
  const dir = outU === '-' ? fs.mkdtempSync(path.join(require('os').tmpdir(), 'consigne-')) : outU;
  for (const k in files) {
    const f = path.join(dir, k + '.png'); fs.writeFileSync(f, Buffer.from(files[k].split(',')[1], 'base64'));
    if (outU !== '-' && !fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
