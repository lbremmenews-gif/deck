// Le Couronnement : un coussin, et dessus quelque chose de trop beau pour vous. Il n'y en a qu'un. Des rayons tournent derrière, il scintille.
window.SCENES = window.SCENES || {};
window.SCENES.couronnement = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    x.fillStyle = '#d9c9a5'; x.fillRect(0, 0, 1920, 1080);
    // des bannières
    [70, 1610, 1800].forEach((bx, i) => { K.shape(x, r, [[bx, 0], [bx + 110, 0], [bx + 110, 420], [bx + 55, 380], [bx, 420]], i % 2 ? C.BLUE : C.RED, 5); K.blob(x, r, bx + 55, 220, 26, 26, C.YELLOW, 3); });
    K.shape(x, r, [[-10, 690], [1930, 686], [1930, 1090], [-10, 1090]], '#a8916a', 6);
    S.bande(x, r, 'tapis');
    // la colonne et le coussin
    S.box(x, r, 180, 820, 340, 990, '#e8dfc8', 6); S.box(x, r, 160, 800, 360, 830, '#d8ccb0', 5);
    K.shape(x, r, [[140, 800], [380, 800], [360, 740], [160, 740]], '#a3262a', 5);
    [[140, 800], [380, 800], [160, 740], [360, 740]].forEach(q => K.blob(x, r, q[0], q[1], 9, 9, C.YELLOW, 2.5));
    S.vignette(x, 0.3, 700, 560, 480, 1250);
    S.enseigne(x, r, 'parchemin');
  });
  const rays = S.piece('rayons', 60, 440, 400, 400, (x, r) => {
    x.save(); for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6, b = a + Math.PI / 14;
      const g = x.createRadialGradient(260, 640, 30, 260, 640, 195); g.addColorStop(0, 'rgba(255,226,140,0.85)'); g.addColorStop(1, 'rgba(255,226,140,0)');
      x.fillStyle = g; x.beginPath(); x.moveTo(260, 640); x.lineTo(260 + Math.cos(a) * 200, 640 + Math.sin(a) * 200); x.lineTo(260 + Math.cos(b) * 200, 640 + Math.sin(b) * 200); x.closePath(); x.fill(); }
    x.restore(); });
  S.calque({ frames: [rays], rot: 10, rotT: 12, alphaMin: 0.4, alphaT: 4 });
  // l'insigne : une couronne trop belle
  const crown = S.piece('insigne', 150, 580, 220, 180, (x, r) => {
    K.shape(x, r, [[180, 740], [180, 650], [215, 690], [235, 610], [260, 680], [285, 610], [305, 690], [340, 650], [340, 740]], C.YELLOW, 5);
    [[235, 610, C.RED], [285, 610, C.BLUE], [260, 700, C.GREEN]].forEach(q => K.blob(x, r, q[0], q[1], 10, 10, q[2], 3));
    K.line(x, r, [[184, 720], [336, 720]], 2, C.INK, 0.3);
  });
  S.calque({ frames: [crown], bob: 4, bobT: 3 });
  const tw = k => S.piece('eclat_' + k, 140, 560, 240, 200, (x, r) => { [[[196, 640], [320, 610]], [[240, 580], [330, 700]], [[180, 690], [290, 580]]][k].forEach(q => { K.line(x, r, [[q[0] - 10, q[1]], [q[0] + 10, q[1]]], 3, '#ffffff', 0.1); K.line(x, r, [[q[0], q[1] - 10], [q[0], q[1] + 10]], 3, '#ffffff', 0.1); }); });
  S.calque({ frames: [tw(0), '', tw(1), '', tw(2), ''], durees: [0.3, 0.6, 0.3, 0.8, 0.3, 0.5] });
  S.bruit('verre', 8, 0.08, 0.2);
};
