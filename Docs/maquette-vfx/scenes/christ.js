// Le Christ cosmique (case de la grande carte, 2e étage). Loïc, 10 décembre au soir : « et l'event du christ cosmique ? », à traiter comme
// les Backrooms. Sa chambre en plein écran : lui debout sur son lit en robe blanche, la flûte de Pan à la bouche, l'auréole au bout de son
// fil de fer, cinq petits singes qui dansent en rond autour de ses jambes ; une lucarne et une longue-vue qui donnent sur tout l'étage.
// Deux réponses à cliquer, chacun pour soi : lui (recevoir ses mains, des PV) ou la longue-vue (la vraie distance jusqu'à la Porte).
// Les dessins de lui et des singes reprennent ceux de etats.js (carte_christ, singe_danse_a/b), en grand. Caricature : jamais de nom.
window.SCENES = window.SCENES || {};
window.SCENES.christ = S => {
  const { C, K, P } = S, U = window.inkUI, INK = C.INK;
  S.textes({
    name: 'Le Christ cosmique', mode: 'Secret', vocal: false,
    text: "Debout sur son lit, il joue de la flûte de Pan pour des singes. Il propose de vous imposer les mains.",
    rules: "Chacun choisit pour soi, en secret. S'il a au moins un croyant, il jure à la table la distance de la Porte : elle est vraie une fois sur deux. On saura combien ont cru, jamais qui.",
    options: [{ label: "Recevoir l'imposition des mains", text: 'Tu regagnes 10 PV.' }, { label: 'Regarder par la lucarne', text: "Tu vois la vraie distance jusqu'à la Porte. Toi seul." }],
  });
  S.layout('objets');
  S.sansFiche();                                          // sur la carte, pas de colonne des PV : le coin en haut à gauche reste au décor
  const CX = 560, CY = 600, KK = 2.6;                     // le lit et lui : dessinés en unités de la carte, posés ici en grand
  const FLESH = '#e8b89a', HAIR = '#c9ccd1', HAIR2 = '#aeb3ba', BED = '#c58f3e', ROBE = '#f7f2e6', PAN = '#d9a441';
  const MONK = '#8a5a36', MFACE = '#e8c9a0', WALL = '#1f2a55';
  const star4 = (c, r, x, y, k, col) => K.shape(c, r, [[x, y - 10 * k], [x + 3 * k, y - 3 * k], [x + 10 * k, y], [x + 3 * k, y + 3 * k], [x, y + 10 * k], [x - 3 * k, y + 3 * k], [x - 10 * k, y], [x - 3 * k, y - 3 * k]], col || C.YELLOW, 2.5);
  const haloRing = (c, r, x, y, rx, ry, lw) => { const e = []; for (let i = 0; i <= 16; i++) { const a = i / 16 * Math.PI * 2; e.push([x + Math.cos(a) * rx, y + Math.sin(a) * ry]); } K.line(c, r, e, lw + 4, INK, 1); K.line(c, r, e, lw, C.YELLOW, 1); };
  const christHead = (c, r, x, y, k, L) => U.at(c, x, y, k, () => {
    const low = 30 + 40 * L;
    [-1, 1].forEach(m => { K.shape(c, r, [[m * 13, 4], [m * 22, 2], [m * 27, 20], [m * 29, low * 0.72], [m * 26, low], [m * 19, low * 0.94], [m * 16, low * 0.62], [m * 14, 22]], HAIR, 3.2); K.line(c, r, [[m * 21, 10], [m * 23, low * 0.5], [m * 22, low * 0.85]], 1.5, INK, 0.55); });
    K.blob(c, r, 0, -6, 19, 27, FLESH, 5);
    [-1, 1].forEach(m => { K.blob(c, r, m * 19, 2, 4, 6, FLESH, 3); K.shape(c, r, [[m * 15, 6], [m * 21, 7], [m * 24, 16], [m * 19, 22], [m * 15, 14]], HAIR, 2.6); });
    K.line(c, r, [[-9, -26], [-2, -30], [6, -29]], 3, C.CREAM, 1); K.line(c, r, [[-12, -18], [-10, -23]], 2.2, C.CREAM, 1);
    [-1, 1].forEach(m => { K.line(c, r, [[m * 12, -8], [m * 7, -11], [m * 3, -9]], 2.2, INK, 0.9); K.line(c, r, [[m * 11, -2], [m * 7, 1], [m * 3, -2]], 2.5, INK, 1); });
    K.shape(c, r, [[-17, 6], [-12, 14], [-6, 16], [0, 15], [6, 16], [12, 14], [17, 6], [16, 18], [10, 28], [0, 33], [-10, 28], [-16, 18]], HAIR, 3.2);
    K.shape(c, r, [[-9, 12], [-3, 9], [0, 11], [3, 9], [9, 12], [4, 14], [0, 13], [-4, 14]], HAIR2, 2.2);
    K.line(c, r, [[-4, 18], [0, 20], [4, 18]], 2.2, INK, 1); K.line(c, r, [[0, -3], [-2, 6], [1, 7]], 2, INK, 0.8);
  });
  const monkey = (c, r, pose) => {
    K.line(c, r, pose ? [[10, 22], [30, 18], [38, 2], [32, -8], [26, -2]] : [[-10, 22], [-30, 20], [-38, 4], [-32, -6], [-26, 0]], 5, MONK, 1);
    if (pose) { K.line(c, r, [[-6, 24], [-10, 44]], 8, MONK, 1); K.line(c, r, [[6, 24], [20, 30], [24, 20]], 8, MONK, 1); }
    else { K.line(c, r, [[-6, 24], [-14, 44]], 8, MONK, 1); K.line(c, r, [[6, 24], [14, 44]], 8, MONK, 1); }
    K.blob(c, r, 0, 12, 14, 17, MONK, 4); K.blob(c, r, 0, 15, 8, 10, MFACE, 0);
    if (pose) { K.line(c, r, [[-10, 2], [-26, -12], [-30, -30]], 7, MONK, 1); K.line(c, r, [[10, 2], [26, 10], [36, 4]], 7, MONK, 1); }
    else { K.line(c, r, [[-10, 2], [-24, -14], [-22, -34]], 7, MONK, 1); K.line(c, r, [[10, 2], [24, -14], [22, -34]], 7, MONK, 1); }
    [-1, 1].forEach(m => { K.blob(c, r, m * 17, -22, 7, 7, MONK, 3); K.blob(c, r, m * 17, -22, 3.5, 3.5, MFACE, 0); });
    K.blob(c, r, 0, -22, 16, 15, MONK, 4); K.blob(c, r, 0, -18, 11, 10, MFACE, 0);
    [-1, 1].forEach(m => K.blob(c, r, m * 5, -22, 2.4, 2.8, INK, 0)); K.line(c, r, [[-5, -14], [0, -11], [5, -14]], 2.2, INK, 1);
  };
  const at = (c, fn) => U.at(c, CX, CY, KK, fn);

  S.decor((x, r) => {
    // le papier peint cosmique : bleu nuit, étoiles, planètes à anneaux, une lune
    P.ciel(x, 0, 1080, [[0, '#22308c'], [0.5, '#4458c0'], [0.8, '#7a62c0'], [1, '#5a4a9c']]);
    // des nébuleuses peintes sur le papier peint
    [[330, 200, 420, '190,90,200', 0.3], [900, 560, 520, '80,170,220', 0.22], [1500, 240, 480, '230,120,150', 0.24], [1750, 760, 380, '120,220,200', 0.18], [60, 720, 360, '120,110,240', 0.25]].forEach(n => P.lueur(x, n[0], n[1], n[2], n[3], n[4], 0.6));
    const calm = (px, py) => px < 500 && py < 285;   // la colonne des PV des autres (x 0 à 490, y 66 à 270) reste calme
    for (let i = 0; i < 70; i++) { const sx = r() * 1920, sy = r() * 860; if (calm(sx, sy)) continue; K.blob(x, r, sx, sy, 1.4 + r() * 1.6, 1.4 + r() * 1.6, '#f1e7cf', 0); }
    for (let i = 0; i < 16; i++) { const sx = 40 + r() * 1840, sy = 60 + r() * 760, k = 0.6 + r() * 0.6; if (!calm(sx, sy)) star4(x, r, sx, sy, k); }
    [[690, 104, 26, C.RED], [820, 230, 18, C.ORANGE], [1836, 66, 14, C.SAGE]].forEach(p => { K.blob(x, r, p[0], p[1], p[2], p[2], p[3], 3.5); K.line(x, r, [[p[0] - p[2] * 1.8, p[1] + p[2] * 0.4], [p[0] + p[2] * 1.8, p[1] - p[2] * 0.4]], 3, C.CREAM, 1); });
    // un grand soleil et sa lune, brodés au mur, à droite : ils ne se quittent pas des yeux
    K.rays(x, r, 1726, 430, 92, 128, 168, 18, '#f8d058', '#e8633f', 5); K.blob(x, r, 1726, 430, 92, 92, '#fbe49a', 7); K.shape(x, r, K.ellipsePts(1770, 430, 76, 86, 30), '#4458c0', 5); K.almond(x, r, 1670, 420, 15, 9, C.CREAM, 0, 1, 1); K.line(x, r, [[1652, 470], [1670, 480], [1686, 474]], 4.5, C.INK, 0.4); K.almond(x, r, 1786, 420, 15, 9, C.CREAM, 0, 1, 1); K.line(x, r, [[1772, 472], [1788, 480], [1804, 472]], 4.5, C.INK, 0.4);
    // la plinthe et le plancher
    P.plancher(x, r, 846, 1090, CX, { c0: '#c87c4c', c1: '#8a4c3c', n: 16, vy: 560, large: 3400 });
    K.shape(x, r, [[-10, 836], [1930, 836], [1930, 852], [-10, 852]], '#c9bb94', 4);
    // le tapis rond sous le lit
    P.forme(x, r, K.ellipsePts(CX, 920, 330, 62, 36), '#e0587c', '#96305c', 6); K.blob(x, r, CX, 920, 290, 48, null, 2.5); K.blob(x, r, CX, 920, 200, 30, '#b5486a', 3);
    // sa photo encadrée, au mur, avec son auréole : il est très sûr de lui
    x.save(); x.translate(780, 380); x.rotate(0.05);
    S.box(x, r, -62, -78, 62, 78, '#d9a531', 6); S.box(x, r, -48, -64, 48, 64, '#cfe0f0', 4);
    christHead(x, r, 0, 4, 1.05, 0.3); haloRing(x, r, 0, -40, 18, 5, 3);
    x.restore();
    // la lucarne ronde : par la vitre, l'étage vu d'en haut, la nuit ; très loin, la Porte
    const LX = 190, LY = 430, LR = 104;
    x.save(); x.beginPath(); x.arc(LX, LY, LR - 8, 0, Math.PI * 2); x.clip();
    S.sky(x, LY - LR, LY + LR, '#22306c', '#5a6ab4');
    for (let gx = -4; gx <= 4; gx++) for (let gy = -4; gy <= 4; gy++) { const px = LX + gx * 26 + gy * 6, py = LY + gy * 20 + 10; x.strokeStyle = 'rgba(241,231,207,0.25)'; x.lineWidth = 1.2; x.strokeRect(px - 11, py - 8, 22, 16); }
    K.line(x, r, [[LX - 30, LY + 70], [LX - 10, LY + 30], [LX + 20, LY + 20], [LX + 36, LY - 22]], 2.2, '#e8842c', 0.4);
    x.restore();
    K.ring(x, r, LX, LY, LR + 6, LR + 6, LR - 8, LR - 8, '#7a5a3a', 6);
    [[0, 1], [1, 0]].forEach(d => K.line(x, r, [[LX - d[0] * (LR - 8), LY - d[1] * (LR - 8)], [LX + d[0] * (LR - 8), LY + d[1] * (LR - 8)]], 4, '#7a5a3a', 0.2));
    // la table de nuit : une lampe à lave, un bâton d'encens
    S.box(x, r, 742, 742, 868, 846, '#6b4c33', 5); S.box(x, r, 736, 730, 874, 748, '#7a5a3a', 4);
    K.shape(x, r, [[768, 730], [786, 640], [806, 640], [824, 730]], '#3a2f4a', 4); K.shape(x, r, [[772, 640], [820, 640], [812, 622], [780, 622]], C.BRASS, 3);
    K.shape(x, r, [[776, 730], [790, 660], [802, 660], [816, 730]], 'rgba(232,132,44,0.35)', 0);
    K.line(x, r, [[850, 730], [858, 676]], 2, '#5b3f2a', 0.2); K.blob(x, r, 858, 674, 2.5, 2.5, C.ORANGE, 0);
    // le lit vu du pied, en grand : la tête de lit, le matelas, l'édredon rouge étoilé
    at(x, () => {
      K.shape(x, r, [[-58, 6], [58, 6], [58, 40], [-58, 40]], BED, 5); K.line(x, r, [[-50, 16], [50, 16]], 2, INK, 0.35);
      [-1, 1].forEach(m => { K.shape(x, r, [[m * 56, -4], [m * 66, -4], [m * 66, 46], [m * 56, 46]], BED, 4); K.blob(x, r, m * 61, -9, 6, 6, C.YELLOW, 3); });
      K.shape(x, r, [[-58, 36], [58, 36], [70, 58], [-70, 58]], C.RED, 5);
      K.blob(x, r, -40, 40, 15, 5, C.CREAM, 3.5);
      K.shape(x, r, [[-70, 56], [70, 56], [70, 88], [52, 96], [34, 90], [16, 97], [0, 91], [-16, 97], [-34, 90], [-52, 96], [-70, 88]], C.RED, 5);
      [[-48, 72, 0.5], [-18, 78, 0.45], [22, 70, 0.5], [50, 80, 0.45], [36, 46, 0.35]].forEach(q => star4(x, r, q[0], q[1], q[2], C.YELLOW));
      [-1, 1].forEach(m => K.shape(x, r, [[m * 56, 94], [m * 64, 94], [m * 64, 104], [m * 56, 104]], BED, 3.5));
    });
    // la lumière : la nuit, la lampe à lave, la lucarne qui pose un rond de lune sur le plancher, et lui qui éclaire un peu
    const MOON = [[110, 360], [270, 360], [560, 1100], [180, 1100]];
    P.ombre(x, CX, 880, 230, 26, 0.6);
    P.lumiere(x, { ombre: '#1c2060', force: 0.22, flou: 26, feux: [{ x: 560, y: 470, r: 520, k: 1, c: '255,236,180', a: 0.2 }, { x: 796, y: 690, r: 330, k: 0.9, c: '232,132,44', a: 0.45 }, { x: 190, y: 430, r: 250, k: 0.9, c: '150,180,255', a: 0.3 }, { x: 1313, y: 560, r: 760, k: 0.6 }, { x: 380, y: 960, r: 420, sy: 0.4, k: 0.7 }], formes: [c => P.poly(c, MOON, 'rgba(255,255,255,0.55)')] });
    P.rayon(x, MOON, '150,180,255', 0.1, 26);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '20,20,80');
    S.support(x, r, 'feuille');
  });

  // ---------- lui : la réponse « recevoir ses mains ». Il sautille en mesure (bob court)
  const figure = S.piece('lui', 430, 270, 260, 492, (x, r) => at(x, () => {
    [-1, 1].forEach(m => K.blob(x, r, m * 10, 50, 8, 4.5, FLESH, 3));
    K.shape(x, r, [[-16, -62], [16, -62], [22, -40], [28, 10], [32, 46], [18, 49], [0, 46], [-18, 49], [-32, 46], [-28, 10], [-22, -40]], ROBE, 5);
    K.line(x, r, [[-6, -20], [-10, 40]], 2, INK, 0.35); K.line(x, r, [[8, -10], [12, 40]], 2, INK, 0.35);
    K.line(x, r, [[-24, -18], [0, -14], [24, -18]], 3, C.YELLOW, 1); K.line(x, r, [[4, -15], [2, 4]], 2.5, C.YELLOW, 1);
    K.line(x, r, [[22, -78], [26, -104], [20, -118]], 2.5, INK, 1);
    christHead(x, r, 0, -86, 1.0, 0.75);
    [-1, 1].forEach(m => K.shape(x, r, [[m * 14, -60], [m * 27, -58], [m * 40, -40], [m * 38, -28], [m * 28, -30], [m * 24, -48], [m * 18, -52]], ROBE, 4.5));
    [12, 15, 18, 21, 24, 27, 30].forEach((len, i) => { const xx = -21 + i * 6; K.shape(x, r, [[xx, -72], [xx + 6, -72], [xx + 6, -72 + len], [xx, -72 + len]], PAN, 2.4); K.blob(x, r, xx + 3, -72, 1.6, 1.1, INK, 0); });
    K.line(x, r, [[-22, -63], [22, -63]], 3, C.RED, 1);
    [-1, 1].forEach(m => { K.blob(x, r, m * 25, -55, 7, 7.5, FLESH, 3.5); K.line(x, r, [[m * 21, -62], [m * 19, -55]], 2, INK, 0.8); });
  }));
  // ---------- la lucarne et sa longue-vue : la réponse « regarder par la lucarne »
  const scope = S.piece('lucarne', 70, 300, 260, 560, (x, r) => {
    // le trépied
    [[96, 846], [150, 850], [206, 844]].forEach(f => K.line(x, r, [[150, 700], f], 6, '#5b3f2a', 0.2));
    K.blob(x, r, 150, 700, 10, 8, C.BRASS, 3);
    // le tube, pointé vers la lucarne
    x.save(); x.translate(150, 694); x.rotate(-1.15);
    S.box(x, r, -60, -16, 120, 16, C.BRASS, 5); S.box(x, r, 120, -20, 150, 20, '#b9862a', 4); S.box(x, r, -84, -10, -60, 10, '#7a5a3a', 4);
    [0, 50].forEach(xx => K.line(x, r, [[xx, -16], [xx, 16]], 2.5, INK, 0.3));
    x.restore();
  });
  S.objet({ option: 0, piece: figure, tag: [566, 948, 410, 124], bob: 5, bobT: 0.8, son: 'soin' });
  S.objet({ option: 1, piece: scope, tag: [180, 948, 320, 124], son: 'verre' });

  // ---------- ce qui bouge
  // l'auréole au bout de son fil : elle sautille avec lui, et tangue
  const halo = S.piece('aureole', 480, 230, 160, 104, (x, r) => at(x, () => haloRing(x, r, 0, -122, 22, 6, 4)));
  S.calque({ frames: [halo], devant: true, bob: 5, bobT: 0.8, rot: 6, rotT: 1.6, px: 0.5, py: 0.5 });
  // les notes de la flûte, qui montent et s'effacent
  const note = (x, r, nx, ny, k) => { K.blob(x, r, nx, ny, 4.2 * k, 3.2 * k, C.CREAM, 0); K.line(x, r, [[nx + 3.6 * k, ny], [nx + 3.6 * k, ny - 15 * k], [nx + 10 * k, ny - 11 * k]], 2.4, C.CREAM, 1); };
  const notes = f => S.piece('notes_' + f, 640, 150, 240, 260, (x, r) => at(x, () => { const d = f * 6; note(x, r, 38 + f * 3, -84 - d, 1); note(x, r, 50 + f * 2, -102 - d, 0.85); note(x, r, 60 - f * 2, -118 - d, 0.7); }));
  S.calque({ frames: [notes(0), notes(1), notes(2), notes(3)], durees: [0.3, 0.3, 0.3, 0.3], alphaMin: 0.35, alphaT: 1.2, devant: true });
  // les cinq singes qui dansent en rond autour de ses jambes : huit images pour un cinquième de tour (la ronde reboucle sans à-coup).
  // Ceux du fond (derrière lui) sont plus petits ; ceux de devant passent par-dessus sa robe.
  const RCX = CX, RCY = CY + 50 * KK - 14, RX = 72 * KK, RY = 30 * KK;
  const ring = (f, front) => S.piece('ronde_' + (front ? 'devant_' : 'fond_') + f, RCX - RX - 70, RCY - RY - 110, 2 * RX + 140, 2 * RY + 180, (x, r) => {
    const th = f / 8 * (Math.PI * 2 / 5);
    const ms = [];
    for (let i = 0; i < 5; i++) { const a = th + i * Math.PI * 2 / 5 + 0.3; ms.push({ a, s: Math.sin(a), i }); }
    ms.sort((p, q) => p.s - q.s).forEach(m => {
      if ((m.s >= 0) !== front) return;
      const k = 0.78 + 0.3 * (m.s + 1) / 2, hop = ((f + m.i) % 2) * 10;
      U.at(x, RCX + Math.cos(m.a) * RX, RCY + m.s * RY - 40 * k - hop, k * 1.05, () => monkey(x, K.rnd(40 + m.i), (f + m.i) % 2));
    });
  });
  const fr = [0, 1, 2, 3, 4, 5, 6, 7];
  S.calque({ frames: fr.map(f => ring(f, false)), durees: fr.map(() => 0.16) });
  S.calque({ frames: fr.map(f => ring(f, true)), durees: fr.map(() => 0.16), devant: true });
  // la lampe à lave : trois bulles qui montent, la lueur qui respire
  const lava = f => S.piece('lave_' + f, 760, 600, 76, 140, (x, r) => { [[790, 712 - f * 22, 9], [800, 690 - f * 16, 7], [794, 672 + f * 10, 6]].forEach(b => K.blob(x, r, b[0], b[1], b[2], b[2] * 1.3, C.ORANGE, 0)); });
  S.calque({ frames: [lava(0), lava(1), lava(2), lava(1)], durees: [0.8, 0.8, 0.8, 0.8] });
  const lamp = S.piece('lueur', 676, 560, 240, 240, (x, r) => S.glow(x, 796, 680, 110, 0.35, '232,132,44'));
  S.calque({ frames: [lamp], alphaMin: 0.3, alphaT: 3.2 });
  // l'encens
  const smoke = f => S.piece('encens_' + f, 820, 540, 80, 140, (x, r) => { const d = f ? 8 : -8; K.line(x, r, [[858, 672], [858 + d, 640], [858 - d, 610], [858 + d, 580], [856, 556]], 3, '#d8d2e6', 1); });
  S.calque({ frames: [smoke(0), smoke(1)], durees: [0.9, 0.9], alphaMin: 0.2, alphaT: 2.4, bob: -6, bobT: 1.8 });
  // par la lucarne, la Porte, toute petite, qui luit au loin
  const door = S.piece('porte_loin', 196, 380, 60, 60, (x, r) => { S.glow(x, 226, 408, 26, 0.9, '255,214,120'); K.shape(x, r, [[220, 416], [220, 400], [226, 394], [232, 400], [232, 416]], C.YELLOW, 2); });
  S.calque({ frames: [door], alphaMin: 0.25, alphaT: 2.6 });
  // les étoiles du papier peint qui clignent
  S.halo(560, 300, 210, { c: 'or', min: 0.5, T: 2.4 });
  S.partage('scene_poudre', 120, 320, 620, 620, { bob: 30, bobT: 15, bx: 20, alphaMin: 0.2, alphaT: 6 });
  const tw = k => S.piece('etoiles_' + k, 0, 40, 860, 760, (x, r) => { const rr = K.rnd(80 + k); for (let i = 0; i < 10; i++) { const sx = 10 + rr() * 840, sy = 60 + rr() * 720; if (sx < 500 && sy < 285) continue; K.line(x, r, [[sx - 6, sy], [sx + 6, sy]], 2.4, '#fffbe8', 0.1); K.line(x, r, [[sx, sy - 6], [sx, sy + 6]], 2.4, '#fffbe8', 0.1); } });
  S.calque({ frames: [tw(0), tw(1), ''], durees: [0.7, 0.7, 0.5] });
  // les bruits : sa flûte, et les singes qui piaillent
  S.bruit('flute', 6.5, 0.35, 0.4);
  S.bruit('singes', 4.4, 0.16, 2.3);
};
