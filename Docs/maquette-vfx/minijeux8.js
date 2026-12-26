// Les événements en mini-jeux, lot 8 (demande de Loïc du 24 décembre 2026, 13 h 20) : Seau, clin d'œil à Saw. Suite de minijeux7.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames8.cs. Règles : Rules/Flow/LiveGame8.cs. Les places en capitales sont recopiées dans le C#.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, YELLOW = K.YELLOW;
  const OS = '#f3ead0', LAITON = '#d9a531', COBALT = '#2f55a4', SAUGE = '#7fa58c', TAU = Math.PI * 2, PI = Math.PI;
  const lerp = (a, b, t) => a + (b - a) * t, pol = (cx, cy, q, a) => [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };
  const rond = (cx, cy, rx, ry, n) => K.ellipsePts(cx, cy, rx, ry || rx, n || 36);
  const alpha = (c, a, fn) => { c.save(); c.globalAlpha = a; fn(); c.restore(); };
  const flou = (c, q, a, fn) => { c.save(); c.globalAlpha = a; c.filter = 'blur(' + q + 'px)'; fn(); c.restore(); };
  const lisse = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n; i++) { const a = p[(i + n - 1) % n], b = p[i], d = p[(i + 1) % n], e = p[(i + 2) % n]; for (let k = 0; k < (m || 5); k++) { const t = k / (m || 5), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } return o; };
  const fil = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.min(n - 1, i + 2)]; for (let k = 0; k < (m || 6); k++) { const t = k / (m || 6), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } o.push(p[n - 1]); return o; };
  const tube = (c, r, pts, w, col, clair, lw) => { const b = lw === undefined ? 7 : lw; K.line(c, r, pts, w + b * 2, INK, 0.6); K.line(c, r, pts, w, col, 0.6); if (clair) K.line(c, r, pts.map(p => [p[0] - w * 0.2, p[1] - w * 0.16]), Math.max(2, w * 0.24), clair, 0.6); };
  const perce = (c, r, dehors, trou, fill, lw) => { c.save(); c.beginPath(); [dehors, trou].forEach(q => { q.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); }); c.fillStyle = fill; c.fill('evenodd'); c.restore(); if (lw) { K.shape(c, r, dehors, null, lw); K.shape(c, r, trou, null, lw); } };
  const degrade = (c, x0, y0, x1, y1, ...s) => { const g = c.createLinearGradient(x0, y0, x1, y1); s.forEach((q, i) => g.addColorStop(i / (s.length - 1), q)); return g; };
  const reflet = (c, r, pts, w, a, col) => alpha(c, a === undefined ? 0.75 : a, () => K.line(c, r, pts, w || 8, col || '#fffdf4', 0.6));
  // un rectangle aux coins ronds
  const arrondi = (x0, y0, x1, y1, q, n) => [].concat(arc(x1 - q, y0 + q, q, q, -PI / 2, 0, n || 8), arc(x1 - q, y1 - q, q, q, 0, PI / 2, n || 8), arc(x0 + q, y1 - q, q, q, PI / 2, PI, n || 8), arc(x0 + q, y0 + q, q, q, PI, PI * 1.5, n || 8));

  // ================================================================== LES DOUZE FORMES (100 x 100), deux par deux : elles se ressemblent
  const FORMES = [
    // le cœur, la fraise
    (c, r, f, lw) => { K.shape(c, r, lisse([[50, 30], [62, 14], [82, 14], [93, 32], [86, 56], [50, 92], [14, 56], [7, 32], [18, 14], [38, 14]]), f, lw); },
    (c, r, f, lw) => { K.shape(c, r, lisse([[50, 28], [72, 20], [90, 34], [88, 58], [66, 86], [50, 96], [34, 86], [12, 58], [10, 34], [28, 20]]), f, lw); [[34, 46], [52, 42], [68, 48], [28, 62], [44, 62], [60, 64], [74, 62], [42, 78], [56, 80]].forEach(q => K.blob(c, r, q[0], q[1], 3.2, 4.4, INK, 0)); K.shape(c, r, [[50, 6], [58, 16], [78, 8], [70, 24], [84, 32], [62, 30], [50, 42], [38, 30], [16, 32], [30, 24], [22, 8], [42, 16]], f === null ? null : '#5d8f6c', lw * 0.8); },
    // la lune, le croissant
    (c, r, f, lw) => { K.shape(c, r, arc(56, 50, 46, 46, PI * 0.31, PI * 1.69, 26).concat(arc(78, 50, 38, 38, PI * 1.44, PI * 0.56, 20)), f, lw); K.line(c, r, arc(38, 38, 7, 6, 0.2, PI - 0.2, 6), 4, INK, 0.3); },
    (c, r, f, lw) => { K.shape(c, r, lisse([[84, 12], [54, 5], [22, 22], [8, 52], [22, 82], [54, 95], [84, 88], [82, 76], [60, 72], [50, 50], [60, 28], [82, 24]]), f, lw); [[[60, 6], [60, 29]], [[34, 14], [52, 40]], [[9, 44], [50, 49]], [[32, 87], [52, 60]], [[60, 94], [60, 71]]].forEach(q => K.line(c, r, q, 4.6, INK, 0.5)); },
    // l'étoile, l'étoile de mer
    (c, r, f, lw) => { const p = []; for (let i = 0; i < 10; i++) p.push(pol(50, 54, i % 2 ? 21 : 48, -PI / 2 + i * PI / 5)); K.shape(c, r, p, f, lw); },
    (c, r, f, lw) => { const p = []; for (let i = 0; i < 5; i++) { const a = -PI / 2 + 0.14 + i * TAU / 5; [[-0.32, 25], [-0.16, 40], [0, 47], [0.16, 40], [0.32, 25]].forEach(q => p.push(pol(50, 52, q[1], a + q[0]))); } K.shape(c, r, lisse(p, 3), f, lw); for (let i = 0; i < 5; i++) [16, 29].forEach(q => { const z = pol(50, 52, q, -PI / 2 + 0.14 + i * TAU / 5); K.blob(c, r, z[0], z[1], 3.4, 3.4, INK, 0); }); K.blob(c, r, 50, 52, 4, 4, INK, 0); },
    // le poisson, le bonbon
    (c, r, f, lw) => { K.shape(c, r, lisse([[6, 52], [24, 30], [48, 24], [68, 40], [92, 20], [88, 50], [94, 80], [68, 62], [48, 78], [24, 72]], 4), f, lw); K.blob(c, r, 25, 46, 5, 5, INK, 0); K.line(c, r, arc(28, 51, 14, 18, -1.1, 1.1, 8), 4, INK, 0.4); },
    (c, r, f, lw) => { [-1, 1].forEach(s => K.shape(c, r, [[50 + s * 22, 50], [50 + s * 46, 24], [50 + s * 39, 42], [50 + s * 48, 52], [50 + s * 39, 60], [50 + s * 46, 78]], f, lw)); K.shape(c, r, rond(50, 50, 28, 26), f, lw); K.line(c, r, fil([[36, 30], [44, 48], [38, 70]]), 4.6, INK, 0.4); K.line(c, r, fil([[56, 26], [64, 48], [58, 74]]), 4.6, INK, 0.4); },
    // l'os, le nœud papillon
    (c, r, f, lw) => { K.shape(c, r, lisse([[26, 42], [20, 26], [8, 28], [5, 42], [12, 50], [5, 58], [8, 72], [20, 74], [26, 60], [50, 57], [74, 60], [80, 74], [92, 72], [95, 58], [88, 50], [95, 42], [92, 28], [80, 26], [74, 42], [50, 43]], 4), f, lw); },
    (c, r, f, lw) => { [-1, 1].forEach(s => { K.shape(c, r, lisse([[50 + s * 6, 42], [50 + s * 26, 28], [50 + s * 44, 24], [50 + s * 41, 50], [50 + s * 44, 76], [50 + s * 26, 72], [50 + s * 6, 58]], 4), f, lw); K.line(c, r, [[50 + s * 14, 50], [50 + s * 32, 42]], 4, INK, 0.4); K.line(c, r, [[50 + s * 14, 54], [50 + s * 30, 60]], 4, INK, 0.4); }); K.shape(c, r, rond(50, 50, 12, 14, 20), f, lw); },
    // la main, le cactus
    (c, r, f, lw) => { K.shape(c, r, lisse([[30, 94], [28, 72], [10, 56], [8, 44], [18, 40], [30, 52], [27, 18], [34, 10], [42, 18], [44, 42], [46, 10], [54, 4], [61, 12], [60, 42], [66, 16], [75, 12], [80, 22], [76, 64], [70, 94]], 4), f, lw); K.line(c, r, [[32, 82], [68, 82]], 4.4, INK, 0.4); },
    (c, r, f, lw) => { K.shape(c, r, lisse([[38, 95], [38, 70], [18, 64], [12, 46], [15, 30], [25, 30], [27, 46], [38, 52], [38, 20], [50, 5], [62, 20], [62, 42], [73, 38], [74, 22], [85, 22], [88, 38], [80, 54], [62, 60], [62, 95]], 4), f, lw); [[50, 22], [46, 38], [55, 50], [47, 64], [54, 80], [19, 44], [80, 38]].forEach(q => { K.line(c, r, [[q[0] - 4, q[1] - 4], [q[0] + 4, q[1] + 4]], 3, INK, 0.2); K.line(c, r, [[q[0] + 4, q[1] - 4], [q[0] - 4, q[1] + 4]], 3, INK, 0.2); }); }
  ];
  // la forme seule, à l'encre, telle qu'elle est gravée sur le cadenas (80 x 80)
  const gravure = (c, r, k) => at(c, 4, 4, 0.72, () => FORMES[k](c, r, '#fff6dc', 7));

  // ================================================================== UNE CLÉ (178 x 88) : sa tête est la forme
  function cle(c, r, k) {
    const brun = '#8a5a18';
    [[122, 1], [146, 0.72]].forEach(q => K.shape(c, r, [[q[0] - 8, 48], [q[0] + 9, 48], [q[0] + 9, 48 + 28 * q[1]], [q[0] - 8, 48 + 28 * q[1]]], degrade(c, 0, 44, 0, 78, '#e0ac3d', '#a8741f'), 6));
    P.forme(c, r, arrondi(k === 2 || k === 3 ? 34 : 58, 36, 172, 54, 8, 4), '#f0c65a', '#b57e24', 6); reflet(c, r, [[92, 41], [160, 41]], 4, 0.8); K.shape(c, r, [[86, 30], [97, 30], [97, 60], [86, 60]], '#e0ac3d', 5.5);
    at(c, 1, 2, 0.84, () => FORMES[k](c, r, degrade(c, 0, 5, 0, 96, '#ffe08a', '#e2ae3c', brun === 1 ? brun : '#c08a2c'), 7.5));
  }

  // ================================================================== LES SEIZE OBJETS DE LA BAIGNOIRE : la taille de chacun est dans LiveSeau.W et H
  const TAILLES = [[176, 156], [236, 120], [150, 180], [216, 116], [160, 112], [156, 116], [112, 226], [196, 126], [176, 196], [156, 106], [210, 160], [206, 140], [206, 150], [240, 106], [180, 124], [120, 120]];
  const OBJETS = [
    // 0 : un canard en plastique
    (c, r) => {
      P.forme(c, r, lisse([[12, 86], [40, 78], [70, 84], [108, 82], [150, 70], [166, 60], [168, 92], [154, 130], [118, 148], [64, 148], [26, 130]]), '#f7d04c', '#e0a428', 8);
      K.shape(c, r, lisse([[76, 98], [110, 90], [146, 88], [140, 114], [110, 128], [82, 120]]), '#efbc38', 6); K.line(c, r, fil([[96, 108], [116, 106], [130, 100]]), 4, INK, 0.4);
      P.forme(c, r, rond(58, 48, 38, 38), '#fbdc66', '#eeb737', 8); K.shape(c, r, lisse([[26, 48], [8, 46], [4, 56], [12, 64], [28, 62]]), '#e2683a', 6); K.line(c, r, [[8, 55], [26, 54]], 3.5, INK, 0.3);
      K.blob(c, r, 47, 38, 7, 9, INK, 0); K.blob(c, r, 49, 35, 2.4, 2.8, '#fff', 0); reflet(c, r, arc(60, 46, 27, 27, -1.3, -0.3, 8), 6, 0.8);
    },
    // 1 : un chapelet de saucisses
    (c, r) => {
      [[42, 66, -0.5], [100, 48, 0.12], [158, 62, 0.42], [204, 82, -0.35]].forEach((q, i) => at(c, q[0], q[1], 1, () => { P.forme(c, r, lisse([[-31, -5], [-20, -18], [16, -18], [30, -6], [30, 8], [16, 18], [-20, 18], [-31, 7]]), i % 2 ? '#d9684e' : '#e07a58', '#a8402f', 7); reflet(c, r, [[-15, -9], [12, -10]], 5.5, 0.6); }, q[2]));
      [[71, 50], [130, 54], [184, 80]].forEach(q => K.blob(c, r, q[0], q[1], 5.5, 6.5, '#8c2f2c', 5)); K.line(c, r, fil([[14, 82], [8, 96], [18, 108]]), 6, INK, 0.4); K.line(c, r, fil([[222, 70], [230, 58], [224, 46]]), 6, INK, 0.4);
    },
    // 2 : une chaussette rayée, trouée
    (c, r) => {
      const s = lisse([[54, 12], [112, 14], [112, 60], [110, 104], [124, 130], [140, 150], [130, 170], [92, 172], [60, 158], [44, 132], [50, 84]]);
      P.dans(c, r, s, 8, () => { c.fillStyle = OS; c.fillRect(0, 0, 150, 180); [40, 72, 104].forEach((y, i) => box(c, r, 20, y, 140, y + 15, i % 2 ? COBALT : RED, 0)); K.blob(c, r, 128, 164, 34, 26, RED, 5); K.blob(c, r, 54, 142, 22, 22, COBALT, 5); });
      K.shape(c, r, lisse([[48, 8], [82, 6], [118, 10], [118, 30], [82, 32], [48, 30]]), '#fffaf0', 7); [62, 78, 94, 108].forEach(x => K.line(c, r, [[x, 14], [x, 25]], 3.5, INK, 0.3)); K.blob(c, r, 122, 158, 8, 7, '#efb994', 5);
    },
    // 3 : un poisson mort
    (c, r) => {
      P.forme(c, r, lisse([[10, 60], [34, 30], [82, 16], [128, 28], [162, 50], [204, 16], [198, 58], [206, 100], [162, 72], [128, 92], [82, 102], [34, 90]]), '#a9c6d8', '#6e95b4', 8);
      K.shape(c, r, [[78, 18], [104, 5], [122, 26]], '#6e95b4', 6); K.line(c, r, arc(44, 60, 22, 30, -1.1, 1.1, 8), 5, INK, 0.4); [[86, 44], [108, 40], [96, 64], [118, 62], [80, 80], [106, 82], [134, 58]].forEach(q => K.line(c, r, arc(q[0], q[1], 9, 9, -0.9, 0.9, 5), 3.5, '#3d5f86', 0.3));
      [[26, 40, 42, 56], [42, 40, 26, 56]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 5.5, INK, 0.3)); K.line(c, r, fil([[12, 70], [24, 72], [30, 80]]), 5, INK, 0.3); reflet(c, r, fil([[62, 28], [92, 22], [120, 32]]), 6, 0.6);
    },
    // 4 : une éponge
    (c, r) => {
      P.forme(c, r, lisse([[12, 34], [50, 14], [120, 12], [150, 30], [148, 78], [118, 100], [40, 102], [10, 82]]), '#f3cf62', '#d99f3a', 8); P.dans(c, r, lisse([[12, 60], [80, 62], [150, 54], [148, 78], [118, 100], [40, 102], [10, 82]]), 6, () => { c.fillStyle = '#5d8f6c'; c.fillRect(0, 50, 160, 60); });
      [[36, 38, 7], [58, 26, 5], [80, 40, 8], [104, 26, 6], [126, 40, 7], [60, 50, 4.5], [104, 50, 4]].forEach(q => { K.blob(c, r, q[0], q[1], q[2], q[2] * 0.8, '#a87424', 3.5); });
      [[20, 16, 9], [36, 8, 6]].forEach(q => { K.blob(c, r, q[0], q[1], q[2], q[2], 'rgba(255,255,255,0.85)', 4); });
    },
    // 5 : le dentier à ressort, la gueule ouverte (fermée : dentier(c, r, false))
    (c, r) => dentier(c, r, true),
    // 6 : une ventouse
    (c, r) => {
      P.forme(c, r, arrondi(47, 10, 65, 160, 8, 5), '#e6b678', '#a9713a', 7); K.line(c, r, [[53, 24], [53, 140]], 4, '#fbe3bd', 0.5); P.forme(c, r, lisse([[42, 146], [70, 146], [84, 172], [102, 198], [100, 214], [56, 220], [12, 214], [10, 198], [28, 172]]), '#d8503c', '#942a26', 8);
      K.line(c, r, arc(56, 202, 44, 11, 0.05, PI - 0.05, 12), 5, '#5c1a1c', 0.6); reflet(c, r, fil([[36, 172], [24, 190]]), 6.5, 0.6);
    },
    // 7 : une banane
    (c, r) => {
      const b = lisse([[22, 24], [32, 14], [46, 20], [66, 58], [104, 80], [152, 76], [178, 62], [188, 72], [170, 100], [126, 118], [74, 108], [38, 76]]); P.forme(c, r, b, '#fbdc5e', '#dba032', 8); K.line(c, r, fil([[40, 34], [58, 74], [98, 98], [150, 94], [176, 78]]), 5, '#b9822a', 0.6);
      K.shape(c, r, [[22, 26], [18, 12], [34, 8], [42, 18]], '#6d4a22', 6); K.blob(c, r, 183, 68, 7, 7, '#6d4a22', 4); [[84, 90], [120, 100], [138, 84]].forEach(q => K.blob(c, r, q[0], q[1], 5, 3.4, '#8a5a18', 0));
      at(c, 112, 86, 1, () => { K.blob(c, r, 0, 0, 13, 9.5, OS, 4); K.blob(c, r, 0, 0, 5, 5, COBALT, 0); }, 0.2);
    },
    // 8 : un ours en peluche, un œil décousu
    (c, r) => {
      const p = '#b97945', o = '#8c552c'; [[-1, 44], [1, 44]].forEach(q => { K.blob(c, r, 88 + q[0] * 44, 30, 20, 20, p, 7); K.blob(c, r, 88 + q[0] * 44, 32, 9, 9, '#e0b083', 0); }); [-1, 1].forEach(s => { K.blob(c, r, 88 + s * 56, 126, 21, 30, p, 7); K.blob(c, r, 88 + s * 34, 172, 26, 19, p, 7); K.blob(c, r, 88 + s * 36, 174, 12, 10, '#e0b083', 4); });
      P.forme(c, r, lisse([[50, 108], [88, 98], [126, 108], [136, 146], [112, 176], [64, 176], [40, 146]]), '#c98a55', o, 7); P.forme(c, r, rond(88, 62, 52, 44), '#d0935e', p, 8); K.blob(c, r, 88, 80, 24, 17, '#efcfa4', 5); K.shape(c, r, [[79, 71], [97, 71], [88, 81]], INK, 3); K.line(c, r, fil([[76, 86], [88, 90], [100, 86]]), 4, INK, 0.3);
      K.blob(c, r, 108, 54, 8, 9, INK, 0); K.blob(c, r, 110, 51, 2.6, 3, '#fff', 0); [[58, 46, 76, 62], [76, 46, 58, 62]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 5.5, INK, 0.3)); K.line(c, r, fil([[66, 58], [58, 78], [64, 92]]), 3.5, RED, 0.4); K.line(c, r, [[88, 108], [88, 168]], 3.5, INK, 0.5); [118, 134, 150].forEach(y => K.line(c, r, [[81, y], [95, y]], 3.5, INK, 0.3)); reflet(c, r, arc(88, 60, 38, 31, -2.4, -1.7, 7), 6, 0.45);
    },
    // 9 : un savon, ses bulles
    (c, r) => {
      P.forme(c, r, arrondi(12, 30, 128, 96, 26, 7), '#f4b3b4', '#d87680', 8); K.shape(c, r, arrondi(32, 46, 108, 80, 15, 6), null, 4.5); K.line(c, r, fil([[46, 63], [58, 56], [70, 68], [82, 57], [94, 65]]), 5, INK, 0.4); reflet(c, r, [[34, 38], [76, 37]], 6, 0.85);
      [[126, 30, 17], [142, 60, 10], [106, 16, 10]].forEach(q => { K.blob(c, r, q[0], q[1], q[2], q[2], 'rgba(230,246,250,0.9)', 4.5); K.line(c, r, arc(q[0], q[1], q[2] * 0.55, q[2] * 0.55, -2.6, -1.6, 5), 3.5, '#fff', 0.2); });
    },
    // 10 : une théière, son œil
    (c, r) => {
      K.line(c, r, fil([[152, 62], [188, 52], [198, 84], [174, 112], [148, 114]]), 23, INK, 0.5); K.line(c, r, fil([[152, 62], [188, 52], [198, 84], [174, 112], [148, 114]]), 10, '#6f9fd0', 0.5); P.forme(c, r, lisse([[58, 78], [30, 62], [18, 34], [4, 32], [8, 58], [22, 96], [56, 118]]), '#6f9fd0', '#3a65ad', 8);
      P.forme(c, r, lisse([[56, 60], [104, 46], [152, 60], [168, 96], [148, 138], [104, 150], [60, 138], [40, 96]]), '#7fb0dc', '#3a65ad', 8); K.shape(c, r, lisse([[70, 50], [104, 36], [138, 50], [104, 60]]), '#a9cdeb', 7); K.blob(c, r, 104, 26, 11, 11, YELLOW, 6);
      P.oeil(c, r, 104, 98, 30, RED, 1, { lw: 5, blanc: '#fffaf0' }); reflet(c, r, arc(104, 96, 50, 40, 3.4, 4.1, 8), 7, 0.7);
    },
    // 11 : une culotte à cœurs
    (c, r) => {
      const s = lisse([[12, 22], [60, 28], [103, 30], [146, 28], [194, 22], [196, 62], [150, 84], [122, 126], [84, 126], [56, 84], [10, 62]], 4); P.dans(c, r, s, 8, () => { c.fillStyle = '#fffaf0'; c.fillRect(0, 0, 206, 140); [[40, 54], [78, 62], [116, 58], [158, 54], [100, 96], [60, 88], [142, 86], [182, 44], [22, 42]].forEach((q, i) => at(c, q[0] - 9, q[1] - 9, 0.18, () => FORMES[0](c, r, i % 2 ? '#e88a88' : RED, 0))); });
      K.shape(c, r, [[10, 14], [104, 20], [196, 14], [196, 32], [104, 38], [10, 32]], RED, 7); K.line(c, r, [[24, 25], [100, 30], [184, 25]], 3.5, '#fbe0d0', 0.6); K.line(c, r, fil([[18, 62], [56, 76], [80, 122]]), 4, '#c9b99a', 0.4); K.line(c, r, fil([[188, 62], [150, 76], [126, 122]]), 4, '#c9b99a', 0.4);
    },
    // 12 : un masque de plongée et son tuba
    (c, r) => {
      K.line(c, r, fil([[128, 124], [170, 128], [186, 100], [184, 46], [180, 18]]), 30, INK, 0.5); K.line(c, r, fil([[128, 124], [170, 128], [186, 100], [184, 46], [180, 18]]), 16, '#e2683a', 0.5); K.line(c, r, [[181, 32], [180, 18]], 16, YELLOW, 0.3);
      P.forme(c, r, lisse([[12, 44], [40, 24], [84, 20], [130, 24], [156, 44], [154, 88], [128, 108], [102, 104], [84, 88], [66, 104], [40, 108], [14, 88]]), '#3f69b4', '#223f7d', 8); P.dans(c, r, lisse([[28, 50], [48, 38], [84, 34], [120, 38], [140, 50], [138, 80], [122, 92], [102, 86], [84, 72], [66, 86], [46, 92], [30, 80]]), 6, () => { c.fillStyle = degrade(c, 0, 34, 0, 92, '#dff3f6', '#8cc0d6'); c.fillRect(0, 0, 206, 150); K.line(c, r, [[44, 88], [74, 34]], 11, 'rgba(255,255,255,0.7)', 0.5); K.line(c, r, [[104, 88], [124, 36]], 7, 'rgba(255,255,255,0.6)', 0.5); });
    },
    // 13 : un bras de marionnette
    (c, r) => {
      const b = '#dcae74', o = '#a87542'; P.forme(c, r, arrondi(8, 36, 98, 72, 17, 6), b, o, 8); P.forme(c, r, arrondi(104, 38, 176, 70, 15, 6), b, o, 8); K.blob(c, r, 102, 54, 12, 12, LAITON, 6); K.blob(c, r, 102, 54, 3.5, 3.5, INK, 0);
      P.forme(c, r, lisse([[178, 40], [196, 32], [204, 42], [226, 34], [232, 42], [212, 52], [234, 54], [234, 64], [211, 62], [226, 74], [220, 82], [198, 72], [180, 68]], 4), b, o, 6.5); K.line(c, r, [[24, 48], [84, 48]], 4, '#f8dfb4', 0.6); K.line(c, r, [[118, 48], [164, 48]], 4, '#f8dfb4', 0.6); K.line(c, r, fil([[30, 60], [50, 57], [74, 62]]), 3, '#7d5228', 0.4); K.shape(c, r, [[6, 34], [22, 32], [24, 76], [6, 74]], COBALT, 6); K.line(c, r, fil([[60, 36], [56, 18], [66, 6]]), 3.5, INK, 0.4);
    },
    // 14 : une boîte de sardines ouverte
    (c, r) => {
      P.forme(c, r, arrondi(12, 34, 168, 114, 22, 6), '#dfe5ec', '#8f9cb2', 8); P.dans(c, r, arrondi(28, 46, 152, 102, 13, 5), 6, () => { c.fillStyle = '#e2ad3c'; c.fillRect(20, 40, 150, 70); [56, 73, 90].forEach((y, i) => { P.forme(c, r, lisse([[34 + i * 4, y], [54, y - 8], [120, y - 8], [146, y], [120, y + 8], [54, y + 8]]), '#cfdbe4', '#7e93ab', 4.5); K.blob(c, r, 52 + i * 3, y - 1, 3, 3, INK, 0); }); });
      K.line(c, r, arc(150, 24, 24, 15, PI * 0.55, PI * 2.2, 16), 13, INK, 0.4); K.line(c, r, arc(150, 24, 24, 15, PI * 0.55, PI * 2.2, 16), 5, '#c3ccd9', 0.4); K.line(c, r, [[30, 32], [128, 28]], 17, INK, 0.5); K.line(c, r, [[30, 32], [128, 28]], 7, '#b4bfd0', 0.5);
    },
    // 15 : un œil de verre
    (c, r) => {
      const g = c.createRadialGradient(48, 44, 6, 60, 60, 54); g.addColorStop(0, '#ffffff'); g.addColorStop(1, '#dcd2bb'); K.shape(c, r, rond(60, 60, 50, 50), g, 8); K.blob(c, r, 64, 62, 24, 24, SAUGE, 6); K.blob(c, r, 65, 63, 11, 11, INK, 0); K.blob(c, r, 57, 54, 5, 5, '#fff', 0); [[20, 44, 34, 50], [22, 78, 36, 72], [98, 40, 88, 48]].forEach(q => K.line(c, r, fil([[q[0], q[1]], [(q[0] + q[2]) / 2, (q[1] + q[3]) / 2 + 4], [q[2], q[3]]]), 3.5, RED, 0.4));
    }
  ];
  // le dentier : deux mâchoires, deux petites chaussures, une clé dans le dos. Il claque tout seul et saute dans la baignoire (156 x 116)
  function dentier(c, r, ouvert) {
    const h = ouvert ? 0 : 17, haut = [[34, 46, -0.35], [49, 39, -0.2], [66, 35, -0.05], [84, 35, 0.05], [101, 39, 0.2], [116, 46, 0.35]], bas = [[42, 72, 0.2], [58, 68, 0.08], [75, 67, 0], [92, 68, -0.08], [108, 72, -0.2]];
    [[50, -1], [100, 1]].forEach(q => { K.line(c, r, [[q[0], 88], [q[0] + q[1] * 3, 100]], 11, INK, 0.3); P.forme(c, r, lisse([[q[0] - 17 + q[1] * 5, 108], [q[0] - 12 + q[1] * 5, 98], [q[0] + 6 + q[1] * 5, 97], [q[0] + 18 + q[1] * 5, 104], [q[0] + 16 + q[1] * 5, 111], [q[0] - 14 + q[1] * 5, 112]]), '#5f86c8', '#2f55a4', 5); });
    K.line(c, r, [[124, 74], [136, 70]], 10, INK, 0.3); [[141, 60, -0.3], [142, 79, 0.4]].forEach(q => at(c, q[0], q[1], 1, () => K.shape(c, r, rond(0, 0, 7, 10), '#f0c65a', 5), q[2]));
    P.forme(c, r, lisse([[18, 80], [40, 70], [75, 64], [112, 70], [134, 80], [122, 96], [76, 101], [30, 96]]), '#ec8a80', '#c24f50', 7.5); bas.forEach(q => at(c, q[0], q[1], 1, () => P.forme(c, r, arrondi(-8, -9, 8, 10, 5, 4), '#ffffff', '#e8e0c8', 4.5), q[2]));
    at(c, 0, h, 1, () => {
      P.forme(c, r, lisse([[14, 62], [23, 24], [56, 7], [96, 7], [128, 24], [138, 62], [114, 54], [75, 45], [38, 54]]), '#ec8a80', '#d96a66', 7.5); haut.forEach(q => at(c, q[0], q[1], 1, () => P.forme(c, r, arrondi(-8, -9, 8, 12, 5, 4), '#ffffff', '#e8e0c8', 4.5), q[2]));
      reflet(c, r, arc(75, 40, 48, 26, -2.5, -1.9, 7), 6, 0.6);
    });
  }
  // le sac que la marionnette vide dans une baignoire : tenu par deux fils, la gueule en bas, son œil cousu dessus (240 x 290)
  function sac(c, r) {
    [[74, 40, 58, -6], [166, 40, 182, -6]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 4, INK, 0.4));
    P.forme(c, r, lisse([[56, 262], [70, 236], [54, 196], [22, 146], [30, 86], [70, 46], [120, 36], [170, 46], [210, 86], [218, 146], [186, 196], [170, 236], [184, 262], [120, 274]]), '#dfbd88', '#a87c48', 9);
    [[[40, 104], [62, 152], [58, 176]], [[204, 100], [184, 150], [184, 178]], [[92, 54], [84, 80]], [[150, 54], [158, 82]]].forEach(q => K.line(c, r, fil(q), 5, '#8a6236', 0.6));
    [[66, 34], [174, 34]].forEach(q => { K.blob(c, r, q[0] + (q[0] < 120 ? 6 : -6), 48, 17, 13, '#c99e64', 7); K.line(c, r, [[q[0] + (q[0] < 120 ? -4 : -16), 47], [q[0] + (q[0] < 120 ? 16 : 4), 47]], 4.5, RED, 0.4); });
    K.shape(c, r, rond(120, 262, 66, 17), '#3a2a22', 8); K.line(c, r, fil([[70, 236], [96, 243], [120, 239], [146, 244], [170, 236]]), 5, '#8a6236', 0.6);
    P.oeil(c, r, 120, 134, 58, RED, 1, { lw: 7, blanc: '#fffaf0' }); [[-52, -22], [-34, -38], [0, -45], [34, -38], [52, -22]].forEach(q => K.line(c, r, [[120 + q[0], 134 + q[1]], [120 + q[0] * 1.24, 134 + q[1] * 1.34]], 5.5, INK, 0.4));
    [[78, 176], [98, 188], [120, 192], [142, 188], [162, 176]].forEach((q, i) => { K.line(c, r, [[q[0] - 6, q[1] - 6], [q[0] + 6, q[1] + 6]], 4, RED, 0.4); K.line(c, r, [[q[0] + 6, q[1] - 6], [q[0] - 6, q[1] + 6]], 4, RED, 0.4); });
    reflet(c, r, fil([[44, 128], [48, 94], [72, 66]]), 8, 0.4);
  }
  const objetBain = (c, r, k) => { OBJETS[k](c, r); P.matiere(c, { atop: true, pigment: 0.35, grain: 0.45 }); };

  // ================================================================== LES POSTES : poulie, seau, cadenas, chaîne
  // la corde, nouée autour du tuyau (70 x 60)
  function noeud(c, r) { [14, 27, 40, 53].forEach((x, i) => { const q = fil([[x + 5, 7], [x - 3, 28], [x + 3, 52]]); K.line(c, r, q, 17, INK, 0.4); K.line(c, r, q, 8, i % 2 ? '#d8b98a' : '#e8cda0', 0.4); }); }
  // l'anse et la corde (170 x 120) : les deux pointes tiennent le seau
  function anse(c, r) { K.line(c, r, [[85, 0], [85, 40]], 11, INK, 0.3); K.line(c, r, [[85, 0], [85, 40]], 5, '#d8b98a', 0.3); const a = fil([[15, 114], [20, 66], [52, 38], [85, 32], [118, 38], [150, 66], [155, 114]]); K.line(c, r, a, 15, INK, 0.5); K.line(c, r, a, 5.5, '#b4bfd0', 0.5); K.blob(c, r, 85, 34, 11, 9, LAITON, 5); }
  // le seau (200 x 190), il tourne autour de (100, 60) ; k : 0 plein, 1 vide
  function seau(c, r, k) {
    if (k === 0) { [[62, 24, -0.5], [92, 14, -0.1], [126, 18, 0.35], [148, 30, 0.8]].forEach(q => at(c, q[0], q[1], 0.5, () => plume(c, r, 0), q[2])); }
    P.forme(c, r, [[18, 46], [182, 46], [156, 178], [44, 178]], '#cdd6e4', '#7a88a6', 9, [18, 0, 182, 0]); K.line(c, r, [[30, 98], [171, 98]], 5.5, '#5f6d8c', 0.8); K.line(c, r, [[38, 146], [163, 146]], 5.5, '#5f6d8c', 0.8); alpha(c, 0.75, () => K.line(c, r, [[48, 66], [66, 164]], 13, '#f6f9fd', 0.8));
    if (k === 0) { P.forme(c, r, lisse([[16, 46], [44, 30], [100, 24], [156, 30], [184, 46], [178, 62], [172, 86], [160, 88], [154, 66], [128, 64], [122, 104], [106, 108], [98, 70], [66, 64], [58, 84], [46, 82], [40, 62], [22, 60]]), '#fffdf2', '#e9dfc4', 8); reflet(c, r, fil([[50, 42], [96, 35], [138, 40]]), 6, 1); }
    else { P.dans(c, r, rond(100, 46, 83, 17), 8, () => { c.fillStyle = '#48526d'; c.fillRect(0, 20, 200, 60); K.shape(c, r, lisse([[24, 40], [80, 34], [110, 46], [84, 56], [40, 54]]), '#f4ecd6', 0); }); [[40, 60, 34], [148, 60, 22]].forEach(q => { P.forme(c, r, lisse([[q[0] - 9, q[1]], [q[0] + 9, q[1]], [q[0] + 8, q[1] + q[2]], [q[0], q[1] + q[2] + 10], [q[0] - 8, q[1] + q[2]]]), '#fffdf2', '#e9dfc4', 5); }); }
    [22, 178].forEach(x => K.blob(c, r, x, 60, 9, 9, LAITON, 5));
  }
  // une plume (70 x 110) : étroite, courbe, deux barbes écartées, le tuyau nu en bas
  function plume(c, r, k) {
    const t = ['#ffffff', '#fbf3df', '#e9f0f7'][k || 0]; K.line(c, r, fil([[30, 74], [25, 92], [27, 106]]), 8, INK, 0.3);
    P.forme(c, r, lisse([[50, 5], [59, 18], [60, 36], [53, 44], [57, 52], [47, 70], [33, 84], [24, 80], [15, 64], [18, 56], [11, 48], [16, 28], [31, 12]], 4), t, '#dcd3bd', 6);
    K.line(c, r, fil([[47, 18], [36, 44], [29, 78]]), 3, '#8d8470', 0.4); [[40, 36, 52, 30], [35, 50, 21, 42], [33, 62, 46, 60]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 2.4, '#b3a98f', 0.3));
  }
  // la colle qui tombe d'un seau (260 x 440), puis la flaque (260 x 90)
  function coulee(c, r) { P.forme(c, r, lisse([[96, 4], [168, 6], [176, 90], [190, 200], [214, 300], [226, 380], [204, 420], [176, 392], [158, 432], [126, 404], [98, 434], [76, 392], [46, 414], [32, 372], [52, 290], [74, 190], [86, 90]]), '#fffef8', '#e9dfc4', 9); K.line(c, r, fil([[118, 40], [112, 160], [90, 290]]), 9, '#d9ceb4', 0.8); K.line(c, r, fil([[150, 60], [158, 200], [176, 320]]), 7, '#d9ceb4', 0.8); [[92, 250, -0.4], [150, 170, 0.5], [180, 330, 0.2], [116, 350, -0.8]].forEach((q, i) => at(c, q[0], q[1], 0.5, () => { c.translate(-35, -55); plume(c, r, i % 3); }, q[2])); }
  // un cadenas (140 x 180) : fermé, ouvert ; sa forme se pose au milieu du laiton, en (70, 118)
  function cadenas(c, r, ouvert) {
    const a = ouvert ? fil([[38, 76], [36, 40], [62, 12], [96, 16], [112, 44]]) : fil([[36, 84], [36, 44], [70, 14], [104, 44], [104, 84]]); K.line(c, r, a, 27, INK, 0.5); K.line(c, r, a, 13, '#b4bfd0', 0.5); K.line(c, r, a.map(p => [p[0] - 3, p[1] - 2]), 4, '#eef2f8', 0.4);
    P.forme(c, r, arrondi(12, 68, 128, 172, 20, 6), ouvert ? '#cfe0c4' : '#f2c95c', ouvert ? '#7fa58c' : '#c08a2c', 9); reflet(c, r, [[30, 80], [92, 79]], 7, 0.75); [[26, 156], [114, 156]].forEach(q => K.blob(c, r, q[0], q[1], 4, 4, INK, 0));
  }
  // les trois petits : combien il en reste (44 x 54)
  function petit(c, r, ouvert) { const a = ouvert ? fil([[12, 26], [11, 12], [22, 5], [33, 10], [36, 16]]) : fil([[11, 28], [11, 14], [22, 6], [33, 14], [33, 28]]); K.line(c, r, a, 11, INK, 0.3); K.line(c, r, a, 4, '#c3ccd9', 0.3); P.forme(c, r, arrondi(5, 23, 39, 49, 7, 4), ouvert ? '#bfd6b4' : '#f2c95c', ouvert ? '#6f9a7e' : '#c08a2c', 5); if (ouvert) K.line(c, r, [[14, 36], [20, 42], [31, 30]], 4.5, INK, 0.3); else { K.blob(c, r, 22, 34, 3.4, 3.4, INK, 0); K.line(c, r, [[22, 35], [22, 42]], 3.4, INK, 0.2); } }
  // une chaîne (260 x 60) : de la cheville au cadenas
  function maillons(c, r) { for (let i = 0; i < 9; i++) { const x = 18 + i * 28, y = 26 + Math.sin(i / 8 * PI) * 16; at(c, x, y, 1, () => { if (i % 2) { K.line(c, r, [[-11, 0], [11, 0]], 13, INK, 0.3); K.line(c, r, [[-10, 0], [10, 0]], 5, '#9aa6bc', 0.3); } else { K.ring(c, r, 0, 0, 16, 11, 8, 4, '#c3ccd9', 4.5); } }, Math.cos(i / 8 * PI) * 0.4); } }

  // ================================================================== LES HÉROS ENCHAÎNÉS (240 x 340) : leur carte, deux jambes, et des plumes à la fin
  const JAMBES = { rat: ['#c2412b', '#2f55a4'], crapaud: ['#4d7d58', '#4d7d58'], hibou: ['#e2a93a', '#e2a93a'], serpent: ['#2f55a4', '#2f55a4'], poisson: ['#c2412b', '#c2412b'], chien: ['#e4c096', '#e4c096'] };
  function heros(c, r, im, h, plumes) {
    if (plumes) c.translate(20, 56);
    const w = 166, k = w / 512, H = 800 * k, X = 37, Y = 14, B = Y + H; const j = JAMBES[h];
    [[88, -1], [152, 1]].forEach((q, i) => { tube(c, r, [[q[0], B - 6], [q[0] + q[1] * 4, B + 40]], 17, j[i], null, 6); P.forme(c, r, lisse([[q[0] - 12, B + 34], [q[0] + 12, B + 34], [q[0] + 26 * q[1] + 6, B + 48], [q[0] + 24 * q[1], B + 58], [q[0] - 14 * q[1], B + 58]]), '#3a3040', '#1d1726', 6); });
    if (!plumes) { P.forme(c, r, [[139, B + 17], [168, B + 17], [168, B + 31], [139, B + 31]], '#dfe5ec', '#8f9cb2', 5); K.line(c, r, arc(176, B + 24, 7, 7, -1.9, 1.9, 9), 5, INK, 0.3); }
    P.portee(c, x => x.fillRect(X, Y, w, H), 5, 7, 7, 0.5); c.save(); c.translate(X, Y); c.scale(k, k); c.drawImage(im, 0, 0, 512, 800); c.restore(); box(c, r, X, Y, X + w, Y + H, null, 6);
    if (!plumes) return;
    // la colle, puis les plumes, une auréole de travers : de loin, on dirait un ange
    P.forme(c, r, lisse([[X - 10, Y + 22], [X + 20, Y - 10], [X + 84, Y - 14], [X + 150, Y - 8], [X + 178, Y + 24], [X + 172, Y + 74], [X + 154, Y + 62], [X + 140, Y + 120], [X + 122, Y + 66], [X + 96, Y + 52], [X + 78, Y + 88], [X + 58, Y + 54], [X + 34, Y + 66], [X + 24, Y + 128], [X + 6, Y + 72]]), '#fffef8', '#e9dfc4', 8);
    [[24, 60, -1.2, 0], [58, 30, -0.5, 1], [104, 18, 0.1, 0], [150, 26, 0.4, 2], [198, 52, 1.1, 0], [30, 128, -1.4, 2], [210, 122, 1.3, 1], [70, 96, -0.3, 0], [128, 84, 0.3, 1], [176, 104, 0.6, 0], [40, 196, -1.0, 1], [204, 200, 0.9, 0], [92, 168, -0.2, 2], [152, 180, 0.25, 0], [66, 238, -0.5, 0], [180, 246, 0.6, 2]].forEach(q => at(c, q[0], q[1], 0.62, () => { c.translate(-35, -50); plume(c, r, q[3]); }, q[2]));
    at(c, 128, 14, 1, () => { K.line(c, r, arc(0, 0, 46, 11, 0, TAU, 30), 15, INK, 0.4); K.line(c, r, arc(0, 0, 46, 11, 0, TAU, 30), 6.5, YELLOW, 0.4); }, -0.2);
  }

  // ================================================================== LA MARIONNETTE À LA TÉLÉ (270 x 220) : calme, elle rit, elle râle, elle boude
  // un ange de bois : un grand œil au milieu, un autre sur chaque joue, une mâchoire de ventriloque
  function marionnette(c, r, k) {
    c.save(); c.beginPath(); c.rect(0, 0, 270, 220); c.clip(); c.fillStyle = degrade(c, 0, 0, 0, 220, '#a9d0da', '#6796b0'); c.fillRect(0, 0, 270, 220); for (let y = 6; y < 220; y += 9) alpha(c, 0.14, () => K.line(c, r, [[0, y], [270, y]], 3, '#1e3350', 0.3));
    P.halo(c, 135, 96, 118, '236,246,240', 0.5); const bois = '#e2ba80', rot = [0, -0.12, 0.06, 0][k];
    [[88, 40], [182, 40]].forEach((q, i) => K.line(c, r, [[q[0], q[1] + 30], [q[0] + (i ? 10 : -10), -6]], 3.5, INK, 0.4));
    [-1, 1].forEach(s => { P.forme(c, r, lisse([[135 + s * 50, 176], [135 + s * 84, 128], [135 + s * 122, 118], [135 + s * 116, 150], [135 + s * 126, 172], [135 + s * 104, 184], [135 + s * 110, 206], [135 + s * 60, 212]], 4), '#fbf3df', '#d3c199', 7); K.line(c, r, [[135 + s * 70, 176], [135 + s * 106, 146]], 4, INK, 0.5); });
    P.forme(c, r, lisse([[82, 226], [86, 184], [112, 166], [158, 166], [184, 184], [188, 226]]), '#3a3350', '#241d33', 8);
    at(c, 135, 106, 1, () => {
      if (k === 3) { // de dos : elle boude
        P.forme(c, r, lisse([[-54, -10], [-44, -50], [0, -68], [44, -50], [54, -10], [40, 42], [0, 58], [-40, 42]]), '#d9b078', '#a87a45', 8); K.line(c, r, fil([[-30, -40], [-36, 0], [-24, 36]]), 4, '#8a5f33', 0.6); K.line(c, r, fil([[30, -40], [36, 0], [24, 36]]), 4, '#8a5f33', 0.6); K.blob(c, r, 0, -6, 9, 9, INK, 0); K.shape(c, r, [[-5, -2], [5, -2], [9, 20], [-9, 20]], INK, 0);
      } else {
        P.forme(c, r, lisse([[-56, -12], [-46, -50], [0, -68], [46, -50], [56, -12], [44, 40], [22, 58], [-22, 58], [-44, 40]]), '#f0d3a2', bois, 8); K.line(c, r, fil([[-40, -36], [-46, -8]]), 3, '#a87a45', 0.5); K.line(c, r, fil([[40, -40], [46, -10]]), 3, '#a87a45', 0.5);
        const d = k === 1 ? 24 : k === 2 ? 5 : 0; if (d) K.shape(c, r, [[-24, 24], [24, 24], [22, 40 + d], [-22, 40 + d]], '#7c1f1f', 6); P.forme(c, r, [[-23, 30 + d], [23, 30 + d], [20, 58 + d], [-20, 58 + d]], '#f0d3a2', '#cfa468', 6); if (!d) K.line(c, r, [[-23, 32], [23, 32]], 5, INK, 0.3); if (k === 1) [-12, 0, 12].forEach(x => box(c, r, x - 5, 24, x + 5, 34, '#fffaf0', 3.5));
        // le grand œil, sa paupière de bois
        const Y = -20; K.shape(c, r, rond(0, Y, 32, 29), '#fffaf0', 7); K.shape(c, r, rond(k === 0 ? 5 : 0, Y + 2, 15, 15), LAITON, 5); K.blob(c, r, k === 0 ? 5 : 0, Y + 2, k === 2 ? 4 : 7.5, k === 2 ? 4 : 7.5, INK, 0); K.blob(c, r, (k === 0 ? 5 : 0) - 5, Y - 4, 3.4, 3.4, '#fff', 0);
        if (k) { c.save(); K.wobblyPath(c, rond(0, Y, 32, 29), r, 0.6, true); c.clip(); if (k === 1) { K.shape(c, r, [[-40, Y - 34], [40, Y - 34], [40, Y - 12], [0, Y - 17], [-40, Y - 12]], bois, 6); K.shape(c, r, [[-40, Y + 34], [40, Y + 34], [40, Y + 9], [0, Y + 15], [-40, Y + 9]], bois, 6); } else K.shape(c, r, [[-40, Y - 40], [40, Y - 40], [40, Y - 20], [0, Y - 4], [-40, Y - 20]], bois, 7); c.restore(); K.shape(c, r, rond(0, Y, 32, 29), null, 7); }
        [-1, 1].forEach(s => { P.oeil(c, r, s * 38, 18, 11, RED, 1, { lw: 4, blanc: '#fffaf0' }); [0.5, 1.5, 2.5].forEach(a => K.line(c, r, [pol(s * 38, 18, 15, PI / 6 * (a * 2 - 0.5) + PI * 0.03), pol(s * 38, 18, 19, PI / 6 * (a * 2 - 0.5) + PI * 0.03)], 2.6, RED, 0.2)); });
      }
      K.line(c, r, fil([[0, -66], [7, -74], [-6, -80], [5, -86]]), 4.5, INK, 0.3); K.line(c, r, arc(0, -92, 34, 9, 0, TAU, 26), 13, INK, 0.4); K.line(c, r, arc(0, -92, 34, 9, 0, TAU, 26), 5.5, YELLOW, 0.4);
    }, rot);
    if (k !== 3) at(c, 112, 164 + (k === 1 ? 16 : 0), 0.46, () => FORMES[9](c, r, COBALT, 12));
    alpha(c, 0.5, () => K.line(c, r, fil([[26, 40], [40, 24], [66, 18]]), 10, '#ffffff', 0.5)); c.restore();
    const v = c.createRadialGradient(135, 110, 90, 135, 110, 176); v.addColorStop(0, 'rgba(12,16,34,0)'); v.addColorStop(1, 'rgba(12,16,34,0.5)'); c.fillStyle = v; c.fillRect(0, 0, 270, 220);
  }
  // ================================================================== LA PORTE (176 x 350) : fermée, ouverte ; un verrou par joueur, à part (74 x 30)
  function porte(c, r, ouverte) {
    P.forme(c, r, [[7, 8], [169, 8], [169, 346], [7, 346]], '#8fa8a0', '#5f7d78', 8); const d = [[23, 24], [153, 24], [153, 346], [23, 346]];
    if (!ouverte) {
      P.forme(c, r, d, '#d0705f', '#8f3129', 7); [[38, 42, 138, 150], [38, 172, 138, 326]].forEach(q => { box(c, r, q[0], q[1], q[2], q[3], '#b5493f', 5); K.line(c, r, [[q[0] + 7, q[3] - 8], [q[0] + 7, q[1] + 8], [q[2] - 8, q[1] + 8]], 4, '#e79a88', 0.5); });
      P.oeil(c, r, 80, 92, 24, SAUGE, 1, { lw: 5 }); K.blob(c, r, 126, 161, 8, 8, LAITON, 5); return;
    }
    // ouverte : le couloir de l'hôtel, sa moquette, et sur le haut de la porte, un dernier seau
    P.dans(c, r, d, 7, () => { c.fillStyle = degrade(c, 0, 24, 0, 346, '#fff0bd', '#f4c068'); c.fillRect(16, 16, 150, 340); P.halo(c, 98, 160, 120, '255,252,226', 0.9); K.shape(c, r, [[56, 348], [80, 222], [122, 222], [146, 348]], RED, 5); K.line(c, r, [[68, 290], [134, 290]], 4, '#e08a78', 0.5); box(c, r, 82, 132, 120, 222, '#c98a4a', 5); K.blob(c, r, 112, 180, 3.6, 3.6, INK, 0); });
    P.forme(c, r, [[23, 24], [60, 46], [60, 346], [23, 346]], '#b5503f', '#7a2822', 7); at(c, 14, 2, 0.32, () => seau(c, r, 0), 0.08);
  }
  function verrou(c, r) { P.forme(c, r, arrondi(5, 5, 69, 25, 6, 4), '#dfe5ec', '#8f9cb2', 5.5); K.blob(c, r, 19, 15, 5, 5, RED, 4); reflet(c, r, [[34, 11], [60, 11]], 3, 0.8); }

  // ================================================================== LA SALLE DE BAINS (1920 x 1080)
  const SEAU = { tuyau: 92, sol: 540, bain: [430, 566, 1490, 962], ecran: [86, 640, 270, 220], tele: [40, 596, 366, 330], bord: [416, 900, 1088, 90] };
  function carrelage(c, r) {
    c.fillStyle = '#d3c39c'; c.fillRect(0, 40, 1920, 510); const q = 60;
    for (let y = 40, j = 0; y < 560; y += q, j++) for (let x = -q, i = 0; x < 1930; x += q, i++) { const h = r(), f = h < 0.05 ? '#a9d3d8' : h < 0.1 ? '#cfe3bf' : h < 0.14 ? '#f3cfa4' : h < 0.16 ? '#eab3a4' : ['#fff8e6', '#fdf3dc', '#fffbee'][Math.floor(r() * 3)]; K.shape(c, r, [[x + 2, y + 2], [x + q - 2, y + 2], [x + q - 2, y + q - 2], [x + 2, y + q - 2]], f, 0); alpha(c, 0.75, () => K.line(c, r, [[x + 7, y + q - 9], [x + 7, y + 7], [x + q - 9, y + 7]], 2.6, '#ffffff', 0.4)); alpha(c, 0.4, () => K.line(c, r, [[x + q - 4, y + 8], [x + q - 4, y + q - 4], [x + 8, y + q - 4]], 2.6, '#a99b78', 0.4)); }
    // des carreaux cassés, fendus
    [[0, 400], [1500, 400], [1860, 160], [780, 160]].forEach((p, i) => { K.shape(c, r, [[p[0] + 4, p[1] + 3], [p[0] + 57, p[1] + 4], [p[0] + 56, p[1] + 40], [p[0] + 34, p[1] + 34], [p[0] + 22, p[1] + 57], [p[0] + 3, p[1] + 57]], '#b8a27c', 4); K.line(c, r, [[p[0] + 12, p[1] + 16], [p[0] + 40, p[1] + 14]], 3, '#8d7753', 0.5); if (i % 2) K.line(c, r, fil([[p[0] + 60, p[1] + 34], [p[0] + 92, p[1] + 50], [p[0] + 104, p[1] + 88]]), 3.6, '#6d5f45', 0.8); });
    // la frise : une bande bleue, des gouttes blanches
    box(c, r, -10, 462, 1930, 494, COBALT, 5); for (let x = 22; x < 1920; x += 52) K.shape(c, r, lisse([[x, 468], [x + 8, 480], [x + 5, 488], [x - 5, 488], [x - 8, 480]]), OS, 2.5); K.line(c, r, [[-10, 500], [1930, 500]], 4, '#fffaf0', 0.8);
  }
  function solDeBain(c, r) {
    c.fillStyle = '#8fae9c'; c.fillRect(0, 540, 1920, 540); const vx = 960, rang = [540, 566, 598, 638, 688, 750, 826, 918, 1030, 1170], px = (i, y) => vx + (i - 9) * lerp(118, 330, (y - 540) / 630);
    for (let j = 0; j < 9; j++) for (let i = -3; i < 21; i++) if ((i + j) % 2 === 0) K.shape(c, r, [[px(i, rang[j]), rang[j]], [px(i + 1, rang[j]), rang[j]], [px(i + 1, rang[j + 1]), rang[j + 1]], [px(i, rang[j + 1]), rang[j + 1]]], ['#e6ead9', '#dfe5d2', '#ebeee0'][Math.floor(r() * 3)], 0);
    for (let j = 1; j < 9; j++) K.line(c, r, [[-10, rang[j]], [1930, rang[j]]], 2.4, '#5f7d6c', 0.8); for (let i = -3; i < 22; i++) K.line(c, r, [[px(i, 540), 540], [px(i, 1080), 1080]], 2.4, '#5f7d6c', 0.8);
    // la plinthe
    P.forme(c, r, [[-10, 520], [1930, 520], [1930, 546], [-10, 546]], '#7fa58c', '#4f7a66', 6);
  }
  function tuyaux(c, r) {
    const y = SEAU.tuyau; flou(c, 7, 0.35, () => K.line(c, r, [[-10, y + 22], [1930, y + 22]], 22, '#1a1430', 0.5)); tube(c, r, [[-10, y], [1930, y]], 24, '#c9824c', '#f3c79c', 6);
    [120, 540, 960, 1420, 1840].forEach(x => { P.forme(c, r, arrondi(x - 17, y - 21, x + 17, y + 21, 6, 4), '#d99a64', '#94582c', 6); }); tube(c, r, fil([[540, y + 14], [540, 118], [556, 128], [580, 128]]), 13, '#c9824c', '#f3c79c', 5);
    // un volant rouge, une goutte
    at(c, 1420, 146, 1, () => { K.line(c, r, [[0, -40], [0, -24]], 17, INK, 0.3); K.line(c, r, [[0, -40], [0, -24]], 7, '#d99a64', 0.3); const v = arc(0, 0, 25, 25, 0, TAU, 28); K.line(c, r, v, 17, INK, 0.4); [0.4, 0.4 + PI / 2].forEach(a => K.line(c, r, [pol(0, 0, 24, a), pol(0, 0, 24, a + PI)], 14, INK, 0.3)); K.line(c, r, v, 7.5, RED, 0.4); [0.4, 0.4 + PI / 2].forEach(a => K.line(c, r, [pol(0, 0, 24, a), pol(0, 0, 24, a + PI)], 5, RED, 0.3)); K.blob(c, r, 0, 0, 6.5, 6.5, LAITON, 4); });
  }
  // la scie : elle est là, sur son clou, avec son archet. C'est une scie musicale
  function scie(c, r, X, Y) {
    flou(c, 6, 0.3, () => { K.shape(c, r, [[X - 16, Y + 30], [X + 38, Y + 30], [X + 22, Y + 250], [X - 6, Y + 250]], '#1a1430', 0); });
    const l = [[X - 24, Y + 66], [X + 24, Y + 66], [X + 12, Y + 268], [X - 10, Y + 268]], d = []; for (let i = 0; i <= 14; i++) { const u = i / 14, x = lerp(X - 24, X - 10, u), y = lerp(Y + 66, Y + 268, u); d.push([x, y]); if (i < 14) d.push([x - 9, y + 11]); }
    P.forme(c, r, [[X + 24, Y + 66], [X + 12, Y + 268]].concat(d.reverse()), '#e4eaf2', '#98a5bc', 6); K.line(c, r, [[X + 10, Y + 80], [X + 3, Y + 250]], 5, '#ffffff', 0.5);
    P.forme(c, r, lisse([[X - 32, Y + 70], [X - 34, Y + 22], [X - 6, Y + 8], [X + 28, Y + 20], [X + 32, Y + 70]], 4), '#c98a4a', '#7d4d22', 7); K.shape(c, r, rond(X - 2, Y + 42, 13, 15), '#e9e0c8', 6); K.blob(c, r, X - 2, Y + 14, 5.5, 5.5, LAITON, 4); [[-18, 58], [18, 58]].forEach(q => K.blob(c, r, X + q[0], Y + q[1], 3.4, 3.4, LAITON, 2.5));
    // l'archet
    K.line(c, r, fil([[X + 56, Y + 26], [X + 66, Y + 140], [X + 54, Y + 262]]), 11, INK, 0.4); K.line(c, r, fil([[X + 56, Y + 26], [X + 66, Y + 140], [X + 54, Y + 262]]), 4.5, '#b5652f', 0.4); K.line(c, r, [[X + 50, Y + 32], [X + 46, Y + 258]], 4.5, OS, 0.4); K.shape(c, r, [[X + 42, Y + 236], [X + 60, Y + 238], [X + 58, Y + 264], [X + 42, Y + 262]], '#3a2a1a', 4);
  }
  // le miroir fendu, un sourire tracé dans la buée
  function miroir(c, r, X, Y) {
    flou(c, 6, 0.3, () => K.blob(c, r, X + 8, Y + 10, 66, 92, '#1a1430', 0)); K.shape(c, r, rond(X, Y, 66, 90), LAITON, 7); P.dans(c, r, rond(X, Y, 51, 75), 6, () => { c.fillStyle = degrade(c, X - 50, Y - 70, X + 50, Y + 70, '#e6f1f2', '#a9c6d2'); c.fillRect(X - 60, Y - 90, 120, 180); [[-18, -18], [-6, -4]].concat([[18, -18], [6, -4]]).forEach(() => 0); [-1, 1].forEach(s => { K.line(c, r, [[X + s * 21 - 8, Y - 26], [X + s * 21 + 8, Y - 10]], 6, '#5f8ea8', 0.5); K.line(c, r, [[X + s * 21 + 8, Y - 26], [X + s * 21 - 8, Y - 10]], 6, '#5f8ea8', 0.5); }); K.line(c, r, arc(X, Y + 6, 28, 26, 0.25, PI - 0.25, 12), 7, '#5f8ea8', 0.6); K.line(c, r, [[X + 18, Y + 32], [X + 20, Y + 56]], 4, '#5f8ea8', 0.4); K.line(c, r, fil([[X + 50, Y - 52], [X + 24, Y - 34], [X + 30, Y - 6], [X + 6, Y + 14]]), 3.5, '#4a5f78', 1); K.line(c, r, [[X + 24, Y - 34], [X + 2, Y - 54]], 3.5, '#4a5f78', 0.8); });
  }
  // la baignoire vue d'un peu haut : le dedans est à (452..1468, 588..930) ; bord : seulement la lèvre de devant, posée par-dessus les objets
  function baignoire(c, r) {
    const [x0, y0, x1, y1] = SEAU.bain; flou(c, 18, 0.5, () => K.blob(c, r, 960, 962, 580, 44, '#1a1430', 0));
    [[520, 1], [1400, -1]].forEach(q => { P.forme(c, r, lisse([[q[0] - 34, 930], [q[0] + 34, 930], [q[0] + 26, 962], [q[0] + 40, 984], [q[0] - 40, 984], [q[0] - 26, 962]]), '#f0c65a', '#a8741f', 7); [-16, 0, 16].forEach(d => K.line(c, r, [[q[0] + d, 968], [q[0] + d, 982]], 4, INK, 0.3)); });
    P.forme(c, r, lisse([[x0 + 120, 700], [x0 + 16, 800], [x0 + 34, 902], [x0 + 96, 956], [960, 974], [x1 - 96, 956], [x1 - 34, 902], [x1 - 16, 800], [x1 - 120, 700]], 6), '#ffffff', '#b9c6d6', 8);
    P.forme(c, r, arrondi(x0, y0, x1, y1 - 14, 128, 12), '#ffffff', '#dfe6ee', 9); const dedans = arrondi(x0 + 26, y0 + 24, x1 - 26, y1 - 40, 106, 12);
    P.dans(c, r, dedans, 8, () => { c.fillStyle = degrade(c, 0, y0, 0, y1, '#6fa3bd', '#8dc0d2', '#a9d4df'); c.fillRect(x0, y0, x1 - x0, y1 - y0); flou(c, 16, 0.55, () => K.line(c, r, arrondi(x0 + 26, y0 + 20, x1 - 26, y1, 106, 12).slice(0, 30).concat([]), 40, '#2f5878', 0.5)); box(c, r, x0, y0 + 10, x1, y0 + 62, 'rgba(38,72,104,0.35)', 0); for (let i = 0; i < 16; i++) { const x = x0 + 60 + r() * 940, y = y0 + 90 + r() * 230; alpha(c, 0.5, () => K.line(c, r, fil([[x, y], [x + 26, y - 6], [x + 56, y + 3], [x + 84, y - 4]]), 5, '#e4f4f6', 0.6)); }
      // la mousse : un seul nuage au bord de l'eau, plus épais dans les angles
      const m = []; for (let i = 0; i < 96; i++) { const a = i / 96 * TAU + r() * 0.05, w = Math.pow(Math.abs(Math.sin(2 * a)), 0.7), q = 11 + 21 * w + r() * 8, ca = Math.cos(a), sa = Math.sin(a), e = q => Math.sign(q) * Math.pow(Math.abs(q), 0.62); m.push([960 + e(ca) * (510 - 6 * w), 758 + e(sa) * (172 - 2 * w), q, q * 0.84]); if (w > 0.8 && r() < 0.55) m.push([960 + e(ca) * (452 - r() * 14), 758 + e(sa) * (140 - r() * 10), q * 0.8, q * 0.66]); }
      m.forEach(q => K.shape(c, r, rond(q[0], q[1], q[2] + 5, q[3] + 5, 20), INK, 0)); m.forEach((q, i) => K.shape(c, r, rond(q[0], q[1], q[2], q[3], 20), ['#ffffff', '#f4fbfd', '#e8f5f8'][i % 3], 0)); m.forEach((q, i) => { if (i % 3 === 0) K.line(c, r, arc(q[0], q[1], q[2] * 0.62, q[3] * 0.62, 0.4, 1.9, 7), 3, '#a9cdd8', 0.3); }); });
    reflet(c, r, [[x0 + 130, y0 + 12], [x1 - 420, y0 + 11]], 7, 0.9);
    robinet(c, K.rnd(9578));
  }
  // la robinetterie, au fond : aussi une pièce à part, pour passer devant la porte
  function robinet(c, r, X = 0, Y = 0) { c.save(); c.translate(-X, -Y); tube(c, r, fil([[960, 590], [960, 552], [960, 540]]), 17, '#f0c65a', '#fff2c4', 6); P.forme(c, r, arrondi(934, 536, 986, 556, 9, 5), '#f7d57c', '#b57e24', 6); [-1, 1].forEach(s => { tube(c, r, [[960 + s * 24, 548], [960 + s * 58, 548]], 11, '#f0c65a', null, 5); K.blob(c, r, 960 + s * 66, 546, 15, 15, s < 0 ? RED : COBALT, 6); }); c.restore(); }
  function bord(c, r) { // 1088 x 90 : du coin (416, 900)
    c.save(); c.translate(-416, -900); const [x0, , x1, y1] = SEAU.bain; c.beginPath(); c.rect(416, 900, 1088, 90); c.clip();
    perce(c, r, arrondi(x0, 566, x1, y1 - 14, 128, 12), arrondi(x0 + 26, 590, x1 - 26, y1 - 40, 106, 12).reverse(), degrade(c, 0, 900, 0, 950, '#ffffff', '#dfe6ee'), 0);
    // le haut de l'émail se fond dans la baignoire du décor : coupé net, il laissait deux petits traits blancs. L'encre, elle, part du bord
    const g = c.createLinearGradient(0, 900, 0, 916); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, '#000000'); c.globalCompositeOperation = 'destination-in'; c.fillStyle = g; c.fillRect(416, 900, 1088, 90); c.globalCompositeOperation = 'source-over';
    K.shape(c, r, arrondi(x0, 566, x1, y1 - 14, 128, 12), null, 9); K.shape(c, r, arrondi(x0 + 26, 590, x1 - 26, y1 - 40, 106, 12), null, 8); c.restore();
  }
  // la télé sur son chariot : l'écran est un trou, la marionnette vient dessous
  function tele(c, r) {
    const [X, Y] = SEAU.tele, [ex, ey, ew, eh] = SEAU.ecran; flou(c, 14, 0.45, () => K.blob(c, r, X + 190, 962, 200, 26, '#1a1430', 0));
    // le chariot
    P.forme(c, r, [[X - 14, 918], [X + 384, 918], [X + 384, 940], [X - 14, 940]], '#c98a4a', '#8a5528', 7); [X + 24, X + 346].forEach(x => { K.line(c, r, [[x, 938], [x, 954]], 13, INK, 0.3); K.blob(c, r, x, 962, 14, 14, '#4a4458', 6); });
    // l'antenne, le poste
    [[-1, 104], [1, 262]].forEach(q => { K.line(c, r, [[X + 186, Y + 14], [X + q[1], Y - 44]], 9, INK, 0.4); K.line(c, r, [[X + 186, Y + 14], [X + q[1], Y - 44]], 3.5, '#c3ccd9', 0.4); K.blob(c, r, X + q[1], Y - 46, 7, 7, RED, 4); });
    P.forme(c, r, arrondi(X, Y + 8, X + 370, Y + 326, 30, 7), '#e0743f', '#a8431f', 9); P.forme(c, r, arrondi(ex - 16, ey - 14, ex + ew + 16, ey + eh + 14, 26, 7), '#f3ead0', '#cdb98f', 7); box(c, r, ex, ey, ex + ew, ey + eh, '#243b57', 6);
    K.line(c, r, [[X + 30, Y + 20], [X + 330, Y + 20]], 5, '#f6b48c', 0.6); [[X + 60, RED], [X + 100, LAITON]].forEach(q => K.blob(c, r, q[0], Y + 300, 12, 12, q[1], 5)); for (let i = 0; i < 7; i++) K.line(c, r, [[X + 190 + i * 20, Y + 292], [X + 190 + i * 20, Y + 310]], 5, INK, 0.3);
    // le fil, jusqu'au mur
    K.line(c, r, fil([[X + 366, Y + 270], [X + 392, 850], [X + 380, 700], [X + 396, 560], [X + 392, 520]]), 7, INK, 0.8);
  }
  // un tabouret, un magnétophone ; un tapis de bain et une paire de pantoufles
  function magneto(c, r) {
    flou(c, 14, 0.4, () => K.blob(c, r, 1712, 960, 190, 26, '#1a1430', 0)); P.forme(c, r, lisse([[1556, 898], [1712, 886], [1876, 898], [1898, 940], [1880, 972], [1712, 980], [1544, 972], [1526, 940]]), '#d8503c', '#942a26', 7); for (let x = 1550; x < 1890; x += 16) K.line(c, r, [[x, 966], [x - 3, 984]], 4.5, '#e8a08c', 0.5); K.line(c, r, fil([[1566, 912], [1712, 902], [1862, 912]]), 5, '#f0a890', 0.8);
    [[1640, 770, 1618, 938], [1790, 770, 1812, 938], [1690, 764, 1684, 908], [1742, 764, 1748, 908]].forEach((q, i) => { K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], i < 2 ? 23 : 19, INK, 0.5); K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], i < 2 ? 11 : 8, i < 2 ? '#dca566' : '#a87542', 0.5); }); P.forme(c, r, rond(1715, 762, 112, 24), '#f0c990', '#b98148', 8);
    P.forme(c, r, arrondi(1628, 640, 1804, 752, 16, 5), '#7fa58c', '#4f7a66', 8); box(c, r, 1644, 656, 1788, 716, '#f3ead0', 5); [[1682, 686], [1750, 686]].forEach(q => { K.blob(c, r, q[0], q[1], 24, 24, '#3a3350', 5); K.blob(c, r, q[0], q[1], 9, 9, OS, 4); for (let i = 0; i < 3; i++) { const z = pol(q[0], q[1], 16, i * TAU / 3 + 0.4); K.blob(c, r, z[0], z[1], 3, 3, OS, 0); } }); K.line(c, r, [[1682, 710], [1750, 710]], 4, '#6d4a22', 0.4); [[1652, RED], [1676, OS], [1700, OS], [1724, OS]].forEach(q => box(c, r, q[0], 726, q[0] + 18, 742, q[1], 4)); K.line(c, r, fil([[1770, 734], [1822, 742], [1838, 800], [1862, 826]]), 5, INK, 0.5); P.forme(c, r, [[1842, 826], [1886, 834], [1880, 866], [1836, 858]], '#fffaf0', '#e2d6b8', 5);
    // les pantoufles
    [[1592, 926, -0.2], [1836, 930, 0.16]].forEach(q => at(c, q[0], q[1], 1, () => { P.forme(c, r, lisse([[-44, 6], [-36, -16], [-4, -24], [34, -12], [46, 8], [30, 20], [-30, 20]]), '#5f86c8', '#2f55a4', 7); K.shape(c, r, lisse([[-40, 4], [-32, -10], [-14, -14], [-8, 4], [-20, 12]]), '#24344f', 4); K.blob(c, r, 20, -10, 10, 9, OS, 4.5); }, q[2]));
  }
  function salle(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    carrelage(c, r); scie(c, r, 520, 128); miroir(c, r, 1432, 312); solDeBain(c, r); tuyaux(c, r); baignoire(c, r); tele(c, r); magneto(c, r);
    P.lumiere(c, { ombre: '#24304e', force: 0.03, haut: 0.05, bas: 0.04, feux: [{ x: 960, y: 740, r: 720, k: 1, c: '240,250,250', a: 0.16 }, { x: 480, y: 200, r: 560, k: 1, c: '255,240,200', a: 0.18 }, { x: 1440, y: 200, r: 560, k: 1, c: '255,240,200', a: 0.18 }] });
    P.matiere(c, { pigment: 0.26, grain: 0.42 }); L.vignette(c, 0.18, 960, 540, 900, 1420);
  }

  Object.assign(window.minijeux, { FORMES_SEAU: FORMES, TAILLES_SEAU: TAILLES, SEAU, salleDeBain: salle, bordBain: bord, robinetBain: robinet, objetBain, dentierSeau: dentier, sacSeau: sac, cleSeau: cle, gravure, noeudSeau: noeud, anse, seau, plumeSeau: plume, coulee, cadenas, cadenasPetit: petit, verrouSeau: verrou, maillons, herosEnchaine: heros, marionnette, porteSeau: porte });
})();
