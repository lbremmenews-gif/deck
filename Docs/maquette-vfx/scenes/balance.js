// La Balance : la salle du jugement, bleue et haute. Une fresque de soleil derrière la balance, un rayon qui tombe d'un oculus, deux cierges.
// Les deux plateaux sont les réponses ; le fléau penche d'un côté puis de l'autre, l'œil du pivot cligne, la poussière monte dans le rayon.
window.SCENES = window.SCENES || {};
window.SCENES.balance = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const RAY = [[640, -20], [860, -20], [640, 900], [170, 900]];
  const CIERGES = [[286, 948, 70], [318, 962, 44], [806, 900, 84], [838, 914, 52], [778, 918, 40]];
  S.decor((x, r) => {
    // le mur du fond, bleu de nuit, et sa fresque passée : un soleil à œil, comme au dos du Livre
    P.mur(x, r, 0, 0, 1920, 832, { c0: '#3c5894', c1: '#243563', clair: '#8fa6d8', sombre: '#0c1230', dens: 0.34, traits: 0.5, bh: 84, bw: 190 });
    x.save(); x.globalAlpha = 0.5;
    K.rays(x, r, 440, 540, 250, 330, 400, 24, '#6f8bc6', '#c9a24a', 2.5);
    K.ring(x, r, 440, 540, 250, 250, 226, 226, '#c9a24a', 2.5); K.ring(x, r, 440, 540, 206, 206, 198, 198, '#6f8bc6', 2);
    x.restore();
    x.save(); x.globalAlpha = 0.3; for (let k = 0; k < 12; k++) { const a = k * Math.PI / 6 + 0.26; P.oeil(x, r, 440 + Math.cos(a) * 300, 540 + Math.sin(a) * 300, 17, '#c9a24a', 1, { lw: 2, blanc: '#8fa6d8' }); } x.restore();
    // une frise dorée en haut du mur, des pilastres sur les côtés
    P.forme(x, r, [[-10, 0], [1930, 0], [1930, 40], [-10, 40]], '#1c2748', '#141c38', 5);
    for (let i = 0; i < 40; i++) K.shape(x, r, [[i * 50 + 10, 44], [i * 50 + 35, 62], [i * 50 + 60, 44]], i % 2 ? '#c9a24a' : '#a33a2c', 3);
    P.colonne(x, r, 6, 70, 800, 92, { c0: '#8fa0c4', c1: '#232a4c', cap: '#c9a24a', cap2: '#8a6a26' });
    P.colonne(x, r, 872, 70, 800, 70, { c0: '#8fa0c4', c1: '#232a4c', cap: '#c9a24a', cap2: '#8a6a26' });
    P.colonne(x, r, 1846, 70, 800, 96, { c0: '#8fa0c4', c1: '#232a4c', cap: '#c9a24a', cap2: '#8a6a26' });
    // le dallage en damier, qui fuit vers la balance
    P.dallage(x, r, 832, 1080, 440, { c0: '#e6d9b6', c1: '#27223a', n: 16, rows: 5, vy: 600, large: 3400, air: '20,24,60', airA: 0.5 });
    // l'ombre de la balance sur le mur (elle vient du rayon, en haut à droite) et sur le sol
    P.portee(x, c => { c.fillRect(404, 330, 72, 520); c.fillRect(170, 290, 540, 22); c.fillRect(70, 512, 220, 40); c.fillRect(590, 512, 220, 40); }, -46, 34, 16, 0.38, '#080a22');
    P.ombre(x, 430, 905, 330, 46, 0.6, '6,8,30');
    // le pied : un fût de fer sombre cerclé d'or, sur trois marches rouges
    P.forme(x, r, [[424, 330], [456, 330], [468, 852], [412, 852]], '#4a465a', '#17141f', 5, [412, 0, 468, 0]);
    x.save(); x.globalAlpha = 0.6; K.line(x, r, [[448, 350], [456, 840]], 3, '#8d88a8', 1); x.restore();
    [392, 470, 560, 650, 740, 820].forEach(y => { const d = (y - 330) * 0.023; P.forme(x, r, [[412 - d, y], [468 + d, y], [470 + d, y + 16], [410 - d, y + 16]], '#f0c552', '#a87a22', 3.5); });
    P.forme(x, r, [[396, 322], [484, 322], [470, 352], [410, 352]], '#f0c552', '#a87a22', 4);
    P.forme(x, r, [[352, 850], [528, 850], [544, 876], [336, 876]], '#d04a32', '#8f2a22', 5);
    P.forme(x, r, [[316, 876], [564, 876], [588, 908], [292, 908]], '#c2412b', '#7c2420', 6);
    K.line(x, r, [[330, 890], [552, 890]], 2, C.INK, 1);
    // la coupe aux cailloux, l'écriteau
    P.ombre(x, 660, 962, 90, 16, 0.5);
    P.forme(x, r, [[604, 918], [716, 918], [694, 958], [626, 958]], '#f0c552', '#a87a22', 5);
    [[628, 912, 15, 10], [656, 906, 17, 11], [686, 911, 15, 10], [642, 898, 13, 9], [672, 896, 14, 9]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[3], '#f3ecd8', 3));
    [[742, 962, 12, 8], [588, 968, 10, 7]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[3], '#f3ecd8', 3));
    P.ombre(x, 160, 972, 110, 14, 0.5);
    K.line(x, r, [[150, 880], [150, 968]], 6, C.INK, 0.5);
    P.forme(x, r, [[40, 800], [262, 794], [266, 880], [38, 886]], '#f5ecd6', '#dccba4', 5);
    S.text(x, 'POSEZ UN CAILLOU.', 152, 826, 17, C.INK, { max: 200 }); S.text(x, 'UN SEUL.', 152, 856, 18, C.RED, { spacing: 3 });
    // des cierges posés au sol, de part et d'autre des marches
    CIERGES.forEach(q => { P.ombre(x, q[0], q[1] + 4, 30, 7, 0.5); P.bougie(x, r, q[0], q[1], q[2], 22, '#f3ecd8'); });
    // la lumière : la nuit bleue de la salle, trouée par le rayon et par les deux flammes
    P.lumiere(x, { ombre: '#0a0c34', force: 0.62, haut: 0.3, flou: 26,
      feux: [{ x: 300, y: 880, r: 230, k: 0.8, c: '255,180,90', a: 0.25 }, { x: 812, y: 820, r: 260, k: 0.85, c: '255,180,90', a: 0.28 }, { x: 420, y: 900, r: 420, sy: 0.3, k: 0.7 }, { x: 440, y: 420, r: 380, k: 0.5 }],
      formes: [c => P.poly(c, RAY, '#fff')] });
    P.rayon(x, RAY, '255,232,170', 0.2, 30);
    P.lueur(x, 410, 915, 300, '255,226,160', 0.12, 0.24);
    // le rideau rouge du premier plan, à droite ; la fiche des PV ; le support du texte
    P.rideau(x, r, 1930, 1700, -20, 1100, { c0: '#8e2f27', c1: '#3f1220', plis: 4, drape: 0.5, embrasse: 0 });
    S.fiche(x);
    S.support(x, r, 'pierre');
    P.vignette(x, 0.5, 700, 560, 620, 1300, '6,6,28');
  });
  // le rayon qui respire, la poussière qui y monte
  const ray = S.piece('rayon', 150, 0, 730, 900, (x, r) => { x.filter = 'blur(26px)'; P.poly(x, RAY, 'rgba(255,236,180,0.2)'); x.filter = 'none'; }, { brut: 1 });
  S.calque({ frames: [ray], alphaMin: 0.25, alphaT: 7 });
  const dust = k => S.piece('poussiere_' + k, 200, 300, 620, 600, (x, r) => { x.save(); x.beginPath(); x.moveTo(690, 300); x.lineTo(820, 300); x.lineTo(640, 900); x.lineTo(210, 900); x.closePath(); x.clip(); P.poussiere(x, K.rnd(40 + k), 200, 300, 820, 900, 34, '255,240,200', { flou: 1 }); x.restore(); }, { brut: 1 });
  S.calque({ frames: [dust(0)], bob: -26, bobT: 11, bx: 12, alphaMin: 0.35, alphaT: 5.5 });
  S.calque({ frames: [dust(1)], bob: 20, bobT: 14, bx: -16, alphaMin: 0.3, alphaT: 7.5, phase: 3 });
  // les flammes des cierges et leurs deux halos
  S.halo(300, 880, 150, { min: 0.5, T: 0.9 }); S.halo(812, 820, 160, { min: 0.5, T: 1.13, phase: 0.4 });
  CIERGES.forEach((q, i) => S.flamme(q[0], q[1] - q[2] - 2, 52, { k: i, phase: i * 0.31 }));
  // le fléau : il penche doucement, d'un côté puis de l'autre (6 s), l'œil du pivot cligne
  const beam = S.piece('fleau', 160, 270, 560, 60, (x, r) => {
    K.line(x, r, [[180, 300], [700, 300]], 20, C.INK, 0); K.line(x, r, [[180, 300], [700, 300]], 11, '#e9b93f', 0); K.line(x, r, [[186, 297], [694, 297]], 3, '#fbe6a0', 0);
    [180, 700].forEach(bx => { K.blob(x, r, bx, 300, 13, 13, '#e9b93f', 4); K.blob(x, r, bx - 3, 297, 4, 4, '#fbe6a0', 0); });
    [270, 350, 530, 610].forEach(bx => K.line(x, r, [[bx, 292], [bx, 308]], 2.5, C.INK, 0));
  });
  S.calque({ frames: [beam], rot: 2, rotT: 6 });
  const eye = k => S.piece('oeil_' + k, 386, 246, 108, 108, (x, r) => {
    K.rays(x, r, 440, 300, 40, 46, 52, 14, '#e9b93f', C.RED, 2.5);
    K.blob(x, r, 440, 300, 38, 38, '#e9b93f', 5); K.blob(x, r, 440, 300, 30, 30, C.CREAM, 3);
    P.oeil(x, r, 440, 300, 24, C.RED, [1, 0.5, 0.05][k], { fente: 1 });
  });
  S.calque({ frames: [eye(0), eye(1), eye(2), eye(1), eye(0)], durees: [3.4, 0.07, 0.1, 0.07, 0.4] });
  // les plateaux : chacun avec ses trois chaînes jusqu'au bout du fléau (ils montent et descendent avec lui)
  const pan = (name, cx, c0, c1) => S.piece(name, cx - 124, 286, 248, 296, (x, r) => {
    [-1, 0, 1].forEach(k => K.line(x, r, [[cx, 304], [cx + k * 96, 522]], 3, C.INK, 0.3));
    K.blob(x, r, cx, 304, 9, 9, '#e9b93f', 3);
    P.forme(x, r, [[cx - 114, 518], [cx + 114, 518], [cx + 78, 562], [cx - 78, 562]], c0, c1, 6);
    P.forme(x, r, [[cx - 118, 510], [cx + 118, 510], [cx + 114, 526], [cx - 114, 526]], '#f0c552', '#a87a22', 4);
    x.save(); x.globalAlpha = 0.5; K.line(x, r, [[cx - 60, 540], [cx - 20, 540]], 3, '#fff3d0', 0.5); x.restore();
  });
  S.objet({ option: 0, piece: pan('gauche', 180, '#d04a32', '#7c2420'), tag: [190, 660, 330, 122], bob: -9, bobT: 6, son: 'chaine' });
  S.objet({ option: 1, piece: pan('droite', 700, '#3a62ad', '#1c3060'), tag: [700, 660, 330, 122], bob: 9, bobT: 6, son: 'chaine' });
  S.bruit('chaine', 6, 0.22, 1.2);
};
