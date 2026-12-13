// Le Jugement (demande de Loïc, 10 déc. : une fois par étage, délibération) : une salle d'audience posée sur un nuage, des bancs pour cent
// et personne dessus. Le juge est une robe noire vide, assise bien droite ; dans la capuche, un seul œil qui s'ouvre de temps en temps.
// Le marteau tape tout seul. « UNE FOIS PAR ÉTAGE » au pochoir. Mise en page « heros » : on désigne qui l'on juge.
window.SCENES = window.SCENES || {};
window.SCENES.jugement = S => {
  const { C, K, P } = S;
  S.layout('heros');
  S.sansFiche();
  S.decor((x, r) => {
    const G = window.CARTE;
    // la salle d'audience, posée sur un nuage, au dernier soleil : il est juste derrière la chaise du juge
    G.ciel(S, x, { ground: 700, seed: 81, heure: 'soir', sx: 260, sy: 330, loinX: 1830 });
    // les colonnes du fond, et leur fronton cassé
    [620, 900, 1180, 1460, 1740].forEach(cx => P.colonne(x, r, cx, 350, 694, 68, { c0: '#f3e6d0', c1: '#9a7a8a' }));
    P.forme(x, r, [[560, 300], [1800, 300], [1800, 352], [560, 352]], '#f3e6d0', '#b0909a', 5); P.forme(x, r, [[540, 300], [1180, 190], [1820, 300]], '#f6ead6', '#b89aa0', 5);
    K.ring(x, r, 1180, 262, 26, 16, 13, 8, '#c2412b', 2.5);
    // les bancs vides, au fond à droite
    for (let k = 0; k < 3; k++) { P.forme(x, r, [[1500, 560 + k * 46], [1900, 560 + k * 46], [1900, 580 + k * 46], [1500, 580 + k * 46]], '#8a5a36', '#4a2c1a', 4); }
    S.bande(x, r, 'planches', { fill: '#efd6a4' });
    // l'estrade et la chaise haute du juge
    P.ombre(x, 300, 996, 300, 20, 0.5, '#34204e');
    P.forme(x, r, [[40, 820], [480, 820], [480, 990], [40, 990]], '#d9aa6a', '#7a4a2a', 6); P.forme(x, r, [[60, 800], [460, 800], [460, 830], [60, 830]], '#8a5a36', '#5a3820', 5); K.line(x, r, [[52, 900], [470, 898]], 2, C.WOOD2, 0.5);
    P.forme(x, r, [[150, 360], [370, 360], [370, 410], [150, 410]], '#8a5a36', '#4a2c1a', 5); P.forme(x, r, [[170, 400], [350, 400], [350, 800], [170, 800]], '#a07a50', '#4a2c1a', 5);
    [[150, 340], [370, 340]].forEach(q => K.blob(x, r, q[0], q[1], 14, 18, C.BRASS, 3));
    // la robe noire, vide, assise bien droite
    P.forme(x, r, [[190, 560], [260, 470], [330, 560], [350, 800], [170, 800]], '#2c2a38', '#08070c', 6);
    P.forme(x, r, [[214, 520], [260, 430], [306, 520], [292, 570], [228, 570]], '#1c1a26', '#050408', 5);
    S.text(x, 'UNE FOIS PAR ÉTAGE', 260, 1030 - 70, 20, '#fbf2d8', { spacing: 4 });
    G.lumiere(S, x, { cx: 260, cy: 560, r: 620, force: 0.36, feux: [{ x: 260, y: 900, r: 420, sy: 0.5, k: 0.9 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }] });
    S.fiche(x);
    S.enseigne(x, r, 'pierre');
    S.cartel(x, r);
  });
  window.CARTE.vie(S, { sx: 260, sy: 330, sansNuage: 1 });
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
