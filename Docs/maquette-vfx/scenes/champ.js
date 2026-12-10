// Le Champ : du blé mûr à perte de vue, des habits qui tiennent debout tout seuls, les bras en croix. Les poches (fouiller), un creux dans les blés
// (dormir), et pour le possédé seul, le chapeau (secouer les habits). Le blé ondule, les manches battent, un corbeau tourne la tête.
window.SCENES = window.SCENES || {};
window.SCENES.champ = S => {
  const { C, K } = S;
  const WHEAT = '#e2b955', WHEAT2 = '#c9962f';
  const stalks = (x, r, y0, y1, n, h, col) => { for (let i = 0; i < n; i++) { const sx = r() * 880, sy = y0 + r() * (y1 - y0); K.line(x, r, [[sx, sy], [sx + 4, sy - h]], 2.5, C.INK, 0.4); K.blob(x, r, sx + 5, sy - h - 10, 5, 13, col || WHEAT, 2); } };
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 600, '#c7d4cf', '#f1e2bd');
    K.blob(x, r, 700, 330, 56, 56, C.RED, 5);
    K.shape(x, r, [[-10, 560], [1930, 540], [1930, 1090], [-10, 1090]], WHEAT, 6);
    for (let row = 0; row < 7; row++) K.line(x, r, [[-10, 600 + row * 70], [1930, 590 + row * 72]], 2, WHEAT2, 0.6);
    stalks(x, r, 580, 760, 120, 26, WHEAT);
    // le creux dans les blés
    K.blob(x, r, 690, 820, 140, 44, '#d9a945', 4); K.blob(x, r, 690, 820, 100, 28, '#c99a3a', 2);
    for (let i = 0; i < 12; i++) { const a = i / 12 * Math.PI * 2; K.line(x, r, [[690 + Math.cos(a) * 100, 820 + Math.sin(a) * 28], [690 + Math.cos(a) * 140, 820 + Math.sin(a) * 40]], 2, WHEAT2, 0.4); }
    K.shape(x, r, [[628, 800], [690, 794], [696, 824], [632, 828]], '#f1e7cf', 3);
    // le piquet sous les habits
    K.line(x, r, [[300, 620], [300, 880]], 8, '#6b4c33', 0.3);
    S.vignette(x, 0.25, 480, 560, 500, 1300);
    S.support(x, r, 'parchemin');
  });
  // les habits : un manteau sans personne dedans, les manches en croix
  const coat = S.piece('habits', 120, 400, 360, 330, (x, r) => {
    K.shape(x, r, [[250, 470], [350, 470], [372, 690], [228, 690]], '#3e5d7a', 6);
    K.shape(x, r, [[250, 470], [140, 486], [132, 528], [252, 520]], '#3e5d7a', 5); K.shape(x, r, [[350, 470], [460, 486], [468, 528], [348, 520]], '#3e5d7a', 5);
    K.shape(x, r, [[270, 470], [300, 520], [330, 470], [300, 456]], C.CREAM, 4);
    [[262, 610], [338, 610]].forEach(q => { K.shape(x, r, [[q[0] - 26, q[1] - 14], [q[0] + 26, q[1] - 14], [q[0] + 24, q[1] + 18], [q[0] - 24, q[1] + 18]], '#2f4a62', 4); });
    K.line(x, r, [[300, 520], [300, 690]], 2, C.INK, 0.3); [550, 590, 630].forEach(y => K.blob(x, r, 306, y, 4, 4, C.YELLOW, 1.5));
    K.blob(x, r, 248, 606, 5, 8, C.YELLOW, 2); // une pièce qui dépasse
  });
  const nest = S.piece('creux', 520, 740, 340, 160, (x, r) => { S.glow(x, 690, 820, 150, 0.0); K.blob(x, r, 690, 820, 146, 48, null, 3); });
  const hat = S.piece('chapeau', 220, 380, 160, 100, (x, r) => { K.shape(x, r, [[240, 450], [360, 450], [348, 434], [252, 434]], '#5b3f2a', 4); K.shape(x, r, [[262, 436], [270, 396], [330, 396], [338, 436]], '#5b3f2a', 5); K.line(x, r, [[266, 424], [334, 424]], 4, C.RED, 0.2); });
  S.calque({ frames: [hat], bob: 3, bobT: 3.6 });
  S.objet({ option: 0, piece: coat, tag: [300, 860, 330, 122], bob: 0, son: 'feuilles' });
  S.objet({ option: 1, piece: nest, tag: [690, 930, 330, 118], son: 'feuilles' });
  S.objet({ option: -9, piece: hat, tag: [520, 340, 320, 118], bob: 3, bobT: 3.6 });
  // les manches qui battent (devant le manteau)
  const sleeve = k => S.piece('manche_' + k, 100, 460, 400, 90, (x, r) => { const d = k ? 10 : -6; K.shape(x, r, [[140, 486], [116 - d, 500 + d], [126 - d, 536 + d], [150, 526]], '#3e5d7a', 4); K.shape(x, r, [[460, 486], [484 + d, 500 - d], [476 + d, 536 - d], [450, 526]], '#3e5d7a', 4); });
  S.calque({ frames: [sleeve(0), sleeve(1)], durees: [0.5, 0.5], devant: true });
  // le corbeau sur la manche droite
  const crow = k => S.piece('corbeau_' + k, 420, 400, 90, 100, (x, r) => { K.blob(x, r, 462, 466, 22, 18, C.INK, 0); K.blob(x, r, 470 - (k ? 14 : 0), 444, 12, 11, C.INK, 0); K.shape(x, r, [[478 - (k ? 28 : 0), 442], [496 - (k ? 46 : 0), 446], [478 - (k ? 28 : 0), 450]], C.YELLOW, 2); K.blob(x, r, 472 - (k ? 16 : 0), 441, 2.5, 2.5, C.YELLOW, 0); });
  S.calque({ frames: [crow(0), crow(1), crow(0)], durees: [2.6, 1.2, 0.8], devant: true });
  // le blé de devant, qui ondule
  const front = k => S.piece('ble_' + k, 0, 860, 880, 220, (x, r) => { for (let i = 0; i < 46; i++) { const sx = 6 + i * 19 + (i % 3) * 4, sy = 1080, h = 120 + (i % 5) * 18, lean = (k ? 1 : -1) * (6 + (i % 4) * 2); K.line(x, r, [[sx, sy], [sx + lean, sy - h]], 3, C.INK, 0.3); K.blob(x, r, sx + lean + 1, sy - h - 14, 7, 17, i % 4 ? WHEAT : WHEAT2, 2.5); } });
  S.calque({ frames: [front(0), front(1)], durees: [1.1, 1.1], devant: true });
  S.bruit('vent', 7, 0.25, 0.5);
};
