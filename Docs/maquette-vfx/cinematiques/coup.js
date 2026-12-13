// Film « Coup d'État » (demande de Loïc du 13 déc. 2026, 23 h 16 : « il faudra une animation qui annonce qu'il y a un nouveau chef si
// quelqu'un paye Napoléon »). Toute la table le voit en revenant sur la carte, avant l'avis « Coup d'État » : l'achat est public, on
// montre donc l'acheteur. Une version par héros (opt.buyer : rat, crapaud, hibou, serpent, poisson, chien, ou les clés anglaises du lot).
// Sans un mot, dans la chambre de la Suite (suite.js) et avec les cartes du jeu (cards.js), comme l'écran de la Suite :
//   la carte de l'acheteur entre en gigotant, paie (une pluie d'or sur la pile, « 250 »), le tampon « VENDU » claque sur l'affiche,
//   Napoléon joue son geste (la couronne rayonne, les bulletins volent), la couronne quitte l'affiche et vient se poser sur la carte
//   de l'acheteur : éclat, fanfare, pluie de bulletins ; l'acheteur bondit. Un parachute doré (une bourse « 50 ») descend pour le Chef
//   déchu, sans dire qui c'est.
//   node rendu.js temps coup_d_etat "0.5,1.4,2.1,2.9,3.4,4.2,5.0,6.0" 4 480 '{"buyer":"rat"}'
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, E = CN.E;
  const INK = C.INK, RED = C.RED, CREAM = C.CREAM, YELLOW = C.YELLOW;
  const { clamp, lerp, seg, begin, shape, blob, line, at, rgba } = CN;
  const S = Math.sin, Co = Math.cos;
  const GOLD = '#e0ac35', GOLD2 = '#b9852a';
  const KEY = { snake: 'serpent', toad: 'crapaud', rat: 'rat', owl: 'hibou', fish: 'poisson', dog: 'chien' };
  // repères (s)
  const T = { walk: 0.3, stop: 0.95, pay: 1.05, paid: 1.85, stamp: 2.0, napo: 2.15, lift: 2.6, land: 3.35, hop: 3.4, act: 3.6, para: 3.9, end: 6.6 };
  const NAPO = { cx: 520, ground: 935, w: 360 };
  const BUY = { cx: 945, ground: 935, w: 300 };     // entre Napoléon et le chevalet, devant l'urne
  const CROWN0 = [1300, 438, 1.7];                 // la couronne peinte sur l'affiche (aVendre : mx, by0 + 200, 1.7)
  const STACK = [1236, 554];                       // la pile de pièces de l'affiche

  const ss = (a, b, t) => { const x = clamp((t - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); };
  const pop = (t, a, d) => { if (t < a) return 0; const x = (t - a) / d; return x >= 1 ? 1 : 1 + 0.25 * S(x * Math.PI) * (1 - x) + (E.out3(x) - 1); };

  // une carte du jeu, debout sur son pied (cx, ground), largeur w ; tl >= 0 : elle joue son geste (temps du geste)
  const scratch = {};
  function cardAt(name, cx, ground, w, t, o) {
    o = o || {};
    const c = G.ctx, s = w / 512, h = 800 * s;
    let cv;
    if (o.tl !== undefined && o.tl >= 0) {
      const k = name + '|' + w; cv = scratch[k] || (scratch[k] = CN.canvas(512 * s, 800 * s));
      const x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); x.clearRect(0, 0, cv.width, cv.height); x.scale(s, s);
      window.drawCard(name, x, 'attack', t, o.tl, Math.floor(t * 3) % 3);
    } else cv = CN.card(name, t, s);
    // l'ombre au sol
    c.save(); c.globalAlpha = 0.35 * (o.alpha === undefined ? 1 : o.alpha); c.filter = 'blur(10px)'; c.fillStyle = '#120c10';
    c.beginPath(); c.ellipse(cx, ground + 6, w * 0.52, 16, 0, 0, Math.PI * 2); c.fill(); c.restore();
    c.save(); if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    // elle pivote sur un de ses coins du bas (la marche « qui gigote »), et bondit en s'étirant
    const rot = o.rot || 0, sq = o.squash || 0;
    const px = rot > 0 ? cx + w / 2 : cx - w / 2;
    c.translate(px, ground); c.rotate(rot); c.translate(-px, -ground);
    c.translate(cx, ground); c.scale(1 - sq * 0.5, 1 + sq); c.translate(-cx, -ground);
    c.translate(0, -(o.lift || 0));
    c.drawImage(cv, cx - w / 2, ground - h, w, h);
    c.restore();
    return { top: ground - h - (o.lift || 0), h };
  }

  function coin(x, y, r, sp, sd) { const k = Co(sp || 0), w = Math.max(2, r * Math.abs(k)); begin(9100 + (sd || 0)); blob(x, y, w, r, k > 0 ? GOLD : '#c38d24', 3); if (Math.abs(k) > 0.45) { begin(9130 + (sd || 0)); blob(x, y, w * 0.58, r * 0.58, null, 1.8); } }
  function glow(x, y, r, col, a) { if (a <= 0.01) return; const c = G.ctx, g = c.createRadialGradient(x, y, r * 0.08, x, y, r); g.addColorStop(0, rgba(col, a)); g.addColorStop(1, rgba(col, 0)); c.save(); c.globalCompositeOperation = 'lighter'; c.fillStyle = g; c.fillRect(x - r, y - r, r * 2, r * 2); c.restore(); }
  // des rayons dorés autour d'un point (l'éclat du sacre)
  function burst(x, y, k, t) {
    if (k <= 0.01) return; const c = G.ctx; c.save(); c.globalAlpha *= k;
    for (let i = 0; i < 14; i++) { const a = i / 14 * Math.PI * 2 + t * 0.6, r0 = 70, r1 = 150 + 50 * ((i % 2) ? 1 : 0.6); begin(9200 + i); line([[x + Co(a) * r0, y + S(a) * r0], [x + Co(a) * r1, y + S(a) * r1]], 7, i % 2 ? GOLD : CREAM, 0.3); }
    c.restore();
  }
  // un bulletin de vote qui tombe en tournoyant (crème, une croix rouge ou une case vide)
  function ballot(x, y, rot, i) {
    at(x, y, rot, 1, () => { begin(9300 + (i % 20)); shape([[-22, -15], [22, -15], [22, 15], [-22, 15]], CREAM, 2.6);
      if (i % 3) { begin(9330 + (i % 20)); line([[-8, -7], [8, 7]], 3.2, RED, 0.2); line([[8, -7], [-8, 7]], 3.2, RED, 0.2); }
      else { begin(9360 + (i % 20)); shape([[-7, -7], [7, -7], [7, 7], [-7, 7]], null, 2); } });
  }
  function ballotRain(t, t0, n) {
    if (t < t0) return;
    for (let i = 0; i < n; i++) {
      const h1 = CN.hash(i, 3, 41), h2 = CN.hash(i, 5, 41), h3 = CN.hash(i, 7, 41);
      const start = t0 + h1 * 1.6, u = t - start; if (u < 0) continue;
      const y = -60 + u * (260 + 140 * h2), x = 980 + (h3 - 0.5) * 1900 + 60 * S(u * 2.6 + i);
      if (y > 1150) continue;
      ballot(x, y, S(u * 3 + i) * 0.9 + i, i);
    }
  }
  // le parachute doré : une voile d'or, quatre suspentes, une bourse marquée 50
  function parachute(x, y, sway) {
    const c = G.ctx; c.save(); c.translate(x, y); c.rotate(sway);
    begin(9400); shape([[-92, -10], [-80, -62], [-40, -96], [0, -106], [40, -96], [80, -62], [92, -10], [60, -20], [30, -8], [0, -18], [-30, -8], [-60, -20]], GOLD, 4.5);
    begin(9401); line([[-40, -96], [-30, -8]], 2.4, GOLD2, 0.3); line([[40, -96], [30, -8]], 2.4, GOLD2, 0.3); line([[0, -106], [0, -18]], 2.4, GOLD2, 0.3);
    [[-92, -10], [-30, -8], [30, -8], [92, -10]].forEach((q, i) => { begin(9405 + i); line([q, [i < 2 ? -10 : 10, 86]], 2, INK, 0.2); });
    begin(9410); shape([[-30, 120], [-36, 92], [-16, 76], [16, 76], [36, 92], [30, 120]], '#b98250', 4);
    begin(9411); shape([[-14, 76], [14, 76], [18, 64], [-18, 64]], '#b98250', 3.4); line([[-16, 74], [16, 74]], 3.5, RED, 0.3);
    c.font = 'bold 30px "MelTitre", "DejaVu Serif", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = '#2c2a33'; c.fillText('50', 0, 100);
    c.restore();
  }

  // la bande « VENDU » de l'affiche (comme aVendre(true)), posée après le pan de papier qui cache la couronne partie
  function soldBand(c, P) {
    c.save(); c.translate(1300, 482); c.rotate(-0.2); begin(8250); shape([[-250, -42], [250, -42], [250, 42], [-250, 42]], '#a3301e', 5); c.restore();
    c.save(); c.translate(1300, 482); c.rotate(-0.2); P.text(c, 'VENDU', 0, 2, 64, CREAM, '"MelTitre", "DejaVu Serif", serif'); c.restore();
  }

  // la caméra : toute la chambre, puis on s'approche du sacre, puis on recule un peu
  const CAM = [[0, 960, 540, 1], [2.35, 960, 540, 1], [3.25, 900, 590, 1.3], [5.3, 900, 590, 1.3], [6.1, 960, 545, 1.06]];
  function camAt(t) {
    if (t <= CAM[0][0]) return CAM[0].slice(1);
    for (let i = 1; i < CAM.length; i++) if (t < CAM[i][0]) { const a = CAM[i - 1], b = CAM[i], e = E.io2((t - a[0]) / (b[0] - a[0])); return [lerp(a[1], b[1], e), lerp(a[2], b[2], e), lerp(a[3], b[3], e)]; }
    return CAM[CAM.length - 1].slice(1);
  }

  function film(c, t, buyer) {
    const P = window.PIECES.suite, sh = CN.shake(t - T.stamp, 9, 0.3), sh2 = CN.shake(t - T.land, 7, 0.35);
    const cam = camAt(t);
    c.save(); c.translate(sh[0] + sh2[0], sh[1] + sh2[1]); c.translate(960, 540); c.scale(cam[2], cam[2]); c.translate(-cam[0], -cam[1]);
    CN.paper(c, CREAM); P.room();
    // le lustre se balance à peine (comme à l'écran)
    c.save(); c.translate(P.LUSTRE[0] + 150, P.LUSTRE[1]); c.rotate(0.05 * S(t * 1.7)); c.translate(-150, 0); P.lustre(); c.restore();
    // l'affiche : « VENDU » claque dessus ; la couronne peinte s'en va quand la vraie s'envole
    const sold = t >= T.stamp;
    if (t < T.lift) P.aVendre(sold);
    else {
      // l'affiche sans sa couronne : on la redessine, puis on cache la couronne d'un pan de papier
      P.aVendre(false);
      c.save(); const g = c.createRadialGradient(1300, 442, 20, 1300, 442, 120); g.addColorStop(0, '#f2e8d2'); g.addColorStop(1, '#ecdfc3'); c.fillStyle = g;
      c.fillRect(1206, 370, 188, 118); c.restore();
      begin(9500); line([[1240, 470], [1360, 470]], 2, 'rgba(163,48,30,0.35)', 0.4);
      soldBand(c, P);
    }
    // le tampon « VENDU » qui tombe du haut, grossi, puis s'écrase
    if (t > T.stamp - 0.18 && t < T.stamp + 0.35) {
      const k = seg(t, T.stamp - 0.18, T.stamp), a = 1 - seg(t, T.stamp, T.stamp + 0.35);
      c.save(); c.globalAlpha *= a; c.translate(1300, 482 - 260 * (1 - E.in2(k))); c.rotate(-0.2); const sc = 1 + 0.8 * (1 - k); c.scale(sc, sc);
      begin(9510); shape([[-250, -42], [250, -42], [250, 42], [-250, 42]], null, 6, true, '#a3301e'); c.restore();
      if (t > T.stamp) glow(1300, 470, 260, '#f6d36a', 0.4 * a);
    }
    // ---- Napoléon : debout à gauche ; il joue son geste quand la couronne part
    const nTl = t >= T.napo ? (t - T.napo) * 1.15 : -1;
    cardAt('napoleon', NAPO.cx, NAPO.ground, NAPO.w, t, { tl: nTl >= 0 && nTl < 3.7 ? nTl : undefined });
    // ---- l'acheteur : il entre par la droite en gigotant sur ses coins, paie, est couronné, bondit
    // l'acheteur monte du bas de la page, comme une carte qu'on pose, et se cale en gigotant
    const walk = seg(t, T.walk, T.stop), bx = BUY.cx, rise = -720 * (1 - E.out3(walk));
    const rot = walk > 0.5 && walk < 1 ? 0.06 * S((walk - 0.5) * Math.PI * 6) * (1 - walk) * 2 : 0;
    const hopK = t > T.hop ? Math.max(0, S(clamp((t - T.hop) / 0.32, 0, 1) * Math.PI)) * (t < T.hop + 0.32 ? 1 : 0) + (t > T.hop + 0.5 && t < T.hop + 0.8 ? 0.5 * S((t - T.hop - 0.5) / 0.3 * Math.PI) : 0) : 0;
    const bTl = t >= T.act ? (t - T.act) * 1.1 : -1;
    const bc = cardAt(buyer, bx, BUY.ground, BUY.w, t, { rot, lift: 46 * hopK + rise, squash: t > T.land && t < T.land + 0.12 ? -0.06 : 0.04 * hopK, tl: bTl >= 0 && bTl < 3.7 ? bTl : undefined });
    // ---- la paie : une pluie d'or de l'acheteur vers la pile de l'affiche, et le compte qui monte jusqu'à 250
    if (t > T.pay && t < T.paid + 0.4) {
      const n = 14;
      for (let i = 0; i < n; i++) {
        const st = T.pay + i * (T.paid - T.pay) / n, u = seg(t, st, st + 0.42); if (u <= 0 || u >= 1) continue;
        const a = [bx - 40, bc.top + 120], b = [STACK[0] + (i % 3 - 1) * 10, STACK[1] - 10];
        const x = lerp(a[0], b[0], u), y = lerp(a[1], b[1], u) - 220 * S(u * Math.PI);
        coin(x, y, 17, u * 14 + i, i);
      }
      const got = Math.round(250 * seg(t, T.pay + 0.3, T.paid + 0.1) / 10) * 10, k = pop(t, T.pay + 0.3, 0.2) * (1 - ss(T.paid + 0.15, T.paid + 0.4, t));
      if (k > 0.01) { c.save(); c.globalAlpha *= clamp(k, 0, 1); P.text(c, String(got), STACK[0] + 120, STACK[1] - 6, 70 * (0.9 + 0.1 * k), YELLOW, '"MelTitre", "DejaVu Serif", serif', 9); c.restore(); }
    }
    // ---- la couronne vole de l'affiche à la tête de l'acheteur, en tournant
    if (t >= T.lift) {
      const u = seg(t, T.lift, T.land), e = E.io2(u);
      const top = [bx, bc.top - 26];
      const x = lerp(CROWN0[0], top[0], e), y = lerp(CROWN0[1], top[1], e) - 300 * S(u * Math.PI);
      const k = lerp(CROWN0[2], 1.35, e) * (t > T.land ? 1 + 0.18 * Math.max(0, 1 - (t - T.land) / 0.25) : 1);
      const spin = t < T.land ? (1 - e) * Math.PI * 2 * 1.5 : -0.12 + 0.04 * S((t - T.land) * 6) * Math.exp(-(t - T.land) * 2);
      glow(x, y, 160, '#f6d36a', t < T.land ? 0.3 : 0.5 * Math.exp(-(t - T.land) * 1.5) + 0.15);
      // pendant le vol : une traînée d'étincelles
      if (t < T.land) for (let i = 1; i <= 5; i++) { const uu = Math.max(0, u - i * 0.04), ee = E.io2(uu); const xx = lerp(CROWN0[0], top[0], ee), yy = lerp(CROWN0[1], top[1], ee) - 300 * S(uu * Math.PI); begin(9600 + i); blob(xx, yy, 6 - i * 0.8, 6 - i * 0.8, i % 2 ? GOLD : CREAM, 1.6); }
      P.crown(x, y + (t > T.land ? -46 * hopK : 0), k);
      if (t > T.land) at(0, 0, 0, 1, () => {});
      void spin;
    }
    // l'éclat du sacre
    if (t > T.land) { const k = Math.exp(-(t - T.land) * 2.2); burst(bx, bc.top - 26 - 46 * hopK, k, t); }
    // ---- le parachute doré du Chef déchu : il descend, se balance, sort par le bas
    if (t > T.para) { const u = t - T.para, y = -160 + u * 330, x = 1420 + 70 * S(u * 1.9); if (y < 1250) parachute(x, y, 0.16 * S(u * 1.9 + 0.6)); }
    // ---- la pluie de bulletins
    ballotRain(t, T.land - 0.05, 46);
    c.restore();
    CN.finish(c, { vignette: 0.28 });
    CN.flash(c, '#15131a', 1 - ss(0, 0.35, t));
    CN.flash(c, '#15131a', ss(T.end - 0.45, T.end - 0.02, t));
    CN.flash(c, '#fff4d0', 0.35 * Math.max(0, 1 - Math.abs(t - T.land) / 0.12));
  }

  window.FILMS = window.FILMS || {};
  window.FILMS.coup_d_etat = { dur: T.end, fps: 24, draw(c, t, opt) {
    const b = (opt && (KEY[opt.buyer] || opt.buyer)) || 'rat';
    G.ctx = c; film(c, Math.min(t, T.end), window.cardNames.indexOf(b) >= 0 ? b : 'rat');
  } };
  window.COUP_T = T;
})();
