// L'Offrande : une chapelle sombre, un tronc et sa fente (donner), un manteau pendu à une patère avec une enveloppe dans la poche (garder).
// Les bougies tremblent. « Personne ne regarde » : dans la fente du tronc, de temps en temps, un œil s'ouvre.
window.SCENES = window.SCENES || {};
window.SCENES.offrande = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    x.fillStyle = '#4a4148'; x.fillRect(0, 0, 1920, 1080);
    for (let row = 0; row < 12; row++) for (let i = -1; i < 12; i++) { const y0 = row * 92, x0 = i * 180 + (row % 2) * 90; S.box(x, r, x0, y0, x0 + 180, y0 + 92, null, 1.4); }
    // un vitrail, haut, qui ne laisse passer qu'une couleur
    K.shape(x, r, [[560, 120], [700, 120], [700, 360], [630, 300], [560, 360]], '#2b4f8f', 6); K.line(x, r, [[630, 120], [630, 300]], 3, C.INK, 0.3); K.line(x, r, [[560, 230], [700, 230]], 3, C.INK, 0.3);
    S.glow(x, 630, 240, 220, 0.25, '120,150,220');
    K.shape(x, r, [[-10, 900], [1930, 896], [1930, 1090], [-10, 1090]], '#2e2830', 6);
    // le socle du tronc
    K.shape(x, r, [[220, 760], [380, 760], [396, 920], [204, 920]], '#8d8170', 6);
    S.box(x, r, 200, 740, 400, 768, '#a59886', 5);
    // l'écriteau
    K.shape(x, r, [[160, 500], [440, 496], [444, 556], [158, 560]], C.CREAM, 4);
    S.text(x, 'DONNEZ. PERSONNE NE REGARDE.', 301, 518, 15, C.INK, { max: 266 });
    S.text(x, 'ou gardez. personne ne regarde non plus.', 301, 541, 13, '#7a6f62', { italic: 1, max: 266 });
    // la patère
    K.line(x, r, [[690, 470], [690, 500]], 8, C.BRASS, 0.2); K.blob(x, r, 690, 466, 10, 10, C.BRASS, 3);
    // le support des bougies
    S.box(x, r, 440, 860, 560, 880, '#5b3f2a', 4);
    S.vignette(x, 0.55, 420, 640, 280, 1100);
    S.support(x, r, 'feuille');
  });
  // le tronc : bois cerclé de fer, une fente, une enveloppe à moitié dedans
  const tronc = S.piece('tronc', 200, 560, 200, 200, (x, r) => {
    S.box(x, r, 220, 600, 380, 742, '#6b4a30', 6);
    [630, 710].forEach(y => S.box(x, r, 214, y, 386, y + 12, '#5a5560', 3));
    K.shape(x, r, [[214, 600], [300, 572], [386, 600]], '#7a5636', 5);
    K.shape(x, r, [[272, 588], [328, 588], [328, 596], [272, 596]], C.DARK, 2);
    K.shape(x, r, [[284, 564], [318, 560], [322, 590], [286, 592]], C.CREAM, 3);
    K.blob(x, r, 300, 680, 9, 9, C.BRASS, 3);
  });
  // le manteau sur la patère, une enveloppe dans la poche
  const coat = S.piece('manteau', 570, 460, 250, 380, (x, r) => {
    K.shape(x, r, [[690, 480], [740, 500], [790, 830], [590, 830], [640, 500]], '#3a2f3e', 6);
    K.shape(x, r, [[690, 480], [672, 560], [690, 640], [708, 560]], '#2a2230', 3);
    S.box(x, r, 700, 700, 770, 760, '#2a2230', 4);
    K.shape(x, r, [[714, 676], [756, 668], [762, 706], [718, 712]], C.CREAM, 3); K.line(x, r, [[718, 678], [738, 694], [758, 670]], 1.6, C.INK, 0.2);
  });
  S.objet({ option: 0, piece: tronc, tag: [300, 930, 330, 118], son: 'or' });
  S.objet({ option: 1, piece: coat, tag: [700, 920, 340, 122], son: 'feuilles' });
  // l'œil dans la fente
  const eye = k => S.piece('fente_' + k, 260, 576, 80, 30, (x, r) => { K.shape(x, r, [[272, 588], [328, 588], [328, 596], [272, 596]], C.DARK, 2); if (k) K.almond(x, r, 300, 592, 14, 5 * k, C.YELLOW, 0, 1); });
  S.calque({ frames: ['', eye(1), eye(2), eye(1), ''], durees: [5.2, 0.12, 1.2, 0.12, 0.6], sons: ['', 'paupiere', '', '', ''], volume: 0.18, devant: true });
  // les bougies
  const candles = k => S.piece('bougies_' + k, 430, 740, 140, 130, (x, r) => { [[456, 800], [500, 790], [540, 806]].forEach((q, i) => { S.box(x, r, q[0] - 8, q[1], q[0] + 8, 860, C.CREAM, 3); const h = 22 + ((i + k) % 3) * 6, lean = ((i + k) % 2 ? 3 : -3); K.shape(x, r, [[q[0], q[1] - 4], [q[0] + 7, q[1] - h * 0.45], [q[0] + lean, q[1] - h], [q[0] - 7, q[1] - h * 0.45]], C.YELLOW, 2); S.glow(x, q[0], q[1] - 16, 40, 0.3); }); });
  S.calque({ frames: [candles(0), candles(1), candles(2)], durees: [0.18, 0.22, 0.16] });
  S.bruit('or', 9, 0.12, 3);
};
