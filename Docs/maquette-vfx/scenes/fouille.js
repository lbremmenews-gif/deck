// La Fouille : un portique au milieu du chemin, sans mur autour. Sa lampe passe du vert au rouge et il sonne ; devant, ce qu'on a vidé de ses poches.
window.SCENES = window.SCENES || {};
window.SCENES.fouille = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    S.sky(x, 0, 700, '#d6d4c8', '#ebe2c9');
    K.shape(x, r, [[-10, 690], [1930, 686], [1930, 1090], [-10, 1090]], '#bfb293', 6);
    S.bande(x, r, 'dalle');
    // le portique
    S.box(x, r, 90, 330, 140, 990, '#9aa3a8', 6); S.box(x, r, 380, 330, 430, 990, '#9aa3a8', 6); S.box(x, r, 80, 300, 440, 350, '#8a9398', 6);
    for (let i = 0; i < 8; i++) { K.line(x, r, [[100, 380 + i * 70], [130, 380 + i * 70]], 2, C.INK, 0.2); K.line(x, r, [[390, 380 + i * 70], [420, 380 + i * 70]], 2, C.INK, 0.2); }
    S.box(x, r, 240, 270, 280, 300, '#5a5560', 3);
    // ce qui est étalé par terre : des clés, des pièces, une carte, un bonbon
    K.ring(x, r, 210, 960, 12, 12, 6, 6, C.BRASS, 2.5); K.line(x, r, [[220, 966], [248, 980]], 4, C.BRASS, 0.2);
    [[300, 970], [320, 960], [330, 980]].forEach(q => K.blob(x, r, q[0], q[1], 9, 6, C.YELLOW, 2.5));
    x.save(); x.translate(400, 950); x.rotate(0.3); S.box(x, r, -22, -32, 22, 32, C.CREAM, 3); K.blob(x, r, 0, 0, 8, 8, C.RED, 2); x.restore();
    K.blob(x, r, 160, 990, 12, 8, C.RED, 2.5);
    S.vignette(x, 0.3, 900, 560, 500, 1250);
    S.enseigne(x, r, 'pierre');
  });
  const lamp = col => S.piece('lampe_' + (col === C.RED ? 'rouge' : 'verte'), 220, 230, 80, 60, (x, r) => { K.blob(x, r, 260, 262, 20, 14, col, 3); S.glow(x, 260, 262, 40, 0.5, col === C.RED ? '230,80,60' : '120,220,120'); });
  S.calque({ frames: [lamp(C.GREEN), lamp(C.RED), lamp(C.GREEN), lamp(C.RED), lamp(C.GREEN)], durees: [5.2, 0.25, 0.15, 0.25, 0.8], sons: ['', 'bip', '', 'bip', ''], volume: 0.25 });
  const scan = S.piece('balayage', 140, 340, 240, 640, (x, r) => { x.fillStyle = 'rgba(160,230,160,0.35)'; x.fillRect(142, 340, 236, 10); });
  S.calque({ frames: [scan], bob: 300, bobT: 3, alphaMin: 0.2, alphaT: 1.5 });
};
