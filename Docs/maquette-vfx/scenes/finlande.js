// La Finlande n'existe pas : une agence de voyages. Au mur, la carte du Nord où la Finlande a été découpée aux ciseaux.
// Sur le comptoir : la maquette du ferry (monter à bord) et la caisse des remboursements (se faire rembourser).
window.SCENES = window.SCENES || {};
window.SCENES.finlande = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  S.decor((x, r) => {
    // le mur : un papier peint orangé à rayures, une plinthe
    P.mur(x, r, 0, 0, 1920, 760, { c0: '#f0b86c', c1: '#d88850', clair: '#f0d09a', sombre: '#7a4e28' });
    for (let i = 0; i < 30; i++) { x.save(); x.globalAlpha = 0.14; x.fillStyle = '#7a3a1c'; x.fillRect(i * 66, 0, 24, 760); x.restore(); }
    // la carte du Nord : la mer, la Norvège et la Suède, et un trou à la place de la Finlande
    S.drop(x, 90, 318, 572, 564, 0.45, 12);
    x.save(); x.translate(90, 318); x.scale(0.72, 0.72); x.translate(-90, -318);
    P.forme(x, r, [[90, 318], [760, 314], [764, 656], [92, 660]], '#b8d4d8', '#7fa8b4', 6);
    P.forme(x, r, [[230, 640], [210, 560], [250, 470], [330, 390], [430, 340], [470, 350], [400, 420], [350, 500], [330, 580], [300, 644]], '#e6d7a8', '#c9b47a', 3.5);
    P.forme(x, r, [[330, 644], [350, 560], [380, 470], [440, 400], [500, 366], [520, 420], [480, 500], [470, 580], [430, 650]], '#d8c88a', '#b8a060', 3.5);
    P.forme(x, r, [[690, 650], [640, 560], [680, 470], [660, 380], [760, 340], [762, 654]], '#d0b890', '#a88a5a', 3.5);
    S.text(x, 'NORVÈGE', 286, 560, 13, C.INK, { rot: -1.1, spacing: 1 }); S.text(x, 'SUÈDE', 424, 540, 13, C.INK, { rot: -1.2, spacing: 1 });
    const TROU = [[540, 640], [520, 560], [548, 480], [530, 400], [570, 350], [620, 372], [640, 450], [626, 540], [650, 610], [600, 650]];
    P.dans(x, r, TROU, 0, () => { P.ciel(x, 340, 660, [[0, '#8a5a30'], [1, '#6a4020']], 500, 680); for (let i = 7; i < 11; i++) { x.fillStyle = 'rgba(60,24,10,0.3)'; x.fillRect(i * 66, 330, 24, 340); } });
    x.save(); x.setLineDash([9, 7]); x.strokeStyle = C.RED; x.lineWidth = 3; x.beginPath(); TROU.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.closePath(); x.stroke(); x.restore();
    K.line(x, r, [[650, 400], [700, 440]], 2.2, C.RED, 0.3); S.text(x, 'ICI :', 700, 458, 18, C.RED, { spacing: 1 }); S.text(x, 'RIEN', 700, 480, 18, C.RED, { spacing: 1 });
    // les ciseaux, pendus à leur ficelle
    K.line(x, r, [[600, 314], [588, 372]], 2, C.INK, 0.4); K.blob(x, r, 580, 382, 8, 10, null, 3); K.blob(x, r, 598, 384, 8, 10, null, 3); K.line(x, r, [[584, 392], [600, 430]], 3, '#8d88a8', 0.2); K.line(x, r, [[596, 394], [578, 430]], 3, '#8d88a8', 0.2);
    x.restore();
    // les pendules : Oslo donne l'heure, Helsinki n'a pas d'aiguilles
    [[650, 'OSLO', 1], [780, 'HELSINKI', 0]].forEach(q => { S.drop(x, q[0] - 50, 370, q[0] + 50, 470, 0.4, 8); P.forme(x, r, K.ellipsePts(q[0], 420, 50, 50, 24), '#fbf6ea', '#d8cfc0', 5);
      for (let k = 0; k < 12; k++) { const a = k * Math.PI / 6; K.line(x, r, [[q[0] + Math.cos(a) * 38, 420 + Math.sin(a) * 38], [q[0] + Math.cos(a) * 44, 420 + Math.sin(a) * 44]], 2, C.INK, 0); }
      if (q[2]) { K.line(x, r, [[q[0], 420], [q[0] + 16, 400]], 4, C.INK, 0.1); K.line(x, r, [[q[0], 420], [q[0] - 6, 388]], 2.5, C.INK, 0.1); } else S.text(x, '?', q[0], 424, 34, C.RED);
      K.blob(x, r, q[0], 420, 4, 4, C.INK, 0);
      P.forme(x, r, [[q[0] - 56, 486], [q[0] + 56, 484], [q[0] + 56, 514], [q[0] - 56, 516]], '#f5ecd6', '#dccba4', 3); S.text(x, q[1], q[0], 500, 15, C.INK, { spacing: 1, max: 100 }); });
    // l'affiche
    S.drop(x, 520, 60, 860, 290, 0.45, 10);
    P.forme(x, r, [[520, 62], [860, 58], [862, 286], [522, 290]], '#f5ecd6', '#e0cfa4', 5);
    S.text(x, 'LA FINLANDE', 691, 108, 28, C.RED, { max: 300, spacing: 1 }); S.text(x, "N'EXISTE PAS", 691, 148, 28, C.RED, { max: 300, spacing: 1 });
    S.text(x, 'Départs tous les jours.', 691, 206, 17, C.INK, { italic: 1, max: 300 }); S.text(x, 'Retours garantis.', 691, 236, 17, C.INK, { italic: 1, max: 300 });
    // le sol et le comptoir
    P.dallage(x, r, 760, 1080, 440, { c0: '#f6e4bc', c1: '#a8503c', n: 16, rows: 4 });
    P.ombre(x, 450, 1010, 470, 22, 0.5);
    P.forme(x, r, [[20, 742], [870, 742], [870, 1000], [20, 1000]], '#d08c50', '#8a5038', 7);
    P.forme(x, r, [[0, 716], [884, 716], [884, 748], [0, 748]], '#d8a868', '#8a5a30', 5);
    [[60, 780, 400, 970], [460, 780, 830, 970]].forEach(q => S.box(x, r, q[0], q[1], q[2], q[3], null, 2.5));
    // des dépliants en éventail
    [[-0.3, '#d8402c'], [-0.1, '#3566b8'], [0.12, '#f2c63a']].forEach((q, i) => { x.save(); x.translate(460, 716); x.rotate(q[0]); P.forme(x, r, [[-22, -70], [22, -70], [22, 0], [-22, 0]], q[1], P.mix(q[1], '#1c1024', 0.3), 3); x.restore(); });
    // à droite, les valises de ceux qui ne sont jamais partis, et la plante de l'agence
    P.ombre(x, 1744, 990, 200, 18, 0.5); P.forme(x, r, [[1812, 980], [1800, 860], [1912, 860], [1900, 980]], '#3a78b8', '#24508c', 7); [[-1.9, 230], [-1.45, 260], [-1.0, 220], [-2.35, 200], [-0.62, 160]].forEach(q => { const a = 1856, b = 866, c = Math.cos(q[0]), d = Math.sin(q[0]), l = q[1]; P.forme(x, r, [[a, b], [a + c * l * 0.4 - d * 28, b + d * l * 0.5 + c * 28], [a + c * l, b + d * l], [a + c * l * 0.4 + d * 28, b + d * l * 0.5 - c * 28]], '#4fa868', '#2c7054', 6); K.line(x, r, [[a, b], [a + c * l * 0.9, b + d * l * 0.9]], 3.5, C.INK, 0.4); });
    [[1580, 860, 1790, 984, '#d8483c'], [1600, 756, 1776, 858, '#e8b040'], [1618, 678, 1756, 754, '#4f9a90']].forEach((q, i) => { P.forme(x, r, [[q[0], q[1]], [q[2], q[1]], [q[2], q[3]], [q[0], q[3]]], q[4], P.mix(q[4], '#3a1838', 0.4), 7); const m = (q[0] + q[2]) / 2; K.line(x, r, [[m - 26, q[1]], [m - 22, q[1] - 15], [m + 22, q[1] - 15], [m + 26, q[1]]], i === 2 ? 7 : 0.01, C.INK, 0.3); [0.2, 0.8].forEach(t => K.line(x, r, [[q[0] + (q[2] - q[0]) * t, q[1] + 3], [q[0] + (q[2] - q[0]) * t, q[3] - 3]], 6, '#fbf0d8', 0.3)); }); K.blob(x, r, 1660, 924, 19, 19, '#fbf0d8', 4); K.shape(x, r, [[1702, 896], [1738, 890], [1744, 920], [1706, 926]], '#8cc8e0', 4);
    P.forme(x, r, [[1590, 150], [1890, 146], [1892, 420], [1592, 424]], '#f0dcb0', '#c89a64', 7); P.dans(x, r, [[1614, 172], [1866, 168], [1868, 398], [1616, 402]], 5, () => { P.ciel(x, 160, 410, [[0, '#7ac8e0'], [0.6, '#d8f0d8'], [0.601, '#3f98b8'], [1, '#2c6c9c']], 1600, 1880); P.forme(x, r, [[1660, 330], [1820, 324], [1798, 364], [1680, 368]], '#d8483c', '#8a2834', 5); P.forme(x, r, [[1690, 328], [1690, 292], [1790, 290], [1790, 324]], '#fbf6ec', '#d0c0c0', 5); P.forme(x, r, [[1726, 292], [1728, 256], [1756, 256], [1758, 290]], '#e8b040', '#b87a34', 5); }); K.line(x, r, [[1741, 170], [1741, 400]], 7, C.INK, 0.4);
    // la lumière : une lampe d'agence, chaude
    P.lumiere(x, { ombre: '#4c2815', force: 0.24, flou: 40,
      feux: [{ x: 430, y: 480, r: 620, k: 1, c: '255,220,160', a: 0.12 }, { x: 690, y: 170, r: 300, k: 0.9 }, { x: 440, y: 860, r: 600, sy: 0.4, k: 0.8 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'panneau');
    P.vignette(x, 0.24, 940, 580, 780, 1380, '24,10,4');
  });
  // la maquette du ferry, sur son socle : sa cheminée fume
  const ferry = S.piece('ferry', 70, 540, 340, 180, (x, r) => {
    P.forme(x, r, [[130, 700], [350, 700], [340, 716], [140, 716]], '#5b3f2a', '#2c1c14', 3);
    P.forme(x, r, [[90, 640], [394, 640], [360, 700], [120, 700]], '#f5f0e2', '#b8b4c0', 5);
    x.save(); x.globalAlpha = 0.9; K.line(x, r, [[100, 664], [382, 664]], 7, C.RED, 0.3); x.restore();
    P.forme(x, r, [[150, 600], [330, 600], [340, 640], [140, 640]], '#fbf6ea', '#cfc8d0', 4);
    for (let k = 0; k < 6; k++) K.blob(x, r, 166 + k * 30, 620, 6, 6, '#3566b8', 2);
    P.forme(x, r, [[226, 556], [262, 556], [266, 600], [222, 600]], '#d8402c', '#8a2420', 4); K.line(x, r, [[224, 568], [264, 568]], 5, C.INK, 0.2);
    K.line(x, r, [[350, 640], [372, 590]], 2.5, C.INK, 0.3); K.shape(x, r, [[372, 590], [396, 596], [372, 604]], '#3566b8', 2);
  });
  S.objet({ option: 0, piece: ferry, tag: [230, 860, 330, 122], bob: 2, bobT: 3, son: 'splash' });
  const fumee = k => S.piece('fumee_' + k, 200, 470, 120, 90, (x, r) => { x.globalAlpha = 0.8; [[244, 540, 12], [256 + k * 8, 516, 15], [272 + k * 14, 492, 18]].slice(0, 2 + k).forEach(q => K.blob(x, r, q[0], q[1], q[2], q[2] * 0.8, '#f1ead7', 2.5)); });
  S.calque({ frames: [fumee(0), fumee(1), ''], durees: [0.7, 0.9, 1.1], bob: -4, bobT: 2.7, devant: true });
  // la caisse des remboursements, sa sonnette et son tiroir
  const caisse = S.piece('caisse', 540, 520, 290, 200, (x, r) => {
    P.forme(x, r, [[570, 620], [800, 620], [812, 716], [558, 716]], '#6a7a6a', '#2c3a34', 6);
    P.forme(x, r, [[600, 560], [770, 560], [790, 620], [580, 620]], '#8a9a86', '#4a5a50', 5);
    P.forme(x, r, [[620, 572], [750, 572], [760, 606], [612, 606]], '#1c2a22', '#0c1410', 3); S.text(x, '+ 35', 686, 590, 22, '#9af0a0', { spacing: 2 });
    for (let k = 0; k < 8; k++) K.blob(x, r, 600 + (k % 4) * 30, 646 + Math.floor(k / 4) * 24, 9, 7, '#f1ead7', 2.5);
    P.forme(x, r, [[720, 640], [800, 640], [804, 688], [716, 688]], '#d9a531', '#8a6420', 3); K.blob(x, r, 760, 664, 7, 5, C.INK, 0);
    P.forme(x, r, [[640, 524], [740, 522], [742, 556], [642, 558]], '#f5ecd6', '#dccba4', 3); S.text(x, 'REMBOURSEMENTS', 691, 540, 11, C.INK, { max: 92 });
  });
  S.objet({ option: 1, piece: caisse, tag: [690, 860, 330, 122], son: 'or' });
  S.halo(686, 590, 70, { c: 'vert', min: 0.4, T: 1.3 });
  S.bruit('sonnette', 14, 0.12, 5);
};
