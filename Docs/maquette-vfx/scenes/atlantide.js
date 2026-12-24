// L'Atlantide (Page VIII du Livre, « Les Petites Annonces ») : une coupe, comme dans un vieux livre de sciences. En haut, l'épaisseur
// des pages du Livre ; une trappe y est ouverte et un escalier de pierre descend dans l'eau tiède. Dessous, la ville engloutie : colonnes
// cassées, une statue sans visage, un coffre ouvert qui luit au fond. Les réponses : l'escalier (plonger) et la serviette posée au bord
// avec ses sandales (rester au bord). Des bulles montent, des poissons passent, la lumière ondule sous la surface.
window.SCENES = window.SCENES || {};
window.SCENES.atlantide = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const PY0 = 402, PY1 = 470, EAU = 522, FOND = 920;   // le dessus des pages, leur dessous, la surface de l'eau, le fond
  const TX0 = 150, TX1 = 300;                           // la trappe
  // l'escalier : des marches de 40 sur 38, de la trappe jusqu'au fond
  const MARCHES = []; for (let k = 0; k < 12; k++) MARCHES.push([TX0 + 20 + k * 40, PY1 + k * 38]);
  S.decor((x, r) => {
    // au-dessus des pages : la pénombre du Livre, un peu de poussière
    P.ciel(x, 0, PY0, [[0, '#c86a48'], [1, '#e8a860']]);
    P.poussiere(x, r, 0, 0, 1920, PY0, 80, '255,230,180', { min: 0.8, max: 2.4 });
    // l'eau : turquoise sous la surface, bleu nuit au fond ; la ville au loin, pâle dans l'eau
    P.ciel(x, PY1, 1080, [[0, '#2c6c80'], [0.08, '#4fc0bc'], [0.45, '#3490a8'], [1, '#22608c']]);
    x.save(); x.globalAlpha = 0.35;
    [[560, 760, 70, 160], [700, 720, 60, 200], [820, 780, 80, 140], [1000, 700, 90, 220], [1180, 760, 70, 160], [1400, 720, 100, 200], [1620, 770, 70, 150]].forEach(q => {
      P.forme(x, r, [[q[0] - q[2] / 2, FOND], [q[0] - q[2] / 2, q[1]], [q[0], q[1] - 40], [q[0] + q[2] / 2, q[1]], [q[0] + q[2] / 2, FOND]], '#8fd0d0', '#4f94ac', 4); });
    x.restore();
    // le fond de sable, des algues
    P.forme(x, r, [[-10, FOND], [400, FOND - 12], [900, FOND + 6], [1930, FOND - 8], [1930, 1090], [-10, 1090]], '#f0d898', '#c89c64', 6);
    for (let i = 0; i < 16; i++) { const ax = 20 + r() * 860, ah = 50 + r() * 90; K.line(x, r, [[ax, FOND + 8], [ax + 12, FOND - ah * 0.4], [ax - 6, FOND - ah * 0.7], [ax + 8, FOND - ah]], 6, '#2f9a68', 3); }
    // la statue sans visage, à gauche, une main levée
    P.ombre(x, 96, FOND + 10, 70, 10, 0.4);
    P.forme(x, r, [[60, FOND], [70, 760], [96, 730], [124, 760], [134, FOND]], '#d8d2bc', '#8a8c88', 5);
    K.blob(x, r, 97, 700, 26, 32, '#e2dcc6', 5);
    P.forme(x, r, [[122, 770], [160, 700], [170, 706], [134, 790]], '#d8d2bc', '#8a8c88', 4);
    P.forme(x, r, [[40, FOND], [156, FOND], [160, FOND + 30], [36, FOND + 30]], '#b9ac8f', '#7a7060', 4);
    // les colonnes cassées : une debout à droite, une couchée au pied de l'escalier
    P.colonne(x, r, 846, 620, FOND, 56, { c0: '#e2dcc6', c1: '#6a7a80', nu: 1 });
    K.shape(x, r, [[818, 620], [832, 602], [846, 620], [860, 596], [874, 620]], '#e2dcc6', 4);
    x.save(); x.translate(600, FOND - 2); x.rotate(-0.04); P.forme(x, r, [[-90, -26], [90, -26], [90, 26], [-90, 26]], '#d8d2bc', '#7a8486', 4); for (let k = 1; k < 4; k++) K.line(x, r, [[-90, -26 + k * 13], [90, -26 + k * 13]], 1.6, C.INK, 0.5); x.restore();
    // le coffre ouvert au fond, plein d'or
    P.ombre(x, 740, FOND + 22, 70, 9, 0.45);
    P.forme(x, r, [[690, 880], [790, 880], [790, 930], [690, 930]], '#8a5a3a', '#4a2e1e', 5);
    P.forme(x, r, [[690, 880], [790, 880], [800, 836], [680, 836]], '#9a6a44', '#5b3f2a', 5);
    [[710, 876], [736, 870], [764, 874], [724, 866], [752, 864]].forEach(q => K.blob(x, r, q[0], q[1], 10, 6, C.YELLOW, 2));
    K.line(x, r, [[690, 904], [790, 904]], 3, C.BRASS, 0.3);
    // à droite, un poulpe installé dans une amphore, et deux poissons qui passent
    P.ombre(x, 1740, FOND + 20, 130, 12, 0.35); P.forme(x, r, [[1690, FOND + 16], [1654, 860], [1662, 780], [1706, 742], [1776, 742], [1820, 780], [1828, 860], [1792, FOND + 16]], '#d8703f', '#9a4034', 7); K.line(x, r, [[1662, 806], [1820, 806]], 8, '#f8d058', 0.6); K.line(x, r, [[1660, 838], [1822, 838]], 5, '#f8d058', 0.6); P.forme(x, r, K.ellipsePts(1742, 676, 58, 76, 28), '#a86ac0', '#6c3c94', 6); P.forme(x, r, K.ellipsePts(1742, 744, 72, 14, 26), '#5a2440', '#5a2440', 5); [1720, 1764].forEach(q => { K.blob(x, r, q, 676, 14, 16, '#fbf6e2', 4); K.line(x, r, [[q - 7, 676], [q + 7, 676]], 6, C.INK, 0); }); [[1700, 742, 1640, 760, 1622, 720], [1782, 742, 1848, 764, 1866, 716], [1716, 744, 1690, 800, 1650, 808]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[2], q[3]], [q[4], q[5]]], 24, C.INK, 0.4); K.line(x, r, [[q[0], q[1]], [q[2], q[3]], [q[4], q[5]]], 14, '#a86ac0', 0.4); });
    [[1660, 552, '#f8d058', 1], [1830, 520, '#e8633f', -1]].forEach(q => { P.forme(x, r, K.ellipsePts(q[0], q[1], 40, 22, 22), q[2], P.mix(q[2], '#5a2440', 0.3), 5); P.forme(x, r, [[q[0] - q[3] * 36, q[1]], [q[0] - q[3] * 66, q[1] - 20], [q[0] - q[3] * 62, q[1] + 20]], q[2], P.mix(q[2], '#5a2440', 0.3), 5); K.blob(x, r, q[0] + q[3] * 20, q[1] - 5, 4, 4, C.INK, 0); });
    // l'ombre de l'escalier sur le sable (l'escalier lui-même est la réponse « plonger », plus bas)
    P.ombre(x, 420, FOND + 6, 240, 14, 0.45, '#0a1a2a');
    // la surface de l'eau, entre les pages et la ville
    P.brume(x, EAU, EAU + 40, '200,250,255', 0.35, 0);
    K.line(x, r, [[-10, EAU], [1930, EAU + 2]], 3, '#e4fbff', 2);
    // les pages : leur épaisseur en feuillets, le dessus crème avec des lignes d'écriture, la trappe découpée dedans
    P.forme(x, r, [[-10, PY0], [1930, PY0], [1930, PY1], [-10, PY1]], '#efe4c8', '#cdbb92', 5);
    x.save(); x.globalAlpha = 0.45; for (let yy = PY0 + 7; yy < PY1 - 3; yy += 6) K.line(x, r, [[-10, yy], [1930, yy + 1]], 1.2, '#8a7a5a', 1); x.restore();
    P.forme(x, r, [[TX0, PY0 - 2], [TX1, PY0 - 2], [TX1, PY1 + 2], [TX0, PY1 + 2]], '#0e1e2c', '#2f8a96', 4);
    // le couvercle de la trappe, ouvert vers la gauche, avec son anneau
    P.forme(x, r, [[TX0, PY0], [TX0 - 30, 300], [TX0 + 110, 300], [TX1, PY0]], '#9a6a44', '#5b3f2a', 5);
    [0.33, 0.66].forEach(t => K.line(x, r, [[TX0 - 30 * (1 - t) + 0, 300 + (PY0 - 300) * t], [TX0 + 110 + (TX1 - TX0 - 110) * t, 300 + (PY0 - 300) * t]], 2.4, C.WOOD2, 0.5));
    K.ring(x, r, TX0 + 60, 336, 12, 9, 7, 5, C.BRASS, 2.5);
    // la lumière : la pénombre du Livre, la trappe qui verse sa lumière dans l'eau, l'or du coffre
    P.lumiere(x, { ombre: '#143c58', force: 0.16, haut: 0.2,
      feux: [{ x: 225, y: 560, r: 420, k: 0.8, c: '200,250,255', a: 0.2 }, { x: 740, y: 870, r: 200, k: 0.8, c: '255,214,110', a: 0.45 }, { x: 1313, y: 560, r: 760, k: 0.7 }, { x: 680, y: 380, r: 300, k: 0.6 }],
      formes: [c => P.poly(c, [[TX0, PY1], [TX1, PY1], [620, 1080], [20, 1080]], 'rgba(255,255,255,0.5)')] });
    P.rayon(x, [[TX0, PY1], [TX1, PY1], [620, 1080], [20, 1080]], '200,250,255', 0.16, 18, [0, PY1, 0, 1080]);
    S.fiche(x);
    S.support(x, r, 'pierre', { fill: '#e6e2cc' });
    P.vignette(x, 0.24, 940, 580, 780, 1380, '16,50,80');
  });
  // la lumière qui ondule sous la surface
  const ondes = k => S.piece('ondes_' + k, 0, EAU, 884, 200, (x, r) => { const rr = K.rnd(30 + k); x.strokeStyle = 'rgba(220,255,255,0.4)'; x.lineWidth = 2.5; for (let i = 0; i < 22; i++) { const px = rr() * 860, py = EAU + 14 + rr() * 170; x.beginPath(); x.moveTo(px, py); x.bezierCurveTo(px + 14, py - 6, px + 30, py + 6, px + 50, py); x.stroke(); } }, { brut: 1 });
  S.calque({ frames: [ondes(0), ondes(1), ondes(2)], durees: [0.6, 0.6, 0.6], alphaMin: 0.4, alphaT: 3 });
  // l'or du coffre qui brille
  S.halo(740, 870, 90, { c: 'or', min: 0.4, T: 1.8 });
  // deux poissons qui passent, des bulles qui montent du coffre
  const poisson = (k, px, py, col) => S.piece('poisson_' + k, px - 60, py - 30, 120, 60, (x, r) => { K.shape(x, r, [[px - 30, py], [px - 10, py - 16], [px + 20, py - 12], [px + 34, py], [px + 20, py + 12], [px - 10, py + 16]], col, 3); K.shape(x, r, [[px - 30, py], [px - 48, py - 14], [px - 44, py], [px - 48, py + 14]], col, 3); K.blob(x, r, px + 20, py - 3, 3, 3, C.INK, 0); });
  S.calque({ frames: [poisson(0, 560, 640, C.ORANGE)], bx: 120, bobT: 9, bob: 8 });
  S.calque({ frames: [poisson(1, 680, 780, C.YELLOW)], bx: -90, bobT: 7, bob: 6, phase: 2 });
  const bulles = S.piece('bulles', 700, 560, 100, 300, (x, r) => { [[730, 840, 6], [752, 780, 4], [726, 720, 7], [760, 660, 5], [738, 600, 4]].forEach(q => { K.blob(x, r, q[0], q[1], q[2], q[2], 'rgba(230,250,255,0.5)', 1.8); }); });
  S.calque({ frames: [bulles], bob: 40, bobT: 4, alphaMin: 0.1, alphaT: 4 });
  // l'escalier : plonger
  const escalier = S.piece('escalier', TX0 - 10, PY0 - 50, 560, FOND - PY0 + 60, (x, r) => {
    // l'escalier de pierre, de la trappe jusqu'au sable : clair au sec, bleui sous l'eau
    const prof = [[TX0, PY1]]; MARCHES.forEach(m => { prof.push([m[0], m[1]]); prof.push([m[0], m[1] + 38]); }); prof.push([MARCHES[11][0] + 40, FOND]); prof.push([TX0 + 40, FOND]); prof.push([TX0, PY1 + 40]);
    K.wobblyPath(x, prof, r, 2.2, true); const g = x.createLinearGradient(0, PY1, 0, FOND); g.addColorStop(0, '#ddd4bc'); g.addColorStop((EAU - PY1) / (FOND - PY1), '#c9c4ae'); g.addColorStop((EAU - PY1) / (FOND - PY1) + 0.02, '#7fa8b0'); g.addColorStop(1, '#3a5a6a'); x.fillStyle = g; x.fill();
    x.lineWidth = 5; x.strokeStyle = C.INK; x.lineJoin = 'round'; x.stroke();
    MARCHES.forEach(m => K.line(x, r, [[m[0] - 40, m[1]], [m[0], m[1]]], 2.4, C.INK, 0.5));
    // un reflet clair sur le nez de chaque marche, et la surface de l'eau qui coupe l'escalier
    MARCHES.forEach((m, k) => { x.save(); x.globalAlpha = m[1] < EAU ? 0.85 : 0.4; K.line(x, r, [[m[0] - 36, m[1] + 4], [m[0] - 4, m[1] + 4]], 4, '#f4fbff', 0.5); x.restore(); });
    x.save(); x.globalAlpha = 0.8; K.line(x, r, [[TX0, EAU], [TX0 + 140, EAU + 1]], 3, '#e4fbff', 1.5); x.restore();
    // la rampe de laiton qui dépasse de la trappe
    K.line(x, r, [[TX0 + 12, PY1 + 40], [TX0 + 12, PY0 - 36], [TX0 + 56, PY0 - 36]], 5, C.BRASS, 0.3);
  });
  S.objet({ option: 0, piece: escalier, tag: [520, 975, 330, 104], son: 'splash' });
  // la serviette pliée au bord, et les sandales : rester au bord
  const serviette = S.piece('serviette', 540, 320, 260, 90, (x, r) => {
    P.ombre(x, 650, PY0 + 2, 110, 8, 0.4);
    P.forme(x, r, [[560, 368], [700, 364], [704, PY0], [556, PY0]], '#e8604a', '#a83a2a', 4);
    [378, 390].forEach(yy => K.line(x, r, [[560, yy], [702, yy - 1]], 3, '#f4f1e6', 0.3));
    [[730, PY0 - 8], [770, PY0 - 6]].forEach(q => { K.blob(x, r, q[0], q[1], 14, 7, C.BLUE, 2.5); K.line(x, r, [[q[0] - 8, q[1] - 2], [q[0], q[1] - 10], [q[0] + 8, q[1] - 2]], 2.4, C.INK, 0.3); });
  });
  S.objet({ option: 1, piece: serviette, tag: [710, 255, 300, 104], son: 'goutte' });
};
