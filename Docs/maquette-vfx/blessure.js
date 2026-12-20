// « L'encre de la blessure » (Loïc, 20 décembre : « étonne-moi, fais des choses originales… que le jeu sorte de son aspect bêta »).
// Quand mon héros perd sa vie en combat, la page du Livre boit de l'encre par ses bords : d'abord une ombre dans les coins, puis des
// coulures du haut et des taches, enfin presque tout le tour de la page. Rien ne passe sur les cartes ni sur l'interface : la couche
// est posée sous les héros et les anges (CombatScreen.Wound.cs), elle ne tache que le papier.
//   encre_blessure_1, _2, _3   960 x 540 (étirées à 1920 x 1080), encre #15131a sur fond transparent, de plus en plus envahissantes.
//   node blessure.js <Resources/Ui> [aperçu.png [fond.jpg]]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const outU = process.argv[2], preview = process.argv[3], back = process.argv[4];
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const bg = back && fs.existsSync(back) ? 'data:image/jpeg;base64,' + fs.readFileSync(back).toString('base64') : null;
  const files = await p.evaluate(async ({ bg, wantPreview }) => {
    const K = window.inkKit, W = 960, H = 540;
    const res = {};
    // une tache : un contour tremblé et franc (l'encre a un bord), plus un halo clair autour (le papier qui boit)
    const blot = (c, r, cx, cy, rad, spikes, alpha) => {
      const pts = [];
      const n = 40;
      for (let i = 0; i < n; i++) {
        const a = i / n * Math.PI * 2;
        let k = 1 + (r() - 0.5) * 0.35 + Math.sin(a * spikes + r() * 6) * 0.12;
        if (r() < 0.08) k += 0.35 * r();   // une petite langue d'encre
        pts.push([cx + Math.cos(a) * rad * k, cy + Math.sin(a) * rad * k]);
      }
      c.save(); c.globalAlpha = alpha * 0.25; c.filter = 'blur(10px)'; K.wobblyPath(c, pts, r, 3, true); c.fillStyle = '#15131a'; c.fill(); c.restore();
      c.save(); c.globalAlpha = alpha; K.wobblyPath(c, pts, r, 2.5, true); c.fillStyle = '#15131a'; c.fill(); c.restore();
    };
    const drip = (c, r, x, len, w, alpha) => {
      c.save(); c.globalAlpha = alpha; c.fillStyle = '#15131a';
      c.beginPath(); c.moveTo(x - w, -4);
      for (let y = 0; y < len; y += 6) c.lineTo(x - w * (1 - y / len * 0.5) + (r() - 0.5) * 1.5, y);
      c.arc(x, len, w * 0.75, Math.PI, 0, true);
      for (let y = len; y > 0; y -= 6) c.lineTo(x + w * (1 - y / len * 0.5) + (r() - 0.5) * 1.5, y);
      c.lineTo(x + w, -4); c.closePath(); c.fill(); c.restore();
    };
    const splat = (c, r, x0, y0, x1, y1, n, maxR, alpha) => { for (let i = 0; i < n; i++) { const x = x0 + r() * (x1 - x0), y = y0 + r() * (y1 - y0), rr = 1 + r() * maxR; c.globalAlpha = alpha; c.fillStyle = '#15131a'; c.beginPath(); c.arc(x, y, rr, 0, 7); c.fill(); } c.globalAlpha = 1; };
    const stage = (name, s, seed) => {
      const cv = document.createElement('canvas'); cv.width = W; cv.height = H; const c = cv.getContext('2d'); const r = K.rnd(seed);
      // l'ombre douce des bords (le papier humide), plus forte à chaque palier
      const g = c.createRadialGradient(W / 2, H / 2, H * (0.62 - s * 0.08), W / 2, H / 2, H * 1.02);
      g.addColorStop(0, 'rgba(21,19,26,0)'); g.addColorStop(1, 'rgba(21,19,26,' + (0.18 + s * 0.1) + ')');
      c.fillStyle = g; c.fillRect(0, 0, W, H);
      // les coins : de grosses taches qui débordent de l'écran
      const corners = [[0, 0], [W, 0], [W, H], [0, H]];
      corners.forEach(([x, y], i) => { const rad = 60 + s * 38 + r() * 20; blot(c, r, x, y, rad, 5 + i, 0.92); if (s >= 2) blot(c, r, x + (x ? -1 : 1) * rad * 0.9, y + (y ? -1 : 1) * rad * 0.3, rad * 0.45, 4, 0.9); });
      // les bords : des taches plus petites, plus nombreuses à chaque palier
      const along = 3 + s * 4;
      for (let i = 0; i < along; i++) {
        const side = i % 4, t = 0.12 + r() * 0.76, rad = 14 + r() * (12 + s * 10);
        const x = side === 0 ? t * W : side === 1 ? W : side === 2 ? t * W : 0, y = side === 0 ? 0 : side === 1 ? t * H : side === 2 ? H : t * H;
        if (s >= 1 || side === 1 || side === 3) blot(c, r, x, y, rad, 3 + (i % 4), 0.88);
      }
      // les coulures du haut (la page penche) et les éclaboussures
      if (s >= 1) for (let i = 0; i < 3 + s * 3; i++) { const x = 40 + r() * (W - 80); drip(c, r, x, 12 + r() * (18 + s * 16), 2 + r() * 2.2, 0.9); }
      splat(c, r, 0, 0, W, 50 + s * 20, 8 + s * 14, 2.4, 0.85);
      splat(c, r, 0, H - 40 - s * 16, W, H, 6 + s * 10, 2.2, 0.85);
      splat(c, r, 0, 0, 50 + s * 16, H, 4 + s * 8, 2, 0.85); splat(c, r, W - 50 - s * 16, 0, W, H, 4 + s * 8, 2, 0.85);
      res[name] = cv;
    };
    stage('encre_blessure_1', 0, 7301); stage('encre_blessure_2', 1, 7302); stage('encre_blessure_3', 2, 7303);
    const out = {}; for (const k in res) out[k] = res[k].toDataURL('image/png');
    if (wantPreview) {
      const c = document.createElement('canvas'); c.width = 1920; c.height = 1080 * 3 / 2; const x = c.getContext('2d');
      let im = null; if (bg) { im = new Image(); im.src = bg; await im.decode(); }
      ['encre_blessure_1', 'encre_blessure_2', 'encre_blessure_3'].forEach((n, i) => {
        const ox = (i % 2) * 960, oy = Math.floor(i / 2) * 540;
        if (im) x.drawImage(im, ox, oy, 960, 540); else { x.fillStyle = '#e9dfc6'; x.fillRect(ox, oy, 960, 540); }
        x.drawImage(res[n], ox, oy, 960, 540);
      });
      out.apercu = c.toDataURL('image/jpeg', 0.9);
    }
    return out;
  }, { bg, wantPreview: !!preview });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'images');
})();
