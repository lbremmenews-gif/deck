// Le Chantier des Pyramides (« ce sont les extraterrestres qui les ont bâties ») : une pyramide aux trois quarts finie, des grues en forme de
// soucoupe, un contremaître à antennes qui regarde sa montre. Les réponses : un bloc de pierre sur son traîneau (porter une pierre) et une
// chaise longue sous un parasol (regarder). Les soucoupes flottent et bourdonnent.
window.SCENES = window.SCENES || {};
window.SCENES.pyramides = S => {
  const { C, K, P } = S;
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    // le désert à midi : un ciel blanc de chaleur, des dunes, deux autres pyramides finies au loin, et le chantier
    P.ciel(x, 0, 710, [[0, '#e0a050'], [0.5, '#f6d08a'], [1, '#fbeecb']]);
    P.lueur(x, 790, 250, 600, '255,250,220', 0.7); K.rays(x, r, 790, 250, 62, 80, 104, 16, '#f6c542', '#e8842c', 3); K.blob(x, r, 790, 250, 54, 54, '#fff2b0', 4);
    [[1560, 700, 300, 220], [1230, 700, 200, 150], [60, 700, 220, 150]].forEach(q => { P.forme(x, r, [[q[0] - q[2] / 2, q[1]], [q[0], q[1] - q[3]], [q[0] + q[2] / 2, q[1]]], '#e6c48a', '#d0a868', 3); x.save(); x.globalAlpha = 0.25; P.poly(x, [[q[0], q[1] - q[3]], [q[0] + q[2] / 2, q[1]], [q[0] + q[2] * 0.15, q[1]]], '#7a4a2a'); x.restore(); });
    P.brume(x, 520, 710, '255,240,200', 0, 0.55);
    P.collines(x, r, 706, 50, [0.4, 0.8, 0.3, 0.6, 1, 0.5, 0.7, 0.3, 0.6], '#f0cc80', '#dcae5e', 3.5, 760);
    P.forme(x, r, [[-10, 700], [600, 680], [1930, 700], [1930, 1090], [-10, 1090]], '#f0d088', '#b0763a', 6);
    for (let i = 0; i < 24; i++) { const sx = r() * 1900, sy = 740 + r() * 320; x.save(); x.globalAlpha = 0.5; K.line(x, r, [[sx, sy], [sx + 40 + r() * 80, sy - 3 + r() * 6]], 1.6, '#b0763a', 1.5); x.restore(); }
    // la pyramide sans sa pointe : une face au soleil, une face à l'ombre, un échafaudage
    P.ombre(x, 560, 712, 330, 22, 0.4, '#7a4a2a');
    P.forme(x, r, [[180, 700], [380, 400], [520, 400], [720, 700]], '#f0cc80', '#c9984e', 7);
    x.save(); x.globalAlpha = 0.28; P.poly(x, [[450, 400], [520, 400], [720, 700], [520, 700]], '#6a3a1a'); x.restore();
    for (let k = 1; k < 7; k++) K.line(x, r, [[380 - k * 28.5, 400 + k * 43], [520 + k * 28.5, 400 + k * 43]], 2, '#b08a46', 0.5);
    for (let k = 0; k < 7; k++) for (let i = 0; i < 4 + k; i++) { const yy = 400 + k * 43, x0 = 380 - k * 28.5, w = (140 + k * 57) / (4 + k); K.line(x, r, [[x0 + i * w + (k % 2) * w / 2, yy], [x0 + i * w + (k % 2) * w / 2, yy + 43]], 1.4, '#b08a46', 0.3); }
    K.line(x, r, [[380, 400], [520, 400]], 4, C.INK, 0.2);
    [[200, 700, 300, 520], [240, 700, 340, 520]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 4, '#7a5a3a', 0.3)); [0, 1, 2].forEach(k => K.line(x, r, [[214 + k * 34, 676 - k * 60], [256 + k * 34, 676 - k * 60]], 4, '#7a5a3a', 0.2));
    // le contremaître à antennes
    P.ombre(x, 810, 684, 60, 8, 0.45, '#7a4a2a');
    P.forme(x, r, K.ellipsePts(790, 620, 28, 60, 20), '#b4c8aa', '#6a8a66', 5); P.forme(x, r, K.ellipsePts(790, 540, 30, 30, 20), '#b4c8aa', '#7a9a76', 5);
    K.blob(x, r, 780, 536, 8, 10, C.INK, 0); K.blob(x, r, 800, 536, 8, 10, C.INK, 0); K.blob(x, r, 778, 532, 2.5, 3, '#ffffff', 0); K.blob(x, r, 798, 532, 2.5, 3, '#ffffff', 0);
    [[778, 512, 766, 480], [802, 512, 814, 480]].forEach(l => { K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 2, C.INK, 0.2); K.blob(x, r, l[2], l[3], 5, 5, C.RED, 0); });
    K.blob(x, r, 818, 610, 8, 8, '#f1e7cf', 2);
    // à droite, la livraison : une soucoupe pose un bloc, un chameau casqué vérifie le bon
    P.poly(x, [[1690, 296], [1810, 296], [1862, 560], [1638, 560]], 'rgba(255,244,150,.6)'); P.forme(x, r, K.ellipsePts(1750, 236, 62, 54, 26), '#a8e4e8', '#5aa8c8', 6); K.blob(x, r, 1750, 232, 17, 22, '#8cc488', 4); [1743, 1757].forEach(q => K.blob(x, r, q, 228, 4, 6, C.INK, 0)); P.forme(x, r, K.ellipsePts(1750, 272, 158, 38, 34), '#e4e0ec', '#8c84a8', 7); [-104, -52, 0, 52, 104].forEach((d, i) => K.blob(x, r, 1750 + d, 280 - Math.abs(d) * 0.05, 11, 9, ['#e2503c', '#f8d058'][i % 2], 4));
    P.forme(x, r, [[1680, 452], [1820, 446], [1824, 544], [1684, 550]], '#fbe0a0', '#c8984c', 7); P.poly(x, [[1790, 448], [1820, 446], [1824, 544], [1794, 546]], 'rgba(130,70,60,.25)'); [[1660, 480], [1844, 500], [1650, 420], [1850, 400]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0], q[1] + 22]], 4, '#fbf6d0', 0.3));
    P.ombre(x, 1744, 946, 190, 14, 0.4, '#7a4a2a'); [[1672, 800, 1664, 936], [1706, 806, 1710, 936], [1800, 806, 1796, 936], [1836, 800, 1846, 936]].forEach(l => { K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 27, C.INK, 0.3); K.line(x, r, [[l[0], l[1]], [l[2], l[3] - 7]], 16, '#d89454', 0.3); });
    P.forme(x, r, [[1646, 806], [1650, 744], [1700, 724], [1724, 664], [1756, 654], [1786, 676], [1804, 726], [1856, 748], [1864, 806], [1800, 838], [1700, 838]], '#ecb06c', '#c07c48', 7); P.forme(x, r, [[1700, 724], [1808, 726], [1820, 790], [1690, 790]], '#d8483c', '#8a2834', 5); [1716, 1744, 1772, 1798].forEach(q => K.shape(x, r, [[q - 9, 760], [q, 744], [q + 9, 760], [q, 776]], '#f8d058', 3));
    P.forme(x, r, [[1652, 802], [1610, 776], [1592, 690], [1616, 646], [1642, 650], [1636, 700], [1660, 744]], '#ecb06c', '#c88850', 7); P.forme(x, r, [[1642, 660], [1606, 684], [1556, 680], [1548, 650], [1590, 622], [1636, 618]], '#ecb06c', '#d09058', 6); K.blob(x, r, 1606, 642, 7, 8, '#fff', 3); K.blob(x, r, 1604, 642, 3.5, 4.5, C.INK, 0); K.line(x, r, [[1554, 666], [1590, 668]], 4, C.INK, 0.4); { const d = []; for (let i = 0; i <= 10; i++) { const a = Math.PI - i / 10 * Math.PI; d.push([1624 + Math.cos(a) * 36, 622 - Math.sin(a) * 36]); } P.forme(x, r, d, '#f8d058', '#e09a30', 5); } K.line(x, r, [[1572, 624], [1668, 620]], 11, C.INK, 0.3); K.line(x, r, [[1576, 624], [1664, 620]], 5, '#f8d058', 0.3);
    // la lumière : tout est blanc de soleil, les ombres sont courtes et mauves
    P.lumiere(x, { ombre: '#6a3a5a', force: 0.14, feux: [{ x: 790, y: 250, r: 700, k: 1 }, { x: 450, y: 700, r: 640, k: 0.9 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'pierre', { fill: '#efe2c0' });
    P.vignette(x, 0.4, 760, 560, 720, 1350, '70,30,20');
  });
  S.partage('scene_rais', 790 - 420, 250 - 420, 840, 840, { alphaMin: 0.3, alphaT: 5, rot: 8, rotT: 30 });
  { const chaleur = k => S.piece('chaleur_' + k, 0, 640, 880, 90, (x, r) => { const rr = K.rnd(60 + k); x.strokeStyle = 'rgba(255,250,230,0.5)'; x.lineWidth = 2; for (let i = 0; i < 9; i++) { const px = rr() * 800, py = 660 + rr() * 50; x.beginPath(); x.moveTo(px, py); x.bezierCurveTo(px + 20, py - 6, px + 40, py + 6, px + 70, py); x.stroke(); } }, { brut: 1 }); S.calque({ frames: [chaleur(0), chaleur(1)], durees: [0.4, 0.4], alphaMin: 0.3, alphaT: 2 }); }
  // une soucoupe-grue qui flotte au-dessus, son câble pend vers la pointe manquante
  const crane = S.piece('soucoupe', 300, 276, 300, 140, (x, r) => {
    K.blob(x, r, 450, 330, 120, 22, '#c9ccd0', 5); K.blob(x, r, 450, 316, 50, 26, '#a9cbe0', 4);
    K.line(x, r, [[450, 350], [450, 400]], 2, C.INK, 0.3); K.blob(x, r, 450, 400, 6, 6, C.INK, 0);
    [380, 420, 480, 520].forEach(px => K.blob(x, r, px, 340, 5, 4, '#ffe48a', 0));
  });
  S.calque({ frames: [crane], bob: 10, bobT: 3.2, bx: 14, sons: ['ovni'], durees: [6], volume: 0.12 });
  // le bloc de pierre sur son traîneau : porter une pierre
  const block = S.piece('bloc', 80, 720, 300, 170, (x, r) => { S.box(x, r, 120, 740, 330, 840, '#d8b46a', 6); K.line(x, r, [[100, 860], [350, 856]], 8, C.WOOD, 0.2); K.line(x, r, [[350, 856], [380, 830]], 6, C.WOOD, 0.2); K.line(x, r, [[160, 760], [200, 820]], 1.4, '#b08a46', 0.5); });
  S.objet({ option: 0, piece: block, tag: [230, 950, 330, 110], son: 'gros_coup' });
  // la chaise longue et son parasol : regarder
  const chair = S.piece('chaise_longue', 500, 600, 330, 280, (x, r) => {
    K.line(x, r, [[520, 860], [600, 790], [760, 790], [790, 860]], 5, C.WOOD, 0.2); K.shape(x, r, [[600, 790], [760, 790], [740, 800], [596, 802]], '#e0a0b0', 3); K.line(x, r, [[600, 790], [560, 740]], 5, C.WOOD, 0.2);
    K.line(x, r, [[700, 860], [700, 640]], 4, C.INK, 0.2); K.shape(x, r, [[580, 680], [700, 610], [820, 680]], '#e8842c', 4);
  });
  S.objet({ option: 1, piece: chair, tag: [640, 950, 330, 110], son: 'souffle' });
};
