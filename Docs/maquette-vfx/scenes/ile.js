// L'Île Privée (le carnet de vol des puissants, qu'on promet toujours de publier) : un ponton, un jet privé au moteur qui tourne, une petite île
// avec un temple à rayures, trop de caméras. Les deux réponses : le carnet de vol aux noms noircis (le publier) et le plateau du majordome
// avec ses enveloppes (la prendre). Une caméra clignote, le moteur ronfle, les vagues.
window.SCENES = window.SCENES || {};
window.SCENES.ile = S => {
  const { C, K, P } = S;
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    // le soir sur la mer : le soleil se couche juste derrière l'île, la mer le renvoie jusqu'au ponton
    P.ciel(x, 0, 510, [[0, '#3a3a7a'], [0.45, '#b8608a'], [0.8, '#f6a05a'], [1, '#fbe09a']]);
    P.lueur(x, 520, 480, 560, '255,214,130', 0.6); K.blob(x, r, 520, 470, 70, 70, '#fff2c0', 3);
    // (le petit nuage de gauche est retiré : la feuille des PV n'en laissait voir que le ventre, au-dessus de l'avion)
    [[1500, 200, 520, 90], [900, 130, 380, 60]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#f6b48a', 3, { ventre: '120,60,120', ventreA: 0.6 }));
    // la mer
    P.forme(x, r, [[-10, 500], [1930, 500], [1930, 1090], [-10, 1090]], '#4fa8bc', '#24589c', 6);
    x.save(); x.globalCompositeOperation = 'screen'; for (let i = 0; i < 46; i++) { const t = i / 46, wy = 506 + t * t * 520, w = 30 + t * 220 * (0.5 + r()); x.globalAlpha = 0.5 * (1 - t * 0.6); x.fillStyle = '#ffdf9a'; x.fillRect(520 - w / 2 + (r() - 0.5) * 60 * t, wy, w, 2 + t * 4); } x.restore();
    for (let i = 0; i < 22; i++) { const wx = r() * 1900, wy = 540 + r() * 480; K.line(x, r, [[wx, wy], [wx + 26, wy - 6], [wx + 52, wy]], 2, '#bfe6ea', 0.5); }
    // l'île, à contre-jour : son temple à rayures, ses palmiers, ses caméras
    P.forme(x, r, K.ellipsePts(520, 500, 260, 46, 30), '#e2c98a', '#8a6a4a', 5);
    P.forme(x, r, [[470, 404], [590, 404], [590, 480], [470, 480]], '#f1e7cf', '#c9b08a', 4); for (let k = 0; k < 4; k++) S.box(x, r, 476 + k * 30, 410, 490 + k * 30, 478, '#3b6fa8', 0);
    P.forme(x, r, K.ellipsePts(530, 400, 64, 30, 20), '#f0c552', '#b8862a', 4);
    [[380, 470], [660, 466]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[0] + 4, q[1] - 60], [q[0] + 10, q[1] - 110]], 7, '#4a3020', 0.2); [[-70, -20], [-56, 16], [-20, -44], [30, -46], [62, 12], [74, -22]].forEach(f => K.line(x, r, [[q[0] + 10, q[1] - 110], [q[0] + 10 + f[0] * 0.6, q[1] - 122 + f[1] * 0.3], [q[0] + 10 + f[0], q[1] - 110 + f[1] + 26]], 6, '#2a5a3a', 0.4)); });
    [[300, 470], [740, 470]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[0], q[1] - 70]], 4, C.INK, 0.2); S.box(x, r, q[0] - 16, q[1] - 86, q[0] + 18, q[1] - 66, C.NIGHT, 3); });
    // le ponton
    P.ombre(x, 430, 1004, 430, 26, 0.5, '#061a30');
    P.forme(x, r, [[40, 1000], [820, 1000], [760, 700], [100, 700]], '#d9aa6a', '#7a5230', 6);
    for (let k = 0; k < 10; k++) K.line(x, r, [[96 - k * 6, 730 + k * 28], [764 + k * 6, 730 + k * 28]], 2, C.WOOD2, 0.4);
    [[100, 700], [760, 700]].forEach(q => { K.line(x, r, [[q[0], q[1] + 20], [q[0], q[1] - 46]], 12, '#4a3020', 0.2); P.forme(x, r, [[q[0] - 12, q[1] - 78], [q[0] + 12, q[1] - 78], [q[0] + 14, q[1] - 46], [q[0] - 14, q[1] - 46]], '#ffe7a0', '#f0a840', 3); });
    // le jet, moteur qui tourne
    P.forme(x, r, [[40, 360], [420, 330], [470, 350], [420, 380], [60, 392]], '#fbf8f0', '#b9b0c8', 5);
    P.forme(x, r, [[200, 350], [270, 290], [300, 290], [260, 352]], '#ece6dc', '#a8a0b8', 4);
    for (let k = 0; k < 6; k++) K.blob(x, r, 150 + k * 40, 358, 9, 7, '#ffd98a', 2);
    // à droite, le yacht : toutes ses fenêtres sont allumées, tous ses rideaux tirés
    P.ombre(x, 1740, 742, 210, 16, 0.4, '#0c2a4a'); P.forme(x, r, [[1556, 640], [1930, 620], [1930, 736], [1626, 744], [1580, 700]], '#fbf6ec', '#c0a8c8', 8); K.line(x, r, [[1580, 690], [1930, 680]], 11, '#d8483c', 0.5); P.forme(x, r, [[1640, 636], [1666, 560], [1930, 548], [1930, 622]], '#f6ead8', '#c8acc0', 7); P.forme(x, r, [[1716, 556], [1736, 496], [1930, 488], [1930, 548]], '#f6ead8', '#c8acc0', 7);
    [1690, 1746, 1802, 1858].forEach(q => { P.forme(x, r, [[q, 582], [q + 36, 580], [q + 36, 612], [q, 614]], '#f8d058', '#f0a040', 4.5); K.line(x, r, [[q + 18, 582], [q + 18, 612]], 3.5, C.INK, 0.2); }); [1764, 1822, 1880].forEach(q => P.forme(x, r, [[q, 510], [q + 34, 508], [q + 34, 534], [q, 536]], '#f8d058', '#f0a040', 4.5)); K.line(x, r, [[1822, 490], [1822, 414]], 7, C.INK, 0.3); K.shape(x, r, [[1826, 416], [1890, 430], [1826, 448]], '#5a4a9c', 4.5); [[1600, 760], [1700, 778], [1820, 764]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0] + 40, q[1] - 6], [q[0] + 84, q[1]]], 4, '#fbe49a', 0.6));
    // la lumière : le soir violet, le soleil dans le dos de l'île, les deux lanternes du ponton
    P.lumiere(x, { ombre: '#2a1650', force: 0.24, feux: [{ x: 520, y: 470, r: 640, k: 1 }, { x: 100, y: 640, r: 260, k: 0.9, c: '255,200,120', a: 0.35 }, { x: 760, y: 640, r: 260, k: 0.9, c: '255,200,120', a: 0.35 }, { x: 430, y: 880, r: 520, sy: 0.5, k: 0.8 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.24, 940, 580, 780, 1380, '20,8,40');
  });
  S.halo(100, 640, 110, { min: 0.6, T: 2.2 }); S.halo(760, 640, 110, { min: 0.6, T: 2.7, phase: 1 });
  { const reflet = k => S.piece('reflet_' + k, 300, 500, 440, 200, (x, r) => { const rr = K.rnd(30 + k); x.fillStyle = 'rgba(255,226,150,0.6)'; for (let i = 0; i < 16; i++) { const t = rr(), w = 20 + t * 110; x.fillRect(520 - w / 2 + (rr() - 0.5) * 50, 510 + t * 180, w, 2 + t * 3); } }, { brut: 1 }); S.calque({ frames: [reflet(0), reflet(1), reflet(2)], durees: [0.5, 0.5, 0.5], alphaMin: 0.5, alphaT: 2 }); }
  // la caméra : sa petite lumière rouge clignote
  const led = S.piece('voyant', 726, 386, 30, 30, (x, r) => K.blob(x, r, 741, 401, 6, 6, '#ff3b2a', 0));
  S.calque({ frames: [led, ''], durees: [0.5, 0.9] });
  // le carnet de vol, ouvert, les noms noircis
  const log = S.piece('carnet', 90, 670, 330, 200, (x, r) => {
    K.shape(x, r, [[100, 690], [410, 680], [414, 850], [104, 860]], '#f6efdc', 5); K.line(x, r, [[256, 686], [258, 856]], 2, C.INK, 0.4);
    S.text(x, 'MANIFESTE', 180, 708, 12, C.RED, { spacing: 1 }); S.text(x, 'DE VOL', 330, 704, 12, C.RED, { spacing: 1 });
    for (let k = 0; k < 6; k++) { x.fillStyle = C.INK; x.fillRect(122 + (k % 2) * 10, 730 + k * 20, 100 - (k % 3) * 18, 11); x.fillRect(276, 730 + k * 20, 110 - (k % 2) * 30, 11); }
  });
  S.objet({ option: 0, piece: log, tag: [230, 930, 330, 118], son: 'feuilles' });
  // le plateau du majordome et ses enveloppes épaisses
  const tray = S.piece('enveloppes', 470, 660, 330, 200, (x, r) => {
    K.blob(x, r, 636, 790, 150, 30, '#c9ccd0', 5); K.blob(x, r, 636, 786, 130, 20, '#e2e4e6', 2);
    [[580, 760, -0.12], [640, 754, 0.05], [700, 762, 0.14]].forEach(q => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); S.box(x, r, -42, -26, 42, 26, '#eadcb6', 4); K.line(x, r, [[-42, -26], [0, 2], [42, -26]], 2, C.INK, 0.3); K.blob(x, r, 0, 2, 9, 9, C.RED, 2); x.restore(); });
    // le gant blanc du majordome
    K.blob(x, r, 770, 790, 30, 22, '#ffffff', 4); K.line(x, r, [[796, 794], [800, 852]], 22, C.NIGHT, 0.2);
  });
  S.objet({ option: 1, piece: tray, tag: [640, 930, 330, 118], son: 'or' });
  S.bruit('ronflement', 5, 0.18, 0);
  S.bruit('splash', 7.5, 0.15, 3);
};
