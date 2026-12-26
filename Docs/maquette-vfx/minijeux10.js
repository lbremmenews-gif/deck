// Les événements en mini-jeux, lot 10 (demande de Loïc du 24 décembre 2026, 13 h 20) : Le Casse-Tête, clin d'œil à Cube. Suite de minijeux9.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames10.cs. Règles : Rules/Flow/LiveGame10.cs.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, OS = '#f3ead0', COBALT = '#2f55a4', TAU = Math.PI * 2, PI = Math.PI;
  const lerp = (a, b, t) => a + (b - a) * t, pol = (cx, cy, q, a) => [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };
  const rond = (cx, cy, rx, ry, n) => K.ellipsePts(cx, cy, rx, ry || rx, n || 36);
  const ferme = p => p.concat([p[0], p[1]]);
  const alpha = (c, a, fn) => { c.save(); c.globalAlpha = a; fn(); c.restore(); };
  const lisse = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n; i++) { const a = p[(i + n - 1) % n], b = p[i], d = p[(i + 1) % n], e = p[(i + 2) % n]; for (let k = 0; k < (m || 5); k++) { const t = k / (m || 5), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } return o; };
  const fil = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.min(n - 1, i + 2)]; for (let k = 0; k < (m || 6); k++) { const t = k / (m || 6), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } o.push(p[n - 1]); return o; };
  const degrade = (c, x0, y0, x1, y1, ...s) => { const g = c.createLinearGradient(x0, y0, x1, y1); s.forEach((q, i) => g.addColorStop(i / (s.length - 1), q)); return g; };
  const reflet = (c, r, pts, w, a, col) => alpha(c, a === undefined ? 0.75 : a, () => K.line(c, r, pts, w || 8, col || '#fffdf4', 0.6));
  const arrondi = (x0, y0, x1, y1, q, n) => [].concat(arc(x1 - q, y0 + q, q, q, -PI / 2, 0, n || 8), arc(x1 - q, y1 - q, q, q, 0, PI / 2, n || 8), arc(x0 + q, y1 - q, q, q, PI / 2, PI, n || 8), arc(x0 + q, y0 + q, q, q, PI, PI * 1.5, n || 8));
  const chemin = (c, pts) => { c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); };
  const dedans = (c, pts, fn) => { c.save(); chemin(c, pts); c.clip(); fn(); c.restore(); };

  // ================================================================== LA SALLE : un cube vu de dedans. Le mur du fond a un demi-côté de FOND ; un mur de côté va de z = 0 (le fond) à 1,117 (le bord de l'image)
  const FOND = 190, LOIN = 1.35, COTE = 2202, TEINTES = ['#ee6a50', '#5b93dd', '#f4bd4c', '#7cbd92', '#b08ad0', '#f09a62'];
  const demi = z => FOND * LOIN / (LOIN - z);
  // un point du plafond : u de -1 à 1 le long du mur, z la profondeur ; les autres murs sont le même, tourné d'un quart
  const plaf = (u, z) => [u * demi(z), -demi(z)];
  const ligne = (u0, z0, u1, z1, n) => { const o = []; for (let i = 0; i <= (n || 1); i++) o.push(plaf(lerp(u0, u1, i / (n || 1)), lerp(z0, z1, i / (n || 1)))); return o; };
  const carreau = (u0, z0, u1, z1) => [plaf(u0, z0), plaf(u1, z0), plaf(u1, z1), plaf(u0, z1)];
  // une paupière gravée : tout dort, sauf les portes
  const dort = (c, r, pts, a) => alpha(c, a, () => { K.line(c, r, pts, 6, INK, 0.6); });

  function mur(c, r, k) {
    c.save(); c.rotate(k * PI / 2);
    const clair = k % 2 ? 0.93 : 1, ton = (a, b) => degrade(c, 0, -FOND, 0, -1101, ...[a, b].map(q => 'rgb(' + q.map(v => Math.round(v * clair)).join(',') + ')'));
    const tout = [plaf(-1, 0), plaf(1, 0), plaf(1, 1.1175), plaf(-1, 1.1175)]; chemin(c, tout); c.fillStyle = ton([176, 166, 148], [226, 214, 190]); c.fill();
    const U = [[-0.96, -0.53], [-0.47, 0.47], [0.53, 0.96]], Z = [[0.035, 0.235], [0.29, 0.73], [0.785, 1.2]];
    U.forEach((u, i) => Z.forEach((z, j) => {
      if (i === 1 && j === 1) return; const q = carreau(u[0], z[0], u[1], z[1]); chemin(c, q); c.fillStyle = ton((i + j) % 2 ? [226, 216, 196] : [212, 200, 178], (i + j) % 2 ? [255, 249, 234] : [246, 236, 214]); c.fill(); K.line(c, r, ferme(q), j === 0 ? 4 : j === 1 ? 6 : 8, INK, 0.5);
      const m = j === 0 ? 0.045 : 0.04, e = i === 1 ? 0.06 : 0.045, w = carreau(u[0] + e, z[0] + m, u[1] - e, z[1] - m); alpha(c, 0.42, () => K.line(c, r, ferme(w), j === 0 ? 2.5 : 4, INK, 0.4));
      const uc = (u[0] + u[1]) / 2, zc = lerp(z[0], z[1], j === 2 ? 0.36 : 0.5), du = (u[1] - u[0]) * (i === 1 ? 0.2 : 0.3), dz = (z[1] - z[0]) * 0.17;
      if (i === 1) { [-1, 0, 1].forEach(s => { const p = plaf(uc + s * 0.24, zc); alpha(c, 0.5, () => K.line(c, r, ferme(rond(p[0], p[1], demi(zc) * 0.055, demi(zc) * 0.042, 14)), j === 0 ? 3 : 5, INK, 0.3)); }); return; }
      const bas = []; for (let n = 0; n <= 10; n++) { const t = -1 + n / 5; bas.push(plaf(uc + du * t, zc + dz * (1 - t * t))); } dort(c, r, bas, 0.5); [-0.7, -0.25, 0.25, 0.7].forEach(t => dort(c, r, [plaf(uc + du * t, zc + dz * (1 - t * t)), plaf(uc + du * t * 1.18, zc + dz * (1 - t * t) + dz * 0.62)], 0.5));
      [[u[0] + 0.02, z[0] + 0.02], [u[1] - 0.02, z[0] + 0.02]].forEach(g => { if (j) { const p = plaf(g[0], g[1]); alpha(c, 0.55, () => K.blob(c, r, p[0], p[1], 4 + j, 4 + j, INK, 0)); } });
    }));
    // l'arête avec le mur d'à côté
    K.line(c, r, ligne(-1, 0, -1, 1.1175, 4), 11, INK, 0.7);
    c.restore();
  }

  function salle(c, r) {
    c.save(); c.translate(COTE / 2, COTE / 2); c.fillStyle = '#d8cbb0'; c.fillRect(-COTE / 2, -COTE / 2, COTE, COTE); for (let k = 0; k < 4; k++) mur(c, r, k);
    // le mur du fond, de face
    K.shape(c, r, [[-FOND, -FOND], [FOND, -FOND], [FOND, FOND], [-FOND, FOND]], '#c9bb9e', 10); const q = [-FOND + 8, -101, 101, FOND - 8];
    for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) {
      if (i === 1 && j === 1) continue; const x0 = q[i] + 4, x1 = q[i + 1] - 4, y0 = q[j] + 4, y1 = q[j + 1] - 4; K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], (i + j) % 2 ? '#ece1c8' : '#dccfb4', 4);
      if (i === 1 || j === 1) [-1, 0, 1].forEach(s => { const x = (x0 + x1) / 2 + (i === 1 ? s * 46 : 0), y = (y0 + y1) / 2 + (j === 1 ? s * 46 : 0); alpha(c, 0.5, () => K.line(c, r, ferme(rond(x, y, 11, 11, 14)), 3, INK, 0.3)); });
      else { const x = (x0 + x1) / 2, y = (y0 + y1) / 2 - 6; dort(c, r, arc(x, y, 21, 13, 0, PI, 8), 0.5); [0.5, 1.2, 1.95, 2.65].forEach(a => { const g = [x + Math.cos(a) * 21, y + Math.sin(a) * 13]; dort(c, r, [g, [x + Math.cos(a) * 30, y + Math.sin(a) * 22]], 0.5); }); }
    }
    c.restore();
    // la lumière vient des murs : plus claire au bord, un voile dans les coins du fond
    const g = c.createRadialGradient(COTE / 2, COTE / 2, 60, COTE / 2, COTE / 2, 900); g.addColorStop(0, 'rgba(70,46,60,0.20)'); g.addColorStop(0.35, 'rgba(70,46,60,0.08)'); g.addColorStop(1, 'rgba(70,46,60,0)'); c.fillStyle = g; c.fillRect(0, 0, COTE, COTE);
    // la matière est faite pour un écran : on la peint sur une feuille blanche, et on pose la feuille six fois, en miroir
    const f = P.mk(1920, 1080, x => { x.fillStyle = '#fff'; x.fillRect(0, 0, 1920, 1080); P.matiere(x, { pigment: 0.3, grain: 0.42 }); }); c.save(); c.globalCompositeOperation = 'multiply';
    for (let i = 0; i < 2; i++) for (let j = 0; j < 3; j++) { c.save(); c.translate(i ? 3840 : 0, j === 1 ? 2160 : j * 1080); c.scale(i ? -1 : 1, j === 1 ? -1 : 1); c.drawImage(f, 0, 0); c.restore(); } c.restore();
  }

  // ================================================================== LES PORTES. k : 0 fermée, 1 ouverte sur la salle d'après, 2 ouverte sur un piège. De face (240 x 240), et de côté (520 x 270, celle du plafond : le centre de la salle est à 260, 474)
  const ACIER = '#5d6687', LAITON = '#e0ad42', PORTE = '#f1e6cc';
  function lumiereDapres(c, r, pts, g) { chemin(c, pts); c.fillStyle = g; c.fill(); }
  function porte(c, r, k) {
    c.save(); c.translate(120, 120); K.shape(c, r, arrondi(-108, -108, 108, 108, 20, 5), ACIER, 10); K.line(c, r, ferme(arrondi(-97, -97, 97, 97, 14, 5)), 5, '#8d97b8', 0.4); [[-86, -86], [86, -86], [86, 86], [-86, 86]].forEach(p => K.blob(c, r, p[0] * 1.06, p[1] * 1.06, 5.5, 5.5, LAITON, 3));
    const trou = arrondi(-82, -82, 82, 82, 12, 5);
    if (k === 0) {
      P.forme(c, r, trou, PORTE, '#cdbd98', 8); alpha(c, 0.5, () => { K.line(c, r, [[-66, -66], [66, 66]], 5, INK, 0.5); K.line(c, r, [[66, -66], [-66, 66]], 5, INK, 0.5); }); K.shape(c, r, rond(0, 0, 63, 63, 40), LAITON, 8); K.shape(c, r, rond(0, 0, 50, 50, 40), '#f7edd4', 6); reflet(c, r, arc(0, 0, 56, 56, -2.6, -1.7, 10), 5, 0.8);
    } else if (k === 1) {
      K.shape(c, r, trou, '#fff2c2', 8); dedans(c, trou, () => { const g = c.createRadialGradient(0, 0, 8, 0, 0, 112); g.addColorStop(0, '#fffbe6'); g.addColorStop(0.55, '#ffe28c'); g.addColorStop(1, '#f2b750'); c.fillStyle = g; c.fillRect(-90, -90, 180, 180); alpha(c, 0.6, () => { [[-1, -1], [1, -1], [1, 1], [-1, 1]].forEach(s => K.line(c, r, [[s[0] * 34, s[1] * 34], [s[0] * 86, s[1] * 86]], 5, '#8a5a1e', 0.4)); K.line(c, r, ferme([[-34, -34], [34, -34], [34, 34], [-34, 34]]), 5, '#8a5a1e', 0.4); }); });
      K.line(c, r, ferme(trou), 8, INK, 0.4);
    } else { K.shape(c, r, trou, '#2a1436', 8); dedans(c, trou, () => { const g = c.createRadialGradient(0, 0, 6, 0, 0, 100); g.addColorStop(0, '#120816'); g.addColorStop(1, '#6b2148'); c.fillStyle = g; c.fillRect(-90, -90, 180, 180); }); for (let s = 0; s < 4; s++) { c.save(); c.rotate(s * PI / 2); [-57, -19, 19, 57].forEach(x => K.shape(c, r, [[x - 18, -81], [x + 18, -81], [x + 1, -46]], '#fdf6e2', 5)); c.restore(); } }
    c.restore();
  }
  function trappe(c, r, k) {
    c.save(); c.translate(260, 474); const cadre = (u, a, b) => [plaf(-u, a), plaf(u, a), plaf(u, b), plaf(-u, b)]; K.shape(c, r, cadre(0.565, 0.2, 0.8), ACIER, 10); K.line(c, r, ferme(cadre(0.52, 0.232, 0.764)), 5, '#8d97b8', 0.4);
    [[-0.54, 0.216], [0.54, 0.216], [0.54, 0.782], [-0.54, 0.782]].forEach((q, i) => { const p = plaf(q[0], q[1]); K.blob(c, r, p[0], p[1], i < 2 ? 4 : 7, i < 2 ? 4 : 6, LAITON, 3); }); const trou = cadre(0.46, 0.262, 0.732);
    const cercle = q => { const o = []; for (let i = 0; i < 40; i++) { const a = i * TAU / 40; o.push(plaf(Math.cos(a) * q, 0.5 + Math.sin(a) * q * 0.5)); } return o; };
    if (k === 0) {
      P.forme(c, r, trou, '#ddd0ae', PORTE, 8); alpha(c, 0.5, () => { K.line(c, r, [plaf(-0.37, 0.31), plaf(0.37, 0.69)], 5, INK, 0.5); K.line(c, r, [plaf(0.37, 0.31), plaf(-0.37, 0.69)], 5, INK, 0.5); }); K.shape(c, r, cercle(0.35), LAITON, 8); K.shape(c, r, cercle(0.285), '#f7edd4', 6);
    } else if (k === 1) {
      K.shape(c, r, trou, '#ffe28c', 8); dedans(c, trou, () => { c.fillStyle = degrade(c, 0, -234, 0, -430, '#fffbe6', '#ffe08a', '#f2b750'); c.fillRect(-260, -474, 520, 270); // la salle d'après, au-dessus : son mur du fond, puis ses arêtes
        const loin = [plaf(-0.2, 0.32), plaf(0.2, 0.32), plaf(0.22, 0.5), plaf(-0.22, 0.5)]; alpha(c, 0.6, () => { K.line(c, r, ferme(loin), 5, '#8a5a1e', 0.4); [[-0.46, 0.262], [0.46, 0.262], [0.46, 0.732], [-0.46, 0.732]].forEach((q, i) => K.line(c, r, [loin[i], plaf(q[0], q[1])], 5, '#8a5a1e', 0.4)); }); });
      K.line(c, r, ferme(trou), 8, INK, 0.4);
    } else {
      K.shape(c, r, trou, '#2a1436', 8); dedans(c, trou, () => { const g = c.createRadialGradient(0, -316, 6, 0, -316, 190); g.addColorStop(0, '#120816'); g.addColorStop(1, '#6b2148'); c.fillStyle = g; c.fillRect(-260, -474, 520, 270); });
      [-0.33, -0.11, 0.11, 0.33].forEach(u => { K.shape(c, r, [plaf(u - 0.1, 0.732), plaf(u + 0.1, 0.732), plaf(u, 0.62)], '#fdf6e2', 6); K.shape(c, r, [plaf(u - 0.1, 0.262), plaf(u + 0.1, 0.262), plaf(u, 0.365)], '#fdf6e2', 4); });
      [0.35, 0.49, 0.63].forEach(z => [-1, 1].forEach(s => K.shape(c, r, [plaf(s * 0.46, z - 0.05), plaf(s * 0.46, z + 0.05), plaf(s * 0.33, z)], '#fdf6e2', 5)));
    }
    c.restore();
  }

  // ---- l'œil d'une porte (140 x 110) : 0 il dort, 1 il te regarde, 2 il te fait de l'œil, 3 il regarde ailleurs
  function oeil(c, r, k) {
    c.save(); c.translate(70, 56);
    if (k === 0) { K.line(c, r, arc(0, -8, 45, 23, 0.12, PI - 0.12, 14), 9, INK, 0.5); [0.55, 1.1, 1.57, 2.04, 2.6].forEach(a => K.line(c, r, [pol(0, 0, 0, 0).map((_, i) => i ? -8 + Math.sin(a) * 23 : Math.cos(a) * 45), [Math.cos(a) * 58, -8 + Math.sin(a) * 38]], 6, INK, 0.3)); c.restore(); return; }
    if (k === 2) { K.line(c, r, arc(0, 22, 47, 36, PI + 0.16, TAU - 0.16, 14), 11, INK, 0.5); [[-46, 14, -62, 4], [-26, -10, -36, -26], [0, -15, 0, -33], [26, -10, 36, -26], [46, 14, 62, 4]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 6, INK, 0.3)); K.line(c, r, arc(0, 34, 26, 8, 0.3, PI - 0.3, 8), 5, INK, 0.3); c.restore(); return; }
    const am = [].concat(arc(0, 30, 60, 58, PI + 0.52, TAU - 0.52, 14), arc(0, -30, 60, 58, 0.52, PI - 0.52, 14)); K.shape(c, r, am, '#fffaf0', 9); const dx = k === 3 ? 24 : 0;
    dedans(c, am, () => { K.blob(c, r, dx, -1, 25, 26, k === 3 ? '#d9a531' : COBALT, 6); K.blob(c, r, dx + (k === 3 ? 5 : 0), -1, 11, 12, INK, 0); K.blob(c, r, dx - 8, -10, 6, 6, '#ffffff', 0); }); K.line(c, r, ferme(am), 9, INK, 0.4);
    [[-34, -26, -46, -42], [-12, -34, -16, -52], [12, -34, 16, -52], [34, -26, 46, -42]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 6, INK, 0.3)); c.restore();
  }

  // ---- les trois pièges (200 x 200) : 0 le froid, 1 la presse, 2 la grille
  function piege(c, r, k) {
    c.save(); c.translate(100, 100);
    if (k === 0) {
      P.halo(c, 0, 0, 96, '190,235,255', 0.85); const b = pol2 => { for (let i = 0; i < 6; i++) { c.save(); c.rotate(i * TAU / 6); pol2(); c.restore(); } };
      b(() => { K.line(c, r, [[0, -6], [0, -78]], 19, INK, 0.3); K.line(c, r, [[0, -46], [-20, -66]], 16, INK, 0.3); K.line(c, r, [[0, -46], [20, -66]], 16, INK, 0.3); }); b(() => { K.line(c, r, [[0, 0], [0, -78]], 9, '#dff5ff', 0.3); K.line(c, r, [[0, -46], [-20, -66]], 7, '#dff5ff', 0.3); K.line(c, r, [[0, -46], [20, -66]], 7, '#dff5ff', 0.3); }); K.blob(c, r, 0, 0, 15, 15, '#8fd0f2', 6);
    } else if (k === 1) {
      [-1, 1].forEach(s => { c.save(); c.scale(1, s); K.shape(c, r, [[-13, -96], [13, -96], [13, -54], [-13, -54]], '#8d97b8', 6); P.forme(c, r, arrondi(-72, -58, 72, -20, 9, 4), '#fdf6e2', '#d8c7a0', 8); [-44, 0, 44].forEach(x => K.blob(c, r, x, -39, 8, 8, INK, 0)); [-48, -16, 16, 48].forEach(x => K.shape(c, r, [[x - 15, -20], [x + 15, -20], [x, -5]], '#8d97b8', 5)); c.restore(); });
    } else {
      P.halo(c, 0, 0, 96, '255,240,190', 0.6); [-51, -17, 17, 51].forEach(x => { K.line(c, r, [[x, -80], [x, 80]], 11, INK, 0.3); K.line(c, r, [[-80, x], [80, x]], 11, INK, 0.3); }); [-51, -17, 17, 51].forEach(x => { K.line(c, r, [[x, -80], [x, 80]], 5, '#e8eefc', 0.3); K.line(c, r, [[-80, x], [80, x]], 5, '#e8eefc', 0.3); });
      [[-51, -17], [17, 51], [51, -51]].forEach(q => { const p = []; for (let i = 0; i < 8; i++) p.push(pol(q[0], q[1], i % 2 ? 5 : 20, i * PI / 4)); K.shape(c, r, p, '#fff6c8', 0); });
    }
    c.restore();
  }

  // ---- ce qu'un piège fait d'un joueur, autour ou à la place de son médaillon (150 x 150) : 0 le glaçon se pose dessus, 1 le dé se met dessous
  function forme(c, r, k) {
    if (k === 0) {
      const face = arrondi(22, 34, 124, 134, 14, 5), haut = [[24, 36], [46, 12], [142, 12], [122, 36]], cote = [[124, 38], [142, 14], [142, 112], [124, 130]];
      alpha(c, 0.62, () => { K.shape(c, r, haut, '#e9f8ff', 0); K.shape(c, r, cote, '#8cc6e8', 0); }); alpha(c, 0.4, () => K.shape(c, r, face, '#a9dcf5', 0)); [haut, cote, face].forEach(q => K.line(c, r, ferme(q), 8, INK, 0.5));
      reflet(c, r, [[36, 60], [36, 48], [50, 48]], 7, 0.95, '#ffffff'); reflet(c, r, [[108, 108], [108, 120], [96, 120]], 6, 0.8, '#ffffff'); reflet(c, r, [[60, 22], [92, 22]], 5, 0.9, '#ffffff'); [[40, 134, 146], [96, 134, 143]].forEach(q => { K.line(c, r, [[q[0], q[1]], [q[0], q[2]]], 10, INK, 0.2); K.line(c, r, [[q[0], q[1] - 4], [q[0], q[2] - 2]], 4, '#cdeeff', 0.2); });
      return;
    }
    const haut = [[14, 36], [38, 10], [142, 10], [122, 36]], cote = [[124, 38], [144, 12], [144, 114], [124, 140]]; K.shape(c, r, haut, '#fffaf0', 8); K.shape(c, r, cote, '#d9c9a4', 8); P.forme(c, r, arrondi(12, 34, 126, 144, 16, 5), '#fdf4dc', '#e8d8b2', 9);
    [[30, 52], [108, 52], [30, 126], [108, 126]].forEach(q => K.blob(c, r, q[0], q[1], 8, 8, RED, 0)); [[60, 22], [104, 22]].forEach(q => K.blob(c, r, q[0], q[1], 8, 5, INK, 0)); [[134, 46], [134, 76], [134, 104]].forEach(q => K.blob(c, r, q[0], q[1], 4.5, 7, INK, 0));
  }
  // 2 : en morceaux. Le médaillon coupé en neuf et remonté presque juste (150 x 150, im : 160 x 160) : on reconnaît encore la tête, mais trois cubes ne sont pas à leur place
  function morceaux(c, r, im) {
    const ordre = [0, 1, 5, 3, 4, 8, 6, 7, 2], tour = [0, 0, 1, 0, 0, 2, 0, 0, 3], q = 40, m = 18, s = (160 - 2 * m) / 3; ordre.forEach((o, i) => {
      const x = 75 + (i % 3 - 1) * (q + 5), y = 75 + (Math.floor(i / 3) - 1) * (q + 5); c.save(); c.translate(x, y); c.rotate(tour[i] * PI / 2 + [-0.07, 0.03, 0.12, 0.05, -0.03, -0.1, -0.05, 0.06, 0.1][i]); c.fillStyle = '#f7edd4'; c.fillRect(-q / 2, -q / 2, q, q); c.drawImage(im, m + (o % 3) * s, m + Math.floor(o / 3) * s, s, s, -q / 2, -q / 2, q, q); K.line(c, r, ferme([[-q / 2, -q / 2], [q / 2, -q / 2], [q / 2, q / 2], [-q / 2, q / 2]]), 5, INK, 0.5); c.restore();
    });
  }

  // ---- la botte (190 x 190), et ce qu'il en reste (160 x 110)
  function botte(c, r) {
    const dessus = lisse([[58, 22], [112, 16], [118, 62], [120, 96], [150, 112], [172, 134], [170, 152], [120, 156], [62, 154], [54, 120], [58, 70]]); P.forme(c, r, dessus, '#b5683a', '#7c3f22', 10);
    K.shape(c, r, lisse([[56, 150], [118, 152], [172, 148], [176, 164], [120, 172], [54, 168]]), '#3b2a2c', 7); K.shape(c, r, lisse([[52, 16], [84, 24], [118, 10], [122, 32], [86, 42], [54, 36]]), '#e9b85c', 8);
    [[62, 92, 88, 84], [70, 106, 98, 96], [82, 118, 112, 106]].forEach(q => K.line(c, r, [[q[0] + 14, q[1] - 6], [q[2] + 16, q[3] + 4]], 7, '#fdf4dc', 0.4)); K.shape(c, r, rond(150, 134, 12, 9, 14), '#3b1d14', 4); K.blob(c, r, 151, 134, 6, 5, '#eab68f', 0); reflet(c, r, [[72, 52], [72, 82]], 8, 0.5, '#f0a878'); K.line(c, r, fil([[118, 24], [136, 14], [144, 30], [130, 38]]), 6, INK, 0.3);
  }
  function miettes(c, r) {
    [[34, 70, 26, -0.3, '#b5683a'], [72, 40, 30, 0.25, '#e9b85c'], [112, 74, 28, 0.5, '#7c3f22'], [78, 86, 22, -0.1, '#b5683a'], [134, 40, 18, 0.8, '#3b2a2c']].forEach(q => at(c, q[0], q[1], 1, () => { const h = q[2] / 2, d = h * 0.6; K.shape(c, r, [[-h, -h], [-h + d, -h - d], [h + d, -h - d], [h, -h]], '#fdf4dc', 4); K.shape(c, r, [[h, -h], [h + d, -h - d], [h + d, h - d], [h, h]], '#5d2f1a', 4); K.shape(c, r, [[-h, -h], [h, -h], [h, h], [-h, h]], q[4], 5); }, q[3]));
  }

  // ---- la croix de celui qui a parlé (170 x 170), les planches d'une porte clouée (260 x 210), la plaque du numéro (104 x 42), les cases du haut (72 x 72)
  function croix(c, r) { const b = (a, d) => { K.line(c, r, fil([a, [lerp(a[0], d[0], 0.5) + 4, lerp(a[1], d[1], 0.5) - 5], d]), 37, INK, 1.2); }; const n = (a, d) => K.line(c, r, fil([a, [lerp(a[0], d[0], 0.5) + 4, lerp(a[1], d[1], 0.5) - 5], d]), 23, '#e0402c', 1.2); b([26, 28], [144, 144]); b([142, 24], [28, 146]); n([26, 28], [144, 144]); n([142, 24], [28, 146]); }
  function planches(c, r) {
    [[30, 52, 232, 34, 0], [24, 160, 236, 172, 1], [40, 178, 222, 30, 2]].forEach((q, i) => { const dx = q[2] - q[0], dy = q[3] - q[1], l = Math.hypot(dx, dy), nx = -dy / l * 19, ny = dx / l * 19; P.forme(c, r, [[q[0] - nx, q[1] - ny], [q[2] - nx, q[3] - ny], [q[2] + nx - 6, q[3] + ny], [q[0] + nx + 7, q[1] + ny]], ['#d9a066', '#c98d52', '#e2ad74'][i], '#8f5c30', 8); [0.09, 0.91].forEach(t => [-6, 7].forEach(o => K.blob(c, r, q[0] + dx * t + nx * o / 19, q[1] + dy * t + ny * o / 19, 4.5, 4.5, '#3b2a2c', 0))); alpha(c, 0.4, () => K.line(c, r, [[q[0] + dx * 0.2, q[1] + dy * 0.2], [q[0] + dx * 0.76, q[1] + dy * 0.76]], 3, '#6b4022', 0.8)); });
  }
  function plaque(c, r) { K.shape(c, r, arrondi(5, 5, 99, 37, 8, 4), '#33384f', 6); [[13, 21], [91, 21]].forEach(q => K.blob(c, r, q[0], q[1], 3.4, 3.4, LAITON, 0)); }
  function caseCube(c, r, plein) { const f = plein ? ['#ffd45e', '#fff0b4', '#d99a2e'] : ['#6b6f88', '#878ca8', '#4e5269']; K.shape(c, r, [[8, 24], [24, 8], [64, 8], [48, 24]], f[1], 5); K.shape(c, r, [[48, 24], [64, 8], [64, 48], [48, 64]], f[2], 5); K.shape(c, r, [[8, 24], [48, 24], [48, 64], [8, 64]], f[0], 6); if (plein) K.line(c, r, [[18, 44], [26, 53], [40, 35]], 7, INK, 0.3); }

  // ================================================================== ENTRE DEUX SALLES : rien que des cubes
  function entre(c, r) {
    c.fillStyle = '#241f45'; c.fillRect(0, 0, 1920, 1080); const w = 104, h = 60, T = [['#4a4382', '#322b61', '#271f4d'], ['#5a4a86', '#3a2f65', '#2a2150'], ['#3f4d8a', '#2c3568', '#222953']];
    for (let j = -1; j < 13; j++) for (let i = -1; i < 11; i++) {
      const x = i * w * 2 + (j % 2 ? w : 0), y = j * h * 1.55, t = T[(i * 7 + j * 5 + 30) % 3]; K.shape(c, r, [[x, y], [x + w, y + h * 0.5], [x, y + h], [x - w, y + h * 0.5]], t[0], 5); K.shape(c, r, [[x - w, y + h * 0.5], [x, y + h], [x, y + h * 2.05], [x - w, y + h * 1.55]], t[1], 5); K.shape(c, r, [[x, y + h], [x + w, y + h * 0.5], [x + w, y + h * 1.55], [x, y + h * 2.05]], t[2], 5);
      if ((i * 13 + j * 7 + 40) % 11 === 0) alpha(c, 0.8, () => { K.shape(c, r, [[x - w * 0.62, y + h * 1.0], [x - w * 0.36, y + h * 1.13], [x - w * 0.36, y + h * 1.52], [x - w * 0.62, y + h * 1.39]], '#f0b33f', 4); });
    }
    P.matiere(c, { pigment: 0.3, grain: 0.4 }); L.vignette(c, 0.35, 960, 540, 620, 1280);
  }

  // ================================================================== DEHORS : la boîte est un jouet, et quelqu'un joue avec
  // la face de devant du jouet : le petit carré k (0 à 8), avec sa porte et son œil qui dort
  const FACES = ['#ee6a50', '#5b93dd', '#f4bd4c', '#7cbd92', '#f3ead0', '#b08ad0', '#f4bd4c', '#ee6a50', '#5b93dd'], COTES = ['#c04a37', '#3f6fb5', '#c8912c', '#5a9470', '#8866a8', '#c04a37', '#3f6fb5', '#5a9470', '#c8912c'], HAUTS = ['#f9c56a', '#8fbbf0', '#f58c74', '#f3ead0', '#a5d6b4', '#c9a9e4', '#8fbbf0', '#f58c74', '#f9c56a'];
  const petit = (c, r, x, y, w, h, col, vu) => { P.forme(c, r, arrondi(x, y, x + w, y + h, 12, 4), col, col, 7); reflet(c, r, [[x + 16, y + 30], [x + 16, y + 16], [x + 34, y + 16]], 6, 0.6); const cx = x + w / 2, cy = y + h / 2; if (!vu) return; K.shape(c, r, arrondi(cx - w * 0.27, cy - h * 0.27, cx + w * 0.27, cy + h * 0.27, 7, 3), '#f7edd4', 5); K.line(c, r, arc(cx, cy - 4, w * 0.15, h * 0.09, 0.1, PI - 0.1, 8), 4.5, INK, 0.3); [0.6, 1.57, 2.54].forEach(a => K.line(c, r, [[cx + Math.cos(a) * w * 0.15, cy - 4 + Math.sin(a) * h * 0.09], [cx + Math.cos(a) * w * 0.2, cy - 4 + Math.sin(a) * h * 0.16]], 3.4, INK, 0.2)); };
  // un doigt posé sur le bord, vers le jouet (s : 1 il vient de gauche) : l'ongle, les plis, et l'œil de la phalange
  const PEAU = '#ecba94';
  const doigt = (c, r, x, y, l, w, a, s) => at(c, x, y, 1, () => { c.scale(s, 1); const bord = fil([[-l, -w * 0.5], [-l * 0.5, -w * 0.54], [-w * 0.45, -w * 0.5], [0, -w * 0.3], [w * 0.1, 0], [0, w * 0.32], [-w * 0.45, w * 0.5], [-l * 0.5, w * 0.54], [-l, w * 0.5]]); chemin(c, bord); c.fillStyle = degrade(c, -l, 0, -l + 90, 0, PEAU + '00', PEAU); c.fill(); K.line(c, r, bord.slice(3, -3), 9, INK, 0.7); [-0.5, -0.44].forEach(t => alpha(c, 0.45, () => K.line(c, r, arc(l * t - w * 0.1, 0, w * 0.12, w * 0.36, -1.1, 1.1, 6), 4, '#a9674a', 0.3))); K.shape(c, r, lisse([[-w * 0.52, -w * 0.27], [-w * 0.16, -w * 0.24], [-w * 0.05, 0], [-w * 0.16, w * 0.25], [-w * 0.52, w * 0.28], [-w * 0.62, 0]]), '#fbe3cf', 5); P.oeil(c, r, -l * 0.62, 0, w * 0.27, COBALT, 0.9, { lw: 4 }); }, a);
  function jouet(c, r, tourne) {
    const X0 = 250, Y0 = 150, q = 128, g = 9, H = [92, -84];
    // le dessus et le côté, en biais
    const biais = (px, py, w) => { const m = (i, j) => [px + i * (q + g) + j * H[0] / 3, py + j * H[1] / 3]; for (let j = 0; j < 3; j++) for (let i = 0; i < 3; i++) { const p0 = m(i, j), p1 = m(i, j + 1); K.shape(c, r, [[p0[0] + 4, p0[1] - 2], [p0[0] + q, p0[1] - 2], [p1[0] + q, p1[1] + 3], [p1[0] + 4, p1[1] + 3]], HAUTS[(j * 3 + i + w) % 9], 6); } };
    const cote = (px, py, n0, n1) => { for (let j = 0; j < 3; j++) for (let i = n0; i < n1; i++) { const a = [px + j * H[0] / 3, py + i * (q + g) + j * H[1] / 3]; K.shape(c, r, [[a[0] + 3, a[1] + 4], [a[0] + H[0] / 3 - 1, a[1] + H[1] / 3 + 4], [a[0] + H[0] / 3 - 1, a[1] + q + H[1] / 3], [a[0] + 3, a[1] + q]], COTES[(i * 3 + j) % 9], 6); } };
    const W = 3 * q + 4 * g; K.shape(c, r, [[X0 - g, Y0 - g], [X0 - g + H[0], Y0 - g + H[1]], [X0 + W + H[0], Y0 - g + H[1]], [X0 + W + H[0], Y0 + W + H[1]], [X0 + W, Y0 + W], [X0 - g, Y0 + W]], '#1f1a2c', 12);
    if (!tourne) { biais(X0, Y0 - g, 0); cote(X0 + W, Y0, 0, 3); for (let k = 0; k < 9; k++) petit(c, r, X0 + (k % 3) * (q + g), Y0 + Math.floor(k / 3) * (q + g), q, q, FACES[k], true); }
    else {
      cote(X0 + W, Y0, 1, 3); for (let k = 3; k < 9; k++) petit(c, r, X0 + (k % 3) * (q + g), Y0 + Math.floor(k / 3) * (q + g), q, q, FACES[k], true);
      // l'étage du haut, à mi-tour : deux faces à la fois, et le dessus de travers
      K.shape(c, r, [[X0 - 70, Y0 - 34], [X0 + 120, Y0 - 104], [X0 + W + 96, Y0 - 62], [X0 + W + 96, Y0 + 58], [X0 + 236, Y0 + q + 10], [X0 - 70, Y0 + 96]], '#1f1a2c', 11);
      const bout = [[X0 - 62, Y0 - 28], [X0 + 236, Y0 + 8], [X0 + W + 88, Y0 - 54], [X0 + 122, Y0 - 96]], m2 = (u, v) => [lerp(lerp(bout[0][0], bout[1][0], u), lerp(bout[3][0], bout[2][0], u), v), lerp(lerp(bout[0][1], bout[1][1], u), lerp(bout[3][1], bout[2][1], u), v)];
      for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) K.shape(c, r, [m2(i / 3 + 0.015, j / 3 + 0.02), m2((i + 1) / 3 - 0.015, j / 3 + 0.02), m2((i + 1) / 3 - 0.015, (j + 1) / 3 - 0.02), m2(i / 3 + 0.015, (j + 1) / 3 - 0.02)], HAUTS[(i * 3 + j + 4) % 9], 5);
      for (let i = 0; i < 3; i++) { const a = m2(i / 3 + 0.02, 0), b = m2((i + 1) / 3 - 0.02, 0); K.shape(c, r, [[a[0], a[1] + 8], [b[0], b[1] + 8], [b[0], b[1] + 118], [a[0], a[1] + 116]], FACES[(i + 1) % 3], 6); }
      for (let i = 0; i < 3; i++) { const a = m2(1, i / 3 + 0.02), b = m2(1, (i + 1) / 3 - 0.02); K.shape(c, r, [[a[0], a[1] + 8], [b[0], b[1] + 8], [b[0], b[1] + 112], [a[0], a[1] + 118]], COTES[i], 6); }
    }
    // les doigts : quatre de chaque côté, le pouce est derrière
    const dy = tourne ? 26 : 0; [[0, 60, -0.12], [1, 168, -0.03], [2, 276, 0.05], [3, 372, 0.14]].forEach(d => { const haut = tourne && d[0] === 0; doigt(c, r, X0 + (haut ? -4 : 46) - Math.abs(d[0] - 1.4) * 9, Y0 + d[1] + (haut ? -6 : dy * 0.3), 250, 74, d[2] - (haut ? 0.16 : 0), 1); doigt(c, r, X0 + W + H[0] * 0.55 + (haut ? 34 : 0) + Math.abs(d[0] - 1.4) * 9 - 26, Y0 + d[1] - 30 + (haut ? -14 : dy * 0.3), 250, 74, -d[2] + (haut ? 0.2 : 0), -1); });
  }

  function dehors(c, r) {
    P.ciel(c, 0, 1080, [[0, '#4d86d6'], [0.55, '#8fbdf0'], [1, '#fbe3b4']]); P.halo(c, 960, 300, 760, '255,240,190', 0.75);
    [[150, 930, 1.5], [560, 1010, 1.2], [1010, 1030, 1.6], [1440, 1000, 1.25], [1800, 930, 1.5]].forEach(q => at(c, q[0], q[1], q[2], () => P.forme(c, r, lisse([[-150, 60], [-160, 10], [-104, -22], [-64, -66], [6, -62], [44, -92], [104, -56], [150, -14], [168, 52]]), '#fffaf0', '#f0d9b8', 8)));
    // les ailes, couvertes d'yeux
    [-1, 1].forEach(s => { c.save(); c.translate(960, 0); c.scale(s, 1);
      // trois rangs de plumes, des longues vers les courtes ; un œil au bout de chacune
      [[720, 9, -1.02, 0.62, 104, '#f7efdb', '#dcc9a0'], [500, 8, -0.98, 0.58, 92, '#f6cf6c', '#d9a23a'], [310, 7, -0.94, 0.52, 80, '#fffaf0', '#e6d7b4']].forEach((g, n) => { for (let i = 0; i < g[1]; i++) {
        const a = lerp(g[3], g[2], i / (g[1] - 1)), l = g[0] * (0.82 + 0.18 * Math.sin((i + 1) / g[1] * PI)), w = g[4] * 0.5; at(c, 250, 430, 1, () => { P.forme(c, r, lisse([[60, -w * 0.4], [l * 0.55, -w * 0.96], [l * 0.9, -w * 0.86], [l, 0], [l * 0.9, w * 0.86], [l * 0.55, w * 0.96], [60, w * 0.4]]), g[5], g[6], 10); alpha(c, 0.5, () => K.line(c, r, [[l * 0.3, 0], [l * 0.72, 0]], 5, '#8f7443', 0.6)); P.oeil(c, r, l * 0.85, 0, 25 - n * 2, [COBALT, RED, '#5a9470'][(i + n) % 3], 0.9, { lw: 6, dx: -0.24 }); }, a);
      } }); c.restore(); });
    // la tête : une roue d'yeux, et un seul grand œil qui louche sur le jouet
    P.halo(c, 960, 190, 380, '255,226,130', 0.9); K.line(c, r, ferme(rond(960, 190, 318, 172, 60)), 62, INK, 0.6); K.line(c, r, ferme(rond(960, 190, 318, 172, 60)), 44, '#f0b33f', 0.6); K.line(c, r, ferme(rond(960, 190, 334, 184, 60)), 5, '#ffe9ae', 0.6);
    for (let i = 0; i < 18; i++) { const a = i * TAU / 18 + 0.1, p = [960 + Math.cos(a) * 318, 190 + Math.sin(a) * 172]; P.oeil(c, r, p[0], p[1], 19, i % 3 ? COBALT : RED, 0.9, { lw: 5, dx: -Math.cos(a) * 0.3 }); }
    const g = [].concat(arc(960, 330, 268, 268, PI + 0.62, TAU - 0.62, 20), arc(960, 20, 268, 268, 0.62, PI - 0.62, 20)); K.shape(c, r, g, '#fffaf0', 13); dedans(c, g, () => { K.blob(c, r, 960, 214, 82, 84, COBALT, 10); for (let i = 0; i < 22; i++) { const a = i * TAU / 22; alpha(c, 0.6, () => K.line(c, r, [pol(960, 214, 46, a), pol(960, 214, 74, a)], 5, '#9fc2f2', 0.3)); } K.blob(c, r, 960, 222, 36, 38, INK, 0); K.blob(c, r, 932, 184, 17, 15, '#ffffff', 0); }); K.line(c, r, ferme(g), 13, INK, 0.5);
    [-0.8, -0.4, 0, 0.4, 0.8].forEach(t => K.line(c, r, [[960 + t * 210, 62 + t * t * 62], [960 + t * 256, 10 + t * t * 44]], 10, INK, 0.4));
    // les paumes et les manches, derrière le jouet (posé à 960, 500) ; celle de droite est un peu plus loin, le côté du jouet dépasse : les doigts partent de la paume
    [-1, 1].forEach(s => { c.save(); c.translate(s > 0 ? 1012 : 960, 0); c.scale(s, 1); P.forme(c, r, lisse([[700, 1100], [560, 940], [470, 830], [520, 730], [640, 700], [800, 760], [960, 880], [1010, 1100]]), '#fffaf0', '#dcc9a0', 12); K.line(c, r, fil([[520, 742], [590, 812], [700, 900], [760, 1090]]), 8, '#cdb68a', 0.8); P.forme(c, r, lisse([[300, 330], [372, 300], [440, 340], [560, 560], [640, 720], [548, 812], [420, 760], [330, 640], [290, 470]]), PEAU, '#eab58e', 12); P.oeil(c, r, 536, 730, 40, RED, 0.9, { lw: 7, dx: -0.3 }); c.restore(); });
    P.lumiere(c, { ombre: '#4a3a5a', force: 0.05, haut: 0.02, bas: 0.06, feux: [{ x: 960, y: 260, r: 760, k: 1, c: '255,246,214', a: 0.2 }] }); P.matiere(c, { pigment: 0.26, grain: 0.42 }); L.vignette(c, 0.16, 960, 540, 900, 1400);
  }

  // ---- le plan (260 x 240) : cinq cases sur cinq, et une qui manque
  function plan(c, r) {
    K.shape(c, r, [[22, 30], [92, 18], [166, 32], [238, 20], [244, 208], [168, 222], [94, 206], [18, 220]], '#f7edd4', 9); alpha(c, 0.4, () => { K.line(c, r, [[92, 20], [94, 206]], 5, '#8f7d5a', 0.6); K.line(c, r, [[166, 32], [168, 222]], 5, '#8f7d5a', 0.6); }); const T = ['#ee6a50', '#5b93dd', '#f4bd4c', '#7cbd92', '#b08ad0'];
    for (let j = 0; j < 4; j++) for (let i = 0; i < 5; i++) { const x = 40 + i * 38, y = 44 + j * 40 + Math.sin(i * 1.3) * 3; if (i === 3 && j === 1) { K.shape(c, r, [[x, y], [x + 31, y], [x + 31, y + 32], [x, y + 32]], '#1f1a2c', 5); continue; } K.shape(c, r, [[x, y], [x + 31, y], [x + 31, y + 32], [x, y + 32]], T[(i * 2 + j * 3) % 5], 4); }
    K.line(c, r, [[122, 134], [142, 152]], 9, INK, 0.3); K.line(c, r, [[142, 134], [122, 152]], 9, INK, 0.3);
  }

  Object.assign(window.minijeux, { CUBE: { FOND, LOIN, COTE, TEINTES }, salleCube: salle, porteCube: porte, trappeCube: trappe, oeilCube: oeil, piegeCube: piege, formeCube: forme, morceauxCube: morceaux, botteCube: botte, miettesCube: miettes, croixCube: croix, planchesCube: planches, plaqueCube: plaque, caseCube, entreCube: entre, jouetCube: jouet, dehorsCube: dehors, planCube: plan });
})();
