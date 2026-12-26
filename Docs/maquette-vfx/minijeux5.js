// Les événements en mini-jeux, lot 5 (demande de Loïc du 24 décembre 2026, 13 h 20) : Aux Frontières du Champ. Suite de minijeux4.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames5.cs. Règles : Rules/Flow/LiveGame5.cs. Les places en capitales sont recopiées dans le C#.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW;
  const OS = '#f3ead0', LAITON = '#d9a531', TAU = Math.PI * 2;
  const lerp = (a, b, t) => a + (b - a) * t;
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };
  const alpha = (c, a, fn) => { c.save(); c.globalAlpha = a; fn(); c.restore(); };

  // ================================================================== AUX FRONTIÈRES DU CHAMP
  // un champ la nuit, sous une lune énorme : au fond, six morceaux de décor à part ; devant, un pré vide, pour le troupeau
  // cx, le sol, la largeur et la hauteur de l'image
  const CHAMP = {
    noms: ['grange', 'silo', 'cabane', 'meule', 'epouvantails', 'camion'],
    places: [[300, 600, 460, 370], [650, 556, 150, 330], [930, 566, 150, 220], [1440, 590, 300, 210], [1205, 742, 410, 300], [1690, 806, 410, 270]]
  };
  // le blé : des rangs qui fuient vers le fond, des épis au premier plan
  function ble(c, r, y0, y1) {
    P.forme(c, r, [[-20, y0 + 16], [420, y0 + 4], [960, y0 - 8], [1500, y0 + 2], [1940, y0 + 14], [1940, y1 + 20], [-20, y1 + 20]], '#d8bd74', '#a08f4e', 5);
    c.save(); c.beginPath(); c.rect(0, y0 - 6, 1920, y1 - y0 + 10); c.clip();
    for (let i = -14; i <= 14; i++) { const x0 = 960 + i * 62, x1 = 960 + i * 330; alpha(c, 0.3, () => { K.line(c, r, [[x0, y0 + 6], [lerp(x0, x1, 0.4), lerp(y0, y1, 0.4)], [x1, y1]], 3 + Math.abs(i) * 0.12, '#6f6434', 2.4); }); }
    for (let i = 0; i < 520; i++) { const u = Math.pow(r(), 0.75), y = lerp(y0 + 14, y1, u), x = r() * 1920, s = 5 + 20 * u; alpha(c, 0.42, () => { K.line(c, r, [[x, y], [x + (r() - 0.5) * s * 0.5, y - s]], 1.4 + 1.5 * u, r() < 0.45 ? '#f2dd9c' : '#746936', 1); }); }
    c.restore();
  }
  // le cercle dans le blé, vu de biais : un grand rond, une croix, trois petits
  function cercle(c, r, cx, cy, s) {
    at(c, cx, cy, 1, () => { c.scale(s, s * 0.31); const A = '#f0dca0', B = '#8d7f42';
      const rond = (x, y, q, ep) => { K.ring(c, r, x, y, q, q, q - ep, q - ep, A, 5); for (let i = 0; i < q / 3; i++) { const a = r() * TAU, d = q - ep * (0.2 + 0.6 * r()); alpha(c, 0.6, () => K.line(c, r, arc(x, y, d, d, a, a + 0.25, 4), 2.4, B, 0.5)); } };
      rond(0, 0, 200, 40); rond(0, 0, 96, 26); K.blob(c, r, 0, 0, 36, 36, A, 5);
      [0, TAU / 3, TAU * 2 / 3].forEach(a => { const x = Math.cos(a), y = Math.sin(a); K.shape(c, r, [[x * 198 - y * 12, y * 198 + x * 12], [x * 262 - y * 12, y * 262 + x * 12], [x * 262 + y * 12, y * 262 - x * 12], [x * 198 + y * 12, y * 198 - x * 12]], A, 5); K.blob(c, r, x * 296, y * 296, 38, 38, A, 5); }); });
  }
  function champ(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    P.ciel(c, 0, 520, [[0, '#1c2d63'], [0.45, '#3a5c9a'], [0.8, '#8aa6bd'], [1, '#e3d9ac']]); P.etoiles(c, r, 190, 0, 60, 1920, 360);
    // une lune énorme, posée derrière les collines
    P.lune(c, r, 1118, 306, 122, { croissant: 0, halo: '240,236,200' }); [[1080, 276, 20, 15], [1152, 330, 27, 20], [1108, 352, 14, 10], [1162, 264, 11, 9]].forEach(k => K.blob(c, r, k[0], k[1], k[2], k[3], '#ddd0a6', 0));
    [[770, 300, 330, 34, 0.5], [1590, 236, 420, 46, 0.62], [860, 360, 260, 22, 0.42], [60, 250, 260, 34, 0.45], [1460, 372, 300, 24, 0.4]].forEach(n => { const m = document.createElement('canvas'); m.width = n[2] * 1.5; m.height = 130; const q = m.getContext('2d'); [[0, 1, 0], [-0.26, 0.62, 5], [0.28, 0.66, 7], [0.02, 0.5, -8]].forEach(k => { q.fillStyle = '#c9d6e2'; q.beginPath(); q.ellipse(m.width / 2 + k[0] * n[2], 64 + k[2], n[2] * k[1] / 2, n[3] * (0.32 + 0.3 * k[1]), 0, 0, TAU); q.fill(); }); q.globalCompositeOperation = 'destination-in'; const g = q.createLinearGradient(0, 64 - n[3], 0, 64 + n[3]); g.addColorStop(0, 'rgba(0,0,0,1)'); g.addColorStop(0.5, 'rgba(0,0,0,0.75)'); g.addColorStop(1, 'rgba(0,0,0,0)'); q.fillStyle = g; q.fillRect(0, 0, m.width, 130); alpha(c, n[4], () => c.drawImage(m, n[0] - m.width / 2, n[1] - 64)); });
    // la version officielle : un ballon-sonde
    at(c, 1318, 236, 1, () => { K.line(c, r, [[0, 26], [3, 60]], 2.5, INK, 1); K.blob(c, r, 0, 0, 21, 25, OS, 4); alpha(c, 0.4, () => K.blob(c, r, 7, 6, 10, 15, '#8c94ae', 0)); K.shape(c, r, [[-3, 24], [5, 24], [1, 32]], RED, 2.5); box(c, r, -6, 60, 12, 73, RED, 3); });
    P.collines(c, r, 470, 110, [0.35, 0.9, 0.5, 0.75, 0.3, 0.6, 0.45], '#6d8f98', '#55757a', 5, 560); P.brume(c, 420, 500, '226,222,190', 0, 0.45);
    P.collines(c, r, 494, 60, [0.7, 0.25, 0.6, 0.2, 0.65, 0.3, 0.8], '#4f7a68', '#3d6152', 5, 580);
    [[18, 90], [70, 120], [122, 84], [792, 66], [838, 88], [1572, 74], [1622, 104], [1676, 128], [1734, 96], [1800, 134], [1868, 110], [1912, 84]].forEach((q, i) => P.arbre(c, r, q[0], 502, q[1], { sapin: 1, fill: i % 2 ? '#3a6156' : '#31544d', lw: 4 }));
    ble(c, r, 504, 1080);
    // un chemin de terre qui part de la grange, une clôture, le cercle
    const courbe = u => [300 + 190 * Math.sin(u * 2.5) + 60 * u, lerp(592, 1096, Math.pow(u, 1.25))], larg = u => lerp(44, 150, u), bord = (m, k) => { const o = []; for (let i = 0; i <= 26; i++) { const q = courbe(i / 26); o.push([q[0] + m * larg(i / 26) * k, q[1]]); } return o; };
    P.forme(c, r, bord(-1, 1).concat(bord(1, 1).reverse()), '#dcc796', '#b99e66', 0); alpha(c, 0.55, () => { [-1, 1].forEach(m => { K.line(c, r, bord(m, 1), 3.5, '#8d7446', 3); K.line(c, r, bord(m, 0.46), 9, '#a98e58', 3); }); }); for (let i = 0; i < 46; i++) { const u = r(), q = courbe(u); alpha(c, 0.5, () => K.blob(c, r, q[0] + (r() - 0.5) * larg(u) * 1.6, q[1], 2 + 4 * u, 1.4 + 2.4 * u, '#8d7446', 0)); }
    const pieux = [[1560, 566], [1650, 570], [1740, 576], [1830, 582], [1920, 590]]; pieux.forEach((p, i) => { if (i) [16, 34].forEach(d => K.line(c, r, [[pieux[i - 1][0], pieux[i - 1][1] - d], [p[0], p[1] - d]], 7, INK, 1.5)); }); pieux.forEach((p, i) => { if (i) [16, 34].forEach(d => K.line(c, r, [[pieux[i - 1][0], pieux[i - 1][1] - d], [p[0], p[1] - d]], 3.4, '#c9b28a', 1.5)); K.shape(c, r, [[p[0] - 6, p[1]], [p[0] + 6, p[1]], [p[0] + 5, p[1] - 48], [p[0], p[1] - 56], [p[0] - 5, p[1] - 48]], '#c9b28a', 4); });
    cercle(c, r, 646, 868, 0.62);
    P.herbe(c, r, 0, 930, 1920, 1010, 150, '#7b6d36', 30);
    P.lumiere(c, { ombre: '#1a2352', force: 0.2, haut: 0.08, bas: 0.16, feux: [{ x: 1118, y: 306, r: 900, k: 1, c: '255,246,206', a: 0.16 }, { x: 960, y: 720, r: 1100, k: 0.85, sy: 0.45, c: '255,240,190', a: 0.1 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.3, 960, 560, 860, 1400);
  }
  const planches = (c, r, x0, y0, x1, y1, n, col) => { for (let i = 1; i < n; i++) { const x = lerp(x0, x1, i / n); K.line(c, r, [[x, y0], [x + (r() - 0.5) * 4, y1]], 3, col, 1.4); } for (let i = 0; i < n * 1.4; i++) { const x = x0 + r() * (x1 - x0), y = y0 + r() * (y1 - y0 - 24); alpha(c, 0.5, () => K.line(c, r, [[x, y], [x + 1, y + 10 + r() * 24]], 2, col, 0.8)); } };
  const clair = (c, pts, r, a) => { c.save(); K.wobblyPath(c, pts, r, 1, true); c.clip(); const g = c.createLinearGradient(0, 0, 0, 1); c.globalAlpha = a; c.fillStyle = g; c.restore(); };
  // la grange (460 x 370) : un toit brisé, des planches rouges, une porte ouverte sur le noir, et l'affiche
  function grange(c, r) {
    P.ombre(c, 232, 356, 226, 18, 0.55); const corps = [[34, 356], [34, 176], [84, 84], [230, 26], [376, 84], [426, 176], [426, 356]];
    P.forme(c, r, corps, '#c9452f', '#8e2d25', 8); c.save(); K.wobblyPath(c, corps, r, 1, true); c.clip(); planches(c, r, 34, 30, 426, 352, 15, '#6d1f1d'); alpha(c, 0.35, () => { c.fillStyle = '#2a1030'; c.fillRect(34, 26, 80, 340); }); c.restore();
    // le toit, en deux pans de chaque côté
    [[[14, 188], [70, 72], [100, 84], [44, 194]], [[70, 72], [230, 6], [390, 72], [376, 96], [230, 38], [84, 96]], [[446, 188], [390, 72], [360, 84], [416, 194]]].forEach(p => P.forme(c, r, p, '#5b6a8c', '#39456a', 7));
    // le grenier : une fenêtre, un peu de foin, un crochet
    box(c, r, 194, 88, 266, 146, '#1a1420', 6); K.shape(c, r, [[198, 146], [204, 124], [222, 132], [236, 118], [252, 130], [262, 146]], YELLOW, 4); K.line(c, r, [[230, 60], [230, 78]], 5, INK, 0.6);
    // la porte
    P.forme(c, r, [[150, 356], [150, 190], [300, 190], [300, 356]], '#221727', '#0f0a16', 7); alpha(c, 0.5, () => { K.shape(c, r, [[156, 352], [176, 330], [228, 336], [268, 326], [296, 352]], '#8a6a35', 0); });
    const bat = [[298, 356], [298, 190], [346, 198], [346, 362]]; P.forme(c, r, bat, '#d8553c', '#a13427', 6); K.line(c, r, [[302, 198], [342, 354]], 9, OS, 1); K.line(c, r, [[342, 206], [302, 350]], 9, OS, 1); K.shape(c, r, bat, null, 6);
    [[150, 190, 150, 356], [150, 190, 300, 190]].forEach(l => { K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 13, INK, 1); K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 7, OS, 1); });
    // l'affiche : une chose floue, et une promesse
    at(c, 92, 262, 1, () => { box(c, r, -44, -58, 44, 58, '#2d4a72', 5); c.save(); c.beginPath(); c.rect(-41, -55, 82, 84); c.clip(); P.lueur(c, 6, -16, 40, '190,220,240', 0.6); c.filter = 'blur(2px)'; K.shape(c, r, [[-24, -12], [-8, -24], [16, -25], [30, -13], [16, -5], [-10, -4]], '#121826', 0); K.blob(c, r, 3, -26, 11, 8, '#121826', 0); c.filter = 'none'; for (let i = 0; i < 6; i++) K.shape(c, r, [[-44 + i * 16, 30], [-36 + i * 16, 8 + (i % 3) * 5], [-28 + i * 16, 30]], '#16261f', 0); c.restore(); L.txt(c, 'ON VERRA', 0, 37, 15, { font: L.TITLE, color: OS }); L.txt(c, 'BIEN', 0, 50, 13, { font: L.TITLE, color: OS }); [[-40, -54], [40, -54]].forEach(q => K.blob(c, r, q[0], q[1], 3, 3, LAITON, 2)); }, -0.05);
    K.shape(c, r, corps, null, 4); P.herbe(c, r, 26, 348, 434, 362, 40, '#6d6130', 20);
  }
  // le silo (150 x 330)
  function silo(c, r) {
    P.ombre(c, 78, 318, 66, 11, 0.55); const g = [16, 0, 134, 0]; P.forme(c, r, [[20, 316], [20, 70], [130, 70], [130, 316]], '#e6ddc6', '#76809a', 7, g); [106, 150, 194, 238, 282].forEach(y => K.line(c, r, arc(75, y - 4, 55, 9, Math.PI * 0.03, Math.PI * 0.97, 10), 3.5, '#5d6680', 1));
    P.forme(c, r, [[16, 74]].concat(arc(75, 74, 59, 62, Math.PI, TAU, 14)), '#e8bd52', '#a9762a', 7, g); [-0.5, 0, 0.5].forEach(k => K.line(c, r, [[75 + k * 100, 72], [75 + k * 52, 24]], 3, '#7d5620', 1)); K.blob(c, r, 75, 12, 7, 7, RED, 4);
    [40, 58].forEach(x => K.line(c, r, [[x, 84], [x, 312]], 4.5, INK, 0.8)); for (let y = 96; y < 312; y += 21) K.line(c, r, [[40, y], [58, y]], 4, INK, 0.6); P.herbe(c, r, 12, 310, 138, 324, 14, '#6d6130', 18);
  }
  // la cabane au fond du jardin (150 x 220)
  function cabane(c, r) {
    P.ombre(c, 78, 208, 66, 11, 0.55); P.forme(c, r, [[24, 206], [24, 62], [126, 44], [126, 206]], '#a87446', '#6c4329', 7); planches(c, r, 24, 58, 126, 202, 5, '#4a2c1c');
    P.forme(c, r, [[10, 72], [10, 52], [138, 24], [142, 46]], '#5b6a8c', '#39456a', 6); const po = [[42, 206], [42, 84], [108, 74], [108, 206]]; P.forme(c, r, po, '#c08a56', '#8a5a34', 6); [58, 75, 92].forEach(x => K.line(c, r, [[x, 84], [x, 202]], 2.6, '#5a3822', 1)); K.line(c, r, [[46, 180], [104, 176]], 7, '#7a4d2d', 1);
    c.save(); c.translate(75, 112); c.rotate(-0.4); c.beginPath(); c.arc(0, 0, 15, 0, TAU); c.fillStyle = '#17111c'; c.fill(); c.beginPath(); c.arc(7, -3, 12, 0, TAU); c.fillStyle = '#b9834f'; c.fill(); c.restore(); K.blob(c, r, 99, 142, 5, 5, LAITON, 3); K.shape(c, r, po, null, 4); P.herbe(c, r, 16, 200, 134, 214, 14, '#6d6130', 18);
  }
  // la meule (300 x 210), une fourche plantée dedans
  function meule(c, r) {
    P.ombre(c, 150, 198, 138, 14, 0.55); at(c, 214, 74, 1, () => { K.line(c, r, [[0, 40], [16, -64]], 11, INK, 0.8); K.line(c, r, [[0, 40], [16, -64]], 6, '#a87446', 0.8); }, 0.1);
    const m = [[12, 196], [22, 142], [44, 96], [82, 54], [130, 32], [178, 36], [224, 62], [258, 106], [280, 152], [288, 196]]; P.forme(c, r, m, '#f0cd6e', '#b98a34', 8); c.save(); K.wobblyPath(c, m, r, 1, true); c.clip();
    for (let i = 0; i < 150; i++) { const x = 16 + r() * 268, y = 40 + r() * 156, s = 12 + r() * 20, d = (x - 150) / 150; K.line(c, r, [[x, y], [x + d * s * 0.8, y + s * 0.8]], 2.4, r() < 0.4 ? '#fbe7a6' : '#8f6424', 1); } alpha(c, 0.32, () => { c.fillStyle = '#3a2a50'; c.beginPath(); c.moveTo(0, 210); c.lineTo(0, 0); c.lineTo(70, 20); c.lineTo(40, 210); c.fill(); }); c.restore(); K.shape(c, r, m, null, 6);
    [[24, 194, 4, 206], [70, 198, 50, 208], [210, 198, 232, 208], [274, 192, 298, 204]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 4, '#e2b956', 1)); P.herbe(c, r, 6, 194, 294, 206, 22, '#6d6130', 18);
  }
  // les deux épouvantails (410 x 300, la lueur de leurs lampes comprise) : costume noir, cravate, lampe de poche ; l'un des deux a les cheveux rouges. Ils se penchent toujours un peu vers la fausse vache
  function epouvantails(c, r) {
    c.save(); c.translate(45, 0);
    const un = (x, h, chev, m, cravate) => at(c, x, 0, 1, () => {
      const y = 292 - h; P.ombre(c, 0, 288, 46, 8, 0.6); K.line(c, r, [[0, 290], [0, y + 60]], 15, INK, 1); K.line(c, r, [[0, 290], [0, y + 60]], 9, '#a87446', 1);
      // le manteau, deux manches raides, la paille aux poignets
      const paille = (px, py, a) => { for (let i = -3; i <= 3; i++) K.line(c, r, [[px, py], [px + Math.cos(a + i * 0.2) * 20, py + Math.sin(a + i * 0.2) * 20]], 4, i % 2 ? '#f0cd6e' : '#c0913c', 0.6); };
      paille(m * 66, y + 118, m > 0 ? 0.3 : Math.PI - 0.3); paille(-m * 60, y + 92, m > 0 ? Math.PI + 0.2 : -0.2);
      [[m, 66, 118], [-m, 60, 92]].forEach(q => { K.line(c, r, [[q[0] * 14, y + 84], [q[0] * q[1], y + q[2]]], 37, INK, 0.8); K.line(c, r, [[q[0] * 14, y + 84], [q[0] * q[1], y + q[2]]], 28, '#2c2836', 0.8); });
      const M = [[-34, y + 72], [34, y + 72], [42, y + 150], [50, y + 214], [22, y + 206], [0, y + 216], [-22, y + 206], [-50, y + 214], [-42, y + 150]]; P.forme(c, r, M, '#3a3546', '#17141d', 7);
      K.shape(c, r, [[-15, y + 70], [15, y + 70], [0, y + 126]], OS, 4); K.shape(c, r, [[-5, y + 76], [5, y + 76], [7, y + 112], [0, y + 122], [-7, y + 112]], cravate, 3); K.line(c, r, [[-15, y + 70], [-2, y + 134], [0, y + 206]], 4, '#5d5670', 0.8); K.line(c, r, [[15, y + 70], [2, y + 134]], 4, '#5d5670', 0.8); [150, 172].forEach(d => K.blob(c, r, 8, y + d, 3.4, 3.4, LAITON, 1.5));
      K.shape(c, r, [[-30, y + 98], [-14, y + 96], [-14, y + 110], [-30, y + 112]], OS, 3); K.blob(c, r, -25, y + 103, 2.6, 3, INK, 0); K.line(c, r, [[-20, y + 102], [-16, y + 102]], 2, BLUE, 0.2); K.line(c, r, [[-20, y + 106], [-16, y + 106]], 2, BLUE, 0.2);
      // la tête : un sac de toile, deux croix, une bouche cousue
      const T = K.ellipsePts(0, y + 38, 29, 33, 20); P.forme(c, r, T, '#e8d3a2', '#b9945c', 6); [-11, 11].forEach(e => { K.line(c, r, [[e - 5, y + 29], [e + 5, y + 39]], 4.5, INK, 0.4); K.line(c, r, [[e + 5, y + 29], [e - 5, y + 39]], 4.5, INK, 0.4); }); K.line(c, r, [[-12, y + 53], [12, y + 52]], 3.4, INK, 0.6); [-8, 0, 8].forEach(e => K.line(c, r, [[e, y + 48], [e, y + 57]], 3, INK, 0.4)); K.line(c, r, [[-13, y + 68], [13, y + 68]], 7, '#a87446', 0.8);
      if (chev) { [[-1, 1], [1, 1]].forEach(q => { const p = []; for (let i = 0; i <= 5; i++) p.push([q[0] * (30 + (i % 2 ? 9 : 2)), y + 14 + i * 10]); K.shape(c, r, [[q[0] * 4, y + 2], [q[0] * 24, y + 8]].concat(p).concat([[q[0] * 21, y + 56], [q[0] * 20, y + 26], [q[0] * 4, y + 14]]), '#d8502c', 4.5); }); K.line(c, r, [[-18, y + 10], [-24, y + 40]], 2.5, '#f08a4e', 1); K.line(c, r, [[18, y + 10], [25, y + 38]], 2.5, '#f08a4e', 1); }
      else { const p = [[-30, y + 32]]; for (let i = 0; i <= 8; i++) { const a = Math.PI + i / 8 * Math.PI; p.push([Math.cos(a) * (i % 2 ? 40 : 30), y + 30 + Math.sin(a) * (i % 2 ? 40 : 32)]); } p.push([30, y + 32], [16, y + 17], [-4, y + 21], [-18, y + 15]); K.shape(c, r, p, '#5a3a24', 4.5); }
      // la lampe de poche, au bout de la manche
      at(c, m * 78, y + 122, 1, () => { box(c, r, -20, -7, 10, 7, '#5b6a8c', 4); K.shape(c, r, [[10, -7], [22, -12], [22, 12], [10, 7]], LAITON, 4); }, m > 0 ? 0.32 : Math.PI - 0.32);
    });
    un(92, 280, false, -1, RED); un(228, 256, true, 1, BLUE); [[16, 144], [304, 168]].forEach(q => { P.lueur(c, q[0], q[1], 44, '255,236,160', 0.75); K.blob(c, r, q[0] + (q[0] < 100 ? -7 : 7), q[1] + 2, 3.6, 7, '#fff6cf', 0); });
    P.herbe(c, r, 60, 282, 262, 296, 20, '#6d6130', 20); c.restore();
  }
  // le vieux camion (410 x 270), qui ne roulera plus
  function camion(c, r) {
    P.ombre(c, 206, 252, 196, 16, 0.6); const S0 = '#7fae96', S1 = '#4a7566';
    // le plateau et sa botte de foin
    P.forme(c, r, [[218, 92], [312, 84], [316, 150], [218, 150]], '#f0cd6e', '#b98a34', 6); for (let i = 0; i < 26; i++) { const x = 222 + r() * 86, y = 94 + r() * 48; K.line(c, r, [[x, y], [x + 9, y + 3]], 2.4, r() < 0.4 ? '#fbe7a6' : '#8f6424', 0.6); } [246, 284].forEach(x => K.line(c, r, [[x, 90], [x + 1, 148]], 3.5, RED, 0.8));
    P.forme(c, r, [[196, 134], [396, 134], [392, 206], [196, 206]], S0, S1, 7); [156, 178].forEach(y => K.line(c, r, [[204, y], [388, y]], 3.5, '#33564a', 1.2)); K.line(c, r, [[194, 134], [398, 134]], 11, INK, 0.8); K.line(c, r, [[194, 134], [398, 134]], 5, '#a9d0b8', 0.8);
    // la cabine et le capot rond
    P.forme(c, r, [[196, 206], [196, 72], [186, 56], [122, 54], [104, 66], [86, 126], [34, 138], [16, 156], [14, 206]], S0, S1, 8); P.forme(c, r, [[182, 118], [182, 74], [126, 74], [108, 118]], '#2b3a5e', '#5d7ba4', 6); alpha(c, 0.7, () => { K.line(c, r, [[134, 108], [148, 80]], 5, '#dce8f2', 0.6); K.line(c, r, [[150, 110], [160, 90]], 4, '#dce8f2', 0.6); });
    K.line(c, r, [[190, 126], [188, 200], [112, 200], [104, 128]], 3.5, '#33564a', 1); K.line(c, r, [[166, 142], [180, 142]], 6, OS, 0.5); K.line(c, r, [[40, 150], [98, 142]], 4, '#a9d0b8', 1);
    [160, 172, 184].forEach(y => K.line(c, r, [[16, y], [34, y - 1]], 4, INK, 0.6)); K.blob(c, r, 44, 170, 15, 16, '#d9d3c0', 6); K.blob(c, r, 41, 166, 5, 5, '#fffdf4', 0); K.line(c, r, [[4, 208], [58, 208]], 13, INK, 0.6); K.line(c, r, [[4, 208], [58, 208]], 7, '#c9c1b0', 0.6);
    K.shape(c, r, [[30, 196], [44, 186], [58, 196], [48, 200]], '#a8562c', 0); K.shape(c, r, [[250, 204], [270, 190], [296, 204]], '#a8562c', 0);
    [[96, 0], [322, 1]].forEach(q => { const x = q[0]; K.shape(c, r, arc(x, 214, 48, 46, Math.PI, TAU, 12), S1, 6); K.blob(c, r, x, 224, 35, 33, '#221d28', 7); K.blob(c, r, x, 224, 17, 16, '#c9c1b0', 5); K.blob(c, r, x, 224, 5, 5, INK, 0); }); K.shape(c, r, [[60, 252], [66, 242], [124, 242], [132, 252]], '#221d28', 4);
    // une poule dort sur le toit
    at(c, 150, 54, 1, () => { K.shape(c, r, [[-22, 0], [-26, -14], [-34, -24], [-16, -20], [4, -16], [10, -30], [20, -34], [28, -26], [26, -8], [14, 0]], OS, 4.5); K.shape(c, r, [[12, -32], [14, -40], [18, -35], [22, -41], [25, -33]], RED, 3); K.shape(c, r, [[27, -26], [36, -22], [27, -19]], LAITON, 3); K.line(c, r, [[18, -27], [23, -26]], 3, INK, 0.3); K.line(c, r, [[-14, -10], [2, -8]], 3, INK, 0.8); });
    P.herbe(c, r, 10, 244, 400, 262, 34, '#6d6130', 22);
  }
  // ------------------------------------------------------------------ le troupeau. Une vache regarde à droite, ses pattes à 8 px du bas de l'image ; robe : 0 noire, 1 brune
  const N = '#17142b', LIS = '#7f8fc4', RO = '#f0b8a0', POIL = '#fffaf0', SABOT = '#3b3443', ROBE = ['#3b3443', '#a8562c'];
  const TACHES = [[[52, 70], [112, 66], [124, 104], [96, 132], [60, 120]], [[150, 120], [196, 110], [214, 150], [176, 172], [146, 156]], [[214, 60], [262, 62], [270, 100], [232, 108]], [[30, 150], [62, 146], [70, 190], [30, 200]]];
  function corpsVache(c, r, robe, couchee) {
    const TA = ROBE[robe], dos = couchee ? 34 : 0; P.ombre(c, 172, 240 - (couchee ? 14 : 0), 150, 14, 0.6);
    if (!couchee) { [[62, 0], [98, 1], [218, 0], [250, 1]].forEach(q => { const x = q[0], b = q[1] ? 236 : 242; P.forme(c, r, [[x - 14, 160], [x + 14, 160], [x + 11, b - 12], [x - 11, b - 12]], q[1] ? '#d9ccb0' : '#fbf5e4', q[1] ? '#a99a86' : '#c9bda4', 6); K.shape(c, r, [[x - 13, b - 14], [x + 13, b - 14], [x + 16, b], [x - 16, b]], SABOT, 5); }); K.shape(c, r, [[138, 176], [186, 176], [180, 200], [144, 200]], RO, 5); [150, 172].forEach(x => K.line(c, r, [[x, 200], [x, 209]], 6, RO, 0.4)); }
    // la queue, le corps, les taches
    const Q = [[36, 92 + dos], [14, 128 + dos], [22, 176 + dos * 0.6], [12, 196 + dos * 0.5]]; K.line(c, r, Q, 9, INK, 1); K.line(c, r, Q, 4.5, '#fbf5e4', 1); K.shape(c, r, [[4, 194 + dos * 0.5], [20, 190 + dos * 0.5], [22, 216 + dos * 0.4], [10, 222 + dos * 0.4], [2, 210 + dos * 0.4]], TA, 4);
    const B = [[34, 100 + dos], [54, 78 + dos], [120, 74 + dos], [190, 80 + dos], [246, 70 + dos], [276, 92 + dos], [280, 150 + dos], [262, 184 + dos], [180, 194 + dos], [90, 192 + dos], [44, 180 + dos], [30, 140 + dos]]; P.forme(c, r, B, POIL, '#cdbfa6', 8);
    c.save(); K.wobblyPath(c, B, r, 1, true); c.clip(); TACHES.forEach(p => K.shape(c, r, p.map(q => [q[0], q[1] + dos]), TA, 0)); c.restore(); K.shape(c, r, B, null, 6);
    if (couchee) { [[70, 214], [214, 216]].forEach(q => P.forme(c, r, [[q[0] - 34, q[1] - 14], [q[0] + 30, q[1] - 16], [q[0] + 58, q[1]], [q[0] + 54, q[1] + 12], [q[0] - 30, q[1] + 12]], '#fbf5e4', '#c9bda4', 6)); K.shape(c, r, [[262, 214], [280, 214], [282, 230], [264, 230]], SABOT, 4); K.shape(c, r, [[120, 214], [138, 212], [140, 228], [122, 228]], SABOT, 4); }
  }
  const clochette = (c, r, y) => { K.line(c, r, arc(0, y, 36, 30, Math.PI * 0.14, Math.PI * 0.86, 10), 8, RED, 0.8); K.shape(c, r, [[-12, y + 26], [12, y + 26], [16, y + 48], [-16, y + 48]], LAITON, 5); K.blob(c, r, 0, y + 50, 4, 4, INK, 0); };
  // la tête, tournée vers nous : elle a tout vu et ne dira rien. o.mx, o.my : où elle regarde ; o.vide : un masque, sans rien dedans ; o.nue : sans sa clochette ; o.brin : une fleur au coin du mufle
  function teteVache(c, r, robe, o) {
    const TA = ROBE[robe]; o = o || {}; const mx = o.mx === undefined ? 3 : o.mx, my = o.my || 0;
    [[-1, 1], [1, 1]].forEach(m => { K.shape(c, r, [[m[0] * 26, -30], [m[0] * 34, -52], [m[0] * 46, -60], [m[0] * 42, -40], [m[0] * 36, -24]], '#e0d3b4', 5); K.shape(c, r, [[m[0] * 28, -22], [m[0] * 62, -30], [m[0] * 70, -16], [m[0] * 56, -4], [m[0] * 30, -8]], TA, 6); K.shape(c, r, [[m[0] * 38, -20], [m[0] * 60, -22], [m[0] * 58, -12], [m[0] * 38, -12]], RO, 0); });
    const T = [[-32, -34], [0, -42], [32, -34], [37, 0], [30, 34], [0, 42], [-30, 34], [-37, 0]]; P.forme(c, r, T, POIL, '#ddcfb6', 7); c.save(); K.wobblyPath(c, T, r, 1, true); c.clip(); K.shape(c, r, [[-40, -44], [-4, -44], [-8, 6], [-40, 14]], TA, 0); c.restore(); K.shape(c, r, T, null, 5);
    P.forme(c, r, K.ellipsePts(0, 40, 34, 22, 20), RO, '#d38f7c', 6); [-12, 12].forEach(x => K.blob(c, r, x, 36, 4.6, 5.6, INK, 0)); K.line(c, r, [[-15, 50], [0, 54], [15, 50]], 3.5, INK, 0.8);
    [-17, 17].forEach(x => { if (o.vide) { K.blob(c, r, x, -8, 11, 11, '#100d18', 4); return; } K.blob(c, r, x, -8, 10, 11, '#fffdf6', 4); K.blob(c, r, x + mx, -6 + my, 4.6, 5.4, INK, 0); K.line(c, r, [[x - 10, -14], [x + 10, -14]], 5, INK, 0.4); });
    if (o.brin) { K.line(c, r, [[-18, 52], [-40, 64], [-46, 60]], 3.5, '#7f9a4a', 0.6); K.blob(c, r, -46, 60, 5, 5, YELLOW, 2.5); }
    if (!o.nue) clochette(c, r, 44);
  }
  function vache(c, r, robe, couchee) { corpsVache(c, r, robe, couchee); at(c, 292, 88 + (couchee ? 31 : 0), 1, () => teteVache(c, r, robe, { brin: !couchee })); P.herbe(c, r, 24, 234, 330, 248, 28, '#6d6130', 22); }

  // --- la chose, dessous : un bras noir, long et mou, une main à quatre doigts et un pouce
  const brasNoir = (c, r, pts, w) => { K.line(c, r, pts, w + 5, '#0d0b1a', 0.6); K.line(c, r, pts, w, N, 0.6); alpha(c, 0.9, () => K.line(c, r, pts.map(q => [q[0] - w * 0.26, q[1] - w * 0.26]), 2.6, LIS, 0.8)); };
  const mainNoire = (c, r, x, y, a, doigts) => at(c, x, y, 1, () => { doigts.forEach(d => { K.line(c, r, [[0, 0], [Math.cos(d[0]) * d[1] * 0.6, Math.sin(d[0]) * d[1] * 0.6], [Math.cos(d[0] + (d[2] || 0)) * d[1], Math.sin(d[0] + (d[2] || 0)) * d[1]]], 8, N, 0.4); }); K.blob(c, r, 0, 0, 11, 12, N, 0); }, a);
  // sa tête à elle : un œuf noir, deux yeux blancs
  const teteNoire = (c, r, x, y, s, mx) => at(c, x, y, s, () => { K.blob(c, r, 0, 0, 40, 50, N, 0); alpha(c, 0.9, () => K.line(c, r, arc(0, 0, 40, 50, Math.PI * 1.55, Math.PI * 2.14, 12), 4.5, LIS, 1)); [-17, 17].forEach(d => { P.lueur(c, d + (mx || 0), -2, 28, '235,245,255', 0.55); K.blob(c, r, d + (mx || 0), -2, 8.5, 10, '#fbfdff', 0); }); });
  // une fermeture éclair ouverte, le noir dedans
  function fermeture(c, r, pts, large) { const g = pts.map(q => [q[0] - large(q[2]), q[1]]), d = pts.map(q => [q[0] + large(q[2]), q[1]]).reverse(); K.shape(c, r, g.concat(d), N, 5); [g, d].forEach(l => { for (let i = 1; i < l.length; i++) for (let k = 0; k < 4; k++) { const u = k / 4, x = lerp(l[i - 1][0], l[i][0], u), y = lerp(l[i - 1][1], l[i][1], u); K.blob(c, r, x, y, 2.6, 2.6, LAITON, 0); } }); }
  const zip = (c, r, pts) => { K.line(c, r, pts, 6, INK, 0.6); K.line(c, r, pts, 2.4, LAITON, 0.6); };
  const ouverte = (c, r) => fermeture(c, r, [[222, 106, 0], [220, 122, 0.8], [222, 140, 1], [226, 158, 0.6], [228, 170, 0]], u => 13 * u);

  // la fausse vache, quand elle se trahit. Debout (360 x 370) : sur ses pattes de derrière, une main au-dessus des yeux, l'autre sur la hanche
  function vacheDebout(c, r, robe) {
    const TA = ROBE[robe]; P.ombre(c, 182, 358, 92, 12, 0.6);
    K.line(c, r, [[248, 250], [296, 276], [292, 316], [306, 330]], 9, INK, 1); K.line(c, r, [[248, 250], [296, 276], [292, 316], [306, 330]], 4.5, '#fbf5e4', 1); K.shape(c, r, [[298, 324], [314, 326], [318, 350], [304, 354], [294, 340]], TA, 4);
    [[142, -1], [222, 1]].forEach(q => { const x = q[0]; P.forme(c, r, [[x - 24, 262], [x + 24, 262], [x + 20, 318], [x + 24, 346], [x - 24, 346], [x - 20, 318]], '#fbf5e4', '#c9bda4', 7); K.line(c, r, [[x - 18, 324], [x, 329], [x + 17, 323]], 3, '#a99a86', 0.8); K.shape(c, r, [[x - 24, 342], [x + 24, 342], [x + 28 + 6 * q[1], 362], [x - 28 + 6 * q[1], 362]], SABOT, 5); });
    const B = [[132, 124], [112, 170], [102, 226], [114, 274], [150, 292], [214, 292], [250, 274], [262, 226], [252, 170], [232, 124]]; P.forme(c, r, B, POIL, '#cdbfa6', 8);
    c.save(); K.wobblyPath(c, B, r, 1, true); c.clip(); [[[100, 146], [140, 138], [152, 178], [126, 204], [100, 196]], [[222, 206], [268, 190], [270, 262], [236, 270], [214, 240]], [[206, 116], [250, 120], [244, 156], [214, 154]]].forEach(p => K.shape(c, r, p, TA, 0)); c.restore(); K.shape(c, r, B, null, 6);
    K.shape(c, r, [[152, 252], [210, 252], [204, 278], [158, 278]], RO, 5); [166, 181, 196].forEach(x => K.line(c, r, [[x, 278], [x, 289]], 6, RO, 0.4)); zip(c, r, [[181, 158], [182, 200], [181, 244]]); fermeture(c, r, [[182, 158, 0], [181, 172, 0.9], [181, 190, 1], [182, 212, 0]], u => 10 * u);
    // les deux pattes de devant sont des manches
    const manche = (pts, m) => { K.line(c, r, pts, 45, INK, 0.8); K.line(c, r, pts, 34, '#fbf5e4', 0.8); K.shape(c, r, m, SABOT, 5); };
    brasNoir(c, r, [[298, 196], [292, 216], [262, 232]], 15); mainNoire(c, r, 256, 234, 0, [[2.7, 24], [2.9, 27], [3.15, 26], [3.4, 23], [1.6, 17]]); manche([[238, 150], [288, 158], [300, 186]], [[277, 186], [322, 180], [324, 200], [280, 206]]);
    at(c, 184, 80, 1, () => teteVache(c, r, robe, { mx: 4 }));
    brasNoir(c, r, [[70, 118], [80, 82], [134, 52]], 15); mainNoire(c, r, 142, 50, 0, [[-0.16, 44, 0.1], [0.02, 47, 0.12], [0.2, 43, 0.12], [0.4, 35, 0.1], [1.7, 16]]); manche([[128, 152], [76, 160], [70, 126]], [[46, 128], [94, 122], [92, 104], [50, 110]]); P.herbe(c, r, 100, 354, 270, 368, 18, '#6d6130', 20);
  }
  // sans sa tête (360 x 350) : elle la soulève à deux mains pour respirer un peu
  function vacheMasque(c, r, robe) {
    at(c, 0, 100, 1, () => { corpsVache(c, r, robe); K.blob(c, r, 282, 92, 34, 22, '#0d0b1a', 6); }); K.line(c, r, [[284, 196], [286, 166]], 26, N, 0.6);
    at(c, 288, 60, 0.86, () => teteVache(c, r, robe, { vide: 1, nue: 1 }), 0.14); teteNoire(c, r, 286, 146, 0.76, 3);
    brasNoir(c, r, [[258, 192], [232, 148], [250, 98]], 14); mainNoire(c, r, 252, 90, 0, [[-1.2, 22], [-0.8, 25], [-0.4, 25], [0, 22], [2.6, 15]]); brasNoir(c, r, [[308, 192], [344, 152], [330, 104]], 14); mainNoire(c, r, 326, 96, 0, [[-1.9, 22], [-2.3, 25], [-2.7, 25], [-3.1, 22], [0.5, 15]]);
    at(c, 284, 190, 1, () => clochette(c, r, -12)); [[332, 150, 0.1], [336, 164, 0.45]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[0] + Math.cos(q[2]) * 16, q[1] + Math.sin(q[2]) * 16]], 4, '#dfe8ff', 0.6)); P.herbe(c, r, 24, 334, 330, 348, 28, '#6d6130', 22);
  }
  // l'heure (360 x 250) : un bras sort de la fermeture éclair, une montre au poignet
  function vacheMontre(c, r, robe) {
    corpsVache(c, r, robe); ouverte(c, r); at(c, 292, 88, 1, () => teteVache(c, r, robe, { mx: 3, my: 4 }));
    brasNoir(c, r, [[224, 146], [238, 206], [300, 198]], 16); mainNoire(c, r, 326, 198, 0, [[0.2, 22], [0.5, 25], [0.85, 24], [1.2, 21], [-0.9, 14]]); brasNoir(c, r, [[296, 199], [324, 198]], 15);
    K.blob(c, r, 304, 198, 22, 22, LAITON, 5); K.blob(c, r, 304, 198, 15, 15, '#fffdf6', 2.5); K.line(c, r, [[304, 198], [304, 188]], 3.4, INK, 0.2); K.line(c, r, [[304, 198], [311, 201]], 3.4, INK, 0.2); K.line(c, r, [[304, 172], [304, 176]], 6, INK, 0.2); P.herbe(c, r, 24, 234, 330, 248, 28, '#6d6130', 22);
  }
  // le thé (360 x 330) : un bras sort de son dos, avec une tasse, un nuage de vapeur, et le petit doigt en l'air
  function vacheThe(c, r, robe) {
    c.save(); c.translate(0, 80); corpsVache(c, r, robe); ouverte(c, r); at(c, 292, 88, 1, () => teteVache(c, r, robe, { mx: -5, my: -2 }));
    brasNoir(c, r, [[224, 142], [196, 84], [152, 34]], 16); K.line(c, r, arc(116, 4, 13, 12, Math.PI * 0.6, Math.PI * 1.4, 10), 11, INK, 0.4); K.line(c, r, arc(116, 4, 13, 12, Math.PI * 0.6, Math.PI * 1.4, 10), 4.5, '#fffdf6', 0.4);
    K.shape(c, r, [[112, -14], [170, -14], [163, 18], [152, 27], [130, 27], [119, 18]], '#fffdf6', 6); K.shape(c, r, [[116, -2], [166, -2], [164, 6], [118, 6]], BLUE, 0); K.blob(c, r, 141, -14, 28, 6.5, '#8a4a22', 4);
    mainNoire(c, r, 154, 32, 0, [[-2.75, 26], [-2.45, 27], [-2.1, 25], [-0.62, 36], [-1.4, 24]]); [[128, 0], [150, 8]].forEach(q => K.line(c, r, [[q[0], -28], [q[0] + 8, -40], [q[0] - 3, -52 - q[1]], [q[0] + 7, -66 - q[1]]], 4.5, '#f3f6ff', 0.8)); P.herbe(c, r, 24, 234, 330, 248, 28, '#6d6130', 22); c.restore();
  }
  // le costume vide (360 x 180), tombé par terre : quatre manches molles, une tête sans personne
  function costume(c, r, robe) {
    const TA = ROBE[robe]; P.ombre(c, 178, 166, 160, 13, 0.6);
    [[[70, 128], [42, 134], [26, 148]], [[132, 140], [118, 152], [90, 158]], [[212, 138], [226, 150], [244, 158]]].forEach(p => { K.line(c, r, p, 33, INK, 0.8); K.line(c, r, p, 23, '#fbf5e4', 0.8); const e = p[2]; K.blob(c, r, e[0], e[1], 15, 12, SABOT, 5); });
    const B = [[42, 146], [50, 112], [84, 90], [128, 96], [168, 82], [214, 96], [244, 116], [252, 146], [200, 160], [110, 162]]; P.forme(c, r, B, POIL, '#cdbfa6', 8); c.save(); K.wobblyPath(c, B, r, 1, true); c.clip(); [[[60, 96], [112, 88], [118, 118], [78, 128]], [[186, 120], [236, 112], [250, 150], [204, 158]]].forEach(p => K.shape(c, r, p, TA, 0)); c.restore(); K.shape(c, r, B, null, 6);
    K.shape(c, r, [[112, 114], [140, 104], [170, 106], [192, 122], [166, 132], [136, 128]], N, 5); for (let i = 0; i < 14; i++) { const a = i / 14 * TAU; K.blob(c, r, 152 + Math.cos(a) * 40, 118 + Math.sin(a) * 13, 2.6, 2.6, LAITON, 0); }
    at(c, 284, 98, 0.9, () => teteVache(c, r, robe, { vide: 1, nue: 1 }), 0.55); P.herbe(c, r, 20, 162, 340, 176, 26, '#6d6130', 20);
  }
  // la chose qui se sauve (300 x 340), en courant : elle a gardé la clochette et les sabots
  function fuite(c, r, k) {
    P.ombre(c, 146, 330, 74, 9, 0.5); const J = k ? [[[128, 214], [150, 262], [118, 300]], [[142, 214], [150, 268], [178, 312]]] : [[[128, 212], [84, 250], [40, 262]], [[146, 212], [196, 236], [214, 294]]];
    J.forEach((p, i) => { brasNoir(c, r, p, 24); const e = p[2], a = k ? (i ? 0 : 0.5) : i ? 0 : 1.2; at(c, e[0], e[1], 1, () => { K.shape(c, r, [[-17, -14], [15, -14], [17, 6], [-17, 6]], '#fbf5e4', 5); K.shape(c, r, [[-18, 4], [17, 4], [30, 24], [-18, 24]], SABOT, 5); }, a); });
    K.line(c, r, [[136, 212], [146, 156]], 50, '#0d0b1a', 0.6); K.line(c, r, [[136, 212], [146, 156]], 45, N, 0.6); alpha(c, 0.9, () => K.line(c, r, [[168, 146], [160, 206]], 4, LIS, 1));
    // les deux bras en l'air
    [[[128, 142], [88, 116], [k ? 62 : 74, k ? 74 : 60]], [[164, 142], [208, 118], [k ? 236 : 222, k ? 62 : 74]]].forEach((p, i) => { brasNoir(c, r, p, 15); const m = i ? 1 : -1; mainNoire(c, r, p[2][0], p[2][1], 0, [-0.7, -0.25, 0.2, 0.65].map(d => [-Math.PI / 2 + d + 0.25 * m, 30]).concat([[i ? Math.PI : 0, 17]])); });
    teteNoire(c, r, 152, 88, 1, 6); at(c, 150, 132, 0.8, () => clochette(c, r, -10)); [[214, 30], [84, 34]].forEach((q, i) => K.shape(c, r, [[q[0], q[1] - 9], [q[0] + 6, q[1] + 3], [q[0], q[1] + 9], [q[0] - 6, q[1] + 3]], '#cfe2ff', 3)); P.herbe(c, r, 80, 324, 220, 338, 10, '#6d6130', 14);
  }
  // la chose, debout (300 x 420) : une tête ronde, un cou, deux épaules, deux longs bras, cinq doigts, et elle dit bonjour
  function chose(c, r) {
    c.save(); const corps = pts => { c.save(); K.wobblyPath(c, pts, r, 2, true); c.fillStyle = N; c.fill(); c.restore(); }, bord = pts => { alpha(c, 0.9, () => K.line(c, r, pts, 4.5, LIS, 1)); };
    corps([[100, 300], [92, 214], [70, 196], [76, 176], [118, 164], [134, 150], [134, 136], [166, 136], [166, 150], [182, 164], [224, 176], [232, 198], [208, 214], [200, 300]]); [[118, 122, 110], [180, 184, 196]].forEach(q => { K.line(c, r, [[q[0], 292], [q[1], 352], [q[0], 404]], 36, N, 0.6); K.line(c, r, [[q[0], 410], [q[2], 411]], 17, N, 0.4); }); corps(K.ellipsePts(150, 88, 47, 60, 26));
    // le bras levé, la main ouverte, et l'autre bras qui pend
    K.line(c, r, [[86, 192], [46, 176], [36, 104]], 27, N, 0.6); K.line(c, r, [[218, 194], [246, 272], [240, 360]], 27, N, 0.6); K.blob(c, r, 36, 88, 17, 20, N, 0); [[-23, -30], [-10, -46], [4, -48], [17, -40], [27, -14]].forEach(d => K.line(c, r, [[36 + d[0] * 0.4, 88 + d[1] * 0.3], [36 + d[0], 88 + d[1]]], 9, N, 0.4));
    bord(arc(150, 88, 47, 60, Math.PI * 1.52, Math.PI * 2.16, 12)); bord([[184, 166], [222, 178], [234, 200], [256, 268]]); bord([[50, 162], [47, 104]]);
    [-19, 19].forEach(d => { P.lueur(c, 150 + d, 86, 30, '235,245,255', 0.55); K.blob(c, r, 150 + d, 86, 8.5, 9.5, '#fbfdff', 0); }); c.restore();
  }
  // une photo (176 x 200) : 0 un pouce, 1 elle, 2 une vache
  function photo(c, r, k) {
    box(c, r, 8, 8, 168, 192, '#fbf6ea', 6); c.save(); c.beginPath(); c.rect(20, 20, 136, 124); c.clip(); P.ciel(c, 20, 144, [[0, '#22355f'], [0.6, '#5a7896'], [0.62, '#a8965a'], [1, '#6f6434']], 20, 156); for (let i = 0; i < 24; i++) { const x = 20 + r() * 136, y = 100 + r() * 44; K.line(c, r, [[x, y], [x + 2, y - 9]], 2, '#d8bd74', 0.6); }
    if (k === 0) { P.lueur(c, 60, 60, 60, '230,230,210', 0.35); c.filter = 'blur(2.5px)'; K.blob(c, r, 128, 116, 62, 46, '#5f7f5a', 0); K.blob(c, r, 112, 104, 34, 26, '#86a874', 0); c.filter = 'none'; }
    else if (k === 1) {   // elle marche, les bras ballants, et se retourne
      P.lueur(c, 88, 80, 74, '255,250,220', 0.8); c.filter = 'blur(1.4px)'; K.blob(c, r, 92, 46, 12, 15, N, 0); K.line(c, r, [[90, 62], [84, 96]], 25, N, 0.6); K.line(c, r, [[92, 68], [116, 88], [112, 106]], 8.5, N, 0.6); K.line(c, r, [[82, 68], [58, 82], [50, 98]], 8.5, N, 0.6); K.line(c, r, [[88, 98], [106, 116], [100, 138]], 12, N, 0.6); K.line(c, r, [[80, 98], [66, 118], [46, 128]], 12, N, 0.6); K.line(c, r, [[100, 138], [112, 140]], 8, N, 0.4); c.filter = 'none'; [88, 97].forEach(x => K.blob(c, r, x, 45, 2.6, 3, '#fbfdff', 0));
    } else { P.lueur(c, 88, 84, 80, '255,250,220', 0.8); c.save(); c.translate(-128, -22); c.scale(0.74, 0.74); vache(c, r, 0); c.restore(); }
    c.restore(); K.shape(c, r, [[20, 20], [156, 20], [156, 144], [20, 144]], null, 4);
  }
  const pince = (c, r) => { K.shape(c, r, [[12, 4], [24, 4], [23, 34], [22, 54], [14, 54], [13, 34]], '#d9b27a', 4); K.line(c, r, [[18, 26], [18, 52]], 2.5, INK, 0.4); K.line(c, r, [[9, 26], [27, 26]], 4.5, '#6b7388', 0.4); };
  // le viseur (320 x 240) : les quatre coins, une croix, un point rouge
  function viseur(c, r) {
    const coins = w => [[[14, 62], [14, 14], [70, 14]], [[250, 14], [306, 14], [306, 62]], [[306, 178], [306, 226], [250, 226]], [[70, 226], [14, 226], [14, 178]]].forEach(p => K.line(c, r, p, w[0], w[1], 1.2)); coins([17, INK]); coins([8.5, '#fffdf6']);
    [[[160, 100], [160, 140]], [[140, 120], [180, 120]]].forEach(l => { K.line(c, r, l, 11, INK, 0.5); }); [[[160, 100], [160, 140]], [[140, 120], [180, 120]]].forEach(l => K.line(c, r, l, 4.5, '#fffdf6', 0.5)); K.blob(c, r, 40, 42, 9, 9, RED, 4);
  }
  // l'appareil (150 x 120), sur la vignette de la piste
  function appareil(c, r) {
    K.shape(c, r, [[50, 34], [58, 14], [96, 14], [104, 34]], '#3a3546', 6); P.forme(c, r, [[12, 34], [138, 34], [138, 106], [12, 106]], '#4a4458', '#211c2a', 7); K.line(c, r, [[16, 50], [134, 50]], 8, OS, 0.8); K.blob(c, r, 76, 72, 31, 30, '#c9c1b0', 6); K.blob(c, r, 76, 72, 21, 20, '#2b4f8f', 5); K.blob(c, r, 70, 65, 6, 6, '#eaf2ff', 0); K.blob(c, r, 118, 24, 8, 6, RED, 4); box(c, r, 16, 18, 42, 34, '#fff3c0', 5);
  }
  // la lumière qui vient la chercher (300 x 930) : elle tombe au milieu du cercle, à 28 px du bas
  function rayon(c) { const g = c.createLinearGradient(0, 0, 0, 930); g.addColorStop(0, 'rgba(190,255,225,0.62)'); g.addColorStop(1, 'rgba(190,255,225,0.22)'); c.fillStyle = g; c.beginPath(); c.moveTo(120, 0); c.lineTo(180, 0); c.lineTo(282, 888); c.ellipse(150, 888, 132, 42, 0, 0, Math.PI); c.lineTo(120, 0); c.fill(); }
  // une boule de lumière blanche et douce, à teinter (256 x 256) : l'éclair d'un appareil
  function lueur(c) { const g = c.createRadialGradient(128, 128, 0, 128, 128, 127); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.35, 'rgba(255,255,255,0.7)'); g.addColorStop(0.7, 'rgba(255,255,255,0.18)'); g.addColorStop(1, 'rgba(255,255,255,0)'); c.fillStyle = g; c.fillRect(0, 0, 256, 256); }

  const MORCEAUX = [grange, silo, cabane, meule, epouvantails, camion];
  // ce que fait une vache, dans l'ordre de Rules/Flow/LiveGame5.cs : brouter, puis la fausse debout, sans sa tête, à l'heure, au thé, et une vraie couchée
  const VACHES = [['vache', 360, 250, vache], ['debout', 360, 370, vacheDebout], ['masque', 360, 350, vacheMasque], ['montre', 360, 250, vacheMontre], ['the', 360, 330, vacheThe], ['couchee', 360, 250, (c, r, k) => vache(c, r, k, true)], ['costume', 360, 180, costume]];
  Object.assign(window.minijeux, { CHAMP, MORCEAUX, VACHES, champ, chose, fuite, photo, pince, viseur, appareil, rayon, lueur });
})();
