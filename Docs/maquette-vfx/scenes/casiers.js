// Les Deux Casiers : deux rangées de casiers, une clé par tête. À gauche les enveloppes, à droite les malles, la Taupe au milieu qui regarde ailleurs
// avec application (elle siffle ; de temps en temps elle jette un œil). Une clé se balance à son crochet.
window.SCENES = window.SCENES || {};
window.SCENES.casiers = S => {
  const { C, K, P } = S;
  const NIGHT = C.NIGHT;
  const bank = (x, r, x0, y0, cols, rows, w, h, fill) => { for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) { const a = x0 + i * w, b = y0 + j * h; P.forme(x, r, [[a, b], [a + w, b], [a + w, b + h], [a, b + h]], P.mix(fill, '#ffffff', 0.12), P.mix(fill, '#000000', 0.3), 4); for (let k = 0; k < 3; k++) K.line(x, r, [[a + 16, b + 16 + k * 8], [a + w - 16, b + 16 + k * 8]], 1.6, C.INK, 0.2); K.blob(x, r, a + w - 16, b + h / 2, 5, 5, C.BRASS, 2); S.text(x, String(100 + j * cols + i + 1), a + w / 2, b + h - 18, 12, C.CREAM); } };
  S.layout('objets'); S.sansFiche();
  S.decor((x, r) => {
    // la consigne : un mur peint en deux tons, des tuyaux au plafond, un néon froid qui grésille, un sol de lino en damier
    P.ciel(x, 0, 960, [[0, '#f0dca8'], [0.55, '#dcbc80'], [0.56, '#4f9a90'], [1, '#2f6c6c']]);
    x.save(); x.globalAlpha = 0.35; for (let i = 0; i < 24; i++) for (let j = 0; j < 5; j++) K.shape(x, r, [[i * 84 + (j % 2) * 42, 540 + j * 84], [i * 84 + 84 + (j % 2) * 42, 540 + j * 84], [i * 84 + 84 + (j % 2) * 42, 624 + j * 84], [i * 84 + (j % 2) * 42, 624 + j * 84]], null, 1.6); x.restore();
    K.line(x, r, [[0, 536], [1920, 534]], 5, C.INK, 1.5);
    [[0, 34, 1920, 30, 16, '#6a7a72'], [0, 70, 1920, 74, 9, '#8a6f5a']].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[2], q[3]]], q[4] + 6, C.INK, 1); K.line(x, r, [[q[0], q[1]], [q[2], q[3]]], q[4], q[5], 1); });
    [520, 880, 1500].forEach(px => P.forme(x, r, [[px - 10, 18], [px + 10, 18], [px + 10, 50], [px - 10, 50]], '#8d98a0', '#4a545c', 3));
    K.line(x, r, [[880, 40], [884, 300]], 12, C.INK, 1); K.line(x, r, [[880, 40], [884, 300]], 7, '#6a7a72', 1);
    // le néon et son abat-jour de tôle
    K.line(x, r, [[600, 80], [600, 176]], 3, C.INK, 0.5); K.line(x, r, [[820, 80], [820, 176]], 3, C.INK, 0.5);
    P.forme(x, r, [[540, 176], [880, 176], [900, 204], [520, 204]], '#6f7d8a', '#3a444c', 4); P.forme(x, r, [[552, 204], [868, 204], [868, 218], [552, 218]], '#f2fff6', '#d6f2e2', 3);
    P.dallage(x, r, 960, 1080, 440, { c0: '#f0e4c4', c1: '#b8503c', n: 22, rows: 3, vy: 760, large: 4200, air: '40,60,70', airA: 0.15 });
    P.ombre(x, 190, 962, 190, 14, 0.6); P.ombre(x, 710, 962, 190, 14, 0.6);
    bank(x, r, 40, 300, 3, 4, 100, 160, '#3f78b8');
    bank(x, r, 560, 300, 3, 4, 100, 160, '#d07a44');
    [[190, 'ENVELOPPES'], [710, 'MALLES']].forEach(q => { P.forme(x, r, [[q[0] - 110, 286], [q[0] + 110, 286], [q[0] + 110, 320], [q[0] - 110, 320]], '#27322e', '#161e1c', 3); S.text(x, q[1], q[0], 304, 18, '#f3ecd8', { spacing: 3 }); });
    // le crochet des clés, entre les deux
    P.forme(x, r, [[374, 318], [506, 318], [506, 336], [374, 336]], '#8a623a', '#4a3020', 3); [400, 430, 470, 490].forEach(cx => K.line(x, r, [[cx, 332], [cx, 346]], 3, C.BRASS, 0.2));
    // un banc, une valise oubliée
    P.ombre(x, 440, 968, 120, 10, 0.5);
    P.ombre(x, 1730, 984, 220, 16, 0.5); [1590, 1880].forEach(q => K.line(x, r, [[q, 850], [q, 980]], 16, C.INK, 0.4)); [720, 780].forEach(q => P.forme(x, r, [[1560, q], [1930, q - 2], [1930, q + 40], [1560, q + 40]], '#c8844c', '#8a5038', 6)); P.forme(x, r, [[1544, 846], [1930, 844], [1930, 876], [1544, 876]], '#e0a060', '#a06040', 6);
    P.forme(x, r, [[1640, 730], [1820, 730], [1820, 846], [1640, 846]], '#c2412b', '#7a2430', 7); K.line(x, r, [[1700, 730], [1704, 704], [1756, 704], [1760, 730]], 8, C.INK, 0.4); [1672, 1788].forEach(q => K.line(x, r, [[q, 732], [q, 844]], 7, '#e0ac35', 0.3)); [[1716, 772, '#f6e8c8'], [1750, 806, '#4f9a90']].forEach(q => K.blob(x, r, q[0], q[1], 16, 13, q[2], 3));
    // la pendule de la consigne, arrêtée
    K.line(x, r, [[1738, 80], [1738, 180]], 7, C.INK, 0.4); P.forme(x, r, K.ellipsePts(1738, 262, 84, 84, 34), '#3f78b8', '#28508a', 7); P.forme(x, r, K.ellipsePts(1738, 262, 66, 66, 34), '#fbf0d4', '#e0cca0', 4); for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6; K.line(x, r, [[1738 + Math.cos(a) * 50, 262 + Math.sin(a) * 50], [1738 + Math.cos(a) * 57, 262 + Math.sin(a) * 57]], 4, C.INK, 0.2); } K.line(x, r, [[1738, 262], [1738, 218]], 5, C.INK, 0.2); K.line(x, r, [[1738, 262], [1768, 276]], 6, C.INK, 0.2);
    // la lumière : le vert froid du néon tombe en cône, le reste de la consigne est dans le noir
    P.lumiere(x, { ombre: '#143844', force: 0.28, flou: 40,
      feux: [{ x: 710, y: 240, r: 200, k: 1 }, { x: 440, y: 900, r: 520, sy: 0.35, k: 0.8 }, { x: 440, y: 620, r: 460, k: 0.55 }],
      formes: [c => P.poly(c, [[552, 214], [868, 214], [1150, 1100], [-90, 1100]], 'rgba(255,255,255,0.85)')] });
    P.rayon(x, [[552, 214], [868, 214], [1150, 1100], [-90, 1100]], '190,255,225', 0.1, 40); P.lueur(x, 710, 214, 260, '200,255,230', 0.5, 0.4);
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.26, 900, 600, 760, 1350, '10,40,50');
  });
  // le néon grésille : deux fois, puis il tient
  const neon = S.piece('neon', -100, 150, 1300, 930, (x, r) => { x.filter = 'blur(40px)'; P.poly(x, [[552, 214], [868, 214], [1150, 1100], [-90, 1100]], 'rgba(200,255,230,0.14)'); x.filter = 'none'; P.halo(x, 710, 214, 230, '210,255,235', 0.5, 0.4); }, { brut: 1 });
  S.calque({ frames: [neon, '', neon, '', neon], durees: [4.6, 0.07, 0.1, 0.05, 2.2], sons: ['', 'neon', '', '', ''], volume: 0.12 });
  // un casier ouvert de chaque côté : la porte bat, dedans on voit ce qu'il y a
  const env = S.piece('casier_enveloppe', 130, 610, 160, 190, (x, r) => { S.box(x, r, 140, 620, 240, 780, '#1d1a23', 4); K.shape(x, r, [[154, 680], [226, 672], [230, 730], [158, 736]], C.CREAM, 3); K.line(x, r, [[158, 682], [192, 706], [226, 676]], 1.8, C.INK, 0.2); K.blob(x, r, 192, 706, 7, 7, C.RED, 2);
    K.shape(x, r, [[240, 620], [286, 634], [286, 790], [240, 780]], '#3f78b8', 4); });
  const trunk = S.piece('casier_malle', 650, 610, 160, 190, (x, r) => { S.box(x, r, 660, 620, 760, 780, '#1d1a23', 4); S.box(x, r, 672, 690, 748, 770, '#7a4a2a', 4); K.line(x, r, [[672, 712], [748, 712]], 3, C.BRASS, 0.2); K.blob(x, r, 710, 712, 6, 6, C.BRASS, 2);
    K.shape(x, r, [[760, 620], [806, 634], [806, 790], [760, 780]], '#d07a44', 4); });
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
