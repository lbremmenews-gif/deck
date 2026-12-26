// La Fabrique de Nuages, zone secrète de l'Échelle (« ILS NOUS VAPORISENT. ») : l'intérieur d'un silo. Une grosse machine bleue avale ce qu'on a
// effacé par son entonnoir et souffle des nuages par le tuyau ; l'aiguille de son cadran tremble. Les réponses : les tas (fouiller), le grand levier
// rouge (arrêter la machine), la trappe et son échelle vers le beau temps (ressortir).
window.SCENES = window.SCENES || {};
window.SCENES.secret_echelle = S => {
  const { C, K, P } = S, R = (x, r, x0, y0, x1, y1, c0, c1, lw) => P.forme(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], c0, c1, lw);
  S.layout('objets'); S.sansFiche();
  const tas = (x, r, cx, by, w, h) => P.forme(x, r, [[cx - w, by], [cx - w * 0.72, by - h * 0.42], [cx - w * 0.36, by - h * 0.8], [cx - w * 0.05, by - h], [cx + w * 0.3, by - h * 0.76], [cx + w * 0.66, by - h * 0.36], [cx + w, by]], '#fffaf0', '#cbbfd2', 5);
  S.decor((x, r) => {
    // la tôle du silo : de longues plaques rivetées, tièdes en haut, bleutées en bas
    P.ciel(x, 0, 860, [[0, '#e7b98a'], [0.5, '#d7c2ae'], [1, '#8fa6b8']]);
    for (let i = 0; i <= 12; i++) { const px = i * 160; K.line(x, r, [[px, 0], [px, 862]], 3.5, '#5a4a52', 0.8); x.save(); x.globalAlpha = 0.1; x.fillStyle = i % 2 ? '#fff' : '#2a2038'; x.fillRect(px, 0, 160, 862); x.restore(); for (let k = 0; k < 6; k++) { K.blob(x, r, px + 14, 60 + k * 150, 4, 4, '#6a5a60', 0); K.blob(x, r, px + 146, 60 + k * 150, 4, 4, '#6a5a60', 0); } }
    [250, 560].forEach(y => R(x, r, -10, y, 1930, y + 20, '#a8857a', '#6a4f58', 4));
    P.dallage(x, r, 860, 1080, 480, { c0: '#d8cdb8', c1: '#8a8494', n: 14, rows: 3, air: '60,50,80', airA: 0.25 });
    // la fenêtre ronde : dehors, une seule bande blanche qui s'arrête net
    P.dans(x, r, K.ellipsePts(1730, 400, 120, 120, 40), 9, () => { P.ciel(x, 270, 530, [[0, '#4f8fc8'], [1, '#bfe0ee']], 1600, 1860); x.fillStyle = '#ffffff'; x.save(); x.translate(1640, 440); x.rotate(-0.35); x.fillRect(-60, -14, 150, 26); x.restore(); });
    K.shape(x, r, K.ellipsePts(1730, 400, 136, 136, 40), null, 5); K.line(x, r, [[1730, 282], [1730, 518]], 6, C.INK, 0.5); K.line(x, r, [[1612, 400], [1848, 400]], 6, C.INK, 0.5);
    // la machine : la caisse bleue, l'entonnoir doré, le tuyau qui sort par le toit
    P.ombre(x, 500, 900, 260, 24, 0.5);
    K.line(x, r, [[640, 620], [740, 620], [740, -20]], 78, C.INK, 0.6); K.line(x, r, [[640, 620], [740, 620], [740, -20]], 66, '#2f5da8', 0.6); [420, 180].forEach(y => R(x, r, 698, y, 782, y + 26, '#e0ac35', '#a87a1c', 4));
    P.forme(x, r, [[316, 250], [684, 250], [598, 402], [402, 402]], '#efc04a', '#c48c22', 6); K.line(x, r, [[330, 272], [670, 272]], 3, C.INK, 0.5);
    R(x, r, 350, 400, 650, 890, '#3a6ab8', '#234880', 7); R(x, r, 372, 420, 628, 868, null, null, 2.5);
    [[386, 436], [614, 436], [386, 852], [614, 852]].forEach(q => K.blob(x, r, q[0], q[1], 6, 6, '#e0ac35', 2.5));
    P.forme(x, r, K.ellipsePts(500, 540, 86, 86, 36), '#fbf4e2', '#d8c9a8', 6); for (let k = 0; k < 9; k++) { const a = Math.PI * (0.85 + k * 0.1625); K.line(x, r, [[500 + Math.cos(a) * 62, 540 + Math.sin(a) * 62], [500 + Math.cos(a) * 74, 540 + Math.sin(a) * 74]], k > 6 ? 6 : 3, k > 6 ? C.RED : C.INK, 0.2); }
    R(x, r, 392, 700, 608, 762, '#f6edd8', '#ddcfae', 4); S.text(x, "C'EST PLUS PROPRE", 500, 732, 19, C.INK, { spacing: 1, max: 200 });
    [430, 500, 570].forEach((q, i) => K.blob(x, r, q, 816, 14, 14, [C.RED, C.YELLOW, '#5e8c61'][i], 3));
    // le tapis roulant qui apporte ce qu'on efface
    P.forme(x, r, [[-20, 380], [330, 300], [334, 330], [-20, 414]], '#4a4456', '#2a2636', 5); [[40, 366], [130, 346], [220, 326]].forEach((q, i) => K.blob(x, r, q[0], q[1], 22, 14, '#fffaf0', 3)); [30, 150, 270].forEach(q => K.line(x, r, [[q, 400 - q * 0.2], [q, 862]], 6, '#5a4a52', 0.5));
    P.lumiere(x, { ombre: '#241a38', force: 0.3, flou: 30, feux: [{ x: 500, y: 560, r: 620, k: 1 }, { x: 1730, y: 400, r: 420, k: 1, c: '190,225,255', a: 0.22 }, { x: 860, y: 520, r: 420, k: 1, c: '255,240,190', a: 0.25 }, { x: 1250, y: 560, r: 700, k: 0.7 }] });
    P.vignette(x, 0.3, 900, 540, 760, 1400, '30,16,40');
  });
  // l'aiguille tremble dans le rouge
  const aig = S.piece('aiguille', 420, 460, 160, 160, (x, r) => { K.line(x, r, [[486, 552], [554, 506]], 7, C.RED, 0.2); K.blob(x, r, 500, 540, 11, 11, C.INK, 0); });
  S.calque({ frames: [aig], rot: 9, rotT: 0.45 });
  // les nuages neufs : ils montent dans le silo et sortent
  [[1130, 86, 210, 70, 15, 0], [590, 150, 200, 76, 19, 4], [1700, 180, 240, 84, 17, 8]].forEach((q, i) => { const n = S.piece('nuage_' + i, q[0] - q[2] / 2 - 20, q[1] - q[3] - 34, q[2] + 40, q[3] + 50, (x, r) => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#fffaf0', 4, { ventre: '150,140,180', ventreA: 0.5 })); S.calque({ frames: [n], bx: 40, bob: 12, bobT: q[4], phase: q[5] }); });
  // les tas : il en dépasse des lunettes, une chaussure, un chapeau
  const t = S.piece('tas', 20, 660, 330, 300, (x, r) => {
    P.ombre(x, 180, 934, 150, 14, 0.4); tas(x, r, 236, 930, 104, 130); tas(x, r, 132, 940, 104, 176);
    [[104, 838], [146, 834]].forEach(q => K.ring ? K.ring(x, r, q[0], q[1], 17, 17, 4, 4, C.INK, 0) : 0); K.line(x, r, [[121, 836], [129, 835]], 4, C.INK, 0.2);
    P.forme(x, r, [[232, 836], [258, 832], [262, 862], [292, 872], [290, 888], [236, 888]], '#c2412b', '#8a2a20', 4);
    P.forme(x, r, [[92, 766], [172, 760], [172, 772], [92, 778]], '#2a2438', '#15131a', 3); P.forme(x, r, [[108, 768], [112, 722], [154, 718], [156, 764]], '#3a3250', '#1c1828', 4); K.line(x, r, [[110, 756], [156, 752]], 6, C.YELLOW, 0.2);
  });
  S.objet({ option: 0, piece: t, son: 'souffle' });
  // le grand levier rouge
  const l = S.piece('levier', 640, 640, 150, 280, (x, r) => { R(x, r, 664, 800, 766, 906, '#e0ac35', '#a87a1c', 5); S.text(x, 'STOP', 715, 872, 26, C.INK, { spacing: 2 }); K.shape(x, r, K.ellipsePts(715, 826, 26, 16, 18), '#2a2438', 4); K.line(x, r, [[715, 826], [740, 700]], 17, C.INK, 0.4); K.line(x, r, [[715, 826], [740, 700]], 9, '#cfd2da', 0.4); P.forme(x, r, K.ellipsePts(742, 688, 27, 27, 22), '#e8573f', '#a32a22', 5); K.blob(x, r, 734, 679, 7, 5, '#ffd8c8', 0); });
  S.objet({ option: 1, piece: l, bob: 1.5, bobT: 0.4, son: 'clic' });
  // la trappe ouverte sur le beau temps, et son échelle
  const e = S.piece('trappe', 800, 470, 140, 450, (x, r) => { P.dans(x, r, [[812, 484], [928, 484], [928, 640], [812, 640]], 7, () => { P.ciel(x, 480, 644, [[0, '#4f9fd8'], [1, '#d8f0f4']], 800, 940); K.blob(x, r, 900, 520, 18, 18, '#ffd860', 3); P.cumulus(x, r, 858, 626, 90, 34, '#ffffff', 2.5); });
    [834, 906].forEach(q => { K.line(x, r, [[q, 600], [q, 906]], 13, C.INK, 0.4); K.line(x, r, [[q, 600], [q, 906]], 7, '#b8854a', 0.4); }); for (let k = 0; k < 6; k++) { const y = 660 + k * 44; K.line(x, r, [[834, y], [906, y]], 12, C.INK, 0.4); K.line(x, r, [[834, y], [906, y]], 6, '#d8a868', 0.4); } });
  S.objet({ option: 2, piece: e, son: 'chemin' });
  S.bruit('souffle', 6, 0.16, 1); S.bruit('vent', 11, 0.12, 4);
};
