// La colonne des autres joueurs, en haut à gauche (24 décembre) : une étiquette par joueur. Mesures Ot… lues dans UI/CombatScreen.Others.cs.
//   joueur_ligne : l'étiquette crème, étirée en neuf tranches (bords de 24, dessinée au double) ; joueur_onglet : l'onglet blanc que le jeu teinte.
//   node joueurs.js <Resources/Ui | -> [maquette.png <capture d'un combat, 1920x1080 ou 1600x900>]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64'), ui = n => b64(['Resources/Ui', 'Art/UI'].map(d => path.join(UNITY, d, n + '.png')).find(f => fs.existsSync(f)));
(async () => {
  const [out, preview, shot] = process.argv.slice(2), C = {};
  for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Others.cs'), 'utf8').matchAll(/\b(Ot[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const ext = {}; if (shot) { ext.shot = b64(shot); for (const n of ['signe_rat', 'signe_crapaud', 'signe_serpent', 'barre_fine_fond', 'barre_fine_plein', 'barre_fine_contour', 'carte_dos', 'orbe_energie', 'pastille_pret', 'poche_petite']) try { ext[n] = ui(n); } catch (e) { console.log('sans', n); } }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent(`<style>@font-face{font-family:"SerifB";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts/DejaVuSerif-Bold.ttf')).toString('base64')})}</style>`); await p.evaluate(() => document.fonts.load('30px "SerifB"'));
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const r = await p.evaluate(async ({ C, ext }) => {
    const K = window.inkKit, INK = '#15131a', im = {}, res = {}, H = C.OtH * 2; for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); im[n] = c; res[n] = c.toDataURL(); };
    // l'ombre portée est dans l'image : l'étiquette se détache du ciel comme du papier
    mk('joueur_ligne', 480, H, x => { x.fillStyle = 'rgba(21,19,26,.3)'; x.fillRect(9, 10, 468, H - 12); K.setAmp(1.5); K.shape(x, K.rnd(6701), [[5, 5], [471, 5], [471, H - 9], [5, H - 9]], '#f1e7cd', 6); });
    mk('joueur_onglet', C.OtTab * 2, H, x => { K.setAmp(1.5); const w = C.OtTab * 2; K.shape(x, K.rnd(6702), [[5, 5], [w - 4, 5], [w - 4, H - 9], [5, H - 9]], '#ffffff', 6); });
    if (!im.shot) return res;
    const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.drawImage(im.shot, 0, 0, 1920, 1080); x.textBaseline = 'middle';
    x.drawImage(im.shot, 60 * im.shot.width / 1920, 760 * im.shot.width / 1920, 480 * im.shot.width / 1920, 120 * im.shot.width / 1920, 0, 72, 560, 222);
    const t = (s, a, b, z, c, al) => { x.font = z + 'px SerifB'; x.textAlign = al || 'center'; x.fillStyle = c; x.fillText(s, a, b); }, P = (n, a, b, w, h) => im[n] && x.drawImage(im[n], a - w / 2, b - h / 2, w, h);
    const tint = (i, col) => { const c = document.createElement('canvas'); c.width = i.width; c.height = i.height; const y = c.getContext('2d'); y.drawImage(i, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, 999, 999); y.globalCompositeOperation = 'destination-in'; y.drawImage(i, 0, 0); return c; };
    const nine = (i, a, b, w, h) => { const e = 24, s = 12; x.drawImage(i, 0, 0, e, i.height, a, b, s, h); x.drawImage(i, e, 0, i.width - 2 * e, i.height, a + s, b, w - 2 * s, h); x.drawImage(i, i.width - e, 0, e, i.height, a + w - s, b, s, h); };
    [['rat', '#b33d2b', 51, 70, 4, 2, 1], ['crapaud', '#47704d', 80, 80, 6, 3, 0], ['serpent', '#294a83', 23, 66, 10, 0, 1]].forEach(([h, col, hp, mx, hand, en, ok], i) => {
      const y = C.OtY + i * C.OtStep, up = y + C.OtUp, dn = y + C.OtDown; nine(im.joueur_ligne, C.OtX, y - C.OtH / 2, C.OtFight, C.OtH); x.drawImage(tint(im.joueur_onglet, col), C.OtX, y - C.OtH / 2, C.OtTab, C.OtH); P('signe_' + h, C.OtX + C.OtTab / 2, y, C.OtSign, C.OtSign);
      const bx = C.OtBarX, by = up - C.OtBarH / 2; x.drawImage(tint(im.barre_fine_fond, '#45404d'), bx, by, C.OtBarW, C.OtBarH); x.drawImage(im.barre_fine_plein, bx, by, C.OtBarW * hp / mx, C.OtBarH); x.drawImage(im.barre_fine_contour, bx, by, C.OtBarW, C.OtBarH); x.lineWidth = 4; x.strokeStyle = INK; x.font = '18px SerifB'; x.textAlign = 'center'; x.strokeText(hp + '/' + mx, bx + C.OtBarW / 2, up + 1); t(hp + '/' + mx, bx + C.OtBarW / 2, up + 1, 18, '#efe4c8');
      P('carte_dos', C.OtHandX, up, 17, 24); t(hand, C.OtHandX + 17, up, 21, INK, 'left'); P('orbe_energie', C.OtOrbX, up, 26, 26); t(en, C.OtOrbX + 17, up, 21, INK, 'left'); if (ok) P('pastille_pret', C.OtDoneX, up, 26, 26);
      for (let k = 0; k < 3; k++) P('poche_petite', C.OtFioleX + k * C.OtFioleStep, dn, 17, 21); for (let k = 0; k < 3; k++) { x.fillStyle = ['#e0ac35', '#c2412b', '#2b4f8f'][k]; x.beginPath(); x.arc(C.OtFioleX + 3 * C.OtFioleStep + 6 + k * C.OtRelicStep, dn, 11, 0, 7); x.fill(); x.lineWidth = 2.5; x.stroke(); } });
    res.vue = m.toDataURL(); return res;
  }, { C, ext });
  await b.close(); const buf = s => Buffer.from(s.split(',')[1], 'base64');
  if (out !== '-') for (const n of ['joueur_ligne', 'joueur_onglet']) { const f = path.join(out, n + '.png'); fs.writeFileSync(f, buf(r[n]));
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/page_enluminure.png.meta'), 'utf8').replace(/guid: \w+/, 'guid: ' + crypto.createHash('md5').update(n).digest('hex')).replace(/jouet_salem_0/g, n + '_0').replace('spriteBorder: {x: 0, y: 0, z: 0, w: 0}', n === 'joueur_ligne' ? 'spriteBorder: {x: 24, y: 24, z: 24, w: 24}' : 'spriteBorder: {x: 0, y: 0, z: 0, w: 0}')); }
  if (preview) fs.writeFileSync(preview, buf(r.vue));
})();
