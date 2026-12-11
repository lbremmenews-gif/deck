// Le Trésor des Templiers : une crypte sous une chapelle de village, un code peint en rouge sur le mur, une flèche, un parchemin du
// « descendant (très) direct ». Mise en page « heros » : on désigne qui creuse. À gauche, la pelle plantée dans la terre fraîchement retournée,
// les bougies qui tremblent, l'eau qui goutte.
window.SCENES = window.SCENES || {};
window.SCENES.templiers = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    x.fillStyle = '#5a5048'; x.fillRect(0, 0, 1920, 1080);
    for (let row = 0; row < 8; row++) for (let i = -1; i < 12; i++) { const y0 = row * 86, x0 = i * 170 + (row % 2) * 85; S.box(x, r, x0, y0, x0 + 170, y0 + 86, null, 1.4); }
    K.shape(x, r, [[-10, 690], [1930, 690], [1930, 1090], [-10, 1090]], '#3e3630', 5);
    S.bande(x, r, 'dalle', { fill: '#8a7d6c' });
    // le code peint, et la flèche vers le bas
    S.text(x, 'P.S. — 1 + 3 = TRÉSOR', 1720, 372, 22, C.RED, { rot: -0.04 });
    // la terre retournée et la pelle
    K.blob(x, r, 250, 930, 200, 54, '#4a3a2a', 6);
    for (let k = 0; k < 9; k++) K.blob(x, r, 90 + r() * 320, 900 + r() * 50, 12, 8, '#3a2c20', 2);
    K.line(x, r, [[290, 900], [330, 560]], 9, C.WOOD, 0.2); K.shape(x, r, [[260, 880], [320, 890], [312, 960], [262, 950]], '#9a9a9a', 4); K.line(x, r, [[316, 566], [348, 572]], 8, C.WOOD, 0.2);
    // le parchemin cloué
    K.shape(x, r, [[60, 360], [300, 350], [306, 520], [64, 530]], '#efe3c0', 4);
    ['ICI EST CACHÉ', 'LE TRÉSOR', 'DES TEMPLIERS'].forEach((l, i) => S.text(x, l, 183, 392 + i * 28, 16, C.INK, { spacing: 1 }));
    S.text(x, '— un descendant (très) direct', 183, 490, 12, C.INK, { italic: 1 });
    K.line(x, r, [[380, 380], [420, 380], [420, 780]], 5, C.RED, 0.3); K.shape(x, r, [[404, 770], [436, 770], [420, 800]], C.RED, 3);
    S.enseigne(x, r, 'pierre', { fill: '#cfc4ae' });
  });
  // les bougies : elles tremblent
  const flame = k => S.piece('bougies_' + k, 50, 540, 200, 160, (x, r) => [80, 140, 200].forEach((cx, i) => { S.box(x, r, cx - 9, 600, cx + 9, 670, '#f1e7cf', 3); K.blob(x, r, cx + ((i + k) % 2 ? 2 : -2), 588, 7, 13, '#ffd04a', 2); S.glow(x, cx, 590, 40, 0.4, '255,210,120'); }));
  S.calque({ frames: [flame(0), flame(1)], durees: [0.18, 0.22] });
  S.bruit('goutte', 4.5, 0.25, 1);
};
