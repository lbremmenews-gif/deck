// Les événements en mini-jeux, lot 2 (demande de Loïc du 24 décembre 2026) : la Cassette Maudite, l'Effet Mandela, Zone 51. Suite de minijeux.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames2.cs. Règles : Rules/Flow/LiveGame2.cs. Les places en capitales sont recopiées dans le C#.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture, Fo = window.foire;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const OS = '#f3ead0', LAITON = '#d9a531', NUIT = '#17131f', TAU = Math.PI * 2;
  const lerp = (a, b, t) => a + (b - a) * t;
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  // un rectangle aux coins ronds, tremblé
  const rond = (c, r, x0, y0, x1, y1, q, fill, lw) => { const pts = []; [[x1 - q, y0 + q, -Math.PI / 2], [x1 - q, y1 - q, 0], [x0 + q, y1 - q, Math.PI / 2], [x0 + q, y0 + q, Math.PI]].forEach(k => { for (let i = 0; i <= 4; i++) { const a = k[2] + i / 4 * Math.PI / 2; pts.push([k[0] + Math.cos(a) * q, k[1] + Math.sin(a) * q]); } }); K.shape(c, r, pts, fill, lw); return pts; };

  // ================================================================== LA CASSETTE MAUDITE
  // la chambre 7 : le poste au milieu, le magnétoscope dessous, quatre cassettes sur l'étagère du meuble, le téléphone à droite
  const CASSETTE = { tele: [510, 100, 1410, 656], horloge: [1206, 744], cassettes: [593, 837, 1083, 1327], cy: 884, cw: 232, ch: 148, tel: [1536, 452, 340, 300] };
  function cassette(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    Fo.murHotel(c, r, 8101, 760, 900, { base: '#7a4a5c', stripe: '#6b3f52', frise: 92 });
    P.plancher(c, r, 894, 1080, 960, { c0: '#4c3322', c1: '#6d4a2c' });
    // la fenêtre : la nuit, la pluie, un arbre sec et une balançoire qui bouge toute seule
    box(c, r, 74, 150, 366, 640, L.WOOD, 7); box(c, r, 96, 172, 344, 618, '#24345a', 5);
    c.save(); c.beginPath(); c.rect(98, 174, 244, 442); c.clip(); P.ciel(c, 172, 618, [[0, '#1b2748'], [1, '#4a5f86']], 96, 344); P.lune(c, r, 286, 250, 30, { croissant: 0 });
    K.line(c, r, [[96, 560], [220, 540], [344, 566]], 5, INK, 3); K.shape(c, r, [[90, 562], [220, 542], [350, 568], [350, 630], [90, 630]], '#1a2233', 0);
    K.line(c, r, [[176, 560], [180, 440], [168, 360], [190, 300]], 13, INK, 3); [[176, 410, 118, 340], [172, 370, 236, 306], [186, 330, 150, 270], [178, 440, 262, 402], [262, 402, 300, 396]].forEach(b => K.line(c, r, [[b[0], b[1]], [(b[0] + b[2]) / 2 + 6, (b[1] + b[3]) / 2 + 5], [b[2], b[3]]], 6, INK, 3));
    K.line(c, r, [[268, 402], [252, 520]], 2.5, INK, 1); K.line(c, r, [[292, 398], [276, 526]], 2.5, INK, 1); K.line(c, r, [[246, 519], [282, 527]], 6, INK, 1);
    for (let i = 0; i < 60; i++) { const x = 96 + r() * 260, y = 172 + r() * 440; c.save(); c.globalAlpha = 0.3 + r() * 0.3; K.line(c, r, [[x, y], [x - 7, y + 26 + r() * 20]], 1.8, '#c5d6ee', 0.5); c.restore(); } c.restore();
    K.line(c, r, [[220, 172], [220, 618]], 9, L.WOOD, 1); K.line(c, r, [[96, 384], [344, 384]], 9, L.WOOD, 1);
    P.rideau(c, r, 22, 170, 128, 740, { c0: '#8d2c30', c1: '#4d1822' }); P.rideau(c, r, 420, 296, 128, 740, { c0: '#8d2c30', c1: '#4d1822' });
    box(c, r, 6, 112, 436, 134, LAITON, 5); [6, 436].forEach(x => K.blob(c, r, x, 123, 15, 15, LAITON, 4));
    // les cassettes de la maison, en pile par terre
    const piles = [['VACANCES 1987', '#d8cba6'], ['MARIAGE DE COCO', '#c9d3cf'], ['NE PAS REGARDER', '#e0b3a0'], ['NE PAS REGARDER 2', '#e0b3a0'], ['RECETTES', '#d8cba6']];
    P.ombre(c, 232, 974, 190, 20, 0.6);
    piles.forEach((p, i) => { const y = 936 - i * 38, x = 92 + (i * 37 % 23); at(c, x + 140, y + 18, 1, () => { box(c, r, -146, -18, 146, 18, '#2b2630', 5); box(c, r, -118, -11, 118, 11, p[1], 2.5); L.txt(c, p[0], 0, 1, 17, { font: L.TEXTE, spacing: 1, color: i === 2 || i === 3 ? RED : INK, max: 220 }); }, (i % 2 ? 1 : -1) * 0.012); });
    // le meuble : un buffet de bois clair, son étagère ouverte
    P.portee(c, x => x.fillRect(440, 780, 1040, 220), 12, 18, 14, 0.5);
    box(c, r, 430, 796, 1490, 990, '#7b4a2c', 7); box(c, r, 408, 774, 1512, 802, '#c98f52', 6); box(c, r, 462, 806, 1458, 966, '#2a1b1a', 5);
    [715, 960, 1205].forEach(x => K.line(c, r, [[x, 808], [x, 964]], 4, '#4a2e22', 1)); box(c, r, 462, 958, 1458, 972, '#a06a3c', 3);
    // le magnétoscope, et son heure qui clignote depuis toujours
    box(c, r, 620, 712, 1300, 776, '#2f2b36', 6); box(c, r, 660, 726, 960, 752, '#0c0a10', 4); L.txt(c, 'CAROLE VIDEO', 810, 764, 13, { font: L.TITLE, color: '#a9a2b4', spacing: 3 }); box(c, r, 1134, 722, 1278, 766, '#0a1512', 4); [1000, 1040, 1080].forEach((x, i) => { box(c, r, x - 14, 732, x + 14, 752, i ? '#57505f' : RED, 3); });
    // le poste : de la bakélite rouge, un écran bombé
    const T = CASSETTE.tele; P.portee(c, x => x.fillRect(T[0] - 70, T[1] - 30, T[2] - T[0] + 140, T[3] - T[1] + 80), 12, 18, 16, 0.5);
    P.forme(c, r, rond(c, r, T[0] - 72, T[1] - 34, T[2] + 72, T[3] + 56, 46, '#a63a2b', 0), '#b5432f', '#7c281f', 8);
    rond(c, r, T[0] - 44, T[1] - 14, T[2] + 44, T[3] + 14, 34, '#2a1d20', 6); box(c, r, T[0], T[1], T[2], T[3], '#0d1512', 6);
    for (let i = 0; i < 14; i++) K.line(c, r, [[T[0] - 20 + i * 15, T[3] + 26], [T[0] - 20 + i * 15, T[3] + 44]], 4, INK, 0.5); [0, 1].forEach(i => { K.blob(c, r, T[2] - 8 - i * 60, T[3] + 35, 16, 16, LAITON, 4); K.line(c, r, [[T[2] - 8 - i * 60, T[3] + 35], [T[2] - i * 60, T[3] + 25]], 3, INK, 0.5); }); L.txt(c, 'SOLARIS', 1120, T[3] + 36, 20, { font: L.TITLE, color: '#f0c65a', spacing: 5 });
    // le guéridon du téléphone, son napperon ; une applique au-dessus, un cadre de travers
    P.ombre(c, 1706, 984, 200, 20, 0.6); K.shape(c, r, [[1690, 770], [1722, 770], [1730, 950], [1682, 950]], L.WOOD, 5); K.shape(c, r, [[1610, 984], [1690, 930], [1722, 930], [1802, 984]], L.WOOD, 5);
    K.blob(c, r, 1706, 762, 190, 32, L.WOOD, 6); K.blob(c, r, 1706, 750, 190, 32, '#8a5530', 6); K.blob(c, r, 1706, 746, 132, 21, OS, 3.5); for (let i = 0; i < 18; i++) { const a = i / 18 * TAU; K.blob(c, r, 1706 + Math.cos(a) * 140, 746 + Math.sin(a) * 23, 11, 5, OS, 2.5); }
    Fo.applique(c, 8110, 1706, 250, 1.5);
    at(c, 1830, 380, 1, () => { box(c, r, -58, -72, 58, 72, LAITON, 5); box(c, r, -44, -58, 44, 58, '#e8dfc4', 3); L.txt(c, 'PAS', 0, -22, 24, { font: L.TITLE }); L.txt(c, "D'APPEL", 0, 6, 18, { font: L.TITLE }); L.txt(c, 'APRÈS 22 H', 0, 33, 13, { font: L.TEXTE, color: RED }); }, 0.05);
    P.lumiere(c, { ombre: '#141a34', force: 0.42, haut: 0.2, bas: 0.12, feux: [{ x: 960, y: 380, r: 860, k: 0.95, sy: 0.85, c: '150,200,225', a: 0.14 }, { x: 1706, y: 240, r: 560, k: 1, c: '255,205,130', a: 0.24 }, { x: 960, y: 900, r: 760, sy: 0.3, k: 0.9, c: '255,215,160', a: 0.1 }, { x: 230, y: 900, r: 330, sy: 0.6, k: 0.7 }, { x: 220, y: 380, r: 330, k: 0.6, c: '150,180,240', a: 0.12 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.42, 960, 520, 800, 1360);
  }

  // ---- la bande : huit images en gris (900 x 556). Les choses à compter sont des pièces blanches, posées par-dessus et teintées par l'écran.
  const GA = '#d9d6cc', GB = '#a8a69f', GC = '#77756f', GD = '#4d4b4a', GN = '#1d1c1f';
  const gciel = (c, y0, y1, a, b) => P.ciel(c, y0, y1, [[0, a], [1, b]], 0, 900);
  function bande(c, r, k) {
    c.save(); c.beginPath(); c.rect(0, 0, 900, 556); c.clip(); c.fillStyle = GB; c.fillRect(0, 0, 900, 556);
    if (k === 0) { // une clairière, une lune trop grande, des arbres morts
      gciel(c, 0, 400, '#2b2a2e', '#8b8983'); K.blob(c, r, 450, 150, 118, 118, GA, 0); c.save(); c.globalAlpha = 0.5; K.blob(c, r, 420, 120, 26, 18, GB, 0); K.blob(c, r, 492, 180, 34, 24, GB, 0); K.blob(c, r, 448, 214, 14, 10, GB, 0); c.restore();
      K.shape(c, r, [[-10, 372], [240, 350], [600, 362], [910, 344], [910, 570], [-10, 570]], '#5c5a57', 5); P.herbe(c, r, 0, 380, 900, 556, 260, '#33322f', 22);
      [[70, 1], [835, -1], [190, 0.6], [720, -0.6]].forEach(t => { const x = t[0], s = Math.abs(t[1]), d = Math.sign(t[1]); K.line(c, r, [[x, 420 - (1 - s) * 60], [x + 8 * d, 240], [x - 6 * d, 90 + (1 - s) * 120]], 24 * s, GN, 3); [[250, 90, 170], [200, -70, 110], [150, 80, 70], [310, -56, 250]].forEach(b => K.line(c, r, [[x + 2, b[0] + (1 - s) * 60], [x + b[1] * d * 0.5, (b[0] + b[2]) / 2 + 8 + (1 - s) * 60], [x + b[1] * d, b[2] + (1 - s) * 60]], 9 * s, GN, 3)); }); }
    else if (k === 1) { // un mur de briques blanches, une lucarne beaucoup trop haute, et quelqu'un derrière
      gciel(c, 0, 460, '#d0cdc3', '#96948d'); for (let y = 0; y < 12; y++) { K.line(c, r, [[-5, y * 40], [905, y * 40 + 2]], 2.4, GC, 1.5); for (let x = 0; x < 12; x++) K.line(c, r, [[x * 84 + (y % 2) * 42, y * 40], [x * 84 + (y % 2) * 42 + 1, y * 40 + 40]], 2.4, GC, 1); }
      K.shape(c, r, [[-10, 470], [910, 462], [910, 570], [-10, 570]], '#3c3a3b', 5); box(c, r, 398, 22, 502, 92, GN, 6); P.oeil(c, r, 450, 58, 30, '#8a8880', 1, { lw: 3, blanc: GA }); [430, 470].forEach(x => K.line(c, r, [[x, 22], [x, 92]], 5, GC, 0.5));
      [[120, 505, 60], [700, 520, 90]].forEach(o => { c.save(); c.globalAlpha = 0.5; K.blob(c, r, o[0], o[1], o[2], 10, GN, 0); c.restore(); }); }
    else if (k === 2) { // une pièce carrelée, à l'envers : la lampe pousse par terre
      gciel(c, 0, 556, '#8c8a84', '#c8c5bb'); K.shape(c, r, [[-10, -10], [910, -10], [700, 92], [200, 92]], '#6a6864', 5); K.shape(c, r, [[-10, 566], [910, 566], [700, 440], [200, 440]], '#dcd9cf', 5); box(c, r, 200, 92, 700, 440, '#b3b0a8', 5);
      for (let i = 0; i <= 10; i++) { const x = 200 + i * 50; K.line(c, r, [[x, 92], [450 + (x - 450) * 1.84, -10]], 2, GD, 1); K.line(c, r, [[x, 92], [x, 440]], 1.6, GC, 1); } for (let i = 1; i < 7; i++) K.line(c, r, [[200, 92 + i * 50], [700, 92 + i * 50]], 1.6, GC, 1); [20, 52].forEach(y => K.line(c, r, [[200 - (92 - y) * 2.06, y], [700 + (92 - y) * 2.06, y]], 2, GD, 1));
      K.line(c, r, [[450, 520], [450, 420]], 5, GN, 1); K.shape(c, r, [[424, 420], [476, 420], [500, 380], [400, 380]], GD, 4); K.blob(c, r, 450, 366, 26, 26, GA, 4); P.lueur(c, 450, 366, 150, '255,255,240', 0.5); K.shape(c, r, [[560, 440], [560, 240], [650, 240], [650, 440]], GN, 5); }
    else if (k === 3) { // une assiette vue d'en haut : l'œuf vous regarde
      c.fillStyle = GA; c.fillRect(0, 0, 900, 556); for (let y = 0; y < 8; y++) for (let x = 0; x < 12; x++) if ((x + y) % 2) box(c, r, x * 78 - 12, y * 78 - 20, x * 78 + 66, y * 78 + 58, '#b9b6ad', 0);
      P.ombre(c, 462, 296, 250, 236, 0.5); K.blob(c, r, 450, 278, 226, 216, '#f0ede4', 6); K.blob(c, r, 450, 278, 168, 160, null, 3); const pts = []; for (let i = 0; i < 40; i++) { const a = i / 40 * TAU, q = 1 + 0.12 * Math.sin(a * 5 + 1) + 0.07 * Math.sin(a * 3); pts.push([450 + Math.cos(a) * 126 * q, 278 + Math.sin(a) * 112 * q]); } K.shape(c, r, pts, '#fffdf4', 5);
      K.blob(c, r, 450, 274, 52, 50, GB, 5); K.blob(c, r, 450, 274, 23, 24, GN, 0); K.blob(c, r, 459, 264, 7, 7, '#fff', 0); [[-1, 0], [1, 0.6], [0.4, 2.2], [-0.7, 4]].forEach(v => K.line(c, r, [[450 + Math.cos(v[1]) * 56 * v[0], 274 + Math.sin(v[1]) * 52], [450 + Math.cos(v[1]) * 92 * v[0], 274 + Math.sin(v[1]) * 84]], 2.5, GC, 5));
      K.limb(c, r, [[790, 470], [790, 260]], 16, GB); [-18, 0, 18].forEach(d => K.line(c, r, [[790 + d, 250], [790 + d, 170]], 7, GN, 0.5)); K.line(c, r, [[772, 250], [808, 250]], 9, GN, 0.5); K.limb(c, r, [[112, 470], [112, 330]], 16, GB); K.shape(c, r, [[98, 322], [128, 322], [130, 150], [102, 176]], GA, 5); }
    else if (k === 4) { // sous le lit : tout ce noir
      gciel(c, 0, 340, '#6d6b68', '#8f8d87'); for (let i = 0; i < 12; i++) if (i % 2) box(c, r, i * 80, -10, i * 80 + 80, 300, '#7b7974', 0);
      P.forme(c, r, [[-20, 90], [920, 82], [920, 300], [-20, 306]], '#e6e3da', '#aaa79f', 6); [[60, 200], [220, 262], [380, 190], [560, 268], [740, 200], [860, 256]].forEach((q, i) => K.line(c, r, [[q[0], 96], [q[0] + 14, (96 + q[1]) / 2], [q[0] - 8, q[1]]], 3, GC, 5)); for (let i = 0; i < 24; i++) K.line(c, r, [[i * 40, 304], [i * 40 + 4, 330]], 5, GC, 1);
      box(c, r, -20, 306, 920, 420, '#0b0a0c', 5); [[180, 366], [214, 366], [686, 352], [716, 352]].forEach(p => K.blob(c, r, p[0], p[1], 6, 7, GA, 0));
      K.shape(c, r, [[-10, 420], [910, 420], [910, 570], [-10, 570]], '#8d8a83', 5); for (let i = 0; i < 13; i++) K.line(c, r, [[i * 75, 422], [450 + (i * 75 - 450) * 1.5, 556]], 2.4, GD, 1.5); }
    else if (k === 5) { // une mer d'huile, une barque, un drap avec deux trous
      gciel(c, 0, 360, '#131216', '#55534f'); P.etoiles(c, r, 60, 0, 0, 900, 300, GA); K.shape(c, r, [[-10, 356], [910, 356], [910, 570], [-10, 570]], '#232226', 5); for (let i = 0; i < 46; i++) { const y = 372 + r() * r() * 180, x = r() * 900, w = 20 + (y - 360) * 0.5; c.save(); c.globalAlpha = 0.5; K.line(c, r, [[x, y], [x + w, y + 1]], 2 + (y - 360) * 0.014, GB, 1); c.restore(); }
      P.forme(c, r, [[404, 430], [410, 340], [432, 308], [468, 308], [490, 340], [496, 430]], '#efece3', '#b5b2aa', 5); [-1, 1].forEach(s => K.blob(c, r, 450 + s * 14, 344, 7, 11, GN, 0)); K.shape(c, r, [[330, 420], [570, 420], [540, 478], [360, 478]], GD, 6); K.line(c, r, [[336, 436], [564, 436]], 3, GN, 1); K.line(c, r, [[520, 400], [620, 500]], 7, GC, 1); }
    else if (k === 6) { // la neige, des pas qui s'arrêtent
      gciel(c, 0, 340, '#1a191c', '#4b494a'); K.shape(c, r, [[-10, 336], [300, 318], [640, 332], [910, 312], [910, 570], [-10, 570]], '#e4e1d8', 5); for (let i = 0; i < 150; i++) { c.save(); c.globalAlpha = 0.4 + r() * 0.6; K.blob(c, r, r() * 900, r() * 556, 1.4 + r() * 3, 1.4 + r() * 3, '#fff', 0); c.restore(); }
      for (let i = 0; i < 9; i++) { const t = i / 9, x = 470 + Math.sin(i * 0.9) * 16 + (i % 2 ? 14 : -14) * (1.6 - t), y = 548 - t * 150, s = 1.4 - t; K.blob(c, r, x, y, 10 * s, 6 * s, GC, 0); } K.line(c, r, [[640, 332], [648, 268]], 6, GN, 1); box(c, r, 612, 244, 694, 280, GB, 4); L.txt(c, 'SORTIE', 653, 263, 17, { font: L.TITLE }); }
    else { // un mur nu, un trou de serrure plus grand que vous, et un œil dedans
      gciel(c, 0, 556, '#4f4d4c', '#8a8882'); for (let i = 0; i < 16; i++) { c.save(); c.globalAlpha = 0.25; K.line(c, r, [[i * 60 + 10, 0], [i * 60 + 22, 556]], 3, GN, 6); c.restore(); } K.line(c, r, [[-10, 34], [910, 30]], 12, GN, 1);
      K.shape(c, r, [[344, 570], [410, 440]].concat(K.ellipsePts(450, 384, 82, 82, 20, 2.2, 7.2)).concat([[490, 440], [556, 570]]), GA, 6); K.shape(c, r, [[368, 570], [424, 444]].concat(K.ellipsePts(450, 384, 64, 64, 20, 2.1, 7.3)).concat([[476, 444], [532, 570]]), '#0b0a0c', 5); P.oeil(c, r, 450, 390, 46, GB, 1, { lw: 4, blanc: GA }); }
    const g = c.createRadialGradient(450, 278, 200, 450, 278, 560); g.addColorStop(0, 'rgba(10,12,14,0)'); g.addColorStop(1, 'rgba(8,10,12,0.72)'); c.fillStyle = g; c.fillRect(0, 0, 900, 556); c.restore();
  }
  // les choses à compter (240 x 300, transparent) : blanches, l'écran les teinte (ROUGE, BLEU, JAUNE, VERT)
  function motif(c, r, k) {
    const W = '#ffffff', S = '#c4c4c4', T = '#8c8c8c';
    if (k === 0) { // un puits
      [44, 184].forEach(x => K.limb(c, r, [[x + 6, 186], [x + 6, 74]], 13, S)); K.shape(c, r, [[16, 84], [120, 20], [224, 84], [206, 98], [120, 48], [34, 98]], W, 6); K.line(c, r, [[50, 112], [190, 112]], 8, INK, 1); K.line(c, r, [[120, 112], [121, 176]], 3.5, INK, 1);
      P.forme(c, r, [[24, 186], [216, 186], [206, 288], [34, 288]], W, S, 7); [[212], [238], [264]].forEach((y, i) => { K.line(c, r, [[28 + i * 3, y[0]], [212 - i * 3, y[0]]], 3, INK, 1); for (let x = 0; x < 5; x++) K.line(c, r, [[50 + x * 38 + (i % 2) * 18, y[0] - 25], [50 + x * 38 + (i % 2) * 18, y[0]]], 3, INK, 1); }); K.blob(c, r, 120, 186, 97, 19, W, 6); K.blob(c, r, 120, 187, 78, 13, '#101010', 3); }
    else if (k === 1) { // une échelle
      [[58, 92], [182, 148]].forEach(p => K.limb(c, r, [[p[0], 286], [p[1], 12]], 14, W)); for (let i = 0; i < 8; i++) { const t = i / 8 + 0.08; K.limb(c, r, [[lerp(58, 92, t) + 4, lerp(294, 10, t)], [lerp(182, 148, t) - 4, lerp(294, 10, t) + (i === 5 ? 14 : 0)]], 9, i % 2 ? S : W); } }
    else if (k === 2) { // une chaise, collée au plafond
      [[58, 128], [182, 128]].forEach(p => K.limb(c, r, [[p[0], 6], [p[0], p[1]]], 13, S)); [[40, 150], [200, 150]].forEach(p => K.limb(c, r, [[p[0], 22], [p[0] + (p[0] < 120 ? 4 : -4), p[1]]], 14, W)); K.shape(c, r, [[26, 132], [214, 132], [198, 162], [42, 162]], W, 6); [[52, 284], [188, 284]].forEach(p => K.limb(c, r, [[p[0], 160], [p[0], p[1]]], 14, W)); [200, 234, 268].forEach(y => K.limb(c, r, [[56, y], [184, y]], 12, S)); }
    else if (k === 3) { // une mouche
      [-1, 1].forEach(s => { [[118, 60, 92], [150, 66, 150], [182, 60, 212]].forEach(l => K.line(c, r, [[120 + s * 30, l[0]], [120 + s * l[1], (l[0] + l[2]) / 2 - 12], [120 + s * (l[1] + 26), l[2]]], 6, INK, 1)); });
      K.blob(c, r, 120, 178, 42, 62, W, 7); [160, 184, 208].forEach(y => K.line(c, r, [[84, y], [120, y + 8], [156, y]], 4, INK, 1)); [-1, 1].forEach(s => at(c, 120 + s * 36, 176, 1, () => { K.blob(c, r, 0, 0, 25, 62, 'rgba(255,255,255,0.86)', 5); K.line(c, r, [[0, -50], [2, 44]], 2.5, INK, 2); }, -s * 0.42)); K.blob(c, r, 120, 118, 32, 28, S, 6); [-1, 1].forEach(s => { K.blob(c, r, 120 + s * 19, 86, 19, 21, W, 5); K.blob(c, r, 120 + s * 19, 82, 6, 6, INK, 0); }); }
    else if (k === 4) { // une main qui sort
      K.limb(c, r, [[120, 310], [118, 190]], 58, W); [[70, 176, 34, 104], [96, 150, 84, 40], [124, 146, 130, 26], [152, 154, 174, 52]].forEach(f => { K.limb(c, r, [[f[0], f[1]], [(f[0] + f[2]) / 2 + 3, (f[1] + f[3]) / 2], [f[2], f[3]]], 23, W); K.blob(c, r, f[2], f[3] + 2, 8, 11, T, 3); }); K.limb(c, r, [[160, 210], [204, 168], [214, 132]], 23, W); K.blob(c, r, 214, 134, 8, 10, T, 3); K.shape(c, r, K.ellipsePts(118, 188, 56, 54, 20), W, 0); K.line(c, r, [[64, 186], [70, 220], [92, 238]], 6, INK, 1); K.line(c, r, [[144, 238], [170, 216]], 6, INK, 1); K.line(c, r, [[92, 196], [120, 208], [146, 196]], 3.5, INK, 2); }
    else if (k === 5) { // une lune, avec une tête
      P.lueur(c, 120, 150, 118, '255,255,255', 0.5); K.blob(c, r, 120, 150, 84, 84, W, 7); c.save(); c.globalAlpha = 0.5; K.blob(c, r, 84, 112, 16, 12, S, 0); K.blob(c, r, 160, 196, 20, 14, S, 0); K.blob(c, r, 88, 200, 11, 8, S, 0); c.restore(); [-1, 1].forEach(s => { K.line(c, r, [[120 + s * 14, 138], [120 + s * 30, 144], [120 + s * 46, 136]], 5, INK, 1); }); K.line(c, r, [[120, 146], [128, 170], [116, 172]], 4, INK, 1); K.line(c, r, [[94, 190], [120, 198], [146, 188]], 5, INK, 1); }
    else if (k === 6) { // une porte, toute seule
      box(c, r, 40, 14, 200, 294, S, 7); P.forme(c, r, [[56, 30], [184, 30], [184, 292], [56, 292]], W, '#d8d8d8', 6); box(c, r, 74, 50, 166, 140, null, 4); box(c, r, 74, 164, 166, 272, null, 4); K.blob(c, r, 168, 164, 9, 9, T, 4); K.blob(c, r, 120, 84, 7, 9, INK, 0); }
    else { // une clé, au bout d'un fil
      K.line(c, r, [[120, 0], [122, 82]], 4, INK, 1); K.ring(c, r, 120, 122, 46, 44, 24, 22, W, 6); K.shape(c, r, [[110, 164], [130, 164], [130, 288], [110, 288]], W, 6); [[230], [262]].forEach(y => box(c, r, 130, y[0], 166, y[0] + 18, W, 5)); K.blob(c, r, 120, 172, 17, 9, S, 5); }
  }
  function neige(c) { const r = K.rnd(8150), d = c.createImageData(450, 278); for (let i = 0; i < 450 * 278; i++) { const v = r() < 0.5 ? 30 + r() * 60 : 130 + r() * 110; d.data[i * 4] = v; d.data[i * 4 + 1] = v; d.data[i * 4 + 2] = v * 1.02; d.data[i * 4 + 3] = 255; } c.putImageData(d, 0, 0); for (let i = 0; i < 90; i++) { c.fillStyle = r() < 0.5 ? 'rgba(0,0,0,0.5)' : 'rgba(255,255,255,0.4)'; c.fillRect(r() * 450, r() * 278, 20 + r() * 110, 1 + r() * 2); } }
  // une cassette (464 x 296) : l'étiquette en haut, les deux bobines derrière leur vitre
  function k7(c, r) {
    rond(c, r, 8, 8, 456, 288, 18, '#39333f', 8); box(c, r, 24, 24, 440, 272, null, 3); [[34, 34], [430, 34], [34, 262], [430, 262]].forEach(p => K.blob(c, r, p[0], p[1], 6, 6, '#6d6675', 2.5));
    box(c, r, 48, 28, 416, 128, '#f1ead7', 5); K.line(c, r, [[56, 116], [408, 116]], 3, RED, 1);
    box(c, r, 66, 146, 398, 262, '#15121a', 5); [142, 322].forEach((x, i) => { K.blob(c, r, x, 204, i ? 40 : 52, i ? 40 : 52, '#4b3a34', 4); K.blob(c, r, x, 204, 23, 23, OS, 4); for (let k = 0; k < 6; k++) { const a = k / 6 * TAU; K.line(c, r, [[x + Math.cos(a) * 12, 204 + Math.sin(a) * 12], [x + Math.cos(a) * 21, 204 + Math.sin(a) * 21]], 4, INK, 0.5); } });
  }
  // le téléphone (680 x 600) : raccroché, ou décroché avec sa voix au bout du fil
  function telephone(c, r, lifted) {
    P.ombre(c, 340, 560, 280, 40, 0.5);
    const comb = () => { K.limb(c, r, [[-196, 14], [-120, -36], [0, -52], [120, -36], [196, 14]], 50, '#2b2430'); [-1, 1].forEach(s => { P.forme(c, r, K.ellipsePts(s * 206, 40, 62, 44, 22), '#3a3242', '#1c1722', 8); K.blob(c, r, s * 206, 62, 46, 16, '#57505f', 5); for (let i = -2; i <= 2; i++) K.blob(c, r, s * 206 + i * 14, 62, 3.4, 3, INK, 0); }); K.line(c, r, [[-150, -34], [0, -66], [130, -46]], 7, 'rgba(255,255,255,0.35)', 1); };
    if (lifted) { const pts = []; for (let i = 0; i <= 90; i++) { const t = i / 90; pts.push([lerp(118, 60, t) + Math.sin(t * Math.PI) * -54 + Math.cos(t * TAU * 11) * 15, lerp(470, 200, t) + Math.sin(t * TAU * 11) * 11]); } K.line(c, r, pts, 11, INK, 0); K.line(c, r, pts, 5, '#6d6675', 0); }
    P.forme(c, r, [[196, 268], [484, 268], [520, 330], [586, 520], [560, 552], [120, 552], [94, 520], [160, 330]], '#c5412d', '#7f2419', 10); K.line(c, r, [[176, 346], [126, 500]], 9, 'rgba(255,255,255,0.3)', 2);
    [[214, 268], [466, 268]].forEach(p => { K.shape(c, r, [[p[0] - 34, 276], [p[0] - 28, 214], [p[0] - 10, 214], [p[0] - 6, 250], [p[0] + 6, 250], [p[0] + 10, 214], [p[0] + 28, 214], [p[0] + 34, 276]], '#2b2430', 7); });
    // le cadran : dix trous, un œil au milieu
    K.blob(c, r, 340, 412, 122, 112, LAITON, 8); K.blob(c, r, 340, 412, 106, 96, '#2b2430', 5); for (let i = 0; i < 10; i++) { const a = -2.2 + i * 0.5; K.blob(c, r, 340 + Math.cos(a) * 78, 412 + Math.sin(a) * 70, 15, 14, OS, 4); L.txt(c, String((i + 1) % 10), 340 + Math.cos(a) * 78, 413 + Math.sin(a) * 70, 17, { font: L.TITLE }); } K.blob(c, r, 340, 412, 44, 40, OS, 5); P.oeil(c, r, 340, 412, 30, RED, 1, { lw: 4 });
    if (lifted) at(c, 318, 122, 1.02, comb, -0.34); else at(c, 340, 196, 1.06, comb);
  }

  // ================================================================== L'EFFET MANDELA
  // le petit salon : neuf choses à retenir ; chacune a deux états (deux pièces). x, y, w, h de chaque pièce dans la scène.
  const MANDELA = [[838, 84, 244, 316], [64, 196, 276, 612], [396, 150, 196, 664], [676, 328, 156, 190], [1664, 196, 212, 676], [1090, 300, 168, 218], [1326, 168, 232, 352], [684, 790, 236, 146], [1040, 752, 196, 184]];
  // un fauteuil (il ne change jamais ; on le croit). Celui de gauche est une pièce : il passe devant l'horloge.
  const FAUTEUIL = [440, 636, 270, 330];
  function fauteuil(c, r, x, y, s) { const col = '#b5432f', col2 = '#7c281f'; at(c, x, y, 1, () => { c.scale(s, 1); P.ombre(c, 0, 4, 160, 22, 0.6); P.forme(c, r, [[-104, -20], [-112, -170], [-92, -262], [-40, -292], [30, -290], [76, -258], [90, -150], [88, -20]], col, col2, 7); for (let i = 0; i < 3; i++) for (let j = 0; j < 2; j++) K.blob(c, r, -56 + i * 46, -228 + j * 52, 5, 5, LAITON, 2.5); P.forme(c, r, [[-96, -96], [110, -96], [122, -14], [-96, -14]], col, col2, 6); K.shape(c, r, [[60, -10], [62, -128], [96, -148], [134, -126], [136, -10]], col, 6); K.blob(c, r, 98, -126, 34, 22, col2, 5); [[-84, -12], [116, -12]].forEach(p => K.shape(c, r, [[p[0] - 10, p[1]], [p[0] + 10, p[1]], [p[0] + 5, p[1] + 26], [p[0] - 5, p[1] + 26]], L.WOOD, 4)); }); }
  function mandela(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    Fo.murHotel(c, r, 8201, 700, 806, { base: '#4f7a72', stripe: '#456c65', frise: 78 });
    P.plancher(c, r, 800, 1080, 960, { c0: '#5b3b24', c1: '#85582f' });
    // la fenêtre : son cadre et ses rideaux (la vue est une pièce)
    const F = MANDELA[6]; box(c, r, F[0] - 28, F[1] - 28, F[0] + F[2] + 28, F[1] + F[3] + 40, L.WOOD, 7); box(c, r, F[0] - 44, F[1] + F[3] + 22, F[0] + F[2] + 44, F[1] + F[3] + 48, '#8a5530', 5); box(c, r, F[0], F[1], F[0] + F[2], F[1] + F[3], '#1b2748', 4);
    P.rideau(c, r, F[0] - 66, F[0] + 34, 112, 640, { c0: '#c7973f', c1: '#80591f' }); P.rideau(c, r, F[0] + F[2] + 66, F[0] + F[2] - 34, 112, 640, { c0: '#c7973f', c1: '#80591f' }); box(c, r, F[0] - 88, 98, F[0] + F[2] + 88, 118, LAITON, 5); [F[0] - 88, F[0] + F[2] + 88].forEach(x => K.blob(c, r, x, 108, 14, 14, LAITON, 4));
    // la cheminée : un manteau de marbre, deux têtes d'ange qui dorment, le feu
    P.portee(c, x => x.fillRect(660, 512, 600, 320), 10, 14, 14, 0.4);
    P.forme(c, r, [[672, 548], [1248, 548], [1248, 834], [672, 834]], '#cfc6b0', '#98907f', 7); box(c, r, 636, 516, 1284, 552, '#e6ddc6', 7); box(c, r, 654, 552, 1266, 566, '#b9b09b', 4);
    [716, 1204].forEach(x => { K.shape(c, r, [[x - 26, 580], [x + 26, 580], [x + 22, 822], [x - 22, 822]], '#ddd4bd', 5); [-10, 0, 10].forEach(d => K.line(c, r, [[x + d, 640], [x + d, 806]], 2.5, '#8d8573', 1)); K.blob(c, r, x, 606, 20, 21, '#e6ddc6', 4); K.line(c, r, [[x - 12, 606], [x - 6, 609], [x - 2, 605]], 2.5, INK, 0.5); K.line(c, r, [[x + 2, 605], [x + 6, 609], [x + 12, 606]], 2.5, INK, 0.5); });
    K.shape(c, r, P.archePts(960, 834, 380, 236, false), '#17121a', 7); c.save(); K.wobblyPath(c, P.archePts(960, 834, 376, 232, false), r, 1, true); c.clip(); P.lueur(c, 960, 800, 240, '255,150,60', 0.8); for (let i = 0; i < 7; i++) K.line(c, r, [[780, 620 + i * 34], [1140, 620 + i * 34]], 2, '#4a2a22', 1);
    [[-90, 20, 74], [-34, 34, 128], [30, 32, 112], [86, 22, 80], [0, 26, 90]].forEach((f, i) => P.flamme(c, 960 + f[0], 806, f[1], f[2], i)); [[-120, 806, 120, 822], [-96, 822, 110, 800]].forEach(l => K.limb(c, r, [[960 + l[0], l[1]], [960 + l[2], l[3]]], 22, '#5b3a26')); c.restore();
    // le tapis, la table basse
    K.shape(c, r, K.ellipsePts(960, 960, 640, 104, 44), '#8d2c30', 6); K.shape(c, r, K.ellipsePts(960, 960, 584, 88, 44), null, 3); for (let i = 0; i < 26; i++) { const a = i / 26 * TAU; K.shape(c, r, [[960 + Math.cos(a) * 612 - 12, 960 + Math.sin(a) * 96], [960 + Math.cos(a) * 612, 960 + Math.sin(a) * 96 - 7], [960 + Math.cos(a) * 612 + 12, 960 + Math.sin(a) * 96], [960 + Math.cos(a) * 612, 960 + Math.sin(a) * 96 + 7]], LAITON, 2.5); }
    P.ombre(c, 560, 944, 160, 22, 0.6); fauteuil(c, r, 1420, 940, -1);
    P.ombre(c, 960, 978, 330, 26, 0.6); [[690, 948], [1230, 948]].forEach(p => K.shape(c, r, [[p[0] - 13, p[1]], [p[0] + 13, p[1]], [p[0] + 7, 1010], [p[0] - 7, 1010]], L.WOOD, 5)); K.blob(c, r, 960, 946, 336, 30, L.WOOD, 6); K.blob(c, r, 960, 932, 336, 30, '#9a6236', 6); c.save(); c.globalAlpha = 0.4; K.blob(c, r, 960, 932, 270, 20, null, 2.5); c.restore();
    // deux appliques, un petit cadre penché
    Fo.applique(c, 8210, 760, 210, 1.15); Fo.applique(c, 8211, 1164, 210, 1.15);
    P.lumiere(c, { ombre: '#1c1a34', force: 0.28, haut: 0.2, feux: [{ x: 960, y: 740, r: 760, k: 0.9, sy: 0.8, c: '255,170,90', a: 0.2 }, { x: 760, y: 200, r: 400, k: 0.9, c: '255,215,140', a: 0.16 }, { x: 1164, y: 200, r: 400, k: 0.9, c: '255,215,140', a: 0.16 }, { x: 1770, y: 420, r: 460, k: 0.9, c: '255,215,140', a: 0.16 }, { x: 220, y: 480, r: 460, k: 0.6 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.34, 960, 560, 840, 1380);
  }
  // les pièces, au double de leur taille : on dessine dans [0, w] x [0, h] de MANDELA, à l'échelle 1
  function chose(c, r, k, s) {
    const w = MANDELA[k][2], h = MANDELA[k][3];
    if (k === 0) { // le fondateur : un morse en haut-de-forme. Avec, ou sans monocle.
      K.line(c, r, [[60, 40], [122, 4], [184, 40]], 4, INK, 1); P.portee(c, x => x.fillRect(16, 36, w - 32, h - 44), 0, 0, 0.1, 0); box(c, r, 10, 34, w - 10, h - 8, LAITON, 7); box(c, r, 26, 50, w - 26, h - 24, '#7d2a22', 5); [[10, 34], [w - 10, 34], [10, h - 8], [w - 10, h - 8]].forEach(p => K.blob(c, r, p[0] + (p[0] < 99 ? 7 : -7), p[1] + (p[1] < 99 ? 7 : -7), 8, 8, '#f0c65a', 3));
      c.save(); c.beginPath(); c.rect(28, 52, w - 56, h - 78); c.clip(); K.shape(c, r, [[34, h], [50, 236], [92, 214], [152, 214], [194, 236], [210, h]], '#2b2430', 6); K.shape(c, r, [[100, 218], [144, 218], [122, 262]], OS, 4); K.shape(c, r, [[122, 236], [100, 224], [102, 250]], RED, 4); K.shape(c, r, [[122, 236], [144, 224], [142, 250]], RED, 4);
      P.forme(c, r, K.ellipsePts(122, 166, 60, 58, 28), '#c99a78', '#9a6a50', 6); K.shape(c, r, [[84, 122], [86, 66], [158, 66], [160, 122]], '#2b2430', 6); box(c, r, 66, 116, 178, 128, '#2b2430', 5); box(c, r, 86, 100, 159, 114, RED, 3);
      [[-1], [1]].forEach(q => { K.shape(c, r, [[122 + q[0] * 14, 196], [122 + q[0] * 26, 196], [122 + q[0] * 21, 246]], '#fffbe9', 4.5); }); [-1, 1].forEach(q => K.blob(c, r, 122 + q * 25, 184, 30, 21, '#b98868', 5)); K.blob(c, r, 122, 168, 13, 9, INK, 0); for (let i = 0; i < 4; i++) [-1, 1].forEach(q => K.blob(c, r, 122 + q * (14 + i * 8), 182 + (i % 2) * 7, 2, 2, INK, 0));
      [-1, 1].forEach(q => { K.blob(c, r, 122 + q * 25, 146, 9, 10, OS, 3.5); K.blob(c, r, 122 + q * 25 + 2, 147, 4, 5, INK, 0); K.line(c, r, [[122 + q * 12, 134], [122 + q * 38, 130]], 5, INK, 1); });
      if (s) { K.blob(c, r, 147, 147, 19, 19, 'rgba(220,240,245,0.35)', 0); K.ring(c, r, 147, 147, 21, 21, 16, 16, '#f0c65a', 3); K.line(c, r, [[167, 152], [184, 190], [176, 250]], 3, '#f0c65a', 1); } c.restore(); }
    else if (k === 1) { // la porte : 145 ou 154
      box(c, r, 6, 6, w - 6, h - 2, L.WOOD, 8); P.forme(c, r, [[28, 30], [w - 28, 30], [w - 28, h - 4], [28, h - 4]], '#a94a35', '#7c2f24', 6); box(c, r, 56, 170, w - 56, 330, null, 4.5); box(c, r, 56, 370, w - 56, h - 50, null, 4.5); K.blob(c, r, w - 48, 350, 14, 14, LAITON, 5); K.shape(c, r, [[w - 52, 376], [w - 44, 376], [w - 42, 398], [w - 54, 398]], INK, 0);
      K.blob(c, r, w / 2, 78, 11, 11, NUIT, 4); K.blob(c, r, w / 2 + 2, 77, 4, 4, '#9fb7c4', 0); L.plaque(c, 8220, w / 2, 128, 128, 62, s ? '154' : '145', { size: 44, spacing: 2 }); }
    else if (k === 2) { // la comtoise : trois heures ou neuf heures
      P.ombre(c, w / 2, h - 10, 90, 14, 0.5); P.forme(c, r, [[30, 214], [w - 30, 214], [w - 34, h - 70], [34, h - 70]], '#8a5530', '#643a20', 7); box(c, r, 14, h - 78, w - 14, h - 12, '#7b4a2c', 7); K.shape(c, r, [[12, 214], [12, 74], [40, 44], [70, 40], [98, 10], [126, 40], [156, 44], [184, 74], [184, 214]], '#9a6236', 7); K.blob(c, r, 98, 24, 10, 10, LAITON, 4);
      K.blob(c, r, 98, 132, 68, 68, LAITON, 6); K.blob(c, r, 98, 132, 57, 57, '#f6efdc', 4); for (let i = 0; i < 12; i++) { const a = i / 12 * TAU; K.line(c, r, [[98 + Math.cos(a) * 46, 132 + Math.sin(a) * 46], [98 + Math.cos(a) * (i % 3 ? 51 : 38), 132 + Math.sin(a) * (i % 3 ? 51 : 38)]], i % 3 ? 3 : 6, INK, 0.3); }
      K.line(c, r, [[98, 138], [98, 92]], 6, INK, 0.5); K.line(c, r, [[98, 132], [98 + (s ? -30 : 30), 132]], 9, RED, 0.5); K.blob(c, r, 98, 132, 7, 7, INK, 0);
      box(c, r, 54, 244, w - 54, h - 110, '#1b1520', 5); K.line(c, r, [[98, 248], [92, 440]], 4, LAITON, 0.5); K.blob(c, r, 91, 454, 24, 24, LAITON, 5); P.oeil(c, r, 91, 454, 13, RED, 1, { lw: 2.5 }); [74, 124].forEach((x, i) => { K.line(c, r, [[x, 248], [x, 320 + i * 40]], 2.5, '#8b8790', 0.5); box(c, r, x - 9, 320 + i * 40, x + 9, 366 + i * 40, '#6d6675', 3.5); }); }
    else if (k === 3) { // le chat porte-bonheur : il salue d'une patte, ou de l'autre
      c.save(); if (s) { c.translate(w, 0); c.scale(-1, 1); } K.limb(c, r, [[116, 126], [134, 84], [126, 50]], 25, '#fbf6e6'); K.blob(c, r, 125, 40, 18, 16, '#fbf6e6', 5); [-6, 2, 10].forEach(d => K.line(c, r, [[120 + d, 32], [121 + d, 41]], 3, INK, 0.3)); c.restore();
      P.forme(c, r, [[30, 184], [28, 134], [46, 104], [108, 104], [126, 134], [124, 184]], '#fffbf0', '#d9cfb4', 6); c.save(); if (s) { c.translate(w, 0); c.scale(-1, 1); } K.limb(c, r, [[44, 128], [40, 158]], 20, '#fbf6e6'); c.restore();
      K.shape(c, r, [[34, 62], [32, 22], [60, 40]], '#fbf6e6', 5); K.shape(c, r, [[116, 62], [118, 22], [90, 40]], '#fbf6e6', 5); K.shape(c, r, [[40, 52], [40, 34], [52, 43]], RED, 0); K.shape(c, r, [[110, 52], [110, 34], [98, 43]], RED, 0); K.blob(c, r, 76, 76, 48, 40, '#fbf6e6', 6);
      [-1, 1].forEach(q => { K.line(c, r, [[76 + q * 10, 74], [76 + q * 20, 66], [76 + q * 30, 74]], 5, INK, 0.5); [0, 8].forEach(d => K.line(c, r, [[76 + q * 26, 86 + d], [76 + q * 44, 83 + d * 1.6]], 2.4, INK, 0.5)); }); K.shape(c, r, [[71, 82], [81, 82], [76, 88]], RED, 2.5); K.line(c, r, [[66, 94], [76, 90], [86, 94]], 3, INK, 0.5);
      box(c, r, 40, 108, 112, 119, RED, 4); K.blob(c, r, 76, 124, 9, 9, LAITON, 3.5); P.forme(c, r, K.ellipsePts(76, 156, 22, 24, 16), '#f0c65a', '#c08a26', 4); P.oeil(c, r, 76, 156, 11, RED, 1, { lw: 2.5 }); }
    else if (k === 4) { // le lampadaire : l'abat-jour rouge, ou vert
      P.lueur(c, 106, 150, 150, '255,220,140', 0.5); P.ombre(c, 106, h - 12, 84, 14, 0.5); K.limb(c, r, [[106, h - 30], [106, 170]], 13, LAITON); K.shape(c, r, [[40, h - 14], [172, h - 14], [140, h - 38], [72, h - 38]], LAITON, 6); K.blob(c, r, 106, 420, 17, 12, LAITON, 5); K.blob(c, r, 106, 300, 13, 9, LAITON, 4);
      const pts = [[66, 28], [146, 28], [206, 176], [6, 176]]; P.forme(c, r, pts, s ? '#5fa068' : '#d9513a', s ? '#2f6a44' : '#99301f', 7); [[86, 56], [106, 106], [126, 156]].forEach((p, i) => K.line(c, r, [[p[0], 30], [p[1], 174]], 3, INK, 1)); box(c, r, 60, 18, 152, 32, LAITON, 5); for (let i = 0; i < 14; i++) K.line(c, r, [[12 + i * 14.6, 178], [12 + i * 14.6, 198]], 5, i % 2 ? LAITON : '#f0c65a', 0.5); K.line(c, r, [[150, 178], [152, 232]], 3, INK, 0.5); K.blob(c, r, 152, 238, 6, 8, LAITON, 3); }
    else if (k === 5) { // le vase : des tulipes rouges, ou jaunes
      const col = s ? '#f0c233' : '#d9402c', col2 = s ? '#c08a1c' : '#9c2a1c'; [[84, 120, 40, 58], [84, 120, 84, 34], [84, 120, 130, 60]].forEach((t, i) => { K.line(c, r, [[t[0], t[1]], [(t[0] + t[2]) / 2 + (i - 1) * 7, (t[1] + t[3]) / 2 + 12], [t[2], t[3] + 14]], 6, '#3f6b4a', 1); });
      [[64, 92, -0.7], [108, 90, 0.7]].forEach(f => at(c, f[0], f[1], 1, () => K.shape(c, r, [[0, 20], [-11, 0], [0, -30], [11, 0]], '#4f7f58', 4), f[2])); [[40, 52, -0.35], [84, 28, 0], [130, 54, 0.35]].forEach(f => at(c, f[0], f[1], 1, () => { P.forme(c, r, [[-19, -14], [-9, -4], [0, -22], [9, -4], [19, -14], [16, 16], [0, 24], [-16, 16]], col, col2, 5); K.line(c, r, [[0, -4], [0, 14]], 2.5, INK, 0.5); }, f[2]));
      P.forme(c, r, [[66, 116], [102, 116], [98, 134], [132, 162], [124, 200], [100, 214], [68, 214], [44, 200], [36, 162], [70, 134]], '#f4efe0', '#c3bba4', 6); K.line(c, r, [[44, 170], [64, 162], [84, 172], [104, 162], [124, 170]], 5, BLUE, 1); K.line(c, r, [[46, 184], [66, 178], [84, 186], [104, 178], [122, 184]], 4, BLUE, 1); }
    else if (k === 6) { // la vue : la lune, ou autre chose
      P.ciel(c, 0, h, [[0, '#1b2748'], [1, '#5d6fa0']], 0, w); P.etoiles(c, K.rnd(8231), 34, 0, 0, w, h * 0.7); if (s) { P.lueur(c, 146, 100, 90, '150,240,180', 0.5); P.rayon(c, [[126, 116], [166, 116], [196, 300], [96, 300]], '170,250,190', 0.5, 6); K.blob(c, r, 146, 84, 25, 20, '#bfe8d0', 4); K.shape(c, r, [[88, 102], [120, 86], [172, 86], [204, 102], [172, 118], [120, 118]], '#a9a2b4', 5); [112, 134, 158, 180].forEach(x => K.blob(c, r, x, 103, 4.5, 4.5, YELLOW, 2)); } else { K.blob(c, r, 146, 96, 34, 34, '#f4ecd2', 5); K.blob(c, r, 134, 88, 6, 5, '#d5c9a4', 0); K.blob(c, r, 156, 108, 8, 6, '#d5c9a4', 0); P.lueur(c, 146, 96, 80, '230,230,255', 0.35); }
      K.shape(c, K.rnd(8232), [[-10, 290], [60, 264], [130, 286], [w + 10, 256], [w + 10, h + 10], [-10, h + 10]], '#26304f', 5); [[34, 284, 70], [80, 292, 52], [208, 278, 78]].forEach(t => P.arbre(c, K.rnd(8233 + t[0]), t[0], t[1] + 22, t[2], { sapin: 1, fill: '#1f3a3a' })); const q = K.rnd(8234); K.line(c, q, [[w / 2, 0], [w / 2, h]], 9, L.WOOD, 1); K.line(c, q, [[0, h * 0.62], [w, h * 0.62]], 9, L.WOOD, 1); K.shape(c, q, [[2, 2], [w - 2, 2], [w - 2, h - 2], [2, h - 2]], null, 6); }
    else if (k === 7) { // la pile de livres : trois, ou quatre
      const B = [['LA TERRE EST PLATE', BLUE, 12, 214], ['TOME 2 : EN FAIT NON', '#8d2c30', 26, 224], ['RECETTES DE TAUPE', GREEN, 8, 200], ['LE POISSON SAIT', '#c7973f', 30, 206]]; P.ombre(c, 118, 138, 110, 10, 0.5); for (let i = 0; i < (s ? 4 : 3); i++) { const b = B[i], y = 140 - (i + 1) * 32; box(c, K.rnd(8240 + i), b[2], y, b[3], y + 31, b[1], 5); box(c, K.rnd(8250 + i), b[3] - 16, y + 5, b[3] - 2, y + 26, OS, 2.5); L.txt(c, b[0], (b[2] + b[3] - 16) / 2, y + 17, 15, { font: L.TEXTE, color: OS, max: b[3] - b[2] - 40 }); } }
    else { // le bocal : un poisson, ou deux
      P.ombre(c, 98, 172, 80, 10, 0.5); K.blob(c, r, 98, 100, 84, 76, 'rgba(196,226,228,0.55)', 6); c.save(); K.wobblyPath(c, K.ellipsePts(98, 100, 80, 72, 30), r, 1, true); c.clip(); c.fillStyle = 'rgba(80,150,170,0.55)'; c.fillRect(0, 66, 200, 120); K.line(c, r, [[10, 66], [60, 62], [120, 70], [190, 64]], 3.5, '#e6f4f2', 2); K.shape(c, r, [[10, 160], [60, 148], [130, 152], [190, 146], [190, 190], [10, 190]], '#d9b98a', 4); [[52, 152, 118], [62, 152, 104], [150, 150, 112]].forEach(a => K.line(c, r, [[a[0], a[1]], [a[0] - 5, (a[1] + a[2]) / 2], [a[0] + 4, a[2]]], 5, '#3f7f58', 1)); c.restore();
      const po = (x, y, d) => at(c, x, y, 1, () => { c.scale(d, 1); K.shape(c, r, [[-20, 0], [-40, -15], [-35, 0], [-40, 15]], '#e0702f', 4); K.shape(c, r, K.ellipsePts(0, 0, 26, 16, 18), '#ef8a3c', 5); K.blob(c, r, 12, -3, 5, 5, OS, 2); K.blob(c, r, 13, -3, 2, 2, INK, 0); K.line(c, r, [[-4, -12], [-2, 12]], 4, OS, 1); }); if (s) { po(74, 124, -1); po(122, 92, 1); } else po(100, 108, 1);
      K.ring(c, r, 98, 34, 54, 13, 44, 8, 'rgba(230,244,242,0.8)', 4.5); K.line(c, r, [[34, 84], [30, 110], [42, 138]], 6, 'rgba(255,255,255,0.7)', 1); }
  }

  // ================================================================== ZONE 51
  // le désert, de nuit : le grillage à gauche, la piste, le mirador au fond, le hangar à droite
  const ZONE = { depart: 250, arrivee: 1566, pistes: [700, 772, 848, 928], lampe: [1180, 206] };
  function zone51(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    P.ciel(c, 0, 640, [[0, '#1d2450'], [0.45, '#4a4382'], [0.8, '#b0606c'], [1, '#e79a5c']]); P.etoiles(c, r, 170, 0, 0, 1920, 380);
    P.lune(c, r, 330, 210, 62, { croissant: 0 }); [[312, 196, 12, 9], [350, 224, 16, 11], [330, 246, 8, 6]].forEach(k => K.blob(c, r, k[0], k[1], k[2], k[3], '#d9cda8', 0));
    // trois lumières qui ne sont pas des étoiles
    [[700, 150], [742, 128], [784, 150]].forEach(p => { P.lueur(c, p[0], p[1], 46, '150,255,180', 0.7); K.blob(c, r, p[0], p[1], 6, 6, '#e5ffe9', 0); });
    // les mesas
    const mesa = (x, w, h, y, a, b) => { P.forme(c, r, [[x - w * 0.62, y], [x - w * 0.5, y - h * 0.5], [x - w * 0.44, y - h], [x + w * 0.42, y - h * 1.02], [x + w * 0.5, y - h * 0.46], [x + w * 0.64, y]], a, b, 5); for (let i = 1; i < 5; i++) K.line(c, r, [[x - w * 0.44 + i * w * 0.17, y - h * 0.94], [x - w * 0.46 + i * w * 0.18, y - h * 0.4]], 3, '#5a2e3a', 3); K.line(c, r, [[x - w * 0.48, y - h * 0.62], [x + w * 0.48, y - h * 0.6]], 3, '#5a2e3a', 3); };
    mesa(560, 330, 190, 606, '#a5525a', '#7a3a4a'); mesa(880, 210, 130, 606, '#8f4a5c', '#6d3850'); mesa(120, 300, 150, 612, '#8f4a5c', '#6d3850'); mesa(1420, 280, 120, 606, '#8f4a5c', '#6d3850');
    // le sol : du sable, quatre pistes, des pointillés
    P.forme(c, r, [[-20, 600], [500, 594], [1100, 602], [1940, 596], [1940, 1100], [-20, 1100]], '#d79a5e', '#b9763f', 6);
    for (let i = 0; i < 110; i++) { const x = r() * 1920, y = 620 + r() * 440; c.save(); c.globalAlpha = 0.35; K.line(c, r, [[x, y], [x + 18 + r() * 50, y + 2]], 2 + r() * 2, '#8a5330', 1); c.restore(); }
    [664, 736, 811, 889, 966].forEach((y, i) => { for (let x = 210; x < 1560; x += 88) { c.save(); c.globalAlpha = 0.75; K.shape(c, r, [[x, y - 3], [x + 48, y - 3], [x + 46, y + 4], [x - 3, y + 4]], OS, 0); c.restore(); } });
    [[420, 640, 1], [980, 634, 0.8], [1470, 650, 0.9]].forEach(k => at(c, k[0], k[1], k[2], () => { K.limb(c, r, [[0, 0], [0, -96]], 24, '#4f7f58'); K.limb(c, r, [[0, -40], [-34, -44], [-34, -76]], 17, '#4f7f58'); K.limb(c, r, [[0, -28], [32, -32], [32, -60]], 17, '#4f7f58'); }));
    // le mirador : quatre pieds, une cabine, un projecteur sur le toit
    const M = 1180; P.ombre(c, M, 636, 120, 16, 0.5); [[-66, -40], [66, 40]].forEach(p => K.limb(c, r, [[M + p[0], 632], [M + p[1], 400]], 15, '#7b4a2c')); [[632, 560], [560, 480], [480, 404]].forEach(p => { const u = y => lerp(66, 40, (632 - y) / 232); K.line(c, r, [[M - u(p[0]), p[0]], [M + u(p[1]), p[1]]], 6, INK, 1); K.line(c, r, [[M + u(p[0]), p[0]], [M - u(p[1]), p[1]]], 6, INK, 1); });
    box(c, r, M - 84, 390, M + 84, 412, '#8a5530', 6); box(c, r, M - 70, 300, M + 70, 392, '#8a5530', 6); box(c, r, M - 54, 314, M + 54, 362, '#1b1520', 5); K.blob(c, r, M - 6, 348, 13, 14, '#3b3443', 3); K.shape(c, r, [[M - 24, 338], [M + 12, 338], [M + 6, 326], [M - 16, 326]], '#3b3443', 3); K.shape(c, r, [[M - 96, 302], [M, 266], [M + 96, 302]], '#a63a2b', 6);
    // le hangar : une grande voûte, la soucoupe dedans
    P.portee(c, x => { x.beginPath(); x.arc(1730, 560, 260, Math.PI, 0); x.fill(); x.fillRect(1470, 560, 520, 420); }, -10, 10, 16, 0.4);
    K.shape(c, r, [[1486, 984]].concat(K.ellipsePts(1750, 560, 264, 300, 24, Math.PI, TAU)).concat([[2014, 560], [2014, 984]]), '#8b8f9a', 8);
    [1604, 1896].forEach(x => { const t = (x - 1750) / 264, y = 560 - 300 * Math.sqrt(1 - t * t); K.line(c, r, [[x, y + 10], [x, y + 74]], 3, '#5d606c', 1); });
    const D = [[1556, 984]].concat(K.ellipsePts(1750, 600, 194, 200, 20, Math.PI, TAU)).concat([[1944, 600], [1944, 984]]); K.shape(c, r, D, '#10231c', 7); c.save(); K.wobblyPath(c, D, r, 1, true); c.clip(); P.lueur(c, 1770, 700, 330, '120,255,170', 0.75); K.shape(c, r, [[1500, 984], [1640, 860], [1960, 860], [1960, 984]], '#2f5a48', 4);
    K.blob(c, r, 1772, 700, 58, 50, '#bfe8d0', 6); K.shape(c, r, [[1610, 744], [1690, 702], [1854, 702], [1934, 744], [1854, 788], [1690, 788]], '#a9a2b4', 7); [1656, 1712, 1772, 1832, 1888].forEach((x, i) => K.blob(c, r, x, 746, 10, 10, i % 2 ? RED : YELLOW, 4)); [[1700, 788, 1676, 862], [1844, 788, 1868, 862]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 8, INK, 1)); c.restore(); K.shape(c, r, D, null, 7);
    L.plaque(c, 8310, 1750, 346, 250, 62, 'HANGAR 18', { size: 32, spacing: 3, fill: '#e8dfc4' });
    // le grillage, troué ; les pancartes
    [24, 112, 200].forEach(x => K.limb(c, r, [[x, 984], [x, 500]], 12, '#8b8790')); c.save(); c.beginPath(); c.moveTo(24, 520); c.lineTo(200, 520); c.lineTo(200, 640); c.lineTo(150, 690); c.lineTo(168, 800); c.lineTo(140, 980); c.lineTo(24, 980); c.closePath(); c.clip(); for (let i = -14; i < 20; i++) { K.line(c, r, [[i * 28, 510], [i * 28 + 480, 990]], 2.6, '#4c4854', 0.5); K.line(c, r, [[i * 28 + 240, 510], [i * 28 - 240, 990]], 2.6, '#4c4854', 0.5); } c.restore(); for (let i = 0; i < 9; i++) { const x = 10 + i * 24; K.ring(c, r, x, 494, 15, 12, 11, 8, '#8b8790', 2.5); }
    at(c, 116, 590, 1, () => { box(c, r, -92, -56, 92, 56, OS, 6); L.txt(c, 'ZONE 51', 0, -24, 34, { font: L.TITLE, color: RED }); L.txt(c, "IL N'Y A RIEN ICI", 0, 10, 16, { font: L.TEXTE }); L.txt(c, '(VRAIMENT RIEN)', 0, 34, 13, { font: L.TEXTE }); }, -0.03);
    K.limb(c, r, [[860, 640], [860, 520]], 9, '#7b4a2c'); at(c, 860, 512, 1, () => { box(c, r, -94, -34, 94, 34, OS, 5); L.txt(c, 'PHOTOS INTERDITES', 0, -9, 15, { font: L.TEXTE, max: 170 }); L.txt(c, 'SAUF LES FLOUES', 0, 14, 15, { font: L.TEXTE, color: RED, max: 170 }); }, 0.03);
    P.lumiere(c, { ombre: '#1d1c44', force: 0.24, haut: 0.1, bas: 0.12, feux: [{ x: 1760, y: 760, r: 620, k: 0.9, c: '130,255,180', a: 0.14 }, { x: 330, y: 210, r: 500, k: 0.8, c: '220,220,255', a: 0.14 }, { x: 900, y: 800, r: 900, k: 0.8, sy: 0.4 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.3, 960, 560, 860, 1400);
  }
  // les petites jambes sous la carte d'un héros (240 x 120) : trois temps de course
  function jambes(c, r, k) { c.translate(20, 0); const J = [[[78, 0, 46, 54, 22, 78], [122, 0, 150, 48, 186, 34]], [[84, 0, 82, 50, 60, 92], [116, 0, 128, 52, 140, 92]], [[78, 0, 100, 48, 74, 92], [122, 0, 96, 50, 134, 84]]][k]; J.forEach((j, i) => { K.limb(c, r, [[j[0], j[1]], [j[2], j[3]], [j[4], j[5]]], 15, i ? '#3b2f3a' : '#57464f'); K.shape(c, r, [[j[4] - 12, j[5] - 10], [j[4] + 8, j[5] - 10], [j[4] + 30, j[5] + 8], [j[4] + 28, j[5] + 18], [j[4] - 14, j[5] + 18]], i ? RED : '#a03425', 5); }); }
  // le cactus en carton (300 x 380) : on se cache derrière, et cela se voit
  function cactus(c, r) {
    P.ombre(c, 150, 366, 110, 12, 0.5); K.shape(c, r, [[92, 366], [150, 330], [214, 366]], '#b98a55', 5);
    const out = [[112, 352], [110, 240], [60, 238], [34, 214], [32, 130], [48, 116], [66, 130], [68, 192], [110, 196], [108, 62], [128, 24], [168, 22], [192, 60], [192, 168], [232, 164], [234, 104], [250, 90], [268, 104], [268, 184], [244, 208], [192, 212], [190, 352]]; K.shape(c, r, out.map(p => [p[0] + 9, p[1] + 5]), '#c9a06a', 6); P.forme(c, r, out, '#6aa06a', '#3f7450', 8);
    [130, 150, 170].forEach(x => K.line(c, r, [[x, 60], [x + 2, 200], [x, 340]], 3, '#2f5a3c', 2)); for (let i = 0; i < 26; i++) { const x = 116 + r() * 70, y = 60 + r() * 280; K.line(c, r, [[x, y], [x + 5, y - 7]], 3, OS, 0.3); }
    K.blob(c, r, 132, 92, 15, 13, INK, 0); K.blob(c, r, 170, 92, 15, 13, INK, 0); K.blob(c, r, 134, 93, 9, 9, OS, 0); K.blob(c, r, 172, 93, 9, 9, OS, 0); K.blob(c, r, 137, 94, 4, 5, INK, 0); K.blob(c, r, 175, 94, 4, 5, INK, 0);
    at(c, 150, 268, 1, () => { box(c, r, -34, -13, 34, 13, '#d8cba6', 3); L.txt(c, 'HAUT', 0, 1, 15, { font: L.TITLE, color: RED }); }, -0.12); K.shape(c, r, [[140, 12], [150, -2], [162, 12], [158, 26], [144, 26]], RED, 5);
  }
  // les jumelles du guetteur (560 x 320) : le garde lit son journal, ou il a la main sur le levier. C'est un ange gardien, au sens propre :
  // il n'y a plus un seul visage humain dans ce monde (retour du fil prototype, 24 décembre)
  function jumelles(c, r, k) {
    c.save(); c.beginPath(); c.arc(160, 160, 142, 0, TAU); c.arc(400, 160, 142, 0, TAU); c.clip(); P.ciel(c, 0, 320, [[0, '#4a4382'], [1, '#b0606c']], 0, 560); box(c, r, -10, 232, 570, 330, '#8a5530', 7); for (let i = 0; i < 7; i++) K.line(c, r, [[i * 90, 234], [i * 90 + 4, 330]], 3, INK, 1); box(c, r, -10, -10, 570, 26, '#a63a2b', 6);
    const x = 262, y = 170, PEAU = '#cdd2de', KAKI = '#5f6f4a';
    // les ailes, plume par plume comme sur les cartes des anges, un œil dans chacune : baissées quand il lit, dressées quand il va rallumer
    const plume = (x0, y0, a, l, w) => { const u = Math.cos(a), v = Math.sin(a), q = (t, e) => [x0 + u * l * t - v * w * e, y0 + v * l * t + u * w * e]; K.shape(c, r, [q(0, 0.4), q(0.35, 1), q(0.78, 0.9), q(0.94, 0.5), q(1, 0), q(0.94, -0.5), q(0.78, -0.9), q(0.35, -1), q(0, -0.4)], OS, 5); K.line(c, r, [q(0.34, 0), q(0.88, 0)], 2.5, INK, 0.6); };
    [-1, 1].forEach(s => {
      const lev = k ? 0 : 0.3; for (let i = 0; i < 6; i++) { const a = 0.42 - i * 0.36 + lev; plume(x + s * 46, y + 78, s > 0 ? a : Math.PI - a, 104 + 15 * i - (i === 5 ? 22 : 0), 19); }
      const a = -0.62 + lev; P.oeil(c, r, x + s * (46 + Math.cos(a) * 84), y + 78 + Math.sin(a) * 84, 22, RED, 1, { lw: 4.5 });
    });
    // l'uniforme, la tête de pierre, la casquette « 51 », et l'auréole posée dessus
    K.shape(c, r, [[x - 92, 340], [x - 80, 254], [x - 34, 226], [x + 34, 226], [x + 80, 254], [x + 92, 340]], KAKI, 7); K.blob(c, r, x, y + 6, 55, 60, PEAU, 6);
    [[17, INK], [8, LAITON]].forEach(q => { c.beginPath(); c.ellipse(x, y - 87, 47, 11, -0.05, 0, TAU); c.lineWidth = q[0]; c.strokeStyle = q[1]; c.stroke(); });
    K.shape(c, r, [[x - 58, y - 32], [x - 50, y - 72], [x + 50, y - 72], [x + 58, y - 32]], '#4b5a3a', 6); K.shape(c, r, [[x - 64, y - 36], [x + 64, y - 36], [x + 72, y - 22], [x - 72, y - 22]], '#2b2430', 5); K.blob(c, r, x, y - 54, 14, 11, LAITON, 4); L.txt(c, '51', x, y - 53, 13, { font: L.TITLE });
    if (k) {
      // tous ses yeux sur nous
      [[-22, 0, 17], [22, 0, 17], [-38, 28, 11], [0, 28, 12], [38, 28, 11]].forEach(q => { K.blob(c, r, x + q[0], y + q[1], q[2], q[2], '#fbf7ea', 5); K.blob(c, r, x + q[0] + q[2] * 0.18, y + q[1], q[2] * 0.52, q[2] * 0.52, RED, 0); K.blob(c, r, x + q[0] + q[2] * 0.18, y + q[1], q[2] * 0.24, q[2] * 0.24, INK, 0); });
      K.blob(c, r, x, y + 51, 9, 7, '#2a1016', 3.5);
      box(c, r, 414, 96, 492, 250, '#6d6675', 7); K.blob(c, r, 453, 124, 14, 14, RED, 5); P.lueur(c, 453, 124, 60, '255,80,50', 0.7); K.limb(c, r, [[453, 214], [444, 168]], 13, LAITON); K.blob(c, r, 443, 162, 17, 17, RED, 5); K.limb(c, r, [[x + 70, 268], [386, 246], [434, 182]], 34, KAKI); K.blob(c, r, 436, 174, 24, 21, OS, 5);
    } else {
      // trois paires de lunettes noires, en pleine nuit
      [[0, 30, 15], [21, 34, 12], [39, 28, 10]].forEach(q => { K.line(c, r, [[x - q[1] - 14, y + q[0] - 9], [x + q[1] + 14, y + q[0] - 9]], 4, INK, 0.4); [-1, 1].forEach(s => K.shape(c, r, [[x + s * 4, y + q[0] - q[2] * 0.7], [x + s * (q[1] + 10), y + q[0] - q[2] * 0.7], [x + s * (q[1] + 5), y + q[0] + q[2] * 0.6], [x + s * 9, y + q[0] + q[2] * 0.6]], '#17131f', 4)); });
      box(c, r, 414, 96, 492, 250, '#6d6675', 7); K.blob(c, r, 453, 124, 14, 14, '#3b3443', 5); K.limb(c, r, [[453, 214], [474, 168]], 13, LAITON); K.blob(c, r, 476, 162, 17, 17, RED, 5);
      K.shape(c, r, [[150, 232], [262, 220], [374, 232], [374, 330], [262, 320], [150, 330]], OS, 6); K.line(c, r, [[262, 220], [262, 320]], 4, INK, 1); L.txt(c, 'LE TERRIEN', 206, 250, 18, { font: L.TITLE, max: 100 }); [266, 279, 292].forEach(q => { K.line(c, r, [[166, q], [248, q - 5]], 3, '#8d8573', 0.5); }); box(c, r, 278, 238, 356, 280, '#a9a2b4', 3); K.blob(c, r, 317, 262, 24, 8, INK, 0); K.blob(c, r, 317, 254, 10, 8, INK, 0); K.line(c, r, [[278, 292], [356, 296]], 3, '#8d8573', 0.5); [150, 374].forEach(q => K.blob(c, r, q, 276, 17, 20, OS, 5));
    }
    P.vignette(c, 0.5, 280, 160, 170, 330); c.restore();
    c.save(); c.lineWidth = 17; c.strokeStyle = '#100d15'; c.beginPath(); c.arc(160, 160, 146, Math.acos(120 / 146), TAU - Math.acos(120 / 146)); c.stroke(); c.beginPath(); c.arc(400, 160, 146, Math.PI + Math.acos(120 / 146), Math.PI - Math.acos(120 / 146) + TAU); c.stroke(); c.restore();
  }
  // la lumière du mirador (480 x 270, étirée sur tout l'écran : elle est floue, cela suffit) : un grand éventail jusqu'au sable, et la nuit plus noire autour
  function lumiereZone(c) {
    const cone = (x, pts, flou) => { x.save(); x.filter = 'blur(' + flou + 'px)'; x.beginPath(); pts.forEach((p, i) => i ? x.lineTo(p[0] / 4, p[1] / 4) : x.moveTo(p[0] / 4, p[1] / 4)); x.closePath(); x.fill(); x.restore(); };
    const EV = [[1168, 206], [1192, 206], [1980, 515], [1980, 1140], [-60, 1140], [-60, 660]];
    c.fillStyle = 'rgba(12,9,34,0.4)'; c.fillRect(0, 0, 480, 270); c.globalCompositeOperation = 'destination-out'; c.fillStyle = '#000'; cone(c, EV, 4); c.globalCompositeOperation = 'source-over';
    const g = c.createRadialGradient(295, 51, 2, 295, 51, 280); g.addColorStop(0, 'rgba(255,246,196,0.95)'); g.addColorStop(0.1, 'rgba(255,240,170,0.62)'); g.addColorStop(0.42, 'rgba(255,232,150,0.34)'); g.addColorStop(1, 'rgba(255,226,140,0.2)'); c.fillStyle = g; cone(c, EV, 4);
    // la flaque de lumière sur le sable
    const o = document.createElement('canvas'); o.width = 480; o.height = 270; const x = o.getContext('2d'); x.save(); x.translate(220, 201); x.scale(1, 0.27); const q = x.createRadialGradient(0, 0, 15, 0, 0, 235); q.addColorStop(0, 'rgba(255,240,170,0.42)'); q.addColorStop(0.7, 'rgba(255,236,160,0.3)'); q.addColorStop(1, 'rgba(255,232,150,0)'); x.fillStyle = q; x.beginPath(); x.arc(0, 0, 235, 0, TAU); x.fill(); x.restore(); c.drawImage(o, 0, 0);
    // elle n'entre pas dans le hangar : on y est en sécurité
    c.globalCompositeOperation = 'destination-out'; c.fillStyle = '#000'; c.beginPath(); c.moveTo(389, 246); c.lineTo(389, 150); c.ellipse(437.5, 150, 48.5, 50, 0, Math.PI, TAU); c.lineTo(486, 246); c.closePath(); c.fill(); c.globalCompositeOperation = 'source-over';
  }
  // le projecteur sur le toit (300 x 260) : un gros œil de verre, fermé quand il est éteint ; son iris est à part, il suit la piste
  function projecteur(c, r, w) {
    if (w) P.lueur(c, 150, 118, 114, '255,230,150', 0.8);
    K.limb(c, r, [[150, 246], [150, 206]], 20, '#6d6675'); K.shape(c, r, [[92, 252], [208, 252], [184, 230], [116, 230]], '#6d6675', 6); K.shape(c, r, [[62, 112], [78, 112], [82, 158], [112, 194], [188, 194], [218, 158], [222, 112], [238, 112], [234, 168], [196, 212], [104, 212], [66, 168]], '#6d6675', 6);
    P.forme(c, r, K.ellipsePts(150, 118, 76, 76, 26), '#9a9eaa', '#565a66', 8); K.blob(c, r, 150, 118, 60, 60, w ? '#ffeeb0' : '#3b3443', 6); for (let i = 0; i < 8; i++) { const a = (i + 0.5) / 8 * TAU; K.blob(c, r, 150 + Math.cos(a) * 68, 118 + Math.sin(a) * 68, 3.4, 3.4, INK, 0); } [118, 182].forEach(x => K.line(c, r, [[x, 48], [x + (x - 150) * 0.3, 34]], 5, INK, 0.5));
    if (w) { K.shape(c, r, [[96, 118], [118, 88], [150, 78], [182, 88], [204, 118], [182, 148], [150, 158], [118, 148]], '#fffbe6', 5); }
    else { K.shape(c, r, [[94, 122], [104, 84], [150, 62], [196, 84], [206, 122], [180, 142], [150, 149], [120, 142]], '#565a66', 4); K.line(c, r, [[94, 122], [120, 142], [150, 149], [180, 142], [206, 122]], 7, INK, 1); [[108, 134, 100, 148], [134, 146, 130, 162], [166, 146, 170, 162], [192, 134, 200, 148]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 5, INK, 0.5)); }
  }
  function iris(c, r) { K.blob(c, r, 40, 40, 32, 32, RED, 5); K.ring(c, r, 40, 40, 24, 24, 21, 21, '#f0a24a', 0); K.shape(c, r, [[40, 14], [49, 40], [40, 66], [31, 40]], INK, 0); K.blob(c, r, 50, 28, 5, 5, OS, 0); }
  // le hangar en vignette, pour le compte rendu (420 x 320)
  function hangar(c, r) {
    K.shape(c, r, [[30, 304]].concat(K.ellipsePts(210, 170, 180, 150, 22, Math.PI, TAU)).concat([[390, 304]]), '#8b8f9a', 8); const D = [[84, 304]].concat(K.ellipsePts(210, 190, 126, 104, 20, Math.PI, TAU)).concat([[336, 304]]); K.shape(c, r, D, '#10231c', 7); c.save(); K.wobblyPath(c, D, r, 1, true); c.clip(); P.lueur(c, 210, 220, 190, '120,255,170', 0.8); K.blob(c, r, 210, 190, 34, 30, '#bfe8d0', 5); K.shape(c, r, [[112, 218], [160, 192], [260, 192], [308, 218], [260, 246], [160, 246]], '#a9a2b4', 6); [140, 175, 210, 245, 280].forEach((x, i) => K.blob(c, r, x, 219, 7, 7, i % 2 ? RED : YELLOW, 3)); c.restore(); K.shape(c, r, D, null, 7); L.plaque(c, 8320, 210, 62, 130, 40, 'HANGAR 18', { size: 18, spacing: 1, fill: '#e8dfc4' });
  }

  Object.assign(window.minijeux, { CASSETTE, cassette, bande, motif, neige, k7, telephone, MANDELA, mandela, chose, FAUTEUIL, fauteuil, ZONE, zone51, jambes, cactus, jumelles, lumiereZone, projecteur, iris, hangar });
})();
