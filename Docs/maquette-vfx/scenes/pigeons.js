// Les Pigeons (« les oiseaux ne sont pas réels ») : des pigeons alignés sur un fil électrique, qui rechargent ; leurs yeux sont des voyants
// rouges et l'un d'eux fait « bip ». Les réponses : un sac de graines (nourrir un pigeon) et la prise, au pied du poteau (le débrancher).
window.SCENES = window.SCENES || {};
window.SCENES.pigeons = S => {
  const { C, K, P } = S;
  S.layout('objets');
  const birds = [[120, 452], [230, 458], [340, 462], [450, 462], [560, 458], [670, 452]];
  S.sansFiche();
  S.decor((x, r) => {
    // la sortie de la ville, le soir : les toits à contre-jour, des fenêtres allumées, le poteau et sa lampe
    P.ciel(x, 0, 770, [[0, '#4c48a0'], [0.5, '#d8708c'], [0.85, '#fbb46c'], [1, '#fbe49c']]);
    P.lueur(x, 300, 740, 620, '255,214,140', 0.5);
    // (le petit nuage de gauche est retiré : la feuille des PV lui coupait le haut, et les pigeons sont juste dessous)
    [[1500, 220, 460, 80], [900, 150, 320, 50]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#e6a08a', 3, { ventre: '90,60,120', ventreA: 0.6 }));
    // les toits
    { const pts = [[-10, 770]]; let px = -10; const rr = K.rnd(8); while (px < 1930) { const w = 50 + rr() * 90, h = 40 + rr() * 110; pts.push([px, 770 - h], [px + w, 770 - h]); if (rr() < 0.3) pts.push([px + w, 770 - h - 30], [px + w + 10, 770 - h - 30]); px += w; } pts.push([1930, 770]); P.forme(x, r, pts, '#4a3a5a', '#2a2238', 3); for (let i = 0; i < 46; i++) { const wx = rr() * 1900, wy = 690 + rr() * 60; x.fillStyle = rr() < 0.6 ? '#f6d06a' : '#2a2238'; x.fillRect(wx, wy, 7, 9); } }
    [[130, 660], [520, 650], [690, 640]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[0], q[1] - 50]], 2, '#2a2238', 0.2); K.line(x, r, [[q[0] - 12, q[1] - 40], [q[0] + 12, q[1] - 40]], 2, '#2a2238', 0.2); K.line(x, r, [[q[0] - 8, q[1] - 30], [q[0] + 8, q[1] - 30]], 2, '#2a2238', 0.2); });
    P.brume(x, 640, 780, '250,200,150', 0, 0.35);
    // la rue : du bitume, une flaque qui renvoie le ciel
    P.forme(x, r, [[-10, 760], [1930, 760], [1930, 1090], [-10, 1090]], '#a08ab0', '#54407c', 7);
    for (let i = 0; i < 8; i++) K.shape(x, r, [[i * 260 + 40, 900], [i * 260 + 160, 900], [i * 260 + 150, 914], [i * 260 + 30, 914]], '#e6dcc0', 0);
    x.save(); x.globalAlpha = 0.7; P.forme(x, r, K.ellipsePts(470, 1010, 190, 26, 24), '#f6c58a', '#7a6a9a', 2.5); x.restore();
    // le poteau, son transformateur, sa lampe, ses fils
    P.ombre(x, 800, 904, 90, 12, 0.5);
    P.forme(x, r, [[770, 320], [800, 320], [800, 900], [770, 900]], '#7a5a3a', '#3a2618', 5, [770, 0, 800, 0]); K.line(x, r, [[730, 340], [840, 340]], 8, C.WOOD2, 0.2);
    P.forme(x, r, [[800, 400], [850, 400], [850, 470], [800, 470]], '#8a9098', '#4a4e58', 4); K.line(x, r, [[812, 414], [838, 414]], 2, C.INK, 0.2);
    K.line(x, r, [[770, 372], [716, 372], [716, 392]], 4, C.INK, 0.2); P.forme(x, r, [[696, 392], [736, 392], [728, 412], [704, 412]], '#3a3a44', '#17171c', 3); K.blob(x, r, 716, 416, 10, 7, '#fff2c0', 2);
    K.line(x, r, [[-10, 440], [300, 470], [770, 344]], 3, C.INK, 0.2); K.line(x, r, [[-10, 400], [400, 430], [770, 340]], 2, C.INK, 0.2);
    // l'écriteau
    P.ombre(x, 390, 700, 270, 12, 0.35);
    P.forme(x, r, [[120, 560], [640, 560], [640, 690], [120, 690]], '#fbf2d8', '#dccba0', 5);
    S.text(x, 'LES OISEAUX NE SONT PAS RÉELS.', 380, 600, 21, C.RED, { spacing: 1, max: 500 });
    S.text(x, 'NE PAS NOURRIR LES CAMÉRAS.', 380, 648, 18, C.INK, { spacing: 1, max: 500 });
    // les pigeons sur le fil
    birds.forEach((b, i) => {
      P.forme(x, r, K.ellipsePts(b[0], b[1] - 26, 34, 26, 18), '#b8c4e0', '#6c78a8', 5); K.blob(x, r, b[0] + 26, b[1] - 50, 15, 14, '#8f97a0', 4);
      x.save(); x.globalAlpha = 0.5; K.line(x, r, [[b[0] - 22, b[1] - 30], [b[0] + 6, b[1] - 20]], 3, '#3a4050', 1); x.restore();
      K.shape(x, r, [[b[0] + 40, b[1] - 50], [b[0] + 52, b[1] - 46], [b[0] + 40, b[1] - 42]], C.ORANGE, 2);
      K.line(x, r, [[b[0] - 6, b[1] - 2], [b[0] - 6, b[1] + 6]], 2, C.ORANGE, 0.2);
      if (i === 2) { K.line(x, r, [[b[0], b[1] - 52], [b[0] - 4, b[1] - 90]], 2, C.INK, 0.2); K.blob(x, r, b[0] - 4, b[1] - 92, 4, 4, C.INK, 0); }
    });
    // à droite, le château d'eau et sa caméra, qui tourne la tête comme les autres
    [[1620, 1650], [1836, 1806], [1728, 1728]].forEach(q => { K.line(x, r, [[q[0], 780], [q[1], 460]], 17, C.INK, 0.4); K.line(x, r, [[q[0], 776], [q[1], 460]], 9, '#8a6cb0', 0.4); }); [560, 670].forEach(y => K.line(x, r, [[1632, y], [1822, y]], 9, C.INK, 0.4)); K.line(x, r, [[1640, 660], [1818, 566]], 6, C.INK, 0.4); K.line(x, r, [[1816, 660], [1640, 566]], 6, C.INK, 0.4);
    P.forme(x, r, [[1604, 460], [1604, 316], [1852, 316], [1852, 460]], '#e8633f', '#9a3848', 7); P.forme(x, r, [[1584, 320], [1728, 226], [1872, 320]], '#5a4a9c', '#3a2c70', 7); P.forme(x, r, [[1590, 454], [1866, 454], [1866, 476], [1590, 476]], '#5a4a9c', '#3a2c70', 5); [1664, 1728, 1792].forEach(q => K.line(x, r, [[q, 322], [q, 452]], 4, C.INK, 0.4));
    K.line(x, r, [[1728, 230], [1728, 184]], 8, C.INK, 0.3); P.forme(x, r, [[1676, 152], [1758, 144], [1764, 186], [1682, 194]], '#e4e0ec', '#a098b8', 6); K.blob(x, r, 1674, 174, 15, 19, C.INK, 4); K.blob(x, r, 1670, 172, 7, 9, C.RED, 0);
    // la lumière : le soir, et la lampe du poteau sur l'écriteau
    P.lumiere(x, { ombre: '#21174c', force: 0.24, feux: [{ x: 716, y: 440, r: 460, k: 1, c: '255,214,140', a: 0.35 }, { x: 300, y: 700, r: 560, k: 0.7 }, { x: 400, y: 440, r: 420, k: 0.5 }, { x: 450, y: 880, r: 520, sy: 0.5, k: 0.7 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.24, 940, 580, 780, 1380, '10,6,30');
  });
  S.halo(716, 430, 150, { min: 0.6, T: 0.9 });
  // les yeux rouges : ils clignent, l'un fait « bip » (batterie pleine)
  const eyes = S.piece('yeux', 100, 380, 640, 60, (x, r) => birds.forEach(b => K.blob(x, r, b[0] + 30, b[1] - 54, 3.5, 3.5, '#ff3b2a', 0)));
  S.calque({ frames: [eyes, ''], durees: [1.6, 0.25], sons: ['bip', ''], volume: 0.12 });
  // le sac de graines : nourrir un pigeon
  const seeds = S.piece('graines', 90, 740, 280, 160, (x, r) => { K.shape(x, r, [[130, 760], [300, 750], [320, 880], [116, 888]], '#d8c08a', 5); S.text(x, 'GRAINES', 216, 820, 18, C.INK, { spacing: 2 }); for (let k = 0; k < 8; k++) K.blob(x, r, 140 + k * 22, 758, 4, 3, '#a5865a', 0); });
  S.objet({ option: 0, piece: seeds, tag: [230, 950, 320, 110], son: 'feuilles' });
  // la prise au pied du poteau : le débrancher
  const plug = S.piece('prise', 600, 740, 260, 170, (x, r) => { S.box(x, r, 760, 780, 820, 860, C.CREAM, 4); K.blob(x, r, 776, 820, 4, 6, C.INK, 0); K.blob(x, r, 804, 820, 4, 6, C.INK, 0); K.line(x, r, [[780, 820], [700, 860], [630, 840]], 5, C.INK, 0.2); S.box(x, r, 740, 806, 766, 834, '#6f6559', 3); });
  S.objet({ option: 1, piece: plug, tag: [640, 950, 320, 110], son: 'clic' });
};
