// Le Jugement (demande de Loïc, 10 déc. : une fois par étage, délibération) : une salle d'audience posée sur un nuage, des bancs pour cent
// et personne dessus. Le juge est une robe noire vide, assise bien droite ; dans la capuche, un seul œil qui s'ouvre de temps en temps.
// Le marteau tape tout seul. « UNE FOIS PAR ÉTAGE » au pochoir. Mise en page « heros » : on désigne qui l'on juge.
window.SCENES = window.SCENES || {};
window.SCENES.jugement = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    S.sky(x, 0, 700, '#d9dbe3', '#efe7d2');
    // les colonnes du fond et le nuage qui sert de plancher
    [620, 900, 1180, 1460, 1740].forEach(cx => { S.box(x, r, cx - 34, 380, cx + 34, 690, '#e6dfcf', 5); S.box(x, r, cx - 48, 360, cx + 48, 386, '#d8ccb0', 4); });
    for (let i = 0; i < 14; i++) K.blob(x, r, i * 150 - 20, 700 + (i % 2) * 12, 120, 46, '#f4f1ea', 4);
    K.shape(x, r, [[-10, 712], [1930, 712], [1930, 1090], [-10, 1090]], '#f4f1ea', 0);
    // les bancs vides, au fond à droite
    for (let k = 0; k < 3; k++) S.box(x, r, 1500, 560 + k * 46, 1900, 580 + k * 46, C.WOOD, 4);
    S.bande(x, r, 'planches');
    // l'estrade et la chaise haute du juge
    S.box(x, r, 40, 820, 480, 990, '#c99a5b', 6); S.box(x, r, 60, 800, 460, 830, C.WOOD, 5); K.line(x, r, [[52, 900], [470, 898]], 2, C.WOOD2, 0.5);
    S.box(x, r, 150, 360, 370, 410, C.WOOD, 5); S.box(x, r, 170, 400, 350, 800, '#8a6a46', 5);
    // la robe noire, vide, assise bien droite
    K.shape(x, r, [[190, 560], [260, 470], [330, 560], [350, 800], [170, 800]], C.NIGHT, 6);
    K.shape(x, r, [[214, 520], [260, 430], [306, 520], [292, 570], [228, 570]], C.NIGHT2, 5);
    S.text(x, 'UNE FOIS PAR ÉTAGE', 260, 1030 - 70, 20, C.INK, { spacing: 4 });
    S.vignette(x, 0.18, 960, 560, 600, 1200);
    S.enseigne(x, r, 'pierre');
  });
  // l'œil dans la capuche : fermé, entrouvert, ouvert
  const eye = k => S.piece('oeil_' + k, 226, 470, 70, 60, (x, r) => {
    if (k === 0) { K.line(x, r, [[238, 500], [284, 500]], 3, C.CREAM, 0.3); return; }
    K.blob(x, r, 261, 500, 22, k === 1 ? 7 : 14, C.CREAM, 3); K.blob(x, r, 261, 500, 7, k === 1 ? 5 : 8, C.INK, 0);
  });
  S.calque({ frames: [eye(0), eye(1), eye(2), eye(1)], durees: [3.6, 0.2, 1.8, 0.2], sons: ['', 'paupiere', '', ''], volume: 0.3 });
  // le marteau dans la manche : il se lève, et tape
  const gavel = S.piece('marteau', 300, 640, 180, 170, (x, r) => {
    K.line(x, r, [[330, 780], [430, 680]], 9, C.WOOD2, 0.2);
    x.save(); x.translate(430, 680); x.rotate(0.78); S.box(x, r, -26, -46, 26, 46, C.WOOD, 5); x.restore();
  });
  S.calque({ frames: [gavel, gavel], durees: [2.6, 0.35], sons: ['', 'marteau'], volume: 0.35, rot: 14, rotT: 2.95, px: 0.16, py: 0.82 });
};
