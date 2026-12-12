// Le Guichet : un guichet au milieu du chemin. Derrière la vitre, personne. Un formulaire, un crayon au bout d'une ficelle qui se balance,
// une sonnette que personne ne touche et qui sonne quand même.
window.SCENES = window.SCENES || {};
window.SCENES.guichet = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  S.decor((x, r) => {
    // un guichet au milieu de nulle part : un grand ciel de fin d'après-midi, des nuages hauts comme des montagnes, une route jusqu'à l'horizon
    P.ciel(x, 0, 700, [[0, '#3f7f9c'], [0.55, '#9cc4c0'], [0.9, '#f4e2b0'], [1, '#f7c890']]);
    P.lueur(x, 1500, 640, 700, '255,200,130', 0.45, 0.6);
    [[1640, 560, 520, 150, '#fbf0d6'], [1180, 640, 460, 100, '#f6e2c0'], [520, 600, 640, 170, '#fbf0d6'], [150, 660, 380, 90, '#f6e2c0'], [1000, 330, 300, 60, '#fbf0d6'], [1500, 250, 220, 44, '#fbf0d6']].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], q[4], 4, { ventre: '240,150,120', ventreA: 0.55 }));
    P.collines(x, r, 690, 50, [0.2, 0.5, 0.9, 0.9, 0.3, 0.2, 0.7, 0.8, 0.3], '#b08a7a', '#c9a888', 3, 720);
    P.forme(x, r, [[-10, 700], [1930, 694], [1930, 1090], [-10, 1090]], '#e9d6a6', '#a8844a', 6);
    // le chemin file vers le guichet, à gauche : ses bords ne passent pas sous la ligne du bas (x 850 à 1470, y 962 : retour du PC)
    P.forme(x, r, [[930, 700], [990, 700], [720, 1090], [180, 1090]], '#f6ecd0', '#d9c69a', 3);
    for (let i = 0; i < 60; i++) { const gx = r() * 1920, gy = 720 + r() * 340; K.line(x, r, [[gx - 6, gy], [gx + 6, gy]], 1.6, '#8a6a3a', 0.5); }
    P.herbe(x, r, 0, 720, 1920, 1070, 50, '#6a5a2a', 12);
    [[1500, 640], [1700, 640], [1850, 640]].forEach(q => { P.ombre(x, q[0] - 30, q[1] + 64, 46, 6, 0.35); K.line(x, r, [[q[0], q[1]], [q[0], q[1] + 60]], 7, C.INK, 0.2); K.blob(x, r, q[0], q[1] - 4, 9, 9, C.BRASS, 2.5); K.blob(x, r, q[0], q[1] + 62, 16, 5, C.BRASS, 2.5); });
    K.line(x, r, [[1500, 650], [1600, 676], [1700, 650], [1775, 672], [1850, 650]], 5, C.INK, 0.6); K.line(x, r, [[1500, 650], [1600, 676], [1700, 650], [1775, 672], [1850, 650]], 2.5, C.RED, 0.6);
    S.bande(x, r, 'dalle');
    // l'ombre longue de la cabine
    x.save(); x.globalAlpha = 0.3; x.filter = 'blur(8px)'; P.poly(x, [[70, 960], [450, 960], [130, 1080], [-260, 1080]], '#4a2c20'); x.restore();
    // le guichet : une cabine de tôle verte, son auvent rayé, une vitre où personne n'attend, une tablette
    P.forme(x, r, [[70, 330], [450, 330], [450, 960], [70, 960]], '#9ab4a4', '#4a6658', 7, [70, 0, 450, 0]);
    for (let i = 1; i < 7; i++) { x.save(); x.globalAlpha = 0.4; K.line(x, r, [[70 + i * 54, 690], [70 + i * 54, 954]], 2, C.INK, 1); x.restore(); }
    P.dans(x, r, [[100, 360], [420, 360], [420, 640], [100, 640]], 5, () => { P.ciel(x, 360, 640, [[0, '#f6fff2'], [1, '#b8d8cc']], 100, 420);
      x.save(); x.globalAlpha = 0.6; P.forme(x, r, [[150, 640], [156, 520], [200, 470], [250, 470], [294, 520], [300, 640]], '#5a7a70', '#3a5a50', 0); x.restore();   // une chaise vide derrière la vitre
      x.save(); x.globalAlpha = 0.4; x.fillStyle = '#ffffff'; x.beginPath(); x.moveTo(120, 360); x.lineTo(210, 360); x.lineTo(140, 640); x.lineTo(100, 640); x.closePath(); x.fill(); x.beginPath(); x.moveTo(330, 360); x.lineTo(360, 360); x.lineTo(300, 640); x.lineTo(280, 640); x.closePath(); x.fill(); x.restore(); });
    K.ring(x, r, 260, 520, 34, 34, 22, 22, '#d6ece4', 3);
    P.forme(x, r, [[50, 640], [470, 640], [470, 680], [50, 680]], '#8a6a4a', '#4a3020', 5);
    P.dans(x, r, [[30, 300], [490, 300], [506, 356], [14, 356]], 5, () => { for (let i = 0; i < 10; i++) { x.fillStyle = i % 2 ? '#f3ecd8' : '#c2412b'; x.fillRect(10 + i * 50, 296, 50, 64); } });
    for (let i = 0; i < 10; i++) K.shape(x, r, [[14 + i * 49.2, 356], [14 + (i + 1) * 49.2, 356], [14 + (i + 0.5) * 49.2, 376]], i % 2 ? '#f3ecd8' : '#c2412b', 3);
    // l'enseigne est clouée sur l'auvent, sous la feuille des PV (qui descend jusqu'à y 280, son ombre jusqu'à 292) : plus haut, la feuille lui coupait le haut des lettres
    P.forme(x, r, [[150, 293], [370, 293], [370, 327], [150, 327]], '#f5ecd6', '#dccba4', 4); S.text(x, 'GUICHET', 260, 311, 22, C.INK, { spacing: 8 });
    // le formulaire, la sonnette
    K.shape(x, r, [[150, 610], [290, 604], [296, 650], [154, 656]], '#f6efdc', 3);
    S.text(x, 'DÉNONCIATION', 222, 622, 11, C.RED, { rot: -0.04, spacing: 1 }); [632, 642].forEach(yy => K.line(x, r, [[166, yy + 2], [280, yy - 2]], 1.2, C.INK, 0.2));
    K.blob(x, r, 390, 632, 26, 8, C.INK, 0);
    // la lumière du soir : tout se dore, les coins tombent dans le mauve
    P.voile(x, '#ffb070', 0.1, 'soft-light');
    P.lumiere(x, { ombre: '#3a1c40', force: 0.3, feux: [{ x: 1300, y: 560, r: 1200, k: 1 }, { x: 260, y: 500, r: 300, k: 0.8, c: '220,255,240', a: 0.14 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 0.8 }] });
    S.fiche(x);
    S.enseigne(x, r, 'pierre');
    S.cartel(x, r);
    P.vignette(x, 0.45, 960, 560, 720, 1350, '40,16,40');
  });
  const pencil = S.piece('crayon', 300, 640, 70, 200, (x, r) => { K.line(x, r, [[334, 650], [334, 760]], 1.6, C.INK, 0.3); K.shape(x, r, [[328, 760], [340, 760], [340, 820], [334, 834], [328, 820]], C.YELLOW, 2.5); });
  S.calque({ frames: [pencil], rot: 14, rotT: 2.8, px: 0.49, py: 0.05 });
  const bell = k => S.piece('sonnette_' + k, 350, 580, 80, 60, (x, r) => { K.shape(x, r, [[366, 630], [370, 610], [390, 600 - k * 4], [410, 610], [414, 630]], C.BRASS, 3); K.blob(x, r, 390, 598 - k * 6, 5, 4, C.INK, 0); });
  S.calque({ frames: [bell(1), bell(0)], durees: [0.15, 9.85], sons: ['sonnette', ''], volume: 0.2, phase: 0.2 });
  const flick = S.piece('neon', 100, 360, 320, 280, (x, r) => { x.fillStyle = 'rgba(255,255,255,0.35)'; x.fillRect(102, 362, 316, 276); });
  S.calque({ frames: ['', flick, '', flick, ''], durees: [4, 0.06, 0.08, 0.05, 1.5] });
};
