// hitsrevele.js : « les coups du révélé ». Demande de Loïc du 18 décembre : « ça serait bien que chaque héros en mode révélé ait des
// animations de combat plus spectaculaires et propres à chaque héros ». Quand le possédé révélé (forme démoniaque, arcane XV) frappe
// avec une de ses cartes, le coup n'est plus celui du héros loyal : chaque héros a deux coups démoniaques, plus longs et plus gros.
// À charger après cards.js et hits.js. window.revealedHitNames ; window.drawRevealedHit(ctx, nom, image 0..19, graine) ; window.revealedHitInfo.
// Repère : le même que hits.js (cadre 640 x 800, fond transparent, la carte visée occupe x 195..445, y 275..665, centre 320 x 470,
// le coup arrive par la gauche ; le jeu retourne la planche quand il vient de la droite). 20 images, 15 par seconde, l'impact tombe à l'image 6.
// Couleurs : celles des cartes démoniaques (corps sombres, yeux jaunes fendus, cornes crème, vermillon). Jamais d'éclair plein écran.
(function () {
  const K = window.inkKit, T = window.hitKit, INK = K.INK, CREAM = K.CREAM, YELLOW = K.YELLOW, GREEN = K.GREEN;
  const HOT = '#c2412b', DARK = '#2f2838', DARK2 = '#3d3448', GRAY = '#6f6878', MAROON = '#5a2733', SHADE = '#23202a', ASH = '#6f6a72', WATER = '#c3d4e2', PINK = '#e98b7d';
  const CX = 320, CY = 470, CT = 275, CB = 665, CL = 195, CR = 445, I = 6;
  const at = T.at, fade = T.fade, key = T.key, star = T.star, dust = T.dust, splat = T.splat, streaks = T.streaks, crescent = T.crescent, cut = T.cut, ringLine = T.ringLine, knife = T.knife, plume = T.plume;

  // ---------- outils ----------
  // une courbe souple qui passe par les points donnés
  const spl = (p, n) => { const o = []; n = n || 6; for (let i = 0; i < p.length - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.min(p.length - 1, i + 2)];
    for (let k = 0; k < n; k++) { const t = k / n, t2 = t * t, t3 = t2 * t, q = j => 0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t2 + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t3); o.push([q(0), q(1)]); } }
    o.push(p[p.length - 1]); return o; };
  // un membre souple (queue, langue, corps) : cerné d'encre, rempli, avec un filet clair au besoin
  const rope = (ctx, r, pts, w, col, inner) => { const c = spl(pts); K.line(ctx, r, c, w + 8, INK, 0.5); K.line(ctx, r, c, w, col, 0.5); if (inner) K.line(ctx, r, c, Math.max(3, w * 0.14), inner, 0.5); };
  const dir = (p, q) => Math.atan2(q[1] - p[1], q[0] - p[0]);
  // l'œil jaune fendu des formes démoniaques
  const slit = (ctx, r, x, y, R, open, look) => { const o = open === undefined ? 1 : open; if (o < 0.15) { K.line(ctx, r, [[x - R, y], [x + R, y]], Math.max(3, R * 0.16), INK, 0.4); return; }
    K.blob(ctx, r, x, y, R, R * o, YELLOW, Math.max(3, R * 0.13)); K.blob(ctx, r, x + (look || 0), y, R * 0.56, R * 0.56 * Math.min(1, o), HOT, Math.max(2, R * 0.07)); K.blob(ctx, r, x + (look || 0), y, R * 0.12, R * 0.5 * Math.min(1, o), INK, 0); };
  // une corne crème, plantée en x, y ; m = -1 : elle part à gauche
  const horn = (ctx, r, x, y, k, m) => { K.shape(ctx, r, [[x - 15 * k, y], [x + 15 * k, y], [x + m * 34 * k, y - 34 * k], [x + m * 30 * k, y - 92 * k], [x + m * 8 * k, y - 52 * k], [x - m * 4 * k, y - 26 * k]], CREAM, Math.max(3, 5 * k)); K.line(ctx, r, [[x + m * 6 * k, y - 20 * k], [x + m * 20 * k, y - 14 * k]], Math.max(2, 3 * k), INK, 0.3); };
  // une flamme noire à cœur rouge
  const hflame = (ctx, r, x, y, k) => { K.shape(ctx, r, [[x - 19 * k, y], [x - 27 * k, y - 32 * k], [x - 9 * k, y - 22 * k], [x, y - 78 * k], [x + 13 * k, y - 28 * k], [x + 27 * k, y - 40 * k], [x + 19 * k, y]], DARK, 5);
    K.shape(ctx, r, [[x - 11 * k, y - 1], [x - 5 * k, y - 26 * k], [x, y - 48 * k], [x + 7 * k, y - 22 * k], [x + 11 * k, y - 1]], HOT, 0); K.shape(ctx, r, [[x - 4 * k, y - 1], [x, y - 20 * k], [x + 4 * k, y - 1]], YELLOW, 0); };
  // des braises qui montent : n points, depuis l'image f0
  const embers = (ctx, r, f, f0, f1, pts) => { if (f < f0 || f > f1) return; fade(ctx, key(f, [[f0, 1], [f1 - 2, 1], [f1, 0]]), () => pts.forEach((q, i) => { const g = f - f0; K.blob(ctx, r, q[0] + Math.sin(g * 1.3 + i) * 8, q[1] - g * (16 + (i % 4) * 5), 6 - (i % 3), 6 - (i % 3), i % 2 ? YELLOW : HOT, 3); })); };
  // une fêlure en zigzag qui part de x, y
  const crack = (ctx, r, x, y, ang, len, lw) => { const p = [[x, y]]; const n = 4; for (let i = 1; i <= n; i++) { const d = len * i / n, s = (i % 2 ? 1 : -1) * len * 0.09; p.push([x + Math.cos(ang) * d - Math.sin(ang) * s, y + Math.sin(ang) * d + Math.cos(ang) * s]); } K.line(ctx, r, p, lw || 6, INK, 0.5); };
  const cracks = (ctx, r, x, y, len, n, a0) => { for (let i = 0; i < n; i++) crack(ctx, r, x, y, (a0 || 0.3) + i / n * Math.PI * 2, len * (0.7 + 0.3 * ((i * 7) % 3) / 2), 6); };
  // un éclat qui vole (caillou, esquille)
  const chunk = (ctx, r, x, y, k, rot, col) => at(ctx, x, y, rot, k, () => K.shape(ctx, r, [[-14, -6], [-2, -14], [14, -4], [10, 10], [-8, 12]], col, 4));
  // l'éclipse du Rat révélé : disque noir, couronne de rayons
  const eclipse = (ctx, r, x, y, R, spin) => { at(ctx, x, y, spin, 1, () => K.rays(ctx, r, 0, 0, R * 0.9, R * 1.65, R * 2.25, 14, HOT, YELLOW, 3.5)); K.blob(ctx, r, x, y, R, R, INK, 0); K.line(ctx, r, K.ellipsePts(x, y, R * 0.78, R * 0.78, 9, Math.PI * 1.05, Math.PI * 1.5), Math.max(2.5, R * 0.07), CREAM, 0.4); };

  const H = {}, INFO = {};

  // ============================== RAT ==============================
  // La Queue du Diable : la queue fourchue claque deux fois en croix, puis sa pointe se plante au milieu.
  H.rat_queue = (ctx, f, r) => {
    const base = [-50, 500];
    const poses = { 0: [[40, 600], [90, 660], [60, 690]], 1: [[60, 560], [150, 600], [130, 520]], 2: [[40, 420], [130, 380], [160, 300]], 3: [[30, 330], [110, 240], [70, 170]], 4: [[40, 300], [70, 190], [20, 130]], 5: [[50, 290], [90, 170], [50, 110]],
      6: [[110, 290], [330, 330], [476, 646]], 7: [[150, 600], [380, 560], [430, 400]], 8: [[160, 640], [380, 520], [468, 296]], 9: [[40, 420], [130, 540], [150, 470]], 10: [[110, 468], [250, 476], [372, 470]], 11: [[110, 474], [250, 466], [376, 470]], 12: [[60, 470], [150, 480], [220, 470]], 13: [[-20, 480], [20, 490], [50, 480]] };
    // ce qui reste sur la carte : deux balafres en croix, le trou de la pointe
    const gone = key(f, [[14, 1], [19, 0]]);
    if (f >= 6) cut(ctx, r, 206, 300, 440, 640, gone);
    if (f >= 8) cut(ctx, r, 206, 640, 440, 306, gone);
    if (f >= 10) fade(ctx, gone, () => { K.blob(ctx, r, CX + 40, CY, 17, 20, INK, 0); const L = key(f, [[10, 6], [18, 120]]); K.line(ctx, r, [[CX + 40, CY + 10], [CX + 42, CY + 10 + L]], 9, INK, 0.4); K.line(ctx, r, [[CX + 40, CY + 10], [CX + 42, CY + 8 + L]], 4.5, HOT, 0.4); });
    if (f === 5) streaks(ctx, r, 150, 210, 150, 4, 0.9, 26);
    if (f === 6) { crescent(ctx, r, 130, 230, 500, 660, 86, CREAM); star(ctx, r, 330, 470, 1.25, HOT); }
    if (f === 7) star(ctx, r, 330, 470, 0.7, HOT);
    if (f === 8) { crescent(ctx, r, 130, 700, 500, 270, -86, CREAM); star(ctx, r, 320, 468, 1.25, HOT); }
    if (f === 10) { streaks(ctx, r, 230, 470, 200, 5, 0, 22); star(ctx, r, CX + 44, CY, 1.9, HOT); star(ctx, r, CX + 44, CY, 1.0, YELLOW); }
    if (f === 11) star(ctx, r, CX + 44, CY, 1.2, YELLOW);
    if (f >= 6 && f <= 9) fade(ctx, 0.9, () => splat(ctx, r, CX, CY, key(f, [[6, 1.1], [9, 2.2]]), HOT, 10));
    if (f >= 10 && f <= 15) fade(ctx, key(f, [[10, 1], [15, 0.1]]), () => splat(ctx, r, CX + 40, CY, key(f, [[10, 1.3], [15, 3.2]]), HOT, 14));
    embers(ctx, r, f, 10, 18, [[250, 520], [300, 430], [360, 500], [400, 420], [330, 560], [280, 380]]);
    const p = poses[Math.min(f, 13)];
    if (f <= 13) { const pts = [base].concat(p); rope(ctx, r, pts, 20, GRAY, null); const tip = p[2], a = dir(p[1], p[2]);
      at(ctx, tip[0], tip[1], a, f === 10 || f === 11 ? 1.2 : 1, () => K.shape(ctx, r, [[-6, -30], [64, 0], [-6, 30], [12, 0]], HOT, 6)); }
  };
  INFO.rat_queue = { nom: 'La Queue du Diable', heros: 'rat', quoi: 'la queue fourchue claque deux fois en croix, puis sa pointe se plante au milieu de la carte' };

  // Les Couteaux de l'Éclipse : l'éclipse monte au-dessus de la carte, cinq couteaux en tombent en éventail.
  H.rat_eclipse = (ctx, f, r) => {
    const ey = key(f, [[0, 330], [3, 180], [5, 138], [14, 138], [19, 100]]), R = key(f, [[0, 12], [3, 46], [5, 58], [6, 66], [8, 70], [12, 58], [16, 40], [19, 10]]), ea = key(f, [[0, 0.7], [2, 1], [16, 1], [19, 0]]);
    const TG = [[232, 560], [274, 420], [322, 506], [366, 400], [408, 566]], L = [6, 7, 8, 7, 6], gone = key(f, [[14, 1], [18, 0]]);
    // la nuit de l'éclipse, autour d'elle seulement
    fade(ctx, 0.2 * ea, () => K.blob(ctx, r, CX, ey, R * 3.6, R * 3.2, SHADE, 0));
    TG.forEach((t, i) => { if (f >= L[i]) cut(ctx, r, t[0] - 16, t[1] - 22, t[0] + 12, t[1] + 26, gone); });
    fade(ctx, ea, () => eclipse(ctx, r, CX, ey, R, f * 0.22));
    TG.forEach((t, i) => {
      const s = [CX + (i - 2) * 74, ey + 16 - Math.abs(i - 2) * 22], a = dir(s, t);
      if (f >= 3 + Math.floor(i / 2) && f < L[i]) { const back = f === L[i] - 1 ? 26 : 0; at(ctx, s[0] - Math.cos(a) * (60 + back), s[1] - Math.sin(a) * (60 + back), a, 0.8, () => knife(ctx, r)); }
      if (f === L[i]) { streaks(ctx, r, (s[0] + t[0]) / 2, (s[1] + t[1]) / 2, 170, 2, a, 18); star(ctx, r, t[0], t[1], i === 2 ? 1.5 : 0.95, i === 2 ? YELLOW : HOT); }
      if (f >= L[i]) { const g = f - L[i], w = [0.14, -0.09, 0.05, -0.02, 0][Math.min(4, g)]; fade(ctx, gone, () => at(ctx, t[0], t[1], a + w, 0.8, () => { ctx.translate(-118, 0); knife(ctx, r); })); }
    });
    if (f >= 8 && f <= 14) fade(ctx, key(f, [[8, 1], [14, 0.1]]), () => splat(ctx, r, CX, 490, key(f, [[8, 1.3], [14, 3.0]]), HOT, 14));
    if (f >= 6 && f <= 9) fade(ctx, key(f, [[6, 0.9], [9, 0.2]]), () => ringLine(ctx, r, CX, ey, R * (1.6 + (f - 6) * 0.5), R * (1.6 + (f - 6) * 0.5), 5, HOT));
    embers(ctx, r, f, 9, 18, [[240, 540], [300, 440], [350, 520], [400, 430], [270, 400], [380, 560]]);
  };
  INFO.rat_eclipse = { nom: 'Les Couteaux de l\'Éclipse', heros: 'rat', quoi: 'son éclipse monte au-dessus de la carte ; cinq couteaux en tombent en éventail et s\'y plantent' };

  // ============================== CRAPAUD ==============================
  // Le Fléau : la langue fait tournoyer une boule à pointes au-dessus de la carte, puis l'abat dessus.
  const ball = (ctx, r, k, spin) => { for (let i = 0; i < 8; i++) { const a = spin + i / 8 * Math.PI * 2; at(ctx, Math.cos(a) * 44 * k, Math.sin(a) * 44 * k, a, k, () => K.shape(ctx, r, [[-6, -13], [34, 0], [-6, 13]], CREAM, 4)); }
    K.blob(ctx, r, 0, 0, 50 * k, 48 * k, HOT, 7); K.blob(ctx, r, -16 * k, -18 * k, 13 * k, 9 * k, PINK, 0); [[14, 10], [-10, 22], [22, -16]].forEach(q => K.blob(ctx, r, q[0] * k, q[1] * k, 4 * k, 4 * k, MAROON, 0)); };
  H.crapaud_fleau = (ctx, f, r) => {
    const base = [-60, 640];
    const whirl = a => [300 + Math.cos(a) * 190, 215 + Math.sin(a) * 105];
    const pos = f <= 5 ? [whirl(2.6), whirl(3.7), whirl(4.9), whirl(6.1), whirl(7.3), [240, 118]][f] : [[320, 470], [336, 392], [330, 462], [240, 520], [110, 590], [-90, 650]][Math.min(5, f - 6)];
    const gone = key(f, [[14, 1], [19, 0]]);
    // le cratère : le trou, les pointes, les fêlures
    if (f >= 6) fade(ctx, gone, () => { cracks(ctx, r, CX, CY, key(f, [[6, 110], [8, 170]]), 7, 0.4); K.blob(ctx, r, CX, CY, 40, 36, INK, 0); for (let i = 0; i < 8; i++) { const a = 0.3 + i / 8 * Math.PI * 2; K.blob(ctx, r, CX + Math.cos(a) * 64, CY + Math.sin(a) * 60, 8, 8, INK, 0); } });
    if (f >= 1 && f <= 4) { const a0 = [0, 2.6, 3.7, 4.9, 6.1][f]; fade(ctx, 0.8, () => K.line(ctx, r, K.ellipsePts(300, 215, 190, 105, 9, a0 - 1.0, a0 - 0.15), 6, INK, 0.5)); }
    if (f === 5) streaks(ctx, r, 250, 60, 110, 3, 1.4, 26);
    if (f === 6) { streaks(ctx, r, 296, 300, 190, 4, 1.25, 30); star(ctx, r, CX, CY, 2.1, YELLOW); star(ctx, r, CX, CY, 1.1, HOT); ringLine(ctx, r, CX, CY, 150, 130, 7, CREAM); }
    if (f === 7) { star(ctx, r, CX, CY, 1.3, YELLOW); ringLine(ctx, r, CX, CY, 215, 185, 6, CREAM); }
    if (f === 8) { star(ctx, r, CX + 6, CY, 1.0, HOT); ringLine(ctx, r, CX, CY, 270, 235, 4, CREAM); }
    if (f >= 6 && f <= 12) fade(ctx, key(f, [[6, 1], [12, 0.1]]), () => splat(ctx, r, CX, CY, key(f, [[6, 1.4], [12, 3.4]]), HOT, 14));
    if (f >= 6 && f <= 11) [[-2.5, 0], [-1.6, 1], [-0.7, 2], [0.4, 3], [2.4, 4]].forEach((q, i) => { const g = f - 6, d = 110 + g * (34 + i * 5); fade(ctx, key(f, [[6, 1], [9, 1], [11, 0]]), () => chunk(ctx, r, CX + Math.cos(q[0]) * d, CY + Math.sin(q[0]) * d + g * g * 5, 1, q[1] + g * 0.7, i % 2 ? CREAM : MAROON)); });
    if (f >= 6) dust(ctx, r, CX, CB - 6, key(f, [[6, 0.9], [14, 2.0]]), key(f, [[6, 0.85], [10, 0.6], [15, 0]]));
    if (f <= 11) { const mid = f <= 5 ? [(base[0] + pos[0]) / 2 - 40, (base[1] + pos[1]) / 2 + 70] : [(base[0] + pos[0]) / 2, (base[1] + pos[1]) / 2 + (f === 6 ? -50 : 40)];
      rope(ctx, r, [base, mid, pos], 30, MAROON, PINK); at(ctx, pos[0], pos[1], 0, 1, () => ball(ctx, r, f === 6 ? 1.3 : f === 8 ? 1.12 : 1, f * 0.9)); }
  };
  INFO.crapaud_fleau = { nom: 'Le Fléau', heros: 'crapaud', quoi: 'sa langue fait tournoyer une boule à pointes au-dessus de la carte, puis l\'abat en plein milieu' };

  // L'Épée du Gouffre : l'épée géante tombe du ciel, traverse la carte, le sol se fend et crache des flammes noires.
  const bigSword = (ctx, r) => { // la pointe en 0, 0 ; la lame monte
    K.shape(ctx, r, [[0, 0], [-44, -80], [-46, -640], [46, -640], [44, -80]], CREAM, 8); K.line(ctx, r, [[0, -70], [0, -620]], 6, HOT, 0.3); K.line(ctx, r, [[-22, -110], [-22, -600]], 2.5, INK, 0.3);
    K.shape(ctx, r, [[-120, -640], [120, -640], [128, -676], [-128, -676]], YELLOW, 7); K.shape(ctx, r, [[-22, -676], [22, -676], [22, -800], [-22, -800]], MAROON, 6); };
  H.crapaud_epee = (ctx, f, r) => {
    const tip = key(f, [[0, -200], [2, -40], [4, 110], [5, 150], [6, 716], [12, 716], [13, 560], [14, 160], [15, -400]]), gone = key(f, [[14, 1], [19, 0]]), gy = 706;
    // l'ombre de l'épée qui grandit au pied de la carte
    if (f <= 5) fade(ctx, key(f, [[0, 0.15], [5, 0.5]]), () => K.blob(ctx, r, CX, gy, key(f, [[0, 40], [5, 150]]), key(f, [[0, 10], [5, 30]]), SHADE, 0));
    if (f >= 3 && f <= 5) [250, 320, 390].forEach((x, i) => K.line(ctx, r, [[x - 90 + i * 20, 20 + i * 14], [x - 90 + i * 20, 90 + i * 14]], 5, INK, 0.3));
    // la carte fendue de haut en bas, le sol ouvert
    if (f >= 6) { cut(ctx, r, CX, CT + 8, CX + 4, CB - 6, gone);
      fade(ctx, gone, () => { const z = [[96, gy + 6], [150, gy - 12], [204, gy + 10], [262, gy - 8], [320, gy + 14], [378, gy - 8], [436, gy + 10], [490, gy - 12], [544, gy + 6]]; K.line(ctx, r, z, 22, INK, 0.5); K.line(ctx, r, z, 9, HOT, 0.5); K.line(ctx, r, z.slice(2, 7), 3, YELLOW, 0.5); }); }
    if (f >= 7 && f <= 15) fade(ctx, key(f, [[7, 1], [13, 1], [15, 0]]), () => [[150, 1.0], [214, 1.5], [270, 1.9], [372, 1.9], [428, 1.5], [492, 1.0]].forEach((q, i) => hflame(ctx, r, q[0], gy + 4, q[1] * (0.75 + 0.25 * ((f + i) % 3 === 0 ? 1.3 : (f + i) % 3 === 1 ? 0.85 : 1.05)) * key(f, [[7, 0.6], [9, 1.5], [13, 1.2], [15, 0.6]]))));
    if (f <= 15) at(ctx, CX + (f === 7 ? 4 : f === 8 ? -3 : 0), tip, f === 7 ? 0.02 : f === 8 ? -0.015 : 0, 1, () => bigSword(ctx, r));
    if (f === 6) { star(ctx, r, CX, gy - 6, 2.2, YELLOW); star(ctx, r, CX, gy - 6, 1.1, HOT); star(ctx, r, CX, 330, 0.9, HOT); }
    if (f === 7) star(ctx, r, CX, gy - 6, 1.4, YELLOW);
    if (f >= 6 && f <= 12) [[-2.7, 0], [-2.2, 1], [-1.9, 2], [-1.2, 3], [-0.9, 4], [-0.45, 5]].forEach((q, i) => { const g = f - 6, d = 80 + g * (40 + i * 4); fade(ctx, key(f, [[6, 1], [10, 1], [12, 0]]), () => chunk(ctx, r, CX + Math.cos(q[0]) * d, gy + Math.sin(q[0]) * d + g * g * 6, 1.2 - (i % 3) * 0.2, q[1] + g * 0.8, i % 2 ? GRAY : DARK2)); });
    if (f >= 6) dust(ctx, r, CX, gy + 8, key(f, [[6, 1], [15, 2.4]]), key(f, [[6, 0.9], [11, 0.6], [17, 0]]));
    embers(ctx, r, f, 8, 18, [[180, 640], [250, 600], [390, 610], [460, 650], [300, 560], [350, 580]]);
  };
  INFO.crapaud_epee = { nom: 'L\'Épée du Gouffre', heros: 'crapaud', quoi: 'son épée géante tombe du ciel et traverse la carte ; le sol se fend et crache des flammes noires' };

  // ============================== HIBOU ==============================
  // Les Serres : deux pattes tombent d'en haut, empoignent la carte, la secouent et la lacèrent en remontant.
  // une patte : la cheville en 0, 0, trois doigts vers le bas ; g = 0 ouverte, 1 refermée
  const talon = (ctx, r, g, m) => {
    K.line(ctx, r, [[m * 8, -600], [0, 0]], 40, INK, 0.5); K.line(ctx, r, [[m * 8, -600], [0, 0]], 30, YELLOW, 0.5);
    [-120, -70].forEach(y => K.line(ctx, r, [[-13, y], [13, y + 4]], 3, INK, 0.3));
    [-0.85, 0, 0.85].forEach(a0 => { const a = a0 * (1 - 0.45 * g), c = a0 * 0.9 * g + (a0 === 0 ? 0.25 * g * m : 0), p1 = [Math.sin(a) * 62, Math.cos(a) * 62], p2 = [p1[0] + Math.sin(a - c) * 50, p1[1] + Math.cos(a - c) * 50];
      K.line(ctx, r, [[0, 0], p1, p2], 27, INK, 0.5); K.line(ctx, r, [[0, 0], p1, p2], 18, YELLOW, 0.5);
      at(ctx, p2[0], p2[1], Math.PI / 2 - (a - c) - 0.5 * g * Math.sign(a0 || m), 1, () => K.shape(ctx, r, [[-4, -11], [26, -7], [48, 8], [22, 6], [-4, 11]], DARK, 4)); });
    K.blob(ctx, r, 0, 0, 22, 20, YELLOW, 5);
  };
  H.hibou_serres = (ctx, f, r) => {
    const ay = key(f, [[0, -160], [2, -60], [4, 150], [5, 210], [6, 440], [7, 436], [8, 446], [9, 380], [10, 250], [11, 60], [12, -200]]), g = key(f, [[0, 0], [5, 0], [6, 1], [12, 1]]), sx = f === 7 ? -9 : f === 8 ? 9 : 0;
    const gone = key(f, [[14, 1], [19, 0]]), LX = 258, RX = 382;
    // les six lacérations, qui s'allongent quand les pattes remontent
    if (f >= 9) { const top = key(f, [[9, 500], [10, 380], [11, 310]]); [LX - 52, LX, LX + 46, RX - 46, RX, RX + 52].forEach((x, i) => fade(ctx, gone, () => { const b = 600 - (i % 3 === 1 ? 0 : 24), t = top + (i % 3 === 1 ? 0 : 18); const lean = (i < 3 ? -1 : 1) * 14; K.line(ctx, r, [[x + 4, b], [x - 3 + lean, t]], 15, INK, 0.6); K.line(ctx, r, [[x + 4, b - 10], [x - 3 + lean, t + 12]], 5, HOT, 0.6); })); }
    if (f === 6) { star(ctx, r, LX, 560, 1.25, HOT); star(ctx, r, RX, 560, 1.25, HOT); streaks(ctx, r, LX - 30, 300, 150, 3, 1.57, 30); streaks(ctx, r, RX + 30, 300, 150, 3, 1.57, 30); }
    if (f === 7) { star(ctx, r, LX, 560, 0.7, HOT); star(ctx, r, RX, 560, 0.7, HOT); }
    if (f === 10) { star(ctx, r, CX, 420, 1.5, YELLOW); }
    if (f >= 7 && f <= 9) [[212, 300, -0.5], [428, 296, 0.5], [214, 650, 0.5], [430, 654, -0.5]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => { K.line(ctx, r, [[-22, -8], [22, -8]], 5, INK, 0.3); K.line(ctx, r, [[-14, 8], [14, 8]], 5, INK, 0.3); }));
    if (f >= 9 && f <= 15) fade(ctx, key(f, [[9, 1], [15, 0.1]]), () => splat(ctx, r, CX, 480, key(f, [[9, 1.3], [15, 3.0]]), HOT, 12));
    if (f <= 12) { at(ctx, LX + sx, ay, 0.06, 1, () => talon(ctx, r, g, -1)); at(ctx, RX + sx, ay, -0.06, 1, () => talon(ctx, r, g, 1)); }
    // les plumes sombres : quelques-unes avant, une volée quand il lacère
    if (f <= 6) [[150, 0.5], [470, -0.7], [330, 1.2]].forEach((q, i) => plume(ctx, r, q[0] + Math.sin(f + i) * 14, 40 + f * (60 + i * 14) - i * 90, q[1] + f * 0.3, 0.9, SHADE));
    if (f >= 9) [[0.4, -1.6], [1.1, -0.8], [2.0, 0.6], [-0.5, 1.7], [0.9, -0.2], [-1.2, 1.0]].forEach((q, i) => fade(ctx, key(f, [[9, 1], [15, 1], [19, 0]]), () => plume(ctx, r, CX + q[1] * (60 + (f - 9) * 16), 330 + i * 50 + (f - 9) * (8 + i * 3), q[0] + (f - 9) * 0.22 * (i % 2 ? 1 : -1), 1.0, i % 3 ? SHADE : MAROON)));
  };
  INFO.hibou_serres = { nom: 'Les Serres', heros: 'hibou', quoi: 'ses deux pattes tombent d\'en haut, empoignent la carte, la secouent et la lacèrent en remontant' };

  // Le Regard : deux yeux immenses s'ouvrent dans le noir au-dessus de la carte ; leurs rayons s'y croisent et la brûlent.
  H.hibou_regard = (ctx, f, r) => {
    const open = key(f, [[0, 0], [1, 0.1], [2, 0.3], [3, 0.7], [4, 1.12], [5, 1], [11, 1], [12, 0.5], [13, 0.12], [14, 0]]), na = key(f, [[0, 0.25], [2, 0.8], [12, 0.8], [16, 0]]), gone = key(f, [[14, 1], [19, 0]]);
    const EL = [226, 168], ER = [414, 168], R = 64, hit = [CX, CY + 10];
    // la nuit d'où il regarde, ses cornes, son bec
    fade(ctx, na, () => { K.blob(ctx, r, CX, 160, 262, 122, SHADE, 0); [[90, 200, 60], [550, 196, 60], [200, 268, 56], [440, 270, 56], [320, 60, 80]].forEach(q => K.blob(ctx, r, q[0], q[1], q[2], q[2] * 0.7, SHADE, 0)); });
    if (f >= 2 && f <= 14) fade(ctx, key(f, [[2, 0.4], [4, 1], [12, 1], [14, 0.3]]), () => {
      if (f >= 4 && f <= 11) for (let i = 0; i < 16; i++) { const a = Math.PI + (i + 0.5) / 16 * Math.PI, d0 = 150, d1 = 190 + ((i * 5 + f) % 3) * 26; K.line(ctx, r, [[CX + Math.cos(a) * d0 * 1.5, 190 + Math.sin(a) * d0], [CX + Math.cos(a) * d1 * 1.5, 190 + Math.sin(a) * d1]], 4, i % 2 ? HOT : INK, 0.3); }
      horn(ctx, r, EL[0] - 30, EL[1] - 56, 1.0, -1); horn(ctx, r, ER[0] + 30, ER[1] - 56, 1.0, 1);
      K.shape(ctx, r, [[CX - 20, 200], [CX + 20, 200], [CX, 250]], YELLOW, 5);
      slit(ctx, r, EL[0], EL[1], R, open, 6); slit(ctx, r, ER[0], ER[1], R, open, -6);
      if (open > 0.3) { K.line(ctx, r, [[EL[0] - 70, EL[1] - 66 * open], [EL[0] + 56, EL[1] - 40 * open]], 9, INK, 0.4); K.line(ctx, r, [[ER[0] + 70, ER[1] - 66 * open], [ER[0] - 56, ER[1] - 40 * open]], 9, INK, 0.4); } });
    // la marque brûlée : un œil
    if (f >= 7) fade(ctx, gone, () => { K.almond(ctx, r, hit[0], hit[1], 74, 44, HOT, 0, 1, 1); ringLine(ctx, r, hit[0], hit[1], key(f, [[7, 96], [12, 124]]), key(f, [[7, 66], [12, 88]]), 4, HOT); });
    // les deux rayons
    if (f >= 6 && f <= 10) { const w = [46, 34, 40, 26, 12][f - 6]; [EL, ER].forEach(e => { const a = dir(e, hit), nx = -Math.sin(a), ny = Math.cos(a), s = [e[0] + Math.cos(a) * 20, e[1] + Math.sin(a) * 20];
      K.shape(ctx, r, [[s[0] + nx * w * 0.4, s[1] + ny * w * 0.4], [hit[0] + nx * w, hit[1] + ny * w], [hit[0] - nx * w, hit[1] - ny * w], [s[0] - nx * w * 0.4, s[1] - ny * w * 0.4]], HOT, 6);
      K.shape(ctx, r, [[s[0] + nx * w * 0.14, s[1] + ny * w * 0.14], [hit[0] + nx * w * 0.4, hit[1] + ny * w * 0.4], [hit[0] - nx * w * 0.4, hit[1] - ny * w * 0.4], [s[0] - nx * w * 0.14, s[1] - ny * w * 0.14]], YELLOW, 0); }); }
    if (f === 6) { star(ctx, r, hit[0], hit[1], 2.2, HOT); star(ctx, r, hit[0], hit[1], 1.2, YELLOW); ringLine(ctx, r, hit[0], hit[1], 150, 120, 7, YELLOW); }
    if (f === 7) { star(ctx, r, hit[0], hit[1], 1.5, YELLOW); ringLine(ctx, r, hit[0], hit[1], 210, 170, 5, YELLOW); }
    if (f >= 8 && f <= 10) star(ctx, r, hit[0], hit[1], 0.9 - (f - 8) * 0.15, f % 2 ? HOT : YELLOW);
    if (f >= 6 && f <= 12) fade(ctx, key(f, [[6, 1], [12, 0.1]]), () => splat(ctx, r, hit[0], hit[1], key(f, [[6, 1.3], [12, 3.2]]), HOT, 14));
    if (f >= 8 && f <= 16) fade(ctx, key(f, [[8, 1], [13, 1], [16, 0]]), () => [[262, 1.0], [320, 1.5], [378, 1.0]].forEach((q, i) => hflame(ctx, r, q[0], CB + 4, q[1] * (0.8 + 0.2 * ((f + i) % 3 === 0 ? 1.3 : (f + i) % 3 === 1 ? 0.85 : 1.05)))));
    embers(ctx, r, f, 8, 18, [[250, 520], [300, 430], [360, 500], [400, 420], [330, 560], [280, 380]]);
  };
  INFO.hibou_regard = { nom: 'Le Regard', heros: 'hibou', quoi: 'deux yeux immenses s\'ouvrent dans le noir au-dessus de la carte ; leurs rayons s\'y croisent et la brûlent' };

  // ============================== SERPENT ==============================
  // La Gueule : la gueule cornue s'ouvre autour de la carte, de haut en bas, et se referme dessus.
  const spots = (ctx, r, pts) => pts.forEach(q => K.blob(ctx, r, q[0], q[1], q[2] || 15, (q[2] || 15) * 0.8, YELLOW, 4));
  const upperJaw = (ctx, r, t) => { // t = la hauteur de la pointe des crocs ; u = le bord de la lèvre
    const u = t - 190;
    horn(ctx, r, 196, u - 238, 1.25, -1); horn(ctx, r, 444, u - 238, 1.25, 1);
    K.shape(ctx, r, [[150, u - 200], [200, u - 250], [440, u - 250], [490, u - 200], [512, u - 36], [470, u + 2], [170, u + 2], [128, u - 36]], DARK, 8);
    spots(ctx, r, [[320, u - 208, 20], [262, u - 168, 14], [378, u - 168, 14], [320, u - 134, 16]]);
    slit(ctx, r, 214, u - 100, 36, 1, 4); slit(ctx, r, 426, u - 100, 36, 1, -4);
    K.line(ctx, r, [[166, u - 150], [258, u - 122]], 10, INK, 0.4); K.line(ctx, r, [[474, u - 150], [382, u - 122]], 10, INK, 0.4);
    [[292, u - 30], [348, u - 30]].forEach(q => K.blob(ctx, r, q[0], q[1], 7, 10, INK, 0));
    [200, 320, 440].forEach(x => K.shape(ctx, r, [[x - 14, u - 4], [x + 14, u - 4], [x, u + 50]], CREAM, 4));
    [258, 382].forEach(x => { K.shape(ctx, r, [[x - 32, u - 8], [x + 32, u - 8], [x + 19, t - 84], [x + 4, t], [x - 11, t - 84]], CREAM, 6); K.line(ctx, r, [[x - 6, u + 16], [x - 2, t - 60]], 3, INK, 0.3); });
  };
  const lowerJaw = (ctx, r, b, tongue) => { // b = la hauteur de la pointe des dents du bas
    if (tongue) { const c = spl([[320, b + 120], [300, b + 20], [330, b - 70], [318, b - 130]]); K.line(ctx, r, c, 20, INK, 0.5); K.line(ctx, r, c, 12, HOT, 0.5);
      [[-30, -46], [26, -50]].forEach(q => { K.line(ctx, r, [[318, b - 128], [318 + q[0], b - 128 + q[1]]], 13, INK, 0.4); K.line(ctx, r, [[318, b - 128], [318 + q[0], b - 128 + q[1]]], 6, HOT, 0.4); }); }
    [214, 262, 320, 378, 426].forEach((x, i) => K.shape(ctx, r, [[x - 17, b + 70], [x, b + (i % 2 ? 0 : 22)], [x + 17, b + 70]], CREAM, 5));
    K.shape(ctx, r, [[136, b + 96], [176, b + 62], [464, b + 62], [504, b + 96], [476, b + 300], [164, b + 300]], DARK, 8);
    spots(ctx, r, [[230, b + 150, 14], [320, b + 170, 18], [410, b + 150, 14]]);
  };
  H.serpent_gueule = (ctx, f, r) => {
    const t = key(f, [[0, 20], [2, 250], [4, 318], [5, 284], [6, 486], [9, 486], [10, 300], [12, -120]]), b = key(f, [[0, 880], [2, 720], [4, 640], [5, 668], [6, 470], [9, 470], [10, 640], [12, 900]]);
    const rot = f === 7 ? -0.05 : f === 8 ? 0.05 : f === 9 ? -0.025 : 0, gone = key(f, [[14, 1], [19, 0]]);
    // les trous des crocs, le venin qui coule
    if (f >= 10) fade(ctx, gone, () => { [214, 262, 320, 378, 426].forEach((x, i) => K.blob(ctx, r, x, 500 - (i % 2 ? 22 : 0), 8, 10, INK, 0));
      [258, 382].forEach((x, i) => { K.blob(ctx, r, x, 470, 14, 17, INK, 0); const L = key(f, [[10, 10], [18, 130 + i * 34]]); K.line(ctx, r, [[x, 478], [x + 2, 478 + L]], 11, INK, 0.4); K.line(ctx, r, [[x, 478], [x + 2, 478 + L]], 6, GREEN, 0.4); K.blob(ctx, r, x + 2, 486 + L, 10, 13, GREEN, 4); }); });
    if (f === 6) { star(ctx, r, 258, 478, 1.3, GREEN); star(ctx, r, 382, 478, 1.3, GREEN); }
    if (f >= 6 && f <= 12) fade(ctx, key(f, [[6, 1], [12, 0.1]]), () => splat(ctx, r, CX, 480, key(f, [[6, 1.2], [12, 3.0]]), GREEN, 14));
    if (f <= 12) at(ctx, CX, CY, rot, 1, () => { ctx.translate(-CX, -CY); lowerJaw(ctx, r, b, f <= 5); upperJaw(ctx, r, t); });
    if (f === 6) { star(ctx, r, 150, 478, 1.0, CREAM); star(ctx, r, 490, 478, 1.0, CREAM); }
    if (f >= 7 && f <= 9) [[150, 380, -0.5], [492, 376, 0.5], [150, 590, 0.5], [492, 594, -0.5]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => { K.line(ctx, r, [[-22, -8], [22, -8]], 5, INK, 0.3); K.line(ctx, r, [[-14, 8], [14, 8]], 5, INK, 0.3); }));
  };
  INFO.serpent_gueule = { nom: 'La Gueule', heros: 'serpent', quoi: 'sa gueule cornue s\'ouvre autour de la carte, de haut en bas, se referme dessus et la secoue' };

  // L'Étreinte : son corps s'enroule trois fois autour de la carte et serre, serre, serre.
  H.serpent_etreinte = (ctx, f, r) => {
    const Y = [596, 470, 344], A = [0.5, 2, 3.5], gone = key(f, [[14, 1], [19, 0]]);
    const sq = f === 6 ? 1 : f === 7 ? 0.5 : f === 8 ? 1.15 : f === 9 ? 0.6 : f === 10 ? 1.25 : f === 11 ? 0.4 : 0;   // il serre par à-coups
    const off = key(f, [[11, 0], [12, 40], [14, 260]]), ba = key(f, [[11, 1], [14, 0.0]]);
    // les marques de l'étreinte
    if (f >= 11) fade(ctx, gone * 0.75, () => Y.forEach(y => K.line(ctx, r, [[CL + 6, y + 22], [CX, y], [CR - 6, y - 22]], 26, MAROON, 0.6)));
    if (f >= 6 && f <= 14) fade(ctx, key(f, [[6, 1], [12, 1], [14, 0]]), () => cracks(ctx, r, CX, CY, key(f, [[6, 90], [10, 170]]), 6, 0.9));
    if (f <= 14) fade(ctx, ba, () => { ctx.save(); ctx.translate(-off, off * 0.7);
      // la queue qui monte du coin, puis les trois anneaux, du bas vers le haut
      rope(ctx, r, [[-60, 800], [60, 730], [150, 660], [168, Y[0] + 36]], 40, DARK, null);
      Y.forEach((y, i) => { const p = Math.max(0, Math.min(1, (f - A[i]) / 1.5)); if (p <= 0) return; const x0 = 160 + sq * 16, x1 = x0 + (480 - sq * 16 - x0) * p, w = 50 + sq * 7;
        const pts = [[x0, y + 38], [(x0 + x1) / 2, y + 38 - 38 * p], [x1, y + 38 - 76 * p]]; rope(ctx, r, pts, w, DARK, null);
        for (let k = 0; k < 5; k++) { const u = (k + 0.5) / 5; if (u > p) break; K.blob(ctx, r, x0 + (480 - sq * 16 - x0) * u, y + 38 - 76 * u, 15, 12, YELLOW, 4); } });
      // la tête, qui se dresse au-dessus et siffle
      if (f >= 4) { const hy = key(f, [[4, 330], [5, 250], [6, 226], [12, 226]]), hx = 452, o = sq > 0.9 ? 1 : 0.2;
        rope(ctx, r, [[474, Y[2] - 40], [500, 300], [hx + 20, hy + 30]], 44, DARK, null);
        at(ctx, hx, hy, -0.5, 1, () => { horn(ctx, r, -26, -34, 0.8, -1); horn(ctx, r, 30, -34, 0.8, 1); K.shape(ctx, r, [[-60, -34], [0, -52], [60, -34], [66, 10], [40, 44 + o * 4], [-40, 44 + o * 4], [-66, 10]], DARK, 7);
          slit(ctx, r, -30, -6, 19, 1, 0); slit(ctx, r, 30, -6, 19, 1, 0); K.line(ctx, r, [[-56, -30], [-10, -18]], 6, INK, 0.3); K.line(ctx, r, [[56, -30], [10, -18]], 6, INK, 0.3);
          if (o > 0.5) { K.shape(ctx, r, [[-36, 40], [36, 40], [26, 86], [-26, 86]], MAROON, 5); [-22, 22].forEach(x => K.shape(ctx, r, [[x - 8, 40], [x + 8, 40], [x, 74]], CREAM, 3)); }
          const tl = o > 0.5 ? 80 : 60; K.line(ctx, r, [[0, 44], [4, 44 + tl]], 11, INK, 0.4); K.line(ctx, r, [[0, 44], [4, 44 + tl]], 5, HOT, 0.4); [[-16, 22], [18, 24]].forEach(q => { K.line(ctx, r, [[4, 44 + tl], [4 + q[0], 44 + tl + q[1]]], 9, INK, 0.3); K.line(ctx, r, [[4, 44 + tl], [4 + q[0], 44 + tl + q[1]]], 4, HOT, 0.3); }); }); }
      ctx.restore(); });
    if (f === 6 || f === 8 || f === 10) { const k = f === 6 ? 1 : f === 8 ? 1.15 : 1.35; Y.forEach((y, i) => { star(ctx, r, CL - 14, y + 26, 0.7 * k, CREAM); star(ctx, r, CR + 14, y - 26, 0.7 * k, CREAM); }); if (f === 10) { star(ctx, r, CX, CY, 1.7, YELLOW); star(ctx, r, CX, CY, 0.9, HOT); } }
    if (f >= 6 && f <= 11) [[206, 290, -0.5], [434, 286, 0.5], [206, 660, 0.5], [434, 664, -0.5]].forEach(q => at(ctx, q[0] + (q[0] < CX ? -1 : 1) * 16, q[1], q[2], 1, () => { K.line(ctx, r, [[-22, -8], [22, -8]], 5, INK, 0.3); K.line(ctx, r, [[-14, 8], [14, 8]], 5, INK, 0.3); }));
    if (f >= 10 && f <= 15) fade(ctx, key(f, [[10, 1], [15, 0.1]]), () => splat(ctx, r, CX, CY, key(f, [[10, 1.4], [15, 3.2]]), GREEN, 14));
    if (f >= 12) dust(ctx, r, CX, CB - 6, key(f, [[12, 0.9], [18, 1.9]]), key(f, [[12, 0.7], [18, 0]]));
  };
  INFO.serpent_etreinte = { nom: 'L\'Étreinte', heros: 'serpent', quoi: 'son corps s\'enroule trois fois autour de la carte et serre par à-coups, jusqu\'à ce qu\'elle craque' };

  // ============================== POISSON ==============================
  // La Lanterne des abysses : une petite lumière se balance devant la carte ; derrière elle, la gueule d'une baudroie.
  const lantern = (ctx, r, x, y, k) => { fade(ctx, 0.3, () => K.blob(ctx, r, x, y, 50 * k, 50 * k, YELLOW, 0)); for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2 + 0.2; K.line(ctx, r, [[x + Math.cos(a) * 30 * k, y + Math.sin(a) * 30 * k], [x + Math.cos(a) * 46 * k, y + Math.sin(a) * 46 * k]], 4, YELLOW, 0.3); } K.blob(ctx, r, x, y, 20 * k, 20 * k, YELLOW, 5); K.blob(ctx, r, x - 5 * k, y - 6 * k, 6 * k, 5 * k, CREAM, 0); };
  // la baudroie de profil, tournée vers la droite : charnière de la mâchoire en 0, 0 ; o = ouverture
  const angler = (ctx, r, o, lx, ly) => {
    const up = -o * 0.5, lo = o * 0.62;
    K.shape(ctx, r, [[-350, -214], [-270, -330], [-170, -300], [-150, -232]], YELLOW, 6); K.line(ctx, r, [[-300, -226], [-262, -300]], 3, INK, 0.3); K.line(ctx, r, [[-240, -232], [-210, -292]], 3, INK, 0.3);     // la nageoire du dos
    K.shape(ctx, r, [[-460, -190], [-150, -236], [-10, -170], [40, -40], [30, 40], [-30, 170], [-200, 236], [-460, 210]], MAROON, 8);                                                                      // la tête, énorme
    [[-330, -60], [-250, 40], [-340, 110], [-200, -110]].forEach(q => K.line(ctx, r, K.ellipsePts(q[0], q[1], 34, 34, 6, -1.2, 1.2), 3.5, INK, 0.4));
    K.shape(ctx, r, [[-250, 60], [-330, 130], [-250, 150], [-200, 100]], YELLOW, 5);                                                                                                                          // la nageoire du flanc
    horn(ctx, r, -120, -226, 1.0, -1);
    if (o > 0.08) K.shape(ctx, r, [[-30, -10], [Math.cos(up) * 240, Math.sin(up) * 240 - 10], [Math.cos(lo) * 250, Math.sin(lo) * 250 + 40], [-30, 40]], '#3a1218', 4);                                      // le fond de la gueule
    at(ctx, 0, 0, lo, 1, () => { for (let x = 30; x <= 236; x += 30) { const h = 70 + ((x * 7) % 3) * 24; K.shape(ctx, r, [[x - 9, 28], [x + 2, 28 - h], [x + 10, 28]], CREAM, 3.5); }
      K.shape(ctx, r, [[-50, 20], [240, 24], [268, 60], [170, 120], [-40, 110]], MAROON, 7); });
    at(ctx, 0, 0, up, 1, () => { for (let x = 44; x <= 226; x += 30) { const h = 56 + ((x * 5) % 3) * 20; K.shape(ctx, r, [[x - 9, -8], [x + 1, -8 + h], [x + 10, -8]], CREAM, 3.5); }
      K.shape(ctx, r, [[-40, -80], [150, -96], [236, -56], [250, -12], [-30, -2]], MAROON, 7); });
    slit(ctx, r, -64, -124, 40, 1, 8); K.line(ctx, r, [[-112, -176], [-14, -152]], 9, INK, 0.4);
    // la tige et sa lanterne
    const st = spl([[-30, -190], [20, -290], [lx * 0.6, ly - 60], [lx, ly]]); K.line(ctx, r, st, 10, INK, 0.5); K.line(ctx, r, st, 4, MAROON, 0.5); lantern(ctx, r, lx, ly, 1);
  };
  H.poisson_abysse = (ctx, f, r) => {
    const gone = key(f, [[14, 1], [19, 0]]), na = key(f, [[0, 0.3], [3, 0.72], [11, 0.72], [14, 0]]);
    // le noir d'où il sort
    fade(ctx, na, () => K.shape(ctx, r, [[-10, 170], [120, 200], [214, 300], [246, 470], [214, 640], [120, 740], [-10, 770]], SHADE, 0));
    // les trous d'aiguille, en deux rangées
    if (f >= 10) fade(ctx, gone, () => { for (let i = 0; i < 7; i++) { K.blob(ctx, r, 232 + i * 30, 436 + ((i * 7) % 3) * 5, 6, 9, INK, 0); K.blob(ctx, r, 222 + i * 30, 508 - ((i * 5) % 3) * 5, 6, 9, INK, 0); }
      [[262, 0], [352, 1]].forEach(q => { const L = key(f, [[10, 6], [18, 90 + q[1] * 30]]); K.line(ctx, r, [[q[0], 514], [q[0] + 2, 514 + L]], 9, INK, 0.4); K.line(ctx, r, [[q[0], 514], [q[0] + 2, 512 + L]], 4.5, HOT, 0.4); }); });
    if (f <= 4) { const lx = key(f, [[0, 70], [3, 262], [4, 300]]), ly = 420 + 14 * Math.sin(f * 1.4);
      const st = spl([[-20, 330], [lx * 0.5, 300], [lx - 20, ly - 50], [lx, ly]]); K.line(ctx, r, st, 10, INK, 0.5); K.line(ctx, r, st, 4, MAROON, 0.5); lantern(ctx, r, lx, ly, 1);
      if (f >= 2) { slit(ctx, r, 96, 440, 34, key(f, [[2, 0.2], [3, 0.7], [4, 1]]), 6); if (f >= 3) for (let i = 0; i < 6; i++) fade(ctx, 0.85, () => K.shape(ctx, r, [[120 + i * 18, 520 + i * 5], [128 + i * 18, 566 + i * 4], [137 + i * 18, 522 + i * 5]], CREAM, 3)); } }
    if (f >= 5 && f <= 12) { const hx = key(f, [[5, -70], [6, 196], [7, 190], [8, 204], [9, 196], [10, 120], [11, -90], [12, -420]]), o = key(f, [[5, 1.25], [6, 0], [9, 0.04], [10, 0.75], [12, 0.5]]), rot = f === 7 ? -0.06 : f === 8 ? 0.06 : f === 9 ? -0.03 : 0;
      at(ctx, hx, 474 + (f === 7 ? -6 : f === 8 ? 6 : 0), rot, 1, () => angler(ctx, r, o, 150 + (f === 6 ? 60 : 0), -250 + (f === 6 ? 60 : f % 2 ? 10 : -10))); }
    if (f === 5) streaks(ctx, r, 40, 474, 150, 5, 0, 50);
    if (f === 6) { star(ctx, r, 430, 474, 1.5, WATER); star(ctx, r, 430, 474, 0.8, CREAM); }
    if (f >= 6 && f <= 14) [[380, 0], [440, 1], [300, 2], [410, 3], [350, 4]].forEach((q, i) => { const g = f - 6 - i * 0.7; if (g < 0) return; const y = 560 - g * 52; if (y < 250) return; T.bubble(ctx, r, q[0] + Math.sin(g * 1.6 + i) * 12, y, 10 + (i % 3) * 5, key(f, [[6, 1], [14, 0.3]])); });
    if (f >= 6 && f <= 11) fade(ctx, key(f, [[6, 1], [11, 0.1]]), () => splat(ctx, r, CX + 40, CY, key(f, [[6, 1.3], [11, 3.0]]), WATER, 12));
    if (f >= 10 && f <= 16) fade(ctx, key(f, [[10, 1], [16, 0.1]]), () => splat(ctx, r, CX, CY, key(f, [[10, 1.2], [16, 2.8]]), HOT, 10));
  };
  INFO.poisson_abysse = { nom: 'La Lanterne des abysses', heros: 'poisson', quoi: 'une petite lumière se balance devant la carte ; derrière elle, la gueule d\'une baudroie surgit du noir et claque' };

  // La Marée noire : une vague d'encre, pleine d'yeux, se dresse plus haut que la carte et s'abat dessus.
  const blackWave = (ctx, r, x, h, base, eyes) => {
    K.shape(ctx, r, [[x - 600, base], [x - 600, base - h * 0.34], [x - 330, base - h * 0.52], [x - 150, base - h * 0.84], [x - 40, base - h], [x + 56, base - h * 0.96], [x + 104, base - h * 0.8], [x + 78, base - h * 0.66], [x + 30, base - h * 0.74], [x - 4, base - h * 0.56], [x + 34, base - h * 0.28], [x + 70, base]], SHADE, 8);
    K.shape(ctx, r, [[x - 120, base - h * 0.78], [x - 30, base - h * 0.9], [x + 30, base - h * 0.74], [x - 4, base - h * 0.56], [x + 20, base - h * 0.3], [x - 60, base - h * 0.4]], DARK2, 0);
    [0.22, 0.42].forEach(t => K.line(ctx, r, [[x - 520, base - h * t], [x - 300, base - h * (t + 0.12)], [x - 140, base - h * (t + 0.28)]], 3.5, GRAY, 1.5));
    [[-150, 0.86, 22], [-90, 0.95, 26], [-30, 1.01, 28], [36, 0.98, 24], [86, 0.84, 20], [80, 0.7, 14]].forEach(q => K.blob(ctx, r, x + q[0], base - h * q[1], q[2], q[2] * 0.8, CREAM, 4));
    (eyes || []).forEach(q => slit(ctx, r, x + q[0], base - h * q[1], q[2], q[3] === undefined ? 1 : q[3], 4));
  };
  const fishbone = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot, k, () => { K.line(ctx, r, [[-40, 0], [36, 0]], 9, INK, 0.3); K.line(ctx, r, [[-40, 0], [36, 0]], 4, CREAM, 0.3); [-24, -8, 8, 24].forEach(q => { K.line(ctx, r, [[q, -15], [q, 15]], 8, INK, 0.2); K.line(ctx, r, [[q, -14], [q, 14]], 3.5, CREAM, 0.2); });
    K.shape(ctx, r, [[36, -15], [64, 0], [36, 15]], CREAM, 4); K.shape(ctx, r, [[-40, 0], [-62, -16], [-56, 0], [-62, 16]], CREAM, 4); });
  H.poisson_maree = (ctx, f, r) => {
    const base = CB + 70, gone = key(f, [[13, 1], [19, 0]]);
    if (f <= 5) { const x = key(f, [[0, -30], [2, 100], [4, 214], [5, 250]]), h = key(f, [[0, 280], [3, 500], [5, 610]]); blackWave(ctx, r, x, h, base, [[-250, 0.3, 26, key(f, [[0, 0], [2, 1]])], [-130, 0.52, 32, key(f, [[1, 0], [3, 1]])], [-320, 0.12, 20, key(f, [[2, 0], [4, 1]])]]);
      if (f >= 3) streaks(ctx, r, x - 20, base - h - 30, 120, 3, 0.5, 26); }
    if (f === 6) { blackWave(ctx, r, 344, 330, base, [[-200, 0.4, 28, 1], [-90, 0.66, 30, 1]]); star(ctx, r, 330, 380, 2.1, SHADE); star(ctx, r, 330, 380, 1.1, CREAM); }
    if (f === 7) star(ctx, r, 330, 400, 1.2, CREAM);
    if (f >= 6 && f <= 11) fade(ctx, key(f, [[6, 1], [9, 1], [11, 0]]), () => [[-2.7, 1], [-2.2, 1.2], [-1.8, 0.9], [-1.3, 1.3], [-0.8, 1.0], [-0.4, 1.2], [-2.0, 0.8], [-1.0, 0.8], [-1.55, 1.5]].forEach((q, i) => { const d = 150 + (f - 6) * 48 * q[1]; K.blob(ctx, r, 330 + Math.cos(q[0]) * d, 380 + Math.sin(q[0]) * d + (f - 6) * (f - 6) * 9, 12 + (i % 3) * 4, 15 + (i % 3) * 4, SHADE, 4); }));
    if (f >= 7 && f <= 12) fishbone(ctx, r, 330 + (f - 7) * 30, 300 - (f - 7) * 60 + (f - 7) * (f - 7) * 14, (f - 7) * 0.9, 1.0);
    if (f >= 7) fade(ctx, gone, () => {
      // l'encre retombe en filets, la flaque noire garde deux yeux ouverts, puis se retire
      const lv = key(f, [[7, 190], [9, 140], [13, 80], [19, 30]]), env = x => Math.max(0, Math.sin(Math.PI * (x - 120) / 400));
      for (let i = 0; i < 6; i++) { const x = 218 + i * 41, top = key(f, [[7, CT + 10], [10, CT + 110], [14, CB - 170]]) + ((i * 37) % 5) * 14, bot = CB - lv * env(x) + 10;
        if (bot - top < 30) continue; const pts = [[x, top], [x + 7 * Math.sin(f + i), (top * 2 + bot) / 3], [x - 6 * Math.sin(f + i), (top + bot * 2) / 3], [x + 2, bot]];
        K.line(ctx, r, pts, 16, INK, 1.5); K.line(ctx, r, pts, 9, SHADE, 1.5); K.blob(ctx, r, x, top, 9, 8, SHADE, 3); }
      const pool = [[100, CB + 40]]; for (let k = 0; k <= 16; k++) { const x = 110 + k * 26; pool.push([x, CB - lv * env(x) + 6 * Math.sin(k * 1.3 + f)]); } pool.push([540, CB + 40]);
      K.shape(ctx, r, pool, SHADE, 7); K.line(ctx, r, pool.slice(3, 15).map(q => [q[0], q[1] + 24 + lv * 0.12]), 3, GRAY, 1.5);
      [[170, 0.6], [230, 0.9], [300, 1], [370, 0.9], [440, 0.6]].forEach((q, i) => K.blob(ctx, r, q[0], CB - lv * env(q[0]) - 4 + (i % 2) * 6, 22 * q[1], 13 * q[1], CREAM, 4));
      if (lv > 60) { const bl = f === 11 || f === 15 ? 0.1 : 1; slit(ctx, r, 280, CB - lv * 0.42 + 26, 17, bl, 3); slit(ctx, r, 366, CB - lv * 0.42 + 30, 17, bl, 3); } });
    if (f >= 8 && f <= 16) [[250, 0], [390, 1], [320, 2]].forEach((q, i) => { const g = f - 8 - i; if (g < 0) return; const y = 600 - g * 56; if (y < CT) return; fade(ctx, key(f, [[8, 1], [16, 0.3]]), () => ringLine(ctx, r, q[0] + Math.sin(g * 1.7 + i) * 10, y, 11 + (i % 2) * 6, 11 + (i % 2) * 6, 3, HOT)); });
  };
  INFO.poisson_maree = { nom: 'La Marée noire', heros: 'poisson', quoi: 'une vague d\'encre pleine d\'yeux se dresse plus haut que la carte, s\'abat dessus et la laisse dégoulinante' };

  // ============================== CHIEN ==============================
  // la tête du chien révélé, de profil, tournée vers la droite : charnière de la mâchoire en 0, 0 ; o = ouverture
  const hellHead = (ctx, r, o) => {
    K.shape(ctx, r, [[-120, -60], [-30, 20], [-50, 150], [-560, 118], [-570, 22]], GRAY, 7);                                  // le cou, qui sort de la gauche
    K.shape(ctx, r, [[-160, -40], [-112, -26], [-124, 160], [-176, 150]], MAROON, 6);                                         // le collier
    [-10, 40, 90, 136].forEach(y => K.shape(ctx, r, [[-166, y - 12], [-198, y], [-168, y + 12]], YELLOW, 3.5));
    horn(ctx, r, -110, -160, 1.3, -1); horn(ctx, r, -20, -172, 1.3, 1);
    K.blob(ctx, r, -60, -84, 122, 100, GRAY, 7);                                                                             // le crâne
    const lo = o * 0.55, up = -o * 0.42, rp = (x, y, a) => [x * Math.cos(a) - y * Math.sin(a), x * Math.sin(a) + y * Math.cos(a)];
    if (o > 0.05) { K.shape(ctx, r, [[-20, -6], rp(200, -4, up), rp(170, 10, lo)], '#3a1218', 4); at(ctx, 0, 0, lo, 1, () => K.blob(ctx, r, 104, -4, 46, 14, HOT, 4)); }
    at(ctx, 0, 0, lo, 1, () => {
      for (let x = 40; x <= 130; x += 22) K.shape(ctx, r, [[x - 9, 2], [x, -20], [x + 9, 2]], CREAM, 2.5);
      K.shape(ctx, r, [[144, 2], [156, -40], [168, 2]], CREAM, 3);
      K.shape(ctx, r, [[-24, -4], [150, 0], [180, 12], [166, 42], [20, 52], [-30, 32]], GRAY, 6);
    });
    at(ctx, 0, 0, up, 1, () => {
      for (let x = 34; x <= 150; x += 22) K.shape(ctx, r, [[x - 9, -6], [x, 16], [x + 9, -6]], CREAM, 2.5);
      K.shape(ctx, r, [[164, -6], [176, 40], [188, -6]], CREAM, 3);
      K.shape(ctx, r, [[-50, -70], [140, -76], [204, -62], [222, -30], [206, -6], [-30, -4]], GRAY, 7);
      K.blob(ctx, r, 150, -30, 52, 22, CREAM, 0);
      [[140, -26], [158, -18], [176, -28]].forEach(q => K.blob(ctx, r, q[0], q[1], 2.8, 2.8, INK, 0));
      K.blob(ctx, r, 212, -54, 22, 18, INK, 0); K.blob(ctx, r, 206, -60, 6, 4, CREAM, 0);
    });
    K.blob(ctx, r, 4, -116, 40, 36, DARK, 4); slit(ctx, r, 8, -116, 22, 1, 3);                                              // l'œil fendu dans sa tache sombre
    K.line(ctx, r, [[-30, -156], [40, -134]], 8, INK, 0.3);
    K.shape(ctx, r, [[-70, -170], [-140, -160], [-180, -64], [-158, -4], [-118, -26], [-98, -110]], MAROON, 6);             // l'oreille
  };
  // Cerbère : trois têtes sortent l'une au-dessus de l'autre et mordent chacune à son tour.
  H.chien_cerbere = (ctx, f, r) => {
    const HY = [352, 474, 596], B = [8, 6, 10], K2 = 0.55, HX = 272, gone = key(f, [[15, 1], [19, 0]]);
    // les trois rangées de trous
    HY.forEach((y, j) => { if (f >= 14) fade(ctx, gone, () => { for (let i = 0; i < 6; i++) { const big = i === 5; K.blob(ctx, r, HX + 22 + i * 16 + (big ? 6 : 0), y - 10, big ? 8 : 5, big ? 10 : 7, INK, 0); if (i < 5) K.blob(ctx, r, HX + 26 + i * 16, y + 10, 5, 7, INK, 0); }
      const L = key(f, [[14, 6], [19, 44]]); K.line(ctx, r, [[HX + 108, y - 4], [HX + 109, y - 4 + L]], 5, INK, 0.3); K.line(ctx, r, [[HX + 108, y - 4], [HX + 109, y - 6 + L]], 2.5, HOT, 0.3); }); });
    const head = j => { const b = B[j], y = HY[j];
      const x = key(f, [[0, -170 - j * 20], [2, 50], [b - 1, 36], [b, HX], [13, HX], [14, 190], [15, 30], [16, -260]]), o = key(f, [[0, 0.4], [2, 0.85], [b - 1, 1.15], [b, 0], [13, 0.02], [14, 0.6], [16, 0.3]]);
      const sh = f >= 11 && f <= 13 && f >= b ? [-0.08, 0.08, -0.05][f - 11] : (f === b + 1 ? -0.05 : 0);
      if (f === b) star(ctx, r, x + 128, y, 1.15, j === 2 ? HOT : YELLOW);
      if (f === b - 1) streaks(ctx, r, x - 60, y - 20, 120, 3, 0, 26);
      if (f <= 16) at(ctx, x, y + (f >= 11 && f <= 13 ? [-4, 4, -2][f - 11] : 0), sh, K2, () => hellHead(ctx, r, o)); };
    head(0); head(2); head(1);
    if (f === 10) { star(ctx, r, CX + 50, CY, 1.6, YELLOW); }
    if (f >= 11 && f <= 13) [[208, 296, -0.5], [432, 290, 0.5], [212, 656, 0.5], [436, 660, -0.5]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => { K.line(ctx, r, [[-22, -8], [22, -8]], 5, INK, 0.3); K.line(ctx, r, [[-14, 8], [14, 8]], 5, INK, 0.3); }));
    if (f >= 10 && f <= 16) fade(ctx, key(f, [[10, 1], [16, 0.1]]), () => splat(ctx, r, CX + 40, CY, key(f, [[10, 1.3], [16, 3.0]]), HOT, 12));
  };
  INFO.chien_cerbere = { nom: 'Cerbère', heros: 'chien', quoi: 'trois têtes cornues sortent l\'une au-dessus de l\'autre, mordent chacune à son tour, secouent ensemble et lâchent' };

  // L'Os du Jugement : un os énorme arrive en tournoyant et s'abat sur la carte comme une massue.
  const bone = (ctx, r, L, w) => { [[-1, -1], [-1, 1], [1, -1], [1, 1]].forEach(q => K.blob(ctx, r, q[0] * L / 2, q[1] * w * 0.6, w * 0.78, w * 0.74, CREAM, 6));
    K.shape(ctx, r, [[-L / 2, -w / 2], [L / 2, -w / 2], [L / 2, w / 2], [-L / 2, w / 2]], CREAM, 6); ctx.fillStyle = CREAM; ctx.fillRect(-L / 2 - w * 0.5, -w / 2 + 3, L + w, w - 6);
    K.line(ctx, r, [[-L * 0.3, -w * 0.18], [L * 0.2, -w * 0.2]], 3, INK, 0.3); K.line(ctx, r, [[-L * 0.1, w * 0.18], [L * 0.32, w * 0.16]], 3, INK, 0.3); };
  H.chien_os = (ctx, f, r) => {
    const P = [[-70, 60, 0.3, 0.8], [20, 80, 1.9, 0.85], [110, 110, 3.5, 0.9], [200, 140, 5.1, 0.95], [280, 150, 6.4, 1], [300, 170, 5.5, 1.06], [320, 470, 6.1, 1.1], [330, 392, 6.4, 1.0], [356, 320, 7.0, 0.95], [410, 240, 7.9, 0.85], [480, 160, 8.9, 0.75], [570, 70, 9.9, 0.65]];
    const gone = key(f, [[14, 1], [19, 0]]);
    if (f >= 2 && f <= 5) fade(ctx, key(f, [[2, 0.15], [5, 0.45]]), () => K.blob(ctx, r, CX, CY, key(f, [[2, 60], [5, 200]]), key(f, [[2, 20], [5, 50]]), SHADE, 0));
    if (f >= 6) fade(ctx, gone, () => { cracks(ctx, r, CX, CY, key(f, [[6, 120], [8, 190]]), 8, 0.2); K.line(ctx, r, [[CL + 14, CY + 34], [CX, CY + 4], [CR - 14, CY - 30]], 30, INK, 0.8); K.line(ctx, r, [[CL + 30, CY + 30], [CX, CY + 4], [CR - 30, CY - 26]], 10, MAROON, 0.8); });
    if (f >= 1 && f <= 4) fade(ctx, 0.8, () => K.line(ctx, r, K.ellipsePts(P[f][0], P[f][1], 150, 150, 8, P[f][2] + 0.5, P[f][2] + 1.9), 6, INK, 0.5));
    if (f === 5) streaks(ctx, r, 280, 40, 120, 4, 1.5, 40);
    if (f === 6) { streaks(ctx, r, 310, 280, 200, 5, 1.52, 44); star(ctx, r, CX, CY, 2.4, YELLOW); star(ctx, r, CX, CY, 1.2, CREAM); ringLine(ctx, r, CX, CY, 170, 140, 8, CREAM); }
    if (f === 7) { star(ctx, r, CX, CY, 1.5, YELLOW); ringLine(ctx, r, CX, CY, 240, 200, 6, CREAM); }
    if (f === 8) ringLine(ctx, r, CX, CY, 300, 250, 4, CREAM);
    if (f >= 6 && f <= 12) [[-2.6, 0], [-1.9, 1], [-1.2, 2], [-0.5, 3], [0.3, 4], [2.6, 5]].forEach((q, i) => { const g = f - 6, d = 110 + g * (36 + i * 5); fade(ctx, key(f, [[6, 1], [10, 1], [12, 0]]), () => chunk(ctx, r, CX + Math.cos(q[0]) * d, CY + Math.sin(q[0]) * d + g * g * 5, 1, q[1] + g * 0.7, i % 2 ? CREAM : GRAY)); });
    if (f >= 6) dust(ctx, r, CX, CB - 6, key(f, [[6, 1], [14, 2.2]]), key(f, [[6, 0.9], [10, 0.6], [15, 0]]));
    if (f <= 11) { const p = P[f]; at(ctx, p[0], p[1], p[2], p[3], () => { if (f === 6) ctx.scale(1.06, 0.92); bone(ctx, r, 400, 56); }); }
    // sonné : trois étoiles et un petit os tournent au-dessus de la carte
    if (f >= 8 && f <= 17) fade(ctx, key(f, [[8, 1], [15, 1], [17, 0]]), () => { for (let i = 0; i < 4; i++) { const a = f * 0.8 + i * Math.PI / 2, x = CX + Math.cos(a) * 120, y = 250 + Math.sin(a) * 30; if (i === 3) at(ctx, x, y, a * 2, 0.16, () => bone(ctx, r, 300, 60)); else { const pts = []; for (let q = 0; q < 10; q++) { const b = a + q / 10 * Math.PI * 2, d = q % 2 ? 9 : 22; pts.push([x + Math.cos(b) * d, y + Math.sin(b) * d]); } K.shape(ctx, r, pts, YELLOW, 3.5); } } });
  };
  INFO.chien_os = { nom: 'L\'Os du Jugement', heros: 'chien', quoi: 'un os énorme arrive en tournoyant et s\'abat sur la carte comme une massue ; elle en reste sonnée' };

  window.revealedHitNames = Object.keys(H);
  window.revealedHitInfo = INFO;
  window.revealedHitSize = [640, 800]; window.revealedHitFrames = 20; window.revealedHitImpact = I; window.revealedHitFps = 15;
  // Ces coups sont gros : une queue, un cou, une vague sortent du cadre. Pour qu'ils ne soient pas coupés net au bord de l'image (en jeu, ce bord
  // tombe au milieu de la carte voisine), chaque image est dessinée à part puis ses quatre bords sont fondus (90 px du côté d'où vient le coup, 60 ailleurs).
  let OFF = null;
  window.drawRevealedHit = function (ctx, name, f, seed) { const fn = H[name]; if (!fn) return false;
    if (!OFF) { OFF = document.createElement('canvas'); OFF.width = 640; OFF.height = 800; }
    const o = OFF.getContext('2d'); o.clearRect(0, 0, 640, 800); o.save(); o.lineJoin = 'round'; fn(o, f, K.rnd((seed || 29) + (f % 3) * 17)); o.restore();
    o.save(); o.globalCompositeOperation = 'destination-out';
    [[0, 0, 90, 0, 0, 0, 90, 800], [640, 0, 580, 0, 580, 0, 60, 800], [0, 0, 0, 60, 0, 0, 640, 60], [0, 800, 0, 740, 0, 740, 640, 60]].forEach(q => { const g = o.createLinearGradient(q[0], q[1], q[2], q[3]);
      g.addColorStop(0, 'rgba(0,0,0,1)'); g.addColorStop(0.5, 'rgba(0,0,0,0.5)'); g.addColorStop(1, 'rgba(0,0,0,0)'); o.fillStyle = g; o.fillRect(q[4], q[5], q[6], q[7]); });
    o.restore(); ctx.drawImage(OFF, 0, 0); return true; };
})();
