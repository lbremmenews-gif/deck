// Le Pari : devant la porte du prochain combat, un chat tient les paris derrière un petit pupitre. Son ticket (tenir le pari), la porte (passer).
// Sa queue bat, il cligne, il miaule de temps en temps.
window.SCENES = window.SCENES || {};
window.SCENES.pari = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  S.decor((x, r) => {
    // l'arrière-salle des paris : papier peint vert bouteille à rayures, lambris sombre, plancher qui fuit vers la porte
    P.ciel(x, 0, 640, [[0, '#4f9a6c'], [1, '#2f7258']]);
    for (let i = 0; i < 40; i++) { x.save(); x.globalAlpha = 0.22; x.fillStyle = i % 2 ? '#1f5a44' : '#8ac88c'; x.fillRect(i * 50, 0, 10, 640); x.restore(); }
    for (let i = 0; i < 20; i++) for (let j = 0; j < 6; j++) { x.save(); x.globalAlpha = 0.3; K.shape(x, r, [[i * 100 + 30, j * 110 + 40], [i * 100 + 40, j * 110 + 26], [i * 100 + 50, j * 110 + 40], [i * 100 + 40, j * 110 + 54]], '#f0c552', 0); x.restore(); }
    P.forme(x, r, [[-10, 640], [1930, 640], [1930, 902], [-10, 902]], '#b06c40', '#743c30', 5);
    for (let i = 0; i < 12; i++) { K.shape(x, r, [[i * 170 + 20, 676], [i * 170 + 150, 676], [i * 170 + 150, 870], [i * 170 + 20, 870]], null, 2.5); x.save(); x.globalAlpha = 0.25; x.fillStyle = '#1a1010'; x.fillRect(i * 170 + 26, 682, 118, 182); x.restore(); }
    P.forme(x, r, [[-10, 628], [1930, 628], [1930, 652], [-10, 652]], '#e0a058', '#a8683c', 5);
    P.plancher(x, r, 902, 1080, 700, { c0: '#a8643c', c1: '#d8935a', n: 18, vy: 600, large: 3600 });
    // à droite : le tableau de la course (deux escargots ailés), l'étagère des coupes
    S.drop(x, 1584, 170, 1876, 386, 0.4, 8); P.forme(x, r, [[1584, 170], [1876, 170], [1876, 386], [1584, 386]], '#e0ac35', '#a8702c', 7); P.forme(x, r, [[1606, 192], [1854, 192], [1854, 364], [1606, 364]], '#8fc4e0', '#5a94c0', 5); P.forme(x, r, [[1608, 306], [1852, 300], [1852, 362], [1608, 362]], '#e0b468', '#b87c40', 4);
    [[1676, 306, '#d8402c'], [1782, 318, '#8a5ac0']].forEach(q => { P.forme(x, r, [[q[0] - 44, q[1]], [q[0] + 30, q[1] - 4], [q[0] + 38, q[1] - 32], [q[0] + 50, q[1] - 28], [q[0] + 48, q[1] + 10], [q[0] - 44, q[1] + 12]], '#f0dcb0', '#c8a878', 4); P.forme(x, r, K.ellipsePts(q[0] - 6, q[1] - 22, 28, 26, 22), q[2], P.mix(q[2], '#2a1838', 0.35), 5); K.ring(x, r, q[0] - 6, q[1] - 22, 12, 11, 7, 6, C.CREAM, 2); K.shape(x, r, [[q[0] - 18, q[1] - 42], [q[0] - 50, q[1] - 66], [q[0] - 46, q[1] - 40]], C.CREAM, 3); K.line(x, r, [[q[0] + 40, q[1] - 30], [q[0] + 38, q[1] - 48]], 3, C.INK, 0.2); });
    P.forme(x, r, [[1572, 590], [1900, 588], [1900, 612], [1572, 614]], '#e0a058', '#a8683c', 6); [[1640, 1], [1738, 1.25], [1836, 0.9]].forEach((q, i) => { const k = q[1], b = 588, c = q[0]; P.forme(x, r, [[c - 34 * k, b - 104 * k], [c + 34 * k, b - 104 * k], [c + 22 * k, b - 50 * k], [c + 6 * k, b - 38 * k], [c + 6 * k, b - 16 * k], [c + 24 * k, b], [c - 24 * k, b], [c - 6 * k, b - 16 * k], [c - 6 * k, b - 38 * k], [c - 22 * k, b - 50 * k]], i === 1 ? '#f8d058' : '#d8dce4', i === 1 ? '#c88a30' : '#8f98b0', 5); [-1, 1].forEach(s => K.line(x, r, [[c + s * 33 * k, b - 94 * k], [c + s * 52 * k, b - 82 * k], [c + s * 26 * k, b - 60 * k]], 6, C.INK, 0.4)); P.oeil(x, r, c, b - 78 * k, 15 * k, C.RED, 1, { fente: 1, lw: 2.5 }); });
    // l'ardoise des cotes
    S.drop(x, 26, 316, 168, 520, 0.5, 8);
    P.forme(x, r, [[26, 316], [168, 316], [168, 520], [26, 520]], '#7a5a3a', '#4a3020', 5); P.forme(x, r, [[38, 328], [156, 328], [156, 508], [38, 508]], '#27322e', '#161e1c', 3);
    S.text(x, 'COTES', 97, 350, 16, '#e9e2cf', { spacing: 3 }); ['I', 'II', 'III', 'IV'].forEach((n, i) => { S.text(x, n, 60, 388 + i * 30, 15, '#e9e2cf'); for (let k = 0; k < [3, 5, 2, 4][i]; k++) K.line(x, r, [[84 + k * 12, 380 + i * 30], [86 + k * 12, 396 + i * 30]], 2, k === 4 ? '#d8402c' : '#e9e2cf', 0.5); });
    // la grande porte du combat dans son cadre de pierre : la lumière rouge passe par les fentes, les yeux sculptés regardent
    P.forme(x, r, [[516, 908], [516, 300], [700, 200], [884, 300], [884, 908]], '#e0cca8', '#a08890', 7);
    P.forme(x, r, [[540, 900], [540, 306], [700, 232], [860, 306], [860, 900]], '#a83238', '#5a1c30', 7);
    [380, 560, 760].forEach(y => { P.forme(x, r, [[540, y], [860, y], [860, y + 22], [540, y + 22]], '#4a465a', '#17141f', 3); [560, 640, 760, 840].forEach(bx => K.blob(x, r, bx, y + 11, 5, 5, '#8d88a8', 2)); });
    K.line(x, r, [[700, 236], [700, 900]], 4, C.INK, 0.3);
    [[620, 470], [780, 470], [620, 660], [780, 660]].forEach(q => P.oeil(x, r, q[0], q[1], 28, C.RED, 1, { fente: 1, blanc: '#e9d7a8' }));
    K.ring(x, r, 728, 720, 16, 16, 10, 10, C.BRASS, 3);
    P.forme(x, r, [[610, 256], [790, 256], [790, 296], [610, 296]], '#1c1216', '#1c1216', 3); S.text(x, 'COMBAT', 700, 277, 19, '#e9d7a8', { spacing: 5 });
    // le pupitre du chat et sa lampe de banquier
    P.ombre(x, 290, 912, 230, 22, 0.6);
    P.forme(x, r, [[120, 690], [460, 690], [440, 900], [140, 900]], '#d0884c', '#8a5038', 6);
    K.shape(x, r, [[160, 730], [420, 730], [408, 860], [172, 860]], null, 3);
    P.forme(x, r, [[100, 670], [480, 670], [480, 694], [100, 694]], '#e0a058', '#a8683c', 6);
    S.text(x, 'PARIS', 290, 796, 32, '#f0c552', { spacing: 7 });
    K.line(x, r, [[440, 670], [440, 590]], 5, C.BRASS, 0.3); K.blob(x, r, 440, 668, 20, 6, C.BRASS, 3);
    P.forme(x, r, [[404, 592], [476, 592], [460, 556], [420, 556]], '#58a05c', '#2f5a34', 4);
    // la lumière : la salle dans l'ombre verte, la lampe sur le pupitre, le rouge qui sort de sous la porte
    P.lumiere(x, { ombre: '#1c3a3c', force: 0.24,
      feux: [{ x: 440, y: 640, r: 380, k: 1, c: '255,200,110', a: 0.34 }, { x: 290, y: 760, r: 300, k: 0.6 }, { x: 700, y: 905, r: 420, sy: 0.3, k: 0.9, c: '255,70,50', a: 0.5 }, { x: 700, y: 560, r: 300, k: 0.45 }, { x: 97, y: 420, r: 160, k: 0.5 }] });
    x.save(); x.filter = 'blur(6px)'; x.globalCompositeOperation = 'screen'; [[538, 306, 6, 594], [698, 240, 5, 660], [856, 306, 6, 594]].forEach(q => { x.fillStyle = 'rgba(255,70,50,0.5)'; x.fillRect(q[0], q[1], q[2], q[3]); }); x.fillStyle = 'rgba(255,110,70,0.9)'; x.fillRect(544, 894, 312, 8); x.restore();
    [[620, 470], [780, 470], [620, 660], [780, 660]].forEach(q => P.lueur(x, q[0], q[1], 50, '255,60,40', 0.45));
    S.fiche(x);
    S.support(x, r, 'panneau', { wood: '#5b3f2a' });
    P.vignette(x, 0.26, 900, 620, 760, 1350, '16,44,40');
  });
  // la lampe grésille à peine, le rouge sous la porte bat comme un cœur
  S.halo(440, 630, 200, { min: 0.7, T: 0.31 });
  S.halo(700, 900, 260, { c: 'rouge', min: 0.35, T: 1.6, sy: 0.3 });
  const fum = k => S.piece('fumee_' + k, 380, 380, 140, 190, (x, r) => { x.filter = 'blur(7px)'; x.strokeStyle = 'rgba(230,236,220,0.5)'; x.lineWidth = 9; x.lineCap = 'round'; x.beginPath(); x.moveTo(440, 560); x.bezierCurveTo(410 + k * 40, 520, 470 - k * 40, 470, 440 + k * 12, 400); x.stroke(); }, { brut: 1 });
  S.calque({ frames: [fum(0), fum(1)], durees: [1.6, 1.6], bob: -10, bobT: 3.2, alphaMin: 0.2, alphaT: 3.2 });
  // le chat, assis derrière le pupitre
  const cat = k => S.piece('chat_' + k, 180, 420, 220, 260, (x, r) => {
    K.shape(x, r, [[230, 680], [236, 560], [252, 520], [328, 520], [344, 560], [350, 680]], '#0c0a10', 4);
    K.shape(x, r, [[248, 512], [244, 466], [270, 494]], '#0c0a10', 3); K.shape(x, r, [[332, 512], [336, 466], [310, 494]], '#0c0a10', 3);
    K.blob(x, r, 290, 516, 44, 34, '#0c0a10', 3);
    if (k) { K.line(x, r, [[264, 512], [282, 514]], 3, C.YELLOW, 0.2); K.line(x, r, [[298, 514], [316, 512]], 3, C.YELLOW, 0.2); }
    else { K.almond(x, r, 272, 512, 10, 7, C.YELLOW, 0, 1); K.almond(x, r, 308, 512, 10, 7, C.YELLOW, 0, 1); }
    K.shape(x, r, [[284, 530], [296, 530], [290, 538]], C.RED, 1.5);
    [[-1], [1]].forEach(q => [0, 6].forEach(d => K.line(x, r, [[290 + q[0] * 14, 534 + d], [290 + q[0] * 46, 528 + d * 1.6]], 1.4, C.CREAM, 0.2)));
    // un crayon derrière l'oreille
    K.line(x, r, [[248, 480], [214, 452]], 5, C.YELLOW, 0.2);
  });
  S.calque({ frames: [cat(0), cat(1), cat(0)], durees: [3.4, 0.14, 1.5] });
  const tail = S.piece('queue', 330, 560, 140, 140, (x, r) => { K.line(x, r, [[346, 660], [400, 640], [420, 590], [404, 570]], 9, C.DARK, 1); });
  S.calque({ frames: [tail], rot: 9, rotT: 1.8, px: 0.12, py: 0.71 });
  // le ticket qu'il tend, sur le pupitre
  const ticket = S.piece('ticket', 150, 600, 190, 90, (x, r) => { K.shape(x, r, [[164, 640], [326, 616], [332, 664], [170, 684]], C.CREAM, 4); S.text(x, 'PARI N° 7', 246, 650, 15, C.RED, { rot: -0.13, spacing: 2 }); K.line(x, r, [[184, 672], [312, 652]], 1.4, C.INK, 0.3); });
  // la porte : on passe son chemin
  const door = S.piece('porte', 530, 220, 340, 690, (x, r) => { K.shape(x, r, [[540, 300], [700, 230], [860, 300], [860, 900], [540, 900]], null, 0); x.globalAlpha = 0.01; x.fillStyle = '#000'; x.fillRect(540, 230, 320, 670); });
  S.objet({ option: 0, piece: ticket, tag: [280, 924, 380, 140], son: 'feuilles' });
  S.objet({ option: 1, piece: door, tag: [700, 940, 300, 110], son: 'toc' });
  S.bruit('miaou', 11, 0.22, 4);
};
