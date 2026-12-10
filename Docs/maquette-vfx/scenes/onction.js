// L'Onction (règle du 10 déc. au soir : le possédé sait) : deux fioles d'huile tiède sur un plateau d'argent, posé sur l'autel d'une niche.
// L'une sent le pain chaud, l'autre presque. Les deux réponses sont les deux fioles ; une lueur passe de l'une à l'autre, sans rien dire.
window.SCENES = window.SCENES || {};
window.SCENES.onction = S => {
  const { C, K } = S;
  const OIL = '#d9a531', GLASS = '#e8f0e8', SILVER = '#c9ccd0';
  S.layout('objets');
  S.decor((x, r) => {
    x.fillStyle = '#cbbd9c'; x.fillRect(0, 0, 1920, 1080);
    for (let row = 0; row < 11; row++) for (let i = -1; i < 12; i++) { const y0 = row * 92, x0 = i * 180 + (row % 2) * 90; S.box(x, r, x0, y0, x0 + 180, y0 + 92, null, 1.4); }
    // la niche
    K.shape(x, r, [[110, 1000], [110, 480], [470, 320], [830, 480], [830, 1000]], '#8d7f66', 7);
    K.shape(x, r, [[140, 1000], [140, 498], [470, 356], [800, 498], [800, 1000]], '#5e5244', 4);
    S.glow(x, 470, 660, 360, 0.38, '255,214,130');
    // l'autel et son plateau d'argent
    S.box(x, r, 180, 780, 760, 1000, '#d8ccb0', 6); S.box(x, r, 160, 756, 780, 790, '#e8dfc8', 5);
    K.blob(x, r, 470, 742, 250, 22, SILVER, 5); K.blob(x, r, 470, 738, 220, 14, '#e2e4e6', 2);
    // le sol : uni sous la bande du Lecteur
    K.shape(x, r, [[-10, 1000], [1930, 996], [1930, 1090], [-10, 1090]], '#8d7f66', 6);
    S.vignette(x, 0.3, 470, 640, 420, 1250);
    S.support(x, r, 'parchemin');
  });
  // une fiole ronde, debout sur le plateau
  const vial = (name, cx, tilt) => S.piece(name, cx - 80, 540, 160, 210, (x, r) => {
    x.save(); x.translate(cx, 690); x.rotate(tilt);
    K.blob(x, r, 0, 0, 52, 46, GLASS, 5);
    x.save(); x.beginPath(); x.rect(-60, 2, 120, 60); x.clip(); K.blob(x, r, 0, 0, 48, 42, OIL, 0); x.restore();
    K.line(x, r, [[-48, 2], [48, 2]], 2, C.INK, 0.3);
    S.box(x, r, -14, -92, 14, -40, GLASS, 4); S.box(x, r, -17, -110, 17, -90, '#7a4a2a', 3);
    K.line(x, r, [[-30, -18], [-20, -30]], 3, '#ffffff', 0.4);
    x.restore();
  });
  const left = vial('fiole_gauche', 340, -0.05), right = vial('fiole_droite', 600, 0.05);
  // une lueur passe d'une fiole à l'autre : elle ne dit rien
  const halo = cx => S.piece('lueur_' + (cx < 470 ? 'g' : 'd'), cx - 130, 560, 260, 240, (x, r) => S.glow(x, cx, 690, 120, 0.5, '255,226,150'));
  S.calque({ frames: [halo(340), halo(600)], durees: [2.4, 2.4], alphaMin: 0.35, alphaT: 2.4 });
  S.objet({ option: 0, piece: left, tag: [300, 912, 320, 118], bob: -3, bobT: 3.2, son: 'verre' });
  S.objet({ option: 1, piece: right, tag: [640, 912, 320, 118], bob: -3, bobT: 3.2, phase: 1.6, son: 'verre' });
  S.bruit('goutte', 6.5, 0.25, 1);
};
