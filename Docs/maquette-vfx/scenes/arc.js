// L'Arc : un arc-en-ciel tombé assez bas pour qu'on le touche. Un morceau ne tient plus qu'à un fil (en détacher un morceau) ; son pied luit dans
// l'herbe (se contenter de le toucher). Il chatoie, des gouttes de couleur tombent du trou, des étincelles autour du morceau.
window.SCENES = window.SCENES || {};
window.SCENES.arc = S => {
  const { C, K, P } = S;
  const CX = 520, CY = 1010, BANDS = ['#d8402c', '#ee8a2a', '#f2c63a', '#58a05c', '#3566b8', '#7a4a9a'], R0 = 500, DR = 38;
  const band = (x, r, i, a0, a1, fill) => { const ro = R0 - i * DR, ri = ro - DR, pts = []; for (let k = 0; k <= 24; k++) { const a = a0 + (a1 - a0) * k / 24; pts.push([CX + Math.cos(a) * ro, CY + Math.sin(a) * ro * 1.05]); }
    for (let k = 24; k >= 0; k--) { const a = a0 + (a1 - a0) * k / 24; pts.push([CX + Math.cos(a) * ri, CY + Math.sin(a) * ri * 1.05]); } K.shape(x, r, pts, fill, 3.5); };
  const GAP0 = Math.PI * 1.29, GAP1 = Math.PI * 1.40;
  S.layout('objets'); S.colonne(1340); S.sansFiche();
  S.decor((x, r) => {
    // après l'averse : le ciel d'orage s'en va par le haut, une bande de lumière à l'horizon
    P.ciel(x, 0, 780, [[0, '#4c5ca0'], [0.4, '#6c98c4'], [0.75, '#b8dcc8'], [1, '#fbe8a4']]);
    [[330, 150, 700, 110, '#7480b4'], [1250, 110, 800, 120, '#6c78b0'], [1700, 300, 520, 80, '#8c9cc8'], [760, 300, 420, 60, '#98acd0']].forEach(q => P.nuage(x, r, q[0], q[1], q[2], q[3], q[4], 4, { n: 7 }));
    // la pluie qui s'éloigne, à droite
    x.save(); x.globalAlpha = 0.22; for (let i = 0; i < 90; i++) { const rx = 1100 + r() * 800, ry = 260 + r() * 420; K.line(x, r, [[rx, ry], [rx - 18, ry + 60]], 1.6, '#e9f0f2', 0.5); } x.restore();
    P.lueur(x, CX, 760, 900, '255,236,170', 0.5, 0.45);
    // trois plans de collines mouillées, de plus en plus vertes
    P.collines(x, r, 740, 110, [0.4, 0.9, 0.5, 0.75, 0.3, 0.6, 1, 0.5, 0.7], '#7f9fa0', '#a9c0a0', 3, 800);
    P.brume(x, 640, 780, '246,236,190', 0, 0.4);
    P.collines(x, r, 790, 70, [0.8, 0.4, 0.2, 0.6, 0.9, 0.5, 0.3, 0.7, 0.4], '#6f9a62', '#8fb26c', 4, 860);
    for (let i = 0; i < 14; i++) P.arbre(x, r, 60 + i * 140 + r() * 60, 762 + r() * 30, 36 + r() * 22, { fill: '#3f6b4a', lw: 2.5 });
    P.forme(x, r, [[-20, 850], [300, 826], [700, 846], [1100, 824], [1500, 842], [1940, 828], [1940, 1100], [-20, 1100]], '#8cc45c', '#3f8048', 6);
    // des flaques qui gardent un morceau de ciel, de l'herbe haute, des fleurs
    [[610, 968, 120, 20], [300, 1030, 150, 18], [1500, 960, 160, 22]].forEach(q => { P.forme(x, r, K.ellipsePts(q[0], q[1], q[2], q[3], 22), '#cfe0d4', '#7f9cb0', 3); x.save(); x.globalAlpha = 0.5; BANDS.forEach((c, i) => K.line(x, r, [[q[0] - q[2] * 0.5 + i * 8, q[1] - 4], [q[0] - q[2] * 0.2 + i * 8, q[1] + 6]], 4, c, 1)); x.restore(); });
    P.herbe(x, r, 0, 860, 1920, 1080, 170, '#1f3d24', 18);
    for (let i = 0; i < 46; i++) { const fx = r() * 1920, fy = 880 + r() * 190; K.blob(x, r, fx, fy, 5, 5, ['#f6efdc', '#f2c63a', '#d8402c'][i % 3], 1.5); }
    // à droite, une chaumière qui fume, et un mouton qui avait prévu un parapluie
    x.save(); x.translate(56, 0); P.ombre(x, 1760, 862, 220, 16, 0.4, '#1c3a30'); P.forme(x, r, [[1826, 590], [1826, 500], [1866, 500], [1866, 610]], '#c8705c', '#8a4048', 6); [[1846, 468, 17], [1868, 430, 23], [1850, 382, 29]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[2] * 0.8, '#eef2f4', 4));
    P.forme(x, r, [[1640, 660], [1886, 660], [1886, 856], [1640, 856]], '#fbf0d8', '#d8bca4', 7); P.forme(x, r, [[1604, 680], [1668, 556], [1862, 556], [1926, 680]], '#e8b050', '#a86c38', 7); [[1664, 660, 1694, 574], [1730, 664, 1744, 572], [1800, 664, 1790, 572], [1862, 660, 1836, 574]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 3, '#7a4c2c', 0.8));
    P.forme(x, r, P.archePts(1700, 856, 34, 116, 1), '#3a78b8', '#24508c', 6); K.blob(x, r, 1720, 806, 5, 5, '#f8d058', 2.5); P.forme(x, r, [[1772, 730], [1850, 730], [1850, 800], [1772, 800]], '#ffe07a', '#f0a840', 6); K.line(x, r, [[1811, 730], [1811, 800]], 5, C.INK, 0.2); K.line(x, r, [[1772, 765], [1850, 765]], 5, C.INK, 0.2); P.forme(x, r, [[1766, 800], [1856, 800], [1850, 824], [1772, 824]], '#d8483c', '#8a2834', 5);
    x.restore(); x.save(); x.translate(70, 40); P.ombre(x, 1640, 990, 80, 10, 0.4, '#1c3a30'); [1604, 1626, 1658, 1678].forEach(q => K.line(x, r, [[q, 944], [q, 988]], 9, C.INK, 0.2)); [[1602, 930, 30], [1636, 916, 36], [1676, 930, 30], [1640, 946, 38]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[2] * 0.8, '#fbf8f0', 5)); K.blob(x, r, 1640, 932, 46, 26, '#fbf8f0', 0); K.blob(x, r, 1580, 916, 20, 25, '#4a3c50', 5); [1574, 1588].forEach(q => K.blob(x, r, q, 910, 4.5, 5.5, '#fff', 0));
    K.line(x, r, [[1660, 916], [1652, 790]], 6, C.INK, 0.2); { const d = []; for (let i = 0; i <= 14; i++) { const a = Math.PI - i / 14 * Math.PI; d.push([1650 + Math.cos(a) * 82, 842 - Math.sin(a) * 62]); } for (let i = 1; i < 4; i++) d.push([1732 - i * 41, 842 - (i % 2) * 13]); P.forme(x, r, d, '#d8483c', '#9a2c3c', 6); K.line(x, r, [[1650, 780], [1610, 832]], 3, C.INK, 0.4); K.line(x, r, [[1650, 780], [1691, 832]], 3, C.INK, 0.4); } x.restore();
    // le jour revient par l'horizon : le haut et les coins restent dans l'orage
    P.lumiere(x, { ombre: '#28346c', force: 0.16, haut: 0.1, feux: [{ x: CX, y: 760, r: 900, sy: 0.7, k: 1 }, { x: 140, y: 950, r: 260, k: 0.9, c: '255,236,170', a: 0.3 }] });
    // l'arc, avec son trou : il luit devant le ciel sombre
    P.lueur(x, CX, CY, 620, '255,246,210', 0.22);
    BANDS.forEach((col, i) => { band(x, r, i, Math.PI, GAP0, col); band(x, r, i, GAP1, Math.PI * 2, col); });
    x.save(); x.globalAlpha = 0.35; for (let i = 0; i < 6; i++) { const ro = R0 - i * DR - 9, pts = []; for (let k = 0; k <= 40; k++) { const a = Math.PI + Math.PI * k / 40; if (a > GAP0 - 0.01 && a < GAP1 + 0.01) { if (pts.length > 1) K.line(x, r, pts.splice(0), 3, '#ffffff', 0.5); continue; } pts.push([CX + Math.cos(a) * ro, CY + Math.sin(a) * ro * 1.05]); } if (pts.length > 1) K.line(x, r, pts, 3, '#ffffff', 0.5); } x.restore();
    // les bords déchirés du trou
    const ro = R0, ri = R0 - 6 * DR; [GAP0, GAP1].forEach(a => { const pts = []; for (let k = 0; k <= 6; k++) { const rr = ri + (ro - ri) * k / 6; pts.push([CX + Math.cos(a) * rr + (k % 2 ? 8 : -6), CY + Math.sin(a) * rr * 1.05]); } K.line(x, r, pts, 3, C.INK, 1); });
    S.fiche(x);
    S.support(x, r, 'parchemin');
    P.vignette(x, 0.45, 700, 620, 700, 1350, '10,14,40');
  });
  // la lumière de l'arc qui respire, un nuage qui s'en va
  S.halo(CX, 760, 520, { c: 'blanc', min: 0.2, T: 6, sy: 0.6 });
  const nu = S.piece('nuage', 520, 330, 330, 80, (x, r) => P.nuage(x, r, 685, 400, 300, 56, '#6a7d9c', 3.5, { n: 6 }));
  S.calque({ frames: [nu], bx: 60, bobT: 46 });
  // le morceau qui se détache : les six couleurs, de travers, au-dessus de son trou
  // (le milieu du trou est vers (330, 640) : le morceau flotte 80 px plus haut, de travers)
  const chunk = S.piece('morceau', 150, 380, 330, 300, (x, r) => {
    const am = (GAP0 + GAP1) / 2, rm = R0 - 3 * DR, mx = CX + Math.cos(am) * rm, my = CY + Math.sin(am) * rm * 1.05;
    x.save(); x.translate(mx - 30, my - 80); x.rotate(-0.22); x.translate(-mx, -my);
    BANDS.forEach((col, i) => band(x, r, i, GAP0 + 0.008, GAP1 - 0.008, col)); x.restore();
  });
  const g = [S.piece('scintille_0', 120, 340, 400, 320, (x, r) => { [[190, 420], [430, 400], [230, 620], [470, 590]].forEach(q => { K.line(x, r, [[q[0] - 10, q[1]], [q[0] + 10, q[1]]], 3, '#fffbe8', 0.2); K.line(x, r, [[q[0], q[1] - 10], [q[0], q[1] + 10]], 3, '#fffbe8', 0.2); }); }),
    S.piece('scintille_1', 120, 340, 400, 320, (x, r) => { [[240, 370], [400, 470], [170, 540], [480, 640]].forEach(q => { K.line(x, r, [[q[0] - 8, q[1]], [q[0] + 8, q[1]]], 3, '#fffbe8', 0.2); K.line(x, r, [[q[0], q[1] - 8], [q[0], q[1] + 8]], 3, '#fffbe8', 0.2); }); })];
  // le pied de l'arc : une flaque de lumière où l'on peut poser la patte
  const foot = S.piece('pied', 10, 840, 290, 170, (x, r) => {
    P.halo(x, 140, 950, 140, '255,240,180', 0.7, 0.5);
    K.blob(x, r, 140, 950, 120, 30, '#f6e7b2', 4);
    [[104, 944], [140, 934], [176, 944]].forEach(q => K.blob(x, r, q[0], q[1], 10, 8, '#e0ac35', 2.5)); K.blob(x, r, 140, 960, 18, 13, '#e0ac35', 2.5);
  });
  S.objet({ option: 0, piece: chunk, tag: [640, 400, 384, 122], bob: 7, bobT: 2.6, son: 'verre' });
  S.objet({ option: 1, piece: foot, tag: [520, 880, 410, 122], bob: 0, son: 'verre' });
  S.calque({ frames: [g[0], '', g[1], ''], durees: [0.35, 0.5, 0.35, 0.6], devant: true });
  // le chatoiement : un voile clair qui passe sur l'arc
  const sheen = S.piece('chatoiement', 0, 440, 884, 580, (x, r) => { x.globalAlpha = 0.5; for (let i = 0; i < 6; i++) { const ro = R0 - i * DR - DR * 0.35; const pts = []; for (let k = 0; k <= 30; k++) { const a = Math.PI + Math.PI * k / 30; if (a > GAP0 && a < GAP1) continue; pts.push([CX + Math.cos(a) * ro, CY + Math.sin(a) * ro * 1.05]); } K.line(x, r, pts, 3, '#ffffff', 0.4); } });
  S.calque({ frames: [sheen], alphaMin: 0, alphaT: 3.2 });
  // des gouttes de couleur tombent du trou
  const drop = k => S.piece('goutte_' + k, 290, 640, 120, 340, (x, r) => { const cols = [C.RED, C.YELLOW, C.BLUE]; K.blob(x, r, 350, 690 + k * 100, 6, 10, cols[k], 2.5); });
  S.calque({ frames: [drop(0), drop(1), drop(2), ''], durees: [0.3, 0.3, 0.3, 1.6] });
  S.bruit('verre', 5.5, 0.12, 2);
};
