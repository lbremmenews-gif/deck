// Les événements en mini-jeux, lot 16 (demande de Loïc du 26 décembre 2026 : « un événement qui soit une parodie des conspirationnistes qui adorent Q, et que là, ça soit M ») : MAnon.
// Un meeting de nuit : un écran géant, un M en ampoules, un troupeau en casquette. Suite de minijeux15.js. Aucun mot peint : seulement M, W et 13, qui sont les mêmes dans toutes les langues.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames16.cs. Règles : Rules/Flow/LiveGame16.cs.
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
  // plusieurs formes ensemble : on peint dedans, sans dépasser d'aucune
  const dansTout = (c, parts, fn) => { c.save(); c.beginPath(); parts.forEach(p => { p.forEach((q, i) => i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1])); c.closePath(); }); c.clip(); fn(); c.restore(); };
  const miroir = (c, w, fn) => { c.save(); c.translate(w, 0); c.scale(-1, 1); fn(); c.restore(); };

  // les couleurs d'une nuit de meeting
  const BLANC = '#fffaf0', LAINE = '#fffaee', LAINE2 = '#d9c8a8', PLI = '#b39f80', CHAIR = '#eec4a0', CHAIR2 = '#dba380', SABOT = '#4a3b4e', NOIR = '#3d3549', NOIR2 = '#292334', BOIS = '#b0713c', BOIS2 = '#7a4a2c', OR = '#f2bd45', OR2 = '#c9822c', NUIT = '#131a3e';
  // le même M partout, sur l'enseigne, les casquettes et la cire : à l'envers, c'est le même W, au trait près
  const EM = [[-62, 48], [-52, -48], [0, 22], [52, -48], [62, 48]];
  const lettre = (c, r, x, y, s, lw, col, bord, w) => { const p = EM.map(q => w ? [x - q[0] * s, y - q[1] * s] : [x + q[0] * s, y + q[1] * s]); if (bord) K.line(c, r, p, lw + bord * 2, INK, 0.4); K.line(c, r, p, lw, col, 0.4); };

  // ================================================================== LE TROUPEAU

  // de la laine : des boules qui se touchent, un seul contour, le ventre à l'ombre, des bouclettes
  function laine(c, r, cx, cy, rx, ry, n, q, lw, o) {
    o = o || {}; const parts = [rond(cx, cy, rx, ry, 30)]; for (let i = 0; i < n; i++) { const a = i * TAU / n + (r() - 0.5) * 0.12 + (o.a0 || 0), k = q * (0.88 + r() * 0.26); parts.push(rond(cx + Math.cos(a) * rx, cy + Math.sin(a) * ry, k, k, 18)); }
    fondre(c, parts, o.c0 || LAINE, lw);
    dansTout(c, parts, () => {
      c.fillStyle = degrade(c, 0, cy - ry - q, 0, cy + ry + q, 'rgba(0,0,0,0)', 'rgba(0,0,0,0)', o.ombre || 'rgba(168,130,104,0.34)'); c.fillRect(cx - rx - q * 2, cy - ry - q * 2, (rx + q * 2) * 2, (ry + q * 2) * 2);
      for (let i = 0; i < n; i++) { const a = i * TAU / n + (o.a0 || 0), x = cx + Math.cos(a) * rx * 0.94, y = cy + Math.sin(a) * ry * 0.94; K.line(c, r, arc(x, y, q * 0.62, q * 0.62, a - 2.5, a - 1.1, 6), lw * 0.42, o.pli || PLI, 0.3); }
      const m = o.boucles === undefined ? 7 : o.boucles; for (let i = 0; i < m; i++) { const a = i * 2.4 + 0.7, d = Math.sqrt((i + 0.5) / m) * 0.72, x = cx + Math.cos(a) * rx * d, y = cy + Math.sin(a) * ry * d, s = q * (0.4 + r() * 0.16); K.line(c, r, arc(x, y, s, s * 0.86, PI * 0.95, PI * 2.25, 9), lw * 0.46, o.pli || PLI, 0.3); }
    });
    return parts;
  }

  // un membre, et son sabot fendu au bout
  function patte(c, r, pts, w, col, sabot) {
    K.line(c, r, pts, w + 9, INK, 0.3); K.line(c, r, pts, w, col, 0.2); const a = pts[pts.length - 2], b = pts[pts.length - 1];
    at(c, b[0], b[1], 1, () => { K.shape(c, r, [[-w * 0.2, -w * 0.66], [w * 0.5, -w * 0.78], [w * 1.2, -w * 0.6], [w * 1.3, -w * 0.12], [w * 0.86, 0], [w * 1.3, w * 0.12], [w * 1.2, w * 0.6], [w * 0.5, w * 0.78], [-w * 0.2, w * 0.66]], sabot || SABOT, 4.5); K.line(c, r, [[w * 0.1, -w * 0.42], [w * 0.72, -w * 0.48]], 2.6, 'rgba(255,240,220,0.4)', 0.2); }, Math.atan2(b[1] - a[1], b[0] - a[0]));
  }

  // un œil. Tout le troupeau a une spirale à la place de la pupille ; le mouton noir, non
  function oeil(c, r, x, y, q, k, noir) {
    if (k === 'ferme') { K.line(c, r, arc(x, y - q * 0.2, q * 0.92, q * 0.7, 0.25, PI - 0.25, 8), 5, INK, 0.3); return; }
    if (k === 'rit') { K.line(c, r, arc(x, y + q * 0.45, q * 0.92, q * 0.95, PI + 0.2, TAU - 0.2, 8), 5.5, INK, 0.3); return; }
    if (k === 'serre') { const s = x < 0 ? 1 : -1; K.line(c, r, [[x - s * q * 0.8, y - q * 0.72], [x + s * q * 0.7, y], [x - s * q * 0.8, y + q * 0.72]], 5, INK, 0.3); return; }
    K.shape(c, r, rond(x, y, q, q, 24), noir ? '#f4e7c4' : BLANC, 4.5);
    if (k === 'fixe') { K.blob(c, r, x, y, q * 0.2, q * 0.2, INK, 0); K.line(c, r, arc(x, y, q * 0.56, q * 0.56, 0, TAU, 16), 2, COBALT, 0.2); return; }
    if (noir) { K.blob(c, r, x + q * 0.12, y + q * 0.12, q * 0.58, q * 0.58, OCRE, 2.6); K.blob(c, r, x + q * 0.14, y + q * 0.14, q * 0.28, q * 0.28, INK, 0); dedans(c, rond(x, y, q, q, 24), () => { c.fillStyle = '#6b6078'; c.fillRect(x - q * 1.2, y - q * 1.2, q * 2.4, q * 1.02); }); K.line(c, r, [[x - q, y - q * 0.16], [x + q, y - q * 0.16]], 4.5, INK, 0.4); K.line(c, r, ferme(rond(x, y, q, q, 24)), 4.5, INK, 0.2); return; }
    const p = []; for (let i = 0; i <= 40; i++) { const t = i / 40; p.push(pol(x, y, q * (0.06 + 0.78 * t), t * TAU * 2.25 + (x < 0 ? 0 : PI))); } K.line(c, r, p, q * 0.17, COBALT, 0.2);
  }

  const oreille = (c, r, s, a, noir) => at(c, s * 36, -20, 1, () => { c.scale(s, 1); K.shape(c, r, lisse([[-6, -8], [22, -17], [50, -11], [62, 3], [44, 15], [12, 13], [-6, 8]], 3), noir ? '#5a5068' : CHAIR, 5); K.shape(c, r, lisse([[6, -3], [26, -9], [46, -5], [52, 3], [38, 8], [14, 6]], 3), noir ? '#7a5a72' : '#e88f78', 0); }, s * a);

  // la tête, vue de face ; (0, 0) est entre les deux yeux
  function tete(c, r, pose, noir, tondu) {
    const peau = noir ? '#6b6078' : CHAIR, peau2 = noir ? '#4f465e' : CHAIR2, bas = pose === 1 || pose === 6 ? 0.28 : pose === 5 ? -0.5 : 0.1; oreille(c, r, -1, pose === 7 ? -0.5 : bas, noir); oreille(c, r, 1, pose === 7 ? -0.5 : bas, noir);
    const face = lisse([[-38, -30], [-24, -48], [0, -53], [24, -48], [38, -30], [40, -4], [30, 28], [21, 50], [0, 58], [-21, 50], [-30, 28], [-40, -4]], 4); P.forme(c, r, face, peau, peau2, 5.5);
    dedans(c, face, () => { if (!noir) alpha(c, 0.5, () => { K.blob(c, r, -28, 20, 11, 8, '#e8755a', 0); K.blob(c, r, 28, 20, 11, 8, '#e8755a', 0); }); K.shape(c, r, rond(0, 48, 25, 23, 22), noir ? '#857891' : '#f8dcc0', 0); });
    const cri = pose === 2 || pose === 7; K.line(c, r, [[-9, 31], [-5, 37]], 4.2, INK, 0.2); K.line(c, r, [[9, 31], [5, 37]], 4.2, INK, 0.2);
    if (cri) { const g = lisse([[-17, 43], [0, 40], [17, 43], [16, 62], [0, 74], [-16, 62]], 4); K.shape(c, r, g, '#5c1a22', 5); dedans(c, g, () => { K.blob(c, r, 0, 70, 12, 11, '#e8755a', 2.5); c.fillStyle = BLANC; c.fillRect(-9, 38, 18, 8); }); K.line(c, r, ferme(g), 5, INK, 0.3); }
    else if (pose === 5) { K.line(c, r, [[-15, 48], [-9, 44], [-3, 49], [3, 44], [9, 49], [15, 45]], 4.5, INK, 0.3); K.line(c, r, arc(-25, 42, 10, 11, PI * 0.6, PI * 1.5, 6), 3, INK, 0.2); K.line(c, r, arc(25, 42, 10, 11, -PI * 0.5, PI * 0.4, 6), 3, INK, 0.2); }
    else if (noir) K.line(c, r, [[-12, 47], [2, 45], [13, 40]], 4.5, INK, 0.3);
    else { K.line(c, r, [[0, 38], [0, 43]], 3.4, INK, 0.2); K.line(c, r, arc(0, 38, 12, 9, 0.25, PI - 0.25, 7), 4.5, INK, 0.3); }
    const y = pose === 2 ? 'serre' : pose === 7 ? 'rit' : pose === 4 ? 'ferme' : pose === 5 ? 'fixe' : 0; oeil(c, r, -18, -8, pose === 5 ? 17.5 : 15.5, y, noir); oeil(c, r, 18.5, -9, pose === 5 ? 16.5 : 17.5, y, noir);
    
    if (pose === 5 && !noir) K.shape(c, r, lisse([[47, -46], [54, -30], [47, -22], [40, -30]], 3), '#a9d0e8', 3.4);
    // le toupet, sous la casquette ; tondu, il reste trois poils
    if (tondu) [[-10, -0.5], [0, 0], [10, 0.5]].forEach(q => K.line(c, r, fil([[q[0] * 0.7, -51], [q[0] + q[1] * 4, -64], [q[0] + q[1] * 16, -70]], 3), 3.6, INK, 0.3));
    else laine(c, r, 0, -48, 25, 9, 8, 11, 4.5, { boucles: 2, c0: noir ? NOIR : LAINE, pli: noir ? '#6e6283' : PLI, ombre: noir ? 'rgba(20,14,30,0.4)' : undefined, a0: 0.2 });
    if (pose === 6) { K.line(c, r, [[-38, -36], [-6, -21]], 7, INK, 0.3); K.line(c, r, [[38, -36], [6, -21]], 7, INK, 0.3); }
  }

  // la tête de profil, le museau au ciel
  function profil(c, r, noir, tondu) {
    const peau = noir ? '#6b6078' : CHAIR, peau2 = noir ? '#4f465e' : CHAIR2;
    at(c, 0, 0, 1, () => {
      const f = lisse([[-34, 18], [-38, -14], [-22, -38], [8, -40], [44, -28], [74, -20], [82, -4], [74, 12], [46, 18], [18, 34], [-10, 36]], 4); P.forme(c, r, f, peau, peau2, 5.5, [0, -40, 0, 36]); dedans(c, f, () => K.shape(c, r, rond(72, -2, 24, 22, 20), noir ? '#857891' : '#f8dcc0', 0));
      K.line(c, r, [[74, -14], [79, -9]], 4, INK, 0.2); const g = lisse([[82, 2], [58, 4], [44, 12], [58, 18], [76, 13]], 3); K.shape(c, r, g, '#5c1a22', 4.5);
      if (!tondu) laine(c, r, -14, -36, 20, 9, 7, 11, 4.5, { boucles: 1, c0: noir ? NOIR : LAINE, pli: noir ? '#6e6283' : PLI }); else K.line(c, r, fil([[-14, -38], [-20, -52], [-32, -56]], 3), 3.6, INK, 0.3);
      oeil(c, r, 16, -14, 16.5, 0, noir); K.shape(c, r, lisse([[-20, -4], [-34, 8], [-46, 32], [-36, 44], [-20, 30], [-10, 10]], 3), noir ? '#5a5068' : CHAIR, 5); K.shape(c, r, lisse([[-22, 8], [-32, 18], [-37, 32], [-26, 24], [-17, 12]], 3), noir ? '#7a5a72' : '#e88f78', 0);
    }, -0.95);
  }

  // un mouton debout, 240 × 300. pose : 0 il attend, 1 la patte levée, 2 il bêle, 3 il regarde le ciel, 4 les yeux cachés, 5 figé, 6 il montre quelqu'un (à droite), 7 il adore
  function mouton(c, r, pose, tondu, noir) {
    const peau = noir ? '#5a5068' : CHAIR, L0 = noir ? NOIR : LAINE, pl = noir ? '#6e6283' : PLI, om = noir ? 'rgba(20,14,30,0.4)' : undefined, l = { c0: L0, pli: pl, ombre: om }, w = tondu ? 17 : 19, ex = tondu ? 40 : 62, ey = 176, bras = (pts, ww) => patte(c, r, fil(pts, 4), ww || w, peau, noir ? '#1f1a28' : SABOT); c.save(); if (pose === 6) c.translate(-26, 0);
    const epaule = s => { if (!tondu) laine(c, r, 120 + s * ex, ey + 2, 15, 15, 7, 11, 5, Object.assign({ boucles: 1 }, l)); };
    patte(c, r, [[96, 252], [95, 270]], 20, peau, noir ? '#1f1a28' : SABOT); patte(c, r, [[144, 252], [145, 270]], 20, peau, noir ? '#1f1a28' : SABOT);
    // les pattes qui passent derrière la tête
    if (pose === 1) bras([[120 + ex - 6, ey], [204, 128], [206, 76], [202, 40]]); if (pose === 7) { bras([[120 + ex - 6, ey], [206, 132], [214, 82], [208, 46]]); bras([[120 - ex + 6, ey], [34, 132], [26, 82], [32, 46]]); }
    if (tondu) {
      const b = lisse([[88, 150], [120, 142], [152, 150], [160, 184], [164, 224], [158, 258], [120, 270], [82, 258], [76, 224], [80, 184]], 4); P.forme(c, r, b, '#f6cdb0', '#e0a184', 5.5);
      dedans(c, b, () => { [[98, 178], [140, 170], [118, 196], [146, 206], [94, 210], [126, 218]].forEach(q => K.line(c, r, [[q[0] - 3, q[1]], [q[0] + 3, q[1] + 1]], 2.4, '#b8705a', 0.3)); const s = [[60, 228], [180, 226], [180, 280], [60, 280]]; K.shape(c, r, s, BLANC, 5); for (let i = 0; i < 12; i++) K.blob(c, r, 78 + (i % 6) * 17 + (i > 5 ? 8 : 0), 240 + Math.floor(i / 6) * 15, 4, 4, RED, 0); }); K.line(c, r, ferme(b), 5.5, INK, 0.4);
      [[90, 160, 0.5], [152, 196, 0.62], [84, 214, 0.45]].forEach(q => laine(c, r, q[0], q[1], 9 * q[2] * 1.6, 7 * q[2] * 1.6, 6, 9 * q[2] * 1.5, 3.6, { boucles: 0 }));
    } else laine(c, r, 120, 208, 60, 50, 13, 20, 5.5, Object.assign({ boucles: 9 }, l));
    // les pattes qui passent devant le corps
    if (pose === 0 && noir) { bras([[120 + ex, ey], [178, 214], [138, 212]]); bras([[120 - ex, ey], [62, 220], [104, 224]]); }
    else if (pose === 0) { bras([[120 + ex, ey], [180, 212], [150, 228]]); bras([[120 - ex, ey], [60, 212], [90, 228]]); }
    else if (pose === 1) bras([[120 - ex, ey], [64, 214], [104, 202]]);
    else if (pose === 2) { bras([[120 + ex, ey], [202, 206], [214, 180]]); bras([[120 - ex, ey], [38, 206], [26, 180]]); }
    else if (pose === 3) bras([[120 + ex, ey], [186, 216], [170, 236]]);
    else if (pose === 5) { bras([[120 + ex, ey], [120 + ex + 8, 214], [120 + ex + 6, 250]]); bras([[120 - ex, ey], [120 - ex - 8, 214], [120 - ex - 6, 250]]); }
    else if (pose === 6) bras([[120 - ex, ey], [60, 212], [90, 230]]);
    if (pose !== 1 && pose !== 7) { epaule(1); epaule(-1); } else if (pose === 1) { epaule(-1); epaule(1); } else { epaule(1); epaule(-1); }
    at(c, pose === 3 ? 112 : 120, pose === 3 ? 112 : pose === 5 ? 98 : 104, 1.08, () => pose === 3 ? profil(c, r, noir, tondu) : tete(c, r, pose, noir, tondu), pose === 2 ? -0.05 : pose === 7 ? 0.05 : 0);
    // et celles qui passent devant la tête
    if (pose === 3) bras([[120 - ex, ey], [44, 140], [62, 96]]);
    if (pose === 4) { bras([[120 + ex, ey], [186, 138], [150, 100]]); bras([[120 - ex, ey], [54, 138], [90, 100]]); }
    if (pose === 6) bras([[120 + ex - 12, ey + 2], [194, 166], [232, 152]], 21);
    c.restore(); P.matiere(c, { atop: true, pigment: 0.2, grain: 0.42 });
  }

  // la casquette, 160 × 120 ; retournée, son M est un W. k : 0 la casquette, 1 le chapeau en papier d'aluminium
  function casquette(c, r, k) {
    if (k === 1) {
      const b = [[18, 96], [30, 70], [44, 56], [54, 30], [76, 5], [88, 20], [100, 36], [112, 58], [130, 72], [143, 97], [118, 108], [80, 113], [40, 108]]; P.forme(c, r, b, '#f4f8fa', '#8fa3b6', 5.5, [14, 0, 140, 112]);
      dedans(c, b, () => { [['#ffffff', [[76, 5], [54, 30], [70, 62], [86, 50]]], ['#b9c8d6', [[76, 5], [86, 50], [112, 58], [100, 36]]], ['#7f94a8', [[112, 58], [102, 78], [143, 97], [130, 72]]], ['#d6e0e8', [[18, 96], [44, 56], [54, 82], [36, 104]]], ['#9fb2c3', [[54, 82], [70, 62], [80, 113], [48, 110]]], ['#f7fafc', [[102, 78], [86, 50], [112, 58]]], ['#a9bccb', [[80, 113], [102, 78], [126, 106]]]].forEach(f => K.shape(c, r, f[1], f[0], 0)); [[76, 5, 70, 62], [70, 62, 54, 82], [86, 50, 102, 78], [102, 78, 126, 106], [44, 56, 54, 82], [70, 62, 80, 113], [30, 74, 54, 82]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 2.2, '#4d5f74', 0.6)); });
      K.line(c, r, ferme(b), 5.5, INK, 0.5); lettre(c, r, 80, 82, 0.33, 8.5, RED, 3.2);
    } else {
      const v = lisse([[8, 84], [30, 74], [80, 69], [130, 74], [152, 84], [144, 103], [112, 112], [80, 114], [48, 112], [16, 103]], 4), b = lisse([[20, 82], [21, 48], [40, 20], [80, 8], [120, 20], [139, 48], [140, 82], [80, 74]], 4);
      P.forme(c, r, b, '#4672c8', '#274a8e', 5.5); dedans(c, b, () => { for (let i = 0; i < 6; i++) { K.line(c, r, [[16 + i * 7, 26], [30 + i * 4, 86]], 1.8, '#1d3872', 0.3); K.line(c, r, [[144 - i * 7, 26], [130 - i * 4, 86]], 1.8, '#1d3872', 0.3); } K.shape(c, r, lisse([[40, 84], [38, 46], [52, 18], [80, 6], [108, 18], [122, 46], [120, 84]], 4), BLANC, 4.5); }); K.line(c, r, ferme(b), 5.5, INK, 0.4);
      P.forme(c, r, v, '#de4f38', '#a8301f', 5.5); K.line(c, r, arc(80, 78, 56, 24, 0.35, PI - 0.35, 12), 2.6, '#7d2015', 0.4); K.blob(c, r, 80, 9, 8, 5.5, RED, 4); lettre(c, r, 80, 47, 0.4, 9.5, RED, 3);
    }
    P.matiere(c, { atop: true, pigment: 0.16, grain: 0.4 });
  }

  // ================================================================== LES HÉROS EN COSTUME DE LAINE

  // où est la tête de chaque héros sur sa carte (512 × 800) : le centre, et le rayon qu'on garde
  const TETES = { rat: [306, 236, 134], crapaud: [252, 296, 168], hibou: [256, 262, 134], serpent: [348, 206, 126], poisson: [262, 410, 136], chien: [256, 262, 156] };
  // la tête du héros dans le trou du costume, 176 × 176
  function teteHeros(c, r, h, im) { const t = TETES[h], q = 76; c.save(); chemin(c, rond(88, 88, q, q, 40)); c.clip(); c.fillStyle = CREAM; c.fillRect(0, 0, 176, 176); c.drawImage(im, t[0] - t[2], t[1] - t[2], t[2] * 2, t[2] * 2, 88 - q, 88 - q, q * 2, q * 2); c.lineWidth = 16; c.strokeStyle = 'rgba(90,60,50,0.22)'; c.beginPath(); c.arc(88, 84, q + 2, 0, TAU); c.stroke(); c.restore(); K.line(c, r, ferme(rond(88, 88, q, q, 40)), 6, INK, 0.6); }

  // le maillot rayé qu'il y a sous la laine
  const maillot = (c, r, pts) => { P.forme(c, r, pts, BLANC, '#e2d3b8', 5.5); dedans(c, pts, () => { for (let y = 172; y < 330; y += 25) K.shape(c, r, [[20, y], [130, y + 7], [240, y], [240, y + 12], [130, y + 19], [20, y + 12]], '#3a62b4', 0); }); K.line(c, r, ferme(pts), 5.5, INK, 0.5); };
  // un trou de tondeuse dans la laine : les bords en dents, le maillot dedans
  const tonte = (c, r, x, y, rx, ry, a) => { const p = []; for (let i = 0; i < 22; i++) { const t = i * TAU / 22, k = i % 2 ? 0.86 : 1.08, u = Math.cos(t) * rx * k, v = Math.sin(t) * ry * k; p.push([x + u * Math.cos(a) - v * Math.sin(a), y + u * Math.sin(a) + v * Math.cos(a)]); } maillot(c, r, p); };

  // le costume, 260 × 320 : le trou de la tête est en (130, 108), les épaules en (66, 186) et (194, 186). n : ce que la tondeuse a pris, de 0 à 3
  function costume(c, r, n) {
    // deux oreilles en carton cousues sur la cagoule
    [-1, 1].forEach(s => at(c, 130 + s * 78, 86, 1, () => { c.scale(s, 1); K.shape(c, r, lisse([[-10, -13], [18, -22], [42, -12], [50, 6], [34, 18], [6, 17], [-10, 13]], 3), CHAIR, 5.5); K.shape(c, r, lisse([[4, -7], [20, -13], [36, -6], [41, 5], [28, 10], [10, 9]], 3), '#e88f78', 0); [[2, -14, 6, -5], [0, -2, 6, 0], [2, 10, 6, 4]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 3, INK, 0.2)); }, s * 0.24));
    // les chaussons
    [-1, 1].forEach(s => { K.shape(c, r, lisse([[130 + s * 16, 288], [130 + s * 56, 288], [130 + s * 66, 304], [130 + s * 58, 314], [130 + s * 18, 314], [130 + s * 10, 302]], 3), SABOT, 5.5); K.line(c, r, [[130 + s * 40, 296], [130 + s * 41, 313]], 4, INK, 0.3); });
    const corps = lisse([[78, 176], [130, 164], [182, 176], [196, 224], [190, 276], [160, 298], [100, 298], [70, 276], [64, 224]], 4);
    if (n >= 3) { maillot(c, r, corps); [[82, 206, 10], [172, 262, 9], [96, 284, 8]].forEach(q => laine(c, r, q[0], q[1], q[2], q[2] * 0.8, 6, q[2] * 0.9, 4, { boucles: 0 })); }
    else {
      laine(c, r, 130, 234, 64, 56, 15, 21, 6, { boucles: 10 });
      if (n >= 1) tonte(c, r, 96, 214, 33, 21, -0.5); if (n >= 2) tonte(c, r, 164, 262, 36, 23, -0.35);
      // la fermeture éclair
      K.line(c, r, [[130, 182], [131, 230], [130, 286]], 13, INK, 0.5); K.line(c, r, [[130, 183], [131, 230], [130, 285]], 6, '#d9cdb8', 0.3); for (let y = 188; y < 284; y += 8) K.line(c, r, [[125, y], [136, y + 1]], 2.6, INK, 0.2); K.shape(c, r, lisse([[124, 190], [137, 190], [139, 208], [131, 214], [123, 208]], 3), OR, 4);
      if (n < 2) { const q = [[150, 244], [180, 238], [186, 264], [156, 270]]; K.shape(c, r, q, '#c98d62', 4.5); [[154, 238, 156, 248], [170, 235, 171, 245], [181, 250, 190, 249], [174, 262, 176, 272], [158, 264, 160, 275], [146, 256, 158, 255]].forEach(p => K.line(c, r, [[p[0], p[1]], [p[2], p[3]]], 3, INK, 0.2)); }
    }
    // la cagoule de laine autour du trou ; tondue, elle n'a plus que trois touffes
    if (n >= 3) { const g = rond(130, 108, 89, 88, 40); P.forme(c, r, g, '#f6cdb0', '#dba380', 5.5); [[62, 62, 13], [196, 146, 12], [176, 46, 11]].forEach(q => laine(c, r, q[0], q[1], q[2], q[2] * 0.8, 6, q[2] * 0.85, 4.4, { boucles: 0 })); }
    else laine(c, r, 130, 108, 80, 78, 18, 20, 6, { boucles: 0 });
    P.matiere(c, { atop: true, pigment: 0.18, grain: 0.42 });
  }

  // une manche du costume, pendante, 84 × 190 : l'épaule en (42, 26), le sabot en bas. nu : la laine est partie
  function manche(c, r, nu) {
    if (nu) { const b = lisse([[26, 22], [42, 12], [58, 22], [57, 80], [54, 136], [30, 136], [27, 80]], 4); P.forme(c, r, b, BLANC, '#e2d3b8', 5.5, [20, 0, 62, 0]); dedans(c, b, () => { for (let y = 26; y < 140; y += 24) K.shape(c, r, [[10, y], [74, y + 3], [74, y + 14], [10, y + 11]], '#3a62b4', 0); }); K.line(c, r, ferme(b), 5.5, INK, 0.4); laine(c, r, 42, 128, 15, 5, 7, 9, 4.4, { boucles: 0 }); }
    else { const p = []; [[42, 34, 25], [40, 66, 23], [43, 96, 22], [42, 122, 20]].forEach(q => p.push(rond(q[0], q[1], q[2], q[2] * 0.95, 20), rond(q[0] - q[2] * 0.6, q[1] + 8, q[2] * 0.6, q[2] * 0.6, 16), rond(q[0] + q[2] * 0.6, q[1] - 6, q[2] * 0.6, q[2] * 0.6, 16))); fondre(c, p, LAINE, 5.5); dansTout(c, p, () => { c.fillStyle = degrade(c, 10, 0, 76, 0, 'rgba(168,130,104,0)', 'rgba(168,130,104,0.05)', 'rgba(168,130,104,0.4)'); c.fillRect(0, 0, 84, 190); [[34, 34], [50, 58], [34, 84], [50, 108], [36, 126]].forEach(q => K.line(c, r, arc(q[0], q[1], 9, 8, PI * 0.95, PI * 2.2, 8), 2.6, PLI, 0.3)); }); }
    K.shape(c, r, lisse([[26, 136], [58, 136], [64, 160], [58, 176], [46, 178], [42, 166], [38, 178], [26, 176], [20, 160]], 3), SABOT, 5.5); K.line(c, r, [[29, 146], [28, 162]], 3.4, 'rgba(255,240,220,0.42)', 0.2);
    P.matiere(c, { atop: true, pigment: 0.18, grain: 0.42 });
  }

  // ================================================================== M, SES SIGNES ET SON GOUROU

  // des points tous les « pas » le long d'une ligne
  const semis = (pts, pas, d0) => { const o = []; let d = d0 || 0; for (let i = 0; i < pts.length - 1; i++) { const a = pts[i], b = pts[i + 1], l = Math.hypot(b[0] - a[0], b[1] - a[1]); for (; d < l; d += pas) o.push([lerp(a[0], b[0], d / l), lerp(a[1], b[1], d / l)]); d -= l; } return o; };
  // une petite ampoule de foire
  function perle(c, r, x, y, q, on) { if (on) P.halo(c, x, y, q * 2.9, '255,205,96', 0.75); K.blob(c, r, x, y, q, q, on ? '#fff3c0' : '#9a6a34', q * 0.36); if (on) K.blob(c, r, x, y, q * 0.52, q * 0.52, '#ffffff', 0); else K.line(c, r, arc(x, y, q * 0.5, q * 0.5, PI, PI * 1.5, 4), q * 0.2, '#e0b070', 0.1); }

  // l'enseigne, 340 × 270 : un M en tôle et en ampoules, vissé par deux clous. k : quelles ampoules sont allumées (0 et 1 s'échangent, 2 aucune)
  const TOLE = [[0, 200], [9, 0], [66, 0], [130, 92], [194, 0], [251, 0], [260, 200], [203, 200], [197, 92], [147, 164], [113, 164], [63, 92], [57, 200]].map(q => [36 + q[0], 24 + q[1]]);
  function enseigne(c, r, k) {
    const tole = dx => TOLE.map(q => [q[0] + dx, q[1] + dx * 1.2]), trace = (p, lw, col) => { c.lineJoin = 'round'; c.lineWidth = lw; c.strokeStyle = col; chemin(c, p); c.stroke(); };
    trace(tole(12), 15, INK); for (let i = 12; i >= 0; i--) { trace(tole(i), 13, INK); } for (let i = 12; i > 0; i--) { chemin(c, tole(i)); c.fillStyle = i % 4 ? '#7a1c14' : '#6a1610'; c.fill(); }
    dedans(c, TOLE, () => { c.fillStyle = degrade(c, 0, 20, 0, 230, '#ea5f43', '#cf402d', '#a32d20'); c.fillRect(0, 0, 340, 270); trace(TOLE, 27, INK); trace(TOLE, 20, OR); trace(TOLE.map(q => [q[0] + 1.5, q[1] + 2]), 7, '#fbe09a'); }); K.line(c, r, ferme(TOLE), 6, INK, 0.7);
    const p = [[30, 166], [37, 25], [130, 128], [223, 25], [230, 166]].map(q => [36 + q[0], 24 + q[1]]), n = [5, 4, 4, 5], o = []; n.forEach((m, s) => { for (let i = 0; i < m + (s === 3 ? 1 : 0); i++) o.push([lerp(p[s][0], p[s + 1][0], i / m), lerp(p[s][1], p[s + 1][1], i / m)]); });
    o.forEach((q, i) => perle(c, r, q[0], q[1], 9.4, k < 2 && i % 2 === k)); [[64, 213], [268, 213]].forEach(q => { K.blob(c, r, q[0], q[1] + 1, 7.5, 7.5, '#c9d3da', 4); K.line(c, r, [[q[0] - 4, q[1] + 3], [q[0] + 4, q[1] - 2]], 2.6, INK, 0.2); });
    P.matiere(c, { atop: true, pigment: 0.2, grain: 0.35 });
  }

  // une grosse ampoule, 88 × 112, le culot en haut : 0 éteinte, 1 allumée, 2 cassée. Au-dessus du cadre elle est tête en bas, et son filament est alors un M
  function ampoule(c, r, k) {
    if (k === 1) P.halo(c, 44, 66, 44, '255,200,90', 0.85);
    P.forme(c, r, [[31, 8], [57, 8], [58, 30], [30, 30]], '#d9b26a', '#8f6a34', 4.5, [30, 0, 58, 0]); [15, 22].forEach(y => K.line(c, r, [[31, y], [57, y + 1]], 3, INK, 0.3));
    const v = lisse([[32, 30], [56, 30], [62, 46], [72, 62], [68, 86], [44, 98], [20, 86], [16, 62], [26, 46]], 4);
    if (k === 2) { const b = [[32, 30], [56, 30], [61, 44], [68, 56], [57, 50], [54, 64], [46, 52], [40, 67], [33, 53], [22, 60], [27, 44]]; P.forme(c, r, b, '#8ea2b0', '#54687a', 5); K.line(c, r, [[40, 32], [38, 44], [46, 49]], 3, INK, 0.3); [[26, 84, 12, 8, 0.4], [54, 90, 10, 7, -0.6], [42, 80, 7, 5, 1]].forEach(q => K.shape(c, r, [[-1, -0.6], [0.9, -0.9], [0.4, 1]].map(p => [q[0] + (p[0] * Math.cos(q[4]) - p[1] * Math.sin(q[4])) * q[2], q[1] + (p[0] * Math.sin(q[4]) + p[1] * Math.cos(q[4])) * q[3]]), '#a9bcc8', 3)); }
    else { P.forme(c, r, v, k ? '#ffe9a0' : '#9fb1c0', k ? '#f7bb3e' : '#5f7388', 5); if (k) dedans(c, v, () => P.halo(c, 44, 66, 26, '255,255,240', 1)); K.line(c, r, [[38, 32], [36, 56]], 2.6, INK, 0.2); K.line(c, r, [[50, 32], [52, 56]], 2.6, INK, 0.2); lettre(c, r, 44, 66, 0.2, 4.6, k ? '#c23a28' : '#3d4a5c', 0, true); K.line(c, r, arc(44, 66, 21, 22, PI * 1.02, PI * 1.38, 6), 4, k ? '#ffffff' : '#d3dee6', 0.2); }
    P.matiere(c, { atop: true, pigment: 0.14, grain: 0.3 });
  }

  // le cachet de cire, 260 × 260. w : un faux. L'œil est toujours en haut : dans le creux du M, ou au-dessus de la pointe du W
  function cachet(c, r, w) {
    P.ombre(c, 134, 142, 122, 118, 0.5); const b = []; for (let i = 0; i < 40; i++) { const a = i * TAU / 40, k = 112 + 7 * Math.sin(i * 1.7) + 5 * Math.sin(i * 3.1 + 1) + (i % 9 === 4 ? 9 : 0); b.push([130 + Math.cos(a) * k, 130 + Math.sin(a) * k]); } const p = lisse(b, 3);
    P.forme(c, r, p, '#dd4a35', '#97241b', 6.5, [40, 20, 210, 240]); dedans(c, p, () => { K.line(c, r, arc(130, 130, 104, 104, PI * 1.05, PI * 1.45, 10), 9, 'rgba(255,190,160,0.55)', 0.5); K.line(c, r, arc(130, 130, 106, 106, 0.2, 1.3, 10), 9, 'rgba(70,8,12,0.35)', 0.5); });
    K.blob(c, r, 130, 132, 91, 90, '#8c2018', 0); P.forme(c, r, rond(130, 130, 87, 87, 44), '#b93325', '#d4452f', 5);
    for (let i = 0; i < 13; i++) { const q = pol(130, 130, 75, -PI / 2 + i * TAU / 13); K.blob(c, r, q[0], q[1], 3.7, 3.7, OR, 2); }
    lettre(c, r, 131, 147, 0.86, 21, '#7d1a14', 0, w); lettre(c, r, 130, 143, 0.86, 17, '#ffd166', 5, w);
    P.oeil(c, r, 130, 101, 28, '#3a62b4', 0.98, { lw: 4.5, blanc: BLANC });
    P.matiere(c, { atop: true, pigment: 0.16, grain: 0.36 });
  }

  // la lettre de M, 340 × 400 : presque tout est barré
  function lettrePapier(c, r) {
    P.ombre(c, 176, 212, 166, 186, 0.45); const p = [[20, 26], [96, 18], [170, 24], [246, 16], [322, 24], [318, 130], [324, 246], [316, 380], [236, 386], [166, 378], [92, 386], [16, 378], [22, 250], [14, 140]]; P.forme(c, r, p, '#fbf1d6', '#e6d2a4', 6);
    dedans(c, p, () => { K.line(c, r, [[14, 138], [168, 134], [324, 140]], 2.4, '#c9ae7a', 0.8); K.line(c, r, [[14, 262], [168, 258], [324, 264]], 2.4, '#c9ae7a', 0.8); c.fillStyle = 'rgba(120,80,40,0.10)'; c.fillRect(0, 262, 340, 140); });
    [[46, 46, 150], [208, 44, 82], [46, 70, 62], [122, 68, 168], [46, 94, 118], [178, 92, 104], [50, 306, 96], [160, 308, 128], [48, 330, 178], [240, 330, 44], [50, 354, 70], [134, 356, 148]].forEach((q, i) => i % 3 === 1 ? K.line(c, r, fil(Array.from({ length: Math.round(q[2] / 9) }, (_, k) => [q[0] + k * 9, q[1] + 8 + (k % 2 ? 4 : -4)]), 2), 2.6, '#5a4a5c', 0.6) : K.shape(c, r, [[q[0], q[1]], [q[0] + q[2], q[1] + 1], [q[0] + q[2] - 2, q[1] + 15], [q[0] + 2, q[1] + 15]], INK, 0));
    P.matiere(c, { atop: true, pigment: 0.2, grain: 0.5 });
  }

  // le pli fermé, 340 × 250 : ce que voient ceux qui ne lisent pas ce cachet ; l'œil est clos
  function pli(c, r) {
    P.ombre(c, 176, 138, 164, 112, 0.45); const p = [[18, 26], [170, 20], [322, 26], [318, 226], [170, 232], [22, 226]]; P.forme(c, r, p, '#f5e6c0', '#dcc391', 6); dedans(c, p, () => { K.shape(c, r, [[18, 226], [150, 118], [190, 118], [322, 226]], '#efdcb0', 4); K.shape(c, r, [[16, 24], [324, 24], [196, 148], [146, 148]], '#fbf1d6', 5); }); K.line(c, r, ferme(p), 6, INK, 0.5);
    K.blob(c, r, 170, 134, 55, 53, '#97241b', 0); P.forme(c, r, rond(170, 130, 52, 50, 30), '#d4452f', '#a62c20', 5.5); K.line(c, r, arc(170, 118, 30, 20, 0.12, PI - 0.12, 12), 6, INK, 0.3); [-0.9, -0.45, 0, 0.45, 0.9].forEach(a => K.line(c, r, [pol(170, 118, 25, PI / 2 + a), pol(170, 118, 37, PI / 2 + a)].map((q, i) => [q[0] + (q[0] - 170) * 0.12, q[1] + (i ? 1 : -2)]), 4.5, INK, 0.2));
    P.matiere(c, { atop: true, pigment: 0.2, grain: 0.5 });
  }

  // une corne enroulée de bélier : du crâne au bout ; s : le côté
  function corne(c, r, x, y, q, s) {
    const g = [], d = [], N = 34; for (let i = 0; i <= N; i++) { const t = i / N, a = -PI * 0.62 + t * TAU * 1.08, R = q * (1 - 0.6 * t), w = q * 0.36 * Math.pow(1 - t, 0.72) + 2, cx = q * 0.62, cy = q * 0.5, u = [Math.cos(a), Math.sin(a)]; g.push([x + s * (cx + u[0] * (R + w)), y + cy + u[1] * (R + w)]); d.push([x + s * (cx + u[0] * (R - w)), y + cy + u[1] * (R - w)]); }
    for (let i = N; i > 0; i -= 1) { const k = i / N; c.fillStyle = INK; }
    const tout = g.concat(d.slice().reverse()); c.save(); c.lineJoin = 'round'; c.lineWidth = 12; c.strokeStyle = INK; chemin(c, tout); c.stroke(); c.fillStyle = degrade(c, 0, y - q * 0.6, 0, y + q * 1.6, '#f3dba6', '#d2a35c', '#a87436'); c.fill('nonzero'); c.restore();
    for (let i = 2; i < N - 1; i += 2) K.line(c, r, [g[i], [lerp(g[i][0], d[i][0], 0.5) + s * 1.5, lerp(g[i][1], d[i][1], 0.5) + 2], d[i]], 3.2, '#6e4820', 0.4); K.line(c, r, g, 5, INK, 0.3); K.line(c, r, d, 5, INK, 0.3);
  }

  // le gourou, 400 × 470. k : 0 il parle dans son porte-voix, 1 il exulte, 2 il n'avait pas prévu ça
  function belier(c, r, k) {
    const V0 = '#e9b047', V1 = '#c07f28', bras = (pts, w) => { K.line(c, r, fil(pts, 5), w + 11, INK, 0.3); K.line(c, r, fil(pts, 5), w, V0, 0.2); }, main = (x, y, a) => { laine(c, r, x, y, 13, 10, 7, 10, 5, { boucles: 0 }); at(c, x, y, 1, () => { K.shape(c, r, lisse([[8, -13], [30, -16], [44, -9], [45, -2], [37, 0], [45, 3], [43, 11], [30, 17], [8, 13]], 3), SABOT, 5.5); K.line(c, r, [[16, -8], [32, -10]], 3, 'rgba(255,240,220,0.42)', 0.2); }, a); };
    if (k === 1) { bras([[142, 262], [84, 220], [56, 130]], 38); main(54, 118, -1.72); } if (k === 1) { bras([[262, 262], [322, 220], [346, 130]], 38); main(348, 118, -1.42); }
    // le costume de scène
    const b = lisse([[128, 250], [200, 232], [274, 250], [300, 330], [306, 452], [96, 452], [102, 330]], 4); P.forme(c, r, b, V0, V1, 6.5);
    dedans(c, b, () => { K.shape(c, r, [[168, 232], [234, 232], [214, 380], [188, 380]], LAINE, 0); for (let i = 0; i < 16; i++) { const x = 108 + r() * 186, y = 270 + r() * 170; if (Math.abs(x - 201) > 46) at(c, x, y, 1, () => K.shape(c, r, Array.from({ length: 8 }, (_, j) => pol(0, 0, j % 2 ? 2.4 : 6.5, j * TAU / 8)), '#fff1b8', 0), r()); } K.shape(c, r, [[128, 240], [172, 232], [196, 384], [152, 336], [160, 316], [126, 300]], RED, 5.5); K.shape(c, r, [[274, 240], [230, 232], [206, 384], [250, 336], [242, 316], [276, 300]], RED, 5.5); K.line(c, r, [[201, 384], [201, 460]], 4.5, INK, 0.4); [404, 432].forEach(y => K.blob(c, r, 188, y, 5.5, 5.5, RED, 3)); }); K.line(c, r, ferme(b), 6.5, INK, 0.5);
    laine(c, r, 201, 252, 40, 16, 10, 16, 5.5, { boucles: 3 });
    // le médaillon
    K.line(c, r, fil([[166, 262], [184, 312], [201, 326], [218, 312], [236, 262]], 5), 5, INK, 0.3); K.line(c, r, fil([[166, 262], [184, 312], [201, 326], [218, 312], [236, 262]], 5), 2.2, OR, 0.3); P.forme(c, r, rond(201, 340, 25, 25, 24), '#ffd978', '#d08f2c', 5); P.oeil(c, r, 201, 340, 16, RED, 0.95, { lw: 3.4, blanc: BLANC });
    // la tête
    at(c, 200, k === 1 ? 142 : 150, 1, () => {
      corne(c, r, 34, -46, 58, 1); corne(c, r, -34, -46, 58, -1);
      [-1, 1].forEach(s => K.shape(c, r, lisse([[s * 40, 18], [s * 70, 18], [s * 92, 32], [s * 74, 42], [s * 42, 34]], 3), '#cf9668', 5.5));
      laine(c, r, 0, 78, 32, 24, 11, 14, 5.5, { boucles: 4 });
      const f = lisse([[-46, -34], [-24, -58], [0, -62], [24, -58], [46, -34], [47, 4], [36, 42], [25, 70], [0, 80], [-25, 70], [-36, 42], [-47, 4]], 4); P.forme(c, r, f, '#e0ab78', '#b87a4c', 6); dedans(c, f, () => { K.shape(c, r, lisse([[-13, -60], [13, -60], [15, 10], [9, 40], [-9, 40], [-15, 10]], 4), '#f6dcb4', 0); K.shape(c, r, rond(0, 66, 30, 27, 22), '#f6dcb4', 0); }); K.line(c, r, ferme(f), 6, INK, 0.4);
      K.line(c, r, [[-12, 40], [-6, 48]], 5, INK, 0.2); K.line(c, r, [[12, 40], [6, 48]], 5, INK, 0.2);
      const g = k === 0 ? lisse([[-15, 57], [0, 53], [15, 57], [13, 70], [0, 76], [-13, 70]], 4) : k === 1 ? lisse([[-23, 54], [0, 50], [23, 54], [22, 80], [0, 96], [-22, 80]], 4) : lisse([[-15, 56], [0, 51], [15, 56], [17, 84], [0, 100], [-17, 84]], 4);
      K.shape(c, r, g, '#4d141c', 5.5); dedans(c, g, () => { K.blob(c, r, 0, k ? 96 : 76, 16, 14, '#e8755a', 3); c.fillStyle = BLANC; for (let i = -2; i < 2; i++) c.fillRect(i * 10 + 1, 48, 8, 11); }); K.line(c, r, ferme(g), 5.5, INK, 0.3);
      // des lunettes en étoile : un M dans un verre, un W dans l'autre
      if (k < 2) { K.line(c, r, [[-14, -8], [14, -8]], 8, INK, 0.3); [-1, 1].forEach(s => { const e = Array.from({ length: 10 }, (_, i) => pol(s * 27, -7, i % 2 ? 15.5 : 29, -PI / 2 + i * TAU / 10)); K.shape(c, r, e, RED, 5.5); K.shape(c, r, rond(s * 27, -6, 13.5, 13, 18), '#1f2f66', 3.4); lettre(c, r, s * 27, -6, 0.13, 3.4, '#ffd978', 0, s > 0); }); }
      else { [-1, 1].forEach(s => { K.shape(c, r, rond(s * 21, -10, 20, 21, 22), BLANC, 5); K.blob(c, r, s * 21, -8, 4.5, 4.5, INK, 0); }); at(c, 6, 26, 1, () => { K.line(c, r, [[-14, 0], [14, 0]], 7, INK, 0.3); [-1, 1].forEach(s => { const e = Array.from({ length: 10 }, (_, i) => pol(s * 25, 0, i % 2 ? 12 : 23, -PI / 2 + i * TAU / 10)); K.shape(c, r, e, RED, 5); K.shape(c, r, rond(s * 25, 1, 10, 9.5, 16), '#1f2f66', 3); }); }, 0.34); }
      // la toque de fourrure, avec des cornes en plus de celles qu'il a déjà
      at(c, 0, k === 2 ? -78 : -58, 1, () => { [-1, 1].forEach(s => { K.shape(c, r, lisse([[s * 26, -14], [s * 48, -20], [s * 60, -40], [s * 56, -64], [s * 40, -46], [s * 20, -34]], 4), '#f4e6c8', 5.5); K.line(c, r, [[s * 38, -36], [s * 52, -34]], 3, '#a88a5c', 0.3); }); const t = []; for (let i = 0; i <= 26; i++) { const a = PI + i * PI / 26, q = i % 2 ? 1.1 : 0.94; t.push([Math.cos(a) * 50 * q, -4 + Math.sin(a) * 38 * q]); } for (let i = 0; i <= 14; i++) t.push([52 - i * 7.4, (i % 2 ? 20 : 8)]); P.forme(c, r, t, '#9a6238', '#6a3d20', 5.5); for (let i = 0; i < 12; i++) { const x = -38 + r() * 76, y = -28 + r() * 32; K.line(c, r, [[x, y], [x + 3, y + 9]], 3, '#4e2a14', 0.4); } P.forme(c, r, rond(0, -12, 15, 15, 20), '#ffd978', '#d08f2c', 4.5); lettre(c, r, 0, -12, 0.14, 4, RED, 0); }, k === 2 ? 0.28 : 0);
    }, k === 0 ? -0.05 : 0);
    const voix = (x, y, a, s) => at(c, x, y, s || 1, () => { P.forme(c, r, [[2, -13], [30, -17], [30, 17], [2, 13]], '#4a3b4e', '#2a2230', 5.5); P.forme(c, r, [[28, -17], [98, -50], [106, 0], [98, 50], [28, 17]], BLANC, '#dccbb0', 6); K.shape(c, r, [[46, -26], [60, -32], [62, 32], [46, 26]], RED, 4.5); K.shape(c, r, rond(100, 0, 13, 51, 26), '#5a2430', 5.5); K.shape(c, r, rond(101, 0, 6, 26, 18), INK, 0); K.shape(c, r, [[12, 14], [26, 16], [30, 46], [16, 46]], RED, 5); }, a);
    if (k === 0) { voix(182, 212, PI - 0.18); bras([[142, 268], [104, 318], [132, 272]], 38); main(136, 262, -0.9); bras([[262, 268], [330, 236], [344, 150]], 38); main(346, 138, -1.45); }
    if (k === 2) { bras([[142, 268], [104, 280], [130, 210]], 36); main(134, 200, -1.1); bras([[262, 268], [300, 280], [272, 210]], 36); main(268, 200, -2.05); voix(92, 396, 2.62, 0.78); }
    P.matiere(c, { atop: true, pigment: 0.2, grain: 0.42 });
  }

  // ================================================================== CE QUI PASSE : LE LAPIN, LA TONDEUSE, LES NUAGES

  // le lapin blanc, 230 × 190, il court vers la droite et il est en retard. k : 0 ramassé, 1 étiré
  function lapin(c, r, k) {
    const e = k ? 1 : 0, corps = k ? lisse([[36, 104], [70, 78], [118, 78], [160, 92], [164, 118], [128, 134], [80, 138], [44, 130]], 4) : lisse([[50, 108], [74, 72], [118, 70], [150, 90], [156, 122], [126, 142], [84, 146], [54, 136]], 4), jambe = (pts, w) => { K.line(c, r, fil(pts, 4), w + 10, INK, 0.3); K.line(c, r, fil(pts, 4), w, BLANC, 0.2); };
    if (e) { jambe([[62, 118], [34, 132], [10, 128]], 17); jambe([[150, 116], [184, 126], [212, 122]], 13); } else { jambe([[78, 128], [98, 152], [126, 160]], 17); jambe([[136, 120], [128, 146], [106, 156]], 13); }
    K.blob(c, r, e ? 38 : 50, e ? 100 : 106, 15, 14, BLANC, 5.5); P.forme(c, r, corps, BLANC, '#dfe3ea', 5.5);
    dedans(c, corps, () => { K.shape(c, r, e ? [[100, 60], [152, 70], [150, 150], [92, 150]] : [[96, 56], [146, 66], [142, 160], [90, 160]], RED, 5); K.line(c, r, [[e ? 122 : 116, 70], [e ? 120 : 114, 146]], 3.4, '#7d2015', 0.4); [92, 110, 128].forEach(y => K.blob(c, r, e ? 131 : 125, y, 4, 4, OR, 2.4)); }); K.line(c, r, ferme(corps), 5.5, INK, 0.4);
    if (e) { jambe([[72, 124], [46, 146], [20, 152]], 17); jambe([[146, 122], [176, 142], [204, 146]], 13); } else { jambe([[86, 132], [74, 158], [98, 170]], 17); jambe([[142, 124], [152, 148], [136, 166]], 13); }
    at(c, e ? 172 : 160, e ? 78 : 70, 1, () => {
      [[-18, -8, -0.95], [-4, -14, -0.6]].forEach((q, i) => at(c, q[0], q[1], 1, () => { const o = lisse([[-9, 4], [-12, -26], [-6, -54], [4, -58], [11, -28], [9, 4]], 4); K.shape(c, r, o, BLANC, 5.5); K.shape(c, r, lisse([[-3, -4], [-5, -26], [-1, -46], [4, -28], [3, -4]], 3), '#f0a48c', 0); }, q[2] - (e ? 0.25 : 0)));
      const t = lisse([[-26, 4], [-22, -18], [0, -25], [24, -14], [36, 2], [28, 18], [2, 24], [-20, 20]], 4); P.forme(c, r, t, BLANC, '#e6e8ee', 5.5); alpha(c, 0.55, () => K.blob(c, r, 8, 12, 9, 6, '#e8755a', 0)); K.shape(c, r, [[32, -4], [41, 0], [33, 6]], '#e8755a', 3.4); K.blob(c, r, 12, -4, 9.5, 10.5, '#fff', 4); K.blob(c, r, 15, -3, 4.6, 5, INK, 0); K.line(c, r, [[22, 12], [30, 11]], 3.4, INK, 0.2); K.shape(c, r, [[23, 13], [29, 12], [28, 21], [24, 21]], BLANC, 2.6); [[26, 4, 48, 14], [26, 8, 46, 22]].forEach(q => K.line(c, r, [[q[0] + 8, q[1]], [q[2], q[3]]], 2, INK, 0.3));
    });
    // la montre, au bout de sa chaîne
    const m = e ? [86, 162] : [58, 158]; K.line(c, r, fil([[e ? 116 : 112, 116], [e ? 104 : 88, 142], m], 5), 3, OR2, 0.3); P.forme(c, r, rond(m[0], m[1], 15, 15, 22), '#ffd978', '#d08f2c', 5); K.blob(c, r, m[0], m[1], 9.5, 9.5, BLANC, 2.6); K.line(c, r, [[m[0], m[1]], [m[0], m[1] - 7]], 2.4, INK, 0.1); K.line(c, r, [[m[0], m[1]], [m[0] + 5, m[1] + 2]], 2.4, INK, 0.1);
    P.matiere(c, { atop: true, pigment: 0.14, grain: 0.36 });
  }

  // la tondeuse, 170 × 300, les dents en haut ; un œil sur le manche, elle regarde ce qu'elle fait
  function tondeuse(c, r) {
    K.line(c, r, fil([[85, 262], [92, 284], [70, 296], [30, 290]], 5), 12, INK, 0.3); K.line(c, r, fil([[85, 262], [92, 284], [70, 296], [30, 290]], 5), 5, '#5a4a5c', 0.2);
    const d = []; for (let i = 0; i < 9; i++) { const x = 25 + i * 13.4; d.push([x, 44], [x + 2, 12], [x + 7.4, 8], [x + 11, 12], [x + 12.4, 44]); } d.push([148, 74], [22, 74]); P.forme(c, r, d, '#f2f6f8', '#93a5b4', 4.5); K.shape(c, r, [[20, 52], [150, 52], [146, 88], [24, 88]], '#b4c4d0', 5.5); K.line(c, r, [[30, 66], [140, 66]], 4, '#e9f0f4', 0.3);
    const b = lisse([[26, 86], [85, 80], [144, 86], [150, 116], [136, 168], [128, 232], [112, 262], [85, 268], [58, 262], [42, 232], [34, 168], [20, 116]], 4); P.forme(c, r, b, '#d8452f', '#93261a', 6.5, [20, 90, 150, 260]); dedans(c, b, () => { K.shape(c, r, [[0, 176], [170, 176], [170, 194], [0, 194]], OR, 4.5); K.line(c, r, fil([[40, 104], [48, 160], [54, 224]], 4), 9, 'rgba(255,190,160,0.5)', 0.4); }); K.line(c, r, ferme(b), 6.5, INK, 0.5);
    P.oeil(c, r, 85, 134, 34, '#3a62b4', 0.92, { lw: 5, blanc: BLANC }); K.shape(c, r, lisse([[74, 210], [96, 210], [98, 240], [85, 246], [72, 240]], 3), '#2f2438', 4.5); K.shape(c, r, rond(85, 219, 7, 7, 14), OR, 2.6);
    P.matiere(c, { atop: true, pigment: 0.18, grain: 0.36 });
  }

  // une touffe qui vole, 110 × 90 ; le ruban de laine qu'on tond au fil du temps, 800 × 46
  const touffe = (c, r) => { laine(c, r, 55, 46, 27, 16, 9, 15, 5, { boucles: 3 }); P.matiere(c, { atop: true, pigment: 0.14, grain: 0.36 }); };
  function ruban(c, r) { const p = []; for (let x = 16; x < 790; x += 17) { p.push(rond(x, 23 + (r() - 0.5) * 6, 14 + r() * 3, 13 + r() * 3, 16)); } fondre(c, p, LAINE, 4.5); dansTout(c, p, () => { c.fillStyle = degrade(c, 0, 4, 0, 44, 'rgba(0,0,0,0)', 'rgba(168,130,104,0.1)', 'rgba(168,130,104,0.5)'); c.fillRect(0, 0, 800, 46); for (let x = 18; x < 786; x += 23) K.line(c, r, arc(x, 21 + (r() - 0.5) * 6, 7, 6, PI * 0.95, PI * 2.2, 7), 2.4, PLI, 0.3); }); P.matiere(c, { atop: true, pigment: 0.14, grain: 0.3 }); }

  // la pancarte du traître, 200 × 250 : une flèche de bois qui descend, un œil dessus
  function pancarte(c, r) {
    K.line(c, r, fil([[46, 40], [100, 4], [154, 40]], 6), 9, INK, 0.3); K.line(c, r, fil([[46, 40], [100, 4], [154, 40]], 6), 4, '#d9b26a', 0.3);
    const p = [[22, 36], [178, 32], [176, 138], [194, 140], [100, 238], [8, 142], [26, 140]]; P.forme(c, r, p, '#ecb85c', '#c27f34', 6.5); dedans(c, p, () => { [70, 108, 146, 184].forEach(y => K.line(c, r, [[0, y], [200, y + 3]], 3, '#8a5420', 0.8)); for (let i = 0; i < 16; i++) { const x = 14 + r() * 170, y = 40 + r() * 180; K.line(c, r, [[x, y], [x + 12 + r() * 16, y + 1]], 1.8, '#a06a2c', 0.4); } }); K.line(c, r, ferme(p), 6.5, INK, 0.5); [[36, 48], [164, 45]].forEach(q => K.blob(c, r, q[0], q[1], 4.6, 4.6, '#6a4a2a', 2.4));
    P.oeil(c, r, 100, 100, 58, RED, 0.96, { lw: 6.5, blanc: BLANC }); [-0.7, -0.35, 0, 0.35, 0.7].forEach(a => K.line(c, r, [pol(100, 104, 48 + Math.abs(a) * 9, -PI / 2 + a), pol(100, 104, 62 + Math.abs(a) * 9, -PI / 2 + a)], 5.5, INK, 0.3));
    P.matiere(c, { atop: true, pigment: 0.2, grain: 0.45 });
  }

  // « ce ne sont pas des nuages », 320 × 210 : quatre sabots pendent dessous, et ça dort. orage : 520 × 340, il en a gros sur le cœur
  function nuage(c, r, orage) {
    const k = orage ? 1.62 : 1; c.save(); c.scale(k, k); const f = orage ? '#8a93b0' : BLANC, lw = orage ? 4.6 : 5.5; [[96, 1], [126, -1], [196, 1], [226, -1]].forEach((q, i) => { K.line(c, r, [[q[0], 146], [q[0] + q[1] * 3, 172]], 19, INK, 0.3); K.line(c, r, [[q[0], 146], [q[0] + q[1] * 3, 172]], 10, orage ? '#6d6480' : CHAIR, 0.2); K.shape(c, r, [[q[0] + q[1] * 3 - 9, 170], [q[0] + q[1] * 3 + 9, 170], [q[0] + q[1] * 3 + 10, 186], [q[0] + q[1] * 3 + 1, 183], [q[0] + q[1] * 3 - 10, 186]], SABOT, 4); });
    const p = [[70, 112, 44], [112, 78, 48], [164, 62, 50], [214, 82, 46], [254, 112, 40], [120, 122, 44], [170, 124, 46], [216, 124, 38]].map(q => rond(q[0], q[1], q[2], q[2] * 0.92, 26)); fondre(c, p, f, lw); dansTout(c, p, () => { c.fillStyle = orage ? degrade(c, 0, 10, 0, 172, 'rgba(255,255,255,0.12)', 'rgba(40,36,76,0.2)', 'rgba(30,26,62,0.72)') : degrade(c, 0, 10, 0, 172, 'rgba(120,140,190,0)', 'rgba(120,140,190,0.12)', 'rgba(110,130,186,0.55)'); c.fillRect(0, 0, 320, 210); [[74, 92, 20], [112, 52, 24], [176, 36, 24], [232, 74, 22], [262, 108, 16], [118, 140, 18], [204, 142, 18]].forEach(q => K.line(c, r, arc(q[0], q[1], q[2], q[2] * 0.85, PI * 0.95, PI * 1.95, 9), 3, orage ? '#4e5476' : '#9fb0d4', 0.4)); });
    at(c, 168, 98, orage ? 1.02 : 0.86, () => { const h = orage ? '#a79bb8' : CHAIR; [-1, 1].forEach(s => K.shape(c, r, lisse([[s * 30, -14], [s * 54, -18], [s * 66, -2], [s * 50, 8], [s * 30, 4]], 3), h, 4.6)); P.forme(c, r, lisse([[-32, -26], [0, -40], [32, -26], [32, 6], [20, 34], [0, 42], [-20, 34], [-32, 6]], 4), h, orage ? '#7d7196' : CHAIR2, 5); [-1, 1].forEach(s => { if (orage) { K.shape(c, r, rond(s * 14, -5, 9.5, 11, 18), BLANC, 3.8); K.blob(c, r, s * 14, -1, 4, 5, INK, 0); K.line(c, r, [[s * 26, -20], [s * 6, -26]], 4.6, INK, 0.3); } else K.line(c, r, arc(s * 14, -9, 9, 7, 0.2, PI - 0.2, 7), 4.4, INK, 0.3); }); K.line(c, r, [[-6, 16], [-3, 20]], 3.6, INK, 0.2); K.line(c, r, [[6, 16], [3, 20]], 3.6, INK, 0.2); K.line(c, r, orage ? arc(0, 36, 11, 8, PI + 0.3, TAU - 0.3, 7) : arc(0, 24, 9, 6, 0.3, PI - 0.3, 7), 4, INK, 0.2); });
    c.restore(); P.matiere(c, { atop: true, pigment: 0.16, grain: 0.36 });
  }
  function goutte(c, r) { P.forme(c, r, lisse([[24, 6], [36, 28], [42, 46], [36, 62], [24, 67], [12, 62], [6, 46], [12, 28]], 4), '#c2e2f2', '#5c9ec4', 5); K.line(c, r, arc(24, 46, 10, 11, PI * 0.6, PI * 1.05, 6), 4, '#ffffff', 0.2); }
  function clou(c, r) { P.forme(c, r, [[16, 14], [26, 14], [24, 58], [21, 68], [18, 58]], '#eef3f6', '#8a9aa8', 4.5, [16, 0, 26, 0]); P.forme(c, r, [[5, 6], [37, 5], [37, 16], [5, 17]], '#dfe7ec', '#96a6b4', 4.5); }

  // la caméra qui descend du plafond quand il ne faut plus bouger, 300 × 260 : son objectif est un œil
  function camera(c, r) {
    K.line(c, r, [[150, 0], [150, 74]], 25, INK, 0.4); K.line(c, r, [[150, 0], [150, 74]], 14, '#aeb9c8', 0.3); P.forme(c, r, lisse([[112, 62], [188, 62], [196, 86], [104, 86]], 3), '#8a97aa', '#5c677c', 5.5);
    const b = lisse([[44, 92], [150, 82], [256, 92], [264, 150], [252, 214], [150, 222], [48, 214], [36, 150]], 4); P.forme(c, r, b, '#d3dae4', '#7c889e', 6.5); dedans(c, b, () => { K.shape(c, r, [[20, 190], [280, 190], [280, 206], [20, 206]], OR, 4); K.line(c, r, fil([[58, 108], [150, 98], [240, 108]], 5), 6, 'rgba(255,255,255,0.7)', 0.4); }); K.line(c, r, ferme(b), 6.5, INK, 0.5);
    K.blob(c, r, 150, 152, 66, 62, '#2b2338', 6); P.forme(c, r, rond(150, 152, 53, 50, 32), '#5a4a78', '#1c1630', 4.5); P.oeil(c, r, 150, 152, 44, '#4a78c8', 0.98, { lw: 6, blanc: BLANC }); K.line(c, r, arc(150, 152, 58, 54, PI * 1.1, PI * 1.42, 8), 4.5, 'rgba(255,255,255,0.55)', 0.3); K.blob(c, r, 236, 118, 9.5, 9.5, '#ff5a42', 4);
    P.matiere(c, { atop: true, pigment: 0.18, grain: 0.38 });
  }
  // l'éclat derrière un cachet qui tombe sur l'écran, 520 × 420, blanc : le jeu le teinte
  function eclat(c, r) { const p = []; for (let i = 0; i < 44; i++) { const a = i * TAU / 44, k = i % 2 ? 0.7 + r() * 0.05 : 0.9 + r() * 0.12; p.push([260 + Math.cos(a) * 246 * k, 210 + Math.sin(a) * 198 * k]); } K.shape(c, r, p, '#ffffff', 7); }

  // un faisceau de projecteur, 360 × 900, la lampe en bas ; un halo rond, 320 × 320, à teinter
  function faisceau(c) { const g = c.createLinearGradient(0, 900, 0, 0); [[0, 0.62], [0.35, 0.34], [0.75, 0.12], [1, 0]].forEach(s => g.addColorStop(s[0], 'rgba(255,240,196,' + s[1] + ')')); c.filter = 'blur(5px)'; c.fillStyle = g; c.beginPath(); c.moveTo(166, 895); c.lineTo(194, 895); c.lineTo(344, 6); c.lineTo(16, 6); c.closePath(); c.fill(); c.filter = 'none'; }
  const halo = c => P.halo(c, 160, 160, 158, '255,255,255', 1);

  // l'état « Mouton », 128 × 128 : une tête de mouton, une bosse et un sparadrap
  function etat(c, r) {
    at(c, 64, 66, 1, () => { [-1, 1].forEach(s => K.shape(c, r, lisse([[s * 26, -6], [s * 44, -12], [s * 57, 0], [s * 46, 13], [s * 26, 10]], 3), CHAIR, 5.5)); laine(c, r, 0, -18, 28, 16, 9, 14, 6, { boucles: 0 }); P.forme(c, r, lisse([[-26, -16], [0, -24], [26, -16], [26, 12], [16, 36], [0, 44], [-16, 36], [-26, 12]], 4), CHAIR, CHAIR2, 6); [-1, 1].forEach(s => { K.blob(c, r, s * 12, 0, 8.5, 9, BLANC, 4); K.blob(c, r, s * 12 + 1, 1, 3.6, 3.8, INK, 0); }); K.line(c, r, arc(0, 24, 9, 7, 0.2, PI - 0.2, 7), 5, INK, 0.2); });
    at(c, 82, 28, 1, () => { K.shape(c, r, lisse([[-20, -7], [20, -7], [22, 0], [20, 7], [-20, 7], [-22, 0]], 3), '#f2cf9c', 4.5); K.shape(c, r, carre(-7, -6, 14, 12), '#d99e66', 0); }, 0.6);
  }

  // ================================================================== LE MEETING, 1920 × 1080

  // l'écran géant : le bord extérieur du cadre, puis la toile ; les ampoules du cadre, tout autour
  const CADRE = [524, 240, 872, 364], TOILE = [560, 274, 800, 296];
  const AUTOUR = (() => { const [x, y, w, h] = CADRE, m = 17, p = [[x + m, y + m], [x + w - m, y + m], [x + w - m, y + h - m], [x + m, y + h - m], [x + m, y + m]], o = []; [26, 10, 26, 10].forEach((n, s) => { for (let i = 0; i < n; i++) o.push([lerp(p[s][0], p[s + 1][0], i / n), lerp(p[s][1], p[s + 1][1], i / n)]); }); return o; })();
  // les lumières du cadre qui courent, 912 × 404 (le cadre et vingt pixels autour) : une ampoule sur deux ; k et 1 - k s'échangent
  function cadre(c, r, k) { AUTOUR.forEach((q, i) => { if (i % 2 === k) perle(c, r, q[0] - CADRE[0] + 20, q[1] - CADRE[1] + 20, 8, true); }); }

  // la foule au loin : une tache de laine, deux oreilles, une casquette, et deux yeux qui tournent
  function ombre(c, r, x, y, s, col, a) {
    at(c, x, y, s, () => { c.fillStyle = col; const b = (u, v, q, w) => { c.beginPath(); c.ellipse(u, v, q, w || q, 0, 0, TAU); c.fill(); }; for (let i = 0; i < 9; i++) { const t = PI + i * PI / 8; b(Math.cos(t) * 52, 74 + Math.sin(t) * 34, 24); } c.fillRect(-74, 74, 148, 120); b(0, 0, 32, 46); b(-46, -14, 24, 11); b(46, -14, 24, 11); const t = r(); if (t < 0.6) { b(0, -40, 36, 26); b(0, -28, 46, 9); } else if (t < 0.8) { c.beginPath(); c.moveTo(-40, -30); c.lineTo(0, -92); c.lineTo(40, -30); c.closePath(); c.fill(); } else for (let i = 0; i < 6; i++) b(-24 + i * 9.6, -44, 12);
      if (r() < 0.24) { c.lineWidth = 17; c.lineCap = 'round'; c.strokeStyle = col; const d = r() < 0.5 ? -1 : 1; c.beginPath(); c.moveTo(d * 56, 70); c.lineTo(d * 78, 14); c.lineTo(d * 74, -52); c.stroke(); }
      c.globalAlpha *= a; [-14, 14].forEach(d => { c.fillStyle = '#ffe9b8'; b(d, -6, 9.5); c.strokeStyle = col; c.lineWidth = 2.2; c.beginPath(); for (let i = 0; i <= 18; i++) { const q = pol(d, -6, 1 + i * 0.42, i * 0.72); i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1]); } c.stroke(); }); });
  }

  function pylone(c, r, x, w, y0, y1) {
    const barre = (a, b, lw) => { K.line(c, r, [a, b], lw + 6, INK, 0.5); K.line(c, r, [a, b], lw, '#aeb9c8', 0.4); }; for (let y = y0; y < y1 - 20; y += w * 1.25) { barre([x, y], [x + w, y + w * 1.25], 4); barre([x + w, y], [x, y + w * 1.25], 4); barre([x, y], [x + w, y], 4); }
    barre([x, y0], [x, y1], 9); barre([x + w, y0], [x + w, y1], 9);
  }
  // des haut-parleurs : leurs membranes sont des yeux
  function enceintes(c, r, x, y, n) { for (let i = 0; i < n; i++) { const b = [[x, y + i * 74], [x + 62, y + i * 74 + 1], [x + 60, y + i * 74 + 68], [x + 2, y + i * 74 + 67]]; P.forme(c, r, b, '#54446a', '#2d2440', 5); K.blob(c, r, x + 31, y + i * 74 + 35, 25, 25, '#1b1528', 4); P.oeil(c, r, x + 31, y + i * 74 + 35, 19, [RED, OCRE, '#4a78c8'][i % 3], 0.95, { lw: 3.4, dx: x < 960 ? 0.24 : -0.24 }); } }

  // le tableau de liège : tout est relié à tout par un fil de laine rouge
  function liege(c, r, x, y) {
    [[36, 296, 20, 400], [308, 296, 326, 400]].forEach(q => { K.line(c, r, [[x + q[0], y + q[1]], [x + q[2], y + q[3]]], 17, INK, 0.6); K.line(c, r, [[x + q[0], y + q[1]], [x + q[2], y + q[3]]], 9, BOIS2, 0.6); });
    const b = [[x, y], [x + 344, y - 4], [x + 346, y + 300], [x + 2, y + 304]]; P.forme(c, r, b, '#a8683a', '#74401f', 7); const l = [[x + 16, y + 16], [x + 328, y + 13], [x + 329, y + 283], [x + 18, y + 287]]; P.forme(c, r, l, '#dcab6c', '#b98146', 5); dedans(c, l, () => { for (let i = 0; i < 260; i++) { c.fillStyle = r() < 0.5 ? 'rgba(110,64,24,0.34)' : 'rgba(255,226,170,0.34)'; c.beginPath(); c.arc(x + 16 + r() * 316, y + 12 + r() * 276, 1 + r() * 2.2, 0, TAU); c.fill(); } });
    const pieces = [[72, 70, 82, 68, -0.08, 0], [172, 58, 70, 66, 0.05, 1], [276, 72, 80, 70, 0.08, 2], [62, 164, 70, 76, 0.07, 3], [174, 158, 88, 96, -0.03, 4], [286, 168, 68, 74, -0.07, 5], [84, 244, 80, 58, -0.05, 6], [188, 250, 60, 54, 0.09, 7], [276, 248, 84, 56, 0.03, 8]], pin = pieces.map(q => [x + q[0], y + q[1] - q[3] / 2 + 8]);
    pieces.forEach(q => at(c, x + q[0], y + q[1], 1, () => {
      const w = q[2], h = q[3]; c.fillStyle = 'rgba(40,20,20,0.35)'; c.fillRect(-w / 2 + 4, -h / 2 + 6, w, h); K.shape(c, r, carre(-w / 2, -h / 2, w, h), q[5] === 4 ? BLANC : CREAM, 3.6); const f = (col) => K.shape(c, r, carre(-w / 2 + 6, -h / 2 + 6, w - 12, h - 18), col, 2.6);
      if (q[5] === 0) { f('#8fb7d8'); [[-12, -4, 12], [2, -9, 13], [15, -3, 10]].forEach(p => K.blob(c, r, p[0], p[1], p[2], p[2] * 0.8, BLANC, 0)); K.line(c, r, arc(0, -4, 34, 21, 0, TAU, 20), 3, RED, 0.8); }
      if (q[5] === 1) { P.forme(c, r, [[0, -24], [25, 18], [-25, 18]], OCRE, OR2, 3.4); P.oeil(c, r, 0, 4, 11, COBALT, 0.95, { lw: 2.6 }); }
      if (q[5] === 2) { f('#6f9f63'); at(c, -4, 4, 0.2, () => { c.translate(-100, -100); lapin(c, r, 1); }); }
      if (q[5] === 3) { f('#24356e'); K.blob(c, r, 0, -4, 15, 15, '#f4ecd2', 3); [[-5, -7, 3], [5, 0, 4], [-3, 4, 2]].forEach(p => K.blob(c, r, p[0], p[1], p[2], p[2], '#c9bd9a', 0)); K.line(c, r, [[-6, -32], [-4, -19]], 1.8, BLANC, 0.3); K.line(c, r, [[7, -32], [5, -19]], 1.8, BLANC, 0.3); }
      if (q[5] === 4) { f('#c7d8e4'); at(c, 0, 4, 0.52, () => tete(c, r, 5, false, false)); }
      if (q[5] === 5) { f('#e8c79a'); K.line(c, r, [[-6, 14], [-14, -16], [-8, 0], [-4, -22], [1, -2], [6, -22], [8, 0], [15, -14], [9, 14], [-6, 14]], 3, INK, 0.3); K.line(c, r, arc(0, 0, 5, 5, 0, TAU, 8), 2.2, RED, 0.2); }
      if (q[5] === 6) { [[-28, -12, 40], [-28, -2, 54], [-28, 8, 30]].forEach(p => K.line(c, r, [[p[0], p[1]], [p[0] + p[2], p[1] + 1]], 5, INK, 0.3)); }
      if (q[5] === 7) lettre(c, r, 0, 3, 0.32, 8, RED, 0);
      if (q[5] === 8) { f('#d8cbb0'); K.line(c, r, fil([[-30, 4], [-16, -10], [-4, 6], [10, -10], [30, 2]], 5), 2.6, INK, 0.4); [[-16, -10], [10, -10]].forEach(p => K.line(c, r, arc(p[0], p[1], 7, 7, 0, TAU, 9), 2.6, RED, 0.3)); }
    }, q[4]));
    // le fil passe partout ; la pelote est tombée
    const fils = [[0, 1], [1, 2], [2, 5], [5, 4], [4, 0], [4, 1], [4, 3], [3, 6], [6, 7], [7, 4], [7, 8], [8, 5], [0, 3], [2, 4]]; fils.forEach(q => { const a = pin[q[0]], b2 = pin[q[1]]; P.chainette(c, r, a[0], a[1] + 2, b2[0], b2[1] + 2, 9, 5.4, 'rgba(50,10,14,0.55)'); P.chainette(c, r, a[0], a[1], b2[0], b2[1], 9, 3.4, '#e0432e'); }); pin.forEach((q, i) => { K.blob(c, r, q[0], q[1], 5.4, 5.4, i % 2 ? OR : '#5b8bd8', 3); });
  }

  // la toile de l'écran : du papier éclairé par derrière
  function toile(c, r) { const [x, y, w, h] = TOILE; c.save(); c.beginPath(); c.rect(x, y, w, h); c.clip(); const g = c.createRadialGradient(x + w / 2, y + h / 2, 40, x + w / 2, y + h / 2, w * 0.62); g.addColorStop(0, '#fffaf0'); g.addColorStop(0.6, '#fbeecb'); g.addColorStop(1, '#eccf92'); c.fillStyle = g; c.fillRect(x, y, w, h); c.fillStyle = 'rgba(140,96,40,0.055)'; for (let i = 0; i < h; i += 6) c.fillRect(x, y + i, w, 2); c.restore(); K.shape(c, r, carre(x, y, w, h), null, 6); }

  function meeting(c, r) {
    P.ciel(c, 0, 760, [[0, '#0b1030'], [0.3, '#1a2768'], [0.62, '#35469a'], [0.82, '#7a5480'], [0.94, '#d07f62'], [1, '#eba75e']]); P.etoiles(c, r, 260, 0, 64, 1920, 470);
    // une constellation, pour ceux qui cherchent
    { const e = [[1560, 262], [1574, 176], [1632, 236], [1692, 172], [1712, 254]]; alpha(c, 0.55, () => K.line(c, r, e, 2.2, '#bcd0ff', 0.8)); e.forEach((q, i) => { P.lueur(c, q[0], q[1], 26, '200,220,255', 0.7); K.shape(c, r, Array.from({ length: 8 }, (_, j) => pol(q[0], q[1], j % 2 ? 2.6 : i % 2 ? 9 : 7, j * TAU / 8)), '#ffffff', 0); }); }
    // les collines, et des antennes qui écoutent
    P.brume(c, 380, 700, '255,170,110', 0, 0.34); P.collines(c, r, 640, 120, [0.7, 0.35, 0.6, 0.3, 0.55, 0.28, 0.66, 0.4, 0.8], '#39427e', '#232b5c', 4, 780); P.collines(c, r, 690, 100, [0.3, 0.7, 0.35, 0.5, 0.25, 0.6, 0.3, 0.75, 0.4], '#28306a', '#181f48', 4, 800);
    [[20, 560, 250], [1888, 556, 270], [1540, 588, 150]].forEach(q => { const [x, y, h] = q; K.line(c, r, [[x - h * 0.09, y], [x, y - h]], 4.5, INK, 0.5); K.line(c, r, [[x + h * 0.09, y], [x, y - h]], 4.5, INK, 0.5); for (let i = 1; i < 7; i++) K.line(c, r, [[x - h * 0.09 * (1 - i / 7), y - h * i / 7], [x + h * 0.09 * (1 - (i + 0.6) / 7), y - h * (i + 0.6) / 7]], 2.6, INK, 0.4); [0.62, 0.8].forEach((t, i) => { const s = i ? 1 : -1; K.shape(c, r, lisse([[x + s * 4, y - h * t - 12], [x + s * 26, y - h * t - 17], [x + s * 30, y - h * t + 6], [x + s * 5, y - h * t + 10]], 3), '#cdd6e2', 3.4); }); P.lueur(c, x, y - h - 4, 44, '255,80,60', 0.85); K.blob(c, r, x, y - h - 4, 5.5, 5.5, '#ff6a4c', 2.6); });
    // la foule, dans le noir : de plus en plus près
    [[606, 0.42, '#343d7c', 0.5, 62], [648, 0.52, '#28306a', 0.62, 74], [700, 0.64, '#1d2553', 0.7, 92], [762, 0.8, '#141a3e', 0.72, 118]].forEach((q, k) => { for (let x = -30 + (k % 2) * q[4] / 2; x < 1960; x += q[4]) ombre(c, r, x + (r() - 0.5) * 16, q[0] + (r() - 0.5) * 12, q[1] * (0.94 + r() * 0.12), q[2], q[3]); P.brume(c, q[0] + 30, q[0] + 160, '16,18,48', 0, 0.5); c.fillStyle = q[2]; c.fillRect(0, q[0] + 118 * q[1] + 24, 1920, 300); });
    // la scène : deux pylônes, une poutre, les haut-parleurs, des fanions
    pylone(c, r, 470, 40, 96, 660); pylone(c, r, 1410, 40, 96, 660); [[120, 12], [206, 6]].forEach(q => { K.line(c, r, [[466, q[0]], [1454, q[0]]], q[1] + 7, INK, 0.7); K.line(c, r, [[466, q[0]], [1454, q[0]]], q[1], '#aeb9c8', 0.5); }); for (let x = 512; x < 1410; x += 58) { K.line(c, r, [[x, 124], [x + 29, 204], [x + 58, 124]], 9, INK, 0.5); K.line(c, r, [[x, 124], [x + 29, 204], [x + 58, 124]], 4, '#8fa0b4', 0.4); }
    const corde = (x0, y0, x1, y1, s, n) => { const p = Array.from({ length: 21 }, (_, i) => [lerp(x0, x1, i / 20), lerp(y0, y1, i / 20) + Math.sin(i / 20 * PI) * s]); K.line(c, r, p, 4, INK, 0.5); semis(p, Math.hypot(x1 - x0, y1 - y0) / n, 14).forEach((q, i) => { K.shape(c, r, [[q[0] - 13, q[1] - 1], [q[0] + 13, q[1] + 1], [q[0] + 1, q[1] + 32]], [RED, OR, '#3f68bd', CREAM, '#6f9f63'][i % 5], 3.6); }); };
    corde(470, 98, -20, 56, 62, 13); corde(1450, 98, 1940, 48, 44, 13); enceintes(c, r, 398, 256, 4); enceintes(c, r, 1462, 256, 4);
    // la lune est en carton, on voit les ficelles
    { const x = 150, y = 150; [[-26, -44], [24, -46]].forEach(q => K.line(c, r, [[x + q[0] * 1.3, 0], [x + q[0], y + q[1]]], 2.6, '#e9dcc0', 0.6)); P.lueur(c, x, y, 250, '255,236,180', 0.55); P.forme(c, r, rond(x + 7, y + 7, 62, 62, 34), '#8a6a4a', 0, 5); P.forme(c, r, rond(x, y, 62, 62, 34), '#fff3cc', '#e6c98a', 6); alpha(c, 0.55, () => [[-24, -20, 13], [22, 20, 16], [-14, 30, 8], [30, -26, 7]].forEach(q => K.blob(c, r, x + q[0], y + q[1], q[2], q[2], '#cfae70', 0))); P.oeil(c, r, x + 2, y - 4, 24, COBALT, 0.7, { lw: 4 }); K.shape(c, r, carre(x - 34, y - 56, 18, 12), '#d9c49a', 2.6); K.shape(c, r, carre(x + 16, y - 58, 18, 12), '#d9c49a', 2.6); }
    // le cadre de l'écran, comme celui d'un vieux théâtre
    { const [x, y, w, h] = CADRE; P.ombre(c, x + w / 2, y + h - 6, w * 0.6, 66, 0.5); P.forme(c, r, carre(x, y, w, h), '#d9452f', '#8f2418', 8); K.shape(c, r, carre(x + 5, y + 5, w - 10, h - 10), null, 0); c.save(); c.lineWidth = 5; c.strokeStyle = OR; c.strokeRect(x + 7, y + 7, w - 14, h - 14); c.restore(); K.shape(c, r, carre(x + 30, y + 28, w - 60, h - 56), OR2, 5); AUTOUR.forEach(q => perle(c, r, q[0], q[1], 8, false)); }
    // les douilles des dix grosses ampoules, cinq de chaque côté du M
    for (let i = 0; i < 10; i++) { const x = douille(i); K.shape(c, r, [[x - 15, 240], [x - 12, 226], [x + 12, 226], [x + 15, 240]], '#5a4a6c', 4); }
    liege(c, r, 34, 238);
    // le pré : des tracts, des touffes de laine
    P.forme(c, r, [[-20, 868], [500, 852], [1000, 862], [1500, 850], [1940, 866], [1940, 1100], [-20, 1100]], '#4a5a78', '#2a3352', 5); P.herbe(c, r, 0, 880, 1920, 1060, 240, '#1c2444', 13); for (let i = 0; i < 18; i++) at(c, r() * 1920, 896 + r() * 84, 0.8 + r() * 0.5, () => { K.shape(c, r, [[-15, -9], [14, -12], [17, 8], [-13, 11]], CREAM, 2.6); if (i % 2) P.oeil(c, r, 1, -1, 8, RED, 0.9, { lw: 2 }); else [-4, 1, 6].forEach(v => K.line(c, r, [[-9, v - 1], [9, v - 2]], 2.4, INK, 0.2)); }, r() * 3); for (let i = 0; i < 7; i++) at(c, r() * 1500, 896 + r() * 78, 0.32 + r() * 0.2, () => laine(c, r, 0, 0, 27, 14, 8, 14, 7, { boucles: 1 }));
    // le pupitre du gourou : un gros œil, des franges
    { const x = 1700; P.ombre(c, x, 982, 250, 46, 0.7); P.forme(c, r, [[1566, 700], [1834, 700], [1812, 1100], [1588, 1100]], '#a8602e', '#5e2f16', 7); [1622, 1700, 1778].forEach(q => K.line(c, r, [[q, 704], [lerp(q, x, 0.12), 1090]], 3, '#4a2410', 1)); { const o = 846; for (let i = 0; i < 13; i++) { const a = -PI / 2 + i * TAU / 13; K.line(c, r, [pol(x, o, 74, a), pol(x, o, i % 2 ? 92 : 100, a)], 8, OR, 0.6); } P.forme(c, r, rond(x, o, 62, 62, 34), '#e0a34a', '#a8682a', 6); P.oeil(c, r, x, o, 46, RED, 0.95, { lw: 6, blanc: BLANC }); } P.forme(c, r, lisse([[1540, 668], [1700, 656], [1860, 668], [1862, 698], [1700, 708], [1538, 698]], 4), '#c97b3e', '#8a4a22', 7); laine(c, r, x, 706, 138, 7, 30, 14, 5, { boucles: 0 }); }
    P.lumiere(c, { ombre: '#1a1c4e', force: 0.36, haut: 0.16, bas: 0.3, feux: [{ x: 960, y: 420, r: 900, k: 0.7, c: '255,226,160', a: 0.24, sy: 0.72 }, { x: 960, y: 150, r: 460, k: 0.8, c: '255,150,90', a: 0.3 }, { x: 210, y: 380, r: 420, k: 0.8, c: '255,230,180', a: 0.12 }, { x: 1700, y: 560, r: 520, k: 0.9, c: '255,226,170', a: 0.16 }, { x: 900, y: 930, r: 980, k: 0.75, c: '255,236,190', a: 0.16, sy: 0.24 }] });
    toile(c, r); P.matiere(c, { pigment: 0.3, grain: 0.55 }); P.vignette(c, 0.55, 960, 520, 620, 1240);
  }
  // où est la douille de la grosse ampoule i, sur le bord du cadre
  const douille = i => i < 5 ? 560 + i * 56 : 1136 + (i - 5) * 56;

  // la barrière devant le troupeau, 1560 × 126 : un drap rayé, une frange
  function barriere(c, r) {
    const n = 26, h = i => 92 + (i % 2 ? 0 : 16); P.ombre(c, 780, 112, 780, 16, 0.5); const drap = [[10, 22], [1550, 22], [1550, 100]]; for (let i = n; i >= 0; i--) drap.push([10 + i * 1540 / n, h(i)]); P.forme(c, r, drap, '#3f68bd', '#28488c', 5.5); dedans(c, drap, () => { for (let i = 0; i < n; i += 2) { P.forme(c, r, [[10 + i * 1540 / n, 10], [10 + (i + 1) * 1540 / n, 10], [10 + (i + 1) * 1540 / n, 124], [10 + i * 1540 / n, 124]], '#fff6df', '#d9c8a6', 0); } for (let i = 1; i < n; i++) K.line(c, r, [[10 + i * 1540 / n, 20], [10 + i * 1540 / n, 120]], 2.4, INK, 0.5); c.fillStyle = degrade(c, 0, 22, 0, 120, 'rgba(20,20,60,0.34)', 'rgba(20,20,60,0)', 'rgba(20,20,60,0.24)'); c.fillRect(0, 0, 1560, 126); }); K.line(c, r, ferme(drap), 5.5, INK, 0.6);
    for (let i = 0; i < 5; i++) { const x = 160 + i * 310; P.forme(c, r, rond(x, 62, 29, 29, 26), '#ffd978', '#d08f2c', 5); P.oeil(c, r, x, 62, 19, i % 2 ? COBALT : RED, 0.95, { lw: 3.6, blanc: BLANC }); }
    K.line(c, r, [[4, 18], [780, 15], [1556, 18]], 21, INK, 0.7); K.line(c, r, [[4, 18], [780, 15], [1556, 18]], 12, '#c9d2dc', 0.4); K.line(c, r, [[8, 15], [780, 12], [1552, 15]], 3, '#ffffff', 0.4);
    P.matiere(c, { atop: true, pigment: 0.24, grain: 0.42 });
  }

  // la mire, 800 × 296, quand M se tait : des bandes, et un œil au milieu
  function mire(c, r) {
    ['#f4ead2', OR, '#5aa0b4', '#6f9f63', '#b06a9c', RED, '#3f68bd', '#2a2338'].forEach((f, i) => { c.fillStyle = f; c.fillRect(i * 100, 0, 101, 206); }); ['#15131a', '#3a3342', '#6b6078', '#9d93a4', '#cdc4c4', '#f4ead2', '#fffaf0', '#15131a'].forEach((f, i) => { c.fillStyle = f; c.fillRect(i * 100, 206, 101, 90); }); for (let i = 1; i < 8; i++) K.line(c, r, [[i * 100, 0], [i * 100, 296]], 4, INK, 0.6); K.line(c, r, [[0, 206], [800, 206]], 5, INK, 0.6);
    P.forme(c, r, rond(400, 148, 124, 124, 48), '#fffaf0', '#ecd7a6', 8); for (let i = 0; i < 13; i++) { const a = -PI / 2 + i * TAU / 13; K.line(c, r, [pol(400, 148, 100, a), pol(400, 148, 116, a)], 6, INK, 0.3); } P.oeil(c, r, 400, 148, 82, '#3a62b4', 0.95, { lw: 8, blanc: BLANC }); c.fillStyle = 'rgba(20,14,40,0.10)'; for (let i = 0; i < 296; i += 6) c.fillRect(0, i, 800, 2); P.matiere(c, { pigment: 0.2, grain: 0.4 });
  }

  Object.assign(window.minijeux = window.minijeux || {}, { manonMouton: mouton, manonCasquette: casquette, manonTete: teteHeros, manonCostume: costume, manonManche: manche, manonEnseigne: enseigne, manonAmpoule: ampoule, manonCachet: cachet, manonLettre: lettrePapier, manonPli: pli, manonBelier: belier, manonLapin: lapin, manonTondeuse: tondeuse, manonTouffe: touffe, manonRuban: ruban, manonPancarte: pancarte, manonNuage: nuage, manonGoutte: goutte, manonClou: clou, manonFaisceau: faisceau, manonHalo: halo, manonEtat: etat, manonCamera: camera, manonEclat: eclat, manonMeeting: meeting, manonCadre: cadre, manonBarriere: barriere, manonMire: mire });
})();
