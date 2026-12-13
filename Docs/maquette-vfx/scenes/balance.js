// La Balance : une salle de pierre, la balance plus grande que vous. Les deux plateaux sont les réponses ; le fléau penche d'un côté puis de l'autre.
window.SCENES = window.SCENES || {};
window.SCENES.balance = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    x.fillStyle = '#e2d7bd'; x.fillRect(0, 0, 1920, 1080);
    // les blocs du mur
    for (let row = 0; row < 9; row++) for (let i = -1; i < 12; i++) { const y0 = 70 + row * 92, x0 = i * 180 + (row % 2) * 90; S.box(x, r, x0, y0, x0 + 180, y0 + 92, null, 1.6); }
    S.shadow(x, 0.25, () => { for (let row = 0; row < 9; row++) for (let i = -1; i < 12; i++) if ((row * 7 + i * 3) % 5 === 0) { x.fillStyle = C.STONE2; x.fillRect(i * 180 + (row % 2) * 90 + 6, 76 + row * 92, 168, 80); } });
    // le sol dallé
    K.shape(x, r, [[-10, 900], [1930, 896], [1930, 1090], [-10, 1090]], '#cbbd9c', 6);
    for (let i = 0; i < 14; i++) K.line(x, r, [[i * 150 - 40, 900], [i * 170 - 220, 1080]], 2, C.STONE2, 0.4);
    K.line(x, r, [[0, 960], [1920, 958]], 2, C.STONE2, 0.4);
    // le pied de la balance, son socle, des cailloux autour
    K.shape(x, r, [[424, 330], [456, 330], [470, 880], [410, 880]], C.INK, 4);
    [400, 520, 640, 760].forEach(y => K.shape(x, r, [[414 - (y - 330) * 0.02, y], [466 + (y - 330) * 0.02, y], [468 + (y - 330) * 0.02, y + 14], [412 - (y - 330) * 0.02, y + 14]], C.BRASS, 3));
    K.shape(x, r, [[404, 330], [476, 330], [466, 350], [414, 350]], C.BRASS, 3);
    // la lumière d'une fenêtre haute, en biais
    x.save(); x.globalAlpha = 0.16; x.fillStyle = '#fff6d8'; x.beginPath(); x.moveTo(560, 0); x.lineTo(760, 0); x.lineTo(560, 900); x.lineTo(180, 900); x.closePath(); x.fill(); x.restore();
    K.shape(x, r, [[330, 880], [550, 880], [580, 922], [300, 922]], C.RED, 6);
    [[300, 950, 16, 10], [340, 962, 12, 8], [590, 948, 15, 9], [618, 960, 10, 7], [560, 968, 12, 8], [262, 964, 9, 6]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[3], '#efe6d2', 3));
    // l'écriteau
    K.line(x, r, [[150, 870], [150, 960]], 5, C.INK, 0.3);
    K.shape(x, r, [[46, 800], [254, 796], [258, 872], [44, 876]], C.CREAM, 4);
    S.text(x, 'POSEZ UN CAILLOU.', 151, 824, 16, C.INK, { max: 190 }); S.text(x, 'UN SEUL.', 151, 852, 16, C.RED, { spacing: 2 });
    S.vignette(x, 0.35, 480, 560, 420, 1200);
    S.support(x, r, 'pierre');
  });
  // le fléau : il penche doucement, d'un côté puis de l'autre (6 s), l'œil au milieu cligne
  const beam = S.piece('fleau', 160, 270, 560, 60, (x, r) => {
    K.line(x, r, [[180, 300], [700, 300]], 16, C.INK, 0); K.line(x, r, [[180, 300], [700, 300]], 8, C.YELLOW, 0);
    K.blob(x, r, 180, 300, 10, 10, C.YELLOW, 4); K.blob(x, r, 700, 300, 10, 10, C.YELLOW, 4);
  });
  S.calque({ frames: [beam], rot: 2, rotT: 6 });
  const eye = k => S.piece('oeil_' + k, 400, 262, 80, 76, (x, r) => { K.blob(x, r, 440, 300, 32, 32, C.CREAM, 5); K.almond(x, r, 440, 300, 22, 13, C.RED, 0, 1, [1, 0.5, 0][k]); });
  S.calque({ frames: [eye(0), eye(1), eye(2), eye(1), eye(0)], durees: [3.4, 0.07, 0.1, 0.07, 0.4] });
  // les plateaux : chacun avec ses trois chaînes jusqu'au bout du fléau (ils montent et descendent avec lui)
  const pan = (name, cx, fill) => S.piece(name, cx - 120, 286, 240, 290, (x, r) => {
    [-1, 0, 1].forEach(k => K.line(x, r, [[cx, 304], [cx + k * 92, 520]], 2.5, C.INK, 0.3));
    K.blob(x, r, cx, 304, 8, 8, C.BRASS, 3);
    K.shape(x, r, [[cx - 110, 520], [cx + 110, 520], [cx + 80, 556], [cx - 80, 556]], fill, 6);
    K.line(x, r, [[cx - 96, 528], [cx + 96, 528]], 2, C.INK, 0.3);
  });
  S.objet({ option: 0, piece: pan('gauche', 180, C.RED), tag: [190, 660, 330, 122], bob: -9, bobT: 6, son: 'chaine' });
  S.objet({ option: 1, piece: pan('droite', 700, C.BLUE), tag: [700, 660, 330, 122], bob: 9, bobT: 6, son: 'chaine' });
  S.bruit('chaine', 6, 0.22, 1.2);
};
