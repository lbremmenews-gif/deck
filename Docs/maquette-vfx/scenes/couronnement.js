// Le Couronnement : un coussin, et dessus quelque chose de trop beau pour vous. Il n'y en a qu'un. Des rayons tournent derrière, il scintille.
window.SCENES = window.SCENES || {};
window.SCENES.couronnement = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  const RAY = [[330, 250], [520, 250], [470, 1100], [40, 1100]];
  S.decor((x, r) => {
    // la salle du trône : pierre blonde, hautes fenêtres, bannières, un dallage qui brille
    P.mur(x, r, 0, 0, 1920, 700, { c0: '#e6d2a4', c1: '#a8895c', clair: '#fff6da', sombre: '#5a4428', bh: 90, bw: 190 });
    [1520, 1860].forEach(cx => { const pts = P.archePts(cx, 640, 110, 560, true); P.dans(x, r, pts, 6, () => { P.ciel(x, 80, 640, [[0, '#9cd0e0'], [1, '#f6f0d0']], cx - 60, cx + 60); K.line(x, r, [[cx, 80], [cx, 640]], 4, C.INK, 1); [220, 360, 500].forEach(yy => K.line(x, r, [[cx - 56, yy], [cx + 56, yy]], 3, C.INK, 1)); }); });
    [70, 1640].forEach((bx, i) => { K.line(x, r, [[bx - 14, 8], [bx + 124, 8]], 7, C.INK, 0.5); P.forme(x, r, [[bx, 6], [bx + 110, 6], [bx + 110, 430], [bx + 55, 388], [bx, 430]], i % 2 ? '#3566b8' : '#c2412b', i % 2 ? '#1c3060' : '#7c2420', 5); K.rays(x, r, bx + 55, 220, 28, 38, 50, 12, '#f0c552', '#f0c552', 2); K.blob(x, r, bx + 55, 220, 27, 27, '#f0c552', 3); P.oeil(x, r, bx + 55, 220, 17, C.RED, 1, { lw: 2 }); });
    P.dallage(x, r, 700, 1080, 960, { c0: '#f1e2b8', c1: '#b8935a', n: 16, rows: 5, vy: 470, large: 3800, air: '90,60,40', airA: 0.3 });
    // le grand tapis rouge qui file vers nous, sous la bande des cartes
    P.forme(x, r, [[820, 702], [1100, 702], [1420, 1090], [500, 1090]], '#b8402c', '#6a1e22', 5); K.line(x, r, [[850, 706], [560, 1088]], 3, '#f0c552', 1); K.line(x, r, [[1070, 706], [1360, 1088]], 3, '#f0c552', 1);
    S.bande(x, r, 'tapis');
    // la colonne et le coussin
    P.ombre(x, 260, 994, 150, 18, 0.5);
    P.forme(x, r, [[180, 820], [340, 820], [340, 990], [180, 990]], '#f6efdc', '#b9a682', 6, [180, 0, 340, 0]); for (let k = 1; k < 4; k++) { x.save(); x.globalAlpha = 0.4; K.line(x, r, [[180 + k * 40, 834], [180 + k * 40, 984]], 2, C.INK, 1); x.restore(); }
    P.forme(x, r, [[160, 800], [360, 800], [360, 830], [160, 830]], '#e8dfc8', '#b9a682', 5);
    P.forme(x, r, [[140, 800], [380, 800], [360, 740], [160, 740]], '#c2412b', '#7c2420', 5);
    [[140, 800], [380, 800], [160, 740], [360, 740]].forEach(q => { K.blob(x, r, q[0], q[1], 9, 9, '#f0c552', 2.5); K.line(x, r, [[q[0], q[1] + 8], [q[0], q[1] + 22]], 3, '#f0c552', 0.5); });
    // la lumière : un grand rai de soleil tombe sur le coussin, le reste de la salle est doux
    P.lumiere(x, { ombre: '#3a2030', force: 0.42, flou: 30,
      feux: [{ x: 260, y: 660, r: 360, k: 0.9, c: '255,230,150', a: 0.24 }, { x: 1690, y: 380, r: 600, k: 0.8 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }],
      formes: [c => P.poly(c, RAY, '#fff')] });
    P.rayon(x, RAY, '255,240,180', 0.2, 30);
    S.fiche(x);
    S.enseigne(x, r, 'parchemin');
    S.cartel(x, r);
    P.vignette(x, 0.45, 960, 560, 720, 1350, '40,20,20');
  });
  const rai = S.piece('rai', -40, 200, 640, 880, (x, r) => { x.filter = 'blur(30px)'; P.poly(x, RAY, 'rgba(255,240,180,0.18)'); x.filter = 'none'; }, { brut: 1 });
  S.calque({ frames: [rai], alphaMin: 0.3, alphaT: 6 });
  const dust = k => S.piece('poussiere_' + k, 60, 300, 460, 700, (x, r) => { x.save(); x.beginPath(); RAY.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.closePath(); x.clip(); P.poussiere(x, K.rnd(33 + k), 60, 300, 520, 1000, 30, '255,244,200', { flou: 1 }); x.restore(); }, { brut: 1 });
  S.calque({ frames: [dust(0)], bob: -22, bobT: 12, bx: 10, alphaMin: 0.3, alphaT: 6 }); S.calque({ frames: [dust(1)], bob: 18, bobT: 15, bx: -10, alphaMin: 0.25, alphaT: 8, phase: 4 });
  const rays = S.piece('rayons', 60, 440, 400, 400, (x, r) => {
    x.save(); for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6, b = a + Math.PI / 14;
      const g = x.createRadialGradient(260, 640, 30, 260, 640, 195); g.addColorStop(0, 'rgba(255,226,140,0.85)'); g.addColorStop(1, 'rgba(255,226,140,0)');
      x.fillStyle = g; x.beginPath(); x.moveTo(260, 640); x.lineTo(260 + Math.cos(a) * 200, 640 + Math.sin(a) * 200); x.lineTo(260 + Math.cos(b) * 200, 640 + Math.sin(b) * 200); x.closePath(); x.fill(); }
    x.restore(); });
  S.calque({ frames: [rays], rot: 10, rotT: 12, alphaMin: 0.4, alphaT: 4 });
  // l'insigne : une couronne trop belle
  const crown = S.piece('insigne', 150, 580, 220, 180, (x, r) => {
    P.forme(x, r, [[180, 740], [180, 650], [215, 690], [235, 610], [260, 680], [285, 610], [305, 690], [340, 650], [340, 740]], '#fbe08a', '#c9962f', 5);
    [[235, 610, C.RED], [285, 610, C.BLUE], [260, 700, C.GREEN]].forEach(q => K.blob(x, r, q[0], q[1], 10, 10, q[2], 3));
    K.line(x, r, [[184, 720], [336, 720]], 2, C.INK, 0.3);
  });
  S.calque({ frames: [crown], bob: 4, bobT: 3 });
  const tw = k => S.piece('eclat_' + k, 140, 560, 240, 200, (x, r) => { [[[196, 640], [320, 610]], [[240, 580], [330, 700]], [[180, 690], [290, 580]]][k].forEach(q => { K.line(x, r, [[q[0] - 10, q[1]], [q[0] + 10, q[1]]], 3, '#ffffff', 0.1); K.line(x, r, [[q[0], q[1] - 10], [q[0], q[1] + 10]], 3, '#ffffff', 0.1); }); });
  S.calque({ frames: [tw(0), '', tw(1), '', tw(2), ''], durees: [0.3, 0.6, 0.3, 0.8, 0.3, 0.5] });
  S.bruit('verre', 8, 0.08, 0.2);
};
