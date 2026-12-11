// Le Studio Lunaire (le « faux alunissage ») : un hangar, de la poussière grise, un drapeau qui flotte sans vent, un module en papier alu.
// Mise en page « heros » : on désigne l'astronaute. À gauche, la caméra sur son pied, son voyant rouge « REC » ; le clap claque ; un projecteur.
window.SCENES = window.SCENES || {};
window.SCENES.lune = S => {
  const { C, K } = S;
  S.layout('heros');
  S.decor((x, r) => {
    x.fillStyle = '#3a3640'; x.fillRect(0, 0, 1920, 1080);
    // les poutres du hangar
    for (let i = 0; i < 9; i++) K.line(x, r, [[i * 240, 0], [i * 240 + 120, 360]], 5, '#2a2730', 0.3);
    K.line(x, r, [[0, 360], [1920, 360]], 8, '#2a2730', 0.2);
    // le sol lunaire, gris, et ses cratères
    K.shape(x, r, [[-10, 640], [600, 600], [1300, 630], [1930, 600], [1930, 1090], [-10, 1090]], '#b8b6b0', 6);
    [[700, 900, 70], [1400, 960, 90], [1100, 860, 40]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[2] * 0.3, '#a2a09a', 3));
    S.bande(x, r, 'dalle', { fill: '#c9c7c0' });
    // le module en papier alu, au fond à droite
    S.box(x, r, 1450, 300, 1580, 370, '#d8d8d8', 5); K.line(x, r, [[1460, 370], [1440, 404]], 5, '#c9ccd0', 0.2); K.line(x, r, [[1570, 370], [1590, 404]], 5, '#c9ccd0', 0.2);
    for (let k = 0; k < 5; k++) K.line(x, r, [[1460 + k * 26, 304], [1466 + k * 24, 366]], 1.4, '#9a9a9a', 0.5);
    // la caméra sur son pied
    [[250, 760, 140, 990], [250, 760, 360, 990], [250, 760, 250, 1000]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 6, C.INK, 0.2));
    S.box(x, r, 150, 620, 350, 760, C.NIGHT, 6); K.blob(x, r, 380, 690, 40, 46, C.NIGHT2, 5); K.blob(x, r, 380, 690, 24, 28, '#5a6a8a', 3);
    K.blob(x, r, 190, 590, 40, 40, C.NIGHT2, 4); K.blob(x, r, 290, 590, 40, 40, C.NIGHT2, 4);
    // le cône de lumière du projecteur
    x.save(); x.globalAlpha = 0.12; K.shape(x, r, [[1880, 0], [1700, 0], [900, 1000], [1500, 1000]], '#fff4c0', 0); x.restore();
    S.enseigne(x, r, 'bois', { wood: '#2a2730' });
  });
  // le voyant REC
  const rec = S.piece('rec', 160, 630, 100, 40, (x, r) => { K.blob(x, r, 180, 650, 9, 9, '#ff3b2a', 0); S.text(x, 'REC', 220, 651, 16, '#ff3b2a', { spacing: 2 }); });
  S.calque({ frames: [rec, ''], durees: [0.7, 0.5] });
  // le drapeau, raide, qui « flotte » sans vent
  const flag = S.piece('drapeau', 1650, 220, 220, 210, (x, r) => {
    K.line(x, r, [[1670, 424], [1670, 240]], 5, '#c9ccd0', 0.2); K.line(x, r, [[1670, 244], [1840, 244]], 4, '#c9ccd0', 0.2);
    K.shape(x, r, [[1672, 246], [1840, 246], [1836, 340], [1674, 336]], C.CREAM, 4);
    for (let k = 0; k < 4; k++) K.line(x, r, [[1676, 270 + k * 18], [1834, 274 + k * 18]], 3, C.RED, 0.3);
  });
  S.calque({ frames: [flag], rot: 3, rotT: 1.6, px: 0.1, py: 1 });
  // le clap
  S.bruit('clic', 5.5, 0.35, 2);
};
