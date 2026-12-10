// Le Guichet : un guichet au milieu du chemin. Derrière la vitre, personne. Un formulaire, un crayon au bout d'une ficelle qui se balance,
// une sonnette que personne ne touche et qui sonne quand même.
window.SCENES = window.SCENES || {};
window.SCENES.guichet = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    S.sky(x, 0, 700, '#d7d9cf', '#ece3cb');
    // un chemin qui file droit jusqu'à l'horizon, des poteaux de file d'attente
    K.shape(x, r, [[-10, 690], [1930, 684], [1930, 1090], [-10, 1090]], '#cdbf9c', 6);
    // le chemin file vers le guichet, à gauche : ses bords ne passent plus sous la ligne du bas (x 850 à 1470, y 962 : retour du PC)
    K.shape(x, r, [[900, 690], [1020, 690], [720, 1090], [180, 1090]], '#e0d4b4', 3);
    [[1500, 640], [1700, 640], [1850, 640]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[0], q[1] + 60]], 6, C.INK, 0.2); K.blob(x, r, q[0], q[1] - 4, 8, 8, C.BRASS, 2.5); });
    K.line(x, r, [[1500, 650], [1600, 672], [1700, 650], [1775, 668], [1850, 650]], 3, C.RED, 0.6);
    S.bande(x, r, 'dalle');
    // le guichet : une cabine, une vitre, une tablette
    S.box(x, r, 70, 330, 450, 960, '#8a9a8e', 7);
    S.box(x, r, 100, 360, 420, 640, '#cfe0dc', 5);
    S.shadow(x, 0.25, () => { x.fillStyle = '#ffffff'; x.beginPath(); x.moveTo(120, 380); x.lineTo(200, 380); x.lineTo(140, 620); x.lineTo(110, 620); x.closePath(); x.fill(); });
    K.ring(x, r, 260, 520, 34, 34, 22, 22, '#9fb0ab', 3);
    S.box(x, r, 50, 640, 470, 680, '#6b5b4a', 5);
    S.box(x, r, 40, 300, 480, 346, C.CREAM, 5); S.text(x, 'GUICHET', 260, 324, 24, C.INK, { spacing: 8 });
    // le formulaire
    K.shape(x, r, [[150, 610], [290, 604], [296, 650], [154, 656]], '#f6efdc', 3);
    S.text(x, 'DÉNONCIATION', 222, 622, 11, C.RED, { rot: -0.04, spacing: 1 }); [632, 642].forEach(yy => K.line(x, r, [[166, yy + 2], [280, yy - 2]], 1.2, C.INK, 0.2));
    // la sonnette
    K.blob(x, r, 390, 632, 26, 8, C.INK, 0);
    S.vignette(x, 0.3, 960, 520, 520, 1250);
    S.enseigne(x, r, 'pierre');
  });
  const pencil = S.piece('crayon', 300, 640, 70, 200, (x, r) => { K.line(x, r, [[334, 650], [334, 760]], 1.6, C.INK, 0.3); K.shape(x, r, [[328, 760], [340, 760], [340, 820], [334, 834], [328, 820]], C.YELLOW, 2.5); });
  S.calque({ frames: [pencil], rot: 14, rotT: 2.8, px: 0.49, py: 0.05 });
  const bell = k => S.piece('sonnette_' + k, 350, 580, 80, 60, (x, r) => { K.shape(x, r, [[366, 630], [370, 610], [390, 600 - k * 4], [410, 610], [414, 630]], C.BRASS, 3); K.blob(x, r, 390, 598 - k * 6, 5, 4, C.INK, 0); });
  S.calque({ frames: [bell(1), bell(0)], durees: [0.15, 9.85], sons: ['sonnette', ''], volume: 0.2, phase: 0.2 });
  const flick = S.piece('neon', 100, 360, 320, 280, (x, r) => { x.fillStyle = 'rgba(255,255,255,0.35)'; x.fillRect(102, 362, 316, 276); });
  S.calque({ frames: ['', flick, '', flick, ''], durees: [4, 0.06, 0.08, 0.05, 1.5] });
};
