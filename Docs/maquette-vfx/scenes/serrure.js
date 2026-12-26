// Le Trou de Serrure : une porte, et derrière, des voix qui parlent de vous. Le trou de la serrure s'allume et s'éteint, des ombres passent sous la porte.
window.SCENES = window.SCENES || {};
window.SCENES.serrure = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  const FAN = [[96, 984], [424, 984], [640, 1100], [-120, 1100]];
  S.decor((x, r) => {
    // le couloir du Carole Hotel : papier peint rouge sang à médaillons, lambris, moquette usée, deux appliques qui n'éclairent pas grand-chose
    P.ciel(x, 0, 700, [[0, '#d85a44'], [1, '#a83440']]);
    for (let i = 0; i < 32; i++) { x.save(); x.globalAlpha = 0.25; x.fillStyle = i % 2 ? '#8a2434' : '#f0906c'; x.fillRect(i * 62 - 4, 0, 8, 560); x.restore(); }
    for (let j = 0; j < 6; j++) for (let i = 0; i < 31; i++) { const cx = 31 + i * 62, cy = 50 + j * 100 + (i % 2) * 50; x.save(); x.globalAlpha = 0.75; K.shape(x, r, [[cx, cy - 16], [cx + 9, cy], [cx, cy + 16], [cx - 9, cy]], '#c9a24a', 0); x.restore(); }
    P.forme(x, r, [[-10, 560], [1930, 560], [1930, 702], [-10, 702]], '#b06c40', '#743c30', 5); for (let i = 0; i < 14; i++) K.shape(x, r, [[i * 150 + 16, 586], [i * 150 + 134, 586], [i * 150 + 134, 684], [i * 150 + 16, 684]], null, 2.2);
    P.forme(x, r, [[-10, 548], [1930, 548], [1930, 570], [-10, 570]], '#e0a058', '#a8683c', 5);
    P.forme(x, r, [[-10, 0], [1930, 0], [1930, 26], [-10, 26]], '#b06c40', '#743c30', 5);
    // la moquette : un chemin à losanges, râpé au milieu
    P.forme(x, r, [[-10, 700], [1930, 696], [1930, 1090], [-10, 1090]], '#a83a48', '#6a2038', 6);
    for (let j = 0; j < 5; j++) for (let i = 0; i < 26; i++) { const cy = 740 + j * 76, cx = i * 80 + (j % 2) * 40; x.save(); x.globalAlpha = 0.6; K.shape(x, r, [[cx, cy - 22 - j * 3], [cx + 26 + j * 3, cy], [cx, cy + 22 + j * 3], [cx - 26 - j * 3, cy]], '#c9a24a', 2); x.restore(); }
    S.bande(x, r, 'planches', { fill: '#f0d8a8' });   // un banc clair : sur le bois sombre, le « toi » gris ne se lisait plus (retour du PC)
    // d'autres portes, plus loin, et un cadre où quelqu'un vous regarde
    [1700].forEach(dx => { P.forme(x, r, [[dx, 330], [dx + 190, 330], [dx + 190, 700], [dx, 700]], '#c07a48', '#7a4434', 7); K.shape(x, r, [[dx + 22, 356], [dx + 168, 356], [dx + 168, 500], [dx + 22, 500]], null, 2.5); K.shape(x, r, [[dx + 22, 530], [dx + 168, 530], [dx + 168, 680], [dx + 22, 680]], null, 2.5); K.blob(x, r, dx + 26, 520, 8, 8, C.BRASS, 2.5); S.text(x, '113', dx + 95, 380, 20, C.BRASS, { spacing: 3 }); });
    P.forme(x, r, [[1560, 380], [1676, 380], [1676, 520], [1560, 520]], '#c9a24a', '#8a6a26', 5); P.forme(x, r, [[1574, 394], [1662, 394], [1662, 506], [1574, 506]], '#2a2230', '#17121c', 3); P.oeil(x, r, 1618, 450, 26, '#c2412b', 1, { fente: 1 });
    // la porte 112
    P.forme(x, r, [[60, 280], [460, 280], [460, 996], [60, 996]], '#8a5038', '#5a3030', 6);
    P.forme(x, r, [[80, 300], [440, 300], [440, 990], [80, 990]], '#c88450', '#8a5038', 7, [80, 0, 440, 0]);
    [[110, 330, 410, 600], [110, 640, 410, 960]].forEach(p => { P.forme(x, r, [[p[0], p[1]], [p[2], p[1]], [p[2], p[3]], [p[0], p[3]]], '#d89860', '#a0603c', 4); K.shape(x, r, [[p[0] + 16, p[1] + 16], [p[2] - 16, p[1] + 16], [p[2] - 16, p[3] - 16], [p[0] + 16, p[3] - 16]], null, 2); });
    K.blob(x, r, 400, 620, 16, 16, C.BRASS, 3); K.blob(x, r, 395, 615, 5, 5, '#fbe6a0', 0);
    K.shape(x, r, [[384, 640], [416, 640], [414, 700], [386, 700]], C.BRASS, 3);
    K.blob(x, r, 400, 660, 6, 6, C.DARK, 0); K.shape(x, r, [[396, 662], [404, 662], [406, 688], [394, 688]], C.DARK, 0);
    P.forme(x, r, [[212, 338], [308, 338], [308, 384], [212, 384]], '#f0c552', '#a87a22', 3); S.text(x, '112', 260, 362, 28, C.INK, { spacing: 4 });
    // les deux appliques
    [[490, 0], [1576, 1]].forEach(q => { K.shape(x, r, [[q[0] - 8, 420], [q[0] + 8, 420], [q[0] + 8, 470], [q[0] - 8, 470]], C.BRASS, 3); P.forme(x, r, [[q[0] - 22, 372], [q[0] + 22, 372], [q[0] + 14, 424], [q[0] - 14, 424]], '#f6e7b4', '#d9a868', 3.5); });
    // la lumière : le couloir est presque noir ; les appliques font deux ronds jaunes, la lumière passe sous la porte 112
    P.lumiere(x, { ombre: '#4a1430', force: 0.28, flou: 16,
      feux: [{ x: 490, y: 400, r: 330, k: 0.95, c: '255,190,100', a: 0.3 }, { x: 1576, y: 400, r: 330, k: 0.95, c: '255,190,100', a: 0.3 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 260, y: 640, r: 380, k: 0.45 }],
      formes: [c => P.poly(c, FAN, '#fff')] });
    P.rayon(x, FAN, '255,226,150', 0.3, 14);
    S.fiche(x);
    S.enseigne(x, r, 'bois', { wood: '#3a2618' });
    S.cartel(x, r);
    P.vignette(x, 0.28, 960, 560, 780, 1380, '60,10,30');
  });
  // l'applique de droite grésille ; celle de gauche tient
  S.halo(490, 400, 190, { min: 0.75, T: 3 });
  const app = S.piece('applique', 1386, 210, 380, 380, (x, r) => P.halo(x, 1576, 400, 190, '255,190,100', 0.6), { brut: 1 });
  S.calque({ frames: [app, '', app, '', app], durees: [3.3, 0.08, 0.12, 0.06, 1.9], sons: ['', 'neon', '', '', ''], volume: 0.1 });
  const lit = S.piece('serrure', 360, 620, 80, 100, (x, r) => { P.halo(x, 400, 672, 40, '255,226,150', 0.9); K.blob(x, r, 400, 660, 6, 6, '#fff2c0', 0); K.shape(x, r, [[396, 662], [404, 662], [406, 688], [394, 688]], '#fff2c0', 0); });
  const eye = S.piece('oeil', 360, 620, 80, 100, (x, r) => { K.blob(x, r, 400, 660, 6, 6, '#fff2c0', 0); K.blob(x, r, 400, 662, 4, 4, C.BLUE, 0); K.shape(x, r, [[396, 662], [404, 662], [406, 688], [394, 688]], C.DARK, 0); });
  S.calque({ frames: [lit, '', lit, eye, lit], durees: [2.5, 0.4, 1.6, 0.8, 1.2], sons: ['murmure', '', '', 'paupiere', ''], volume: 0.25 });
  const under = S.piece('dessous', 90, 975, 340, 20, (x, r) => { x.fillStyle = 'rgba(255,226,150,0.9)'; x.fillRect(96, 980, 328, 8); });
  const feet = k => S.piece('pieds_' + k, 90, 975, 340, 20, (x, r) => { x.fillStyle = 'rgba(255,226,150,0.9)'; x.fillRect(96, 980, 328, 8); x.fillStyle = C.DARK; x.fillRect(130 + k * 120, 978, 40, 12); x.fillRect(190 + k * 120, 978, 40, 12); });
  S.calque({ frames: [under, feet(0), feet(1), under], durees: [2.2, 0.5, 0.5, 2.4] });
};
