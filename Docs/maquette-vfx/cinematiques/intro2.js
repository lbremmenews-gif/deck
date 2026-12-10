// L'intro sans texte de Melchisedec, suite : la carte de l'étage, le Chef, la boule, les votes ;
// puis le combat, la vie rare et le Carole Hotel, la Nuit, le tribunal, la dernière Porte.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, A = CN.A, M = CN.M, E = CN.E, K = CN.K, I = CN.I, Bk = CN.Bk, V = CN.V;
  const INK = C.INK, CREAM = C.CREAM, RED = C.RED, GREEN = C.GREEN, BLUE = C.BLUE, YELLOW = C.YELLOW;
  const { clamp, lerp, seg, TAU, hash, begin, shape, line, blob, dot, mixc, rgba } = CN;
  const ss = K.ss, pop = K.pop, hump = K.hump, beat = K.beat, S = Math.sin, INF = 1e9;
  const T = I.T, BAR = I.BAR, BEAT = I.BEAT, HEROES = I.HEROES, HX = I.HX, GY = I.GY, U = I.U, SIGNE = I.SIGNE, flat = I.flat, heroRow = I.heroRow, headOf = I.headOf;
  const CRAYON = { snake: ['crayon_serpent', '#2b4f8f'], toad: ['crayon_crapaud', '#4f7d55'], rat: ['crayon_rat', '#c2412b'], owl: ['crayon_hibou', '#e0ac35'], fish: ['crayon_poisson', '#3f8f9a'], dog: ['crayon_chien', '#a5683a'] };
  // Les rôles tiennent à la place sur la page (I.HEROES[i]), pas au héros : la tablée change d'une partie à l'autre.
  const seat = n => HEROES.indexOf(n), CHEF1 = () => HEROES[3], CHEF2 = () => HEROES[2], JOUEUR = () => HEROES[1];
  // apparaît en surgissant à a, s'efface juste avant b
  const kk = (t, a, b) => pop(t, a, 0.24) * (1 - ss(b - 0.13, b, t));
  // une position qui passe par des repères [t, x, y]
  const along = (t, P) => { if (t <= P[0][0]) return [P[0][1], P[0][2]]; for (let i = 1; i < P.length; i++) if (t < P[i][0]) { const k = E.io2((t - P[i - 1][0]) / (P[i][0] - P[i - 1][0])); return [lerp(P[i - 1][1], P[i][1], k), lerp(P[i - 1][2], P[i][2], k)]; } const L = P[P.length - 1]; return [L[1], L[2]]; };
  // une bulle au-dessus d'un héros ; fn(bx, by) dessine dedans ; o.up : plus haut (au-dessus de la couronne)
  const bub = (n, k, fn, o) => { if (k <= 0.01) return; o = o || {}; const h = headOf(n), up = o.up || 0, w = o.w || 124, hh = o.h || 104, bx = h[0] + (o.dx || 0), by = h[1] - 62 - up - hh / 2 + 52; K.bubble(bx, by, w, hh, h[0], h[1] + 4 - up, { k, seed: 3400 + HEROES.indexOf(n), fill: o.fill }, () => fn(bx, by)); };
  const ARROW = { up: 0, right: Math.PI / 2, left: -Math.PI / 2, down: Math.PI };

  // ================================================================ la carte de l'étage
  const B = I.B = { x: 1075, y: 215, s: 104, n: 7 }, cell = (i, j) => K.cell(B, i, j);
  const tEl = T(12), tCr = T(13), tSee = T(14), tBall = T(15), tC1 = T(16), tSay1 = T(16.5), tPen1 = T(17) + 0.05, tV1 = T(18), tMv1 = T(19), tCd = T(19.5), tOut = T(21), tC2 = T(21.5) + 0.2, tSay2 = T(22) + 0.1, tPen2 = T(22) + 0.2, tOv = T(22) + 1.15, tLie = T(23), tLieEnd = T(24.25), tV2 = T(24.25) + 0.15, tMv2 = T(25), tF = T(25.5);
  const tG = T(32), tHo = T(33.5), tH = T(38), tN = tH + 1.35, tI = T(40.5);
  // les cases : k = ce qu'il y a dessus ; iv = [se retourne à, se recache à, « vue du seul Chef » jusqu'à]
  const TL = {
    '3,3': { k: 'depart', iv: [[T(10) + 0.9, INF, 0]] },
    '1,2': { k: 'hotel', iv: [[T(11), INF, 0]] }, '5,5': { k: 'hotel', iv: [[T(11) + 0.3, INF, 0]] },
    '3,2': { k: 'nuee', iv: [[tSee + 0.1, tMv1 + 0.15, INF], [tG + 1.3, INF, 0]] },
    '4,3': { k: 'nuee', iv: [[tSee + 0.18, INF, tMv1 + 0.3]] },
    '3,4': { k: 'epee', iv: [[tSee + 0.26, tMv1 + 0.15, INF]] },
    '2,3': { k: 'crane', iv: [[tSee + 0.34, tMv1 + 0.15, INF]] },
    '5,3': { k: 'cloche', iv: [[tMv1 + 0.5, tMv2 + 0.15, INF]] },
    '4,2': { k: 'epee', iv: [[tMv1 + 0.58, INF, tMv2 + 0.3]] },
    '4,4': { k: 'coffre', iv: [[tMv1 + 0.66, tMv2 + 0.15, INF]] },
    '2,2': { k: 'nuee', iv: [[tG + 1.65, INF, 0]] },
    '5,2': { k: 'porte', iv: [[tN, INF, 0]] },
  };
  const tileSt = (key, t) => { const q = TL[key]; let f = 0, chef = false; if (q) q.iv.forEach(v => { const k = ss(v[0], v[0] + 0.3, t) * (1 - ss(v[1], v[1] + 0.25, t)); if (k > f) { f = k; chef = t < v[2]; } }); return { f, chef, kind: q && q.k }; };
  // les pas de la table : [quand, vers quelle case]
  const HOPS = [[tMv1, 4, 3], [tMv2, 4, 2], [tG + 1.1, 3, 2], [tG + 1.45, 2, 2], [tG + 1.8, 1, 2], [tH + 0.3, 2, 2], [tH + 0.62, 3, 2], [tH + 0.94, 4, 2]];
  const pawnAt = I.pawnAt = function (t) {
    let c0 = [3, 3], steps = 0, dy = 0, pos = cell(3, 3), sq = 0; const seen = { '3,3': 1 };
    for (const h of HOPS) { const k = seg(t, h[0], h[0] + 0.3); if (k <= 0) break; const a = cell(c0[0], c0[1]), b = cell(h[1], h[2]), e = E.io2(k); pos = [lerp(a[0], b[0], e), lerp(a[1], b[1], e)]; steps += k; if (k < 1) { dy = Math.sin(k * Math.PI) * 50; break; } c0 = [h[1], h[2]]; seen[c0[0] + ',' + c0[1]] = 1; dy = 0; sq = beat(t, h[0] + 0.3, 0.18) * 0.22; }
    return { pos, dy, steps, cell: c0, sq, seen };
  };
  // le plateau. o.night (0..1), o.hl(i, j) → [force, couleur, pouls], o.over(pion) : ce qu'on trace au feutre
  function board(c, t, o) {
    o = o || {}; const kIn = pop(t, T(10) + 0.3, 0.45); if (kIn <= 0) return null;
    const cx = B.x + B.s * 3.5, cy = B.y + B.s * 3.5, pw = pawnAt(t), night = o.night || 0;
    c.save(); c.translate(cx, cy); c.scale(kIn, kIn); c.rotate((1 - kIn) * -0.1); c.translate(-cx, -cy);
    K.sheet(B, { col: mixc('#e6d9b8', '#77738f', night * 0.8) });
    for (let j = 0; j < 7; j++) for (let i = 0; i < 7; i++) {
      const key = i + ',' + j, st = tileSt(key, t), p = cell(i, j), here = pw.cell[0] === i && pw.cell[1] === j && pw.dy === 0, hl = o.hl ? o.hl(i, j) : null;
      K.tile(p[0], p[1], B.s, { face: st.f, icon: st.kind, chef: st.chef, dim: pw.seen[key] && !here, here: here && st.f > 0.5, seed: i * 7 + j, dark: night, hl: hl ? hl[0] : 0, hlCol: hl ? hl[1] : undefined, hlPulse: hl ? hl[2] : 0 });
    }
    if (o.over) o.over(pw);
    const pk = pop(t, T(10) + 1.25, 0.3); if (pk > 0) K.pawn(pw.pos[0], pw.pos[1] + B.s * 0.22, B.s, { dy: pw.dy + (1 - pk) * 240, sq: pw.sq });
    c.restore();
    // le compte des pas, en haut de la page : au huitième, la Nuit
    c.save(); c.globalAlpha = clamp(kIn, 0, 1); K.pips(1236, 104, 8, pw.steps, { night: o.nightFlip || 0, gap: 60 }); c.restore();
    return pw;
  }
  // le losange des cases à d pas de (ci, cj), tracé au feutre
  const dia = (ci, cj, d) => [[ci, cj - d], [ci + d, cj], [ci, cj + d], [ci - d, cj], [ci, cj - d]].map(q => cell(q[0], q[1]));
  const feutre = (pts, p, n) => { if (p <= 0) return null; K.pen(pts, p, INK, 15, 3700); return K.pen(pts, p, CRAYON[n][1], 9, 3700); };
  const crayon = (n, tip, k) => { if (!tip || k <= 0.01) return; K.pic(CRAYON[n][0], tip[0], tip[1], 118, { rot: Math.PI + 0.55, ax: 0.5, ay: 0.03, alpha: k }); };
  const OVER = [[4, 1], [5, 2], [6, 3], [5, 4], [4, 5]], WRONG = [[1, 1], [0, 2], [0, 4], [1, 5], [2, 6]];
  const D1 = dia(3, 3, 3), D2 = dia(4, 3, 2);

  // ---------------------------------------------------------------- D et E. La carte, le Chef, la boule, les votes
  const BL = { x: 480, y: 225, r: 115 };
  const VOTE1 = ['right', 'right', 'up', 'right'];       // le vote de chaque place ; pour le Chef, tous désignent la place 4, qui désigne la place 3
  function sceneMap(c, t) {
    const C1 = CHEF1(), C2 = CHEF2();
    flat(c); K.ground(64, 962, 720, 930);
    const lie = hump(t, tLie, tLie + 0.3, tLieEnd - 0.4, tLieEnd - 0.08);
    // ---- la page de droite : la carte
    const p1 = seg(t, tPen1, tPen1 + 1.35), p2 = seg(t, tPen2, tPen2 + 0.85), ov = ss(tOv, tOv + 0.25, t), wr = hump(t, tLie + 1.3, tLie + 1.5, tLieEnd - 0.5, tLieEnd - 0.2);
    let tip1 = null, tip2 = null;
    const pw = board(c, t, {
      hl: (i, j) => { if (wr > 0.01 && WRONG.some(q => q[0] === i && q[1] === j)) return [wr, '#d8392b', S(t * 14)]; if (ov > 0.01 && OVER.some(q => q[0] === i && q[1] === j)) return [ov * (1 - 0.75 * wr), YELLOW, S(t * 9)]; return null; },
      over: () => {
        tip1 = feutre(D1, p1, C1); tip2 = feutre(D2, p2, C2);
        // là où les deux losanges se croisent : la Porte est sur l'une de ces cases
        if (ov > 0.01) OVER.forEach((q, i) => { const p = cell(q[0], q[1]), a = ov * (1 - 0.8 * wr), pu = 0.5 + 0.5 * S(t * 7 + i); c.save(); c.globalAlpha = a * (0.42 + 0.2 * pu); c.fillStyle = YELLOW; c.fillRect(p[0] - 44, p[1] - 44, 88, 88); c.restore(); K.num('?', p[0], p[1], 62, { fill: '#fbf6ea', lw: 9, alpha: a, k: pop(t, tOv + 0.1 + i * 0.06, 0.25) }); });
      },
    });
    if (p1 > 0 && p1 < 1) crayon(C1, tip1, 1); if (p2 > 0 && p2 < 1) crayon(C2, tip2, 1);
    // le combat, quand le pion arrive sur la case à l'épée
    const fight = cell(4, 2); K.clash(fight[0], fight[1], 300, (t - (tMv2 + 0.32)) / 0.9);
    // ---- le regard du Chef : lui seul voit les cases autour
    const see = hump(t, tSee, tSee + 0.3, tBall - 0.35, tBall - 0.05);
    if (see > 0.01) { const e = headOf(C1), q = cell(3, 3); c.save(); c.globalAlpha = 0.3 * see; c.fillStyle = YELLOW; c.beginPath(); c.moveTo(e[0] + 30, e[1] + 62); c.lineTo(q[0] - 60, q[1] - 170); c.lineTo(q[0] - 60, q[1] + 170); c.closePath(); c.fill(); c.restore(); }
    // ---- la page de gauche
    const chef = t < tCr + 0.4 ? null : t < tOut ? C1 : t < tOut + 0.45 ? null : C2;
    const asleep = hump(t, tCd + 0.1, tCd + 0.5, tOut - 0.02, tOut + 0.06), ballOn = t > tBall - 0.1;
    const gaze = n => {
      if (t < tEl) return [1440, 560]; if (t < tCr + 0.4) return [480, 300 - 80]; if (t < tSee) return [HX[C1], 600]; if (t < tBall) return [1440, 560];
      if (t < tSay1) return [BL.x, BL.y]; if (t < tPen1) return n === C1 ? [300, 640] : [HX[C1], 600]; if (t < tV1) return [1440, 560]; if (t < tMv1 - 0.1) return [480, 560]; if (t < tCd) return [1440, 560];
      if (t < tOut) return t < T(20.25) ? [BL.x, BL.y] : [HX[C1], 600]; if (t < tOut + 0.5) return [lerp(HX[C1], HX[C2], seg(t, tOut, tOut + 0.45)), 420]; if (t < tSay2) return [BL.x, BL.y]; if (t < tPen2) return n === C2 ? [300, 640] : [HX[C2], 600];
      if (t < tLieEnd) return [1440, 560]; if (t < tV2 + 0.25) return [n === C1 ? 300 : 900, 640]; if (t < tMv2 - 0.1) return [480, 560]; return [1440, 520];
    };
    const cheerOwl = t > tCr + 0.35 && t < tCr + 1.25, found = hump(t, tOv + 0.1, tOv + 0.2, tLie - 0.25, tLie - 0.1) > 0.5;
    if (lie < 0.98) heroRow(t, (n, i) => {
      const h = headOf(n), g = gaze(n), look = [clamp((g[0] - h[0]) / 320, -1, 1), clamp((g[1] - h[1] - 40) / 320, -1, 1)];
      const cr = n === chef ? 1 : 0;
      if (n === C1 && cheerOwl) return { kind: 'cheer', ph: (t - tCr) * 13, crown: 1 };
      if (found) return { kind: 'cheer', ph: (t - tOv) * 13 + i, crown: cr };
      if (n === C1 && asleep > 0.3) return { kind: 'limp', crown: cr, pose: { dy: 3 * S(t * 2.2) } };
      if (t > T(20.25) && t < tOut && n !== C1) return { kind: 'idle', crown: cr, pose: { look, wide: true, lean: 0.07 * S(t * 16 + i) }, dx: 3 * S(t * 31 + i) };
      if (n === C1 && t >= tOut && t < tOut + 0.7) return { kind: 'idle', crown: 0, pose: { wide: true, look: [0, -1], dy: 18 * beat(t, tOut, 0.4) } };
      const lean = t > tSee && t < tBall && n !== C1 ? 0.1 * see : 0;
      return { kind: 'idle', crown: cr, pose: { look, lean } };
    });
    // la pensée de tous : où est la Porte ?
    const kTh = kk(t, T(11) + 0.75, tEl - 0.05);
    if (kTh > 0.01) { const h = headOf(C2); K.bubble(455, 360, 300, 210, h[0] - 30, h[1] - 6, { k: kTh, think: true, seed: 3390 }, () => { K.pic('etat_scelle', 405, 362, 136); K.num('?', 520, 356, 132, { fill: RED, lw: 0 }); }); }
    // l'élection : la couronne en l'air, chacun dit qui il veut pour Chef
    const kc = pop(t, tEl, 0.35) * (t < tCr ? 1 : 0), fl = seg(t, tCr, tCr + 0.4);
    if (kc > 0.01) K.pic('picto_couronne', 480, 300 + 8 * S(t * 3.2), 170 * kc, { rot: 0.06 * S(t * 2.2) });
    if (fl > 0 && fl < 1) { const s = I.crownSpot(C1), e = E.io2(fl); K.pic('picto_couronne', lerp(480, s[0], e), lerp(300, s[1], e) - 70 * Math.sin(fl * Math.PI), lerp(170, 111, e), { rot: -0.5 * Math.sin(fl * Math.PI) }); }
    HEROES.forEach((n, i) => bub(n, kk(t, tEl + 0.45 + i * 0.11, tCr - 0.02), (x, y) => K.pic(SIGNE[n === C1 ? C2 : C1], x, y, 82)));
    if (t > tCr + 0.4 && t < tCr + 0.9) { const s = I.crownSpot(C1), k = (t - tCr - 0.4) / 0.5; for (let i = 0; i < 6; i++) { const a = i / 6 * TAU + 0.4; begin(3760 + i); CN.spark(s[0] + Math.cos(a) * (40 + 90 * E.out3(k)), s[1] + Math.sin(a) * (30 + 70 * E.out3(k)), 15 * (1 - k), YELLOW, a); } }
    // les trois autres ne voient rien : un œil barré
    HEROES.forEach((n, i) => { if (n === C1) return; const h = headOf(n), k = kk(t, tSee + 0.3 + i * 0.07, tBall - 0.1); if (k <= 0.01) return; K.pic('picto_oeil', h[0], h[1] - 44, 78 * k); K.badge('non', h[0] + 34, h[1] - 18, 21, k); });
    // la boule de voyance
    if (ballOn) {
      const kb = pop(t, tBall, 0.5), by = BL.y - (1 - kb) * 420;
      const n1 = pop(t, tC1 + 0.05, 0.3) * (1 - ss(tCd - 0.35, tCd - 0.1, t)), n2 = pop(t, tC2 + 0.05, 0.3);
      const light = hump(t, tC1, tC1 + 0.06, tC1 + 0.14, tC1 + 0.5) + hump(t, tC2, tC2 + 0.06, tC2 + 0.14, tC2 + 0.5);
      const glow = Math.max(ss(tC1, tC1 + 0.3, t) * (1 - ss(tCd - 0.4, tCd, t)), ss(tC2, tC2 + 0.3, t));
      const cd = t > tCd && t < tOut + 0.3 ? 1 - seg(t, tCd, tOut) : undefined, buzz = hump(t, tOut - 0.05, tOut, tOut + 0.1, tOut + 0.45);
      K.ball(BL.x + (buzz > 0 ? 7 * S(t * 70) * buzz : 0), by, BL.r, { mist: t * 0.8, t, light, glow, num: n2 > 0.01 ? 2 : n1 > 0.01 ? 3 : undefined, numK: n2 > 0.01 ? n2 : n1, clock: cd === undefined ? undefined : Math.max(cd, 0.001), tint: buzz > 0.01 ? '#d8392b' : undefined, tintA: 0.5 * buzz });
      K.sparkle(BL.x, by, BL.r * 2.3, seg(t, tC1, tC1 + 0.5), 0.3); K.sparkle(BL.x, by, BL.r * 2.3, seg(t, tC2, tC2 + 0.5), 1.1);
    }
    // le Chef clique la boule : son curseur porte la couronne
    [[tC1, C1], [tC2, C2]].forEach(q => {
      const t0 = q[0], a = ss(t0 - 0.75, t0 - 0.55, t) * (1 - ss(t0 + 0.55, t0 + 0.8, t)); if (a <= 0.01 && !(t > t0 && t < t0 + 0.6)) return;
      const h = headOf(q[1]), p = along(t, [[t0 - 0.75, h[0] + 60, h[1] + 40], [t0 - 0.12, BL.x + 22, BL.y + 34], [t0 + 0.3, BL.x + 22, BL.y + 34], [t0 + 0.8, BL.x + 150, BL.y + 150]]);
      K.cursor(p[0], p[1], { press: beat(t, t0 - 0.05, 0.22), rip: seg(t, t0, t0 + 0.5), crown: true, alpha: a });
    });
    // les autres ne lisent pas la boule : le Chef leur dit le chiffre
    HEROES.forEach((n, i) => { if (n === C1) return; const h = headOf(n); K.mark('?', h[0], h[1] - 30, 70, kk(t, tC1 + 0.2 + i * 0.05, tSay1 + 0.1), RED); });
    const say = (n, num, k) => bub(n, k, (x, y) => { K.pic('etat_scelle', x - 40, y, 74); K.num(String(num), x + 34, y - 2, 84, { fill: INK, lw: 0 }); }, { up: 96, w: 176, h: 112 });
    say(C1, 3, kk(t, tSay1, tV1 - 0.05)); say(C2, 2, kk(t, tSay2, tLie - 0.1));
    // le vote de la direction : chacun montre où aller, la majorité l'emporte
    HEROES.forEach((n, i) => {
      const win = VOTE1[i] === 'right', k = kk(t, tV1 + 0.1 + i * 0.1, win ? tMv1 - 0.02 : tMv1 - 0.42), pu = win ? 1 + 0.16 * beat(t, tMv1 - 0.45, 0.3) : 1;
      bub(n, k * pu, (x, y) => K.pic('picto_fleche', x, y, 76, { rot: ARROW[VOTE1[i]] }), { up: n === chef ? 96 : 0 });
      bub(n, kk(t, tV2 + i * 0.08, tMv2 - 0.02), (x, y) => K.pic('picto_fleche', x, y, 76, { rot: ARROW.up }), { up: n === chef ? 96 : 0 });
    });
    // le décompte : le Chef dort, les autres s'agitent ; à zéro, la couronne saute sur un autre, au hasard
    if (asleep > 0.3) { const h = headOf(C1); for (let i = 0; i < 3; i++) K.zed(h[0] + 30, h[1] - 20, 54, ((t - tCd) * 0.75 + i / 3) % 1); }
    HEROES.forEach((n, i) => { if (n === C1) return; const h = headOf(n); K.mark('!', h[0], h[1] - 30, 72, kk(t, T(20.25) + i * 0.06, tOut + 0.1), RED); });
    const ho = seg(t, tOut, tOut + 0.45);
    if (ho > 0 && ho < 1) { const a = I.crownSpot(C1), b = I.crownSpot(C2), e = E.io2(ho); K.pic('picto_couronne', lerp(a[0], b[0], e), lerp(a[1], b[1], e) - 190 * Math.sin(ho * Math.PI), 111, { rot: -TAU * e }); }
    // ---- le Chef peut mentir : dans le noir, n'importe lequel des quatre lit « 2 » et annonce « 5 »
    if (lie > 0.01) {
      c.save(); c.globalAlpha = 0.96 * lie; c.fillStyle = '#17141d'; c.fillRect(0, 0, 960, 1080);
      const g = c.createRadialGradient(470, 640, 40, 470, 640, 430); g.addColorStop(0, 'rgba(120,52,60,0.85)'); g.addColorStop(1, 'rgba(120,52,60,0)'); c.fillStyle = g; c.fillRect(0, 160, 960, 920); c.restore();
      c.save(); c.globalAlpha = lie;
      K.ball(BL.x, BL.y, BL.r, { mist: t * 0.8, t, glow: 0.7, num: 2, numK: 1 + 0.14 * beat(t, tLie + 0.75, 0.4) });
      const nA = K.party[Math.floor(t * 6) % 4], pl = { x: 470, y: 868, u: 1.95 };
      K.anyone(pl.x, pl.y, pl.u, t, { rate: 6, horns: true, col: '#0c0a10' });
      const cp = M.local(pl, K.TOP[nA]); K.crownAt(cp[0], cp[1], 1.7, t, 1);
      [[150, 730], [262, 792], [846, 742]].forEach((q, i) => K.eyes(q[0], q[1], 17, { look: [i < 2 ? 0.9 : -0.9, -0.6], shut: ((t * 1.1 + i * 0.4) % 1.7) < 0.09 ? 1 : 0 }));
      K.bubble(742, 452, 196, 128, 610, 560, { k: pop(t, tLie + 0.8, 0.28), seed: 3440, fill: '#f6cfc4' }, () => { K.pic('etat_scelle', 700, 452, 82); K.num('5', 782, 450, 96, { fill: '#b22a1c', lw: 0 }); });
      c.restore();
    }
    K.gutter(c);
  }
  I.add(T(10), tF, sceneMap, true);

  // ================================================================ F. Le combat aux cartes
  const tHand = tF + 1.6, tArm = tF + 2.9, tAtk = tF + 4.4, tAll = tF + 6.0, tFoe = tF + 7.5, tHit = tFoe + 0.6, tAll2 = tF + 9.0, tWin = tF + 10.0;
  const FOE = [{ n: 'choriste', x: 1245 }, { n: 'clairon', x: 1625 }], FY = 470, FH = 400, FLY = 0.26;
  const CLS = { toad: ['crapaud', 'langue'], rat: ['rat', 'pickpocket'], owl: ['hibou', 'coup_d_aile'], snake: ['serpent', 'coup_de_croc'], fish: ['poisson', 'nageoire'], dog: ['chien', 'coup_de_patte'] };
  // Celui dont on voit la main (place 2) : ses vraies cartes de départ, avec leurs vrais chiffres, et les trois cartes offertes après la victoire.
  // (Le Crapaud tient cette place s'il est de la partie ; sinon le Poisson, sinon le Chien.)
  const KIT = {
    toad: { cls: 'crapaud', atk: ['langue', 5], arm: ['dos_rond', 6], win: [['gifle', 'picto_epee', 7], ['langue', 'picto_epee', 5], ['dos_rond', 'picto_bouclier', 6]] },
    fish: { cls: 'poisson', atk: ['nageoire', 5], arm: ['plongeon', 5], win: [['queue_de_poisson', 'picto_epee', 7], ['nageoire', 'picto_epee', 5], ['plongeon', 'picto_bouclier', 5]] },
    dog: { cls: 'chien', atk: ['coup_de_patte', 4], arm: ['en_boule', 7], win: [['sur_la_piste', 'picto_epee', 8], ['coup_de_patte', 'picto_epee', 4], ['en_boule', 'picto_bouclier', 7]] },
  };
  const kitOf = () => KIT[JOUEUR()] || KIT.toad;
  // De combien chacun avance quand il frappe : assez pour qu'on le voie partir, jamais au point de passer derrière son voisin.
  // Le Chien s'étire déjà de tout son long, le bocal du Poisson bascule ; le Serpent se détend à plat (sa tête ne doit pas finir cachée par le voisin) ;
  // le Poisson et le Chien sont plus larges que le Rat ou le Hibou : devant eux, on avance moins.
  // REACH : jusqu'où va son museau quand il frappe ; BACK : son dos au repos ; GAP : l'écart jusqu'au voisin de droite (ou jusqu'au pli du Livre).
  const REACH = { snake: 130, toad: 135, rat: 153, owl: 192, fish: 101, dog: 146 }, BACK = { snake: 95, toad: 106, rat: 110, owl: 110, fish: 88, dog: 88 }, GAP = [215, 220, 215, 168];
  const NEUF = n => n === 'fish' || n === 'dog';
  const lunge = (n, i) => { const nx = HEROES[i + 1]; if (n !== 'snake' && !NEUF(n) && !NEUF(nx)) return 44; return clamp(GAP[i] - REACH[n] - (nx ? BACK[nx] : 0) - 8, -45, 44); };
  // les coups : [quand, la place de celui qui frappe, sur quel ange, la vie qu'il lui reste]
  const HITS = [[tAtk, 1, 0, 0.58], [tAll, 2, 0, 0.3], [tAll + 0.16, 3, 0, 0], [tAll + 0.32, 0, 1, 0.66], [tAll2, 0, 1, 0.48], [tAll2 + 0.12, 1, 1, 0.32], [tAll2 + 0.24, 2, 1, 0.16], [tAll2 + 0.36, 3, 1, 0]];
  const impact = h => h[0] + (h[0] === tAtk ? 0.1 : FLY), ASH = [tAll + 0.16 + FLY + 0.12, tAll2 + 0.36 + FLY + 0.12];
  const HAND = [0, 1, 0, 1, 0], HP0 = i => [196 + i * 142, 262 + (i - 2) * (i - 2) * 5, (i - 2) * 0.045];      // la main : 0 = une attaque, 1 = une Armure
  const HURT = n => n === JOUEUR() ? 0.82 : 0.5;          // la vie qu'il reste à chacun après le coup de l'ange : l'Armure a presque tout pris
  const hpBars = I.hpBars = function (t, val, o) { o = o || {}; HEROES.forEach((n, i) => { const h = headOf(n), k = o.k === undefined ? 1 : o.k; if (k <= 0.01) return; G.ctx.save(); G.ctx.globalAlpha *= clamp(k, 0, 1); K.hp(h[0] + 4, h[1] - 30 - (o.up && o.up[n] || 0), 124, val(n), { h: 20, seed: i, flash: o.flash ? o.flash(n) : 0, gain: o.gain ? o.gain(n) : 0, shield: o.shield && o.shield[n] !== undefined ? o.shield[n][0] : undefined, shieldK: o.shield && o.shield[n] !== undefined ? o.shield[n][1] : undefined }); G.ctx.restore(); }); };
  // le coup du Poisson : trois gouttes giclent de son bocal, passent le pli du Livre et s'écrasent sur l'ange
  function jet(c, t) {
    const a = [HX[JOUEUR()] + 102 + lunge(JOUEUR(), 1), GY - 118], b = [FOE[0].x - 40, FY + 20];
    for (let j = 0; j < 3; j++) {
      const k = (t - (tAtk - 0.04 + j * 0.035)) / 0.15; if (k <= 0 || k >= 1) continue;
      const x = lerp(a[0], b[0] + (j - 1) * 34, k), y = lerp(a[1], b[1] + (j - 1) * 46, k) - (150 + 30 * j) * Math.sin(k * Math.PI), r = 26 - 4 * j, ang = Math.atan2(lerp(a[1], b[1], 1) - a[1] - (150 + 30 * j) * Math.PI * Math.cos(k * Math.PI), b[0] - a[0]);
      c.save(); c.translate(x, y); c.rotate(ang); begin(3840 + j); shape([[-r * 2.3, 0], [-r * 0.5, -r * 0.92], [r * 0.7, -r * 0.7], [r, 0], [r * 0.7, r * 0.7], [-r * 0.5, r * 0.92]], '#7cc4cf', 4.5); blob(r * 0.25, -r * 0.3, r * 0.26, r * 0.2, '#f1fbfc', 0, 8); c.restore();
    }
    const s = (t - (tAtk + 0.1)) / 0.42; if (s > 0 && s < 1) { c.save(); c.globalAlpha = 1 - s * s; for (let j = 0; j < 9; j++) { const an = -Math.PI * 0.5 + (j - 4) * 0.42, r = 46 + 150 * E.out3(s), g = 150 * s * s; begin(3850 + j); blob(b[0] + Math.cos(an) * r, b[1] + 20 + Math.sin(an) * r * 0.9 + g, 12 * (1 - 0.5 * s), 15 * (1 - 0.5 * s), '#7cc4cf', 3.5, 10); } c.restore(); }
  }
  // le coup du Chien : sa patte se pose sur l'ange (comme on demande à sortir), et y laisse trois griffures
  function patte(c, t) {
    const b = [FOE[0].x - 6, FY + 14], d = t - (tAtk + 0.08); if (d <= 0 || d >= 0.62) return;
    const k = clamp(d / 0.12, 0, 1), sc = (1.5 - 0.5 * E.out3(k)) * 1.25, al = 1 - ss(0.36, 0.62, d);
    c.save(); c.globalAlpha = al; c.translate(b[0], b[1]); c.rotate(-0.22); c.scale(sc, sc);
    begin(3860); blob(0, 34, 62, 50, '#a5683a', 5.5, 26);
    [[-70, -34, 0.3], [-26, -66, 0.1], [26, -66, -0.1], [70, -34, -0.3]].forEach((q, j) => { begin(3861 + j); c.save(); c.translate(q[0], q[1]); c.rotate(q[2]); blob(0, 0, 21, 28, '#a5683a', 5, 16); c.restore(); });
    c.restore();
    const g = clamp((d - 0.1) / 0.1, 0, 1); if (g > 0) { c.save(); c.globalAlpha = al; c.lineCap = 'round'; [-1, 0, 1].forEach(j => { const x0 = b[0] + 64 + j * 44, y0 = b[1] - 150, x1 = lerp(x0, x0 - 96, g), y1 = lerp(y0, y0 + 300, g); [[INK, 15], ['#fbf6ea', 7]].forEach(q => { c.strokeStyle = q[0]; c.lineWidth = q[1]; c.beginPath(); c.moveTo(x0, y0); c.lineTo(x1, y1); c.stroke(); }); }); c.restore(); }
  }
  function sceneFight(c, t) {
    const P = JOUEUR(), kit = kitOf();
    flat(c); K.ground(64, 962, 720, 930); K.cloudGround(1010, 1858, 684, 760, 3070);
    const strike = n => { let k = 0; HITS.forEach(h => { if (HEROES[h[1]] === n) k = Math.max(k, hump(t, h[0] - 0.07, h[0], h[0] + 0.22, h[0] + 0.36)); }); return k; };
    // ---- les anges : leur carte, leur vie, ce qu'ils vont faire
    FOE.forEach((f, i) => {
      const kIn = pop(t, tF + 0.35 + i * 0.16, 0.4); if (kIn <= 0) return;
      let hp = 1, shake = 0, flash = 0; HITS.forEach(h => { if (h[2] !== i) return; const ti = impact(h); hp = lerp(hp, h[3], ss(ti, ti + 0.2, t)); shake += beat(t, ti, 0.3); if (t >= ti && t < ti + 0.22) flash = Math.max(flash, 1 - (t - ti) / 0.22); });
      const ash = seg(t, ASH[i], ASH[i] + 0.8), atk = i === 1 ? seg(t, tFoe, tFoe + 0.95) : 0, lunge = i === 1 ? -84 * beat(t, tFoe + 0.36, 0.5) : 0;
      if (ash < 1) {
        c.save(); c.translate(f.x, FY + FH / 2); c.scale(kIn, kIn); c.translate(-f.x, -FY - FH / 2);
        K.tarot(f.n, f.x + 11 * S(t * 75) * shake + lunge, FY, FH, atk > 0 && atk < 1 ? { time: t, atk: 0.12 + 0.8 * atk } : { time: t, flash: 0.75 * flash, ash });
        c.restore();
      }
      const kb = kIn * (1 - ss(ASH[i] + 0.1, ASH[i] + 0.4, t)); if (kb > 0.01) { c.save(); c.globalAlpha = clamp(kb, 0, 1); K.hp(f.x, 724, 210, hp, { h: 24, seed: 20 + i, flash: flash * 0.6 }); c.restore(); }
      K.intent(f.x, 208, 112 * (1 + (i === 1 ? 0.2 * beat(t, tFoe - 0.25, 0.5) : 0)), 6, { k: kk(t, tF + 1.0 + i * 0.14, i === 0 ? ASH[0] + 0.1 : tHit + 0.35) });
    });
    // ---- les héros, leur vie au-dessus de la tête ; l'Armure du Crapaud encaisse le coup
    const hurt = ss(tHit, tHit + 0.25, t), flinch = hump(t, tHit, tHit + 0.05, tHit + 0.3, tHit + 0.55);
    heroRow(t, (n, i) => {
      if (t > tWin) return { kind: 'cheer', ph: (t - tWin) * 13 + i * 1.3 };
      const st = strike(n); if (st > 0.5) return { kind: 'strike', dx: lunge(n, i) * st };
      if (flinch > 0.3 && n !== P) return { kind: 'fall', dx: -20 * flinch + 5 * S(t * 60) * flinch };
      return { kind: t < tF + 0.5 ? 'idle' : 'ready', pose: t < tF + 0.5 ? { look: [1, -0.2] } : {} };
    });
    const shK = pop(t, tArm + 0.14, 0.3) * (1 - ss(tHit + 0.08, tHit + 0.3, t));
    hpBars(t, n => lerp(1, HURT(n), hurt), { k: pop(t, tF + 0.6, 0.3), flash: n => n === P ? 0 : flinch, shield: { [P]: [kit.arm[1], shK] } });
    // le coup de l'ange : une onde part de sa trompe et s'abat sur tous ; sur le Crapaud, l'écu tient bon
    for (let i = 0; i < 3; i++) { const k = seg(t, tFoe + 0.3 + i * 0.07, tHit + 0.04 + i * 0.07); if (k <= 0 || k >= 1) continue; const x = lerp(1500, 330, E.in2(k)), R = 250; c.save(); c.globalAlpha = Math.min(1, k * 5) * (1 - k * k * 0.6); c.lineCap = 'round'; [[INK, 17], ['#d8392b', 9]].forEach(q => { c.strokeStyle = q[0]; c.lineWidth = q[1]; c.beginPath(); c.arc(x + R, 640, R, Math.PI - 0.62, Math.PI + 0.62); c.stroke(); }); c.restore(); }
    if (t > tHit - 0.02 && t < tHit + 0.42) { const k = (t - tHit) / 0.42; HEROES.forEach((n, i) => { const h = headOf(n); c.save(); c.globalAlpha = 1 - k * k; begin(3800 + i); if (n === P) { K.pic('ecu_armure', h[0] + 6, h[1] + 96, 150 * (1 + 0.5 * E.out3(k))); } else CN.bang(h[0] + 6, h[1] + 100, 54 + 60 * E.out3(k), '#d8392b', 8, 0.3 + i, 4); c.restore(); }); }
    // ---- la main du Crapaud : cinq cartes, trois d'énergie
    const cur = along(t, [[tArm - 1.0, 560, 520], [tArm - 0.5, HP0(1)[0] + 18, HP0(1)[1] + 30], [tArm - 0.3, HP0(1)[0] + 18, HP0(1)[1] + 30], [tArm, 410, 664], [tArm + 0.4, 410, 664], [tAtk - 0.85, HP0(2)[0] + 18, HP0(2)[1] + 30], [tAtk - 0.6, HP0(2)[0] + 18, HP0(2)[1] + 30], [tAtk - 0.03, 1212, 500], [tAtk + 0.6, 1212, 500]]);
    const handOut = ss(tFoe - 0.5, tFoe - 0.2, t);
    HAND.forEach((kind, i) => {
      const art = kind ? kit.arm[0] : kit.atk[0];
      const k0 = seg(t, tHand + i * 0.05, tHand + i * 0.05 + 0.4); if (k0 <= 0) return; const P = HP0(i), e = E.out3(k0);
      let x = lerp(380, P[0], e), y = lerp(650, P[1], e) + handOut * 60, sc = lerp(0.2, 1, e), rot = P[2] * e, al = 1 - handOut, glow = 0;
      const tp = i === 1 ? tArm : i === 2 ? tAtk : null, grab = tp === null ? 0 : (i === 1 ? 0.3 : 0.6);
      if (tp !== null) { const lift = ss(tp - grab - 0.14, tp - grab, t); glow = lift * (t < tp ? 1 : 0); y -= 24 * lift * (t < tp - grab ? 1 : 0); if (t >= tp - grab) { x = cur[0] - 18; y = cur[1] - 30; rot = 0; sc = lerp(1, 0.78, ss(tp - grab, tp, t)); } if (t >= tp) { const q = seg(t, tp, tp + 0.14); sc *= 1 - q; al *= 1 - q; } }
      if (al <= 0.01 || sc <= 0.01) return;
      K.card(kit.cls, art, x, y, 214 * sc, { cost: 1, picto: kind ? 'picto_bouclier' : 'picto_epee', val: kind ? kit.arm[1] : kit.atk[1], rot, alpha: al, glow });
    });
    const en = t < tArm ? 3 : t < tAtk ? 2 : 1, ek = pop(t, tHand + 0.2, 0.3) * (1 - handOut);
    if (ek > 0.01) { c.save(); c.globalAlpha = clamp(ek, 0, 1); K.energy(888, 268, 116 * (1 + 0.16 * (beat(t, tArm, 0.3) + beat(t, tAtk, 0.3))), en); c.restore(); }
    // son coup : la langue du Crapaud claque sur l'ange ; le Poisson l'asperge de trois gouttes ; le Chien y pose la patte
    const lk = hump(t, tAtk, tAtk + 0.1, tAtk + 0.16, tAtk + 0.3);
    if (P === 'fish') jet(c, t); else if (P === 'dog') patte(c, t);
    else if (lk > 0.01) { const a = [HX[P] + 27 + lunge(P, 1), 748], b = [FOE[0].x - 30, FY + 30], q = [lerp(a[0], b[0], lk), lerp(a[1], b[1], lk)]; c.save(); c.lineCap = 'round'; c.strokeStyle = INK; c.lineWidth = 24; c.beginPath(); c.moveTo(a[0], a[1]); c.lineTo(q[0], q[1]); c.stroke(); c.strokeStyle = '#d8392b'; c.lineWidth = 14; c.beginPath(); c.moveTo(a[0], a[1]); c.lineTo(q[0], q[1]); c.stroke(); c.restore(); }
    // les cartes que les autres jouent en même temps : elles filent sur les anges
    HITS.forEach((h, j) => {
      const f = FOE[h[2]], ti = impact(h), tgt = [f.x - 20 + 40 * hash(j, 3, 1), FY - 20 + 90 * hash(j, 5, 2)];
      if (h[0] !== tAtk && t > h[0] && t < ti) { const k = (t - h[0]) / FLY, a = headOf(HEROES[h[1]]), cl = CLS[HEROES[h[1]]]; K.card(cl[0], cl[1], lerp(a[0] + 40, tgt[0], k), lerp(a[1] + 60, tgt[1], k) - 90 * Math.sin(k * Math.PI), 128, { rot: k * 7, cost: 1, shadow: 0 }); }
      if (t >= ti && t < ti + 0.3) { const k = (t - ti) / 0.3; c.save(); c.globalAlpha = 1 - k * k; begin(3820 + j); CN.bang(tgt[0], tgt[1], 60 + 90 * E.out3(k), j % 2 ? '#fbf6ea' : YELLOW, 9, j, 4.5); c.restore(); }
    });
    { const k = seg(t, tAtk + 0.1, tAtk + 0.95); if (k > 0 && k < 1) K.num(String(kit.atk[1]), FOE[0].x + 96, FY - 150 - 90 * E.out2(k), 104, { fill: '#fbf6ea', alpha: 1 - k * k * k, k: 0.6 + 0.4 * E.back2(Math.min(1, k * 4)) }); }
    // le curseur du joueur
    const ca = ss(tArm - 1.0, tArm - 0.8, t) * (1 - ss(tAtk + 0.25, tAtk + 0.5, t));
    if (ca > 0.01) K.cursor(cur[0], cur[1], { press: Math.max(hump(t, tArm - 0.34, tArm - 0.28, tArm - 0.04, tArm + 0.04), hump(t, tAtk - 0.64, tAtk - 0.58, tAtk - 0.06, tAtk + 0.02)), alpha: ca });
    // ---- la victoire : trois cartes à gagner, on en choisit une, elle rejoint la pioche
    const tPick = tWin + 0.9;
    kit.win.forEach((q, i) => {
      const k = pop(t, tWin + 0.12 + i * 0.09, 0.34); if (k <= 0) return; const x0 = [1245, 1435, 1625][i];
      if (i === 0) { const fl = E.io2(seg(t, tPick + 0.08, tPick + 0.55)); if (fl >= 1) return; K.card(kit.cls, q[0], lerp(x0, 878, fl), lerp(FY, 300, fl) - 120 * Math.sin(fl * Math.PI), 320 * k * lerp(1, 0.42, fl), { cost: 1, picto: q[1], val: q[2], rot: -fl * TAU, glow: ss(tPick - 0.12, tPick, t) * (1 - fl) }); }
      else K.card(kit.cls, q[0], x0, FY + 40 * ss(tPick + 0.05, tPick + 0.35, t), 320 * k, { cost: 1, picto: q[1], val: q[2], alpha: 1 - ss(tPick + 0.05, tPick + 0.35, t) });
    });
    const pk = pop(t, tWin + 0.3, 0.3); if (pk > 0.01) { K.pic('pile_pioche', 878, 300, 190 * pk * (1 + 0.14 * beat(t, tPick + 0.55, 0.3))); K.mark('+', 800, 212, 96, kk(t, tPick + 0.5, tG + 0.4), YELLOW); }
    const cu2 = along(t, [[tWin + 0.3, 1500, 760], [tPick - 0.1, 1268, 520], [tPick + 0.5, 1268, 520]]), ca2 = ss(tWin + 0.3, tWin + 0.5, t) * (1 - ss(tPick + 0.2, tPick + 0.45, t));
    if (ca2 > 0.01) K.cursor(cu2[0], cu2[1], { press: beat(t, tPick - 0.06, 0.2), rip: seg(t, tPick, tPick + 0.4), alpha: ca2 });
    K.gutter(c);
  }
  I.add(tF, tG, sceneFight, true);

  // ================================================================ G. La vie est rare : après le combat, elle ne revient pas. Le Carole Hotel
  const HOTEL = cell(1, 2);
  function sceneHurt(c, t) {
    flat(c); K.ground(64, 962, 720, 930);
    const call = ss(tG + 0.55, tG + 0.8, t);
    const pw = board(c, t, { hl: (i, j) => i === 1 && j === 2 ? [call, YELLOW, S(t * 9)] : null, over: () => { feutre(D1, 1, CHEF1()); feutre(D2, 1, CHEF2()); } });
    for (let i = 0; i < 4; i++) K.heartUp(HOTEL[0] + (i - 1.5) * 16, HOTEL[1] - 20, 58, ((t - tG - 0.55) * 0.9 + i * 0.27) % 1 * (t > tG + 0.55 ? 1 : 0));
    const walk = t > tG + 1.05 && t < tG + 2.2;
    heroRow(t, (n, i) => ({ kind: 'limp', pose: { look: [1, -0.1] }, dx: walk ? 2 * S(t * 12 + i) : 0 }));
    hpBars(t, n => HURT(n), { flash: n => 0.35 + 0.35 * S(t * 8) });
    // pas de soin après un combat : le cœur barré
    const kx = kk(t, tG + 0.3, tG + 1.15); if (kx > 0.01) { K.pic('picto_coeur', 480, 330, 190 * kx); K.badge('non', 548, 392, 46, kx); }
    HEROES.forEach((n, i) => bub(n, kk(t, tG + 0.62 + i * 0.07, tG + 1.12), (x, y) => K.pic('picto_fleche', x, y, 76, { rot: ARROW.left }), { up: 34 }));
    K.gutter(c);
  }
  I.add(tG, tHo, sceneHurt, true);

  // la façade du Carole Hotel, sur la page de droite : k = elle se dresse ; lit = ses fenêtres ; ring = la sonnette vient de sonner
  function facade(c, t, k, o) {
    if (k <= 0.01) return; c.save(); c.translate(1450, 905); c.scale(1, k); c.translate(-1450, -905);
    begin(3900); shape([[1200, 905], [1188, 300], [1700, 286], [1712, 905]], '#efe4c8', 6);
    shape([[1166, 304], [1174, 262], [1722, 246], [1732, 290]], '#45424d', 5);
    line([[1236, 262], [1236, 232]], 6, INK, 0.2); line([[1664, 250], [1664, 222]], 6, INK, 0.2);
    // les fenêtres : des volets de travers, quelqu'un qui regarde
    [[1290, 400], [1450, 400], [1610, 400], [1290, 560], [1450, 560], [1610, 560]].forEach((w, i) => {
      begin(3910 + i); const lit = o.lit(i);
      shape([[w[0] - 48, w[1] - 56], [w[0] + 48, w[1] - 58], [w[0] + 50, w[1] + 56], [w[0] - 50, w[1] + 54]], mixc('#2b2833', '#e0ac35', lit), 4.5);
      line([[w[0], w[1] - 56], [w[0], w[1] + 54]], 3, INK, 0.3); line([[w[0] - 48, w[1]], [w[0] + 48, w[1] - 1]], 3, INK, 0.3);
      if (i === 5 && lit < 0.5) K.eyes(w[0] + 14, w[1] + 22, 8, { look: [-0.8, 0.5], shut: ((t * 0.9) % 2.3) < 0.1 ? 1 : 0 });
      if (i === 3) shape([[w[0] - 58, w[1] - 50], [w[0] - 30, w[1] - 62], [w[0] - 14, w[1] + 40], [w[0] - 46, w[1] + 58]], '#c2412b', 3.5);
    });
    begin(3930); line([[1206, 520], [1250, 548], [1232, 600]], 2.4, INK, 0.5); line([[1700, 640], [1668, 668], [1690, 700]], 2.4, INK, 0.5);
    // l'entrée, puis le guichet où la Taupe attend derrière sa sonnette
    K.door(1300, 905, 196, { seed: 7, open: 0.5, glow: o.warm || 0 });
    begin(3940); shape([[1420, 690], [1692, 686], [1694, 804], [1418, 806]], '#2b2833', 5);
    c.save(); c.beginPath(); c.rect(1424, 660, 264, 142); c.clip(); A.taupe(1578, 850, 1.18, Object.assign({ flip: true, noCane: true, smile: true }, o.taupe || {})); c.restore();
    begin(3950); shape([[1404, 800], [1706, 796], [1708, 905], [1406, 905]], '#c2412b', 5); shape([[1396, 786], [1714, 782], [1716, 808], [1398, 812]], '#efe4c8', 4.5);
    line([[1440, 846], [1672, 842]], 3, '#efe4c8', 0.4);
    K.pic(o.ring > 0.01 ? 'hotel_sonnette_sonnee' : 'hotel_sonnette', 1478, 762 + 5 * (o.ring || 0), 62);
    c.restore();
    // l'enseigne, qui grince
    const ks = pop(t, tHo + 0.55, 0.4); if (ks > 0.01) K.pic('hotel_enseigne', 1450, 196 - (1 - ks) * 120, 118, { rot: 0.025 * S(t * 2.1) + (1 - ks) * 0.2, alpha: clamp(ks * 2, 0, 1) });
  }
  const tBell = tHo + 1.5, tHeal = tHo + 2.0, tSleep = tHo + 3.0, tWake = tHo + 4.7, tKey = tHo + 4.95, tPay = tHo + 5.9, tHeal2 = tHo + 6.4;
  function sceneHotel(c, t) {
    flat(c); K.ground(64, 962, 720, 930); K.cloudGround(1010, 1858, 900, 962, 3090);
    const sleep = hump(t, tSleep, tSleep + 0.4, tWake - 0.3, tWake), ring = beat(t, tBell, 0.5);
    facade(c, t, pop(t, tHo + 0.3, 0.5), { lit: i => (i === 1 || i === 4 ? 0.9 : i === 2 ? 0.55 + 0.4 * S(t * 23) * (S(t * 3.1) > 0.6 ? 1 : 0) : 0) * (1 - 0.85 * sleep), warm: 0.8, ring, taupe: { head: 0.1 * S(t * 2.4), hand: t > tKey ? [46, -80] : undefined } });
    if (ring > 0.01) for (let i = 0; i < 5; i++) { const a = -Math.PI / 2 + (i - 2) * 0.5, r = 50 + 46 * ring; begin(3960 + i); line([[1478 + Math.cos(a) * r, 742 + Math.sin(a) * r], [1478 + Math.cos(a) * (r + 22), 742 + Math.sin(a) * (r + 22)]], 5, INK, 0.2); }
    // la nuit de repos : la lune, tout le monde dort
    const km = pop(t, tSleep + 0.1, 0.4) * (1 - ss(tWake - 0.25, tWake, t)); if (km > 0.01) K.pic('etat_ombre', 1100, 220, 130 * km, { rot: -0.3 });
    const g1 = ss(tHeal + 0.35, tHeal + 0.7, t), g2 = ss(tHeal2 + 0.3, tHeal2 + 0.65, t), happy = t > tHeal2 + 0.5;
    heroRow(t, (n, i) => {
      if (happy) return { kind: 'cheer', ph: (t - tHeal2) * 13 + i * 1.3 };
      if (sleep > 0.4) return { kind: 'sit', pose: { blink: 1, shut: true, dy: (n === 'rat' ? -27 : 0) + 3 * S(t * 2 + i) } };
      return { kind: g1 > 0.5 ? 'idle' : 'limp', pose: { look: [1, -0.15] } };
    });
    hpBars(t, n => Math.min(1, HURT(n) + 0.3 * g1 + 0.2 * g2), { gain: n => beat(t, tHeal + 0.35, 0.7) + beat(t, tHeal2 + 0.3, 0.7), up: { rat: sleep * -40 } });
    // les cœurs du soin offert à l'arrivée, puis ceux de la nuit payée : ils partent de l'hôtel
    [[tHeal, 1], [tHeal2, 2]].forEach(q => HEROES.forEach((n, i) => { const k = seg(t, q[0] + i * 0.06, q[0] + 0.5 + i * 0.06); if (k <= 0 || k >= 1) return; const h = headOf(n), e = E.io2(k); K.pic('picto_coeur', lerp(1300, h[0], e), lerp(800, h[1] + 60, e) - 170 * Math.sin(k * Math.PI), 64 * (0.7 + 0.5 * Math.sin(k * Math.PI))); }));
    if (sleep > 0.4) HEROES.forEach((n, i) => { const h = headOf(n); for (let j = 0; j < 2; j++) K.zed(h[0] + 26, h[1] + 30, 50, ((t - tSleep) * 0.7 + j / 2 + i * 0.21) % 1); });
    // « une nuit de plus » : la clé de la chambre a un prix ; on paie, la vie remonte encore
    const kb = kk(t, tKey, tPay + 0.45);
    K.bubble(1262, 600, 250, 170, 1416, 716, { k: kb, seed: 3470 }, () => { K.pic('cle_chambre', 1206, 600, 128, { rot: 0.1 * S(t * 3) }); K.pic('etiquette_prix_ok', 1316, 604, 62); K.num('50', 1310, 603, 44, { fill: INK, lw: 0 }); });
    for (let i = 0; i < 5; i++) { const k = seg(t, tPay + i * 0.06, tPay + 0.42 + i * 0.06); if (k <= 0 || k >= 1) continue; const a = headOf(HEROES[i % 4]), e = E.io2(k); begin(3980 + i); blob(lerp(a[0], 1560, e), lerp(a[1] + 80, 770, e) - 150 * Math.sin(k * Math.PI), 17, 17, YELLOW, 4, 14); }
    const cu = along(t, [[tBell - 0.7, 1150, 960], [tBell - 0.08, 1492, 772], [tBell + 0.5, 1492, 772], [tBell + 1.0, 1380, 980], [tPay - 0.75, 1380, 980], [tPay - 0.1, 1226, 622], [tPay + 0.5, 1226, 622]]);
    const ca = Math.max(hump(t, tBell - 0.7, tBell - 0.5, tBell + 0.5, tBell + 0.8), hump(t, tPay - 0.75, tPay - 0.55, tPay + 0.3, tPay + 0.5));
    if (ca > 0.01) K.cursor(cu[0], cu[1], { press: beat(t, tBell - 0.06, 0.2) + beat(t, tPay - 0.06, 0.2), rip: t < tBell + 0.6 ? seg(t, tBell, tBell + 0.45) : seg(t, tPay, tPay + 0.45), alpha: ca });
    K.gutter(c);
  }
  I.add(tHo, tH, sceneHotel, true);

  // ================================================================ H. La Nuit : au huitième pas, le gardien de la Porte vient à vous, plus fort
  function sceneNight(c, t) {
    const night = ss(tN - 0.1, tN + 0.5, t);
    flat(c); K.ground(64, 962, 720, 930);
    const DOOR = cell(5, 2), PWN = cell(4, 2), out = E.io2(seg(t, tN + 0.5, tN + 0.9)), grow = ss(tN + 0.9, tN + 1.4, t), go = E.in2(seg(t, tN + 1.5, tN + 1.85));
    board(c, t, { night, nightFlip: ss(tN - 0.1, tN + 0.3, t), over: () => { feutre(D1, 1, CHEF1()); feutre(D2, 1, CHEF2()); } });
    heroRow(t, (n, i) => night > 0.5 ? { kind: 'idle', pose: { wide: true, look: [1, -0.3], lean: -0.08 }, dx: 3 * S(t * 40 + i) * (t > tN + 1.4 ? 1 : 0) } : { kind: 'walk', ph: t * 9 + i, pose: { look: [1, -0.1] } });
    HEROES.forEach((n, i) => { const h = headOf(n); K.mark('!', h[0], h[1] - 30, 72, kk(t, tN + 0.6 + i * 0.06, tI + 0.4), RED); });
    // la nuit tombe sur les deux pages
    if (night > 0.01) { c.save(); c.globalCompositeOperation = 'multiply'; c.fillStyle = mixc('#ffffff', '#6f6aa8', night); c.fillRect(0, 0, 1920, 1080); c.restore(); }
    // le gardien sort de la Porte, enfle, et fond sur la table
    if (out > 0) {
      const gx = lerp(lerp(DOOR[0], DOOR[0] + 40, out), PWN[0], go), gy = lerp(lerp(DOOR[1], DOOR[1] - 250, out), PWN[1] - 60, go), h = lerp(40, 250, out) * (1 + 0.36 * grow) * (1 - 0.3 * go);
      K.tarot('roue', gx, gy, h, { time: t, rot: 0.06 * S(t * 5) + go * -0.3 });
      const kp = kk(t, tN + 0.95, tN + 1.5); K.mark('+', gx + h * 0.42, gy - h * 0.42, 110, kp, '#d8392b');
      if (out >= 1 && go <= 0) K.hp(gx, gy + h * 0.6, 150 + 90 * grow, 1, { h: 22, seed: 30, gain: beat(t, tN + 0.95, 0.5) });
    }
    K.clash(PWN[0], PWN[1], 330, (t - (tN + 1.85)) / 0.9);
    K.gutter(c);
  }
  I.add(tH, tI, sceneNight, true);

  // ================================================================ I. Le tribunal : chacun vote pour désigner le possédé
  const tJ = T(44.5), tK = T(46.5), tBal = tI + 1.0, tUrn = tI + 2.3, tVa = tI + 3.7, tVb = tI + 5.2;
  const ACCUSE = [1, 3, 0, 2];         // qui chacun soupçonne : la place de l'accusé, pour chaque place
  // n'importe lequel des quatre, sur son socle : cornes (c'était lui) ou auréole (ce n'était pas lui)
  function verdict(c, t, x, k, guilty) {
    if (k <= 0.01) return; const nA = K.party[Math.floor(t * 6) % 4], pl = { x: x - 8, y: 618, u: 1.6 }, top = M.local(pl, K.TOP[nA]);
    c.save(); c.translate(x, 648); c.scale(k, k); c.translate(-x, -648);
    begin(guilty ? 4010 : 4020); shape([[x - 132, 648], [x - 114, 616], [x + 114, 614], [x + 132, 648]], '#efe4c8', 5);
    if (guilty) { const g = c.createRadialGradient(x, 470, 20, x, 470, 240); g.addColorStop(0, 'rgba(216,57,43,0.5)'); g.addColorStop(1, 'rgba(216,57,43,0)'); c.fillStyle = g; c.fillRect(x - 250, 230, 500, 470); }
    K.anyone(pl.x, pl.y, pl.u, t, { rate: 6, horns: guilty, col: '#141118' });
    if (!guilty) { const hy = top[1] + 34; c.save(); c.lineWidth = 16; c.strokeStyle = INK; c.beginPath(); c.ellipse(top[0], hy, 60, 16, 0, 0, TAU); c.stroke(); c.lineWidth = 8; c.strokeStyle = YELLOW; c.beginPath(); c.ellipse(top[0], hy, 60, 16, 0, 0, TAU); c.stroke(); c.restore(); }
    c.restore();
    K.badge(guilty ? 'ok' : 'non', x + 150, 330, 50, pop(t, (guilty ? tVa : tVb) + 0.35, 0.3));
  }
  function sceneTrial(c, t) {
    flat(c); K.ground(64, 962, 720, 930); K.cloudGround(1010, 1858, 900, 962, 3095);
    const still = hump(t, tVb + 0.55, tVb + 0.85, tJ + 0.1, tJ + 0.4);
    // la question : qui est le possédé ?
    const kq = pop(t, tI + 0.35, 0.35) * (1 - ss(tVa - 0.3, tVa - 0.05, t)); if (kq > 0.01) { K.pic('picto_oeil', 1392, 300, 190 * kq); K.num('?', 1530, 296, 170, { fill: '#d8392b', k: kq }); }
    // l'urne
    const ku = pop(t, tI + 0.55, 0.4), bump = HEROES.reduce((a, n, i) => a + beat(t, tUrn + i * 0.14 + 0.36, 0.2), 0), shake = hump(t, tUrn + 1.0, tUrn + 1.1, tVa - 0.25, tVa - 0.1);
    if (ku > 0.01) { K.drop(1440, 902, 150, 16); K.pic('fente', 1440 + 9 * S(t * 55) * shake, 902 + 8 * bump, 250 * ku, { ay: 1, ky: 1 - 0.05 * bump, rot: 0.04 * S(t * 41) * shake }); K.pic('picto_oeil', 1440 + 9 * S(t * 55) * shake, 902 - 172 * ku + 8 * bump, 78 * ku); }
    // les deux issues : démasqué… ou innocent
    verdict(c, t, 1215, pop(t, tVa, 0.4), true); verdict(c, t, 1665, pop(t, tVb, 0.4), false);
    heroRow(t, (n, i) => {
      if (still > 0.3) return { kind: 'idle', pose: { wide: true, look: [S(t * 6 + i * 2) > 0 ? 0.9 : -0.9, 0], lean: -0.05 }, dx: 3 * S(t * 38 + i) };
      if (t > tVa && t < tVa + 1.1) return { kind: 'cheer', ph: (t - tVa) * 13 + i * 1.2 };
      const side = t < tBal ? (S((t - tI) * 4.6 + i * 1.7) > 0 ? 1 : -1) : 0;
      return { kind: 'idle', pose: side ? { look: [side * 0.9, 0], lean: -0.04 * side } : { look: [1, -0.1] } };
    });
    // chacun son bulletin : chacun soupçonne quelqu'un
    HEROES.forEach((n, i) => {
      bub(n, kk(t, tBal + i * 0.12, tUrn + i * 0.14 + 0.05), (x, y) => { K.pic('bulletin', x, y, 104); K.pic('vignette_' + A.CLASSE[HEROES[ACCUSE[i]]], x, y - 2, 78); }, { w: 170, h: 132, up: 26 });
      const k = seg(t, tUrn + i * 0.14, tUrn + i * 0.14 + 0.4); if (k > 0 && k < 1) { const h = headOf(n), e = E.io2(k); K.pic('bulletin_mini', lerp(h[0], 1440, e), lerp(h[1] - 110, 660, e) - 200 * Math.sin(k * Math.PI), 64 * (1 - 0.3 * k), { rot: k * 5 }); }
    });
    // il n'était pas le bon : le vrai est toujours là, parmi eux
    if (still > 0.01) { c.save(); c.globalAlpha = 0.9 * still; const g = c.createRadialGradient(480, 330, 30, 480, 330, 330); g.addColorStop(0, 'rgba(23,20,29,1)'); g.addColorStop(0.6, 'rgba(23,20,29,0.85)'); g.addColorStop(1, 'rgba(23,20,29,0)'); c.fillStyle = g; c.fillRect(100, 0, 760, 680); c.restore(); K.eyes(480, 330, 30, { red: true, alpha: still, shut: ((t * 1.2) % 1.6) < 0.1 ? 1 : 0, look: [S(t * 3), 0] }); }
    K.gutter(c);
  }
  I.add(tI, tJ, sceneTrial, true);

  // ================================================================ J. La dernière Porte : le possédé rejoint Melchisédech ; à trois contre lui
  const FLOORS = [{ y: 950, door: 1745 }, { y: 650, door: 1122 }, { y: 350, door: 1745 }];
  function sceneLast(c, t) {
    flat(c); K.ground(64, 962, 720, 930);
    const dark = ss(tJ + 0.9, tJ + 1.3, t), go = seg(t, tJ + 1.75, tJ + 2.15), fused = ss(tJ + 2.1, tJ + 2.4, t);
    FLOORS.forEach((q, i) => {
      K.cloudGround(1004, 1856, q.y, q.y + 62, 3020 + i * 9);
      K.door(q.door, q.y - 2, 172, { seed: i, open: i < 2 ? 0.9 : 0, glow: i < 2 ? 0.8 : 0 });
      begin(3640 + i); blob(1052, q.y - 44, 30, 30, '#fbf6ea', 4.5, 22); K.num(String(i + 1), 1052, q.y - 44, 44, { fill: INK, lw: 0 });
      if (i < 2) K.badge('ok', q.door + (i === 1 ? 96 : -96), q.y - 96, 38, pop(t, tJ + 0.35 + i * 0.2, 0.3));
    });
    const h = 250 * (1 + 0.3 * fused), mx = 1500;
    K.tarot('melchisedech', mx + 7 * S(t * 60) * beat(t, tJ + 2.15, 0.4), 350 - 6 - h / 2, h, fused > 0 ? { time: t, atk: 0.3 + 0.56 * fused, flash: 0.8 * beat(t, tJ + 2.15, 0.35), flashCol: '#d8392b' } : { time: t });
    const pk = pop(t, tJ + 0.75, 0.3); if (pk > 0) K.pawn(1290, 350, 104, { dy: (1 - pk) * 260 });
    if (dark < 0.98) heroRow(t, (n, i) => ({ kind: 'idle', pose: { look: [0.8, -0.8] } }));
    K.gutter(c);
    // dans le noir : l'un des quatre a les yeux rouges ; il file rejoindre Melchisédech
    if (dark > 0.01) {
      c.save(); c.globalAlpha = 0.96 * dark; c.fillStyle = '#17141d'; c.fillRect(0, 0, 960, 1080); c.restore();
      const E4 = [[250, 640], [430, 720], [600, 630], [770, 715]], pick = 2, red = ss(tJ + 1.45, tJ + 1.55, t);
      E4.forEach((q, i) => {
        if (i === pick) { if (go >= 1) return; const e = E.in2(go), x = lerp(q[0], mx, e), y = lerp(q[1], 215, e) - 120 * Math.sin(go * Math.PI); if (red > 0.01) { const g = c.createRadialGradient(x, y, 8, x, y, 150); g.addColorStop(0, rgba('#e8472f', 0.5 * red * dark)); g.addColorStop(1, rgba('#e8472f', 0)); c.fillStyle = g; c.fillRect(x - 160, y - 160, 320, 320); } K.eyes(x, y, 19, { alpha: dark, red: red > 0.5, look: [1, -0.4] }); }
        else K.eyes(q[0], q[1], 19, { alpha: dark, look: fused > 0.2 ? [1, -0.7] : [S(t * 2.6 + i * 2), 0.2], shut: fused > 0.2 ? 0.45 : ((t * 1.3 + i * 0.37) % 1.9) < 0.1 ? 1 : 0 });
      });
    }
    K.clash(960, 520, 300, (t - (tJ + 2.55)) / 1.0);
    CN.flash(c, '#f1e7cf', ss(tK - 0.14, tK, t));
  }
  I.add(tJ, tK, sceneLast, false);

  // ================================================================ K. Les héros se changent en cartes ; le Livre se referme. À vous
  // (demande de Loïc, 10 déc. : « à la fin de l'intro, on voit les personnages se changer en carte », « juste avant que le livre se referme »)
  // Sur quatre temps de la musique, de gauche à droite : chacun s'accroupit, saute, tourne sur lui-même, et retombe en carte du jeu.
  const KX = [1215, 925, 635, 345], KU = 1.7, CH = 318;                       // leur place sur la page de gauche, leur taille, la hauteur d'une carte
  const tP = HEROES.map((n, i) => T(46.75) + i * BEAT), JUMP = 0.38;          // l'instant où chacun saute ; la durée du saut
  const tQ = T(48) - 0.35;                                                    // l'heure de référence de la fermeture (elle commence à tQ + 0,45)
  const FALL = 0.3, tFall = HEROES.map((n, i) => tQ + 0.42 + (3 - i) * 0.14);   // la fermeture : les cartes se couchent, celle du pli d'abord
  I.END = tQ + 3.645; I.tP = tP; I.tQ = tQ; I.tFall = tFall; I.FALL = FALL;
  const damp = (d, f, k) => d < 0 ? 0 : Math.exp(-d * k) * Math.cos(d * f);
  function heroToCard(c, n, i, t, lay) {
    const d = t - tP[i], prev = i > 0 ? t - tP[i - 1] : -9, sha = 0.14 * (1 - clamp(lay * 3, 0, 1));
    c.save();
    if (d < JUMP / 2) {                                                        // encore lui : il regarde son voisin changer, s'accroupit, saute et tourne
      const k = clamp(d / JUMP, 0, 1), up = d > 0 ? 150 * 4 * k * (1 - k) : 0, sx = d > 0 ? Math.cos(Math.PI * E.io2(k)) : 1;
      const cr = E.io2(seg(t, tP[i] - 0.2, tP[i])), jolt = prev > -0.02 && prev < 0.3 ? E.arc(clamp(prev / 0.3, 0, 1)) : 0;
      const pose = Object.assign(M.pose(n, 'idle', t, t * 3 + i), { wide: t > tK + 0.3, look: prev > -0.15 ? [-1, -0.1] : [0.9, -0.5], sq: 0.22 * cr * (d > 0 ? 1 - k * 2 : 1) - 0.12 * (d > 0 ? E.arc(k * 2) : 0) });
      I.tab(n, KU); A.shadow(0, 4, 70 * (1 - 0.3 * (up / 150)), sha);
      c.translate(0, -up - 14 * jolt); c.scale(Math.max(0.04, sx), 1);
      M.draw(n, { x: 0, y: 0, u: KU }, pose);
    } else {                                                                   // la carte : elle finit de tourner, retombe, s'écrase un peu, se redresse
      const k = clamp(d / JUMP, 0, 1), up = k < 1 ? 150 * 4 * k * (1 - k) : 0, sx = k < 1 ? -Math.cos(Math.PI * E.io2(k)) : 1, dl = d - JUMP;
      const sq = dl > 0 ? 0.2 * Math.exp(-dl * 9) * Math.cos(dl * 19) : -0.06 * E.arc(k), rot = dl > 0 ? 0.05 * damp(dl, 17, 6) * (i % 2 ? -1 : 1) : 0;
      I.tab(n, KU, 96); A.shadow(0, 4, 92 * (1 - 0.3 * (up / 150)), sha);
      if (lay > 0.02) { c.save(); c.globalAlpha *= 0.2 * clamp(lay * 1.5, 0, 1); CN.withAmp(0, () => { begin(4290 + i); shape([[-CH * 0.32 + 7, 5], [-CH * 0.32 + 7, -CH + 6], [CH * 0.32 + 7, -CH + 6], [CH * 0.32 + 7, 5]], INK, 0); }); c.restore(); }   // couchée : son ombre sur la page
      c.translate(0, -up); c.rotate(rot); c.scale(1 + sq * 0.4, 1 - sq);
      K.tarot(A.CLASSE[n], 0, -CH / 2 - 2, CH, { time: t + i * 0.37, kx: Math.max(0.04, sx), shadow: 0 });
    }
    c.restore();
  }
  // l'éclat du changement, les étincelles (repère du héros, pieds en 0)
  function changeFx(c, i, t) {
    const d = t - tP[i] - JUMP / 2; if (d < -0.02 || d > 0.5) return;
    const y = -150 - CH * 0.42;
    if (d < 0.14) { c.save(); c.globalAlpha *= 1 - Math.max(0, d) / 0.14; begin(4100 + i); CN.bang(0, y, 120 + 300 * Math.max(0, d), '#fbf6ea', 10, i * 0.7, 5); c.restore(); }
    for (let j = 0; j < 8; j++) { const a = j / 8 * TAU + i, k = clamp(d / 0.5, 0, 1), r = 110 + 190 * E.out3(k); c.save(); c.globalAlpha *= 1 - k * k; begin(4110 + i * 8 + j); CN.spark(Math.cos(a) * r, y + 60 + Math.sin(a) * r * 0.8 + 120 * k * k, 20 * (1 - 0.5 * k), j % 2 ? YELLOW : '#fbf6ea', k * 3 + j); c.restore(); }
  }
  function sceneEnd(c, t) {
    G.amp = 2.0; G.step = 16; G.lwk = 1.36; G.ctx = c; G.u = 1; V.kx = -0.26; V.ky = 0.5;
    const th = E.io3(seg(t, tQ + 0.3, tQ + 1.6)) * Math.PI, L = Math.log;
    // la caméra : près des héros pendant qu'ils changent ; elle recule pour voir tout le Livre ; puis elle vient sur la couverture
    const cam = CN.kf(t, [[tK, { x: -790, y: 150, z: 430, lz: L(1.0) }], [tP[2] - 0.1, { x: -790, y: 150, z: 430, lz: L(1.0) }], [tQ + 0.5, { x: -30, y: 60, z: 500, lz: L(0.565) }], [tQ + 1.9, { x: -760, y: 106, z: 500, lz: L(0.88) }]]);
    cam.zoom = Math.exp(cam.lz);
    const sh = CN.shake(t - (tQ + 1.6), 9, 0.35); cam.sx = sh[0]; cam.sy = sh[1];
    tP.forEach(tp => { const q = CN.shake(t - tp - JUMP, 4, 0.18); cam.sx += q[0]; cam.sy += q[1]; });
    Bk.land(c, cam, {});
    // les quatre héros sont sur la page : des figurines de livre animé. Ils deviennent leurs cartes, qui se replient quand le Livre se referme
    // Quand le Livre se referme, elles tombent à la renverse l'une après l'autre, celle du pli d'abord : chacune bascule sur sa languette,
    // claque à plat sur la page, rebondit d'un rien (I.tFall : l'instant où chacune commence à tomber ; elle met FALL à se coucher).
    const sp = [];
    if (th < 3.1) HEROES.forEach((n, i) => {
      const d = t - tFall[i], k = clamp(d / FALL, 0, 1), dl = d - FALL, lay = k < 1 ? Math.pow(k, 1.9) : 1 - 0.07 * Math.exp(-dl * 13) * Math.abs(Math.sin(dl * 21));
      sp.push({ where: 'L', x: KX[i], z: 430, h: 150, o: i, tip: -(Math.PI / 2) * lay, draw: () => { heroToCard(c, n, i, t, lay); } });
      sp.push({ where: 'L', x: KX[i], z: 429, h: 150, free: true, o: 10 + i, draw: () => { changeFx(c, i, t); } });
    });
    const eye = ss(tQ + 1.95, tQ + 2.3, t);
    Bk.draw(c, cam, { th, sprites: sp, eye, lx: 0.75 * S((t - tQ - 2.3) * 3.4) * ss(tQ + 2.3, tQ + 2.6, t), ly: 0.2, behind: () => Bk.tufts(cam, {}) });
    V.kx = 0; V.ky = 0;
    CN.flash(c, '#f1e7cf', 1 - ss(tK, tK + 0.25, t));
  }
  I.add(tK, 99, sceneEnd, false);
  if (window.FILMS && window.FILMS.intro) window.FILMS.intro.dur = I.END;
})();
