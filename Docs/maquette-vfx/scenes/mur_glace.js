// Le Mur de Glace (le « mur de l'Antarctique » des platistes) : un mur de glace haut comme le ciel, qui file à perte de vue.
// Un manchot en gilet fluo garde l'échelle. Les deux réponses : l'échelle posée contre le mur (escalader) et le chemin qui longe le mur, avec
// son panneau « BORD DU MONDE ». Il neige, le vent souffle.
window.SCENES = window.SCENES || {};
window.SCENES.mur_glace = S => {
  const { C, K, P } = S;
  const ICE = '#cfe6ef', ICE2 = '#9fc6d6';
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    // le mur : il monte plus haut que l'écran, bleu profond en haut, presque blanc au pied
    P.ciel(x, 0, 700, [[0, '#1f4f86'], [0.5, '#5f9cc4'], [1, '#cfe6ef']]);
    for (let i = 0; i < 16; i++) { const x0 = -30 + i * 128 + r() * 30, w = 80 + r() * 90; x.save(); x.globalAlpha = 0.12 + r() * 0.2; P.poly(x, [[x0, -10], [x0 + w, -10], [x0 + w + r() * 60 - 30, 690], [x0 + r() * 40 - 20, 690]], i % 2 ? '#ffffff' : '#123a6a'); x.restore(); }
    for (let i = 0; i < 18; i++) { const cx = 40 + i * 110 + r() * 40; K.line(x, r, [[cx, 0], [cx + r() * 30 - 15, 260 + r() * 380]], 2, '#2f6f9a', 0.5); }
    for (let i = 0; i < 9; i++) { const sx = 500 + r() * 1400, sy = 300 + r() * 300; K.line(x, r, [[sx, sy], [sx + 60 + r() * 80, sy + r() * 40 - 20]], 1.4, '#ffffff', 0.4); }
    // pris dans la glace, très haut : un galion, un petit avion, une chaussette. Personne n'en parle.
    x.save(); x.globalAlpha = 0.24;
    K.shape(x, r, [[556, 372], [716, 372], [694, 410], [580, 410]], '#0c2a52', 0); [[600, 372, 280], [640, 372, 262], [676, 372, 290]].forEach(m => { K.line(x, r, [[m[0], m[1]], [m[0], m[2]]], 4, '#0c2a52', 0.2); K.shape(x, r, [[m[0] + 4, m[2] + 8], [m[0] + 34, m[2] + 30], [m[0] + 4, m[2] + 62]], '#0c2a52', 0); });
    K.shape(x, r, [[80, 420], [230, 400], [250, 412], [232, 424], [86, 436]], '#0c2a52', 0); K.shape(x, r, [[150, 408], [176, 372], [190, 372], [180, 410]], '#0c2a52', 0); K.shape(x, r, [[140, 424], [180, 462], [194, 460], [172, 422]], '#0c2a52', 0);
    K.shape(x, r, [[770, 210], [790, 210], [792, 250], [816, 262], [810, 276], [772, 268]], '#0c2a52', 0);
    x.restore();
    S.text(x, 'TRAITÉ DE 1959', 690, 110, 16, '#bfe0ee', { spacing: 4, rot: -0.02 });
    // des stalactites au premier rang, et la brume du pied
    for (let i = 0; i < 9; i++) { const cx = 520 + i * 44 + r() * 20, h = 30 + r() * 60; K.shape(x, r, [[cx - 9, 280], [cx + 9, 280], [cx, 280 + h]], '#e6f4f8', 2.5); }
    P.brume(x, 430, 700, '236,248,255', 0, 0.8);
    // la banquise : la neige en dunes, l'ombre bleue du mur
    P.forme(x, r, [[-10, 650], [1930, 630], [1930, 1090], [-10, 1090]], '#f8fbfb', '#9dbcd8', 6);
    { const g = x.createLinearGradient(0, 640, 0, 780); g.addColorStop(0, 'rgba(40,90,150,0.4)'); g.addColorStop(1, 'rgba(40,90,150,0)'); x.fillStyle = g; x.fillRect(0, 644, 1920, 140); }
    [[140, 880, 300, 40], [640, 1000, 420, 50], [1300, 900, 520, 60], [1750, 1010, 300, 40], [420, 1040, 300, 30]].forEach(q => { P.ombre(x, q[0] + 30, q[1] + 14, q[2], q[3] * 0.8, 0.25, '#2a5a96'); x.save(); x.globalAlpha = 0.9; K.blob(x, r, q[0], q[1], q[2], q[3], '#ffffff', 0); x.restore(); K.line(x, r, [[q[0] - q[2] * 0.7, q[1] - q[3] * 0.6], [q[0], q[1] - q[3]], [q[0] + q[2] * 0.7, q[1] - q[3] * 0.6]], 2, '#7fa6c8', 2); });
    K.line(x, r, [[0, 760], [860, 744]], 2, ICE2, 0.4);
    // le panneau, planté dans la neige, et sa lanterne
    P.ombre(x, 716, 786, 70, 10, 0.4, '#123a6a');
    K.line(x, r, [[700, 520], [700, 780]], 8, C.WOOD2, 0.2);
    P.forme(x, r, [[560, 470], [840, 470], [840, 560], [560, 560]], '#f7efd8', '#d9c9a0', 5);
    S.text(x, 'BORD DU MONDE', 700, 498, 20, C.RED, { spacing: 2 }); S.text(x, 'NE PAS NOURRIR', 700, 524, 13, C.INK, { spacing: 1 }); S.text(x, 'LES MANCHOTS', 700, 542, 13, C.INK, { spacing: 1 });
    K.line(x, r, [[700, 470], [700, 440], [740, 432]], 4, C.INK, 0.3); P.forme(x, r, [[728, 434], [752, 434], [756, 466], [724, 466]], '#ffe7a0', '#f0a840', 3);
    // à droite, l'igloo du manchot, sa cheminée qui fume et sa boîte aux lettres
    P.ombre(x, 1744, 846, 210, 16, 0.35, '#2a5a96'); P.forme(x, r, [[1786, 580], [1786, 512], [1820, 512], [1820, 592]], '#d8483c', '#8a2834', 6); [[1804, 480, 15], [1822, 446, 20], [1808, 402, 25]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[2] * 0.8, '#f4faff', 4));
    P.dans(x, r, [[1566, 846], [1574, 744], [1616, 652], [1690, 592], [1760, 578], [1832, 598], [1898, 660], [1926, 740], [1932, 846]], 8, () => { P.ciel(x, 570, 850, [[0, '#ffffff'], [1, '#a8d0ec']], 1550, 1940); [630, 690, 750, 806].forEach((y, j) => { K.line(x, r, [[1550, y], [1940, y]], 4, '#4f8cbc', 0.8); for (let k = 0; k < 6; k++) K.line(x, r, [[1580 + k * 68 + (j % 2) * 34, y], [1580 + k * 68 + (j % 2) * 34, y + 58]], 4, '#4f8cbc', 0.6); }); });
    P.forme(x, r, P.archePts(1700, 850, 130, 140, 0), '#e4f4fc', '#8cbce0', 7); P.forme(x, r, P.archePts(1700, 850, 90, 108, 0), '#28508c', '#1c3464', 5); K.blob(x, r, 1684, 800, 6, 8, '#f8d058', 0); K.blob(x, r, 1712, 800, 6, 8, '#f8d058', 0);
    // la lumière : le soir polaire, bleu, et la lanterne
    P.lumiere(x, { ombre: '#162c52', force: 0.24, feux: [{ x: 740, y: 470, r: 420, k: 1, c: '255,200,120', a: 0.4 }, { x: 330, y: 640, r: 460, k: 0.7 }, { x: 1313, y: 560, r: 760, k: 0.7 }, { x: 450, y: 940, r: 520, sy: 0.4, k: 0.8 }] });
    S.fiche(x);
    S.support(x, r, 'pierre', { fill: '#eef2f0' });
    P.vignette(x, 0.24, 940, 580, 780, 1380, '4,16,44');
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
