// Le Triangle, zone secrète de la Mer de verre (« ÇA DISPARAÎT TOUJOURS AU MÊME ENDROIT. ») : trois fêlures dans la glace forment un triangle, et tout ce
// qui a disparu est rangé derrière, à plat, étiqueté. Les réponses : le marteau (casser le verre), le bouquet d'étiquettes (les arracher),
// le ponton et sa bouée (reculer).
window.SCENES = window.SCENES || {};
window.SCENES.secret_mer = S => {
  const { C, K, P } = S, R = (x, r, x0, y0, x1, y1, c0, c1, lw) => P.forme(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], c0, c1, lw);
  S.layout('objets'); S.sansFiche();
  const etiq = (x, r, cx, y, h, a) => { K.line(x, r, [[cx, y], [cx + (a || 0), y + h]], 2.5, C.INK, 0.4); const ex = cx + (a || 0), ey = y + h; P.forme(x, r, [[ex - 15, ey], [ex + 15, ey - 2], [ex + 17, ey + 40], [ex - 14, ey + 42]], '#fbf4e2', '#e0d0ac', 3); K.line(x, r, [[ex - 8, ey + 16], [ex + 9, ey + 15]], 2.5, C.RED, 0.2); K.line(x, r, [[ex - 8, ey + 26], [ex + 9, ey + 25]], 2, C.INK, 0.2); };
  S.decor((x, r) => {
    // la mer de verre, dressée comme une vitrine : le ciel dedans, turquoise
    P.ciel(x, 0, 1080, [[0, '#bfe8e0'], [0.45, '#7ccac8'], [1, '#2f8a9c']]);
    for (let i = 0; i < 14; i++) { const px = -200 + i * 170 + r() * 60, w = 24 + r() * 70; P.rayon(x, [[px, -20], [px + w, -20], [px + w - 330, 1100], [px - 330, 1100]], '255,255,255', 0.12 + r() * 0.1, 3); }
    P.dallage(x, r, 850, 1080, 440, { c0: '#d8f0e8', c1: '#58a8ac', n: 12, rows: 3, air: '40,110,130', airA: 0.25 });
    // le triangle des trois fêlures, et derrière, l'eau profonde
    const T = [[440, 96], [784, 806], [96, 806]];
    P.dans(x, r, T, 0, () => { P.ciel(x, 96, 806, [[0, '#3f9ab0'], [0.6, '#26688c'], [1, '#1b4470']], 80, 800); for (let i = 0; i < 24; i++) { const wx = 100 + r() * 680, wy = 200 + r() * 590; K.line(x, r, [[wx, wy], [wx + 34, wy - 3]], 2.5, '#7cc8d0', 0.5); } for (let i = 0; i < 16; i++) K.shape(x, r, K.ellipsePts(140 + r() * 600, 250 + r() * 520, 5 + r() * 6, 5 + r() * 6, 12), null, 2); });
    const zig = (a, b) => { const q = [a]; for (let k = 1; k < 9; k++) { const t = k / 9; q.push([a[0] + (b[0] - a[0]) * t + (r() - 0.5) * 16, a[1] + (b[1] - a[1]) * t + (r() - 0.5) * 16]); } q.push(b); return q; };
    [[T[0], T[1]], [T[1], T[2]], [T[2], T[0]]].forEach(q => { const z = zig(q[0], q[1]); K.line(x, r, z, 15, C.INK, 0.6); K.line(x, r, z, 5, '#f4fffb', 0.6); });
    [[T[0], [446, -10]], [T[1], [900, 850]], [T[2], [-20, 842]]].forEach(q => K.line(x, r, zig(q[0], q[1]), 5, C.INK, 1)); [[[606, 440], [680, 400], [700, 350]], [[250, 490], [180, 460], [150, 470]]].forEach(q => K.line(x, r, q, 4, C.INK, 1));
    // ce qui a disparu : un bateau, une aile, une chemise, un parapluie, chacun son étiquette
    P.forme(x, r, [[362, 306], [518, 304], [494, 352], [388, 352]], '#e8573f', '#a32a22', 5); K.line(x, r, [[440, 304], [440, 204]], 6, C.INK, 0.3); P.forme(x, r, [[446, 208], [500, 290], [446, 292]], '#fbf4e2', '#e0d0ac', 4);
    P.forme(x, r, [[232, 560], [424, 476], [440, 500], [256, 606]], '#f1ead7', '#b8b8c0', 5); K.line(x, r, [[270, 566], [410, 500]], 4, C.RED, 0.4); etiq(x, r, 262, 602, 26, -6);
    P.forme(x, r, [[516, 470], [596, 470], [650, 540], [612, 566], [592, 542], [596, 662], [512, 662], [514, 544], [492, 566], [456, 536]], '#f2c14a', '#c48c22', 5); K.shape(x, r, [[534, 470], [578, 470], [556, 494]], '#26688c', 4); [520, 566, 610].forEach(y => K.blob(x, r, 556, y, 4.5, 4.5, C.INK, 0));
    // un présentoir de musée, à droite, avec son cordon
    [[1660, 600], [1860, 600]].forEach(q => { P.ombre(x, q[0], 974, 40, 8, 0.35); K.line(x, r, [[q[0], 966], [q[0], 770]], 15, C.INK, 0.3); K.line(x, r, [[q[0], 966], [q[0], 770]], 8, '#e0ac35', 0.3); K.blob(x, r, q[0], 762, 15, 15, '#e0ac35', 4); K.blob(x, r, q[0], 968, 34, 10, '#e0ac35', 4); });
    P.chainette(x, r, 1660, 790, 1860, 790, 62, 17, C.INK); P.chainette(x, r, 1660, 790, 1860, 790, 62, 9, C.RED);
    R(x, r, 1630, 350, 1880, 560, '#fbf4e2', '#e0d0ac', 6); S.text(x, 'OBJETS', 1755, 402, 31, C.INK, { spacing: 4 }); S.text(x, 'PERDUS', 1755, 446, 31, C.INK, { spacing: 4 }); S.text(x, 'enfin, trouvés', 1755, 506, 22, C.RED, { italic: 1 });
    P.lumiere(x, { ombre: '#0c3048', force: 0.26, flou: 30, feux: [{ x: 440, y: 480, r: 720, k: 1, c: '200,255,240', a: 0.12 }, { x: 1300, y: 520, r: 800, k: 0.9 }] });
    P.vignette(x, 0.28, 900, 540, 780, 1400, '6,40,60');
  });
  // le marteau : casser le verre (deux petites étoiles d'impact)
  const m = S.piece('marteau', 60, 640, 300, 320, (x, r) => { K.line(x, r, [[120, 930], [250, 720]], 25, C.INK, 0.5); K.line(x, r, [[120, 930], [250, 720]], 15, '#c08250', 0.5); x.save(); x.translate(256, 710); x.rotate(0.555); P.forme(x, r, [[-66, -32], [58, -32], [70, -18], [70, 18], [58, 32], [-66, 32]], '#aab4c0', '#5e6874', 6); K.line(x, r, [[-44, -32], [-44, 32]], 4, C.INK, 0.2); K.line(x, r, [[-36, -18], [40, -18]], 5, '#e4eaf0', 0.2); x.restore(); });
  S.objet({ option: 0, piece: m, bob: 3, bobT: 2.2, son: 'verre' });
  // le bouquet de clés et ses étiquettes
  const cl = S.piece('cles', 390, 580, 200, 260, (x, r) => { K.ring(x, r, 488, 624, 32, 32, 7, 7, '#e0ac35', 3.5); [[-34, 0.5], [0, 0], [36, -0.5]].forEach((q, i) => { x.save(); x.translate(488 + q[0] * 0.6, 654); x.rotate(q[1]); K.line(x, r, [[0, 0], [0, 64]], 15, C.INK, 0.2); K.line(x, r, [[0, 0], [0, 64]], 8, '#f2c14a', 0.2); K.line(x, r, [[0, 58], [15, 58]], 8, C.INK, 0.2); K.line(x, r, [[0, 42], [12, 42]], 8, C.INK, 0.2); x.restore(); }); etiq(x, r, 440, 700, 34, -8); etiq(x, r, 490, 722, 44, 2); etiq(x, r, 540, 700, 40, 8); });
  S.objet({ option: 1, piece: cl, bob: 5, bobT: 3.4, son: 'cles' });
  // la sortie : une bouée pendue à son pieu, une flèche
  const b = S.piece('bouee', 720, 590, 220, 380, (x, r) => { P.ombre(x, 830, 954, 70, 10, 0.4); K.line(x, r, [[830, 950], [830, 620]], 31, C.INK, 0.5); K.line(x, r, [[830, 950], [830, 620]], 20, '#b8854a', 0.5);
    K.ring(x, r, 830, 742, 66, 66, 26, 26, '#fbf4e2', 6); [0, 1, 2, 3].forEach(k => { const a = k * Math.PI / 2 + 0.78; x.save(); x.translate(830 + Math.cos(a) * 66, 742 + Math.sin(a) * 66); x.rotate(a); P.forme(x, r, [[-14, -17], [14, -17], [14, 17], [-14, 17]], '#e8573f', '#b83a2a', 3.5); x.restore(); });
    P.forme(x, r, [[752, 850], [886, 850], [920, 878], [886, 906], [752, 906]], '#f2c14a', '#c48c22', 5); S.text(x, 'SORTIE', 824, 880, 25, C.INK, { spacing: 2 }); });
  S.objet({ option: 2, piece: b, son: 'splash' });
  const bul = S.piece('bulles', 300, 380, 300, 260, (x, r) => { [[330, 600, 11], [352, 548, 7], [470, 440, 10], [452, 398, 6], [580, 420, 8]].forEach(q => { K.shape(x, r, K.ellipsePts(q[0], q[1], q[2], q[2], 14), 'rgba(220,255,250,0.35)', 2.5); }); });
  S.calque({ frames: [bul], bob: 26, bobT: 6, alphaMin: 0.3, alphaT: 3 });
  S.bruit('goutte', 5, 0.18, 1); S.bruit('verre', 14, 0.06, 7);
};
