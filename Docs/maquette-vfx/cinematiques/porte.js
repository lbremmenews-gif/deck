// Film de la Porte qui change de place (demande de Loïc, 19 déc. : « une animation quand la porte est changée de place »).
// La Porte de l'étage bouge quand le possédé le veut (« Déplacer la Porte »), après un pacte avec le Diable, ou sur une case faussée.
// Toute la table le voit ; personne ne sait qui l'a voulu, ni où la Porte est partie : le film ne montre ni la carte ni la nouvelle place.
// 0 – 0,7 s    la double page du Livre : les quatre héros à gauche, la Porte debout à droite. Un grondement.
// 0,7 – 2,05   l'œil de Melchisédech descend au-dessus d'elle, la nuit fait un halo autour de lui ; il s'ouvre ; trois fils se plantent dans la Porte.
// 2,05 – 2,5   les fils se tendent, la Porte résiste sur son pli…
// 2,5 – 3,6    … et s'arrache de la page : elle part au bout des fils, en se balançant, par le haut de l'image.
// 3,6 – 4,75   il ne reste que le pli déchiré. Un choc sourd, loin. Un poteau se dresse à sa place : des flèches partout, des « ? ».
// 4,75 – 7,3   « LA PORTE A CHANGÉ DE PLACE ». Les quatre se dévisagent, deux par deux, puis autrement. L'œil du cartouche cligne. Fondu vers le papier.
// Aucun éclair : rien ne blanchit l'image (la nuit autour de l'œil est une ombre, la sortie est un fondu vers le papier de la carte).
// Options : party (les quatre héros de la tablée). Le possédé n'est jamais désigné : les quatre réagissent pareil.
//           cause: 'cloche' : la table a sonné la Cloche (personne n'a triché). Pas d'œil, pas de nuit : une cloche descend au bout de sa corde,
//           sonne trois fois ; au troisième coup la Porte sursaute, se dégage de son pli, se trouve deux jambes et file hors du Livre, par la droite.
//           Les quatre ne se soupçonnent pas ; la pastille du cartouche porte la cloche au lieu de l'œil.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, V = CN.V, A = CN.A, M = CN.M, Bk = CN.Bk, D = CN.D, K = CN.K, I = CN.I, E = CN.E, Vi = CN.Vi, INK = C.INK;
  const { shape, blob, line, dot, at, begin, hash, clamp, lerp, seg, TAU, almond } = CN;
  const PW = Bk.PW, PD = Bk.PD, ss = Bk.ss, S = Math.sin, Co = Math.cos, HALF = Math.PI / 2;
  const T = { ring: [0.9, 1.35, 1.8], rumble: 0.45, eye: 0.7, open: 1.05, th: [1.35, 1.55, 1.75], taut: 2.05, rip: 2.5, gone: 3.6, thud: 3.95, sign: 4.2, stare: 4.45, title: 4.75, swap: 5.65, wink: 6.15, out: 6.9, end: 7.3 };
  const Po = CN.Po = { T };
  const U = fn => { const u = G.u; G.u = 1; try { fn(); } finally { G.u = u; } };
  const spring = d => d <= 0 ? 0 : 1 - Math.exp(-d * 13) * Co(d * 17);
  const HU = 1.7, HZ = 430, HXS = [990, 750, 510, 270];       // les héros : leur taille, leur profondeur, leur place (distance à la gouttière), comme au passage
  const DOOR = { x: 820, z: 520, h: 430 }, DW = DOOR.h * 0.6;
  const EYE_K = 4.4, EYE_Y0 = 720, EYE_Y1 = 790;              // l'œil : sa taille, sa hauteur au-dessus de la page (en attendant, puis quand il tire)
  const ANCH = [[-DW / 2 + 22, -DOOR.h - 9], [DW / 2 - 22, -DOOR.h - 9], [DW * 0.34, -DOOR.h * 0.5]];   // où les fils se plantent : deux coins, la poignée
  const TEXT = 'LA PORTE A CHANGÉ DE PLACE';
  const BELL_X = -470, RUN0 = T.rip + 0.15;                   // la cloche : où elle pend (par rapport à la Porte) ; la Porte se met à courir

  // ---------------------------------------------------------------- la variante de la Cloche
  const bellY = t => t < T.rumble ? 1400 : t < 2.9 ? lerp(1400, 790, E.out3(seg(t, T.rumble, T.rumble + 0.45))) : lerp(790, 1600, E.in2(seg(t, 2.9, T.gone)));
  const bellSwing = t => T.ring.reduce((a, r) => a + (t > r ? 0.44 * S((t - r) * 14) * Math.exp(-(t - r) * 4) : 0), 0);
  function bell(t) {
    const c = G.ctx, by = bellY(t); if (by > 1390) return; const a = bellSwing(t);
    U(() => {
      begin(8300); CN.withAmp(0.5, () => { line([[BELL_X, -by - 900], [BELL_X, -by]], 7, INK); line([[BELL_X, -by - 900], [BELL_X, -by]], 3, '#e9c98a'); });
      // les ondes de chaque coup
      T.ring.forEach((r, i) => { const d = t - r; if (d <= 0 || d > 0.55) return; c.save(); c.globalAlpha *= 1 - d / 0.55; begin(8310 + i);
        [0, 1].forEach(j => { const R = 210 + j * 80 + 320 * d; [-1, 1].forEach(sg => { const pts = []; for (let q = -5; q <= 5; q++) { const an = q * 0.11; pts.push([BELL_X + sg * R * Co(an), -by + 150 + R * S(an)]); } line(pts, 5 - j * 1.5, INK, 0.6); }); }); c.restore(); });
      c.save(); c.translate(BELL_X, -by); c.rotate(a); c.scale(1.55, 1.55); begin(8320);
      line([[0, 124], [34 * S(-a * 2.2), 196]], 6, INK, 0.4); blob(34 * S(-a * 2.2), 200, 15, 15, '#8f6a3f', 3.4, 14);                     // le battant, en retard
      shape([[-18, 0], [18, 0], [30, 34], [42, 96], [66, 134], [92, 158], [-92, 158], [-66, 134], [-42, 96], [-30, 34]], C.YELLOW, 5.5);
      line([[-70, 138], [70, 138]], 3, INK, 0.5); line([[-34, 40], [-52, 110]], 3.4, '#fbf6ea', 0.4); blob(0, -6, 15, 12, '#8f6a3f', 4, 14);
      c.restore();
    });
  }
  // où est la Porte qui court (repère : le milieu de son seuil quand elle était debout) : x, y (vers le bas), ses jambes sorties (0..1), le pas
  function runner(t) {
    const legs = E.back(seg(t, T.rip, T.rip + 0.16)), k = seg(t, RUN0, T.gone), x = 1750 * (0.3 * k + 0.7 * k * k), ph = (t - RUN0) * 24;
    const off = clamp((x - 640) / 320, 0, 1), y = -150 * E.arc(off) + 106 * E.in2(off);                // au bord de la page, elle saute du Livre
    return { x, y, legs, ph, k, bob: k > 0 && off <= 0 || off >= 1 ? 13 * Math.abs(S(ph)) : 0, lean: 0.13 * clamp(k * 5, 0, 1) };
  }

  // la hauteur de l'œil au-dessus de la page
  function eyeY(t) {
    if (t < T.eye) return 1300;
    if (t < T.taut) return lerp(1300, EYE_Y0, E.out3(seg(t, T.eye, T.eye + 0.55))) + 7 * S(t * 3.1);
    if (t < T.rip) return lerp(EYE_Y0 + 7 * S(T.taut * 3.1), EYE_Y1, E.io2(seg(t, T.taut, T.rip)));
    const k = seg(t, T.rip, T.gone); return EYE_Y1 + 130 * E.out3(clamp(k * 5, 0, 1)) + 1350 * E.in2(k);
  }
  // le balancement de la Porte au bout des fils
  const swing = t => t < T.rip ? 0 : 0.3 * S((t - T.rip) * 7.2) * Math.exp(-(t - T.rip) * 1.1);
  // un point de la Porte (repère : le milieu de son seuil quand elle est debout), à l'instant t, dans le repère de la scène
  function doorPoint(t, p) {
    if (t < T.rip) { const st = 1 + 0.05 * ss(T.taut, T.rip, t); return [p[0], p[1] * st]; }
    const th = swing(t), ey = eyeY(t), L = EYE_Y1 - (DOOR.h + 9) * 1.05, x = p[0], y = L + (DOOR.h + 9) * 1.05 + p[1] * 1.05;
    return [x * Co(th) - y * S(th), -ey + x * S(th) + y * Co(th)];
  }

  // ---------------------------------------------------------------- les pièces
  // le pli déchiré qui reste sur la page
  function stub() { U(() => { begin(8110); const pts = [[-DW / 2 - 12, 0]], n = 13; for (let i = 0; i <= n; i++) { const x = lerp(-DW / 2 - 12, DW / 2 + 12, i / n); pts.push([x, -9 - 22 * hash(i, 81, 1) - (i % 2 ? 9 : 0)]); } pts.push([DW / 2 + 12, 0]); shape(pts, '#e9dfc6', 3.4); line([[-DW / 2 - 4, -4], [DW / 2 + 4, -4]], 1.6, '#aba086', 0.5); }); }
  // le poteau : des flèches dans tous les sens, et sur chacune un « ? »
  function signpost() {
    U(() => {
      const c = G.ctx; begin(8130); shape([[-46, 3], [-40, -9], [40, -9], [46, 3]], '#e9dfc6', 3);
      shape([[-10, -6], [-10, -372], [10, -372], [10, -6]], '#8f6a3f', 4); blob(0, -380, 17, 17, C.RED, 4, 14);
      const board = (y, dir, rot, w, seed) => { c.save(); c.translate(0, y); c.rotate(rot); c.scale(dir, 1); begin(8140 + seed);
        shape([[-34, -36], [w, -36], [w + 42, 0], [w, 36], [-34, 36]], '#fbf6ea', 4.5); line([[-18, -22], [w - 4, -22]], 1.8, '#aba086', 0.5);
        c.scale(dir, 1); c.fillStyle = C.RED; c.font = '700 66px "MelTexte", Georgia, serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('?', dir * (w * 0.5 - 2), 4); c.restore(); };
      board(-318, 1, -0.07, 150, 1); board(-226, -1, 0.05, 170, 2); board(-134, 1, 0.42, 130, 3);
    });
  }
  // les bouts de papier arrachés (repère de la scène, d = le temps depuis l'arrachement)
  function scraps(d) {
    if (d <= 0 || d > 2.2) return; const c = G.ctx;
    U(() => { for (let i = 0; i < 11; i++) {
      const x0 = (hash(i, 82, 1) - 0.5) * DW, vx = (hash(i, 82, 2) - 0.5) * 520, vy = -(380 + 460 * hash(i, 82, 3)), g = 900, drag = 1 / (1 + d * 1.3);
      const x = x0 + vx * d * drag + 26 * S(d * 5 + i), y = Math.min(-4, -10 + vy * d * drag + 0.5 * g * d * d * drag), s = 13 + 13 * hash(i, 82, 4), a = clamp((2.2 - d) / 0.5, 0, 1);
      c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(d * (3 + 5 * hash(i, 82, 5)) * (i % 2 ? 1 : -1)); c.scale(1, 0.45 + 0.55 * Math.abs(Co(d * 6 + i))); begin(8160 + i);
      shape([[-s, -s * 0.5], [s * 0.7, -s * 0.7], [s, s * 0.4], [-s * 0.5, s * 0.6]], i % 3 ? '#e9dfc6' : C.YELLOW, 2.6); c.restore();
    } });
  }
  // l'œil, ses fils, la Porte : tout ce qui tient à la place de la Porte (repère : le milieu du seuil, y vers le bas)
  function rig(t, isBell) {
    if (isBell) return rigBell(t);
    const c = G.ctx, ey = eyeY(t), d = t - T.rip, eo = E.back(seg(t, T.open, T.open + 0.28)), eyeAt = [0, -ey];
    const strain = K.hump(t, T.taut, T.taut + 0.12, T.rip, T.rip + 0.01);
    // la Porte
    if (t < T.gone + 0.2) U(() => {
      c.save();
      if (t < T.rip) { const j = strain * 3.2; c.translate(j * S(t * 83), 0); c.rotate(0.016 * strain * S(t * 57)); c.scale(1 - 0.02 * strain, 1 + 0.05 * ss(T.taut, T.rip, t)); const rm = K.hump(t, T.rumble, T.rumble + 0.2, T.th[0], T.th[0] + 0.3); c.translate(1.6 * rm * S(t * 61), 0); }
      else { const p = doorPoint(t, [0, 0]); c.translate(p[0], p[1]); c.rotate(swing(t)); c.scale(1.05, 1.05); }
      K.door(0, 0, DOOR.h, { open: 0, glow: 0 });
      if (t >= T.rip) { begin(8111); const pts = [[-DW / 2 - 9, 0]], n = 9; for (let i = 0; i <= n; i++) pts.push([lerp(-DW / 2 - 9, DW / 2 + 9, i / n), 5 + 13 * hash(i, 83, 1)]); pts.push([DW / 2 + 9, 0]); shape(pts, '#e9dfc6', 3); }   // le bas déchiré, emporté avec elle
      c.restore();
    });
    // la poussière et les bouts de papier
    if (d > 0) U(() => { begin(8170); CN.puff(-DW * 0.42, -6, 70, d / 0.7, '#fbf6ea', 3); CN.puff(DW * 0.42, -6, 78, d / 0.8, '#fbf6ea', 5); CN.puff(0, -10, 60, (d - 0.05) / 0.6, '#fbf6ea', 7); });
    scraps(d);
    // les fils : ils jaillissent de l'œil, pendent un peu, puis se tendent
    if (t < T.gone + 0.3) T.th.forEach((t0, i) => {
      const k = seg(t, t0, t0 + 0.13); if (k <= 0) return;
      const from = [eyeAt[0] + (i - 1) * 16, eyeAt[1] + 44], to = doorPoint(t, ANCH[i]), tip = [lerp(from[0], to[0], E.out2(k)), lerp(from[1], to[1], E.out2(k))];
      const slack = k < 1 ? 0 : 34 * (1 - ss(T.taut - 0.12, T.taut + 0.06, t)) * (0.6 + 0.4 * S(t * 9 + i));
      Vi.thread(from, tip, slack, 3.4, 30 + i);
      const hit = K.beat(t, t0 + 0.11, 0.2); if (hit > 0.01) U(() => { begin(8180 + i); CN.spark(to[0], to[1], 26 * hit, C.RED, t * 3); });
      if (k >= 1) U(() => { begin(8190 + i); dot(to[0], to[1], 6.5); });
    });
    // l'œil
    if (ey < 1700) { const look = ss(T.rip + 0.15, T.rip + 0.45, t); Vi.eyeProp(0, -ey, { k: EYE_K * (1 + 0.06 * strain), open: eo, ly: 0.85 * (1 - look), lx: -0.9 * look, mad: strain + (d > 0 ? 0.6 : 0), spin: t * 0.5, pupil: 1 - 0.3 * strain }); }
  }

  // la même place, quand c'est la Cloche : la cloche, la Porte qui sursaute puis s'enfuit sur deux jambes
  function rigBell(t) {
    const c = G.ctx, d = t - T.rip, last = T.ring[2];
    bell(t);
    if (t < T.gone + 0.3) U(() => {
      if (t < T.rip) {
        const hop = T.ring.reduce((a, r, i) => Math.max(a, (i === 2 ? 26 : 8) * K.beat(t, r + 0.03, 0.2)), 0), wig = ss(T.taut, T.rip, t);
        c.save(); c.translate(3 * wig * S(t * 83), -hop); c.rotate(0.05 * wig * S(t * 31)); c.scale(1 + 0.03 * wig * S(t * 31), 1 - 0.03 * wig * S(t * 31)); K.door(0, 0, DOOR.h, { open: 0, glow: 0 }); c.restore();
        const ex = K.pop(t, last + 0.05, 0.2) * (1 - ss(T.rip - 0.1, T.rip, t)); if (ex > 0.02) K.num('!', DW * 0.5 + 44, -DOOR.h - 30, 120, { fill: C.RED, k: ex, rot: 0.18, weight: '700', body: true });
      } else {
        const r = runner(t), top = r.y - 92 * r.legs - r.bob;
        // les jambes, derrière elle
        begin(8330); [-1, 1].forEach(sg => { const p = r.ph + (sg > 0 ? Math.PI : 0), run = r.k > 0 ? 1 : 0, hx = r.x + sg * 44, fx = hx + run * 56 * S(p), fy = r.y - run * Math.max(0, 34 * Co(p));
          CN.withAmp(0.4, () => line([[hx, top + 4], [(hx + fx) / 2 + 20 * run, (top + fy) / 2 + 2], [fx, fy - 6]], 9, INK)); blob(fx + 9, fy - 7, 17, 9, C.RED, 3.2, 12); });
        c.save(); c.translate(r.x, top); c.rotate(r.lean); K.door(0, 0, DOOR.h, { open: 0, glow: 0 });
        begin(8111); const pts = [[-DW / 2 - 9, 0]], n = 9; for (let i = 0; i <= n; i++) pts.push([lerp(-DW / 2 - 9, DW / 2 + 9, i / n), 5 + 13 * hash(i, 83, 1)]); pts.push([DW / 2 + 9, 0]); shape(pts, '#e9dfc6', 3);
        c.restore();
        if (r.k > 0.05 && r.k < 0.95) { begin(8340); CN.speedLines(r.x - DW * 0.5 - 30, top - DOOR.h * 0.5, 150, 5, 0, 4, INK, 70); }
      }
    });
    if (d > 0) U(() => { begin(8170); CN.puff(-DW * 0.42, -6, 70, d / 0.7, '#fbf6ea', 3); CN.puff(DW * 0.42, -6, 78, d / 0.8, '#fbf6ea', 5); CN.puff(0, -10, 60, (d - 0.05) / 0.6, '#fbf6ea', 7); });
    scraps(d);
  }

  // ---------------------------------------------------------------- le cartouche (repère de l'écran)
  function caption(c, t, isBell) {
    const k = K.pop(t, T.title, 0.42); if (k <= 0.01) return; const out = 1 - ss(T.out - 0.1, T.out + 0.25, t), cx = 960, cy = 936;
    G.ctx = c; c.save(); c.globalAlpha = out; c.translate(cx, cy + (1 - k) * 60); c.scale(0.6 + 0.4 * k, 0.6 + 0.4 * k);
    U(() => {
      c.font = '600 68px "MelTitre", Georgia, serif'; const sp = 6, tw = c.measureText(TEXT).width + (TEXT.length - 1) * sp, w = tw + 250, h = 132;
      c.fillStyle = 'rgba(21,19,26,0.22)'; c.fillRect(-w / 2 + 12, -h / 2 + 16, w, h);
      begin(8200); shape([[-w / 2, -h / 2], [w / 2, -h / 2], [w / 2 + 34, 0], [w / 2, h / 2], [-w / 2, h / 2], [-w / 2 - 34, 0]], '#fbf6ea', 6);
      shape([[-w / 2 + 14, -h / 2 + 12], [w / 2 - 14, -h / 2 + 12], [w / 2 + 14, 0], [w / 2 - 14, h / 2 - 12], [-w / 2 + 14, h / 2 - 12], [-w / 2 - 14, 0]], null, 2.4, true, C.RED);
      // la pastille : l'œil de celui qui l'a voulu. Il cligne.
      const px = -w / 2 + 78, wink = 1 - K.hump(t, T.wink, T.wink + 0.09, T.wink + 0.2, T.wink + 0.32); begin(8201);
      if (isBell) { blob(px, 0, 58, 58, C.RED, 6, 30); blob(px, 0, 46, 46, null, 2.4, 26); c.save(); c.translate(px, -30); c.rotate(0.3 * S((t - T.wink) * 14) * Math.exp(-Math.max(0, t - T.wink) * 4) * (t > T.wink ? 1 : 0)); begin(8203);
        shape([[-6, 0], [6, 0], [10, 12], [14, 32], [22, 45], [31, 53], [-31, 53], [-22, 45], [-14, 32], [-10, 12]], C.YELLOW, 3.6); blob(0, 59, 6, 6, '#fbf6ea', 2.6, 10); c.restore(); }
      else { blob(px, 0, 58, 58, '#1d1a23', 6, 30); blob(px, 0, 46, 46, null, 2.4, 26);
        begin(8202); almond(px, 0, 36, 21, '#d8392b', { open: wink * clamp((t - T.title - 0.2) / 0.2, 0, 1), slit: 1, lw: 0.9, lx: 0.5 * S(t * 1.7) }); }
      // les mots, lettre à lettre
      let x = px + 76 + (w / 2 - 30 - (px + 76) - tw) / 2; c.textAlign = 'left'; c.textBaseline = 'middle'; c.fillStyle = INK;
      for (let i = 0; i < TEXT.length; i++) { const kk = clamp((t - T.title - 0.14 - i * 0.013) / 0.12, 0, 1); c.globalAlpha = out * kk; c.fillText(TEXT[i], x, 4 - (1 - E.out3(kk)) * 14); x += c.measureText(TEXT[i]).width + sp; }
    });
    c.restore();
  }

  // ---------------------------------------------------------------- les héros : ce qu'ils font, et de quel côté ils regardent
  function heroPose(n, i, t, isBell) {
    if (isBell) {      // la Cloche : ils la regardent sonner, sursautent, suivent la Porte des yeux, puis haussent les épaules
      if (t < T.rumble + 0.2 + 0.05 * i) return { pose: M.pose(n, 'idle', t, i * 2) };
      if (t < T.rip + 0.03 * i) return { pose: M.pose(n, 'look', t, i * 2) };
      if (t < T.rip + 0.75 + 0.03 * i) { const k = seg(t, T.rip + 0.03 * i, T.rip + 0.55 + 0.03 * i); return { pose: M.pose(n, 'fall', t, (t - T.rip) * 9), dy: 46 * E.arc(clamp(k, 0, 1)) }; }
      return { pose: Object.assign(M.pose(n, 'idle', t, i * 2), t < T.title + 0.4 ? { look: [1, 0.1], blink: 0 } : {}) };
    }
    const opt_stare = window.PORTE_STARE || 'ready';
    if (t < T.rumble + 0.12 + 0.05 * i) return { pose: M.pose(n, 'idle', t, i * 2) };
    if (t < T.rip + 0.03 * i) return { pose: M.pose(n, 'look', t, i * 2) };
    if (t < T.rip + 0.75 + 0.03 * i) { const k = seg(t, T.rip + 0.03 * i, T.rip + 0.55 + 0.03 * i); return { pose: M.pose(n, 'fall', t, (t - T.rip) * 9), dy: 46 * E.arc(clamp(k, 0, 1)) }; }
    if (t < T.stare + 0.06 * i) return { pose: M.pose(n, 'look', t, i * 2) };
    // ils se dévisagent : d'abord deux par deux (0 avec 1, 2 avec 3), puis ceux du milieu entre eux
    // (un héros regarde vers la droite ; retourné, vers la gauche)
    const second = t >= T.swap + 0.05 * i, flip = second ? i >= 2 : i % 2 === 1, turn = K.beat(t, (second ? T.swap + 0.05 * i : T.stare + 0.06 * i), 0.22);
    return { pose: Object.assign(M.pose(n, opt_stare, t, i * 2), { look: [1, 0.1], blink: 0 }), flip, dy: 10 * turn };
  }

  // ---------------------------------------------------------------- le film
  window.FILMS = window.FILMS || {};
  window.FILMS.porte = { dur: T.end, fps: 24, draw(c, t, opt) {
    opt = opt || {}; I.setParty(opt); const H = I.HEROES, isBell = opt.cause === 'cloche';
    G.amp = 2.0; G.step = 16; G.lwk = 1.36; G.ctx = c; G.u = 1;
    const push = ss(T.title - 0.6, T.title + 0.5, t), focus = K.hump(t, T.eye - 0.2, T.th[0], T.gone - 0.2, T.sign + 0.3), up = isBell ? 0 : K.hump(t, T.rip, T.rip + 0.45, T.gone - 0.25, T.gone + 0.5), follow = isBell ? K.hump(t, T.rip + 0.1, T.rip + 0.7, T.gone - 0.1, T.gone + 0.6) : 0;
    V.kx = lerp(-0.26, -0.2, push); V.ky = lerp(0.5, 0.44, push);
    const cam = { x: lerp(lerp(-30, 170, focus) + 190 * follow, 100, push), y: lerp(60 + 150 * focus + 130 * up, 100, push), z: 430, zoom: lerp(lerp(0.565, 0.6, focus), 0.715, push) };
    const rm = K.hump(t, T.rumble, T.rumble + 0.25, T.th[0], T.th[0] + 0.35), s1 = CN.shake(t - T.rip, 10, 0.4), s2 = isBell ? [0, 0] : CN.shake(t - T.thud, 6, 0.35);
    const rk = isBell ? T.ring.reduce((a, r) => a + K.beat(t, r, 0.16), 0) * 1.6 : 2.2 * rm;
    cam.sx = rk * S(t * 47) + s1[0] * (isBell ? 0.6 : 1) + s2[0]; cam.sy = rk * S(t * 61) + s1[1] * (isBell ? 0.6 : 1) + s2[1];
    Bk.land(c, cam, {});
    const sp = [], ey = eyeY(t), d = t - T.rip;
    // la nuit autour de l'œil, sur la toile du fond (le centre suit l'œil ; 470 = ce qui sépare la toile de la Porte, en profondeur)
    const nightR = 400 * E.back(seg(t, T.eye + 0.15, T.eye + 0.7)) * (1 + 0.05 * S(t * 4)), wipe = !isBell && nightR > 6 && ey < 1500 ? { x: DOOR.x - V.kx * 470, y: ey - V.ky * 470, r: nightR, inv: true } : 'jour';
    for (let i = 0; i < 6; i++) {
      sp.push({ where: 'L', x: PW - i * 250, z: 990, h: D.BH, o: -1, pleat: 0, pw: [0, 250], draw: () => D.panel(i * 250, i * 250 + 250, wipe) });
      sp.push({ where: 'R', x: i * 250, z: 990, h: D.BH, o: -1, pleat: 0, pw: [0, 250], draw: () => D.panel(1500 + i * 250, 1750 + i * 250, wipe) });
    }
    for (let i = 0; i < 3; i++) {
      sp.push({ where: 'L', x: PW - i * 500, z: 740, h: 110, tip: 0, draw: () => D.clouds(500, 3 + i, 0) });
      sp.push({ where: 'R', x: i * 500, z: 740, h: 110, tip: 0, draw: () => D.clouds(500, 7 + i, 0) });
    }
    // le pli déchiré, puis le poteau qui se dresse à la place
    if (d > 0) sp.push({ where: 'R', x: DOOR.x, z: DOOR.z, h: 30, tip: 0, o: 1, draw: stub });
    const su = spring(t - T.sign); if (t > T.sign) sp.push({ where: 'R', x: DOOR.x, z: DOOR.z - 8, h: 400, tip: -HALF * (1 - su), o: 2, draw: () => at(0, 0, 0, 1.12, signpost) });
    // l'œil, les fils, la Porte
    sp.push({ where: 'W', x: DOOR.x, y: 0, z: DOOR.z, h: DOOR.h, o: 4, draw: () => rig(t, isBell) });
    // les héros
    H.forEach((n, i) => {
      const q = heroPose(n, i, t, isBell);
      sp.push({ where: 'L', x: HXS[i], z: HZ, h: 150, o: i, tip: 0, draw: () => { I.tab(n, HU); A.shadow(0, 4, 70, 0.14); M.draw(n, { x: 0, y: 0, u: HU, flip: q.flip, dy: q.dy }, q.pose); } });
    });
    Bk.draw(c, cam, { th: 0, sprites: sp, eye: 0, behind: () => Bk.tufts(cam, {}) });
    V.kx = 0; V.ky = 0;
    // l'ombre de l'œil sur toute la scène, tant qu'il est là (une ombre : jamais d'éclair)
    if (!isBell) CN.flash(c, '#15131a', 0.15 * ss(T.eye, T.eye + 0.5, t) * (1 - ss(T.rip + 0.4, T.gone, t)));
    caption(c, t, isBell);
    CN.flash(c, '#f1e7cf', ss(T.out, T.end - 0.05, t));
    CN.finish(c);
  } };
  // pour le son (son_porte.py)
  Po.times = () => T;
})();
