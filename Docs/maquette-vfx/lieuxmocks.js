// Maquettes complètes des écrans hors combat : le décor (lieux.js) + ce que le jeu pose dessus. window.drawLieuMock(ctx, papier, quoi).
(function () {
  const K = window.inkKit, U = window.inkUI, L = window.lieux;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW;
  const { NIGHT, NIGHT2, WOOD, BRASS, DUST, GREY, TITLE, txt, wrap, box } = L;
  const bar = (c, o) => U.topBar(c, Object.assign({ cls: 'rat', hp: 57, hpMax: 70, gold: 120, dime: 4, dimeMax: 36, room: 'coeur', step: 5, chapter: 'ÉTAGE 1  ·  L\'ÉCHELLE  ·  CAROLE HOTEL', deck: 13, mates: [{ cls: 'crapaud', hp: 68, hpMax: 80 }, { cls: 'hibou', hp: 61, hpMax: 72 }, { cls: 'serpent', hp: 66, hpMax: 66 }] }, o || {}));
  function thinBar(c, r, x, y, w, hp, max) {
    K.shape(c, r, [[x, y], [x + w, y], [x + w, y + 22], [x, y + 22]], '#45424d', 0); K.shape(c, r, [[x, y], [x + w * hp / max, y], [x + w * hp / max, y + 22], [x, y + 22]], RED, 0); K.shape(c, r, [[x, y], [x + w, y], [x + w, y + 22], [x, y + 22]], null, 4);
    txt(c, hp + '/' + max, x + w / 2, y + 12, 16, { color: CREAM });
  }
  function lecteur(c, s) { c.save(); c.globalAlpha = 0.9; c.fillStyle = '#efe4c8'; c.fillRect(370, 1012, 1180, 50); c.restore(); txt(c, s, 960, 1038, 24, { plain: 1, italic: 1, max: 1140 }); }

  const M = {};
  // ----- Le Carole Hotel : le hall -----
  M.hall = function (c, paper) {
    const r = K.rnd(1501), G = L.HALL.ground;
    c.drawImage(paper, 0, 0, 1920, 1080);
    L.hotelHall(c);
    L.hotelSign(c, 1502, 960, 96, 0.92);
    // les héros : comme au combat, à gauche. Ils ont dormi.
    [['crapaud', 52, 172, -0.02, 68, 80], ['hibou', 240, 172, 0.015, 61, 72], ['serpent', 428, 172, -0.01, 66, 66]].forEach((h, i) => { L.putCard(c, h[0], h[1], G - h[2] * 1.5625, h[2], h[3]); thinBar(c, K.rnd(1510 + i), h[1] + 16, G + 12, 140, h[4], h[5]); });
    L.putCard(c, 'rat', 630, G - 232 * 1.5625, 232, 0.01); thinBar(c, K.rnd(1515), 656, G + 12, 180, 57, 70);
    c.save(); c.font = 'bold 38px Georgia, "DejaVu Serif", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.lineWidth = 7; c.lineJoin = 'round'; c.strokeStyle = INK; c.strokeText('+21 PV', 746, G - 404); c.restore(); txt(c, '+21 PV', 746, G - 404, 38, { color: '#8fe09a' });
    // la Taupe et Salem : derrière leur comptoir
    L.putCard(c, 'taupe', 1000, 359, 290, -0.01); L.putCard(c, 'colporteur', 1400, 359, 290, 0.012);
    L.hotelDesk(c);
    L.plaque(c, 1520, 1145, 772, 360, 76, 'AMÉLIORER UNE CARTE', { size: 22, sub: 'la Taupe  ·  offert, une fois par passage', subSize: 16 });
    L.plaque(c, 1521, 1545, 772, 330, 76, 'LE BAZAR DE SALEM', { size: 22, sub: 'cartes, mentions, fioles, une nuit de plus', subSize: 16 });
    // ce qu'ils disent : deux petits cartons posés sur le comptoir
    const note = (x, y, s, rot) => { c.save(); c.translate(x, y); c.rotate(rot); K.shape(c, r, [[-104, -20], [104, -20], [104, 20], [-104, 20]], CREAM, 3.5); txt(c, s, 0, 1, 19, { plain: 1, italic: 1 }); c.restore(); };
    note(1066, 650, '« Tu as dormi. »', -0.05); note(1612, 650, '« Tout a un prix. »', 0.04);
    bar(c); K.shape(c, r, [[1780, 1012], [1908, 1012], [1908, 1046], [1780, 1046]], CREAM, 3.5); U.edgeTab(c, r, 1, 950, RED, 'suite', 'repartir');
    lecteur(c, 'Il est à terre. Tous ses yeux sont fermés. Je ne pensais pas lire ça aujourd\'hui.');
  };

  const veil = (c, a) => { c.save(); c.globalAlpha = a; c.fillStyle = NIGHT; c.fillRect(0, 0, 1920, 1080); c.restore(); };
  const badge = (c, r, cls, x, y, k) => { K.blob(c, r, x, y, 18 * k, 18 * k, U.CLASS[cls], 4); U.classSign(c, r, cls, x, y, k); };

  // ----- Le bazar de Salem (l'ancien « comptoir ») : une étagère, des étiquettes qui pendent, le chat qui regarde -----
  M.comptoir = function (c, paper) {
    const r = K.rnd(1601);
    c.drawImage(paper, 0, 0, 1920, 1080); L.hotelHall(c); veil(c, 0.74);
    // l'étagère
    box(c, r, 232, 196, 1500, 936, WOOD, 7); box(c, r, 254, 214, 1478, 918, '#26222b', 3);
    L.wallpaper(c, 1602, 256, 216, 1476, 916, { base: '#3a3440', baseA: 1, stripe: '#4a4350', motif: '#5a2a2a', step: 120 });
    [596, 884].forEach(y => { box(c, r, 240, y, 1492, y + 26, '#57403a', 5); });
    L.hotelSign(c, 1603, 866, 96, 0.72, 'LE BAZAR DE SALEM', 9);
    const shop = [[{ cls: 'rat', cost: 2, title: 'Fanfare', type: 'Parade', glyph: 'etoile', text: 'Chaque joueur reçoit 2 Babioles dans sa main.' }, 55, 1], [{ cls: 'rat', cost: 1, title: 'Babioles aiguisées', type: 'Pouvoir', glyph: 'epee', text: 'Tes Babioles font 3 dégâts de plus.' }, 55, 1], [{ cls: 'rat', cost: 1, title: 'Roulade', type: 'Parade', glyph: 'bouclier', text: '5 Armure. Pioche 2.' }, 30, 1], [{ cls: 'neutre', cost: 1, title: 'Bout de ficelle', type: 'Ruse', glyph: 'etoile', text: 'Pioche 2 cartes.' }, 140, 0]];
    shop.forEach((it, i) => { const x = 300 + i * 292; L.putFace(c, it[0], x, 596 - 344 - 2, 220, (i - 1.5) * 0.01, 30 + i); L.priceTag(c, 1610 + i, x + 122, 652, it[1], it[2]); });
    // la planche du bas : mentions, oubli, fioles, la clé de la chambre
    const lab = (x, s) => { const w = s.length * 11 + 30; box(c, K.rnd(1620 + x), x - w / 2, 884, x + w / 2, 910, BRASS, 3); txt(c, s, x, 898, 13, { spacing: 2 }); };
    [['VEILLEUSE', 45, 356], ['BROUILLONNE', 45, 520]].forEach((m, i) => { K.blob(c, r, m[2], 800, 62, 62, CREAM, 5); K.ring(c, r, m[2], 800, 54, 54, 48, 48, RED, 2); txt(c, 'mention', m[2], 782, 14, { plain: 1, color: RED }); txt(c, m[0], m[2], 806, 14, { color: RED, max: 86 }); L.priceTag(c, 1630 + i, m[2] + 8, 956, m[1], true); });
    lab(438, 'MENTIONS');
    K.shape(c, r, [[640, 760], [748, 760], [734, 880], [654, 880]], GREY, 5); K.line(c, r, [[632, 760], [756, 760]], 6, INK, 0.5); txt(c, 'OUBLIER', 694, 806, 15, {}); txt(c, 'une carte', 694, 830, 15, { plain: 1 }); L.priceTag(c, 1634, 702, 956, 40, true); lab(694, 'OUBLI');
    [[866, RED, 35], [966, GREEN, 35], [1066, BLUE, 50]].forEach((f, i) => { L.flask(c, 1640 + i, f[0], 880, 1.5, f[1]); L.priceTag(c, 1644 + i, f[0] + 8, 956, f[2], true); }); lab(966, 'FIOLES');
    // la clé : une nuit de plus
    c.save(); c.translate(1300, 742); L.key(c, K.rnd(1650), 0, 0, 1.9, BRASS, 13); c.restore(); L.priceTag(c, 1651, 1308, 956, 50, true); lab(1300, 'UNE NUIT DE PLUS');
    txt(c, '+20 % de vie', 1390, 800, 16, { plain: 1, italic: 1, color: CREAM });
    // Salem
    L.putCard(c, 'colporteur', 1560, 250, 300, 0.02);
    L.plaque(c, 1660, 1710, 760, 250, 60, 'SALEM', { size: 26, spacing: 8, sub: 'bazar, troc, oubli', subSize: 15 });
    c.save(); c.translate(1700, 208); c.rotate(-0.03); K.shape(c, r, [[-150, -30], [150, -30], [150, 30], [40, 30], [20, 52], [10, 30], [-150, 30]], CREAM, 4.5); txt(c, '« Tout a un prix. Même toi. »', 0, 1, 19, { plain: 1, italic: 1 }); c.restore();
    // l'aide, sur un carton
    L.sheet(c, 1661, 520, 986, 1400, 1058, { jit: 4, lw: 3.5 }); txt(c, 'Étiquette grise : il te manque des pièces.  Survole un article pour le lire en grand, clique pour acheter.', 960, 1022, 19, { plain: 1, max: 850 });
    bar(c, { mates: [] }); U.edgeTab(c, r, -1, 950, RED, 'retour');
  };

  // ----- La grande carte : une feuille dépliée sur la table, la boule de voyance à côté -----
  M.carte = function (c, paper) {
    const r = K.rnd(1701);
    // la table : sombre, des planches, la lueur d'une bougie
    c.fillStyle = '#231f29'; c.fillRect(0, 0, 1920, 1080);
    c.save(); c.globalAlpha = 0.5; for (let y = 120; y < 1080; y += 150) K.line(c, r, [[0, y], [960, y + 6], [1920, y - 4]], 2.5, '#0f0d13', 3); for (let i = 0; i < 26; i++) { const x = r() * 1920, y = 70 + r() * 1000; K.line(c, r, [[x, y], [x + 60 + r() * 120, y + (r() - 0.5) * 6]], 1.4, '#3a3542', 1.5); } c.restore();
    L.glow(c, 930, 560, 900, 0.16); L.glow(c, 1650, 860, 420, 0.22, '140,120,230');
    // la feuille de la carte
    const X0 = 52, Y0 = 158, S = 108, N = 7, X1 = X0 + N * S + 44, Y1 = Y0 + N * S + 84;
    c.save(); c.globalAlpha = 0.45; K.shape(c, r, [[X0 - 8, Y0 - 44], [X1 + 22, Y0 - 36], [X1 + 16, Y1 + 20], [X0 - 2, Y1 + 14]], '#0c0a10', 0); c.restore();
    const edge = [[X0 - 22, Y0 - 58], [X0 + 300, Y0 - 62], [X0 + 620, Y0 - 56], [X1, Y0 - 60], [X1 + 4, Y0 + 300], [X1 - 2, Y0 + 640], [X1 + 2, Y1], [X0 + 560, Y1 + 4], [X0 + 240, Y1 - 2], [X0 - 20, Y1 + 2], [X0 - 24, Y0 + 520], [X0 - 18, Y0 + 220]];
    c.save(); K.wobblyPath(c, edge, K.rnd(1702), 5, true); c.clip(); c.drawImage(paper, 0, 0, 1920, 1080); c.fillStyle = 'rgba(120,170,175,0.20)'; c.fillRect(0, 0, 1920, 1080); c.restore();
    K.shape(c, K.rnd(1702), edge, null, 5);
    // les plis de la feuille
    c.save(); c.globalAlpha = 0.28; K.line(c, r, [[X0 + N * S / 2 + 10, Y0 - 56], [X0 + N * S / 2 + 6, Y1]], 3, INK, 2); K.line(c, r, [[X0 - 20, Y0 + N * S / 2], [X1, Y0 + N * S / 2 + 4]], 3, INK, 2); c.restore();
    // le nom de l'étage, la rose des vents
    txt(c, 'La Mer de Verre', X0 + 6, Y0 - 24, 40, { align: 'left', font: TITLE });
    txt(c, 'étage 2 sur 3  ·  pas 3  ·  la Nuit tombe au pas 8', X0 + 330, Y0 - 20, 17, { align: 'left', plain: 1, italic: 1, max: 380 });
    c.save(); c.translate(X1 - 46, Y0 - 22); K.rays(c, r, 0, 0, 7, 26, 15, 8, RED, CREAM, 2); K.blob(c, r, 0, 0, 5, 5, INK, 0); txt(c, 'N', 0, -34, 13, {}); c.restore();
    // les cases : connues (dessinées), devinées par le Chef (pâles), inconnues (hachures de brume)
    const known = { '3,3': 'depart', '3,2': 'epee', '2,2': 'inconnu', '2,1': 'coffre' }, seen = { '1,1': 'epee', '2,0': 'porte', '3,1': 'crane', '1,2': 'autel' }, hotels = { '3,0': 1, '0,1': 1, '5,4': 1 }, here = '2,1';
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
      const x = X0 + i * S, y = Y0 + j * S, k = i + ',' + j, cx = x + S / 2, cy = y + S / 2, rr = K.rnd(1710 + i * 9 + j);
      const kind = known[k] || seen[k] || (hotels[k] ? 'hotel' : null);
      if (!kind) { c.save(); c.globalAlpha = 0.24; K.hatch(c, rr, x + 14, y + 22, x + S - 20, y + 30, 7, 26, 0.9); K.hatch(c, rr, x + 12, y + 62, x + S - 24, y + 70, 7, 26, 0.9); c.restore(); c.save(); c.setLineDash([5, 8]); c.globalAlpha = 0.35; box(c, rr, x + 5, y + 5, x + S - 5, y + S - 5, null, 1.6); c.restore(); continue; }
      box(c, rr, x + 6, y + 6, x + S - 6, y + S - 6, k === here ? '#f7efdc' : known[k] ? '#efe6cc' : hotels[k] ? '#f3d9c9' : 'rgba(239,230,204,0.55)', known[k] || hotels[k] ? 3.5 : 2);
      c.save(); if (seen[k]) c.globalAlpha = 0.75;
      if (kind === 'hotel') { box(c, rr, cx - 26, cy - 26, cx + 26, cy + 8, NIGHT2, 3); txt(c, 'HOTEL', cx, cy - 9, 12, { color: YELLOW, spacing: 1 }); U.glyph(c, 'coeur', cx, cy + 28, 0.3, 5); }
      else if (kind === 'porte') { L.door(c, 1720, cx - 18, cy - 34, 36, 56, '', { k: 0.6 }); txt(c, 'PORTE', cx, cy + 38, 13, { color: RED, spacing: 1 }); }
      else if (kind === 'coffre') { const oy = -20; box(c, rr, cx - 20, cy + oy - 6, cx + 20, cy + oy + 16, BRASS, 3); K.shape(c, rr, [[cx - 22, cy + oy - 6], [cx - 15, cy + oy - 20], [cx + 15, cy + oy - 20], [cx + 22, cy + oy - 6]], RED, 3); K.blob(c, rr, cx, cy + oy + 5, 4, 5, INK, 0); }
      else if (kind === 'autel') { box(c, rr, cx - 26, cy - 4, cx + 26, cy + 6, CREAM, 3); box(c, rr, cx - 18, cy + 6, cx + 18, cy + 26, RED, 3); K.line(c, rr, [[cx, cy - 30], [cx, cy - 4]], 3, INK, 0.3); K.line(c, rr, [[cx - 9, cy - 20], [cx + 9, cy - 20]], 3, INK, 0.3); }
      else if (kind === 'depart') { K.line(c, rr, [[cx, cy + 20], [cx, cy - 18]], 4, DUST, 0.4); K.shape(c, rr, [[cx - 14, cy - 8], [cx, cy - 26], [cx + 14, cy - 8]], DUST, 2.5); txt(c, 'départ', cx, cy + 36, 13, { plain: 1, italic: 1 }); }
      else U.glyph(c, kind, cx, cy - 2, 0.5, 7 + i);
      c.restore();
    }
    // le chemin parcouru, et un trait de feutre d'un joueur qui propose la suite
    const ctr = (i, j) => [X0 + i * S + S / 2, Y0 + j * S + S / 2];
    c.save(); c.setLineDash([3, 12]); K.line(c, r, [ctr(3, 3), ctr(3, 2), ctr(2, 2), ctr(2, 1)].map((q, i) => [q[0] + (i % 2 ? 30 : -30), q[1] + 40]), 4, INK, 1); c.restore();
    U.crayon(c, 1730, [[ctr(2, 1)[0] + 40, ctr(2, 1)[1] - 52], [ctr(2, 0)[0] + 46, ctr(2, 0)[1] + 20], [ctr(2, 0)[0] + 40, ctr(2, 0)[1] - 30]], U.traceColor('serpent'), 8);
    U.crayon(c, 1731, [[ctr(1, 0)[0] - 30, ctr(1, 0)[1]], [ctr(1, 0)[0] + 28, ctr(1, 0)[1] + 10]], U.traceColor('crapaud'), 9); txt(c, '?', ctr(1, 0)[0] + 4, ctr(1, 0)[1] - 26, 34, { color: U.traceColor('crapaud') });
    // les pions de la table, sur la case où l'on est
    { const [hx, hy] = ctr(2, 1); K.shape(c, r, [[hx - 51, hy - 51], [hx + 51, hy - 51], [hx + 51, hy + 51], [hx - 51, hy + 51]], null, 6); c.save(); c.strokeStyle = RED; c.lineWidth = 4; c.strokeRect(hx - 51, hy - 51, 102, 102); c.restore();
      [['rat', -30, 28], ['crapaud', -10, 34], ['hibou', 12, 30], ['serpent', 32, 34]].forEach(q => badge(c, r, q[0], hx + q[1], hy + q[2], 0.8)); }
    // les étages : trois onglets qui dépassent au bas de la feuille
    [['I', 'L\'Échelle', 'passé', 0], ['II', 'La Mer de Verre', 'ici', 1], ['III', '?', 'Melchisédech', 0]].forEach((t, i) => { const x = X0 + 10 + i * 262, y = Y1 - 72; box(c, r, x, y, x + 246, y + 60, t[3] ? YELLOW : '#e2d6b6', t[3] ? 4.5 : 3); txt(c, t[0], x + 32, y + 31, 24, {}); txt(c, t[1], x + 66, y + 22, 18, { align: 'left', max: 168 }); txt(c, t[2], x + 66, y + 43, 14, { align: 'left', plain: 1, italic: 1 }); });
    // des punaises aux coins
    [[X0 + 2, Y0 - 48]].forEach(q => { K.blob(c, r, q[0] + 3, q[1] + 5, 9, 5, 'rgba(21,19,26,0.4)', 0); K.blob(c, r, q[0], q[1], 9, 9, RED, 3); });
    // le feutre, posé à côté
    c.save(); c.translate(928, 250); c.rotate(0.5); K.shape(c, r, [[-9, -70], [9, -70], [9, 30], [0, 54], [-9, 30]], YELLOW, 4); K.shape(c, r, [[-9, -70], [9, -70], [9, -50], [-9, -50]], CREAM, 3); K.shape(c, r, [[-4, 42], [4, 42], [0, 54]], INK, 0); c.restore(); txt(c, 'feutre', 930, 330, 15, { plain: 1, italic: 1, color: DUST });
    // à droite : le bulletin du Chef
    L.sheet(c, 1740, 1000, 106, 1872, 640, { tape: 1, jit: 10 });
    txt(c, 'Qui sera Chef ?', 1436, 162, 50, { font: TITLE });
    K.line(c, r, [[1150, 198], [1436, 201], [1720, 197]], 2, INK, 1);
    wrap(c, 'Le Chef lit seul la boule de voyance : elle dit à combien de pas se trouve la Porte de l\'étage. Lui seul voit les cases autour. On ne vote pas pour soi, ni pour le Chef sortant. Le vote est secret.', 1436, 262, 19, 780, 26, { italic: 1 });
    [['rat', 'Le Rat', 'Chef sortant', 0], ['crapaud', 'Le Crapaud', '', 1], ['hibou', 'Toi', '', 0], ['serpent', 'Le Serpent', '', 1]].forEach((q, i) => { const x = 1112 + i * 216;
      c.save(); if (!q[3]) c.globalAlpha = 0.45; badge(c, r, q[0], x, 384, 2.3); c.restore(); if (i === 0) { c.save(); c.translate(x + 30, 346); K.shape(c, r, [[-16, 8], [-18, -10], [-8, -2], [0, -14], [8, -2], [18, -10], [16, 8]], YELLOW, 3); c.restore(); }
      txt(c, q[1], x, 450, 21, {}); if (q[3]) L.ticket(c, 1750 + i, x, 506, 170, 58, 'VOTER', { fill: YELLOW, size: 22 }); else txt(c, q[2] || 'toi', x, 506, 18, { plain: 1, italic: 1, color: '#7a7264' }); });
    L.ticket(c, 1756, 1436, 588, 240, 50, 'VOTE BLANC', { size: 19 });
    // ce qui a été dit : des billets épinglés
    txt(c, 'CE QUI A ÉTÉ DIT SUR LA PORTE', 1012, 690, 17, { align: 'left', color: DUST, spacing: 3 });
    [['Pas 1  ·  le Rat', '« La Porte est à 4 pas. »', -0.02], ['Pas 2  ·  le Rat', '« À 3 pas. »', 0.015]].forEach((n, i) => { c.save(); c.translate(1150 + i * 300, 772); c.rotate(n[2]); L.sheet(c, 1760 + i, -134, -50, 134, 50, { pin: i ? BLUE : RED, jit: 4, lw: 3 }); txt(c, n[0], 0, -8, 15, { plain: 1, color: '#7a7264' }); txt(c, n[1], 0, 20, 20, { plain: 1, italic: 1 }); c.restore(); });
    // la boule de voyance
    L.crystal(c, 1770, 1700, 1000, 1.25, '?'); txt(c, 'la boule attend son Chef', 1700, 1034, 17, { plain: 1, italic: 1, color: DUST });
    // la bougie
    { const x = 1060, y = 990; L.glow(c, x, y - 120, 260, 0.4); box(c, r, x - 16, y - 96, x + 16, y, CREAM, 4); K.shape(c, r, [[x, y - 150], [x + 12, y - 118], [x, y - 102], [x - 12, y - 118]], YELLOW, 3); K.blob(c, r, x, y + 2, 40, 9, BRASS, 4); }
    L.vignette(c, 0.55, 960, 560, 620, 1300);
    bar(c, { cls: 'hibou', hp: 22, hpMax: 92, gold: 190, room: 'epee', step: 3, chapter: 'ÉTAGE 2  ·  LA MER DE VERRE', mates: [] });
    lecteur(c, 'Le sol est une vitre. Ne regardez pas en bas. Vous y êtes déjà passés, et c\'était médiocre.');
  };

  // ----- Le tribunal : dans la salle du petit-déjeuner du Carole. Les fiches sont posées sur la nappe. -----
  M.tribunal = function (c, paper) {
    const r = K.rnd(1801), J = 640;
    c.drawImage(paper, 0, 0, 1920, 1080);
    L.wallpaper(c, 1802, 0, 60, 1920, J - 86, {});
    box(c, r, -10, J - 92, 1930, J - 76, BRASS, 3.5); box(c, r, -10, J - 76, 1930, J, WOOD, 4);
    for (let x = 30; x < 1920; x += 150) box(c, r, x, J - 64, x + 120, J - 12, null, 2);
    L.carpet(c, 1803, { vpx: 960, vpy: 300, yNear: 1080, yFar: J, x0: 0, x1: 1920, a: 92, b: 0.074 });
    K.line(c, r, [[-10, J], [960, J + 2], [1930, J]], 6, INK, 1.5);
    L.sconce(c, 1804, 470, 250, 1.1); L.sconce(c, 1805, 1590, 250, 1.1);
    // la plaque de la salle, et la feuille que la Taupe a scotchée dessus
    L.plaque(c, 1806, 960, 108, 560, 52, 'SALLE DU PETIT-DÉJEUNER', { size: 19, spacing: 4 });
    c.save(); c.translate(960, 232); c.rotate(-0.012); L.sheet(c, 1807, -400, -100, 400, 124, { tape: 1, jit: 6 }); txt(c, 'Le Tribunal', 0, -48, 58, { font: TITLE, color: RED });
    wrap(c, 'Qui Melchisédech habite-t-il ? Pose ta fiche devant un nom, ou glisse-la blanche sous la porte. Le vote est secret.', 0, 26, 20, 700, 27, { italic: 1 });
    txt(c, 'fiches posées : 1 sur 4', -60, 90, 17, { plain: 1, color: '#5d554a' }); [0, 1, 2, 3].forEach(i => L.hanger(c, 1810 + i, 80 + i * 36, 72, 22, 34, i === 0 ? YELLOW : GREY)); c.restore();
    // la porte, à droite : dessous, la fiche blanche
    L.door(c, 1820, 1650, 300, 190, 420, '0', { tag: 1 });
    c.save(); const gd = c.createLinearGradient(0, 716, 0, 760); gd.addColorStop(0, 'rgba(240,190,80,0.7)'); gd.addColorStop(1, 'rgba(240,190,80,0)'); c.fillStyle = gd; c.fillRect(1640, 720, 210, 40); c.restore();
    c.save(); c.translate(1745, 746); c.rotate(0.03); L.sheet(c, 1821, -86, -30, 86, 30, { jit: 4, lw: 3.5 }); txt(c, 'FICHE BLANCHE', 0, -6, 14, { spacing: 1 }); txt(c, 'tu n\'accuses personne', 0, 14, 13, { plain: 1, italic: 1 }); c.restore();
    // la Taupe, debout au bout de la table
    L.putCard(c, 'taupe', 96, 326, 300, -0.012);
    c.save(); c.translate(246, 836); c.rotate(-0.02); L.sheet(c, 1822, -150, -30, 150, 30, { jit: 4, lw: 3.5 }); txt(c, '« Je compte au toucher. »', 0, 1, 18, { plain: 1, italic: 1 }); c.restore();
    // les quatre héros, attablés
    const H = [['rat', 'Le Rat', 'Combat n° 4 : le possédé n\'est pas celui qui a porté le moins de dégâts.', RED], ['crapaud', 'Le Crapaud', 'Combat n° 4 : le possédé n\'est pas celui qui a donné le plus d\'armure et de soins.', GREEN], ['hibou', 'toi', 'Combat n° 4 : le possédé est l\'un des deux qui ont laissé le moins d\'énergie sur la table.', YELLOW], ['serpent', 'Le Serpent', 'Combat n° 3 : le possédé n\'est pas celui qui a joué le plus de cartes.', BLUE]];
    H.forEach((h, i) => L.putCard(c, h[0], 512 + i * 270, 372, 196, (i - 1.5) * 0.008));
    // la table : un plateau, une nappe à carreaux
    const T0 = 470, T1 = 1600, TY = 648;
    box(c, r, T0 + 10, TY + 30, T1 + 12, 990, INK, 0);
    c.save(); c.beginPath(); c.rect(T0, TY + 26, T1 - T0, 950 - TY - 26); c.clip(); c.fillStyle = '#efe6cc'; c.fillRect(T0, TY, T1 - T0, 300);
    for (let x = T0, i = 0; x < T1; x += 54, i++) for (let y = TY + 26, j = 0; y < 950; y += 54, j++) if ((i + j) % 2) { c.globalAlpha = 0.5; box(c, r, x, y, x + 54, y + 54, RED, 0); c.globalAlpha = 1; }
    c.restore();
    box(c, r, T0, TY + 26, T1, 950, null, 5);
    { const pts = [[T0, 950]]; for (let x = T0; x < T1; x += 54) { pts.push([x + 27, 978]); pts.push([Math.min(T1, x + 54), 950]); } K.shape(c, r, pts, '#efe6cc', 4); }
    box(c, r, T0 - 16, TY, T1 + 16, TY + 28, '#f7efdc', 5);
    H.forEach((h, i) => { const cx = 610 + i * 270;
      // la tasse et le chevalet du nom
      K.blob(c, r, cx + 62, TY + 4, 26, 7, CREAM, 3); box(c, r, cx + 48, TY - 22, cx + 76, TY + 2, CREAM, 3); K.line(c, r, [[cx + 76, TY - 16], [cx + 86, TY - 12], [cx + 76, TY - 5]], 3, INK, 0.3);
      K.shape(c, r, [[cx - 96, TY + 8], [cx - 88, TY - 28], [cx + 30, TY - 28], [cx + 38, TY + 8]], h[3] === YELLOW ? YELLOW : CREAM, 3.5); txt(c, h[1], cx - 29, TY - 9, 19, { italic: h[1] === 'toi' ? 1 : 0, plain: h[1] === 'toi' ? 1 : 0, max: 104 });
      // sa fiche de petit-déjeuner : la piste qu'il a déposée
      c.save(); c.translate(cx, 812); c.rotate((i - 1.5) * 0.012); L.sheet(c, 1830 + i, -118, -86, 118, 86, { pin: h[3], jit: 5, lw: 3.5 }); txt(c, 'La Piste', -96, -44, 26, { align: 'left', font: TITLE }); wrap(c, h[2], -96, -14, 16, 196, 21, { align: 'left', top: 1 }); c.restore(); });
    // ma fiche à poser : je la tiens
    c.save(); c.translate(1745, 900); c.rotate(-0.06); L.hanger(c, 1840, 0, -64, 96, 150, YELLOW); txt(c, 'MA', 0, 16, 17, {}); txt(c, 'FICHE', 0, 38, 17, {}); c.restore();
    L.vignette(c, 0.5, 960, 560, 600, 1300);
    bar(c, { cls: 'hibou', hp: 32, hpMax: 72, gold: 30, dime: 21, room: 'oeil', step: 5, chapter: 'ÉTAGE 3  ·  CAROLE HOTEL  ·  LE TRIBUNAL', mates: [] });
    lecteur(c, 'De la mesure dont vous mesurez. C\'est écrit en haut. Vous ne lisez jamais ce qui est écrit en haut.');
  };

  // ----- Le menu (Échap) : un carton « Ne pas déranger » pendu à la poignée. Le volume se règle en yeux ouverts. -----
  M.menu = function (c, paper) {
    const r = K.rnd(1901);
    M.hall(c, paper); veil(c, 0.72);
    const cx = 960, y0 = 96, w = 640, h = 900;
    // la poignée de porte
    K.blob(c, r, cx, y0 + 96, 40, 40, BRASS, 6); K.blob(c, r, cx - 10, y0 + 86, 12, 9, '#f3d98a', 0);
    // le carton
    const x0 = cx - w / 2, x1 = cx + w / 2;
    c.save(); c.globalAlpha = 0.5; K.shape(c, r, [[x0 + 14, y0 + 116], [x0 + 114, y0 + 16], [x1 - 86, y0 + 16], [x1 + 14, y0 + 116], [x1 + 14, y0 + h + 16], [x0 + 14, y0 + h + 16]], INK, 0); c.restore();
    c.save(); K.wobblyPath(c, [[x0, y0 + 100], [x0 + 100, y0], [x1 - 100, y0], [x1, y0 + 100], [x1, y0 + h], [x0, y0 + h]], K.rnd(1902), 3, true); K.wobblyPath(c, K.ellipsePts(cx, y0 + 96, 58, 58, 24), K.rnd(1903), 2, true, true); c.fillStyle = '#f2e9d2'; c.fill('evenodd'); c.lineWidth = 6; c.strokeStyle = INK; c.lineJoin = 'round'; c.stroke(); c.restore();
    K.shape(c, r, [[x0 + 16, y0 + 108], [x0 + 106, y0 + 16], [x1 - 106, y0 + 16], [x1 - 16, y0 + 108], [x1 - 16, y0 + h - 16], [x0 + 16, y0 + h - 16]], null, 2);
    K.blob(c, r, cx, y0 + 96, 40, 40, BRASS, 6); K.blob(c, r, cx - 10, y0 + 86, 12, 9, '#f3d98a', 0);
    txt(c, 'Ne pas déranger', cx, y0 + 210, 62, { font: TITLE, color: RED });
    txt(c, 'le jeu continue derrière la porte', cx, y0 + 262, 19, { plain: 1, italic: 1, color: '#5d554a' });
    K.line(c, r, [[x0 + 70, y0 + 290], [cx, y0 + 293], [x1 - 70, y0 + 289]], 2, INK, 1);
    // le son : dix yeux par ligne, ouverts ou fermés
    [['MUSIQUE', 6], ['VOIX', 10], ['BRUITAGES', 8]].forEach((row, j) => { const y = y0 + 346 + j * 70;
      txt(c, row[0], x0 + 66, y, 20, { align: 'left', spacing: 2 });
      L.ticket(c, 1910 + j, x0 + 250, y, 44, 40, '−', { size: 26, rule: 0, spacing: 0 }); L.ticket(c, 1914 + j, x1 - 66, y, 44, 40, '+', { size: 26, rule: 0, spacing: 0 });
      for (let i = 0; i < 10; i++) K.almond(c, K.rnd(1920 + j * 10 + i), x0 + 296 + i * 26.5, y, 10.5, 7, RED, 0, 0, i < row[1] ? 1 : 0.1); });
    // la voix off
    txt(c, 'LE LECTEUR', x0 + 66, y0 + 566, 20, { align: 'left', spacing: 2 });
    [['JAMAIS', 0], ['PARFOIS', 0], ['SOUVENT', 1]].forEach((v, i) => L.ticket(c, 1950 + i, x0 + 306 + i * 122, y0 + 566, 112, 42, v[0], { size: 15, fill: v[1] ? YELLOW : CREAM, spacing: 1 }));
    K.line(c, r, [[x0 + 70, y0 + 620], [cx, y0 + 622], [x1 - 70, y0 + 619]], 2, INK, 1);
    // les sorties : des plaques de laiton
    L.ticket(c, 1960, cx, y0 + 680, 420, 62, 'REPRENDRE', { fill: YELLOW, size: 24, spacing: 5 });
    L.ticket(c, 1961, cx - 110, y0 + 762, 200, 50, 'COLLECTION', { size: 16 }); L.ticket(c, 1962, cx + 110, y0 + 762, 200, 50, 'COMMENT JOUER', { size: 16 });
    L.ticket(c, 1963, cx, y0 + 838, 420, 52, 'QUITTER LA PARTIE', { fill: NIGHT2, color: CREAM, size: 18, spacing: 4 });
  };
  M.table_fond = function (c, paper) { L.tableCarte(c, paper); };
  M.salle_fond = function (c, paper) { c.drawImage(paper, 0, 0, 1920, 1080); L.salleTribunal(c); };
  M.bazar_fond = function (c, paper) { c.drawImage(paper, 0, 0, 1920, 1080); L.bazar(c); };
  window.drawLieuMock = function (c, paper, what) { (M[what] || M.hall)(c, paper); };
  window.lieuxMocks = M;
})();
