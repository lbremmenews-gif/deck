// Film de fin, seconde partie : la page se soulève (20,3 s), la course, le saut, le claquement (27,1 s),
// la poussière qui retombe, la couleur qui gagne le pays, le départ, et l'œil de la couverture.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, V = CN.V, A = CN.A, M = CN.M, Bk = CN.Bk, D = CN.D, Vi = CN.Vi, INK = C.INK;
  const { shape, blob, line, limb, dot, tri, at, begin, hash, clamp, lerp, seg, E, TAU, mixc, kf, almond, rays, ring, P3 } = CN;
  const T = Vi.T, CX = Vi.CX, ZS = Vi.ZS, U = Vi.U, PW = Bk.PW, PD = Bk.PD, RIM = Bk.RIM, TH = Bk.TH, COV = Bk.COV, ss = Bk.ss, YE = Bk.YE, S = Math.sin, Co = Math.cos;
  const GY = -YE;                                  // le sol de la Terre, dans le repère de la scène (y vers le bas)
  const T0 = 20.9, S0 = [430, 552, 640, 730], FREEZE = T.wide - T.slam;
  const VRS = [397.1, 409.6, 414.7, 420];          // ceux de derrière courent plus vite : ils sautent serrés (26,26 – 26,44 – 26,62 – 26,80 s), tous en l'air au claquement
  const fS = tau => tau <= 0 ? 0 : tau < 1 ? tau * tau / 2 : tau - 0.5;
  const sAt = (i, ta) => S0[i] - VRS[i] * fS(ta - T0 - 0.03 * i);
  const teOf = i => T0 + 0.03 * i + (S0[i] + PW) / VRS[i] + 0.5;     // l'instant où il quitte le bord de la page
  const tsOf = (i, s) => T0 + 0.03 * i + (S0[i] - s) / VRS[i] + 0.5;  // l'instant où il passe en s (pendant la course)
  const TLAND = 0.895, VX = 480, XL = -PW - VX * TLAND;             // le saut : sa durée, sa vitesse, où il retombe
  const REST = [-2215, -2085, -1962, -1838], TAUPE_REST = -2352, HOTEL = -1010;
  const RESTY = [9, -7, 13, -3];                                     // un peu de profondeur : ils ne retombent pas en rang
  const LIE = [1.45, 1.4, -1.5, 1.45], UP = [28.7, 29.0, 28.85, 29.1];     // couchés, sonnés (angle à l'écran : sur le dos, ou le nez dans l'herbe) ; puis chacun se redresse
  const roles = cast => { const mid = cast.ci === 2 ? 2 : 0, last = cast.ci === 2 ? 0 : 2; return [{ n: cast.allies[1], ai: 1 }, { n: cast.poss, poss: true }, { n: cast.allies[mid], ai: mid }, { n: cast.allies[last], ai: last }]; };
  const carrierIdx = cast => cast.ci === 1 ? 0 : 2;
  const ROLLR = S0.map(d => (d + 70) / (TAU * Math.max(1, Math.round((d + 70) / (52 * TAU)))));

  // ---------------------------------------------------------------- un coureur : où il est, comment il se tient (ta = temps de l'action)
  function runnerAt(i, ta, cast, th) {
    const R = roles(cast)[i], n = R.n, t0 = T0 + 0.03 * i, s = sAt(i, ta), te = teOf(i), cs = Co(th), sn = S(th);
    if (ta < t0) {                      // encore debout, sur la page qui commence à pencher
      const a = R.poss ? Vi.possAt(ta, cast) : Vi.allyAt(R.ai, ta, cast), p = a.pl, al = ss(T.tilt + 0.12, T.tilt + 0.45, ta);
      const po = Object.assign({}, a.pose, al > 0.5 ? { wide: true, look: [1, -0.7], blink: 0, happy: false, lean: -0.12 * al } : {});
      return { n, pl: { x: p.x * cs + p.y * sn, y: -p.x * sn + p.y * cs, u: 1, flip: al > 0.5 ? false : p.flip, rot: -th }, pose: po };
    }
    const d0 = S0[i] - s, roll = ss(30, 120, d0) * (1 - ss(S0[i] + 40, S0[i] + 110, d0));
    if (s > -PW) {
      const x = s > 0 ? s * cs : s, y = s > 0 ? -s * sn : 0, spin = d0 < S0[i] + 110 ? Math.max(0, d0 - 40) / ROLLR[i] : 0;
      const run = M.pose(n, 'run', ta, -s / 26), po = roll > 0.5 ? Object.assign({}, M.pose(n, 'fall', ta, ta * 20), { spin }) : Object.assign({}, run, s > 0 ? { lean: -0.2 } : {});
      const hopY = s <= 0 && d0 < S0[i] + 150 ? -34 * E.arc(seg(d0, S0[i], S0[i] + 150)) : 0;
      return { n, pl: { x, y: y + hopY - (roll > 0.5 ? 6 : 0), u: 1, flip: true, rot: s > 0 && roll < 0.5 ? -th : 0 }, pose: po, run: roll < 0.5 && s <= 0, s };
    }
    const tau = ta - te;
    if (tau < TLAND) {                  // le saut hors du livre
      const yw = 1045 * tau - 1300 * tau * tau, k = tau / TLAND;
      const po = Object.assign({}, M.pose(n, 'fly', ta, ta * 24), n === 'owl' ? { lean: 0.5 } : {}, { mouth: 1, wide: true });
      return { n, pl: { x: -PW - VX * tau, y: -yw, u: 1, flip: true, rot: lerp(-0.25, 0.5, k) * -1 }, pose: po, air: k };
    }
    // retombé : une roulade, couché dans l'herbe, sonné ; puis il se redresse, sursaute au fermoir, et rit
    const tr = tau - TLAND, k = E.out2(clamp(tr / 0.62, 0, 1)), x = lerp(XL, REST[i], k), gy = GY + RESTY[i] * k;
    if (tr < 0.62) return { n, pl: { x, y: gy, u: 1, flip: true, dy: 40 * M.bounce(clamp(tr / 0.62, 0, 1), 2) - 16 * k }, pose: Object.assign({}, M.pose(n, 'fall', ta, ta * 20), { spin: (TAU - LIE[i]) * k, sq: 0.25 * (1 - clamp(tr / 0.2, 0, 1)) }), landed: tr };
    const tf = ta + FREEZE, up = seg(tf, UP[i], UP[i] + 0.36), ub = E.back(up), startle = E.arc(seg(tf, 29.5, 29.86)), laugh = ss(30.25, 30.6, tf);
    const over = i === 3 ? ss(30.95, 31.3, tf) : 0;                  // le dernier, qui a failli y rester, en tombe à la renverse de rire
    let po, spin, dy, flip = true;
    if (up <= 0) { po = Object.assign({}, M.pose(n, 'fall', ta, 0), { xx: true, wide: false, mouth: 0.25, sq: 0.03 * S(tf * 4 + i) }); spin = -LIE[i]; dy = -16; }
    else {
      po = Object.assign({}, M.pose(n, 'sit', ta), { sq: 0.12 * E.arc(seg(tf, UP[i] + 0.16, UP[i] + 0.5)), xx: tf < UP[i] + 0.5 });
      spin = -LIE[i] * (1 - ub); dy = -16 * (1 - Math.min(1, up));
      if (tf > UP[i] + 0.5 && tf < 29.5) po = Object.assign(po, { look: [S(tf * 3 + i * 2) > 0 ? 1 : -1, 0.2] });
      if (startle > 0.02 || (tf >= 29.5 && tf < 30.05)) { po = Object.assign(po, { wide: true, xx: false, look: [1, -0.1], happy: false }); flip = false; }
      else if (tf >= 30.05 && tf < 30.25) flip = i % 2 === 0;
      if (laugh > 0) { po = Object.assign(po, { happy: true, wide: false, xx: false, sq: (po.sq || 0) + 0.05 * (1 + S(tf * 13 + i * 2)), mouth: n === 'snake' ? 0.5 : 0.8 }); flip = i % 2 === 0; dy += 5 * Math.abs(S(tf * 13 + i * 2)); }
      if (over > 0) { po = Object.assign({}, M.pose(n, 'fall', ta, 0), po, { wide: false, happy: true, lean: 0 }); if (n === 'rat' || n === 'fish' || n === 'dog') { po.legL = [-20 + 8 * S(tf * 15), -14 - 6 * S(tf * 15)]; po.legR = [10 - 8 * S(tf * 15), -18 + 6 * S(tf * 15)]; } spin = -1.45 * over * (flip ? -1 : 1); dy = -16 * over + 4 * Math.abs(S(tf * 13)); }
    }
    return { n, pl: { x, y: gy, u: 1, flip, dy: dy + 30 * startle }, pose: Object.assign(po, { spin }), rest: true };
  }
  // la Taupe (et le chat sur sa tête) : devant l'hôtel, puis emportée, puis posée dans l'herbe
  function taupeAt(ta, cast, th) {
    const ci = carrierIdx(cast), tp = tsOf(ci, HOTEL + 46), c = runnerAt(ci, ta, cast, th), toad = cast.carrier === 'toad';
    if (ta < tp) { const al = ss(T0 + 0.6, T0 + 1.0, ta), w = S(ta * 9) * al; return { pl: { x: HOTEL, y: 0, u: 1, dz: 60 }, pose: { head: 0.05 * w, hand: [44, -56 - 30 * al - 6 * w], cane: [70 + 18 * al, -8 * al * 12 * 0 - 60 * al] }, cat: [HOTEL + 2, -134 - 22], catPose: { tail: w } }; }
    const te = teOf(ci), tl = te + TLAND;
    if (ta < tl) {
      const k = E.out3(seg(ta, tp, tp + 0.2)), ph = ta * 17;
      if (toad) {   // portée à bout de bras : elle suit le Crapaud, même quand il bascule dans le saut
        const r = c.pl.rot || 0, cr = Co(r), sr = S(r), up = (c.pose.dy || 0) + 168, at2 = (ox, oy) => [c.pl.x + ox * cr - oy * sr, c.pl.y + ox * sr + oy * cr];
        const P = at2(58, -up), Q = at2(-8, -up - 52);
        return { pl: { x: lerp(HOTEL, P[0], k), y: lerp(0, P[1], k), u: 1, rot: (-1.5 + r) * k, dz: 60 * (1 - k) }, pose: M.pose('taupe', 'carried', ta, ph), cat: [lerp(HOTEL + 2, Q[0], k), lerp(-156, Q[1], k)], catPose: { tail: S(ph), blink: 0 }, carried: true }; }
      const y = c.pl.y - 24 - 9 * S(ph * 0.5); return { pl: { x: lerp(HOTEL, c.pl.x - 4, k), y: lerp(0, y, k), u: 1, dz: 60 * (1 - k) }, pose: { step: S(ph * 0.6), hand: [44, -100], cane: [36, -168], head: -0.1 }, cat: [lerp(HOTEL + 2, c.pl.x - 2, k), lerp(-156, y - 156, k)], catPose: { tail: S(ph) }, carried: true };
    }
    const tr = ta - tl, k = clamp(tr / 0.7, 0, 1), x = lerp(XL - 30, TAUPE_REST, k), y = GY - 150 * E.arc(k) - (1 - k) * 60, tf = ta + FREEZE;
    const startle = E.arc(seg(tf, 29.5, 29.86));
    return { pl: { x, y: k < 1 ? y : GY, u: 1, rot: k < 1 ? -TAU * k : 0, dy: 16 * startle }, pose: k < 1 ? { noCane: false, hand: [44, -90], cane: [80, -130] } : Object.assign({}, M.pose('taupe', tf > 30.3 ? 'cheer' : 'idle', ta, tf * 11), { smile: tf > 30.3 }), cat: [x + 2, (k < 1 ? y : GY) - 156 - 16 * startle - 60 * E.arc(k)], catPose: { tail: S(ta * 3), blink: M.blink(ta, 'cat') } };
  }
  Object.assign(Vi, { runnerAt, taupeAt, sAt, teOf, roles });

  // tous les coureurs, sur le plan de l'action (repère de la scène). fx.dust : la poussière de la course
  function runners(c, ta, cast, th, fx) {
    fx = fx || {}; const rs = [0, 1, 2, 3].map(i => runnerAt(i, ta, cast, th)), tp = taupeAt(ta, cast, th), ci = carrierIdx(cast);
    // la poussière sous les pas, les traits de vitesse
    U(() => {
      rs.forEach((r, i) => { if (!r.run) return; for (let j = 0; j < 4; j++) { const tj = (Math.floor(ta / 0.11) - j) * 0.11 + 0.02 * i, age = ta - tj, sj = sAt(i, tj); if (sj > 0 || sj < -PW || age < 0) continue; begin(3000 + i * 10 + (Math.floor(tj / 0.11) % 9)); CN.puff(sj + 24, -8, 24, age / 0.5, '#f3ead3', i + j); } });
      rs.forEach((r, i) => { if (r.run && r.s < -150) { c.save(); c.globalAlpha *= 0.7; begin(3050 + i); for (let j = 0; j < 3; j++) { const yy = -36 - j * 34, l = 60 + 40 * hash(i, j, Math.floor(ta * 12)); line([[r.pl.x + 66, yy], [r.pl.x + 66 + l, yy]], 3, INK, 0.4); } c.restore(); } });
    });
    const drawTaupe = () => { const off = tp.pl.dz ? [V.kx * tp.pl.dz, -V.ky * tp.pl.dz] : [0, 0]; A.taupe(tp.pl.x + off[0], tp.pl.y + off[1], 1, Object.assign({}, tp.pose, { rot: tp.pl.rot, dy: tp.pl.dy })); A.cat(tp.cat[0] + off[0], tp.cat[1] + off[1], 0.55, Object.assign({ flip: true }, tp.catPose)); };
    if (!tp.carried || cast.carrier === 'owl') drawTaupe();
    [3, 2, 1, 0].forEach(i => { const r = rs[i], pl = Object.assign({}, r.pl);
      if (cast.carrier === 'owl' && i === ci && ta > T0 + 1) { const tl = teOf(ci) + TLAND; pl.dy = (pl.dy || 0) + 185 * E.out3(seg(ta, tsOf(ci, HOTEL + 300), tsOf(ci, HOTEL + 60))) * (1 - E.io2(seg(ta, tl, tl + 0.45))); }   // le Hibou vole plus haut, la Taupe pendue à ses serres, puis redescend
      else if (tp.carried && i === ci) r.pose = Object.assign({}, r.pose, { armR: -1.25, armL: -1.9 });
      M.draw(r.n, pl, r.pose); if (tp.carried && i === ci && cast.carrier === 'toad') drawTaupe(); });
    return { rs, tp };
  }
  Vi.runners = runners;

  // ---------------------------------------------------------------- plumes qui tombent (repère de l'écran) : n plumes, depuis t0
  function feathers(c, t, t0, n, seed, area) {
    U(() => { for (let i = 0; i < n; i++) { const d = t - t0 - hash(i, seed, 1) * 1.6; if (d < 0) continue; const dur = 3.2 + 2.6 * hash(i, seed, 2), k = d / dur; if (k > 1) continue;
      const x = area[0] + hash(i, seed, 3) * area[2] + 60 * S(d * 1.7 + i) - 50 * d, y = area[1] + k * area[3] + 16 * S(d * 2.3 + i * 2), a = k < 0.1 ? k * 10 : k > 0.85 ? (1 - k) / 0.15 : 1;
      c.save(); c.globalAlpha *= a; begin(3100 + i + seed * 40); CN.feather(x, y, 0.5 * S(d * 1.7 + i) + 0.4, 26 + 26 * hash(i, seed, 4), '#fbf6ea'); c.restore(); } });
  }

  // ---------------------------------------------------------------- 21,45 – 27,45 : la course, vue de près
  function chase(c, t, cast) {
    const ta = Math.min(t, T.slam), th = Vi.thAt(ta), fz = t - T.slam;
    V.kx = -0.22; V.ky = 0.34; G.amp = 1.8; G.step = 15; G.lwk = 1.08;
    // la caméra suit le groupe (le deuxième de la file), puis s'arrête pour le saut
    const s1 = sAt(1, ta), gx = s1 > 0 ? s1 * Co(th) : Math.max(s1, -PW - 150), gy = s1 > 0 ? s1 * S(th) : 0;
    const lead = 250 * ss(21.4, 23.2, ta);
    const cam = { x: Math.max(gx + 60 + lead, -1415), y: 120 + gy * 0.55 - 70 * ss(26.0, 26.9, ta), z: ZS, zoom: lerp(0.86, 0.94, ss(25.6, 26.8, ta)) };
    cam.x = lerp(cam.x, -1415, ss(26.0, 26.7, ta));
    let sh = [0, 0]; const rum = 1; sh = [rum * 3 * S(t * 53), rum * 4 * S(t * 67)];
    if (fz >= 0) { const q = CN.shake(fz, 40, 0.6); sh = [sh[0] * 0.3 + q[0], sh[1] * 0.3 + q[1]]; }
    cam.sx = sh[0]; cam.sy = sh[1];
    Bk.land(c, cam, {});
    const sp = Vi.sceneryAt(ta, th), foldR = d => 1 - ss(0.1 + 0.5 * (1 - d / PW), 0.42 + 0.5 * (1 - d / PW), th);
    sp.push({ where: 'R', x: CX, z: ZS, o: 1, h: 60, fold: foldR(CX), draw: () => Vi.debris(cast) });
    const drawRun = () => runners(c, ta, cast, th, {});
    if (fz < 0) sp.push({ where: 'W', x: 0, y: 0, z: ZS, o: 5, draw: drawRun });
    Bk.draw(c, cam, { th, sprites: sp, behind: () => Bk.tufts(cam, {}), front: () => { if (fz >= 0) { slamFx(c, fz, true); onStage(c, drawRun); } } });
    feathers(c, t, 21.6, 14, 1, [200, -80, 1900, 1300]);
    if (fz >= 0) CN.flash(c, '#fbf6ea', 0.85 * (1 - E.out2(clamp(fz / 0.3, 0, 1))));
    CN.finish(c);
  }
  const onStage = (c, fn) => { const p = P3(0, 0, ZS); c.save(); c.translate(p[0], p[1]); fn(); c.restore(); };
  // le claquement : la poussière chassée d'entre les pages, tout autour du livre (repère de la caméra). d = temps depuis le choc
  function slamFx(c, d, close) {
    U(() => {
      const k = clamp(d / 1.5, 0, 1), g = E.out3(k);
      // des jets de poussière le long des quatre tranches
      for (let i = 0; i < 30; i++) {
        const side = i % 4, u = hash(i, 1, 5), jet = (140 + 330 * hash(i, 2, 5)) * g, r = (34 + 46 * hash(i, 3, 5)) * (0.5 + 0.8 * g);
        let x, z, dx = 0, dz = 0;
        if (side === 0) { x = -PW - RIM; z = u * PD; dx = -1; } else if (side === 1) { x = -u * PW; z = -RIM; dz = -1; } else if (side === 2) { x = 0; z = u * PD; dx = 1; } else { x = -u * PW; z = PD + RIM; dz = 1; }
        const p = P3(x + dx * jet, 20 - 60 * g + 30 * k * k, z + dz * jet);
        c.save(); c.globalAlpha *= (1 - k) * (1 - k * 0.4); begin(3200 + i); blob(p[0], p[1], r, r * 0.8, '#f3ead3', 3, 14); c.restore();
      }
      // l'onde qui court sur le sol : une bande claire cernée d'encre
      if (d < 2.2) { const kk = d / 2.2, rr = 300 + 2600 * E.out2(kk), pts = []; for (let i = 0; i <= 44; i++) { const a = i / 44 * TAU, p = P3(-PW / 2 + Co(a) * (PW / 2 + rr), YE, PD / 2 + S(a) * (PD / 2 + rr * 0.8)); pts.push(p); }
        c.save(); c.globalAlpha *= (1 - kk) * 0.95; begin(3260); const w = 30 * (1 - kk * 0.5), n = G.n; line(pts, w + 9, INK, 2); G.n = n; line(pts, w, '#f8f1dc', 2); c.restore(); }
      // des traits qui fusent du livre, au ras du sol
      if (d < 0.55) { const kk = d / 0.55; c.save(); c.globalAlpha *= 1 - kk; begin(3270); for (let i = 0; i < 22; i++) { const a = i / 22 * TAU + 0.13 + 0.2 * hash(i, 8, 5), r0 = 120 + 900 * E.out3(kk) + 200 * hash(i, 9, 5), r1 = r0 + 260 * (1 - kk) + 60;
        const q = r => P3(-PW / 2 + Co(a) * (PW / 2 + r), YE, PD / 2 + S(a) * (PD / 2 + r * 0.8)); line([q(r0), q(r1)], 6, INK, 0.6); } c.restore(); }
    });
  }

  // ---------------------------------------------------------------- le fermoir du livre (repère de la caméra) : phi = son angle (0 : à l'horizontale, π/2 : rabattu)
  function clasp(phi) {
    U(() => { const x0 = -(PW + RIM) - 3, yt = TH + COV, L = 186, z0 = 440, z1 = 560, xe = x0 - L * Co(phi), ye = yt - L * S(phi);
      begin(3300); Bk.poly([[x0, -TH - 2, 462], [x0, -TH - 2, 538], [x0, YE + 3, 538], [x0, YE + 3, 462]], C.YELLOW, 3.5);
      Bk.poly([[x0, yt, z0], [x0, yt, z1], [xe, ye, z1], [xe, ye, z0]], C.YELLOW, 4.5);
      const m = P3(x0 - (L - 30) * Co(phi), yt - (L - 30) * S(phi), 500); begin(3304); blob(m[0], m[1], 15, 15 * 0.7, C.RED, 3.5, 14); });
  }
  const claspAt = t => t < 29.5 ? -0.5 + 0.3 * Math.exp(-(t - T.slam) * 2.2) * Co((t - T.slam) * 14) : Math.PI / 2 * (1 - Math.exp(-(t - 29.5) * 26) * Co((t - 29.5) * 30) * 1.0) * clamp((t - 29.5) / 0.05, 0, 1) + (-0.5) * (1 - clamp((t - 29.5) / 0.05, 0, 1));

  // ---------------------------------------------------------------- 27,45 – 32,75 : la poussière retombe
  function after(c, t, cast) {
    const ta = t - FREEZE, d = t - T.slam, k = E.io3(seg(t, 27.85, 29.3)), k2 = E.io2(seg(t, 29.3, T.s7));
    V.kx = -0.3; V.ky = 0.45; G.amp = 1.6; G.step = 14; G.lwk = lerp(1.32, 0.9, k);
    // on part du livre entier, on vient sur eux (le bord du livre et son fermoir restent à droite de l'image)
    const cam = { x: lerp(-1180, -2040, k) - 14 * k2, y: lerp(0, 2, k), z: lerp(500, 320, k), zoom: Math.exp(lerp(Math.log(0.5), Math.log(1.44), k)) * (1 + 0.06 * k2) };
    const q = CN.shake(d, 26, 1.0), q2 = CN.shake(t - 29.5, 7, 0.25); cam.sx = q[0] + q2[0]; cam.sy = q[1] + q2[1];
    Bk.land(c, cam, {});
    Bk.draw(c, cam, { th: Math.PI, eye: 0, sprites: [], behind: () => Bk.tufts(cam, { open: false }), front: () => {
      clasp(claspAt(t)); slamFx(c, d, false);
      onStage(c, () => runners(c, ta, cast, Math.PI, {}));
      if (t >= 29.5 && t < 29.9) U(() => { const p = P3(-(PW + RIM) - 40, -40, 500), kk = (t - 29.5) / 0.4; c.save(); c.globalAlpha *= 1 - kk; begin(3320); CN.spark(p[0] - 60 - 40 * kk, p[1] - 40, 26, C.YELLOW, kk); CN.spark(p[0] - 30 - 30 * kk, p[1] + 60 + 20 * kk, 18, C.YELLOW, -kk); CN.spark(p[0] - 110 - 50 * kk, p[1] + 20, 14, C.YELLOW, kk * 2); c.restore(); });
    } });
    feathers(c, t, T.slam + 0.1, 22, 2, [100, -120, 1800, 1250]);
    CN.finish(c);
  }

  // ---------------------------------------------------------------- 32,75 – 44,05 : la couleur sort du livre et gagne le pays ; le soleil se lève ; ils s'en vont
  const RIDGE = [x => 432 + 28 * S(x / 210 + 1) + 18 * S(x / 97), x => 540 + 34 * S(x / 260 + 2.2) + 14 * S(x / 120 + 0.5), x => 668 + 12 * S(x / 300 + 0.7)];
  const rpts = f => { const p = []; for (let x = -120; x <= 2040; x += 40) p.push([x, f(x)]); return p; };
  const CAM7 = { x: -762, y: TH + COV, z: 574, zoom: 0.6, sx: 440, sy: 220 }, EM = [1400, 760];
  const NEAR = [[540, 952], [330, 872], [205, 762], [168, 676], [150, 730]], MID = [[205, 660], [300, 600], [520, 577], [760, 568], [838, 532], [862, 580]], FAR = [[850, 492], [760, 470], [640, 452], [600, 470]];
  const plen = p => { let a = 0; for (let i = 1; i < p.length; i++) a += Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]); return a; };
  const along = (p, d) => { for (let i = 1; i < p.length; i++) { const l = Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]); if (d <= l) return { p: [lerp(p[i - 1][0], p[i][0], d / l), lerp(p[i - 1][1], p[i][1], d / l)], dir: p[i][0] - p[i - 1][0] }; d -= l; } return { p: p[p.length - 1], dir: 0, end: true }; };
  function cloud(x, y, w, seed, col) {
    begin(3411 + seed); const pts = [[x - w, y]], n = 3;
    for (let i = 0; i < n; i++) { const cx = x - w + (i + 0.5) * 2 * w / n, r = w / n * (1.08 + 0.25 * hash(i, seed, 3)), hh = (i === 1 ? 1.5 : 0.95) * r; for (let j = 1; j < 8; j++) { const a = Math.PI * (1 - j / 8); pts.push([cx + Co(a) * r, y - S(a) * hh]); } }
    pts.push([x + w, y]); shape(pts, col, 3.5);
  }
  function landscape(c, t, cast) {
    V.kx = -0.3; V.ky = 0.45; G.amp = 2.0; G.step = 17; G.lwk = 1.05;
    const wave = 2500 * E.out2(seg(t, 32.95, 36.5)), col = wave > 0;
    const sunK = E.out3(seg(t, 38.3, 40.7)), k1 = E.io2(seg(t, T.s7, 37.4)), k2 = E.io2(seg(t, 37.0, T.s9)), z = 1 + 0.04 * k1 + 0.4 * k2;
    const F = [lerp(960, 500, k2), lerp(560, 590, k2)], AN = [lerp(960, 800, k2), lerp(560, 585, k2)], q = CN.shake(t - 32.95, 9, 0.45);
    CN.paper(c);
    c.save(); c.translate(AN[0] + q[0], AN[1] + q[1]); c.scale(z, z); c.translate(-F[0], -F[1]);
    const edge = (a, off) => { const r = wave * (1 + 0.05 * S(5 * a + 1) + 0.03 * S(11 * a + wave / 90)) - (off || 0); return [EM[0] + Co(a) * r, EM[1] + 90 + S(a) * r * 0.62]; };
    const ringPath = off => { c.beginPath(); for (let i = 0; i <= 72; i++) { const p = edge(i / 72 * TAU, off); i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1]); } c.closePath(); };
    const inWave = fn => { if (!col) return; c.save(); ringPath(0); c.clip(); fn(); c.restore(); };
    const kAt = (x, y) => clamp((wave - Math.hypot(x - EM[0], (y - EM[1] - 90) / 0.62)) / 130, 0, 1);
    U(() => {
      // le ciel : papier nu, puis sa couleur là où l'onde est passée
      inWave(() => { const g = c.createLinearGradient(0, -60, 0, 660); g.addColorStop(0, '#bfd3d2'); g.addColorStop(0.55, '#e4e4c8'); g.addColorStop(1, '#f7e3ad'); c.globalAlpha = 0.92; c.fillStyle = g; c.fillRect(-400, -400, 2800, 1200); });
      // le soleil, derrière les collines du fond : pas d'œil dessus ; ses rayons tournent doucement dans le ciel
      if (sunK > 0) { const sy = lerp(640, 318, sunK); c.save(); c.globalAlpha = 0.34 * sunK; c.fillStyle = '#fbdf8c'; const n = 14, rot = t * 0.045; for (let i = 0; i < n; i++) { const a0 = rot + i / n * TAU, a1 = a0 + TAU / n * 0.5; c.beginPath(); c.moveTo(628, sy); c.lineTo(628 + 2800 * Co(a0), sy + 2800 * S(a0)); c.lineTo(628 + 2800 * Co(a1), sy + 2800 * S(a1)); c.closePath(); c.fill(); } c.restore();
        begin(3400); CN.sun(628, sy, 104, C.YELLOW, t * 0.07, { n: 18, r1: 1.42, r2: 1.78, lw: 3.2 }); }
      // des nuages
      [[330, 196, 78, 1], [1120, 128, 104, 2], [1640, 250, 70, 3], [1010, 318, 52, 4]].forEach(q => { const x = q[0] - 9 * (t - 32.75); cloud(x, q[1], q[2], q[3], kAt(x, q[1]) > 0.5 ? '#fbf6ea' : '#efe6cd'); });
      // des oiseaux
      for (let i = 0; i < 5; i++) { const d = t - 39.2 - i * 0.45; if (d > 0) { const x = 1750 - 200 * d - i * 60, y = 236 + i * 30 + 14 * S(d * 2 + i), w = 0.5 + 0.5 * S(d * 9 + i); begin(3410 + i); line([[x - 16, y - 8 * w], [x, y], [x + 16, y - 8 * w]], 3, INK, 0.3); } }
      // les trois plans de collines : papier nu, puis la couleur là où l'onde est passée
      const LAY = [{ f: RIDGE[0], col: mixc(C.BLUE, '#f1e7cf', 0.42), seed: 3420 }, { f: RIDGE[1], col: C.GREEN, seed: 3440 }, { f: RIDGE[2], col: '#e3b54a', seed: 3460 }];
      const walkers = walkersAt(t, cast);
      LAY.forEach((L, li) => {
        const pts = rpts(L.f), poly = pts.concat([[2040, 1300], [-120, 1300]]);
        begin(L.seed); CN.withAmp(0, () => shape(poly, '#efe6cd', 0)); inWave(() => { begin(L.seed); CN.withAmp(0, () => shape(poly, L.col, 0)); });
        begin(L.seed + 1); line(pts, 4.5, INK, 1.6);
        if (li === 0) { begin(L.seed + 2); for (let i = 0; i < 26; i++) { const x = 30 + i * 76 + 30 * hash(i, 1, 9), y = L.f(x) + 18 + 22 * hash(i, 2, 9); line([[x, y], [x + 16, y + 7]], 2.2, INK, 0.5); }
          path(FAR, 9, kAt); }
        if (li === 1) { // de petits arbres en boule, le chemin
          path(MID, 16, kAt);
          [[120, 0.9], [452, 0.75], [660, 1.0], [985, 0.8], [1235, 1.05], [1490, 0.8], [1790, 1.0]].forEach((q, i) => { const x = q[0], y = L.f(x) + 34 + 20 * (i % 3), k = kAt(x, y), r = 25 * q[1]; begin(L.seed + 4 + i); line([[x, y], [x, y - 30 * q[1]]], 3.6, INK, 0.4); blob(x, y - 30 * q[1] - r * 0.8, r, r, k > 0.02 ? mixc('#efe6cd', mixc(C.GREEN, INK, 0.18), k) : '#efe6cd', 3.6, 16); }); }
        if (li === 2) {
          path(NEAR.slice(0, 4), 27, kAt);
          for (let i = 0; i < 46; i++) { const x = hash(i, 3, 9) * 1960 - 20, y = 706 + hash(i, 4, 9) * 360; if (x > 880 && y > 640 && x < 1990) continue; if (Math.abs(x - 330) < 70 && y < 900) continue; const k = kAt(x, y), kind = hash(i, 5, 9), h = 15 + 12 * hash(i, 6, 9); c.save(); c.translate(x, y); begin(L.seed + 20 + i);
            if (kind < 0.62) { if (k > 0.02) { const g = E.back(k); shape([[-9, 0], [-5, -h * 0.9 * g], [-1, 0]], C.GREEN, 2.6); shape([[-3, 0], [2, -h * 1.35 * g], [7, 0]], C.GREEN, 2.6); shape([[5, 0], [10, -h * 0.8 * g], [13, 0]], C.GREEN, 2.6); } else { line([[-6, 0], [-9, -h * 0.7]], 2.6, INK, 0.5); line([[0, 0], [1, -h]], 2.6, INK, 0.5); line([[6, 0], [10, -h * 0.6]], 2.6, INK, 0.5); } }
            else if (kind < 0.84) { if (k > 0.02) { const g = E.back(k); line([[0, 0], [0, -20 * g]], 2.6, C.GREEN, 0.3); blob(0, -22 * g, 7.5 * g, 7.5 * g, i % 2 ? C.RED : '#fbf6ea', 2.6, 10); blob(0, -22 * g, 2.6 * g, 2.6 * g, C.YELLOW, 0, 8); } else line([[0, 0], [0, -9]], 2.6, INK, 0.3); }
            else blob(0, -4, 12 + 6 * hash(i, 7, 9), 5.5, k > 0.5 ? '#cfc2a2' : null, 2.6, 12);
            c.restore(); }
        }
        walkers.filter(w => w.layer === 2 - li).forEach(w => drawWalker(w));
        if (li === 2 && col && wave < 2420) {   // l'arc-en-ciel qui court au front de l'onde
          const fade = 1 - ss(1500, 2400, wave), bw = 15 + 13 * fade, cols = [C.RED, C.YELLOW, C.GREEN, C.BLUE];
          c.save(); c.globalAlpha *= fade; c.lineJoin = 'round';
          ringPath(bw * 2); c.lineWidth = bw * 4 + 9; c.strokeStyle = INK; c.stroke();
          cols.forEach((cc, j) => { ringPath(bw * (j + 0.5)); c.lineWidth = bw + 0.6; c.strokeStyle = cc; c.stroke(); });
          for (let j = 1; j < 4; j++) { ringPath(bw * j); c.lineWidth = 2.6; c.strokeStyle = INK; c.stroke(); }
          c.restore();
        }
        if (li === 2) {   // le livre, posé sur la plaine
          const lw = G.lwk; G.lwk = 1.28; Bk.draw(c, CAM7, { th: Math.PI, eye: 0, noLand: true, sprites: [], front: () => clasp(Math.PI / 2) }); G.lwk = lw;
          walkers.filter(w => w.layer === 3).forEach(w => drawWalker(w));
        }
      });
    });
    c.restore();
    CN.finish(c);
  }
  // un chemin clair entre deux traits d'encre
  function path(p, w, kAt) { const k = kAt(p[0][0], p[0][1]); begin(3490 + Math.round(w)); CN.withAmp(1.2, () => { const n = G.n; line(p, w + 6, INK, 1.2); G.n = n; line(p, w, k > 0.3 ? '#f6eed9' : '#efe6cd', 1.2); }); }
  // ceux qui partent : la Taupe devant (elle connaît la Terre), le chat sur sa tête, puis les quatre
  function walkersAt(t, cast) {
    const rs = roles(cast), out = [], order = [{ n: 'taupe', x: TAUPE_REST }].concat([0, 1, 2, 3].map(i => ({ n: rs[i].n, x: REST[i], i })));
    order.forEach((w, j) => {
      const home = Bk.screen(CAM7, w.x, YE - (w.i === undefined ? 0 : RESTY[w.i]), ZS), t0 = 38.75 + j * 0.46, v = 172;
      if (t < t0) {      // sur place : ils voient venir la couleur, puis le soleil
        const kw = clamp((2500 * E.out2(seg(t, 32.95, 36.5)) - Math.hypot(home[0] - EM[0], (home[1] - EM[1] - 90) / 0.62)) / 100, 0, 1), hop = E.arc(seg(t, 33.2 + j * 0.07, 33.62 + j * 0.07));
        let po; const up = ss(34.3 + j * 0.12, 34.8 + j * 0.12, t), joy = ss(36.4, 36.7, t) * (1 - ss(38.2, 38.4, t)), sun = ss(38.3, 38.6, t);
        if (w.n === 'taupe') po = Object.assign({}, M.pose('taupe', joy > 0.5 ? 'cheer' : 'idle', t, t * 11), { smile: kw > 0.5 });
        else { po = M.mix(Object.assign({}, M.pose(w.n, 'sit', t), { happy: true }), M.pose(w.n, 'idle', t), up); if (joy > 0.5) po = M.pose(w.n, 'cheer', t, t * 11 + j * 1.7); else if (up > 0.5) po = Object.assign({}, po, { look: sun > 0.5 ? [0.3, -0.9] : [S(t * 2.1 + j) > 0 ? 1 : -1, 0.5], wide: kw > 0.5 && t < 36.4 }); if (hop > 0.02) po = Object.assign({}, po, { wide: true, happy: false }); }
        out.push({ n: w.n, layer: 3, p: home, u: 0.6, flip: sun > 0.5 ? true : (j % 2 === 0), pose: po, dy: 34 * hop, cat: w.n === 'taupe' });
        return;
      }
      let d = (t - t0) * v; const first = [home].concat(NEAR), l1 = plen(first);
      if (d < l1) { const a = along(first, d), k = clamp(d / (l1 - 54), 0, 1), u = lerp(0.6, 0.42, k), hid = d > l1 - 54; out.push({ n: w.n, layer: hid ? 2 : 3, p: a.p, u, flip: true, pose: M.pose(w.n, 'walk', t, d / (22 * u) * 0.5), cat: w.n === 'taupe' }); return; }
      d = (d - l1) * 0.72; const l2 = plen(MID);
      if (d < l2) { const a = along(MID, d), k = d / l2, u = lerp(0.36, 0.27, k); out.push({ n: w.n, layer: 1, p: a.p, u, flip: a.dir < 0, pose: M.pose(w.n, 'walk', t, d / (22 * u) * 0.5), cat: w.n === 'taupe' }); return; }
      d = (d - l2) * 0.7; const a = along(FAR, d); if (!a.end) out.push({ n: w.n, layer: 0, p: a.p, u: 0.19, flip: true, pose: M.pose(w.n, 'walk', t, d / 5), cat: w.n === 'taupe' });
    });
    return out;
  }
  function drawWalker(w) {
    const lw = G.lwk; G.lwk = clamp(0.95 / Math.sqrt(w.u), 1, 2.2);
    if (w.n === 'taupe') { A.taupe(w.p[0], w.p[1], w.u, Object.assign({}, w.pose, { flip: w.flip, dy: w.dy })); A.cat(w.p[0] + (w.flip ? -2 : 2) * w.u, w.p[1] - (156 + (w.dy || 0)) * w.u, 0.55 * w.u, { flip: w.flip, tail: S(G.t * 3), blink: M.blink(G.t, 'cat') }); }
    else M.draw(w.n, { x: w.p[0], y: w.p[1], u: w.u, flip: w.flip, dy: w.dy }, w.pose);
    G.lwk = lw;
  }

  // ---------------------------------------------------------------- 44,05 – fin : la couverture, et l'œil
  function sting(c, t, cast) {
    const k = seg(t, T.s9, T.end), d = t - 46.72;
    V.kx = -0.1; V.ky = 0.78; G.amp = 1.5; G.step = 13; G.lwk = 0.95;
    const cam = { x: -762, y: TH + COV, z: 574, zoom: lerp(0.98, 1.2, E.out2(k)), sx: 0, sy: lerp(34, 10, k) };
    const q = CN.shake(d, 5, 0.3); cam.sx += q[0]; cam.sy += q[1];
    const open = d < 0 ? 0 : (d < 0.5 ? E.back(clamp(d / 0.5, 0, 1)) : 1) * (1 - 0.92 * E.arc(seg(t, 49.55, 49.9)));
    const look = d < 1.9 ? [-0.85, -0.75] : [lerp(-0.85, 0, E.out3(seg(d, 1.9, 2.1))), lerp(-0.75, 0, E.out3(seg(d, 1.9, 2.1)))];
    Bk.land(c, cam, { colour: 1 });
    Bk.draw(c, cam, { th: Math.PI, eye: open, lx: look[0], ly: look[1], sprites: [], behind: () => Bk.tufts(cam, { open: false, colour: 1 }),
      coverExtra: () => { begin(3500); CN.feather(430, 300, 0.5, 120, '#fbf6ea'); CN.feather(1130, 720, -0.9, 90, '#fbf6ea'); },
      front: () => clasp(Math.PI / 2) });
    CN.finish(c, { vignette: 0.16 + 0.3 * ss(46.5, 49.5, t) });
    CN.flash(c, '#0c0b10', t >= T.end ? 1 : 0);
  }

  Vi.part2 = function (c, t, cast) {
    if (t < T.wide) return chase(c, t, cast);
    if (t < T.s7) return after(c, t, cast);
    if (t < T.s9) return landscape(c, t, cast);
    return sting(c, t, cast);
  };
})();
