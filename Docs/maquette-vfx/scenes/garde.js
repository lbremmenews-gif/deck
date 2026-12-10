// Le Tour de Garde : la nuit est tombée d'un coup. Un feu, des étoiles qui clignent, la lune. Il faut que l'un de vous veille.
window.SCENES = window.SCENES || {};
window.SCENES.garde = S => {
  const { C, K } = S;
  S.layout('heros');
  const stars = [];
  S.decor((x, r) => {
    S.sky(x, 0, 700, '#16203a', '#3a4060');
    for (let i = 0; i < 90; i++) { const sx = r() * 1920, sy = r() * 640; stars.push([sx, sy]); K.blob(x, r, sx, sy, 1.6 + r() * 1.6, 1.6 + r() * 1.6, '#f1e7cf', 0); }
    K.blob(x, r, 1720, 330, 60, 60, '#f1e7cf', 4); K.blob(x, r, 1744, 318, 50, 54, '#3a4060', 0);
    // les collines noires, l'herbe sombre
    K.shape(x, r, [[-10, 640], [400, 600], [900, 650], [1400, 610], [1930, 640], [1930, 1090], [-10, 1090]], '#1f2a24', 6);
    S.bande(x, r, 'herbe', { fill: '#c9bb94' });
    // le feu : un cercle de pierres, des bûches
    [[150, 930], [200, 950], [270, 956], [340, 950], [390, 930], [370, 905], [140, 905]].forEach(q => K.blob(x, r, q[0], q[1], 22, 14, '#8d8170', 3));
    K.line(x, r, [[170, 920], [370, 880]], 14, '#5b3f2a', 0.3); K.line(x, r, [[180, 880], [360, 924]], 14, '#6b4c33', 0.3);
    S.enseigne(x, r, 'bois');
  });
  const glow = S.piece('lueur', 0, 520, 540, 540, (x, r) => S.glow(x, 270, 870, 260, 0.45, '255,170,80'));
  S.calque({ frames: [glow], alphaMin: 0.55, alphaT: 0.9 });
  // une flamme : une goutte renversée, tracée à la main, qui penche selon l'image
  const flame = (x, cx, by, w, h, lean, col) => {
    x.save(); x.beginPath(); x.moveTo(cx - w, by);
    x.bezierCurveTo(cx - w * 1.1, by - h * 0.45, cx - w * 0.2 + lean * 0.4, by - h * 0.7, cx + lean, by - h);
    x.bezierCurveTo(cx + w * 0.3 + lean * 0.4, by - h * 0.65, cx + w * 1.1, by - h * 0.45, cx + w, by);
    x.closePath(); x.fillStyle = col; x.fill(); x.lineWidth = 4; x.strokeStyle = C.INK; x.lineJoin = 'round'; x.stroke(); x.restore();
  };
  const fire = k => S.piece('feu_' + k, 160, 640, 220, 280, (x, r) => {
    const l = [0, 14, -12][k], h = [210, 236, 220][k];
    flame(x, 222, 900, 34, h * 0.62, l - 10, C.ORANGE); flame(x, 318, 900, 34, h * 0.68, l + 8, C.ORANGE);
    flame(x, 270, 902, 62, h, l, C.ORANGE);
    flame(x, 270, 902, 34, h * 0.6, l * 0.6, C.YELLOW);
  });
  S.calque({ frames: [fire(0), fire(1), fire(2)], durees: [0.14, 0.16, 0.12] });
  S.bruit('feu', 1.75, 0.1, 0);
  const spark = S.piece('etincelle', 230, 560, 100, 200, (x, r) => { K.blob(x, r, 270, 700, 3, 3, C.YELLOW, 0); K.blob(x, r, 290, 650, 2.5, 2.5, C.ORANGE, 0); });
  S.calque({ frames: [spark, ''], durees: [1.2, 0.5], bob: -40, bobT: 1.7, alphaMin: 0, alphaT: 1.7 });
  // quelques étoiles qui clignent
  const tw = k => S.piece('etoiles_' + k, 500, 270, 1400, 380, (x, r) => { const rr = K.rnd(30 + k); for (let i = 0; i < 9; i++) { const sx = 520 + rr() * 1360, sy = 280 + rr() * 360; K.line(x, r, [[sx - 7, sy], [sx + 7, sy]], 2.5, '#fffbe8', 0.1); K.line(x, r, [[sx, sy - 7], [sx, sy + 7]], 2.5, '#fffbe8', 0.1); } });
  S.calque({ frames: [tw(0), tw(1), ''], durees: [0.8, 0.8, 0.6] });
  S.bruit('grillons', 3.6, 0.12, 1);
};
