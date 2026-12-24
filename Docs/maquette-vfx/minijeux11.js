// Les événements en mini-jeux, lot 11 (demande de Loïc du 24 décembre 2026, 13 h 20) : Au Coin du Bois, clin d'œil au Projet Blair Witch. Suite de minijeux10.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames11.cs. Règles : Rules/Flow/LiveGame11.cs.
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

  // ================================================================== LE BOIS : des brindilles, de la ficelle, et des yeux aux nœuds
  const BOIS = '#a0693d', SOMBRE = '#6b4329', CLAIR = '#e0a96c', FICELLE = '#e9d6a2', ROBE = '#c43a36', ROBE2 = '#8c2436';
  // une ligne qui a une épaisseur, de w0 à w1
  const ruban = (p, w0, w1) => { const g = [], d = [], n = p.length; for (let i = 0; i < n; i++) { const a = p[Math.max(0, i - 1)], b = p[Math.min(n - 1, i + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, nx = -(b[1] - a[1]) / l, ny = (b[0] - a[0]) / l, w = lerp(w0, w1, i / (n - 1)) / 2; g.push([p[i][0] + nx * w, p[i][1] + ny * w]); d.unshift([p[i][0] - nx * w, p[i][1] - ny * w]); } return g.concat(d); };
  // une brindille : l'écorce, un reflet, quelques nœuds
  function brin(c, r, p, w0, w1, o) {
    o = o || {}; const f = fil(p, 5), n = f.length; K.shape(c, r, ruban(f, w0, w1), o.col || BOIS, o.lw || 6);
    if (Math.max(w0, w1) > 9) alpha(c, 0.7, () => { const g = []; for (let i = 1; i < n - 1; i++) { const a = f[i - 1], b = f[i + 1], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, w = lerp(w0, w1, i / (n - 1)) * 0.22; g.push([f[i][0] + (b[1] - a[1]) / l * w * (o.s || 1), f[i][1] - (b[0] - a[0]) / l * w * (o.s || 1)]); } if (g.length > 2) K.line(c, r, g, Math.max(w0, w1) * 0.16, CLAIR, 0.6); });
    for (let i = 4; i < n - 3; i += 6) { const a = f[i - 1], b = f[i + 1], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, w = lerp(w0, w1, i / (n - 1)) * 0.42; alpha(c, 0.75, () => K.line(c, r, [[f[i][0] - (b[1] - a[1]) / l * w, f[i][1] + (b[0] - a[0]) / l * w], [f[i][0] + (b[1] - a[1]) / l * w * 0.2, f[i][1] - (b[0] - a[0]) / l * w * 0.2]], 3, INK, 0.4)); }
  }
  // la ficelle nouée là où deux brindilles se croisent
  function noeud(c, r, x, y, q) { K.blob(c, r, x, y, q, q * 0.86, FICELLE, 5); [-0.5, 0.05, 0.55].forEach(t => K.line(c, r, [[x - q * 0.8, y + q * (t - 0.18)], [x + q * 0.8, y + q * (t + 0.18)]], 2.6, INK, 0.4)); K.line(c, r, fil([[x + q * 0.5, y + q * 0.6], [x + q * 1.1, y + q * 1.2], [x + q * 0.8, y + q * 1.9]]), 3.4, FICELLE, 0.6); }
  // une main : un nœud, et des doigts en brindilles ; a : où elle va, ec : l'écart des doigts, l : leur longueur
  function main(c, r, x, y, a, ec, l, w) {
    w = w || 11; [-2, -1, 0, 1, 2].forEach(k => { const b = a + k * ec, q = l * (k === 0 ? 1.08 : Math.abs(k) === 1 ? 1 : 0.78), m = pol(x, y, q * 0.52, b + k * 0.05), e = pol(m[0], m[1], q * 0.55, b - k * ec * 0.55); brin(c, r, [[x, y], m, e], w * 1.25, 5, { lw: 4.5, col: '#b87d49' }); if (k % 2 === 0) { const f = pol(m[0], m[1], w * 1.5, b - k * ec * 0.55 + (k > 0 ? 0.9 : -0.9)); brin(c, r, [m, f], w * 0.6, 3, { lw: 3.6, col: '#b87d49' }); } }); K.blob(c, r, x, y, w * 1.15, w * 1.05, BOIS, 5);
  }
  // la règle de la Maîtresse : du bois clair, des graduations, un œil au bout. De (x, y) vers l'angle a
  function regle(c, r, x, y, a, l) {
    at(c, x, y, 1, () => { P.forme(c, r, [[-34, -13], [l, -13], [l, 13], [-34, 13]], '#f6d27e', '#d99f3f', 7); for (let i = 0; i < (l + 14) / 15 - 1; i++) K.line(c, r, [[-22 + i * 15, -12], [-22 + i * 15, i % 4 ? -4 : 3]], 3, INK, 0.2); K.blob(c, r, l - 17, 2, 6, 6, '#5a3a24', 0); }, a);
  }
  // un nid d'oiseau en guise de chignon, un crayon planté dedans, un œuf qui regarde
  function chignon(c, r, x, y, q, dos, sansOeuf) {
    at(c, x, y, q, () => {
      at(c, 6, -34, 1, () => { K.shape(c, r, [[-82, -7], [66, -7], [66, 7], [-82, 7]], '#f0b33f', 6); K.shape(c, r, [[66, -7], [90, 0], [66, 7]], '#f3e3c0', 5); K.shape(c, r, [[-100, -8], [-82, -8], [-82, 8], [-100, 8]], '#e0604a', 5); K.blob(c, r, 86, 0, 4, 3, INK, 0); }, -0.38);
      if (!dos && !sansOeuf) { K.blob(c, r, -4, -46, 22, 27, '#dcebf0', 6); P.oeil(c, r, -4, -48, 12, RED, 0.8, { lw: 3.4 }); }
      K.shape(c, r, lisse([[-58, -34], [-20, -26], [22, -27], [60, -36], [62, -8], [34, 18], [-30, 20], [-62, -6]]), '#9a6a3c', 7);
      for (let i = 0; i < 15; i++) { const a = -54 + r() * 100, b = -28 + r() * 38, l = 16 + r() * 22, s = r() * 0.9 - 0.45; K.line(c, r, [[a, b], [a + l, b + s * l]], 4.4, i % 3 ? '#d9a566' : '#6b4329', 0.8); }
      [[-60, -20, -82, -32], [58, -24, 80, -40], [48, 2, 72, 6], [-54, 4, -74, 14]].forEach(p => K.line(c, r, [[p[0], p[1]], [p[2], p[3]]], 5, INK, 0.6));
    });
  }
  // la tête : un cercle d'osier, des fils tendus comme un attrape-rêves, un seul œil au milieu et son monocle. open : 0 à 1,3 ; dx, dy : où il regarde ; dos : on ne voit que les fils
  function tete(c, r, x, y, q, o) {
    at(c, x, y, q, () => {
      const R = 66; alpha(c, 0.35, () => K.blob(c, r, 0, 0, R, R, o.fond || '#2a1c2c', 0));
      for (let i = 0; i < 8; i++) { const a = i * TAU / 8 + 0.2, b = a + 0.95; K.line(c, r, [pol(0, 0, R - 5, a), pol(0, 0, 36, a + 0.42), pol(0, 0, R - 5, b)], 3.4, FICELLE, 0.6); }
      if (o.dos) { K.blob(c, r, 0, 0, 13, 13, FICELLE, 5); for (let i = 0; i < 8; i++) K.line(c, r, [pol(0, 0, 12, i * TAU / 8), pol(0, 0, 36, i * TAU / 8)], 3.4, FICELLE, 0.5); }
      [[R + 5, 0, SOMBRE, 13], [R - 1, 0.7, BOIS, 12]].forEach(k => { const p = []; for (let i = 0; i < 40; i++) { const a = i * TAU / 40; p.push(pol(0, 0, k[0] + Math.sin(a * 5 + k[1] * 4) * 3, a)); } K.line(c, r, ferme(p), k[3] + 7, INK, 0.7); K.line(c, r, ferme(p), k[3], k[2], 0.7); });
      for (let i = 0; i < 9; i++) { const a = i * TAU / 9 + 0.12; K.line(c, r, [pol(0, 0, R - 9, a), pol(0, 0, R + 14, a + 0.16)], 4, INK, 0.4); } [[0.6, 0.35], [2.5, -0.4], [4.1, 0.3]].forEach(k => { const a = pol(0, 0, R + 8, k[0]), b = pol(0, 0, R + 32, k[0] + k[1] * 0.6); brin(c, r, [a, b], 8, 3, { lw: 4.5 }); at(c, b[0], b[1], 1, () => K.shape(c, r, lisse([[0, 0], [10, -9], [25, -7], [30, 0], [18, 8], [6, 6]]), '#7cab5c', 4), k[0]); });
      if (!o.dos) {
        const e = o.open === undefined ? 1 : o.open; P.oeil(c, r, 0, 0, 45, o.iris || COBALT, Math.min(1.05, e), { lw: 6, dx: (o.dx || 0) * 0.3 });
        if (e > 0.75) { K.blob(c, r, (o.dx || 0) * 14 - 6, -7, 5, 5, '#ffffff', 0); }
        if (e < 0.75) K.line(c, r, fil([[-46, -3], [-20, -8 - 24 * e], [18, -8 - 24 * e], [46, -3]]), 9, INK, 0.5);   // la paupière tombe : elle est sévère
        if (!o.sansMonocle) { K.line(c, r, ferme(rond(0, 0, 49, 47, 36)), 13, INK, 0.4); K.line(c, r, ferme(rond(0, 0, 49, 47, 36)), 6.5, '#f0b33f', 0.4); alpha(c, 0.75, () => K.line(c, r, arc(0, 0, 38, 36, PI * 1.08, PI * 1.36, 6), 6, '#ffffff', 0.4)); K.line(c, r, fil([[46, 16], [66, 60], [48, 108]]), 6, INK, 0.5); K.line(c, r, fil([[46, 16], [66, 60], [48, 108]]), 2.8, '#f0b33f', 0.5); }
      }
      chignon(c, r, 0, -R - 16, 0.86, o.dos, o.sansOeuf);
    }, o.rot || 0);
  }
  // le corps : trois brindilles en triangle sous une robe rouge rapiécée, un col blanc. (hx, hy) les épaules, (bx, by) le bas
  function robe(c, r, hx, hy, bx, by, l, o) {
    o = o || {}; const bas = [], n = 9; for (let i = 0; i <= n; i++) { const t = i / n; bas.push([bx + l * (1 - 2 * t), by + (i % 2 ? 24 : 2) + Math.sin(i * 2.1) * 7]); }
    brin(c, r, [[bx - l * 1.12, by + 18], [bx + l * 1.12, by + 8]], 14, 11); const p = [[hx - 24, hy], [hx + 24, hy]].concat([[lerp(hx, bx, 0.5) + l * 0.66, lerp(hy, by, 0.52)]], bas, [[lerp(hx, bx, 0.5) - l * 0.66, lerp(hy, by, 0.52)]]);
    P.forme(c, r, p, ROBE, ROBE2, 9); dedans(c, p, () => {
      alpha(c, 0.5, () => { for (let i = -3; i <= 3; i++) K.line(c, r, [[hx + i * 9, hy], [bx + i * l * 0.33, by + 30]], 5, '#f0b33f', 1); [0.28, 0.5, 0.74, 0.95].forEach(t => K.line(c, r, [[lerp(hx, bx, t) - l, lerp(hy, by, t) + 7], [lerp(hx, bx, t) + l, lerp(hy, by, t) - 3]], 5, '#f0b33f', 1)); });
      if (!o.dos) { const e = [lerp(hx, bx, 0.7) + l * 0.3, lerp(hy, by, 0.7)]; K.shape(c, r, [[e[0] - 23, e[1] - 20], [e[0] + 22, e[1] - 23], [e[0] + 25, e[1] + 20], [e[0] - 21, e[1] + 22]], '#5f86b8', 5); [[-23, -8], [-22, 8], [24, -8], [24, 8], [-8, -22], [8, -22], [-8, 21], [8, 21]].forEach(q => K.line(c, r, [[e[0] + q[0] * 0.8, e[1] + q[1] * 0.8], [e[0] + q[0] * 1.25, e[1] + q[1] * 1.25]], 3.5, INK, 0.3)); }
    });
    // le col blanc, en deux pétales, et son petit nœud
    if (o.dos) K.shape(c, r, lisse([[hx - 44, hy - 6], [hx, hy - 16], [hx + 44, hy - 6], [hx + 36, hy + 20], [hx, hy + 26], [hx - 36, hy + 20]]), '#fbf4df', 7);
    else { [-1, 1].forEach(s => K.shape(c, r, lisse([[hx, hy - 12], [hx + s * 30, hy - 14], [hx + s * 50, hy + 4], [hx + s * 36, hy + 26], [hx + s * 8, hy + 16]]), '#fbf4df', 7)); [-1, 1].forEach(s => K.shape(c, r, [[hx, hy + 12], [hx + s * 20, hy + 2], [hx + s * 20, hy + 24]], COBALT, 5)); K.blob(c, r, hx, hy + 13, 6, 6, COBALT, 4); }
  }
  const jambe = (c, r, p, pied) => { brin(c, r, p, 19, 12); const g = p[1]; noeud(c, r, g[0], g[1], 12); const e = p[p.length - 1]; [-0.5, 0, 0.5].forEach(k => brin(c, r, [e, [e[0] + pied * 34 * (1 - Math.abs(k) * 0.3), e[1] + 6 + k * 20]], 9, 3, { lw: 4.5 })); };
  const bras = (c, r, p) => { brin(c, r, p, 17, 11); noeud(c, r, p[1][0], p[1][1], 11); };

  // la Maîtresse, dans une feuille de 640 x 700 ; ses pieds sont à y = 668. k : 0 et 1 elle avance sur la pointe des pieds, 2 elle se penche, les doigts en avant, 3 elle a eu peur, 4 elle montre le coin, 5 elle est au coin, de dos
  function maitresse(c, r, k) {
    if (k <= 1) {
      // sur la pointe des pieds, comme une voleuse : les mains devant, les genoux hauts. Elle va vers la droite
      const a = k === 0; jambe(c, r, a ? [[292, 430], [250, 540], [196, 660]] : [[300, 430], [322, 552], [286, 662]], 1); jambe(c, r, a ? [[318, 436], [414, 512], [372, 622]] : [[312, 436], [430, 498], [436, 604]], 1); bras(c, r, [[318, 252], [262, 330], [338, 372]]); main(c, r, 338, 372, 0.55, 0.3, 62);
      robe(c, r, 322, 236, 300, 446, 92);
      bras(c, r, [[338, 250], [404, 318], [446, 268]]); regle(c, r, 446, 268, -0.95, 180); main(c, r, 446, 268, -0.15, 0.34, 60); brin(c, r, [[326, 244], [336, 196]], 15, 12); tete(c, r, 350, 132, 0.94, { dx: 0.9, open: 0.86, rot: 0.14 });
    } else if (k === 2) {
      // penchée sur quelqu'un : tout son grand corps plié, les mains ouvertes de chaque côté
      jambe(c, r, [[268, 470], [214, 566], [232, 664]], -1); jambe(c, r, [[372, 470], [430, 566], [410, 664]], 1); robe(c, r, 320, 300, 320, 500, 118);
      bras(c, r, [[292, 306], [140, 236], [106, 392]]); bras(c, r, [[348, 306], [500, 236], [534, 392]]); main(c, r, 106, 392, 1.2, 0.34, 118, 14); main(c, r, 534, 392, PI - 1.2, 0.34, 118, 14);
      brin(c, r, [[320, 306], [320, 256]], 17, 14); tete(c, r, 320, 172, 1.32, { dx: 0, open: 1.05 });
    } else if (k === 3) {
      // elle a eu peur : les bras en l'air, le monocle saute, l'œuf aussi
      jambe(c, r, [[288, 470], [190, 536], [226, 650]], -1); jambe(c, r, [[352, 470], [452, 536], [414, 650]], 1); bras(c, r, [[296, 292], [172, 262], [140, 120]]); bras(c, r, [[344, 292], [468, 262], [500, 120]]); robe(c, r, 320, 278, 320, 484, 100);
      main(c, r, 140, 120, -1.75, 0.36, 76); main(c, r, 500, 120, -1.39, 0.36, 76); brin(c, r, [[320, 284], [320, 246]], 15, 13); tete(c, r, 320, 178, 1.02, { open: 1.05, iris: '#e9d6a2', sansMonocle: 1, sansOeuf: 1 });
      // le monocle au bout de sa chaîne, et l'œuf qui saute du nid
      K.line(c, r, fil([[336, 292], [430, 300], [446, 236]]), 6, INK, 0.6); K.line(c, r, fil([[336, 292], [430, 300], [446, 236]]), 2.8, '#f0b33f', 0.6); K.line(c, r, ferme(rond(452, 204, 30, 32, 30)), 12, INK, 0.4); K.line(c, r, ferme(rond(452, 204, 30, 32, 30)), 6, '#f0b33f', 0.4); alpha(c, 0.4, () => K.blob(c, r, 452, 204, 25, 27, '#dff2ff', 0));
      at(c, 236, 46, 1, () => { K.blob(c, r, 0, 0, 20, 25, '#dcebf0', 6); P.oeil(c, r, 0, -1, 12, RED, 1.05, { lw: 3.4 }); }, -0.4); [[196, 40, 180, 22], [202, 70, 178, 70], [276, 26, 288, 6]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 6, INK, 0.4));
    } else if (k === 4) {
      // « au coin ! » : une main sur la hanche, la règle tendue vers la droite, l'œil sévère
      jambe(c, r, [[282, 450], [270, 560], [262, 664]], -1); jambe(c, r, [[330, 450], [344, 560], [352, 664]], 1); bras(c, r, [[284, 260], [178, 330], [262, 396]]); robe(c, r, 306, 246, 306, 470, 100); main(c, r, 256, 396, 0.5, 0.26, 46);
      bras(c, r, [[334, 262], [404, 306], [470, 254]]); regle(c, r, 470, 254, -0.06, 146); main(c, r, 470, 254, -0.1, 0.3, 54); brin(c, r, [[306, 252], [306, 206]], 15, 13); tete(c, r, 304, 140, 1, { dx: 0.8, open: 0.52, rot: -0.05 });
    } else {
      // au coin, de dos : la tête basse, la règle derrière le dos, et le bonnet d'âne à la place du chignon
      jambe(c, r, [[292, 450], [276, 560], [282, 664]], -1); jambe(c, r, [[348, 450], [364, 560], [358, 664]], 1); robe(c, r, 320, 262, 320, 470, 104, { dos: 1 });
      brin(c, r, [[320, 262], [320, 232]], 15, 13); at(c, 320, 176, 1, () => { const R = 66; alpha(c, 0.35, () => K.blob(c, r, 0, 0, R, R, '#2a1c2c', 0)); for (let i = 0; i < 8; i++) { const a = i * TAU / 8; K.line(c, r, [pol(0, 0, 12, a), pol(0, 0, 36, a + 0.2), pol(0, 0, R - 4, a)], 3.6, FICELLE, 0.6); K.line(c, r, [pol(0, 0, 36, a + 0.2), pol(0, 0, 36, a + 0.2 + TAU / 8)], 3.6, FICELLE, 0.5); } K.blob(c, r, 0, 0, 13, 13, FICELLE, 5);
        const p = []; for (let i = 0; i < 40; i++) { const a = i * TAU / 40; p.push(pol(0, 0, R + 2 + Math.sin(a * 5) * 3, a)); } K.line(c, r, ferme(p), 21, INK, 0.7); K.line(c, r, ferme(p), 14, BOIS, 0.7); for (let i = 0; i < 9; i++) { const a = i * TAU / 9 + 0.12; K.line(c, r, [pol(0, 0, R - 9, a), pol(0, 0, R + 14, a + 0.16)], 4, INK, 0.4); } });
      at(c, 320, 118, 1.06, () => bonnet(c, r));
      bras(c, r, [[280, 282], [196, 372], [292, 418]]); bras(c, r, [[360, 282], [444, 372], [348, 418]]); regle(c, r, 268, 446, -0.5, 170); main(c, r, 292, 418, 0.5, 0.3, 46); main(c, r, 348, 418, PI - 0.5, 0.3, 46);
    }
  }
  // le bonnet d'âne : un cornet de papier et deux longues oreilles. Le bas est à (0, 0)
  function bonnet(c, r) {
    [-1, 1].forEach(s => { K.shape(c, r, lisse([[s * 34, -14], [s * 62, -44], [s * 96, -92], [s * 116, -132], [s * 124, -96], [s * 110, -48], [s * 74, -8], [s * 46, 2]]), '#b99a78', 7); alpha(c, 0.85, () => K.shape(c, r, lisse([[s * 58, -26], [s * 84, -60], [s * 108, -106], [s * 106, -66], [s * 80, -24]]), '#eab6a0', 0)); });
    P.forme(c, r, lisse([[-62, 6], [-46, -34], [-16, -116], [2, -164], [18, -116], [48, -34], [62, 6], [30, 18], [-30, 18]], 6), '#fffaf0', '#ddd0b2', 8); K.line(c, r, fil([[-56, -14], [-20, 0], [22, 0], [56, -14]]), 11, RED, 0.6); alpha(c, 0.5, () => { K.line(c, r, [[10, -140], [30, -40], [34, -4]], 5, '#a5977a', 0.8); }); K.blob(c, r, 1, -166, 13, 13, '#f0b33f', 6);
  }

  // ================================================================== LA CLAIRIÈRE
  // un bonhomme de brindilles, pendu à un fil : le signe de la Maîtresse. (x, y) le haut de la tête, q l'échelle
  function pendu(c, r, x, y, q, ouvert, fond) {
    K.line(c, r, fil([[x, -20], [x + 5, y * 0.5], [x, y]]), 4, INK, 0.8); at(c, x, y, q, () => {
      const b = (p, w) => brin(c, r, p, w || 11, 7, { lw: 5 }); b([[0, 58], [0, 150]]); b([[-70, 66], [0, 96], [70, 60]]); b([[0, 146], [-54, 232]]); b([[0, 146], [56, 230]]); b([[-46, 176], [48, 172]], 9); K.blob(c, r, 0, 30, 29, 29, fond || '#41618c', 0);
      const p = []; for (let i = 0; i < 26; i++) p.push(pol(0, 30, 30 + Math.sin(i * 1.7) * 2, i * TAU / 26)); K.line(c, r, ferme(p), 15, INK, 0.6); K.line(c, r, ferme(p), 8, BOIS, 0.6); P.oeil(c, r, 0, 30, 15, RED, ouvert ? 0.9 : 0.05, { lw: 4 }); [[0, 96], [0, 148], [-26, 174]].forEach(k => K.blob(c, r, k[0], k[1], 8, 7, FICELLE, 3.5)); K.line(c, r, [[0, -14], [0, 2]], 5, INK, 0.3);
    }, Math.sin(x) * 0.08);
  }
  // un petit tas de pierres ; celle du haut dort, ou pas
  function cairn(c, r, x, y, q, oeil) {
    P.ombre(c, x, y, 74 * q, 15 * q, 0.5); at(c, x, y, q, () => [[0, -14, 62, 21, '#8e93a6'], [-6, -45, 48, 18, '#a9acb8'], [6, -72, 38, 16, '#7b8096'], [-2, -98, 28, 15, '#b9bac2'], [2, -121, 17, 11, '#8e93a6']].forEach((k, i) => { P.forme(c, r, lisse(rond(k[0], k[1], k[2], k[3], 9), 3), P.mix(k[4], '#ffffff', 0.16), P.mix(k[4], '#262a4a', 0.28), 6); if (i === 3) P.oeil(c, r, -2, -98, 12, COBALT, oeil, { lw: 3.6 }); }));
  }
  // une petite tente, une lanterne dedans
  function tente(c, r, x, y, q) {
    P.ombre(c, x + 10, y, 170 * q, 26 * q, 0.55); at(c, x, y, q, () => {
      P.forme(c, r, [[-30, -164], [96, -150], [176, -4], [66, 6]], '#a83a34', '#6e2434', 8); P.forme(c, r, [[-30, -164], [66, 6], [-140, 6]], '#e0604a', '#b23a36', 8); dedans(c, [[-30, -164], [66, 6], [-140, 6]], () => { K.shape(c, r, [[-150, -34], [80, -34], [80, -12], [-150, -12]], '#f3ead0', 0); });
      const t = [[-32, -128], [16, 4], [-82, 4]]; K.shape(c, r, t, '#4a2436', 7); dedans(c, t, () => P.halo(c, -30, -34, 92, '255,206,110', 1)); K.line(c, r, ferme(t), 7, INK, 0.5); P.forme(c, r, [[-32, -128], [-2, -40], [28, 2], [16, 4], [-14, -52]], '#f08a62', '#c94a3c', 5);
      K.shape(c, r, [[-42, -12], [-18, -12], [-21, -46], [-39, -46]], '#ffe7a0', 5); K.line(c, r, arc(-30, -47, 11, 12, PI, TAU, 8), 4.5, INK, 0.3); [[-140, 6, -170, 16], [66, 6, 84, 22], [176, -4, 200, 8]].forEach(k => K.line(c, r, [[k[0], k[1]], [k[2], k[3]]], 5, INK, 0.4)); K.line(c, r, [[-30, -164], [-28, -186]], 7, INK, 0.3);
    });
  }
  // le tableau noir de la classe, sur son chevalet : la règle du jeu y est dessinée à la craie
  function tableau(c, r, x, y, q) {
    P.ombre(c, x, y, 120 * q, 18 * q, 0.5); at(c, x, y, q, () => {
      brin(c, r, [[0, -236], [6, -20]], 12, 10, { lw: 6 }); brin(c, r, [[-70, -226], [-98, 2]], 14, 12, { lw: 6 }); brin(c, r, [[70, -226], [98, 2]], 14, 12, { lw: 6 }); P.forme(c, r, [[-118, -212], [118, -218], [120, -66], [-116, -62]], '#c78a4e', '#8a5630', 8); P.forme(c, r, [[-102, -197], [102, -202], [104, -82], [-100, -78]], '#2f5b50', '#23443f', 6); brin(c, r, [[-112, -54], [114, -58]], 12, 12, { lw: 6 });
      const k = (p, w) => K.line(c, r, p, w || 4.5, '#f4eedb', 0.9); k([[-66, -182], [-66, -112], [-88, -96]]); k([[-66, -112], [-8, -104]]); K.line(c, r, ferme(rond(-42, -146, 9, 9, 14)), 4, '#f4eedb', 0.5); k([[-53, -154], [-42, -180], [-31, -154]], 4); k([[-42, -137], [-42, -116]], 4); k([[-42, -116], [-50, -104]], 4); k([[-42, -116], [-33, -103]], 4); k([[78, -146], [18, -144]], 5.5); k([[34, -158], [18, -144], [36, -131]], 5.5);
      K.shape(c, r, [[34, -66], [58, -67], [58, -58], [34, -57]], '#fffaf0', 3.5); K.blob(c, r, -60, -76, 17, 17, '#d8402f', 5); K.line(c, r, fil([[-60, -90], [-58, -100], [-50, -106]]), 5, INK, 0.4); K.shape(c, r, lisse([[-56, -98], [-44, -106], [-34, -100], [-44, -92]]), '#7cab5c', 3.6);
    });
  }
  const troncs = (c, r, n, y, w0, w1, col, lw, h0) => { for (let i = 0; i < n; i++) { const x = (i + 0.5) * 1920 / n + (r() - 0.5) * 1500 / n, w = w0 + r() * (w1 - w0), p = (r() - 0.5) * 30; if (r() < 0.6) { const b = 90 + r() * 240, s = r() < 0.5 ? -1 : 1; K.shape(c, r, ruban(fil([[x + p * 0.6, b], [x + s * w * 1.2, b - 30], [x + s * w * 2.1, b - 92]]), w * 0.42, 5), col, lw); } K.shape(c, r, [[x - w * 0.5 + p, h0 || -30], [x + w * 0.5 + p, h0 || -30], [x + w * 0.62, y], [x + w * 0.95, y + 8], [x - w * 0.95, y + 8], [x - w * 0.62, y]], col, lw); } };

  function clairiere(c, r) {
    P.ciel(c, 0, 640, [[0, '#1b2c62'], [0.42, '#355ea2'], [0.78, '#86b3cf'], [1, '#d3e6da']]); P.etoiles(c, r, 90, 0, 64, 1920, 330, '#fdf6dc'); P.lune(c, r, 1166, 214, 96, { croissant: 0, fill: '#fff6d8' });
    troncs(c, r, 26, 566, 16, 32, '#7fa8c4', 0); P.brume(c, 260, 600, '200,226,228', 0, 0.62); troncs(c, r, 17, 572, 26, 46, '#4f7ea2', 0); P.brume(c, 330, 610, '176,212,216', 0, 0.5); troncs(c, r, 10, 580, 42, 62, '#335a80', 5);
    // le sol : de la mousse, une flaque de lune, des feuilles mortes
    const sol = [[-20, 584]]; for (let i = 0; i <= 24; i++) sol.push([i * 80, 578 + Math.sin(i * 1.1) * 7 + (r() - 0.5) * 6]); sol.push([1940, 582], [1940, 1100], [-20, 1100]); P.forme(c, r, sol, '#5f9c74', '#1f4c47', 8, [0, 570, 0, 1080]); P.halo(c, 1130, 640, 520, '228,244,214', 0.5, 0.16);
    alpha(c, 0.5, () => { for (let i = 0; i < 26; i++) { const x = r() * 1920, y = 614 + r() * 440, w = 50 + r() * 130; K.line(c, r, fil([[x, y], [x + w * 0.5, y - 7], [x + w, y + 2]]), 4, i % 2 ? '#2e6555' : '#86bd8e', 1); } });
    tente(c, r, 344, 640, 0.98); tableau(c, r, 1578, 650, 0.98); cairn(c, r, 826, 628, 0.8, 0.05); cairn(c, r, 1098, 640, 0.98, 0.7); cairn(c, r, 700, 616, 0.52, 0.05); cairn(c, r, 1700, 622, 0.6, 0.05);
    // les bonshommes pendus aux branches
    K.line(c, r, fil([[-20, 104], [420, 76], [900, 92], [1400, 70], [1940, 108]]), 24, INK, 2); K.line(c, r, fil([[-20, 104], [420, 76], [900, 92], [1400, 70], [1940, 108]]), 14, SOMBRE, 2); [[250, 118, 0.62, 0], [404, 150, 0.8, 1], [724, 138, 0.68, 0], [860, 112, 0.5, 0], [1046, 128, 0.56, 1], [1296, 108, 0.6, 0], [1500, 146, 0.78, 1], [1668, 116, 0.56, 0]].forEach(k => pendu(c, r, k[0], k[1], k[2], k[3]));
    // le grand tronc couché où l'on s'assoit
    P.ombre(c, 960, 862, 900, 44, 0.55); P.forme(c, r, lisse([[146, 772], [420, 760], [960, 768], [1480, 758], [1776, 770], [1792, 816], [1770, 858], [1300, 850], [820, 860], [360, 850], [150, 858], [132, 816]], 6), '#a8714a', '#573748', 11);
    alpha(c, 0.6, () => { [[240, 790, 420], [520, 812, 300], [900, 794, 360], [1330, 800, 330], [380, 834, 380], [1040, 834, 420]].forEach(k => K.line(c, r, fil([[k[0], k[1]], [k[0] + k[2] * 0.5, k[1] + 7], [k[0] + k[2], k[1] - 2]]), 5, INK, 1.4)); });
    [[158, 815], [1770, 814]].forEach(k => { K.blob(c, r, k[0], k[1], 30, 46, '#e8bd84', 8); alpha(c, 0.7, () => [[20, 31], [10, 16]].forEach(q => K.line(c, r, ferme(rond(k[0], k[1], q[0], q[1], 22)), 4, '#8a5630', 0.7))); }); [[620, 764], [1282, 760]].forEach(k => at(c, k[0], k[1], 1, () => { K.shape(c, r, lisse([[-8, 4], [-10, -16], [10, -16], [9, 4]]), '#f7edd4', 5); K.shape(c, r, lisse([[-28, -14], [-20, -36], [0, -44], [22, -36], [29, -14]]), '#e0604a', 6); [[-11, -25], [6, -33], [15, -20]].forEach(q => K.blob(c, r, q[0], q[1], 4, 4, '#fffaf0', 0)); }));
    // le rond de pierres du feu
    P.halo(c, 960, 900, 560, '255,190,90', 0.55, 0.34); P.ombre(c, 960, 930, 190, 38, 0.6); K.blob(c, r, 960, 914, 128, 34, '#3a2a30', 0); for (let i = 0; i < 13; i++) { const a = PI + 0.24 + i * (PI - 0.48) / 12 * -1 + PI * 0; const x = 960 + Math.cos(i * TAU / 13 + 0.3) * 150, y = 916 + Math.sin(i * TAU / 13 + 0.3) * 42; if (Math.sin(i * TAU / 13 + 0.3) < 0.2) P.forme(c, r, lisse(rond(x, y, 27, 19, 8), 3), '#b6b4bd', '#6c6d86', 6); }
    // les feuilles, l'herbe
    const F = ['#e0604a', '#f0b33f', '#d98a3c', '#f3d9a0', '#7cab5c']; for (let i = 0; i < 60; i++) { const x = r() * 1920, y = 610 + r() * 440, q = 0.5 + (y - 600) / 620; if (Math.abs(x - 960) < 200 && y > 850) continue; if (y > 750 && y < 870) continue; at(c, x, y, q, () => K.shape(c, r, lisse([[-13, 0], [-3, -8], [10, -5], [16, 1], [6, 7], [-5, 6]]), F[i % 5], 3.6), r() * 6); }
    P.herbe(c, r, 0, 600, 1920, 760, 90, '#1f4a44', 13); P.herbe(c, r, 0, 900, 1920, 1075, 80, '#12302f', 26);
    P.lumiere(c, { ombre: '#1d2650', force: 0.2, haut: 0.1, bas: 0.34, feux: [{ x: 960, y: 880, r: 760, k: 1, c: '255,190,96', a: 0.34, sy: 0.5 }, { x: 1166, y: 214, r: 620, k: 1, c: '230,240,255', a: 0.12 }] }); P.matiere(c, { pigment: 0.3, grain: 0.45 }); L.vignette(c, 0.3, 960, 540, 780, 1340);
  }
  // les pierres de devant, sur le feu (380 x 110, posées à 960, 930)
  function pierres(c, r) { for (let i = 0; i < 13; i++) { const a = i * TAU / 13 + 0.3; if (Math.sin(a) < 0.2) continue; P.forme(c, r, lisse(rond(190 + Math.cos(a) * 150, 40 + Math.sin(a) * 42, 29, 21, 8), 3), '#d3cdca', '#7d7488', 7); } }
  // le feu (260 x 280, son pied à 130, 262). k : 0 à 2
  function feu(c, r, k) {
    [[36, 236, 214, 262], [224, 232, 48, 264], [120, 222, 142, 268]].forEach(q => brin(c, r, [[q[0], q[1]], [q[2], q[3]]], 25, 22, { col: '#7d5236' })); const s = [0, 9, -8][k], h = [0, 14, -10][k];
    P.forme(c, r, lisse([[58, 238], [36, 176], [56, 118], [82, 150], [92, 74 - h], [128 + s, 14 - h], [142, 84], [172, 52 + h], [196, 128], [214, 108], [222, 184], [198, 240], [128, 256]]), '#f0603c', '#d23a30', 10); P.forme(c, r, lisse([[82, 236], [74, 180], [100, 150], [118 + s * 0.6, 84 - h], [146, 142], [168, 112 + h], [184, 184], [170, 238], [128, 250]]), '#ffc24a', '#f28a34', 6); P.forme(c, r, lisse([[104, 238], [102, 200], [128 + s * 0.5, 142 - h * 0.5], [152, 198], [150, 238], [128, 246]]), '#fff3b4', '#ffd45e', 0);
  }
  // la fumée (260 x 520, son pied à 130, 512) : des volutes claires. L'écran la penche du côté où la Maîtresse n'est pas
  function fumee(c, r, k) {
    const s = k ? -1 : 1, g = degrade(c, 0, 0, 0, 512, '#ffffff', '#f3ead0'); const v = lisse([[118, 512], [104 - s * 8, 430], [138 + s * 14, 356], [92 - s * 18, 274], [126 + s * 22, 190], [78, 112], [96, 46], [138, 22], [176, 48], [170, 88], [140, 86], [146, 66], [120, 70], [122, 112], [178, 176], [150 - s * 8, 268], [186 + s * 10, 352], [150 - s * 6, 432], [142, 512]], 7); chemin(c, v); c.fillStyle = g; c.globalAlpha = 0.86; c.fill(); c.globalAlpha = 1; K.line(c, r, ferme(v), 6, INK, 0.7);
    alpha(c, 0.4, () => { K.line(c, r, fil([[128, 470], [126, 400], [156, 340], [128, 270], [150, 200], [104, 130]]), 5, '#8d97b8', 0.7); });
  }

  // un grand arbre de devant (360 x 800 ; ses racines à y = 770). k : 0 à 2. La Maîtresse guette derrière
  function arbre(c, r, k) {
    P.ombre(c, 180, 768, 170, 22, 0.6); const B = [[118, -20], [112, 240], [104, 470], [84, 640], [18, 746], [62, 756], [112, 724], [150, 772], [186, 736], [226, 776], [254, 724], [312, 762], [344, 748], [280, 640], [256, 470], [246, 240], [250, -20]], m = B.map(p => [p[0] + (k === 1 ? Math.sin(p[1] / 120) * 12 : k === 2 ? -Math.sin(p[1] / 160) * 14 : 0), p[1]]);
    // deux branches, cassées
    if (k !== 1) brin(c, r, [[240, 236], [318, 176], [336, 92]], 40, 16, { col: '#6a4a44', lw: 9 }); if (k !== 2) brin(c, r, [[122, 330], [54, 282], [24, 204]], 34, 13, { col: '#6a4a44', lw: 9 });
    P.forme(c, r, m, '#9a6a50', '#4a3044', 12, [96, 0, 268, 60]); dedans(c, m, () => { alpha(c, 0.62, () => [[140, 30, 210], [168, -10, 330], [204, 40, 300], [228, 90, 220], [132, 420, 200], [160, 470, 250], [196, 420, 290], [232, 500, 180], [216, 330, 60]].forEach((q, i) => K.line(c, r, fil([[q[0], q[1]], [q[0] - 7 + i % 3 * 6, q[1] + q[2] * 0.4], [q[0] + 5 - i % 2 * 9, q[1] + q[2]]]), 5.5, INK, 1.6))); alpha(c, 0.5, () => K.line(c, r, fil([[128, 10], [122, 260], [116, 470], [98, 640]]), 9, '#d99a6c', 1.4)); });
    if (k === 0) { K.shape(c, r, lisse(rond(182, 372, 38, 47, 10), 4), '#1c1226', 9); [[168, 366], [196, 366]].forEach(q => { K.blob(c, r, q[0], q[1], 9, 10, '#ffd45e', 0); K.blob(c, r, q[0] + 2, q[1], 3.6, 4.6, INK, 0); }); }
    else if (k === 1) { P.oeil(c, r, 186, 356, 42, '#d9a531', 0.05, { lw: 9 }); [-0.75, -0.25, 0.25, 0.75].forEach(t => K.line(c, r, [[186 + t * 40, 364 - t * t * 5], [186 + t * 54, 382 - t * t * 8]], 5.5, INK, 0.5)); K.line(c, r, arc(186, 360, 56, 30, PI * 1.12, PI * 1.88, 10), 6, INK, 0.7); }
    else { [[96, 430, 1], [90, 482, 0.8], [262, 566, 0.9]].forEach(q => at(c, q[0], q[1], q[2], () => { P.forme(c, r, lisse([[-44, 2], [-30, -20], [4, -26], [36, -12], [34, 6], [-6, 12]]), '#f3c98c', '#c8803c', 7); })); }
  }

  // ================================================================== LES JOUEURS : assis dans leur sac de couchage, comme des chenilles. Blanc cassé : l'écran le teinte à la couleur de chacun
  const SAC = [[26, 300], [16, 214], [22, 120], [56, 44], [120, 14], [184, 44], [218, 120], [224, 214], [214, 300], [120, 322]];
  function sac(c, r, dos) {
    P.ombre(c, 120, 312, 118, 20, 0.6); const f = lisse(SAC, 6); P.forme(c, r, f, '#fffdf6', '#c9c3c0', 11); dedans(c, f, () => { [208, 246, 284].forEach((y, i) => alpha(c, 0.55, () => K.line(c, r, fil([[8, y - 6], [120, y + 12], [232, y - 6]]), 6, INK, 0.9))); if (dos) [60, 100, 146].forEach(y => alpha(c, 0.55, () => K.line(c, r, fil([[8, y + 10], [120, y - 8], [232, y + 10]]), 6, INK, 0.9))); });
    if (dos) { alpha(c, 0.6, () => K.line(c, r, fil([[120, 22], [114, 120], [122, 200]]), 6, INK, 0.8)); K.shape(c, r, lisse([[102, 184], [138, 184], [134, 214], [106, 214]]), '#e8d9b4', 6); }
    else { K.shape(c, r, rond(120, 118, 86, 86, 40), '#6b5f6e', 8); alpha(c, 0.8, () => { for (let i = 0; i < 22; i++) { const a = i * TAU / 22; K.line(c, r, [pol(120, 118, 90, a), pol(120, 118, 99, a + 0.06)], 4.5, INK, 0.3); } }); [-1, 1].forEach(s => { K.line(c, r, fil([[120 + s * 12, 208], [120 + s * 28, 238], [120 + s * 20, 268]]), 7, INK, 0.7); K.line(c, r, fil([[120 + s * 12, 208], [120 + s * 28, 238], [120 + s * 20, 268]]), 3, '#f7edd4', 0.7); K.blob(c, r, 120 + s * 19, 272, 8, 10, '#e0604a', 4.5); }); K.blob(c, r, 120, 206, 13, 10, '#f0b33f', 5); }
  }
  // le tournis : une spirale et une étoile, qui tournent autour de la tête (60 x 60)
  function tournis(c, r, k) {
    if (k) { const p = []; for (let i = 0; i < 10; i++) p.push(pol(30, 31, i % 2 ? 11 : 26, i * PI / 5 - PI / 2)); K.shape(c, r, p, '#ffd45e', 6); return; }
    const p = []; for (let i = 0; i <= 26; i++) p.push(pol(30, 30, 3 + i * 0.86, i * 0.55)); K.line(c, r, p, 11, INK, 0.4); K.line(c, r, p, 5.5, '#f3ead0', 0.4);
  }

  // ================================================================== LA CAMÉRA
  // le caméscope (190 x 150), l'objectif est un œil ; il regarde à droite
  function camera(c, r, nez) {
    K.shape(c, r, lisse([[60, 26], [70, 8], [118, 8], [126, 28]]), '#4a4f73', 7); P.forme(c, r, arrondi(22, 26, 134, 112, 14, 5), '#6a7099', '#3a3e60', 9); K.shape(c, r, arrondi(8, 40, 32, 84, 8, 4), '#262a44', 7); P.forme(c, r, [[132, 44], [150, 36], [150, 104], [132, 96]], '#8d97b8', '#565c80', 7); P.forme(c, r, lisse(rond(156, 70, 24, 38, 16), 3), '#aab2cc', '#5d6687', 8); P.oeil(c, r, 157, 70, 18, nez ? RED : COBALT, 1.05, { lw: 4 });
    K.shape(c, r, arrondi(42, 48, 104, 90, 7, 4), '#2f3352', 5); K.line(c, r, ferme(rond(60, 69, 11, 11, 16)), 4, '#f3ead0', 0.4); K.line(c, r, ferme(rond(87, 69, 11, 11, 16)), 4, '#f3ead0', 0.4); K.blob(c, r, 116, 42, 7, 7, '#ff5a3c', 4); K.line(c, r, fil([[30, 108], [60, 138], [112, 134], [130, 108]]), 14, INK, 0.6); K.line(c, r, fil([[30, 108], [60, 138], [112, 134], [130, 108]]), 7, '#e0604a', 0.6);
  }
  // le cadre du viseur (640 x 500, le trou fait 560 x 420) ; nez : le cadre penché du selfie
  function cadreViseur(c, r) {
    const a = arrondi(28, 28, 612, 472, 22, 6), b = arrondi(40, 40, 600, 460, 14, 6); c.save(); c.beginPath(); a.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); b.slice().reverse().forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.fillStyle = '#2b2f4a'; c.fill(); c.restore(); K.line(c, r, ferme(a), 9, INK, 0.7); K.line(c, r, ferme(b), 7, INK, 0.7);
    [[64, 64, 1, 1], [576, 64, -1, 1], [576, 436, -1, -1], [64, 436, 1, -1]].forEach(q => { const p = [[q[0], q[1] + q[3] * 46], [q[0], q[1]], [q[0] + q[2] * 46, q[1]]]; K.line(c, r, p, 13, INK, 0.4); K.line(c, r, p, 6.5, '#fbf4df', 0.4); }); alpha(c, 0.8, () => { K.line(c, r, [[302, 250], [338, 250]], 4, '#fbf4df', 0.3); K.line(c, r, [[320, 232], [320, 268]], 4, '#fbf4df', 0.3); });
  }
  // la lampe de la caméra, sur les arbres, vue de tous (380 x 300, posée deux fois plus grande)
  function lampe(c) { c.save(); c.scale(0.5, 0.5); c.translate(380, 300); c.scale(1, 0.76); const g = c.createRadialGradient(0, 0, 40, 0, 0, 380); g.addColorStop(0, 'rgba(255,248,206,0.62)'); g.addColorStop(0.55, 'rgba(255,244,190,0.42)'); g.addColorStop(0.72, 'rgba(255,240,180,0.2)'); g.addColorStop(1, 'rgba(255,240,180,0)'); c.fillStyle = g; c.fillRect(-380, -390, 760, 780); c.restore(); }
  // la cassette du compteur (620 x 128) : deux trous pour les bobines, une fente où la bande avance
  function cassette(c, r) {
    P.forme(c, r, arrondi(10, 10, 610, 118, 18, 6), '#4a4f73', '#2f3352', 10); K.line(c, r, ferme(arrondi(22, 21, 598, 107, 11, 5)), 4, '#7f87ad', 0.5); [74, 546].forEach(x => { K.blob(c, r, x, 64, 37, 37, '#1c1e33', 7); }); K.shape(c, r, arrondi(126, 66, 494, 98, 9, 4), '#1c1e33', 6); [[30, 28], [590, 28], [30, 100], [590, 100]].forEach(p => K.blob(c, r, p[0], p[1], 4, 4, INK, 0));
  }
  function bobine(c, r) { K.blob(c, r, 36, 36, 30, 30, '#f3ead0', 6); for (let i = 0; i < 6; i++) { const a = i * TAU / 6; K.shape(c, r, [pol(36, 36, 27, a - 0.2), pol(36, 36, 27, a + 0.2), pol(36, 36, 16, a)], INK, 0); } K.blob(c, r, 36, 36, 9, 9, '#e0604a', 5); }
  // la petite cassette du compte rendu (240 x 160)
  function petite(c, r) { P.forme(c, r, arrondi(10, 12, 230, 146, 14, 5), '#4a4f73', '#2f3352', 9); K.shape(c, r, arrondi(28, 26, 212, 66, 8, 4), '#f7edd4', 6); [40, 50].forEach(y => K.line(c, r, [[42, y], [198, y]], 3.4, '#c8b88e', 0.8)); P.oeil(c, r, 176, 46, 14, RED, 1, { lw: 3.6 }); K.shape(c, r, arrondi(48, 78, 192, 126, 9, 4), '#1c1e33', 6); [80, 160].forEach(x => { K.blob(c, r, x, 102, 17, 17, '#f3ead0', 5); for (let i = 0; i < 6; i++) { const a = i * TAU / 6; K.line(c, r, [pol(x, 102, 7, a), pol(x, 102, 13, a)], 4, INK, 0.2); } }); K.line(c, r, fil([[64, 128], [40, 150], [86, 156], [120, 146]]), 5, '#7a4a34', 0.8); }

  // ---- « crac ! » : une étoile de bande dessinée (520 x 210), des éclats de bois
  function crac(c, r) { const p = []; for (let i = 0; i < 26; i++) { const a = i * TAU / 26, q = i % 2 ? 0.7 : 1 + (r() - 0.5) * 0.16; p.push([260 + Math.cos(a) * 236 * q, 105 + Math.sin(a) * 92 * q]); } K.shape(c, r, p, '#f0b33f', 10); const q = p.map(k => [260 + (k[0] - 260) * 0.82, 105 + (k[1] - 105) * 0.78]); K.shape(c, r, q, '#fff6dc', 6); [[36, 24, 0.7], [486, 30, -0.6], [44, 182, -0.5], [482, 184, 0.6]].forEach(k => at(c, k[0], k[1], 1, () => brin(c, r, [[-24, 0], [24, 0]], 10, 5, { lw: 4.5 }), k[2])); }
  // ses doigts, au bord de l'écran (430 x 760) : ils viennent de la gauche
  function doigts(c, r) { const y = [120, 250, 380, 505, 620]; y.forEach((v, i) => { const l = [250, 340, 372, 330, 240][i], d = (i - 2) * 0.05; const p = [[-40, lerp(v, 380, 0.35)], [l * 0.42, v - 26 + d * 60], [l * 0.78, v + 4], [l, v + 34 + d * 160]]; brin(c, r, p, 44 - Math.abs(i - 2) * 3, 9, { lw: 9 }); [0.42, 0.78].forEach((t, j) => { const k = p[j + 1]; K.blob(c, r, k[0], k[1], 21 - j * 5, 19 - j * 5, BOIS, 7); }); if (i % 2 === 0) P.oeil(c, r, p[1][0], p[1][1], 12, RED, 0.9, { lw: 4 }); at(c, p[2][0], p[2][1], 1, () => brin(c, r, [[0, 0], [16, -26], [38, -34]], 9, 3, { lw: 5 })); }); }

  // ================================================================== DERRIÈRE TOI : le chemin noir, quand on se retourne
  function derriere(c, r) {
    P.ciel(c, 0, 640, [[0, '#131e4a'], [0.5, '#2b4c8a'], [1, '#8fb8cc']]); P.etoiles(c, r, 60, 0, 0, 1920, 300, '#fdf6dc'); P.halo(c, 960, 520, 560, '214,236,232', 0.8, 0.9); troncs(c, r, 30, 600, 18, 34, '#7199b8', 0); P.brume(c, 300, 640, '196,224,226', 0, 0.55); P.halo(c, 960, 560, 330, '236,246,232', 0.75, 1);
    P.forme(c, r, [[-20, 606], [1940, 606], [1940, 1100], [-20, 1100]], '#4d8769', '#17393b', 7); P.forme(c, r, lisse([[920, 600], [1004, 600], [1080, 700], [1330, 900], [1600, 1110], [300, 1110], [600, 900], [850, 700]]), '#d9c79a', '#6d6450', 8);
    alpha(c, 0.5, () => [[930, 690, 70], [900, 760, 130], [760, 860, 220], [980, 900, 260], [620, 990, 330], [1050, 1010, 300]].forEach(k => K.line(c, r, fil([[k[0], k[1]], [k[0] + k[2] * 0.5, k[1] - 6], [k[0] + k[2], k[1] + 3]]), 5, '#5c5340', 1.4)));
    // les arbres, de plus en plus gros vers nous, et leurs branches qui se touchent en haut
    [[620, 650, 60, '#41688e'], [1300, 650, 60, '#41688e'], [430, 740, 96, '#2e4f74'], [1494, 740, 96, '#2e4f74']].forEach(k => { P.forme(c, r, [[k[0] - k[2] * 0.42, -20], [k[0] + k[2] * 0.42, -20], [k[0] + k[2] * 0.5, k[1] - 60], [k[0] + k[2], k[1]], [k[0] - k[2], k[1]], [k[0] - k[2] * 0.5, k[1] - 60]], k[3], P.mix(k[3], '#12203c', 0.5), 7); });
    [-1, 1].forEach(s => { c.save(); c.translate(960, 0); c.scale(s, 1); P.forme(c, r, lisse([[1000, -40], [760, -40], [742, 260], [770, 560], [720, 820], [560, 980], [690, 976], [800, 936], [870, 1000], [1000, 1010]]), '#4a3a56', '#1a1430', 14); alpha(c, 0.5, () => [[820, 40, 300], [870, 60, 420], [840, 460, 300], [910, 520, 330]].forEach(k => K.line(c, r, fil([[k[0], k[1]], [k[0] - 12, k[1] + k[2] * 0.5], [k[0] + 8, k[1] + k[2]]]), 8, INK, 2)));
      brin(c, r, [[750, 330], [560, 236], [420, 90], [300, 40]], 76, 22, { col: '#3f3350', lw: 11 }); brin(c, r, [[560, 236], [500, 300], [430, 316]], 26, 9, { col: '#3f3350', lw: 9 }); brin(c, r, [[752, 180], [600, 60], [520, -30]], 52, 24, { col: '#3f3350', lw: 10 }); c.restore(); });
    [[470, 150, 0.9, 1], [1400, 140, 0.95, 1], [700, 96, 0.6, 0], [1204, 92, 0.6, 0]].forEach(k => pendu(c, r, k[0], k[1], k[2], k[3], '#355a86')); P.herbe(c, r, 180, 640, 760, 900, 60, '#0f2a30', 20); P.herbe(c, r, 1160, 640, 1740, 900, 60, '#0f2a30', 20); P.herbe(c, r, 0, 960, 420, 1078, 40, '#0f2a30', 32); P.herbe(c, r, 1500, 960, 1920, 1078, 40, '#0f2a30', 32);
    P.lumiere(c, { ombre: '#141a3e', force: 0.22, haut: 0.1, bas: 0.3, feux: [{ x: 960, y: 620, r: 760, k: 1, c: '228,242,236', a: 0.24 }] }); P.matiere(c, { pigment: 0.3, grain: 0.45 }); L.vignette(c, 0.42, 960, 600, 560, 1240);
  }
  // le champignon qu'on trouve quand on se retourne pour rien (240 x 260)
  function champignon(c, r) { P.ombre(c, 120, 240, 90, 14, 0.5); P.forme(c, r, lisse([[92, 130], [84, 200], [70, 238], [120, 250], [170, 238], [156, 200], [148, 130]]), '#fffaf0', '#d8c9a8', 9); P.forme(c, r, lisse([[16, 134], [34, 70], [82, 26], [120, 18], [160, 28], [208, 72], [224, 136], [170, 152], [120, 156], [66, 152]]), '#ee6a50', '#b8322e', 10); [[66, 84, 17], [122, 52, 20], [178, 92, 16], [106, 114, 12], [150, 126, 10]].forEach(k => K.blob(c, r, k[0], k[1], k[2], k[2] * 0.86, '#fffaf0', 5)); P.oeil(c, r, 120, 194, 21, COBALT, 0.9, { lw: 5 }); K.line(c, r, arc(120, 208, 10, 12, 0.3, PI - 0.3, 6), 4.5, INK, 0.3); }

  // ================================================================== AU COIN : le nez contre l'écorce, on copie des lignes
  function ecorce(c, r) {
    c.fillStyle = '#8f6148'; c.fillRect(0, 0, 1920, 1080); for (let i = 0; i < 17; i++) { const x = -40 + i * 124 + (r() - 0.5) * 26, p = [], q = []; for (let k = 0; k <= 12; k++) { const y = -30 + k * 96, s = Math.sin(k * 0.9 + i * 1.7) * 22; p.push([x + s, y]); q.unshift([x + 104 + Math.sin(k * 0.8 + i * 2.1) * 20, y]); } P.forme(c, r, lisse(p.concat(q), 3), ['#b07e5c', '#a37052', '#bd8a66'][i % 3], ['#7d5142', '#74493f', '#8a5b48'][i % 3], 9); }
    alpha(c, 0.45, () => { for (let i = 0; i < 90; i++) { const x = r() * 1920, y = r() * 1080, l = 30 + r() * 100; K.line(c, r, fil([[x, y], [x + (r() - 0.5) * 18, y + l * 0.5], [x + (r() - 0.5) * 14, y + l]]), 4.5, i % 3 ? '#4a2f34' : '#e2b48c', 1.2); } });
    // deux nœuds du bois : l'un dort, l'autre surveille
    [[250, 250, 0.06], [1670, 800, 0.8]].forEach(k => { for (let i = 3; i > 0; i--) K.line(c, r, ferme(lisse(rond(k[0], k[1], 58 + i * 26, 40 + i * 24, 11), 3)), 7, '#5a3838', 1.4); K.shape(c, r, lisse(rond(k[0], k[1], 74, 54, 11), 3), '#6b4540', 9); P.oeil(c, r, k[0], k[1], 44, '#d9a531', k[2], { lw: 8, dx: -0.25 }); });
    // de la mousse, un escargot qui passe
    [[-10, 1060, 330, 90], [1900, 90, 260, 130], [1500, 1080, 280, 60]].forEach(k => P.forme(c, r, lisse(rond(k[0], k[1], k[2], k[3], 13), 3), '#8fb872', '#4d7d5c', 8)); at(c, 1500, 250, 1, () => { P.forme(c, r, lisse([[-70, 34], [-20, 20], [40, 22], [74, -6], [88, -2], [84, 26], [60, 40], [-60, 44]]), '#f3d9a0', '#c99a5c', 7); K.blob(c, r, 0, 0, 40, 38, '#e0604a', 8); const p = []; for (let i = 0; i <= 20; i++) p.push(pol(0, 0, 4 + i * 1.5, i * 0.6)); K.line(c, r, p, 6, INK, 0.6); [[78, -4, 88, -36], [70, -2, 70, -34]].forEach(q => { K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 5, INK, 0.3); K.blob(c, r, q[2], q[3], 5.5, 5.5, '#fffaf0', 3.6); }); }, 0.5);
    P.lumiere(c, { ombre: '#2a1d3c', force: 0.26, haut: 0.1, bas: 0.12, feux: [{ x: 960, y: 500, r: 900, k: 1, c: '255,220,160', a: 0.2 }] }); P.matiere(c, { pigment: 0.34, grain: 0.5 }); L.vignette(c, 0.45, 960, 520, 520, 1180);
  }

  // ================================================================== LA FIN, vue par la caméra tombée par terre : au milieu du bois, un coin. Rien d'autre : deux murs et un bout de plancher
  function fin(c, r) {
    P.ciel(c, 0, 640, [[0, '#131e4a'], [0.5, '#2f5290'], [1, '#93bcce']]); P.etoiles(c, r, 70, 0, 0, 1920, 260, '#fdf6dc'); troncs(c, r, 24, 640, 22, 40, '#6d97b6', 0); P.brume(c, 300, 680, '190,220,224', 0, 0.55); troncs(c, r, 11, 660, 50, 80, '#2f557c', 6); P.forme(c, r, [[-20, 652], [1940, 652], [1940, 1100], [-20, 1100]], '#4d8769', '#17393b', 7);
    // deux murs de planches, papier peint à moitié arraché, qui se rejoignent à x = 960
    const g = [[960, 60], [960, 726], [250, 900], [250, -40]], d = [[960, 60], [960, 726], [1670, 900], [1670, -40]];
    [[g, '#e9cf9c', '#b98f62', 0], [d, '#f5e2b4', '#d0a873', 1]].forEach(k => { P.forme(c, r, k[0], k[1], k[2], 13, [960, 0, k[3] ? 1670 : 250, 0]); dedans(c, k[0], () => { const s = k[3] ? 1 : -1; for (let i = 1; i < 7; i++) { const u = i / 7, x = 960 + s * 710 * u; K.line(c, r, [[x, 60 - 100 * u], [x, 726 + 174 * u]], 6, INK, 1); } alpha(c, 0.5, () => { for (let i = 0; i < 7; i++) for (let j = 0; j < 6; j++) { const u = (i + 0.5) / 7, x = 960 + s * 710 * u, y = lerp(60 - 100 * u, 726 + 174 * u, (j + 0.5) / 6); P.oeil(c, r, x, y, 17 + u * 10, '#c8743c', 0.05, { lw: 4.5 }); } }); }); });
    K.line(c, r, [[960, 58], [960, 728]], 12, INK, 1.2);
    // le plancher s'arrête net dans l'herbe
    const s = [[960, 726], [1670, 900], [1540, 1010], [960, 1070], [380, 1010], [250, 900]]; P.forme(c, r, s, '#b7794c', '#7c4a3a', 11); dedans(c, s, () => { for (let i = -5; i < 6; i++) K.line(c, r, [[960 + i * 60, 720], [960 + i * 260, 1100]], 6, INK, 1); });
    // les pattes d'enfants sages sur les murs
    const pat = (x, y, q, a, col) => at(c, x, y, q, () => alpha(c, 0.8, () => { K.blob(c, r, 0, 0, 25, 21, col, 0); [[-25, -23], [-9, -35], [10, -35], [26, -22]].forEach(t => K.blob(c, r, t[0], t[1], 9, 12, col, 0)); }), a); [[820, 300, 0.9, -0.3], [726, 420, 1.05, 0.2], [600, 270, 1.15, -0.1], [870, 500, 0.8, 0.4], [480, 480, 1.3, -0.4], [1098, 280, 0.9, 0.3], [1210, 440, 1.1, -0.2], [1050, 520, 0.8, 0.1], [1330, 250, 1.2, 0.1], [1450, 500, 1.35, 0.4]].forEach((k, i) => pat(k[0], k[1], k[2], k[3], i % 3 ? '#a83a34' : '#2f3f6e'));
    [[116, 150, 0.95, 1], [1800, 170, 0.95, 1]].forEach(k => pendu(c, r, k[0], k[1], k[2], k[3], '#355a86')); P.herbe(c, r, 0, 720, 240, 1075, 40, '#0f2a30', 28); P.herbe(c, r, 1680, 720, 1920, 1075, 40, '#0f2a30', 28); P.herbe(c, r, 240, 1020, 1680, 1078, 70, '#0f2a30', 34);
    P.lumiere(c, { ombre: '#141a3e', force: 0.34, haut: 0.1, bas: 0.24, feux: [{ x: 960, y: 560, r: 820, k: 1, c: '255,240,196', a: 0.34 }] }); P.matiere(c, { pigment: 0.32, grain: 0.48 }); L.vignette(c, 0.42, 960, 560, 560, 1240);
  }

  // ---- le nez, quand la caméra se retourne : un gros plan pris sur la carte du héros (560 x 420), éclairé par en dessous
  const NEZ = { rat: [344, 268, 262], crapaud: [256, 318, 250], hibou: [256, 292, 190], serpent: [384, 248, 190], poisson: [328, 392, 200], chien: [256, 284, 190] };
  function nez(c, r, im, h) {
    const n = NEZ[h], w = n[2], q = w * 0.75; c.fillStyle = '#1a2248'; c.fillRect(0, 0, 560, 420); c.imageSmoothingQuality = 'high'; c.save(); c.translate(280, 214); c.rotate(-0.09); c.drawImage(im, n[0] - w / 2, n[1] - q / 2, w, q, -318, -238, 636, 476); c.restore();
    c.save(); c.globalCompositeOperation = 'multiply'; const g = c.createRadialGradient(280, 300, 70, 280, 240, 360); g.addColorStop(0, '#fff6d8'); g.addColorStop(0.5, '#c9b6a6'); g.addColorStop(1, '#2a2c58'); c.fillStyle = g; c.fillRect(0, 0, 560, 420); c.restore(); P.halo(c, 280, 420, 330, '255,240,190', 0.5, 0.6);
  }

  // ---- la nuit vue par la caméra : tout devient vert. On garde la transparence
  function nuitVerte(cv, gain) {
    const c = cv.getContext('2d'), d = c.getImageData(0, 0, cv.width, cv.height), p = d.data, S = [[0, 4, 24, 14], [0.22, 10, 74, 40], [0.5, 46, 150, 80], [0.76, 132, 222, 138], [1, 232, 255, 222]];
    for (let i = 0; i < p.length; i += 4) { if (!p[i + 3]) continue; const l = Math.min(1, (p[i] * 0.3 + p[i + 1] * 0.55 + p[i + 2] * 0.15) / 255 * (gain || 1)); let k = 0; while (k < 3 && l > S[k + 1][0]) k++; const u = (l - S[k][0]) / (S[k + 1][0] - S[k][0]); for (let j = 0; j < 3; j++) p[i + j] = S[k][j + 1] + (S[k + 1][j + 1] - S[k][j + 1]) * u; }
    c.putImageData(d, 0, 0);
  }

  Object.assign(window.minijeux, { maitresseBois: maitresse, bonnetBois: bonnet, regleBois: regle, nuitVerte, clairiereBois: clairiere, pierresBois: pierres, feuBois: feu, fumeeBois: fumee, arbreBois: arbre, sacBois: sac, tournisBois: tournis, cameraBois: camera, cadreBois: cadreViseur, lampeBois: lampe, cassetteBois: cassette, bobineBois: bobine, petiteBois: petite, cracBois: crac, doigtsBois: doigts, derriereBois: derriere, champignonBois: champignon, ecorceBois: ecorce, finBois: fin, nezBois: nez });
})();
