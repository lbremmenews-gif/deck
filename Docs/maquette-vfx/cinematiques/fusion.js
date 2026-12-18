// Melchisédech, et Melchisédech fusionné avec le possédé (une carte par animal).
// Dessiné dans le repère d'une carte du jeu (512 × 800), aux mêmes cotes que la carte « melchisedech » de cards.js :
// à k = 0 ce sont les habits vides sur la chaise haute (la carte d'origine) ; à k = 1 l'animal possédé les a enfilés.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, A = CN.A, INK = C.INK, RED = C.RED, YELLOW = C.YELLOW, CREAM = C.CREAM, BLUE = C.BLUE;
  const { shape, blob, line, limb, dot, tri, at, ell, almond, rays, ring, begin, clamp, lerp, E, TAU, mixc, hash } = CN;
  const Fu = CN.Fu = {}, SKY = '#f1e7cf', D = (() => { const P = {}; for (const k in A.BASE) P[k] = mixc(A.BASE[k], A.DEMON[k], 0.2); return P; })(), L2 = (a, b, k) => [lerp(a[0], b[0], k), lerp(a[1], b[1], k)];
  const ss = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  // la pose d'une attaque, comme cards.js (le coup tombe à 0,9 s) ; au repos tout est nul
  Fu.poseAt = function (tl, t) { const hit = ss(0.80, 0.92, tl); return { an: ss(0.30, 0.72, tl) * (1 - ss(0.78, 0.90, tl)), st: hit * (1 - ss(1.5, 2.3, tl)), act: hit * (1 - ss(2.9, 3.6, tl)), hop: tl > 0.92 ? Math.exp(-(tl - 0.92) * 4.5) : hit, t: t === undefined ? tl : t }; };
  Fu.idle = t => ({ an: 0, st: 0, act: 0, hop: 0, t: t || 0 });
  // G.loop (mis par « node rendu.js flip » pour les planches du jeu) : tout ce qui bouge revient pile à sa place au bout d'une seconde,
  // la boucle de repos de 12 images se referme sans saut. Les films gardent leur rythme d'avant.
  const blinkAt = (P, i) => { const ph = (P.t * (G.loop ? 1 : 0.5) + (i * 0.618) % 1) % 1; return ph > 0.9 ? 0 : 1; };
  // un œil d'une roue qui tourne se ferme en passant devant le repère a0 (au rang de l'œil, la boucle ne se refermerait pas)
  const ringOpen = (a, a0) => { const d = ((a - a0) % TAU + TAU) % TAU; return Math.min(d, TAU - d) < 0.07 ? 0 : 1; };
  const KIND = { owl: 0, rat: 1, toad: 2, snake: 3 };

  function mini(kind, x, y, fill) { CN.withAmp(G.amp * 0.55, () => {
    if (kind === 0) shape([[x - 13, y], [x - 15, y - 34], [x - 13, y - 48], [x - 5, y - 39], [x + 5, y - 39], [x + 13, y - 48], [x + 15, y - 34], [x + 13, y]], fill, 3.5);
    if (kind === 1) { limb([[x - 12, y - 6], [x - 30, y - 2], [x - 34, y - 16]], 3, fill, 3); shape([[x - 12, y], [x - 14, y - 24], [x - 4, y - 38], [x + 12, y - 34], [x + 24, y - 25], [x + 10, y - 19], [x + 12, y]], fill, 3.5); blob(x - 6, y - 40, 7, 7, fill, 3.5, 12); }
    if (kind === 2) { blob(x - 10, y - 27, 7, 7, fill, 3.5, 12); blob(x + 10, y - 27, 7, 7, fill, 3.5, 12); blob(x, y - 13, 23, 14, fill, 3.5, 18); }
    if (kind === 3) limb([[x - 16, y - 5], [x + 9, y - 6], [x + 10, y - 19], [x - 8, y - 22], [x - 6, y - 37], [x + 12, y - 39]], 7, fill, 3.5);
  }); }
  function wheel(cx, cy, dir, P, open, sd) {
    const rot = dir * (P.t * (TAU / 8) + (P.spin === undefined ? P.act * 2.4 : P.spin));       // 45° par seconde : la boucle de repos d'une seconde se referme
    // en boucle : le tremblé d'un œil ou d'un rayon suit sa place (crans entiers déjà tournés), les rayons ont tous la même épaisseur
    const nT = G.loop ? Math.floor(P.t || 0) * dir : 0;
    begin(sd); ring(cx, cy, 96, 62, YELLOW, 6);
    for (let i = 0; i < 8; i++) { const a = rot + i * TAU / 8; begin(sd + 1 + ((i + nT) % 8 + 8) % 8); almond(cx + Math.cos(a) * 79, cy + Math.sin(a) * 79, 13, 8, RED, { rot: a + Math.PI / 2, open: open === undefined ? (P.act > 0.3 ? 1 : G.loop ? ringOpen(a, Math.PI / 2 + (dir > 0 ? 0 : 0.4)) : blinkAt(P, i + (dir > 0 ? 0 : 8))) : open, lw: 0.9 }); }
    begin(sd + 10);
    for (let e = 0; e < 8; e++) { const i = ((e - nT) % 8 + 8) % 8, a = rot + i * TAU / 8 + 0.4; line([[cx + Math.cos(a) * 20, cy + Math.sin(a) * 20], [cx + Math.cos(a) * 60, cy + Math.sin(a) * 60]], G.loop ? 3 : (i % 2 ? 2 : 4), INK, 1); }
    blob(cx, cy, 20, 20, RED, 5);
  }
  Fu.wheel = wheel;
  // la chaise haute de l'enfant
  Fu.chair = function () {
    begin(380);
    shape([[198, 474], [194, 214], [214, 176], [256, 164], [298, 176], [318, 214], [314, 474]], INK, 6);
    line([[214, 222], [256, 204], [298, 222], [298, 440], [214, 440], [214, 222]], 2.5, '#6b6475', 1);
    [[204, 470, 164, 652], [308, 470, 348, 652]].forEach(l => shape([[l[0] - 9, l[1]], [l[0] + 9, l[1]], [l[2] + 9, l[3]], [l[2] - 9, l[3]]], INK, 5));
    shape([[180, 556], [332, 556], [334, 570], [178, 570]], INK, 4);
    shape([[170, 604], [342, 604], [346, 622], [166, 622]], INK, 5);
    shape([[146, 452], [366, 452], [370, 482], [142, 482]], INK, 6);
    blob(214, 176, 8, 8, RED, 3, 12); blob(298, 176, 8, 8, RED, 3, 12);
  };
  Fu.crown = function () { shape([[-44, 22], [-52, -30], [-26, -4], [0, -44], [26, -4], [52, -30], [44, 22]], YELLOW, 6); blob(0, 6, 7, 7, RED, 3, 12); blob(-26, 10, 5, 5, BLUE, 2.5, 10); blob(26, 10, 5, 5, BLUE, 2.5, 10); };
  // l'hélice de la casquette du Chien, plantée sur la couronne : k = elle sort (0..1)
  Fu.prop = function (t, k) { const y = -42 - 15 * k, pr = Math.cos(t * TAU * 2), w = Math.max(5, 22 * Math.abs(pr)); line([[0, -40], [0, y]], 5, INK, 0.2); blob(-w * (pr < 0 ? -1 : 1), y, w, 7, YELLOW, 3.6, 12); blob(w * (pr < 0 ? -1 : 1), y, w, 7, RED, 3.6, 12); blob(0, y, 4.6, 4.6, INK, 0, 8); };
  Fu.shoes = function () { [[232, 640], [268, 642]].forEach(sh => shape([[sh[0] - 13, sh[1] - 14], [sh[0] - 2, sh[1] - 14], [sh[0], sh[1] - 4], [sh[0] + 15, sh[1]], [sh[0] + 17, sh[1] + 8], [sh[0] - 13, sh[1] + 8]], RED, 4)); };

  // ce que chaque animal montre une fois dans les habits : sa tête, ses mains, ce qui dépasse sous la chasuble
  const pose = (o, P, x) => Object.assign({ slit: 1, hat: 0, hornW: 0.8, hornL: o._horn, hornR: o._horn, blink: o._blink, mouth: o._mouth, look: o.look }, x || {}, o.headPose || {});   // headPose : le film de la défaite (l'ami regarde une dernière fois par ses propres yeux)
  const HOST = {
    // le Rat : sa tête sort franchement du col, sur son cou (elle était enfoncée jusqu'au museau), le crâne dans l'axe sous la couronne
    rat: { u: 2.7, at: [267, 322], rot: 0.06, armY: 30, wAn: 0.25, col: D.FLESH,      // wAn : il lève son couteau sans le passer devant son museau
      head: (o, P) => { begin(497); shape([[-15, 2], [8, 4], [11, 40], [-18, 40]], D.FLESH, 4); A.headRat(pose(o, P, { hornW: 0.66 }), D, 500); },
      under: lev => { limb([[300, 590 + lev], [346, 626], [392, 606], [398, 566]], 5, D.FLESH, 5); tri([389, 568], [399, 546], [408, 570], D.RED, 3); },
      weapon: () => A.knife() },
    toad: { u: 2.05, at: [256, 398], col: D.GREEN, head: (o, P) => A.headToad(pose(o, P), D, 520),
      under: lev => { [[184, 642, -1], [328, 642, 1]].forEach(f => shape([[f[0] - 30, f[1] + 6], [f[0] - 22 * f[2], f[1] - 16], [f[0] + 4, f[1] - 22], [f[0] + 30, f[1] + 6]], D.GREEN, 5)); },
      weapon: () => A.sword() },
    owl: { u: 2.45, at: [256, 311], col: D.RED, head: (o, P) => A.headOwl(pose(o, P), D, 540), wings: true,
      under: lev => { [[234, 636], [278, 638]].forEach(f => tri([f[0] - 14, f[1] + 8], [f[0], f[1] - 12], [f[0] + 14, f[1] + 8], D.YELLOW, 4)); },
      weapon: () => A.staffHeld() },
    snake: { u: 3.0, at: [262, 398], col: D.BLUE, noArms: true,
      neck: (o, lunge) => [[11, 10], [0 - lunge * 2, -5], [-10 + lunge * 2, -21], [-3 + lunge * 8, -34], [12 + lunge * 14, -36 - lunge * 2]],
      head: (o, P) => A.headSnake(pose(o, P), D, 560),
      rise: 16, noShoes: true,
      // la suite de son corps sort de sous la robe, à la verticale, et s'effile jusqu'au sol
      under: lev => {
        const y0 = 536 + lev, p = A.smooth([[258, y0], [246, y0 + 34], [266, y0 + 66], [247, lerp(y0 + 98, 640, 0.6)], [258, 664]], 6), n = p.length, W = [36, 31, 24, 16], cut = [0, Math.round(n * 0.4), Math.round(n * 0.64), Math.round(n * 0.84), n - 1], n0 = G.n;
        for (let i = 0; i < 4; i++) line(p.slice(cut[i], cut[i + 1] + 1), W[i] + 9, INK, 0.6);
        G.n = n0; for (let i = 0; i < 4; i++) line(p.slice(cut[i], cut[i + 1] + 1), W[i], D.BLUE, 0.6);
        p.forEach((q, i) => { if (i % 4 === 2 && i < n - 3) dot(q[0], q[1], 7.5 - 4.5 * i / n, D.YELLOW); });
        const e = p[n - 1]; tri([e[0] - 9, e[1] - 3], [e[0] + 1, e[1] + 20], [e[0] + 9, e[1] - 3], D.BLUE, 5);
      } },
    fish: { u: 2.25, at: [256, 404], col: D.RED, noArms: true, head: (o, P) => { A.bowl(pose(o, P, { tilt: 0.12 * Math.sin((P.t || 0) * TAU) }), D, 580); begin(599); A.horns(0, -60, 62, o._horn, o._horn); },
      under: lev => { limb([[236, 590 + lev], [232, 630]], 7, D.RED, 5); limb([[276, 590 + lev], [270, 632]], 7, D.BLUE, 5); } },
    // le Chien : on le reconnaît à son museau qui halète, à son collier, et à l'hélice de sa casquette passée sur la couronne
    dog: { u: 2.8, at: [258, 306], col: D.FLESH,
      head: (o, P) => {
        // son cou, son collier rouge et ses médailles, puis sa tête
        begin(596); shape([[-13, 2], [12, 4], [16, 44], [-18, 44]], D.FLESH, 4);
        shape([[-15, 15], [14, 17], [15, 27], [-16, 25]], D.RED, 3); [[-4, 27], [6, 28]].forEach(q => tri([q[0] - 4, q[1]], [q[0], q[1] + 9], [q[0] + 4, q[1]], D.YELLOW, 2));
        A.headDog(pose(o, P, { hornW: 0.74, mouth: Math.max(o._mouth || 0, 1) }), D, 600);
      },
      prop: true, crownDy: 16,
      under: lev => { limb([[300, 588 + lev], [344, 604], [366, 572]], 6, D.FLESH, 5); },
      weapon: null, claws: true },
  };
  Fu.HOST = HOST;

  // Le personnage, sans le cadre. o : k (0 habits vides, 1 fusionné) et, pour jouer la métamorphose pièce par pièce :
  // head, sun, horn, arm, chair, lev, eyeOpen, wheels (ouverture des yeux des roues), noWheels, noGround, noMinis, noChair, flip,
  // soul (l'âme rouge du possédé parmi les minuscules), under (ce qui dépasse sous la chasuble), crownDy, crownRot,
  // eyeAbs, eyeMix, eyeClip, eyeK (taille de l'œil), eyeSpin (tour de ses rayons), inside (dessin glissé derrière la chasuble), only ('eye' ou 'crown') ; P.spin : tour en plus des roues
  Fu.figure = function (animal, P, o) {
    o = Object.assign({}, o || {}); P = P || Fu.idle(0); const H = HOST[animal] || HOST.rat, c = G.ctx, u0 = G.u, t = P.t || 0;
    const k = o.k === undefined ? 1 : o.k, pick = (v, d) => v === undefined ? d : v;
    const kHead = pick(o.head, k), kSun = pick(o.sun, k), kHorn = pick(o.horn, k), kArm = pick(o.arm, k), kChair = pick(o.chair, 1 - k), kLev = pick(o.lev, k), kRobe = pick(o.robe, k);
    const sway = 0.03 * Math.sin(t * TAU) * (1 - 0.6 * k), breathe = 3 * Math.sin(t * TAU + 1), lift = 46 * P.act * (1 - kArm);
    const lev = -((20 + (H.rise || 0)) * kLev + 5 * kLev * Math.sin(t * TAU)) - breathe * k;
    o._horn = kHorn; o._blink = o.blink !== undefined ? o.blink : ((t * 0.5) % 1 > 0.93 ? 1 : 0); o._mouth = pick(o.mouth, P.st > 0.1 ? P.st : 0);
    c.save(); if (o.flip) { c.translate(512, 0); c.scale(-1, 1); }
    // l'œil de Melchisédech : il flotte là où devrait être le visage, il monte au-dessus de la tête de son hôte.
    // eyeAbs + eyeMix : une hauteur imposée (carte) et son poids ; eyeClip : coupé au ras du col (il en sort, il y plonge)
    const drawEye = () => {
      let ey = lerp(318, 232, kHead) - breathe - 6 * P.act + lev * (kHead > 0 ? 1 : 0); if (o.eyeMix) ey = lerp(ey, o.eyeAbs, o.eyeMix);
      const ek = pick(o.eyeK, 1), ew = (lerp(30, 25, kHead) + 16 * P.act) * ek, eh = (lerp(18, 15, kHead) + 12 * P.act) * ek;
      c.save(); if (o.eyeClip) { c.beginPath(); c.rect(-400, -1400, 1312, 1400 + 384 - breathe + lev); c.clip(); }
      begin(494); if (P.act > 0.3) rays(256, ey, eh + 10 * ek, eh + 26 * ek, eh + (44 + 10 * P.act) * ek, 14, CREAM, RED, 2, pick(o.eyeSpin, 0));
      begin(496); almond(256, ey, ew, eh, '#d8392b', { slit: 1, open: pick(o.eyeOpen, P.act > 0.2 ? 1 : blinkAt(P, 21)), lx: pick(o.lookX, 0), ly: pick(o.lookY, 0) });
      c.restore();
    };
    const drawCrown = () => { begin(498); c.save(); c.translate(256, lerp(250, 178, kHead) - breathe - 10 * P.act + lev * (kHead > 0 ? 1 : 0) + pick(o.crownDy, 0) + (H.crownDy || 0) * kHead); c.rotate(-0.12 + sway * 2 + 0.1 * P.act + pick(o.crownRot, 0)); Fu.crown(); if (H.prop && kHead > 0.5) Fu.prop(t, clamp((kHead - 0.5) * 4, 0, 1)); c.restore(); };
    if (o.only === 'crown') { drawCrown(); c.restore(); return; }
    if (o.only === 'eye') { drawEye(); c.restore(); return; }
    // les deux roues d'yeux, derrière
    if (!o.noWheels) { wheel(128, 262, 1, P, o.wheels, 300); wheel(384, 262, -1, P, o.wheels, 330); }
    // le soleil rouge du possédé, derrière sa tête
    if (kSun > 0.02) { const sy = 306 + lev, g = E.back(clamp(kSun, 0, 1));
      if (G.loop) {   // en boucle : le soleil tourne de deux rayons par seconde (un rouge, un jaune), et chaque rayon garde le tremblé de sa place
        const half = Math.PI / 16 * 0.62, rot = t * TAU / 8, sh = 2 * Math.floor(t);
        for (let i = 0; i < 16; i++) { const a = i / 16 * TAU + rot, l = i % 2 ? 146 * g + 8 * P.act : 122 * g; begin(3600 + (i + sh) % 16);
          shape([[256 + Math.cos(a - half) * 98 * g, sy + Math.sin(a - half) * 98 * g], [256 + Math.cos(a) * l, sy + Math.sin(a) * l], [256 + Math.cos(a + half) * 98 * g, sy + Math.sin(a + half) * 98 * g]], i % 2 ? RED : YELLOW, 4); }
        begin(360);
      } else { begin(360); rays(256, sy, 98 * g, 122 * g, 146 * g + 8 * P.act, 16, YELLOW, RED, 4, t * TAU / 16); }
      blob(256, sy, 106 * g, 106 * g, '#1d1a23', 6, 44); }
    if (!o.noGround) { begin(370); shape([[30, 652], [150, 646], [300, 654], [490, 644], [490, 700], [30, 700]], YELLOW, 4); }
    if (kChair > 0.02 && !o.noChair) { c.save(); c.globalAlpha *= clamp(kChair * 3, 0, 1); c.translate(256, 652); c.rotate((1 - kChair) * 0.9); c.translate(-256, -652); Fu.chair(); c.restore(); }
    // les fils et les âmes minuscules
    const cuffL0 = [142 - 10 * P.act, 548 - lift], cuffR0 = [370 + 10 * P.act, 548 - lift];
    const an = P.an, st = P.st;
    const cuffL = H.noArms ? [cuffL0[0], cuffL0[1] + lev * 0.6] : L2(cuffL0, [134, 538 + lev], kArm);
    const armUp = [404 - 8 * an - 30 * st, 404 + (H.armY || 0) - 44 * an + 70 * st + lev], cuffR = H.noArms ? [cuffR0[0], cuffR0[1] + lev * 0.6] : L2(cuffR0, armUp, kArm);
    const elbL = H.noArms ? [160, 440 - lift * 0.4 + lev] : L2([160, 440 - lift * 0.4], [156, 436 + lev], kArm), elbR = H.noArms ? [352, 440 - lift * 0.4 + lev] : L2([352, 440 - lift * 0.4], [352 - 6 * st, 420 - 14 * an + 20 * st + lev], kArm);
    if (!o.noMinis) {
      begin(400);
      const tx = 96 + 5 * Math.sin(t * TAU * 2) * (0.3 + P.act), ty = 648 - 16 * P.act - 10 * P.hop * (P.act > 0 ? 1 : 0);
      [-10, -4, 2, 8].forEach((d, i) => line([[cuffL[0] + d, cuffL[1] + 8], [tx + (i - 1.5) * 9, ty - 34 - (i % 2) * 8]], 2, INK, 0));
      const K = KIND[animal], spots = [[tx, ty], [404, 650], [444, 652], [54, 652]];
      if (o.soul !== undefined) {
        // pour le film de fusion : les autres âmes gardent leur place ; celle du possédé, rouge, s'en va quand il est pris (soul de 1 à 0)
        [1, 0, 2, 3].filter(q => q !== K).forEach((q, i) => { begin(410 + i); mini(q, spots[i][0], spots[i][1], CREAM); });
        if (K !== undefined && o.soul > 0.02) { begin(414); c.save(); c.globalAlpha *= clamp(o.soul * 1.5, 0, 1); mini(K, spots[3][0], spots[3][1] - (1 - o.soul) * 60, RED); c.restore(); }
      } else {
        const kinds = [1, 0, 2, 3].filter(q => k < 0.5 || q !== K);
        kinds.forEach((q, i) => { begin(410 + i); mini(q, spots[i][0], spots[i][1], k < 0.5 && i === 0 ? RED : CREAM); });
      }
    }
    // ce qui dépasse sous la chasuble (les souliers vides s'effacent quand c'est le corps du Serpent qui en sort)
    const kUnder = pick(o.under, k > 0.5 ? clamp((k - 0.5) * 4, 0, 1) : 0);
    if (!o.noShoes) { begin(420); const ks = H.noShoes ? 1 - clamp(kUnder * 2, 0, 1) : 1; if (ks > 0.02) { c.save(); c.globalAlpha *= ks; Fu.shoes(); c.restore(); } else G.n += 2; }
    if (kUnder > 0.02 && H.under) { begin(430); c.save(); c.globalAlpha *= clamp(kUnder * 3, 0, 1); c.translate(0, 600 + lev); c.scale(1, E.back(clamp(kUnder, 0, 1))); c.translate(0, -(600 + lev)); H.under(lev); c.restore(); }
    // ce qui se glisse dans les habits, derrière la chasuble (le film de fusion y descend le pantin)
    if (o.inside) { c.save(); o.inside(); c.restore(); }
    // les habits
    c.save(); c.translate(256, 470); c.rotate(sway); c.translate(-256, -470);
    const sleeve = (side, cuff, elb) => {
      const top = [256 + side * 34, 384 + lev], out = [256 + side * (56 + 8 * kRobe), 392 + lev], inn = [256 + side * 38, 424 + lev];
      const dx = cuff[0] - elb[0], dy = cuff[1] - elb[1], Ln = Math.hypot(dx, dy) || 1, px = -dy / Ln * 18, py = dx / Ln * 18;
      shape([top, out, elb, [cuff[0] - px * side, cuff[1] - py * side], [cuff[0] + px * side, cuff[1] + py * side], [elb[0] - side * 26, elb[1] + 12], inn], RED, 6);
      at(cuff[0], cuff[1], Math.atan2(dy, dx) - Math.PI / 2, 1, () => { blob(0, 4, 17, 7, CREAM, 4, 16); blob(0, 4, 10, 3.5, INK, 0, 10); });
      return [dx / Ln, dy / Ln];
    };
    begin(440); const dL = sleeve(-1, cuffL, elbL); begin(446); const dR = sleeve(1, cuffR, elbR);
    begin(452); const w = 1 + 0.16 * kRobe, X = x => 256 + (x - 256) * w, hem = 6 * Math.sin(t * TAU) * kLev;
    shape([[X(222), 378 - breathe + lev], [X(290), 378 - breathe + lev], [X(306), 440 + lev], [330 + 6 * kRobe, 540 + lev], [344 + 8 * kRobe + hem, 606 + lev], [322 + hem, 594 + lev], [300 + hem, 612 + lev], [278 + hem, 594 + lev], [256 + hem, 614 + lev], [234 + hem, 594 + lev], [212 + hem, 612 + lev], [190 + hem, 594 + lev], [168 - 8 * kRobe + hem, 606 + lev], [182 - 6 * kRobe, 540 + lev], [X(206), 440 + lev]], RED, 7);
    shape([[238, 384 - breathe + lev], [274, 384 - breathe + lev], [284 + hem * 0.6, 580 + lev], [256 + hem * 0.8, 602 + lev], [228 + hem * 0.6, 580 + lev]], CREAM, 5);
    for (let i = 0; i < 3; i++) { begin(460 + i); almond(256 + hem * 0.25 * i, 424 + i * 54 + lev, 15, 9, (P.act > 0.5 || k > 0.5) ? RED : YELLOW, { slit: P.act > 0.5 || k > 0.5, open: pick(o.eyeOpen, blinkAt(P, i + 30)), lw: 1 }); }
    begin(466); CN.hatch(196, 500 + lev, 204, 580 + lev, 7, 24, 1.35, 2); CN.hatch(316, 500 + lev, 308, 580 + lev, 7, 24, 1.8, 2);
    // le col, et ce qui en sort
    begin(470); blob(256, 378 - breathe + lev, 36, 13, CREAM, 6, 20); blob(256, 376 - breathe + lev, 22, 6, INK, 3, 14);
    c.restore();
    if (kHead > 0.02) {
      const colY = 384 - breathe + lev, lunge = st;
      c.save(); c.beginPath(); c.rect(-200, -400, 912, 400 + colY); c.clip();
      c.translate(H.at[0] + 16 * lunge - 8 * an, H.at[1] + lev + (1 - E.out3(clamp(kHead, 0, 1))) * 190 - 6 * an);      // la tête recule avant de frapper, puis part en avant
      G.u = H.u; const lw0 = G.lwk; G.lwk = 6.4 / (4 * H.u); const a0 = G.amp; G.amp = a0 * 1.1;
      if (H.neck) { const p = A.smooth(H.neck(o, lunge), 5); begin(480); limb(p, 15, D.BLUE, 5); p.forEach((q, i) => { if (i % 5 === 3) dot(q[0], q[1], 3.2, D.YELLOW); }); const a = p[p.length - 4], b = p[p.length - 1]; at(b[0], b[1], -0.12 - 0.2 * lunge, 1, () => H.head(o, P)); }
      else if (H.rot) at(0, 0, H.rot, 1, () => H.head(o, P)); else H.head(o, P);
      G.u = u0; G.lwk = lw0; G.amp = a0; c.restore();
      // le devant du col
      begin(490); const cy = 378 - breathe + lev, fr = []; for (let i = 0; i <= 10; i++) { const a = Math.PI * i / 10; fr.push([256 + Math.cos(a) * 36, cy + Math.sin(a) * 13]); } for (let i = 10; i >= 0; i--) { const a = Math.PI * i / 10; fr.push([256 + Math.cos(a) * 27, cy + Math.sin(a) * 5 - 1]); }
      c.save(); c.globalAlpha *= clamp(kHead * 4, 0, 1); shape(fr, CREAM, 4.5); c.restore();
    }
    if (!o.noEye) drawEye();
    if (!o.noCrown) drawCrown();
    // les mains, et ce qu'elles tiennent
    if (kArm > 0.5 && !H.noArms) {
      const al = clamp((kArm - 0.5) * 4, 0, 1); c.save(); c.globalAlpha *= al;
      const hl = [cuffL[0] + dL[0] * 15, cuffL[1] + dL[1] * 15], hr = [cuffR[0] + dR[0] * 15, cuffR[1] + dR[1] * 15];
      begin(504);
      if (H.wings) { [[hl, dL], [hr, dR]].forEach(q => at(q[0][0], q[0][1], Math.atan2(q[1][1], q[1][0]), 1, () => [-0.5, 0, 0.5].forEach(a => at(-8, 0, a, 1, () => shape([[0, -7], [34, -5], [44, 0], [34, 6], [0, 7]], D.RED, 4))))); }
      else { blob(hl[0], hl[1], 12, 12, H.col, 4.5, 14); blob(hr[0], hr[1], 12, 12, H.col, 4.5, 14); }
      begin(510);
      if (H.weapon) { c.save(); c.translate(hr[0], hr[1]); c.rotate(-1.25 - (H.wAn === undefined ? 0.5 : H.wAn) * an + 1.9 * st); G.u = 2.1; const l1 = G.lwk; G.lwk = 0.76; H.weapon(); G.u = u0; G.lwk = l1; c.restore(); }
      if (H.claws) [-0.5, 0, 0.5].forEach(a => at(hr[0], hr[1], Math.atan2(dR[1], dR[0]) + a, 1, () => tri([8, -4], [24, 0], [8, 4], CREAM, 2.5)));
      c.restore();
    }
    c.restore();
  };

  // La carte entière, dans son cadre (512 × 800). o.flip par défaut : le fusionné regarde vers les héros (à gauche).
  Fu.card = function (animal, P, o) {
    o = Object.assign({ flip: true }, o || {}); const c = G.ctx, u0 = G.u, a0 = G.amp, s0 = G.step; G.u = 1; G.amp = 1.5; G.step = 14;
    c.fillStyle = CREAM; c.fillRect(0, 0, 512, 800);
    c.fillStyle = o.sky || SKY; c.fillRect(40, 96, 432, 592);
    c.save(); c.beginPath(); c.rect(40, 96, 432, 592); c.clip(); Fu.figure(animal, P, o.crownOut || o.eyeOut ? Object.assign({}, o, { noCrown: o.crownOut || o.noCrown, noEye: o.eyeOut || o.noEye }) : o); c.restore();
    Fu.frame(o.name === undefined ? 'MELCHISEDECH' : o.name);
    // l'œil et la couronne peuvent sortir du cadre (film de fusion)
    if (o.eyeOut && !o.noEye) Fu.figure(animal, P, Object.assign({}, o, { only: 'eye', inside: null }));
    if (o.crownOut && !o.noCrown) Fu.figure(animal, P, Object.assign({}, o, { only: 'crown', inside: null }));
    G.u = u0; G.amp = a0; G.step = s0;
  };
  Fu.frame = function (name, numeral) {
    const c = G.ctx; begin(977);
    shape([[18, 18], [494, 18], [494, 782], [18, 782]], null, 9); shape([[40, 96], [472, 96], [472, 688], [40, 688]], null, 4);
    shape([[40, 40], [472, 40], [472, 96], [40, 96]], null, 4); shape([[40, 688], [472, 688], [472, 758], [40, 758]], null, 4);
    c.fillStyle = INK; c.textAlign = 'center'; c.textBaseline = 'middle';
    if (numeral) { c.font = 'bold 38px Georgia, "DejaVu Serif", serif'; c.fillText(numeral, 256, 70); } else almond(256, 68, 30, 15, RED, { slit: 1 });
    if (name) { const label = name.split('').join(' '); let size = 40; c.font = 'bold ' + size + 'px Georgia, "DejaVu Serif", serif'; while (c.measureText(label).width > 410 && size > 18) { size -= 1; c.font = 'bold ' + size + 'px Georgia, "DejaVu Serif", serif'; } c.fillText(label, 256, 724); }
  };
  // la carte dans un calque (512 × 800 fois s), prête à être posée, découpée, inclinée
  Fu.cardLayer = function (animal, P, o, s) { s = s || 1; const cv = CN.layer(x => { x.scale(s, s); Fu.card(animal, P, o); }, 512 * s, 800 * s); return cv; };

  // film d'essai : les six cartes fusionnées
  window.FILMS = window.FILMS || {};
  window.FILMS.fusiongros = { dur: 4, fps: 12, draw(c, t, opt) { CN.paper(c); (opt.names || ['snake', 'rat', 'fish']).forEach((n, i) => { c.save(); c.translate(40 + i * 630, 20); c.scale(1.3, 1.3); Fu.card(n, opt.tl ? Fu.poseAt(opt.tl, t) : Fu.idle(t), { k: opt.k === undefined ? 1 : opt.k }); c.restore(); }); } };
  window.FILMS.fusioncartes = { dur: 4, fps: 12, draw(c, t, opt) {
    CN.paper(c); const names = opt.names || A.ALL, k = opt.k === undefined ? 1 : opt.k;
    names.forEach((n, i) => { c.save(); c.translate(14 + i * 318, opt.y || 130); c.scale(0.61, 0.61); Fu.card(n, opt.attack ? Fu.poseAt(t, t) : Fu.idle(t), { k }); c.restore(); });
    if (opt.row2) names.forEach((n, i) => { c.save(); c.translate(14 + i * 318, 570); c.scale(0.61, 0.61); Fu.card(n, Fu.poseAt(opt.row2, t), { k }); c.restore(); });
  } };
})();
