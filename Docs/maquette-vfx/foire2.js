// La Fête foraine du Diable, les quinze stands du 20 décembre (demande de Loïc : « une vingtaine, et à chaque fois 4 tirés au sort »).
// Même peinture que le Carole Hotel (lieux.js, peinture.js) et que les cinq premiers stands (foire.js). Export : foirekit.js. Écran : CombatScreen.FairGames2.cs.
// Chaque décor fait 1920 x 1080 ; les places que le jeu utilise sont dans les constantes en capitales (recopiées dans le C#).
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture, Fo = window.foire;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const OS = '#f3ead0', LAITON = '#d9a531', BOIS2 = '#3f2a22', FUR = '#211c26', FUR2 = '#3d3448', BRAISE = '#e8742c', SAUGE = '#7e8f72';
  const TAU = Math.PI * 2, lerp = (a, b, t) => a + (b - a) * t;
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const papier = c => { if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080); else { c.fillStyle = '#e2d6b6'; c.fillRect(0, 0, 1920, 1080); } };
  const comptoir = (c, r, y) => { box(c, r, -10, y + 26, 1930, 1090, L.WOOD, 6); for (let x = 30; x < 1920; x += 236) box(c, r, x, y + 64, x + 200, 1074, '#57403a', 2.5); box(c, r, -20, y, 1940, y + 30, '#e8dcc0', 5); box(c, r, -10, y + 30, 1930, y + 42, L.BRASS, 3); };
  const lampe = (c, seed, x, y, k) => { L.glow(c, x, y - 10, 260 * (k || 1), 0.28); L.sconce(c, seed, x, y, k || 1.3); };
  const ombreAnge = (c, r, x, y, s) => { K.blob(c, r, x, y, 40 * s, 46 * s, '#e8dcc0', 4); K.almond(c, r, x, y - 4 * s, 18 * s, 10 * s, RED, 0, 1); K.ring(c, r, x, y - 60 * s, 30 * s, 9 * s, 24 * s, 6 * s, LAITON, 3); };

  // ================================================================== 5 · LA PÊCHE AUX ÂMES (la salle de bains de la suite : une baignoire d'eau verte)
  const PECHE = { cx: 960, cy: 760, rx: 700, ry: 210, top: 520 };
  function peche(c, r) {
    papier(c);
    // le carrelage : des carreaux crème, une frise sauge, des joints noirs
    c.fillStyle = '#e4dcc6'; c.fillRect(0, 0, 1920, 1080);
    for (let y = 0; y < 640; y += 80) for (let x = (y / 80) % 2 ? -40 : 0; x < 1920; x += 80) box(c, r, x + 2, y + 2, x + 78, y + 78, (x / 80 + y / 80) % 7 === 0 ? '#cfd9c4' : '#efe7d2', 1.6);
    box(c, r, -10, 120, 1930, 150, SAUGE, 3); for (let i = 0; i < 24; i++) K.almond(c, K.rnd(6000 + i), 40 + i * 80, 135, 10, 6, YELLOW, 0, 1);
    // le miroir ovale, la serviette au chiffre du Diable
    K.blob(c, r, 1560, 300, 150, 180, L.BRASS, 6); K.blob(c, r, 1560, 300, 124, 154, '#9fb6b8', 4); K.line(c, r, [[1500, 220], [1530, 190]], 6, 'rgba(255,255,255,0.6)', 1);
    K.shape(c, r, [[260, 200], [520, 196], [530, 470], [400, 500], [250, 470]], RED, 5); L.txt(c, '666', 390, 340, 40, { font: L.TITLE, color: OS });
    K.line(c, r, [[230, 200], [560, 196]], 12, L.BRASS, 1);
    // la baignoire : un grand ovale de fonte émaillée sur ses pattes de bouc
    const { cx, cy, rx, ry } = PECHE;
    P.ombre(c, cx, 1000, 820, 60, 0.55);
    K.shape(c, r, [[cx - rx - 70, cy - 40], [cx - rx - 40, 1010], [cx + rx + 40, 1010], [cx + rx + 70, cy - 40]], '#efe7d2', 7);
    [-1, 1].forEach(sd => { K.shape(c, r, [[cx + sd * 600, 1000], [cx + sd * 640, 1070], [cx + sd * 600, 1076], [cx + sd * 570, 1004]], FUR, 4); K.blob(c, r, cx + sd * 616, 1074, 26, 10, FUR, 3); });
    K.blob(c, r, cx, cy, rx + 60, ry + 46, '#f6f0de', 7);
    K.blob(c, r, cx, cy, rx, ry, '#3f5a48', 6);
    // l'eau : des reflets, de la mousse, une lueur verdâtre au fond
    c.save(); K.wobblyPath(c, K.ellipsePts(cx, cy, rx - 4, ry - 4, 40), r, 1, true); c.clip();
    const g = c.createRadialGradient(cx, cy + 40, 40, cx, cy, rx); g.addColorStop(0, '#5f8a68'); g.addColorStop(1, '#22352c'); c.fillStyle = g; c.fillRect(cx - rx, cy - ry, rx * 2, ry * 2);
    for (let i = 0; i < 40; i++) { const x = cx - rx + r() * rx * 2, y = cy - ry + r() * ry * 2; K.line(c, r, [[x, y], [x + 40 + r() * 60, y + r() * 4 - 2]], 2.5, 'rgba(220,240,220,0.18)', 1); }
    for (let i = 0; i < 14; i++) { const a = r() * TAU, x = cx + Math.cos(a) * (rx - 30), y = cy + Math.sin(a) * (ry - 14); K.blob(c, r, x, y, 18 + r() * 16, 8 + r() * 6, 'rgba(240,240,225,0.55)', 0); }
    c.restore();
    // le robinet : un tuyau de laiton qui descend du mur jusqu'au rebord du fond, une tête de bouc au bout
    K.limb(c, r, [[1180, 330], [1180, 470], [1150, cy - ry - 30]], 18, L.BRASS);
    K.blob(c, r, 1148, cy - ry - 34, 24, 20, L.BRASS, 4); [-1, 1].forEach(sd => K.shape(c, r, [[1148 + sd * 10, cy - ry - 48], [1148 + sd * 30, cy - ry - 80], [1148 + sd * 20, cy - ry - 42]], OS, 3));
    K.line(c, r, [[1148, cy - ry - 14], [1150, cy - ry + 30]], 4, 'rgba(160,210,180,0.7)', 2);
    lampe(c, 6010, 960, 110, 1.2);
    P.lumiere(c, { ombre: '#1c2a26', force: 0.55, haut: 0.25, feux: [{ x: 960, y: 120, r: 700, sy: 0.6, k: 1, c: '240,210,150', a: 0.22 }, { x: cx, y: cy, r: 760, sy: 0.32, k: 0.6, c: '120,200,140', a: 0.16 }] });
    L.vignette(c, 0.5, 960, 560, 680, 1280);
  }
  // une âme qui nage : un petit drap de fantôme à bec de canard, deux yeux noirs (140 x 110 ; l'or vaut plus)
  function ame(c, r, gold) {
    const col = gold ? YELLOW : OS;
    K.shape(c, r, [[16, 70], [26, 30], [60, 10], [96, 16], [112, 40], [134, 44], [130, 58], [112, 62], [116, 84], [100, 96], [84, 86], [70, 98], [54, 86], [38, 98], [24, 86]], col, 4.5);
    K.shape(c, r, [[110, 42], [136, 46], [134, 58], [110, 60]], BRAISE, 3);
    K.blob(c, r, 74, 44, 8, 10, INK, 0); K.blob(c, r, 96, 42, 7, 9, INK, 0);
    if (gold) K.ring(c, r, 70, 6, 26, 7, 20, 4, LAITON, 2.5);
  }
  // la main d'un ange qui sort de l'eau, paume ouverte (200 x 260)
  function mainEau(c, r) {
    K.shape(c, r, [[64, 260], [70, 150], [40, 92], [44, 60], [62, 64], [80, 108], [78, 40], [96, 34], [104, 100], [112, 22], [130, 22], [132, 100], [146, 34], [164, 40], [156, 112], [176, 86], [192, 96], [160, 170], [150, 260]], '#efe2c6', 5);
    K.almond(c, r, 110, 150, 22, 12, RED, 0, 1);
    for (let i = 0; i < 5; i++) K.line(c, r, [[60 + i * 22, 236], [62 + i * 22, 256]], 2, 'rgba(60,90,70,0.6)', 1);
  }
  function hamecon(c, r) { K.line(c, r, [[30, 0], [30, 48]], 4, INK, 0.3); K.line(c, r, [[30, 48], [30, 70], [18, 82], [8, 72], [12, 62]], 6, LAITON, 0.5); K.shape(c, r, [[12, 62], [4, 70], [16, 70]], LAITON, 2); K.blob(c, r, 30, 44, 9, 9, RED, 3); }
  // la canne : un long jonc de bois et de laiton, de bas en haut (120 x 760 ; le bout du fil en (100, 10))
  function canne(c, r) { K.limb(c, r, [[30, 760], [62, 380], [100, 12]], 16, L.WOOD); for (let i = 0; i < 4; i++) { const t = 0.2 + i * 0.2; K.blob(c, r, lerp(30, 100, t), lerp(760, 12, t), 12, 6, L.BRASS, 2.5); } K.blob(c, r, 40, 600, 30, 30, L.BRASS, 4); K.blob(c, r, 40, 600, 10, 10, INK, 0); }

  // ================================================================== 6 · LE CHAMBOULE-TÊTES (des têtes d'anges en fer-blanc, en trois pyramides)
  const CHAMB = { cx: [600, 960, 1320], base: 660, w: 112, h: 130 };
  function chamboule(c, r) {
    papier(c);
    Fo.murHotel(c, r, 6100, 780, 880, { base: '#2d4a6a', stripe: '#253e5a', frise: 40 });
    L.plaque(c, 6101, 960, 120, 560, 70, 'TOUT DOIT TOMBER', { size: 30, spacing: 4 });
    lampe(c, 6102, 220, 300); lampe(c, 6103, 1700, 300);
    // la grande étagère : une planche sur deux consoles de laiton
    box(c, r, 340, CHAMB.base + 4, 1580, CHAMB.base + 36, L.WOOD, 5); box(c, r, 340, CHAMB.base + 36, 1580, CHAMB.base + 46, L.BRASS, 3);
    [400, 1520].forEach(x => K.shape(c, r, [[x - 16, CHAMB.base + 46], [x + 16, CHAMB.base + 46], [x + 4, CHAMB.base + 160], [x - 4, CHAMB.base + 160]], L.BRASS, 3.5));
    // derrière, un rideau de velours pour que les têtes tombent dans le noir
    box(c, r, 360, 230, 1560, CHAMB.base + 4, '#5a1820', 5); for (let i = 0; i < 16; i++) { const x = 380 + i * 75; K.line(c, r, [[x, 236], [x + 6, CHAMB.base]], 14, i % 2 ? 'rgba(0,0,0,0.25)' : 'rgba(255,200,180,0.08)', 2); } K.line(c, r, [[360, 236], [1560, 236]], 14, L.BRASS, 1);
    comptoir(c, r, 900);
    // des têtes déjà tombées, au pied du comptoir
    for (let i = 0; i < 4; i++) { c.save(); c.translate(160 + i * 50, 870); c.rotate(-1 + i * 0.7); c.translate(-56, -65); tete(c, K.rnd(6110 + i)); c.restore(); }
    P.lumiere(c, { ombre: '#16202e', force: 0.6, haut: 0.3, feux: [{ x: 220, y: 290, r: 420, k: 1, c: '240,190,80', a: 0.3 }, { x: 1700, y: 290, r: 420, k: 1, c: '240,190,80', a: 0.3 }, { x: 960, y: 520, r: 900, sy: 0.5, k: 0.9, c: '255,220,150', a: 0.12 }] });
    L.vignette(c, 0.5, 960, 540, 700, 1280);
  }
  // une tête d'ange en fer-blanc : une boîte de conserve, un œil, une auréole soudée (112 x 130)
  function tete(c, r) {
    box(c, r, 10, 26, 102, 128, '#c9c3cf', 4.5); K.line(c, r, [[12, 40], [100, 40]], 3, '#8a8290', 1); K.line(c, r, [[12, 112], [100, 112]], 3, '#8a8290', 1);
    K.almond(c, r, 56, 76, 30, 18, RED, 0, 1);
    K.ring(c, r, 56, 14, 34, 10, 26, 6, LAITON, 3);
    [-1, 1].forEach(sd => K.shape(c, r, [[56 + sd * 46, 60], [56 + sd * 62, 44], [56 + sd * 58, 86]], OS, 3));
  }
  function boule(c, r) { K.blob(c, r, 40, 40, 32, 32, RED, 5); K.line(c, r, [[16, 30], [40, 22], [64, 30]], 3, OS, 1); K.line(c, r, [[16, 52], [40, 60], [64, 52]], 3, OS, 1); K.blob(c, r, 30, 28, 6, 5, 'rgba(255,255,255,0.6)', 0); }

  // ================================================================== 7 · LE BONNETEAU DU DIABLE (trois gobelets, une dent d'or, ses mains)
  const BONN = { x: [600, 960, 1320], y: 700, w: 220, h: 200 };
  function bonneteau(c, r) {
    papier(c);
    Fo.murHotel(c, r, 6200, 560, 640, { base: '#4a2a3a', stripe: '#3c2230', frise: 40 });
    L.plaque(c, 6201, 960, 112, 520, 64, 'OÙ EST LA DENT ?', { size: 28, spacing: 4 });
    lampe(c, 6202, 300, 280); lampe(c, 6203, 1620, 280);
    // la table de jeu : un tapis vert ovale, cerclé de bois, sous une lampe basse
    P.ombre(c, 960, 990, 900, 60, 0.6);
    K.blob(c, r, 960, 760, 900, 300, L.WOOD, 7); K.blob(c, r, 960, 750, 850, 268, '#2f5a40', 5);
    for (let i = 0; i < 60; i++) { const a = r() * TAU, d = r(), x = 960 + Math.cos(a) * 800 * d, y = 750 + Math.sin(a) * 250 * d; K.line(c, r, [[x, y], [x + 10, y + 2]], 1.5, 'rgba(0,0,0,0.12)', 1); }
    L.txt(c, 'LA MAISON GAGNE TOUJOURS', 960, 930, 26, { font: L.TITLE, color: 'rgba(243,234,208,0.45)', spacing: 4 });
    // deux bougies sur des crânes de bouc
    [[300, 680], [1620, 680]].forEach((q, i) => { const rr = K.rnd(6210 + i); K.blob(c, rr, q[0], q[1], 46, 36, OS, 4); K.blob(c, rr, q[0] - 16, q[1] - 4, 9, 9, INK, 0); K.blob(c, rr, q[0] + 16, q[1] - 4, 9, 9, INK, 0); box(c, rr, q[0] - 14, q[1] - 110, q[0] + 14, q[1] - 30, '#efe7d2', 3.5); K.shape(c, rr, [[q[0] - 8, q[1] - 110], [q[0], q[1] - 144], [q[0] + 8, q[1] - 110]], YELLOW, 2.5); L.glow(c, q[0], q[1] - 124, 180, 0.4); });
    // la lampe basse, au-dessus du tapis
    K.line(c, r, [[960, 0], [960, 170]], 4, INK, 0.5); K.shape(c, r, [[860, 250], [1060, 250], [1010, 170], [910, 170]], GREEN, 5); K.blob(c, r, 960, 252, 60, 10, YELLOW, 3);
    P.lumiere(c, { ombre: '#1a1220', force: 0.68, haut: 0.4, feux: [{ x: 960, y: 640, r: 820, sy: 0.45, k: 1, c: '250,220,150', a: 0.25 }, { x: 300, y: 560, r: 300, k: 1, c: '240,190,80', a: 0.3 }, { x: 1620, y: 560, r: 300, k: 1, c: '240,190,80', a: 0.3 }] });
    L.vignette(c, 0.55, 960, 600, 640, 1260);
  }
  // un gobelet de laiton, renversé (220 x 200) : un œil gravé, une corne pour anse
  function gobelet(c, r) {
    K.shape(c, r, [[40, 190], [62, 30], [158, 30], [180, 190]], L.BRASS, 5.5);
    K.blob(c, r, 110, 30, 48, 12, '#e8c260', 4); K.line(c, r, [[40, 186], [180, 186]], 7, '#a8822a', 0.5);
    K.almond(c, r, 110, 110, 28, 16, RED, 0, 1);
    K.line(c, r, [[74, 60], [66, 160]], 4, 'rgba(255,240,200,0.6)', 1);
  }
  function dentOr(c, r) { Fo.dent(c, r, 40, 50, 1); c.save(); c.globalCompositeOperation = 'source-atop'; c.fillStyle = 'rgba(217,165,49,0.75)'; c.fillRect(0, 0, 80, 100); c.restore(); }
  // la main du Diable, paume en bas (260 x 220) : poil noir, griffes d'os, une manche verte
  function mainDiable(c, r) {
    K.shape(c, r, [[0, 70], [80, 50], [90, 160], [0, 170]], GREEN, 5); K.line(c, r, [[78, 52], [86, 162]], 6, YELLOW, 1);
    K.blob(c, r, 140, 110, 62, 52, FUR, 5);
    for (let i = 0; i < 4; i++) { const fy = 76 + i * 22; K.limb(c, r, [[180, fy], [222, fy - 4 + i * 3], [240, fy + 6 + i * 4]], 16, FUR); K.shape(c, r, [[240, fy + 2 + i * 4], [258, fy + 12 + i * 4], [238, fy + 14 + i * 4]], OS, 2.5); }
    for (let i = 0; i < 8; i++) K.line(c, r, [[110 + r() * 60, 80 + r() * 60], [118 + r() * 60, 86 + r() * 60]], 2, FUR2, 1);
  }

  // ================================================================== 8 · LA ROUE DES SUPPLICES (une grande roue peinte dans la salle de bal)
  const ROUE = { cx: 960, cy: 540, r: 400, n: 12, gold: 0 };
  function roue_(c, r) {
    papier(c);
    Fo.murHotel(c, r, 6300, 900, 990, { base: '#6a1f2a', stripe: '#561822', frise: 40 });
    lampe(c, 6301, 260, 300); lampe(c, 6302, 1660, 300);
    // le pied de la roue : deux montants de bois, des boulons de laiton
    [-1, 1].forEach(sd => K.shape(c, r, [[960 + sd * 60, 560], [960 + sd * 330, 1000], [960 + sd * 290, 1000], [960 + sd * 30, 600]], L.WOOD, 5));
    box(c, r, 640, 980, 1280, 1010, L.WOOD, 4);
    P.ombre(c, 960, 1000, 500, 40, 0.5);
    // des rideaux de part et d'autre
    P.rideau(c, r, 0, 300, 0, 1000, { c0: '#8a2428', c1: '#3a0f18', plis: 4, drape: 0.25 }); c.save(); c.translate(1920, 0); c.scale(-1, 1); P.rideau(c, r, 0, 300, 0, 1000, { c0: '#8a2428', c1: '#3a0f18', plis: 4, drape: 0.25 }); c.restore();
    P.lumiere(c, { ombre: '#200f1c', force: 0.6, haut: 0.3, feux: [{ x: 960, y: 540, r: 700, k: 1, c: '255,220,150', a: 0.16 }, { x: 260, y: 290, r: 380, k: 1, c: '240,190,80', a: 0.3 }, { x: 1660, y: 290, r: 380, k: 1, c: '240,190,80', a: 0.3 }] });
    L.vignette(c, 0.5, 960, 540, 680, 1280);
  }
  // la roue elle-même (820 x 820), dessinée à part : elle tourne. Douze cases ; la case 0 (en haut au départ) est d'or.
  const SUPPLICES = ['or', 'fourche', 'clou', 'chaudron', 'plume', 'cloche', 'os', 'oeil', 'chaine', 'ciseaux', 'flamme', 'pique'];
  function roue(c, r) {
    const cx = 410, cy = 410, R = 392, n = 12;
    K.blob(c, r, cx, cy, R + 14, R + 14, L.WOOD, 7);
    for (let i = 0; i < n; i++) {
      const a0 = (i - 0.5) / n * TAU - Math.PI / 2, a1 = (i + 0.5) / n * TAU - Math.PI / 2, col = i === 0 ? YELLOW : i % 2 ? RED : OS;
      c.save(); c.beginPath(); c.moveTo(cx, cy); c.arc(cx, cy, R, a0, a1); c.closePath(); c.fillStyle = col; c.fill(); c.lineWidth = 5; c.strokeStyle = INK; c.stroke(); c.restore();
      const am = i / n * TAU - Math.PI / 2, ix = cx + Math.cos(am) * R * 0.7, iy = cy + Math.sin(am) * R * 0.7, ink = i % 2 && i ? OS : INK;
      c.save(); c.translate(ix, iy); c.rotate(am + Math.PI / 2);
      const k = SUPPLICES[i];
      if (k === 'or') { Fo.dent(c, r, 0, 0, 0.9); c.restore(); continue; }
      if (k === 'fourche') { K.line(c, r, [[0, 40], [0, -30]], 6, ink, 1); [-16, 0, 16].forEach(x => K.line(c, r, [[x, -20], [x, -46]], 5, ink, 1)); K.line(c, r, [[-16, -20], [16, -20]], 5, ink, 1); }
      else if (k === 'clou') { K.line(c, r, [[0, 40], [0, -30]], 7, ink, 1); K.line(c, r, [[-16, -32], [16, -32]], 8, ink, 1); }
      else if (k === 'chaudron') { K.blob(c, r, 0, 10, 34, 26, ink, 3); K.line(c, r, [[-30, -12], [30, -12]], 6, ink, 1); }
      else if (k === 'plume') { K.shape(c, r, [[0, 40], [-14, 0], [0, -44], [14, 0]], ink, 3); }
      else if (k === 'cloche') { K.shape(c, r, [[-28, 26], [-20, -16], [0, -34], [20, -16], [28, 26]], ink, 3); K.blob(c, r, 0, 32, 7, 7, ink, 0); }
      else if (k === 'os') { K.line(c, r, [[-26, 26], [26, -26]], 10, ink, 1); [[-26, 26], [26, -26]].forEach(q => K.blob(c, r, q[0], q[1], 10, 10, ink, 0)); }
      else if (k === 'oeil') { K.almond(c, r, 0, 0, 30, 18, RED, 0, 1); }
      else if (k === 'chaine') { for (let j = 0; j < 3; j++) K.ring(c, r, 0, -30 + j * 28, 12, 16, 6, 10, ink, 2.5); }
      else if (k === 'ciseaux') { K.line(c, r, [[-20, -36], [16, 30]], 6, ink, 1); K.line(c, r, [[20, -36], [-16, 30]], 6, ink, 1); K.ring(c, r, -18, 32, 10, 10, 5, 5, ink, 2); K.ring(c, r, 18, 32, 10, 10, 5, 5, ink, 2); }
      else if (k === 'flamme') { K.shape(c, r, [[-22, 34], [-24, -2], [0, -44], [10, -10], [24, 0], [22, 34]], BRAISE, 3); }
      else { K.shape(c, r, [[0, -40], [24, 0], [0, 40], [-24, 0]], ink, 3); }
      c.restore();
    }
    for (let i = 0; i < n; i++) { const a = (i + 0.5) / n * TAU - Math.PI / 2; K.blob(c, r, cx + Math.cos(a) * (R + 2), cy + Math.sin(a) * (R + 2), 9, 9, L.BRASS, 2.5); }
    K.blob(c, r, cx, cy, 70, 70, FUR, 6); K.almond(c, r, cx, cy, 40, 24, RED, 0, 1);
  }
  // la flèche, en haut (120 x 160) : une langue de laiton, une plume
  function roueFleche(c, r) { K.shape(c, r, [[30, 0], [90, 0], [86, 70], [60, 152], [34, 70]], L.BRASS, 5); K.almond(c, r, 60, 40, 18, 11, RED, 0, 1); }

  // ================================================================== 9 · LE MARTEAU DU BOURREAU (la tour de force ; la cloche est une tête de bouc)
  const MART = { x: 1040, y0: 840, y1: 170, bell: 120, dial: [500, 740, 170] };
  function marteau(c, r) {
    papier(c);
    Fo.murHotel(c, r, 6400, 860, 950, { base: '#3a4a2e', stripe: '#2f3d25', frise: 40 });
    lampe(c, 6401, 300, 260); lampe(c, 6402, 1700, 260);
    // la tour : un long mât gradué, rouge et crème, le rail du palet au milieu
    const x = MART.x; box(c, r, x - 70, 150, x + 70, 880, L.WOOD, 6);
    for (let i = 0; i < 10; i++) { const y0 = 170 + i * 68; box(c, r, x - 56, y0, x + 56, y0 + 68, i % 2 ? OS : RED, 3); L.txt(c, ['DIEU', 'SAINT', 'ANGE', 'HÉROS', 'COSTAUD', 'MOYEN', 'MOU', 'LARVE', 'MOUCHE', 'RIEN'][i], x, y0 + 34, 17, { font: L.TITLE, spacing: 1, color: i % 2 ? INK : OS }); }
    K.line(c, r, [[x, 160], [x, 860]], 8, INK, 0.5); K.line(c, r, [[x, 160], [x, 860]], 4, '#8a8290', 0.5);
    // la cloche : une tête de bouc de laiton, au sommet
    K.blob(c, r, x, 110, 66, 54, L.BRASS, 6); [-1, 1].forEach(sd => K.shape(c, r, [[x + sd * 30, 70], [x + sd * 80, 6], [x + sd * 56, 76]], OS, 4.5)); K.almond(c, r, x - 22, 104, 12, 8, RED, 0, 1); K.almond(c, r, x + 22, 104, 12, 8, RED, 0, 1);
    // le socle et la cible du marteau
    box(c, r, x - 160, 860, x + 160, 960, L.WOOD, 5); K.blob(c, r, x, 870, 70, 22, RED, 4); K.blob(c, r, x, 870, 30, 10, OS, 3);
    // le cadran de la force, sur un pied, à gauche
    const [dx, dy, dr] = MART.dial;
    K.limb(c, r, [[dx, dy + 40], [dx, 1000]], 18, L.WOOD);
    c.save(); c.beginPath(); c.arc(dx, dy, dr, Math.PI, 0); c.closePath(); c.fillStyle = OS; c.fill(); c.lineWidth = 6; c.strokeStyle = INK; c.stroke(); c.restore();
    for (let i = 0; i <= 10; i++) { const a = Math.PI + i / 10 * Math.PI, col = i >= 9 ? RED : INK; K.line(c, r, [[dx + Math.cos(a) * dr * 0.78, dy + Math.sin(a) * dr * 0.78], [dx + Math.cos(a) * dr * 0.94, dy + Math.sin(a) * dr * 0.94]], i >= 9 ? 7 : 4, col, 0.5); }
    c.save(); c.beginPath(); c.arc(dx, dy, dr * 0.94, Math.PI * 1.88, Math.PI * 2); c.lineWidth = 16; c.strokeStyle = RED; c.stroke(); c.restore();
    box(c, r, dx - dr - 10, dy, dx + dr + 10, dy + 30, L.BRASS, 4);
    P.lumiere(c, { ombre: '#16201a', force: 0.6, haut: 0.25, feux: [{ x: 300, y: 250, r: 400, k: 1, c: '240,190,80', a: 0.3 }, { x: 1700, y: 250, r: 400, k: 1, c: '240,190,80', a: 0.3 }, { x: x, y: 500, r: 700, sy: 1.1, k: 0.8, c: '255,220,150', a: 0.12 }] });
    L.vignette(c, 0.5, 960, 540, 680, 1280);
  }
  function palet(c, r) { K.blob(c, r, 55, 35, 50, 28, '#8a8290', 5); K.blob(c, r, 55, 30, 34, 14, '#c9c3cf', 3); K.almond(c, r, 55, 30, 14, 8, RED, 0, 1); }
  function aiguille(c, r) { K.shape(c, r, [[20, 200], [12, 30], [20, 0], [28, 30]], RED, 3.5); K.blob(c, r, 20, 196, 14, 14, INK, 0); }

  // ================================================================== 10 · L'ASCENSEUR (la cabine de laiton ; neuf boutons, le Diable a choisi l'ordre)
  const ASC = { x: [800, 960, 1120], y: [420, 580, 740], s: 120, labels: ['S', '0', '1', '2', '3', '4', '5', '6', '145'] };
  function ascenseur(c, r) {
    papier(c);
    // la cabine : des panneaux de laque rouge à losange d'or, une main courante de laiton, un damier au sol (24 décembre : tout était brun et noir)
    box(c, r, -10, -10, 1930, 1090, '#6e2a24', 0);
    for (let i = 0; i < 6; i++) { const x0 = i * 330 - 30, mx = x0 + 165; box(c, r, x0 + 16, 60, x0 + 314, 860, '#b8432f', 5); box(c, r, x0 + 40, 90, x0 + 290, 830, null, 2.5); K.shape(c, r, [[mx, 250], [mx + 84, 460], [mx, 670], [mx - 84, 460]], '#a23626', 3); K.shape(c, r, [[mx, 400], [mx + 26, 460], [mx, 520], [mx - 26, 460]], LAITON, 3); }
    box(c, r, -10, 860, 1930, 960, '#3f5f8f', 0);
    for (let j = 0; j < 2; j++) for (let i = -10; i < 11; i++) { const Y = [960, 1008, 1090], q = (k, y) => 960 + k * lerp(130, 190, (y - 960) / 130); K.shape(c, r, [[q(i, Y[j]), Y[j]], [q(i + 1, Y[j]), Y[j]], [q(i + 1, Y[j + 1]), Y[j + 1]], [q(i, Y[j + 1]), Y[j + 1]]], (i + j) & 1 ? '#efe2c6' : '#2c2430', 2.5); }
    K.line(c, r, [[-10, 960], [1930, 960]], 5, INK, 1);
    K.line(c, r, [[-10, 860], [1930, 860]], 14, INK, 1); K.line(c, r, [[-10, 858], [1930, 858]], 8, L.BRASS, 1);
    // en haut, l'aiguille des étages sur son demi-cercle
    c.save(); c.beginPath(); c.arc(960, 210, 200, Math.PI, 0); c.closePath(); c.fillStyle = L.BRASS; c.fill(); c.lineWidth = 6; c.strokeStyle = INK; c.stroke(); c.restore();
    ASC.labels.forEach((l, i) => { const a = Math.PI + (i + 0.5) / 9 * Math.PI; L.txt(c, l, 960 + Math.cos(a) * 160, 210 + Math.sin(a) * 160, l.length > 1 ? 20 : 26, { font: L.TITLE }); });
    // la plaque des boutons
    box(c, r, 670, 300, 1250, 860, 'rgba(20,12,18,0.5)', 0); box(c, r, 660, 290, 1240, 850, L.BRASS, 6); box(c, r, 690, 320, 1210, 820, '#e8c260', 3);
    for (let j = 0; j < 3; j++) for (let i = 0; i < 3; i++) { const x = ASC.x[i], y = ASC.y[j]; K.blob(c, r, x, y, 62, 62, '#a8822a', 4); L.txt(c, ASC.labels[j * 3 + i], x - 66, y - 50, 24, { font: L.TITLE, color: INK }); }
    L.txt(c, 'ON NE DESCEND PAS', 960, 836, 15, { font: L.TITLE, spacing: 3 });
    // le plafonnier, un œil de verre dépoli
    K.blob(c, r, 960, 30, 140, 40, '#efe2c6', 4); K.almond(c, r, 960, 30, 40, 18, RED, 0, 1);
    P.lumiere(c, { ombre: '#1d120e', force: 0.55, haut: 0.1, bas: 0.4, feux: [{ x: 960, y: 40, r: 900, sy: 0.8, k: 1, c: '255,220,150', a: 0.2 }, { x: 960, y: 570, r: 500, k: 0.6 }] });
    L.vignette(c, 0.55, 960, 540, 640, 1240);
  }
  function bouton(c, r, on) { K.blob(c, r, 60, 60, 52, 52, on ? YELLOW : '#8a6a2a', 5); K.blob(c, r, 60, 60, 36, 36, on ? '#fff0b0' : '#6b5020', 3); if (on) K.almond(c, r, 60, 60, 20, 12, RED, 0, 1); }

  // ================================================================== 11 · L'ANNIVERSAIRE DU DIABLE (un gâteau d'ange, des bougies qui fondent)
  const BOUG = { pts: [[700, 600], [800, 580], [900, 570], [1020, 570], [1120, 580], [1220, 600], [760, 690], [880, 700], [1040, 700], [1160, 690]], cake: [960, 760] };
  function bougies(c, r) {
    papier(c);
    Fo.murHotel(c, r, 6500, 640, 720, { base: '#b8432f', stripe: '#9c3427', frise: 40 });
    L.plaque(c, 6501, 960, 210, 680, 74, 'JOYEUX ANNIVERSAIRE', { size: 30, spacing: 4, sub: '666 ans', subSize: 20 });
    Fo.guirlande(c, r, -20, 60, 640, 64, 40, 12); Fo.guirlande(c, r, 640, 64, 1280, 64, 36, 12); Fo.guirlande(c, r, 1280, 64, 1940, 60, 40, 12);
    // la table du banquet : une nappe blanche, des assiettes vides
    K.shape(c, r, [[-20, 760], [1940, 760], [1940, 1090], [-20, 1090]], '#efe7d2', 5);
    for (let i = 0; i < 14; i++) K.line(c, r, [[i * 150, 760], [i * 150 + 20, 1090]], 2, 'rgba(0,0,0,0.08)', 1);
    [[220, 880], [1700, 880]].forEach(q => { K.blob(c, r, q[0], q[1], 120, 40, OS, 4); K.blob(c, r, q[0], q[1], 80, 26, '#e2d6b6', 2); });
    // le gâteau d'ange : trois étages blancs, une frise d'yeux, du glaçage qui coule rouge
    const [cx, cy] = BOUG.cake; P.ombre(c, cx, 960, 420, 40, 0.5);
    K.blob(c, r, cx, 940, 420, 50, L.BRASS, 5);
    box(c, r, cx - 380, 720, cx + 380, 930, '#f6f0de', 6); K.blob(c, r, cx, 720, 380, 50, '#fffaf0', 5);
    box(c, r, cx - 290, 620, cx + 290, 720, '#f6f0de', 5); K.blob(c, r, cx, 620, 290, 40, '#fffaf0', 4);
    for (let i = 0; i < 9; i++) K.almond(c, K.rnd(6510 + i), cx - 320 + i * 80, 830, 16, 10, RED, 0, 1);
    for (let i = 0; i < 12; i++) { const x = cx - 360 + i * 66; K.shape(c, r, [[x, 722], [x + 30, 722], [x + 22, 750 + (i * 17 % 30)], [x + 12, 760 + (i * 23 % 26)], [x + 6, 744]], RED, 2.5); }
    // le bas des bougies (le jeu pose les bougies et leur flamme)
    BOUG.pts.forEach(q => K.blob(c, r, q[0], q[1] + 4, 20, 7, '#e8dcc0', 2.5));
    lampe(c, 6520, 200, 300); lampe(c, 6521, 1720, 300);
    P.lumiere(c, { ombre: '#24121e', force: 0.62, haut: 0.3, feux: [{ x: 200, y: 290, r: 380, k: 1, c: '240,190,80', a: 0.3 }, { x: 1720, y: 290, r: 380, k: 1, c: '240,190,80', a: 0.3 }, { x: cx, y: 600, r: 600, k: 0.9, c: '255,200,120', a: 0.2 }] });
    L.vignette(c, 0.5, 960, 560, 680, 1280);
  }
  // une bougie torsadée (60 x 220 ; la mèche en haut) et sa flamme (60 x 90)
  function bougie(c, r) { box(c, r, 16, 20, 44, 216, '#efe7d2', 4); for (let i = 0; i < 9; i++) K.line(c, r, [[16, 30 + i * 22], [44, 44 + i * 22]], 4, RED, 0.5); K.line(c, r, [[30, 20], [30, 4]], 4, INK, 0.5); }
  function flamme(c, r) { K.shape(c, r, [[30, 88], [10, 60], [14, 36], [30, 2], [42, 32], [50, 60]], YELLOW, 3.5); K.shape(c, r, [[30, 82], [20, 64], [30, 40], [40, 64]], '#fff3c4', 0); }
  function souffle(c, r) { for (let i = 0; i < 5; i++) K.blob(c, r, 30 + i * 26, 60 + Math.sin(i) * 14, 22 - i * 2, 18 - i * 2, 'rgba(240,240,235,0.85)', 2.5); }

  // ================================================================== 12 · LA COURSE DES ESCARGOTS (le long du couloir, deux couloirs de moquette)
  const ESC = { x0: 220, x1: 1680, y: [600, 860] };
  function escargots(c, r) {
    papier(c);
    Fo.murHotel(c, r, 6600, 470, 540, { base: '#b8432f', stripe: '#9c3427', frise: 40 });
    // des portes de chambres, tout le long
    [180, 620, 1060, 1500].forEach((x, i) => { L.door(c, 6610 + i, x, 150, 200, 320, 140 + i, {}); });
    for (let i = 0; i < 5; i++) lampe(c, 6620 + i, 400 + i * 440 - 220, 200, 1);
    // le sol : deux allées de moquette, une ligne d'arrivée à damier
    L.carpet(c, 6630, { vpx: 960, vpy: 220, yNear: 1080, yFar: 540, x0: 0, x1: 1920, a: 92, b: 0.074 });
    c.save(); c.fillStyle = 'rgba(29,26,35,0.3)'; c.fillRect(0, 540, 1920, 540); c.restore();
    ESC.y.forEach(y => { K.line(c, r, [[0, y + 50], [1920, y + 50]], 6, L.BRASS, 1); K.line(c, r, [[0, y - 70], [1920, y - 70]], 3, 'rgba(217,165,49,0.6)', 1); });
    for (let j = 0; j < 12; j++) for (let i = 0; i < 2; i++) box(c, r, ESC.x1 + 40 + i * 24, 520 + j * 40, ESC.x1 + 64 + i * 24, 560 + j * 40, (i + j) % 2 ? OS : INK, 1.5);
    L.plaque(c, 6640, ESC.x1 + 64, 470, 200, 56, 'ARRIVÉE', { size: 22 });
    L.plaque(c, 6641, ESC.x0 - 40, 470, 200, 56, 'DÉPART', { size: 22 });
    P.lumiere(c, { ombre: '#24121e', force: 0.55, haut: 0.25, feux: [{ x: 960, y: 700, r: 1200, sy: 0.4, k: 0.8, c: '255,220,150', a: 0.1 }] });
    L.vignette(c, 0.45, 960, 560, 720, 1300);
  }
  // un escargot de course (280 x 200) : la coquille à la couleur du coureur, deux yeux au bout des cornes, un dossard
  function escargot(c, r, col, devil) {
    K.shape(c, r, [[20, 180], [40, 140], [190, 140], [250, 120], [272, 150], [250, 186], [30, 190]], devil ? FUR : FLESH, 4.5);
    K.blob(c, r, 120, 92, 82, 76, col, 5); for (let i = 0; i < 3; i++) K.ring(c, r, 120 - i * 6, 92 + i * 4, 60 - i * 18, 54 - i * 16, 52 - i * 18, 46 - i * 16, devil ? FUR2 : 'rgba(0,0,0,0.25)', 0);
    [[228, 30], [256, 40]].forEach(q => { K.line(c, r, [[240, 130], q], 5, INK, 1); K.blob(c, r, q[0], q[1], 9, 9, devil ? RED : OS, 3); });
    if (devil) [-1, 1].forEach(sd => K.shape(c, r, [[110 + sd * 26, 30], [110 + sd * 46, -0], [110 + sd * 40, 36]], OS, 3));
  }

  // ================================================================== 13 · LES BALLONS D'ANGES (ils montent ; on vise devant)
  function ballons(c, r) {
    papier(c);
    Fo.murHotel(c, r, 6700, 860, 950, { base: '#2d4a6a', stripe: '#253e5a', frise: 40 });
    // un grand tableau de liège clouté où les ballons s'envolent, des fléchettes déjà plantées
    box(c, r, 230, 150, 1690, 860, L.WOOD, 7); box(c, r, 260, 180, 1660, 830, '#b08a5a', 4);
    for (let i = 0; i < 160; i++) K.blob(c, r, 270 + r() * 1380, 190 + r() * 630, 2 + r() * 3, 2 + r() * 3, 'rgba(60,40,20,0.35)', 0);
    for (let i = 0; i < 8; i++) { const x = 300 + r() * 1300, y = 220 + r() * 560; K.line(c, r, [[x, y], [x + 26, y + 20]], 5, L.BRASS, 1); K.shape(c, r, [[x + 26, y + 20], [x + 46, y + 22], [x + 34, y + 38]], RED, 2); }
    L.plaque(c, 6701, 960, 110, 520, 64, 'VISE DEVANT', { size: 28, spacing: 4 });
    comptoir(c, r, 900);
    lampe(c, 6702, 130, 300); lampe(c, 6703, 1790, 300);
    P.lumiere(c, { ombre: '#16202e', force: 0.58, haut: 0.3, feux: [{ x: 130, y: 290, r: 420, k: 1, c: '240,190,80', a: 0.3 }, { x: 1790, y: 290, r: 420, k: 1, c: '240,190,80', a: 0.3 }, { x: 960, y: 500, r: 950, sy: 0.55, k: 0.9, c: '255,220,150', a: 0.1 }] });
    L.vignette(c, 0.5, 960, 540, 700, 1280);
  }
  // un ballon (160 x 260) : un visage d'ange qui sourit trop, une ficelle
  function ballon(c, r, col, gold) {
    K.line(c, r, [[80, 170], [72, 210], [88, 236], [78, 258]], 2.5, INK, 1.5);
    K.blob(c, r, 80, 86, 66, 80, gold ? YELLOW : col, 5); K.shape(c, r, [[70, 164], [90, 164], [80, 178]], gold ? YELLOW : col, 3);
    K.almond(c, r, 58, 76, 13, 8, INK, 0, 1); K.almond(c, r, 102, 76, 13, 8, INK, 0, 1);
    K.line(c, r, [[50, 110], [80, 126], [110, 110]], 4, INK, 1);
    K.ring(c, r, 80, 4, 34, 8, 28, 5, LAITON, 2.5);
    K.blob(c, r, 50, 50, 12, 18, 'rgba(255,255,255,0.45)', 0);
  }
  function flechette(c, r) { K.line(c, r, [[30, 0], [30, 120]], 6, L.BRASS, 0.5); K.shape(c, r, [[30, 0], [24, 22], [36, 22]], '#8a8290', 2); K.shape(c, r, [[30, 120], [6, 176], [30, 160], [54, 176]], RED, 3); }

  // ================================================================== 14 · LE ROOM-SERVICE (le couloir ; on porte un plateau de flûtes au Diable)
  function plateau(c, r) {
    L.corridor(c, 6800, 0, -140, 1920, 1080);
    c.save(); c.globalCompositeOperation = 'soft-light'; c.fillStyle = 'rgba(255,205,120,0.85)'; c.fillRect(0, 0, 1920, 1080); c.restore(); // les murs prennent la lumière chaude des lampes
    // au bout, la porte 145 entrouverte, une lueur rouge
    L.glow(c, 960, 470, 180, 0.4, '220,60,40');
    P.lumiere(c, { ombre: '#1a1018', force: 0.5, feux: [{ x: 960, y: 60, r: 700, sy: 0.6, k: 0.8, c: '240,190,80', a: 0.18 }, { x: 960, y: 470, r: 260, k: 0.8, c: '220,60,40', a: 0.3 }] });
    P.vignette(c, 0.5, 960, 500, 520, 1150, '0,0,0');
  }
  function plateauPiece(c, r) { K.blob(c, r, 190, 40, 184, 30, L.BRASS, 5); K.blob(c, r, 190, 34, 160, 20, '#e8c260', 3); }
  function verre(c, r) { K.shape(c, r, [[16, 0], [54, 0], [46, 70], [24, 70]], 'rgba(220,235,235,0.7)', 3.5); K.shape(c, r, [[20, 20], [50, 20], [46, 66], [24, 66]], '#e8c260', 0); K.line(c, r, [[35, 70], [35, 108]], 11, INK, 0.5); K.line(c, r, [[35, 72], [35, 107]], 5, '#dcebeb', 0.5); K.blob(c, r, 35, 112, 20, 6, 'rgba(220,235,235,0.8)', 3); }

  // ================================================================== 15 · LE GRAND HUIT (dans le puits de l'ascenseur ; des mains d'anges pendent)
  const HUIT = { vx: 960, vy: 400, lanes: [560, 960, 1360] };
  function grandhuit(c, r) {
    // le puits en affiche (24 décembre : il était tout noir) : des étages en aplats, du prune au vermillon, une ampoule à chaque coin
    c.fillStyle = '#3b2550'; c.fillRect(0, 0, 1920, 1080);
    const ETAGES = ['#3b2550', '#54306a', '#7a3560', '#a63d48', '#c9502f', '#e0862f', '#f0bd4a'];
    ETAGES.forEach((col, i) => { const t = Math.pow(1 - i / 6.6, 1.5), hw = lerp(70, 1130, t), hh = lerp(48, 790, t); box(c, r, 960 - hw, 400 - hh, 960 + hw, 400 + hh * 1.05, col, i ? 5 : 0);
      if (i) [[-1, -1], [1, -1], [-1, 1.05], [1, 1.05]].forEach(q => { const s = 5 + 13 * t; K.blob(c, r, 960 + q[0] * hw * 0.93, 400 + q[1] * hh * 0.9, s, s, '#ffe9a0', 3); }); });
    for (let i = 0; i < 12; i++) { const t = Math.pow(i / 11, 1.6), hw = lerp(60, 1100, t), hh = lerp(40, 760, t); c.save(); c.strokeStyle = 'rgba(21,19,26,0.16)'; c.lineWidth = 1.5 + t * 3; c.strokeRect(960 - hw, 400 - hh, hw * 2, hh * 2.05); c.restore(); }
    // les rails, la traverse, en fuite
    for (let i = 0; i < 16; i++) { const t = Math.pow(i / 15, 2), y = lerp(410, 1080, t), hw = lerp(16, 820, t); K.line(c, r, [[960 - hw, y], [960 + hw, y]], 2 + t * 18, '#2a1c26', 1); }
    [-1, 1].forEach(sd => { K.line(c, r, [[960 + sd * 12, 404], [960 + sd * 800, 1080]], 14, INK, 1); K.line(c, r, [[960 + sd * 12, 404], [960 + sd * 800, 1080]], 7, '#cfc6d2', 1); });
    K.almond(c, r, 960, 380, 26, 15, RED, 0, 1); L.glow(c, 960, 380, 160, 0.5, '220,60,40');
    P.lumiere(c, { ombre: '#0b0710', force: 0.7, feux: [{ x: 960, y: 390, r: 400, k: 0.9, c: '200,40,40', a: 0.4 }, { x: 960, y: 1080, r: 900, sy: 0.4, k: 0.5 }] });
    P.vignette(c, 0.7, 960, 480, 480, 1150, '0,0,0');
  }
  // une main d'ange qui pend du haut, le bras dans le noir (420 x 520 ; le bout des doigts en bas)
  function mainAnge(c, r) {
    K.limb(c, r, [[210, 0], [200, 200], [210, 300]], 90, '#e8dcc0');
    K.shape(c, r, [[130, 290], [290, 290], [300, 380], [330, 470], [300, 480], [276, 410], [268, 500], [240, 510], [236, 420], [214, 512], [186, 508], [190, 420], [160, 496], [132, 488], [150, 400], [110, 440], [96, 420]], '#efe2c6', 5);
    K.almond(c, r, 210, 340, 30, 18, RED, 0, 1);
    for (let i = 0; i < 3; i++) K.ring(c, r, 210, 60 + i * 70, 56, 10, 48, 5, LAITON, 2.5);
  }

  // ================================================================== 16 · LA DISEUSE (cartomancie : trouver les paires)
  const CARTES = { x: [600, 840, 1080, 1320], y: [290, 530, 770], w: 140, h: 215 };
  function cartes(c, r) {
    papier(c);
    Fo.murHotel(c, r, 7000, 960, 1040, { base: '#3a2a4a', stripe: '#2f223c', frise: 40 });
    P.rideau(c, r, 0, 420, 0, 1000, { c0: '#4a2a6a', c1: '#1a0a2a', plis: 5, drape: 0.3 }); c.save(); c.translate(1920, 0); c.scale(-1, 1); P.rideau(c, r, 0, 420, 0, 1000, { c0: '#4a2a6a', c1: '#1a0a2a', plis: 5, drape: 0.3 }); c.restore();
    // la table ronde, le tapis brodé d'étoiles
    K.blob(c, r, 960, 560, 560, 480, L.WOOD, 7); K.blob(c, r, 960, 556, 530, 452, '#2a1c3a', 5);
    for (let i = 0; i < 40; i++) { const a = r() * TAU, d = Math.sqrt(r()) * 420; const x = 960 + Math.cos(a) * d, y = 556 + Math.sin(a) * d * 0.85; K.line(c, r, [[x - 5, y], [x + 5, y]], 2, 'rgba(217,165,49,0.6)', 0.3); K.line(c, r, [[x, y - 5], [x, y + 5]], 2, 'rgba(217,165,49,0.6)', 0.3); }
    // la boule de cristal, à droite ; une bougie à gauche
    K.blob(c, r, 1590, 760, 90, 30, L.BRASS, 4); K.blob(c, r, 1590, 670, 100, 100, 'rgba(160,190,210,0.7)', 5); K.almond(c, r, 1590, 670, 30, 18, RED, 0, 1); L.glow(c, 1590, 670, 200, 0.3, '160,190,255');
    box(c, r, 316, 620, 344, 760, '#efe7d2', 3.5); K.shape(c, r, [[322, 620], [330, 580], [338, 620]], YELLOW, 2.5); L.glow(c, 330, 600, 200, 0.4);
    P.lumiere(c, { ombre: '#140c1e', force: 0.66, haut: 0.35, feux: [{ x: 960, y: 520, r: 760, sy: 0.8, k: 1, c: '255,220,150', a: 0.14 }, { x: 330, y: 600, r: 300, k: 1, c: '240,190,80', a: 0.3 }, { x: 1590, y: 670, r: 260, k: 0.8, c: '160,190,255', a: 0.25 }] });
    L.vignette(c, 0.55, 960, 540, 620, 1240);
  }
  // le dos des cartes (140 x 215) : le cadre double du jeu, un œil au milieu ; les six faces : des symboles du jeu
  function carteCadre(c, r, fill) { box(c, r, 4, 4, 136, 211, fill, 5); box(c, r, 14, 14, 126, 201, null, 2); }
  function carteDos(c, r) { carteCadre(c, r, RED); K.blob(c, r, 70, 108, 40, 40, OS, 3.5); K.almond(c, r, 70, 108, 28, 17, BLUE, 0, 1); for (let i = 0; i < 8; i++) { const a = i / 8 * TAU; K.line(c, r, [[70 + Math.cos(a) * 46, 108 + Math.sin(a) * 46], [70 + Math.cos(a) * 60, 108 + Math.sin(a) * 60]], 3, YELLOW, 0.5); } }
  const FACES = ['L\'ŒIL', 'LE FEZ', 'LA TERRE', 'LE LÉZARD', 'L\'AURÉOLE', 'LA CORNE'];
  function carteFace(c, r, k) {
    carteCadre(c, r, OS);
    const x = 70, y = 96;
    if (k === 0) K.almond(c, r, x, y, 40, 24, RED, 0, 1);
    else if (k === 1) { K.shape(c, r, [[x - 34, y + 30], [x - 26, y - 26], [x + 26, y - 26], [x + 34, y + 30]], RED, 4); K.line(c, r, [[x, y - 26], [x + 30, y - 44], [x + 34, y - 14]], 3, INK, 1); K.blob(c, r, x + 34, y - 10, 6, 8, YELLOW, 2); }
    else if (k === 2) { K.blob(c, r, x, y, 46, 14, BLUE, 4); K.blob(c, r, x, y - 4, 30, 6, GREEN, 0); K.line(c, r, [[x - 46, y + 4], [x - 50, y + 24]], 3, BLUE, 1); }
    else if (k === 3) { K.shape(c, r, [[x - 44, y + 20], [x - 10, y], [x + 20, y - 6], [x + 46, y - 16], [x + 30, y + 4], [x + 10, y + 14], [x - 20, y + 24]], GREEN, 4); K.blob(c, r, x + 38, y - 14, 4, 4, INK, 0); }
    else if (k === 4) { K.ring(c, r, x, y, 44, 16, 34, 9, YELLOW, 4); }
    else { K.shape(c, r, [[x - 14, y + 40], [x - 20, y + 10], [x - 6, y - 30], [x + 24, y - 50], [x + 10, y - 16], [x + 14, y + 40]], OS, 4); }
    L.txt(c, FACES[k], 70, 182, 13, { font: L.TITLE, spacing: 1, max: 110 });
  }

  // ================================================================== 17 · LA CHAMBRE 145 (sept erreurs entre deux photos de la chambre)
  // Les deux photos (900 x 620) : la même chambre ; la seconde a sept changements (ERREURS.pts, en coordonnées de la photo).
  const ERREURS = { a: [40, 210], b: [980, 210], w: 900, h: 620, pts: [[150, 110], [460, 70], [740, 160], [300, 330], [700, 400], [820, 460], [170, 520]], rad: 54 };
  function erreursDecor(c, r) {
    papier(c);
    Fo.murHotel(c, r, 7100, 900, 990, { base: '#6a1f2a', stripe: '#561822', frise: 40 });
    L.plaque(c, 7101, 960, 110, 640, 66, 'SEPT CHOSES ONT CHANGÉ', { size: 28, spacing: 3 });
    [ERREURS.a, ERREURS.b].forEach((q, i) => { const rr = K.rnd(7110 + i); box(c, rr, q[0] - 6, q[1] - 6, q[0] + ERREURS.w + 22, q[1] + ERREURS.h + 24, 'rgba(20,12,18,0.5)', 0); box(c, rr, q[0] - 18, q[1] - 18, q[0] + ERREURS.w + 18, q[1] + ERREURS.h + 18, L.BRASS, 6); });
    lampe(c, 7120, 960, 300, 1);
    P.lumiere(c, { ombre: '#200f1c', force: 0.5, haut: 0.3, feux: [{ x: 960, y: 520, r: 1100, sy: 0.6, k: 0.9, c: '255,220,150', a: 0.12 }] });
    L.vignette(c, 0.45, 960, 540, 720, 1300);
  }
  function chambre(c, r, diff) {
    const d = i => diff && i;
    c.fillStyle = '#b8432f'; c.fillRect(0, 0, 900, 620);
    L.wallpaper(c, 7130, 0, 0, 900, 420, { base: '#b8432f', baseA: 1, stripe: '#9c3427', stripeA: 0.95, lineA: 0.45, motif: L.BRASS, step: 80 });
    L.carpet(c, 7131, { vpx: 450, vpy: 200, yNear: 620, yFar: 420, x0: 0, x1: 900, a: 60, b: 0.08 });
    K.line(c, r, [[0, 420], [900, 420]], 5, INK, 1);
    // 0 : le cadre au mur (le portrait du Diable ; changé : il regarde à droite)
    box(c, r, 90, 40, 210, 180, L.BRASS, 4); box(c, r, 104, 54, 196, 166, '#e2d6b6', 3); K.blob(c, r, 150, 110, 26, 30, FUR, 3); [-1, 1].forEach(sd => K.shape(c, r, [[150 + sd * 10, 86], [150 + sd * 26, 58], [150 + sd * 20, 90]], OS, 2.5));
    K.blob(c, r, d(1) ? 158 : 142, 104, 4, 4, RED, 0); K.blob(c, r, d(1) ? 168 : 152, 104, 4, 4, RED, 0);
    // 1 : l'horloge (changée : treize heures)
    K.blob(c, r, 460, 70, 44, 44, OS, 4); K.line(c, r, [[460, 70], [460, 40]], 4, INK, 0.5); K.line(c, r, [[460, 70], d(1) ? [430, 86] : [486, 70]], 4, INK, 0.5); if (d(1)) L.txt(c, 'XIII', 460, 100, 12, { font: L.TITLE });
    // 2 : la lampe de chevet (changée : abat-jour vert)
    K.line(c, r, [[740, 270], [740, 180]], 6, INK, 0.5); K.shape(c, r, [[700, 180], [780, 180], [762, 130], [718, 130]], d(1) ? GREEN : YELLOW, 4); L.glow(c, 740, 160, 120, 0.3);
    // le lit
    box(c, r, 230, 300, 700, 470, '#efe7d2', 5); box(c, r, 230, 260, 700, 310, L.WOOD, 5); K.blob(c, r, 330, 300, 70, 26, OS, 3); K.blob(c, r, 600, 300, 70, 26, OS, 3);
    box(c, r, 230, 360, 700, 470, RED, 4);
    // 3 : l'oreiller de gauche (changé : un œil dessus)
    if (d(1)) K.almond(c, r, 300, 330, 18, 10, RED, 0, 1);
    // 4 : la couverture (changée : une queue qui dépasse)
    if (d(1)) { K.limb(c, r, [[640, 400], [700, 420], [740, 400]], 10, FUR); K.shape(c, r, [[740, 400], [770, 386], [756, 412]], FUR2, 2); }
    else K.line(c, r, [[560, 300], [640, 330]], 3, 'rgba(0,0,0,0.2)', 1);
    // 5 : la valise (changée : ouverte, pleine de dents)
    box(c, r, 770, 440, 880, 520, L.WOOD, 4); if (d(1)) { box(c, r, 770, 410, 880, 440, '#57403a', 3); for (let i = 0; i < 4; i++) Fo.dent(c, r, 790 + i * 26, 430, 0.22); }
    // 6 : la bouteille par terre (changée : renversée)
    c.save(); c.translate(170, 520); if (d(1)) c.rotate(Math.PI / 2); box(c, r, -14, -50, 14, 20, GREEN, 3.5); box(c, r, -6, -74, 6, -50, GREEN, 3); c.restore();
    P.lumiere(c, { ombre: '#2a1024', force: 0.35, feux: [{ x: 740, y: 160, r: 420, k: 1, c: '240,190,80', a: 0.25 }] });
  }
  function rond(c, r) { K.ring(c, r, 60, 60, 54, 54, 46, 46, RED, 3.5); }

  // ================================================================== 18 · LE LANCER DE CORNES (des têtes de bouc empaillées ; un cerceau sur une corne)
  const CORNES = { rows: [{ y: 360, s: 0.62, x: [640, 800, 960, 1120, 1280], pts: 15 }, { y: 520, s: 0.8, x: [600, 840, 1080, 1320], pts: 10 }, { y: 700, s: 1, x: [560, 960, 1360], pts: 5 }] };
  function teteBouc(c, r, x, y, s) {
    box(c, r, x - 70 * s, y + 40 * s, x + 70 * s, y + 140 * s, L.WOOD, 4 * s);
    K.shape(c, r, [[x - 40 * s, y - 10 * s], [x + 40 * s, y - 10 * s], [x + 30 * s, y + 70 * s], [x, y + 110 * s], [x - 30 * s, y + 70 * s]], FUR, 4.5 * s);
    K.almond(c, r, x - 20 * s, y + 20 * s, 12 * s, 7 * s, YELLOW, 0, 1); K.almond(c, r, x + 20 * s, y + 20 * s, 12 * s, 7 * s, YELLOW, 0, 1);
    K.shape(c, r, [[x - 12 * s, y - 14 * s], [x - 6 * s, y - 80 * s], [x + 6 * s, y - 80 * s], [x + 12 * s, y - 14 * s]], OS, 4 * s);   // la corne du milieu, droite : c'est elle qu'on vise
    [-1, 1].forEach(sd => K.shape(c, r, [[x + sd * 30 * s, y - 6 * s], [x + sd * 70 * s, y - 50 * s], [x + sd * 56 * s, y + 4 * s]], OS, 3.5 * s));
  }
  function cornes(c, r) {
    papier(c);
    Fo.murHotel(c, r, 7200, 860, 950, { base: '#3a4a2e', stripe: '#2f3d25', frise: 40 });
    L.plaque(c, 7201, 960, 110, 600, 64, 'UN CERCEAU SUR UNE CORNE', { size: 26, spacing: 3 });
    // trois gradins de bois, de plus en plus loin
    CORNES.rows.slice().reverse().forEach((row, k) => { const s = row.s; box(c, K.rnd(7210 + k), 420 - (1 - s) * 200, row.y + 120 * s, 1500 + (1 - s) * 200, row.y + 160 * s, L.WOOD, 4); });
    CORNES.rows.forEach((row, k) => row.x.forEach((x, i) => teteBouc(c, K.rnd(7220 + k * 10 + i), x, row.y, row.s)));
    CORNES.rows.forEach((row, k) => L.plaque(c, 7240 + k, 1600 + (1 - row.s) * 120, row.y + 40 * row.s, 130, 44, row.pts + ' PTS', { size: 20, spacing: 2 }));
    comptoir(c, r, 920);
    lampe(c, 7230, 220, 260); lampe(c, 7231, 1700, 260);
    P.lumiere(c, { ombre: '#16201a', force: 0.6, haut: 0.3, feux: [{ x: 220, y: 250, r: 400, k: 1, c: '240,190,80', a: 0.3 }, { x: 1700, y: 250, r: 400, k: 1, c: '240,190,80', a: 0.3 }, { x: 960, y: 520, r: 900, sy: 0.5, k: 0.9, c: '255,220,150', a: 0.12 }] });
    L.vignette(c, 0.5, 960, 540, 700, 1280);
  }
  function cerceau(c, r) { K.ring(c, r, 100, 40, 92, 32, 76, 22, RED, 4.5); for (let i = 0; i < 10; i++) { const a = i / 10 * TAU; K.line(c, r, [[100 + Math.cos(a) * 80, 40 + Math.sin(a) * 26], [100 + Math.cos(a) * 90, 40 + Math.sin(a) * 30]], 3, OS, 0.3); } }

  // ================================================================== 19 · LA PINCE (une machine à pince ; des lots derrière la vitre)
  const PINCE = { x0: 380, x1: 1540, rail: 190, floor: 830, chute: [400, 560] };
  function pince(c, r) {
    papier(c);
    Fo.murHotel(c, r, 7300, 900, 990, { base: '#b8432f', stripe: '#9c3427', frise: 40 });
    // la machine : un grand meuble de bois peint, une vitre, le fond capitonné
    box(c, r, 300, 60, 1620, 1010, L.WOOD, 7); box(c, r, 340, 120, 1580, 900, '#4a1f3d', 5);
    for (let j = 0; j < 7; j++) for (let i = 0; i < 12; i++) { const x = 380 + i * 100 + (j % 2) * 50, y = 160 + j * 110; K.blob(c, r, x, y, 4, 4, L.BRASS, 1); }
    box(c, r, 340, PINCE.rail - 14, 1580, PINCE.rail + 6, L.BRASS, 4);
    // le trou de sortie, à gauche, et la trappe en bas
    box(c, r, PINCE.chute[0], PINCE.floor - 40, PINCE.chute[1], 900, '#0d0a12', 4);
    K.line(c, r, [[PINCE.chute[1], PINCE.floor - 40], [PINCE.chute[1], 900]], 8, L.BRASS, 1);
    box(c, r, PINCE.chute[0], 920, PINCE.chute[1], 990, '#0d0a12', 4); L.txt(c, 'SORTIE', 480, 955, 18, { font: L.TITLE, color: OS });
    // le tas de lots au fond (le jeu pose les lots qu'on peut attraper par-dessus)
    K.shape(c, r, [[PINCE.chute[1], 900], [PINCE.chute[1] + 60, PINCE.floor], [1580, PINCE.floor - 30], [1580, 900]], '#2a1424', 4);
    // le fronton : une enseigne qui s'allume, des ampoules
    L.plaque(c, 7301, 960, 90, 600, 66, 'LA PINCE DU DIABLE', { size: 28, spacing: 3 });
    for (let i = 0; i < 20; i++) { const x = 340 + i * 65; K.blob(c, r, x, 40, 9, 9, i % 2 ? YELLOW : RED, 2); L.glow(c, x, 40, 40, 0.4); }
    // la vitre : un reflet
    c.save(); c.globalAlpha = 0.18; K.shape(c, r, [[420, 140], [560, 140], [380, 880], [340, 880]], '#ffffff', 0); K.shape(c, r, [[1400, 140], [1460, 140], [1300, 880], [1250, 880]], '#ffffff', 0); c.restore();
    P.lumiere(c, { ombre: '#200f1c', force: 0.55, haut: 0.3, feux: [{ x: 960, y: 200, r: 900, sy: 0.6, k: 1, c: '255,220,150', a: 0.18 }] });
    L.vignette(c, 0.5, 960, 540, 700, 1280);
  }
  function pinceTete(c, r, ferme) {
    box(c, r, 90, 0, 130, 70, L.BRASS, 4); K.blob(c, r, 110, 80, 50, 26, L.BRASS, 5);
    const sp = ferme ? 18 : 70;
    [-1, 1].forEach(sd => K.limb(c, r, [[110 + sd * 30, 96], [110 + sd * (sp + 30), 170], [110 + sd * (ferme ? 12 : 50), 250]], 14, '#c9c3cf'));
  }
  const LOTS = ['ame', 'bocal', 'peluche', 'aureole', 'oeil'];
  const LOT_PTS = [20, 25, 40, 30, 15];
  function lot(c, r, k) {
    if (k === 0) { c.save(); c.translate(20, 25); ame(c, r, false); c.restore(); }
    else if (k === 1) { K.shape(c, r, [[50, 150], [44, 50], [60, 30], [120, 30], [136, 50], [130, 150]], 'rgba(190,220,225,0.6)', 4); box(c, r, 56, 18, 124, 34, L.BRASS, 3); for (let t = 0; t < 6; t++) Fo.dent(c, r, 66 + (t % 3) * 24, 130 - Math.floor(t / 3) * 30, 0.3); }
    else if (k === 2) { K.blob(c, r, 90, 110, 52, 46, FUR, 4.5); K.blob(c, r, 90, 56, 40, 36, FUR, 4.5); [-1, 1].forEach(sd => K.shape(c, r, [[90 + sd * 16, 28], [90 + sd * 40, -4], [90 + sd * 30, 34]], OS, 3)); K.blob(c, r, 76, 56, 6, 6, YELLOW, 0); K.blob(c, r, 104, 56, 6, 6, YELLOW, 0); K.shape(c, r, [[50, 110], [130, 110], [120, 150], [60, 150]], GREEN, 3.5); }
    else if (k === 3) { K.ring(c, r, 90, 90, 70, 26, 54, 16, YELLOW, 5); }
    else { K.blob(c, r, 90, 90, 56, 56, OS, 5); K.blob(c, r, 90, 90, 28, 28, BLUE, 3.5); K.blob(c, r, 90, 90, 12, 12, INK, 0); K.line(c, r, [[40, 120], [20, 150]], 4, RED, 1); }
  }


  // ---------------------------------------------------------------- la vitrine : le décor et ses pièces en place (aperçu du stand, derrière la porte de l'allée)
  const at = (c, x, y, s, rot, fn) => { c.save(); c.translate(x, y); if (rot) c.rotate(rot); c.scale(s, s); fn(); c.restore(); };
  function vitrine(c, id, seed) {
    const r = K.rnd(seed || 9000); DECORS[id](c, K.rnd(6000 + Object.keys(DECORS).indexOf(id) * 7));
    if (id === 'peche') { [[700, 720, 0], [1100, 800, 1], [1300, 700, 0], [860, 840, 0]].forEach(q => at(c, q[0] - 70, q[1] - 55, 1, 0, () => ame(c, r, q[2]))); at(c, 1360, 560, 1, 0, () => mainEau(c, r)); }
    else if (id === 'chamboule') CHAMB.cx.forEach(cx => { for (let row = 0; row < 3; row++) for (let i = 0; i < 3 - row; i++) at(c, cx - (3 - row) * 56 + i * 112, CHAMB.base - (row + 1) * CHAMB.h, 1, 0, () => tete(c, r)); });
    else if (id === 'bonneteau') { BONN.x.forEach(x => at(c, x - 110, BONN.y - 140, 1, 0, () => gobelet(c, r))); at(c, 1500, 380, 1, 0.4, () => mainDiable(c, r)); }
    else if (id === 'roue') { at(c, ROUE.cx - 410, ROUE.cy - 410, 1, 0, () => roue(c, r)); at(c, ROUE.cx - 60, ROUE.cy - 430, 1, 0, () => roueFleche(c, r)); }
    else if (id === 'marteau') { at(c, MART.x - 55, 600, 1, 0, () => palet(c, r)); at(c, MART.dial[0] - 20, MART.dial[1] - 200, 1, 0, () => aiguille(c, r)); }
    else if (id === 'ascenseur') { for (let j = 0; j < 3; j++) for (let i = 0; i < 3; i++) at(c, ASC.x[i] - 60, ASC.y[j] - 60, 1, 0, () => bouton(c, r, i === 1 && j === 0)); }
    else if (id === 'bougies') BOUG.pts.forEach((q, i) => { at(c, q[0] - 30, q[1] - 216, 1, 0, () => bougie(c, r)); if (i % 3) at(c, q[0] - 30, q[1] - 300, 1, 0, () => flamme(c, r)); });
    else if (id === 'escargots') { at(c, 700, ESC.y[0] - 170, 1, 0, () => escargot(c, r, K.RED, true)); at(c, 560, ESC.y[1] - 170, 1, 0, () => escargot(c, r, '#d9a531', false)); }
    else if (id === 'ballons') [[520, 300, '#c97a8a'], [820, 520, '#8ab0c9'], [1120, 260, null], [1400, 480, '#a9c98a'], [680, 640, '#e8dcc0']].forEach(q => at(c, q[0] - 80, q[1] - 130, 1, 0, () => ballon(c, r, q[2], !q[2])));
    else if (id === 'plateau') { at(c, 770, 780, 1, -0.06, () => { plateauPiece(c, r); [40, 110, 180, 250, 300].forEach(x => at(c, x, -96, 1, 0, () => verre(c, r))); }); at(c, 700, 20, 0.8, 0, () => mainAnge(c, r)); }
    else if (id === 'grandhuit') { at(c, HUIT.lanes[0] - 120, 60, 0.6, 0, () => mainAnge(c, r)); at(c, HUIT.lanes[2] - 160, 0, 0.8, 0, () => mainAnge(c, r)); }
    else if (id === 'cartes') CARTES.y.forEach((y, j) => CARTES.x.forEach((x, i) => at(c, x - 70, y - 107, 1, 0, () => (i + j) % 5 === 1 ? carteFace(c, r, (i + j) % 6) : carteDos(c, r))));
    else if (id === 'erreurs') { at(c, ERREURS.a[0], ERREURS.a[1], 1, 0, () => chambre(c, K.rnd(6260), false)); at(c, ERREURS.b[0], ERREURS.b[1], 1, 0, () => chambre(c, K.rnd(6260), true)); }
    else if (id === 'cornes') { at(c, 860, 690, 0.9, 0, () => cerceau(c, r)); }
    else if (id === 'pince') { [[700, 0], [900, 2], [1100, 3], [1300, 1], [1460, 4], [820, 1], [1200, 2]].forEach((q, i) => at(c, q[0] - 90, PINCE.floor - 170 - (i > 4 ? 90 : 0), 1, (i - 3) * 0.15, () => lot(c, r, q[1]))); K.line(c, r, [[1040, PINCE.rail], [1040, 380]], 5, INK, 0.3); at(c, 930, 370, 1, 0, () => pinceTete(c, r, false)); }
  }
  // ---------------------------------------------------------------- export
  const DECORS = { peche, chamboule, bonneteau, roue: roue_, marteau, ascenseur, bougies, escargots, ballons, plateau, grandhuit, cartes, erreurs: erreursDecor, cornes, pince };
  window.foire2 = {
    DECORS, vitrine, PECHE, CHAMB, BONN, ROUE, MART, ASC, BOUG, ESC, HUIT, CARTES, ERREURS, CORNES, PINCE, LOTS, LOT_PTS, FACES, SUPPLICES,
    ame, mainEau, hamecon, canne, tete, boule, gobelet, dentOr, mainDiable, roue, roueFleche, palet, aiguille, bouton, bougie, flamme, souffle,
    escargot, ballon, flechette, plateauPiece, verre, mainAnge, carteDos, carteFace, chambre, rond, cerceau, pinceTete, lot, teteBouc
  };
})();
