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
  const UPH = { toad: 168, rat: 186 }, RIDE = { dog: [10, 44], snake: [20, 30], fish: [0, 96] };   // la Taupe portée : sa hauteur à bout de bras ; sa place sur le dos de sa monture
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
  // ---------------------------------------------------------------- la Taupe et le chat Salem
  // Ils sortent de l'hôtel par la porte quand le sol gronde (le chat d'abord), attendent devant ; la Taupe est emportée par un héros,
  // le chat détale tout seul devant eux, saute du livre le premier et retombe sur ses pattes.
  const DOOR = { x: -1040, dz: 320 }, TSPOT = { x: HOTEL, dz: 60 }, CSPOT = { x: HOTEL - 80, dz: 24 }, IN_U = 0.74;   // la porte (au pied de la façade), où ils attendent, leur taille dans l'embrasure
  const tDoor = 18.55, tCatOut = 18.72, tTaupeOut = 19.0, tTaupeSpot = 20.15;
  Vi.doorAt = t => t < tDoor ? 0 : E.back(seg(t, tDoor, tDoor + 0.3));
  const CAT_U = 0.6, CAT_REST = -2470, CAT_RESTY = 14, CAT_LEAD = 120, CAT_HOME = TAUPE_REST - 104;
  const tCatGo = tsOf(0, CSPOT.x + CAT_LEAD), tCatEdge = tsOf(0, -PW + CAT_LEAD);          // il détale quand le premier coureur est sur lui ; il arrive au bord de la page
  const CJT = (700 + Math.sqrt(700 * 700 + 4 * 1300 * GY)) / 2600, tCatLand = tCatEdge + CJT, CAT_XL = -PW - 430 * CJT, tCatRest = tCatLand + 1.6;
  function taupeAt(ta, cast, th) {
    const ci = carrierIdx(cast), tp = tsOf(ci, HOTEL + 46), how = cast.how || 'arms';
    if (ta < tTaupeOut) return { hidden: true, pl: { x: DOOR.x, y: 0, u: IN_U, dz: DOOR.dz }, pose: {} };
    if (ta < tTaupeOut + 0.3) {         // dans l'embrasure : elle vient du noir
      const k = seg(ta, tTaupeOut, tTaupeOut + 0.3);
      return { clip: true, alpha: Math.min(1, k * 1.6), pl: { x: DOOR.x - 4 + 6 * k, y: 0, u: IN_U, dz: DOOR.dz }, pose: M.pose('taupe', 'walk', ta, k * 5) };
    }
    if (ta < tTaupeSpot) {              // elle descend vers nous, la canne devant
      const k = seg(ta, tTaupeOut + 0.3, tTaupeSpot), e = k * (2 - k) * 0.35 + k * 0.65;
      return { pl: { x: lerp(DOOR.x + 2, TSPOT.x, e), y: 0, u: lerp(IN_U, 1, e), dz: lerp(DOOR.dz, TSPOT.dz, e) }, pose: M.pose('taupe', 'walk', ta, 5 + e * 17) };
    }
    if (ta < T.tilt) return { pl: { x: TSPOT.x, y: 0, u: 1, dz: TSPOT.dz }, pose: Object.assign({}, M.pose('taupe', 'idle', ta), { cane: [70 + 3 * Math.abs(S(ta * 14)), -5 * Math.abs(S(ta * 14))], head: -0.06 }) };
    if (ta < tp) {                      // le sol gronde : elle sursaute, tend le museau, puis appelle à grands gestes
      const hop = E.arc(seg(ta, T.tilt, T.tilt + 0.36)), call = ss(T0 + 0.5, T0 + 0.8, ta), st = 1 - ss(T.tilt + 0.3, T.tilt + 0.6, ta);
      const po = call > 0.5 ? M.pose('taupe', 'call', ta, ta * 17) : st > 0.5 ? M.pose('taupe', 'startle', ta) : Object.assign({}, M.pose('taupe', 'sniff', ta), { head: -0.18 + 0.1 * S(ta * 9) });
      return { pl: { x: TSPOT.x, y: 0, u: 1, dz: TSPOT.dz, dy: 26 * hop }, pose: po };
    }
    const c = runnerAt(ci, ta, cast, th), te = teOf(ci), tl = te + TLAND;
    if (ta < tl) {
      const k = E.out3(seg(ta, tp, tp + 0.2)), ph = ta * 17;
      if (how !== 'claws') {
        const r = c.pl.rot || 0, cr = Co(r), sr = S(r), at2 = (ox, oy) => [c.pl.x + ox * cr - oy * sr, c.pl.y + ox * sr + oy * cr];
        if (how === 'ride') {   // à califourchon sur le dos de son porteur (le Chien), la canne en avant comme une lance : ses pieds passent derrière lui
          const q = RIDE[cast.carrier] || RIDE.dog, P = at2(q[0], -(c.pose.dy || 0) - q[1] - 5 * Math.abs(S(ph * 0.5)));
          return { pl: { x: lerp(HOTEL, P[0], k), y: lerp(0, P[1], k) - 70 * E.arc(k), u: 1, rot: r * k, flip: k > 0.3, dz: 60 * (1 - k) }, pose: M.pose('taupe', 'ride', ta, ph), carried: true, behind: k > 0.6 }; }
        // portée à bout de bras : elle suit son porteur, même quand il bascule dans le saut
        const up = (c.pose.dy || 0) + (UPH[cast.carrier] || 168), P = at2(58, -up);
        return { pl: { x: lerp(HOTEL, P[0], k), y: lerp(0, P[1], k), u: 1, rot: (-1.5 + r) * k, dz: 60 * (1 - k) }, pose: M.pose('taupe', 'carried', ta, ph), carried: true }; }
      const y = c.pl.y - 24 - 9 * S(ph * 0.5); return { pl: { x: lerp(HOTEL, c.pl.x - 4, k), y: lerp(0, y, k), u: 1, dz: 60 * (1 - k) }, pose: { step: S(ph * 0.6), hand: [44, -100], cane: [36, -168], head: -0.1, mouth: 0.9, eyes: -0.5, arm2: [-46 + 8 * S(ph), -60 + 12 * S(ph * 1.3)] }, carried: true };
    }
    // posée : une roulade, assise et sonnée (des étoiles lui tournent autour, sa canne s'est plantée à côté) ; puis elle se relève, sursaute au fermoir, rit, et se penche vers le chat
    const tr = ta - tl, k = clamp(tr / 0.7, 0, 1), x = lerp(XL - 30, TAUPE_REST, k), y = GY - 150 * E.arc(k) - (1 - k) * 60, tf = ta + FREEZE;
    if (k < 1) return { pl: { x, y, u: 1, rot: -TAU * k }, pose: { noCane: true, hand: [44, -90], arm2: [-44, -90], mouth: 0.9, eyes: -0.5 }, cane: { k: tr / 0.7, land: false } };
    const R = tl + 0.7 + FREEZE, tU = Math.max(28.95, R + 0.4), up = seg(tf, tU, tU + 0.3), startle = E.arc(seg(tf, 29.5, 29.86)), laugh = ss(30.25, 30.55, tf), turn = tf > 31.1;
    let po, dy = 0, cane = null, dizzy = 0, flip = false;
    if (up <= 0) { po = Object.assign({}, M.pose('taupe', 'dizzy', ta), { sq: 0.2 * (1 - clamp((tf - R) / 0.25, 0, 1)) }); cane = { planted: tf - R }; dizzy = clamp((tf - R) / 0.2, 0, 1); }
    else if (up < 1) { po = Object.assign({}, M.pose('taupe', 'idle', ta), { head: 0.14 * S(tf * 34) * (1 - up), sq: 0.1 * E.arc(up) }); dy = 16 * E.arc(up); dizzy = 1 - up; }
    else {
      po = Object.assign({}, M.pose('taupe', 'idle', ta), { head: 0.12 * S(tf * 34) * (1 - ss(tU + 0.3, tU + 0.6, tf)) });
      if (startle > 0.02 || (tf >= 29.5 && tf < 30.0)) po = M.pose('taupe', 'startle', ta);
      if (laugh > 0.5) po = M.pose('taupe', 'laugh', tf);
      if (turn) { const kt = ss(31.1, 31.45, tf); flip = true; po = M.mix(po, Object.assign({}, M.pose('taupe', 'idle', ta), { head: 0.26, smile: true, eyes: 0.7 }), kt); po.smile = true; }
      dy = 22 * startle;
    }
    return { pl: { x, y: GY, u: 1, dy, flip }, pose: po, cane, dizzy };
  }
  // le chat : { hidden } ou { clip, alpha, x, y, dz, u, front (devant les coureurs), o (sa pose pour A.cat) }
  function catAt(ta, cast, th) {
    const tf = ta + FREEZE, bl = M.blink(ta, 'cat'), tw = S(ta * 3);
    if (ta < tCatOut) return { hidden: true };
    if (ta < tCatOut + 0.22) { const k = seg(ta, tCatOut, tCatOut + 0.22); return { clip: true, alpha: Math.min(1, k * 2), x: DOOR.x + 14 - 6 * k, y: 0, dz: DOOR.dz, u: CAT_U * IN_U, o: { mode: 'walk', ph: k * 4, flip: true, tail: tw, blink: bl } }; }
    if (ta < 19.7) { const k = seg(ta, tCatOut + 0.22, 19.7), e = E.out2(k) * 0.4 + k * 0.6; return { x: lerp(DOOR.x + 8, CSPOT.x, e), y: 0, dz: lerp(DOOR.dz, CSPOT.dz, e), u: CAT_U * lerp(IN_U, 1, e), o: { mode: 'walk', ph: 4 + e * 26, flip: true, tail: tw, blink: bl } }; }
    const spot = { x: CSPOT.x, y: 0, dz: CSPOT.dz, u: CAT_U };
    if (ta < T.tilt) { const pw = ss(19.85, 19.98, ta) * (1 - ss(20.2, 20.28, ta)); return Object.assign({}, spot, { o: { tail: tw, blink: pw > 0.5 ? 1 : bl, paw: pw, lick: S(ta * 26) > 0 ? 1 : 0, head: 0.2 * pw + 0.04 * pw * S(ta * 26) } }); }
    if (ta < 22.2) { const hop = E.arc(seg(ta, T.tilt, T.tilt + 0.34)); return Object.assign({}, spot, { o: { mode: 'arch', dy: 52 * hop, ear: 1, wide: true, mouth: hop > 0.1 ? 1 : 0.6 * Math.max(0, S(ta * 7)), tail: S(ta * 23) * 0.5, dx: 0 } }); }
    if (ta < tCatGo - 0.22) { const q = (ta - 22.2) * 4.2, dx = 30 * S(q); return Object.assign({}, spot, { x: spot.x + dx, o: { mode: 'walk', ph: q * 3.4, flip: Co(q) < 0, tail: S(ta * 11) * 0.7, ear: 0.5, wide: true, mouth: Math.max(0, S(ta * 5.3)) > 0.8 ? 0.8 : 0, look: [Co(q) < 0 ? -1 : 1, 0] } }); }
    if (ta < tCatGo) { const k = seg(ta, tCatGo - 0.22, tCatGo); return Object.assign({}, spot, { x: lerp(spot.x + 30 * S((tCatGo - 0.22 - 22.2) * 4.2), spot.x, k), o: { mode: 'run', ph: -Math.PI / 2, flip: true, sq: 0.16 * k, ear: 1, wide: true } }); }
    if (ta < tCatEdge) {                // ventre à terre, juste devant le premier coureur
      const x = sAt(0, ta) - CAT_LEAD, d = CSPOT.x - x, ph = d / 21, k = seg(ta, tCatGo, tCatGo + 0.25);
      return { x, y: 0, dz: lerp(CSPOT.dz, -18, k), u: CAT_U, front: k > 0.5, run: true, o: { mode: 'run', ph, flip: true, ear: 0.8, wide: true, dy: 7 * Math.abs(Co(ph)) } };
    }
    if (ta < tCatLand) {                // le saut : le premier dehors
      const tau = ta - tCatEdge, yw = 700 * tau - 1300 * tau * tau, vy = 700 - 2600 * tau;
      return { x: -PW - 430 * tau, y: -yw, dz: -18, u: CAT_U, front: true, o: { mode: 'leap', k: tau / CJT, flip: true, rot: 0.5 * Math.atan2(vy, 430), ear: 0.6, wide: true, mouth: 0.7 } };
    }
    if (ta < tCatRest) {                // retombé sur ses pattes, il file se mettre à l'abri
      const d2 = ta - tCatLand, k = d2 / 1.6, e = E.out2(k), x = lerp(CAT_XL, CAT_REST, e), ph = (CAT_XL - x) / 21;
      const o = k < 0.88 ? { mode: 'run', ph, flip: true, ear: 0.8, wide: true, dy: 6 * Math.abs(Co(ph)), sq: 0.24 * (1 - clamp(d2 / 0.14, 0, 1)) } : { mode: 'walk', ph, flip: k < 0.95, wide: true, tail: tw };
      return { x, y: GY + CAT_RESTY * e, dz: -18 * (1 - e), u: CAT_U, front: true, o };
    }
    // à l'abri : il regarde le livre, fait sa toilette pendant que les autres sont sonnés, bondit au fermoir, puis vient se frotter à la Taupe
    const rest = { x: CAT_REST, y: GY + CAT_RESTY, dz: 0, u: CAT_U, front: true };
    if (tf < 29.5) { const pw = ss(28.78, 28.92, tf) * (1 - ss(29.36, 29.46, tf)); return Object.assign(rest, { o: { tail: tw, blink: pw > 0.5 ? 1 : bl, wide: tf < 28.75, look: [1, 0], paw: pw, lick: S(tf * 26) > 0 ? 1 : 0, head: 0.2 * pw + 0.04 * pw * S(tf * 26) } }); }
    if (tf < 30.2) { const hop = E.arc(seg(tf, 29.5, 29.92)); return Object.assign(rest, { o: { mode: 'arch', dy: 64 * hop, ear: 1, wide: true, mouth: hop > 0.05 ? 1 : 0.5, tail: S(tf * 23) * 0.5 } }); }
    if (tf < 30.6) return Object.assign(rest, { o: { tail: tw, wide: tf < 30.4, look: [1, 0], head: 0.16 * ss(30.3, 30.5, tf), blink: bl } });
    const gx = TAUPE_REST - 56, kw = seg(tf, 30.6, 31.3);
    if (kw < 1) return Object.assign(rest, { x: lerp(CAT_REST, gx, E.io2(kw)), o: { mode: 'walk', ph: E.io2(kw) * 9.5, tail: 0.6 + 0.3 * tw, blink: bl, look: [1, 0] } });
    if (tf < 32.15) return Object.assign(rest, { x: gx + 5 * S(tf * 5), o: { mode: 'walk', ph: 0.5 * S(tf * 5), rot: 0.05 * S(tf * 5), tail: 0.8 + 0.2 * S(tf * 17), blink: 1, head: -0.18 + 0.1 * S(tf * 5) } });
    const kb = seg(tf, 32.15, 32.5);      // puis il s'écarte d'un pas et s'assoit, le nez levé vers elle
    if (kb < 1) return Object.assign(rest, { x: lerp(gx, CAT_HOME, E.io2(kb)), o: { mode: 'walk', ph: kb * 6, flip: true, tail: 0.7, blink: bl } });
    return Object.assign(rest, { x: CAT_HOME, o: { tail: tw, blink: bl, look: [0.8, -0.8], head: -0.12 } });
  }
  Vi.CAT_U = CAT_U; Vi.CAT_HOME = [CAT_HOME, CAT_RESTY];
  Object.assign(Vi, { runnerAt, taupeAt, catAt, sAt, teOf, roles });

  // l'embrasure de la porte de l'hôtel (repère de la scène) : ce qui est encore dedans ne se voit que par là
  function doorClip(c) { const ox = DOOR.x + V.kx * DOOR.dz, oy = -V.ky * DOOR.dz; c.beginPath(); [[-31, 0], [-31, -82], [0, -97], [31, -82], [31, 0]].forEach((q, i) => i ? c.lineTo(ox + q[0], oy + q[1]) : c.moveTo(ox + q[0], oy + q[1])); c.closePath(); c.clip(); }
  // dessine la Taupe (tp = taupeAt) : elle, sa canne plantée à côté quand elle l'a lâchée, les étoiles quand elle est sonnée
  function keeper(c, tp) {
    if (tp.hidden) return;
    const pl = tp.pl, off = pl.dz ? [V.kx * pl.dz, -V.ky * pl.dz] : [0, 0], x = pl.x + off[0], y = pl.y + off[1];
    c.save(); if (tp.clip) doorClip(c); if (tp.alpha !== undefined) c.globalAlpha *= tp.alpha;
    if (tp.cane && tp.cane.planted !== undefined) U(() => { const d = tp.cane.planted, w = 0.16 * Math.exp(-d * 4) * Co(d * 26); A.cane(x + 74, y + 2, x + 74 + 96 * S(0.1 + w), y + 2 - 96 * Co(0.1 + w)); });
    else if (tp.cane) U(() => { const k = tp.cane.k, a = k * 9, cx = lerp(XL + 20, TAUPE_REST + 78, k), cy = GY - 260 * E.arc(k) - 60 * (1 - k); A.cane(cx - 48 * Co(a), cy - 48 - 48 * S(a), cx + 48 * Co(a), cy - 48 + 48 * S(a)); });
    A.taupe(x, y, pl.u || 1, Object.assign({}, tp.pose, { rot: pl.rot, dy: (tp.pose.dy || 0) + (pl.dy || 0), flip: pl.flip }));
    if (tp.dizzy > 0.02) U(() => { c.save(); c.globalAlpha *= tp.dizzy; for (let i = 0; i < 3; i++) { const a = G.t * 6 + i * TAU / 3; begin(3070 + i); CN.spark(x + 4 + 38 * Co(a), y - 142 + 11 * S(a), 9 + 2 * S(a), C.YELLOW, a); } c.restore(); });
    c.restore();
  }
  function drawCat(c, ct) {
    if (ct.hidden) return;
    const off = ct.dz ? [V.kx * ct.dz, -V.ky * ct.dz] : [0, 0];
    c.save(); if (ct.clip) doorClip(c); if (ct.alpha !== undefined) c.globalAlpha *= ct.alpha;
    A.cat(ct.x + off[0], ct.y + off[1], ct.u, ct.o); c.restore();
  }
  // la Taupe et le chat seuls, avant que la page se soulève (ils sortent de l'hôtel)
  Vi.keepers = function (c, t, cast) { if (t < tCatOut) return; keeper(c, taupeAt(t, cast, 0)); drawCat(c, catAt(t, cast, 0)); };

  // tous les coureurs, sur le plan de l'action (repère de la scène). fx.dust : la poussière de la course
  function runners(c, ta, cast, th, fx) {
    fx = fx || {}; const rs = [0, 1, 2, 3].map(i => runnerAt(i, ta, cast, th)), tp = taupeAt(ta, cast, th), ci = carrierIdx(cast);
    // la poussière sous les pas, les traits de vitesse
    U(() => {
      rs.forEach((r, i) => { if (!r.run) return; for (let j = 0; j < 4; j++) { const tj = (Math.floor(ta / 0.11) - j) * 0.11 + 0.02 * i, age = ta - tj, sj = sAt(i, tj); if (sj > 0 || sj < -PW || age < 0) continue; begin(3000 + i * 10 + (Math.floor(tj / 0.11) % 9)); CN.puff(sj + 24, -8, 24, age / 0.5, '#f3ead3', i + j); } });
      rs.forEach((r, i) => { if (r.run && r.s < -150) { c.save(); c.globalAlpha *= 0.7; begin(3050 + i); for (let j = 0; j < 3; j++) { const yy = -36 - j * 34, l = 60 + 40 * hash(i, j, Math.floor(ta * 12)); line([[r.pl.x + 66, yy], [r.pl.x + 66 + l, yy]], 3, INK, 0.4); } c.restore(); } });
    });
    const drawTaupe = () => keeper(c, tp);
    const how = cast.how || 'arms';
    if (!tp.carried || how === 'claws') drawTaupe();
    const ct = catAt(ta, cast, th); if (!ct.front) drawCat(c, ct);
    [3, 2, 1, 0].forEach(i => { const r = rs[i], pl = Object.assign({}, r.pl);
      if (how === 'claws' && i === ci && ta > T0 + 1) { const tl = teOf(ci) + TLAND; pl.dy = (pl.dy || 0) + 185 * E.out3(seg(ta, tsOf(ci, HOTEL + 300), tsOf(ci, HOTEL + 60))) * (1 - E.io2(seg(ta, tl, tl + 0.45))); }   // le Hibou vole plus haut, la Taupe pendue à ses serres, puis redescend
      else if (tp.carried && i === ci && how === 'arms') r.pose = Object.assign({}, r.pose, { armR: -1.25, armL: -1.9 });
      if (tp.carried && i === ci && how === 'ride' && tp.behind) drawTaupe();                          // à califourchon : elle passe derrière sa monture
      M.draw(r.n, pl, r.pose); if (tp.carried && i === ci && (how === 'arms' || (how === 'ride' && !tp.behind))) drawTaupe(); });
    if (ct.front) drawCat(c, ct);
    if (ct.run) U(() => { for (let j = 0; j < 3; j++) { const tj = (Math.floor(ta / 0.09) - j) * 0.09, age = ta - tj; if (tj < tCatGo || age < 0) continue; begin(3060 + (Math.floor(tj / 0.09) % 7)); CN.puff(sAt(0, tj) - CAT_LEAD + 20, -4, 13, age / 0.4, '#f3ead3', j + 3); } });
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
    const sp = Vi.sceneryAt(ta, th);
    sp.push({ where: 'R', x: CX, z: ZS, o: 1, h: 60, tip: D.debrisTip(th), draw: () => Vi.debris(cast) });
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
  // La route : un seul trait continu à l'écran, du pré jusque sous le soleil. Elle monte le champ, passe la crête au point exact où
  // commence la colline verte, la traverse, passe la seconde crête là où commence la colline du fond : ceux qui marchent ne sont jamais cachés.
  const smooth = (p, n) => { const out = [], P = i => p[clamp(i, 0, p.length - 1)]; for (let i = 0; i < p.length - 1; i++) for (let j = 0; j < n; j++) { const t = j / n, a = P(i - 1), b = P(i), c2 = P(i + 1), d = P(i + 2), q = k => 0.5 * (2 * b[k] + (c2[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c2[k] - d[k]) * t * t + (3 * b[k] - 3 * c2[k] + d[k] - a[k]) * t * t * t); out.push([q(0), q(1)]); } out.push(p[p.length - 1]); return out; };
  const CREST1 = [170, RIDGE[2](170)], CREST2 = [850, RIDGE[1](850)], CREST3 = [628, RIDGE[0](628)];
  const LEGS = [
    { p: smooth([[540, 952], [330, 872], [205, 762], CREST1], 5), u0: 0.6, u1: 0.4, w: [31, 19], layer: 3 },
    { p: smooth([CREST1, [214, 640], [300, 602], [520, 578], [760, 566], [824, 549], CREST2], 5), u0: 0.4, u1: 0.25, w: [18, 11], layer: 1 },
    { p: smooth([CREST2, [846, 500], [800, 478], [720, 462], [660, 446], CREST3], 5), u0: 0.25, u1: 0.15, w: [10.5, 6], layer: 0 },
  ];
  const SP = 330;                                    // la vitesse de marche (unités du monde par seconde) : à l'écran, SP × l'échelle du marcheur
  // où en est un marcheur parti de « home » depuis tt secondes : { p, u, layer, flip } ; null quand il a passé la dernière crête
  function routeAt(home, tt) {
    for (let i = 0; i < LEGS.length; i++) {
      const lg = LEGS[i], pts = i === 0 ? [home].concat(lg.p.slice(lg.p.findIndex(q => q[0] < home[0] - 60))) : lg.p, L = plen(pts), dur = L / (SP * (lg.u1 - lg.u0)) * Math.log(lg.u1 / lg.u0);
      if (tt < dur) { const u = lg.u0 * Math.exp(tt * SP * (lg.u1 - lg.u0) / L), a = along(pts, (u - lg.u0) * L / (lg.u1 - lg.u0)); return { p: a.p, u, layer: lg.layer, flip: a.dir < 0 }; }
      tt -= dur;
    }
    return null;
  }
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
        // la route de ce plan, coupée net par sa crête (elle passe derrière) ; puis le trait de la crête
        c.save(); c.beginPath(); poly.forEach((q, i) => i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1])); c.closePath(); c.clip(); road(LEGS[2 - li], kAt, li); c.restore();
        begin(L.seed + 1); line(pts, 4.5, INK, 1.6);
        if (li === 0) { begin(L.seed + 2); for (let i = 0; i < 26; i++) { const x = 30 + i * 76 + 30 * hash(i, 1, 9), y = L.f(x) + 18 + 22 * hash(i, 2, 9); if (LEGS[2].p.some(q => Math.hypot(q[0] - x - 8, q[1] - y - 3) < 22)) continue; line([[x, y], [x + 16, y + 7]], 2.2, INK, 0.5); } }
        if (li === 1) { // de petits arbres en boule
          [[120, 0.9], [452, 0.75], [660, 1.0], [985, 0.8], [1235, 1.05], [1490, 0.8], [1790, 1.0]].forEach((q, i) => { const x = q[0], y = L.f(x) + 34 + 20 * (i % 3), k = kAt(x, y), r = 25 * q[1]; begin(L.seed + 4 + i); line([[x, y], [x, y - 30 * q[1]]], 3.6, INK, 0.4); blob(x, y - 30 * q[1] - r * 0.8, r, r, k > 0.02 ? mixc('#efe6cd', mixc(C.GREEN, INK, 0.18), k) : '#efe6cd', 3.6, 16); }); }
        if (li === 2) {
          for (let i = 0; i < 46; i++) { const x = hash(i, 3, 9) * 1960 - 20, y = 706 + hash(i, 4, 9) * 360; if (x > 880 && y > 640 && x < 1990) continue; if (LEGS[0].p.some(q => Math.hypot(q[0] - x, q[1] - y + 8) < 34)) continue; const k = kAt(x, y), kind = hash(i, 5, 9), h = 15 + 12 * hash(i, 6, 9); c.save(); c.translate(x, y); begin(L.seed + 20 + i);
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
  // la route d'un plan : un ruban clair qui s'amincit en s'éloignant, entre deux traits d'encre. Elle dépasse un peu de chaque bout : la crête la coupe.
  function road(lg, kAt, li) {
    const p0 = lg.p, n = p0.length, ext = (a, b, d) => { const l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1; return [b[0] + (b[0] - a[0]) / l * d, b[1] + (b[1] - a[1]) / l * d]; };
    const pts = (li === 2 ? [] : [ext(p0[1], p0[0], 26)]).concat(p0, [ext(p0[n - 2], p0[n - 1], 24)]), L = plen(pts), left = [], right = []; let acc = 0;
    for (let i = 0; i < pts.length; i++) {
      if (i) acc += Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]);
      const a = pts[Math.max(0, i - 1)], b = pts[Math.min(pts.length - 1, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], d = Math.hypot(dx, dy) || 1, w = lerp(lg.w[0], lg.w[1], acc / L) / 2;
      left.push([pts[i][0] - dy / d * w, pts[i][1] + dx / d * w]); right.push([pts[i][0] + dy / d * w, pts[i][1] - dx / d * w]);
    }
    const k = kAt(p0[0][0], p0[0][1]), cap = [];
    if (li === 2) { const a = p0[0], b = p0[1], l = Math.hypot(b[0] - a[0], b[1] - a[1]), fx = (b[0] - a[0]) / l, fy = (b[1] - a[1]) / l, w = lg.w[0] / 2; for (let j = 1; j < 6; j++) { const an = Math.PI * j / 6; cap.push([a[0] + w * (Co(an) * -fy - S(an) * fx), a[1] + w * (Co(an) * fx - S(an) * fy)]); } }   // le bout du chemin, arrondi, là où ils sont tombés (du bord gauche au bord droit)
    begin(3490 + li * 3); CN.withAmp(1.1, () => { shape(right.concat(left.slice().reverse(), cap), k > 0.3 ? '#f6eed9' : '#efe6cd', 0); line(left.slice().reverse().concat(cap, right), 3, INK, 1.1); });
  }
  // ceux qui partent : le chat devant, la queue en l'air (il s'arrête, se retourne, attend), la Taupe qui tâte le chemin de sa canne, puis les quatre
  const tGo = 38.75, tCat = 38.45;
  function walkersAt(t, cast) {
    const rs = roles(cast), out = [], order = [{ n: 'taupe', x: TAUPE_REST }].concat([0, 1, 2, 3].map(i => ({ n: rs[i].n, x: REST[i], i })));
    const wave = 2500 * E.out2(seg(t, 32.95, 36.5)), joy = ss(36.4, 36.7, t) * (1 - ss(38.2, 38.4, t)), sun = ss(38.3, 38.6, t);
    order.forEach((w, j) => {
      const home = Bk.screen(CAM7, w.x, YE - (w.i === undefined ? 0 : RESTY[w.i]), ZS), t0 = tGo + j * 0.46;
      if (t < t0) {      // sur place : ils voient venir la couleur, puis le soleil
        const kw = clamp((wave - Math.hypot(home[0] - EM[0], (home[1] - EM[1] - 90) / 0.62)) / 100, 0, 1), hop = E.arc(seg(t, 33.2 + j * 0.07, 33.62 + j * 0.07));
        let po, flip = sun > 0.5 ? true : (j % 2 === 0), dy = 34 * hop; const up = ss(34.3 + j * 0.12, 34.8 + j * 0.12, t);
        if (w.n === 'taupe') {
          // elle était penchée vers le chat ; elle sursaute, puis hume l'air qui a changé (elle ne voit pas la couleur : elle la sent), fête, tend le museau au soleil
          if (t < 33.2) po = Object.assign({}, M.pose('taupe', 'idle', t), { head: 0.26, smile: true, eyes: 0.7 });
          else if (hop > 0.02 || t < 33.75) { po = M.pose('taupe', 'startle', t); flip = false; }
          else if (joy > 0.5) po = M.pose('taupe', 'cheer', t, t * 11);
          else if (sun > 0.5) po = M.pose('taupe', 'sun', t);
          else { po = M.pose('taupe', 'sniff', t); flip = S(t * 1.5 + 0.6) > 0; dy += 5 * Math.abs(S(t * 3)); }
        } else { po = M.mix(Object.assign({}, M.pose(w.n, 'sit', t), { happy: true }), M.pose(w.n, 'idle', t), up); if (joy > 0.5) po = M.pose(w.n, 'cheer', t, t * 11 + j * 1.7); else if (up > 0.5) po = Object.assign({}, po, { look: sun > 0.5 ? [0.3, -0.9] : [S(t * 2.1 + j) > 0 ? 1 : -1, 0.5], wide: kw > 0.5 && t < 36.4 }); if (hop > 0.02) po = Object.assign({}, po, { wide: true, happy: false }); }
        out.push({ n: w.n, layer: 3, p: home, u: 0.6, flip, pose: po, dy });
        return;
      }
      const tt = t - t0, r = routeAt(home, tt); if (!r) return;
      out.push({ n: w.n, layer: r.layer, p: r.p, u: r.u, flip: r.flip, pose: M.pose(w.n, 'walk', t, SP * tt / 44) });
    });
    // le chat
    const H = Bk.screen(CAM7, Vi.CAT_HOME[0], YE - Vi.CAT_HOME[1], ZS), cu = 0.6 * CAT_U, bl = M.blink(t, 'cat'), tw = S(t * 3);
    let cat;
    if (t < 33.2) cat = { p: H, o: { tail: tw, blink: bl, look: [0.8, -0.8], head: -0.12 } };
    else if (t < 33.72) { const hop = E.arc(seg(t, 33.2, 33.66)); cat = { p: H, o: { mode: 'arch', dy: 70 * hop, ear: 1, wide: true, mouth: 1, tail: S(t * 23) * 0.5 } }; }
    else if (t < 34.75) { const k = seg(t, 33.8, 34.75), e = E.out2(k), x = H[0] - 190 * e; cat = { p: [x, H[1] + 6 * e], o: k <= 0 ? { mode: 'arch', flip: true, ear: 0.6, wide: true } : { mode: 'run', ph: (H[0] - x) / 12, flip: true, ear: 0.5, wide: true, dy: 6 * Math.abs(Co((H[0] - x) / 12)) } }; }      // la couleur vient de passer : il court après
    else if (t < 35.7) cat = { p: [H[0] - 190, H[1] + 6], o: { flip: true, tail: S(t * 6), look: [1, -0.4], wide: t < 35.0, blink: bl, head: -0.1 } };                              // elle est trop rapide : il la regarde filer sur les collines
    else if (t < 36.4) { const k = E.io2(seg(t, 35.7, 36.4)), x = H[0] - 190 * (1 - k); cat = { p: [x, H[1] + 6 * (1 - k)], o: { mode: 'walk', ph: k * 24, tail: 0.7 + 0.3 * tw, blink: bl } }; }
    else if (t < 38.2) { const q = (t - 36.4) * 5.2, hop = Math.abs(S(q)); cat = { p: H, o: hop > 0.45 ? { mode: 'leap', k: 0.3, dy: 62 * hop, rot: -0.25 * Co(q) * (S(q) > 0 ? 1 : -1), flip: Math.floor(q / Math.PI) % 2 === 1, tail: 1 } : { mode: 'walk', ph: 0, dy: 62 * hop, flip: Math.floor(q / Math.PI) % 2 === 1, tail: 1, sq: 0.18 * (1 - hop / 0.45) } }; }
    else if (t < tCat) cat = { p: H, o: { flip: true, tail: 0.9, look: [0.4, -0.8], blink: bl, head: -0.16 } };
    else {
      // il trotte devant, s'assoit, se retourne vers la Taupe, repart quand elle arrive
      const d = t - tCat, cyc = Math.floor(d / 1.7), f = d - cyc * 1.7, tt = 0.3 + cyc * 1.7 + Math.min(f, 1.0) * 1.7, r = routeAt(H, tt), wait = f > 1.05;
      if (r) cat = { p: r.p, layer: r.layer, u: r.u * CAT_U, o: wait ? { flip: !r.flip, tail: S(t * 7), look: [1, 0], blink: bl } : { mode: 'walk', ph: SP * tt / 21, flip: r.flip, tail: 0.8 + 0.2 * tw, blink: bl, dy: 2 * Math.abs(S(SP * tt / 21)) } };
    }
    if (cat) out.push({ n: 'cat', layer: cat.layer === undefined ? 3 : cat.layer, p: cat.p, u: cat.u || cu, o: cat.o });
    return out;
  }
  function drawWalker(w) {
    const lw = G.lwk; G.lwk = clamp(0.95 / Math.sqrt(w.u), 1, 2.2);
    if (w.n === 'cat') { G.lwk = clamp(0.8 / Math.sqrt(w.u), 1, 2.0); A.cat(w.p[0], w.p[1], w.u, w.o); }
    else if (w.n === 'taupe') A.taupe(w.p[0], w.p[1], w.u, Object.assign({}, w.pose, { flip: w.flip, dy: (w.pose.dy || 0) + (w.dy || 0) }));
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

  Vi.slamFx = slamFx; Vi.clasp = clasp;      // le film de la défaite s'en sert (defaite.js)
  Vi.part2 = function (c, t, cast) {
    if (t < T.wide) return chase(c, t, cast);
    if (t < T.s7) return after(c, t, cast);
    if (t < T.s9) return landscape(c, t, cast);
    return sting(c, t, cast);
  };
})();
