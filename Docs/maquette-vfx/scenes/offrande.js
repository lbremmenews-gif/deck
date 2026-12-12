// L'Offrande : une chapelle sombre, un tronc et sa fente (donner), un manteau pendu à une patère avec une enveloppe dans la poche (garder).
// Les bougies tremblent. « Personne ne regarde » : dans la fente du tronc, de temps en temps, un œil s'ouvre.
window.SCENES = window.SCENES || {};
window.SCENES.offrande = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const VIT = (x, r, cx, y0, w, h) => {   // un vitrail en ogive : un œil d'or dans sa rosace, des verres bleus et rouges
    const pts = P.archePts(cx, y0 + h, w, h, true);
    P.dans(x, r, pts, 7, () => { P.ciel(x, y0, y0 + h, [[0, '#3a62ad'], [1, '#243a78']], cx - w, cx + w);
      for (let k = 0; k < 5; k++) { x.fillStyle = k % 2 ? '#b8402c' : '#2f8a7a'; x.fillRect(cx - w / 2 + k * w / 5, y0 + h * 0.62, w / 5, h * 0.4); }
      K.rays(x, r, cx, y0 + h * 0.36, w * 0.2, w * 0.3, w * 0.4, 12, '#f2c63a', '#d8402c', 2.5); K.blob(x, r, cx, y0 + h * 0.36, w * 0.2, w * 0.2, '#f6e7b4', 3); P.oeil(x, r, cx, y0 + h * 0.36, w * 0.15, '#d8402c', 1, { fente: 1, lw: 2.5 });
      K.line(x, r, [[cx, y0], [cx, y0 + h * 0.14]], 3, C.INK, 1); K.line(x, r, [[cx - w / 2, y0 + h * 0.62], [cx + w / 2, y0 + h * 0.62]], 4, C.INK, 1); for (let k = 1; k < 5; k++) K.line(x, r, [[cx - w / 2 + k * w / 5, y0 + h * 0.62], [cx - w / 2 + k * w / 5, y0 + h]], 3, C.INK, 1); });
  };
  const SHAFT = [[560, 400], [700, 400], [470, 1120], [110, 1120]];
  S.decor((x, r) => {
    // la chapelle : un mur violet presque noir, deux vitraux, des colonnes
    P.mur(x, r, 0, 0, 1920, 902, { c0: '#5a4a6c', c1: '#2a2038', clair: '#a593c0', sombre: '#0a0614', bh: 88, bw: 180 });
    VIT(x, r, 630, 96, 170, 310); VIT(x, r, 1836, 96, 170, 310);
    P.colonne(x, r, 26, 0, 880, 84, { c0: '#8c7c9c', c1: '#1e1628', cap: '#6a5a7a', cap2: '#3a2c48' });
    P.colonne(x, r, 866, 0, 880, 64, { c0: '#8c7c9c', c1: '#1e1628', cap: '#6a5a7a', cap2: '#3a2c48' });
    P.dallage(x, r, 902, 1080, 400, { c0: '#6a5c70', c1: '#3a2e44', n: 18, rows: 4, vy: 640, large: 3600, air: '10,6,24', airA: 0.5 });
    // un tapis rouge qui file vers le tronc
    P.forme(x, r, [[236, 904], [364, 904], [470, 1090], [130, 1090]], '#a33a2c', '#6a1e22', 5); K.line(x, r, [[252, 910], [160, 1086]], 3, '#e0ac35', 1); K.line(x, r, [[348, 910], [440, 1086]], 3, '#e0ac35', 1);
    // le socle du tronc, l'écriteau, la patère
    P.ombre(x, 300, 924, 150, 20, 0.6);
    P.forme(x, r, [[220, 760], [380, 760], [396, 920], [204, 920]], '#b0a493', '#5e5560', 6, [204, 0, 396, 0]);
    P.forme(x, r, [[200, 740], [400, 740], [400, 768], [200, 768]], '#c9bda8', '#8d8170', 5);
    S.drop(x, 158, 496, 444, 560, 0.5, 8);
    P.forme(x, r, [[160, 500], [440, 496], [444, 556], [158, 560]], '#f5ecd6', '#dccba4', 4);
    S.text(x, 'DONNEZ. PERSONNE NE REGARDE.', 301, 518, 15, C.INK, { max: 266 });
    S.text(x, 'ou gardez. personne ne regarde non plus.', 301, 541, 13, '#7a6f62', { italic: 1, max: 266 });
    P.forme(x, r, [[664, 440], [716, 440], [716, 462], [664, 462]], '#7a5a3a', '#4a3020', 4); K.line(x, r, [[690, 462], [690, 496]], 8, C.BRASS, 0.2); K.blob(x, r, 690, 466, 10, 10, C.BRASS, 3);
    // le porte-cierges de fer
    P.ombre(x, 500, 886, 90, 12, 0.5);
    K.line(x, r, [[500, 880], [500, 900]], 8, C.INK, 0.3); P.forme(x, r, [[436, 858], [564, 858], [560, 882], [440, 882]], '#4a465a', '#17141f', 4);
    [[456, 800], [500, 790], [540, 806]].forEach(q => P.bougie(x, r, q[0], 860, 860 - q[1], 16, '#f3ecd8'));
    // la lumière : la nuit de la chapelle, le rayon bleu du vitrail qui tombe sur le tronc, les cierges
    P.lumiere(x, { ombre: '#0c0620', force: 0.66, flou: 30,
      feux: [{ x: 500, y: 770, r: 330, k: 0.95, c: '255,180,90', a: 0.32 }, { x: 630, y: 250, r: 240, k: 1 }, { x: 1836, y: 250, r: 240, k: 1 }, { x: 300, y: 960, r: 420, sy: 0.34, k: 0.8 }, { x: 300, y: 600, r: 300, k: 0.75 }, { x: 700, y: 640, r: 280, k: 0.45 }, { x: 800, y: 250, r: 150, k: 0.7, c: '255,90,70', a: 0.25 }],
      formes: [c => P.poly(c, SHAFT, 'rgba(255,255,255,0.75)')] });
    P.rayon(x, SHAFT, '130,170,255', 0.26, 34); P.lueur(x, 630, 250, 300, '120,160,255', 0.3); P.lueur(x, 1836, 250, 300, '120,160,255', 0.3);
    // les taches de couleur du vitrail, au sol
    [['216,64,44', 250, 980], ['242,198,58', 330, 960], ['53,102,184', 400, 990]].forEach(q => P.lueur(x, q[1], q[2], 90, q[0], 0.3, 0.3));
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.6, 520, 600, 560, 1300, '6,2,16');
  });
  // le rayon du vitrail respire, la poussière y descend
  const ray = S.piece('rayon', 40, 320, 760, 760, (x, r) => { x.filter = 'blur(30px)'; P.poly(x, SHAFT, 'rgba(150,185,255,0.22)'); x.filter = 'none'; }, { brut: 1 });
  S.calque({ frames: [ray], alphaMin: 0.3, alphaT: 8 });
  const dust = k => S.piece('poussiere_' + k, 150, 400, 560, 600, (x, r) => { x.save(); x.beginPath(); SHAFT.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.closePath(); x.clip(); P.poussiere(x, K.rnd(70 + k), 150, 400, 700, 1000, 30, '200,220,255', { flou: 1 }); x.restore(); }, { brut: 1 });
  S.calque({ frames: [dust(0)], bob: 22, bobT: 12, bx: -10, alphaMin: 0.3, alphaT: 6 });
  S.calque({ frames: [dust(1)], bob: -18, bobT: 15, bx: 12, alphaMin: 0.25, alphaT: 8, phase: 4 });
  // la lampe rouge du sanctuaire, au bout de sa chaîne : elle se balance à peine
  const lampe = S.piece('lampe', 760, 0, 80, 300, (x, r) => { K.line(x, r, [[800, 0], [800, 210]], 3, C.INK, 0.5); P.forme(x, r, [[782, 210], [818, 210], [826, 262], [800, 284], [774, 262]], '#d8402c', '#6a1e22', 4); P.forme(x, r, [[778, 200], [822, 200], [818, 214], [782, 214]], '#f0c552', '#a87a22', 3); K.blob(x, r, 800, 244, 7, 11, '#fbe6a0', 0); });
  S.calque({ frames: [lampe], rot: 2.4, rotT: 7, px: 0.5, py: 0 });
  S.halo(800, 246, 90, { c: 'rouge', min: 0.5, T: 2.2 });
  // le tronc : bois cerclé de fer, une fente, une enveloppe à moitié dedans
  const tronc = S.piece('tronc', 200, 560, 200, 200, (x, r) => {
    P.forme(x, r, [[220, 600], [380, 600], [380, 742], [220, 742]], '#8a6238', '#4a3020', 6, [220, 0, 380, 0]);
    [630, 710].forEach(y => P.forme(x, r, [[214, y], [386, y], [386, y + 12], [214, y + 12]], '#8d88a8', '#3a3644', 3));
    P.forme(x, r, [[214, 600], [300, 572], [386, 600]], '#9a6e40', '#5b3f2a', 5);
    K.shape(x, r, [[272, 588], [328, 588], [328, 596], [272, 596]], C.DARK, 2);
    K.shape(x, r, [[284, 564], [318, 560], [322, 590], [286, 592]], C.CREAM, 3);
    K.blob(x, r, 300, 680, 9, 9, C.BRASS, 3);
  });
  // le manteau sur la patère, une enveloppe dans la poche
  const coat = S.piece('manteau', 570, 460, 250, 380, (x, r) => {
    P.forme(x, r, [[690, 480], [740, 500], [790, 830], [740, 818], [690, 834], [640, 818], [590, 830], [640, 500]], '#5a4a66', '#221a2c', 6);
    K.shape(x, r, [[690, 480], [672, 560], [690, 640], [708, 560]], '#2a2230', 3);
    S.box(x, r, 700, 700, 770, 760, '#2a2230', 4);
    K.shape(x, r, [[714, 676], [756, 668], [762, 706], [718, 712]], C.CREAM, 3); K.line(x, r, [[718, 678], [738, 694], [758, 670]], 1.6, C.INK, 0.2);
  });
  S.objet({ option: 0, piece: tronc, tag: [300, 930, 330, 118], son: 'or' });
  S.objet({ option: 1, piece: coat, tag: [700, 920, 340, 122], son: 'feuilles' });
  // l'œil dans la fente
  const eye = k => S.piece('fente_' + k, 260, 576, 80, 30, (x, r) => { K.shape(x, r, [[272, 588], [328, 588], [328, 596], [272, 596]], C.DARK, 2); if (k) K.almond(x, r, 300, 592, 14, 5 * k, C.YELLOW, 0, 1); });
  S.calque({ frames: ['', eye(1), eye(2), eye(1), ''], durees: [5.2, 0.12, 1.2, 0.12, 0.6], sons: ['', 'paupiere', '', '', ''], volume: 0.18, devant: true });
  // les flammes des cierges et leur halo
  S.halo(500, 770, 170, { min: 0.5, T: 0.95 });
  [[456, 800], [500, 790], [540, 806]].forEach((q, i) => S.flamme(q[0], q[1] - 2, 44, { k: i, phase: i * 0.3 }));
  S.bruit('or', 9, 0.12, 3);
};
