// Les Archives : des classeurs jusqu'au plafond, un gardien qui dort sur son bureau. Le tiroir ouvert aux noms des joueurs (lire les dossiers),
// les tiroirs du bas qui débordent (les vider). Il ronfle ; parfois un de ses yeux s'ouvre, puis se referme.
window.SCENES = window.SCENES || {};
window.SCENES.archives = S => {
  const { C, K } = S;
  const STEEL = '#7d8a7a', STEEL2 = '#66725f';
  const cabinet = (x, r, x0, y0, x1, y1, rows) => { S.box(x, r, x0, y0, x1, y1, STEEL, 6); const h = (y1 - y0) / rows; for (let i = 0; i < rows; i++) { S.box(x, r, x0 + 12, y0 + i * h + 10, x1 - 12, y0 + (i + 1) * h - 6, STEEL2, 3); K.shape(x, r, [[(x0 + x1) / 2 - 22, y0 + i * h + 30], [(x0 + x1) / 2 + 22, y0 + i * h + 30], [(x0 + x1) / 2 + 22, y0 + i * h + 40], [(x0 + x1) / 2 - 22, y0 + i * h + 40]], '#cfc6b0', 2); S.box(x, r, (x0 + x1) / 2 - 30, y0 + i * h + 48, (x0 + x1) / 2 + 30, y0 + i * h + 64, C.CREAM, 2); } };
  S.layout('objets');
  S.decor((x, r) => {
    x.fillStyle = '#c9bfa6'; x.fillRect(0, 0, 1920, 1080);
    // les rangées du fond, jusqu'au plafond
    for (let i = 0; i < 13; i++) cabinet(x, r, i * 150 - 20, 60, i * 150 + 120, 640, 6);
    S.shadow(x, 0.45, () => { x.fillStyle = '#2c2a33'; x.fillRect(0, 60, 1920, 580); });
    K.shape(x, r, [[-10, 900], [1930, 896], [1930, 1090], [-10, 1090]], '#6f6559', 6);
    // devant, le grand classeur
    cabinet(x, r, 60, 300, 460, 980, 5);
    // le bureau du gardien
    S.box(x, r, 520, 760, 870, 800, '#5b3f2a', 5); K.line(x, r, [[540, 800], [540, 960]], 8, C.INK, 0.2); K.line(x, r, [[850, 800], [850, 960]], 8, C.INK, 0.2);
    // la lampe
    K.line(x, r, [[810, 760], [790, 680], [826, 640]], 5, C.INK, 0.3); K.shape(x, r, [[800, 626], [860, 626], [850, 600], [812, 600]], C.GREEN, 4);
    S.vignette(x, 0.35, 460, 640, 380, 1200);
    S.support(x, r, 'fiche');
  });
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
  const lamp = S.piece('lumiere', 690, 560, 280, 260, (x, r) => S.glow(x, 830, 680, 130, 0.45));
  S.calque({ frames: [lamp], alphaMin: 0.55, alphaT: 0.7 });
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
