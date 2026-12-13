// Le Jugement (demande de Loïc, 10 déc. : une fois par étage, délibération). Refait le 12 déc. au soir (Loïc : « refait la salle du
// jugement complètement, elle est vraiment moche ») : une vraie salle d'audience du Paradis, au-dedans. Un mur de marbre rose percé de
// hautes fenêtres où passent les nuages, des rais de soleil couchant qui tombent sur le dallage, des bancs pour cent et personne dessus.
// Le mur regarde : des yeux sculptés dans les colonnes, et la rosace en haut à droite est un œil. À gauche, la haute chaire du juge :
// une robe noire vide, assise bien droite, un seul œil dans la capuche, un marteau dans la manche ; sur le devant de la chaire, en or,
// la tête du bouc émissaire. Au-dessus de la porte, à droite, l'horaire au pochoir : « UNE FOIS PAR ÉTAGE ».
// Mise en page « heros » : la feuille du texte en haut, les cartes des joueurs y 409 à 721, leurs noms sur la barre à y 751, le ruban du
// vocal à (960, 842), la ligne d'attente à y 962 (sur le cartel), « Personne » x 1610 à 1840 ; la feuille des PV x 0 à 506, y 40 à 292.
window.SCENES = window.SCENES || {};
window.SCENES.jugement = S => {
  const { C, K, P } = S, G = window.CARTE;
  S.layout('heros');
  S.sansFiche();
  const FEN = [620, 900, 1180, 1460], COL = [760, 1040, 1320, 1600], HOR = 640;
  const ROSE = [1772, 196, 118];
  const CIERGES = [[78, 598], [442, 598]];
  const HOOD = [262, 452];
  S.decor((x, r) => {
    // ---- le mur du fond : marbre rose, plus sombre vers la voûte
    P.ciel(x, 0, HOR, [[0, '#2a1a30'], [0.22, '#6a4a5c'], [0.55, '#d9bfb6'], [1, '#c9a9a4']]);
    // les fenêtres : on y voit le ciel du soir et ses nuages (la salle est posée sur un nuage)
    FEN.forEach((cx, i) => {
      const pts = P.archePts(cx, 600, 168, 470, true);
      P.dans(x, r, pts, 0, () => {
        P.ciel(x, 120, 600, [[0, '#4a3f86'], [0.45, '#c27aa0'], [0.8, '#f6b07a'], [1, '#fbe2a0']], cx - 90, cx + 90);
        P.lueur(x, cx + 30, 470, 160, '255,226,170', 0.6);
        P.cumulus(x, r, cx - 30 + (i % 2) * 50, 520, 150, 52, '#fbecdc', 2.5, { ventre: '170,100,130', ventreA: 0.5 });
        P.cumulus(x, r, cx + 50 - (i % 2) * 70, 590, 190, 60, '#f6dccb', 2.5, { ventre: '170,100,130', ventreA: 0.5 });
      });
      // le meneau et les plombs
      K.line(x, r, [[cx, 200], [cx, 600]], 6, '#3a2430', 0.4);
      [330, 450].forEach(yy => K.line(x, r, [[cx - 84, yy], [cx + 84, yy]], 4, '#3a2430', 0.4));
      K.shape(x, r, pts, null, 7);
      P.forme(x, r, [[cx - 96, 600], [cx + 96, 600], [cx + 104, 622], [cx - 104, 622]], '#efe0d4', '#a88a8a', 4);
    });
    // les colonnes entre les fenêtres, un œil sculpté dans chacune
    COL.forEach((cx, i) => {
      P.colonne(x, r, cx, 150, 620, 64, { c0: '#f4e4d8', c1: '#8a6a78', cote: -1 });
      P.oeil(x, r, cx, 384, 20, [C.RED, C.BLUE, '#d9a531', C.RED][i], 0.9, { blanc: '#fbf2e6', lw: 3 });
    });
    // la frise du haut, et ses yeux : le mur regarde
    P.forme(x, r, [[480, 96], [1940, 96], [1940, 142], [480, 142]], '#e6cfc4', '#9c7c84', 5);
    for (let k = 0; k < 13; k++) { const ex = 560 + k * 112; if (ex > 1560 && ex < 1940) P.oeil(x, r, ex, 119, 15, k % 3 ? C.BLUE : C.RED, 0.8, { blanc: '#fbf2e6', lw: 2.5 }); }
    // la rosace, en haut à droite : un œil de verre
    P.lueur(x, ROSE[0], ROSE[1], 320, '255,170,120', 0.35);
    G.reflet(S, x, r, K.ellipsePts(ROSE[0], ROSE[1], ROSE[2] + 16, ROSE[2] + 16, 40), ['#f4e4d8', '#8a6a78'], [ROSE[0] - 130, ROSE[1] - 130, ROSE[0] + 130, ROSE[1] + 130], 6);
    const VERRE = ['#c2412b', '#2f5f9e', '#d9a531', '#3f6b4a', '#c2412b', '#6a4b7a', '#d9a531', '#2f5f9e'];
    for (let k = 0; k < 16; k++) { const a0 = k / 16 * Math.PI * 2, a1 = (k + 1) / 16 * Math.PI * 2, R = ROSE[2], ri = 52;
      const pts = [[ROSE[0] + Math.cos(a0) * ri, ROSE[1] + Math.sin(a0) * ri], [ROSE[0] + Math.cos(a0) * R, ROSE[1] + Math.sin(a0) * R], [ROSE[0] + Math.cos((a0 + a1) / 2) * (R + 6), ROSE[1] + Math.sin((a0 + a1) / 2) * (R + 6)], [ROSE[0] + Math.cos(a1) * R, ROSE[1] + Math.sin(a1) * R], [ROSE[0] + Math.cos(a1) * ri, ROSE[1] + Math.sin(a1) * ri]];
      P.forme(x, r, pts, P.mix(VERRE[k % 8], '#ffffff', 0.25), VERRE[k % 8], 3.5); }
    G.reflet(S, x, r, K.ellipsePts(ROSE[0], ROSE[1], 54, 54, 28), ['#fbf2e6', '#d9c6b8'], [ROSE[0], ROSE[1] - 54, ROSE[0], ROSE[1] + 54], 4);
    // ---- la porte de droite et son linteau (le bas est caché par « Personne »)
    P.forme(x, r, P.archePts(1772, 700, 250, 380, false), '#3a2026', '#160a10', 6);
    P.forme(x, r, [[1620, 386], [1924, 386], [1924, 424], [1620, 424]], '#4a3038', '#24141c', 4);
    // ---- le sol : un dallage de marbre qui luit
    P.dallage(x, r, HOR, 1080, 1000, { c0: '#e9d6c8', c1: '#c4a6a8', vy: 420, n: 18, rows: 7, air: '42,24,48', airA: 0.3 });
    P.brume(x, HOR, HOR + 60, '30,16,30', 0.35, 0);
    // ---- les bancs pour cent, vides, à droite (du fond vers nous)
    [[690, 0.6], [750, 0.76], [820, 0.92], [900, 1.08]].forEach(b => {
      const y = b[0], k = b[1], x0 = 1500 + (1 - k) * 110, h = 58 * k;
      P.ombre(x, 1760, y + 10 * k, 300 * k, 12 * k, 0.45, '#2a1830');
      // le dossier, l'assise, et la joue du banc au bout (arrondie en haut)
      P.forme(x, r, [[x0, y - h - 20 * k], [1960, y - h - 24 * k], [1960, y - 18 * k], [x0, y - 14 * k]], '#8a5a3c', '#3e2416', 4 * k);
      K.line(x, r, [[x0 + 8 * k, y - h * 0.55 - 16 * k], [1960, y - h * 0.55 - 20 * k]], 2 * k, '#2a160c', 1);
      P.forme(x, r, [[x0 - 14 * k, y - 16 * k], [1960, y - 20 * k], [1960, y], [x0 - 20 * k, y + 4 * k]], '#c08a5a', '#6a4024', 4 * k);
      P.forme(x, r, [[x0 - 26 * k, y + 22 * k], [x0 - 26 * k, y - h - 6 * k], [x0 - 10 * k, y - h - 34 * k], [x0 + 12 * k, y - h - 30 * k], [x0 + 16 * k, y - h], [x0 + 16 * k, y + 22 * k]], '#7a4a30', '#2e180e', 4 * k);
    });
    // ---- la barre des accusés (les noms s'y écrivent en gris : elle reste claire)
    S.bande(x, r, 'planches', { fill: '#efd6a4' });
    // ---- la chaire du juge, à gauche
    P.ombre(x, 270, 1000, 300, 26, 0.6, '#1a0c18');
    // le haut dossier, en ogive, sombre, une gloire d'or derrière la capuche
    const dos = P.archePts(262, 640, 250, 340, true);
    P.forme(x, r, dos, '#5a3424', '#24120c', 6);
    P.lueur(x, HOOD[0], HOOD[1] - 20, 150, '255,200,120', 0.4);
    P.dans(x, r, dos, 0, () => { x.save(); x.globalAlpha = 0.5; for (let k = 0; k < 12; k++) { const a = -Math.PI / 2 + (k - 5.5) * 0.2; K.line(x, r, [[HOOD[0], HOOD[1]], [HOOD[0] + Math.cos(a) * 200, HOOD[1] + Math.sin(a) * 200]], 3, '#d9a531', 1); } x.restore(); });
    // la robe noire, vide, assise bien droite, la capuche pointue
    P.forme(x, r, [[178, 640], [204, 540], [262, 500], [320, 540], [346, 640]], '#2e2a3c', '#0a080e', 6);
    P.forme(x, r, [[214, 520], [262, 386], [310, 520], [296, 560], [228, 560]], '#3a3448', '#0c0a12', 5);
    P.forme(x, r, [[234, 520], [262, 430], [290, 520], [282, 546], [242, 546]], '#060408', '#000000', 0);
    // le pupitre : le plateau, et le devant de la chaire à panneaux
    const devant = [[30, 618], [494, 618], [478, 1000], [46, 1000]];
    P.forme(x, r, devant, '#7a4a30', '#2a160e', 6);
    P.dans(x, r, devant, 0, () => {
      [[64, 650, 200, 960], [324, 650, 460, 960]].forEach(p => { P.forme(x, r, [[p[0], p[1]], [p[2], p[1]], [p[2], p[3]], [p[0], p[3]]], '#6a3e28', '#2e180e', 3); });
      P.brume(x, 618, 1000, '20,8,10', 0, 0.35);
    });
    P.forme(x, r, [[14, 590], [510, 590], [516, 624], [8, 624]], '#a87048', '#4a2a18', 5);
    // un registre ouvert sur le pupitre
    P.forme(x, r, [[124, 586], [200, 572], [262, 584], [262, 594], [200, 584], [124, 598]], '#fbf2dc', '#d9c6a0', 3);
    // le bouc émissaire, en or, sur le devant : un long museau, deux cornes en crosse, une barbiche
    const BX = 262, BY = 790;
    P.lueur(x, BX, BY, 150, '255,210,130', 0.25);
    [-1, 1].forEach(m => {
      G.reflet(S, x, r, [[BX + m * 22, BY - 62], [BX + m * 50, BY - 110], [BX + m * 96, BY - 118], [BX + m * 118, BY - 84], [BX + m * 102, BY - 52], [BX + m * 84, BY - 74], [BX + m * 62, BY - 84], [BX + m * 42, BY - 50]], G.OR, [BX + m * 20, BY - 118, BX + m * 118, BY - 50], 4);
      P.forme(x, r, [[BX + m * 34, BY - 40], [BX + m * 92, BY - 30], [BX + m * 50, BY - 14]], '#f0c552', '#a87a22', 3.5);
    });
    G.reflet(S, x, r, [[BX - 42, BY - 66], [BX + 42, BY - 66], [BX + 30, BY + 30], [BX + 16, BY + 74], [BX - 16, BY + 74], [BX - 30, BY + 30]], ['#fff0a6', '#f0c552', '#a87a22'], [BX - 40, BY - 66, BX + 30, BY + 74], 4.5);
    P.forme(x, r, [[BX - 14, BY + 70], [BX + 14, BY + 70], [BX, BY + 120]], '#f0c552', '#7a5418', 3.5);
    [-1, 1].forEach(m => P.oeil(x, r, BX + m * 18, BY - 20, 11, C.INK, 0.7, { blanc: '#fff4c0', fente: true, lw: 2.5 }));
    [-1, 1].forEach(m => K.blob(x, r, BX + m * 8, BY + 52, 3, 4, C.INK, 0));
    // les deux cierges du pupitre
    CIERGES.forEach(c => { P.ombre(x, c[0], c[1] + 2, 28, 6, 0.5); P.bougie(x, r, c[0], c[1], 104, 24, '#f6efdc'); });
    // ---- la lumière : la salle est sombre, sauf les rais des fenêtres, les cierges, la rosace
    const rais = FEN.map(cx => [[cx - 34, 230], [cx + 44, 230], [cx - 190, 1080], [cx - 340, 1080]]);
    P.lumiere(x, { ombre: '#24122e', force: 0.64, haut: 0.45, bas: 0.2, flou: 30,
      feux: [{ x: CIERGES[0][0], y: 480, r: 230, k: 0.8, c: '255,190,110', a: 0.3 }, { x: CIERGES[1][0], y: 480, r: 230, k: 0.8, c: '255,190,110', a: 0.3 },
        { x: ROSE[0], y: ROSE[1], r: 300, k: 0.7, c: '255,150,120', a: 0.2 }, { x: HOOD[0], y: 600, r: 280, k: 0.55 }, { x: 1040, y: 560, r: 640, sy: 0.6, k: 0.45 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 1160, y: 960, r: 420, sy: 0.2, k: 0.8 }],
      formes: rais.map(p => c => P.poly(c, p, 'rgba(255,255,255,0.85)')) });
    rais.forEach(p => P.rayon(x, p, '255,214,160', 0.24, 22, [0, 230, 0, 1080]));
    // l'horaire au pochoir, au-dessus de la porte
    S.text(x, 'UNE FOIS PAR ÉTAGE', 1766, 406, 15, '#f6e6c8', { spacing: 3 });
    S.fiche(x);
    S.enseigne(x, r, 'pierre');
    S.cartel(x, r);
  });
  // la poussière dans les rais, qui dérive
  S.partage('scene_poudre', 520, 260, 1000, 760, { bob: 22, bobT: 14, bx: 26, alphaMin: 0.3, alphaT: 6 });
  S.partage('scene_poudre', 900, 300, 900, 700, { bob: -26, bobT: 17, bx: -22, alphaMin: 0.2, alphaT: 8, phase: 3 });
  // les cierges et leur halo
  CIERGES.forEach((c, i) => { S.halo(c[0], c[1] - 120, 74, { c: 'feu', phase: i * 0.5 }); S.flamme(c[0], c[1] - 102, 34, { k: i * 2, phase: i * 0.3 }); });
  // l'œil dans la capuche : fermé, entrouvert, ouvert
  const eye = k => S.piece('oeil_' + k, HOOD[0] - 40, HOOD[1] + 20, 80, 60, (x, r) => {
    if (k === 0) { K.line(x, r, [[HOOD[0] - 18, HOOD[1] + 50], [HOOD[0] + 18, HOOD[1] + 50]], 3, '#fbf2e6', 0.3); return; }
    P.halo(x, HOOD[0], HOOD[1] + 50, 34, '255,120,90', 0.5);
    P.oeil(x, r, HOOD[0], HOOD[1] + 50, 20, C.RED, k === 1 ? 0.4 : 0.95, { blanc: '#fbf2e6', lw: 2.5 });
  });
  S.calque({ frames: [eye(0), eye(1), eye(2), eye(1)], durees: [3.6, 0.2, 1.8, 0.2], sons: ['', 'paupiere', '', ''], volume: 0.3 });
  // l'œil de la rosace, qui suit la salle de temps en temps
  const rose = k => S.piece('rosace_' + k, ROSE[0] - 50, ROSE[1] - 50, 100, 100, (x, r) => P.oeil(x, r, ROSE[0] + [0, -0.18, 0.18][k] * 20, ROSE[1], 36, C.RED, [0.85, 0.85, 0.85][k], { blanc: '#fbf2e6', lw: 3, dx: [0, -0.3, 0.3][k] }));
  S.calque({ frames: [rose(0), rose(1), rose(0), rose(2)], durees: [2.4, 1.8, 1.4, 2] });
  // le marteau dans la manche : il se lève, et tape (pivot au poignet)
  const gavel = S.piece('marteau', 300, 470, 200, 160, (x, r) => {
    P.forme(x, r, [[300, 600], [338, 560], [358, 580], [322, 616]], '#2e2a3c', '#0a080e', 4);
    G.reflet(S, x, r, [[340, 572], [430, 512], [438, 522], [348, 584]], G.BOIS, [0, 512, 0, 584], 3);
    x.save(); x.translate(434, 516); x.rotate(0.6); G.reflet(S, x, r, [[-24, -40], [24, -40], [24, 40], [-24, 40]], ['#8a5a36', '#c98a5a', '#5a3820'], [-24, 0, 24, 0], 5);
    [-30, 30].forEach(yy => G.reflet(S, x, r, [[-26, yy - 6], [26, yy - 6], [26, yy + 6], [-26, yy + 6]], G.OR, [0, yy - 6, 0, yy + 6], 3)); x.restore();
  });
  S.calque({ frames: [gavel, gavel], durees: [2.6, 0.35], sons: ['', 'marteau'], volume: 0.35, rot: 14, rotT: 2.95, px: 0.1, py: 0.8 });
  S.bruit('murmure', 9, 0.12, 4);
};
