// Film de fin : « le Paradis se referme comme un livre ».
// L'horloge du film commence à -PRE (le prélude) : toutes les autres heures sont comptées depuis le premier bond.
// -2,7 – 0 s  le prélude : comme au combat, trois cartes de héros face à la carte de Melchisédech ; un par un, les héros
//             crèvent leur carte et en sortent (demande de Loïc, 10 déc. : « on voit les personnages sortir de leur carte »)
// 0 – 4,5 s   le dernier coup : trois héros frappent la carte de Melchisédech, elle se fissure, elle éclate
// 4,5 – 10,15 l'œil s'enfuit en traînant le possédé au bout de trois fils ; trois coups, trois fils coupés
// 10,15 – 15,8 la couleur revient, les cornes tombent, le chapeau retombe du ciel, on se serre ; le sol gronde
// 15,8 – 21,45 la caméra s'élève : tout cela était un livre en relief, posé sur une Terre sans couleur
// 21,45 – 27,1 le livre se referme : la course sur la page, le saut, le claquement
// 27,1 – 32,75 la poussière retombe, le fermoir se ferme tout seul
// 32,75 – 44   la couleur sort du livre et gagne le pays ; le soleil se lève ; ils s'en vont
// 44 – 51      sur la couverture, l'œil se rouvre. Il reste toujours un reste.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, V = CN.V, A = CN.A, M = CN.M, Bk = CN.Bk, Fu = CN.Fu, D = CN.D, INK = C.INK;
  const { shape, blob, line, limb, dot, tri, at, begin, hash, clamp, lerp, seg, E, TAU, mixc, kf, almond, rays, ring, P3 } = CN;
  const PW = Bk.PW, PD = Bk.PD, ss = Bk.ss, YE = Bk.YE, S = Math.sin, Co = Math.cos;
  const ZS = 320;                    // le plan de l'action (profondeur sur la page)
  const CS = 0.62, CX = 560;         // la carte de Melchisédech : son échelle, sa place sur la page de droite
  const T = { hit: 1.16, rel: 1.95, A: 4.5, c: [8.9, 9.35, 9.8], B: 10.15, crane: 15.8, tilt: 20.3, chase: 21.45, slam: 27.1, wide: 27.45, s7: 32.75, s8: 38.4, s9: 44.05, end: 50.3 };
  const PRE = 2.7;                   // le prélude : sa durée (l'image 0 du film est à l'heure -PRE)
  const Vi = CN.Vi = { T, PRE };
  // ---------------------------------------------------------------- la distribution : l'équipe (opt.party, quatre héros parmi six) et le possédé (opt.poss)
  // Loïc, 10 déc. : « il faut des animations différentes en fonction des héros choisis », « en fonction de la composition de l'équipe […]
  // et aussi en fonction du personnage qui est possédé ». Sans opt.party : les quatre héros de départ.
  const ALL = ['snake', 'toad', 'rat', 'owl', 'fish', 'dog'], BASE = ['snake', 'toad', 'rat', 'owl'];
  const SEQ = ['owl', 'snake', 'fish', 'dog', 'toad', 'rat'];        // le rang des alliés : le premier frappe en bas, le deuxième en haut, le troisième au milieu
  const CARRY = ['toad', 'dog', 'owl', 'rat', 'snake', 'fish'];      // qui emporte la Taupe (le premier qui est là)
  const HOW = { toad: 'arms', rat: 'arms', dog: 'ride', owl: 'claws', snake: 'ride', fish: 'ride' };   // à bout de bras, sur son dos, dans ses serres
  const partyOf = Vi.partyOf = function (opt) { let p = opt && opt.party; if (typeof p === 'string') p = p.split(/[^a-z]+/).filter(Boolean); p = (p || []).filter((n, i, a) => ALL.indexOf(n) >= 0 && a.indexOf(n) === i); return p.length === 4 ? p : null; };
  function castOf(opt) {
    opt = opt || {}; const party = partyOf(opt); let poss = ALL.indexOf(opt.poss) >= 0 ? opt.poss : 'snake', allies;
    if (party) { if (party.indexOf(poss) < 0) poss = party[0]; allies = SEQ.filter(n => n !== poss && party.indexOf(n) >= 0); }
    else allies = BASE.indexOf(poss) >= 0 ? SEQ.filter(n => n !== poss && BASE.indexOf(n) >= 0) : ['owl', 'toad', 'rat'];
    const carrier = CARRY.filter(n => allies.indexOf(n) >= 0)[0];
    return { poss, allies, carrier, ci: allies.indexOf(carrier), how: HOW[carrier], party: party || BASE };
  }
  Vi.castOf = castOf; Vi.ALL = ALL; Vi.BASE = BASE;
  const U = fn => { const u = G.u; G.u = 1; try { fn(); } finally { G.u = u; } };

  // ---------------------------------------------------------------- les fissures de la carte (toile d'araignée autour du point frappé)
  const CR = (() => {
    const Cc = [190, 380], N = 9, B = [18, 18, 494, 782], R = [], cells = [];
    const hitB = a => { const dx = Co(a), dy = S(a); let t = 1e9; if (dx > 1e-6) t = Math.min(t, (B[2] - Cc[0]) / dx); if (dx < -1e-6) t = Math.min(t, (B[0] - Cc[0]) / dx); if (dy > 1e-6) t = Math.min(t, (B[3] - Cc[1]) / dy); if (dy < -1e-6) t = Math.min(t, (B[1] - Cc[1]) / dy); return t; };
    const pt = (a, r) => [Cc[0] + Co(a) * r, Cc[1] + S(a) * r];
    for (let j = 0; j < N; j++) { const a = (j + (hash(j, 1, 7) - 0.5) * 0.55) / N * TAU + 0.22, Dm = hitB(a); R.push({ a, p1: pt(a + (hash(j, 2, 7) - 0.5) * 0.2, Math.max(36, Dm * (0.18 + 0.08 * hash(j, 3, 7)))), p2: pt(a + (hash(j, 4, 7) - 0.5) * 0.16, Dm * (0.5 + 0.14 * hash(j, 5, 7))), pB: pt(a, Dm) }); }
    const corners = [[B[2], B[3]], [B[0], B[3]], [B[0], B[1]], [B[2], B[1]]].map(q => ({ p: q, a: Math.atan2(q[1] - Cc[1], q[0] - Cc[0]) }));
    for (let j = 0; j < N; j++) {
      const r0 = R[j], r1 = R[(j + 1) % N], a0 = r0.a, a1 = r1.a + (j === N - 1 ? TAU : 0);
      cells.push([Cc, r0.p1, r1.p1]); cells.push([r0.p1, r0.p2, r1.p2, r1.p1]);
      const cs = corners.map(q => { let a = q.a; while (a < a0) a += TAU; return { p: q.p, a }; }).filter(q => q.a < a1).sort((x, y) => x.a - y.a);
      if (cs.length) { const m = [(r0.p2[0] + r1.p2[0]) / 2, (r0.p2[1] + r1.p2[1]) / 2]; cells.push([r0.p2, r0.pB, cs[0].p, m]); cells.push([m, cs[0].p].concat(cs.slice(1).map(q => q.p), [r1.pB, r1.p2])); }
      else cells.push([r0.p2, r0.pB, r1.pB, r1.p2]);
    }
    const shards = cells.map((pts, i) => { const cen = [0, 0]; pts.forEach(p => { cen[0] += p[0] / pts.length; cen[1] += p[1] / pts.length; }); const dx = cen[0] - Cc[0], dy = cen[1] - Cc[1], d = Math.hypot(dx, dy) || 1, sp = 300 + 620 * hash(i, 6, 7);
      return { pts, cen, v: [dx / d * sp + (hash(i, 9, 7) - 0.5) * 160, dy / d * sp * 0.8 - 260 - 280 * hash(i, 7, 7)], w: (hash(i, 8, 7) - 0.5) * 11, w2: 3 + 7 * hash(i, 10, 7), ph: hash(i, 11, 7) * TAU }; });
    return { Cc, N, R, shards };
  })();
  function partial(pts, len) { const out = [pts[0]]; let acc = 0; for (let i = 1; i < pts.length; i++) { const d = Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]); if (acc + d >= len) { const k = (len - acc) / d; out.push([lerp(pts[i - 1][0], pts[i][0], k), lerp(pts[i - 1][1], pts[i][1], k)]); return out; } acc += d; out.push(pts[i]); } return out; }
  const plen = pts => { let a = 0; for (let i = 1; i < pts.length; i++) a += Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]); return a; };
  // p : avancée des fissures (0..1) ; glow : la lumière rouge qui passe au travers (0..1). Repère de la carte.
  function cracks(p, glow) {
    if (p <= 0) return; const c = G.ctx, segs = [];
    CR.R.forEach((r, j) => { const full = [CR.Cc, r.p1, r.p2, r.pB], pj = clamp(p * 1.3 - 0.3 * hash(j, 12, 7), 0, 1); if (pj > 0) segs.push([partial(full, plen(full) * pj), 5.5]);
      const n = CR.R[(j + 1) % CR.N]; if (p > 0.26 + 0.2 * hash(j, 13, 7)) segs.push([[r.p1, n.p1], 4]); if (p > 0.6 + 0.3 * hash(j, 14, 7)) segs.push([[r.p2, n.p2], 4]); });
    U(() => {
      if (glow > 0.01) { c.save(); c.globalAlpha *= glow; segs.forEach((s, i) => { begin(2100 + i); line(s[0], s[1] * 3.4, C.RED, 1); }); segs.forEach((s, i) => { begin(2100 + i); line(s[0], s[1] * 1.9, C.YELLOW, 1); }); c.restore(); }
      segs.forEach((s, i) => { begin(2100 + i); line(s[0], s[1] * 2.3, '#fbf6ea', 1); });
      segs.forEach((s, i) => { begin(2100 + i); line(s[0], s[1], INK, 1); });
    });
  }
  // la pose où Melchisédech se fige : il levait le bras
  const tlOf = t => t < 0.2 ? 0 : lerp(0.3, 0.74, E.io2(seg(t, 0.2, 1.05)));
  const cardStill = poss => CN.still('eclats_' + poss, 512, 800, () => { Fu.card(poss, Fu.poseAt(0.74, 0.74), { lookX: 0, lookY: 0.4 }); cracks(1, 0.9); });
  // les éclats : tau = temps depuis l'explosion ; repère de la scène, origine au pied de la carte
  function shards(poss, tau) {
    const c = G.ctx, img = cardStill(poss);
    CR.shards.forEach(sh => {
      const x = (sh.cen[0] - 256) * CS + sh.v[0] * tau * CS, y = (sh.cen[1] - 800) * CS + (sh.v[1] * tau + 0.5 * 1750 * tau * tau) * CS; if (y > 260 || tau > 2.4) return;
      const sx = Co(sh.ph + sh.w2 * tau * 1.0) * 0.5 + 0.5 > 0.14 ? Co(sh.w2 * tau) : Co(sh.w2 * tau);
      c.save(); c.translate(x, y); c.rotate(sh.w * tau); c.scale(CS * (Math.abs(sx) < 0.08 ? 0.08 : sx), CS); c.translate(-sh.cen[0], -sh.cen[1]);
      c.beginPath(); sh.pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath();
      if (sx > 0) { c.save(); c.clip(); c.drawImage(img, 0, 0); c.restore(); } else { c.fillStyle = '#e4d8ba'; c.fill(); }
      c.lineWidth = 6; c.strokeStyle = INK; c.lineJoin = 'round'; c.stroke(); c.restore();
    });
  }

  // ---------------------------------------------------------------- petits accessoires
  // l'œil de Melchisédech, sorti de ses habits : il est tout ce qui reste de lui
  function eyeProp(x, y, o) {
    o = o || {}; const k = o.k === undefined ? 1 : o.k, c = G.ctx;
    U(() => { c.save(); c.translate(x, y); c.rotate(o.rot || 0); c.scale(k, k);
      begin(2300); if (o.rays !== 0) rays(0, 0, 21, 33 + 5 * (o.mad || 0), 42 + 12 * (o.mad || 0), 12, C.CREAM, C.RED, 2.6, o.spin || 0);
      begin(2302); almond(0, 0, 27, 16, '#d8392b', { slit: 1, open: o.open === undefined ? 1 : o.open, lx: o.lx || 0, ly: o.ly || 0, pupil: o.pupil || 1, lw: 0.9 });
      c.restore(); });
  }
  // un fil : tendu de a à b ; slack > 0 : il pend
  function thread(a, b, slack, lw, seed) { U(() => { begin(2320 + (seed || 0)); const m = [(a[0] + b[0]) / 2 + (slack || 0) * 0.3, (a[1] + b[1]) / 2 + (slack || 0)]; const pts = slack ? [a, [(a[0] + m[0]) / 2 + slack * 0.1, (a[1] + m[1]) / 2 + slack * 0.6], m, [(b[0] + m[0]) / 2, (b[1] + m[1]) / 2 + slack * 0.6], b] : [a, b]; CN.withAmp(0.4, () => { const k = G.n; line(pts, (lw || 2.6) + 3, INK); G.n = k; line(pts, lw || 2.6, '#fbf6ea'); }); }); }
  // la couronne de Melchisédech
  function crownProp(x, y, rot, k) { const c = G.ctx; U(() => { c.save(); c.translate(x, y); c.rotate(rot || 0); c.scale(CS * (k || 1), CS * (k || 1)); begin(2340); Fu.crown(); c.restore(); }); }
  // le tas des habits vides : k de 0 (debout, pleins) à 1 (à terre)
  function heap(x, y, k, sq) { A.melch(x, y, 1.72, { noChair: true, noEye: true, noCrown: true, slump: clamp(k, 0, 1), sq: (sq || 0) + 0.3 * clamp(k, 0, 1), armL: [-62 - 14 * k, -50 + 38 * k], armR: [62 + 14 * k, -50 + 38 * k], seed: 2360 }); }
  // croissant blanc d'un coup de lame
  function slash(x, y, rot, len, k) { if (k <= 0 || k >= 1) return; const c = G.ctx; U(() => { c.save(); c.translate(x, y); c.rotate(rot); c.globalAlpha *= 1 - k * k; const w = len * (0.5 + 0.5 * E.out3(k)), th = 26 * (1 - k); begin(2380); CN.withAmp(0.5, () => shape([[-w, 0], [-w * 0.5, -th * 0.7], [0, -th], [w * 0.5, -th * 0.7], [w, 0], [w * 0.5, -th * 0.25], [0, -th * 0.4], [-w * 0.5, -th * 0.25]], '#fbf6ea', 2.5)); c.restore(); }); }
  // silhouette : tout ce que dessine fn, d'une seule couleur
  function silhouette(c, color, fn) { const m = c.getTransform(); const cv = CN.layer(x => { x.setTransform(m); fn(); }); CN.tint(cv, color); c.save(); c.setTransform(1, 0, 0, 1, 0, 0); c.drawImage(cv, 0, 0); c.restore(); CN.release(cv); }
  Object.assign(Vi, { cracks, shards, eyeProp, thread, crownProp, heap, slash, silhouette, CR });

  // ---------------------------------------------------------------- la première partie, sur la scène (0 – 21,45 s)
  // où frappe chaque animal : de ses pieds au bout de son arme, dans la pose du coup
  const TIP = { rat: [129, -60], toad: [176, -24], owl: [148, -41], snake: [86, -34], fish: [40, -40], dog: [70, -70] };
  const STRIKE = { rat: { lean: 0.55, armR: -0.5 }, toad: { lean: 0.5, armR: -0.5 }, owl: { lean: 1.3, wingL: 0.3, wingR: 0.3, peck: 0 }, snake: {} };
  const WIND = { rat: { armR: -2.3 }, toad: { armR: -2.2 }, owl: { lean: 0.9 }, snake: {} };
  const X0 = [196, 84, -30], TGT = [[488, -124], [488, -366], [519, -256]], TL = [0.56, 0.64, 0.72], TH = [0.98, 1.07, T.hit], LAND = [318, 214, 110];
  // ---- le prélude : les cartes des héros (comme à la fin du film de fusion), d'où ils sortent un par un, le plus proche de Melchisédech d'abord
  const HS = 0.33, HCX = [205, 30, -145];                      // leur échelle, leur place (le pied de la carte)
  const TP = [-1.62, -1.27, -0.92], FLY = 0.44;                  // l'instant où chacun crève sa carte ; la durée de son bond
  const OUT0 = i => [HCX[i] + 6, -78], LOOK0 = [1, -0.25];       // d'où il sort (le milieu de l'image) ; il fixe Melchisédech
  const damp = (d, f, k) => d < 0 ? 0 : Math.exp(-d * k) * Co(d * f);
  // où en est la carte du héros i : elle se ramasse, il la crève, elle bascule ; elle est soufflée quand il bondit
  function heroCardAt(i, t) {
    const st = { dx: 0, dy: 0, rot: 0, sq: 0, hole: 0, glow: 0 }, d = t - TP[i];
    if (d < 0) { const a = ss(TP[i] - 0.36, TP[i] - 0.03, t); st.sq = 0.1 * a; st.rot = -0.05 * a; st.dx = a * 1.8 * S(t * 71 + i * 2); st.glow = a; st.dy = -2.5 * (0.5 + 0.5 * S(t * 2.6 + i * 1.9)) * (1 - a); }
    else {
      st.hole = 0.9 * (0.5 + 0.5 * E.out3(clamp(d / 0.1, 0, 1))); st.sq = -0.14 * damp(d, 21, 8); st.glow = Math.max(0, 1 - d / 0.2);
      st.rot = -0.2 * damp(d, 10, 3.4) - 0.05 * (1 - Math.exp(-d * 3)); st.dx = -15 * (1 - Math.exp(-d * 6)); st.dy = -18 * E.arc(clamp(d / 0.28, 0, 1));
    }
    const db = t - TL[i]; if (db > 0) { st.dx -= 1600 * db; st.dy += -640 * db + 1000 * db * db; st.rot -= 9 * db; }
    return st;
  }
  function heroCard(i, name, t, st) {
    const c = G.ctx; c.save(); c.translate(HCX[i] + st.dx, st.dy); c.rotate(st.rot); if (st.sq) c.scale(1 + st.sq * 0.45, 1 - st.sq);
    c.translate(-256 * HS, -800 * HS); c.scale(HS, HS);
    window.drawCard(A.CLASSE[name], c, 'idle', t + 20 + i * 0.37, 0, 0);
    if (st.hole > 0.01 && Vi.hole) Vi.hole(st.hole);
    if (st.glow > 0.01) U(() => { c.save(); c.globalAlpha *= clamp(st.glow, 0, 1); begin(2530 + i); CN.withAmp(1.5, () => line([[10, 10], [502, 10], [502, 790], [10, 790], [10, 10]], 22, C.YELLOW, 1.5)); c.restore(); });
    c.restore();
  }
  // les lambeaux de papier quand il crève sa carte (d = temps depuis) ; repère de la scène
  function confetti(i, d, cols) {
    if (d < 0 || d > 1.2) return; const c = G.ctx, O = [HCX[i], -135];
    U(() => { for (let j = 0; j < 16; j++) { const a = hash(j, 1 + i, 33) * TAU, sp = 160 + 420 * hash(j, 2 + i, 33), x = O[0] + Co(a) * sp * d * (1 - 0.25 * d), y = O[1] + S(a) * sp * 0.8 * d - 150 * d + 640 * d * d, r = 7 + 11 * hash(j, 3 + i, 33), rot = a + d * (6 + 9 * hash(j, 4, 33)) * (j % 2 ? 1 : -1);
      if (y > -4) continue; c.save(); c.globalAlpha *= clamp((1.2 - d) / 0.4, 0, 1); begin(2540 + i * 20 + j); at(x, y, rot, 1, () => shape([[-r, -r * 0.5], [r * 0.9, -r * 0.7], [r * 0.5, r * 0.6], [-r * 0.7, r * 0.5]], cols[j % cols.length], 3)); c.restore(); } });
  }
  const CONF = { rat: [C.RED, C.YELLOW], toad: [C.GREEN, C.YELLOW], owl: [C.BLUE, C.RED], snake: [C.BLUE, C.YELLOW], fish: [C.BLUE, C.RED], dog: [C.FLESH, C.BLUE] };
  const CUTX = [404, 742, 326], CUTLAND = [748, 420, 838];      // d'où ils bondissent pour couper les fils, où ils retombent
  const pose = (n, kind, t, ph, extra) => Object.assign({}, M.pose(n, kind, t, ph), M.armed(n), extra || {});
  // l'œil : où il est, où il regarde
  function eyeAt(t) {
    if (t < T.A) return null;
    let p = kf(t, [[T.A, [CX, -352]], [4.95, [CX, -398], E.out5], [6.4, [566, -392]], [8.6, [590, -412]], [T.c[2], [598, -420]]]);
    p = [p[0] + 5 * S(t * 2.1), p[1] + 7 * S(t * 3.3)];
    T.c.forEach((tc, i) => { if (t > tc) { const d = t - tc; p[1] -= (i === 2 ? 0 : 16) * Math.exp(-d * 5) * Co(d * 22); } });
    if (t > T.c[2]) { const k = (t - T.c[2]) / 0.42; p = [p[0] + 520 * k * k + 46 * S(k * 14), p[1] - 760 * k * k * (0.6 + 0.4 * k)]; }
    const look = t < 5.0 ? [0, 0.4] : t < 6.4 ? [-0.75, 0.9] : t < 7.0 ? [0.5, -0.7] : t < 7.6 ? [-0.6, 0.9] : t < T.c[0] ? [0.5, -0.8] : [-(0.5 + 0.4 * S(t * 31)), 0.9];
    return { p, look, mad: t < 6.4 ? 1 : t > T.c[0] ? 1.6 : 0.6, pupil: t > T.c[0] ? 0.55 : 1 };
  }
  // le possédé : pantin au bout des fils, puis libre
  function possAt(t, cast) {
    const n = cast.poss, at_ = M.AT[n], ey = eyeAt(t);
    if (t < T.A) return null;
    if (t < T.B) {
      // l'angle du pantin
      let r = 0.5 * Math.exp(-0.8 * (t - 4.62)) * Co(5.0 * (t - 4.62)) * ss(4.5, 4.7, t);
      [[5.3, 0.16], [5.9, -0.2], [6.5, 0.3]].forEach(q => { const d = t - q[0]; if (d > 0) r += q[1] * Math.exp(-2.2 * d) * S(7 * d); });
      const d1 = t - T.c[0], d2 = t - T.c[1], d3 = t - T.c[2];
      if (d1 > 0) r += 0.2 * Math.exp(-2.5 * d1) * S(11 * d1);
      const one = d2 > 0 ? ss(0, 0.22, d2) : 0; if (d2 > 0) r += 0.75 * one + 0.3 * Math.exp(-2.4 * d2) * S(10 * d2);
      // le point d'attache : entre les deux cornes, puis à la seule corne qui tient
      const top = [(at_.hornL[0] + at_.hornR[0]) / 2, (at_.hornL[1] + at_.hornR[1]) / 2], a = [lerp(top[0], at_.hornR[0], one), lerp(top[1], at_.hornR[1], one)];
      const L = 70, hp = [ey.p[0] + S(r * 0.6) * L * -1 + 0, ey.p[1] + 22 + Co(r * 0.6) * L];
      let pl, limp = 1;
      if (t < 4.95) { const k = E.out3(seg(t, T.A, 4.95)); pl = M.hang([lerp(CX, hp[0], k), lerp(-150, hp[1], k)], a, r, 1, true); }
      else pl = M.hang(hp, a, r, 1, true);
      if (d3 > 0) { const k = clamp(d3 / (T.B - T.c[2]), 0, 1), h0 = M.hang(hp0(cast), a, r, 1, true); pl = { x: lerp(h0.x, CX + 6, k), y: lerp(h0.y, -44, k * k), u: 1, flip: true, rot: lerp(r, -1.35, E.io2(k)) }; }
      // le pantin se dresse quand l'œil tire les fils
      const up = ss(5.25, 5.45, t) * (1 - ss(T.c[0], T.c[0] + 0.12, t)), head = ss(5.25, 5.45, t) * (1 - ss(T.c[1], T.c[1] + 0.12, t));
      const jerk = 0.5 + 0.5 * S(t * 9) * ss(5.9, 6.1, t) * (1 - ss(6.9, 7.1, t));
      let po = M.mix(M.pose(n, 'limp', t), Object.assign({}, M.pose(n, 'menace', t), M.armed(n)), up * (0.75 + 0.25 * jerk));
      po = Object.assign({}, po, { demon: 0.3, slit: 1, hornL: 1, hornR: 1, hat: 0, blink: head > 0.5 ? 0 : 1, shut: head < 0.5 });
      if (head < 0.5 && n !== 'snake') po.mouth = 0;
      return { pl, pose: po, strings: [d1 < 0 ? M.local(pl, at_.back) : null, d2 < 0 ? M.local(pl, at_.hornL) : null, d3 < 0 ? M.local(pl, at_.hornR) : null], r };
    }
    // sur le tas d'habits : couché, puis assis, puis debout
    const sit = E.io2(seg(t, 11.15, 11.6)), dem = 0.3 * (1 - E.io2(seg(t, T.B + 0.05, 10.7))), b = E.arc(seg(t, T.B, T.B + 0.36)) * 26;
    const hatOn = t >= 11.95, hug = ss(12.3, 12.7, t) * (1 - ss(13.9, 14.2, t)), rum = ss(14.0, 14.4, t);
    let po = M.mix(M.pose(n, 'limp', t), M.pose(n, 'sit', t), sit);
    po = Object.assign({}, po, { demon: dem, slit: t < 10.95 ? 1 : 0, hornL: t < 10.5 ? 1 : 0, hornR: t < 10.8 ? 1 : 0, hat: hatOn ? 1 : 0, blink: t < 10.95 ? 1 : (t < 11.1 ? 0 : M.blink(t, n)), shut: t < 10.95 });
    if (t > 11.6 && t < 11.95) po.look = [0, -1];
    if (hatOn) { const k = seg(t, 11.95, 12.25); po.sq = (po.sq || 0) + 0.2 * (1 - E.out3(k)) * Co(k * 9); po.happy = t < 14.0; }
    if (hug > 0) po.sq = (po.sq || 0) + 0.07 * hug * (1 + S(t * 9));
    if (rum > 0) { po = Object.assign({}, po, { happy: false, wide: true, look: [S(t * 3.1) > 0 ? 1 : -1, -0.3] }); }
    return { pl: { x: CX + 6 - 14 * sit, y: -44 + 6 * sit - b, u: 1, flip: true, rot: -1.35 * (1 - sit) }, pose: po, free: true };
  }
  const hp0 = cast => { const ey = eyeAt(T.c[2]); return [ey.p[0], ey.p[1] + 22 + 70]; };

  // un allié (i = 0, 1, 2) pendant la première partie : son placement et sa pose
  function allyAt(i, t, cast) {
    const n = cast.allies[i], tip = TIP[n], hitF = [TGT[i][0] - tip[0], TGT[i][1] - tip[1]];
    const strike = Object.assign({}, M.pose(n, 'strike', t), M.armed(n), STRIKE[n]), fly = Object.assign({}, M.pose(n, 'fly', t, t * 30), M.armed(n), WIND[n]);
    if (t < TL[i]) {
      const tp = TP[i], tl = tp + FLY;
      if (t < tp) return { hidden: true, pl: { x: OUT0(i)[0], y: OUT0(i)[1], u: 0.7 }, pose: pose(n, 'idle', 0) };                 // encore dans sa carte
      if (t < tl) {                                                                                                                   // il la crève et bondit devant elle
        const k = seg(t, tp, tl), p = M.arc(OUT0(i), [X0[i], 0], k, 100);
        return { pl: { x: p[0], y: p[1], u: lerp(0.7, 1, E.out2(k)), rot: n === 'rat' ? TAU * E.io2(k) : 0.25 * E.arc(k) }, pose: Object.assign({}, fly, { sq: -0.14 * E.arc(clamp(k * 2.4, 0, 1)) }), out: k };
      }
      const d = t - tl, sq = 0.32 * (1 - E.out3(clamp(d / 0.36, 0, 1))), k = E.out3(seg(t, 0.12 + 0.06 * i, TL[i] - 0.05));
      return { pl: { x: X0[i] - 14 * k, y: 0, u: 1 }, pose: M.mix(pose(n, 'idle', t, 0, { sq, look: LOOK0, blink: M.blink(t + 33, n) }), pose(n, 'ready', t), k), landed: d };
    }
    if (t < TH[i]) { const k = seg(t, TL[i], TH[i]), p = M.arc([X0[i] - 14, 0], hitF, E.in2(k) * 0.35 + k * 0.65, 46); return { pl: { x: p[0], y: p[1], u: 1 }, pose: M.mix(fly, strike, ss(0.72, 0.98, k)), trail: k }; }
    if (t < T.rel) { const d = t - TH[i], j = 3.2 * Math.exp(-d * 5); return { pl: { x: hitF[0] + j * S(d * 90 + i), y: hitF[1] + j * Co(d * 77 + i), u: 1 }, pose: strike, hit: d }; }
    if (t < 2.45) { const k = seg(t, T.rel + 0.03 * i, 2.42 + 0.01 * i), p = M.arc(hitF, [LAND[i], 0], k, 74); return { pl: { x: p[0], y: p[1], u: 1, rot: n === 'rat' ? -TAU * E.io2(k) : -0.7 * E.arc(k) }, pose: pose(n, 'fall', t, t * 26) }; }
    if (t < T.A) {
      const sq = 0.3 * (1 - E.out3(seg(t, 2.45, 2.8))), back = 34 * E.io2(seg(t, 3.3, 4.15)), br = ss(4.15, 4.4, t);
      let po = pose(n, 'look', t, 0, { sq: sq + 0.1 * br, lean: -0.1 * ss(3.3, 3.8, t) - 0.2 * br, look: [1, -0.5] }); if (br > 0.5) po.blink = 1;
      return { pl: { x: LAND[i] - back, y: 0, u: 1 }, pose: po };
    }
    const bx = LAND[i] - 34 - 74;
    if (t < 7.3) {
      const k = E.out3(seg(t, T.A, 5.0)), rec = ss(5.0, 5.6, t), fl = E.arc(seg(t, 6.5, 6.95));
      let po = pose(n, 'look', t, 0, { lean: -0.42 * (1 - rec), sq: 0.12 * (1 - rec), look: [0.7, -0.9] }); if (t < 5.0) po.blink = 1; if (fl > 0.05) { po.wide = true; po.lean = -0.2 * fl; }
      return { pl: { x: LAND[i] - 34 - 74 * k - 22 * ss(6.5, 6.7, t), y: 0, u: 1, dy: 22 * fl }, pose: po };
    }
    const tc = T.c[i], t0 = tc - 0.42, sx = CUTX[i], left = sx > 600, eyc = eyeAt(tc).p, sp = [eyc[0] + (i === 0 ? -20 : i === 1 ? -12 : 12), eyc[1] + 58];
    const cutF = [sp[0] - (left ? -1 : 1) * tip[0] * 0.8, sp[1] - tip[1] * 0.6 + 20];
    if (t < t0 - 0.36) {               // il court se placer sous les fils
      const ts = 7.3 + 0.18 * i, te = Math.min(t0 - 0.4, ts + 0.95), k = E.io2(seg(t, ts, te)), x = lerp(bx - 22, sx, k), moving = k > 0.02 && k < 0.98;
      return { pl: { x, y: 0, u: 1, flip: moving ? false : left }, pose: moving ? pose(n, 'run', t, t * 24) : pose(n, 'look', t, 0, { look: [left ? -0.4 : 0.6, -0.9] }) };
    }
    if (t < t0) { const k = E.out3(seg(t, t0 - 0.36, t0 - 0.04)); return { pl: { x: sx, y: 0, u: 1, flip: left }, pose: M.mix(pose(n, 'look', t), pose(n, 'ready', t), k) }; }
    if (t < tc) { const k = seg(t, t0, tc), p = [lerp(sx, cutF[0], k), lerp(0, cutF[1], E.out2(k))]; return { pl: { x: p[0], y: p[1], u: 1, flip: left }, pose: Object.assign(M.mix(fly, strike, ss(0.8, 1, k)), { sq: -0.16 * E.arc(k) }), trail: k, up: true }; }
    const land = CUTLAND[i], tl = tc + 0.46;
    if (t < tl) { const k = seg(t, tc, tl), p = [lerp(cutF[0], land, k), lerp(cutF[1], 0, k * k)]; return { pl: { x: p[0], y: p[1], u: 1, flip: left }, pose: k < 0.25 ? strike : pose(n, 'fall', t, t * 26), cut: k, sp }; }
    // après son coup : il regarde tomber son ami, puis s'approche, puis on se serre
    const sq = 0.3 * (1 - E.out3(seg(t, tl, tl + 0.35))), side = land > CX ? 1 : -1;
    const near = [CX - 128, CX + 122, CX + 214][i === 1 ? 0 : i === 0 ? 1 : 2], hugX = [CX - 62, CX + 66, CX + 124][i === 1 ? 0 : i === 0 ? 1 : 2];
    const endX = i === 1 ? 430 : (cast.ci === 2 ? (i === 2 ? 640 : 730) : (i === 0 ? 640 : 730));
    const k1 = E.io2(seg(t, T.B + 0.2 + 0.1 * i, 11.3)), kh = E.back(seg(t, 12.3 + 0.07 * i, 12.62 + 0.07 * i)) * (1 - E.io2(seg(t, 14.0, 14.5))), k3 = E.io2(seg(t, 14.6, 15.4));
    let x = lerp(lerp(land, near, k1), hugX, kh); x = lerp(x, endX, k3);
    const y = -30 * clamp(kh, 0, 1) * (Math.abs(hugX - CX) < 100 ? 1 : 0.3);
    let po;
    if (t < T.B + 0.2) po = pose(n, 'look', t, 0, { sq, look: [-side * 0.7, -0.6 + 1.2 * seg(t, T.c[2], T.B)] });
    else if (t < 12.05) po = Object.assign({}, k1 > 0.03 && k1 < 0.97 ? M.pose(n, 'walk', t, t * 13) : M.pose(n, 'idle', t), { look: [0.6, 0.2] });
    else if (t < 14.0) { po = M.pose(n, 'cheer', t, t * 11 + i * 2); if (kh > 0.6) { po.dy = (po.dy || 0) * 0.4; po.sq = 0.06 * (1 + S(t * 9 + i)); } }
    else po = Object.assign({}, k3 > 0.03 && k3 < 0.97 ? M.pose(n, 'walk', t, t * 13) : M.pose(n, 'idle', t), { wide: true, look: [S(t * 2.7 + i) > 0 ? 1 : -1, -0.4], blink: 0 });
    const moving3 = k3 > 0.03 && k3 < 0.97, face = moving3 ? (endX < x ? true : false) : (x > CX + 6);
    return { pl: { x, y, u: 1, flip: t < T.B + 0.2 ? left : face }, pose: po };
  }
  Object.assign(Vi, { allyAt, possAt, eyeAt, TIP, CX, CS, ZS, U });

  // traînée de vitesse derrière un héros qui bondit
  function trail(pl, k, up) { const c = G.ctx; U(() => { c.save(); c.globalAlpha *= 0.75 * E.arc(clamp(k, 0, 1)); begin(2400); for (let i = 0; i < 4; i++) { const yy = pl.y - 30 - i * 26, l = 70 + 50 * hash(i, 3, 2); if (up) line([[pl.x - 40 + i * 26 * (pl.flip ? -1 : 1), pl.y + 20], [pl.x - 40 + i * 26 * (pl.flip ? -1 : 1) - (pl.flip ? -1 : 1) * 14, pl.y + 20 + l]], 3.5, INK, 0.5); else line([[pl.x - 46, yy], [pl.x - 46 - l, yy + 8]], 3.5, INK, 0.5); } c.restore(); }); }

  // la scène : tout ce qui joue sur le plan de l'action, dans l'ordre. Repère : x du monde, y vers le bas, 0 = la page.
  function stage1(c, t, cast, fx) {
    fx = fx || {};
    const n = cast.poss, hs = t >= T.hit && t < T.rel, tf = hs ? T.hit : t;
    // ---- le prélude : les cartes des héros
    if (t < 1.4 && !fx.noActors) [2, 1, 0].forEach(i => heroCard(i, cast.allies[i], t, heroCardAt(i, t)));
    // ---- la carte de Melchisédech
    if (t < T.A) {
      let rot = 0; TH.forEach((th, i) => { const d = t - th; if (d >= 0) rot += (i === 2 ? 0.085 : 0.03) * (hs || t < T.hit ? 1 : 1); });
      if (t < 0.5) TP.forEach(tp => { rot += 0.028 * damp(t - tp, 17, 6); });
      if (t >= T.rel) { const d = t - T.rel; rot = 0.145 * Math.exp(-d * 3.2) * Co(d * 7.5); }
      const sh = ss(3.3, 4.4, t), jx = sh * 3.2 * S(t * 61), jy = sh * 2.2 * S(t * 47), suck = 1 - 0.07 * E.in2(seg(t, 4.2, 4.5));
      const P = Fu.poseAt(tlOf(tf), tf), cp = t < T.hit ? 0 : hs ? 0.5 * E.out2(seg(t, T.hit + 0.17, T.rel)) : t < 3.3 ? 0.5 : 0.5 + 0.5 * E.io2(seg(t, 3.3, 4.2));
      const seen = TP.filter(tp => t >= tp).length, look = t < T.hit ? [-0.5 - 0.12 * seen, 0.2] : t < 2.6 ? [0, 0] : [0.9 * S(t * 5.2), 0.5];      // son œil suit chaque héros qui sort
      c.save(); c.translate(CX + jx, jy); c.rotate(rot); c.scale(suck, suck); c.translate(-256 * CS, -800 * CS); c.scale(CS, CS);
      Fu.card(n, P, { lookX: look[0], lookY: look[1], eyeOpen: t > T.hit && t < 2.2 ? 1 : undefined });
      cracks(cp, ss(3.3, 4.3, t) * (0.75 + 0.25 * S(t * 23)));
      c.restore();
      // les petits bouts qui se détachent
      U(() => { begin(2420); [[2.9, -70, -330], [3.5, 40, -250], [3.8, -30, -180], [4.05, 60, -390], [4.2, -90, -260], [4.3, 20, -120]].forEach((q, i) => { const d = t - q[0]; if (d > 0 && d < 0.9) { const yy = q[2] + 900 * d * d - 60 * d; if (yy < 0) at(CX + q[1] + 30 * d * (i % 2 ? 1 : -1), yy, d * 9 * (i % 2 ? 1 : -1), 1, () => shape([[-9, -6], [8, -8], [10, 5], [-6, 8]], '#e4d8ba', 3)); } }); });
    }
    // ---- après l'explosion : l'œil, les fils, le possédé, les habits, la couronne
    const ey = eyeAt(t), po = possAt(t, cast);
    if (t >= T.A) {
      const kheap = E.out3(seg(t, T.A, 5.1)), bsq = t > T.B ? 0.34 * Math.exp(-(t - T.B) * 6) * Co((t - T.B) * 16) : 0;
      if (po && !po.free && t < 4.95) M.draw(n, po.pl, po.pose);
      if (!fx.noDebris) heap(CX, 0, kheap, bsq + 0.05 * ss(12.3, 12.7, t) * (1 - ss(13.9, 14.2, t)));
      // la couronne : elle saute, retombe, roule
      if (!fx.noDebris) { const d = t - T.A, land = 0.95; let cx, cy, cr; if (d < land) { const k = d / land; cx = lerp(CX, CX + 196, k); cy = -430 - 330 * 4 * k * (1 - k) * 0.5 + 430 * k * k; cr = k * 9; } else { const d2 = d - land, b = M.bounce(clamp(d2 / 1.1, 0, 1), 3); cx = CX + 196 + 62 * (1 - Math.exp(-d2 * 2.2)); cy = -70 * b; cr = 9 + (1 - Math.exp(-d2 * 2.2)) * 3.56 + 0.25 * Math.exp(-d2 * 1.5) * S(d2 * 9); }
        crownProp(cx, cy - 14, cr, 0.82); }
      if (ey && t < T.B + 0.35) {
        // les fils, puis l'œil
        if (po && po.strings) po.strings.forEach((q, i) => { if (q) thread([ey.p[0] + (i - 1) * 11, ey.p[1] + 20], q, 0, 2.6, i); });
        T.c.forEach((tc, i) => { const d = t - tc; if (d > 0 && d < 0.3) { const k = d / 0.3; thread([ey.p[0] + (i - 1) * 9, ey.p[1] + 15], [ey.p[0] + (i - 1) * 30 * k + 30 * S(k * 9), ey.p[1] + 15 + 50 * (1 - k)], -14 * k, 2.6, i); } });
        eyeProp(ey.p[0], ey.p[1], { lx: ey.look[0], ly: ey.look[1], mad: ey.mad, pupil: ey.pupil, spin: t * 0.8, k: 1.3 * (t < 4.7 ? lerp(0.6, 1, seg(t, T.A, 4.7)) : 1) });
      }
      if (po && (po.free || t >= 4.95) && !fx.noActors) M.draw(n, po.pl, po.pose);
      // les cornes tombent, le chapeau retombe du ciel
      if (po && po.free) {
        const a = M.AT[n], pl = po.pl;
        [[10.5, -1, a.hornL], [10.8, 1, a.hornR]].forEach(q => { const d = t - q[0]; if (d > 0 && !fx.noDebris) { const p0 = M.local(pl0(cast), q[2]), k = clamp(d / 0.5, 0, 1), b = d > 0.5 ? M.bounce(clamp((d - 0.5) / 0.7, 0, 1), 2) : 0, gx = CX + q[1] * (112 + 26 * (q[1] > 0 ? 1 : 0)) ;
          M.horn(lerp(p0[0], gx, clamp(d / 0.9, 0, 1)), d < 0.5 ? lerp(p0[1], -6, k * k) : -6 - 34 * b, 1, d < 1.2 ? d * 8 * q[1] : 1.2 * 8 * q[1] + 0.4, q[1], a.w); } });
        if (t > 11.3 && t < 11.95) { const k = seg(t, 11.3, 11.95), tp = M.local(pl, a.top); M.hat(n, tp[0] + 30 * (1 - k) * S(k * 7), lerp(tp[1] - 620, tp[1], k * k), 1, (1 - k) * 2.2 * S(k * 5)); }
        if (t >= 11.95 && t < 12.3) { const tp = M.local(pl, a.top), k = seg(t, 11.95, 12.3); U(() => { c.save(); c.globalAlpha *= 1 - k; begin(2440); CN.spark(tp[0] - 46 - 30 * k, tp[1] - 20 - 20 * k, 16, C.YELLOW, k); CN.spark(tp[0] + 50 + 30 * k, tp[1] - 34 - 20 * k, 20, C.YELLOW, -k); CN.spark(tp[0] + 4, tp[1] - 76 - 30 * k, 14, C.YELLOW, k * 2); c.restore(); }); }
      }
    }
    // ---- les trois alliés
    const al = [0, 1, 2].map(i => allyAt(i, tf, cast));
    if (!fx.noActors) [2, 1, 0].forEach(i => { const a = al[i]; if (a.hidden) return; if (a.trail !== undefined) trail(a.pl, a.trail, a.up); M.draw(cast.allies[i], a.pl, a.pose); });
    // ---- le prélude : l'éclat quand un héros crève sa carte, les lambeaux, la poussière quand il se pose
    if (t < 0.6 && !fx.noActors) U(() => {
      TP.forEach((tp, i) => { const d = t - tp, O = [HCX[i], -135]; if (d < 0) return;
        if (d < 0.14) { c.save(); c.globalAlpha *= 1 - d / 0.14; begin(2520 + i); CN.bang(O[0], O[1], 96 + 240 * d, '#fbf6ea', 10, i * 0.7, 4); c.restore(); }
        if (d < 0.3) { const k = d / 0.3; c.save(); c.globalAlpha *= 1 - k * k; begin(2524 + i); for (let j = 0; j < 10; j++) { const a = j / 10 * TAU + i, r0 = 78 * (0.8 + 0.6 * E.out3(k)), r1 = r0 + 44 * (1 - k); line([[O[0] + Co(a) * r0, O[1] + S(a) * r0 * 1.2], [O[0] + Co(a) * r1, O[1] + S(a) * r1 * 1.2]], 5, INK, 0.5); } c.restore(); }
        confetti(i, d, CONF[cast.allies[i]] || [C.RED, C.YELLOW]);
        const dl = d - FLY; if (dl > 0 && dl < 0.5) { begin(2528 + i); CN.puff(X0[i] - 44, -8, 40, dl / 0.5, '#f3ead3', 3 + i); CN.puff(X0[i] + 46, -8, 44, dl / 0.5, '#f3ead3', 6 + i); } });
    });
    // ---- les coups
    U(() => {
      TH.forEach((th, i) => { const d = t - th; if (d >= 0 && d < 0.16) { begin(2460 + i); CN.bang(TGT[i][0], TGT[i][1], (i === 2 ? 120 : 70) * (0.7 + 2 * d), i === 2 ? '#fbf6ea' : C.YELLOW, 9, i * 0.7, 4); } });
      al.forEach((a, i) => { if (a.cut !== undefined) { slash(a.sp[0], a.sp[1], (a.pl.flip ? 1 : -1) * 0.9 + (i - 1) * 0.3, 96, a.cut * 1.6); if (a.cut < 0.2) { begin(2470 + i); CN.bang(a.sp[0], a.sp[1], 30 + 110 * a.cut, C.YELLOW, 7, i, 3); } } });
      // les cœurs de l'embrassade
      if (t > 12.5 && t < 14.3) for (let i = 0; i < 5; i++) { const t0 = 12.5 + i * 0.3, d = t - t0; if (d > 0 && d < 1.1) { c.save(); c.globalAlpha *= 1 - (d / 1.1) * (d / 1.1); begin(2480 + i); CN.heart(CX + (i - 2) * 46 + 12 * S(d * 5 + i), -150 - 120 * d, 0.9 + 0.5 * E.back(clamp(d * 3, 0, 1)), C.RED, 3.5); c.restore(); } }
      // la poussière de la chute sur les habits
      if (t > T.B && t < T.B + 0.7) { begin(2490); CN.puff(CX - 96, -14, 60, (t - T.B) / 0.7, '#f3ead3', 3); CN.puff(CX + 104, -14, 66, (t - T.B) / 0.7, '#f3ead3', 5); }
    });
    // ---- les éclats de la carte, par-dessus tout
    if (t >= T.A && t < T.A + 2.4) { c.save(); c.translate(CX, 0); shards(n, t - T.A); c.restore(); }
    return { al, po, ey };
  }
  const pl0 = cast => ({ x: CX + 6, y: -44, u: 1, flip: true, rot: -1.35 });
  function debris(cast) { const a = M.AT[cast.poss]; heap(0, 0, 1, 0); crownProp(258, -14, 12.56, 0.82); M.horn(-112, -6, 1, -9.2, -1, a.w); M.horn(138, -6, 1, 10, 1, a.w); }
  Vi.debris = debris; Vi.stage1 = stage1;

  // le décor selon l'heure : nuit jusqu'à la délivrance, puis le jour gagne
  const tSun = T.tilt + (T.chase - T.tilt) * Math.sqrt(10 / 25);     // l'instant où le soleil de carton, qui bascule avec la page, claque à plat
  Vi.tSun = tSun;
  function sceneryAt(t, th) {
    const day = E.out2(seg(t, T.B, T.B + 1.7)), ds = t - tSun;
    const sp = D.scenery({ th, t, door: Vi.doorAt ? Vi.doorAt(t) : 0, wipe: t < T.B ? null : day >= 1 ? 'jour' : { x: CX, y: 40, r: 2500 * day }, ecl: 1 - E.io2(seg(t, T.B + 0.25, T.B + 1.5)), jour: E.io2(seg(t, T.B, T.B + 1.3)), night: 1 - E.io2(seg(t, T.B, T.B + 1.3)), sunBump: 0.1 * E.arc(seg(t, tSun, tSun + 0.24)) });
    // la poussière chassée de sous le soleil quand il claque sur la page
    if (ds > 0 && ds < 0.6) sp.push({ where: 'R', x: 150, z: 329, o: 2, draw: () => U(() => { begin(2560); CN.puff(-236, -6, 54, ds / 0.6, '#f3ead3', 21); CN.puff(232, -6, 58, ds / 0.6, '#f3ead3', 22); CN.puff(-70, 4, 40, ds / 0.5, '#f3ead3', 23); CN.puff(96, 2, 44, ds / 0.55, '#f3ead3', 24); }) });
    return sp;
  }
  Vi.sceneryAt = sceneryAt;
  // l'angle du couvercle
  const thAt = t => kf(t, [[T.tilt, 0], [T.chase, 25, E.in2], [22.6, 58, E.lin], [24.5, 110, E.lin], [26.0, 146, E.lin], [26.6, 163, E.lin], [T.slam, 180, E.in2]]) * Math.PI / 180;
  Vi.thAt = thAt;

  function part1(c, t, cast) {
    // ---- la caméra : de face jusqu'à 15,8 s, puis elle s'élève
    const kc = E.io3(seg(t, T.crane, 19.8)), th = thAt(t);
    V.kx = -0.3 * kc; V.ky = 0.45 * kc;
    const cam = {
      x: kf(t, [[-PRE, 236], [0, 330, E.lin], [1.0, 380, E.lin], [T.hit, 430, E.out3], [T.rel, 440, E.lin], [2.6, 400], [4.4, 420], [T.A, 420, E.hold], [5.3, 500, E.out3], [8, 520], [T.B, 545], [11, 560], [T.crane, 560], [19.8, -60, E.io3], [T.chase, -90, E.lin]]),
      y: kf(t, [[0, 252], [T.A, 252], [5.3, 224, E.out3], [T.c[2], 224], [10.7, 222, E.io2], [T.crane, 215], [19.8, 100, E.io3], [T.chase, 100]]),
      z: kf(t, [[0, ZS], [T.crane, ZS], [19.8, 500, E.io3], [T.chase, 500]]),
      zoom: Math.exp(kf(t, [[-PRE, Math.log(1.5)], [0, Math.log(1.6), E.lin], [1.0, Math.log(1.68), E.lin], [T.hit, Math.log(1.84), E.out3], [T.rel, Math.log(1.8), E.lin], [2.6, Math.log(1.62), E.out3], [4.4, Math.log(1.72), E.lin], [T.A, Math.log(1.72), E.hold], [5.3, Math.log(1.5), E.out3], [T.c[2], Math.log(1.5)], [10.7, Math.log(1.62), E.io2], [14, Math.log(1.7)], [T.crane, Math.log(1.62)], [19.8, Math.log(0.52), E.io3], [T.chase, Math.log(0.5), E.lin]])),
    };
    // les secousses
    let sh = [0, 0]; const add = q => { sh = [sh[0] + q[0], sh[1] + q[1]]; };
    TH.forEach((tt, i) => add(CN.shake(t - tt, i === 2 ? 26 : 9, i === 2 ? 0.7 : 0.2))); add(CN.shake(t - T.A, 30, 0.8)); add(CN.shake(t - T.B, 12, 0.45));
    TP.forEach(tp => { add(CN.shake(t - tp, 8, 0.22)); add(CN.shake(t - tp - FLY, 6, 0.2)); });
    T.c.forEach(tt => add(CN.shake(t - tt, 5, 0.2)));
    add(CN.shake(t - tSun, 8, 0.26));
    const rum = ss(14.0, 15.0, t) * (1 - 0.55 * ss(T.crane, 18, t)) + 0.5 * ss(T.tilt, T.chase, t); if (rum > 0) add([rum * 4 * S(t * 53), rum * 5 * S(t * 67)]);
    const sk = ss(3.3, 4.45, t) * (t < T.A ? 1 : 0); if (sk > 0) add([sk * 2.4 * S(t * 71), sk * 2.4 * S(t * 59)]);
    cam.sx = sh[0]; cam.sy = sh[1];
    G.amp = lerp(1.3, 2.0, kc); G.step = lerp(11, 16, kc); G.lwk = lerp(0.86, 1.36, kc);
    // ---- le monde
    Bk.land(c, cam, {});
    const sp = sceneryAt(t, th);
    let res = null;
    const tilt = t >= T.tilt && Vi.runners;
    if (t >= T.crane) sp.push({ where: 'R', x: CX, z: ZS, o: 1, h: 60, tip: D.debrisTip(th), draw: () => debris(cast) });
    sp.push({ where: 'W', x: 0, y: 0, z: ZS, o: 5, draw: () => { if (tilt) Vi.runners(c, t, cast, th, {}); else { res = stage1(c, t, cast, { noDebris: t >= T.crane }); if (Vi.keepers) Vi.keepers(c, t, cast); } } });
    Bk.draw(c, cam, { th, sprites: sp, behind: () => Bk.tufts(cam, {}) });
    // ---- les images du choc : le fond s'inverse, on voit l'ami dans les habits
    const di = t - T.hit;
    if (di >= 0 && di < 0.17) {
      const A1 = di < 0.085;
      c.fillStyle = A1 ? INK : '#fbf6ea'; c.fillRect(0, 0, CN.W, CN.H);
      Bk.camera(c, cam, () => { c.save(); const g = P3(0, 0, ZS); c.translate(g[0], g[1]);
        U(() => { begin(2500); for (let i = 0; i < 26; i++) { const a = i / 26 * TAU + 0.1, r0 = 150 + 60 * hash(i, 1, 3), r1 = 1500; shape([[TGT[1][0] + Co(a - 0.02) * r0, TGT[1][1] + S(a - 0.02) * r0], [TGT[1][0] + Co(a) * r1, TGT[1][1] + S(a) * r1], [TGT[1][0] + Co(a + 0.05) * r1, TGT[1][1] + S(a + 0.05) * r1], [TGT[1][0] + Co(a + 0.02) * r0, TGT[1][1] + S(a + 0.02) * r0]], A1 ? C.RED : INK, 0); } });
        silhouette(c, A1 ? '#fbf6ea' : INK, () => { c.save(); c.translate(CX, 0); c.rotate(0.145); c.translate(-256 * CS, -800 * CS); c.scale(CS, CS); c.fillStyle = '#000'; c.fillRect(18, 18, 476, 764); c.restore(); });
        if (A1) { c.save(); c.translate(CX, 0); c.rotate(0.145); c.fillStyle = INK; c.fillRect(-256 * CS + 22, -800 * CS + 22, 512 * CS - 44, 800 * CS - 44); M.draw(cast.poss, { x: 0, y: -150, u: 1.7, flip: true }, Object.assign({}, M.pose(cast.poss, 'limp', 0), { rot: 0 })); c.restore(); }
        silhouette(c, A1 ? '#fbf6ea' : INK, () => { [2, 1, 0].forEach(i => { const a = allyAt(i, T.hit, cast); M.draw(cast.allies[i], a.pl, a.pose); }); });
        U(() => { begin(2510); CN.bang(TGT[1][0], TGT[1][1], A1 ? 150 : 210, A1 ? '#fbf6ea' : C.YELLOW, 11, 0.3, A1 ? 0 : 5); });
        c.restore(); });
    }
    // ---- éclairs, bandes, fondu
    CN.flash(c, '#fbf6ea', t < T.A ? 0.9 * E.in3(seg(t, 4.36, T.A)) : 1 - E.out2(seg(t, T.A, T.A + 0.4)));
    TH.forEach((tt, i) => { if (i < 2) CN.flash(c, '#fbf6ea', 0.5 * (1 - seg(t, tt, tt + 0.08)) * (t >= tt ? 1 : 0)); });
    CN.flash(c, '#fbf6ea', t >= T.B ? 0.55 * (1 - E.out2(seg(t, T.B, T.B + 0.5))) : 0);
    T.c.forEach(tt => CN.flash(c, '#fbf6ea', t >= tt ? 0.3 * (1 - seg(t, tt, tt + 0.1)) : 0));
    CN.finish(c);
    CN.bars(c, 1 - E.io2(seg(t, T.crane, T.crane + 1.8)), 92);
    TP.forEach(tp => CN.flash(c, '#fbf6ea', t >= tp ? 0.22 * (1 - seg(t, tp, tp + 0.1)) : 0));
    CN.flash(c, '#0c0b10', 1 - E.out2(seg(t, -PRE, -PRE + 0.45)));
  }

  window.FILMS = window.FILMS || {};
  window.FILMS.victoire = { dur: 51 + PRE, fps: 24, draw(c, tfilm, opt) {
    const t = tfilm - PRE, cast = castOf(opt); G.ctx = c; G.amp = 2; G.step = 17; G.lwk = 1;
    if (t < T.chase || !Vi.part2) return part1(c, Math.min(t, T.chase - 0.001), cast);
    return Vi.part2(c, t, cast);
  } };
})();
