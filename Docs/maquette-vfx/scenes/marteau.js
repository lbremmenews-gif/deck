// Le Marteau : une clairière, une souche, et dessus un marteau de juge trop lourd pour une seule patte. De temps en temps, il saute tout seul.
window.SCENES = window.SCENES || {};
window.SCENES.marteau = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    S.sky(x, 0, 700, '#cfd6c4', '#e9e1c8');
    // des troncs, au fond et sur les bords
    [[60, 40], [140, 26], [1700, 34], [1810, 48], [1500, 18], [380, 16]].forEach((t, i) => { K.shape(x, r, [[t[0] - t[1], -10], [t[0] + t[1], -10], [t[0] + t[1] + 8, 710], [t[0] - t[1] - 8, 710]], i < 4 ? '#5b4a3e' : '#8c7a66', 4); });
    // le sol de la clairière
    K.shape(x, r, [[-10, 690], [1930, 684], [1930, 1090], [-10, 1090]], '#a7b07d', 6);
    for (let i = 0; i < 90; i++) { const gx = r() * 1920, gy = 700 + r() * 370; K.line(x, r, [[gx, gy], [gx - 4 + r() * 8, gy - 12 - r() * 8]], 2, '#6f7a4f', 0.2); }
    S.bande(x, r, 'herbe');
    // la souche
    K.shape(x, r, [[120, 700], [380, 700], [404, 950], [96, 950]], '#8a6a48', 6);
    for (let i = 0; i < 5; i++) K.line(x, r, [[150 + i * 52, 730], [140 + i * 56, 940]], 2, '#5b4330', 0.6);
    K.blob(x, r, 250, 700, 130, 32, '#d7b98a', 5); K.blob(x, r, 250, 700, 80, 18, null, 2); K.blob(x, r, 250, 700, 34, 8, null, 1.6);
    [[96, 950, 50, 985], [404, 950, 452, 982], [250, 950, 250, 990]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[2], q[3]]], 7, C.INK, 0.4));
    S.text(x, 'UN SEUL COUP', 250, 860, 18, '#3a2b20', { rot: -0.05, spacing: 2 });
    S.vignette(x, 0.3, 960, 520, 500, 1250);
    S.enseigne(x, r, 'bois');
  });
  // le marteau : posé, ou soulevé d'un rien quand il cogne tout seul
  const gavel = (k, lift) => S.piece('marteau_' + k, 50, 470, 420, 270, (x, r) => {
    x.save(); x.translate(240, 660 - lift); x.rotate(-0.16 - lift * 0.006);
    K.shape(x, r, [[-180, -13], [50, -18], [50, 10], [-180, 14]], '#7a4a2a', 6);
    K.blob(x, r, -180, 0, 10, 15, '#7a4a2a', 5);
    K.shape(x, r, [[40, -64], [160, -64], [160, 56], [40, 56]], '#6b3d22', 7);
    K.shape(x, r, [[32, -72], [50, -72], [50, 64], [32, 64]], C.BRASS, 4); K.shape(x, r, [[150, -72], [168, -72], [168, 64], [150, 64]], C.BRASS, 4);
    K.line(x, r, [[70, -40], [130, -40]], 2, '#3a2416', 0.4);
    x.restore();
  });
  const dust = k => S.piece('poussiere_' + k, 70, 620, 360, 120, (x, r) => { [[-1, 1], [1, 1], [-0.6, 0.5], [0.7, 0.4], [0, 1.2]].forEach((q, i) => K.blob(x, r, 250 + q[0] * (100 + k * 50), 700 - q[1] * (12 + k * 18), 16 - k * 4, 10 - k * 3, '#efe6d2', 2.5)); });
  S.calque({ frames: [gavel(1, 22), gavel(0, 0)], durees: [0.14, 6.86], rot: 0.5, rotT: 0.35, px: 0.5, py: 0.8 });
  S.calque({ frames: [dust(0), dust(1), ''], durees: [0.12, 0.16, 6.72], sons: ['toc', '', ''], volume: 0.35, phase: 0.14, devant: true });
};
