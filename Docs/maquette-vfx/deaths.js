// deaths.js : « la fin des anges ». Quand un ange tombe, sa carte ne s'efface pas : elle finit d'une de ces trois façons, dessinées à l'encre.
// À charger après cards.js. window.deathNames ; window.drawDeath(ctx, nom, image 0..15, graine) ; window.deathInfo.
// Repère : cadre 640 x 800, fond transparent, la carte occupe x 195..445, y 275..665 (centre 320 x 470). 16 images, 12 par seconde.
// La carte de l'ange doit disparaître à l'image 1 (l'image 0 la recouvre déjà d'un éclat).
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, YELLOW = K.YELLOW;
  const PAPER = '#f1e7cf', CX = 320, CY = 470, CT = 275, CB = 665, CL = 195, CR = 445;
  const at = (ctx, x, y, rot, k, fn) => { ctx.save(); ctx.translate(x, y); if (rot) ctx.rotate(rot); if (k && k !== 1) ctx.scale(k, k); fn(); ctx.restore(); };
  const fade = (ctx, a, fn) => { if (a <= 0.01) return; ctx.save(); ctx.globalAlpha *= Math.min(1, a); fn(); ctx.restore(); };
  const key = (f, ks) => { if (f <= ks[0][0]) return ks[0][1]; for (let i = 1; i < ks.length; i++) if (f <= ks[i][0]) { const a = ks[i - 1], b = ks[i]; return a[1] + (b[1] - a[1]) * (f - a[0]) / (b[0] - a[0]); } return ks[ks.length - 1][1]; };
  const star = (ctx, r, x, y, k, col) => { const pts = []; for (let i = 0; i < 18; i++) { const a = i / 18 * Math.PI * 2 + 0.2, d = (i % 2 ? 26 : 62 + 22 * r()) * k; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } K.shape(ctx, r, pts, col || YELLOW, 6); K.blob(ctx, r, x, y, 15 * k, 15 * k, CREAM, 0); };
  const plume = (ctx, r, x, y, rot, k, col) => at(ctx, x, y, rot, k, () => { K.shape(ctx, r, [[-60, 0], [-44, -13], [10, -13], [38, 0], [10, 12], [-44, 12]], col || CREAM, 4.5); K.line(ctx, r, [[-76, 0], [32, 0]], 2.5, INK, 0.2); [-36, -14, 8].forEach(xx => K.line(ctx, r, [[xx, -9], [xx + 9, 0], [xx, 9]], 2, INK, 0.2)); });
  const ringLine = (ctx, r, x, y, rx, ry, lw, col) => { const p = K.ellipsePts(x, y, rx, ry, 20); p.push(p[0]); K.line(ctx, r, p, lw + 5, INK, 0.6); K.line(ctx, r, p, lw, col, 0.6); };
  const scrap = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot, k, () => K.shape(ctx, r, [[-16, -10], [12, -14], [18, 6], [-4, 14], [-18, 4]], PAPER, 3.5));

  const D = {}, INFO = {};

  // ---------- 1. Les plumes : l'ange éclate en plumes, son auréole tombe, rebondit et roule ----------
  D.plumes = (ctx, f, r) => {
    if (f === 0) { star(ctx, r, CX, CY, 2.3, CREAM); star(ctx, r, CX, CY, 1.2, YELLOW); }
    if (f === 1) star(ctx, r, CX, CY, 1.5, CREAM);
    const dirs = [[-1.0, -0.9, 0.5], [-0.3, -1.2, -0.4], [0.5, -1.1, 0.9], [1.1, -0.6, -0.7], [-1.2, 0.0, 0.3], [1.2, 0.1, -0.2], [-0.7, 0.6, 1.1], [0.7, 0.7, -1.0], [0.0, -0.5, 0.2], [0.2, 0.4, -0.6]];
    dirs.forEach((d, i) => { const t = Math.min(f, 4) / 4, late = Math.max(0, f - 4);
      const x = CX + d[0] * 190 * t + Math.sin((f + i * 2) * 0.9) * 16 * (late > 0 ? 1 : 0), y = CY + d[1] * 170 * t + late * (13 + (i % 3) * 4);
      fade(ctx, key(f, [[0, 1], [10, 1], [15, 0]]), () => plume(ctx, r, x, y, d[2] + f * 0.22 * (i % 2 ? 1 : -1), 0.95 + (i % 3) * 0.12, CREAM)); });
    // l'auréole : elle tombe de la tête, rebondit deux fois, roule vers la droite et se couche
    const hy = key(f, [[0, 330], [1, 330], [4, 650], [6, 560], [8, 652], [9, 624], [10, 654], [15, 656]]), hx = key(f, [[0, 320], [4, 330], [8, 380], [10, 420], [13, 500], [15, 520]]);
    const ry = key(f, [[0, 16], [3, 16], [4, 9], [5, 18], [8, 10], [9, 16], [11, 15], [13, 8], [15, 5]]);
    fade(ctx, key(f, [[0, 1], [13, 1], [15, 0.3]]), () => { ringLine(ctx, r, hx, hy, 62, ry, 8, YELLOW); if (f === 4 || f === 8) [[-70, 0], [70, 0]].forEach(q => K.line(ctx, r, [[hx + q[0], 664], [hx + q[0] * 1.5, 652]], 4, INK, 0.3)); });
    if (f >= 11 && f <= 14) K.line(ctx, r, [[hx - 90, 668], [hx - 130 - (f - 11) * 10, 668]], 4, INK, 0.3);
  };
  INFO.plumes = { nom: 'Les Plumes', quoi: 'l\'ange éclate en plumes ; son auréole tombe, rebondit et roule hors de l\'image' };

  // ---------- 2. La déchirure : la carte se déchire en deux, les moitiés tombent ----------
  const tear = [[0, -195], [-16, -150], [12, -110], [-10, -64], [16, -20], [-14, 26], [10, 70], [-12, 116], [14, 160], [0, 195]];
  D.dechirure = (ctx, f, r) => {
    const open = key(f, [[0, 0], [1, 14], [3, 70], [8, 150], [15, 190]]), fall = key(f, [[0, 0], [3, 0], [6, 60], [10, 250], [15, 520]]), rot = key(f, [[0, 0], [3, 0.08], [10, 0.5], [15, 0.9]]);
    const a = key(f, [[0, 1], [9, 1], [14, 0]]);
    fade(ctx, a, () => {
      at(ctx, CX - open, CY + fall, -rot, 1, () => { K.shape(ctx, K.rnd(7), [[-125, -195]].concat(tear).concat([[-125, 195]]), PAPER, 5); K.line(ctx, r, [[-104, -170], [-104, 170]], 2.5, INK, 0.3); [[-70, -90], [-60, 20], [-76, 110]].forEach(q => K.line(ctx, r, [[q[0] - 22, q[1]], [q[0] + 22, q[1] + 4]], 3, INK, 0.5)); });
      at(ctx, CX + open, CY + fall * 0.86, rot * 0.8, 1, () => { K.shape(ctx, K.rnd(7), tear.concat([[125, 195], [125, -195]]), PAPER, 5); K.line(ctx, r, [[104, -170], [104, 170]], 2.5, INK, 0.3); [[66, -110], [74, 0], [60, 96]].forEach(q => K.line(ctx, r, [[q[0] - 22, q[1] + 4], [q[0] + 22, q[1]]], 3, INK, 0.5)); });
    });
    if (f === 0) { K.line(ctx, r, tear.map(q => [CX + q[0], CY + q[1]]), 9, INK, 0.2); star(ctx, r, CX, CT + 30, 1.1, RED); }
    if (f === 1) star(ctx, r, CX, CY, 1.2, CREAM);
    if (f >= 1) [[-0.9, -1.0], [0.8, -1.1], [-0.3, -0.5], [0.4, -0.2], [-1.1, 0.2], [1.0, 0.4], [0.1, 0.7]].forEach((d, i) => { const t = Math.min(f, 5) / 5, late = Math.max(0, f - 5);
      fade(ctx, key(f, [[1, 1], [11, 1], [15, 0]]), () => scrap(ctx, r, CX + d[0] * 150 * t + Math.sin((f + i) * 1.1) * 12, CY + d[1] * 150 * t + late * (16 + (i % 3) * 5), f * 0.5 * (i % 2 ? 1 : -1) + i, 0.8 + (i % 3) * 0.25)); });
  };
  INFO.dechirure = { nom: 'La Déchirure', quoi: 'la carte se déchire de haut en bas, ses deux moitiés tombent' };

  // ---------- 3. L'encre : la carte fond en tache d'encre, coule et laisse une flaque ----------
  D.encre = (ctx, f, r) => {
    const top = key(f, [[0, CT], [2, CT + 20], [8, CB - 40], [10, CB - 6]]), w = key(f, [[0, 125], [4, 132], [8, 150], [10, 170]]);
    if (f <= 10) { const pts = [[CX - w, CB], [CX - w + 8, top + 40], [CX - w * 0.6, top + 6], [CX - w * 0.2, top + (f % 2 ? 14 : 0)], [CX + w * 0.25, top + (f % 2 ? 0 : 12)], [CX + w * 0.65, top + 8], [CX + w - 6, top + 44], [CX + w, CB]]; K.shape(ctx, r, pts, INK, 5);
      if (f >= 1) [[-0.7, 0.3], [-0.2, 0.55], [0.3, 0.25], [0.75, 0.5]].forEach(q => { const x = CX + q[0] * 120, y = top + 30 + (CB - top - 30) * q[1]; K.blob(ctx, r, x, y, 13, 9, '#3a3644', 0); }); }
    if (f === 0) star(ctx, r, CX, CY, 1.4, RED);
    // deux yeux qui restent un instant dans la tache
    if (f >= 2 && f <= 8) [[-44, 0], [44, 0]].forEach(q => K.almond(ctx, r, CX + q[0], Math.max(top + 60, CY - 40 + (f - 2) * 28), 26, key(f, [[2, 15], [6, 12], [8, 3]]), RED, 0, 1, 1));
    // la flaque
    if (f >= 5) { const pw = key(f, [[5, 120], [10, 230], [15, 250]]); fade(ctx, key(f, [[5, 1], [12, 1], [15, 0.25]]), () => { K.blob(ctx, r, CX, CB + 8, pw, 20, INK, 4); K.blob(ctx, r, CX - pw * 0.4, CB + 4, 22, 5, '#3a3644', 0);
      if (f >= 8 && f <= 13) [[-0.5, 0], [0.2, 1], [0.6, 2]].forEach(q => { const b = (f - 8 + q[1] * 2) % 5; K.blob(ctx, r, CX + q[0] * pw, CB - 4 - b * 5, 5 + b * 2, 5 + b * 2, null, 3); }); }); }
    // gouttes projetées
    if (f <= 6) [[-1.0, -0.6], [1.0, -0.7], [-1.2, 0.2], [1.2, 0.1], [-0.5, -1.0], [0.6, -1.0]].forEach((d, i) => fade(ctx, key(f, [[0, 1], [6, 0]]), () => K.blob(ctx, r, CX + d[0] * (130 + f * 22), CY + d[1] * (130 + f * 20) + f * f * 2, 11 - f, 9 - f * 0.8, INK, 0)));
  };
  INFO.encre = { nom: 'L\'Encre', quoi: 'la carte fond en une tache noire où deux yeux s\'attardent, puis coule en flaque' };

  window.deathNames = Object.keys(D);
  window.deathInfo = INFO;
  window.deathSize = [640, 800]; window.deathFrames = 16; window.deathFps = 12;
  window.drawDeath = function (ctx, name, f, seed) { const fn = D[name]; if (!fn) return false; ctx.save(); ctx.lineJoin = 'round'; fn(ctx, f, K.rnd((seed || 31) + (f % 3) * 17)); ctx.restore(); return true; };
})();
