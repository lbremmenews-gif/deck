// hits.js : « les coups des héros ». Quand une carte d'un héros touche un ange, le coup se dessine à l'encre par-dessus la carte de l'ange.
// À charger après cards.js. window.hitNames ; window.drawHit(ctx, nom, image 0..11, graine) ; window.hitInfo.
// Repère : cadre 640 x 800, fond transparent. La carte visée occupe x 195..445, y 275..665 (centre 320 x 470).
// Les héros sont à gauche de l'écran : les coups arrivent par la gauche. 12 images, 15 par seconde, l'impact tombe à l'image 3.
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, BLUE = K.BLUE, YELLOW = K.YELLOW, GREEN = K.GREEN;
  const ASH = '#6f6a72', SHADE = '#23202a', CX = 320, CY = 470, CT = 275, CB = 665;
  const at = (ctx, x, y, rot, k, fn) => { ctx.save(); ctx.translate(x, y); if (rot) ctx.rotate(rot); if (k && k !== 1) ctx.scale(k, k); fn(); ctx.restore(); };
  const fade = (ctx, a, fn) => { if (a <= 0.01) return; ctx.save(); ctx.globalAlpha *= Math.min(1, a); fn(); ctx.restore(); };
  const key = (f, ks) => { if (f <= ks[0][0]) return ks[0][1]; for (let i = 1; i < ks.length; i++) if (f <= ks[i][0]) { const a = ks[i - 1], b = ks[i]; return a[1] + (b[1] - a[1]) * (f - a[0]) / (b[0] - a[0]); } return ks[ks.length - 1][1]; };
  const star = (ctx, r, x, y, k, col) => { const pts = []; for (let i = 0; i < 18; i++) { const a = i / 18 * Math.PI * 2 + 0.2, d = (i % 2 ? 26 : 62 + 22 * r()) * k; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } K.shape(ctx, r, pts, col || YELLOW, 6); K.blob(ctx, r, x, y, 15 * k, 15 * k, CREAM, 0); };
  const dust = (ctx, r, x, y, k, a) => fade(ctx, a, () => [[-1, 0, 1], [1, 0, 1], [-0.5, -0.5, 0.8], [0.6, -0.6, 0.7], [0, -0.25, 0.9]].forEach(q => K.blob(ctx, r, x + q[0] * 100 * k, y + q[1] * 70 * k, 40 * q[2] * k, 30 * q[2] * k, ASH, 4)));
  const splat = (ctx, r, x, y, k, col, n) => { for (let i = 0; i < n; i++) { const an = i / n * Math.PI * 2 + 0.5, d = (60 + 70 * ((i * 53) % 7) / 6) * k; K.blob(ctx, r, x + Math.cos(an) * d, y + Math.sin(an) * d * 0.8, (5 + (i * 3) % 7) * Math.max(0.6, k * 0.7), (4 + (i * 5) % 6) * Math.max(0.6, k * 0.7), col, 3); } };
  const streaks = (ctx, r, x, y, len, n, ang, gap) => at(ctx, x, y, ang, 1, () => { for (let i = 0; i < n; i++) K.line(ctx, r, [[-len * (0.5 + 0.5 * r()), (i - (n - 1) / 2) * (gap || 26)], [0, (i - (n - 1) / 2) * (gap || 26)]], 5, INK, 0.3); });
  const crescent = (ctx, r, x0, y0, x1, y1, w, col) => { const mx = (x0 + x1) / 2, my = (y0 + y1) / 2, L = Math.hypot(x1 - x0, y1 - y0), nx = -(y1 - y0) / L, ny = (x1 - x0) / L; K.shape(ctx, r, [[x0, y0], [mx + nx * w, my + ny * w], [x1, y1], [mx + nx * w * 0.25, my + ny * w * 0.25]], col, 5); };
  const cut = (ctx, r, x0, y0, x1, y1, a) => fade(ctx, a, () => { K.line(ctx, r, [[x0, y0], [x1, y1]], 10, INK, 0.5); K.line(ctx, r, [[x0, y0], [x1, y1]], 4.5, RED, 0.5); });
  const flame = (ctx, r, x, y, k) => { K.shape(ctx, r, [[x - 18 * k, y], [x - 24 * k, y - 30 * k], [x - 8 * k, y - 20 * k], [x, y - 70 * k], [x + 12 * k, y - 26 * k], [x + 24 * k, y - 36 * k], [x + 18 * k, y]], RED, 5); K.shape(ctx, r, [[x - 8 * k, y - 2], [x, y - 34 * k], [x + 8 * k, y - 2]], YELLOW, 0); };
  const ringLine = (ctx, r, x, y, rx, ry, lw, col) => { const p = K.ellipsePts(x, y, rx, ry, 20); p.push(p[0]); K.line(ctx, r, p, lw + 5, INK, 0.6); K.line(ctx, r, p, lw, col, 0.6); };
  const knife = (ctx, r) => { K.shape(ctx, r, [[0, -11], [112, -13], [152, 0], [112, 12], [0, 12]], CREAM, 5); K.line(ctx, r, [[20, -3], [120, -4]], 2.5, INK, 0.2); K.line(ctx, r, [[0, -24], [0, 24]], 9, INK, 0.2); K.shape(ctx, r, [[-62, -9], [0, -9], [0, 9], [-62, 9]], RED, 5); };
  const plume = (ctx, r, x, y, rot, k, col) => at(ctx, x, y, rot, k, () => { K.shape(ctx, r, [[-60, 0], [-44, -12], [10, -12], [36, 0], [10, 11], [-44, 11]], col, 4); K.line(ctx, r, [[-74, 0], [30, 0]], 2.5, INK, 0.2); });

  const H = {}, INFO = {};

  // ---------- Rat ----------
  H.lame = (ctx, f, r) => {
    if (f <= 1) { at(ctx, 60 + f * 70, 230 + f * 40, 0.85, 1, () => knife(ctx, r)); streaks(ctx, r, 40 + f * 60, 210 + f * 36, 90, 3, 0.85, 20); }
    if (f === 2) { crescent(ctx, r, 140, 240, 510, 650, 78, CREAM); streaks(ctx, r, 200, 300, 130, 3, 0.85, 22); }
    if (f === 3) { crescent(ctx, r, 510, 250, 140, 670, -78, CREAM); star(ctx, r, CX, CY, 1.35, RED); }
    if (f === 4) star(ctx, r, CX, CY, 0.95, RED);
    if (f >= 2) cut(ctx, r, 205, 305, 440, 630, key(f, [[2, 1], [7, 1], [11, 0]]));
    if (f >= 3) cut(ctx, r, 440, 315, 205, 640, key(f, [[3, 1], [7, 1], [11, 0]]));
    if (f >= 3 && f <= 9) fade(ctx, key(f, [[3, 1], [7, 1], [9, 0.3]]), () => splat(ctx, r, CX, CY, key(f, [[3, 1.2], [9, 2.8]]), RED, 12));
  };
  INFO.lame = { nom: 'La Lame', quoi: 'deux coups de couteau croisés, très vite, qui laissent une croix rouge' };

  H.lancer = (ctx, f, r) => {
    const x = key(f, [[0, -40], [1, 80], [2, 200], [3, 306], [11, 306]]), y = key(f, [[0, 340], [2, 440], [3, 468], [11, 468]]);
    const rot = f < 3 ? 0.6 + f * 2.2 : [0.16, -0.1, 0.06, -0.03, 0][Math.min(4, f - 3)];
    if (f < 3) streaks(ctx, r, x - 70, y - 10, 120, 3, 0.25, 22);
    fade(ctx, key(f, [[0, 1], [8, 1], [11, 0]]), () => { if (f < 3) at(ctx, x, y, rot, 1, () => { ctx.translate(-46, 0); knife(ctx, r); }); else at(ctx, x - 152 * Math.cos(rot), y - 152 * Math.sin(rot), rot, 1, () => knife(ctx, r)); });
    if (f === 3) { star(ctx, r, x + 6, y, 1.2, YELLOW); }
    if (f === 4) star(ctx, r, x + 6, y, 0.8, YELLOW);
    if (f >= 3 && f <= 8) fade(ctx, key(f, [[3, 1], [8, 0.2]]), () => splat(ctx, r, x, y, key(f, [[3, 1], [8, 2.2]]), RED, 9));
  };
  INFO.lancer = { nom: 'Le Lancer', quoi: 'un couteau arrive en tournoyant, se plante dans la carte et vibre' };

  // ---------- Crapaud ----------
  H.langue = (ctx, f, r) => {
    const tx = key(f, [[0, -60], [2, 150], [3, 330], [4, 344], [6, 210], [8, -80]]), ty = key(f, [[0, 560], [3, 470], [4, 466], [8, 560]]);
    if (f <= 8) { const pts = [[-60, 600], [(tx - 60) / 2, (600 + ty) / 2 + (f === 3 ? -30 : 26)], [tx, ty]]; K.line(ctx, r, pts, 44, INK, 0.6); K.line(ctx, r, pts, 32, RED, 0.6); K.line(ctx, r, pts, 5, '#e98b7d', 0.6);
      K.blob(ctx, r, tx, ty, f === 3 || f === 4 ? 62 : 44, f === 3 || f === 4 ? 50 : 38, RED, 6); K.blob(ctx, r, tx - 12, ty - 12, 12, 8, '#e98b7d', 0); }
    if (f === 3) { star(ctx, r, CX + 20, CY, 1.3, CREAM); ringLine(ctx, r, CX, CY, 150, 120, 6, CREAM); }
    if (f === 4) ringLine(ctx, r, CX, CY, 200, 160, 5, CREAM);
    if (f >= 3 && f <= 9) fade(ctx, key(f, [[3, 1], [9, 0.2]]), () => splat(ctx, r, CX, CY, key(f, [[3, 1.4], [9, 3]]), CREAM, 12));
  };
  INFO.langue = { nom: 'La Langue', quoi: 'la langue du crapaud claque sur la carte comme un fouet et repart' };

  H.epee = (ctx, f, r) => {
    const tx = key(f, [[0, -40], [2, 150], [3, 480], [11, 480]]), ty = key(f, [[0, -160], [2, 110], [3, 676], [11, 676]]);
    if (f === 2) streaks(ctx, r, 130, 90, 170, 4, 1.02, 30);
    if (f === 3) crescent(ctx, r, 150, 150, 500, 680, 110, CREAM);
    if (f >= 3) cut(ctx, r, 200, 290, 452, 652, key(f, [[3, 1], [8, 1], [11, 0]]));
    fade(ctx, key(f, [[0, 1], [6, 1], [9, 0]]), () => at(ctx, tx, ty, 1.02 + (f === 4 ? 0.04 : f === 5 ? -0.03 : 0), 1, () => {
      K.shape(ctx, r, [[-560, -30], [-70, -32], [0, 0], [-70, 32], [-560, 30]], CREAM, 7); K.line(ctx, r, [[-540, 0], [-80, 0]], 4, INK, 0.3);
      K.shape(ctx, r, [[-590, -76], [-560, -76], [-560, 76], [-590, 76]], YELLOW, 6); K.shape(ctx, r, [[-700, -17], [-590, -17], [-590, 17], [-700, 17]], RED, 6); }));
    if (f === 3) { star(ctx, r, 470, 660, 1.3, YELLOW); star(ctx, r, 230, 330, 0.8, RED); }
    if (f === 4) star(ctx, r, 470, 660, 0.9, YELLOW);
    if (f >= 3) dust(ctx, r, CX + 60, CB - 6, key(f, [[3, 0.8], [10, 1.8]]), key(f, [[3, 0.85], [7, 0.6], [11, 0]]));
  };
  INFO.epee = { nom: 'L\'Épée', quoi: 'une épée trop grande fend la carte en biais, de haut en bas' };

  H.choc = (ctx, f, r) => {
    const fy = key(f, [[0, -260], [2, 250], [3, 596], [5, 596], [7, 380], [9, -260]]);
    if (f <= 9) at(ctx, 250, fy, 0, 1, () => { K.shape(ctx, r, [[-56, -640], [60, -640], [70, -30], [-64, -30]], GREEN, 7);
      K.shape(ctx, r, [[-90, -40], [96, -40], [190, 40], [150, 70], [96, 36], [60, 74], [10, 36], [-30, 74], [-70, 36], [-130, 66], [-160, 34]], GREEN, 7); [[-98, 46], [-10, 50], [80, 50], [150, 50]].forEach(q => K.blob(ctx, r, q[0], q[1], 9, 6, YELLOW, 3)); });
    if (f === 3) { star(ctx, r, 150, 650, 1.1, YELLOW); star(ctx, r, 470, 646, 1.1, YELLOW); }
    if (f >= 3) { const R = key(f, [[3, 110], [10, 360]]), a = key(f, [[3, 1], [7, 0.8], [11, 0]]); fade(ctx, a, () => { ringLine(ctx, r, CX, CB - 4, R, R * 0.26, 7, CREAM); if (f >= 5) ringLine(ctx, r, CX, CB - 4, R * 0.6, R * 0.16, 5, CREAM); });
      dust(ctx, r, CX, CB - 8, key(f, [[3, 1], [10, 2.2]]), key(f, [[3, 0.9], [7, 0.6], [11, 0]])); }
    if (f >= 3 && f <= 6) [[200, 240], [320, 200], [440, 236]].forEach(q => K.line(ctx, r, [[q[0], q[1] + (f - 3) * -14], [q[0], q[1] + 44 + (f - 3) * -14]], 5, INK, 0.3));
  };
  INFO.choc = { nom: 'Le Choc', quoi: 'une grosse patte verte s\'abat au pied de la carte, l\'onde la fait sauter' };

  // ---------- Hibou ----------
  H.bec = (ctx, f, r) => {
    const tx = key(f, [[0, 20], [2, 130], [3, 336], [4, 250], [5, 210], [6, 346], [7, 262], [9, 20]]), ty = f <= 4 ? 420 : 512;
    if (f <= 9) at(ctx, tx, ty, f === 3 || f === 6 ? 0.03 : 0, 1, () => { K.shape(ctx, r, [[-300, -84], [0, 0], [-300, 84]], YELLOW, 7); K.line(ctx, r, [[-290, 4], [-30, 2]], 3.5, INK, 0.3); K.blob(ctx, r, -210, -22, 7, 4, INK, 0); });
    if (f === 2 || f === 5) streaks(ctx, r, tx - 20, ty, 120, 3, 0, 26);
    if (f === 3) star(ctx, r, CX + 14, 420, 1.15, RED); if (f === 4) star(ctx, r, CX + 14, 420, 0.7, RED);
    if (f === 6) star(ctx, r, CX + 24, 512, 1.25, RED); if (f === 7) star(ctx, r, CX + 24, 512, 0.8, RED);
    if (f >= 3) fade(ctx, key(f, [[3, 1], [8, 1], [11, 0]]), () => { K.blob(ctx, r, CX + 14, 420, 13, 13, INK, 0); if (f >= 6) K.blob(ctx, r, CX + 24, 512, 13, 13, INK, 0); });
    if (f >= 6) [[-0.9, 0], [-0.3, 1], [0.4, 2]].forEach((q, i) => fade(ctx, key(f, [[6, 1], [11, 0]]), () => plume(ctx, r, CX + 110 + (f - 6) * 26 + i * 20, 360 + i * 90 - (f - 6) * 12, q[0] + (f - 6) * 0.2, 0.9, CREAM)));
  };
  INFO.bec = { nom: 'Le Bec', quoi: 'deux coups de bec secs, l\'un au-dessus de l\'autre, qui trouent la carte' };

  H.lumiere = (ctx, f, r) => {
    if (f <= 2) { ringLine(ctx, r, CX, key(f, [[0, 40], [2, 210]]), 100 - f * 10, 26, 7, YELLOW); fade(ctx, 0.3 + 0.2 * f, () => K.line(ctx, r, [[CX, 0], [CX, CB]], 6, YELLOW, 0.3)); }
    if (f >= 3 && f <= 8) { const w = key(f, [[3, 150], [5, 120], [8, 16]]), a = key(f, [[3, 0.92], [6, 0.7], [8, 0.2]]);
      fade(ctx, a, () => { K.shape(ctx, r, [[CX - w * 0.6, -10], [CX + w * 0.6, -10], [CX + w, CB], [CX - w, CB]], '#fff6d8', 0); K.line(ctx, r, [[CX - w * 0.6, -10], [CX - w, CB]], 6, YELLOW, 0.3); K.line(ctx, r, [[CX + w * 0.6, -10], [CX + w, CB]], 6, YELLOW, 0.3); }); }
    if (f === 3) { star(ctx, r, CX, CB - 30, 1.5, YELLOW); ringLine(ctx, r, CX, CB - 6, 190, 44, 6, YELLOW); }
    if (f === 4) { star(ctx, r, CX, CB - 30, 1.0, YELLOW); ringLine(ctx, r, CX, CB - 6, 250, 58, 5, YELLOW); }
    if (f >= 3 && f <= 9) fade(ctx, key(f, [[3, 1], [9, 0]]), () => { for (let i = 0; i < 9; i++) { const an = Math.PI + Math.PI * (i + 0.5) / 9, d0 = 170 + (f - 3) * 16, d1 = d0 + 60; K.line(ctx, r, [[CX + Math.cos(an) * d0, CB - 20 + Math.sin(an) * d0], [CX + Math.cos(an) * d1, CB - 20 + Math.sin(an) * d1]], 6, YELLOW, 0.3); } });
    if (f >= 5) fade(ctx, key(f, [[5, 1], [11, 0]]), () => [[230, 520], [400, 440], [300, 330], [420, 600], [220, 380]].forEach((q, i) => { const y = q[1] - (f - 5) * (16 + i * 3); K.line(ctx, r, [[q[0] - 14, y], [q[0] + 14, y]], 4.5, YELLOW, 0.2); K.line(ctx, r, [[q[0], y - 14], [q[0], y + 14]], 4.5, YELLOW, 0.2); }));
  };
  INFO.lumiere = { nom: 'La Lumière', quoi: 'une auréole descend, puis une colonne de jour tombe sur la carte' };

  H.ombre = (ctx, f, r) => {
    const marks = [[190, 300, 400, 640], [250, 280, 460, 620], [140, 340, 340, 660]];
    if (f <= 1) fade(ctx, 0.25 + 0.2 * f, () => K.shape(ctx, r, [[80, 180], [300, 140], [560, 420], [520, 700], [260, 720], [70, 480]], SHADE, 0));
    if (f === 2) marks.forEach(m => crescent(ctx, r, m[0] - 40, m[1] - 50, (m[0] + m[2]) / 2, (m[1] + m[3]) / 2, 34, SHADE));
    if (f === 3) { marks.forEach(m => crescent(ctx, r, m[0] - 30, m[1] - 40, m[2] + 30, m[3] + 40, 46, SHADE)); star(ctx, r, CX, CY, 1.3, RED); }
    if (f >= 3) marks.forEach((m, i) => fade(ctx, key(f, [[3, 1], [8, 1], [11, 0]]), () => { K.line(ctx, r, [[m[0], m[1]], [m[2], m[3]]], 16, SHADE, 0.6); K.line(ctx, r, [[m[0] + 8, m[1] + 12], [m[2] - 8, m[3] - 12]], 4, RED, 0.6); }));
    if (f >= 3 && f <= 10) [[0.4, -1], [1.1, 0], [2.0, 1], [-0.5, 2]].forEach((q, i) => fade(ctx, key(f, [[3, 1], [10, 0]]), () => plume(ctx, r, CX + (i - 1.5) * 90 + (f - 3) * (i - 1.5) * 14, 300 + i * 80 + (f - 3) * 20, q[0] + (f - 3) * 0.18 * (i % 2 ? 1 : -1), 1.0, SHADE)));
    if (f >= 3 && f <= 8) fade(ctx, key(f, [[3, 1], [8, 0.2]]), () => splat(ctx, r, CX, CY, key(f, [[3, 1.3], [8, 2.6]]), SHADE, 12));
  };
  INFO.ombre = { nom: 'L\'Ombre', quoi: 'trois griffures noires lacèrent la carte, des plumes sombres s\'envolent' };

  // ---------- Serpent ----------
  H.crocs = (ctx, f, r) => {
    const tip = key(f, [[0, 60], [2, 190], [3, 480], [5, 470], [7, 250], [9, -80]]);
    if (f <= 9) { K.shape(ctx, r, [[150, tip - 520], [490, tip - 520], [500, tip - 300], [470, tip - 270], [170, tip - 270], [140, tip - 300]], BLUE, 7); [[210, tip - 330], [320, tip - 318], [430, tip - 330]].forEach(q => K.blob(ctx, r, q[0], q[1], 12, 12, RED, 4));
      [258, 382].forEach(x => { K.shape(ctx, r, [[x - 30, tip - 280], [x + 30, tip - 280], [x + 18, tip - 110], [x + 4, tip], [x - 10, tip - 110]], CREAM, 6); K.line(ctx, r, [[x - 6, tip - 250], [x - 2, tip - 80]], 3, INK, 0.3); }); }
    if (f === 3) { star(ctx, r, 258, 486, 0.9, GREEN); star(ctx, r, 382, 486, 0.9, GREEN); }
    if (f >= 4) fade(ctx, key(f, [[4, 1], [8, 1], [11, 0]]), () => [258, 382].forEach((x, i) => { K.blob(ctx, r, x, 480, 12, 14, INK, 0); const L = key(f, [[4, 10], [10, 120 + i * 30]]); K.line(ctx, r, [[x, 486], [x + 2, 486 + L]], 9, INK, 0.4); K.line(ctx, r, [[x, 486], [x + 2, 486 + L]], 5, GREEN, 0.4); K.blob(ctx, r, x + 2, 492 + L, 9, 12, GREEN, 4); }));
    if (f >= 3 && f <= 8) fade(ctx, key(f, [[3, 1], [8, 0.2]]), () => splat(ctx, r, CX, 480, key(f, [[3, 1], [8, 2.4]]), GREEN, 10));
  };
  INFO.crocs = { nom: 'Les Crocs', quoi: 'la gueule du serpent tombe d\'en haut, deux crocs percent la carte, le venin coule' };

  H.venin = (ctx, f, r) => {
    if (f <= 2) { const x = key(f, [[0, -40], [2, 220]]), y = key(f, [[0, 380], [1, 330], [2, 400]]); K.blob(ctx, r, x, y, 44, 34, GREEN, 6); K.blob(ctx, r, x - 60, y + 8, 20, 15, GREEN, 5); K.blob(ctx, r, x - 100, y + 18, 11, 8, GREEN, 4); K.blob(ctx, r, x + 10, y - 10, 12, 8, '#9fd3a8', 0); }
    if (f === 3) star(ctx, r, CX, 430, 1.3, GREEN);
    if (f >= 3) fade(ctx, key(f, [[3, 1], [8, 1], [11, 0]]), () => {
      K.shape(ctx, r, [[220, 400], [262, 350], [330, 366], [392, 340], [430, 400], [410, 460], [350, 474], [290, 462], [236, 470]], GREEN, 6); K.blob(ctx, r, 300, 396, 22, 12, '#9fd3a8', 0);
      [[250, 0.9], [318, 1.4], [380, 1.1], [416, 0.6]].forEach((q, i) => { const L = key(f, [[3, 6], [10, 150 * q[1]]]); K.line(ctx, r, [[q[0], 456], [q[0] + 2, 456 + L]], 13, INK, 0.4); K.line(ctx, r, [[q[0], 456], [q[0] + 2, 456 + L]], 8, GREEN, 0.4); K.blob(ctx, r, q[0] + 2, 462 + L, 11, 14, GREEN, 4); }); });
    if (f >= 3 && f <= 8) fade(ctx, key(f, [[3, 1], [8, 0.2]]), () => splat(ctx, r, CX, 420, key(f, [[3, 1.3], [8, 2.8]]), GREEN, 12));
  };
  INFO.venin = { nom: 'Le Venin', quoi: 'un crachat vert s\'écrase sur la carte et dégouline' };

  H.feu = (ctx, f, r) => {
    if (f <= 2) { const x = key(f, [[0, -30], [2, 230]]), y = key(f, [[0, 500], [2, 470]]); streaks(ctx, r, x - 50, y, 150, 4, 0, 24); K.blob(ctx, r, x, y, 54, 48, RED, 6); K.blob(ctx, r, x + 6, y, 30, 26, YELLOW, 0); K.blob(ctx, r, x + 10, y, 12, 10, CREAM, 0); }
    if (f === 3) { star(ctx, r, CX, CY, 1.6, RED); star(ctx, r, CX, CY, 0.9, YELLOW); }
    if (f === 4) star(ctx, r, CX, CY, 1.1, YELLOW);
    if (f >= 3) fade(ctx, key(f, [[3, 1], [8, 1], [11, 0]]), () => [[222, 1.2], [278, 1.9], [330, 2.4], [384, 1.7], [432, 1.1]].forEach((q, i) => flame(ctx, r, q[0], CB + 6, q[1] * (0.7 + 0.3 * ((f + i) % 3 === 0 ? 1.25 : (f + i) % 3 === 1 ? 0.85 : 1.05)) * key(f, [[3, 0.6], [5, 1.5], [10, 1.0]]))));
    if (f >= 4 && f <= 10) fade(ctx, key(f, [[4, 1], [10, 0]]), () => [[250, 420], [360, 360], [410, 470], [290, 300]].forEach((q, i) => K.blob(ctx, r, q[0] + i * 4, q[1] - (f - 4) * (22 + i * 4), 8, 8, i % 2 ? YELLOW : RED, 3)));
  };
  INFO.feu = { nom: 'Le Feu', quoi: 'une boule de feu arrive de la gauche, éclate, et la carte flambe par le bas' };

  // ---------- Pour tous ----------
  H.coup = (ctx, f, r) => {
    if (f <= 2) { streaks(ctx, r, 120 + f * 60, CY, 170, 5, 0, 30); K.blob(ctx, r, 150 + f * 70, CY, 30 + f * 6, 26 + f * 5, INK, 0); }
    if (f === 3) { star(ctx, r, CX, CY, 1.7, CREAM); splat(ctx, r, CX, CY, 1.5, INK, 14); }
    if (f === 4) star(ctx, r, CX, CY, 1.2, CREAM);
    if (f >= 4 && f <= 9) fade(ctx, key(f, [[4, 1], [9, 0.1]]), () => { splat(ctx, r, CX, CY, key(f, [[4, 1.9], [9, 3.2]]), INK, 14); [[210, 330], [440, 360], [420, 600], [220, 590]].forEach(q => K.line(ctx, r, [[CX + (q[0] - CX) * 0.6, CY + (q[1] - CY) * 0.6], [CX + (q[0] - CX) * (1 + (f - 4) * 0.08), CY + (q[1] - CY) * (1 + (f - 4) * 0.08)]], 5, INK, 0.4)); });
  };
  INFO.coup = { nom: 'Le Coup', quoi: 'un coup d\'encre sec : une tache part de la gauche et éclate sur la carte' };

  H.presage = (ctx, f, r) => {
    const open = key(f, [[0, 0.08], [2, 0.5], [3, 1], [8, 1], [11, 0.1]]);
    fade(ctx, key(f, [[0, 0.6], [2, 1], [8, 1], [11, 0]]), () => { ringLine(ctx, r, CX, 150, 70, 16, 6, YELLOW); K.almond(ctx, r, CX, 220, 96, 50 * open + 4, RED, 0, 1, 1); });
    if (f === 3) { for (let i = 0; i < 10; i++) { const an = i / 10 * Math.PI * 2; K.line(ctx, r, [[CX + Math.cos(an) * 120, 220 + Math.sin(an) * 76], [CX + Math.cos(an) * 170, 220 + Math.sin(an) * 110]], 6, RED, 0.3); } }
    if (f >= 3 && f <= 8) fade(ctx, key(f, [[3, 0.9], [8, 0.2]]), () => K.shape(ctx, r, [[CX - 20, 262], [CX + 20, 262], [CX + 70, CB], [CX - 70, CB]], '#f6c9c0', 0));
    if (f >= 4) fade(ctx, key(f, [[4, 1], [8, 1], [11, 0]]), () => { K.almond(ctx, r, CX, CY, 44, 26, RED, 0, 1, 1); ringLine(ctx, r, CX, CY, key(f, [[4, 60], [10, 130]]), key(f, [[4, 40], [10, 90]]), 4, RED); });
  };
  INFO.presage = { nom: 'Le Présage', quoi: 'un œil rouge s\'ouvre au-dessus de la carte et y laisse sa marque' };


  // ---------- L'Assaut général : tous les héros debout ont marqué le même ange ; quatre traits à leurs couleurs claquent ensemble ----------
  const TEAM = [RED, GREEN, '#d49a16', BLUE];   // Rat, Crapaud, Hibou, Serpent (les couleurs des tracés sur le chemin)
  H.assaut = (ctx, f, r) => {
    const src = [[-60, 150], [-90, 380], [-90, 560], [-60, 790]], prog = key(f, [[0, 0.12], [2, 0.78], [3, 1]]);
    if (f <= 3) src.forEach((q, i) => { const x = q[0] + (CX - q[0]) * prog, y = q[1] + (CY - q[1]) * prog; at(ctx, x, y, Math.atan2(CY - q[1], CX - q[0]), 1, () => {
      K.line(ctx, r, [[-290, -8], [-176, -8]], 5, INK, 0.3); K.line(ctx, r, [[-260, 10], [-176, 10]], 5, INK, 0.3);
      K.shape(ctx, r, [[-160, -13], [-24, -16], [30, 0], [-24, 16], [-160, 13]], TEAM[i], 6); }); });
    if (f >= 3) TEAM.forEach((c, i) => fade(ctx, key(f, [[3, 1], [8, 1], [11, 0]]), () => at(ctx, CX, CY, [-0.95, -0.32, 0.32, 0.95][i], 1, () => { K.line(ctx, r, [[-170, 0], [170, 0]], 13, INK, 0.5); K.line(ctx, r, [[-170, 0], [170, 0]], 6.5, c, 0.5); })));
    if (f >= 3 && f <= 5) { const k = f === 3 ? 2.0 : f === 4 ? 1.5 : 1.0; TEAM.forEach((c, i) => star(ctx, r, CX + [-78, 78, -78, 78][i] * k * 0.5, CY + [-92, -92, 92, 92][i] * k * 0.5, k * 0.72, c)); star(ctx, r, CX, CY, k * 0.66, CREAM); }
    if (f >= 4 && f <= 10) fade(ctx, key(f, [[4, 1], [10, 0]]), () => ringLine(ctx, r, CX, CY, 130 + (f - 4) * 34, 160 + (f - 4) * 38, 6, YELLOW));
    if (f >= 4 && f <= 9) splat(ctx, r, CX, CY, key(f, [[4, 1.2], [9, 3.0]]), INK, 14);
    if (f >= 5) dust(ctx, r, CX, CB - 10, key(f, [[5, 1], [11, 2]]), key(f, [[5, 0.8], [11, 0]]));
  };
  INFO.assaut = { nom: 'L\'Assaut général', quoi: 'quatre traits aux couleurs des héros arrivent ensemble et entaillent la carte en étoile' };

  window.hitNames = Object.keys(H);
  window.hitInfo = INFO;
  window.hitSize = [640, 800]; window.hitFrames = 12; window.hitImpact = 3; window.hitFps = 15;
  window.drawHit = function (ctx, name, f, seed) { const fn = H[name]; if (!fn) return false; ctx.save(); ctx.lineJoin = 'round'; fn(ctx, f, K.rnd((seed || 29) + (f % 3) * 17)); ctx.restore(); return true; };
})();
