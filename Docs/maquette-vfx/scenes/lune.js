// Le Studio Lunaire (le « faux alunissage ») : un hangar, de la poussière grise, un drapeau qui flotte sans vent, un module en papier alu.
// Mise en page « heros » : on désigne l'astronaute. À gauche, la caméra sur son pied, son voyant rouge « REC » ; le clap claque ; un projecteur.
window.SCENES = window.SCENES || {};
window.SCENES.lune = S => {
  const { C, K, P } = S;
  S.layout('heros');
  S.sansFiche();
  const SPOT = [[1880, -20], [1700, -20], [820, 1100], [1560, 1100]], SPOT2 = [[60, 290], [130, 290], [520, 1100], [-60, 1100]];
  S.decor((x, r) => {
    // le hangar : des poutres dans le noir, une toile de fond peinte en étoiles, et le plateau gris sous deux projecteurs
    P.ciel(x, 0, 700, [[0, '#a8483c'], [1, '#d87a4c']]);
    for (let i = 0; i < 9; i++) K.line(x, r, [[i * 240, 0], [i * 240 + 120, 360]], 7, '#6a2c34', 0.3);
    K.line(x, r, [[0, 360], [1920, 360]], 11, '#6a2c34', 0.2);
    // la toile de fond, pendue à sa tringle, un peu trop courte
    K.line(x, r, [[440, 56], [1910, 50]], 9, '#e0ac35', 0.2);
    P.forme(x, r, [[470, 60], [1900, 54], [1904, 610], [474, 620]], '#1c2468', '#4a4aa0', 6); P.etoiles(x, r, 120, 480, 70, 1890, 600);
    for (let i = 0; i < 12; i++) K.line(x, r, [[490 + i * 126, 56], [490 + i * 126, 70]], 3, '#8a8590', 0.1);
    // la Terre, découpée dans du carton, au bout de son fil
    K.line(x, r, [[1530, 54], [1530, 130]], 2, '#c9ccd0', 0.2); P.forme(x, r, K.ellipsePts(1530, 182, 52, 52, 24), '#4f8ac8', '#1c3a7a', 4); [[1512, 166, 18, 12], [1546, 196, 16, 14], [1520, 206, 10, 6]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[3], '#6faa5a', 2));
    // le sol lunaire, gris, et ses cratères
    P.forme(x, r, [[-10, 640], [600, 600], [1300, 630], [1930, 600], [1930, 1090], [-10, 1090]], '#e8e2d4', '#a49cb0', 7);
    [[700, 900, 70], [1720, 990, 80], [1100, 860, 40], [520, 1010, 50], [1400, 1030, 36]].forEach(q => { P.forme(x, r, K.ellipsePts(q[0], q[1], q[2], q[2] * 0.3, 20), '#8a8890', '#b4b2ac', 3); K.line(x, r, [[q[0] - q[2] * 0.8, q[1] - q[2] * 0.12], [q[0], q[1] - q[2] * 0.3], [q[0] + q[2] * 0.8, q[1] - q[2] * 0.12]], 3, '#f1efe8', 2); });
    for (let i = 0; i < 40; i++) K.blob(x, r, r() * 1900, 700 + r() * 370, 2 + r() * 4, 1.5 + r() * 2, '#8a8890', 0);
    // un câble qui traîne, du gaffer : c'est du cinéma
    K.line(x, r, [[380, 1000], [520, 1040], [700, 1010], [900, 1060], [1200, 1040]], 5, '#17151c', 3);
    S.bande(x, r, 'dalle', { fill: '#e8e6de' });
    // le module en papier alu, au fond à droite
    P.ombre(x, 1516, 410, 110, 12, 0.5);
    P.forme(x, r, [[1450, 300], [1580, 300], [1580, 370], [1450, 370]], '#f0f0f0', '#9a9aa4', 5); K.line(x, r, [[1460, 370], [1440, 404]], 5, '#c9ccd0', 0.2); K.line(x, r, [[1570, 370], [1590, 404]], 5, '#c9ccd0', 0.2);
    for (let k = 0; k < 5; k++) K.line(x, r, [[1460 + k * 26, 304], [1466 + k * 24, 366]], 1.4, '#7a7a84', 0.5);
    // la caméra sur son pied
    P.ombre(x, 250, 1000, 170, 16, 0.6);
    [[250, 760, 140, 990], [250, 760, 360, 990], [250, 760, 250, 1000]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 6, C.INK, 0.2));
    P.forme(x, r, [[150, 620], [350, 620], [350, 760], [150, 760]], '#d8483c', '#8a2834', 7); K.blob(x, r, 380, 690, 40, 46, C.NIGHT2, 5); P.forme(x, r, K.ellipsePts(380, 690, 24, 28, 18), '#8fb0e0', '#2a3a6a', 3); K.blob(x, r, 372, 680, 7, 8, '#ffffff', 0);
    K.blob(x, r, 190, 590, 40, 40, C.NIGHT2, 4); K.blob(x, r, 290, 590, 40, 40, C.NIGHT2, 4); [[190, 590], [290, 590]].forEach(q => K.blob(x, r, q[0], q[1], 12, 12, '#5a5a6a', 2));
    // la lumière : deux projecteurs, rien d'autre
    P.lumiere(x, { ombre: '#241a4c', force: 0.26, flou: 26, feux: [{ x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 250, y: 680, r: 300, k: 0.55 }, { x: 1530, y: 182, r: 200, k: 0.7 }, { x: 1760, y: 320, r: 260, k: 0.6 }], formes: [c => { P.poly(c, SPOT, 'rgba(255,255,255,0.8)'); P.poly(c, SPOT2, 'rgba(255,255,255,0.55)'); }] });
    P.rayon(x, SPOT, '255,244,200', 0.1, 24); P.rayon(x, SPOT2, '200,220,255', 0.07, 24);
    S.fiche(x);
    S.enseigne(x, r, 'bois', { wood: '#2a2730' });
    S.cartel(x, r);
    P.vignette(x, 0.26, 960, 560, 780, 1380, '24,14,60');
  });
  { const pous = S.piece('poussiere_spot', 800, 0, 1100, 1000, (x, r) => { x.save(); x.beginPath(); SPOT.forEach((p, i) => i ? x.lineTo(p[0], p[1]) : x.moveTo(p[0], p[1])); x.clip(); P.poussiere(x, r, 820, 0, 1880, 980, 90, '255,244,210', { min: 1, max: 3 }); x.restore(); }, { brut: 1 }); S.calque({ frames: [pous], bob: 30, bobT: 16, bx: 14, alphaMin: 0.4, alphaT: 5 }); }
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
