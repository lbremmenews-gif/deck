// Salem en pièces détachées, pour l'animer dans la bulle d'aide (Loïc, 10 décembre, 21 h 02 : « anime le chat dans l'info bulle »).
// Même dessin que le jouet du bazar (lieux.js, salem : assis, deux yeux, une cravate, la queue qui pend), découpé en calques posés
// sur la même toile de 140 x 224 (rendue en x 2) : la queue, le corps et sa cravate, les deux oreilles, la tête, les yeux (ouverts,
// mi-clos, fermés) et la bouche ouverte. Unity les superpose et fait bouger chaque pièce autour de son point d'attache
// (SalemGuide.CatParts / AnimateCat) : la queue ondule, les yeux clignent, une oreille frémit, la tête se penche, il parle.
//   node salemkit.js <Resources/Ui> [aperçu.png]
// Écrit aussi le .meta de chaque image nouvelle, copié sur celui de jouet_salem.png.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const files = await p.evaluate((wantPreview) => {
    const K = window.inkKit, INK = K.INK, RED = K.RED, YELLOW = K.YELLOW, BLACK = '#0c0a10';
    const W = 140, H = 224, S = 2, X = 50, Y = 118, res = {};
    const mk = (name, fn) => { const c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S); fn(x); res[name] = c; };
    const P = {
      queue: c => K.line(c, K.rnd(1456), [[X + 34, Y - 6], [X + 70, Y + 10], [X + 78, Y + 60], [X + 66, Y + 96]], 9, INK, 1),
      corps: c => { const r = K.rnd(1457); K.shape(c, r, [[X - 38, Y], [X - 34, Y - 50], [X - 22, Y - 76], [X + 22, Y - 76], [X + 34, Y - 50], [X + 38, Y]], BLACK, 4);
        K.shape(c, r, [[X - 5, Y - 52], [X + 5, Y - 52], [X + 3, Y - 24], [X, Y - 16], [X - 3, Y - 24]], RED, 2); },
      oreille_g: c => K.shape(c, K.rnd(1458), [[X - 30, Y - 70], [X - 34, Y - 108], [X - 10, Y - 90]], BLACK, 3),
      oreille_d: c => K.shape(c, K.rnd(1459), [[X + 30, Y - 70], [X + 34, Y - 108], [X + 10, Y - 90]], BLACK, 3),
      tete: c => K.blob(c, K.rnd(1460), X, Y - 74, 30, 24, BLACK, 3),
      yeux_0: c => { const r = K.rnd(1461); K.almond(c, r, X - 12, Y - 78, 8, 5.5, YELLOW, 0, 1, 1); K.almond(c, r, X + 12, Y - 78, 8, 5.5, YELLOW, 0, 1, 1); },
      yeux_1: c => { const r = K.rnd(1461); K.almond(c, r, X - 12, Y - 78, 8, 5.5, YELLOW, 0, 1, 0.45); K.almond(c, r, X + 12, Y - 78, 8, 5.5, YELLOW, 0, 1, 0.45); },
      // fermés : deux traits courbes couleur d'or sombre (un trait noir ne se verrait pas sur sa tête noire)
      yeux_2: c => { const r = K.rnd(1461); [-12, 12].forEach(dx => K.line(c, r, [[X + dx - 8, Y - 79], [X + dx - 4, Y - 76], [X + dx + 4, Y - 76], [X + dx + 8, Y - 79]], 2.4, '#9c8440', 0.6)); },
      // la bouche ouverte quand il parle : petite, sombre, bordée de rouge, une langue rose et deux crocs
      bouche: c => { const r = K.rnd(1462); K.blob(c, r, X, Y - 60, 5.2, 3.8, '#3a0d10', 1.4); K.blob(c, r, X, Y - 58.2, 2.8, 1.6, '#d9706a', 0);
        c.fillStyle = '#f3ead2'; [[-3, 1], [3, -1]].forEach(([dx, s2]) => { c.beginPath(); c.moveTo(X + dx - 1.1, Y - 63.4); c.lineTo(X + dx + 1.1, Y - 63.4); c.lineTo(X + dx + 0.2 * s2, Y - 61); c.closePath(); c.fill(); }); },
    };
    for (const k in P) mk('salem_' + k, P[k]);
    const out = {};
    for (const k in res) out[k] = res[k].toDataURL('image/png');
    if (wantPreview) {
      // l'aperçu : quatre poses côte à côte (repos, queue levée et clin, oreille qui frémit et bouche ouverte, tête penchée et yeux fermés)
      const c = document.createElement('canvas'); c.width = 4 * W * S + 60; c.height = H * S + 20; const x = c.getContext('2d');
      x.fillStyle = '#efe4c8'; x.fillRect(0, 0, c.width, c.height);
      const put = (name, ox, piv, ang) => { x.save(); x.translate(ox + piv[0] * S, 10 + piv[1] * S); x.rotate(ang * Math.PI / 180); x.drawImage(res[name], -piv[0] * S, -piv[1] * S); x.restore(); };
      const poses = [[0, 0, 0, 0, 0, 0], [18, 0, 0, 1, 0, 0], [-10, 0, -20, 0, 1, 4], [6, -8, 0, 2, 0, -8]];
      poses.forEach((q, i) => {
        const ox = 10 + i * (W * S + 13);
        put('salem_queue', ox, [84, 112], q[0]);
        put('salem_corps', ox, [50, 64], 0);
        x.save(); x.translate(ox + 50 * S, 10 + 64 * S); x.rotate(q[5] * Math.PI / 180); x.translate(-(ox + 50 * S), -(10 + 64 * S));
        put('salem_oreille_g', ox, [30, 38], q[1]); put('salem_oreille_d', ox, [70, 38], q[2]);
        put('salem_tete', ox, [50, 64], 0); put('salem_yeux_' + q[3], ox, [50, 64], 0);
        if (q[4]) put('salem_bouche', ox, [50, 64], 0);
        x.restore();
      });
      out['apercu'] = c.toDataURL('image/png');
    }
    return out;
  }, !!preview);
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
    console.log(k, buf.length);
  }
})();
