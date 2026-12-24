// Le Gala des Reptiliens : un salon doré, des invités en smoking et lunettes noires qui clignent à l'horizontale. À gauche, l'hôte, un lézard
// très élégant, tend un thermomètre géant. Mise en page « heros » : on désigne qui passe au thermomètre. Le lustre se balance, les verres tintent,
// et la paupière de l'hôte se ferme de côté.
window.SCENES = window.SCENES || {};
window.SCENES.reptiliens = S => {
  const { C, K, P } = S;
  const LIZ = '#6f9a4a', LIZ2 = '#4d7a35';
  S.layout('heros');
  S.sansFiche();
  S.decor((x, r) => {
    // le salon doré : des tentures rouges entre des pilastres d'or, des miroirs, un parquet ciré qui renvoie les lustres
    P.ciel(x, 0, 700, [[0, '#8a2430'], [1, '#c04038']]);
    for (let i = 0; i < 8; i++) { const x0 = i * 260 - 40; P.rideau(x, r, x0 + 30, x0 + 230, -10, 700, { c0: '#e04a44', c1: '#8a2038', plis: 6 }); P.forme(x, r, [[x0 - 14, -10], [x0 + 30, -10], [x0 + 30, 700], [x0 - 14, 700]], '#e9c060', '#8a5a1a', 4, [x0 - 14, 0, x0 + 30, 0]); P.forme(x, r, [[x0 - 24, 640], [x0 + 40, 640], [x0 + 40, 700], [x0 - 24, 700]], '#d9a531', '#7a4a12', 4); }
    // deux grands miroirs ovales : on y voit des invités de dos. Leurs yeux, eux, sont tournés vers vous.
    [[640, 470], [1700, 470]].forEach(q => { P.forme(x, r, K.ellipsePts(q[0], q[1], 92, 150, 30), '#e9c060', '#8a5a1a', 5); P.forme(x, r, K.ellipsePts(q[0], q[1], 76, 134, 30), '#5a6a70', '#1c2a30', 3); [[-30, 60], [28, 70]].forEach(g => { K.blob(x, r, q[0] + g[0], q[1] + g[1] - 30, 20, 24, '#3a5a2a', 0); K.shape(x, r, [[q[0] + g[0] - 30, q[1] + 134], [q[0] + g[0] - 26, q[1] + g[1]], [q[0] + g[0] + 26, q[1] + g[1]], [q[0] + g[0] + 30, q[1] + 134]], '#101014', 0); [-8, 8].forEach(d => K.blob(x, r, q[0] + g[0] + d, q[1] + g[1] - 32, 4, 4, '#e9d64a', 0)); }); });
    P.forme(x, r, [[-10, 690], [1930, 690], [1930, 1090], [-10, 1090]], '#c0703f', '#743434', 6);
    for (let i = 0; i < 14; i++) K.line(x, r, [[i * 150, 700], [i * 190 - 300, 1090]], 1.6, '#3a1e16', 0.4);
    x.save(); x.globalCompositeOperation = 'screen'; [[400, 0.5], [1100, 0.4], [1690, 0.6]].forEach(q => { const g = x.createLinearGradient(0, 700, 0, 1000); g.addColorStop(0, 'rgba(255,214,130,' + q[1] * 0.5 + ')'); g.addColorStop(1, 'rgba(255,214,130,0)'); x.fillStyle = g; x.fillRect(q[0] - 90, 700, 180, 300); }); x.restore();
    S.bande(x, r, 'tapis', { fill: '#a8323a', inner: '#f6e4b6' });
    // l'hôte : un lézard en smoking, nœud papillon
    P.ombre(x, 250, 1004, 150, 18, 0.6);
    P.forme(x, r, [[150, 1000], [170, 640], [330, 640], [350, 1000]], '#2a2a36', '#0a0a10', 6);
    K.shape(x, r, [[220, 640], [250, 760], [280, 640]], '#f4f1ea', 3);
    K.shape(x, r, [[230, 650], [250, 664], [270, 650], [270, 676], [250, 662], [230, 676]], C.RED, 2);
    P.forme(x, r, K.ellipsePts(250, 560, 74, 84, 30), '#86b45a', '#4d7a35', 6); K.shape(x, r, [[240, 470], [250, 430], [262, 470]], LIZ2, 3);
    for (let i = 0; i < 12; i++) { x.save(); x.globalAlpha = 0.35; K.blob(x, r, 200 + r() * 100, 500 + r() * 30, 5, 4, LIZ2, 0); x.restore(); }
    K.blob(x, r, 216, 548, 18, 18, '#e9d64a', 3); K.blob(x, r, 284, 548, 18, 18, '#e9d64a', 3);
    K.line(x, r, [[216, 534], [216, 562]], 4, C.INK, 0.2); K.line(x, r, [[284, 534], [284, 562]], 4, C.INK, 0.2);
    K.line(x, r, [[214, 610], [286, 610]], 3, C.INK, 0.3);
    // son bras tend le thermomètre
    K.line(x, r, [[320, 720], [410, 620]], 20, C.NIGHT, 0.2);
    S.box(x, r, 392, 380, 424, 640, '#f4f1ea', 4); K.blob(x, r, 408, 646, 22, 22, C.RED, 4); S.box(x, r, 402, 470, 414, 640, C.RED, 0);
    for (let k = 0; k < 8; k++) K.line(x, r, [[396, 400 + k * 28], [406, 400 + k * 28]], 2, C.INK, 0.3);
    // la lumière : des lustres trop chauds pour la saison
    P.lumiere(x, { ombre: '#5c1430', force: 0.2, feux: [{ x: 1690, y: 200, r: 560, k: 1, c: '255,200,110', a: 0.35 }, { x: 290, y: 540, r: 460, k: 1, c: '255,214,140', a: 0.16 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 640, y: 470, r: 260, k: 0.5 }] });
    S.fiche(x);
    S.enseigne(x, r, 'bois', { wood: '#a8792a', fill: '#f1e3bf' });
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '70,14,30');
  });
  S.halo(1690, 200, 300, { c: 'or', min: 0.7, T: 3.4 });
  S.partage('scene_poudre', 60, 300, 520, 560, { bob: 24, bobT: 14, alphaMin: 0.2, alphaT: 6 });
  // la paupière de l'hôte : elle se ferme de côté
  const lid = k => S.piece('paupiere_' + k, 190, 526, 120, 46, (x, r) => [216, 284].forEach(cx => K.shape(x, r, [[cx - 19, 532], [cx - 19 + k * 38, 532], [cx - 19 + k * 38, 564], [cx - 19, 564]], LIZ, 2)));
  S.calque({ frames: ['', lid(0.5), lid(1), lid(0.5)], durees: [3.2, 0.08, 0.16, 0.08], sons: ['', 'paupiere', '', ''], volume: 0.3 });
  // le lustre : il se balance
  const lustre = S.piece('lustre', 1560, -10, 260, 300, (x, r) => {
    K.line(x, r, [[1690, -10], [1690, 150]], 3, C.INK, 0.2); K.blob(x, r, 1690, 190, 110, 40, '#d9a531', 5);
    for (let k = 0; k < 6; k++) { const px = 1600 + k * 36; K.line(x, r, [[px, 200], [px, 240]], 2, '#f1e3bf', 0.3); K.blob(x, r, px, 246, 7, 9, '#fff4c0', 2); }
  });
  S.calque({ frames: [lustre], rot: 2.5, rotT: 5, px: 0.5, py: 0.0 });
  S.bruit('verre', 4.5, 0.2, 1);
};
