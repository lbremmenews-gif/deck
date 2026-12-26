// Le Trou : à force de gommer, on a troué la page. Dessous, c'est creux. Quelque chose y sourit, s'efface, revient.
window.SCENES = window.SCENES || {};
window.SCENES.trou = S => {
  const { C, K, P } = S;
  const HOLE = [[100, 470], [170, 400], [280, 390], [380, 430], [440, 520], [430, 640], [380, 760], [270, 820], [160, 790], [90, 690], [70, 580]];
  S.layout('heros'); S.sansFiche();
  const CX = 265, CY = 605, ring = k => HOLE.map(q => [CX + (q[0] - CX) * k + (1 - k) * 14, CY + (q[1] - CY) * k + (1 - k) * 18]);
  S.decor((x, r) => {
    // la page elle-même : du papier ligné, des lignes gommées, la lampe de celui qui lit
    P.ciel(x, 0, 1080, [[0, '#f6ecd2'], [1, '#e6d6ae']]);
    S.shadow(x, 0.2, () => { for (let yy = 120; yy < 1080; yy += 44) { x.fillStyle = C.BLUE; x.fillRect(0, yy, 1920, 1.6); } x.fillStyle = C.RED; x.fillRect(500, 0, 2.4, 1080); });
    S.shadow(x, 0.5, () => { for (let i = 0; i < 60; i++) { const a = r() * Math.PI * 2, d = 210 + r() * 150; K.line(x, r, [[CX + Math.cos(a) * d, CY + Math.sin(a) * d], [CX + Math.cos(a) * (d + 40), CY + Math.sin(a) * (d + 26)]], 9, '#f8f0da', 1); } });
    S.shadow(x, 0.3, () => { for (let i = 0; i < 22; i++) { const a = r() * Math.PI * 2, d = 230 + r() * 120; K.line(x, r, [[CX + Math.cos(a) * d, CY + Math.sin(a) * d], [CX + Math.cos(a + 0.3) * (d + 10), CY + Math.sin(a + 0.3) * (d + 10)]], 2, '#8d8170', 1); } });
    // le trou : sous la page il y a d'autres pages, déchirées elles aussi, de plus en plus sombres, puis plus rien
    K.shape(x, r, HOLE, '#d9c9a2', 6);
    [[0.9, '#bfae88'], [0.78, '#948466'], [0.66, '#5e5248'], [0.54, '#2c2630'], [0.42, '#0c0a10']].forEach((q, i) => { K.shape(x, r, ring(q[0]), q[1], 3.5 - i * 0.3); });
    x.save(); K.wobblyPath(x, HOLE, r, 2, true); x.clip(); P.ombre(x, CX - 60, CY - 90, 330, 250, 0.55, '10,6,20'); P.etoiles(x, r, 12, 200, 560, 330, 680, '#8d88a8'); x.restore();
    HOLE.forEach((q, i) => { const n = HOLE[(i + 1) % HOLE.length]; K.shape(x, r, [q, [(q[0] + n[0]) / 2 + (q[1] - n[1]) * 0.14, (q[1] + n[1]) / 2 - (q[0] - n[0]) * 0.14], n], '#f1e4c2', 3); });
    K.shape(x, r, HOLE, null, 5);
    // la gomme et ses miettes, le crayon
    P.ombre(x, 386, 936, 90, 20, 0.4);
    x.save(); x.translate(380, 920); x.rotate(-0.3); P.forme(x, r, [[-70, -26], [70, -26], [70, 26], [-70, 26]], '#f0b4ae', '#c98a88', 5); P.forme(x, r, [[-70, -26], [-10, -26], [-10, 26], [-70, 26]], '#4a709a', '#2f4a72', 5); x.restore();
    [[460, 880], [470, 940], [200, 880], [120, 860], [520, 900], [150, 910], [300, 870]].forEach(q => K.blob(x, r, q[0], q[1], 7, 4, '#e0a3a0', 2));
    x.save(); x.translate(1740, 880); x.rotate(-0.5); P.ombre(x, 10, 16, 170, 14, 0.35); P.forme(x, r, [[-150, -11], [110, -11], [110, 11], [-150, 11]], '#f2c63a', '#c9962f', 4); K.shape(x, r, [[110, -11], [150, 0], [110, 11]], '#f1dfb4', 4); K.shape(x, r, [[138, -4], [150, 0], [138, 4]], C.INK, 0); P.forme(x, r, [[-150, -11], [-176, -11], [-176, 11], [-150, 11]], '#f0b4ae', '#c98a88', 4); x.restore();
    S.bande(x, r, 'dalle', { fill: '#f3e8c8', ombre: 0.3 });
    // la lumière : une lampe en haut à droite ; le trou, lui, ne prend pas la lumière
    P.lumiere(x, { ombre: '#3a2a30', force: 0.38, feux: [{ x: 1300, y: 300, r: 1300, k: 1, c: '255,236,190', a: 0.12 }, { x: 600, y: 760, r: 700, k: 0.6 }] });
    x.save(); K.wobblyPath(x, ring(0.6), r, 2, true); x.clip(); P.ombre(x, CX, CY, 200, 160, 0.7, '4,2,10'); x.restore();
    S.fiche(x);
    S.enseigne(x, r, 'parchemin');
    P.vignette(x, 0.4, 960, 560, 760, 1400, '40,24,24');
  });
  const grin = k => S.piece('sourire_' + k, 120, 480, 300, 260, (x, r) => {
    const w = 80 + k * 26;
    K.shape(x, r, [[270 - w, 640], [270, 650 + k * 24], [270 + w, 640], [270 + w * 0.7, 668 + k * 16], [270, 690 + k * 26], [270 - w * 0.7, 668 + k * 16]], C.CREAM, 3);
    for (let i = -3; i <= 3; i++) K.line(x, r, [[270 + i * w * 0.24, 652 + k * 10 - Math.abs(i) * 4], [270 + i * w * 0.24, 676 + k * 18 - Math.abs(i) * 5]], 2, C.INK, 0.2);
  });
  const eyes = k => S.piece('yeux_' + k, 150, 500, 240, 100, (x, r) => { [[220, 556], [320, 556]].forEach(q => K.almond(x, r, q[0], q[1], 22, 12, C.YELLOW, 0, 1, k ? 0.1 : 1)); });
  S.calque({ frames: ['', grin(0), grin(1), grin(1), grin(0), ''], durees: [2.2, 0.3, 1.8, 0.2, 0.3, 1.2], sons: ['', 'murmure', '', '', '', ''], volume: 0.3 });
  S.calque({ frames: [eyes(0), eyes(1), eyes(0), '', eyes(0)], durees: [2.4, 0.12, 1.9, 1.3, 0.28] });
  const crumb = S.piece('miette', 300, 380, 40, 40, (x, r) => K.blob(x, r, 320, 400, 6, 4, '#c99a9a', 2));
  S.calque({ frames: [crumb, ''], durees: [1.4, 0.6], bob: 60, bobT: 4, alphaMin: 0.2, alphaT: 2 });
};
