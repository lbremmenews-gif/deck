// relics.js : les reliques, un objet par relique, dans le trait du jeu. À charger après cards.js.
// window.relicNames ; window.drawRelic(ctx, id) dessine dans un carré de 200 x 200 (fond transparent).
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH, GREEN = K.GREEN;
  const ASH = '#8d8790', KRAFT = '#c9a66b', GLASS = 'rgba(241,231,207,0.45)', DARK = '#8f3122';
  const at = (ctx, x, y, rot, k, fn) => { ctx.save(); ctx.translate(x, y); if (rot) ctx.rotate(rot); if (k && k !== 1) ctx.scale(k, k); fn(); ctx.restore(); };
  const dot = (ctx, r, x, y, s, col) => K.blob(ctx, r, x, y, s, s, col || INK, 0);
  const shadow = (ctx, r, w) => { ctx.save(); ctx.globalAlpha = 0.16; K.blob(ctx, r, 100, 178, w || 62, 9, INK, 0); ctx.restore(); };
  const ring = (ctx, r, x, y, rx, ry, lw, col) => { const p = K.ellipsePts(x, y, rx, ry, 18); p.push(p[0]); K.line(ctx, r, p, lw + 4, INK, 0.5); K.line(ctx, r, p, lw, col, 0.5); };
  const bell = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k, () => { K.shape(ctx, r, [[-12, -52], [12, -52], [30, -20], [38, 22], [50, 40], [-50, 40], [-38, 22], [-30, -20]], col || YELLOW, 5); K.blob(ctx, r, 0, -58, 10, 9, col || YELLOW, 4); K.line(ctx, r, [[-40, 26], [40, 26]], 3, INK, 0.4); });
  const R = {};

  R.dent_de_lait = (ctx, r) => { shadow(ctx, r, 74);
    K.shape(ctx, r, [[40, 110], [160, 110], [150, 46], [50, 46]], DARK, 5); K.shape(ctx, r, [[52, 104], [148, 104], [140, 56], [60, 56]], CREAM, 3);
    K.shape(ctx, r, [[28, 112], [172, 112], [162, 172], [38, 172]], RED, 5); K.shape(ctx, r, [[42, 120], [158, 120], [152, 146], [48, 146]], CREAM, 3);
    K.shape(ctx, r, [[93, 122], [107, 122], [108, 132], [104, 142], [100, 135], [96, 142], [92, 132]], '#fffdf4', 3); K.blob(ctx, r, 100, 160, 7, 5, YELLOW, 3); };
  R.auriculaire = (ctx, r) => { shadow(ctx, r, 66);
    K.shape(ctx, r, [[44, 150], [156, 150], [164, 172], [36, 172]], YELLOW, 5);
    at(ctx, 100, 150, 0.32, 1, () => { K.shape(ctx, r, [[-13, 0], [-12, -62], [0, -76], [12, -62], [13, 0]], FLESH, 5); K.shape(ctx, r, [[-7, -60], [0, -70], [7, -60], [6, -48], [-6, -48]], CREAM, 2.5); K.line(ctx, r, [[-9, -30], [9, -30]], 2.5, INK, 0.3); });
    K.shape(ctx, r, [[50, 150], [50, 80], [62, 46], [100, 30], [138, 46], [150, 80], [150, 150]], GLASS, 5); K.blob(ctx, r, 100, 26, 8, 7, YELLOW, 4); K.line(ctx, r, [[64, 84], [70, 58]], 3, CREAM, 0.3); };
  R.plume_tombee = (ctx, r) => { shadow(ctx, r, 60);
    [[[86, 96], [148, 30], [160, 44], [100, 108]], [[100, 108], [160, 44], [170, 62], [116, 118]]].forEach(q => K.shape(ctx, r, q, CREAM, 4));
    K.shape(ctx, r, [[72, 96], [134, 22], [150, 30], [86, 100]], '#fffdf4', 5); K.line(ctx, r, [[78, 98], [142, 26]], 2.5, INK, 0.3); [[96, 78], [110, 62], [124, 46]].forEach(q => K.line(ctx, r, [[q[0] - 6, q[1] - 8], [q[0], q[1]], [q[0] + 8, q[1] + 4]], 2, INK, 0.3));
    K.shape(ctx, r, [[46, 96], [154, 96], [148, 172], [100, 180], [52, 172]], BLUE, 5); K.shape(ctx, r, [[46, 96], [154, 96], [142, 122], [100, 130], [58, 122]], BLUE, 4); dot(ctx, r, 100, 118, 5, YELLOW); };
  R.fiole_larmes = (ctx, r) => { shadow(ctx, r, 52);
    K.shape(ctx, r, [[86, 62], [114, 62], [114, 88], [142, 116], [146, 150], [128, 172], [72, 172], [54, 150], [58, 116], [86, 88]], GLASS, 5);
    K.shape(ctx, r, [[100, 104], [122, 140], [112, 160], [88, 160], [78, 140]], BLUE, 4); K.line(ctx, r, [[90, 144], [96, 152]], 3, CREAM, 0.2);
    K.shape(ctx, r, [[82, 40], [118, 40], [120, 64], [80, 64]], RED, 5); K.line(ctx, r, [[92, 64], [90, 78]], 5, RED, 0.5); K.line(ctx, r, [[66, 122], [70, 146]], 3, CREAM, 0.3); };
  R.rotule = (ctx, r) => { shadow(ctx, r, 54);
    K.shape(ctx, r, [[78, 108], [122, 108], [128, 172], [72, 172]], YELLOW, 5); K.shape(ctx, r, [[66, 98], [134, 98], [130, 112], [70, 112]], YELLOW, 4);
    K.blob(ctx, r, 100, 64, 40, 38, CREAM, 5); K.line(ctx, r, [[78, 50], [86, 40], [98, 36]], 4, '#fffdf4', 0.3); K.line(ctx, r, [[112, 84], [124, 70]], 2.5, INK, 0.3);
    K.line(ctx, r, [[132, 86], [150, 110], [146, 128]], 2.5, INK, 0.8); K.shape(ctx, r, [[134, 126], [162, 122], [166, 152], [138, 156]], CREAM, 3.5); dot(ctx, r, 142, 132, 2.5); K.line(ctx, r, [[146, 142], [158, 140]], 2, INK, 0.2); };
  R.ongle_incarne = (ctx, r) => { shadow(ctx, r, 70);
    K.shape(ctx, r, [[36, 118], [70, 104], [130, 104], [164, 118], [170, 150], [150, 170], [50, 170], [30, 150]], RED, 5); [[30, 150], [170, 150], [50, 170], [150, 170]].forEach(q => K.blob(ctx, r, q[0], q[1] + 4, 7, 9, YELLOW, 3));
    K.line(ctx, r, [[60, 128], [100, 120], [140, 128]], 2.5, DARK, 0.5);
    K.shape(ctx, r, [[98, 128], [84, 60], [96, 30], [116, 26], [124, 54], [110, 126]], YELLOW, 5); K.line(ctx, r, [[102, 44], [106, 110]], 2.5, CREAM, 0.3); };
  R.tronc = (ctx, r) => { shadow(ctx, r, 66);
    K.shape(ctx, r, [[46, 60], [154, 60], [158, 170], [42, 170]], KRAFT, 5); K.shape(ctx, r, [[38, 44], [162, 44], [158, 66], [42, 66]], YELLOW, 5);
    K.line(ctx, r, [[76, 54], [124, 54]], 7, INK, 0.3); [[54, 76], [146, 76], [54, 158], [146, 158]].forEach(q => { dot(ctx, r, q[0], q[1], 5, ASH); K.line(ctx, r, [[q[0] - 3, q[1] - 3], [q[0] + 3, q[1] + 3]], 2, INK, 0.1); });
    K.shape(ctx, r, [[84, 112], [116, 112], [118, 142], [82, 142]], YELLOW, 4); K.line(ctx, r, [[90, 112], [90, 98], [100, 90], [110, 98], [110, 112]], 5, INK, 0.3); dot(ctx, r, 100, 126, 4);
    [[30, 52], [22, 78], [172, 58]].forEach((q, i) => K.shape(ctx, r, [[q[0], q[1]], [q[0] + 10, q[1] + 3], [q[0] + 6, q[1] + 12]], CREAM, 2.5));
    [[150, 30], [166, 22]].forEach(q => K.line(ctx, r, [[q[0] - 6, q[1] + 5], [q[0], q[1]], [q[0] + 7, q[1] + 3]], 3, INK, 0.3)); };
  R.oeil_de_verre = (ctx, r) => { shadow(ctx, r, 50);
    K.shape(ctx, r, [[78, 150], [122, 150], [132, 172], [68, 172]], YELLOW, 5); K.line(ctx, r, [[100, 134], [100, 152]], 8, INK, 0.2);
    K.blob(ctx, r, 100, 86, 54, 52, '#fffdf4', 5); K.blob(ctx, r, 132, 70, 22, 24, BLUE, 4); dot(ctx, r, 140, 66, 10); dot(ctx, r, 134, 60, 3.5, CREAM);
    K.line(ctx, r, [[60, 96], [72, 112], [70, 122]], 2, RED, 0.6); K.line(ctx, r, [[68, 66], [58, 80]], 2, RED, 0.6); };
  R.chapelet = (ctx, r) => { shadow(ctx, r, 58);
    [[62, 50], [52, 42], [40, 34]].forEach((q, i) => { const pts = K.ellipsePts(100, 84, q[0], q[1], 18 + i * 2); pts.push(pts[0]); K.line(ctx, r, pts, 2, INK, 0.6); pts.forEach((p, j) => K.blob(ctx, r, p[0], p[1], 6 - i * 0.6, 6 - i * 0.6, (j + i) % 4 === 0 ? RED : YELLOW, 2.5)); });
    K.line(ctx, r, [[100, 134], [100, 156]], 2.5, INK, 0.4); K.shape(ctx, r, [[94, 148], [106, 148], [106, 158], [116, 158], [116, 168], [106, 168], [106, 186], [94, 186], [94, 168], [84, 168], [84, 158], [94, 158]], YELLOW, 3.5); };
  R.vertebre = (ctx, r) => { shadow(ctx, r, 64);
    K.shape(ctx, r, [[34, 36], [142, 36], [142, 168], [34, 168]], RED, 5); K.shape(ctx, r, [[46, 48], [130, 48], [130, 156], [46, 156]], '#e9e2cf', 4);
    K.blob(ctx, r, 88, 110, 22, 18, CREAM, 4.5); K.blob(ctx, r, 88, 110, 8, 7, INK, 0); [[62, 92], [114, 92]].forEach(q => K.shape(ctx, r, [[88, 98], [q[0], q[1] - 12], [q[0] + (q[0] < 88 ? -4 : 4), q[1] + 4]], CREAM, 4)); K.shape(ctx, r, [[80, 92], [88, 66], [96, 92]], CREAM, 4);
    K.line(ctx, r, [[54, 60], [72, 78]], 3, '#fffdf4', 0.3);
    K.line(ctx, r, [[142, 60], [158, 60], [164, 92]], 2.5, INK, 0.6); at(ctx, 164, 96, 0.2, 1, () => { K.line(ctx, r, [[0, 0], [0, 52]], 8, INK, 0.2); K.line(ctx, r, [[0, 0], [0, 52]], 4, KRAFT, 0.2); K.shape(ctx, r, [[-14, -8], [14, -8], [14, 10], [-14, 10]], ASH, 4); }); };
  R.calice = (ctx, r) => { shadow(ctx, r, 52);
    [[78, 12, RED], [96, 6, BLUE], [112, 10, GREEN], [128, 18, CREAM]].forEach(q => { K.line(ctx, r, [[q[0], q[1]], [96 + (q[0] - 100) * 0.3, 84]], 7, INK, 0.2); K.line(ctx, r, [[q[0], q[1]], [96 + (q[0] - 100) * 0.3, 84]], 3.5, q[2], 0.2); });
    K.shape(ctx, r, [[52, 56], [78, 60], [84, 48], [96, 62], [148, 56], [138, 96], [112, 114], [88, 114], [62, 96]], YELLOW, 5);
    K.shape(ctx, r, [[92, 114], [108, 114], [106, 148], [94, 148]], YELLOW, 4); K.blob(ctx, r, 100, 130, 12, 8, YELLOW, 4); K.shape(ctx, r, [[66, 172], [76, 150], [124, 150], [134, 172]], YELLOW, 5); dot(ctx, r, 100, 84, 7, RED); };
  R.clochette = (ctx, r) => { shadow(ctx, r, 50);
    K.line(ctx, r, [[100, 28], [100, 52]], 12, INK, 0.2); K.line(ctx, r, [[100, 28], [100, 52]], 6, KRAFT, 0.2); K.blob(ctx, r, 100, 24, 11, 10, KRAFT, 4);
    bell(ctx, r, 100, 112, 1.15, YELLOW); K.blob(ctx, r, 100, 160, 34, 9, INK, 0); K.blob(ctx, r, 100, 158, 26, 5, DARK, 0);
    [[38, 96, -1], [162, 96, 1]].forEach(q => [0, 1].forEach(i => K.line(ctx, r, [[q[0] - q[2] * i * 12, q[1] - 18 - i * 6], [q[0] + q[2] * (8 - i * 12), q[1]], [q[0] - q[2] * i * 12, q[1] + 18 + i * 6]], 3.5, INK, 0.4))); };
  R.suaire = (ctx, r) => { shadow(ctx, r, 70);
    K.shape(ctx, r, [[30, 40], [172, 34], [166, 160], [140, 172], [120, 158], [96, 172], [70, 158], [36, 168]], CREAM, 5);
    ctx.save(); ctx.globalAlpha = 0.7; for (let i = 0; i < 4; i++) { K.line(ctx, r, [[48 + i * 34, 40], [46 + i * 34, 162]], 7, RED, 1.5); K.line(ctx, r, [[32, 60 + i * 30], [168, 56 + i * 30]], 7, RED, 1.5); } ctx.restore();
    ctx.save(); ctx.globalAlpha = 0.62; K.blob(ctx, r, 80, 88, 9, 11, INK, 0); K.blob(ctx, r, 122, 86, 9, 11, INK, 0); K.line(ctx, r, [[66, 116], [82, 134], [102, 140], [122, 132], [136, 114]], 7, INK, 1); ctx.restore(); };
  R.tibia = (ctx, r) => { shadow(ctx, r, 68);
    K.shape(ctx, r, [[30, 60], [100, 24], [170, 60], [170, 140], [30, 140]], YELLOW, 5); K.shape(ctx, r, [[44, 68], [156, 68], [156, 130], [44, 130]], GLASS, 4); K.blob(ctx, r, 100, 38, 8, 8, RED, 3);
    at(ctx, 100, 99, -0.12, 1, () => { K.shape(ctx, r, [[-40, -7], [40, -7], [40, 7], [-40, 7]], CREAM, 4); [[-44, -8], [-44, 8], [44, -8], [44, 8]].forEach(q => K.blob(ctx, r, q[0], q[1], 9, 8, CREAM, 4)); });
    K.shape(ctx, r, [[52, 146], [148, 146], [148, 172], [52, 172]], KRAFT, 4.5); K.hatch(ctx, r, 62, 152, 138, 166, 9, 9, 0.6); };
  R.aureole_cabossee = (ctx, r) => { shadow(ctx, r, 62);
    const p = [[38, 96], [52, 66], [86, 54], [118, 60], [150, 52], [166, 84], [158, 116], [128, 124], [100, 136], [64, 128]]; p.push(p[0]);
    K.line(ctx, r, p, 22, INK, 0.6); K.line(ctx, r, p, 13, YELLOW, 0.6);
    [[118, 60, 0.4], [100, 136, -0.3], [64, 128, 0.9]].forEach(q => at(ctx, q[0], q[1], q[2], 1, () => { [-6, 0, 6].forEach(d => K.line(ctx, r, [[d, -13], [d + 3, 13]], 2.5, INK, 0.2)); K.line(ctx, r, [[9, -13], [18, -22], [14, -8]], 2, INK, 0.2); }));
    [[30, 44], [170, 40], [176, 150]].forEach(q => [[0, -1], [1, 0], [0, 1], [-1, 0]].forEach(d => K.line(ctx, r, [[q[0] + d[0] * 3, q[1] + d[1] * 3], [q[0] + d[0] * 9, q[1] + d[1] * 9]], 2.5, YELLOW, 0.1))); };
  R.coeur_en_bocal = (ctx, r) => { shadow(ctx, r, 58);
    K.shape(ctx, r, [[52, 60], [148, 60], [156, 80], [156, 160], [144, 172], [56, 172], [44, 160], [44, 80]], GLASS, 5);
    K.shape(ctx, r, [[100, 150], [70, 118], [72, 96], [88, 90], [100, 102], [112, 90], [128, 96], [130, 118]], RED, 4.5); K.line(ctx, r, [[100, 102], [104, 76], [116, 70]], 5, DARK, 0.4); K.line(ctx, r, [[84, 104], [80, 116]], 3, CREAM, 0.2);
    K.shape(ctx, r, [[48, 36], [152, 36], [154, 62], [46, 62]], YELLOW, 5); [66, 84, 102, 120, 138].forEach(x => K.line(ctx, r, [[x, 40], [x, 58]], 2.5, INK, 0.2));
    K.shape(ctx, r, [[62, 136], [112, 140], [110, 164], [60, 160]], CREAM, 3.5); K.line(ctx, r, [[68, 146], [102, 149]], 2, INK, 0.2); K.line(ctx, r, [[68, 154], [92, 156]], 2, INK, 0.2); };
  R.langue_de_feu = (ctx, r) => { shadow(ctx, r, 50);
    K.shape(ctx, r, [[92, 128], [108, 128], [106, 156], [94, 156]], YELLOW, 4); K.shape(ctx, r, [[70, 120], [130, 120], [122, 132], [78, 132]], YELLOW, 5); K.shape(ctx, r, [[64, 172], [76, 154], [124, 154], [136, 172]], YELLOW, 5);
    K.shape(ctx, r, [[100, 20], [124, 52], [128, 78], [114, 98], [86, 98], [72, 78], [78, 50]], RED, 5); K.shape(ctx, r, [[100, 46], [114, 68], [110, 88], [90, 88], [86, 68]], YELLOW, 0);
    dot(ctx, r, 92, 66, 3.5); dot(ctx, r, 108, 66, 3.5); K.shape(ctx, r, [[92, 78], [108, 78], [108, 96], [100, 104], [92, 96]], FLESH, 3.5); K.line(ctx, r, [[100, 82], [100, 96]], 2, INK, 0.1); };
  R.pierre_a_aiguiser = (ctx, r) => { shadow(ctx, r, 74);
    K.shape(ctx, r, [[24, 132], [48, 104], [100, 96], [152, 104], [176, 132], [160, 158], [112, 168], [100, 140], [88, 168], [40, 158]], GREEN, 5); K.line(ctx, r, [[100, 140], [100, 104]], 2.5, INK, 0.4); K.line(ctx, r, [[100, 140], [58, 114]], 2, INK, 0.4); K.line(ctx, r, [[100, 140], [142, 114]], 2, INK, 0.4);
    at(ctx, 100, 104, -0.14, 1, () => { K.shape(ctx, r, [[-56, -18], [-20, -18], [0, -8], [20, -18], [56, -18], [58, 14], [-58, 14]], ASH, 5); K.line(ctx, r, [[-46, 2], [46, 2]], 2.5, INK, 0.4); K.line(ctx, r, [[-30, -10], [-12, -6]], 2.5, CREAM, 0.2); });
    [[150, 66], [164, 52]].forEach(q => K.line(ctx, r, [[q[0] - 7, q[1] + 6], [q[0] + 7, q[1] - 6]], 3, YELLOW, 0.2)); };
  R.coquille = (ctx, r) => { shadow(ctx, r, 60);
    K.shape(ctx, r, [[40, 128], [44, 84], [66, 50], [100, 36], [134, 50], [156, 84], [160, 128], [142, 112], [128, 132], [112, 110], [98, 134], [82, 112], [64, 132], [52, 114]], '#fffdf4', 5);
    K.line(ctx, r, [[100, 38], [92, 62], [106, 80], [96, 104]], 3, INK, 0.4); [[96, 60], [102, 84]].forEach(q => at(ctx, q[0], q[1], 0.5, 1, () => K.shape(ctx, r, [[-12, -5], [12, -5], [12, 5], [-12, 5]], YELLOW, 2.5)));
    K.line(ctx, r, [[60, 76], [72, 58]], 4, CREAM, 0.3); K.line(ctx, r, [[52, 140], [60, 164]], 4, INK, 0.5); K.line(ctx, r, [[148, 140], [140, 164]], 4, INK, 0.5); K.line(ctx, r, [[60, 164], [100, 172], [140, 164]], 4, INK, 0.5); };
  R.mouche_du_coche = (ctx, r) => { shadow(ctx, r, 72);
    ring(ctx, r, 68, 122, 42, 42, 9, YELLOW); for (let i = 0; i < 4; i++) { const a = i * Math.PI / 4 + 0.2; K.line(ctx, r, [[68 - Math.cos(a) * 38, 122 - Math.sin(a) * 38], [68 + Math.cos(a) * 38, 122 + Math.sin(a) * 38]], 5, INK, 0.2); } K.blob(ctx, r, 68, 122, 9, 9, RED, 4);
    K.line(ctx, r, [[104, 104], [136, 74]], 2.5, INK, 1);
    at(ctx, 150, 60, -0.5, 1, () => { K.shape(ctx, r, [[-8, -4], [-30, -30], [-6, -22]], CREAM, 3.5); K.shape(ctx, r, [[6, -4], [26, -32], [8, -22]], CREAM, 3.5); K.blob(ctx, r, 0, 4, 17, 13, INK, 0); K.blob(ctx, r, 18, 2, 10, 9, INK, 0); dot(ctx, r, 22, -1, 4, RED); [[-8, 14], [0, 16], [8, 14]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] - 3, q[1] + 10]], 2.5, INK, 0.2)); }); };
  R.eteignoir = (ctx, r) => { shadow(ctx, r, 48);
    at(ctx, 100, 100, 0.5, 1, () => { K.line(ctx, r, [[0, 86], [0, -40]], 11, INK, 0.3); K.line(ctx, r, [[0, 86], [0, -40]], 5, KRAFT, 0.3); K.line(ctx, r, [[0, -40], [-22, -52]], 8, INK, 0.3); K.line(ctx, r, [[0, -40], [-22, -52]], 4, YELLOW, 0.3);
      K.shape(ctx, r, [[-22, -92], [-44, -36], [-2, -36]], YELLOW, 5); K.blob(ctx, r, -22, -94, 6, 6, YELLOW, 3); });
    [[40, 150], [52, 164]].forEach(q => K.blob(ctx, r, q[0], q[1], 8, 6, null, 3)); };
  R.bougeoir = (ctx, r) => { shadow(ctx, r, 64);
    K.shape(ctx, r, [[46, 142], [154, 142], [140, 170], [60, 170]], YELLOW, 5); ring(ctx, r, 166, 150, 14, 14, 5, YELLOW); K.shape(ctx, r, [[86, 112], [114, 112], [112, 142], [88, 142]], CREAM, 4.5);
    K.shape(ctx, r, [[100, 104], [44, 84], [36, 46], [100, 66]], '#fffdf4', 4.5); K.shape(ctx, r, [[100, 104], [156, 84], [164, 46], [100, 66]], '#fffdf4', 4.5); K.line(ctx, r, [[100, 66], [100, 104]], 3, INK, 0.2);
    [[56, 62], [58, 76]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 32, q[1] + 10]], 2, INK, 0.3)); [[112, 74], [112, 88]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 32, q[1] - 10]], 2, INK, 0.3));
    K.shape(ctx, r, [[164, 46], [148, 50], [160, 62]], KRAFT, 3); };
  R.veilleuse = (ctx, r) => { shadow(ctx, r, 50);
    for (let i = 0; i < 10; i++) { const a = i / 10 * Math.PI * 2 + 0.2; K.line(ctx, r, [[100 + Math.cos(a) * 58, 90 + Math.sin(a) * 58], [100 + Math.cos(a) * (74 + (i % 2) * 12), 90 + Math.sin(a) * (74 + (i % 2) * 12)]], 5, INK, 0.3); }
    K.shape(ctx, r, [[116, 40], [84, 44], [60, 68], [56, 100], [72, 128], [102, 140], [130, 132], [104, 118], [92, 92], [98, 62]], CREAM, 5); dot(ctx, r, 78, 84, 4); K.line(ctx, r, [[72, 104], [80, 110], [90, 108]], 2.5, INK, 0.2);
    K.shape(ctx, r, [[76, 148], [124, 148], [130, 172], [70, 172]], BLUE, 5); K.line(ctx, r, [[100, 138], [100, 150]], 6, INK, 0.2); };
  R.de_pipe = (ctx, r) => { shadow(ctx, r, 62);
    K.shape(ctx, r, [[100, 28], [162, 58], [100, 90], [38, 58]], '#fffdf4', 5); K.shape(ctx, r, [[38, 58], [100, 90], [100, 164], [38, 130]], CREAM, 5); K.shape(ctx, r, [[162, 58], [100, 90], [100, 164], [162, 130]], '#e2d6b6', 5);
    [[78, 46], [100, 40], [122, 46], [78, 66], [100, 74], [122, 66]].forEach(q => K.blob(ctx, r, q[0], q[1], 5.5, 3.6, INK, 0));
    [[52, 82], [52, 104], [52, 126], [84, 98], [84, 120], [84, 142]].forEach(q => K.blob(ctx, r, q[0], q[1], 4.2, 5.4, INK, 0));
    [[116, 100], [116, 121], [116, 142], [148, 84], [148, 105], [148, 126], [132, 113]].forEach(q => K.blob(ctx, r, q[0], q[1], 4.2, 5.4, RED, 0)); };
  R.patte_de_lapin = (ctx, r) => { shadow(ctx, r, 46);
    ring(ctx, r, 100, 28, 12, 12, 4, YELLOW); K.line(ctx, r, [[100, 40], [100, 58]], 3, INK, 0.5); K.shape(ctx, r, [[86, 56], [114, 56], [112, 70], [88, 70]], YELLOW, 4);
    K.shape(ctx, r, [[88, 70], [112, 70], [116, 112], [100, 122], [84, 112]], '#fffdf4', 5); [[92, 108], [100, 112], [108, 108]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0], q[1] + 8]], 2.5, INK, 0.1));
    K.shape(ctx, r, [[80, 134], [72, 104], [82, 100], [92, 128]], '#fffdf4', 4.5); K.shape(ctx, r, [[120, 134], [128, 104], [118, 100], [108, 128]], '#fffdf4', 4.5); K.blob(ctx, r, 100, 150, 28, 24, '#fffdf4', 5);
    K.line(ctx, r, [[82, 138], [94, 144]], 3.5, INK, 0.1); K.line(ctx, r, [[118, 138], [106, 144]], 3.5, INK, 0.1); dot(ctx, r, 90, 150, 3.5); dot(ctx, r, 110, 150, 3.5); K.line(ctx, r, [[92, 164], [100, 160], [108, 164]], 2.5, INK, 0.1); dot(ctx, r, 100, 156, 3, RED); };
  R.couronne_en_carton = (ctx, r) => { shadow(ctx, r, 66);
    K.shape(ctx, r, [[36, 150], [30, 66], [58, 104], [78, 48], [100, 100], [122, 48], [142, 104], [170, 66], [164, 150]], KRAFT, 5);
    ctx.save(); ctx.setLineDash([7, 6]); K.line(ctx, r, [[42, 132], [158, 132]], 2.5, INK, 0.3); ctx.restore();
    [[78, 62], [122, 62]].forEach(q => K.blob(ctx, r, q[0], q[1], 6, 6, RED, 3)); K.shape(ctx, r, [[86, 110], [114, 110], [112, 124], [88, 124]], CREAM, 2.5);
    at(ctx, 150, 104, 0.3, 1, () => { K.line(ctx, r, [[0, -18], [0, 14], [8, 14], [8, -10], [-6, -10], [-6, 8]], 3, ASH, 0.1); }); };
  R.allumette_mouillee = (ctx, r) => { shadow(ctx, r, 44);
    at(ctx, 100, 104, 0.3, 1, () => { K.shape(ctx, r, [[-6, -30], [6, -30], [7, 70], [-7, 70]], CREAM, 4.5); K.blob(ctx, r, 0, -38, 12, 14, RED, 4.5); });
    at(ctx, 17, 6, 0, 1, () => { K.shape(ctx, r, [[86, 62], [70, 36], [80, 14], [86, 30], [98, 4], [112, 34], [104, 62]], GREEN, 5); K.shape(ctx, r, [[90, 56], [84, 40], [92, 28], [100, 44], [98, 56]], YELLOW, 0); });
    [[58, 96], [140, 84], [150, 128], [66, 142]].forEach(q => K.shape(ctx, r, [[q[0], q[1] - 10], [q[0] + 7, q[1] + 3], [q[0], q[1] + 9], [q[0] - 7, q[1] + 3]], BLUE, 3)); };
  R.vieille_peau = (ctx, r) => { shadow(ctx, r, 62);
    K.line(ctx, r, [[100, 26], [108, 20], [112, 30], [100, 44]], 4, INK, 0.2); K.line(ctx, r, [[40, 70], [100, 44], [160, 70]], 6, INK, 0.3);
    K.shape(ctx, r, [[44, 68], [156, 68], [150, 164], [132, 172], [118, 160], [100, 172], [82, 160], [68, 172], [50, 164]], '#dfe6e2', 5);
    for (let j = 0; j < 4; j++) for (let i = 0; i < 4; i++) K.line(ctx, r, [[56 + i * 21 + (j % 2) * 8, 84 + j * 19], [64 + i * 21 + (j % 2) * 8, 92 + j * 19], [72 + i * 21 + (j % 2) * 8, 84 + j * 19]], 2, BLUE, 0.2);
    K.line(ctx, r, [[100, 68], [100, 160]], 2.5, INK, 0.5); };
  R.oeuf_de_coq = (ctx, r) => { shadow(ctx, r, 56);
    K.blob(ctx, r, 100, 156, 20, 20, '#fffdf4', 5);
    K.shape(ctx, r, [[60, 140], [56, 104], [74, 80], [104, 76], [136, 88], [150, 60], [156, 96], [146, 132], [122, 146], [84, 148]], CREAM, 5);
    K.shape(ctx, r, [[78, 82], [70, 52], [84, 36], [102, 44], [106, 74]], CREAM, 5); K.shape(ctx, r, [[76, 44], [72, 26], [84, 34], [88, 18], [98, 32], [106, 22], [104, 44]], RED, 4);
    K.shape(ctx, r, [[70, 58], [50, 64], [72, 70]], YELLOW, 3.5); K.shape(ctx, r, [[74, 70], [70, 88], [82, 80]], RED, 3); dot(ctx, r, 86, 54, 3.5); K.line(ctx, r, [[80, 48], [92, 46]], 2.5, INK, 0.1);
    K.line(ctx, r, [[100, 104], [118, 116], [134, 108]], 2.5, INK, 0.4); };
  R.cloche_felee = (ctx, r) => { shadow(ctx, r, 58);
    bell(ctx, r, 100, 104, 1.3, YELLOW); K.line(ctx, r, [[98, 36], [106, 64], [94, 86], [108, 112], [98, 140], [104, 156]], 6, INK, 0.4);
    K.blob(ctx, r, 100, 164, 9, 8, DARK, 4);
    at(ctx, 162, 44, 0.4, 1, () => { K.blob(ctx, r, 0, 12, 8, 6, INK, 0); K.line(ctx, r, [[7, 12], [9, -16], [20, -10]], 3.5, INK, 0.2); }); K.line(ctx, r, [[146, 66], [154, 74], [148, 82], [158, 88]], 3, INK, 0.2); };
  R.part_du_lion = (ctx, r) => { shadow(ctx, r, 76);
    K.blob(ctx, r, 100, 138, 62, 20, '#fffdf4', 5); K.blob(ctx, r, 100, 136, 44, 12, null, 2.5);
    K.shape(ctx, r, [[56, 132], [64, 60], [150, 96], [146, 132]], YELLOW, 5); K.shape(ctx, r, [[60, 100], [62, 84], [148, 108], [148, 118]], RED, 3); K.shape(ctx, r, [[64, 60], [150, 96], [148, 84], [70, 48]], CREAM, 4.5); K.blob(ctx, r, 92, 56, 9, 9, RED, 3.5); K.line(ctx, r, [[92, 48], [98, 36]], 2.5, INK, 0.2);
    [[26, 168], [174, 168]].forEach(q => { K.blob(ctx, r, q[0], q[1], 22, 8, '#fffdf4', 4); [-6, 2, 8].forEach((d, i) => dot(ctx, r, q[0] + d, q[1] - 2 + (i % 2) * 3, 2, KRAFT)); }); };
  R.oreille_du_mur = (ctx, r) => { shadow(ctx, r, 60);
    K.shape(ctx, r, [[40, 40], [150, 32], [166, 70], [152, 100], [164, 150], [120, 166], [60, 158], [34, 120]], '#b8c7d8', 5);
    ctx.save(); ctx.globalAlpha = 0.8; [58, 86, 114, 142].forEach(x => K.line(ctx, r, [[x, 44], [x - 2, 154]], 6, BLUE, 1.5)); ctx.restore();
    K.shape(ctx, r, [[92, 46], [124, 52], [140, 80], [136, 112], [120, 138], [100, 150], [86, 140], [92, 116], [78, 96], [76, 68]], '#fffdf4', 5);
    K.line(ctx, r, [[96, 62], [116, 66], [126, 84], [122, 106], [108, 124]], 3.5, INK, 0.4); K.line(ctx, r, [[98, 84], [110, 88], [106, 104], [96, 108]], 3, INK, 0.3); K.blob(ctx, r, 100, 132, 6, 7, INK, 0);
    [[30, 150], [44, 170], [170, 120]].forEach(q => K.shape(ctx, r, [[q[0], q[1]], [q[0] + 9, q[1] + 2], [q[0] + 4, q[1] + 9]], CREAM, 2.5)); };

  // Le trophée de la Révélation (demande de Loïc du 11 décembre : « une relique très rare spéciale qu'on peut avoir que de cette manière »).
  // La queue du possédé révélé, clouée sur un écusson de bois comme un trophée de chasse. Elle frétille encore.
  R.diable_par_la_queue = (ctx, r) => { shadow(ctx, r, 66);
    const WOOD = '#9a7340';
    // l'écusson de bois et sa plaque de laiton
    K.shape(ctx, r, [[50, 52], [100, 42], [150, 52], [158, 70], [152, 124], [130, 158], [100, 176], [70, 158], [48, 124], [42, 70]], KRAFT, 5);
    K.line(ctx, r, [[58, 68], [100, 58], [142, 68]], 2.5, WOOD, 0.6); [[136, 104], [128, 126], [58, 96]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 13, q[1] + 3]], 2.5, WOOD, 0.4));
    K.shape(ctx, r, [[82, 148], [120, 148], [118, 162], [84, 162]], YELLOW, 3.5); K.line(ctx, r, [[90, 155], [112, 155]], 2, INK, 0.2);
    // la queue : épaisse au pied, elle se dresse en S et finit en pointe de flèche, hors de l'écusson
    const ctl = [[78, 126], [62, 108], [70, 84], [96, 82], [118, 88], [134, 70], [128, 46], [122, 34]], pts = [];
    for (let i = 0; i < ctl.length - 1; i++) { const a = ctl[Math.max(0, i - 1)], b = ctl[i], c = ctl[i + 1], d = ctl[Math.min(ctl.length - 1, i + 2)];
      for (let k = 0; k < 6; k++) { const t = k / 6, t2 = t * t, t3 = t2 * t;
        pts.push([0.5 * (2 * b[0] + (c[0] - a[0]) * t + (2 * a[0] - 5 * b[0] + 4 * c[0] - d[0]) * t2 + (3 * b[0] - a[0] - 3 * c[0] + d[0]) * t3),
                  0.5 * (2 * b[1] + (c[1] - a[1]) * t + (2 * a[1] - 5 * b[1] + 4 * c[1] - d[1]) * t2 + (3 * b[1] - a[1] - 3 * c[1] + d[1]) * t3)]); } }
    pts.push(ctl[ctl.length - 1]);
    const n = pts.length, cut = [0, Math.floor(n * 0.4), Math.floor(n * 0.72), n - 1], wide = [17, 14, 11];
    for (let i = 0; i < 3; i++) K.line(ctx, r, pts.slice(cut[i], cut[i + 1] + 1), wide[i] + 9, INK, 0.4);
    for (let i = 0; i < 3; i++) K.line(ctx, r, pts.slice(cut[i], cut[i + 1] + 1), wide[i], RED, 0.4);
    K.line(ctx, r, pts.slice(5, cut[2]).map(q => [q[0] + 3, q[1] + 3]), 3, DARK, 0.4);
    // la pointe de flèche
    at(ctx, 121, 30, -0.22, 1, () => K.shape(ctx, r, [[0, -26], [19, 6], [6, 1], [0, 10], [-6, 1], [-19, 6]], RED, 4.5));
    // le pied, arraché net : on voit la tranche
    at(ctx, 80, 129, 0.75, 1, () => { K.blob(ctx, r, 0, 0, 13, 8, FLESH, 4.5); K.blob(ctx, r, 0, 0, 4.5, 2.6, DARK, 0); });
    // le gros clou qui la tient à l'écusson
    K.blob(ctx, r, 65, 104, 8, 8, ASH, 4); K.line(ctx, r, [[61, 100], [69, 108]], 2.5, INK, 0.1); K.line(ctx, r, [[69, 100], [61, 108]], 2.5, INK, 0.1);
    // elle frétille encore
    [[146, 26, 1], [96, 22, -1]].forEach(q => [0, 1].forEach(i => K.line(ctx, r, [[q[0] + q[2] * i * 9, q[1] - 8 - i * 3], [q[0] + q[2] * (5 + i * 9), q[1]], [q[0] + q[2] * i * 9, q[1] + 8 + i * 3]], 3, INK, 0.3))); };


  // ---------- Les Pages du Livre (20 décembre) : neuf reliques qu'on débloque en gagnant des parties ----------
  const NIGHT_R = '#45424d', WATER_R = '#c3d4e2';
  // Page II, Les Objets trouvés
  R.de_a_coudre = (ctx, r) => { shadow(ctx, r, 54);
    K.shape(ctx, r, [[60, 170], [140, 170], [134, 92], [122, 60], [100, 50], [78, 60], [66, 92]], ASH, 5);
    K.shape(ctx, r, [[56, 152], [144, 152], [146, 172], [54, 172]], ASH, 4.5); K.line(ctx, r, [[62, 162], [138, 162]], 2.5, CREAM, 0.3);
    for (let row = 0; row < 4; row++) for (let i = 0; i < 5 - (row === 0 ? 2 : 0); i++) { const y = 72 + row * 19, x = (row === 0 ? 88 : 76) + i * 12 + (row % 2) * 6; dot(ctx, r, x, y, 2.6, INK); }
    K.line(ctx, r, [[112, 96], [124, 104], [118, 118]], 3, INK, 0.3);   // la bosse
    K.line(ctx, r, [[78, 70], [82, 60]], 3, CREAM, 0.2); };
  R.parapluie = (ctx, r) => { shadow(ctx, r, 46);
    K.shape(ctx, r, [[34, 40], [66, 58], [100, 108], [134, 58], [166, 40], [136, 52], [100, 60], [64, 52]], NIGHT_R, 5);
    [[34, 40], [66, 58], [134, 58], [166, 40]].forEach(t => K.line(ctx, r, [[100, 108], [t[0] + (t[0] - 100) * 0.12, t[1] - 10]], 3, INK, 0.3));
    K.line(ctx, r, [[100, 108], [100, 34]], 3.5, INK, 0.2);
    K.line(ctx, r, [[100, 108], [100, 160], [96, 172], [84, 176], [76, 166]], 9, INK, 0.3); K.line(ctx, r, [[100, 108], [100, 160], [96, 172], [84, 176], [76, 166]], 4.5, RED, 0.3);
    [[150, 98], [160, 116], [44, 104]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] - 4, q[1] + 12]], 2.5, WATER_R, 0.2)); };
  R.thermometre = (ctx, r) => { shadow(ctx, r, 34);
    at(ctx, 100, 100, 0.12, 1, () => {
      K.shape(ctx, r, [[-12, -76], [12, -76], [12, 50], [-12, 50]], 'rgba(241,231,207,0.85)', 5);
      K.blob(ctx, r, 0, 62, 20, 20, RED, 5); K.shape(ctx, r, [[-4, -12], [4, -12], [4, 50], [-4, 50]], RED, 0);
      for (let i = 0; i < 8; i++) K.line(ctx, r, [[12, -66 + i * 14], [i % 2 ? 22 : 28, -66 + i * 14]], 2.2, INK, 0.2);
      K.line(ctx, r, [[-22, -12], [-6, -12]], 3, RED, 0.2); });
    [[52, 70], [146, 70], [48, 130], [150, 130]].forEach(q => K.line(ctx, r, [[q[0] - 5, q[1] - 6], [q[0] + 5, q[1]], [q[0] - 5, q[1] + 6]], 2.5, INK, 0.3)); };
  // Page VI, La Consigne
  R.chateau_de_bocal = (ctx, r) => { shadow(ctx, r, 66);
    K.shape(ctx, r, [[40, 172], [160, 172], [156, 110], [44, 110]], WATER_R, 5);
    K.shape(ctx, r, [[36, 110], [36, 78], [48, 78], [48, 90], [58, 90], [58, 78], [70, 78], [70, 110]], WATER_R, 4.5);
    K.shape(ctx, r, [[112, 110], [112, 54], [124, 54], [124, 66], [136, 66], [136, 54], [148, 54], [148, 66], [160, 66], [160, 110]], WATER_R, 4.5);
    K.shape(ctx, r, [[84, 172], [84, 140], [100, 126], [116, 140], [116, 172]], NIGHT_R, 4);
    K.shape(ctx, r, [[130, 80], [142, 80], [142, 96], [130, 96]], NIGHT_R, 3); dot(ctx, r, 52, 128, 4, YELLOW); dot(ctx, r, 148, 130, 4, YELLOW);
    [[136, 40, 7], [128, 22, 5], [146, 14, 4]].forEach(q => { K.blob(ctx, r, q[0], q[1], q[2], q[2], '#f6efdc', 2.5); });
    K.line(ctx, r, [[52, 150], [60, 160]], 2.5, GREEN, 0.3); K.line(ctx, r, [[56, 172], [52, 140], [60, 124]], 4, GREEN, 0.4); };
  R.medaille = (ctx, r) => { shadow(ctx, r, 58);
    K.line(ctx, r, [[30, 46], [70, 34], [130, 34], [170, 46]], 12, INK, 0.3); K.line(ctx, r, [[30, 46], [70, 34], [130, 34], [170, 46]], 7, RED, 0.3);
    K.blob(ctx, r, 100, 58, 10, 10, null, 4); K.line(ctx, r, [[100, 40], [100, 52]], 4, INK, 0.2);
    at(ctx, 100, 118, -0.1, 1, () => { [[-44, -14], [-44, 14], [44, -14], [44, 14]].forEach(q => K.blob(ctx, r, q[0], q[1], 20, 20, YELLOW, 4.5)); K.shape(ctx, r, [[-44, -16], [44, -16], [44, 16], [-44, 16]], YELLOW, 4.5); K.shape(ctx, r, [[-46, -12], [46, -12], [46, 12], [-46, 12]], YELLOW, 0);
      [[-30, -6], [-28, 4]].forEach((q, i) => K.line(ctx, r, [[q[0], q[1]], [q[0] + 18, q[1] - 2], [q[0] + 10, q[1] + 2], [q[0] + 34, q[1]], [q[0] + 26, q[1] + 3], [q[0] + 52, q[1] - 1]], 2.5, INK, 0.5)); }); };
  R.alliance = (ctx, r) => { shadow(ctx, r, 74);
    K.shape(ctx, r, [[30, 150], [40, 110], [74, 88], [126, 86], [162, 106], [172, 150], [150, 170], [52, 170]], KRAFT, 5);
    K.shape(ctx, r, [[54, 132], [70, 108], [130, 106], [150, 132], [132, 150], [70, 150]], '#f1e7cf', 3.5);
    [[64, 98], [96, 92], [140, 100], [44, 140], [156, 150]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] + 10, q[1] + 3]], 2.5, '#8a6a3a', 0.3));
    ring(ctx, r, 100, 120, 28, 12, 7, YELLOW); K.line(ctx, r, [[80, 114], [88, 110]], 2.5, '#fffdf4', 0.1);
    [[76, 136], [118, 140], [128, 126], [92, 144], [64, 120], [140, 118]].forEach(q => dot(ctx, r, q[0], q[1], 2.2, '#fffdf4')); };
  // Page X, Le Testament
  R.couteau_a_pain = (ctx, r) => { shadow(ctx, r, 70);
    at(ctx, 100, 106, -0.62, 1, () => {
      const teeth = []; for (let i = 0; i <= 12; i++) teeth.push([-8 + i * 9, i % 2 ? 16 : 11]);
      K.shape(ctx, r, [[-12, -12], [100, -10], [112, 2], [104, 14]].concat(teeth.reverse()).concat([[-12, 12]]), ASH, 4.5);
      K.line(ctx, r, [[0, -4], [96, -4]], 2.5, CREAM, 0.2);
      K.shape(ctx, r, [[-74, -12], [-12, -14], [-12, 14], [-74, 12], [-80, 0]], KRAFT, 4.5); [-58, -34].forEach(x => dot(ctx, r, x, 0, 3.5, YELLOW));
      [[22, 7], [48, 4], [70, 8], [86, 2]].forEach(q => dot(ctx, r, q[0], q[1], 2.6, '#c9a66b')); }); };
  R.boite_a_musique = (ctx, r) => { shadow(ctx, r, 70);
    K.shape(ctx, r, [[42, 52], [150, 40], [158, 96], [50, 104]], DARK, 4.5); K.shape(ctx, r, [[54, 60], [142, 50], [148, 90], [60, 96]], '#d7c7a1', 3);   // le couvercle ouvert, son miroir
    K.shape(ctx, r, [[36, 112], [164, 112], [160, 172], [40, 172]], RED, 5); K.shape(ctx, r, [[30, 104], [170, 104], [166, 118], [34, 118]], RED, 4.5);
    K.line(ctx, r, [[60, 144], [140, 144]], 3, YELLOW, 0.3); K.blob(ctx, r, 100, 144, 6, 6, YELLOW, 2.5);
    K.shape(ctx, r, [[96, 104], [104, 104], [102, 88], [98, 88]], YELLOW, 2.5); K.blob(ctx, r, 100, 86, 6, 3, YELLOW, 2.5);   // le socle vide
    K.line(ctx, r, [[164, 138], [180, 138], [180, 122]], 4, INK, 0.2); K.blob(ctx, r, 180, 118, 5, 5, YELLOW, 2.5);
    [[64, 28, 1], [132, 20, 0.8]].forEach(q => at(ctx, q[0], q[1], 0, q[2], () => { K.blob(ctx, r, 0, 0, 6, 4.5, INK, 0); K.line(ctx, r, [[5, 0], [5, -20], [14, -16]], 2.8, INK, 0.1); })); };
  R.testament = (ctx, r) => { shadow(ctx, r, 66);
    K.shape(ctx, r, [[42, 50], [152, 40], [160, 162], [50, 170]], '#f1e7cf', 5);
    K.line(ctx, r, [[47, 110], [156, 102]], 2.5, INK, 0.3); K.line(ctx, r, [[98, 46], [104, 166]], 2, INK, 0.2);
    for (let i = 0; i < 4; i++) K.line(ctx, r, [[60, 62 + i * 10], [130 - (i % 2) * 18, 58 + i * 10]], 2, INK, 0.3);
    ctx.save(); ctx.globalAlpha = 0.35; K.blob(ctx, r, 120, 140, 26, 9, '#8d8790', 0); ctx.restore();   // la signature gommée
    K.line(ctx, r, [[96, 120], [100, 178]], 6, RED, 0.3); K.line(ctx, r, [[104, 120], [114, 176]], 6, RED, 0.3);
    K.blob(ctx, r, 100, 118, 18, 17, DARK, 4.5); K.blob(ctx, r, 100, 118, 9, 8, RED, 0); };

  window.relicNames = Object.keys(R);
  window.drawRelic = function (ctx, id, seed) { const fn = R[id]; if (!fn) return false; ctx.save(); ctx.lineJoin = 'round'; fn(ctx, K.rnd(seed || (17 + id.length * 31))); ctx.restore(); return true; };
})();
