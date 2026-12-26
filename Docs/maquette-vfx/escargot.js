// L'escargot des marges (20 décembre, polir : le jeu « parfois un peu trop austère »). Clin d'œil aux escargots des manuscrits
// médiévaux : un petit escargot à la plume rampe sur la ligne d'horizon de la page de titre ; cliqué, il rentre dans sa coquille.
//   escargot_a      120 x 72 (toile x2)  corps tendu, cornes dressées
//   escargot_b      120 x 72             corps ramassé (deuxième image de la reptation)
//   escargot_cache  120 x 72             rentré dans sa coquille
// Tourné vers la droite ; le jeu le retourne (échelle x -1) quand il repart vers la gauche. Bas du dessin = le sol (y 70).
// node escargot.js <Resources/Ui> [apercu.png]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const out = await p.evaluate(() => {
    const K = window.inkKit, INK = K.INK, S = 2, W = 120, H = 72, G = 69;
    const BODY = '#d9cdb0', SHELL = '#d79a3a';
    function draw(kind) {
      const c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S);
      K.setAmp(0.8);
      const shellX = kind === 'b' ? 50 : 46, shellY = 38;
      if (kind !== 'cache') {
        // corps : une langue posée au sol, la tête relevée à droite
        const head = kind === 'b' ? 92 : 104, tail = kind === 'b' ? 22 : 12;
        const body = [[tail, G], [tail + 8, G - 6], [head - 18, G - 8], [head - 8, G - 16], [head - 2, G - 22], [head + 5, G - 19], [head + 7, G - 10], [head + 2, G - 2], [head - 6, G]];
        K.shape(x, K.rnd(9701), body, BODY, 2.6, true);
        // cornes et yeux
        const hx = head, hy = G - 20, up = kind === 'b' ? 13 : 19;
        K.line(x, K.rnd(9702), [[hx - 2, hy], [hx - 6, hy - up]], 2.2, INK, 0.5);
        K.line(x, K.rnd(9703), [[hx + 3, hy], [hx + 6, hy - up + 2]], 2.2, INK, 0.5);
        K.blob(x, K.rnd(9704), hx - 6, hy - up, 2.8, 2.8, INK, 0);
        K.blob(x, K.rnd(9705), hx + 6, hy - up + 2, 2.8, 2.8, INK, 0);
        // un petit sourire
        K.line(x, K.rnd(9706), [[hx + 1, hy + 9], [hx + 4, hy + 11], [hx + 7, hy + 9]], 1.6, INK, 0.3);
      }
      // coquille ronde et sa spirale
      const sy = kind === 'cache' ? G - 24 : shellY, sx = kind === 'cache' ? 58 : shellX;
      K.blob(x, K.rnd(9711), sx, sy, 24, 23, SHELL, 2.8);
      const sp = []; for (let i = 0; i <= 44; i++) { const t = i / 44, a = t * Math.PI * 4.2, r = 2 + t * 18; sp.push([sx + 1 + Math.cos(a) * r, sy + 1 + Math.sin(a) * r * 0.95]); }
      K.line(x, K.rnd(9712), sp, 2.2, INK, 0.4);
      // reflet
      K.line(x, K.rnd(9713), [[sx - 14, sy - 8], [sx - 9, sy - 15]], 2.2, 'rgba(255,240,200,0.85)', 0.3);
      if (kind === 'cache') K.shape(x, K.rnd(9714), [[sx - 22, G - 2], [sx + 22, G - 2], [sx + 20, G], [sx - 20, G]], BODY, 2, true);
      return c.toDataURL('image/png');
    }
    return { escargot_a: draw('a'), escargot_b: draw('b'), escargot_cache: draw('cache') };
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
    const p2 = await b.newPage({ viewport: { width: 760, height: 200 } });
    const imgs = Object.values(out).map(u => `<img src="${u}" style="width:220px;margin:12px;border-bottom:2px solid #222">`).join('');
    await p2.setContent(`<body style="margin:0;background:#efe0b8">${imgs}</body>`);
    await p2.screenshot({ path: preview });
  }
  await b.close();
})();
