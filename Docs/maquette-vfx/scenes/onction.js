// L'Onction : une fiole d'huile tiède, assez pour un seul front, sur une pierre d'autel. Une goutte se forme, tombe, la lumière respire.
window.SCENES = window.SCENES || {};
window.SCENES.onction = S => {
  const { C, K } = S;
  const OIL = '#d9a531';
  S.layout('heros');
  S.decor((x, r) => {
    x.fillStyle = '#cbbd9c'; x.fillRect(0, 0, 1920, 1080);
    for (let row = 0; row < 12; row++) for (let i = -1; i < 12; i++) { const y0 = row * 92, x0 = i * 180 + (row % 2) * 90; S.box(x, r, x0, y0, x0 + 180, y0 + 92, null, 1.4); }
    // la niche
    K.shape(x, r, [[60, 980], [60, 420], [260, 300], [460, 420], [460, 980]], '#8d7f66', 7);
    K.shape(x, r, [[90, 980], [90, 440], [260, 336], [430, 440], [430, 980]], '#5e5244', 4);
    S.glow(x, 260, 640, 300, 0.4, '255,214,130');
    // l'autel
    S.box(x, r, 110, 760, 410, 980, '#d8ccb0', 6); S.box(x, r, 90, 740, 430, 772, '#e8dfc8', 5);
    K.blob(x, r, 260, 860, 30, 30, null, 3); K.line(x, r, [[260, 836], [260, 884]], 3, C.INK, 0.2); K.line(x, r, [[240, 856], [280, 856]], 3, C.INK, 0.2);
    // la petite flaque, sous la fiole
    K.blob(x, r, 290, 742, 34, 6, OIL, 2);
    K.shape(x, r, [[-10, 980], [1930, 976], [1930, 1090], [-10, 1090]], '#8d7f66', 6);
    S.bande(x, r, 'dalle');
    S.vignette(x, 0.35, 700, 560, 420, 1250);
    S.enseigne(x, r, 'parchemin');
  });
  // la fiole, penchée sur le bord de l'autel
  const vial = S.piece('fiole', 150, 560, 220, 200, (x, r) => {
    x.save(); x.translate(240, 690); x.rotate(0.5);
    K.shape(x, r, [[-34, -10], [34, -10], [44, 40], [-44, 40]], '#e8f0e8', 5); K.shape(x, r, [[-36, 8], [36, 8], [44, 40], [-44, 40]], OIL, 3);
    S.box(x, r, -12, -50, 12, -10, '#e8f0e8', 4); S.box(x, r, -14, -62, 14, -48, '#7a4a2a', 3);
    x.restore();
  });
  const glow = S.piece('halo', 60, 480, 400, 360, (x, r) => S.glow(x, 250, 680, 190, 0.45, '255,226,150'));
  S.calque({ frames: [glow], alphaMin: 0.3, alphaT: 3.4 });
  S.calque({ frames: [vial], rot: 1.2, rotT: 5, px: 0.4, py: 0.8 });
  const drop = k => S.piece('goutte_' + k, 250, 690, 80, 70, (x, r) => K.blob(x, r, 290, 704 + k * 18, 5 + k, 7 + k * 2, OIL, 2));
  S.calque({ frames: [drop(0), drop(1), drop(2), ''], durees: [2.6, 0.25, 0.12, 2.4], sons: ['', '', 'goutte', ''], volume: 0.35 });
};
