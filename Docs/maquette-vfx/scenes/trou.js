// Le Trou : à force de gommer, on a troué la page. Dessous, c'est creux. Quelque chose y sourit, s'efface, revient.
window.SCENES = window.SCENES || {};
window.SCENES.trou = S => {
  const { C, K } = S;
  const HOLE = [[100, 470], [170, 400], [280, 390], [380, 430], [440, 520], [430, 640], [380, 760], [270, 820], [160, 790], [90, 690], [70, 580]];
  S.layout('heros');
  S.decor((x, r) => {
    // la page elle-même : du papier, des lignes gommées
    x.fillStyle = '#efe4c8'; x.fillRect(0, 0, 1920, 1080);
    S.shadow(x, 0.12, () => { for (let yy = 120; yy < 1080; yy += 44) { x.fillStyle = C.BLUE; x.fillRect(0, yy, 1920, 1.5); } x.fillStyle = C.RED; x.fillRect(500, 0, 2, 1080); });
    S.shadow(x, 0.35, () => { for (let i = 0; i < 40; i++) { const a = r() * Math.PI * 2, d = 210 + r() * 120; K.line(x, r, [[260 + Math.cos(a) * d, 600 + Math.sin(a) * d], [260 + Math.cos(a) * (d + 30), 600 + Math.sin(a) * (d + 20)]], 6, '#d4c6a2', 1); } });
    // le trou : noir, ses bords en papier relevé
    K.shape(x, r, HOLE, C.DARK, 6);
    HOLE.forEach((q, i) => { const n = HOLE[(i + 1) % HOLE.length]; K.shape(x, r, [q, [(q[0] + n[0]) / 2 + (q[1] - n[1]) * 0.12, (q[1] + n[1]) / 2 - (q[0] - n[0]) * 0.12], n], '#e6d8b4', 3); });
    // la gomme, et ses miettes
    x.save(); x.translate(380, 920); x.rotate(-0.3); S.box(x, r, -70, -26, 70, 26, '#e0a3a0', 5); S.box(x, r, -70, -26, -10, 26, '#3e5d7a', 5); x.restore();
    [[460, 880], [470, 940], [200, 880], [120, 860], [520, 900]].forEach(q => K.blob(x, r, q[0], q[1], 7, 4, '#c99a9a', 2));
    S.bande(x, r, 'dalle', { fill: '#e8dcbc' });
    S.enseigne(x, r, 'parchemin');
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
