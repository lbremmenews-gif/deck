// Le Chapeau d'Alu : un stand au bord du chemin, des chapeaux en papier d'aluminium empilés, une antenne qui envoie ses ondes en cercles.
// Les réponses : le chapeau d'alu (le mettre) et le bocal « REPRISE : 25 PIÈCES » (le revendre).
window.SCENES = window.SCENES || {};
window.SCENES.chapeau_alu = S => {
  const { C, K } = S;
  const ALU = '#d8dade', ALU2 = '#a9adb5';
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 720, '#d6e0e0', '#efe8d4');
    K.shape(x, r, [[-10, 720], [1930, 710], [1930, 1090], [-10, 1090]], '#b8a888', 6);
    // l'antenne, au loin
    K.line(x, r, [[760, 700], [700, 300]], 4, C.INK, 0.2); K.line(x, r, [[760, 700], [820, 300]], 4, C.INK, 0.2); K.line(x, r, [[700, 300], [820, 300]], 3, C.INK, 0.2);
    for (let k = 0; k < 5; k++) K.line(x, r, [[710 + k * 3, 380 + k * 70], [810 - k * 3, 380 + k * 70]], 2, C.INK, 0.3);
    K.blob(x, r, 760, 294, 8, 8, C.RED, 0);
    // le stand
    S.box(x, r, 60, 640, 600, 720, C.WOOD, 6); K.line(x, r, [[80, 720], [80, 880]], 8, C.WOOD2, 0.2); K.line(x, r, [[580, 720], [580, 880]], 8, C.WOOD2, 0.2);
    K.line(x, r, [[80, 640], [80, 330]], 6, C.WOOD2, 0.2); K.line(x, r, [[580, 640], [580, 330]], 6, C.WOOD2, 0.2);
    K.shape(x, r, [[40, 330], [620, 330], [600, 400], [60, 400]], C.RED, 5);
    S.text(x, 'CHAPEAUX D\'ALU', 330, 352, 24, C.CREAM, { spacing: 3 });
    S.text(x, 'ONDES · PENSÉES · ANGES', 330, 382, 14, C.CREAM, { spacing: 2 });
    // la pile de chapeaux sur le comptoir
    [[180, 640], [250, 640], [215, 600]].forEach(q => K.shape(x, r, [[q[0] - 34, q[1]], [q[0], q[1] - 56], [q[0] + 34, q[1]]], ALU2, 4));
    S.support(x, r, 'panneau');
  });
  // les ondes de l'antenne : des cercles qui grandissent
  const wave = k => S.piece('onde_' + k, 600, 140, 320, 320, (x, r) => K.blob(x, r, 760, 300, 40 + k * 50, 40 + k * 50, null, 2.5));
  S.calque({ frames: [wave(0), wave(1), wave(2)], durees: [0.4, 0.4, 0.4], sons: ['bip', '', ''], volume: 0.08, alphaMin: 0.5, alphaT: 1.2 });
  // le chapeau d'alu, posé sur sa tête de mannequin : le mettre
  const hat = S.piece('chapeau', 110, 680, 300, 220, (x, r) => {
    K.blob(x, r, 260, 840, 56, 50, '#e8dcc0', 5);
    K.shape(x, r, [[190, 810], [262, 690], [330, 810]], ALU, 5);
    for (let k = 0; k < 6; k++) K.line(x, r, [[220 + k * 14, 800 - (k % 2) * 30], [240 + k * 10, 760]], 1.4, ALU2, 0.5);
  });
  S.objet({ option: 0, piece: hat, tag: [250, 950, 330, 110], bob: -3, bobT: 3, son: 'feuilles' });
  // le bocal de reprise : le revendre
  const jar = S.piece('bocal', 470, 690, 260, 200, (x, r) => { S.box(x, r, 540, 740, 660, 870, '#e8f0e8', 5); S.box(x, r, 534, 724, 666, 744, '#9a8f80', 4); [[570, 840], [600, 852], [630, 836], [585, 820], [620, 812]].forEach(q => K.blob(x, r, q[0], q[1], 12, 6, C.BRASS, 2)); S.box(x, r, 548, 760, 652, 800, C.CREAM, 2); S.text(x, 'REPRISE', 600, 772, 12, C.INK, { spacing: 1 }); S.text(x, '25 PIÈCES', 600, 790, 12, C.INK); });
  S.objet({ option: 1, piece: jar, tag: [640, 950, 300, 110], son: 'or' });
};
