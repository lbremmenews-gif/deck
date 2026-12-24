// Le bazar de Salem en couleur (24 décembre ; avant : deux armoires grises dans un hall éteint). Une boutique d'angle : mur vert à losanges d'or, vitrine bleu nuit
// étoilée derrière les cartes, armoire bordeaux pour les petits articles, plancher, tapis, guirlande, et sur les meubles ce que Salem n'a pas encore vendu.
//   node bazarfond.js <Resources/Decors | -> [maquette.png <ancienne capture du bazar> <ancien décor>]
// Rien ne bouge dans le jeu : planches de la vitrine à y 584, de l'armoire à y 352, 542 et 732 (CombatScreen.HotelV2.cs, spots) ; Salem est un jouet posé en (1716, 72), son lampion est au mur.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const [sortie, vue, capture, ancien] = process.argv.slice(2), U = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
  if (!sortie) { console.log('usage : node bazarfond.js <Resources/Decors | -> [maquette.png <capture> <ancien décor>]'); process.exit(1); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<style>@font-face{font-family:"SerifB";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(U, 'Art/Fonts/DejaVuSerif-Bold.ttf')).toString('base64') + ')}</style>');
  await p.evaluate(() => document.fonts.load('30px "SerifB"')); await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const src = { papier: b64(path.join(__dirname, 'outils/papier.png')) }; if (vue) { src.capture = b64(capture); src.ancien = b64(ancien); src.salem = b64(path.join(U, 'Resources/Ui/jouet_salem.png')); }
  const out = await p.evaluate(async src => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#efe4c8', RED = '#c2412b', BLUE = '#2b4f8f', OR = '#e0ac35', VERT = '#2f7358', W = 1920, H = 1080, im = {};
    for (const k in src) { im[k] = new Image(); im[k].src = src[k]; await im[k].decode(); }
    const c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d'), r = K.rnd(1451);
    const box = (x0, y0, x1, y1, col, lw) => K.shape(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], col, lw == null ? 4 : lw), line = (P, w, col) => K.line(x, r, P, w, col || INK, 1), blob = (a, d, rx, ry, col, lw) => K.blob(x, r, a, d, rx, ry, col, lw == null ? 3.5 : lw);
    const los = (cx, cy, a, d, col, lw) => K.shape(x, r, [[cx, cy - d], [cx + a, cy], [cx, cy + d], [cx - a, cy]], col, lw || 0), etoile = (cx, cy, R, col) => { const P = []; for (let i = 0; i < 8; i++) { const A = i * Math.PI / 4 - Math.PI / 2, q = i & 1 ? R * 0.3 : R; P.push([cx + Math.cos(A) * q, cy + Math.sin(A) * q]); } K.shape(x, r, P, col, 0); };
    K.setAmp(1.4);
    // ---------- le mur, la plinthe, le plancher, le tapis
    x.fillStyle = VERT; x.fillRect(0, 0, W, 712); for (let i = 0; i < 17; i += 2) { x.fillStyle = '#296650'; x.fillRect(i * 116 - 30, 0, 116, 712); }
    for (let j = 0; j < 7; j++) for (let i = -1; i < 17; i++) los(28 + i * 116 + (j & 1) * 58, 92 + j * 104, 11, 17, OR, 2.5);
    box(-10, 690, 1930, 742, '#7d4a2b', 5); line([[-10, 706], [1930, 706]], 3);
    x.fillStyle = '#b9763f'; x.fillRect(0, 742, W, 338);
    for (let j = 0, y = 742; j < 6; j++) { const h = 34 + j * 11; x.fillStyle = j & 1 ? '#ad6c38' : '#bd7b43'; x.fillRect(0, y, W, h); line([[-10, y], [1930, y]], 3.4); for (let i = 0; i < 7; i++) { const q = 90 + i * 300 + (j * 137) % 260; line([[q, y], [q - (960 - q) * 0.03, y + h]], 2.6); } y += h; }
    K.setAmp(2.4); K.shape(x, r, K.ellipsePts(960, 1010, 760, 150, 60), '#a8362a', 6); K.shape(x, r, K.ellipsePts(960, 1010, 690, 124, 60), null, 4); K.shape(x, r, K.ellipsePts(960, 1010, 640, 108, 60), '#c2503a', 3); K.setAmp(1.4);
    // ---------- un meuble : ombre, laque, fond, planches
    const meuble = (x0, y0, x1, y1, bois, fond, bande, motif, planches) => {
      x.fillStyle = 'rgba(21,19,26,.32)'; x.fillRect(x0 + 16, y0 + 18, x1 - x0, y1 - y0);
      [[x0 + 30, x0 + 74], [x1 - 74, x1 - 30]].forEach(q => box(q[0], y1 - 6, q[1], y1 + 30, bois, 5));
      box(x0, y0, x1, y1, bois, 7); box(x0 + 18, y0 + 18, x1 - 18, y1 - 18, fond, 4);
      x.save(); x.beginPath(); x.rect(x0 + 20, y0 + 20, x1 - x0 - 40, y1 - y0 - 40); x.clip(); motif(); x.fillStyle = 'rgba(21,19,26,.28)'; x.fillRect(x0 + 18, y0 + 18, x1 - x0, 20); x.fillRect(x0 + 18, y0 + 18, 14, y1 - y0); x.restore();
      planches.forEach(y => { x.fillStyle = 'rgba(21,19,26,.3)'; x.fillRect(x0 + 20, y + 26, x1 - x0 - 40, 14); box(x0 + 6, y, x1 - 6, y + 26, bande, 5); });
    };
    // la corniche de la vitrine, puis la vitrine : bleu nuit, petites étoiles loin des noms
    meuble(60, 196, 1384, 676, '#c98a3a', '#26375f', '#d99a45', () => { for (let j = 0; j < 6; j++) for (let i = 0; i < 14; i++) etoile(110 + i * 98 + (j & 1) * 49, 246 + j * 84, (i + j) % 3 ? 6 : 9, '#5a6c9c'); }, [584]);
    line([[190, 218], [190, 300]], 3, CREAM); blob(190, 218, 8, 8, OR);
    meuble(1392, 196, 1812, 836, '#c98a3a', '#7d2a30', '#d99a45', () => { for (let j = 0; j < 9; j++) for (let i = 0; i < 6; i++) los(1430 + i * 80 + (j & 1) * 40, 246 + j * 72, 9, 14, '#97404a'); }, [352, 542, 732]);
    // l'enseigne de l'armoire
    box(1428, 176, 1690, 218, OR, 5); [[1442, 197], [1676, 197]].forEach(q => blob(q[0], q[1], 4, 4, INK, 0));
    x.font = '15px "SerifB"'; x.letterSpacing = '1px'; x.fillStyle = INK; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText('MENTIONS · FIOLES · OUBLI', 1560, 198);
    // ---------- la guirlande, d'un mur à l'autre, derrière le ruban du titre
    const G = []; for (let i = 0; i <= 60; i++) { const t = i / 60; G.push([t * 1920, 72 + Math.abs(Math.sin(t * Math.PI * 4)) * 30]); } line(G, 3.4);
    for (let i = 1; i < 30; i++) { const q = G[i * 2]; if (q[0] > 1690 && q[0] < 1880) continue; blob(q[0], q[1] + 11, 8, 10, [RED, '#ffe39a', BLUE, '#ffe39a'][i % 4], 3); }
    // ---------- sur la vitrine : ce qui n'est pas encore vendu (x 90 à 620 et 1300 à 1376, pieds à y 196)
    const sol = 194;
    // une pile de livres
    [['#2b4f8f', 150], [RED, 132], ['#d9b36a', 140]].forEach((q, i) => box(100 + i * 5, sol - 20 * (i + 1), 100 + i * 5 + q[1], sol - 20 * i, q[0], 4)); line([[126, sol - 10], [214, sol - 10]], 3, OR);
    // un crâne, posé sur les livres
    blob(172, sol - 82, 22, 21, CREAM); box(160, sol - 72, 184, sol - 60, CREAM, 3); blob(164, sol - 82, 5, 6, INK, 0); blob(180, sol - 82, 5, 6, INK, 0);
    // un bocal d'yeux
    box(286, sol - 78, 350, sol, '#8fb9b0', 4); box(292, sol - 90, 344, sol - 76, '#7d4a2b', 4); [[304, 18], [328, 14], [316, 40], [336, 46], [300, 58]].forEach(q => { blob(q[0], sol - q[1], 10, 10, '#fbf5e4', 3); blob(q[0] + 2, sol - q[1], 4, 4, RED, 0); });
    // une chouette de plâtre
    K.shape(x, r, [[404, sol], [398, sol - 50], [408, sol - 84], [420, sol - 76], [440, sol - 76], [452, sol - 84], [462, sol - 50], [456, sol]], '#d9cdb0', 4); [[419, 0], [441, 0]].forEach(q => { blob(q[0], sol - 58, 9, 9, '#fbf5e4', 3); blob(q[0], sol - 58, 3.5, 3.5, INK, 0); }); K.shape(x, r, [[426, sol - 50], [434, sol - 50], [430, sol - 40]], OR, 2.5);
    // un cierge dans son bougeoir
    box(516, sol - 64, 536, sol - 12, '#fbf5e4', 4); K.shape(x, r, [[500, sol - 14], [552, sol - 14], [542, sol], [510, sol]], OR, 4); K.shape(x, r, [[526, sol - 96], [535, sol - 78], [526, sol - 66], [517, sol - 78]], '#f0a53a', 3);
    // une boule de verre, une clé pendue
    K.shape(x, r, [[1302, sol], [1310, sol - 16], [1346, sol - 16], [1354, sol]], '#7d4a2b', 4); blob(1328, sol - 42, 28, 28, '#7fb3c4'); blob(1319, sol - 52, 7, 5, '#e6f2ee', 0);
    // ---------- au mur, à droite : le lampion de papier ; à gauche, rien (la languette du retour)
    line([[1866, 330], [1866, 372]], 3); K.shape(x, r, K.ellipsePts(1866, 418, 34, 46, 26), '#f0bd4a', 4.5); [396, 418, 440].forEach(y => line([[1866 - 31, y], [1866 + 31, y]], 2.4)); box(1852, 366, 1880, 376, RED, 3); box(1852, 460, 1880, 470, RED, 3); line([[1866, 470], [1866, 500]], 3, RED);
    // ---------- la lumière : chaude au milieu, à peine tenue dans les coins
    const L = x.createRadialGradient(960, 430, 80, 960, 430, 980); L.addColorStop(0, 'rgba(255,214,130,.13)'); L.addColorStop(1, 'rgba(255,214,130,0)'); x.fillStyle = L; x.fillRect(0, 0, W, H);
    const v = x.createRadialGradient(960, 520, 640, 960, 540, 1240); v.addColorStop(0, 'rgba(24,10,20,0)'); v.addColorStop(1, 'rgba(24,10,20,.42)'); x.fillStyle = v; x.fillRect(0, 0, W, H);
    x.save(); x.globalCompositeOperation = 'multiply'; x.globalAlpha = 0.35; x.drawImage(im.papier, 0, 0, W, H); x.restore();
    const decor = c.toDataURL('image/png'); if (!im.capture) return { decor };
    // ---------- la maquette : tout ce qui, dans la capture, n'est pas l'ancien décor
    const lire = i => { const m = document.createElement('canvas'); m.width = W; m.height = H; const y = m.getContext('2d'); y.drawImage(i, 0, 0, W, H); return y.getImageData(0, 0, W, H); }, A = lire(im.capture), B = lire(im.ancien), m = document.createElement('canvas'); m.width = W; m.height = H;
    for (let i = 0; i < A.data.length; i += 4) { const d = Math.max(Math.abs(A.data[i] - B.data[i]), Math.abs(A.data[i + 1] - B.data[i + 1]), Math.abs(A.data[i + 2] - B.data[i + 2])), n = i / 4, px = n % W, py = (n / W) | 0; A.data[i + 3] = py < 64 ? 255 : px < 240 && py < 262 ? 0 : px > 1690 && py < 300 && px > 1700 ? 0 : Math.max(0, Math.min(255, (d - 22) * 12)); }
    m.getContext('2d').putImageData(A, 0, 0); x.drawImage(m, 0, 0); x.drawImage(im.salem, 1716, 72);
    return { decor, vue: c.toDataURL('image/png') };
  }, src);
  await b.close(); const ecrit = (f, d) => fs.writeFileSync(f, Buffer.from(d.split(',')[1], 'base64'));
  if (sortie !== '-') ecrit(path.join(sortie, 'bazar_salem.png'), out.decor); if (out.vue) ecrit(vue, out.vue);
})();
