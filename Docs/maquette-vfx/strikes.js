// strikes.js : « les coups du Paradis ». Quand un ange frappe, son coup est une petite scène à l'encre, jouée par-dessus la carte visée.
// À charger après cards.js. window.strikeNames ; window.drawStrike(ctx, nom, image 0..15, graine) ; window.strikeInfo.
// Repère : cadre 640 x 800, fond transparent. La carte visée occupe x 195..445, y 275..665 (centre 320 x 470). L'impact tombe à l'image 5.
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const ASH = '#6f6a72', CX = 320, CY = 470, CT = 275, CB = 665;
  const at = (ctx, x, y, rot, k, fn) => { ctx.save(); ctx.translate(x, y); if (rot) ctx.rotate(rot); if (k && k !== 1) ctx.scale(k, k); fn(); ctx.restore(); };
  const fade = (ctx, a, fn) => { if (a <= 0.01) return; ctx.save(); ctx.globalAlpha *= Math.min(1, a); fn(); ctx.restore(); };
  // valeur d'une clé à l'image f : ks = [[image, valeur], ...]
  const key = (f, ks) => { if (f <= ks[0][0]) return ks[0][1]; for (let i = 1; i < ks.length; i++) if (f <= ks[i][0]) { const a = ks[i - 1], b = ks[i]; return a[1] + (b[1] - a[1]) * (f - a[0]) / (b[0] - a[0]); } return ks[ks.length - 1][1]; };
  const star = (ctx, r, x, y, k, col) => { const pts = []; for (let i = 0; i < 18; i++) { const a = i / 18 * Math.PI * 2 + 0.2, d = (i % 2 ? 26 : 62 + 22 * r()) * k; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } K.shape(ctx, r, pts, col || YELLOW, 6); K.blob(ctx, r, x, y, 15 * k, 15 * k, CREAM, 0); };
  const dust = (ctx, r, x, y, k, a) => fade(ctx, a, () => [[-1, 0, 1], [1, 0, 1], [-0.5, -0.5, 0.8], [0.6, -0.6, 0.7], [0, -0.25, 0.9], [-1.5, -0.2, 0.6], [1.5, -0.3, 0.6]].forEach(q => K.blob(ctx, r, x + q[0] * 100 * k, y + q[1] * 70 * k, 40 * q[2] * k, 30 * q[2] * k, ASH, 4)));
  const cracks = (ctx, r, x, y, k, a) => fade(ctx, a, () => { for (let i = 0; i < 7; i++) { const an = Math.PI * (0.04 + 0.92 * i / 6), d = (70 + 60 * ((i * 37) % 5) / 4) * k, c = Math.cos(an), s = Math.sin(an) * 0.45; K.line(ctx, r, [[x + c * 14, y + s * 14], [x + c * d * 0.45 - s * 26, y + s * d * 0.45 + 10], [x + c * d * 0.75 + s * 20, y + s * d * 0.75 - 6], [x + c * d * 1.25, y + s * d * 1.25 + 8]], 6, INK, 0.5); } });
  const splat = (ctx, r, x, y, k, col, n) => { for (let i = 0; i < n; i++) { const an = i / n * Math.PI * 2 + 0.5, d = (60 + 70 * ((i * 53) % 7) / 6) * k; K.blob(ctx, r, x + Math.cos(an) * d, y + Math.sin(an) * d * 0.8, (5 + (i * 3) % 7) * Math.max(0.6, k * 0.7), (4 + (i * 5) % 6) * Math.max(0.6, k * 0.7), col, 3); } };
  const streaks = (ctx, r, x, y, len, n, ang, gap) => at(ctx, x, y, ang, 1, () => { for (let i = 0; i < n; i++) K.line(ctx, r, [[-len * (0.5 + 0.5 * r()), (i - (n - 1) / 2) * (gap || 26)], [0, (i - (n - 1) / 2) * (gap || 26)]], 5, INK, 0.3); });
  const feather = (ctx, r, x, y, rot, k, col) => at(ctx, x, y, rot, k, () => { K.shape(ctx, r, [[-150, 0], [-120, -17], [-40, -19], [0, 0], [-40, 17], [-120, 15]], col || CREAM, 5); K.line(ctx, r, [[-176, 0], [-6, 0]], 3.5, INK, 0.2); [-110, -80, -50].forEach(xx => K.line(ctx, r, [[xx, -13], [xx + 14, 0], [xx, 13]], 2.5, INK, 0.2)); K.shape(ctx, r, [[-26, -9], [0, 0], [-26, 9]], RED, 0); });

  const S = {}, INFO = {};

  // ---------- 1. La Main : la grande main du ciel s'abat à plat sur la carte ----------
  function hand(ctx, r, x, tip, sq) {
    const top = tip - 352 + 60 * sq;
    K.shape(ctx, r, [[x - 122, top - 520], [x + 122, top - 520], [x + 134, top + 24], [x - 134, top + 24]], FLESH, 7);
    K.shape(ctx, r, [[x + 150, top + 44], [x + 216, top + 96], [x + 224, top + 196], [x + 192, top + 216], [x + 158, top + 156]], FLESH, 7);
    K.shape(ctx, r, [[x - 152, top], [x + 152, top], [x + 162, top + 192], [x - 162, top + 192]], FLESH, 7);
    [-112, -38, 36, 110].forEach((dx, i) => {
      const L = [128, 152, 146, 116][i] * (1 - 0.32 * sq), b = top + 172;
      K.shape(ctx, r, [[x + dx - 33, b], [x + dx + 33, b], [x + dx + 31, b + L], [x + dx, b + L + 24], [x + dx - 31, b + L]], FLESH, 7);
      K.shape(ctx, r, [[x + dx - 19, b + L - 22], [x + dx + 19, b + L - 22], [x + dx + 15, b + L + 6], [x + dx - 15, b + L + 6]], CREAM, 3.5);
      K.line(ctx, r, [[x + dx - 22, b + L * 0.42], [x + dx + 22, b + L * 0.42]], 3.5, INK, 0.8);
    });
    K.line(ctx, r, [[x - 104, top + 64], [x + 16, top + 86], [x + 112, top + 54]], 4, INK, 1);
    K.line(ctx, r, [[x - 60, top + 120], [x + 70, top + 128]], 3, INK, 1);
  }
  S.main = (ctx, f, r) => {
    const tip = key(f, [[0, 70], [2, 200], [3, 176], [4, 120], [5, 530], [7, 522], [8, 440], [10, 250], [12, 30], [13, -260]]);
    if (f >= 1 && f <= 4) fade(ctx, 0.1 + 0.07 * f, () => K.blob(ctx, r, CX, CY + 60, 150 + 14 * f, 150 + 10 * f, INK, 0));
    if (f >= 5) { cracks(ctx, r, CX, CB - 6, 1.5, key(f, [[5, 1], [9, 1], [13, 0]])); dust(ctx, r, CX, CB - 10, key(f, [[5, 1], [11, 2.1]]), key(f, [[5, 0.9], [8, 0.7], [13, 0]])); }
    if (f === 4) streaks(ctx, r, CX, 150, 120, 5, Math.PI / 2, 70);
    if (f <= 13) hand(ctx, r, CX + (f === 6 ? 5 : f === 7 ? -4 : 0), tip, f === 5 || f === 6 ? 1 : f === 7 ? 0.5 : 0);
    if (f === 5 || f === 6) { star(ctx, r, 150, 600, f === 5 ? 1.3 : 1, RED); star(ctx, r, 492, 610, f === 5 ? 1.2 : 0.9, YELLOW); }
    if (f >= 5 && f <= 9) splat(ctx, r, CX, CB - 30, key(f, [[5, 1.2], [9, 2.6]]), INK, 12);
  };
  INFO.main = { nom: 'La Main', quoi: 'la grande main du ciel s\'abat à plat sur la carte' };

  // ---------- 2. La Mâchoire : deux rangées de dents se referment sur la carte ----------
  // la gencive est un croissant fermé et arrondi (24 décembre) : elle montait avant jusqu'au bord de l'image, coupée au carré sur les cartes voisines
  function jaw(ctx, r, y, dir, jit) {
    const o = [[78, 150], [116, 206], [176, 246], [246, 268], [320, 275], [394, 268], [464, 246], [524, 206], [562, 150]];
    K.shape(ctx, r, [[90, y - dir * 128], [190, y - dir * 112], [320, y - dir * 100], [450, y - dir * 112], [550, y - dir * 128]].concat(o.slice().reverse().map(q => [q[0], y - dir * q[1]])), RED, 7);
    K.line(ctx, r, [[180, y - dir * 214], [250, y - dir * 236], [320, y - dir * 242]], 5, CREAM, 1);
    for (let i = 0; i < 7; i++) { const x = 122 + i * 66, off = Math.abs(i - 3), h = 134 - off * 14, base = y - dir * (h + 4 - off * 5); K.shape(ctx, r, [[x - 32, base], [x + 32, base], [x + (jit || 0), y - dir * off * 9]], CREAM, 6); K.line(ctx, r, [[x - 8, base + dir * 12], [x - 2, base + dir * (h * 0.5)]], 2.5, INK, 0.4); }
  }
  S.machoire = (ctx, f, r) => {
    // ouverte, la gueule est plus petite : elle tient tout entière dans l'image, puis s'efface
    const yU = key(f, [[0, 215], [2, 236], [4, 222], [5, 506], [7, 498], [8, 400], [9, 300], [10, 240], [12, 215]]);
    const yL = key(f, [[0, 600], [2, 582], [4, 588], [5, 436], [7, 444], [8, 530], [9, 566], [10, 590], [12, 600]]);
    const k = key(f, [[0, 0.55], [4, 0.74], [5, 1], [7, 1], [8, 0.9], [10, 0.72], [12, 0.66]]);
    if (f >= 1 && f <= 4) fade(ctx, 0.06 + 0.04 * f, () => K.blob(ctx, r, CX, CY, 150, 205, INK, 0));
    if (f <= 13) { const j = f === 6 ? 7 : f === 7 ? -6 : 0; fade(ctx, key(f, [[0, 0.6], [1, 1], [9, 1], [12, 0]]), () => { at(ctx, CX, yL, 0, k, () => { ctx.translate(-CX, 0); jaw(ctx, r, 0, -1, -j); }); at(ctx, CX, yU, 0, k, () => { ctx.translate(-CX, 0); jaw(ctx, r, 0, 1, j); }); }); }
    if (f >= 2 && f <= 4) [[176, 0.5], [320, 0.8], [464, 0.6]].forEach(q => K.line(ctx, r, [[q[0], yU + 4], [q[0] + 6, yU + (yL - yU) * q[1]]], 3, CREAM, 2));
    if (f === 5 || f === 6) { star(ctx, r, 118, CY, f === 5 ? 1.1 : 0.85, RED); star(ctx, r, 522, CY + 10, f === 5 ? 1.05 : 0.8, RED); }
    if (f >= 5 && f <= 9) splat(ctx, r, CX, CY, key(f, [[5, 1.5], [9, 2.1]]), RED, 14);
    if (f >= 8 && f <= 10) [[212, 60], [320, 96], [428, 50]].forEach(q => { K.line(ctx, r, [[q[0], yU], [q[0] + 4, yU + q[1]]], 3.5, CREAM, 2); K.blob(ctx, r, q[0] + 4, yU + q[1] + 8, 6, 9, CREAM, 2.5); });
    if (f >= 9) fade(ctx, key(f, [[9, 0.9], [15, 0]]), () => [-108, -36, 36, 108].forEach(dx => { K.shape(ctx, r, [[CX + dx - 16, 428], [CX + dx + 16, 428], [CX + dx, 462]], INK, 0); K.shape(ctx, r, [[CX + dx - 16 + 30, 512], [CX + dx + 16 + 30, 512], [CX + dx + 30, 478]], INK, 0); }));
  };
  INFO.machoire = { nom: 'La Mâchoire', quoi: 'deux rangées de dents se referment sur la carte' };

  // ---------- 3. Le Regard : un œil s'ouvre au-dessus et foudroie la carte ----------
  S.rayon = (ctx, f, r) => {
    const open = key(f, [[0, 0.06], [1, 0.35], [3, 1], [9, 1], [11, 0.3], [12, 0.05]]);
    if (f >= 5 && f <= 9) {
      const wt = key(f, [[5, 96], [6, 126], [8, 104], [9, 30]]), wb = key(f, [[5, 250], [6, 320], [8, 276], [9, 60]]);
      K.shape(ctx, r, [[CX - wt / 2, 190], [CX + wt / 2, 190], [CX + wb / 2, 648], [CX - wb / 2, 648]], YELLOW, 7);
      K.shape(ctx, r, [[CX - wt * 0.2, 196], [CX + wt * 0.2, 196], [CX + wb * 0.22, 644], [CX - wb * 0.22, 644]], RED, 0);
      for (let i = 0; i < 7; i++) { const u = (i + 0.5) / 7 - 0.5; K.line(ctx, r, [[CX + u * wt * 0.9, 210], [CX + u * wb * 0.9, 630]], 2.5, INK, 1.2); }
      [0, 1, 2].forEach(i => { const rr = 120 + (f - 5) * 46 + i * 44; fade(ctx, 1 - (f - 5) * 0.16, () => K.line(ctx, r, K.ellipsePts(CX, 652, rr, rr * 0.2, 22).concat([[CX + rr, 652]]), 6 - i, INK, 0.6)); });
      splat(ctx, r, CX, 640, 1.2 + (f - 5) * 0.4, YELLOW, 10);
    }
    if (f === 5 || f === 6) star(ctx, r, CX, 628, f === 5 ? 1.5 : 1.1, CREAM);
    if (f <= 12) {
      if (f >= 3 && f <= 9) for (let i = 0; i < 11; i++) { const a = -Math.PI * (i / 10), l = f === 4 ? 44 : 30; K.line(ctx, r, [[CX + Math.cos(a) * 250, 128 + Math.sin(a) * 120], [CX + Math.cos(a) * (250 + l), 128 + Math.sin(a) * (120 + l)]], 6, INK, 0.3); }
      K.almond(ctx, r, CX, 128, 230, 132, RED, 0, f >= 4 && f <= 9 ? 1 : 0, open);
    }
    if (f >= 9) fade(ctx, key(f, [[9, 0.2], [11, 0.9], [15, 0]]), () => [-70, 0, 74].forEach((dx, i) => { const b = 420 - (f - 9) * 26 - i * 16; K.line(ctx, r, [[CX + dx, b + 150], [CX + dx + 22, b + 100], [CX + dx - 14, b + 50], [CX + dx + 12, b]], 6, ASH, 1.5); }));
    if (f >= 9 && f <= 13) fade(ctx, key(f, [[9, 0.8], [13, 0]]), () => K.line(ctx, r, K.ellipsePts(CX, 652, 150, 30, 20).concat([[CX + 150, 652]]), 7, INK, 1));
  };
  INFO.rayon = { nom: 'Le Regard', quoi: 'un œil s\'ouvre au-dessus de la carte et la foudroie' };

  // ---------- 4. Le Glaive : une épée tombe du ciel et se plante dans la carte ----------
  function glaive(ctx, r, x, tip, rot) {
    at(ctx, x, tip, rot, 1.22, () => {
      K.shape(ctx, r, [[0, 0], [-40, -78], [-40, -520], [40, -520], [40, -78]], CREAM, 7); K.line(ctx, r, [[0, -50], [0, -508]], 3.5, INK, 0.6);
      K.shape(ctx, r, [[-128, -520], [128, -520], [138, -560], [-138, -560]], YELLOW, 7); K.almond(ctx, r, 0, -540, 54, 26, RED, 0, 1, 1);
      K.shape(ctx, r, [[-22, -560], [22, -560], [22, -690], [-22, -690]], RED, 7); K.blob(ctx, r, 0, -716, 30, 30, YELLOW, 6);
    });
  }
  S.glaive = (ctx, f, r) => {
    const tip = key(f, [[0, -500], [3, -340], [4, 90], [5, 606], [15, 606]]);
    if (f <= 3) { at(ctx, CX, 44, f * 0.5, 0.5 + f * 0.25, () => [0, 1, 2, 3].forEach(i => K.line(ctx, r, [[Math.cos(i * Math.PI / 4) * -40, Math.sin(i * Math.PI / 4) * -40], [Math.cos(i * Math.PI / 4) * 40, Math.sin(i * Math.PI / 4) * 40]], 5, YELLOW, 0.3))); fade(ctx, 0.12 + 0.08 * f, () => K.line(ctx, r, [[CX, CT + 20], [CX, CB - 20]], 10 + f * 4, INK, 0.5)); }
    if (f === 4) streaks(ctx, r, CX, -10, 160, 4, Math.PI / 2, 60);
    if (f >= 5) { cracks(ctx, r, CX, 612, 1.7, key(f, [[5, 1], [10, 1], [14, 0]])); dust(ctx, r, CX, CB - 4, key(f, [[5, 0.9], [11, 1.9]]), key(f, [[5, 0.85], [8, 0.6], [13, 0]])); }
    const a = key(f, [[0, 1], [8, 1], [9, 0.8], [10, 0.5], [11, 0.25], [12, 0]]);
    fade(ctx, a, () => glaive(ctx, r, CX, tip, f === 6 ? 0.07 : f === 7 ? -0.05 : f === 8 ? 0.025 : 0));
    if (f === 5 || f === 6) { star(ctx, r, CX - 120, 600, f === 5 ? 1.2 : 0.9, YELLOW); star(ctx, r, CX + 124, 596, f === 5 ? 1.1 : 0.85, RED); }
    if (f >= 9) fade(ctx, key(f, [[9, 0.5], [10, 1], [15, 0]]), () => [[-60, 460, -1.2], [70, 380, -1.9], [-30, 250, -1.4], [84, 160, -1.7], [-90, 110, -1.1], [20, 520, -1.6]].forEach((q, i) => feather(ctx, r, CX + q[0] * (1 + (f - 9) * 0.12), q[1] - (f - 9) * (26 + i * 5), q[2] + (f - 9) * 0.07 * (i % 2 ? 1 : -1), 0.62)));
  };
  INFO.glaive = { nom: 'Le Glaive', quoi: 'une épée tombe du ciel, se plante dans la carte et vibre' };

  // ---------- 5. La Trompette : un coup de trompette qui plie la carte ----------
  S.trompette = (ctx, f, r) => {
    const A = 2.25, dx = Math.cos(A), dy = Math.sin(A), d = key(f, [[0, -460], [3, 0], [4, -34], [5, 26], [9, 0], [10, -70], [12, -460], [13, -1000]]), s = key(f, [[3, 1], [4, 1.32], [5, 0.92], [6, 1.12], [9, 1]]);
    const bx = 462 + dx * d, by = 236 + dy * d;
    if (f >= 5 && f <= 7) fade(ctx, f === 5 ? 0.95 : f === 6 ? 0.6 : 0.3, () => { const w = []; for (let j = 0; j <= 10; j++) { const a = A - 0.62 + 1.24 * j / 10, R = 330 + (f - 5) * 60 + (j % 2) * 46; w.push([462 + Math.cos(a) * R, 236 + Math.sin(a) * R]); } K.shape(ctx, r, [[462 + dx * 20, 236 + dy * 20]].concat(w), CREAM, 7); });
    if (f >= 5 && f <= 10) [0, 1, 2].forEach(i => { const R = 236 + (f - 5) * 74 - i * 78; if (R < 60) return; const pts = []; for (let j = 0; j <= 12; j++) { const a = A - 0.72 + 1.44 * j / 12; pts.push([462 + Math.cos(a) * R, 236 + Math.sin(a) * R]); } fade(ctx, 1 - (f - 5) * 0.13, () => { K.line(ctx, r, pts, 22 - i * 5, INK, 0.8); K.line(ctx, r, pts, 10 - i * 2, i ? YELLOW : RED, 0.8); }); });
    if (f >= 5 && f <= 9) [[-0.45, 0], [0.1, 1], [0.5, 2], [-0.15, 3]].forEach(q => { const R = 190 + (f - 5) * 96 + q[1] * 30, a = A + q[0]; at(ctx, 462 + Math.cos(a) * R, 236 + Math.sin(a) * R, a, 1.5, () => { K.blob(ctx, r, 0, 0, 11, 8, INK, 0); K.line(ctx, r, [[-8, 0], [-34, -6], [-30, 10]], 4.5, INK, 0.2); }); });
    if (f <= 13) at(ctx, bx, by, A, 1, () => {
      K.shape(ctx, r, [[-900, -19], [-84, -19], [-84, 19], [-900, 19]], YELLOW, 7);
      [-330, -280, -230].forEach(x => K.shape(ctx, r, [[x - 15, -50], [x + 15, -50], [x + 15, -19], [x - 15, -19]], YELLOW, 5));
      K.shape(ctx, r, [[-96, -22], [-40, -40 * s], [0, -124 * s], [0, 124 * s], [-40, 40 * s], [-96, 22]], YELLOW, 7);
      K.line(ctx, r, [[-2, -112 * s], [-14, 0], [-2, 112 * s]], 4, INK, 0.6);
      K.shape(ctx, r, [[-560, -30], [-520, -30], [-520, 30], [-560, 30]], RED, 5);
    });
    if (f === 5 || f === 6) star(ctx, r, CX + 10, CY - 10, f === 5 ? 1.5 : 1.1, RED);
    if (f >= 5 && f <= 10) dust(ctx, r, CX - 40, CB - 10, key(f, [[5, 0.8], [10, 1.8]]), key(f, [[5, 0.7], [10, 0]]));
    if (f >= 11) fade(ctx, key(f, [[11, 0.9], [15, 0]]), () => [[236, 560, 0.4], [400, 610, -0.3], [300, 690, 0.2]].forEach(q => at(ctx, q[0], q[1] + (f - 11) * 12, q[2], 1.3, () => { K.blob(ctx, r, 0, 0, 11, 8, INK, 0); K.line(ctx, r, [[9, 0], [9, -34], [24, -28]], 4.5, INK, 0.2); })));
  };
  INFO.trompette = { nom: 'La Trompette', quoi: 'une trompette entre par le coin et souffle la carte' };

  // ---------- 6. Les Plumes : une volée de plumes se plante dans la carte ----------
  S.plumes = (ctx, f, r) => {
    const q = K.rnd(911);
    for (let i = 0; i < 12; i++) {
      const tx = 214 + q() * 212, ty = 300 + q() * 330, hf = i < 3 ? 5 : 5 + (i % 5), a = 2.05 + q() * 0.45, c = Math.cos(a), s = Math.sin(a);
      if (f < hf) { const u = (hf - f) * 250; if (u > 1100) continue; feather(ctx, r, tx - c * u, ty - s * u, a, 1.05); streaks(ctx, r, tx - c * (u + 170), ty - s * (u + 170), 110, 2, a, 16); }
      else if (f <= 15) fade(ctx, key(f, [[11, 1], [15, 0]]), () => { feather(ctx, r, tx + (f >= 12 ? (f - 11) * 3 : 0), ty + (f >= 12 ? (f - 11) * (10 + i) : 0), a + (f === hf + 1 ? 0.09 : f === hf + 2 ? -0.05 : 0) + (f >= 12 ? (f - 11) * 0.08 : 0), 1.05); if (f === hf) star(ctx, r, tx, ty, i < 3 ? 0.8 : 0.5, i % 2 ? RED : YELLOW); });
    }
    if (f === 5 || f === 6) star(ctx, r, 150, CY + 40, f === 5 ? 1 : 0.7, RED);
    if (f >= 5 && f <= 10) splat(ctx, r, CX, CY, key(f, [[5, 1.2], [10, 2.6]]), INK, 10);
  };
  INFO.plumes = { nom: 'Les Plumes', quoi: 'une volée de plumes tranchantes se plante dans la carte, une par une' };

  // ---------- 7. La Roue : une roue bordée d'yeux passe sur la carte ----------
  function wheel(ctx, r, x, y, R, rot) {
    at(ctx, x, y, rot, 1, () => {
      for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4; K.line(ctx, r, [[Math.cos(a) * R * 0.2, Math.sin(a) * R * 0.2], [Math.cos(a) * R * 0.94, Math.sin(a) * R * 0.94]], 13, INK, 0.3); K.line(ctx, r, [[Math.cos(a) * R * 0.2, Math.sin(a) * R * 0.2], [Math.cos(a) * R * 0.94, Math.sin(a) * R * 0.94]], 6, YELLOW, 0.3); }
      const rim = K.ellipsePts(0, 0, R, R, 30).concat([[R, 0]]); K.line(ctx, r, rim, 42, INK, 0.4); K.line(ctx, r, rim, 30, YELLOW, 0.4);
      const inn = K.ellipsePts(0, 0, R * 0.56, R * 0.56, 22).concat([[R * 0.56, 0]]); K.line(ctx, r, inn, 12, INK, 0.3); K.line(ctx, r, inn, 5, CREAM, 0.3);
      for (let i = 0; i < 8; i++) { const a = i * Math.PI / 4 + 0.39; K.almond(ctx, r, Math.cos(a) * R, Math.sin(a) * R, 54, 28, RED, a + Math.PI / 2, 1, 1); }
      K.blob(ctx, r, 0, 0, R * 0.24, R * 0.24, RED, 6); K.almond(ctx, r, 0, 0, 64, 34, YELLOW, -rot, 1, 1);
    });
  }
  S.roue = (ctx, f, r) => {
    const x = key(f, [[0, 800], [2, 742], [3, 720], [4, 566], [5, 320], [6, 140], [7, -60], [8, -300]]), y = 476, R = 186;
    if (f >= 5) fade(ctx, key(f, [[5, 1], [10, 1], [14, 0]]), () => { [600, 648].forEach(yy => { K.line(ctx, r, [[Math.max(x, 20), yy], [620, yy + 4]], 16, INK, 1.2); }); for (let i = 0; i < 9; i++) { const xx = 610 - i * 66; if (xx > Math.max(x, 20)) K.line(ctx, r, [[xx, 596], [xx - 22, 654]], 5, CREAM, 0.6); } });
    if (f >= 1 && f <= 9) dust(ctx, r, Math.min(640, x + 230), CB - 8, key(f, [[1, 0.7], [9, 1.7]]), key(f, [[1, 0.5], [5, 0.9], [9, 0]]));
    if (f <= 3) streaks(ctx, r, 640, 380 + f * 30, 80, 3, Math.PI, 40);
    if (f <= 8) wheel(ctx, r, x, y + (f === 5 ? 8 : 0), R, -x / R);
    if (f === 5 || f === 6) { star(ctx, r, CX - 30, 628, f === 5 ? 1.4 : 1, RED); star(ctx, r, CX + 150, 300, f === 5 ? 0.9 : 0.7, YELLOW); }
    if (f >= 5 && f <= 10) splat(ctx, r, CX, CB - 40, key(f, [[5, 1.3], [10, 2.8]]), INK, 12);
  };
  INFO.roue = { nom: 'La Roue', quoi: 'une roue bordée d\'yeux arrive de la droite et roule sur la carte' };

  // ---------- 8. La Corde : un nœud coulant descend, se serre, et tire la carte vers le haut ----------
  S.corde = (ctx, f, r) => {
    const ly = key(f, [[0, 60], [1, 160], [2, 250], [3, 330], [4, 470], [5, 404], [6, 396], [7, 404], [8, 400], [9, 300], [10, 180], [11, 50], [12, -120]]);
    const rx = key(f, [[0, 80], [2, 120], [3, 200], [4, 176], [5, 146], [8, 146], [9, 110], [11, 80]]), ry = key(f, [[0, 44], [3, 74], [4, 52], [5, 34], [8, 34], [9, 44]]);
    const sway = f === 6 ? 14 : f === 7 ? -10 : f === 8 ? 5 : f < 4 ? Math.sin(f * 1.7) * 16 : 0;
    if (f <= 12) {
      const rope = [[CX + sway * 0.2, -30], [CX + sway * 0.6, (ly - ry) * 0.5], [CX + sway, ly - ry]];
      K.line(ctx, r, rope, 34, INK, f >= 5 && f <= 8 ? 0.3 : 2); K.line(ctx, r, rope, 21, CREAM, f >= 5 && f <= 8 ? 0.3 : 2);
      for (let i = 0; i < 9; i++) { const yy = (ly - ry) * (i + 0.5) / 9, xx = CX + sway * (0.2 + 0.8 * (i + 0.5) / 9); K.line(ctx, r, [[xx - 10, yy - 9], [xx + 10, yy + 9]], 4, INK, 0.2); }
      const loop = K.ellipsePts(CX + sway, ly, rx, ry, 24).concat([[CX + sway + rx, ly]]); K.line(ctx, r, loop, 34, INK, 0.6); K.line(ctx, r, loop, 21, CREAM, 0.6);
      K.blob(ctx, r, CX + sway, ly - ry, 28, 24, CREAM, 7);
    }
    if (f === 5 || f === 6) { star(ctx, r, CX - 190, 404, f === 5 ? 1.1 : 0.8, YELLOW); star(ctx, r, CX + 192, 400, f === 5 ? 1.1 : 0.8, RED); }
    if (f >= 5 && f <= 8) { streaks(ctx, r, 150, 700, 130, 3, -Math.PI / 2, 26); streaks(ctx, r, 490, 700, 130, 3, -Math.PI / 2, 26); }
    if (f >= 8 && f <= 12) dust(ctx, r, CX, CB - 6, key(f, [[8, 0.8], [12, 1.7]]), key(f, [[8, 0.8], [12, 0]]));
  };
  INFO.corde = { nom: 'La Corde', quoi: 'un nœud coulant descend, se serre autour de la carte et la tire d\'un coup sec', carte: 'à l\'impact, soulever la carte de 40 px puis la relâcher' };

  // ---------- 9. Le Calice : le vin versé d'en haut noie la carte (Melchisédech) ----------
  S.calice = (ctx, f, r) => {
    const cy = key(f, [[0, -140], [2, 150], [11, 150], [13, -200]]), rot = key(f, [[2, 0], [3, -0.9], [4, -1.6], [9, -1.6], [10, -0.9], [11, 0]]);
    if (f >= 5) { const low = Math.min(CB + 20, 310 + (f - 4) * 82), a = key(f, [[5, 0.92], [10, 0.92], [15, 0]]); fade(ctx, a, () => { const pts = [[196, 300], [444, 300]]; for (let i = 0; i <= 8; i++) pts.push([444 - i * 31, low + (i % 2 ? 34 : 0) + (f >= 10 ? (i % 3) * (f - 9) * 12 : 0)]); K.shape(ctx, r, pts, RED, 6); [[250, 0.5], [330, 0.7], [400, 0.4]].forEach(q => K.line(ctx, r, [[q[0], 320], [q[0] - 6, 310 + (low - 310) * q[1]]], 4, CREAM, 1)); }); }
    if (f >= 7) fade(ctx, key(f, [[7, 0.9], [11, 0.9], [15, 0]]), () => K.blob(ctx, r, CX, CB + 26, 110 + (f - 7) * 16, 20, RED, 5));
    if (f >= 4 && f <= 9) { const w = f === 4 ? 14 : 30; K.line(ctx, r, [[372, cy + 20], [340, cy + 70], [326, 220], [322, 318]], w + 11, INK, 1); K.line(ctx, r, [[372, cy + 20], [340, cy + 70], [326, 220], [322, 318]], w, RED, 1); }
    if (f === 5 || f === 6) { star(ctx, r, CX, 322, f === 5 ? 1.5 : 1.1, RED); }
    if (f >= 5 && f <= 9) splat(ctx, r, CX, 320, key(f, [[5, 1.5], [9, 3]]), RED, 14);
    if (f <= 13) at(ctx, 476, cy, rot, 1.45, () => {
      K.shape(ctx, r, [[-22, 96], [22, 96], [14, 20], [-14, 20]], YELLOW, 6); K.blob(ctx, r, 0, 58, 22, 13, RED, 5);
      K.shape(ctx, r, [[-66, 112], [66, 112], [50, 92], [-50, 92]], YELLOW, 6);
      K.shape(ctx, r, [[-84, -84], [84, -84], [72, -10], [30, 24], [-30, 24], [-72, -10]], YELLOW, 7);
      K.line(ctx, r, [[-78, -62], [78, -62]], 4, INK, 0.6); K.almond(ctx, r, 0, -26, 58, 28, RED, 0, 1, 1);
    });
  };
  INFO.calice = { nom: 'Le Calice', quoi: 'un calice se penche et le vin noie la carte (Melchisédech)' };

  // ---------- 10. La Faux : elle balaie la carte de haut en bas et la fend ----------
  function scythe(ctx, r) {   // repère : le manche est tenu en (0, 0) et part vers la gauche, la lame pend au bout
    K.line(ctx, r, [[50, 0], [-380, 0]], 24, INK, 0.6); K.line(ctx, r, [[50, 0], [-380, 0]], 12, YELLOW, 0.6);
    K.shape(ctx, r, [[-396, -18], [-360, -16], [-338, 64], [-272, 176], [-170, 246], [-266, 226], [-352, 158], [-394, 64]], CREAM, 7);
    K.line(ctx, r, [[-378, 34], [-332, 134], [-250, 204]], 3, INK, 0.3);
  }
  S.faux = (ctx, f, r) => {
    const th = key(f, [[0, 0.62], [3, 0.94], [4, 0.1], [5, -0.67], [6, -1.12], [7, -1.36], [15, -1.36]]);
    const swoosh = (a0, a1, al) => fade(ctx, al, () => { const pts = []; for (let i = 0; i <= 8; i++) { const t = a0 + (a1 - a0) * i / 8; pts.push([650 - 420 * Math.cos(t), 260 - 420 * Math.sin(t)]); } K.line(ctx, r, pts, 34, INK, 0.5); K.line(ctx, r, pts, 18, CREAM, 0.5); });
    if (f <= 3) fade(ctx, 0.14 + 0.07 * f, () => K.line(ctx, r, [[232, 318], [420, 612]], 8 + f * 3, INK, 0.6));
    if (f === 4) swoosh(0.94, 0.1, 0.8); if (f === 5) swoosh(0.4, -0.67, 0.9); if (f === 6) swoosh(-0.3, -1.12, 0.5);
    if (f >= 5) {
      const open = key(f, [[5, 4], [7, 18], [12, 18]]), a = key(f, [[5, 1], [10, 1], [14, 0]]);
      fade(ctx, a, () => { K.line(ctx, r, [[210, 296], [436, 632]], 22 + open, INK, 0.5); K.line(ctx, r, [[216, 304], [430, 624]], 7 + open, RED, 0.5); });
      fade(ctx, key(f, [[5, 1], [9, 1], [13, 0]]), () => { for (let i = 0; i < 14; i++) { const an = -2.9 + i * 0.44, d = 70 + (f - 5) * (22 + (i % 4) * 9), x = CX + Math.cos(an) * d, y = CY + Math.sin(an) * d * 0.9 + (f - 5) * (f - 5) * 1.2; K.line(ctx, r, [[x, y], [x + Math.cos(an + 0.8 + f * 0.3) * 38, y + Math.sin(an + 0.8 + f * 0.3) * 38]], 6, i % 3 ? YELLOW : INK, 0.3); } });
    }
    if (f <= 8) fade(ctx, key(f, [[0, 1], [6, 1], [8, 0]]), () => at(ctx, 650, 260, th, 1, () => scythe(ctx, r)));
    if (f === 5 || f === 6) star(ctx, r, CX + 6, CY - 8, f === 5 ? 1.4 : 1.0, YELLOW);
  };
  INFO.faux = { nom: 'La Faux', quoi: 'une faux balaie la carte de haut en bas et la fend en biais' };

  // ---------- 11. La Flèche : la mire se resserre, la flèche se plante et vibre ----------
  function arrow(ctx, r) {   // pointe en (0, 0), le fût part vers la droite
    K.line(ctx, r, [[10, 0], [330, 0]], 16, INK, 0.3); K.line(ctx, r, [[10, 0], [330, 0]], 7, YELLOW, 0.3);
    K.shape(ctx, r, [[-8, 0], [52, -26], [38, 0], [52, 26]], CREAM, 6);
    [-1, 1].forEach(sg => [262, 292].forEach(xx => K.shape(ctx, r, [[xx, 0], [xx + 44, sg * 38], [xx + 70, sg * 38], [xx + 30, 0]], RED, 5)));
  }
  S.fleche = (ctx, f, r) => {
    const ang = -0.34;
    if (f <= 4) { const R = key(f, [[0, 260], [4, 74]]); fade(ctx, 0.4 + 0.15 * f, () => { [0, 1, 2, 3].forEach(i => { const a0 = i * Math.PI / 2 + 0.25 + f * 0.22, pts = []; for (let j = 0; j <= 6; j++) { const a = a0 + j * 0.17; pts.push([CX + Math.cos(a) * R, CY + Math.sin(a) * R]); } K.line(ctx, r, pts, 8, INK, 0.4); }); [0, 1, 2, 3].forEach(i => { const a = i * Math.PI / 2; K.line(ctx, r, [[CX + Math.cos(a) * (R + 16), CY + Math.sin(a) * (R + 16)], [CX + Math.cos(a) * (R + 50), CY + Math.sin(a) * (R + 50)]], 6, INK, 0.2); }); K.blob(ctx, r, CX, CY, 9, 9, RED, 3); }); }
    if (f === 4) at(ctx, CX, CY, ang, 1, () => { at(ctx, 190, 0, 0, 1, () => arrow(ctx, r)); [-34, 0, 34].forEach(dy => K.line(ctx, r, [[420, dy], [700, dy]], 6, INK, 0.3)); });
    if (f >= 5 && f <= 13) { const q = f === 5 ? 0.11 : f === 6 ? -0.09 : f === 7 ? 0.06 : f === 8 ? -0.03 : 0, a = key(f, [[5, 1], [10, 1], [13, 0]]); cracks(ctx, r, CX, CY + 16, 1.25, a); fade(ctx, a, () => at(ctx, CX, CY, ang + q, 1, () => arrow(ctx, r))); }
    if (f === 5 || f === 6) star(ctx, r, CX, CY, f === 5 ? 1.5 : 1.0, RED);
    if (f >= 5 && f <= 10) splat(ctx, r, CX, CY, 0.8 + (f - 5) * 0.3, RED, 9);
  };
  INFO.fleche = { nom: 'La Flèche', quoi: 'une mire se resserre sur la carte, la flèche s\'y plante et vibre' };

  // ---------- 12. Le Tampon : il s'abat, se relève, et laisse sa marque rouge ----------
  function stamp(ctx, r, sq) {   // semelle en bas, centrée en (0, 0)
    K.shape(ctx, r, [[-34, -60 + 18 * sq], [-26, -190 + 34 * sq], [26, -190 + 34 * sq], [34, -60 + 18 * sq]], YELLOW, 7);
    K.blob(ctx, r, 0, -212 + 34 * sq, 52, 40, YELLOW, 7);
    K.shape(ctx, r, [[-126, -66 + 18 * sq], [126, -66 + 18 * sq], [142, -4], [-142, -4]], RED, 7);
    K.shape(ctx, r, [[-152, -8], [152, -8], [152, 14], [-152, 14]], INK, 4);
  }
  S.tampon = (ctx, f, r) => {
    const y = key(f, [[0, -200], [3, 90], [4, 270], [5, CY + 8], [6, CY + 8], [7, CY - 50], [9, 110], [11, -320], [15, -320]]);
    if (f <= 4) fade(ctx, 0.12 + 0.07 * f, () => K.blob(ctx, r, CX, CY + 10, 190 - f * 8, 70 - f * 4, INK, 0));
    if (f >= 7) fade(ctx, key(f, [[7, 1], [12, 1], [15, 0.15]]), () => at(ctx, CX, CY, -0.17, 1, () => {
      const ring = K.ellipsePts(0, 0, 122, 122, 22); ring.push(ring[0]);
      K.line(ctx, r, ring, 15, RED, 0.8); K.line(ctx, r, [[-70, -70], [70, 70]], 18, RED, 0.8); K.line(ctx, r, [[70, -70], [-70, 70]], 18, RED, 0.8);
      [[-150, -40], [146, 60], [-30, 150], [40, -152]].forEach(q => K.blob(ctx, r, q[0], q[1], 9, 7, RED, 0));
    }));
    if (f <= 11) at(ctx, CX, y, f < 5 ? -0.05 : 0, 1.25, () => stamp(ctx, r, f === 5 ? 1 : f === 6 ? 0.5 : 0));
    if (f === 5 || f === 6) { star(ctx, r, CX - 214, CY + 16, f === 5 ? 1.15 : 0.85, YELLOW); star(ctx, r, CX + 214, CY + 12, f === 5 ? 1.15 : 0.85, RED); }
    if (f >= 5 && f <= 9) splat(ctx, r, CX, CY, 1.3 + (f - 5) * 0.3, RED, 10);
    if (f >= 5) dust(ctx, r, CX, CB - 4, key(f, [[5, 0.8], [11, 1.7]]), key(f, [[5, 0.7], [8, 0.5], [12, 0]]));
  };
  INFO.tampon = { nom: 'Le Tampon', quoi: 'un grand tampon s\'abat sur la carte, se relève et laisse sa marque rouge' };

  // ---------- 13. La Gomme : trois passages, et il ne reste que du blanc ----------
  function eraser(ctx, r) {
    K.shape(ctx, r, [[-86, -46], [8, -46], [8, 46], [-86, 46]], RED, 7); K.shape(ctx, r, [[8, -46], [86, -46], [86, 46], [8, 46]], BLUE, 7);
    K.line(ctx, r, [[-68, -20], [-12, -20]], 3.5, INK, 0.3); K.line(ctx, r, [[-68, 0], [-30, 0]], 3.5, INK, 0.3);
  }
  S.gomme = (ctx, f, r) => {
    const rows = [[5, CT + 84, 1], [7, CY + 8, -1], [9, CB - 86, 1]];
    rows.forEach(q => { const done = f - q[0]; if (done < -1) return; const a = key(f, [[q[0], 1], [12, 1], [15, 0]]);
      const x0 = done >= 0 ? 168 : q[2] > 0 ? 168 : 330, x1 = done >= 0 ? 472 : q[2] > 0 ? 310 : 472;
      fade(ctx, a, () => K.shape(ctx, r, [[x0, q[1] - 48], [x1, q[1] - 52], [x1 + 5, q[1] + 46], [x0 - 5, q[1] + 50]], '#fdfaf0', 5)); });
    if (f >= 5) fade(ctx, key(f, [[5, 1], [12, 1], [15, 0]]), () => { for (let i = 0; i < 16; i++) { const st = [5, 7, 9][i % 3]; if (f < st) continue; const x = 186 + (i * 53) % 272, y0 = [CT + 130, CY + 54, CB - 40][i % 3]; K.blob(ctx, r, x, y0 + (f - st) * (10 + (i % 5) * 4), 8, 5, i % 2 ? RED : ASH, 2.5); } });
    const pos = f <= 3 ? [key(f, [[0, 40], [3, 150]]), key(f, [[0, 110], [3, CT + 76]])] : f === 4 ? [300, CT + 84] : f === 5 ? [506, CT + 84] : f === 6 ? [340, CY + 8] : f === 7 ? [134, CY + 8] : f === 8 ? [300, CB - 86] : f === 9 ? [506, CB - 86] : [506 + (f - 9) * 64, CB - 86 - (f - 9) * 44];
    if (f <= 12) at(ctx, pos[0], pos[1], f <= 3 ? -0.5 + f * 0.1 : (f % 2 ? 0.15 : -0.15), 1.15, () => eraser(ctx, r));
    if (f === 4 || f === 8) [-30, 0, 30].forEach(dy => K.line(ctx, r, [[pos[0] - 250, pos[1] + dy], [pos[0] - 110, pos[1] + dy]], 6, INK, 0.3));
    if (f === 6) [-30, 0, 30].forEach(dy => K.line(ctx, r, [[pos[0] + 110, pos[1] + dy], [pos[0] + 250, pos[1] + dy]], 6, INK, 0.3));
    if (f === 5) star(ctx, r, 476, CT + 84, 0.9, YELLOW); if (f === 7) star(ctx, r, 164, CY + 8, 0.9, YELLOW); if (f === 9) star(ctx, r, 476, CB - 86, 0.9, YELLOW);
  };
  INFO.gomme = { nom: 'La Gomme', quoi: 'une gomme passe trois fois sur la carte et ne laisse que du blanc', carte: 'les dégâts tombent au premier passage (image 5)' };

  // ---------- 14. L'Étoile : une étoile tombe et s'écrase sur la carte ----------
  const star5 = (ctx, r, x, y, R, col, rot, lw) => { const pts = []; for (let i = 0; i < 10; i++) { const a = (rot || 0) - Math.PI / 2 + i * Math.PI / 5, d = i % 2 ? R * 0.46 : R; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } K.shape(ctx, r, pts, col, lw === undefined ? 6 : lw); };
  S.etoile = (ctx, f, r) => {
    const px = key(f, [[0, 600], [3, 520], [4, 440], [5, CX]]), py = key(f, [[0, -110], [3, 100], [4, 290], [5, CY]]);
    if (f <= 4) {
      const L = 220 + f * 60;
      K.shape(ctx, r, [[px - 46, py + 26], [px + 30, py - 44], [px + L * 0.62, py - L], [px + L * 0.5, py - L * 0.86]], YELLOW, 6);
      K.shape(ctx, r, [[px - 20, py + 10], [px + 12, py - 20], [px + L * 0.42, py - L * 0.7]], RED, 0);
      star5(ctx, r, px, py, 54 + f * 9, YELLOW, f * 0.5); star5(ctx, r, px, py, 22 + f * 4, CREAM, f * 0.5, 0);
      fade(ctx, 0.12 + 0.07 * f, () => K.blob(ctx, r, CX, CY + 20, 60 + f * 22, 30 + f * 10, INK, 0));
    }
    if (f === 5 || f === 6) { star(ctx, r, CX, CY, f === 5 ? 2.3 : 1.6, YELLOW); star(ctx, r, CX, CY, f === 5 ? 1.3 : 0.9, RED); }
    if (f >= 5) {
      cracks(ctx, r, CX, CY + 40, 1.6, key(f, [[5, 1], [10, 1], [14, 0]]));
      fade(ctx, key(f, [[5, 1], [10, 1], [14, 0]]), () => { for (let i = 0; i < 12; i++) { const an = i / 12 * Math.PI * 2 + 0.3, d = 80 + (f - 5) * (26 + (i % 4) * 10), x = CX + Math.cos(an) * d, y = CY + Math.sin(an) * d * 0.8 + (f - 5) * (f - 5) * 1.6; star5(ctx, r, x, y, 15 - (f - 5) * 0.8, i % 2 ? YELLOW : RED, f * 0.6 + i, 3); } });
      if (f >= 7) fade(ctx, key(f, [[7, 1], [11, 1], [15, 0]]), () => { star5(ctx, r, CX, CY + 6, 60 - (f - 7) * 3, ASH, 0.3, 6); [[-18, -92], [22, -128], [-4, -168]].forEach((q, i) => K.blob(ctx, r, CX + q[0], CY + q[1] - (f - 7) * 10, 16 + i * 5, 12 + i * 4, null, 4)); });
      dust(ctx, r, CX, CB - 4, key(f, [[5, 0.9], [11, 1.8]]), key(f, [[5, 0.8], [8, 0.55], [13, 0]]));
    }
  };
  INFO.etoile = { nom: 'L\'Étoile', quoi: 'une étoile tombe du ciel en biais et s\'écrase sur la carte' };

  // ---------- 15. La Vague : un mur d'eau se lève, se recourbe et s'abat ----------
  S.vague = (ctx, f, r) => {
    const foam = (pts) => pts.forEach((q, i) => K.blob(ctx, r, q[0], q[1], 26 + (i % 3) * 8, 20 + (i % 2) * 8, CREAM, 5));
    if (f <= 4) {
      const h = key(f, [[0, 120], [3, 560], [4, 640]]), x = key(f, [[0, 230], [3, 260], [4, 300]]), top = 760 - h, curl = f === 4 ? 190 : f === 3 ? 90 : 26;
      K.shape(ctx, r, [[x - 190, 700], [x - 196, 700 - (h - 60) * 0.45], [x - 150, top + 60], [x - 70, top], [x + curl, top + 30], [x + curl + 30, top + 130], [x + curl - 60, top + 96], [x - 6, top + 140], [x + 14, 700 - (h - 60) * 0.4], [x + 60, 700]], BLUE, 8);
      K.line(ctx, r, [[x - 60, top + 60], [x - 34, top + 60 + h * 0.25], [x - 50, top + 60 + h * 0.5]], 5, CREAM, 1); K.line(ctx, r, [[x - 130, top + 120], [x - 114, top + 120 + h * 0.3]], 5, CREAM, 1);
      foam([[x - 60, top + 4], [x + curl * 0.4, top + 6], [x + curl, top + 34], [x + curl + 22, top + 110]]);
      foam([-180, -128, -74, -20, 34, 70].map((d, i) => [x + d, 700 + (i % 2) * 8]));
      fade(ctx, 0.12 + 0.06 * f, () => K.blob(ctx, r, CX, CB, 150, 26, INK, 0));
    } else if (f <= 12) {
      const top = key(f, [[5, 250], [7, 400], [10, 560], [12, 700]]), x = key(f, [[5, 318], [8, 326], [12, 336]]), base = 704, side = Math.min(top + 170, base - 20);
      fade(ctx, key(f, [[5, 1], [10, 1], [12, 0.5]]), () => {
        K.shape(ctx, r, [[x - 246, base], [x - 236, side], [x - 180, Math.min(top + 46, base - 12)], [x - 90, top + 6], [x + 20, top], [x + 120, Math.min(top + 40, base - 12)], [x + 196, Math.min(top + 130, base - 16)], [x + 240, base]], BLUE, 8);
        if (top < 520) { K.line(ctx, r, [[x - 160, top + 100], [x - 30, top + 80], [x + 90, top + 130]], 6, CREAM, 1.5); K.line(ctx, r, [[x - 170, top + 170], [x - 20, top + 164]], 6, CREAM, 1.5); }
        foam([[x - 180, Math.min(top + 44, base)], [x - 80, top + 2], [x + 28, top - 4], [x + 124, Math.min(top + 40, base)], [x + 200, Math.min(top + 134, base)]]);
        foam([-236, -186, -132, -78, -24, 30, 84, 138, 190, 232].map((d, i) => [x + d, base + (i % 2) * 8]));
      });
    }
    if (f === 5 || f === 6) { star(ctx, r, CX - 30, CY - 150, f === 5 ? 1.4 : 1.0, CREAM); star(ctx, r, CX + 150, CY + 10, f === 5 ? 1.0 : 0.7, CREAM); }
    if (f >= 5 && f <= 12) fade(ctx, key(f, [[5, 1], [10, 1], [12, 0]]), () => { for (let i = 0; i < 14; i++) { const an = -Math.PI + i * 0.24, d = 150 + (f - 5) * (30 + (i % 4) * 10), x = CX + Math.cos(an) * d, y = CY - 60 + Math.sin(an) * d * 0.9 + (f - 5) * (f - 5) * 3; K.blob(ctx, r, x, y, 9 + (i % 3) * 3, 12 + (i % 3) * 4, BLUE, 4); } });
    if (f >= 8) fade(ctx, key(f, [[8, 0.7], [12, 0.7], [15, 0]]), () => { K.blob(ctx, r, CX + 20, CB + 6, 190, 22, BLUE, 5); [[-90, 4], [60, 8], [150, 2]].forEach(q => K.line(ctx, r, [[CX + q[0] - 20, CB + q[1]], [CX + q[0] + 20, CB + q[1]]], 4, CREAM, 0.5)); });
  };
  INFO.vague = { nom: 'La Vague', quoi: 'un mur d\'eau se lève à gauche, se recourbe et s\'abat sur la carte' };


  // ---------- 16. Le Poing : la Main de Dieu a replié tous ses doigts ; un seul coup, énorme ----------
  function fistDown(ctx, r, x, bot) {
    const top = bot - 300;
    K.shape(ctx, r, [[x - 110, top - 560], [x + 110, top - 560], [x + 128, top + 30], [x - 128, top + 30]], FLESH, 7);
    K.shape(ctx, r, [[x - 170, top], [x + 170, top], [x + 184, bot - 60], [x + 150, bot], [x - 150, bot], [x - 184, bot - 60]], FLESH, 8);
    [-114, -38, 38, 114].forEach((dx, i) => { K.blob(ctx, r, x + dx, bot - 6, 42, 34, FLESH, 7); K.line(ctx, r, [[x + dx - 20, bot - 26], [x + dx + 20, bot - 26]], 4, INK, 0.6); if (i) K.line(ctx, r, [[x + dx - 38, bot - 150], [x + dx - 38, bot - 34]], 4, INK, 0.6); });
    K.shape(ctx, r, [[x - 196, bot - 150], [x + 80, bot - 130], [x + 100, bot - 96], [x + 80, bot - 62], [x - 190, bot - 76], [x - 212, bot - 112]], FLESH, 7);
    K.shape(ctx, r, [[x + 30, bot - 122], [x + 78, bot - 118], [x + 74, bot - 76], [x + 30, bot - 80]], CREAM, 3.5);
    K.almond(ctx, r, x, top + 86, 72, 40, RED, 0, 1, 1);
  }
  S.poing = (ctx, f, r) => {
    const bot = key(f, [[0, -40], [2, 170], [3, 130], [4, 70], [5, 644], [7, 636], [9, 560], [11, 300], [13, -80]]);
    if (f >= 1 && f <= 4) fade(ctx, 0.12 + 0.08 * f, () => K.blob(ctx, r, CX, CY + 80, 170 + 18 * f, 170 + 12 * f, INK, 0));
    if (f >= 5) { cracks(ctx, r, CX, CB - 4, 2.2, key(f, [[5, 1], [10, 1], [14, 0]])); cracks(ctx, r, CX - 30, CB + 16, 1.3, key(f, [[5, 1], [10, 1], [14, 0]])); dust(ctx, r, CX, CB - 10, key(f, [[5, 1.2], [11, 2.6]]), key(f, [[5, 1], [9, 0.8], [14, 0]])); }
    if (f >= 5 && f <= 9) fade(ctx, key(f, [[5, 0.9], [9, 0]]), () => K.blob(ctx, r, CX, CB - 6, 200 + (f - 5) * 44, 56 + (f - 5) * 14, null, 9));
    if (f === 4) streaks(ctx, r, CX, 130, 170, 7, Math.PI / 2, 56);
    if (f <= 13) fistDown(ctx, r, CX + (f === 6 ? 8 : f === 7 ? -6 : f === 8 ? 3 : 0), bot);
    if (f === 5 || f === 6) { star(ctx, r, 116, 624, f === 5 ? 1.7 : 1.3, RED); star(ctx, r, 524, 632, f === 5 ? 1.6 : 1.2, YELLOW); star(ctx, r, CX + 10, 730, f === 5 ? 1.1 : 0.8, CREAM); }
    if (f >= 5 && f <= 10) splat(ctx, r, CX, CB - 30, key(f, [[5, 1.6], [10, 3.4]]), INK, 16);
  };
  INFO.poing = { nom: 'Le Poing', quoi: 'la Main ferme le poing et l\'abat : un seul coup, énorme, la page se fend' };

  // ---------- 17. Le Doigt : la Main montre un héros ; aucun dégât, mais son prochain coup ne tombera que sur lui ----------
  function fingerDown(ctx, r, x, tip) {
    const top = tip - 470;
    K.shape(ctx, r, [[x - 40, top - 520], [x + 190, top - 520], [x + 206, top + 40], [x - 60, top + 40]], FLESH, 7);
    K.shape(ctx, r, [[x - 78, top], [x + 226, top], [x + 236, top + 170], [x - 86, top + 170]], FLESH, 7);
    [88, 150, 212].forEach(dx => { K.shape(ctx, r, [[x + dx - 31, top + 150], [x + dx + 31, top + 150], [x + dx + 32, top + 206], [x + dx + 16, top + 226], [x + dx - 16, top + 226], [x + dx - 32, top + 206]], FLESH, 7); K.line(ctx, r, [[x + dx - 18, top + 198], [x + dx + 18, top + 198]], 3.5, INK, 0.6); });
    K.shape(ctx, r, [[x - 84, top + 96], [x + 60, top + 116], [x + 70, top + 150], [x - 76, top + 150]], FLESH, 7);
    K.shape(ctx, r, [[x - 36, top + 150], [x + 36, top + 150], [x + 34, tip - 34], [x, tip], [x - 34, tip - 34]], FLESH, 7);
    K.line(ctx, r, [[x - 22, top + 290], [x + 22, top + 290]], 3.5, INK, 0.8);
    K.shape(ctx, r, [[x - 19, tip - 62], [x + 19, tip - 62], [x + 15, tip - 26], [x - 15, tip - 26]], CREAM, 3.5);
    K.almond(ctx, r, x + 74, top + 64, 54, 30, RED, 0, 1, 1);
  }
  S.doigt = (ctx, f, r) => {
    const tip = key(f, [[0, -80], [3, 150], [4, 120], [5, 300], [6, 290], [12, 292], [14, 100], [15, -120]]);
    if (f >= 5) fade(ctx, key(f, [[5, 1], [12, 1], [15, 0.55]]), () => {
      const n = 40, part = key(f, [[5, 0.25], [9, 1]]), pts = [];
      for (let i = 0; i <= Math.round(n * part); i++) { const a = -Math.PI / 2 + i / n * Math.PI * 2; pts.push([CX + Math.cos(a) * 176, CY + 12 + Math.sin(a) * 236]); }
      ctx.save(); ctx.setLineDash([26, 18]); K.line(ctx, r, pts, 9, RED, 0.6); ctx.restore();
    });
    if (f <= 14) fingerDown(ctx, r, CX + (f === 5 ? 3 : f === 6 ? -2 : 0), tip);
    if (f === 5 || f === 6) { [[-70, -10], [70, -10], [-96, 40], [96, 40]].forEach(q => K.line(ctx, r, [[CX + q[0] * 0.6, 300 + q[1] * 0.4 + 30], [CX + q[0] * 1.3, 300 + q[1] + 30]], 6, RED, 0.3)); }
  };
  INFO.doigt = { nom: 'Le Doigt', quoi: 'l\'index de la Main descend et désigne la carte ; un cercle rouge pointillé se trace autour d\'elle' };

  window.strikeNames = Object.keys(S);
  window.strikeInfo = INFO;
  // Boîte à outils des coups, pour strikesanges.js (un coup propre à chaque ange) : il ajoute les siens dans la même table.
  window.strikeKit = { at: at, fade: fade, key: key, star: star, dust: dust, cracks: cracks, splat: splat, streaks: streaks, feather: feather, CX: CX, CY: CY, CT: CT, CB: CB, ASH: ASH,
    add: (name, info, fn) => { S[name] = fn; INFO[name] = info; window.strikeNames.push(name); } };
  window.strikeSize = [640, 800]; window.strikeFrames = 16; window.strikeImpact = 5;
  window.drawStrike = function (ctx, name, f, seed) { const fn = S[name]; if (!fn) return false; ctx.save(); fn(ctx, f, K.rnd((seed || 23) + (f % 3) * 17)); ctx.restore(); return true; };
})();
