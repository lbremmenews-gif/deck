// strikesanges.js : un coup propre à chaque ange (Loïc, 24 décembre : « l'épouvantail met des coups de main, il devrait mettre un truc
// particulier par rapport au fait que c'est un épouvantail »). Avant, vingt-deux anges se partageaient la main, le rayon, la corde, l'étoile…
// À charger après cards.js et strikes.js : les coups s'ajoutent à window.strikeNames, window.strikeInfo et window.drawStrike.
// Même repère que strikes.js : 640 x 800, fond transparent, carte visée x 195..445 et y 275..665, impact à l'image 5.
// Chaque coup sort de la carte de l'ange (cards.js) : ce qu'il tient, ce qu'il est, ou ce que dit sa règle.
(function () {
  const K = window.inkKit, T = window.strikeKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, BLUE = K.BLUE, YELLOW = K.YELLOW, GREEN = K.GREEN, FLESH = K.FLESH;
  const { at, fade, key, star, dust, cracks, splat, streaks, CX, CY, CT, CB, ASH } = T;
  const DARK = '#45414f', STEEL = '#cfd5df', GLASS = '#e4ecf1';
  const TAU = Math.PI * 2, cos = Math.cos, sin = Math.sin;
  // un trait de couleur cerné d'encre
  const cord = (ctx, r, pts, w, col, amp) => { K.line(ctx, r, pts, w + 9, INK, amp === undefined ? 0.5 : amp); K.line(ctx, r, pts, w, col, amp === undefined ? 0.5 : amp); };
  const halo = (ctx, r, x, y, w) => K.ring(ctx, r, x, y, w, w * 0.24, w * 0.76, w * 0.12, YELLOW, 5);
  // une langue de feu, pied en (x, y), qui penche avec l'image
  const flame = (ctx, r, x, y, h, f, lean) => { const w = h * 0.34, d = (lean || 0) + sin(f * 2.1 + x) * h * 0.12;
    K.shape(ctx, r, [[x - w, y], [x - w * 1.1, y - h * 0.36], [x - w * 0.3 + d * 0.5, y - h * 0.66], [x + d, y - h], [x + w * 0.5 + d * 0.4, y - h * 0.56], [x + w * 1.1, y - h * 0.3], [x + w, y]], RED, 6);
    K.shape(ctx, r, [[x - w * 0.5, y - 2], [x - w * 0.4, y - h * 0.3], [x + d * 0.5, y - h * 0.58], [x + w * 0.5, y - h * 0.26], [x + w * 0.5, y - 2]], YELLOW, 0); };
  // des morceaux qui partent en gerbe : draw(i, x, y, angle)
  const burst = (n, x, y, d0, v, g, k, draw) => { for (let i = 0; i < n; i++) { const a = i / n * TAU + 0.35 + ((i * 37) % 11) * 0.03, d = d0 + k * (v + ((i * 29) % 7) * v * 0.12); draw(i, x + cos(a) * d, y + sin(a) * d * 0.86 + g * k * k, a); } };

  // ---------- L'Épouvantail : un corbeau se pose sur la carte, la fourche tombe, la paille vole, il s'enfuit ----------
  function pitchfork(ctx, r) {   // dents en bas, pointe du milieu en (0, 0)
    cord(ctx, r, [[0, -170], [6, -420], [0, -760]], 17, YELLOW);
    [[-1, -8], [1, -8]].forEach(q => cord(ctx, r, [[0, -186], [q[0] * 52, -182], [q[0] * 78, -140], [q[0] * 80, q[1] - 34]], 10, STEEL));
    cord(ctx, r, [[0, -190], [0, -34]], 10, STEEL);
    [-80, 0, 80].forEach(x => K.shape(ctx, r, [[x - 13, -46], [x + 13, -46], [x, x ? -4 : 6]], STEEL, 5));
    [-196, -212, -228].forEach(y => K.line(ctx, r, [[-13, y], [13, y + 5]], 5, INK, 0.3));
  }
  function crow(ctx, r, x, y, k, wing, dir) {   // wing : null perché, sinon -1 (ailes basses) à 1 (ailes hautes)
    at(ctx, x, y, 0, k, () => { ctx.scale(dir || 1, 1);
      if (wing !== null) { [[-1, -8], [1, 12]].forEach(q => K.shape(ctx, r, [[q[1], -6], [q[1] + q[0] * 44 - 20, -30 - wing * 74], [q[1] + q[0] * 74 - 34, -24 - wing * 108], [q[1] + q[0] * 66 - 40, 6 - wing * 60], [q[1] + q[0] * 40 - 42, 6 - wing * 34], [q[1] - 26, 14]], INK, 4)); }
      K.shape(ctx, r, [[-92, 26], [-40, -16], [6, -34], [40, -32], [46, -8], [22, 22], [-30, 32]], INK, 4);
      if (wing === null) { K.line(ctx, r, [[-56, 14], [-20, 2], [14, 4]], 3, ASH, 0.5); [-6, 12].forEach(q => K.line(ctx, r, [[q, 26], [q + 2, 48]], 6, YELLOW, 0.2)); }
      K.blob(ctx, r, 40, -36, 26, 23, INK, 3); K.shape(ctx, r, [[60, -46], [112, -30], [60, -22]], YELLOW, 4.5); K.blob(ctx, r, 46, -40, 7.5, 7.5, RED, 0); K.blob(ctx, r, 47, -40, 2.6, 2.6, CREAM, 0);
    });
  }
  T.add('fourche', { nom: 'La Fourche', quoi: 'la fourche de l\'Épouvantail embroche la carte, la paille vole et le corbeau qui s\'était posé là s\'enfuit' }, (ctx, f, r) => {
    const tip = key(f, [[0, 40], [2, 190], [3, 150], [4, 90], [5, 590], [15, 590]]), rot = 0.17, wob = f === 5 ? 0.05 : f === 6 ? -0.045 : f === 7 ? 0.03 : f === 8 ? -0.015 : 0;
    if (f <= 4) fade(ctx, 0.1 + 0.07 * f, () => [-80, 0, 80].forEach(x => K.blob(ctx, r, CX + x, CY + 70, 15 + f * 2, 11 + f, INK, 0)));
    if (f === 4) streaks(ctx, r, CX + 60, -40, 150, 4, Math.PI / 2 + rot, 60);
    if (f >= 5) { cracks(ctx, r, CX, 596, 1.3, key(f, [[5, 1], [9, 1], [13, 0]])); dust(ctx, r, CX, CB - 6, key(f, [[5, 0.8], [11, 1.7]]), key(f, [[5, 0.6], [12, 0]])); }
    const a = key(f, [[0, 1], [9, 1], [13, 0]]);
    fade(ctx, a, () => at(ctx, CX, tip, rot + wob, 1.12, () => { pitchfork(ctx, r); }));
    // la paille : gros brins cernés d'encre, en gerbe
    if (f >= 5) fade(ctx, key(f, [[5, 1], [10, 1], [14, 0]]), () => { burst(26, CX, CY + 40, 50, 36, 1.5, f - 5, (i, x, y, an) => { const t = an + (f - 5) * (i % 2 ? 0.22 : -0.2), l = 26 + (i * 13) % 22; cord(ctx, r, [[x - cos(t) * l, y - sin(t) * l], [x + 3, y - 3], [x + cos(t) * l, y + sin(t) * l]], 6, i % 5 === 0 ? CREAM : YELLOW, 0.4); }); });
    if (f >= 6) fade(ctx, key(f, [[6, 1], [11, 1], [15, 0]]), () => { for (let i = 0; i < 11; i++) { const x = 208 + i * 23, l = 34 + (i * 17) % 30; cord(ctx, r, [[x, CB - 4], [x + (i % 3 - 1) * 14, CB - 4 - l]], 5, YELLOW, 0.3); } });
    if (f === 5 || f === 6) { star(ctx, r, CX - 150, 560, f === 5 ? 1.15 : 0.85, RED); star(ctx, r, CX + 156, 600, f === 5 ? 1.1 : 0.8, YELLOW); }
    if (f <= 4) crow(ctx, r, [150, 214, 232, 232, 232][f], [96, 196, 226, 226, 218][f], 1.25, f === 0 ? 0.9 : f === 1 ? -0.8 : f === 4 ? 0.5 : null, 1);
    if (f >= 5 && f <= 13) { const u = f - 5; crow(ctx, r, 224 - u * 15, 176 - u * 13 + (u % 2) * 10, 1.25, [1, -1.1, 1, -1.1, 0.9, -1, 0.9, -1, 0.8][u], -1); if (u <= 5) [[-40, 60], [24, 86], [-8, 120]].forEach((q, i) => at(ctx, 220 + q[0] - u * 4, 170 + q[1] + u * 16, 0.6 + u * 0.3 + i, 1, () => K.shape(ctx, r, [[-20, 0], [0, -7], [20, 0], [0, 7]], INK, 2))); }
  });

  // ---------- Le Choriste : une note tenue, avec sa bouche ouverte, qui tombe de tout son poids ----------
  T.add('note', { nom: 'La Note', quoi: 'la note que tient le Choriste tombe de la portée et écrase la carte en chantant' }, (ctx, f, r) => {
    const y = key(f, [[0, 60], [2, 150], [3, 130], [4, 100], [5, 560], [8, 548], [11, 400], [13, 120], [14, -220]]), sq = f === 5 ? 0.22 : f === 6 ? 0.08 : 0;
    // la portée ondule d'un bord à l'autre et casse sous la note
    fade(ctx, key(f, [[0, 0.5], [2, 1], [8, 1], [12, 0]]), () => { for (let i = 0; i < 5; i++) { const pts = []; for (let j = 0; j <= 12; j++) { const x = 20 + j * 50, dip = f >= 5 ? Math.max(0, 1 - Math.abs(x - CX) / 210) * key(f, [[5, 250], [7, 210], [12, 150]]) : 0; pts.push([x, 186 + i * 27 + sin(j * 0.8 + f * 0.9) * 10 + dip]); } K.line(ctx, r, pts, 5.5, INK, 0.6); } });
    if (f <= 4) fade(ctx, 0.1 + 0.06 * f, () => K.blob(ctx, r, CX, CY + 90, 90 + 10 * f, 40 + 5 * f, INK, 0));
    if (f === 4) streaks(ctx, r, CX, -10, 120, 5, Math.PI / 2, 50);
    if (f >= 5) { cracks(ctx, r, CX, CB - 8, 1.5, key(f, [[5, 1], [9, 1], [13, 0]])); dust(ctx, r, CX, CB - 8, key(f, [[5, 0.9], [11, 1.9]]), key(f, [[5, 0.8], [12, 0]])); }
    if (f >= 5 && f <= 10) [0, 1, 2].forEach(i => { const R = 130 + (f - 5) * 44 + i * 40; fade(ctx, 1 - (f - 5) * 0.17, () => [[-0.6, 0.6], [Math.PI - 0.6, Math.PI + 0.6]].forEach(q => K.line(ctx, r, K.ellipsePts(CX, 560, R, R * 0.86, 10, q[0], q[1]), 11 - i * 2, i === 1 ? RED : INK, 0.6))); });
    at(ctx, CX + (f === 6 ? 6 : f === 7 ? -5 : 0), y, f < 5 ? 0.06 * sin(f * 2) : 0, 1, () => {
      K.line(ctx, r, [[88, -10], [88, -330]], 24, INK, 0.5); K.shape(ctx, r, [[78, -336], [100, -336], [140, -268], [206, -224], [190, -130], [172, -192], [100, -246]], INK, 5);
      at(ctx, 0, 0, -0.16, 1, () => { K.blob(ctx, r, 0, 30 * sq, 116 * (1 + sq), 88 * (1 - sq), CREAM, 9);
        [-46, 46].forEach(x => { K.line(ctx, r, [[x - 20, -24], [x, -12], [x + 20, -24]], 6, INK, 0.4); K.blob(ctx, r, x * 1.36, 14, 14, 10, RED, 0); });
        const m = f >= 5 && f <= 9 ? 1.25 : 0.8; K.blob(ctx, r, 0, 34, 22 * m, 27 * m, INK, 4); K.blob(ctx, r, 0, 34 + 14 * m, 12 * m, 8 * m, RED, 0); });
      halo(ctx, r, -20, -112 + 40 * sq, 58);
    });
    if (f === 5 || f === 6) { star(ctx, r, 142, 596, f === 5 ? 1.2 : 0.9, YELLOW); star(ctx, r, 500, 604, f === 5 ? 1.2 : 0.9, RED); }
    if (f >= 5 && f <= 12) fade(ctx, key(f, [[5, 1], [9, 1], [12, 0]]), () => burst(7, CX, 500, 130, 26, 0.6, f - 5, (i, x, yy) => at(ctx, x, yy, (i % 2 ? 0.3 : -0.3) * (f - 4) * 0.5, 1.5, () => { K.blob(ctx, r, 0, 0, 12, 9, i % 3 ? INK : RED, 2); K.line(ctx, r, [[10, 0], [10, -36], [26, -28]], 5, i % 3 ? INK : RED, 0.2); })));
  });

  // ---------- Le Chérubin Jardinier : c'est une cisaille. Il taille tout à la même hauteur ----------
  function shears(ctx, r, open) {   // pivot en (0, 0), lames vers la gauche, anneaux rouges à droite
    [-1, 1].forEach(s => at(ctx, 0, 0, s * open, 1, () => { cord(ctx, r, [[0, 0], [70, -s * 30], [104, -s * 52]], 22, RED); K.ring(ctx, r, 172, -s * 78, 78, 54, 50, 30, RED, 7);
      K.shape(ctx, r, [[36, s * 22], [20, -s * 20], [-300, -s * 22], [-424, s * 6], [-320, s * 34], [-120, s * 40]], CREAM, 7.5); K.line(ctx, r, [[-20, s * 12], [-300, s * 10], [-390, s * 8]], 3, INK, 0.5); }));
    K.blob(ctx, r, 0, 0, 24, 24, YELLOW, 6); K.line(ctx, r, [[-11, -7], [11, 7]], 5, INK, 0.2);
  }
  T.add('cisailles', { nom: 'Les Cisailles', quoi: 'les grandes cisailles du Jardinier se referment et taillent la carte à la bonne hauteur' }, (ctx, f, r) => {
    const x = key(f, [[0, 900], [2, 600], [3, 584], [4, 490], [5, 446], [8, 452], [10, 580], [13, 1100]]), open = key(f, [[0, 0.2], [2, 0.5], [3, 0.58], [4, 0.5], [5, 0.0], [6, 0.05], [7, 0.0], [9, 0.24], [12, 0.4]]), y = CY - 70;
    if (f <= 4) fade(ctx, 0.25 + 0.12 * f, () => { for (let i = 0; i < 8; i++) K.line(ctx, r, [[172 + i * 38, y], [192 + i * 38, y]], 6, INK, 0.4); });
    if (f >= 5) fade(ctx, key(f, [[5, 1], [11, 1], [15, 0]]), () => { const g = key(f, [[5, 5], [7, 17], [12, 17]]); K.line(ctx, r, [[190, y + 5], [320, y - 3], [450, y + 4]], g + 15, INK, 1); K.line(ctx, r, [[196, y + 5], [320, y - 3], [444, y + 4]], g, RED, 0.8); });
    if (f <= 13) at(ctx, x, y, f === 6 ? 0.03 : f === 7 ? -0.02 : 0, 0.86, () => shears(ctx, r, open));
    if (f === 5 || f === 6) { star(ctx, r, CX - 20, y, f === 5 ? 1.7 : 1.2, CREAM); star(ctx, r, 118, y + 14, f === 5 ? 1.0 : 0.7, RED); }
    if (f >= 5 && f <= 14) fade(ctx, key(f, [[5, 1], [10, 1], [14, 0]]), () => burst(20, CX, y, 56, 26, 2.4, f - 5, (i, xx, yy, an) => at(ctx, xx, yy, an + (f - 5) * 0.3, 1 + (i % 3) * 0.25, () => { K.shape(ctx, r, [[-26, 0], [-6, -13], [26, 0], [-6, 13]], i % 5 === 0 ? RED : GREEN, 4.5); K.line(ctx, r, [[-20, 0], [18, 0]], 2.5, INK, 0.2); })));
    if (f >= 6) fade(ctx, key(f, [[6, 1], [12, 1], [15, 0]]), () => { for (let i = 0; i < 12; i++) K.shape(ctx, r, [[190 + i * 23, CB + 6], [198 + i * 23, CB - 18 - (i * 7) % 12], [206 + i * 23, CB + 6]], GREEN, 4); });
  });

  // ---------- Gabriel aux Mille Yeux : ses plumes à œil s'ouvrent tout autour, et tous regardent en même temps ----------
  T.add('mille_yeux', { nom: 'Les Mille Yeux', quoi: 'les plumes de Gabriel s\'ouvrent en cercle, chacune avec son œil, et tous les regards se croisent sur la carte' }, (ctx, f, r) => {
    const N = 12, look = f >= 4 && f <= 8;
    const pos = i => { const a = -Math.PI / 2 + i / N * TAU; return [CX + cos(a) * 236, 440 + sin(a) * 300, a]; };
    if (f >= 5 && f <= 9) { const w = key(f, [[5, 30], [6, 22], [8, 12], [9, 4]]);
      for (let i = 0; i < N; i++) { const p = pos(i), c = [CX, CY]; const dx = c[0] - p[0], dy = c[1] - p[1], L = Math.hypot(dx, dy), nx = -dy / L, ny = dx / L;
        K.shape(ctx, r, [[p[0] + nx * 5, p[1] + ny * 5], [c[0] + nx * w, c[1] + ny * w], [c[0] - nx * w, c[1] - ny * w], [p[0] - nx * 5, p[1] - ny * 5]], i % 2 ? YELLOW : RED, 4.5); } }
    for (let i = 0; i < N; i++) { const born = (i * 5 % N) / N * 3.2, o = f - born; if (o < 0) continue; const p = pos(i), out = key(f, [[9, 1], [11, 0.9], [14, 0]]), k = Math.min(1, 0.4 + o * 0.4) * (f === 5 ? 1.16 : f === 6 ? 1.06 : 1);
      fade(ctx, out, () => at(ctx, p[0], p[1], p[2] + Math.PI, k, () => { K.shape(ctx, r, [[-78, 0], [-50, -34], [10, -44], [62, -20], [78, 0], [62, 20], [10, 44], [-50, 34]], CREAM, 6); [-52, -34].forEach(x => K.line(ctx, r, [[x, -15], [x + 10, 0], [x, 15]], 3, INK, 0.3));
        at(ctx, 18, 0, -(p[2] + Math.PI), 1, () => K.almond(ctx, r, 0, 0, 36, 21, i % 3 ? BLUE : RED, 0, look ? 1 : 0, f >= 10 ? 0.1 : Math.min(1, o * 0.45))); })); }
    if (f === 5 || f === 6) { star(ctx, r, CX, CY, f === 5 ? 2 : 1.5, RED); star(ctx, r, CX, CY, f === 5 ? 1.1 : 0.8, CREAM); }
    if (f >= 7) fade(ctx, key(f, [[7, 1], [11, 1], [15, 0]]), () => { K.blob(ctx, r, CX, CY, 52, 46, INK, 0); [[-14, -60], [16, -104], [-6, -150]].forEach((q, i) => K.line(ctx, r, [[CX + q[0], CY + q[1] - (f - 7) * 9 + 26], [CX + q[0] + 14, CY + q[1] - (f - 7) * 9], [CX + q[0] - 4, CY + q[1] - (f - 7) * 9 - 22]], 7 - i, ASH, 1)); });
    if (f >= 5 && f <= 9) splat(ctx, r, CX, CY, key(f, [[5, 1.1], [9, 2.2]]), INK, 12);
  });

  // ---------- Le Delta : son fil à plomb. Le triangle regarde, le plomb tombe droit ----------
  function triangle(ctx, r, R, open, fill) {
    const P = (k, d) => [0, 1, 2].map(i => { const a = -Math.PI / 2 + i * TAU / 3; return [cos(a) * R * k, sin(a) * R * k + (d || 0)]; });
    K.shape(ctx, r, P(1.12), fill || YELLOW, 8); K.shape(ctx, r, P(0.78), CREAM, 5); K.almond(ctx, r, 0, R * 0.08, R * 0.44, R * 0.25, BLUE, 0, 1, open);
  }
  T.add('aplomb', { nom: 'L\'Aplomb', quoi: 'le Delta se penche au-dessus de la carte et lâche son fil à plomb, droit dedans' }, (ctx, f, r) => {
    const ty = key(f, [[0, -120], [2, 120], [9, 120], [12, -40], [14, -260]]), sw = f < 4 ? [0.3, -0.26, 0.18, -0.06][f] : f === 6 ? 0.03 : f === 7 ? -0.02 : 0, len = key(f, [[0, 60], [2, 90], [3, 80], [4, 50], [5, 292], [8, 292], [11, 160], [13, 80]]);
    if (f >= 2 && f <= 9) fade(ctx, f >= 5 ? 1 : 0.6, () => { for (let i = 0; i < 9; i++) { const a = -Math.PI - 0.1 + (Math.PI + 0.2) * i / 8, l = f === 5 ? 62 : 38; K.shape(ctx, r, [[CX + cos(a - 0.05) * 176, 130 + sin(a - 0.05) * 160], [CX + cos(a) * (176 + l), 130 + sin(a) * (160 + l)], [CX + cos(a + 0.05) * 176, 130 + sin(a + 0.05) * 160]], i % 2 ? CREAM : YELLOW, 4); } });
    if (f <= 4) fade(ctx, 0.12 + 0.07 * f, () => { K.line(ctx, r, [[CX, CT + 10], [CX, CB - 40]], 6 + f * 2, INK, 0.4); K.blob(ctx, r, CX, CY + 90, 40 - f * 5, 18, INK, 0); });
    if (f >= 5) { cracks(ctx, r, CX, 606, 1.6, key(f, [[5, 1], [9, 1], [13, 0]])); dust(ctx, r, CX, CB - 6, key(f, [[5, 0.8], [11, 1.8]]), key(f, [[5, 0.7], [12, 0]])); }
    if (f <= 13) { at(ctx, CX, ty + 54, sw, 1, () => { K.line(ctx, r, [[0, 0], [0, len]], 7, INK, 0.2); at(ctx, 0, len, 0, 1.2, () => { K.blob(ctx, r, 0, 4, 15, 12, YELLOW, 5); K.shape(ctx, r, [[-20, 14], [20, 14], [52, 58], [0, 176], [-52, 58]], YELLOW, 8); K.shape(ctx, r, [[-41, 82], [41, 82], [0, 176]], RED, 6); K.line(ctx, r, [[-46, 58], [46, 58]], 4, INK, 0.4); K.line(ctx, r, [[-18, 34], [-28, 54]], 5, CREAM, 0.2); }); });
      at(ctx, CX, ty, f === 6 ? 0.03 : 0, 1, () => triangle(ctx, r, 118, f >= 4 && f <= 8 ? 1.2 : 0.9)); }
    if (f === 5 || f === 6) { star(ctx, r, CX - 112, 596, f === 5 ? 1.4 : 1, RED); star(ctx, r, CX + 116, 590, f === 5 ? 1.3 : 0.9, YELLOW); }
    if (f >= 5 && f <= 9) splat(ctx, r, CX, 600, key(f, [[5, 1.1], [9, 2.4]]), INK, 12);
  });

  // ---------- Le Guetteur : il compte. Quatre coups de patte, et la barre en travers ----------
  T.add('compte', { nom: 'Le Compte', quoi: 'la patte du Guetteur griffe quatre barres sur la carte, puis la cinquième en travers' }, (ctx, f, r) => {
    const bars = [[238, 1], [292, 2], [348, 3], [402, 4]], a = key(f, [[0, 1], [11, 1], [15, 0]]);
    const gouge = (p0, p1, w, col) => { const mx = (p0[0] + p1[0]) / 2 + 5, my = (p0[1] + p1[1]) / 2, L = Math.hypot(p1[0] - p0[0], p1[1] - p0[1]), nx = -(p1[1] - p0[1]) / L, ny = (p1[0] - p0[0]) / L, q = k => [p0, [mx + nx * k, my + ny * k], p1, [mx - nx * k, my - ny * k]]; K.shape(ctx, r, q(w), INK, 7); K.shape(ctx, r, q(w * 0.45), col, 0); };
    fade(ctx, a, () => bars.forEach((b, i) => { if (f >= b[1]) gouge([b[0] + 6, 306 + (i % 2) * 10], [b[0] - 8, f === b[1] ? 560 : 636 - (i % 2) * 12], 13, CREAM); }));
    if (f >= 5) fade(ctx, a, () => gouge([168, 612], [482, 326], f === 5 ? 30 : 23, RED));
    if (f === 5 || f === 6) { star(ctx, r, CX, CY, f === 5 ? 1.8 : 1.2, YELLOW); star(ctx, r, 494, 318, f === 5 ? 1.1 : 0.8, RED); }
    if (f >= 5 && f <= 10) { splat(ctx, r, CX, CY, key(f, [[5, 1.3], [10, 2.7]]), INK, 14); dust(ctx, r, CX, CB, key(f, [[5, 0.7], [10, 1.5]]), key(f, [[5, 0.6], [10, 0]])); }
    // la patte de mouette, qui descend du haut
    const foot = [[250, 210], [232, 500], [286, 520], [342, 505], [396, 530], [508, 300], [540, 210], [548, 120], [552, 30], [556, -80]][f], rot = [0, 0, 0.05, 0, 0.05, 0.55, 0.4, 0.3, 0.2, 0.1][f];
    if (foot) at(ctx, foot[0], foot[1], rot, 1.25, () => { cord(ctx, r, [[0, -30], [16, -230], [6, -320], [20, -760]], 15, YELLOW); K.blob(ctx, r, 11, -262, 17, 20, YELLOW, 6);
      [[-66, 22], [0, 46], [64, 20]].forEach(q => { cord(ctx, r, [[0, -32], [q[0] * 0.6, q[1] - 26], q], 13, YELLOW); K.shape(ctx, r, [[q[0] - 9, q[1] - 4], [q[0] + 9, q[1] - 4], [q[0] * 1.08, q[1] + 26]], INK, 3); }); });
    if (f >= 1 && f <= 4) streaks(ctx, r, foot[0], foot[1] - 150, 80, 2, Math.PI / 2, 70);
  });

  // ---------- Le Luminaire : le projecteur s'allume et grille la carte ----------
  T.add('projecteur', { nom: 'Le Plein Feu', quoi: 'le projecteur du Luminaire descend, s\'allume d\'un coup et grille la carte sur place' }, (ctx, f, r) => {
    const y = key(f, [[0, -70], [2, 142], [10, 142], [13, -140]]), on = f >= 5 && f <= 9, sw = f <= 3 ? [0.22, -0.16, 0.1, -0.04][f] : f === 6 ? 0.04 : f === 7 ? -0.03 : 0;
    if (on) { const w = key(f, [[5, 208], [6, 176], [8, 160], [9, 60]]);
      K.shape(ctx, r, [[CX - 66, y + 40], [CX + 66, y + 40], [CX + w, 680], [CX - w, 680]], null, 8); fade(ctx, f === 5 ? 0.9 : 0.62, () => { K.shape(ctx, r, [[CX - 66, y + 40], [CX + 66, y + 40], [CX + w, 680], [CX - w, 680]], YELLOW, 0); K.shape(ctx, r, [[CX - 34, y + 50], [CX + 34, y + 50], [CX + w * 0.56, 674], [CX - w * 0.56, 674]], CREAM, 0); });
      for (let i = 0; i < 6; i++) { const u = (i + 0.5) / 6 - 0.5; K.line(ctx, r, [[CX + u * 110, y + 80], [CX + u * w * 1.9, 660]], 3, INK, 1); }
      // l'ombre brûlée derrière la carte
      fade(ctx, f === 5 ? 0.85 : 0.6, () => K.blob(ctx, r, CX, 678, w * 1.05, 26, INK, 0)); }
    if (f === 3 || f === 4) fade(ctx, 0.4, () => K.shape(ctx, r, [[CX - 30, y + 40], [CX + 30, y + 40], [CX + 60, 660], [CX - 60, 660]], YELLOW, 0));
    if (f >= 6) fade(ctx, key(f, [[6, 0.9], [11, 0.9], [15, 0]]), () => { [[-92, 610, 60], [-34, 650, 84], [40, 640, 70], [96, 616, 54]].forEach((q, i) => { if (f <= 11) flame(ctx, r, CX + q[0], q[1] + 20, q[2] * key(f, [[6, 1.2], [11, 0.5]]), f + i, 6); }); [-60, 6, 70].forEach((dx, i) => { const b = 430 - (f - 6) * 22 - i * 20; K.line(ctx, r, [[CX + dx, b + 120], [CX + dx + 20, b + 76], [CX + dx - 12, b + 36], [CX + dx + 10, b]], 8, ASH, 1.4); }); });
    if (f <= 13) at(ctx, CX, y, sw, 1, () => { K.line(ctx, r, [[0, -70], [0, -400]], 9, INK, 0.4);
      [-1, 1].forEach(s => [0, 1, 2].forEach(i => K.shape(ctx, r, [[s * 80, -16 + i * 14], [s * (128 + (2 - i) * 22), -62 + i * 38], [s * (150 + (2 - i) * 24), -44 + i * 38], [s * (110 + (2 - i) * 14), -6 + i * 24]], CREAM, 5)));
      K.shape(ctx, r, [[-92, -74], [92, -74], [78, 58], [-78, 58]], DARK, 8); K.shape(ctx, r, [[-116, -92], [116, -92], [92, -70], [-92, -70]], INK, 5);
      K.blob(ctx, r, 0, -4, 52, 52, on ? CREAM : YELLOW, 7); K.almond(ctx, r, 0, -4, 40, 25, BLUE, 0, on ? 1 : 0, f >= 4 && f <= 9 ? 1.1 : 0.5); });
    if (f === 5 || f === 6) { star(ctx, r, CX - 168, 610, f === 5 ? 1.3 : 0.9, RED); star(ctx, r, CX + 170, 600, f === 5 ? 1.2 : 0.9, RED); }
  });

  // ---------- La Lune : le croissant se balance au bout de sa corde, comme une lame ----------
  function crescent(ctx, r, R) {   // croissant couché, pointes en haut, tranchant en bas ; le centre du cercle est en (0, 0)
    const pts = []; for (let i = 0; i <= 18; i++) { const a = -0.42 + (Math.PI + 0.84) * i / 18; pts.push([cos(a) * R, sin(a) * R]); }
    for (let i = 18; i >= 0; i--) { const a = -0.36 + (Math.PI + 0.72) * i / 18; pts.push([cos(a) * R * 0.94, sin(a) * R * 0.62 - R * 0.13]); }
    K.shape(ctx, r, pts, YELLOW, 8);
    K.line(ctx, r, K.ellipsePts(0, 0, R * 0.9, R * 0.9, 12, 0.5, Math.PI - 0.5), 5, CREAM, 0.4);
    K.line(ctx, r, [[-R * 0.36, R * 0.62], [-R * 0.24, R * 0.67], [-R * 0.12, R * 0.65]], 5, INK, 0.3); K.line(ctx, r, [[R * 0.12, R * 0.65], [R * 0.24, R * 0.67], [R * 0.36, R * 0.62]], 5, INK, 0.3); K.line(ctx, r, [[-R * 0.1, R * 0.8], [R * 0.1, R * 0.8]], 5, INK, 0.4);
  }
  T.add('croissant', { nom: 'Le Croissant', quoi: 'la lune se balance au bout de sa corde et son croissant tranche la carte au passage' }, (ctx, f, r) => {
    const th = key(f, [[0, -0.26], [2, -0.35], [3, -0.34], [4, -0.2], [5, 0.02], [6, 0.2], [7, 0.31], [8, 0.35], [10, 0.22], [12, -0.05], [14, -0.2]]), PX = CX, PY = -260, L = 684;
    const swoosh = (a0, a1, al) => fade(ctx, al, () => { const pts = []; for (let i = 0; i <= 10; i++) { const t = a0 + (a1 - a0) * i / 10; pts.push([PX - sin(t) * (L + 118), PY + cos(t) * (L + 118)]); } K.line(ctx, r, pts, 40, INK, 0.6); K.line(ctx, r, pts, 24, CREAM, 0.6); });
    if (f === 4) swoosh(-0.36, -0.2, 0.7); if (f === 5) swoosh(-0.3, 0.02, 0.9); if (f === 6) swoosh(-0.06, 0.2, 0.6);
    if (f >= 5) { const a = key(f, [[5, 1], [11, 1], [15, 0]]); fade(ctx, a, () => { const cut = [[186, 500], [252, 530], [320, 540], [388, 530], [454, 500]], g = key(f, [[5, 6], [7, 15]]); K.line(ctx, r, cut, g + 15, INK, 0.7); K.line(ctx, r, cut, g, BLUE, 0.7); }); }
    fade(ctx, key(f, [[0, 1], [9, 1], [14, 0]]), () => at(ctx, PX, PY, th, 1, () => { cord(ctx, r, [[0, 0], [0, L - 20]], 9, CREAM); K.blob(ctx, r, 0, L - 26, 15, 15, RED, 6); cord(ctx, r, [[0, L - 20], [-96, L - 34]], 5, CREAM); cord(ctx, r, [[0, L - 20], [96, L - 34]], 5, CREAM); at(ctx, 0, L, 0, 1, () => crescent(ctx, r, 124)); }));
    if (f === 5 || f === 6) { star(ctx, r, CX + (f === 5 ? 60 : 130), 560, f === 5 ? 1.6 : 1.1, YELLOW); star(ctx, r, 190, 520, f === 5 ? 1 : 0.7, CREAM); }
    if (f >= 5 && f <= 14) fade(ctx, key(f, [[5, 1], [10, 1], [14, 0]]), () => burst(14, CX, 520, 60, 28, 1.4, f - 5, (i, x, y) => at(ctx, x, y, f * 0.4 + i, 1, () => K.shape(ctx, r, [[0, -20], [9, 0], [0, 20], [-9, 0]], i % 2 ? BLUE : YELLOW, 4))));
  });

  // ---------- La Braise : le bloc de verre tombe et vole en éclats, le feu sort ----------
  function ember(ctx, r, k, f) { at(ctx, 0, 0, f * 0.12, k, () => { K.rays(ctx, r, 0, 0, 50, 92, 74, 14, RED, YELLOW, 4); }); at(ctx, 0, 0, 0, k, () => { K.blob(ctx, r, 0, 0, 54, 52, RED, 7); K.almond(ctx, r, 0, 0, 36, 22, YELLOW, 0, 1, 1); }); }
  T.add('verre', { nom: 'Le Verre brûlant', quoi: 'le bloc de verre de la Braise s\'écrase, vole en éclats, et le feu qu\'il gardait sort d\'un coup' }, (ctx, f, r) => {
    const y = key(f, [[0, -60], [2, 140], [3, 120], [4, 230], [5, CY]]);
    if (f <= 4) { fade(ctx, 0.1 + 0.07 * f, () => K.blob(ctx, r, CX, CB - 20, 100 + 14 * f, 26 + 4 * f, INK, 0));
      at(ctx, CX, y, 0.05 * sin(f * 2), 1, () => { K.shape(ctx, r, [[-128, -140], [120, -148], [136, 132], [-140, 138]], GLASS, 9); fade(ctx, 0.45, () => K.blob(ctx, r, 0, 0, 104, 98, RED, 0)); ember(ctx, r, 0.86 + f * 0.05, f); K.line(ctx, r, [[-102, -100], [-94, 60]], 6, CREAM, 0.4);
        const c = [[[70, -40], [104, -92], [92, -146]], [[-64, 40], [-110, 78], [-140, 74]], [[30, 74], [48, 110], [36, 136]], [[-60, -50], [-84, -100], [-72, -144]], [[72, 20], [110, 34], [130, 24]]]; c.slice(0, f + 1).forEach(q => K.line(ctx, r, q, 4.5, INK, 1)); });
      if (f === 4) streaks(ctx, r, CX, 40, 120, 4, Math.PI / 2, 70); }
    if (f >= 5) {
      cracks(ctx, r, CX, CB - 8, 1.6, key(f, [[5, 1], [9, 1], [13, 0]]));
      if (f <= 12) fade(ctx, key(f, [[5, 1], [9, 1], [12, 0]]), () => [[-110, 150], [-58, 214], [0, 262], [60, 220], [112, 156]].forEach((q, i) => flame(ctx, r, CX + q[0], CB + 4, q[1] * key(f, [[5, 1.25], [6, 1.4], [9, 0.9], [12, 0.45]]), f + i, q[0] * 0.2)));
      if (f <= 8) at(ctx, CX, CY - (f - 5) * 12, 0, 1, () => ember(ctx, r, key(f, [[5, 1.35], [8, 0.7]]), f));
      fade(ctx, key(f, [[5, 1], [10, 1], [14, 0]]), () => burst(18, CX, CY, 104, 34, 2.2, f - 5, (i, x, yy, an) => at(ctx, x, yy, an + (f - 5) * (i % 2 ? 0.35 : -0.3), 0.8 + (i % 4) * 0.28, () => { K.shape(ctx, r, i % 3 ? [[-24, 16], [30, 6], [-8, -30]] : [[-30, 0], [0, -18], [34, 4], [2, 14]], GLASS, 5); K.line(ctx, r, [[-6, 4], [6, -8]], 3, BLUE, 0.3); })));
      if (f <= 6) { star(ctx, r, CX - 150, 540, f === 5 ? 1.3 : 1, YELLOW); star(ctx, r, CX + 156, 400, f === 5 ? 1.2 : 0.9, RED); }
    }
  });

  // ---------- Le Raccrocheur : le fruit tombe. Il le raccroche ----------
  T.add('fruit', { nom: 'Le Fruit', quoi: 'un fruit énorme se décroche, s\'écrase sur la carte, et le Raccrocheur le remonte au bout de sa ficelle' }, (ctx, f, r) => {
    const y = key(f, [[0, 60], [2, 96], [3, 84], [4, 270], [5, 520], [6, 528], [8, 500], [10, 300], [12, 60], [14, -260]]), sq = f === 5 ? 0.24 : f === 6 ? 0.12 : f === 7 ? 0.04 : f === 4 ? -0.1 : 0, sw = f <= 2 ? [0.14, -0.1, 0.06][f] : f >= 9 ? 0.08 * sin(f * 2) : 0;
    const loose = f >= 3 && f <= 7;
    if (f <= 4) fade(ctx, 0.12 + 0.07 * f, () => K.blob(ctx, r, CX, CY + 110, 70 + 16 * f, 30 + 7 * f, INK, 0));
    if (f === 4) streaks(ctx, r, CX, 60, 150, 5, Math.PI / 2, 54);
    if (f >= 5) { cracks(ctx, r, CX, CB - 8, 1.5, key(f, [[5, 1], [9, 1], [13, 0]]));
      fade(ctx, key(f, [[5, 1], [11, 1], [15, 0]]), () => { K.blob(ctx, r, CX, CB - 4, key(f, [[5, 150], [8, 200]]), 26, RED, 6); [[-88, 40], [-30, 62], [44, 50], [98, 34]].forEach(q => K.line(ctx, r, [[CX + q[0], CB - 6], [CX + q[0], CB - 6 + q[1] * Math.min(1, (f - 4) / 4)]], 13, RED, 0.6)); });
      if (f <= 10) burst(16, CX, CY + 60, 120, 32, 2, f - 5, (i, x, yy) => K.blob(ctx, r, x, yy, 11 + (i % 3) * 6, 9 + (i % 3) * 5, i % 5 === 0 ? CREAM : RED, 4.5)); }
    // la ficelle : coupée net quand il tombe, renouée quand on le remonte
    at(ctx, CX, 0, 0, 1, () => { if (loose) { cord(ctx, r, [[0, -20], [6, 60], [f % 2 ? 26 : -20, 116 - (f - 3) * 14]], 6, CREAM); } else cord(ctx, r, [[0, -20], [sw * 60, y - 190]], 6, CREAM); });
    at(ctx, CX, y, sw, 1.05, () => { const rx = 140 * (1 + sq), ry = 136 * (1 - sq), dy = 136 * sq;
      K.shape(ctx, r, [[-rx * 0.1, dy - ry * 0.92], [rx * 0.5, dy - ry], [rx, dy - ry * 0.4], [rx * 0.94, dy + ry * 0.4], [rx * 0.5, dy + ry], [0, dy + ry * 0.92], [-rx * 0.5, dy + ry], [-rx * 0.94, dy + ry * 0.4], [-rx, dy - ry * 0.4], [-rx * 0.5, dy - ry]], RED, 9);
      K.line(ctx, r, [[-rx * 0.62, dy - ry * 0.5], [-rx * 0.74, dy - ry * 0.1]], 13, CREAM, 0.4); cord(ctx, r, [[0, dy - ry * 0.86], [8, dy - ry - 42]], 9, YELLOW); K.shape(ctx, r, [[8, dy - ry - 14], [54, dy - ry - 56], [114, dy - ry - 44], [66, dy - ry - 8]], GREEN, 6);
      if (!loose) { K.blob(ctx, r, 6, dy - ry - 46, 13, 11, CREAM, 5); [-1, 1].forEach(s => K.line(ctx, r, [[6, dy - ry - 46], [6 + s * 26, dy - ry - 66]], 6, INK, 0.3)); }
      if (f >= 5) { K.line(ctx, r, [[rx * 0.1, dy + ry * 0.1], [rx * 0.34, dy - ry * 0.16], [rx * 0.3, dy + ry * 0.18], [rx * 0.6, dy]], 6, INK, 0.8); K.line(ctx, r, [[-rx * 0.4, dy + ry * 0.4], [-rx * 0.16, dy + ry * 0.24], [-rx * 0.1, dy + ry * 0.5]], 6, INK, 0.8); } });
    if (f === 5 || f === 6) { star(ctx, r, 120, 590, f === 5 ? 1.2 : 0.9, YELLOW); star(ctx, r, 520, 584, f === 5 ? 1.2 : 0.9, CREAM); }
  });

  // ---------- La Harpe sans Cordes : elle se referme autour de la carte, et les cordes qui manquent se tendent à travers ----------
  T.add('harpe', { nom: 'Les Cordes qui manquent', quoi: 'la Harpe se pose autour de la carte, et les cordes qu\'on lui a retirées tranchent d\'un seul coup' }, (ctx, f, r) => {
    const dy = key(f, [[0, -620], [2, -40], [3, 0], [9, 0], [11, -120], [13, -760]]), ST = [[[132, 330], [300, 172]], [[134, 420], [396, 202]], [[136, 510], [474, 262]], [[138, 596], [524, 352]], [[140, 676], [530, 470]]];
    if (f >= 5) fade(ctx, key(f, [[5, 1], [11, 1], [15, 0]]), () => ST.forEach((s, i) => { const u = t => [s[0][0] + (s[1][0] - s[0][0]) * t, s[0][1] + (s[1][1] - s[0][1]) * t]; const t0 = (198 - s[0][0]) / (s[1][0] - s[0][0]), t1 = Math.min(0.96, (442 - s[0][0]) / (s[1][0] - s[0][0])); K.line(ctx, r, [u(t0), u(t1)], key(f, [[5, 13], [7, 19]]), INK, 0.8); K.line(ctx, r, [u(t0 + 0.02), u(t1 - 0.02)], key(f, [[5, 5], [7, 9]]), RED, 0.5); }));
    if (f <= 13) at(ctx, 0, dy, 0, 1, () => {
      if (f <= 4) ST.forEach(s => { for (let j = 1; j < 9; j++) K.blob(ctx, r, s[0][0] + (s[1][0] - s[0][0]) * j / 9, s[0][1] + (s[1][1] - s[0][1]) * j / 9, 4.5, 4.5, INK, 0); });
      if (f >= 5 && f <= 9) ST.forEach((s, i) => { const amp = [0, 26, -18, 11, -5][f - 5] * (i % 2 ? 1 : -1), pts = []; const L = Math.hypot(s[1][0] - s[0][0], s[1][1] - s[0][1]), nx = -(s[1][1] - s[0][1]) / L, ny = (s[1][0] - s[0][0]) / L; for (let j = 0; j <= 14; j++) { const t = j / 14, a = sin(t * Math.PI * 3) * sin(t * Math.PI) * amp; pts.push([s[0][0] + (s[1][0] - s[0][0]) * t + nx * a, s[0][1] + (s[1][1] - s[0][1]) * t + ny * a]); } K.line(ctx, r, pts, f === 5 ? 14 : 10, INK, 0.2); K.line(ctx, r, pts, f === 5 ? 7 : 4, CREAM, 0.2); });
      cord(ctx, r, [[120, 128], [250, 132], [400, 176], [510, 270], [560, 400], [548, 500], [480, 580], [150, 730]], 24, YELLOW);
      K.shape(ctx, r, [[92, 110], [142, 110], [158, 744], [106, 744]], CREAM, 9); K.blob(ctx, r, 117, 88, 28, 28, YELLOW, 8); halo(ctx, r, 117, 36, 56); K.almond(ctx, r, 122, 270, 25, 16, BLUE, 0, 1, f >= 4 && f <= 9 ? 1.1 : 0.4);
      [0, 1, 2].forEach(i => K.shape(ctx, r, [[92, 200 + i * 26], [30 - i * -8, 150 + i * 42], [12 + i * 10, 190 + i * 40], [90, 236 + i * 26]], CREAM, 6));
    });
    if (f === 5 || f === 6) { star(ctx, r, CX, CY - 40, f === 5 ? 1.5 : 1.1, YELLOW); star(ctx, r, 416, 590, f === 5 ? 1.1 : 0.8, RED); }
    if (f >= 5 && f <= 10) splat(ctx, r, CX, CY, key(f, [[5, 1.2], [10, 2.6]]), RED, 12);
    if (f >= 6 && f <= 12) fade(ctx, key(f, [[6, 1], [12, 0]]), () => [[240, 560], [330, 600], [430, 540]].forEach((q, i) => at(ctx, q[0], q[1] - (f - 6) * 30, 0.2 * (i - 1), 1.5, () => { K.blob(ctx, r, 0, 0, 12, 9, INK, 0); K.line(ctx, r, [[10, 0], [10, -36], [26, -28]], 5, INK, 0.2); })));
  });

  // ---------- Le Piquet : l'écriteau se plante en plein milieu ----------
  T.add('ecriteau', { nom: 'L\'Écriteau', quoi: 'l\'écriteau du Piquet tombe du ciel et se plante au milieu de la carte, avec un nom gratté dessus' }, (ctx, f, r) => {
    const tip = key(f, [[0, 20], [2, 210], [3, 190], [4, 140], [5, 622], [15, 622]]), rot = [0.04, -0.05, 0.03, 0, 0, 0.09, -0.1, 0.07, -0.05, 0.03][f] || 0, a = key(f, [[0, 1], [10, 1], [14, 0]]);
    if (f <= 4) fade(ctx, 0.12 + 0.07 * f, () => K.blob(ctx, r, CX, CY + 130, 40 + 10 * f, 16 + 3 * f, INK, 0));
    if (f === 4) streaks(ctx, r, CX, -30, 130, 5, Math.PI / 2, 66);
    if (f >= 5) { cracks(ctx, r, CX, 622, 1.8, key(f, [[5, 1], [10, 1], [14, 0]])); dust(ctx, r, CX, CB - 6, key(f, [[5, 0.9], [11, 2]]), key(f, [[5, 0.85], [12, 0]]));
      fade(ctx, key(f, [[5, 1], [12, 0]]), () => burst(12, CX, 600, 60, 28, 2.4, f - 5, (i, x, y, an) => at(ctx, x, y, an + f * 0.3, 1, () => K.shape(ctx, r, [[-20, -7], [18, -9], [22, 6], [-16, 9]], i % 2 ? CREAM : GREEN, 4.5)))); }
    fade(ctx, a, () => at(ctx, CX, tip, rot, 1, () => {
      K.shape(ctx, r, [[-20, -330], [20, -330], [20, -54], [0, 4], [-20, -54]], YELLOW, 8); K.line(ctx, r, [[-4, -300], [2, -190], [-4, -80]], 3.5, INK, 0.8);
      at(ctx, 0, -372, rot * 0.7 + 0.035, 1, () => { K.shape(ctx, r, [[-178, -112], [176, -104], [170, 104], [-172, 110]], CREAM, 9); K.almond(ctx, r, 0, -40, 46, 27, BLUE, 0, 1, f >= 4 && f <= 8 ? 1.15 : 0.9);
        [[-120, 34, 118, 30], [-104, 62, 92, 66]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[2], q[3]]], 7, INK, 1)); const z = []; for (let i = 0; i <= 13; i++) z.push([-118 + i * 18, i % 2 ? 22 : 74]); K.line(ctx, r, z, 6, RED, 1); [[-150, -86], [148, -80], [144, 82], [-148, 86]].forEach(q => K.blob(ctx, r, q[0], q[1], 7, 7, ASH, 3)); });
      halo(ctx, r, 6, -520, 74);
    }));
    if (f === 5 || f === 6) { star(ctx, r, CX - 130, 590, f === 5 ? 1.4 : 1, YELLOW); star(ctx, r, CX + 134, 598, f === 5 ? 1.3 : 0.9, RED); }
  });

  // ---------- Le Reflet : le miroir se dresse devant la carte, quelqu'un s'approche dedans, et le verre éclate ----------
  T.add('miroir', { nom: 'Le Miroir', quoi: 'un miroir se dresse devant la carte ; le Reflet s\'y approche, tête en bas, et le verre éclate' }, (ctx, f, r) => {
    const y = key(f, [[0, -460], [2, -20], [3, 0], [8, 0], [10, 30], [13, 620]]), rot = f >= 9 ? (f - 8) * 0.07 : 0, X = 150, w = 170, T0 = -226, B0 = 226;
    if (f <= 13) at(ctx, CX, CY + y, rot, 1, () => {
      if (f <= 4) { K.shape(ctx, r, [[-w, T0], [w, T0], [w, B0], [-w, B0]], GLASS, 0);
        ctx.save(); ctx.beginPath(); ctx.rect(-w, T0, w * 2, B0 - T0); ctx.clip(); const k = key(f, [[1, 0.6], [3, 1.05], [4, 1.7]]);
        at(ctx, 0, key(f, [[1, -40], [4, 10]]), Math.PI, k, () => { K.shape(ctx, r, [[-54, 54], [54, 54], [96, 330], [-96, 330]], CREAM, 7); K.blob(ctx, r, 0, 0, 62, 62, CREAM, 8); K.almond(ctx, r, 0, 0, 40, 25, BLUE, Math.PI, 1, 1); halo(ctx, r, 0, -84, 48); });
        K.line(ctx, r, [[-130, -40], [-60, -170]], 9, CREAM, 0.4); K.line(ctx, r, [[-126, 30], [-90, -36]], 6, CREAM, 0.4); ctx.restore(); }
      else if (f <= 12) { [[-w, T0, -60, T0, -w, -90], [w, T0, 74, T0, w, -110], [-w, B0, -80, B0, -w, 120], [w, B0, 58, B0, w, 104]].forEach(q => K.shape(ctx, r, [[q[0], q[1]], [q[2], q[3]], [(q[2] + q[4]) / 2 - q[0] * 0.12, (q[3] + q[5]) / 2 - q[1] * 0.1], [q[4], q[5]]], GLASS, 5)); }
      K.wobblyPath(ctx, [[-w - 34, T0 - 34], [w + 34, T0 - 34], [w + 34, B0 + 34], [-w - 34, B0 + 34]], r, 2, true); K.wobblyPath(ctx, [[-w, T0], [w, T0], [w, B0], [-w, B0]], r, 2, true, true); ctx.fillStyle = YELLOW; ctx.fill('evenodd'); ctx.lineWidth = 8; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.stroke();
      [[-w - 17, T0 - 17], [w + 17, T0 - 17], [w + 17, B0 + 17], [-w - 17, B0 + 17]].forEach(q => K.blob(ctx, r, q[0], q[1], 13, 13, RED, 5)); K.almond(ctx, r, 0, T0 - 40, 42, 24, RED, 0, 1, f >= 4 ? 1.1 : 0.6);
    });
    if (f >= 5) { fade(ctx, key(f, [[5, 1], [10, 1], [14, 0]]), () => { burst(22, CX, CY, 46, 38, 2, f - 5, (i, x, yy, an) => at(ctx, x, yy, an + (f - 5) * (i % 2 ? 0.28 : -0.24), 0.9 + (i % 4) * 0.34, () => { K.shape(ctx, r, i % 3 === 0 ? [[-34, 6], [30, 16], [6, -30]] : i % 3 === 1 ? [[-20, 26], [26, 10], [-4, -34]] : [[-38, 0], [4, -14], [40, 4], [2, 14]], GLASS, 5.5); if (i % 4 === 1) K.almond(ctx, r, 0, 2, 13, 8, BLUE, 0, 1, 1); else K.line(ctx, r, [[-8, 6], [6, -8]], 3, BLUE, 0.3); })); });
      if (f <= 7) for (let i = 0; i < 10; i++) { const a = i / 10 * TAU + 0.2; K.line(ctx, r, [[CX + cos(a) * 30, CY + sin(a) * 30], [CX + cos(a + 0.12) * 110, CY + sin(a + 0.12) * 124], [CX + cos(a) * 165, CY + sin(a) * 214]], 6, INK, 1); } }
    if (f === 5 || f === 6) { star(ctx, r, CX, CY, f === 5 ? 2 : 1.4, CREAM); star(ctx, r, CX, CY, f === 5 ? 1.1 : 0.7, RED); }
  });

  // ---------- La Papesse : le Livre de Vie se referme sur la carte ----------
  T.add('livre', { nom: 'Le Livre de Vie', quoi: 'le grand livre de la Papesse s\'ouvre derrière la carte et se referme dessus d\'un claquement' }, (ctx, f, r) => {
    const shut = f >= 5 && f <= 8, o = key(f, [[0, 0.7], [2, 1], [3, 1.04], [4, 0.6], [5, 0], [8, 0], [9, 0.4], [10, 0.8], [11, 1]]), dy = key(f, [[0, 220], [2, 0], [9, 0], [11, -60], [14, -560]]), a = key(f, [[0, 0.6], [1, 1], [11, 1], [14, 0]]), TP = 236, BT = 704;
    if (f >= 5) dust(ctx, r, CX, CB, key(f, [[5, 1.1], [11, 2.2]]), key(f, [[5, 0.9], [12, 0]]));
    fade(ctx, a, () => at(ctx, 0, dy, 0, 1, () => {
      if (!shut) [-1, 1].forEach(s => { const W = 34 + 254 * o, lift = 50 * (1 - o) + 26, e = CX + s * W * 1.02, i = CX + s * 116 * Math.min(1, o + 0.25);
        // la couverture et ses pages, de chaque côté : la carte reste visible au milieu
        K.shape(ctx, r, [[i, TP + 6], [e + s * 16, TP - lift], [e + s * 16, BT - lift], [i, BT + 8]], BLUE, 8); K.shape(ctx, r, [[i, TP + 16], [e, TP - lift + 18], [e, BT - lift - 14], [i, BT - 6]], CREAM, 6);
        for (let j = 0; j < 8; j++) { const y0 = TP + 66 + j * 48; K.line(ctx, r, [[i + (e - i) * 0.2, y0 - lift * 0.2], [i + (e - i) * 0.82, y0 - lift * 0.82]], 4.5, j === 3 ? RED : INK, 0.8); } });
      else { const j = f === 6 ? 7 : f === 7 ? -5 : 0; K.shape(ctx, r, [[CX - 158 + j, TP + 6], [CX + 166 + j, TP + 6], [CX + 174 + j, BT - 8], [CX - 150 + j, BT - 8]], CREAM, 7); [0, 1, 2].forEach(i => K.line(ctx, r, [[CX + 152 + j + i * 6, TP + 20], [CX + 158 + j + i * 5, BT - 22]], 2.5, INK, 0.5));
        K.shape(ctx, r, [[CX - 174 + j, TP - 10], [CX + 150 + j, TP - 10], [CX + 150 + j, BT + 4], [CX - 174 + j, BT + 4]], BLUE, 9); K.shape(ctx, r, [[CX - 174 + j, TP - 10], [CX - 122 + j, TP - 10], [CX - 122 + j, BT + 4], [CX - 174 + j, BT + 4]], RED, 8);
        [[-96, TP + 22], [126, TP + 22], [126, BT - 28], [-96, BT - 28]].forEach(q => K.blob(ctx, r, CX + q[0] + j, q[1], 13, 13, YELLOW, 5)); K.rays(ctx, r, CX + 14 + j, CY, 76, 124, 104, 16, YELLOW, CREAM, 4); K.blob(ctx, r, CX + 14 + j, CY, 78, 78, YELLOW, 7); K.almond(ctx, r, CX + 14 + j, CY, 58, 34, RED, 0, 1, f === 5 ? 1.2 : 0.9); }
    }));
    if (f === 5 || f === 6) { [[104, 330, RED], [540, 350, YELLOW], [548, 610, RED], [96, 600, YELLOW]].forEach((q, i) => star(ctx, r, q[0], q[1], (f === 5 ? 1.15 : 0.85) - (i % 2) * 0.15, q[2])); [-1, 1].forEach(s => [-0.5, 0, 0.5].forEach(t => K.line(ctx, r, [[CX + s * 206, CY + t * 330], [CX + s * 280, CY + t * 400]], 8, INK, 0.5))); }
    if (f >= 5 && f <= 14) fade(ctx, key(f, [[5, 1], [10, 1], [14, 0]]), () => [[-1, 300, 0.4], [1, 340, -0.3], [-1, 520, -0.5], [1, 560, 0.5], [1, 250, 0.2]].forEach((q, i) => at(ctx, CX + q[0] * (196 + (f - 5) * (13 + i * 3)), q[1] - (f - 5) * 14 + (f - 5) * (f - 5) * 2.2, q[2] + (f - 5) * 0.16 * q[0], 1, () => { K.shape(ctx, r, [[-30, -38], [28, -34], [30, 36], [-28, 40]], CREAM, 5); [-18, 0, 18].forEach(yy => K.line(ctx, r, [[-18, yy], [16, yy]], 3, yy ? INK : RED, 0.5)); })));
  });

  // ---------- Le Vivant : l'épée de feu qui tourne toute seule ----------
  T.add('epee_feu', { nom: 'L\'Épée de Feu', quoi: 'l\'épée de feu qui garde le Jardin traverse la carte en tournoyant' }, (ctx, f, r) => {
    const x = key(f, [[0, 560], [3, 520], [4, 430], [5, CX], [6, 240], [7, 130], [8, 0], [10, -300]]), y = key(f, [[0, 60], [3, 150], [4, 300], [5, CY], [6, 540], [7, 600], [8, 660], [10, 800]]), th = -0.62 + (f - 5) * 1.25;
    const sword = () => { for (let i = 0; i < 7; i++) { const yy = 40 - i * 48; at(ctx, -20, yy, -Math.PI / 2 + 0.25, 1, () => flame(ctx, r, 0, 0, 118 - i * 8 - (i % 2) * 22, f + i, 0)); }
      K.shape(ctx, r, [[0, -320], [-34, -262], [-32, 74], [32, 74], [34, -262]], CREAM, 8); K.line(ctx, r, [[0, -270], [0, 60]], 5, RED, 0.6); K.shape(ctx, r, [[-104, 74], [104, 74], [112, 108], [-112, 108]], YELLOW, 8); K.almond(ctx, r, 0, 91, 36, 18, RED, 0, 1, 1); K.shape(ctx, r, [[-18, 108], [18, 108], [18, 200], [-18, 200]], RED, 7); K.blob(ctx, r, 0, 218, 26, 26, YELLOW, 7); };
    if (f <= 9) { // l'anneau de feu que laisse la pointe
      const arc = (rad, w, col, a0, a1) => { const pts = []; for (let i = 0; i <= 14; i++) { const t = th - Math.PI / 2 - a0 + (a0 - a1) * i / 14; pts.push([x + cos(t) * rad, y + sin(t) * rad]); } K.line(ctx, r, pts, w, col, 1); };
      fade(ctx, f < 3 ? 0.5 : 0.95, () => { arc(262, 58, INK, 1.7, 0.12); arc(262, 44, RED, 1.65, 0.14); arc(254, 20, YELLOW, 1.4, 0.16); }); }
    if (f >= 5) { fade(ctx, key(f, [[5, 1], [11, 1], [15, 0]]), () => { const g = key(f, [[5, 8], [7, 18]]); K.line(ctx, r, [[448, 306], [322, 474], [196, 640]], g + 15, INK, 0.8); K.line(ctx, r, [[444, 312], [322, 474], [200, 634]], g, YELLOW, 0.8); });
      if (f >= 6 && f <= 13) fade(ctx, key(f, [[6, 1], [10, 1], [13, 0]]), () => [[426, 344], [378, 408], [330, 474], [280, 540], [228, 606]].forEach((q, i) => flame(ctx, r, q[0], q[1] + 8, key(f, [[6, 96], [9, 80], [13, 36]]) - (i % 2) * 18, f + i, 8))); }
    if (f <= 9) at(ctx, x, y, th, 1, sword);
    if (f === 5 || f === 6) { star(ctx, r, CX, CY, f === 5 ? 1.7 : 1.1, YELLOW); star(ctx, r, 470, 600, f === 5 ? 1.1 : 0.8, RED); }
    if (f >= 5 && f <= 12) fade(ctx, key(f, [[5, 1], [12, 0]]), () => burst(14, CX, CY, 90, 34, 0.4, f - 5, (i, xx, yy) => K.blob(ctx, r, xx, yy, 8 + (i % 3) * 3, 8 + (i % 3) * 3, i % 2 ? RED : YELLOW, 4)));
  });

  // ---------- Le Greffier : la plume rouge. Il raye votre nom ----------
  T.add('rature', { nom: 'La Rature', quoi: 'la plume rouge du Greffier raye la carte d\'un grand trait, puis repasse dessus pour qu\'on ne lise plus rien' }, (ctx, f, r) => {
    const Z = [[180, 350], [462, 322], [186, 420], [460, 408], [184, 496], [462, 482], [188, 572], [458, 560], [190, 640], [470, 618]];   // le gribouillis : un segment par demi-image
    const path = n => { const pts = [], m = Math.min(Z.length - 1, n); for (let i = 0; i <= Math.floor(m); i++) pts.push(Z[i]); const e = m - Math.floor(m); if (e > 0.01) { const a = Z[Math.floor(m)], b = Z[Math.floor(m) + 1]; pts.push([a[0] + (b[0] - a[0]) * e, a[1] + (b[1] - a[1]) * e]); } return pts; };
    const slash = [[164, 640], [480, 300]], n = key(f, [[5, 0], [6, 2.4], [7, 4.8], [8, 7.2], [9, 9]]), a = key(f, [[4, 1], [11, 1], [15, 0]]);
    let tip = f <= 3 ? [key(f, [[0, 80], [3, 164]]), key(f, [[0, 300], [2, 600], [3, 640]])] : f === 4 ? [300, 494] : f === 5 ? slash[1] : null;
    fade(ctx, a, () => { if (f === 4) { K.line(ctx, r, [slash[0], tip], 30, INK, 1); K.line(ctx, r, [slash[0], tip], 17, RED, 1); }
      if (f >= 5) { K.line(ctx, r, slash, f === 5 ? 48 : 38, INK, 1.5); K.line(ctx, r, slash, f === 5 ? 32 : 24, RED, 1.5); }
      if (f >= 6) { const p = path(n); K.line(ctx, r, p, 21, INK, 2); K.line(ctx, r, p, 11, RED, 2); if (f <= 9) tip = p[p.length - 1]; }
      if (f >= 7) [[230, 660, 60], [318, 640, 92], [404, 634, 48]].forEach(q => { const l = q[2] * Math.min(1, (f - 6) / 4); K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + l]], 10, INK, 0.4); K.blob(ctx, r, q[0], q[1] + l + 6, 9, 12, INK, 2); }); });
    if (f >= 10) tip = [470 + (f - 9) * 60, 618 - (f - 9) * 170];
    if (f <= 13 && tip) at(ctx, tip[0], tip[1], 0.55 + (f >= 5 && f <= 9 ? (f % 2 ? 0.1 : -0.1) : 0), 1.15, () => { K.shape(ctx, r, [[0, 0], [-13, -52], [13, -52]], INK, 4); cord(ctx, r, [[0, -48], [4, -120]], 8, CREAM);
      K.shape(ctx, r, [[2, -96], [-44, -150], [-58, -250], [-40, -350], [16, -430], [50, -350], [60, -240], [46, -150]], RED, 7.5); K.line(ctx, r, [[3, -110], [8, -260], [14, -410]], 5, INK, 0.5); [[-46, -200, -14], [-48, -270, -10], [54, -220, 16], [50, -300, 18]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[2] * 0.6, q[1] + 34]], 4, INK, 0.4)); });
    if (f === 5 || f === 6) { star(ctx, r, CX, CY, f === 5 ? 1.6 : 1.1, INK); star(ctx, r, 150, 654, f === 5 ? 1 : 0.7, RED); }
    if (f >= 5 && f <= 10) splat(ctx, r, CX, CY, key(f, [[5, 1.6], [10, 2.9]]), INK, 16);
  });

  // ---------- Le Guichetier : le rideau de fer tombe. C'est fermé ----------
  T.add('rideau', { nom: 'Le Guichet ferme', quoi: 'le guichet se dresse autour de la carte et son rideau de fer tombe d\'un coup : fermé' }, (ctx, f, r) => {
    const dy = key(f, [[0, -500], [2, 0], [10, 0], [13, -820]]), b = key(f, [[0, 214], [2, 214], [3, 200], [4, 330], [5, 690], [6, 664], [7, 690], [8, 690], [9, 560], [10, 330], [11, 220]]), L = 158, R = 482, TP = 180;
    if (f >= 5) { cracks(ctx, r, CX, CB + 24, 1.7, key(f, [[5, 1], [9, 1], [13, 0]])); dust(ctx, r, CX, CB + 12, key(f, [[5, 0.9], [11, 2]]), key(f, [[5, 0.85], [12, 0]])); }
    if (f <= 13) at(ctx, 0, dy, 0, 1, () => {
      const n = Math.max(1, Math.round((b - TP) / 34)); K.shape(ctx, r, [[L, TP], [R, TP], [R, b], [L, b]], STEEL, 7);
      for (let i = 1; i < n; i++) { const y = b - i * 34; if (y > TP + 6) { K.line(ctx, r, [[L + 4, y], [R - 4, y]], 5, INK, 0.7); K.line(ctx, r, [[L + 14, y + 9], [R - 14, y + 9]], 3.5, CREAM, 0.5); } }
      K.shape(ctx, r, [[L - 6, b - 16], [R + 6, b - 16], [R + 6, b + 14], [L - 6, b + 14]], RED, 8); K.shape(ctx, r, [[CX - 40, b - 40], [CX + 40, b - 40], [CX + 40, b - 22], [CX - 40, b - 22]], YELLOW, 6);
      [[L - 36, L - 4], [R + 4, R + 36]].forEach(q => K.shape(ctx, r, [[q[0], 120], [q[1], 120], [q[1], 706], [q[0], 706]], DARK, 8));
      K.shape(ctx, r, [[L - 62, 84], [R + 62, 84], [R + 48, 186], [L - 48, 186]], DARK, 9); K.almond(ctx, r, CX, 135, 60, 33, BLUE, 0, 1, f >= 5 && f <= 9 ? 0.1 : 1); [-128, 128].forEach(x => K.blob(ctx, r, CX + x, 135, 20, 20, YELLOW, 6));
    });
    if (f === 5 || f === 6) { star(ctx, r, 108, 678, f === 5 ? 1.4 : 1, YELLOW); star(ctx, r, 534, 676, f === 5 ? 1.4 : 1, RED); }
    if (f >= 5 && f <= 8) [-1, 1].forEach(s => K.line(ctx, r, [[CX + s * 214, 640], [CX + s * (262 + (f - 5) * 10), 604 - (f - 5) * 6]], 7, INK, 0.5));
    // le ticket qu'il laisse : pas de chance, il manque une pièce
    if (f >= 7) fade(ctx, key(f, [[7, 1], [12, 1], [15, 0]]), () => at(ctx, CX + 40 + sin(f) * 26, 720 - (15 - f) * 6 + 20, 0.3 * sin(f * 0.9), 1, () => { K.shape(ctx, r, [[-52, -30], [52, -30], [52, 30], [-52, 30]], CREAM, 6); K.line(ctx, r, [[-34, -8], [34, -8]], 4, INK, 0.5); K.line(ctx, r, [[-34, 10], [12, 10]], 4, INK, 0.5); K.blob(ctx, r, 34, 12, 9, 9, RED, 3); }));
  });

  // ---------- Le Convive : il s'est mis à table, et c'est vous le plat ----------
  T.add('couverts', { nom: 'Les Couverts', quoi: 'la fourchette du Convive tient la carte et son couteau la découpe en tranches' }, (ctx, f, r) => {
    const fy = key(f, [[0, -200], [2, 120], [3, 372], [9, 372], [11, 100], [13, -260]]), kn = [[720, 300], [660, 320], [610, 340], [590, 350], [520, 380], [330, 470], [400, 540], [300, 566], [390, 634], [470, 600], [600, 540], [800, 460]][f];
    const cuts = [[5, 386], [6, 474], [8, 562]];
    fade(ctx, key(f, [[0, 1], [11, 1], [15, 0]]), () => cuts.forEach((c, i) => { if (f < c[0]) return; const g = Math.min(15, 6 + (f - c[0]) * 5); K.line(ctx, r, [[188, c[1] + 34], [320, c[1] + 14], [454, c[1] - 6]], g + 14, INK, 0.7); K.line(ctx, r, [[192, c[1] + 34], [320, c[1] + 14], [450, c[1] - 6]], g, i % 2 ? CREAM : RED, 0.6); }));
    // l'assiette, sous la carte
    if (f >= 1) fade(ctx, key(f, [[1, 0.5], [3, 1], [11, 1], [14, 0]]), () => { K.shape(ctx, r, K.ellipsePts(CX, CB + 18, 232, 46, 16, 0, Math.PI).concat([[CX - 232, CB + 18], [CX - 150, CB + 30], [CX, CB + 38], [CX + 150, CB + 30]]), CREAM, 7); K.line(ctx, r, K.ellipsePts(CX, CB + 22, 196, 34, 14, 0.25, Math.PI - 0.25), 5, BLUE, 0.4); });
    if (f <= 13) at(ctx, 236, fy, -0.24, 1.05, () => { cord(ctx, r, [[0, -150], [0, -620]], 21, STEEL); K.shape(ctx, r, [[-46, -112], [46, -112], [38, -152], [12, -178], [-12, -178], [-38, -152]], STEEL, 7); [-39, -13, 13, 39].forEach(x => K.shape(ctx, r, [[x - 8, -114], [x + 8, -114], [x + 7, -14], [x, 4], [x - 7, -14]], STEEL, 5)); });
    if (f === 3 || f === 4) star(ctx, r, 236, 372, f === 3 ? 0.8 : 0.55, YELLOW);
    if (kn) at(ctx, kn[0], kn[1], -0.15, 1.1, () => { K.shape(ctx, r, [[-196, 8], [-164, -34], [-60, -44], [120, -42], [120, 22], [-150, 26]], STEEL, 7.5); for (let i = 0; i < 9; i++) K.line(ctx, r, [[-128 + i * 27, 24], [-120 + i * 27, 12]], 4, INK, 0.2); K.line(ctx, r, [[-130, -18], [90, -22]], 4, CREAM, 0.4); K.shape(ctx, r, [[120, -30], [146, -36], [430, -30], [452, 0], [430, 24], [146, 20], [120, 12]], RED, 7.5); [220, 330].forEach(x => K.blob(ctx, r, x, -5, 8, 8, YELLOW, 4)); });
    if (f === 5 || f === 6) { star(ctx, r, 170, 430, f === 5 ? 1.4 : 1, RED); star(ctx, r, 478, 400, f === 5 ? 1.1 : 0.8, YELLOW); }
    if (f >= 5 && f <= 10) splat(ctx, r, CX, CY, key(f, [[5, 1.4], [10, 2.7]]), RED, 13);
  });

  // ---------- La Tablée : la cloche d'argent. Le plat est servi ----------
  T.add('cloche', { nom: 'La Cloche', quoi: 'une cloche d\'argent tombe sur la carte, résonne, puis se relève : c\'est servi' }, (ctx, f, r) => {
    const b = key(f, [[0, 90], [2, 250], [3, 225], [4, 190], [5, 690], [8, 690], [9, 610], [11, 330], [13, -40]]), rot = [0, 0, 0, 0, 0.05, 0, 0.035, -0.03, 0.015, -0.12, -0.22, -0.3, -0.34, -0.36][f] || 0;
    if (f >= 1) fade(ctx, key(f, [[1, 0.6], [3, 1], [11, 1], [14, 0]]), () => { K.blob(ctx, r, CX, 700, 262, 30, STEEL, 8); K.line(ctx, r, K.ellipsePts(CX, 702, 210, 17, 14, 0.2, Math.PI - 0.2), 4, INK, 0.4); });
    if (f <= 4) fade(ctx, 0.12 + 0.07 * f, () => K.blob(ctx, r, CX, CB, 130 + 14 * f, 24, INK, 0));
    if (f === 4) streaks(ctx, r, CX, -20, 110, 5, Math.PI / 2, 74);
    if (f >= 8) fade(ctx, key(f, [[8, 0.5], [10, 1], [15, 0]]), () => [-104, -40, 30, 98].forEach((dx, i) => { const y0 = 560 - (f - 8) * 24 - (i % 2) * 40; K.line(ctx, r, [[CX + dx, y0 + 90], [CX + dx + 24, y0 + 50], [CX + dx - 16, y0 + 10], [CX + dx + 14, y0 - 34]], 12, INK, 1); K.line(ctx, r, [[CX + dx, y0 + 90], [CX + dx + 24, y0 + 50], [CX + dx - 16, y0 + 10], [CX + dx + 14, y0 - 34]], 5, CREAM, 1); }));
    if (f <= 13) at(ctx, CX, b, rot, 1, () => { const sq = f === 5 ? 0.94 : 1, H = 420 * sq;
      cord(ctx, r, [[0, -H - 4], [0, -H - 30]], 14, YELLOW); K.blob(ctx, r, 0, -H - 48, 32, 28, YELLOW, 8); K.almond(ctx, r, 0, -H - 48, 21, 13, RED, 0, 1, 1);
      const pts = [[-196, -26]]; for (let i = 0; i <= 14; i++) { const a = Math.PI - Math.PI * i / 14; pts.push([cos(a) * 190, -40 - Math.pow(Math.max(0, sin(a)), 0.72) * (H - 40)]); } pts.push([196, -26]); K.shape(ctx, r, pts, STEEL, 9);
      K.shape(ctx, r, [[-212, -34], [212, -34], [216, 2], [-216, 2]], YELLOW, 8);
      K.line(ctx, r, [[-150, -110], [-148, -220], [-110, -312], [-62, -356]], 15, CREAM, 0.6); K.line(ctx, r, [[138, -80], [140, -190], [116, -270]], 5, INK, 0.6);
      // trois regards rouges, comme les trois convives assis de sa carte
      [[-72, -190], [0, -232], [72, -190]].forEach(q => K.almond(ctx, r, q[0], q[1], 31, 19, RED, 0, 1, f >= 4 && f <= 9 ? 1.1 : 0.2)); });
    if (f >= 5 && f <= 9) [0, 1].forEach(i => { const R = 250 + (f - 5) * 30 + i * 36; fade(ctx, 1 - (f - 5) * 0.2, () => [[-0.55, 0.25], [Math.PI - 0.25, Math.PI + 0.55]].forEach(q => K.line(ctx, r, K.ellipsePts(CX, 500, R, R * 0.9, 10, q[0], q[1]), 11 - i * 3, i ? RED : INK, 0.6))); });
    if (f === 5 || f === 6) { star(ctx, r, 74, 676, f === 5 ? 1.2 : 0.9, YELLOW); star(ctx, r, 566, 676, f === 5 ? 1.2 : 0.9, RED); }
    if (f >= 5) dust(ctx, r, CX, 700, key(f, [[5, 1], [11, 2.2]]), key(f, [[5, 0.8], [11, 0]]));
  });

  // Les noms ajoutés ici : leurs planches ont les bords fondus (strikesheet.js), rien n'est coupé net sur la carte du voisin.
  window.strikeSoft = ['fourche', 'note', 'cisailles', 'mille_yeux', 'aplomb', 'compte', 'projecteur', 'croissant', 'verre', 'fruit', 'harpe', 'ecriteau', 'miroir', 'livre', 'epee_feu', 'rature', 'rideau', 'couverts', 'cloche'];
})();
