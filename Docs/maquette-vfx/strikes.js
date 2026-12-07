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
  function jaw(ctx, r, y, dir, jit) {
    K.shape(ctx, r, [[60, y - dir * 164], [190, y - dir * 118], [320, y - dir * 102], [450, y - dir * 118], [580, y - dir * 164], [604, y - dir * 560], [36, y - dir * 560]], RED, 7);
    for (let i = 0; i < 7; i++) { const x = 104 + i * 72, off = Math.abs(i - 3), h = 134 - off * 14, base = y - dir * (h + 4 - off * 5); K.shape(ctx, r, [[x - 35, base], [x + 35, base], [x + (jit || 0), y - dir * off * 9]], CREAM, 6); K.line(ctx, r, [[x - 8, base + dir * 12], [x - 2, base + dir * (h * 0.5)]], 2.5, INK, 0.4); }
  }
  S.machoire = (ctx, f, r) => {
    const yU = key(f, [[0, 40], [2, 124], [4, 70], [5, 506], [7, 498], [8, 410], [10, 190], [12, -10], [13, -300]]);
    const yL = key(f, [[0, 900], [2, 806], [4, 866], [5, 436], [7, 444], [8, 540], [10, 760], [12, 930], [13, 1200]]);
    if (f >= 1 && f <= 4) fade(ctx, 0.14 + 0.08 * f, () => K.shape(ctx, r, [[70, yU - 110], [570, yU - 110], [590, yL + 110], [50, yL + 110]], INK, 0));
    if (f <= 13) { const j = f === 6 ? 7 : f === 7 ? -6 : 0; jaw(ctx, r, yL, -1, -j); jaw(ctx, r, yU, 1, j); }
    if (f >= 2 && f <= 4) [[176, 0.5], [320, 0.8], [464, 0.6]].forEach(q => K.line(ctx, r, [[q[0], yU + 4], [q[0] + 6, yU + (yL - yU) * q[1]]], 3, CREAM, 2));
    if (f === 5 || f === 6) { star(ctx, r, 120, CY, f === 5 ? 1.25 : 0.95, RED); star(ctx, r, 520, CY + 10, f === 5 ? 1.2 : 0.9, RED); }
    if (f >= 5 && f <= 9) splat(ctx, r, CX, CY, key(f, [[5, 1.6], [9, 3]]), RED, 14);
    if (f >= 8 && f <= 11) [[212, 60], [320, 96], [428, 50]].forEach(q => { K.line(ctx, r, [[q[0], yU], [q[0] + 4, yU + q[1]]], 3.5, CREAM, 2); K.blob(ctx, r, q[0] + 4, yU + q[1] + 8, 6, 9, CREAM, 2.5); });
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

  window.strikeNames = Object.keys(S);
  window.strikeInfo = INFO;
  window.strikeSize = [640, 800]; window.strikeFrames = 16; window.strikeImpact = 5;
  window.drawStrike = function (ctx, name, f, seed) { const fn = S[name]; if (!fn) return false; ctx.save(); fn(ctx, f, K.rnd((seed || 23) + (f % 3) * 17)); ctx.restore(); return true; };
})();
