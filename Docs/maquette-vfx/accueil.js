// Le menu d'accueil (24 décembre) : deux grandes plaques peintes pour jouer, quatre petites fiches pour le reste. Mesures Ho… lues dans UI/TitleMenu.Home.cs.
//   accueil_seul, accueil_table : les plaques (bord cousu, rayons) ; accueil_fiche, accueil_fiche_on : la fiche crème et la fiche choisie ;
//   accueil_collection, accueil_triche, accueil_reglages, accueil_quitter : leurs dessins ; accueil_notes : l'étiquette des notes de mise à jour.
//   node accueil.js <Resources/Ui | -> [maquette.png <capture de l'accueil, 1600x900>]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [out, preview, shot] = process.argv.slice(2), C = {};
  for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/TitleMenu.Home.cs'), 'utf8').matchAll(/\b(Ho[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const ext = {}; if (shot) { ext.shot = b64(shot); for (const n of ['logo_titre', 'notes_trait', 'picto_oeil']) ext[n] = b64(['Resources/Ui', 'Art/UI'].map(d => path.join(UNITY, d, n + '.png')).find(f => fs.existsSync(f))); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent(`<style>${[['Serif', 'DejaVuSerif'], ['SerifB', 'DejaVuSerif-Bold']].map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f + '.ttf')).toString('base64')})}`).join('')}</style>`);
  await p.evaluate(() => Promise.all([document.fonts.load('30px Serif'), document.fonts.load('30px SerifB')]));
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const r = await p.evaluate(async ({ C, ext }) => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#f1e7cd', ROUGE = '#c2412b', BLEU = '#2b4f8f', OCRE = '#e0ac35', SAUGE = '#6f8f66', im = {}, res = {};
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); im[n] = c; res[n] = c.toDataURL(); };
    // les plaques : le jeu pose dessus, à gauche, la ou les cartes des héros ; les rayons partent de là
    const plaque = (n, seed, col, ray) => mk(n, C.HoW * 2, C.HoH * 2, x => {
      const w = C.HoW * 2, h = C.HoH * 2, q = 26, form = d => [[d + q, d], [w - 10 - d - q, d], [w - 10 - d - q, d + q * .6], [w - 10 - d, d + q * .6], [w - 10 - d, h - 14 - d - q * .6], [w - 10 - d - q, h - 14 - d - q * .6], [w - 10 - d - q, h - 14 - d], [d + q, h - 14 - d], [d + q, h - 14 - d - q * .6], [d, h - 14 - d - q * .6], [d, d + q * .6], [d + q, d + q * .6]];
      x.save(); x.translate(8, 11); x.fillStyle = 'rgba(21,19,26,.34)'; x.beginPath(); form(5).forEach((a, i) => i ? x.lineTo(...a) : x.moveTo(...a)); x.fill(); x.restore();
      K.setAmp(2); K.shape(x, K.rnd(seed), form(5), col, 0);
      x.save(); x.beginPath(); form(5).forEach((a, i) => i ? x.lineTo(...a) : x.moveTo(...a)); x.clip(); x.fillStyle = ray;
      for (let k = 0; k < 14; k++) { const a = k * Math.PI / 7 + .1; x.beginPath(); x.moveTo(C.HoPicX * 2, h / 2); x.lineTo(C.HoPicX * 2 + 2400 * Math.cos(a), h / 2 + 2400 * Math.sin(a)); x.lineTo(C.HoPicX * 2 + 2400 * Math.cos(a + .2), h / 2 + 2400 * Math.sin(a + .2)); x.fill(); } x.restore();
      K.shape(x, K.rnd(seed), form(5), null, 9); x.strokeStyle = CREAM; x.lineWidth = 3.5; x.setLineDash([20, 12]); x.lineCap = 'round'; x.beginPath(); form(20).forEach((a, i) => i ? x.lineTo(...a) : x.moveTo(...a)); x.closePath(); x.stroke(); });
    plaque('accueil_seul', 7101, ROUGE, '#cf5239'); plaque('accueil_table', 7102, BLEU, '#365da0');
    const fiche = (n, w, h, seed, col) => mk(n, w * 2, h * 2, x => { x.fillStyle = 'rgba(21,19,26,.3)'; x.fillRect(12, 13, w * 2 - 14, h * 2 - 15); K.setAmp(1.8); K.shape(x, K.rnd(seed), [[5, 6], [w * 2 - 10, 5], [w * 2 - 9, h * 2 - 11], [6, h * 2 - 10]], col, 7); });
    fiche('accueil_fiche', C.HoFicheW, C.HoFicheH, 7110, CREAM); fiche('accueil_fiche_on', C.HoFicheW, C.HoFicheH, 7110, OCRE); fiche('accueil_notes', C.HoNotesW, C.HoNotesH, 7111, CREAM);
    const picto = (n, fn) => mk(n, 96, 96, x => { K.setAmp(1.2); let s = 7200 + n.length * 7; fn(x, (pts, col, lw) => K.shape(x, K.rnd(s++), pts, col, lw || 5), (cx, cy, r, col, lw) => K.shape(x, K.rnd(s++), Array.from({ length: 18 }, (_, i) => [cx + r * Math.cos(i * Math.PI / 9), cy + r * Math.sin(i * Math.PI / 9)]), col, lw || 5)); });
    const rot = (pts, a, cx, cy) => pts.map(([u, v]) => [cx + u * Math.cos(a) - v * Math.sin(a), cy + u * Math.sin(a) + v * Math.cos(a)]);
    picto('accueil_collection', (x, f, o) => { [[-.3, 32, SAUGE], [0, 48, BLEU], [.3, 64, ROUGE]].forEach(([a, cx, col]) => f(rot([[-17, -29], [17, -29], [17, 29], [-17, 29]], a, cx, 48 + Math.abs(a) * 14), col)); o(64, 52, 8, CREAM, 4); });
    picto('accueil_triche', (x, f, o) => { f([[44, 43], [88, 43], [88, 66], [78, 66], [78, 54], [70, 54], [70, 64], [60, 64], [60, 54], [44, 54]], OCRE); o(30, 48, 21, OCRE); o(30, 48, 8, CREAM, 4); });
    picto('accueil_reglages', (x, f, o) => { f(Array.from({ length: 32 }, (_, i) => { const q = (i % 4) < 2 ? 39 : 28, a = i * Math.PI / 16 - .1; return [48 + q * Math.cos(a), 48 + q * Math.sin(a)]; }), '#8f8a94'); o(48, 48, 12, CREAM); });
    picto('accueil_quitter', (x, f, o) => { f([[22, 10], [70, 10], [70, 88], [22, 88]], INK); f([[22, 10], [54, 20], [54, 94], [22, 88]], ROUGE); o(46, 56, 4, OCRE, 3); x.strokeStyle = INK; x.lineWidth = 6; x.lineCap = 'round'; x.beginPath(); x.moveTo(64, 50); x.lineTo(90, 50); x.moveTo(81, 41); x.lineTo(90, 50); x.lineTo(81, 59); x.stroke(); });
    if (!im.shot) return res;
    const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.drawImage(im.shot, 0, 0, 1920, 1080); x.textBaseline = 'middle';
    // efface l'ancien titre et l'ancienne liste en étirant une bande vide de la page
    x.drawImage(im.shot, 752, 205, 14, 500, 96, 246, 800, 600); x.drawImage(im.shot, 1200, 740, 100, 45, 1560, 952, 256, 62);
    const t = (s, a, b, z, c, al, sp, f) => { x.font = z + 'px ' + (f || 'SerifB'); x.letterSpacing = (sp || 0) + 'px'; x.textAlign = al || 'center'; x.fillStyle = c; x.fillText(s, a, b); }, P = (i, a, b, w, h) => x.drawImage(i, a - w / 2, b - h / 2, w, h);
    const carte = (sx, a, b, w, rt) => { x.save(); x.translate(a, b); x.rotate(-rt * Math.PI / 180); x.fillStyle = 'rgba(21,19,26,.3)'; x.fillRect(-w / 2 + 3, -w * .78 + 5, w, w * 1.56); x.drawImage(im.shot, sx, 619, 74, 115, -w / 2, -w * .78, w, w * 1.56); x.restore(); };
    const X = 500; P(im.logo_titre, X, C.HoLogoY, 840, 202); P(im.notes_trait, X - 235, C.HoRuleY, 310, 9); P(im.notes_trait, X + 235, C.HoRuleY, 310, 9); P(im.picto_oeil, X, C.HoRuleY, 80, 52); t("Quatre montent au Paradis. L'un d'eux ment.", X, C.HoTagY, 27, INK, 0, 0, 'Serif');
    const L = X - C.HoW / 2, z = 1.03; x.save(); x.translate(X, C.HoPlayY); x.scale(z, z); x.translate(-X, -C.HoPlayY); P(im.accueil_seul, X, C.HoPlayY, C.HoW, C.HoH); carte(924, L + C.HoPicX, C.HoPlayY - 2, C.HoCard, C.HoTilt); t('JOUER SEUL', L + C.HoTextX, C.HoPlayY - 3, C.HoFont, CREAM, 'left', 3); x.restore();
    P(im.picto_oeil, X - C.HoEye, C.HoPlayY, 52, 34); P(im.picto_oeil, X + C.HoEye, C.HoPlayY, 52, 34);
    const y2 = C.HoPlayY + C.HoPlayStep; P(im.accueil_table, X, y2, C.HoW, C.HoH); [1010, 1270, 1356, 924].forEach((s, i) => { const d = i - 1.5; carte(s, L + C.HoPicX + d * C.HoFan, y2 + Math.abs(d) * 5 - 4, C.HoFanCard, -d * C.HoFanTilt); }); t('JOUER À PLUSIEURS', L + C.HoTextX, y2 - 3, C.HoFont, CREAM, 'left', 3);
    [['COLLECTION', 'collection'], ['CODES DE TRICHE', 'triche'], ['RÉGLAGES', 'reglages'], ['QUITTER', 'quitter']].forEach(([s, n], i) => { const cx = X + (i % 2 ? 1 : -1) * C.HoFicheDx, cy = C.HoFicheY + (i >> 1) * C.HoFicheStep; P(im[i == 2 ? 'accueil_fiche_on' : 'accueil_fiche'], cx, cy, C.HoFicheW, C.HoFicheH); P(im['accueil_' + n], cx - C.HoFicheW / 2 + C.HoIconX, cy - 2, C.HoIcon, C.HoIcon); t(s, cx - C.HoFicheW / 2 + C.HoLabelX, cy - 2, C.HoLabel, INK, 'left', 1.5); });
    P(im.accueil_notes, 1812 - C.HoNotesW / 2, C.HoNotesY, C.HoNotesW, C.HoNotesH); t('NOTES DE MISE À JOUR', 1812 - C.HoNotesW / 2 - 2, C.HoNotesY - 2, 19, INK, 0, 1.5); t('version 2026-12-24 09:31', 1812, C.HoNotesY + 40, 16, 'rgba(21,19,26,.75)', 'right', 0, 'Serif');
    res.vue = m.toDataURL(); return res;
  }, { C, ext });
  await b.close(); const buf = s => Buffer.from(s.split(',')[1], 'base64');
  if (out !== '-') for (const n in r) if (n !== 'vue') { const f = path.join(out, n + '.png'); fs.writeFileSync(f, buf(r[n]));
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/page_enluminure.png.meta'), 'utf8').replace(/guid: \w+/, 'guid: ' + crypto.createHash('md5').update(n).digest('hex')).replaceAll('jouet_salem_0', n + '_0')); }
  if (preview) fs.writeFileSync(preview, buf(r.vue));
})();
