// L'Île Privée (le carnet de vol des puissants, qu'on promet toujours de publier) : un ponton, un jet privé au moteur qui tourne, une petite île
// avec un temple à rayures, trop de caméras. Les deux réponses : le carnet de vol aux noms noircis (le publier) et le plateau du majordome
// avec ses enveloppes (la prendre). Une caméra clignote, le moteur ronfle, les vagues.
window.SCENES = window.SCENES || {};
window.SCENES.ile = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 520, '#cfe3e6', '#f2ead2');
    // la mer, l'île au loin, son temple à rayures et ses palmiers
    K.shape(x, r, [[-10, 500], [1930, 500], [1930, 1090], [-10, 1090]], '#5fa3b0', 5);
    for (let i = 0; i < 16; i++) { const wx = r() * 860, wy = 560 + r() * 180; K.line(x, r, [[wx, wy], [wx + 26, wy - 6], [wx + 52, wy]], 2, '#d7eef0', 0.5); }
    K.blob(x, r, 520, 500, 260, 46, '#e2cf97', 5);
    S.box(x, r, 470, 404, 590, 480, '#f1e7cf', 4); for (let k = 0; k < 4; k++) S.box(x, r, 476 + k * 30, 410, 490 + k * 30, 478, '#3b6fa8', 0);
    K.blob(x, r, 530, 400, 64, 30, '#d9a531', 4);
    [[380, 470], [660, 466]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[0] + 10, q[1] - 110]], 7, C.WOOD, 0.2); [-1, 1].forEach(sd => K.line(x, r, [[q[0] + 10, q[1] - 110], [q[0] + 10 + sd * 60, q[1] - 80]], 6, C.GREEN, 0.2)); });
    // les caméras sur leurs poteaux
    [[300, 470], [740, 470]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[0], q[1] - 70]], 4, C.INK, 0.2); S.box(x, r, q[0] - 16, q[1] - 86, q[0] + 18, q[1] - 66, C.NIGHT, 3); });
    // le ponton
    K.shape(x, r, [[40, 1000], [820, 1000], [760, 700], [100, 700]], '#c99a5b', 6);
    for (let k = 0; k < 10; k++) K.line(x, r, [[96 - k * 6, 730 + k * 28], [764 + k * 6, 730 + k * 28]], 2, C.WOOD2, 0.4);
    // le jet, en haut à gauche sous la fiche des PV
    K.shape(x, r, [[40, 360], [420, 330], [470, 350], [420, 380], [60, 392]], '#f4f1ea', 5);
    K.shape(x, r, [[200, 350], [270, 290], [300, 290], [260, 352]], '#e4dfd4', 4);
    for (let k = 0; k < 6; k++) K.blob(x, r, 150 + k * 40, 358, 9, 7, '#5fa3b0', 2);
    S.vignette(x, 0.15, 450, 700, 500, 1300);
    S.support(x, r, 'feuille');
  });
  // la caméra : sa petite lumière rouge clignote
  const led = S.piece('voyant', 726, 386, 30, 30, (x, r) => K.blob(x, r, 741, 401, 6, 6, '#ff3b2a', 0));
  S.calque({ frames: [led, ''], durees: [0.5, 0.9] });
  // le carnet de vol, ouvert, les noms noircis
  const log = S.piece('carnet', 90, 670, 330, 200, (x, r) => {
    K.shape(x, r, [[100, 690], [410, 680], [414, 850], [104, 860]], '#f6efdc', 5); K.line(x, r, [[256, 686], [258, 856]], 2, C.INK, 0.4);
    S.text(x, 'MANIFESTE', 180, 708, 12, C.RED, { spacing: 1 }); S.text(x, 'DE VOL', 330, 704, 12, C.RED, { spacing: 1 });
    for (let k = 0; k < 6; k++) { x.fillStyle = C.INK; x.fillRect(122 + (k % 2) * 10, 730 + k * 20, 100 - (k % 3) * 18, 11); x.fillRect(276, 730 + k * 20, 110 - (k % 2) * 30, 11); }
  });
  S.objet({ option: 0, piece: log, tag: [230, 930, 330, 118], son: 'feuilles' });
  // le plateau du majordome et ses enveloppes épaisses
  const tray = S.piece('enveloppes', 470, 660, 330, 200, (x, r) => {
    K.blob(x, r, 636, 790, 150, 30, '#c9ccd0', 5); K.blob(x, r, 636, 786, 130, 20, '#e2e4e6', 2);
    [[580, 760, -0.12], [640, 754, 0.05], [700, 762, 0.14]].forEach(q => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); S.box(x, r, -42, -26, 42, 26, '#eadcb6', 4); K.line(x, r, [[-42, -26], [0, 2], [42, -26]], 2, C.INK, 0.3); K.blob(x, r, 0, 2, 9, 9, C.RED, 2); x.restore(); });
    // le gant blanc du majordome
    K.blob(x, r, 770, 790, 30, 22, '#ffffff', 4); K.line(x, r, [[796, 794], [800, 852]], 22, C.NIGHT, 0.2);
  });
  S.objet({ option: 1, piece: tray, tag: [640, 930, 330, 118], son: 'or' });
  S.bruit('ronflement', 5, 0.18, 0);
  S.bruit('splash', 7.5, 0.15, 3);
};
