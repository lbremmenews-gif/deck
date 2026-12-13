// Le Trou du Pôle (l'entrée nord de la Terre creuse) : un trou parfaitement rond dans la banquise, une rambarde, un panneau de l'office du
// tourisme, et une corde sur un seul piquet. Mise en page « heros » : on désigne qui tient la corde. La corde se balance au-dessus du vide,
// le vent souffle, quelque chose ronfle tout au fond.
window.SCENES = window.SCENES || {};
window.SCENES.pole = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    S.sky(x, 0, 660, '#dfe8ec', '#f2f0e8');
    K.shape(x, r, [[-10, 640], [500, 610], [1200, 640], [1930, 620], [1930, 1090], [-10, 1090]], '#f6f7f4', 6);
    S.bande(x, r, 'herbe', { fill: '#e6eef0' });
    // le trou, parfaitement rond, et sa rambarde
    K.blob(x, r, 250, 900, 190, 64, '#9fc6d6', 6); K.blob(x, r, 250, 912, 160, 50, '#1d1a23', 0);
    S.glow(x, 250, 930, 120, 0.35, '255,170,60');
    [80, 160, 340, 420].forEach(px => K.line(x, r, [[px, 900 - Math.abs(250 - px) * 0.1], [px, 820 - Math.abs(250 - px) * 0.1]], 5, C.INK, 0.2));
    K.line(x, r, [[70, 830], [430, 826]], 5, C.RED, 0.2);
    // le panneau de l'office du tourisme
    K.line(x, r, [[120, 560], [120, 820]], 7, C.WOOD2, 0.2);
    S.box(x, r, 40, 380, 460, 560, '#2e6b5a', 5); S.box(x, r, 52, 392, 448, 548, null, 2);
    S.text(x, 'ENTRÉE NORD', 250, 420, 24, C.CREAM, { spacing: 3 });
    S.text(x, 'DE LA TERRE CREUSE', 250, 454, 20, C.CREAM, { spacing: 2 });
    S.text(x, 'Visites guidées : annulées', 250, 506, 17, '#cfe6d8', { italic: 1 });
    // le piquet
    K.line(x, r, [[440, 760], [446, 880]], 10, C.WOOD, 0.2);
    S.enseigne(x, r, 'parchemin');
  });
  // la corde : elle part du piquet et pend dans le trou ; elle se balance
  const rope = S.piece('corde', 230, 740, 230, 240, (x, r) => { K.line(x, r, [[442, 766], [360, 800], [280, 860], [262, 970]], 5, '#c9a75c', 0.25); });
  S.calque({ frames: [rope], rot: 4, rotT: 2.6, px: 0.92, py: 0.1 });
  S.bruit('vent', 6, 0.3, 0.4);
  S.bruit('ronflement', 9, 0.2, 4);
};
