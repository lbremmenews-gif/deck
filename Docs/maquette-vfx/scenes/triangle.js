// Le Triangle des Bermudes : une mer de verre, un canot, et un triangle tracé sur l'eau au feutre, avec sa légende. Trois bouées numérotées
// sont les trois réponses ; elles dansent sur l'eau. Une chaussette flotte et tourne au milieu du triangle.
window.SCENES = window.SCENES || {};
window.SCENES.triangle = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 420, '#cfe0e6', '#e8f0ee');
    K.shape(x, r, [[-10, 420], [1930, 420], [1930, 1090], [-10, 1090]], '#a9d4d8', 5);
    for (let i = 0; i < 18; i++) { const wx = r() * 860, wy = 460 + r() * 520; K.line(x, r, [[wx, wy], [wx + 40, wy - 4]], 2, '#e4f4f4', 0.5); }
    // le triangle tracé au feutre
    K.line(x, r, [[150, 500], [720, 500], [440, 860], [150, 500]], 4, C.INK, 0.3);
    S.text(x, 'ICI DISPARAISSENT', 440, 548, 15, C.INK, { spacing: 2 });
    S.text(x, 'BATEAUX · AVIONS · CHAUSSETTES', 440, 572, 12, C.INK, { spacing: 1 });
    // le canot
    K.shape(x, r, [[40, 400], [220, 400], [196, 440], [64, 440]], '#c84a3a', 5); K.line(x, r, [[120, 400], [124, 330]], 4, C.WOOD, 0.2);
    S.support(x, r, 'pierre', { fill: '#eef2f0' });
  });
  // la chaussette qui tourne au milieu du triangle
  const sock = S.piece('chaussette', 400, 620, 90, 90, (x, r) => { K.shape(x, r, [[430, 630], [452, 630], [454, 680], [474, 690], [470, 702], [432, 696]], '#e0a0b0', 3); K.line(x, r, [[430, 642], [452, 642]], 3, C.CREAM, 0.3); });
  S.calque({ frames: [sock], rot: 40, rotT: 6, px: 0.5, py: 0.6 });
  // les trois bouées numérotées
  const buoy = (k, cx, cy) => S.piece('bouee_' + k, cx - 70, cy - 110, 140, 160, (x, r) => {
    K.blob(x, r, cx, cy, 56, 20, C.RED, 5); K.shape(x, r, [[cx - 40, cy], [cx - 22, cy - 90], [cx + 22, cy - 90], [cx + 40, cy]], '#f4f1ea', 5);
    for (let s = 0; s < 2; s++) K.line(x, r, [[cx - 36 + s * 8, cy - 30 - s * 30], [cx + 36 - s * 8, cy - 30 - s * 30]], 8, C.RED, 0.2);
    S.text(x, String(k + 1), cx, cy - 78, 20, C.INK);
  });
  [[150, 830], [440, 760], [720, 830]].forEach((q, k) => S.objet({ option: k, piece: buoy(k, q[0], q[1]), tag: [q[0], 950, 270, 100], bob: -6, bobT: 2.4 + k * 0.4, phase: k, son: 'splash' }));
  S.bruit('vent', 7, 0.2, 2);
};
