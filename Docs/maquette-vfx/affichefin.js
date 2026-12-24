// L'affiche de la feuille de fin (24 décembre) : qui l'emporte, sur sa couleur, avec des rayons.
//   fin_affiche : le cadre d'encre (transparent), aux mesures de UI/CombatScreen.EndPoster.cs (Ep…, lues dans ce fichier).
//   node affichefin.js <Resources/Ui | -> [maquette.png <capture unity_fin_apres_page> <restes | melchisedech> <titre> <phrase>]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, shot, who = 'restes', title = '', line = ''] = process.argv.slice(2), C = {}, ext = {}, hues = {};
  const cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.EndPoster.cs'), 'utf8');
  for (const m of cs.matchAll(/\b(Ep\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2]; for (const m of cs.matchAll(/\b(Ep\w+) = UiKit\.Hex\(0x(\w+)\)/g)) hues[m[1]] = '#' + m[2];
  if (preview) { ext.shot = b64(shot); ext.rays = b64(path.join(UNITY, 'Resources/Ui/notes_rayons.png')); ext.paper = b64(path.join(HERE, 'outils/papier.png')); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, C, hues, who, title, line }) => {
    const K = window.inkKit, im = {}, res = {}, W = C.EpW, H = C.EpH;
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d'), box = d => [[d, d], [W - d, d], [W - d, H - d], [d, H - d]];
    K.setAmp(1.7); K.shape(x, K.rnd(9701), box(5), null, 6); x.globalAlpha = 0.6; K.setAmp(1.2); K.wobblyPath(x, box(16), K.rnd(9702), 1.2, true); x.lineWidth = 2; x.strokeStyle = '#f3e8cd'; x.stroke();
    res.fin_affiche = c.toDataURL();
    if (im.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const y = m.getContext('2d'), X = C.EpX, Y = C.EpY, win = who === 'restes'; y.textBaseline = 'middle'; y.textAlign = 'center';
      y.drawImage(im.shot, 0, 0); y.drawImage(im.shot, 470, 840, 1200, 40, 440, 84, 1440, 196);
      y.save(); y.beginPath(); y.rect(X + 5, Y + 5, W - 10, H - 10); y.clip(); y.fillStyle = win ? hues.EpWin : hues.EpLoss; y.fillRect(X, Y, W, H); y.globalAlpha = C.EpRays; y.drawImage(im.rays, X + W / 2 - 1500, Y + H * 1.1 - 1500, 3000, 3000); y.restore();
      y.drawImage(c, X, Y); const t = (s, py, sz, col, f, sp) => { y.font = sz + 'px "' + f + '"'; y.letterSpacing = (sp || 0) + 'px'; y.fillStyle = col; y.fillText(s, X + W / 2, Y + py); };
      t(win ? "LES RESTES L'EMPORTENT" : "MELCHISÉDECH L'EMPORTE", C.EpHeadY, 24, '#f0cf7a', 'SerifB', 3); t(title, C.EpTitleY, 62, '#f3e8cd', 'Titre'); t(line, C.EpTextY, 23, '#f3e8cd', 'Serif');
      res.__vue = m.toDataURL();
    }
    return res;
  }, { ext, C, hues, who, title, line });
  await b.close();
  for (const [n, u] of Object.entries(files)) {
    const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; }
    if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
