// Le Mur de Glace (le « mur de l'Antarctique » des platistes) : un mur de glace haut comme le ciel, qui file à perte de vue.
// Un manchot en gilet fluo garde l'échelle. Les deux réponses : l'échelle posée contre le mur (escalader) et le chemin qui longe le mur, avec
// son panneau « BORD DU MONDE ». Il neige, le vent souffle.
window.SCENES = window.SCENES || {};
window.SCENES.mur_glace = S => {
  const { C, K } = S;
  const ICE = '#cfe6ef', ICE2 = '#9fc6d6';
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 300, '#e9eef0', '#f3f1ea');
    // le mur : il monte plus haut que l'écran
    K.shape(x, r, [[-10, -10], [1930, -10], [1930, 640], [-10, 660]], ICE, 6);
    for (let i = 0; i < 18; i++) { const cx = 40 + i * 110 + r() * 40; K.line(x, r, [[cx, 0], [cx + r() * 30 - 15, 640]], 2, ICE2, 0.5); }
    for (let i = 0; i < 9; i++) { const sx = 500 + r() * 1400, sy = 300 + r() * 300; K.line(x, r, [[sx, sy], [sx + 60 + r() * 80, sy + r() * 40 - 20]], 1.4, '#ffffff', 0.4); }
    // la banquise
    K.shape(x, r, [[-10, 650], [1930, 630], [1930, 1090], [-10, 1090]], '#f4f6f4', 6);
    K.line(x, r, [[0, 760], [860, 744]], 2, ICE2, 0.4);
    // le panneau, planté dans la neige
    K.line(x, r, [[700, 520], [700, 780]], 8, C.WOOD2, 0.2);
    S.box(x, r, 560, 470, 840, 560, C.CREAM, 5);
    S.text(x, 'BORD DU MONDE', 700, 498, 20, C.RED, { spacing: 2 }); S.text(x, 'NE PAS NOURRIR', 700, 524, 13, C.INK, { spacing: 1 }); S.text(x, 'LES MANCHOTS', 700, 542, 13, C.INK, { spacing: 1 });
    S.text(x, 'TRAITÉ DE 1959', 380, 120, 16, '#7aa8bc', { spacing: 4, rot: -0.02 });
    S.support(x, r, 'pierre', { fill: '#eef2f0' });
  });
  // l'échelle, posée contre le mur : escalader
  const ladder = S.piece('echelle', 90, 290, 260, 530, (x, r) => {
    K.line(x, r, [[130, 800], [190, 300]], 9, C.WOOD, 0.2); K.line(x, r, [[260, 800], [310, 300]], 9, C.WOOD, 0.2);
    for (let k = 0; k < 9; k++) { const t = k / 8, yy = 780 - t * 460; K.line(x, r, [[133 + t * 55, yy], [262 + t * 47, yy]], 6, C.WOOD2, 0.2); }
  });
  S.objet({ option: 0, piece: ladder, tag: [220, 912, 330, 118], son: 'pare' });
  // le chemin qui longe le mur, des traces dans la neige
  const path = S.piece('chemin', 420, 640, 440, 220, (x, r) => {
    K.shape(x, r, [[430, 840], [850, 680], [856, 712], [470, 856]], '#e2e8e8', 3);
    for (let k = 0; k < 7; k++) K.blob(x, r, 480 + k * 54, 820 - k * 20, 10, 6, ICE2, 2);
  });
  S.objet({ option: 1, piece: path, tag: [620, 912, 330, 118], son: 'chemin' });
  // le manchot en gilet fluo : il se dandine
  const peng = S.piece('manchot', 330, 560, 150, 220, (x, r) => {
    K.blob(x, r, 405, 690, 52, 76, C.NIGHT, 5); K.blob(x, r, 405, 704, 34, 56, '#f4f1ea', 0);
    K.shape(x, r, [[362, 660], [448, 660], [452, 730], [358, 730]], '#d6f03a', 4); K.line(x, r, [[362, 696], [448, 696]], 4, '#c9ccd0', 0.2);
    K.blob(x, r, 405, 610, 30, 28, C.NIGHT, 4); K.blob(x, r, 394, 604, 6, 6, C.CREAM, 0); K.shape(x, r, [[414, 612], [440, 618], [414, 624]], C.ORANGE, 2);
    K.blob(x, r, 386, 766, 16, 6, C.ORANGE, 2); K.blob(x, r, 424, 766, 16, 6, C.ORANGE, 2);
  });
  S.calque({ frames: [peng], rot: 5, rotT: 1.4, px: 0.5, py: 0.98 });
  // la neige qui tombe
  const snow = k => S.piece('neige_' + k, 0, 0, 870, 1000, (x, r) => { for (let i = 0; i < 60; i++) K.blob(x, r, r() * 860, (r() * 1000 + k * 40) % 1000, 3, 3, '#ffffff', 0); });
  S.calque({ frames: [snow(0), snow(1), snow(2)], durees: [0.5, 0.5, 0.5], bob: 10, bobT: 1.5 });
  S.bruit('vent', 7, 0.3, 0.5);
};
