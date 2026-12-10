// Le Pari : devant la porte du prochain combat, un chat tient les paris derrière un petit pupitre. Son ticket (tenir le pari), la porte (passer).
// Sa queue bat, il cligne, il miaule de temps en temps.
window.SCENES = window.SCENES || {};
window.SCENES.pari = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    x.fillStyle = '#d8c9a8'; x.fillRect(0, 0, 1920, 1080);
    for (let i = 0; i < 30; i++) K.line(x, r, [[i * 66, 70], [i * 66, 900]], 2.5, '#c3b28c', 0.4);
    K.shape(x, r, [[-10, 900], [1930, 896], [1930, 1090], [-10, 1090]], '#8a6a48', 6);
    for (let i = 0; i < 12; i++) K.line(x, r, [[i * 170, 900], [i * 170 - 40, 1080]], 2, '#6b4c33', 0.4);
    // la grande porte du combat, des yeux sculptés dans le bois
    K.shape(x, r, [[540, 300], [860, 300], [860, 900], [540, 900]], '#3a2b2c', 7);
    K.shape(x, r, [[540, 300], [700, 230], [860, 300]], '#3a2b2c', 7);
    K.line(x, r, [[700, 236], [700, 900]], 3, C.INK, 0.3);
    [[620, 420], [780, 420], [620, 620], [780, 620]].forEach(q => K.almond(x, r, q[0], q[1], 26, 13, C.RED, 0, 1, 1));
    K.blob(x, r, 730, 700, 10, 10, C.BRASS, 3);
    S.text(x, 'COMBAT', 700, 280, 18, C.CREAM, { spacing: 4 });
    // le pupitre du chat
    K.shape(x, r, [[120, 690], [460, 690], [440, 900], [140, 900]], '#7a5a3a', 6);
    K.shape(x, r, [[100, 670], [480, 670], [480, 694], [100, 694]], '#5b3f2a', 5);
    S.text(x, 'PARIS', 290, 790, 30, C.CREAM, { spacing: 6 });
    // une lampe
    K.line(x, r, [[440, 670], [440, 590]], 4, C.INK, 0.3); K.shape(x, r, [[412, 590], [468, 590], [456, 560], [424, 560]], C.GREEN, 4);
    S.glow(x, 440, 610, 130, 0.35);
    S.vignette(x, 0.4, 480, 600, 420, 1200);
    S.support(x, r, 'panneau');
  });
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
