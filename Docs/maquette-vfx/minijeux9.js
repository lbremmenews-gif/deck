// Les événements en mini-jeux, lot 9 (demande de Loïc du 24 décembre 2026, 13 h 20) : Le Passager en Trop, clin d'œil à Alien. Suite de minijeux8.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames9.cs. Règles : Rules/Flow/LiveGame9.cs, d'où viennent X, Y, COULOIRS et CONDUITS.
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

  // ================================================================== LE PLAN : les mêmes nombres que Vaisseau (Rules/Flow/LiveGame9.cs)
  const X = [150, 345, 480, 625, 960, 1295, 1440, 1295, 960, 625, 700, 835, 960, 1085, 960, 1220, 742, 1178, 1178, 742, 1690];
  const Y = [540, 540, 540, 285, 190, 285, 540, 795, 890, 795, 540, 540, 415, 540, 665, 540, 400, 400, 680, 680, 540];
  const COULOIRS = [[1, 2], [2, 3], [3, 4], [4, 5], [5, 6], [6, 7], [7, 8], [8, 9], [9, 2], [2, 10], [10, 11], [11, 12], [12, 13], [13, 14], [14, 11], [13, 15], [15, 6], [12, 4], [14, 8], [10, 16], [10, 19], [15, 17], [15, 18], [6, 20]];
  const CONDUITS = [[17, 5], [18, 7], [19, 9], [20, 5], [20, 7]];
  const VERTE = '#93d6a0', BLEUE = '#78a6dd', JAUNE = '#f3ca55', ROUGE = '#de624a', TOLE = '#dba23f', IRIS = '#5f8f74', SOL = '#f3ead0', NUIT = '#1b1f45', PEAU = '#eab68f';
  const CHAMBRES = [[16, 86, VERTE], [17, 86, BLEUE], [18, 86, JAUNE], [19, 86, ROUGE], [20, 92, '#ec9f55']];
  const DEMI = 46, MUR = 10, CANTINE = 165;
  const noeud = k => [X[k], Y[k]];
  const ferme = p => p.concat([p[0], p[1]]);
  // la coque : une amande, comme un œil
  const amande = (g, n) => { const p = [], cx = 1056, a = 794 + g, b = 448 + g * 0.8; for (let i = 0; i <= n; i++) { const t = -1 + 2 * i / n; p.push([cx + t * a, 540 - b * (1 - Math.pow(Math.abs(t), 2.2))]); } for (let i = n; i >= 0; i--) { const t = -1 + 2 * i / n; p.push([cx + t * a, 540 + b * (1 - Math.pow(Math.abs(t), 2.2))]); } return p; };
  const bordHaut = x => { const t = (x - 1056) / 794; return 448 * (1 - Math.pow(Math.min(1, Math.abs(t)), 2.2)); };

  // une étoile à quatre branches, à la main
  const astre = (c, r, x, y, q, col) => { const p = []; for (let i = 0; i < 8; i++) p.push(pol(x, y, i % 2 ? q * 0.3 : q, -PI / 2 + i * PI / 4 + 0.1)); K.shape(c, r, p, col || '#f7dd8a', 0); };

  // ---- l'espace : la planète est un œuf au plat
  function espace(c, r) {
    P.ciel(c, 0, 1080, [[0, '#161a3d'], [0.55, '#22295a'], [1, '#33265a']]);
    P.halo(c, 1650, 980, 520, '150,90,150', 0.5); P.halo(c, 120, 120, 420, '70,110,190', 0.4); P.etoiles(c, r, 210, 0, 60, 1920, 1080, '#f6ecd0');
    [[60, 330, 13], [330, 118, 17], [470, 92, 9], [96, 760, 16], [300, 940, 12], [430, 1010, 9], [1500, 92, 12], [1870, 330, 15], [1590, 1000, 10], [1880, 760, 11], [215, 250, 8], [1420, 1030, 14]].forEach((q, i) => astre(c, r, q[0], q[1], q[2], i % 3 ? '#f7dd8a' : '#fdf6dd'));
    // l'œuf au plat
    P.forme(c, r, lisse([[1650, 905], [1684, 862], [1742, 868], [1790, 842], [1846, 868], [1862, 916], [1838, 958], [1786, 962], [1742, 990], [1690, 966], [1660, 948]]), '#fdf8e8', '#d9d3cf', 8);
    P.forme(c, r, rond(1764, 912, 40, 36), '#f9c23c', '#e08a24', 7); reflet(c, r, arc(1764, 912, 26, 23, -2.4, -1.4, 8), 6, 0.8); reflet(c, r, [[1690, 890], [1712, 882]], 6, 0.7, '#ffffff');
    // une petite planète à anneau, qui regarde
    P.forme(c, r, rond(1748, 172, 52, 50), '#e2745a', '#a93f3c', 8); P.oeil(c, r, 1748, 170, 27, '#2f55a4', 0.86, { lw: 5, dx: -0.2 });
    c.save(); c.beginPath(); c.rect(1640, 178, 220, 90); c.clip(); K.line(c, r, arc(1748, 178, 88, 20, 0, TAU, 40), 17, INK, 0.4); K.line(c, r, arc(1748, 178, 88, 20, 0, TAU, 40), 8, '#f3ca55', 0.4); c.restore();
  }

  // ---- la coque : de la tôle, des rivets, et des antennes comme des cils
  function coque(c, r) {
    [[400, -0.62], [505, -0.52], [622, -0.4], [1500, 0.4], [1615, 0.52], [1712, 0.64]].forEach((q, i) => [-1, 1].forEach(s => {
      const y = 540 + s * bordHaut(q[0]), l = 74 + (i % 3 === 1 ? 20 : 0), e = pol(q[0], y, l, s * PI / 2 + (s > 0 ? -q[1] : q[1])); K.line(c, r, fil([[q[0], y], [lerp(q[0], e[0], 0.5) - q[1] * 12, lerp(y, e[1], 0.5)], e]), 9, INK, 0.5); K.blob(c, r, e[0], e[1], 11, 11, i % 2 ? RED : '#f3ca55', 5);
    }));
    // le nez de la fusée, à droite
    K.shape(c, r, [[1812, 494], [1876, 470], [1884, 540], [1876, 610], [1812, 586]], '#6d7390', 9); [505, 540, 575].forEach(y => K.line(c, r, [[1822, y], [1876, y + (y - 540) * 0.4]], 5, INK, 0.4));
    const a = amande(0, 60); P.portee(c, () => { c.beginPath(); a.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.fill(); }, 0, 16, 18, 0.5, '#0a0c22'); P.forme(c, r, a, '#eabb58', '#b87b2a', 13);
    c.save(); K.wobblyPath(c, a, r, 1.5, true); c.clip();
    alpha(c, 0.9, () => K.line(c, r, amande(-34, 60).slice(4, 57), 11, '#f7d98a', 0.6)); alpha(c, 0.5, () => K.line(c, r, amande(-30, 60).slice(66, 118), 14, '#8d5a1e', 0.6));
    [330, 760, 1150, 1530, 1650].forEach(x => { const h = bordHaut(x); alpha(c, 0.5, () => { K.line(c, r, [[x, 540 - h], [x + 6, 540]], 4.5, '#7d4f1c', 0.6); K.line(c, r, [[x + 6, 540], [x, 540 + h]], 4.5, '#7d4f1c', 0.6); }); });
    for (let i = 5; i < 56; i += 2) { const q = amande(-19, 60)[i], w = amande(-19, 60)[121 - i]; [q, w].forEach(z => { K.blob(c, r, z[0], z[1], 4.6, 4.6, '#8a591f', 0); K.blob(c, r, z[0] - 1.4, z[1] - 1.6, 1.7, 1.7, '#ffe6a3', 0); }); }
    c.restore();
  }

  // ---- l'iris : entre les couloirs, des fibres
  function iris(c, r) {
    const p = [2, 3, 4, 5, 6, 7, 8, 9].map(noeud); P.forme(c, r, p, '#6fa584', '#3f6e58', 0); c.save(); c.beginPath(); p.forEach((q, i) => i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1])); c.closePath(); c.clip();
    for (let i = 0; i < 74; i++) { const a = i * TAU / 74 + 0.03, d = pol(960, 540, 172 + (i * 37 % 30), a), e = pol(960, 540, 290 + (i * 53 % 190), a + 0.05); alpha(c, i % 3 ? 0.42 : 0.6, () => K.line(c, r, [d, [lerp(d[0], e[0], 0.5) + 6, lerp(d[1], e[1], 0.5)], e], i % 3 ? 5 : 8, i % 2 ? '#2f5947' : '#a7cfa9', 1)); }
    c.restore();
  }

  // ---- les conduits : des tuyaux où l'on ne passe pas
  function conduits(c, r) {
    CONDUITS.forEach(q => {
      const a = noeud(q[0]), b = noeud(q[1]), l = Math.hypot(b[0] - a[0], b[1] - a[1]), ux = (b[0] - a[0]) / l, uy = (b[1] - a[1]) / l; tube(c, r, [a, b], 30, '#8f97b3', null, 8); K.line(c, r, [[a[0] - uy * 7, a[1] + ux * 7], [b[0] - uy * 7, b[1] + ux * 7]].map(z => [z[0], z[1] - 2]), 5, '#d5daea', 0.4);
      for (let s = 118; s < l - 60; s += 62) { const x = a[0] + ux * s, y = a[1] + uy * s; K.line(c, r, [[x - uy * 22, y + ux * 22], [x + uy * 22, y - ux * 22]], 15, INK, 0.3); K.line(c, r, [[x - uy * 19, y + ux * 19], [x + uy * 19, y - ux * 19]], 6, '#c3c9dd', 0.3); }
    });
  }
  // une grille par où passent la chose et Salem
  const grille = (c, r, x, y, rot) => at(c, x, y, 1, () => { K.shape(c, r, arrondi(-25, -21, 25, 21, 7, 4), '#1d1c2b', 6); [-13, 0, 13].forEach(k => K.line(c, r, [[k, -16], [k, 16]], 5.5, '#a4abc4', 0.3)); [[-20, -16], [20, -16], [-20, 16], [20, 16]].forEach(q => K.blob(c, r, q[0], q[1], 2.4, 2.4, '#d5daea', 0)); }, rot);

  // ---- les couloirs et les chambres : d'abord les murs, puis les sols
  function plan(c, r) {
    const trait = (w, col) => COULOIRS.forEach(q => K.line(c, r, [noeud(q[0]), noeud(q[1])], w, col, 0.5));
    c.save(); c.shadowColor = 'rgba(20,14,30,0.55)'; c.shadowBlur = 14; c.shadowOffsetY = 9; trait((DEMI + MUR) * 2, INK); CHAMBRES.forEach(q => K.blob(c, r, X[q[0]], Y[q[0]], q[1] + MUR, q[1] + MUR, INK, 0)); K.blob(c, r, 960, 540, CANTINE + MUR, CANTINE + MUR, INK, 0); c.restore();
    [2, 3, 4, 5, 6, 7, 8, 9, 10, 15].forEach(k => K.blob(c, r, X[k], Y[k], DEMI + MUR, DEMI + MUR, INK, 0));
    trait(DEMI * 2, SOL); [2, 3, 4, 5, 6, 7, 8, 9, 10, 15].forEach(k => K.blob(c, r, X[k], Y[k], DEMI, DEMI, SOL, 0));
    // les joints des plaques, en travers, et l'ombre du mur en haut
    COULOIRS.forEach(q => { const a = noeud(q[0]), b = noeud(q[1]), l = Math.hypot(b[0] - a[0], b[1] - a[1]), ux = (b[0] - a[0]) / l, uy = (b[1] - a[1]) / l; for (let s = 34; s < l - 20; s += 58) { const x = a[0] + ux * s, y = a[1] + uy * s; alpha(c, 0.3, () => K.line(c, r, [[x - uy * 43, y + ux * 43], [x + uy * 43, y - ux * 43]], 3, '#8f7d5a', 0.6)); } });
    // la ligne rouge au sol mène à la navette
    [[[1410, 540], [1262, 540]], [[1196, 540], [1134, 540]], [[786, 540], [728, 540]], [[666, 540], [516, 540]], [[448, 540], [372, 540]]].forEach(q => { const n = Math.max(1, Math.round((q[0][0] - q[1][0]) / 34)); for (let i = 0; i < n; i++) { const x = lerp(q[0][0], q[1][0], (i + 0.5) / n); alpha(c, 0.75, () => K.shape(c, r, [[x + 9, 530], [x - 3, 530], [x - 12, 540], [x - 3, 550], [x + 9, 550], [x, 540]], RED, 0)); } });
    CHAMBRES.forEach(q => { const x = X[q[0]], y = Y[q[0]], pts = rond(x, y, q[1], q[1]); c.save(); c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.clip(); c.fillStyle = degrade(c, 0, y - q[1], 0, y + q[1], q[2], P.mix ? P.mix(q[2], '#3a2a3a', 0.16) : q[2]); c.fillRect(x - 110, y - 110, 220, 220); for (let k = -3; k <= 3; k++) { alpha(c, 0.18, () => { K.line(c, r, [[x + k * 30, y - 100], [x + k * 30, y + 100]], 3, INK, 0.6); K.line(c, r, [[x - 100, y + k * 30], [x + 100, y + k * 30]], 3, INK, 0.6); }); } c.restore(); });
    // la cantine : un carrelage de deux couleurs
    c.save(); c.beginPath(); rond(960, 540, CANTINE, CANTINE, 60).forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.clip(); c.fillStyle = '#f7efd8'; c.fillRect(780, 360, 360, 360);
    for (let i = -5; i < 5; i++) for (let k = -5; k < 5; k++) if ((i + k) & 1) box(c, r, 960 + i * 36, 540 + k * 36, 996 + i * 36, 576 + k * 36, '#eba08a', 0); c.restore();
    // les portes : là où une chambre touche un couloir, le mur s'ouvre
    [[16, 10], [19, 10], [17, 15], [18, 15]].forEach(q => { const a = noeud(q[0]), b = noeud(q[1]), l = Math.hypot(b[0] - a[0], b[1] - a[1]), ux = (b[0] - a[0]) / l, uy = (b[1] - a[1]) / l, x = a[0] + ux * 90, y = a[1] + uy * 90; K.line(c, r, [[x - uy * 32 - ux * 10, y + ux * 32 - uy * 10], [x + uy * 32 - ux * 10, y - ux * 32 - uy * 10]], 9, '#c9b98f', 0.4); });
    K.line(c, r, [[1604, 512], [1604, 568]], 9, '#c9b98f', 0.4);
    // les grilles
    [[1236, 344, -0.76], [1262, 318, -0.76], [1236, 736, 0.76], [1262, 762, 0.76], [686, 736, -0.76], [656, 764, -0.76], [1634, 484, 0.55], [1335, 302, 0.55], [1634, 596, -0.55], [1335, 778, -0.55]].forEach(q => grille(c, r, q[0], q[1], q[2]));
  }

  // ---- le sas : un soufflet jaune et noir, puis la navette (une image à part)
  function sas(c, r) {
    K.shape(c, r, [[250, 476], [306, 476], [306, 604], [250, 604]], '#3b3f5c', 9); box(c, r, 246, 494, 310, 586, SOL, 0);
    for (let k = 0; k < 4; k++) [[476, 494], [586, 604]].forEach(q => K.shape(c, r, [[252 + k * 14, q[0]], [259 + k * 14, q[0]], [265 + k * 14, q[1]], [258 + k * 14, q[1]]], '#f3ca55', 0));
    [[250, 494, 306, 494], [250, 586, 306, 586]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 7, INK, 0.4)); K.line(c, r, [[308, 478], [308, 494]], 8, INK, 0.3); K.line(c, r, [[308, 586], [308, 602]], 8, INK, 0.3);
    // un panneau de sortie : un chat qui court
    K.shape(c, r, arrondi(368, 432, 446, 474, 6, 4), '#3f8f62', 6); at(c, 370, 434, 0.32, () => chatCourt(c, r, 0, '#f7efd8', true));
  }

  // ================================================================== SALEM (le chat du bazar) : noir, les yeux jaunes, la cravate rouge
  const NOIR = '#14111c', JOUR = '#f3ca55';
  const yeux = (c, r, x, y, k, d, rond2, regard) => [-1, 1].forEach(s => { const ex = x + s * d; if (rond2) { K.blob(c, r, ex, y, 11 * k, 12 * k, JOUR, 0); K.blob(c, r, ex + (regard || 0) * k, y, 4 * k, 6 * k, INK, 0); } else { K.almond(c, r, ex, y, 13 * k, 9 * k, JOUR, 0, 1); K.blob(c, r, ex + (regard || 0) * k, y, 2.8 * k, 6.5 * k, INK, 0); } });
  const tete = (c, r, x, y, k, o) => {
    o = o || {}; [-1, 1].forEach(s => { K.shape(c, r, [[x + s * 13 * k, y - 26 * k], [x + s * (o.bas ? 52 : 39) * k, y - (o.bas ? 34 : 60) * k], [x + s * 38 * k, y - 8 * k]], NOIR, 4); K.shape(c, r, [[x + s * 20 * k, y - 26 * k], [x + s * (o.bas ? 43 : 35) * k, y - (o.bas ? 30 : 46) * k], [x + s * 33 * k, y - 14 * k]], RED, 0); });
    K.shape(c, r, lisse([[x - 38 * k, y - 10 * k], [x - 22 * k, y - 28 * k], [x + 22 * k, y - 28 * k], [x + 38 * k, y - 10 * k], [x + 32 * k, y + 16 * k], [x, y + 30 * k], [x - 32 * k, y + 16 * k]]), NOIR, 4);
    if (o.dort) [-1, 1].forEach(s => K.line(c, r, arc(x + s * 16 * k, y - 4 * k, 10 * k, 7 * k, 0.2, PI - 0.2, 8), 5 * k, JOUR, 0.3)); else yeux(c, r, x, y - 3 * k, k, 16 * k, o.peur, o.regard);
    K.shape(c, r, [[x - 6 * k, y + 9 * k], [x + 6 * k, y + 9 * k], [x, y + 16 * k]], RED, 0); [-1, 1].forEach(s => [[4, 1], [12, 9]].forEach(q => K.line(c, r, [[x + s * 17 * k, y + (10 + q[0] * 0.3) * k], [x + s * 47 * k, y + (q[0] + q[1] * 0.6) * k]], 2.6 * k, '#efe6cc', 0.3)));
    if (o.crache) { K.shape(c, r, lisse([[x - 11 * k, y + 16 * k], [x + 11 * k, y + 16 * k], [x + 8 * k, y + 30 * k], [x - 8 * k, y + 30 * k]]), '#b9352c', 3); [-1, 1].forEach(s => K.shape(c, r, [[x + s * 8 * k, y + 16 * k], [x + s * 3 * k, y + 16 * k], [x + s * 6 * k, y + 24 * k]], '#fff', 0)); }
  };
  const cravate = (c, r, x, y, k, a) => at(c, x, y, k, () => { K.shape(c, r, [[-7, 0], [7, 0], [5, 10], [-5, 10]], '#e2553f', 3); K.shape(c, r, [[-5, 10], [5, 10], [10, 40], [0, 52], [-10, 40]], '#e2553f', 3); }, a || 0);
  // 0 : assis, il se lave ; 1 et 4 : il court ; 2 : coincé, tout gonflé ; 3 : pendu dans les bras
  function chatCourt(c, r, pas, col, nu) {
    const N0 = col || NOIR, lw = nu ? 0 : 4, patte = (p, w) => K.line(c, r, fil(p), w || 13, N0, 0.4); if (!nu) K.line(c, r, fil(pas ? [[38, 66], [14, 44], [18, 14], [38, 6]] : [[38, 62], [10, 52], [2, 24], [14, 6]]), 19, INK, 0.4);
    K.line(c, r, fil(pas ? [[38, 66], [14, 44], [18, 14], [38, 6]] : [[38, 62], [10, 52], [2, 24], [14, 6]]), 13, N0, 0.4);
    if (pas) { patte([[60, 84], [84, 104], [104, 116]]); patte([[72, 86], [98, 108], [122, 112]]); patte([[148, 86], [130, 108], [108, 104]]); patte([[162, 84], [146, 112], [126, 124]]); } else { patte([[56, 78], [30, 98], [6, 108]]); patte([[70, 84], [46, 106], [24, 122]]); patte([[158, 82], [190, 92], [214, 86]]); patte([[166, 78], [204, 76], [226, 66]]); }
    K.shape(c, r, lisse([[34, 62], [58, 42], [108, 44], [156, 38], [184, 52], [180, 78], [150, 92], [104, 90], [60, 94], [38, 82]]), N0, lw); if (nu) { K.shape(c, r, [[176, 34], [182, 6], [198, 26], [214, 24], [230, 4], [234, 34], [230, 60], [206, 70], [180, 58]], N0, 0); return; }
    cravate(c, r, 178, 66, 0.8, 1.9); tete(c, r, 196, 44, 0.98, { regard: 3 });
  }
  function salem(c, r, k) {
    if (k === 1 || k === 4) { chatCourt(c, r, k === 4 ? 1 : 0); return; }
    if (k === 0) {
      K.line(c, r, fil([[122, 164], [160, 168], [166, 134], [148, 122]]), 21, INK, 0.4); K.line(c, r, fil([[122, 164], [160, 168], [166, 134], [148, 122]]), 14, NOIR, 0.4);
      K.shape(c, r, lisse([[50, 84], [118, 84], [136, 128], [140, 168], [30, 168], [34, 126]]), NOIR, 4); [[58, 166], [112, 166]].forEach(q => K.shape(c, r, rond(q[0], q[1], 19, 9, 18), NOIR, 3)); [[58, 166], [112, 166]].forEach(q => [-6, 2].forEach(d => K.line(c, r, [[q[0] + d, q[1] - 2], [q[0] + d, q[1] + 6]], 2.4, '#5b5468', 0.2)));
      cravate(c, r, 84, 92, 1.12); tete(c, r, 84, 62, 1.22, { dort: true }); return;
    }
    if (k === 2) {
      // la queue en goupillon, le dos rond, le poil dressé
      const q = []; for (let i = 0; i <= 18; i++) { const t = i / 18, x = lerp(160, 186, Math.sin(t * PI * 0.7)), y = lerp(134, 12, t), w = (i % 2 ? 20 : 10) * Math.sin(Math.min(1, t * 1.6 + 0.2) * PI * 0.62); q.push([x + w, y]); } const g = []; for (let i = 18; i >= 0; i--) { const t = i / 18, x = lerp(160, 186, Math.sin(t * PI * 0.7)), y = lerp(134, 12, t), w = (i % 2 ? 20 : 10) * Math.sin(Math.min(1, t * 1.6 + 0.2) * PI * 0.62); g.push([x - w, y]); } K.shape(c, r, q.concat(g), NOIR, 3);
      [[62, 126, 50, 180], [82, 130, 78, 184], [128, 130, 132, 184], [148, 124, 162, 180]].forEach(p => K.line(c, r, [[p[0], p[1]], [p[2], p[3]]], 15, NOIR, 0.4));
      const d = []; for (let i = 0; i <= 26; i++) { const a = PI + i / 26 * PI, m = i % 2 ? 1.18 : 0.98; d.push([106 + Math.cos(a) * 66 * m, 140 + Math.sin(a) * 84 * m]); } K.shape(c, r, d.concat([[168, 148], [106, 126], [44, 148]]), NOIR, 3);
      cravate(c, r, 62, 128, 0.72, 0.2); tete(c, r, 58, 100, 1.12, { bas: true, peur: true, crache: true }); return;
    }
    // 3 : on le tient sous les bras, il pend, très long
    K.line(c, r, fil([[60, 214], [74, 240], [98, 232]]), 19, INK, 0.4); K.line(c, r, fil([[60, 214], [74, 240], [98, 232]]), 13, NOIR, 0.4);
    K.shape(c, r, lisse([[40, 74], [80, 74], [86, 130], [92, 196], [82, 218], [38, 218], [28, 196], [34, 130]]), NOIR, 4); [[40, 214, 32, 246], [80, 214, 88, 246]].forEach(p => K.line(c, r, [[p[0], p[1]], [p[2], p[3]]], 17, NOIR, 0.4)); [[40, 92, 8, 78], [80, 92, 112, 78]].forEach(p => K.line(c, r, [[p[0], p[1]], [p[2], p[3]]], 15, NOIR, 0.4));
    cravate(c, r, 60, 80, 0.96); tete(c, r, 60, 50, 1.02, { bas: true, regard: 0 });
  }
  // le panier : vide et ouvert, ou fermé avec deux yeux dedans
  function panier(c, r, plein) {
    P.forme(c, r, arrondi(10, 34, 150, 112, 16, 6), '#d0854a', '#93542b', 7); [52, 70, 88].forEach(y => alpha(c, 0.55, () => K.line(c, r, [[16, y], [144, y]], 4, '#6d3c1d', 0.8))); for (let x = 26; x < 146; x += 18) alpha(c, 0.4, () => K.line(c, r, [[x, 38], [x, 108]], 4, '#6d3c1d', 0.8));
    K.line(c, r, arc(80, 36, 40, 28, PI, TAU, 14), 15, INK, 0.4); K.line(c, r, arc(80, 36, 40, 28, PI, TAU, 14), 6, '#e8b06d', 0.4);
    K.shape(c, r, rond(80, 74, 38, 30, 26), '#17131f', 7); if (plein) { yeux(c, r, 80, 72, 1.05, 16, false, 0); [58, 72, 88, 102].forEach(x => K.line(c, r, [[x, 48], [x, 100]], 4.5, '#cfd4e6', 0.2)); } else K.shape(c, r, rond(80, 92, 26, 9, 18), '#de624a', 3);
  }

  // ================================================================== LA CHOSE : une petite main d'ange pleine de doigts, avec un œil au milieu et une auréole
  const doigt = (c, r, p, w) => { K.line(c, r, fil(p), w + 11, INK, 0.4); K.line(c, r, fil(p), w, PEAU, 0.4); const e = p[p.length - 1]; K.blob(c, r, e[0], e[1], w * 0.3, w * 0.24, '#f7dcc0', 0); };
  const aureole = (c, r, x, y, k, rot) => at(c, x, y, k, () => { K.line(c, r, arc(0, 0, 40, 13, 0, TAU, 30), 14, INK, 0.3); K.line(c, r, arc(0, 0, 40, 13, 0, TAU, 30), 7, '#f7cf4f', 0.3); }, rot);
  // 0 : elle dit bonjour ; 1 et 2 : elle rampe vers la droite ; 3 : serrée sur un visage (à poser sur un médaillon de 160)
  function chose(c, r, k) {
    if (k === 3) {
      // le ruban de sa queue fait le tour, les doigts tiennent le bord du médaillon
      K.line(c, r, fil([[60, 152], [100, 178], [150, 168], [178, 136], [190, 158], [180, 184]]), 25, INK, 0.4); K.line(c, r, fil([[60, 152], [100, 178], [150, 168], [178, 136], [190, 158], [180, 184]]), 15, '#e39c7c', 0.4);
      [[[74, 82], [40, 58], [18, 66]], [[82, 66], [58, 30], [34, 26]], [[104, 60], [104, 22], [92, 4]], [[126, 68], [152, 34], [174, 34]], [[134, 88], [170, 72], [192, 84]], [[72, 106], [34, 104], [14, 116]], [[134, 110], [168, 114], [186, 124]]].forEach(p => doigt(c, r, p, 17));
      P.forme(c, r, lisse([[70, 92], [82, 62], [104, 54], [128, 62], [142, 92], [130, 124], [104, 134], [80, 124]]), '#f3c6a2', '#d98f6c', 8); P.oeil(c, r, 105, 94, 27, RED, 0.9, { lw: 6 }); K.line(c, r, arc(105, 114, 13, 6, 0.3, PI - 0.3, 8), 4, INK, 0.3); aureole(c, r, 106, 34, 0.8, -0.1); return;
    }
    if (k === 0) {
      K.line(c, r, fil([[128, 150], [168, 168], [184, 138], [164, 124]]), 25, INK, 0.4); K.line(c, r, fil([[128, 150], [168, 168], [184, 138], [164, 124]]), 15, '#e39c7c', 0.4);
      [[[72, 134], [50, 160], [30, 176]], [[92, 146], [82, 172], [72, 188]], [[116, 146], [122, 172], [132, 188]], [[70, 108], [36, 108], [16, 92]], [[72, 86], [44, 62], [36, 34]], [[136, 92], [164, 78], [174, 56]]].forEach(p => doigt(c, r, p, 17));
      P.forme(c, r, lisse([[64, 112], [74, 78], [102, 66], [130, 78], [142, 112], [130, 144], [102, 154], [74, 144]]), '#f3c6a2', '#d98f6c', 8); P.oeil(c, r, 103, 106, 31, RED, 0.95, { lw: 6 }); K.line(c, r, arc(103, 130, 17, 9, 0.2, PI - 0.2, 8), 4.5, INK, 0.3); [-1, 1].forEach(s => alpha(c, 0.6, () => K.blob(c, r, 103 + s * 33, 126, 8, 5, '#e2745a', 0))); aureole(c, r, 103, 38, 1, -0.12); return;
    }
    const d = k === 1 ? 1 : -1; K.line(c, r, fil([[44, 76], [18, 66 + d * 8], [6, 84 - d * 10]]), 24, INK, 0.4); K.line(c, r, fil([[44, 76], [18, 66 + d * 8], [6, 84 - d * 10]]), 14, '#e39c7c', 0.4);
    [[60, -1, d], [84, -1, -d], [108, -1, d], [60, 1, -d], [84, 1, d], [108, 1, -d]].forEach(q => doigt(c, r, [[q[0], 72 + q[1] * 18], [q[0] + 8 + q[2] * 8, 72 + q[1] * 42], [q[0] + 14 + q[2] * 17, 72 + q[1] * 58]], 14));
    P.forme(c, r, lisse([[36, 72], [54, 46], [92, 42], [124, 54], [134, 74], [122, 94], [92, 104], [54, 98]]), '#f3c6a2', '#d98f6c', 7); P.oeil(c, r, 94, 73, 25, RED, 0.95, { lw: 5, dx: 0.25 }); aureole(c, r, 92, 24, 0.66, 0.1);
  }

  // ================================================================== L'ŒUF DU PETIT DÉJEUNER, ouvert, dans son coquetier (160 x 200)
  function oeuf(c, r) {
    K.shape(c, r, lisse([[50, 194], [112, 194], [100, 180], [92, 160], [70, 160], [62, 180]]), '#2f55a4', 7); P.forme(c, r, lisse([[36, 118], [126, 118], [122, 146], [104, 166], [58, 166], [40, 146]]), '#4a74c4', '#274a92', 7); [[58, 136], [82, 142], [106, 136]].forEach(q => K.blob(c, r, q[0], q[1], 7, 7, '#f7efd8', 0));
    P.forme(c, r, [[34, 124], [32, 96], [40, 70], [52, 82], [62, 62], [74, 80], [88, 60], [100, 80], [112, 64], [122, 76], [130, 98], [128, 124]], '#fdf8ea', '#dccfb6', 7); K.shape(c, r, [[42, 72], [52, 84], [62, 64], [74, 82], [88, 62], [100, 82], [112, 66], [118, 76], [104, 92], [82, 96], [56, 90]], '#7a2f22', 0);
    K.line(c, r, [[40, 70], [52, 82], [62, 62], [74, 80], [88, 60], [100, 80], [112, 64], [122, 76]], 6, INK, 0.3); [[60, 92, 118], [96, 96, 134]].forEach(q => { K.line(c, r, [[q[0], q[1]], [q[0] + 2, q[2]]], 9, '#a9d65c', 0.4); K.blob(c, r, q[0] + 2, q[2], 7, 9, '#a9d65c', 0); });
    at(c, 128, 40, 1, () => { P.forme(c, r, [[-30, 14], [-24, -12], [0, -28], [24, -14], [32, 12], [18, 4], [8, 18], [-6, 4], [-16, 18]], '#fdf8ea', '#dccfb6', 7); }, 0.5); reflet(c, r, [[46, 104], [44, 116]], 5, 0.9);
  }

  // ================================================================== les meubles
  function meubles(c, r) {
    // la salle verte : l'écran
    K.shape(c, r, lisse([[684, 356], [690, 338], [742, 330], [794, 338], [800, 356], [796, 370], [688, 370]]), '#56607e', 7); P.halo(c, 742, 334, 70, '150,255,170', 0.8); P.forme(c, r, rond(742, 336, 33, 31), '#22553c', '#12301f', 8);
    [11, 22].forEach(q => K.line(c, r, ferme(rond(742, 336, q, q * 0.94, 20)), 2.6, '#7cf09a', 0.2)); K.line(c, r, [[742, 336], [764, 318]], 4, '#b9ffc6', 0.2); K.blob(c, r, 730, 328, 4, 4, '#d8ffdf', 0); [[698, 356, RED], [712, 360, '#f3ca55'], [772, 360, '#f3ca55'], [786, 356, RED]].forEach(q => K.blob(c, r, q[0], q[1], 5, 4.4, q[2], 2.5));
    // la chambre bleue : deux lits en boîte de sardines
    [[1136, 372, -0.5], [1160, 452, 0.35]].forEach((q, i) => at(c, q[0], q[1], 0.86, () => { K.shape(c, r, arrondi(-40, -22, 40, 22, 14, 5), '#b9c0d6', 6); K.shape(c, r, arrondi(-33, -15, 33, 15, 9, 5), i ? '#de624a' : '#f3ca55', 4); K.shape(c, r, arrondi(-31, -12, -10, 12, 6, 4), '#fdf8ea', 3.5); K.line(c, r, [[-2, -14], [-2, 14]], 4, INK, 0.3); K.shape(c, r, lisse([[40, -20], [58, -26], [62, -10], [58, 10], [40, 18]]), '#dfe3ef', 5); }, q[2]));
    // la chambre jaune : la litière de Salem
    K.shape(c, r, [[1112, 716], [1206, 724], [1196, 758], [1122, 752]], '#2f55a4', 7); K.shape(c, r, lisse([[1120, 716], [1140, 706], [1164, 712], [1186, 708], [1200, 722], [1160, 730]]), '#e9d7a6', 4); K.line(c, r, [[1172, 712], [1194, 682]], 11, INK, 0.3); K.line(c, r, [[1172, 712], [1194, 682]], 5, '#de624a', 0.3);
    [[1138, 640], [1130, 652]].forEach((q, i) => i || (K.blob(c, r, q[0], q[1], 17, 17, '#fdf8ea', 5.5), K.blob(c, r, q[0], q[1], 6, 6, '#c9b98f', 3)));
    // la chambre rouge : la réserve d'œufs, il en manque un
    K.shape(c, r, [[738, 716], [822, 706], [818, 748], [748, 758]], '#a9b3a0', 7); [[752, 716], [780, 712], [806, 709], [764, 738], [792, 734]].forEach((q, i) => { if (i === 1) { K.blob(c, r, q[0], q[1] + 4, 9, 7, '#4b5348', 0); return; } P.forme(c, r, rond(q[0], q[1], 11.5, 14.5, 18), '#fdf8ea', '#dccfb6', 4.5); K.line(c, r, arc(q[0], q[1], 5, 4, 0.2, PI - 0.2, 6), 2.8, INK, 0.2); });
    [[706, 628], [780, 622]].forEach(q => { K.line(c, r, [[q[0], q[1] - 8], [q[0], q[1] + 10]], 9, INK, 0.2); K.blob(c, r, q[0], q[1] + 12, 8, 9, '#ffe08a', 4); });
    // les machines : une chaudière et son feu
    K.shape(c, r, arrondi(1722, 494, 1774, 586, 14, 5), '#59617f', 7); P.halo(c, 1746, 540, 62, '255,190,90', 0.75); P.forme(c, r, rond(1746, 540, 20, 21), '#ffd873', '#e0682a', 7); K.shape(c, r, lisse([[1736, 554], [1738, 538], [1746, 526], [1754, 540], [1756, 554]]), '#fff3c4', 0); [508, 572].forEach(y => { K.blob(c, r, 1748, y, 8, 8, '#f7efd8', 4); K.line(c, r, [[1748, y], [1752, y - 5]], 3, RED, 0.2); });
    K.line(c, r, fil([[1722, 510], [1700, 500], [1694, 466]]), 17, INK, 0.3); K.line(c, r, fil([[1722, 510], [1700, 500], [1694, 466]]), 8, '#c3c9dd', 0.3); K.line(c, r, fil([[1722, 572], [1700, 582], [1694, 614]]), 17, INK, 0.3); K.line(c, r, fil([[1722, 572], [1700, 582], [1694, 614]]), 8, '#c3c9dd', 0.3);
    // la cantine : la table noire, comme une pupille, et l'œuf ouvert
    P.ombre(c, 960, 556, 62, 54, 0.4); K.blob(c, r, 960, 546, 54, 50, '#201b2c', 8); alpha(c, 0.55, () => K.line(c, r, arc(960, 546, 40, 36, -2.7, -1.7, 10), 6, '#8d86a8', 0.4)); at(c, 910, 454, 0.6, () => oeuf(c, r));
  }

  function vaisseau(c, r) {
    c.fillStyle = NUIT; c.fillRect(0, 0, 1920, 1080); espace(c, r); coque(c, r); iris(c, r); conduits(c, r); plan(c, r); sas(c, r); meubles(c, r);
    P.lumiere(c, { ombre: '#24204a', force: 0.03, haut: 0.04, bas: 0.04, feux: [{ x: 960, y: 540, r: 700, k: 1, c: '255,244,210', a: 0.16 }, { x: 742, y: 360, r: 210, k: 1, c: '170,255,190', a: 0.14 }] });
    P.matiere(c, { pigment: 0.28, grain: 0.44 }); L.vignette(c, 0.2, 960, 540, 960, 1440);
  }

  // ================================================================== LES PIÈCES
  // la navette vue de dessus (280 x 270 dans la planche, dessinée à 5, 10) : quatre sièges, un hublot. À l'écran, son coin est à 3, 405.
  function navette(c, r) {
    [[176, 26], [176, 224]].forEach(q => { K.shape(c, r, [[q[0] - 34, q[1] - 20], [q[0] + 26, q[1] - 24], [q[0] + 40, q[1]], [q[0] + 26, q[1] + 24], [q[0] - 34, q[1] + 20]], '#6d7390', 8); K.line(c, r, [[q[0] + 12, q[1] - 20], [q[0] + 12, q[1] + 20]], 6, INK, 0.3); });
    P.forme(c, r, lisse([[14, 125], [30, 62], [84, 18], [150, 14], [214, 40], [244, 90], [244, 160], [214, 210], [150, 236], [84, 232], [30, 188]]), '#e97058', '#a93f32', 11); alpha(c, 0.8, () => K.line(c, r, arc(132, 125, 104, 98, -2.7, -1.5, 14), 9, '#f8b39c', 0.5));
    K.shape(c, r, rond(142, 125, 88, 82, 44), SOL, 9); c.save(); c.beginPath(); rond(142, 125, 86, 80, 44).forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.clip(); for (let k = -3; k < 4; k++) alpha(c, 0.25, () => K.line(c, r, [[142 + k * 30, 30], [142 + k * 30, 220]], 3, '#8f7d5a', 0.6)); box(c, r, 214, 79, 262, 171, SOL, 0); c.restore();
    box(c, r, 222, 84, 256, 166, SOL, 0); K.line(c, r, [[218, 80], [256, 80]], 8, INK, 0.4); K.line(c, r, [[218, 170], [256, 170]], 8, INK, 0.4);
    K.shape(c, r, lisse([[24, 125], [34, 96], [50, 100], [50, 150], [34, 154]]), '#9fd0ee', 7); reflet(c, r, [[34, 114], [36, 128]], 5, 0.9);
    [[98, 82], [98, 168], [168, 74], [168, 176]].forEach(q => { K.shape(c, r, arrondi(q[0] - 19, q[1] - 17, q[0] + 19, q[1] + 17, 8, 4), '#78a6dd', 5); K.line(c, r, [[q[0] + 11, q[1] - 12], [q[0] + 11, q[1] + 12]], 4, INK, 0.3); });
  }
  // la flamme d'une tuyère, vers la droite (150 x 70)
  function flammeNavette(c, r, k) { const l = k ? 142 : 120; P.forme(c, r, lisse([[4, 14], [46, 4], [90, 18], [l, 35], [90, 52], [46, 66], [4, 56]]), '#ffce5a', '#e8622c', 6); K.shape(c, r, lisse([[8, 24], [46, 20], [l * 0.6, 35], [46, 50], [8, 46]]), '#fff4c8', 0); }
  // le bocal qui sert de casque : à poser sur un médaillon (200 x 210)
  function bocal(c, r) {
    c.save(); c.globalAlpha = 0.1; K.shape(c, r, rond(100, 96, 88, 86, 44), '#bfe6ff', 0); c.restore(); K.line(c, r, ferme(rond(100, 96, 88, 86, 44)), 13, INK, 0.4); K.line(c, r, ferme(rond(100, 96, 86, 84, 44)), 5, '#dff3ff', 0.4);
    K.shape(c, r, arrondi(42, 168, 158, 196, 12, 5), '#dba23f', 8); [66, 100, 134].forEach(x => K.blob(c, r, x, 182, 5, 5, '#fff1c2', 0)); reflet(c, r, arc(100, 96, 66, 64, -2.75, -1.95, 10), 11, 0.95, '#ffffff'); reflet(c, r, arc(100, 96, 66, 64, -1.75, -1.6, 4), 10, 0.95, '#ffffff');
  }
  // la tache sur l'écran, le trait qui balaie, et la flèche de celui qui montre
  function tache(c, r) { const g = c.createRadialGradient(80, 80, 6, 80, 80, 78); g.addColorStop(0, 'rgba(230,255,236,1)'); g.addColorStop(0.3, 'rgba(120,245,150,0.95)'); g.addColorStop(0.62, 'rgba(60,200,100,0.42)'); g.addColorStop(1, 'rgba(60,200,100,0)'); c.fillStyle = g; c.fillRect(0, 0, 160, 160); K.line(c, r, ferme(rond(80, 80, 46, 46, 30)), 6, '#eafff0', 0.4); K.line(c, r, ferme(rond(80, 80, 64, 64, 30)), 3.4, '#9df7b4', 0.4); }
  function balai(c) { const g = c.createLinearGradient(0, 0, 260, 0); g.addColorStop(0, 'rgba(90,240,130,0)'); g.addColorStop(0.85, 'rgba(90,240,130,0.3)'); g.addColorStop(0.985, 'rgba(210,255,220,0.95)'); g.addColorStop(1, 'rgba(210,255,220,0)'); c.fillStyle = g; c.fillRect(0, 0, 260, 16); }
  function fleche(c, r) { K.shape(c, r, [[36, 10], [84, 10], [84, 62], [112, 62], [60, 122], [8, 62], [36, 62]], '#ffffff', 10); }

  // des blancs à teinter : un anneau cerclé d'encre (150), une onde (160) ; l'ombre au sol (120 x 52), et les yeux de Salem dans un conduit (64 x 34)
  function anneau(c) { c.lineWidth = 15; c.strokeStyle = INK; c.beginPath(); c.arc(75, 75, 57, 0, TAU); c.stroke(); c.lineWidth = 8; c.strokeStyle = '#ffffff'; c.beginPath(); c.arc(75, 75, 57, 0, TAU); c.stroke(); }
  function onde(c) { c.lineWidth = 8; c.strokeStyle = '#ffffff'; c.beginPath(); c.arc(80, 80, 70, 0, TAU); c.stroke(); }
  function ombreAuSol(c) { c.fillStyle = INK; c.beginPath(); c.ellipse(60, 26, 58, 24, 0, 0, TAU); c.fill(); }
  function yeuxSeuls(c, r) { [19, 45].forEach(x => { K.blob(c, r, x, 17, 14, 14, INK, 0); K.blob(c, r, x, 17, 8.5, 9.5, JOUR, 0); K.blob(c, r, x + 1.5, 17, 3, 6.4, INK, 0); }); }

  Object.assign(window.minijeux, { anneauPassager: anneau, ondePassager: onde, ombrePassager: ombreAuSol, yeuxPassager: yeuxSeuls, vaisseauPassager: vaisseau, salemPassager: salem, panierSalem: panier, chosePassager: chose, oeufPassager: oeuf, navette, flammeNavette, bocalPassager: bocal, tachePassager: tache, balaiPassager: balai, flechePassager: fleche });
})();
