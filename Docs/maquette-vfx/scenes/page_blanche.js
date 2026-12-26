// La Page Blanche (Page XII du Livre, « La Dernière Page ») : un bureau de bois la nuit, une bougie, et une grande page toute blanche
// posée dessus, qui luit un peu. Les réponses sont sur la page : le crayon qui tremble (écrire un nom), une porte esquissée au crayon,
// entrouverte (dessiner une porte), et la gomme (ne rien écrire).
window.SCENES = window.SCENES || {};
window.SCENES.page_blanche = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const PAGE = [[150, 436], [806, 424], [868, 902], [60, 914]];
  S.decor((x, r) => {
    // le mur du fond, sombre, et le bord du bureau
    P.ciel(x, 0, 400, [[0, '#2f6a78'], [1, '#4f9a90']]);
    // derrière le bureau : la bibliothèque, tous ses livres bien rangés (sauf celui-ci)
    { const cs = ['#d8483c', '#e8b040', '#3a78b8', '#f0e0c0', '#7a5ab0', '#3a9a78']; [170, 366].forEach((y, j) => { let q = -6; let k = j; while (q < 1920) { const w = 24 + r() * 26, h = 96 + r() * 46; if (r() < 0.07) { q += 40; continue; } const c = cs[k++ % 6]; P.forme(x, r, [[q, y], [q, y - h], [q + w, y - h], [q + w, y]], c, P.mix(c, '#2a1838', 0.35), 4.5); K.line(x, r, [[q + 5, y - h + 18], [q + w - 5, y - h + 18]], 3, '#fbf0d8', 0.2); q += w + 2; } P.forme(x, r, [[-10, y], [1930, y], [1930, y + 18], [-10, y + 18]], '#c07a48', '#7a4434', 5); }); }
    P.poussiere(x, r, 0, 0, 1920, 400, 60, '255,220,170', { min: 0.8, max: 2.2 });
    P.plancher(x, r, 380, 1080, 460, { c0: '#b06c40', c1: '#d8935a', n: 10, vy: 120, large: 3000, air: '90,40,40', airA: 0.15 });
    // l'encrier et sa plume, à droite ; un rond de tasse
    K.shape(x, r, K.ellipsePts(1660, 990, 74, 24, 30), null, 5); P.ombre(x, 1750, 800, 130, 18, 0.45); P.forme(x, r, [[1660, 792], [1650, 690], [1690, 652], [1810, 652], [1850, 690], [1840, 792]], '#3a5aa8', '#243a78', 7); P.forme(x, r, K.ellipsePts(1750, 648, 58, 15, 26), '#1c2448', '#10142c', 5); K.line(x, r, [[1762, 650], [1836, 440]], 8, C.INK, 0.3); P.forme(x, r, [[1800, 540], [1812, 440], [1860, 330], [1886, 300], [1894, 400], [1868, 480], [1826, 548]], '#fbf0d8', '#e0b0a0', 6); K.line(x, r, [[1812, 536], [1876, 330]], 4, C.INK, 0.4); K.shape(x, r, [[1716, 712], [1784, 712], [1784, 756], [1716, 756]], '#fbf0d8', 4); K.almond(x, r, 1750, 734, 18, 9, C.RED, 0, 0, 1);
    K.line(x, r, [[-10, 380], [1930, 380]], 6, C.INK, 1.5);
    // la bougie, derrière le coin de la page
    P.ombre(x, 820, 402, 40, 8, 0.5);
    K.blob(x, r, 820, 400, 34, 10, '#c9a04a', 3.5);
    P.bougie(x, r, 820, 396, 70, 26, '#f1e7cf');
    // la page : un grand feuillet blanc, un peu gondolé, ses marges à peine marquées
    P.portee(x, c => P.poly(c, PAGE, '#000'), 10, 16, 12, 0.45);
    P.forme(x, r, PAGE, '#fdfaf0', '#ece4d0', 5, [0, 424, 0, 914]);
    x.save(); x.globalAlpha = 0.18; K.line(x, r, [[214, 450], [150, 900]], 2, C.RED, 1); K.line(x, r, [[140, 492], [810, 482]], 1.6, C.BLUE, 1); x.restore();
    // la lumière : la bougie, et la page qui renvoie sa clarté
    P.lumiere(x, { ombre: '#4a2434', force: 0.22, haut: 0.1,
      feux: [{ x: 820, y: 330, r: 640, k: 0.95, c: '255,200,120', a: 0.3 }, { x: 460, y: 670, r: 640, sy: 0.6, k: 1 }, { x: 460, y: 670, r: 360, sy: 0.6, k: 1 }, { x: 1313, y: 560, r: 760, k: 0.75 }] });
    S.fiche(x);
    S.support(x, r, 'feuille', { fill: '#f4ecd8' });
    P.vignette(x, 0.24, 900, 600, 780, 1380, '70,30,40');
  });
  S.flamme(820, 328, 58, { k: 2 });
  S.halo(820, 318, 120, { c: 'feu', min: 0.55, T: 1.4 });
  S.partage('scene_poudre', 540, 140, 340, 340, { alphaMin: 0.25, alphaT: 4, rot: 8, rotT: 24 });   // la poussière reste à gauche du texte (x 884)
  // la page respire, très doucement (jamais un éclair)
  S.halo(460, 670, 300, { c: 'blanc', min: 0.35, T: 5, sy: 0.6 });
  // la porte esquissée au crayon, entrouverte, un filet de lumière dans la fente : dessiner une porte
  const porte = S.piece('porte', 170, 470, 200, 260, (x, r) => {
    const g = '#3e3a36';
    x.save(); x.globalAlpha = 0.9;
    K.line(x, r, [[200, 712], [204, 500], [334, 496], [338, 708]], 3.4, g, 2.5);
    K.line(x, r, [[214, 708], [216, 512], [300, 528], [300, 716]], 2.8, g, 2.5);
    K.blob(x, r, 288, 620, 5, 5, null, 0); K.line(x, r, [[284, 620], [292, 620]], 3, g, 0.5);
    for (let i = 0; i < 9; i++) K.line(x, r, [[222 + i * 8, 700 - i * 2], [236 + i * 8, 690 - i * 2]], 1.2, g, 0.5);
    x.restore();
    x.save(); x.globalAlpha = 0.8; K.line(x, r, [[302, 530], [304, 712]], 4, '#f3c25a', 1); P.halo(x, 314, 620, 60, '255,214,130', 0.45, 2.4); x.restore();
  });
  S.objet({ option: 1, piece: porte, tag: [160, 965, 265, 110], son: 'toc' });
  // le crayon posé en travers de la page, qui tremble un peu : écrire un nom
  const crayon = S.piece('crayon', 380, 600, 320, 190, (x, r) => {
    P.ombre(x, 540, 724, 150, 12, 0.3);
    x.save(); x.translate(540, 690); x.rotate(-0.42);
    P.forme(x, r, [[-120, -11], [100, -11], [100, 11], [-120, 11]], '#f0c24a', '#c8902a', 4);
    K.line(x, r, [[-118, 0], [98, 0]], 1.6, '#a87020', 0.5);
    K.shape(x, r, [[-120, -11], [-152, 0], [-120, 11]], '#e8c89a', 3.5); K.shape(x, r, [[-142, -4], [-154, 0], [-142, 4]], C.INK, 0);
    P.forme(x, r, [[100, -11], [122, -11], [122, 11], [100, 11]], '#3a3a44', '#22222a', 3.5);
    x.restore();
    // la première lettre, à peine commencée
    x.save(); x.globalAlpha = 0.7; K.line(x, r, [[408, 770], [418, 736], [430, 770]], 2.6, '#4a4640', 1); x.restore();
  });
  S.objet({ option: 0, piece: crayon, tag: [445, 965, 265, 110], son: 'plume', bob: 1.5, bobT: 0.35 });
  // la gomme, sur le coin de la page : ne rien écrire
  const gomme = S.piece('gomme', 640, 760, 180, 110, (x, r) => {
    P.ombre(x, 732, 846, 70, 9, 0.35);
    P.forme(x, r, [[670, 790], [780, 780], [792, 834], [680, 844]], '#f0a8b4', '#c87888', 4);
    P.forme(x, r, [[670, 790], [780, 780], [784, 796], [672, 806]], '#f8c8d0', null, 0);
    S.text(x, 'GOMME', 730, 816, 15, '#7a3a4a', { spacing: 2, rot: -0.08 });
    [[650, 862], [668, 856], [800, 852]].forEach(q => K.blob(x, r, q[0], q[1], 4, 2, '#e8a0ac', 1.2));
  });
  S.objet({ option: 2, piece: gomme, tag: [730, 965, 265, 110], son: 'feuilles' });
};
