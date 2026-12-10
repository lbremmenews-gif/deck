// Le Trou de Serrure : une porte, et derrière, des voix qui parlent de vous. Le trou de la serrure s'allume et s'éteint, des ombres passent sous la porte.
window.SCENES = window.SCENES || {};
window.SCENES.serrure = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    // le papier peint d'un couloir d'hôtel
    x.fillStyle = '#7a3a34'; x.fillRect(0, 0, 1920, 1080);
    for (let i = 0; i < 32; i++) K.line(x, r, [[i * 62, 0], [i * 62, 700]], 3, '#6a302b', 0.4);
    for (let j = 0; j < 7; j++) for (let i = 0; i < 31; i++) { const cx = 31 + i * 62, cy = 60 + j * 100 + (i % 2) * 50; K.blob(x, r, cx, cy, 6, 9, '#8f4a40', 0); }
    K.shape(x, r, [[-10, 690], [1930, 686], [1930, 1090], [-10, 1090]], '#4a3328', 6);
    S.bande(x, r, 'planches');
    // la porte
    S.box(x, r, 80, 300, 440, 990, '#5b3f2a', 7);
    [[110, 330, 410, 600], [110, 640, 410, 960]].forEach(p => S.box(x, r, p[0], p[1], p[2], p[3], '#6b4c33', 3));
    S.box(x, r, 60, 280, 460, 300, '#3a2b2c', 4);
    K.blob(x, r, 400, 620, 16, 16, C.BRASS, 3);
    // la serrure : la plaque, le trou
    K.shape(x, r, [[384, 640], [416, 640], [414, 700], [386, 700]], C.BRASS, 3);
    K.blob(x, r, 400, 660, 6, 6, C.DARK, 0); K.shape(x, r, [[396, 662], [404, 662], [406, 688], [394, 688]], C.DARK, 0);
    S.text(x, '112', 260, 360, 30, C.BRASS, { spacing: 4 });
    S.vignette(x, 0.45, 960, 560, 420, 1250);
    S.enseigne(x, r, 'bois');
  });
  const lit = S.piece('serrure', 360, 620, 80, 100, (x, r) => { S.glow(x, 400, 672, 40, 0.8, '255,226,150'); K.blob(x, r, 400, 660, 6, 6, '#fff2c0', 0); K.shape(x, r, [[396, 662], [404, 662], [406, 688], [394, 688]], '#fff2c0', 0); });
  const eye = S.piece('oeil', 360, 620, 80, 100, (x, r) => { K.blob(x, r, 400, 660, 6, 6, '#fff2c0', 0); K.blob(x, r, 400, 662, 4, 4, C.BLUE, 0); K.shape(x, r, [[396, 662], [404, 662], [406, 688], [394, 688]], C.DARK, 0); });
  S.calque({ frames: [lit, '', lit, eye, lit], durees: [2.5, 0.4, 1.6, 0.8, 1.2], sons: ['murmure', '', '', 'paupiere', ''], volume: 0.25 });
  const under = S.piece('dessous', 90, 975, 340, 20, (x, r) => { x.fillStyle = 'rgba(255,226,150,0.9)'; x.fillRect(96, 980, 328, 8); });
  const feet = k => S.piece('pieds_' + k, 90, 975, 340, 20, (x, r) => { x.fillStyle = 'rgba(255,226,150,0.9)'; x.fillRect(96, 980, 328, 8); x.fillStyle = C.DARK; x.fillRect(130 + k * 120, 978, 40, 12); x.fillRect(190 + k * 120, 978, 40, 12); });
  S.calque({ frames: [under, feet(0), feet(1), under], durees: [2.2, 0.5, 0.5, 2.4] });
};
