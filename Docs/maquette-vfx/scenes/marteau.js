// Le Marteau : une clairière, une souche, et dessus un marteau de juge trop lourd pour une seule patte. De temps en temps, il saute tout seul.
window.SCENES = window.SCENES || {};
window.SCENES.marteau = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  const RAYS = [[[1180, -40], [1320, -40], [760, 1100], [520, 1100]], [[1500, -40], [1580, -40], [1180, 1100], [1040, 1100]], [[700, -40], [820, -40], [330, 1100], [120, 1100]]];
  S.decor((x, r) => {
    // la forêt : une lumière verte et or au fond, trois rangs de troncs de plus en plus sombres, la clairière
    P.ciel(x, 0, 720, [[0, '#5f8a5a'], [0.5, '#bcd08a'], [1, '#f1e7a8']]);
    P.lueur(x, 1100, 360, 800, '255,246,180', 0.5);
    const troncs = (n, w0, w1, col, col2, y1, lw, seed) => { const rr = K.rnd(seed); for (let i = 0; i < n; i++) { const tx = (i + 0.2 + rr() * 0.6) * 1920 / n, w = w0 + rr() * (w1 - w0); P.forme(x, r, [[tx - w, -10], [tx + w, -10], [tx + w * 1.25, y1], [tx - w * 1.25, y1]], col, col2, lw, [tx - w, 0, tx + w, 0]); if (lw > 3) for (let k = 0; k < 5; k++) { const yy = 60 + rr() * (y1 - 120); K.line(x, r, [[tx - w * 0.5 + rr() * w, yy], [tx - w * 0.5 + rr() * w, yy + 30 + rr() * 40]], 2, C.INK, 1); } } };
    troncs(16, 9, 16, '#9ab27e', '#8aa272', 700, 0, 5); P.brume(x, 0, 720, '230,240,170', 0.25, 0.4);
    troncs(10, 16, 26, '#6a7a52', '#56684a', 706, 3, 9); P.brume(x, 300, 720, '220,236,160', 0, 0.3);
    P.collines(x, r, 700, 40, [0.5, 0.9, 0.4, 0.7, 0.3, 0.8, 0.5], '#4f7d48', '#3a6238', 4, 760);
    P.forme(x, r, [[-10, 712], [600, 696], [1300, 706], [1930, 692], [1930, 1090], [-10, 1090]], '#86a858', '#2f5234', 6);
    P.herbe(x, r, 0, 730, 1920, 1070, 190, '#1c3a22', 18);
    for (let i = 0; i < 30; i++) { const fx = r() * 1920, fy = 760 + r() * 300; if (fx > 440 && fx < 1620 && fy < 830) continue; K.line(x, r, [[fx, fy], [fx, fy - 12]], 2.5, '#f1e7cf', 0.3); P.forme(x, r, [[fx - 11, fy - 10], [fx, fy - 24], [fx + 11, fy - 10]], '#d8402c', '#a32a22', 2.5); }
    S.bande(x, r, 'herbe', { fill: '#efe3b0' });
    troncs(5, 34, 54, '#5b4636', '#2c2018', 730, 5, 23);
    // les feuillages sombres du haut
    for (let i = 0; i < 14; i++) P.nuage(x, r, i * 150 + r() * 60, -20 + r() * 50, 300, 90 + r() * 50, i % 2 ? '#2f5234' : '#24442c', 4, { n: 5 });
    // la souche
    P.ombre(x, 250, 962, 220, 30, 0.6);
    P.forme(x, r, [[120, 700], [380, 700], [404, 950], [96, 950]], '#a07850', '#4a3020', 6, [96, 0, 404, 0]);
    for (let i = 0; i < 6; i++) K.line(x, r, [[146 + i * 44, 734], [136 + i * 48, 940]], 2.2, C.INK, 1.5);
    P.forme(x, r, K.ellipsePts(250, 700, 130, 32, 28), '#f0d6a2', '#c9a26a', 5); K.blob(x, r, 250, 700, 92, 22, null, 2); K.blob(x, r, 250, 700, 56, 13, null, 1.8); K.blob(x, r, 250, 700, 22, 5, null, 1.6);
    [[96, 950, 44, 990], [404, 950, 458, 986], [250, 950, 250, 994]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[2], q[3]]], 9, C.INK, 0.4));
    [[108, 900, 16], [392, 880, 13]].forEach(q => { P.forme(x, r, K.ellipsePts(q[0], q[1], q[2], q[2] * 0.5, 12), '#e8842c', '#a8521c', 3); });
    S.text(x, 'UN SEUL COUP', 250, 860, 18, '#f1e7cf', { rot: -0.05, spacing: 2 });
    // la lumière : le sous-bois dans l'ombre verte, trois rais de soleil qui tombent entre les troncs
    P.lumiere(x, { ombre: '#154c2d', force: 0.24, flou: 30, haut: 0.25,
      feux: [{ x: 250, y: 700, r: 460, k: 0.9, c: '255,240,170', a: 0.16 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 1100, y: 420, r: 700, k: 0.6 }],
      formes: RAYS.map(q => c => P.poly(c, q, 'rgba(255,255,255,0.8)')) });
    RAYS.forEach(q => P.rayon(x, q, '255,246,180', 0.14, 30));
    S.fiche(x);
    S.enseigne(x, r, 'bois');
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '4,14,8');
  });
  // les rais de soleil respirent, le pollen passe dedans, une feuille tombe
  const rais = S.piece('rais', 0, 0, 1700, 1080, (x, r) => { x.filter = 'blur(30px)'; RAYS.forEach(q => P.poly(x, q, 'rgba(255,246,190,0.12)')); x.filter = 'none'; }, { brut: 1 });
  S.calque({ frames: [rais], alphaMin: 0.3, alphaT: 7 });
  const pol = k => S.piece('pollen_' + k, 0, 340, 1900, 660, (x, r) => P.poussiere(x, K.rnd(20 + k), 20, 360, 1880, 980, 40, '255,250,200', { flou: 1 }), { brut: 1 });
  S.calque({ frames: [pol(0)], bob: -20, bobT: 11, bx: 26, alphaMin: 0.3, alphaT: 6 }); S.calque({ frames: [pol(1)], bob: 16, bobT: 14, bx: -22, alphaMin: 0.25, alphaT: 8, phase: 3 });
  const feuille = S.piece('feuille', 1640, 340, 60, 40, (x, r) => { x.translate(1670, 360); x.rotate(0.5); P.forme(x, r, [[-18, 0], [0, -9], [18, 0], [0, 9]], '#e8842c', '#a8521c', 2.5); K.line(x, r, [[-18, 0], [18, 0]], 1.4, C.INK, 0.3); });
  S.calque({ frames: [feuille, ''], durees: [9, 2], bob: 300, bobT: 22, bx: 60, rot: 40, rotT: 2.6, alphaMin: 0.6, alphaT: 11 });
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
