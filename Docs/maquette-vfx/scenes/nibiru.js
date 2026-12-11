// Nibiru (la planète qui doit détruire le monde, toujours la semaine prochaine) : un prophète debout sur un tonneau, une pancarte devant,
// une pancarte derrière, « LA FIN DU MONDE : MARDI », les dates d'avant toutes barrées. Une planète rouge grossit un peu dans le ciel.
// Les réponses : un gâteau aux bougies (faire la fête) et une pelle plantée dans un tas de terre (creuser un abri).
window.SCENES = window.SCENES || {};
window.SCENES.nibiru = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 720, '#3a2f4a', '#c98a6a');
    for (let i = 0; i < 40; i++) K.blob(x, r, r() * 1920, r() * 380, 1.6, 1.6, '#f1e7cf', 0);
    K.shape(x, r, [[-10, 720], [1930, 700], [1930, 1090], [-10, 1090]], '#6a5a4a', 6);
    // le tonneau et le prophète
    S.box(x, r, 330, 600, 470, 760, C.WOOD, 6); [630, 690].forEach(yy => K.line(x, r, [[330, yy], [470, yy]], 4, C.INK, 0.2));
    K.blob(x, r, 400, 420, 30, 32, '#d8c4a0', 4); K.shape(x, r, [[380, 380], [400, 330], [420, 380]], '#f1e7cf', 3);
    K.line(x, r, [[388, 600], [392, 540]], 8, C.INK, 0.2); K.line(x, r, [[412, 600], [408, 540]], 8, C.INK, 0.2);
    // la pancarte de devant
    S.box(x, r, 300, 450, 500, 560, C.CREAM, 5);
    S.text(x, 'LA FIN DU MONDE', 400, 470, 15, C.RED, { spacing: 1 });
    ['LUNDI', 'JEUDI', 'L\'AN 2000'].forEach((d, i) => { S.text(x, d, 340 + i * 54, 500, 11, C.INK, { max: 52 }); K.line(x, r, [[316 + i * 54, 500], [364 + i * 54, 500]], 2, C.RED, 0.2); });
    S.text(x, 'MARDI', 400, 534, 24, C.INK, { spacing: 3 });
    S.support(x, r, 'feuille');
  });
  // la planète rouge : elle grossit un peu, par politesse
  const planet = S.piece('planete', 560, 120, 300, 300, (x, r) => { K.blob(x, r, 710, 270, 110, 110, '#c84a3a', 6); K.blob(x, r, 680, 240, 30, 20, '#e0705a', 0); K.blob(x, r, 750, 300, 22, 16, '#a83a2a', 0); S.glow(x, 710, 270, 150, 0.25, '255,100,80'); });
  S.calque({ frames: [planet], alphaMin: 0.75, alphaT: 4, bob: -6, bobT: 4 });
  // le gâteau : faire la fête
  const cake = S.piece('gateau', 70, 740, 280, 160, (x, r) => { S.box(x, r, 110, 800, 310, 880, '#f1c4cf', 5); S.box(x, r, 100, 790, 320, 806, '#f6efdc', 4); [140, 180, 220, 260, 290].forEach(px => { K.line(x, r, [[px, 790], [px, 760]], 4, C.BLUE, 0.2); K.blob(x, r, px, 752, 5, 8, '#ffd04a', 2); }); });
  S.objet({ option: 0, piece: cake, tag: [210, 950, 330, 110], son: 'bonus' });
  // la pelle dans son tas de terre : creuser un abri
  const shovel = S.piece('pelle', 500, 620, 300, 280, (x, r) => { K.blob(x, r, 650, 860, 130, 40, '#4a3a2a', 5); K.line(x, r, [[640, 840], [700, 650]], 7, C.WOOD, 0.2); K.shape(x, r, [[610, 830], [670, 846], [660, 900], [612, 890]], '#9a9a9a', 4); K.line(x, r, [[686, 650], [716, 660]], 6, C.WOOD, 0.2); });
  S.objet({ option: 1, piece: shovel, tag: [640, 950, 330, 110], son: 'chemin' });
  S.bruit('grillons', 7, 0.2, 0);
};
