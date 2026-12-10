// Atelier des cinématiques : les acteurs. Ce sont les marionnettes des illustrations de cartes (cardart.js),
// redessinées avec le trait stable du moteur et plus d'articulations : regard, paupières, écrasement, cornes, pas.
// Chaque acteur : A.nom(x, y, u, o) : (x, y) = ses pieds à l'écran, u = sa taille (1 = la taille des illustrations), o = sa pose.
// Poses communes : flip (regarde à gauche), lean, sq (écrasé > 0, étiré < 0), dy (saut, en unités), rot, spin, alpha,
// blink (0..1), look [dx, dy], happy, xx (yeux en croix), wide, mad, demon (0..1 : la forme possédée), grey (0..1 : sans couleur).
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, INK = C.INK, NIGHT = C.NIGHT, PAPER = C.PAPER;
  const { shape, blob, line, limb, dot, tri, at, ell, mixc, begin, E, clamp, lerp, TAU, almond, disc } = CN;
  const A = CN.A = {};
  const BASE = { RED: C.RED, BLUE: C.BLUE, GREEN: C.GREEN, FLESH: C.FLESH, YELLOW: C.YELLOW, CREAM: C.CREAM, NIGHT: C.NIGHT };
  const DEMON = { RED: '#5a2733', BLUE: '#2f2838', GREEN: '#3d3448', FLESH: '#6f6878', YELLOW: '#a8843c', CREAM: '#b9b0a6', NIGHT: '#2a2730' };
  const GREY = { RED: '#b9ae9a', BLUE: '#a39c90', GREEN: '#b0a995', FLESH: '#ded3ba', YELLOW: '#d6cbb0', CREAM: '#ece2c8', NIGHT: '#8b8680' };
  function pal(o) {
    const d = o.demon || 0, g = o.grey || 0; if (!d && !g) return BASE; const P = {};
    for (const k in BASE) { let c = BASE[k]; if (d) c = mixc(c, DEMON[k], clamp(d, 0, 1)); if (g) c = mixc(c, GREY[k], clamp(g, 0, 1)); P[k] = c; }
    return P;
  }
  A.pal = pal; A.BASE = BASE; A.DEMON = DEMON;
  // pose un personnage sur ses pieds
  function place(x, y, u, o, fn) {
    const c = G.ctx, ou = G.u; c.save(); c.translate(x, y - (o.dy || 0) * u);
    if (o.rot) c.rotate(o.rot);
    if (o.flip === true || o.flip < 0) c.scale(-1, 1);
    if (o.spin) { c.translate(0, -(o.pivot || 60) * u); c.rotate(o.spin); c.translate(0, (o.pivot || 60) * u); }
    const q = o.sq || 0; if (q) c.scale(1 + q * 0.55, 1 - q);
    if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    G.u = u; try { fn(); } finally { G.u = ou; c.restore(); }
  }
  A.place = place;
  function arm(x, y, ang, len, col, hand, hold, w) {
    const ex = x + Math.cos(ang) * len, ey = y + Math.sin(ang) * len;
    limb([[x, y], [ex, ey]], w || 7, col); blob(ex, ey, 5.5, 5.5, hand, 2.5, 12);
    if (hold) at(ex, ey, ang, 1, hold);
  }
  // jambe à genou : le genou plie vers l'avant quand le pied se rapproche de la hanche
  function leg(hip, foot, col, w, full) {
    const dx = foot[0] - hip[0], dy = foot[1] - hip[1], L = Math.hypot(dx, dy) || 1; full = full || 33;
    const k = Math.sqrt(Math.max(0, full * full - L * L)) * 0.5;
    let nx = dy / L, ny = -dx / L; if (nx < 0) { nx = -nx; ny = -ny; }
    limb(k < 1.5 ? [hip, foot] : [hip, [(hip[0] + foot[0]) / 2 + nx * k, (hip[1] + foot[1]) / 2 + ny * k], foot], w || 7, col);
  }
  // œil rond des héros
  function eye(x, y, r, iris, o, lw) {
    const b = o.blink || 0, lk = o.look || [0, 0];
    if (o.xx) { line([[x - r * 0.75, y - r * 0.75], [x + r * 0.75, y + r * 0.75]], 3, INK, 0.3); line([[x + r * 0.75, y - r * 0.75], [x - r * 0.75, y + r * 0.75]], 3, INK, 0.3); return; }
    if (o.happy) { line([[x - r, y + r * 0.35], [x, y - r * 0.55], [x + r, y + r * 0.35]], 3, INK, 0.3); return; }
    if (b > 0.72) { line([[x - r, y], [x + r, y]], 3, INK, 0.3); return; }
    const k = o.wide ? 1.2 : 1, dm = (o.demon || 0) > 0.5 || o.slit;
    blob(x, y, r * k, r * k * (1 - b * 0.8), o.mad ? '#d8392b' : dm ? C.YELLOW : iris, lw || 2.5, 16);
    if (dm) blob(x + lk[0] * r * 0.3, y, r * 0.2, r * 0.74 * (1 - b * 0.8), INK, 0, 10);
    else dot(x + r * (o.pupilx === undefined ? 0.2 : o.pupilx) + lk[0] * r * 0.4, y + lk[1] * r * 0.4 * (1 - b), r * (o.wide ? 0.3 : 0.38) * (o.pupil || 1));
  }
  // cornes de la forme possédée (celles des cartes) : kL et kR de 0 (absente) à 1
  function horns(x, y, w, kL, kR, col) {
    [-1, 1].forEach(m => { const k = m < 0 ? kL : kR; if (!(k > 0.02)) { G.n += 2; return; }
      const h = k;
      shape([[x + m * w * 0.14, y + 2], [x + m * w * 0.44, y - w * 0.02 * h], [x + m * w * 0.66, y - w * 0.34 * h], [x + m * w * 0.6, y - w * 0.74 * h], [x + m * w * 0.44, y - w * 0.4 * h], [x + m * w * 0.26, y - w * 0.24 * h]], col || C.CREAM, 3.4);
      line([[x + m * w * 0.36, y - w * 0.16 * h], [x + m * w * 0.5, y - w * 0.1 * h]], 1.8, INK, 0.3); });
  }
  A.horns = horns; A.eye = eye; A.arm = arm; A.leg = leg;
  const hornK = (o, side) => { const v = side < 0 ? o.hornL : o.hornR; return v === undefined ? ((o.demon || 0) > 0.5 ? 1 : 0) : v; };
  const hatK = o => o.hat === undefined ? ((o.demon || 0) > 0.5 ? 0 : 1) : o.hat;
  // ombre au sol
  A.shadow = function (x, y, w, a) { const c = G.ctx; c.save(); c.globalAlpha *= (a === undefined ? 0.16 : a); c.fillStyle = INK; c.beginPath(); c.ellipse(x, y, w, w * 0.16, 0, 0, TAU); c.fill(); c.restore(); };

  // ---------------------------------------------------------------- Le Rat (bouffon) : museau à droite
  // o : step, legL, legR (pieds), armR, armL (angles), hold, holdL (objets tenus), head, tail, flop (les grelots qui ballottent), mouth
  A.rat = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 11, yel = P.YELLOW;
    place(x, y, u, o, () => at(0, 0, o.lean || 0, 1, () => {
      begin(sd); const tw = o.tail || 0, tp = [[-16, -24], [-38, -12 - tw * 5], [-54 - tw * 2, -26 - tw * 12], [-46 + tw * 8, -42 - tw * 10]];
      limb(tp, 2, P.FLESH, 3);
      if ((o.demon || 0) > 0.5) { const e = tp[3]; tri([e[0] - 7, e[1] + 3], [e[0] + 2, e[1] - 12], [e[0] + 8, e[1] + 4], P.RED, 2.5); } else G.n++;
      const st = o.step || 0;
      begin(sd + 1); leg([-8, -34], o.legL || [-10 - 12 * st, -3], P.RED, 7);
      begin(sd + 2); if (o.armL !== undefined) arm(-8, -70, o.armL, 30, yel, P.FLESH, o.holdL);
      begin(sd + 3); leg([8, -34], o.legR || [10 + 16 * st, -3], P.BLUE, 7);
      begin(sd + 4);
      shape([[-20, -78], [0, -82], [0, -30], [-18, -32]], P.BLUE, 4); shape([[0, -82], [20, -78], [18, -32], [0, -30]], P.RED, 4);
      [-70, -56, -42].forEach(yy => dot(0, yy, 2.5, yel));
      at(4, -90, o.head || 0, 1, () => A.headRat(o, P, sd));
      begin(sd + 10); arm(8, -70, o.armR === undefined ? 0.5 : o.armR, 32, yel, P.FLESH, o.hold);
    }));
  };
  // la tête du Rat, autour de son cou
  A.headRat = function (o, P, sd) {
    const yel = P.YELLOW, hk = hatK(o);
    begin(sd + 5);
    blob(-14, -16, 11, 11, P.FLESH, 3.5, 16);
    shape([[-22, -8], [-12, -26], [10, -22], [44, 2], [8, 12], [-16, 8]], P.FLESH, 4);
    dot(44, 2, 4);
    begin(sd + 6); eye(6, -8, 7, yel, o);
    begin(sd + 7);
    [-5, 1, 7].forEach(d => line([[34, 4], [52, d + 2]], 1.6, INK, 0.2));
    if (o.mouth) shape([[12, 10], [34, 6], [24, 10 + 12 * o.mouth]], INK, 0); else G.n++;
    tri([26, 8], [30, 15], [33, 7], C.CREAM, 2);
    begin(sd + 8); const f = o.flop || 0;
    if (hk > 0.5) {
      shape([[-18, -14], [-40 - f * 3, -44 + f * 9], [-58 - f * 2, -38 + f * 15], [-30, -30 + f * 3], [-4, -26]], P.RED, 4); blob(-60 - f * 2, -39 + f * 15, 5, 5, yel, 2.5, 10);
      shape([[-4, -26], [4 + f * 3, -52 + f * 5], [24 + f * 7, -62 + f * 9], [18 + f * 2, -40], [14, -20]], P.BLUE, 4); blob(27 + f * 7, -65 + f * 9, 5, 5, yel, 2.5, 10);
    }
    begin(sd + 9); horns(-4, -22, 62 * (o.hornW || 1), hornK(o, -1), hornK(o, 1));
  };
  // course du Rat : ph en radians
  A.ratRun = function (ph, k) {
    k = k === undefined ? 1 : k; const s = Math.sin(ph), c = Math.cos(ph);
    return { legL: [-9 + 19 * c * k, -3 - Math.max(0, s) * 15 * k], legR: [9 - 19 * c * k, -3 - Math.max(0, -s) * 15 * k], armR: 0.9 + 1.1 * c * k, armL: 2.3 + 1.1 * c * k, lean: 0.2 * k, dy: Math.abs(c) * 5 * k, flop: 0.5 * Math.sin(ph * 2 + 1), tail: 0.6 + 0.4 * Math.sin(ph * 2) };
  };

  // ---------------------------------------------------------------- Le Crapaud (guerrier)
  // o : q (accroupi), mouth, tongue [x, y], armR, armL, hold, holdL, crown (inclinaison), back
  A.toad = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 23, q = o.q || 0;
    place(x, y, u, o, () => at(0, 0, o.lean || 0, 1, () => {
      begin(sd);
      [-1, 1].forEach(s => shape([[s * 46, -2], [s * (60 + 8 * q), -26], [s * 34, -40 + 8 * q], [s * 14, -6]], P.GREEN, 4));
      begin(sd + 1); if (o.armL !== undefined) arm(-36, -44 + 8 * q, o.armL, 30, P.GREEN, P.GREEN, o.holdL);
      begin(sd + 2);
      blob(0, -44 + 10 * q, 50 + 8 * q, 40 - 9 * q, P.GREEN, 5, 30);
      if (o.back) { for (let i = 0; i < 7; i++) blob(-30 + (i % 4) * 20 + (i > 3 ? 10 : 0), -58 + (i > 3 ? 22 : 0), 6 + (i % 3), 5 + (i % 2) * 2, null, 2.5, 10); }
      else {
        blob(6, -30 + 8 * q, 30, 23 - 6 * q, P.FLESH, 3, 22);
        shape([[-28, -52 + 8 * q], [40, -54 + 8 * q], [36, -44 + 8 * q], [-24, -42 + 8 * q]], P.RED, 3); [-12, 4, 20].forEach(xx => dot(xx, -48 + 8 * q, 2.5, P.YELLOW));
      }
      const ey = -84 + 14 * q;
      if (!o.back) {
        begin(sd + 3); [[-20, ey], [22, ey]].forEach(e => blob(e[0], e[1], 15, 15, P.GREEN, 4, 18));
        begin(sd + 4); eye(-18, ey, 9, P.YELLOW, o); begin(sd + 5); eye(24, ey, 9, P.YELLOW, o);
        begin(sd + 6);
        if (o.tongue) { const t = o.tongue; shape([[14, -66 + 10 * q], [46, -70 + 10 * q], [42, -52 + 10 * q], [16, -54 + 10 * q]], INK, 0); limb([[34, -60 + 10 * q], [(34 + t[0]) / 2, (-60 + t[1]) / 2 - 12], t], 6, P.RED); blob(t[0], t[1], 8, 7, P.RED, 3, 12); }
        else if (o.mouth) shape([[10, -66 + 10 * q], [46, -70 + 10 * q], [42, -70 + 10 * q + 20 * o.mouth], [14, -66 + 10 * q + 14 * o.mouth]], INK, 0);
        else line([[-28, -62 + 10 * q], [4, -56 + 10 * q - (o.smile || 0) * -4], [44, -64 + 10 * q]], 3, INK, 0.4);
      }
      begin(sd + 7);
      const hk = hatK(o), cy = (o.back ? -84 : ey - 14);
      if (hk > 0.02) at(0, cy - (o.hatUp || 0), o.crown || 0, 1, () => { shape([[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], P.YELLOW, 4); dot(0, -8, 3, P.RED); }); else G.n += 2;
      begin(sd + 8); horns(1, cy + 6, 78, hornK(o, -1), hornK(o, 1));
      begin(sd + 9); if (o.armR !== undefined) arm(36, -44 + 8 * q, o.armR, 30, P.GREEN, P.GREEN, o.hold);
    }));
  };
  // bond du Crapaud : p de 0 à 1 (un bond) ; rend { q, dy, sq } ; h = hauteur
  A.toadHop = function (p, h) {
    p = ((p % 1) + 1) % 1; h = h === undefined ? 34 : h;
    if (p < 0.18) return { q: 0.9 * E.out2(p / 0.18), dy: 0, sq: 0 };
    if (p < 0.82) { const k = (p - 0.18) / 0.64; return { q: -0.25 * E.arc(k), dy: h * E.arc(k), sq: -0.12 * E.arc(k) }; }
    const k = (p - 0.82) / 0.18; return { q: 0.9 * (1 - E.out2(k)) * 0.9 + 0, dy: 0, sq: 0.1 * E.arc(k) };
  };

  // ---------------------------------------------------------------- Le Hibou (prêtre)
  // o : wingL, wingR (0 = repliée, 1.6 = à l'horizontale, plus = levée), staff (vrai ou { x, rot, dy }), peck (tête), shut
  A.owl = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 37;
    place(x, y, u, o, () => at(0, 0, o.lean || 0, 1, () => {
      begin(sd); const ft = o.feet || 0;
      [[-12, 0], [12, 0]].forEach((f, i) => { const l = (i ? -1 : 1) * ft * 5; tri([f[0] - 8, l], [f[0], -10 + l], [f[0] + 8, l], P.YELLOW, 3); });
      begin(sd + 1);
      if (o.staff) { const s = o.staff === true ? {} : o.staff; at(s.x === undefined ? 46 : s.x, s.dy || 0, s.rot || 0, 1, () => A.staff(P)); }
      begin(sd + 2);
      shape([[-30, -6], [-36, -60], [-22, -92], [22, -92], [36, -60], [30, -6]], P.CREAM, 4);
      for (let j = 0; j < 3; j++) line([[-16, -52 + j * 16], [-8, -44 + j * 16], [0, -52 + j * 16], [8, -44 + j * 16], [16, -52 + j * 16]], 2, INK, 0.3);
      begin(sd + 3);
      [-1, 1].forEach(s => at(s * 28, -74, -s * ((s < 0 ? o.wingL : o.wingR) || 0), 1, () => shape([[0, -4], [s * 20, 4], [s * 24, 70], [s * 4, 62], [-s * 6, 20]], P.RED, 4)));
      at(0, -96, o.peck || 0, 1, () => A.headOwl(o, P, sd));
    }));
  };
  A.headOwl = function (o, P, sd) {
    begin(sd + 4);
    shape([[-34, 12], [-40, -28], [-22, -14], [22, -14], [40, -28], [34, 12], [0, 26]], P.FLESH, 4);
    [[-15, 0], [15, 0]].forEach(e => blob(e[0], e[1], 15, 15, P.CREAM, 3, 18));
    begin(sd + 5); eye(-15, 0, 9, P.YELLOW, Object.assign({ pupilx: 0.1 }, o, { blink: o.shut ? 1 : o.blink }));
    begin(sd + 6); eye(15, 0, 9, P.YELLOW, Object.assign({ pupilx: 0.1 }, o, { blink: o.shut ? 1 : o.blink }));
    begin(sd + 7);
    tri([-6, 12], [6, 12], [0, 28], P.YELLOW, 3);
    const hk = hatK(o);
    if (hk > 0.02) at(0, -(o.hatUp || 0), 0, 1, () => { shape([[-18, -16], [-12, -38], [12, -38], [18, -16]], P.RED, 4); tri([-10, -38], [0, -58], [10, -38], P.YELLOW, 4); }); else G.n += 2;
    begin(sd + 8); horns(0, -16, 84 * (o.hornW || 1), hornK(o, -1), hornK(o, 1));
  };
  // le bâton du Hibou (posé au sol, vers le haut)
  A.staff = function (P) { P = P || BASE; limb([[0, 0], [0, -150]], 2, P.YELLOW, 3); limb([[-12, -134], [12, -134]], 2, P.YELLOW, 3); };

  // ---------------------------------------------------------------- Le Serpent (mage)
  // o : path (corps, de la queue à la tête) ou sway (balancement), wave + ph (reptation), mouth, shut, noTongue
  function smooth(p, n) {
    const out = []; n = n || 5;
    for (let i = 0; i < p.length - 1; i++) { const p0 = p[Math.max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Math.min(p.length - 1, i + 2)];
      for (let j = 0; j < n; j++) { const t = j / n, t2 = t * t, t3 = t2 * t;
        out.push([0.5 * (2 * p1[0] + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3), 0.5 * (2 * p1[1] + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)]); } }
    out.push(p[p.length - 1]); return out;
  }
  A.smooth = smooth;
  A.snakePath = function (o) {
    if (o.path) return o.path;
    if (o.wave) { const ph = o.ph || 0, pts = []; for (let i = 0; i <= 6; i++) { const s = i / 6; pts.push([-86 + 96 * s, -8 - 9 * (1 + Math.sin(ph - s * 6.5)) * (1 - 0.2 * s)]); } const up = o.up === undefined ? 1 : o.up; pts.push([26, -22 - 14 * up], [30 + 4 * up, -44 - 18 * up], [54, -52 - 22 * up]); return pts; }
    const s = o.sway || 0, r = o.rise === undefined ? 1 : o.rise;
    return [[-44, -6], [8, -8], [34, -28], [8 + s * 2, -50], [-22 + s * 5, -60 - 2 * (r - 1) * 10], [-26 + s * 9, -86 * (0.7 + 0.3 * r)], [-2 + s * 12, -106 * (0.6 + 0.4 * r)], [28 + s * 13, -104 * (0.6 + 0.4 * r) + (o.nod || 0) * 10]];
  };
  A.snake = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 53, raw = A.snakePath(o), p = smooth(raw, 5);
    place(x, y, u, o, () => at(0, 0, o.lean || 0, 1, () => {
      begin(sd); limb(p, 15, P.BLUE, 5);
      let acc = 7; for (let i = 0; i < p.length - 1; i++) { const d = Math.hypot(p[i + 1][0] - p[i][0], p[i + 1][1] - p[i][1]); acc += d; if (acc >= 15) { acc = 0; dot(p[i + 1][0], p[i + 1][1], 3.2, P.YELLOW); } }
      const a = raw[raw.length - 2], b = raw[raw.length - 1];
      at(b[0], b[1], Math.atan2(b[1] - a[1], b[0] - a[0]) + (o.head || 0), 1, () => A.headSnake(o, P, sd));
    }));
  };
  A.headSnake = function (o, P, sd) {
    begin(sd + 1);
    if (o.mouth) { const m = o.mouth === true ? 1 : o.mouth; at(0, 0, -0.32 * m, 1, () => shape([[-10, -14], [14, -16], [36, -10], [10, -2], [-10, 0]], P.BLUE, 4)); at(0, 0, 0.3 * m, 1, () => shape([[-10, 2], [10, 4], [32, 12], [10, 16], [-10, 14]], P.BLUE, 4)); at(0, 0, -0.32 * m, 1, () => tri([22, -8], [26, 1], [29, -9], C.CREAM, 2)); }
    else { shape([[-10, -13], [14, -12], [34, 0], [14, 12], [-10, 13]], P.BLUE, 4); if (!o.noTongue) { const tl = o.tongue === undefined ? 1 : o.tongue; if (tl > 0.05) { line([[34, 0], [34 + 12 * tl, 0], [34 + 18 * tl, -5]], 2.5, C.RED, 0.2); line([[34 + 12 * tl, 0], [34 + 18 * tl, 5]], 2.5, C.RED, 0.2); } } }
    begin(sd + 2); at(0, 0, o.mouth ? -0.3 * (o.mouth === true ? 1 : o.mouth) : 0, 1, () => {
      eye(8, -5, 5, P.YELLOW, Object.assign({}, o, { blink: o.shut ? 1 : o.blink }), 2);
      begin(sd + 3); const hk = hatK(o);
      if (hk > 0.02) at(0, -(o.hatUp || 0), 0, 1, () => { shape([[-24, -12], [-2, -22], [26, -16], [8, -9]], P.YELLOW, 3.5); shape([[-8, -18], [-5, -34], [11, -33], [13, -17]], P.RED, 3.5); }); else G.n += 2;
      begin(sd + 4); horns(2, -12, 44 * (o.hornW || 1), hornK(o, -1), hornK(o, 1));
    });
  };

  // ---------------------------------------------------------------- La Taupe (elle tient le Carole Hotel) : yeux cousus, canne blanche, calot de groom
  // o : step (pas), feet [[x, y], [x, y]] (assise, jambes devant), head, snout (museau levé < 0), nose (le nez frémit), eyes (yeux en arcs : > 0 riants, < 0 inquiets),
  //     smile, mouth (0..1 : bouche ouverte), hand [x, y] et cane [x, y] (le bout de la canne), noCane, arm2 [x, y] (la main de l'autre bras), cap (false : sans calot), lean
  A.taupe = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 71;
    place(x, y, u, o, () => at(0, 0, o.lean || 0, 1, () => {
      const st = o.step || 0, f = o.feet || [[-16 - st * 8, -3 - Math.max(0, st) * 4], [18 + st * 8, -3 - Math.max(0, -st) * 4]];
      if (o.arm2) { begin(sd + 6); limb([[-18, -70], o.arm2], 9, P.NIGHT, 3.5); blob(o.arm2[0], o.arm2[1], 7, 6, P.FLESH, 2.5, 12); }
      begin(sd);
      blob(f[0][0], f[0][1], 13, 6, P.FLESH, 3, 12); blob(f[1][0], f[1][1], 13, 6, P.FLESH, 3, 12);
      begin(sd + 1);
      blob(0, -50, 40, 48, P.NIGHT, 4.5, 30);
      shape([[-22, -80], [24, -80], [30, -24], [2, -8], [-28, -24]], P.RED, 3.5);
      shape([[-4, -80], [8, -80], [6, -12], [-2, -12]], P.CREAM, 2.5);
      [-64, -46, -28].forEach(yy => dot(2, yy, 2.2, P.YELLOW));
      at(2, -84, o.head || 0, 1, () => {
        begin(sd + 2);
        blob(0, -22, 31, 28, P.NIGHT, 4.5, 26);
        if (o.cap !== false) { begin(sd + 7); at(-3, -47, -0.07, 1, () => { shape([[-16, 2], [16, 2], [14, -13], [-14, -13]], P.BLUE, 3.5); line([[-15, -3], [15, -3]], 2, P.YELLOW, 0.2); dot(0, -15, 3, P.YELLOW); }); }
        begin(sd + 8);
        at(16, -17, o.snout || 0, 1, () => { shape([[0, -11], [32, -3], [36, 6], [2, 11]], P.FLESH, 3.5); dot(36, 2 + (o.nose || 0), 3.6); });
        const bend = o.eyes !== undefined ? o.eyes : (o.smile ? 0.5 : 0);
        begin(sd + 9);
        [[-10, -30], [10, -33]].forEach(e => { line([[e[0] - 7, e[1] + 3 * bend], [e[0], e[1] - 3 * bend], [e[0] + 7, e[1] - 1 + 3 * bend]], 2.4, C.CREAM, 0.1); [-4, 0, 4].forEach(d => { const yb = -3 * bend * (1 - Math.abs(d) / 5.5) + (d ? 1.4 * bend : 0); line([[e[0] + d, e[1] - 4 + yb], [e[0] + d, e[1] + 3 + yb]], 1.6, C.CREAM, 0.1); }); });
        begin(sd + 10);
        if ((o.mouth || 0) > 0.05) shape([[19, -7], [39, -5], [31, -5 + 13 * o.mouth], [24, -5 + 9 * o.mouth]], '#7a2a22', 2.2);
        else if (o.smile) line([[22, -4], [30, 0], [40, -3]], 2.2, INK, 0.2);
      });
      begin(sd + 3);
      const hx = o.hand ? o.hand[0] : 44, hy = o.hand ? o.hand[1] : -56;
      if (!o.noCane) { const c = o.cane || [70, 0]; limb([[hx, hy], c], 2.5, C.CREAM, 3); }
      begin(sd + 4);
      limb([[22, -72], [hx, hy]], 9, P.NIGHT, 3.5); blob(hx, hy, 7, 6, P.FLESH, 2.5, 12);
    }));
  };
  // le calot seul (quand il s'envole) et la canne seule (quand elle lui échappe)
  A.taupeCap = function (x, y, u, rot) { const P = BASE; place(x, y, u, { rot: rot || 0 }, () => { begin(78); shape([[-16, 0], [16, 0], [14, -15], [-14, -15]], P.BLUE, 3.5); line([[-15, -5], [15, -5]], 2, P.YELLOW, 0.2); dot(0, -17, 3, P.YELLOW); }); };
  A.cane = function (x0, y0, x1, y1, u) { const ou = G.u; G.u = u || 1; begin(79); limb([[x0 / G.u, y0 / G.u], [x1 / G.u, y1 / G.u]], 2.5, C.CREAM, 3); G.u = ou; };

  // ---------------------------------------------------------------- Le chat Salem (le Colporteur) : noir, yeux jaunes, cravate rouge
  // o.mode : 'sit' (assis, par défaut), 'walk' (au pas, queue en l'air), 'run' (au galop), 'leap' (en plein saut), 'arch' (dos rond, poil hérissé)
  // o : ph (phase du pas), tail (-1..1), blink, head, look [x, y], ear (0..1 : oreilles couchées), wide (yeux ronds), mouth (0..1), paw (0..1 : patte levée, il se lèche), col
  A.cat = function (x, y, u, o) {
    o = o || {}; const sd = o.seed || 83, col = o.col || '#2a2730', mode = o.mode || 'sit', S = Math.sin, Co = Math.cos;
    const tw = o.tail || 0, ear = o.ear || 0, lk = o.look || [0, 0], ph = o.ph || 0;
    const head = (hx, hy, rot) => at(hx, hy, rot || 0, 1, () => {
      begin(sd + 1);
      shape([[-18, 4], [-20, -14], [-22 - 9 * ear, -34 + 9 * ear], [-8, -22], [8, -22], [20 + 9 * ear, -36 + 9 * ear], [20, -12], [18, 6], [0, 12]], col, 4);
      tri([-17 - 3 * ear, -22 + 2 * ear], [-19.5 - 7 * ear, -30 + 8 * ear], [-12, -22], C.RED, 0); tri([17 + 3 * ear, -23 + 2 * ear], [18.5 + 7 * ear, -31.5 + 8 * ear], [12, -22], C.RED, 0);
      begin(sd + 2);
      const ex = 3 * lk[0], ey = 2 * lk[1];
      if ((o.blink || 0) > 0.7) { line([[-10 + ex, -8 + ey], [-3 + ex, -6 + ey]], 2.4, C.YELLOW, 0.2); line([[5 + ex, -6 + ey], [12 + ex, -8 + ey]], 2.4, C.YELLOW, 0.2); }
      else if (o.wide) { blob(-7 + ex, -8 + ey, 5.6, 5.6, C.YELLOW, 0, 12); blob(9 + ex, -8 + ey, 5.6, 5.6, C.YELLOW, 0, 12); blob(-7 + ex * 1.3, -8 + ey * 1.3, 1.5, 1.8, INK, 0, 6); blob(9 + ex * 1.3, -8 + ey * 1.3, 1.5, 1.8, INK, 0, 6); }
      else { blob(-7 + ex, -8 + ey, 4.5, 3.6, C.YELLOW, 0, 10); blob(9 + ex, -8 + ey, 4.5, 3.6, C.YELLOW, 0, 10); blob(-7 + ex * 1.3, -8 + ey, 1.2, 3.2, INK, 0, 6); blob(9 + ex * 1.3, -8 + ey, 1.2, 3.2, INK, 0, 6); }
      begin(sd + 5);
      tri([-1 + ex * 0.6, -1], [3 + ex * 0.6, -1], [1 + ex * 0.6, 2], C.FLESH, 0);
      [[-1, 1], [1, 1], [-1, 4], [1, 4]].forEach(q => line([[q[0] * 6 + 1, q[1]], [q[0] * 23 + 1, q[1] - 3 + (q[1] > 2 ? 5 : 0)]], 1.1, C.CREAM, 0.2));
      if ((o.mouth || 0) > 0.05) shape([[-3, 4], [5, 4], [1, 4 + 8 * o.mouth]], C.RED, 1.6);
    });
    const tie = (tx, ty) => { begin(sd + 6); shape([[tx - 3, ty], [tx + 3, ty], [tx + 2, ty + 9], [tx, ty + 14], [tx - 2, ty + 9]], C.RED, 1.6); };
    place(x, y, u, o, () => {
      if (mode === 'sit') {
        begin(sd);
        limb([[-20, -6], [-40, -4], [-52, -16 - tw * 8], [-46 + tw * 6, -34 - tw * 6]], 6, col, 3.5);
        shape([[-24, 0], [-26, -30], [-12, -56], [8, -58], [16, -34], [18, 0]], col, 4);
        const pw = o.paw || 0;
        begin(sd + 3); limb([[-2, -30], [0, -2]], 5, col, 3); limb(pw > 0.02 ? [[10, -30], [lerp(12, 22, pw), lerp(-16, -34, pw)], [lerp(12, 17, pw), lerp(-2, -46, pw)]] : [[10, -30], [12, -16], [12, -2]], 5, col, 3);
        tie(4, -50);
        head(8 + 2 * pw, -62 + 3 * pw, o.head);
        if (pw > 0.5 && (o.lick || 0) > 0.5) { begin(sd + 7); tri([13, -50], [19, -50], [17, -45], '#d86a60', 1.2); }
        return;
      }
      if (mode === 'arch') {      // le dos rond : pattes raides, poil hérissé, queue en goupillon
        begin(sd);
        const tz = []; for (let i = 0; i <= 5; i++) { const k = i / 5, tx = -25 - 9 * S(k * 2.2) + 5 * tw * k, ty = -38 - 58 * k; tz.push([tx - (i % 2 ? 9 : 5), ty]); } for (let i = 5; i >= 0; i--) { const k = i / 5, tx = -25 - 9 * S(k * 2.2) + 5 * tw * k, ty = -38 - 58 * k; tz.push([tx + (i % 2 ? 5 : 9), ty + 4]); }
        shape(tz, col, 3.5);
        [[-17, -22], [-9, -24], [11, -24], [19, -22]].forEach((q, i) => limb([[q[0], -34], [q[0] + (i < 2 ? -3 : 3), 0]], 5, col, 3));
        begin(sd + 3);
        shape([[-27, -30], [-25, -50], [-16, -62], [-9, -72], [-2, -66], [5, -74], [12, -64], [19, -66], [24, -52], [30, -40], [28, -28], [12, -26], [-10, -26]], col, 4);
        tie(27, -32);
        head(33, -42, (o.head || 0) + 0.12);
        return;
      }
      // de profil : au pas, au galop, en saut. e = 0 (ramassé) à 1 (allongé)
      const run = mode === 'run', leap = mode === 'leap', e = leap ? (o.k === undefined ? 1 : 1 - 0.5 * clamp((o.k - 0.7) / 0.3, 0, 1)) : run ? 0.5 + 0.5 * S(ph) : 0.5;
      const lift = a => 6 * Math.max(0, Co(a)), L = (run || leap) ? lerp(-3, 9, e) : 0;      // L : le corps s'allonge
      let fh, ff, hh, hf;      // pattes avant (épaule, pied) et arrière (hanche, pied), côté près puis côté loin
      if (run || leap) {
        const fr = lk => [lerp(12, 54, e) + lk, lerp(-3, -20, e)], bk = lk => [lerp(0, -56, e) + lk, lerp(-2, -18, e)];
        ff = [fr(0), fr(-9)]; hf = [bk(0), bk(8)];
        if (leap && o.k !== undefined && o.k > 0.7) { const d = clamp((o.k - 0.7) / 0.3, 0, 1); ff = [[lerp(54, 40, d), lerp(-20, 0, d)], [lerp(45, 30, d), lerp(-20, 0, d)]]; }
      } else {
        ff = [[24 + 11 * S(ph + Math.PI), -lift(ph + Math.PI)], [19 + 11 * S(ph), -lift(ph)]]; hf = [[-24 + 11 * S(ph), -lift(ph)], [-19 + 11 * S(ph + Math.PI), -lift(ph + Math.PI)]];
      }
      fh = [[22 + L, -30], [17 + L, -30]]; hh = [[-24 - L, -30], [-19 - L, -30]];
      const knee = (a, b, k) => [(a[0] + b[0]) / 2 + k, (a[1] + b[1]) / 2];
      begin(sd);
      if (run || leap) limb([[-31 - L, -40], [-50 - L, -46 + 4 * tw], [-66 - L, -42 + 7 * S(ph + 1)], [-80 - L, -49 + 7 * Co(ph)]], 6, col, 3.5);
      else limb([[-31, -38], [-41, -56], [-43 + 4 * tw, -76], [-34 + 9 * tw, -90], [-27 + 10 * tw, -86]], 6, col, 3.5);
      limb([hh[1], knee(hh[1], hf[1], -4), hf[1]], 5, col, 3); limb([fh[1], knee(fh[1], ff[1], 3), ff[1]], 5, col, 3);
      begin(sd + 3);
      const top = lerp(-52, -45, (run || leap) ? e : 0.4);
      shape([[-35 - L, -33], [-31 - L, top + 4], [-13, top - 1], [10, top + 1], [27 + L, -46], [35 + L, -39], [32 + L, -27], [10, -22], [-14, -22], [-31 - L, -25]], col, 4);
      limb([hh[0], knee(hh[0], hf[0], -4), hf[0]], 5, col, 3); limb([fh[0], knee(fh[0], ff[0], 3), ff[0]], 5, col, 3);
      tie(31 + L, -36);
      head(37 + L, (run || leap) ? lerp(-56, -49, e) : -55, o.head);
    });
  };

  // ---------------------------------------------------------------- Un ange : un œil, une auréole, deux ailes
  // o : shut, open (0..1 de l'œil), halo, wingL, wingR (battement), noRobe, look
  A.angel = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 97;
    place(x, y, u, o, () => at(0, 0, o.tilt || 0, 1, () => {
      begin(sd); const w = o.wing || 0;
      [-1, 1].forEach(s => at(s * 16, 0, s * w, 1, () => shape([[0, -4], [s * 28, -26], [s * 24, -4], [s * 32, 8], [s * 20, 12], [s * 2, 12]], P.CREAM, 3.5)));
      begin(sd + 1); blob(0, 4, 24, 26, P.CREAM, 4, 22);
      begin(sd + 2); const op = o.shut ? 0 : (o.open === undefined ? 1 : o.open);
      almond(0, 2, 15, 8.5, o.iris || P.RED, { open: op, slit: 1, lashes: 1, lx: (o.look || [0, 0])[0], ly: (o.look || [0, 0])[1], lw: 0.75 });
      begin(sd + 3); if (!o.noHalo) at(0, -36 - (o.haloUp || 0), o.halo || 0, 1, () => { const e = ell(0, 0, 20, 6, 16).concat([[20, 0]]); line(e, 4, P.YELLOW, 0.2); });
      begin(sd + 4); if (!o.noRobe) shape([[-14, 28], [14, 28], [20, 56], [-20, 56]], P.CREAM, 3.5);
    }));
  };

  // ---------------------------------------------------------------- Les vêtements de Melchisédech, vides, sur leur chaise haute
  // o : armL, armR (bouts des manches), mad, noCrown, eye (ouverture 0..1), look, noChair, slump (les vêtements s'affaissent, 0..1)
  A.melch = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 131, sl = o.slump || 0;
    place(x, y, u, o, () => {
      begin(sd);
      if (!o.noChair) {
        [-1, 1].forEach(s => shape([[s * 30, -70], [s * 21, -70], [s * 38, 0], [s * 48, 0]], INK, 3));
        line([[-42, -24], [42, -24]], 6, INK, 0.2);
        shape([[-30, -70], [-32, -160], [-18, -178], [18, -178], [32, -160], [30, -70]], INK, 4); dot(-18, -178, 4, C.RED); dot(18, -178, 4, C.RED);
        shape([[-54, -80], [54, -80], [56, -66], [-56, -66]], INK, 4);
      } else G.n += 7;
      begin(sd + 1);
      const cuffs = [o.armL || [-62, -50], o.armR || [62, -50]], top = -126 + 60 * sl;
      shape([[-16, top], [16, top], [26 + 8 * sl, -96 + 40 * sl], [40 + 10 * sl, -40 + 14 * sl], [46 + 12 * sl, -12], [34, -18 + 8 * sl], [22, -8], [10, -18 + 8 * sl], [0, -6], [-10, -18 + 8 * sl], [-22, -8], [-34, -18 + 8 * sl], [-46 - 12 * sl, -12], [-40 - 10 * sl, -40 + 14 * sl], [-26 - 8 * sl, -96 + 40 * sl]], P.RED, 4.5);
      shape([[-8, top + 4], [8, top + 4], [12, -30], [0, -18], [-12, -30]], P.CREAM, 3);
      [-96 + 40 * sl, -64 + 20 * sl].forEach(yy => almond(0, yy, 7, 4.5, P.YELLOW, { open: sl > 0.5 ? 0 : 1, slit: 1, lw: 0.8 }));
      begin(sd + 2);
      cuffs.forEach((c, i) => { const s = i ? 1 : -1, sx = s * 18, sy = top + 10, mx = (sx + c[0]) / 2 + s * 6, my = Math.min(sy, c[1]) - (Math.abs(c[0] - sx) > 90 ? 34 : 4);
        limb([[sx, sy], [mx, my], c], 15, P.RED, 5); blob(c[0], c[1], 13, 7, P.CREAM, 3.5, 14); blob(c[0], c[1], 7.5, 3.2, INK, 0, 10); });
      begin(sd + 3);
      blob(0, top - 2, 20, 8, P.CREAM, 4, 16); blob(0, top - 3, 12, 4, INK, 0, 12);
      if (!o.noEye) {
        if (o.mad) for (let i = 0; i < 10; i++) { const a = i / 10 * TAU; line([[Math.cos(a) * 26, -152 + Math.sin(a) * 20], [Math.cos(a) * 40, -152 + Math.sin(a) * 31]], 3, C.RED, 0.2); }
        almond(0, -152, o.mad ? 22 : 18, o.mad ? 14 : 11, '#d8392b', { open: o.eye === undefined ? 1 : o.eye, slit: 1, lx: (o.look || [0, 0])[0], ly: (o.look || [0, 0])[1], white: C.CREAM });
      }
      begin(sd + 4);
      if (!o.noCrown) at(2, -176, -0.12, 0.95, () => { shape([[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], C.YELLOW, 4); dot(0, -8, 3, C.RED); });
    });
  };

  // ---------------------------------------------------------------- objets tenus (dessinés depuis la main, vers la droite)
  A.knife = () => { shape([[4, -6], [40, -7], [54, 0], [40, 6], [4, 6]], C.CREAM, 3); line([[4, -11], [4, 11]], 5, INK, 0.2); line([[-8, 0], [4, 0]], 5, INK, 0.2); };
  A.sword = () => { shape([[8, -7], [78, -8], [96, 0], [78, 8], [8, 8]], C.CREAM, 3.5); line([[14, 0], [76, 0]], 1.6, INK, 0.2); shape([[2, -17], [10, -17], [10, 17], [2, 17]], C.YELLOW, 3); line([[-12, 0], [2, 0]], 6, INK, 0.2); dot(-13, 0, 4.5, C.RED); };
  A.staffHeld = () => { at(0, 0, Math.PI / 2, 1, () => { limb([[0, 46], [0, -104]], 2, C.YELLOW, 3); limb([[-12, -88], [12, -88]], 2, C.YELLOW, 3); }); };


  // ---------------------------------------------------------------- Le Poisson : un bocal sur deux jambes, le poisson dedans
  // o : step, tilt (le poisson penche), mouth, bowl (vrai par défaut)
  const WATER = '#c3d4e2', GLASS = '#f6efdc';
  A.fishBody = function (x, y, k, rot, o, P, sd) {
    at(x, y, rot || 0, k, () => {
      begin(sd + 3);
      tri([-20, 0], [-38, -13], [-35, 13], P.YELLOW, 3);
      tri([-6, -11], [1, -23], [11, -12], P.YELLOW, 3);
      shape([[-23, 0], [-8, -13], [12, -14], [27, 0], [12, 13], [-8, 12]], P.RED, 3.5);
      tri([5, 3], [-7, 9], [6, 12], P.BLUE, 2.5);
      begin(sd + 4); eye(13, -3, 5.5, C.CREAM, o, 2.2);
      begin(sd + 5); dot(26, 1, o.mouth ? 4.2 : 2.2);
      if (hatK(o) > 0.5) { tri([2, -13], [9, -35], [16, -12], P.BLUE, 3); dot(9, -36, 3, P.YELLOW); } else G.n += 2;
      begin(sd + 6); horns(6, -11, 40 * (o.hornW || 1), hornK(o, -1), hornK(o, 1));
    });
  };
  // le bocal seul (autour de son pied)
  A.bowl = function (o, P, sd) {
    const dm = clamp(o.demon || 0, 0, 1);
    begin(sd + 1);
    blob(0, -32, 37, 35, mixc(GLASS, '#8f8a96', dm), 4, 26);
    const arc = []; for (let i = 0; i <= 18; i++) { const a = -0.72 + (Math.PI + 1.44) * i / 18; arc.push([Math.cos(a) * 33.5, -32 + Math.sin(a) * 31.5]); }
    const sl = (o.slosh || 0) * 4;
    shape([[-18, -54 + sl], [0, -51], [18, -54 - sl]].concat(arc), mixc(WATER, '#5d566b', dm), 2.2);
    A.fishBody(-1, -28, 0.8, o.tilt || 0, o, P, sd);
    begin(sd + 7);
    blob(0, -66, 21, 5, P.CREAM, 3, 14);
    line([[-27, -42], [-30, -30], [-27, -18]], 2.2, C.CREAM, 0.3);
  };
  A.fish = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 151, st = o.step || 0;
    place(x, y, u, o, () => at(0, 0, o.lean || 0, 1, () => {
      begin(sd);
      leg([-12, -20], o.legL || [-13 - 10 * st, -3], P.RED, 6, 19); leg([12, -20], o.legR || [13 + 12 * st, -3], P.BLUE, 6, 19);
      at(0, -20, o.head || 0, 1, () => A.bowl(o, P, sd));
    }));
  };
  A.fishRun = function (ph, k) { k = k === undefined ? 1 : k; const s = Math.sin(ph), c = Math.cos(ph); return { legL: [-12 + 13 * c * k, -3 - Math.max(0, s) * 9 * k], legR: [12 - 13 * c * k, -3 - Math.max(0, -s) * 9 * k], lean: 0.12 * k, dy: Math.abs(c) * 4 * k, slosh: Math.sin(ph * 2), tilt: 0.15 * Math.sin(ph * 2 + 1) }; };

  // ---------------------------------------------------------------- Le Chien : de profil, museau à droite, casquette à hélice
  // o : step, legL, legR, head, mouth, tail (angle), prop (angle de l'hélice)
  A.headDog = function (o, P, sd) {
    // l'autre oreille, la rouge, dépasse derrière la bleue (comme sur sa carte : une oreille de chaque couleur)
    begin(sd + 9); shape([[-13, -14], [-29, -8], [-28, 13], [-17, 15]], P.RED, 3.2);
    begin(sd + 3);
    if (o.mouth) { shape([[6, 8], [34, 8], [28, 24], [10, 18]], INK, 3); blob(22, 17, 6, 4, C.RED, 0, 10); } else G.n += 2;
    shape([[-13, -15], [12, -16], [36, -5], [37, 8], [8, 11], [-13, 8]], P.FLESH, 4);
    if (o.mouth) [[14, 10], [22, 9], [30, 8]].forEach(q => tri([q[0] - 3.5, q[1]], [q[0], q[1] + 8], [q[0] + 3.5, q[1]], C.CREAM, 1.8)); else { line([[14, 6], [26, 8], [35, 5]], 2.2, INK, 0.2); G.n += 2; }
    begin(sd + 4);
    shape([[-11, -13], [-23, -4], [-19, 17], [-6, 10]], P.BLUE, 3.5);
    // la tache bleue autour de son œil
    begin(sd + 8); blob(7, -4, 11, 9.6, P.BLUE, 2.4, 14);
    begin(sd + 5); eye(7, -4, 6, P.YELLOW, o, 2.2);
    begin(sd + 6); dot(36, -3, 4.2);
    if (hatK(o) > 0.5) {
      shape([[10, -17], [26, -15], [24, -10], [10, -12]], P.BLUE, 2.5);
      shape([[-13, -15], [-10, -25], [-1, -30], [8, -26], [12, -16]], P.RED, 3);
      shape([[-5, -16], [-3, -28], [2, -29], [4, -16]], P.YELLOW, 2);
      line([[0, -30], [0, -37]], 2.5, INK, 0.1);
      const pr = Math.cos(o.prop || 0);
      blob(-8 * pr, -38, Math.max(1.5, 8 * Math.abs(pr)), 3, P.YELLOW, 2.5, 10); blob(8 * pr, -38, Math.max(1.5, 8 * Math.abs(pr)), 3, P.RED, 2.5, 10); dot(0, -38, 2.2);
    }
    begin(sd + 7); horns(0, -14, 46 * (o.hornW || 1), hornK(o, -1), hornK(o, 1));
  };
  A.dog = function (x, y, u, o) {
    o = o || {}; const P = pal(o), sd = o.seed || 173, st = o.step || 0, ta = o.tail === undefined ? -1.0 : o.tail;
    place(x, y, u, o, () => at(0, 0, o.lean || 0, 1, () => {
      begin(sd);
      limb([[-30, -44], [-42, -52], [-42 + Math.cos(ta) * 14, -52 + Math.sin(ta) * 22]], 4.5, P.FLESH, 3.5);
      begin(sd + 1);
      leg([-22, -30], o.legL || [-24 - 12 * st, -3], P.FLESH, 7, 29); leg([18, -30], o.legR || [20 + 14 * st, -3], P.FLESH, 7, 29);
      begin(sd + 2);
      shape([[-33, -52], [24, -55], [30, -28], [-31, -25]], P.FLESH, 4);
      blob(-4, -34, 15, 7, P.CREAM, 0, 14);
      shape([[15, -60], [29, -57], [31, -44], [17, -43]], P.RED, 3); [[20, -40], [27, -41]].forEach(q => tri([q[0] - 3, q[1]], [q[0], q[1] + 7], [q[0] + 3, q[1]], P.YELLOW, 1.8));
      at(30, -70, o.head || 0, 1, () => A.headDog(o, P, sd));
    }));
  };
  A.dogRun = function (ph, k) { k = k === undefined ? 1 : k; const s = Math.sin(ph), c = Math.cos(ph); return { legL: [-24 + 17 * c * k, -3 - Math.max(0, s) * 12 * k], legR: [20 - 17 * c * k, -3 - Math.max(0, -s) * 12 * k], lean: 0.1 * k, dy: Math.abs(c) * 6 * k, tail: -1.0 + 0.5 * Math.sin(ph * 2), head: 0.08 * Math.sin(ph * 2), prop: ph * 3 }; };

  // la tête du Crapaud seule (son haut du corps : deux yeux sur une bosse), autour de son cou
  A.headToad = function (o, P, sd) {
    begin(sd + 2); blob(0, -30, 48, 34, P.GREEN, 5, 30);
    begin(sd + 3); [[-20, -62], [22, -62]].forEach(e => blob(e[0], e[1], 15, 15, P.GREEN, 4, 18));
    begin(sd + 4); eye(-18, -62, 9, P.YELLOW, o); begin(sd + 5); eye(24, -62, 9, P.YELLOW, o);
    begin(sd + 6);
    if (o.mouth) shape([[-6, -34], [42, -38], [38, -38 + 20 * o.mouth], [-2, -34 + 14 * o.mouth]], INK, 0);
    else line([[-30, -30], [4, -22], [44, -32]], 3, INK, 0.4);
    begin(sd + 8); horns(1, -70, 78 * (o.hornW || 1), hornK(o, -1), hornK(o, 1));
  };

  // ---------------------------------------------------------------- distribution : les quatre héros par leur nom de classe
  A.hero = function (name, x, y, u, o) { return (A[name] || A.rat)(x, y, u, o); };
  A.HEROES = ['rat', 'toad', 'owl', 'snake'];
  A.ALL = ['rat', 'toad', 'owl', 'snake', 'fish', 'dog'];
  A.CLASSE = { rat: 'rat', toad: 'crapaud', owl: 'hibou', snake: 'serpent', fish: 'poisson', dog: 'chien' };
  A.height = { rat: 150, toad: 128, owl: 154, snake: 122, fish: 110, dog: 112, taupe: 134 };
  A.COLOR = { rat: C.RED, toad: C.GREEN, owl: C.YELLOW, snake: C.BLUE, fish: C.RED, dog: C.FLESH };
})();
