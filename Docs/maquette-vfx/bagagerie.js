// La bagagerie du Carole Hotel (24 décembre, « trop austère ») : le décor du premier choix de la partie.
// Papier peint sarcelle à losanges, étagères de valises et de cartons à chapeau, boiserie, moquette rouge ; les valises du jeu se posent sur le comptoir.
//   node bagagerie.js <Resources/Decors | -> [maquette.png <capture unity_bagage>]
// Les étiquettes suspendues (CombatScreen.Toys.cs, BagToys) pendent à la tringle dessinée ici ; valises : CombatScreen.Bag.cs (x centre ± 600, y 290 à 850).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/' + (/jpg$/.test(f) ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [out, preview, shot] = process.argv.slice(2), ext = {}, fonts = {};
  if (preview) {
    ext.shot = b64(shot); for (const n of ['valise_ouverte', 'jouet_etiquette_0', 'jouet_etiquette_1', 'jouet_etiquette_2', 'signe_rat', 'signe_crapaud', 'signe_serpent', 'pastille_pret', 'pastille_attente']) ext[n] = b64([path.join(UNITY, 'Resources/Ui', n + '.png'), path.join(UNITY, 'Art/UI', n + '.png')].find(fs.existsSync));
    for (const [k, f] of [['Titre', 'MelchisedecTitre-SemiBold.ttf'], ['Serif', 'DejaVuSerif.ttf'], ['SerifB', 'DejaVuSerif-Bold.ttf']]) fonts[k] = 'data:font/ttf;base64,' + fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64');
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, fonts }) => {
    const K = window.inkKit, im = {}, INK = '#15131a', CREAM = '#efe4c8', OCHRE = '#e0a92e', RED = '#b8402f', WALL = '#2f6464', WALL2 = '#356e6d', WOOD = '#6d3a26', TOP = '#85492f', DARK = '#53291d', BLUE = '#2f56a0', SAGE = '#5f8f63', VIO = '#6b4f8f';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    for (const k in fonts) { const f = new FontFace(k, 'url(' + fonts[k] + ')'); await f.load(); document.fonts.add(f); }
    const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d'); let s = 9100; const R = () => K.rnd(s++), box = (a, b2, w, h, col, lw) => K.shape(x, R(), [[a, b2], [a + w, b2], [a + w, b2 + h], [a, b2 + h]], col, lw);
    x.fillStyle = WALL; x.fillRect(0, 0, 1920, 1080); x.fillStyle = WALL2; for (let i = 0; i < 16; i++) x.fillRect(i * 120, 0, 60, 900);
    x.fillStyle = '#2a5757'; for (let i = 0; i < 17; i++) for (let j = 0; j < 7; j++) { const X = i * 120 + 30 - (j % 2 ? 60 : 0), Y = 110 + j * 130; x.beginPath(); x.moveTo(X, Y - 15); x.lineTo(X + 10, Y); x.lineTo(X, Y + 15); x.lineTo(X - 10, Y); x.fill(); }
    // une valise fermée, une boîte à chapeau, une malle : le bagage des autres clients
    const bag = (X, Y, w, h, col, st) => { K.setAmp(1.8); K.shape(x, R(), [[X + w * .38, Y - 14], [X + w * .62, Y - 14], [X + w * .62, Y + 4], [X + w * .38, Y + 4]], DARK, 5); box(X, Y, w, h, col, 6); K.line(x, R(), [[X + 4, Y + h * .42], [X + w - 4, Y + h * .42]], 3.5); [.18, .74].forEach(q => box(X + w * q, Y, w * .08, h, st || OCHRE, 4)); };
    const hat = (X, Y, w, h, col) => { K.setAmp(1.8); K.shape(x, R(), [[X + 6, Y + 18], [X + w - 6, Y + 18], [X + w - 10, Y + h], [X + 10, Y + h]], col, 6); box(X, Y, w, 24, CREAM, 5.5); K.line(x, R(), [[X + w / 2, Y + 24], [X + w / 2, Y + h]], 4); };
    const shelf = (X, w, y) => { K.setAmp(2); box(X, y, w, 18, TOP, 6); [X + 26, X + w - 44].forEach(q => K.shape(x, R(), [[q, y + 18], [q + 18, y + 18], [q + 4, y + 50]], WOOD, 5)); };
    // à gauche et à droite du titre
    shelf(40, 470, 250); bag(66, 158, 150, 92, RED); hat(236, 166, 112, 84, BLUE); bag(368, 176, 122, 74, SAGE);
    shelf(1700, 200, 250); bag(1716, 166, 126, 84, VIO);
    // la tringle des étiquettes
    K.setAmp(1.6); K.shape(x, R(), [[1444, 142], [1656, 142], [1656, 154], [1444, 154]], OCHRE, 5); [1444, 1656].forEach(q => K.blob(x, R(), q, 148, 11, 11, OCHRE, 5));
    // la boiserie et le comptoir, derrière les valises
    K.setAmp(2.4); box(-20, 560, 1960, 330, WOOD, 7); box(-20, 542, 1960, 28, OCHRE, 6); for (let i = 0; i < 7; i++) box(24 + i * 276, 594, 236, 250, DARK, 4);
    // la moquette rouge à losanges
    x.fillStyle = '#7a2a26'; x.fillRect(0, 886, 1920, 200); x.fillStyle = '#8c3a2e'; for (let i = -1; i < 17; i++) for (let j = 0; j < 3; j++) { const X = i * 124 + (j % 2 ? 62 : 0) + 30, Y = 918 + j * 62, w = 40 + j * 7, h = 17 + j * 4; x.beginPath(); x.moveTo(X, Y - h); x.lineTo(X + w, Y); x.lineTo(X, Y + h); x.lineTo(X - w, Y); x.fill(); }
    K.line(x, R(), [[-10, 886], [1930, 886]], 7);
    // l'ombre des trois valises au sol
    x.fillStyle = 'rgba(21,19,26,.35)'; [360, 960, 1560].forEach(q => { x.beginPath(); x.ellipse(q, 856, 292, 20, 0, 0, 7); x.fill(); });
    const out = { bagagerie: c.toDataURL() };
    if (ext.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const g = m.getContext('2d'); g.textBaseline = 'middle'; g.drawImage(c, 0, 0);
      const t = (q, px, py, sz, col, f) => { g.textAlign = 'center'; g.font = sz + 'px "' + (f || 'Serif') + '"'; g.fillStyle = col || INK; g.fillText(q, px, py); };
      t('Le Bagage', 960, 124, 66, CREAM, 'Titre'); t("Prends un bagage : c'est le début de ton deck.", 960, 196, 25, CREAM);
      [0, 1, 2].forEach(i => g.drawImage(im['jouet_etiquette_' + i], 1458 + i * 70, 150, 44, 100));
      const k = im.shot.width / 1920; g.drawImage(im.shot, 72 * k, 290 * k, 1776 * k, 550 * k, 72, 290, 1776, 550);
      ['rat', 'crapaud', 'serpent'].forEach((q, i) => { const X = 960 + (i - 1) * 330; g.drawImage(im['signe_' + q], X - 137, 925, 50, 50); t(['Le Rat', 'Le Crapaud', 'Le Serpent'][i], X, 950, 23, CREAM, 'SerifB'); g.drawImage(im[i ? 'pastille_attente' : 'pastille_pret'], X + 90, 932, 36, 36); }); g.drawImage(im.shot, 0, 0, im.shot.width, 64 * k, 0, 0, 1920, 64); out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, fonts });
  await b.close();
  for (const [n, u] of Object.entries(files)) { const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') fs.writeFileSync(preview, data); else if (out !== '-') fs.writeFileSync(path.join(out, n + '.png'), data); }
})();
