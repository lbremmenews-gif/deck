// La Phalène (Page VIII du Livre, « Les Petites Annonces ») : une nuit de lune au bord d'un pré. À gauche, une lanterne pend à un poteau,
// et une phalène grande comme une armoire bat des ailes autour (trois images, elle dérive). À droite, pour comparer, une vraie armoire
// plantée dans l'herbe, les portes entrouvertes. De petites phalènes tournent aussi autour de la lanterne.
window.SCENES = window.SCENES || {};
window.SCENES.phalene = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  const LX = 318, LY = 640;   // la lanterne
  // la phalène : corps velu, antennes en plumes, quatre ailes à ocelles ; a = l'angle des ailes (0 : à plat, négatif : levées)
  const phalene = (x, r, cx, cy, s, a) => {
    const fore = [[0, -6], [60, -52], [140, -74], [178, -52], [162, -10], [92, 10], [10, 8]], hind = [[0, 6], [70, 18], [124, 52], [104, 98], [50, 92], [8, 40]];
    [1, -1].forEach(side => {
      // l'aile tourne autour de l'épaule (cx, cy) ; levée, elle se raccourcit un peu (on la voit de biais)
      const tr = pts => pts.map(p => { const px = p[0] * s * (1 - 0.25 * Math.abs(Math.sin(a))), py = p[1] * s; return [cx + side * (px * Math.cos(a) - py * Math.sin(a)), cy + px * Math.sin(a) + py * Math.cos(a)]; });
      const wing = (pts, c0, c1) => P.forme(x, r, tr(pts), c0, c1, 4, [cx, cy - 60 * s, cx, cy + 90 * s]);
      wing(hind, '#c9a27a', '#7a5a46');
      wing(fore, '#d9c3a0', '#8a6a50');
      // les bandes ondulées et les ocelles (des yeux qui ne voient rien)
      x.save(); x.globalAlpha = 0.45; K.line(x, r, tr([[40, -30], [80, -40], [120, -44], [160, -34]]), 2.4, '#5a4030', 2); K.line(x, r, tr([[30, 30], [70, 46], [100, 70]]), 2.4, '#5a4030', 2); x.restore();
      const eye = (p, rad, col) => { const q = tr([p])[0]; K.blob(x, r, q[0], q[1], rad * s, rad * s * (1 + Math.sin(a) * 0.3), col, 2.5); K.blob(x, r, q[0], q[1], rad * 0.55 * s, rad * 0.55 * s, C.INK, 0); K.blob(x, r, q[0] - rad * 0.15 * s, q[1] - rad * 0.2 * s, rad * 0.18 * s, rad * 0.18 * s, '#f6efd8', 0); };
      eye([112, -36], 19, C.YELLOW); eye([74, 56], 14, C.ORANGE);
    });
    // le corps velu, la tête, les gros yeux noirs, les antennes en plumes
    K.blob(x, r, cx, cy + 26 * s, 18 * s, 56 * s, '#9a8468', 4);
    for (let k = 0; k < 5; k++) K.line(x, r, [[cx - 14 * s, cy + (4 + k * 18) * s], [cx + 14 * s, cy + (6 + k * 18) * s]], 2, '#5a4030', 1);
    K.blob(x, r, cx, cy - 8 * s, 23 * s, 24 * s, '#b49a7a', 4);
    K.blob(x, r, cx, cy - 38 * s, 15 * s, 13 * s, '#8a7258', 3.5);
    [-1, 1].forEach(side => { K.blob(x, r, cx + side * 10 * s, cy - 40 * s, 7 * s, 8 * s, C.INK, 0); K.blob(x, r, cx + side * 8 * s, cy - 43 * s, 2.2 * s, 2.2 * s, '#ffffff', 0);
      const ant = [[cx + side * 6 * s, cy - 50 * s], [cx + side * 26 * s, cy - 84 * s], [cx + side * 46 * s, cy - 104 * s]]; K.line(x, r, ant, 2.4, C.INK, 0.5);
      for (let k = 1; k < 7; k++) { const t = k / 7, px = ant[0][0] + (ant[2][0] - ant[0][0]) * t, py = ant[0][1] + (ant[2][1] - ant[0][1]) * t; K.line(x, r, [[px, py], [px + side * 9 * s, py + 4 * s]], 1.6, C.INK, 0.3); K.line(x, r, [[px, py], [px - side * 3 * s, py - 8 * s]], 1.6, C.INK, 0.3); } });
  };
  S.decor((x, r) => {
    // le ciel de nuit, la lune pleine à droite, les étoiles
    P.ciel(x, 0, 640, [[0, '#24307c'], [0.6, '#4a5cb0'], [1, '#a08cc8']]);
    P.etoiles(x, r, 200, 0, 0, 1920, 600);
    P.lune(x, r, 1690, 170, 50, { croissant: 0, fill: '#f2ecd2' });
    // l'orée du bois au loin, puis le pré
    P.collines(x, r, 640, 60, [0.5, 0.9, 0.6, 1, 0.7, 0.4, 0.8, 0.6, 0.9], '#3f5a8c', '#304878', 5, 700);
    for (let i = 0; i < 22; i++) P.arbre(x, r, 30 + i * 90 + r() * 40, 640 - r() * 30, 120 + r() * 90, { sapin: i % 3 !== 1, fill: '#2c6470', fill2: '#24505f', bois: '#3a2c44', lw: 4 });
    P.forme(x, r, [[-10, 660], [700, 650], [1930, 664], [1930, 1090], [-10, 1090]], '#5c9a60', '#2c6a54', 6);
    P.herbe(x, r, 0, 700, 1920, 1060, 260, '#235646', 18);
    // l'armoire plantée dans l'herbe, à droite, les portes entrouvertes, un cintre vide
    P.ombre(x, 1740, 996, 130, 16, 0.5);
    P.forme(x, r, [[1652, 738], [1828, 738], [1828, 990], [1652, 990]], '#d08850', '#8a4c3c', 6);
    P.forme(x, r, [[1640, 724], [1840, 724], [1840, 744], [1640, 744]], '#9a6a44', '#5b3f2a', 5);
    P.forme(x, r, [[1740, 752], [1740, 976], [1690, 984], [1690, 760]], '#14121c', '#0a0810', 3);
    K.line(x, r, [[1700, 780], [1730, 772]], 3, '#c9c4b4', 0.3); K.line(x, r, [[1715, 776], [1715, 766]], 2, '#c9c4b4', 0.3);
    P.forme(x, r, [[1740, 752], [1822, 752], [1822, 976], [1740, 976]], '#9a6a44', '#5b3f2a', 4); K.blob(x, r, 1752, 864, 5, 5, C.BRASS, 2);
    // le poteau de la lanterne, son bras, et la lanterne pendue
    P.ombre(x, 190, 1000, 120, 14, 0.5);
    P.forme(x, r, [[128, 520], [154, 520], [160, 1000], [122, 1000]], '#c08450', '#744434', 6, [122, 0, 160, 0]);
    K.line(x, r, [[140, 548], [LX, 548]], 8, C.INK, 0.3); K.line(x, r, [[150, 600], [210, 550]], 5, C.INK, 0.3);
    K.line(x, r, [[LX, 548], [LX, LY - 66]], 3, C.INK, 0.2);
    K.shape(x, r, [[LX - 26, LY - 66], [LX + 26, LY - 66], [LX + 34, LY - 50], [LX - 34, LY - 50]], '#3a3a44', 4);
    K.shape(x, r, [[LX - 30, LY - 50], [LX + 30, LY - 50], [LX + 36, LY + 40], [LX - 36, LY + 40]], 'rgba(255,236,170,0.85)', 4);
    [[-30, -50, -36, 40], [30, -50, 36, 40]].forEach(l => K.line(x, r, [[LX + l[0], LY + l[1]], [LX + l[2], LY + l[3]]], 4, C.INK, 0.2));
    K.shape(x, r, [[LX - 40, LY + 40], [LX + 40, LY + 40], [LX + 34, LY + 58], [LX - 34, LY + 58]], '#3a3a44', 4);
    // trois petites phalènes collées à la vitre
    [[LX - 14, LY - 20], [LX + 16, LY + 6], [LX - 6, LY + 24]].forEach(q => { K.blob(x, r, q[0] - 5, q[1], 6, 4, '#7a6a58', 1.5); K.blob(x, r, q[0] + 5, q[1], 6, 4, '#7a6a58', 1.5); });
    S.bande(x, r, 'herbe', { fill: '#d4cfa6' });
    // la lumière : la nuit bleue, la lanterne chaude à gauche, la lune à droite
    P.lumiere(x, { ombre: '#1c2464', force: 0.24, haut: 0.2,
      feux: [{ x: LX, y: LY, r: 520, k: 0.95, c: '255,196,110', a: 0.4 }, { x: 1690, y: 170, r: 460, k: 0.7, c: '190,205,255', a: 0.15 }, { x: 1035, y: 760, r: 760, sy: 0.2, k: 1 }, { x: 1740, y: 860, r: 220, k: 0.5 }] });
    S.fiche(x);
    S.enseigne(x, r, 'bois');
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '20,24,80');
  });
  // la lanterne respire ; la poussière dorée tourne dans sa lumière
  S.halo(LX, LY, 200, { c: 'feu', min: 0.5, T: 1.6 });
  S.flamme(LX, LY + 30, 46, { k: 1 });
  S.partage('scene_poudre', LX - 220, LY - 240, 440, 440, { alphaMin: 0.3, alphaT: 4, rot: 10, rotT: 20 });
  // la grande phalène : trois battements, elle dérive autour de la lanterne
  const vol = (k, a) => S.piece('phalene_' + k, 20, 250, 480, 360, (x, r) => phalene(x, r, 258, 430, 1.05, a));
  S.calque({ frames: [vol(0, 0), vol(1, -0.42), vol(2, 0.3), vol(1, -0.42)], durees: [0.12, 0.1, 0.12, 0.1], sons: ['plume', '', '', ''], volume: 0.08, bob: 16, bobT: 2.8, bx: 26, rot: 5, rotT: 3.6, py: 0.5 });
  // deux petites phalènes qui tournent autour de la vitre
  const petite = k => S.piece('petite_' + k, LX - 90, LY - 120, 180, 160, (x, r) => { const px = LX + (k ? 60 : -64), py = LY - (k ? 40 : 80); K.blob(x, r, px - 7, py, 8, 5, '#c9b49a', 1.5); K.blob(x, r, px + 7, py, 8, 5, '#c9b49a', 1.5); K.blob(x, r, px, py, 2.5, 5, '#5a4030', 0); });
  S.calque({ frames: [petite(0)], bob: 12, bobT: 0.9, bx: 18 });
  S.calque({ frames: [petite(1)], bob: 9, bobT: 1.1, bx: 14, phase: 0.4 });
  S.bruit('feuilles', 7, 0.12, 3);
};
