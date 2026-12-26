// Les événements en mini-jeux, lot 15 (demande de Loïc du 25 décembre 2026 : un événement sur deux se joue) : Midsommeil, clin d'œil à Midsommar. La case du Sacre se danse. Suite de minijeux14.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames15.cs. Règles : Rules/Flow/LiveGame15.cs.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, COBALT = '#2f55a4', OCRE = '#e3a83c', SAUGE = '#86a97c', TAU = Math.PI * 2, PI = Math.PI;
  const lerp = (a, b, t) => a + (b - a) * t, pol = (cx, cy, q, a) => [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };
  const rond = (cx, cy, rx, ry, n) => K.ellipsePts(cx, cy, rx, ry || rx, n || 36), ferme = p => p.concat([p[0], p[1]]);
  const alpha = (c, a, fn) => { c.save(); c.globalAlpha = a; fn(); c.restore(); };
  const lisse = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n; i++) { const a = p[(i + n - 1) % n], b = p[i], d = p[(i + 1) % n], e = p[(i + 2) % n]; for (let k = 0; k < (m || 5); k++) { const t = k / (m || 5), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } return o; };
  const fil = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.min(n - 1, i + 2)]; for (let k = 0; k < (m || 6); k++) { const t = k / (m || 6), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } o.push(p[n - 1]); return o; };
  const degrade = (c, x0, y0, x1, y1, ...s) => { const g = c.createLinearGradient(x0, y0, x1, y1); s.forEach((q, i) => g.addColorStop(i / (s.length - 1), q)); return g; };
  const chemin = (c, pts) => { c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); };
  const dedans = (c, pts, fn) => { c.save(); chemin(c, pts); c.clip(); fn(); c.restore(); };
  const carre = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]];
  const grain = c => P.matiere(c, { atop: true, pigment: 0.34, grain: 0.5 });
  // plusieurs formes qui n'en font qu'une : un seul contour autour de toutes
  const fondre = (c, parts, fill, lw) => { c.save(); c.lineJoin = c.lineCap = 'round'; c.strokeStyle = INK; c.lineWidth = lw * 2; parts.forEach(p => { chemin(c, p); c.stroke(); }); c.fillStyle = fill; parts.forEach(p => { chemin(c, p); c.fill(); }); c.restore(); };
  // une ellipse penchée
  const ovale = (x, y, rx, ry, a, n) => K.ellipsePts(0, 0, rx, ry, n || 18).map(q => [x + q[0] * Math.cos(a) - q[1] * Math.sin(a), y + q[0] * Math.sin(a) + q[1] * Math.cos(a)]);

  // les couleurs d'une nuit où il fait jour ; HORIZON : où le pré commence ; TOUR : la largeur du tour d'horizon, en deux images qui se suivent
  const BLANC = '#fffaf0', FEUILLE = '#6f9f63', FEUILLE2 = '#3f7552', BOIS = '#b0713c', BOIS2 = '#7a4a2c', CHAIR = '#eec4a0', PRE = '#c3d487', HORIZON = 430, TOUR = 3840, HAUT = 470;

  // ================================================================== LES FLEURS

  // une feuille, d'un bout à l'autre
  function feuille(c, r, x, y, l, a, col, lw) { const p = [[0, 0], [l * 0.3, -l * 0.2], [l * 0.72, -l * 0.17], [l, 0], [l * 0.7, l * 0.17], [l * 0.28, l * 0.19]].map(q => [x + q[0] * Math.cos(a) - q[1] * Math.sin(a), y + q[0] * Math.sin(a) + q[1] * Math.cos(a)]); K.shape(c, r, lisse(p, 3), col || FEUILLE, lw); if (lw > 2.4) K.line(c, r, [[x + Math.cos(a) * l * 0.12, y + Math.sin(a) * l * 0.12], [x + Math.cos(a) * l * 0.74, y + Math.sin(a) * l * 0.74]], lw * 0.55, FEUILLE2, 0.3); }

  // une fleur de rayon q. k : 0 une pivoine, 1 une marguerite, 2 un bleuet, 3 un bouton d'or
  function fleur(c, r, x, y, q, k, lw, rot) {
    at(c, x, y, 1, () => {
      if (k === 0) {
        fondre(c, Array.from({ length: 8 }, (_, i) => { const p = pol(0, 0, q * 0.62, i * TAU / 8 + 0.2); return ovale(p[0], p[1], q * 0.4, q * 0.36, i * TAU / 8 + 0.2); }), '#d9432e', lw);
        for (let i = 0; i < 6; i++) { const a = i * TAU / 6 + 0.5, p = pol(0, 0, q * 0.36, a); K.shape(c, r, ovale(p[0], p[1], q * 0.31, q * 0.28, a), i % 2 ? '#e8654c' : '#f08a6c', lw * 0.62); }
        K.blob(c, r, 0, 0, q * 0.24, q * 0.23, '#f7b79c', lw * 0.62); K.line(c, r, arc(0, 0, q * 0.1, q * 0.1, 0.4, 4.6, 7), lw * 0.5, '#a8302a', 0.2);
      } else if (k === 1) {
        const n = 11; fondre(c, Array.from({ length: n }, (_, i) => { const a = i * TAU / n, p = pol(0, 0, q * 0.62, a); return ovale(p[0], p[1], q * 0.38, q * 0.17, a); }), BLANC, lw);
        for (let i = 0; i < n; i++) K.line(c, r, [pol(0, 0, q * 0.34, (i + 0.5) * TAU / n), pol(0, 0, q * 0.66, (i + 0.5) * TAU / n)], lw * 0.5, INK, 0.2);
        K.blob(c, r, 0, 0, q * 0.32, q * 0.31, '#f0b63c', lw * 0.8); [[-0.1, -0.08], [0.1, -0.02], [-0.02, 0.12]].forEach(d => K.blob(c, r, d[0] * q, d[1] * q, q * 0.045, q * 0.045, '#a8662a', 0));
      } else if (k === 2) {
        const n = 9; fondre(c, Array.from({ length: n }, (_, i) => { const a = i * TAU / n, t = 0.2; return [pol(0, 0, q * 0.2, a - 0.3), pol(0, 0, q * 0.82, a - t), pol(0, 0, q * 0.76, a - t * 0.35), pol(0, 0, q, a), pol(0, 0, q * 0.76, a + t * 0.35), pol(0, 0, q * 0.82, a + t), pol(0, 0, q * 0.2, a + 0.3)]; }), '#4470c0', lw);
        for (let i = 0; i < 6; i++) { const a = i * TAU / 6 + 0.3; K.line(c, r, [pol(0, 0, q * 0.12, a), pol(0, 0, q * 0.42, a)], lw * 0.7, '#22397a', 0.3); const p = pol(0, 0, q * 0.42, a); K.blob(c, r, p[0], p[1], q * 0.07, q * 0.07, '#e6c8f0', 0); } K.blob(c, r, 0, 0, q * 0.2, q * 0.2, '#7d5fb0', lw * 0.7);
      } else {
        fondre(c, Array.from({ length: 5 }, (_, i) => { const a = i * TAU / 5 - PI / 2, p = pol(0, 0, q * 0.52, a); return ovale(p[0], p[1], q * 0.44, q * 0.42, a); }), '#f4c646', lw);
        for (let i = 0; i < 5; i++) K.line(c, r, [pol(0, 0, q * 0.2, i * TAU / 5 - PI / 2), pol(0, 0, q * 0.6, i * TAU / 5 - PI / 2)], lw * 0.5, '#c98a26', 0.2); K.blob(c, r, 0, 0, q * 0.2, q * 0.2, '#e08a2c', lw * 0.7);
      }
    }, rot === undefined ? r() * TAU : rot);
  }

  // une couronne de feuilles et de fleurs, en rond ou en ovale ; n fleurs de rayon q
  function ronde(c, r, cx, cy, rx, ry, n, q, lw, a0) {
    for (let i = 0; i < n * 3; i++) { const a = i * TAU / (n * 3) + (a0 || 0), p = [cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]; feuille(c, r, p[0], p[1], q * 1.35, a + PI / 2 + (i % 2 ? 0.75 : -0.6), i % 3 ? FEUILLE : '#8dba72', lw * 0.8); }
    for (let i = 0; i < n; i++) { const a = (i + 0.5) * TAU / n + (a0 || 0); fleur(c, r, cx + Math.cos(a) * rx, cy + Math.sin(a) * ry, q * (0.86 + (i % 3) * 0.12), [1, 0, 3, 2][i % 4], lw); }
  }

  // ================================================================== LE TOUR D'HORIZON : ce qu'il y a tout autour du pré

  // un bouleau : ses taches sont des yeux
  function bouleau(c, r, x, y, h, w, n) {
    const p = [[x - w * 0.62, y], [x - w * 0.42, y - h * 0.4], [x - w * 0.36, y - h], [x + w * 0.36, y - h], [x + w * 0.44, y - h * 0.4], [x + w * 0.66, y]]; P.forme(c, r, p, BLANC, '#ded3c0', 4.5, [x - w, 0, x + w, 0]);
    dedans(c, p, () => { for (let i = 0; i < h / 13; i++) { const yy = y - i * 13 - r() * 8, s = r() < 0.5 ? -1 : 1; K.line(c, r, [[x + s * w * 0.5, yy], [x + s * w * (0.1 + r() * 0.2), yy + 2]], 2.6, '#6d6470', 0.3); } });
    for (let i = 0; i < n; i++) P.oeil(c, r, x + (r() - 0.5) * w * 0.2, y - h * (0.16 + 0.66 * (i + 0.5) / n), w * 0.29, i % 2 ? '#8a5230' : '#5d7a4a', 0.95, { lw: 2.6, dx: (r() - 0.5) * 0.5 });
  }
  function feuillage(c, r, x, y, rx, ry, c0, c1) { const p = []; for (let i = 0; i < 26; i++) { const a = i * TAU / 26, k = i % 2 ? 0.93 : 1.06; p.push([x + Math.cos(a) * rx * k, y + Math.sin(a) * ry * k]); } P.forme(c, r, lisse(p, 3), c0, c1, 4.5); for (let i = 0; i < 9; i++) { const a = r() * TAU, d = 0.2 + r() * 0.6, u = x + Math.cos(a) * rx * d, v = y + Math.sin(a) * ry * d; K.line(c, r, arc(u, v, 13, 9, PI * 1.1, PI * 1.9, 6), 3, FEUILLE2, 0.4); } }

  // un ange du banquet, de loin : une robe blanche, et une fleur à la place de la tête ; un œil au milieu
  function convive(c, r, x, y, s, k) {
    at(c, x, y, s, () => { P.forme(c, r, lisse([[-17, 0], [-21, -24], [-14, -40], [14, -40], [21, -24], [17, 0]], 4), BLANC, '#e4dcc8', 3.6); [-20, -10].forEach(v => K.line(c, r, [[-6, v], [6, v]], 2.4, v < -15 ? RED : COBALT, 0.3)); fleur(c, r, 0, -54, 21, [1, 3, 0, 2][k % 4], 3.2); P.oeil(c, r, 0, -54, 9.5, '#5d8f5c', 0.95, { lw: 2.4 }); });
  }

  // la grande table blanche, la place d'honneur vide au milieu
  function banquet(c, r, x, y) {
    P.forme(c, r, [[x - 44, y - 4], [x - 40, y - 116], [x, y - 140], [x + 40, y - 116], [x + 44, y - 4]], '#8fbf78', '#4d8a5a', 4.5); ronde(c, r, x, y - 72, 33, 47, 10, 9, 2.4); K.shape(c, r, rond(x, y - 72, 21, 34, 24), '#a8302a', 3.6);
    for (let i = 0; i < 10; i++) { const u = x + (i < 5 ? -92 - (4 - i) * 74 : 92 + (i - 5) * 74); convive(c, r, u, y - 6, 1.02, i); }
    const t = [[x - 440, y - 24], [x + 440, y - 24], [x + 452, y + 12], [x - 452, y + 12]]; P.forme(c, r, [[x - 440, y - 24], [x + 440, y - 24], [x + 446, y + 26], [x - 446, y + 26]], '#fffdf6', '#d9d6c4', 4.5); K.line(c, r, [[t[0][0] - 4, y - 10], [t[1][0] + 4, y - 10]], 2.6, '#cbbf9f', 0.5);
    for (let i = 0; i < 23; i++) { const u = x - 425 + i * 37; K.line(c, r, [[u, y - 2], [u + 9, y + 14], [u + 18, y - 2], [u + 27, y + 14], [u + 37, y - 2]], 2.4, i % 2 ? RED : COBALT, 0.3); }
    [[-380, 0], [-250, 1], [-150, 2], [-58, 1], [66, 0], [170, 2], [280, 1], [392, 0]].forEach(q => { const u = x + q[0]; if (q[1] === 0) { P.forme(c, r, [[u - 13, y - 24], [u - 9, y - 42], [u + 9, y - 42], [u + 13, y - 24]], '#a9cfe0', '#5f93b8', 3); fleur(c, r, u - 6, y - 48, 8, 0, 2); fleur(c, r, u + 7, y - 47, 8, 1, 2); } else if (q[1] === 1) { P.forme(c, r, lisse([[u - 23, y - 24], [u - 19, y - 37], [u, y - 42], [u + 19, y - 37], [u + 23, y - 24]], 3), '#e2a45c', '#a8662f', 3); K.line(c, r, [[u - 10, y - 36], [u - 5, y - 28]], 2, INK, 0.3); K.line(c, r, [[u + 3, y - 38], [u + 8, y - 29]], 2, INK, 0.3); } else { K.line(c, r, [[u, y - 24], [u, y - 46]], 5, BLANC, 0.2); K.blob(c, r, u, y - 51, 3.4, 6, '#f0a03c', 1.8); } });
  }

  // la maison jaune, en triangle ; son œil est ouvert, sa porte aussi
  function maison(c, r, x, y) {
    P.forme(c, r, [[x - 172, y], [x, y - 330], [x + 172, y]], '#fbd252', '#e39b2c', 6.5); const t = [[x - 172, y], [x, y - 330], [x + 172, y]];
    dedans(c, t, () => { for (let i = -8; i <= 8; i++) K.line(c, r, [[x + i * 21, y], [x + i * 21, y - 330]], 2.8, '#b97a22', 0.6); for (let i = 0; i < 26; i++) { const u = x - 160 + r() * 320, v = y - r() * 300; K.line(c, r, [[u, v], [u + 1, v + 10]], 2.6, '#c98a2a', 0.3); } });
    K.shape(c, r, t, null, 6.5); [[-1, 0], [1, 0]].forEach(s => K.line(c, r, [[x + s[0] * 184, y + 2], [x, y - 350]], 11, INK, 0.5)); [-1, 1].forEach(s => K.line(c, r, [[x + s * 183, y + 1], [x, y - 349]], 4.6, BLANC, 0.5));
    P.forme(c, r, [[x - 40, y], [x - 40, y - 104], [x, y - 128], [x + 40, y - 104], [x + 40, y]], '#3a2436', '#1d1428', 5.5); alpha(c, 0.9, () => { [-15, 17].forEach((d, i) => P.oeil(c, r, x + d, y - 70 + i * 9, 6.5, OCRE, 0.9, { lw: 1.6 })); });
    P.forme(c, r, [[x - 40, y], [x - 40, y - 104], [x - 78, y - 92], [x - 78, y + 8]], '#4f79c0', '#2f55a4', 5); [-86, -42].forEach(v => K.line(c, r, [[x - 72, y + v + 2], [x - 46, y + v - 4]], 3, INK, 0.3));
    K.blob(c, r, x, y - 196, 42, 40, BLANC, 5.5); P.oeil(c, r, x, y - 196, 33, COBALT, 0.95, { lw: 4.5 }); for (let i = 0; i < 12; i++) K.line(c, r, [pol(x, y - 196, 49, i * TAU / 12), pol(x, y - 196, 61, i * TAU / 12)], 5, RED, 0.3);
  }

  // la grange rouge, ses volets blancs, et ce qu'on a peint dessus
  function grange(c, r, x, y) {
    P.forme(c, r, [[x - 132, y], [x - 132, y - 112], [x - 90, y - 172], [x + 90, y - 172], [x + 132, y - 112], [x + 132, y]], '#d0523a', '#97302a', 6); for (let i = -5; i <= 5; i++) K.line(c, r, [[x + i * 23, y], [x + i * 23, y - 110]], 2.6, '#7d2524', 0.5);
    P.forme(c, r, [[x - 146, y - 106], [x - 98, y - 180], [x + 98, y - 180], [x + 146, y - 106], [x + 128, y - 104], [x + 88, y - 166], [x - 88, y - 166], [x - 128, y - 104]], '#5a4a5c', '#3a3044', 5); P.forme(c, r, carre(x - 36, y - 84, 72, 84), BLANC, '#ddd0b4', 5); K.line(c, r, [[x - 34, y - 2], [x + 34, y - 82]], 4, RED, 0.4); K.line(c, r, [[x + 34, y - 2], [x - 34, y - 82]], 4, RED, 0.4);
    [-1, 1].forEach(s => { K.shape(c, r, carre(x + s * 84 - 23, y - 86, 46, 42), BLANC, 4); K.shape(c, r, carre(x + s * 84 - 17, y - 80, 34, 30), '#3a2f4c', 2.6); P.oeil(c, r, x + s * 84, y - 65, 12, '#f0b63c', 0.9, { lw: 2.2, dx: -0.2 }); }); K.blob(c, r, x, y - 134, 21, 20, BLANC, 4); P.oeil(c, r, x, y - 134, 14, RED, 0.9, { lw: 2.8 });
  }

  // la cage : elle est ouverte, et il n'y a plus rien dedans
  function cage(c, r, x, y) {
    P.forme(c, r, carre(x - 92, y - 112, 184, 112), '#4b3a44', '#2b2132', 5.5); for (let i = 0; i <= 8; i++) if (i < 5 || i > 7) { K.line(c, r, [[x - 90 + i * 22.5, y], [x - 90 + i * 22.5, y - 110]], 10, INK, 0.3); K.line(c, r, [[x - 90 + i * 22.5, y - 2], [x - 90 + i * 22.5, y - 108]], 4.6, '#c98a54', 0.3); }
    P.forme(c, r, [[x + 24, y - 104], [x + 66, y - 122], [x + 66, y + 14], [x + 24, y - 2]], '#c98a54', '#8a5637', 5); [[36, 1], [51, 1]].forEach(q => K.line(c, r, [[x + q[0], y - 100], [x + q[0], y + 2]], 4, '#4b3a44', 0.3)); P.forme(c, r, carre(x - 104, y - 128, 208, 18), '#c98a54', '#8a5637', 5); P.forme(c, r, carre(x - 104, y - 6, 208, 16), '#a8683c', '#6b3d2c', 5); [-68, 74].forEach(d => { K.blob(c, r, x + d, y + 10, 19, 19, '#a8683c', 5); K.blob(c, r, x + d, y + 10, 6, 6, INK, 0); });
    [[-60, -14, 0.3], [-28, -10, -0.4]].forEach(q => { K.line(c, r, [[x + q[0] - 13, y + q[1]], [x + q[0] + 13, y + q[1] - 7]], 9, INK, 0.2); K.line(c, r, [[x + q[0] - 12, y + q[1]], [x + q[0] + 12, y + q[1] - 7]], 4, '#f1e4c4', 0.2); });
  }

  // le soleil de minuit : il ne se couche pas, et il ne cligne pas
  function soleil(c, r, x, y, q) {
    P.lueur(c, x, y, q * 3.4, '255,232,150', 0.5); for (let i = 0; i < 18; i++) { const a = i * TAU / 18, l = i % 2 ? 1.62 : 1.4; K.shape(c, r, [pol(x, y, q * 1.12, a - 0.085), pol(x, y, q * l, a), pol(x, y, q * 1.12, a + 0.085)], i % 2 ? '#e8863c' : '#f2bd45', 4); }
    P.forme(c, r, rond(x, y, q, q, 44), '#ffe489', '#f3b844', 6.5); P.oeil(c, r, x, y + 2, q * 0.66, '#c9602c', 0.92, { lw: 5.5 }); K.line(c, r, arc(x, y - q * 0.12, q * 0.74, q * 0.66, PI * 1.17, PI * 1.83, 12), 4.6, '#b9742a', 0.6); K.line(c, r, arc(x, y + q * 0.16, q * 0.62, q * 0.54, PI * 0.2, PI * 0.8, 12), 4, '#d9962f', 0.6); K.blob(c, r, x - q * 0.13, y - q * 0.1, q * 0.07, q * 0.07, '#fff', 0);
  }

  // une corde de fanions, d'un arbre à l'autre
  function fanions(c, r, x0, y0, x1, y1, sag) { const n = Math.round((x1 - x0) / 46); P.chainette(c, r, x0, y0, x1, y1, sag, 3.4, INK); for (let i = 1; i < n; i++) { const t = i / n, x = lerp(x0, x1, t), y = lerp(y0, y1, t) + Math.sin(t * PI) * sag; K.shape(c, r, [[x - 13, y], [x + 13, y + 1], [x, y + 28]], [RED, '#f2c24a', COBALT, BLANC][i % 4], 3.2); } }

  // tout l'horizon, dans un sens puis dans l'autre : les deux images se suivent, et la seconde rejoint la première
  function horizon(c, r) {
    c.fillStyle = degrade(c, 0, 0, 0, HORIZON, '#7fb6d2', '#a9d2d6', '#dfe6c4', '#fbe3a4', '#f8cf86'); c.fillRect(0, 0, TOUR, HAUT);
    const onde = (x, a, b, d) => Math.sin(x * TAU / TOUR * a + d) * b;
    // des nuages plats, très hauts
    [[330, 96, 190], [1180, 128, 230], [1560, 82, 150], [2310, 104, 240], [3240, 90, 200], [3640, 138, 170]].forEach(q => { const p = []; for (let i = 0; i <= 7; i++) p.push([q[0] - q[2] / 2 + q[2] * i / 7, q[1] - Math.sin(i / 7 * PI) * (i % 2 ? 25 : 13)]); alpha(c, 0.9, () => P.forme(c, r, lisse(p.concat([[q[0] + q[2] * 0.42, q[1] + 9], [q[0] - q[2] * 0.42, q[1] + 9]]), 5), '#fffdf2', '#f3ead0', 3.4)); });
    soleil(c, r, 620, 236, 84);
    // trois lignes de collines, de plus en plus vertes
    [[322, 18, 2, 0.3, 14, 5, '#b9cfb4', '#c9d8a8'], [356, 15, 3, 1.9, 9, 7, '#9cbf94', '#b3cb8c'], [392, 9, 4, 0.7, 6, 11, '#8db67c', '#b6cd84']].forEach((h, k) => { const p = [[-10, HAUT + 10]]; for (let x = 0; x <= TOUR; x += 24) p.push([x, h[0] + onde(x, h[2], h[1], h[3]) + onde(x, h[5], h[4], h[3] * 2)]); p.push([TOUR + 10, HAUT + 10]); P.forme(c, r, p, h[6], h[7], k ? 4 : 0);
      // des sapins, sur la deuxième
      if (k === 1) for (let i = 0; i < 150; i++) { const x = i * TOUR / 150 + r() * 16, y = 356 + onde(x, 3, 15, 1.9) + onde(x, 7, 9, 3.8) + 8, s = 24 + r() * 22; if (Math.sin(x * TAU / TOUR * 5 + 1) < -0.25) continue; K.shape(c, r, [[x - s * 0.34, y], [x, y - s * 1.35], [x + s * 0.34, y]], i % 3 ? '#5f9470' : '#4d8262', 2.6); } });
    // le pré, qui rejoint celui du décor
    c.fillStyle = degrade(c, 0, 408, 0, HAUT, '#a9c878', PRE, PRE); c.beginPath(); c.moveTo(0, HAUT); for (let x = 0; x <= TOUR; x += 16) c.lineTo(x, 414 + onde(x, 9, 3, 0) + onde(x, 23, 2, 1)); c.lineTo(TOUR, HAUT); c.fill(); for (let i = 0; i < 520; i++) { const x = r() * TOUR, y = 416 + r() * 26; K.line(c, r, [[x, y], [x + (r() - 0.5) * 5, y - 7 - r() * 6]], 2.4, i % 3 ? '#7fae68' : '#dbe59a', 0.4); }
    // des bouleaux, par bouquets, coupés par le haut de l'écran
    const bois = (x, n, h) => { for (let i = 0; i < n; i++) feuillage(c, r, x + i * 78 - 24, 158 - (i % 2) * 26, 78, 50, '#7fb06c', '#5d9462'); for (let i = 0; i < n; i++) bouleau(c, r, x + i * 74 + (r() - 0.5) * 18, 426 + (i % 2) * 8, h + (i % 2) * 12, 30 + (i % 3) * 6, 3 + i % 2); for (let i = 0; i < n; i++) feuillage(c, r, x + i * 78 - 6 + (r() - 0.5) * 20, 84 + (i % 2) * 26, 82, 56, '#b5d88a', '#79ad6e'); };
    bois(120, 3, 330); bois(1850, 3, 326); bois(3030, 2, 322); bois(3560, 3, 332);
    const poteau = x => { P.forme(c, r, [[x - 7, 214], [x + 7, 214], [x + 9, 438], [x - 9, 438]], '#c98a54', '#8a5637', 4.5); for (let i = 0; i < 4; i++) K.line(c, r, [[x - 7, 262 + i * 46], [x + 7, 250 + i * 46]], 7, i % 2 ? RED : BLANC, 0.3); ronde(c, r, x, 216, 21, 20, 7, 9, 2.4); };
    banquet(c, r, 1290, 436); grange(c, r, 2260, 428); maison(c, r, 2740, 430); cage(c, r, 3330, 430); poteau(790); fanions(c, r, 790, 216, 1770, 196, 46); fanions(c, r, 2010, 186, 2166, 254, 20); fanions(c, r, 2828, 246, 3030, 196, 26); fanions(c, r, 3120, 190, 3556, 200, 66);
    // une fleur ici et là, au bord du pré
    for (let i = 0; i < 100; i++) { const x = r() * TOUR, q = 5 + r() * 4; if (x < 820 || x > 1760) fleur(c, r, x, 446 + r() * 14, q, i % 4, 1.7); }
    alpha(c, 0.42, () => { c.fillStyle = degrade(c, 0, 250, 0, HORIZON, 'rgba(255,236,180,0)', 'rgba(255,232,170,0.55)', 'rgba(255,236,180,0)'); c.fillRect(0, 250, TOUR, HORIZON - 250); });
  }
  let TOUT = null; const toile = () => TOUT = TOUT || P.mk(TOUR, HAUT, x => horizon(x, K.rnd(14001)));
  // le papier de la seconde est celui de la première vu dans un miroir : aucune des deux coutures ne se voit
  function tour(c, k) { const t = P.mk(1920, HAUT, x => { if (k) { x.translate(1920, 0); x.scale(-1, 1); } x.drawImage(toile(), -1920 * k, 0); P.matiere(x, { pigment: 0.4, grain: 0.7 }); }); if (k) { c.translate(1920, 0); c.scale(-1, 1); } c.drawImage(t, 0, 0); }

  // ================================================================== LE PRÉ

  // l'herbe, en gros pinceau ; plus sombre devant
  function pre(c, r, y0) {
    c.fillStyle = degrade(c, 0, y0, 0, 1080, PRE, '#a4c67c', '#7bab6c', '#558a60'); c.fillRect(0, y0, 1920, 1080 - y0);
    for (let i = 0; i < 46; i++) { const t = Math.pow(r(), 0.8), y = lerp(y0 + 24, 1080, t), w = 120 + r() * 260, h = 8 + t * 26; alpha(c, 0.3, () => K.shape(c, r, rond(r() * 1920, y, w, h, 20), i % 2 ? '#d5e096' : '#6fa468', 0)); }
    for (let i = 0; i < 1500; i++) { const t = Math.pow(r(), 0.72), y = lerp(y0 + 14, 1078, t), x = r() * 1920, h = 7 + t * 24; K.line(c, r, [[x, y], [x + (r() - 0.5) * h * 0.9, y - h]], 2.2 + t * 1.8, ['#8dba72', '#dbe59a', '#5d9462', '#73a869'][i % 4], 0.4); }
  }
  // des touffes hautes et des fleurs au tout premier plan, dans les deux coins du bas
  function bordure(c, r) { [[0, 1], [1920, -1]].forEach(q => { for (let i = 0; i < 17; i++) { const x = q[0] + q[1] * (330 - i * 20 + r() * 16), h = (1 - Math.abs(x - q[0]) / 400) * (150 + r() * 70), w = 11 + h * 0.05, d = q[1] * h * (0.1 + r() * 0.26); P.forme(c, r, lisse([[x - w, 1096], [x - w * 0.8 + d * 0.3, 1080 - h * 0.45], [x + d, 1080 - h], [x + w * 0.8 + d * 0.45, 1080 - h * 0.45], [x + w, 1096]], 4), i % 2 ? '#7db36a' : '#5f9a60', '#3f7552', 4); } [[40, 902, 30, 0], [118, 948, 27, 1], [196, 962, 24, 2], [30, 966, 26, 3], [262, 972, 20, 1]].forEach(f => fleur(c, r, q[0] + q[1] * f[0], f[1], f[2], f[3], 4.4)); }); }

  function prairie(c, r) { c.drawImage(toile(), 0, 0); pre(c, r, HAUT - 6); bordure(c, r); P.lumiere(c, { ombre: '#2a4a6a', force: 0.04, bas: 0.14, feux: [{ x: 960, y: 640, r: 900, sy: 0.5, k: 1, c: '255,240,170', a: 0.1 }] }); P.matiere(c, { pigment: 0.4, grain: 0.7 }); P.vignette(c, 0.14, 960, 560, 900, 1350, '20,50,40'); }

  // le rond où l'on danse : l'herbe couchée (1500 x 520) ; le milieu en (750, 260), la ronde à 590 x 175
  function cercle(c, r) {
    c.save(); c.filter = 'blur(9px)'; c.lineWidth = 74; c.strokeStyle = 'rgba(236,232,166,0.8)'; c.beginPath(); c.ellipse(750, 260, 590, 175, 0, 0, TAU); c.stroke(); c.lineWidth = 34; c.strokeStyle = 'rgba(214,190,120,0.55)'; c.beginPath(); c.ellipse(750, 264, 590, 175, 0, 0, TAU); c.stroke(); c.restore();
    for (let i = 0; i < 190; i++) { const a = i * TAU / 190 + r() * 0.03, q = 0.93 + r() * 0.15, x = 750 + Math.cos(a) * 590 * q, y = 260 + Math.sin(a) * 175 * q, d = [-Math.sin(a) * 590, Math.cos(a) * 175], n = Math.hypot(d[0], d[1]), l = 9 + r() * 13; alpha(c, 0.7, () => K.line(c, r, [[x, y], [x + d[0] / n * l, y + d[1] / n * l]], 2.8, i % 3 ? '#b99a5a' : '#8aa862', 0.4)); }
  }

  // ce qui pousse dans le pré et tourne avec lui (130 x 110) : marguerites, pivoines, bleuets, champignons
  function touffe(c, r, k) {
    P.ombre(c, 65, 99, 50, 9, 0.35); for (let i = 0; i < 9; i++) { const x = 26 + i * 10, h = 34 + r() * 30, d = (i - 4) * 4; K.shape(c, r, [[x - 4, 102], [x + d * 0.5 - 2, 102 - h * 0.6], [x + d, 102 - h], [x + d * 0.6 + 4, 102 - h * 0.55], [x + 5, 102]], i % 2 ? '#5d9462' : '#86b86c', 3); }
    if (k < 3) [[38, 44, 22], [82, 32, 24], [98, 66, 17], [60, 66, 16]].forEach((q, i) => { K.line(c, r, [[q[0], q[1] + 10], [65 + (q[0] - 65) * 0.4, 100]], 3.4, FEUILLE2, 0.4); fleur(c, r, q[0], q[1], q[2], i === 2 ? 3 : k === 0 ? 1 : k === 1 ? 0 : 2, 3.8); });
    else [[46, 60, 30], [86, 74, 22], [24, 82, 15]].forEach((q, i) => { P.forme(c, r, lisse([[q[0] - q[2] * 0.24, q[1]], [q[0] + q[2] * 0.24, q[1]], [q[0] + q[2] * 0.34, 102], [q[0] - q[2] * 0.34, 102]], 3), BLANC, '#d9cba8', 3.8); P.forme(c, r, [].concat(arc(q[0], q[1], q[2], q[2] * 0.92, PI, TAU, 12), arc(q[0], q[1], q[2], q[2] * 0.26, 0, PI, 8)), '#dd4f36', '#a8302a', 4.2); if (i < 2) P.oeil(c, r, q[0], q[1] - q[2] * 0.4, q[2] * 0.42, COBALT, 0.9, { lw: 2.8 }); else K.blob(c, r, q[0], q[1] - 6, 3, 3, BLANC, 0); });
    grain(c);
  }

  // un pétale qui passe (40 x 40)
  const petale = (c, r, k) => { K.shape(c, r, lisse([[6, 34], [7, 20], [18, 8], [33, 6], [33, 20], [22, 31]], 5), ['#f08a6c', BLANC, '#f4c646'][k], 2.8); K.line(c, r, fil([[11, 30], [19, 21], [27, 13]], 3), 1.8, ['#b9442e', '#cbbf9f', '#c98a26'][k], 0.2); };

  // ================================================================== LE MÂT

  // le tronc, tressé de feuilles et de deux rubans (130 x 640)
  function mat(c, r) {
    P.forme(c, r, [[53, 30], [77, 30], [84, 640], [46, 640]], '#c98a54', '#8a5637', 6); const p = [[53, 30], [77, 30], [84, 640], [46, 640]]; dedans(c, p, () => { for (let i = 0; i < 9; i++) { const y = 40 + i * 74; K.shape(c, r, [[30, y + 46], [100, y], [100, y + 19], [30, y + 65]], '#f2c24a', 3.4); K.shape(c, r, [[30, y + 72], [100, y + 26], [100, y + 41], [30, y + 87]], COBALT, 3.4); } }); K.shape(c, r, p, null, 6);
    for (let i = 0; i < 46; i++) { const y = 44 + i * 13, s = i % 2 ? -1 : 1, x = 65 + s * 12; feuille(c, r, x, y, 28 + r() * 7, s > 0 ? -0.5 + r() * 0.3 : PI + 0.5 - r() * 0.3, i % 3 ? FEUILLE : '#8dba72', 3.4); } for (let i = 0; i < 12; i++) fleur(c, r, 65 + (i % 2 ? 19 : -19) + (r() - 0.5) * 8, 70 + i * 47, 13 + (i % 3) * 2, [1, 0, 3, 2][i % 4], 3);
    K.blob(c, r, 65, 24, 17, 17, '#f2bd45', 5.5); grain(c);
  }
  // le bras du mât et ses deux couronnes pendues (720 x 330) ; il tourne autour de son milieu, en (360, 40)
  function croix(c, r) {
    [[104, 1], [616, -1]].forEach(q => { [-44, 44].forEach(d => K.line(c, r, [[q[0] + d * 0.15, 44], [q[0] + d, 128]], 4, INK, 0.4)); ronde(c, r, q[0], 200, 84, 84, 12, 21, 4.4, 0.13); for (let i = 0; i < 3; i++) { const x = q[0] + (i - 1) * 26; const p = fil([[x, 284], [x + 7, 300], [x - 5, 314], [x + 3, 328]], 4); K.line(c, r, p, 10, INK, 0.3); K.line(c, r, p, 4.6, [RED, '#f2c24a', COBALT][i], 0.3); } });
    P.forme(c, r, carre(20, 30, 680, 20), '#c98a54', '#8a5637', 5.5); for (let i = 0; i < 40; i++) { const x = 24 + i * 17.2; feuille(c, r, x, 40, 27 + r() * 6, (i % 2 ? -1 : 1) * (0.55 + r() * 0.4) + (x > 360 ? 0 : PI), i % 3 ? FEUILLE : '#8dba72', 3.4); } for (let i = 0; i < 13; i++) fleur(c, r, 34 + i * 54, 40 + (i % 2 ? -5 : 6), 15 + (i % 3) * 3, [3, 1, 0, 2][i % 4], 3.4); grain(c);
  }
  // le pied du mât : une butte de fleurs (320 x 120)
  function pied(c, r) {
    P.ombre(c, 160, 104, 156, 16, 0.4); P.forme(c, r, [].concat(arc(160, 100, 138, 74, PI, TAU, 16), arc(160, 100, 138, 14, 0, PI, 12)), '#7fb06c', '#4d8a5a', 5.5); for (let i = 0; i < 22; i++) { const a = PI + (i + 0.5) * PI / 22; feuille(c, r, 160 + Math.cos(a) * 118, 100 + Math.sin(a) * 58, 27, a, i % 2 ? FEUILLE : '#8dba72', 3.2); }
    [[60, 88, 18, 1], [98, 66, 20, 0], [140, 52, 18, 3], [182, 54, 20, 1], [224, 68, 19, 2], [262, 90, 17, 0], [118, 96, 17, 2], [160, 84, 22, 0], [204, 98, 17, 3], [84, 106, 13, 3], [240, 108, 13, 1]].forEach(q => fleur(c, r, q[0], q[1], q[2], q[3], 3.6)); P.oeil(c, r, 160, 84, 11, '#5d8f5c', 0.95, { lw: 2.8 }); grain(c);
  }

  // la couronne du Sacre : de l'or sous les fleurs, un œil devant (280 x 224)
  function couronne(c, r) {
    c.translate(10, 4); P.forme(c, r, [].concat(arc(130, 146, 104, 28, PI, TAU, 14)), '#8a5a26', '#6b4220', 6); const p = [[24, 58], [58, 92], [80, 26], [108, 82], [130, 8], [152, 82], [180, 26], [202, 92], [236, 58], [232, 150]].concat(arc(130, 150, 102, 32, 0, PI, 14)); P.forme(c, r, p, '#ffdc6c', '#dd9a2c', 8); K.line(c, r, arc(130, 128, 102, 30, 0.08, PI - 0.08, 14), 5, '#b97a22', 0.6);
    [[24, 54], [80, 24], [130, 12], [180, 24], [236, 54]].forEach((q, i) => fleur(c, r, q[0] + (i === 0 ? 4 : i === 4 ? -4 : 0), q[1] + 6, 19, [0, 1, 2, 1, 0][i], 4)); for (let i = 0; i < 13; i++) { const a = PI - (i + 0.5) * PI / 13; feuille(c, r, 130 + Math.cos(a) * 100, 158 + Math.sin(a) * 28, 26, a + (i % 2 ? 0.9 : -0.9), i % 2 ? FEUILLE : '#8dba72', 3.6); } [0.9, 0.7, 0.3, 0.1].forEach((t, i) => fleur(c, r, 130 + Math.cos(PI * t) * 100, 158 + Math.sin(PI * t) * 28, 16, [3, 0, 1, 3][i], 3.8));
    K.blob(c, r, 130, 122, 32, 27, BLANC, 5.5); P.oeil(c, r, 130, 122, 25, RED, 0.95, { lw: 4.2 }); grain(c);
  }

  // ================================================================== LA GUIRLANDE : des bouquets qui ont chacun un œil (140 x 124) ; ouvert : ils ont vu des pattes

  function bouquet(c, r, k, ouvert) {
    for (let i = 0; i < 13; i++) { const a = i * TAU / 13; feuille(c, r, 70 + Math.cos(a) * 30, 62 + Math.sin(a) * 26, 34, a + (i % 2 ? 0.25 : -0.25), i % 2 ? FEUILLE : '#8dba72', 4); }
    const n = 7; for (let i = 0; i < n; i++) { const a = i * TAU / n - PI / 2 + k * 0.4; fleur(c, r, 70 + Math.cos(a) * 41, 62 + Math.sin(a) * 34, 19, (i + k) % 4, 4); }
    K.blob(c, r, 70, 62, 33, 29, ['#e8654c', '#f4c646', '#7ba0dc'][k], 5); P.oeil(c, r, 70, 62, 27, [COBALT, '#a8302a', '#8a5230'][k], ouvert ? 1.02 : 0.42, { lw: 4.4 }); if (!ouvert) K.line(c, r, arc(70, 60, 25, 16, PI * 1.1, PI * 1.9, 9), 3.6, INK, 0.3); grain(c);
  }

  // ================================================================== LES DANSEURS

  const JAMBES = { rat: ['#c2412b', '#2f55a4'], crapaud: ['#4d7d58', '#4d7d58'], hibou: ['#e2a93a', '#e2a93a'], serpent: ['#2f55a4', '#2f55a4'], poisson: ['#c2412b', '#c2412b'], chien: ['#e4c096', '#e4c096'] };
  // le corps d'un danseur : sa carte (190 x 290), le nom sera caché sous la jupe
  function danseur(c, r, im) { c.save(); c.drawImage(im, 0, 0, 512, 800, 6, 6, 178, 278); c.restore(); K.shape(c, r, carre(6, 6, 178, 278), null, 7); }
  // une jambe et son sabot (80 x 120) ; elle tourne autour de la hanche, en (40, 12) ; k : la gauche ou la droite
  function jambe(c, r, h, k) {
    const col = JAMBES[h][k]; K.line(c, r, [[40, 12], [40, 82]], 27, INK, 0.5); K.line(c, r, [[40, 12], [40, 82]], 16, col, 0.5); K.line(c, r, [[40, 56], [40, 78]], 18, BLANC, 0.3); [62, 70].forEach((y, i) => K.line(c, r, [[32, y], [48, y]], 3, i ? COBALT : RED, 0.2));
    P.forme(c, r, lisse([[25, 82], [52, 80], [66, 92], [74, 100], [68, 110], [26, 112], [22, 98]], 4), '#e8b26c', '#a8662f', 6); K.line(c, r, [[34, 96], [54, 95]], 3.2, '#7a4a2c', 0.3); grain(c);
  }
  // la jupe blanche brodée, la même pour toute la table (260 x 110)
  function jupe(c, r) {
    const p = lisse([[44, 8], [130, 4], [216, 8], [236, 48], [252, 88], [222, 98], [190, 91], [160, 103], [130, 95], [100, 103], [70, 91], [38, 98], [8, 88], [24, 48]], 4); P.forme(c, r, p, '#fffdf6', '#dcd9ca', 6.5); dedans(c, p, () => { [[88, 10, 62, 96], [130, 10, 130, 96], [172, 10, 198, 96]].forEach(q => K.line(c, r, [[q[0], q[1] + 22], [q[2], q[3]]], 3.4, '#c9c0a8', 0.5)); K.line(c, r, fil([[14, 62], [70, 70], [130, 66], [190, 70], [246, 62]], 5), 7, RED, 0.4); K.line(c, r, fil([[8, 74], [70, 82], [130, 78], [190, 82], [252, 74]], 5), 3.6, COBALT, 0.4); });
    [[62, 44], [130, 42], [198, 44]].forEach(q => { P.oeil(c, r, q[0], q[1], 12, COBALT, 0.95, { lw: 3 }); [-1, 1].forEach(s => K.line(c, r, [[q[0] + s * 17, q[1]], [q[0] + s * 25, q[1]]], 3.4, RED, 0.2)); }); K.shape(c, r, p, null, 6.5); grain(c);
  }
  // la couronne de feuilles posée sur la carte (250 x 90) : les trois fleurs sont à part, une par vie
  function coiffe(c, r) { feuille(c, r, 146, 40, 44, PI + 0.5, FEUILLE, 4); feuille(c, r, 104, 40, 44, -0.5, '#8dba72', 4); feuille(c, r, 148, 48, 46, PI - 0.4, '#8dba72', 4); feuille(c, r, 102, 48, 46, 0.4, FEUILLE, 4); for (let k = 0; k < 2; k++) for (let i = 0; i < 17; i++) { const j = i < 9 ? 8 - i : i, t = (j + 0.5) / 17, x = lerp(42, 208, t), y = 60 - Math.sin(t * PI) * 20; feuille(c, r, x, y, 33 + r() * 6, (t < 0.5 ? PI : 0) + (k ? 1 : -1) * (0.35 + r() * 0.45) * (t < 0.5 ? -1 : 1), (i + k) % 3 ? FEUILLE : '#8dba72', 4); } [[44, 60], [86, 72], [164, 72], [206, 60]].forEach((q, i) => fleur(c, r, q[0], q[1], 10, 3 - i % 2 * 2, 3)); grain(c); }
  // une grande fleur : une vie (120 x 120) ; la même, énorme, pour le rideau (400 x 400)
  const vie = (c, r, k) => { fleur(c, r, 60, 60, 50, k, 7, 0.1); grain(c); }, grande = (c, r, k) => { fleur(c, r, 200, 200, 182, k, 13, 0.1); grain(c); };
  // il dort (70 x 80)
  function dodo(c, r) { const p = [[10, 8], [60, 8], [60, 24], [32, 56], [62, 56], [62, 72], [8, 72], [8, 56], [37, 24], [10, 24]]; P.forme(c, r, p, '#fffdf6', '#dfe6ee', 5.5); }

  // ================================================================== CEUX QUI DANSENT DERRIÈRE

  // un ange en robe blanche, une fleur à la place de la tête (300 x 370) ; pose 1 : les bras en l'air
  function ange(c, r, k, pose) {
    P.ombre(c, 150, 354, 92, 12, 0.4); [-1, 1].forEach(s => { K.line(c, r, [[150 + s * 26, 318], [150 + s * 28, 346]], 15, INK, 0.3); K.line(c, r, [[150 + s * 26, 318], [150 + s * 28, 344]], 7, CHAIR, 0.3); P.forme(c, r, lisse([[150 + s * 18, 342], [150 + s * 36, 340], [150 + s * 54, 352], [150 + s * 18, 358]], 3), '#e8b26c', '#a8662f', 4.5); });
    // deux petites ailes, repliées
    [-1, 1].forEach(s => { for (let i = 0; i < 3; i++) K.shape(c, r, lisse([[150 + s * 24, 178 + i * 8], [150 + s * (64 + i * 3), 160 + i * 24], [150 + s * (78 - i * 4), 190 + i * 26], [150 + s * 34, 216 + i * 14]], 4), i % 2 ? '#efe8d8' : BLANC, 4); });
    const mains = [-1, 1].map(s => pose ? [150 + s * 98, 74] : [150 + s * 140, 214]); [-1, 1].forEach((s, i) => { const m = mains[i], q = pose ? [150 + s * 78, 118] : [150 + s * 104, 200]; K.line(c, r, [q, m], 19, INK, 0.3); K.line(c, r, [q, m], 10, CHAIR, 0.3); K.blob(c, r, m[0], m[1], 11, 10, CHAIR, 4.4); P.forme(c, r, pose ? lisse([[150 + s * 22, 168], [150 + s * 52, 124], [150 + s * 74, 96], [150 + s * 100, 116], [150 + s * 74, 158], [150 + s * 40, 208]], 4) : lisse([[150 + s * 24, 162], [150 + s * 60, 168], [150 + s * 108, 186], [150 + s * 112, 218], [150 + s * 62, 214], [150 + s * 28, 204]], 4), BLANC, '#e4dcc8', 5.5); K.line(c, r, pose ? [[150 + s * 70, 104], [150 + s * 92, 122]] : [[150 + s * 101, 186], [150 + s * 104, 214]], 5, RED, 0.3); });
    const p = lisse([[122, 156], [178, 156], [192, 206], [206, 262], [232, 318], [190, 332], [150, 324], [110, 332], [68, 318], [94, 262], [108, 206]], 4); P.forme(c, r, p, '#fffdf6', '#dfd8c8', 6); dedans(c, p, () => { K.line(c, r, fil([[70, 292], [110, 304], [150, 298], [190, 304], [230, 292]], 5), 7, RED, 0.4); K.line(c, r, fil([[66, 306], [110, 318], [150, 312], [190, 318], [234, 306]], 5), 3.6, COBALT, 0.4); [[130, 170, 116, 286], [172, 170, 184, 286]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 3, '#d3c9b0', 0.6)); }); K.shape(c, r, p, null, 6);
    [[150, 268, 15, 0], [122, 252, 9, 1], [180, 254, 9, 1], [150, 232, 10, 1], [150, 196, 12, 0]].forEach(q => P.oeil(c, r, q[0], q[1], q[2], q[3] ? '#c97a2c' : COBALT, 0.95, { lw: 3 })); K.line(c, r, [[116, 216], [184, 216]], 8, k === 1 ? COBALT : RED, 0.4);
    // la tête : une grande fleur, et l'œil au milieu
    K.line(c, r, [[150, 158], [150, 130]], 17, INK, 0.2); K.line(c, r, [[150, 158], [150, 130]], 8, FEUILLE, 0.2); for (let i = 0; i < 5; i++) feuille(c, r, 150, 148, 32, PI * 0.1 + i * PI * 0.2, FEUILLE, 3.4); fleur(c, r, 150, 88, 66, [1, 3, 0][k], 5.6, 0.2 + k * 0.5); K.blob(c, r, 150, 88, 30, 27, BLANC, 5); P.oeil(c, r, 150, 88, 24, ['#5d8f5c', '#7d5fb0', COBALT][k], 0.98, { lw: 4 }); grain(c);
  }

  // l'ours, dont personne ne parle (300 x 370) : un costume cousu main ; dans la gueule, deux yeux. k : 0 il regarde devant lui, 1 il regarde à droite
  function ours(c, r, k) {
    const c0 = '#a8713f', c1 = '#6f4428', d = k ? 24 : 0; P.ombre(c, 150, 354, 100, 13, 0.45); [-1, 1].forEach(s => { P.forme(c, r, lisse([[150 + s * 14, 292], [150 + s * 54, 288], [150 + s * 60, 336], [150 + s * 68, 354], [150 + s * 20, 356], [150 + s * 12, 330]], 4), c0, c1, 6); [30, 42, 54].forEach(x => K.line(c, r, [[150 + s * x, 346], [150 + s * (x + 2), 354]], 3, INK, 0.2)); });
    [-1, 1].forEach(s => { P.forme(c, r, lisse([[150 + s * 42, 170], [150 + s * 88, 172], [150 + s * 130, 190], [150 + s * 142, 214], [150 + s * 124, 230], [150 + s * 82, 218], [150 + s * 48, 218]], 4), c0, c1, 6); K.blob(c, r, 150 + s * 132, 212, 10, 10, '#e2b88a', 0); });
    const p = lisse([[106, 158], [194, 158], [218, 214], [222, 276], [196, 320], [150, 328], [104, 320], [78, 276], [82, 214]], 4); P.forme(c, r, p, c0, c1, 6.5); K.blob(c, r, 150 + d * 0.4, 250, 42, 50, '#d9a974', 5); K.line(c, r, fil([[150 + d * 0.4, 166], [152 + d * 0.4, 210], [150 + d * 0.4, 302]], 5), 3.6, INK, 0.4); for (let i = 0; i < 8; i++) K.line(c, r, [[141 + d * 0.4, 178 + i * 17], [160 + d * 0.4, 182 + i * 17]], 3.6, INK, 0.4);
    [[104, 236, -0.4], [200, 288, 0.3]].forEach(q => at(c, q[0], q[1], 1, () => { K.shape(c, r, carre(-13, -11, 26, 22), '#c2412b', 3.6); [[-13, -4], [13, 3], [-4, -11], [5, 11]].forEach(e => K.line(c, r, [[e[0] - 4, e[1]], [e[0] + 4, e[1]]], 2.4, INK, 0.2)); }, q[2]));
    // la tête : trop grande, trop ronde ; un œil de verre, un bouton
    [-1, 1].forEach(s => { K.blob(c, r, 150 + s * 52 + d * 0.3, 52, 23, 23, c0, 6); K.blob(c, r, 150 + s * 52 + d * 0.3, 54, 11, 11, '#d9a974', 0); }); P.forme(c, r, lisse([[84, 104], [96, 58], [150, 38], [204, 58], [216, 104], [198, 150], [150, 168], [102, 150]], 5), c0, c1, 6.5);
    const mx = 150 + d * 1.5; P.forme(c, r, lisse([[mx - 42, 122], [mx - 30, 98], [mx, 92], [mx + 30, 98], [mx + 42, 122], [mx + 28, 150], [mx, 158], [mx - 28, 150]], 4), '#e2b88a', '#c08e58', 5.5); K.shape(c, r, lisse([[mx - 15 + d * 0.3, 96], [mx + 15 + d * 0.3, 96], [mx + 9 + d * 0.3, 110], [mx - 9 + d * 0.3, 110]], 3), INK, 0);
    K.shape(c, r, lisse([[mx - 27, 124], [mx, 119], [mx + 27, 124], [mx + 18, 145], [mx, 150], [mx - 18, 145]], 4), '#2a1a24', 4.4); [-9, 9].forEach(x => P.oeil(c, r, mx + x + d * 0.2, 134, 6.5, OCRE, 0.95, { lw: 1.4, dx: k ? 0.3 : 0 })); [-18, 18].forEach(x => K.shape(c, r, [[mx + x - 4, 122], [mx + x + 4, 122], [mx + x, 131]], BLANC, 2));
    K.blob(c, r, 118 + d, 86, 12, 12, BLANC, 4); K.blob(c, r, 118 + d + (k ? 4 : 0), 86, 6, 6, INK, 0); K.blob(c, r, 182 + d * 0.8, 86, 11, 11, '#f2bd45', 4); [[-3, -3], [3, -3], [-3, 3], [3, 3]].forEach(q => K.blob(c, r, 182 + d * 0.8 + q[0], 86 + q[1], 1.8, 1.8, INK, 0));
    // sa couronne à lui, de travers
    at(c, 150 + d * 0.3, 44, 1, () => { for (let i = 0; i < 9; i++) feuille(c, r, -52 + i * 13, 4 - Math.sin(i / 8 * PI) * 12, 24, (i < 4 ? PI : 0) + (i % 2 ? 0.7 : -0.7), i % 2 ? FEUILLE : '#8dba72', 3.4); [[-38, -2, 13, 1], [-13, -11, 15, 0], [14, -10, 14, 3], [38, 0, 13, 2]].forEach(q => fleur(c, r, q[0], q[1], q[2], q[3], 3.4)); }, 0.13); grain(c);
  }

  // ================================================================== MON RUBAN

  // la bobine (170 x 170) : elle se rembobine, puis je peux tirer
  function bobine(c, r) {
    K.shape(c, r, rond(85, 85, 74, 74, 44), '#c98a54', 7); K.line(c, r, ferme(rond(85, 85, 64, 64, 40)), 3, '#8a5637', 0.6); K.shape(c, r, rond(85, 85, 53, 53, 40), '#e05a40', 6); [42, 31].forEach(q => K.line(c, r, ferme(rond(85, 85, q, q, 34)), 3.6, '#97302a', 0.7)); K.blob(c, r, 85, 85, 19, 19, '#e8b26c', 5.5); P.oeil(c, r, 85, 85, 13, COBALT, 0.95, { lw: 3 }); for (let i = 0; i < 8; i++) { const p = pol(85, 85, 64, i * TAU / 8 + 0.2); K.blob(c, r, p[0], p[1], 3.2, 3.2, BLANC, 0); } grain(c);
  }
  // un ruban et la patte qui le tire, pour la page des résultats (300 x 280)
  function ruban(c, r) {
    const haut = [[12, 44], [62, 78], [104, 40], [152, 86], [196, 62], [226, 92]], l = 34, pli = i => [haut[i], haut[i + 1], [haut[i + 1][0], haut[i + 1][1] + l], [haut[i][0], haut[i][1] + l]]; [1, 3].forEach(i => P.forme(c, r, pli(i), '#a8302a', '#8a2524', 6)); [0, 2, 4].forEach(i => { P.forme(c, r, pli(i), '#ee7257', '#d0432e', 6); const q = pli(i); [7, l - 7].forEach(d => K.line(c, r, [[q[0][0] + 3, q[0][1] + d], [q[1][0] - 3, q[1][1] + d]], 3, '#ffd45e', 0.3)); });
    P.forme(c, r, lisse([[206, 72], [250, 60], [288, 78], [294, 128], [270, 160], [226, 156], [202, 122]], 4), CHAIR, '#cf9a72', 7); [[212, 84], [206, 106], [212, 128]].forEach(q => K.blob(c, r, q[0], q[1], 19, 11, CHAIR, 5)); P.forme(c, r, [[262, 150], [300, 140], [300, 262], [236, 274]], BLANC, '#ddd5c0', 6.5); K.line(c, r, [[256, 174], [298, 166]], 7, RED, 0.4); K.line(c, r, [[250, 190], [298, 181]], 4, COBALT, 0.4);
    [[96, 196, 36, 0], [46, 226, 25, 1], [152, 232, 28, 3]].forEach(q => { feuille(c, r, q[0], q[1], q[2] * 1.5, 0.6 + q[3], FEUILLE, 4); feuille(c, r, q[0], q[1], q[2] * 1.5, 2.8 - q[3] * 0.3, '#8dba72', 4); fleur(c, r, q[0], q[1], q[2], q[3], 5); }); grain(c);
  }

  // ================================================================== LA FIN : la couronne, la robe, et l'ours

  // devant la maison jaune ; les anges ont les bras en l'air. Tout ce qui compte est au-dessus de 700 : la phrase de la fin passe dessous
  function fin(c, r) {
    c.fillStyle = degrade(c, 0, 0, 0, 520, '#7fb6d2', '#b9dad2', '#f3e6b6', '#fbd68c'); c.fillRect(0, 0, 1920, 560); for (let i = 0; i < 22; i++) { const a = PI + (i + 0.5) * PI / 22; alpha(c, 0.32, () => { c.fillStyle = '#fff3c0'; chemin(c, [[960, 470], pol(960, 470, 1300, a - 0.035), pol(960, 470, 1300, a + 0.035)]); c.fill(); }); }
    const p = [[-10, 560]]; for (let x = -10; x <= 1930; x += 40) p.push([x, 432 + Math.sin(x / 170) * 16 + Math.sin(x / 61) * 5]); p.push([1930, 560]); P.forme(c, r, p, '#9cbf94', '#b3cb8c', 4.5);
    pre(c, r, 520); [[100, 0], [1820, 0]].forEach(q => feuillage(c, r, q[0], 206, 150, 74, '#7fb06c', '#5d9462')); [[36, 40], [140, 34], [1786, 34], [1888, 40]].forEach((q, i) => { P.ombre(c, q[0], 560 + (i % 3 ? 0 : 14), 60, 12, 0.35); bouleau(c, r, q[0], 560 + (i % 3 ? 0 : 14), 440, q[1], 5); }); [[52, 124], [168, 150], [1752, 150], [1872, 124]].forEach(q => feuillage(c, r, q[0], q[1], 124, 78, '#b5d88a', '#79ad6e'));
    P.ombre(c, 960, 566, 360, 26, 0.4); at(c, 960, 566, 1.72, () => maison(c, r, 0, 0)); for (let i = 0; i < 34; i++) { const x = 660 + i * 18 + r() * 8; if (x > 890 && x < 1030) continue; K.shape(c, r, [[x - 6, 578], [x - 3, 560], [x + (r() - 0.5) * 12, 542 - r() * 12], [x + 4, 560], [x + 7, 578]], i % 2 ? '#7db36a' : '#5d9462', 3); }
    // la haie des anges, de chaque côté
    [[300, 632, 0.72, 0], [470, 610, 0.66, 1], [622, 592, 0.6, 2], [1298, 592, 0.6, 1], [1450, 610, 0.66, 0]].forEach(q => at(c, q[0], q[1], q[2], () => { const t = P.mk(300, 370, x => ange(x, K.rnd(14400 + q[0]), q[3], 1)); c.drawImage(t, -150, -356); }));
    bordure(c, r); for (let i = 0; i < 70; i++) { const t = Math.pow(r(), 0.8); fleur(c, r, r() * 1920, 640 + t * 340, 7 + t * 14, i % 4, 2.2 + t * 1.6); }
    P.lumiere(c, { ombre: '#2a4a6a', force: 0.05, bas: 0.12, feux: [{ x: 960, y: 420, r: 900, k: 1, c: '255,236,160', a: 0.14 }] }); P.matiere(c, { pigment: 0.4, grain: 0.7 }); P.vignette(c, 0.14, 960, 480, 860, 1330, '20,50,40');
  }

  // la robe : une montagne de fleurs (900 x 520) ; la carte sort par le haut, en (450, 60). dos : ce qui passe derrière la carte
  function robe(c, r, dos) {
    if (dos) { P.forme(c, r, lisse([[320, 110], [380, 40], [450, 20], [520, 40], [580, 110], [600, 200], [300, 200]], 4), '#5d9462', '#3f7552', 6); for (let i = 0; i < 9; i++) { const a = PI * 1.04 + i * PI * 0.92 / 8; feuille(c, r, 450 + Math.cos(a) * 118, 130 + Math.sin(a) * 92, 46, a, i % 2 ? FEUILLE : '#8dba72', 5); } grain(c); return; }
    const bord = t => { const u = Math.pow(t, 0.62); return [lerp(118, 404, u), lerp(74, 506, t)]; }; const g = [], d = []; for (let i = 0; i <= 14; i++) { const q = bord(i / 14); d.push([450 + q[0], q[1]]); g.unshift([450 - q[0], q[1]]); } P.forme(c, r, d.concat(g), '#7fb06c', '#3f7552', 8);
    // du haut vers le bas, chaque rang passe devant celui d'avant
    const F = []; for (let j = 0; j < 9; j++) { const t = (j + 0.35) / 9, q = bord(t), n = Math.round(4 + j * 1.55), s = 25 + j * 3.4; for (let i = 0; i <= n; i++) F.push([450 + (i / n * 2 - 1) * (q[0] - s * 0.4) + (r() - 0.5) * 12, q[1] + (r() - 0.5) * 16 + 4, s * (0.86 + r() * 0.3)]); if (j === 0) for (let i = 0; i < 8; i++) F.push([450 + (i / 7 * 2 - 1) * 122, 74 + (i % 2) * 9, 22 + (i % 3) * 3]); }
    F.forEach((q, i) => { if (i % 2 === 0) { const a = r() * TAU; feuille(c, r, q[0], q[1], q[2] * 1.5, a, i % 4 ? FEUILLE : '#8dba72', 4); feuille(c, r, q[0], q[1], q[2] * 1.5, a + 2.2, FEUILLE, 4); } fleur(c, r, q[0], q[1], q[2], [1, 0, 3, 1, 2, 0, 1, 3, 2][i % 9], 4.6); }); [[300, 250, 17], [560, 200, 15], [660, 356, 20], [236, 404, 20], [452, 330, 18]].forEach((q, i) => { K.blob(c, r, q[0], q[1], q[2] * 1.35, q[2] * 1.2, BLANC, 4.6); P.oeil(c, r, q[0], q[1], q[2], [COBALT, '#a8302a', '#5d8f5c', '#7d5fb0', '#c97a2c'][i], 0.96, { lw: 3.8 }); }); grain(c);
  }

  // le costume de l'ours, assis, la gueule grande ouverte (440 x 550) ; la tête de celui qui est dedans : un rond de 150, au milieu de la gueule, en (220, 206)
  function costume(c, r) {
    const c0 = '#a8713f', c1 = '#6f4428'; c.translate(0, 30); P.ombre(c, 220, 500, 200, 18, 0.45); const p = lisse([[132, 250], [308, 250], [352, 330], [362, 430], [320, 490], [220, 502], [120, 490], [78, 430], [88, 330]], 4); P.forme(c, r, p, c0, c1, 8); K.blob(c, r, 220, 398, 78, 84, '#d9a974', 6); K.line(c, r, [[220, 296], [220, 480]], 4.4, INK, 0.5); for (let i = 0; i < 10; i++) K.line(c, r, [[208, 306 + i * 18], [233, 311 + i * 18]], 4.4, INK, 0.4);
    // les jambes vers nous, les bras qui pendent
    [-1, 1].forEach(s => { P.forme(c, r, lisse([[220 + s * 70, 412], [220 + s * 138, 404], [220 + s * 182, 440], [220 + s * 186, 492], [220 + s * 134, 510], [220 + s * 74, 500]], 4), c0, c1, 8); K.blob(c, r, 220 + s * 140, 466, 27, 25, '#e2b88a', 5); [-15, 0, 15].forEach(x => K.blob(c, r, 220 + s * 140 + x, 434 + Math.abs(x) * 0.25, 7, 7, '#e2b88a', 3.4)); P.forme(c, r, lisse([[220 + s * 92, 262], [220 + s * 138, 280], [220 + s * 166, 344], [220 + s * 158, 404], [220 + s * 124, 402], [220 + s * 112, 346]], 4), c0, c1, 8); });
    [[122, 372, -0.3], [318, 300, 0.4]].forEach(q => at(c, q[0], q[1], 1, () => { K.shape(c, r, carre(-18, -15, 36, 30), RED, 4.4); [[-18, -5], [18, 4], [-5, -15], [6, 15]].forEach(e => K.line(c, r, [[e[0] - 5, e[1]], [e[0] + 5, e[1]]], 3, INK, 0.2)); }, q[2]));
    // la tête, renversée en arrière : la gueule est un trou
    [-1, 1].forEach(s => { K.blob(c, r, 220 + s * 116, 62, 33, 32, c0, 7); K.blob(c, r, 220 + s * 116, 64, 16, 16, '#d9a974', 0); }); P.forme(c, r, lisse([[74, 160], [88, 78], [150, 32], [220, 20], [290, 32], [352, 78], [366, 160], [336, 246], [280, 288], [220, 298], [160, 288], [104, 246]], 5), c0, c1, 8);
    P.forme(c, r, rond(220, 176, 106, 100, 44), '#e2b88a', '#c08e58', 7); K.shape(c, r, rond(220, 178, 86, 84, 44), '#2a1a24', 6); K.shape(c, r, lisse([[190, 74], [250, 74], [238, 96], [220, 104], [202, 96]], 4), INK, 0); [[158, 62], [282, 62]].forEach((q, i) => { K.blob(c, r, q[0], q[1], 19, 19, i ? '#f2bd45' : BLANC, 5); if (i) [[-5, -5], [5, -5], [-5, 5], [5, 5]].forEach(e => K.blob(c, r, q[0] + e[0], q[1] + e[1], 2.8, 2.8, INK, 0)); else K.blob(c, r, q[0] + 4, q[1] - 5, 8, 8, INK, 0); });
    at(c, 220, 22, 1.35, () => { for (let i = 0; i < 9; i++) feuille(c, r, -52 + i * 13, 8 - Math.sin(i / 8 * PI) * 12, 24, (i < 4 ? PI : 0) + (i % 2 ? 0.7 : -0.7), i % 2 ? FEUILLE : '#8dba72', 3.4); [[-38, 4, 13, 1], [-13, -2, 14, 0], [14, -2, 14, 3], [38, 5, 13, 2]].forEach(q => fleur(c, r, q[0], q[1], q[2], q[3], 3.4)); }, 0.06); grain(c);
  }
  // ses dents, par-dessus celui qui est dedans (200 x 190) : le milieu en (100, 95)
  function crocs(c, r) { [[-62, -58, 0.7], [-32, -76, 0.3], [32, -76, -0.3], [62, -58, -0.7], [-56, 62, 2.5], [-24, 78, 2.9], [24, 78, -2.9], [56, 62, -2.5]].forEach(q => at(c, 100 + q[0], 95 + q[1], 1, () => K.shape(c, r, lisse([[-10, -7], [10, -7], [5, 9], [0, 20], [-5, 9]], 3), BLANC, 4.4), -q[2])); }

  Object.assign(window.minijeux, { SACRE: { HAUT, TOUR }, prairieSacre: prairie, tourSacre: tour, cercleSacre: cercle, touffeSacre: touffe, petaleSacre: petale, matSacre: mat, croixSacre: croix, piedSacre: pied, couronneSacre: couronne, bouquetSacre: bouquet, danseurSacre: danseur, jambeSacre: jambe, jupeSacre: jupe, coiffeSacre: coiffe, vieSacre: vie, grandeSacre: grande, dodoSacre: dodo, angeSacre: ange, oursSacre: ours, bobineSacre: bobine, rubanSacre: ruban, finSacre: fin, robeSacre: robe, costumeSacre: costume, crocsSacre: crocs });
})();
