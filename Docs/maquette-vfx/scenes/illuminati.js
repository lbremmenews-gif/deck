// La Pyramide à l'Œil (les Illuminati, la société « la plus secrète du monde » avec néon de recrutement) : une pyramide en carton, l'œil en
// haut qui cligne, le néon « RECRUTEMENT » qui grésille. Les deux réponses : le parchemin et sa plume (signer) et la sortie, une porte
// avec un petit panneau « NON MERCI » (refuser).
window.SCENES = window.SCENES || {};
window.SCENES.illuminati = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 760, '#2c2a33', '#4a4250');
    K.shape(x, r, [[-10, 760], [1930, 760], [1930, 1090], [-10, 1090]], '#3a3340', 6);
    // la pyramide en carton, ses agrafes
    K.shape(x, r, [[140, 760], [450, 300], [760, 760]], '#c9a75c', 7);
    for (let k = 1; k < 6; k++) K.line(x, r, [[450 - k * 52, 300 + k * 77], [450 + k * 52, 300 + k * 77]], 2, '#8a6a36', 0.4);
    [[300, 520], [600, 520], [450, 700]].forEach(q => K.line(x, r, [[q[0] - 8, q[1]], [q[0] + 8, q[1]]], 3, '#c9ccd0', 0.2));
    K.shape(x, r, [[380, 400], [450, 300], [520, 400]], '#e9d68a', 5);
    S.text(x, 'ANNUIT CŒPTIS', 450, 540, 16, '#5b3f2a', { spacing: 2 }); S.text(x, '(OU PRESQUE)', 450, 562, 13, '#5b3f2a', { spacing: 2 });
    S.support(x, r, 'parchemin', { fill: '#efe3c0' });
  });
  // l'œil : ouvert, fermé
  const eye = k => S.piece('oeil_' + k, 400, 330, 100, 70, (x, r) => {
    if (k) { K.line(x, r, [[420, 368], [480, 368]], 4, C.INK, 0.3); return; }
    K.blob(x, r, 450, 366, 34, 18, '#ffffff', 4); K.blob(x, r, 450, 366, 12, 12, C.BLUE, 0); K.blob(x, r, 450, 366, 5, 5, C.INK, 0);
  });
  S.calque({ frames: [eye(0), eye(1)], durees: [3.2, 0.25], sons: ['', 'paupiere'], volume: 0.3 });
  // le néon RECRUTEMENT
  const neon = S.piece('neon', 520, 250, 360, 70, (x, r) => { S.box(x, r, 530, 262, 870, 310, '#2c2a33', 3); S.text(x, 'RECRUTEMENT', 700, 287, 30, '#ff5aa8', { spacing: 4 }); S.glow(x, 700, 287, 180, 0.3, '255,90,168'); });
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
