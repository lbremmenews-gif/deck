// L'intro sans texte de Melchisedec (première partie : le Livre, le but, le possédé, la carte, le Chef, la boule, les votes).
// Le Lecteur ouvre le Livre : sur la page de gauche, les quatre héros ; sur la page de droite, ce qu'ils découvrent.
// On tourne la page à chaque règle. Calé sur la musique du menu (132 à la minute, premier temps à 0,21 s).
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, A = CN.A, M = CN.M, E = CN.E, K = CN.K, Bk = CN.Bk, V = CN.V;
  const INK = C.INK, CREAM = C.CREAM, RED = C.RED, GREEN = C.GREEN, BLUE = C.BLUE, YELLOW = C.YELLOW, NIGHT = C.NIGHT;
  const { clamp, lerp, seg, TAU, hash, begin, shape, line, blob, dot, mixc, rgba } = CN;
  const ss = K.ss, pop = K.pop, S = Math.sin;
  const I = CN.I = {};
  const BAR = I.BAR = 60 / 132 * 4, BEAT = I.BEAT = BAR / 4, T = I.T = b => 0.21 + BAR * b;
  // Les quatre places de la page de gauche. HEROES[i] : qui est assis à la place i ; HX : où se tient chacun.
  // La tablée change d'une partie à l'autre (on peut prendre le Poisson et le Chien) : I.setParty la met en place au début de chaque image.
  const BASE = ['snake', 'toad', 'rat', 'owl'], SX = [150, 365, 585, 800];
  const HEROES = I.HEROES = BASE.slice(), HX = I.HX = { snake: 150, toad: 365, rat: 585, owl: 800 }, GY = I.GY = 850, U = I.U = 1.5;
  const SIGNE = I.SIGNE = { snake: 'signe_serpent', toad: 'signe_crapaud', rat: 'signe_rat', owl: 'signe_hibou', fish: 'signe_poisson', dog: 'signe_chien' };
  // Qui s'assoit où : les quatre héros de base gardent leur place ; la place d'un absent va au Poisson, puis au Chien.
  // Les rôles tiennent à la place, pas au héros : place 4 = premier Chef, place 3 = second Chef, place 2 = celui dont on voit la main au combat.
  I.partyOf = function (opt) { let p = opt && opt.party; if (typeof p === 'string') p = p.split(/[^a-z]+/).filter(Boolean); p = (p || []).filter((n, i, a) => ['snake', 'toad', 'rat', 'owl', 'fish', 'dog'].indexOf(n) >= 0 && a.indexOf(n) === i); return p.length === 4 ? p : BASE; };
  I.seats = function (party) { const neu = ['fish', 'dog'].filter(n => party.indexOf(n) >= 0); return BASE.map(n => party.indexOf(n) >= 0 ? n : neu.shift()); };
  const CYCLE = [];                       // l'ordre dans lequel l'ombre « n'importe lequel des quatre » passe de l'un à l'autre
  I.setParty = function (opt) { const s = I.seats(I.partyOf(opt)); for (const k in HX) delete HX[k]; s.forEach((n, i) => { HEROES[i] = n; HX[n] = SX[i]; }); [2, 1, 3, 0].forEach((j, i) => { CYCLE[i] = HEROES[j]; }); K.party = CYCLE; };
  I.setParty({});

  // ---------------------------------------------------------------- de quoi jouer une scène à plat
  const flat = I.flat = function (c, o) { G.amp = 1.3; G.step = 11; G.lwk = 0.86; V.kx = 0; V.ky = 0; G.u = 1; K.pages(c, o); };
  // les quatre héros sur la page de gauche. fn(n, i) rend ce que fait chacun :
  // { kind, ph, pose, x, y, u, flip, crown, hide, alpha, dx } ; rend leurs placements
  const heroRow = I.heroRow = function (t, fn) {
    const out = {};
    HEROES.forEach((n, i) => {
      const q = (fn && fn(n, i)) || {}; if (q.hide) return;
      let pose = M.pose(n, q.kind || 'idle', t, q.ph); if (q.mix) pose = M.mix(pose, M.pose(n, q.mix[0], t, q.ph), q.mix[1]); pose = Object.assign({}, pose, q.pose || {});
      const pl = { x: (q.x === undefined ? HX[n] : q.x) + (q.dx || 0), y: q.y === undefined ? GY : q.y, u: q.u || U, flip: q.flip, alpha: q.alpha };
      K.hero(n, pl, pose, { crown: q.crown, t, shadow: q.shadow });
      out[n] = { pl, pose };
    });
    return out;
  };
  // où est la tête d'un héros (pour y accrocher une bulle, un signe)
  const HOFF = { snake: [40, 48], toad: [0, 14], rat: [8, 30], owl: [0, 30], fish: [0, 4], dog: [44, 16] };
  I.headOff = n => HOFF[n];
  const headOf = I.headOf = (n, dx, dy) => [HX[n] + HOFF[n][0] + (dx || 0), GY - A.height[n] * U - HOFF[n][1] + (dy || 0)];
  const crownSpot = I.crownSpot = n => M.local({ x: HX[n], y: GY, u: U }, K.TOP[n]);

  // la languette au pied d'une découpe de livre animé (repère de la découpe, pieds en 0) : le pli de carton autour duquel elle bascule
  I.tab = function (n, u, w) { w = w || ({ snake: 62, toad: 74, rat: 52, owl: 64, fish: 62, dog: 64 })[n] * u * 0.62; begin(4300 + w | 0); shape([[-w, 3], [-w + 5, -7], [w - 5, -7], [w, 3]], '#fbf6ea', 3); };

  // ---------------------------------------------------------------- A. Le Livre s'ouvre
  function sceneA(c, t) {
    G.amp = 2.0; G.step = 16; G.lwk = 1.36; G.ctx = c; G.u = 1; V.kx = -0.26; V.ky = 0.5;
    const th = (1 - E.io3(seg(t, 1.25, 3.3))) * Math.PI, ko = E.io2(seg(t, 1.1, 3.5)), kd = E.in3(seg(t, T(3) - 0.46, T(3) + 0.02));
    const cam = { x: lerp(lerp(-760, -30, ko), -790, kd), y: lerp(lerp(106, 60, ko), 150, kd), z: lerp(500, 430, kd), zoom: Math.exp(lerp(lerp(Math.log(0.88), Math.log(0.565), ko), Math.log(1.7), kd)) };
    const sh = CN.shake(t - 3.3, 7, 0.3); cam.sx = sh[0]; cam.sy = sh[1];
    Bk.land(c, cam, {});
    const sp = [];
    // Des figurines de livre animé : chacune est couchée sur le dos, à plat sur la page, tant que son temps n'est pas venu ;
    // puis elle se dresse d'un coup sur son pli, dépasse un peu la verticale, et se cale.
    HEROES.forEach((n, i) => {
      const t0 = T(2) + i * BEAT, d = t - t0, up = d <= 0 ? 0 : 1 - Math.exp(-d * 13) * Math.cos(d * 17), al = clamp(up, 0, 1);
      sp.push({ where: 'L', x: [1215, 925, 635, 345][i], z: 430, h: 150, o: i, tip: -(Math.PI / 2) * (1 - up), draw: () => {
        I.tab(n, 1.7); A.shadow(0, 4, 70, 0.14 * al);
        M.draw(n, { x: 0, y: 0, u: 1.7 }, d <= 0 ? M.pose(n, 'idle', 0, i * 2) : M.pose(n, t < t0 + 0.5 ? 'cheer' : 'idle', t, (t - t0) * 13)); } });
    });
    const eye = ss(0.42, 0.78, t);
    Bk.draw(c, cam, { th, sprites: sp, eye, lx: 0.7 * S((t - 0.8) * 4.2) * ss(0.8, 1.0, t), ly: 0.2, behind: () => Bk.tufts(cam, {}) });
    V.kx = 0; V.ky = 0;
    CN.flash(c, '#15131a', 1 - ss(0.0, 0.4, t));
    CN.flash(c, '#f1e7cf', ss(T(3) - 0.12, T(3), t));
  }

  // ---------------------------------------------------------------- B et C. Le but (trois étages, trois Portes gardées), puis « l'un de vous est possédé »
  const TIER = [{ y: 950, door: 1745, g: 'roue', gx: 1560, gh: 196, t0: T(3) + 0.18 }, { y: 650, door: 1122, g: 'seraphin', gx: 1310, gh: 196, t0: T(4) }, { y: 350, door: 1745, g: 'melchisedech', gx: 1535, gh: 250, t0: T(5) }];
  const PATH = [[880, 912], [1000, 926], [1700, 926], [1800, 926], [1846, 880], [1846, 700], [1800, 628], [1170, 628], [1070, 628], [1026, 580], [1026, 400], [1070, 328], [1690, 328]];
  const EYE = [1535, 214];           // l'œil de la carte de Melchisédech
  // la tour en deux passes : les nuages d'abord, puis (par-dessus le chemin) les Portes, leurs gardiens, les numéros
  function tower(c, t, pass) {
    TIER.forEach((q, i) => {
      const k = pop(t, q.t0, 0.4); if (k <= 0) return;
      c.save(); c.translate(1430, q.y); c.scale(k, k); c.translate(-1430, -q.y);
      if (pass === 0) K.cloudGround(1004, 1856, q.y, q.y + 62, 3020 + i * 9);
      else {
        const hit = I.pathAt ? I.pathAt(t, i) : 0;
        K.door(q.door, q.y - 2, 172, { seed: i });
        const mel = q.g === 'melchisedech', atk = mel ? ss(T(6) + 1.25, T(6) + 1.7, t) : 0, sh = hit > 0 && hit < 0.5 ? 9 * S(t * 60) * (1 - hit * 2) : 0;
        K.tarot(q.g, q.gx + sh, q.y - 6 - q.gh / 2, q.gh, mel && atk > 0 ? { time: t, atk: 0.3 + 0.56 * atk } : { time: t, flash: hit > 0 && hit < 0.3 ? 0.7 * (1 - hit / 0.3) : 0 });
        begin(3640 + i); blob(1052, q.y - 44, 30, 30, '#fbf6ea', 4.5, 22); K.num(String(i + 1), 1052, q.y - 44, 44, { fill: INK, lw: 0 });
      }
      c.restore();
    });
  }
  // le chemin : il se trace de T(6) à T(6) + 1,5 s ; à chaque gardien, les épées se croisent
  const PT0 = T(6) + 0.05, PDUR = 1.5, PHIT = [0.27, 0.6, 0.93];
  I.pathAt = (t, i) => (t - (PT0 + PHIT[i] * PDUR)) / 0.9;
  function sceneBC(c, t) {
    const t8 = T(8), t9 = T(9);
    flat(c); const dark = ss(T(7) + 0.4, T(7) + 0.8, t) * (1 - ss(t9 + 0.5, t9 + 1.0, t));
    K.ground(64, 962, 720, 930);
    tower(c, t, 0);
    const p = clamp((t - PT0) / PDUR, 0, 1), pa = 1 - ss(T(7) + 0.2, T(7) + 0.6, t);
    if (p > 0 && pa > 0) K.dash(PATH, E.io2(p), { arrow: true, lw: 9, alpha: pa });
    tower(c, t, 1);
    TIER.forEach((q, i) => K.clash(q.gx - 10, q.y - 150, 130, I.pathAt(t, i)));
    // le regard rouge qui balaie les quatre héros
    const gz = seg(t, T(7) - 0.5, T(7) + 0.45);
    if (gz > 0 && gz < 1) { const gx = lerp(880, 90, E.io2(gz)); c.save(); c.globalAlpha = 0.5 * Math.sin(gz * Math.PI); c.fillStyle = '#d8392b'; c.beginPath(); c.moveTo(EYE[0], EYE[1]); c.lineTo(gx - 90, GY + 20); c.lineTo(gx + 90, GY + 20); c.closePath(); c.fill(); c.restore(); }
    // les héros : ils lèvent la tête d'étage en étage, puis prennent peur ; après la nuit, ils se regardent en coin et s'écartent
    const up = 0.34 * ss(T(3) + 0.1, T(3) + 0.5, t) + 0.33 * ss(T(4), T(4) + 0.4, t) + 0.33 * ss(T(5), T(5) + 0.4, t), fear = ss(T(6) + 1.35, T(6) + 1.6, t) * (1 - ss(t9 + 0.5, t9 + 0.8, t)), after = ss(t9 + 0.5, t9 + 0.9, t);
    heroRow(t, (n, i) => {
      if (after > 0) { const side = S((t - t9) * 5.2 + i * 1.7) > 0 ? 1 : -1; return { kind: 'idle', pose: { look: [side * 0.9, 0], lean: -0.05 * side, blink: 0 }, dx: 5 * side * after }; }
      return { kind: 'idle', mix: ['look', up * (1 - fear)], pose: fear > 0.05 ? { wide: true, lean: -0.1 * fear, look: [0.6, -0.7] } : {}, dx: fear * 3 * S(t * 47 + i) };
    });
    HEROES.forEach((n, i) => { const h = headOf(n); K.mark('!', h[0], h[1] - 30, 70, pop(t, T(6) + 1.4 + i * 0.05, 0.25) * (1 - ss(T(7) + 0.2, T(7) + 0.4, t)), RED); K.mark('?', h[0], h[1] - 30, 74, pop(t, t9 + 1.0 + i * 0.12, 0.26), RED); });
    K.gutter(c);
    // ---- la nuit : quatre paires d'yeux, toutes pareilles. Le fil hésite, en choisit une ; elle se cache ; puis le bonneteau : on ne saura pas qui
    if (dark > 0.01) {
      c.save(); c.globalAlpha = 0.97 * dark; c.fillStyle = '#17141d'; c.fillRect(0, 0, 1920, 1080); c.restore();
      const a = dark, slots = [170, 380, 590, 800], y0 = 690, pick = 1;
      const pos = slots.map(x => [x, y0]);
      const swap = (i, j, ta, d, arc0) => { const k = E.io2(seg(t, ta, ta + d)); if (k <= 0) return; const xi = pos[i][0], xj = pos[j][0], arc = Math.sin(k * Math.PI) * arc0; pos[i] = [lerp(xi, xj, k), pos[i][1] - arc]; pos[j] = [lerp(xj, xi, k), pos[j][1] + arc]; };
      const s0 = t8 + 0.92;
      swap(0, 2, s0, 0.32, 74); swap(1, 3, s0, 0.32, -74);
      swap(0, 1, s0 + 0.33, 0.3, 62); swap(2, 3, s0 + 0.33, 0.3, -62);
      swap(1, 2, s0 + 0.64, 0.26, 84); swap(0, 3, s0 + 0.64, 0.26, -112);
      // le fil : il passe d'une paire à l'autre comme une roulette, puis se plante
      const ord = [0, 3, 2, 0, 3, pick], tA = T(7) + 1.0, dt = (t8 - tA) / (ord.length - 1);
      let tx; if (t <= tA) tx = slots[ord[0]]; else if (t >= t8) tx = slots[pick]; else { const f = (t - tA) / dt, i = Math.min(ord.length - 2, Math.floor(f)); tx = lerp(slots[ord[i]], slots[ord[i + 1]], E.io2(f - i)); }
      const grow = E.out2(seg(t, T(7) + 0.8, tA)) * (1 - E.in2(seg(t, t8 + 0.66, t8 + 0.9)));
      const red = ss(t8, t8 + 0.07, t) * (1 - ss(t8 + 0.66, t8 + 0.74, t)), hide = K.hump(t, t8 + 0.64, t8 + 0.72, t8 + 0.78, t8 + 0.88);
      const shutAll = Math.max(ss(t9 - 0.14, t9 - 0.03, t) * (1 - ss(t9 + 0.24, t9 + 0.34, t)), ss(t9 + 0.52, t9 + 0.62, t));
      // le grand œil, sur la page de droite : il regarde ceux que le fil survole
      const open = ss(T(7) + 0.75, T(7) + 1.1, t) * (1 - ss(t9 + 0.36, t9 + 0.52, t));
      c.save(); c.globalAlpha = a * a; begin(3660); CN.withLw(1.2, () => CN.almond(1440, 430, 250, 132, '#d8392b', { open, slit: 1, lx: -0.95 + 0.2 * (tx - 485) / 315, ly: 0.4, white: '#f1e7cf', lw: 0.8 })); c.restore();
      if (grow > 0.01) { c.save(); c.globalAlpha = a; c.strokeStyle = '#e8472f'; c.lineWidth = 5; c.lineCap = 'round'; c.beginPath(); c.moveTo(1330, 480); c.quadraticCurveTo(lerp(1330, 1100, grow), lerp(480, 400, grow), lerp(1330, tx, grow), lerp(480, y0 - 30, grow)); c.stroke(); c.restore(); }
      if (red > 0.01) { const q = pos[pick], g = c.createRadialGradient(q[0], q[1], 10, q[0], q[1], 200); g.addColorStop(0, rgba('#e8472f', 0.45 * red * a)); g.addColorStop(1, rgba('#e8472f', 0)); c.fillStyle = g; c.fillRect(q[0] - 210, q[1] - 210, 420, 420); }
      pos.forEach((q, i) => {
        const bl = ((t * 1.3 + i * 0.37) % 1.9) < 0.1 ? 1 : 0, isR = i === pick && red > 0.5, near = t < t8 ? clamp(1 - Math.abs(tx - slots[i]) / 90, 0, 1) * grow : 0;
        K.eyes(q[0], q[1] + 5 * near, 19, { alpha: a, shut: Math.max(shutAll, i === pick ? hide : 0, isR ? 0 : bl, 0.55 * near), red: isR, look: isR ? [0, 0] : t < t8 ? [clamp((tx - q[0]) / 200, -1, 1), -0.5] : [S(t * 2.6 + i * 2), 0.2 * S(t * 1.7 + i)] });
      });
    }
    CN.flash(c, '#f1e7cf', 1 - ss(T(3), T(3) + 0.22, t));
  }

  // ---------------------------------------------------------------- le montage
  // SC : les scènes dans l'ordre : { a, b, draw, flip } ; flip : on tourne la page vers la scène suivante
  const SC = I.SC = []; const FLIP = 0.6;
  I.add = (a, b, draw, flip) => SC.push({ a, b, draw, flip });
  I.add(0, T(3), sceneA, false);
  I.add(T(3), T(10), sceneBC, true);
  window.FILMS = window.FILMS || {};
  window.FILMS.intro = { dur: 88.4, fps: 24, draw(c, t, opt) {
    I.setParty(opt);
    SC.sort((x, y) => x.a - y.a);
    let i = SC.findIndex(s => t < s.b); if (i < 0) i = SC.length - 1;
    const s = SC[i], nx = SC[i + 1], pv = SC[i - 1];
    let A0 = null, B0 = null, k = 0;
    if (nx && s.flip && t > s.b - FLIP / 2) { A0 = s; B0 = nx; k = (t - (s.b - FLIP / 2)) / FLIP; }
    else if (pv && pv.flip && t < s.a + FLIP / 2) { A0 = pv; B0 = s; k = (t - (pv.b - FLIP / 2)) / FLIP; }
    if (A0) { const a = CN.layer(x => A0.draw(x, t)), b = CN.layer(x => B0.draw(x, t)); G.ctx = c; K.flip(c, a, b, k); CN.release(a); CN.release(b); }
    else s.draw(c, t);
    G.ctx = c; CN.finish(c);
    const e = I.END || 88.4; if (t > e - 0.5) CN.flash(c, '#15131a', ss(e - 0.5, e - 0.05, t));
  } };
})();
