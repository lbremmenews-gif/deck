// Film de fusion (11 s), au seuil du combat final. Personne ne sait encore qui est le possédé.
// 0 – 2,4 s    le jour ; quatre cartes de héros, et les habits vides de Melchisédech. L'œil s'ouvre, hésite d'une carte à l'autre
//              comme une roulette, de plus en plus lentement, et s'arrête : c'était lui.
// 2,4 – 3,7    trois fils partent de l'œil et se plantent dans la carte ; elle rougit, des cornes la percent, les voisines s'écartent
// 3,7 – 5,5    l'œil jaillit hors de sa carte et arrache le possédé à la sienne ; il le hisse au bout de ses fils, le tient au-dessus
//              du col, et le descend dans les habits vides
// 5,5 – 7,3    l'œil plonge dans le col à son tour ; pièce par pièce : les mains, la tête (elle porte l'œil et fait sauter la couronne
//              hors du cadre), les cornes, la couronne qui retombe
// 7,3 – 8,65   le soleil s'éclipse, la nuit gagne depuis la carte, la chaise tombe, il s'élève
// 8,65 – 11    le choc : Melchisédech a un corps. La carte trouée s'envole, les trois autres serrent les rangs.
// Une version par animal possédé (opt.poss).
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, V = CN.V, A = CN.A, M = CN.M, Bk = CN.Bk, D = CN.D, Fu = CN.Fu, Vi = CN.Vi, INK = C.INK;
  const { shape, blob, line, limb, dot, tri, at, begin, hash, clamp, lerp, seg, E, TAU, mixc, kf, almond, rays, ring, P3 } = CN;
  const ss = Bk.ss, S = Math.sin, Co = Math.cos, U = Vi.U, ZS = Vi.ZS, silhouette = Vi.silhouette;
  const BX = 560, CS = 0.62;                                                    // la carte de Melchisédech
  const HS = 0.33, HX = [-330, -140, 50, 240], PI = 1;                           // les quatre cartes de héros ; le possédé est la deuxième
  const TX = [-70, 0, 105, 280];                                                 // où les trois qui restent serrent les rangs, à la fin
  const T = { eye: 0.7, pick: 2.36, str: [2.52, 2.64, 2.76], rip: 3.7, hang: 4.75, drop: 5.2, gulp: 5.5, dive: 5.84, arm: 6.08, head: 6.42, horn: 6.74, crown: 7.04, ecl: 7.3, boom: 8.65, end: 11.0 };
  const LOOK = [[1.00, 3], [1.10, 2], [1.20, 1], [1.30, 0], [1.42, 1], [1.55, 2], [1.70, 3], [1.88, 2], [2.12, 1]];   // la roulette de l'œil : [instant, carte]
  const EYE_UP = -38, EYE_IN = 428;                                              // l'œil hors de la carte, au-dessus d'elle ; l'œil enfoui dans le col (repère de la carte)
  const COLY = (378 - 800) * CS;                                                 // la hauteur du col des habits, sur la scène
  const cardPt = (i, p, st) => { st = st || {}; const x = (p[0] - 256) * HS, y = (p[1] - 800) * HS, r = st.rot || 0; return [HX[i] + (st.dx || 0) + x * Co(r) - y * S(r), (st.dy || 0) + x * S(r) + y * Co(r)]; };
  const bossPt = p => [BX + (256 - p[0]) * CS, (p[1] - 800) * CS];               // un point de la carte de Melchisédech (dessinée retournée) → la scène
  const pulse = (t, t0, d) => t < t0 ? 0 : Math.max(0, 1 - (t - t0) / d);
  const damp = (d, f, k) => d < 0 ? 0 : Math.exp(-d * k) * Co(d * f);
  let n0 = 'snake';
  Vi.FT = T; Vi.FLOOK = LOOK;

  // un fil (crème cerné d'encre), tendu ou ventru
  function rope(a, b, sag, seed) { U(() => { begin(4500 + (seed || 0)); const pts = [], n = sag ? 10 : 1; for (let i = 0; i <= n; i++) { const s = i / n; pts.push([lerp(a[0], b[0], s), lerp(a[1], b[1], s) + (sag || 0) * 4 * s * (1 - s)]); } CN.withAmp(0.4, () => { const k = G.n; line(pts, 6, INK); G.n = k; line(pts, 3, '#fbf6ea'); }); }); }

  // ---------------------------------------------------------------- les cartes des héros
  // st : { dx, dy, rot, sq, tint (le rouge qui monte), horn (les cornes qui percent), hole (le trou), glow (regardée) }
  function heroCard(i, name, t, st) {
    const c = G.ctx; c.save(); c.translate(HX[i] + st.dx, st.dy); c.rotate(st.rot); if (st.sq) c.scale(1 + st.sq * 0.4, 1 - st.sq);
    c.translate(-256 * HS, -800 * HS); c.scale(HS, HS);
    if (st.horn > 0.01) U(() => { begin(4000 + i); CN.withLw(2.2, () => A.horns(256, 40, 330, st.horn, st.horn, '#2a2330')); });
    window.drawCard(A.CLASSE[name], c, 'idle', t + i * 0.37, 0, 0);
    if (st.tint > 0.01) { c.save(); c.globalCompositeOperation = 'multiply'; c.globalAlpha = clamp(st.tint, 0, 1) * 0.82; c.fillStyle = '#c2412b'; c.fillRect(40, 96, 432, 592); c.restore(); }
    if (st.hole > 0.01) hole(st.hole);
    if (st.glow > 0.01) U(() => { c.save(); c.globalAlpha *= clamp(st.glow, 0, 1); begin(4010 + i); CN.withAmp(1.5, () => line([[10, 10], [502, 10], [502, 790], [10, 790], [10, 10]], 24, C.RED, 1.5)); c.restore(); });
    c.restore();
  }
  // le trou laissé dans la carte : le papier déchiré, retroussé vers nous (repère de la carte)
  function hole(k) {
    U(() => CN.withLw(2.4, () => {
      const n = 22, R = i => (i % 2 ? 0.7 : 1.0) * (0.88 + 0.24 * hash(i, 1, 21)), P = (i, m) => { const a = i / n * TAU + 0.1; return [256 + Co(a) * 172 * R(i) * k * m, 392 + S(a) * 262 * R(i) * k * m]; };
      begin(4100); for (let i = 0; i < n; i += 2) tri(P(i + n - 1, 1), P(i, 1.26), P(i + 1, 1), '#fbf6ea', 4);
      const pts = []; for (let i = 0; i < n; i++) pts.push(P(i, 1)); begin(4130); shape(pts, '#1d1a23', 5);
      begin(4140); for (let i = 0; i < 7; i++) { const a = i / 7 * TAU + 0.5, r0 = 0.5 + 0.3 * hash(i, 2, 21); line([[256 + Co(a) * 172 * r0 * k, 392 + S(a) * 262 * r0 * k], [256 + Co(a) * 172 * (r0 - 0.22) * k, 392 + S(a) * 262 * (r0 - 0.22) * k]], 3, '#3a3642', 1); }
    }));
  }
  Vi.hole = hole;                                                                // le film de fin s'en sert : les héros crèvent leur carte
  // les lambeaux de papier qui volent quand il est arraché (repère de la scène) ; d = temps depuis l'arrachement
  function shreds(d) {
    if (d < 0 || d > 1.5) return; const c = G.ctx, O = cardPt(PI, [256, 392]);
    U(() => { for (let i = 0; i < 22; i++) { const a = hash(i, 1, 31) * TAU, sp = 180 + 520 * hash(i, 2, 31), x = O[0] + Co(a) * sp * d * (1 - 0.25 * d), y = O[1] + S(a) * sp * 0.8 * d - 160 * d + 620 * d * d, r = 9 + 15 * hash(i, 3, 31), rot = a + d * (6 + 9 * hash(i, 4, 31)) * (i % 2 ? 1 : -1);
      if (y > -4) continue; c.save(); c.globalAlpha *= clamp((1.5 - d) / 0.4, 0, 1); begin(4200 + i); at(x, y, rot, 1, () => shape([[-r, -r * 0.5], [r * 0.9, -r * 0.7], [r * 0.5, r * 0.6], [-r * 0.7, r * 0.5]], ['#fbf6ea', C.CREAM, '#fbf6ea', C.RED, C.YELLOW][i % 5], 3)); c.restore(); } });
  }

  // ---------------------------------------------------------------- où en est chaque carte de héros
  function cardState(i, t) {
    const st = { dx: 0, dy: 0, rot: 0, sq: 0, tint: 0, horn: 0, hole: 0, glow: 0 }, side = i < PI ? -1 : 1;
    // l'œil s'ouvre : elles sursautent l'une après l'autre et se penchent en arrière
    st.dy -= 14 * E.arc(clamp((t - T.eye - 0.05 * (3 - i)) / 0.26, 0, 1)); st.rot -= 0.045 * ss(T.eye, T.eye + 0.2, t) * (1 - ss(T.pick, T.pick + 0.3, t));
    // regardée par l'œil : elle s'allume et tressaille
    LOOK.forEach(q => { if (q[1] === i) { const a = pulse(t, q[0], 0.24); st.glow = Math.max(st.glow, a); st.dy -= 9 * E.arc(clamp((t - q[0]) / 0.2, 0, 1)); st.sq += 0.05 * a; } });
    if (i === PI) {
      if (t >= T.pick && t < T.rip) st.glow = Math.max(st.glow, 0.6 + 0.4 * S(t * 30));
      T.str.forEach((ts, j) => { const d = t - ts - 0.09; if (d >= 0) { st.rot += 0.06 * (j % 2 ? -1 : 1) * damp(d, 30, 9); st.dx += 5 * damp(d, 30, 9); } });
      if (t < T.rip) {
        const poss = ss(T.str[2] + 0.05, T.rip - 0.25, t), taut = ss(T.rip - 0.34, T.rip - 0.05, t);
        st.tint = poss; st.horn = E.back(seg(t, T.str[2] + 0.2, T.str[2] + 0.5));
        st.dx += poss * 3 * S(t * 67) + 14 * taut; st.dy += poss * 2 * S(t * 53) - 16 * taut; st.rot += 0.09 * taut; st.sq -= 0.06 * taut;
      } else {
        const d = t - T.rip; st.hole = 0.55 + 0.45 * E.out3(clamp(d / 0.1, 0, 1));
        st.rot += -0.3 * damp(d, 9, 2.6) - 0.06 * (1 - Math.exp(-d * 2)); st.dx += -22 * (1 - Math.exp(-d * 5)); st.dy -= 24 * E.arc(clamp(d / 0.3, 0, 1));
      }
      if (t >= T.boom) { const d = t - T.boom; st.dx -= 950 * d; st.dy += -640 * d + 900 * d * d; st.rot -= 7 * d; }     // soufflée par le choc
      return st;
    }
    // les trois autres : elles s'écartent de la carte choisie, sursautent, suivent des yeux, se tassent ; au choc elles reculent, puis serrent les rangs
    const away = ss(T.pick, T.pick + 0.22, t) * (1 - ss(T.rip + 0.5, T.rip + 1.0, t));
    st.rot += 0.1 * side * away; st.dx += 12 * side * away + away * 1.5 * S(t * 61 + i);
    st.dy -= 26 * E.arc(clamp((t - T.rip) / 0.34, 0, 1));
    const watch = ss(T.rip + 0.4, T.rip + 0.9, t) * (1 - ss(T.ecl, T.ecl + 0.5, t)); st.rot += 0.07 * watch;
    [T.gulp, T.dive, T.arm, T.head, T.horn, T.crown].forEach(tb => { const d = t - tb; if (d >= 0) st.dx -= 7 * damp(d, 24, 8); });
    const cower = ss(T.ecl + 0.1, T.ecl + 0.7, t) * (1 - ss(T.boom - 0.05, T.boom, t)); st.rot -= 0.1 * cower; st.sq += 0.07 * cower; st.dx += cower * 1.8 * S(t * 57 + i * 2);
    if (t >= T.boom) { const d = t - T.boom, back = E.out3(clamp(d / 0.35, 0, 1)), rec = E.io2(seg(d, 0.75 + 0.07 * (3 - i), 1.6 + 0.07 * (3 - i)));
      st.dx += -(70 + 16 * (3 - i)) * back * (1 - rec) + (TX[i] - HX[i]) * rec; st.rot += -0.38 * back * (1 - rec) + 0.07 * rec;
      st.dy -= 18 * E.arc(clamp(d / 0.4, 0, 1)) + (rec > 0 && rec < 1 ? 18 * Math.abs(S(rec * Math.PI * 3)) : 0); }
    return st;
  }

  // ---------------------------------------------------------------- la carte de Melchisédech : les habits vides, puis l'hôte dedans
  const actAt = t => ss(T.pick, T.pick + 0.15, t) * (1 - ss(T.boom + 1.3, T.boom + 2.1, t));
  // l'œil : à sa place, puis hors de la carte (il tire les fils d'en haut), puis il plonge dans le col, et ressort porté par la tête
  function eyeState(t) {
    const bob = 5 * S(t * 5);
    if (t < T.rip) return { mix: 0, abs: EYE_UP };
    if (t < T.gulp + 0.12) return { mix: E.out3(seg(t, T.rip, T.rip + 0.18)), abs: EYE_UP + bob + 10 * E.arc(seg(t, T.drop, T.gulp)) };
    if (t < T.dive) return { mix: 1, abs: lerp(EYE_UP + bob, EYE_IN, E.in2(seg(t, T.gulp + 0.12, T.dive))) };
    if (t < T.head) return { mix: 1, abs: EYE_IN };
    return { mix: 1 - E.out3(seg(t, T.head, T.head + 0.3)), abs: EYE_IN };
  }
  // l'œil sur la scène, tant que les habits sont vides (d'où partent les fils)
  const eyeAt = t => { const e = eyeState(t); return bossPt([256, lerp(318 - 3 * S(t * TAU + 1) - 6 * actAt(t), e.abs, e.mix)]); };
  function boss(t) {
    const P = Fu.idle(t), o = { k: t < T.head ? 0 : 1, crownOut: true, eyeOut: true }, es = eyeState(t);
    // l'œil s'éveille quand il a choisi ; ses roues s'emballent
    P.act = actAt(t);
    P.spin = 2.4 * ss(T.pick, T.pick + 0.3, t) + 1.3 * clamp(t - T.pick, 0, T.boom - T.pick) + 3.0 * ss(T.boom - 0.05, T.boom + 0.6, t);
    const happy = ss(T.gulp + 0.02, T.gulp + 0.07, t) * (1 - ss(T.gulp + 0.12, T.gulp + 0.18, t));        // il cligne de plaisir, puis plonge
    o.eyeOpen = t < T.eye ? 0 : t < T.pick ? Math.min(1.15, E.back(seg(t, T.eye, T.eye + 0.28))) : t < T.dive ? 1 - 0.9 * happy : undefined;
    o.wheels = t < T.eye + 0.3 ? E.out2(seg(t, T.eye + 0.1, T.eye + 0.3)) : undefined;
    o.eyeMix = es.mix; o.eyeAbs = es.abs; o.eyeClip = t >= T.gulp && t < T.head + 0.3;
    o.eyeK = t < T.dive ? 1 + 0.35 * es.mix * (1 - E.in2(seg(t, T.gulp + 0.12, T.dive))) : 1; o.eyeSpin = t < T.dive ? es.mix * t * 1.6 : 0;      // hors de la carte, il grandit et ses rayons tournent
    // son regard
    let lk = [0, 0]; const tgt = i => [0.42 + 0.19 * (3 - i), 0.6];
    LOOK.forEach(q => { if (t >= q[0]) lk = tgt(q[1]); });
    if (t >= T.rip) { const p = puppet(t), e = eyeAt(t); if (p) lk = [clamp((e[0] - p.H[0]) / 420, -0.2, 1), clamp((p.H[1] + 40 - e[1]) / 120, -0.7, 0.9)]; }
    if (t >= T.gulp) lk = [0, 0.9]; if (t >= T.head) lk = [0.5, 0.35]; if (t >= T.boom + 1.5) lk = [0.3, 0.2];
    o.lookX = lk[0]; o.lookY = lk[1];
    // pièce par pièce
    o.soul = 1 - E.out2(seg(t, T.rip, T.rip + 0.3));
    o.robe = 1.6 * E.arc(seg(t, T.gulp, T.gulp + 0.34)) + 1.1 * E.arc(seg(t, T.dive, T.dive + 0.24)) + E.back(seg(t, T.arm, T.arm + 0.25));
    o.arm = E.out3(seg(t, T.arm, T.arm + 0.2)); o.under = E.out2(seg(t, T.arm, T.arm + 0.22));
    o.head = seg(t, T.head, T.head + 0.3);
    o.horn = E.back(seg(t, T.horn, T.horn + 0.26));
    if (t >= T.head && t < T.crown + 0.05) o.blink = 1;                                               // la tête sort les yeux clos ; ils s'ouvrent quand la couronne retombe
    // la couronne : bousculée quand l'œil sort, quand il plonge ; la tête la fait sauter hors du cadre, elle retombe
    const kc = seg(t, T.head + 0.04, T.crown), bump = (t0, h) => -h * E.arc(seg(t, t0, t0 + 0.3));
    o.crownDy = t < T.head ? bump(T.rip + 0.02, 44) + bump(T.dive - 0.13, 30) : t < T.crown ? -150 * E.arc(kc) : -30 * E.arc(seg(t, T.crown, T.crown + 0.2)) - 9 * E.arc(seg(t, T.crown + 0.2, T.crown + 0.32));
    o.crownRot = t < T.head ? 0.5 * damp(t - T.rip - 0.02, 16, 5) * (t >= T.rip + 0.02 ? 1 : 0) - 0.4 * damp(t - T.dive + 0.13, 16, 6) * (t >= T.dive - 0.13 ? 1 : 0) : t < T.crown ? TAU * kc : 0.3 * damp(t - T.crown, 20, 7);
    o.sun = E.io2(seg(t, T.ecl + 0.15, T.ecl + 0.8)); o.lev = E.io2(seg(t, T.ecl, T.ecl + 0.9)); o.chair = 1 - E.in2(seg(t, T.ecl + 0.05, T.ecl + 0.6));
    const roar = ss(T.boom - 0.03, T.boom + 0.04, t) * (1 - ss(T.boom + 1.0, T.boom + 1.5, t));
    o.mouth = roar; P.an = 0.9 * roar;
    // la carte elle-même : elle encaisse chaque pièce, se ramasse, puis bondit
    let sc = 1, sq = 0, rot = 0;
    [[T.gulp, 0.06], [T.dive, 0.05], [T.arm, 0.035], [T.head, 0.05], [T.horn, 0.03], [T.crown, 0.04]].forEach(q => { const d = t - q[0]; if (d >= 0) sc += q[1] * damp(d, 22, 9); });
    sq += 0.07 * E.arc(seg(t, T.gulp, T.gulp + 0.3)) + (t < T.boom ? 0.1 * E.io2(seg(t, T.boom - 0.45, T.boom - 0.05)) : 0);
    if (t >= T.boom) { const d = t - T.boom; sc += 0.22 * Math.exp(-d * 5) + 0.04 * (1 - Math.exp(-d * 5)); sq -= 0.12 * Math.exp(-d * 8); rot += 0.035 * damp(d, 21, 5); }
    rot += 0.012 * S(t * 47) * (ss(T.pick, T.pick + 0.2, t) * (1 - ss(T.rip, T.rip + 0.2, t)) + (t < T.boom ? ss(T.ecl, T.boom, t) : 0));
    return { o, P, sc, sq, rot };
  }
  function bossCard(c, t, n, inside) {
    const b = boss(t); if (inside) b.o.inside = inside;
    c.save(); c.translate(BX, 0); c.rotate(b.rot); c.scale(b.sc * (1 + b.sq * 0.4), b.sc * (1 - b.sq)); c.translate(-256 * CS, -800 * CS); c.scale(CS, CS);
    Fu.card(n, b.P, b.o); c.restore(); return b;
  }

  // ---------------------------------------------------------------- le pantin : arraché de sa carte, hissé sous l'œil, descendu dans le col
  // il pend par le sommet du crâne au point H ; rend son placement (pieds), sa pose, et H
  function puppet(t) {
    if (t < T.rip || t >= T.gulp) return null;
    const a = M.AT[n0], H0 = cardPt(PI, [256, 300]), sink = seg(t, T.drop, T.gulp);
    const hx = kf(t, [[T.rip, H0[0]], [T.rip + 0.24, -30, E.out3], [T.rip + 0.65, 300, E.io2], [T.hang, BX, E.io2], [T.gulp, BX]]);
    const hy = kf(t, [[T.rip, H0[1]], [T.rip + 0.24, -345, E.out3], [T.rip + 0.65, -462, E.io2], [T.hang, -436, E.io2], [T.drop, -442, E.io2], [T.gulp, -244, E.in2]]) + (t > T.hang ? 5 * S(t * 5) * (1 - sink) : 0);
    const u = kf(t, [[T.rip, 0.78], [T.rip + 0.24, 1.45, E.out3], [T.rip + 0.65, 1.45], [T.hang, 1.2, E.io2], [T.drop, 1.2], [T.gulp, 0.8, E.lin]]);
    const dog = n0 === 'dog';                                                                           // le chien, à quatre pattes : pendu par la tête, son corps tombe à la verticale
    const q = (dog ? 0.2 : -0.3) * E.io2(seg(t, T.drop, T.drop + 0.15));                                // il s'étire en entrant dans le col
    const d2 = t - T.hang + 0.12;
    const r = (dog ? -1.08 * ss(T.rip + 0.08, T.rip + 0.5, t) : 0) + (0.7 * ss(T.rip + 0.05, T.rip + 0.25, t) * (1 - ss(T.hang - 0.3, T.hang - 0.02, t)) + (d2 > 0 ? -0.5 * Math.exp(-d2 * 2.4) * S(d2 * 9) : 0)) * (1 - sink);
    // au-dessus du col, c'est le milieu de son corps (et non le sommet de son crâne) qui vient sur l'axe des habits :
    // le Chien, pendu de travers, et le Serpent, dont la tête dépasse, y descendent bien au centre
    const rRest = dog ? -1.08 * ss(T.rip + 0.08, T.rip + 0.5, t) : 0, cen = E.io2(seg(t, T.hang - 0.35, T.hang + 0.1));
    const mx = (a.mid[0] - a.top[0]) * u * (1 + q * 0.55), my = (a.mid[1] - a.top[1]) * u * (1 - q), hxc = hx - (mx * Co(rRest) - my * S(rRest)) * cen;
    const vx = a.top[0] * u * (1 + q * 0.55), vy = a.top[1] * u * (1 - q), x = hxc - (vx * Co(r) - vy * S(r)), y = hy - (vx * S(r) + vy * Co(r));
    const fight = ss(T.rip + 0.45, T.rip + 0.65, t), fl = 0.5 + 0.5 * S(t * 23);
    let po = M.mix(M.pose(n0, 'limp', t), M.pose(n0, 'menace', t), fight * fl);
    if (sink > 0) po = Object.assign({}, M.mix(po, M.pose(n0, 'limp', t), E.out2(Math.min(1, sink * 4))), { mouth: 1 });                     // il descend tout droit, bouche ouverte
    po = Object.assign({}, po, { demon: 0.3, slit: 1, hornL: 1, hornR: 1, hat: 0, blink: 0, sq: q }); if (t - T.rip < 0.5 || fight * fl > 0.5 || sink > 0) po.wide = true;
    return { pl: { x, y, u, flip: false, rot: r }, pose: po, sink, H: [hxc, hy], q };
  }
  // le chapeau perdu : il saute à l'arrachement, retombe au pied de sa carte, et s'envole au choc
  function hat(t) {
    if (t < T.rip) return; const d = t - T.rip, O = cardPt(PI, [256, 250]), k = clamp(d / 0.7, 0, 1), db = t - T.boom;
    let x = O[0] - 76 * k, y = lerp(O[1], -6, k * k) - 130 * E.arc(k), rot = -5 * k + (k >= 1 ? 0.25 : 0);
    if (db > 0) { x -= 1000 * db; y += -500 * db + 800 * db * db; rot -= 9 * db; }
    M.hat(n0, x, y, 1.1, rot, k >= 1 && db < 0 ? 0.12 * damp(d - 0.7, 20, 7) : 0);
  }

  // ---------------------------------------------------------------- la scène (repère de la scène : x du monde, y vers le bas, 0 = la page)
  function stage(c, t, cast) {
    const n = cast.poss, names = [cast.allies[0], n, cast.allies[1], cast.allies[2]]; n0 = n;
    const sts = [0, 1, 2, 3].map(i => cardState(i, t)), ey = eyeAt(t), p = puppet(t), M0 = c.getTransform();
    // les cartes des héros (la choisie en dernier, par-dessus), le chapeau perdu
    [0, 2, 3, 1].forEach(i => heroCard(i, names[i], t, sts[i]));
    hat(t);
    // la carte de Melchisédech ; quand le pantin descend dans le col, le bas de son corps passe derrière la chasuble
    const amp = G.amp, step = G.step;
    const b = bossCard(c, t, n, p && p.sink > 0 ? () => { const x = G.ctx, a0 = G.amp, s0 = G.step, u0 = G.u; x.setTransform(M0); G.amp = amp; G.step = step; G.u = 1; M.draw(n, p.pl, p.pose); G.amp = a0; G.step = s0; G.u = u0; } : null);
    // le regard de l'œil : un trait rouge, bref, vers la carte qu'il jauge
    if (t < T.pick + 0.2) U(() => { LOOK.forEach((q, j) => { const a = pulse(t, q[0], j === LOOK.length - 1 ? 0.3 : 0.15); if (a > 0) { c.save(); c.globalAlpha *= a; begin(4300 + j); CN.withAmp(0.5, () => line([[ey[0] - 14, ey[1] + 3], cardPt(q[1], [256, 330], sts[q[1]])], 5, C.RED)); c.restore(); } }); });
    // les fils : de l'œil à la carte, puis au pantin
    if (t >= T.str[0] && t < T.rip) {
      const tg = [[150, 190], [366, 190], [256, 330]];
      T.str.forEach((ts, j) => { if (t < ts) return; const k = clamp((t - ts) / 0.09, 0, 1), q = cardPt(PI, tg[j], sts[PI]), e = [lerp(ey[0], q[0], k), lerp(ey[1], q[1], k)], sag = k < 1 ? 0 : 40 * (1 - ss(ts + 0.1, T.rip - 0.08, t)) + 5 * damp(t - ts - 0.09, 40, 8);
        rope([ey[0] + (j - 1) * 5, ey[1] + 4], e, sag, j);
        if (k >= 1) U(() => { const a = pulse(t, ts + 0.09, 0.22); if (a > 0) { c.save(); c.globalAlpha *= a; begin(4320 + j); CN.bang(q[0], q[1], 34 + 30 * (1 - a), C.RED, 7, j, 3); c.restore(); } }); });
    }
    if (p) {
      const a = M.AT[n], pl = Object.assign({}, p.pl, { sq: p.q, lean: p.pose.lean || 0 }), fade = 1 - ss(T.gulp - 0.1, T.gulp, t);
      c.save(); if (p.sink > 0) { c.beginPath(); c.rect(BX - 500, -1200, 1000, 1200 + COLY); c.clip(); }          // au-dessus du col : devant la carte
      if (fade > 0.01) { c.save(); c.globalAlpha *= fade; [a.back, a.hornL, a.hornR].forEach((q, j) => rope([ey[0] + (j - 1) * 5, ey[1] + 4], M.local(pl, q), 0, j)); c.restore(); }
      M.draw(n, p.pl, p.pose); c.restore();
    }
    // après le pantin, les fils remontent vers l'œil
    if (t >= T.gulp && t < T.gulp + 0.14) { const k = 1 - (t - T.gulp) / 0.14; c.save(); c.beginPath(); c.rect(BX - 500, -1200, 1000, 1200 + COLY); c.clip(); [-1, 0, 1].forEach(j => rope([ey[0] + j * 5, ey[1] + 4], [BX + j * 9, lerp(ey[1] + 10, COLY + 20, k)], 0, j + 1)); c.restore(); }
    shreds(t - T.rip);
    // les éclats : choisi, arraché, avalé ; chaque pièce qui prend place
    U(() => {
      const star = (t0, q, r, col, dur, seed) => { const a = pulse(t, t0, dur || 0.25); if (a > 0) { c.save(); c.globalAlpha *= a; begin(4340 + seed); CN.bang(q[0], q[1], r * (1.3 - 0.5 * a), col, 9, t0 + seed, 4); c.restore(); } };
      const pop = (t0, q, r, seed, nb) => { const k = (t - t0) / 0.3; if (k < 0 || k > 1) return; c.save(); c.globalAlpha *= 1 - k * k; begin(4350 + seed); nb = nb || 9; for (let i = 0; i < nb; i++) { const a = i / nb * TAU + seed, r0 = r * (0.7 + 0.55 * E.out3(k)), r1 = r0 + r * 0.5 * (1 - k); line([[q[0] + Co(a) * r0, q[1] + S(a) * r0], [q[0] + Co(a) * r1, q[1] + S(a) * r1]], 5, INK, 0.5); } c.restore(); };
      const gulp = (t0, w) => { const kg = seg(t, t0, t0 + 0.4); if (kg > 0 && kg < 1) { c.save(); c.globalAlpha *= 1 - kg; begin(4360 + Math.round(t0 * 10)); const R = w + 100 * E.out3(kg); ring(BX, COLY + 34, R, R - 9 * (1 - kg) - 2, '#fbf6ea', 3.5); c.restore(); } };
      const O = cardPt(PI, [256, 392]); star(T.pick, [O[0], O[1] - 20], 130, C.RED, 0.24, 1); star(T.rip, O, 200, '#fbf6ea', 0.3, 2);
      if (t >= T.rip && t < T.rip + 0.3) pop(T.rip, ey, 60, 9, 10);
      gulp(T.gulp, 26); gulp(T.dive, 18);
      pop(T.arm, bossPt([134, 538]), 44, 3, 7); pop(T.arm, bossPt([404, 404]), 44, 4, 7); pop(T.arm, bossPt([256, 628]), 70, 10, 9);
      pop(T.head, bossPt([256, 300]), 96, 5, 12); pop(T.horn, bossPt([190, 262]), 36, 6, 6); pop(T.horn, bossPt([322, 262]), 36, 7, 6); pop(T.crown, bossPt([256, 186]), 56, 8, 9);
      // après le choc : des braises montent autour de lui
      const de = t - T.boom - 0.2; if (de > 0) for (let i = 0; i < 16; i++) { const life = 1.1 + 0.9 * hash(i, 1, 41), h0 = hash(i, 2, 41), ph = (de / life + h0) % 1, born = Math.floor(de / life + h0); if (born < 1 && ph < h0) continue;
        const x = BX + (hash(i, 3 + born, 41) - 0.5) * 560, y = -40 - 470 * ph - 60 * hash(i, 4, 41); c.save(); c.globalAlpha *= E.arc(ph) * Math.min(1, de * 2); begin(4380 + i); CN.spark(x + 14 * S(de * 3 + i), y, 7 + 7 * hash(i, 5, 41), i % 3 ? C.RED : C.YELLOW, de * 2 + i); c.restore(); }
    });
    return { sts, b, ey };
  }

  // ---------------------------------------------------------------- le film
  function film(c, t, cast) {
    V.kx = 0; V.ky = 0; G.amp = 1.3; G.step = 11; G.lwk = 0.86; n0 = cast.poss;
    const L = Math.log, cam = {
      x: kf(t, [[0, 152], [T.pick, 156], [T.rip - 0.5, 205, E.io2], [T.rip, 205, E.hold], [T.rip + 0.3, 250, E.out3], [T.hang, 430, E.io2], [T.gulp, 462, E.io2], [T.ecl, 486, E.io2], [T.boom - 0.45, 170, E.io2], [T.boom, 170], [T.end, 340, E.io2]]),
      y: kf(t, [[0, 236], [T.pick, 236], [T.rip - 0.5, 204, E.io2], [T.rip, 204, E.hold], [T.rip + 0.3, 306, E.out3], [T.hang, 310, E.io2], [T.gulp, 310], [T.ecl, 288, E.io2], [T.boom - 0.45, 246, E.io2], [T.boom, 246], [T.end, 252, E.io2]]),
      z: ZS,
      zoom: Math.exp(kf(t, [[0, L(1.46)], [T.pick, L(1.5)], [T.rip - 0.5, L(2.0), E.io2], [T.rip, L(2.03), E.hold], [T.rip + 0.3, L(1.56), E.out3], [T.hang, L(1.56)], [T.gulp, L(1.58), E.io2], [T.ecl, L(1.78), E.io2], [T.boom - 0.45, L(1.46), E.io2], [T.boom, L(1.46)], [T.end, L(1.78), E.io2]])),
    };
    let sh = [0, 0]; const add = q => { sh = [sh[0] + q[0], sh[1] + q[1]]; };
    add(CN.shake(t - T.pick, 8, 0.25)); T.str.forEach(ts => add(CN.shake(t - ts - 0.09, 5, 0.18))); add(CN.shake(t - T.rip, 22, 0.5)); add(CN.shake(t - T.gulp, 10, 0.35)); add(CN.shake(t - T.dive, 8, 0.3));
    [T.arm, T.head, T.horn, T.crown].forEach((tb, i) => add(CN.shake(t - tb, i === 1 ? 12 : 6, 0.25))); add(CN.shake(t - T.boom, 36, 0.9));
    const rum = (t < T.rip ? ss(T.str[2], T.rip, t) : 0) + (t < T.boom ? ss(T.ecl, T.boom, t) : 0); if (rum > 0) add([rum * 3 * S(t * 71), rum * 3 * S(t * 59)]);
    cam.sx = sh[0]; cam.sy = sh[1];
    // le décor : le jour, puis l'éclipse ; la nuit gagne depuis la carte
    const kn = E.io2(seg(t, T.ecl + 0.2, T.ecl + 1.25)), night = E.io2(seg(t, T.ecl + 0.2, T.ecl + 1.2));
    const sp = D.scenery({ th: 0, t, wipe: kn <= 0 ? 'jour' : kn >= 1 ? null : { x: BX, y: 300, r: 2400 * kn, inv: true }, ecl: E.io2(seg(t, T.ecl, T.ecl + 1.0)), jour: 1 - night, night });
    Bk.land(c, cam, {});
    sp.push({ where: 'W', x: 0, y: 0, z: ZS, o: 5, draw: () => stage(c, t, cast) });
    Bk.draw(c, cam, { th: 0, sprites: sp, behind: () => Bk.tufts(cam, {}) });
    // le choc : deux images où tout s'inverse (il est plus grand que sa carte), puis l'onde
    const di = t - T.boom, O = [BX, -270];
    if (di >= 0 && di < 0.17) {
      const A1 = di < 0.085, s = CS * (A1 ? 1.3 : 1.45), b = boss(T.boom + 0.06), sts = [0, 2, 3].map(i => [i, cardState(i, T.boom + 0.12)]);
      c.fillStyle = A1 ? INK : '#fbf6ea'; c.fillRect(0, 0, CN.W, CN.H);
      Bk.camera(c, cam, () => { c.save(); const g = P3(0, 0, ZS); c.translate(g[0], g[1]);
        U(() => { begin(4400); for (let i = 0; i < 28; i++) { const a = i / 28 * TAU + 0.07, r0 = 250 + 70 * hash(i, 1, 5), r1 = 1900; shape([[O[0] + Co(a - 0.018) * r0, O[1] + S(a - 0.018) * r0], [O[0] + Co(a) * r1, O[1] + S(a) * r1], [O[0] + Co(a + 0.05) * r1, O[1] + S(a + 0.05) * r1], [O[0] + Co(a + 0.018) * r0, O[1] + S(a + 0.018) * r0]], A1 ? C.RED : INK, 0); } });
        silhouette(c, A1 ? '#fbf6ea' : INK, () => { const x = G.ctx; sts.forEach(q => { const st = q[1]; x.save(); x.translate(HX[q[0]] + st.dx, st.dy); x.rotate(st.rot); x.fillStyle = '#000'; x.fillRect(-256 * HS + 4, -800 * HS + 4, 512 * HS - 8, 800 * HS - 8); x.restore(); }); });
        silhouette(c, A1 ? '#fbf6ea' : INK, () => { const x = G.ctx; x.save(); x.translate(BX - 256 * s, 40 - 800 * s); x.scale(s, s); U(() => CN.withAmp(1.5, () => Fu.figure(cast.poss, b.P, Object.assign({}, b.o, { flip: true, noGround: true, noMinis: true, noChair: true, noShoes: true, sun: 0, eyeMix: 0, eyeClip: false })))); x.restore(); });
        U(() => { begin(4410); almond(BX, 40 + (206 - 800) * s, 44 * s, 28 * s, '#d8392b', { slit: 1 }); });
        c.restore(); });
    }
    if (di >= 0.17 && di < 1.3) Bk.camera(c, cam, () => { const g = P3(0, 0, ZS), k = (di - 0.17) / 1.13; c.save(); c.translate(g[0], g[1]); c.globalAlpha = (1 - k) * (1 - k);
      U(() => { begin(4420); const r = 260 + 1500 * E.out3(k); ring(O[0], O[1], r, r - 30 * (1 - k) - 6, '#fbf6ea', 4.5); begin(4422); for (let i = 0; i < 20; i++) { const a = i / 20 * TAU + 0.2, r0 = r * 0.84 + 40 * hash(i, 2, 5), r1 = r0 + 150 * (1 - k); line([[O[0] + Co(a) * r0, O[1] + S(a) * r0], [O[0] + Co(a) * r1, O[1] + S(a) * r1]], 6, INK, 0.6); } });
      c.restore(); });
    // éclairs, bandes, fondus
    CN.flash(c, '#c2412b', 0.34 * pulse(t, T.pick, 0.2));
    CN.flash(c, '#fbf6ea', t >= T.rip ? 0.85 * (1 - E.out2(clamp((t - T.rip) / 0.3, 0, 1))) : 0);
    [T.arm, T.head, T.horn, T.crown].forEach((tb, i) => CN.flash(c, '#fbf6ea', (i === 1 ? 0.36 : 0.16) * pulse(t, tb, 0.12)));
    CN.flash(c, '#fbf6ea', di >= 0.17 ? 0.7 * (1 - E.out2(clamp((di - 0.17) / 0.45, 0, 1))) : 0);
    CN.finish(c, { vignette: 0.16 + 0.22 * night });
    CN.bars(c, 1, 92);
    CN.flash(c, '#0c0b10', 1 - E.out2(seg(t, 0, 0.4)));
    CN.flash(c, '#0c0b10', E.in2(seg(t, T.end - 0.3, T.end)));
  }

  window.FILMS = window.FILMS || {};
  window.FILMS.fusion = { dur: T.end, fps: 24, draw(c, t, opt) { const cast = Vi.castOf(opt); G.ctx = c; film(c, Math.min(t, T.end), cast); } };
})();
