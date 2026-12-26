// Le Loch : un lac dans la brume, deux bosses qui dépassent. Elles sont pareilles : l'une est le monstre, l'autre une bûche (avec des dents).
// Les réponses sont les deux bosses. Une barque attend au premier plan.
window.SCENES = window.SCENES || {};
window.SCENES.loch = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  S.decor((x, r) => {
    P.ciel(x, 0, 566, [[0, '#4a8a9c'], [0.55, '#9cd0b8'], [1, '#fbe4a8']]);
    P.lueur(x, 700, 300, 420, '255,250,220', 0.55); x.save(); x.globalAlpha = 0.85; K.blob(x, r, 700, 300, 40, 40, '#fbf6dc', 0); x.restore();
    P.collines(x, r, 520, 150, [0.2, 0.7, 0.4, 0.95, 0.5, 0.75, 0.3, 0.6], '#8cb89c', '#6ca090', 5, 580);
    P.brume(x, 380, 580, '226,232,210', 0, 0.6);
    P.collines(x, r, 548, 90, [0.9, 0.5, 0.2, 0.1, 0.3, 0.7, 0.4, 0.8], '#5f9a6c', '#3f7a64', 6, 590);
    // la ruine sur la colline de gauche
    P.forme(x, r, [[92, 470], [92, 386], [104, 386], [104, 398], [116, 398], [116, 386], [128, 386], [128, 398], [140, 398], [140, 386], [152, 386], [152, 470]], '#3a4a4a', '#2a3838', 3);
    P.forme(x, r, [[152, 470], [152, 430], [200, 440], [214, 470]], '#3a4a4a', '#2a3838', 3); K.blob(x, r, 122, 430, 5, 9, '#f6d06a', 0);
    // l'eau
    P.forme(x, r, [[-10, 566], [1930, 566], [1930, 1090], [-10, 1090]], '#6cbcb8', '#28607c', 0);
    P.lueur(x, 700, 620, 360, '255,250,220', 0.3, 0.2);
    for (let i = 0; i < 46; i++) { const wy = 590 + r() * 440, wx = r() * 900, w = 30 + (wy - 560) * 0.18 + r() * 40; x.save(); x.globalAlpha = 0.5; K.line(x, r, [[wx, wy], [wx + w, wy + 1]], 1.4 + (wy - 560) / 300, r() < 0.5 ? '#dfe8d8' : '#1c3038', 0.6); x.restore(); }
    P.brume(x, 500, 566, '226,232,210', 0, 0.55); P.brume(x, 566, 720, '226,232,210', 0.55, 0);   // elle monte un peu sur la rive
    // l'écriteau de la rive
    K.line(x, r, [[150, 470], [150, 600]], 9, C.WOOD2, 0.3);
    S.drop(x, 40, 330, 262, 470, 0.4, 8);
    P.forme(x, r, [[40, 334], [260, 330], [262, 466], [42, 470]], '#f5ecd6', '#d8c8a0', 5);
    S.text(x, 'LE LOCH', 151, 366, 26, C.RED, { spacing: 3 });
    S.text(x, 'Photos floues', 151, 408, 17, C.INK, { max: 200 }); S.text(x, 'uniquement.', 151, 436, 17, C.INK, { max: 200 });
    // la barque, au premier plan
    P.ombre(x, 450, 1012, 250, 16, 0.5, '8,20,26');
    P.forme(x, r, [[210, 900], [690, 900], [640, 1000], [270, 1000]], '#d8483c', '#8a2834', 7);
    P.forme(x, r, [[236, 912], [664, 912], [650, 934], [250, 934]], '#5b3f2a', '#2c1c14', 3);
    K.line(x, r, [[330, 934], [344, 996]], 2.2, C.INK, 0.5); K.line(x, r, [[450, 934], [450, 998]], 2.2, C.INK, 0.5); K.line(x, r, [[570, 934], [556, 996]], 2.2, C.INK, 0.5);
    K.line(x, r, [[560, 880], [770, 990]], 8, '#c9a26a', 0.3); P.forme(x, r, [[760, 976], [810, 990], [800, 1030], [750, 1014]], '#c9a26a', '#8a6238', 4);
    // à droite, le château : une seule fenêtre allumée, et le drapeau tout droit sans un souffle de vent
    P.forme(x, r, [[1500, 640], [1560, 556], [1640, 528], [1800, 520], [1930, 540], [1930, 660]], '#5f9a6c', '#356858', 7);
    [[1620, 330, 74, 206], [1850, 300, 80, 232], [1735, 220, 100, 310]].forEach(q => { const a = q[0], y = q[1], w = q[2], b = y + q[3]; P.forme(x, r, [[a - w / 2, b], [a - w / 2, y], [a + w / 2, y], [a + w / 2, b]], '#c8b0b8', '#7f7494', 6); for (let k = 0; k < 4; k++) P.forme(x, r, [[a - w / 2 - 8 + k * (w + 4) / 3.6, y + 4], [a - w / 2 - 8 + k * (w + 4) / 3.6, y - 24], [a - w / 2 + 8 + k * (w + 4) / 3.6, y - 24], [a - w / 2 + 8 + k * (w + 4) / 3.6, y + 4]], '#c8b0b8', '#8f84a0', 4.5); });
    P.forme(x, r, [[1652, 540], [1652, 424], [1812, 424], [1812, 540]], '#b8a0b0', '#74698c', 6); P.forme(x, r, P.archePts(1735, 540, 52, 84, 1), '#4a3450', '#2c2038', 5); K.shape(x, r, P.archePts(1735, 330, 26, 46, 1), '#f8d058', 4); [[1620, 420], [1850, 400]].forEach(q => K.shape(x, r, P.archePts(q[0], q[1], 18, 36, 1), '#4a3450', 3.5)); K.line(x, r, [[1735, 200], [1735, 110]], 6, C.INK, 0.3); K.shape(x, r, [[1738, 112], [1804, 112], [1804, 152], [1738, 152]], '#3a78b8', 4); K.line(x, r, [[1740, 114], [1802, 150]], 6, '#fbf0d8', 0.2); K.line(x, r, [[1802, 114], [1740, 150]], 6, '#fbf0d8', 0.2);
    P.lumiere(x, { ombre: '#193b4c', force: 0.24, flou: 40,
      feux: [{ x: 440, y: 640, r: 560, sy: 0.5, k: 1 }, { x: 700, y: 300, r: 420, k: 0.9 }, { x: 150, y: 400, r: 220, k: 0.9 }, { x: 450, y: 950, r: 420, sy: 0.4, k: 0.8 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'parchemin');
    P.vignette(x, 0.24, 940, 580, 780, 1380, '6,16,22');
  });
  // la brume glisse sur l'eau
  const brume = k => S.piece('brume_' + k, -120, 520 + k * 90, 1020, 196, (x, r) => { x.filter = 'blur(22px)'; const rr = K.rnd(30 + k); for (let i = 0; i < 6; i++) { x.fillStyle = 'rgba(232,238,220,' + (0.25 + rr() * 0.2) + ')'; x.beginPath(); x.ellipse(80 + rr() * 740, 590 + k * 90 + rr() * 30, 120 + rr() * 120, 18 + rr() * 14, 0, 0, 7); x.fill(); } x.filter = 'none'; }, { brut: 1, doux: [0, 240, 0, 0] });   // à droite, elle s'éteint avant la colonne des textes
  S.calque({ frames: [brume(0)], bx: 50, bobT: 17, alphaMin: 0.5, alphaT: 7 });
  S.calque({ frames: [brume(1)], bx: -40, bobT: 13, alphaMin: 0.4, alphaT: 9, phase: 3, devant: true });
  // les deux bosses : les mêmes, à un reflet près
  const bosse = (n, cx, flip) => S.piece(n, cx - 150, 560, 300, 180, (x, r) => {
    x.save(); x.translate(cx, 0); x.scale(flip, 1);
    x.save(); x.globalAlpha = 0.5; K.line(x, r, K.ellipsePts(0, 702, 136, 16, 22), 2.5, '#e6eee0', 0.6); K.line(x, r, K.ellipsePts(0, 708, 96, 10, 18), 2, '#e6eee0', 0.6); x.restore();
    const pts = [[-118, 704]]; for (let k = 0; k <= 12; k++) { const a = Math.PI - k / 12 * Math.PI; pts.push([Math.cos(a) * 112, 704 - Math.sin(a) * 104 * (0.9 + 0.1 * Math.cos(a))]); } pts.push([118, 704]);
    P.forme(x, r, pts, '#56706a', '#1e3034', 6);
    [[-60, 660], [-20, 632], [26, 640], [64, 668], [-4, 676]].forEach(q => K.line(x, r, [[q[0] - 12, q[1]], [q[0], q[1] - 9], [q[0] + 12, q[1]]], 2.2, '#14242a', 0.4));
    x.save(); x.globalAlpha = 0.5; K.line(x, r, [[-70, 640], [-40, 614], [-6, 604]], 3, '#a8c0b4', 0.6); x.restore();
    x.restore();
  });
  S.objet({ option: 0, piece: bosse('bosse_gauche', 230, 1), tag: [230, 800, 320, 100], bob: 5, bobT: 4.2, son: 'splash' });
  S.objet({ option: 1, piece: bosse('bosse_droite', 660, -1), tag: [660, 800, 320, 100], bob: 5, bobT: 4.2, phase: 2.1, son: 'splash' });
  // des bulles, entre les deux
  const bulles = k => S.piece('bulles_' + k, 400, 640, 100, 80, (x, r) => { const rr = K.rnd(60 + k); for (let i = 0; i < 4 + k; i++) K.blob(x, r, 420 + rr() * 60, 660 + rr() * 44, 3 + rr() * 5, 3 + rr() * 5, null, 2); });
  S.calque({ frames: ['', bulles(0), bulles(1), ''], durees: [5.5, 0.3, 0.4, 1.2], sons: ['', 'goutte', '', ''], volume: 0.25 });
  S.bruit('vent', 13, 0.12, 4);
};
