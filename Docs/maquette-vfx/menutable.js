// La table où le Livre fermé est posé (écran de démarrage, 24 décembre, « trop austère ») : avant, des planches brunes et vides. Maintenant, le velours
// bordeaux des combats et ce que la partie va demander : à gauche quatre cartes, trois retournées et une face cachée (l'un des quatre est le possédé) ;
// à droite la bougie qui éclaire, la clé de la chambre 145, des pièces, un dé qui regarde, la plume.
// Écrit aussi Ui/table_flamme.png et Ui/table_lueur.png, que le jeu fait trembler au-dessus de la bougie (1668, 232).
//   node menutable.js <Resources/Decors | -> [maquette.png <capture de l'écran de la couverture>]
// Le Livre fermé couvre x 556 à 1372 et y 80 à 990 ; « Toi » est en haut à gauche (y sous 70), le bouton des notes en bas à droite (x 1540, y 975).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const [sortie, vue, capture] = process.argv.slice(2), U = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
  if (!sortie) { console.log('usage : node menutable.js <Resources/Decors | -> [maquette.png <capture>]'); process.exit(1); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<style>@font-face{font-family:"SerifB";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(U, 'Art/Fonts/DejaVuSerif-Bold.ttf')).toString('base64') + ')}</style>');
  await p.evaluate(() => document.fonts.load('30px "SerifB"')); await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const img = { papier: b64(path.join(__dirname, 'outils/papier.png')), dos: b64(path.join(U, 'Art/UI/carte_dos.png')) }; for (const n of ['rat', 'crapaud', 'hibou']) img[n] = b64(path.join(U, 'Art/Placeholders/carte_' + n + '.png'));
  if (vue && capture) img.capture = b64(capture);
  const out = await p.evaluate(async src => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#efe4c8', RED = '#c2412b', BLUE = '#2b4f8f', OR = '#e0ac35', W = 1920, H = 1080, TAU = Math.PI * 2, im = {};
    for (const k in src) { im[k] = new Image(); im[k].src = src[k]; await im[k].decode(); }
    const c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d');
    // ---------- le velours : losanges et étoiles passées, comme sous la main en combat, un ton plus clair
    x.fillStyle = '#561c27'; x.fillRect(0, 0, W, H); K.setAmp(1.2);
    for (let r = -1; r < 15; r++) for (let k = -1; k < 17; k++) {
      const cx = k * 124 + (r & 1) * 62, cy = 40 + r * 80, s = 700 + r * 40 + k;
      K.shape(x, K.rnd(s), [[cx, cy - 35], [cx + 53, cy], [cx, cy + 35], [cx - 53, cy]], '#66242f', 0);
      K.shape(x, K.rnd(s + 9000), [[cx, cy - 10], [cx + 3, cy - 3], [cx + 10, cy], [cx + 3, cy + 3], [cx, cy + 10], [cx - 3, cy + 3], [cx - 10, cy], [cx - 3, cy - 3]], '#a87433', 0);
    }
    // la lumière de la bougie, en trois aplats au bord tremblé, puis un fondu vers les coins
    const bx = 1668, by = 232, rond = (R, col, s) => { K.setAmp(3); K.shape(x, K.rnd(s), K.ellipsePts(bx, by, R, R, 60), col, 0); };
    rond(620, 'rgba(255,186,96,.07)', 1); rond(400, 'rgba(255,190,100,.09)', 2); rond(225, 'rgba(255,204,120,.16)', 3);
    const v = x.createRadialGradient(1010, 500, 480, 960, 540, 1230); v.addColorStop(0, 'rgba(20,6,14,0)'); v.addColorStop(1, 'rgba(20,6,14,.62)'); x.fillStyle = v; x.fillRect(0, 0, W, H);
    x.save(); x.globalCompositeOperation = 'soft-light'; x.globalAlpha = .32; x.drawImage(im.papier, 0, 0, W, H); x.restore();
    // la flamme, son pied en (0, 0) ; peinte en petit sur la table, et vivante par-dessus dans le jeu (Ui/table_flamme, TitleMenu.Book.cs)
    const flamme = y => { const r = K.rnd(47); K.shape(y, r, [[0, -74], [15, -44], [20, -20], [10, 0], [-10, 0], [-20, -20], [-13, -42]], '#e8742c', 4); K.shape(y, r, [[0, -46], [9, -24], [6, -8], [-6, -8], [-9, -24]], '#ffe9a0', 0); K.line(y, r, [[0, -2], [1, -16]], 4, INK, .6); };
    // ---------- les objets : une ombre d'aplat qui s'éloigne de la bougie, puis le dessin
    const pose = (px, py, a, k, fn) => { const dx = px - bx, dy = py - by, d = Math.hypot(dx, dy) || 1, o = 13;
      const t = document.createElement('canvas'); t.width = 420; t.height = 420; const y = t.getContext('2d'); y.translate(210, 210); y.rotate(a * Math.PI / 180); y.scale(k, k); fn(y);
      const m = document.createElement('canvas'); m.width = m.height = 420; const z = m.getContext('2d'); z.drawImage(t, 0, 0); z.globalCompositeOperation = 'source-in'; z.fillStyle = 'rgba(16,4,12,.5)'; z.fillRect(0, 0, 420, 420);
      x.drawImage(m, px - 210 + dx / d * o, py - 210 + dy / d * o); x.drawImage(t, px - 210, py - 210); };
    const anneau = (y, cx, cy, R, ep, s) => { [[ep + 9, INK], [ep, OR]].forEach(q => { K.wobblyPath(y, K.ellipsePts(cx, cy, R, R, 28), K.rnd(s), .7, true); y.lineJoin = 'round'; y.lineWidth = q[0]; y.strokeStyle = q[1]; y.stroke(); }); };
    const carte = (n, px, py, a, w) => pose(px, py, a, 1, y => { const h = w * im[n].height / im[n].width; y.drawImage(im[n], -w / 2, -h / 2, w, h); });
    carte('rat', 172, 322, -11, 196); carte('crapaud', 392, 296, 7, 196); carte('hibou', 158, 722, 7, 196); carte('dos', 394, 694, -9, 196);
    K.setAmp(1);
    // la bougie vue d'en haut : la soucoupe de laiton et son anneau, la cire, la flamme
    pose(bx, by, 0, 1, y => { const r = K.rnd(41); anneau(y, 122, 34, 28, 11, 42); K.blob(y, r, 0, 0, 106, 106, OR, 5); K.blob(y, r, 0, 0, 84, 84, '#c98f26', 3); K.shape(y, r, [[-52, -20], [-34, -50], [0, -56], [38, -48], [56, -14], [50, 26], [58, 52], [34, 50], [8, 58], [-30, 50], [-56, 20]], CREAM, 4.5); K.blob(y, r, 0, 0, 34, 34, '#f8dc8a', 2.6);
      y.save(); y.translate(0, 20); y.scale(.72, .72); flamme(y); y.restore(); });
    // la clé de la chambre 145 et sa plaque
    pose(1700, 548, -16, 1, y => { const r = K.rnd(52); K.line(y, r, [[-62, -34], [-84, 6], [-70, 44]], 4, INK, 1); anneau(y, -52, -48, 32, 15, 53); K.shape(y, r, [[-22, -56], [118, -56], [118, -40], [-22, -40]], OR, 4.5); K.shape(y, r, [[76, -42], [92, -42], [92, -12], [76, -12]], OR, 4.5); K.shape(y, r, [[100, -42], [116, -42], [116, -20], [100, -20]], OR, 4.5);
      K.shape(y, r, [[-104, 40], [-36, 40], [-18, 78], [-18, 158], [-122, 158], [-122, 78]], RED, 5); K.blob(y, r, -70, 56, 7, 7, CREAM, 3); K.shape(y, r, [[-108, 82], [-32, 82], [-32, 146], [-108, 146]], CREAM, 3); y.fillStyle = INK; y.font = '32px SerifB'; y.textAlign = 'center'; y.textBaseline = 'middle'; y.fillText('145', -70, 115); });
    // les pièces : l'œil frappé dessus
    const piece = (px, py, a, k) => pose(px, py, a, k, y => { const r = K.rnd(px | 0); K.blob(y, r, 0, 0, 40, 40, OR, 5); K.shape(y, r, K.ellipsePts(0, 0, 29, 29, 26), null, 2, '#8a5a17'); K.almond(y, r, 0, 0, 18, 11, CREAM, 3, false, 1); K.blob(y, r, 0, 0, 5, 5, INK, 0); });
    piece(1462, 806, 14, 1); piece(1528, 858, -24, 1); piece(1446, 900, 40, .92); piece(1846, 404, 8, .95);
    // le dé : un point, deux points, et l'œil
    pose(1470, 372, 18, 1, y => { const r = K.rnd(61); K.shape(y, r, [[-42, -26], [0, -46], [44, -28], [44, 26], [2, 48], [-42, 28]], CREAM, 5); K.shape(y, r, [[-42, -26], [2, -6], [2, 48], [-42, 28]], '#d9caa4', 3.5); K.line(y, r, [[2, -6], [44, -28]], 3.5, INK, .8); K.almond(y, r, 1, -26, 19, 9, '#fff6dd', 3, false, 1); K.blob(y, r, 1, -26, 5, 5, RED, 0); [[-30, -4], [-12, 26]].forEach(q => K.blob(y, r, q[0], q[1], 5, 6, INK, 0)); K.blob(y, r, 23, 10, 5.5, 7, INK, 0); });
    // l'encrier et la plume
    pose(1850, 768, 9, 1, y => { const r = K.rnd(71); K.shape(y, r, [[-44, -30], [-30, -44], [30, -44], [44, -30], [44, 30], [30, 44], [-30, 44], [-44, 30]], BLUE, 5); K.blob(y, r, 0, 0, 27, 27, '#1d3868', 4); K.blob(y, r, 0, 0, 18, 18, INK, 0); K.line(y, r, [[-34, -18], [-34, 16]], 4, '#7f9bcb', .8); });
    pose(1702, 884, 80, 1, y => { const r = K.rnd(81); K.shape(y, r, [[0, -150], [24, -106], [32, -46], [24, 18], [10, 60], [-8, 60], [-26, 12], [-30, -50], [-20, -108]], CREAM, 5); [[-92, 1], [-52, -1], [-14, 1], [20, -1]].forEach(q => K.line(y, r, [[2, q[0]], [q[1] * 26, q[0] - 18]], 2.6, INK, .8)); K.line(y, r, [[0, -140], [3, -20], [2, 122]], 5, INK, 1); K.shape(y, r, [[-5, 100], [9, 100], [2, 138]], OR, 3); });
    x.save(); x.globalCompositeOperation = 'soft-light'; x.globalAlpha = .14; x.drawImage(im.papier, 0, 0, W, H); x.restore();
    const piece2 = (w, h, k, fn) => { const m = document.createElement('canvas'); m.width = w * k; m.height = h * k; const y = m.getContext('2d'); y.scale(k, k); fn(y); return m.toDataURL('image/png'); };
    const vivants = { table_flamme: piece2(56, 88, 2, y => { y.translate(28, 82); K.setAmp(1); flamme(y); }), table_lueur: piece2(480, 480, 1, y => { K.setAmp(3); [[232, .3, 5], [168, .35, 6], [112, .4, 7]].forEach(q => K.shape(y, K.rnd(q[2]), K.ellipsePts(240, 240, q[0], q[0], 60), 'rgba(255,214,140,' + q[1] + ')', 0)); }) };
    const res = { vivants, table: c.toDataURL('image/jpeg', .92) };
    if (im.capture) { // la capture par-dessus : le Livre, puis les coins où le jeu écrit
      const m = document.createElement('canvas'); m.width = W; m.height = H; const y = m.getContext('2d'); y.drawImage(c, 0, 0); y.fillStyle = 'rgba(12,4,10,.45)'; y.fillRect(584, 100, 800, 900);
      [[564, 86, 796, 892]].forEach(q => y.drawImage(im.capture, q[0] / 1.2, q[1] / 1.2, q[2] / 1.2, q[3] / 1.2, ...q)); [[1548, 982, 330, 44]].forEach(q => y.drawImage(im.capture, q[0] / 1.2, q[1] / 1.2, q[2] / 1.2, q[3] / 1.2, ...q));
      y.fillStyle = CREAM; y.textAlign = 'center'; y.font = 'italic 25px DejaVu Serif, serif'; y.fillText('Clique sur l’œil pour ouvrir le Livre.', 960, 1040); y.textAlign = 'left'; y.font = '20px SerifB'; y.fillText('TOI', 78, 50); res.vue = m.toDataURL('image/png');
    }
    return res;
  }, img);
  await b.close();
  // les deux images vivantes : la flamme et sa lueur
  if (sortie !== '-') for (const n in out.vivants) { const f = path.join(U, 'Resources/Ui', n + '.png'); fs.writeFileSync(f, Buffer.from(out.vivants[n].split(',')[1], 'base64')); if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(U, 'Resources/Ui/jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + require('crypto').randomBytes(16).toString('hex'))); }
  const w = (f, u) => fs.writeFileSync(f, Buffer.from(u.split(',')[1], 'base64'));
  if (sortie !== '-') w(path.join(sortie, 'menu_table.jpg'), out.table); if (vue) w(vue, out.vue || out.table);
})();
