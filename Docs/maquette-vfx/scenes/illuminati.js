// La Pyramide à l'Œil (les Illuminati, la société « la plus secrète du monde » avec néon de recrutement) : une pyramide en carton, l'œil en
// haut qui cligne, le néon « RECRUTEMENT » qui grésille. Les deux réponses : le parchemin et sa plume (signer) et la sortie, une porte
// avec un petit panneau « NON MERCI » (refuser).
window.SCENES = window.SCENES || {};
window.SCENES.illuminati = S => {
  const { C, K, P } = S;
  S.layout('objets');
  S.sansFiche();
  const OEIL = [[440, 372], [460, 372], [760, 1100], [140, 1100]];
  S.decor((x, r) => {
    // l'alcôve : un mur de brique noire, un damier au sol, le néon rose qui bave, et l'œil qui éclaire ce qu'il regarde
    P.mur(x, r, -10, 0, 1930, 764, { c0: '#5a4aa0', c1: '#3c2f78', clair: '#7464b8', sombre: '#2c2260', dens: 0.34 });
    // des yeux d'or peints au pochoir, une frise, et à droite le vestiaire : des toges violettes, toutes à la même taille
    x.save(); x.globalAlpha = 0.8; for (let i = 0; i < 9; i++) { const cx = 60 + i * 226; K.shape(x, r, [[cx - 34, 92], [cx, 34], [cx + 34, 92]], '#e0ac35', 4); K.almond(x, r, cx, 74, 12, 7, C.CREAM, 0, 0, 1); } x.restore(); K.line(x, r, [[-10, 118], [1930, 117]], 8, '#e0ac35', 0.8); K.line(x, r, [[-10, 126], [1930, 125]], 3, C.INK, 0.8);
    P.ombre(x, 1740, 800, 210, 18, 0.5); [1590, 1886].forEach(q => K.line(x, r, [[q, 340], [q, 800]], 13, C.INK, 0.4)); [1590, 1886].forEach(q => K.line(x, r, [[q, 344], [q, 796]], 6, '#e0ac35', 0.4)); K.line(x, r, [[1570, 344], [1906, 344]], 14, C.INK, 0.4); K.line(x, r, [[1574, 344], [1902, 344]], 7, '#e0ac35', 0.4);
    [1646, 1738, 1830].forEach((q, i) => { K.line(x, r, [[q, 346], [q, 392]], 5, C.INK, 0.4); P.forme(x, r, [[q - 14, 392], [q + 14, 392], [q + 40, 424], [q + 50, 730], [q + 14, 744], [q - 18, 734], [q - 50, 742], [q - 40, 424]], i === 1 ? '#d8402c' : '#8a5ac0', i === 1 ? '#8a2430' : '#5a3490', 6); K.line(x, r, [[q - 8, 430], [q - 14, 728]], 3, C.INK, 0.8); K.line(x, r, [[q + 16, 440], [q + 22, 730]], 3, C.INK, 0.8); K.shape(x, r, [[q - 15, 500], [q, 474], [q + 15, 500]], '#f0c552', 3); });
    P.dallage(x, r, 760, 1090, 450, { c0: '#e6dcc8', c1: '#4a2f78', n: 16, rows: 5, vy: 520, large: 3200, air: '60,30,100', airA: 0.2 });
    // deux rideaux de velours noir de chaque côté
    P.rideau(x, r, -10, 110, 126, 780, { c0: '#d8483c', c1: '#7a1f38', plis: 4 }); P.rideau(x, r, 900, 790, 126, 780, { c0: '#d8483c', c1: '#7a1f38', plis: 4, embrasse: 0 });
    // la pyramide en carton, ses agrafes, son scotch
    P.ombre(x, 450, 770, 360, 26, 0.6);
    P.forme(x, r, [[140, 760], [450, 300], [760, 760]], '#d9b76a', '#8a6430', 7, [140, 0, 760, 0]);
    x.save(); x.globalAlpha = 0.25; P.poly(x, [[450, 300], [760, 760], [520, 760]], '#3a2410'); x.restore();
    for (let k = 1; k < 6; k++) K.line(x, r, [[450 - k * 52, 300 + k * 77], [450 + k * 52, 300 + k * 77]], 2, '#8a6a36', 0.4);
    [[300, 520], [600, 520], [450, 700]].forEach(q => K.line(x, r, [[q[0] - 8, q[1]], [q[0] + 8, q[1]]], 3, '#c9ccd0', 0.2));
    [[236, 610, -0.5], [640, 640, 0.6]].forEach(q => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); x.globalAlpha = 0.7; S.box(x, r, -30, -9, 30, 9, '#e6dcb0', 1.5); x.restore(); });
    P.forme(x, r, [[380, 400], [450, 300], [520, 400]], '#f6e49a', '#d9a531', 5);
    S.text(x, 'ANNUIT CŒPTIS', 450, 540, 16, '#5b3f2a', { spacing: 2 }); S.text(x, '(OU PRESQUE)', 450, 562, 13, '#5b3f2a', { spacing: 2 });
    // la lumière
    P.lumiere(x, { ombre: '#241450', force: 0.26, flou: 22, feux: [{ x: 700, y: 285, r: 460, k: 0.9, c: '255,90,170', a: 0.4 }, { x: 450, y: 360, r: 260, k: 1, c: '255,226,130', a: 0.5 }, { x: 1313, y: 560, r: 760, k: 0.6 }], formes: [c => P.poly(c, OEIL, 'rgba(255,255,255,0.75)')] });
    P.rayon(x, OEIL, '255,226,130', 0.12, 22);
    S.fiche(x);
    S.support(x, r, 'parchemin', { fill: '#efe3c0' });
    P.vignette(x, 0.28, 960, 560, 760, 1350, '30,10,60');
  });
  S.halo(450, 362, 150, { c: 'or', min: 0.5, T: 2.8 });
  S.halo(700, 285, 260, { c: 'rose', min: 0.35, T: 0.4, sy: 0.6 });
  // l'œil : ouvert, fermé
  const eye = k => S.piece('oeil_' + k, 400, 330, 100, 70, (x, r) => {
    if (k) { K.line(x, r, [[420, 368], [480, 368]], 4, C.INK, 0.3); return; }
    K.blob(x, r, 450, 366, 34, 18, '#ffffff', 4); K.blob(x, r, 450, 366, 12, 12, C.BLUE, 0); K.blob(x, r, 450, 366, 5, 5, C.INK, 0);
  });
  S.calque({ frames: [eye(0), eye(1)], durees: [3.2, 0.25], sons: ['', 'paupiere'], volume: 0.3 });
  // le néon RECRUTEMENT
  const neon = S.piece('neon', 510, 100, 380, 374, (x, r) => { S.box(x, r, 530, 262, 870, 310, '#2c2a33', 3); S.text(x, 'RECRUTEMENT', 700, 287, 30, '#ff5aa8', { spacing: 4 }); S.glow(x, 700, 287, 180, 0.3, '255,90,168'); });
  S.calque({ frames: [neon, '', neon, ''], durees: [2.6, 0.08, 0.12, 0.08], sons: ['neon', '', '', ''], volume: 0.15 });
  // le parchemin et la plume : signer
  const scroll = S.piece('parchemin', 70, 640, 340, 220, (x, r) => {
    K.shape(x, r, [[90, 690], [380, 680], [390, 840], [96, 850]], '#f6efdc', 5);
    for (let k = 0; k < 4; k++) K.line(x, r, [[120, 712 + k * 24], [350, 708 + k * 24]], 2, '#8a7660', 0.5);
    K.line(x, r, [[140, 816], [270, 812]], 2, C.INK, 0.4); S.text(x, 'x', 128, 812, 18, C.INK);
    K.line(x, r, [[300, 820], [370, 650]], 4, C.INK, 0.2); K.shape(x, r, [[370, 650], [340, 700], [356, 700]], '#f4f1ea', 3);
  });
  S.objet({ option: 0, piece: scroll, tag: [230, 930, 330, 118], son: 'plume' });
  // la sortie : une porte et son panneau NON MERCI
  const door = S.piece('sortie', 480, 560, 300, 290, (x, r) => {
    S.box(x, r, 520, 580, 740, 850, '#6a5a70', 6); K.blob(x, r, 712, 720, 8, 8, C.BRASS, 3);
    S.box(x, r, 560, 620, 700, 660, '#3a9a5a', 3); S.text(x, 'NON MERCI', 630, 641, 17, C.CREAM, { spacing: 1 });
  });
  S.objet({ option: 1, piece: door, tag: [630, 930, 330, 118], son: 'toc' });
};
