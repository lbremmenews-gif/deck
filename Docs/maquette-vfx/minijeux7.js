// Les événements en mini-jeux, lot 7 (demande de Loïc du 24 décembre 2026, 13 h 20) : Le Machin, clin d'œil à The Thing. Suite de minijeux6.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames7.cs. Règles : Rules/Flow/LiveGame7.cs. Les places en capitales sont recopiées dans le C#.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, YELLOW = K.YELLOW;
  const OS = '#f3ead0', LAITON = '#d9a531', TAU = Math.PI * 2, PI = Math.PI;
  const lerp = (a, b, t) => a + (b - a) * t, pol = (cx, cy, q, a) => [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };
  const rond = (cx, cy, rx, ry, n) => K.ellipsePts(cx, cy, rx, ry || rx, n || 36);
  const alpha = (c, a, fn) => { c.save(); c.globalAlpha = a; fn(); c.restore(); };
  const part = (cx, cy, q0, q1, a0, a1, n) => arc(cx, cy, q1, q1, a0, a1, n).concat(arc(cx, cy, q0, q0, a1, a0, n));
  // une courbe fermée et douce par ces points
  const lisse = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n; i++) { const a = p[(i + n - 1) % n], b = p[i], d = p[(i + 1) % n], e = p[(i + 2) % n]; for (let k = 0; k < (m || 5); k++) { const t = k / (m || 5), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } return o; };
  // la même, ouverte : un fil, un bras, une queue
  const fil = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.min(n - 1, i + 2)]; for (let k = 0; k < (m || 6); k++) { const t = k / (m || 6), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } o.push(p[n - 1]); return o; };
  // un tube : l'encre dessous, la couleur dessus, un reflet
  const tube = (c, r, pts, w, col, clair, lw) => { const b = lw === undefined ? 7 : lw; K.line(c, r, pts, w + b * 2, INK, 0.6); K.line(c, r, pts, w, col, 0.6); if (clair) K.line(c, r, pts.map(p => [p[0] - w * 0.2, p[1] - w * 0.16]), Math.max(2, w * 0.24), clair, 0.6); };
  // un aplat percé : le contour de dehors, celui du trou
  const perce = (c, r, dehors, trou, fill, lw) => { c.save(); c.beginPath(); [dehors, trou].forEach(q => { q.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); }); c.fillStyle = fill; c.fill('evenodd'); c.restore(); if (lw) { K.shape(c, r, dehors, null, lw); K.shape(c, r, trou, null, lw); } };
  const degrade = (c, x0, y0, x1, y1, ...s) => { const g = c.createLinearGradient(x0, y0, x1, y1); s.forEach((q, i) => g.addColorStop(i / (s.length - 1), q)); return g; };
  const reflet = (c, r, pts, w, a, col) => alpha(c, a === undefined ? 0.75 : a, () => K.line(c, r, pts, w || 8, col || '#fffdf4', 0.6));

  // ================================================================== LES DIX-HUIT OBJETS (300 x 300), deux par deux : ils se ressemblent
  // 0 et 1 : un beignet, un pneu
  function beignet(c, r) {
    const X = 150, Y = 152; K.ring(c, r, X, Y, 128, 120, 40, 35, degrade(c, 0, 30, 0, 280, '#eab564', '#b9722e'), 9);
    const vague = []; for (let i = 0; i < 72; i++) { const a = i * TAU / 72, q = 106 + 7 * Math.sin(a * 9 + 0.6) + 4 * Math.sin(a * 5); vague.push([X + Math.cos(a) * q * 1.05, Y - 3 + Math.sin(a) * q * 0.99]); }
    perce(c, r, vague, rond(X, Y - 1, 49, 43, 30).reverse(), degrade(c, 0, 40, 0, 260, '#f0a0a4', '#d8606c'), 6);
    const teintes = [OS, '#3f63a8', YELLOW, '#7fae8a', '#c9382a']; for (let i = 0; i < 40; i++) { const a = i * 2.4 + r() * 0.5, q = 62 + r() * 34, p = [X + Math.cos(a) * q * 1.03, Y - 3 + Math.sin(a) * q * 0.97], b = r() * PI; K.line(c, r, [p, [p[0] + Math.cos(b) * 13, p[1] + Math.sin(b) * 13]], 9.5, INK, 0.3); K.line(c, r, [p, [p[0] + Math.cos(b) * 13, p[1] + Math.sin(b) * 13]], 5.5, teintes[i % 5], 0.3); }
    reflet(c, r, arc(X, Y - 4, 96, 90, PI * 1.08, PI * 1.36, 10), 9, 0.7);
  }
  function pneu(c, r) {
    const X = 150, Y = 152; for (let k = 0; k < 26; k++) { const a = k * TAU / 26; K.shape(c, r, part(X, Y, 108, 132, a, a + 0.155, 3), '#2f3346', 5); }
    K.ring(c, r, X, Y, 121, 121, 42, 42, degrade(c, 0, 30, 0, 280, '#565d78', '#2b2e40'), 8); K.ring(c, r, X, Y, 90, 90, 78, 78, OS, 4); K.ring(c, r, X, Y, 60, 60, 41, 41, degrade(c, 0, 90, 0, 212, '#dfe6f2', '#8b96b2'), 6);
    for (let k = 0; k < 6; k++) { const q = pol(X, Y, 51, k * TAU / 6 + 0.3); K.blob(c, r, q[0], q[1], 4.2, 4.2, '#39425c', 0); } K.line(c, r, [[190, 116], [202, 104]], 9, INK, 0.3); K.line(c, r, [[190, 116], [202, 104]], 4, YELLOW, 0.3);
    reflet(c, r, arc(X, Y, 107, 107, PI * 1.08, PI * 1.4, 12), 8, 0.6, '#c3cde2'); alpha(c, 0.5, () => K.line(c, r, arc(X, Y, 69, 69, PI * 0.1, PI * 0.42, 9), 5, '#8b96b2', 0.6));
  }
  // 2 et 3 : un saucisson, un teckel
  function saucisson(c, r) {
    c.save(); c.translate(150, 150); c.rotate(-0.16); c.translate(-150, -150);
    // la ficelle et sa boucle
    K.line(c, r, fil([[250, 146], [270, 128], [264, 96], [240, 84], [226, 104], [246, 128], [276, 134], [292, 120]]), 10, INK, 0.5); K.line(c, r, fil([[250, 146], [270, 128], [264, 96], [240, 84], [226, 104], [246, 128], [276, 134], [292, 120]]), 5, OS, 0.5);
    const corps = lisse([[44, 104], [110, 96], [180, 98], [232, 112], [254, 140], [254, 160], [232, 188], [180, 204], [110, 206], [44, 198], [30, 150]]);
    P.dans(c, r, corps, 9, () => { c.fillStyle = degrade(c, 0, 90, 0, 210, '#cf6a52', '#a53c30', '#74262a'); c.fillRect(0, 60, 300, 180); for (let i = 0; i < 26; i++) { const x = 40 + r() * 210, y = 98 + r() * 104; alpha(c, 0.35, () => K.blob(c, r, x, y, 5 + r() * 12, 3 + r() * 6, '#f3dcc8', 0)); }
      [78, 122, 166, 210].forEach(x => { K.line(c, r, arc(x, 150, 20, 66, -PI / 2, PI / 2, 10), 8, '#5c2026', 0.6); K.line(c, r, arc(x, 150, 20, 66, -PI / 2, PI / 2, 10), 4.5, OS, 0.6); }); K.line(c, r, [[40, 150], [250, 150]], 8, '#5c2026', 0.8); K.line(c, r, [[40, 150], [250, 150]], 4.5, OS, 0.8); });
    // la tranche
    K.blob(c, r, 42, 151, 26, 48, '#8c2f2c', 8); K.blob(c, r, 41, 151, 18, 39, '#d9786a', 0); [[36, 130, 5], [47, 142, 4], [35, 156, 6], [46, 168, 4.5], [38, 176, 4], [48, 122, 3.5]].forEach(q => K.blob(c, r, q[0], q[1], q[2], q[2] * 1.2, OS, 0));
    c.restore(); at(c, 72, 244, 1, () => { K.blob(c, r, 0, 0, 46, 21, '#8c2f2c', 7); K.blob(c, r, 0, -2, 37, 14, '#d9786a', 0); [[-20, -4], [-4, 4], [10, -7], [22, 1], [-10, -8]].forEach(q => K.blob(c, r, q[0], q[1], 5.5, 3.6, OS, 0)); });
  }
  function teckel(c, r) {
    c.save(); c.translate(150, 156); c.rotate(-0.06); c.translate(-150, -150); const poil = '#bd6c3d', ombre = '#7d4428';
    tube(c, r, fil([[48, 142], [28, 122], [20, 92], [30, 72]]), 12, poil, null, 7);
    [[88, 0.75], [200, 0.75]].forEach(q => { K.shape(c, r, lisse([[q[0] - 13, 176], [q[0] + 15, 176], [q[0] + 16, 216], [q[0] + 30, 222], [q[0] + 28, 234], [q[0] - 12, 234]]), ombre, 7); });
    P.forme(c, r, lisse([[44, 132], [84, 116], [140, 118], [196, 112], [224, 126], [226, 168], [200, 192], [140, 188], [80, 196], [42, 178]]), '#d08550', '#94512f', 9); reflet(c, r, fil([[68, 132], [120, 129], [180, 126]]), 8, 0.4, '#f6d3a4');
    [[66, 1], [176, 1]].forEach(q => { P.forme(c, r, lisse([[q[0] - 14, 172], [q[0] + 18, 172], [q[0] + 17, 218], [q[0] + 34, 226], [q[0] + 30, 242], [q[0] - 12, 242]]), poil, '#94512f', 8); });
    // la tête, l'oreille, le collier
    K.shape(c, r, [[200, 92], [232, 84], [238, 134], [210, 150]], '#d08550', 0); P.forme(c, r, lisse([[198, 70], [226, 54], [250, 64], [286, 92], [292, 108], [276, 118], [246, 116], [222, 128], [202, 112]]), '#d88f58', '#a55b34', 9);
    K.blob(c, r, 288, 97, 10, 8.5, '#221d28', 5); K.blob(c, r, 247, 82, 6.5, 8, '#221d28', 0); K.blob(c, r, 249, 79, 2.2, 2.4, '#ffffff', 0); K.line(c, r, [[280, 112], [262, 112], [252, 106]], 4, INK, 0.5);
    P.forme(c, r, lisse([[208, 64], [226, 62], [232, 92], [228, 128], [212, 138], [198, 124], [198, 88]]), '#8a4a2a', '#6b3620', 7); K.line(c, r, fil([[198, 142], [214, 150], [232, 146], [240, 132]]), 17, INK, 0.4); K.line(c, r, fil([[198, 142], [214, 150], [232, 146], [240, 132]]), 9, RED, 0.4); K.blob(c, r, 226, 160, 8.5, 8.5, YELLOW, 5);
    c.restore();
  }
  // 4 et 5 : un cactus, un hérisson
  function cactus(c, r) {
    P.forme(c, r, [[88, 212], [212, 212], [196, 284], [104, 284]], '#d8794a', '#a34a2c', 8);
    P.forme(c, r, lisse(rond(150, 134, 92, 86, 14)), '#8ec08a', '#3f7a58', 9); c.save(); c.beginPath(); c.ellipse(150, 134, 88, 82, 0, 0, TAU); c.clip(); [-62, -34, 0, 34, 62].forEach(x => K.line(c, r, arc(150, 134, Math.abs(x) * 1.15 + 0.1, 90, x < 0 ? PI * 1.5 : -PI * 0.5, x < 0 ? PI * 0.5 : PI * 0.5, 14), 4.5, '#2f5f48', 0.8)); c.restore();
    [[-84, 0], [-49, 0.5], [-17, 0], [17, 0.5], [49, 0], [84, 0.5]].forEach(q => { for (let k = 0; k < 5; k++) { const y = 74 + (k + q[1]) * 29, h = Math.sqrt(Math.max(0, 1 - Math.pow((y - 134) / 88, 2))), x = 150 + q[0] * h; if (h < 0.28 || y > 206) continue; [[-11, -7], [11, -7], [0, 12]].forEach(d => { K.line(c, r, [[x, y], [x + d[0], y + d[1]]], 3.6, OS, 0.3); }); K.blob(c, r, x, y, 3.4, 3.4, INK, 0); } });
    for (let k = 0; k < 15; k++) { const a = PI * (0.98 + k * 1.04 / 14), p = pol(150, 134, 89, a), q = pol(150, 134, 107, a); K.line(c, r, [[150 + (p[0] - 150) * 1.03, p[1]], [150 + (q[0] - 150) * 1.03, q[1]]], 4.5, INK, 0.3); }
    // la fleur
    for (let k = 0; k < 7; k++) { const q = pol(150, 42, 19, k * TAU / 7 - 0.4); K.blob(c, r, q[0], q[1], 13, 13, '#e0553f', 5); } K.blob(c, r, 150, 42, 11, 11, YELLOW, 4);
    P.forme(c, r, [[78, 192], [222, 192], [218, 222], [82, 222]], '#e8935e', '#c0603a', 8); reflet(c, r, [[94, 203], [132, 203]], 6, 0.5);
  }
  function herisson(c, r) {
    // les pattes, puis la boule de piquants
    [[92, 246], [138, 252], [196, 246]].forEach(q => K.blob(c, r, q[0], q[1], 19, 12, '#d9a066', 7));
    const dos = []; for (let k = 0; k <= 26; k++) { const a = PI * (0.86 + k * 1.02 / 26), q = k % 2 ? 128 : 100; dos.push([142 + Math.cos(a) * q, 172 + Math.sin(a) * q * 0.99]); } dos.push([224, 226], [180, 246], [110, 248], [62, 232]);
    P.forme(c, r, dos, '#a9744a', '#5e3a26', 9);
    for (let i = 0; i < 46; i++) { const a = PI * (0.92 + r() * 0.88), q = 22 + r() * 66, p = [140 + Math.cos(a) * q, 178 + Math.sin(a) * q]; if (p[0] > 196 && p[1] > 130) continue; const b = Math.atan2(p[1] - 200, p[0] - 158); K.line(c, r, [p, [p[0] + Math.cos(b) * 20, p[1] + Math.sin(b) * 20]], 4.2, i % 3 ? '#f0d3a0' : '#3b2418', 0.4); }
    // le museau
    P.forme(c, r, lisse([[196, 140], [226, 142], [252, 168], [284, 194], [282, 208], [250, 222], [214, 236], [184, 224], [178, 180]]), '#f0c890', '#cf9659', 8); K.blob(c, r, 283, 196, 10, 9, '#221d28', 4); K.blob(c, r, 236, 180, 7, 9, '#221d28', 0); K.blob(c, r, 238.5, 176.5, 2.4, 2.8, '#ffffff', 0); K.blob(c, r, 200, 156, 15, 17, '#d9a066', 6); K.line(c, r, [[270, 212], [254, 212], [246, 204]], 4, INK, 0.5); alpha(c, 0.5, () => K.blob(c, r, 222, 206, 11, 7, '#e0553f', 0));
    // la pomme plantée sur le dos
    K.blob(c, r, 146, 58, 29, 27, '#e0553f', 7); reflet(c, r, arc(146, 58, 18, 16, PI * 1.05, PI * 1.45, 6), 6, 0.7); K.line(c, r, [[146, 36], [150, 22]], 7, INK, 0.3); K.shape(c, r, lisse([[150, 28], [166, 14], [182, 20], [168, 32]]), '#7fae8a', 4.5);
  }
  // 6 et 7 : un parapluie, une chauve-souris
  function parapluie(c, r) {
    tube(c, r, fil([[150, 60], [150, 180], [150, 250], [142, 276], [118, 280], [104, 262], [106, 248]]), 9, '#b9834f', null, 5); K.line(c, r, [[150, 40], [150, 20]], 9, INK, 0.3);
    const bas = []; for (let k = 0; k < 4; k++) { const x0 = 270 - k * 60; for (let i = 0; i <= 6; i++) { const u = i / 6; bas.push([x0 - u * 60, 166 - Math.sin(u * PI) * 20 + Math.abs(x0 - u * 60 - 150) * 0.03]); } }
    const toile = arc(150, 166, 122, 132, PI, TAU, 26).concat(bas); P.dans(c, r, toile, 9, () => { c.fillStyle = degrade(c, 30, 40, 270, 190, '#5a5878', '#33304a', '#201d2d'); c.fillRect(0, 0, 300, 220); alpha(c, 0.35, () => K.shape(c, r, [[150, 34]].concat(arc(150, 166, 122, 132, PI * 1.02, PI * 1.22, 6)).concat([[90, 166]]), '#8f8fb8', 0)); });
    [90, 150, 210].forEach(x => { const d = (x - 150) / 60; K.line(c, r, fil([[150, 36], [150 + d * 40, 84], [x, 164]]), 4.5, INK, 0.4); }); reflet(c, r, arc(150, 166, 102, 112, PI * 1.12, PI * 1.32, 8), 7, 0.45, '#c9c9ea');
  }
  function chauveSouris(c, r) {
    const aile = m => { const X = x => 150 + m * x; const p = [[X(6), 112], [X(40), 74], [X(84), 66], [X(134), 86], [X(126), 128], [X(128), 186]].concat([[X(108), 164], [X(92), 162], [X(80), 194], [X(62), 168], [X(48), 168], [X(38), 204], [X(16), 176]]); P.forme(c, r, p, '#5a5878', '#23202f', 9); [[126, 176], [79, 186], [38, 196]].forEach(q => K.line(c, r, fil([[X(84), 72], [X(lerp(84, q[0], 0.55)), 118], [X(q[0]), q[1]]]), 4.5, INK, 0.4)); alpha(c, 0.4, () => K.line(c, r, [[X(48), 84], [X(84), 78], [X(118), 92]], 6, '#c9c9ea', 0.5)); };
    aile(-1); aile(1); [-13, 13].forEach(x => { K.line(c, r, [[150 + x, 224], [150 + x * 1.1, 254]], 8, INK, 0.4); [-7, 0, 7].forEach(d => K.line(c, r, [[150 + x * 1.1, 254], [150 + x * 1.1 + d, 264]], 5, INK, 0.3)); });
    P.forme(c, r, lisse(rond(150, 170, 34, 64, 12)), '#6e6a8c', '#33304a', 9); alpha(c, 0.7, () => { for (let k = 0; k < 9; k++) { const x = 132 + r() * 36, y = 160 + r() * 54; K.line(c, r, [[x, y], [x - 3, y + 10]], 3.4, '#a9a6cc', 0.4); } });
    [-1, 1].forEach(m => { K.shape(c, r, [[150 + m * 12, 76], [150 + m * 44, 22], [150 + m * 46, 92]], '#4a4766', 8); K.shape(c, r, [[150 + m * 22, 72], [150 + m * 39, 42], [150 + m * 39, 84]], '#d88a8a', 0); });
    P.forme(c, r, lisse(rond(150, 102, 46, 40, 14)), '#6e6a8c', '#4a4766', 9); [-1, 1].forEach(m => { K.blob(c, r, 150 + m * 18, 98, 11, 12, YELLOW, 5); K.blob(c, r, 150 + m * 17, 99, 4, 6, INK, 0); }); K.blob(c, r, 150, 113, 6, 4.5, INK, 0); K.line(c, r, fil([[132, 122], [150, 128], [168, 122]]), 4.5, INK, 0.4); [-9, 9].forEach(x => K.shape(c, r, [[146 + x, 125], [154 + x, 125], [150 + x, 137]], '#ffffff', 3));
  }
  // 8 et 9 : un fantôme, un drap
  function fantome(c, r) {
    const f = lisse([[150, 26], [196, 40], [218, 84], [226, 112], [258, 92], [276, 104], [262, 138], [232, 158], [238, 214], [250, 268], [220, 254], [198, 276], [172, 256], [148, 280], [124, 256], [100, 276], [80, 254], [48, 268], [62, 214], [68, 158], [38, 138], [24, 104], [42, 92], [74, 112], [82, 84], [104, 40]]);
    P.forme(c, r, f, '#fffaf0', '#c3cbe0', 9); alpha(c, 0.55, () => [[[96, 150], [90, 200], [84, 244]], [[126, 190], [124, 226], [120, 250]], [[176, 186], [178, 226], [176, 250]], [[206, 150], [212, 200], [220, 244]]].forEach(p => K.line(c, r, fil(p), 6, '#8a93b4', 0.8)));
    [-1, 1].forEach(m => K.blob(c, r, 150 + m * 27, 94, 13, 19, '#221d28', 0)); K.blob(c, r, 150, 142, 16, 22, '#221d28', 0); K.blob(c, r, 150, 152, 10, 9, '#a5322a', 0); [-1, 1].forEach(m => alpha(c, 0.55, () => K.blob(c, r, 150 + m * 47, 120, 11, 7, '#e89a94', 0)));
  }
  function drap(c, r) {
    K.line(c, r, fil([[0, 44], [60, 52], [150, 56], [240, 52], [300, 44]]), 9, INK, 0.5); K.line(c, r, fil([[0, 44], [60, 52], [150, 56], [240, 52], [300, 44]]), 4, '#e0c388', 0.5);
    const d = lisse([[58, 46], [104, 56], [150, 58], [196, 56], [242, 46], [246, 110], [240, 170], [250, 266], [220, 252], [198, 274], [172, 254], [148, 278], [124, 254], [100, 274], [80, 252], [48, 266], [60, 170], [52, 110]]);
    P.dans(c, r, d, 9, () => { c.fillStyle = degrade(c, 0, 40, 0, 280, '#fffaf0', '#c3cbe0'); c.fillRect(0, 0, 300, 300); [[214, 11], [234, 5]].forEach(q => K.line(c, r, fil([[44, q[0] + 4], [96, q[0] - 6], [150, q[0] + 4], [204, q[0] - 6], [258, q[0] + 4]]), q[1], '#5b86c0', 0.6)); });
    alpha(c, 0.55, () => [[[92, 70], [88, 130], [84, 196]], [[126, 74], [128, 140], [122, 200]], [[176, 74], [172, 140], [178, 200]], [[208, 70], [214, 130], [216, 196]]].forEach(p => K.line(c, r, fil(p), 6, '#8a93b4', 0.8)));
    [82, 218].forEach((x, i) => at(c, x, 48, 1, () => { P.forme(c, r, [[-11, -30], [11, -30], [13, 30], [-13, 30]], '#e2b06a', '#a8713a', 6); K.line(c, r, [[0, -26], [0, 28]], 3.4, INK, 0.3); K.line(c, r, [[-13, -4], [13, -4]], 7, INK, 0.3); K.line(c, r, [[-12, -4], [12, -4]], 3, '#98a2b8', 0.3); }, i ? 0.08 : -0.08));
  }
  // 10 et 11 : une pizza, une horloge
  function pizza(c, r) {
    const X = 150, Y = 150; const bord = []; for (let i = 0; i < 40; i++) { const a = i * TAU / 40, q = 128 + 4 * Math.sin(a * 7) + 3 * Math.sin(a * 3 + 1); bord.push(pol(X, Y, q, a)); }
    P.forme(c, r, bord, '#e8b468', '#b5722f', 9); K.blob(c, r, X, Y, 104, 104, '#cf4a33', 5); const fr = []; for (let i = 0; i < 44; i++) { const a = i * TAU / 44; fr.push(pol(X, Y, 94 + 5 * Math.sin(a * 11) + 3 * Math.sin(a * 6), a)); } K.shape(c, r, fr, degrade(c, 0, 50, 0, 250, '#fbe08c', '#edbd55'), 0);
    // six parts, dont une déjà coupée
    for (let k = 0; k < 6; k++) K.line(c, r, [[X, Y], pol(X, Y, 122, k * PI / 3 + 0.26)], 4.5, '#8f4a24', 0.8);
    for (let k = 0; k < 6; k++) { const q = pol(X, Y, 64, k * PI / 3 + 0.78); K.blob(c, r, q[0], q[1], 20, 19, '#c23a2c', 5.5); [[-6, -4], [5, 5], [6, -7]].forEach(d => K.blob(c, r, q[0] + d[0], q[1] + d[1], 2.6, 2.6, '#f0a088', 0)); }
    [[0.3, 36], [1.5, 88], [2.45, 38], [3.55, 88], [4.5, 36], [5.6, 88]].forEach(o => { const q = pol(X, Y, o[1], o[0]); K.ring(c, r, q[0], q[1], 9, 9, 3.6, 3.6, '#39332f', 2); }); [[0.95, 92, 0.6], [2.95, 90, 2.4], [5.1, 88, 1.2]].forEach(o => { const q = pol(X, Y, o[1], o[0]); at(c, q[0], q[1], 1, () => { K.shape(c, r, lisse([[-15, 0], [0, -8], [15, 0], [0, 8]]), '#5f9a6a', 4); K.line(c, r, [[-9, 0], [9, 0]], 2, '#2f5f48', 0.3); }, o[2]); });
    reflet(c, r, arc(X, Y, 116, 116, PI * 1.08, PI * 1.36, 10), 7, 0.55, '#fff0c8');
  }
  function horloge(c, r) {
    const X = 150, Y = 150; K.blob(c, r, X, Y, 130, 130, degrade(c, 0, 20, 0, 280, '#e8b468', '#a8662c'), 9); K.blob(c, r, X, Y, 105, 105, '#fbf3dc', 7);
    for (let k = 0; k < 12; k++) { const a = k * PI / 6 - PI / 2, q = pol(X, Y, 82, a); if (k % 3 === 0) K.blob(c, r, q[0], q[1], 13, 13, '#c23a2c', 5); else K.line(c, r, [pol(X, Y, 76, a), pol(X, Y, 90, a)], 8, INK, 0.4); }
    K.line(c, r, [[X, Y], pol(X, Y, 46, -PI / 2 - 0.95)], 14, INK, 0.5); K.line(c, r, [[X, Y], pol(X, Y, 68, -PI / 2 + 0.95)], 10, INK, 0.5); K.line(c, r, [pol(X, Y, 22, PI * 0.36), pol(X, Y, 74, PI * 1.36 + 0.02 + PI)], 0.1, RED, 0); K.line(c, r, [pol(X, Y, 20, -PI * 0.68), pol(X, Y, 78, PI * 0.32)], 4.5, RED, 0.4); K.blob(c, r, X, Y, 12, 12, LAITON, 5);
    reflet(c, r, arc(X, Y, 117, 117, PI * 1.08, PI * 1.36, 10), 7, 0.55, '#fff0c8'); alpha(c, 0.35, () => K.line(c, r, arc(X, Y, 94, 94, PI * 1.62, PI * 1.86, 9), 6, '#ffffff', 0.5));
  }
  // 12 et 13 : une pieuvre, un lustre
  const BRAS = [[[-24, 0], [-62, 18], [-104, 0], [-122, -34], [-104, -52], [-88, -36]], [[-20, 12], [-54, 56], [-96, 66], [-124, 46], [-112, 26]], [[-12, 18], [-32, 74], [-64, 104], [-96, 100], [-92, 82]], [[-4, 22], [-10, 84], [-24, 118], [-44, 122]]];
  function pieuvre(c, r) {
    const bras = m => BRAS.forEach((p, i) => { const q = fil(p.map(k => [150 + m * k[0], 152 + k[1]]), 8), n = q.length; for (let pass = 0; pass < 2; pass++) for (let k = 0; k < n - 1; k++) { const w = lerp(31, 12, k / n); K.line(c, r, [q[k], q[k + 1]], pass ? w : w + 14, pass ? (i % 2 ? '#c9452f' : '#dc5f45') : INK, 0.2); } for (let k = 6; k < n - 3; k += 4) K.blob(c, r, q[k][0], q[k][1] + 4, lerp(5, 2.6, k / n), lerp(4, 2.2, k / n), '#f6c8b0', 0); });
    bras(-1); bras(1); P.forme(c, r, lisse([[150, 20], [206, 36], [228, 84], [216, 130], [186, 172], [150, 182], [114, 172], [84, 130], [72, 84], [94, 36]]), '#ea7a5c', '#c23a2c', 9);
    [-1, 1].forEach(m => { K.blob(c, r, 150 + m * 32, 112, 21, 23, OS, 6); K.shape(c, r, [[150 + m * 32 - 12, 108], [150 + m * 32 + 12, 108], [150 + m * 32 + 9, 120], [150 + m * 32 - 9, 120]], INK, 0); }); K.line(c, r, fil([[136, 148], [150, 154], [164, 148]]), 5, INK, 0.4); [[112, 58, 9], [132, 42, 6], [186, 62, 7]].forEach(q => alpha(c, 0.6, () => K.blob(c, r, q[0], q[1], q[2], q[2] * 0.8, '#a8302a', 0))); reflet(c, r, arc(150, 100, 60, 64, PI * 1.08, PI * 1.34, 8), 9, 0.5);
  }
  function lustre(c, r) {
    K.line(c, r, [[150, 0], [150, 44]], 13, INK, 0.4); K.line(c, r, [[150, 0], [150, 44]], 5, LAITON, 0.4); [10, 28].forEach(y => K.blob(c, r, 150, y, 9, 8, LAITON, 4.5));
    const bougie = (x, y) => { K.shape(c, r, [[x - 8, y - 34], [x + 8, y - 34], [x + 8, y], [x - 8, y]], OS, 5); P.halo(c, x, y - 48, 34, '255,214,120', 0.7); K.shape(c, r, lisse([[x, y - 66], [x + 9, y - 46], [x, y - 36], [x - 9, y - 46]]), '#f6b03c', 4); P.forme(c, r, [[x - 19, y - 2], [x + 19, y - 2], [x + 11, y + 12], [x - 11, y + 12]], '#f0c659', '#b8832a', 5); };
    [-1, 1].forEach(m => { [[[0, 150], [40, 186], [96, 176], [122, 128]], [[0, 176], [24, 210], [62, 208], [76, 158]]].forEach(p => tube(c, r, fil(p.map(k => [150 + m * k[0], k[1]]), 8), 9, LAITON, '#ffe9a6', 5.5)); }); [-122, 122].forEach(x => bougie(150 + x, 124)); [-76, 76].forEach(x => bougie(150 + x, 154));
    [[150, 62, 18, 16], [150, 96, 30, 22], [150, 150, 40, 40]].forEach(q => { K.blob(c, r, q[0], q[1], q[2], q[3], degrade(c, q[0] - q[2], 0, q[0] + q[2], 0, '#ffe39a', '#d9a531', '#9c6a20'), 8); }); K.blob(c, r, 150, 200, 20, 16, LAITON, 7); K.line(c, r, [[112, 150], [188, 150]], 5, '#8a5a20', 0.5);
    [[150, 236, 1], [96, 222, 0.8], [204, 222, 0.8], [48, 196, 0.7], [252, 196, 0.7]].forEach(q => at(c, q[0], q[1], q[2], () => { K.line(c, r, [[0, -22], [0, -8]], 4, INK, 0.3); K.shape(c, r, [[0, -12], [12, 8], [0, 32], [-12, 8]], '#cfeef4', 5); K.line(c, r, [[-3, -2], [-5, 9]], 3, '#ffffff', 0.3); }));
  }
  // 14 et 15 : une soucoupe, un chapeau (penchés pareil)
  const penche = (c, fn) => { c.save(); c.translate(150, 150); c.rotate(-0.12); c.translate(-150, -150); fn(); c.restore(); };
  function soucoupe(c, r) {
    penche(c, () => {
      P.forme(c, r, arc(150, 134, 66, 78, PI, TAU, 22).concat([[214, 150], [86, 150]]), '#e6f8fa', '#8cc7da', 9); K.blob(c, r, 150, 108, 21, 24, '#8fbf8a', 5); [-1, 1].forEach(m => K.blob(c, r, 150 + m * 8, 104, 5, 7, INK, 0)); reflet(c, r, arc(150, 134, 50, 60, PI * 1.08, PI * 1.36, 8), 8, 0.85);
      P.forme(c, r, arc(150, 184, 62, 26, 0, PI, 14), '#7b86a6', '#4d5775', 7); P.forme(c, r, rond(150, 168, 136, 40, 40), '#d3dbea', '#76829f', 9); P.forme(c, r, arc(150, 154, 98, 20, 0, TAU, 30), '#eef2f8', '#b7c2d8', 5);
      for (let k = 0; k < 7; k++) { const u = (k - 3) / 3, x = 150 + u * 112, y = 178 + 17 * Math.sqrt(1 - u * u * 0.9); K.blob(c, r, x, y, 10, 8, k % 2 ? YELLOW : '#e0553f', 4.5); }
    });
  }
  function chapeau(c, r) {
    penche(c, () => {
      P.forme(c, r, rond(150, 176, 136, 38, 40), '#a9764a', '#6b4329', 9); P.forme(c, r, lisse([[82, 164], [86, 96], [104, 54], [136, 58], [150, 68], [168, 56], [198, 58], [214, 98], [218, 164], [150, 184]]), '#bf8a5a', '#7a4d2d', 9);
      c.save(); c.beginPath(); c.moveTo(60, 128); c.quadraticCurveTo(150, 158, 240, 128); c.lineTo(240, 170); c.quadraticCurveTo(150, 204, 60, 170); c.closePath(); c.clip(); K.shape(c, r, lisse([[82, 164], [86, 96], [104, 54], [136, 58], [150, 68], [168, 56], [198, 58], [214, 98], [218, 164], [150, 184]]), '#c23a2c', 9); c.restore(); K.line(c, r, fil([[84, 132], [150, 150], [216, 132]]), 5, INK, 0.5);
      K.line(c, r, fil([[82, 164], [116, 180], [150, 184], [186, 180], [218, 164]]), 7, INK, 0.5); K.line(c, r, fil([[118, 64], [138, 92], [152, 96], [170, 88], [184, 64]]), 5, '#5e3a22', 0.6); reflet(c, r, [[100, 118], [104, 88], [112, 70]], 7, 0.4, '#f6dcb4'); K.shape(c, r, lisse([[204, 134], [222, 92], [236, 86], [232, 120], [214, 150]]), '#5b86c0', 6); K.line(c, r, [[210, 146], [228, 98]], 3, INK, 0.4);
    });
  }
  // 16 et 17 : un accordéon, un radiateur
  function accordeon(c, r) {
    for (let k = 0; k < 7; k++) { const x0 = 88 + k * 18; P.forme(c, r, [[x0, 74 + (k % 2) * 3], [x0 + 9, 58], [x0 + 18, 74], [x0 + 18, 230], [x0 + 9, 246], [x0, 230]], k % 2 ? '#e8705a' : '#d04a38', k % 2 ? '#b03a2e' : '#8e2d25', 6); K.line(c, r, [[x0 + 9, 66], [x0 + 9, 238]], 3, '#f6c8b0', 0.4); }
    P.forme(c, r, [[24, 54], [88, 62], [88, 242], [24, 250]], '#e8bd52', '#a9762a', 9); P.forme(c, r, [[212, 62], [276, 54], [276, 250], [212, 242]], '#e8bd52', '#a9762a', 9);
    for (let k = 0; k < 7; k++) { box(c, r, 238, 68 + k * 25, 272, 91 + k * 25, '#fbf3dc', 4); } for (const k of [0, 1, 3, 4, 5]) box(c, r, 250, 84 + k * 25, 273, 99 + k * 25, '#221d28', 0);
    for (let k = 0; k < 6; k++) [42, 66].forEach((x, i) => K.blob(c, r, x, 82 + k * 27 + i * 8, 7.5, 7.5, k % 2 ? '#fbf3dc' : '#c23a2c', 4)); K.line(c, r, fil([[24, 78], [6, 150], [24, 226]]), 13, INK, 0.5); K.line(c, r, fil([[24, 78], [6, 150], [24, 226]]), 6, '#7a4d2d', 0.5);
  }
  function radiateur(c, r) {
    tube(c, r, [[250, 220], [280, 220], [280, 288]], 10, '#98a2b8', '#dfe6f2', 6); [58, 226].forEach(x => K.shape(c, r, [[x - 6, 238], [x + 22, 238], [x + 28, 270], [x - 12, 270]], '#76829f', 7));
    box(c, r, 30, 82, 268, 100, '#98a2b8', 7); box(c, r, 30, 208, 268, 226, '#98a2b8', 7);
    for (let k = 0; k < 7; k++) { const x = 30 + k * 34; P.forme(c, r, lisse([[x + 3, 72], [x + 15, 56], [x + 27, 72], [x + 29, 150], [x + 27, 232], [x + 15, 248], [x + 3, 232], [x + 1, 150]], 4), '#e9eef6', '#9aa6bf', 8); K.line(c, r, [[x + 15, 82], [x + 15, 222]], 5, '#7b86a6', 0.5); reflet(c, r, [[x + 8, 84], [x + 8, 150]], 3.4, 0.9, '#ffffff'); }
    at(c, 276, 196, 1, () => { K.line(c, r, [[0, 22], [0, 0]], 11, INK, 0.3); for (let k = 0; k < 6; k++) { const q = pol(0, -8, 15, k * PI / 3); K.blob(c, r, q[0], q[1], 7, 7, '#d8553c', 4); } K.blob(c, r, 0, -8, 10, 10, '#c23a2c', 5); });
  }
  const OBJETS = [beignet, pneu, saucisson, teckel, cactus, herisson, parapluie, chauveSouris, fantome, drap, pizza, horloge, pieuvre, lustre, soucoupe, chapeau, accordeon, radiateur];
  function objet(c, r, k) { OBJETS[k](c, r); P.matiere(c, { atop: true, pigment: 0.3, grain: 0.4 }); }

  // ================================================================== LA STATION
  // une cabane au pied du mur de glace. La fenêtre au milieu, où pend le bloc ; les bocaux à gauche, la fiche à droite ; en bas la table, une coupelle par joueur.
  const MACHIN = { fenetre: [584, 78, 1336, 606], vitre: [612, 104, 1308, 572], bloc: [725, 128], objet: [933, 366], etagere: 462, fiche: [1356, 160], table: 640, coupelle: 868 };

  // le mur : des rondins couchés, clairs, avec du givre dans les coins
  function rondins(c, r, x0, x1, y0, y1, h) {
    for (let y = y0, i = 0; y < y1; y += h, i++) {
      const t = r(); ciel3(c, x0, y, x1, y + h, t < 0.5 ? '#e0ae74' : '#d8a468', t < 0.5 ? '#c98f55' : '#c4884e', '#9c6536');
      for (let k = 0; k < 9; k++) { const x = x0 + r() * (x1 - x0), w = 60 + r() * 200, yy = y + 16 + r() * (h - 30); alpha(c, 0.42, () => K.line(c, r, fil([[x, yy], [x + w * 0.5, yy + (r() - 0.5) * 8], [x + w, yy + (r() - 0.5) * 6]]), 2.6, '#8a5528', 0.8)); }
      for (let k = 0; k < 2; k++) if (r() < 0.75) { const x = x0 + r() * (x1 - x0), yy = y + h * (0.35 + r() * 0.3); K.blob(c, r, x, yy, 12, 9, '#a86c39', 0); alpha(c, 0.8, () => { K.line(c, r, arc(x, yy, 12, 9, 0, TAU, 14), 2.6, '#6b3f1e', 0.4); K.line(c, r, arc(x, yy, 5, 4, 0, TAU, 8), 2.4, '#6b3f1e', 0.3); }); }
      K.line(c, r, [[x0, y + h], [x1, y + h]], 5, INK, 1.4); alpha(c, 0.5, () => K.line(c, r, [[x0, y + 8], [x1, y + 8]], 4, '#f6d29c', 1.4));
    }
  }
  const ciel3 = (c, x0, y0, x1, y1, a, b, d) => { c.fillStyle = degrade(c, 0, y0, 0, y1, a, b, d); c.fillRect(x0, y0, x1 - x0, y1 - y0 + 1); };
  // des glaçons qui pendent d'une ligne
  const glacons = (c, r, x0, x1, y, h, pas) => { for (let x = x0; x < x1; x += pas * (0.7 + r() * 0.6)) { const w = 5 + r() * 7, l = h * (0.3 + r() * 0.7); K.shape(c, r, [[x - w, y - 2], [x + w, y - 2], [x + w * 0.3, y + l * 0.6], [x, y + l], [x - w * 0.4, y + l * 0.55]], '#d8f0f6', 4); K.line(c, r, [[x - w * 0.35, y + 3], [x - w * 0.15, y + l * 0.5]], 2.6, '#ffffff', 0.3); } };
  // de la neige posée sur un bord
  const neige = (c, r, x0, x1, y, h, lw) => { const p = [[x0, y + 6]]; for (let x = x0; x <= x1 + 1; x += (x1 - x0) / 14) p.push([x, y - h * (0.35 + r() * 0.65)]); p.push([x1, y + 6]); P.forme(c, r, lisse(p, 3), '#ffffff', '#c3dcea', lw === undefined ? 5 : lw); };

  // dehors : la nuit, le mur de glace. beau : la tempête est finie
  function dehors(c, r, x0, y0, x1, y1, beau) {
    const w = x1 - x0, X = u => x0 + w * u, Y = v => y0 + (y1 - y0) * v; c.save(); c.beginPath(); c.rect(x0, y0, w, y1 - y0); c.clip();
    P.ciel(c, y0, y1, beau ? [[0, '#16245a'], [0.45, '#2c4a8a'], [0.75, '#5f8fc0']] : [[0, '#22356b'], [0.5, '#3d5d95'], [0.8, '#7ba0c6']], x0, x1);
    if (beau) {
      P.etoiles(c, r, 60, x0, y0, x1, Y(0.5));
      // l'aurore : des rideaux verts et roses
      [['90,235,170', 0.1, 0.34], ['120,245,190', 0.3, 0.3], ['240,140,190', 0.02, 0.24]].forEach((q, i) => { for (let k = 0; k < 360; k++) { const u = k / 359, x = X(u * 1.1 - 0.05), y = Y(q[1] + 0.09 * Math.sin(u * 7 + i * 1.7) + 0.05 * Math.sin(u * 15 + i)), h = (y1 - y0) * (q[2] + 0.1 * Math.sin(u * 11 + i * 2)), g = c.createLinearGradient(0, y, 0, y + h); g.addColorStop(0, 'rgba(' + q[0] + ',0)'); g.addColorStop(0.72, 'rgba(' + q[0] + ',0.42)'); g.addColorStop(1, 'rgba(' + q[0] + ',0)'); c.fillStyle = g; c.fillRect(x, y, w * 1.1 / 359 + 0.4, h); } });
    }
    // le mur de glace, tout au bout du monde
    const haut = beau ? 0.42 : 0.3, crete = [[X(-0.05), Y(1.1)]]; for (let i = 0; i <= 16; i++) crete.push([X(-0.05 + i * 1.1 / 16), Y(haut + 0.012 * Math.sin(i * 1.9) + (i % 3 === 1 ? 0.022 : 0))], [X(-0.05 + (i + 0.7) * 1.1 / 16), Y(haut + 0.012 * Math.sin(i * 1.9) + (i % 3 === 1 ? 0.03 : -0.004))]); crete.push([X(1.05), Y(1.1)]);
    P.dans(c, r, crete, 6, () => { P.ciel(c, Y(haut - 0.04), Y(0.95), [[0, '#f4fcfd'], [0.35, '#c5e6f0'], [1, '#7fb2d2']], x0, x1); for (let i = 0; i < 30; i++) { const x = X(r()), y = Y(haut + 0.01 + r() * 0.08); alpha(c, 0.55, () => K.line(c, r, [[x, y], [x + (r() - 0.5) * 20, Y(0.55 + r() * 0.12)], [x + (r() - 0.5) * 30, Y(0.8)]], 3 + r() * 5, r() < 0.5 ? '#5f97bf' : '#ffffff', 1.6)); } });
    if (beau) {
      // une soucoupe plantée dans la glace, et le bonhomme de neige que personne n'a fait
      at(c, X(0.17), Y(0.56), 0.62, () => { P.forme(c, r, arc(0, -10, 56, 60, PI, TAU, 16).concat([[56, 6], [-56, 6]]), '#e6f8fa', '#8cc7da', 8); P.forme(c, r, rond(0, 12, 122, 32, 34), '#d3dbea', '#76829f', 9); for (let k = 0; k < 5; k++) K.blob(c, r, (k - 2) * 42, 20, 9, 7, k % 2 ? YELLOW : '#e0553f', 4); }, 0.5); P.forme(c, r, lisse([[X(-0.02), Y(0.72)], [X(0.1), Y(0.6)], [X(0.2), Y(0.68)], [X(0.32), Y(0.71)], [X(0.32), Y(0.84)], [X(-0.02), Y(0.84)]]), '#ffffff', '#bcd8ea', 5);
    } else for (let i = 0; i < 90; i++) { const x = x0 + r() * w * 1.1, y = y0 + r() * (y1 - y0), l = 30 + r() * 90; alpha(c, 0.18 + r() * 0.3, () => K.line(c, r, [[x, y], [x - l, y + l * 0.42]], 2 + r() * 4.5, '#f2fafc', 1)); }
    // les congères de devant
    P.forme(c, r, lisse([[X(-0.04), Y(0.84)], [X(0.12), Y(0.78)], [X(0.3), Y(0.83)], [X(0.52), Y(0.77)], [X(0.75), Y(0.83)], [X(0.92), Y(0.78)], [X(1.04), Y(0.82)], [X(1.06), Y(1.12)], [X(-0.06), Y(1.12)]]), '#ffffff', '#a9cbe0', 6);
    // un fanion rouge, pour retrouver la porte
    if (!beau) { K.line(c, r, [[X(0.9), Y(0.86)], [X(0.905), Y(0.46)]], 9, INK, 0.8); K.line(c, r, [[X(0.9), Y(0.86)], [X(0.905), Y(0.46)]], 3.5, '#b9834f', 0.8); K.shape(c, r, fil([[X(0.905), Y(0.46)], [X(0.86), Y(0.45)], [X(0.82), Y(0.49)], [X(0.785), Y(0.47)], [X(0.8), Y(0.55)], [X(0.85), Y(0.57)], [X(0.905), Y(0.56)]]), '#d8553c', 6); }
    c.restore();
  }
  // le bonhomme de neige (240 x 330), dehors, contre la vitre : trop d'yeux, un sourire trop large
  function bonhomme(c, r) {
    P.forme(c, r, lisse(rond(120, 262, 96, 78, 14)), '#ffffff', '#a9cbe0', 8); P.forme(c, r, lisse(rond(120, 158, 68, 60, 14)), '#ffffff', '#b9d6e6', 8); P.forme(c, r, lisse(rond(120, 78, 50, 47, 14)), '#ffffff', '#c3dcea', 8);
    [[1, [[182, 148], [214, 116], [226, 74]], [[226, 74], [214, 52]], [[226, 74], [236, 50]], [[222, 92], [206, 78]]], [0, [[58, 164], [26, 190], [12, 222]], [[12, 222], [2, 240]], [[12, 222], [24, 240]]]].forEach(b => b.slice(1).forEach(p => K.line(c, r, p, 8, '#4a2c1c', 1)));
    K.shape(c, r, [[62, 40], [178, 32], [180, 46], [64, 54]], '#33304a', 6); K.shape(c, r, [[84, 40], [80, -2 + 6], [154, 0 + 4], [160, 34]], '#33304a', 6); K.line(c, r, [[84, 34], [158, 28]], 9, '#c23a2c', 0.6);
    [[102, 70, 7], [138, 68, 8], [120, 58, 5], [90, 84, 4.5], [152, 82, 4.5]].forEach(q => K.blob(c, r, q[0], q[1], q[2], q[2] * 1.1, INK, 0)); K.shape(c, r, [[116, 78], [118, 92], [74, 92]], '#e8842c', 5); K.line(c, r, fil([[92, 100], [106, 112], [124, 115], [142, 110], [156, 96]]), 5.5, INK, 0.5); [100, 112, 124, 136, 147].forEach((x, i) => K.line(c, r, [[x, 105 + [0, 6, 8, 6, 0][i]], [x, 113 + [0, 5, 6, 4, 0][i]]], 3.5, INK, 0.3));
    P.forme(c, r, lisse([[74, 116], [120, 132], [166, 114], [172, 132], [122, 152], [70, 134]]), '#d8553c', '#a5322a', 6); K.shape(c, r, lisse([[146, 138], [168, 132], [178, 188], [154, 192]]), '#c23a2c', 6); [168, 190].forEach(y => K.blob(c, r, 116, y, 6, 6, INK, 0));
  }
  // une fougère de givre qui part d'un coin (dx, dy : le côté où elle pousse)
  function givre(c, r, x, y, dx, dy, s) {
    alpha(c, 0.5, () => K.shape(c, r, lisse([[x, y], [x + dx * s * 0.8, y], [x + dx * s * 0.34, y + dy * s * 0.24], [x + dx * s * 0.2, y + dy * s * 0.44], [x, y + dy * s * 0.9]], 4), '#f4fcfd', 0));
    for (let k = 0; k < 6; k++) { const a = (k + 0.5) / 6 * PI / 2, l = s * (0.8 + r() * 0.6), q = t => [x + dx * Math.cos(a + t * 0.12) * l * t, y + dy * Math.sin(a + t * 0.12) * l * t]; alpha(c, 0.92, () => { K.line(c, r, [q(0), q(0.5), q(1)], 3.4, '#ffffff', 0.4); for (let j = 2; j < 8; j++) { const p = q(j / 8), m = l * 0.2 * (1 - j / 9); [-0.7, 0.7].forEach(d => K.line(c, r, [p, [p[0] + dx * Math.cos(a + d) * m, p[1] + dy * Math.sin(a + d) * m]], 2.2, '#ffffff', 0.2)); } }); }
  }
  // le cadre de la fenêtre (752 x 528), sans ses vitres : il se pose devant la tempête
  function cadreFenetre(c, r) {
    const V = [[28, 26, 262, 494], [282, 26, 470, 494], [490, 26, 724, 494]], W = 752, H = 528; c.save(); c.beginPath(); c.rect(0, 0, W, H); V.forEach(q => c.rect(q[0], q[1], q[2] - q[0], q[3] - q[1])); c.clip('evenodd');
    P.forme(c, r, [[4, 4], [W - 4, 4], [W - 4, H - 20], [4, H - 20]], '#b57a45', '#8a5528', 0); for (let k = 0; k < 22; k++) { const v = r() < 0.5, x = r() * W, y = r() * H; alpha(c, 0.5, () => K.line(c, r, v ? [[x, y], [x + 2, y + 80]] : [[x, y], [x + 90, y + 2]], 2.4, '#5e3a1c', 0.8)); } c.restore();
    K.shape(c, r, [[4, 4], [W - 4, 4], [W - 4, H - 18], [4, H - 18]], null, 7); V.forEach(q => { K.shape(c, r, [[q[0], q[1]], [q[2], q[1]], [q[2], q[3]], [q[0], q[3]]], null, 6);
      // le givre au coin des vitres
[[q[0], q[3], 1, -1, 1], [q[2], q[3], -1, -1, 1], [q[0], q[1], 1, 1, 0.62], [q[2], q[1], -1, 1, 0.62]].forEach(g => givre(c, r, g[0], g[1], g[2], g[3], 74 * g[4]));
      alpha(c, 0.28, () => { K.line(c, r, [[lerp(q[0], q[2], 0.2), q[3] - 90], [lerp(q[0], q[2], 0.62), q[1] + 60]], 12, '#ffffff', 0.8); K.line(c, r, [[lerp(q[0], q[2], 0.36), q[3] - 80], [lerp(q[0], q[2], 0.72), q[1] + 110]], 6, '#ffffff', 0.8); }); });
    P.forme(c, r, [[-6, H - 34], [W + 6, H - 34], [W + 6, H - 4], [-6, H - 4]], '#c98f55', '#8a5528', 7); neige(c, r, 24, 250, H - 34, 24); neige(c, r, 500, 730, H - 34, 28);
  }
  // la carte du monde plat, avec son mur de glace tout autour : une épingle, « vous êtes ici »
  function carteMonde(c, r, cx, cy, s) {
    at(c, cx, cy, s, () => {
      K.shape(c, r, [[-138, -106], [136, -112], [142, 108], [-134, 112]], '#1a1430', 0); c.save(); c.translate(-6, -7); P.forme(c, r, [[-138, -106], [136, -112], [142, 108], [-134, 112]], '#f6eed6', '#e0d0a8', 6);
      K.blob(c, r, 0, 0, 96, 96, '#f2fbfd', 6); K.blob(c, r, 0, 0, 80, 80, '#6fa3cc', 4); for (let k = 0; k < 24; k++) { const a = k * TAU / 24; K.line(c, r, [pol(0, 0, 83, a), pol(0, 0, 93, a + 0.03)], 3, '#7fb2d2', 0.4); }
      [[[-8, -14], [12, -26], [34, -34], [52, -20], [40, -6], [46, 14], [26, 20], [10, 6]], [[-20, -8], [-34, -28], [-56, -26], [-50, -4], [-36, 8], [-44, 30], [-34, 46], [-24, 22]], [[2, 24], [18, 30], [22, 50], [6, 62], [-4, 44]], [[46, 32], [58, 34], [54, 48], [42, 46]]].forEach(p => K.shape(c, r, lisse(p, 4), '#8fb98a', 3.4));
      [-1, 1].forEach(m => K.line(c, r, [[0, 0], [m * 80, 0]], 1.8, '#3f63a8', 0.4)); K.line(c, r, [[0, -80], [0, 80]], 1.8, '#3f63a8', 0.4); K.line(c, r, arc(0, 0, 42, 42, 0, TAU, 40), 1.8, '#3f63a8', 0.4);
      K.line(c, r, [[62, 62], [76, 40]], 5, INK, 0.3); K.blob(c, r, 78, 36, 11, 11, RED, 5); K.line(c, r, arc(60, 64, 15, 9, 0, TAU, 14), 4, RED, 0.6); [[-126, -96], [126, -100], [130, 98], [-124, 100]].forEach(q => K.blob(c, r, q[0], q[1], 5, 5, LAITON, 3)); c.restore();
    });
  }
  // la boîte rouge des urgences : en cas de doute, un lance-flammes
  function urgence(c, r, x, y) {
    at(c, x, y, 1, () => {
      box(c, r, -84, -96, 100, 112, '#1a1430', 0); P.forme(c, r, [[-92, -104], [92, -104], [92, 104], [-92, 104]], '#e0553f', '#a5322a', 7); box(c, r, -76, -88, 76, 88, '#5c2026', 5); alpha(c, 0.9, () => P.halo(c, 0, 0, 100, '255,170,110', 0.35));
      // le lance-flammes : deux bouteilles, un tuyau, une veilleuse qui attend
      [[-44, 0], [-12, 6]].forEach(q => { P.forme(c, r, lisse([[q[0] - 15, -34], [q[0], -46], [q[0] + 15, -34], [q[0] + 15, 50], [q[0], 58], [q[0] - 15, 50]]), '#8fb98a', '#4d7f62', 6); box(c, r, q[0] - 6, -58, q[0] + 6, -44, LAITON, 4); }); K.line(c, r, [[-60, 8], [4, 8]], 7, INK, 0.4);
      K.line(c, r, fil([[-12, -56], [10, -72], [30, -52], [24, -16], [34, 20]]), 12, INK, 0.5); K.line(c, r, fil([[-12, -56], [10, -72], [30, -52], [24, -16], [34, 20]]), 5, '#98a2b8', 0.5); at(c, 40, 22, 1, () => { K.shape(c, r, [[-10, 40], [10, 40], [12, -30], [-12, -30]], '#565d78', 6); K.shape(c, r, [[-8, -30], [8, -30], [14, -52], [-14, -52]], '#98a2b8', 5); K.line(c, r, [[10, 6], [24, 14]], 7, INK, 0.3); }, 0.12); P.flamme(c, 48, -28, 9, 30, 1, { lw: 3 });
      alpha(c, 0.3, () => { K.line(c, r, [[-58, 66], [22, -78]], 16, '#ffffff', 0.6); K.line(c, r, [[-26, 78], [52, -62]], 7, '#ffffff', 0.6); }); K.shape(c, r, [[-76, -88], [76, -88], [76, 88], [-76, 88]], null, 6);
      // le petit marteau, au bout de sa chaîne
      P.chainette(c, r, 84, 92, 116, 60, 26, 3.4); at(c, 118, 40, 1, () => { K.line(c, r, [[0, 26], [0, -22]], 10, INK, 0.3); K.line(c, r, [[0, 26], [0, -22]], 4.5, '#b9834f', 0.3); K.shape(c, r, [[-17, -34], [17, -34], [17, -18], [-17, -18]], '#98a2b8', 5); }, 0.22);
    });
  }
  // la trappe du chien : dans le noir, trois yeux
  function trappe(c, r, x0, y0, x1, y1) {
    const cx = (x0 + x1) / 2, w = x1 - x0; P.forme(c, r, P.archePts(cx, y1, w, y1 - y0), '#b57a45', '#7a4a24', 7); const t = P.archePts(cx, y1, w - 30, y1 - y0 - 16); K.shape(c, r, t, '#141022', 5);
    [[-22, 66, 11], [16, 62, 13], [-2, 92, 8]].forEach(q => { K.blob(c, r, cx + q[0], y0 + q[1], q[2], q[2] * 0.95, YELLOW, 3.5); K.blob(c, r, cx + q[0] + 1, y0 + q[1], q[2] * 0.26, q[2] * 0.72, INK, 0); });
    // le battant, soulevé, et une gamelle
    at(c, cx - w / 2 + 14, y0 + 26, 1, () => { P.forme(c, r, [[0, 0], [22, 10], [26, 96], [2, 108]], '#d8a468', '#9c6536', 5); K.line(c, r, [[12, 14], [13, 96]], 3, '#6b3f1e', 0.5); });
  }
  // une guirlande d'ampoules, d'un clou à l'autre : il faut bien fêter quelque chose
  function guirlande(c, r, pts) {
    const teintes = [['#e0553f', '255,120,90'], [YELLOW, '255,214,120'], ['#5b9ad8', '130,190,255'], ['#7fc08a', '150,235,170']]; let n = 0;
    for (let s = 0; s < pts.length - 1; s++) { const a = pts[s], b = pts[s + 1], p = []; for (let k = 0; k <= 16; k++) { const t = k / 16; p.push([lerp(a[0], b[0], t), lerp(a[1], b[1], t) + Math.sin(t * PI) * 15]); } K.line(c, r, p, 5, INK, 0.6); for (let k = 2; k < 16; k += 3) { const q = p[k], t = teintes[n++ % 4]; P.lueur(c, q[0], q[1] + 16, 46, t[1], 0.55); K.line(c, r, [[q[0], q[1]], [q[0], q[1] + 8]], 8, INK, 0.2); K.blob(c, r, q[0], q[1] + 18, 8.5, 11, t[0], 4.5); K.blob(c, r, q[0] - 2.5, q[1] + 14, 2.4, 3.2, '#ffffff', 0); } }
    pts.forEach(q => K.blob(c, r, q[0], q[1], 5, 5, '#39425c', 3.5));
  }
  // les patères : une écharpe, un bonnet, une moufle toute seule
  function pateres(c, r, x, y) {
    P.forme(c, r, [[x, y], [x + 330, y], [x + 330, y + 24], [x, y + 24]], '#b57a45', '#7a4a24', 6); [50, 165, 280].forEach(k => { K.line(c, r, [[x + k, y + 12], [x + k, y + 30]], 13, INK, 0.3); K.line(c, r, [[x + k, y + 12], [x + k, y + 30]], 6, LAITON, 0.3); });
    at(c, x + 50, y + 26, 1, () => { [[-20, 0.06, 104], [12, -0.05, 118]].forEach(q => at(c, q[0], 0, 1, () => { P.dans(c, r, [[-16, -6], [18, -6], [20, q[2]], [-18, q[2]]], 6, () => { c.fillStyle = '#d8553c'; c.fillRect(-40, -20, 90, 160); for (let k = 0; k < 6; k++) { c.fillStyle = OS; c.fillRect(-40, 10 + k * 26, 90, 9); } }); [-12, -4, 4, 13].forEach(d => K.line(c, r, [[d, q[2]], [d - 1, q[2] + 13]], 4, INK, 0.3)); }, q[1])); K.line(c, r, arc(0, 0, 26, 18, PI, TAU, 10), 20, INK, 0.4); K.line(c, r, arc(0, 0, 26, 18, PI, TAU, 10), 10, '#d8553c', 0.4); });
    at(c, x + 165, y + 66, 1, () => { P.forme(c, r, [[-46, 34]].concat(arc(0, 34, 46, 66, PI, TAU, 14)).concat([[46, 34]]), '#5b86c0', '#3f63a8', 7); [-20, 4, 28].forEach(d => alpha(c, 0.6, () => K.line(c, r, [[d - 6, 26], [d * 0.6 - 4, -16]], 4, '#a9cbe8', 0.5))); P.forme(c, r, [[-54, 30], [54, 30], [52, 56], [-52, 56]], '#f6eed6', '#d8c79c', 6); K.blob(c, r, 0, -38, 16, 15, '#f6eed6', 6); });
    at(c, x + 280, y + 30, 1, () => { P.forme(c, r, lisse([[-22, 0], [22, 0], [26, 44], [22, 84], [0, 96], [-22, 84], [-26, 60], [-46, 58], [-46, 40], [-24, 34]]), '#7fae8a', '#4d7f62', 6); box(c, r, -24, -4, 24, 14, OS, 5); }, 0.05);
  }
  function machin(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    rondins(c, r, -10, 1930, 52, 650, 100);
    // la fenêtre et la tempête
    alpha(c, 0.4, () => { c.filter = 'blur(12px)'; box(c, r, 590, 92, 1352, 622, '#1a1430', 0); c.filter = 'none'; }); dehors(c, r, 604, 96, 1316, 576, false); c.save(); c.translate(584, 78); cadreFenetre(c, r); c.restore();
    // la poutre du plafond, ses glaçons
    P.forme(c, r, [[-20, -20], [1940, -20], [1940, 70], [-20, 70]], '#8a5528', '#6b3f1e', 6); glacons(c, r, 20, 560, 71, 34, 26); glacons(c, r, 1370, 1700, 71, 34, 26);
    carteMonde(c, r, 178, 214, 0.84); at(c, 0, 0, 1, () => { c.translate(424, 214); c.scale(0.9, 0.9); urgence(c, r, 0, 0); });
    // l'étagère des bocaux
    [96, 520].forEach(x => { P.forme(c, r, [[x - 10, 478], [x + 10, 478], [x + 10, 494], [x - 4, 530], [x - 10, 530]], '#8a5528', '#5e3a1c', 6); }); P.forme(c, r, [[48, 462], [568, 462], [572, 484], [44, 484]], '#dda86e', '#9c6536', 7); alpha(c, 0.35, () => { c.filter = 'blur(6px)'; box(c, r, 56, 490, 560, 506, '#1a1430', 0); c.filter = 'none'; });
    pateres(c, r, 62, 520); trappe(c, r, 438, 500, 572, 660);
    // le givre dans les coins de la pièce
    givre(c, r, 1924, 636, -1, -1, 120); givre(c, r, -4, 636, 1, -1, 84); givre(c, r, 1924, 74, -1, 1, 90);
    guirlande(c, r, [[-10, 74], [300, 75], [584, 73], [860, 70], [1100, 70], [1340, 73], [1640, 75], [1930, 74]]);
    // la table : de grandes planches claires, vues d'un peu haut
    alpha(c, 0.5, () => { c.filter = 'blur(12px)'; box(c, r, -20, 622, 1940, 646, '#1a1430', 0); c.filter = 'none'; });
    P.ciel(c, 640, 1080, [[0, '#d9b07a'], [0.25, '#eccb97'], [1, '#dcb17a']]); c.save(); c.beginPath(); c.rect(0, 640, 1920, 440); c.clip();
    for (let i = -9; i <= 9; i++) { const f = y => 960 + i * lerp(150, 236, (y - 640) / 440); K.line(c, r, [[f(640), 640], [f(1080), 1080]], 3.6, '#7a4d2d', 1); for (let k = 0; k < 7; k++) { const u = r(), y = 660 + r() * 360, l = 50 + r() * 90, x = g => 960 + (i + u) * lerp(150, 236, (g - 640) / 440); alpha(c, 0.4, () => K.line(c, r, [[x(y), y], [x(y + l) + (r() - 0.5) * 5, y + l]], 2.4, '#a87844', 0.8)); } }
    // des ronds de tasse, une brûlure
    [[486, 924, 40, 15], [1436, 936, 44, 16], [964, 958, 36, 13]].forEach(q => alpha(c, 0.32, () => K.line(c, r, arc(q[0], q[1], q[2], q[3], 0.4, TAU - 0.1, 26), 5, '#7a4d2d', 0.8))); c.restore();
    K.line(c, r, [[-10, 641], [1930, 641]], 8, INK, 1); alpha(c, 0.7, () => K.line(c, r, [[-10, 650], [1930, 650]], 5, '#fbe6bd', 1));
    P.lumiere(c, { ombre: '#2a1e48', force: 0.06, haut: 0.1, bas: 0.04, feux: [{ x: 320, y: 300, r: 620, k: 1, c: '255,214,140', a: 0.2 }, { x: 1610, y: 330, r: 620, k: 1, c: '255,214,140', a: 0.2 }, { x: 960, y: 330, r: 520, k: 1, c: '170,215,245', a: 0.14 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.24, 960, 540, 860, 1400);
  }

  // ================================================================== LE BLOC DE GLACE (470 x 430) : derrière l'objet, puis devant
  const FACE = [[22, 82], [382, 70], [392, 404], [32, 414]], DESSUS = [[22, 82], [92, 24], [442, 14], [382, 70]], COTE = [[382, 70], [442, 14], [450, 338], [392, 404]];
  const chemin = (c, p) => { c.beginPath(); p.forEach((q, i) => i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1])); c.closePath(); };
  function blocFond(c, r) {
    const g = c.createRadialGradient(207, 240, 30, 207, 240, 270); g.addColorStop(0, '#f4fcfd'); g.addColorStop(0.6, '#cfeaf2'); g.addColorStop(1, '#8fc3dc');
    K.shape(c, r, FACE, g, 0); K.shape(c, r, DESSUS, degrade(c, 0, 14, 0, 82, '#ffffff', '#cfeaf2'), 0); K.shape(c, r, COTE, degrade(c, 382, 0, 450, 0, '#8fc3dc', '#5f9cc4'), 0);
    // l'arête du fond, qu'on voit au travers
    alpha(c, 0.5, () => { K.line(c, r, [[92, 26], [100, 346], [450, 336]], 4, '#5f9cc4', 0.8); K.line(c, r, [[100, 346], [32, 412]], 4, '#5f9cc4', 0.8); });
  }
  function blocDevant(c, r) {
    c.save(); chemin(c, FACE); c.clip(); c.fillStyle = 'rgba(196,232,244,0.2)'; c.fillRect(0, 0, 470, 430);
    // de grands reflets en biais, des bulles, des fêlures, du givre au bord
    [[70, 34, 0.42], [128, 12, 0.36], [300, 22, 0.26]].forEach(q => alpha(c, q[2], () => K.line(c, r, [[q[0] - 60, 430], [q[0] + 110, 60]], q[1], '#ffffff', 1.2)));
    for (let i = 0; i < 34; i++) { const x = 30 + r() * 350, y = 90 + r() * 310, q = 2 + r() * 5; alpha(c, 0.75, () => { K.blob(c, r, x, y, q, q, 'rgba(255,255,255,0.55)', 0); K.line(c, r, arc(x, y, q, q, 0, TAU, 10), 1.6, '#5f9cc4', 0.2); }); }
    [[[24, 190], [74, 214], [96, 262], [80, 300]], [[96, 262], [138, 280]], [[390, 150], [340, 168], [318, 142]], [[340, 168], [330, 214]], [[250, 412], [262, 372], [306, 350]], [[262, 372], [230, 350]]].forEach(p => { K.line(c, r, p, 5, 'rgba(255,255,255,0.85)', 1.2); K.line(c, r, p.map(q => [q[0] + 3, q[1] + 3]), 2.2, '#4f8fb8', 1.2); });
    const gv = c.createRadialGradient(207, 240, 170, 207, 240, 280); gv.addColorStop(0, 'rgba(255,255,255,0)'); gv.addColorStop(1, 'rgba(255,255,255,0.7)'); c.fillStyle = gv; c.fillRect(0, 0, 470, 430); c.restore();
    c.save(); chemin(c, COTE); c.clip(); [[400, 0.4], [426, 0.25]].forEach(q => alpha(c, q[1], () => K.line(c, r, [[q[0], 30], [q[0] + 6, 400]], 9, '#ffffff', 1.4))); c.restore();
    [FACE, DESSUS, COTE].forEach(p => K.shape(c, r, p, null, 8)); alpha(c, 0.9, () => { K.line(c, r, [[34, 92], [372, 80]], 5, '#ffffff', 0.8); K.line(c, r, [[34, 96], [42, 396]], 5, '#ffffff', 0.8); K.line(c, r, [[104, 34], [420, 25]], 4, '#ffffff', 0.8); });
    // l'eau qui goutte
    glacons(c, r, 52, 380, 408, 22, 38);
  }
  // le petit bloc (320 x 320) : quand la copie est trouvée, il y en a deux, et on compare
  function cube(c, r, devant) { c.save(); c.scale(0.7, 0.74); if (devant) blocDevant(c, r); else blocFond(c, r); c.restore(); }
  // les pinces (190 x 170) au bout de la chaîne : l'anneau en haut à (95, 14), les pointes dans la glace
  function pince(c, r) {
    [-1, 1].forEach(m => { const p = fil([[95 + m * 6, 44], [95 + m * 52, 62], [95 + m * 80, 100], [95 + m * 66, 146], [95 + m * 46, 156]]); K.line(c, r, p, 23, INK, 0.5); K.line(c, r, p, 12, '#76829f', 0.5); K.line(c, r, p.map(q => [q[0] - 2, q[1] - 3]), 3.6, '#c3cde2', 0.5); });
    [-1, 1].forEach(m => { K.line(c, r, [[95, 52], [95 - m * 30, 22]], 17, INK, 0.4); K.line(c, r, [[95, 52], [95 - m * 30, 22]], 8, '#76829f', 0.4); }); K.line(c, r, arc(95, 18, 32, 13, 0, TAU, 20), 13, INK, 0.4); K.line(c, r, arc(95, 18, 32, 13, 0, TAU, 20), 6, '#98a2b8', 0.4); K.blob(c, r, 95, 52, 11, 11, LAITON, 5.5);
  }
  // la chaîne (40 x 480), qu'on allonge en la répétant
  function chaine(c, r) { for (let k = 0; k < 13; k++) { const y = 18 + k * 37; if (k % 2) { K.line(c, r, [[20, y - 14], [20, y + 14]], 15, INK, 0.3); K.line(c, r, [[20, y - 13], [20, y + 13]], 7, '#98a2b8', 0.3); } else { K.line(c, r, arc(20, y, 10, 18, 0, TAU, 20), 13, INK, 0.3); K.line(c, r, arc(20, y, 10, 18, 0, TAU, 20), 5.5, '#aeb8cf', 0.3); } } }
  // l'étiquette du bloc (500 x 84) : ce que TU vois
  function etiquette(c, r) { K.line(c, r, fil([[250, 0], [246, 10], [250, 22]]), 6, INK, 0.4); const p = [[26, 16], [474, 12], [492, 30], [490, 62], [472, 78], [24, 78], [8, 60], [10, 32]]; K.shape(c, r, p.map(q => [q[0] + 4, q[1] + 6]), 'rgba(20,14,34,0.55)', 0); P.forme(c, r, p, '#fbf3dc', '#e6d6ac', 7); [[30, 46], [470, 45]].forEach(q => { K.blob(c, r, q[0], q[1], 7, 7, '#c23a2c', 4); }); }

  // ================================================================== LA TABLE : le sang, l'aiguille, les bocaux
  // une coupelle (280 x 150) ; plein : le sang dedans
  function coupelle(c, r, plein) {
    P.ombre(c, 142, 116, 136, 28, 0.6); P.forme(c, r, arc(140, 78, 118, 46, 0, PI, 26).concat(arc(140, 58, 126, 48, PI, 0, 26)), '#e8f5f8', '#8fb9cc', 8); K.blob(c, r, 140, 58, 126, 48, '#dff1f6', 8);
    if (plein) { P.forme(c, r, lisse(rond(140, 63, 106, 37, 16)), '#a51f1c', '#d8392c', 6); alpha(c, 0.9, () => { K.line(c, r, arc(140, 63, 86, 26, PI * 1.08, PI * 1.38, 9), 7, '#ff9a80', 0.5); K.line(c, r, arc(140, 63, 86, 26, PI * 0.16, PI * 0.3, 6), 5, '#ff7a60', 0.5); }); [[178, 58, 8], [196, 66, 5], [104, 72, 6]].forEach(q => { K.blob(c, r, q[0], q[1], q[2], q[2] * 0.62, '#ef6a54', 3); }); }
    else { [[96, 62, 19, 7], [170, 72, 26, 8], [140, 48, 12, 4], [206, 56, 9, 4]].forEach(q => K.blob(c, r, q[0], q[1], q[2], q[3], '#c9302a', 3)); }
    alpha(c, 0.9, () => { K.line(c, r, arc(140, 58, 117, 40, PI * 1.06, PI * 1.32, 9), 6, '#ffffff', 0.5); K.line(c, r, arc(140, 80, 112, 42, PI * 0.62, PI * 0.8, 6), 6, '#ffffff', 0.5); });
  }
  // le fil de cuivre chauffé (120 x 340), le bout en (60, 326)
  function aiguille(c, r) {
    P.forme(c, r, lisse([[42, 14], [60, 6], [78, 14], [84, 70], [78, 128], [60, 136], [42, 128], [36, 70]]), '#d8794a', '#8e3a24', 7); [40, 66, 92].forEach(y => K.line(c, r, [[38, y], [82, y]], 5, '#5c2026', 0.4)); reflet(c, r, [[50, 24], [47, 70], [50, 116]], 5, 0.55); box(c, r, 46, 130, 74, 150, '#98a2b8', 6);
    P.halo(c, 60, 312, 58, '255,150,70', 0.85); K.line(c, r, [[60, 150], [60, 326]], 16, INK, 0.6); K.line(c, r, [[60, 150], [60, 324]], 8, degrade(c, 0, 150, 0, 326, '#c9773a', '#e8842c', '#ffd070', '#fff6d8'), 0.6);
  }
  // un petit nuage de vapeur (220 x 220)
  function vapeur(c, r) { const p = lisse([[110, 200], [70, 190], [44, 160], [56, 128], [30, 100], [52, 62], [92, 54], [112, 24], [148, 44], [180, 60], [186, 100], [168, 128], [184, 160], [150, 192]]); K.shape(c, r, p, 'rgba(255,255,255,0.94)', 7); alpha(c, 0.8, () => { K.line(c, r, arc(96, 104, 30, 26, PI * 0.9, PI * 1.9, 12), 5, '#a9c3d4', 0.8); K.line(c, r, arc(140, 142, 24, 22, PI * 1.1, PI * 2.1, 12), 5, '#a9c3d4', 0.8); }); }
  // le sang qui bondit (300 x 300) : une flaque avec des pattes ; 0 ramassé, 1 en l'air, 2 debout
  const PATTES = [[[-58, 40, -96, 50, -112, 98], [-34, 58, -58, 84, -66, 112], [34, 58, 58, 84, 66, 112], [58, 40, 96, 50, 112, 98]], [[-60, 6, -104, -20, -132, 26], [-46, 46, -96, 62, -120, 112], [46, 46, 96, 62, 120, 112], [60, 6, 104, -20, 132, 26]], [[-54, 34, -92, 16, -104, 112], [-26, 54, -46, 70, -46, 124], [26, 54, 46, 70, 46, 124], [54, 34, 92, 16, 104, 112]]];
  function sang(c, r, k) {
    c.save(); c.translate(150, [168, 140, 140][k]); const w = [84, 66, 72][k], h = [54, 74, 66][k];
    PATTES[k].forEach(p => { const q = fil([[p[0], p[1]], [p[2], p[3]], [p[4], p[5]]], 7); K.line(c, r, q, 17, INK, 0.5); K.line(c, r, q, 8, '#c9302a', 0.5); K.blob(c, r, p[4] + (p[4] > 0 ? 7 : -7), p[5] + 3, 13, 8, '#a51f1c', 5); });
    // deux yeux au bout de deux tiges : ils ne regardent pas pareil
    [[-1, 34, 17], [1, 46, 22]].forEach((e, i) => { const x = e[0] * w * 0.42, y = -h * 0.72 - e[1]; K.line(c, r, fil([[x * 0.8, -h * 0.6], [x * 1.1, -h * 0.8 - e[1] * 0.3], [x, y]]), 15, INK, 0.4); K.line(c, r, fil([[x * 0.8, -h * 0.6], [x * 1.1, -h * 0.8 - e[1] * 0.3], [x, y]]), 6.5, '#c9302a', 0.4); K.blob(c, r, x, y, e[2], e[2], '#fffaf0', 6); K.blob(c, r, x + [5, -6][i], y + [3, -4][i], e[2] * 0.36, e[2] * 0.5, INK, 0); });
    const corps = []; for (let i = 0; i < 20; i++) { const a = i * TAU / 20, q = 1 + 0.06 * Math.sin(a * 3 + k) + 0.05 * Math.sin(a * 7); corps.push([Math.cos(a) * w * q, Math.sin(a) * h * q]); } P.forme(c, r, lisse(corps, 3), '#e8503c', '#9c1d1a', 9); reflet(c, r, arc(0, 0, w * 0.72, h * 0.7, PI * 1.1, PI * 1.36, 7), 9, 0.7, '#ffb09a');
    // la bouche, trop de dents
    const b = lisse([[-w * 0.56, h * 0.06], [0, h * 0.24], [w * 0.56, h * 0.02], [w * 0.42, h * 0.46], [0, h * 0.64], [-w * 0.42, h * 0.5]]); P.dans(c, r, b, 6, () => { c.fillStyle = '#3b0f1c'; c.fillRect(-100, -60, 200, 160); for (let i = 0; i < 7; i++) { const x = lerp(-w * 0.46, w * 0.46, i / 6); K.shape(c, r, [[x - 8, h * 0.02], [x + 8, h * 0.02], [x, h * 0.36]], '#fffaf0', 3); if (i < 6) K.shape(c, r, [[x + 2, h * 0.72], [x + 16, h * 0.72], [x + 9, h * 0.44]], '#fffaf0', 3); } });
    // des gouttes qui n'ont pas suivi
    if (k === 1) [[-96, 104, 9], [84, 128, 7], [-20, 122, 11], [30, 104, 6]].forEach(q => K.shape(c, r, lisse([[q[0], q[1] - q[2] * 1.7], [q[0] + q[2], q[1]], [q[0], q[1] + q[2]], [q[0] - q[2], q[1]]]), '#d8392c', 4)); c.restore();
  }
  // un bocal (150 x 190) ; plein : une copie dedans, l'œil contre le verre
  function bocal(c, r, plein) {
    P.ombre(c, 76, 178, 68, 12, 0.6); const v = lisse([[34, 40], [116, 40], [134, 62], [136, 120], [132, 170], [112, 182], [38, 182], [18, 170], [14, 120], [16, 62]]);
    P.dans(c, r, v, 0, () => { c.fillStyle = plein ? 'rgba(214,236,232,0.95)' : 'rgba(224,242,246,0.62)'; c.fillRect(0, 0, 150, 190); if (plein) { c.fillStyle = degrade(c, 0, 70, 0, 184, '#e8503c', '#9c1d1a'); K.shape(c, r, lisse([[10, 96], [34, 74], [60, 86], [84, 70], [112, 84], [142, 96], [142, 192], [10, 192]]), degrade(c, 0, 70, 0, 184, '#e8503c', '#9c1d1a'), 7); } });
    if (plein) { [[52, 116, 21], [100, 108, 15]].forEach((q, i) => { K.blob(c, r, q[0], q[1], q[2], q[2], '#fffaf0', 6); K.blob(c, r, q[0] + [4, -4][i], q[1] + 2, q[2] * 0.4, q[2] * 0.52, INK, 0); }); K.line(c, r, fil([[40, 150], [62, 160], [88, 158], [112, 144]]), 7, INK, 0.5); [54, 72, 90].forEach(x => K.shape(c, r, [[x - 6, 155], [x + 6, 156], [x, 168]], '#fffaf0', 3)); [[20, 128], [130, 130]].forEach((q, i) => { K.blob(c, r, q[0], q[1], 9, 13, '#c9302a', 5); }); }
    K.shape(c, r, v, null, 8); alpha(c, 0.85, () => { K.line(c, r, [[30, 66], [28, 150]], 7, '#ffffff', 0.6); K.line(c, r, [[122, 74], [123, 108]], 5, '#ffffff', 0.6); });
    P.forme(c, r, [[24, 14], [126, 14], [126, 42], [24, 42]], '#e8bd52', '#a9762a', 7); [42, 62, 84, 106].forEach(x => K.line(c, r, [[x, 20], [x, 37]], 3.4, '#7a5520', 0.3)); if (plein) [58, 76, 94].forEach(x => K.blob(c, r, x, 10, 4, 2.6, INK, 0));
  }

  // la fiche (510 x 484), sur sa planche à pince : le papier va de (34, 74) à (476, 462)
  function fiche(c, r) {
    K.shape(c, r, [[20, 40], [500, 40], [502, 484], [22, 484]], 'rgba(26,20,48,0.5)', 0); P.forme(c, r, [[8, 28], [494, 28], [496, 474], [10, 474]], '#c08450', '#8a5528', 8); P.forme(c, r, [[32, 72], [472, 68], [476, 460], [36, 464]], '#fdf7e6', '#efe2c0', 5);
    alpha(c, 0.5, () => K.line(c, r, [[44, 136], [464, 134]], 3, '#8a5528', 0.8)); P.forme(c, r, [[168, 44], [336, 44], [350, 82], [154, 82]], '#c3cde2', '#76829f', 7); P.forme(c, r, arc(252, 44, 34, 34, PI, TAU, 12).concat([[286, 46], [218, 46]]), '#aeb8cf', '#76829f', 6); K.blob(c, r, 252, 30, 11, 11, '#c08450', 5); [184, 320].forEach(x => K.blob(c, r, x, 64, 5, 5, '#39425c', 0));
  }
  // une coche au crayon rouge (70 x 60)
  function coche(c, r) { K.line(c, r, fil([[10, 30], [26, 48], [60, 8]]), 11, '#c23a2c', 0.8); }
  // le papier où est notée la phrase qu'il a choisie (440 x 108), déchiré à droite ; dos : face cachée, avec un point d'interrogation au crayon
  function papier(c, r, dos) {
    const p = [[6, 6], [418, 4]]; for (let i = 0; i <= 8; i++) p.push([i % 2 ? 434 : 422, 6 + i * 11.5]); p.push([8, 100]);
    K.shape(c, r, p.map(q => [q[0] + 2, q[1] + 5]), 'rgba(40,24,20,0.45)', 0); P.forme(c, r, p, dos ? '#ead9b0' : '#fffaf0', dos ? '#d3bb86' : '#f0e4c6', 6);
    if (!dos) return; alpha(c, 0.5, () => [[34, 26, 150], [30, 50, 168], [36, 74, 140], [286, 28, 400], [270, 52, 404], [290, 76, 396]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[1] + 1]], 3, '#8a6a34', 0.8)));
    K.line(c, r, fil([[196, 36], [204, 20], [224, 15], [242, 26], [240, 44], [222, 56], [218, 70]]), 11, '#c23a2c', 0.7); K.blob(c, r, 218, 87, 7, 6.5, '#c23a2c', 0);
  }
  // deux vignettes de compte rendu (300 x 300) : l'aiguille dans un sang tout à fait normal, et une phrase fausse
  function piqueRate(c, r) {
    c.save(); c.translate(12, 138); c.scale(0.98, 0.98); coupelle(c, r, true); c.restore(); c.save(); c.translate(100, -52); c.scale(0.76, 0.76); aiguille(c, r); c.restore();
    [[168, 96, 0.5], [30, 104, 0.36]].forEach(q => { c.save(); c.translate(q[0], q[1]); c.scale(q[2], q[2]); vapeur(c, r); c.restore(); });
  }
  function phraseFausse(c, r) {
    c.save(); c.translate(150, 152); c.rotate(-0.1); c.translate(-150, -150); const p = [[34, 40], [266, 36], [272, 250], [240, 262], [212, 252], [176, 264], [140, 254], [104, 266], [70, 254], [38, 262]];
    K.shape(c, r, p.map(q => [q[0] + 5, q[1] + 8]), 'rgba(40,24,20,0.45)', 0); P.forme(c, r, p, '#fffaf0', '#f0e4c6', 8); [[62, 84, 238], [62, 122, 218], [62, 160, 240], [62, 198, 176]].forEach(q => K.line(c, r, [[q[0], q[1]], [(q[0] + q[2]) / 2, q[1] - 3], [q[2], q[1] + 1]], 9, '#6c5a50', 1.4));
    K.line(c, r, fil([[66, 62], [150, 146], [240, 236]]), 25, INK, 0.7); K.line(c, r, fil([[238, 58], [150, 150], [64, 240]]), 25, INK, 0.7); K.line(c, r, fil([[66, 62], [150, 146], [240, 236]]), 15, '#d8392c', 0.7); K.line(c, r, fil([[238, 58], [150, 150], [64, 240]]), 15, '#d8392c', 0.7); c.restore();
  }
  // des yeux dans le noir (300 x 160), trois sortes
  function yeux(c, r, k) { [[[90, 80, 34, 20], [210, 76, 38, 22]], [[62, 92, 22, 22], [120, 54, 26, 26], [184, 88, 20, 20], [240, 58, 28, 28]], [[150, 80, 62, 40]]][k].forEach(q => { P.halo(c, q[0], q[1], Math.min(74, q[2] * 2.1), '255,210,90', 0.35); K.shape(c, r, lisse([[q[0] - q[2], q[1]], [q[0], q[1] - q[3]], [q[0] + q[2], q[1]], [q[0], q[1] + q[3]]], 6), '#ffd75e', 5); K.blob(c, r, q[0], q[1], q[3] * 0.24, q[3] * 0.78, INK, 0); }); }

  Object.assign(window.minijeux, { OBJETS_GELES: OBJETS, objetGele: objet, MACHIN, machin, dehors, bonhomme, cadreFenetre, blocFond, blocDevant, cube, pinceGlace: pince, chaine, etiquette, coupelle, aiguille, vapeur, sang, bocal, ficheMachin: fiche, coche, papierDit: papier, piqueRate, phraseFausse, yeuxNoirs: yeux });
})();
