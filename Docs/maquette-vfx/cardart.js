// Illustrations des cartes : une petite scène par carte, où le héros de la classe FAIT ce que dit la carte.
// Dessinées en code, dans le même trait que le reste (window.inkKit de cards.js). Repère d'une scène : 324 × 224,
// posée sur le panneau d'image du cadre de carte (à 30 × 80 sur la face 384 × 600).
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const NIGHT = '#45424d', PAPER = '#f1e7cf', W = 324, H = 224, G = 180;   // G : la ligne du sol
  const at = (ctx, x, y, rot, k, fn) => { ctx.save(); ctx.translate(x, y); if (rot) ctx.rotate(rot); if (k && k !== 1) ctx.scale(k, k); fn(); ctx.restore(); };
  const limb = (ctx, r, pts, w, col) => { K.line(ctx, r, pts, w + 5, INK, 0.3); K.line(ctx, r, pts, w, col, 0.3); };
  const dot = (ctx, r, x, y, k, col) => K.blob(ctx, r, x, y, k, k, col || INK, 0);
  const tri = (ctx, r, a, b, c, col, lw) => K.shape(ctx, r, [a, b, c], col, lw === undefined ? 3 : lw);

  // ---------- le décor commun : une vignette de papier, un sol ----------
  const FRAME = [[22, 14], [162, 9], [302, 14], [306, 112], [302, 210], [162, 215], [22, 210], [18, 112]], ZOOM = 1.16;
  function paper(ctx, r, o) {
    o = o || {};
    K.shape(ctx, K.rnd(77), FRAME, o.night ? NIGHT : PAPER, 4.5);
    if (!o.noGround) { K.line(ctx, r, [[26, G], [160, G - 2], [298, G + 1]], 3, o.night ? CREAM : INK, 0.8); K.hatch(ctx, r, 40, G + 13, 280, G + 14, 9, 9, 0.5); }
    // la scène ne sort pas de la vignette, et elle est jouée en un peu plus grand (autour du milieu du sol)
    ctx.beginPath(); ctx.rect(24, 15, 276, 194); ctx.clip();
    const z = o.zoom || ZOOM; ctx.translate(162, G); ctx.scale(z, z); ctx.translate(-162, -G);
  }
  const speed = (ctx, r, x, y, len, n, ang) => { for (let i = 0; i < n; i++) at(ctx, x, y + i * 9, ang || 0, 1, () => K.line(ctx, r, [[0, 0], [-len * (0.6 + 0.4 * r()), 0]], 2.5, INK, 0.3)); };
  const bang = (ctx, r, x, y, k, col) => { const pts = []; for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2 + 0.2, d = (i % 2 ? 9 : 22 + 6 * r()) * k; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } K.shape(ctx, r, pts, col || YELLOW, 3); K.blob(ctx, r, x, y, 5 * k, 5 * k, CREAM, 0); };
  const slash = (ctx, r, x, y, len, ang, col) => at(ctx, x, y, ang, 1, () => K.shape(ctx, r, [[-len / 2, 0], [0, -5], [len / 2, 0], [0, 3]], col || RED, 2.5));
  const drop = (ctx, r, x, y, k, col) => K.shape(ctx, r, [[x, y - 9 * k], [x + 6 * k, y + 2 * k], [x, y + 8 * k], [x - 6 * k, y + 2 * k]], col, 2.5);
  const flame = (ctx, r, x, y, k) => { K.shape(ctx, r, [[x - 9 * k, y], [x - 11 * k, y - 12 * k], [x - 4 * k, y - 8 * k], [x, y - 26 * k], [x + 6 * k, y - 10 * k], [x + 11 * k, y - 14 * k], [x + 9 * k, y]], RED, 3); K.shape(ctx, r, [[x - 4 * k, y - 1], [x, y - 13 * k], [x + 4 * k, y - 1]], YELLOW, 0); };
  const shieldPic = (ctx, r, x, y, k, col) => K.shape(ctx, r, [[x - 13 * k, y - 15 * k], [x + 13 * k, y - 15 * k], [x + 13 * k, y + 2 * k], [x, y + 17 * k], [x - 13 * k, y + 2 * k]], col || BLUE, 3.5);

  // ---------- l'ange d'en face : un œil, une auréole, deux ailes. Il encaisse. ----------
  function angel(ctx, r, x, y, k, o) {
    o = o || {};
    at(ctx, x, y, o.tilt || 0, k, () => {
      [-1, 1].forEach(sd => K.shape(ctx, r, [[sd * 16, -4], [sd * 44, -26], [sd * 40, -4], [sd * 48, 8], [sd * 36, 12], [sd * 18, 12]], CREAM, 3.5));
      K.blob(ctx, r, 0, 4, 24, 26, CREAM, 4);
      if (o.shut) { K.line(ctx, r, [[-15, 0], [-6, 6], [6, 6], [15, 0]], 3.5, INK, 0.3); [[-10, 9], [0, 11], [10, 9]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] * 1.3, q[1] + 6]], 2, INK, 0.2)); } else K.almond(ctx, r, 0, 2, 30, 17, RED, 0, 1, 1);
      at(ctx, 0, -36, o.halo || 0, 1, () => K.line(ctx, r, K.ellipsePts(0, 0, 20, 6, 14).concat([[20, 0]]), 4, YELLOW, 0.2));
      K.shape(ctx, r, [[-14, 28], [14, 28], [20, 56], [-20, 56]], CREAM, 3.5);
    });
  }

  // ---------- les quatre héros, en petit, articulés ----------
  function arm(ctx, r, x, y, ang, len, col, hand, hold) {
    const ex = x + Math.cos(ang) * len, ey = y + Math.sin(ang) * len;
    limb(ctx, r, [[x, y], [ex, ey]], 7, col); K.blob(ctx, r, ex, ey, 5.5, 5.5, hand, 2.5);
    if (hold) at(ctx, ex, ey, ang, 1, () => hold(ctx, r));
  }
  // Le Rat : museau à droite. o : lean, head, step, armR, armL, hold, holdL, mad
  function rat(ctx, r, x, y, k, o) {
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      K.line(ctx, r, [[-16, -24], [-38, -12], [-54, -26], [-46, -42]], 5, INK, 0.5); K.line(ctx, r, [[-16, -24], [-38, -12], [-54, -26], [-46, -42]], 2, FLESH, 0.5);
      const st = o.step || 0;
      limb(ctx, r, [[-8, -34], [-10 - 12 * st, -3]], 7, RED); limb(ctx, r, [[8, -34], [10 + 16 * st, -3]], 7, BLUE);
      if (o.armL !== undefined) arm(ctx, r, -8, -70, o.armL, 30, YELLOW, FLESH, o.holdL);
      K.shape(ctx, r, [[-20, -78], [0, -82], [0, -30], [-18, -32]], BLUE, 4); K.shape(ctx, r, [[0, -82], [20, -78], [18, -32], [0, -30]], RED, 4);
      [-70, -56, -42].forEach(yy => dot(ctx, r, 0, yy, 2.5, YELLOW));
      at(ctx, 4, -90, o.head || 0, 1, () => {
        K.blob(ctx, r, -14, -16, 11, 11, FLESH, 3.5);
        K.shape(ctx, r, [[-22, -8], [-12, -26], [10, -22], [44, 2], [8, 12], [-16, 8]], FLESH, 4);
        dot(ctx, r, 44, 2, 4);
        K.blob(ctx, r, 6, -8, 7, 7, o.mad ? RED : YELLOW, 2.5); dot(ctx, r, 7.5, -8, 2.6);
        [[-5], [1], [7]].forEach(d => K.line(ctx, r, [[34, 4], [52, d[0] + 2]], 1.6, INK, 0.2));
        tri(ctx, r, [26, 8], [30, 15], [33, 7], CREAM, 2);
        K.shape(ctx, r, [[-18, -14], [-40, -44], [-58, -38], [-30, -30], [-4, -26]], RED, 4); K.blob(ctx, r, -60, -39, 5, 5, YELLOW, 2.5);
        K.shape(ctx, r, [[-4, -26], [4, -52], [24, -62], [18, -40], [14, -20]], BLUE, 4); K.blob(ctx, r, 27, -65, 5, 5, YELLOW, 2.5);
      });
      arm(ctx, r, 8, -70, o.armR === undefined ? 0.5 : o.armR, 32, YELLOW, FLESH, o.hold);
    });
  }
  // Le Crapaud : o : lean, mouth (ouverte), tongue ([x, y] du bout), armR, hold, crown (inclinaison), squash, back (vu de dos, en boule)
  function toad(ctx, r, x, y, k, o) {
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      const q = o.squash || 0;
      [-1, 1].forEach(sd => K.shape(ctx, r, [[sd * 46, -2], [sd * (60 + 8 * q), -26], [sd * 34, -40 + 8 * q], [sd * 14, -6]], GREEN, 4));
      K.blob(ctx, r, 0, -44 + 10 * q, 50 + 8 * q, 40 - 9 * q, GREEN, 5);
      if (o.back) { for (let i = 0; i < 7; i++) K.blob(ctx, r, -30 + (i % 4) * 20 + (i > 3 ? 10 : 0), -58 + (i > 3 ? 22 : 0), 6 + (i % 3), 5 + (i % 2) * 2, null, 2.5); }
      else {
        K.blob(ctx, r, 6, -30 + 8 * q, 30, 23 - 6 * q, FLESH, 3);
        K.shape(ctx, r, [[-28, -52 + 8 * q], [40, -54 + 8 * q], [36, -44 + 8 * q], [-24, -42 + 8 * q]], RED, 3); [-12, 4, 20].forEach(xx => dot(ctx, r, xx, -48 + 8 * q, 2.5, YELLOW));
      }
      const ey = -84 + 14 * q;
      if (!o.back) {
        [[-20, ey], [22, ey]].forEach(e => { K.blob(ctx, r, e[0], e[1], 15, 15, GREEN, 4); K.blob(ctx, r, e[0] + 2, e[1], 9, 9, o.mad ? RED : YELLOW, 2.5); dot(ctx, r, e[0] + 4, e[1], 3.4); });
        if (o.tongue) { const t = o.tongue; K.shape(ctx, r, [[14, -66 + 10 * q], [46, -70 + 10 * q], [42, -52 + 10 * q], [16, -54 + 10 * q]], INK, 0); limb(ctx, r, [[34, -60 + 10 * q], [(34 + t[0]) / 2, (-60 + t[1]) / 2 - 12], t], 6, RED); K.blob(ctx, r, t[0], t[1], 8, 7, RED, 3); }
        else if (o.mouth) K.shape(ctx, r, [[10, -66 + 10 * q], [46, -70 + 10 * q], [42, -50 + 10 * q], [14, -52 + 10 * q]], INK, 0);
        else K.line(ctx, r, [[-28, -62 + 10 * q], [4, -56 + 10 * q], [44, -64 + 10 * q]], 3, INK, 0.4);
      }
      at(ctx, 0, o.back ? -84 : ey - 14, o.crown || 0, 1, () => { K.shape(ctx, r, [[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], YELLOW, 4); dot(ctx, r, 0, -8, 3, RED); });
      if (o.armR !== undefined) arm(ctx, r, 36, -44 + 8 * q, o.armR, 30, GREEN, GREEN, o.hold);
    });
  }
  // Le Hibou : o : lean, wingL, wingR (angle, 0 = repliée le long du corps), staff, shut (yeux fermés), mad, peck
  function owl(ctx, r, x, y, k, o) {
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      [[-12, 0], [12, 0]].forEach(f => tri(ctx, r, [f[0] - 8, 0], [f[0], -10], [f[0] + 8, 0], YELLOW, 3));
      if (o.staff) { K.line(ctx, r, [[46, 0], [46, -150]], 5, INK, 0.3); K.line(ctx, r, [[46, 0], [46, -150]], 2, YELLOW, 0.3); K.line(ctx, r, [[34, -134], [58, -134]], 5, INK, 0.2); K.line(ctx, r, [[34, -134], [58, -134]], 2, YELLOW, 0.2); }
      K.shape(ctx, r, [[-30, -6], [-36, -60], [-22, -92], [22, -92], [36, -60], [30, -6]], CREAM, 4);
      for (let j = 0; j < 3; j++) K.line(ctx, r, [[-16, -52 + j * 16], [-8, -44 + j * 16], [0, -52 + j * 16], [8, -44 + j * 16], [16, -52 + j * 16]], 2, INK, 0.3);
      [-1, 1].forEach(sd => at(ctx, sd * 28, -74, -sd * ((sd < 0 ? o.wingL : o.wingR) || 0), 1, () => K.shape(ctx, r, [[0, -4], [sd * 20, 4], [sd * 24, 70], [sd * 4, 62], [-sd * 6, 20]], RED, 4)));
      at(ctx, 0, -96, o.peck || 0, 1, () => {
        K.shape(ctx, r, [[-34, 12], [-40, -28], [-22, -14], [22, -14], [40, -28], [34, 12], [0, 26]], FLESH, 4);
        [[-15, 0], [15, 0]].forEach(e => { K.blob(ctx, r, e[0], e[1], 15, 15, CREAM, 3); if (o.shut) K.line(ctx, r, [[e[0] - 9, e[1]], [e[0] + 9, e[1]]], 3, INK, 0.3); else { K.blob(ctx, r, e[0], e[1], 9, 9, o.mad ? RED : YELLOW, 2.5); dot(ctx, r, e[0] + 1, e[1], 3.6); } });
        tri(ctx, r, [-6, 12], [6, 12], [0, 28], YELLOW, 3);
        K.shape(ctx, r, [[-18, -16], [-12, -38], [12, -38], [18, -16]], RED, 4); tri(ctx, r, [-10, -38], [0, -58], [10, -38], YELLOW, 4);
      });
    });
  }
  // Le Serpent : o.path (le corps, de la queue à la tête), mouth (gueule ouverte), noHat, ghost (peau vide, en pointillés)
  function snake(ctx, r, x, y, k, o) {
    o = o || {};
    const p = o.path || [[-44, -6], [8, -8], [34, -28], [8, -50], [-22, -60], [-26, -86], [-2, -106], [28, -104]];
    at(ctx, x, y, o.lean || 0, k, () => {
      if (o.ghost) { ctx.save(); ctx.setLineDash([7, 7]); K.line(ctx, r, p, 16, INK, 0.3); ctx.restore(); K.line(ctx, r, p, 11, PAPER, 0.3); }
      else { limb(ctx, r, p, 15, BLUE); for (let i = 0; i < p.length - 1; i++) for (let j = 0; j < 2; j++) { const u = (j + 0.5) / 2; dot(ctx, r, p[i][0] + (p[i + 1][0] - p[i][0]) * u, p[i][1] + (p[i + 1][1] - p[i][1]) * u, 3.2, YELLOW); } }
      const a = p[p.length - 2], b = p[p.length - 1];
      at(ctx, b[0], b[1], Math.atan2(b[1] - a[1], b[0] - a[0]), 1, () => {
        if (o.ghost) { ctx.save(); ctx.setLineDash([6, 6]); K.shape(ctx, r, [[-10, -13], [14, -12], [34, 0], [14, 12], [-10, 13]], PAPER, 3); ctx.restore(); return; }
        if (o.mouth) { K.shape(ctx, r, [[-10, -14], [14, -16], [36, -14], [10, -2], [-10, 0]], BLUE, 4); K.shape(ctx, r, [[-10, 2], [10, 4], [32, 18], [10, 16], [-10, 14]], BLUE, 4); tri(ctx, r, [22, -10], [26, -1], [29, -11], CREAM, 2); tri(ctx, r, [18, 8], [22, 0], [25, 10], CREAM, 2); }
        else { K.shape(ctx, r, [[-10, -13], [14, -12], [34, 0], [14, 12], [-10, 13]], BLUE, 4); K.line(ctx, r, [[34, 0], [46, 0], [52, -5]], 2.5, RED, 0.2); K.line(ctx, r, [[46, 0], [52, 5]], 2.5, RED, 0.2); }
        K.blob(ctx, r, 8, -5, 5, 5, o.mad ? RED : YELLOW, 2); dot(ctx, r, 9, -5, 2);
        if (!o.noHat) { K.shape(ctx, r, [[-24, -12], [-2, -22], [26, -16], [8, -9]], YELLOW, 3.5); K.shape(ctx, r, [[-8, -18], [-5, -34], [11, -33], [13, -17]], RED, 3.5); }
      });
    });
  }

  // ---------- les objets ----------
  const knife = (ctx, r) => { K.shape(ctx, r, [[4, -6], [40, -7], [54, 0], [40, 6], [4, 6]], CREAM, 3); K.line(ctx, r, [[4, -11], [4, 11]], 5, INK, 0.2); };
  const bauble = (ctx, r, x, y, k) => { K.blob(ctx, r, x, y, 7 * k, 7 * k, YELLOW, 2.5); K.line(ctx, r, [[x - 4 * k, y + 2 * k], [x + 4 * k, y + 2 * k]], 1.8, INK, 0.1); dot(ctx, r, x, y + 4.5 * k, 1.6 * k); };
  const ticket = (ctx, r, x, y, rot, label) => at(ctx, x, y, rot, 1, () => { K.shape(ctx, r, [[-20, -13], [20, -13], [20, 13], [-20, 13]], CREAM, 3); K.line(ctx, r, [[-12, -3], [12, -3]], 2, INK, 0.2); K.line(ctx, r, [[-12, 5], [4, 5]], 2, RED, 0.2); dot(ctx, r, -14, -8, 2); });

  // ---------- les scènes : une par carte ----------
  const S = {};
  // ----- Rat -----
  S.pickpocket = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 108, 0.95, { tilt: 0.16, halo: 0.3 }); bang(ctx, r, 226, 118, 0.9, RED); rat(ctx, r, 112, G, 0.92, { lean: 0.34, step: 1, armR: -0.1, hold: knife, armL: 2.4, mad: true }); speed(ctx, r, 52, 96, 26, 4); bauble(ctx, r, 66, 152, 1) };
  S.esquive = (ctx, r) => { paper(ctx, r); rat(ctx, r, 120, G, 0.92, { lean: -0.5, step: 0.6, armR: -2.2, armL: 2.9, head: -0.2 }); at(ctx, 214, 72, 0.06, 1, () => { K.shape(ctx, r, [[-70, -5], [40, -7], [64, 0], [40, 7], [-70, 5]], CREAM, 3); K.line(ctx, r, [[-70, -11], [-70, 11]], 5, INK, 0.2); }); speed(ctx, r, 296, 58, 30, 3); [[188, 40], [232, 104]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 14, q[1] - 6]], 2.5, INK, 0.3)); };
  S.croche_patte = (ctx, r) => { paper(ctx, r); angel(ctx, r, 226, 106, 0.9, { tilt: 0.9, halo: -0.8 }); at(ctx, 260, 46, 0.5, 1, () => K.line(ctx, r, K.ellipsePts(0, 0, 18, 6, 12).concat([[18, 0]]), 4, YELLOW, 0.2)); rat(ctx, r, 96, G, 0.9, { lean: -0.12, armR: 2.6, armL: 2.2, head: 0.1 }); limb(ctx, r, [[104, G - 30], [168, G - 6]], 7, BLUE); [[190, 150], [208, 166], [176, 170]].forEach(q => dot(ctx, r, q[0], q[1], 2.4)); };
  S.mise_en_gage = (ctx, r) => { paper(ctx, r); angel(ctx, r, 240, 104, 0.95, { shut: true }); rat(ctx, r, 104, G, 0.92, { lean: 0.1, armR: -0.5, armL: 0.9 }); K.line(ctx, r, [[214, 112], [190, 138]], 2, INK, 0.3); ticket(ctx, r, 180, 152, -0.25); ticket(ctx, r, 262, 172, 0.2); };
  S.babiole = (ctx, r) => { paper(ctx, r, { noGround: true }); limb(ctx, r, [[26, 196], [96, 150]], 9, YELLOW); K.blob(ctx, r, 100, 146, 9, 9, FLESH, 3); [[150, 112, 1.5], [206, 80, 1.2], [252, 62, 0.9]].forEach((b, i) => { bauble(ctx, r, b[0], b[1], b[2]); }); K.line(ctx, r, [[112, 138], [136, 122]], 2.5, INK, 0.4); K.line(ctx, r, [[168, 100], [190, 90]], 2.5, INK, 0.4); bang(ctx, r, 282, 50, 0.5); };
  // ----- Crapaud -----
  S.langue = (ctx, r) => { paper(ctx, r); angel(ctx, r, 258, 96, 0.9, { tilt: 0.2, halo: 0.4 }); toad(ctx, r, 96, G, 0.95, { tongue: [128, -84], mad: true, lean: 0.06 }); bang(ctx, r, 220, 98, 0.75, RED); };
  S.dos_rond = (ctx, r) => { paper(ctx, r); toad(ctx, r, 150, G, 1.05, { back: true, squash: 0.5 }); [[60, 70, 0.7], [252, 64, 2.5], [276, 120, 2.9]].forEach(a => at(ctx, a[0], a[1], a[2], 1, () => { K.line(ctx, r, [[0, 0], [30, 0]], 3, INK, 0.2); tri(ctx, r, [30, -5], [40, 0], [30, 5], CREAM, 2.5); })); [[96, 96], [214, 92]].forEach(q => bang(ctx, r, q[0], q[1], 0.42)); };
  S.coup_de_tete = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 104, 0.95, { tilt: 0.3, halo: 0.6, shut: true }); bang(ctx, r, 214, 96, 0.9, YELLOW); toad(ctx, r, 112, G - 26, 0.9, { lean: 0.7, crown: 0.05, mad: true }); speed(ctx, r, 44, 104, 28, 4, 0.4); slash(ctx, r, 246, 62, 40, -0.7); slash(ctx, r, 258, 80, 40, -0.7) };
  S.ecrasement = (ctx, r) => { paper(ctx, r); at(ctx, 168, G - 4, 0, 1, () => { K.blob(ctx, r, 0, 0, 62, 9, CREAM, 3.5); K.almond(ctx, r, 0, -1, 26, 6, RED, 0, 1, 0.5); K.line(ctx, r, K.ellipsePts(54, -14, 16, 5, 12).concat([[70, -14]]), 4, YELLOW, 0.2); }); toad(ctx, r, 164, G - 12, 1.0, { squash: 0.9, mad: true }); [[70, 150, 2.6], [258, 150, 0.5]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => K.line(ctx, r, [[0, 0], [22, 0]], 3, INK, 0.3))); speed(ctx, r, 150, 44, 0, 0); [[120, 30], [164, 22], [208, 30]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 26]], 2.5, INK, 0.3)); };
  // ----- Hibou -----
  S.coup_de_bec = (ctx, r) => { paper(ctx, r); angel(ctx, r, 252, 104, 0.9, { tilt: 0.2, halo: 0.4 }); owl(ctx, r, 112, G, 0.9, { lean: 0.42, peck: 0.5, wingL: 0.9, wingR: -0.2, mad: true }); bang(ctx, r, 204, 98, 0.7, RED); [[60, 74], [84, 52]].forEach(q => K.shape(ctx, r, [[q[0], q[1]], [q[0] + 16, q[1] - 5], [q[0] + 4, q[1] + 6]], CREAM, 2.5)); };
  S.aile_repliee = (ctx, r) => { paper(ctx, r); owl(ctx, r, 160, G, 1.0, { shut: true }); K.shape(ctx, r, [[112, 82], [176, 70], [196, 104], [190, 168], [138, 176], [116, 140]], RED, 4.5); for (let j = 0; j < 3; j++) K.line(ctx, r, [[128 + j * 4, 110 + j * 18], [182, 100 + j * 20]], 2.2, INK, 0.3); [[250, 80, 2.8], [262, 132, 3.2]].forEach(a => at(ctx, a[0], a[1], a[2], 1, () => { K.line(ctx, r, [[0, 0], [28, 0]], 3, INK, 0.2); tri(ctx, r, [28, -5], [38, 0], [28, 5], CREAM, 2.5); })); bang(ctx, r, 208, 104, 0.45); };
  S.confession = (ctx, r) => { paper(ctx, r); angel(ctx, r, 252, 106, 0.9, { shut: true }); owl(ctx, r, 96, G, 0.9, { wingR: 1.3, staff: false, mad: true }); K.line(ctx, r, [[136, 84], [196, 96]], 2.5, INK, 0.3); at(ctx, 196, 150, -0.12, 1, () => { K.shape(ctx, r, [[-26, -22], [26, -22], [26, 22], [-26, 22]], CREAM, 3); [-10, -1, 8].forEach(yy => K.line(ctx, r, [[-18, yy], [16, yy]], 1.8, INK, 0.2)); K.line(ctx, r, [[4, 12], [12, 18]], 2.5, RED, 0.2); K.line(ctx, r, [[12, 12], [4, 18]], 2.5, RED, 0.2); }); };
  S.benediction = (ctx, r) => { paper(ctx, r); owl(ctx, r, 96, G, 0.9, { wingR: 1.9, shut: true }); at(ctx, 226, G, 0, 0.62, () => rat(ctx, r, 0, 0, 1, { armR: 1.2 })); K.line(ctx, r, K.ellipsePts(230, 74, 34, 10, 16).concat([[264, 74]]), 5, YELLOW, 0.3); [[200, 94], [230, 100], [260, 94]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 14]], 2.5, YELLOW, 0.3)); shieldPic(ctx, r, 276, 140, 0.9, BLUE); };
  // ----- Serpent -----
  S.crachat = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 100, 0.85, { tilt: 0.15 }); snake(ctx, r, 96, G, 0.95, { mouth: true, mad: true }); [[176, 84, 1.3], [204, 88, 1.0], [226, 94, 0.8]].forEach(d => K.blob(ctx, r, d[0], d[1], 8 * d[2], 6 * d[2], GREEN, 2.5)); bang(ctx, r, 240, 98, 0.5, GREEN); };
  S.ecailles = (ctx, r) => { paper(ctx, r); snake(ctx, r, 140, G, 1.0, { path: [[-62, -6], [44, -6], [56, -26], [40, -42], [-30, -42], [-40, -58], [-20, -70], [14, -70]], noHat: true }); shieldPic(ctx, r, 246, 96, 1.2, BLUE); K.line(ctx, r, [[240, 92], [252, 92]], 3, CREAM, 0.2); K.line(ctx, r, [[246, 86], [246, 98]], 3, CREAM, 0.2); [[270, 150, 3.0], [262, 50, 2.6]].forEach(a => at(ctx, a[0], a[1], a[2], 1, () => { K.line(ctx, r, [[0, 0], [26, 0]], 3, INK, 0.2); tri(ctx, r, [26, -5], [36, 0], [26, 5], CREAM, 2.5); })) };
  S.morsure = (ctx, r) => { paper(ctx, r); angel(ctx, r, 254, 108, 0.9, { tilt: 0.25, halo: 0.5, shut: true }); snake(ctx, r, 92, G, 0.95, { path: [[-44, -6], [10, -8], [30, -30], [4, -52], [-10, -76], [20, -92], [62, -86], [104, -78]], mouth: true, mad: true }); flame(ctx, r, 214, 168, 0.8); flame(ctx, r, 244, 174, 0.6); slash(ctx, r, 214, 96, 30, 1.2); };
  S.mue = (ctx, r) => { paper(ctx, r); snake(ctx, r, 98, G, 0.9, { ghost: true }); snake(ctx, r, 214, G, 0.9, { path: [[-60, -6], [-4, -8], [24, -26], [2, -48], [-22, -60], [-20, -86], [6, -104], [36, -100]] }); [[150, 60], [162, 78], [146, 96]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 12, q[1] - 4]], 2.5, INK, 0.3)); };

  window.cardArtNames = Object.keys(S);
  window.drawCardArt = function (ctx, id, seed) { const f = S[id]; if (!f) return false; ctx.save(); f(ctx, K.rnd(seed || 41)); ctx.restore(); K.shape(ctx, K.rnd(77), FRAME, null, 4.5); return true; };
  window.cardArtSize = [W, H];
})();
