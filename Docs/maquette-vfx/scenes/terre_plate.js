// La Société de la Terre Plate : une salle des fêtes, une banderole « MEMBRES SUR TOUT LE GLOBE », une carte du monde en forme de pizza
// qui tourne lentement sur son pied. Les deux réponses sont les deux pétitions sur leur pupitre : « La Terre est plate » (une feuille bien à plat)
// et « La Terre est ronde » (une feuille roulée en boule). Le micro grésille, on froisse du papier.
window.SCENES = window.SCENES || {};
window.SCENES.terre_plate = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    x.fillStyle = '#e8dcc0'; x.fillRect(0, 0, 1920, 1080);
    for (let i = 0; i < 24; i++) K.line(x, r, [[i * 84, 0], [i * 84, 700]], 1.4, '#d6c8a6', 0.5);
    K.shape(x, r, [[-10, 700], [1930, 700], [1930, 1090], [-10, 1090]], '#b99a6a', 6);
    for (let i = 0; i < 12; i++) K.line(x, r, [[-10, 740 + i * 30], [1930, 740 + i * 30]], 1.4, '#a5865a', 0.4);
    // la banderole
    K.shape(x, r, [[40, 300], [860, 300], [850, 380], [50, 384]], C.CREAM, 5);
    S.text(x, 'SOCIÉTÉ DE LA TERRE PLATE', 450, 326, 24, C.RED, { spacing: 3, max: 760 });
    S.text(x, 'MEMBRES SUR TOUT LE GLOBE', 450, 360, 17, C.INK, { spacing: 4, max: 760 });
    // les guirlandes
    for (let k = 0; k < 2; k++) for (let i = 0; i < 9; i++) K.shape(x, r, [[70 + i * 90, 400 + k * 30], [110 + i * 90, 400 + k * 30], [90 + i * 90, 430 + k * 30]], [C.RED, C.YELLOW, C.BLUE][(i + k) % 3], 2);
    // le pied de la carte-pizza
    K.line(x, r, [[650, 650], [650, 860]], 8, C.INK, 0.2); K.blob(x, r, 650, 864, 60, 12, C.GREY, 3);
    S.support(x, r, 'fiche');
  });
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
