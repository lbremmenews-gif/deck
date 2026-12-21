// Interface du combat dessinée dans le même trait que les cartes (tarot minimaliste).
// Sert à deux choses : composer la maquette de l'écran de combat, et exporter le kit d'images pour Unity.
(function () {
  const K = window.inkKit, { INK, CREAM, RED, GREEN, BLUE, YELLOW, FLESH } = K;
  const SERIF = 'Georgia, "DejaVu Serif", serif';
  const TEAL = '#3f8f9a', SIENNA = '#a5683a';
  const CLASS = { rat: RED, crapaud: GREEN, hibou: YELLOW, serpent: BLUE, poisson: TEAL, chien: SIENNA, neutre: '#d8cdb0', malediction: '#45424d', atout: '#45424d' };

  function at(ctx, x, y, k, fn) { ctx.save(); ctx.translate(x, y); ctx.scale(k, k); fn(); ctx.restore(); }
  function text(ctx, str, x, y, size, opt) {
    opt = opt || {}; ctx.save();
    ctx.fillStyle = opt.color || INK; ctx.textAlign = opt.align || 'center'; ctx.textBaseline = 'middle';
    let s = size; ctx.font = (opt.plain ? '' : 'bold ') + s + 'px ' + SERIF; try { ctx.letterSpacing = (opt.spacing || 0) + 'px'; } catch (e) {}
    if (opt.max) while (ctx.measureText(str).width > opt.max && s > 8) { s -= 1; ctx.font = (opt.plain ? '' : 'bold ') + s + 'px ' + SERIF; }
    ctx.fillText(str, x, y); ctx.restore();
  }
  function wrap(ctx, str, x, y, size, maxW, lh) {
    ctx.save(); ctx.font = size + 'px ' + SERIF; ctx.fillStyle = INK; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    const words = str.split(' '); const lines = []; let cur = '';
    words.forEach(w => { const t = cur ? cur + ' ' + w : w; if (ctx.measureText(t).width > maxW && cur) { lines.push(cur); cur = w; } else cur = t; }); if (cur) lines.push(cur);
    lines.forEach((l, i) => ctx.fillText(l, x, y + (i - (lines.length - 1) / 2) * lh)); ctx.restore();
  }

  // ---------- pictogrammes (dessinés dans une boîte de ±50) ----------
  const G = {
    epee: (c, r) => { c.rotate(0.6); K.shape(c, r, [[-7, -40], [0, -54], [7, -40], [8, 12], [-8, 12]], CREAM, 5); K.line(c, r, [[0, -40], [0, 8]], 2, INK, 1); K.shape(c, r, [[-26, 12], [26, 12], [26, 21], [-26, 21]], YELLOW, 5); K.shape(c, r, [[-5, 21], [5, 21], [5, 42], [-5, 42]], RED, 4); K.blob(c, r, 0, 47, 7, 7, YELLOW, 4); },
    bouclier: (c, r) => { K.shape(c, r, [[-36, -38], [36, -38], [36, 4], [0, 46], [-36, 4]], BLUE, 6); K.shape(c, r, [[-36, -38], [0, -38], [0, 46], [-36, 4]], CREAM, 4); K.blob(c, r, 0, -6, 10, 10, YELLOW, 4); },
    oeil: (c, r) => { K.almond(c, r, 0, 0, 44, 26, RED, 0, 1); },
    goutte: (c, r) => { K.shape(c, r, [[0, -46], [24, 2], [20, 30], [0, 42], [-20, 30], [-24, 2]], GREEN, 6); K.line(c, r, [[-10, 8], [-8, 24]], 3, CREAM, 1); },
    flamme: (c, r) => { K.shape(c, r, [[2, -48], [22, -10], [32, 18], [16, 44], [-16, 44], [-32, 18], [-14, -4], [-6, -24]], RED, 6); K.shape(c, r, [[0, -8], [12, 14], [10, 32], [-10, 32], [-14, 16]], YELLOW, 4); },
    crane: (c, r) => { K.shape(c, r, [[-20, 12], [20, 12], [16, 40], [-16, 40]], CREAM, 5); K.blob(c, r, 0, -10, 34, 30, CREAM, 6); K.blob(c, r, -13, -8, 9, 10, INK, 0); K.blob(c, r, 13, -8, 9, 10, INK, 0); K.shape(c, r, [[-4, 8], [0, 0], [4, 8]], INK, 1); for (let i = -1; i <= 1; i++) K.line(c, r, [[i * 9, 22], [i * 9, 38]], 2.5, INK, 0); },
    coeur: (c, r) => { K.shape(c, r, [[0, 42], [-40, 2], [-36, -26], [-16, -36], [0, -18], [16, -36], [36, -26], [40, 2]], RED, 6); K.line(c, r, [[-24, -14], [-18, -22]], 3, CREAM, 1); },
    eclair: (c, r) => { K.shape(c, r, [[10, -48], [-24, 4], [-2, 4], [-12, 48], [26, -10], [4, -10]], YELLOW, 6); },
    main: (c, r) => { K.grp(c, 0, 30, -0.35, 0, 0, 1, 1, () => K.shape(c, r, [[-18, -34], [18, -34], [18, 30], [-18, 30]], CREAM, 5)); K.grp(c, 0, 30, 0.0, 4, -4, 1, 1, () => K.shape(c, r, [[-18, -34], [18, -34], [18, 30], [-18, 30]], CREAM, 5)); K.grp(c, 0, 30, 0.35, 8, 0, 1, 1, () => { K.shape(c, r, [[-18, -34], [18, -34], [18, 30], [-18, 30]], CREAM, 5); K.blob(c, r, 0, -4, 8, 8, RED, 3); }); },
    couronne: (c, r) => { K.shape(c, r, [[-36, 28], [-42, -26], [-18, -4], [0, -40], [18, -4], [42, -26], [36, 28]], YELLOW, 6); K.blob(c, r, 0, 10, 7, 7, RED, 3); K.blob(c, r, -20, 12, 5, 5, BLUE, 3); K.blob(c, r, 20, 12, 5, 5, BLUE, 3); },
    etoile: (c, r) => { const p = []; for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2 - Math.PI / 2, l = i % 2 ? 16 : (i % 4 ? 30 : 46); p.push([Math.cos(a) * l, Math.sin(a) * l]); } K.shape(c, r, p, YELLOW, 5); },
    fleche: (c, r) => { K.shape(c, r, [[0, -44], [30, -6], [12, -6], [12, 42], [-12, 42], [-12, -6], [-30, -6]], GREEN, 6); },
    inconnu: (c, r) => { K.blob(c, r, 0, 0, 40, 40, CREAM, 6); text(c, '?', 0, 4, 56); },
    croc: (c, r) => { for (let i = -1; i <= 1; i++) { K.shape(c, r, [[i * 26 - 10, -40], [i * 26 + 8, -40], [i * 26 + 2, 44]], CREAM, 5); } K.line(c, r, [[-44, -40], [44, -40]], 6, RED, 1.5); },
  };
  function glyph(ctx, name, x, y, k, seed) { at(ctx, x, y, k, () => (G[name] || G.etoile)(ctx, K.rnd(seed || 7))); }

  // ---------- carte à jouer (dessinée en 384 x 600) ----------
  // Le cadre d'une carte. Chaque classe a le sien, reconnaissable même quand on ne voit que le haut de la carte dans la main :
  // un liseré de sa couleur tout autour, une pastille de coût à sa forme, un panneau découpé à sa façon, un motif, un sceau.
  //   rat      rouge   · pièce ronde   · collerette de bouffon à grelots · losanges d'arlequin
  //   crapaud  vert    · écu           · créneaux                         · rivets et verrues
  //   hibou    ocre    · auréole       · arche de vitrail                 · plumes
  //   serpent  bleu    · losange       · bord en écailles                 · écailles
  // Les zones utiles ne bougent pas : coût (48, 46), titre (222, 46), image (192, 190), type (112..272, 288..324), texte (26..358, 336..572).
  function cardFrame(ctx, cls, seed) {
    const r = K.rnd(seed || 3), col = CLASS[cls] || CLASS.neutre, own = cls === 'rat' || cls === 'crapaud' || cls === 'hibou' || cls === 'serpent' || cls === 'poisson' || cls === 'chien';
    K.shape(ctx, r, [[6, 6], [378, 6], [378, 594], [6, 594]], own ? col : CREAM, 9);
    if (own) K.shape(ctx, r, [[19, 19], [365, 19], [365, 581], [19, 581]], CREAM, 3);
    // un Atout n'est à personne : ses quatre bords portent les couleurs des quatre bêtes
    if (cls === 'atout') {
      K.shape(ctx, r, [[6, 6], [378, 6], [361, 23], [23, 23]], RED, 3); K.shape(ctx, r, [[378, 6], [378, 594], [361, 577], [361, 23]], GREEN, 3);
      K.shape(ctx, r, [[378, 594], [6, 594], [23, 577], [361, 577]], YELLOW, 3); K.shape(ctx, r, [[6, 594], [6, 6], [23, 23], [23, 577]], BLUE, 3);
      K.shape(ctx, r, [[6, 6], [378, 6], [378, 594], [6, 594]], null, 9);
    }
    const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let k = 0; k <= n; k++) { const a = a0 + (a1 - a0) * k / n; pts.push([cx + rx * Math.cos(a), cy + ry * Math.sin(a)]); } return pts; };
    if (cls === 'rat') {
      // la collerette : le bas du panneau pend en pointes, un grelot au bout de chacune
      const pts = [[30, 80], [354, 80], [354, 300]]; const tips = [[320, 326], [286, 300], [98, 300], [64, 326], [30, 300]];
      pts.push([337, 326], [320, 300], [303, 326], [286, 300], [98, 300], [81, 326], [64, 300], [47, 326], [30, 300]);
      K.shape(ctx, r, pts, col, 5);
      [[337, 328], [303, 328], [81, 328], [47, 328]].forEach(t => K.blob(ctx, r, t[0], t[1], 6, 6, YELLOW, 2.5));
      // losanges d'arlequin, sur les côtés seulement : le milieu reste libre pour l'image
      [[56, 0], [328, 0]].forEach(c => { for (let j = 0; j < 4; j++) K.shape(ctx, r, [[c[0], 96 + j * 50], [c[0] + 16, 121 + j * 50], [c[0], 146 + j * 50], [c[0] - 16, 121 + j * 50]], j % 2 ? CREAM : null, 2.5); });
    } else if (cls === 'crapaud') {
      // des créneaux en haut, des rivets aux coins
      const pts = [[30, 96]]; for (let i = 0; i < 9; i++) { const x0 = 30 + i * 36, up = i % 2 === 0; pts.push([x0, up ? 80 : 96], [x0 + 36, up ? 80 : 96]); if (i < 8) pts.push([x0 + 36, up ? 96 : 80]); }
      pts.push([354, 304], [30, 304]); K.shape(ctx, r, pts, col, 5);
      [[48, 120], [336, 120], [48, 282], [336, 282]].forEach(t => { K.blob(ctx, r, t[0], t[1], 8, 8, CREAM, 3); K.blob(ctx, r, t[0], t[1], 2.5, 2.5, INK, 0); });
      [[58, 170, 9], [44, 200, 6], [62, 228, 7], [326, 166, 7], [340, 198, 9], [322, 232, 6]].forEach(w => K.blob(ctx, r, w[0], w[1], w[2], w[2], null, 2.5));
      K.hatch(ctx, r, 96, 292, 290, 292, 12, 10, -1.2);
    } else if (cls === 'hibou') {
      // une arche de vitrail : la carte est une fenêtre d'église
      const pts = [[30, 304], [30, 150]].concat(arc(192, 150, 162, 72, Math.PI, Math.PI * 2, 14)).concat([[354, 150], [354, 304]]);
      K.shape(ctx, r, pts, col, 5);
      K.shape(ctx, r, [[46, 300], [46, 154]].concat(arc(192, 154, 146, 60, Math.PI, Math.PI * 2, 14)).concat([[338, 154], [338, 300]]), null, 2.5, false);
      // dans les écoinçons : une étoile de chaque côté
      [[44, 96], [340, 96]].forEach(t => { K.line(ctx, r, [[t[0] - 9, t[1]], [t[0] + 9, t[1]]], 2.5, INK, 0.3); K.line(ctx, r, [[t[0], t[1] - 9], [t[0], t[1] + 9]], 2.5, INK, 0.3); });
      // un rang de plumes en bas
      for (let i = 0; i < 4; i++) { [62 + i * 18, 322 - i * 18].forEach(x => K.line(ctx, r, arc(x, 286, 9, 9, 0, Math.PI, 6), 2.2, INK, 0.2)); }
    } else if (cls === 'serpent') {
      // le haut et le bas du panneau en écailles
      let pts = [[30, 300], [30, 94]]; for (let i = 0; i < 9; i++) pts = pts.concat(arc(48 + i * 36, 94, 18, 16, Math.PI, Math.PI * 2, 5));
      pts.push([354, 300]); for (let i = 8; i >= 0; i--) { if (i >= 2 && i <= 6) { if (i === 6) pts.push([282, 300], [102, 300]); continue; } pts = pts.concat(arc(48 + i * 36, 300, 18, 16, 0, Math.PI, 5)); }
      K.shape(ctx, r, pts, col, 5);
      for (let j = 0; j < 2; j++) for (let i = 0; i < (j ? 8 : 9); i++) { const x = (j ? 66 : 48) + i * 36; if (x > 96 && x < 288 && j === 1) continue; K.line(ctx, r, arc(x, 112 + j * 20, 15, 12, Math.PI, Math.PI * 2, 5), 2, INK, 0.2); }
    } else if (cls === 'poisson') {
      // le haut du panneau en vagues, des bulles qui montent sur les côtés
      let pts = [[30, 304], [30, 96]]; for (let i = 0; i < 9; i++) pts = pts.concat(arc(48 + i * 36, 96, 18, i % 2 ? 6 : 14, Math.PI, Math.PI * 2, 5));
      pts.push([354, 304]); K.shape(ctx, r, pts, col, 5);
      [[48, 270, 8], [58, 236, 5], [44, 204, 7], [336, 268, 7], [326, 232, 9], [340, 196, 5]].forEach(w => { K.blob(ctx, r, w[0], w[1], w[2], w[2], CREAM, 2.2); });
      K.line(ctx, r, [[100, 296], [130, 292], [160, 296]], 2.2, INK, 0.3); K.line(ctx, r, [[224, 296], [254, 292], [284, 296]], 2.2, INK, 0.3);
    } else if (cls === 'chien') {
      // un collier : le bas du panneau porte des pointes, un os de chaque côté
      K.shape(ctx, r, [[30, 80], [354, 80], [354, 304], [30, 304]], col, 5);
      [[44, 0], [78, 0], [282, 0], [316, 0]].forEach(f => K.shape(ctx, r, [[f[0], 304], [f[0] + 24, 304], [f[0] + 12, 328]], YELLOW, 3));
      [[52, 110, 0.6], [332, 110, -0.6], [52, 270, -0.6], [332, 270, 0.6]].forEach(t => { ctx.save(); ctx.translate(t[0], t[1]); ctx.rotate(t[2]); K.shape(ctx, r, [[-10, -3], [10, -3], [10, 3], [-10, 3]], CREAM, 2.2); [[-11, -4], [-11, 4], [11, -4], [11, 4]].forEach(q => K.blob(ctx, r, q[0], q[1], 4, 4, CREAM, 2.2)); ctx.restore(); });
    } else if (cls === 'atout') {
      // un panneau sombre, et de chaque côté de l'étiquette deux fanions : rouge et vert, jaune et bleu
      K.shape(ctx, r, [[30, 78], [354, 78], [354, 306], [30, 306]], col, 5);
      [[44, RED], [78, GREEN], [282, YELLOW], [316, BLUE]].forEach(f => K.shape(ctx, r, [[f[0], 306], [f[0] + 24, 306], [f[0] + 12, 328]], f[1], 3));
    } else {
      K.shape(ctx, r, [[26, 78], [358, 78], [358, 306], [26, 306]], col, 5);
      K.hatch(ctx, r, 40, 290, 344, 290, 22, 12, -1.2);
    }
    // le texte, l'étiquette du type
    K.shape(ctx, r, [[26, 336], [358, 336], [358, 572], [26, 572]], null, 3);
    K.shape(ctx, r, [[112, 288], [272, 288], [272, 324], [112, 324]], CREAM, 4);
    // la pastille de coût, à la forme de la classe
    if (cls === 'crapaud') K.shape(ctx, r, [[14, 12], [82, 12], [82, 52], [48, 88], [14, 52]], YELLOW, 7);
    else if (cls === 'serpent') K.shape(ctx, r, [[48, 2], [92, 46], [48, 90], [4, 46]], YELLOW, 7);
    else if (cls === 'hibou') { K.rays(ctx, r, 48, 46, 34, 44, 50, 14, YELLOW, YELLOW, 2.5); K.blob(ctx, r, 48, 46, 34, 34, YELLOW, 7); }
    else if (cls === 'poisson') { K.blob(ctx, r, 48, 46, 36, 36, YELLOW, 7); K.line(ctx, r, [[26, 40], [32, 28], [42, 20]], 3.5, CREAM, 0.3); }
    else if (cls === 'chien') { K.shape(ctx, r, [[48, 6], [84, 26], [84, 66], [48, 88], [12, 66], [12, 26]], YELLOW, 7); }
    else { K.blob(ctx, r, 48, 46, 36, 36, YELLOW, 7); if (cls === 'rat') K.line(ctx, r, K.ellipsePts(48, 46, 28, 28, 24).concat([[76, 46]]), 2.2, INK, 0.2); }
    // le sceau de la classe, à cheval sur le bas du cadre
    if (own) { K.blob(ctx, r, 192, 573, 19, 19, col, 4); classSign(ctx, r, cls, 192, 573, 1); }
    // l'Atout : un sceau en quatre quartiers
    if (cls === 'atout') { const q = [[RED, Math.PI, 1.5 * Math.PI], [GREEN, 1.5 * Math.PI, 2 * Math.PI], [YELLOW, 0, 0.5 * Math.PI], [BLUE, 0.5 * Math.PI, Math.PI]];
      q.forEach(c => K.shape(ctx, r, [[192, 575]].concat(arc(192, 575, 19, 19, c[1], c[2], 6)), c[0], 0)); K.line(ctx, r, K.ellipsePts(192, 575, 19, 19, 24).concat([[211, 575]]), 4, INK, 0.3); }
  }
  // Le signe d'une classe, tout petit : il sert de sceau sur les cartes et d'écusson dans l'interface.
  function classSign(ctx, r, cls, x, y, k) {
    at(ctx, x, y, k, () => {
      if (cls === 'rat') { K.blob(ctx, r, -7, -4, 6, 6, CREAM, 2); K.blob(ctx, r, 7, -4, 6, 6, CREAM, 2); K.shape(ctx, r, [[-8, 0], [8, 0], [0, 12]], CREAM, 2); }
      else if (cls === 'crapaud') K.shape(ctx, r, [[-11, 8], [-11, -6], [-5, 2], [0, -9], [5, 2], [11, -6], [11, 8]], CREAM, 2);
      else if (cls === 'hibou') { K.blob(ctx, r, -6, 0, 6.5, 6.5, CREAM, 2); K.blob(ctx, r, 6, 0, 6.5, 6.5, CREAM, 2); K.blob(ctx, r, -6, 0, 2, 2, INK, 0); K.blob(ctx, r, 6, 0, 2, 2, INK, 0); K.shape(ctx, r, [[-3, 6], [3, 6], [0, 11]], CREAM, 1.5); }
      else if (cls === 'serpent') K.line(ctx, r, [[8, -8], [-2, -9], [-8, -4], [-2, 1], [6, 3], [8, 8], [-2, 10], [-9, 8]], 4.5, CREAM, 0.2);
      else if (cls === 'poisson') { K.shape(ctx, r, [[-4, 0], [-12, -7], [-11, 7]], CREAM, 1.5); K.shape(ctx, r, [[-6, 0], [2, -7], [12, 0], [2, 7]], CREAM, 1.8); K.blob(ctx, r, 5, -1, 1.6, 1.6, INK, 0); }
      else if (cls === 'chien') { K.blob(ctx, r, 0, 4, 6.5, 5.5, CREAM, 1.8); [[-8, -3], [-3, -9], [3, -9], [8, -3]].forEach(q => K.blob(ctx, r, q[0], q[1], 2.8, 2.8, CREAM, 1.2)); }
    });
  }
  function cardFace(ctx, d, seed) {
    cardFrame(ctx, d.cls, seed);
    if (d.cls === 'malediction') { ctx.save(); ctx.globalAlpha = 0.0; ctx.restore(); }
    // l'image : la scène propre à la carte quand elle existe (cardart.js), sinon le picto
    if (d.id && window.drawCardArt && window.cardArtNames.indexOf(d.id) >= 0) { ctx.save(); ctx.translate(30, 80); window.drawCardArt(ctx, d.id); ctx.restore(); K.shape(ctx, K.rnd((seed || 3) + 5), [[112, 288], [272, 288], [272, 324], [112, 324]], CREAM, 4); }
    else glyph(ctx, d.glyph, 192, 190, 1.9, (seed || 3) + 11);
    text(ctx, String(d.cost), 48, 49, 44);
    text(ctx, d.title.toUpperCase(), 222, 46, 30, { max: 250, spacing: 2 });
    text(ctx, d.type.toUpperCase(), 192, 307, 15, { spacing: 3, max: 150 });
    wrap(ctx, d.text, 192, 454, 25, 300, 32);
  }
  function cardBack(ctx, seed) {
    const r = K.rnd(seed || 5);
    K.shape(ctx, r, [[6, 6], [378, 6], [378, 594], [6, 594]], CREAM, 9);
    K.shape(ctx, r, [[30, 30], [354, 30], [354, 570], [30, 570]], BLUE, 5);
    for (let i = 0; i < 9; i++) for (let j = 0; j < 14; j++) if ((i + j) % 2 === 0) K.shape(ctx, r, [[48 + i * 36, 62 + j * 38 - 14], [48 + i * 36 + 12, 62 + j * 38], [48 + i * 36, 62 + j * 38 + 14], [48 + i * 36 - 12, 62 + j * 38]], null, 2);
    K.blob(ctx, r, 192, 300, 78, 78, CREAM, 6); K.almond(ctx, r, 192, 300, 56, 34, RED, 0, 1);
  }

  // ---------- éléments d'interface ----------
  function energyOrb(ctx, x, y, k, label) {
    at(ctx, x, y, k, () => { const r = K.rnd(21); K.rays(ctx, r, 0, 0, 70, 98, 112, 20, YELLOW, RED, 3); K.blob(ctx, r, 0, 0, 74, 74, YELLOW, 8); K.blob(ctx, r, 0, 0, 56, 56, CREAM, 4); if (label) text(ctx, label, 0, 4, 52); });
  }
  function pile(ctx, x, y, k, count, kind) {
    at(ctx, x, y, k, () => {
      const r = K.rnd(kind === 'defausse' ? 31 : 33);
      for (let i = 2; i >= 0; i--) K.grp(ctx, 0, 0, (kind === 'defausse' ? 0.10 : -0.06) * i, -i * 7, i * 5, 1, 1, () => { K.shape(ctx, r, [[-52, -78], [52, -78], [52, 78], [-52, 78]], i === 0 ? (kind === 'defausse' ? '#d8cdb0' : BLUE) : CREAM, 6); });
      if (kind === 'defausse') K.line(ctx, r, [[-28, -30], [28, 30]], 5, INK, 2), K.line(ctx, r, [[28, -30], [-28, 30]], 5, INK, 2); else K.almond(ctx, r, 0, 0, 30, 18, RED, 0, 1);
      if (count !== undefined) { K.blob(ctx, r, 46, 70, 30, 30, CREAM, 6); text(ctx, String(count), 46, 73, 34); }
    });
  }
  function button(ctx, x, y, w, h, label, fill, seed) {
    const r = K.rnd(seed || 41);
    K.shape(ctx, r, [[x + 6, y + 10], [x + w + 6, y + 10], [x + w + 6, y + h + 10], [x + 6, y + h + 10]], INK, 0);
    K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], fill || YELLOW, 7);
    if (label) text(ctx, label, x + w / 2, y + h / 2 + 2, h * 0.36, { spacing: 3, max: w - 40 });
  }
  function hpBar(ctx, x, y, w, h, frac, label, seed) {
    const r = K.rnd(seed || 51);
    K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], CREAM, 0);
    if (frac > 0.02) K.shape(ctx, r, [[x, y], [x + w * frac, y], [x + w * frac, y + h], [x, y + h]], RED, 0);
    K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], null, 5);
    if (label) { ctx.save(); ctx.lineWidth = 5; ctx.strokeStyle = CREAM; ctx.font = 'bold ' + (h * 0.78) + 'px ' + SERIF; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.strokeText(label, x + w / 2, y + h / 2 + 1); ctx.restore(); text(ctx, label, x + w / 2, y + h / 2 + 1, h * 0.78); }
  }
  function badge(ctx, name, x, y, k, value, seed) {
    glyph(ctx, name, x, y, k, seed);
    if (value !== undefined) { ctx.save(); ctx.lineWidth = 6; ctx.strokeStyle = CREAM; ctx.font = 'bold ' + (46 * k) + 'px ' + SERIF; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.strokeText(String(value), x, y + 2 * k); ctx.restore(); text(ctx, String(value), x, y + 2 * k, 46 * k); }
  }
  function intent(ctx, x, y, k, name, value) {
    const wide = value !== undefined && String(value).length > 2, hw = wide ? 100 : 64;
    at(ctx, x, y, k, () => { const r = K.rnd(61); K.shape(ctx, r, [[-hw, -40], [hw, -40], [hw, 34], [14, 34], [0, 54], [-14, 34], [-hw, 34]], CREAM, 6); });
    if (name !== 'none_') glyph(ctx, name, x - (value !== undefined ? (wide ? 62 : 26) * k : 0), y - 3 * k, 0.62 * k, 63);
    if (value !== undefined) text(ctx, String(value), x + (wide ? 26 : 30) * k, y - 1 * k, (wide ? 40 : 44) * k, { color: RED });
  }
  // Décor du combat. Plus d'aplat : du papier, un soleil gravé, une ligne d'horizon à l'encre,
  // et en bas soit un lavis de fusain ('fusain'), soit une table sombre ('table').
  function decor(ctx, Wd, Hd, variant) {
    const r = K.rnd(71);
    // soleil gravé au fond
    at(ctx, 995, 300, 0.8, () => { K.rays(ctx, r, 0, 0, 92, 150, 190, 28, CREAM, CREAM, 3); K.blob(ctx, r, 0, 0, 96, 96, CREAM, 5); for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2; K.line(ctx, r, [[Math.cos(a) * 70, Math.sin(a) * 70], [Math.cos(a) * 88, Math.sin(a) * 88]], 2.5, INK, 0); } });
    if (variant === 'table') {
      const pts = [[-20, 724]]; for (let x = 0; x <= Wd + 40; x += 160) pts.push([x, 722 + 5 * Math.sin(x * 0.011)]); pts.push([Wd + 20, Hd + 20], [-20, Hd + 20]);
      K.shape(ctx, r, pts, '#1d1a23', 6);
      K.line(ctx, r, [[30, 744], [Wd - 30, 744]], 2.5, CREAM, 2);
      ctx.save(); ctx.globalAlpha = 0.16; ctx.strokeStyle = CREAM; ctx.lineWidth = 1.6; for (let i = 0; i < 150; i++) { const x = r() * Wd, y = 760 + r() * 320, l = 16 + r() * 30; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + l, y - l * 0.35); ctx.stroke(); } ctx.restore();
    } else {
      // lavis de fusain qui monte du bas
      const g = ctx.createLinearGradient(0, 690, 0, Hd); g.addColorStop(0, 'rgba(21,19,26,0)'); g.addColorStop(0.35, 'rgba(21,19,26,0.16)'); g.addColorStop(1, 'rgba(21,19,26,0.62)');
      ctx.save(); ctx.globalCompositeOperation = 'multiply'; ctx.fillStyle = g; ctx.fillRect(0, 690, Wd, Hd - 690); ctx.restore();
      ctx.save(); ctx.globalAlpha = 0.5; ctx.strokeStyle = INK; ctx.lineCap = 'round';
      for (let i = 0; i < 520; i++) { const y = 720 + Math.pow(r(), 0.7) * 360, x = r() * Wd, l = 20 + r() * 46; ctx.lineWidth = 1 + r() * 1.6; ctx.globalAlpha = 0.10 + 0.34 * (y - 720) / 360 * r(); ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + l, y - l * 0.32); ctx.stroke(); }
      ctx.restore();
    }
    // ligne d'horizon : un trait d'encre, un second plus fin, un œil au milieu
    if (variant !== 'table') {
      K.line(ctx, r, [[40, 700], [500, 696], [900, 702]], 4, INK, 2.5); K.line(ctx, r, [[1020, 702], [1500, 697], [1880, 701]], 4, INK, 2.5);
      K.line(ctx, r, [[90, 712], [860, 713]], 1.8, INK, 1.5); K.line(ctx, r, [[1060, 713], [1830, 712]], 1.8, INK, 1.5);
      K.almond(ctx, r, 960, 702, 34, 18, RED, 0, 1);
      // ombres hachurées sous les cartes
      K.hatch(ctx, r, 70, 664, 880, 668, 60, 22, 2.6); K.hatch(ctx, r, 1110, 668, 1730, 664, 46, 22, 2.6);
    }
  }

  window.inkUI = { cardFace: (c, d, seed) => cardFace(c, d, seed), traceColor: c => TRACE[c], crayon: (c, seed, pts, col, w) => crayon(c, seed, pts, col, w), titleScene: (c, t, o) => titleScene(c, t, o), edgeTab: (c, r, s, y, f, i, l) => edgeTab(c, r, s, y, f, i, l), heroWash: (c, cls) => heroWash(c, cls), heroTile: (c, r, cls, x, y, w, h, st, tag, tf) => heroTile(c, r, cls, x, y, w, h, st, tag, tf), classSign: classSign, topBar: (c, o) => topBar(c, o), mapIcon: (c, r, x, y, k) => mapIcon(c, r, x, y, k), deckIcon: (c, r, x, y, k, n) => deckIcon(c, r, x, y, k, n), glyph, glyphs: Object.keys(G), cardFrame, cardFace, cardBack, energyOrb, pile, button, hpBar, badge, intent, decor, text, at, CLASS };

  // ---------- maquette complète de l'écran de combat (1920 x 1080) ----------
  window.drawCombatMock = function (ctx, paperImg, opt) {
    opt = opt || {}; const Wd = 1920, Hd = 1080;
    const CH = opt.chapter || ['1', 'L\'ÉCHELLE'];
    if (paperImg) ctx.drawImage(paperImg, 0, 0, Wd, Hd); else { ctx.fillStyle = '#eadfc4'; ctx.fillRect(0, 0, Wd, Hd); }
    decor(ctx, Wd, Hd, opt.decor);
    const dark = opt.decor === 'table', lab = dark ? CREAM : INK;
    const one = document.createElement('canvas'); one.width = 512; one.height = 800; const ox = one.getContext('2d');
    const shadow = (x, y, w, h, rot) => { ctx.save(); ctx.translate(x + w / 2 + 10, y + h / 2 + 12); ctx.rotate(rot || 0); ctx.globalAlpha = 0.28; ctx.fillStyle = INK; ctx.fillRect(-w / 2, -h / 2, w, h); ctx.restore(); };
    const put = (name, x, y, w, rot, mode, tl) => { const h = w * 800 / 512; window.drawCard(name, ox, mode || 'idle', 0.3, tl || 0, 0); shadow(x, y, w, h, rot); ctx.save(); ctx.translate(x + w / 2, y + h / 2); ctx.rotate(rot || 0); ctx.drawImage(one, -w / 2, -h / 2, w, h); ctx.restore(); return h; };

    // héros (à gauche)
    const heroes = [['rat', 'Loïc', 34, 40, 5, 1], ['crapaud', 'Inès', 60, 60, 6, 0], ['hibou', 'Sam', 31, 40, 0, 0], ['serpent', 'Noé', 40, 40, 0, 0]];
    heroes.forEach((h, i) => {
      const w = 178, x = 64 + i * 208, y = 196 + (i % 2) * 30, hh = w * 800 / 512;
      if (h[5]) { const r = K.rnd(81); K.shape(ctx, r, [[x - 12, y - 12], [x + w + 12, y - 12], [x + w + 12, y + hh + 12], [x - 12, y + hh + 12]], YELLOW, 6); }
      put(h[0], x, y, w, (i - 1.5) * 0.012, i === 0 ? 'attack' : 'idle', 1.0);
      text(ctx, h[1].toUpperCase() + (h[5] ? '  (TOI)' : ''), x + w / 2, y - 30, 20, { spacing: 2 });
      hpBar(ctx, x + 4, y + hh + 16, w - 8, 26, h[2] / h[3], h[2] + ' / ' + h[3], 90 + i);
      if (h[4]) badge(ctx, 'bouclier', x - 4, y + hh + 28, 0.56, h[4], 95 + i);
      if (i === 2) badge(ctx, 'crane', x + 26, y + hh + 74, 0.40, 1, 99);
      if (i === 1) badge(ctx, 'flamme', x + 26, y + hh + 74, 0.40, 2, 98);
      if (i > 0) { const r = K.rnd(110 + i); K.blob(ctx, r, x + w - 8, y + 6, 17, 17, i === 3 ? CREAM : GREEN, 5); if (i !== 3) K.line(ctx, r, [[x + w - 16, y + 6], [x + w - 10, y + 13], [x + w, y - 3]], 4, CREAM, 0.5); }
    });
    // ennemis (à droite)
    const foes = [['affame', 'Chérubin affamé', 52, 68, 'epee', 13, 232], ['seraphin', 'Le Séraphin', 80, 80, 'flamme', '7 ×4', 256]];
    foes.forEach((f, i) => {
      const w = f[6], x = 1120 + i * 330, y = 196 - i * 16, hh = w * 800 / 512;
      put(f[0], x, y, w, (i ? 0.02 : -0.015), i ? 'attack' : 'idle', 1.2);
      intent(ctx, x + w / 2, y - 56, 0.92, f[4], f[5]);
      text(ctx, f[1].toUpperCase(), x + w / 2, y + hh + 26, 21, { spacing: 2 });
      hpBar(ctx, x + 10, y + hh + 46, w - 20, 28, f[2] / f[3], f[2] + ' / ' + f[3], 120 + i);
      if (i === 0) badge(ctx, 'goutte', x + 30, y + hh + 104, 0.42, 3, 125);
    });

    // bandeau du haut
    const r0 = K.rnd(131);
    K.shape(ctx, r0, [[-10, -10], [1930, -10], [1930, 74], [-10, 74]], CREAM, 6);
    text(ctx, 'CHAPITRE ' + CH[0] + '  ·  ' + CH[1], 40, 36, 24, { align: 'left', spacing: 3 });
    text(ctx, 'COMBAT 2 / 4   ·   TOUR 3', 590, 36, 20, { align: 'left', spacing: 2, plain: 1 });
    glyph(ctx, 'oeil', 990, 34, 0.5, 133); text(ctx, 'CORRUPTION', 1028, 36, 20, { align: 'left', spacing: 2 });
    hpBar(ctx, 1250, 22, 230, 26, 0.3, '3 / 10', 135);
    ['CARTE', 'DECK', 'MENU'].forEach((l, i) => { const x = 1560 + i * 118; K.shape(ctx, r0, [[x, 14], [x + 104, 14], [x + 104, 58], [x, 58]], i === 0 ? YELLOW : CREAM, 4); text(ctx, l, x + 52, 37, 18, { spacing: 2 }); });

    // main en éventail (en bas)
    const hand = [
      { cls: 'rat', cost: 1, title: 'Pichenette', type: 'Attaque', glyph: 'croc', text: 'Inflige 5 dégâts.' },
      { cls: 'rat', cost: 1, title: 'Marque du fou', type: 'Attaque', glyph: 'oeil', text: 'Inflige 3 dégâts. Pose 1 Marque.' },
      { cls: 'rat', cost: 2, title: 'Coup bas', type: 'Attaque', glyph: 'epee', text: 'Inflige 9 dégâts. Pioche 1 carte.' },
      { cls: 'rat', cost: 1, title: 'Esquive', type: 'Compétence', glyph: 'bouclier', text: 'Gagne 5 de bouclier.' },
      { cls: 'neutre', cost: 0, title: 'Babiole', type: 'Compétence', glyph: 'etoile', text: 'Gagne 1 énergie. Épuise.' },
      { cls: 'malediction', cost: 1, title: 'Doute', type: 'Malédiction', glyph: 'crane', text: 'Injouable tant que tu hésites. Coûte 1 de plus ce tour.' },
    ];
    const face = document.createElement('canvas'); face.width = 384; face.height = 600; const fx = face.getContext('2d');
    const n = hand.length, cx = 960, hover = 2;
    const drawHand = (i, raised) => {
      const d = hand[i], t = i - (n - 1) / 2, w = raised ? 262 : 190, h = w * 600 / 384;
      const x = cx + t * 164, y = raised ? 636 : 818 + t * t * 9, rot = raised ? 0 : t * 0.07;
      fx.clearRect(0, 0, 384, 600); cardFace(fx, d, 3 + i);
      ctx.save(); ctx.translate(x, y + h / 2); ctx.rotate(rot);
      ctx.globalAlpha = 0.28; ctx.fillStyle = INK; ctx.fillRect(-w / 2 + 10, -h / 2 + 12, w, h); ctx.globalAlpha = 1;
      if (raised) { const r = K.rnd(141); K.shape(ctx, r, [[-w / 2 - 10, -h / 2 - 10], [w / 2 + 10, -h / 2 - 10], [w / 2 + 10, h / 2 + 10], [-w / 2 - 10, h / 2 + 10]], YELLOW, 5); }
      ctx.drawImage(face, -w / 2, -h / 2, w, h); ctx.restore();
    };
    for (let i = 0; i < n; i++) if (i !== hover || opt.bare) drawHand(i, false);
    // flèche de visée, de la carte levée vers l'ennemi
    if (!opt.bare) { const r = K.rnd(151); const p = []; for (let k = 0; k <= 14; k++) { const u = k / 14; const x = 940 + (1150 - 940) * u - 40 * Math.sin(u * Math.PI), y = 632 + (470 - 632) * u - 70 * Math.sin(u * Math.PI); p.push([x, y]); }
      for (let k = 0; k < p.length - 2; k++) { const s = 6 + k * 0.7; K.blob(ctx, r, p[k][0], p[k][1], s, s, RED, 4); }
      const e = p[p.length - 1], b = p[p.length - 2], a = Math.atan2(e[1] - b[1], e[0] - b[0]);
      at(ctx, e[0], e[1], 1, () => { ctx.rotate(a + Math.PI / 2); K.shape(ctx, r, [[0, -44], [34, 14], [0, 2], [-34, 14]], RED, 6); }); }
    if (!opt.bare) drawHand(hover, true);

    // énergie, pioche (à gauche), défausse et fin de tour (à droite)
    energyOrb(ctx, 150, 880, 1.0, '2/3');
    pile(ctx, 110, 1010, 0.62, 14, 'pioche'); text(ctx, 'PIOCHE', 210, 1040, 16, { spacing: 2, align: 'left', color: lab });
    pile(ctx, 1800, 1000, 0.62, 6, 'defausse'); text(ctx, 'DÉFAUSSE', 1716, 1040, 16, { spacing: 2, align: 'right', color: lab });
    button(ctx, 1560, 846, 300, 84, 'FIN DU TOUR', YELLOW, 161);
    if (opt.traitor !== false) { const r = K.rnd(171); K.shape(ctx, r, [[1560, 762], [1860, 762], [1860, 824], [1560, 824]], '#45424d', 6); glyph(ctx, 'oeil', 1598, 793, 0.40, 173); text(ctx, 'POUVOIRS MAUDITS · 3', 1742, 795, 17, { color: CREAM, spacing: 2, max: 210 }); }
    // journal replié
    { const r = K.rnd(181); K.shape(ctx, r, [[40, 94], [430, 94], [430, 140], [40, 140]], CREAM, 4); text(ctx, 'Sam joue Prière sur Loïc  ·  +6 bouclier', 235, 118, 17, { plain: 1 }); }
  };
  // ---------- maquette : butin après un combat ----------
  window.drawRewardMock = function (ctx, paperImg, v2) {
    const Wd = 1920, Hd = 1080, U = window.inkUI, RX = v2 ? 440 : 330, RS = v2 ? 350 : 360;
    if (v2) { window.drawCombatMock2(ctx, paperImg, {}); ctx.save(); ctx.globalAlpha = 0.9; ctx.fillStyle = '#1d1a23'; ctx.fillRect(0, 0, Wd, Hd); ctx.restore();
      topBar(ctx, { cls: 'rat', hp: 54, hpMax: 70, gold: 33, dime: 2, dimeMax: 36, room: 'epee', step: 3, chapter: 'II  ·  LE FIRMAMENT', deck: 14, mates: [{ cls: 'crapaud', hp: 79, hpMax: 80, ready: true }, { cls: 'hibou', hp: 61, hpMax: 72 }, { cls: 'serpent', hp: 29, hpMax: 66 }] }); }
    else { window.drawCombatMock(ctx, paperImg, { decor: 'table', bare: true });
    ctx.save(); ctx.globalAlpha = 0.9; ctx.fillStyle = '#1d1a23'; ctx.fillRect(0, 74, Wd, Hd); ctx.restore(); }
    const r = K.rnd(201);
    // la victoire, et ce que chacun a fait : gratifiant, et une pièce au dossier pour le tribunal
    K.shape(ctx, r, [[640, 96], [1280, 96], [1246, 134], [1280, 172], [640, 172], [674, 134]], YELLOW, 6);
    text(ctx, 'VICTOIRE', 960, 135, 40, { spacing: 12 });
    K.blob(ctx, r, 1350, 134, 15, 15, YELLOW, 4); text(ctx, '+18 PIÈCES', 1376, 135, 22, { align: 'left', color: CREAM, spacing: 2 });
    const rec = [['rat', 'LE RAT', 84, 'PLUS GROS COUP  31', RED], ['crapaud', 'LE CRAPAUD', 61, '', null], ['hibou', 'LE HIBOU', 22, '', null], ['serpent', 'LE SERPENT', 47, 'ENCHAÎNEMENT  ×6', BLUE]];
    rec.forEach((h, i) => { const x = RX + i * RS, rr = K.rnd(230 + i);
      const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(h[0], one.getContext('2d'), 'idle', 0.3, 0, 0);
      ctx.drawImage(one, x - 150, 200, 70, 109);
      text(ctx, h[1], x - 66, 222, 17, { align: 'left', color: CREAM, spacing: 2 });
      text(ctx, String(h[2]), x - 66, 262, 38, { align: 'left', color: YELLOW }); text(ctx, 'dégâts', x - 66 + String(h[2]).length * 24 + 12, 268, 17, { align: 'left', plain: 1, color: CREAM });
      K.shape(ctx, rr, [[x - 66, 290], [x + 150, 290], [x + 150, 304], [x - 66, 304]], '#45424d', 3); K.shape(ctx, rr, [[x - 66, 290], [x - 66 + 216 * h[2] / 84, 290], [x - 66 + 216 * h[2] / 84, 304], [x - 66, 304]], RED, 0);
      if (h[3]) { ctx.save(); ctx.translate(x + 42, 340); ctx.rotate(-0.03); K.shape(ctx, rr, [[-112, -17], [112, -17], [112, 17], [-112, 17]], CREAM, 4); text(ctx, h[3], 0, 1, 16, { color: h[4], spacing: 1 }); ctx.restore(); } });
    K.shape(ctx, r, [[660, 396], [1260, 396], [1232, 426], [1260, 456], [660, 456], [688, 426]], CREAM, 5);
    text(ctx, 'UN SOUVENIR REVIENT', 960, 416, 24, { spacing: 5 }); text(ctx, 'Choisis une carte à ajouter à ton deck', 960, 442, 16, { plain: 1 });
    const offers = [
      { cls: 'rat', cost: 1, title: 'Croc-en-jambe', type: 'Attaque', glyph: 'croc', text: '6 dégâts. La cible perd 2 de force ce tour.' },
      { cls: 'rat', cost: 0, title: 'Tour de passe-passe', type: 'Ruse', glyph: 'main', text: 'Pioche 2 cartes, puis défausse 1 carte.' },
      { cls: 'neutre', cost: 2, title: 'Vieille relique', type: 'Pouvoir', glyph: 'couronne', text: 'Au début de ton tour, 2 Armure.' },
    ];
    const face = document.createElement('canvas'); face.width = 384; face.height = 600; const fx = face.getContext('2d');
    offers.forEach((d, i) => {
      const w = i === 1 ? 300 : 264, h = w * 600 / 384, x = 960 + (i - 1) * 360 - w / 2, y = 712 - h / 2 + (i === 1 ? -8 : 0);
      fx.clearRect(0, 0, 384, 600); U.cardFace(fx, d, 13 + i);
      ctx.save(); ctx.translate(x + w / 2, y + h / 2); ctx.rotate((i - 1) * 0.03);
      if (i === 1) K.shape(ctx, K.rnd(141), [[-w / 2 - 12, -h / 2 - 12], [w / 2 + 12, -h / 2 - 12], [w / 2 + 12, h / 2 + 12], [-w / 2 - 12, h / 2 + 12]], YELLOW, 6);
      ctx.drawImage(face, -w / 2, -h / 2, w, h); ctx.restore();
    });
    U.button(ctx, 1500, 960, 240, 70, 'PASSER', CREAM, 211);
    text(ctx, 'Les autres choisissent en même temps. Personne ne voit ta carte.', 960, 1000, 19, { plain: 1, color: CREAM });
    if (!v2) ['LE CRAPAUD', 'LE HIBOU', 'LE SERPENT'].forEach((n, i) => { const x = 150, y = 900 + i * 44; K.blob(ctx, K.rnd(220 + i), x, y, 15, 15, i === 0 ? GREEN : CREAM, 5); if (i === 0) K.line(ctx, r, [[x - 7, y], [x - 2, y + 6], [x + 7, y - 8]], 4, CREAM, 0.5); text(ctx, n, x + 28, y + 1, 16, { align: 'left', color: CREAM, spacing: 2 }); });
  };


  // Décor de la carte d'un chapitre, imprimé en fond (trait fin, peu contrasté) : le lieu doit se reconnaître.
  // time : le décor vit (nuages qui glissent, blés qui ondulent, petits anges qui grimpent), à 12 images par seconde.
  function mapBackdrop(ctx, place, time) {
    const live = time !== undefined, t = live ? Math.floor(time * 12) / 12 : 0, f = live ? Math.floor(time * 5) : 0;
    const r = K.rnd(401 + 977 * (f % 3)), rl = K.rnd(402);
    ctx.save(); ctx.beginPath(); ctx.rect(84, 78, 1752, 928); ctx.clip();
    if (place === 'echelle') {
      // Version allégée (retour de Loïc : « un peu trop chargée ») : une seule échelle, pâle, entre deux colonnes ;
      // un détail dérangeant (la main), un clin d'œil complotiste (la soucoupe), une note. Le reste est du papier.
      // deux nuages au trait, très pâles, qui glissent lentement ; un œil s'ouvre parfois dans le premier
      ctx.globalAlpha = 0.3;
      [[1560, 236, 1.0, -5], [150, 828, 0.8, 6]].forEach((c, i) => { const cx = live ? ((c[0] + c[3] * t * 4 + 300) % 2100 + 2100) % 2100 - 300 : c[0], cy = c[1] + (live ? 5 * Math.sin(t * 0.9 + i) : 0); const p = []; for (let k = 0; k < 4; k++) for (let j = 0; j <= 5; j++) { const a = Math.PI + Math.PI * j / 5; p.push([cx + (k * 56 + 28 + Math.cos(a) * 28) * c[2], cy + Math.sin(a) * (22 + (k % 2) * 12) * c[2]]); } p.push([cx + 224 * c[2], cy + 4]); p.unshift([cx, cy + 4]); K.shape(ctx, r, p, CREAM, 3); K.line(ctx, r, [[cx + 20 * c[2], cy + 16], [cx + 190 * c[2], cy + 16]], 2, INK, 1);
        if (i === 0) { ctx.save(); ctx.globalAlpha = 0.7; K.almond(ctx, r, cx + 112, cy - 6, 22, 12, RED, 0, 1, live ? ((t % 6) < 1.4 ? 1 : 0.1) : 0.1); ctx.restore(); } });
      // l'échelle, qui sort par le haut du cadre ; deux anges minuscules y grimpent, un barreau à la fois
      const lad = (ax, ay, bx, by, half, step, lw, alpha, climbers) => {
        const L = Math.hypot(bx - ax, by - ay), dx = (bx - ax) / L, dy = (by - ay) / L, nx = -dy, ny = dx;
        ctx.globalAlpha = alpha;
        for (let u = step * 0.6; u < L; u += step) { const x = ax + dx * u, y = ay + dy * u; K.shape(ctx, r, [[x - nx * half, y - ny * half - lw * 0.6], [x + nx * half, y + ny * half - lw * 0.6], [x + nx * half, y + ny * half + lw * 0.6], [x - nx * half, y - ny * half + lw * 0.6]], CREAM, lw * 0.5); }
        [-1, 1].forEach(sg => { const ox = nx * half * sg, oy = ny * half * sg, w = lw * 1.3; K.shape(ctx, r, [[ax + ox - nx * w, ay + oy - ny * w], [bx + ox - nx * w, by + oy - ny * w], [bx + ox + nx * w, by + oy + ny * w], [ax + ox + nx * w, ay + oy + ny * w]], CREAM, lw * 0.6); });
        (climbers || []).forEach((c, i) => {
          const prog = live ? t * c[1] + c[0] : c[0], rung = Math.floor(prog), fr = prog - rung, hop = Math.min(1, fr * 3), u = ((rung + hop) * step + step * 0.6) % (L + 80), up = c[2];
          const x = ax + dx * (up ? u : L - u) + nx * c[3], y = ay + dy * (up ? u : L - u) + ny * c[3] - 10 * Math.sin(hop * Math.PI), k = c[4], fl = live ? 0.5 * Math.sin(t * 9 + i) : 0.2;
          ctx.globalAlpha = Math.min(1, alpha + 0.3);
          ctx.save(); ctx.translate(x, y); ctx.scale(k, k);
          ctx.save(); ctx.rotate(-0.5 - fl); K.shape(ctx, r, [[-6, -4], [-40, -18], [-46, -4], [-30, 6], [-8, 6]], CREAM, 3); ctx.restore();
          ctx.save(); ctx.rotate(0.5 + fl); K.shape(ctx, r, [[6, -4], [40, -18], [46, -4], [30, 6], [8, 6]], CREAM, 3); ctx.restore();
          K.shape(ctx, r, [[-11, -6], [11, -6], [15, 26], [-15, 26]], c[5], 3);
          K.blob(ctx, r, 0, -16, 11, 11, CREAM, 3); K.almond(ctx, r, 0, -16, 7, 4, RED, 0, 1);
          K.ring(ctx, r, 0, -32, 12, 4, 8, 1.5, YELLOW, 2);
          ctx.restore();
        });
      };
      lad(1236, 1070, 1276, 30, 50, 64, 6, 0.3, [[2.3, 1.1, true, -20, 0.8, BLUE], [9.4, 0.8, true, 22, 0.7, RED]]);
      // --- dérangeant : une main immense tient le haut de l'échelle, ses doigts pianotent ---
      ctx.globalAlpha = 0.85;
      for (let i = 0; i < 4; i++) { const fx = 1210 + i * 44, tap = live ? 10 * Math.max(0, Math.sin(t * 2.2 - i * 0.7)) : 0, len = 104 + (i === 1 || i === 2 ? 16 : 0) - tap;
        K.shape(ctx, r, [[fx - 17, 110], [fx + 17, 110], [fx + 19, 118 + len * 0.55], [fx + 12, 118 + len], [fx - 12, 118 + len], [fx - 19, 118 + len * 0.55]], FLESH, 4);
        K.line(ctx, r, [[fx - 10, 118 + len * 0.5], [fx + 10, 118 + len * 0.5]], 2, INK, 1); K.shape(ctx, r, [[fx - 9, 118 + len - 20], [fx + 9, 118 + len - 20], [fx + 8, 118 + len - 4], [fx - 8, 118 + len - 4]], CREAM, 2); }
      // une chaussure tombe de là-haut, de temps en temps
      if (live) { const ph = (t % 8) / 8; if (ph < 0.3) { const u = ph / 0.3, x = 1262 + 30 * Math.sin(u * 9), y = 250 + 800 * u * u; ctx.globalAlpha = 0.8; ctx.save(); ctx.translate(x, y); ctx.rotate(u * 14); K.shape(ctx, r, [[-20, -22], [-2, -22], [0, -4], [24, 2], [26, 14], [-20, 14]], INK, 3); ctx.restore(); } }
      // la note du Complotiste, dans la marge, à l'encre rouge
      { ctx.globalAlpha = 0.85; ctx.save(); ctx.translate(1392, 190); ctx.rotate(0.04); ctx.font = 'italic 22px ' + SERIF; ctx.fillStyle = RED; ctx.textAlign = 'left'; ctx.fillText('qui tient l\'échelle ?', 0, 0); ctx.restore(); K.line(ctx, r, [[1384, 184], [1362, 180], [1366, 170]], 2, RED, 1); }
      // --- complotiste : une petite roue d'yeux plane comme une soucoupe et aspire un épi ---
      { const sx = 300 + (live ? 40 * Math.sin(t * 0.5) : 0), sy = 790 + (live ? 6 * Math.sin(t * 1.3) : 0); ctx.save(); ctx.translate(sx, sy); ctx.scale(0.72, 0.72);
        ctx.globalAlpha = 0.2; K.shape(ctx, r, [[-22, 16], [22, 16], [60, 290], [-60, 290]], YELLOW, 0);
        ctx.globalAlpha = 0.7;
        { const u = live ? (t % 4) / 4 : 0.5, ey = 260 - 210 * u; ctx.save(); ctx.translate(0, ey); ctx.rotate(u * 5); K.line(ctx, r, [[0, 22], [0, -14]], 2.5, INK, 0.5); K.shape(ctx, r, [[0, -14], [-8, -26], [-1, -30]], YELLOW, 2); K.shape(ctx, r, [[0, -14], [8, -26], [1, -30]], YELLOW, 2); ctx.restore(); }
        K.ring(ctx, r, 0, 0, 78, 22, 50, 9, YELLOW, 4); K.blob(ctx, r, 0, -14, 30, 18, CREAM, 4);
        for (let k = 0; k < 5; k++) K.almond(ctx, r, -56 + k * 28, 2 + (k % 2) * 3, 8, 5, RED, 0, 0, live ? ((t * 2 + k) % 5 < 4 ? 1 : 0.1) : 1);
        ctx.restore(); }
      // quelques blés dans le coin, qui ondulent
      ctx.globalAlpha = 0.6;
      for (let i = 0; i < 9; i++) { const x = 110 + i * 40 + rl() * 18, h = 50 + rl() * 60, lean = (rl() - 0.5) * 26 + (live ? 14 * Math.sin(t * 1.7 + x * 0.006) : 0); K.line(ctx, r, [[x, 1006], [x + lean * 0.4, 1006 - h * 0.6], [x + lean, 1006 - h]], 2.5, INK, 1); for (let k = 0; k < 4; k++) { const yy = 1006 - h + k * 11, xx = x + lean * (1 - k * 0.12); K.shape(ctx, r, [[xx, yy], [xx - 9, yy - 12], [xx - 2, yy - 16]], YELLOW, 2); K.shape(ctx, r, [[xx, yy], [xx + 9, yy - 12], [xx + 2, yy - 16]], YELLOW, 2); } }
    }
    ctx.restore(); ctx.globalAlpha = 1;
  }

  // ---------- Décors de chapitre, en boucle de 2 s : exportés en planches d'images pour Unity ----------
  // Règle de Loïc : en rapport avec le lieu, un peu animé, un détail dérangeant, un clin d'œil complotiste,
  // et pas trop chargé : presque tout reste du papier. phi = phase de la boucle (0 à 1), f = variante du trait.
  function chapterDecor(ctx, place, phi, f) {
    const r = K.rnd(431 + 977 * (f % 3)), rl = K.rnd(432), TAU = Math.PI * 2;
    const s1 = Math.sin(TAU * phi), s2 = Math.sin(TAU * phi * 2), s3 = Math.sin(TAU * phi * 3);
    const openAt = (ph0, len) => { const d = ((phi - ph0) % 1 + 1) % 1; return d < len ? 1 : 0.1; };
    const note = (txt, x, y, rot) => { ctx.save(); ctx.globalAlpha = 0.85; ctx.translate(x, y); ctx.rotate(rot || 0); ctx.font = 'italic 22px ' + SERIF; ctx.fillStyle = RED; ctx.textAlign = 'left'; ctx.fillText(txt, 0, 0); ctx.restore(); };
    const cloud = (cx, cy, k) => { const p = []; for (let q = 0; q < 4; q++) for (let j = 0; j <= 5; j++) { const a = Math.PI + Math.PI * j / 5; p.push([cx + (q * 56 + 28 + Math.cos(a) * 28) * k, cy + Math.sin(a) * (22 + (q % 2) * 12) * k]); } p.push([cx + 224 * k, cy + 4]); p.unshift([cx, cy + 4]); K.shape(ctx, r, p, CREAM, 3); K.line(ctx, r, [[cx + 20 * k, cy + 16], [cx + 190 * k, cy + 16]], 2, INK, 1); };
    const plaque = (txt, x, y, size) => { ctx.save(); ctx.font = 'bold ' + size + 'px ' + SERIF; const w = ctx.measureText(txt).width / 2 + 16 + txt.length; ctx.restore(); K.shape(ctx, r, [[x - w, y - size], [x + w, y - size], [x + w, y + size], [x - w, y + size]], CREAM, 3); text(ctx, txt, x, y + 1, size, { spacing: 2 }); };
    ctx.save(); ctx.beginPath(); ctx.rect(84, 78, 1752, 928); ctx.clip();

    if (place === 'echelle') {
      ctx.globalAlpha = 0.3; cloud(1560 + 10 * s1, 236, 1.0); cloud(150 - 8 * s1, 828, 0.8);
      ctx.globalAlpha = 0.7; K.almond(ctx, r, 1672 + 10 * s1, 230, 22, 12, RED, 0, 1, openAt(0.15, 0.3));
      // l'échelle sort par le haut du cadre ; deux anges minuscules y piétinent
      { const ax = 1236, ay = 1070, bx = 1276, by = 30, half = 50, step = 64, lw = 6, L = Math.hypot(bx - ax, by - ay), dx = (bx - ax) / L, dy = (by - ay) / L, nx = -dy, ny = dx;
        ctx.globalAlpha = 0.3;
        for (let u = step * 0.6; u < L; u += step) { const x = ax + dx * u, y = ay + dy * u; K.shape(ctx, r, [[x - nx * half, y - ny * half - lw * 0.6], [x + nx * half, y + ny * half - lw * 0.6], [x + nx * half, y + ny * half + lw * 0.6], [x - nx * half, y - ny * half + lw * 0.6]], CREAM, lw * 0.5); }
        [-1, 1].forEach(sg => { const ox = nx * half * sg, oy = ny * half * sg, w = lw * 1.3; K.shape(ctx, r, [[ax + ox - nx * w, ay + oy - ny * w], [bx + ox - nx * w, by + oy - ny * w], [bx + ox + nx * w, by + oy + ny * w], [ax + ox + nx * w, ay + oy + ny * w]], CREAM, lw * 0.6); });
        [[3, -20, 0.8, BLUE, 0], [10, 22, 0.7, RED, 0.5]].forEach((c, i) => { const hop = Math.max(0, Math.sin(TAU * (phi + c[4]))), u = c[0] * step + step * 0.6 + 14 * hop, x = ax + dx * u + nx * c[1], y = ay + dy * u + ny * c[1] - 8 * hop, fl = 0.5 * Math.sin(TAU * phi * 3 + i);
          ctx.globalAlpha = 0.6; ctx.save(); ctx.translate(x, y); ctx.scale(c[2], c[2]);
          ctx.save(); ctx.rotate(-0.5 - fl); K.shape(ctx, r, [[-6, -4], [-40, -18], [-46, -4], [-30, 6], [-8, 6]], CREAM, 3); ctx.restore();
          ctx.save(); ctx.rotate(0.5 + fl); K.shape(ctx, r, [[6, -4], [40, -18], [46, -4], [30, 6], [8, 6]], CREAM, 3); ctx.restore();
          K.shape(ctx, r, [[-11, -6], [11, -6], [15, 26], [-15, 26]], c[3], 3); K.blob(ctx, r, 0, -16, 11, 11, CREAM, 3); K.almond(ctx, r, 0, -16, 7, 4, RED, 0, 1); K.ring(ctx, r, 0, -32, 12, 4, 8, 1.5, YELLOW, 2);
          ctx.restore(); }); }
      // dérangeant : une main immense tient le haut de l'échelle, ses doigts pianotent
      ctx.globalAlpha = 0.85;
      for (let i = 0; i < 4; i++) { const fx = 1210 + i * 44, tap = 10 * Math.max(0, Math.sin(TAU * phi * 2 - i * 0.7)), len = 104 + (i === 1 || i === 2 ? 16 : 0) - tap;
        K.shape(ctx, r, [[fx - 17, 110], [fx + 17, 110], [fx + 19, 118 + len * 0.55], [fx + 12, 118 + len], [fx - 12, 118 + len], [fx - 19, 118 + len * 0.55]], FLESH, 4);
        K.line(ctx, r, [[fx - 10, 118 + len * 0.5], [fx + 10, 118 + len * 0.5]], 2, INK, 1); K.shape(ctx, r, [[fx - 9, 118 + len - 20], [fx + 9, 118 + len - 20], [fx + 8, 118 + len - 4], [fx - 8, 118 + len - 4]], CREAM, 2); }
      note('qui tient l\'échelle ?', 1392, 190, 0.04); K.line(ctx, r, [[1384, 184], [1362, 180], [1366, 170]], 2, RED, 1);
      // complotiste : une petite roue d'yeux plane comme une soucoupe et aspire un épi
      { ctx.save(); ctx.translate(300 + 40 * s1, 790 + 6 * s2); ctx.scale(0.72, 0.72);
        ctx.globalAlpha = 0.2; K.shape(ctx, r, [[-22, 16], [22, 16], [60, 290], [-60, 290]], YELLOW, 0); ctx.globalAlpha = 0.7;
        ctx.save(); ctx.translate(0, 260 - 210 * phi); ctx.rotate(phi * TAU); K.line(ctx, r, [[0, 22], [0, -14]], 2.5, INK, 0.5); K.shape(ctx, r, [[0, -14], [-8, -26], [-1, -30]], YELLOW, 2); K.shape(ctx, r, [[0, -14], [8, -26], [1, -30]], YELLOW, 2); ctx.restore();
        K.ring(ctx, r, 0, 0, 78, 22, 50, 9, YELLOW, 4); K.blob(ctx, r, 0, -14, 30, 18, CREAM, 4);
        for (let k = 0; k < 5; k++) K.almond(ctx, r, -56 + k * 28, 2 + (k % 2) * 3, 8, 5, RED, 0, 0, openAt(k / 5, 0.8));
        ctx.restore(); }
      ctx.globalAlpha = 0.6;
      for (let i = 0; i < 9; i++) { const x = 110 + i * 40 + rl() * 18, h = 50 + rl() * 60, lean = (rl() - 0.5) * 26 + 14 * Math.sin(TAU * phi + x * 0.006); K.line(ctx, r, [[x, 1006], [x + lean * 0.4, 1006 - h * 0.6], [x + lean, 1006 - h]], 2.5, INK, 1); for (let k = 0; k < 4; k++) { const yy = 1006 - h + k * 11, xx = x + lean * (1 - k * 0.12); K.shape(ctx, r, [[xx, yy], [xx - 9, yy - 12], [xx - 2, yy - 16]], YELLOW, 2); K.shape(ctx, r, [[xx, yy], [xx + 9, yy - 12], [xx + 2, yy - 16]], YELLOW, 2); } }
    }

    if (place === 'firmament') {
      // la coupole : un grand arc riveté ; les étoiles y pendent au bout d'un fil
      const dome = x => 150 + 0.00016 * (x - 960) * (x - 960);
      ctx.globalAlpha = 0.32; { const p = []; for (let x = 60; x <= 1860; x += 100) p.push([x, dome(x)]); K.line(ctx, r, p, 6, INK, 2); for (let x = 110; x <= 1810; x += 100) K.blob(ctx, r, x, dome(x) + 12, 4, 4, INK, 0); }
      [[330, 70, 0], [640, 110, 1], [1500, 96, 2], [1740, 60, 3]].forEach(st => { const x0 = st[0], y0 = dome(x0), a = 0.07 * Math.sin(TAU * phi + st[2] * 1.7), x = x0 + Math.sin(a) * st[1], y = y0 + Math.cos(a) * st[1];
        ctx.globalAlpha = 0.5; K.line(ctx, r, [[x0, y0], [x, y]], 2, INK, 0.5); ctx.globalAlpha = 0.75; K.rays(ctx, r, x, y + 16, 7, 22, 15, 10, YELLOW, YELLOW, 2); K.blob(ctx, r, x, y + 16, 8, 8, CREAM, 2); });
      // dérangeant : là où une étoile est tombée, il reste le trou du clou, et quelque chose regarde par le trou
      ctx.globalAlpha = 0.85; K.blob(ctx, r, 1256, dome(1256) + 30, 34, 26, INK, 0); K.almond(ctx, r, 1256, dome(1256) + 30, 22, 13, RED, 0, 1, openAt(0.1, 0.45));
      ctx.globalAlpha = 0.5; K.line(ctx, r, [[1256, dome(1256) + 56], [1252, dome(1256) + 120], [1258, dome(1256) + 150]], 2, INK, 2);
      ctx.globalAlpha = 0.7; ctx.save(); ctx.translate(1262, 968); ctx.rotate(0.5); K.rays(ctx, r, 0, 0, 7, 22, 15, 10, YELLOW, YELLOW, 2); ctx.restore();
      // une goutte, une seule, qui ne tombe jamais
      ctx.globalAlpha = 0.7; { const y = dome(960) + 20 + 7 * (1 + s1); K.line(ctx, r, [[960, dome(960)], [960, y - 12]], 2, BLUE, 0.3); K.shape(ctx, r, [[960, y - 14], [969, y + 4], [960, y + 13], [951, y + 4]], BLUE, 3); }
      // complotiste : les coulisses. Un escabeau, un pot, une étoile commencée et jamais finie.
      ctx.globalAlpha = 0.55;
      K.line(ctx, r, [[150, 1000], [210, 820]], 6, INK, 1); K.line(ctx, r, [[270, 1000], [210, 820]], 6, INK, 1); for (let k = 0; k < 4; k++) K.line(ctx, r, [[164 + k * 12, 958 - k * 40], [256 - k * 12, 958 - k * 40]], 4, INK, 1);
      K.shape(ctx, r, [[300, 960], [356, 960], [350, 1004], [306, 1004]], CREAM, 4); K.line(ctx, r, [[300, 960], [328, 934], [356, 960]], 2.5, INK, 1);
      K.line(ctx, r, [[344, 950], [386, 900 + 4 * s2]], 5, YELLOW, 1); K.shape(ctx, r, [[380, 906 + 4 * s2], [392, 894 + 4 * s2], [400, 906 + 4 * s2], [388, 916 + 4 * s2]], CREAM, 3);
      ctx.globalAlpha = 0.6; { const pts = []; for (let k = 0; k < 6; k++) { const a = -Math.PI / 2 + k * TAU / 10; pts.push([232 + Math.cos(a) * (k % 2 ? 12 : 30), 760 + Math.sin(a) * (k % 2 ? 12 : 30)]); } K.line(ctx, r, pts, 3, YELLOW, 1); }
      note('c\'est peint.', 268, 772, -0.05);
      // le bord : du blanc, passé très large
      ctx.globalAlpha = 0.6; K.shape(ctx, r, [[1790, 250], [1840, 240], [1840, 780], [1796, 770]], '#f7f1e0', 3); K.line(ctx, r, [[1800, 330], [1822, 380], [1806, 430], [1826, 500]], 2, INK, 2);
    }

    if (place === 'jardin') {
      // un seul arbre, taillé trop rond ; ses fruits regardent
      ctx.globalAlpha = 0.4; K.shape(ctx, r, [[1238, 1006], [1244, 610], [1268, 610], [1276, 1006]], CREAM, 5); K.hatch(ctx, r, 1250, 660, 1256, 980, 7, 16, 0.3);
      [[1250, 506, 80], [1196, 560, 56], [1304, 558, 56]].forEach(c => K.blob(ctx, r, c[0], c[1] + 3 * s1, c[2], c[2] * 0.86, CREAM, 5));
      ctx.globalAlpha = 0.85; [[1222, 476, 0], [1282, 502, 0.3], [1250, 544, 0.55], [1192, 566, 0.8], [1308, 566, 0.15]].forEach(e => K.almond(ctx, r, e[0], e[1] + 3 * s1, 15, 9, RED, 0, 1, openAt(e[2], 0.55)));
      // dérangeant : au pied, deux chaussures bien rangées, et un fruit où l'on a mordu
      ctx.globalAlpha = 0.75; [[1196, 992], [1226, 996]].forEach(sh => K.shape(ctx, r, [[sh[0] - 14, sh[1] - 16], [sh[0] - 2, sh[1] - 16], [sh[0], sh[1] - 4], [sh[0] + 16, sh[1]], [sh[0] + 18, sh[1] + 8], [sh[0] - 14, sh[1] + 8]], INK, 3));
      K.blob(ctx, r, 1312, 992, 15, 14, RED, 4); K.blob(ctx, r, 1322, 984, 7, 7, CREAM, 2);
      plaque('NE TOUCHEZ À RIEN', 1250, 318, 15);
      K.line(ctx, r, [[1250, 334], [1250, 420]], 3, INK, 0.5);
      // les haies au carré, et les cisailles qui taillent toutes seules
      ctx.globalAlpha = 0.45; [[960, 940, 62], [1040, 950, 48]].forEach(h => { K.shape(ctx, r, [[h[0], 1006 - h[2]], [h[0] + h[2], 1006 - h[2]], [h[0] + h[2], 1006], [h[0], 1006]], GREEN, 5); K.hatch(ctx, r, h[0] + 10, 1006 - h[2] + 14, h[0] + h[2] - 8, 1006 - h[2] + 14, 5, 10, 1.2); });
      ctx.globalAlpha = 0.7; { const a = 0.35 * (0.5 + 0.5 * s2); ctx.save(); ctx.translate(1040, 892 + 4 * s1); ctx.scale(0.8, 0.8); [a, -a].forEach(an => { ctx.save(); ctx.rotate(an); K.shape(ctx, r, [[-4, 0], [-48, -9], [-56, 0], [-48, 6]], CREAM, 3); K.line(ctx, r, [[0, 0], [30, an > 0 ? 12 : -12]], 4, INK, 0.5); K.ring(ctx, r, 40, an > 0 ? 16 : -16, 12, 9, 7, 5, RED, 2); ctx.restore(); }); ctx.restore(); }
      // complotiste : une souche, un puits, une lueur qui monte d'en dessous
      ctx.globalAlpha = 0.6; K.shape(ctx, r, [[160, 1006], [170, 940], [320, 940], [330, 1006]], CREAM, 5); K.blob(ctx, r, 245, 940, 76, 22, CREAM, 5); K.blob(ctx, r, 245, 940, 44, 12, INK, 0);
      ctx.globalAlpha = 0.25 + 0.12 * s2; K.shape(ctx, r, [[212, 934], [278, 934], [300, 820], [190, 820]], YELLOW, 0);
      ctx.globalAlpha = 0.6; K.line(ctx, r, [[245, 938], [245, 900 + 4 * s1]], 2, INK, 0.4); K.shape(ctx, r, [[234, 884 + 4 * s1], [256, 884 + 4 * s1], [260, 904 + 4 * s1], [230, 904 + 4 * s1]], YELLOW, 3);
      note('c\'est creux.', 120, 850, -0.06);
    }

    if (place === 'mer') {
      // la mer de verre : de longues lignes, des reflets qui glissent
      for (let k = 0; k < 4; k++) { const y = 268 + k * 212; ctx.globalAlpha = 0.16; K.line(ctx, r, [[90, y], [960, y + 3], [1830, y]], 2.5, BLUE, 1.5);
        ctx.globalAlpha = 0.5; for (let j = 0; j < 6; j++) { const x = 90 + ((j * 300 + phi * 300 * (k % 2 ? 1 : -1) + k * 90) % 1800 + 1800) % 1800; K.line(ctx, r, [[x, y - 5], [x + 54, y - 5]], 2.5, CREAM, 0.5); } }
      // la bouée : un œil posé sur l'eau, qui ne cligne presque pas
      ctx.globalAlpha = 0.8; { const y = 520 + 8 * s1; K.ring(ctx, r, 1256, y + 20, 62, 16, 42, 8, RED, 4); K.blob(ctx, r, 1256, y - 6, 34, 30, CREAM, 5); K.almond(ctx, r, 1256, y - 6, 24, 14, BLUE, 0, 1, openAt(0.08, 0.86)); K.line(ctx, r, [[1256, y - 36], [1256, y - 64]], 3, INK, 0.5); K.shape(ctx, r, [[1256, y - 64], [1280, y - 58], [1256, y - 50]], RED, 2.5); }
      plaque('SILENCE', 1256, 300, 15);
      // dérangeant : une main à plat, sous le verre, qui tapote
      ctx.globalAlpha = 0.55; { const hx = 1600, hy = 230; K.blob(ctx, r, hx, hy, 34, 30, FLESH, 4); for (let i = 0; i < 4; i++) { const tap = 5 * Math.max(0, Math.sin(TAU * phi * 2 - i * 0.8)); K.blob(ctx, r, hx - 30 + i * 20, hy - 44 + tap, 9, 20 - tap * 0.6, FLESH, 3.5); } K.blob(ctx, r, hx + 44, hy - 4, 18, 9, FLESH, 3.5); }
      // pris dans l'épaisseur : une clé, une chaussure, une coque
      ctx.globalAlpha = 0.3; ctx.save(); ctx.translate(4 * s1, 0);
      K.ring(ctx, r, 560, 960, 14, 14, 7, 7, CREAM, 3); K.line(ctx, r, [[574, 960], [626, 960], [626, 972]], 4, INK, 0.5); K.line(ctx, r, [[610, 960], [610, 970]], 4, INK, 0.5);
      K.shape(ctx, r, [[760, 944], [776, 944], [780, 962], [806, 968], [808, 980], [760, 980]], CREAM, 3);
      K.shape(ctx, r, [[900, 950], [1070, 950], [1040, 990], [930, 990]], CREAM, 4); K.line(ctx, r, [[985, 950], [985, 900], [1030, 940]], 3, INK, 0.5);
      ctx.restore();
      // complotiste : trois fêlures qui se rejoignent
      ctx.globalAlpha = 0.7; { const A = [150, 980], B = [330, 980], C = [240, 830], crack = (p, q) => { const pts = []; for (let k = 0; k <= 6; k++) { const u = k / 6; pts.push([p[0] + (q[0] - p[0]) * u + (k % 2 ? 7 : -7) * (k > 0 && k < 6), p[1] + (q[1] - p[1]) * u + (k % 2 ? -5 : 5) * (k > 0 && k < 6)]); } K.line(ctx, r, pts, 2.5, INK, 1); };
        crack(A, B); crack(B, C); crack(C, A); K.blob(ctx, r, 240, 930, 7, 7, RED, 2.5); }
      note('ça disparaît toujours ici', 120, 800, -0.05);
    }

    if (place === 'cite') {
      // le mur et ses portes ; une perle au-dessus de chaque porte
      ctx.globalAlpha = 0.36; K.shape(ctx, r, [[84, 950], [1470, 950], [1470, 1010], [84, 1010]], CREAM, 5);
      for (let x = 96; x < 1460; x += 46) K.shape(ctx, r, [[x, 936], [x + 24, 936], [x + 24, 952], [x, 952]], CREAM, 3);
      for (let i = 0; i < 12; i++) { const x = 150 + i * 112; ctx.globalAlpha = 0.5; K.shape(ctx, r, [[x - 20, 1010], [x - 20, 978], [x - 12, 964], [x, 958], [x + 12, 964], [x + 20, 978], [x + 20, 1010]], INK, 0); ctx.globalAlpha = 0.7; K.blob(ctx, r, x, 944, 7, 7, CREAM, 2.5); }
      // une lettre glisse sous une porte, encore et encore
      ctx.globalAlpha = 0.75; { const x = 486 + 0, y = 1002; ctx.save(); ctx.translate(x - 34 + 34 * phi, y); K.shape(ctx, r, [[-16, -6], [16, -6], [16, 6], [-16, 6]], CREAM, 2.5); K.line(ctx, r, [[-16, -6], [0, 2], [16, -6]], 1.5, INK, 0.3); ctx.restore(); }
      plaque('ESSUYEZ VOS PATTES', 262, 900, 14);
      // dérangeant : le linge propre, et la tache qui revient
      ctx.globalAlpha = 0.5; K.line(ctx, r, [[1470, 176], [1650, 196], [1830, 180]], 2.5, INK, 1);
      [[1520, 182, 0], [1640, 196, 1], [1760, 188, 2]].forEach(c => { const sw = 6 * Math.sin(TAU * phi + c[2]); ctx.globalAlpha = 0.62; K.shape(ctx, r, [[c[0] - 26, c[1]], [c[0] + 26, c[1]], [c[0] + 34 + sw, c[1] + 96], [c[0] - 34 + sw, c[1] + 96]], '#f7f1e0', 4); K.shape(ctx, r, [[c[0] - 26, c[1] + 6], [c[0] - 52 + sw * 0.5, c[1] + 44], [c[0] - 40 + sw * 0.5, c[1] + 52], [c[0] - 22, c[1] + 28]], '#f7f1e0', 3); K.shape(ctx, r, [[c[0] + 26, c[1] + 6], [c[0] + 52 + sw * 0.5, c[1] + 44], [c[0] + 40 + sw * 0.5, c[1] + 52], [c[0] + 22, c[1] + 28]], '#f7f1e0', 3); });
      ctx.globalAlpha = 0.8; K.blob(ctx, r, 1642, 252, 9 + 3 * phi, 8 + 3 * phi, RED, 0); { const y = 296 + 120 * phi; K.shape(ctx, r, [[1646, y - 10], [1652, y + 2], [1646, y + 9], [1640, y + 2]], RED, 0); }
      // complotiste : entre deux portes, une porte de trop, toute petite, avec de la lumière dessous
      ctx.globalAlpha = 0.85; K.shape(ctx, r, [[1318, 1010], [1318, 986], [1326, 978], [1334, 986], [1334, 1010]], INK, 0); ctx.globalAlpha = 0.5 + 0.3 * s2; K.line(ctx, r, [[1314, 1008], [1338, 1008]], 3, YELLOW, 0.3);
      note('treize.', 1216, 906, -0.08); ctx.globalAlpha = 0.85; K.line(ctx, r, [[1288, 908], [1322, 962], [1310, 958]], 2, RED, 1);
    }

    if (place === 'salem') {
      // le Trône, vu de dos seulement
      ctx.save(); ctx.translate(1256, 100); ctx.scale(0.62, 0.62); ctx.translate(-1256, -110);
      ctx.globalAlpha = 0.5; K.rays(ctx, r, 1256, 250, 96, 136 + 6 * s2, 156 + 8 * s2, 20, CREAM, YELLOW, 2);
      ctx.globalAlpha = 0.6; K.shape(ctx, r, [[1196, 150], [1316, 150], [1324, 372], [1188, 372]], YELLOW, 6); K.shape(ctx, r, [[1212, 170], [1300, 170], [1306, 356], [1206, 356]], null, 3);
      K.blob(ctx, r, 1196, 148, 10, 10, RED, 3); K.blob(ctx, r, 1316, 148, 10, 10, RED, 3);
      K.shape(ctx, r, [[1176, 372], [1336, 372], [1336, 396], [1176, 396]], YELLOW, 5); K.line(ctx, r, [[1190, 396], [1186, 470]], 7, INK, 0.5); K.line(ctx, r, [[1322, 396], [1326, 470]], 7, INK, 0.5);
      // dérangeant : des manches trop longues pendent des accoudoirs, et deux pieds qui ne touchent pas le sol
      ctx.globalAlpha = 0.75; K.shape(ctx, r, [[1176, 330], [1196, 330], [1190, 440 + 5 * s1], [1160, 436 + 5 * s1]], RED, 4); K.shape(ctx, r, [[1316, 330], [1336, 330], [1352, 436 - 5 * s1], [1322, 440 - 5 * s1]], RED, 4);
      { const sw = 7 * s1; K.line(ctx, r, [[1240, 396], [1238 + sw, 426]], 7, FLESH, 0.3); K.line(ctx, r, [[1272, 396], [1274 - sw, 426]], 7, FLESH, 0.3); K.blob(ctx, r, 1238 + sw, 430, 9, 6, FLESH, 3); K.blob(ctx, r, 1274 - sw, 430, 9, 6, FLESH, 3); }
      ctx.restore();
      // la table est mise : du pain chaud, pour tout le monde
      ctx.globalAlpha = 0.42; K.shape(ctx, r, [[300, 950], [1090, 950], [1090, 1010], [300, 1010]], CREAM, 5); K.hatch(ctx, r, 320, 966, 1070, 966, 26, 40, 1.57);
      for (let i = 0; i < 4; i++) { const x = 400 + i * 196; ctx.globalAlpha = 0.6; K.blob(ctx, r, x, 942, 34, 15, YELLOW, 4); K.line(ctx, r, [[x - 12, 934], [x - 4, 944]], 2, INK, 0.5); K.line(ctx, r, [[x + 6, 934], [x + 14, 944]], 2, INK, 0.5);
        ctx.globalAlpha = 0.4; for (let j = -1; j <= 1; j += 2) { const p = []; for (let q = 0; q <= 5; q++) p.push([x + j * 12 + 6 * Math.sin(TAU * phi + q * 1.1 + i), 922 - q * 11]); K.line(ctx, r, p, 2, INK, 0.5); }
        ctx.globalAlpha = 0.6; if (i < 3) { K.shape(ctx, r, [[x + 84, 922], [x + 112, 922], [x + 106, 946], [x + 90, 946]], RED, 3); } }
      plaque('C\'EST PRÊT', 560, 892, 15);
      // complotiste : une bâche contre le mur. Dessous, quelque chose garde un œil ouvert.
      ctx.save(); ctx.translate(1262, 1006); ctx.scale(0.62, 0.62); ctx.translate(-1630, -1006);
      ctx.globalAlpha = 0.6; K.shape(ctx, r, [[1500, 1006], [1520, 860], [1600, 820 + 3 * s1], [1700, 850], [1760, 1006]], '#45424d', 5); K.hatch(ctx, r, 1540, 880, 1700, 900, 7, 60, 1.4);
      ctx.globalAlpha = 0.85; K.blob(ctx, r, 1626, 984, 26, 15, INK, 0); K.almond(ctx, r, 1626, 984, 17, 10, RED, 0, 1, openAt(0.3, 0.5));
      ctx.restore();
      note('ils en ont ouvert un.', 1096, 890, -0.04);
    }
    ctx.restore(); ctx.globalAlpha = 1;
  }
  window.inkUI.chapterDecor = chapterDecor;

  // ---------- Décors de combat par chapitre, en boucle de 2 s, légers : derrière les héros et les anges ----------
  // Scène 1920 x 1080. Places libres : la bande en haut à gauche (au-dessus des héros) et la colonne du milieu.
  function combatDecor(ctx, place, phi, f) {
    const r = K.rnd(977 + 431 * (f % 3)), rl = K.rnd(978), TAU = Math.PI * 2;
    const s1 = Math.sin(TAU * phi), s2 = Math.sin(TAU * phi * 2);
    const openAt = (ph0, len) => { const d = ((phi - ph0) % 1 + 1) % 1; return d < len ? 1 : 0.1; };
    const note = (txt, x, y, rot) => { ctx.save(); ctx.globalAlpha = 0.8; ctx.translate(x, y); ctx.rotate(rot || 0); ctx.font = 'italic 24px ' + SERIF; ctx.fillStyle = RED; ctx.textAlign = 'left'; ctx.fillText(txt, 0, 0); ctx.restore(); };
    const cloud = (cx, cy, k) => { const p = []; for (let q = 0; q < 4; q++) for (let j = 0; j <= 5; j++) { const a = Math.PI + Math.PI * j / 5; p.push([cx + (q * 56 + 28 + Math.cos(a) * 28) * k, cy + Math.sin(a) * (22 + (q % 2) * 12) * k]); } p.push([cx + 224 * k, cy + 4]); p.unshift([cx, cy + 4]); K.shape(ctx, r, p, CREAM, 3); K.line(ctx, r, [[cx + 20 * k, cy + 16], [cx + 190 * k, cy + 16]], 2, INK, 1); };
    const plaque = (txt, x, y, size, hang) => { const hg = hang == null ? 60 : hang; ctx.save(); ctx.font = 'bold ' + size + 'px ' + SERIF; const w = ctx.measureText(txt).width / 2 + 16 + txt.length; ctx.restore(); K.line(ctx, r, [[x - w + 14, y - size], [x - w + 14, y - size - hg]], 2, INK, 0.5); K.line(ctx, r, [[x + w - 14, y - size], [x + w - 14, y - size - hg]], 2, INK, 0.5); K.shape(ctx, r, [[x - w, y - size], [x + w, y - size], [x + w, y + size], [x - w, y + size]], CREAM, 3); text(ctx, txt, x, y + 1, size, { spacing: 2 }); };
    const star = (x, y, k) => { K.rays(ctx, r, x, y, 8 * k, 24 * k, 16 * k, 10, YELLOW, YELLOW, 2); K.blob(ctx, r, x, y, 9 * k, 9 * k, CREAM, 2); };
    ctx.save(); ctx.beginPath(); ctx.rect(0, 62, 1920, 648); ctx.clip();

    if (place === 'echelle') {
      ctx.globalAlpha = 0.34; cloud(170 + 10 * s1, 232, 1.0); cloud(560 - 8 * s1, 168, 0.7);
      ctx.globalAlpha = 0.75; K.almond(ctx, r, 282 + 10 * s1, 226, 22, 12, RED, 0, 1, openAt(0.15, 0.3));
      { const ax = 1000, ay = 760, bx = 1010, by = 40, half = 46, step = 62, lw = 6, L = Math.hypot(bx - ax, by - ay), dx = (bx - ax) / L, dy = (by - ay) / L, nx = -dy, ny = dx;
        ctx.globalAlpha = 0.34;
        for (let u = step * 0.6; u < L; u += step) { const x = ax + dx * u, y = ay + dy * u; K.shape(ctx, r, [[x - nx * half, y - ny * half - lw * 0.6], [x + nx * half, y + ny * half - lw * 0.6], [x + nx * half, y + ny * half + lw * 0.6], [x - nx * half, y - ny * half + lw * 0.6]], CREAM, lw * 0.5); }
        [-1, 1].forEach(sg => { const ox = nx * half * sg, oy = ny * half * sg, w = lw * 1.3; K.shape(ctx, r, [[ax + ox - nx * w, ay + oy - ny * w], [bx + ox - nx * w, by + oy - ny * w], [bx + ox + nx * w, by + oy + ny * w], [ax + ox + nx * w, ay + oy + ny * w]], CREAM, lw * 0.6); });
        [[3, -18, 0.8, BLUE, 0], [7, 20, 0.7, RED, 0.5]].forEach((c, i) => { const hop = Math.max(0, Math.sin(TAU * (phi + c[4]))), u = c[0] * step + step * 0.6 + 14 * hop, x = ax + dx * u + nx * c[1], y = ay + dy * u + ny * c[1] - 8 * hop, fl = 0.5 * Math.sin(TAU * phi * 3 + i);
          ctx.globalAlpha = 0.62; ctx.save(); ctx.translate(x, y); ctx.scale(c[2], c[2]);
          ctx.save(); ctx.rotate(-0.5 - fl); K.shape(ctx, r, [[-6, -4], [-40, -18], [-46, -4], [-30, 6], [-8, 6]], CREAM, 3); ctx.restore();
          ctx.save(); ctx.rotate(0.5 + fl); K.shape(ctx, r, [[6, -4], [40, -18], [46, -4], [30, 6], [8, 6]], CREAM, 3); ctx.restore();
          K.shape(ctx, r, [[-11, -6], [11, -6], [15, 26], [-15, 26]], c[3], 3); K.blob(ctx, r, 0, -16, 11, 11, CREAM, 3); K.almond(ctx, r, 0, -16, 7, 4, RED, 0, 1); K.ring(ctx, r, 0, -32, 12, 4, 8, 1.5, YELLOW, 2);
          ctx.restore(); }); }
      ctx.globalAlpha = 0.85;
      for (let i = 0; i < 4; i++) { const fx = 940 + i * 44, tap = 10 * Math.max(0, Math.sin(TAU * phi * 2 - i * 0.7)), len = 96 + (i === 1 || i === 2 ? 16 : 0) - tap;
        K.shape(ctx, r, [[fx - 17, 50], [fx + 17, 50], [fx + 19, 70 + len * 0.55], [fx + 12, 70 + len], [fx - 12, 70 + len], [fx - 19, 70 + len * 0.55]], FLESH, 4);
        K.line(ctx, r, [[fx - 10, 70 + len * 0.5], [fx + 10, 70 + len * 0.5]], 2, INK, 1); K.shape(ctx, r, [[fx - 9, 70 + len - 20], [fx + 9, 70 + len - 20], [fx + 8, 70 + len - 4], [fx - 8, 70 + len - 4]], CREAM, 2); }
      note('qui tient l\'échelle ?', 640, 118, 0.03);
      { ctx.save(); ctx.translate(690 + 30 * s1, 250 + 5 * s2); ctx.scale(0.6, 0.6); ctx.globalAlpha = 0.18; K.shape(ctx, r, [[-22, 16], [22, 16], [60, 290], [-60, 290]], YELLOW, 0); ctx.globalAlpha = 0.7;
        K.ring(ctx, r, 0, 0, 78, 22, 50, 9, YELLOW, 4); K.blob(ctx, r, 0, -14, 30, 18, CREAM, 4); for (let k = 0; k < 5; k++) K.almond(ctx, r, -56 + k * 28, 2 + (k % 2) * 3, 8, 5, RED, 0, 0, openAt(k / 5, 0.8)); ctx.restore(); }
    }

    if (place === 'firmament') {
      const dome = x => 96 + 0.00011 * (x - 960) * (x - 960);
      ctx.globalAlpha = 0.34; { const p = []; for (let x = -20; x <= 1940; x += 100) p.push([x, dome(x)]); K.line(ctx, r, p, 6, INK, 2); for (let x = 30; x <= 1890; x += 100) K.blob(ctx, r, x, dome(x) + 12, 4, 4, INK, 0); }
      [[190, 80, 0], [430, 120, 1], [700, 70, 2]].forEach(st => { const x0 = st[0], y0 = dome(x0), a = 0.07 * Math.sin(TAU * phi + st[2] * 1.7), x = x0 + Math.sin(a) * st[1], y = y0 + Math.cos(a) * st[1];
        ctx.globalAlpha = 0.5; K.line(ctx, r, [[x0, y0], [x, y]], 2, INK, 0.5); ctx.globalAlpha = 0.75; star(x, y + 16, 1); });
      ctx.globalAlpha = 0.85; K.blob(ctx, r, 1000, dome(1000) + 40, 38, 28, INK, 0); K.almond(ctx, r, 1000, dome(1000) + 40, 24, 14, RED, 0, 1, openAt(0.1, 0.45));
      ctx.globalAlpha = 0.5; K.line(ctx, r, [[1000, dome(1000) + 68], [996, dome(1000) + 150], [1002, dome(1000) + 190]], 2, INK, 2);
      ctx.globalAlpha = 0.7; { const y = dome(560) + 20 + 7 * (1 + s1); K.line(ctx, r, [[560, dome(560)], [560, y - 12]], 2, BLUE, 0.3); K.shape(ctx, r, [[560, y - 14], [569, y + 4], [560, y + 13], [551, y + 4]], BLUE, 3); }
      ctx.globalAlpha = 0.5; K.line(ctx, r, [[950, 700], [1000, 540]], 6, INK, 1); K.line(ctx, r, [[1050, 700], [1000, 540]], 6, INK, 1); for (let k = 0; k < 3; k++) K.line(ctx, r, [[962 + k * 11, 664 - k * 40], [1038 - k * 11, 664 - k * 40]], 4, INK, 1);
      K.shape(ctx, r, [[976, 506], [1024, 506], [1020, 540], [980, 540]], CREAM, 4); K.line(ctx, r, [[1010, 500], [1046, 458 + 4 * s2]], 5, YELLOW, 1);
      ctx.globalAlpha = 0.7; ctx.save(); ctx.translate(900, 690); ctx.rotate(0.5); star(0, 0, 0.9); ctx.restore();
      note('c\'est peint.', 250, 318, -0.04);
    }

    if (place === 'jardin') {
      ctx.globalAlpha = 0.42; K.shape(ctx, r, [[984, 706], [990, 372], [1012, 372], [1018, 706]], CREAM, 5); K.hatch(ctx, r, 996, 420, 1002, 690, 7, 16, 0.3);
      [[1000, 262, 86], [942, 318, 58], [1058, 316, 58]].forEach(c => K.blob(ctx, r, c[0], c[1] + 3 * s1, c[2], c[2] * 0.86, CREAM, 5));
      ctx.globalAlpha = 0.85; [[968, 232, 0], [1034, 258, 0.3], [1000, 304, 0.55], [938, 324, 0.8], [1064, 324, 0.15]].forEach(e => K.almond(ctx, r, e[0], e[1] + 3 * s1, 15, 9, RED, 0, 1, openAt(e[2], 0.55)));
      ctx.globalAlpha = 0.75; [[1046, 694], [1074, 697]].forEach(sh => K.shape(ctx, r, [[sh[0] - 13, sh[1] - 15], [sh[0] - 2, sh[1] - 15], [sh[0], sh[1] - 4], [sh[0] + 15, sh[1]], [sh[0] + 17, sh[1] + 8], [sh[0] - 13, sh[1] + 8]], INK, 3));
      K.blob(ctx, r, 934, 692, 14, 13, RED, 4); K.blob(ctx, r, 943, 685, 6, 6, CREAM, 2);
      ctx.globalAlpha = 0.8; plaque('NE TOUCHEZ À RIEN', 1001, 452, 13);   // pendue sous l'arbre, entre les héros et les anges : en haut à gauche, elle passait sous la liste des joueurs et sous les rubans
      ctx.globalAlpha = 0.7; { const a = 0.35 * (0.5 + 0.5 * s2); ctx.save(); ctx.translate(660, 230 + 5 * s1); [a, -a].forEach(an => { ctx.save(); ctx.rotate(an); K.shape(ctx, r, [[-4, 0], [-48, -9], [-56, 0], [-48, 6]], CREAM, 3); K.line(ctx, r, [[0, 0], [30, an > 0 ? 12 : -12]], 4, INK, 0.5); K.ring(ctx, r, 40, an > 0 ? 16 : -16, 12, 9, 7, 5, RED, 2); ctx.restore(); }); ctx.restore(); }
      ctx.globalAlpha = 0.5; for (let i = 0; i < 5; i++) { const x = 610 + i * 22, y = 262 + ((phi * 70 + i * 23) % 70); K.shape(ctx, r, [[x, y], [x + 7, y + 4], [x, y + 9], [x - 6, y + 4]], GREEN, 1.5); }
      note('c\'est creux.', 120, 318, -0.05);
    }

    if (place === 'mer') {
      [176, 262, 348, 520, 640].forEach((y, k) => { ctx.globalAlpha = 0.16; K.line(ctx, r, [[0, y], [960, y + 3], [1920, y]], 2.5, BLUE, 1.5);
        ctx.globalAlpha = 0.5; for (let j = 0; j < 7; j++) { const x = ((j * 300 + phi * 300 * (k % 2 ? 1 : -1) + k * 90) % 2100 + 2100) % 2100 - 90; K.line(ctx, r, [[x, y - 5], [x + 54, y - 5]], 2.5, CREAM, 0.5); } });
      ctx.globalAlpha = 0.8; { const y = 400 + 8 * s1; K.ring(ctx, r, 1000, y + 22, 66, 17, 44, 8, RED, 4); K.blob(ctx, r, 1000, y - 6, 36, 32, CREAM, 5); K.almond(ctx, r, 1000, y - 6, 25, 15, BLUE, 0, 1, openAt(0.08, 0.86)); K.line(ctx, r, [[1000, y - 38], [1000, y - 68]], 3, INK, 0.5); K.shape(ctx, r, [[1000, y - 68], [1026, y - 62], [1000, y - 53]], RED, 2.5); }
      ctx.globalAlpha = 0.8; plaque('SILENCE', 1000, 530, 13);   // pendue sous l'œil, entre les héros et les anges (même raison)
      ctx.globalAlpha = 0.55; { const hx = 650, hy = 250; K.blob(ctx, r, hx, hy, 34, 30, FLESH, 4); for (let i = 0; i < 4; i++) { const tap = 5 * Math.max(0, Math.sin(TAU * phi * 2 - i * 0.8)); K.blob(ctx, r, hx - 30 + i * 20, hy - 44 + tap, 9, 20 - tap * 0.6, FLESH, 3.5); } K.blob(ctx, r, hx + 44, hy - 4, 18, 9, FLESH, 3.5); }
      ctx.globalAlpha = 0.7; { const A = [944, 690], B = [1056, 690], C = [1000, 596], crack = (p, q) => { const pts = []; for (let k = 0; k <= 6; k++) { const u = k / 6; pts.push([p[0] + (q[0] - p[0]) * u + (k % 2 ? 5 : -5) * (k > 0 && k < 6), p[1] + (q[1] - p[1]) * u + (k % 2 ? -4 : 4) * (k > 0 && k < 6)]); } K.line(ctx, r, pts, 2.5, INK, 1); };
        crack(A, B); crack(B, C); crack(C, A); K.blob(ctx, r, 1000, 660, 6, 6, RED, 2.5); }
      note('ça disparaît toujours ici', 120, 318, -0.04);
    }

    if (place === 'cite') {
      ctx.globalAlpha = 0.36; K.shape(ctx, r, [[0, 560], [1920, 560], [1920, 706], [0, 706]], CREAM, 5);
      for (let x = 10; x < 1920; x += 46) K.shape(ctx, r, [[x, 546], [x + 24, 546], [x + 24, 562], [x, 562]], CREAM, 3);
      for (let i = 0; i < 12; i++) { const x = 70 + i * 162; ctx.globalAlpha = 0.5; K.shape(ctx, r, [[x - 30, 706], [x - 30, 640], [x - 18, 616], [x, 606], [x + 18, 616], [x + 30, 640], [x + 30, 706]], INK, 0); ctx.globalAlpha = 0.7; K.blob(ctx, r, x, 586, 8, 8, CREAM, 2.5); }
      ctx.globalAlpha = 0.85; K.shape(ctx, r, [[992, 706], [992, 676], [1001, 666], [1010, 676], [1010, 706]], INK, 0); ctx.globalAlpha = 0.5 + 0.3 * s2; K.line(ctx, r, [[986, 703], [1016, 703]], 3, YELLOW, 0.3);
      note('treize.', 1016, 540, -0.06);
      ctx.globalAlpha = 0.5; K.line(ctx, r, [[90, 146], [470, 172], [850, 150]], 2.5, INK, 1);
      [[220, 158, 0], [470, 172, 1], [720, 160, 2]].forEach(c => { const sw = 6 * Math.sin(TAU * phi + c[2]); ctx.globalAlpha = 0.62; K.shape(ctx, r, [[c[0] - 28, c[1]], [c[0] + 28, c[1]], [c[0] + 36 + sw, c[1] + 104], [c[0] - 36 + sw, c[1] + 104]], '#f7f1e0', 4); K.shape(ctx, r, [[c[0] - 28, c[1] + 6], [c[0] - 56 + sw * 0.5, c[1] + 48], [c[0] - 44 + sw * 0.5, c[1] + 56], [c[0] - 24, c[1] + 30]], '#f7f1e0', 3); K.shape(ctx, r, [[c[0] + 28, c[1] + 6], [c[0] + 56 + sw * 0.5, c[1] + 48], [c[0] + 44 + sw * 0.5, c[1] + 56], [c[0] + 24, c[1] + 30]], '#f7f1e0', 3); });
      ctx.globalAlpha = 0.8; K.blob(ctx, r, 472, 232, 9 + 3 * phi, 8 + 3 * phi, RED, 0); { const y = 284 + 60 * phi; K.shape(ctx, r, [[476, y - 10], [482, y + 2], [476, y + 9], [470, y + 2]], RED, 0); }
    }

    if (place === 'salem') {
      ctx.save(); ctx.translate(1000, 120); ctx.scale(0.86, 0.86); ctx.translate(-1256, -110);
      ctx.globalAlpha = 0.5; K.rays(ctx, r, 1256, 250, 96, 136 + 6 * s2, 156 + 8 * s2, 20, CREAM, YELLOW, 2);
      ctx.globalAlpha = 0.6; K.shape(ctx, r, [[1196, 150], [1316, 150], [1324, 372], [1188, 372]], YELLOW, 6); K.shape(ctx, r, [[1212, 170], [1300, 170], [1306, 356], [1206, 356]], null, 3);
      K.blob(ctx, r, 1196, 148, 10, 10, RED, 3); K.blob(ctx, r, 1316, 148, 10, 10, RED, 3);
      K.shape(ctx, r, [[1176, 372], [1336, 372], [1336, 396], [1176, 396]], YELLOW, 5); K.line(ctx, r, [[1190, 396], [1186, 470]], 7, INK, 0.5); K.line(ctx, r, [[1322, 396], [1326, 470]], 7, INK, 0.5);
      ctx.globalAlpha = 0.75; K.shape(ctx, r, [[1176, 330], [1196, 330], [1190, 440 + 5 * s1], [1160, 436 + 5 * s1]], RED, 4); K.shape(ctx, r, [[1316, 330], [1336, 330], [1352, 436 - 5 * s1], [1322, 440 - 5 * s1]], RED, 4);
      { const sw = 7 * s1; K.line(ctx, r, [[1240, 396], [1238 + sw, 426]], 7, FLESH, 0.3); K.line(ctx, r, [[1272, 396], [1274 - sw, 426]], 7, FLESH, 0.3); K.blob(ctx, r, 1238 + sw, 430, 9, 6, FLESH, 3); K.blob(ctx, r, 1274 - sw, 430, 9, 6, FLESH, 3); }
      ctx.restore();
      ctx.globalAlpha = 0.6; K.shape(ctx, r, [[930, 706], [944, 610], [1000, 584 + 3 * s1], [1056, 606], [1076, 706]], '#45424d', 5); K.hatch(ctx, r, 956, 626, 1050, 640, 6, 50, 1.4);
      ctx.globalAlpha = 0.85; K.blob(ctx, r, 1004, 690, 24, 13, INK, 0); K.almond(ctx, r, 1004, 690, 16, 9, RED, 0, 1, openAt(0.3, 0.5));
      // en haut à droite (11 déc.) : en haut à gauche, l'écriteau passait derrière les reliques des coéquipiers ; fils courts (14 px, dès y 180) : au-dessus, chez le possédé, l'onglet sombre (y 85-115) et SE RÉVÉLER (y 135-170)
      ctx.globalAlpha = 0.8; plaque('C\'EST PRÊT', 1780, 210, 16, 14);
      ctx.globalAlpha = 0.45; for (let i = 0; i < 3; i++) { const x = 560 + i * 90; K.blob(ctx, r, x, 300, 30, 13, YELLOW, 4); for (let j = -1; j <= 1; j += 2) { const p = []; for (let q = 0; q <= 5; q++) p.push([x + j * 11 + 6 * Math.sin(TAU * phi + q * 1.1 + i), 282 - q * 11]); K.line(ctx, r, p, 2, INK, 0.5); } }
      K.line(ctx, r, [[500, 316], [800, 316]], 3, INK, 1);
      note('ils en ont ouvert un.', 120, 318, -0.04);
    }
    ctx.restore(); ctx.globalAlpha = 1;
  }
  window.inkUI.combatDecor = combatDecor;

  // =====================================================================================================
  // Interface « à la manière des jeux de deck » (demande du 7 décembre, 17 h 33) : même construction d'écran,
  // dans notre trait. Une barre fine et sombre en haut avec de petites icônes ; pas de bouton de menu (Échap) ;
  // la scène prend tout l'écran ; la main est posée dessus, coupée par le bas de l'écran ; l'énergie et la pioche
  // en bas à gauche, la fin du tour et la défausse en bas à droite.
  // =====================================================================================================
  const NIGHT_UI = '#1d1a23';
  function mapIcon(ctx, r, x, y, k) { at(ctx, x, y, k, () => { K.shape(ctx, r, [[-24, -18], [-8, -22], [8, -16], [24, -20], [24, 18], [8, 22], [-8, 16], [-24, 20]], CREAM, 4); K.line(ctx, r, [[-8, -22], [-8, 16]], 2, INK, 0.2); K.line(ctx, r, [[8, -16], [8, 22]], 2, INK, 0.2); K.line(ctx, r, [[10, -4], [20, 6]], 3, RED, 0.2); K.line(ctx, r, [[20, -4], [10, 6]], 3, RED, 0.2); [[-18, 8], [-13, 2], [-4, 0], [2, 4]].forEach(d => K.blob(ctx, r, d[0], d[1], 1.6, 1.6, INK, 0)); }); }
  function deckIcon(ctx, r, x, y, k, n) { at(ctx, x, y, k, () => { K.grp(ctx, 0, 0, -0.22, -5, 2, 1, 1, () => K.shape(ctx, r, [[-15, -22], [15, -22], [15, 22], [-15, 22]], CREAM, 4)); K.grp(ctx, 0, 0, 0.12, 4, 0, 1, 1, () => { K.shape(ctx, r, [[-15, -22], [15, -22], [15, 22], [-15, 22]], CREAM, 4); K.almond(ctx, r, 0, 0, 10, 6, RED, 0, 1); }); if (n !== undefined) { K.blob(ctx, r, 22, 20, 15, 15, YELLOW, 3.5); text(ctx, String(n), 22, 21, 17); } }); }
  function classBadge(ctx, r, cls, x, y, k) { K.blob(ctx, r, x, y, 18 * k, 18 * k, CLASS[cls], 4); classSign(ctx, r, cls, x, y, k); }
  // o : { cls, hp, hpMax, gold, dime, dimeMax, room: 'epee' | 'inconnu' | 'coeur' | …, step, chapter, deck, mates: [{cls, hp, hpMax, energy, hand, ready}] }
  function topBar(ctx, o) {
    const r = K.rnd(131);
    K.shape(ctx, r, [[-10, -10], [1930, -10], [1930, 62], [1640, 66], [1300, 61], [960, 65], [600, 61], [280, 66], [-10, 62]], NIGHT_UI, 5);
    classBadge(ctx, r, o.cls, 44, 32, 1.35);
    glyph(ctx, 'coeur', 104, 32, 0.38, 133); text(ctx, o.hp + '/' + o.hpMax, 128, 33, 25, { align: 'left', color: '#e8573f' });
    K.blob(ctx, r, 262, 32, 14, 14, YELLOW, 3.5); text(ctx, String(o.gold), 286, 33, 25, { align: 'left', color: YELLOW });
    // la Dîme, à la place des potions
    K.shape(ctx, r, [[362, 12], [640, 12], [640, 52], [362, 52]], '#2c2a33', 3);
    glyph(ctx, 'oeil', 392, 32, 0.42, 135);
    K.shape(ctx, r, [[424, 23], [574, 23], [574, 41], [424, 41]], '#45424d', 0); K.shape(ctx, r, [[424, 23], [424 + 150 * o.dime / o.dimeMax, 23], [424 + 150 * o.dime / o.dimeMax, 41], [424, 41]], RED, 0); K.shape(ctx, r, [[424, 23], [574, 23], [574, 41], [424, 41]], null, 2.5);
    text(ctx, String(o.dime), 608, 33, 21, { color: CREAM });
    // où l'on est : le genre de l'étape, son numéro, le chapitre
    glyph(ctx, o.room || 'epee', 700, 32, 0.36, 137); text(ctx, String(o.step), 736, 33, 25, { align: 'left', color: CREAM });
    text(ctx, o.chapter, 790, 34, 17, { align: 'left', color: '#b9ac8f', spacing: 3 });
    // à droite : la carte et le deck. Pas de bouton de menu : Échap.
    mapIcon(ctx, r, 1784, 32, 0.95); deckIcon(ctx, r, 1856, 30, 0.95, o.deck);
    // sous la barre, à gauche : les autres joueurs, en tout petit (PV, énergie, cartes en main)
    (o.mates || []).forEach((m, i) => { const y = 100 + i * 50;
      classBadge(ctx, r, m.cls, 36, y, 1.05);
      K.shape(ctx, r, [[64, y - 9], [174, y - 9], [174, y + 9], [64, y + 9]], CREAM, 0); K.shape(ctx, r, [[64, y - 9], [64 + 110 * m.hp / m.hpMax, y - 9], [64 + 110 * m.hp / m.hpMax, y + 9], [64, y + 9]], RED, 0); K.shape(ctx, r, [[64, y - 9], [174, y - 9], [174, y + 9], [64, y + 9]], null, 3);
      text(ctx, m.hp + '/' + m.hpMax, 119, y + 1, 14, {});
      if (m.energy !== undefined) { for (let e = 0; e < 3; e++) { if (e < m.energy) K.blob(ctx, r, 192 + e * 15, y, 6, 6, YELLOW, 2.5); else K.blob(ctx, r, 192 + e * 15, y, 3, 3, '#8d8372', 0); } K.shape(ctx, r, [[244, y - 10], [258, y - 10], [258, y + 10], [244, y + 10]], CREAM, 2.5); text(ctx, String(m.hand), 272, y + 1, 16, { align: 'left' }); }
      if (m.ready) { K.blob(ctx, r, 304, y, 10, 10, GREEN, 3); K.line(ctx, r, [[299, y], [303, y + 4], [309, y - 5]], 2.5, CREAM, 0.2); } });
  }
  // Barre de vie fine sous un personnage : l'armure dans un écu au bout gauche, le nombre au milieu.
  function thinBar(ctx, r, x, y, w, hp, max, armor) {
    K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + 20], [x, y + 20]], CREAM, 0); K.shape(ctx, r, [[x, y], [x + w * hp / max, y], [x + w * hp / max, y + 20], [x, y + 20]], RED, 0); K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + 20], [x, y + 20]], null, 4);
    ctx.save(); ctx.lineWidth = 4; ctx.strokeStyle = CREAM; ctx.font = 'bold 17px ' + SERIF; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.strokeText(hp + '/' + max, x + w / 2, y + 11); ctx.restore(); text(ctx, hp + '/' + max, x + w / 2, y + 11, 17);
    if (armor) { K.shape(ctx, r, [[x - 34, y - 12], [x + 2, y - 12], [x + 2, y + 12], [x - 16, y + 30], [x - 34, y + 12]], BLUE, 4); text(ctx, String(armor), x - 16, y + 5, 21, { color: CREAM }); }
  }

  window.drawCombatMock2 = function (ctx, paperImg, opt) {
    opt = opt || {}; const r = K.rnd(801);
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    combatDecor(ctx, opt.place || 'firmament', 0.2, 0);
    // le sol : une ligne, des hachures. Rien d'autre : la scène va jusqu'en bas de l'écran.
    K.line(ctx, r, [[40, 694], [900, 691], [1880, 695]], 4, INK, 1.5); K.hatch(ctx, r, 60, 770, 800, 772, 24, 20, 0.5); K.hatch(ctx, r, 1140, 770, 1860, 772, 26, 20, 0.5);
    ctx.save(); const g = ctx.createLinearGradient(0, 720, 0, 1080); g.addColorStop(0, 'rgba(29,26,35,0)'); g.addColorStop(1, 'rgba(29,26,35,0.36)'); ctx.fillStyle = g; ctx.fillRect(0, 720, 1920, 360); ctx.restore();
    topBar(ctx, { cls: 'rat', hp: 54, hpMax: 70, gold: 15, dime: 2, dimeMax: 36, room: 'epee', step: 3, chapter: 'II  ·  LE FIRMAMENT', deck: 14,
      mates: [{ cls: 'crapaud', hp: 79, hpMax: 80, energy: 2, hand: 4 }, { cls: 'hibou', hp: 61, hpMax: 72, energy: 3, hand: 5 }, { cls: 'serpent', hp: 29, hpMax: 66, energy: 0, hand: 1, ready: true }] });
    // les héros, groupés à gauche, debout sur la ligne ; le mien devant, plus grand
    [['crapaud', 96, 180, -0.02, 79, 80, 6], ['hibou', 262, 180, 0.015, 61, 72, 0], ['serpent', 428, 180, -0.01, 29, 66, 0]].forEach((h, i) => { putCard(ctx, h[0], h[1], 690 - h[2] * 1.5625, h[2], h[3]); thinBar(ctx, K.rnd(810 + i), h[1] + 22, 706, 136, h[4], h[5], h[6]); });
    putCard(ctx, 'rat', 596, 690 - 232 * 1.5625, 232, 0.01); thinBar(ctx, K.rnd(815), 626, 706, 180, 54, 70, 5);
    // un bonus sous la barre, comme une petite icône
    glyph(ctx, 'eclair', 640, 750, 0.3, 816); text(ctx, '2', 660, 752, 17, { align: 'left' });
    // les anges, à droite, leur intention au-dessus de la tête
    [['voix', 1170, 212, 131, 131, null, null], ['choriste', 1400, 224, 97, 101, 'epee', 10], ['delta', 1642, 212, 119, 119, 'eclair', 1]].forEach((f, i) => { const top = 690 - f[2] * 1.5625; putCard(ctx, f[0], f[1], top, f[2], (i - 1) * 0.012);
      thinBar(ctx, K.rnd(820 + i), f[1] + 20, 706, f[2] - 40, f[3], f[4], 0);
      if (f[5]) intent(ctx, f[1] + f[2] / 2, top - 62, 0.9, f[5], f[6]); else { K.blob(ctx, K.rnd(826), f[1] + f[2] / 2, top - 56, 26, 26, CREAM, 5); text(ctx, '?', f[1] + f[2] / 2, top - 54, 34); } });
    glyph(ctx, 'goutte', 1436, 750, 0.3, 829); text(ctx, '3', 1456, 752, 17, { align: 'left' });
    // la flèche de visée : de la carte tenue vers l'ange visé
    { const pts = []; for (let k = 0; k <= 13; k++) { const u = k / 13; pts.push([1010 + (1490 - 1010) * u, 640 + (520 - 640) * u - 130 * Math.sin(Math.PI * u)]); } for (let k = 0; k < 13; k += 1) K.blob(ctx, r, pts[k][0], pts[k][1], 6 + k * 0.6, 6 + k * 0.6, RED, 3); K.shape(ctx, r, [[1462, 470], [1530, 516], [1470, 548], [1484, 508]], RED, 5); }
    // la main : posée sur la scène, coupée par le bas de l'écran. La carte survolée monte et grandit.
    const hand = [
      { cls: 'rat', cost: 1, title: 'Pickpocket', type: 'Attaque', glyph: 'main', text: '6 dégâts.' }, { cls: 'rat', cost: 1, title: 'Esquive', type: 'Parade', glyph: 'bouclier', text: '5 Armure.' },
      { cls: 'rat', cost: 0, title: 'Babiole', type: 'Attaque', glyph: 'epee', text: '4 dégâts. Mue.' }, { cls: 'rat', cost: 1, title: 'Croc-en-jambe', type: 'Attaque', glyph: 'croc', text: '6 dégâts. La cible perd 2 de force.' },
      { cls: 'neutre', cost: 2, title: 'Vieille relique', type: 'Pouvoir', glyph: 'couronne', text: 'Au début de ton tour, 2 Armure.' }, { cls: 'rat', cost: 0, title: 'Babiole', type: 'Attaque', glyph: 'epee', text: '4 dégâts. Mue.' } ];
    hand.forEach((d, i) => { if (i === 3) return; const u = i - 2.5; putFace(ctx, d, 960 + u * 168 - 104 + (i > 3 ? 46 : i < 3 ? -46 : 0), 908 + Math.abs(u) * Math.abs(u) * 7, 208, u * 0.045, 840 + i); });
    putFace(ctx, hand[3], 1010 - 140, 644, 280, 0, 843, true);
    // en bas à gauche : l'énergie, la pioche. En bas à droite : la fin du tour (avec son numéro), la défausse, les cartes muées.
    energyOrb(ctx, 163, 890, 0.62, '2/3');
    pile(ctx, 62, 1008, 0.5, 10, 'pioche'); pile(ctx, 1852, 1008, 0.5, 6, 'defausse');
    K.shape(ctx, r, [[1840, 818], [1878, 818], [1878, 866], [1840, 866]], '#45424d', 4); text(ctx, '1', 1859, 843, 22, { color: CREAM });
    button(ctx, 1600, 852, 230, 76, 'FIN DU TOUR 3', YELLOW, 161);
    if (opt.traitor) { K.shape(ctx, r, [[1600, 770], [1830, 770], [1830, 826], [1600, 826]], '#45424d', 4); glyph(ctx, 'oeil', 1632, 798, 0.36, 860); text(ctx, 'POUVOIRS  ·  3', 1736, 799, 17, { color: CREAM, spacing: 2 }); }
    // le Lecteur, quand il parle : une ligne, en haut au milieu
    if (opt.lecteur) { ctx.save(); ctx.globalAlpha = 0.82; K.shape(ctx, r, [[520, 84], [1400, 84], [1400, 128], [520, 128]], CREAM, 0); ctx.restore(); ctx.save(); ctx.font = 'italic 24px ' + SERIF; ctx.fillStyle = INK; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(opt.lecteur, 960, 107); ctx.restore(); }
  };

  // ---------- maquettes : Carole Hotel et écran de vote (événement, tribunal) ----------
  // Même principe que le combat : on ne clique pas sur des listes, on clique sur des cartes et des objets.
  function bannerMock(ctx, r, left, mid) {
    K.shape(ctx, r, [[-10, -10], [1930, -10], [1930, 74], [-10, 74]], CREAM, 6);
    text(ctx, left, 40, 36, 24, { align: 'left', spacing: 3 }); text(ctx, mid, 760, 36, 20, { plain: 1, spacing: 2 });
    glyph(ctx, 'oeil', 1010, 34, 0.5, 133); window.inkUI.hpBar(ctx, 1046, 22, 190, 26, 0.3, 'DÎME  10', 135);
    K.blob(ctx, r, 1286, 36, 15, 15, YELLOW, 4); text(ctx, '15 PIÈCES', 1312, 37, 20, { align: 'left', spacing: 2 });
    ['CARTE', 'DECK', 'MENU'].forEach((l, i) => { const x = 1560 + i * 118; K.shape(ctx, r, [[x, 14], [x + 104, 14], [x + 104, 58], [x, 58]], i === 0 ? YELLOW : CREAM, 4); text(ctx, l, x + 52, 37, 18, { spacing: 2 }); });
  }
  function putCard(ctx, name, x, y, w, rot, mode, tl) {
    const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(name, one.getContext('2d'), mode || 'idle', 0.3, tl || 0, 0);
    const h = w * 800 / 512; ctx.save(); ctx.translate(x + w / 2, y + h / 2); ctx.rotate(rot || 0); ctx.globalAlpha = 0.25; ctx.fillStyle = INK; ctx.fillRect(-w / 2 + 8, -h / 2 + 10, w, h); ctx.globalAlpha = 1; ctx.drawImage(one, -w / 2, -h / 2, w, h); ctx.restore(); return h;
  }
  function putFace(ctx, d, x, y, w, rot, seed, hi) {
    const face = document.createElement('canvas'); face.width = 384; face.height = 600; window.inkUI.cardFace(face.getContext('2d'), d, seed);
    const h = w * 600 / 384; ctx.save(); ctx.translate(x + w / 2, y + h / 2); ctx.rotate(rot || 0);
    if (hi) K.shape(ctx, K.rnd(141), [[-w / 2 - 10, -h / 2 - 10], [w / 2 + 10, -h / 2 - 10], [w / 2 + 10, h / 2 + 10], [-w / 2 - 10, h / 2 + 10]], YELLOW, 5);
    ctx.globalAlpha = 0.22; ctx.fillStyle = INK; ctx.fillRect(-w / 2 + 6, -h / 2 + 8, w, h); ctx.globalAlpha = 1; ctx.drawImage(face, -w / 2, -h / 2, w, h); ctx.restore(); return h;
  }
  function priceTag(ctx, r, x, y, price, ok) {
    K.shape(ctx, r, [[x - 46, y - 18], [x + 34, y - 18], [x + 50, y], [x + 34, y + 18], [x - 46, y + 18]], ok ? YELLOW : '#cfc4a8', 4); K.blob(ctx, r, x + 34, y, 4, 4, INK, 0);
    text(ctx, String(price), x - 8, y + 1, 22, { color: ok ? INK : '#6f6559' });
  }

  window.drawHotelMock = function (ctx, paperImg) {
    const r = K.rnd(511);
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    // le hall : un papier peint à rayures pâles, une plinthe, la moquette
    ctx.save(); ctx.globalAlpha = 0.07; for (let x = 30; x < 1920; x += 70) K.line(ctx, r, [[x, 80], [x + 4, 800]], 14, RED, 2); ctx.restore();
    ctx.save(); ctx.globalAlpha = 0.5; K.shape(ctx, r, [[-10, 806], [1930, 800], [1930, 1090], [-10, 1090]], '#b9ac8f', 5); K.hatch(ctx, r, 40, 900, 1880, 910, 40, 30, 0.5); ctx.restore();
    bannerMock(ctx, r, 'CHAPITRE 3  ·  LE JARDIN', 'CAROLE HOTEL');
    // l'enseigne : une lettre ne s'allume plus
    K.line(ctx, r, [[760, 74], [760, 110]], 3, INK, 0.5); K.line(ctx, r, [[1160, 74], [1160, 110]], 3, INK, 0.5);
    K.shape(ctx, r, [[700, 108], [1220, 108], [1220, 186], [700, 186]], CREAM, 6);
    'CAROLE HOTEL'.split('').forEach((ch, i) => text(ctx, ch, 744 + i * 39.5, 148, 40, { color: i === 4 ? '#c9bea2' : INK }));
    // à gauche : la Taupe, à la réception
    putCard(ctx, 'taupe', 84, 214, 318, -0.02);
    K.shape(ctx, r, [[60, 740], [430, 740], [430, 838], [60, 838]], CREAM, 4);
    text(ctx, '« Tu as dormi. »', 245, 770, 23, { plain: 1 }); text(ctx, '+21 PV', 245, 808, 30, { color: GREEN });
    // la sonnette : c'est le bouton « prêt »
    K.blob(ctx, r, 245, 968, 96, 20, INK, 0); K.shape(ctx, r, [[165, 962], [176, 918], [214, 892], [276, 892], [314, 918], [325, 962]], YELLOW, 6); K.blob(ctx, r, 245, 886, 12, 10, RED, 4);
    text(ctx, 'PRÊT', 245, 940, 30, { spacing: 5 }); text(ctx, 'sonne quand tu as fini', 245, 1010, 18, { plain: 1 });
    // au centre : ton deck, à plat sur le comptoir. On choisit la carte à améliorer.
    K.shape(ctx, r, [[500, 214], [1236, 214], [1206, 246], [1236, 278], [500, 278], [530, 246]], CREAM, 5);
    text(ctx, 'UNE AMÉLIORATION OFFERTE', 868, 238, 24, { spacing: 4 }); text(ctx, 'Touche une carte de ton deck', 868, 264, 16, { plain: 1 });
    const deck = [
      { cls: 'rat', cost: 1, title: 'Pickpocket', type: 'Attaque', glyph: 'main', text: '6 dégâts.' }, { cls: 'rat', cost: 1, title: 'Pickpocket', type: 'Attaque', glyph: 'main', text: '6 dégâts.' },
      { cls: 'rat', cost: 1, title: 'Esquive', type: 'Parade', glyph: 'bouclier', text: '5 Armure.' }, { cls: 'rat', cost: 1, title: 'Esquive', type: 'Parade', glyph: 'bouclier', text: '5 Armure.' },
      { cls: 'rat', cost: 0, title: 'Babiole', type: 'Attaque', glyph: 'epee', text: '4 dégâts. Mue.' }, { cls: 'rat', cost: 1, title: 'Croc-en-jambe', type: 'Attaque', glyph: 'croc', text: '6 dégâts. La cible perd 2 de force.' },
      { cls: 'rat', cost: 2, title: 'Pétard', type: 'Ruse', glyph: 'flamme', text: '7 dégâts à TOUS les ennemis.' }, { cls: 'rat', cost: 1, title: 'Esquive', type: 'Parade', glyph: 'bouclier', text: '5 Armure.' },
      { cls: 'neutre', cost: 2, title: 'Vieille relique', type: 'Pouvoir', glyph: 'couronne', text: 'Au début de ton tour, 2 Armure.' }, { cls: 'rat', cost: 1, title: 'Pickpocket', type: 'Attaque', glyph: 'main', text: '6 dégâts.' },
    ];
    deck.forEach((d, i) => { if (i !== 6) putFace(ctx, d, 508 + i * 66, 322, 124, (i - 4.5) * 0.012, 20 + i); });
    putFace(ctx, deck[6], 508 + 6 * 66, 302, 124, 0, 26, true);
    // la carte touchée, en grand, et ce qu'elle devient
    putFace(ctx, deck[6], 590, 548, 196, -0.02, 26);
    K.line(ctx, r, [[812, 700], [900, 700]], 7, INK, 1); K.shape(ctx, r, [[896, 680], [930, 700], [896, 720]], INK, 0);
    putFace(ctx, { cls: 'rat', cost: 2, title: 'Pétard +', type: 'Ruse', glyph: 'flamme', text: '10 dégâts à TOUS les ennemis.' }, 954, 548, 196, 0.02, 27);
    text(ctx, 'avant', 688, 884, 18, { plain: 1 }); text(ctx, 'après', 1052, 884, 18, { plain: 1, color: RED });
    K.shape(ctx, r, [[740, 930], [1000, 930], [1000, 990], [740, 990]], YELLOW, 5); text(ctx, 'AMÉLIORER', 870, 961, 24, { spacing: 3 });
    // à droite : le Colporteur derrière sa vitre, et ce qu'il vend, posé sur le comptoir avec une étiquette
    putCard(ctx, 'colporteur', 1570, 204, 264, 0.02);
    K.shape(ctx, r, [[1290, 214], [1540, 214], [1540, 262], [1290, 262]], CREAM, 5); text(ctx, 'LE COMPTOIR', 1415, 239, 22, { spacing: 4 });
    const shop = [
      [{ cls: 'rat', cost: 1, title: 'Babioles aiguisées', type: 'Pouvoir', glyph: 'epee', text: 'Tes Babioles font 3 dégâts de plus.' }, 55, false],
      [{ cls: 'rat', cost: 2, title: 'Pétard', type: 'Ruse', glyph: 'flamme', text: '7 dégâts à TOUS les ennemis.' }, 30, false],
      [{ cls: 'rat', cost: 1, title: 'Poignée de babioles', type: 'Ruse', glyph: 'main', text: 'Ajoute 3 Babioles à ta main. Mue.' }, 30, false],
    ];
    shop.forEach((s, i) => { const x = 1290 + i * 96 - (i === 0 ? 0 : 0), y = 290 + i * 26; if (i < 2) { putFace(ctx, s[0], 1290 + i * 132, 292, 122, (i - 0.5) * 0.03, 30 + i); priceTag(ctx, r, 1351 + i * 132, 500, s[1], s[1] <= 15); } });
    putFace(ctx, shop[2][0], 1290, 540, 122, -0.02, 33); priceTag(ctx, r, 1351, 748, 30, false);
    // les mentions : deux tampons encreurs
    [['MARQUÉE', 45, 1500], ['VORACE', 45, 1650]].forEach((m, i) => { K.blob(ctx, r, m[2], 700, 64, 64, CREAM, 5); K.ring(ctx, r, m[2], 700, 56, 56, 50, 50, RED, 2); text(ctx, 'mention', m[2], 682, 14, { plain: 1, color: RED }); text(ctx, m[0], m[2], 706, 15, { color: RED }); priceTag(ctx, r, m[2], 792, m[1], false); });
    // oublier une carte : la corbeille
    K.shape(ctx, r, [[1752, 650], [1848, 650], [1836, 752], [1764, 752]], '#cfc4a8', 5); text(ctx, 'OUBLIER', 1800, 690, 13, {}); text(ctx, 'une carte', 1800, 714, 13, { plain: 1 }); priceTag(ctx, r, 1800, 792, 40, false);
    text(ctx, 'Étiquette grise : il te manque des pièces.', 1575, 850, 17, { plain: 1 });
    // les autres : leur clé est encore au tableau tant qu'ils n'ont pas fini
    ['LE CRAPAUD', 'LE HIBOU', 'LE SERPENT'].forEach((n, i) => { const x = 1270 + i * 215; K.blob(ctx, K.rnd(520 + i), x, 968, 16, 16, i === 1 ? GREEN : CREAM, 5); if (i === 1) K.line(ctx, r, [[x - 8, 968], [x - 2, 975], [x + 8, 959]], 4, CREAM, 0.5); text(ctx, n, x + 28, 969, 17, { align: 'left', spacing: 2 }); });
  };

  // Vote : on ne lit pas une liste de noms, on pose son bulletin sur la carte d'un joueur.
  // mode 'tribunal' : la salle du petit-déjeuner, la fiche glissée sous la porte ; mode 'evenement' : un guichet.
  window.drawVoteMock = function (ctx, paperImg, mode) {
    const r = K.rnd(531), trib = mode === 'tribunal';
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    ctx.save(); ctx.globalAlpha = 0.5; K.shape(ctx, r, [[-10, 846], [1930, 840], [1930, 1090], [-10, 1090]], '#b9ac8f', 5); ctx.restore();
    bannerMock(ctx, r, 'CHAPITRE 3  ·  LE JARDIN', trib ? 'LE TRIBUNAL' : 'LE GUICHET');
    // le vocal : un ruban rouge et une bougie qui fond
    K.shape(ctx, r, [[730, 96], [1190, 96], [1168, 126], [1190, 156], [730, 156], [752, 126]], RED, 5); text(ctx, 'VOCAL OUVERT', 930, 127, 24, { color: CREAM, spacing: 4 }); text(ctx, '0:29', 1120, 127, 24, { color: CREAM });
    // la scène de l'événement : une grande carte à gauche
    if (trib) { putCard(ctx, 'taupe', 96, 206, 330, -0.02); }
    else {
      K.shape(ctx, r, [[96, 206], [426, 206], [426, 722], [96, 722]], CREAM, 7); K.shape(ctx, r, [[112, 222], [410, 222], [410, 706], [112, 706]], null, 3);
      K.shape(ctx, r, [[150, 300], [372, 300], [372, 520], [150, 520]], '#45424d', 6); K.shape(ctx, r, [[150, 520], [372, 520], [384, 548], [138, 548]], YELLOW, 5);
      K.almond(ctx, r, 261, 404, 50, 30, RED, 0, 1, 1); text(ctx, 'PRENEZ UN NUMÉRO', 261, 262, 20, { spacing: 2 }); K.shape(ctx, r, [[226, 572], [296, 572], [296, 640], [226, 640]], CREAM, 4); text(ctx, '81', 261, 607, 30, { color: RED });
      text(ctx, 'LE GUICHET', 261, 676, 24, { spacing: 4 });
    }
    // le texte, à côté, court
    K.shape(ctx, r, [[470, 206], [1840, 206], [1840, 344], [470, 344]], CREAM, 5);
    text(ctx, trib ? 'Qui Melchisédech habite-t-il ?' : 'Un formulaire sur la tablette : « Y a-t-il un prêtre parmi vous ? Si oui, lequel ? »', 1155, 250, trib ? 30 : 25, { plain: 1 });
    text(ctx, trib ? 'Glisse ta fiche sous la porte : pose-la sur un nom, ou rends-la blanche. Le vote est secret.' : 'Pose ton bulletin sur un nom, en secret, ou n\'écris rien.', 1155, 302, 20, { plain: 1, color: '#6f6559' });
    // les joueurs : leurs cartes, debout. On vote en posant son bulletin dessus.
    const names = [['rat', 'LE RAT', 'toi'], ['crapaud', 'LE CRAPAUD', 'a voté'], ['hibou', 'LE HIBOU', 'a voté'], ['serpent', 'LE SERPENT', 'réfléchit']];
    names.forEach((n, i) => { const x = 520 + i * 270, w = 210, sel = i === 2, me = i === 0;
      if (sel) K.shape(ctx, K.rnd(540), [[x - 12, 386], [x + w + 12, 386], [x + w + 12, 386 + w * 800 / 512 + 24], [x - 12, 386 + w * 800 / 512 + 24]], YELLOW, 6);
      ctx.save(); if (me && trib) ctx.globalAlpha = 0.45; putCard(ctx, n[0], x, 398, w, (i - 1.5) * 0.012); ctx.restore();
      text(ctx, n[2], x + w / 2, 760, 18, { plain: 1, color: n[2] === 'a voté' ? GREEN : '#6f6559' });
      if (n[2] === 'a voté') { K.blob(ctx, K.rnd(545 + i), x + w - 6, 404, 17, 17, GREEN, 5); K.line(ctx, r, [[x + w - 14, 404], [x + w - 8, 411], [x + w + 2, 395]], 4, CREAM, 0.5); } });
    // mon bulletin, que je tiens : il suit la souris et se pose sur la carte choisie
    ctx.save(); ctx.translate(1168, 598); ctx.rotate(-0.12); K.shape(ctx, r, [[-78, -50], [78, -50], [78, 50], [-78, 50]], CREAM, 5); text(ctx, trib ? 'thé ou café ?' : 'N° 81', 0, -24, 16, { plain: 1 }); K.line(ctx, r, [[-60, -6], [60, -6]], 2, INK, 0.5); text(ctx, trib ? 'Qui ?' : 'Lequel ?', -30, 18, 18, { plain: 1, color: RED }); K.line(ctx, r, [[2, 28], [62, 28]], 2, RED, 0.5); ctx.restore();
    // ne rien écrire : la fente, ou la porte
    K.shape(ctx, r, [[1606, 430], [1846, 430], [1846, 690], [1606, 690]], '#cfc4a8', 6); K.shape(ctx, r, [[1650, 600], [1802, 600], [1802, 616], [1650, 616]], INK, 0);
    text(ctx, trib ? 'FICHE BLANCHE' : 'RIEN À DÉCLARER', 1726, 500, 16, {}); text(ctx, trib ? 'tu n\'accuses personne' : 'tu n\'écris aucun nom', 1726, 536, 16, { plain: 1 });
    // en bas : le compte des bulletins, sans les noms
    text(ctx, 'Bulletins : 3 / 4', 960, 900, 24, {}); for (let i = 0; i < 4; i++) { ctx.save(); ctx.translate(880 + i * 54, 962); ctx.rotate((i - 1.5) * 0.08); K.shape(ctx, K.rnd(560 + i), [[-20, -14], [20, -14], [20, 14], [-20, 14]], i < 3 ? CREAM : '#cfc4a8', 3.5); ctx.restore(); }
  };

  // ---------- maquette : fin de partie, avec les distinctions ----------
  window.drawOverMock = function (ctx, paperImg, v2) {
    const r = K.rnd(571);
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    ctx.save(); ctx.globalAlpha = 0.5; K.shape(ctx, r, [[-10, 866], [1930, 860], [1930, 1090], [-10, 1090]], '#b9ac8f', 5); ctx.restore();
    if (v2) topBar(ctx, { cls: 'rat', hp: 0, hpMax: 70, gold: 61, dime: 24, dimeMax: 36, room: 'couronne', step: 31, chapter: 'VI  ·  SALEM', deck: 22 }); else bannerMock(ctx, r, 'CHAPITRE 6  ·  SALEM', 'FIN');
    text(ctx, 'MELCHISÉDECH L\'EMPORTE', 960, 122, 24, { color: RED, spacing: 5 });
    text(ctx, 'PRÊTRE POUR TOUJOURS', 960, 182, 60, { spacing: 6 });
    text(ctx, 'Les Restes sont tombés. Le Serpent portait Melchisédech. Il s\'assoit. Le pain est servi.', 960, 246, 24, { plain: 1 });
    // celui qui portait Melchisédech : sa carte, frappée d'un tampon
    putCard(ctx, 'serpent', 110, 318, 330, -0.03);
    ctx.save(); ctx.translate(275, 600); ctx.rotate(-0.2); K.shape(ctx, r, [[-170, -40], [170, -40], [170, 40], [-170, 40]], null, 6); ctx.globalAlpha = 0.9; K.shape(ctx, r, [[-164, -34], [164, -34], [164, 34], [-164, 34]], RED, 0); ctx.globalAlpha = 1; text(ctx, 'L\'ORDONNÉ', 0, 2, 40, { color: CREAM, spacing: 5 }); ctx.restore();
    text(ctx, 'Dîme à 24, jamais pris.', 275, 880, 22, { plain: 1, color: RED });
    // les distinctions : une cocarde, un titre, la carte du joueur, un chiffre
    const aw = [['epee', 'LA MAIN LOURDE', 'crapaud', '412', 'dégâts en tout'], ['eclair', 'LE COUP DU SIÈCLE', 'rat', '47', 'd\'un seul geste'], ['etoile', 'LE MOULIN', 'rat', '×9', 'cartes dans le même tour'], ['crane', 'LE DERNIER MOT', 'hibou', '7', 'anges achevés'], ['coeur', 'LE PAILLASSON', 'crapaud', '128', 'PV laissés aux anges']];
    aw.forEach((a, i) => { const x = 640 + i * 250, rr = K.rnd(580 + i);
      // les rubans de la cocarde
      K.shape(ctx, rr, [[x - 30, 378], [x - 6, 378], [x - 14, 446], [x - 26, 432], [x - 40, 444]], RED, 4); K.shape(ctx, rr, [[x + 6, 378], [x + 30, 378], [x + 40, 444], [x + 26, 432], [x + 14, 446]], BLUE, 4);
      K.blob(ctx, rr, x, 356, 50, 50, YELLOW, 5); K.blob(ctx, rr, x, 356, 36, 36, CREAM, 4); glyph(ctx, a[0], x, 356, 0.55, 590 + i);
      text(ctx, a[1], x, 478, 17, {});
      putCard(ctx, a[2], x - 66, 506, 132, (i - 2) * 0.012);
      text(ctx, a[3], x, 752, 44, { color: RED }); text(ctx, a[4], x, 796, 17, { plain: 1 }); });
    // la table
    K.shape(ctx, r, [[620, 884], [1660, 884], [1630, 916], [1660, 948], [620, 948], [650, 916]], CREAM, 5);
    glyph(ctx, 'couronne', 690, 916, 0.42, 601); text(ctx, 'LE MEILLEUR TOUR', 890, 917, 22, { spacing: 3 }); text(ctx, 'la table : 86 dégâts en un seul tour', 1300, 917, 21, { plain: 1 });
    window.inkUI.button(ctx, 1380, 980, 300, 70, 'REJOUER', YELLOW, 161); window.inkUI.button(ctx, 1700, 980, 180, 70, v2 ? 'QUITTER' : 'MENU', CREAM, 162);
    text(ctx, 'Chapitres franchis : 5   ·   Délivrances : 0   ·   Erreurs du tribunal : 1', 760, 1016, 19, { plain: 1, color: '#6f6559' });
  };

  // ---------- maquettes : écran-titre et table (choix des cartes avant de partir) ----------
  window.drawTitleMock = function (ctx, paperImg) {
    const r = K.rnd(611);
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    // à gauche : la chaise haute, et les quatre Restes en éventail derrière elle
    [['rat', -0.2, 150, 330], ['crapaud', -0.09, 300, 286], ['hibou', 0.09, 560, 286], ['serpent', 0.2, 710, 330]].forEach(c => putCard(ctx, c[0], c[2], c[3], 250, c[1]));
    putCard(ctx, 'melchisedech', 368, 196, 380, 0);
    // un fil rouge part de la carte et sort de l'écran : quelqu'un a enquêté ici
    K.line(ctx, r, [[748, 250], [900, 150], [1100, 96], [1300, 60], [1500, 20], [1560, -10]], 3, RED, 1.5); K.blob(ctx, r, 748, 250, 7, 7, RED, 3);
    ctx.save(); ctx.translate(1380, 120); ctx.rotate(0.06); K.shape(ctx, r, [[-130, -30], [130, -30], [130, 30], [-130, 30]], CREAM, 3.5); text(ctx, 'ILS NOUS REGARDENT', 0, 1, 15, {}); ctx.restore();
    // à droite : le titre et le menu
    text(ctx, 'MELCHISEDEC', 1390, 300, 96, { spacing: 10 });
    K.line(ctx, r, [[1040, 366], [1300, 366]], 4, INK, 1); glyph(ctx, 'oeil', 1390, 366, 0.8, 613); K.line(ctx, r, [[1480, 366], [1740, 366]], 4, INK, 1);
    text(ctx, 'Il reste toujours un reste.', 1390, 420, 26, { plain: 1 });
    const U = window.inkUI;
    [['JOUER SEUL', YELLOW, 'avec trois robots'], ['CRÉER UNE TABLE', CREAM, 'tu invites, jusqu\'à 4'], ['REJOINDRE UNE TABLE', CREAM, 'avec un code'], ['RÉGLAGES', CREAM, ''], ['QUITTER', CREAM, '']].forEach((b, i) => {
      const y = 500 + i * 96; U.button(ctx, 1170, y, 440, 74, b[0], b[1], 620 + i); if (b[2]) text(ctx, b[2], 1640, y + 38, 18, { align: 'left', plain: 1, color: '#6f6559' }); });
    text(ctx, 'version de travail', 1820, 1046, 15, { plain: 1, color: '#6f6559' });
  };

  window.drawTableMock = function (ctx, paperImg) {
    const r = K.rnd(631), U = window.inkUI;
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    ctx.save(); ctx.globalAlpha = 0.5; K.shape(ctx, r, [[-10, 846], [1930, 840], [1930, 1090], [-10, 1090]], '#b9ac8f', 5); ctx.restore();
    K.shape(ctx, r, [[-10, -10], [1930, -10], [1930, 74], [-10, 74]], CREAM, 6);
    text(ctx, 'LA TABLE', 40, 36, 24, { align: 'left', spacing: 3 }); text(ctx, 'CODE  K7Q2', 960, 36, 26, { spacing: 6 });
    K.shape(ctx, r, [[1110, 16], [1250, 16], [1250, 58], [1110, 58]], CREAM, 4); text(ctx, 'COPIER', 1180, 38, 17, { spacing: 2 });
    K.shape(ctx, r, [[1770, 14], [1894, 14], [1894, 58], [1770, 58]], CREAM, 4); text(ctx, 'RETOUR', 1832, 37, 16, {});
    text(ctx, 'Choisis ta carte', 960, 124, 34, {}); text(ctx, 'Une carte par joueur. Les places libres sont tenues par des robots.', 960, 166, 20, { plain: 1, color: '#6f6559' });
    const cls = [
      ['rat', 'TOI', YELLOW, 'Babioles', 'Beaucoup de petites cartes à 0.', '70 PV'],
      ['crapaud', 'SAM', CREAM, 'Carapace', 'Empile de l\'Armure, puis frappe avec.', '80 PV'],
      ['hibou', 'LIBRE', null, 'Veille', 'Garde ses cartes pour qu\'elles grandissent.', '72 PV'],
      ['serpent', 'ROBOT', '#cfc4a8', 'Mue', 'Brûle ses cartes pour déclencher ses pouvoirs.', '66 PV'],
    ];
    cls.forEach((c, i) => { const x = 250 + i * 390, w = 270, h = w * 800 / 512, y = 206;
      if (i === 0) K.shape(ctx, K.rnd(640), [[x - 14, y - 14], [x + w + 14, y - 14], [x + w + 14, y + h + 14], [x - 14, y + h + 14]], YELLOW, 6);
      ctx.save(); if (i === 2) ctx.globalAlpha = 0.55; putCard(ctx, c[0], x, y, w, (i - 1.5) * 0.012); ctx.restore();
      // l'étiquette du joueur, épinglée sur la carte
      if (c[2]) { ctx.save(); ctx.translate(x + w / 2, y + h + 6); ctx.rotate((i - 1.5) * -0.02); K.shape(ctx, K.rnd(645 + i), [[-86, -22], [86, -22], [86, 22], [-86, 22]], c[2], 4.5); text(ctx, c[1], 0, 1, 22, { spacing: 4 }); ctx.restore(); }
      else { ctx.save(); ctx.translate(x + w / 2, y + h + 6); K.shape(ctx, K.rnd(645 + i), [[-86, -22], [86, -22], [86, 22], [-86, 22]], null, 3); text(ctx, 'PRENDRE', 0, 1, 20, { spacing: 4 }); ctx.restore(); }
      text(ctx, c[3].toUpperCase() + '  ·  ' + c[5], x + w / 2, y + h + 62, 19, { spacing: 2 }); text(ctx, c[4], x + w / 2, y + h + 92, 17, { plain: 1, max: 340 }); });
    // en bas : la longueur de la partie, et le départ
    [['PARTIE COURTE', '2 chapitres, pour découvrir', true], ['PARTIE COMPLÈTE', '6 chapitres', false]].forEach((t, i) => { const x = 250 + i * 330; K.shape(ctx, K.rnd(650 + i), [[x, 890], [x + 300, 890], [x + 300, 966], [x, 966]], t[2] ? YELLOW : CREAM, 5); text(ctx, t[0], x + 150, 916, 21, { spacing: 2 }); text(ctx, t[1], x + 150, 946, 16, { plain: 1 }); });
    U.button(ctx, 1370, 884, 420, 90, 'LANCER LA PARTIE', YELLOW, 660);
    text(ctx, 'Au départ, l\'une des cartes sera ordonnée en secret. Elle seule le saura.', 960, 1024, 20, { plain: 1, color: RED });
  };

  // ---------- Interface v2 : écran de démarrage, choix de la partie, choix du personnage ----------
  // Construction : une scène plein écran ; le titre en haut, un peu à gauche du milieu ; dessous, une courte liste de mots, sans cadres ;
  // l'entrée survolée est encadrée de deux petits yeux. Les sous-écrans gardent la scène, assombrie, et posent des panneaux debout au milieu.
  // Retour : une languette rouge collée au bord gauche. Valider : une languette verte collée au bord droit.
  function titleScene(ctx, t, opt) {
    const r = K.rnd(905); t = t || 0; opt = opt || {};
    // l'horizon : un trait, quelques hachures
    K.line(ctx, r, [[-10, 902], [600, 898], [1300, 903], [1930, 899]], 4, INK, 1.5);
    K.hatch(ctx, r, 60, 934, 620, 938, 18, 22, 0.5); K.hatch(ctx, r, 1120, 942, 1880, 938, 28, 22, 0.5);
    // très loin à gauche : l'enseigne du Carole, une lettre éteinte
    K.line(ctx, r, [[150, 900], [151, 800]], 3, INK, 0.5); K.shape(ctx, r, [[104, 762], [200, 762], [200, 802], [104, 802]], CREAM, 3);
    'HOTEL'.split('').forEach((ch, i) => text(ctx, ch, 120 + i * 16, 783, 17, { color: i === 3 ? '#c9bea2' : INK }));
    // l'œil, tout en haut : c'est là que mène l'échelle
    for (let i = 0; i < 22; i++) { const a = i / 22 * Math.PI * 2 + 0.07, r0 = 196, r1 = i % 2 ? 220 : 240; K.line(ctx, r, [[1470 + Math.cos(a) * r0 * 1.2, 214 + Math.sin(a) * r0 * 0.74], [1470 + Math.cos(a) * r1 * 1.2, 214 + Math.sin(a) * r1 * 0.74]], 3, INK, 1); }
    K.shape(ctx, r, [[1280, 214], [1366, 132], [1470, 106], [1574, 132], [1660, 214], [1574, 296], [1470, 322], [1366, 296]], CREAM, 9);
    K.blob(ctx, r, 1470, 214, 84, 84, YELLOW, 6); if (!opt.bare) K.blob(ctx, r, 1470, 214, 36, 36, INK, 0);
    // trois traits de nuage
    [[1730, 430, 120], [1150, 540, 90]].forEach(c => { K.line(ctx, r, [[c[0], c[1]], [c[0] + c[2], c[1] - 3]], 3, INK, 1.5); K.line(ctx, r, [[c[0] + 30, c[1] + 14], [c[0] + c[2] * 0.8, c[1] + 12]], 2, INK, 1.5); });
    // l'échelle : du sol jusque dans la pupille
    const L = u => [1392 + (1448 - 1392) * u, 902 + (318 - 902) * u], R = u => [1548 + (1492 - 1548) * u, 902 + (318 - 902) * u];
    K.line(ctx, r, [L(0), L(0.5), L(1)], 7, INK, 1.2); K.line(ctx, r, [R(0), R(0.5), R(1)], 7, INK, 1.2);
    for (let i = 1; i < 19; i++) { const u = 1 - Math.pow(1 - i / 19, 1.25); K.line(ctx, r, [L(u), R(u)], 4.5 - u * 2, INK, 0.8); }
    // un fil rouge part de l'œil ; au bout, une note : quelqu'un a enquêté ici
    K.line(ctx, r, [[1658, 208], [1724, 152], [1796, 118]], 3, RED, 1.5); K.blob(ctx, r, 1796, 118, 7, 7, RED, 3);
    ctx.save(); ctx.translate(1800, 150); ctx.rotate(0.07); K.shape(ctx, r, [[-104, -24], [104, -24], [104, 24], [-104, 24]], CREAM, 3.5); text(ctx, 'ILS NOUS REGARDENT', 0, 1, 14, {}); ctx.restore();
    // les quatre Restes, tout petits, au pied de l'échelle
    if (!opt.bare) [['rat', 1160, -0.03], ['crapaud', 1266, 0.02], ['hibou', 1594, -0.02], ['serpent', 1700, 0.03]].forEach(h => putCard(ctx, h[0], h[1], 902 - 92 * 1.5625, 92, h[2]));
  }
  // Languette collée à un bord de l'écran. side : -1 à gauche (retour), +1 à droite (valider, continuer).
  function edgeTab(ctx, r, side, y, fill, icon, label) {
    const X = v => side < 0 ? v : 1920 - v;
    K.shape(ctx, r, [[X(-10), y - 50], [X(132), y - 50], [X(170), y], [X(132), y + 50], [X(-10), y + 50]], fill, 6);
    if (icon === 'retour') { K.line(ctx, r, [[X(104), y + 18], [X(104), y - 6], [X(52), y - 6]], 8, CREAM, 0.5); K.shape(ctx, r, [[X(58), y - 28], [X(28), y - 6], [X(58), y + 16]], CREAM, 0); }
    else if (icon === 'coche') K.line(ctx, r, [[X(104), y - 2], [X(84), y + 20], [X(40), y - 22]], 9, CREAM, 0.5);
    else { K.line(ctx, r, [[X(108), y], [X(56), y]], 8, CREAM, 0.5); K.shape(ctx, r, [[X(60), y - 22], [X(30), y], [X(60), y + 22]], CREAM, 0); }
    if (label) text(ctx, label, X(74), y + 78, 19, { plain: 1 });
  }
  const MENU2 = ['JOUER SEUL', 'JOUER À PLUSIEURS', 'RÉGLAGES', 'QUITTER'];
  window.drawTitleMock2 = function (ctx, paperImg, opt) {
    opt = opt || {}; const r = K.rnd(911), sel = opt.sel || 0;
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    titleScene(ctx, 0);
    // le titre : en haut, un peu à gauche du milieu
    text(ctx, 'MELCHISEDEC', 660, 330, 100, { spacing: 10 });
    K.line(ctx, r, [[270, 416], [580, 416]], 4, INK, 1); glyph(ctx, 'oeil', 660, 416, 0.8, 613); K.line(ctx, r, [[740, 416], [1050, 416]], 4, INK, 1);
    text(ctx, 'Il reste toujours un reste.', 660, 470, 27, { plain: 1 });
    // le menu : quatre mots, sans cadres. Celui que la souris touche est rouge, entre deux petits yeux.
    MENU2.forEach((m, i) => { const y = 620 + i * 62;
      if (i === sel) { ctx.save(); ctx.font = 'bold 40px ' + SERIF; try { ctx.letterSpacing = '5px'; } catch (e) {} const w = ctx.measureText(m).width; ctx.restore();
        glyph(ctx, 'oeil', 660 - w / 2 - 52, y, 0.46, 915); glyph(ctx, 'oeil', 660 + w / 2 + 52, y, 0.46, 916); text(ctx, m, 660, y, 40, { spacing: 5, color: RED }); }
      else text(ctx, m, 660, y, 34, { spacing: 4 }); });
    // en haut à gauche : qui joue. En haut à droite : la version.
    classBadge(ctx, r, 'rat', 46, 44, 1.2); text(ctx, 'TON PSEUDO', 78, 45, 21, { align: 'left', spacing: 2 });
    text(ctx, 'version de travail', 1880, 1050, 15, { plain: 1, color: '#6f6559', align: 'right' });
  };
  function veil(ctx, a) { ctx.save(); ctx.globalAlpha = a; ctx.fillStyle = NIGHT_UI; ctx.fillRect(0, 0, 1920, 1080); ctx.restore(); }
  // Sous-écran : la scène assombrie, des panneaux debout. mode 'partie' (courte ou complète) ou 'table' (créer ou rejoindre).
  window.drawModeMock = function (ctx, paperImg, mode) {
    const r = K.rnd(921);
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    titleScene(ctx, 0); veil(ctx, 0.7);
    const P = mode === 'table'
      ? [['CRÉER UNE TABLE', 'Tu reçois un code à donner aux autres. Les places vides sont tenues par des robots.', 'creer'], ['REJOINDRE UNE TABLE', 'Tape le code que l\'on t\'a donné.', 'rejoindre']]
      : [['PARTIE COURTE', 'Deux chapitres : L\'Échelle, puis Salem. Pour découvrir.', 2], ['PARTIE COMPLÈTE', 'Six chapitres, de L\'Échelle jusqu\'au Trône.', 6]];
    P.forEach((p, i) => { const x = 540 + i * 460, hi = i === 0, y = hi ? 206 : 222, w = 380, h = 620, rr = K.rnd(925 + i);
      if (hi) K.shape(ctx, rr, [[x - 12, y - 12], [x + w + 12, y - 12], [x + w + 12, y + h + 12], [x - 12, y + h + 12]], YELLOW, 6);
      K.shape(ctx, rr, [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], hi ? CREAM : '#d9cfb4', 6);
      text(ctx, p[0], x + w / 2, y + 58, 28, { spacing: 3, max: 330 });
      K.shape(ctx, rr, [[x + 40, y + 104], [x + w - 40, y + 104], [x + w - 40, y + 384], [x + 40, y + 384]], '#e6dcc0', 4);
      if (typeof p[2] === 'number') { // les étapes : une échelle de points, un œil tout en haut
        const n = p[2]; for (let k = 0; k < n; k++) { const u = n === 1 ? 0 : k / (n - 1), px = x + 110 + 160 * u, py = y + 350 - 170 * u; if (k < n - 1) { const u2 = (k + 1) / (n - 1), qx = x + 110 + 160 * u2, qy = y + 350 - 170 * u2; for (let d = 1; d < 4; d++) K.blob(ctx, rr, px + (qx - px) * d / 4, py + (qy - py) * d / 4, 2.4, 2.4, INK, 0); } K.blob(ctx, rr, px, py, 13, 13, k === 0 ? YELLOW : CREAM, 4); }
        glyph(ctx, 'oeil', x + 270, y + 142, 0.5, 930 + i); }
      else if (p[2] === 'creer') { [-1, 0, 1, 2].forEach(k => { ctx.save(); ctx.translate(x + 162 + k * 38, y + 250); ctx.rotate(k * 0.1 - 0.05); K.shape(ctx, rr, [[-34, -54], [34, -54], [34, 54], [-34, 54]], CREAM, 4); classSign(ctx, rr, ['rat', 'crapaud', 'hibou', 'serpent'][k + 1], 0, 0, 1.3); ctx.restore(); }); }
      else { K.shape(ctx, rr, [[x + 80, y + 206], [x + w - 80, y + 206], [x + w - 80, y + 282], [x + 80, y + 282]], CREAM, 4); text(ctx, 'K 7 Q _', x + w / 2, y + 245, 38, { spacing: 4 }); }
      ctx.save(); ctx.fillStyle = INK; wrap(ctx, p[1], x + w / 2, y + 486, 23, 310, 32); ctx.restore(); });
    edgeTab(ctx, r, -1, 800, RED, 'retour');
  };
  // Choix du personnage. La carte du héros, en très grand, à droite ; sa fiche sur un panneau sombre à gauche ;
  // les quatre vignettes en bas au milieu ; retour à gauche, prêt à droite. Le fond prend la couleur de la classe, en lavis léger.
  const HEROES = {
    rat: ['LE RAT', 70, 'Le bouffon. Beaucoup de petites cartes', 'qui ne coûtent rien.', 'Babioles', 'Chaque Babiole jouée prépare la suivante.'],
    crapaud: ['LE CRAPAUD', 80, 'Le guerrier. Il encaisse,', 'puis il rend tout d\'un seul coup.', 'Carapace', 'Son Armure sert aussi à frapper.'],
    hibou: ['LE HIBOU', 72, 'Le prêtre. Il garde ses cartes', 'pour qu\'elles grandissent.', 'Veille', 'Une carte gardée devient plus forte.'],
    serpent: ['LE SERPENT', 66, 'Le mage. Il brûle ses cartes', 'pour déclencher ses pouvoirs.', 'Mue', 'Une carte muée réveille ses pouvoirs.'] };
  function heroWash(ctx, cls) {
    const r = K.rnd(941); ctx.save(); ctx.globalAlpha = 0.2;
    K.shape(ctx, r, [[760, -20], [1940, -20], [1940, 1100], [1040, 1100], [900, 700]], CLASS[cls], 0);
    ctx.globalAlpha = 0.12; K.shape(ctx, r, [[-20, 760], [900, 700], [1040, 1100], [-20, 1100]], CLASS[cls], 0); ctx.restore();
  }
  function heroTile(ctx, r, cls, x, y, w, h, state, tag, tagFill) {
    const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(cls, one.getContext('2d'), 'idle', 0.3, 0, 0);
    if (state === 'moi') K.shape(ctx, r, [[x - w / 2 - 10, y - h / 2 - 10], [x + w / 2 + 10, y - h / 2 - 10], [x + w / 2 + 10, y + h / 2 + 10], [x - w / 2 - 10, y + h / 2 + 10]], YELLOW, 5);
    ctx.fillStyle = CREAM; ctx.fillRect(x - w / 2, y - h / 2, w, h);
    ctx.save(); if (state === 'pris') ctx.globalAlpha = 0.4; ctx.drawImage(one, 76, 150, 360, 360 * h / w, x - w / 2, y - h / 2, w, h); ctx.restore();
    K.shape(ctx, r, [[x - w / 2, y - h / 2], [x + w / 2, y - h / 2], [x + w / 2, y + h / 2], [x - w / 2, y + h / 2]], null, 5);
    if (tag) { K.shape(ctx, r, [[x - w / 2 - 6, y + h / 2 - 12], [x + w / 2 + 6, y + h / 2 - 12], [x + w / 2 + 6, y + h / 2 + 18], [x - w / 2 - 6, y + h / 2 + 18]], tagFill || CREAM, 3.5); text(ctx, tag, x, y + h / 2 + 4, 16, { spacing: 2 }); }
  }
  window.drawHeroMock = function (ctx, paperImg, cls, opt) {
    cls = cls || 'rat'; opt = opt || {}; const r = K.rnd(951), H = HEROES[cls];
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    heroWash(ctx, cls);
    // le héros : sa carte, en très grand
    putCard(ctx, cls, 1176, 74, 548, 0.03);
    // sa fiche : un panneau sombre, à gauche
    ctx.save(); ctx.globalAlpha = 0.9; K.shape(ctx, r, [[150, 286], [910, 280], [916, 690], [146, 696]], NIGHT_UI, 0); ctx.restore();
    text(ctx, H[0], 200, 366, 78, { align: 'left', color: YELLOW, spacing: 4 });
    glyph(ctx, 'coeur', 218, 446, 0.4, 953); text(ctx, H[1] + '/' + H[1], 246, 447, 27, { align: 'left', color: '#e8573f' });
    K.blob(ctx, r, 398, 446, 15, 15, YELLOW, 3.5); text(ctx, '15', 424, 447, 27, { align: 'left', color: YELLOW });
    text(ctx, H[2], 200, 508, 25, { align: 'left', plain: 1, color: CREAM }); text(ctx, H[3], 200, 544, 25, { align: 'left', plain: 1, color: CREAM });
    classBadge(ctx, r, cls, 228, 626, 1.7); text(ctx, H[4], 276, 610, 25, { align: 'left', color: YELLOW }); text(ctx, H[5], 276, 644, 21, { align: 'left', plain: 1, color: CREAM });
    // les quatre vignettes, en bas au milieu. Une vignette prise par un autre porte son nom.
    const others = ['rat', 'crapaud', 'hibou', 'serpent'].filter(c => c !== cls), sam = others.indexOf('crapaud') >= 0 ? 'crapaud' : others[0], robot = others.filter(c => c !== sam).pop();
    const who = {}; who[cls] = ['moi', 'TOI', YELLOW]; who[sam] = ['pris', 'SAM', CREAM]; who[robot] = ['pris', 'ROBOT', '#cfc4a8'];
    ['rat', 'crapaud', 'hibou', 'serpent'].forEach((c, i) => { const w = who[c] || ['libre', null, null], me = w[0] === 'moi'; heroTile(ctx, K.rnd(960 + i), c, 700 + i * 136, me ? 912 : 926, 112, 140, w[0], w[1], w[2]); });
    // en haut à gauche : la table (code, qui est là, qui est prêt)
    if (!opt.solo) {
      text(ctx, 'TABLE', 44, 44, 20, { align: 'left', spacing: 3 }); K.shape(ctx, r, [[148, 22], [280, 22], [280, 66], [148, 66]], CREAM, 4); text(ctx, 'K7Q2', 214, 45, 24, { spacing: 4 }); text(ctx, 'copier', 300, 46, 18, { align: 'left', plain: 1 });
      [[cls, 'TOI', 'choisit'], [sam, 'SAM', 'prêt'], [null, 'LÉA', 'choisit'], [robot, 'ROBOT', 'prêt']].forEach((m, i) => { const y = 108 + i * 42;
        if (m[0]) classBadge(ctx, r, m[0], 56, y, 1.05); else { K.blob(ctx, r, 56, y, 19, 19, CREAM, 3.5); text(ctx, '?', 56, y + 1, 22); }
        text(ctx, m[1], 90, y + 1, 20, { align: 'left', spacing: 2 });
        if (m[2] === 'prêt') { K.blob(ctx, r, 210, y, 11, 11, GREEN, 3); K.line(ctx, r, [[204, y], [208, y + 5], [216, y - 6]], 3, CREAM, 0.2); } else text(ctx, '…', 210, y - 4, 24, { plain: 1 }); });
    }
    edgeTab(ctx, r, -1, 800, RED, 'retour'); edgeTab(ctx, r, 1, 800, GREEN, 'coche', 'prêt');
    text(ctx, 'Au départ, l\'une des cartes sera ordonnée en secret. Elle seule le saura.', 904, 1052, 19, { plain: 1, color: RED });
  };

  // ---------- Interface v2 : événement, tribunal, Carole Hotel, carte du chapitre ----------
  const MATES2 = [{ cls: 'crapaud', hp: 79, hpMax: 80, ready: true }, { cls: 'hibou', hp: 61, hpMax: 72, ready: true }, { cls: 'serpent', hp: 29, hpMax: 66 }];
  function optionBar(ctx, r, x, y, w, h, title, sub, o) {
    o = o || {}; const pts = [[x + 16, y], [x + w - 16, y], [x + w, y + h / 2], [x + w - 16, y + h], [x + 16, y + h], [x, y + h / 2]];
    if (o.mine) K.shape(ctx, r, [[x + 10, y - 8], [x + w - 10, y - 8], [x + w + 12, y + h / 2], [x + w - 10, y + h + 8], [x + 10, y + h + 8], [x - 12, y + h / 2]], YELLOW, 4);
    ctx.save(); if (o.off) ctx.globalAlpha = 0.45; K.shape(ctx, r, pts, o.hover ? '#45424d' : '#2c2a33', 5);
    const tx = x + (o.cls ? 104 : 44); if (o.cls) classBadge(ctx, r, o.cls, x + 58, y + h / 2, 1.5);
    if (sub) { text(ctx, title, tx, y + h / 2 - 16, 26, { align: 'left', color: YELLOW, spacing: 1 }); text(ctx, sub, tx, y + h / 2 + 19, 20, { align: 'left', plain: 1, color: CREAM, max: w - (tx - x) - 120 }); }
    else text(ctx, title, tx, y + h / 2 + 1, 26, { align: 'left', color: YELLOW, spacing: 1 });
    ctx.restore();
    if (o.mine) { ctx.save(); ctx.translate(x + w - 70, y + h / 2); ctx.rotate(-0.1); K.shape(ctx, r, [[-30, -20], [30, -20], [30, 20], [-30, 20]], CREAM, 3.5); K.line(ctx, r, [[-18, -4], [18, -4]], 2, INK, 0.5); K.line(ctx, r, [[-18, 6], [8, 6]], 2, RED, 0.5); ctx.restore(); }
    (o.votes || []).forEach((c, i) => classBadge(ctx, r, c, x + w - 70 - i * 44, y + h / 2, 1.05));
  }
  function ballotCount(ctx, r, x, y, label, n, of) {
    text(ctx, label, x, y, 19, { spacing: 4, color: '#6f6559' });
    for (let i = 0; i < of; i++) { ctx.save(); ctx.translate(x - (of - 1) * 22 + i * 44, y + 38); ctx.rotate((i - 1.5) * 0.08); K.shape(ctx, K.rnd(560 + i), [[-16, -11], [16, -11], [16, 11], [-16, 11]], i < n ? CREAM : '#cfc4a8', 3); ctx.restore(); }
  }
  function vocalRibbon(ctx, r, secs) { K.shape(ctx, r, [[730, 84], [1190, 84], [1170, 108], [1190, 132], [730, 132], [750, 108]], RED, 5); text(ctx, 'VOCAL OUVERT', 930, 109, 22, { color: CREAM, spacing: 4 }); text(ctx, secs, 1120, 109, 22, { color: CREAM }); }
  // Événement : la grande image à gauche, le titre et le texte à droite, les choix en larges barres sombres. mode 'evenement' ou 'tribunal'.
  window.drawEventMock2 = function (ctx, paperImg, mode) {
    const r = K.rnd(971), trib = mode === 'tribunal';
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    topBar(ctx, { cls: 'rat', hp: 54, hpMax: 70, gold: 15, dime: 10, dimeMax: 36, room: trib ? 'oeil' : 'inconnu', step: trib ? 9 : 4, chapter: trib ? 'III  ·  LE JARDIN  ·  CAROLE HOTEL' : 'III  ·  LE JARDIN', deck: 14, mates: MATES2 });
    putCard(ctx, trib ? 'taupe' : mode === 'fez' ? 'evt_fez' : 'evt_balance', 340, 170, 500, -0.015);
    if (mode === 'fez') {
      // Le Fez : on désigne à patte levée qui le porte ; les écussons des votants se posent sur la barre du joueur qu'ils nomment
      vocalRibbon(ctx, r, '0:41');
      text(ctx, 'LE FEZ', 1310, 196, 50, { color: RED, spacing: 6 });
      ['Un portemanteau, tout seul, au milieu du chemin. Dessus, un fez rouge', 'à gland noir. Dans la coiffe, une étiquette cousue :', '« Ne se prête pas. Ne se rend pas. »'].forEach((l, i) => text(ctx, l, 1310, 262 + i * 36, 24, { plain: 1 }));
      ballotCount(ctx, r, 1310, 384, 'À PATTE LEVÉE  ·  2 / 4', 2, 4);
      [['rat', 'LE RAT', 'c\'est toi', { hover: true }], ['crapaud', 'LE CRAPAUD', 'Sam', { votes: ['crapaud'] }], ['hibou', 'LE HIBOU', 'Léa', { votes: ['hibou'] }], ['serpent', 'LE SERPENT', 'robot', {}]].forEach((o, i) => optionBar(ctx, K.rnd(975 + i), 910, 462 + i * 108, 800, 92, o[1], o[2], Object.assign({ cls: o[0] }, o[3])));
      ['Le désigné porte le fez jusqu\'au combat final.', 'Ce jour-là, le fez aide le camp de celui qui le porte.'].forEach((l, i) => text(ctx, l, 1310, 918 + i * 28, 20, { plain: 1, color: '#6f6559' }));
    } else if (trib) {
      vocalRibbon(ctx, r, '0:29');
      text(ctx, 'LE TRIBUNAL', 1310, 196, 50, { color: RED, spacing: 6 });
      text(ctx, 'Qui Melchisédech habite-t-il ?', 1310, 264, 27, { plain: 1 });
      text(ctx, 'Une fiche glissée sous la porte. La Taupe compte au toucher.', 1310, 302, 22, { plain: 1, color: '#6f6559' });
      ballotCount(ctx, r, 1310, 356, 'VOTE SECRET  ·  3 / 4', 3, 4);
      [['rat', 'LE RAT', 'c\'est toi', { off: true }], ['crapaud', 'LE CRAPAUD', 'Sam', {}], ['hibou', 'LE HIBOU', 'Léa', { mine: true }], ['serpent', 'LE SERPENT', 'robot', { hover: true }]].forEach((o, i) => optionBar(ctx, K.rnd(975 + i), 910, 436 + i * 108, 800, 92, o[1], o[2], Object.assign({ cls: o[0] }, o[3])));
      optionBar(ctx, K.rnd(979), 910, 436 + 4 * 108 + 12, 800, 92, 'FICHE BLANCHE', 'Tu n\'accuses personne.', {});
    } else {
      text(ctx, 'LA BALANCE', 1310, 196, 50, { color: RED, spacing: 6 });
      ['Une balance plus grande que vous. Deux plateaux vides.', 'Un écriteau : « Posez un caillou. Un seul. »'].forEach((l, i) => text(ctx, l, 1310, 276 + i * 40, 26, { plain: 1 }));
      ballotCount(ctx, r, 1310, 404, 'VOTE SECRET  ·  3 / 4', 3, 4);
      optionBar(ctx, K.rnd(975), 910, 500, 800, 110, 'Plateau de gauche', 'Tout le monde récupère 8 PV.', { mine: true });
      optionBar(ctx, K.rnd(976), 910, 634, 800, 110, 'Plateau de droite', 'Tout le monde améliore une carte et perd 4 PV max.', { hover: true });
      text(ctx, 'En cas d\'égalité, le sort décide.', 1310, 800, 20, { plain: 1, color: '#6f6559' });
    }
  };
  // « Tu es possédé » : même construction que l'événement, sur la scène assombrie. La carte du Possédé à gauche, le texte à droite, la languette verte pour accepter.
  window.drawPossessedMock = function (ctx, paperImg) {
    const r = K.rnd(991);
    window.drawTitleMock2 && titleScene(ctx, 0, { bare: true });
    veil(ctx, 0.9);
    putCard(ctx, 'possede', 340, 170, 500, -0.015);
    K.shape(ctx, r, [[930, 150], [1690, 150], [1664, 196], [1690, 242], [930, 242], [956, 196]], RED, 6);
    text(ctx, 'LE SORT EST TOMBÉ SUR TOI', 1310, 197, 32, { color: CREAM, spacing: 4 });
    ['Tu es prêtre pour toujours,', 'selon l\'ordre de Melchisédech.'].forEach((l, i) => text(ctx, l, 1310, 330 + i * 46, 32, { plain: 1, color: CREAM }));
    K.line(ctx, r, [[1110, 440], [1510, 440]], 3, '#6f6559', 0.6);
    [['oeil', 'Personne d\'autre ne le sait.'], ['crane', 'Fais tomber la table sans te faire prendre au tribunal.'], ['couronne', 'Au combat final, c\'est toi qui tiendras Melchisédech.']].forEach((l, i) => {
      glyph(ctx, l[0], 970, 520 + i * 84, 0.5, 993 + i); text(ctx, l[1], 1012, 521 + i * 84, 25, { plain: 1, color: CREAM, align: 'left' });
    });
    text(ctx, 'Ton onglet secret s\'ouvre en haut à droite : la Dîme, ta boutique, tes voix.', 1310, 800, 21, { plain: 1, color: '#b8ad94' });
    edgeTab(ctx, r, 1, 950, GREEN, 'coche'); text(ctx, 'j\'accepte', 1846, 1027, 20, { plain: 1, color: CREAM });
  };
  // Carole Hotel : une scène, comme un combat sans ennemis. On clique sur la Taupe (amélioration) ou sur le Colporteur (comptoir) ; la flèche du bord droit repart.
  const DECK2 = [
    { cls: 'rat', cost: 1, title: 'Pickpocket', type: 'Attaque', glyph: 'main', text: '6 dégâts.' }, { cls: 'rat', cost: 1, title: 'Pickpocket', type: 'Attaque', glyph: 'main', text: '6 dégâts.' },
    { cls: 'rat', cost: 1, title: 'Esquive', type: 'Parade', glyph: 'bouclier', text: '5 Armure.' }, { cls: 'rat', cost: 1, title: 'Esquive', type: 'Parade', glyph: 'bouclier', text: '5 Armure.' },
    { cls: 'rat', cost: 0, title: 'Babiole', type: 'Attaque', glyph: 'epee', text: '4 dégâts. Mue.' }, { cls: 'rat', cost: 1, title: 'Croc-en-jambe', type: 'Attaque', glyph: 'croc', text: '6 dégâts. La cible perd 2 de force.' },
    { cls: 'rat', cost: 2, title: 'Pétard', type: 'Ruse', glyph: 'flamme', text: '7 dégâts à TOUS les ennemis.' }, { cls: 'rat', cost: 1, title: 'Esquive', type: 'Parade', glyph: 'bouclier', text: '5 Armure.' },
    { cls: 'neutre', cost: 2, title: 'Vieille relique', type: 'Pouvoir', glyph: 'couronne', text: 'Au début de ton tour, 2 Armure.' }, { cls: 'rat', cost: 1, title: 'Pickpocket', type: 'Attaque', glyph: 'main', text: '6 dégâts.' },
    { cls: 'rat', cost: 0, title: 'Babiole', type: 'Attaque', glyph: 'epee', text: '4 dégâts. Mue.' }, { cls: 'rat', cost: 1, title: 'Esquive', type: 'Parade', glyph: 'bouclier', text: '5 Armure.' } ];
  function signAbove(ctx, r, x, y, label, sub, fill) {
    ctx.save(); ctx.font = 'bold 22px ' + SERIF; try { ctx.letterSpacing = '3px'; } catch (e) {} const w = ctx.measureText(label).width / 2 + 26; ctx.restore();
    K.shape(ctx, r, [[x - w, y - 26], [x + w, y - 26], [x + w, y + 26], [x + 14, y + 26], [x, y + 44], [x - 14, y + 26], [x - w, y + 26]], fill || CREAM, 5); text(ctx, label, x, y + 1, 22, { spacing: 3 });
    if (sub) { ctx.save(); ctx.translate(x + w - 6, y - 28); ctx.rotate(0.12); K.shape(ctx, r, [[-44, -15], [44, -15], [44, 15], [-44, 15]], YELLOW, 3.5); text(ctx, sub, 0, 1, 16, {}); ctx.restore(); }
  }
  window.drawHotelMock2 = function (ctx, paperImg, view) {
    const r = K.rnd(981);
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    // le hall : un papier peint à rayures pâles, la ligne du sol (plus bas qu'au combat : ici, pas de main), l'enseigne
    const G = 812;
    ctx.save(); ctx.globalAlpha = 0.06; for (let x = 30; x < 1920; x += 70) K.line(ctx, r, [[x, 80], [x + 4, G - 4]], 14, RED, 2); ctx.restore();
    K.line(ctx, r, [[40, G], [900, G - 3], [1880, G + 1]], 4, INK, 1.5); K.hatch(ctx, r, 60, G + 76, 1700, G + 78, 52, 20, 0.5);
    ctx.save(); const g = ctx.createLinearGradient(0, G + 20, 0, 1080); g.addColorStop(0, 'rgba(29,26,35,0)'); g.addColorStop(1, 'rgba(29,26,35,0.3)'); ctx.fillStyle = g; ctx.fillRect(0, G + 20, 1920, 1080 - G); ctx.restore();
    K.line(ctx, r, [[790, 62], [790, 104]], 3, INK, 0.5); K.line(ctx, r, [[1130, 62], [1130, 104]], 3, INK, 0.5);
    K.shape(ctx, r, [[726, 102], [1194, 102], [1194, 172], [726, 172]], CREAM, 6); 'CAROLE HOTEL'.split('').forEach((ch, i) => text(ctx, ch, 766 + i * 35.5, 138, 36, { color: i === 4 ? '#c9bea2' : INK }));
    topBar(ctx, { cls: 'rat', hp: 70, hpMax: 70, gold: 45, dime: 10, dimeMax: 36, room: 'coeur', step: 5, chapter: 'III  ·  LE JARDIN  ·  CAROLE HOTEL', deck: 14, mates: [{ cls: 'crapaud', hp: 80, hpMax: 80 }, { cls: 'hibou', hp: 72, hpMax: 72, ready: true }, { cls: 'serpent', hp: 50, hpMax: 66 }] });
    // les héros : comme au combat, debout à gauche. Ils ont dormi.
    [['crapaud', 96, 180, -0.02, 80, 80], ['hibou', 262, 180, 0.015, 72, 72], ['serpent', 428, 180, -0.01, 50, 66]].forEach((h, i) => { putCard(ctx, h[0], h[1], G - 4 - h[2] * 1.5625, h[2], h[3]); thinBar(ctx, K.rnd(810 + i), h[1] + 22, G + 12, 136, h[4], h[5], 0); });
    putCard(ctx, 'rat', 596, G - 4 - 232 * 1.5625, 232, 0.01); thinBar(ctx, K.rnd(815), 626, G + 12, 180, 70, 70, 0);
    text(ctx, '+16 PV', 712, G - 396, 34, { color: GREEN });
    // la Taupe et le Colporteur : deux cartes debout, à droite. Ce sont eux, les boutons.
    putCard(ctx, 'taupe', 1000, G - 4 - 290 * 1.5625, 290, -0.01); putCard(ctx, 'colporteur', 1400, G - 4 - 290 * 1.5625, 290, 0.012);
    signAbove(ctx, r, 1145, G - 510, 'AMÉLIORER UNE CARTE', 'offert'); signAbove(ctx, r, 1545, G - 510, 'LE COMPTOIR');
    text(ctx, '« Tu as dormi. »', 1145, G + 40, 22, { plain: 1 }); text(ctx, '« Tout a un prix. »', 1545, G + 40, 22, { plain: 1 });
    edgeTab(ctx, r, 1, 950, RED, 'suite', 'repartir');
    if (view === 'hall' || !view) return;
    veil(ctx, 0.88);
    topBar(ctx, { cls: 'rat', hp: 70, hpMax: 70, gold: 45, dime: 10, dimeMax: 36, room: 'coeur', step: 5, chapter: 'III  ·  LE JARDIN  ·  CAROLE HOTEL', deck: 14 });
    if (view === 'comptoir') {
      K.shape(ctx, r, [[700, 100], [1220, 100], [1196, 132], [1220, 164], [700, 164], [724, 132]], CREAM, 5); text(ctx, 'LE COMPTOIR', 960, 133, 28, { spacing: 6 });
      const shop = [[{ cls: 'rat', cost: 1, title: 'Babioles aiguisées', type: 'Pouvoir', glyph: 'epee', text: 'Tes Babioles font 3 dégâts de plus.' }, 55], [{ cls: 'rat', cost: 2, title: 'Pétard', type: 'Ruse', glyph: 'flamme', text: '7 dégâts à TOUS les ennemis.' }, 30], [{ cls: 'rat', cost: 1, title: 'Poignée de babioles', type: 'Ruse', glyph: 'main', text: 'Ajoute 3 Babioles à ta main. Mue.' }, 30], [{ cls: 'neutre', cost: 1, title: 'Bout de ficelle', type: 'Ruse', glyph: 'etoile', text: 'Pioche 2 cartes.' }, 40]];
      shop.forEach((it, i) => { const x = 330 + i * 270, hi = i === 2; putFace(ctx, it[0], x - (hi ? 12 : 0), hi ? 216 : 236, hi ? 244 : 220, (i - 1.5) * 0.012, 30 + i, hi); priceTag(ctx, r, x + 110, 622, it[1], it[1] <= 45); });
      // les services : deux tampons de mention, la corbeille
      [['MARQUÉE', 45, 1500], ['VORACE', 45, 1680]].forEach(m => { K.blob(ctx, r, m[2], 330, 70, 70, CREAM, 5); K.ring(ctx, r, m[2], 330, 62, 62, 56, 56, RED, 2); text(ctx, 'mention', m[2], 310, 15, { plain: 1, color: RED }); text(ctx, m[0], m[2], 336, 17, { color: RED }); priceTag(ctx, r, m[2], 430, m[1], true); });
      K.shape(ctx, r, [[1536, 500], [1644, 500], [1630, 610], [1550, 610]], '#cfc4a8', 5); text(ctx, 'OUBLIER', 1590, 540, 15, {}); text(ctx, 'une carte', 1590, 566, 15, { plain: 1 }); priceTag(ctx, r, 1590, 652, 40, true);
      text(ctx, 'Étiquette grise : il te manque des pièces.', 960, 720, 20, { plain: 1, color: CREAM });
      text(ctx, 'Survole un article pour le lire en grand. Clique pour acheter.', 960, 756, 20, { plain: 1, color: CREAM });
    } else {
      K.shape(ctx, r, [[560, 100], [1360, 100], [1336, 132], [1360, 164], [560, 164], [584, 132]], CREAM, 5); text(ctx, 'UNE AMÉLIORATION OFFERTE', 960, 133, 26, { spacing: 5 });
      DECK2.forEach((d, i) => { const col = i % 6, row = Math.floor(i / 6), sel = i === 6; putFace(ctx, d, 150 + col * 178, 214 + row * 290 - (sel ? 8 : 0), 160, 0, 20 + i, sel); });
      text(ctx, 'Clique la carte à améliorer.', 684, 812, 21, { plain: 1, color: CREAM });
      // à droite : avant, après
      putFace(ctx, DECK2[6], 1260, 250, 230, -0.02, 26); K.line(ctx, r, [[1508, 430], [1560, 430]], 7, CREAM, 1); K.shape(ctx, r, [[1556, 410], [1590, 430], [1556, 450]], CREAM, 0);
      putFace(ctx, { cls: 'rat', cost: 2, title: 'Pétard +', type: 'Ruse', glyph: 'flamme', text: '10 dégâts à TOUS les ennemis.' }, 1610, 250, 230, 0.02, 27);
      text(ctx, 'avant', 1375, 640, 20, { plain: 1, color: CREAM }); text(ctx, 'après', 1725, 640, 20, { plain: 1, color: YELLOW });
      window.inkUI.button(ctx, 1400, 700, 300, 76, 'AMÉLIORER', YELLOW, 161);
    }
    edgeTab(ctx, r, -1, 950, RED, 'retour');
  };
  // Carte du chapitre : une feuille au milieu, on monte du bas vers le haut ; les étapes sont de petites icônes sans étiquette, la légende est à droite.
  // Les tracés des joueurs sur la carte : un trait de craie grasse, à la couleur de la classe (le jaune du Hibou est foncé pour se lire sur le papier).
  const TRACE = { rat: RED, crapaud: GREEN, hibou: '#d49a16', serpent: BLUE, poisson: TEAL, chien: SIENNA };
  function crayon(ctx, seed, pts, color, w) {
    const rr = K.rnd(seed), P = [], cr = (a, b, c, d, t) => 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    for (let i = 0; i < pts.length - 1; i++) { const p0 = pts[Math.max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.min(pts.length - 1, i + 2)], n = Math.max(2, Math.round(Math.hypot(p2[0] - p1[0], p2[1] - p1[1]) / 4));
      for (let k = 0; k < n; k++) P.push([cr(p0[0], p1[0], p2[0], p3[0], k / n), cr(p0[1], p1[1], p2[1], p3[1], k / n)]); }
    P.push(pts[pts.length - 1]);
    ctx.save(); ctx.fillStyle = color; ctx.globalAlpha = 0.82;
    P.forEach(q => { if (rr() < 0.04) return; const k = w / 2 * (0.78 + rr() * 0.44); ctx.beginPath(); ctx.ellipse(q[0] + (rr() - 0.5) * 2.4, q[1] + (rr() - 0.5) * 2.4, k, k, 0, 0, 7); ctx.fill(); });
    ctx.restore();
  }
  function crayonArrow(ctx, seed, a, b, color, w) { const an = Math.atan2(b[1] - a[1], b[0] - a[0]); [0.5, -0.5].forEach((d, i) => crayon(ctx, seed + i, [b, [b[0] - 26 * Math.cos(an + d), b[1] - 26 * Math.sin(an + d)]], color, w)); }
  window.drawMapMock2 = function (ctx, paperImg, place, opt) {
    place = place || 'jardin'; const r = K.rnd(991);
    const CH = { echelle: ['I', 'L\'ÉCHELLE', 'LA FABRIQUE DE NUAGES'], firmament: ['II', 'LE FIRMAMENT', 'LE MUR DE GLACE'], jardin: ['III', 'LE JARDIN', 'AGARTHA'], mer: ['IV', 'LA MER DE VERRE', 'LE TRIANGLE'], cite: ['V', 'LA CITÉ AUX DOUZE PORTES', 'LA TREIZIÈME PORTE'], salem: ['VI', 'SALEM', 'LE HANGAR'] }[place];
    if (paperImg) ctx.drawImage(paperImg, 0, 0, 1920, 1080);
    veil(ctx, 0.16);
    // la feuille
    const SH = [[352, 92], [960, 86], [1568, 94], [1574, 560], [1566, 1064], [960, 1070], [356, 1062], [346, 560]];
    ctx.save(); ctx.globalAlpha = 0.3; ctx.fillStyle = INK; ctx.fillRect(362, 104, 1220, 976); ctx.restore();
    K.shape(ctx, r, SH, '#f1e8cf', 6);
    ctx.save(); ctx.beginPath(); ctx.rect(356, 96, 1208, 962); ctx.clip(); ctx.globalAlpha = 0.5; ctx.translate(960 - 1920 * 0.45 + 250, 96); ctx.scale(0.9, 0.9); chapterDecor(ctx, place, 0.2, 0); ctx.restore();
    topBar(ctx, { cls: 'rat', hp: 54, hpMax: 70, gold: 15, dime: 10, dimeMax: 36, room: 'fleche', step: 2, chapter: CH[0] + '  ·  ' + CH[1], deck: 14, mates: [{ cls: 'crapaud', hp: 79, hpMax: 80, ready: true }, { cls: 'hibou', hp: 61, hpMax: 72, ready: true }, { cls: 'serpent', hp: 29, hpMax: 66 }] });
    // les étapes : du départ (en bas) au gardien (en haut)
    const rows = [['depart'], ['combat', 'combat'], ['inconnu', 'combat', 'hotel'], ['elite', 'inconnu'], ['hotel', 'combat', 'inconnu'], ['boss']];
    const pos = (i, j) => { const n = rows[i].length; return [850 + (j - (n - 1) / 2) * 280 + (i % 2 ? 26 : -18), 990 - i * 158 - (i === 5 ? 14 : 0)]; };
    const links = [[0, 0, 1, 0], [0, 0, 1, 1], [1, 0, 2, 0], [1, 0, 2, 1], [1, 1, 2, 1], [1, 1, 2, 2], [2, 0, 3, 0], [2, 1, 3, 0], [2, 1, 3, 1], [2, 2, 3, 1], [3, 0, 4, 0], [3, 0, 4, 1], [3, 1, 4, 1], [3, 1, 4, 2], [4, 0, 5, 0], [4, 1, 5, 0], [4, 2, 5, 0]];
    const done = { '0,0,1,0': 1 }, open = { '1,0,2,0': 1, '1,0,2,1': 1 };
    links.forEach(l => { const a = pos(l[0], l[1]), b = pos(l[2], l[3]), key = l.join(','), n = Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 24);
      for (let k = 2; k < n - 1; k++) { const u = k / n, x = a[0] + (b[0] - a[0]) * u, y = a[1] + (b[1] - a[1]) * u; if (done[key]) K.blob(ctx, r, x, y, 6, 6, RED, 2.5); else if (open[key]) K.blob(ctx, r, x, y, 5.5, 5.5, YELLOW, 2.5); else K.blob(ctx, r, x, y, 3, 3, INK, 0); } });
    if (opt && opt.trace) {
      // chacun propose son chemin, à sa couleur : les traits passent sous les étapes, pour qu'on puisse toujours cliquer dessus
      const at = (i, j, dx, dy) => { const q = pos(i, j); return [q[0] + (dx || 0), q[1] + (dy || 0)]; };
      const mine = [at(1, 0, 14, -44), at(2, 1, -34, 30), at(2, 1, -52, -10), at(3, 0, 40, 30), at(3, 0, 46, -30), at(4, 0, 50, 26), at(4, 0, 60, -30), at(5, 0, -40, 66)];
      crayon(ctx, 1201, mine, TRACE.rat, 9); crayonArrow(ctx, 1202, mine[mine.length - 2], mine[mine.length - 1], TRACE.rat, 9);
      const toad = [at(1, 0, -30, -40), at(2, 0, 44, 26), at(2, 0, 50, -24), at(3, 0, -44, 20), at(3, 0, -52, -30), at(4, 1, -40, 36), at(4, 1, -30, -40), at(5, 0, 30, 70)];
      crayon(ctx, 1211, toad, TRACE.crapaud, 9); crayonArrow(ctx, 1212, toad[toad.length - 2], toad[toad.length - 1], TRACE.crapaud, 9);
      // le Serpent entoure le mystère du haut ; le Hibou barre l'élite
      { const q = pos(4, 2), c = []; for (let k = 0; k <= 14; k++) { const a = -1.2 + k / 14 * 6.9; c.push([q[0] + Math.cos(a) * (58 + k * 0.6), q[1] + Math.sin(a) * (50 + k * 0.5)]); } crayon(ctx, 1221, c, TRACE.serpent, 8); }
      { const q = pos(3, 1); crayon(ctx, 1231, [[q[0] - 56, q[1] - 50], [q[0] + 52, q[1] + 54]], TRACE.hibou, 9); crayon(ctx, 1232, [[q[0] + 54, q[1] - 52], [q[0] - 50, q[1] + 50]], TRACE.hibou, 9); }
    }
    const pic = { depart: 'fleche', combat: 'epee', inconnu: 'inconnu', hotel: 'coeur', elite: 'crane', boss: 'couronne' };
    rows.forEach((c, i) => c.forEach((kind, j) => { const p = pos(i, j), big = kind === 'boss', rad = big ? 60 : 38, here = i === 1 && j === 0, can = i === 2 && j < 2, past = i === 0;
      if (can) K.rays(ctx, r, p[0], p[1], rad + 4, rad + 18, rad + 26, 18, YELLOW, YELLOW, 2.5);
      K.blob(ctx, r, p[0], p[1], rad, rad, here ? YELLOW : (big ? RED : CREAM), 6);
      if (big) K.almond(ctx, r, p[0], p[1], 42, 24, RED, 0, 1, 1); else glyph(ctx, pic[kind], p[0], p[1], 0.5, 310 + i * 7 + j);
      if (past) K.line(ctx, r, [[p[0] - 24, p[1] + 20], [p[0] + 24, p[1] - 20]], 5, RED, 2);
      if (here) { const one = document.createElement('canvas'); one.width = 512; one.height = 800; ['rat', 'crapaud', 'hibou', 'serpent'].forEach((n, k) => { window.drawCard(n, one.getContext('2d'), 'idle', 0.3, 0, 0); ctx.save(); ctx.translate(p[0] - 152 + (k % 2) * 40, p[1] - 30 + Math.floor(k / 2) * 62); ctx.rotate((k % 2 - 0.5) * 0.12); ctx.drawImage(one, -19, -30, 38, 60); ctx.restore(); }); } }));
    // les votes, à patte levée : l'écusson de chacun à côté de l'étape qu'il veut
    { const a = pos(2, 0), b = pos(2, 1); classBadge(ctx, r, 'crapaud', a[0] + 62, a[1] - 34, 1.05); classBadge(ctx, r, 'hibou', b[0] + 62, b[1] - 34, 1.05); }
    // la zone secrète : hors du chemin, sombre
    { const a = pos(4, 2), q = [1440, 250], n = 9; for (let k = 2; k < n - 1; k++) { const u = k / n, x = a[0] + (q[0] - a[0]) * u, y = a[1] + (q[1] - a[1]) * u; K.line(ctx, r, [[x - 6, y - 2], [x + 6, y + 2]], 3, '#45424d', 1); }
      K.blob(ctx, r, q[0], q[1], 40, 40, '#45424d', 6); K.shape(ctx, r, [[q[0], q[1] - 26], [q[0] + 28, q[1] + 18], [q[0] - 28, q[1] + 18]], YELLOW, 3.5); K.almond(ctx, r, q[0], q[1] + 3, 13, 8, RED, 0, 1); }
    // à droite : la légende
    K.shape(ctx, r, [[1626, 300], [1890, 306], [1884, 742], [1632, 736]], CREAM, 5); text(ctx, 'LÉGENDE', 1758, 344, 22, { spacing: 5 });
    [['epee', 'Combat'], ['crane', 'Élite'], ['inconnu', 'Mystère'], ['coeur', 'Carole Hotel'], ['couronne', 'Gardien']].forEach((l, i) => { glyph(ctx, l[0], 1674, 404 + i * 56, 0.34, 400 + i); text(ctx, l[1], 1710, 405 + i * 56, 21, { align: 'left', plain: 1 }); });
    K.blob(ctx, r, 1674, 684, 17, 17, '#45424d', 3.5); K.shape(ctx, r, [[1674, 673], [1685, 691], [1663, 691]], YELLOW, 2); text(ctx, CH[2].charAt(0) + CH[2].slice(1).toLowerCase(), 1710, 685, 19, { align: 'left', plain: 1, max: 170 });
    // à gauche, sous les autres joueurs : le vote du chemin
    K.shape(ctx, r, [[36, 300], [312, 296], [316, 520], [32, 524]], CREAM, 5);
    text(ctx, 'CHOISISSEZ', 174, 340, 22, { spacing: 4 }); text(ctx, 'LE CHEMIN', 174, 370, 22, { spacing: 4 });
    text(ctx, 'Clique une étape qui brille.', 174, 416, 18, { plain: 1 }); text(ctx, 'Égalité : le sort décide.', 174, 442, 18, { plain: 1 });
    text(ctx, 'Votes : 2 / 4', 174, 488, 22, {});
    if (opt && opt.trace) {
      // sous le panneau du vote : comment tracer, et la couleur de chacun
      K.shape(ctx, r, [[34, 556], [314, 552], [318, 800], [30, 804]], CREAM, 5);
      text(ctx, 'PROPOSE UN CHEMIN', 174, 592, 17, { spacing: 2 });
      text(ctx, 'Maintiens le clic et dessine.', 174, 630, 18, { plain: 1 }); text(ctx, 'Clic droit : efface tes traits.', 174, 656, 18, { plain: 1 });
      ['rat', 'crapaud', 'hibou', 'serpent'].forEach((c, i) => { const x = 66 + (i % 2) * 138, y = 712 + Math.floor(i / 2) * 50; classBadge(ctx, K.rnd(1240 + i), c, x, y, 0.9); crayon(ctx, 1250 + i, [[x + 28, y + 3], [x + 56, y - 4], [x + 88, y + 2]], TRACE[c], 8); });
      // le crayon suit la souris, à ma couleur
      ctx.save(); ctx.translate(852, 236); ctx.rotate(0.6); K.shape(ctx, r, [[-7, -52], [7, -52], [7, 8], [0, 24], [-7, 8]], TRACE.rat, 3.5); K.shape(ctx, r, [[-7, -52], [7, -52], [7, -40], [-7, -40]], CREAM, 3); K.shape(ctx, r, [[-4, 14], [4, 14], [0, 24]], INK, 0); ctx.restore();
    }
  };

  // ---------- maquette : carte du chapitre ----------
  window.drawMapMock = function (ctx, paperImg, time, place) {
    const CH = { echelle: ['1', 'L\'ÉCHELLE', 'LA FABRIQUE DE NUAGES'], firmament: ['2', 'LE FIRMAMENT', 'LE MUR DE GLACE'], jardin: ['3', 'LE JARDIN', 'AGARTHA'], mer: ['4', 'LA MER DE VERRE', 'LE TRIANGLE'], cite: ['5', 'LA CITÉ AUX DOUZE PORTES', 'LA TREIZIÈME PORTE'], salem: ['6', 'SALEM', 'LE HANGAR'] }[place || 'echelle'];
    const Wd = 1920, Hd = 1080, U = window.inkUI, live = time !== undefined, T = live ? Math.floor(time * 12) / 12 : 0;
    if (paperImg) ctx.drawImage(paperImg, 0, 0, Wd, Hd);
    const r = K.rnd(301 + 977 * (live ? Math.floor(time * 5) % 3 : 0));
    K.shape(ctx, r, [[-10, -10], [1930, -10], [1930, 74], [-10, 74]], CREAM, 6);
    text(ctx, 'CHAPITRE ' + CH[0] + '  ·  ' + CH[1], 40, 36, 24, { align: 'left', spacing: 3 });
    glyph(ctx, 'oeil', 990, 34, 0.5, 133); text(ctx, 'CORRUPTION', 1028, 36, 20, { align: 'left', spacing: 2 }); U.hpBar(ctx, 1250, 22, 230, 26, 0.3, '3 / 10', 135);
    ['CARTE', 'DECK', 'MENU'].forEach((l, i) => { const x = 1560 + i * 118; K.shape(ctx, r, [[x, 14], [x + 104, 14], [x + 104, 58], [x, 58]], i === 0 ? YELLOW : CREAM, 4); text(ctx, l, x + 52, 37, 18, { spacing: 2 }); });
    // cadre de tarot autour de la carte
    K.shape(ctx, r, [[60, 110], [1860, 110], [1860, 1030], [60, 1030]], null, 8); K.shape(ctx, r, [[80, 130], [1840, 130], [1840, 1010], [80, 1010]], null, 3);
    if (place) chapterDecor(ctx, place, live ? (time % 2) / 2 : 0.2, live ? Math.floor(time * 3) % 3 : 0); else mapBackdrop(ctx, 'echelle', time);
    // étapes : colonnes de gauche (départ) à droite (gardien)
    const cols = [[['depart', 560]], [['combat', 380], ['combat', 720]], [['inconnu', 300], ['combat', 540], ['hotel', 800]], [['elite', 400], ['inconnu', 700]], [['hotel', 320], ['combat', 560], ['inconnu', 820]], [['boss', 560]]];
    const X = i => 220 + i * 296, pos = (i, j) => [X(i), cols[i][j][1] + 20];
    const links = [[0, 0, 1, 0], [0, 0, 1, 1], [1, 0, 2, 0], [1, 0, 2, 1], [1, 1, 2, 1], [1, 1, 2, 2], [2, 0, 3, 0], [2, 1, 3, 0], [2, 1, 3, 1], [2, 2, 3, 1], [3, 0, 4, 0], [3, 0, 4, 1], [3, 1, 4, 1], [3, 1, 4, 2], [4, 0, 5, 0], [4, 1, 5, 0], [4, 2, 5, 0]];
    const done = { '0,0,1,0': 1 }, open = { '1,0,2,0': 1, '1,0,2,1': 1 };
    links.forEach(l => { const a = pos(l[0], l[1]), b = pos(l[2], l[3]), key = l.join(','), n = Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 26);
      for (let k = 2; k < n - 1; k++) { const u = k / n, x = a[0] + (b[0] - a[0]) * u, y = a[1] + (b[1] - a[1]) * u + 10 * Math.sin(u * Math.PI);
        if (done[key]) K.blob(ctx, r, x, y, 7, 7, RED, 3); else if (open[key]) { const on = live ? ((k - Math.floor(T * 6)) % 4 + 4) % 4 === 0 : false; K.blob(ctx, r, x, y, on ? 9 : 6, on ? 9 : 6, on ? RED : YELLOW, 3); } else K.blob(ctx, r, x, y, 3.5, 3.5, INK, 0); } });
    const names = { depart: ['fleche', 'DÉPART'], combat: ['epee', 'COMBAT'], inconnu: ['inconnu', 'MYSTÈRE'], hotel: ['coeur', 'CAROLE HOTEL'], elite: ['crane', 'ÉLITE'], boss: ['couronne', 'GARDIEN'] };
    cols.forEach((c, i) => c.forEach((nd, j) => { const p = pos(i, j), big = nd[0] === 'boss', rad = big ? 74 : 50, here = i === 1 && j === 0, can = i === 2 && j < 2, past = i === 0;
      if (can) { ctx.save(); ctx.translate(p[0], p[1]); ctx.rotate(T * 0.5); const pu = 4 * Math.sin(T * 3 + j * 2); K.rays(ctx, r, 0, 0, rad + 4, rad + 22 + pu, rad + 30 + pu, 18, YELLOW, YELLOW, 2.5); ctx.restore(); }
      K.blob(ctx, r, p[0], p[1], rad, rad, here ? YELLOW : (big ? RED : CREAM), 7);
      if (nd[0] === 'boss') K.almond(ctx, r, p[0], p[1], 52, 30, RED, 0, 1, live && (T % 3.2) > 3.0 ? 0.1 : 1); else glyph(ctx, names[nd[0]][0], p[0], p[1], big ? 1.0 : 0.66, 310 + i * 7 + j);
      if (past) K.line(ctx, r, [[p[0] - 30, p[1] + 26], [p[0] + 30, p[1] - 26]], 6, RED, 2);
      { const ly = p[1] + rad + (can ? 50 : 28), lbl = names[nd[0]][1]; ctx.save(); ctx.font = 'bold 17px ' + SERIF; try { ctx.letterSpacing = '2px'; } catch (e) {} const lw2 = ctx.measureText(lbl).width / 2 + 14; ctx.restore();
        K.shape(ctx, K.rnd(330 + i * 7 + j), [[p[0] - lw2, ly - 15], [p[0] + lw2, ly - 15], [p[0] + lw2, ly + 15], [p[0] - lw2, ly + 15]], CREAM, 3);
        text(ctx, lbl, p[0], ly + 1, 17, { spacing: 2 }); }
      if (here) { const one = document.createElement('canvas'); one.width = 512; one.height = 800; ['rat', 'crapaud', 'hibou', 'serpent'].forEach((n, k) => { window.drawCard(n, one.getContext('2d'), 'idle', 0.3, 0, 0); ctx.save(); ctx.translate(p[0] - 66 + k * 44, p[1] - 118 + (live ? 5 * Math.sin(T * 2.4 + k * 1.3) : 0)); ctx.rotate((k - 1.5) * 0.08); ctx.drawImage(one, -26, -40, 52, 81); ctx.restore(); }); }
    }));
    // zone secrète : une étape hors du chemin, sombre, reliée par des tirets à peine visibles
    { const a = pos(4, 2), q = [1668, 876], n = 9; for (let k = 2; k < n - 1; k++) { const u = k / n, x = a[0] + (q[0] - a[0]) * u, y = a[1] + (q[1] - a[1]) * u - 14 * Math.sin(u * Math.PI); K.line(ctx, r, [[x - 7, y - 1], [x + 7, y + 1]], 3, '#45424d', 1); }
      K.blob(ctx, r, q[0], q[1], 52, 52, '#45424d', 7);
      K.shape(ctx, r, [[q[0], q[1] - 34], [q[0] + 36, q[1] + 24], [q[0] - 36, q[1] + 24]], YELLOW, 4); K.almond(ctx, r, q[0], q[1] + 4, 17, 10, RED, 0, 1);
      const lbl = CH[2]; ctx.save(); ctx.font = 'bold 17px ' + SERIF; try { ctx.letterSpacing = '2px'; } catch (e) {} const lw2 = ctx.measureText(lbl).width / 2 + 14; ctx.restore();
      K.shape(ctx, K.rnd(377), [[q[0] - lw2, q[1] + 65], [q[0] + lw2, q[1] + 65], [q[0] + lw2, q[1] + 95], [q[0] - lw2, q[1] + 95]], '#45424d', 3); text(ctx, lbl, q[0], q[1] + 81, 17, { spacing: 2, color: CREAM });
      text(ctx, 'zone secrète', q[0], q[1] + 114, 16, { plain: 1 }); }
    // vote du chemin
    K.shape(ctx, r, [[112, 156], [700, 156], [700, 238], [112, 238]], CREAM, 6);
    text(ctx, 'CHOISISSEZ LE CHEMIN', 406, 182, 22, { spacing: 4 }); text(ctx, 'Chacun vote. En cas d\'égalité, le sort décide.   Votes : 2 / 4', 406, 215, 18, { plain: 1 });
  };
})();
