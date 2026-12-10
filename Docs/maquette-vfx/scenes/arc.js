// L'Arc : un arc-en-ciel tombé assez bas pour qu'on le touche. Un morceau ne tient plus qu'à un fil (en détacher un morceau) ; son pied luit dans
// l'herbe (se contenter de le toucher). Il chatoie, des gouttes de couleur tombent du trou, des étincelles autour du morceau.
window.SCENES = window.SCENES || {};
window.SCENES.arc = S => {
  const { C, K } = S;
  const CX = 520, CY = 1010, BANDS = [C.RED, C.ORANGE, C.YELLOW, C.GREEN, C.BLUE, C.PURPLE], R0 = 500, DR = 38;
  const band = (x, r, i, a0, a1, fill) => { const ro = R0 - i * DR, ri = ro - DR, pts = []; for (let k = 0; k <= 24; k++) { const a = a0 + (a1 - a0) * k / 24; pts.push([CX + Math.cos(a) * ro, CY + Math.sin(a) * ro * 1.05]); }
    for (let k = 24; k >= 0; k--) { const a = a0 + (a1 - a0) * k / 24; pts.push([CX + Math.cos(a) * ri, CY + Math.sin(a) * ri * 1.05]); } K.shape(x, r, pts, fill, 3.5); };
  const GAP0 = Math.PI * 1.29, GAP1 = Math.PI * 1.40;
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 760, '#bcd3d6', '#efe4c8');
    S.glow(x, CX, 700, 520, 0.35, '255,240,190');
    // les collines
    K.shape(x, r, [[-10, 760], [300, 700], [700, 740], [1100, 690], [1500, 730], [1930, 700], [1930, 1090], [-10, 1090]], '#8fae6e', 6);
    K.shape(x, r, [[-10, 880], [500, 850], [1000, 880], [1930, 860], [1930, 1090], [-10, 1090]], '#7d9d5d', 5);
    for (let i = 0; i < 70; i++) { const gx = r() * 900, gy = 790 + r() * 280; K.line(x, r, [[gx, gy], [gx - 3 + r() * 6, gy - 10 - r() * 8]], 2, '#55703f', 0.2); }
    // l'arc, avec son trou
    BANDS.forEach((col, i) => { band(x, r, i, Math.PI, GAP0, col); band(x, r, i, GAP1, Math.PI * 2, col); });
    // dans le trou : le ciel, et les bords déchirés
    const ro = R0, ri = R0 - 6 * DR; [GAP0, GAP1].forEach(a => { const pts = []; for (let k = 0; k <= 6; k++) { const rr = ri + (ro - ri) * k / 6; pts.push([CX + Math.cos(a) * rr + (k % 2 ? 8 : -6), CY + Math.sin(a) * rr * 1.05]); } K.line(x, r, pts, 3, C.INK, 1); });
    S.vignette(x, 0.25, 480, 600, 500, 1300);
    S.support(x, r, 'parchemin');
  });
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
    S.glow(x, 140, 950, 140, 0.6, '255,236,170');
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
