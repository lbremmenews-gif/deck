// Le Tour de Garde : la nuit est tombée d'un coup, comme un rideau. Un bivouac sur une colline du Paradis : le feu, la tente rayée, la lune,
// les montagnes qui s'éloignent dans la brume, et des yeux qui s'ouvrent entre les sapins. Il faut que l'un de vous veille.
window.SCENES = window.SCENES || {};
window.SCENES.garde = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  S.decor((x, r) => {
    P.ciel(x, 0, 720, [[0, '#1c2470'], [0.5, '#4450a8'], [0.85, '#9a68b0'], [1, '#e88c8c']]);
    P.etoiles(x, r, 240, 0, 0, 1920, 600);
    // une constellation en forme d'œil, au-dessus du feu
    const ce = [[90, 430], [170, 380], [270, 362], [370, 384], [440, 432], [366, 470], [268, 486], [172, 468]];
    x.save(); x.globalAlpha = 0.45; K.line(x, r, ce.concat([ce[0]]), 1.6, '#cfd6ff', 1); x.restore();
    ce.concat([[268, 424]]).forEach((q, i) => { x.save(); x.fillStyle = '#fbf6e2'; x.translate(q[0], q[1]); x.beginPath(); for (let k = 0; k < 8; k++) { const a = k * Math.PI / 4, d = k % 2 ? 2.2 : (i === 8 ? 12 : 8); x.lineTo(Math.cos(a) * d, Math.sin(a) * d); } x.closePath(); x.fill(); x.restore(); });
    P.lune(x, r, 1690, 190, 74, { nuit: '#28328a' });
    // trois plans de montagnes dans la brume, puis la colline du bivouac
    P.lueur(x, 960, 700, 900, '255,170,190', 0.22, 0.3);
    P.collines(x, r, 650, 190, [0.3, 0.8, 0.45, 1, 0.5, 0.75, 0.35, 0.9, 0.4], '#6a68b4', '#9a84b8', 3, 760);
    P.brume(x, 520, 700, '170,140,190', 0, 0.3);
    P.collines(x, r, 690, 120, [0.7, 0.3, 0.6, 0.2, 0.8, 0.45, 0.7, 0.25, 0.6], '#4c58a8', '#6c5ca8', 5, 780);
    for (let i = 0; i < 26; i++) { const tx = 500 + r() * 1300, ty = 668 + r() * 14; P.arbre(x, r, tx, ty, 34 + r() * 26, { sapin: 1, fill: '#2c5c74', bois: '#2c3c5c', lw: 3 }); }
    P.brume(x, 620, 720, '150,120,180', 0, 0.22);
    P.forme(x, r, [[-20, 700], [300, 668], [700, 690], [1200, 676], [1600, 694], [1940, 672], [1940, 1100], [-20, 1100]], '#4f9460', '#286048', 7);
    P.herbe(x, r, 0, 720, 1920, 1070, 150, '#1f5040', 16);
    // la couverture où se tiennent les cartes
    P.ombre(x, 1035, 800, 620, 40, 0.5);
    P.forme(x, r, [[486, 694], [1584, 690], [1606, 802], [464, 806]], '#e6d6a6', '#c3ad78', 6);
    x.save(); x.globalAlpha = 0.55; [[500, 706, 1570, 703], [482, 790, 1590, 787]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 5, C.RED, 1)); x.restore();
    for (let i = 0; i < 24; i++) K.line(x, r, [[470 + i * 2, 806], [466 + i * 2, 818]], 1.5, C.INK, 0);
    // la tente rayée, derrière le feu
    P.ombre(x, 150, 842, 170, 22, 0.5);
    P.dans(x, r, [[10, 838], [150, 610], [300, 838]], 6, () => { x.fillStyle = '#e9dcba'; x.fillRect(0, 600, 320, 250); for (let k = 0; k < 6; k++) { x.beginPath(); x.moveTo(150, 610); x.lineTo(10 + k * 58, 840); x.lineTo(10 + k * 58 + 29, 840); x.closePath(); x.fillStyle = '#b8402c'; x.fill(); } });
    K.shape(x, r, [[118, 838], [150, 700], [182, 838]], '#0c0a16', 5);
    K.line(x, r, [[150, 610], [150, 584]], 4, C.INK, 0.5); K.shape(x, r, [[150, 584], [190, 594], [150, 606]], C.YELLOW, 3);
    K.line(x, r, [[300, 838], [356, 852]], 2.5, C.INK, 0.5); K.line(x, r, [[10, 838], [-30, 852]], 2.5, C.INK, 0.5);
    // le feu : un cercle de pierres, trois bûches, les braises
    P.ombre(x, 280, 950, 190, 26, 0.55);
    [[164, 934], [206, 952], [262, 960], [322, 958], [374, 946], [404, 928]].forEach((q, i) => P.forme(x, r, K.ellipsePts(q[0], q[1], 26, 16, 14), '#a39a8c', '#4c4652', 3.5));
    [[190, 930, 372, 896, '#6b4c33'], [196, 892, 366, 934, '#5b3f2a'], [250, 936, 320, 880, '#7a5a3a']].forEach(l => { K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 26, C.INK, 0.5); K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 18, l[4], 0.5); });
    K.blob(x, r, 282, 914, 40, 12, '#f08a2c', 0);
    // les grands sapins du premier plan, noirs
    [[1890, 1100, 560], [1790, 1090, 400], [-6, 760, 300]].forEach(q => P.arbre(x, r, q[0], q[1], q[2], { sapin: 1, fill: '#28607a', fill2: '#317088', bois: '#3a2c44', lw: 5 }));
    // la lumière : la nuit bleue, le feu qui éclaire la colline, la lune qui blanchit le haut du ciel
    P.lumiere(x, { ombre: '#1c2264', force: 0.2, bas: 0.25,
      feux: [{ x: 282, y: 900, r: 620, sy: 0.62, k: 1, c: '255,150,60', a: 0.34 }, { x: 282, y: 860, r: 260, k: 0.9, c: '255,200,110', a: 0.3 }, { x: 1690, y: 190, r: 520, k: 0.75 }, { x: 1035, y: 748, r: 760, sy: 0.16, k: 1 }] });
    S.fiche(x);
    S.enseigne(x, r, 'bois', { wood: '#5b3f2a' });
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '20,20,80');
  });
  // le feu : trois flammes, sa lueur qui bat, les étincelles qui montent
  S.halo(282, 870, 330, { min: 0.5, T: 0.8 });
  S.flamme(232, 912, 120, { k: 1, phase: 0.2 }); S.flamme(334, 912, 132, { k: 2, phase: 0.1 }); S.flamme(282, 918, 210, { k: 0 });
  S.bruit('feu', 1.75, 0.1, 0);
  const spark = k => S.piece('etincelles_' + k, 200, 520, 180, 240, (x, r) => { const rr = K.rnd(60 + k); for (let i = 0; i < 7; i++) { const sx = 220 + rr() * 140, sy = 540 + rr() * 200; K.blob(x, r, sx, sy, 2 + rr() * 2, 2 + rr() * 2, rr() < 0.5 ? '#f4c542' : '#f08a2c', 0); } }, { brut: 1 });
  S.calque({ frames: [spark(0)], bob: -46, bobT: 2.6, bx: 8, alphaMin: 0, alphaT: 2.6 });
  S.calque({ frames: [spark(1)], bob: -38, bobT: 3.4, bx: -10, alphaMin: 0, alphaT: 3.4, phase: 1.3 });
  // des étoiles qui clignent
  const tw = k => S.piece('etoiles_' + k, 500, 340, 1400, 300, (x, r) => { const rr = K.rnd(30 + k); for (let i = 0; i < 8; i++) { const sx = 1440 + rr() * 440, sy = 350 + rr() * 60 + (i % 3) * 20; x.save(); x.strokeStyle = '#fffbe8'; x.lineWidth = 2.4; x.lineCap = 'round'; x.beginPath(); x.moveTo(sx - 8, sy); x.lineTo(sx + 8, sy); x.moveTo(sx, sy - 8); x.lineTo(sx, sy + 8); x.stroke(); x.restore(); } }, { brut: 1 });
  S.calque({ frames: [tw(0), tw(1), ''], durees: [0.8, 0.8, 0.6] });
  // des yeux qui s'ouvrent dans les sapins de droite, puis se referment
  const yeux = (k, n) => S.piece('yeux_' + n + '_' + k, 1740, 560, 170, 300, (x, r) => { [[1800, 640, 12], [1842, 642, 12]].concat(n ? [[1770, 800, 9], [1800, 802, 9]] : []).slice(n ? 2 : 0).forEach(q => P.oeil(x, r, q[0], q[1], q[2], '#f4c542', [0.05, 0.5, 1][k], { blanc: '#f4c542', trait: '#f4c542', lw: 2, fente: 1 })); }, { brut: 1 });
  S.calque({ frames: ['', yeux(0, 0), yeux(1, 0), yeux(2, 0), yeux(1, 0), yeux(2, 0), yeux(0, 0)], durees: [4.2, 0.12, 0.1, 2.6, 0.08, 1.4, 0.12], devant: true });
  S.calque({ frames: ['', yeux(0, 1), yeux(1, 1), yeux(2, 1), yeux(0, 1)], durees: [7.3, 0.12, 0.1, 1.8, 0.12], phase: 2, devant: true });
  // deux lucioles
  S.halo(620, 880, 16, { c: 'vert', min: 0.1, T: 2.3, bob: 26, bobT: 5, bx: 40 }); S.halo(1500, 900, 14, { c: 'vert', min: 0.05, T: 3.1, bob: -22, bobT: 6.5, bx: -50, phase: 1.7 });
  S.bruit('grillons', 3.6, 0.12, 1);
};
