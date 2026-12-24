// La Treizième Porte, zone secrète de la Cité (« ILS SONT TREIZE. ILS DÉCIDENT DE TOUT. ») : une loge de gardien vide. La porte verte, « Je reviens. »,
// le tableau des clés, et tout le courrier du monde, jamais ouvert, qui continue d'arriver par la fente. Les réponses : la pile du courrier (ouvrir),
// le tableau (prendre les clés), la porte (la refermer).
window.SCENES = window.SCENES || {};
window.SCENES.secret_cite = S => {
  const { C, K, P } = S, R = (x, r, x0, y0, x1, y1, c0, c1, lw) => P.forme(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], c0, c1, lw);
  S.layout('objets'); S.sansFiche();
  const lettre = (x, r, cx, cy, w, a, seal) => { const h = w * 0.62; x.save(); x.translate(cx, cy); x.rotate(a); P.forme(x, r, [[-w / 2, -h / 2], [w / 2, -h / 2], [w / 2, h / 2], [-w / 2, h / 2]], '#fdf6e4', '#e2d2ae', 3.5); K.line(x, r, [[-w / 2, -h / 2], [0, h * 0.12], [w / 2, -h / 2]], 2.6, C.INK, 0.3); if (seal) K.blob(x, r, 0, h * 0.12, w * 0.1, w * 0.1, C.RED, 2.5); x.restore(); };
  S.decor((x, r) => {
    // la loge : un papier peint ocre à losanges, une boiserie lie-de-vin, un parquet
    P.ciel(x, 0, 660, [[0, '#e8b75c'], [1, '#f2d08a']]);
    x.save(); x.globalAlpha = 0.5; for (let j = 0; j < 6; j++) for (let i = 0; i < 17; i++) { const cx = i * 120 + (j % 2) * 60, cy = 50 + j * 112; K.shape(x, r, [[cx, cy - 24], [cx + 17, cy], [cx, cy + 24], [cx - 17, cy]], '#d8963c', 0); K.blob(x, r, cx, cy, 4, 4, '#fbe6b4', 0); } x.restore();
    P.ciel(x, 660, 890, [[0, '#9c4436'], [1, '#6e2c30']]); for (let i = 0; i < 12; i++) K.shape(x, r, [[i * 168 + 16, 704], [i * 168 + 144, 704], [i * 168 + 144, 852], [i * 168 + 16, 852]], '#8a3a34', 3.5);
    R(x, r, -10, 642, 1930, 674, '#b85a44', '#7a3232', 5); P.plancher(x, r, 890, 1080, 440, { c0: '#a86c40', c1: '#d29a5c', n: 14, airA: 0.2 });
    // le tapis rond devant la porte
    P.forme(x, r, K.ellipsePts(470, 968, 300, 60, 40), '#3a6ab8', '#264a88', 5); K.shape(x, r, K.ellipsePts(470, 968, 262, 47, 40), null, 3);
    // l'encadrement de la porte
    R(x, r, 316, 160, 634, 930, '#7a4a30', '#54301f', 6);
    // à droite : une horloge à treize heures, un parapluie, un fauteuil qui attend
    P.forme(x, r, K.ellipsePts(1756, 260, 104, 104, 40), '#7a4a30', '#54301f', 6); P.forme(x, r, K.ellipsePts(1756, 260, 82, 82, 36), '#fdf6e4', '#e6d6b2', 5);
    for (let k = 0; k < 13; k++) { const a = -Math.PI / 2 + k * Math.PI * 2 / 13; S.text(x, String(k || 13), 1756 + Math.cos(a) * 62, 262 + Math.sin(a) * 62, 16, k ? C.INK : C.RED); }
    P.ombre(x, 1770, 970, 150, 16, 0.4); [[1666, 1], [1870, 1]].forEach(q => K.line(x, r, [[q[0], 900], [q[0], 966]], 15, '#54301f', 0.3));
    P.forme(x, r, [[1664, 560], [1700, 508], [1838, 508], [1872, 560], [1868, 830], [1668, 830]], '#4a9068', '#2f6a4c', 7); [[1722, 590], [1770, 590], [1816, 590], [1746, 660], [1794, 660]].forEach(q => K.blob(x, r, q[0], q[1], 6, 6, '#e0ac35', 2.5));
    P.forme(x, r, [[1652, 790], [1886, 790], [1886, 908], [1652, 908]], '#58a078', '#357252', 7); [[1626, 1], [1912, 1]].forEach(q => P.forme(x, r, [[q[0] - 30, 730], [q[0] + 30, 730], [q[0] + 30, 910], [q[0] - 30, 910]], '#4a9068', '#2f6a4c', 6));
    lettre(x, r, 1770, 778, 74, 0.12, 1);
    // des lettres tombées partout
    [[620, 960, 62, 0.4, 1], [706, 1000, 66, -0.3, 1], [330, 1008, 64, 0.2, 0], [880, 1010, 60, 0.1, 1], [1560, 1000, 66, -0.2, 1]].forEach(q => lettre(x, r, ...q));
    P.lumiere(x, { ombre: '#3a1430', force: 0.26, flou: 30, feux: [{ x: 460, y: 480, r: 740, k: 1, c: '255,224,150', a: 0.14 }, { x: 1300, y: 520, r: 800, k: 0.9 }] });
    P.vignette(x, 0.3, 900, 540, 780, 1400, '50,16,34');
  });
  // le balancier de l'horloge, trop rapide
  const ai = S.piece('aiguilles', 1690, 194, 132, 132, (x, r) => { K.line(x, r, [[1756, 260], [1756, 212]], 7, C.INK, 0.2); K.line(x, r, [[1756, 260], [1786, 278]], 7, C.INK, 0.2); K.blob(x, r, 1756, 260, 8, 8, C.RED, 2); });
  S.calque({ frames: [ai], rot: 5, rotT: 1 });
  // la porte 13
  const p = S.piece('porte', 324, 90, 302, 850, (x, r) => { R(x, r, 408, 98, 540, 166, '#f2c14a', '#c48c22', 5); S.text(x, '13', 474, 134, 44, C.INK, { spacing: 3 });
    R(x, r, 334, 182, 616, 926, '#4f9a6a', '#2f6a4c', 7); [[366, 216, 584, 540], [366, 690, 584, 892]].forEach(q => K.shape(x, r, [[q[0], q[1]], [q[2], q[1]], [q[2], q[3]], [q[0], q[3]]], '#458a5e', 4));
    R(x, r, 398, 250, 552, 306, '#fdf6e4', '#e2d2ae', 4); S.text(x, 'LOGE', 475, 280, 32, C.INK, { spacing: 4 });
    x.save(); x.translate(475, 408); x.rotate(-0.05); P.forme(x, r, [[-92, -48], [92, -48], [92, 48], [-92, 48]], '#fdf6e4', '#e2d2ae', 4); S.text(x, 'Je reviens.', 0, 8, 34, C.INK, { italic: 1 }); K.blob(x, r, 0, -42, 8, 8, C.RED, 2.5); x.restore();
    R(x, r, 398, 596, 552, 636, '#e0ac35', '#a87a1c', 5); R(x, r, 412, 608, 538, 624, '#1d1522', '#1d1522', 3); K.blob(x, r, 582, 616, 17, 17, '#f2c14a', 5); });
  S.objet({ option: 2, piece: p, son: 'toc' });
  // le courrier qui continue d'arriver
  const l0 = S.piece('lettre_a', 420, 600, 120, 60, (x, r) => lettre(x, r, 476, 630, 82, 0.05, 1));
  S.calque({ frames: ['', l0, ''], durees: [3.2, 0.9, 1.4], sons: ['', 'feuilles', ''], volume: 0.14, bob: 4, bobT: 0.9 });
  // la pile du courrier
  const c = S.piece('courrier', 30, 330, 290, 640, (x, r) => { P.ombre(x, 172, 944, 140, 14, 0.45); for (let i = 0; i < 19; i++) { const y = 922 - i * 27, dx = Math.sin(i * 1.7) * 13 + (i > 14 ? (i - 14) * 5 : 0), w = 104 - (i % 3) * 7; x.save(); x.translate(168 + dx, y); x.rotate(Math.sin(i * 2.3) * 0.07); P.forme(x, r, [[-w, -15], [w, -15], [w, 15], [-w, 15]], i % 4 === 2 ? '#f0d8a4' : i % 5 === 3 ? '#cfe0e8' : '#fdf6e4', '#dcc8a0', 4); if (i % 2) K.blob(x, r, w - 26, 0, 7, 7, C.RED, 2); else K.line(x, r, [[-w + 20, 0], [-w + 84, 0]], 3, C.INK, 0.2); x.restore(); } lettre(x, r, 200, 384, 104, -0.16, 1); });
  S.objet({ option: 0, piece: c, son: 'feuilles' });
  // le tableau des clés : une place est vide
  const t = S.piece('tableau', 666, 300, 240, 330, (x, r) => { S.drop(x, 680, 314, 892, 610, 0.3, 10); R(x, r, 680, 314, 892, 610, '#c2412b', '#8a2a24', 6); K.shape(x, r, [[694, 328], [878, 328], [878, 596], [694, 596]], '#a8362a', 3);
    for (let j = 0; j < 2; j++) for (let i = 0; i < 3; i++) { const cx = 730 + i * 56, cy = 366 + j * 124; K.blob(x, r, cx, cy, 5, 5, C.INK, 0); if (i === 1 && j === 1) continue; K.ring(x, r, cx, cy + 18, 15, 15, 6, 6, '#f2c14a', 3); K.line(x, r, [[cx, cy + 34], [cx, cy + 78]], 13, C.INK, 0.2); K.line(x, r, [[cx, cy + 34], [cx, cy + 78]], 6, '#f2c14a', 0.2); K.line(x, r, [[cx, cy + 74], [cx + 13, cy + 74]], 7, C.INK, 0.2); K.line(x, r, [[cx, cy + 60], [cx + 11, cy + 60]], 7, C.INK, 0.2); } });
  S.objet({ option: 1, piece: t, bob: 1.5, bobT: 3, son: 'cles' });
  S.bruit('tictac', 2, 0.12, 0.5); S.bruit('toc', 13, 0.1, 6);
};
