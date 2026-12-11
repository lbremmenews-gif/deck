// Le Gala des Reptiliens : un salon doré, des invités en smoking et lunettes noires qui clignent à l'horizontale. À gauche, l'hôte, un lézard
// très élégant, tend un thermomètre géant. Mise en page « heros » : on désigne qui passe au thermomètre. Le lustre se balance, les verres tintent,
// et la paupière de l'hôte se ferme de côté.
window.SCENES = window.SCENES || {};
window.SCENES.reptiliens = S => {
  const { C, K } = S;
  const LIZ = '#6f9a4a', LIZ2 = '#4d7a35';
  S.layout('heros');
  S.decor((x, r) => {
    x.fillStyle = '#7a2a2a'; x.fillRect(0, 0, 1920, 700);
    for (let i = 0; i < 16; i++) K.line(x, r, [[i * 124, 0], [i * 124, 700]], 3, '#d9a531', 0.4);
    K.shape(x, r, [[-10, 690], [1930, 690], [1930, 1090], [-10, 1090]], '#3b2a26', 5);
    for (let i = 0; i < 10; i++) K.line(x, r, [[i * 200, 700], [i * 240 - 200, 1090]], 1.6, '#5a443c', 0.4);
    S.bande(x, r, 'tapis', { fill: '#a8323a', inner: '#e9c27a' });
    // l'hôte : un lézard en smoking, nœud papillon
    K.shape(x, r, [[150, 1000], [170, 640], [330, 640], [350, 1000]], C.NIGHT, 6);
    K.shape(x, r, [[220, 640], [250, 760], [280, 640]], '#f4f1ea', 3);
    K.shape(x, r, [[230, 650], [250, 664], [270, 650], [270, 676], [250, 662], [230, 676]], C.RED, 2);
    K.blob(x, r, 250, 560, 74, 84, LIZ, 6); K.shape(x, r, [[240, 470], [250, 430], [262, 470]], LIZ2, 3);
    K.blob(x, r, 216, 548, 18, 18, '#e9d64a', 3); K.blob(x, r, 284, 548, 18, 18, '#e9d64a', 3);
    K.line(x, r, [[216, 534], [216, 562]], 4, C.INK, 0.2); K.line(x, r, [[284, 534], [284, 562]], 4, C.INK, 0.2);
    K.line(x, r, [[214, 610], [286, 610]], 3, C.INK, 0.3);
    // son bras tend le thermomètre
    K.line(x, r, [[320, 720], [410, 620]], 20, C.NIGHT, 0.2);
    S.box(x, r, 392, 380, 424, 640, '#f4f1ea', 4); K.blob(x, r, 408, 646, 22, 22, C.RED, 4); S.box(x, r, 402, 470, 414, 640, C.RED, 0);
    for (let k = 0; k < 8; k++) K.line(x, r, [[396, 400 + k * 28], [406, 400 + k * 28]], 2, C.INK, 0.3);
    S.enseigne(x, r, 'bois', { wood: '#a8792a', fill: '#f1e3bf' });
  });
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
