// Film de la Révélation (8 s) : en plein combat, le possédé se dévoile (demande de Loïc, 10 déc. 13 h 09 : « une belle animation au moment
// où le traître se dévoile en combat, une par héros choisi bien sûr »). Une version par tablée et par possédé (opt.party, opt.poss),
// comme la fusion et la fin. Pas un mot ; la carte d'arrivée est celle du jeu (flip_<classe>_demon : arcane XV, ciel rouge, cornes, yeux fendus).
// 0 – 1,0      le combat suspendu : les quatre cartes des héros face à deux cartes d'anges
// 1,0 – 2,15   deux battements : sa carte enfle et rougit, des cornes la percent ; ses voisins sursautent et s'écartent
// 2,15         il crève sa carte et en jaillit, déjà à moitié démon (yeux fendus, cornes) ; son chapeau saute
// 2,15 – 3,42  il bondit par-dessus le vide ; une carte face cachée (l'œil, XV) se dresse entre les anges, qui s'écartent ; il s'y perche
// 3,78 – 4,25  il plonge dedans, elle se retourne : sa forme démoniaque
// 4,25         le choc : éclipse, la nuit rouge gagne depuis sa carte ; sa vieille carte trouée est soufflée
// 5,0 – 6,0    les trois autres serrent les rangs, face à lui
// 6,25 – 8,0   l'œil de Melchisédech s'ouvre au-dessus de lui, cligne ; noir
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, A = CN.A, M = CN.M, Bk = CN.Bk, D = CN.D, Vi = CN.Vi, INK = C.INK;
  const { shape, blob, line, tri, begin, hash, clamp, lerp, seg, E, TAU, kf, almond, ring, P3 } = CN;
  const ss = Bk.ss, S = Math.sin, Co = Math.cos, U = Vi.U, ZS = Vi.ZS;
  const T = { b1: 1.0, b2: 1.55, burst: 2.15, apex: 2.78, back: 2.92, land: 3.42, flip: 3.78, open: 4.06, boom: 4.25, close: 5.0, eye: 6.25, wink: 7.15, end: 8.0 };
  const HS = 0.33, HX = [-380, -190, 0, 190], PI = 1, TX = [-200, -190, 12, 205];      // les cartes des héros ; le possédé est la deuxième ; les rangs serrés
  const AS = 0.36, AX0 = [560, 795], AX1 = [462, 902], DX = 682, DS = 0.4;              // les anges, avant et après s'être écartés ; sa carte démoniaque
  const ANGES = ['gabriel', 'seraphin'];
  const EYE = [DX, -468];                                                                 // l'œil de Melchisédech, au-dessus de sa carte
  const pulse = (t, t0, d) => t < t0 ? 0 : Math.max(0, 1 - (t - t0) / d);
  const damp = (d, f, k) => d < 0 ? 0 : Math.exp(-d * k) * Co(d * f);
  const beat = t => pulse(t, T.b1, 0.32) * 0.7 + pulse(t, T.b2, 0.36);                      // les deux battements
  const cardPt = (i, p, st) => { st = st || {}; const x = (p[0] - 256) * HS, y = (p[1] - 800) * HS, r = st.rot || 0; return [HX[i] + (st.dx || 0) + x * Co(r) - y * S(r), (st.dy || 0) + x * S(r) + y * Co(r)]; };

  // ---------------------------------------------------------------- les cartes des héros
  function cardState(i, t) {
    const st = { dx: 0, dy: 0, rot: 0, sq: 0, tint: 0, horn: 0, hole: 0, glow: 0 }, side = i < PI ? -1 : 1;
    if (i === PI) {
      const b = beat(t), red = ss(T.b1, T.burst - 0.1, t);
      st.sq = 0.09 * b; st.dy -= 6 * b; st.glow = Math.max(b, red * (0.5 + 0.5 * S(t * 26)));
      st.tint = red; st.horn = E.back(seg(t, T.b2 + 0.05, T.b2 + 0.4));
      if (t < T.burst) { const k = ss(T.b2 + 0.2, T.burst, t); st.dx += k * 3 * S(t * 67); st.dy += k * 2 * S(t * 53); st.rot += 0.03 * k * S(t * 31); }
      else { const d = t - T.burst; st.hole = 0.6 + 0.4 * E.out3(clamp(d / 0.1, 0, 1)); st.glow = Math.max(0, 1 - d / 0.25); st.horn = 0;
        st.rot += -0.28 * damp(d, 9, 2.6) - 0.05 * (1 - Math.exp(-d * 2)); st.dx += -20 * (1 - Math.exp(-d * 5)); st.dy -= 22 * E.arc(clamp(d / 0.3, 0, 1)); }
      if (t >= T.boom) { const d = t - T.boom; st.dx -= 1050 * d; st.dy += -620 * d + 900 * d * d; st.rot -= 7 * d; }     // soufflée par le choc
      return st;
    }
    // les trois autres : ils sursautent aux battements, s'écartent, le suivent des yeux ; au choc ils reculent, puis serrent les rangs
    const near = Math.abs(i - PI) === 1 ? 1 : 0.6;
    [T.b1, T.b2].forEach((tb, j) => { const d = t - tb - 0.04 * Math.abs(i - PI); if (d > 0) { st.dy -= (6 + 6 * j) * near * E.arc(clamp(d / 0.24, 0, 1)); st.rot += 0.05 * side * near * damp(d, 16, 6); } });
    const away = ss(T.b2, T.b2 + 0.3, t) * (1 - ss(T.land, T.land + 0.6, t));
    st.rot += 0.1 * side * away * near; st.dx += 14 * side * away * near + away * 1.4 * S(t * 61 + i);
    st.dy -= 24 * near * E.arc(clamp((t - T.burst) / 0.34, 0, 1));
    const watch = ss(T.burst + 0.3, T.burst + 0.8, t) * (1 - ss(T.boom, T.boom + 0.3, t)); st.rot += 0.06 * watch;
    if (t >= T.boom) {
      const d = t - T.boom, back = E.out3(clamp(d / 0.3, 0, 1)), j = [0, 0, 1, 2][i], rec = E.io2(seg(t, T.close + 0.08 * j, T.close + 0.75 + 0.08 * j));
      st.dx += -(46 + 10 * (3 - i)) * back * (1 - rec) + (TX[i] - HX[i]) * rec; st.rot += -0.26 * back * (1 - rec) + 0.08 * rec;
      st.dy -= 16 * E.arc(clamp(d / 0.4, 0, 1)) + (rec > 0 && rec < 1 ? 16 * Math.abs(S(rec * Math.PI * 3)) : 0);
      const guard = ss(T.close + 0.9, T.close + 1.2, t); st.sq += 0.05 * guard * (0.5 + 0.5 * S(t * 4.4 + i));       // en garde
    }
    return st;
  }
  function heroCard(i, name, t, st) {
    const c = G.ctx; c.save(); c.translate(HX[i] + st.dx, st.dy); c.rotate(st.rot); if (st.sq) c.scale(1 + st.sq * 0.4, 1 - st.sq);
    c.translate(-256 * HS, -800 * HS); c.scale(HS, HS);
    if (st.horn > 0.01) U(() => { begin(5000 + i); CN.withLw(2.2, () => A.horns(256, 40, 330, st.horn, st.horn, '#2a2330')); });
    window.drawCard(A.CLASSE[name], c, 'idle', t + 11 + i * 0.37, 0, 0);
    if (st.tint > 0.01) { c.save(); c.globalCompositeOperation = 'multiply'; c.globalAlpha = clamp(st.tint, 0, 1) * 0.8; c.fillStyle = '#c2412b'; c.fillRect(40, 96, 432, 592); c.restore(); }
    if (st.hole > 0.01 && Vi.hole) Vi.hole(st.hole);
    if (st.glow > 0.01) U(() => { c.save(); c.globalAlpha *= clamp(st.glow, 0, 1); begin(5010 + i); CN.withAmp(1.5, () => line([[10, 10], [502, 10], [502, 790], [10, 790], [10, 10]], 24, C.RED, 1.5)); c.restore(); });
    c.restore();
  }

  // ---------------------------------------------------------------- les anges : ils s'écartent pour lui faire place, sursautent au choc
  function angelState(j, t) {
    const side = j ? 1 : -1, k = E.io2(seg(t, T.back - 0.12, T.back + 0.4)), st = { x: lerp(AX0[j], AX1[j], k), dy: 0, rot: 0, sq: 0 };
    st.rot += 0.08 * side * E.arc(k) - 0.04 * side * ss(T.burst, T.burst + 0.3, t) * (1 - ss(T.back, T.back + 0.3, t));
    const d = t - T.boom; if (d > 0) { st.rot += 0.24 * side * damp(d, 11, 3.2); st.dy -= 18 * E.arc(clamp(d / 0.3, 0, 1)); st.sq -= 0.08 * damp(d, 20, 6); }
    st.dy -= 4 * S(t * 1.7 + j * 2);
    return st;
  }
  function angelCard(j, t) {
    const c = G.ctx, st = angelState(j, t); c.save(); c.translate(st.x, st.dy); c.rotate(st.rot); if (st.sq) c.scale(1 + st.sq * 0.4, 1 - st.sq);
    c.translate(-256 * AS, -800 * AS); c.scale(AS, AS); window.drawCard(ANGES[j], c, 'idle', t + 5 + j * 1.3, 0, 0); c.restore();
  }

  // ---------------------------------------------------------------- sa carte : face cachée (l'œil, XV), elle se dresse, il s'y perche, elle se retourne
  function backFace(t) {
    U(() => CN.withAmp(1.1, () => {
      begin(5100); shape([[10, 10], [502, 10], [502, 790], [10, 790]], C.CREAM, 6);
      begin(5101); shape([[40, 40], [472, 40], [472, 760], [40, 760]], '#2a2330', 5);
      begin(5102); for (let i = 0; i < 9; i++) { const a = i / 9 * TAU + 0.3, r0 = 118, r1 = 196 + 22 * (i % 2); line([[256 + Co(a) * r0, 400 + S(a) * r0 * 1.2], [256 + Co(a) * r1, 400 + S(a) * r1 * 1.2]], 7, '#c2412b', 0.6); }
      almond(256, 400, 108, 66, '#e0ac35', { slit: 1, white: '#efe4c8', lw: 1.4, ly: 0.1 * S(t * 2.1) });
      begin(5103); [[96, 96], [416, 96], [96, 704], [416, 704]].forEach((p, i) => { begin(5104 + i); CN.spark(p[0], p[1], 14, i % 2 ? C.RED : C.YELLOW, i); });
      begin(5110); line([[214, 96], [250, 150]], 8, C.CREAM, 0.4); line([[250, 96], [214, 150]], 8, C.CREAM, 0.4); line([[268, 96], [284, 150], [300, 96]], 8, C.CREAM, 0.4);   // XV
    }));
  }
  function demonCard(c, t, n) {
    const rise = E.back(seg(t, T.back, T.back + 0.34)), k = seg(t, T.flip, T.open + 0.02), sx = Co(Math.PI * k);
    if (rise <= 0) return;
    const d = t - T.boom, thump = d > 0 ? 0.1 * damp(d, 24, 7) : 0, land = t > T.land ? 0.07 * damp(t - T.land, 26, 9) : 0;
    c.save(); c.translate(DX, 0); c.scale(Math.max(0.002, Math.abs(sx)) * (1 + thump * 0.5 + land * 0.4), rise * (1 + 0.06 * S(Math.PI * k)) * (1 - thump - land));
    c.translate(-256 * DS, -800 * DS); c.scale(DS, DS);
    if (sx >= 0) backFace(t); else window.drawCard(A.CLASSE[n] + '_demon', c, 'idle', t + 3, 0, 0);
    const glow = Math.max(pulse(t, T.open, 0.5), 0.5 * pulse(t, T.land, 0.3));
    if (glow > 0) U(() => { c.save(); c.globalAlpha *= glow; begin(5120); CN.withAmp(1.5, () => line([[10, 10], [502, 10], [502, 790], [10, 790], [10, 10]], 26, C.YELLOW, 1.5)); c.restore(); });
    c.restore();
  }

  // ---------------------------------------------------------------- le possédé hors de sa carte
  function puppet(t, n) {
    if (t < T.burst || t >= T.open) return null;
    const a = M.AT[n], O = cardPt(PI, [256, 520]), top = -800 * DS;
    const u = kf(t, [[T.burst, 0.78], [T.burst + 0.22, 1.32, E.out3], [T.apex, 1.18, E.io2], [T.land, 1.0, E.io2], [T.flip + 0.12, 1.0], [T.open - 0.04, 0.12, E.in2]]);
    const mid0 = top + a.mid[1];                                                                     // le milieu de son corps quand il est perché
    const x = kf(t, [[T.burst, O[0]], [T.burst + 0.22, -130, E.out3], [T.apex, 230, E.io2], [T.land, DX, E.in2], [T.flip, DX], [T.flip + 0.12, DX], [T.open, DX]]);
    const y = kf(t, [[T.burst, O[1]], [T.burst + 0.22, -270, E.out3], [T.apex, -380, E.out2], [T.land, mid0, E.in2], [T.flip, mid0], [T.flip + 0.12, mid0 - 70, E.out2], [T.open - 0.04, -400 * DS, E.in2]]);
    const dem = 0.3 + 0.7 * E.io2(seg(t, T.burst + 0.1, T.apex));
    const fly = Object.assign({}, M.pose(n, 'fly', t, t * 30), M.armed(n)), men = Object.assign({}, M.pose(n, 'menace', t), M.armed(n));
    let po, rot = 0, flip = false, alpha = 1;
    if (t < T.land) {
      const k = seg(t, T.burst, T.land); po = M.mix(fly, men, ss(0.35, 0.55, k) * (1 - ss(0.75, 0.95, k)));
      rot = n === 'rat' || n === 'dog' ? TAU * E.io2(seg(t, T.burst + 0.15, T.apex + 0.2)) : 0.3 * E.arc(k);
    } else if (t < T.flip + 0.12) {                                                                  // perché sur sa carte, menaçant
      const d = t - T.land, sq = 0.3 * (1 - E.out3(clamp(d / 0.3, 0, 1)));
      po = Object.assign({}, men, { sq: sq + 0.12 * ss(T.flip - 0.06, T.flip + 0.1, t) }); flip = true;
    } else {                                                                                         // il plonge dans la carte, tête la première
      const k = seg(t, T.flip + 0.12, T.open - 0.04); po = fly; rot = Math.PI * 0.9 * E.io2(k) * (n === 'rat' ? -1 : 1); alpha = 1 - ss(0.55, 0.85, k); flip = true;
    }
    po = Object.assign({}, po, { demon: dem, slit: 1, hornL: E.back(seg(t, T.burst + 0.05, T.burst + 0.3)), hornR: E.back(seg(t, T.burst + 0.12, T.burst + 0.37)), hat: 0, blink: 0, wide: true });
    // (x, y) : le milieu de son corps ; ses pieds s'en déduisent selon sa rotation ; perché, ses pieds sont sur le haut de la carte
    const my = a.mid[1] * u, perch = t >= T.land && t < T.flip + 0.12;
    return { pl: { x: perch ? DX : x + my * S(rot), y: perch ? top - (y - mid0) * 0 : y - my * Co(rot), u, flip, rot, alpha }, pose: po };
  }
  // le chapeau : il saute à l'éclatement et retombe au pied de la carte trouée ; le choc l'emporte
  function hat(t, n) {
    if (t < T.burst) return; const d = t - T.burst, O = cardPt(PI, [256, 250]), k = clamp(d / 0.7, 0, 1), db = t - T.boom;
    let x = O[0] - 70 * k, y = lerp(O[1], -6, k * k) - 140 * E.arc(k), rot = -5 * k + (k >= 1 ? 0.25 : 0);
    if (db > 0) { x -= 1050 * db; y += -500 * db + 800 * db * db; rot -= 9 * db; }
    M.hat(n, x, y, 1.1, rot, k >= 1 && db < 0 ? 0.12 * damp(d - 0.7, 20, 7) : 0);
  }
  // les lambeaux de sa carte quand il la crève (repère de la scène)
  function shreds(t) {
    const d = t - T.burst; if (d < 0 || d > 1.4) return; const c = G.ctx, O = cardPt(PI, [256, 392]);
    U(() => { for (let i = 0; i < 20; i++) { const a = hash(i, 1, 51) * TAU, sp = 170 + 480 * hash(i, 2, 51), x = O[0] + Co(a) * sp * d * (1 - 0.25 * d), y = O[1] + S(a) * sp * 0.8 * d - 150 * d + 620 * d * d, r = 8 + 14 * hash(i, 3, 51), rot = a + d * (6 + 9 * hash(i, 4, 51)) * (i % 2 ? 1 : -1);
      if (y > -4) continue; c.save(); c.globalAlpha *= clamp((1.4 - d) / 0.4, 0, 1); begin(5200 + i); CN.at(x, y, rot, 1, () => shape([[-r, -r * 0.5], [r * 0.9, -r * 0.7], [r * 0.5, r * 0.6], [-r * 0.7, r * 0.5]], ['#fbf6ea', C.CREAM, '#c2412b', '#fbf6ea', C.YELLOW][i % 5], 3)); c.restore(); } });
  }
  // sa traînée de braises pendant le bond
  function trail(t, n) {
    if (t < T.burst + 0.05 || t > T.land + 0.5) return; const c = G.ctx;
    U(() => { for (let i = 0; i < 18; i++) { const tb = T.burst + 0.05 + i * 0.065, age = t - tb; if (age < 0 || age > 0.55) continue; const p = puppet(tb, n); if (!p) continue;
      c.save(); c.globalAlpha *= 1 - age / 0.55; begin(5300 + i); CN.spark(p.pl.x + 30 * (hash(i, 1, 61) - 0.5), p.pl.y - 50 * p.pl.u + 40 * age, (10 + 8 * hash(i, 2, 61)) * (1 - 0.5 * age / 0.55), i % 3 ? C.RED : C.YELLOW, i); c.restore(); } });
  }

  // ---------------------------------------------------------------- l'œil de Melchisédech
  function eye(t) {
    const k = E.back(seg(t, T.eye, T.eye + 0.4)); if (k <= 0) return;
    const w = T.wink, bl = t > w && t < w + 0.22 ? 1 - Math.abs((t - w) / 0.11 - 1) : 0, open = k * (1 - bl) * (1 + 0.04 * S(t * 3));
    U(() => {
      begin(5400); for (let i = 0; i < 12; i++) { const a = -Math.PI + (i + 0.5) / 12 * Math.PI, r0 = 104 * k, r1 = r0 + (34 + 14 * (i % 2)) * k; line([[EYE[0] + Co(a) * r0, EYE[1] + S(a) * r0 * 0.7], [EYE[0] + Co(a) * r1, EYE[1] + S(a) * r1 * 0.7]], 6, '#e0ac35', 0.6); }
      almond(EYE[0], EYE[1], 96 * (0.6 + 0.4 * k), 56, '#d8392b', { slit: 1, open, white: '#efe4c8', lx: 0.25 * S(t * 1.3) - 0.3, ly: 0.35, lashes: true });
    });
  }

  // ---------------------------------------------------------------- la scène
  function stage(c, t, cast) {
    const n = cast.poss, names = [cast.allies[0], n, cast.allies[1], cast.allies[2]];
    const sts = [0, 1, 2, 3].map(i => cardState(i, t));
    [0, 1].forEach(j => angelCard(j, t));
    [0, 2, 3, 1].forEach(i => heroCard(i, names[i], t, sts[i]));
    hat(t, n);
    shreds(t);
    const p = puppet(t, n);
    const dive = t >= T.flip + 0.12;
    if (p && dive) demonCard(c, t, n);
    trail(t, n);
    if (p) { c.save(); if (p.pl.alpha < 1) c.globalAlpha *= clamp(p.pl.alpha, 0, 1); M.draw(n, p.pl, p.pose); c.restore(); }
    if (!(p && dive)) demonCard(c, t, n);
    eye(t);
    // éclats
    U(() => {
      const star = (t0, q, r, col, dur, seed) => { const a = pulse(t, t0, dur || 0.25); if (a > 0) { c.save(); c.globalAlpha *= a; begin(5500 + seed); CN.bang(q[0], q[1], r * (1.3 - 0.5 * a), col, 9, t0 + seed, 4); c.restore(); } };
      const O = cardPt(PI, [256, 392]);
      star(T.b2, [O[0], O[1] - 10], 110, C.RED, 0.22, 1); star(T.burst, O, 190, '#fbf6ea', 0.3, 2);
      star(T.land, [DX, -800 * DS], 80, C.YELLOW, 0.22, 3); star(T.open, [DX, -400 * DS], 210, '#fbf6ea', 0.17, 4);
      // après le choc : des braises montent autour de sa carte
      const de = t - T.boom - 0.15; if (de > 0) for (let i = 0; i < 16; i++) { const life = 1.1 + 0.9 * hash(i, 1, 71), h0 = hash(i, 2, 71), ph = (de / life + h0) % 1, born = Math.floor(de / life + h0); if (born < 1 && ph < h0) continue;
        const x = DX + (hash(i, 3 + born, 71) - 0.5) * 620, y = -30 - 460 * ph - 60 * hash(i, 4, 71); c.save(); c.globalAlpha *= E.arc(ph) * Math.min(1, de * 2); begin(5520 + i); CN.spark(x + 14 * S(de * 3 + i), y, 7 + 7 * hash(i, 5, 71), i % 3 ? C.RED : C.YELLOW, de * 2 + i); c.restore(); }
    });
  }
  // la nuit rouge : derrière les cartes, elle teinte le ciel et la page depuis sa carte
  function redSky(c, t) {
    const k = E.out3(seg(t, T.boom - 0.05, T.boom + 1.4)); if (k <= 0) return;
    const R = 120 + 1500 * k, g = c.createRadialGradient(DX, -260, R * 0.15, DX, -260, R);
    g.addColorStop(0, 'rgba(194,65,43,1)'); g.addColorStop(0.5, 'rgba(194,65,43,0.85)'); g.addColorStop(1, 'rgba(194,65,43,0.35)');
    c.save(); c.globalCompositeOperation = 'multiply'; c.fillStyle = g; c.fillRect(DX - R, -260 - R, 2 * R, 2 * R); c.restore();
  }

  // ---------------------------------------------------------------- le film
  function film(c, t, cast) {
    CN.V.kx = 0; CN.V.ky = 0; G.amp = 1.3; G.step = 11; G.lwk = 0.86;
    const L = Math.log, cam = {
      x: kf(t, [[0, 290], [0.75, 280, E.io2], [T.burst - 0.05, -170, E.io2], [T.burst + 0.2, -130, E.out3], [T.apex, 230, E.io2], [T.land, 640, E.io2], [T.flip + 0.12, 670, E.io2], [T.open, 682, E.io2], [T.boom + 0.25, 682], [T.close + 0.7, 300, E.io2], [T.eye, 330, E.io2], [T.end, 600, E.io2]]),
      y: kf(t, [[0, 170], [0.75, 170], [T.burst - 0.05, 150, E.io2], [T.burst + 0.2, 200, E.out3], [T.apex, 370, E.io2], [T.land, 330, E.io2], [T.flip + 0.12, 300, E.io2], [T.open, 240, E.io2], [T.boom + 0.25, 230], [T.close + 0.7, 200, E.io2], [T.eye, 240, E.io2], [T.end, 285, E.io2]]),
      z: ZS,
      zoom: Math.exp(kf(t, [[0, L(1.3)], [0.75, L(1.32), E.io2], [T.burst - 0.05, L(2.15), E.io2], [T.burst + 0.2, L(1.95), E.out3], [T.apex, L(1.6), E.io2], [T.land, L(2.0), E.io2], [T.flip + 0.12, L(2.05), E.io2], [T.open, L(1.95), E.io2], [T.boom + 0.25, L(1.85)], [T.close + 0.7, L(1.3), E.io2], [T.eye, L(1.33), E.io2], [T.end, L(1.7), E.io2]])),
    };
    let sh = [0, 0]; const add = q => { sh = [sh[0] + q[0], sh[1] + q[1]]; };
    add(CN.shake(t - T.b1, 5, 0.2)); add(CN.shake(t - T.b2, 9, 0.25)); add(CN.shake(t - T.burst, 22, 0.5)); add(CN.shake(t - T.land, 10, 0.3)); add(CN.shake(t - T.boom, 34, 0.9)); add(CN.shake(t - T.wink, 6, 0.25));
    const rum = t < T.burst ? ss(T.b2, T.burst, t) : 0; if (rum > 0) add([rum * 3 * S(t * 71), rum * 3 * S(t * 59)]);
    cam.sx = sh[0]; cam.sy = sh[1];
    // le décor : le jour ; au choc, éclipse et la nuit gagne depuis sa carte
    const night = 0.3 * E.io2(seg(t, T.boom, T.boom + 1.1));
    const sp = D.scenery({ th: 0, t, wipe: 'jour', ecl: E.io2(seg(t, T.boom - 0.5, T.boom + 0.5)), jour: 1 - night, night }).filter(s => !(s.z === 600 && s.h === 250));
    Bk.land(c, cam, {});
    sp.push({ where: 'W', x: 0, y: 0, z: ZS, o: 4.5, draw: () => redSky(c, t) });
    sp.push({ where: 'W', x: 0, y: 0, z: ZS, o: 5, draw: () => stage(c, t, cast) });
    Bk.draw(c, cam, { th: 0, sprites: sp, behind: () => Bk.tufts(cam, {}) });
    // le choc : deux images où tout s'inverse (sa carte, les cartes des héros en découpe), puis l'onde
    const di = t - T.boom, O = [DX, -400 * DS];
    if (di >= 0 && di < 0.17) {
      const A1 = di < 0.085, sts = [0, 2, 3].map(i => [i, cardState(i, T.boom + 0.1)]), w = 256 * DS * 1.06, h = 800 * DS * 1.06;
      c.fillStyle = A1 ? INK : '#fbf6ea'; c.fillRect(0, 0, CN.W, CN.H);
      Bk.camera(c, cam, () => { c.save(); const g = P3(0, 0, ZS); c.translate(g[0], g[1]);
        U(() => { begin(5610); for (let i = 0; i < 28; i++) { const a = i / 28 * TAU + 0.07, r0 = 170 + 60 * hash(i, 1, 9), r1 = 2200; shape([[O[0] + Co(a - 0.02) * r0, O[1] + S(a - 0.02) * r0], [O[0] + Co(a) * r1, O[1] + S(a) * r1], [O[0] + Co(a + 0.05) * r1, O[1] + S(a + 0.05) * r1], [O[0] + Co(a + 0.02) * r0, O[1] + S(a + 0.02) * r0]], A1 ? C.RED : INK, 0); } });
        U(() => { const col = A1 ? '#fbf6ea' : INK; sts.forEach(q => { const st = q[1]; c.save(); c.translate(HX[q[0]] + st.dx, st.dy); c.rotate(st.rot); begin(5630 + q[0]); shape([[-256 * HS + 4, 0], [-256 * HS + 4, -800 * HS + 4], [256 * HS - 4, -800 * HS + 4], [256 * HS - 4, 0]], col, 0); c.restore(); });
          begin(5640); shape([[DX - w, 0], [DX - w, -h], [DX + w, -h], [DX + w, 0]], col, 0);
          [0, 1].forEach(j => { const st = angelState(j, T.boom + 0.1); begin(5642 + j); shape([[st.x - 256 * AS, 0], [st.x - 256 * AS, -800 * AS], [st.x + 256 * AS, -800 * AS], [st.x + 256 * AS, 0]], col, 0); }); });
        U(() => { begin(5650); almond(DX, -h * 0.55, 46, 28, '#d8392b', { slit: 1, white: A1 ? INK : '#fbf6ea' }); });
        c.restore(); });
    }
    if (di >= 0.17 && di < 1.3) Bk.camera(c, cam, () => { const g = P3(0, 0, ZS), k = (di - 0.17) / 1.13; c.save(); c.translate(g[0], g[1]); c.globalAlpha = (1 - k) * (1 - k);
      U(() => { begin(5600); const r = 200 + 1500 * E.out3(k); ring(O[0], O[1], r, r - 30 * (1 - k) - 6, '#fbf6ea', 4.5); begin(5602); for (let i = 0; i < 20; i++) { const a = i / 20 * TAU + 0.2, r0 = r * 0.84 + 40 * hash(i, 2, 7), r1 = r0 + 150 * (1 - k); line([[O[0] + Co(a) * r0, O[1] + S(a) * r0], [O[0] + Co(a) * r1, O[1] + S(a) * r1]], 6, INK, 0.6); } });
      c.restore(); });
    // éclairs, bandes, fondus
    CN.flash(c, '#c2412b', 0.1 * pulse(t, T.b1, 0.2) + 0.18 * pulse(t, T.b2, 0.24));
    CN.flash(c, '#fbf6ea', t >= T.burst ? 0.8 * (1 - E.out2(clamp((t - T.burst) / 0.3, 0, 1))) : 0);
    CN.flash(c, '#fbf6ea', di >= 0.17 ? 0.7 * (1 - E.out2(clamp((di - 0.17) / 0.45, 0, 1))) : 0);
    CN.flash(c, '#c2412b', 0.18 * pulse(t, T.wink, 0.3));
    CN.finish(c, { vignette: 0.16 + 0.24 * night });
    CN.bars(c, 1, 92);
    CN.flash(c, '#0c0b10', 1 - E.out2(seg(t, 0, 0.35)));
    CN.flash(c, '#0c0b10', E.in2(seg(t, T.end - 0.35, T.end)));
  }

  window.FILMS = window.FILMS || {};
  window.FILMS.revelation = { dur: T.end, fps: 24, draw(c, t, opt) { const cast = Vi.castOf(opt); G.ctx = c; film(c, Math.min(t, T.end), cast); } };
  Vi.RT = T;
})();
