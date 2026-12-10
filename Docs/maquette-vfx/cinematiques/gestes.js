// Les gestes des héros : des poses toutes faites (repos, élan, bond, coup, course, joie, pantin…) pour chaque animal,
// et de quoi savoir où sont leurs cornes, leur chapeau, leur dos (pour y attacher des fils, y poser un chapeau).
(function () {
  const CN = window.CN, A = CN.A, C = CN.col, G = CN.G, E = CN.E, INK = C.INK;
  const { clamp, lerp, TAU, mixv, hash, begin, shape, blob, line, limb, dot, tri, at } = CN;
  const M = CN.M = {};
  const ID = { rat: 1, toad: 2, owl: 3, snake: 4, fish: 5, dog: 6, taupe: 7, cat: 8 };
  M.blink = (t, n) => (((t + (ID[n] || 0) * 1.37) % 3.3) < 0.13 ? 1 : 0);
  const S = Math.sin;

  // l'arme en main (le Rat son couteau, le Crapaud son épée)
  M.armed = n => n === 'rat' ? { hold: A.knife } : n === 'toad' ? { armR: 0.25, hold: A.sword } : {};

  // ---------------------------------------------------------------- les poses
  // kind : idle, ready (élan), fly (bond), strike (coup), fall, look (lève la tête), cheer (joie), run, walk, sit, limp (pantin mou), menace (pantin dressé)
  M.pose = function (n, kind, t, ph) {
    t = t || 0; ph = ph === undefined ? t * 20 : ph; const s = S(t * 2.2 + (ID[n] || 0)), b = M.blink(t, n);
    switch (n) {
      case 'rat': switch (kind) {
        case 'ready': return { lean: -0.22, sq: 0.14, armR: -2.5, legL: [-22, -3], legR: [16, -3], tail: 1, mouth: 0.4 };
        case 'fly': return { lean: 0.32, armR: -0.5, legL: [-24, -12], legR: [-2, -20], tail: -0.6, mouth: 0.8, flop: -0.8 };
        case 'strike': return { lean: 0.6, armR: 0.95, legL: [-24, -12], legR: [-2, -20], tail: -1, mouth: 1, flop: 1 };
        case 'fall': return { lean: -0.3, armR: -1.3, armL: -1.9, legL: [-20, -14], legR: [10, -18], tail: 1, mouth: 0.9, flop: -1, wide: true };
        case 'look': return { armR: 0.6, head: -0.38, tail: 0.3 * S(t * 2), look: [0.2, -1], blink: b };
        case 'cheer': return { armR: -1.15 + 0.2 * S(ph), armL: -1.95 - 0.2 * S(ph), happy: true, dy: 14 * Math.abs(S(ph * 0.5)), flop: S(ph), tail: S(ph * 0.5), mouth: 0.7 };
        case 'run': return A.ratRun(ph, 1);
        case 'walk': return Object.assign(A.ratRun(ph, 0.5), { lean: 0.05, blink: b });
        case 'sit': return { dy: -27, legL: [16, -29], legR: [30, -27], lean: -0.16, armR: 1.25, armL: 1.9, tail: 0.2, blink: b };
        case 'limp': return { armR: 1.5, armL: 1.75, head: 0.55, tail: -0.5, blink: 1, flop: 1, legL: [-10, -1], legR: [8, -1] };
        case 'menace': return { armR: -1.05, armL: 2.4, head: -0.1, tail: 0.8, mouth: 0.9, flop: -0.3, legL: [-14, -2], legR: [14, -2] };
        default: return { armR: 0.55 + 0.06 * s, tail: 0.5 * S(t * 1.7), flop: 0.12 * s, blink: b };
      }
      case 'toad': switch (kind) {
        case 'ready': return { q: 0.95, armR: -2.7, lean: -0.08 };
        case 'fly': return { q: -0.25, lean: 0.4, armR: -0.9, mouth: 0.7 };
        case 'strike': return { q: -0.1, lean: 0.5, armR: 0.85, mouth: 1 };
        case 'fall': return { q: -0.2, lean: -0.25, armR: -1.2, armL: -2.0, mouth: 1, wide: true };
        case 'look': return { q: 0.08 + 0.04 * s, look: [0.2, -1], blink: b };
        case 'cheer': { const h = A.toadHop(ph / TAU, 26); return Object.assign(h, { armR: -1.0, armL: -2.1, happy: true, mouth: 0.6 }); }
        case 'run': { const h = A.toadHop(ph / TAU, 30); return Object.assign(h, { lean: 0.22 }); }
        case 'walk': { const h = A.toadHop(ph / TAU, 13); return Object.assign(h, { lean: 0.06, blink: b }); }
        case 'sit': return { q: 0.62, blink: b };
        case 'limp': return { q: -0.22, armR: 1.45, armL: 1.7, blink: 1 };
        case 'menace': return { q: -0.1, armR: -0.95, armL: 2.3, mouth: 0.9 };
        default: return { q: 0.1 + 0.05 * s, blink: b };
      }
      case 'owl': switch (kind) {
        case 'ready': return { wingL: 2.2, wingR: 2.2, sq: 0.12, peck: -0.15 };
        case 'fly': return { wingL: 1.7 + 0.9 * S(ph), wingR: 1.7 + 0.9 * S(ph), lean: 0.6, peck: 0.2, feet: 1 };
        case 'strike': return { wingL: 0.5, wingR: 0.5, lean: 0.8, peck: 0.75, feet: 1 };
        case 'fall': return { wingL: 2.5 + 0.3 * S(ph), wingR: 2.5 + 0.3 * S(ph), lean: -0.2, feet: 1, wide: true };
        case 'look': return { wingL: 0.05, wingR: 0.05, peck: -0.3, look: [0.2, -1], blink: b };
        case 'cheer': return { wingL: 2.0 + 0.5 * S(ph), wingR: 2.0 + 0.5 * S(ph), happy: true, dy: 12 * Math.abs(S(ph * 0.5)), feet: S(ph) };
        case 'run': return { wingL: 1.6 + 0.9 * S(ph), wingR: 1.6 + 0.9 * S(ph), dy: 30 + 9 * S(ph - 1.2), lean: 0.32, feet: 1 };
        case 'walk': return { wingL: 0.08, wingR: 0.08, feet: S(ph), rot: 0.07 * S(ph), dy: 3 * Math.abs(S(ph)), blink: b };
        case 'sit': return { wingL: 0.05, wingR: 0.05, sq: 0.08, blink: b };
        case 'limp': return { wingL: 0.12, wingR: 0.12, shut: true, peck: 0.45, feet: -1 };
        case 'menace': return { wingL: 2.1, wingR: 2.1, peck: -0.1, feet: 1 };
        default: return { wingL: 0.04 + 0.03 * s, wingR: 0.04 + 0.03 * s, peck: 0.02 * s, blink: b };
      }
      case 'snake': switch (kind) {
        case 'ready': return { rise: 0.45, sway: -3.2, nod: -1 };
        case 'fly': return { path: [[-78, -14], [-46, -26 + 5 * S(ph)], [-16, -20 - 5 * S(ph)], [14, -32], [44, -36]], mouth: 1 };
        case 'strike': return { path: [[-82, -18], [-50, -24], [-18, -26], [16, -32], [50, -34]], mouth: 0.12, tongue: 0 };
        case 'fall': return { path: [[-40, -70], [-52, -40], [-22, -22], [-6, -48], [-28, -74], [6, -96], [34, -84]], mouth: 1, wide: true };
        case 'look': return { sway: 0.8 * S(t * 1.5), nod: -1.6, look: [0.2, -1], blink: b, tongue: 0 };
        case 'cheer': return { sway: 4 * S(ph * 0.5), rise: 1.12, happy: true, mouth: 0.5 };
        case 'run': return { wave: true, ph: -ph, up: 0.35 };
        case 'walk': return { wave: true, ph: -ph, up: 0.9, blink: b };
        case 'sit': return { sway: 0.6 * s, rise: 0.8, blink: b, tongue: 0 };
        case 'limp': return { path: [[-4, -2], [7, -28], [-5, -54], [4, -80], [-2, -104], [20, -118]], shut: true, tongue: 0 };
        case 'menace': return { path: [[-4, -2], [-12, -30], [6, -56], [-8, -82], [6, -106], [34, -112]], mouth: 1 };
        default: return { sway: 1.2 * S(t * 1.5), tongue: ((t * 0.9 + 0.3) % 1.7) < 0.25 ? 1 : 0, blink: b };
      }
      case 'fish': switch (kind) {
        case 'ready': return { sq: 0.16, lean: -0.15, slosh: -1 };
        case 'fly': return { lean: 0.4, legL: [-20, -10], legR: [4, -14], slosh: -1, tilt: -0.3, mouth: 1 };
        case 'strike': return { lean: 0.6, legL: [-26, -8], legR: [22, -16], slosh: 1, tilt: 0.3, mouth: 1 };
        case 'fall': return { lean: -0.3, legL: [-20, -12], legR: [16, -14], slosh: S(ph), tilt: 0.4, mouth: 1, wide: true };
        case 'look': return { slosh: 0.3 * s, tilt: -0.5, look: [0.2, -1], blink: b };
        case 'cheer': return { happy: true, slosh: S(ph), tilt: 0.25 * S(ph), dy: 12 * Math.abs(S(ph * 0.5)), mouth: 1 };
        case 'run': return A.fishRun(ph, 1);
        case 'walk': return Object.assign(A.fishRun(ph, 0.5), { lean: 0.03, blink: b });
        case 'sit': return { dy: -15, legL: [14, -17], legR: [26, -16], slosh: 0.2 * s, blink: b };
        case 'limp': return { legL: [-11, -1], legR: [11, -1], slosh: 0.5, tilt: 0.6, blink: 1 };
        case 'menace': return { legL: [-16, -3], legR: [16, -3], slosh: -0.6, tilt: -0.2, mouth: 1 };
        default: return { slosh: 0.35 * s, tilt: 0.1 * S(t * 1.3), blink: b };
      }
      case 'dog': switch (kind) {
        case 'ready': return { sq: 0.14, lean: -0.2, mouth: 1, tail: -0.4, prop: t * 20 };
        case 'fly': return { lean: 0.35, legL: [-42, -14], legR: [36, -16], mouth: 1, tail: -1.6, prop: ph * 2 };
        case 'strike': return { lean: 0.5, legL: [-42, -14], legR: [36, -16], tail: -1.8, prop: ph * 2, head: 0.2 };
        case 'fall': return { lean: -0.25, legL: [-34, -16], legR: [30, -18], mouth: 1, tail: 0.6, prop: ph * 2, wide: true };
        case 'look': return { head: -0.4, tail: -1 + 0.4 * S(t * 7), prop: t * 9, look: [0.2, -1], blink: b };
        case 'cheer': return { happy: true, mouth: 1, tail: -1 + 0.7 * S(ph * 2), prop: ph * 3, dy: 14 * Math.abs(S(ph * 0.5)) };
        case 'run': return A.dogRun(ph, 1);
        case 'walk': return Object.assign(A.dogRun(ph, 0.5), { lean: 0.03, blink: b });
        case 'sit': return { dy: -12, legL: [-30, -14], legR: [26, -14], tail: -1 + 0.5 * S(t * 6), prop: t * 5, blink: b };
        case 'limp': return { legL: [-24, -1], legR: [20, -1], head: 0.55, tail: 1.3, blink: 1, prop: 0 };
        case 'menace': return { legL: [-28, -3], legR: [24, -3], head: -0.15, tail: -1.9, mouth: 1, prop: 0 };
        default: return { tail: -1.0 + 0.45 * S(t * 7), prop: t * 9, blink: b };
      }
      case 'taupe': { const C2 = Math.cos; switch (kind) {
        case 'walk': return { step: S(ph), head: 0.05 * S(ph), lean: 0.06, dy: 3 * Math.abs(S(ph)), hand: [46 + 4 * S(ph), -58 - 3 * Math.abs(S(ph))], cane: [78 + 16 * S(ph), -9 * Math.max(0, C2(ph))], arm2: [-38 - 9 * S(ph), -42] };
        case 'run': return { step: S(ph), head: 0.07 * S(ph), lean: 0.16, dy: 6 * Math.abs(S(ph)), hand: [48, -64], cane: [84 + 12 * S(ph), -20], arm2: [-44 - 10 * S(ph), -52], mouth: 0.6 };
        case 'cheer': return { smile: true, eyes: 0.7, hand: [40, -98 - 8 * Math.abs(S(ph * 0.5))], cane: [58 + 10 * S(ph * 0.5), -150], arm2: [-46, -92 - 8 * Math.abs(S(ph * 0.5 + 1))], head: -0.12, dy: 12 * Math.abs(S(ph * 0.5)), mouth: 0.5 };
        case 'carried': return { hand: [50, -70 + 8 * S(ph * 1.3)], cane: [86, -40 + 14 * S(ph * 1.3)], arm2: [-50 + 6 * S(ph), -74 + 10 * S(ph * 1.7)], step: S(ph * 0.7) * 0.6, head: 0.1 * S(ph), mouth: 0.9, eyes: -0.5 };
        case 'ride': return { hand: [46, -66 + 4 * S(ph * 1.3)], cane: [116, -80 + 9 * S(ph * 1.3)], arm2: [-34, -42 + 5 * S(ph)], head: 0.08 * S(ph), mouth: 0.9, eyes: -0.5, lean: 0.1 };
        case 'call': return { hand: [42 + 6 * S(ph), -104 - 6 * Math.abs(S(ph))], cane: [42 + 34 * S(ph), -172], arm2: [-46, -96 + 10 * S(ph + 1)], head: -0.12, mouth: 0.85, eyes: -0.35, dy: 9 * Math.abs(S(ph * 0.5)), step: 0.3 * S(ph) };
        case 'startle': return { hand: [52, -84], cane: [88, -34], arm2: [-52, -84], head: -0.16, mouth: 1, eyes: -0.6, snout: -0.12 };
        case 'dizzy': return { feet: [[24, -4], [42, -7]], dy: -16, lean: -0.1, head: 0.2 * S(t * 5), hand: [38, -22], noCane: true, arm2: [-40, -18], mouth: 0.35, cap: true };
        case 'down': return { feet: [[24, -4], [42, -7]], dy: -16, lean: -0.1, head: 0.05 * s, hand: [38, -22], noCane: true, arm2: [-40, -18], smile: true };
        case 'grope': return { hand: [58 + 12 * S(t * 7), -58 + 10 * C2(t * 7)], noCane: true, arm2: [-52 - 8 * S(t * 7 + 2), -60], head: 0.1 * S(t * 3.5), snout: -0.16, nose: 1.5 * S(t * 30), step: 0.4 * S(t * 7) };
        case 'laugh': return { head: -0.24 + 0.05 * S(t * 13), mouth: 0.9, eyes: 0.9, sq: 0.035 * (1 + S(t * 13)), dy: 4 * Math.abs(S(t * 13)), cane: [70 + 3 * S(t * 13), 0], arm2: [-42, -48 + 3 * S(t * 13)] };
        case 'sun': return { head: -0.3, snout: -0.2, nose: 1.2 * S(t * 24), eyes: 0.7, smile: true, hand: [52, -72], cane: [74, -12], arm2: [-50, -66] };
        case 'sniff': return { head: -0.2 + 0.06 * S(t * 3), snout: -0.22 + 0.06 * S(t * 9), nose: 1.6 * S(t * 30), eyes: 0.3, smile: true, cane: [70 + 2 * S(t * 6), 0] };
        default: return { head: 0.03 * s, sq: 0.012 * S(t * 2.4), cane: [70, 0] };
      } }
    }
    return {};
  };
  // mélange de deux poses (les clés absentes d'un côté passent d'un coup)
  M.mix = (a, b, k) => k <= 0 ? a : k >= 1 ? b : mixv(a, b, k);
  // dessine un héros : pl = { x, y, u, flip, rot, dy } (y vers le bas, pieds), pose par-dessus
  M.draw = function (n, pl, pose) {
    const o = Object.assign({}, pose || {}); if (pl.flip) o.flip = true; if (pl.rot) o.rot = (o.rot || 0) + pl.rot; if (pl.dy) o.dy = (o.dy || 0) + pl.dy;
    if (pl.alpha !== undefined) o.alpha = pl.alpha;
    (A[n] || A.rat)(pl.x, pl.y, pl.u || 1, o);
  };

  // ---------------------------------------------------------------- où sont les choses sur chaque animal (repère de la marionnette, u = 1)
  // hornL, hornR : le bout des cornes ; back : le dos ; top : là où se pose le chapeau ; w : la largeur des cornes ; hb : la base des cornes
  M.AT = {
    rat: { hornL: [-37, -156], hornR: [37, -156], back: [-17, -62], top: [0, -112], w: 62, hb: [0, -112], mid: [0, -60] },
    toad: { hornL: [-46, -150], hornR: [48, -150], back: [-48, -44], top: [0, -98], w: 78, hb: [1, -92], mid: [0, -48] },
    owl: { hornL: [-50, -172], hornR: [50, -172], back: [-33, -52], top: [0, -112], w: 84, hb: [0, -112], mid: [0, -56] },
    snake: { hornL: [6, -150], hornR: [56, -150], back: [-22, -62], top: [30, -116], w: 44, hb: [30, -116], mid: [0, -56] },
    fish: { hornL: [-22, -104], hornR: [22, -104], back: [0, -22], top: [0, -86], w: 40, hb: [5, -57], mid: [0, -52] },
    dog: { hornL: [2, -118], hornR: [58, -118], back: [-30, -52], top: [30, -85], w: 46, hb: [30, -84], mid: [0, -44] },
  };
  // un point de la marionnette → repère de la scène ; pl = { x, y, u, flip, rot, dy, sq, lean }
  M.local = function (pl, p) {
    const q = pl.sq || 0, u = pl.u || 1; let px = p[0] * u * (1 + q * 0.55), py = p[1] * u * (1 - q); if (pl.flip) px = -px;
    const r = (pl.rot || 0) + (pl.flip ? -(pl.lean || 0) : (pl.lean || 0)), cs = Math.cos(r), sn = Math.sin(r);
    return [pl.x + px * cs - py * sn, pl.y - (pl.dy || 0) * u + px * sn + py * cs];
  };
  // pend la marionnette par un de ses points (a, dans son repère) au point P de la scène, inclinée de r : rend son placement
  M.hang = function (P, a, r, u, flip) {
    u = u || 1; const ax = (flip ? -a[0] : a[0]) * u, ay = a[1] * u, cs = Math.cos(r), sn = Math.sin(r);
    return { x: P[0] - (ax * cs - ay * sn), y: P[1] - (ax * sn + ay * cs), u, flip: !!flip, rot: r };
  };

  // ---------------------------------------------------------------- les chapeaux, seuls (posés par leur base, en (0, 0))
  M.hat = function (n, x, y, u, rot, sq) {
    const c = G.ctx, ou = G.u, P = A.BASE; c.save(); c.translate(x, y); if (rot) c.rotate(rot); if (sq) c.scale(1 + sq * 0.55, 1 - sq); G.u = u || 1; begin(1700 + (ID[n] || 0));
    if (n === 'rat') { at(4, 22, 0, 1, () => { shape([[-18, -14], [-40, -44], [-58, -38], [-30, -30], [-4, -26]], P.RED, 4); blob(-60, -39, 5, 5, P.YELLOW, 2.5, 10); shape([[-4, -26], [4, -52], [24, -62], [18, -40], [14, -20]], P.BLUE, 4); blob(27, -65, 5, 5, P.YELLOW, 2.5, 10); }); }
    else if (n === 'toad') { shape([[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], P.YELLOW, 4); dot(0, -8, 3, P.RED); }
    else if (n === 'owl') { at(0, 16, 0, 1, () => { shape([[-18, -16], [-12, -38], [12, -38], [18, -16]], P.RED, 4); tri([-10, -38], [0, -58], [10, -38], P.YELLOW, 4); }); }
    else if (n === 'snake') { at(-2, 12, 0, 1, () => { shape([[-24, -12], [-2, -22], [26, -16], [8, -9]], P.YELLOW, 3.5); shape([[-8, -18], [-5, -34], [11, -33], [13, -17]], P.RED, 3.5); }); }
    else if (n === 'fish') { at(-9 * 0.8, 12 * 0.8, 0, 0.8, () => { tri([2, -13], [9, -35], [16, -12], P.BLUE, 3); dot(9, -36, 3, P.YELLOW); }); }
    else if (n === 'dog') { at(0, 15, 0, 1, () => { shape([[10, -17], [26, -15], [24, -10], [10, -12]], P.BLUE, 2.5); shape([[-13, -15], [-10, -25], [-1, -30], [8, -26], [12, -16]], P.RED, 3); shape([[-5, -16], [-3, -28], [2, -29], [4, -16]], P.YELLOW, 2); line([[0, -30], [0, -37]], 2.5, INK, 0.1); blob(-8, -38, 8, 3, P.YELLOW, 2.5, 10); blob(8, -38, 8, 3, P.RED, 2.5, 10); dot(0, -38, 2.2); }); }
    G.u = ou; c.restore();
  };
  // une corne seule (tombée) : side -1 gauche, 1 droite
  M.horn = function (x, y, u, rot, side, w) {
    const c = G.ctx, ou = G.u; c.save(); c.translate(x, y); if (rot) c.rotate(rot); G.u = u || 1; begin(1720 + (side > 0 ? 1 : 0));
    A.horns(-side * 0.4 * w, w * 0.3, w, side < 0 ? 1 : 0, side > 0 ? 1 : 0);
    G.u = ou; c.restore();
  };

  // ---------------------------------------------------------------- trajectoires
  // un bond de A à B : k de 0 à 1, h = hauteur en plus au sommet
  M.arc = (a, b, k, h) => [lerp(a[0], b[0], k), lerp(a[1], b[1], k) - (h || 0) * 4 * k * (1 - k)];
  // rebonds amortis : rend la hauteur (0 = au sol) ; n rebonds sur la durée
  M.bounce = (k, n) => { if (k <= 0 || k >= 1) return 0; const x = k * (n || 3), i = Math.floor(x), f = x - i; return 4 * f * (1 - f) * Math.pow(0.42, i); };
})();
