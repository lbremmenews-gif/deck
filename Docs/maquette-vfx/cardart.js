// Illustrations des cartes : une petite scène par carte, où le héros de la classe FAIT ce que dit la carte.
// Dessinées en code, dans le même trait que le reste (window.inkKit de cards.js). Repère d'une scène : 324 × 224,
// Après l'export vers Resources/CardArt : python3 outils/fonddecarte.py - <images>, qui détoure le papier (le jeu glisse une couleur dessous, CardTint.cs).
// posée sur le panneau d'image du cadre de carte (à 30 × 80 sur la face 384 × 600).
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const NIGHT = '#45424d', PAPER = '#f1e7cf', DUSK = '#786c98', W = 324, H = 224, G = 180;   // G : la ligne du sol
  // La Boîte de Schrödinger (26 décembre) : la même scène, jouée par un chat. cardchats.js remplit CAT avec un chat par héros (mêmes repères,
  // mêmes options) ; tant que CAT.on vaut 0, rien ne change ici.
  const CAT = window.cardCats = { on: 0 };
  const at = (ctx, x, y, rot, k, fn) => { ctx.save(); ctx.translate(x, y); if (rot) ctx.rotate(rot); if (k && k !== 1) ctx.scale(k, k); fn(); ctx.restore(); };
  const limb = (ctx, r, pts, w, col) => { K.line(ctx, r, pts, w + 5, INK, 0.3); K.line(ctx, r, pts, w, col, 0.3); };
  const dot = (ctx, r, x, y, k, col) => K.blob(ctx, r, x, y, k, k, col || INK, 0);
  const tri = (ctx, r, a, b, c, col, lw) => K.shape(ctx, r, [a, b, c], col, lw === undefined ? 3 : lw);

  // ---------- le décor commun : une vignette de papier, un sol ----------
  const FRAME = [[22, 14], [162, 9], [302, 14], [306, 112], [302, 210], [162, 215], [22, 210], [18, 112]], ZOOM = 1.16;
  function paper(ctx, r, o) {
    o = o || {};
    K.shape(ctx, K.rnd(77), FRAME, o.night ? NIGHT : o.shade ? DUSK : PAPER, 4.5);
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
      [-1, 1].forEach(sd => { if (o.noWingL && sd < 0) return; K.shape(ctx, r, [[sd * 16, -4], [sd * 44, -26], [sd * 40, -4], [sd * 48, 8], [sd * 36, 12], [sd * 18, 12]], CREAM, 3.5); });
      K.blob(ctx, r, 0, 4, 24, 26, CREAM, 4);
      if (o.shut) { K.line(ctx, r, [[-15, 0], [-6, 6], [6, 6], [15, 0]], 3.5, INK, 0.3); [[-10, 9], [0, 11], [10, 9]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] * 1.3, q[1] + 6]], 2, INK, 0.2)); } else K.almond(ctx, r, 0, 2, 30, 17, RED, 0, 1, 1);
      if (!o.noHalo) at(ctx, 0, -36, o.halo || 0, 1, () => K.line(ctx, r, K.ellipsePts(0, 0, 20, 6, 14).concat([[20, 0]]), 4, YELLOW, 0.2));
      K.shape(ctx, r, [[-14, 28], [14, 28], [20, 56], [-20, 56]], CREAM, 3.5);
    });
  }

  // ---------- les quatre héros, en petit, articulés ----------
  // le pyjama du prisonnier (« La prison de Guantanamen », 24 décembre) : un corps rayé, un membre rayé (o.raye sur le Rat, le Crapaud, le Hibou)
  function raye(ctx, r, pts, lw, y0, y1) {
    K.shape(ctx, r, pts, CREAM, 0); ctx.save(); ctx.beginPath(); pts.forEach((p, i) => i ? ctx.lineTo(p[0], p[1]) : ctx.moveTo(p[0], p[1])); ctx.closePath(); ctx.clip();
    for (let yy = y0; yy < y1; yy += 12) K.line(ctx, r, [[-70, yy], [0, yy + 3], [70, yy]], 5.5, INK, 0.4);
    ctx.restore(); K.shape(ctx, r, pts, null, lw);
  }
  function rayeLimb(ctx, r, p, w) {
    limb(ctx, r, p, w, CREAM); const a = p[0], b = p[p.length - 1], L = Math.hypot(b[0] - a[0], b[1] - a[1]), n = Math.max(2, Math.round(L / 9)), ux = (b[0] - a[0]) / L, uy = (b[1] - a[1]) / L;
    for (let i = 1; i < n; i++) { const cx = a[0] + (b[0] - a[0]) * i / n, cy = a[1] + (b[1] - a[1]) * i / n; K.line(ctx, r, [[cx - uy * w * 0.5, cy + ux * w * 0.5], [cx + uy * w * 0.5, cy - ux * w * 0.5]], 3.6, INK, 0.1); }
  }
  function arm(ctx, r, x, y, ang, len, col, hand, hold) {
    if (CAT.on) return CAT.arm(ctx, r, x, y, ang, len, col, hand, hold);
    const ex = x + Math.cos(ang) * len, ey = y + Math.sin(ang) * len;
    if (col === 'raye') rayeLimb(ctx, r, [[x, y], [ex, ey]], 9); else limb(ctx, r, [[x, y], [ex, ey]], 7, col); K.blob(ctx, r, ex, ey, 5.5, 5.5, hand, 2.5);
    if (hold) at(ctx, ex, ey, ang, 1, () => hold(ctx, r));
  }
  // Le Rat : museau à droite. o : lean, head, step, legL, legR, armR, armL, hold, holdL, mad
  function rat(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.rat(ctx, r, x, y, k, o);
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      K.line(ctx, r, [[-16, -24], [-38, -12], [-54, -26], [-46, -42]], 5, INK, 0.5); K.line(ctx, r, [[-16, -24], [-38, -12], [-54, -26], [-46, -42]], 2, FLESH, 0.5);
      const st = o.step || 0;
      // o.legL / o.legR : où se pose le pied (la jambe tendue d'un croche-patte, d'un coup de pied) : le Rat n'a jamais que deux jambes
      if (o.raye) [[[-8, -34], o.legL || [-10 - 12 * st, -3]], [[8, -34], o.legR || [10 + 16 * st, -3]]].forEach(p => rayeLimb(ctx, r, p, 9));
      else { limb(ctx, r, [[-8, -34], o.legL || [-10 - 12 * st, -3]], 7, RED); limb(ctx, r, [[8, -34], o.legR || [10 + 16 * st, -3]], 7, BLUE); }
      if (o.armL !== undefined) arm(ctx, r, -8, -70, o.armL, 30, o.raye ? 'raye' : YELLOW, FLESH, o.holdL);
      if (o.raye) raye(ctx, r, [[-20, -78], [0, -82], [20, -78], [18, -31], [0, -30], [-18, -32]], 4, -74, -30);
      else { K.shape(ctx, r, [[-20, -78], [0, -82], [0, -30], [-18, -32]], BLUE, 4); K.shape(ctx, r, [[0, -82], [20, -78], [18, -32], [0, -30]], RED, 4);
        [-70, -56, -42].forEach(yy => dot(ctx, r, 0, yy, 2.5, YELLOW)); }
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
      arm(ctx, r, 8, -70, o.armR === undefined ? 0.5 : o.armR, 32, o.raye ? 'raye' : YELLOW, FLESH, o.hold);
    });
  }
  // Le Crapaud : o : lean, mouth (ouverte), tongue ([x, y] du bout), armR, hold, crown (inclinaison), squash, back (vu de dos, en boule)
  function toad(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.toad(ctx, r, x, y, k, o);
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      const q = o.squash || 0;
      [-1, 1].forEach(sd => K.shape(ctx, r, [[sd * 46, -2], [sd * (60 + 8 * q), -26], [sd * 34, -40 + 8 * q], [sd * 14, -6]], GREEN, 4));
      K.blob(ctx, r, 0, -44 + 10 * q, 50 + 8 * q, 40 - 9 * q, GREEN, 5);
      if (o.back) { for (let i = 0; i < 7; i++) K.blob(ctx, r, -30 + (i % 4) * 20 + (i > 3 ? 10 : 0), -58 + (i > 3 ? 22 : 0), 6 + (i % 3), 5 + (i % 2) * 2, null, 2.5); }
      else {
        if (o.raye) raye(ctx, r, [[-47, -46], [-30, -40], [0, -38], [30, -40], [47, -46], [49, -30], [34, -9], [0, -4], [-34, -9], [-49, -30]], 4, -40, 0);
        else {
          K.blob(ctx, r, 6, -30 + 8 * q, 30, 23 - 6 * q, FLESH, 3);
          K.shape(ctx, r, [[-28, -52 + 8 * q], [40, -54 + 8 * q], [36, -44 + 8 * q], [-24, -42 + 8 * q]], RED, 3); [-12, 4, 20].forEach(xx => dot(ctx, r, xx, -48 + 8 * q, 2.5, YELLOW));
        }
      }
      const ey = -84 + 14 * q;
      if (!o.back) {
        [[-20, ey], [22, ey]].forEach(e => { K.blob(ctx, r, e[0], e[1], 15, 15, GREEN, 4); K.blob(ctx, r, e[0] + 2, e[1], 9, 9, o.mad ? RED : YELLOW, 2.5); dot(ctx, r, e[0] + 4, e[1], 3.4); });
        if (o.tongue) { const t = o.tongue; K.shape(ctx, r, [[14, -66 + 10 * q], [46, -70 + 10 * q], [42, -52 + 10 * q], [16, -54 + 10 * q]], INK, 0); limb(ctx, r, [[34, -60 + 10 * q], [(34 + t[0]) / 2, (-60 + t[1]) / 2 - 12], t], 6, RED); K.blob(ctx, r, t[0], t[1], 8, 7, RED, 3); }
        else if (o.mouth) K.shape(ctx, r, [[10, -66 + 10 * q], [46, -70 + 10 * q], [42, -50 + 10 * q], [14, -52 + 10 * q]], INK, 0);
        else K.line(ctx, r, [[-28, -62 + 10 * q], [4, -56 + 10 * q], [44, -64 + 10 * q]], 3, INK, 0.4);
      }
      at(ctx, 0, o.back ? -84 : ey - 14, o.crown || 0, 1, () => { K.shape(ctx, r, [[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], YELLOW, 4); dot(ctx, r, 0, -8, 3, RED); });
      if (o.armR !== undefined) arm(ctx, r, 36, -44 + 8 * q, o.armR, 30, o.raye ? 'raye' : GREEN, GREEN, o.hold);
    });
  }
  // Le Hibou : o : lean, wingL, wingR (angle, 0 = repliée le long du corps), staff, shut (yeux fermés), mad, peck
  function owl(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.owl(ctx, r, x, y, k, o);
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      [[-12, 0], [12, 0]].forEach(f => tri(ctx, r, [f[0] - 8, 0], [f[0], -10], [f[0] + 8, 0], YELLOW, 3));
      if (o.staff) { K.line(ctx, r, [[46, 0], [46, -150]], 5, INK, 0.3); K.line(ctx, r, [[46, 0], [46, -150]], 2, YELLOW, 0.3); K.line(ctx, r, [[34, -134], [58, -134]], 5, INK, 0.2); K.line(ctx, r, [[34, -134], [58, -134]], 2, YELLOW, 0.2); }
      const SH = '#23202a', dk = !!o.dark, WING = dk || o.darkWings ? SH : RED;   // o.dark : la forme d'Ombre
      if (o.raye) raye(ctx, r, [[-30, -6], [-36, -60], [-22, -92], [22, -92], [36, -60], [30, -6]], 4, -86, -6);
      else K.shape(ctx, r, [[-30, -6], [-36, -60], [-22, -92], [22, -92], [36, -60], [30, -6]], dk ? NIGHT : CREAM, 4);
      if (!o.raye) for (let j = 0; j < 3; j++) K.line(ctx, r, [[-16, -52 + j * 16], [-8, -44 + j * 16], [0, -52 + j * 16], [8, -44 + j * 16], [16, -52 + j * 16]], 2, dk ? CREAM : INK, 0.3);
      [-1, 1].forEach(sd => at(ctx, sd * 28, -74, -sd * ((sd < 0 ? o.wingL : o.wingR) || 0), 1, () => K.shape(ctx, r, [[0, -4], [sd * 20, 4], [sd * 24, 70], [sd * 4, 62], [-sd * 6, 20]], WING, 4)));
      at(ctx, 0, -96, o.peck || 0, 1, () => {
        K.shape(ctx, r, [[-34, 12], [-40, -28], [-22, -14], [22, -14], [40, -28], [34, 12], [0, 26]], dk ? '#8d8790' : FLESH, 4);
        [[-15, 0], [15, 0]].forEach(e => { K.blob(ctx, r, e[0], e[1], 15, 15, CREAM, 3); if (o.shut) K.line(ctx, r, [[e[0] - 9, e[1]], [e[0] + 9, e[1]]], 3, INK, 0.3); else { K.blob(ctx, r, e[0], e[1], 9, 9, o.mad ? RED : YELLOW, 2.5); dot(ctx, r, e[0] + 1, e[1], 3.6); } });
        tri(ctx, r, [-6, 12], [6, 12], [0, 28], YELLOW, 3);
        K.shape(ctx, r, [[-18, -16], [-12, -38], [12, -38], [18, -16]], dk ? SH : RED, 4); tri(ctx, r, [-10, -38], [0, -58], [10, -38], dk ? RED : YELLOW, 4);
      });
    });
  }
  // Le Serpent : o.path (le corps, de la queue à la tête), mouth (gueule ouverte), noHat, ghost (peau vide, en pointillés)
  function snake(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.snake(ctx, r, x, y, k, o);
    o = o || {};
    const p = o.path || [[-44, -6], [8, -8], [34, -28], [8, -50], [-22, -60], [-26, -86], [-2, -106], [28, -104]];
    at(ctx, x, y, o.lean || 0, k, () => {
      if (o.ghost) { ctx.save(); ctx.setLineDash([7, 7]); K.line(ctx, r, p, 16, INK, 0.3); ctx.restore(); K.line(ctx, r, p, 11, PAPER, 0.3); }
      else { limb(ctx, r, p, 15, BLUE); for (let i = 0; i < p.length - 1; i++) for (let j = 0; j < 2; j++) { const u = (j + 0.5) / 2; dot(ctx, r, p[i][0] + (p[i + 1][0] - p[i][0]) * u, p[i][1] + (p[i + 1][1] - p[i][1]) * u, 3.2, YELLOW); } }
      const a = p[p.length - 2], b = p[p.length - 1];
      at(ctx, b[0], b[1], Math.atan2(b[1] - a[1], b[0] - a[0]), 1, () => {
        if (o.ghost) { ctx.save(); ctx.setLineDash([6, 6]); K.shape(ctx, r, [[-10, -13], [14, -12], [34, 0], [14, 12], [-10, 13]], PAPER, 3); ctx.restore(); return; }
        if (o.mouth) { K.shape(ctx, r, [[-10, -14], [14, -16], [36, -14], [10, -2], [-10, 0]], BLUE, 4); K.shape(ctx, r, [[-10, 2], [10, 4], [32, 18], [10, 16], [-10, 14]], BLUE, 4); tri(ctx, r, [22, -10], [26, -1], [29, -11], CREAM, 2); tri(ctx, r, [18, 8], [22, 0], [25, 10], CREAM, 2); }
        else { K.shape(ctx, r, [[-10, -13], [14, -12], [34, 0], [14, 12], [-10, 13]], BLUE, 4); if (!o.noTongue) { K.line(ctx, r, [[34, 0], [46, 0], [52, -5]], 2.5, RED, 0.2); K.line(ctx, r, [[46, 0], [52, 5]], 2.5, RED, 0.2); } }
        if (o.shut) K.line(ctx, r, [[3, -5], [13, -4]], 2.6, INK, 0.1); else { K.blob(ctx, r, 8, -5, 5, 5, o.mad ? RED : YELLOW, 2); dot(ctx, r, 9, -5, 2); }
        if (!o.noHat) { K.shape(ctx, r, [[-24, -12], [-2, -22], [26, -16], [8, -9]], YELLOW, 3.5); K.shape(ctx, r, [[-8, -18], [-5, -34], [11, -33], [13, -17]], RED, 3.5); }
      });
    });
  }

  // ---------- les objets ----------
  const knife = (ctx, r) => { K.shape(ctx, r, [[4, -6], [40, -7], [54, 0], [40, 6], [4, 6]], CREAM, 3); K.line(ctx, r, [[4, -11], [4, 11]], 5, INK, 0.2); };
  const bauble = (ctx, r, x, y, k) => { K.blob(ctx, r, x, y, 7 * k, 7 * k, YELLOW, 2.5); K.line(ctx, r, [[x - 4 * k, y + 2 * k], [x + 4 * k, y + 2 * k]], 1.8, INK, 0.1); dot(ctx, r, x, y + 4.5 * k, 1.6 * k); };
  const ticket = (ctx, r, x, y, rot, label) => at(ctx, x, y, rot, 1, () => { K.shape(ctx, r, [[-20, -13], [20, -13], [20, 13], [-20, 13]], CREAM, 3); K.line(ctx, r, [[-12, -3], [12, -3]], 2, INK, 0.2); K.line(ctx, r, [[-12, 5], [4, 5]], 2, RED, 0.2); dot(ctx, r, -14, -8, 2); });

  const card = (ctx, r, x, y, rot, k, col) => at(ctx, x, y, rot, k || 1, () => { K.shape(ctx, r, [[-11, -16], [11, -16], [11, 16], [-11, 16]], CREAM, 2.5); K.shape(ctx, r, [[0, -8], [6, 0], [0, 8], [-6, 0]], col || RED, 0); });
  const ring = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot, k || 1, () => { const e = K.ellipsePts(0, 0, 20, 7, 14).concat([[20, 0]]); K.line(ctx, r, e, 7, INK, 0.2); K.line(ctx, r, e, 3.5, YELLOW, 0.2); });
  const spear = (ctx, r, a, b, col) => { limb(ctx, r, [a, b], 3, col || CREAM); at(ctx, b[0], b[1], Math.atan2(b[1] - a[1], b[0] - a[0]), 1, () => tri(ctx, r, [0, -6], [14, 0], [0, 6], CREAM, 2.5)); };
  const note = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k || 1, () => { K.blob(ctx, r, 0, 0, 6, 4.5, col || INK, 0); K.line(ctx, r, [[5, 0], [5, -20], [14, -16]], 2.8, col || INK, 0.1); });
  const wheel = (ctx, r, x, y, rad, col) => { K.blob(ctx, r, x, y, rad, rad, col || YELLOW, 4); for (let i = 0; i < 4; i++) { const a = i * Math.PI / 4 + 0.3; K.line(ctx, r, [[x - Math.cos(a) * rad, y - Math.sin(a) * rad], [x + Math.cos(a) * rad, y + Math.sin(a) * rad]], 2, INK, 0.1); } dot(ctx, r, x, y, 3.5); };
  const omen = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.almond(ctx, r, 0, 0, 22, 12, RED, 0, 1, 1); K.line(ctx, r, K.ellipsePts(0, -13, 9, 3, 10).concat([[9, -13]]), 2.5, YELLOW, 0.1); });
  const arrowTo = (ctx, r, x, y, ang, col, k) => at(ctx, x, y, ang, k || 1, () => K.shape(ctx, r, [[-16, -4], [0, -4], [0, -10], [16, 0], [0, 10], [0, 4], [-16, 4]], col || RED, 2.5));
  const zig = (ctx, r, x, y, k, col) => K.line(ctx, r, [[x, y], [x + 8 * k, y], [x, y + 9 * k], [x + 8 * k, y + 9 * k]], 2.5, col || INK, 0.1);
  const arc = (ctx, r, cx, cy, rx, ry, a0, a1, lw, col, dash) => { const pts = []; for (let i = 0; i <= 14; i++) { const a = a0 + (a1 - a0) * i / 14; pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } if (dash) { ctx.save(); ctx.setLineDash(dash); } K.line(ctx, r, pts, lw, col || INK, 0.2); if (dash) ctx.restore(); };
  const spark = (ctx, r, x, y, k, col) => { [[0, -1], [1, 0], [0, 1], [-1, 0]].forEach(d => K.line(ctx, r, [[x + d[0] * 3 * k, y + d[1] * 3 * k], [x + d[0] * 9 * k, y + d[1] * 9 * k]], 2.5, col || INK, 0.1)); };
  const flower = (ctx, r) => { K.line(ctx, r, [[0, 0], [22, 0]], 2.5, GREEN, 0.2); K.blob(ctx, r, 27, 0, 8, 8, RED, 2.5); dot(ctx, r, 27, 0, 2.8, YELLOW); };
  const horn = (ctx, r) => K.shape(ctx, r, [[0, -4], [30, -5], [46, -17], [46, 17], [30, 5], [0, 4]], YELLOW, 3);
  const gavel = (ctx, r) => { K.line(ctx, r, [[0, 0], [30, 0]], 4, INK, 0.1); K.shape(ctx, r, [[24, -13], [40, -13], [40, 13], [24, 13]], RED, 3); };
  const stick = (ctx, r) => { K.line(ctx, r, [[0, 0], [26, 0]], 3, INK, 0.1); dot(ctx, r, 28, 0, 4, CREAM); };
  const fan = (ctx, r) => { const pts = [[0, 0]]; for (let i = 0; i <= 8; i++) { const a = -1.0 + 2.0 * i / 8; pts.push([Math.cos(a) * 44, Math.sin(a) * 44]); } K.shape(ctx, r, pts, RED, 3); for (let i = 1; i < 8; i += 2) { const a = -1.0 + 2.0 * i / 8; K.line(ctx, r, [[0, 0], [Math.cos(a) * 44, Math.sin(a) * 44]], 2, INK, 0.1); } };
  const palm = (ctx, r) => K.shape(ctx, r, [[0, -6], [16, -22], [22, -8], [34, -8], [26, 4], [32, 16], [18, 12], [8, 20], [0, 6]], GREEN, 3);
  const hide = (ctx, r) => { K.shape(ctx, r, [[4, -20], [30, -26], [44, -8], [40, 26], [22, 20], [10, 30], [0, 14]], GREEN, 3.5); [[18, -8], [30, 6], [16, 12]].forEach(q => K.blob(ctx, r, q[0], q[1], 4, 3.5, null, 2)); };
  const wing = (ctx, r) => K.shape(ctx, r, [[0, 4], [26, -22], [24, 0], [34, 12], [20, 16], [4, 14]], CREAM, 3.5);
  const handPic = (ctx, r, x, y, rot, k) => CAT.on ? CAT.handPic(ctx, r, x, y, rot, k) : at(ctx, x, y, rot, k, () => K.shape(ctx, r, [[-30, -8], [0, -10], [10, -18], [16, -8], [26, -6], [26, 2], [16, 6], [20, 12], [6, 14], [-30, 10]], FLESH, 3));
  const dart = (ctx, r, x, y, rot) => at(ctx, x, y, rot, 1, () => { K.line(ctx, r, [[-18, 0], [12, 0]], 3, INK, 0.1); tri(ctx, r, [10, -4], [22, 0], [10, 4], CREAM, 2); tri(ctx, r, [-22, -7], [-12, 0], [-22, 7], RED, 2); });
  const spiky = (ctx, r, x, y, k) => { for (let i = 0; i < 6; i++) { const a = i / 6 * Math.PI * 2 + 0.3; tri(ctx, r, [x + Math.cos(a - 0.35) * 7 * k, y + Math.sin(a - 0.35) * 7 * k], [x + Math.cos(a) * 15 * k, y + Math.sin(a) * 15 * k], [x + Math.cos(a + 0.35) * 7 * k, y + Math.sin(a + 0.35) * 7 * k], CREAM, 2); } bauble(ctx, r, x, y, k); };
  const wave = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k, () => { K.shape(ctx, r, [[-70, 0], [-56, -40], [-20, -72], [26, -78], [56, -56], [60, -30], [40, -40], [22, -30], [30, 0]], col || GREEN, 4); [[-30, -44], [0, -56], [-44, -20]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 18, q[1] - 6]], 2.5, CREAM, 0.3)); [[62, -66], [74, -44], [70, -20]].forEach(q => drop(ctx, r, q[0], q[1], 0.7, col || GREEN)); });

  const SHORT = [[-28, -6], [8, -8], [34, -28], [8, -50], [-22, -60], [-26, -86], [-2, -106], [28, -104]];   // le Serpent, queue courte (près d'un bord)
  const flip = (ctx, x, y, k, fn) => { ctx.save(); ctx.translate(x, y); ctx.scale(-k, k); fn(); ctx.restore(); };
  const hourglass = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-13, -44], [13, -44], [3, -22], [13, 0], [-13, 0], [-3, -22]], CREAM, 3); K.line(ctx, r, [[-16, -44], [16, -44]], 4, INK, 0.1); K.line(ctx, r, [[-16, 0], [16, 0]], 4, INK, 0.1); tri(ctx, r, [-7, -2], [7, -2], [0, -12], YELLOW, 0); });
  const candle = (ctx, r, x, y, h) => { K.shape(ctx, r, [[x - 6, y], [x - 6, y - h], [x + 6, y - h], [x + 6, y]], CREAM, 3); at(ctx, x, y - h - 2, 0, 0.55, () => flame(ctx, r, 0, 0, 1)); };
  const heart = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k || 1, () => K.shape(ctx, r, [[0, 12], [-13, -1], [-12, -10], [-5, -13], [0, -7], [5, -13], [12, -10], [13, -1]], col || RED, 3));
  const orb = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.blob(ctx, r, 0, 0, 12, 12, YELLOW, 3); K.shape(ctx, r, [[2, -9], [-5, 1], [0, 1], [-2, 9], [5, -2], [0, -2]], INK, 0); });
  const feather = (ctx, r, x, y, rot, k, col) => at(ctx, x, y, rot, k || 1, () => { K.shape(ctx, r, [[-24, 0], [-8, -9], [14, -8], [26, 0], [14, 7], [-8, 8]], col || RED, 3); K.line(ctx, r, [[-34, 0], [24, 0]], 2, INK, 0.1); });
  const flask = (ctx, r, x, y, rot, k, col) => at(ctx, x, y, rot, k || 1, () => { K.shape(ctx, r, [[-5, -22], [5, -22], [5, -10], [15, 6], [10, 16], [-10, 16], [-15, 6], [-5, -10]], CREAM, 3); K.shape(ctx, r, [[-12, 4], [12, 4], [9, 14], [-9, 14]], col || RED, 0); K.line(ctx, r, [[-7, -22], [7, -22]], 3.5, INK, 0.1); });
  const cauldron = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-34, -36], [34, -36], [38, -14], [26, 0], [-26, 0], [-38, -14]], NIGHT, 4); K.blob(ctx, r, 0, -36, 34, 8, col || GREEN, 3); [[-12, -38], [8, -40]].forEach(q => K.blob(ctx, r, q[0], q[1], 5, 4, CREAM, 2)); });
  const bolt = (ctx, r, x, y, k, rot) => at(ctx, x, y, rot || 0, k || 1, () => K.shape(ctx, r, [[4, -40], [-12, -4], [-1, -4], [-8, 36], [14, -12], [2, -12], [12, -40]], YELLOW, 3));
  const aveu = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-14, -10], [14, -10], [14, 6], [0, 6], [-6, 14], [-5, 6], [-14, 6]], CREAM, 2.5); [-7, 0, 7].forEach(xx => dot(ctx, r, xx, -2, 1.8, RED)); });
  const gift = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-15, -12], [15, -12], [15, 14], [-15, 14]], RED, 3); K.line(ctx, r, [[0, -12], [0, 14]], 4, YELLOW, 0.1); K.line(ctx, r, [[-15, 0], [15, 0]], 4, YELLOW, 0.1); K.line(ctx, r, [[0, -12], [-9, -22], [-2, -14], [0, -12], [9, -22], [2, -14]], 2.5, INK, 0.1); });
  const lantern = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.line(ctx, r, [[0, -44], [0, -16]], 2.5, CREAM, 0.1); K.shape(ctx, r, [[-10, -16], [10, -16], [13, 12], [-13, 12]], YELLOW, 3); K.line(ctx, r, [[-14, -16], [14, -16]], 4, INK, 0.1); K.line(ctx, r, [[-15, 12], [15, 12]], 4, INK, 0.1); });
  const cross = (ctx, r, x, y, k, col) => { K.line(ctx, r, [[x - 9 * k, y - 9 * k], [x + 9 * k, y + 9 * k]], 4, col || RED, 0.2); K.line(ctx, r, [[x + 9 * k, y - 9 * k], [x - 9 * k, y + 9 * k]], 4, col || RED, 0.2); };
  const puff = (ctx, r, x, y, k, col) => { [[0, 0, 16], [16, -6, 13], [-15, -4, 12], [6, -16, 11]].forEach(q => K.blob(ctx, r, x + q[0] * k, y + q[1] * k, q[2] * k, q[2] * k * 0.85, col || CREAM, 3)); };
  const halfArc = (cx, cy, rx, ry) => { const A = []; for (let i = 0; i <= 10; i++) { const a = Math.PI + Math.PI * i / 10; A.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return A; };

  const sword = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot, k || 1, () => { K.shape(ctx, r, [[-7, 0], [-7, -78], [0, -92], [7, -78], [7, 0]], CREAM, 3.5); K.line(ctx, r, [[0, -6], [0, -76]], 2, INK, 0.2); K.shape(ctx, r, [[-20, 0], [20, 0], [20, 8], [-20, 8]], YELLOW, 3); K.shape(ctx, r, [[-4, 8], [4, 8], [4, 26], [-4, 26]], RED, 3); dot(ctx, r, 0, 30, 5, YELLOW); });
  const cierge = (ctx, r, x, y, h, col, fk) => { K.shape(ctx, r, [[x - 7, y], [x - 7, y - h], [x + 7, y - h], [x + 7, y]], col, 3); if (fk !== 0) at(ctx, x, y - h - 2, 0, fk || 0.6, () => flame(ctx, r, 0, 0, 1)); };
  const anvil = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => K.shape(ctx, r, [[-34, -30], [30, -30], [30, -18], [10, -16], [8, -6], [20, 0], [-20, 0], [-10, -6], [-12, -16], [-22, -18], [-44, -24]], NIGHT, 3.5));
  const hammer = (ctx, r) => { K.line(ctx, r, [[0, 0], [34, 0]], 4, INK, 0.1); K.shape(ctx, r, [[26, -16], [44, -16], [44, 16], [26, 16]], NIGHT, 3); };
  const lily = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.blob(ctx, r, 0, 0, 60, 12, GREEN, 3.5); K.line(ctx, r, [[0, 0], [44, -6]], 2.5, INK, 0.3); });
  const sack = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-22, 0], [-28, -30], [-12, -50], [-16, -62], [16, -62], [12, -50], [28, -30], [22, 0]], col || CREAM, 3.5); K.line(ctx, r, [[-13, -50], [13, -50]], 3, RED, 0.2); });
  const crown = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], YELLOW, 4); dot(ctx, r, 0, -8, 3, RED); });
  const blueFlame = (ctx, r, x, y, k) => { K.shape(ctx, r, [[x - 9 * k, y], [x - 11 * k, y - 12 * k], [x - 4 * k, y - 8 * k], [x, y - 26 * k], [x + 6 * k, y - 10 * k], [x + 11 * k, y - 14 * k], [x + 9 * k, y]], BLUE, 3); K.shape(ctx, r, [[x - 4 * k, y - 1], [x, y - 13 * k], [x + 4 * k, y - 1]], CREAM, 0); };

  // ---------- les scènes : une par carte ----------
  const S = {};
  // ----- Rat -----
  S.pickpocket = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 108, 0.95, { tilt: 0.16, halo: 0.3 }); bang(ctx, r, 226, 118, 0.9, RED); rat(ctx, r, 112, G, 0.92, { lean: 0.34, step: 1, armR: -0.1, hold: knife, armL: 2.4, mad: true }); speed(ctx, r, 52, 96, 26, 4); bauble(ctx, r, 66, 152, 1) };
  S.esquive = (ctx, r) => { paper(ctx, r); rat(ctx, r, 120, G, 0.92, { lean: -0.5, step: 0.6, armR: -2.2, armL: 2.9, head: -0.2 }); at(ctx, 214, 72, 0.06, 1, () => { K.shape(ctx, r, [[-70, -5], [40, -7], [64, 0], [40, 7], [-70, 5]], CREAM, 3); K.line(ctx, r, [[-70, -11], [-70, 11]], 5, INK, 0.2); }); speed(ctx, r, 296, 58, 30, 3); [[188, 40], [232, 104]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 14, q[1] - 6]], 2.5, INK, 0.3)); };
  S.croche_patte = (ctx, r) => { paper(ctx, r); angel(ctx, r, 226, 106, 0.9, { tilt: 0.9, halo: -0.8 }); at(ctx, 260, 46, 0.5, 1, () => K.line(ctx, r, K.ellipsePts(0, 0, 18, 6, 12).concat([[18, 0]]), 4, YELLOW, 0.2)); rat(ctx, r, 96, G, 0.9, { lean: -0.12, armR: 2.6, armL: 2.2, head: 0.1, legL: [-4, -3], legR: [80, 2] }); [[190, 150], [208, 166], [176, 170]].forEach(q => dot(ctx, r, q[0], q[1], 2.4)); };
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

  // --- Le Rat : le reste du paquet ---
  S.poignee = (ctx, r) => { paper(ctx, r); rat(ctx, r, 128, G, 0.95, { armR: -0.5, armL: 3.6, head: -0.1, holdL: (c, rr) => bauble(c, rr, 6, -8, 1.1) }); [[172, 88, 1.2], [188, 82, 1.2], [180, 70, 1.2]].forEach(b => bauble(ctx, r, b[0], b[1], b[2])); [[224, 62], [208, 104], [244, 92]].forEach(q => spark(ctx, r, q[0], q[1], 0.9, YELLOW)); };
  S.cape = (ctx, r) => { paper(ctx, r); rat(ctx, r, 140, G, 0.95, { head: 0.05, armR: 1.2 }); K.shape(ctx, r, [[126, 106], [158, 102], [204, 146], [194, 178], [118, 176], [112, 128]], BLUE, 4); K.line(ctx, r, [[150, 112], [178, 170]], 2.5, INK, 0.4); dot(ctx, r, 142, 106, 4.5, YELLOW); K.blob(ctx, r, 204, 140, 6, 6, FLESH, 2.5); bauble(ctx, r, 214, 132, 1.2); spear(ctx, r, [282, 62], [226, 96]); bang(ctx, r, 216, 102, 0.45, YELLOW); };
  S.coup_fourre = (ctx, r) => { paper(ctx, r); angel(ctx, r, 252, 104, 0.9, { tilt: -0.06 }); rat(ctx, r, 132, G, 0.92, { lean: 0.12, head: -0.15, armR: -0.6, hold: flower, armL: 2.5, holdL: knife }); };
  S.entourloupe = (ctx, r) => { paper(ctx, r); rat(ctx, r, 156, G, 0.92, { head: -0.12, armR: -0.9, armL: 3.4 }); [[-0.45, -13, 4], [0, 0, 0], [0.45, 13, 4]].forEach((q, i) => card(ctx, r, 186 + q[1], 74 + q[2], q[0], 1.1, i === 1 ? BLUE : RED)); card(ctx, r, 78, 104, -0.9, 1, INK); speed(ctx, r, 96, 96, 20, 3, Math.PI); };
  S.chapardage = (ctx, r) => { paper(ctx, r); angel(ctx, r, 84, 108, 0.85, { noHalo: true, tilt: -0.1 }); spark(ctx, r, 84, 66, 0.8); rat(ctx, r, 196, G, 0.9, { lean: 0.3, step: 0.9, head: 0.1, armR: -0.4, hold: (c, rr) => ring(c, rr, 14, 0, 1.2, 1) }); speed(ctx, r, 150, 120, 26, 4); };
  S.roulade = (ctx, r) => { paper(ctx, r); at(ctx, 150, G - 56, 2.3, 1, () => rat(ctx, r, 0, 52, 0.82, { armR: 1.4, step: -0.2, head: 0.5 })); arc(ctx, r, 150, G - 56, 76, 70, 3.4, 5.4, 3, INK); arc(ctx, r, 150, G - 56, 64, 58, 0.4, 1.6, 3, INK); card(ctx, r, 240, 84, 0.4, 0.9); card(ctx, r, 256, 124, -0.3, 0.9, BLUE); };
  S.flechette = (ctx, r) => { paper(ctx, r); angel(ctx, r, 258, 100, 0.85, { tilt: 0.08 }); rat(ctx, r, 104, G, 0.92, { lean: 0.15, step: 0.4, armR: -0.35, head: -0.05 }); dart(ctx, r, 198, 96, -0.05); speed(ctx, r, 170, 92, 24, 2); };
  S.petard = (ctx, r) => { paper(ctx, r); [[212, 116, -0.1], [264, 104, 0.14]].forEach(a => angel(ctx, r, a[0], a[1], 0.6, { tilt: a[2] })); rat(ctx, r, 96, G, 0.86, { lean: -0.2, head: -0.3, armR: -1.9, armL: -1.7 }); at(ctx, 228, G - 8, -0.3, 1, () => { K.shape(ctx, r, [[-16, -7], [16, -7], [16, 7], [-16, 7]], RED, 3); K.line(ctx, r, [[16, 0], [26, -6], [30, -14]], 2.5, INK, 0.3); }); bang(ctx, r, 256, G - 26, 0.5, YELLOW); };
  S.final = (ctx, r) => { paper(ctx, r); angel(ctx, r, 252, 128, 0.85, { tilt: 0.2, shut: true }); [[78, 150, -0.5], [104, 112, -0.6], [140, 84, -0.7]].forEach(q => slash(ctx, r, q[0], q[1], 34, q[2], RED)); rat(ctx, r, 170, G - 44, 0.82, { lean: 0.55, step: 0.8, armR: 0.5, hold: knife, armL: 3.6, head: 0.1 }); bang(ctx, r, 236, 100, 0.6, YELLOW); };
  S.aiguisees = (ctx, r) => { paper(ctx, r); K.line(ctx, r, [[190, G], [208, 146], [228, G]], 4, INK, 0.3); wheel(ctx, r, 208, 144, 26, CREAM); rat(ctx, r, 104, G, 0.9, { lean: 0.22, head: 0.1, armR: 0.25 }); spiky(ctx, r, 172, 130, 1); [[232, 108, 0.7], [248, 126, 0.6], [222, 92, 0.5], [256, 100, 0.5]].forEach(q => spark(ctx, r, q[0], q[1], q[2], RED)); };
  S.mille_tours = (ctx, r) => { paper(ctx, r); const X = 156; [-2.7, -2.1, -1.0, -0.5, 2.6].forEach(a => arm(ctx, r, X + 4, G - 64, a, 50, YELLOW, FLESH)); rat(ctx, r, X, G, 0.92, { armR: -0.3, armL: 0.9 }); [[84, 96], [232, 80], [240, 140], [78, 150]].forEach((q, i) => shieldPic(ctx, r, q[0], q[1], 0.75, i % 2 ? BLUE : YELLOW)); arc(ctx, r, X, 112, 96, 60, 3.5, 5.9, 2.5, INK, [8, 8]); };
  S.meute = (ctx, r) => { paper(ctx, r); angel(ctx, r, 254, 104, 0.85, { tilt: 0.25, halo: 0.6, shut: true }); toad(ctx, r, 72, G - 4, 0.42, { mad: true, mouth: true }); owl(ctx, r, 104, G - 60, 0.42, { mad: true, wingL: 1.2, wingR: 1.2 }); snake(ctx, r, 124, G - 2, 0.45, { mad: true, mouth: true }); bang(ctx, r, 224, 84, 0.45, YELLOW); bang(ctx, r, 232, 142, 0.45, YELLOW); rat(ctx, r, 164, G, 0.8, { lean: 0.3, step: 0.7, armR: 0.2, hold: knife, mad: true }); bang(ctx, r, 220, 114, 0.6, RED); };
  S.fanfare = (ctx, r) => { paper(ctx, r); rat(ctx, r, 108, G, 0.92, { head: -0.25, lean: -0.08, armR: -0.75 }); at(ctx, 150, 94, -0.42, 1, () => horn(ctx, r)); [[218, 58, 1.1], [246, 84, 1.2], [226, 106, 1]].forEach(b => bauble(ctx, r, b[0], b[1], b[2])); note(ctx, r, 262, 60, 1, INK); note(ctx, r, 258, 124, 0.9, RED); };
  S.surenchere = (ctx, r) => { paper(ctx, r); angel(ctx, r, 244, 106, 0.9, { tilt: 0.05 }); [[214, 84, -0.3], [268, 96, 0.25], [236, 142, 0.1], [262, 150, -0.2]].forEach(q => ticket(ctx, r, q[0], q[1], q[2])); rat(ctx, r, 108, G, 0.92, { lean: 0.05, head: -0.1, armR: -1.1, hold: gavel, armL: 0.3 }); K.shape(ctx, r, [[132, G - 30], [172, G - 30], [176, G], [128, G]], CREAM, 3.5); };
  S.tour_de_cartes = (ctx, r) => { paper(ctx, r); rat(ctx, r, 160, G, 0.9, { armR: -0.7, armL: 3.8, head: -0.2 }); for (let i = 0; i < 7; i++) { const a = Math.PI * (1.12 + 0.76 * i / 6); card(ctx, r, 160 + Math.cos(a) * 88, 130 + Math.sin(a) * 76, a + Math.PI / 2, 0.85, i % 2 ? BLUE : RED); } };
  S.tempete = (ctx, r) => { paper(ctx, r); rat(ctx, r, 160, G, 0.8, { armR: -1.2, armL: -1.9, head: -0.3 }); for (let j = 0; j < 3; j++) arc(ctx, r, 160, 150 - j * 36, 96 - j * 16, 20 - j * 3, 0.2 + j, Math.PI * 1.6 + j, 2.5, INK); [[70, 150, 1.1], [250, 140, 1.2], [92, 110, 1], [232, 104, 1.1], [112, 70, 0.9], [214, 66, 1], [160, 52, 0.9], [262, 176, 0.9], [60, 186, 0.8]].forEach(b => bauble(ctx, r, b[0], b[1], b[2])); };
  S.main_basse = (ctx, r) => { paper(ctx, r); angel(ctx, r, 84, 106, 0.8, { shut: true, tilt: -0.12 }); zig(ctx, r, 112, 58, 1); zig(ctx, r, 128, 46, 0.7); ticket(ctx, r, 150, 72, -0.4); ticket(ctx, r, 174, 68, 0.3); K.blob(ctx, r, 162, 106, 30, 34, CREAM, 4); rat(ctx, r, 200, G, 0.86, { lean: 0.18, step: 0.5, head: 0.12, armR: -2.5 }); };
  S.tapage = (ctx, r) => { paper(ctx, r); angel(ctx, r, 256, 100, 0.85, { tilt: -0.05 }); K.line(ctx, r, [[236, 80], [276, 92]], 4.5, INK, 0.2); rat(ctx, r, 100, G, 0.9, { head: -0.2, armR: 0.6, hold: stick, armL: -0.5, holdL: stick }); K.shape(ctx, r, [[146, 140], [196, 140], [192, G], [150, G]], RED, 3.5); K.blob(ctx, r, 171, 140, 26, 7, CREAM, 3); [18, 30, 42].forEach(d => arc(ctx, r, 176, 128, d + 8, d + 14, -1.25, -0.25, 2.5, INK)); note(ctx, r, 214, 56, 0.8); };
  S.pompon = (ctx, r) => { paper(ctx, r); K.line(ctx, r, [[244, 30], [242, 54]], 2.5, INK, 0.3); bang(ctx, r, 242, 70, 0.8, RED); angel(ctx, r, 252, 146, 0.72, { tilt: 0.1 }); ticket(ctx, r, 228, 172, -0.2); ticket(ctx, r, 274, 174, 0.3); rat(ctx, r, 120, G - 22, 0.8, { lean: 0.42, step: 0.7, armR: -0.6, head: -0.1 }); speed(ctx, r, 86, 150, 20, 3, -0.6); };
  S.eventail = (ctx, r) => { paper(ctx, r); [[236, 64, 0.5], [264, 116, 0.5], [238, 160, 0.5]].forEach(a => angel(ctx, r, a[0], a[1], a[2], { tilt: 0.1 })); rat(ctx, r, 96, G, 0.9, { armR: -0.3, hold: fan, head: -0.05 }); [[194, 74], [210, 118], [196, 152]].forEach(b => { bauble(ctx, r, b[0], b[1], 1); speed(ctx, r, b[0] - 12, b[1] - 4, 14, 2); }); };
  S.le_mat = (ctx, r) => { paper(ctx, r, { noGround: true }); K.line(ctx, r, [[30, G], [170, G - 2], [196, G + 4], [200, 214]], 3.5, INK, 0.8); K.hatch(ctx, r, 44, G + 13, 180, G + 14, 6, 9, 0.5); bang(ctx, r, 246, 70, 0.8, YELLOW); rat(ctx, r, 150, G, 0.9, { lean: 0.1, step: 0.8, head: -0.45, armR: -0.2, armL: 3.9, holdL: (c, rr) => { K.line(c, rr, [[-10, 0], [34, 0]], 3.5, INK, 0.1); K.blob(c, rr, 40, 0, 12, 12, RED, 3); } }); bauble(ctx, r, 236, 150, 1); bauble(ctx, r, 252, 182, 0.9); };
  S.grelot = (ctx, r) => { paper(ctx, r); rat(ctx, r, 96, G, 0.88, { lean: 0.1, armR: -0.9, head: -0.15 }); arc(ctx, r, 170, 130, 62, 70, Math.PI * 1.1, Math.PI * 1.9, 2.5, INK, [6, 7]); bauble(ctx, r, 176, 62, 2.2); note(ctx, r, 208, 50, 0.8); note(ctx, r, 144, 48, 0.7, RED); at(ctx, 246, G, 0, 0.55, () => toad(ctx, r, 0, 0, 1, { armR: -1.3, mouth: true })); };

  // --- Le Crapaud : le reste du paquet ---
  S.vague_de_vase = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 108, 0.8, { tilt: 0.2, halo: 0.5 }); toad(ctx, r, 84, G, 0.7, { armR: -0.3, mad: true }); wave(ctx, r, 184, G, 1.05, NIGHT); };
  S.gifle = (ctx, r) => { paper(ctx, r); angel(ctx, r, 246, 104, 0.9, { tilt: 0.35, halo: 0.7, shut: true }); toad(ctx, r, 122, G, 0.92, { lean: 0.1, mad: true, armR: -0.75, hold: palm }); bang(ctx, r, 214, 88, 0.6, RED); arc(ctx, r, 156, 122, 56, 56, -1.9, -0.9, 2.5, INK); };
  S.ventre_dur = (ctx, r) => { paper(ctx, r); toad(ctx, r, 130, G, 1.0, { lean: -0.06 }); K.line(ctx, r, [[282, 96], [226, 122], [196, 118], [182, 140]], 5.5, INK, 0.2); K.line(ctx, r, [[282, 96], [226, 122], [196, 118], [182, 140]], 2.2, CREAM, 0.2); bang(ctx, r, 180, 142, 0.5, YELLOW); card(ctx, r, 238, 64, 0.3, 0.9, BLUE); };
  S.morsure_baveuse = (ctx, r) => { paper(ctx, r); angel(ctx, r, 232, 100, 0.9, { tilt: 0.3, halo: 0.6, shut: true }); toad(ctx, r, 128, G, 0.95, { lean: 0.22, mouth: true, mad: true }); slash(ctx, r, 206, 96, 36, -0.8, RED); [[178, 150, 0.9], [192, 168, 0.7], [166, 172, 0.6]].forEach(d => drop(ctx, r, d[0], d[1], d[2], CREAM)); };
  S.gonflement = (ctx, r) => { paper(ctx, r); toad(ctx, r, 150, G + 6, 1.1, { squash: -0.5 }); for (let i = 0; i < 7; i++) { const a = -Math.PI * (0.06 + 0.88 * i / 6); K.line(ctx, r, [[150 + Math.cos(a) * 84, 124 + Math.sin(a) * 70], [150 + Math.cos(a) * 98, 124 + Math.sin(a) * 82]], 3, INK, 0.2); } spear(ctx, r, [284, 160], [232, 142]); bang(ctx, r, 226, 138, 0.45, RED); };
  S.provocation = (ctx, r) => { paper(ctx, r); angel(ctx, r, 258, 96, 0.8, { tilt: -0.1 }); K.line(ctx, r, [[240, 78], [276, 88]], 4.5, INK, 0.2); toad(ctx, r, 112, G, 0.95, { tongue: [58, -40], armR: -1.5 }); [[198, 76, 2.75], [206, 122, 3.14], [200, 160, -2.8]].forEach(q => arrowTo(ctx, r, q[0], q[1], q[2], RED, 0.9)); };
  S.bond = (ctx, r) => { paper(ctx, r); angel(ctx, r, 236, 144, 0.8, { tilt: 0.15, shut: true, halo: 0.5 }); arc(ctx, r, 140, G, 90, 120, Math.PI, Math.PI * 1.8, 2.5, INK, [7, 7]); arc(ctx, r, 232, 96, 22, 50, Math.PI * 1.15, Math.PI * 1.85, 2.5, INK, [7, 7]); toad(ctx, r, 230, 112, 0.6, { squash: 0.3, mad: true, lean: 0.12 }); bang(ctx, r, 262, 118, 0.4, YELLOW); bang(ctx, r, 198, 122, 0.4, YELLOW); };
  S.peau_offerte = (ctx, r) => { paper(ctx, r); toad(ctx, r, 104, G, 0.9, { armR: -0.15, hold: hide }); at(ctx, 240, G, 0, 0.6, () => owl(ctx, r, 0, 0, 1, { wingL: 0.9, wingR: 0.9 })); shieldPic(ctx, r, 240, 64, 0.7, BLUE); };
  S.demembrement = (ctx, r) => { paper(ctx, r); angel(ctx, r, 246, 106, 0.9, { tilt: 0.2, halo: 0.5, shut: true, noWingL: true }); slash(ctx, r, 222, 100, 30, 1.2, RED); [[212, 126, 0.7], [204, 144, 0.6]].forEach(d => drop(ctx, r, d[0], d[1], d[2], RED)); toad(ctx, r, 110, G, 0.92, { mad: true, armR: -0.9, hold: wing, lean: -0.05 }); };
  S.rouleau = (ctx, r) => { paper(ctx, r); angel(ctx, r, 256, 112, 0.8, { tilt: 0.1 }); slash(ctx, r, 244, 96, 26, -0.7, RED); slash(ctx, r, 264, 134, 26, 0.6, RED); at(ctx, 140, G - 46, 0.9, 1, () => toad(ctx, r, 0, 44, 0.95, { back: true, squash: 0.2 })); arc(ctx, r, 140, G - 46, 70, 62, 2.4, 4.4, 3, INK); arc(ctx, r, 140, G - 46, 82, 74, 2.7, 4.0, 2.5, INK); };
  S.verrues = (ctx, r) => { paper(ctx, r); toad(ctx, r, 120, G, 1.0, { mad: true }); [[70, 118, 9], [84, 150, 7], [166, 104, 8], [176, 146, 9], [150, 168, 6], [96, 96, 6]].forEach(q => { K.blob(ctx, r, q[0], q[1], q[2], q[2] - 1, CREAM, 2.5); dot(ctx, r, q[0] + 1, q[1] - 1, 2, RED); }); handPic(ctx, r, 252, 112, Math.PI + 0.15, 1); bang(ctx, r, 208, 124, 0.55, RED); };
  S.maree = (ctx, r) => { paper(ctx, r, { noGround: true }); K.blob(ctx, r, 184, 62, 14, 14, CREAM, 3); angel(ctx, r, 250, 132, 0.8, { tilt: 0.25, halo: 0.5 }); toad(ctx, r, 112, 160, 0.8, {}); const w = []; for (let i = 0; i <= 12; i++) w.push([30 + i * 22, 150 + (i % 2 ? -7 : 5)]); K.shape(ctx, r, w.concat([[300, 214], [30, 214]]), BLUE, 3.5); for (let j = 0; j < 2; j++) K.line(ctx, r, [[60 + j * 90, 178 + j * 10], [84 + j * 90, 172 + j * 10], [108 + j * 90, 178 + j * 10]], 2.5, CREAM, 0.3); };
  S.langue_collante = (ctx, r) => { paper(ctx, r); angel(ctx, r, 222, 100, 0.85, { tilt: 0.1 }); toad(ctx, r, 96, G, 0.85, { mouth: true, mad: true }); limb(ctx, r, [[122, 130], [176, 120], [204, 124], [248, 120], [254, 94], [236, 78], [204, 80], [196, 100]], 6, RED); at(ctx, 156, 104, 0.3, 0.4, () => owl(ctx, r, 0, 0, 1, { mad: true, wingL: 1.3, wingR: 1.3, peck: 0.3 })); };
  S.forteresse = (ctx, r) => { paper(ctx, r); toad(ctx, r, 160, G - 20, 0.9, {}); const b = [[70, G + 2], [70, 112], [92, 112], [92, 126], [116, 126], [116, 112], [148, 112], [148, 126], [172, 126], [172, 112], [204, 112], [204, 126], [228, 126], [228, 112], [250, 112], [250, G + 2]]; K.shape(ctx, r, b, CREAM, 4); for (let j = 0; j < 3; j++) { K.line(ctx, r, [[72, 140 + j * 14], [248, 140 + j * 14]], 2, INK, 0.4); for (let i = 0; i < 5; i++) K.line(ctx, r, [[92 + i * 36 + (j % 2) * 18, 140 + j * 14], [92 + i * 36 + (j % 2) * 18, 154 + j * 14]], 2, INK, 0.2); } };
  S.colere_froide = (ctx, r) => { paper(ctx, r, { night: true }); toad(ctx, r, 150, G, 1.0, { mad: true, armR: -1.3 }); K.line(ctx, r, [[112, 78], [142, 90]], 4.5, INK, 0.2); K.line(ctx, r, [[190, 78], [162, 90]], 4.5, INK, 0.2); [[70, 70, 1], [246, 60, 1.2], [258, 130, 0.9], [62, 136, 0.8]].forEach(q => K.shape(ctx, r, [[q[0], q[1] - 12 * q[2]], [q[0] + 7 * q[2], q[1]], [q[0], q[1] + 12 * q[2]], [q[0] - 7 * q[2], q[1]]], BLUE, 2.5)); [[218, 112], [230, 100]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 16, q[1] - 4]], 2.5, CREAM, 0.6)); };
  S.double_peau = (ctx, r) => { paper(ctx, r); toad(ctx, r, 156, G, 0.98, {}); shieldPic(ctx, r, 128, 144, 2.1, YELLOW); shieldPic(ctx, r, 182, 148, 2.1, BLUE); [[128, 138], [182, 142]].forEach(q => K.line(ctx, r, [[q[0] - 12, q[1]], [q[0] + 12, q[1]]], 3, INK, 0.2)); };
  S.gloutonnerie = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 124, 0.7, { tilt: 0.1 }); toad(ctx, r, 104, G, 1.0, { tongue: [112, -112], mad: true, lean: -0.05 }); [[178, 98, 1], [226, 60, 0.9], [244, 88, 0.8]].forEach(q => omen(ctx, r, q[0], q[1], q[2])); };
  S.eclaboussure = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 160, G + 2, 74, 9, BLUE, 3); toad(ctx, r, 160, G, 0.8, { squash: 0.6, mouth: true }); [[92, 120, 1], [72, 150, 0.8], [112, 84, 0.8], [228, 120, 1], [250, 150, 0.8], [208, 84, 0.8], [160, 56, 0.9]].forEach(d => drop(ctx, r, d[0], d[1], d[2], BLUE)); angel(ctx, r, 262, 84, 0.5, { tilt: 0.2, shut: true }); at(ctx, 62, G, 0, 0.48, () => rat(ctx, r, 0, 0, 1, { armR: -1.6, armL: -1.9, head: -0.2 })); };
  S.carapace_eternelle = (ctx, r) => { paper(ctx, r); const d = []; for (let i = 0; i <= 12; i++) { const a = Math.PI + Math.PI * i / 12; d.push([140 + Math.cos(a) * 80, G - 4 + Math.sin(a) * 118]); } K.shape(ctx, r, d, CREAM, 4.5); [[100, 172, 116, 96], [140, 172, 140, 62], [180, 172, 164, 96], [116, 96, 164, 96]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[2], q[3]]], 2.5, INK, 0.4)); toad(ctx, r, 150, G, 0.7, {}); at(ctx, 250, G, 0, 1, () => { K.shape(ctx, r, [[-13, -44], [13, -44], [3, -22], [13, 0], [-13, 0], [-3, -22]], CREAM, 3); K.line(ctx, r, [[-16, -44], [16, -44]], 4, INK, 0.1); K.line(ctx, r, [[-16, 0], [16, 0]], 4, INK, 0.1); tri(ctx, r, [-7, -2], [7, -2], [0, -12], YELLOW, 0); }); };
  S.seisme = (ctx, r) => { paper(ctx, r); [[72, 96, -0.5], [250, 86, 0.6]].forEach(a => angel(ctx, r, a[0], a[1], 0.55, { tilt: a[2], shut: true, halo: a[2] })); toad(ctx, r, 160, G, 0.82, { squash: 0.6, mad: true }); [[[112, G], [92, G + 8], [80, G - 2], [56, G + 12]], [[208, G], [228, G + 8], [240, G - 2], [268, G + 12]], [[160, G + 4], [152, G + 14], [166, G + 22]]].forEach(c => K.line(ctx, r, c, 4, INK, 0.3)); [[100, 150], [222, 146], [84, 168], [240, 166]].forEach(q => K.shape(ctx, r, [[q[0] - 6, q[1] + 4], [q[0], q[1] - 6], [q[0] + 7, q[1] + 3]], CREAM, 2.5)); };
  S.chariot = (ctx, r) => { paper(ctx, r); angel(ctx, r, 264, 104, 0.75, { tilt: 0.2 }); toad(ctx, r, 140, G - 34, 0.72, { mad: true, armR: -0.4, lean: 0.08 }); K.shape(ctx, r, [[84, G - 62], [196, G - 62], [206, G - 22], [92, G - 22]], RED, 4); K.line(ctx, r, [[100, G - 42], [190, G - 42]], 2.5, YELLOW, 0.3); wheel(ctx, r, 112, G - 18, 18, YELLOW); wheel(ctx, r, 180, G - 18, 18, YELLOW); speed(ctx, r, 70, 96, 26, 4); };
  S.mur_vivant = (ctx, r) => { paper(ctx, r); at(ctx, 62, G, 0, 0.45, () => rat(ctx, r, 0, 0, 1, { armR: -1.2 })); at(ctx, 102, G, 0, 0.42, () => owl(ctx, r, 0, 0, 1, { shut: true })); shieldPic(ctx, r, 64, 100, 0.5, BLUE); shieldPic(ctx, r, 102, 96, 0.5, BLUE); toad(ctx, r, 178, G, 1.02, { mad: true, armR: -0.2 }); [[[284, 70], [240, 96]], [[286, 124], [244, 132]], [[284, 170], [240, 158]]].forEach(s => spear(ctx, r, s[0], s[1])); bang(ctx, r, 236, 98, 0.4, YELLOW); bang(ctx, r, 236, 158, 0.4, YELLOW); };

  // --- Le Hibou : le reste du paquet ---
  S.hululement = (ctx, r) => { paper(ctx, r); owl(ctx, r, 104, G, 0.88, { peck: -0.25, wingL: 0.5, wingR: 0.9, shut: true }); [20, 34, 48].forEach(d => arc(ctx, r, 132, 92, d + 6, d + 10, -1.0, 0.3, 2.5, INK)); at(ctx, 238, G, 0, 0.62, () => toad(ctx, r, 0, 0, 1, { mad: true, armR: -1.3 })); flame(ctx, r, 200, 104, 0.7); flame(ctx, r, 274, 104, 0.7); };
  S.plume = (ctx, r) => { paper(ctx, r); owl(ctx, r, 100, G, 0.88, { wingR: 1.5 }); arc(ctx, r, 176, 150, 50, 70, Math.PI * 1.15, Math.PI * 1.8, 2.5, INK, [6, 7]); feather(ctx, r, 184, 84, 0.5, 1, RED); flip(ctx, 244, G, 0.55, () => rat(ctx, r, 0, 0, 1, { armR: -1.0, head: -0.2 })); card(ctx, r, 262, 74, 0.25, 0.8, BLUE); card(ctx, r, 240, 66, -0.2, 0.8); };
  S.sermon = (ctx, r) => { paper(ctx, r); angel(ctx, r, 256, 112, 0.8, { tilt: 0.22, halo: 0.5 }); [[226, 76, 0.8], [270, 152, 0.7]].forEach(q => drop(ctx, r, q[0], q[1], q[2], BLUE)); owl(ctx, r, 108, G, 0.88, { wingR: 1.6, mad: true }); K.shape(ctx, r, [[80, G], [86, G - 40], [140, G - 40], [146, G]], BLUE, 3.5); K.shape(ctx, r, [[84, G - 52], [112, G - 46], [142, G - 52], [142, G - 40], [84, G - 40]], CREAM, 3); K.line(ctx, r, [[112, G - 46], [112, G - 40]], 2, INK, 0.1); aveu(ctx, r, 196, 70, 1.2); aveu(ctx, r, 208, 142, 1); };
  S.patience = (ctx, r) => { paper(ctx, r); owl(ctx, r, 140, G, 0.95, { shut: true }); hourglass(ctx, r, 226, G, 1.15); candle(ctx, r, 72, G, 24); shieldPic(ctx, r, 244, 80, 0.8, BLUE); };
  S.serres = (ctx, r) => { paper(ctx, r); angel(ctx, r, 240, 150, 0.75, { tilt: 0.3, halo: 0.7, shut: true }); at(ctx, 198, 116, -0.55, 0.64, () => { owl(ctx, r, 0, 0, 1, { mad: true, wingL: 1.9, wingR: 1.9 }); [[-14, 0], [14, 0]].forEach(f => [-8, 0, 8].forEach(d => tri(ctx, r, [f[0] + d - 4, 2], [f[0] + d + 4, 2], [f[0] + d * 1.6, 24], YELLOW, 2.5))); }); bang(ctx, r, 226, 134, 0.5, RED); speed(ctx, r, 96, 150, 22, 3); };
  S.onction = (ctx, r) => { paper(ctx, r); owl(ctx, r, 100, G, 0.88, { wingR: 1.4, shut: true }); flask(ctx, r, 178, 80, 2.2, 0.9, YELLOW); drop(ctx, r, 208, 106, 0.9, YELLOW); at(ctx, 232, G, 0, 0.6, () => toad(ctx, r, 0, 0, 1, {})); heart(ctx, r, 268, 72, 1); spark(ctx, r, 244, 60, 0.7, YELLOW); };
  S.vigile = (ctx, r) => { paper(ctx, r, { night: true }); owl(ctx, r, 136, G, 0.92, { staff: true, wingL: 0.3 }); lantern(ctx, r, 240, 100, 1.3); [0, 1, 2, 3, 4, 5].forEach(i => { const a = i / 6 * Math.PI * 2 + 0.5; K.line(ctx, r, [[240 + Math.cos(a) * 26, 100 + Math.sin(a) * 26], [240 + Math.cos(a) * 36, 100 + Math.sin(a) * 36]], 2.5, YELLOW, 0.1); }); [[-0.3, 62], [0, 74], [0.3, 86]].forEach(q => card(ctx, r, q[1], 152, q[0], 0.8)); };
  S.regard_percant = (ctx, r) => { paper(ctx, r); angel(ctx, r, 254, 100, 0.85, { tilt: 0.2, shut: true, halo: 0.4 }); owl(ctx, r, 100, G, 0.92, { mad: true }); [[86, 92], [114, 92]].forEach(e => K.shape(ctx, r, [[e[0] + 8, e[1] - 4], [238, 98], [e[0] + 8, e[1] + 4]], YELLOW, 2)); bang(ctx, r, 238, 100, 0.45, RED); };
  S.penitence = (ctx, r) => { paper(ctx, r); angel(ctx, r, 244, 126, 0.85, { tilt: 0.25, shut: true, halo: 0.6 }); [[200, 60, 1], [266, 62, 0.9], [206, 168, 0.9]].forEach(q => aveu(ctx, r, q[0], q[1], q[2])); owl(ctx, r, 104, G, 0.9, { mad: true, wingR: 1.7, lean: 0.1 }); limb(ctx, r, [[136, 98], [228, 88]], 3.5, YELLOW); K.line(ctx, r, [[218, 76], [222, 100]], 5, INK, 0.1); bang(ctx, r, 230, 94, 0.5, YELLOW); };
  S.charite = (ctx, r) => { paper(ctx, r); owl(ctx, r, 108, G, 0.88, { wingR: 1.3, shut: true }); gift(ctx, r, 182, 112, 1.2); flip(ctx, 246, G, 0.55, () => rat(ctx, r, 0, 0, 1, { armR: -0.9, head: -0.2 })); shieldPic(ctx, r, 64, 84, 0.75, BLUE); spark(ctx, r, 210, 78, 0.7, YELLOW); };
  S.don = (ctx, r) => { paper(ctx, r); owl(ctx, r, 100, G, 0.88, { wingR: 1.5, wingL: 0.4 }); orb(ctx, r, 172, 92, 1.2); orb(ctx, r, 204, 116, 1.2); speed(ctx, r, 152, 96, 12, 2); flip(ctx, 250, G, 0.62, () => snake(ctx, r, 0, 0, 1, { mouth: true })); };
  S.veillee = (ctx, r) => { paper(ctx, r, { night: true }); K.line(ctx, r, [[140, G - 2], [184, G - 8]], 5, CREAM, 0.2); K.line(ctx, r, [[142, G - 8], [182, G - 2]], 5, CREAM, 0.2); flame(ctx, r, 162, G - 6, 1.5); at(ctx, 100, G, 0, 0.6, () => owl(ctx, r, 0, 0, 1, { shut: true })); at(ctx, 58, G, 0, 0.4, () => rat(ctx, r, 0, 0, 1, {})); flip(ctx, 224, G, 0.48, () => toad(ctx, r, 0, 0, 1, {})); flip(ctx, 266, G, 0.42, () => snake(ctx, r, 0, 0, 1, {})); [[124, 62, -0.3], [162, 50, 0], [200, 62, 0.3]].forEach(q => card(ctx, r, q[0], q[1], q[2], 0.8)); };
  S.ferveur = (ctx, r) => { paper(ctx, r); at(ctx, 76, G, 0, 0.62, () => owl(ctx, r, 0, 0, 1, { wingL: 1.6, wingR: 1.6 })); [22, 36].forEach(d => arc(ctx, r, 98, 110, d, d, -0.7, 0.5, 2.5, INK)); toad(ctx, r, 200, G, 0.95, { mad: true, armR: -1.3, mouth: true }); flame(ctx, r, 142, 100, 0.9); flame(ctx, r, 266, 100, 0.9); };
  S.extreme_onction = (ctx, r) => { paper(ctx, r); K.shape(ctx, r, [[176, 38], [240, 38], [280, G - 4], [140, G - 4]], YELLOW, 0); at(ctx, 270, G - 12, -Math.PI / 2, 0.7, () => rat(ctx, r, 0, 0, 1, { armR: 1.5 })); owl(ctx, r, 88, G, 0.82, { wingR: 1.5, shut: true, lean: 0.08 }); heart(ctx, r, 208, 96, 1.2); spark(ctx, r, 236, 66, 0.8, RED); };
  S.longue_veille = (ctx, r) => { paper(ctx, r); [[176, 0], [210, 1], [244, 2]].forEach(m => { K.blob(ctx, r, m[0], 54, 11, 11, CREAM, 3); if (m[1] < 2) K.blob(ctx, r, m[0] + (m[1] ? 6 : 3), 54, m[1] ? 5 : 8, 8, INK, 0); }); angel(ctx, r, 256, 122, 0.75, { tilt: 0.15 }); owl(ctx, r, 100, G, 0.86, { mad: true, wingR: 1.2 }); limb(ctx, r, [[84, 136], [222, 118]], 3.5, YELLOW); at(ctx, 222, 118, -0.13, 1, () => tri(ctx, r, [0, -7], [18, 0], [0, 7], CREAM, 2.5)); };
  S.aureole = (ctx, r) => { paper(ctx, r); owl(ctx, r, 130, G + 4, 0.86, { shut: true, wingR: 0.9 }); ring(ctx, r, 130, 48, 0, 2.2); [[-0.45, 0], [-0.15, 1], [0.15, 2], [0.45, 3]].forEach(q => card(ctx, r, 204 + q[1] * 13, 128 + Math.abs(q[0]) * 14, q[0], 0.95, q[1] % 2 ? BLUE : RED)); shieldPic(ctx, r, 64, 112, 0.7, BLUE); };
  S.charite_aveugle = (ctx, r) => { paper(ctx, r); angel(ctx, r, 252, 108, 0.85, { tilt: -0.05 }); owl(ctx, r, 100, G, 0.9, { wingR: 1.5, shut: true }); K.shape(ctx, r, [[66, 85], [134, 85], [134, 101], [66, 101]], RED, 3); K.line(ctx, r, [[134, 92], [152, 86], [148, 102]], 3, RED, 0.3); heart(ctx, r, 190, 100, 1.3); speed(ctx, r, 170, 96, 12, 2); };
  S.grand_pardon = (ctx, r) => { paper(ctx, r); for (let i = 0; i < 9; i++) { const a = -Math.PI * (0.05 + 0.9 * i / 8); K.line(ctx, r, [[162 + Math.cos(a) * 70, 110 + Math.sin(a) * 60], [162 + Math.cos(a) * 110, 110 + Math.sin(a) * 92]], 3, YELLOW, 0.2); } owl(ctx, r, 162, G, 0.92, { wingL: 1.7, wingR: 1.7, shut: true }); [[72, 72], [252, 72]].forEach(q => { omen(ctx, r, q[0], q[1], 0.9); cross(ctx, r, q[0], q[1], 1.3, INK); }); shieldPic(ctx, r, 72, 150, 0.75, BLUE); shieldPic(ctx, r, 252, 150, 0.75, BLUE); };
  S.le_pape = (ctx, r) => { paper(ctx, r); K.shape(ctx, r, [[108, G], [112, 62], [162, 46], [212, 62], [216, G]], BLUE, 4); owl(ctx, r, 162, G, 0.86, { staff: true }); [[-0.3, 0], [0, 1], [0.3, 2]].forEach(q => { card(ctx, r, 62 + q[1] * 13, 120 + Math.abs(q[0]) * 12, q[0], 0.9, BLUE); card(ctx, r, 236 + q[1] * 13, 120 + Math.abs(q[0]) * 12, q[0], 0.9, RED); }); [[112, 62], [212, 62]].forEach(q => dot(ctx, r, q[0], q[1], 6, YELLOW)); };
  S.miracle = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 162, G + 2, 40, 6, INK, 0); owl(ctx, r, 162, G - 26, 0.8, { wingL: 1.4, wingR: 1.4, shut: true }); [[78, 88], [246, 88], [92, 152], [232, 152]].forEach(q => { orb(ctx, r, q[0], q[1], 1.2); spark(ctx, r, q[0] + (q[0] < 162 ? -18 : 18), q[1] - 18, 0.6, YELLOW); }); };
  S.sanctuaire = (ctx, r) => { paper(ctx, r); K.shape(ctx, r, [[108, G]].concat(halfArc(170, 134, 62, 46), [[232, G]]), CREAM, 4.5); K.shape(ctx, r, [[128, G]].concat(halfArc(170, 140, 42, 34), [[212, G]]), NIGHT, 3); at(ctx, 160, G, 0, 0.44, () => rat(ctx, r, 0, 0, 1, { armR: 1.2 })); shieldPic(ctx, r, 194, 152, 0.6, BLUE); at(ctx, 170, 90, 0, 0.33, () => owl(ctx, r, 0, 0, 1, { wingL: 0.6, wingR: 0.6 })); };
  S.dies_irae = (ctx, r) => { paper(ctx, r, { night: true }); [[72, 136, -0.2], [252, 136, 0.2]].forEach(a => { angel(ctx, r, a[0], a[1], 0.6, { tilt: a[2], shut: true }); bolt(ctx, r, a[0], 74, 0.9, a[2] * 0.5); bang(ctx, r, a[0], 110, 0.45, RED); }); owl(ctx, r, 162, G, 0.92, { mad: true, wingL: 1.8, wingR: 1.8 }); };

  // --- Le Serpent : le reste du paquet ---
  S.venin = (ctx, r) => { paper(ctx, r); angel(ctx, r, 248, 146, 0.7, { tilt: 0.15 }); snake(ctx, r, 112, G, 1.05, { mouth: true, mad: true, path: [[-56, -6], [-10, -8], [14, -30], [-14, -54], [-30, -80], [-8, -100], [30, -100], [58, -84]] }); [[200, 106, 1], [218, 126, 0.8], [208, 86, 0.7]].forEach(d => drop(ctx, r, d[0], d[1], d[2], GREEN)); flame(ctx, r, 250, 114, 0.6); };
  S.fiole = (ctx, r) => { paper(ctx, r); [[232, 150, 0.1], [268, 128, -0.1]].forEach(a => angel(ctx, r, a[0], a[1], 0.55, { tilt: a[2] })); snake(ctx, r, 92, G, 0.9, {}); arc(ctx, r, 190, 150, 70, 96, Math.PI * 1.12, Math.PI * 1.75, 2.5, INK, [6, 7]); [[150, 72, -0.6], [196, 54, 0.4], [238, 80, 1.3]].forEach(q => flask(ctx, r, q[0], q[1], q[2], 0.8, RED)); };
  S.vieille_peau = (ctx, r) => { paper(ctx, r); snake(ctx, r, 96, G, 0.9, {}); snake(ctx, r, 196, G, 0.95, { ghost: true }); spear(ctx, r, [286, 84], [244, 100]); bang(ctx, r, 238, 102, 0.45, YELLOW); shieldPic(ctx, r, 150, 62, 0.7, BLUE); };
  S.sifflement = (ctx, r) => { paper(ctx, r); [[232, 100, 0.25], [266, 150, 0.3]].forEach(a => angel(ctx, r, a[0], a[1], 0.6, { tilt: a[2], shut: true, halo: 0.5 })); snake(ctx, r, 96, G, 0.95, { mad: true }); [16, 30, 44].forEach(d => arc(ctx, r, 152, 84, d, d + 6, -0.8, 0.8, 2.5, INK)); };
  S.coup_de_queue = (ctx, r) => { paper(ctx, r); angel(ctx, r, 252, 112, 0.85, { tilt: 0.3, halo: 0.6, shut: true }); snake(ctx, r, 120, G, 1.0, { mad: true, path: [[96, -66], [64, -30], [20, -8], [-30, -10], [-52, -34], [-38, -62], [-12, -76], [14, -96]] }); bang(ctx, r, 222, 108, 0.6, YELLOW); arc(ctx, r, 150, 150, 70, 60, -1.3, -0.5, 2.5, INK); };
  S.etincelle = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 120, 0.7, { tilt: 0.1 }); snake(ctx, r, 100, G, 1.0, {}); limb(ctx, r, [[160, 78], [198, 70]], 2.5, CREAM); dot(ctx, r, 200, 70, 5, RED); flame(ctx, r, 204, 66, 0.75); spark(ctx, r, 228, 52, 0.6, YELLOW); spark(ctx, r, 184, 46, 0.5, YELLOW); };
  S.anneaux = (ctx, r) => { paper(ctx, r); snake(ctx, r, 150, G, 1.0, { path: [[-56, -6], [50, -8], [54, -26], [-46, -28], [-50, -46], [42, -48], [44, -66], [-34, -68], [-36, -86], [6, -92], [30, -106]] }); spear(ctx, r, [284, 130], [230, 138]); bang(ctx, r, 224, 138, 0.45, YELLOW); shieldPic(ctx, r, 76, 78, 0.7, BLUE); };
  S.braise = (ctx, r) => { paper(ctx, r); [[236, 92, 0.1], [264, 146, 0.2]].forEach(a => angel(ctx, r, a[0], a[1], 0.6, { tilt: a[2] })); snake(ctx, r, 92, G, 0.95, { mouth: true, mad: true }); for (let i = 0; i < 14; i++) dot(ctx, r, 150 + (i * 37) % 120, 60 + (i * 53) % 110, 3 + (i % 3), i % 2 ? RED : YELLOW); flame(ctx, r, 236, 68, 0.5); flame(ctx, r, 262, 122, 0.5); };
  S.cendres = (ctx, r) => { paper(ctx, r); angel(ctx, r, 258, 108, 0.8, { tilt: 0.2, shut: true }); puff(ctx, r, 206, 100, 1.3, NIGHT); puff(ctx, r, 176, 84, 0.8, NIGHT); K.shape(ctx, r, [[60, G], [84, G - 22], [120, G - 28], [150, G - 16], [168, G]], NIGHT, 3.5); snake(ctx, r, 104, G - 12, 0.9, { mouth: true, path: [[-10, -6], [14, -22], [-8, -46], [-22, -70], [0, -92], [30, -94]] }); snake(ctx, r, 214, G + 4, 0.5, { ghost: true, path: [[-50, 0], [0, -6], [50, 0]] }); };
  S.catalyseur = (ctx, r) => { paper(ctx, r); angel(ctx, r, 244, 136, 0.8, { tilt: 0.1, shut: true }); flame(ctx, r, 212, 114, 1.2); flame(ctx, r, 274, 114, 1.2); flame(ctx, r, 244, 86, 1.5); snake(ctx, r, 96, G, 0.95, {}); flask(ctx, r, 178, 64, 2.0, 0.9, GREEN); drop(ctx, r, 206, 62, 0.8, GREEN); };
  S.peau_neuve = (ctx, r) => { paper(ctx, r); snake(ctx, r, 222, G + 2, 0.6, { ghost: true, path: [[-60, -4], [-10, -8], [40, -4]] }); snake(ctx, r, 130, G, 1.05, {}); [[96, 152, 0.7], [142, 130, 0.7], [112, 102, 0.7]].forEach(q => shieldPic(ctx, r, q[0], q[1], q[2], YELLOW)); [[200, 72], [230, 106], [70, 72]].forEach(q => spark(ctx, r, q[0], q[1], 0.9, YELLOW)); };
  S.instinct = (ctx, r) => { paper(ctx, r); snake(ctx, r, 110, G, 1.0, {}); [[198, 62, -0.3], [234, 90, 0.2], [216, 134, 0.5]].forEach((q, i) => card(ctx, r, q[0], q[1], q[2], 1, i === 1 ? BLUE : RED)); arc(ctx, r, 178, 100, 44, 56, -1.2, 1.0, 2.5, INK, [6, 7]); spark(ctx, r, 178, 46, 0.7, YELLOW); };
  S.decoction = (ctx, r) => { paper(ctx, r); snake(ctx, r, 84, G, 0.85, {}); flame(ctx, r, 160, G + 6, 0.5); flame(ctx, r, 192, G + 6, 0.5); cauldron(ctx, r, 176, G - 4, 1.1, GREEN); puff(ctx, r, 176, 100, 0.7, CREAM); flip(ctx, 258, G, 0.55, () => rat(ctx, r, 0, 0, 1, { armR: 0.6, hold: knife })); drop(ctx, r, 214, 120, 0.7, GREEN); };
  S.alambic = (ctx, r) => { paper(ctx, r); snake(ctx, r, 76, G, 0.8, {}); flame(ctx, r, 160, G, 0.9); K.blob(ctx, r, 160, 126, 26, 26, CREAM, 3.5); K.blob(ctx, r, 160, 134, 20, 15, GREEN, 0); K.shape(ctx, r, [[152, 102], [168, 102], [166, 86], [154, 86]], CREAM, 3); limb(ctx, r, [[160, 86], [176, 64], [214, 62], [236, 86], [238, 112]], 4, CREAM); drop(ctx, r, 238, 126, 0.7, YELLOW); orb(ctx, r, 238, 156, 1.3); orb(ctx, r, 268, 166, 1.0); };
  S.vapeurs = (ctx, r) => { paper(ctx, r); [[230, 92, 0.15], [266, 140, 0.25]].forEach(a => angel(ctx, r, a[0], a[1], 0.55, { tilt: a[2], shut: true })); at(ctx, 62, G, 0, 0.6, () => snake(ctx, r, 0, 0, 1, {})); cauldron(ctx, r, 132, G, 1.1, RED); [[132, 112, 0.9], [168, 86, 1.0], [208, 66, 0.9], [244, 112, 0.8]].forEach(q => puff(ctx, r, q[0], q[1], q[2], CREAM)); };
  S.brasier = (ctx, r) => { paper(ctx, r); [[84, 152, -0.4], [120, 166, 0.3], [206, 166, -0.2], [240, 150, 0.5]].forEach(q => { card(ctx, r, q[0], q[1], q[2], 1); flame(ctx, r, q[0], q[1] - 12, 0.8); }); snake(ctx, r, 160, G, 0.95, { mad: true, mouth: true }); flame(ctx, r, 96, 100, 1.2); flame(ctx, r, 240, 104, 1.3); };
  S.combustion = (ctx, r) => { paper(ctx, r); bang(ctx, r, 216, 108, 2.4, RED); bang(ctx, r, 216, 108, 1.4, YELLOW); angel(ctx, r, 216, 112, 0.6, { shut: true, noHalo: true, tilt: 0.3 }); ring(ctx, r, 264, 54, 0.6, 0.8); snake(ctx, r, 84, G, 0.9, { path: [[-44, -6], [0, -8], [22, -22], [0, -38], [-20, -44], [-8, -60], [18, -58]] }); };
  S.fumee_acre = (ctx, r) => { paper(ctx, r); [[236, 96, 0.15], [264, 146, 0.25]].forEach(a => angel(ctx, r, a[0], a[1], 0.55, { tilt: a[2], shut: true })); snake(ctx, r, 130, G, 0.9, { mouth: true }); [[198, 78, 1.2], [234, 122, 1.3], [182, 132, 0.9], [262, 86, 0.9]].forEach(q => puff(ctx, r, q[0], q[1], q[2], NIGHT)); at(ctx, 58, G, 0, 0.45, () => rat(ctx, r, 0, 0, 1, { armR: -1.7, head: 0.2 })); puff(ctx, r, 72, 98, 0.6, NIGHT); drop(ctx, r, 86, 122, 0.5, BLUE); };
  S.le_bateleur = (ctx, r) => { paper(ctx, r); snake(ctx, r, 128, G - 34, 0.85, { path: [[-30, 30], [-20, -10], [0, -30], [-20, -52], [-10, -76], [16, -84]] }); K.shape(ctx, r, [[84, G - 44], [252, G - 44], [252, G - 32], [84, G - 32]], CREAM, 3.5); K.line(ctx, r, [[100, G - 32], [96, G]], 5, RED, 0.2); K.line(ctx, r, [[236, G - 32], [240, G]], 5, RED, 0.2); K.shape(ctx, r, [[168, G - 44], [172, G - 64], [188, G - 64], [192, G - 44]], YELLOW, 3); bauble(ctx, r, 210, G - 52, 1); card(ctx, r, 216, 86, -0.15, 1, RED); card(ctx, r, 244, 86, 0.15, 1, RED); spark(ctx, r, 230, 54, 0.8, YELLOW); limb(ctx, r, [[178, 80], [200, 98]], 2.5, INK); dot(ctx, r, 178, 80, 3.5, CREAM); };
  S.bucher = (ctx, r) => { paper(ctx, r); [[250, 86, 0.2], [72, 86, -0.2]].forEach(a => angel(ctx, r, a[0], a[1], 0.5, { tilt: a[2], shut: true })); [[-40, 0, 44, -8], [-44, -8, 40, 0], [-30, -16, 34, -14]].forEach(l => limb(ctx, r, [[162 + l[0], G - 4 + l[1]], [162 + l[2], G - 4 + l[3]]], 5, CREAM)); K.blob(ctx, r, 140, G - 34, 12, 15, CREAM, 3); card(ctx, r, 176, G - 32, 0.4, 0.9); K.shape(ctx, r, [[186, G - 20], [184, G - 36], [192, G - 28], [198, G - 40], [204, G - 28], [212, G - 36], [210, G - 20]], YELLOW, 3); flame(ctx, r, 132, G - 46, 1.3); flame(ctx, r, 166, G - 50, 1.9); flame(ctx, r, 200, G - 44, 1.4); flip(ctx, 266, G, 0.5, () => snake(ctx, r, 0, 0, 1, { mad: true })); };
  S.deluge = (ctx, r) => { paper(ctx, r); [[196, 152, 0.1], [236, 144, -0.1], [270, 158, 0.2]].forEach(a => angel(ctx, r, a[0], a[1], 0.45, { tilt: a[2], shut: true })); snake(ctx, r, 88, G, 0.85, { mouth: true, mad: true, path: [[-44, -6], [8, -8], [34, -28], [8, -50], [-22, -60], [-26, -86], [-6, -104], [20, -116]] }); [[156, 70], [192, 96], [228, 66], [260, 104], [204, 50]].forEach(q => at(ctx, q[0], q[1], 0.5, 1, () => { K.line(ctx, r, [[-5, -24], [-9, -44]], 2.5, INK, 0.2); K.line(ctx, r, [[6, -22], [3, -38]], 2.5, INK, 0.2); at(ctx, 0, 0, Math.PI, 0.8, () => flame(ctx, r, 0, 0, 1)); })); };
  S.epidemie = (ctx, r) => { paper(ctx, r); const A = [[150, 124], [206, 90], [258, 132]]; ctx.save(); ctx.setLineDash([5, 7]); K.line(ctx, r, [[150, 98], [206, 64], [258, 106]], 3, RED, 0.2); ctx.restore(); A.forEach((a, i) => { angel(ctx, r, a[0], a[1], 0.55, { tilt: 0.1 * (i - 1), shut: true }); flame(ctx, r, a[0], a[1] - 26, 0.8); }); at(ctx, 72, G, 0, 0.75, () => snake(ctx, r, 0, 0, 1, { mad: true })); };

  // --- Les cartes communes ---
  S.relais = (ctx, r) => { paper(ctx, r, { noGround: true }); limb(ctx, r, [[30, 150], [112, 120]], 11, YELLOW); limb(ctx, r, [[292, 98], [216, 114]], 11, GREEN); at(ctx, 164, 114, -0.12, 1, () => { K.shape(ctx, r, [[-46, -7], [46, -7], [46, 7], [-46, 7]], RED, 3.5); K.line(ctx, r, [[-20, -7], [-20, 7]], 3, YELLOW, 0.1); K.line(ctx, r, [[20, -7], [20, 7]], 3, YELLOW, 0.1); }); K.blob(ctx, r, 120, 118, 11, 11, FLESH, 3); K.blob(ctx, r, 208, 112, 12, 12, GREEN, 3); speed(ctx, r, 100, 70, 30, 3); spark(ctx, r, 166, 76, 0.9, YELLOW); };
  S.ralliement = (ctx, r) => { paper(ctx, r); K.line(ctx, r, [[162, G], [162, 44]], 6, INK, 0.2); K.line(ctx, r, [[162, G], [162, 44]], 2.5, CREAM, 0.2); K.shape(ctx, r, [[164, 46], [226, 58], [164, 80]], RED, 3.5); dot(ctx, r, 184, 62, 4, YELLOW); at(ctx, 66, G, 0, 0.42, () => rat(ctx, r, 0, 0, 1, { armR: -1.2 })); at(ctx, 114, G, 0, 0.42, () => owl(ctx, r, 0, 0, 1, { wingL: 1.2, wingR: 1.2 })); flip(ctx, 212, G, 0.42, () => toad(ctx, r, 0, 0, 1, { armR: -1.3 })); flip(ctx, 262, G, 0.42, () => snake(ctx, r, 0, 0, 1, {})); [[90, 86], [240, 98]].forEach(q => shieldPic(ctx, r, q[0], q[1], 0.6, BLUE)); };
  S.renfort = (ctx, r) => { paper(ctx, r, { noGround: true }); limb(ctx, r, [[30, 164], [110, 132]], 11, YELLOW); limb(ctx, r, [[294, 164], [214, 132]], 11, GREEN); shieldPic(ctx, r, 162, 114, 4.0, BLUE); dot(ctx, r, 162, 106, 9, YELLOW); K.blob(ctx, r, 112, 132, 11, 11, FLESH, 3); K.blob(ctx, r, 212, 132, 12, 12, GREEN, 3); };
  S.confiance = (ctx, r) => { paper(ctx, r); toad(ctx, r, 100, G, 0.8, { armR: -0.2 }); at(ctx, 204, G, -0.6, 0.72, () => rat(ctx, r, 0, 0, 1, { armR: -0.4, armL: 3.3, head: -0.2 })); orb(ctx, r, 246, 72, 1.1); card(ctx, r, 218, 62, -0.2, 0.9, BLUE); };

  // --- Les malédictions (injouables) ---
  S.stigmate = (ctx, r) => { paper(ctx, r, { night: true, noGround: true }); K.shape(ctx, r, [[112, 206], [116, 132], [104, 100], [116, 94], [130, 116], [132, 62], [146, 60], [150, 108], [158, 52], [172, 52], [172, 108], [184, 60], [198, 64], [192, 116], [208, 86], [220, 92], [204, 150], [200, 206]], FLESH, 4); K.almond(ctx, r, 158, 142, 44, 24, RED, 0, 1, 1); [[158, 164, 0.9], [150, 184, 0.7]].forEach(d => drop(ctx, r, d[0], d[1], d[2], RED)); };
  S.parasite = (ctx, r) => { paper(ctx, r, { night: true, noGround: true }); limb(ctx, r, [[30, 150], [112, 124]], 13, YELLOW); K.line(ctx, r, [[112, 112], [118, 138]], 5, INK, 0.2); ctx.save(); ctx.setLineDash([7, 7]); K.line(ctx, r, [[120, 118], [200, 96], [214, 84], [222, 92], [212, 100], [240, 96], [240, 106], [214, 110], [232, 120], [226, 128], [204, 118], [124, 136]], 3, CREAM, 0.2); ctx.restore(); spark(ctx, r, 254, 70, 0.7, CREAM); };
  S.opprobre = (ctx, r) => { paper(ctx, r, { night: true }); at(ctx, 162, G, 0, 0.55, () => rat(ctx, r, 0, 0, 1, { head: 0.6, armR: 1.3 })); handPic(ctx, r, 76, 100, 0.3, 1); handPic(ctx, r, 252, 96, Math.PI - 0.3, 1); handPic(ctx, r, 246, 160, Math.PI + 0.2, 0.9); handPic(ctx, r, 80, 160, -0.15, 0.9); };

  // ===== Refonte du 7 décembre : 51 cartes de plus (scènes écrites par le fil combat, champ Scene des règles) =====
  // --- Le Crapaud : l'épée et la forge ---
  S.epee = (ctx, r) => { paper(ctx, r); toad(ctx, r, 124, G, 0.88, { armR: -0.85 }); sword(ctx, r, 190, 92, Math.PI, 1.05); spark(ctx, r, 226, 62, 0.8, YELLOW); };
  // La Forge se voit aussi sur la carte « L'Épée » (demande de Loïc du 8 décembre) : quatre images de plus, l'épée plantée grossit.
  // Le bord gauche de la lame ne bouge pas (la patte du Crapaud reste à sa place) : elle s'épaissit vers la droite et monte un peu.
  const swordF = (ctx, r, t) => {
    const hw = [7, 10, 13, 17, 21][t], L = [97, 102, 106, 110, 112][t], x = 183 + hw, tipY = 188, top = tipY - L, sh = tipY - 16 - hw * 0.6, gw = hw + 13;
    K.shape(ctx, r, [[x - hw, top], [x - hw, sh], [x, tipY], [x + hw, sh], [x + hw, top]], CREAM, 3.5);
    if (t >= 4) K.shape(ctx, r, [[x - hw * 0.32, top + 5], [x + hw * 0.32, top + 5], [x + hw * 0.32, sh - 4], [x - hw * 0.32, sh - 4]], YELLOW, 2);
    else if (t >= 2) { K.line(ctx, r, [[x - hw * 0.35, top + 6], [x - hw * 0.35, sh - 2]], 2, INK, 0.2); K.line(ctx, r, [[x + hw * 0.35, top + 6], [x + hw * 0.35, sh - 2]], 2, INK, 0.2); }
    else K.line(ctx, r, [[x, top + 6], [x, tipY - 22]], 2, INK, 0.2);
    if (t >= 3) K.line(ctx, r, [[x + hw - 4.5, top + 4], [x + hw - 4.5, sh - 2]], 2.5, RED, 0.3);
    if (t >= 4) K.line(ctx, r, [[x - hw + 4.5, top + 4], [x - hw + 4.5, sh - 2]], 2.5, RED, 0.3);
    K.shape(ctx, r, [[x - gw, top - 9], [x + gw, top - 9], [x + gw, top], [x - gw, top]], YELLOW, 3);
    if (t >= 2) dot(ctx, r, x, top - 4.5, 2.6, RED);
    if (t >= 3) { dot(ctx, r, x - gw + 7, top - 4.5, 2.4, BLUE); dot(ctx, r, x + gw - 7, top - 4.5, 2.4, BLUE); }
    const gr = 4 + t * 0.5;
    K.shape(ctx, r, [[x - gr, top - 9], [x + gr, top - 9], [x + gr, top - 25], [x - gr, top - 25]], RED, 3);
    dot(ctx, r, x, top - 29, 5 + t * 0.4, YELLOW);
    return { x, top, gw };
  };
  [1, 2, 3, 4].forEach(t => { S['epee_forge' + t] = (ctx, r) => {
    paper(ctx, r); toad(ctx, r, 124, G, 0.88, { armR: -0.85 });
    const q = swordF(ctx, r, t);
    const sx = q.x + q.gw + 12;
    spark(ctx, r, sx, q.top - 26, 0.8, YELLOW);
    if (t >= 3) spark(ctx, r, sx + 14, q.top + 22, 0.6, YELLOW);
    if (t >= 4) { spark(ctx, r, sx + 4, q.top + 66, 0.7, YELLOW); spark(ctx, r, q.x - q.gw - 10, q.top - 22, 0.55, YELLOW); }
  }; });
  // « La Cuirasse » (demande de Loïc du 13 décembre : à la Forge maximale, une carte de super armure arrive dans la main du Crapaud, d'où
  // l'armure qu'il porte sur sa carte de héros). Le Crapaud, bombé dans la cuirasse bleue de sa carte de héros (bande rouge en col, liseré
  // doré, deux rivets, épaulières), se tape le plastron du poing (le métal sonne et brille) ; l'épée de la Forge maximale est plantée à côté.
  S.cuirasse = (ctx, r) => {
    paper(ctx, r);
    const q = (() => { let o; at(ctx, 40, 4, 0, 1, () => { o = swordF(ctx, r, 4); }); return o; })();
    [[-14, 2], [14, 2], [-24, 6], [22, 7]].forEach(d => K.line(ctx, r, [[q.x + 40 + d[0] * 0.5, G + 1], [q.x + 40 + d[0], G + d[1]]], 2, INK, 0.2));
    spark(ctx, r, q.x + 40 + q.gw + 10, q.top - 20, 0.75, YELLOW);
    const X = 120, k = 1.02, L = -0.05;
    toad(ctx, r, X, G, k, { crown: -0.14, lean: L });
    at(ctx, X, G, L, k, () => {
      // le plastron, sous la bande rouge qui devient le col
      K.shape(ctx, r, [[-32, -44], [44, -46], [46, -28], [32, -12], [6, -5], [-22, -12], [-32, -28]], BLUE, 3.5);
      K.line(ctx, r, [[7, -43], [7, -8]], 2, INK, 0.3);
      K.line(ctx, r, [[-27, -22], [-8, -15], [7, -13], [24, -15], [41, -25]], 3.5, YELLOW, 0.3);
      [[-17, -35], [31, -36]].forEach(p => K.blob(ctx, r, p[0], p[1], 3.4, 3.4, YELLOW, 2));
      // l'épaulière de derrière
      K.shape(ctx, r, [[-22, -38], [-24, -54], [-38, -61], [-52, -54], [-55, -40], [-40, -35]], BLUE, 3.5);
      // le bras plié : le poing frappe le plastron, qui sonne (un éclat jaune sous le poing) ; le métal neuf brille
      [[[-25, -27], [-17, -39]], [[-25, -18], [-22, -23]]].forEach(g => K.line(ctx, r, g, 2.5, CREAM, 0.2));
      bang(ctx, r, 16, -29, 0.72, YELLOW);
      limb(ctx, r, [[38, -44], [58, -24], [26, -27]], 7, GREEN); K.blob(ctx, r, 24, -27, 7, 6.5, GREEN, 2.5);
      // l'épaulière de devant, sur l'épaule
      K.shape(ctx, r, [[24, -38], [26, -54], [40, -62], [55, -56], [59, -40], [44, -34]], BLUE, 3.5);
      K.line(ctx, r, [[27, -42], [42, -40], [57, -44]], 2.5, YELLOW, 0.3);
    });
  };
  S.coup_d_enclume = (ctx, r) => { paper(ctx, r); angel(ctx, r, 266, 100, 0.7, { tilt: 0.15 }); toad(ctx, r, 100, G, 0.88, { mad: true, armR: -0.2, hold: hammer }); anvil(ctx, r, 184, G, 1.1); bang(ctx, r, 182, 138, 0.5, YELLOW); [[214, 112, 0.7], [232, 128, 0.6], [224, 88, 0.6], [244, 104, 0.5]].forEach(q => spark(ctx, r, q[0], q[1], q[2], RED)); };
  S.fourneau = (ctx, r) => { paper(ctx, r); toad(ctx, r, 132, G, 1.0, { mouth: true, armR: -0.5 }); K.blob(ctx, r, 138, 150, 28, 21, RED, 3); flame(ctx, r, 138, 164, 0.8); sword(ctx, r, 200, 152, 0.5, 0.8); [[196, 92], [212, 80], [226, 96]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 14, q[1] - 6]], 2.5, INK, 0.6)); };
  S.main_sur_la_garde = (ctx, r) => { paper(ctx, r); sword(ctx, r, 214, 96, Math.PI, 1.0); toad(ctx, r, 126, G, 0.95, { back: true }); limb(ctx, r, [[168, 132], [206, 100]], 7, GREEN); K.blob(ctx, r, 208, 98, 7, 7, GREEN, 2.5); };
  S.trempe = (ctx, r) => { paper(ctx, r); toad(ctx, r, 116, G, 0.88, { armR: -0.4 }); K.blob(ctx, r, 208, G + 2, 56, 9, BLUE, 3); sword(ctx, r, 196, 112, Math.PI - 0.1, 0.9); K.blob(ctx, r, 206, G + 5, 42, 7, BLUE, 0); [[248, 130, 0.8], [258, 94, 0.9], [234, 62, 0.8]].forEach(q => puff(ctx, r, q[0], q[1], q[2], CREAM)); };
  S.fil_du_rasoir = (ctx, r) => { paper(ctx, r); sword(ctx, r, 160, 122, Math.PI / 2, 0.95); toad(ctx, r, 108, G, 0.95, { tongue: [112, -66] }); [[228, 96], [246, 104], [238, 84]].forEach(q => spark(ctx, r, q[0], q[1], 0.6, YELLOW)); };
  S.grand_moulinet = (ctx, r) => { paper(ctx, r); [[66, 100, -0.3], [262, 84, 0.3]].forEach(a => angel(ctx, r, a[0], a[1], 0.4, { tilt: a[2], shut: true })); arc(ctx, r, 160, 128, 104, 40, 0.3, Math.PI * 1.9, 3, INK); arc(ctx, r, 160, 128, 88, 30, 0.8, Math.PI * 1.7, 2.5, INK); toad(ctx, r, 150, G, 0.85, { mad: true, armR: -0.1 }); sword(ctx, r, 206, 136, Math.PI / 2 - 0.1, 0.75); };
  S.lame_jumelle = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[26, 142], [100, 139], [200, 143], [300, 140], [300, 212], [26, 212]], BLUE, 3.5); toad(ctx, r, 116, 142, 0.7, { armR: -0.5 }); sword(ctx, r, 196, 130, 0, 0.8); ctx.save(); ctx.globalAlpha = 0.6; sword(ctx, r, 196, 154, Math.PI, 0.6); ctx.restore(); [[140, 172], [236, 182]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 24, q[1] - 3]], 2.5, CREAM, 0.4)); };
  S.epee_nenuphar = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[26, 170], [300, 168], [300, 212], [26, 212]], BLUE, 3.5); lily(ctx, r, 196, 174, 1.3); sword(ctx, r, 200, 98, Math.PI, 1.0); toad(ctx, r, 106, 172, 0.8, {}); limb(ctx, r, [[138, 136], [192, 84]], 7, GREEN); K.blob(ctx, r, 196, 80, 7, 7, GREEN, 2.5); [[240, 62], [256, 98], [160, 52]].forEach(q => spark(ctx, r, q[0], q[1], 0.8, YELLOW)); };
  S.pas_pesant = (ctx, r) => { paper(ctx, r); toad(ctx, r, 146, G, 1.05, { lean: 0.06, mad: true }); [[[202, G], [226, G + 10], [240, G - 2], [268, G + 14]], [[198, G + 4], [212, G + 20], [232, G + 22]], [[92, G + 2], [78, G + 12], [58, G + 6]]].forEach(c => K.line(ctx, r, c, 4.5, INK, 0.3)); [[238, 150], [256, 162], [68, 160]].forEach(q => K.shape(ctx, r, [[q[0] - 6, q[1] + 4], [q[0], q[1] - 6], [q[0] + 7, q[1] + 3]], CREAM, 2.5)); shieldPic(ctx, r, 252, 84, 0.7, BLUE); };
  S.rancune = (ctx, r) => { paper(ctx, r); toad(ctx, r, 132, G, 1.0, { mad: true, armR: -0.3 }); at(ctx, 96, 128, -0.5, 1, () => { K.shape(ctx, r, [[-13, -6], [13, -6], [13, 6], [-13, 6]], CREAM, 2.5); K.line(ctx, r, [[-4, -3], [4, 3]], 2, RED, 0.1); K.line(ctx, r, [[4, -3], [-4, 3]], 2, RED, 0.1); }); at(ctx, 212, 124, 0.15, 1, () => { K.shape(ctx, r, [[-18, -24], [18, -24], [18, 24], [-18, 24]], CREAM, 3); K.line(ctx, r, [[-18, -16], [18, -16]], 3, RED, 0.1); [[-6, 0.9], [2, 0.7], [10, 0.8]].forEach(q => K.line(ctx, r, [[-12, q[0]], [-12 + 24 * q[1], q[0]]], 2, INK, 0.3)); }); K.line(ctx, r, [[194, 104], [206, 124]], 3, INK, 0.1); };
  S.trophee = (ctx, r) => { paper(ctx, r); toad(ctx, r, 112, G, 0.9, { armR: -0.6 }); sword(ctx, r, 214, 100, Math.PI, 1.0); [[230, 122, 0.9], [200, 138, 2.4], [232, 152, 0.7]].forEach(q => feather(ctx, r, q[0], q[1], q[2], 0.7, CREAM)); feather(ctx, r, 180, 106, -0.5, 0.8, CREAM); };
  S.premier_sang = (ctx, r) => { paper(ctx, r); at(ctx, 58, G, 0, 0.38, () => rat(ctx, r, 0, 0, 1, {})); at(ctx, 92, G, 0, 0.38, () => owl(ctx, r, 0, 0, 1, { shut: true })); at(ctx, 128, G, 0, 0.4, () => snake(ctx, r, 0, 0, 1, {})); angel(ctx, r, 262, 124, 0.7, { tilt: 0.2 }); toad(ctx, r, 196, 128, 0.7, { mad: true, lean: 0.25, mouth: true }); speed(ctx, r, 150, 84, 24, 3); slash(ctx, r, 246, 100, 30, -0.7, RED); };

  // --- Le Rat : les copies ---
  S.faux_jumeau = (ctx, r) => { paper(ctx, r); const h = (c, rr) => card(c, rr, 14, -6, 0.3, 0.9); rat(ctx, r, 100, G, 0.85, { armR: -0.5, hold: h }); ctx.save(); ctx.setLineDash([6, 6]); K.shape(ctx, r, [[168, G + 2], [168, 44], [266, 44], [266, G + 2]], '#d8cdb0', 2.5); ctx.restore(); rat(ctx, r, 208, G, 0.85, { armR: -0.5, hold: h }); K.shape(ctx, r, [[236, G], [254, G - 30], [260, G]], '#d8cdb0', 2.5); };
  S.passe_passe = (ctx, r) => { paper(ctx, r); toad(ctx, r, 226, G, 0.75, {}); rat(ctx, r, 112, G, 0.88, { head: -0.5, armR: 0.25 }); card(ctx, r, 178, 132, 1.2, 0.9, BLUE); note(ctx, r, 172, 58, 0.8); note(ctx, r, 196, 72, 0.6, RED); };
  S.bis = (ctx, r) => { paper(ctx, r); K.shape(ctx, r, [[50, G - 14], [274, G - 14], [280, G + 2], [44, G + 2]], RED, 3.5); [[52, 1], [272, -1]].forEach(q => K.shape(ctx, r, [[q[0], 40], [q[0] + q[1] * 26, 40], [q[0] + q[1] * 16, 100], [q[0] + q[1] * 22, G - 14], [q[0], G - 14]], BLUE, 3.5)); ctx.save(); ctx.globalAlpha = 0.45; rat(ctx, r, 116, G - 14, 0.78, { lean: 0.45, head: 0.3, armR: 1.6 }); ctx.restore(); rat(ctx, r, 190, G - 14, 0.78, { lean: 0.45, head: 0.3, armR: 1.6 }); at(ctx, 244, G - 22, -1.2, 0.8, () => flower(ctx, r)); };
  S.singerie = (ctx, r) => { paper(ctx, r); owl(ctx, r, 112, G, 0.9, { wingL: 1.5, wingR: 1.5 }); rat(ctx, r, 224, G, 0.62, { armR: -0.2, armL: 3.3, head: -0.1 }); [[198, 100], [256, 104]].forEach(q => feather(ctx, r, q[0], q[1], 1.3, 0.45, RED)); };
  S.doigts_agiles = (ctx, r) => { paper(ctx, r); angel(ctx, r, 266, 110, 0.7, { tilt: 0.2, shut: true }); rat(ctx, r, 100, G, 0.9, { armR: -0.15, lean: 0.1 }); [[178, 96, -0.2], [208, 116, 0.05], [188, 140, 0.3]].forEach((q, i) => { card(ctx, r, q[0], q[1], q[2] + Math.PI / 2, 0.85, i % 2 ? BLUE : RED); speed(ctx, r, q[0] - 18, q[1] - 5, 16, 2); }); slash(ctx, r, 242, 100, 26, -0.6, RED); };
  S.contrefacon = (ctx, r) => { paper(ctx, r); rat(ctx, r, 100, G, 0.88, { lean: 0.2, head: 0.25, armR: 0.5, hold: (c, rr) => { K.line(c, rr, [[0, 0], [22, 0]], 3, INK, 0.1); dot(c, rr, 24, 0, 3.5, RED); } }); K.shape(ctx, r, [[150, G - 30], [262, G - 30], [262, G - 22], [150, G - 22]], CREAM, 3); K.line(ctx, r, [[160, G - 22], [158, G]], 4, INK, 0.2); K.line(ctx, r, [[252, G - 22], [254, G]], 4, INK, 0.2); card(ctx, r, 204, G - 50, 0.1, 1.3, RED); K.blob(ctx, r, 218, 96, 17, 17, null, 4); K.line(ctx, r, [[230, 108], [248, 126]], 5, INK, 0.1); };
  S.bric_a_brac = (ctx, r) => { paper(ctx, r); angel(ctx, r, 238, 152, 0.7, { tilt: 0.2, shut: true, halo: 0.6 }); rat(ctx, r, 104, G, 0.88, { armR: -0.9, head: -0.15 }); at(ctx, 186, 60, 2.4, 0.9, () => sack(ctx, r, 0, 0, 1)); bauble(ctx, r, 214, 98, 1.1); card(ctx, r, 246, 94, 0.5, 0.8); at(ctx, 196, 120, 1.2, 0.5, () => knife(ctx, r)); flask(ctx, r, 264, 114, 0.8, 0.6, GREEN); bauble(ctx, r, 234, 120, 0.9); };
  S.bas_de_laine = (ctx, r) => { paper(ctx, r); rat(ctx, r, 104, G, 0.9, { armR: -0.2, head: 0.15 }); K.shape(ctx, r, [[190, 86], [226, 86], [228, 140], [262, 150], [266, G], [196, G], [186, 150]], RED, 4); [102, 118, 134].forEach(y => K.line(ctx, r, [[190, y], [228, y]], 3, CREAM, 0.3)); orb(ctx, r, 198, 78, 0.9); orb(ctx, r, 220, 74, 0.9); orb(ctx, r, 168, 100, 1.1); };
  S.sosie = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 170, G + 5, 28, 5, INK, 0); [64, 112, 160, 208, 256].forEach(x => rat(ctx, r, x, G, 0.5, { armR: 0.6 })); };
  S.roi_des_rats = (ctx, r) => { paper(ctx, r);
    K.shape(ctx, r, [[84, G], [84, 74], [102, 54], [146, 46], [190, 54], [208, 74], [208, G]], RED, 4); K.shape(ctx, r, [[98, G], [98, 82], [146, 66], [194, 82], [194, G]], BLUE, 3); [[84, 74], [208, 74]].forEach(q => K.blob(ctx, r, q[0], q[1], 7, 7, YELLOW, 3));
    K.shape(ctx, r, [[72, G], [72, G - 14], [220, G - 14], [220, G]], YELLOW, 4);
    const zero = (x, y, rot, k, ghost) => at(ctx, x, y, rot, k, () => { ctx.save(); if (ghost) ctx.setLineDash([5, 5]); K.shape(ctx, r, [[-13, -19], [13, -19], [13, 19], [-13, 19]], ghost ? '#e4d9bd' : CREAM, 3); ctx.restore(); if (!ghost) { K.shape(ctx, r, [[0, -7], [6, 1], [0, 9], [-6, 1]], RED, 0); } K.blob(ctx, r, -13, -19, 6.5, 6.5, YELLOW, 2.5); });
    zero(262, 112, 0.34, 1.25, true); zero(244, 104, 0.12, 1.25, false);
    rat(ctx, r, 144, G - 14, 0.74, { armR: -0.5, armL: 2.6, holdL: (c, rr) => { K.line(c, rr, [[-6, 0], [30, 0]], 3.5, INK, 0.1); K.blob(c, rr, 34, 0, 7, 7, YELLOW, 3); } });
    crown(ctx, r, 139, G - 14 - 82, 0.8);
    [[228, 62], [272, 70], [268, 160]].forEach(q => spark(ctx, r, q[0], q[1], 0.7, YELLOW)); };
  S.brelan = (ctx, r) => { paper(ctx, r); rat(ctx, r, 100, G, 0.9, { armR: 0.35, head: -0.2, lean: 0.05 }); K.shape(ctx, r, [[144, G - 34], [270, G - 34], [270, G - 24], [144, G - 24]], CREAM, 3); K.line(ctx, r, [[156, G - 24], [154, G]], 4, INK, 0.2); K.line(ctx, r, [[258, G - 24], [260, G]], 4, INK, 0.2); [[-0.4, 186], [0, 208], [0.4, 230]].forEach(q => card(ctx, r, q[1], G - 58 + Math.abs(q[0]) * 12, q[0], 1.15, RED)); [[176, 84], [242, 84]].forEach(q => spark(ctx, r, q[0], q[1], 0.7, YELLOW)); };

  // --- Le Hibou : les cierges ---
  S.cierge_rouge = (ctx, r) => { paper(ctx, r); owl(ctx, r, 116, G, 0.9, { peck: 0.25, lean: 0.12 }); limb(ctx, r, [[142, 114], [184, 110]], 2.5, CREAM); dot(ctx, r, 186, 110, 4, RED); cierge(ctx, r, 208, G, 62, RED, 0.75); spark(ctx, r, 236, 84, 0.7, YELLOW); };
  S.cierge_blanc = (ctx, r) => { paper(ctx, r); cierge(ctx, r, 206, G, 54, CREAM, 0.75); owl(ctx, r, 124, G, 0.9, { wingR: 1.15, shut: true }); [[246, 96], [262, 120], [254, 70]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 16, q[1] + 4]], 2.5, INK, 0.5)); };
  S.cierge_noir = (ctx, r) => { paper(ctx, r); cierge(ctx, r, 216, G, 58, INK, 0); flame(ctx, r, 216, G - 58, 2.6); owl(ctx, r, 104, G, 0.86, { lean: -0.16, wingL: 0.8, wingR: 0.5 }); speed(ctx, r, 160, 150, 14, 2, Math.PI); };
  S.souffle = (ctx, r) => { paper(ctx, r); angel(ctx, r, 268, 108, 0.7, { tilt: 0.15 }); owl(ctx, r, 96, G, 0.88, { lean: 0.1, shut: true }); cierge(ctx, r, 152, G, 50, RED, 0); at(ctx, 216, 118, Math.PI / 2, 1.1, () => flame(ctx, r, 0, 0, 1)); speed(ctx, r, 186, 110, 22, 3); };
  S.meche_longue = (ctx, r) => { paper(ctx, r); owl(ctx, r, 104, G, 0.88, { wingR: 1.3 }); cierge(ctx, r, 262, G, 14, CREAM, 0); const w = []; for (let i = 0; i <= 24; i++) w.push([150 + i * 4.6, 118 + Math.sin(i * 0.9) * 22 + i * 1.6]); K.line(ctx, r, w, 2.5, INK, 0.2); at(ctx, 150, 114, 0, 0.6, () => flame(ctx, r, 0, 0, 1)); };
  S.chandelier = (ctx, r) => { paper(ctx, r); owl(ctx, r, 162, G + 4, 0.7, { wingL: 0.9, wingR: 0.9 }); const y = G + 4 - 154 * 0.7; K.line(ctx, r, [[102, y - 6], [222, y - 6]], 5, INK, 0.2); K.line(ctx, r, [[102, y - 6], [222, y - 6]], 2, YELLOW, 0.2); [108, 144, 180, 216].forEach((x, i) => cierge(ctx, r, x, y - 8, 18, i === 1 ? CREAM : RED, 0.45)); };
  S.procession = (ctx, r) => { paper(ctx, r); owl(ctx, r, 226, G, 0.82, { staff: true }); [[70, INK], [112, CREAM], [154, RED]].forEach((q, i) => { const b = G - 8 - (i % 2) * 6; K.line(ctx, r, [[q[0] - 4, b], [q[0] - 7, G]], 2.5, INK, 0.1); K.line(ctx, r, [[q[0] + 4, b], [q[0] + 8, G]], 2.5, INK, 0.1); cierge(ctx, r, q[0], b, 44, q[1], 0.6); }); };
  S.veillee_aux_chandelles = (ctx, r) => { paper(ctx, r, { night: true }); cierge(ctx, r, 70, G, 40, CREAM, 0.7); cierge(ctx, r, 254, G, 52, RED, 0.7); owl(ctx, r, 162, G, 0.9, {}); [[-0.4, 134], [-0.13, 152], [0.13, 172], [0.4, 190]].forEach((q, i) => card(ctx, r, q[1], 150 + Math.abs(q[0]) * 10, q[0], 1.0, i % 2 ? BLUE : RED)); };
  S.grand_soir = (ctx, r) => { paper(ctx, r, { night: true }); [[60, RED, 40], [92, CREAM, 56], [232, CREAM, 56], [264, RED, 40]].forEach(q => { cierge(ctx, r, q[0], G, q[2], q[1], 0); flame(ctx, r, q[0], G - q[2], 1.5); }); owl(ctx, r, 162, G, 0.92, { wingL: 1.7, wingR: 1.7, mad: true }); };
  S.buisson_ardent = (ctx, r) => { paper(ctx, r); K.line(ctx, r, [[224, G], [224, 160]], 6, INK, 0.2); [[208, 150, 30], [242, 146, 26], [224, 122, 26], [190, 128, 20], [258, 124, 18]].forEach(q => K.blob(ctx, r, q[0], q[1], q[2], q[2] * 0.85, GREEN, 3.5)); [[198, 104, 1.2], [228, 92, 1.6], [256, 104, 1.1], [182, 124, 0.8]].forEach(q => flame(ctx, r, q[0], q[1], q[2])); owl(ctx, r, 96, G, 0.86, { wingR: 1.25 }); at(ctx, 150, 120, 0.9, 1, () => cierge(ctx, r, 0, 0, 30, CREAM, 0)); };
  S.dernier_mot = (ctx, r) => { paper(ctx, r); owl(ctx, r, 112, G, 0.92, { wingR: 2.0, mad: true }); aveu(ctx, r, 172, 62, 1.5); at(ctx, 216, G, 0, 0.3, () => rat(ctx, r, 0, 0, 1, { step: 0.8 })); at(ctx, 246, G, 0, 0.3, () => toad(ctx, r, 0, 0, 1, { back: true })); at(ctx, 270, G, 0, 0.3, () => snake(ctx, r, 0, 0, 1, {})); speed(ctx, r, 200, 152, 12, 2); };
  S.prendre_sur_soi = (ctx, r) => { paper(ctx, r); at(ctx, 234, G, 0, 0.7, () => toad(ctx, r, 0, 0, 1, { back: true })); spark(ctx, r, 234, 112, 0.7, YELLOW); owl(ctx, r, 108, G, 0.9, { wingR: 1.4, shut: true }); at(ctx, 170, 104, 0.5, 1, () => { K.line(ctx, r, [[0, -22], [0, 8]], 4.5, INK, 0.1); K.line(ctx, r, [[-7, -22], [7, -22]], 5, INK, 0.1); }); drop(ctx, r, 174, 132, 0.7, RED); heart(ctx, r, 264, 78, 0.9); };
  S.silence_rangs = (ctx, r) => { paper(ctx, r); owl(ctx, r, 150, G, 1.0, {}); feather(ctx, r, 150, 104, 1.57, 0.9, CREAM); [[234, 82], [248, 114], [68, 86]].forEach(q => { note(ctx, r, q[0], q[1], 0.9); cross(ctx, r, q[0] + 4, q[1] - 8, 1.2, RED); }); };
  S.denier_du_culte = (ctx, r) => { paper(ctx, r); owl(ctx, r, 108, G, 0.9, { wingR: 1.3 }); at(ctx, 208, 134, 0, 1, () => { K.line(ctx, r, halfArc(0, -8, 30, 34), 4, INK, 0.2); [[-14, -12], [8, -16], [-2, -4], [18, -6]].forEach(q => K.almond(ctx, r, q[0], q[1], 18, 10, RED, 0, 1, 1)); K.shape(ctx, r, [[-34, -6], [34, -6], [26, 26], [-26, 26]], YELLOW, 3.5); [[-20, 4], [0, 4], [20, 4]].forEach(q => K.line(ctx, r, [[q[0], -4], [q[0] * 0.8, 24]], 2, INK, 0.2)); K.line(ctx, r, [[-30, 10], [30, 10]], 2, INK, 0.3); }); };

  // --- Le Serpent : le sang ---
  S.saignee = (ctx, r) => { paper(ctx, r); snake(ctx, r, 130, G, 1.05, { mouth: true, path: [[44, -30], [10, -8], [-30, -10], [-54, -40], [-42, -78], [-4, -96], [32, -84], [46, -56]] }); [[186, 152, 0.8], [198, 168, 0.7], [176, 172, 0.6]].forEach(d => drop(ctx, r, d[0], d[1], d[2], RED)); card(ctx, r, 228, 96, -0.2, 1, RED); card(ctx, r, 256, 108, 0.25, 1, BLUE); };
  S.feu_follet = (ctx, r) => { paper(ctx, r); angel(ctx, r, 266, 112, 0.7, { tilt: 0.1 }); snake(ctx, r, 96, G, 0.95, { mouth: true }); blueFlame(ctx, r, 192, 96, 1.0); ctx.save(); ctx.globalAlpha = 0.5; blueFlame(ctx, r, 224, 92, 0.7); ctx.restore(); [[238, 74], [248, 90]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 4, q[1] - 12]], 2, INK, 0.6)); };
  S.morsure_profonde = (ctx, r) => { paper(ctx, r); angel(ctx, r, 240, 112, 0.9, { tilt: 0.3, halo: 0.6, shut: true }); snake(ctx, r, 100, G, 1.0, { mouth: true, mad: true, path: [[-50, -6], [0, -8], [26, -28], [4, -52], [10, -76], [50, -84], [82, -76]] }); bang(ctx, r, 208, 104, 0.6, RED); at(ctx, 198, 60, 0.6, 1, () => tri(ctx, r, [-5, 0], [5, 0], [0, 14], CREAM, 2.5)); drop(ctx, r, 170, 134, 0.7, RED); };
  S.ventouse = (ctx, r) => { paper(ctx, r); angel(ctx, r, 246, 104, 0.85, { tilt: 0.1, shut: true }); snake(ctx, r, 96, G, 1.0, { path: [[-50, -6], [10, -8], [40, -30], [30, -60], [60, -80], [104, -78]] }); K.blob(ctx, r, 132, 142, 34, 28, BLUE, 4.5); [[120, 134], [140, 152], [146, 130]].forEach(q => dot(ctx, r, q[0], q[1], 3.5, YELLOW)); heart(ctx, r, 150, 70, 0.9); };
  S.transfusion = (ctx, r) => { paper(ctx, r); flip(ctx, 248, G, 0.6, () => rat(ctx, r, 0, 0, 1, { armR: 0.2 })); snake(ctx, r, 96, G, 0.95, { path: [[-50, -6], [0, -8], [20, -30], [0, -56], [-10, -84], [20, -100], [60, -90], [96, -70]] }); [[152, 96], [172, 104]].forEach(q => drop(ctx, r, q[0], q[1], 0.6, RED)); heart(ctx, r, 254, 62, 1); };
  S.sang_chaud = (ctx, r) => { paper(ctx, r); snake(ctx, r, 140, G, 1.1, { mad: true }); [[96, 110], [198, 84], [112, 60], [216, 140]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 6, q[1] - 12], [q[0] - 2, q[1] - 22], [q[0] + 6, q[1] - 32]], 2.5, INK, 0.3)); flame(ctx, r, 240, 104, 0.9); flame(ctx, r, 70, 152, 0.7); };
  S.dernier_souffle = (ctx, r) => { paper(ctx, r); angel(ctx, r, 264, 108, 0.75, { tilt: 0.2, shut: true }); snake(ctx, r, 104, G, 1.0, { mouth: true, mad: true, path: [[-56, -6], [-20, -8], [10, -6], [40, -10], [62, -24]] }); [[198, 134, 1.3], [228, 120, 1.0]].forEach(q => at(ctx, q[0], q[1], Math.PI / 2 - 0.3, q[2], () => flame(ctx, r, 0, 0, 1))); drop(ctx, r, 84, 152, 0.6, RED); drop(ctx, r, 112, 148, 0.5, RED); };
  S.fievre = (ctx, r) => { paper(ctx, r); snake(ctx, r, 120, G, 1.0, { mad: true }); limb(ctx, r, [[178, 78], [216, 88]], 3.5, CREAM); dot(ctx, r, 218, 89, 5, RED); [[70, 62], [112, 46], [198, 50]].forEach(q => orb(ctx, r, q[0], q[1], 0.9)); arc(ctx, r, 132, 96, 76, 50, Math.PI * 1.05, Math.PI * 1.9, 2.5, INK, [5, 6]); [[62, 112], [68, 152]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] - 8, q[1] + 6], [q[0], q[1] + 12]], 2.5, INK, 0.2)); };
  S.mirage = (ctx, r) => { paper(ctx, r); snake(ctx, r, 84, G, 0.7, {}); snake(ctx, r, 192, G, 1.1, { ghost: true }); [[160, 152, 0.7], [228, 166, 0.7], [178, 84, 0.6]].forEach(q => puff(ctx, r, q[0], q[1], q[2], CREAM)); spear(ctx, r, [288, 96], [210, 110]); };
  S.exorcisme = (ctx, r) => { paper(ctx, r); snake(ctx, r, 120, G, 1.05, { path: [[-56, -6], [0, -8], [40, -12], [60, -40], [30, -64], [-10, -70], [-24, -96], [8, -108]] }); K.blob(ctx, r, 170, 152, 17, 15, INK, 3); bang(ctx, r, 180, 140, 0.4, YELLOW); [[216, 110, 0.3], [238, 142, 0.6], [208, 70, -0.2]].forEach((q, i) => card(ctx, r, q[0], q[1], q[2], 0.9, i === 1 ? BLUE : INK)); };
  S.fond_du_sac = (ctx, r) => { paper(ctx, r); snake(ctx, r, 96, G, 0.95, { noHat: true, path: [[-50, -6], [0, -8], [26, -28], [4, -52], [10, -76], [44, -84], [70, -70]] }); at(ctx, 178, 152, 0, 1.25, () => sack(ctx, r, 0, 0, 1)); bang(ctx, r, 240, 92, 1.1, RED); bang(ctx, r, 240, 92, 0.6, YELLOW); speed(ctx, r, 208, 84, 14, 2); };
  S.ouroboros = (ctx, r) => { paper(ctx, r, { noGround: true }); const p = []; for (let i = 0; i <= 10; i++) { const a = -0.3 + i / 10 * Math.PI * 1.82; p.push([Math.cos(a) * 56, Math.sin(a) * 52]); } snake(ctx, r, 162, 120, 1.0, { path: p, mouth: true, noHat: true }); [[162, 54, 1.0], [234, 98, 0.9], [90, 98, 0.9], [208, 184, 0.8], [116, 184, 0.8]].forEach(q => flame(ctx, r, q[0], q[1], q[2])); };
  S.pierre_philosophale = (ctx, r) => { paper(ctx, r); K.shape(ctx, r, [[162, 84], [196, 110], [186, 152], [140, 156], [126, 114]], RED, 4); K.line(ctx, r, [[162, 84], [158, 120], [140, 156]], 2, INK, 0.3); K.line(ctx, r, [[158, 120], [196, 110]], 2, INK, 0.3); snake(ctx, r, 162, G, 1.0, { path: [[-70, -6], [60, -8], [72, -28], [56, -44], [-50, -40], [-64, -60], [-50, -84], [-16, -98], [20, -100]] }); [[228, 70], [100, 62], [242, 120]].forEach(q => spark(ctx, r, q[0], q[1], 0.8, YELLOW)); };

  // ----- 8 décembre : Cuir Épais, les deux formes du Hibou, la Braise, les quatre souvenirs interdits (des objets, jamais personne) -----
  const KR = '#c9a66b', SHADE = '#23202a';
  const shaft = (ctx, r, x, y, rot) => at(ctx, x, y, rot, 1, () => { K.line(ctx, r, [[0, 0], [30, 0]], 3, INK, 0.2); tri(ctx, r, [30, -5], [40, 0], [30, 5], CREAM, 2.5); });
  const sun = (ctx, r, x, y, rad) => { for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2 + 0.2; K.line(ctx, r, [[x + Math.cos(a) * (rad + 6), y + Math.sin(a) * (rad + 6)], [x + Math.cos(a) * (rad + 16), y + Math.sin(a) * (rad + 16)]], 3, YELLOW, 0.2); } K.blob(ctx, r, x, y, rad, rad, YELLOW, 3.5); };
  S.cuir_epais = (ctx, r) => { paper(ctx, r); toad(ctx, r, 156, G, 1.05, { back: true, squash: 0.6 });
    [[92, 50, 1.2], [150, 42, 1.5], [214, 50, 1.9]].forEach(a => shaft(ctx, r, a[0], a[1], a[2]));
    [[232, 112, 1.5], [250, 90, 1.2], [264, 72, 0.9]].forEach(q => zig(ctx, r, q[0], q[1], q[2]));
    at(ctx, 72, 138, 0, 1, () => { shieldPic(ctx, r, 0, 0, 1.4, CREAM); ctx.save(); ctx.beginPath(); ctx.rect(-24, -26, 24, 56); ctx.clip(); shieldPic(ctx, K.rnd(9), 0, 0, 1.4, BLUE); ctx.restore(); K.line(ctx, r, [[0, -20], [0, 22]], 2.5, INK, 0.1); }); };
  S.eclipse = (ctx, r) => { paper(ctx, r); sun(ctx, r, 74, 66, 20); K.blob(ctx, r, 84, 62, 19, 19, INK, 0);
    angel(ctx, r, 256, 106, 0.88, { tilt: 0.2, halo: 0.4 });
    owl(ctx, r, 132, G, 0.84, { lean: 0.42, peck: 0.5, wingL: 0.9, wingR: -0.2, mad: true, darkWings: true });
    bang(ctx, r, 212, 100, 0.65, RED); feather(ctx, r, 70, 152, 0.5, 0.6, SHADE); feather(ctx, r, 96, 122, -0.3, 0.5, SHADE); };
  S.aube = (ctx, r) => { paper(ctx, r);
    for (let i = 0; i < 7; i++) { const a = Math.PI + Math.PI * (i + 0.5) / 7; K.line(ctx, r, [[252 + Math.cos(a) * 46, G + Math.sin(a) * 46], [252 + Math.cos(a) * 62, G + Math.sin(a) * 62]], 3, YELLOW, 0.2); }
    K.shape(ctx, r, halfArc(252, G, 38, 38), YELLOW, 3.5);
    owl(ctx, r, 136, G, 0.9, { dark: true, wingL: 1.5, wingR: 1.5, shut: true });
    feather(ctx, r, 62, 96, -0.5, 0.6, CREAM); feather(ctx, r, 214, 60, 0.4, 0.6, CREAM); feather(ctx, r, 226, 112, 0.2, 0.5, CREAM); shieldPic(ctx, r, 64, 150, 0.8, BLUE); };
  S.clair_obscur = (ctx, r) => { paper(ctx, r);
    K.shape(ctx, r, [[20, 10], [162, 10], [162, 214], [20, 214]], NIGHT, 0); K.line(ctx, r, [[26, G], [162, G - 2]], 3, CREAM, 0.6);
    ctx.save(); ctx.beginPath(); ctx.rect(0, 0, 162, 224); ctx.clip(); owl(ctx, K.rnd(5), 162, G, 1.02, { wingL: 1.5, shut: true }); ctx.restore();
    ctx.save(); ctx.beginPath(); ctx.rect(162, 0, 162, 224); ctx.clip(); owl(ctx, K.rnd(5), 162, G, 1.02, { dark: true, mad: true, wingR: 1.2 }); ctx.restore();
    K.line(ctx, r, [[162, 22], [162, 206]], 2.5, INK, 0);
    K.line(ctx, r, K.ellipsePts(92, 56, 24, 7, 14).concat([[116, 56]]), 4, YELLOW, 0.2); [[70, 78], [92, 84], [114, 78]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 12]], 2.5, YELLOW, 0.2));
    slash(ctx, r, 244, 84, 44, -0.8); slash(ctx, r, 256, 104, 44, -0.8); slash(ctx, r, 268, 124, 40, -0.8); };
  S.ombre_portee = (ctx, r) => { paper(ctx, r); angel(ctx, r, 260, 106, 0.85, { tilt: 0.2, halo: 0.4, shut: true });
    ctx.save(); ctx.globalAlpha = 0.5; owl(ctx, r, 98, G, 1.14, { lean: 0.3, peck: 0.3, dark: true, wingL: 0.9 }); ctx.restore();
    owl(ctx, r, 146, G, 0.78, { lean: 0.42, peck: 0.5, wingL: 0.9, wingR: -0.2, mad: true });
    bang(ctx, r, 218, 104, 0.6, RED); bang(ctx, r, 226, 72, 0.5, NIGHT); };
  S.penombre = (ctx, r) => { paper(ctx, r);
    K.shape(ctx, r, [[166, 34], [300, 34], [300, G], [166, G]], NIGHT, 3.5); sun(ctx, r, 82, 68, 17);
    owl(ctx, r, 166, G, 0.9, { shut: true });
    ctx.save(); ctx.beginPath(); ctx.rect(166, 34, 134, G - 34); ctx.clip(); ctx.globalAlpha = 0.45; owl(ctx, K.rnd(3), 166, G, 0.9, { dark: true, shut: true }); ctx.restore();
    orb(ctx, r, 244, 76, 1.2); card(ctx, r, 250, 130, 0.2, 1.1, BLUE); [[64, 132, 1.2], [84, 112, 0.9]].forEach(q => zig(ctx, r, q[0], q[1], q[2])); };
  S.office_des_tenebres = (ctx, r) => { paper(ctx, r);
    owl(ctx, r, 162, G - 22, 0.9, { wingL: 1.3, wingR: 1.3 });
    at(ctx, 80, G, 0, 0.36, () => rat(ctx, r, 0, 0, 1, {})); at(ctx, 232, G, 0, 0.34, () => toad(ctx, r, 0, 0, 1, {})); at(ctx, 268, G, 0, 0.3, () => snake(ctx, r, 0, 0, 1, {}));
    K.shape(ctx, r, [[118, 150], [162, 158], [206, 150], [206, 182], [162, 190], [118, 182]], CREAM, 3.5); K.line(ctx, r, [[162, 158], [162, 190]], 2.5, INK, 0.1);
    [162, 170].forEach(yy => { K.line(ctx, r, [[128, yy - 4], [154, yy]], 1.8, INK, 0.2); K.line(ctx, r, [[170, yy], [190, yy - 3]], 1.8, INK, 0.2); });
    [[204, 136], [222, 112], [246, 92], [226, 66], [262, 70], [270, 118]].forEach(q => { dot(ctx, r, q[0], q[1], 3); K.line(ctx, r, [[q[0] - 6, q[1] - 5], [q[0], q[1]], [q[0] + 6, q[1] - 5]], 1.6, INK, 0.1); }); };
  S.nuit_blanche = (ctx, r) => { paper(ctx, r);
    const p = []; for (let i = 0; i <= 32; i++) { const a = i / 32 * Math.PI * 2; p.push([162 + Math.cos(a) * 112, 112 + Math.sin(a) * 60 + Math.sin(a * 5) * 6]); } K.line(ctx, r, p, 5, 'rgba(69,66,77,0.4)', 0.8);
    [[66, 46, RED], [100, 30, CREAM], [224, 30, CREAM], [258, 46, INK]].forEach(q => { cierge(ctx, r, q[0], G, q[1], q[2], 0); K.line(ctx, r, [[q[0], G - q[1]], [q[0], G - q[1] - 6]], 2.5, INK, 0.1); K.line(ctx, r, [[q[0], G - q[1] - 10], [q[0] - 6, G - q[1] - 22], [q[0] + 5, G - q[1] - 34]], 2.5, NIGHT, 0.6); });
    owl(ctx, r, 162, G, 0.96, { dark: true, mad: true }); };
  S.braise_ardente = (ctx, r) => { paper(ctx, r);
    [-0.5, -0.17, 0.17, 0.5].forEach((a, i) => card(ctx, r, 162 + Math.sin(a) * 96, 168 - Math.cos(a) * 22, a, 1.7, [RED, BLUE, GREEN, YELLOW][i]));
    puff(ctx, r, 148, 52, 0.7, CREAM); puff(ctx, r, 178, 34, 0.5, CREAM);
    flame(ctx, r, 150, 96, 0.9); flame(ctx, r, 182, 98, 0.7);
    K.shape(ctx, r, [[132, 118], [146, 94], [176, 88], [196, 106], [190, 130], [158, 138]], RED, 4); K.shape(ctx, r, [[148, 114], [158, 100], [176, 102], [180, 116], [164, 126]], YELLOW, 0); dot(ctx, r, 166, 112, 4, CREAM);
    drop(ctx, r, 246, 72, 1.7, BLUE); orb(ctx, r, 270, 106, 0.8); [[62, 60], [84, 78], [60, 100], [84, 118]].forEach(q => heart(ctx, r, q[0], q[1], 0.75, RED)); };
  S.la_porte = (ctx, r) => { paper(ctx, r);
    K.shape(ctx, r, [[110, G], [110, 40], [214, 40], [214, G]], NIGHT, 4); K.shape(ctx, r, [[121, G], [121, 51], [203, 51], [203, G]], RED, 3.5);
    [[131, 62, 193, 104], [131, 116, 193, 168]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[2], q[1]], [q[2], q[3]], [q[0], q[3]], [q[0], q[1]]], 2.2, INK, 0.2));
    K.shape(ctx, r, [[150, 107], [200, 107], [200, 114], [150, 114]], YELLOW, 2.5); dot(ctx, r, 156, 110, 2.5); dot(ctx, r, 190, 146, 5.5, YELLOW);
    [[152, 0], [140, 1], [130, 0], [122, 1]].forEach(q => K.line(ctx, r, [[94 - q[1] * 3, q[0]], [108, q[0]]], 2, INK, 0.1)); K.line(ctx, r, [[82, 118], [92, 122], [82, 126]], 1.8, INK, 0.1);
    [[258, 78, 3.25], [268, 118, 3.1], [256, 152, 2.95]].forEach(a => shaft(ctx, r, a[0], a[1], a[2])); [[218, 82], [226, 116], [216, 148]].forEach(q => bang(ctx, r, q[0], q[1], 0.3)); };
  S.la_moufle = (ctx, r) => { paper(ctx, r, { noGround: true });
    const mit = (x, y, rot, k, fx) => at(ctx, x, y, rot, k, () => { if (fx) ctx.scale(-1, 1); K.shape(ctx, r, [[-16, 30], [-18, -10], [-10, -30], [8, -32], [18, -14], [18, 2], [28, -8], [36, -2], [22, 18], [16, 30]], RED, 4); K.shape(ctx, r, [[-18, 30], [18, 30], [18, 42], [-18, 42]], CREAM, 3); [-9, 0, 9].forEach(xx => K.line(ctx, r, [[xx, 31], [xx, 41]], 1.8, INK, 0.1)); K.line(ctx, r, [[-8, -12], [2, -4], [-8, 4]], 2, CREAM, 0.2); });
    K.line(ctx, r, [[110, 170], [78, 128], [104, 62], [162, 44], [220, 62], [246, 128], [214, 170]], 2.5, INK, 1.2);
    mit(130, 124, 0.55, 1.15, false); mit(194, 124, -0.55, 1.15, true);
    [[62, 70], [262, 80], [162, 84], [84, 176], [240, 176]].forEach(q => spark(ctx, r, q[0], q[1], 0.55, BLUE)); };
  S.la_cloche = (ctx, r) => { paper(ctx, r);
    K.line(ctx, r, [[56, 56], [92, 56]], 4, INK, 0.2); K.line(ctx, r, [[70, 56], [70, 70], [64, 76]], 3, INK, 0.2); K.line(ctx, r, [[60, 78], [58, 96]], 2.5, INK, 0.3); K.line(ctx, r, [[78, 78], [82, 96]], 2.5, INK, 0.3);
    K.shape(ctx, r, [[50, 96], [90, 96], [92, 136], [48, 136]], KR, 3.5); K.shape(ctx, r, [[50, 96], [90, 96], [86, 114], [54, 114]], RED, 3); dot(ctx, r, 70, 114, 3, YELLOW);
    at(ctx, 166, 112, -0.35, 1.3, () => { K.line(ctx, r, [[0, -32], [0, -58]], 10, INK, 0.1); K.line(ctx, r, [[0, -32], [0, -58]], 5, KR, 0.1); K.shape(ctx, r, [[-10, -34], [10, -34], [22, -6], [30, 22], [-30, 22], [-22, -6]], YELLOW, 4); K.line(ctx, r, [[-30, 22], [30, 22]], 5, INK, 0.2); K.blob(ctx, r, 8, 31, 7, 7, NIGHT, 3); });
    arc(ctx, r, 166, 116, 60, 54, -0.7, 0.5, 3, INK); arc(ctx, r, 166, 116, 60, 54, Math.PI - 0.5, Math.PI + 0.7, 3, INK);
    card(ctx, r, 246, 62, 0.3, 1.0, RED); card(ctx, r, 266, 106, 0.6, 0.9, BLUE); card(ctx, r, 246, 152, -0.2, 0.9, GREEN); };
  S.neuf_heures = (ctx, r) => { paper(ctx, r, { night: true, noGround: true });
    K.blob(ctx, r, 118, 112, 54, 54, CREAM, 4.5); for (let i = 0; i < 12; i++) { const a = i / 12 * Math.PI * 2; K.line(ctx, r, [[118 + Math.cos(a) * 42, 112 + Math.sin(a) * 42], [118 + Math.cos(a) * 48, 112 + Math.sin(a) * 48]], i % 3 ? 2 : 3.5, INK, 0); }
    K.line(ctx, r, [[118, 112], [86, 112]], 5.5, INK, 0.1); K.line(ctx, r, [[118, 112], [118, 70]], 3.5, INK, 0.1); dot(ctx, r, 118, 112, 4.5, RED);
    at(ctx, 228, 92, -0.2, 1.7, () => { K.shape(ctx, r, [[-13, -16], [-2, -16], [-4, -5], [-1, 5], [-3, 16], [-13, 16]], CREAM, 2.5); tri(ctx, r, [-10, -3], [-6, 3], [-10, 9], RED, 0); });
    at(ctx, 240, 96, 0.12, 1.7, () => { K.shape(ctx, r, [[1, -16], [12, -16], [12, 16], [0, 16], [2, 5], [-1, -5]], CREAM, 2.5); tri(ctx, r, [8, -3], [4, 3], [8, 9], RED, 0); });
    at(ctx, 234, 176, -1.5, 1.3, () => { K.shape(ctx, r, [[-2, -3], [40, -15], [50, -3], [4, 4]], CREAM, 3); K.shape(ctx, r, [[-2, 3], [40, 15], [50, 3], [4, -4]], CREAM, 3); K.blob(ctx, r, -11, -9, 8, 8, RED, 3); K.blob(ctx, r, -11, 9, 8, 8, RED, 3); dot(ctx, r, -11, -9, 3.5, NIGHT); dot(ctx, r, -11, 9, 3.5, NIGHT); dot(ctx, r, 2, 0, 2.5); });
    spark(ctx, r, 268, 50, 0.9, YELLOW); spark(ctx, r, 60, 54, 0.6, YELLOW); };

  // ----- Les cartes de Melchisédech (combat final) : des habits vides sur une chaise haute, un œil qui flotte, une couronne trop grande -----
  // melch : o.armL / o.armR = où va la manchette (repère du personnage, sol en 0, il fait 210 de haut), mad (l'œil rayonne), noCrown, noEye
  function melch(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.melch(ctx, r, x, y, k, o);
    o = o || {};
    at(ctx, x, y, 0, k, () => {
      [-1, 1].forEach(sd => K.shape(ctx, r, [[sd * 30, -70], [sd * 21, -70], [sd * 38, 0], [sd * 48, 0]], INK, 3));
      K.line(ctx, r, [[-42, -24], [42, -24]], 6, INK, 0.2);
      K.shape(ctx, r, [[-30, -70], [-32, -160], [-18, -178], [18, -178], [32, -160], [30, -70]], INK, 4); dot(ctx, r, -18, -178, 4, RED); dot(ctx, r, 18, -178, 4, RED);
      K.shape(ctx, r, [[-54, -80], [54, -80], [56, -66], [-56, -66]], INK, 4);
      const cuffs = [o.armL || [-62, -50], o.armR || [62, -50]];
      K.shape(ctx, r, [[-16, -126], [16, -126], [26, -96], [40, -40], [46, -12], [34, -18], [22, -8], [10, -18], [0, -6], [-10, -18], [-22, -8], [-34, -18], [-46, -12], [-40, -40], [-26, -96]], RED, 4.5);
      K.shape(ctx, r, [[-8, -122], [8, -122], [12, -30], [0, -18], [-12, -30]], CREAM, 3); [-96, -64].forEach(yy => { K.almond(ctx, r, 0, yy, 7, 4.5, YELLOW, 0, 1, 1); });
      cuffs.forEach((c, i) => { const sd = i ? 1 : -1, sx = sd * 18, sy = -116, mx = (sx + c[0]) / 2 + sd * 6, my = Math.min(sy, c[1]) - (Math.abs(c[0] - sx) > 90 ? 34 : 4);
        limb(ctx, r, [[sx, sy], [mx, my], c], 15, RED); K.blob(ctx, r, c[0], c[1], 13, 7, CREAM, 3.5); K.blob(ctx, r, c[0], c[1], 7.5, 3.2, INK, 0); });
      K.blob(ctx, r, 0, -128, 20, 8, CREAM, 4); K.blob(ctx, r, 0, -129, 12, 4, INK, 0);
      if (o.mad) for (let i = 0; i < 10; i++) { const a = i / 10 * Math.PI * 2; K.line(ctx, r, [[Math.cos(a) * 26, -152 + Math.sin(a) * 20], [Math.cos(a) * 40, -152 + Math.sin(a) * 31]], 3, RED, 0.2); }
      if (!o.noEye) K.almond(ctx, r, 0, -152, o.mad ? 22 : 18, o.mad ? 14 : 11, RED, 0, 1, 1);
      if (!o.noCrown) at(ctx, 2, -176, -0.12, 0.95, () => { K.shape(ctx, r, [[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], YELLOW, 4); dot(ctx, r, 0, -8, 3, RED); });
    });
  }
  const HEROES = [rat, toad, owl, snake];
  const minis = (ctx, r, xs, k, tilt) => xs.forEach((x, i) => at(ctx, x, G, (tilt || 0) * (i % 2 ? 1 : -1), k || 0.28, () => HEROES[i % 4](ctx, r, 0, 0, 1, {})));
  const noOrb = (ctx, r, x, y, k) => { orb(ctx, r, x, y, k); cross(ctx, r, x, y, 1.3 * k, INK); };
  const eyeWheel = (ctx, r, x, y, R, rot) => { K.blob(ctx, r, x, y, R, R, YELLOW, 4); K.blob(ctx, r, x, y, R * 0.6, R * 0.6, PAPER, 3.5);
    for (let i = 0; i < 4; i++) { const a = rot + i * Math.PI / 2 + 0.4; K.line(ctx, r, [[x + Math.cos(a) * R * 0.2, y + Math.sin(a) * R * 0.2], [x + Math.cos(a) * R * 0.6, y + Math.sin(a) * R * 0.6]], 3, INK, 0.2); }
    for (let i = 0; i < 8; i++) { const a = rot + i * Math.PI / 4; K.almond(ctx, r, x + Math.cos(a) * R * 0.8, y + Math.sin(a) * R * 0.8, R * 0.16, R * 0.1, RED, a + Math.PI / 2, 1, 1); }
    K.blob(ctx, r, x, y, R * 0.2, R * 0.2, RED, 3); };
  S.petite_main = (ctx, r) => { paper(ctx, r); minis(ctx, r, [184, 212, 242, 268], 0.27, 0.3); melch(ctx, r, 92, G, 0.62, { armR: [205, -100] }); bang(ctx, r, 222, 140, 0.55, YELLOW); speed(ctx, r, 236, 78, 18, 3, -1.2); };
  S.caprice = (ctx, r) => { paper(ctx, r); at(ctx, 232, G, 0.25, 0.5, () => rat(ctx, r, 0, 0, 1, {})); melch(ctx, r, 92, G, 0.62, { armR: [186, -116] }); [[196, 52], [228, 42], [260, 54]].forEach(q => spark(ctx, r, q[0], q[1], 1.3, YELLOW)); bang(ctx, r, 226, 104, 0.5, RED); };
  S.colere = (ctx, r) => { paper(ctx, r); [[186, 150], [214, 156], [242, 150], [268, 156]].forEach(q => K.line(ctx, r, [[136, 88], q], 2.5, YELLOW, 0.3)); minis(ctx, r, [186, 214, 242, 268], 0.27, 0.9);
    melch(ctx, r, 104, G, 0.62, { mad: true, armL: [-70, -120], armR: [70, -120] }); at(ctx, 236, 70, -0.4, 0.9, () => palm(ctx, r)); feather(ctx, r, 262, 100, 0.5, 0.5, CREAM); };
  S.habits = (ctx, r) => { paper(ctx, r); melch(ctx, r, 162, G, 0.66, { armL: [-128, -108], armR: [128, -108] }); shieldPic(ctx, r, 70, 150, 1.0, BLUE); shieldPic(ctx, r, 254, 150, 1.0, BLUE); [[64, 60, 0.5], [262, 60, 2.6]].forEach(a => shaft(ctx, r, a[0], a[1], a[2])); };
  S.dent_de_lait = (ctx, r) => { paper(ctx, r); [[8, 8], [4, 4], [0, 0]].forEach(d => card(ctx, r, 232 + d[0], 160 + d[1], 0.05, 1.5, RED)); melch(ctx, r, 92, G, 0.62, { armR: [196, -160] });
    K.shape(ctx, r, [[220, 96], [244, 96], [246, 110], [240, 126], [232, 114], [224, 126], [218, 110]], '#fffdf4', 3); speed(ctx, r, 232, 80, 12, 2, -Math.PI / 2); };
  S.prenom = (ctx, r) => { paper(ctx, r); at(ctx, 222, G, 0, 0.42, () => toad(ctx, r, 0, 0, 1, { squash: 0.5 })); melch(ctx, r, 92, G, 0.62, { armR: [150, -150] });
    at(ctx, 222, 82, -0.08, 1, () => { K.shape(ctx, r, [[-44, -24], [44, -24], [44, 24], [-44, 24]], CREAM, 3.5); K.line(ctx, r, [[-38, -18], [38, -18], [38, 18], [-38, 18], [-38, -18]], 2, BLUE, 0.2); K.line(ctx, r, [[-30, 4], [-20, -8], [-10, 6], [0, -8], [10, 6], [20, -8], [30, 4]], 4, INK, 0.5); });
    noOrb(ctx, r, 268, 136, 0.9); };
  S.trou_de_memoire = (ctx, r) => { paper(ctx, r, { noGround: true }); omen(ctx, r, 150, 86, 1.5);
    K.shape(ctx, r, [[104, 116], [132, 98], [170, 104], [206, 96], [226, 122], [214, 154], [176, 166], [134, 160], [108, 144]], INK, 0);
    [[100, 112], [130, 92], [208, 90], [232, 122], [214, 160], [132, 166]].forEach((q, i) => tri(ctx, r, [q[0] - 8, q[1] + 4], [q[0] + 2, q[1] - 8], [q[0] + 9, q[1] + 5], PAPER, 2.5));
    at(ctx, 256, 66, 0.5, 1, () => { K.shape(ctx, r, [[-18, -10], [18, -10], [18, 10], [-18, 10]], RED, 3); K.shape(ctx, r, [[-18, -10], [-4, -10], [-4, 10], [-18, 10]], BLUE, 3); }); [[236, 92], [226, 80], [244, 104]].forEach(q => dot(ctx, r, q[0], q[1], 2.5, RED)); };
  S.berceuse = (ctx, r) => { paper(ctx, r); melch(ctx, r, 112, G, 0.62, { armR: [104, -196] });
    at(ctx, 168, 54, -1.9, 0.8, () => { K.shape(ctx, r, [[-16, -22], [16, -22], [12, 0], [4, 6], [4, 18], [14, 24], [-14, 24], [-4, 18], [-4, 6], [-12, 0]], YELLOW, 3.5); });
    K.line(ctx, r, [[146, 62], [132, 80], [118, 99]], 5, RED, 0.3); [[226, 122], [256, 96]].forEach(q => arrowTo(ctx, r, q[0], q[1], -Math.PI / 2, RED, 1.2)); };
  S.il_a_faim = (ctx, r) => { paper(ctx, r); melch(ctx, r, 92, G, 0.62, { armR: [176, -84] });
    [[214, -0.2], [252, 0.25]].forEach(q => at(ctx, q[0], 156, q[1], 1, () => { K.shape(ctx, r, [[-20, 20], [-22, -6], [-10, -20], [12, -20], [20, -8], [16, 20]], KR, 3.5); K.line(ctx, r, [[-10, -8], [2, -2]], 2.5, INK, 0.2); K.line(ctx, r, [[-6, 4], [6, 10]], 2.5, INK, 0.2); }));
    [[232, 150], [228, 166], [238, 172]].forEach(q => dot(ctx, r, q[0], q[1], 2.4, KR)); heart(ctx, r, 222, 76, 1.1, RED); heart(ctx, r, 256, 96, 0.8, RED); };
  S.poignee = (ctx, r) => { paper(ctx, r); at(ctx, 244, G, 0, 0.5, () => rat(ctx, r, 0, 0, 1, { armL: 2.7 })); melch(ctx, r, 92, G, 0.62, { armR: [184, -84] }); noOrb(ctx, r, 240, 62, 1.0); [[200, 104], [214, 150]].forEach(q => zig(ctx, r, q[0], q[1], 0.9)); };
  S.roues = (ctx, r) => { paper(ctx, r); minis(ctx, r, [236, 262], 0.27, 0.8); eyeWheel(ctx, r, 104, 128, 48, 0.3); eyeWheel(ctx, r, 190, 142, 34, 1.0); speed(ctx, r, 52, 96, 22, 4); K.line(ctx, r, [[50, G + 8], [150, G + 6]], 2.5, INK, 0.3); bang(ctx, r, 232, 132, 0.5, RED); };
  S.sans_pere = (ctx, r) => { paper(ctx, r);
    K.line(ctx, r, [[162, 40], [162, 52]], 2.5, INK, 0.1); K.shape(ctx, r, [[92, 52], [232, 52], [232, 136], [92, 136]], KR, 4);
    [128, 196].forEach(x => { K.blob(ctx, r, x, 94, 26, 32, PAPER, 3); arc(ctx, r, x, 94, 14, 18, 0, Math.PI * 2, 2, INK, [5, 5]); });
    at(ctx, 148, G, 0.08, 1.0, () => { K.shape(ctx, r, [[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], YELLOW, 4); dot(ctx, r, 0, -8, 3, RED); });
    [[204, G], [230, G + 2]].forEach(sh => K.shape(ctx, r, [[sh[0] - 11, sh[1] - 13], [sh[0] - 2, sh[1] - 13], [sh[0], sh[1] - 5], [sh[0] + 13, sh[1] - 2], [sh[0] + 14, sh[1]], [sh[0] - 11, sh[1]]], RED, 3)); };


  // ----- Les cartes d'hôte (12 décembre) : au combat final, Melchisédech joue aussi deux cartes du héros qu'il porte. -----
  // Une idée par vignette : ce qu'il a pris au héros (son dos, ses doigts, ses yeux, sa langue…) sort des habits vides.
  // la serre du Hibou : la patte part de l'origine vers le bas, trois doigts, trois griffes
  const talon = (ctx, r, x, y, rot, k) => CAT.on ? CAT.talon(ctx, r, x, y, rot, k) : at(ctx, x, y, rot, k || 1, () => {
    limb(ctx, r, [[0, -22], [0, 0]], 5, YELLOW);
    [[-15, 15, -11, 5], [0, 21, 0, 8], [15, 15, 11, 5]].forEach(t => { limb(ctx, r, [[0, 0], [t[2], t[3]], [t[0], t[1]]], 4, YELLOW); tri(ctx, r, [t[0] - 3.5, t[1]], [t[0] + 3.5, t[1]], [t[0], t[1] + 10], INK, 0); });
  });
  // le museau du Chien, qui sort d'une manche ou du col (origine : là où il sort), tourné vers la droite ; hold : ce qu'il tient dans la gueule
  const muzzle = (ctx, r, x, y, rot, k, hold) => CAT.on ? CAT.muzzle(ctx, r, x, y, rot, k, hold) : at(ctx, x, y, rot || 0, k || 1, () => {
    K.shape(ctx, r, [[-4, -11], [14, -13], [38, -5], [40, 7], [12, 11], [-4, 9]], FLESH, 3.5);
    dot(ctx, r, 39, -2, 4.4); K.line(ctx, r, [[16, 6], [28, 8], [38, 5]], 2.2, INK, 0.2);
    if (hold) at(ctx, 34, 12, 0, 1, () => hold(ctx, r));
  });
  // la main du Crapaud, ouverte : quatre doigts aux bouts ronds (origine : le poignet, doigts vers le haut)
  const toadHand = (ctx, r, x, y, rot, k) => CAT.on ? CAT.toadHand(ctx, r, x, y, rot, k) : at(ctx, x, y, rot || 0, k || 1, () => {
    [[-0.95, 15], [-0.32, 18], [0.32, 18], [0.95, 15]].forEach(f => { const ex = Math.sin(f[0]) * f[1], ey = -4 - Math.cos(f[0]) * f[1]; limb(ctx, r, [[0, -4], [ex, ey]], 3.2, GREEN); K.blob(ctx, r, ex, ey, 3.6, 3.6, GREEN, 2.2); });
    K.blob(ctx, r, 0, -2, 9, 7.5, GREEN, 3);
  });
  // la tête du Chien seule (celle de dogH, oreille bleue, casquette à hélice), museau à droite ; o : mouth, noHat, hold
  const dogHead = (ctx, r, x, y, rot, k, o) => CAT.on ? CAT.dogHead(ctx, r, x, y, rot, k, o) : at(ctx, x, y, rot || 0, k || 1, () => {
    o = o || {};
    if (o.mouth) { K.shape(ctx, r, [[6, 8], [34, 8], [28, 24], [10, 18]], INK, 3); K.blob(ctx, r, 22, 17, 6, 4, RED, 0); }
    K.shape(ctx, r, [[-13, -15], [12, -16], [36, -5], [37, 8], [8, 11], [-13, 8]], FLESH, 4);
    if (!o.mouth) K.line(ctx, r, [[14, 6], [26, 8], [35, 5]], 2.2, INK, 0.2);
    K.shape(ctx, r, [[-11, -13], [-23, -4], [-19, 17], [-6, 10]], BLUE, 3.5);
    K.blob(ctx, r, 7, -4, 6, 6, YELLOW, 2.2); dot(ctx, r, 8, -4, 2.4);
    dot(ctx, r, 36, -3, 4.2);
    if (!o.noHat) {
      K.shape(ctx, r, [[10, -17], [26, -15], [24, -10], [10, -12]], BLUE, 2.5);
      K.shape(ctx, r, [[-13, -15], [-10, -25], [-1, -30], [8, -26], [12, -16]], RED, 3);
      K.shape(ctx, r, [[-5, -16], [-3, -28], [2, -29], [4, -16]], YELLOW, 2);
      K.line(ctx, r, [[0, -30], [0, -37]], 2.5, INK, 0.1);
      K.blob(ctx, r, -8, -38, 8, 3, YELLOW, 2.5); K.blob(ctx, r, 8, -38, 8, 3, RED, 2.5); dot(ctx, r, 0, -38, 2.2);
    }
    if (o.hold) at(ctx, 34, 10, 0, 1, () => o.hold(ctx, r));
  });
  // la langue fourchue du Serpent, le long d'un chemin
  const forked = (ctx, r, pts, w) => { limb(ctx, r, pts, w || 4.5, RED); const a = pts[pts.length - 2], b = pts[pts.length - 1], an = Math.atan2(b[1] - a[1], b[0] - a[0]);
    [-0.5, 0.5].forEach(d => limb(ctx, r, [b, [b[0] + Math.cos(an + d) * 16, b[1] + Math.sin(an + d) * 16]], (w || 4.5) - 1.2, RED)); };

  // Le Dos du Crapaud : il a mis la peau du Crapaud à l'envers par-dessus la robe, les verrues et les piquants dehors ; le Rat s'y pique
  S.hote_dos = (ctx, r) => { paper(ctx, r);
    melch(ctx, r, 104, G, 0.66, { armL: [-88, -36], armR: [88, -36] });
    at(ctx, 104, G, 0, 0.66, () => {
      [[-60, -108, -2.45], [-74, -70, -3.0], [-66, -30, 2.75], [60, -108, -0.7], [74, -70, -0.14], [66, -30, 0.4]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => tri(ctx, r, [-8, -9], [22, 0], [-8, 9], CREAM, 3)));
      K.shape(ctx, r, [[-22, -124], [22, -124], [52, -102], [64, -62], [54, -18], [0, -8], [-54, -18], [-64, -62], [-52, -102]], GREEN, 4.5);
      [[-30, -94, 8], [-4, -72, 10], [28, -92, 7], [36, -52, 9], [-36, -48, 8], [2, -32, 7], [4, -106, 5]].forEach(q => K.blob(ctx, r, q[0], q[1], q[2], q[2] - 1.5, null, 2.5));
    });
    flip(ctx, 234, G, 0.42, () => rat(ctx, r, 0, 0, 1, { armR: -0.25, head: -0.1 }));
    bang(ctx, r, 194, 140, 0.5, RED); sweat(ctx, r, 252, 92); };
  // L'Enclume du Crapaud : la manche levée vient de lâcher l'enclume au-dessus d'un héros
  S.hote_enclume = (ctx, r) => { paper(ctx, r);
    at(ctx, 230, G, 0, 0.42, () => owl(ctx, r, 0, 0, 1, { wingL: 1.1, wingR: 1.1 }));
    melch(ctx, r, 92, G, 0.62, { armR: [100, -160] });
    toadHand(ctx, r, 162, 76, 1.0, 1.45);
    anvil(ctx, r, 230, 98, 0.95);
    [[212, 52, 13], [230, 44, 19], [248, 52, 13]].forEach(q => speed(ctx, r, q[0], q[1], q[2], 1, -Math.PI / 2));
    sweat(ctx, r, 262, 116); };
  // Les Doigts du Rat : des doigts sortent de la manche vide et emportent le bouclier d'un héros
  S.hote_doigts = (ctx, r) => { paper(ctx, r);
    at(ctx, 246, G, 0, 0.42, () => toad(ctx, r, 0, 0, 1, { mouth: true }));
    dashed(ctx, r, [[201, 139], [223, 139], [223, 153], [212, 166], [201, 153], [201, 139]], INK, 2);
    melch(ctx, r, 92, G, 0.62, { armR: [126, -116] });
    shieldPic(ctx, r, 204, 106, 1.0, BLUE);
    [[[174, 104], [188, 89], [195, 88], [196, 99]], [[176, 106], [193, 90], [203, 88], [204, 99]], [[177, 109], [199, 92], [211, 90], [212, 101]]].forEach(f => limb(ctx, r, f, 3, FLESH));
    limb(ctx, r, [[176, 113], [187, 119], [195, 115]], 3, FLESH);
    speed(ctx, r, 248, 96, 16, 3); };
  // La Dette du Rat : une étiquette de gage nouée au cou d'un héros, la ficelle tenue par deux doigts dans la manche
  S.hote_dette = (ctx, r) => { paper(ctx, r);
    at(ctx, 240, G, 0, 0.6, () => owl(ctx, r, 0, 0, 1, {}));
    melch(ctx, r, 92, G, 0.62, { armR: [124, -120] });
    K.line(ctx, r, [[172, 105], [196, 124], [222, 128]], 2.2, INK, 0.3);
    K.line(ctx, r, [[204, 126], [200, 140]], 2.2, INK, 0.2);
    at(ctx, 198, 154, 0.12, 0.9, () => ticket(ctx, r, 0, 0, 0));
    [[[170, 103], [178, 100], [181, 105]], [[170, 108], [178, 111], [181, 106]]].forEach(f => limb(ctx, r, f, 3, FLESH)); };
  // Les Serres du Hibou : des serres sortent de la manche, au-dessus d'un héros qui n'entend rien
  S.hote_serres = (ctx, r) => { paper(ctx, r);
    at(ctx, 236, G, 0, 0.46, () => rat(ctx, r, 0, 0, 1, { armR: 0.9 }));
    melch(ctx, r, 92, G, 0.62, { armR: [136, -150] });
    talon(ctx, r, 190, 100, -0.55, 1.0);
    feather(ctx, r, 146, 62, 0.5, 0.45, RED); feather(ctx, r, 222, 66, -0.4, 0.4, RED); };
  // Les Yeux du Hibou : tout est noir ; il ne reste que les deux yeux du Hibou au-dessus du col, et ses cartes posées face cachée
  S.hote_yeux = (ctx, r) => { paper(ctx, r, { night: true });
    melch(ctx, r, 112, G, 0.7, { noEye: true });
    ctx.save(); ctx.globalAlpha = 0.8; K.shape(ctx, r, [[10, 10], [314, 10], [314, 214], [10, 214]], SHADE, 0); ctx.restore();
    [-14, 14].forEach(e => { K.blob(ctx, r, 112 + e, 73, 13, 13, CREAM, 3); K.blob(ctx, r, 112 + e, 73, 8, 8, YELLOW, 2.5); dot(ctx, r, 113 + e, 73, 3.4); });
    [[196, 130, -0.18], [228, 122, 0.02], [260, 130, 0.2]].forEach(q => at(ctx, q[0], q[1], q[2], 1.3, () => { K.shape(ctx, r, [[-11, -16], [11, -16], [11, 16], [-11, 16]], NIGHT, 2.5); K.line(ctx, r, [[-5, -1], [0, 3], [5, -1]], 1.8, CREAM, 0.1); })); };
  // La Langue du Serpent : la langue fourchue sort du col et goûte l'air au-dessus des héros, qui brûlent
  S.hote_langue = (ctx, r) => { paper(ctx, r);
    minis(ctx, r, [196, 228, 260], 0.3, 0.25);
    melch(ctx, r, 92, G, 0.62, {});
    forked(ctx, r, [[98, 101], [130, 92], [168, 104], [206, 94], [236, 98]]);
    [[196, 136], [228, 132], [260, 136]].forEach(q => flame(ctx, r, q[0], q[1], 0.7)); };
  // Le Souffle du Serpent : il souffle sur les braises, chaque flamme en donne une deuxième, plus grande
  S.hote_souffle = (ctx, r) => { paper(ctx, r);
    minis(ctx, r, [214, 256], 0.32, 0.2);
    melch(ctx, r, 92, G, 0.62, {});
    forked(ctx, r, [[98, 101], [110, 100]], 3.5);
    [[124, 88, 170, 80], [128, 98, 182, 98], [124, 108, 172, 114]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [(q[0] + q[2]) / 2, (q[1] + q[3]) / 2 - 4], [q[2], q[3]]], 2.5, INK, 0.3));
    [[204, 134, 0.75], [226, 128, 1.3], [246, 138, 0.75], [268, 130, 1.3]].forEach(q => flame(ctx, r, q[0], q[1], q[2])); };
  // La Bulle du Poisson : le Poisson, dans la manche, souffle une bulle sombre ; elle monte au-dessus d'un héros, avec son sablier
  S.hote_bulle = (ctx, r) => { paper(ctx, r);
    at(ctx, 234, G, 0, 0.46, () => toad(ctx, r, 0, 0, 1, {}));
    melch(ctx, r, 92, G, 0.62, { armR: [104, -150] });
    ctx.save(); ctx.beginPath(); ctx.rect(158, 60, 60, 60); ctx.clip(); fishBody(ctx, r, 160, 88, 0.62, -0.3, { mouth: true, noHat: true }); ctx.restore();
    bub(ctx, r, 186, 74, 5); bub(ctx, r, 198, 64, 7);
    K.blob(ctx, r, 234, 80, 27, 27, NIGHT, 3.5); K.line(ctx, r, [[218, 76], [225, 64]], 2.5, CREAM, 0.2);
    hourglass(ctx, r, 235, 94, 0.55);
    [[234, 112], [234, 120]].forEach(q => dot(ctx, r, q[0], q[1], 1.8)); };
  // La Peau du Poisson : les habits sont mouillés, couverts d'écailles ; le couteau du Rat glisse dessus et passe à côté
  S.hote_peau = (ctx, r) => { paper(ctx, r);
    flip(ctx, 250, G, 0.44, () => rat(ctx, r, 0, 0, 1, { armR: -0.3, head: 0.1 }));
    melch(ctx, r, 106, G, 0.66, {});
    at(ctx, 106, G, 0, 0.66, () => { for (let j = 0; j < 6; j++) { const y = -106 + j * 15, w = 17 + j * 4.4; for (let x = 15; x < w; x += 9) [-x, x].forEach(xx => K.line(ctx, r, [[xx - 4.5, y], [xx, y + 5], [xx + 4.5, y]], 2, CREAM, 0.1)); } });
    [[62, 160, 0.7], [150, 162, 0.7], [84, 176, 0.5], [132, 176, 0.5]].forEach(q => drop(ctx, r, q[0], q[1], q[2], BLUE));
    dashed(ctx, r, [[224, 134], [190, 128], [150, 122]], INK, 2); dashed(ctx, r, [[146, 116], [152, 96], [166, 78]], INK, 2);
    at(ctx, 172, 70, -0.95, 0.8, () => knife(ctx, r));
    [[138, 118], [144, 132]].forEach(q => drop(ctx, r, q[0], q[1], 0.45, BLUE)); };
  // Le Flair du Chien : la truffe du Chien sort du col et suit l'odeur jusqu'au héros, cerclé de rouge : c'est la Proie
  S.hote_flair = (ctx, r) => { paper(ctx, r);
    at(ctx, 256, G, 0, 0.5, () => owl(ctx, r, 0, 0, 1, {}));
    arc(ctx, r, 256, 138, 32, 44, 0, Math.PI * 2, 3, RED, [8, 7]);
    melch(ctx, r, 92, G, 0.62, { armR: [100, -96] });
    dogHead(ctx, r, 165, 118, -0.05, 0.74, { noHat: false });
    dashed(ctx, r, [[222, 128], [212, 120], [204, 126], [196, 116]], INK, 2);
    [[198, 100, -0.5], [200, 92, -0.9]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => K.line(ctx, r, [[0, 0], [9, 0]], 2, INK, 0.1))); };
  // La Balle du Chien : une manche lève la balle, personne ne la lance ; dans l'autre, le Chien rapporte la carte d'avant
  S.hote_balle = (ctx, r) => { paper(ctx, r);
    melch(ctx, r, 104, G, 0.62, { armL: [-72, -150], armR: [104, -104] });
    K.blob(ctx, r, 58, 70, 14, 14, RED, 3.5); arc(ctx, r, 46, 70, 9, 12, -1.1, 1.1, 2.2, CREAM); arc(ctx, r, 70, 70, 9, 12, 2.04, 4.24, 2.2, CREAM);
    dogHead(ctx, r, 180, 114, 0.04, 0.82, { hold: (c, rr) => card(c, rr, 8, 4, 0.35, 1.25, RED) });
    speed(ctx, r, 272, 98, 20, 3); };

  // ---------- les familiers du Serpent (8 décembre) : Couleuvre, Hydre, Basilic. Origine aux pieds. ----------
  // la petite tête commune : gueule fermée (langue) ou ouverte (un croc)
  const famHead = (ctx, r, o) => {
    if (o.mouth) { K.shape(ctx, r, [[-6, -9], [8, -11], [24, -10], [8, -1], [-6, 0]], GREEN, 3); K.shape(ctx, r, [[-6, 1], [8, 3], [22, 12], [8, 11], [-6, 9]], GREEN, 3); tri(ctx, r, [14, -7], [17, -1], [19, -8], CREAM, 1.5); }
    else { K.shape(ctx, r, [[-6, -9], [10, -8], [24, 0], [10, 8], [-6, 9]], GREEN, 3); if (!o.noTongue) { K.line(ctx, r, [[24, 0], [32, 0], [36, -4]], 2, RED, 0.2); K.line(ctx, r, [[32, 0], [36, 4]], 2, RED, 0.2); } }
    if (o.shut) K.line(ctx, r, [[2, -4], [10, -3]], 2.2, INK, 0.1); else { K.blob(ctx, r, 6, -3.5, 3.8, 3.8, o.mad ? RED : YELLOW, 1.6); dot(ctx, r, 6.8, -3.5, 1.5); }
  };
  const endDir = p => { const a = p[p.length - 2], b = p[p.length - 1]; return [b[0], b[1], Math.atan2(b[1] - a[1], b[0] - a[0])]; };
  // Les familiers des cartes sont les bêtes animées du combat (familiersanim.js, à charger avant de dessiner) : une image de leur planche
  // (geste, image), pieds (128, 226 de la case de 256) posés en (x, y), à l'échelle k, retournée vers la gauche si flip.
  // Sans familiersanim.js, faux : la scène garde alors l'ancien dessin (couleuvre, hydre, basilic ci-dessous).
  const fam = (ctx, id, clip, f, x, y, k, flip) => {
    const A = window.famAnim;
    if (!A || CAT.on) return false;   // en chats : couleuvre, hydre et basilic de cardchats.js
    ctx.save(); ctx.translate(x, y); if (flip) ctx.scale(-1, 1); ctx.scale(k, k); ctx.translate(-A.frame / 2, -A.ground); A.draw(ctx, id, clip, f); ctx.restore();
    return true;
  };
  // L'ancien dessin des familiers (avant le 10 décembre), gardé pour les outils qui ne chargent pas familiersanim.js.
  // La Couleuvre : petite, dressée comme un point d'interrogation, très fière d'elle.
  function couleuvre(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.couleuvre(ctx, r, x, y, k, o);
    o = o || {};
    const p = o.path || [[-22, -4], [6, -5], [16, -18], [4, -32], [-6, -46], [6, -60], [24, -58]];
    at(ctx, x, y, o.lean || 0, k, () => { limb(ctx, r, p, 8, GREEN); const e = endDir(p); at(ctx, e[0], e[1], e[2], 1, () => famHead(ctx, r, o)); });
  }
  // L'Hydre : trois têtes sur un seul corps emmêlé, chacune tournée ailleurs ; elles se disputent.
  function hydre(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.hydre(ctx, r, x, y, k, o);
    o = o || {};
    at(ctx, x, y, 0, k, () => {
      limb(ctx, r, [[-44, -4], [-12, -6], [14, -18], [-8, -30], [-26, -18], [-6, -8], [30, -6]], 11, GREEN);
      const necks = [[[-10, -26], [-28, -46], [-38, -68], [-58, -78]], [[0, -28], [4, -52], [-4, -78], [12, -96]], [[10, -24], [32, -42], [42, -64], [64, -70]]];
      necks.forEach((p, i) => { limb(ctx, r, p, 8, GREEN); const e = endDir(p); at(ctx, e[0], e[1], e[2], 1, () => { if (i === 0) ctx.scale(1, -1); famHead(ctx, r, { mouth: o.mouth === true || o.mouth === i, mad: i === 1 }); }); });
    });
  }
  // Le Basilic : un gros serpent couronné d'une crête de coq ; un œil fermé, l'autre fait peur même au Serpent.
  function basilic(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.basilic(ctx, r, x, y, k, o);
    o = o || {};
    const p = o.path || [[-50, -6], [2, -8], [30, -26], [6, -50], [-20, -68], [-10, -98], [22, -110]];
    at(ctx, x, y, o.lean || 0, k, () => {
      limb(ctx, r, p, 17, GREEN);
      for (let i = 0; i < p.length - 1; i++) dot(ctx, r, (p[i][0] + p[i + 1][0]) / 2, (p[i][1] + p[i + 1][1]) / 2, 3.2, CREAM);
      const e = endDir(p);
      at(ctx, e[0], e[1], e[2], 1, () => {
        K.shape(ctx, r, [[-12, -13], [-11, -30], [-3, -20], [4, -35], [11, -20], [19, -31], [21, -12]], RED, 3);
        if (o.mouth) { K.shape(ctx, r, [[-12, -15], [16, -17], [42, -14], [14, -2], [-12, 0]], GREEN, 4); K.shape(ctx, r, [[-12, 2], [14, 4], [38, 20], [14, 18], [-12, 15]], GREEN, 4); tri(ctx, r, [26, -11], [30, -1], [34, -12], CREAM, 2); }
        else K.shape(ctx, r, [[-12, -15], [16, -14], [42, 0], [16, 14], [-12, 15]], GREEN, 4);
        K.shape(ctx, r, [[14, 12], [18, 26], [26, 13]], RED, 2.5);
        K.blob(ctx, r, 6, -4, 8, 8, YELLOW, 2.5); dot(ctx, r, 7, -4, 3.6, RED); dot(ctx, r, 7.5, -4, 1.5);
        K.line(ctx, r, [[21, -5], [30, -2]], 2.6, INK, 0.1);
      });
    });
  }
  const egg = (ctx, r, x, y, k, crack) => at(ctx, x, y, 0, k || 1, () => { K.blob(ctx, r, 0, -15, 12, 16, CREAM, 3); if (crack) K.line(ctx, r, [[-10, -18], [-4, -13], [0, -20], [5, -14], [10, -19]], 2.2, INK, 0.1); });
  const shell = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot, k || 1, () => K.shape(ctx, r, [[-11, 0], [-11, -6], [-6, -2], [-2, -8], [3, -2], [8, -7], [11, 0], [6, 7], [-6, 7]], CREAM, 2.5));
  const nest = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-46, -16], [46, -16], [36, 0], [-36, 0]], YELLOW, 3.5); for (let i = 0; i < 9; i++) K.line(ctx, r, [[-40 + i * 10, -14], [-34 + i * 10 + (i % 2 ? 6 : -6), -2]], 2, INK, 0.3); [[-50, -18, -0.5], [48, -20, 0.6], [-20, -20, -0.2], [22, -21, 0.3]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => K.line(ctx, r, [[0, 0], [0, -11]], 2.5, YELLOW, 0.3))); });
  const sweat = (ctx, r, x, y) => { drop(ctx, r, x, y, 0.5, BLUE); drop(ctx, r, x + 12, y + 8, 0.4, BLUE); };

  S.oeuf = (ctx, r) => { paper(ctx, r); snake(ctx, r, 132, G, 0.95, { path: [[96, -6], [-46, -6], [-62, -26], [-44, -46], [-6, -48], [12, -66], [-2, -86], [-28, -88]] }); if (!fam(ctx, 'couleuvre', 'arrive', 7, 204, G, 0.74)) { egg(ctx, r, 196, G - 6, 1.9, true); couleuvre(ctx, r, 196, G - 58, 1.0, { path: [[0, 10], [0, -6], [8, -18], [22, -22]], mouth: true }); shell(ctx, r, 228, G - 60, 0.7, 0.9); } spark(ctx, r, 240, 84, 0.8, YELLOW); spark(ctx, r, 164, 62, 0.6, YELLOW); };
  S.au_pied = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 104, 0.8, { tilt: 0.2, halo: 0.5, shut: true }); snake(ctx, r, 86, G, 0.9, { mad: true, path: [[-40, -6], [30, -8], [62, -14], [28, -34], [-10, -44], [-24, -68], [-4, -90], [26, -92]] }); [14, 26].forEach(d => arc(ctx, r, 124, 92, d, d + 4, -0.7, 0.7, 2.5, INK)); if (!fam(ctx, 'couleuvre', 'mord', 5, 192, G, 0.64)) { couleuvre(ctx, r, 196, 122, 1.1, { path: [[-44, 8], [-20, 2], [2, 0], [24, -6]], mouth: true, mad: true }); speed(ctx, r, 146, 122, 20, 3); bang(ctx, r, 238, 110, 0.4, RED); } };
  S.becquee = (ctx, r) => { paper(ctx, r); snake(ctx, r, 96, G, 0.95, { mouth: true, path: [[-44, -6], [8, -8], [34, -28], [8, -50], [-18, -64], [-14, -92], [14, -106], [44, -92]] }); if (!fam(ctx, 'couleuvre', 'nourri', 1, 214, G, 0.6, true)) { feather(ctx, r, 178, 104, 1.2, 0.55, CREAM); ring(ctx, r, 196, 126, 0.3, 0.42); couleuvre(ctx, r, 216, G, 1.25, { path: [[26, -4], [2, -5], [-10, -18], [0, -32], [6, -46], [-4, -60]], mouth: true }); } heart(ctx, r, 250, 84, 0.8, RED); spark(ctx, r, 258, 128, 0.6, YELLOW); };
  S.nid = (ctx, r) => { paper(ctx, r); nest(ctx, r, 144, G, 1.5); shell(ctx, r, 104, G - 26, -0.3, 1.1); shell(ctx, r, 188, G - 24, 0.4, 1.0); shell(ctx, r, 224, G - 2, 2.6, 0.9); if (!fam(ctx, 'couleuvre', 'repos', 14, 150, G - 16, 0.64)) couleuvre(ctx, r, 146, G - 20, 1.3, { path: [[-8, 6], [-4, -12], [8, -26], [2, -42], [14, -56], [34, -54]], mouth: true, shut: true }); zig(ctx, r, 206, 66, 1.0); zig(ctx, r, 224, 50, 0.7); card(ctx, r, 262, 108, 0.2, 1.1, BLUE); };
  S.hydre = (ctx, r) => { paper(ctx, r); snake(ctx, r, 82, G, 0.72, { lean: -0.12, path: [[-44, -6], [8, -8], [30, -28], [6, -48], [-18, -58], [-26, -84], [-10, -104], [14, -108]] }); sweat(ctx, r, 112, 78); if (!fam(ctx, 'hydre', 'repos', 10, 206, G, 0.8)) { hydre(ctx, r, 190, G, 1.08, { mouth: true }); bang(ctx, r, 222, 76, 0.32, YELLOW); } };
  S.restes = (ctx, r) => { paper(ctx, r); snake(ctx, r, 110, G - 30, 0.85, { path: [[-30, 30], [-22, -6], [-2, -26], [-22, -48], [-12, -72], [16, -80]] }); tri(ctx, r, [108, 96], [132, 96], [120, 122], CREAM, 3); K.shape(ctx, r, [[70, G - 46], [262, G - 46], [262, G - 34], [70, G - 34]], CREAM, 3.5); K.line(ctx, r, [[86, G - 34], [82, G]], 5, RED, 0.2); K.line(ctx, r, [[246, G - 34], [250, G]], 5, RED, 0.2);
    K.blob(ctx, r, 176, G - 50, 24, 6, CREAM, 3); feather(ctx, r, 176, G - 56, 0.2, 0.5, CREAM); ring(ctx, r, 222, G - 54, 0.2, 0.4); [[196, G - 22], [206, G - 12]].forEach(q => dot(ctx, r, q[0], q[1], 3, YELLOW)); if (!fam(ctx, 'couleuvre', 'nourri', 2, 230, G - 46, 0.46, true)) couleuvre(ctx, r, 176, G, 1.05, { path: [[-26, -4], [-4, -5], [8, -14], [18, -22]], mouth: true }); };
  S.donner_de_soi = (ctx, r) => { paper(ctx, r); snake(ctx, r, 124, G, 0.9, { path: [[112, -30], [70, -12], [14, -8], [-30, -10], [-50, -34], [-36, -60], [-14, -74], [-34, -90]] }); if (!fam(ctx, 'couleuvre', 'repos', 0, 236, G, 0.46, true)) at(ctx, 252, G, 0, 1.2, () => { ctx.scale(-1, 1); couleuvre(ctx, r, 0, 0, 1, { path: [[-22, -4], [0, -5], [10, -14], [22, -22]], mouth: true }); }); [[212, 128], [224, 118]].forEach(q => drop(ctx, r, q[0], q[1], 0.45, RED)); heart(ctx, r, window.famAnim ? 238 : 252, window.famAnim ? 76 : 96, 0.7, RED); };
  S.basilic = (ctx, r) => { paper(ctx, r); if (!fam(ctx, 'basilic', 'arrive', 8, 212, G, 0.66)) { K.shape(ctx, r, [[168, G], [182, G - 14], [206, G - 8], [226, G - 16], [246, G - 6], [258, G]], NIGHT, 3); basilic(ctx, r, 218, G - 6, 0.98, { path: [[0, 4], [2, -22], [26, -42], [6, -66], [-18, -82], [-22, -110], [-56, -112]] }); } snake(ctx, r, 100, G, 0.6, { path: [[-44, -6], [8, -8], [30, -28], [6, -48], [-14, -60], [-10, -84], [-34, -92]] }); sweat(ctx, r, 58, 118); [[160, G - 14], [264, G - 16]].forEach(q => dot(ctx, r, q[0], q[1], 3)); };
  S.ravaler = (ctx, r) => { paper(ctx, r); snake(ctx, r, 124, G, 1.05, { mouth: true, path: [[-56, -6], [0, -8], [28, -26], [4, -48], [-20, -60], [-16, -86], [8, -98], [40, -90]] }); K.blob(ctx, r, 112, G - 62, 13, 11, BLUE, 3.5); limb(ctx, r, [[176, 84], [198, 78], [214, 90], [232, 82], [246, 92]], 7, GREEN); heart(ctx, r, 86, 60, 0.9, RED); card(ctx, r, 246, 138, -0.15, 1, BLUE); card(ctx, r, 268, 140, 0.15, 1, BLUE); };
  S.nichee = (ctx, r) => { paper(ctx, r); [[104, 0], [136, 0], [168, 0], [200, 0], [120, -26], [152, -26], [184, -26], [136, -52], [168, -52]].forEach((q, i) => egg(ctx, r, q[0], G + q[1], 1.05, i === 3)); if (!fam(ctx, 'couleuvre', 'arrive', 8, 236, G, 0.44)) couleuvre(ctx, r, 216, G - 8, 0.8, { path: [[-8, 8], [-2, -6], [8, -14], [20, -14]], mouth: true }); snake(ctx, r, 150, G - 76, 0.74, { path: [[-62, 10], [-20, 0], [24, 2], [52, -10], [40, -32], [14, -40], [22, -64], [50, -62]] }); K.line(ctx, r, [[232, 58], [240, 50], [248, 58], [240, 68], [240, 76]], 3, INK, 0.2); dot(ctx, r, 240, 86, 2.4); };
  S.charmeur = (ctx, r) => { paper(ctx, r); snake(ctx, r, 92, G - 26, 0.85, { path: [[0, 26], [-6, -10], [10, -34], [-10, -56], [-4, -82], [22, -88]] }); K.shape(ctx, r, [[58, G - 40], [128, G - 40], [118, G], [68, G]], YELLOW, 3.5); for (let i = 0; i < 5; i++) K.line(ctx, r, [[66 + i * 13, G - 36], [70 + i * 11, G - 4]], 2, INK, 0.3); limb(ctx, r, [[136, 76], [182, 96]], 3, CREAM); [[150, 82], [160, 86], [170, 91]].forEach(q => dot(ctx, r, q[0], q[1], 1.8)); if (!fam(ctx, 'couleuvre', 'repos', 14, 222, G, 0.7)) couleuvre(ctx, r, 224, G, 1.3, { path: [[-20, -4], [4, -6], [14, -20], [-2, -32], [10, -46], [-4, -58], [10, -70]], shut: true }); note(ctx, r, 180, 76, 1.0); note(ctx, r, 252, 62, 0.9, RED); note(ctx, r, 204, 50, 0.8); [[188, 150], [262, 146]].forEach(q => arc(ctx, r, q[0], q[1], 8, 12, -0.9, 0.9, 2.2, INK)); };

  // ---------- Les Atouts (8 décembre) : cartes sans classe, données par vote au Conseil. Toujours plusieurs bêtes : c'est la table entière qui joue. ----------
  // Chaque héros n'a jamais que ses membres à lui : pour un geste, on passe par ses options (armR, legR, wingR, path…), on n'ajoute rien à côté.
  const dashed = (ctx, r, pts, col, lw) => { ctx.save(); ctx.setLineDash([6, 7]); K.line(ctx, r, pts, lw || 2.5, col || INK, 0.2); ctx.restore(); };
  const ember = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { flame(ctx, r, 0, -4, 0.85); K.blob(ctx, r, 0, 3, 11, 10, RED, 3); K.blob(ctx, r, -2, 1, 4.5, 4, YELLOW, 0); });
  // La Taupe du Carole Hotel, en petit, tournée vers la droite : ronde, sombre, gilet rouge, museau rose, deux coutures à la place des yeux.
  // o.cane : [x, y] du bout de sa canne (repère de la Taupe, pieds en 0)
  function taupe(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.taupe(ctx, r, x, y, k, o);
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      [[-16, -3], [18, -3]].forEach(f => K.blob(ctx, r, f[0], f[1], 13, 6, FLESH, 3));
      K.blob(ctx, r, 0, -50, 40, 48, NIGHT, 4.5);
      K.shape(ctx, r, [[-22, -80], [24, -80], [30, -24], [2, -8], [-28, -24]], RED, 3.5);
      K.shape(ctx, r, [[-4, -80], [8, -80], [6, -12], [-2, -12]], CREAM, 2.5);
      [-64, -46, -28].forEach(yy => dot(ctx, r, 2, yy, 2.2, YELLOW));
      K.blob(ctx, r, 2, -106, 31, 28, NIGHT, 4.5);
      K.shape(ctx, r, [[18, -112], [50, -104], [54, -95], [20, -90]], FLESH, 3.5); dot(ctx, r, 54, -99, 3.6);
      [[-8, -114], [12, -117]].forEach(e => { K.line(ctx, r, [[e[0] - 7, e[1]], [e[0] + 7, e[1] - 1]], 2.4, CREAM, 0.1); [-4, 0, 4].forEach(d => K.line(ctx, r, [[e[0] + d, e[1] - 4], [e[0] + d, e[1] + 3]], 1.6, CREAM, 0.1)); });
      const c = o.cane || [70, 0], hx = 44, hy = -56;
      K.line(ctx, r, [[hx, hy], c], 5.5, INK, 0.2); K.line(ctx, r, [[hx, hy], c], 2.5, CREAM, 0.2);
      limb(ctx, r, [[22, -72], [hx, hy]], 9, NIGHT); K.blob(ctx, r, hx, hy, 7, 6, FLESH, 2.5);
    });
  }
  // La scène est jouée en plus grand (ZOOM) : ce qui se voit va de x 46 à 278 et de y 40 à 204.
  S.atout_braise = (ctx, r) => { paper(ctx, r); rat(ctx, r, 98, G, 0.68, { lean: -0.08, armR: -0.95, armL: 2.5, head: -0.15, step: 0.5 });
    dashed(ctx, r, [[124, 108], [142, 74], [162, 66], [178, 84]]); flip(ctx, 236, G, 0.68, () => toad(ctx, r, 0, 0, 1, { tongue: [74, -124], crown: -0.1 }));
    ember(ctx, r, 185, 90, 1.1); [[206, 66], [160, 104], [212, 106]].forEach(q => spark(ctx, r, q[0], q[1], 0.6, YELLOW)); };
  S.oeil_taupe = (ctx, r) => { paper(ctx, r); flip(ctx, 234, G, 0.66, () => rat(ctx, r, 0, 0, 1, { lean: -0.1, armR: -1.0, armL: 3.9, head: -0.2 }));
    [[150, 76, -0.35, RED], [171, 68, 0, BLUE], [192, 76, 0.35, RED]].forEach(q => card(ctx, r, q[0], q[1], q[2], 1.2, q[3]));
    taupe(ctx, r, 86, G, 0.8, { cane: [108, -98] }); [[136, 108], [204, 106]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 12]], 2.5, INK, 0.2)); sweat(ctx, r, 252, 78); };
  S.signal = (ctx, r) => { paper(ctx, r); angel(ctx, r, 238, 108, 0.62, { tilt: 0.14, halo: 0.3 }); omen(ctx, r, 238, 60, 0.72);
    snake(ctx, r, 66, G, 0.36, { path: [[-44, -6], [8, -8], [34, -28], [8, -50], [-16, -62], [-8, -88], [14, -102], [38, -112]] }); toad(ctx, r, 110, G, 0.36, { armR: -0.75 }); owl(ctx, r, 150, G, 0.36, { wingR: 0.3 }); rat(ctx, r, 192, G, 0.38, { armR: -0.8 });
    [[96, 122], [132, 130], [170, 112], [206, 122]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 10, q[1] - 8]], 2.5, RED, 0.2)); };
  S.atout_transfusion = (ctx, r) => { paper(ctx, r); rat(ctx, r, 96, G, 0.7, { lean: -0.16, head: 0.4, armR: 0.3, armL: 2.2 }); flip(ctx, 230, G, 0.7, () => toad(ctx, r, 0, 0, 1, { armR: -0.15 }));
    limb(ctx, r, [[117, 133], [136, 152], [164, 156], [183, 146]], 4, RED); [[146, 170], [160, 172]].forEach(q => drop(ctx, r, q[0], q[1], 0.45, RED));
    sweat(ctx, r, 62, 72); heart(ctx, r, 232, 64, 0.95, RED); arrowTo(ctx, r, 150, 124, 0, RED, 0.75); };
  S.bouc = (ctx, r) => { paper(ctx, r); snake(ctx, r, 70, G, 0.36, { path: [[-44, -6], [8, -8], [34, -28], [8, -50], [-16, -62], [-8, -88], [22, -98], [54, -96]] }); owl(ctx, r, 112, G, 0.38, { wingR: 0.3 }); rat(ctx, r, 162, G, 0.4, { armR: -0.1 });
    toad(ctx, r, 232, G, 0.62, {});
    at(ctx, 232, G, 0, 0.62, () => { [-1, 1].forEach(sd => K.shape(ctx, r, [[sd * 30, -98], [sd * 50, -122], [sd * 42, -152], [sd * 34, -126], [sd * 20, -104]], KR, 3.5)); });
    [[274, 62, 2.3], [278, 106, 2.8]].forEach(a => shaft(ctx, r, a[0], a[1], a[2])); sweat(ctx, r, 188, 92); };
  S.pot_commun = (ctx, r) => { paper(ctx, r);
    K.shape(ctx, r, halfArc(162, G, 114, 134).concat([[276, G], [48, G]]), BLUE, 4.5); K.shape(ctx, r, halfArc(162, G, 92, 104).concat([[254, G], [70, G]]), PAPER, 3.5);
    for (let i = 1; i < 8; i++) { const a = Math.PI + Math.PI * i / 8; K.line(ctx, r, [[162 + Math.cos(a) * 94, G + Math.sin(a) * 106], [162 + Math.cos(a) * 112, G + Math.sin(a) * 132]], 2.5, INK, 0.2); }
    rat(ctx, r, 102, G, 0.36, {}); toad(ctx, r, 146, G, 0.36, {}); owl(ctx, r, 186, G, 0.36, {}); snake(ctx, r, 226, G, 0.36, {});
    [[70, 44, 0.95], [254, 44, 2.2]].forEach(a => shaft(ctx, r, a[0], a[1], a[2])); bang(ctx, r, 98, 78, 0.3); bang(ctx, r, 226, 78, 0.3); };
  S.vases = (ctx, r) => { paper(ctx, r);
    const jar = (x, lvl) => { K.shape(ctx, r, [[x - 32, G - 2], [x - 36, 92], [x - 24, 80], [x + 24, 80], [x + 36, 92], [x + 32, G - 2]], PAPER, 4); K.shape(ctx, r, [[x - 30, G - 5], [x - 33, lvl], [x + 33, lvl], [x + 30, G - 5]], RED, 0); K.line(ctx, r, [[x - 29, 80], [x + 29, 80]], 5, INK, 0.2); K.line(ctx, r, [[x - 33, lvl], [x + 33, lvl]], 2, INK, 0.4); };
    limb(ctx, r, [[146, G - 16], [178, G - 16]], 7, RED); jar(116, 100); jar(208, 154);
    arrowTo(ctx, r, 162, 50, 0, RED, 0.85); arrowTo(ctx, r, 162, 68, Math.PI, BLUE, 0.85);
    rat(ctx, r, 62, G, 0.3, {}); flip(ctx, 262, G, 0.3, () => toad(ctx, r, 0, 0, 1, {})); [[116, 128], [128, 144], [104, 150]].forEach(q => K.blob(ctx, r, q[0], q[1], 3, 3, CREAM, 0)); };
  S.banquet = (ctx, r) => { paper(ctx, r); const B = G - 36;
    rat(ctx, r, 86, B, 0.42, {}); toad(ctx, r, 136, B, 0.44, {}); owl(ctx, r, 190, B, 0.42, {}); snake(ctx, r, 236, B, 0.4, {});
    // le gardien tombé sert de table : son corps couché, l'œil fermé, l'auréole par terre
    K.shape(ctx, r, [[52, G - 2], [50, G - 26], [70, G - 42], [262, G - 42], [276, G - 22], [272, G - 2]], CREAM, 4.5);
    at(ctx, 78, G - 22, 0, 1, () => { K.line(ctx, r, [[-15, -2], [-6, 5], [6, 5], [15, -2]], 3.5, INK, 0.3); [[-10, 8], [0, 10], [10, 8]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] * 1.3, q[1] + 6]], 2, INK, 0.2)); });
    K.line(ctx, r, K.ellipsePts(64, G + 10, 16, 5, 12).concat([[80, G + 10]]), 3.5, YELLOW, 0.2);
    K.shape(ctx, r, [[104, G - 48], [256, G - 48], [262, G - 32], [100, G - 32]], RED, 3.5); [118, 146, 174, 202, 230].forEach(xx => dot(ctx, r, xx, G - 29, 2.4, YELLOW));
    [[130, 0], [180, 1], [230, 0]].forEach((q, i) => { K.blob(ctx, r, q[0], G - 50, 19, 5, CREAM, 2.5); if (i === 1) orb(ctx, r, q[0], G - 62, 0.75); else card(ctx, r, q[0], G - 63, i ? 0.2 : -0.2, 0.72, i ? BLUE : RED); }); };
  S.coup_de_theatre = (ctx, r) => { paper(ctx, r);
    // le rideau se lève, les mains s'envolent : deux héros de chaque côté, les cartes en l'air au milieu, rien ne se touche
    const pts = [[20, 10], [304, 10], [304, 84]]; for (let i = 0; i < 9; i++) pts.push([286 - i * 31, i % 2 ? 86 : 102]); pts.push([20, 84]);
    K.shape(ctx, r, pts, RED, 4.5); for (let i = 1; i < 9; i++) K.line(ctx, r, [[20 + i * 31.5, 16], [20 + i * 31.5 + (i % 2 ? 3 : -3), 80]], 2, INK, 0.5);
    K.line(ctx, r, pts.slice(3, 13), 3, YELLOW, 0.2); K.line(ctx, r, [[18, 44], [306, 44]], 6, YELLOW, 0.2);
    rat(ctx, r, 70, G, 0.36, { armR: -0.9 }); toad(ctx, r, 106, G, 0.36, { armR: -0.75 });
    flip(ctx, 212, G, 0.36, () => owl(ctx, r, 0, 0, 1, { wingR: 0.7 })); flip(ctx, 260, G, 0.36, () => snake(ctx, r, 0, 0, 1, { path: SHORT }));
    [[136, 150, -0.5, RED], [146, 128, -0.25, BLUE], [160, 118, 0, RED], [174, 128, 0.25, BLUE], [184, 150, 0.5, RED]].forEach(q => card(ctx, r, q[0], q[1], q[2], 0.8, q[3])); };
  S.temps_mort = (ctx, r) => { paper(ctx, r); angel(ctx, r, 204, 88, 0.55, { tilt: -0.2 }); angel(ctx, r, 250, 132, 0.55, { tilt: 0.22, halo: 0.3 }); zig(ctx, r, 226, 50, 0.9); zig(ctx, r, 268, 92, 0.8);
    K.shape(ctx, r, [[100, 42], [152, 42], [152, 98], [100, 98]], KR, 4); K.blob(ctx, r, 126, 70, 21, 21, CREAM, 3); K.line(ctx, r, [[126, 70], [126, 55]], 2.5, INK, 0.1); K.line(ctx, r, [[126, 70], [136, 76]], 2.5, INK, 0.1); dot(ctx, r, 126, 70, 2.6);
    K.line(ctx, r, [[126, 98], [112, 131]], 3, INK, 0.1); arc(ctx, r, 126, 98, 40, 42, Math.PI * 0.3, Math.PI * 0.6, 2, INK, [5, 6]);
    rat(ctx, r, 78, G, 0.56, { armR: -0.42, armL: 2.6, head: -0.1 }); K.blob(ctx, r, 110, 136, 9, 9, YELLOW, 3); };
  S.tribut = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 94, G - 8, 40, 10, RED, 4); [[54, G - 8], [134, G - 8]].forEach(q => dot(ctx, r, q[0], q[1], 4, YELLOW));
    toad(ctx, r, 94, G - 14, 0.52, { armR: 0.05 }); K.shape(ctx, r, [[120, 144], [144, 144], [140, 156], [124, 156]], CREAM, 2.5);
    flip(ctx, 178, G, 0.33, () => rat(ctx, r, 0, 0, 1, { armR: -0.2, head: 0.25 })); flip(ctx, 214, G, 0.33, () => owl(ctx, r, 0, 0, 1, { shut: true })); flip(ctx, 265, G, 0.33, () => snake(ctx, r, 0, 0, 1, { path: SHORT }));
    [[132, 126], [156, 138], [196, 132], [238, 140]].forEach((q, i) => drop(ctx, r, q[0], q[1], i ? 0.5 : 0.7, RED)); };
  S.courte_paille = (ctx, r) => { paper(ctx, r, { noGround: true });
    [[142, 152, 124, 62], [156, 152, 148, 52], [171, 152, 176, 56], [186, 152, 204, 104]].forEach(q => { K.line(ctx, r, [[q[0], q[1]], [q[2], q[3]]], 7, INK, 0.2); K.line(ctx, r, [[q[0], q[1]], [q[2], q[3]]], 3.5, YELLOW, 0.2); });
    K.shape(ctx, r, [[120, 214], [120, 200], [202, 200], [202, 214]], NIGHT, 4);
    K.shape(ctx, r, [[126, 202], [124, 164], [130, 152], [196, 152], [202, 166], [200, 202]], FLESH, 4.5);
    [138, 155, 172, 189].forEach(xx => K.blob(ctx, r, xx, 154, 9.5, 8, FLESH, 3)); K.shape(ctx, r, [[122, 172], [150, 166], [172, 174], [168, 186], [146, 184], [124, 188]], FLESH, 3.5);
    at(ctx, 64, G, -0.2, 0.3, () => rat(ctx, r, 0, 0, 1, {})); at(ctx, 100, G, -0.1, 0.3, () => toad(ctx, r, 0, 0, 1, { mouth: true })); at(ctx, 222, G, 0.1, 0.28, () => owl(ctx, r, 0, 0, 1, {})); flip(ctx, 262, G, 0.28, () => snake(ctx, r, 0, 0, 1, { path: SHORT }));
    K.line(ctx, r, [[46, G], [116, G - 1]], 3, INK, 0.6); K.line(ctx, r, [[208, G], [278, G + 1]], 3, INK, 0.6); sweat(ctx, r, 74, 104); sweat(ctx, r, 236, 104); };
  S.unisson = (ctx, r) => { paper(ctx, r); bang(ctx, r, 164, 108, 1.45, YELLOW); angel(ctx, r, 164, 108, 0.7, { shut: true, halo: 0.5 });
    // quatre coups qui arrivent ensemble, un par coin : personne ne passe devant personne
    rat(ctx, r, 100, G, 0.44, { lean: 0.3, step: 1, armR: -0.1, hold: knife, armL: 2.4, mad: true });
    at(ctx, 84, 100, 0.55, 0.38, () => owl(ctx, r, 0, 0, 1, { peck: 0.4, wingL: 1.0, wingR: -0.3, mad: true }));
    flip(ctx, 226, G, 0.44, () => snake(ctx, r, 0, 0, 1, { mouth: true, mad: true, path: [[-44, -6], [8, -8], [34, -28], [8, -50], [-10, -70], [14, -92], [50, -104], [84, -100]] }));
    flip(ctx, 246, 106, 0.38, () => toad(ctx, r, 0, 0, 1, { tongue: [146, -58], mad: true, lean: 0.1 })); };
  // ---------- les deux attaques de départ sans image, et les cinq cartes OVNI (L'Enlèvement) ----------
  // Les cartes OVNI n'ont pas de classe : on y voit le membre robot seul, qui entre par le bord de l'image (jamais un héros avec un membre en plus).
  const GREYM = '#9aa3ad';
  const claw = (ctx, r) => K.shape(ctx, r, [[-2, -8], [10, -10], [20, -4], [10, -2], [10, 2], [20, 4], [10, 10], [-2, 8]], GREYM, 3);
  const rarm = (ctx, r, pts, hand) => { limb(ctx, r, pts, 9, GREYM); pts.slice(1, -1).forEach(q => K.blob(ctx, r, q[0], q[1], 5.5, 5.5, CREAM, 2.5)); const a = pts[pts.length - 2], b = pts[pts.length - 1]; at(ctx, b[0], b[1], Math.atan2(b[1] - a[1], b[0] - a[0]), 1, () => (hand || claw)(ctx, r)); dot(ctx, r, (pts[0][0] + pts[1][0]) / 2, (pts[0][1] + pts[1][1]) / 2, 2.6, RED); };
  const plume = (ctx, r, x, y, rot) => at(ctx, x, y, rot, 1, () => { K.shape(ctx, r, [[-10, 0], [0, -5], [10, 0], [0, 5]], RED, 2.5); K.line(ctx, r, [[-8, 0], [8, 0]], 1.5, INK, 0.1); });
  // Coup d'Aile : le hibou gifle un ange du bout de l'aile, sans même tourner la tête ; trois plumes volent.
  S.coup_d_aile = (ctx, r) => { paper(ctx, r); angel(ctx, r, 246, 116, 0.88, { tilt: 0.34, halo: 0.7, shut: true }); owl(ctx, r, 118, G, 0.82, { wingR: 1.5, wingL: 0.08 }); bang(ctx, r, 206, 118, 0.7, RED); plume(ctx, r, 186, 78, 0.6); plume(ctx, r, 222, 66, -0.5); plume(ctx, r, 232, 160, 1.0); };
  // Coup de Croc : le serpent, détendu comme un ressort, plante un seul croc au bas de la robe d'un ange.
  // Le Grand Feu : geyser (colonne de feu qui retombe en pluie) et chaudron (le serpent attend)
  S.geyser = (ctx, r) => { paper(ctx, r); angel(ctx, r, 236, 132, 0.8, { tilt: 0.2, halo: 0.5, shut: true });
    const jet = [[108, 78], [116, 60], [134, 51], [168, 50], [198, 58]];
    K.line(ctx, r, jet, 15, INK, 0.2); K.line(ctx, r, jet, 10, RED, 0.2); K.line(ctx, r, [[110, 76], [118, 62], [135, 54], [166, 53]], 3.5, YELLOW, 0.2);
    snake(ctx, r, 96, G, 0.8, { mouth: true, mad: true, path: [[-46, -6], [0, -8], [22, -24], [2, -42], [-14, -54], [-10, -70], [0, -92]] });
    [[196, 78, 0.8], [220, 68, 0.95], [248, 74, 0.8], [204, 100, 0.7], [266, 98, 0.7]].forEach(q => { drop(ctx, r, q[0], q[1], q[2], RED); dot(ctx, r, q[0], q[1] + 2 * q[2], 2.2 * q[2], YELLOW); });
    bang(ctx, r, 236, 110, 0.4, RED); };
  S.chaudron = (ctx, r) => { paper(ctx, r); at(ctx, -16, 0, 0, 1, () => {
    const back = [[206, 110], [196, 120], [150, 126], [100, 122]]; limb(ctx, r, back, 15, BLUE); [[201, 115], [190, 121]].forEach(q => dot(ctx, r, q[0], q[1], 3.2, YELLOW));
    K.blob(ctx, r, 150, 130, 44, 36, GREYM, 4);
    K.shape(ctx, r, [[100, 92], [200, 92], [196, 104], [104, 104]], GREYM, 4); K.line(ctx, r, [[110, 92], [190, 92]], 3.5, YELLOW, 0.2);
    K.shape(ctx, r, [[108, 90], [120, 74], [150, 66], [180, 74], [192, 90]], GREYM, 4); K.blob(ctx, r, 150, 62, 7, 6, INK, 0);
    K.line(ctx, r, [[124, 116], [120, 132], [126, 146]], 2.5, CREAM, 0.2);
    snake(ctx, r, 150, G, 1.0, { path: [[-52, -56], [-62, -34], [-50, -10], [-10, -4], [34, -4], [60, -12], [78, -12]] });
    [[92, 84], [206, 84], [226, 66]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 6, q[1] - 9], [q[0] - 2, q[1] - 18], [q[0] + 6, q[1] - 27]], 2.5, INK, 0.2)); }); };
  S.coup_de_croc = (ctx, r) => { paper(ctx, r); angel(ctx, r, 256, 108, 0.9, { tilt: 0.1, halo: 0.25 }); snake(ctx, r, 104, G, 0.95, { mouth: true, mad: true, path: [[-50, -6], [-26, -6], [-12, -26], [-30, -42], [-12, -58], [10, -42], [24, -24], [50, -16], [96, -18]] }); bang(ctx, r, 226, 160, 0.42, RED); };
  // Rayon Laser : le membre robot s'ouvre comme un parapluie ; un trait droit traverse toute l'image et tous les anges dessus.
  S.rayon_laser = (ctx, r) => { paper(ctx, r); angel(ctx, r, 178, 102, 0.72, { tilt: 0.22, halo: 0.5, shut: true }); angel(ctx, r, 256, 104, 0.72, { tilt: -0.18, halo: -0.4, shut: true });
    K.shape(ctx, r, [[104, 96], [304, 96], [304, 106], [104, 106]], RED, 2.5); K.line(ctx, r, [[108, 101], [300, 101]], 2.5, CREAM, 0.1);
    rarm(ctx, r, [[16, 160], [44, 114], [86, 101]], (c2, r2) => { [-2, -1, 0, 1, 2].forEach(i => K.line(c2, r2, [[0, 0], [17 * Math.cos(i * 0.5), 17 * Math.sin(i * 0.5)]], 2.5, INK, 0.1)); K.line(c2, r2, [-2, -1, 0, 1, 2].map(i => [19 * Math.cos(i * 0.5), 19 * Math.sin(i * 0.5)]), 4.5, GREYM, 0.2); });
    bang(ctx, r, 178, 101, 0.45, YELLOW); bang(ctx, r, 256, 101, 0.45, YELLOW); };
  // Rayon Tracteur : un ange flotte dans un cône de lumière, les ailes en désordre ; dessous, le membre robot tient le cône comme une lampe de poche.
  S.rayon_tracteur = (ctx, r) => { paper(ctx, r); ctx.save(); ctx.globalAlpha = 0.55; K.shape(ctx, r, [[96, 158], [136, 44], [264, 70]], YELLOW, 0); ctx.restore(); K.line(ctx, r, [[96, 158], [136, 44]], 2.5, INK, 0.2); K.line(ctx, r, [[96, 158], [264, 70]], 2.5, INK, 0.2);
    angel(ctx, r, 196, 100, 0.74, { tilt: 0.55, halo: 0.9, shut: true }); [[166, 146], [232, 136]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 12]], 2.2, INK, 0.2));
    rarm(ctx, r, [[16, 150], [52, 178], [84, 164]], (c2, r2) => K.shape(c2, r2, [[-4, -8], [14, -10], [20, -13], [20, 13], [14, 10], [-4, 8]], GREYM, 3)); };
  // La Sonde : une petite boule à antennes flotte derrière l'épaule d'un autre héros et regarde ses cartes ; il ne l'a pas vue.
  S.sonde = (ctx, r) => { paper(ctx, r); rat(ctx, r, 214, G, 0.78, { armR: -0.5, hold: (c2, r2) => { card(c2, r2, 8, -14, -0.5, 1, RED); card(c2, r2, 16, -4, -0.1, 1, BLUE); card(c2, r2, 20, 8, 0.3, 1, YELLOW); } });
    ctx.save(); ctx.setLineDash([5, 6]); K.line(ctx, r, [[120, 96], [232, 106]], 2.2, INK, 0.1); ctx.restore();
    K.line(ctx, r, [[92, 74], [82, 52]], 2.5, INK, 0.2); K.line(ctx, r, [[106, 72], [114, 50]], 2.5, INK, 0.2); dot(ctx, r, 82, 52, 3.5, RED); dot(ctx, r, 114, 50, 3.5, RED);
    K.blob(ctx, r, 98, 92, 20, 20, GREYM, 4); K.blob(ctx, r, 106, 94, 8.5, 8.5, CREAM, 2.5); dot(ctx, r, 108, 95, 3.4); [[76, 122], [98, 128], [120, 122]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 9]], 2.2, INK, 0.2)); };
  // Le Signal : le membre robot levé, d'où monte un rond de lumière verte ; sur l'ange en face, quatre marques s'allument d'un coup.
  S.signal_ovni = (ctx, r) => { paper(ctx, r); angel(ctx, r, 236, 116, 0.95, { tilt: 0.16, halo: 0.3 });
    [[200, 70, RED], [222, 56, YELLOW], [248, 56, BLUE], [270, 70, GREEN]].forEach(q => { K.blob(ctx, r, q[0], q[1], 8.5, 8.5, q[2], 3); [[-13, -9], [0, -15], [13, -9]].forEach(d => K.line(ctx, r, [[q[0] + d[0] * 0.8, q[1] + d[1] * 0.8], [q[0] + d[0] * 1.25, q[1] + d[1] * 1.25]], 2, INK, 0.1)); });
    rarm(ctx, r, [[20, 172], [58, 150], [74, 108]]);
    [[78, 84, 22, 1], [80, 62, 30, 0.6]].forEach(q => { ctx.save(); ctx.globalAlpha = q[3]; K.line(ctx, r, K.ellipsePts(q[0], q[1], q[2], q[2] * 0.34, 16).concat([[q[0] + q[2], q[1]]]), 5, GREEN, 0.2); ctx.restore(); }); };
  // Le Membre Neuf : le membre robot fait tout seul un geste qu'on ne lui a pas demandé ; l'ancien membre traîne par terre, plein de petites choses qui bougent.
  S.implant = (ctx, r) => { paper(ctx, r); rarm(ctx, r, [[18, 158], [70, 136], [104, 88]]);
    [[132, 70, 0.5], [142, 96, 0.9]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => K.line(ctx, r, [[-8, -8], [0, 0], [-8, 8]], 2.5, INK, 0.2)));
    K.line(ctx, r, [[166, 52], [172, 42], [184, 42], [188, 52], [178, 62], [178, 70]], 4, INK, 0.2); dot(ctx, r, 178, 80, 3);
    limb(ctx, r, [[196, 172], [226, 168], [256, 172]], 10, FLESH); K.blob(ctx, r, 262, 172, 7, 7, FLESH, 2.5); [[206, 168], [224, 172], [240, 166], [252, 174]].forEach(q => dot(ctx, r, q[0], q[1], 2.6, GREEN)); [[212, 150], [236, 146], [262, 152]].forEach(q => dot(ctx, r, q[0], q[1], 2.2, GREEN)); };
  S.a_toi = (ctx, r) => { paper(ctx, r); ctx.save(); ctx.globalAlpha = 0.4; K.shape(ctx, r, [[268, 30], [290, 30], [290, G + 4], [176, G + 4]], YELLOW, 0); ctx.restore();
    K.line(ctx, r, K.ellipsePts(232, G + 5, 52, 7, 14).concat([[284, G + 5]]), 2.5, YELLOW, 0.2);
    toad(ctx, r, 98, G, 0.6, { lean: 0.14, armR: -0.1 }); rat(ctx, r, 186, G, 0.64, { lean: 0.26, step: 0.9, armR: -1.1, armL: 4.1, head: -0.25 });
    orb(ctx, r, 132, 90, 0.8); orb(ctx, r, 164, 64, 0.9); dashed(ctx, r, [[118, 104], [146, 78], [176, 66]], INK, 2);
    K.line(ctx, r, [[252, 52], [250, 74]], 5, RED, 0.1); dot(ctx, r, 249, 86, 3.4, RED); };

  // ---------- Les cartes pont du 9 décembre (fil combat, ArcanaBridges.cs) : deux styles d'une même classe sur une carte ----------
  const coin = (ctx, r, x, y, k) => { K.blob(ctx, r, x, y, 7.5 * k, 7.5 * k, YELLOW, 2.5); K.line(ctx, r, [[x - 2 * k, y - 3.5 * k], [x - 2 * k, y + 3.5 * k]], 1.8, INK, 0.1); };
  const whiteFlame = (ctx, r, x, y, k) => K.shape(ctx, r, [[x - 9 * k, y], [x - 11 * k, y - 12 * k], [x - 4 * k, y - 8 * k], [x, y - 26 * k], [x + 6 * k, y - 10 * k], [x + 11 * k, y - 14 * k], [x + 9 * k, y]], CREAM, 3);
  // Carapace Tranchante : le crapaud roulé en boule fonce ; les arêtes de sa carapace laissent deux entailles sur l'ange.
  S.carapace_tranchante = (ctx, r) => { paper(ctx, r); angel(ctx, r, 250, 102, 0.85, { tilt: 0.22, halo: 0.45 });
    at(ctx, 130, G, 0.22, 0.95, () => { [[-50, -46, -2.5], [-34, -72, -2.0], [34, -72, -1.1], [50, -46, -0.6]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => tri(ctx, r, [0, -9], [24, 0], [0, 9], CREAM, 3))); });
    toad(ctx, r, 130, G, 0.95, { back: true, squash: 0.45, lean: 0.22 }); speed(ctx, r, 56, 112, 26, 4);
    slash(ctx, r, 226, 92, 34, -0.7); slash(ctx, r, 234, 112, 34, -0.7); };
  // Verrues Tranchantes : le crapaud tend le dos, ses verrues sont de petites lames ; la main de l'ange en revient griffée.
  S.verrues_tranchantes = (ctx, r) => { paper(ctx, r); toad(ctx, r, 118, G, 1.0, { back: true });
    [[86, 112, -2.1], [112, 100, -1.6], [142, 104, -1.1], [96, 136, -2.4], [128, 128, -1.5], [156, 132, -0.8]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => tri(ctx, r, [0, -5], [15, 0], [0, 5], CREAM, 2.5)));
    handPic(ctx, r, 250, 100, Math.PI + 0.12, 1); [[214, 84], [222, 100], [214, 116]].forEach(q => slash(ctx, r, q[0], q[1], 22, 0.2)); };
  // Rancune Forgée : une bosse sur le crâne, le crapaud tape sur l'enclume.
  S.rancune_forgee = (ctx, r) => { paper(ctx, r); toad(ctx, r, 104, G, 0.9, { mad: true, armR: -0.25, hold: hammer, crown: 0.35 });
    K.blob(ctx, r, 78, 64, 11, 10, RED, 3); spark(ctx, r, 58, 50, 0.6, YELLOW); spark(ctx, r, 96, 42, 0.5, YELLOW);
    anvil(ctx, r, 196, G, 1.15); bang(ctx, r, 192, 134, 0.5, YELLOW); [[226, 112, 0.7], [246, 128, 0.6], [236, 90, 0.6]].forEach(q => spark(ctx, r, q[0], q[1], q[2], RED)); };
  // Menue Monnaie : le rat jette des piécettes une à une ; elles restent collées au front de l'ange.
  S.menue_monnaie = (ctx, r) => { paper(ctx, r); angel(ctx, r, 246, 110, 0.95, { tilt: 0.08, shut: true });
    rat(ctx, r, 100, G, 0.92, { lean: 0.12, armR: -0.7, armL: 1.0, head: -0.1 });
    dashed(ctx, r, [[146, 96], [176, 74], [206, 78]], INK, 2); coin(ctx, r, 160, 84, 1); coin(ctx, r, 196, 74, 1);
    coin(ctx, r, 232, 84, 1.1); coin(ctx, r, 256, 80, 1.1); coin(ctx, r, 244, 68, 1.1); };
  // Ardoise : le rat tient une ardoise couverte de bâtons à la craie et en ajoute un.
  S.ardoise = (ctx, r) => { paper(ctx, r); angel(ctx, r, 256, 122, 0.6, { tilt: 0.2, shut: true, halo: 0.4 });
    rat(ctx, r, 96, G, 0.92, { lean: 0.06, armR: -0.2, hold: stick, armL: 0.9, head: 0.05 });
    at(ctx, 186, 112, -0.06, 1, () => { K.shape(ctx, r, [[-40, -34], [40, -34], [40, 34], [-40, 34]], YELLOW, 3.5); K.shape(ctx, r, [[-33, -27], [33, -27], [33, 27], [-33, 27]], NIGHT, 2.5);
      [-24, -16, -8, 0].forEach(x => K.line(ctx, r, [[x, -18], [x, -2]], 2.6, CREAM, 0.1)); K.line(ctx, r, [[-28, -4], [4, -16]], 2.6, CREAM, 0.1);
      [-24, -16, -8].forEach(x => K.line(ctx, r, [[x, 6], [x, 22]], 2.6, CREAM, 0.1)); }); };
  // Tour de Main : une carte passe d'une patte à l'autre et arrive en deux exemplaires.
  S.tour_de_main = (ctx, r) => { paper(ctx, r);
    rat(ctx, r, 160, G, 0.95, { armL: 3.75, armR: -0.6, head: -0.05, holdL: (c2, r2) => card(c2, r2, 14, 0, Math.PI / 2 + 0.2, 1, RED), hold: (c2, r2) => { card(c2, r2, 12, -8, Math.PI / 2 - 0.35, 1, RED); card(c2, r2, 18, 8, Math.PI / 2 + 0.25, 1, RED); } });
    dashed(ctx, r, [[116, 58], [160, 46], [206, 58]], INK, 2.2); arrowTo(ctx, r, 211, 62, 0.7, YELLOW, 0.55); };
  // Faux Billet : le rat glisse un billet sous la plume d'un ange ; le billet porte le portrait du rat.
  S.faux_billet = (ctx, r) => { paper(ctx, r); angel(ctx, r, 246, 98, 0.9, { shut: true, tilt: 0.06 });
    rat(ctx, r, 86, G, 0.86, { lean: 0.2, armR: 0.1, armL: 2.6, head: -0.05 });
    at(ctx, 168, 138, -0.1, 1, () => { K.shape(ctx, r, [[-36, -22], [36, -22], [36, 22], [-36, 22]], GREEN, 3.5); K.blob(ctx, r, 0, 0, 17, 16, CREAM, 2.5);
      K.shape(ctx, r, [[-9, -2], [-4, -9], [3, -8], [13, 1], [3, 6], [-7, 4]], FLESH, 2); K.blob(ctx, r, -6, -8, 4, 4, FLESH, 1.8); dot(ctx, r, 2, -3, 1.6); dot(ctx, r, 13, 1, 1.6);
      [[-28, -14], [28, -14], [-28, 14], [28, 14]].forEach(q => dot(ctx, r, q[0], q[1], 2.6, YELLOW)); }); };
  // Nuit Gardée : le hibou, moitié blanc moitié noir, monte la garde devant un allié endormi.
  S.nuit_gardee = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 74, 64, 15, 15, YELLOW, 3); K.blob(ctx, r, 81, 59, 12, 12, PAPER, 0);
    toad(ctx, r, 240, G, 0.5, { back: true, squash: 0.6 }); zig(ctx, r, 252, 112, 1); zig(ctx, r, 266, 94, 0.7);
    owl(ctx, K.rnd(5), 142, G, 0.98, { staff: true }); ctx.save(); ctx.beginPath(); ctx.rect(142, 0, 182, 224); ctx.clip(); owl(ctx, K.rnd(5), 142, G, 0.98, { dark: true, staff: true }); ctx.restore(); };
  // Ombre de l'Aveu : l'ombre du hibou se penche sur l'ange et lui parle à l'oreille ; l'ange baisse les yeux.
  S.ombre_de_l_aveu = (ctx, r) => { paper(ctx, r); angel(ctx, r, 240, 112, 0.9, { shut: true, tilt: 0.1 });
    ctx.save(); ctx.globalAlpha = 0.62; owl(ctx, r, 112, G, 1.04, { lean: 0.3, peck: 0.3, dark: true, wingR: 0.5 }); ctx.restore();
    aveu(ctx, r, 196, 62, 1.1); };
  // Mèche Noire : le hibou noir allume un cierge à une mèche noire ; la flamme est blanche.
  S.meche_noire = (ctx, r) => { paper(ctx, r); owl(ctx, r, 108, G, 0.9, { dark: true, wingR: 1.25 });
    cierge(ctx, r, 214, G, 60, CREAM, 0); whiteFlame(ctx, r, 214, G - 62, 1.25);
    K.line(ctx, r, [[150, 104], [176, 96], [206, 112]], 4.5, INK, 0.4); dot(ctx, r, 208, 113, 3.4, RED);
    [[244, 84], [252, 104]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 14, q[1] - 3]], 2.5, INK, 0.4)); };
  // Cire de Confession : la cire d'un cierge rouge coule sur un registre ; chaque goutte tombe sur un nom.
  S.cire_de_confession = (ctx, r) => { paper(ctx, r); owl(ctx, r, 104, G, 0.9, { wingR: 1.3, peck: 0.2 });
    at(ctx, 166, 100, 1.05, 1, () => cierge(ctx, r, 0, 0, 44, RED, 0.6));
    at(ctx, 222, 164, -0.06, 1, () => { K.shape(ctx, r, [[-44, -20], [44, -20], [44, 20], [-44, 20]], CREAM, 3.5); K.line(ctx, r, [[0, -20], [0, 20]], 2, INK, 0.1);
      [-10, 0, 10].forEach(y => { K.line(ctx, r, [[-36, y], [-8, y]], 1.8, INK, 0.2); K.line(ctx, r, [[8, y], [36, y]], 1.8, INK, 0.2); }); dot(ctx, r, -22, -10, 4.5, RED); dot(ctx, r, 20, 0, 4.5, RED); });
    drop(ctx, r, 208, 112, 0.6, RED); drop(ctx, r, 216, 132, 0.5, RED); };
  // Pénitence Partagée : le hibou écoute un ange à genoux, une aile posée sur l'épaule d'un allié blessé.
  S.penitence_partagee = (ctx, r) => { paper(ctx, r); angel(ctx, r, 244, 128, 0.72, { shut: true, tilt: 0.22, halo: 0.3 });
    owl(ctx, r, 160, G, 0.95, { wingL: 1.0, shut: true }); aveu(ctx, r, 218, 70, 0.9);
    rat(ctx, r, 84, G, 0.55, { armR: 1.2 }); at(ctx, 80, 122, -0.35, 1, () => K.shape(ctx, r, [[-13, -3.5], [13, -3.5], [13, 3.5], [-13, 3.5]], CREAM, 2)); };
  // Cierge Offert : le hibou tend un cierge allumé à un allié, flamme en avant, comme on passe un relais.
  S.cierge_offert = (ctx, r) => { paper(ctx, r); flip(ctx, 244, G, 0.62, () => toad(ctx, r, 0, 0, 1, { armR: -0.35 }));
    owl(ctx, r, 100, G, 0.92, { wingR: 1.35, lean: 0.08 });
    at(ctx, 148, 106, 1.25, 1, () => cierge(ctx, r, 0, 0, 40, CREAM, 0.7)); speed(ctx, r, 142, 132, 12, 2); };
  // Sang Brûlant : le serpent crache une goutte de son sang ; elle prend feu avant de toucher l'ange.
  S.sang_brulant = (ctx, r) => { paper(ctx, r); angel(ctx, r, 254, 108, 0.85, { tilt: 0.15, halo: 0.3 });
    snake(ctx, r, 92, G, 0.95, { mouth: true, mad: true }); drop(ctx, r, 150, 84, 0.75, RED); K.line(ctx, r, [[134, 80], [142, 82]], 2.5, INK, 0.2);
    flame(ctx, r, 202, 104, 1.0); drop(ctx, r, 202, 96, 0.6, RED); dashed(ctx, r, [[160, 86], [186, 90]], INK, 2); };
  // Venin de Nichée : une petite couleuvre mord la cheville de l'ange ; la morsure fume.
  S.venin_de_nichee = (ctx, r) => { paper(ctx, r); angel(ctx, r, 236, 94, 0.95, { tilt: 0.05 });
    at(ctx, 70, G, 0, 0.62, () => snake(ctx, r, 0, 0, 1, { path: SHORT }));
    if (!fam(ctx, 'couleuvre', 'mord', 5, 170, G, 0.62)) { couleuvre(ctx, r, 172, G, 1.35, { path: [[-34, -4], [-10, -6], [4, -14], [16, -22], [30, -25]], mouth: true, mad: true }); bang(ctx, r, 224, 150, 0.3, RED); }
    puff(ctx, r, 212, 104, 0.42, CREAM); };
  // Mue Sanglante : le serpent arrache sa vieille peau d'un coup ; elle est tachée de rouge.
  S.mue_sanglante = (ctx, r) => { paper(ctx, r); snake(ctx, r, 98, G, 0.9, { ghost: true });
    [[62, 172], [104, 168], [112, 146], [84, 126], [78, 104], [98, 84]].forEach((q, i) => K.blob(ctx, r, q[0], q[1], 5 + (i % 2) * 2, 4 + (i % 3), RED, 0));
    snake(ctx, r, 214, G, 0.9, { mad: true, path: [[-60, -6], [-4, -8], [24, -26], [2, -48], [-22, -60], [-20, -86], [6, -104], [36, -100]] });
    speed(ctx, r, 168, 84, 16, 3); drop(ctx, r, 150, 150, 0.55, RED); drop(ctx, r, 162, 166, 0.45, RED); };
  // Sang pour Feu : quelques gouttes de sang dans le foyer de l'alambic ; les flammes doublent.
  S.sang_pour_feu = (ctx, r) => { paper(ctx, r);
    snake(ctx, r, 86, G, 0.9, { path: [[-44, -6], [0, -8], [22, -30], [0, -56], [-8, -84], [14, -102], [42, -100], [66, -88]] });
    flame(ctx, r, 184, G + 4, 1.5); flame(ctx, r, 222, G + 4, 1.9); flame(ctx, r, 256, G + 4, 1.4);
    cauldron(ctx, r, 222, G - 44, 0.95, GREEN); drop(ctx, r, 160, 122, 0.6, RED); drop(ctx, r, 166, 146, 0.5, RED); };
  // Gaver : le serpent verse une louche fumante dans la gueule de son familier, qui gonfle.
  S.gaver = (ctx, r) => { paper(ctx, r);
    snake(ctx, r, 88, G, 0.92, { path: [[-44, -6], [0, -8], [22, -30], [0, -56], [-8, -84], [14, -102], [44, -100]] });
    K.line(ctx, r, [[136, 86], [186, 96]], 4, INK, 0.2); K.shape(ctx, r, [[182, 90], [206, 92], [202, 108], [186, 106]], NIGHT, 3); puff(ctx, r, 198, 70, 0.4, CREAM);
    drop(ctx, r, 204, 120, 0.55, GREEN);
    K.blob(ctx, r, 226, 158, 30, 22, GREEN, 4); limb(ctx, r, [[262, 174], [276, 166]], 8, GREEN);
    at(ctx, 210, 140, -0.95, 1.35, () => famHead(ctx, r, { mouth: true, mad: true })); };


  // =====================================================================================================================
  // Les deux héros à débloquer (9 décembre) : le Poisson (dans son bocal à pattes) et le Chien.
  // =====================================================================================================================
  const WATER = '#c3d4e2', GLASS = '#f6efdc';
  const bub = (ctx, r, x, y, rad, col) => { K.blob(ctx, r, x, y, rad, rad, col || GLASS, rad < 9 ? 1.8 : 3); if (rad >= 9) K.line(ctx, r, [[x - rad * 0.5, y - rad * 0.1], [x - rad * 0.15, y - rad * 0.5]], 2, INK, 0.2); };
  // Le poisson seul, museau à droite. o : mad, mouth (bouche en rond), noHat
  function fishBody(ctx, r, x, y, k, rot, o) {
    if (CAT.on) return CAT.fishBody(ctx, r, x, y, k, rot, o);
    o = o || {};
    at(ctx, x, y, rot || 0, k, () => {
      tri(ctx, r, [-20, 0], [-38, -13], [-35, 13], YELLOW, 3);
      tri(ctx, r, [-6, -11], [1, -23], [11, -12], YELLOW, 3);
      K.shape(ctx, r, [[-23, 0], [-8, -13], [12, -14], [27, 0], [12, 13], [-8, 12]], RED, 3.5);
      tri(ctx, r, [5, 3], [-7, 9], [6, 12], BLUE, 2.5);
      K.blob(ctx, r, 13, -3, 5.5, 5.5, o.mad ? YELLOW : CREAM, 2.2); dot(ctx, r, 14, -3, 2.2);
      dot(ctx, r, 26, 1, o.mouth ? 4.2 : 2.2);
      if (!o.noHat) { tri(ctx, r, [2, -13], [9, -35], [16, -12], BLUE, 3); dot(ctx, r, 9, -36, 3, YELLOW); }
    });
  }
  // Le Poisson dans son bocal à pattes. o : lean, step, out (le poisson n'est pas dedans), fish (options du poisson), tilt (penche du poisson), empty
  function fishH(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.fishH(ctx, r, x, y, k, o);
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      const st = o.step || 0;
      limb(ctx, r, [[-12, -20], [-13 - 10 * st, -3]], 6, RED); limb(ctx, r, [[12, -20], [13 + 12 * st, -3]], 6, BLUE);
      K.blob(ctx, r, 0, -52, 37, 35, GLASS, 4);
      K.shape(ctx, r, [[-18, -74], [0, -71], [18, -74]].concat(K.ellipsePts(0, -52, 33.5, 31.5, 18, -0.72, Math.PI + 0.72)), WATER, 2.2);
      if (!o.out) fishBody(ctx, r, -1, -48, 0.8, o.tilt || 0, o.fish);
      K.blob(ctx, r, 0, -86, 21, 5, CREAM, 3);
      K.line(ctx, r, [[-27, -62], [-30, -50], [-27, -38]], 2.2, CREAM, 0.3);
    });
  }
  // Le Chien, de profil, museau à droite. o : lean, head, mouth (gueule ouverte), mad, tail (angle), noHat, hold (dans la gueule), step
  function dogH(ctx, r, x, y, k, o) {
    if (CAT.on) return CAT.dogH(ctx, r, x, y, k, o);
    o = o || {};
    at(ctx, x, y, o.lean || 0, k, () => {
      const st = o.step || 0, ta = o.tail === undefined ? -1.0 : o.tail;
      limb(ctx, r, [[-30, -44], [-30 + Math.cos(ta) * 0 - 12, -52], [-30 - 12 + Math.cos(ta) * 14, -52 + Math.sin(ta) * 22]], 4.5, FLESH);
      limb(ctx, r, [[-22, -30], [-24 - 12 * st, -3]], 7, FLESH); if (o.paw) limb(ctx, r, [[20, -34]].concat(o.paw), 7, FLESH); else limb(ctx, r, [[18, -30], [20 + 14 * st, -3]], 7, FLESH);
      K.shape(ctx, r, [[-33, -52], [24, -55], [30, -28], [-31, -25]], FLESH, 4);
      K.blob(ctx, r, -4, -34, 15, 7, CREAM, 0);
      K.shape(ctx, r, [[15, -60], [29, -57], [31, -44], [17, -43]], RED, 3); [[20, -40], [27, -41]].forEach(q => tri(ctx, r, [q[0] - 3, q[1]], [q[0], q[1] + 7], [q[0] + 3, q[1]], YELLOW, 1.8));
      at(ctx, 30, -70, o.head || 0, 1, () => {
        if (o.mouth) { K.shape(ctx, r, [[6, 8], [34, 8], [28, 24], [10, 18]], INK, 3); K.blob(ctx, r, 22, 17, 6, 4, RED, 0); }
        K.shape(ctx, r, [[-13, -15], [12, -16], [36, -5], [37, 8], [8, 11], [-13, 8]], FLESH, 4);
        if (o.mouth) [[14, 10], [22, 9], [30, 8]].forEach(q => tri(ctx, r, [q[0] - 3.5, q[1]], [q[0], q[1] + 8], [q[0] + 3.5, q[1]], CREAM, 1.8));
        else K.line(ctx, r, [[14, 6], [26, 8], [35, 5]], 2.2, INK, 0.2);
        K.shape(ctx, r, [[-11, -13], [-23, -4], [-19, 17], [-6, 10]], BLUE, 3.5);
        K.blob(ctx, r, 7, -4, 6, 6, o.mad ? RED : YELLOW, 2.2); dot(ctx, r, 8, -4, 2.4);
        dot(ctx, r, 36, -3, 4.2);
        if (!o.noHat) { // casquette à hélice
          K.shape(ctx, r, [[10, -17], [26, -15], [24, -10], [10, -12]], BLUE, 2.5);
          K.shape(ctx, r, [[-13, -15], [-10, -25], [-1, -30], [8, -26], [12, -16]], RED, 3);
          K.shape(ctx, r, [[-5, -16], [-3, -28], [2, -29], [4, -16]], YELLOW, 2);
          K.line(ctx, r, [[0, -30], [0, -37]], 2.5, INK, 0.1);
          K.blob(ctx, r, -8, -38, 8, 3, YELLOW, 2.5); K.blob(ctx, r, 8, -38, 8, 3, RED, 2.5); dot(ctx, r, 0, -38, 2.2);
        }
        if (o.hold) at(ctx, 34, 10, 0, 1, () => o.hold(ctx, r));
      });
    });
  }
  const bone = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot || 0, k || 1, () => { [[-13, -4], [-13, 4], [13, -4], [13, 4]].forEach(q => K.blob(ctx, r, q[0], q[1], 5, 5, CREAM, 1.6)); K.shape(ctx, r, [[-13, -3.5], [13, -3.5], [13, 3.5], [-13, 3.5]], CREAM, 1.6); K.shape(ctx, r, [[-14, -2.2], [14, -2.2], [14, 2.2], [-14, 2.2]], CREAM, 0); });
  const fangs = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-18, -8], [18, -8], [14, 2], [-14, 2]], RED, 3); [-12, -4, 4, 12].forEach(xx => tri(ctx, r, [xx - 4, 2], [xx, 14], [xx + 4, 2], CREAM, 2)); });
  const hook = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => K.line(ctx, r, [[0, -16], [0, 4], [-4, 10], [-10, 8], [-11, 1]], 3, INK, 0.2));
  const wavy = (ctx, r, x0, x1, y, amp, col, lw) => { const pts = []; for (let x = x0; x <= x1; x += 12) pts.push([x, y + ((Math.round((x - x0) / 12)) % 2 ? -amp : amp)]); K.line(ctx, r, pts, lw || 3, col || BLUE, 0.4); };
  const ally = (ctx, r, who, x, y, k, o) => at(ctx, x, y, 0, k, () => (who === 'rat' ? rat : who === 'toad' ? toad : who === 'owl' ? owl : snake)(ctx, r, 0, 0, 1, o || {}));
  const tooth = (ctx, r, x, y, k) => tri(ctx, r, [x - 5 * k, y - 8 * k], [x + 5 * k, y - 8 * k], [x, y + 9 * k], CREAM, 2.5);
  const pawprint = (ctx, r, x, y, k) => { K.blob(ctx, r, x, y, 5 * k, 4 * k, INK, 0); [[-6, -6], [0, -9], [6, -6]].forEach(q => dot(ctx, r, x + q[0] * k, y + q[1] * k, 2.2 * k)); };

  // ---------- LE POISSON ----------
  S.nageoire = (ctx, r) => { paper(ctx, r); angel(ctx, r, 258, 104, 0.9, { tilt: 0.2, halo: 0.4 }); fishH(ctx, r, 84, G, 1.0, { out: true }); fishBody(ctx, r, 176, 84, 1.3, 2.6, { mad: true }); bang(ctx, r, 226, 92, 0.8, RED); bub(ctx, r, 268, 44, 9); [[112, 44], [130, 56], [96, 54]].forEach(q => drop(ctx, r, q[0], q[1], 0.5, WATER)); };
  S.plongeon = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 150, G, 1.25, { out: true }); at(ctx, 148, 106, 1.45, 1, () => { tri(ctx, r, [-20, 0], [-38, -13], [-35, 13], YELLOW, 3); }); [[122, 52], [176, 48], [150, 36]].forEach(q => drop(ctx, r, q[0], q[1], 0.6, WATER)); at(ctx, 262, 70, 2.9, 1, () => { K.line(ctx, r, [[0, 0], [34, 0]], 3, INK, 0.2); tri(ctx, r, [34, -5], [46, 0], [34, 5], CREAM, 2.5); }); };
  S.bulle = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 108, 0.85, { tilt: 0.05 }); fishH(ctx, r, 84, G, 1.0, { fish: { mouth: true }, tilt: -0.2 }); bub(ctx, r, 178, 84, 30); K.shape(ctx, r, [[166, 80], [178, 72], [192, 78], [190, 94], [170, 96]], RED, 2.5); K.line(ctx, r, [[174, 80], [174, 94]], 1.8, INK, 0.2); K.line(ctx, r, [[182, 79], [182, 95]], 1.8, INK, 0.2); bub(ctx, r, 128, 70, 6); };
  S.bulle_d_air = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 72, G, 0.95, { fish: { mouth: true }, tilt: -0.25 }); bub(ctx, r, 216, 108, 62); ally(ctx, r, 'rat', 214, G - 22, 0.66, { armR: -1.0, armL: 4.1, head: -0.2 }); bub(ctx, r, 122, 76, 7); bub(ctx, r, 140, 60, 5); };
  S.ricochet = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 100, 0.85, { tilt: 0.2, shut: true }); fishH(ctx, r, 58, G, 0.8, {}); [[110, G - 2], [160, G - 2]].forEach(q => arc(ctx, r, q[0] + 22, q[1], 24, 30, Math.PI, Math.PI * 2, 2.5, INK, [6, 6])); K.blob(ctx, r, 228, 92, 9, 6, NIGHT, 2.5); bang(ctx, r, 236, 84, 0.5, YELLOW); bub(ctx, r, 198, 120, 11); wavy(ctx, r, 100, 210, G + 2, 3, BLUE, 2.5); };
  S.eclater = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 150, G, 1.05, { fish: { mad: true } }); [[60, 70], [240, 62], [84, 132], [250, 130], [150, 40]].forEach((q, i) => { bang(ctx, r, q[0], q[1], 0.62, i % 2 ? YELLOW : RED); }); K.line(ctx, r, [[178, 92], [222, 76]], 2.5, INK, 0.1); dot(ctx, r, 178, 92, 3); };
  S.ecume = (ctx, r) => { paper(ctx, r); [[212, 96, -0.1], [264, 84, 0.12]].forEach(a => angel(ctx, r, a[0], a[1], 0.62, { tilt: a[2] })); K.shape(ctx, r, [[26, 150], [70, 128], [120, 146], [170, 126], [226, 146], [270, 130], [300, 148], [300, 210], [26, 210]], CREAM, 3.5); [[60, 160, 9], [110, 170, 7], [160, 158, 10], [214, 172, 8], [262, 160, 9], [90, 190, 6], [200, 194, 7]].forEach(q => bub(ctx, r, q[0], q[1], q[2])); fishBody(ctx, r, 96, 116, 1.25, -0.25, { mad: true }); };
  S.chapelet = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 70, G, 0.95, { fish: { mouth: true }, tilt: -0.2 }); bub(ctx, r, 128, 92, 9); bub(ctx, r, 166, 82, 16); bub(ctx, r, 222, 74, 26); };
  S.gros_poumons = (ctx, r) => { paper(ctx, r, { noGround: true }); at(ctx, 162, 112, 0, 1, () => { tri(ctx, r, [-58, 0], [-86, -20], [-82, 20], YELLOW, 3.5); tri(ctx, r, [-12, -56], [4, -78], [22, -56], YELLOW, 3.5); K.blob(ctx, r, 0, 0, 62, 58, RED, 4.5); K.blob(ctx, r, 26, -16, 9, 9, CREAM, 2.5); dot(ctx, r, 28, -16, 3.4); K.blob(ctx, r, 58, 8, 7, 7, INK, 0); [[-20, -10], [-4, -14], [-24, 14]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 8, q[1] + 10], [q[0], q[1] + 20]], 2.2, INK, 0.2)); tri(ctx, r, [-4, -56], [6, -86], [18, -56], BLUE, 3); dot(ctx, r, 6, -88, 3.4, YELLOW); }); spark(ctx, r, 248, 60, 1); spark(ctx, r, 60, 150, 0.8); };
  S.bulle_geante = (ctx, r) => { paper(ctx, r); bub(ctx, r, 196, 100, 96); [[160, 96, -0.2], [214, 78, 0.1], [236, 130, 0.25]].forEach(a => angel(ctx, r, a[0], a[1], 0.5, { tilt: a[2], noHalo: true })); fishH(ctx, r, 56, G, 0.62, { fish: { mouth: true }, tilt: -0.3 }); };
  S.maree_montante = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[20, 130], [300, 126], [300, 214], [20, 214]], WATER, 3); wavy(ctx, r, 30, 296, 128, 4, BLUE, 3); wavy(ctx, r, 40, 290, 160, 3, BLUE, 2); fishBody(ctx, r, 150, 122, 1.3, -1.57, {}); bub(ctx, r, 150, 64, 8); bub(ctx, r, 166, 42, 11); arrowTo(ctx, r, 252, 104, -1.57, BLUE, 0.9); arrowTo(ctx, r, 70, 104, -1.57, BLUE, 0.9); };
  S.l_etoile = (ctx, r) => { paper(ctx, r); const st = (x, y, k) => { const pts = []; for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2 + 0.2, d = (i % 2 ? 10 : 24) * k; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } K.shape(ctx, r, pts, YELLOW, 3); dot(ctx, r, x, y, 4 * k, RED); }; st(162, 52, 1.2); st(70, 60, 0.4); st(256, 66, 0.4); fishH(ctx, r, 162, G, 0.9, {}); [[-1, 96], [1, 228]].forEach(q => { K.shape(ctx, r, [[q[1] - 12, 118], [q[1] + 12, 118], [q[1] + 8, 142], [q[1] - 8, 142]], RED, 3); bub(ctx, r, q[1] + q[0] * 10, 160, 8); bub(ctx, r, q[1] + q[0] * 22, 162, 8); }); };
  S.glissade = (ctx, r) => { paper(ctx, r); angel(ctx, r, 212, 92, 0.95, { tilt: -0.1 }); limb(ctx, r, [[236, 110], [268, 150]], 7, FLESH); bang(ctx, r, 272, 158, 0.45, YELLOW); fishBody(ctx, r, 120, G - 12, 1.25, 0.05, {}); speed(ctx, r, 70, G - 22, 30, 3); wavy(ctx, r, 60, 200, G + 3, 2, BLUE, 2.5); };
  S.entre_deux_eaux = (ctx, r) => { paper(ctx, r, { noGround: true }); bub(ctx, r, 162, 112, 84); K.shape(ctx, r, [[92, 78], [162, 84], [232, 78]].concat(K.ellipsePts(162, 112, 80, 80, 18, -0.42, Math.PI + 0.42)), WATER, 2.5); fishBody(ctx, r, 160, 122, 1.3, 0, {}); [[40, 76, 0], [40, 168, 0]].forEach(q => at(ctx, q[0], q[1], 0, 1, () => { K.line(ctx, r, [[0, 0], [30, 0]], 3, INK, 0.2); tri(ctx, r, [30, -5], [42, 0], [30, 5], CREAM, 2.5); })); };
  S.queue_de_poisson = (ctx, r) => { paper(ctx, r); angel(ctx, r, 244, 104, 0.9, { tilt: 0.25, shut: true }); fishBody(ctx, r, 166, 92, 1.35, 2.5, { mad: true }); bang(ctx, r, 212, 84, 0.7, RED); ally(ctx, r, 'toad', 62, G, 0.42, {}); ally(ctx, r, 'rat', 106, G, 0.42, { armR: 1.2 }); };
  S.savonnette = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 70, G, 0.9, {}); ally(ctx, r, 'owl', 190, G, 0.8, { shut: true }); K.shape(ctx, r, [[112, 92], [140, 88], [144, 104], [116, 108]], CREAM, 3); [[150, 70, 6], [212, 46, 8], [236, 80, 5], [158, 132, 5]].forEach(q => bub(ctx, r, q[0], q[1], q[2])); spark(ctx, r, 232, 110, 0.9); spark(ctx, r, 160, 56, 0.7); limb(ctx, r, [[290, 60], [252, 88]], 7, FLESH); arc(ctx, r, 262, 112, 16, 20, -1.2, 0.6, 2.5, INK, [6, 6]); };
  S.anguille = (ctx, r) => { paper(ctx, r); angel(ctx, r, 196, 98, 0.9, { tilt: -0.05 }); limb(ctx, r, [[60, G - 10], [110, G - 26], [150, G - 6], [206, G - 16], [250, G - 44], [244, 112]], 11, RED); at(ctx, 244, 108, -1.9, 1, () => { K.shape(ctx, r, [[-8, -10], [10, -11], [24, 0], [10, 10], [-8, 9]], RED, 3.5); K.blob(ctx, r, 8, -3, 4.5, 4.5, YELLOW, 2); dot(ctx, r, 9, -3, 1.8); }); tri(ctx, r, [62, G - 10], [38, G - 24], [40, G + 2], YELLOW, 3); bang(ctx, r, 232, 86, 0.5, RED); };
  S.peau_visqueuse = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[300, 150], [210, 134], [176, 150], [170, 176], [204, 190], [300, 196]], FLESH, 4); [[196, 150], [190, 164], [196, 178]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 30, q[1] + 2]], 2.2, INK, 0.2)); bub(ctx, r, 196, 162, 13); fishBody(ctx, r, 120, 78, 1.3, -0.75, {}); speed(ctx, r, 150, 118, 18, 3, -0.75); [[86, 132], [106, 150]].forEach(q => drop(ctx, r, q[0], q[1], 0.5, WATER)); };
  S.banc_de_poissons = (ctx, r) => { paper(ctx, r, { noGround: true }); wavy(ctx, r, 30, 296, 44, 3, BLUE, 2.5); wavy(ctx, r, 30, 296, 186, 3, BLUE, 2.5); fishBody(ctx, r, 196, 82, 1.1, 0, {}); [[110, 66, GREEN], [96, 122, FLESH], [182, 144, BLUE]].forEach(q => at(ctx, q[0], q[1], 0, 1, () => { tri(ctx, r, [-20, 0], [-36, -12], [-34, 12], YELLOW, 3); K.shape(ctx, r, [[-23, 0], [-8, -13], [12, -14], [27, 0], [12, 13], [-8, 12]], q[2], 3.5); K.blob(ctx, r, 13, -3, 5, 5, CREAM, 2); dot(ctx, r, 14, -3, 2); })); at(ctx, 292, 110, 3.14, 1, () => { K.line(ctx, r, [[0, 0], [30, 0]], 3, INK, 0.2); tri(ctx, r, [30, -5], [42, 0], [30, 5], CREAM, 2.5); }); };
  S.insaisissable = (ctx, r) => { paper(ctx, r, { noGround: true }); [[40, 40, 0.7], [284, 44, 2.4], [36, 176, -0.6], [288, 180, -2.5], [162, 24, 1.57]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => { limb(ctx, r, [[0, 0], [44, 0]], 8, FLESH); [[-0.4], [0], [0.4]].forEach(a => K.line(ctx, r, [[44, 0], [44 + Math.cos(a[0]) * 14, Math.sin(a[0]) * 14]], 3, INK, 0.2)); })); fishBody(ctx, r, 162, 116, 1.4, -0.1, {}); arc(ctx, r, 162, 116, 62, 44, 0, Math.PI * 2, 2, INK, [6, 6]); };
  S.appat = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 110, G, 1.05, {}); K.line(ctx, r, [[214, 20], [214, 92]], 2, INK, 0.2); hook(ctx, r, 214, 108, 1.2); K.line(ctx, r, [[203, 116], [196, 126], [206, 134], [198, 144]], 4.5, FLESH, 0.3); K.line(ctx, r, [[203, 116], [196, 126], [206, 134], [198, 144]], 1.2, INK, 0.3); card(ctx, r, 256, 150, 0.2, 1, BLUE); };
  S.hamecon = (ctx, r) => { paper(ctx, r); angel(ctx, r, 262, 104, 0.85, { tilt: 0.15 }); fishH(ctx, r, 78, G, 0.95, { fish: { mad: true } }); K.line(ctx, r, [[98, 98], [140, 40]], 3.5, INK, 0.2); K.line(ctx, r, [[140, 40], [200, 66], [214, 104]], 1.8, INK, 0.5); hook(ctx, r, 214, 118, 1); card(ctx, r, 200, 140, -0.3, 1, RED); bang(ctx, r, 236, 112, 0.42, RED); };
  S.filet = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 84, G, 0.9, {}); K.shape(ctx, r, [[150, 60], [262, 60], [240, 170], [172, 170]], CREAM, 3.5); for (let i = 0; i < 4; i++) { K.line(ctx, r, [[158 + i * 26, 62], [176 + i * 16, 168]], 1.8, INK, 0.3); K.line(ctx, r, [[154 + i * 5, 82 + i * 24], [258 - i * 5, 82 + i * 24]], 1.8, INK, 0.3); } card(ctx, r, 196, 108, -0.2, 1, RED); card(ctx, r, 224, 132, 0.3, 1, BLUE); K.line(ctx, r, [[112, 96], [150, 60]], 3, INK, 0.3); };
  S.fond_de_l_eau = (ctx, r) => { paper(ctx, r, { night: true, noGround: true }); [[92, 190, -0.3], [128, 186, 0.2], [164, 192, -0.1], [200, 186, 0.35], [146, 172, 0.1], [182, 170, -0.25]].forEach((q, i) => card(ctx, r, q[0], q[1], q[2], 1, i % 2 ? BLUE : RED)); fishBody(ctx, r, 150, 136, 1.25, -1.2, { mad: true }); angel(ctx, r, 226, 52, 0.55, { tilt: 0.2 }); bub(ctx, r, 96, 96, 6); bub(ctx, r, 110, 60, 9); bang(ctx, r, 196, 76, 0.5, YELLOW); };
  S.poisson_volant = (ctx, r) => { paper(ctx, r); [[196, 142, -0.1], [258, 132, 0.12]].forEach(a => angel(ctx, r, a[0], a[1], 0.6, { tilt: a[2] })); at(ctx, 116, 84, 0.5, 1.3, () => { K.shape(ctx, r, [[-8, -10], [-34, -40], [10, -24], [14, -12]], CREAM, 3); }); fishBody(ctx, r, 116, 84, 1.3, 0.5, { mad: true }); speed(ctx, r, 56, 40, 26, 3, 0.5); };
  S.belle_prise = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 84, G, 0.95, {}); K.line(ctx, r, [[104, 96], [150, 30]], 3.5, INK, 0.2); K.line(ctx, r, [[150, 30], [206, 46]], 1.8, INK, 0.3); card(ctx, r, 196, 98, -0.12, 2.6, RED); card(ctx, r, 252, 104, 0.14, 2.6, BLUE); spark(ctx, r, 226, 40, 1); };
  S.maree_basse = (ctx, r) => { paper(ctx, r); wavy(ctx, r, 200, 296, 150, 3, BLUE, 2.5); wavy(ctx, r, 214, 296, 164, 2, BLUE, 2); fishH(ctx, r, 96, G, 0.9, { step: 0.5, lean: 0.06 }); [[150, G - 8, 0.4], [190, G - 6, -0.3], [236, G - 2, 1.2]].forEach((q, i) => card(ctx, r, q[0], q[1], q[2], 0.9, i % 2 ? BLUE : RED)); };
  S.grand_bleu = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[20, 214], [20, 120], [60, 60], [120, 30], [184, 34], [214, 62], [196, 70], [170, 60], [150, 80], [160, 130], [200, 170], [300, 190], [300, 214]], BLUE, 4.5); K.line(ctx, r, [[70, 80], [56, 130], [70, 180]], 2.5, CREAM, 0.5); K.line(ctx, r, [[104, 70], [96, 130], [120, 184]], 2.5, CREAM, 0.5); fishBody(ctx, r, 244, 104, 0.7, 0.5, {}); [[236, 150, 0.2], [274, 158, -0.1]].forEach(a => angel(ctx, r, a[0], a[1], 0.42, { tilt: a[2] })); };
  S.peche_miraculeuse = (ctx, r) => { paper(ctx, r, { noGround: true }); wavy(ctx, r, 24, 300, 176, 4, BLUE, 3); K.shape(ctx, r, [[60, 150], [200, 158], [182, 190], [80, 186]], RED, 4); fishBody(ctx, r, 96, 136, 0.8, -0.3, {}); K.shape(ctx, r, [[150, 150], [170, 40], [290, 30], [300, 150]], CREAM, 3.5); for (let i = 0; i < 9; i++) card(ctx, r, 186 + (i % 3) * 36, 62 + Math.floor(i / 3) * 34, (i % 2 ? 0.25 : -0.2), 0.95, i % 2 ? BLUE : RED); };
  S.eau_trouble = (ctx, r) => { paper(ctx, r); puff(ctx, r, 120, 120, 2.2, '#b9ae96'); puff(ctx, r, 204, 132, 1.9, '#b9ae96'); puff(ctx, r, 160, 80, 1.6, '#b9ae96'); K.blob(ctx, r, 130, 118, 5.5, 5.5, CREAM, 2.2); dot(ctx, r, 131, 118, 2.2); [[224, 104], [244, 104]].forEach(q => { K.blob(ctx, r, q[0], q[1], 6, 6, YELLOW, 2.2); dot(ctx, r, q[0] + 1, q[1], 2.4); }); spark(ctx, r, 262, 70, 0.8); };
  S.lacher_les_eaux = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 60, G, 0.8, { fish: { mad: true } }); K.shape(ctx, r, [[104, 60], [124, 60], [124, G], [104, G]], NIGHT, 3.5); K.shape(ctx, r, [[124, 120], [300, 150], [300, 206], [124, G]], WATER, 3); wavy(ctx, r, 130, 296, 150, 4, BLUE, 2.5); shieldPic(ctx, r, 200, 150, 0.9, BLUE); shieldPic(ctx, r, 258, 170, 0.8, RED); };
  S.le_bocal = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[40, 180], [284, 180], [284, 214], [40, 214]], FLESH, 4); bub(ctx, r, 162, 104, 78); K.shape(ctx, r, [[98, 70], [162, 76], [226, 70]].concat(K.ellipsePts(162, 104, 74, 74, 18, -0.46, Math.PI + 0.46)), WATER, 2.5); fishBody(ctx, r, 190, 96, 0.8, 0.2, {}); [[136, 96, GREEN, 3.4], [144, 136, FLESH, 3.0], [196, 138, BLUE, -0.2]].forEach(q => at(ctx, q[0], q[1], q[3], 0.75, () => { tri(ctx, r, [-20, 0], [-36, -12], [-34, 12], YELLOW, 3); K.shape(ctx, r, [[-23, 0], [-8, -13], [12, -14], [27, 0], [12, 13], [-8, 12]], q[2], 3.5); K.blob(ctx, r, 13, -3, 5, 5, CREAM, 2); dot(ctx, r, 14, -3, 2); })); arc(ctx, r, 164, 114, 44, 34, 0.4, 5.6, 2, INK, [6, 6]); K.blob(ctx, r, 162, 28, 40, 7, CREAM, 3); };

  // ---------- LE CHIEN ----------
  S.coup_de_patte = (ctx, r) => { paper(ctx, r); angel(ctx, r, 258, 104, 0.9, { tilt: 0.2, halo: 0.4 }); dogH(ctx, r, 112, G, 1.1, { lean: -0.32, step: 0.2, head: 0.1, mad: true, mouth: true, tail: -0.6, paw: [[52, -42], [84, -62]] }); bang(ctx, r, 218, 100, 0.8, RED); };
  S.en_boule = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 156, G - 34, 66, 36, FLESH, 4.5); K.shape(ctx, r, [[176, G - 44], [212, G - 30], [214, G - 12], [176, G - 8], [160, G - 22]], FLESH, 4); K.shape(ctx, r, [[166, G - 46], [150, G - 36], [156, G - 12], [170, G - 20]], BLUE, 3.5); K.line(ctx, r, [[182, G - 28], [194, G - 28]], 3, INK, 0.2); dot(ctx, r, 213, G - 22, 4.5); limb(ctx, r, [[96, G - 22], [120, G - 6], [176, G - 4]], 5, FLESH); [[60, 70, 0.7], [252, 64, 2.5]].forEach(a => at(ctx, a[0], a[1], a[2], 1, () => { K.line(ctx, r, [[0, 0], [30, 0]], 3, INK, 0.2); tri(ctx, r, [30, -5], [40, 0], [30, 5], CREAM, 2.5); })); };
  S.montrer_les_crocs = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[20, 60], [220, 40], [300, 96], [300, 150], [220, 196], [20, 190]], FLESH, 4.5); K.shape(ctx, r, [[120, 92], [290, 104], [290, 140], [120, 150]], INK, 3); [140, 172, 204, 236, 268].forEach((x, i) => tri(ctx, r, [x - 14, 98 + i], [x, 98 + i + 34 + (i === 0 ? 14 : 0)], [x + 14, 98 + i], CREAM, 2.5)); K.blob(ctx, r, 96, 70, 18, 18, RED, 3); dot(ctx, r, 100, 70, 7); K.blob(ctx, r, 280, 84, 16, 12, INK, 0); spark(ctx, r, 150, 160, 1); };
  S.rapporte = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 104, G, 1.0, { step: 0.5, tail: -1.4, hold: (c, rr) => { card(c, rr, 6, 2, 0.5, 0.9, RED); card(c, rr, 14, 4, 0.9, 0.9, BLUE); } }); ally(ctx, r, 'rat', 236, G, 0.7, { armR: 2.6, head: 0.1 }); speed(ctx, r, 50, G - 60, 22, 3); };
  S.a_la_lune = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 244, 52, 26, 26, YELLOW, 3.5); dogH(ctx, r, 96, G, 1.05, { head: -0.95, mouth: true, tail: -0.3 }); [[150, 60, 16], [166, 50, 24], [182, 40, 32]].forEach(q => arc(ctx, r, 132, 78, q[2] + 10, q[2] + 10, -1.0, -0.2, 2.5, INK)); ally(ctx, r, 'toad', 206, G, 0.36, {}); ally(ctx, r, 'owl', 244, G, 0.36, {}); ally(ctx, r, 'rat', 278, G, 0.36, { armR: -1.2 }); };
  S.curee = (ctx, r) => { paper(ctx, r); angel(ctx, r, 236, 110, 0.9, { tilt: 0.35, shut: true, halo: 0.7 }); [[214, 70], [262, 76], [250, 140]].forEach(q => slash(ctx, r, q[0], q[1], 26, -0.6, RED)); dogH(ctx, r, 108, G, 1.05, { lean: -0.12, step: 0.6, mouth: true, mad: true, tail: -0.5 }); };
  S.chef_de_meute = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 222, G, 0.95, { step: 0.4, tail: -1.5, head: -0.1 }); ally(ctx, r, 'rat', 138, G, 0.5, { armR: 0.6, step: 0.5 }); ally(ctx, r, 'owl', 92, G, 0.5, {}); ally(ctx, r, 'toad', 46, G, 0.42, {}); };
  S.dents_longues = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 120, G, 1.15, { mouth: true, head: -0.15, tail: -1.2 }); K.shape(ctx, r, [[190, 78], [262, 66], [266, 78], [194, 90]], NIGHT, 3); K.hatch(ctx, r, 200, 80, 256, 72, 8, 8, 1.2); spark(ctx, r, 196, 110, 0.8); spark(ctx, r, 230, 100, 0.6); };
  S.sus = (ctx, r) => { paper(ctx, r); angel(ctx, r, 226, 72, 0.9, { tilt: -0.1 }); at(ctx, 150, 128, -0.5, 1, () => dogH(ctx, r, 0, 40, 0.95, { mouth: true, mad: true, tail: 0.6, step: 0.7 })); spark(ctx, r, 262, 40, 0.9); speed(ctx, r, 70, 150, 20, 3, -0.5); };
  S.cerbere = (ctx, r) => { paper(ctx, r); const X = 110; limb(ctx, r, [[X - 34, G - 44], [X - 52, G - 70]], 4.5, FLESH); limb(ctx, r, [[X - 22, G - 30], [X - 24, G - 3]], 7, FLESH); limb(ctx, r, [[X + 18, G - 30], [X + 20, G - 3]], 7, FLESH); K.shape(ctx, r, [[X - 33, G - 54], [X + 26, G - 57], [X + 30, G - 28], [X - 31, G - 25]], FLESH, 4);
    [[-0.75, 132, 70], [-0.1, 150, 104], [0.5, 142, 142]].forEach(q => { limb(ctx, r, [[X + 22, G - 44], [q[1] - 8, q[2]]], 9, FLESH); at(ctx, q[1], q[2], q[0], 0.85, () => { K.shape(ctx, r, [[6, 8], [34, 8], [28, 24], [10, 18]], INK, 3); K.shape(ctx, r, [[-13, -15], [12, -16], [36, -5], [37, 8], [8, 11], [-13, 8]], FLESH, 4); [[14, 10], [22, 9], [30, 8]].forEach(t => tri(ctx, r, [t[0] - 3.5, t[1]], [t[0], t[1] + 8], [t[0] + 3.5, t[1]], CREAM, 1.8)); K.shape(ctx, r, [[-11, -13], [-23, -4], [-19, 17], [-6, 10]], BLUE, 3.5); K.blob(ctx, r, 7, -4, 6, 6, RED, 2.2); dot(ctx, r, 8, -4, 2.4); dot(ctx, r, 36, -3, 4.2); }); });
    [[236, 52, 0.1], [266, 106, 0.1], [240, 158, 0.1]].forEach(a => angel(ctx, r, a[0], a[1], 0.45, { tilt: a[2] })); };
  S.la_force = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 230, 96, 50, 46, YELLOW, 4); for (let i = 0; i < 12; i++) { const a = i / 12 * Math.PI * 2; tri(ctx, r, [230 + Math.cos(a - 0.2) * 46, 96 + Math.sin(a - 0.2) * 42], [230 + Math.cos(a) * 68, 96 + Math.sin(a) * 62], [230 + Math.cos(a + 0.2) * 46, 96 + Math.sin(a + 0.2) * 42], RED, 2.5); } K.blob(ctx, r, 230, 96, 40, 36, FLESH, 3.5); [[216, 84], [246, 84]].forEach(q => { K.blob(ctx, r, q[0], q[1], 6, 6, CREAM, 2); dot(ctx, r, q[0], q[1], 2.4); }); K.shape(ctx, r, [[206, 100], [254, 100], [248, 128], [212, 128]], INK, 3); [214, 230, 246].forEach(x => tri(ctx, r, [x - 5, 100], [x, 110], [x + 5, 100], CREAM, 1.8));
    dogH(ctx, r, 100, G, 1.05, { head: -0.2, mad: true, tail: -1.3, lean: -0.2, paw: [[50, -44], [92, -52]] }); };
  S.flairer = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 96, G, 1.0, { lean: 0.28, head: 0.55, tail: -1.5, step: 0.3 }); [[166, G - 4, 0.3], [198, G - 10, -0.4], [230, G - 4, 0.2]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => K.shape(ctx, r, [[-10, 0], [0, -4], [10, 0], [0, 4]], CREAM, 2))); angel(ctx, r, 270, 96, 0.6, { tilt: 0.1 }); arc(ctx, r, 150, G - 22, 10, 8, 3.4, 5.8, 2, INK); arc(ctx, r, 154, G - 30, 16, 12, 3.4, 5.8, 2, INK); };
  S.a_la_gorge = (ctx, r) => { paper(ctx, r); angel(ctx, r, 244, 100, 0.95, { tilt: 0.3, halo: 0.6 }); at(ctx, 150, 112, -0.6, 1, () => dogH(ctx, r, 0, 40, 1.0, { mouth: true, mad: true, tail: 0.5, step: 0.8 })); bang(ctx, r, 212, 84, 0.6, RED); speed(ctx, r, 64, 150, 24, 3, -0.6); };
  S.sur_la_piste = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 110, G, 1.0, { lean: 0.12, step: 1, head: 0.2, tail: 0.3 }); speed(ctx, r, 48, G - 66, 28, 4); [[188, G - 22], [224, G - 30], [260, G - 38]].forEach(q => { arc(ctx, r, q[0], q[1], 8, 4, 0, Math.PI * 2, 2, INK, [6, 6]); }); spark(ctx, r, 280, 110, 0.8); };
  S.ne_lache_rien = (ctx, r) => { paper(ctx, r, { noGround: true }); angel(ctx, r, 230, 84, 0.8, { tilt: -0.25 }); at(ctx, 136, 164, -0.75, 1, () => dogH(ctx, r, 0, 30, 0.95, { mouth: true, tail: 1.2, step: -0.3 })); arrowTo(ctx, r, 284, 60, -1.57, INK, 0.8); };
  S.aboiement = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 92, G, 1.05, { mouth: true, mad: true, head: -0.15, tail: -0.4 }); [[18], [30], [42]].forEach(q => arc(ctx, r, 140, 104, q[0] + 14, q[0] + 16, -0.7, 0.6, 3, INK)); angel(ctx, r, 262, 100, 0.8, { tilt: 0.35, shut: true, halo: 0.8 }); at(ctx, 226, 150, 0.6, 1, () => K.shape(ctx, r, [[-10, 0], [0, -4], [10, 0], [0, 4]], CREAM, 2)); };
  S.chien_d_arret = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 132, G, 1.05, { head: -0.05, tail: 3.14, step: 0, paw: [[40, -36], [36, -18]] }); arrowTo(ctx, r, 214, 96, 0, RED, 1.1); angel(ctx, r, 270, 96, 0.6, {}); ally(ctx, r, 'rat', 56, G, 0.42, { armR: -0.2, head: -0.1 }); };
  S.hallali = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 92, G, 1.0, { head: -0.4, tail: -1.3 }); at(ctx, 140, 84, -0.35, 1.2, () => horn(ctx, r)); angel(ctx, r, 256, 108, 0.85, { tilt: 0.2, shut: true }); slash(ctx, r, 236, 80, 22, -0.6, RED); flame(ctx, r, 280, 96, 0.5); omen(ctx, r, 232, 150, 0.6); ticket(ctx, r, 280, 146, 0.3); };
  S.gout_du_sang = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 108, G, 1.1, { head: 0.05, mad: true, tail: -1.0 }); K.blob(ctx, r, 158, 104, 8, 5, RED, 2.5); angel(ctx, r, 204, G - 6, 0.5, { tilt: 1.5, shut: true, noHalo: true }); angel(ctx, r, 268, 96, 0.6, { tilt: 0.1 }); arrowTo(ctx, r, 226, 86, -0.1, RED, 0.7); };
  S.monter_la_garde = (ctx, r) => { paper(ctx, r); ally(ctx, r, 'owl', 62, G, 0.6, { shut: true }); dogH(ctx, r, 150, G, 1.05, { head: -0.1, tail: -1.3 }); angel(ctx, r, 268, 96, 0.7, { tilt: -0.1 }); K.line(ctx, r, [[250, 80], [284, 90]], 4.5, INK, 0.2); shieldPic(ctx, r, 208, 110, 0.9, BLUE); };
  S.collier = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[20, 60], [150, 40], [150, 196], [20, 190]], FLESH, 4.5); K.shape(ctx, r, [[60, 84], [170, 76], [174, 150], [64, 158]], RED, 4); [[176, 86], [180, 112], [178, 140]].forEach(q => tri(ctx, r, [q[0] - 4, q[1] - 10], [q[0] + 30, q[1]], [q[0] - 4, q[1] + 10], YELLOW, 3)); limb(ctx, r, [[300, 96], [240, 110]], 9, FLESH); bang(ctx, r, 222, 112, 0.6, RED); spark(ctx, r, 262, 60, 0.9); };
  S.niche = (ctx, r) => { paper(ctx, r); K.shape(ctx, r, [[92, G], [92, 104], [162, 50], [232, 104], [232, G]], RED, 4.5); K.shape(ctx, r, [[76, 110], [162, 42], [248, 110], [238, 120], [162, 62], [86, 120]], BLUE, 3.5); K.shape(ctx, r, [[130, G], [130, 130], [162, 108], [194, 130], [194, G]], INK, 3); K.blob(ctx, r, 176, G - 12, 14, 9, FLESH, 3); dot(ctx, r, 186, G - 14, 4.5); card(ctx, r, 224, G - 6, 1.3, 0.9, BLUE); };
  S.grogner = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 88, G, 1.05, { head: 0.12, mad: true, tail: 3.0, mouth: true }); spark(ctx, r, 142, 70, 1); spark(ctx, r, 156, 54, 0.7); [[214, 102, 0.3], [266, 90, 0.4]].forEach(a => angel(ctx, r, a[0], a[1], 0.6, { tilt: a[2], shut: true })); speed(ctx, r, 300, 70, -20, 3); };
  S.chien_mechant = (ctx, r) => { paper(ctx, r); K.line(ctx, r, [[230, G], [230, 96]], 4.5, INK, 0.2); K.shape(ctx, r, [[176, 50], [284, 54], [282, 100], [178, 98]], CREAM, 3.5); K.line(ctx, r, [[190, 68], [270, 70]], 3, RED, 0.2); K.line(ctx, r, [[196, 84], [262, 85]], 3, INK, 0.2); K.blob(ctx, r, 110, G - 22, 56, 24, FLESH, 4.5); K.shape(ctx, r, [[128, G - 34], [172, G - 26], [174, G - 8], [132, G - 6]], FLESH, 4); K.shape(ctx, r, [[122, G - 38], [106, G - 28], [112, G - 6], [126, G - 14]], BLUE, 3.5); K.blob(ctx, r, 142, G - 22, 6, 6, YELLOW, 2.2); dot(ctx, r, 143, G - 22, 2.4); dot(ctx, r, 173, G - 18, 4.5); };
  S.cicatrices = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 120, G, 1.15, { head: -0.05, tail: -1.0, mad: true }); [[104, 118, 0.5], [134, 122, -0.4], [84, 132, 0.3]].forEach(q => { at(ctx, q[0], q[1], q[2], 1, () => { K.line(ctx, r, [[-10, 0], [10, 0]], 2.5, INK, 0.1); [-5, 0, 5].forEach(x => K.line(ctx, r, [[x, -4], [x, 4]], 2, INK, 0.1)); }); }); tooth(ctx, r, 250, 96, 1.6); spark(ctx, r, 250, 60, 1); };
  S.fidele = (ctx, r) => { paper(ctx, r); ally(ctx, r, 'toad', 40, G, 0.34, {}); ally(ctx, r, 'owl', 74, G, 0.36, {}); ally(ctx, r, 'rat', 104, G, 0.36, {}); dogH(ctx, r, 170, G, 1.15, { head: -0.1, tail: -1.4 }); [[276, 56, 2.75], [280, 104, 3.14], [276, 152, -2.8]].forEach(q => arrowTo(ctx, r, q[0], q[1], q[2], RED, 0.9)); };
  S.meilleur_ami = (ctx, r) => { paper(ctx, r); ally(ctx, r, 'rat', 214, G, 0.9, { armR: 2.4, head: 0.25, lean: -0.05 }); dogH(ctx, r, 104, G, 1.0, { head: 0.3, tail: -1.5 }); heart(ctx, r, 160, 64, 1.1, RED); K.line(ctx, r, [[232, 76], [246, 86]], 3, CREAM, 0.2); K.line(ctx, r, [[246, 76], [232, 86]], 3, CREAM, 0.2); };
  S.la_rage = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 110, G, 1.1, { mouth: true, mad: true, head: -0.1, tail: 0.2, step: 0.6 }); [[166, 110, 6], [176, 122, 5], [160, 126, 4]].forEach(q => bub(ctx, r, q[0], q[1], q[2], CREAM)); [[226, 96, 0.1], [272, 110, -0.1]].forEach(a => angel(ctx, r, a[0], a[1], 0.6, { tilt: a[2] })); arrowTo(ctx, r, 250, 44, -1.57, RED, 0.8); };
  S.os_a_ronger = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 104, G, 1.05, { head: 0.5, lean: 0.1, tail: -1.5, hold: (c, rr) => bone(c, rr, 12, 6, 0.3, 1.5) }); angel(ctx, r, 258, 100, 0.8, {}); [[222, 62], [284, 66], [232, 150]].forEach(q => arc(ctx, r, q[0], q[1], 9, 9, 0, Math.PI * 2, 2, INK, [6, 6])); };
  S.la_laisse = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 172, G, 1.0, { lean: 0.3, step: 1, mouth: true, mad: true, tail: 0.4 }); K.line(ctx, r, [[20, 100], [100, 106], [186, 112]], 4, RED, 0.2); speed(ctx, r, 300, G - 70, -22, 3); [[70, G - 2], [110, G - 2], [150, G - 2]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 18, q[1] - 8]], 2.5, INK, 0.3)); };


  // ---------- Complément : cartes pont et second mythique ----------
  S.remous = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 120, G, 1.25, { tilt: -0.4 }); arc(ctx, r, 120, 106, 30, 24, 0.6, 5.4, 2.2, INK, [5, 5]); card(ctx, r, 118, 62, 0.25, 0.9, RED); bub(ctx, r, 214, 84, 16); bub(ctx, r, 186, 112, 6); angel(ctx, r, 272, 110, 0.55, { tilt: 0.1 }); };
  S.fretiller = (ctx, r) => { paper(ctx, r, { noGround: true }); [[70, 30, 1.0], [70, 196, -1.0]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => limb(ctx, r, [[0, 0], [70, 0]], 12, FLESH))); fishBody(ctx, r, 200, 112, 1.35, 0.1, {}); card(ctx, r, 252, 116, 0.5, 0.9, BLUE); speed(ctx, r, 146, 100, 22, 3); };
  S.gerbe_d_eau = (ctx, r) => { paper(ctx, r); fishH(ctx, r, 100, G, 1.1, { tilt: 0.2 }); K.shape(ctx, r, [[104, 70], [150, 30], [214, 60], [246, 96], [200, 84], [150, 64], [118, 80]], WATER, 3); [[160, 34], [196, 44], [128, 44]].forEach(q => drop(ctx, r, q[0], q[1], 0.6, WATER)); angel(ctx, r, 262, 112, 0.8, { tilt: 0.25, shut: true }); };
  S.grand_bain = (ctx, r) => { paper(ctx, r); ally(ctx, r, 'toad', 176, G - 4, 0.8, {}); K.shape(ctx, r, [[104, 76], [248, 76], [248, G], [104, G]], null, 4.5); ctx.save(); ctx.globalAlpha = 0.55; K.shape(ctx, r, [[108, 104], [244, 102], [244, G - 3], [108, G - 3]], WATER, 0); ctx.restore(); wavy(ctx, r, 110, 242, 104, 3, BLUE, 2.5); fishBody(ctx, r, 220, 150, 0.6, 3.3, {}); bub(ctx, r, 132, 126, 5); };
  S.bulle_de_savon = (ctx, r) => { paper(ctx, r, { noGround: true }); bub(ctx, r, 130, 112, 50); arc(ctx, r, 130, 112, 38, 38, 3.4, 4.6, 3, RED); arc(ctx, r, 130, 112, 30, 30, 0.3, 1.4, 3, BLUE); angel(ctx, r, 256, 112, 0.9, { tilt: 0.1 }); speed(ctx, r, 66, 104, 20, 3); };
  S.redevenir_loup = (ctx, r) => { paper(ctx, r); K.shape(ctx, r, [[150, G], [150, 110], [176, 60], [190, 96], [226, 70], [296, 104], [296, 126], [250, 132], [296, 150], [240, 150], [236, G]], NIGHT, 3.5); [[262, 126], [276, 127], [290, 128]].forEach(q => tri(ctx, r, [q[0] - 5, q[1]], [q[0], q[1] + 12], [q[0] + 5, q[1]], CREAM, 1.8)); K.blob(ctx, r, 236, 98, 6, 4, YELLOW, 0); dogH(ctx, r, 78, G, 0.9, { head: -0.1, tail: -1.3 }); };
  S.a_l_affut = (ctx, r) => { paper(ctx, r); angel(ctx, r, 244, 96, 0.8, { tilt: -0.05 }); at(ctx, 96, G - 44, 0, 1.1, () => { K.blob(ctx, r, 6, -4, 6, 6, YELLOW, 2.2); dot(ctx, r, 7, -4, 2.4); K.shape(ctx, r, [[10, -17], [26, -15], [24, -10], [10, -12]], BLUE, 2.5); K.shape(ctx, r, [[-13, -15], [-10, -25], [-1, -30], [8, -26], [12, -16]], RED, 3); K.line(ctx, r, [[0, -30], [0, -37]], 2.5, INK, 0.1); K.blob(ctx, r, -8, -38, 8, 3, YELLOW, 2.5); K.blob(ctx, r, 8, -38, 8, 3, RED, 2.5); }); [[60, G - 22, 30], [100, G - 26, 34], [140, G - 20, 28]].forEach(q => K.blob(ctx, r, q[0], q[1], q[2], q[2] * 0.8, GREEN, 4)); };
  S.a_l_oeil = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 96, G, 1.05, { head: -0.1, tail: 3.1, mad: true }); K.line(ctx, r, [[150, 92], [226, 92]], 2.5, INK, 0.1); ctx.save(); ctx.setLineDash([6, 6]); K.line(ctx, r, [[150, 100], [226, 100]], 2.5, INK, 0.1); ctx.restore(); angel(ctx, r, 262, 100, 0.8, { tilt: 0.3, shut: true }); drop(ctx, r, 226, 62, 0.6, WATER); };
  S.mordiller = (ctx, r) => { paper(ctx, r); angel(ctx, r, 236, 96, 1.0, {}); dogH(ctx, r, 104, G, 0.95, { head: 0.3, lean: 0.14, mouth: true, tail: -1.5 }); };
  S.pas_bouger = (ctx, r) => { paper(ctx, r); ally(ctx, r, 'owl', 84, G, 0.8, {}); dogH(ctx, r, 172, G, 1.0, { mouth: true, mad: true, head: -0.05, tail: 3.0 }); spark(ctx, r, 262, 84, 1); spark(ctx, r, 280, 124, 0.7); };
  S.dechiqueter = (ctx, r) => { paper(ctx, r); dogH(ctx, r, 116, G, 1.15, { head: -0.3, mad: true, tail: -0.5, hold: (c, rr) => K.shape(c, rr, [[0, -2], [34, -22], [40, -6], [30, 4], [36, 16], [4, 8]], CREAM, 2.5) }); [[226, 60, 0.4], [262, 96, -0.5], [236, 136, 0.2], [282, 150, 0.9], [276, 46, -0.2]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => K.shape(ctx, r, [[-10, 0], [0, -4], [10, 0], [0, 4]], CREAM, 2))); };
  S.ronger_son_frein = (ctx, r) => { paper(ctx, r); K.blob(ctx, r, 130, G - 22, 60, 24, FLESH, 4.5); K.shape(ctx, r, [[150, G - 36], [196, G - 28], [198, G - 10], [154, G - 6]], FLESH, 4); K.shape(ctx, r, [[144, G - 40], [128, G - 30], [134, G - 6], [148, G - 14]], BLUE, 3.5); K.blob(ctx, r, 166, G - 24, 6, 6, RED, 2.2); dot(ctx, r, 167, G - 24, 2.4); dot(ctx, r, 197, G - 20, 4.5); bone(ctx, r, 222, G - 10, -0.15, 1.7); spark(ctx, r, 150, 70, 1); spark(ctx, r, 176, 56, 0.7); };

  // Les familiers seuls, pour l'écran de combat (au pied du Serpent) : window.drawFamiliar(ctx, id, bite) dans un carré 256 × 256, pieds en (128, 226).
  window.familiarNames = ['couleuvre', 'hydre', 'basilic'];
  window.drawFamiliar = function (ctx, id, bite, seed) {
    if (window.famAnim) { window.famAnim.draw(ctx, id, bite ? 'mord' : 'repos', bite ? window.famAnim.impact : 0); return; }
    const r = K.rnd(seed || 53);
    if (id === 'couleuvre') couleuvre(ctx, r, bite ? 78 : 86, 226, bite ? 2.0 : 2.2, bite ? { path: [[-26, -4], [0, -6], [14, -20], [8, -36], [26, -46], [50, -44]], mouth: true, mad: true } : {});
    else if (id === 'hydre') hydre(ctx, r, 116, 226, 1.3, bite ? { mouth: true } : { mouth: 1 });
    else basilic(ctx, r, bite ? 97 : 118, 226, 1.4, bite ? { path: [[-50, -6], [2, -8], [30, -26], [6, -48], [-10, -66], [14, -86], [52, -84]], mouth: true } : {});
  };


  // ---------- La Gueule du Serpent, le Rodage, le Couteau Planté, la Peau de Crapaud (fil combat, 9 décembre) ----------
  // Une idée lisible par vignette ; jamais un membre de plus à un héros ; les anges n'ont ni bras ni mains (leurs ailes en tiennent lieu).
  const snakeHead = (x, y, k, p) => { const a = p[p.length - 2], b = p[p.length - 1]; return [x + b[0] * k, y + b[1] * k, Math.atan2(b[1] - a[1], b[0] - a[0])]; };
  const wiggle = (ctx, r, x, y, k) => [[-1, -1], [1, -1], [1, 1]].forEach((d, i) => K.line(ctx, r, [[x + d[0] * 14 * k, y + d[1] * 10 * k], [x + d[0] * 22 * k, y + d[1] * 16 * k]], 2.5, INK, 0.3));
  const bump = (ctx, r, x, y, w, h) => { K.blob(ctx, r, x, y, w, h, BLUE, 4); dot(ctx, r, x - w * 0.4, y - 2, 3.2, YELLOW); dot(ctx, r, x + w * 0.35, y + 1, 3.2, YELLOW); };
  const tally = (ctx, r, x, y, n) => { for (let i = 0; i < n; i++) { const g = Math.floor(i / 5), j = i % 5; if (j < 4) K.line(ctx, r, [[x + g * 34 + j * 6, y], [x + g * 34 + j * 6 + 1, y + 20]], 2, INK, 0.2); else K.line(ctx, r, [[x + g * 34 - 3, y + 16], [x + g * 34 + 24, y + 4]], 2, INK, 0.2); } };
  const fist = (ctx, r, x, y, k) => CAT.on ? CAT.fist(ctx, r, x, y, k) : at(ctx, x, y, 0, k || 1, () => { K.blob(ctx, r, 0, 0, 22, 18, FLESH, 3.5); [-10, -2, 6].forEach(yy => K.line(ctx, r, [[-18, yy], [-6, yy + 1]], 2, INK, 0.2)); K.shape(ctx, r, [[14, -12], [60, -14], [60, 14], [14, 12]], CREAM, 3.5); });
  const lectern = (ctx, r, x, k) => at(ctx, x, G, 0, k || 1, () => { K.line(ctx, r, [[0, 0], [0, -58]], 5, INK, 0.3); K.line(ctx, r, [[-16, 0], [16, 0]], 5, INK, 0.3); K.shape(ctx, r, [[-26, -58], [26, -70], [28, -62], [-24, -50]], NIGHT, 3); K.shape(ctx, r, [[-18, -64], [18, -74], [20, -66], [-16, -56]], RED, 3); });
  const napkin = (ctx, r, x, y, rot) => at(ctx, x, y, rot, 1, () => { K.shape(ctx, r, [[-16, -4], [16, -4], [0, 30]], CREAM, 3); K.blob(ctx, r, -16, -6, 5, 5, CREAM, 2.5); K.blob(ctx, r, 16, -6, 5, 5, CREAM, 2.5); });
  const stone = (ctx, r, x, y, k, rot) => at(ctx, x, y, rot || 0, k || 1, () => K.shape(ctx, r, [[-44, 0], [-36, -26], [-6, -36], [30, -30], [46, -8], [40, 0]], '#9aa3ad', 4));

  // Bouchée (jeton) : la gueule décrochée, un petit ange qui gigote encore dedans
  S.bouchee = (ctx, r) => { paper(ctx, r); const p = [[-40, -6], [10, -8], [30, -28], [6, -50], [-12, -70], [4, -92], [34, -100]];
    const h = snakeHead(82, G, 1.0, p); snake(ctx, r, 82, G, 1.0, { path: p, mouth: true, mad: true });
    at(ctx, h[0] + 78, h[1] + 4, -1.25, 1, () => angel(ctx, r, 0, 0, 0.55, { shut: true, halo: 0.8 })); wiggle(ctx, r, h[0] + 82, h[1] - 6, 1.3);
    [[h[0] + 44, h[1] - 6], [h[0] + 44, h[1] + 4], [h[0] + 44, h[1] + 14]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 12, q[1]]], 2.2, INK, 0.2)); };
  // Salive : un filet de bave qui descend le long de l'aile d'un ange, qui le regarde
  S.salive = (ctx, r) => { paper(ctx, r); angel(ctx, r, 236, 112, 0.9, { tilt: -0.25, halo: 0.2 }); const p = [[-44, -6], [8, -8], [34, -28], [8, -50], [-14, -70], [0, -96], [34, -110], [70, -108]];
    snake(ctx, r, 82, G, 0.95, { path: p, mad: true }); const h = snakeHead(82, G, 0.95, p);
    limb(ctx, r, [[h[0] + 26, h[1] + 8], [h[0] + 34, h[1] + 30], [h[0] + 42, h[1] + 52], [h[0] + 46, h[1] + 68]], 3, '#bfe0b4'); drop(ctx, r, h[0] + 47, h[1] + 82, 0.75, '#bfe0b4'); flame(ctx, r, 270, 162, 0.55); };
  // Crochet : le ventre encore rond, un seul crochet planté dans l'ange suivant
  S.crochet = (ctx, r) => { paper(ctx, r); angel(ctx, r, 250, 100, 0.9, { tilt: 0.2, shut: true, halo: 0.4 }); const p = [[-50, -6], [20, -8], [40, -26], [16, -48], [-4, -66], [20, -82], [70, -76]];
    snake(ctx, r, 98, G, 0.95, { path: p, mouth: true, mad: true }); bump(ctx, r, 110, G - 8, 26, 16); slash(ctx, r, 222, 102, 22, 1.1, RED); };
  // Gueule Béante : une gueule plus large que le cadre, trois anges penchés au bord pour voir le fond
  S.gueule_beante = (ctx, r) => { paper(ctx, r, { noGround: true }); K.shape(ctx, r, [[24, 15], [300, 15], [300, 209], [24, 209]], INK, 0);
    K.shape(ctx, r, [[24, 15], [300, 15], [300, 46], [230, 66], [162, 72], [94, 66], [24, 46]], BLUE, 5); [[70, 58], [116, 68], [162, 71], [208, 68], [254, 58]].forEach(t => tri(ctx, r, [t[0] - 9, t[1] - 2], [t[0], t[1] + 20], [t[0] + 9, t[1] - 2], CREAM, 2.5));
    [[60, 32], [110, 26], [214, 26], [264, 32]].forEach(q => dot(ctx, r, q[0], q[1], 4, YELLOW)); K.shape(ctx, r, [[90, 120], [162, 108], [234, 120], [222, 150], [102, 150]], RED, 3);
    K.shape(ctx, r, [[24, 209], [24, 160], [94, 146], [162, 142], [230, 146], [300, 160], [300, 209]], BLUE, 5); [[70, 150], [254, 150]].forEach(t => tri(ctx, r, [t[0] - 9, t[1] + 2], [t[0], t[1] - 18], [t[0] + 9, t[1] + 2], CREAM, 2.5));
    [[112, 142, 0.5], [162, 138, 0.0], [212, 142, -0.5]].forEach((a, i) => at(ctx, a[0], a[1], a[2], 1, () => angel(ctx, r, 0, -26, 0.4, { halo: 0.3 * (i - 1) }))); };
  // Digestion : il dort, une bosse au milieu du corps ; autour, les anges se tiennent le ventre
  S.digestion = (ctx, r) => { paper(ctx, r); const p = [[-80, -6], [-20, -8], [40, -8], [72, -12], [96, -16]];
    snake(ctx, r, 120, G, 1.0, { path: p, shut: true }); bump(ctx, r, 120, G - 18, 34, 22);
    [[226, 136], [242, 112]].forEach((q, i) => K.line(ctx, r, [[q[0], q[1]], [q[0] + 10, q[1]], [q[0], q[1] + 10], [q[0] + 10, q[1] + 10]], 2.5, INK, 0.1));
    angel(ctx, r, 74, 92, 0.6, { tilt: 0.45, shut: true, halo: 0.6 }); angel(ctx, r, 258, 70, 0.6, { tilt: -0.5, shut: true, halo: -0.4 }); sweat(ctx, r, 96, 66); sweat(ctx, r, 228, 46); };
  // Grosse Bouchée : refermée sur l'ange jusqu'aux épaules ; deux pieds qui dépassent, l'auréole de travers
  // Fouet de Peau : le serpent tient sa vieille peau (pâle, en pointillés) entre les dents et la fait claquer sur l'ange
  S.fouet_de_peau = (ctx, r) => { paper(ctx, r);
    angel(ctx, r, 262, 112, 0.8, { tilt: 0.3, shut: true });
    const lash = [[124, 88], [148, 64], [182, 50], [218, 52], [240, 70], [234, 88]];
    ctx.save(); ctx.setLineDash([7, 7]); K.line(ctx, r, lash, 14, INK, 0.3); ctx.restore(); K.line(ctx, r, lash, 9, PAPER, 0.3);
    snake(ctx, r, 66, G, 0.9, { mad: true, noTongue: true });
    [[0.2, 22], [-0.5, 20], [0.9, 18], [-1.2, 16]].forEach(([a, l]) => K.line(ctx, r, [[234 + Math.cos(a + 2.4) * 8, 90 + Math.sin(a + 2.4) * 8], [234 + Math.cos(a + 2.4) * (8 + l), 90 + Math.sin(a + 2.4) * (8 + l)]], 3, RED, 0.2)); };
  S.grosse_bouchee = (ctx, r) => { paper(ctx, r); const p = [[-50, -6], [0, -8], [24, -20], [10, -38], [24, -52], [54, -56]];
    const k = 1.55, h = snakeHead(66, G, k, p), c = Math.cos(h[2]), sn = Math.sin(h[2]);
    at(ctx, h[0] + 16 * k * c, h[1] + 16 * k * sn, h[2] - Math.PI / 2, 1, () => angel(ctx, r, 0, 0, 0.92, { noHalo: true, shut: true }));   // la tête de l'ange est dans la gueule : on ne voit que ses ailes et sa robe
    snake(ctx, r, 66, G, k, { path: p, mad: true, noTongue: true }); wiggle(ctx, r, h[0] + 104, h[1] + 4, 1.0);
    at(ctx, h[0] + 74, h[1] - 44, -0.55, 1.1, () => K.line(ctx, r, K.ellipsePts(0, 0, 18, 6, 14).concat([[18, 0]]), 4, YELLOW, 0.2)); };
  // Garde-Manger : sous une pierre, une Bouchée gardée pour plus tard, tendue au familier
  S.garde_manger = (ctx, r) => { paper(ctx, r); stone(ctx, r, 70, G, 1.1, -0.25); const p = [[-30, -2], [4, -6], [30, -18], [56, -30], [84, -34]];
    snake(ctx, r, 78, G, 1.0, { path: p, mouth: true, noHat: true }); const h = snakeHead(78, G, 1.0, p);
    at(ctx, h[0] + 34, h[1] + 4, 1.4, 1, () => angel(ctx, r, 0, 0, 0.32, { shut: true, noHalo: true })); if (!fam(ctx, 'couleuvre', 'repos', 0, 222, G, 0.56, true)) couleuvre(ctx, r, 252, G, 1.25, { mouth: true, path: [[22, -4], [-4, -5], [-14, -18], [-4, -32], [6, -46], [-6, -60], [-26, -58]] }); };
  // L'Appétit Vient : une serviette nouée au cou, il regarde le prochain ange en se léchant les babines
  S.appetit = (ctx, r) => { paper(ctx, r); angel(ctx, r, 252, 104, 0.85, { tilt: -0.1, halo: 0.2 }); sweat(ctx, r, 280, 74); const p = [[-44, -6], [8, -8], [34, -28], [8, -50], [-16, -66], [-8, -92], [24, -104], [56, -100]];
    snake(ctx, r, 96, G, 0.95, { path: p, mad: true }); const h = snakeHead(96, G, 0.95, p);
    at(ctx, h[0] - 14, h[1] + 12, 0.1, 1, () => { K.shape(ctx, r, [[-22, -2], [22, -2], [4, 44]], CREAM, 3.5); K.line(ctx, r, [[-10, 8], [12, 8]], 2, RED, 0.2); K.line(ctx, r, [[-4, 20], [8, 20]], 2, RED, 0.2); K.blob(ctx, r, -22, -4, 6, 6, CREAM, 3); K.blob(ctx, r, 22, -4, 6, 6, CREAM, 3); });
    K.line(ctx, r, [[h[0] + 26, h[1] + 6], [h[0] + 40, h[1] + 14], [h[0] + 36, h[1] + 24]], 4, RED, 0.2); drop(ctx, r, h[0] + 30, h[1] + 38, 0.6, '#bfe0b4'); };
  // Le Boa : devenu énorme, il s'enroule autour de tous les anges à la fois et serre
  S.boa = (ctx, r) => { paper(ctx, r); const coil = (cy, rx, ry, front) => { const pts = []; for (let i = 0; i <= 16; i++) { const a = (front ? 0 : Math.PI) + Math.PI * i / 16; pts.push([166 + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } limb(ctx, r, pts, 16, BLUE); for (let i = 1; i < pts.length; i += 2) dot(ctx, r, pts[i][0], pts[i][1], 3.3, YELLOW); };
    coil(150, 118, 20, false); coil(110, 108, 18, false);
    [[122, 104, -0.25], [168, 92, 0.05], [212, 104, 0.3]].forEach(a => angel(ctx, r, a[0], a[1], 0.6, { tilt: a[2], shut: true, halo: a[2] }));
    coil(150, 118, 20, true); coil(110, 108, 18, true); limb(ctx, r, [[48, 150], [40, G], [20, G + 4]], 16, BLUE);
    snake(ctx, r, 262, 112, 0.7, { path: [[12, -2], [22, -24], [10, -44], [-18, -54]], mad: true, noHat: false }); [[60, 120], [282, 150]].forEach(q => bang(ctx, r, q[0], q[1], 0.32, CREAM)); };
  // Vieux Réflexe (Crapaud) : la tête rentrée dans les épaules, il ne regarde même pas ; il l'a fait mille fois
  S.vieux_reflexe = (ctx, r) => { paper(ctx, r); tally(ctx, r, 44, 30, 23); toad(ctx, r, 132, G, 0.95, { squash: 1, crown: 0.15 });
    [[-20, -70], [22, -70]].forEach(e => { const x = 132 + (e[0] + 2) * 0.95, y = G + e[1] * 0.95; K.blob(ctx, r, x, y, 9.5, 9.5, GREEN, 2.5); K.line(ctx, r, [[x - 8, y + 1], [x + 8, y + 1]], 3, INK, 0.2); });
    at(ctx, 236, 92, 2.8, 1, () => { K.line(ctx, r, [[0, 0], [34, 0]], 3, INK, 0.2); tri(ctx, r, [34, -6], [46, 0], [34, 6], CREAM, 2.5); }); bang(ctx, r, 200, 104, 0.6, CREAM); };
  // Pas de Côté (Rat) : un pas de côté, les mains dans les poches ; le poing de l'ange passe à un cheveu
  S.pas_de_cote = (ctx, r) => { paper(ctx, r); rat(ctx, r, 96, G, 0.92, { lean: -0.22, step: 0.7, armR: 1.75, head: -0.1 }); fist(ctx, r, 214, 92, 1.1); speed(ctx, r, 300, 78, 26, 4); [[176, 70], [178, 112]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 10, q[1] - 2]], 2, INK, 0.2)); note(ctx, r, 52, 52, 0.8); };
  // Psaume par Cœur (Hibou) : il récite les yeux fermés, une aile sur le cœur ; le livre reste fermé sur le pupitre
  S.psaume_par_coeur = (ctx, r) => { paper(ctx, r); owl(ctx, r, 120, G, 0.92, { shut: true, wingR: -0.9 }); heart(ctx, r, 132, G - 56, 0.8, RED); lectern(ctx, r, 236, 1.0); note(ctx, r, 178, 54, 0.8); note(ctx, r, 206, 34, 0.7); };
  // Langue Fourchue (Serpent) : une langue à deux pointes, une petite marque rouge de chaque côté
  S.langue_fourchue = (ctx, r) => { paper(ctx, r); angel(ctx, r, 252, 100, 0.9, { tilt: 0.1, halo: 0.3, shut: true }); const p = [[-44, -6], [8, -8], [34, -28], [8, -50], [-14, -70], [4, -92], [40, -98]];
    snake(ctx, r, 86, G, 0.95, { path: p, mad: true }); const h = snakeHead(86, G, 0.95, p); const tx = h[0] + 44, ty = h[1];
    K.line(ctx, r, [[tx, ty], [212, ty + 6]], 3, RED, 0.2); K.line(ctx, r, [[212, ty + 6], [234, ty - 8]], 3, RED, 0.2); K.line(ctx, r, [[212, ty + 6], [236, ty + 18]], 3, RED, 0.2);
    slash(ctx, r, 242, ty - 10, 14, 0.4, RED); slash(ctx, r, 244, ty + 20, 14, -0.4, RED); };
  // Couteau Planté (Rat) : le couteau planté dans le dos d'un ange, le rat s'en va en sifflotant ; le manche tremble encore
  S.couteau_plante = (ctx, r) => { paper(ctx, r); angel(ctx, r, 226, 104, 0.92, { tilt: 0.1, shut: true, halo: 0.3 });
    at(ctx, 196, 100, 2.9, 1, () => { K.shape(ctx, r, [[4, -5], [26, -6], [36, 0], [26, 5], [4, 5]], CREAM, 2.5); K.line(ctx, r, [[4, -9], [4, 9]], 4, INK, 0.2); K.shape(ctx, r, [[-22, -4], [2, -4], [2, 4], [-22, 4]], RED, 2.5); });
    [[172, 84], [170, 104], [176, 120]].forEach((q, i) => K.line(ctx, r, [[q[0], q[1]], [q[0] - 8, q[1] + (i - 1) * 4]], 2, INK, 0.2));
    flip(ctx, 82, G, 0.88, () => rat(ctx, r, 0, 0, 1, { step: 0.6, armR: 1.6, head: 0.15 })); note(ctx, r, 108, 56, 0.8); note(ctx, r, 130, 40, 0.65); };
  // Peau de Crapaud : il ne bouge pas ; l'ange qui vient de le frapper regarde son aile couverte de cloques
  S.peau_de_crapaud = (ctx, r) => { paper(ctx, r); toad(ctx, r, 106, G, 0.95, {}); angel(ctx, r, 238, 106, 0.95, { tilt: -0.35, halo: -0.3 });
    [[202, 88], [196, 98], [208, 100], [190, 90]].forEach(q => K.blob(ctx, r, q[0], q[1], 3.6, 3.6, RED, 1.5)); sweat(ctx, r, 262, 66); [[178, 136], [184, 152]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 12, q[1] + 2]], 2.5, INK, 0.3)); };

  // Les trois yeux de Melchisédech (refonte du possédé, 13 déc.) : au dernier combat, ceux qui lui restent sont dans sa main dès le premier tour.
  // L'Œil qui frappe : son œil fixe un héros, un regard rouge en pointillé, et le héros prend double
  S.oeil_frappe = (ctx, r) => { paper(ctx, r);
    at(ctx, 236, G, 0, 0.5, () => toad(ctx, r, 0, 0, 1, {}));
    melch(ctx, r, 86, G, 0.62, { mad: true });
    ctx.save(); ctx.setLineDash([9, 6]); K.line(ctx, r, [[104, 86], [170, 104], [222, 128]], 3, RED, 0.3); ctx.restore();
    K.line(ctx, r, K.ellipsePts(236, 150, 40, 34, 18).concat([[276, 150]]), 3.5, RED, 0.4);
    bang(ctx, r, 214, 112, 0.42, RED); bang(ctx, r, 262, 118, 0.42, RED); };
  // L'Œil qui réveille : son œil se pose sur un ange blessé, qui se relève dans une pluie d'étincelles dorées
  S.oeil_reveil = (ctx, r) => { paper(ctx, r);
    melch(ctx, r, 86, G, 0.62, {});
    at(ctx, 236, 116, 0, 1.0, () => angel(ctx, r, 0, 0, 1, {}));
    ctx.save(); ctx.setLineDash([9, 6]); K.line(ctx, r, [[104, 86], [150, 78], [200, 100]], 3, YELLOW, 0.3); ctx.restore();
    [[200, 60, 1.1], [276, 70, 1.2], [214, 152, 0.9], [270, 150, 1.0], [236, 54, 0.8]].forEach(q => spark(ctx, r, q[0], q[1], q[2], YELLOW)); };
  // L'Œil qui piège : sur la carte, une case voisine change en douce ; la table voit encore l'ancienne
  S.oeil_piege = (ctx, r) => { paper(ctx, r, { night: true, noGround: true, zoom: 1 });
    melch(ctx, r, 78, G + 18, 0.62, { armR: [104, -96] });
    for (let i = 0; i < 3; i++) for (let j = 0; j < 2; j++) { const x0 = 160 + i * 44, y0 = 66 + j * 50, trap = i === 2 && j === 0;
      K.shape(ctx, r, [[x0, y0], [x0 + 38, y0], [x0 + 38, y0 + 42], [x0, y0 + 42]], trap ? RED : PAPER, 3);
      if (trap) omen(ctx, r, x0 + 19, y0 + 22, 0.62); else dot(ctx, r, x0 + 19, y0 + 21, 2.4, INK); }
    [[246, 54, 0.8], [290, 58, 0.9], [302, 104, 0.7]].forEach(q => spark(ctx, r, q[0], q[1], q[2], RED)); };

  // =====================================================================================================================
  // Les Pages du Livre (20 décembre) : trois souvenirs par héros, qu'on débloque une page à la fois en gagnant des parties.
  // Repère : la vignette est jouée 1,16 fois plus grande autour du milieu du sol ; ce qui reste visible va de x 43 à 281, de y 38 à 205.
  // =====================================================================================================================
  const envelope = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot || 0, k || 1, () => { K.shape(ctx, r, [[-18, -12], [18, -12], [18, 12], [-18, 12]], CREAM, 3); K.line(ctx, r, [[-18, -12], [0, 2], [18, -12]], 2.2, INK, 0.2); dot(ctx, r, 0, 3, 4, RED); });
  const pageCoin = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.blob(ctx, r, 0, 0, 9, 9, YELLOW, 2.5); K.line(ctx, r, [[0, -5], [0, 5]], 2, INK, 0.1); });
  const tremble = (ctx, r, x, y, k) => [0, 7].forEach(d => K.line(ctx, r, [[x, y + d * (k || 1)], [x + 5 * (k || 1), y - 3 * (k || 1) + d * (k || 1)], [x + 10 * (k || 1), y + d * (k || 1)], [x + 15 * (k || 1), y - 3 * (k || 1) + d * (k || 1)]], 2.2, INK, 0.2));
  const cup = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-17, 0], [17, 0], [11, -34], [-11, -34]], col || RED, 3); K.line(ctx, r, [[-13, -8], [13, -8]], 2, INK, 0.2); });
  const censer = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-15, 0], [15, 0], [10, 16], [-10, 16]], YELLOW, 3); K.shape(ctx, r, [[-13, 0], [0, -15], [13, 0]], YELLOW, 3); [-6, 0, 6].forEach(xx => dot(ctx, r, xx, 7, 2)); });
  const paperFish = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot || 0, k || 1, () => { K.shape(ctx, r, [[-20, 0], [-6, -10], [12, -10], [22, 0], [12, 10], [-6, 10]], '#c3d4e2', 3); tri(ctx, r, [-20, 0], [-32, -9], [-30, 9], '#c3d4e2', 3); dot(ctx, r, 12, -2, 2); K.line(ctx, r, [[-4, -9], [-4, 9]], 1.5, INK, 0.1); K.line(ctx, r, [[2, -14], [10, -6]], 2.5, CREAM, 0.1); });

  // --- Page I, le Crapaud ---
  S.croassement = (ctx, r) => { paper(ctx, r);
    angel(ctx, r, 244, 84, 0.58, { shut: true, tilt: -0.22, halo: -0.3 }); angel(ctx, r, 262, 146, 0.5, { shut: true, tilt: 0.25, halo: 0.4 });
    toad(ctx, r, 96, G, 0.95, { mouth: true });
    K.blob(ctx, r, 124, 146, 32, 25, FLESH, 4); K.line(ctx, r, [[104, 144], [116, 152], [134, 152], [146, 144]], 2.2, INK, 0.3);
    [0, 1, 2].forEach(i => arc(ctx, r, 150, 116, 16 + i * 15, 22 + i * 17, -0.85, 0.85, 3, INK));
    [[212, 66], [214, 122], [270, 112]].forEach(q => tremble(ctx, r, q[0], q[1], 0.9)); };
  S.langue_rapeuse = (ctx, r) => { paper(ctx, r);
    angel(ctx, r, 250, 104, 0.92, { tilt: 0.18, halo: 0.3 });
    toad(ctx, r, 88, G, 0.95, { tongue: [128, -98], mad: true, lean: 0.05 });
    [[208, 84], [220, 96]].forEach(q => slash(ctx, r, q[0], q[1], 24, -0.6, RED));
    at(ctx, 236, 136, 0.25, 1, () => { K.shape(ctx, r, [[-12, -12], [12, -12], [12, 12], [-12, 12]], '#fffdf4', 2.5); K.shape(ctx, r, [[-6, -6], [6, -6], [6, 6], [-6, 6]], BLUE, 0); for (let i = -10; i <= 10; i += 5) { dot(ctx, r, i, -14, 1.4); dot(ctx, r, i, 14, 1.4); } }); };
  S.plat_de_l_epee = (ctx, r) => { paper(ctx, r);
    angel(ctx, r, 236, G - 20, 0.6, { shut: true, tilt: 1.45, halo: 1.2 });
    toad(ctx, r, 86, G, 0.9, { mad: true, lean: 0.06, armR: 0.28, hold: (c, rr) => sword(c, rr, 0, 0, Math.PI / 2, 0.95) });
    bang(ctx, r, 230, 146, 0.6, YELLOW); [[198, 72], [226, 66], [254, 72]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 30]], 2.5, INK, 0.3));
    [[268, 124], [204, 124]].forEach(q => spark(ctx, r, q[0], q[1], 0.8, RED)); };

  // --- Page III, le Rat ---
  S.pot_de_vin = (ctx, r) => { paper(ctx, r);
    angel(ctx, r, 246, 102, 0.92, { tilt: -0.45, halo: -0.6 });
    note(ctx, r, 272, 52, 0.8); note(ctx, r, 254, 44, 0.6, RED);
    rat(ctx, r, 132, G, 0.92, { lean: 0.18, step: 0.5, head: 0.05, armR: -0.05, hold: (c, rr) => envelope(c, rr, 18, 0, 0, 1), armL: 2.6 });
    ticket(ctx, r, 196, 170, 0.3); };
  S.trois_gobelets = (ctx, r) => { paper(ctx, r);
    K.shape(ctx, r, [[112, 148], [290, 146], [290, 158], [112, 160]], KRAFT_T, 3.5); limb(ctx, r, [[124, 158], [122, G]], 5, NIGHT); limb(ctx, r, [[278, 156], [280, G]], 5, NIGHT);
    cup(ctx, r, 148, 148, 1, RED); cup(ctx, r, 256, 148, 1, YELLOW);
    angel(ctx, r, 202, 134, 0.2, {}); cup(ctx, r, 202, 104, 1, BLUE);
    arc(ctx, r, 202, 122, 62, 34, Math.PI * 1.12, Math.PI * 1.88, 2.5, INK, [6, 7]);
    rat(ctx, r, 72, G, 0.8, { lean: 0.1, armR: -0.35, armL: 3.6, head: -0.1, mad: true }); };
  S.magot = (ctx, r) => { paper(ctx, r);
    const pile = [[92, 174], [116, 176], [140, 177], [164, 177], [188, 176], [212, 174], [236, 176], [104, 161], [128, 162], [152, 163], [176, 162], [200, 160], [224, 162], [118, 148], [142, 149], [166, 149], [190, 148], [212, 150], [134, 136], [158, 136], [182, 136], [202, 138]];
    pile.forEach((p, i) => bauble(ctx, r, p[0], p[1], 1.3 + (i % 3) * 0.12));
    rat(ctx, r, 166, 134, 0.6, { head: -0.3, armR: -0.7, hold: (c, rr) => pageCoin(c, rr, 8, 0, 1.1), armL: 3.8, holdL: (c, rr) => pageCoin(c, rr, 8, 0, 1.1) });
    note(ctx, r, 236, 62, 0.8); };

  // --- Page V, le Hibou ---
  S.imposition = (ctx, r) => { paper(ctx, r);
    owl(ctx, r, 112, G, 0.92, { wingR: 1.9, wingL: 0.6, shut: true });
    snake(ctx, r, 180, G, 0.62, { shut: true, path: [[-40, -6], [10, -8], [30, -28], [6, -50], [-6, -74], [16, -90], [40, -88]] });
    [[178, 70], [200, 62], [222, 70]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] - 12]], 2.5, YELLOW, 0.3));
    shieldPic(ctx, r, 258, 126, 0.8, BLUE); card(ctx, r, 256, 78, 0.25, 0.9, BLUE); };
  S.entre_chien_et_loup = (ctx, r) => { paper(ctx, r);
    K.shape(ctx, r, [[162, 10], [306, 10], [306, 214], [162, 214]], NIGHT, 0); K.line(ctx, r, [[162, G - 2], [298, G + 1]], 3, CREAM, 0.6);
    for (let i = 0; i < 6; i++) { const a = Math.PI + Math.PI * (i + 0.5) / 6; K.line(ctx, r, [[78 + Math.cos(a) * 32, G + Math.sin(a) * 32], [78 + Math.cos(a) * 46, G + Math.sin(a) * 46]], 3, YELLOW, 0.2); }
    K.shape(ctx, r, halfArc(78, G, 24, 24), YELLOW, 3.5);
    ctx.save(); ctx.beginPath(); ctx.rect(0, 0, 162, 224); ctx.clip(); owl(ctx, K.rnd(9), 162, G, 1.0, { wingL: 1.1 }); ctx.restore();
    ctx.save(); ctx.beginPath(); ctx.rect(162, 0, 162, 224); ctx.clip(); owl(ctx, K.rnd(9), 162, G, 1.0, { dark: true, mad: true, wingR: 1.1 }); ctx.restore();
    K.line(ctx, r, [[162, 22], [162, 206]], 2.5, INK, 0);
    [[226, 58], [258, 92], [246, 132], [272, 140]].forEach(q => spark(ctx, r, q[0], q[1], 0.6, CREAM));
    K.blob(ctx, r, 256, 62, 12, 12, CREAM, 3); K.blob(ctx, r, 262, 58, 10, 10, NIGHT, 0);
    shieldPic(ctx, r, 70, 96, 0.72, YELLOW); shieldPic(ctx, r, 250, 168, 0.66, BLUE); };
  S.couvre_feu = (ctx, r) => { paper(ctx, r, { night: true });
    at(ctx, 230, 96, 0, 1, () => { K.shape(ctx, r, [[-44, -40], [44, -40], [44, 40], [-44, 40]], PAPER, 4); K.line(ctx, r, [[0, -40], [0, 40]], 4, INK, 0.1); K.line(ctx, r, [[-44, 0], [44, 0]], 4, INK, 0.1);
      [[-22, -20, 1], [22, -20, 1], [-22, 20, 1], [22, 20, 0]].forEach(e => { if (e[2]) K.line(ctx, r, [[e[0] - 12, e[1] - 2], [e[0] - 4, e[1] + 3], [e[0] + 4, e[1] + 3], [e[0] + 12, e[1] - 2]], 3, INK, 0.2); else K.almond(ctx, r, e[0], e[1], 22, 7, RED, 0, 1, 0.5); }); });
    owl(ctx, r, 92, G, 0.86, { peck: 0.35, wingR: 0.4 });
    cierge(ctx, r, 150, G, 34, CREAM, 0); K.line(ctx, r, [[150, 144], [144, 130], [152, 118], [146, 104]], 2.5, CREAM, 0.4);
    puff(ctx, r, 126, 124, 0.38, CREAM); };

  // --- Page VII, le Serpent ---
  S.peau_de_chagrin = (ctx, r) => { paper(ctx, r);
    snake(ctx, r, 150, G, 0.95, { path: [[-60, -6], [-8, -8], [18, -26], [0, -48], [-18, -62], [-16, -88], [8, -104], [38, -100]] });
    ctx.save(); ctx.setLineDash([7, 6]); K.shape(ctx, r, [[108, 116], [138, 98], [176, 104], [190, 150], [170, 178], [124, 178], [104, 148]], null, 3); ctx.restore();
    [[74, 146, 0], [226, 146, Math.PI], [150, 64, Math.PI / 2]].forEach(q => arrowTo(ctx, r, q[0], q[1], q[2], RED, 0.8));
    shieldPic(ctx, r, 250, 88, 0.85, BLUE); };
  S.love = (ctx, r) => { paper(ctx, r);
    const sp = []; for (let i = 0; i <= 18; i++) { const a = Math.PI * 0.35 + i / 18 * Math.PI * 2, rx = 78 - i * 1.6, ry = 30 - i * 0.5; sp.push([Math.cos(a) * rx, -30 + Math.sin(a) * ry]); }
    sp.push([66, -58], [74, -84], [100, -96]);
    snake(ctx, r, 160, G, 0.9, { path: sp });
    couleuvre(ctx, r, 154, 160, 0.72, { shut: true, noTongue: true });
    [[188, 92, 0.8], [204, 78, 0.6], [216, 68, 0.45]].forEach(q => zig(ctx, r, q[0], q[1], q[2], BLUE));
    shieldPic(ctx, r, 70, 90, 0.8, BLUE); heart(ctx, r, 252, 140, 0.8, RED); };
  S.encensoir = (ctx, r) => { paper(ctx, r);
    snake(ctx, r, 92, G, 0.9, { path: [[112, -72], [88, -30], [42, -8], [-8, -8], [-32, -30], [-18, -56], [-28, -84], [-6, -100], [22, -98]] });
    K.line(ctx, r, [[193, 115], [210, 142]], 2.5, INK, 0.2); censer(ctx, r, 212, 146, 1);
    puff(ctx, r, 238, 118, 0.45, CREAM); puff(ctx, r, 256, 92, 0.55, CREAM);
    angel(ctx, r, 252, 70, 0.5, { tilt: 0.2, halo: 0.3 }); flame(ctx, r, 232, 70, 0.5); flame(ctx, r, 274, 70, 0.5); };

  // --- Page IX, le Poisson ---
  S.faux_fuyant = (ctx, r) => { paper(ctx, r);
    angel(ctx, r, 246, 100, 0.9, { tilt: -0.1 });
    arc(ctx, r, 170, 60, 60, 26, 0.2, 2.6, 3, INK); arc(ctx, r, 176, 196, 58, 24, 3.6, 5.8, 3, INK);
    fishH(ctx, r, 140, G, 0.95, { lean: 0.38, step: 1, fish: { mad: true } });
    speed(ctx, r, 84, 108, 30, 4); bang(ctx, r, 200, 120, 0.55, RED); };
  S.coin_de_peche = (ctx, r) => { paper(ctx, r);
    fishH(ctx, r, 104, G, 1.05, { out: true });
    fishBody(ctx, r, 108, 78, 0.85, -0.15, {});
    K.line(ctx, r, [[126, 72], [214, 46]], 3, INK, 0.2);
    K.line(ctx, r, [[214, 46], [226, 128]], 1.5, INK, 0.1); hook(ctx, r, 226, 134, 0.9); card(ctx, r, 226, 156, 0.15, 1.2, BLUE);
    wavy(ctx, r, 180, 286, 178, 3, BLUE, 3); };
  S.poisson_d_avril = (ctx, r) => { paper(ctx, r);
    angel(ctx, r, 238, 110, 0.9, { tilt: -0.25, halo: -0.4 });
    paperFish(ctx, r, 252, 156, 0.3, 1.5); K.shape(ctx, r, [[240, 134], [254, 130], [256, 139], [242, 143]], YELLOW, 1.8);
    fishH(ctx, r, 112, G, 0.9, { lean: 0.15, step: 0.4, fish: { mad: true, mouth: true } });
    bub(ctx, r, 172, 72, 28); bub(ctx, r, 134, 98, 7); bub(ctx, r, 148, 86, 5); };

  // --- Page XI, le Chien ---
  S.croc_jambe = (ctx, r) => { paper(ctx, r);
    angel(ctx, r, 232, 110, 0.9, { tilt: 0.7, halo: 0.9 });
    dogH(ctx, r, 128, G, 1.0, { lean: 0.12, head: 0.35, mouth: true, mad: true, tail: -0.4, paw: [[50, -16], [88, -4]] });
    bang(ctx, r, 214, 166, 0.5, RED); [[250, 58], [266, 72]].forEach(q => tremble(ctx, r, q[0], q[1], 0.8)); };
  S.battue = (ctx, r) => { paper(ctx, r);
    arc(ctx, r, 170, 140, 104, 38, 0, Math.PI * 2, 2.5, INK, [7, 7]);
    [[170, 122, -0.15], [206, 110, 0.12], [236, 128, 0.2]].forEach((a, i) => angel(ctx, r, a[0], a[1], 0.42, { tilt: a[2], shut: i === 2 }));
    [[106, 168], [134, 176], [228, 176], [256, 168]].forEach(q => pawprint(ctx, r, q[0], q[1], 0.8));
    dogH(ctx, r, 78, G - 4, 0.74, { lean: 0.15, head: 0.7, step: 1, tail: -1.4 });
    speed(ctx, r, 46, 140, 16, 3); };
  S.gueule_de_loup = (ctx, r) => { paper(ctx, r);
    K.shape(ctx, r, [[104, 140], [170, 92], [252, 64], [282, 72], [276, 100], [210, 118], [140, 146]], FLESH, 4);
    K.shape(ctx, r, [[104, 152], [140, 150], [214, 160], [280, 166], [282, 190], [220, 196], [150, 178]], FLESH, 4);
    K.shape(ctx, r, [[140, 146], [210, 118], [276, 100], [280, 166], [214, 160], [140, 150]], INK, 0);
    [[164, 132, 0.45], [196, 118, 0.38], [230, 108, 0.3], [262, 100, 0.25]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => tri(ctx, r, [-7, -2], [0, 14], [7, -2], CREAM, 2)));
    [[170, 156, 0.05], [204, 160, 0.06], [238, 163, 0.05], [266, 165, 0.03]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => tri(ctx, r, [-7, 2], [0, -14], [7, 2], CREAM, 2)));
    K.line(ctx, r, [[226, 160], [222, 136], [230, 112]], 3, GREEN, 0.3); K.shape(ctx, r, [[222, 142], [206, 134], [214, 148]], GREEN, 2);
    [[230, 108, RED], [220, 122, YELLOW], [238, 124, RED]].forEach(q => { K.blob(ctx, r, q[0], q[1], 8, 7, q[2], 2.5); K.line(ctx, r, [[q[0] - 3, q[1] + 2], [q[0] + 4, q[1] + 2]], 1.6, INK, 0.1); });
    dogH(ctx, r, 70, G, 0.66, { head: -0.15, mouth: true, mad: true, tail: -1.2 }); };
  const KRAFT_T = '#c9a66b';

  // --- Le Hibou en Ombre (Loïc, 24 décembre : « quand le hibou passe en forme d'ombre, que la DA des cartes qui sont affectées soit
  // changée aussi ») : chaque carte que l'Ombre change a sa deuxième image, <id>_ombre. Même idée que l'image de jour, retournée en coup :
  // papier violet, hibou noir aux yeux rouges, et c'est l'ange qui prend. Ce qui protégeait (aile, auréole, sablier, panier) sert d'arme. ---
  const VIOLET = '#5a3f96', LILAC = '#c9b8ea';
  const dusk = (ctx, r) => { paper(ctx, r, { shade: true }); [[46, 0.8], [276, 0.6]].forEach(q => at(ctx, q[0], G - 2, 0, q[1], () => K.shape(ctx, r, [[-34, 2], [-22, -9], [-6, -3], [8, -12], [24, -4], [36, 2]], SHADE, 0))); };
  const dark = (ctx, r, x, y, k, o) => owl(ctx, r, x, y, k, Object.assign({ dark: true, mad: true }, o));
  const hurt = (ctx, r, x, y, k, o) => angel(ctx, r, Math.min(x, 252), y, k, Object.assign({ shut: true, tilt: 0.34, halo: 0.7 }, o));
  const quill = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot, k || 1, () => { K.shape(ctx, r, [[-26, 0], [-10, -8], [14, -6], [32, 0], [14, 6], [-10, 8]], SHADE, 3); K.line(ctx, r, [[-22, 0], [20, 0]], 2, LILAC, 0.1); });
  const blackMoon = (ctx, r, x, y, k) => { for (let i = 0; i < 10; i++) { const a = i / 10 * Math.PI * 2 + 0.2; K.line(ctx, r, [[x + Math.cos(a) * 21 * k, y + Math.sin(a) * 21 * k], [x + Math.cos(a) * 31 * k, y + Math.sin(a) * 31 * k]], 3, YELLOW, 0.2); } K.blob(ctx, r, x, y, 17 * k, 17 * k, INK, 3); };
  const violetFlame = (ctx, r, x, y, k) => { K.shape(ctx, r, [[x - 9 * k, y], [x - 11 * k, y - 12 * k], [x - 4 * k, y - 8 * k], [x, y - 26 * k], [x + 6 * k, y - 10 * k], [x + 11 * k, y - 14 * k], [x + 9 * k, y]], VIOLET, 3); K.shape(ctx, r, [[x - 4 * k, y - 1], [x, y - 13 * k], [x + 4 * k, y - 1]], LILAC, 0); };
  const blackWord = (ctx, r, x, y, k) => at(ctx, x, y, 0, k || 1, () => { K.shape(ctx, r, [[-16, -11], [-6, -9], [0, -15], [6, -9], [16, -11], [14, 0], [18, 7], [2, 7], [-6, 16], [-5, 7], [-18, 7], [-14, 0]], INK, 2.5); [-7, 0, 7].forEach(xx => dot(ctx, r, xx, -1, 2.1, RED)); });
  const nail = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot, k || 1, () => { tri(ctx, r, [-20, -4], [22, 0], [-20, 4], INK, 1); K.line(ctx, r, [[-21, -9], [-21, 9]], 5, INK, 0.1); });

  S.coup_d_aile_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 254, 104, 0.88, { tilt: 0.62, halo: 1 }); dark(ctx, r, 112, G, 0.88, { wingR: 1.6, wingL: 0.9, lean: 0.1 }); bang(ctx, r, 206, 104, 1.05, RED); quill(ctx, r, 170, 54, -0.5, 0.5); quill(ctx, r, 206, 158, 0.6, 0.5); };
  S.aile_repliee_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 256, 108, 0.86); dark(ctx, r, 96, G, 0.92, { wingR: 1.5 }); [[178, 62, 0.2], [186, 104, 0.02], [176, 146, -0.2]].forEach(q => quill(ctx, r, q[0], q[1], q[2], 0.95)); bang(ctx, r, 226, 104, 0.5, RED); };
  S.eclipse_ombre = (ctx, r) => { dusk(ctx, r); blackMoon(ctx, r, 74, 62, 1.15); hurt(ctx, r, 258, 106, 0.88); dark(ctx, r, 134, G, 0.86, { lean: 0.42, peck: 0.5, wingL: 0.9, wingR: -0.2 }); bang(ctx, r, 216, 100, 0.95, RED); };
  S.ombre_portee_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 166, 112, 0.8, { tilt: 0, halo: 0 }); flip(ctx, 258, G, 0.84, () => owl(ctx, r, 0, 0, 1, { dark: true, mad: true, lean: 0.34, peck: 0.4, wingL: 0.7 })); dark(ctx, r, 72, G, 0.84, { lean: 0.34, peck: 0.4, wingL: 0.7 }); bang(ctx, r, 138, 100, 0.65, RED); bang(ctx, r, 194, 100, 0.65, RED); };
  S.benediction_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 240, 118, 0.86, { tilt: 0, noHalo: true }); dark(ctx, r, 96, G, 0.9, { wingR: 1.9 }); K.line(ctx, r, K.ellipsePts(240, 74, 40, 12, 16).concat([[280, 74]]), 11, INK, 0.3); K.line(ctx, r, K.ellipsePts(240, 74, 40, 12, 16).concat([[280, 74]]), 4, VIOLET, 0.3); bang(ctx, r, 240, 92, 0.8, RED); [[196, 44], [240, 32], [282, 44]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 14]], 4, INK, 0.3)); };
  S.regard_percant_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 258, 102, 0.86, { tilt: 0.4 }); dark(ctx, r, 98, G, 0.92, {}); [[84, 92], [112, 92]].forEach(e => K.shape(ctx, r, [[e[0] + 8, e[1] - 5], [244, 90], [244, 108], [e[0] + 8, e[1] + 5]], RED, 2.5)); bang(ctx, r, 240, 100, 0.85, YELLOW); };
  S.clair_obscur_ombre = (ctx, r) => { paper(ctx, r, { shade: true });
    K.shape(ctx, r, [[162, 10], [306, 10], [306, 214], [162, 214]], PAPER, 0); K.line(ctx, r, [[162, G - 2], [298, G + 1]], 3, INK, 0.6);
    ctx.save(); ctx.beginPath(); ctx.rect(0, 0, 162, 224); ctx.clip(); dark(ctx, K.rnd(5), 162, G, 1.02, { wingL: 1.2 }); ctx.restore();
    ctx.save(); ctx.beginPath(); ctx.rect(162, 0, 162, 224); ctx.clip(); owl(ctx, K.rnd(5), 162, G, 1.02, { wingR: 1.5, shut: true }); ctx.restore();
    K.line(ctx, r, [[162, 22], [162, 206]], 2.5, INK, 0); [[72, 92, 2.6], [58, 122, 3.0], [82, 62, 2.3]].forEach(q => quill(ctx, r, q[0], q[1], q[2], 0.55)); ring(ctx, r, 244, 58, 0, 1.3); };
  S.office_des_tenebres_ombre = (ctx, r) => { dusk(ctx, r); [[70, 128, -0.3], [254, 128, 0.3]].forEach(a => hurt(ctx, r, a[0], a[1], 0.62, { tilt: a[2], halo: a[2] * 2 }));
    dark(ctx, r, 162, G - 22, 0.9, { wingL: 1.3, wingR: 1.3 });
    K.shape(ctx, r, [[118, 150], [162, 158], [206, 150], [206, 182], [162, 190], [118, 182]], INK, 3.5); K.line(ctx, r, [[162, 160], [162, 188]], 2.5, LILAC, 0.1);
    [[128, 162, 154, 166], [128, 172, 154, 176], [170, 166, 196, 162], [170, 176, 196, 172]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[2], q[3]]], 1.8, RED, 0.2));
    bang(ctx, r, 90, 116, 0.6, RED); bang(ctx, r, 234, 116, 0.6, RED); };
  S.coup_de_bec_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 256, 108, 0.9, { tilt: 0.5, halo: 0.9 }); dark(ctx, r, 118, G, 0.94, { lean: 0.46, peck: 0.55, wingL: 1.1, wingR: -0.2 }); bang(ctx, r, 214, 104, 1, RED); [[58, 78, 0.6], [80, 50, 0.3]].forEach(q => quill(ctx, r, q[0], q[1], q[2], 0.45)); };
  S.serres_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 230, 154, 0.74, { tilt: 0.2, noHalo: true }); at(ctx, 192, 124, -0.5, 0.68, () => { dark(ctx, r, 0, 0, 1, { wingL: 1.9, wingR: 1.9 }); [[-14, 0], [14, 0]].forEach(f => [-9, 0, 9].forEach(d => tri(ctx, r, [f[0] + d - 5, 0], [f[0] + d + 5, 0], [f[0] + d * 1.6, 34], YELLOW, 2.5))); }); bang(ctx, r, 218, 142, 0.6, RED); at(ctx, 264, 104, 0.6, 1, () => ring(ctx, r, 0, 0, 0, 0.9)); };
  S.patience_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 256, 112, 0.86); dark(ctx, r, 100, G, 0.92, { wingR: 1.6 }); at(ctx, 198, 118, 1.0, 1, () => hourglass(ctx, r, 0, 22, 1.25)); bang(ctx, r, 226, 94, 0.75, RED); [[196, 146], [210, 154], [188, 160], [204, 168], [222, 164]].forEach(q => dot(ctx, r, q[0], q[1], 3, YELLOW)); };
  S.vigile_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 260, 118, 0.84, { tilt: 0.4 }); dark(ctx, r, 100, G, 0.92, { wingR: 1.8, wingL: 0.3 }); K.line(ctx, r, [[166, 76], [186, 74]], 3.5, INK, 0.2); at(ctx, 186, 74, -0.5, 1.15, () => { K.line(ctx, r, [[0, 0], [0, 22]], 3, INK, 0.1); K.shape(ctx, r, [[-13, 24], [13, 24], [16, 58], [-16, 58]], LILAC, 3); violetFlame(ctx, r, 0, 56, 0.95); K.line(ctx, r, [[-16, 23], [16, 23]], 5, INK, 0.1); K.line(ctx, r, [[-19, 58], [19, 58]], 5, INK, 0.1); }); bang(ctx, r, 232, 106, 0.7, RED); };
  S.cierge_rouge_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 262, 102, 0.86, { tilt: 0.42 }); dark(ctx, r, 100, G, 0.92, { wingR: 1.5, lean: 0.08 }); at(ctx, 146, 112, 1.42, 1, () => { K.shape(ctx, r, [[-8, 14], [-8, -58], [8, -58], [8, 14]], RED, 3.5); flame(ctx, r, 0, -58, 1.35); }); bang(ctx, r, 240, 96, 0.55, YELLOW); };
  S.dernier_mot_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 262, 116, 0.84, { tilt: 0.5, halo: 0.9 }); dark(ctx, r, 98, G, 0.96, { wingR: 0.5, wingL: 0.5, peck: 0.12 }); blackWord(ctx, r, 188, 92, 2.5); bang(ctx, r, 238, 104, 0.55, RED); };
  S.cierge_noir_ombre = (ctx, r) => { dusk(ctx, r); violetFlame(ctx, r, 226, G - 26, 4.6); hurt(ctx, r, 226, 112, 0.7, { tilt: 0.15 }); cierge(ctx, r, 226, G, 24, INK, 0); dark(ctx, r, 98, G, 0.9, { lean: 0.06, wingR: 1.2, wingL: 0.6 }); };
  S.longue_veille_ombre = (ctx, r) => { dusk(ctx, r); [120 + 40, 194, 228].forEach(x => K.blob(ctx, r, x, 48, 11, 11, INK, 3)); hurt(ctx, r, 244, 122, 0.84, { tilt: 0.2 }); dark(ctx, r, 94, G, 0.9, { wingR: 1.2 }); limb(ctx, r, [[118, 134], [266, 115]], 4.5, INK); at(ctx, 266, 115, -0.12, 1, () => tri(ctx, r, [0, -8], [22, 0], [0, 8], RED, 3)); bang(ctx, r, 226, 120, 0.6, RED); };
  S.procession_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 262, 112, 0.86, { tilt: 0.45 }); dark(ctx, r, 84, G, 0.88, { wingR: 1.7, wingL: 0.3 }); [[158, 66, INK], [150, 106, CREAM], [158, 146, RED]].forEach((q, i) => at(ctx, q[0], q[1], Math.PI / 2 + (1 - i) * 0.22, 0.95, () => { K.shape(ctx, r, [[-7, 22], [-7, -22], [7, -22], [7, 22]], q[2], 3); violetFlame(ctx, r, 0, -23, 0.95); })); bang(ctx, r, 232, 106, 0.55, RED); };
  S.confession_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 240, 104, 0.96, { tilt: 0.1, halo: 0.3 }); dark(ctx, r, 92, G, 0.92, { wingR: 1.45 }); at(ctx, 240, 112, 0.12, 1, () => { K.shape(ctx, r, [[-24, -26], [24, -26], [24, 26], [-24, 26]], CREAM, 3.5); [-14, -4, 6].forEach(yy => K.line(ctx, r, [[-16, yy], [16, yy]], 2, INK, 0.2)); K.line(ctx, r, [[-14, 17], [14, 17]], 3, RED, 0.4); }); quill(ctx, r, 188, 96, 0.14, 1.2); drop(ctx, r, 240, 156, 0.9, RED); };
  S.sermon_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 262, 112, 0.84, { tilt: 0.4 }); dark(ctx, r, 100, G, 0.9, { wingR: 1.7, wingL: 0.4 }); K.shape(ctx, r, [[72, G], [78, G - 40], [132, G - 40], [138, G]], VIOLET, 3.5); K.shape(ctx, r, [[76, G - 52], [104, G - 46], [134, G - 52], [134, G - 40], [76, G - 40]], INK, 3); K.line(ctx, r, [[104, G - 46], [104, G - 40]], 2, LILAC, 0.1); blackWord(ctx, r, 194, 66, 1.25); blackWord(ctx, r, 200, 128, 1.25); bang(ctx, r, 238, 98, 0.55, RED); };
  S.onction_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 238, 128, 0.84, { tilt: 0.05, noHalo: true }); dark(ctx, r, 96, G, 0.9, { wingR: 1.8 }); flask(ctx, r, 180, 60, 2.1, 1.1, INK); K.shape(ctx, r, [[198, 78], [214, 76], [246, 84], [262, 104], [258, 126], [250, 112], [244, 136], [234, 114], [226, 144], [216, 114], [208, 120], [210, 98]], INK, 2); [[214, 160], [246, 158]].forEach(q => drop(ctx, r, q[0], q[1], 0.9, INK)); };
  S.penitence_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 250, 128, 0.86, { tilt: 0.4 }); dark(ctx, r, 100, G, 0.92, { wingR: 1.8, lean: 0.12 }); K.line(ctx, r, [[140, 84], [170, 44], [214, 50], [236, 88], [252, 112]], 7, INK, 0.4); [[190, 44], [222, 64], [242, 98]].forEach(q => tri(ctx, r, [q[0] - 5, q[1] - 4], [q[0] + 7, q[1] - 13], [q[0] + 5, q[1] + 3], RED, 1.5)); bang(ctx, r, 246, 114, 0.85, RED); blackWord(ctx, r, 196, 152, 0.9); };
  S.prendre_sur_soi_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 262, 104, 0.84, { tilt: 0.4 }); at(ctx, 64, G, 0, 0.42, () => toad(ctx, r, 0, 0, 1, { back: true })); dark(ctx, r, 124, G, 0.88, { wingR: 1.55 }); [[188, 76, 0.14], [196, 104, 0], [188, 132, -0.14]].forEach(q => nail(ctx, r, q[0], q[1], q[2], 0.95)); bang(ctx, r, 236, 102, 0.6, RED); };
  S.denier_du_culte_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 264, 116, 0.84, { tilt: 0.45 }); dark(ctx, r, 90, G, 0.9, { wingR: 1.6 }); at(ctx, 156, 88, 1.0, 0.85, () => { K.shape(ctx, r, [[-34, -14], [34, -14], [26, 20], [-26, 20]], YELLOW, 3.5); [[-20, 4], [0, 4], [20, 4]].forEach(q => K.line(ctx, r, [[q[0], -12], [q[0] * 0.8, 18]], 2, INK, 0.2)); }); [[190, 78, 0.2], [196, 104, 0.5], [214, 92, 0.3], [212, 124, 0.7], [232, 112, 0.5]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => K.almond(ctx, r, 0, 0, 20, 11, RED, 0, 1, 1))); bang(ctx, r, 244, 98, 0.5, YELLOW); };
  S.silence_rangs_ombre = (ctx, r) => { dusk(ctx, r); angel(ctx, r, 246, 106, 1.0, { tilt: 0.05, shut: true, halo: 0.2 }); K.shape(ctx, r, [[214, 96], [278, 100], [278, 118], [214, 114]], INK, 2); K.shape(ctx, r, [[276, 104], [296, 92], [290, 108], [300, 120], [276, 114]], INK, 2); dark(ctx, r, 104, G, 0.96, { wingR: 1.35 }); [[172, 68], [204, 62]].forEach(q => { note(ctx, r, q[0], q[1], 0.9); cross(ctx, r, q[0] + 4, q[1] - 8, 1.1, RED); }); };
  S.dies_irae_ombre = (ctx, r) => { dusk(ctx, r); [[66, 140, -0.45], [258, 140, 0.45]].forEach(a => { hurt(ctx, r, a[0], a[1], 0.62, { tilt: a[2], noHalo: true }); at(ctx, a[0], 72, a[2] * 0.4, 1.25, () => K.shape(ctx, r, [[4, -40], [-12, -4], [-1, -4], [-8, 36], [14, -12], [2, -12], [12, -40]], RED, 3)); bang(ctx, r, a[0], 116, 0.75, YELLOW); }); dark(ctx, r, 162, G, 1.0, { wingL: 1.9, wingR: 1.9 }); };
  S.grand_pardon_ombre = (ctx, r) => { dusk(ctx, r); for (let i = 0; i < 9; i++) { const a = -Math.PI * (0.05 + 0.9 * i / 8); K.line(ctx, r, [[162 + Math.cos(a) * 66, 110 + Math.sin(a) * 58], [162 + Math.cos(a) * 124, 110 + Math.sin(a) * 100]], 6, INK, 0.2); } [[70, 138, -0.35], [254, 138, 0.35]].forEach(a => { hurt(ctx, r, a[0], a[1], 0.64, { tilt: a[2], halo: a[2] * 2 }); bang(ctx, r, a[0] - a[2] * 56, 124, 0.6, RED); }); dark(ctx, r, 162, G, 0.94, { wingL: 1.35, wingR: 1.35 }); };
  S.nuit_gardee_ombre = (ctx, r) => { dusk(ctx, r); at(ctx, 66, G, 0, 0.42, () => toad(ctx, r, 0, 0, 1, { back: true, squash: 0.6 })); zig(ctx, r, 66, 122, 0.9); zig(ctx, r, 78, 106, 0.7); K.blob(ctx, r, 66, 54, 15, 15, INK, 3); hurt(ctx, r, 260, 112, 0.84, { tilt: 0.45 }); dark(ctx, r, 134, G, 0.92, { wingR: 1.5 }); limb(ctx, r, [[150, 134], [236, 92]], 3.5, YELLOW); at(ctx, 228, 96, -0.45, 1, () => { K.line(ctx, r, [[0, -13], [0, 13]], 7, INK, 0.1); K.line(ctx, r, [[0, -13], [0, 13]], 3, YELLOW, 0.1); }); bang(ctx, r, 244, 92, 0.6, RED); };
  S.ombre_de_l_aveu_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 244, 118, 0.92, { tilt: 0.12 }); [[232, 136], [250, 142]].forEach(q => drop(ctx, r, q[0], q[1], 0.8, RED)); dark(ctx, r, 112, G, 1.04, { lean: 0.3, peck: 0.3, wingR: 0.5, wingL: 0.4 }); [[196, 66, 1.05], [232, 58, 0.9], [264, 70, 0.8]].forEach(q => blackWord(ctx, r, q[0], q[1], q[2])); };
  S.meche_noire_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 258, 108, 0.86, { tilt: 0.4 }); dark(ctx, r, 98, G, 0.92, { wingR: 1.6 }); K.line(ctx, r, [[142, 104], [166, 78], [188, 112], [212, 82], [234, 100]], 7, INK, 0.5); violetFlame(ctx, r, 236, 110, 1.7); };
  S.psaume_par_coeur_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 262, 110, 0.86, { tilt: 0.42 }); dark(ctx, r, 98, G, 0.94, { wingR: -0.9, wingL: 0.5 }); heart(ctx, r, 110, G - 56, 0.95, RED); [[166, 76, 1.2], [188, 116, 1.35], [206, 78, 1.35], [218, 142, 1.2]].forEach(q => note(ctx, r, q[0], q[1], q[2])); bang(ctx, r, 236, 102, 0.6, RED); };
  S.imposition_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 214, 142, 0.86, { tilt: 0, noHalo: true }); dark(ctx, r, 112, G, 1.0, { wingR: 1.45, wingL: 0.5 }); bang(ctx, r, 214, 112, 0.7, RED); [[178, 72], [234, 84]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + (q[0] > 200 ? 9 : -4), q[1] - 13]], 3.5, INK, 0.3)); card(ctx, r, 264, 76, 0.25, 0.95, VIOLET); };
  S.entre_chien_et_loup_ombre = (ctx, r) => { dusk(ctx, r); for (let i = 0; i < 7; i++) { const a = Math.PI + Math.PI * (i + 0.5) / 7; K.line(ctx, r, [[246 + Math.cos(a) * 62, G + Math.sin(a) * 62], [246 + Math.cos(a) * 84, G + Math.sin(a) * 84]], 4, YELLOW, 0.2); } K.shape(ctx, r, halfArc(246, G, 52, 52), YELLOW, 3.5); hurt(ctx, r, 248, 112, 0.8, { tilt: 0.3 }); dark(ctx, r, 104, G, 0.94, { wingR: 1.5, wingL: 0.7 }); bang(ctx, r, 208, 108, 0.8, RED); };
  // Les Atouts, que n'importe quel héros peut jouer : dans la main du Hibou en Ombre, c'est lui qu'on voit
  S.atout_braise_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 252, 112, 0.86, { tilt: 0.42 }); dark(ctx, r, 98, G, 0.92, { wingR: 1.7 }); dashed(ctx, r, [[146, 90], [172, 58], [204, 62], [222, 84]]); bang(ctx, r, 226, 98, 0.95, YELLOW); ember(ctx, r, 224, 98, 1.35); [[196, 128], [184, 104]].forEach(q => spark(ctx, r, q[0], q[1], 0.7, YELLOW)); };
  S.atout_transfusion_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 244, 116, 0.9, { tilt: 0.2, halo: 0.4 }); dark(ctx, r, 96, G, 0.92, { wingR: 1.2 }); limb(ctx, r, [[226, 124], [204, 156], [168, 152], [146, 122]], 5, RED); [[186, 170], [204, 174]].forEach(q => drop(ctx, r, q[0], q[1], 0.6, RED)); heart(ctx, r, 178, 72, 1.15, INK); arrowTo(ctx, r, 178, 112, Math.PI, RED, 0.8); };
  S.bouc_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 250, 116, 0.88, { tilt: 0.55, halo: 0.9 }); dark(ctx, r, 108, G, 0.9, { lean: 0.42, peck: 0.3, wingL: 1.2, wingR: -0.1 });
    at(ctx, 108, G, 0.42, 0.9, () => at(ctx, 0, -96, 0.3, 1, () => [-1, 1].forEach(sd => K.shape(ctx, r, [[sd * 16, -30], [sd * 38, -52], [sd * 32, -86], [sd * 20, -58], [sd * 6, -36]], KR, 3.5))));
    bang(ctx, r, 214, 84, 0.95, RED); speed(ctx, r, 50, 150, 20, 3); };
  S.courte_paille_ombre = (ctx, r) => { dusk(ctx, r); hurt(ctx, r, 250, 112, 0.9, { tilt: 0.3 }); dark(ctx, r, 96, G, 0.92, { wingR: 1.55 }); [[172, 62, 0.42, 58], [178, 108, 0.02, 44], [172, 152, -0.38, 58]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => { K.line(ctx, r, [[0, 0], [q[3], 0]], 7.5, INK, 0.2); K.line(ctx, r, [[0, 0], [q[3], 0]], 4, YELLOW, 0.2); })); bang(ctx, r, 230, 106, 0.65, RED); };
  S.unisson_ombre = (ctx, r) => { dusk(ctx, r); bang(ctx, r, 180, 108, 1.7, RED); hurt(ctx, r, 180, 108, 0.7, { tilt: 0, halo: 0.5 }); dark(ctx, r, 84, G, 0.78, { lean: 0.3, peck: 0.4, wingL: 0.9 });
    flip(ctx, 262, 92, 0.38, () => toad(ctx, r, 0, 0, 1, { tongue: [128, -20], mad: true })); flip(ctx, 262, G, 0.44, () => rat(ctx, r, 0, 0, 1, { lean: 0.3, step: 1, armR: -0.1, hold: knife, armL: 2.4, mad: true })); };
  // ---------- Les cartes de « La prison de Guantanamen » (24 décembre) : le prisonnier joue depuis sa cellule, en pyjama rayé ----------
  // des barreaux de fer, du haut au bas de la vignette ; xs : leurs milieux
  const barreaux = (ctx, r, xs, y0, y1) => { K.line(ctx, r, [[xs[0] - 12, y0 + 12], [xs[xs.length - 1] + 12, y0 + 10]], 9, INK, 0.4); K.line(ctx, r, [[xs[0] - 10, y0 + 12], [xs[xs.length - 1] + 10, y0 + 10]], 4, GREYM, 0.4);
    xs.forEach(x => { limb(ctx, r, [[x, y0], [x + 1, y1]], 6, GREYM); K.line(ctx, r, [[x - 1.5, y0 + 6], [x - 0.5, y1 - 6]], 1.6, CREAM, 0.1); }); };
  // le prisonnier derrière ses barreaux, mais le museau et le bras dehors : tout ce qui est au-dessus de y0 (ou dans hors) passe devant le fer
  const dehors = (ctx, r, hors, bars, hero) => { const zone = c => { c.beginPath(); hors.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); };
    hero(K.rnd(23)); bars(); ctx.save(); zone(ctx); ctx.clip(); hero(K.rnd(23)); ctx.restore(); };
  // Assiette Volante : le Rat sort le museau et le bras entre deux barreaux et lance son assiette ; elle file comme une soucoupe et décoiffe l'auréole.
  S.assiette_volante = (ctx, r) => { paper(ctx, r);
    dehors(ctx, r, [[92, 20], [180, 20], [180, 142], [106, 142], [101, 118], [92, 104]], () => barreaux(ctx, r, [54, 84, 114], 30, G + 6),
      q => rat(ctx, q, 78, G, 0.88, { raye: true, lean: 0.1, armR: -0.3, armL: 2.5, head: -0.04 }));
    angel(ctx, r, 244, 124, 0.76, { tilt: 0.22, noHalo: true, shut: true });
    at(ctx, 266, 66, 0.75, 1, () => K.line(ctx, r, K.ellipsePts(0, 0, 16, 5.2, 14).concat([[16, 0]]), 4, YELLOW, 0.2)); K.line(ctx, r, [[250, 82], [256, 76]], 2.2, INK, 0.1); K.line(ctx, r, [[262, 88], [268, 83]], 2.2, INK, 0.1);
    speed(ctx, r, 166, 92, 26, 3, -0.1);
    at(ctx, 196, 88, -0.12, 1, () => { K.blob(ctx, r, 0, 4, 28, 8.5, GREYM, 3); K.blob(ctx, r, 0, 0, 28, 8.5, CREAM, 3); K.blob(ctx, r, 0, -1.5, 15, 4, null, 2); });
    [[178, 70, 0], [192, 62, 1], [208, 66, 0]].forEach(q => K.blob(ctx, r, q[0], q[1], 4, 4, q[2] ? RED : GREEN, 2));
    bang(ctx, r, 226, 96, 0.55, YELLOW); };
  // Concert de Barreaux : le Crapaud frotte sa tasse de fer contre les barreaux, l'air d'un grand chef d'orchestre ; à chaque note, un bouclier.
  S.concert_de_barreaux = (ctx, r) => { paper(ctx, r);
    toad(ctx, r, 90, G, 0.86, { raye: true, armR: -0.7, mouth: true, crown: -0.14 });
    barreaux(ctx, r, [52, 91, 130, 169], 30, G + 6);
    at(ctx, 151, 116, -0.35, 1, () => { K.line(ctx, r, [[-11, -8], [-21, -5], [-20, 6], [-10, 7]], 3, INK, 0.2); K.shape(ctx, r, [[-12, -13], [13, -13], [11, 13], [-10, 13]], GREYM, 3.2); K.line(ctx, r, [[-11, -7], [12, -7]], 2, INK, 0.1); });
    [[178, 12, 0.5], [178, 20, 0.6], [178, 28, 0.68]].forEach(q => arc(ctx, r, q[0] - 4, 114, q[1], q[1], -q[2], q[2], 2.8, INK));
    shieldPic(ctx, r, 236, 66, 0.86, BLUE); shieldPic(ctx, r, 262, 112, 0.78, BLUE); shieldPic(ctx, r, 228, 142, 0.7, BLUE);
    note(ctx, r, 208, 74, 0.9, INK); note(ctx, r, 236, 116, 0.8, INK); note(ctx, r, 262, 70, 0.8, INK); };
  // Le Parloir : une vitre entre deux combinés ; le Hibou en pyjama souffle un plan, l'énergie passe la vitre, le Serpent écoute.
  const combine = (ctx, r, x, y, rot, k) => at(ctx, x, y, rot, k || 1, () => { K.line(ctx, r, [[0, -17], [-6, 0], [0, 17]], 10, INK, 0.2); K.line(ctx, r, [[0, -17], [-6, 0], [0, 17]], 4.5, RED, 0.2); [-19, 19].forEach(yy => { K.shape(ctx, r, [[-6, yy - 7], [10, yy - 6], [10, yy + 6], [-6, yy + 7]], RED, 3); }); });
  const fil = (ctx, r, a, b, n) => { const pts = []; for (let i = 0; i <= n * 6; i++) { const t = i / (n * 6), g = i / 6 * Math.PI * 2; pts.push([a[0] + (b[0] - a[0]) * t + Math.cos(g) * 4, a[1] + (b[1] - a[1]) * t + Math.sin(g) * 3 + Math.sin(t * Math.PI) * 10]); } K.line(ctx, r, pts, 2.2, INK, 0.1); };
  S.parloir = (ctx, r) => { paper(ctx, r);
    owl(ctx, r, 82, G, 0.84, { raye: true, wingR: 1.05, wingL: 0.1, peck: 0.1 });
    flip(ctx, 250, G, 0.8, () => snake(ctx, r, 0, 0, 1, { noTongue: true }));
    K.shape(ctx, r, [[40, G - 20], [286, G - 20], [286, G - 9], [40, G - 9]], YELLOW, 3);
    K.shape(ctx, r, [[156, 36], [176, 36], [176, G - 20], [156, G - 20]], '#c9dbe2', 3.2); [[52, 66], [128, 142]].forEach(q => K.line(ctx, r, [[161, q[1]], [171, q[0]]], 2.2, CREAM, 0.1));
    fil(ctx, r, [128, 116], [148, G - 24], 6); fil(ctx, r, [206, 128], [186, G - 24], 5);
    combine(ctx, r, 126, 98, 0.12, 0.9); combine(ctx, r, 220, 121, -Math.PI / 2 + 0.06, 0.86);
    orb(ctx, r, 166, 98, 1.15); };

  // les outils et les scènes, pour cardchats.js (les mêmes cartes, jouées par des chats)
  window.cardArtKit = { S, G, NIGHT, PAPER, DUSK, KR, SHADE, WATER, GLASS, at, limb, dot, tri, paper, speed, bang, slash, drop, flame, shieldPic, angel, arm, raye, rayeLimb, knife, bauble, ticket, card, ring,
    spear, note, wheel, omen, arrowTo, zig, arc, spark, flip, hourglass, candle, heart, orb, feather, flask, cauldron, bolt, aveu, gift, lantern, cross, puff, sword, cierge, anvil, lily, sack, crown,
    coin, bub, bone, wavy, dashed, ember, omenEye: eyeWheel, minis, noOrb, stone, envelope, cup, censer, rat, toad, owl, snake, melch, fishBody, fishH, dogH, taupe };
  window.cardArtNames = Object.keys(S);
  window.drawCardArt = function (ctx, id, seed) { const f = S[id]; if (!f) return false; ctx.save(); f(ctx, K.rnd(seed || 41)); ctx.restore(); K.shape(ctx, K.rnd(77), FRAME, null, 4.5); return true; };
  window.cardArtSize = [W, H];
})();
