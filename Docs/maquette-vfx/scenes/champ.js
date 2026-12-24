// Le Champ : du blé mûr à perte de vue, des habits qui tiennent debout tout seuls, les bras en croix. Les poches (fouiller), un creux dans les blés
// (dormir), et pour le possédé seul, le chapeau (secouer les habits). Le blé ondule, les manches battent, un corbeau tourne la tête.
window.SCENES = window.SCENES || {};
window.SCENES.champ = S => {
  const { C, K, P } = S;
  const WHEAT = '#e2b955', WHEAT2 = '#c9962f';
  const stalks = (x, r, y0, y1, n, h, col) => { for (let i = 0; i < n; i++) { const sx = r() * 880, sy = y0 + r() * (y1 - y0); K.line(x, r, [[sx, sy], [sx + 4, sy - h]], 2.5, C.INK, 0.4); K.blob(x, r, sx + 5, sy - h - 10, 5, 13, col || WHEAT, 2); } };
  S.layout('objets'); S.sansFiche();
  S.decor((x, r) => {
    // le ciel du soir : turquoise en haut, pêche à l'horizon ; le soleil rouge se couche derrière les collines
    P.ciel(x, 0, 600, [[0, '#4f8f9c'], [0.45, '#a9c9b4'], [0.8, '#f6dca6'], [1, '#f7b987']]);
    P.lueur(x, 700, 548, 620, '255,150,90', 0.55, 0.8);
    for (let k = 0; k < 9; k++) { const a = -Math.PI * (0.08 + k * 0.105); x.save(); x.globalAlpha = 0.1; P.poly(x, [[700, 548], [700 + Math.cos(a - 0.03) * 1500, 548 + Math.sin(a - 0.03) * 1500], [700 + Math.cos(a + 0.03) * 1500, 548 + Math.sin(a + 0.03) * 1500]], '#fff2c0'); x.restore(); }
    K.blob(x, r, 700, 540, 92, 92, '#e0452c', 6); x.save(); x.globalAlpha = 0.5; K.blob(x, r, 700, 540, 70, 70, '#f07a3a', 0); x.restore();
    // le nuage de gauche touchait la feuille des PV (bas à y 280, ombre à 292) : descendu de 32
    [[220, 362, 300, 52], [1180, 250, 380, 60], [1700, 380, 260, 44], [820, 190, 220, 36]].forEach(q => { P.nuage(x, r, q[0], q[1], q[2], q[3], '#fbe9c8', 3.5); x.save(); x.globalAlpha = 0.5; K.line(x, r, [[q[0] - q[2] / 2 + 20, q[1] - 4], [q[0] + q[2] / 2 - 20, q[1] - 4]], 5, '#f2a583', 1); x.restore(); });
    [[560, 300], [600, 284], [640, 306], [1500, 330], [1540, 318]].forEach(q => K.line(x, r, [[q[0] - 12, q[1] - 6], [q[0], q[1]], [q[0] + 12, q[1] - 7]], 2.5, C.INK, 1));
    // les collines bleues au loin, le moulin, puis le blé à perte de vue, en rangs qui fuient vers le soleil
    P.collines(x, r, 560, 80, [0.5, 0.9, 0.4, 0.2, 0.7, 0.5, 1, 0.6, 0.3], '#7f9fa6', '#b9c4a6', 3, 620);
    P.collines(x, r, 580, 46, [0.9, 0.4, 0.7, 0.2, 0.1, 0.6, 0.3, 0.8, 0.5], '#8a9a6a', '#c9b76a', 4, 640);
    K.shape(x, r, [[1808, 470], [1852, 470], [1862, 566], [1798, 566]], '#e9dcba', 4); K.shape(x, r, [[1800, 470], [1830, 436], [1860, 470]], '#b8402c', 4);
    [[0, 0], [1, 0], [0, 1], [1, 1]].forEach((q, i) => { const a = 0.5 + i * Math.PI / 2; K.shape(x, r, [[1830, 476], [1830 + Math.cos(a) * 64 - Math.sin(a) * 9, 476 + Math.sin(a) * 64 + Math.cos(a) * 9], [1830 + Math.cos(a) * 64 + Math.sin(a) * 9, 476 + Math.sin(a) * 64 - Math.cos(a) * 9]], '#f1e7cf', 3); });
    P.forme(x, r, [[-10, 590], [1930, 584], [1930, 1090], [-10, 1090]], '#f3d98c', '#d59a26', 6);
    x.save(); x.beginPath(); x.rect(0, 590, 1920, 490); x.clip();
    for (let i = -14; i <= 30; i++) { const bx = 700 + i * 150; x.globalAlpha = 0.45; K.line(x, r, [[700 + i * 9, 592], [700 + i * 40, 700], [bx, 1090]], 2 + Math.abs(i) * 0.05, '#a8741c', 2); }
    for (let d = 0; d < 9; d++) { const y = 600 + Math.pow(d / 8, 1.6) * 330, n = 110 - d * 9, h = 10 + d * 5; for (let i = 0; i < n; i++) { const sx = r() * 1920, sy = y + r() * 26, col = i % 3 ? '#b07a1e' : '#fbe6a0'; x.globalAlpha = 0.5 + d * 0.05; K.line(x, r, [[sx, sy], [sx + 2, sy - h]], 1.2 + d * 0.2, '#7a5418', 0.4); x.fillStyle = col; x.beginPath(); x.ellipse(sx + 3, sy - h - 3 - d, 2 + d * 0.45, 5 + d * 1.1, 0.15, 0, Math.PI * 2); x.fill(); } }
    x.restore();
    // l'ombre longue des habits, qui vient vers nous ; le creux dans les blés
    x.save(); x.globalAlpha = 0.3; x.filter = 'blur(10px)'; P.poly(x, [[270, 700], [340, 700], [150, 1080], [-60, 1080]], '#5a2c18'); x.restore();
    P.forme(x, r, K.ellipsePts(690, 820, 146, 46, 28), '#c58f2a', '#a8741c', 4); K.blob(x, r, 690, 824, 104, 28, '#8f601c', 2.5);
    for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2; K.line(x, r, [[690 + Math.cos(a) * 104, 824 + Math.sin(a) * 28], [690 + Math.cos(a) * 144, 820 + Math.sin(a) * 44]], 2, '#5a3d14', 0.4); }
    K.shape(x, r, [[626, 802], [690, 794], [698, 826], [632, 832]], '#f5ecd6', 3.5); K.line(x, r, [[640, 812], [684, 808]], 1.6, C.INK, 0.5);
    // le piquet sous les habits
    K.line(x, r, [[300, 620], [300, 884]], 12, C.INK, 0.3); K.line(x, r, [[300, 620], [300, 884]], 6, '#7a5a3a', 0.3);
    // à droite, la grange rouge et son silo, une vache à la lucarne
    P.ombre(x, 1760, 716, 220, 16, 0.4, '#7a4a1a'); P.forme(x, r, [[1858, 700], [1858, 468], [1930, 468], [1930, 700]], '#e4e0ec', '#a498b8', 6); P.forme(x, r, [[1850, 472], [1870, 424], [1930, 412], [1930, 472]], '#5a7cb0', '#3c548c', 6); [530, 590, 650].forEach(y => K.line(x, r, [[1858, y], [1930, y]], 3, C.INK, 0.5));
    P.forme(x, r, [[1596, 706], [1596, 540], [1640, 460], [1722, 412], [1804, 460], [1848, 540], [1848, 706]], '#e2503c', '#9c2c3c', 7); K.line(x, r, [[1578, 548], [1630, 452], [1722, 396], [1814, 452], [1866, 548]], 17, C.INK, 0.4); K.line(x, r, [[1580, 546], [1631, 453], [1722, 398], [1813, 453], [1864, 546]], 9, '#fbf0d8', 0.4);
    P.forme(x, r, [[1662, 706], [1662, 584], [1782, 584], [1782, 706]], '#fbf0d8', '#e0c4a4', 6); P.forme(x, r, [[1674, 700], [1674, 596], [1770, 596], [1770, 700]], '#a83440', '#7c2438', 4); K.line(x, r, [[1674, 700], [1770, 596]], 8, '#fbf0d8', 0.3); K.line(x, r, [[1674, 596], [1770, 700]], 8, '#fbf0d8', 0.3); K.line(x, r, [[1722, 596], [1722, 700]], 4, C.INK, 0.3);
    P.forme(x, r, [[1684, 548], [1684, 470], [1760, 470], [1760, 548]], '#4a2c48', '#2c1c34', 6); K.blob(x, r, 1722, 516, 25, 30, '#fbf6e2', 4.5); K.blob(x, r, 1722, 536, 20, 13, '#f0a49a', 4); [1712, 1732].forEach(q => K.blob(x, r, q, 508, 4, 5, C.INK, 0)); [[1698, 498, 1684, 490], [1746, 498, 1760, 490]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 8, C.INK, 0.2));
    [[1600, 800], [1840, 850]].forEach(q => { P.ombre(x, q[0], q[1] + 46, 76, 9, 0.4, '#7a4a1a'); P.forme(x, r, K.ellipsePts(q[0], q[1], 68, 50, 28), '#fbd46c', '#c8882c', 6); [44, 28, 13].forEach(z => K.blob(x, r, q[0] + 8, q[1], z, z * 0.78, null, 3)); });
    // la lumière du couchant : tout se dore, le bas et les coins s'assombrissent
    P.voile(x, '#ffb060', 0.12, 'soft-light');
    P.lumiere(x, { ombre: '#3a1c3c', force: 0.18, feux: [{ x: 700, y: 560, r: 1100, k: 1, c: '255,170,90', a: 0.16 }, { x: 1700, y: 700, r: 700, k: 0.6 }] });
    S.fiche(x);
    S.support(x, r, 'parchemin');
    P.vignette(x, 0.4, 760, 560, 700, 1350, '50,20,30');
  });
  // les habits : un manteau sans personne dedans, les manches en croix
  const coat = S.piece('habits', 120, 400, 360, 330, (x, r) => {
    P.forme(x, r, [[250, 470], [350, 470], [378, 694], [338, 684], [300, 698], [262, 684], [222, 694]], '#4a709a', '#233a5c', 6);
    P.forme(x, r, [[250, 470], [140, 486], [132, 528], [252, 520]], '#4a709a', '#2f4a72', 5); P.forme(x, r, [[350, 470], [460, 486], [468, 528], [348, 520]], '#4a709a', '#2f4a72', 5);
    [[236, 640, 12, 10], [352, 560, 10, 12]].forEach(q => { K.shape(x, r, [[q[0] - q[2], q[1] - q[3]], [q[0] + q[2], q[1] - q[3] + 2], [q[0] + q[2] - 2, q[1] + q[3]], [q[0] - q[2] + 1, q[1] + q[3] - 2]], '#b8402c', 2.5); K.line(x, r, [[q[0] - 6, q[1] - 6], [q[0] + 6, q[1] + 6]], 1.4, C.INK, 0.5); });
    K.shape(x, r, [[270, 470], [300, 520], [330, 470], [300, 456]], C.CREAM, 4);
    [[262, 610], [338, 610]].forEach(q => { K.shape(x, r, [[q[0] - 26, q[1] - 14], [q[0] + 26, q[1] - 14], [q[0] + 24, q[1] + 18], [q[0] - 24, q[1] + 18]], '#2f4a62', 4); });
    K.line(x, r, [[300, 520], [300, 690]], 2, C.INK, 0.3); [550, 590, 630].forEach(y => K.blob(x, r, 306, y, 4, 4, C.YELLOW, 1.5));
    K.blob(x, r, 248, 606, 5, 8, C.YELLOW, 2); // une pièce qui dépasse
  });
  const nest = S.piece('creux', 520, 740, 340, 160, (x, r) => { S.glow(x, 690, 820, 150, 0.0); K.blob(x, r, 690, 820, 146, 48, null, 3); });
  const hat = S.piece('chapeau', 220, 380, 160, 100, (x, r) => { P.forme(x, r, [[236, 452], [364, 452], [350, 434], [250, 434]], '#8a623a', '#4a3020', 4); P.forme(x, r, [[262, 436], [270, 394], [330, 394], [338, 436]], '#8a623a', '#4a3020', 5); K.line(x, r, [[266, 424], [334, 424]], 4, C.RED, 0.2); });
  S.calque({ frames: [hat], bob: 3, bobT: 3.6 });
  S.objet({ option: 0, piece: coat, tag: [300, 860, 330, 122], bob: 0, son: 'feuilles' });
  S.objet({ option: 1, piece: nest, tag: [690, 930, 330, 118], son: 'feuilles' });
  S.objet({ option: -9, piece: hat, tag: [520, 340, 320, 118], bob: 3, bobT: 3.6 });
  // les manches qui battent (devant le manteau)
  const sleeve = k => S.piece('manche_' + k, 100, 460, 400, 90, (x, r) => { const d = k ? 10 : -6; K.shape(x, r, [[140, 486], [116 - d, 500 + d], [126 - d, 536 + d], [150, 526]], '#3d5f8a', 4); K.shape(x, r, [[460, 486], [484 + d, 500 - d], [476 + d, 536 - d], [450, 526]], '#3d5f8a', 4); });
  S.calque({ frames: [sleeve(0), sleeve(1)], durees: [0.5, 0.5], devant: true });
  // le corbeau sur la manche droite
  const crow = k => S.piece('corbeau_' + k, 420, 400, 90, 100, (x, r) => { K.blob(x, r, 462, 466, 22, 18, C.INK, 0); K.blob(x, r, 470 - (k ? 14 : 0), 444, 12, 11, C.INK, 0); K.shape(x, r, [[478 - (k ? 28 : 0), 442], [496 - (k ? 46 : 0), 446], [478 - (k ? 28 : 0), 450]], C.YELLOW, 2); K.blob(x, r, 472 - (k ? 16 : 0), 441, 2.5, 2.5, C.YELLOW, 0); });
  S.calque({ frames: [crow(0), crow(1), crow(0)], durees: [2.6, 1.2, 0.8], devant: true });
  // le blé de devant, qui ondule : de grands épis sombres à contre-jour
  const front = k => S.piece('ble_' + k, 0, 830, 880, 250, (x, r) => { const rr = K.rnd(81); for (let i = 0; i < 58; i++) { const sx = 4 + i * 15.2 + rr() * 8, sy = 1084, h = 110 + rr() * 110, lean = (k ? 1 : -1) * (5 + rr() * 9) + (rr() - 0.5) * 16;
    K.line(x, r, [[sx, sy], [sx + lean * 0.4, sy - h * 0.6], [sx + lean, sy - h]], 3.4, '#3a2410', 0.3);
    const ex = sx + lean, ey = sy - h, col = i % 3 ? '#e2b955' : '#b9862a'; for (let g = 0; g < 4; g++) { K.blob(x, r, ex - 5 + lean * 0.04 * g, ey - g * 11, 5, 8, col, 2); K.blob(x, r, ex + 5 + lean * 0.04 * g, ey - 5 - g * 11, 5, 8, col, 2); }
    K.line(x, r, [[ex, ey - 44], [ex + lean * 0.3, ey - 62]], 1.4, '#3a2410', 0.3); } });
  S.calque({ frames: [front(0), front(1)], durees: [1.1, 1.1], devant: true });
  // des graines et des poussières dorées qui passent dans le contre-jour
  const pol = k => S.piece('pollen_' + k, 0, 300, 880, 560, (x, r) => P.poussiere(x, K.rnd(50 + k), 20, 320, 860, 840, 26, '255,236,170', { flou: 1 }), { brut: 1 });
  S.calque({ frames: [pol(0)], bob: -18, bobT: 9, bx: 40, alphaMin: 0.3, alphaT: 6 });
  S.calque({ frames: [pol(1)], bob: 14, bobT: 12, bx: -34, alphaMin: 0.25, alphaT: 8, phase: 2 });
  S.bruit('vent', 7, 0.25, 0.5);
};
