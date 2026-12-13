// Film de la défaite : « La Droite ». Melchisédech gagne (demande de Loïc, 11 déc. : « une animation de fin de partie en cas d'échec,
// dans le cas où Melchisédech gagne […] de la même qualité que l'animation de victoire »).
// Le film dure la musique « fin_melchisedech » (56 s, 80 à la noire : un temps = 0,75 s, une phrase = 9 s) et se cale sur elle.
// 0 – 9 s     le dernier bond : les trois alliés sautent sur la carte de Melchisédech ; le soleil noir ouvre un œil, ses fils les arrêtent
//             en l'air. Ils lâchent leurs armes, perdent leur chapeau et leur couleur.
// 9 – 18 s    rangés : leurs cartes sortent de la page, on les y descend, on les retourne. Melchisédech sort de la sienne (l'ami est dedans,
//             les habits lui vont) et ramasse les trois cartes.
// 18 – 27 s   « Assieds-toi à ma droite » : la table sort de la page en livre animé, avec les anciens prêtres (des découpes grises, les yeux
//             fermés) et la chaise haute (jamais l'enfant : seulement sa chaise). Il passe devant eux, s'assoit ; le pain glisse devant lui ;
//             les fils se tendent, il se fige, sa couleur s'en va : une découpe de plus.
// 27 – 36 s   la caméra s'élève : c'était le Livre, et tous les fils montent au soleil noir.
// 36 – 45 s   le livre se referme sur eux. Personne ne court.
// 45 – 56 s   la couverture : l'œil est resté ouvert. La dernière couleur s'en va, sauf le rouge de l'œil.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, V = CN.V, A = CN.A, M = CN.M, Bk = CN.Bk, Fu = CN.Fu, D = CN.D, Vi = CN.Vi, INK = C.INK;
  const { shape, blob, line, limb, dot, tri, at, begin, hash, clamp, lerp, seg, E, TAU, mixc, kf, almond, rays, ring, P3 } = CN;
  const PW = Bk.PW, PD = Bk.PD, TH = Bk.TH, COV = Bk.COV, RIM = Bk.RIM, ss = Bk.ss, YE = Bk.YE, S = Math.sin, Co = Math.cos, HALF = Math.PI / 2, DEG = Math.PI / 180;
  const U = Vi.U, ZS = Vi.ZS, CX = Vi.CX, CS = Vi.CS;
  const De = CN.De = {};
  const T = De.T = { leap: 2.25, catch: 3.0, drain: [4.5, 5.25, 6.0], cards: 9.0, low: [10.5, 11.25, 12.0], flip: [13.5, 13.875, 14.25], out: 15.0, take: [16.0, 16.375, 16.75], turn: 17.4,
    table: 18.0, go: 19.5, hop: 23.25, sit: 24.0, bread: 24.75, reach: 25.5, tug: 26.25, crane: 27.0, wide: 31.5, drop: 36.0, close: 36.75, slam: 42.75, clasp: 44.25, cover: 45.0, grey: 48.75, blink: 52.4, end: 55.6 };
  const DUR = 56;
  const damp = (d, f, k) => d < 0 ? 0 : Math.exp(-d * k) * Co(d * f);

  // ---------------------------------------------------------------- la distribution : celle du film de fin, plus les anciens prêtres
  // (les deux animaux qui ne sont pas de cette table : ce sont d'autres parties. Jamais un héros de la table : on vient de voir les alliés
  // rangés dans leurs cartes, un des leurs assis à table ferait croire que ce sont eux)
  const PRED = ['owl', 'toad', 'snake', 'rat', 'dog', 'fish'];
  function castOf(opt) { const c = Vi.castOf(opt); c.preds = PRED.filter(n => c.party.indexOf(n) < 0).slice(0, 2); return c; }
  De.castOf = castOf;

  // ---------------------------------------------------------------- le soleil noir : c'est lui qui tient les fils
  // son centre, dans le repère de la scène (il est au fond de la page : il glisse quand la caméra s'élève)
  // (une tirette de livre animé : il glisse le long de la page et précède le nouveau prêtre jusqu'au-dessus de la chaise haute)
  let NOW = 0;
  const SUNX1 = 1215, SUNUP = 84;
  const sunK = t => E.io2(seg(t, 19.7, 23.0));
  const sunX = t => lerp(150, SUNX1, sunK(t)), sunUp = t => SUNUP * sunK(t);
  const SUNP = () => [sunX(NOW) + V.kx * (860 - ZS), -400 - sunUp(NOW) - V.ky * (860 - ZS)];
  const sunEdge = (p, r) => { const s = SUNP(), dx = p[0] - s[0], dy = p[1] - s[1], l = Math.hypot(dx, dy) || 1; return [s[0] + dx / l * (r || 96), s[1] + dy / l * (r || 96) * 0.6]; };
  function sunEyeAt(t) {
    let open = t < 2.5 ? 0 : E.back(seg(t, 2.5, 2.85));
    [7.6, 13.0, 23.55, 33.0].forEach(tb => { open *= 1 - 0.95 * E.arc(seg(t, tb, tb + 0.3)); });
    open *= 1 - ss(T.drop + 0.1, T.drop + 0.5, t);
    const look = kf(t, [[0, [0.2, 0.9]], [T.cards, [0.3, 0.9]], [T.out - 0.2, [0.3, 0.9]], [T.out + 0.3, [0.95, 0.55], E.out3], [T.table, [0.95, 0.5]], [T.go, [0.9, 0.6]], [21.5, [0.2, 0.95], E.io2], [T.hop, [-0.75, 0.75], E.io2], [T.crane, [-0.8, 0.8]], [T.wide, [-0.5, 0.9]], [T.drop, [-0.5, 0.9]]]);
    return { open, lx: look[0] + 0.05 * S(t * 1.3), ly: look[1] };
  }
  function sunEye(t) { const e = sunEyeAt(t); U(() => { begin(5100); almond(0, -400, 98, 52, '#d8392b', { slit: 1, open: e.open, lx: e.lx, ly: e.ly, white: C.CREAM, lw: 0.75, iris: 0.92 }); }); }

  // ---------------------------------------------------------------- les trois alliés (i = 0, 1, 2)
  const XS = [236, 96, -44];                                  // d'où ils bondissent
  const HR = [[318, -160], [160, -96], [2, -146]];           // où ils pendent (leurs pieds), sous le soleil noir
  const SW = [84, 62, 76];                                    // l'élan qui leur reste quand les fils les prennent
  const TR = [0.9, 1.1, 1.3], TL = [T.leap, T.leap + 0.08, T.leap + 0.16], TC = [T.catch, T.catch + 0.08, T.catch + 0.16];
  const HS = 0.3, HU = 2.1;                                   // l'échelle de leurs cartes ; leur taille dans la carte
  const HANDP = { rat: [38, -62], toad: [64, -40] };
  const LOW = 0.6;                                             // la durée de la descente dans la carte
  const inCard = i => [HR[i][0], (640 - 800) * HS];            // ses pieds, une fois dans sa carte (repère de la scène)
  function hangAt(i, t, n) {
    const d = Math.max(0, t - TC[i]), sw = SW[i] * Math.exp(-1.2 * d) * Co(3.5 * d), a = M.AT[n].top, dg = t - T.drain[i];
    const up = dg > 0 ? 15 * Math.exp(-dg * 5) * Co(dg * 16) : 0;
    const P = [HR[i][0] + a[0] + sw, HR[i][1] + a[1] - Math.abs(sw) * 0.1 - up];
    return { pl: M.hang(P, a, -0.0046 * sw, 1, false), P };
  }
  function allyAt(i, t, cast) {
    const n = cast.allies[i], arm = M.armed(n), a = M.AT[n].top;
    if (t < TL[i]) {            // battus, à bout de souffle ; ils se ramassent pour un dernier bond
      const k = ss(TR[i], TL[i] - 0.12, t), pant = 0.035 * (1 + S(t * 9 + i * 2));
      const hurt = Object.assign({}, M.pose(n, 'look', t), arm, { lean: -0.14, sq: pant, look: [1, -0.5] }), ready = Object.assign({}, M.pose(n, 'ready', t), arm);
      return { pl: { x: XS[i] - 10 * k, y: 0, u: 1 }, pose: M.mix(hurt, ready, k) };
    }
    if (t < TC[i]) {            // le bond
      const k = seg(t, TL[i], TC[i]), e = hangAt(i, TC[i], n).pl, p = M.arc([XS[i] - 10, 0], [e.x, e.y], k, 64);
      return { pl: { x: p[0], y: p[1], u: 1, rot: e.rot * ss(0.7, 1, k) }, pose: Object.assign({}, M.pose(n, 'fly', t, t * 30), arm), trail: k, thread: sunEdge(p) && lerpP(sunEdge([e.x, e.y - 100]), hangAt(i, TC[i], n).P, E.in2(seg(t, 2.55, TC[i]))) };
    }
    const d = t - TC[i], g = ss(T.drain[i], T.drain[i] + 0.8, t), tl = T.low[i];
    const limp = M.pose(n, 'limp', t), shut = d >= 0.8;
    let po = M.mix(Object.assign({}, M.pose(n, 'fly', t, 0), d < 0.2 ? arm : {}), limp, ss(0.02, 0.42, d));
    po = Object.assign({}, po, { wide: !shut, blink: shut ? 1 : 0, shut: shut, hat: t < T.drain[i] ? 1 : 0, grey: g, mouth: shut ? 0 : 0.9 }); if (d >= 0.2) { delete po.hold; }
    if (t < tl) { const h = hangAt(i, t, n); return { pl: h.pl, pose: po, thread: h.P, hung: d }; }
    if (t < tl + LOW) {         // on le descend dans sa carte
      const k = E.io2(seg(t, tl, tl + LOW)), h = hangAt(i, t, n), ic = inCard(i), u = lerp(1, HU * HS, k), P = [lerp(h.P[0], ic[0] + a[0] * HU * HS, k), lerp(h.P[1], ic[1] + a[1] * HU * HS, k)];
      return { pl: M.hang(P, a, h.pl.rot * (1 - k), u, false), pose: po, thread: P, hung: d };
    }
    // dans sa carte : une image, les yeux fermés
    const da = t - tl - LOW, idle = Object.assign({}, M.pose(n, 'idle', 0.4), { blink: 1, shut: true });
    po = Object.assign({}, M.mix(po, idle, ss(0, 0.3, da)), { hat: 0, grey: 1, blink: 1, shut: true, mouth: 0, sq: 0.16 * damp(da, 22, 9) });
    const ic = inCard(i), P = [ic[0] + a[0] * HU * HS, ic[1] + a[1] * HU * HS], back = E.in2(seg(da, 0.12, 0.5));
    return { inside: true, pose: po, thread: da < 0.5 ? lerpP(P, sunEdge(P), back) : null, da };
  }
  const lerpP = (a, b, k) => [lerp(a[0], b[0], k), lerp(a[1], b[1], k)];
  De.allyAt = allyAt;

  // ce qui tombe : l'arme (au moment où les fils le prennent), le chapeau (quand sa couleur s'en va). Rend sa place et son angle.
  function dropAt(p0, t0, t, dx, rest) {
    const d = t - t0; if (d < 0) return null; const tf = Math.sqrt(Math.max(0.01, -p0[1] - 4) / 760);
    if (d < tf) return { x: p0[0] + dx * d / tf, y: p0[1] + 760 * d * d, rot: d / tf * rest + 5 * d, moving: true };
    const b = M.bounce(clamp((d - tf) / 0.55, 0, 1), 2);
    return { x: p0[0] + dx + 8 * (1 - Math.exp(-(d - tf) * 5)), y: -4 - 26 * b, rot: rest + 5 * tf + 0.5 * b, moving: d - tf < 0.55 };
  }
  const WEAP = { rat: A.knife, toad: A.sword };
  function weaponAt(i, t, cast) { const n = cast.allies[i]; if (!WEAP[n]) return null; const t0 = TC[i] + 0.2, h = hangAt(i, t0, n), p0 = M.local(h.pl, HANDP[n]), q = dropAt(p0, t0, t, 46 - 20 * i, 0); if (!q) return null; const tf = Math.sqrt(Math.max(0.01, -p0[1] - 4) / 760); if (!q.moving || t - t0 >= tf) q.rot = 0.06 + 0.5 * M.bounce(clamp((t - t0 - tf) / 0.55, 0, 1), 2); else q.rot = (t - t0) * 9; return q; }
  function hatAt(i, t, cast) { const n = cast.allies[i], t0 = T.drain[i], h = hangAt(i, t0, n), p0 = [h.P[0], h.P[1]], q = dropAt(p0, t0, t, [-52, 40, -44][i], 0); if (!q) return null; q.y += 4; q.rot = q.moving ? q.rot * 0.5 : 0; return q; }
  const drawWeapon = (n, q) => U(() => at(q.x, q.y, q.rot, 1, WEAP[n]));
  const drawHat = (n, q, grey) => { const c = G.ctx; c.save(); if (grey) c.filter = 'grayscale(1) brightness(1.04)'; M.hat(n, q.x, q.y, 1, q.rot, 0); c.restore(); };

  // ---------------------------------------------------------------- les cartes des trois alliés
  // la carte vide : son cadre et son nom, l'image partie
  const emptyCard = name => CN.still('vide_' + name, 512, 800, x => {
    window.drawCard(A.CLASSE[name], x, 'idle', 0.3, 0, 0);
    U(() => { const a0 = G.amp, s0 = G.step; G.amp = 1.5; G.step = 14; x.save(); x.beginPath(); x.rect(40, 96, 432, 592); x.clip(); x.fillStyle = '#f1e7cf'; x.fillRect(36, 92, 440, 600);
      begin(5000); shape([[30, 604], [150, 596], [300, 606], [490, 594], [490, 700], [30, 700]], '#d9ccae', 4); CN.hatch(70, 640, 440, 648, 16, 22, 0.5, 2); x.restore();
      begin(5004); shape([[40, 96], [472, 96], [472, 688], [40, 688]], null, 4); G.amp = a0; G.step = s0; });
  });
  function cardBack(c) { const im = CN.img && CN.img.carte_dos; if (im) c.drawImage(im, 0, 0, 512, 800); else { c.fillStyle = C.BLUE; c.fillRect(0, 0, 512, 800); } U(() => { begin(5008); CN.withAmp(1.4, () => shape([[10, 10], [502, 10], [502, 790], [10, 790]], null, 9)); }); }
  // où est la carte i : { x, y, rot, sy, sx (1 : de face, -1 : de dos), k (échelle) } ; null avant qu'elle sorte ou une fois ramassée
  function heroCardAt(i, t, hand) {
    const tp = T.cards + 0.375 * i; if (t < tp) return null;
    const st = { x: HR[i][0], y: 0, rot: 0, sy: E.back(seg(t, tp, tp + 0.34)), sx: 1, k: HS };
    const da = t - T.low[i] - LOW; if (da > 0) { st.rot = 0.07 * damp(da, 19, 7); st.sy *= 1 - 0.06 * damp(da, 24, 9); }
    const kf_ = seg(t, T.flip[i], T.flip[i] + 0.36); st.sx = Co(Math.PI * E.io2(kf_)); if (kf_ > 0 && kf_ < 1) st.y = -26 * E.arc(kf_);
    const kt = seg(t, T.take[i], T.take[i] + 0.5);
    if (kt >= 1) return null;
    if (kt > 0) { const e = E.io2(kt), p = M.arc([st.x, -132 * 0], hand, e, 150); st.x = p[0]; st.y = p[1] + lerp(0, 132 * 0.2 * CS / HS, e); st.rot = lerp(0, TAU - 0.3 + 0.32 * i, e); st.k = lerp(HS, 0.2 * CS, e); st.mid = true; }
    return st;
  }
  function heroCard(i, name, t, st, ally) {
    const c = G.ctx; c.save(); c.translate(st.x, st.y); if (st.mid) c.translate(0, -400 * st.k); c.rotate(st.rot); if (st.mid) c.translate(0, 400 * st.k);
    c.scale(st.k * (Math.abs(st.sx) < 0.04 ? 0.04 : Math.abs(st.sx)), st.k * st.sy); c.translate(-256, -800);
    if (st.sx < 0) cardBack(c);
    else {
      c.drawImage(emptyCard(name), 0, 0);
      if (ally && ally.inside) { c.save(); c.beginPath(); c.rect(42, 98, 428, 588); c.clip(); M.draw(name, { x: 256, y: 640, u: HU }, ally.pose); c.restore(); U(() => { begin(5004); CN.withAmp(1.5, () => shape([[40, 96], [472, 96], [472, 688], [40, 688]], null, 4)); }); }
    }
    c.restore();
  }

  // ---------------------------------------------------------------- Melchisédech : dans sa carte, puis dehors
  const tlA = t => t < T.leap ? 0 : t < 4.2 ? lerp(0.3, 0.72, E.io2(seg(t, T.leap, 2.85))) : lerp(0.72, 0.3, E.io2(seg(t, 4.2, 4.9)));
  const DROP = 93;                                            // de combien il descend en quittant sa carte : ses souliers touchent la page
  const SEATX = [690, 878], NEWX = 1065, CHAIRX = 1215, TABX = 945, TW = 335, PICKX = 450, ZT = 420, ZC = 470;
  const figX = t => lerp(lerp(CX, PICKX, E.io2(seg(t, T.out + 0.95, T.out + 1.7))), NEWX, E.io2(seg(t, T.go, T.hop)));
  // la carte restée derrière lui : le cadre, le ciel, le sol
  const shell = () => CN.still('coquille', 512, 800, x => { U(() => { const a0 = G.amp, s0 = G.step; G.amp = 1.5; G.step = 14; x.fillStyle = C.CREAM; x.fillRect(0, 0, 512, 800); x.fillStyle = '#f1e7cf'; x.fillRect(40, 96, 432, 592);
    x.save(); x.beginPath(); x.rect(40, 96, 432, 592); x.clip(); begin(370); shape([[30, 652], [150, 646], [300, 654], [490, 644], [490, 700], [30, 700]], C.YELLOW, 4); x.restore(); Fu.frame('MELCHISEDECH'); G.amp = a0; G.step = s0; }); });
  // l'éventail des cartes ramassées, dans sa main (repère de sa carte)
  function fan(flip, nb, grey) { const c = G.ctx, hx = flip ? 378 : 134; for (let j = 0; j < nb; j++) { c.save(); c.translate(hx, 512); c.rotate((j - 1) * 0.32 + (flip ? 0.12 : -0.12)); c.scale(0.2, 0.2); c.translate(-256, -800); cardBack(c); c.restore(); } }
  const handPt = (x, drop, flip) => [x + ((flip ? 378 : 134) - 256) * CS, drop + (512 - 800) * CS];
  // dessine le personnage (sans sa carte) : x, drop = ses souliers au-dessus de la page (0 : comme dans la carte ; DROP : posé), o.sx : il se retourne
  function figure(n, x, drop, flip, P, o) {
    const c = G.ctx; o = o || {};
    U(() => { const a0 = G.amp, s0 = G.step; G.amp = 1.5; G.step = 14; c.save(); c.translate(x, drop); if (o.sx !== undefined) c.scale(o.sx, 1); c.translate(-256 * CS, -800 * CS); c.scale(CS, CS);
      Fu.figure(n, P, Object.assign({ noGround: true, noMinis: true, flip: flip }, o)); if (o.cards) fan(flip, o.cards); c.restore(); G.amp = a0; G.step = s0; });
  }
  // où il en est : { x, drop, flip, P, o, seated }
  function melchAt(t, cast) {
    const o = { lookX: -0.55, lookY: 0.25 }; let x = figX(t), drop = 0, flip = true, P = Fu.poseAt(tlA(t), t), seated = false;
    if (t >= T.out) {
      drop = DROP * E.io2(seg(t, T.out + 0.25, T.out + 0.95)) - 7 * E.arc(seg(t, T.out + 0.95, T.out + 1.3));
      o.cards = T.take.filter(tt => t >= tt + 0.5).length;
      o.lookX = t < T.take[0] ? -0.5 : t < T.turn ? -0.9 : 0.7; o.lookY = t < T.take[0] ? 0.4 : 0.6; o.look = t >= T.take[0] && t < T.turn ? [0.4, 0.9] : undefined;
      // il se retourne vers la table
      const kt = seg(t, T.turn, T.turn + 0.36); if (kt > 0) { o.sx = Math.abs(Co(Math.PI * kt)) < 0.06 ? 0.06 : Math.abs(Co(Math.PI * kt)); flip = kt < 0.5; }
      P = Fu.idle(t);
    }
    if (t >= T.go) {
      const mv = E.arc(seg(t, T.go, T.hop)); drop = DROP - 16 * Math.min(1, mv * 4) - 5 * S(t * 4.2) * Math.min(1, mv * 4); o.lookX = 0.8; o.lookY = 0.3;
      if (t >= TGIVE) o.cards = [0, 1, 2].filter(j => giveK(j, t) <= 0).length;
      if (t >= T.hop) { const k = seg(t, T.hop, T.sit), up = E.arc(k); drop = DROP - 150 * Math.sin(Math.PI * Math.pow(k, 0.85)) ; seated = k > 0.5; if (k >= 1) drop = DROP + 5 * damp(t - T.sit, 14, 7); }
    }
    if (t >= T.sit) {
      seated = true; o.cards = 0; o.lookX = 0.9; o.lookY = 0.55;
      // il tend le bras vers le pain, la bouche ouverte ; les fils se tendent : il se fige
      const reach = E.io2(seg(t, T.reach, T.reach + 0.55)), tg = t - T.tug, fr = Math.min(t, T.tug);
      P = { an: reach * (1 + (tg > 0 ? 0.16 * damp(tg, 26, 7) : 0)), st: 0, act: 0, hop: 0, t: tg > 0 ? T.tug + 0.35 * (1 - Math.exp(-tg * 3)) : t };
      o.mouth = 0.85 * reach * (tg > 0 ? 1 - ss(0.5, 1.0, tg) : 1);
      if (tg > 0) { P.spin = 0; o.wheels = 1 - ss(0.5, 1.1, tg); if (tg > 0.06 && tg < 0.85) o.headPose = { slit: 0, wide: true, look: [0.6 - 1.4 * ss(0.3, 0.6, tg), -0.2] }; o.blink = tg < 0.85 ? 0 : 1; o.grey = ss(0.55, 1.5, tg); o.eyeOpen = 1; o.lookX = 0; o.lookY = -0.6; o.crownDy = -9 * damp(tg, 24, 6); }
    } else if (t >= T.out && t < T.go) { drop += -4 + 4 * Co((t - T.out - 1.3) * 2.6) * (t > T.out + 1.3 ? 1 : 0) - (t > T.out + 1.3 ? 4 : 0); }
    return { x, drop, flip, P, o, seated };
  }
  De.melchAt = melchAt;
  const TGIVE = 22.85, giveK = (j, t) => seg(t, TGIVE + 0.14 * j, TGIVE + 0.5 + 0.14 * j);

  // ---------------------------------------------------------------- la scène de face (0 – 24 s) : tout ce qui joue sur le plan de l'action
  function trail(pl, k) { const c = G.ctx; U(() => { c.save(); c.globalAlpha *= 0.75 * E.arc(clamp(k, 0, 1)); begin(5020); for (let i = 0; i < 4; i++) { const yy = pl.y - 30 - i * 26, l = 70 + 50 * hash(i, 3, 2); line([[pl.x - 46, yy], [pl.x - 46 - l, yy + 14]], 3.5, INK, 0.5); } c.restore(); }); }
  function stage(c, t, cast) {
    const n = cast.poss, m = melchAt(t, cast);
    // ---- la carte de Melchisédech (jusqu'à ce qu'il en sorte)
    if (t < T.out) {
      const jolt = 0.02 * damp(t - T.catch, 20, 6);
      c.save(); c.translate(CX, 0); c.rotate(jolt); c.translate(-256 * CS, -800 * CS); c.scale(CS, CS);
      Fu.card(n, m.P, { lookX: m.o.lookX, lookY: m.o.lookY, noMinis: true, eyeOpen: t > T.leap && t < 6 ? 1 : undefined }); c.restore();
    }
    // ---- les cartes des alliés, derrière eux
    const al = [0, 1, 2].map(i => allyAt(i, t, cast)), hp = handPt(m.x, m.drop, m.flip);
    const cards = [0, 1, 2].map(i => heroCardAt(i, t, [hp[0] + (i - 1) * 14, hp[1] - 6]));
    [2, 1, 0].forEach(i => { if (cards[i] && !cards[i].mid) heroCard(i, cast.allies[i], t, cards[i], al[i]); });
    // ---- les fils, puis les alliés
    [2, 1, 0].forEach(i => { const a = al[i]; if (a.thread) { Vi.thread(sunEdge(a.thread), a.thread, 0, 2.4, i); } });
    [2, 1, 0].forEach(i => { const a = al[i]; if (a.inside) return; if (a.trail !== undefined) trail(a.pl, a.trail); M.draw(cast.allies[i], a.pl, a.pose); });
    // ---- ce qui tombe (tant que ça bouge : après, la page le garde)
    [0, 1, 2].forEach(i => { const w = weaponAt(i, t, cast); if (w && w.moving) drawWeapon(cast.allies[i], w); const h = hatAt(i, t, cast); if (h && h.moving) drawHat(cast.allies[i], h, false); });
    // ---- les éclats : les fils qui claquent, les cartes qui sortent, se referment, se retournent
    U(() => {
      TC.forEach((tc, i) => { const d = t - tc; if (d >= 0 && d < 0.18) { const p = hangAt(i, tc, cast.allies[i]).P; begin(5030 + i); c.save(); c.globalAlpha *= 1 - d / 0.18; CN.bang(p[0], p[1] - 6, 26 + 120 * d, '#fbf6ea', 8, i, 3); c.restore(); } });
      T.low.forEach((tl, i) => { const d = t - tl - LOW; if (d >= 0 && d < 0.3) { const k = d / 0.3, x = HR[i][0], y = -132; c.save(); c.globalAlpha *= 1 - k * k; begin(5040 + i); for (let j = 0; j < 10; j++) { const a = j / 10 * TAU + i, r0 = 104 * (0.9 + 0.5 * E.out3(k)), r1 = r0 + 40 * (1 - k); line([[x + Co(a) * r0 * 0.75, y + S(a) * r0 * 1.2], [x + Co(a) * r1 * 0.75, y + S(a) * r1 * 1.2]], 4.5, INK, 0.5); } c.restore(); } });
      [0, 1, 2].forEach(i => { const d = t - T.cards - 0.375 * i; if (d > 0 && d < 0.45) { begin(5050 + i); CN.puff(HR[i][0] - 70, -6, 34, d / 0.45, '#f3ead3', 3 + i); CN.puff(HR[i][0] + 72, -6, 36, d / 0.45, '#f3ead3', 6 + i); } });
    });
    // ---- sa carte vide rentre dans la page, comme elle en était sortie
    if (t >= T.out && t < T.out + 0.75) { const k = E.in2(seg(t, T.out + 0.2, T.out + 0.75)); c.save(); c.translate(CX, 0); c.beginPath(); c.rect(-400, -900, 800, 900); c.clip(); c.drawImage(shell(), -256 * CS, -800 * CS * (1 - k), 512 * CS, 800 * CS); c.restore(); }
    // ---- Melchisédech sorti de sa carte (tant qu'il n'est pas assis : ensuite il est une découpe de la page)
    if (t >= T.out && !m.seated) figure(n, m.x, m.drop, m.flip, m.P, m.o);
    [2, 1, 0].forEach(i => { if (cards[i] && cards[i].mid) heroCard(i, cast.allies[i], t, cards[i], al[i]); });
    // ---- les trois cartes montent dans l'œil du soleil noir
    if (t >= TGIVE && t < TGIVE + 0.8) [0, 1, 2].forEach(j => { const k = giveK(j, t); if (k <= 0 || k >= 1) return; const e = E.in2(k), sn = SUNP(), p = M.arc(hp, [sn[0] - 8, sn[1] + 60], e, 170), sc = lerp(0.2 * CS, 0.07, e);
      c.save(); c.globalAlpha *= 1 - ss(0.8, 1, k); c.translate(p[0], p[1]); c.rotate((j - 1) * 0.32 * (1 - e) + 5 * e); c.scale(sc, sc); c.translate(-256, -400); cardBack(c); c.restore(); });
    if (t >= T.out && t < T.out + 1.6) U(() => { const d = t - T.out - 0.75; if (d > 0 && d < 0.5) { begin(5060); CN.puff(CX - 90, -6, 44, d / 0.5, '#f3ead3', 11); CN.puff(CX + 96, -6, 48, d / 0.5, '#f3ead3', 12); } });
  }

  // ---------------------------------------------------------------- la table, les anciens prêtres, la chaise haute : des découpes de la page de droite
  function tableDraw(t) {
    U(() => { const c = G.ctx, a0 = G.amp; G.amp = 1.4; begin(5200);
      [-280, -95, 95, 280].forEach(x => shape([[x - 9, -44], [x + 9, -44], [x + 17, 0], [x - 17, 0]], '#3a3642', 3.5));
      const pts = [[-TW + 8, -98], [TW - 8, -98], [TW - 8, -46]]; for (let i = 16; i >= 0; i--) pts.push([-TW + 8 + i * (TW - 8) / 8, -46 + (i % 2 ? 15 : 0)]);
      shape(pts, '#fbf6ea', 4.5); line([[-TW + 12, -80], [TW - 12, -80]], 3.2, C.RED, 0.8); line([[-TW + 12, -71], [TW - 12, -71]], 1.6, C.RED, 0.6);
      shape([[-TW, -108], [TW, -108], [TW, -96], [-TW, -96]], '#e9dfc6', 4);
      // le couvert de chacun : une assiette vide, un gobelet
      begin(5220); SEATX.concat([NEWX]).forEach((sx, j) => { const x = sx - TABX; blob(x - 6, -111, 34, 5, '#fbf6ea', 3, 14); shape([[x + 44, -108], [x + 40, -134], [x + 60, -134], [x + 56, -108]], C.YELLOW, 3); });
      // le pain : il attend devant la chaise haute, puis glisse devant le nouveau venu ; le couteau est resté planté dedans
      const kb = E.io2(seg(t, T.bread, T.bread + 0.7)), bx = lerp(CHAIRX - TABX - 40, NEWX - TABX + 62, kb), j = 3 * damp(t - T.bread - 0.7, 22, 9);
      begin(5240); blob(bx, -110, 50, 4.5, '#e9dfc6', 3, 14); c.save(); c.translate(bx, -112); c.rotate(0.012 * j); blob(0, -17, 40, 18, '#d8a65c', 4, 22); [-18, 0, 18].forEach(d => line([[d - 6, -28], [d + 5, -11]], 2.4, '#8a5a2b', 0.4));
      shape([[10, -30], [15, -66], [20, -66], [18, -30]], '#fbf6ea', 2.6); line([[17, -66], [17, -84]], 5, INK, 0.3); c.restore();
      G.amp = a0; });
  }
  // un ancien prêtre : une découpe grise (il n'a plus ni couleur ni regard) sur sa chaise ; seul son œil rouge vit encore
  function chairBack() { begin(5300); shape([[176, 640], [172, 318], [196, 296], [316, 296], [340, 318], [336, 640]], '#4a4652', 6); line([[200, 330], [312, 330]], 3, '#6b6475', 0.8); blob(184, 300, 8, 8, '#8d2f25', 3, 12); blob(328, 300, 8, 8, '#8d2f25', 3, 12); }
  const tab = () => { begin(5310); shape([[196, 652], [206, 636], [306, 636], [316, 652]], '#e9dfc6', 4); };
  const predStill = an => { const col = CN.still('ancien_' + an, 512, 800, x => U(() => { const a0 = G.amp, s0 = G.step; G.amp = 1.5; G.step = 14; chairBack(); tab(); Fu.figure(an, Fu.idle(0.3), { noGround: true, noMinis: true, noWheels: true, sun: 0, flip: false, blink: 1, noEye: true, mouth: 0 }); G.amp = a0; G.step = s0; }));
    return CN.still('ancien_gris_' + an, 512, 800, x => { x.filter = 'grayscale(1) brightness(1.03) contrast(0.94)'; x.drawImage(col, 0, 0); x.filter = 'none'; }); };
  function predDraw(j, t, cast) {
    const c = G.ctx, an = cast.preds[j], fx = t < T.sit ? figX(t) : NEWX, dx = fx - SEATX[j], near = clamp(1 - Math.abs(dx) / 520, 0, 1);
    // son œil s'ouvre quand le nouveau approche, et le suit ; la découpe penche vers lui quand il passe, et sursaute quand les fils se tendent
    let open = t < T.go ? 0 : clamp((t - T.go - 0.25 * j) / 0.3, 0, 1); if (t > T.tug + 0.6) open *= 1 - 0.9 * E.arc(seg(t, T.tug + 0.6 + 0.2 * j, T.tug + 1.0 + 0.2 * j));
    const tj = t - T.tug - 0.05 - 0.04 * j, lean = t < T.close ? 0.075 * clamp(dx / 240, -1, 1) * near * near * open * (1 - ss(T.sit, T.tug, t) * 0.6) * (tj > 0 ? Math.exp(-tj * 9) : 1) : 0;
    c.rotate(lean); if (tj > 0 && t < T.close) c.translate(0, -7 * damp(tj, 26, 7));
    c.drawImage(predStill(an), -256 * CS, -800 * CS + DROP, 512 * CS, 800 * CS);
    U(() => { const a0 = G.amp, s0 = G.step; G.amp = 1.5; G.step = 14; c.save(); c.translate(-256 * CS, -800 * CS + DROP); c.scale(CS, CS); Fu.figure(an, Fu.idle(0.3), { only: 'eye', flip: false, eyeOpen: open, lookX: clamp(dx / 260, -1, 1), lookY: 0.5 }); c.restore(); G.amp = a0; G.step = s0; });
  }
  const cardboard = (w, h) => () => U(() => { begin(5320); shape([[-w / 2, 0], [-w / 2, -h * 0.8], [-w * 0.3, -h], [w * 0.3, -h], [w / 2, -h * 0.8], [w / 2, 0]], '#d8ccae', 5); shape([[-w * 0.42, -18], [-w * 0.34, -6], [w * 0.42, -h * 0.74], [w * 0.34, -h * 0.86]], '#efe6cd', 3); });
  // l'angle d'une découpe qui sort de la page (elle était couchée sur le dos), puis qui s'y recouche quand le livre se ferme
  const rise = (t, t0) => -HALF * (1 - E.back(seg(t, t0, t0 + 0.42)));
  const fold = (th, x) => -D.flop((th / DEG - 5 - 15 * x / 1500) / 7);
  const tipOf = (t, t0, th, x) => t < T.close ? (t < t0 ? -HALF : rise(t, t0)) : fold(th, x);
  // le nouveau venu une fois assis : une découpe lui aussi (elle prend le gris quand les fils se tendent)
  function newcomer(c, t, cast, m) {
    const g = m.o.grey || 0;
    if (g < 0.004) { U(() => { const a0 = G.amp, s0 = G.step; G.amp = 1.5; G.step = 14; c.save(); c.translate(-256 * CS, -800 * CS + DROP); c.scale(CS, CS); chairBack(); c.restore(); G.amp = a0; G.step = s0; }); figure(cast.poss, 0, m.drop, m.flip, m.P, m.o); return; }
    const K = 1.4, cv = CN.layer(x => { x.scale(K / CS, K / CS); x.translate(256 * CS, 800 * CS + 40); const o = G.ctx; G.ctx = x; U(() => { const a0 = G.amp, s0 = G.step; G.amp = 1.5; G.step = 14; x.save(); x.translate(-256 * CS, -800 * CS + DROP); x.scale(CS, CS); chairBack(); if (g > 0.6) tab(); x.restore(); G.amp = a0; G.step = s0; }); figure(cast.poss, 0, m.drop, m.flip, m.P, m.o); G.ctx = o; }, Math.ceil(512 * K), Math.ceil((800 + 40 / CS) * K));
    c.save(); c.filter = 'grayscale(' + g.toFixed(3) + ') brightness(' + (1 + 0.03 * g).toFixed(3) + ')'; c.drawImage(cv, -256 * CS, -800 * CS - 40, 512 * CS, 800 * CS + 40 / CS * CS); c.restore(); CN.release(cv);
    // son œil, lui, reste rouge
    figure(cast.poss, 0, m.drop, m.flip, m.P, Object.assign({}, m.o, { only: 'eye' }));
  }
  function tableSprites(sp, t, th, cast, m) {
    if (t < T.table) return;
    sp.push({ where: 'R', x: TABX, z: ZT, h: 130, o: 3, tip: tipOf(t, T.table, th, TABX), draw: () => tableDraw(t), back: cardboard(2 * TW, 108) });
    cast.preds.forEach((an, j) => sp.push({ where: 'R', x: SEATX[j], z: ZC, h: 330, o: j, tip: tipOf(t, T.table + 0.375 * (j + 1), th, SEATX[j]), draw: () => predDraw(j, t, cast), back: cardboard(170, 330) }));
    sp.push({ where: 'R', x: CHAIRX, z: ZC, h: 310, o: 5, tip: tipOf(t, T.table + 1.125, th, CHAIRX), draw: () => U(() => { const c = G.ctx, a0 = G.amp, s0 = G.step; G.amp = 1.5; G.step = 14; c.save(); c.translate(-256 * CS, -800 * CS + DROP); c.scale(CS, CS); Fu.chair(); c.restore(); G.amp = a0; G.step = s0; }), back: cardboard(150, 300) });
    if (m.seated) sp.push({ where: 'R', x: NEWX, z: ZC, h: 330, o: 4, tip: t < T.close ? 0 : fold(th, NEWX), draw: () => newcomer(G.ctx, t, cast, m), back: cardboard(170, 330) });
  }
  // les fils du soleil noir aux prêtres : ils se tendent d'un coup quand le nouveau veut prendre le pain ; ils retombent avant que le livre se ferme
  function threads(c, t, cast) {
    const d = t - T.tug; if (d < 0 || t > T.drop + 0.9) return; const off = [V.kx * (ZC - ZS), -V.ky * (ZC - ZS)], fall = t - T.drop;
    SEATX.concat([NEWX]).forEach((x, j) => {
      const tj = d - (j === SEATX.length ? 0 : 0.05 + 0.04 * j); if (tj < 0) return; const k = clamp(tj / 0.1, 0, 1), p = [x + 4 + off[0], -(800 - 150) * CS + DROP + off[1]], s = sunEdge(p, 110);
      if (fall > 0) { const kk = clamp(fall / 0.8, 0, 1); c.save(); c.globalAlpha *= 1 - kk; Vi.thread(lerpP(s, p, 0.15 * kk), [p[0], p[1] + 30 * kk], 160 * kk, 2.6, 10 + j); c.restore(); return; }
      Vi.thread(s, lerpP(s, p, k), 12 * damp(tj, 30, 5), 2.6, 10 + j);
    });
  }
  // ce qui est resté par terre : les chapeaux, les armes, la carte de Melchisédech couchée sur le dos
  function litter(sp, t, th, cast) {
    const put = (x, h, draw) => { if (x >= 0) sp.push({ where: 'R', x: x, z: ZS, h: h, o: 2, tip: D.debrisTip(th), draw: draw }); else sp.push({ where: 'L', x: -x, z: ZS, h: h, o: 2, tip: -D.tips(th).tuft(-x, h), draw: draw }); };
    [0, 1, 2].forEach(i => {
      const n = cast.allies[i], w = weaponAt(i, t, cast), h = hatAt(i, t, cast);
      if (w && !w.moving) put(w.x, 20, () => drawWeapon(n, { x: 0, y: w.y, rot: w.rot }));
      if (h && !h.moving) put(h.x, 40, () => drawHat(n, { x: 0, y: h.y, rot: 0 }, t > T.drain[i] + 1.2));
    });
  }

  // ---------------------------------------------------------------- les plans
  const thAt = t => kf(t, [[T.close, 0], [38.0, 25, E.in2], [39.2, 58, E.lin], [40.6, 110, E.lin], [41.8, 146, E.lin], [42.35, 163, E.lin], [T.slam, 180, E.in2]]) * DEG;
  De.thAt = thAt;
  const LZ = Math.log;
  function camAt(t) {
    const fx = figX(t), follow = ss(T.go + 0.1, T.go + 1.7, t);
    let zl = kf(t, [[0, LZ(1.42)], [T.leap, LZ(1.5)], [T.catch, LZ(1.62), E.out3], [5, LZ(1.5)], [T.out, LZ(1.5)], [16.2, LZ(1.62)], [T.table, LZ(1.55)], [19.3, LZ(1.26), E.io2], [T.go, LZ(1.26)], [21.6, LZ(1.42), E.io2], [T.hop, LZ(1.42)], [24.6, LZ(1.5), E.io2], [T.tug, LZ(1.5)], [T.tug + 0.3, LZ(1.62), E.out3], [T.crane, LZ(1.64)]]);
    const xmax = 1486 - 960 / Math.exp(zl);                  // le bord droit du livre reste hors du cadre
    let x = kf(t, [[0, 285], [T.leap, 300], [T.catch, 320, E.out3], [5, 262, E.io2], [T.cards, 250], [T.out, 262], [16.2, 400, E.io2], [T.table, 430], [19.3, 720, E.io2], [T.go, 720]]);
    if (t > T.go) x = lerp(720, Math.min(fx + 40, xmax), follow); x = Math.min(x, xmax);
    let y = kf(t, [[0, 250], [T.table, 250], [19.3, 224, E.io2], [T.go, 224], [21.6, 250, E.io2], [T.sit, 258], [T.tug, 276, E.io2], [T.crane, 278]]);
    let z = ZS;
    // la caméra s'élève
    const kc = E.io3(seg(t, T.crane, T.crane + 3.4)), k2 = E.io2(seg(t, T.crane + 2.6, T.close + 0.6));
    x = lerp(lerp(x, 520, kc), -60, k2); y = lerp(lerp(y, 150, kc), 100, k2); z = lerp(lerp(z, 470, kc), 500, k2); zl = lerp(lerp(zl, LZ(0.86), kc), LZ(0.52), k2);
    // le livre se ferme : on vient sur la moitié qui reste
    const ke = E.io2(seg(t, 38.4, T.slam)); x = lerp(x, -770, ke); zl = lerp(zl, LZ(0.56), ke);
    // la couverture
    const kv = E.io3(seg(t, T.cover, T.cover + 2.6)), kp = E.out2(seg(t, T.cover + 2.6, T.end));
    x = lerp(x, -762, kv); y = lerp(y, TH + COV, kv); z = lerp(z, 574, kv); zl = lerp(zl, LZ(0.98), kv) + LZ(1.2 / 0.98) * kp;
    return { x, y, z, zoom: Math.exp(zl), kc, kv, sy: 30 * kv * (1 - 0.7 * kp) };
  }
  De.camAt = camAt;
  // l'œil de la couverture : ouvert quand le livre claque ; il cherche, puis nous regarde
  function coverEyeAt(t) {
    let open = 1; [46.5, T.blink].forEach((tb, i) => { open *= 1 - 0.96 * E.arc(seg(t, tb, tb + (i ? 0.9 : 0.3))); });
    const look = kf(t, [[T.slam, [0.2, 0.5]], [44.0, [-0.9, 0.3], E.io2], [T.cover, [-0.9, 0.3]], [46.4, [0.85, -0.5], E.io2], [47.6, [0.85, -0.5]], [48.3, [-0.7, -0.75], E.io2], [49.6, [-0.7, -0.75]], [50.1, [0, 0], E.out3]]);
    return { open, lx: look[0], ly: look[1] };
  }
  const claspAt = t => t < T.clasp ? -0.5 + 0.3 * Math.exp(-(t - T.slam) * 2.2) * Co((t - T.slam) * 14) : HALF * (1 - Math.exp(-(t - T.clasp) * 26) * Co((t - T.clasp) * 30)) * clamp((t - T.clasp) / 0.05, 0, 1) + (-0.5) * (1 - clamp((t - T.clasp) / 0.05, 0, 1));

  function draw(c, t, cast) {
    NOW = t; const cam = camAt(t), kc = cam.kc, kv = cam.kv, th = thAt(t), closed = t >= T.slam, ds = t - T.slam;
    V.kx = lerp(-0.3 * kc, -0.1, kv); V.ky = lerp(0.45 * kc, 0.78, kv);
    G.amp = lerp(lerp(1.3, 2.0, kc), 1.5, kv); G.step = lerp(lerp(11, 16, kc), 13, kv); G.lwk = lerp(lerp(0.86, 1.36, kc), 0.95, kv);
    // les secousses
    let sh = [0, 0]; const add = q => { sh = [sh[0] + q[0], sh[1] + q[1]]; };
    TC.forEach(tt => add(CN.shake(t - tt, 7, 0.22))); T.low.forEach(tt => add(CN.shake(t - tt - LOW, 6, 0.2))); add(CN.shake(t - T.out - 0.5, 7, 0.25)); add(CN.shake(t - T.table, 6, 0.25)); add(CN.shake(t - T.tug, 9, 0.3)); add(CN.shake(ds, 30, 1.0)); add(CN.shake(t - T.clasp, 7, 0.25));
    const rum = 0.5 * ss(T.close, 38.2, t) * (1 - ss(T.slam - 0.2, T.slam, t)); if (rum > 0) add([rum * 4 * S(t * 53), rum * 5 * S(t * 67)]);
    cam.sx = sh[0]; cam.sy = (cam.sy || 0) + sh[1];
    Bk.land(c, cam, {});
    if (!closed) {
      const m = melchAt(t, cast), fall = [0, 1, 2, 3].map(i => Math.pow(clamp((t - T.table - 0.1 * i) / 0.45, 0, 1), 1.7));
      const sp = D.scenery({ th, t, door: 0, wipe: null, ecl: 1, jour: 0, night: 1, fall });
      sp.forEach(s => { if (s.where === 'R' && s.x === 150 && s.z === 860) { const d0 = s.draw, up = sunUp(t); s.x = sunX(t);
        s.draw = (a, b) => { const g = G.ctx; if (up > 0.5) U(() => { begin(5090); shape([[-9, 6], [9, 6], [9, -up - 40], [-9, -up - 40]], '#e9dfc6', 3.5); }); g.save(); g.translate(0, -up); d0(a, b); sunEye(t); g.restore(); }; } });
      sp.forEach(s => { if (s.where === 'L' && s.x === 1040 && s.z === 640 && t >= 33.75) s.draw = () => D.hotel(false, 0); });
      litter(sp, t, th, cast); tableSprites(sp, t, th, cast, m);
      if (t < T.close) sp.push({ where: 'W', x: 0, y: 0, z: ZS, o: 5, draw: () => { if (t < T.sit + 0.05) stage(c, t, cast); threads(c, t, cast); } });
      Bk.draw(c, cam, { th, sprites: sp, behind: () => Bk.tufts(cam, {}) });
    } else {
      const e = coverEyeAt(t);
      Bk.draw(c, cam, { th: Math.PI, eye: e.open, lx: e.lx, ly: e.ly, sprites: [], behind: () => Bk.tufts(cam, { open: false }), front: () => { Vi.clasp(claspAt(t)); Vi.slamFx(c, ds, false); } });
      // la dernière couleur s'en va : il ne reste que le rouge de l'œil
      const g = ss(T.grey, T.grey + 3.0, t);
      if (g > 0.003) { const cv = CN.layer(x => { x.drawImage(c.canvas, 0, 0); }); c.save(); c.setTransform(1, 0, 0, 1, 0, 0); c.filter = 'grayscale(' + g.toFixed(3) + ')'; c.drawImage(cv, 0, 0); c.filter = 'none'; c.restore(); CN.release(cv);
        const o = G.ctx; G.ctx = c; Bk.camera(c, cam, () => CN.plane([-(PW + RIM), TH + COV, PD + RIM], [1, 0, 0], [0, 0, -1], () => U(() => Bk.coverEye(e.open, e.lx, e.ly)))); G.ctx = o; }
    }
    // ---- éclairs, grain, bandes, fondus
    TC.forEach(tt => CN.flash(c, '#fbf6ea', t >= tt ? 0.16 * (1 - seg(t, tt, tt + 0.1)) : 0));
    CN.flash(c, '#fbf6ea', t >= T.tug ? 0.2 * (1 - seg(t, T.tug, T.tug + 0.14)) : 0);
    if (ds >= 0) CN.flash(c, '#fbf6ea', 0.8 * (1 - E.out2(clamp(ds / 0.3, 0, 1))));
    CN.finish(c, { vignette: 0.16 + 0.3 * ss(T.grey, T.grey + 3, t) });
    CN.bars(c, 1 - E.io2(seg(t, T.crane, T.crane + 1.8)), 92);
    CN.flash(c, '#0c0b10', Math.max(1 - E.out2(seg(t, 0, 0.6)), E.io2(seg(t, T.end - 0.9, T.end))));
  }

  window.FILMS = window.FILMS || {};
  window.FILMS.defaite = { dur: DUR, fps: 24, draw(c, t, opt) { G.ctx = c; G.amp = 2; G.step = 17; G.lwk = 1; draw(c, t, castOf(opt)); } };
})();
