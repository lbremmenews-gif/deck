// Le Fez : un portemanteau tout seul au milieu du chemin. Dessus, un fez rouge à gland noir, dont le gland se balance. Des mots griffés dans le bois.
window.SCENES = window.SCENES || {};
window.SCENES.fez = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  S.decor((x, r) => {
    // un désert au crépuscule : violet en haut, orange à l'horizon, une lune énorme derrière le portemanteau
    P.ciel(x, 0, 700, [[0, '#2a1c4c'], [0.45, '#7a3a6a'], [0.8, '#e0703a'], [1, '#f6c06a']]);
    P.etoiles(x, r, 90, 0, 0, 1920, 330);
    P.lueur(x, 260, 560, 520, '255,226,170', 0.45);
    K.blob(x, r, 260, 560, 210, 210, '#fbe9c0', 5); x.save(); x.globalAlpha = 0.14; [[200, 500, 40], [320, 600, 28], [250, 650, 20], [330, 480, 16]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[2], '#b0704a', 0)); x.restore();
    // les dunes ; sur la crête, au loin, une file de silhouettes : elles portent toutes le même chapeau
    P.collines(x, r, 680, 70, [0.3, 0.6, 0.9, 0.5, 0.2, 0.5, 0.8, 1, 0.6], '#a8523a', '#c9703a', 3, 730);
    [[1180, 648], [1216, 642], [1252, 636], [1288, 631], [1324, 627], [1360, 624], [1396, 622], [1432, 621], [1468, 622]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[0], q[1] - 18]], 6, '#2a1420', 0.3); K.blob(x, r, q[0], q[1] - 23, 5.5, 5.5, '#2a1420', 0); K.shape(x, r, [[q[0] - 5, q[1] - 27], [q[0] + 5, q[1] - 27], [q[0] + 4, q[1] - 36], [q[0] - 4, q[1] - 36]], '#c2412b', 0); });
    P.collines(x, r, 706, 40, [0.8, 0.3, 0.5, 0.9, 0.6, 0.2, 0.4, 0.3, 0.7], '#d98a4a', '#b8663a', 4, 760);
    P.forme(x, r, [[-10, 716], [1930, 708], [1930, 1090], [-10, 1090]], '#e9b06a', '#7a3a30', 6);
    P.forme(x, r, [[900, 714], [1020, 714], [1600, 1090], [320, 1090]], '#f6d49a', '#b0704a', 3);
    for (let j = 0; j < 7; j++) { x.save(); x.globalAlpha = 0.3; K.line(x, r, [[0, 760 + j * j * 7], [600, 750 + j * j * 7], [1300, 766 + j * j * 7], [1920, 752 + j * j * 7]], 2, '#7a3a30', 5); x.restore(); }
    S.bande(x, r, 'herbe', { fill: '#f6e2b4' });
    // l'ombre longue du portemanteau, vers nous
    x.save(); x.globalAlpha = 0.35; x.filter = 'blur(6px)'; P.poly(x, [[240, 960], [280, 960], [520, 1090], [380, 1090]], '#3a1420'); x.restore();
    // le portemanteau
    // un pied large : les mots sont griffés dedans, rien ne les barre (retour du PC)
    P.forme(x, r, [[238, 400], [282, 400], [284, 960], [236, 960]], '#8a623a', '#3a2618', 5, [236, 0, 284, 0]);
    [[-1, 0.5], [1, 0.5]].forEach(q => { K.line(x, r, [[260, 440], [260 + q[0] * 70, 400 + q[1] * 20]], 13, C.INK, 0.2); K.line(x, r, [[260, 440], [260 + q[0] * 70, 400 + q[1] * 20]], 7, '#7a5a3a', 0.2); K.blob(x, r, 260 + q[0] * 72, 410, 8, 8, C.BRASS, 2.5); });
    [[-1], [1]].forEach(q => { K.line(x, r, [[260, 950], [260 + q[0] * 110, 990]], 15, C.INK, 0.2); K.line(x, r, [[260, 950], [260 + q[0] * 110, 990]], 9, '#5b3f2a', 0.2); }); K.line(x, r, [[260, 950], [260, 996]], 15, C.INK, 0.2); K.line(x, r, [[260, 950], [260, 996]], 9, '#5b3f2a', 0.2);
    // ce qu'on a écrit dessus
    S.text(x, 'ILS PORTENT TOUS', 252, 640, 13, '#f1e2c0', { rot: -Math.PI / 2, spacing: 1 }); S.text(x, 'LE MÊME CHAPEAU.', 269, 640, 13, '#f1e2c0', { rot: -Math.PI / 2, spacing: 1 });
    S.text(x, 'IL M\'ALLAIT BIEN.', 260, 870, 11, '#f3c9b8', { rot: -Math.PI / 2 });
    // la lumière : le soir tombe par le haut, la lune éclaire le portemanteau à contre-jour
    P.lumiere(x, { ombre: '#33154c', force: 0.24, haut: 0.2, feux: [{ x: 260, y: 600, r: 620, k: 1, c: '255,220,160', a: 0.14 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 1300, y: 700, r: 700, sy: 0.4, k: 0.6 }] });
    S.fiche(x);
    S.enseigne(x, r, 'bois');
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '24,8,30');
  });
  // le sable qui passe au ras du sol
  const sable = k => S.piece('sable_' + k, 0, 760, 1900, 300, (x, r) => { const rr = K.rnd(12 + k); x.strokeStyle = 'rgba(255,236,200,0.5)'; x.lineCap = 'round'; for (let i = 0; i < 26; i++) { const sx = rr() * 1800, sy = 780 + rr() * 260, l = 30 + rr() * 70; x.lineWidth = 1.5 + rr() * 2; x.beginPath(); x.moveTo(sx, sy); x.lineTo(sx + l, sy - 3); x.stroke(); } }, { brut: 1 });
  S.calque({ frames: [sable(0)], bx: 90, bobT: 9, alphaMin: 0, alphaT: 4.5 }); S.calque({ frames: [sable(1)], bx: 70, bobT: 12, alphaMin: 0, alphaT: 6, phase: 3 });
  const fez = S.piece('fez', 190, 300, 140, 110, (x, r) => { P.forme(x, r, [[214, 400], [306, 400], [294, 320], [226, 320]], '#d8402c', '#8f2a22', 5, [214, 0, 306, 0]); K.blob(x, r, 260, 320, 34, 7, '#a3262a', 3); });
  S.calque({ frames: [fez], rot: 1.5, rotT: 5, px: 0.5, py: 0.95 });
  const tassel = S.piece('gland', 250, 300, 80, 120, (x, r) => { K.line(x, r, [[260, 318], [290, 350], [292, 380]], 3, C.INK, 0.2); K.shape(x, r, [[284, 378], [300, 378], [304, 404], [280, 404]], C.INK, 2); });
  S.calque({ frames: [tassel], rot: 16, rotT: 2.2, px: 0.12, py: 0.15, devant: true });
};
