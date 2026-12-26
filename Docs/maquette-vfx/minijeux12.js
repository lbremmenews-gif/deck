// Les événements en mini-jeux, lot 12 (demande de Loïc du 24 décembre 2026, 13 h 20) : La Chaîne Fantôme, clin d'œil à Poltergeist. Suite de minijeux11.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames12.cs. Règles : Rules/Flow/LiveGame12.cs.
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
  const arrondi = (x0, y0, x1, y1, q, n) => [].concat(arc(x1 - q, y0 + q, q, q, -PI / 2, 0, n || 8), arc(x1 - q, y1 - q, q, q, 0, PI / 2, n || 8), arc(x0 + q, y1 - q, q, q, PI / 2, PI, n || 8), arc(x0 + q, y0 + q, q, q, PI, PI * 1.5, n || 8));
  const chemin = (c, pts) => { c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); };
  const dedans = (c, pts, fn) => { c.save(); chemin(c, pts); c.clip(); fn(); c.restore(); };
  const carre = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]];
  const grain = c => P.matiere(c, { atop: true, pigment: 0.34, grain: 0.5 });

  // la vitre de la télé, comme dans les règles (LiveChaine.Left, Top, W, H)
  const VX = 295, VY = 140, VW = 1100, VH = 700, BOIS = '#a5633a', BOIS2 = '#6d3d2a';

  // ================================================================== LE SALON : une grande télé en bois, une table de cuisine, un fauteuil, la nuit
  // le papier peint des années soixante-dix : des ronds dans des ronds
  function papier(c, r, x0, x1, y0, y1, pale) {
    dedans(c, carre(x0, y0, x1 - x0, y1 - y0), () => {
      c.fillStyle = degrade(c, 0, y0, 0, y1, pale ? '#e9c07a' : '#e2a14b', pale ? '#cf9a5a' : '#c67d3d'); c.fillRect(x0, y0, x1 - x0, y1 - y0); const q = 118;
      for (let j = 0; j < 9; j++) for (let i = -1; i < (x1 - x0) / q + 1; i++) {
        const x = x0 + (i + (j % 2 ? 0.5 : 0)) * q + 20, y = y0 + j * q * 0.88 + 30; alpha(c, pale ? 0.3 : 0.85, () => { [[50, '#c9552f'], [37, '#f0d5a0'], [25, '#8a4a30'], [12, '#eab04c']].forEach(k => K.blob(c, r, x, y, k[0], k[0], k[1], 0)); K.line(c, r, ferme(rond(x, y, 50, 50, 30)), 2.6, '#6d3428', 0.6); });
      }
    });
  }
  function lambris(c, r, x0, x1, y0, y1) {
    P.forme(c, r, carre(x0, y0, x1 - x0, y1 - y0), '#96603d', '#633a2c', 6); for (let x = x0 + 40; x < x1; x += 46) K.line(c, r, [[x, y0 + 16], [x, y1]], 4, '#3c2220', 1); P.forme(c, r, carre(x0 - 6, y0 - 10, x1 - x0 + 12, 24), '#c98a54', '#96603d', 6);
  }
  function moquette(c, r, vide) {
    const sol = [[-20, 892], [1940, 892], [1940, 1100], [-20, 1100]]; P.forme(c, r, sol, '#a8617a', '#6b3a5c', 7); alpha(c, 0.4, () => { for (let i = 0; i < 260; i++) { const y = 902 + r() * 175, x = r() * 1920; K.line(c, r, arc(x, y, 5, 4, PI * (0.9 + r() * 0.3), PI * 2.1, 4), 3, i % 3 ? '#5a2f50' : '#d693a4', 0.3); } });
    // le tapis tressé, devant la télé (plus de tapis quand elle a tout avalé : juste sa trace, plus claire)
    if (vide) { alpha(c, 0.35, () => K.blob(c, r, 850, 1012, 760, 92, '#e0a0ac', 0)); return; }
    P.ombre(c, 850, 1022, 800, 104, 0.35); [[760, 92, '#e0a94e'], [690, 80, '#c9552f'], [610, 68, '#f0d5a0'], [520, 56, '#5b86c4'], [420, 43, '#f0d5a0'], [310, 30, '#c9552f'], [190, 17, '#e0a94e']].forEach((k, i) => { K.blob(c, r, 850, 1012, k[0], k[1], k[2], i ? 4 : 8); const n = Math.round(k[0] / 9); alpha(c, 0.45, () => { for (let q = 0; q < n; q++) { const a = q * TAU / n, u = [850 + Math.cos(a) * (k[0] - 9), 1012 + Math.sin(a) * (k[1] - 2)], v = [850 + Math.cos(a + 0.035) * (k[0] - 48), 1012 + Math.sin(a + 0.035) * (k[1] - 9)]; K.line(c, r, [u, v], 2.6, INK, 0.3); } }); });
  }
  // l'arbre tordu derrière la vitre, une branche comme une main
  function fenetre(c, r, nue) {
    const x0 = 1700, y0 = 104, x1 = 1896, y1 = 404; P.forme(c, r, carre(x0 - 20, y0 - 20, x1 - x0 + 40, y1 - y0 + 40), '#c98a54', '#7c4a30', 7);
    dedans(c, carre(x0, y0, x1 - x0, y1 - y0), () => {
      c.fillStyle = degrade(c, 0, y0, 0, y1, '#1b2a63', '#3f6ba4', '#86a9c4'); c.fillRect(x0, y0, 300, 400); P.halo(c, 1764, 176, 130, '240,236,200', 0.5); K.blob(c, r, 1764, 176, 34, 34, '#f8edc4', 5);
      const t = (p, w) => { const f = fil(p, 6), g = [], d = []; f.forEach((q, i) => { const a = f[Math.max(0, i - 1)], b = f[Math.min(f.length - 1, i + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, k = w * (1 - 0.86 * i / f.length); g.push([q[0] - (b[1] - a[1]) / l * k, q[1] + (b[0] - a[0]) / l * k]); d.unshift([q[0] + (b[1] - a[1]) / l * k, q[1] - (b[0] - a[0]) / l * k]); }); K.shape(c, r, g.concat(d), '#2b2030', 4); };
      t([[1880, 430], [1862, 340], [1880, 250], [1846, 170], [1862, 96]], 26); t([[1872, 268], [1830, 246], [1796, 262], [1764, 238]], 13); [[1764, 238, 1734, 226], [1770, 240, 1738, 250], [1776, 244, 1752, 272], [1786, 252, 1776, 284], [1778, 240, 1762, 208]].forEach(k => t([[k[0], k[1]], [lerp(k[0], k[2], 0.5), lerp(k[1], k[3], 0.5) - 5], [k[2], k[3]]], 5)); t([[1856, 188], [1820, 160], [1806, 120]], 9); t([[1868, 320], [1900, 300]], 9);
      P.oeil(c, r, 1868, 306, 13, OCRE, 0.8, { lw: 3.4 });
      for (let i = 0; i < 24; i++) { const x = x0 + r() * 200, y = y0 + r() * 300; alpha(c, 0.45, () => K.line(c, r, [[x, y], [x - 7, y + 26]], 2.4, '#d5e6f2', 0.3)); }
    });
    K.line(c, r, [[(x0 + x1) / 2, y0], [(x0 + x1) / 2, y1]], 11, INK, 0.8); K.line(c, r, [[(x0 + x1) / 2, y0], [(x0 + x1) / 2, y1]], 5, '#c98a54', 0.8); K.line(c, r, [[x0, 252], [x1, 252]], 11, INK, 0.8); K.line(c, r, [[x0, 252], [x1, 252]], 5, '#c98a54', 0.8); K.shape(c, r, carre(x0, y0, x1 - x0, y1 - y0), null, 6);
    if (nue) return; P.rideau(c, r, 1672, 1742, 74, 440, { c0: '#d8663a', c1: '#8f3428', plis: 3, drape: 0.3, or: OCRE }); P.rideau(c, r, 1930, 1862, 74, 440, { c0: '#d8663a', c1: '#8f3428', plis: 3, drape: 0.3, or: OCRE });
  }
  // le fauteuil de la poupée, de face
  function fauteuil(c, r) {
    P.ombre(c, 1796, 902, 150, 26, 0.5); P.forme(c, r, lisse([[1698, 890], [1694, 640], [1708, 520], [1744, 478], [1796, 470], [1848, 478], [1884, 520], [1898, 640], [1894, 890]], 4), '#5b86c4', '#2f4c86', 8);
    [[1758, 560], [1834, 560], [1796, 610], [1758, 660], [1834, 660]].forEach(k => { K.blob(c, r, k[0], k[1], 7, 7, '#e3a83c', 3.5); });
    P.forme(c, r, lisse([[1722, 742], [1870, 742], [1880, 790], [1866, 824], [1726, 824], [1712, 790]], 4), '#6c97d2', '#3c5f9d', 7);
    [[1676, 1], [1916, -1]].forEach(k => { P.forme(c, r, lisse([[k[0] - 8 * k[1], 896], [k[0] - 14 * k[1], 720], [k[0] + 4 * k[1], 676], [k[0] + 40 * k[1], 682], [k[0] + 54 * k[1], 726], [k[0] + 50 * k[1], 896]], 4), '#4f79b8', '#2a457d', 8); K.line(c, r, arc(k[0] + 20 * k[1], 722, 22, 24, PI * 0.1, PI * 1.7, 12), 4, INK, 0.5); });
    K.line(c, r, [[1728, 846], [1866, 846]], 5, '#23386b', 1); [[1712, 896], [1880, 896]].forEach(k => K.shape(c, r, [[k[0] - 12, k[1] - 4], [k[0] + 12, k[1] - 4], [k[0] + 7, k[1] + 26], [k[0] - 7, k[1] + 26]], '#7c4a30', 5));
  }
  // la table de la cuisine et sa nappe à carreaux : c'est là que les chaises s'empilent
  function table(c, r) {
    P.ombre(c, 100, 926, 170, 24, 0.5); [[26, 1], [196, -1]].forEach(k => { P.forme(c, r, [[k[0] - 9, 780], [k[0] + 9, 780], [k[0] + 5, 932], [k[0] - 5, 932]], '#c98a54', '#7c4a30', 6); }); const p = [[-30, 742], [222, 742], [230, 772], [218, 824], [186, 812], [154, 828], [118, 814], [84, 828], [50, 814], [16, 828], [-30, 816]];
    P.forme(c, r, p, '#f6e9c8', '#e2c99a', 7); dedans(c, p, () => { alpha(c, 0.75, () => { for (let i = -1; i < 8; i++) { c.fillStyle = '#d0503a'; c.fillRect(-20 + i * 36, 736, 18, 100); } }); alpha(c, 0.55, () => { c.fillStyle = '#d0503a'; [744, 780, 814].forEach(y => c.fillRect(-30, y, 280, 16)); }); }); K.shape(c, r, p, null, 7); K.line(c, r, [[-30, 772], [230, 772]], 4, INK, 1);
  }
  // le meuble de la télé, sans la vitre : du bois, des pieds, le panneau de droite et ses haut-parleurs
  function meuble(c, r) {
    P.ombre(c, 950, 948, 800, 34, 0.55); [[330, -1], [1570, 1]].forEach(k => { P.forme(c, r, [[k[0] - 24, 888], [k[0] + 24, 888], [k[0] + 18 * k[1] + 11, 956], [k[0] + 18 * k[1] - 11, 956]], '#b9784a', '#6d3d2a', 7); K.shape(c, r, [[k[0] + 15 * k[1] - 13, 936], [k[0] + 15 * k[1] + 13, 936], [k[0] + 18 * k[1] + 11, 958], [k[0] + 18 * k[1] - 11, 958]], OCRE, 5); });
    const p = arrondi(232, 82, 1668, 898, 34); P.forme(c, r, p, '#b9734a', '#7a4530', 11); dedans(c, p, () => { alpha(c, 0.5, () => { for (let i = 0; i < 46; i++) { const y = 90 + i * 18, a = r() * 6; K.line(c, r, fil([[232, y + Math.sin(a) * 6], [600, y + Math.sin(a + 1) * 8], [1000, y + Math.sin(a + 2.2) * 7], [1400, y + Math.sin(a + 3) * 8], [1668, y + Math.sin(a + 4) * 6]], 5), 3, i % 3 ? '#5a3024' : '#dc9d68', 0.8); } }); });
    K.shape(c, r, p, null, 11);
    // le panneau : du métal crème, deux vis, les fentes du haut-parleur
    const q = arrondi(1446, 112, 1644, 868, 22); P.forme(c, r, q, '#efdcae', '#cdb07c', 8); [[1464, 130], [1626, 130], [1464, 850], [1626, 850]].forEach(k => { K.blob(c, r, k[0], k[1], 6, 6, '#b08d58', 3.4); });
    for (let i = 0; i < 9; i++) { const y = 672 + i * 19; K.line(c, r, [[1476, y], [1614, y]], 10, INK, 0.6); K.line(c, r, [[1480, y + 1], [1610, y + 1]], 3.4, '#7b6a55', 0.5); }
    // autour de la molette, six crans
    for (let i = 0; i < 12; i++) { const a = -PI / 2 + i * TAU / 12, u = pol(1545, 330, 76, a), v = pol(1545, 330, i % 2 ? 83 : 90, a); K.line(c, r, [u, v], i % 2 ? 3.4 : 6, INK, 0.3); }
    P.forme(c, r, arrondi(1470, 134, 1620, 224, 12), '#2a2430', '#15121c', 7);
  }
  function salon(c, r, vide) {
    c.fillStyle = '#c67d3d'; c.fillRect(0, 0, 1920, 1080); papier(c, r, 0, 1920, 40, 700, vide); lambris(c, r, -10, 1930, 690, 896); moquette(c, r, vide); fenetre(c, r, vide);
    if (vide) {
      // là où étaient les meubles : le papier est resté neuf, des clous, des fils, la poussière
      [[1700, 480, 196, 208]].forEach(k => dedans(c, carre(...k), () => papier(c, r, k[0], k[0] + k[2], k[1], k[1] + k[3], false))); K.shape(c, r, carre(1700, 480, 196, 208), null, 3.4); [[60, 300], [150, 210], [1720, 500], [1876, 500]].forEach(k => { K.line(c, r, [[k[0], k[1]], [k[0] + 9, k[1] + 5]], 6, INK, 0.2); });
      alpha(c, 0.55, () => { K.line(c, r, fil([[20, 930], [70, 922], [140, 934], [210, 924]]), 7, '#4c2746', 1); K.line(c, r, fil([[1690, 934], [1760, 924], [1840, 936], [1910, 926]]), 7, '#4c2746', 1); }); at(c, 110, 940, 1, () => { K.blob(c, r, 0, 0, 24, 9, '#c4573a', 5); K.line(c, r, fil([[20, -2], [40, -12], [62, 2]]), 5, INK, 0.5); });
    } else { fauteuil(c, r); table(c, r); }
    meuble(c, r); c.fillStyle = '#131722'; chemin(c, arrondi(272, 118, 1418, 862, 80)); c.fill();
    // la télé éclaire la pièce : bleu devant elle, chaud au bord
    P.lumiere(c, { ombre: '#221c4a', force: 0.36, haut: 0.1, bas: 0.14, feux: [{ x: 845, y: 500, r: 1050, k: 1, c: '150,196,255', a: 0.24 }, { x: 845, y: 960, r: 620, sy: 0.32, k: 0.9, c: '170,210,255', a: 0.5 }, { x: 1780, y: 520, r: 300, k: 0.7, c: '255,214,150', a: 0.16 }, { x: 90, y: 560, r: 300, k: 0.7, c: '255,214,150', a: 0.16 }] });
    P.matiere(c, { pigment: 0.32, grain: 0.48 }); L.vignette(c, 0.42, 940, 520, 700, 1300);
  }

  // ================================================================== LA NEIGE : des petits traits couchés, par rangées de cinq
  function neige(c) {
    const r = K.rnd(11050), T = ['#1f2638', '#2c3650', '#46536f', '#6d7e99', '#98aac0', '#c6d4e0']; for (let y = 0; y < VH; y += 5) { let x = -r() * 14; while (x < VW) { const w = 6 + Math.floor(r() * r() * 26), k = Math.floor(Math.pow(r(), 1.25) * T.length); c.fillStyle = T[k]; c.fillRect(Math.round(x), y, w + 1, 5); x += w; } }
    alpha(c, 0.3, () => { c.fillStyle = '#10141f'; for (let y = 4; y < VH; y += 5) c.fillRect(0, y, VW, 1); });
  }
  // le cadre de la vitre, posé par-dessus la neige : 1180 x 780, à (255, 100)
  function cadre(c, r) {
    c.save(); c.translate(-255, -100); const dehors = arrondi(262, 108, 1428, 872, 92, 12), trou = arrondi(VX + 6, VY + 6, VX + VW - 6, VY + VH - 6, 74, 12);
    c.save(); c.beginPath(); [dehors, trou.slice().reverse()].forEach(q => { q.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); }); c.fillStyle = degrade(c, 262, 108, 1428, 872, '#4a4256', '#2a2536', '#1b1826'); c.fill('evenodd'); c.restore();
    K.line(c, r, ferme(dehors), 9, INK, 0.8); K.line(c, r, ferme(arrondi(273, 119, 1417, 861, 86, 12)), 4, '#c9ab78', 0.6); K.line(c, r, ferme(trou), 9, INK, 0.8);
    // la vitre est bombée : l'ombre du bord, deux reflets (pâles : Unity mélange les couleurs en lumière vraie, où un voile clair paraît deux fois plus fort)
    dedans(c, trou, () => { for (let i = 0; i < 9; i++) alpha(c, 0.1, () => { c.lineWidth = 12 + i * 11; c.strokeStyle = '#070a18'; chemin(c, trou); c.stroke(); }); alpha(c, 0.06, () => { c.fillStyle = '#ffffff'; chemin(c, lisse([[352, 210], [540, 168], [700, 160], [560, 190], [440, 250], [372, 340], [346, 380], [338, 300]], 6)); c.fill(); }); alpha(c, 0.04, () => { c.fillStyle = '#ffffff'; chemin(c, lisse([[1340, 780], [1200, 812], [1080, 816], [1220, 780], [1320, 700], [1352, 640], [1356, 720]], 6)); c.fill(); }); });
    c.restore();
  }
  // le rond où la neige se calme : un disque plein (un masque), et son bord
  const calme = c => { c.fillStyle = '#ffffff'; c.beginPath(); c.arc(128, 128, 125, 0, TAU); c.fill(); };
  function anneau(c, r) { K.line(c, r, ferme(rond(140, 140, 126, 126, 60)), 9, INK, 0.7); K.line(c, r, ferme(rond(140, 140, 126, 126, 60)), 4.6, '#ffffff', 0.7); }

  // ================================================================== LES FANTÔMES : un ange sous un drap, sept trous pour les yeux. Dans une feuille de 200 x 236, son milieu à (100, 114)
  const DRAP = lisse([[100, 16], [140, 24], [164, 52], [171, 92], [190, 104], [186, 126], [172, 126], [176, 168], [184, 208], [166, 200], [150, 212], [132, 199], [116, 212], [100, 200], [84, 212], [68, 199], [50, 212], [34, 200], [16, 208], [24, 168], [28, 126], [14, 126], [10, 104], [29, 92], [36, 52], [60, 24]], 5);
  const TROUS = [[74, 76, 14, 17], [126, 76, 14, 17], [100, 48, 9, 9], [52, 112, 8, 9], [148, 112, 8, 9], [84, 122, 9, 8], [118, 126, 8, 8]];
  // au trait : ce que voit le possédé, à travers la neige
  function contour(c, r) {
    const traits = [DRAP].concat(TROUS.map(t => rond(t[0], t[1], t[2], t[3], 20))); [[INK, 9], ['#ff5a3c', 4.6]].forEach(q => traits.forEach(p => K.line(c, r, ferme(p), q[1], q[0], 0.3)));
  }
  const IRIS = ['#c7412f', '#2f55a4', '#d9a531', '#5d8a5a', '#8a5aa0', '#c7412f', '#2f55a4'];
  // la prise qui se referme autour de lui : un gros anneau blanc, dans une feuille de 360 x 360
  function prise(c, r) { K.line(c, r, ferme(rond(180, 180, 160, 160, 72)), 25, INK, 0.5); K.line(c, r, ferme(rond(180, 180, 160, 160, 72)), 14, '#ffffff', 0.5); }
  // son drap à fleurs, deux sandales dépassent. k : 0 il se croyait bien caché, 1 il rit, ça chatouille, 2 il a peur
  function drap(c, r, k) {
    [[72, 1], [126, -1]].forEach((q, i) => { K.line(c, r, [[q[0], 196], [q[0] + (k ? (i ? 14 : -14) : 0), 214]], 15, INK, 0.4); K.line(c, r, [[q[0], 196], [q[0] + (k ? (i ? 14 : -14) : 0), 214]], 8, '#f0c49a', 0.4); at(c, q[0] + (k ? (i ? 18 : -18) : 0), 219, 1, () => { K.shape(c, r, lisse([[-20, 0], [-4, -7], [18, -5], [23, 5], [0, 9], [-20, 8]]), '#9a5a34', 5); K.line(c, r, [[-3, -8], [4, 5]], 5, OCRE, 0.3); }); });
    P.forme(c, r, DRAP, '#fbf3dd', '#d6d6e2', 7); dedans(c, DRAP, () => {
      alpha(c, 0.9, () => [[54, 48], [96, 100], [146, 58], [70, 152], [128, 160], [160, 138], [40, 182], [104, 184], [112, 26], [160, 186], [36, 140]].forEach((q, i) => { for (let j = 0; j < 5; j++) K.blob(c, r, ...pol(q[0], q[1], 5.4, j * TAU / 5), 3.6, 3.6, i % 2 ? '#e0705a' : '#6d93d4', 0); K.blob(c, r, q[0], q[1], 3, 3, OCRE, 0); }));
      alpha(c, 0.55, () => { [[38, 104, 48, 160, 40, 204], [66, 146, 72, 178, 68, 204], [100, 150, 98, 178, 101, 204], [134, 148, 130, 180, 134, 204], [164, 100, 154, 160, 160, 204]].forEach(q => K.line(c, r, fil([[q[0], q[1]], [q[2], q[3]], [q[4], q[5]]]), 4.5, '#8d8ea8', 1)); });
    }); K.shape(c, r, DRAP, null, 7);
    // la peur : de grands yeux, une pupille comme une tête d'épingle, la bouche ouverte jusqu'en bas
    if (k === 2) {
      TROUS.forEach((t, i) => { const q = i < 2 ? 1.36 : 1.2, x = t[0] + (i < 2 ? (i ? 3 : -3) : 0), y = t[1] - (i < 2 ? 3 : 0); K.blob(c, r, x, y, t[2] * q + 3, t[3] * q + 3, INK, 0); K.blob(c, r, x, y, t[2] * q - 1, t[3] * q - 1, '#fffaf0', 0); K.blob(c, r, x, y, t[2] * 0.34, t[2] * 0.34, IRIS[i], 0); K.blob(c, r, x, y, t[2] * 0.16, t[2] * 0.16, INK, 0); });
      K.shape(c, r, lisse([[101, 138], [120, 148], [123, 172], [112, 194], [101, 198], [90, 194], [79, 172], [82, 148]], 4), '#3a2230', 5); K.blob(c, r, 101, 186, 11, 7, '#c7412f', 0); return;
    }
    TROUS.forEach((t, i) => { K.blob(c, r, t[0], t[1], t[2] + 2, t[3] + 2, INK, 0); if (k && i < 2) { K.line(c, r, arc(t[0], t[1] + 5, 10, 11, PI * 1.12, PI * 1.88, 8), 5, CREAM, 0.3); return; } K.blob(c, r, t[0], t[1], t[2] - 1.5, t[3] - 1.5, '#fffaf0', 0); K.blob(c, r, t[0], t[1] + (k ? 2 : 0), t[2] * 0.6, t[2] * 0.6, IRIS[i], 0); K.blob(c, r, t[0], t[1] + (k ? 2 : 0), t[2] * 0.3, t[2] * 0.3, INK, 0); });
    if (k) { K.shape(c, r, lisse([[78, 142], [100, 148], [124, 142], [118, 164], [100, 172], [84, 164]]), '#3a2230', 5); K.line(c, r, [[88, 150], [114, 150]], 5, '#fffaf0', 0.3); } else K.blob(c, r, 101, 152, 8, 10, '#3a2230', 4);
  }
  // sans son drap, il est tout nu dans ses sandales : un œuf plein d'yeux, qui se sauve. k : 0 et 1, la course
  function fuyard(c, r, k) {
    c.save(); c.translate(0, 12);
    const j = k ? [[88, 118, 60, 142, 30, 134], [118, 118, 138, 146, 128, 172]] : [[90, 118, 96, 148, 76, 172], [116, 118, 148, 132, 172, 150]]; j.forEach(q => { K.line(c, r, fil([[q[0], q[1]], [q[2], q[3]], [q[4], q[5]]]), 16, INK, 0.5); K.line(c, r, fil([[q[0], q[1]], [q[2], q[3]], [q[4], q[5]]]), 8, '#f0c49a', 0.5); at(c, q[4], q[5], 1, () => { K.shape(c, r, lisse([[-16, 2], [-2, -6], [18, -5], [24, 5], [2, 10], [-16, 9]]), '#9a5a34', 5); K.line(c, r, [[2, -7], [8, 6]], 5, OCRE, 0.3); }, k ? (q === j[0] ? 0.9 : 0.1) : (q === j[0] ? 0.5 : -0.5)); });
    [[-1, 58], [1, 60]].forEach(q => P.forme(c, r, lisse([[84, 74], [52, 46 + q[0] * 6], [18, 44 + q[0] * 10], [28, 66 + q[0] * 6], [14, 80], [40, 92], [80, 96]]), '#d3e4c4', '#8fb08a', 6)); K.line(c, r, fil([[128, 78], [156, 60], [150, 34]]), 15, INK, 0.5); K.line(c, r, fil([[128, 78], [156, 60], [150, 34]]), 7.5, '#f0c49a', 0.5); K.line(c, r, fil([[86, 86], [70, 104], [92, 112]]), 15, INK, 0.5); K.line(c, r, fil([[86, 86], [70, 104], [92, 112]]), 7.5, '#f0c49a', 0.5);
    P.forme(c, r, lisse([[106, 14], [140, 34], [150, 78], [136, 118], [104, 130], [74, 118], [64, 78], [76, 34]], 5), '#fff6e0', '#e8c9a4', 7);
    // un caleçon à pois : la pudeur du Paradis
    const p = lisse([[68, 100], [104, 108], [142, 100], [138, 124], [104, 136], [74, 124]], 4); P.forme(c, r, p, '#e8705a', '#b8432f', 6); dedans(c, p, () => [[84, 112], [104, 120], [124, 112], [94, 128], [118, 128]].forEach(q => K.blob(c, r, q[0], q[1], 4, 4, CREAM, 0)));
    [[124, 48, 14], [92, 46, 10], [110, 74, 9], [136, 78, 7], [84, 76, 7]].forEach((q, i) => P.oeil(c, r, q[0], q[1], q[2], IRIS[i], 1.05, { lw: 3.4, dx: -0.25 })); K.blob(c, r, 128, 92, 6, 8, '#3a2230', 3); at(c, 96, 6, 1, () => { K.line(c, r, ferme(rond(0, 0, 26, 8, 24)), 9, INK, 0.3); K.line(c, r, ferme(rond(0, 0, 26, 8, 24)), 4.4, OCRE, 0.3); }, -0.3); c.restore();
  }

  // ================================================================== LES CHAISES : de la cuisine, elles s'empilent toutes seules sur la table. Dans une feuille de 200 x 280
  function chaise(c, r) {
    const bois = (p, a, b) => P.forme(c, r, p, a || '#e0a463', b || '#a9683c', 6); bois([[150, 156], [164, 152], [178, 232], [166, 234]], '#a9683c', '#7c4a30'); bois([[52, 156], [66, 152], [52, 232], [40, 232]], '#a9683c', '#7c4a30');
    bois(lisse([[46, 22], [58, 14], [66, 24], [62, 152], [46, 152]], 3)); bois(lisse([[134, 24], [142, 14], [154, 22], [154, 152], [138, 152]], 3)); bois(lisse([[58, 34], [100, 24], [142, 34], [140, 60], [100, 52], [60, 60]], 4), '#e9b474', '#c07d4a'); bois([[62, 82], [138, 82], [138, 98], [62, 98]]); bois([[62, 116], [138, 116], [138, 130], [62, 130]]);
    P.forme(c, r, lisse([[34, 158], [54, 144], [146, 144], [168, 158], [160, 182], [40, 182]], 4), '#e0604a', '#a53528', 7); K.line(c, r, fil([[58, 158], [100, 152], [142, 158]]), 5, '#f3a08c', 0.6); bois([[34, 178], [166, 178], [164, 196], [36, 196]]);
    bois([[38, 194], [54, 194], [44, 266], [30, 262]]); bois([[146, 194], [162, 194], [172, 262], [158, 266]]); bois([[48, 226], [154, 226], [154, 236], [48, 236]], '#c98a54');
    // un nœud du bois qui n'a pas l'air d'un nœud du bois
    P.oeil(c, r, 100, 41, 10, COBALT, 0.7, { lw: 3.4 });
  }

  // ================================================================== LE PANNEAU, LA POUPÉE, LES PATTES
  function bouton(c, r, on) { P.forme(c, r, arrondi(8, 6, 88, 62, 10), on ? '#ffdf83' : '#7c7284', on ? '#e8a634' : '#544b60', 7); K.line(c, r, [[20, 16], [74, 16]], 4, on ? '#fff6d0' : '#a89fb0', 0.4); }
  function molette(c, r) { K.blob(c, r, 75, 78, 62, 62, '#7b5a3c', 0); P.forme(c, r, rond(75, 75, 62, 62, 40), '#5a5068', '#2c2738', 8); for (let i = 0; i < 24; i++) K.line(c, r, [pol(75, 75, 53, i * TAU / 24), pol(75, 75, 60, i * TAU / 24)], 3, '#8d84a0', 0.2); P.forme(c, r, rond(75, 75, 42, 42, 30), '#8a8098', '#4a4258', 6); K.shape(c, r, [[66, 78], [68, 18], [82, 18], [84, 78]], '#f3ead0', 5); K.blob(c, r, 75, 75, 9, 9, OCRE, 4); }
  // la poupée : un lapin de chiffon habillé en clown. Ses yeux sont deux disques vides, les pupilles bougent à part (POUPEE.yeux). Feuille de 260 x 400
  const POUPEE = { yeux: [[96, 132], [160, 128]], rayon: 27 };
  function poupee(c, r) {
    const membre = (p, w, a, b) => { const f = fil(p, 6); K.line(c, r, f, w + 11, INK, 0.6); K.line(c, r, f, w, a, 0.6); alpha(c, 0.9, () => { for (let i = 2; i < f.length - 1; i += 4) K.line(c, r, [[f[i][0] - w * 0.4, f[i][1] - 3], [f[i][0] + w * 0.4, f[i][1] + 3]], 6, b, 0.3); }); };
    membre([[104, 318], [86, 350], [62, 372]], 24, '#f3ead0', '#d0503a'); membre([[154, 318], [176, 348], [202, 368]], 24, '#f3ead0', '#d0503a'); [[50, 380, -0.3], [214, 376, 0.3]].forEach(k => at(c, k[0], k[1], 1, () => P.forme(c, r, lisse([[-30, 4], [-16, -16], [14, -16], [30, 0], [24, 14], [-24, 14]]), '#4f79b8', '#2a457d', 6), k[2]));
    membre([[88, 226], [46, 262], [50, 306]], 20, '#e3a83c', '#b8432f'); membre([[168, 224], [212, 256], [214, 300]], 20, '#e3a83c', '#b8432f'); [[52, 318], [214, 312]].forEach(k => { K.blob(c, r, k[0], k[1], 18, 17, '#fff8e4', 6); K.line(c, r, [[k[0] - 5, k[1] + 3], [k[0] - 5, k[1] + 15]], 3.4, INK, 0.3); K.line(c, r, [[k[0] + 4, k[1] + 3], [k[0] + 4, k[1] + 15]], 3.4, INK, 0.3); });
    const b = lisse([[90, 206], [128, 198], [166, 206], [188, 276], [178, 330], [128, 340], [78, 330], [68, 276]], 5); P.forme(c, r, b, '#d9573f', '#9c2f2a', 7); dedans(c, b, () => { for (let j = 0; j < 5; j++) for (let i = 0; i < 5; i++) { const x = 68 + i * 32 + (j % 2) * 16, y = 218 + j * 30; K.shape(c, r, [[x, y - 14], [x + 14, y], [x, y + 14], [x - 14, y]], j % 2 ? '#e3a83c' : '#4f79b8', 3); } }); K.shape(c, r, b, null, 7); [[128, 244], [128, 286]].forEach(k => K.blob(c, r, k[0], k[1], 11, 11, '#fff1c4', 5));
    // la collerette
    const f = []; for (let i = 0; i < 26; i++) { const a = i * TAU / 26, q = i % 2 ? 62 : 50; f.push([128 + Math.cos(a) * q, 206 + Math.sin(a) * q * 0.4]); } P.forme(c, r, f, '#fff8e4', '#dcc9ac', 6); for (let i = 0; i < 13; i++) { const a = i * TAU / 13 + 0.1; K.line(c, r, [[128 + Math.cos(a) * 24, 206 + Math.sin(a) * 10], [128 + Math.cos(a) * 52, 206 + Math.sin(a) * 21]], 3, '#a58f78', 0.4); }
    // les oreilles, la tête, le bonnet pointu
    [[[84, 90], [50, 60], [26, 74], [14, 122], [30, 132], [46, 104], [76, 116]], [[172, 88], [206, 62], [232, 80], [240, 128], [224, 136], [210, 106], [180, 114]]].forEach(p => P.forme(c, r, lisse(p, 5), '#e9cfa8', '#c99a78', 7));
    const h = lisse([[78, 96], [128, 78], [180, 94], [194, 140], [178, 184], [128, 200], [80, 186], [62, 142]], 5); P.forme(c, r, h, '#f7e6c4', '#dcb78c', 7); K.line(c, r, [[128, 82], [128, 112]], 3.4, '#8f6748', 0.6); for (let i = 0; i < 4; i++) K.line(c, r, [[122, 86 + i * 7], [134, 88 + i * 7]], 3.2, '#8f6748', 0.4);
    P.forme(c, r, [[92, 92], [150, 18], [172, 90], [132, 80]], '#4f79b8', '#2a457d', 7); K.line(c, r, [[112, 62], [164, 60]], 7, OCRE, 0.6); K.line(c, r, [[131, 42], [157, 40]], 6, OCRE, 0.5); K.blob(c, r, 151, 21, 15, 14, '#e8705a', 6);
    POUPEE.yeux.forEach((e, i) => { K.blob(c, r, e[0], e[1], POUPEE.rayon, POUPEE.rayon + (i ? -2 : 2), '#ffffff', 6); }); alpha(c, 0.75, () => { K.blob(c, r, 78, 164, 11, 9, '#e8705a', 0); K.blob(c, r, 178, 162, 11, 9, '#e8705a', 0); });
    // un nez rouge, un grand sourire cousu, et des dents
    K.blob(c, r, 128, 152, 13, 12, '#d9402f', 6); K.blob(c, r, 124, 148, 3.6, 3.2, '#ffc4b4', 0); const m = [].concat(fil([[82, 168], [104, 178], [128, 181], [152, 178], [176, 166]], 6), fil([[176, 166], [156, 192], [128, 198], [100, 193], [82, 168]], 6)); K.shape(c, r, m, '#5a2230', 5); dedans(c, m, () => { for (let i = 0; i < 9; i++) K.shape(c, r, [[84 + i * 10.4, 162], [94 + i * 10.4, 162], [89 + i * 10.4, 186]], '#fff8e4', 2.4); });
  }
  const pupille = (c, r) => { K.blob(c, r, 16, 16, 13, 13, INK, 0); K.blob(c, r, 11, 11, 4, 4, '#ffffff', 0); };
  // une trace de patte sur la vitre, blanche : l'écran la teinte
  function trace(c, r) { K.shape(c, r, lisse([[50, 48], [70, 56], [78, 74], [64, 86], [50, 80], [36, 86], [22, 74], [30, 56]]), '#ffffff', 0); [[20, 46, 10, 13], [38, 26, 10, 14], [62, 26, 10, 14], [80, 46, 10, 13]].forEach(k => K.blob(c, r, k[0], k[1], k[2], k[3], '#ffffff', 0)); }
  // le jus : des éclairs autour d'une patte, et les poils droits
  function jus(c, r, k) {
    P.halo(c, 120, 120, 118, '255,236,150', 0.55); for (let i = 0; i < 7; i++) { const a = i * TAU / 7 + k * 0.45, p = [pol(120, 120, 46, a)]; for (let j = 1; j < 5; j++) p.push(pol(120, 120, 46 + j * 15, a + (j % 2 ? 0.24 : -0.16) * (k ? -1 : 1))); K.line(c, r, p, 13, INK, 0.4); K.line(c, r, p, 6.5, i % 2 ? '#fff6c8' : '#ffd34f', 0.4); }
    for (let i = 0; i < 12; i++) { const a = i * TAU / 12 + k * 0.2 + 0.1; K.line(c, r, [pol(120, 120, 34, a), pol(120, 120, 48 + 5 * (i % 2), a)], 5, INK, 0.4); }
  }
  // la main qui sort de la vitre, faite de lumière : cinq doigts trop longs, un œil dans la paume. Feuille de 420 x 520, elle entre par le haut
  function main(c, r) {
    P.halo(c, 210, 200, 210, '170,206,255', 0.5); const doigt = (p, w) => { const f = fil(p, 6), g = [], d = []; f.forEach((q, i) => { const a = f[Math.max(0, i - 1)], b = f[Math.min(f.length - 1, i + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, k = w * (1 - 0.6 * i / f.length); g.push([q[0] - (b[1] - a[1]) / l * k, q[1] + (b[0] - a[0]) / l * k]); d.unshift([q[0] + (b[1] - a[1]) / l * k, q[1] - (b[0] - a[0]) / l * k]); }); const e = f[f.length - 1]; P.forme(c, r, g.concat(d), '#d7e6f4', '#9fbbe0', 8); [0.36, 0.68].forEach(t => { const q = f[Math.floor(f.length * t)]; K.line(c, r, [[q[0] - w * 0.5, q[1] - 2], [q[0] + w * 0.5, q[1] + 3]], 4, '#6c8bb8', 0.4); }); return e; };
    doigt([[128, 220], [66, 270], [28, 340], [44, 400]], 24); doigt([[160, 270], [120, 362], [104, 440], [120, 500]], 24); doigt([[208, 282], [202, 380], [196, 460], [212, 512]], 25); doigt([[254, 272], [288, 360], [300, 434], [284, 494]], 24); doigt([[288, 236], [354, 280], [388, 340], [370, 398]], 21);
    P.forme(c, r, lisse([[142, -40], [278, -40], [272, 60], [306, 150], [308, 240], [266, 300], [206, 308], [146, 298], [108, 236], [116, 150], [148, 60]], 5), '#e6f0fa', '#a9c4e6', 9); [[150, 210, 186, 246], [262, 206, 232, 246]].forEach(q => K.line(c, r, fil([[q[0], q[1]], [lerp(q[0], q[2], 0.5), q[3] + 6], [q[2], q[3]]]), 5, '#6c8bb8', 0.6)); P.oeil(c, r, 208, 176, 46, '#c7412f', 0.95, { lw: 6 });
    // elle sort de la neige : le poignet se perd
    const g = c.createLinearGradient(0, 0, 0, 120); g.addColorStop(0, 'rgba(0,0,0,1)'); g.addColorStop(1, 'rgba(0,0,0,0)'); c.save(); c.globalCompositeOperation = 'destination-out'; c.fillStyle = g; c.fillRect(0, 0, 420, 120); c.restore();
  }
  function telecommande(c, r) {
    at(c, 90, 130, 1, () => { P.forme(c, r, arrondi(-46, -112, 46, 112, 18), '#4a4256', '#25202f', 8); K.line(c, r, [[-32, -98], [-32, 92]], 4, '#7b718c', 0.6); K.blob(c, r, 0, -84, 16, 16, '#e0503a', 5); for (let j = 0; j < 4; j++) for (let i = 0; i < 3; i++) K.shape(c, r, arrondi(-35 + i * 25, -52 + j * 26, -15 + i * 25, -34 + j * 26, 5, 3), ['#f3ead0', '#e3a83c', '#86a97c', '#6d93d4'][j], 4); P.oeil(c, r, 0, 78, 22, '#c7412f', 0.85, { lw: 4.5 }); }, 0.16);
  }
  // le panier : les draps pliés, leurs trous
  function linge(c, r) {
    P.ombre(c, 130, 208, 116, 16, 0.4); [['#d7e2f2', 96], ['#fbf3dd', 72], ['#f1c9b4', 48], ['#fbf3dd', 26]].forEach((k, i) => { const x = i % 2 ? 6 : -4; P.forme(c, r, lisse([[42 + x, k[1] + 4], [130 + x, k[1] - 6], [218 + x, k[1] + 2], [226 + x, k[1] + 18], [214 + x, k[1] + 34], [46 + x, k[1] + 36], [34 + x, k[1] + 20]], 4), k[0], '#b9b4c4', 6); K.line(c, r, [[52 + x, k[1] + 20], [208 + x, k[1] + 18]], 4, '#8d8ea8', 0.8); [[84, 11], [130, 9], [172, 12]].forEach((q, j) => { if ((i + j) % 2) return; K.blob(c, r, q[0] + x, k[1] + 9, 8, 5, INK, 0); }); });
    const p = [[26, 116], [234, 116], [214, 212], [46, 212]]; P.forme(c, r, p, '#d79c58', '#8f5a34', 8); dedans(c, p, () => { for (let j = 0; j < 5; j++) for (let i = 0; i < 12; i++) K.line(c, r, arc(30 + i * 20 + (j % 2) * 10, 130 + j * 19, 11, 7, PI, TAU, 6), 5, (i + j) % 2 ? '#6b3f28' : '#f0c07c', 0.4); }); P.forme(c, r, arrondi(16, 104, 244, 128, 11), '#e8b36c', '#b0733f', 7); P.oeil(c, r, 130, 168, 20, COBALT, 0.6, { lw: 5 });
  }

  // ================================================================== LES CHAÎNES RETROUVÉES : cinq images et une mire, 1100 x 700. Pas un mot dedans : l'écran les écrit
  const flocon = (c, r, x, y, q, col) => { for (let i = 0; i < 3; i++) K.line(c, r, [pol(x, y, q, i * PI / 3), pol(x, y, -q, i * PI / 3)], q * 0.24, col || '#ffffff', 0.2); for (let i = 0; i < 6; i++) { const a = i * PI / 3, m = pol(x, y, q * 0.62, a); [-0.6, 0.6].forEach(s => K.line(c, r, [m, pol(m[0], m[1], q * 0.32, a + s)], q * 0.16, col || '#ffffff', 0.2)); } };
  function image(c, r, k) {
    if (k === 0) { // la météo : de la neige partout, un bonhomme de neige la présente
      c.fillStyle = degrade(c, 0, 0, 0, 700, '#3a6cb8', '#8fbbe0'); c.fillRect(0, 0, 1100, 700); const ile = lisse([[420, 120], [560, 70], [700, 110], [840, 90], [960, 180], [930, 300], [990, 420], [880, 540], [720, 520], [600, 590], [470, 510], [500, 380], [400, 270]], 5); P.portee(c, x => { x.fillStyle = '#000'; chemin(x, ile); x.fill(); }, 14, 18, 10, 0.3); P.forme(c, r, ile, '#f3e2b4', '#c9c48c', 9);
      K.line(c, r, fil([[560, 80], [590, 200], [540, 320], [620, 420], [600, 580]]), 5, '#8fa0b8', 1); K.line(c, r, fil([[600, 210], [720, 260], [820, 240], [940, 300]]), 5, '#8fa0b8', 1); [[520, 190], [660, 170], [810, 170], [700, 330], [860, 360], [570, 400], [700, 470], [840, 480], [900, 230]].forEach((q, i) => { K.shape(c, r, lisse([[q[0] - 50, q[1] + 20], [q[0] - 56, q[1]], [q[0] - 34, q[1] - 12], [q[0] - 20, q[1] - 32], [q[0] + 8, q[1] - 34], [q[0] + 24, q[1] - 16], [q[0] + 48, q[1] - 8], [q[0] + 54, q[1] + 12], [q[0] + 40, q[1] + 22]], 4), '#f7f9fc', 6); flocon(c, r, q[0] - 24, q[1] + 46, 15, '#2f55a4'); flocon(c, r, q[0] + 20, q[1] + 52, 15, '#2f55a4'); });
      P.ombre(c, 220, 650, 190, 26, 0.4); P.forme(c, r, rond(220, 520, 140, 128), '#ffffff', '#c4d5ea', 9); P.forme(c, r, rond(220, 330, 96, 92), '#ffffff', '#cddcee', 9); P.forme(c, r, rond(220, 190, 70, 66), '#ffffff', '#d6e3f2', 9); [[196, 178], [246, 176]].forEach(q => { K.blob(c, r, q[0], q[1], 9, 10, INK, 0); }); K.shape(c, r, [[218, 192], [292, 206], [220, 212]], '#e8843a', 6); K.line(c, r, arc(222, 212, 34, 22, PI * 0.2, PI * 0.75, 7), 6, INK, 0.4); K.shape(c, r, [[156, 130], [282, 126], [284, 146], [156, 150]], '#2b2030', 6); K.shape(c, r, [[176, 60], [262, 56], [266, 132], [176, 136]], '#2b2030', 6); K.line(c, r, [[176, 116], [264, 112]], 14, '#d9573f', 0.4);
      P.forme(c, r, [[146, 262], [296, 256], [298, 290], [146, 296]], '#e8705a', '#b8432f', 7); P.forme(c, r, [[260, 288], [294, 284], [306, 400], [268, 404]], '#e8705a', '#b8432f', 7); K.line(c, r, [[298, 340], [470, 250]], 18, INK, 0.6); K.line(c, r, [[298, 340], [470, 250]], 9, '#8a5a3a', 0.6); K.line(c, r, [[138, 340], [60, 400], [40, 380]], 14, INK, 0.6); K.line(c, r, [[138, 340], [60, 400], [40, 380]], 7, '#8a5a3a', 0.6); [[220, 310], [220, 350]].forEach(q => K.blob(c, r, q[0], q[1], 8, 8, INK, 0));
    } else if (k === 1) { // la cuisine : la soupe vous regarde
      c.fillStyle = degrade(c, 0, 0, 0, 700, '#f0c987', '#d99a5a'); c.fillRect(0, 0, 1100, 700); for (let j = 0; j < 6; j++) for (let i = 0; i < 12; i++) P.forme(c, r, carre(i * 94 - 10, j * 76 - 10, 88, 70), (i + j) % 2 ? '#f6e3b8' : '#a8c79a', (i + j) % 2 ? '#e8cd98' : '#86a97c', 4); [[150, 150], [300, 150], [860, 150], [980, 150]].forEach((q, i) => { K.line(c, r, [[q[0], 40], [q[0], 96]], 6, INK, 0.5); at(c, q[0], 96, 1, () => { if (i % 2) { P.forme(c, r, rond(0, 60, 44, 44), '#7a7288', '#3f394e', 7); K.shape(c, r, carre(-7, -4, 14, 30), '#a9683c', 5); } else { K.shape(c, r, carre(-7, 0, 14, 80), '#a9683c', 5); P.forme(c, r, lisse([[-26, 76], [26, 76], [30, 130], [0, 146], [-30, 130]]), '#c9ccd6', '#7a7f92', 6); } }); });
      P.forme(c, r, carre(-20, 540, 1140, 180), '#c9805a', '#8c4a3a', 9); P.forme(c, r, carre(-20, 520, 1140, 40), '#f6ead0', '#dcc49a', 8); P.halo(c, 550, 230, 260, '220,250,190', 0.5); P.ombre(c, 550, 540, 260, 24, 0.5);
      P.forme(c, r, lisse([[330, 330], [770, 330], [790, 420], [730, 520], [370, 520], [310, 420]], 5), '#5a5068', '#2b2636', 11); K.line(c, r, arc(310, 400, 34, 34, PI * 0.5, PI * 1.5, 10), 16, INK, 0.5); K.line(c, r, arc(790, 400, 34, 34, -PI * 0.5, PI * 0.5, 10), 16, INK, 0.5); P.forme(c, r, rond(550, 326, 224, 56), '#8fc46a', '#4e8a4e', 11); [[430, 320, 40, 0], [550, 344, 34, 1], [664, 316, 44, 2], [506, 296, 24, 3], [600, 296, 22, 4], [736, 336, 20, 5], [370, 338, 20, 6]].forEach(q => P.oeil(c, r, q[0], q[1], q[2], IRIS[q[3]], 0.95, { lw: 6 }));
      [[410, 250, 14], [470, 210, 20], [630, 220, 18], [700, 180, 24], [560, 160, 16]].forEach(q => alpha(c, 0.85, () => K.blob(c, r, q[0], q[1], q[2], q[2], '#c8e8a0', 5))); K.line(c, r, [[722, 330], [860, 120]], 24, INK, 0.6); K.line(c, r, [[722, 330], [860, 120]], 13, '#d79c58', 0.6); at(c, 180, 452, 1, () => { P.forme(c, r, lisse([[-60, 70], [-70, 0], [-96, -30], [-60, -74], [0, -84], [60, -74], [96, -30], [70, 0], [60, 70]], 5), '#ffffff', '#d8dce8', 8); K.line(c, r, [[-64, 36], [64, 36]], 6, '#a8adc0', 0.6); P.oeil(c, r, 0, -20, 22, COBALT, 0.5, { lw: 5 }); });
      [[900, 480], [960, 492], [1010, 476]].forEach((q, i) => { P.forme(c, r, rond(q[0], q[1], 34, 32), ['#e8705a', '#f0b84c', '#e8705a'][i], '#a53528', 7); K.line(c, r, [[q[0], q[1] - 30], [q[0] + 8, q[1] - 46]], 7, '#4e8a4e', 0.4); });
    } else if (k === 2) { // le téléachat : quatre chaises, dont une possédée
      c.fillStyle = degrade(c, 0, 0, 0, 700, '#c95a8a', '#7a3a7a'); c.fillRect(0, 0, 1100, 700); for (let i = 0; i < 18; i++) { const a = i * TAU / 18; c.fillStyle = i % 2 ? 'rgba(255,214,140,0.28)' : 'rgba(255,255,255,0)'; chemin(c, [[550, 330], pol(550, 330, 900, a), pol(550, 330, 900, a + TAU / 18)]); c.fill(); }
      P.forme(c, r, rond(550, 560, 470, 92), '#f0c04a', '#b8782f', 11); P.forme(c, r, rond(550, 536, 470, 88), '#fff0c4', '#e8c27a', 10); [[215, 300], [430, 330], [880, 300]].forEach(q => at(c, q[0], q[1], 0.98, () => { c.translate(-100, 0); chaise(c, r); })); P.halo(c, 660, 280, 230, '255,90,60', 0.6); at(c, 660, 190, 1.05, () => { c.translate(-100, 0); chaise(c, r); P.oeil(c, r, 72, 106, 26, RED, 1, { lw: 5 }); P.oeil(c, r, 130, 106, 26, RED, 1, { lw: 5 }); K.shape(c, r, [[70, 160], [84, 176], [98, 160], [112, 176], [126, 160], [138, 176], [146, 160]], '#fff8e4', 4); }, 0.2);
      [[560, 470], [690, 500], [770, 460]].forEach(q => K.line(c, r, arc(q[0], q[1], 34, 12, 0.2, PI - 0.2, 6), 6, '#c7412f', 0.6)); const p = []; for (let i = 0; i < 28; i++) p.push(pol(930, 150, i % 2 ? 112 : 84, i * TAU / 28)); P.forme(c, r, p, '#ffe37a', '#f0a83a', 9); P.oeil(c, r, 930, 150, 46, '#c7412f', 1, { lw: 7 });
    } else if (k === 3) { // la course d'escargots, en direct
      P.ciel(c, 0, 260, [[0, '#6fa8dc'], [1, '#cfe6e8']]); c.fillStyle = '#6fa06a'; c.fillRect(0, 240, 1100, 460); for (let i = 0; i < 15; i++) { const x = 30 + i * 76, q = 0.8 + 0.3 * r(), col = i % 3 ? '#e0604a' : '#f0b84c'; at(c, x, 250, q, () => { P.forme(c, r, [[-14, -10], [14, -10], [18, 46], [-18, 46]], '#fff4dc', '#dcc49a', 6); P.forme(c, r, lisse([[-46, -4], [-34, -46], [0, -62], [34, -46], [46, -4], [0, 6]], 4), col, '#a53528', 7); [[-20, -28], [12, -38], [24, -14]].forEach(t => K.blob(c, r, t[0], t[1], 7, 6, '#fff4dc', 0)); [[-6, 16], [7, 16]].forEach(t => K.blob(c, r, t[0], t[1], 3, 4, INK, 0)); }); }
      P.forme(c, r, [[-20, 330], [1120, 330], [1120, 720], [-20, 720]], '#d9a868', '#a9703f', 9); [450, 570].forEach(y => K.line(c, r, [[-10, y], [1110, y]], 7, '#fff4dc', 1)); for (let j = 0; j < 9; j++) for (let i = 0; i < 2; i++) { c.fillStyle = (i + j) % 2 ? '#fff8e4' : INK; c.fillRect(1000 + i * 34, 336 + j * 42, 34, 42); }
      const esc = (x, y, q, a, b, n) => { alpha(c, 0.55, () => { c.fillStyle = '#e8f4e0'; chemin(c, lisse([[-20, y + 44], [x - 80, y + 40], [x - 80, y + 62], [-20, y + 64]], 4)); c.fill(); }); at(c, x, y, q, () => { P.ombre(c, 10, 62, 130, 14, 0.35); P.forme(c, r, lisse([[-120, 58], [-60, 30], [40, 28], [92, -20], [110, -64], [142, -60], [150, -14], [124, 44], [90, 60]], 5), '#f6e0b0', '#d0a470', 9); P.forme(c, r, rond(-8, -18, 74, 70), a, b, 9); const p = []; for (let i = 0; i <= 26; i++) p.push(pol(-8, -18, 5 + i * 2.2, i * 0.62)); K.line(c, r, p, 8, INK, 0.7); [[112, -62, 104, -112], [138, -58, 150, -106]].forEach(t => { K.line(c, r, [[t[0], t[1]], [t[2], t[3]]], 10, INK, 0.4); K.blob(c, r, t[2], t[3], 13, 13, '#fff8e4', 6); K.blob(c, r, t[2] + 3, t[3], 5, 5, INK, 0); }); K.blob(c, r, -8, -18, 24, 24, '#fff8e4', 6); for (let i = 0; i < n; i++) K.line(c, r, [[-16 + i * 9, -30], [-16 + i * 9, -6]], 6, INK, 0.3); }); };
      esc(620, 380, 0.7, '#e8705a', '#a53528', 1); esc(360, 500, 0.82, '#6d93d4', '#2f55a4', 2); esc(520, 632, 0.92, '#f0b84c', '#b8782f', 3);
    } else if (k === 4) { // l'avis de recherche : un beau cadre, et personne dedans. On ne sait plus qui
      c.fillStyle = degrade(c, 0, 0, 0, 700, '#5f7a94', '#33485f'); c.fillRect(0, 0, 1100, 700); for (let i = 0; i < 14; i++) K.line(c, r, [[i * 84, -10], [i * 84 - 40, 710]], 5, '#4a6480', 2); P.portee(c, x => { x.fillStyle = '#000'; x.fillRect(365, 74, 370, 470); }, 18, 22, 12, 0.45);
      P.forme(c, r, arrondi(362, 70, 738, 546, 20), '#f0c04a', '#a9702f', 11); K.shape(c, r, arrondi(386, 94, 714, 522, 12), null, 5); [[362, 70], [738, 70], [362, 546], [738, 546]].forEach(q => { K.blob(c, r, q[0], q[1], 26, 26, '#e3a83c', 8); K.blob(c, r, q[0], q[1], 10, 10, '#8f5a2a', 0); }); P.forme(c, r, carre(412, 120, 276, 376), '#e9dfc6', '#cbbd9c', 9);
      // la place de quelqu'un : une forme plus claire, à peine
      alpha(c, 0.55, () => { c.fillStyle = '#f8f1dc'; c.save(); c.filter = 'blur(9px)'; c.beginPath(); c.ellipse(550, 256, 58, 70, 0, 0, TAU); c.fill(); c.beginPath(); c.ellipse(550, 460, 122, 120, 0, PI, TAU); c.fill(); c.restore(); }); [[250, 600, 1], [850, 600, 1]].forEach(q => { P.halo(c, q[0], q[1] - 160, 150, '255,220,150', 0.5); P.bougie(c, r, q[0], q[1], 130, 46, '#fff4dc'); P.flamme(c, q[0], q[1] - 136, 17, 60, 0, {}); }); P.forme(c, r, [[-20, 600], [1120, 600], [1120, 720], [-20, 720]], '#8a5a44', '#54342e', 9);
      at(c, 550, 606, 1, () => { [-60, -20, 24, 62].forEach((x, i) => { K.line(c, r, fil([[x, 8], [x * 1.1, -26], [x * 1.3, -52]]), 7, '#4e7a4e', 0.5); for (let j = 0; j < 6; j++) K.blob(c, r, x * 1.3 + Math.cos(j * TAU / 6) * 11, -56 + Math.sin(j * TAU / 6) * 11, 8, 8, i % 2 ? '#f3ead0' : '#b9a0d0', 3.4); K.blob(c, r, x * 1.3, -56, 7, 7, OCRE, 3); }); });
    } else { // la mire : fin des programmes. L'œil ne dort pas
      c.fillStyle = '#3a4460'; c.fillRect(0, 0, 1100, 700); for (let i = 0; i <= 11; i++) K.line(c, r, [[i * 100, 0], [i * 100, 700]], 4, '#dfe6ee', 0.4); for (let i = 0; i <= 7; i++) K.line(c, r, [[0, i * 100], [1100, i * 100]], 4, '#dfe6ee', 0.4); P.forme(c, r, rond(550, 350, 312, 312, 60), '#efe6cf', '#cfc4a6', 11); dedans(c, rond(550, 350, 306, 306, 60), () => { ['#f3ead0', '#e3a83c', '#6d93d4', '#86a97c', '#c95a8a', '#d9573f', '#2f55a4'].forEach((q, i) => { c.fillStyle = q; c.fillRect(230 + i * 92, 130, 93, 130); }); ['#15121c', '#3f394e', '#6d667c', '#9a93a8', '#c7c1cf', '#efe9f2', '#15121c'].forEach((q, i) => { c.fillStyle = q; c.fillRect(230 + i * 92, 440, 93, 90); }); [130, 260, 440, 530].forEach(y => K.line(c, r, [[230, y], [870, y]], 8, INK, 0.6)); }); K.line(c, r, ferme(rond(550, 350, 312, 312, 60)), 11, INK, 0.8);
      P.oeil(c, r, 550, 350, 132, '#c7412f', 0.95, { lw: 12 }); [[90, 90], [1010, 90], [90, 610], [1010, 610]].forEach(q => { K.blob(c, r, q[0], q[1], 58, 58, '#efe6cf', 9); P.oeil(c, r, q[0], q[1], 34, COBALT, 0.12, { lw: 7 }); });
    }
    // le tube : des lignes, un peu de grain
    alpha(c, 0.13, () => { c.fillStyle = '#0b1020'; for (let y = 0; y < 700; y += 5) c.fillRect(0, y, 1100, 2); }); P.matiere(c, { pigment: 0.26, grain: 0.42 });
  }

  Object.assign(window.minijeux, { CHAINE: { VX, VY, VW, VH, POUPEE }, salonChaine: salon, neigeChaine: neige, cadreChaine: cadre, calmeChaine: calme, anneauChaine: anneau, contourChaine: contour, priseChaine: prise, drapChaine: drap, fuyardChaine: fuyard, chaiseChaine: chaise, boutonChaine: bouton, moletteChaine: molette, poupeeChaine: poupee, pupilleChaine: pupille, traceChaine: trace, jusChaine: jus, mainChaine: main, telecommandeChaine: telecommande, lingeChaine: linge, imageChaine: image, grainChaine: grain });
})();
