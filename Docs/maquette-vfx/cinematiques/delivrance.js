// Film « la Délivrance » : la table a trouvé le possédé (au tribunal, ou au Jugement). Il est délivré… et Melchisédech en prend un autre, en secret.
// Demande de Loïc, 11 déc. 2026 : « une animation quand le traître est trouvé lors du tribunal et qui explique qu'un nouveau joueur est désigné comme le traître ».
// Dans le livre de l'intro, avec ses pièces : l'urne, les bulletins, l'œil et le « ? ». Sans un mot.
// On ne montre JAMAIS qui est le nouveau possédé : à la nuit tout le monde ferme les yeux, et c'est « n'importe lequel des quatre »
// (l'ombre de l'intro, qui passe d'un animal à l'autre) que l'œil reprend au bout de son fil. Le film est le même quel que soit le nouvel hôte.
// Options : { party: "snake,toad,rat,owl", poss: "rat" } : la tablée, et celui que la table a démasqué.
//  0    – 1,35  la question (l'œil et le « ? ») ; chacun écrit un nom : trois fois le même
//  1,35 – 3,3   les bulletins dans l'urne ; elle tremble, les recrache : trois fois lui ; le « ? » devient son portrait
//  3,62         le marteau tombe : c'était lui (cornes, yeux fendus, lueur rouge) ; l'œil de Melchisédech s'ouvre et le tient par trois fils
//  4,6 – 5,4    les trois bulletins tournent comme des lames et coupent les trois fils
//  5,5 – 6,6    il tombe, les cornes sautent ; une fumée honteuse lui sort de la bouche et remonte dans l'œil ; on souffle
//  6,6 – 9,05   l'œil enrage ; la nuit tombe ; on ferme les yeux ; un fil descend sur « n'importe lequel des quatre »
//  9,05 – 10,8  l'aube : tout le monde se regarde de travers ; le « ? » revient ; l'œil cligne et se referme
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, A = CN.A, M = CN.M, E = CN.E, K = CN.K, I = CN.I, Vi = CN.Vi;
  const INK = C.INK, RED = C.RED, YELLOW = C.YELLOW;
  const { clamp, lerp, seg, TAU, begin, shape, blob, almond, rgba, hash } = CN;
  const ss = K.ss, pop = K.pop, hump = K.hump, beat = K.beat, S = Math.sin, Co = Math.cos;
  const HEROES = I.HEROES, HX = I.HX, GY = I.GY, U = I.U, flat = I.flat, heroRow = I.heroRow, headOf = I.headOf;
  const T = { q: 0.3, bal: 0.55, urn: 1.35, shake: 2.2, out: 2.45, ans: 3.3, gavel: 3.62, eye: 3.85, pull: 4.15, cut: [4.6, 5.0, 5.4], free: 5.5, smoke: 5.75, gulp: 6.4, mad: 6.6, night: 7.05, shut: 7.85, take: 8.0, gone: 8.75, open: 8.95, dawn: 9.05, wink: 9.85, end: 10.8 };
  const Dl = CN.Dl = { T };
  const URN = [1440, 902], SLOT = [1440, 690], QE = [1392, 300], QM = [1530, 296];     // l'urne, sa fente ; l'œil et le « ? » de la question
  const TALLY = [[1250, 520], [1440, 520], [1630, 520]];                              // où se posent les trois bulletins qui le nomment
  const PIV = [1772, 620], ARM = 300;                                                 // le marteau : son pivot, la longueur du manche
  const EYE_Y = 235;
  const EYES = { snake: [-8, 72], toad: [0, 80], rat: [-5, 106], owl: [0, 117], fish: [0, 92], dog: [6, 69] };   // où sont ses yeux, depuis headOf (pour la nuit)

  // ---------------------------------------------------------------- qui est qui
  function castOf(opt) {
    I.setParty(opt || {});
    const poss = HEROES.indexOf(opt && opt.poss) >= 0 ? opt.poss : HEROES[0], i = HEROES.indexOf(poss);
    // chacun écrit un nom : les trois autres le sien ; lui, celui d'un voisin
    const vote = {}; HEROES.forEach(n => { vote[n] = n === poss ? HEROES[i === 3 ? 2 : i + 1] : poss; });
    return { poss, vote, x: HX[poss] };
  }

  // ---------------------------------------------------------------- petits morceaux
  const vign = n => 'vignette_' + A.CLASSE[n];
  function ballot(x, y, h, n, o) { o = o || {}; K.pic('bulletin', x, y, h, { rot: o.rot || 0, alpha: o.alpha, kx: o.kx }); if (n) K.pic(vign(n), x, y - h * 0.02, h * 0.75, { rot: o.rot || 0, alpha: o.alpha, kx: o.kx }); }
  function bubble(n, k, fn) {
    if (k <= 0.01) return; const h = headOf(n), w = 170, hh = 132, up = 26, bx = h[0], by = h[1] - 62 - up - hh / 2 + 52;
    K.bubble(bx, by, w, hh, h[0], h[1] + 4 - up, { k, seed: 3400 + HEROES.indexOf(n) }, () => fn(bx, by));
  }
  // le marteau du juge : a = 0, il frappe l'urne ; a > 0, il est levé
  function gavel(a, k) {
    if (k <= 0.01) return; const c = G.ctx; c.save(); c.translate(PIV[0], PIV[1]); c.rotate(a); c.scale(k, k); c.globalAlpha *= clamp(k * 2, 0, 1);
    begin(5101); shape([[-ARM + 30, -11], [0, -9], [0, 9], [-ARM + 30, 11]], '#b98250', 4);
    begin(5102); shape([[-ARM - 66, -34], [-ARM + 56, -34], [-ARM + 62, -26], [-ARM + 62, 26], [-ARM + 56, 34], [-ARM - 66, 34], [-ARM - 72, 26], [-ARM - 72, -26]], '#9a6233', 5);
    begin(5103); shape([[-ARM - 44, -34], [-ARM - 30, -34], [-ARM - 30, 34], [-ARM - 44, 34]], '#e0ac35', 3);
    begin(5104); shape([[-ARM + 20, -34], [-ARM + 34, -34], [-ARM + 34, 34], [-ARM + 20, 34]], '#e0ac35', 3);
    c.restore();
  }
  // la fumée honteuse : d'où elle sort (p0) à où elle va (p1), k de 0 à 1 ; deux petits yeux jaunes fendus en tête
  function smoke(p0, p1, k, t) {
    if (k <= 0 || k >= 1) return; const c = G.ctx, path = s => { const e = E.io2(s); return [lerp(p0[0], p1[0], e) + 70 * S(s * 7.5 + 1) * (1 - s) * Math.min(1, s * 4), lerp(p0[1], p1[1], e) - 40 * S(s * Math.PI)]; };
    // la traînée : des bouffées laissées derrière, plus grosses et plus pâles en vieillissant
    for (let i = 12; i >= 1; i--) { const s = k - i * 0.035; if (s <= 0) continue; const q = path(s), age = i / 12; CN.puff(q[0] + 10 * S(i * 2.1 + t * 3), q[1], 26 + 30 * age, 0.2 + 0.72 * age, '#2b2532', 5200 + i); }
    // la tête : un petit nuage noir, deux yeux jaunes fendus qui regardent par terre, des sourcils tristes (il a honte)
    const h = path(k), al = 1 - ss(0.86, 1, k), w = 1 + 0.08 * S(t * 11);
    c.save(); c.globalAlpha *= al; c.translate(h[0], h[1]); c.rotate(0.15 * S(t * 6)); c.scale(w, 2 - w);
    begin(5140); blob(-18, 8, 28, 24, '#2b2532', 0, 14); begin(5141); blob(18, 6, 27, 23, '#2b2532', 0, 14); begin(5142); blob(0, -6, 38, 31, '#2b2532', 3.5, 18);
    begin(5143); almond(-15, -4, 13, 6.5, YELLOW, { slit: 1, lw: 0.8, ly: 0.7, lx: -0.3 }); begin(5144); almond(15, -4, 13, 6.5, YELLOW, { slit: 1, lw: 0.8, ly: 0.7, lx: -0.3 });
    begin(5145); CN.line([[-27, -13], [-8, -20]], 3.5, '#f1e7cf'); begin(5146); CN.line([[8, -20], [27, -13]], 3.5, '#f1e7cf');
    c.restore();
  }
  const eyeAt = (t, cast) => {
    // au-dessus du démasqué ; la nuit, il glisse au-dessus du milieu de la table
    const mid = (HX[HEROES[0]] + HX[HEROES[3]]) / 2, m = E.io2(seg(t, T.mad + 0.1, T.take));
    return [lerp(cast.x, mid, m), EYE_Y + 6 * S(t * 2.1) - 30 * m];
  };
  // la caméra : [t, x, y, zoom] ; entre deux repères, un glissé doux
  function camAt(t, cast) {
    const ax = clamp(cast.x + 100, 711, 1209), KF = [[0, 960, 540, 1], [3.72, 960, 540, 1], [4.15, ax, 520, 1.35], [6.45, ax, 520, 1.35], [7.2, 738, 520, 1.3], [9.05, 738, 520, 1.3], [9.65, 960, 540, 1]];
    if (t <= KF[0][0]) return KF[0].slice(1); for (let i = 1; i < KF.length; i++) if (t < KF[i][0]) { const a = KF[i - 1], b = KF[i], e = E.io2((t - a[0]) / (b[0] - a[0])); return [lerp(a[1], b[1], e), lerp(a[2], b[2], e), Math.exp(lerp(Math.log(a[3]), Math.log(b[3]), e))]; }
    return KF[KF.length - 1].slice(1);
  }
  const threadOf = (a, b, k, seed, slack) => { if (k <= 0) return; Vi.thread(a, [lerp(a[0], b[0], k), lerp(a[1], b[1], k)], slack || 0, 2.6, seed); };

  // ---------------------------------------------------------------- l'image
  function film(c, t, cast) {
    const P = cast.poss, at = M.AT[P];
    const sh = CN.shake(t - T.gavel, 9, 0.4), sh2 = CN.shake(t - T.cut[2], 4, 0.25), cam = camAt(t, cast);
    c.save(); c.translate(sh[0] + sh2[0], sh[1] + sh2[1]); c.translate(960, 540); c.scale(cam[2], cam[2]); c.translate(-cam[0], -cam[1]);
    flat(c);
    K.ground(64, 962, 720, 930); K.cloudGround(1010, 1858, 900, 962, 3095);

    // ---- la question, puis la réponse : son portrait à la place du « ? », puis le « ? » revient à l'aube
    const kq = pop(t, T.q, 0.35), flipA = seg(t, T.ans, T.ans + 0.3), flipB = seg(t, T.dawn + 0.25, T.dawn + 0.55);
    const showAns = t >= T.ans + 0.15 && t < T.dawn + 0.4, fk = showAns ? Math.abs(Co(Math.PI * (t < T.dawn ? flipA : flipB))) : (t < T.ans + 0.15 ? Math.abs(Co(Math.PI * flipA)) : Math.abs(Co(Math.PI * flipB)));
    if (kq > 0.01) {
      K.pic('picto_oeil', QE[0], QE[1], 190 * kq);
      if (showAns) { begin(5150); blob(QM[0], QM[1], 92 * fk, 92, '#fbf6ea', 5, 24); K.pic(vign(P), QM[0], QM[1], 150, { kx: fk }); }
      else { c.save(); c.translate(QM[0], QM[1]); c.scale(Math.max(0.001, fk), 1); K.num('?', 0, 0, 170, { fill: '#d8392b', k: kq }); c.restore(); }
      K.badge('ok', QM[0] + 112, QM[1] - 92, 44, pop(t, T.gavel + 0.05, 0.3) * (1 - ss(T.dawn, T.dawn + 0.2, t)));
    }
    // ---- l'urne
    const bump = HEROES.reduce((a, n, i) => a + beat(t, T.urn + i * 0.14 + 0.36, 0.2), 0), shake = hump(t, T.shake, T.shake + 0.08, T.out + 0.55, T.out + 0.75), hit = beat(t, T.gavel, 0.3);
    const ux = URN[0] + 9 * S(t * 55) * shake, uy = URN[1] + 8 * bump;
    K.drop(URN[0], URN[1], 150, 16); K.pic('fente', ux, uy, 250, { ay: 1, ky: 1 - 0.05 * bump - 0.12 * hit, rot: 0.04 * S(t * 41) * shake }); K.pic('picto_oeil', ux, uy - 172 * (1 - 0.12 * hit), 78);
    // ---- le marteau
    {
      const d = t - T.gavel; let a = 1.15, k = 0;
      if (d > -0.55 && d < 0.75) {
        k = pop(t, T.gavel - 0.55, 0.25) * (1 - ss(T.gavel + 0.5, T.gavel + 0.75, t));
        if (d < -0.14) a = lerp(0.9, 1.3, E.out2(seg(t, T.gavel - 0.55, T.gavel - 0.14)));
        else if (d < 0) a = 1.3 * (1 - E.in3(seg(t, T.gavel - 0.14, T.gavel)));
        else a = 0.16 * Math.abs(S(d * 16)) * Math.exp(-d * 9) + 0.9 * ss(0.22, 0.6, d);
      }
      gavel(a, k);
      if (d > 0 && d < 0.5) { const q = d / 0.5; c.save(); c.globalAlpha *= 1 - q; begin(5160); CN.bang(PIV[0] - ARM + 6, PIV[1] + 40, 120 * (0.6 + 0.6 * E.out3(q)), YELLOW, 9, 0.3, 4); c.restore(); }
    }

    // ---- la nuit : où en est-on
    const dark = ss(T.night, T.night + 0.35, t) * (1 - ss(T.dawn, T.dawn + 0.45, t));
    const ey = eyeAt(t, cast), eyeK = pop(t, T.eye, 0.35) * (1 - ss(T.wink + 0.35, T.wink + 0.75, t));

    // ---- les héros
    const red = ss(T.gavel, T.gavel + 0.2, t) * (1 - ss(T.free, T.free + 0.5, t));
    const lift = ss(T.pull, T.pull + 0.25, t) * (1 - ss(T.cut[2], T.cut[2] + 0.12, t)), drop = seg(t, T.cut[2], T.cut[2] + 0.4);
    const ent = {};
    if (red > 0.01) { const g = c.createRadialGradient(cast.x, GY - 110, 20, cast.x, GY - 110, 260); g.addColorStop(0, rgba('#d8392b', 0.55 * red)); g.addColorStop(1, rgba('#d8392b', 0)); c.fillStyle = g; c.fillRect(cast.x - 270, GY - 380, 540, 520); }
    const rows = heroRow(t, (n, i) => {
      const side = HEROES.indexOf(n) < HEROES.indexOf(P) ? -1 : 1;
      if (n === P) {
        let po, y = GY;
        if (t < T.gavel) po = Object.assign({}, M.pose(n, 'idle', t), t > T.bal + 0.2 && t < T.urn + 0.6 ? { look: [0, -0.6] } : t > T.out ? { look: [1, -0.3] } : {});
        else if (t < T.cut[2]) { const m = ss(T.pull, T.pull + 0.25, t); po = M.mix(M.pose(n, 'startle', t), Object.assign({}, M.pose(n, 'menace', t), M.armed(n)), m); po = Object.assign({}, po, { demon: 0.3 * red, slit: 1, hornL: ss(T.gavel, T.gavel + 0.15, t), hornR: ss(T.gavel + 0.06, T.gavel + 0.21, t), hat: 0, mouth: 0.8 }); y = GY - 46 * lift + 8 * S(t * 7) * lift; }
        else if (t < T.free + 0.75) { const f = seg(t, T.cut[2], T.free + 0.75); po = M.mix(M.pose(n, 'fall', t), M.pose(n, 'dizzy', t), ss(0.35, 0.7, f)); po = Object.assign({}, po, { demon: 0.3 * red, slit: t < T.free + 0.2 ? 1 : 0, hornL: 0, hornR: 0, hat: ss(T.free + 0.45, T.free + 0.6, t), mouth: t > T.smoke - 0.1 && t < T.smoke + 0.35 ? 1 : 0.4 }); y = GY - 46 * (1 - E.in2(drop)) * (drop < 1 ? 1 : 0) - 18 * E.arc(seg(t, T.cut[2] + 0.4, T.cut[2] + 0.62)); }
        else if (t < T.night + 0.2) po = M.pose(n, 'cheer', t, (t - T.free) * 12);
        else po = suspicious(n, i, t);
        return { pose: po, y };
      }
      if (t < T.gavel) return { pose: t > T.out ? { look: [side * -1, -0.2] } : (t < T.bal ? { look: [S(t * 4.6 + i * 1.7) > 0 ? 0.9 : -0.9, 0], lean: -0.04 * (S(t * 4.6 + i * 1.7) > 0 ? 1 : -1) } : { look: [1, -0.1] }) };
      if (t < T.free + 0.1) return { kind: 'startle', pose: { lean: 0.1 * side, look: [-side, -0.2], wide: true }, dx: 10 * side * ss(T.gavel, T.gavel + 0.2, t) };
      if (t < T.night + 0.2) return { kind: 'cheer', ph: (t - T.free) * 13 + i * 1.2 };
      return { pose: suspicious(n, i, t) };
    });
    function suspicious(n, i, t) { const d = S((t - T.dawn) * 4.2 + i * 1.9) > 0 ? 1 : -1; return Object.assign({}, M.pose(n, 'idle', t), { look: [0.9 * d, 0], lean: -0.05 * d }); }
    // les cornes qui sautent
    if (t > T.free && t < T.free + 1.2) {
      const pl = rows[P] && rows[P].pl; if (pl) [-1, 1].forEach(s => {
        const d = t - T.free - (s > 0 ? 0.06 : 0); if (d < 0) return; const p0 = M.local(pl, s < 0 ? at.hornL : at.hornR), vx = s * 170, vy = -480, g = 1900;
        const x = p0[0] + vx * d, y = Math.min(GY - 6, p0[1] + vy * d + 0.5 * g * d * d), al = 1 - ss(0.8, 1.2, d);
        c.save(); c.globalAlpha *= al; M.horn(x, y, U, s * d * 9, s, at.w); c.restore();
      });
    }

    // ---- les bulletins : chacun écrit un nom, ils tombent dans l'urne
    HEROES.forEach((n, i) => {
      const k = pop(t, T.bal + i * 0.12, 0.24) * (1 - ss(T.urn + i * 0.14 - 0.08, T.urn + i * 0.14 + 0.05, t));
      bubble(n, k, (x, y) => ballot(x, y, 104, cast.vote[n]));
      const kf = seg(t, T.urn + i * 0.14, T.urn + i * 0.14 + 0.4); if (kf > 0 && kf < 1) { const h = headOf(n), e = E.io2(kf); K.pic('bulletin_mini', lerp(h[0], SLOT[0], e), lerp(h[1] - 110, SLOT[1] - 30, e) - 200 * S(kf * Math.PI), 64 * (1 - 0.3 * kf), { rot: kf * 5 }); }
    });
    // ---- l'urne les recrache : trois fois lui (en rang), puis le quatrième, qui ne compte pas
    for (let j = 0; j < 4; j++) {
      const t0 = T.out + j * 0.2, k = seg(t, t0, t0 + 0.35); if (k <= 0) continue;
      if (j < 3) {
        const cut = T.cut[j], go = seg(t, cut - 0.42, cut + 0.5);
        if (go <= 0) { const e = E.out3(k), p = [lerp(SLOT[0], TALLY[j][0], e), lerp(SLOT[1], TALLY[j][1], e) - 150 * S(k * Math.PI)]; ballot(p[0], p[1], 64 + 50 * e, P, { rot: (1 - e) * 6 }); }
        else blade(j, go, t);
      } else {
        // le bulletin de l'accusé (il en a nommé un autre) : il s'envole et retombe derrière la page, froissé
        const e = E.out2(k), x = lerp(SLOT[0], 1840, e), y = lerp(SLOT[1], 1010, k * k) - 260 * S(k * Math.PI * 0.8);
        ballot(x, y, 70, cast.vote[P], { rot: k * 9, alpha: 1 - ss(0.75, 1, k) });
      }
    }
    // un bulletin qui part couper son fil : il tourne comme une lame ; go de 0 (part) à 1 (loin) ; il coupe à go = 0,42 / 0,92
    function blade(j, go, t) {
      const cp = cutPoint(j, T.cut[j]); if (!cp) return; const g = go * 0.92 / 0.42, s0 = TALLY[j];
      let p; if (go < 0.42 / 0.92) { const e = E.in2(clamp(g, 0, 1)); p = [lerp(s0[0], cp[0], e), lerp(s0[1], cp[1], e) - 220 * S(e * Math.PI)]; }
      else { const e = (go - 0.42 / 0.92) / (1 - 0.42 / 0.92); p = [cp[0] - 700 * e, cp[1] - 160 * e - 260 * e * e]; }
      const sp = t * 22 + j; c.save(); c.globalAlpha *= 1 - ss(0.75, 1, go);
      CN.speedLines(p[0] + 30, p[1], 90, 3, -0.2, 3, rgba('#15131a', 0.5), 14);
      ballot(p[0], p[1], 112, P, { rot: sp, kx: 0.35 + 0.65 * Math.abs(Co(sp * 0.5)) }); c.restore();
    }
    // où chaque fil est coupé (à mi-hauteur entre l'œil et son attache)
    function cutPoint(j, tt) { const pl = rows[P] ? rows[P].pl : null; if (!pl) return null; const e = eyeAt(tt, cast), q = M.local(pl, [at.back, at.hornL, at.hornR][j]); return [lerp(e[0] + (j - 1) * 16, q[0], 0.5), lerp(e[1] + 34, q[1], 0.5)]; }

    // ---- l'œil de Melchisédech et ses fils
    const mad = ss(T.mad, T.mad + 0.25, t) * (1 - ss(T.dawn, T.dawn + 0.3, t)), gulp = beat(t, T.gulp, 0.35);
    const drawEye = () => {
      if (eyeK <= 0.01) return;
      const wink = t > T.wink ? hump(t, T.wink, T.wink + 0.1, T.wink + 0.2, T.wink + 0.32) : 0, open = clamp(Math.min(ss(T.eye, T.eye + 0.3, t), 1 - wink) * (1 - ss(T.wink + 0.38, T.wink + 0.6, t)), 0, 1);
      const look = t > T.mad && t < T.night ? [S((t - T.mad) * 7) * 0.8, 0.4] : (t > T.dawn ? [S(t * 2.3) * 0.5, 0.5] : [0, 0.6]);
      if (dark > 0.01) { const g = c.createRadialGradient(ey[0], ey[1], 10, ey[0], ey[1], 220); g.addColorStop(0, rgba('#e8472f', 0.45 * dark)); g.addColorStop(1, rgba('#e8472f', 0)); c.fillStyle = g; c.fillRect(ey[0] - 230, ey[1] - 230, 460, 460); }
      Vi.eyeProp(ey[0], ey[1], { k: eyeK * 2.3 * (1 + 0.18 * gulp + 0.08 * mad), open, mad: 0.4 + 1.2 * mad, spin: t * (0.4 + 2.2 * mad), lx: look[0], ly: look[1] });
    };
    // les trois fils qui le tiennent (avant d'être coupés : entiers ; après : le haut remonte, le bas retombe)
    if (eyeK > 0.01 && t < T.free + 0.8 && rows[P]) {
      const pl = rows[P].pl;
      [at.back, at.hornL, at.hornR].forEach((q, j) => {
        const a = [ey[0] + (j - 1) * 16, ey[1] + 34], b = M.local(pl, q), k = E.out3(seg(t, T.eye + 0.1 + j * 0.06, T.eye + 0.36 + j * 0.06)), dc = t - T.cut[j];
        if (dc < 0) { threadOf(a, b, k, j, 0); return; }
        const m = [lerp(a[0], b[0], 0.5), lerp(a[1], b[1], 0.5)], up = E.out3(clamp(dc / 0.35, 0, 1)), dn = clamp(dc / 0.5, 0, 1);
        if (up < 1) Vi.thread(a, [lerp(m[0], a[0], up), lerp(m[1], a[1], up)], 0, 2.6, j);
        if (dn < 1 && t < T.free + 0.2) { c.save(); c.globalAlpha *= 1 - dn; Vi.thread([m[0] + 20 * dn, m[1] + 90 * dn * dn], b, 22 * dn, 2.6, j + 3); c.restore(); }
        if (dc < 0.3) { Vi.slash(m[0], m[1], -0.5 + j * 0.4, 80, dc / 0.3); if (dc < 0.18) { c.save(); c.globalAlpha *= 1 - dc / 0.18; begin(5170 + j); CN.spark(m[0], m[1], 34 * (1 - dc / 0.18) + 10, YELLOW, dc * 4); c.restore(); } }
      });
    }
    // la fumée qui lui sort de la bouche et remonte dans l'œil
    if (rows[P]) { const h = headOf(P, 0, 46); smoke(h, [ey[0], ey[1] + 14], seg(t, T.smoke, T.gulp), t); }

    K.gutter(c);

    // ---- la nuit : on ferme les yeux ; un fil descend sur n'importe lequel des quatre
    if (dark > 0.01) {
      c.save(); c.globalAlpha = 0.95 * dark; c.fillStyle = '#17141d'; c.fillRect(-20, -20, 1960, 1120); c.restore();
      const shut = ss(T.shut, T.shut + 0.15, t) * (1 - ss(T.open, T.open + 0.12, t));
      HEROES.forEach((n, i) => {
        const h = headOf(n, EYES[n][0], EYES[n][1]), bl = ((t * 1.3 + i * 0.37) % 1.9) < 0.1 ? 1 : 0;
        K.eyes(h[0], h[1], 17, { alpha: dark, shut: Math.max(shut, bl), look: [S(t * 2.6 + i * 2), 0.15 * S(t * 3 + i)] });
      });
      const kt = ss(T.take - 0.15, T.take + 0.35, t) * (1 - ss(T.gone - 0.1, T.gone + 0.2, t)), mid = [ey[0], GY];
      if (kt > 0.01) {
        const top = [mid[0], GY - 250], sway = 14 * S(t * 4.2);
        const g = c.createRadialGradient(mid[0], GY - 90, 20, mid[0], GY - 90, 240); g.addColorStop(0, rgba('#d8392b', 0.55 * kt)); g.addColorStop(1, rgba('#d8392b', 0)); c.fillStyle = g; c.fillRect(mid[0] - 250, GY - 340, 500, 480);
        K.anyone(mid[0] + sway, GY - 70 - 30 * kt + 30 + 10 * S(t * 3.3), U * 1.25, t, { rate: 6, horns: true, eyes: true, col: '#4d4259', alpha: kt, kind: 'menace' });
        Vi.thread([ey[0], ey[1] + 34], [top[0] + sway, lerp(ey[1] + 20, top[1], E.out3(ss(T.take - 0.2, T.take + 0.2, t)))], 0, 2.6, 9);
      }
    }
    drawEye();
    c.restore();
    G.ctx = c; CN.finish(c);
    CN.flash(c, '#15131a', 1 - ss(0, 0.35, t));
    CN.flash(c, '#15131a', ss(T.end - 0.45, T.end - 0.02, t));
  }

  window.FILMS = window.FILMS || {};
  window.FILMS.delivrance = { dur: T.end, fps: 24, draw(c, t, opt) { const cast = castOf(opt); G.ctx = c; film(c, Math.min(t, T.end), cast); } };
})();
