// Le Chapeau d'Alu : un stand au bord du chemin, des chapeaux en papier d'aluminium empilés, une antenne qui envoie ses ondes en cercles.
// Les réponses : le chapeau d'alu (le mettre) et le bocal « REPRISE : 25 PIÈCES » (le revendre).
window.SCENES = window.SCENES || {};
window.SCENES.chapeau_alu = S => {
  const { C, K, P } = S;
  const ALU = '#d8dade', ALU2 = '#a9adb5';
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    // le bord de la route, à l'heure où le ciel tourne au vert : des pylônes jusqu'à l'horizon, la grande antenne et son feu rouge
    P.ciel(x, 0, 730, [[0, '#2a4a5a'], [0.5, '#6fa09a'], [0.85, '#d6dca0'], [1, '#f6e6a8']]);
    P.lueur(x, 250, 720, 600, '255,240,170', 0.45);
    // (le petit nuage de gauche est retiré : la feuille des PV n'en laissait voir que le ventre, entre elle et l'auvent)
    [[1500, 260, 500, 80]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#9fc0b0', 3, { ventre: '30,60,80', ventreA: 0.6 }));
    P.collines(x, r, 716, 40, [0.5, 0.2, 0.7, 0.4, 0.9, 0.3, 0.6, 0.4, 0.8], '#4a6a5a', '#3a5a50', 3, 760);
    [[900, 700, 0.5], [1000, 704, 0.36], [1080, 706, 0.26]].forEach(q => { const k = q[2]; K.line(x, r, [[q[0] - 30 * k, q[1]], [q[0], q[1] - 200 * k], [q[0] + 30 * k, q[1]]], 2, '#1c2a30', 0.2); [0.5, 0.8].forEach(t => K.line(x, r, [[q[0] - 50 * k, q[1] - 200 * k * t], [q[0] + 50 * k, q[1] - 200 * k * t]], 2, '#1c2a30', 0.2)); });
    // l'antenne
    K.line(x, r, [[760, 700], [700, 300]], 4, C.INK, 0.2); K.line(x, r, [[760, 700], [820, 300]], 4, C.INK, 0.2); K.line(x, r, [[700, 300], [820, 300]], 3, C.INK, 0.2);
    for (let k = 0; k < 5; k++) { K.line(x, r, [[710 + k * 3, 380 + k * 70], [810 - k * 3, 380 + k * 70]], 2, C.INK, 0.3); K.line(x, r, [[710 + k * 3, 380 + k * 70], [806 - k * 3, 310 + k * 70]], 1.4, C.INK, 0.3); }
    K.line(x, r, [[760, 300], [760, 250]], 3, C.INK, 0.1); P.lueur(x, 760, 250, 90, '255,70,60', 0.9); K.blob(x, r, 760, 250, 8, 8, C.RED, 2);
    P.brume(x, 640, 740, '230,240,190', 0, 0.4);
    // la route et le bas-côté
    P.forme(x, r, [[-10, 720], [1930, 710], [1930, 1090], [-10, 1090]], '#c9b890', '#5a4a3a', 6);
    P.forme(x, r, [[-10, 960], [1930, 930], [1930, 1090], [-10, 1090]], '#5a5a60', '#2a2a30', 4); for (let i = 0; i < 8; i++) K.shape(x, r, [[i * 260 + 60, 1010], [i * 260 + 180, 1006], [i * 260 + 184, 1018], [i * 260 + 64, 1022]], '#e6dcc0', 0);
    P.herbe(x, r, 0, 730, 1920, 950, 90, '#3a4a2a', 14);
    // le stand : son auvent, son ampoule nue, sa pile de chapeaux qui brillent
    P.ombre(x, 330, 884, 320, 18, 0.5);
    K.line(x, r, [[80, 640], [80, 330]], 6, C.WOOD2, 0.2); K.line(x, r, [[580, 640], [580, 330]], 6, C.WOOD2, 0.2);
    P.forme(x, r, [[80, 400], [580, 400], [580, 640], [80, 640]], '#3a2a30', '#1c1418', 0);
    P.forme(x, r, [[60, 640], [600, 640], [600, 720], [60, 720]], '#9a6a40', '#5a3a20', 6); K.line(x, r, [[80, 720], [80, 880]], 8, C.WOOD2, 0.2); K.line(x, r, [[580, 720], [580, 880]], 8, C.WOOD2, 0.2);
    P.forme(x, r, [[40, 330], [620, 330], [600, 400], [60, 400]], '#d8402c', '#8f2a22', 5);
    for (let i = 0; i < 9; i++) K.shape(x, r, [[60 + i * 60, 400], [120 + i * 60, 400], [90 + i * 60, 424]], i % 2 ? '#f3ecd8' : '#c2412b', 3);
    S.text(x, 'CHAPEAUX D\'ALU', 330, 352, 24, C.CREAM, { spacing: 3 });
    S.text(x, 'ONDES · PENSÉES · ANGES', 330, 382, 14, C.CREAM, { spacing: 2 });
    K.line(x, r, [[420, 400], [420, 470]], 2, C.INK, 0.2); K.blob(x, r, 420, 482, 11, 14, '#fff2c0', 2.5);
    [[180, 640], [250, 640], [215, 600]].forEach(q => { P.forme(x, r, [[q[0] - 34, q[1]], [q[0], q[1] - 56], [q[0] + 34, q[1]]], '#f4f6f8', '#8a909a', 4, [q[0] - 34, 0, q[0] + 34, 0]); K.line(x, r, [[q[0] - 6, q[1] - 40], [q[0] - 20, q[1] - 8]], 2.5, '#ffffff', 0.3); });
    // la lumière
    P.lumiere(x, { ombre: '#153a4c', force: 0.24, feux: [{ x: 420, y: 500, r: 420, k: 1, c: '255,226,150', a: 0.4 }, { x: 250, y: 720, r: 520, k: 0.6 }, { x: 760, y: 250, r: 220, k: 0.7 }, { x: 430, y: 860, r: 520, sy: 0.5, k: 0.8 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'panneau');
    P.vignette(x, 0.24, 940, 580, 780, 1380, '4,16,24');
  });
  S.halo(420, 484, 120, { min: 0.6, T: 0.7 });
  S.halo(760, 250, 90, { c: 'rouge', min: 0.1, T: 1.1 });
  // les ondes de l'antenne : des cercles qui grandissent
  const wave = k => S.piece('onde_' + k, 600, 140, 320, 320, (x, r) => K.blob(x, r, 760, 300, 40 + k * 50, 40 + k * 50, null, 2.5));
  S.calque({ frames: [wave(0), wave(1), wave(2)], durees: [0.4, 0.4, 0.4], sons: ['bip', '', ''], volume: 0.08, alphaMin: 0.5, alphaT: 1.2 });
  // le chapeau d'alu, posé sur sa tête de mannequin : le mettre
  const hat = S.piece('chapeau', 110, 680, 300, 220, (x, r) => {
    K.blob(x, r, 260, 840, 56, 50, '#e8dcc0', 5);
    K.shape(x, r, [[190, 810], [262, 690], [330, 810]], ALU, 5);
    for (let k = 0; k < 6; k++) K.line(x, r, [[220 + k * 14, 800 - (k % 2) * 30], [240 + k * 10, 760]], 1.4, ALU2, 0.5);
  });
  S.objet({ option: 0, piece: hat, tag: [250, 950, 330, 110], bob: -3, bobT: 3, son: 'feuilles' });
  // le bocal de reprise : le revendre
  const jar = S.piece('bocal', 470, 690, 260, 200, (x, r) => { S.box(x, r, 540, 740, 660, 870, '#e8f0e8', 5); S.box(x, r, 534, 724, 666, 744, '#9a8f80', 4); [[570, 840], [600, 852], [630, 836], [585, 820], [620, 812]].forEach(q => K.blob(x, r, q[0], q[1], 12, 6, C.BRASS, 2)); S.box(x, r, 548, 760, 652, 800, C.CREAM, 2); S.text(x, 'REPRISE', 600, 772, 12, C.INK, { spacing: 1 }); S.text(x, '25 PIÈCES', 600, 790, 12, C.INK); });
  S.objet({ option: 1, piece: jar, tag: [640, 950, 300, 110], son: 'or' });
};
