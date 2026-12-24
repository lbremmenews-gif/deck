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

  // ---------- Chien ---------- (retour de Loïc du 13 décembre : le Chien mordait avec la gueule bleue du Serpent qui tombe d'en haut)
  // Ses couleurs sont celles de sa carte : pelage FLESH, tache bleue autour de l'œil, oreille rouge, collier rouge à pointes jaunes, casquette à hélice.
  const FLESH = K.FLESH, PAD = '#3b3038', TEAL = '#3f8f9a', WATER = '#c3d4e2';
  const CLAWS = [[-60, -78], [-22, -104], [22, -104], [60, -78]];
  // dessous de la patte : coussinet, quatre doigts (aussi l'empreinte laissée sur la carte)
  const pawPads = (ctx, r, col, lw) => { K.shape(ctx, r, [[-44, 20], [-30, -8], [0, -16], [30, -8], [44, 20], [24, 46], [0, 38], [-24, 46]], col, lw); [[-58, -34], [-22, -62], [22, -62], [58, -34]].forEach(q => K.blob(ctx, r, q[0], q[1], 15, 19, col, lw)); };
  const paw = (ctx, r) => {
    K.line(ctx, r, [[0, 50], [-30, 260], [-60, 600]], 118, INK, 0.5); K.line(ctx, r, [[0, 50], [-30, 260], [-60, 600]], 106, FLESH, 0.5);   // l'avant-patte, qui sort par la gauche
    CLAWS.forEach(q => K.shape(ctx, r, [[q[0] - 8, q[1] + 8], [q[0], q[1] - 20], [q[0] + 8, q[1] + 8]], CREAM, 3));
    K.blob(ctx, r, 0, -8, 92, 84, FLESH, 7); pawPads(ctx, r, PAD, 3);
  };
  const tuft = (ctx, r, x, y, rot, a) => fade(ctx, a, () => at(ctx, x, y, rot, 1, () => K.shape(ctx, r, [[-16, 0], [0, -12], [18, -6], [6, 2], [20, 10], [-2, 9]], FLESH, 3)));
  const PX = 285, PY = 430, PR = 1.0, PK = 1.08;   // où la patte s'abat (l'empreinte reste là)
  H.patte = (ctx, f, r) => {
    const px = key(f, [[0, -40], [1, 120], [2, 236], [3, PX], [4, PX + 4], [5, 180], [6, 10], [7, -260]]),
          py = key(f, [[0, 250], [1, 300], [2, 380], [3, PY], [4, PY + 10], [5, 400], [6, 380], [7, 360]]),
          rot = key(f, [[0, 0.45], [2, 0.85], [3, PR], [4, PR + 0.04], [6, 0.7]]), k = key(f, [[0, 0.85], [2, 0.98], [3, PK], [4, PK - 0.03], [6, 0.9]]);
    // ce qui reste sur la carte : l'empreinte à l'encre, et quatre griffures au bout des doigts
    if (f >= 4) fade(ctx, key(f, [[4, 1], [8, 1], [11, 0]]), () => at(ctx, PX, PY, PR, PK, () => {
      const g = key(f, [[4, 16], [6, 44]]);
      CLAWS.forEach(q => { const L = Math.hypot(q[0], q[1]), ux = q[0] / L, uy = q[1] / L, a = 26, b = 26 + g;
        K.line(ctx, r, [[q[0] + ux * a, q[1] + uy * a], [q[0] + ux * b, q[1] + uy * b]], 11, INK, 0.4); K.line(ctx, r, [[q[0] + ux * (a + 3), q[1] + uy * (a + 3)], [q[0] + ux * (b - 3), q[1] + uy * (b - 3)]], 4, RED, 0.4); });
      fade(ctx, 0.88, () => pawPads(ctx, r, INK, 0)); }));
    if (f === 3) star(ctx, r, PX + 30, PY - 10, 1.6, YELLOW);
    if (f === 4) star(ctx, r, PX + 30, PY - 10, 1.0, YELLOW);
    if (f >= 3 && f <= 9) [[-2.3, 0.2], [-1.3, 1.4], [-0.4, 2.6], [0.9, 3.4], [2.2, 4.6]].forEach((q, i) => { const d = 90 + (f - 3) * (30 + i * 4); tuft(ctx, r, PX + 20 + Math.cos(q[0]) * d, PY + Math.sin(q[0]) * d + (f - 3) * (f - 3) * 2.5, q[1] + (f - 3) * 0.5, key(f, [[3, 1], [7, 1], [9, 0]])); });
    if (f <= 6) { if (f <= 2) streaks(ctx, r, px - 120, py + 40, 170, 4, 0.3, 36); at(ctx, px, py, rot, k, () => paw(ctx, r)); }
  };
  INFO.patte = { nom: 'La Patte', quoi: 'la patte du chien s\'abat à plat sur la carte, y laisse son empreinte et quatre coups de griffe' };

  // la tête du chien de profil, tournée vers la droite : charnière de la mâchoire en 0, 0 ; o = ouverture (radians) ; t = l'hélice qui tourne
  const dogHead = (ctx, r, o, t) => {
    K.shape(ctx, r, [[-120, -60], [-30, 20], [-50, 150], [-300, 200], [-330, -10]], FLESH, 7);                     // le cou (court : il ne couvre pas l'ange voisin)
    K.shape(ctx, r, [[-160, -40], [-112, -26], [-124, 160], [-176, 150]], RED, 6);                                // le collier
    [-10, 40, 90, 136].forEach(y => K.shape(ctx, r, [[-166, y - 12], [-198, y], [-168, y + 12]], YELLOW, 3.5));    // ses pointes
    K.blob(ctx, r, -60, -84, 122, 100, FLESH, 7);                                                                 // le crâne
    // dedans de la gueule, puis la mâchoire du bas (dents vers le haut), puis le museau (dents vers le bas, truffe)
    const lo = o * 0.55, up = -o * 0.42, rp = (x, y, a) => [x * Math.cos(a) - y * Math.sin(a), x * Math.sin(a) + y * Math.cos(a)];
    if (o > 0.05) { K.shape(ctx, r, [[-20, -6], rp(200, -4, up), rp(170, 10, lo)], '#5a1f24', 4); at(ctx, 0, 0, lo, 1, () => K.blob(ctx, r, 104, -4, 46, 14, RED, 4)); }
    at(ctx, 0, 0, lo, 1, () => {
      for (let x = 40; x <= 130; x += 22) K.shape(ctx, r, [[x - 8, 2], [x, -14], [x + 8, 2]], CREAM, 2.5);
      K.shape(ctx, r, [[146, 2], [156, -30], [166, 2]], CREAM, 3);                                                 // le croc du bas
      K.shape(ctx, r, [[-24, -4], [150, 0], [180, 12], [166, 42], [20, 52], [-30, 32]], FLESH, 6);
    });
    at(ctx, 0, 0, up, 1, () => {
      for (let x = 34; x <= 150; x += 22) K.shape(ctx, r, [[x - 8, -6], [x, 10], [x + 8, -6]], CREAM, 2.5);
      K.shape(ctx, r, [[166, -6], [176, 30], [186, -6]], CREAM, 3);                                                // le croc du haut
      K.shape(ctx, r, [[-50, -70], [140, -76], [204, -62], [222, -30], [206, -6], [-30, -4]], FLESH, 7);
      K.blob(ctx, r, 150, -30, 52, 22, CREAM, 0);                                                                  // le museau clair
      [[140, -26], [158, -18], [176, -28]].forEach(q => K.blob(ctx, r, q[0], q[1], 2.8, 2.8, INK, 0));
      K.blob(ctx, r, 212, -54, 22, 18, INK, 0); K.blob(ctx, r, 206, -60, 6, 4, CREAM, 0);                         // la truffe
    });
    // l'œil dans sa tache bleue, le sourcil fâché ; l'oreille rouge qui pend
    K.blob(ctx, r, 4, -116, 36, 32, BLUE, 4); K.blob(ctx, r, 8, -116, 16, 18, CREAM, 3); K.blob(ctx, r, 14, -114, 7, 9, INK, 0);
    K.line(ctx, r, [[-26, -148], [34, -132]], 6, INK, 0.3);
    K.shape(ctx, r, [[-70, -170], [-140, -160], [-180, -64], [-158, -4], [-118, -26], [-98, -110]], RED, 6);
    // la casquette à hélice : calotte à quartiers, visière vers l'avant, hélice qui tourne
    const cx = -66, cy = -172, dome = (a0, a1) => { const p = []; for (let k = 0; k <= 8; k++) { const a = a0 + (a1 - a0) * k / 8; p.push([cx - Math.cos(a) * 84, cy - Math.sin(a) * 74]); } return p; }, q = Math.PI / 4;
    [[0, q, RED], [q, 2 * q, YELLOW], [2 * q, 3 * q, BLUE], [3 * q, 4 * q, RED]].forEach(w => K.shape(ctx, r, dome(w[0], w[1]).concat([[cx, cy]]), w[2], 5));
    K.line(ctx, r, dome(0, Math.PI), 6, INK, 0.4);
    K.shape(ctx, r, [[cx + 40, cy - 6], [cx + 150, cy + 2], [cx + 140, cy + 22], [cx + 40, cy + 16]], BLUE, 5);
    K.line(ctx, r, [[cx, cy - 74], [cx, cy - 100]], 6, INK, 0.3);
    const sp = Math.cos(t), w = 20 + 44 * Math.abs(sp);
    at(ctx, cx, cy - 102, 0.12 * sp, 1, () => { K.blob(ctx, r, -w * 0.55, 0, w * 0.55, 11, YELLOW, 5); K.blob(ctx, r, w * 0.55, 0, w * 0.55, 11, RED, 5); });
    K.blob(ctx, r, cx, cy - 102, 9, 9, CREAM, 4);
  };
  const BITE = [[262, 461, 0], [282, 460, 0], [302, 459, 0], [322, 459, 0], [342, 460, 0], [366, 461, 1], [266, 487, 0], [286, 488, 0], [306, 488, 0], [326, 487, 0], [352, 486, 1]];
  const HK = 0.74;   // la tête à 74 % : en jeu, à 100 %, elle couvrait les anges voisins (captures du PC, 13 déc.)
  H.morsure = (ctx, f, r) => {
    const hx = key(f, [[0, -60], [1, 70], [2, 170], [3, 236], [4, 232], [5, 242], [6, 234], [7, 190], [8, 40], [9, -220]]),
          o = key(f, [[0, 0.5], [1, 0.8], [2, 1.0], [3, 0], [6, 0.02], [7, 0.6], [8, 0.4], [9, 0.3]]),
          rot = f === 4 ? -0.07 : f === 5 ? 0.07 : f === 6 ? -0.04 : 0, hy = 474 + (f === 4 ? -6 : f === 5 ? 6 : 0);
    // les trous des dents, quand il lâche ; la bave qui tombe
    if (f >= 7) fade(ctx, key(f, [[7, 1], [9, 1], [11, 0]]), () => BITE.forEach(q => { K.blob(ctx, r, q[0], q[1], q[2] ? 10 : 7, q[2] ? 13 : 9, INK, 0); if (q[2]) { K.line(ctx, r, [[q[0], q[1] + 6], [q[0] + 1, q[1] + 6 + key(f, [[7, 8], [11, 40]])]], 6, INK, 0.3); K.line(ctx, r, [[q[0], q[1] + 6], [q[0] + 1, q[1] + 4 + key(f, [[7, 8], [11, 40]])]], 3, RED, 0.3); } }));
    if (f === 3) { star(ctx, r, 386, 474, 1.3, YELLOW); star(ctx, r, 262, 474, 0.6, YELLOW); }
    if (f >= 4 && f <= 6) [[208, 300, -0.5], [430, 290, 0.5], [214, 650, 0.5], [436, 660, -0.5]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => { K.line(ctx, r, [[-22, -8], [22, -8]], 5, INK, 0.3); K.line(ctx, r, [[-14, 8], [14, 8]], 5, INK, 0.3); }));
    if (f >= 4 && f <= 10) fade(ctx, key(f, [[4, 1], [10, 0]]), () => [[330, 0], [296, 1]].forEach((q, i) => { const y = 512 + (f - 4) * (26 + i * 8); K.line(ctx, r, [[q[0], 500], [q[0] + 2, y - 10]], 5, WATER, 0.3); K.blob(ctx, r, q[0] + 2, y, 8, 11, WATER, 3); }));
    if (f <= 8) { if (f <= 2) streaks(ctx, r, hx - 140, hy - 40, 200, 4, 0, 40); at(ctx, hx, hy, rot, HK, () => dogHead(ctx, r, o, f * 1.7)); }
  };
  INFO.morsure = { nom: 'La Morsure', quoi: 'la tête du chien arrive de la gauche, gueule ouverte, mord la carte, la secoue et la lâche : il reste les trous des dents' };

  // ---------- Poisson ---------- (il frappait avec la grosse patte verte du Crapaud)
  // Ses couleurs sont celles de sa carte : corps rouge, queue et nageoires jaunes, eau du bocal ; le bleu canard de son cadre pour la vague.
  const drop = (ctx, r, x, y, k) => K.shape(ctx, r, [[x, y - 14 * k], [x + 9 * k, y + 2 * k], [x + 6 * k, y + 10 * k], [x - 6 * k, y + 10 * k], [x - 9 * k, y + 2 * k]], WATER, 3);
  const bubble = (ctx, r, x, y, R, a) => fade(ctx, a === undefined ? 1 : a, () => { fade(ctx, 0.45, () => K.blob(ctx, r, x, y, R, R, WATER, 0)); ringLine(ctx, r, x, y, R, R, Math.max(2, R * 0.05), CREAM);
    K.line(ctx, r, K.ellipsePts(x, y, R * 0.66, R * 0.66, 8, Math.PI * 1.08, Math.PI * 1.42), Math.max(3, R * 0.1), CREAM, 0.3); K.blob(ctx, r, x + R * 0.36, y - R * 0.4, R * 0.09, R * 0.09, CREAM, 0); });
  const fishTail = (ctx, r) => {
    K.shape(ctx, r, [[-220, -86], [-160, -146], [-90, -134], [-80, -76]], YELLOW, 6);                                     // la nageoire du dos
    K.shape(ctx, r, [[-300, -92], [-40, -72], [22, -34], [32, 0], [22, 34], [-40, 72], [-300, 92]], RED, 7);              // le bout du corps
    [-210, -150, -90].forEach(x => K.line(ctx, r, [[x, -46], [x + 16, 0], [x, 46]], 3, INK, 0.3));
    K.shape(ctx, r, [[10, 0], [120, -150], [270, -176], [206, -70], [236, 0], [206, 70], [270, 176], [120, 150]], YELLOW, 7);   // la queue
    [[226, -146], [200, -62], [200, 62], [226, 146]].forEach(q => K.line(ctx, r, [[36, 0], q], 3, INK, 0.4));
  };
  const TX = 96, TY = 470, TK = 1.08;   // où la queue s'abat
  H.nageoire = (ctx, f, r) => {
    const rot = key(f, [[0, -1.4], [1, -1.0], [2, -0.5], [3, 0], [4, 0.05], [5, -0.3], [6, -0.85], [7, -1.3]]),
          px = key(f, [[0, -40], [3, TX], [4, TX + 4], [6, -70], [7, -220]]), py = key(f, [[0, 390], [3, TY], [5, 440], [7, 400]]);
    // la trace mouillée de la queue, qui coule
    if (f >= 4) fade(ctx, key(f, [[4, 0.55], [8, 0.55], [11, 0]]), () => at(ctx, TX, TY, 0, TK, () => K.shape(ctx, r, [[60, 0], [120, -150], [270, -176], [206, -70], [236, 0], [206, 70], [270, 176], [120, 150]], WATER, 0)));
    if (f >= 4) fade(ctx, key(f, [[4, 1], [8, 1], [11, 0]]), () => [[250, 1.0], [300, 1.5], [350, 0.8], [400, 1.2]].forEach(q => { const L = key(f, [[4, 6], [10, 110 * q[1]]]); K.line(ctx, r, [[q[0], 560], [q[0] + 2, 560 + L]], 10, INK, 0.4); K.line(ctx, r, [[q[0], 560], [q[0] + 2, 560 + L]], 6, WATER, 0.4); drop(ctx, r, q[0] + 2, 572 + L, 0.9); }));
    if (f === 3) { star(ctx, r, 396, 470, 1.6, WATER); star(ctx, r, 396, 470, 0.8, CREAM); }
    if (f >= 3 && f <= 9) fade(ctx, key(f, [[3, 1], [7, 1], [9, 0]]), () => [-2.6, -2.0, -1.5, -1.0, -0.5, 0.1, 0.6, -2.9, -0.2, -1.7].forEach((an, i) => { const d = 120 + (f - 3) * (34 + (i % 4) * 9); drop(ctx, r, 330 + Math.cos(an) * d, 470 + Math.sin(an) * d * 0.9 + (f - 3) * (f - 3) * 7, 1.0 + (i % 3) * 0.25); }));
    if (f >= 5) [[260, 0], [360, 1], [310, 2]].forEach((q, i) => { const y = 600 - (f - 5 - i * 0.6) * 60; if (f - 5 >= i * 0.6 && y > 300) bubble(ctx, r, q[0] + Math.sin(f + i) * 8, y, 10 + i * 4, key(f, [[5, 1], [11, 0.3]])); });
    if (f <= 6) { if (f <= 2) streaks(ctx, r, px - 60, py - 160, 160, 3, -0.9 + f * 0.4, 34); at(ctx, px, py, rot, TK, () => fishTail(ctx, r)); }
  };
  INFO.nageoire = { nom: 'La Nageoire', quoi: 'la queue jaune du poisson gifle la carte à plat ; l\'eau gicle, la trace mouillée coule' };

  H.bulle = (ctx, f, r) => {
    if (f <= 2) { const x = key(f, [[0, 40], [1, 150], [2, 262]]), y = key(f, [[0, 520], [1, 462], [2, 478]]), R = key(f, [[0, 42], [1, 64], [2, 90]]);
      [[1, 16], [2, 10], [3, 7]].forEach(q => bubble(ctx, r, x - R - q[0] * 34, y + 18 * Math.sin(q[0] + f), q[1]));
      at(ctx, x, y, 0, 1, () => { ctx.scale(1 + 0.06 * Math.sin(f * 2.1), 1 - 0.06 * Math.sin(f * 2.1)); bubble(ctx, r, 0, 0, R); }); }
    if (f === 3) { star(ctx, r, CX, CY, 1.8, WATER); bubble(ctx, r, CX, CY, 70, 0.8); }
    if (f >= 3 && f <= 5) for (let i = 0; i < 12; i++) { const a = i / 12 * Math.PI * 2 + 0.1, d0 = 104 + (f - 3) * 40; K.line(ctx, r, [[CX + Math.cos(a) * d0, CY + Math.sin(a) * d0], [CX + Math.cos(a) * (d0 + 34), CY + Math.sin(a) * (d0 + 34)]], 5, INK, 0.3); }
    if (f >= 4 && f <= 8) fade(ctx, key(f, [[4, 1], [8, 0]]), () => { for (let i = 0; i < 7; i++) { const a = i / 7 * Math.PI * 2 + 0.4, d = 110 + (f - 4) * 44, s = 0.5; K.line(ctx, r, K.ellipsePts(CX, CY, d, d, 4, a - s / 2, a + s / 2), 9, INK, 0.3); K.line(ctx, r, K.ellipsePts(CX, CY, d, d, 4, a - s / 2, a + s / 2), 4, CREAM, 0.3); } splat(ctx, r, CX, CY, key(f, [[4, 1.4], [8, 2.6]]), WATER, 12); });
    if (f >= 4 && f <= 11) [[250, 640, 0], [390, 650, 1], [320, 660, 2], [280, 620, 3]].forEach((q, i) => { const g = f - 4 - i; if (g < 0) return; const y = q[1] - g * 64; if (g >= 4 || y < CT + 20) { if (g === 4) star(ctx, r, q[0], y + 64, 0.25, CREAM); return; } bubble(ctx, r, q[0] + Math.sin(g * 1.7 + i) * 10, y, 11 + (i % 2) * 6); });
  };
  INFO.bulle = { nom: 'La Bulle', quoi: 'une bulle arrive de la gauche en tremblant, grossit et éclate sur la carte ; des petites bulles remontent et crèvent' };

  // une vague qui roule vers la droite : x = sa crête, h = sa hauteur au-dessus du bas
  const wave = (ctx, r, x, h, base) => {
    K.shape(ctx, r, [[x - 560, base], [x - 560, base - h * 0.34], [x - 320, base - h * 0.52], [x - 150, base - h * 0.84], [x - 40, base - h], [x + 56, base - h * 0.96], [x + 100, base - h * 0.8], [x + 74, base - h * 0.66], [x + 30, base - h * 0.74], [x - 4, base - h * 0.56], [x + 34, base - h * 0.28], [x + 70, base]], TEAL, 7);
    K.shape(ctx, r, [[x - 120, base - h * 0.78], [x - 30, base - h * 0.9], [x + 30, base - h * 0.74], [x - 4, base - h * 0.56], [x + 20, base - h * 0.3], [x - 60, base - h * 0.4]], WATER, 0);
    [0.25, 0.45].forEach(t => K.line(ctx, r, [[x - 500, base - h * t], [x - 300, base - h * (t + 0.12)], [x - 140, base - h * (t + 0.28)]], 3, INK, 1.5));
    [[-150, 0.86, 22], [-90, 0.95, 26], [-30, 1.01, 28], [36, 0.98, 24], [86, 0.84, 20], [80, 0.7, 14]].forEach(q => K.blob(ctx, r, x + q[0], base - h * q[1], q[2], q[2] * 0.8, CREAM, 4));
  };
  H.vague = (ctx, f, r) => {
    const base = CB + 70;
    if (f <= 2) wave(ctx, r, key(f, [[0, 40], [1, 160], [2, 262]]), key(f, [[0, 300], [1, 390], [2, 450]]), base);
    if (f === 3) { wave(ctx, r, 330, 280, base); star(ctx, r, 330, 360, 1.9, WATER); star(ctx, r, 330, 360, 1.0, CREAM); }
    if (f >= 3 && f <= 8) fade(ctx, key(f, [[3, 1], [6, 1], [8, 0]]), () => [[-2.7, 1], [-2.2, 1.2], [-1.8, 0.9], [-1.3, 1.3], [-0.8, 1.0], [-0.4, 1.2], [-2.0, 0.8], [-1.0, 0.8]].forEach((q, i) => { const d = 140 + (f - 3) * 46 * q[1]; drop(ctx, r, 330 + Math.cos(q[0]) * d, 360 + Math.sin(q[0]) * d + (f - 3) * (f - 3) * 9, 1.1 + (i % 3) * 0.2); }));
    if (f >= 4) fade(ctx, key(f, [[4, 1], [8, 1], [11, 0]]), () => {
      // l'eau retombe en filets qui ondulent, l'écume glisse sur la carte, puis la flaque se retire
      const lv = key(f, [[4, 150], [6, 110], [9, 60], [11, 40]]), env = x => Math.max(0, Math.sin(Math.PI * (x - 120) / 400));
      fade(ctx, 0.85, () => { for (let i = 0; i < 5; i++) { const x = 228 + i * 46, top = key(f, [[4, CT + 10], [7, CT + 120], [10, CB - 160]]) + ((i * 37) % 5) * 14, bot = CB - lv * env(x) + 10;
        if (bot - top < 30) continue; const pts = [[x, top], [x + 7 * Math.sin(f + i), (top * 2 + bot) / 3], [x - 6 * Math.sin(f + i), (top + bot * 2) / 3], [x + 2, bot]];
        K.line(ctx, r, pts, 13, INK, 1.5); K.line(ctx, r, pts, 8, WATER, 1.5); K.blob(ctx, r, x, top, 7, 6, WATER, 3); } });
      const pool = [[110, CB + 36]]; for (let k = 0; k <= 16; k++) { const x = 120 + k * 25; pool.push([x, CB - lv * env(x) + 6 * Math.sin(k * 1.3 + f)]); } pool.push([530, CB + 36]);
      K.shape(ctx, r, pool, TEAL, 6); K.line(ctx, r, pool.slice(3, 15).map(q => [q[0], q[1] + 22 + lv * 0.15]), 3, WATER, 1.5);
      [[170, 0.6], [230, 0.9], [300, 1], [370, 0.9], [440, 0.6]].forEach((q, i) => K.blob(ctx, r, q[0], CB - lv * env(q[0]) - 4 + (i % 2) * 6, 22 * q[1], 13 * q[1], CREAM, 4));
      if (f <= 8) [[250, 330], [330, 300], [400, 350], [290, 390], [370, 420]].forEach((q, i) => K.blob(ctx, r, q[0], q[1] + (f - 4) * 34, 16 - i * 1.5, 11 - i, CREAM, 3)); });
  };
  INFO.vague = { nom: 'La Vague', quoi: 'une vague roule depuis la gauche, se brise sur la carte en gerbe d\'écume, puis l\'eau retombe et se retire' };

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


  // ---------- L'Enlèvement (les cinq cartes OVNI) : retour des bêta-testeurs de la bêta 9, « les cartes aliens n'ont pas d'animations » ----------
  const ACID = '#a9d64b', TIN = '#c9c4b4', GLOW = '#e9f7b8';
  // la soucoupe : le dôme et son petit pilote, la coque, trois hublots
  const saucer = (ctx, r, x, y, rot, k, lit) => at(ctx, x, y, rot, k, () => {
    K.shape(ctx, r, [[-46, -10], [-40, -44], [-16, -62], [16, -62], [40, -44], [46, -10]], CREAM, 5);
    K.blob(ctx, r, 0, -30, 17, 20, GREEN, 4); K.blob(ctx, r, -6, -32, 4, 7, INK, 0); K.blob(ctx, r, 7, -32, 4, 7, INK, 0);
    K.shape(ctx, r, [[-112, 4], [-60, -18], [60, -18], [112, 4], [58, 26], [-58, 26]], TIN, 6);
    [[-62, 4], [0, 8], [62, 4]].forEach((q, i) => K.blob(ctx, r, q[0], q[1], 9, 8, (lit + i) % 2 ? YELLOW : RED, 3)); });
  // un anneau couché, plein ou en pointillé
  const hoop = (ctx, r, x, y, rx, ry, a) => fade(ctx, a, () => ringLine(ctx, r, x, y, rx, ry, 5, ACID));

  H.rayon = (ctx, f, r) => {
    const sx = key(f, [[0, -80], [1, 60], [2, 104], [3, 84], [4, 90], [7, 96], [9, 40], [11, -160]]), sy = key(f, [[0, 60], [2, 190], [3, 178], [7, 186], [11, 30]]), ang = Math.atan2(CY - 206, CX - 104);
    const beam = (w, col, len) => at(ctx, sx + 14, sy + 30, ang, 1, () => K.shape(ctx, r, [[0, -w * 0.45], [len, -w], [len, w], [0, w * 0.45]], col, 0));
    if (f === 2) { fade(ctx, 0.75, () => K.line(ctx, r, [[sx + 14, sy + 30], [CX, CY]], 4, ACID, 0.3)); K.blob(ctx, r, sx + 18, sy + 34, 17, 17, GLOW, 4); }
    if (f >= 3 && f <= 6) { const w = [34, 26, 15, 6][f - 3]; beam(w + 8, INK, 640); beam(w, ACID, 640); beam(w * 0.45, GLOW, 640); }
    // le trou net, de part en part, et son bord brûlé
    if (f >= 3) fade(ctx, key(f, [[3, 1], [8, 1], [11, 0]]), () => { K.blob(ctx, r, CX, CY, 50, 46, ACID, 6); K.blob(ctx, r, CX, CY, 32, 29, INK, 0);
      if (f >= 5) [[-0.7, 34], [0.2, 46], [1.1, 38], [2.2, 44], [3.3, 36], [4.3, 42]].forEach(q => K.line(ctx, r, [[CX + Math.cos(q[0]) * 50, CY + Math.sin(q[0]) * 46], [CX + Math.cos(q[0]) * (50 + q[1]), CY + Math.sin(q[0]) * (46 + q[1])]], 5, INK, 0.7)); });
    if (f === 3) { star(ctx, r, CX, CY, 1.5, ACID); star(ctx, r, CX + 122, CY + 138, 0.9, YELLOW); }
    if (f === 4) star(ctx, r, CX, CY, 1.0, ACID);
    if (f >= 3 && f <= 8) fade(ctx, key(f, [[3, 1], [8, 0.2]]), () => splat(ctx, r, CX + 40, CY + 40, key(f, [[3, 1.2], [8, 2.7]]), ACID, 11));
    if (f >= 5) fade(ctx, key(f, [[5, 0.8], [11, 0]]), () => [[-14, 0], [16, 24], [0, 52]].forEach((q, i) => K.blob(ctx, r, CX + q[0] + Math.sin(f + i) * 8, CY - 40 - q[1] - (f - 5) * 20, 20 + (f - 5) * 2, 15 + (f - 5) * 2, ASH, 4)));
    saucer(ctx, r, sx, sy, f === 3 ? -0.12 : 0.16, 0.86, f);
  };
  INFO.rayon = { nom: 'Le Rayon laser', quoi: 'une petite soucoupe pique du coin, vise, et perce la carte de part en part ; le trou fume' };

  H.tracteur = (ctx, f, r) => {
    const sx = key(f, [[0, -120], [1, 150], [2, 300], [3, CX], [8, CX], [11, 700]]), sy = key(f, [[0, 40], [2, 120], [3, 128], [8, 118], [11, 10]]);
    const w = key(f, [[2, 60], [3, 196], [7, 180], [9, 60]]), a = key(f, [[2, 0.5], [3, 0.8], [7, 0.65], [9, 0]]);
    if (f >= 2 && f <= 9) { const bot = f === 2 ? 420 : CB + 34;
      fade(ctx, a * 0.7, () => K.shape(ctx, r, [[sx - 40, sy + 24], [sx + 40, sy + 24], [sx + w, bot], [sx - w, bot]], ACID, 0));
      fade(ctx, a, () => { K.shape(ctx, r, [[sx - 16, sy + 24], [sx + 16, sy + 24], [sx + w * 0.4, bot], [sx - w * 0.4, bot]], GLOW, 0);
        K.line(ctx, r, [[sx - 40, sy + 24], [sx - w, bot]], 5, INK, 0.5); K.line(ctx, r, [[sx + 40, sy + 24], [sx + w, bot]], 5, INK, 0.5); }); }
    // les anneaux montent : c'est lui qu'on aspire
    if (f >= 3 && f <= 9) for (let i = 0; i < 4; i++) { const t = ((f - 3) * 0.2 + i * 0.25) % 1, y = CB + 20 - t * 470; hoop(ctx, r, CX, y, 178 - t * 118, 30 - t * 16, key(f, [[3, 1], [7, 1], [9, 0.2]])); }
    // ce qui traîne au sol s'envole avec
    if (f >= 3 && f <= 10) fade(ctx, key(f, [[3, 1], [8, 1], [10, 0]]), () => [[-120, 0.9], [-60, 1.3], [10, 1.0], [70, 1.5], [128, 0.8]].forEach((q, i) => at(ctx, CX + q[0] * (1 - (f - 3) * 0.07), CB + 10 - (f - 3) * 46 * q[1], f * 0.5 + i, 1, () => K.shape(ctx, r, [[-13, -7], [4, -12], [14, 2], [2, 12], [-11, 8]], i % 2 ? CREAM : ASH, 4))));
    if (f === 3) { star(ctx, r, CX - 128, CB, 0.8, YELLOW); star(ctx, r, CX + 128, CB, 0.8, YELLOW); }
    if (f >= 3 && f <= 8) [215, 425].forEach(x => K.line(ctx, r, [[x, 560 - (f - 3) * 34], [x, 610 - (f - 3) * 34]], 5, INK, 0.3));
    saucer(ctx, r, sx, sy, f <= 2 ? 0.14 : f >= 9 ? -0.16 : 0.03 * (f % 2 ? 1 : -1), 1.12, f);
  };
  INFO.tracteur = { nom: 'Le Rayon tracteur', quoi: 'la soucoupe s\'arrête au-dessus de la carte, ouvre son cône de lumière, et des anneaux la tirent vers le haut' };

  H.signal = (ctx, f, r) => {
    // des ondes arrivent de la gauche, puis un cercle de culture se grave dans la carte
    if (f <= 4) for (let i = 0; i < 3; i++) { const R = 70 + i * 74 + f * 62; fade(ctx, key(f, [[0, 0.7], [3, 1], [4, 0.4]]), () => { const p = K.ellipsePts(20, 200, R, R, 10, 0.02, 1.25); K.line(ctx, r, p, 13, INK, 0.5); K.line(ctx, r, p, 7, ACID, 0.5); }); }
    if (f <= 5) fade(ctx, key(f, [[0, 1], [4, 1], [5, 0.3]]), () => at(ctx, 34, 196, 0.62, 1, () => { K.shape(ctx, r, [[-6, -66], [26, -46], [38, 0], [26, 46], [-6, 66], [6, 0]], TIN, 6); K.line(ctx, r, [[14, 0], [66, 0]], 6, INK, 0.3); K.blob(ctx, r, 68, 0, 11, 11, RED, 4); }));
    if (f >= 3) { const g = key(f, [[3, 1.25], [4, 0.94], [5, 1]]); fade(ctx, key(f, [[3, 1], [8, 1], [11, 0]]), () => at(ctx, CX, CY, (f - 3) * 0.05, g, () => {
      const ring = (x, y, R, lw) => ringLine(ctx, r, x, y, R, R, lw, ACID);
      ring(0, 0, 58, 9); K.blob(ctx, r, 0, 0, 24, 24, ACID, 5);
      const n = f === 3 ? 3 : 6; for (let i = 0; i < n; i++) { const an = i / 6 * Math.PI * 2 * (n === 3 ? 2 : 1) - Math.PI / 2, c = Math.cos(an), s = Math.sin(an); K.line(ctx, r, [[c * 64, s * 64], [c * 100, s * 100]], 13, INK, 0.3); K.line(ctx, r, [[c * 64, s * 64], [c * 100, s * 100]], 7, ACID, 0.3); K.blob(ctx, r, c * 116, s * 116, i % 2 ? 13 : 20, i % 2 ? 13 : 20, i % 2 ? YELLOW : ACID, 5); }
      if (f >= 4) ring(0, 0, 146, 6); })); }
    if (f === 3) star(ctx, r, CX, CY, 1.1, YELLOW);
    if (f >= 5) [0, 1].forEach(i => { const R = 160 + (f - 5 - i * 2) * 26; if (f - 5 >= i * 2) fade(ctx, key(f, [[5, 0.9], [11, 0]]), () => ringLine(ctx, r, CX, CY, R, R, 4, ACID)); });
  };
  INFO.signal = { nom: 'Le Signal', quoi: 'une antenne lance ses ondes, un cercle de culture se grave sur la carte et bat' };

  H.sonde = (ctx, f, r) => {
    const tx = key(f, [[0, 40], [1, 130], [2, 214], [3, 306], [4, 296], [8, 300], [11, 20]]), ty = key(f, [[0, 60], [2, 300], [3, 424], [4, 412], [8, 416], [11, -60]]);
    // le bras à soufflet, qui vient du coin
    const n = 7, ax = -60, ay = -40; for (let i = 0; i < n; i++) { const t = (i + 0.5) / n, x = ax + (tx - 40 - ax) * t, y = ay + (ty - 60 - ay) * t + Math.sin(t * Math.PI) * 60; K.blob(ctx, r, x, y, 25, 25, i % 2 ? TIN : ASH, 5); }
    // la lecture : une ligne verte descend sur la carte
    if (f >= 4 && f <= 9) { const y = key(f, [[4, CT + 10], [8, CB - 10], [9, CB - 10]]), a = key(f, [[4, 0.9], [8, 0.9], [9, 0.3]]);
      fade(ctx, a * 0.4, () => K.shape(ctx, r, [[tx + 18, ty + 22], [CX + 122, y], [CX - 122, y]], ACID, 0)); fade(ctx, a, () => { K.line(ctx, r, [[CX - 126, y], [CX + 126, y]], 12, INK, 0.3); K.line(ctx, r, [[CX - 126, y], [CX + 126, y]], 6, ACID, 0.3); }); }
    at(ctx, tx, ty, 0.8, 1, () => { K.shape(ctx, r, [[-92, -34], [-30, -40], [4, -26], [4, 26], [-30, 40], [-92, 34]], TIN, 6); K.line(ctx, r, [[-66, -34], [-66, 34]], 4, INK, 0.3);
      K.blob(ctx, r, 6, 0, 27, 27, CREAM, 5); K.blob(ctx, r, 10, 0, 16, 16, f >= 3 && f <= 9 ? ACID : RED, 4); K.blob(ctx, r, 12, 0, 6, 6, INK, 0); });
    if (f === 3) star(ctx, r, tx + 22, ty + 22, 1.2, YELLOW);
    if (f >= 3 && f <= 6) fade(ctx, key(f, [[3, 1], [6, 0.3]]), () => splat(ctx, r, tx + 20, ty + 20, key(f, [[3, 1], [6, 1.9]]), ACID, 9));
    // elle a lu : trois petites fiches s'échappent, une pour chaque carte révélée
    if (f >= 5) [[-60, -0.3], [10, 0.1], [84, 0.35]].forEach((q, i) => { const g = f - 5 - i * 0.7; if (g >= 0) fade(ctx, key(f, [[5, 1], [8, 1], [11, 0]]), () => at(ctx, CX + 40 + q[0], 520 - g * 34, q[1] + g * 0.05, 1, () => { K.shape(ctx, r, [[-20, -27], [20, -27], [20, 27], [-20, 27]], CREAM, 5); K.line(ctx, r, [[-10, -10], [10, -10]], 4, INK, 0.3); K.line(ctx, r, [[-10, 3], [6, 3]], 4, ACID, 0.3); })); });
  };
  INFO.sonde = { nom: 'La Sonde', quoi: 'un bras à soufflet pointe son œil sur la carte, une ligne verte la lit de haut en bas, des fiches s\'en échappent' };

  H.implant = (ctx, f, r) => {
    const y = key(f, [[0, 120], [1, 230], [2, 360], [3, 470], [11, 470]]), k = f <= 2 ? 1.5 - f * 0.18 : f === 3 ? 1.12 : 1, legs = f <= 2 ? 0.35 : 1;
    if (f <= 2) K.line(ctx, r, [[CX, y - 150], [CX, y - 60]], 5, INK, 0.3), K.line(ctx, r, [[CX - 34, y - 130], [CX - 34, y - 64]], 5, INK, 0.3), K.line(ctx, r, [[CX + 34, y - 130], [CX + 34, y - 64]], 5, INK, 0.3);
    // les fils courent sous la peau
    if (f >= 4) fade(ctx, key(f, [[4, 1], [8, 1], [11, 0]]), () => { const L = key(f, [[4, 0.25], [7, 1]]);
      [[[-46, -20], [-84, -20], [-104, -96]], [[46, -20], [88, -44], [92, -130]], [[-46, 24], [-90, 50], [-90, 130]], [[46, 24], [80, 24], [108, 110]]].forEach(p => { const q = [[CX + p[0][0], CY + p[0][1]], [CX + p[0][0] + (p[1][0] - p[0][0]) * Math.min(1, L * 2), CY + p[0][1] + (p[1][1] - p[0][1]) * Math.min(1, L * 2)]]; if (L > 0.5) q.push([CX + p[1][0] + (p[2][0] - p[1][0]) * (L * 2 - 1), CY + p[1][1] + (p[2][1] - p[1][1]) * (L * 2 - 1)]);
        K.line(ctx, r, q, 12, INK, 0.4); K.line(ctx, r, q, 6, ACID, 0.4); const e = q[q.length - 1]; K.blob(ctx, r, e[0], e[1], 9, 9, ACID, 4); }); });
    fade(ctx, key(f, [[0, 1], [9, 1], [11, 0]]), () => at(ctx, CX, y, 0, k, () => {
      [-1, 1].forEach(s => [-22, 0, 22].forEach(d => { const p = [[s * 40, d], [s * (40 + 24 * legs), d - 12 * legs], [s * (40 + 32 * legs), d + 14 * legs]]; K.line(ctx, r, p, 7, INK, 0.3); }));
      K.shape(ctx, r, [[-44, -38], [44, -38], [44, 38], [-44, 38]], TIN, 6); K.shape(ctx, r, [[-26, -22], [26, -22], [26, 22], [-26, 22]], SHADE, 4); K.blob(ctx, r, 0, 0, 12, 12, f >= 3 && f % 2 ? RED : ACID, 3); }));
    if (f === 3) { star(ctx, r, CX - 78, CY + 40, 0.7, YELLOW); star(ctx, r, CX + 78, CY + 40, 0.7, YELLOW); star(ctx, r, CX, CY - 76, 0.7, YELLOW); }
    if (f >= 4) [0, 1].forEach(i => { const g = f - 4 - i * 3; if (g >= 0) hoop(ctx, r, CX, CY, 70 + g * 26, 66 + g * 25, Math.max(0, 0.9 - g * 0.17)); });
  };
  INFO.implant = { nom: 'L\'Implant', quoi: 'une puce à pattes tombe, s\'agrippe à la carte, ses fils verts poussent et son voyant clignote' };

  // ---------- la chaise sortie de la télé (mini-jeu « La Chaîne Fantôme ») ----------
  const WOOD = '#b57a3c', WOOD2 = '#8f5a2a';
  const seat = (ctx, r) => {   // une chaise de cuisine, de face, le milieu en (0, 0)
    [[-58, 44, -52, 112], [58, 44, 52, 112]].forEach(q => K.shape(ctx, r, [[q[0] - 9, q[1]], [q[0] + 9, q[1]], [q[2] + 8, q[3]], [q[2] - 8, q[3]]], WOOD2, 5));
    [-1, 1].forEach(d => K.shape(ctx, r, [[d * 58 - 11, -142], [d * 58 + 11, -142], [d * 62 + 12, 24], [d * 62 - 12, 24]], WOOD, 6));
    K.shape(ctx, r, [[-66, -132], [0, -146], [66, -132], [66, -98], [-66, -98]], WOOD, 6); [[-74, -54], [-32, -12]].forEach(q => K.shape(ctx, r, [[-58, q[0]], [58, q[0]], [59, q[1]], [-59, q[1]]], WOOD, 5)); K.blob(ctx, r, 0, -118, 11, 7, INK, 0);
    K.shape(ctx, r, [[-78, 6], [78, 6], [98, 46], [-98, 46]], RED, 7); K.shape(ctx, r, [[-98, 46], [98, 46], [96, 64], [-96, 64]], WOOD, 6);
    [-1, 1].forEach(d => K.shape(ctx, r, [[d * 84 - 12, 62], [d * 84 + 12, 62], [d * 88 + 10, 148], [d * 88 - 10, 148]], WOOD, 6)); K.shape(ctx, r, [[-82, 92], [82, 92], [83, 107], [-83, 107]], WOOD2, 5);
  };
  H.chaise = (ctx, f, r) => {
    const y = [-120, 70, 270, 476, 456, 392, 372, 432, 462, 458, 458, 458][f], x = [286, 300, 312, 320, 320, 326, 334, 338, 338, 338, 338, 338][f], rot = [-1.5, -0.85, -0.25, 0.05, -0.04, 0.12, 0.2, 0.08, -0.03, 0.02, 0, 0][f];
    const sx = [1, 1, 0.96, 1.2, 0.95, 0.97, 1, 1.08, 0.98, 1, 1, 1][f], sy = [1, 1, 1.08, 0.78, 1.08, 1.04, 1, 0.9, 1.03, 1, 1, 1][f];
    if (f === 1 || f === 2) [-70, -20, 34, 82].forEach((d, i) => K.line(ctx, r, [[x + d, y - 190 - 20 * (i % 2)], [x + d, y - 330 - 40 * (i % 3)]], 5, INK, 0.3));
    if (f === 3) { star(ctx, r, CX, CY + 10, 3.1, YELLOW); star(ctx, r, CX, CY + 10, 2.1, CREAM); } if (f === 4) star(ctx, r, CX, CY + 10, 2.4, YELLOW);
    if (f >= 3) dust(ctx, r, CX, CB - 20, key(f, [[3, 1], [10, 2.1]]), key(f, [[3, 0.9], [7, 0.5], [11, 0]]));
    // (dessinée à part : quand elle s'efface, on ne voit pas ses pieds à travers son siège)
    const c2 = document.createElement('canvas'), t2 = c2.getContext('2d'); c2.width = 640; c2.height = 800; t2.lineJoin = 'round'; t2.translate(x, y); t2.rotate(rot); t2.scale(1.25 * sx, 1.25 * sy); seat(t2, r); fade(ctx, key(f, [[0, 1], [9, 1], [11, 0]]), () => ctx.drawImage(c2, 0, 0));
    if (f >= 3 && f <= 10) fade(ctx, key(f, [[3, 1], [7, 0.9], [10, 0.1]]), () => { for (let i = 0; i < 9; i++) { const a = -Math.PI * (0.08 + 0.105 * i), d = key(f, [[3, 120], [6, 245], [10, 300]]) * (0.8 + 0.06 * (i * 5 % 7)), fall = 7 * (f - 3) * (f - 3); at(ctx, CX + Math.cos(a) * d, CY + 60 + Math.sin(a) * d * 0.9 + fall, a + f * (0.5 + 0.1 * i), 1, () => K.shape(ctx, r, [[-22, -5], [18, -6], [26, 1], [-20, 6]], i % 3 ? WOOD : WOOD2, 4)); } });
  };
  INFO.chaise = { nom: 'La Chaise', quoi: 'une chaise de cuisine tombe d\'en haut en tournant, s\'écrase sur la carte, rebondit et se repose dessus' };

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

  // la boîte à outils des coups, pour hitsrevele.js (les coups du révélé)
  window.hitKit = { at: at, fade: fade, key: key, star: star, dust: dust, splat: splat, streaks: streaks, crescent: crescent, cut: cut, flame: flame, ringLine: ringLine, knife: knife, plume: plume, drop: drop, bubble: bubble };
  window.hitNames = Object.keys(H);
  window.hitInfo = INFO;
  window.hitSize = [640, 800]; window.hitFrames = 12; window.hitImpact = 3; window.hitFps = 15;
  window.drawHit = function (ctx, name, f, seed) { const fn = H[name]; if (!fn) return false; ctx.save(); ctx.lineJoin = 'round'; fn(ctx, f, K.rnd((seed || 29) + (f % 3) * 17)); ctx.restore(); return true; };
})();
