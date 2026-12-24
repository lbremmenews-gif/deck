// LE MANCHOT : la machine à sous du hall du Carole Hotel (demande de Loïc du 10 décembre : « une machine à sous au Carole Hotel pour parier son argent »).
// Un ange à qui il ne reste qu'un bras ; la Taupe l'a branché dans le hall. La caisse bleue est son corps, l'arche aux ampoules sa tête (un grand œil
// qui dort), l'auréole flotte au-dessus, les ailes repliées dépassent derrière. Son bras, à droite, est le levier : on lui serre la main (un œil dans
// la paume). À gauche, la manche vide est nouée. Ses roues sont des roues d'ange : six symboles, l'Œil, le Fez, la Terre plate, la Fiole, le Pain, le Lézard.
// Règles : Prototype/Rules/Flow/ArcanaGame.Slot.cs. Écran : Unity CombatScreen.Slot.cs. Export des images : manchotkit.js. Aperçus : manchotshot.js.
// Repère de la machine : x depuis l'axe de la caisse, y depuis le haut de l'auréole ; échelle k (1 = l'écran de la machine, 0,28 = le hall).
(function () {
  const K = window.inkKit, L = window.lieux;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const NIGHT = L.NIGHT, NIGHT2 = L.NIGHT2, WOOD = L.WOOD, BRASS = L.BRASS;
  const COBALT = BLUE, COBALT_D = '#1f3a69', LIP = '#7d2a22', PAPER = '#f2e9d2', SLEEVE = '#f4ecd8', BULB = '#b8aa82', PURPLE = '#7c56a6', BREAD = '#d79a45', SOIL = '#8a6a4a';

  // ---------- la géométrie (k = 1) ----------
  const G = {
    halo: [0, 34, 122, 24],                 // centre x, y, rayons
    archTop: 84, archBase: 240, archRx: 300,
    inner: [250, 116],                      // l'arche sombre, dedans
    bulbs: [274, 136, 13],                  // ellipse des ampoules (rx, ry depuis la base de l'arche), nombre
    eye: [0, 192, 62, 32],                  // le grand œil : centre, largeur, hauteur
    small: [[-281, 396], [-281, 466], [-281, 536], [281, 396], [281, 466], [281, 536]],   // les petits yeux des flancs
    plaque: [-172, 248, 172, 294],
    counter: [-152, 302, 152, 352],
    bezel: [-264, 362, 264, 590],
    win: [[-243, 374, -93, 578], [-75, 374, 75, 578], [93, 374, 243, 578]],   // les trois fenêtres des roues (150 x 204)
    cell: 150,
    lower: [-274, 606, 274, 678],
    slot: [182, 612, 254, 672],
    mouth: [-112, 694, 112, 752],
    tray: [-150, 744, 150, 794],
    bottom: 808,
    foot: 884,                              // le bas du pied : la machine fait 884 de haut
    hub: [332, 548],                        // l'épaule du bras (le pivot du levier)
    wings: { root: [232, 306], a0: -98, a1: -164, len0: 146, len1: 196, wid: 30, n: 6 },
  };

  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  // un trait d'encre toujours épais à l'écran, même dessiné petit (le hall) : B = renfort des traits
  let B = 1;
  const W = lw => lw * B;

  // Une plume (même dessin que les ailes des anges, cards.js) : un œil dedans si iris.
  function feather(c, r, x, y, ang, len, wid, fill, lw, iris, open, eyeOnly, slit) {
    const dx = Math.cos(ang), dy = Math.sin(ang), px = -dy, py = dx;
    const P = (t, s) => [x + dx * len * t + px * wid * s, y + dy * len * t + py * wid * s];
    if (!eyeOnly) K.shape(c, r, [P(0, 0.35), P(0.35, 1), P(0.8, 0.85), P(1, 0), P(0.8, -0.85), P(0.35, -1), P(0, -0.35)], fill, lw);
    if (iris) { const q = P(0.64, 0); K.almond(c, r, q[0], q[1], wid * 0.62, wid * 0.4, iris, ang + Math.PI / 2, slit ? 1 : 0, open === undefined ? 1 : open); }
    else if (!eyeOnly) K.line(c, r, [P(0.2, 0), P(0.86, 0)], W(2), INK, 1);
  }
  function wings(c, r, o) {
    const g = G.wings, n = g.n, small = o.small;
    [-1, 1].forEach(sd => {
      for (let i = n - 1; i >= 0; i--) {
        const t = i / (n - 1), a = (g.a0 + (g.a1 - g.a0) * t) * Math.PI / 180, ang = sd < 0 ? a : Math.PI - a;
        const len = (g.len0 + (g.len1 - g.len0) * t) * (small ? 0.86 : 1);
        const eye = !small && (i === 2 || i === 4) ? (o.eyesOnly === 'reptile' ? YELLOW : RED) : null;
        if (o.eyesOnly && !eye) continue;
        feather(c, r, sd * g.root[0], g.root[1] + i * 6, ang, len, g.wid * (small ? 1.15 : 1), i % 2 ? '#e7dcc0' : SLEEVE, W(4.5), eye, o.eyesOnly || o.eyesOpen ? 1.1 : 0, !!o.eyesOnly, o.eyesOnly === 'reptile');
      }
    });
  }
  // L'auréole : un anneau de laiton, cinq petits yeux sur le devant.
  function halo(c, r, o) {
    const h = G.halo;
    K.ring(c, r, h[0], h[1], h[2], h[3], h[2] - 22, h[3] - 10, BRASS, W(4.5));
    if (o.small) return;
    for (let i = 0; i < 5; i++) {
      const a = Math.PI * (0.18 + i * 0.16), x = Math.cos(a) * (h[2] - 11), y = h[1] + Math.sin(a) * (h[3] - 5);
      K.almond(c, r, x, y, 8, 5, RED, 0, 0, o.eyesOpen ? 1 : 0);
    }
  }
  function bulbPos(i) {
    const b = G.bulbs, a = Math.PI * (1 + (i + 0.5) / b[2]);
    return [Math.cos(a) * b[0], G.archBase + Math.sin(a) * b[1]];
  }
  function bulbs(c, r, which) {
    for (let i = 0; i < G.bulbs[2]; i++) {
      const p = bulbPos(i), lit = which === 'all' || (which === 'a' && i % 2 === 0) || (which === 'b' && i % 2 === 1);
      if (which === 'off') { K.blob(c, r, p[0], p[1], 11, 11, BULB, W(3)); K.blob(c, r, p[0] - 3, p[1] - 3, 3, 3, '#d8cca6', 0); continue; }
      if (!lit) continue;
      L.glow(c, p[0], p[1], 46, 0.55, '255,214,110');
      K.blob(c, r, p[0], p[1], 11, 11, YELLOW, W(3)); K.blob(c, r, p[0] - 2, p[1] - 3, 5, 5, '#fff3c4', 0);
    }
  }
  // Le grand œil de l'arche : fermé (il dort), grand ouvert (la cagnotte), fendu et jaune (le lézard).
  function bigEye(c, r, mode) {
    const e = G.eye;
    if (mode === 'closed') {
      K.line(c, r, [[-e[2], e[1] - 2], [-e[2] * 0.5, e[1] + 12], [e[2] * 0.5, e[1] + 12], [e[2], e[1] - 2]], W(5), CREAM, 0.8);
      for (let i = 0; i < 7; i++) { const x = -e[2] * 0.72 + i * e[2] * 0.24; K.line(c, r, [[x, e[1] + 10], [x * 1.1, e[1] + 22]], W(3), CREAM, 0.4); }
      return;
    }
    L.glow(c, e[0], e[1], 120, mode === 'reptile' ? 0.45 : 0.55, mode === 'reptile' ? '150,210,90' : '255,214,110');
    K.almond(c, r, e[0], e[1], e[2], e[3], mode === 'reptile' ? YELLOW : RED, 0, mode === 'reptile' ? 1 : 0, 1.15);
  }
  function smallEyes(c, r, mode) {
    G.small.forEach((p, i) => {
      if (mode === 'closed') { K.line(c, r, [[p[0] - 11, p[1] - 1], [p[0], p[1] + 5], [p[0] + 11, p[1] - 1]], W(3), CREAM, 0.4); return; }
      K.almond(c, r, p[0], p[1], 12, 7.5, mode === 'reptile' ? YELLOW : RED, 0, mode === 'reptile' ? 1 : 0, 1.1);
    });
  }

  // ---------- le corps : ailes, caisse, arche, plaques, fenêtres, bouche, bac, pied, épaule, manche nouée ----------
  function body(c, r, o) {
    wings(c, r, o);
    // la manche vide, nouée, à gauche
    K.shape(c, r, [[-298, 458], [-298, 520], [-318, 566], [-334, 600], [-356, 592], [-344, 556], [-326, 506], [-318, 470]], SLEEVE, W(4.5));
    K.line(c, r, [[-310, 488], [-322, 540]], W(2), INK, 0.6);
    K.blob(c, r, -346, 606, 17, 14, SLEEVE, W(4.5));
    K.shape(c, r, [[-352, 616], [-364, 648], [-350, 652], [-342, 620]], SLEEVE, W(3.5));
    K.shape(c, r, [[-340, 618], [-330, 644], [-318, 638], [-332, 614]], SLEEVE, W(3.5));
    // l'ombre portée de la caisse
    c.save(); c.globalAlpha = 0.35; box(c, r, -292, G.archBase + 10, 312, G.bottom + 12, INK, 0); c.restore();
    // l'arche
    const arch = [[-G.archRx, G.archBase + 2]].concat(K.ellipsePts(0, G.archBase, G.archRx, G.archBase - G.archTop, 26, Math.PI, Math.PI * 2)).concat([[G.archRx, G.archBase + 2]]);
    K.shape(c, r, arch, COBALT, W(6));
    K.shape(c, r, [[-G.inner[0], G.archBase]].concat(K.ellipsePts(0, G.archBase, G.inner[0], G.inner[1], 22, Math.PI, Math.PI * 2)).concat([[G.inner[0], G.archBase]]), NIGHT, W(4));
    // la caisse
    box(c, r, -300, G.archBase, 300, G.bottom, COBALT, W(6));
    box(c, r, 270, G.archBase + 6, 296, G.bottom - 6, COBALT_D, 0);
    [-288, 288].forEach(x => K.line(c, r, [[x, G.archBase + 16], [x, G.bottom - 16]], W(2.5), BRASS, 0.6));
    box(c, r, -306, G.archBase - 8, 306, G.archBase + 6, BRASS, W(3.5));
    bulbs(c, r, 'off');
    bigEye(c, r, 'closed');
    smallEyes(c, r, 'closed');
    // la plaque du nom
    const p = G.plaque;
    box(c, r, p[0], p[1], p[2], p[3], BRASS, W(4));
    box(c, r, p[0] + 7, p[1] + 7, p[2] - 7, p[3] - 7, null, W(1.5));
    L.txt(c, 'LE MANCHOT', 0, (p[1] + p[3]) / 2 + 2, 28, { spacing: o.small ? 4 : 7, max: 300 });
    // le compteur de la cagnotte (le jeu y écrit le nombre)
    const q = G.counter;
    box(c, r, q[0], q[1], q[2], q[3], NIGHT, W(4)); box(c, r, q[0] + 6, q[1] + 6, q[2] - 6, q[3] - 6, null, W(1.5));
    if (!o.small) L.txt(c, 'CAGNOTTE', q[0] + 74, (q[1] + q[3]) / 2 + 1, 17, { color: CREAM, spacing: 3 });
    // le cadre des roues
    const z = G.bezel;
    box(c, r, z[0], z[1], z[2], z[3], BRASS, W(6));
    box(c, r, z[0] + 14, z[1] + 10, z[2] - 14, z[3] - 10, NIGHT, W(3));
    G.win.forEach(w => box(c, r, w[0], w[1], w[2], w[3], '#2a2632', W(3)));
    // la ligne qui paie : deux flèches rouges
    const my = (G.win[0][1] + G.win[0][3]) / 2;
    K.shape(c, r, [[z[0] - 24, my - 16], [z[0] - 2, my], [z[0] - 24, my + 16]], RED, W(3.5));
    K.shape(c, r, [[z[2] + 24, my - 16], [z[2] + 2, my], [z[2] + 24, my + 16]], RED, W(3.5));
    // le bas de la façade : papier peint du Carole, un mot de la Taupe scotché, la fente à pièces
    const lo = G.lower;
    box(c, r, lo[0], lo[1], lo[2], lo[3], CREAM, W(4.5));
    c.save(); c.beginPath(); c.rect(lo[0] + 4, lo[1] + 4, lo[2] - lo[0] - 8, lo[3] - lo[1] - 8); c.clip();
    for (let x = lo[0] + 28, i = 0; x < lo[2]; x += 52, i++) { const y = (lo[1] + lo[3]) / 2 + (i % 2 ? 14 : -14); K.shape(c, r, [[x, y - 11], [x + 8, y], [x, y + 11], [x - 8, y]], RED, W(1.6)); }
    c.restore();
    if (!o.small) {
      c.save(); c.translate(-128, (lo[1] + lo[3]) / 2); c.rotate(-0.05);
      box(c, r, -96, -24, 96, 24, PAPER, W(3));
      c.globalAlpha = 0.85; box(c, r, -22, -32, 22, -18, '#d8c98f', W(1.5)); c.globalAlpha = 1;
      L.txt(c, 'NE PAS NOURRIR', 0, 2, 19, { italic: 1, max: 176 });
      c.restore();
    }
    const s = G.slot;
    box(c, r, s[0], s[1], s[2], s[3], BRASS, W(3.5));
    box(c, r, (s[0] + s[2]) / 2 - 5, s[1] + 8, (s[0] + s[2]) / 2 + 5, s[1] + 30, NIGHT, W(1.5));
    // la bouche : c'est par là que tombent les pièces (et le reste)
    mouth(c, r);
    // le bac
    const t = G.tray;
    K.shape(c, r, [[t[0], t[1] + 8], [t[2], t[1] + 8], [t[2] - 16, t[3]], [t[0] + 16, t[3]]], BRASS, W(4.5));
    K.line(c, r, [[t[0] + 20, t[1] + 24], [t[2] - 20, t[1] + 24]], W(2), INK, 0.5);
    box(c, r, -306, G.bottom - 12, 306, G.bottom + 2, BRASS, W(3.5));
    // le pied
    K.shape(c, r, [[-206, G.bottom + 2], [206, G.bottom + 2], [168, G.foot - 18], [-168, G.foot - 18]], WOOD, W(5));
    K.line(c, r, [[-150, G.bottom + 30], [150, G.bottom + 30]], W(2), BRASS, 0.6);
    box(c, r, -196, G.foot - 20, 196, G.foot, NIGHT2, W(4));
    // l'épaule du bras : une rotule de laiton vissée au flanc
    box(c, r, 296, G.hub[1] - 12, G.hub[0] - 6, G.hub[1] + 12, BRASS, W(3));
    K.blob(c, r, G.hub[0], G.hub[1], 24, 24, BRASS, W(4.5));
    K.blob(c, r, G.hub[0], G.hub[1], 8, 8, INK, 0);
  }
  function mouth(c, r) {
    const m = G.mouth, cx = (m[0] + m[2]) / 2, cy = (m[1] + m[3]) / 2, rx = (m[2] - m[0]) / 2, ry = (m[3] - m[1]) / 2;
    K.shape(c, r, [[cx - rx - 8, cy], [cx - rx * 0.6, cy - ry - 8], [cx, cy - ry + 2], [cx + rx * 0.6, cy - ry - 8], [cx + rx + 8, cy], [cx + rx * 0.5, cy + ry + 8], [cx - rx * 0.5, cy + ry + 8]], LIP, W(4.5));
    K.shape(c, r, [[cx - rx + 6, cy], [cx - rx * 0.55, cy - ry + 4], [cx, cy - ry + 10], [cx + rx * 0.55, cy - ry + 4], [cx + rx - 6, cy], [cx + rx * 0.45, cy + ry - 2], [cx - rx * 0.45, cy + ry - 2]], NIGHT, W(2.5));
    for (let i = 0; i < 7; i++) { const x = cx - rx * 0.66 + i * rx * 0.22, y = cy - ry + 8 + Math.abs(i - 3) * 3; K.shape(c, r, [[x - 9, y], [x + 9, y], [x + 1, y + 16]], CREAM, W(2)); }
    for (let i = 0; i < 6; i++) { const x = cx - rx * 0.55 + i * rx * 0.22, y = cy + ry - 4 - Math.abs(i - 2.5) * 3; K.shape(c, r, [[x - 8, y], [x + 8, y], [x, y - 13]], CREAM, W(2)); }
  }

  // ---------- le bras-levier : dessiné droit, l'épaule à (0, 0), la main en haut. On lui serre la main pour tirer. ----------
  function arm(c, r) {
    // la manche (blanche, plissée), le poignet rouge, la main de chair avec un œil dans la paume
    K.shape(c, r, [[-27, 8], [27, 8], [23, -196], [-23, -196]], SLEEVE, W(5));
    K.line(c, r, [[-8, -30], [-12, -120]], W(2), INK, 0.8); K.line(c, r, [[10, -60], [7, -170]], W(2), INK, 0.8);
    K.shape(c, r, [[-27, -192], [27, -192], [27, -220], [-27, -220]], RED, W(4.5));
    K.shape(c, r, [[-16, -216], [16, -216], [18, -244], [-18, -244]], FLESH, W(4));
    // les doigts, puis la paume par-dessus
    [[-21, -300], [-7, -316], [7, -318], [21, -306]].forEach(f => K.limb(c, r, [[f[0], -262], [f[0] * 1.06, f[1]]], W(11), FLESH));
    K.limb(c, r, [[-24, -256], [-44, -268], [-56, -290]], W(11), FLESH);
    K.blob(c, r, 0, -262, 30, 30, FLESH, W(4.5));
    K.almond(c, r, 1, -262, 15, 9, RED, 0, 0, 1);
    K.line(c, r, [[-14, -236], [0, -232], [14, -238]], W(1.8), INK, 0.4);
  }

  // ---------- les symboles des roues, dans une case crème de 150 x 150 (centre cx, cy ; taille s) ----------
  function cell(c, r, x0, y0, w, h) {
    c.fillStyle = CREAM; c.fillRect(x0, y0, w, h);
    c.save(); const g = c.createLinearGradient(0, y0, 0, y0 + h); g.addColorStop(0, 'rgba(120,100,70,0.16)'); g.addColorStop(0.2, 'rgba(120,100,70,0)'); g.addColorStop(0.8, 'rgba(120,100,70,0)'); g.addColorStop(1, 'rgba(120,100,70,0.16)'); c.fillStyle = g; c.fillRect(x0, y0, w, h); c.restore();
    K.line(c, r, [[x0, y0 + 1], [x0 + w, y0 + 1]], 2, 'rgba(21,19,26,0.35)', 0.4);
  }
  const SYMBOLS = ['oeil', 'fez', 'terre', 'fiole', 'pain', 'lezard'];
  function symbol(c, r, id, cx, cy, s) {
    const q = s / 150;
    c.save(); c.translate(cx, cy); c.scale(q, q);
    switch (id) {
      case 'oeil': {   // l'œil dans le triangle : trois, c'est la cagnotte
        for (let i = 0; i < 9; i++) { const a = -Math.PI / 2 + (i - 4) * 0.36; K.line(c, r, [[Math.cos(a) * 52, 10 + Math.sin(a) * 52], [Math.cos(a) * 66, 10 + Math.sin(a) * 66]], 4, YELLOW, 0.5); K.line(c, r, [[Math.cos(a) * 52, 10 + Math.sin(a) * 52], [Math.cos(a) * 66, 10 + Math.sin(a) * 66]], 1.6, INK, 0.5); }
        K.shape(c, r, [[0, -50], [56, 44], [-56, 44]], YELLOW, 5.5);
        K.almond(c, r, 0, 14, 28, 16, RED, 0, 0, 1);
        break;
      }
      case 'fez': K.fez(c, r, -10, 44, 92, 6, RED); break;
      case 'terre': {  // la Terre plate : un disque épais, le mur de glace tout autour, l'eau qui tombe du bord
        K.shape(c, r, K.ellipsePts(0, 14, 58, 30, 28, 0, Math.PI).concat([[-58, 14], [-58, 4]]).concat(K.ellipsePts(0, 4, 58, 30, 14, Math.PI, Math.PI * 0.999)), SOIL, 0);
        K.shape(c, r, [[-58, 2], [-58, 16]].concat(K.ellipsePts(0, 16, 58, 30, 20, Math.PI, 0).reverse()).concat([[58, 16], [58, 2]]), SOIL, 4.5);
        K.blob(c, r, 0, 2, 58, 30, CREAM, 4.5);
        K.blob(c, r, 0, 2, 48, 23, '#4f86c6', 3);
        K.blob(c, r, -16, -3, 15, 8, GREEN, 2.5); K.blob(c, r, 18, 6, 12, 7, GREEN, 2.5); K.blob(c, r, 6, -11, 7, 4, GREEN, 2);
        [[-30, 30], [-6, 34], [22, 32]].forEach(w => K.line(c, r, [[w[0], w[1]], [w[0] - 1, w[1] + 22]], 3, '#9cc3e6', 0.4));
        break;
      }
      case 'fiole': L.flask(c, 2601, 0, 50, 1.38, PURPLE); K.blob(c, r, -8, 24, 5, 5, '#c7b2e0', 0); break;
      case 'pain': {
        K.blob(c, r, 0, 12, 60, 34, BREAD, 5.5);
        K.blob(c, r, -4, 2, 44, 20, '#e8b866', 0);
        [-28, 0, 28].forEach(dx => K.line(c, r, [[dx - 12, -6], [dx + 12, 16]], 4.5, INK, 0.5));
        [[-46, 52], [40, 50], [52, 40]].forEach(m => K.blob(c, r, m[0], m[1], 3.5, 3, BREAD, 1.6));
        break;
      }
      case 'lezard': { // le lézard enroulé, vu de haut : il mord
        const body = [[26, -38], [14, -14], [-10, 4], [-18, 24], [0, 42], [30, 40], [40, 22]];
        [[[12, -18], [30, -24], [36, -16]], [[-2, -4], [-22, -14], [-30, -6]], [[-14, 18], [-34, 24], [-36, 34]], [[-4, 30], [2, 52], [10, 56]]].forEach(l => K.limb(c, r, l, 5, GREEN));
        K.limb(c, r, body, 15, GREEN);
        K.limb(c, r, [[40, 22], [44, 8], [36, -2]], 7, GREEN);
        K.blob(c, r, 30, -46, 16, 13, GREEN, 4);
        K.almond(c, r, 22, -52, 6, 4.5, YELLOW, -0.4, 1, 1); K.almond(c, r, 38, -50, 6, 4.5, YELLOW, 0.4, 1, 1);
        K.line(c, r, [[24, -36], [30, -34], [36, -37]], 2, INK, 0.3);
        [[2, 8], [-8, 22], [10, 38]].forEach(d => K.blob(c, r, d[0], d[1], 3.2, 3.2, '#2f5a3a', 0));
        break;
      }
    }
    c.restore();
  }
  // La case qui file : le symbole répété, flou de vitesse vers le bas.
  function symbolBlur(c, r, id, cx, cy, s) {
    c.save(); [-30, -15, 0, 15, 30].forEach((dy, i) => { c.globalAlpha = i === 2 ? 0.5 : 0.24; symbol(c, K.rnd(2700 + i), id, cx, cy + dy * s / 150, s); }); c.restore();
    c.save(); c.globalAlpha = 0.45; for (let i = 0; i < 5; i++) { const x = cx - s * 0.36 + i * s * 0.18; K.line(c, r, [[x, cy - s * 0.46], [x, cy - s * 0.18]], 2, INK, 0.3); K.line(c, r, [[x, cy + s * 0.2], [x, cy + s * 0.46]], 2, INK, 0.3); } c.restore();
  }

  // ---------- le lézard qui sort de la bouche (la morsure) et le bout de sa queue (il attend) ----------
  // bete : un lézard de profil, la gueule ouverte, qui sort de la bouche vers la gauche ; repère : le cou entre dans la bouche en (0, 0).
  // Il tient dans x -290 à 10, y -110 à 80.
  function beast(c, r) {
    // la crête et le cou
    for (let i = 0; i < 6; i++) { const x = -20 - i * 22, y = -34 - i * 4; K.shape(c, r, [[x + 9, y + 6], [x - 2, y - 18 + (i % 2) * 5], [x - 11, y + 6]], GREEN, 3); }
    K.limb(c, r, [[10, 2], [-40, -8], [-100, -18]], 52, GREEN);
    // la patte avant, griffes dehors
    K.limb(c, r, [[-58, 8], [-86, 46], [-112, 58]], 13, GREEN);
    [-10, 0, 10].forEach(d => K.line(c, r, [[-112, 58], [-128 + d * 0.4, 62 + d]], 3.5, INK, 0.3));
    // la mâchoire du bas, ouverte
    K.shape(c, r, [[-98, 4], [-160, 4], [-236, 26], [-248, 40], [-232, 46], [-150, 34], [-92, 26]], GREEN, 5);
    // le dedans de la gueule
    K.shape(c, r, [[-104, -16], [-238, -30], [-238, 30], [-104, 8]], '#9a2f25', 3);
    // la langue fourchue
    K.limb(c, r, [[-120, 0], [-190, 6], [-262, 0]], 5, '#d0566a');
    K.line(c, r, [[-262, 0], [-284, -10]], 5, '#d0566a', 0.3); K.line(c, r, [[-262, 0], [-282, 12]], 5, '#d0566a', 0.3);
    // la mâchoire du haut
    K.shape(c, r, [[-90, -58], [-160, -72], [-232, -54], [-256, -36], [-242, -24], [-160, -26], [-96, -12]], GREEN, 5);
    // les dents
    for (let i = 0; i < 6; i++) { const x = -116 - i * 21, y = -25 + i * 0.4; K.shape(c, r, [[x - 6, y], [x + 6, y], [x, y + 13]], CREAM, 1.8); }
    for (let i = 0; i < 5; i++) { const x = -124 - i * 22, y = 10 + i * 3.6; K.shape(c, r, [[x - 6, y], [x + 6, y], [x, y - 12]], CREAM, 1.8); }
    // l'œil fendu, la narine, les écailles
    K.almond(c, r, -150, -50, 14, 10, YELLOW, -0.08, 1, 1);
    K.line(c, r, [[-168, -64], [-150, -66], [-134, -60]], 3, INK, 0.3);
    K.blob(c, r, -232, -44, 3, 2.5, INK, 0);
    [[-60, -22], [-40, 4], [-20, -12], [-84, -30], [-200, -46], [-118, -44]].forEach(d => K.blob(c, r, d[0], d[1], 3.4, 3.4, '#2f5a3a', 0));
  }
  // la queue qui pend de la bouche, sur le bac (repère : le haut à gauche (0, 0) = le coin droit de la bouche)
  function tail(c, r) {
    K.limb(c, r, [[0, 0], [16, 10], [24, 30], [18, 50], [30, 62], [44, 58]], 9, GREEN);
    K.limb(c, r, [[44, 58], [50, 50], [46, 44]], 5, GREEN);
    [[14, 12], [22, 32], [20, 48]].forEach(d => K.blob(c, r, d[0], d[1], 2.4, 2.4, '#2f5a3a', 0));
  }

  // ---------- la machine entière, posée à (ox, oy) = haut de l'auréole, axe de la caisse ; k : échelle ----------
  // o.parts : 'body', 'halo', 'reels' (symboles fixes o.reels), 'glass', 'arm', 'bulbsA', 'bulbsB', 'bulbsAll', 'eyeOpen', 'eyeReptile', 'tail'
  function machine(c, ox, oy, k, o) {
    o = o || {}; const parts = o.parts || ['body', 'halo', 'reels', 'glass', 'arm'];
    B = Math.max(1, 0.6 / k); K.setAmp(2.2 * Math.min(B, 1.8));
    c.save(); c.translate(ox, oy); c.scale(k, k);
    const r = K.rnd(o.seed || 2501), has = p => parts.indexOf(p) >= 0;
    if (has('body')) body(c, K.rnd(2502), o);
    if (has('reels')) G.win.forEach((w, i) => { c.save(); c.beginPath(); c.rect(w[0], w[1], w[2] - w[0], w[3] - w[1]); c.clip(); const s = (o.reels || [1, 0, 5])[i], cy = (w[1] + w[3]) / 2;
      [-1, 0, 1].forEach(d => { const id = SYMBOLS[(s + d + 6) % 6], y = cy + d * G.cell; cell(c, r, w[0], y - G.cell / 2, w[2] - w[0], G.cell); symbol(c, K.rnd(2600 + (s + d + 6) % 6), id, (w[0] + w[2]) / 2, y, G.cell * 0.92); }); c.restore(); });
    if (has('glass')) glass(c, r);
    if (has('halo')) halo(c, K.rnd(2503), o);
    if (has('bulbsA')) bulbs(c, r, 'a');
    if (has('bulbsB')) bulbs(c, r, 'b');
    if (has('bulbsAll')) bulbs(c, r, 'all');
    if (has('eyeOpen')) { if (!o.small) wings(c, K.rnd(2502), { eyesOnly: 'open' }); bigEye(c, K.rnd(2504), 'open'); smallEyes(c, K.rnd(2505), 'open'); }
    if (has('eyeReptile')) { if (!o.small) wings(c, K.rnd(2502), { eyesOnly: 'reptile' }); bigEye(c, K.rnd(2506), 'reptile'); smallEyes(c, K.rnd(2507), 'reptile'); }
    if (has('tail')) { c.save(); c.translate(G.mouth[2] - 22, (G.mouth[1] + G.mouth[3]) / 2 + 6); tail(c, K.rnd(2508)); c.restore(); }
    if (has('arm')) { c.save(); c.translate(G.hub[0], G.hub[1]); c.scale(1, o.pull === undefined ? 1 : o.pull); arm(c, K.rnd(2509)); c.restore(); }
    if (has('arm') || has('hub')) { K.blob(c, r, G.hub[0], G.hub[1], 24, 24, BRASS, W(4.5)); K.blob(c, r, G.hub[0], G.hub[1], 8, 8, INK, 0); }
    c.restore(); B = 1; K.setAmp(2.2);
  }
  // La vitre des roues : de l'ombre en haut et en bas (les roues sont des cylindres), un reflet, l'ombre intérieure du cadre.
  function glass(c, r) {
    G.win.forEach(w => {
      const h = w[3] - w[1];
      c.save(); const g = c.createLinearGradient(0, w[1], 0, w[3]);
      g.addColorStop(0, 'rgba(21,19,26,0.72)'); g.addColorStop(0.2, 'rgba(21,19,26,0.12)'); g.addColorStop(0.42, 'rgba(21,19,26,0)'); g.addColorStop(0.58, 'rgba(21,19,26,0)'); g.addColorStop(0.8, 'rgba(21,19,26,0.12)'); g.addColorStop(1, 'rgba(21,19,26,0.72)');
      c.fillStyle = g; c.fillRect(w[0], w[1], w[2] - w[0], h);
      c.globalAlpha = 0.22; c.fillStyle = '#ffffff'; c.beginPath(); c.moveTo(w[0] + 14, w[1]); c.lineTo(w[0] + 40, w[1]); c.lineTo(w[0] + 18, w[3]); c.lineTo(w[0] + 2, w[3]); c.closePath(); c.fill();
      c.restore();
      K.shape(c, r, [[w[0], w[1]], [w[2], w[1]], [w[2], w[3]], [w[0], w[3]]], null, W(3));
    });
  }

  // ---------- le coin du hall où il attend : le décor de l'écran de la machine (1920 x 1080) ----------
  // Places (jeu, CombatScreen.Slot.cs) : la machine à (FULL.ox, FULL.oy) ; le tableau des gains à gauche (cadre x 40 à 488, y 280 à 872) ;
  // la feuille « ton tirage » à droite (x 1404 à 1866, y 262 à 612) ; la plaque « LA MAISON NE FAIT PAS CRÉDIT » au-dessus (y 174 à 226).
  // Le tableau : titre peint, puis 7 lignes de FULL.row (la première commence à y pay[1] + 108), puis deux lignes en bas.
  const FULL = { ox: 930, oy: 188, k: 1, pay: [40, 280, 488, 872], row: 58, sheet: [1404, 262, 1866, 612] };
  const HALL = { ox: 1811, oy: 642, k: 0.28 };
  function corner(c) {
    const r = K.rnd(2801), J = 870;
    // une petite salle de jeu (24 décembre ; avant, le papier crème du hall, éteint) : des rayons vermillon derrière la machine, un filet d'or, un damier prune
    c.fillStyle = '#a8362a'; c.fillRect(0, 0, 1920, J);
    for (let i = 0; i < 28; i += 2) { const q = k => [FULL.ox + Math.cos(k * Math.PI / 14) * 1500, 600 + Math.sin(k * Math.PI / 14) * 1500]; K.shape(c, r, [[FULL.ox, 600], q(i), q(i + 1)], '#bd4933', 0); }
    for (let i = 0; i < 25; i++) for (let j = 0; j < 2; j++) { const px = 10 + i * 80 + j * 40, py = 100 + j * 660; K.shape(c, r, [[px, py - 14], [px + 9, py], [px, py + 14], [px - 9, py]], BRASS, 2.5); }
    box(c, r, -10, J - 92, 1930, J - 72, BRASS, 4.5);
    box(c, r, -10, J - 72, 1930, J, '#7d4a2b', 5);
    for (let x = 30; x < 1920; x += 150) box(c, r, x, J - 60, x + 120, J - 14, '#935a35', 3);
    { const Y = [J, 912, 976, 1080], X = (k, y) => FULL.ox + k * (118 + (y - J) * 0.42);
      for (let j = 0; j < 3; j++) for (let i = -10; i < 11; i++) K.shape(c, r, [[X(i, Y[j]), Y[j]], [X(i + 1, Y[j]), Y[j]], [X(i + 1, Y[j + 1]), Y[j + 1]], [X(i, Y[j + 1]), Y[j + 1]]], (i + j) & 1 ? '#3b2348' : '#5c3868', 2.5); }
    K.line(c, r, [[-10, J], [960, J + 2], [1930, J]], 6, INK, 1.5);
    L.sconce(c, 2804, 560, 250, 1.1); L.sconce(c, 2805, 1324, 250, 1.1);
    // la lumière tombe sur la machine
    L.glow(c, FULL.ox, 620, 640, 0.2);
    // l'ombre de la machine sur la moquette, quelques pièces tombées
    c.save(); c.globalAlpha = 0.55; K.blob(c, r, FULL.ox + 20, FULL.oy + G.foot - 2, 270, 22, NIGHT, 0); c.restore();
    [[640, 1000, 0.5, 0.3], [1210, 1036, 0.46, -0.5], [1262, 1018, 0.42, 1.1]].forEach((q, i) => { c.save(); c.translate(q[0], q[1]); c.rotate(q[3]); c.scale(q[2], q[2] * 0.6); L.piece(c, 2810 + i, -32, -32); c.restore(); });
    // le tableau des gains : un cadre de bois, du papier, le titre peint ; le jeu écrit les lignes
    const p = FULL.pay;
    box(c, r, p[0] + 10, p[1] + 12, p[2] + 10, p[3] + 12, INK, 0);
    box(c, r, p[0], p[1], p[2], p[3], WOOD, 6);
    box(c, r, p[0] + 18, p[1] + 18, p[2] - 18, p[3] - 18, PAPER, 4);
    L.txt(c, 'CE QUE REND', (p[0] + p[2]) / 2, p[1] + 50, 24, { spacing: 5 });
    L.txt(c, 'LE MANCHOT', (p[0] + p[2]) / 2, p[1] + 82, 24, { spacing: 5 });
    for (let i = 0; i <= 7; i++) K.line(c, r, [[p[0] + 40, p[1] + 108 + i * FULL.row], [p[2] - 40, p[1] + 108 + i * FULL.row]], 1.6, 'rgba(21,19,26,0.45)', 0.8);
    [[p[0] + 4, p[1] + 4], [p[2] - 4, p[1] + 4]].forEach(q => K.blob(c, r, q[0], q[1], 8, 8, BRASS, 3));
    // la feuille « ton tirage », punaisée
    const s = FULL.sheet;
    L.sheet(c, 2820, s[0], s[1], s[2], s[3], { pin: true, jit: 5 });
    L.plaque(c, 2821, (s[0] + s[2]) / 2, 200, 440, 52, 'LA MAISON NE FAIT PAS CRÉDIT', { size: 17, spacing: 2 });
    L.vignette(c, 0.26, 930, 560, 700, 1300);
    c.save(); const g = c.createLinearGradient(0, 0, 0, 260); g.addColorStop(0, 'rgba(29,26,35,0.16)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(0, 0, 1920, 260); c.restore();
  }

  // le bras du hall, dessiné petit (k) avec des traits renforcés comme le reste de la petite machine
  function armSmall(c, k) { B = Math.max(1, 0.6 / k); K.setAmp(2.2 * Math.min(B, 1.8)); arm(c, K.rnd(2509)); B = 1; K.setAmp(2.2); }

  window.manchot = { G, FULL, HALL, SYMBOLS, machine, symbol, symbolBlur, cell, arm, armSmall, beast, tail, corner, bulbPos };
})();
