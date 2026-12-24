// Agartha, zone secrète du Jardin (« C'EST CREUX. IL Y A UN SOLEIL DEDANS. ») : le verso de la page. Sous la terre, un petit monde de taupinières ;
// sur chacune, une chaussure. Le soleil est une lanterne pendue à un clou. Les réponses : la chaussure qui est la vôtre (chercher), la lanterne
// (décrocher), le puits et sa corde (remonter).
window.SCENES = window.SCENES || {};
window.SCENES.secret_jardin = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const butte = (x, r, cx, by, w, h, c0, c1) => { P.forme(x, r, [[cx - w, by], [cx - w * 0.7, by - h * 0.5], [cx - w * 0.34, by - h * 0.9], [cx, by - h], [cx + w * 0.36, by - h * 0.88], [cx + w * 0.72, by - h * 0.46], [cx + w, by]], c0 || '#a8744a', c1 || '#6a4030', 4.5); for (let k = 0; k < 5; k++) K.blob(x, r, cx - w * 0.6 + k * w * 0.3, by - 8 - r() * h * 0.4, 3.5, 2.6, '#5a3426', 0); };
  const soulier = (x, r, cx, by, s, col, sens) => { const p = [[-20, 0], [-22, -44], [4, -46], [8, -20], [34, -12], [36, 0]].map(q => [cx + q[0] * s * (sens || 1), by + q[1] * s]); P.forme(x, r, p, col, P.mix(col, '#1c1024', 0.4), 3.5); K.line(x, r, [[cx - 20 * s * (sens || 1), by - 2], [cx + 36 * s * (sens || 1), by - 2]], 4 * s + 1, C.INK, 0.2); };
  const COUL = ['#c2412b', '#3566b8', '#f1e3c0', '#5e8c61', '#e0ac35', '#8a5a9a'];
  S.decor((x, r) => {
    // la terre creuse : une voûte chaude, éclairée par la lanterne
    P.ciel(x, 0, 700, [[0, '#8a4a34'], [0.45, '#d8894a'], [1, '#f2c67a']]);
    P.collines(x, r, 640, 110, [0.5, 0.9, 0.4, 0.8, 0.3, 0.7, 0.95, 0.5], '#d08a50', '#a8603c', 4, 760);
    P.collines(x, r, 720, 90, [0.8, 0.4, 0.7, 0.3, 0.8, 0.5, 0.4, 0.8], '#b87446', '#8a4c34', 5, 1100);
    // le plafond : la page vue de dessous, ses racines, l'herbe qui pend à l'envers
    const v = [[-20, -20]]; for (let i = 0; i <= 30; i++) v.push([i * 66 - 20, 150 + Math.sin(i * 0.9) * 26 + r() * 22 + Math.abs(i - 15) * 5]); v.push([1950, -20]);
    P.forme(x, r, v, '#4a2c2a', '#6e4030', 8);
    for (let i = 0; i < 26; i++) { const px = r() * 1900, y0 = 150 + Math.abs(px - 960) * 0.07, l = 40 + r() * 90; K.line(x, r, [[px, y0], [px + (r() - 0.5) * 30, y0 + l * 0.5], [px + (r() - 0.5) * 50, y0 + l]], 4.5 - r() * 2, '#5a3428', 1); }
    for (let i = 0; i < 9; i++) { const px = 60 + i * 215 + r() * 60; K.blob(x, r, px, 60 + r() * 50, 22 + r() * 16, 12, '#7a5240', 3); }
    // le chemin de terre battue et les taupinières au loin, chacune sa chaussure
    P.forme(x, r, [[-20, 780], [600, 760], [1300, 782], [1940, 764], [1940, 1100], [-20, 1100]], '#c08250', '#7a4632', 6);
    [[590, 742, 40, 34], [700, 738, 36, 30], [1600, 746, 42, 36], [1740, 740, 36, 30], [1860, 752, 44, 38], [1000, 744, 34, 28], [1130, 742, 34, 28], [1290, 746, 36, 30], [1430, 742, 34, 28]].forEach((q, i) => { butte(x, r, q[0], q[1], q[2], q[3]); soulier(x, r, q[0], q[1] - q[3] + 3, 0.42, COUL[i % 6], i % 2 ? -1 : 1); });
    [[610, 880, 74, 60], [1660, 900, 90, 74], [1840, 860, 70, 56]].forEach((q, i) => { P.ombre(x, q[0], q[1] + 2, q[2], 8, 0.35); butte(x, r, q[0], q[1], q[2], q[3]); soulier(x, r, q[0], q[1] - q[3] + 5, 0.85, COUL[(i * 2 + 1) % 6], i % 2 ? -1 : 1); });
    [[480, 1010, 96, 70], [1600, 1050, 120, 86]].forEach((q, i) => { P.ombre(x, q[0], q[1] + 2, q[2], 10, 0.35); butte(x, r, q[0], q[1], q[2], q[3]); soulier(x, r, q[0], q[1] - q[3] + 6, 1.1, COUL[(i * 3 + 2) % 6], i % 2 ? 1 : -1); });
    // le puits : la lumière du jour tombe par le trou, à droite de la lanterne
    P.forme(x, r, [[766, 60], [914, 60], [900, 214], [780, 214]], '#fff6d0', '#f2e0a0', 6);
    // un petit mot de la Taupe
    x.save(); x.translate(1760, 420); x.rotate(0.05); S.drop(x, -110, -56, 110, 56, 0.3, 8); P.forme(x, r, [[-110, -56], [110, -56], [110, 56], [-110, 56]], '#f6edd8', '#d8c9a8', 4); S.text(x, 'PRIÈRE DE NE', 0, -20, 20, C.INK, { spacing: 1 }); S.text(x, 'RIEN DÉRANGER', 0, 6, 20, C.INK, { spacing: 1 }); S.text(x, 'la Taupe', 40, 34, 17, C.RED, { italic: 1 }); K.blob(x, r, 0, -48, 5, 5, C.RED, 2); x.restore();
    K.line(x, r, [[1760, 476], [1760, 748]], 9, '#6a4030', 0.6);
    P.lumiere(x, { ombre: '#2a1024', force: 0.34, flou: 36, feux: [{ x: 440, y: 380, r: 760, k: 1, c: '255,220,130', a: 0.3 }, { x: 840, y: 500, r: 420, k: 1 }, { x: 1250, y: 600, r: 720, k: 0.8 }, { x: 1760, y: 500, r: 360, k: 0.7 }], formes: [c => P.poly(c, [[780, 200], [900, 200], [960, 900], [720, 900]], '#fff')] });
    P.rayon(x, [[780, 200], [900, 200], [960, 900], [720, 900]], '255,244,200', 0.3, 16);
    P.vignette(x, 0.36, 700, 560, 780, 1400, '40,10,30');
  });
  S.halo(440, 400, 330, { c: 'or', min: 0.6, T: 3.4 });
  // la lanterne pendue à son clou, avec ses rayons de papier
  const lan = S.piece('lanterne', 290, 120, 300, 440, (x, r) => { K.blob(x, r, 440, 140, 10, 10, '#9aa0aa', 3); K.line(x, r, [[440, 146], [440, 290]], 6, C.INK, 0.4);
    K.rays(x, r, 440, 400, 92, 112, 142, 18, '#f4c542', '#e8573f', 3.5); P.forme(x, r, K.ellipsePts(440, 400, 92, 92, 32), '#ffe28a', '#f0b43c', 5);
    P.forme(x, r, [[398, 330], [482, 330], [470, 304], [410, 304]], '#c2412b', '#8a2a20', 5); K.ring(x, r, 440, 294, 15, 15, 5, 5, '#e0ac35', 2.5);
    P.forme(x, r, [[396, 336], [484, 336], [492, 456], [388, 456]], '#fff6cc', '#ffd870', 6); K.line(x, r, [[425, 338], [420, 454]], 4, C.INK, 0.2); K.line(x, r, [[456, 338], [460, 454]], 4, C.INK, 0.2); P.flamme(x, 440, 444, 15, 66, 0); P.forme(x, r, [[380, 456], [500, 456], [494, 474], [386, 474]], '#c2412b', '#8a2a20', 5); });
  S.objet({ option: 1, piece: lan, bob: 5, bobT: 4.2, son: 'chaine' });
  // la grande taupinière et la chaussure qui est la vôtre
  const mien = S.piece('soulier', 50, 640, 340, 320, (x, r) => { P.ombre(x, 220, 936, 160, 14, 0.4); butte(x, r, 220, 934, 156, 150, '#b87c4c', '#6a3c2c'); soulier(x, r, 212, 798, 2.5, '#c2412b'); K.line(x, r, [[178, 704], [212, 706]], 5, C.CREAM, 0.3); K.line(x, r, [[178, 724], [214, 728]], 5, C.CREAM, 0.3); K.line(x, r, [[180, 744], [222, 750]], 5, C.CREAM, 0.3); });
  S.objet({ option: 0, piece: mien, son: 'toc' });
  // la corde du puits, avec son seau
  const co = S.piece('corde', 770, 90, 140, 720, (x, r) => { K.line(x, r, [[840, 96], [843, 400], [838, 680]], 12, C.INK, 0.6); K.line(x, r, [[840, 96], [843, 400], [838, 680]], 6, '#d8b878', 0.6); for (let k = 0; k < 7; k++) K.blob(x, r, 841, 190 + k * 74, 11, 9, '#c8a060', 3); K.line(x, r, [[800, 712], [838, 672], [878, 712]], 5, C.INK, 0.4); P.forme(x, r, [[790, 712], [888, 712], [876, 796], [802, 796]], '#9a6a3c', '#5e3a24', 6); K.line(x, r, [[796, 736], [884, 736]], 6, '#9aa0aa', 0.3); K.line(x, r, [[800, 776], [879, 776]], 6, '#9aa0aa', 0.3); });
  S.objet({ option: 2, piece: co, bob: 3, bobT: 3.6, son: 'chemin' });
  S.bruit('goutte', 5.5, 0.16, 1); S.bruit('chaine', 13, 0.08, 6);
};
