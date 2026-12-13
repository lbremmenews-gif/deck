// Le Reliquaire : grand comme une armoire, fermé par un loquet d'enfant. De la lumière filtre entre les portes ; le loquet tremble, comme si on poussait.
window.SCENES = window.SCENES || {};
window.SCENES.reliquaire = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    x.fillStyle = '#3a2f3e'; x.fillRect(0, 0, 1920, 1080);
    for (let i = 0; i < 26; i++) K.line(x, r, [[i * 76, 0], [i * 76, 700]], 2, '#463a4a', 0.3);
    K.shape(x, r, [[-10, 690], [1930, 686], [1930, 1090], [-10, 1090]], '#2a2230', 6);
    S.bande(x, r, 'tapis');
    // l'armoire-reliquaire, dorée, ses deux portes
    K.shape(x, r, [[70, 980], [70, 360], [260, 290], [450, 360], [450, 980]], C.BRASS, 7);
    K.shape(x, r, [[100, 960], [100, 380], [258, 324], [258, 960]], '#8c2f2f', 5); K.shape(x, r, [[262, 960], [262, 324], [420, 380], [420, 960]], '#8c2f2f', 5);
    [[180, 520], [340, 520], [180, 760], [340, 760]].forEach(q => { K.ring(x, r, q[0], q[1], 46, 46, 30, 30, C.BRASS, 3); K.almond(x, r, q[0], q[1], 22, 12, C.CREAM, 0, 0, 1); });
    K.shape(x, r, [[240, 300], [280, 300], [276, 250], [244, 250]], C.BRASS, 3); K.blob(x, r, 260, 240, 14, 14, C.BRASS, 3);
    S.vignette(x, 0.45, 960, 560, 420, 1250);
    S.enseigne(x, r, 'bois');
  });
  const crack = S.piece('lumiere', 200, 320, 120, 660, (x, r) => { x.fillStyle = 'rgba(255,236,170,0.9)'; x.fillRect(256, 330, 8, 630); S.glow(x, 260, 640, 60, 0.4); });
  S.calque({ frames: [crack], alphaMin: 0.2, alphaT: 2.2 });
  // le loquet d'enfant : en plastique, jaune et bleu
  const latch = k => S.piece('loquet_' + k, 220, 600, 80, 80, (x, r) => { S.box(x, r, 236, 620 + k * 3, 284, 656 + k * 3, C.YELLOW, 3); K.blob(x, r, 260, 638 + k * 3, 9, 9, C.BLUE, 2.5); });
  S.calque({ frames: [latch(0), latch(1), latch(0), latch(1), latch(0)], durees: [6.6, 0.08, 0.08, 0.08, 0.6], sons: ['', 'cadre', '', '', ''], volume: 0.25 });
};
