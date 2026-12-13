// Les Pigeons (« les oiseaux ne sont pas réels ») : des pigeons alignés sur un fil électrique, qui rechargent ; leurs yeux sont des voyants
// rouges et l'un d'eux fait « bip ». Les réponses : un sac de graines (nourrir un pigeon) et la prise, au pied du poteau (le débrancher).
window.SCENES = window.SCENES || {};
window.SCENES.pigeons = S => {
  const { C, K } = S;
  S.layout('objets');
  const birds = [[120, 452], [230, 458], [340, 462], [450, 462], [560, 458], [670, 452]];
  S.decor((x, r) => {
    S.sky(x, 0, 760, '#d8d2c2', '#efe6d0');
    K.shape(x, r, [[-10, 760], [1930, 760], [1930, 1090], [-10, 1090]], '#a99f8a', 6);
    // le poteau et ses fils
    S.box(x, r, 770, 320, 800, 900, C.WOOD, 5); K.line(x, r, [[730, 340], [840, 340]], 8, C.WOOD2, 0.2);
    K.line(x, r, [[-10, 440], [300, 470], [770, 344]], 3, C.INK, 0.2); K.line(x, r, [[-10, 400], [400, 430], [770, 340]], 2, C.INK, 0.2);
    // l'écriteau
    S.box(x, r, 120, 560, 640, 690, C.CREAM, 5);
    S.text(x, 'LES OISEAUX NE SONT PAS RÉELS.', 380, 600, 21, C.RED, { spacing: 1, max: 500 });
    S.text(x, 'NE PAS NOURRIR LES CAMÉRAS.', 380, 648, 18, C.INK, { spacing: 1, max: 500 });
    // les pigeons sur le fil
    birds.forEach((b, i) => {
      K.blob(x, r, b[0], b[1] - 26, 34, 26, '#8f97a0', 4); K.blob(x, r, b[0] + 26, b[1] - 50, 15, 14, '#8f97a0', 4);
      K.shape(x, r, [[b[0] + 40, b[1] - 50], [b[0] + 52, b[1] - 46], [b[0] + 40, b[1] - 42]], C.ORANGE, 2);
      K.line(x, r, [[b[0] - 6, b[1] - 2], [b[0] - 6, b[1] + 6]], 2, C.ORANGE, 0.2);
      if (i === 2) { K.line(x, r, [[b[0], b[1] - 52], [b[0] - 4, b[1] - 90]], 2, C.INK, 0.2); K.blob(x, r, b[0] - 4, b[1] - 92, 4, 4, C.INK, 0); }
    });
    S.support(x, r, 'feuille');
  });
  // les yeux rouges : ils clignent, l'un fait « bip » (batterie pleine)
  const eyes = S.piece('yeux', 100, 380, 640, 60, (x, r) => birds.forEach(b => K.blob(x, r, b[0] + 30, b[1] - 54, 3.5, 3.5, '#ff3b2a', 0)));
  S.calque({ frames: [eyes, ''], durees: [1.6, 0.25], sons: ['bip', ''], volume: 0.12 });
  // le sac de graines : nourrir un pigeon
  const seeds = S.piece('graines', 90, 740, 280, 160, (x, r) => { K.shape(x, r, [[130, 760], [300, 750], [320, 880], [116, 888]], '#d8c08a', 5); S.text(x, 'GRAINES', 216, 820, 18, C.INK, { spacing: 2 }); for (let k = 0; k < 8; k++) K.blob(x, r, 140 + k * 22, 758, 4, 3, '#a5865a', 0); });
  S.objet({ option: 0, piece: seeds, tag: [230, 950, 320, 110], son: 'feuilles' });
  // la prise au pied du poteau : le débrancher
  const plug = S.piece('prise', 600, 740, 260, 170, (x, r) => { S.box(x, r, 760, 780, 820, 860, C.CREAM, 4); K.blob(x, r, 776, 820, 4, 6, C.INK, 0); K.blob(x, r, 804, 820, 4, 6, C.INK, 0); K.line(x, r, [[780, 820], [700, 860], [630, 840]], 5, C.INK, 0.2); S.box(x, r, 740, 806, 766, 834, '#6f6559', 3); });
  S.objet({ option: 1, piece: plug, tag: [640, 950, 320, 110], son: 'clic' });
};
