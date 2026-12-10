// La Gamelle : une gamelle pleine, au milieu de rien. Un nom écrit dessus, qui n'est le nom d'aucun de vous. Elle fume encore. Une cuillère tinte.
window.SCENES = window.SCENES || {};
window.SCENES.gamelle = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    // rien : un sol pâle, un horizon, un tapis
    S.sky(x, 0, 700, '#dcd6c6', '#ebe4d2');
    K.shape(x, r, [[-10, 690], [1930, 688], [1930, 1090], [-10, 1090]], '#d6ccb6', 5);
    S.shadow(x, 0.12, () => { for (let i = 0; i < 16; i++) K.line(x, r, [[i * 130, 700], [i * 160 - 320, 1080]], 1.4, C.INK, 0.3); });
    S.bande(x, r, 'tapis', { fill: '#7a8a6a', inner: '#e9e1c8' });
    // le tapis de la gamelle
    K.shape(x, r, [[70, 840], [450, 830], [470, 950], [50, 960]], '#b44a3a', 5); K.line(x, r, [[90, 852], [440, 844]], 2, C.CREAM, 0.4);
    // la gamelle et son nom
    K.shape(x, r, [[100, 800], [420, 800], [390, 900], [130, 900]], '#9db0b8', 6);
    K.blob(x, r, 260, 800, 160, 30, '#b9c8cc', 5);
    K.blob(x, r, 260, 790, 132, 30, '#a5643a', 4);
    [[200, 780], [250, 770], [310, 782], [230, 800], [290, 798]].forEach(q => K.blob(x, r, q[0], q[1], 18, 9, '#8c4f2c', 2.5));
    S.text(x, 'FIDÈLE', 260, 862, 26, C.INK, { spacing: 6 });
    S.vignette(x, 0.25, 960, 560, 520, 1250);
    S.enseigne(x, r, 'bois');
  });
  const steam = k => S.piece('fumee_' + k, 140, 560, 240, 240, (x, r) => { [[200, 0], [260, 1], [320, 0]].forEach((q, i) => { const d = (k + i) % 2 ? 12 : -12; K.line(x, r, [[q[0], 770], [q[0] + d, 720], [q[0] - d, 670], [q[0] + d, 620], [q[0], 590]], 4, '#ffffff', 1); }); });
  S.calque({ frames: [steam(0), steam(1)], durees: [0.6, 0.6], alphaMin: 0.35, alphaT: 2.6, bob: -6, bobT: 2.4 });
  const spoon = S.piece('cuillere', 330, 700, 120, 110, (x, r) => { K.line(x, r, [[350, 790], [420, 716]], 6, '#8a989e', 0.2); K.blob(x, r, 352, 788, 12, 8, '#8a989e', 3); });
  S.calque({ frames: [spoon], rot: 3, rotT: 7, px: 0.2, py: 0.85, sons: [], durees: [] });
  S.bruit('tasse', 8, 0.15, 3);
};
