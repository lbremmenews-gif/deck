// La Société de la Terre Plate : une salle des fêtes, une banderole « MEMBRES SUR TOUT LE GLOBE », une carte du monde en forme de pizza
// qui tourne lentement sur son pied. Les deux réponses sont les deux pétitions sur leur pupitre : « La Terre est plate » (une feuille bien à plat)
// et « La Terre est ronde » (une feuille roulée en boule). Le micro grésille, on froisse du papier.
window.SCENES = window.SCENES || {};
window.SCENES.terre_plate = S => {
  const { C, K, P } = S;
  S.layout('objets');
  S.sansFiche();
  const JOUR = [[520, 420], [640, 420], [900, 1100], [560, 1100]];
  S.decor((x, r) => {
    // la salle des fêtes, en fin d'après-midi : lambris, parquet, une guirlande d'ampoules, le soleil qui entre par la fenêtre du fond
    P.ciel(x, 0, 700, [[0, '#d9c49a'], [1, '#ecdcb8']]);
    for (let i = 0; i < 24; i++) K.line(x, r, [[i * 84, 0], [i * 84, 560]], 1.4, '#c9b488', 0.5);
    P.forme(x, r, [[-10, 560], [1930, 560], [1930, 704], [-10, 704]], '#a87a4a', '#6a4426', 5); for (let i = 0; i < 16; i++) K.shape(x, r, [[i * 126 + 14, 582], [i * 126 + 112, 582], [i * 126 + 112, 690], [i * 126 + 14, 690]], null, 2);
    // la fenêtre : dehors, l'horizon. Il est parfaitement droit, bien sûr.
    P.forme(x, r, [[500, 420], [660, 420], [660, 560], [500, 560]], '#7a5a3a', '#4a3020', 5); P.ciel(x, 432, 548, [[0, '#8fc0e0'], [0.62, '#fbe6b0'], [0.63, '#6a9a5a'], [1, '#4a7a4a']], 512, 648); K.line(x, r, [[580, 432], [580, 548]], 4, '#4a3020', 0.1); K.line(x, r, [[512, 490], [648, 490]], 4, '#4a3020', 0.1);
    P.plancher(x, r, 700, 1090, 700, { c0: '#c9a06a', c1: '#5a3a20', n: 18, vy: 380, large: 3800 });
    // des chaises empilées, un balai : on a rangé après la dernière réunion
    [0, 1, 2].forEach(k => { K.line(x, r, [[790, 700 - k * 16], [790, 600 - k * 16]], 5, '#3a3a44', 0.2); K.shape(x, r, [[780, 640 - k * 16], [850, 640 - k * 16], [856, 652 - k * 16], [776, 652 - k * 16]], '#c2412b', 3); }); K.line(x, r, [[850, 700], [850, 652]], 5, '#3a3a44', 0.2);
    // la banderole
    P.ombre(x, 450, 392, 420, 14, 0.3);
    P.forme(x, r, [[40, 300], [860, 300], [850, 380], [50, 384]], '#fbf2d8', '#e0cfa0', 5);
    S.text(x, 'SOCIÉTÉ DE LA TERRE PLATE', 450, 326, 24, C.RED, { spacing: 3, max: 760 });
    S.text(x, 'MEMBRES SUR TOUT LE GLOBE', 450, 360, 17, C.INK, { spacing: 4, max: 760 });
    // les guirlandes
    for (let k = 0; k < 2; k++) for (let i = 0; i < 9; i++) K.shape(x, r, [[70 + i * 90, 400 + k * 30], [110 + i * 90, 400 + k * 30], [90 + i * 90, 430 + k * 30]], [C.RED, C.YELLOW, C.BLUE][(i + k) % 3], 2);
    // le pied de la carte-pizza
    P.ombre(x, 660, 868, 90, 12, 0.45);
    K.line(x, r, [[650, 650], [650, 860]], 8, C.INK, 0.2); K.blob(x, r, 650, 864, 60, 12, C.GREY, 3);
    // à droite, la maquette du monde : un disque sur trois éléphants en peluche, l'eau tombe des bords dans un seau
    P.ombre(x, 1742, 962, 210, 18, 0.45); P.forme(x, r, [[1556, 806], [1926, 804], [1926, 838], [1556, 840]], '#d8483c', '#8a2834', 7); [1590, 1896].forEach(q => K.line(x, r, [[q, 840], [q, 956]], 15, C.INK, 0.3)); [[1656, 1], [1742, 1], [1828, -1]].forEach(q => { P.forme(x, r, K.ellipsePts(q[0], 762, 40, 34, 24), '#a8b4d8', '#6c78a8', 6); [-20, 20].forEach(d => K.line(x, r, [[q[0] + d, 784], [q[0] + d, 802]], 15, C.INK, 0.2)); P.forme(x, r, K.ellipsePts(q[0] - q[1] * 24, 748, 18, 22, 20), '#c4cce8', '#8c98c4', 5); K.line(x, r, [[q[0] - q[1] * 42, 758], [q[0] - q[1] * 52, 784], [q[0] - q[1] * 40, 796]], 8, C.INK, 0.4); K.blob(x, r, q[0] - q[1] * 34, 742, 3.5, 3.5, C.INK, 0); });
    P.forme(x, r, [[1580, 690], [1904, 690], [1880, 736], [1604, 736]], '#a8704c', '#6a4038', 6); P.forme(x, r, K.ellipsePts(1742, 688, 164, 44, 40), '#4fa8d0', '#3480b0', 7); [[1700, 676, 52, 15], [1796, 694, 40, 12], [1660, 700, 22, 7]].forEach(q => P.forme(x, r, K.ellipsePts(q[0], q[1], q[2], q[3], 20), '#6cc070', '#3f9058', 4)); [1582, 1902].forEach(q => { P.forme(x, r, [[q - 12, 694], [q + 12, 694], [q + 14, 800], [q - 14, 800]], '#a8e0f0', '#5ab0d8', 4.5); }); K.line(x, r, [[1742, 640], [1742, 400]], 4, C.INK, 0.3); K.rays(x, r, 1742, 420, 38, 50, 68, 12, '#f8d058', '#e8633f', 4); K.blob(x, r, 1742, 420, 38, 38, '#fbe49a', 5);
    // la lumière : le soir qui vient, le soleil de la fenêtre sur le parquet, les ampoules
    P.lumiere(x, { ombre: '#45264c', force: 0.24, flou: 20, feux: [{ x: 450, y: 420, r: 620, k: 0.9, c: '255,214,140', a: 0.16 }, { x: 580, y: 490, r: 260, k: 1 }, { x: 420, y: 760, r: 560, k: 0.8 }, { x: 1313, y: 560, r: 760, k: 0.7 }], formes: [c => P.poly(c, JOUR, '#fff')] });
    P.rayon(x, JOUR, '255,226,150', 0.2, 20);
    S.fiche(x);
    S.support(x, r, 'fiche');
    P.vignette(x, 0.24, 940, 580, 780, 1380, '30,14,30');
  });
  [0, 1, 2, 3, 4, 5, 6, 7].forEach(i => S.halo(96 + i * 100, 296, 34, { c: 'or', min: 0.45, T: 1.6 + (i % 3) * 0.5, phase: i * 0.4 }));
  { const jour = S.piece('jour', 480, 400, 460, 690, (x, r) => { P.rayon(x, JOUR, '255,236,170', 0.22, 18); P.poussiere(x, r, 540, 440, 860, 1040, 40, '255,244,200', { min: 1, max: 3 }); }, { brut: 1, doux: [40, 0, 0, 0] }); S.calque({ frames: [jour], alphaMin: 0.5, alphaT: 5 }); }
  // la carte du monde en forme de pizza : elle tourne
  const pizza = S.piece('pizza', 540, 470, 220, 220, (x, r) => {
    K.blob(x, r, 650, 580, 104, 104, '#e8b25a', 6); K.blob(x, r, 650, 580, 88, 88, '#5fa3b0', 3);
    [[620, 550, 30, 18], [680, 600, 24, 30], [640, 620, 18, 12], [690, 540, 16, 12]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[3], '#6f9a4a', 3));
    K.blob(x, r, 650, 580, 10, 10, '#f1e7cf', 2);
    for (let k = 0; k < 6; k++) K.line(x, r, [[650, 580], [650 + Math.cos(k) * 88, 580 + Math.sin(k) * 88]], 1.4, C.INK, 0.4);
  });
  S.calque({ frames: [pizza], rot: 25, rotT: 9, px: 0.5, py: 0.5 });
  // les deux pétitions, sur leur pupitre
  const desk = (cx, y) => { };
  const flat = S.piece('petition_plate', 80, 620, 300, 220, (x, r) => {
    S.box(x, r, 110, 760, 350, 840, C.WOOD, 5);
    K.shape(x, r, [[100, 740], [360, 730], [370, 764], [96, 772]], '#f6efdc', 4);
    S.text(x, 'PLATE', 232, 750, 20, C.INK, { spacing: 4 });
    K.line(x, r, [[260, 700], [300, 742]], 5, C.INK, 0.2);
  });
  S.objet({ option: 0, piece: flat, tag: [230, 930, 330, 118], son: 'feuilles' });
  const round = S.piece('petition_ronde', 400, 640, 260, 210, (x, r) => {
    S.box(x, r, 420, 760, 620, 840, C.WOOD, 5);
    K.blob(x, r, 500, 728, 44, 40, '#f6efdc', 4);
    for (let k = 0; k < 5; k++) { K.line(x, r, [[474 + k * 11, 712 - (k % 2) * 3], [482 + k * 11, 708 - (k % 2) * 3]], 1.4, C.INK, 0.5); K.line(x, r, [[470 + k * 12, 748 + (k % 2) * 3], [480 + k * 12, 752 + (k % 2) * 3]], 1.4, C.INK, 0.5); }
    S.text(x, 'RONDE', 500, 728, 14, C.INK, { spacing: 2, rot: -0.2 });
  });
  S.objet({ option: 1, piece: round, tag: [600, 930, 330, 118], son: 'feuilles' });
  S.bruit('murmure', 6, 0.2, 2);
};
