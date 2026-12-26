// Le Péage (un combat sur huit) : la route d'or est coupée par le bras d'un ange douanier, trop grand pour sa guérite.
// Refait le 24 décembre (Loïc : « je trouve la carte du péage vraiment moche […] il est vraiment trop long ») : trois réponses au lieu de six,
// une chose du lieu pour chacune : l'épée plantée dans le nuage (se battre), la main tendue pleine de pièces (payer), les deux cartes mortes au
// boulet (porter le fardeau). Le dessin sort du moule des cartes : aplats vermillon, cobalt, ocre et crème, gros trait, comme Gabriel.
// Compte rendu (S.vue() === 'info') : le bras est levé, la route est libre.
window.SCENES = window.SCENES || {};
window.SCENES.lieu_peage = S => {
  const { C, K, P } = S, G = window.CARTE;
  const NUIT = '#1b1526', PEAU2 = '#c98f68';
  S.sansFiche();
  S.textes({
    name: 'Le Péage', mode: 'Public', vocal: false,
    text: 'Un ange barre la route.',
    rules: 'Un seul volontaire suffit. À égalité, le Chef tranche.',
    options: [{ label: 'Se battre', text: 'Il y a des cartes à gagner.' }, { label: 'Payer', text: 'Chacun donne 25 pièces, ou sa bourse entière.' },
      { label: 'Porter le fardeau', text: 'Toi seul : 2 cartes mortes dans ton jeu.' }],
  });
  S.layout('objets');

  // ---------- les morceaux
  // un doigt trop long, à deux phalanges
  const doigt = (x, r, pts, w) => { K.line(x, r, pts, w + 8, C.INK, 0.4); K.line(x, r, pts, w, C.FLESH, 0.4); };
  // une manche rayée, de (x0, y0) à (x1, y1) : la barrière
  const manche = (x, r, x0, y0, x1, y1, w0, w1) => {
    const a = Math.atan2(y1 - y0, x1 - x0), L = Math.hypot(x1 - x0, y1 - y0);
    x.save(); x.translate(x0, y0); x.rotate(a);
    const bord = [[0, -w0 / 2], [L, -w1 / 2], [L, w1 / 2], [0, w0 / 2]];
    G.reflet(S, x, r, bord, ['#fffaf0', '#f3e8cf', '#c9b896'], [0, -w0 / 2, 0, w0 / 2], 0);
    P.dans(x, r, bord, 0, () => { const n = 7, p = L / n; for (let i = 0; i < n; i++) G.reflet(S, x, r, [[i * p + 14, -w0], [i * p + 14 + p * 0.5, -w0], [i * p - 14 + p * 0.5, w0], [i * p - 14, w0]], ['#e4553a', '#c2412b', '#8a2a20'], [0, -w0 / 2, 0, w0 / 2], 3); });
    K.shape(x, r, bord, null, 6);
    // le poignet d'or
    G.reflet(S, x, r, [[L - 8, -w1 / 2 - 7], [L + 20, -w1 / 2 - 7], [L + 20, w1 / 2 + 7], [L - 8, w1 / 2 + 7]], G.OR, [0, -w1 / 2, 0, w1 / 2], 5);
    x.restore();
  };
  // la main qui dit halte : la paume face à nous, un œil dedans. cx, cy : le milieu de la paume ; rot : son inclinaison
  const PAUME = { bas: [884, 556, 0], leve: [594, 219, 0.62] };
  const halte = (x, r, p) => {
    x.save(); x.translate(p[0], p[1]); x.rotate(p[2]);
    doigt(x, r, [[-26, 6], [-50, -22], [-56, -58]], 15);                                             // le pouce
    [[-20, -26, -30, -92, -28, -132], [-6, -32, -8, -106, -4, -152], [10, -30, 14, -100, 20, -142], [24, -22, 34, -78, 42, -112]].forEach(q => doigt(x, r, [[q[0], q[1]], [q[2], q[3]], [q[4], q[5]]], 14));
    P.forme(x, r, K.ellipsePts(0, 0, 37, 40, 26), C.FLESH, PEAU2, 6);
    K.almond(x, r, 0, 2, 25, 15, C.RED, 0, true, 1);
    x.restore();
  };
  // une aile en éventail, un œil par plume, comme celles de Gabriel
  const aile = (x, r, cx, cy, a0, a1, n, l0, l1) => {
    for (let i = 0; i < n; i++) {
      const t = i / (n - 1), a = (a0 + (a1 - a0) * t) * Math.PI / 180, L = l0 + (l1 - l0) * Math.sin(t * Math.PI * 0.75 + 0.35), w = 31;
      x.save(); x.translate(cx, cy); x.rotate(a);
      G.reflet(S, x, r, [[20, -9], [L * 0.62, -w], [L * 0.9, -w * 0.72], [L, 0], [L * 0.9, w * 0.72], [L * 0.62, w], [20, 9]], ['#e2d3ba', '#fbf4e4', '#f6ecd6'], [30, 0, L, 0], 5);
      K.line(x, r, [[44, 0], [L * 0.52, 0]], 2, C.INK, 0.6);
      K.almond(x, r, L * 0.73, 0, 19, 12, i % 3 === 1 ? C.RED : C.BLUE, -a + (i % 2 ? 0.14 : -0.12), false, 1);
      x.restore();
    }
  };
  const TETE = [235, 506];

  S.decor((x, r) => {
    const leve = S.vue() === 'info';
    G.ciel(S, x, { ground: 636, seed: 43, heure: 'soir', sx: 700, sy: 540, loinX: 1500 });
    // au bout de la route : une petite porte ouverte, pleine de lumière
    P.lueur(x, 700, 560, 260, '255,238,170', 0.6);
    const route = [[668, 628], [732, 628], [1130, 1090], [270, 1090]];
    P.forme(x, r, [[650, 634], [650, 520], [664, 490], [700, 474], [736, 490], [750, 520], [750, 634]], '#fff3d6', '#d9b98e', 5);
    P.forme(x, r, [[668, 634], [668, 530], [682, 506], [700, 498], [718, 506], [732, 530], [732, 634]], '#fffef0', '#ffe596', 4);
    K.almond(x, r, 700, 486, 9, 5, C.RED, 0, false, 1);
    // la route d'or, ses dalles, ses bords
    P.forme(x, r, route, '#fbe08a', '#c08a2c', 6);
    P.dans(x, r, route, 0, () => {
      [650, 680, 722, 778, 852, 950].forEach((y, i) => { x.save(); x.globalAlpha = 0.6; K.line(x, r, [[200, y], [1200, y]], 2 + i * 0.5, '#6e4312', 1.4); x.restore(); });
      [-0.6, -0.2, 0.2, 0.6].forEach(t => { x.save(); x.globalAlpha = 0.45; K.line(x, r, [[700 + t * 32, 628], [700 + t * 430, 1090]], 3, '#6e4312', 1); x.restore(); });
      P.lueur(x, 700, 640, 300, '255,250,210', 0.55, 0.5);
    });
    K.shape(x, r, route, null, 6);
    // les gros flocons du nuage mordent sur la route, au premier plan
    [[1100, 1130, 400, 130]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#fbecdc', 4.5, { ventre: '170,100,130', ventreA: 0.45 }));

    // ---------- la guérite
    P.ombre(x, 250, 944, 250, 26, 0.5, '#3a1f4a');
    // l'ange n'y tient pas : ses ailes sortent des deux côtés, et sa gloire dépasse du toit
    x.save(); K.rays(x, r, 235, 316, 148, 196, 232, 26, C.YELLOW, C.RED, 3); x.restore(); G.reflet(S, x, r, K.ellipsePts(235, 316, 152, 152, 40), ['#f6cf66', '#e0ab35', '#c48c22'], [0, 164, 0, 400], 6);
    aile(x, r, 330, 500, -78, 14, 7, 190, 268);
    aile(x, r, 140, 500, 258, 166, 7, 190, 268);
    // le corps de la guérite : planches bleues, montants crème
    const caisse = [[92, 330], [378, 330], [388, 936], [82, 936]];
    G.reflet(S, x, r, caisse, ['#1c3a70', '#3563ab', '#2b4f8f', '#1a3464'], [82, 0, 388, 0], 7);
    P.dans(x, r, caisse, 0, () => { [150, 206, 264, 322].forEach(q => K.line(x, r, [[q, 640], [q, 936]], 3, '#142a52', 1)); });
    [[82, 112], [358, 388]].forEach(q => G.reflet(S, x, r, [[q[0] + 2, 330], [q[1] - 2, 330], [q[1], 936], [q[0], 936]], ['#fff8e6', '#efe0c0', '#c4ab84'], [q[0], 0, q[1], 0], 5));
    G.reflet(S, x, r, [[66, 926], [404, 926], [412, 956], [58, 956]], G.BOIS, [0, 926, 0, 956], 6);
    // le nuage mord sur son pied
    [[330, 1110, 330, 150], [40, 1130, 420, 200]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#fbecdc', 4.5, { ventre: '170,100,130', ventreA: 0.45 }));
    // la fenêtre : le noir, puis l'ange
    const vitre = [[126, 386], [344, 386], [344, 652], [126, 652]];
    P.forme(x, r, vitre, '#2a2038', NUIT, 6);
    P.dans(x, r, vitre, 0, () => {
      P.halo(x, 235, 470, 190, '255,190,110', 0.5);
      // la robe, couverte d'yeux
      P.forme(x, r, [[150, 660], [172, 592], [300, 592], [322, 660]], '#d2492f', '#8a2a20', 6);
      [[190, 630, 12], [235, 620, 15], [282, 630, 12]].forEach(e => K.almond(x, r, e[0], e[1], e[2], e[2] * 0.62, C.YELLOW, 0, false, 1));
      // la tête sans visage : un seul œil, et la casquette
      P.forme(x, r, K.ellipsePts(TETE[0], TETE[1], 66, 80, 30), '#f3cfa6', PEAU2, 7);
      K.almond(x, r, TETE[0], TETE[1] + 6, 47, 30, C.RED, 0, true, 1);
      [[196, 560, 8], [274, 560, 8], [235, 570, 9]].forEach(e => K.almond(x, r, e[0], e[1], e[2], e[2] * 0.6, C.BLUE, 0, false, 1));
      P.forme(x, r, [[166, 462], [160, 418], [196, 398], [274, 398], [310, 418], [304, 462]], '#3563ab', '#1a3464', 6);
      G.reflet(S, x, r, [[164, 444], [306, 444], [304, 464], [166, 464]], G.OR, [0, 444, 0, 464], 4);
      P.forme(x, r, [[158, 464], [312, 464], [290, 484], [180, 484]], '#2a2438', '#0f0c16', 5);
      K.blob(x, r, 235, 424, 15, 15, C.YELLOW, 4); K.almond(x, r, 235, 424, 10, 6, C.RED, 0, false, 1);
    });
    K.shape(x, r, vitre, null, 7);
    // le toit : un auvent à festons, une boule d'or
    P.forme(x, r, [[46, 338], [120, 236], [350, 236], [424, 338]], '#e4553a', '#a83424', 7);
    P.dans(x, r, [[46, 338], [120, 236], [350, 236], [424, 338]], 0, () => [0, 1, 2].forEach(i => K.shape(x, r, [[136 + i * 76, 230], [174 + i * 76, 230], [174 + i * 108 - 24, 344], [112 + i * 108 - 24, 344]], '#f6ead0', 4)));
    K.shape(x, r, [[46, 338], [120, 236], [350, 236], [424, 338]], null, 7);
    for (let i = 0; i < 7; i++) P.forme(x, r, [[46 + i * 54, 336], [100 + i * 54, 336], [98 + i * 54, 358], [73 + i * 54, 374], [48 + i * 54, 358]], i % 2 ? '#fbf1da' : '#d64a32', i % 2 ? '#d8c39a' : '#9c3122', 5);
    G.reflet(S, x, r, [[222, 238], [248, 238], [242, 204], [228, 204]], G.OR, [222, 0, 248, 0], 4); G.reflet(S, x, r, K.ellipsePts(235, 190, 20, 20, 24), G.OR, [220, 174, 250, 208], 5);
    // l'enseigne, clouée sous le guichet
    P.forme(x, r, [[122, 738], [348, 734], [350, 812], [120, 814]], '#f8eed6', '#d9c49a', 6); K.shape(x, r, [[131, 747], [340, 743], [341, 803], [130, 805]], null, 2);
    S.text(x, 'PÉAGE', 235, 775, 46, C.RED, { spacing: 6, max: 196 });
    [[134, 750], [337, 747], [338, 800], [133, 802]].forEach(q => K.blob(x, r, q[0], q[1], 3.5, 3.5, C.BRASS, 1.5));
    // la tablette du guichet et sa petite cloche
    P.portee(x, c => P.poly(c, [[70, 652], [402, 652], [402, 686], [70, 686]], '#000'), 0, 12, 8, 0.45);
    G.reflet(S, x, r, [[62, 650], [408, 650], [402, 684], [68, 684]], ['#b98352', '#8a5a36', '#4a2c1a'], [0, 650, 0, 684], 6);
    G.reflet(S, x, r, K.ellipsePts(128, 650, 26, 26, 14, Math.PI, Math.PI * 2).concat([[154, 650]]), G.OR, [104, 624, 152, 652], 5); K.blob(x, r, 128, 622, 5, 5, C.YELLOW, 3);

    // ---------- la barrière : son bras
    // la fourche qui le porte
    P.ombre(x, 772, 908, 60, 10, 0.45, '#3a1f4a');
    G.reflet(S, x, r, [[760, 606], [782, 606], [786, 904], [756, 904]], ['#fff8e6', '#efe0c0', '#a78c66'], [756, 0, 786, 0], 5);
    K.line(x, r, [[742, 566], [746, 598], [771, 612], [796, 598], [800, 566]], 15, C.INK, 0.4); K.line(x, r, [[742, 566], [746, 598], [771, 612], [796, 598], [800, 566]], 7, C.YELLOW, 0.4);
    if (leve) { manche(x, r, 322, 566, 556, 268, 62, 46); halte(x, r, PAUME.leve); }
    else {
      P.portee(x, c => P.poly(c, [[340, 560], [900, 560], [900, 610], [340, 610]], '#000'), 6, 250, 16, 0.22, '#5a2a10');
      manche(x, r, 322, 570, 836, 574, 62, 46); halte(x, r, PAUME.bas);
    }
    G.lumiere(S, x, { cx: 470, cy: 600, r: 860, force: 0.3, feux: [{ x: 235, y: 500, r: 260, k: 1, c: '255,200,120', a: 0.2 }, { x: 640, y: 900, r: 420, k: 0.8 }] });
    S.support(x, r, 'pierre');
  });

  // ---------- les trois réponses
  // se battre : l'épée plantée dans le nuage, au bout de la barrière
  const epee = S.piece('epee', 814, 640, 130, 350, (x, r) => { x.translate(-38, 0);
    P.ombre(x, 916, 966, 56, 9, 0.5, '#3a1f4a');
    G.reflet(S, x, r, [[902, 762], [932, 762], [931, 946], [917, 970], [903, 946]], G.METAL, [902, 0, 932, 0], 6);
    K.line(x, r, [[917, 772], [917, 930]], 2.5, C.INK, 0.4);
    G.reflet(S, x, r, [[868, 742], [966, 742], [970, 764], [864, 764]], G.OR, [0, 742, 0, 764], 5.5);
    G.reflet(S, x, r, [[907, 684], [927, 684], [928, 742], [906, 742]], ['#5a1d16', '#c2412b', '#7c2420'], [906, 0, 928, 0], 5); [698, 712, 726].forEach(y => K.line(x, r, [[908, y + 4], [926, y - 3]], 2.5, C.INK, 0.4));
    G.reflet(S, x, r, K.ellipsePts(917, 670, 17, 17, 22), G.OR, [902, 656, 932, 686], 5); K.almond(x, r, 917, 670, 9, 6, C.BLUE, 0, false, 1);
    P.cumulus(x, r, 917, 984, 118, 42, '#fbecdc', 4, { ventre: '170,100,130', ventreA: 0.4 });
  });
  S.objet({ option: 0, piece: epee, son: 'coup_1' });
  // payer : une autre main, sortie de dessous la tablette, la paume pleine de pièces
  const main = S.piece('main', 350, 636, 270, 200, (x, r) => {
    const piece = (cx, cy, w, h) => { G.reflet(S, x, r, K.ellipsePts(cx, cy + 5, w, h, 20), ['#a87a22', '#8a6018'], [0, cy, 0, cy + 10], 4); G.reflet(S, x, r, K.ellipsePts(cx, cy, w, h, 20), G.OR, [cx - w, cy - h, cx + w, cy + h], 4); };
    // la manche jaune
    G.reflet(S, x, r, [[362, 716], [452, 738], [446, 796], [362, 780]], ['#f6cf66', '#e0ab35', '#a87a22'], [0, 716, 0, 796], 6);
    G.reflet(S, x, r, [[442, 730], [464, 734], [458, 802], [436, 798]], ['#e4553a', '#c2412b', '#8a2a20'], [0, 730, 0, 802], 5);
    // le pouce derrière, les pièces, puis la paume et ses longs doigts qui se recourbent
    doigt(x, r, [[476, 756], [490, 722], [512, 704]], 15);
    [[506, 744, 22, 9], [546, 742, 22, 9], [526, 730, 22, 9], [522, 712, 22, 9], [530, 696, 22, 9]].forEach(q => piece(q[0], q[1], q[2], q[3]));
    P.forme(x, r, [[456, 750], [500, 756], [560, 752], [578, 768], [552, 792], [496, 800], [456, 788]], C.FLESH, PEAU2, 6);
    [[552, 762, 588, 756, 604, 724], [556, 772, 596, 770, 612, 742]].forEach(q => doigt(x, r, [[q[0], q[1]], [q[2], q[3]], [q[4] - 4, q[5]]], 13));
    K.almond(x, r, 508, 778, 16, 9, C.RED, 0, false, 1);
  });
  S.objet({ option: 1, piece: main, son: 'or', bob: 4, bobT: 3.2 });
  // porter le fardeau : deux cartes mortes, enchaînées à un boulet
  const fardeau = S.piece('fardeau', 440, 806, 290, 214, (x, r) => {
    P.ombre(x, 590, 1000, 130, 14, 0.55, '#3a1f10');
    const carte = (cx, cy, rot) => { x.save(); x.translate(cx, cy); x.rotate(rot);
      G.reflet(S, x, r, [[-50, -78], [50, -78], [50, 78], [-50, 78]], ['#a39cab', '#7d7688', '#57506a'], [-50, -78, 50, 78], 6); K.shape(x, r, [[-40, -68], [40, -68], [40, 68], [-40, 68]], null, 2.5);
      // un crâne d'ange : deux croix à la place des yeux, une bouche cousue
      P.forme(x, r, [[-26, -20], [-20, -44], [0, -52], [20, -44], [26, -20], [16, 4], [-16, 4]], '#e6dfd2', '#b3aab4', 4);
      [-12, 12].forEach(d => { K.line(x, r, [[d - 7, -31], [d + 7, -17]], 4, C.INK, 0.4); K.line(x, r, [[d + 7, -31], [d - 7, -17]], 4, C.INK, 0.4); });
      K.line(x, r, [[-12, -4], [12, -4]], 3, C.INK, 0.4); [-8, 0, 8].forEach(d => K.line(x, r, [[d, -8], [d, 0]], 2, C.INK, 0.2));
      K.line(x, r, [[-24, 30], [24, 30]], 3, '#2c2638', 0.5); K.line(x, r, [[-18, 44], [18, 44]], 3, '#2c2638', 0.5); x.restore(); };
    carte(522, 908, -0.2); carte(588, 904, 0.12);
    // la chaîne en travers, le boulet devant
    const maillon = (cx, cy, rot) => { x.save(); x.translate(cx, cy); x.rotate(rot); K.ring(x, r, 0, 0, 13, 8, 7, 3.4, '#8d95a0', 3); x.restore(); };
    for (let i = 0; i < 9; i++) maillon(470 + i * 20, 944 + Math.sin(i / 8 * Math.PI) * 14 - i * 0.5, i % 2 ? 0.5 : -0.25);
    G.reflet(S, x, r, K.ellipsePts(664, 956, 45, 45, 30), ['#6d6680', '#352e44', '#120e1a'], [634, 916, 690, 1000], 6);
    x.save(); x.globalAlpha = 0.7; K.line(x, r, [[638, 938], [646, 926], [658, 920]], 6, '#c9c2da', 0.6); x.restore();
    K.ring(x, r, 652, 912, 12, 10, 6, 5, '#8d95a0', 3);
  });
  S.objet({ option: 2, piece: fardeau, son: 'chaine' });

  // ---------- ce qui bouge. Les paupières commencent ouvertes : invisibles sur un compte rendu, où le bras est ailleurs
  const lid = (nom, cx, cy, w, rot, fn) => S.piece(nom, cx - w - 14, cy - w, 2 * w + 28, 2 * w, (x, r) => { x.save(); x.translate(cx, cy); x.rotate(rot); fn(x, r); x.restore(); });
  const paupiere = (w, h, c) => (x, r) => { K.shape(x, r, [[-w, 0], [-w * 0.55, -h * 0.8], [0, -h], [w * 0.55, -h * 0.8], [w, 0], [w * 0.55, h * 0.8], [0, h], [-w * 0.55, h * 0.8]], c, Math.max(2.5, w * 0.13)); K.line(x, r, [[-w * 0.92, 2], [-w * 0.5, h * 0.42], [w * 0.5, h * 0.42], [w * 0.92, 2]], Math.max(3, w * 0.12), C.INK, 0.5); };
  S.calque({ frames: ['', lid('paupiere_tete', TETE[0], TETE[1] + 6, 47, 0, paupiere(48, 31, '#e6b88c'))], durees: [4.6, 0.16], phase: 0 });
  S.calque({ frames: ['', lid('paupiere_main', PAUME.bas[0], PAUME.bas[1] + 2, 26, 0, paupiere(26, 16, '#dca67c'))], durees: [3.1, 0.15], phase: 0 });
  // une pièce qui saute dans la main tendue
  const saut = S.piece('piece', 500, 640, 60, 60, (x, r) => { G.reflet(S, x, r, K.ellipsePts(530, 670, 19, 19, 24), G.OR, [512, 652, 548, 690], 4.5); K.almond(x, r, 530, 670, 10, 6, C.RED, 0, false, 1); });
  S.calque({ frames: [saut], bob: 15, bobT: 1.6 });
  // la lanterne du toit
  S.calque({ frames: [S.piece('lanterne', 398, 356, 52, 96, (x, r) => { K.line(x, r, [[424, 358], [424, 382]], 4, C.INK, 0.3); G.reflet(S, x, r, [[408, 384], [440, 384], [444, 392], [404, 392]], G.OR, [404, 0, 444, 0], 3.5); P.forme(x, r, [[410, 392], [438, 392], [442, 432], [406, 432]], '#fff6c8', '#ffc65a', 4); G.reflet(S, x, r, [[404, 432], [444, 432], [438, 442], [410, 442]], G.OR, [404, 0, 444, 0], 3.5); })], px: 0.5, py: 0.02, rot: 5, rotT: 3.7 });
  S.halo(424, 412, 120, { min: 0.6, T: 2.6 });
  G.vie(S, { sx: 700, sy: 540, ground: 636, sansNuage: true });
  S.bruit('ange_elan', 7.5, 0.12, 2);
  S.bruit('hotel_cloche', 11, 0.14, 5);
};
