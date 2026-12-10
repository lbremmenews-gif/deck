// Le Fez : un portemanteau tout seul au milieu du chemin. Dessus, un fez rouge à gland noir, dont le gland se balance. Des mots griffés dans le bois.
window.SCENES = window.SCENES || {};
window.SCENES.fez = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    S.sky(x, 0, 700, '#cfd2c2', '#ece2c8');
    K.shape(x, r, [[-10, 690], [1930, 686], [1930, 1090], [-10, 1090]], '#c9b98f', 6);
    K.shape(x, r, [[880, 690], [1040, 690], [1600, 1090], [320, 1090]], '#ddd0ad', 3);
    S.bande(x, r, 'herbe');
    // le portemanteau
    // un pied large : les mots sont griffés dedans, rien ne les barre (retour du PC)
    K.shape(x, r, [[238, 400], [282, 400], [284, 960], [236, 960]], '#7a5a3a', 5);
    [[-1, 0.5], [1, 0.5]].forEach(q => K.line(x, r, [[260, 440], [260 + q[0] * 70, 400 + q[1] * 20]], 8, '#7a5a3a', 0.2));
    [[-1], [1]].forEach(q => K.line(x, r, [[260, 950], [260 + q[0] * 110, 990]], 10, '#5b3f2a', 0.2)); K.line(x, r, [[260, 950], [260, 994]], 10, '#5b3f2a', 0.2);
    // ce qu'on a écrit dessus
    S.text(x, 'ILS PORTENT TOUS', 252, 640, 13, '#f1e2c0', { rot: -Math.PI / 2, spacing: 1 }); S.text(x, 'LE MÊME CHAPEAU.', 269, 640, 13, '#f1e2c0', { rot: -Math.PI / 2, spacing: 1 });
    S.text(x, 'IL M\'ALLAIT BIEN.', 260, 870, 11, '#f3c9b8', { rot: -Math.PI / 2 });
    S.vignette(x, 0.3, 900, 560, 500, 1250);
    S.enseigne(x, r, 'bois');
  });
  const fez = S.piece('fez', 190, 300, 140, 110, (x, r) => { K.shape(x, r, [[214, 400], [306, 400], [294, 320], [226, 320]], C.RED, 5); K.blob(x, r, 260, 320, 34, 7, '#a3262a', 3); });
  S.calque({ frames: [fez], rot: 1.5, rotT: 5, px: 0.5, py: 0.95 });
  const tassel = S.piece('gland', 250, 300, 80, 120, (x, r) => { K.line(x, r, [[260, 318], [290, 350], [292, 380]], 3, C.INK, 0.2); K.shape(x, r, [[284, 378], [300, 378], [304, 404], [280, 404]], C.INK, 2); });
  S.calque({ frames: [tassel], rot: 16, rotT: 2.2, px: 0.12, py: 0.15, devant: true });
};
