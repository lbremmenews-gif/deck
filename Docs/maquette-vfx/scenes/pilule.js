// La Pilule : un fauteuil de cuir au milieu de rien. Le monsieur n'est que ses petites lunettes noires et ses deux mains ouvertes :
// la pilule rouge dans l'une, la bleue dans l'autre (les réponses). Le rien est fait de chiffres qui tombent. La facture traîne par terre.
window.SCENES = window.SCENES || {};
window.SCENES.pilule = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const pluie = (x, rr, x0, y0, x1, y1, n, a) => { x.save(); x.textAlign = 'center'; x.textBaseline = 'middle';
    for (let i = 0; i < n; i++) { const cx = x0 + Math.floor(rr() * (x1 - x0) / 34) * 34 + 17, len = 4 + Math.floor(rr() * 9), top = y0 + rr() * (y1 - y0 - 100), size = 15 + Math.floor(rr() * 3) * 3;
      x.font = size + 'px "SerifB", Georgia, serif';
      for (let k = 0; k < len; k++) { const yy = top + k * (size + 5); if (yy > y1) break; x.globalAlpha = a * (0.15 + 0.85 * k / len); x.fillStyle = k === len - 1 ? '#d8ffe0' : '#4ad070'; x.fillText('01?7Z4◊'[Math.floor(rr() * 7)], cx, yy); } }
    x.restore(); };
  S.decor((x, r) => {
    P.ciel(x, 0, 1080, [[0, '#1c5a4c'], [0.72, '#3f9a6c'], [0.721, '#2f7a62'], [1, '#1f5a50']]);
    pluie(x, K.rnd(5), 0, 0, 1920, 770, 190, 0.62); K.line(x, r, [[-10, 779], [1930, 777]], 7, C.INK, 1);
    // le grand tapis rond, et à droite un vieux poste : dedans, un lapin blanc
    P.forme(x, r, K.ellipsePts(450, 912, 420, 92, 40), '#e0b04a', '#b07a34', 6); P.forme(x, r, K.ellipsePts(450, 912, 350, 72, 40), '#f0e0b8', '#d0b480', 5); P.forme(x, r, K.ellipsePts(450, 912, 270, 52, 40), '#d8663f', '#a03c3c', 5);
    P.ombre(x, 1736, 930, 190, 20, 0.5); [[1640, 1620], [1832, 1852]].forEach(q => K.line(x, r, [[q[0], 800], [q[1], 926]], 15, C.INK, 0.4)); P.forme(x, r, [[1570, 540], [1902, 540], [1908, 806], [1564, 806]], '#c87a48', '#8a4838', 8); P.forme(x, r, [[1592, 562], [1810, 562], [1810, 784], [1592, 784]], '#2c2440', '#1c1830', 6); P.forme(x, r, [[1606, 580], [1702, 572], [1796, 580], [1802, 674], [1796, 766], [1702, 774], [1606, 766], [1600, 674]], '#a8e8b8', '#4fa884', 5);
    [600, 656].forEach(q => { K.blob(x, r, 1856, q, 19, 19, '#f0d08c', 5); K.line(x, r, [[1856, q], [1864, q - 14]], 4, C.INK, 0.2); }); [712, 730, 748, 766].forEach(q => K.line(x, r, [[1830, q], [1882, q]], 4, C.INK, 0.3)); K.line(x, r, [[1730, 540], [1650, 420]], 6, C.INK, 0.4); K.line(x, r, [[1742, 540], [1832, 430]], 6, C.INK, 0.4); [[1650, 420], [1832, 430]].forEach(q => K.blob(x, r, q[0], q[1], 9, 9, C.RED, 3));
    [[1682, -0.12], [1722, 0.14]].forEach(q => { x.save(); x.translate(q[0], 640); x.rotate(q[1]); P.forme(x, r, K.ellipsePts(0, -8, 13, 40, 20), '#fffaf0', '#d8e0d0', 4.5); x.restore(); }); P.forme(x, r, K.ellipsePts(1702, 704, 46, 42, 26), '#fffaf0', '#d8e0d0', 5); [1684, 1720].forEach(q => K.blob(x, r, q, 698, 6, 8, C.INK, 0)); K.shape(x, r, [[1695, 714], [1709, 714], [1702, 723]], '#e8806a', 3); K.line(x, r, [[1702, 724], [1702, 734]], 3, C.INK, 0.2);
    // le sol : une grille qui fuit, à peine
    x.save(); x.globalAlpha = 0.42; for (let i = -6; i <= 20; i++) K.line(x, r, [[450 + (i - 7) * 40, 780], [450 + (i - 7) * 190, 1090]], 1.6, '#4ad070', 0.3); [800, 836, 890, 968, 1070].forEach(y => K.line(x, r, [[-10, y], [1930, y]], 1.6, '#4ad070', 0.3)); x.restore();
    P.lueur(x, 450, 700, 520, '120,255,160', 0.16);
    // le fauteuil de cuir capitonné
    P.ombre(x, 450, 900, 230, 26, 0.7, '0,0,0');
    K.line(x, r, [[330, 860], [322, 896]], 10, '#2a1810', 0.2); K.line(x, r, [[570, 860], [578, 896]], 10, '#2a1810', 0.2);
    P.forme(x, r, [[330, 520], [360, 476], [450, 460], [540, 476], [570, 520], [584, 760], [316, 760]], '#a8362a', '#4a1414', 6);
    [[390, 540], [450, 530], [510, 540], [372, 610], [420, 604], [480, 604], [528, 610], [390, 680], [450, 676], [510, 680]].forEach(q => { K.blob(x, r, q[0], q[1], 5, 5, '#3a0e0e', 0); x.save(); x.globalAlpha = 0.35; K.line(x, r, [[q[0] - 22, q[1] - 24], [q[0], q[1]], [q[0] + 22, q[1] - 24]], 1.8, '#3a0e0e', 0.4); x.restore(); });
    P.forme(x, r, [[326, 740], [574, 740], [590, 800], [310, 800]], '#b8402c', '#5a1a18', 5);
    P.forme(x, r, [[312, 796], [588, 796], [580, 866], [320, 866]], '#8a2a22', '#3a1010', 5);
    [[270, 640, 336, 640, 344, 866, 262, 866], [564, 640, 630, 640, 638, 866, 556, 866]].forEach(q => P.forme(x, r, [[q[0], q[1] + 16], [q[0] + 12, q[1]], [q[2] - 12, q[3]], [q[2], q[3] + 16], [q[4], q[5]], [q[6], q[7]]], '#a8362a', '#4a1414', 5));
    for (let k = 0; k < 9; k++) { K.blob(x, r, 276 + k * 6.5, 852, 2.5, 2.5, '#d9a531', 0); K.blob(x, r, 570 + k * 6.5, 852, 2.5, 2.5, '#d9a531', 0); }
    // la facture, par terre : la seule chose réelle
    S.drop(x, 50, 952, 180, 1066, 0.5, 8);
    x.save(); x.translate(114, 1012); x.rotate(0.12); P.forme(x, r, [[-64, -62], [64, -62], [64, 54], [40, 62], [16, 54], [-8, 62], [-32, 54], [-64, 62]], '#fbf6ea', '#d8cfc0', 4);
    S.text(x, 'FACTURE', 0, -40, 15, C.INK, { spacing: 2 }); [-16, 0, 16].forEach(y => K.line(x, r, [[-48, y], [48, y]], 1.6, '#8a8478', 0.3)); S.text(x, 'RÉEL', 0, 36, 13, C.RED, { spacing: 2 }); x.restore();
    P.lueur(x, 450, 600, 380, '255,120,90', 0.1);
    S.fiche(x);
    S.support(x, r, 'fiche', { fill: '#eef2e2' });
    P.vignette(x, 0.28, 900, 620, 760, 1350, '4,40,40');
  });
  // les chiffres tombent, sur deux plans
  const code = k => S.piece('code_' + k, 0, 300, 900, 500, (x, r) => { pluie(x, K.rnd(80 + k), 0, 300, 900, 780, 26, 0.8); x.globalCompositeOperation = 'destination-out'; x.fillStyle = '#000'; x.fillRect(250, 440, 400, 360); }, { brut: 1 });
  S.calque({ frames: [code(0)], bob: 40, bobT: 9, alphaMin: 0.25, alphaT: 2.6 });
  S.calque({ frames: [code(1)], bob: -30, bobT: 7, alphaMin: 0.2, alphaT: 3.4, phase: 2 });
  // les petites lunettes noires, là où serait une tête : elles se penchent, un reflet passe
  const lun = k => S.piece('lunettes_' + k, 380, 370, 140, 60, (x, r) => { [416, 484].forEach((cx, i) => { P.forme(x, r, K.ellipsePts(cx, 400, 26, 19, 18), '#1a1a22', '#050508', 4); if (k) { x.save(); x.globalAlpha = 0.9; K.line(x, r, [[cx - 12, 404], [cx - 2, 390]], 3, i ? '#6a9aff' : '#ff6a5a', 0.2); x.restore(); } }); K.line(x, r, [[440, 396], [450, 390], [460, 396]], 3.5, '#d9a531', 0.2); });
  S.calque({ frames: [lun(0), lun(1)], durees: [2.6, 0.5], rot: 2.5, rotT: 6, bob: 4, bobT: 4.4, devant: true });
  // les deux mains ouvertes
  const main = (n, cx, flip, col, col2) => S.piece(n, cx - 110, 560, 220, 170, (x, r) => {
    x.save(); x.translate(cx, 0); x.scale(flip, 1);
    P.forme(x, r, [[40, 700], [96, 716], [100, 730], [36, 726]], '#1c1c24', '#08080c', 4); P.forme(x, r, [[30, 694], [46, 694], [46, 732], [30, 732]], '#fbf6ea', '#cfc8c0', 3);
    P.forme(x, r, [[-70, 664], [-40, 650], [20, 656], [36, 690], [30, 722], [-40, 724], [-72, 700]], '#f0c8a0', '#c08a64', 5);
    [[-92, 660, -0.5], [-100, 680, -0.25], [-100, 700, 0], [-88, 716, 0.3]].forEach(q => { x.save(); x.translate(q[0] + 24, q[1]); x.rotate(q[2]); P.forme(x, r, [[-34, -8], [0, -9], [0, 9], [-34, 8], [-40, 0]], '#f0c8a0', '#c89470', 4); x.restore(); });
    x.save(); x.translate(-10, 652); x.rotate(-0.9); P.forme(x, r, [[-10, -34], [8, -36], [12, 0], [-12, 0]], '#f0c8a0', '#c89470', 4); x.restore();
    x.save(); x.translate(-24, 672); x.rotate(-0.3); P.forme(x, r, [[-24, -11], [24, -11], [30, 0], [24, 11], [-24, 11], [-30, 0]], col, col2, 4); x.globalAlpha = 0.7; K.line(x, r, [[-16, -5], [8, -5]], 2.5, '#fff', 0.2); x.restore();
    x.restore();
  });
  S.objet({ option: 0, piece: main('main_rouge', 190, 1, '#e8402c', '#8a1c18'), tag: [210, 880, 330, 132], bob: 5, bobT: 3.6, son: 'verre' });
  S.objet({ option: 1, piece: main('main_bleue', 710, -1, '#3a78e0', '#1c3a8a'), tag: [690, 872, 330, 116], bob: 5, bobT: 3.6, phase: 1.8, son: 'verre' });
  S.halo(166, 672, 80, { c: 'rouge', min: 0.4, T: 1.9 }); S.halo(734, 672, 80, { c: 'froid', min: 0.4, T: 1.9, phase: 0.9 });
  S.bruit('neon', 12, 0.08, 2); S.bruit('murmure', 21, 0.1, 9);
};
