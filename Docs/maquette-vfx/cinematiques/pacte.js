// Films du Pacte : le Diable de la chambre 145 vend la place du possédé. Demande de Loïc, 12 déc. 2026 (23 h 49) :
// « il faut une animation pour la vente du diable pour celui qui devient traître, il faut une animation qui explique à tous
// que quelqu'un a pactisé avec le diable pour devenir traître à la place du traître ».
// Sans un mot (des chiffres, des signes), dans le Livre de l'intro : un couloir du Carole Hotel, la nuit. Les chambres 142, 143, 144…
// et, au bout, une 145 qui ne devrait pas exister.
//  pacte_signe : celui qui signe, en couleur (une version par héros) : le « pssst », la main qui fait « viens », le contrat,
//                250 pièces, la plume qui signe seule, le contrat qui brûle ; le fil de Melchisédech, arraché à quelqu'un d'autre,
//                vient le prendre : cornes, yeux fendus. Il les cache, et sourit.
//  pacte       : ce que voit toute la table en quittant l'hôtel (une version par tablée). Les mêmes gestes, faits par
//                « n'importe lequel des quatre » (l'ombre qui passe d'un animal à l'autre) ; le fil quitte une AUTRE ombre,
//                l'ancien possédé, qui est délivré et reçoit sa part (une bourse, 50) ; à l'aube, les quatre se regardent de travers.
//                On ne montre JAMAIS qui a signé, ni qui a été délivré.
// Options : { party: "snake,toad,rat,owl" } ; pour pacte_signe : poss (celui qui signe).
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, A = CN.A, M = CN.M, E = CN.E, K = CN.K, I = CN.I, Vi = CN.Vi;
  const INK = C.INK, RED = C.RED, YELLOW = C.YELLOW, CREAM = C.CREAM, GREEN = C.GREEN;
  const { clamp, lerp, seg, TAU, begin, shape, blob, line, limb, dot, at, hatch, rgba, hash, mixc } = CN;
  const ss = K.ss, pop = K.pop, hump = K.hump, beat = K.beat, S = Math.sin, Co = Math.cos;
  const HEROES = I.HEROES, HX = I.HX, GY = I.GY, U = I.U, flat = I.flat, heroRow = I.heroRow, headOf = I.headOf;

  // ---------------------------------------------------------------- le couloir
  const WALL = '#c9b98f', STRIPE = '#b9a87c', WAINS = '#5a3f33', WOOD = '#3a2b2c', LEAF = '#6b4433', CARPET = '#7d2a22', BRASS = '#d9a531';
  const FLOOR = 760;                                                              // le pied du mur (le seuil des portes)
  const ROOMS = [{ x: 255, n: '142' }, { x: 525, n: '143' }, { x: 795, n: '144' }], RW = 176, RH = 396;
  const D145 = { x: 1440, w: 252, h: 470 };
  const DEV = { x: 1440, y: FLOOR, u: 0.9 };                                       // le Diable, debout sur le seuil de la 145
  const STOP = 1040;                                                              // où s'arrête celui qui vient signer
  const FUR = '#211c26', FUR2 = '#3d3448', BONE = '#efe4c8';

  function corridor(t, day) {
    // le papier peint et ses rayures
    begin(8100); shape([[0, 0], [1920, 0], [1920, FLOOR], [0, FLOOR]], WALL, 0);
    for (let x = 40; x < 1920; x += 58) { begin(8101 + x); line([[x, 30], [x + 2, 600]], 16, STRIPE, 1.2); }
    // la cimaise et le soubassement de bois
    begin(8110); shape([[0, 596], [1920, 592], [1920, FLOOR], [0, FLOOR]], WAINS, 4);
    begin(8111); line([[0, 604], [1920, 600]], 5, '#8a6a4e', 0.6);
    for (let x = 30; x < 1920; x += 150) { begin(8112 + x); shape([[x + 14, 624], [x + 126, 622], [x + 126, 742], [x + 14, 744]], null, 2.6, true, '#2c2028'); }
    // la moquette rouge du Carole, ses losanges de laiton
    begin(8120); shape([[0, FLOOR], [1920, FLOOR - 4], [1920, 1080], [0, 1080]], CARPET, 5);
    for (let r = 0; r < 3; r++) for (let x = 60 + r * 46; x < 1900; x += 140) { const y = 820 + r * 82; begin(8121 + r * 50 + x); shape([[x, y], [x + 22, y - 14], [x + 44, y], [x + 22, y + 14]], BRASS, 2.2); }
    begin(8130); CN.hatch(120, 1000, 1800, 1010, 38, 22, 0.5, 1.8);
    // les appliques entre les portes : éteintes la nuit
    [120, 390, 660, 1170, 1720].forEach((x, i) => sconce(x, 380, day, i));
  }
  function sconce(x, y, on, i) {
    begin(8140 + i); shape([[x - 6, y + 34], [x + 6, y + 34], [x + 4, y + 62], [x - 4, y + 62]], BRASS, 2.5);
    begin(8150 + i); line([[x, y + 40], [x - 26, y + 18], [x - 26, y]], 3.5, BRASS, 0.4); line([[x, y + 40], [x + 26, y + 18], [x + 26, y]], 3.5, BRASS, 0.4);
    [-26, 26].forEach((d, k) => { begin(8160 + i * 2 + k); shape([[x + d - 12, y], [x + d + 12, y], [x + d + 8, y - 26], [x + d - 8, y - 26]], on ? '#f6e7a8' : '#d8cdb6', 2.5); });
    if (on) { const c = G.ctx, g = c.createRadialGradient(x, y - 10, 10, x, y - 10, 120); g.addColorStop(0, 'rgba(246,231,168,0.45)'); g.addColorStop(1, 'rgba(246,231,168,0)'); c.fillStyle = g; c.fillRect(x - 130, y - 130, 260, 260); }
  }
  // une porte de chambre : (x, FLOOR) = le milieu du seuil ; o.open (0..1 : le battant pivote sur sa charnière de droite), o.inside (fn : la chambre derrière)
  function door(x, w, h, num, o) {
    o = o || {}; const c = G.ctx, y = FLOOR, sd = 8200 + (num | 0);
    begin(sd); shape([[x - w / 2 - 16, y], [x - w / 2 - 16, y - h - 16], [x + w / 2 + 16, y - h - 16], [x + w / 2 + 16, y]], WOOD, 4.5);
    begin(sd + 1); shape([[x - w / 2, y], [x - w / 2, y - h], [x + w / 2, y - h], [x + w / 2, y]], '#140f17', 0);
    if (o.inside && (o.open || 0) > 0.01) { c.save(); CN.wpath([[x - w / 2, y], [x - w / 2, y - h], [x + w / 2, y - h], [x + w / 2, y]], true, 0); c.clip(); o.inside(); c.restore(); }
    // le battant : il tourne autour de sa charnière (à droite) ; vu de face, il s'amincit
    const kx = Math.cos((o.open || 0) * 1.32), lw = w * kx, hl = o.hingeLeft ? -1 : 1;   // hingeLeft : la charnière à gauche (le jour s'ouvre à droite)
    if (lw > 2) {
      c.save(); c.translate(x + hl * w / 2, y); c.scale(-hl * kx, 1);
      begin(sd + 2); shape([[0, 0], [0, -h], [w, -h], [w, 0]], o.leaf || LEAF, 4.5);
      begin(sd + 3); shape([[w * 0.16, -h * 0.92], [w * 0.84, -h * 0.92], [w * 0.84, -h * 0.58], [w * 0.16, -h * 0.58]], null, 3, true, '#2c2028');
      begin(sd + 4); shape([[w * 0.16, -h * 0.46], [w * 0.84, -h * 0.46], [w * 0.84, -h * 0.08], [w * 0.16, -h * 0.08]], null, 3, true, '#2c2028');
      c.restore();
      // la plaque et la poignée suivent le battant (vues de face, tant qu'il est presque fermé)
      if (kx > 0.55) {
        const px = x + hl * (w / 2 - w * kx * 0.5), kxp = x + hl * (w / 2 - w * kx * 0.86);
        begin(sd + 5); shape([[px - 34, y - h * 0.75 - 16], [px + 34, y - h * 0.75 - 16], [px + 34, y - h * 0.75 + 16], [px - 34, y - h * 0.75 + 16]], BRASS, 3);
        K.num(num, px, y - h * 0.75 - 1, 25, { fill: '#2c2a33', lw: 0, body: true, weight: '700' });
        begin(sd + 6); blob(kxp, y - h * 0.48, 9, 9, BRASS, 3); begin(sd + 7); shape([[kxp - 3, y - h * 0.48 + 18], [kxp + 3, y - h * 0.48 + 18], [kxp + 5, y - h * 0.48 + 36], [kxp - 5, y - h * 0.48 + 36]], '#140f17', 0);
      }
    }
    return { x, y, w, h, kx };
  }
  // la chambre 145, derrière sa porte : un papier peint couleur sang, la lumière d'une ampoule nue
  function room145(t, x0) {
    const c = G.ctx, x = x0 === undefined ? D145.x : x0, w = D145.w, h = D145.h, y = FLOOR;
    c.fillStyle = '#c94b37'; c.fillRect(x - w / 2, y - h, w, h);
    for (let xx = x - w / 2 + 18; xx < x + w / 2; xx += 46) { begin(8300 + xx); line([[xx, y - h], [xx + 2, y - 30]], 18, '#a8372a', 1); }
    begin(8310); shape([[x - w / 2, y - 26], [x + w / 2, y - 28], [x + w / 2, y], [x - w / 2, y]], '#7d2a22', 0);
    // la lumière d'une ampoule nue, hors de vue, qui se balance
    const sw = 40 * S(t * 1.7), g = c.createRadialGradient(x + sw, y - h + 40, 6, x + sw, y - h + 40, 260); g.addColorStop(0, 'rgba(255,238,170,0.7)'); g.addColorStop(1, 'rgba(255,200,120,0)'); c.fillStyle = g; c.fillRect(x - w / 2, y - h, w, h);
  }

  // ---------------------------------------------------------------- le Diable (le même que sa carte, arcane CXLV), debout sur le seuil
  // Dessiné dans le repère de sa carte (512 × 800), les pieds en (262, 642). o : t, act (0..1 : il tend le contrat, sourit de toutes ses dents),
  // reach (0..1 : le bras du contrat se lève), palm (0..1 : la main de droite s'ouvre pour recevoir), laugh (0..1), bow (0..1 : il salue)
  // Rend où sont ses deux mains, dans le repère de l'écran.
  function devil(x, y, u, o) {
    o = o || {}; const t = o.t || 0, act = o.act || 0, reach = o.reach || 0, palm = o.palm || 0, laugh = o.laugh || 0, bow = o.bow || 0;
    const shake = laugh * 3 * S(t * 44), bob = 2.5 * S(t * 2.1) - 3 * act + shake, tw = S(t * 2.6) + 1.2 * act;
    const beck = palm > 0.5 ? 0 : 0.5 + 0.5 * S(t * 5.2), dip = 26 * bow;
    const sx = v => x + (v - 262) * u, sy = v => y + (v - 642) * u;
    const ux = lerp(168, 58, reach), uy = lerp(486, 348, reach) + dip * 0.6;
    const hx = lerp(396, 404, palm), hy = lerp(322 + bob * 0.5, 404, palm) + dip * 0.6;
    at(x, y, 0, u, () => at(-262, -642, 0, 1, () => {
      // la queue, derrière : elle balance, et finit en pointe de flèche
      { const pts = []; for (let k = 0; k <= 8; k++) { const q = k / 8; pts.push([336 + 96 * q + 10 * tw * q * q, 548 - 30 * q - 50 * q * q - 14 * tw * q * q + 10 * S(q * 4 + t * 2.6) * q]); }
        begin(8400); limb(pts, 9, FUR); const e = pts[8], d = pts[7], an = Math.atan2(e[1] - d[1], e[0] - d[0]);
        at(e[0], e[1], an, 1, () => { begin(8401); shape([[-6, 0], [-10, -16], [24, 0], [-10, 16]], FUR, 4); }); }
      // les pattes de bouc et les sabots fendus
      [[218, 204], [306, 318]].forEach((l, i) => { begin(8410 + i); limb([[l[0], 556], [l[0] + (l[1] - l[0]) * 0.4, 600], [l[1], 626]], 15, FUR);
        [-1, 1].forEach(m => shape([[l[1] + m * 2, 622], [l[1] + m * 15, 624], [l[1] + m * 17, 642], [l[1] + m * 2, 642]], INK, 3)); });
      // la veste d'intérieur : velours vert, col châle crème, lavallière rouge ; la ceinture et ses glands
      const top = 388 + bob + dip;
      begin(8420); shape([[186, top], [338, top], [372, 568], [152, 568]], GREEN, 6);
      begin(8421); hatch(170, 520, 188, 560, 5, 18, 1.0, 1.4); hatch(354, 520, 336, 560, 5, 18, 2.2, 1.4);
      begin(8422); shape([[230, top + 2], [294, top + 2], [262, 470 + dip * 0.5]], RED, 4);
      begin(8423); shape([[208, top], [234, top], [262, 476 + dip * 0.5], [256, 498], [226, 470]], CREAM, 4);
      begin(8424); shape([[316, top], [290, top], [262, 476 + dip * 0.5], [268, 498], [298, 470]], CREAM, 4);
      begin(8425); shape([[166, 486], [358, 482], [360, 504], [164, 508]], YELLOW, 4); blob(300, 496, 15, 13, YELLOW, 4);
      [[292, 2], [310, -2]].forEach((q, i) => { const sw = 5 * S(t * 3 + i); begin(8426 + i); line([[q[0], 506], [q[0] + q[1] + sw, 540]], 4, INK, 0.5); shape([[q[0] + q[1] + sw - 7, 536], [q[0] + q[1] + sw + 7, 536], [q[0] + q[1] + sw + 9, 556], [q[0] + q[1] + sw - 9, 556]], YELLOW, 3); });
      // le bras du contrat (à gauche) : la main serre la tringle du rouleau
      begin(8430); limb([[196, top + 16], [lerp(136, 112, reach), lerp(450, 410, reach) + dip * 0.6], [ux, uy]], 22, GREEN);
      begin(8431); blob(ux + 4, uy + 6, 14, 10, YELLOW, 4);
      begin(8432); blob(ux, uy, 16, 13, FUR, 4); [-9, 0, 9].forEach(d => blob(ux + d, uy - 10, 5.5, 5.5, FUR, 3));
      // l'autre bras : la main levée fait « viens » de l'index ; ouverte, elle reçoit
      begin(8440); limb([[328, top + 16], [408, lerp(432, 452, palm) + dip * 0.6], [hx + 2, hy + 22]], 22, GREEN);
      begin(8441); blob(hx + 2, hy + 26, 15, 10, YELLOW, 4);
      begin(8442); shape([[hx - 20, hy + 18], [hx - 22, hy - 6], [hx - 10, hy - 16], [hx + 14, hy - 16], [hx + 22, hy - 4], [hx + 18, hy + 18]], FUR, 4.5);
      begin(8443); shape([[hx - 13, hy + 12], [hx - 14, hy - 4], [hx - 4, hy - 10], [hx + 10, hy - 10], [hx + 14, hy - 2], [hx + 11, hy + 12]], FUR2, 0);
      begin(8444); shape([[hx - 18, hy + 6], [hx - 38, hy - 4], [hx - 40, hy - 12], [hx - 20, hy - 8]], FUR, 3.5);
      if (palm > 0.5) {               // la main ouverte : quatre doigts dressés, griffus
        [[-12, -0.18], [-3, -0.06], [6, 0.06], [15, 0.18]].forEach((q, i) => { const a = -Math.PI / 2 + q[1], b0 = [hx + q[0], hy - 14], b1 = [b0[0] + 26 * Math.cos(a), b0[1] + 26 * Math.sin(a)];
          begin(8450 + i); limb([b0, b1], 8, FUR); at(b1[0], b1[1], a, 1, () => shape([[-2, -5], [14, 0], [-2, 5]], BONE, 2)); });
      } else {
        begin(8445); [[hx + 10, hy - 14], [hx + 20, hy - 8]].forEach(q => blob(q[0], q[1], 6, 6, FUR, 3));
        const a1 = -1.45 + 1.15 * beck, a2 = a1 - 0.1 + 2.1 * beck, b0 = [hx - 4, hy - 16], b1 = [b0[0] + 30 * Math.cos(a1), b0[1] + 30 * Math.sin(a1)], b2 = [b1[0] + 25 * Math.cos(a2), b1[1] + 25 * Math.sin(a2)];
        begin(8446); limb([b0, b1, b2], 9, FUR); at(b2[0], b2[1], a2, 1, () => shape([[-2, -6], [18, 0], [-2, 6]], BONE, 2.2));
      }
      // la tête de bouc
      const hr = 0.04 * S(t * 1.1) - 0.22 * laugh + 0.3 * bow;
      at(262, 300 + bob + dip * 1.6, hr, 1.1, () => at(-262, -300, 0, 1, () => goat(t, act, laugh)));
    }));
    return { contract: [sx(ux), sy(uy)], palm: [sx(hx), sy(hy - 6)] };
  }
  // la tête de bouc du Diable, dans le repère de sa carte (le milieu du front vers (262, 300)) ; o.shut : les yeux fermés
  function goat(t, act, laugh, o) {
    o = o || {};
    if (o.lids) {   // seulement les paupières, fermées (l'écran les pose sur la tête pour la faire cligner)
      [[243, 0.18], [281, -0.18]].forEach((e, i) => at(e[0], 284, e[1], 1, () => { begin(8496 + i); blob(0, 0, 17, 12, FUR, 0); line([[-13, 1], [0, 1], [13, 1]], 3.5, YELLOW, 0.4); }));
      return;
    }
    {
      {
        if (act > 0.05) { const c = G.ctx; c.save(); c.globalAlpha *= 0.5 * act; begin(8460); blob(262, 270, 92 + 14 * act, 96 + 14 * act, YELLOW, 0); c.globalAlpha = c.globalAlpha / 0.5 * 0.7; blob(262, 270, 72, 76, '#f6e7a8', 0); c.restore(); }
        [-1, 1].forEach(m => horn(m));
        [-1, 1].forEach(m => { const X = v => 262 + m * v; begin(8470 + (m > 0 ? 1 : 0));
          shape([[X(40), 262], [X(82), 268], [X(108), 290], [X(78), 300], [X(42), 286]], FUR, 4.5);
          shape([[X(54), 273], [X(82), 279], [X(95), 290], [X(76), 292], [X(54), 284]], RED, 0); });
        begin(8480); shape([[238, 238], [286, 238], [304, 268], [296, 312], [280, 352], [262, 368], [244, 352], [228, 312], [220, 268]], FUR, 6);
        begin(8481); shape([[246, 338], [278, 338], [274, 358], [262, 368], [250, 358]], FUR2, 3); blob(255, 350, 3.5, 2.5, INK, 0); blob(269, 350, 3.5, 2.5, INK, 0);
        begin(8482); shape([[250, 364], [274, 364], [272, 392], [262, 420 + 4 * S(t * 2)], [254, 388]], FUR, 4);
        const grin = Math.max(act, laugh);
        begin(8483);
        if (grin > 0.25) { const op = 16 + 14 * laugh; shape([[238, 322], [286, 322], [278, 322 + op], [246, 322 + op]], '#5a2733', 3); for (let i = 0; i < 6; i++) shape([[241 + i * 7.5, 323], [248 + i * 7.5, 323], [244.5 + i * 7.5, 331]], BONE, 1.4); }
        else line([[240, 320], [250, 328], [262, 330], [274, 328], [284, 320]], 3, '#5a2733', 0.5);
        const shut = o.shut !== undefined ? o.shut : laugh > 0.4 ? 1 : (grin > 0.2 ? 0 : M.blink(t, 'cat'));
        [[243, 0.18], [281, -0.18]].forEach((e, i) => at(e[0], 284, e[1], 1, () => { begin(8490 + i);
          if (shut > 0.5) { line([[-13, laugh > 0.4 ? 4 : 1], [0, laugh > 0.4 ? -4 : 1], [13, laugh > 0.4 ? 4 : 1]], 3.5, YELLOW, 0.4); return; }
          blob(0, 0, 14 + 2 * act, 9 + 2 * act, YELLOW, 3.5); shape([[-9, -2], [9, -2], [9, 2.5], [-9, 2.5]], INK, 0); }));
      }
    }
  }
  // une corne en croissant (celle de la carte) : de la base, sur le front, à la pointe qui revient vers l'intérieur
  function horn(m) {
    const X = v => 262 + m * v, B = (q, a, c2, e) => (1 - q) * (1 - q) * a + 2 * q * (1 - q) * c2 + q * q * e, P = q => [B(q, 22, 30, 86), B(q, 246, 168, 126)], outer = [], inner = [];
    for (let k = 0; k <= 12; k++) { const q = k / 12, p = P(q), r = P(Math.min(1, q + 0.02)), dx = r[0] - p[0], dy = r[1] - p[1], l = Math.hypot(dx, dy) || 1, w = 15 * (1 - q) + 2;
      outer.push([X(p[0] + dy / l * w), p[1] - dx / l * w]); inner.push([X(p[0] - dy / l * w), p[1] + dx / l * w]); }
    begin(8465 + (m > 0 ? 1 : 0)); shape(outer.concat(inner.reverse()), BONE, 5);
    for (let k = 1; k <= 4; k++) { const q = 0.12 + k * 0.15, p = P(q), w = 15 * (1 - q); line([[X(p[0] - w * 0.8), p[1] + w * 0.35], [X(p[0] + w * 0.8), p[1] - w * 0.1]], 2.2, INK, 0.4); }
  }
  // la main seule qui sort de l'entrebâillement et fait « viens » (la porte à peine ouverte), et deux yeux jaunes dans la fente.
  // Dessinée par-dessus la nuit (elle est éclairée par la lumière rouge de la chambre). k : 0..1 (sortie)
  function beckon(open, k, t) {
    if (k <= 0.01) return; const c = G.ctx, x = D145.x - D145.w / 2 + D145.w * (1 - Math.cos(open * 1.32)) + 4, y = FLOOR - D145.h * 0.5, out = E.out3(k), beck = 0.5 + 0.5 * S(t * 6.2);
    // la fente : un trait de lumière rouge du haut en bas
    { const g = c.createLinearGradient(x - 16, 0, x + 16, 0); g.addColorStop(0, rgba('#e0502f', 0)); g.addColorStop(0.5, rgba('#ff7a4a', 0.3 * k)); g.addColorStop(1, rgba('#e0502f', 0)); c.save(); c.globalCompositeOperation = 'lighter'; c.fillStyle = g; c.fillRect(x - 16, FLOOR - D145.h, 32, D145.h); c.restore(); }
    // les yeux, dans la fente, en haut : jaunes, les pupilles couchées
    const bl = M.blink(t * 0.8, 'dog'), ey = FLOOR - D145.h * 0.78;
    [[-11, 0.15], [11, -0.15]].forEach((e, i) => at(x + e[0], ey, e[1], 1, () => { begin(8510 + i); if (bl > 0.5) { line([[-9, 0], [9, 0]], 3, YELLOW, 0.3); return; } blob(0, 0, 9, 6, YELLOW, 2.6); shape([[-6, -1.4], [6, -1.4], [6, 1.6], [-6, 1.6]], INK, 0); }));
    glow(x - 100 * out, y - 70 * out, 110, '#e0502f', 0.45 * k);
    c.save(); c.translate(x, y); c.scale(1.7, 1.7);
    // le bras sort vers la gauche et se lève : la manche verte, le poignet jaune
    const wx = -56 * out, wy = -24 * out;
    begin(8500); limb([[8, 6], [-30 * out, 2], [wx, wy]], 15, GREEN); begin(8501); blob(wx + 1, wy + 3, 10, 8, YELLOW, 3);
    // la main : la paume vers nous, les doigts en haut ; le pouce à droite
    const hx = wx - 2, hy = wy - 18;
    begin(8502); shape([[hx - 15, hy + 14], [hx - 17, hy - 6], [hx - 9, hy - 15], [hx + 10, hy - 15], [hx + 16, hy - 4], [hx + 13, hy + 14]], FUR, 4);
    begin(8503); shape([[hx - 9, hy + 9], [hx - 10, hy - 4], [hx - 4, hy - 9], [hx + 7, hy - 9], [hx + 10, hy - 2], [hx + 8, hy + 9]], FUR2, 0);
    begin(8504); shape([[hx + 12, hy + 7], [hx + 27, hy - 1], [hx + 28, hy - 8], [hx + 13, hy - 4]], FUR, 3);
    begin(8505); [[hx - 1, hy - 15], [hx + 6, hy - 14], [hx + 12, hy - 11]].forEach(q => blob(q[0], q[1], 4.6, 4.6, FUR, 2.6));
    // l'index : dressé, puis il se replie vers la paume (« viens »)
    const a1 = -Math.PI / 2 - 0.15 + 1.1 * beck, a2 = a1 + 1.9 * beck, b0 = [hx - 10, hy - 13], b1 = [b0[0] + 17 * Math.cos(a1), b0[1] + 17 * Math.sin(a1)], b2 = [b1[0] + 14 * Math.cos(a2), b1[1] + 14 * Math.sin(a2)];
    begin(8506); limb([b0, b1, b2], 7.5, FUR); at(b2[0], b2[1], a2, 1, () => shape([[-1.5, -4], [10, 0], [-1.5, 4]], BONE, 1.8));
    c.restore();
  }

  // la bulle du « pssst » : trois points, au-dessus de la main
  function psst(k, t) { const bx = D145.x - 380, by = FLOOR - D145.h * 0.5 - 230; K.bubble(bx, by, 150, 86, D145.x - 250, FLOOR - D145.h * 0.5 - 130, { k, seed: 8950 }, () => [-34, 0, 34].forEach((d, i) => { begin(8951 + i); blob(bx + d, by + 4 * S(t * 9 + i), 8, 8, INK, 0); })); }

  // ---------------------------------------------------------------- le contrat, les pièces, la plume, la bourse
  // le contrat : (x, y) = le milieu de sa tringle ; k : déroulé ; o.sign (0..1 : la signature se trace), o.burn (0..1 : il brûle par le bas), o.flare
  const CW = 236, CH = 300;
  function contract(x, y, k, o) {
    if (k <= 0.01) return; o = o || {}; const c = G.ctx, h = CH * E.out2(k), burn = o.burn || 0;
    const draw = () => {
      begin(8600); shape([[x - CW / 2 + 8, y + 6], [x + CW / 2 - 8, y + 6], [x + CW / 2 - 12, y + h], [x - CW / 2 + 12, y + h]], '#f4ead2', 4);
      begin(8601); hatch(x - CW / 2 + 22, y + h - 18, x + CW / 2 - 30, y + h - 14, 7, 10, -1.2, 1.2, '#b9a98a');
      if (k > 0.6) {
        const a = clamp((k - 0.6) / 0.3, 0, 1); c.save(); c.globalAlpha *= a;
        K.pic('picto_oeil', x, y + 64, 70);
        coinStack(x - 54, y + 152, 0.9); if (!o.noPrice) K.num('250', x + 34, y + 152, 52, { fill: '#2c2a33', lw: 0, body: true, weight: '700' });
        begin(8602); line([[x - 86, y + 240], [x + 86, y + 240]], 2.4, INK, 0.3);
        if (!(o.sign > 0)) { begin(8603); line([[x - 92, y + 222], [x - 76, y + 238]], 3.5, RED, 0.3); line([[x - 76, y + 222], [x - 92, y + 238]], 3.5, RED, 0.3); }
        c.restore();
      }
      if (o.sign > 0) { const pts = []; for (let i = 0; i <= 26; i++) { const q = i / 26; pts.push([x - 78 + 156 * q, y + 228 - 16 * S(q * 15) * (1 - q * 0.5) - 6 * Math.abs(S(q * 7.3))]); } K.pen(pts, o.sign, RED, 5, 8604); }
      // la tringle et le rouleau du bas
      begin(8605); shape([[x - CW / 2 - 8, y - 12], [x + CW / 2 + 8, y - 12], [x + CW / 2 + 8, y + 12], [x - CW / 2 - 8, y + 12]], '#7a4a30', 4);
      begin(8606); blob(x - CW / 2 - 12, y, 9, 14, BRASS, 3.5); blob(x + CW / 2 + 12, y, 9, 14, BRASS, 3.5);
      if (burn <= 0) { begin(8607); blob(x - CW / 2 + 12, y + h, 9, 12, '#e3d6b4', 3); blob(x + CW / 2 - 12, y + h, 9, 12, '#e3d6b4', 3); begin(8608); line([[x - CW / 2 + 12, y + h + 1], [x + CW / 2 - 12, y + h + 1]], 9, '#e3d6b4', 0.4); }
    };
    if (burn <= 0) { draw(); if (o.flare > 0.01) flare(x, y + h * 0.55, o.flare); return; }
    // il brûle : on efface sous une ligne de feu qui monte, ondulée ; des flammes et des braises le long
    const m = c.getTransform(), edge = lerp(y + h + 10, y + 4, E.in2(burn)), wav = q => edge + 14 * S(q * 13 + burn * 20) + 8 * S(q * 31 - burn * 30);
    const cv = CN.layer(xx => { xx.setTransform(m); const o2 = G.ctx; G.ctx = xx; draw(); xx.globalCompositeOperation = 'destination-out'; xx.beginPath(); xx.moveTo(x - 200, y + 400); for (let i = 0; i <= 30; i++) { const q = i / 30; xx.lineTo(x - CW / 2 - 20 + (CW + 40) * q, wav(q)); } xx.lineTo(x + 200, y + 400); xx.closePath(); xx.fill(); xx.globalCompositeOperation = 'source-over'; G.ctx = o2; });
    c.save(); c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha *= 1 - ss(0.8, 1, burn); c.drawImage(cv, 0, 0); c.restore(); CN.release(cv);
    if (burn < 0.98) for (let i = 0; i <= 9; i++) { const q = i / 9, fx = x - CW / 2 + 6 + (CW - 12) * q, fy = wav(q), fl = 18 + 12 * S(i * 2.3 + G.t * 31);
      c.save(); c.globalCompositeOperation = 'lighter'; c.globalAlpha *= 0.8; begin(8620 + i); blob(fx, fy - fl * 0.45, 12, fl, '#e8742f', 0); blob(fx, fy - fl * 0.25, 7, fl * 0.55, '#f6d36a', 0); c.restore(); }
    for (let i = 0; i < 9; i++) { const q = (G.t * 1.7 + hash(i, 4, 2)) % 1, ex = x - CW / 2 + CW * hash(i, 5, 1) + 30 * S(q * 6 + i), ey = edge - 200 * q; if (q < 0.9) { c.save(); c.globalAlpha *= (1 - q) * Math.min(1, burn * 4); begin(8640 + i); blob(ex, ey, 3.5, 3.5, '#f6a23a', 0); c.restore(); } }
  }
  function flare(x, y, k) { const c = G.ctx, g = c.createRadialGradient(x, y, 10, x, y, 260); g.addColorStop(0, rgba('#ff6a3a', 0.6 * k)); g.addColorStop(1, rgba('#ff6a3a', 0)); c.save(); c.globalCompositeOperation = 'lighter'; c.fillStyle = g; c.fillRect(x - 270, y - 270, 540, 540); c.restore(); }
  // une pièce d'or : sp (tour sur elle-même, en radians)
  function coin(x, y, r, sp, seed) { const k = Math.cos(sp || 0), w = Math.max(2, r * Math.abs(k)); begin(8700 + (seed || 0)); blob(x, y, w, r, k > 0 ? '#e0ac35' : '#c38d24', 3); if (Math.abs(k) > 0.45) { begin(8730 + (seed || 0)); blob(x, y, w * 0.58, r * 0.58, null, 1.8); } }
  function coinStack(x, y, s) { for (let i = 0; i < 4; i++) { begin(8760 + i); const yy = y + 22 * s - i * 11 * s; shape([[x - 26 * s, yy], [x + 26 * s, yy], [x + 26 * s, yy - 9 * s], [x - 26 * s, yy - 9 * s]], i === 3 ? '#e0ac35' : '#c99a2e', 2.6); } begin(8770); blob(x, y - 22 * s, 26 * s, 9 * s, '#e0ac35', 2.6); }
  // une pluie de pièces de a vers b (k : 0..1 sur toute la pluie) ; rend combien sont arrivées (0..1)
  function coinRain(a, b, k, n, t) {
    if (k <= 0 || k >= 1.3) return 0; let got = 0;
    for (let i = 0; i < n; i++) {
      const t0 = i / n * 0.75, q = (k - t0) / 0.32; if (q >= 1) { got++; continue; } if (q <= 0) continue;
      const e = E.io2(q), px = lerp(a[0], b[0], e) + 18 * S(i * 2.1), py = lerp(a[1], b[1], e) - (180 + 40 * hash(i, 1, 3)) * S(q * Math.PI);
      coin(px, py, 15, t * 14 + i, i % 20);
    }
    return got / n;
  }
  // la plume du Diable : (x, y) = sa pointe ; elle écrit en rouge
  function quill(x, y, rot, k) { if (k <= 0.01) return; const c = G.ctx; c.save(); c.globalAlpha *= clamp(k * 2, 0, 1); c.translate(x, y); c.rotate(rot); begin(8800); CN.feather(-8, -48, -1.72, 72, CREAM); line([[0, 0], [-12, -92]], 3, INK, 0.3); begin(8801); shape([[-3, -4], [3, -4], [1, 8]], RED, 2); c.restore(); }
  // la bourse (la part de l'ancien possédé) : un sac d'or noué, « 50 » dessus
  function pouch(x, y, s, rot) { const c = G.ctx; c.save(); c.translate(x, y); c.rotate(rot || 0); c.scale(s, s); begin(8820); shape([[-26, 26], [-32, -2], [-14, -20], [14, -20], [32, -2], [26, 26]], '#b98250', 4); begin(8821); shape([[-12, -20], [12, -20], [16, -34], [-16, -34]], '#b98250', 3.5); line([[-14, -22], [14, -22]], 3.5, RED, 0.3); K.num('50', 0, 6, 26, { fill: '#2c2a33', lw: 0, body: true, weight: '700' }); c.restore(); }

  // ---------------------------------------------------------------- la nuit
  // un voile sombre sur tout le décor, troué par les lumières : holes = [[x, y, r, force], …]
  function night(c, k, holes) {
    if (k <= 0.01) return; const m = c.getTransform();
    const cv = CN.layer(x => { x.setTransform(m); x.fillStyle = rgba('#120f18', 0.86 * k); x.fillRect(-60, -60, 2040, 1200); x.globalCompositeOperation = 'destination-out';
      holes.forEach(h => { if (h[3] <= 0.01) return; const g = x.createRadialGradient(h[0], h[1], h[2] * 0.15, h[0], h[1], h[2]); g.addColorStop(0, 'rgba(0,0,0,' + h[3] + ')'); g.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = g; x.fillRect(h[0] - h[2], h[1] - h[2], h[2] * 2, h[2] * 2); }); x.globalCompositeOperation = 'source-over'; });
    c.save(); c.setTransform(1, 0, 0, 1, 0, 0); c.drawImage(cv, 0, 0); c.restore(); CN.release(cv);
  }
  // une lumière colorée (additive)
  function glow(x, y, r, col, a) { if (a <= 0.01) return; const c = G.ctx, g = c.createRadialGradient(x, y, r * 0.08, x, y, r); g.addColorStop(0, rgba(col, a)); g.addColorStop(1, rgba(col, 0)); c.save(); c.globalCompositeOperation = 'lighter'; c.fillStyle = g; c.fillRect(x - r, y - r, r * 2, r * 2); c.restore(); }
  // la lumière rouge de la 145 qui tombe sur la moquette quand la porte s'ouvre (o : 0..1)
  function spill(o, a) {
    if (a <= 0.01) return; const c = G.ctx, x0 = D145.x - D145.w / 2, x1 = x0 + D145.w * Math.max(0.06, o), y = FLOOR;
    c.save(); c.globalCompositeOperation = 'lighter'; const g = c.createLinearGradient(0, y, 0, y + 300); g.addColorStop(0, rgba('#e0502f', 0.42 * a)); g.addColorStop(1, rgba('#e0502f', 0));
    c.fillStyle = g; c.beginPath(); c.moveTo(x0, y); c.lineTo(x1, y); c.lineTo(x1 - 120 - 240 * o, y + 300); c.lineTo(x0 - 260 - 300 * o, y + 300); c.closePath(); c.fill(); c.restore();
  }
  // la ligne de lumière sous une porte
  function underGlow(x, w, col, a) { if (a <= 0.01) return; const c = G.ctx; c.save(); c.globalCompositeOperation = 'lighter'; const g = c.createLinearGradient(0, FLOOR - 3, 0, FLOOR + 26); g.addColorStop(0, rgba(col, 0.6 * a)); g.addColorStop(1, rgba(col, 0)); c.fillStyle = g; c.fillRect(x - w / 2 - 10, FLOOR - 3, w + 20, 29); c.restore(); }

  // ---------------------------------------------------------------- les morceaux communs aux deux films
  // la porte 145, son Diable, son contrat : tout ce qui se passe au fond du couloir
  // s = { open, hand, devil, act, reach, palm, laugh, bow, roll, sign, burn, flare, quill: [x, y, rot, k], pay: { k, from, n } }
  function at145(t, s) {
    let hands = null;
    door(D145.x, D145.w, D145.h, '145', { open: s.open, inside: () => room145(t) });
    // le Diable, sur le seuil : tant que la porte s'ouvre, on ne le voit que dans l'embrasure ; ensuite il en déborde (ses mains, son contrat)
    if (s.devil > 0.01) {
      const c = G.ctx, x0 = D145.x - D145.w / 2, x1 = D145.x + D145.w / 2; c.save(); c.globalAlpha *= clamp(s.devil * 1.5, 0, 1);
      if (s.open < 0.6) { CN.wpath([[x0, FLOOR], [x0, FLOOR - D145.h], [x1, FLOOR - D145.h], [x1, FLOOR]], true, 0); c.clip(); }
      hands = devil(DEV.x, DEV.y + 30 * (1 - E.out3(s.devil)), DEV.u, { t, act: s.act, reach: s.reach, palm: s.palm, laugh: s.laugh, bow: s.bow });
      c.restore();
    }
    return hands;
  }

  // ---------------------------------------------------------------- le film de celui qui signe
  const TS = { ajar: 0.45, hand: 0.6, psst: 0.7, startle: 0.82, come: 1.55, arrive: 2.7, open: 2.55, devil: 2.62, roll: 2.95, pay: 3.3, quill: 4.08, sign: 4.25, signed: 4.7, burn: 4.75, ember: 5.05, eye: 5.35, whip: 5.45, hook: 5.9, laugh: 6.25, bow: 6.75, slam: 7.0, turn: 7.2, hide: 7.45, glance: 7.85, unslit: 8.1, end: 8.8 };
  const SG = CN.Pc = { TS };
  // pour les images de l'écran (pacte_pieces.js : la porte 145 du hall, la chambre, le contrat)
  Object.assign(SG, { door, room145, devil, goat, horn, beckon, glow, contract, coin, coinStack, quill, pouch, D145, FLOOR, CW, CH, FUR, FUR2, WOOD, LEAF, BRASS, WALL, CARPET });
  const EYE_S = [1000, 236];
  function camSign(t) {
    const KF = [[0, 960, 540, 1], [2.5, 960, 540, 1], [3.1, 1182, 560, 1.3], [5.0, 1182, 560, 1.3], [5.5, 1050, 520, 1.12], [7.1, 1050, 520, 1.12], [7.6, 960, 540, 1.04]];
    if (t <= KF[0][0]) return KF[0].slice(1); for (let i = 1; i < KF.length; i++) if (t < KF[i][0]) { const a = KF[i - 1], b = KF[i], e = E.io2((t - a[0]) / (b[0] - a[0])); return [lerp(a[1], b[1], e), lerp(a[2], b[2], e), Math.exp(lerp(Math.log(a[3]), Math.log(b[3]), e))]; }
    return KF[KF.length - 1].slice(1);
  }
  function filmSigne(c, t, n) {
    const T = TS, cam = camSign(t), sh = CN.shake(t - T.slam, 8, 0.35), sh2 = CN.shake(t - T.hook, 6, 0.3);
    c.save(); c.translate(sh[0] + sh2[0], sh[1] + sh2[1]); c.translate(960, 540); c.scale(cam[2], cam[2]); c.translate(-cam[0], -cam[1]);
    flat(c); corridor(t, false);
    ROOMS.forEach(r => door(r.x, RW, RH, r.n));
    // ---- la porte 145 : elle s'entrouvre, la main fait « viens » ; puis grande ouverte, le Diable ; elle claque
    const open = (t < T.open ? 0.13 * E.out3(seg(t, T.ajar, T.ajar + 0.4)) : lerp(0.13, 1, E.out3(seg(t, T.open, T.open + 0.35)))) * (1 - E.in3(seg(t, T.slam - 0.14, T.slam)));
    const s = { open, hand: hump(t, T.hand, T.hand + 0.25, T.open - 0.05, T.open + 0.12), devil: pop(t, T.devil, 0.35) * (t < T.slam - 0.1 ? 1 : 0),
      act: ss(T.roll - 0.1, T.roll + 0.2, t) * (1 - ss(T.laugh - 0.05, T.laugh + 0.1, t)) + 0.6 * ss(T.bow, T.bow + 0.2, t), reach: ss(T.roll - 0.25, T.roll + 0.1, t) * (1 - ss(T.burn + 0.3, T.burn + 0.6, t)),
      palm: hump(t, T.pay - 0.2, T.pay, T.quill, T.quill + 0.2), laugh: hump(t, T.laugh, T.laugh + 0.12, T.bow - 0.05, T.bow + 0.1), bow: ss(T.bow, T.bow + 0.2, t) };
    const hands = at145(t, s);
    underGlow(D145.x, D145.w, '#e0502f', 1);
    // ---- le héros : il entend, sursaute, regarde partout, va sur la pointe des pieds ; il paie ; le fil le prend
    const stop = STOP - ({ snake: 40, dog: 40 }[n] || 0), walk = seg(t, T.come, T.arrive), hx = t < T.turn ? lerp(470, stop, E.io2(walk)) : lerp(stop, stop - 250, E.io2(seg(t, T.turn, T.glance))), lift = hump(t, T.hook, T.hook + 0.12, T.hook + 0.35, T.hook + 0.55);
    const horns = ss(T.hook + 0.05, T.hook + 0.3, t) * (1 - ss(T.hide, T.hide + 0.3, t)), slit = t > T.hook + 0.05 && t < T.unslit ? 1 : 0, red = ss(T.hook, T.hook + 0.2, t) * (1 - ss(T.hide, T.hide + 0.5, t));
    let po, kind = 'idle', flip = false;
    if (t < T.startle) po = M.pose(n, 'sit', t);
    else if (t < T.come) { const q = (t - T.startle) / (T.come - T.startle); po = Object.assign({}, M.pose(n, 'idle', t), { wide: true, look: [q < 0.35 ? 0.9 : q < 0.7 ? -0.9 : 0.9, -0.1] }); flip = q > 0.35 && q < 0.7; }
    else if (t < T.arrive) po = Object.assign({}, M.pose(n, 'walk', t, (t - T.come) * 13), { lean: 0.08, look: [0.9, -0.2] });
    else if (t < T.hook) po = Object.assign({}, M.pose(n, 'idle', t), { look: t > T.pay && t < T.quill ? [0.6, -0.8] : t > T.quill && t < T.burn ? [0.8, 0.1] : [0.9, -0.4], wide: t > T.burn && t < T.hook, mouth: t > T.pay && t < T.quill ? 0.4 : 0 });
    else if (t < T.turn) po = Object.assign({}, M.mix(M.pose(n, 'idle', t), M.pose(n, 'menace', t), hump(t, T.hook, T.hook + 0.15, T.laugh, T.laugh + 0.3)), { look: [0.9, -0.5] });
    else if (t < T.glance) { po = Object.assign({}, M.pose(n, 'walk', t, (t - T.turn) * 13), { lean: 0.08, look: [0.9, -0.1] }); flip = true; }
    else po = Object.assign({}, M.pose(n, 'idle', t), { look: [0.8, -0.3], happy: t < T.unslit - 0.06 || t > T.unslit + 0.12, blink: hump(t, T.unslit - 0.06, T.unslit - 0.02, T.unslit + 0.02, T.unslit + 0.08) > 0.5 ? 1 : 0 });
    po = Object.assign({}, po, { hornL: horns, hornR: horns, slit, demon: 0.3 * red, hat: 1 - horns });
    if (red > 0.01) glow(hx, GY - 120, 300, '#d8392b', 0.45 * red);
    const rows = heroRow(t, (m) => m === n ? { pose: po, x: hx, y: GY - 40 * lift, flip } : { hide: true });
    if (t > T.glance && t < T.unslit + 0.1) { const EY = { snake: [-8, 72], toad: [0, 80], rat: [-5, 106], owl: [0, 117], fish: [0, 92], dog: [6, 69] }[n], h = headOf(n, hx - HX[n] + EY[0], EY[1]); glow(h[0], h[1], 70, '#ff3a2a', 0.7 * hump(t, T.glance, T.glance + 0.08, T.unslit - 0.08, T.unslit)); }
    if (t > T.hide && t < T.hide + 0.6) { const h = headOf(n, hx - HX[n], 0); CN.puff(h[0], h[1] - 40, 52, (t - T.hide) / 0.6, '#5a4f66', 8970); }
    if (t > T.startle - 0.02 && t < T.come) K.mark('!', headOf(n, hx - HX[n], 0)[0], headOf(n)[1] - 60, 84, pop(t, T.startle, 0.22) * (1 - ss(T.startle + 0.6, T.startle + 0.75, t)), RED);
    // ---- le contrat : déroulé vers lui ; il paie (une pluie d'or vers la main du Diable) ; la plume signe seule ; il brûle
    if (hands) {
      const cp = hands.contract, roll = ss(T.roll, T.roll + 0.35, t);
      contract(cp[0], cp[1] + 8, roll, { sign: seg(t, T.sign, T.signed), burn: seg(t, T.burn, T.ember + 0.1), flare: beat(t, T.signed + 0.02, 0.3) });
      const from = headOf(n, stop - HX[n] + 40, 60), got = coinRain(from, hands.palm, seg(t, T.pay, T.quill - 0.05) * 1.28, 18, t);
      if (t > T.pay && t < T.quill + 0.3) { const kk = pop(t, T.pay + 0.1, 0.2) * (1 - ss(T.quill, T.quill + 0.25, t)); K.num(String(Math.round(250 * got / 5) * 5), hands.palm[0], hands.palm[1] - 70, 56, { fill: YELLOW, k: kk, lw: 9 }); }
      // la plume : de la main du Diable à la ligne, elle signe, et repart
      const qk = hump(t, T.quill, T.quill + 0.15, T.signed, T.signed + 0.15), qs = seg(t, T.sign, T.signed);
      if (qk > 0.01) { const sx = cp[0] - 78 + 156 * qs, sy = cp[1] + 8 + 226 - 16 * S(qs * 15) * (1 - qs * 0.5); const p = t < T.sign ? [lerp(hands.palm[0], cp[0] - 78, E.io2(seg(t, T.quill, T.sign))), lerp(hands.palm[1] - 40, cp[1] + 234, E.io2(seg(t, T.quill, T.sign)))] : t < T.signed ? [sx, sy] : [lerp(cp[0] + 78, hands.palm[0], E.io2(seg(t, T.signed, T.signed + 0.15))), lerp(cp[1] + 220, hands.palm[1] - 40, E.io2(seg(t, T.signed, T.signed + 0.15)))];
        quill(p[0], p[1], 0.25 + 0.2 * S(t * 30) * (t > T.sign && t < T.signed ? 1 : 0), qk); }
      // la braise qui monte et allume l'œil
      const ek = seg(t, T.ember, T.eye + 0.05); if (ek > 0 && ek < 1) { const e = E.io2(ek), ex = lerp(cp[0], EYE_S[0], e) + 60 * S(ek * 9) * (1 - ek), ey = lerp(cp[1] + 60, EYE_S[1], e); glow(ex, ey, 70, '#ff6a3a', 0.8); begin(8900); blob(ex, ey, 9, 9, '#f6a23a', 2); }
    }
    K.gutter(c, 0.7);
    // ---- la nuit : le couloir dans le noir, la lumière rouge de la 145, une veilleuse autour de lui
    night(c, 1, [[D145.x, FLOOR - 220, 160 + 440 * open, 0.95], [hx, GY - 120, 300, 0.72], [EYE_S[0], EYE_S[1], 220, 0.6 * pop(t, T.eye, 0.3) * (1 - ss(T.hide + 0.25, T.hide + 0.6, t))]]);
    spill(open, 1); beckon(open, s.hand, t);
    ROOMS.forEach((r, i) => { underGlow(r.x, RW, '#f6d36a', 0.25); for (let j = 0; j < 2; j++) K.zed(r.x + 30, FLOOR - 16, 30, ((t * 0.55 + i * 0.31 + j * 0.5) % 1)); });
    // la bulle du « pssst » : trois points, près de la main
    { const k = pop(t, T.psst, 0.25) * (1 - ss(T.come - 0.1, T.come + 0.1, t)); psst(k, t); }
    // ---- l'œil de Melchisédech ; son fil arraché à quelqu'un d'autre (il pendait hors de la page, à gauche), qui vient le prendre
    const eyeK = pop(t, T.eye, 0.35) * (1 - ss(T.hide + 0.25, T.hide + 0.6, t));
    if (eyeK > 0.01) {
      const bk = M.local(rows[n] ? rows[n].pl : { x: hx, y: GY, u: U }, M.AT[n].back), a0 = [EYE_S[0], EYE_S[1] + 34];
      const w = seg(t, T.whip, T.hook), end = t < T.whip ? [-80, 980] : t < T.hook ? [lerp(-80, bk[0], E.in2(w)) , lerp(980, bk[1], E.in2(w)) - 380 * S(w * Math.PI)] : bk;
      if (t > T.whip - 0.1 && t < T.whip + 0.2) { const q = (t - T.whip + 0.1) / 0.3; Vi.slash(70, 860, -0.7, 90, q); }
      c.save(); c.globalAlpha *= clamp(eyeK * 1.5, 0, 1); Vi.thread(a0, end, t < T.hook ? 60 * (1 - w) : 0, 2.6, 3); c.restore();
      if (t > T.hook - 0.02 && t < T.hook + 0.3) { const q = (t - T.hook + 0.02) / 0.32; c.save(); c.globalAlpha *= 1 - q; begin(8960); CN.spark(bk[0], bk[1], 40 * (1 - q) + 12, YELLOW, q * 3); c.restore(); }
      glow(EYE_S[0], EYE_S[1], 200, '#e8472f', 0.4 * eyeK);
      const open2 = clamp(ss(T.eye, T.eye + 0.3, t) * (1 - ss(T.hide + 0.25, T.hide + 0.45, t)), 0, 1);
      Vi.eyeProp(EYE_S[0], EYE_S[1], { k: eyeK * 2.1, open: open2, mad: t > T.hook ? 0.9 : 0.4, spin: t * 0.9, lx: clamp((bk[0] - EYE_S[0]) / 400, -0.8, 0.8), ly: 0.7 });
    }
    c.restore();
    G.ctx = c; CN.finish(c, { vignette: 0.3 });
    CN.flash(c, '#15131a', 1 - ss(0, 0.35, t));
    CN.flash(c, '#15131a', ss(T.end - 0.5, T.end - 0.02, t));
  }

  // ---------------------------------------------------------------- le film de toute la table
  const TP = { off: [0.3, 0.5, 0.7], ajar: 0.85, hand: 1.0, psst: 1.1, come: 1.45, arrive: 2.95, open: 2.85, devil: 2.95, roll: 3.2, pay: 3.55, quill: 4.25, sign: 4.4, signed: 4.85, burn: 4.9, ember: 5.2, eye: 5.45, snap: 6.1, hook: 6.55, pouch: 6.85, catch: 7.4, slam: 7.65, melt: 7.8, black: 8.25, dawn: 8.5, ask: 9.05, wink: 10.0, end: 10.9 };
  SG.TP = TP;
  const EYE_P = [880, 236], OLD = 330;
  function camAll(t) {
    const KF = [[0, 960, 540, 1], [2.8, 960, 540, 1], [3.3, 1182, 560, 1.28], [5.1, 1182, 560, 1.28], [5.6, 960, 540, 1], [8.2, 960, 540, 1]];
    if (t <= KF[0][0]) return KF[0].slice(1); for (let i = 1; i < KF.length; i++) if (t < KF[i][0]) { const a = KF[i - 1], b = KF[i], e = E.io2((t - a[0]) / (b[0] - a[0])); return [lerp(a[1], b[1], e), lerp(a[2], b[2], e), Math.exp(lerp(Math.log(a[3]), Math.log(b[3]), e))]; }
    return KF[KF.length - 1].slice(1);
  }
  function filmPacte(c, t) {
    const T = TP;
    if (t >= T.black) return dawn(c, t);
    const cam = camAll(t), sh = CN.shake(t - T.slam, 8, 0.35), sh2 = CN.shake(t - T.snap, 6, 0.3);
    c.save(); c.translate(sh[0] + sh2[0], sh[1] + sh2[1]); c.translate(960, 540); c.scale(cam[2], cam[2]); c.translate(-cam[0], -cam[1]);
    flat(c); corridor(t, false);
    ROOMS.forEach(r => door(r.x, RW, RH, r.n));
    const open = (t < T.open ? 0.13 * E.out3(seg(t, T.ajar, T.ajar + 0.4)) : lerp(0.13, 1, E.out3(seg(t, T.open, T.open + 0.35)))) * (1 - E.in3(seg(t, T.slam - 0.14, T.slam)));
    const s = { open, hand: hump(t, T.hand, T.hand + 0.25, T.open - 0.05, T.open + 0.12), devil: pop(t, T.devil, 0.35) * (t < T.slam - 0.1 ? 1 : 0),
      act: ss(T.roll - 0.1, T.roll + 0.2, t) * (1 - ss(T.snap - 0.2, T.snap, t)) + 0.8 * hump(t, T.pouch - 0.1, T.pouch, T.catch, T.slam), reach: ss(T.roll - 0.25, T.roll + 0.1, t) * (1 - ss(T.burn + 0.3, T.burn + 0.6, t)),
      palm: hump(t, T.pay - 0.2, T.pay, T.quill, T.quill + 0.2), laugh: hump(t, T.snap, T.snap + 0.1, T.pouch - 0.15, T.pouch), bow: 0 };
    const hands = at145(t, s);
    underGlow(D145.x, D145.w, '#e0502f', 1);
    K.gutter(c, 0.7);
    // ---- la nuit tombe sur tout ; seule la 145 éclaire
    night(c, 1, [[D145.x, FLOOR - 220, 160 + 440 * open, 0.95], [EYE_P[0], EYE_P[1], 240, 0.5 * pop(t, T.eye, 0.3) * (1 - ss(T.melt + 0.05, T.melt + 0.4, t))]]);
    spill(open, 1); beckon(open, s.hand, t);
    ROOMS.forEach((r, i) => { underGlow(r.x, RW, '#f6d36a', 1 - ss(T.off[i], T.off[i] + 0.06, t)); for (let j = 0; j < 2; j++) { const q = (t * 0.55 + i * 0.31 + j * 0.5) % 1; if (t > T.off[i] + 0.2) K.zed(r.x + 30, FLOOR - 16, 30, q); } });
    { const k = pop(t, T.psst, 0.25) * (1 - ss(T.come, T.come + 0.2, t)); psst(k, t); }
    // ---- celui qui vient signer : n'importe lequel des quatre ; il sort du noir, file à la 145
    const melt = 1 - ss(T.melt, T.melt + 0.35, t), walk = seg(t, T.come, T.arrive), bx = lerp(600, STOP, E.io2(walk)), lift = hump(t, T.hook, T.hook + 0.12, T.hook + 0.35, T.hook + 0.55);
    const bHorn = ss(T.hook + 0.05, T.hook + 0.3, t), inK = ss(T.come - 0.1, T.come + 0.35, t) * melt;
    if (bHorn > 0.01) glow(bx, GY - 120, 300, '#d8392b', 0.4 * bHorn * melt);
    if (inK > 0.01) K.anyone(bx, GY - 40 * lift, U, t, { rate: 5, kind: t > T.come && t < T.arrive ? 'walk' : 'idle', col: '#4d4259', alpha: inK, eyes: bHorn > 0.5, pose: Object.assign({ hornL: bHorn, hornR: bHorn }, t > T.come && t < T.arrive ? { lean: 0.1 } : {}) });
    // ---- l'ancien possédé : une autre ombre, au fond du couloir, que l'œil tient par son fil ; le fil casse, ses cornes sautent : délivré
    const oldK = ss(T.eye, T.eye + 0.35, t) * melt, freed = t > T.snap, oy = GY - 30 * E.arc(seg(t, T.catch, T.catch + 0.3)) - (freed ? 14 * Math.abs(S((t - T.snap) * 11)) * (1 - ss(T.snap + 0.3, T.snap + 0.9, t)) : 0);
    if (oldK > 0.01) {
      if (!freed) glow(OLD, GY - 120, 260, '#d8392b', 0.35 * oldK);
      K.anyone(OLD, oy, U, t + 0.37, { rate: 5, col: '#4d4259', alpha: oldK, eyes: !freed, kind: freed && t < T.catch ? 'cheer' : 'idle', pose: freed ? {} : { hornL: 1, hornR: 1 } });
      if (freed && t < T.snap + 1.2) [-1, 1].forEach(sg => { const d = t - T.snap - (sg > 0 ? 0.05 : 0); if (d < 0) return; const p0 = [OLD + sg * 40, GY - 210], x = p0[0] + sg * 170 * d, y = Math.min(GY - 6, p0[1] - 460 * d + 0.5 * 1900 * d * d); c.save(); c.globalAlpha *= (1 - ss(0.8, 1.2, d)) * melt; M.horn(x, y, U, sg * d * 9, sg, 62); c.restore(); });
    }
    // ---- le contrat, l'or, la plume, le feu ; la braise allume l'œil
    if (hands) {
      const cp = hands.contract, roll = ss(T.roll, T.roll + 0.35, t);
      contract(cp[0], cp[1] + 8, roll, { sign: seg(t, T.sign, T.signed), burn: seg(t, T.burn, T.ember + 0.1), flare: beat(t, T.signed + 0.02, 0.3) });
      const got = coinRain([STOP + 30, GY - 140], hands.palm, seg(t, T.pay, T.quill - 0.05) * 1.28, 18, t);
      if (t > T.pay && t < T.quill + 0.3) { const kk = pop(t, T.pay + 0.1, 0.2) * (1 - ss(T.quill, T.quill + 0.25, t)); K.num(String(Math.round(250 * got / 5) * 5), hands.palm[0], hands.palm[1] - 70, 56, { fill: YELLOW, k: kk, lw: 9 }); }
      const qk = hump(t, T.quill, T.quill + 0.15, T.signed, T.signed + 0.15), qs = seg(t, T.sign, T.signed);
      if (qk > 0.01) { const sx = cp[0] - 78 + 156 * qs, sy = cp[1] + 8 + 226 - 16 * S(qs * 15) * (1 - qs * 0.5); const p = t < T.sign ? [lerp(hands.palm[0], cp[0] - 78, E.io2(seg(t, T.quill, T.sign))), lerp(hands.palm[1] - 40, cp[1] + 234, E.io2(seg(t, T.quill, T.sign)))] : t < T.signed ? [sx, sy] : [lerp(cp[0] + 78, hands.palm[0], E.io2(seg(t, T.signed, T.signed + 0.15))), lerp(cp[1] + 220, hands.palm[1] - 40, E.io2(seg(t, T.signed, T.signed + 0.15)))];
        quill(p[0], p[1], 0.25 + 0.2 * S(t * 30) * (t > T.sign && t < T.signed ? 1 : 0), qk); }
      const ek = seg(t, T.ember, T.eye + 0.05); if (ek > 0 && ek < 1) { const e = E.io2(ek), ex = lerp(cp[0], EYE_P[0], e) + 60 * S(ek * 9) * (1 - ek), ey = lerp(cp[1] + 60, EYE_P[1], e); glow(ex, ey, 70, '#ff6a3a', 0.8); begin(8900); blob(ex, ey, 9, 9, '#f6a23a', 2); }
      // la part de l'ancien : le Diable lui lance une bourse
      const pk = seg(t, T.pouch, T.catch); if (pk > 0) { const p = pk < 1 ? M.arc(hands.palm, [OLD + 34, GY - 120], E.io2(pk), 420) : [OLD + 34, oy - 120]; pouch(p[0], p[1], 1.05 * melt, pk < 1 ? pk * 9 : 0.15 * S(t * 3)); }
    }
    // ---- l'œil de Melchisédech, son fil : il tient l'ancien ; il casse ; il fouette l'air et prend celui qui a signé
    const eyeK = pop(t, T.eye, 0.35) * (1 - ss(T.melt + 0.05, T.melt + 0.4, t));
    if (eyeK > 0.01) {
      const a0 = [EYE_P[0], EYE_P[1] + 34], ob = [OLD - 22, GY - 120], bb = [bx - 22, GY - 120 - 40 * lift];
      if (t < T.snap) Vi.thread(a0, [lerp(a0[0], ob[0], E.out3(seg(t, T.eye + 0.1, T.eye + 0.4))), lerp(a0[1], ob[1], E.out3(seg(t, T.eye + 0.1, T.eye + 0.4)))], 0, 2.6, 4);
      else { const w = seg(t, T.snap, T.hook), end = t < T.hook ? [lerp(ob[0], bb[0], E.io2(w)), lerp(ob[1], bb[1], E.io2(w)) - 420 * S(w * Math.PI)] : bb; Vi.thread(a0, end, t < T.hook ? 40 * (1 - w) : 0, 2.6, 4); }
      if (t > T.snap - 0.02 && t < T.snap + 0.3) { const q = (t - T.snap + 0.02) / 0.32; Vi.slash(ob[0] + 20, ob[1] - 60, -0.6, 90, q); c.save(); c.globalAlpha *= 1 - q; begin(8961); CN.spark(ob[0], ob[1] - 30, 40 * (1 - q) + 12, YELLOW, q * 3); c.restore(); }
      if (t > T.hook - 0.02 && t < T.hook + 0.3) { const q = (t - T.hook + 0.02) / 0.32; c.save(); c.globalAlpha *= 1 - q; begin(8962); CN.spark(bb[0], bb[1], 40 * (1 - q) + 12, YELLOW, q * 3); c.restore(); }
      glow(EYE_P[0], EYE_P[1], 200, '#e8472f', 0.4 * eyeK);
      const lookAt = t < T.snap ? ob : t < T.hook ? [lerp(ob[0], bb[0], seg(t, T.snap, T.hook)), GY] : bb;
      Vi.eyeProp(EYE_P[0], EYE_P[1], { k: eyeK * 2.1, open: clamp(ss(T.eye, T.eye + 0.3, t), 0, 1), mad: t > T.snap && t < T.hook + 0.4 ? 1.3 : 0.5, spin: t * (0.5 + (t > T.snap ? 1.5 : 0)), lx: clamp((lookAt[0] - EYE_P[0]) / 400, -0.8, 0.8), ly: 0.7 });
    }
    c.restore();
    G.ctx = c; CN.finish(c, { vignette: 0.3 });
    CN.flash(c, '#15131a', 1 - ss(0, 0.35, t));
    CN.flash(c, '#15131a', ss(T.black - 0.4, T.black - 0.02, t));
  }
  // l'aube : les quatre dans le couloir se regardent de travers ; la 145 est refermée, un bout de contrat brûlé cloué dessus ; un œil rouge au trou de la serrure
  function dawn(c, t) {
    const T = TP; flat(c); corridor(t, true);
    ROOMS.forEach(r => door(r.x, RW, RH, r.n));
    door(D145.x, D145.w, D145.h, '145', {});
    // le bout de contrat brûlé, cloué sur la porte
    { const x = D145.x - 6, y = FLOOR - D145.h * 0.44; begin(8980); shape([[x - 62, y - 50], [x - 8, y - 58], [x + 30, y - 46], [x + 64, y - 52], [x + 58, y + 6], [x + 38, y + 26], [x + 10, y + 16], [x - 18, y + 30], [x - 52, y + 18]], '#f4ead2', 3.5);
      begin(8981); line([[x - 52, y + 18], [x - 18, y + 30], [x + 10, y + 16], [x + 38, y + 26], [x + 58, y + 6]], 5, '#5a3a2e', 0.6);
      begin(8982); line([[x - 40, y - 10], [x + 40, y - 10]], 2.2, INK, 0.3); K.pen([[x - 36, y - 20], [x - 20, y - 30], [x - 6, y - 16], [x + 10, y - 28], [x + 28, y - 18]], 1, RED, 4.5, 8983);
      begin(8984); blob(x, y - 44, 6, 6, '#8a8a8a', 2.5); }
    // le trou de la serrure : un œil rouge dedans, qui cligne
    { const kx = D145.x + D145.w / 2 - D145.w * 0.86, ky = FLOOR - D145.h * 0.48 + 26; begin(8990); blob(kx, ky, 11, 11, '#140f17', 0); shape([[kx - 5, ky + 4], [kx + 5, ky + 4], [kx + 8, ky + 22], [kx - 8, ky + 22]], '#140f17', 0);
      const wink = hump(t, T.wink, T.wink + 0.08, T.wink + 0.16, T.wink + 0.26), op = ss(T.dawn + 0.4, T.dawn + 0.7, t) * (1 - wink);
      if (op > 0.05) { glow(kx, ky, 40, '#e8472f', 0.6 * op); K.eyes(kx - 6.5 * 1.4 + 6.5 * 1.4, ky, 5.5, { red: true, shut: 1 - op }); } }
    // les quatre héros : chacun regarde les autres de travers
    heroRow(t, (n, i) => { const d = S((t - T.dawn) * 4.2 + i * 1.9) > 0 ? 1 : -1; return { pose: Object.assign({}, M.pose(n, 'idle', t), { look: [0.9 * d, 0], lean: -0.05 * d }) }; });
    // le « ? » rouge au-dessus d'eux
    K.num('?', 480, 380, 190, { fill: '#d8392b', k: pop(t, T.ask, 0.35) });
    K.gutter(c, 0.7);
    G.ctx = c; CN.finish(c);
    CN.flash(c, '#15131a', 1 - ss(T.black, T.dawn + 0.15, t));
    CN.flash(c, '#15131a', ss(T.end - 0.45, T.end - 0.02, t));
  }

  window.FILMS = window.FILMS || {};
  window.FILMS.pacte_signe = { dur: TS.end, fps: 24, draw(c, t, opt) { I.setParty(opt || {}); const n = HEROES.indexOf(opt && opt.poss) >= 0 ? opt.poss : HEROES[2]; G.ctx = c; filmSigne(c, Math.min(t, TS.end), n); } };
  window.FILMS.pacte = { dur: TP.end, fps: 24, draw(c, t, opt) { I.setParty(opt || {}); G.ctx = c; filmPacte(c, Math.min(t, TP.end)); } };
})();
