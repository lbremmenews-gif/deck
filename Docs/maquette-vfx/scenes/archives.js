// Les Archives : des classeurs jusqu'au plafond, un gardien qui dort sur son bureau. Le tiroir ouvert aux noms des joueurs (lire les dossiers),
// les tiroirs du bas qui débordent (les vider). Il ronfle ; parfois un de ses yeux s'ouvre, puis se referme.
window.SCENES = window.SCENES || {};
window.SCENES.archives = S => {
  const { C, K, P } = S;
  const STEEL = '#8fb09a', STEEL2 = '#6f9a86';
  const cabinet = (x, r, x0, y0, x1, y1, rows) => { P.forme(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], '#a4c4a4', '#5c8a7c', 6); const h = (y1 - y0) / rows; for (let i = 0; i < rows; i++) { S.box(x, r, x0 + 12, y0 + i * h + 10, x1 - 12, y0 + (i + 1) * h - 6, STEEL2, 3); K.shape(x, r, [[(x0 + x1) / 2 - 22, y0 + i * h + 30], [(x0 + x1) / 2 + 22, y0 + i * h + 30], [(x0 + x1) / 2 + 22, y0 + i * h + 40], [(x0 + x1) / 2 - 22, y0 + i * h + 40]], '#cfc6b0', 2); S.box(x, r, (x0 + x1) / 2 - 30, y0 + i * h + 48, (x0 + x1) / 2 + 30, y0 + i * h + 64, C.CREAM, 2); } };
  S.layout('objets'); S.sansFiche();
  const VX = 690, VY = 430;
  S.decor((x, r) => {
    // les Archives : une allée de classeurs qui s'enfonce dans le noir, une lampe tous les dix pas
    x.fillStyle = '#2c5a5c'; x.fillRect(0, 0, 1920, 1080);
    const mur = (xa, xb, ya0, ya1, yb0, yb1) => { P.forme(x, r, [[xa, ya0], [xb, yb0], [xb, yb1], [xa, ya1]], '#8fb09a', '#44706a', 5, [xa, 0, xb, 0]);
      for (let k = 1; k < 7; k++) K.line(x, r, [[xa, ya0 + (ya1 - ya0) * k / 7], [xb, yb0 + (yb1 - yb0) * k / 7]], 2.2, C.INK, 1);
      for (let k = 1; k < 9; k++) { const t = 1 - Math.pow(1 - k / 9, 2.1), xx = xa + (xb - xa) * t, y0 = ya0 + (yb0 - ya0) * t, y1 = ya1 + (yb1 - ya1) * t; K.line(x, r, [[xx, y0], [xx, y1]], 3 - t * 1.6, C.INK, 1);
        for (let j = 0; j < 7; j++) { const yy = y0 + (y1 - y0) * (j + 0.5) / 7, w = 22 * (1 - t * 0.8) * (xb > xa ? -1 : 1); x.save(); x.globalAlpha = 0.8; K.line(x, r, [[xx + w * 0.4, yy], [xx + w * 1.5, yy + (VY - yy) * 0.02]], 3.5 * (1 - t * 0.6), '#e9e2cf', 0.5); x.restore(); } } };
    mur(470, 646, 20, 900, 392, 500); mur(910, 734, 20, 900, 392, 500);
    P.forme(x, r, [[470, 900], [646, 500], [734, 500], [910, 900]], '#c2412b', '#6a2430', 4);
    P.forme(x, r, [[470, 20], [646, 392], [734, 392], [910, 20]], '#3f7478', '#24484e', 4);
    x.fillStyle = '#16282e'; x.fillRect(646, 392, 88, 108); P.oeil(x, r, VX, 446, 16, '#f0c552', 1, { blanc: '#f0c552', trait: '#0a1014', fente: 1, lw: 2 });
    [[0.0, 1], [0.42, 0.62], [0.66, 0.4], [0.82, 0.25]].forEach(q => { const t = q[0], ly = 20 + (392 - 20) * t, s = q[1]; K.line(x, r, [[VX, ly], [VX, ly + 70 * s]], 3 * s + 1, C.INK, 0.5); P.forme(x, r, [[VX - 36 * s, ly + 110 * s], [VX + 36 * s, ly + 110 * s], [VX + 16 * s, ly + 68 * s], [VX - 16 * s, ly + 68 * s]], '#58a05c', '#2f5a34', 3); });
    // les classeurs de face, à droite, qui continuent derrière la feuille ; le sol
    for (let i = 0; i < 7; i++) cabinet(x, r, 910 + i * 150, 20, 1060 + i * 150, 900, 8);
    P.forme(x, r, [[-10, 900], [1930, 896], [1930, 1090], [-10, 1090]], '#d0a878', '#8a6058', 6);
    for (let i = 0; i < 16; i++) { x.save(); x.globalAlpha = 0.4; K.line(x, r, [[VX + (i - 8) * 60, 902], [VX + (i - 8) * 240, 1082]], 2, C.INK, 1.5); x.restore(); }
    // l'échelle roulante, sur son rail, et un tiroir resté ouvert tout en haut
    K.line(x, r, [[912, 46], [1930, 44]], 12, C.INK, 0.4); K.line(x, r, [[912, 46], [1930, 44]], 6, C.BRASS, 0.4); [[1600, 1560], [1730, 1700]].forEach(q => { K.line(x, r, [[q[0], 40], [q[1], 946]], 20, C.INK, 0.6); K.line(x, r, [[q[0], 40], [q[1], 946]], 11, '#c8844c', 0.6); }); for (let k = 0; k < 11; k++) { const t = (k + 0.6) / 11.4, y = 40 + 906 * t; K.line(x, r, [[1600 - 40 * t, y], [1730 - 30 * t, y]], 16, C.INK, 0.5); K.line(x, r, [[1602 - 40 * t, y], [1728 - 30 * t, y]], 8, '#e0a868', 0.5); } [1560, 1700].forEach(q => K.blob(x, r, q, 950, 13, 13, '#3a3448', 5));
    P.forme(x, r, [[1798, 250], [1930, 250], [1930, 340], [1780, 340]], '#a4c4a4', '#5c8a7c', 6); [[1822, '#d8402c'], [1856, '#f0c552'], [1890, '#3a78b8']].forEach(q => K.shape(x, r, [[q[0] - 16, 190], [q[0] + 22, 184], [q[0] + 24, 252], [q[0] - 16, 252]], q[1], 4)); S.box(x, r, 1836, 286, 1900, 308, C.CREAM, 3);
    // devant, le grand classeur
    P.ombre(x, 270, 986, 250, 20, 0.6);
    cabinet(x, r, 60, 300, 460, 980, 5);
    // le bureau du gardien, des piles de dossiers, la lampe
    P.ombre(x, 695, 964, 210, 16, 0.6);
    P.forme(x, r, [[520, 760], [870, 760], [870, 800], [520, 800]], '#8a623a', '#4a3020', 5); P.forme(x, r, [[536, 800], [854, 800], [854, 880], [536, 880]], '#5b3f2a', '#2c1c14', 4);
    K.line(x, r, [[540, 800], [540, 960]], 10, C.INK, 0.2); K.line(x, r, [[850, 800], [850, 960]], 10, C.INK, 0.2);
    [[560, 930, 5], [600, 940, 8], [880, 938, 6]].forEach(q => { for (let k = 0; k < q[2]; k++) K.shape(x, r, [[q[0] - 34 + (k % 2) * 4, q[1] - k * 9], [q[0] + 34 + (k % 3) * 3, q[1] - k * 9], [q[0] + 34, q[1] - k * 9 + 9], [q[0] - 34, q[1] - k * 9 + 9]], k % 3 ? '#e9d7a8' : '#f1e7cf', 2.5); });
    K.line(x, r, [[810, 760], [790, 680], [826, 640]], 6, C.INK, 0.3); P.forme(x, r, [[796, 628], [864, 628], [852, 598], [810, 598]], '#58a05c', '#2f5a34', 4);
    // la lumière : le noir bleu des Archives, les lampes de l'allée de plus en plus petites, la lampe du bureau
    P.lumiere(x, { ombre: '#10343c', force: 0.26,
      feux: [{ x: 830, y: 690, r: 360, k: 1, c: '255,200,110', a: 0.34 }, { x: VX, y: 130, r: 330, k: 0.95, c: '255,214,150', a: 0.2 }, { x: VX, y: 250, r: 200, k: 0.8, c: '255,214,150', a: 0.16 }, { x: VX, y: 330, r: 120, k: 0.7, c: '255,214,150', a: 0.14 }, { x: 260, y: 600, r: 520, k: 0.75 }, { x: 690, y: 900, r: 420, sy: 0.3, k: 0.5 }] });
    P.brume(x, 380, 520, '40,70,80', 0.18, 0, 640, 740);
    S.fiche(x);
    S.support(x, r, 'fiche');
    P.vignette(x, 0.26, 900, 600, 760, 1350, '8,40,46');
  });
  // les lampes de l'allée vacillent chacune à son rythme ; des feuilles volantes descendent l'allée
  S.halo(VX, 130, 170, { c: 'or', min: 0.5, T: 2.3 }); S.halo(VX, 250, 100, { c: 'or', min: 0.3, T: 0.4, phase: 1 }); S.halo(VX, 330, 60, { c: 'or', min: 0.5, T: 3.1, phase: 2 });
  const feuille = k => S.piece('feuille_' + k, 560, 200, 260, 320, (x, r) => { [[600, 260, 0.4], [740, 330, -0.5], [660, 440, 0.2]].forEach((q, i) => { if (i !== k && k < 3) return; x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); K.shape(x, r, [[-13, -17], [13, -17], [13, 17], [-13, 17]], '#f1e7cf', 2.5); K.line(x, r, [[-7, -6], [7, -6]], 1.2, C.INK, 0.3); K.line(x, r, [[-7, 2], [5, 2]], 1.2, C.INK, 0.3); x.restore(); }); });
  S.calque({ frames: [feuille(0)], bob: 40, bobT: 9, bx: 18, rot: 14, rotT: 4 }); S.calque({ frames: [feuille(1)], bob: -34, bobT: 11, bx: -22, rot: -18, rotT: 5, phase: 3 }); S.calque({ frames: [feuille(2)], bob: 26, bobT: 7, bx: 14, rot: 10, rotT: 3.4, phase: 5 });
  // le gardien : un ange de bureau, la tête sur les bras, plein d'yeux fermés
  const keeper = k => S.piece('gardien_' + k, 540, 560, 310, 210, (x, r) => {
    K.shape(x, r, [[560, 760], [600, 640], [690, 600], [790, 640], [830, 760]], C.CREAM, 5);
    K.shape(x, r, [[580, 700], [520, 620], [546, 600], [610, 660]], C.CREAM, 4); K.shape(x, r, [[810, 700], [870, 620], [846, 600], [780, 660]], C.CREAM, 4);
    K.blob(x, r, 696, 672, 56, 46, '#f1e7cf', 5);
    K.ring(x, r, 696, 610, 50, 12, 40, 7, C.YELLOW, 3);
    [[664, 664], [700, 652], [732, 668], [684, 694], [716, 696]].forEach((q, i) => { if (k && i === 2) K.almond(x, r, q[0], q[1], 13, 7, C.BLUE, 0, 0, 1); else K.line(x, r, [[q[0] - 11, q[1]], [q[0], q[1] + 5], [q[0] + 11, q[1]]], 2.6, C.INK, 0.2); });
    S.box(x, r, 610, 744, 790, 768, C.CREAM, 3);
  });
  S.calque({ frames: [keeper(0), keeper(1), keeper(0)], durees: [6, 1.3, 0.1], sons: ['', 'paupiere', ''], volume: 0.25 });
  const z = S.piece('zzz', 740, 500, 140, 110, (x, r) => { S.text(x, 'Z', 770, 590, 24, C.INK); S.text(x, 'Z', 806, 556, 32, C.INK); S.text(x, 'Z', 850, 520, 40, C.INK); });
  S.calque({ frames: [z], bob: 6, bobT: 2.5, alphaMin: 0.15, alphaT: 2.5 });
  S.halo(830, 680, 170, { min: 0.6, T: 0.7 });
  // le tiroir ouvert : des dossiers à vos noms
  const drawer = S.piece('tiroir', 30, 290, 470, 200, (x, r) => {
    K.shape(x, r, [[70, 400], [450, 400], [490, 470], [30, 470]], STEEL2, 5);
    ['RAT', 'CRAPAUD', 'HIBOU', 'SERPENT'].forEach((n, i) => { const x0 = 92 + i * 90; K.shape(x, r, [[x0, 310 + (i % 2) * 8], [x0 + 80, 312], [x0 + 82, 420], [x0 - 2, 420]], i % 2 ? '#e9d7a8' : '#f1e7cf', 3); K.shape(x, r, [[x0 + 8, 300 + (i % 2) * 8], [x0 + 46, 300 + (i % 2) * 8], [x0 + 48, 314], [x0 + 6, 314]], '#e9d7a8', 2); S.text(x, n, x0 + 40, 360 + (i % 2) * 8, 12, C.INK, { max: 74 }); });
    S.box(x, r, 70, 420, 450, 470, STEEL2, 5);
  });
  // les tiroirs du bas : ils débordent de cartes
  const bottom = S.piece('tiroirs_bas', 40, 770, 440, 230, (x, r) => {
    [[90, 800, -0.2], [170, 786, 0.1], [250, 806, -0.05], [330, 790, 0.18], [400, 812, -0.12]].forEach((q, i) => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); K.shape(x, r, [[-26, -40], [26, -40], [26, 40], [-26, 40]], [C.RED, C.BLUE, C.CREAM, C.GREEN, C.YELLOW][i], 3); x.restore(); });
    K.shape(x, r, [[64, 840], [456, 840], [476, 980], [44, 980]], STEEL2, 5);
    S.box(x, r, 220, 880, 300, 896, C.CREAM, 2);
  });
  S.objet({ option: 0, piece: drawer, tag: [690, 420, 330, 122], son: 'feuilles' });
  S.objet({ option: 1, piece: bottom, tag: [270, 690, 330, 122], son: 'feuilles' });
  S.bruit('ronflement', 4.2, 0.2, 0.3);
};
