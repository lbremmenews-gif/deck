// fioles.js : les fioles, un flacon par fiole, dans le trait du jeu. À charger après cards.js.
// window.fioleNames ; window.drawFiole(ctx, id) dessine dans un carré de 200 x 200 (fond transparent).
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, BLUE = K.BLUE, YELLOW = K.YELLOW, GREEN = K.GREEN;
  const ASH = '#8d8790', KRAFT = '#c9a66b', GLASS = 'rgba(241,231,207,0.55)', DARK = '#8f3122', WHITE = '#fffdf4', SKY = '#a9c6dc', SMOKE = '#b9b3bb';
  const at = (ctx, x, y, rot, k, fn) => { ctx.save(); ctx.translate(x, y); if (rot) ctx.rotate(rot); if (k && k !== 1) ctx.scale(k, k); fn(); ctx.restore(); };
  const dot = (ctx, r, x, y, s, col) => K.blob(ctx, r, x, y, s, s, col || INK, 0);
  const shadow = (ctx, r, w) => { ctx.save(); ctx.globalAlpha = 0.16; K.blob(ctx, r, 100, 178, w || 56, 9, INK, 0); ctx.restore(); };
  const ring = (ctx, r, x, y, rx, ry, lw, col) => { const p = K.ellipsePts(x, y, rx, ry, 18); p.push(p[0]); K.line(ctx, r, p, lw + 4, INK, 0.5); K.line(ctx, r, p, lw, col, 0.5); };
  const steam = (ctx, r, x, y, h, col) => K.line(ctx, r, [[x, y], [x - 7, y - h * 0.3], [x + 7, y - h * 0.6], [x - 3, y - h]], 4, col || SMOKE, 1.2);
  const drop = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k, () => K.shape(ctx, r, [[0, -13], [8, 0], [6, 9], [0, 12], [-6, 9], [-8, 0]], col, 3));
  const cork = (ctx, r, x, y, w, h) => K.shape(ctx, r, [[x - w / 2, y], [x + w / 2, y], [x + w / 2 - 2, y + h], [x - w / 2 + 2, y + h]], KRAFT, 4);
  const F = {};

  // L'Eau Bénite Tiède : petit flacon en forme de sainte, la couronne sert de bouchon, l'eau est un peu trouble.
  F.eau_benite = (ctx, r) => { shadow(ctx, r, 52);
    K.shape(ctx, r, [[80, 78], [120, 78], [138, 118], [146, 172], [54, 172], [62, 118]], GLASS, 5);
    K.shape(ctx, r, [[66, 124], [134, 124], [140, 166], [60, 166]], SKY, 3); [[82, 146], [104, 138], [120, 154]].forEach(q => dot(ctx, r, q[0], q[1], 3, WHITE));
    K.shape(ctx, r, [[74, 84], [100, 44], [126, 84], [118, 100], [82, 100]], BLUE, 4);
    K.blob(ctx, r, 100, 74, 15, 16, CREAM, 4); K.line(ctx, r, [[92, 74], [97, 76]], 2.5, INK, 0.2); K.line(ctx, r, [[103, 76], [108, 74]], 2.5, INK, 0.2);
    K.shape(ctx, r, [[93, 108], [100, 100], [107, 108], [104, 122], [96, 122]], CREAM, 3);
    K.shape(ctx, r, [[82, 54], [80, 30], [90, 42], [100, 26], [110, 42], [120, 30], [118, 54]], YELLOW, 4.5); };

  // Le Sirop de Cierge : un pot de cire fondue encore tiède, la mèche flotte dedans comme une paille.
  F.sirop_de_cierge = (ctx, r) => { shadow(ctx, r, 58);
    K.shape(ctx, r, [[54, 82], [146, 82], [150, 172], [50, 172]], GLASS, 5);
    K.shape(ctx, r, [[58, 104], [142, 104], [145, 167], [55, 167]], '#f3dfa2', 3);
    K.shape(ctx, r, [[48, 72], [152, 72], [150, 88], [128, 90], [124, 112], [114, 112], [112, 90], [84, 90], [80, 104], [70, 104], [68, 90], [50, 88]], WHITE, 4);
    K.line(ctx, r, [[108, 120], [118, 80], [134, 44]], 5, INK, 0.5);
    K.shape(ctx, r, [[134, 46], [126, 32], [136, 14], [146, 32]], YELLOW, 3.5); K.shape(ctx, r, [[135, 40], [131, 32], [136, 24], [141, 32]], RED, 0); };

  // Le Vinaigre des Quatre Voleurs : une burette de cantine, quatre petites têtes sur l'étiquette.
  F.vinaigre = (ctx, r) => { shadow(ctx, r, 50);
    K.blob(ctx, r, 100, 132, 42, 40, GLASS, 5);
    K.shape(ctx, r, [[62, 138], [138, 138], [130, 160], [100, 170], [70, 160]], DARK, 3);
    K.shape(ctx, r, [[90, 98], [110, 98], [108, 58], [92, 58]], GLASS, 4.5);
    K.line(ctx, r, [[108, 66], [134, 46]], 9, INK, 0.3); K.line(ctx, r, [[108, 66], [134, 46]], 4, WHITE, 0.3);
    K.blob(ctx, r, 100, 46, 11, 11, KRAFT, 4);
    K.line(ctx, r, [[92, 72], [66, 78], [62, 110], [74, 118]], 5, INK, 1);
    K.shape(ctx, r, [[72, 112], [128, 112], [128, 136], [72, 136]], CREAM, 3.5);
    [80, 93, 106, 119].forEach(x => { dot(ctx, r, x, 127, 4.5, INK); K.line(ctx, r, [[x - 6, 121], [x + 6, 121]], 2.5, INK, 0.2); }); };

  // L'Encens Liquide : un encensoir bouché au liège, la fumée sort quand même par les trous.
  F.encens_liquide = (ctx, r) => { shadow(ctx, r, 48);
    [[72, 100], [128, 100]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [(q[0] + 100) / 2, 60], [100, 22]], 3, INK, 0.6));
    ring(ctx, r, 100, 20, 8, 8, 3, YELLOW);
    steam(ctx, r, 68, 96, 46); steam(ctx, r, 134, 94, 52); steam(ctx, r, 150, 122, 34);
    K.shape(ctx, r, [[84, 160], [116, 160], [124, 174], [76, 174]], YELLOW, 4.5);
    K.blob(ctx, r, 100, 136, 44, 28, YELLOW, 5);
    K.shape(ctx, r, [[58, 126], [142, 126], [124, 92], [100, 82], [76, 92]], YELLOW, 5);
    [[84, 108], [100, 102], [116, 108], [72, 120], [128, 120]].forEach(q => dot(ctx, r, q[0], q[1], 4.5, INK));
    K.line(ctx, r, [[60, 128], [140, 128]], 3.5, INK, 0.3); [[80, 144], [100, 150], [120, 144]].forEach(q => dot(ctx, r, q[0], q[1], 3.5, RED));
    cork(ctx, r, 100, 64, 26, 22); };

  // Le Café de Sacristie : une tasse ébréchée posée sur un missel, un café si noir qu'on n'en voit pas le fond.
  F.cafe_de_sacristie = (ctx, r) => { shadow(ctx, r, 70);
    K.shape(ctx, r, [[34, 142], [166, 142], [168, 174], [32, 174]], RED, 5); K.shape(ctx, r, [[42, 150], [166, 150], [166, 166], [42, 166]], CREAM, 2.5);
    K.line(ctx, r, [[84, 138], [84, 176]], 3, YELLOW, 0.2); K.shape(ctx, r, [[100, 134], [108, 134], [108, 142], [116, 142], [116, 150]], null, 0);
    ring(ctx, r, 140, 108, 14, 16, 5, CREAM);
    K.shape(ctx, r, [[64, 82], [80, 82], [86, 92], [94, 82], [136, 82], [128, 142], [72, 142]], CREAM, 5);
    K.blob(ctx, r, 104, 88, 28, 7, INK, 0); K.line(ctx, r, [[76, 104], [80, 128]], 3, WHITE, 0.3);
    K.shape(ctx, r, [[94, 104], [106, 104], [106, 112], [114, 112], [114, 120], [106, 120], [106, 132], [94, 132], [94, 120], [86, 120], [86, 112], [94, 112]], BLUE, 0);
    steam(ctx, r, 94, 72, 44); steam(ctx, r, 116, 70, 36); };

  // La Tisane de la Taupe : un thermos à carreaux, une paire de lunettes rondes embuées posée dessus.
  F.tisane = (ctx, r) => { shadow(ctx, r, 48);
    K.shape(ctx, r, [[68, 76], [132, 76], [134, 172], [66, 172]], RED, 5);
    [96, 120, 146].forEach(y => K.line(ctx, r, [[68, y], [133, y]], 4, CREAM, 0.3)); [84, 100, 116].forEach(x => K.line(ctx, r, [[x, 78], [x, 170]], 4, CREAM, 0.3));
    [96, 120, 146].forEach(y => K.line(ctx, r, [[68, y + 5], [133, y + 5]], 1.8, INK, 0.3)); [84, 100, 116].forEach(x => K.line(ctx, r, [[x + 5, 78], [x + 5, 170]], 1.8, INK, 0.3));
    K.shape(ctx, r, [[72, 52], [128, 52], [132, 78], [68, 78]], CREAM, 5);
    K.line(ctx, r, [[132, 92], [150, 100], [150, 132], [134, 140]], 5, INK, 0.8);
    [[82, 40], [118, 40]].forEach(q => { K.blob(ctx, r, q[0], q[1], 15, 15, GLASS, 5); K.line(ctx, r, [[q[0] - 6, q[1] - 2], [q[0] + 2, q[1] - 8]], 3, WHITE, 0.2); });
    K.line(ctx, r, [[96, 38], [104, 38]], 4, INK, 0.2); };

  // L'Huile de Coude : une burette de mécanicien, un coude dessiné sur l'étiquette.
  F.huile_de_coude = (ctx, r) => { shadow(ctx, r, 54);
    K.line(ctx, r, [[98, 92], [120, 60], [154, 34]], 10, INK, 0.5); K.line(ctx, r, [[98, 92], [120, 60], [154, 34]], 5, ASH, 0.5);
    drop(ctx, r, 160, 54, 0.9, YELLOW);
    K.shape(ctx, r, [[56, 172], [144, 172], [138, 118], [112, 88], [84, 88], [62, 118]], BLUE, 5);
    K.shape(ctx, r, [[80, 76], [116, 76], [116, 90], [80, 90]], ASH, 4);
    K.line(ctx, r, [[62, 120], [40, 104], [44, 84]], 5, INK, 0.8);
    K.shape(ctx, r, [[74, 124], [126, 124], [128, 160], [72, 160]], CREAM, 3.5);
    K.line(ctx, r, [[84, 132], [104, 150], [120, 134]], 7, INK, 0.3); dot(ctx, r, 104, 151, 5, RED); };

  // La Colle à Hosties : un pot de colle blanche d'écolier, une hostie collée au bout du pinceau.
  F.colle_a_hosties = (ctx, r) => { shadow(ctx, r, 52);
    K.line(ctx, r, [[104, 92], [128, 46]], 9, INK, 0.3); K.line(ctx, r, [[104, 92], [128, 46]], 4.5, KRAFT, 0.3);
    K.blob(ctx, r, 136, 34, 21, 21, WHITE, 4.5); K.line(ctx, r, [[136, 22], [136, 46]], 3, INK, 0.2); K.line(ctx, r, [[125, 31], [147, 31]], 3, INK, 0.2);
    K.line(ctx, r, [[120, 58], [126, 72]], 5, WHITE, 0.8);
    K.shape(ctx, r, [[60, 100], [140, 100], [144, 172], [56, 172]], WHITE, 5);
    K.shape(ctx, r, [[58, 122], [142, 122], [143, 152], [57, 152]], BLUE, 3.5); K.blob(ctx, r, 100, 137, 12, 10, WHITE, 2.5);
    K.shape(ctx, r, [[66, 80], [134, 80], [138, 102], [62, 102]], RED, 5);
    K.line(ctx, r, [[62, 102], [58, 116], [64, 126]], 5, WHITE, 1); };

  // Les Larmes de Crocodile : un compte-gouttes de grosses larmes vertes, un mouchoir brodé autour du goulot.
  F.larmes_de_crocodile = (ctx, r) => { shadow(ctx, r, 50);
    K.shape(ctx, r, [[74, 112], [126, 112], [138, 172], [62, 172]], GLASS, 5);
    drop(ctx, r, 86, 150, 1.05, GREEN); drop(ctx, r, 112, 146, 1.2, GREEN); drop(ctx, r, 100, 128, 0.8, GREEN);
    K.shape(ctx, r, [[94, 60], [106, 60], [106, 112], [94, 112]], GLASS, 4);
    K.blob(ctx, r, 100, 42, 15, 20, RED, 4.5); K.shape(ctx, r, [[88, 58], [112, 58], [112, 68], [88, 68]], INK, 0);
    K.shape(ctx, r, [[64, 96], [136, 96], [154, 132], [122, 116], [100, 138], [78, 116], [46, 132]], CREAM, 4.5);
    [[64, 118], [100, 126], [136, 118]].forEach(q => dot(ctx, r, q[0], q[1], 3, RED)); K.line(ctx, r, [[76, 104], [124, 104]], 2, BLUE, 0.4);
    drop(ctx, r, 156, 86, 1.1, GREEN); };

  // Le Bouillon d'Onze Heures : une soupière fumante avec sa louche, l'horloge peinte dessus marque onze heures.
  F.bouillon = (ctx, r) => { shadow(ctx, r, 70);
    steam(ctx, r, 74, 70, 44); steam(ctx, r, 100, 62, 40);
    K.line(ctx, r, [[124, 92], [158, 38]], 9, INK, 0.3); K.line(ctx, r, [[124, 92], [158, 38]], 4.5, ASH, 0.3);
    ring(ctx, r, 38, 124, 10, 12, 4, CREAM); ring(ctx, r, 162, 124, 10, 12, 4, CREAM);
    K.shape(ctx, r, [[80, 162], [120, 162], [128, 176], [72, 176]], CREAM, 4.5);
    K.blob(ctx, r, 100, 130, 58, 36, CREAM, 5);
    K.shape(ctx, r, [[46, 104], [154, 104], [134, 84], [66, 84]], CREAM, 5); K.blob(ctx, r, 96, 78, 9, 7, RED, 4);
    K.line(ctx, r, [[46, 106], [154, 106]], 4, BLUE, 0.3);
    K.blob(ctx, r, 100, 138, 22, 22, WHITE, 4); K.line(ctx, r, [[100, 138], [100, 121]], 4, INK, 0.1); K.line(ctx, r, [[100, 138], [91, 126]], 4, RED, 0.1); dot(ctx, r, 100, 138, 3); };

  // L'Eau-de-Vie : une fiole de pharmacie, une poire dedans beaucoup trop grosse pour le goulot.
  F.eau_de_vie = (ctx, r) => { shadow(ctx, r, 56);
    K.shape(ctx, r, [[86, 46], [114, 46], [114, 74], [146, 102], [150, 172], [50, 172], [54, 102], [86, 74]], GLASS, 5);
    K.shape(ctx, r, [[100, 94], [114, 104], [116, 120], [130, 140], [124, 162], [100, 168], [76, 162], [70, 140], [84, 120], [86, 104]], YELLOW, 4.5);
    K.line(ctx, r, [[100, 94], [104, 82]], 4, INK, 0.4); K.shape(ctx, r, [[104, 86], [118, 78], [116, 90]], GREEN, 2.5); K.line(ctx, r, [[84, 136], [88, 152]], 3.5, WHITE, 0.3);
    K.line(ctx, r, [[62, 112], [64, 150]], 3.5, WHITE, 0.3);
    cork(ctx, r, 100, 28, 30, 22);
    K.shape(ctx, r, [[122, 128], [146, 128], [146, 152], [122, 152]], WHITE, 3); K.line(ctx, r, [[134, 133], [134, 147]], 4.5, RED, 0.1); K.line(ctx, r, [[127, 140], [141, 140]], 4.5, RED, 0.1); };

  // Le Fond de Calice : un calice presque vide, au fond quatre couleurs qui ne se mélangent pas.
  F.fond_de_calice = (ctx, r) => { shadow(ctx, r, 46);
    K.shape(ctx, r, [[92, 112], [108, 112], [110, 150], [134, 172], [66, 172], [90, 150]], YELLOW, 5); K.blob(ctx, r, 100, 130, 14, 8, YELLOW, 4);
    K.shape(ctx, r, [[46, 62], [154, 62], [140, 104], [100, 120], [60, 104]], YELLOW, 5);
    K.blob(ctx, r, 100, 62, 54, 26, '#3a3140', 5);
    const q = [[RED, 0], [BLUE, 1], [GREEN, 2], [CREAM, 3]];
    q.forEach(([col, i]) => { const a0 = i * Math.PI / 2 + 0.3, pts = [[100, 68]]; for (let s = 0; s <= 5; s++) { const a = a0 + s * Math.PI / 10; pts.push([100 + Math.cos(a) * 30, 68 + Math.sin(a) * 13]); } K.shape(ctx, r, pts, col, 2); });
    K.line(ctx, r, [[60, 78], [64, 96]], 3.5, WHITE, 0.3); dot(ctx, r, 100, 150, 3.5, RED); };

  // Le Bis Repetita : deux fioles identiques collées dos à dos, un seul bouchon pour les deux.
  F.bis_repetita = (ctx, r) => { shadow(ctx, r, 66);
    [-1, 1].forEach(s => at(ctx, 100, 0, 0, 1, () => { ctx.scale(s, 1);
      K.blob(ctx, r, -30, 132, 31, 36, GLASS, 5);
      K.shape(ctx, r, [[-58, 138], [-3, 138], [-8, 158], [-30, 166], [-52, 158]], s < 0 ? BLUE : BLUE, 3);
      K.shape(ctx, r, [[-40, 100], [-20, 100], [-2, 64], [-14, 60]], GLASS, 4.5);
      K.line(ctx, r, [[-50, 118], [-46, 140]], 3.5, WHITE, 0.3); }));
    K.line(ctx, r, [[100, 100], [100, 166]], 4, INK, 0.3);
    cork(ctx, r, 100, 38, 36, 28); [[92, 48], [104, 54]].forEach(q => dot(ctx, r, q[0], q[1], 2.2, INK)); };

  // La Liqueur des Pères : une bouteille verte en forme de moine ventru, quatre dés à coudre en guise de verres.
  F.liqueur_des_peres = (ctx, r) => { shadow(ctx, r, 72);
    K.blob(ctx, r, 100, 122, 46, 46, GREEN, 5);
    K.shape(ctx, r, [[76, 80], [84, 44], [100, 34], [116, 44], [124, 80]], GREEN, 5);
    K.blob(ctx, r, 100, 62, 13, 14, '#6fa27a', 3); K.line(ctx, r, [[94, 62], [98, 64]], 2.5, INK, 0.2); K.line(ctx, r, [[102, 64], [106, 62]], 2.5, INK, 0.2);
    K.line(ctx, r, [[55, 116], [100, 126], [145, 116]], 5, KRAFT, 0.6); K.line(ctx, r, [[112, 124], [116, 150]], 5, KRAFT, 0.6); dot(ctx, r, 116, 152, 5, KRAFT);
    K.line(ctx, r, [[70, 100], [66, 130]], 4, WHITE, 0.3);
    cork(ctx, r, 100, 18, 22, 20);
    [34, 62, 138, 166].forEach(x => { K.shape(ctx, r, [[x - 10, 176], [x + 10, 176], [x + 7, 152], [x - 7, 152]], ASH, 3.5); K.line(ctx, r, [[x - 8, 168], [x + 8, 168]], 2, INK, 0.2); }); };

  // Le Vin de Messe (louche) : une bouteille sans étiquette, entamée, rebouchée au mouchoir, une trace de lèvres sur le goulot.
  F.vin_de_messe = (ctx, r) => { shadow(ctx, r, 48);
    K.shape(ctx, r, [[84, 56], [116, 56], [118, 96], [138, 116], [140, 172], [60, 172], [62, 116], [82, 96]], GLASS, 5);
    K.shape(ctx, r, [[64, 132], [136, 132], [137, 168], [63, 168]], DARK, 3);
    K.shape(ctx, r, [[80, 58], [70, 34], [88, 42], [98, 20], [110, 42], [130, 30], [120, 58]], CREAM, 4.5); K.line(ctx, r, [[98, 30], [100, 50]], 2, INK, 0.3);
    K.shape(ctx, r, [[88, 78], [95, 72], [100, 76], [105, 72], [112, 78], [100, 88]], RED, 2.5);
    K.line(ctx, r, [[70, 122], [72, 160]], 3.5, WHITE, 0.3); K.line(ctx, r, [[120, 118], [118, 128]], 4, DARK, 0.6); };

  // Le Philtre du Lundi (louche) : un flacon gris, étiquette « lundi », le liquide ne bouge pas quand on le penche.
  F.philtre_du_lundi = (ctx, r) => { shadow(ctx, r, 58);
    at(ctx, 96, 172, 0.34, 1, () => {
      K.shape(ctx, r, [[-14, -132], [14, -132], [14, -104], [36, -84], [38, 0], [-38, 0], [-36, -84], [-14, -104]], '#c9c5cc', 5);
      K.shape(ctx, r, [[-34, -52], [34, -52], [35, -4], [-35, -4]], ASH, 3);
      K.shape(ctx, r, [[-28, -92], [28, -92], [28, -62], [-28, -62]], CREAM, 3.5);
      ctx.fillStyle = INK; ctx.font = 'italic 17px Georgia, serif'; ctx.textAlign = 'center'; ctx.fillText('lundi', 0, -71);
      cork(ctx, r, 0, -150, 26, 20); }); };

  // L'Eau du Bain (louche) : une bassine d'eau savonneuse, un petit canard à auréole flotte dessus.
  F.eau_du_bain = (ctx, r) => { shadow(ctx, r, 76);
    K.shape(ctx, r, [[28, 112], [172, 112], [154, 174], [46, 174]], ASH, 5);
    K.blob(ctx, r, 100, 112, 72, 15, SKY, 5); K.line(ctx, r, [[50, 132], [56, 160]], 3.5, WHITE, 0.3);
    [[52, 108, 9], [68, 102, 7], [146, 108, 10], [132, 100, 6], [84, 112, 5]].forEach(q => K.blob(ctx, r, q[0], q[1], q[2], q[2], WHITE, 2.5));
    K.shape(ctx, r, [[82, 106], [88, 86], [112, 84], [128, 94], [124, 108], [100, 114]], YELLOW, 4.5);
    K.blob(ctx, r, 118, 76, 13, 13, YELLOW, 4.5); K.shape(ctx, r, [[129, 74], [144, 78], [130, 84]], RED, 3); dot(ctx, r, 120, 73, 2.6);
    ring(ctx, r, 116, 50, 15, 5, 3, YELLOW); };

  window.fioleNames = Object.keys(F);
  window.drawFiole = function (ctx, id, seed) { const fn = F[id]; if (!fn) return false; ctx.save(); ctx.lineJoin = 'round'; fn(ctx, K.rnd(seed || (23 + id.length * 37))); ctx.restore(); return true; };
})();
