// Petites pièces communes aux feuilles posées devant le Livre (Loïc, 19 décembre). L'écran des notes lui-même, refait en affiche le
// 24 décembre, se dessine avec affichenotes.js (sa feuille, son affiche, ses vignettes et la maquette).
//   feuille_avis      la feuille des messages et des réglages (900 x 600 de papier, 40 px de marge pour l'ombre) ;
//   notes_soleil      le soleil de la couverture, l'œil ouvert sans iris (180 x 180) ; notes_pupille : l'iris rouge fendu (56 x 56) ;
//   notes_filet       le filet à l'encre avec son losange (1240 x 20) ; notes_trait : un trait fin tremblé (600 x 8) ;
//   notes_puce        la puce des lignes (24 x 24).
//   node notes.js <Resources/Ui>   (écrit aussi les .meta, copiés sur celui de jouet_salem.png)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = (f, mime) => 'data:' + mime + ';base64,' + fs.readFileSync(f).toString('base64');

(async () => {
  const outU = process.argv[2];
  if (!outU) { console.log('usage : node notes.js <Resources/Ui>'); process.exit(1); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Lettrine: 'UnifrakturCook-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(' + b64(path.join(UNITY, 'Art/Fonts', F[k]), 'font/ttf') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const ext = { paper: b64(path.join(HERE, 'outils/papier.png'), 'image/png') };
  const files = await p.evaluate(async ({ ext }) => {
    const K = window.inkKit, INK = K.INK, RED = K.RED, CREAM = K.CREAM, YELLOW = K.YELLOW, BLUE = K.BLUE;
    const im = {}; for (const k in ext) { if (!ext[k]) continue; const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const res = {};
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };

    // ---------- une feuille : papier du Livre, bords à peine tremblés, cadre double, quatre coins dorés à clou rouge, une pliure douce
    const M = 40;
    const sheet = (name, W, H, seed) => mk(name, W + 2 * M, H + 2 * M, 1, c => {
      const r = K.rnd(seed);
      const edge = [[M, M], [M + W, M], [M + W, M + H], [M, M + H]];
      K.setAmp(1.6);
      // l'ombre portée sur la table
      c.save(); c.shadowColor = 'rgba(8,5,3,0.55)'; c.shadowBlur = 30; c.shadowOffsetY = 12; K.shape(c, K.rnd(seed), edge, '#e9dfc6', 0); c.restore();
      // le papier, découpé au bord
      c.save(); K.wobblyPath(c, edge, K.rnd(seed), 1.6, true); c.clip();
      c.drawImage(im.paper, 200, 60, 1500, 1500 * (H + 2 * M) / (W + 2 * M), 0, 0, W + 2 * M, H + 2 * M);
      c.fillStyle = 'rgba(244,234,208,0.34)'; c.fillRect(0, 0, W + 2 * M, H + 2 * M);              // un rien plus clair : c'est une feuille à lire
      const g = c.createRadialGradient(M + W / 2, M + H / 2, Math.min(W, H) * 0.35, M + W / 2, M + H / 2, Math.hypot(W, H) * 0.56);
      g.addColorStop(0, 'rgba(120,84,40,0)'); g.addColorStop(1, 'rgba(120,84,40,0.2)'); c.fillStyle = g; c.fillRect(0, 0, W + 2 * M, H + 2 * M);
      // la pliure : la feuille a voyagé pliée en deux dans le Livre
      const fy = M + H * 0.5, f = c.createLinearGradient(0, fy - 16, 0, fy + 16);
      f.addColorStop(0, 'rgba(60,40,20,0)'); f.addColorStop(0.47, 'rgba(60,40,20,0.07)'); f.addColorStop(0.5, 'rgba(255,250,235,0.2)'); f.addColorStop(0.53, 'rgba(60,40,20,0.05)'); f.addColorStop(1, 'rgba(60,40,20,0)');
      c.fillStyle = f; c.fillRect(M, fy - 16, W, 32);
      // quelques rousseurs
      for (let i = 0; i < 9; i++) { const px = M + 30 + r() * (W - 60), py = M + 30 + r() * (H - 60), rad = 6 + r() * 16; const q = c.createRadialGradient(px, py, 0, px, py, rad); q.addColorStop(0, 'rgba(150,104,52,0.10)'); q.addColorStop(1, 'rgba(150,104,52,0)'); c.fillStyle = q; c.fillRect(px - rad, py - rad, 2 * rad, 2 * rad); }
      c.restore();
      // le bord à l'encre, le filet du dedans
      K.shape(c, K.rnd(seed), edge, null, 4.5);
      const a = 16; K.line(c, r, [[M + a, M + a], [M + W - a, M + a], [M + W - a, M + H - a], [M + a, M + H - a], [M + a, M + a]], 1.5, INK, 1);
      // les coins de la couverture, en petit
      const co = 58;
      [[M + a, M + a, 1, 1], [M + W - a, M + a, -1, 1], [M + W - a, M + H - a, -1, -1], [M + a, M + H - a, 1, -1]].forEach(q => {
        K.shape(c, r, [[q[0], q[1]], [q[0] + q[2] * co, q[1]], [q[0], q[1] + q[3] * co]], YELLOW, 2.4);
        K.blob(c, r, q[0] + q[2] * co * 0.27, q[1] + q[3] * co * 0.27, 5, 5, RED, 1.8);
      });
      K.setAmp(2.2);
    });
    sheet('feuille_avis', 900, 600, 9102);

    // ---------- le soleil à l'œil de la couverture (l'iris est une pièce à part : il suit la souris)
    mk('notes_soleil', 180, 180, 2, c => {
      const r = K.rnd(9110), C = 90;
      K.rays(c, r, C, C, 50, 86, 70, 20, YELLOW, RED, 2.2);
      K.blob(c, r, C, C, 58, 58, YELLOW, 3);
      K.blob(c, r, C, C, 47, 47, '#22407a', 2.4);
      K.almond(c, r, C, C, 40, 21, CREAM, 0, false, 1);            // l'iris de l'amande est recouvert juste après
      K.blob(c, K.rnd(9111), C, C, 17.5, 17.5, CREAM, 0);
    });
    mk('notes_pupille', 56, 56, 2, c => {
      const r = K.rnd(9112);
      K.blob(c, r, 28, 28, 16.5, 16.5, RED, 2.4);
      K.blob(c, r, 28, 28, 3.6, 12.5, INK, 0);
      c.globalAlpha = 0.85; K.blob(c, r, 22, 21, 3, 3, '#f6d9cf', 0); c.globalAlpha = 1;
    });

    // ---------- le filet (un trait, un losange rouge au milieu, deux points) et le trait fin des rubriques
    mk('notes_filet', 1240, 20, 2, c => {
      const r = K.rnd(9130);
      K.line(c, r, [[4, 10], [592, 10]], 2.4, INK, 1.2); K.line(c, r, [[648, 10], [1236, 10]], 2.4, INK, 1.2);
      K.shape(c, r, [[620, 2], [630, 10], [620, 18], [610, 10]], RED, 2);
      K.blob(c, r, 600, 10, 2.4, 2.4, INK, 0); K.blob(c, r, 640, 10, 2.4, 2.4, INK, 0);
    });
    mk('notes_trait', 600, 8, 2, c => { K.line(c, K.rnd(9131), [[2, 4], [598, 4]], 1.5, INK, 1.1); });
    mk('notes_puce', 24, 24, 3, c => { K.setAmp(0.8); K.shape(c, K.rnd(9132), [[12, 4], [20, 12], [12, 20], [4, 12]], RED, 1.8); K.setAmp(2.2); });

    const out = {};
    for (const k in res) out[k] = res[k].toDataURL('image/png');

    return out;
  }, { ext });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'images');
})();
