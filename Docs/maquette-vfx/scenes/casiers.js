// Les Deux Casiers : deux rangées de casiers, une clé par tête. À gauche les enveloppes, à droite les malles, la Taupe au milieu qui regarde ailleurs
// avec application (elle siffle ; de temps en temps elle jette un œil). Une clé se balance à son crochet.
window.SCENES = window.SCENES || {};
window.SCENES.casiers = S => {
  const { C, K } = S;
  const NIGHT = C.NIGHT;
  const bank = (x, r, x0, y0, cols, rows, w, h, fill) => { for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) { const a = x0 + i * w, b = y0 + j * h; S.box(x, r, a, b, a + w, b + h, fill, 4); for (let k = 0; k < 3; k++) K.line(x, r, [[a + 16, b + 16 + k * 8], [a + w - 16, b + 16 + k * 8]], 1.6, C.INK, 0.2); K.blob(x, r, a + w - 16, b + h / 2, 5, 5, C.BRASS, 2); S.text(x, String(100 + j * cols + i + 1), a + w / 2, b + h - 18, 12, C.CREAM); } };
  S.layout('objets');
  S.decor((x, r) => {
    x.fillStyle = '#5c5f58'; x.fillRect(0, 0, 1920, 1080);
    for (let i = 0; i < 40; i++) K.line(x, r, [[0, 70 + i * 26], [1920, 70 + i * 26]], 1, '#50534d', 0.2);
    K.shape(x, r, [[-10, 960], [1930, 956], [1930, 1090], [-10, 1090]], '#3e3a36', 6);
    bank(x, r, 40, 300, 3, 4, 100, 160, '#6f7d8a');
    bank(x, r, 560, 300, 3, 4, 100, 160, '#8a6f5a');
    S.text(x, 'ENVELOPPES', 190, 282, 18, C.CREAM, { spacing: 3 }); S.text(x, 'MALLES', 710, 282, 18, C.CREAM, { spacing: 3 });
    // le crochet des clés, entre les deux
    K.line(x, r, [[380, 330], [500, 330]], 5, C.INK, 0.2); [400, 430, 470, 490].forEach(cx => K.line(x, r, [[cx, 330], [cx, 344]], 3, C.INK, 0.2));
    S.vignette(x, 0.45, 440, 620, 360, 1150);
    S.support(x, r, 'feuille');
  });
  // un casier ouvert de chaque côté : la porte bat, dedans on voit ce qu'il y a
  const env = S.piece('casier_enveloppe', 130, 610, 160, 190, (x, r) => { S.box(x, r, 140, 620, 240, 780, '#1d1a23', 4); K.shape(x, r, [[154, 680], [226, 672], [230, 730], [158, 736]], C.CREAM, 3); K.line(x, r, [[158, 682], [192, 706], [226, 676]], 1.8, C.INK, 0.2); K.blob(x, r, 192, 706, 7, 7, C.RED, 2);
    K.shape(x, r, [[240, 620], [286, 634], [286, 790], [240, 780]], '#6f7d8a', 4); });
  const trunk = S.piece('casier_malle', 650, 610, 160, 190, (x, r) => { S.box(x, r, 660, 620, 760, 780, '#1d1a23', 4); S.box(x, r, 672, 690, 748, 770, '#7a4a2a', 4); K.line(x, r, [[672, 712], [748, 712]], 3, C.BRASS, 0.2); K.blob(x, r, 710, 712, 6, 6, C.BRASS, 2);
    K.shape(x, r, [[760, 620], [806, 634], [806, 790], [760, 780]], '#8a6f5a', 4); });
  S.objet({ option: 0, piece: env, tag: [190, 880, 320, 118], son: 'cles' });
  S.objet({ option: 1, piece: trunk, tag: [710, 880, 320, 118], son: 'cles' });
  // la Taupe : ronde, sombre, gilet rouge, museau rose ; elle regarde le plafond, et parfois jette un œil de côté
  const mole = k => S.piece('taupe_' + k, 360, 560, 170, 330, (x, r) => {
    const X = 445, Y = 880;
    [[-18, -4], [20, -4]].forEach(f => K.blob(x, r, X + f[0], Y + f[1], 16, 7, C.FLESH, 3));
    K.blob(x, r, X, Y - 70, 52, 66, NIGHT, 5);
    K.shape(x, r, [[X - 30, Y - 112], [X + 30, Y - 112], [X + 40, Y - 30], [X, Y - 10], [X - 38, Y - 30]], C.RED, 4);
    K.shape(x, r, [[X - 6, Y - 112], [X + 8, Y - 112], [X + 6, Y - 16], [X - 4, Y - 16]], C.CREAM, 3);
    const hx = k ? -14 : 8, hy = k ? 0 : -10;
    K.blob(x, r, X + hx, Y - 150 + hy, 42, 38, NIGHT, 5);
    if (k) { K.shape(x, r, [[X - 30, Y - 152], [X - 74, Y - 144], [X - 76, Y - 132], [X - 32, Y - 128]], C.FLESH, 4); K.blob(x, r, X - 76, Y - 138, 4.5, 4.5, C.INK, 0); K.almond(x, r, X - 18, Y - 166, 7, 4, C.YELLOW, 0, 1); }
    else { K.shape(x, r, [[X + 14, Y - 178], [X + 26, Y - 214], [X + 38, Y - 210], [X + 30, Y - 172]], C.FLESH, 4); K.blob(x, r, X + 32, Y - 212, 4.5, 4.5, C.INK, 0); [[X - 4, Y - 160], [X + 20, Y - 164]].forEach(e => K.line(x, r, [[e[0] - 8, e[1]], [e[0] + 8, e[1] - 1]], 2.4, C.CREAM, 0.1)); }
  });
  S.calque({ frames: [mole(0), mole(1), mole(0)], durees: [4.2, 0.9, 0.2] });
  const notes = S.piece('notes', 470, 560, 110, 130, (x, r) => { [[490, 660, 1], [530, 620, 0.85], [560, 590, 0.7]].forEach(q => { K.blob(x, r, q[0], q[1], 7 * q[2], 5.5 * q[2], C.CREAM, 0); K.line(x, r, [[q[0] + 6 * q[2], q[1]], [q[0] + 6 * q[2], q[1] - 30 * q[2]]], 2.5, C.CREAM, 0.1); }); });
  S.calque({ frames: [notes, ''], durees: [4.2, 1.1], bob: 6, bobT: 1.6 });
  const key = S.piece('cle', 410, 340, 40, 90, (x, r) => { K.line(x, r, [[430, 344], [430, 400]], 3, C.BRASS, 0.2); K.ring(x, r, 430, 410, 11, 11, 5, 5, C.BRASS, 2.5); K.line(x, r, [[430, 354], [440, 354]], 3, C.BRASS, 0.1); });
  S.calque({ frames: [key], rot: 10, rotT: 2.4, px: 0.5, py: 0.05, devant: true });
  S.bruit('cles', 8, 0.18, 2);
};
