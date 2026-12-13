// La Suite présidentielle du Carole Hotel : Napoléon, le cochon qui vend la place de Chef de l'étage (demande de Loïc du 13 déc. 2026 au soir :
// « ajoutons dans le Carole Hotel la possibilité, en payant cher aussi, comme pour le Diable, de pouvoir devenir le chef ; étonne-moi pour le
// choix de ce personnage, je veux que tu sois créatif et fun »). Règles : Prototype/Rules/Flow/ArcanaGame.Suite.cs ; notice : Docs/CHEF.md.
//   node rendu.js image suite_napoleon 1.2        → out/suite_napoleon_1.20.jpg (la chambre, Napoléon dans sa baignoire, la couronne tendue)
// Le décor : un papier peint vert impérial semé d'abeilles d'or qui s'écaille, ses portraits officiels (tous de lui), l'affiche « VOTEZ POUR
// VOUS », une urne pleine de bulletins tous pareils, un lustre à qui il manque des bougies, des toiles d'araignée. Lui : un cochon rose en
// peignoir rouge à revers d'or, le N brodé sur le cœur, le pin's en pyramide avec un œil au revers, le cigare au groin, dans une baignoire à
// pattes de lion pleine de bulletins et de pièces ; d'une patte il tend la couronne sur son coussin (étiquette : 250), de l'autre il souffle
// dans un mirliton. Un canard de bain couronné flotte sur les bulletins.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col;
  const INK = C.INK, RED = C.RED, YELLOW = C.YELLOW, CREAM = C.CREAM, GREEN = C.GREEN, BLUE = C.BLUE;
  const { begin, shape, blob, line, limb, dot, at, hatch, rgba, disc } = CN;
  const S = Math.sin, Co = Math.cos;
  const WALL = '#2f5446', WALL2 = '#376150', PLASTER = '#d9ccad', WOOD = '#3a2b2c', WOOD2 = '#5a3f33', GOLD = '#e0ac35', GOLD2 = '#b9852a';
  const PINK = '#eda3a6', PINK2 = '#d9868d', SNOUT = '#e18e96', ROBE = '#a12d2f', ROBE2 = '#7d2023', ENAMEL = '#f1ece0', BALLOT = '#f4ecd6';
  const FLOOR = 868, RIM = 700;

  function title(c, txt, x, y, size, col, rot, font) {
    c.save(); c.translate(x, y); if (rot) c.rotate(rot);
    c.font = 'bold ' + size + 'px ' + (font || '"MelTitre", "DejaVu Serif", serif'); c.textAlign = 'center'; c.textBaseline = 'middle';
    c.lineWidth = Math.max(2, size * 0.08); c.strokeStyle = INK; c.lineJoin = 'round'; c.strokeText(txt, 0, 0); c.fillStyle = col; c.fillText(txt, 0, 0); c.restore();
  }

  // ---------------------------------------------------------------- la chambre
  function room(c, t) {
    // le papier peint vert impérial et ses rayures
    c.fillStyle = WALL; c.fillRect(0, 0, 1920, FLOOR);
    for (let x = 30; x < 1920; x += 96) { begin(7000 + x); line([[x, -10], [x + 3, 640]], 30, WALL2, 1.1); }
    // les abeilles d'or (l'emblème de l'Empire), en quinconce
    for (let r = 0; r < 6; r++) for (let x = 78 + (r % 2) * 48; x < 1920; x += 96) { const y = 60 + r * 100; bee(x, y, 0.9, 7100 + r * 40 + x); }
    // le plâtre qui se montre là où le papier s'est décollé, et ses fissures
    peel(1530, 392, 0.8, 7300); peel(260, 610, 0.8, 7320); peel(1820, 300, 0.9, 7340);
    begin(7360); line([[1478, 30], [1492, 74], [1484, 120], [1508, 166], [1500, 210]], 2.4, INK, 0.6);
    begin(7361); line([[1492, 74], [1530, 98], [1542, 140]], 2, INK, 0.6);
    // une tache d'humidité sous le plafond
    { const g = c.createRadialGradient(560, -30, 20, 560, -30, 260); g.addColorStop(0, 'rgba(60,48,30,0.45)'); g.addColorStop(1, 'rgba(60,48,30,0)'); c.fillStyle = g; c.fillRect(260, 0, 600, 260); }
    // la cimaise, le soubassement de bois
    begin(7400); shape([[0, 640], [1920, 636], [1920, FLOOR], [0, FLOOR]], WOOD, 5);
    begin(7401); line([[0, 648], [1920, 644]], 6, '#8a6a4e', 0.6);
    for (let x = 24; x < 1920; x += 176) { begin(7402 + x); shape([[x + 16, 672], [x + 156, 670], [x + 156, 846], [x + 16, 848]], null, 2.6, true, '#241a1e'); }
    // le carrelage en damier de la salle de bains
    begin(7500); shape([[0, FLOOR], [1920, FLOOR - 4], [1920, 1080], [0, 1080]], CREAM, 5);
    for (let r = 0; r < 4; r++) {
      const y0 = FLOOR + r * 54, y1 = y0 + 54, k0 = 1 + r * 0.18, k1 = k0 + 0.18;
      for (let i = -12; i < 12; i++) {
        if ((i + r) % 2) continue;
        const x0 = 960 + i * 90 * k0, x1 = 960 + (i + 1) * 90 * k0, x2 = 960 + (i + 1) * 90 * k1, x3 = 960 + i * 90 * k1;
        begin(7510 + r * 30 + i); shape([[x0, y0], [x1, y0], [x2, y1], [x3, y1]], '#2a2530', 0);
      }
    }
    begin(7600); hatch(60, 1050, 1860, 1058, 40, 18, 0.4, 1.6);
    // des bulletins et des pièces par terre
    [[300, 960, 0.4], [420, 1020, -0.3], [1480, 990, 0.2], [1620, 940, -0.5], [640, 1040, 0.8], [1250, 1050, -0.1]].forEach((b, i) => at(b[0], b[1], b[2], 1, () => ballot(0, 0, 1, 7700 + i)));
    [[360, 1000], [1550, 1030], [700, 950], [1340, 985]].forEach((p, i) => coin(p[0], p[1], 1, 7750 + i));
  }
  // une abeille d'or, vue de dessus
  function bee(x, y, k, sd) {
    at(x, y, 0, k, () => {
      begin(sd); blob(-9, -3, 9, 6, '#f3e3a8', 1.6); blob(9, -3, 9, 6, '#f3e3a8', 1.6);
      begin(sd + 1); blob(0, 4, 6, 11, GOLD, 2); line([[-5, 2], [5, 2]], 1.6, INK, 0.3); line([[-5, 8], [5, 8]], 1.6, INK, 0.3);
      begin(sd + 2); blob(0, -8, 4.5, 4, GOLD2, 1.6);
    });
  }
  // un lambeau de papier peint décollé : le plâtre derrière, le lambeau qui pend
  function peel(x, y, k, sd) {
    at(x, y, 0, k, () => {
      begin(sd); shape([[0, 0], [70, -10], [120, 20], [110, 90], [60, 120], [10, 80]], PLASTER, 3);
      begin(sd + 1); line([[30, 30], [50, 56], [44, 90]], 1.8, '#9c8f74', 0.5);
      begin(sd + 2); shape([[70, -10], [120, 20], [134, 84], [104, 70]], WALL2, 3);
    });
  }
  function ballot(x, y, k, sd, face) {
    at(x, y, 0, k, () => {
      begin(sd); shape([[-26, -17], [26, -17], [26, 17], [-26, 17]], BALLOT, 2.4);
      // le même bulletin partout : le groin de Napoléon dans un rond, et une croix
      begin(sd + 1); blob(-11, 0, 9, 9, null, 1.6); blob(-11, 1, 4, 3, PINK2, 1.2);
      line([[6, -8], [18, 8]], 2.4, RED, 0.3); line([[18, -8], [6, 8]], 2.4, RED, 0.3);
    });
  }
  function coin(x, y, k, sd) { at(x, y, 0, k, () => { begin(sd); blob(0, 0, 14, 10, GOLD, 2.4); begin(sd + 1); blob(0, 0, 7, 5, null, 1.4); }); }

  // ---------------------------------------------------------------- les murs : portraits, affiche, lustre, toiles d'araignée
  function walls(c, t) {
    // le grand portrait officiel : Napoléon en bicorne, la patte dans le gilet
    begin(8000); shape([[96, 80], [492, 74], [500, 584], [90, 590]], GOLD, 5);
    begin(8001); shape([[124, 106], [466, 102], [472, 556], [118, 560]], '#3b2f45', 3);
    // le cadre ouvragé : des perles dans les coins
    [[106, 90], [482, 86], [488, 574], [102, 578]].forEach((p, i) => { begin(8002 + i); blob(p[0], p[1], 14, 14, GOLD2, 3); });
    at(296, 352, 0, 0.92, () => portraitPig(t));
    // sa plaque
    begin(8020); shape([[150, 598], [442, 596], [444, 642], [148, 644]], GOLD, 3);
    title(c, 'PRÉSIDENT À VIE', 296, 620, 21, INK, 0, '"DejaVu Serif", serif');
    // un petit portrait ovale, de travers : encore lui, de profil
    at(620, 210, -0.12, 1, () => {
      begin(8030); blob(0, 0, 92, 116, GOLD, 5); begin(8031); blob(0, 0, 74, 98, '#5b6f8a', 3);
      begin(8032); blob(4, 10, 46, 40, PINK, 3); begin(8033); blob(40, 18, 18, 15, SNOUT, 2.6); dot(46, 14, 2.5); dot(46, 23, 2.5);
      begin(8034); shape([[-24, -22], [-8, -50], [6, -20]], PINK2, 2.6); dot(14, -2, 4.5);
      begin(8035); shape([[-46, 40], [46, 40], [60, 98], [-60, 98]], BLUE, 3); begin(8036); line([[-10, 46], [0, 96]], 4, GOLD, 0.4);
    });
    // l'affiche « VOTEZ POUR VOUS », punaisée, un coin déchiré
    begin(8040); shape([[748, 96], [1030, 104], [1022, 470], [762, 474], [744, 300]], '#f0e2bf', 4);
    begin(8041); shape([[1030, 104], [1022, 170], [972, 102]], WALL, 0);
    begin(8042); line([[972, 102], [1022, 170]], 3, INK, 0.5);
    [[762, 110], [1010, 118], [770, 458], [1008, 458]].forEach((p, i) => { begin(8043 + i); dot(p[0], p[1], 6, RED); });
    title(c, 'VOTEZ', 888, 172, 72, RED, -0.03);
    title(c, 'POUR', 888, 254, 72, RED, -0.03);
    title(c, 'VOUS', 888, 336, 72, RED, -0.03);
    // en bas de l'affiche, son sourire, et un doigt qui vous désigne
    at(888, 418, 0, 1, () => { begin(8050); blob(0, 0, 46, 32, PINK, 3); begin(8051); blob(0, 8, 18, 12, SNOUT, 2.4); dot(-6, 7, 2.2); dot(6, 7, 2.2); dot(-18, -8, 3.5); dot(18, -8, 3.5); });
    // le lustre : il lui manque deux bougies, une pampille pend de travers
    lustre(c, t, 1180, 0);
    // les toiles d'araignée dans les coins
    web(0, 0, 1, 8100); web(1920, 0, -1, 8120);
    // la plaque de la porte, à droite : « SUITE PRÉSIDENTIELLE »
    begin(8140); shape([[1560, 96], [1880, 92], [1884, 172], [1556, 176]], GOLD, 4);
    begin(8141); shape([[1574, 108], [1866, 105], [1869, 160], [1571, 163]], null, 2, true, GOLD2);
    title(c, 'SUITE', 1720, 118, 30, INK, -0.01, '"DejaVu Serif", serif');
    title(c, 'PRÉSIDENTIELLE', 1720, 150, 24, INK, -0.01, '"DejaVu Serif", serif');
  }
  // Napoléon en peinture : bicorne noir et cocarde, habit bleu, la patte dans le gilet
  function portraitPig(t) {
    begin(8200); shape([[-150, 210], [-120, 70], [-40, 30], [40, 30], [120, 70], [150, 210]], BLUE, 4);
    begin(8201); shape([[-30, 40], [30, 40], [20, 200], [-20, 200]], CREAM, 3);
    begin(8202); shape([[-110, 80], [-70, 60], [-60, 200], [-110, 205]], GOLD, 0);
    // la patte glissée dans le gilet
    begin(8203); shape([[-16, 120], [40, 112], [44, 140], [-10, 150]], PINK, 3);
    begin(8204); line([[-16, 128], [24, 124]], 2.2, INK, 0.3);
    // la tête
    begin(8210); blob(0, -40, 96, 84, PINK, 4.5);
    begin(8211); shape([[-74, -96], [-96, -150], [-40, -112]], PINK2, 3.5); begin(8212); shape([[74, -96], [96, -150], [40, -112]], PINK2, 3.5);
    begin(8213); blob(0, -10, 40, 28, SNOUT, 3.5); dot(-12, -12, 5); dot(12, -12, 5);
    begin(8214); dot(-36, -54, 7); dot(36, -54, 7); line([[-52, -76], [-22, -68]], 3, INK, 0.3); line([[52, -76], [22, -68]], 3, INK, 0.3);
    begin(8215); line([[-26, 24], [0, 34], [26, 24]], 3, INK, 0.4);
    // le bicorne et sa cocarde
    begin(8220); shape([[-150, -108], [-60, -168], [0, -180], [60, -168], [150, -108], [60, -126], [0, -122], [-60, -126]], INK, 3, true, INK);
    begin(8221); disc(0, -150, 16, BLUE, 2); begin(8222); disc(0, -150, 9, CREAM, 0); begin(8223); disc(0, -150, 4, RED, 0);
  }
  function lustre(c, t, x, y) {
    begin(8300); line([[x, y], [x, y + 70]], 4, INK, 0.3);
    begin(8301); shape([[x - 130, y + 120], [x + 130, y + 120], [x + 90, y + 150], [x - 90, y + 150]], GOLD, 3.5);
    begin(8302); blob(x, y + 82, 22, 16, GOLD2, 3);
    [-120, -60, 0, 60, 120].forEach((d, i) => {
      begin(8310 + i); line([[x, y + 86], [x + d * 0.5, y + 100], [x + d, y + 116]], 3.5, GOLD, 0.3);
      if (i === 1 || i === 4) return;   // deux bougies manquent
      begin(8320 + i); shape([[x + d - 7, y + 116], [x + d + 7, y + 116], [x + d + 6, y + 80], [x + d - 6, y + 80]], CREAM, 2.4);
      const fl = 3 * S(t * 7 + i);
      begin(8330 + i); shape([[x + d, y + 54 + fl * 0.4], [x + d + 7, y + 72], [x + d, y + 80], [x + d - 7, y + 72]], YELLOW, 1.8);
      const g = c.createRadialGradient(x + d, y + 70, 4, x + d, y + 70, 70); g.addColorStop(0, 'rgba(246,231,168,0.35)'); g.addColorStop(1, 'rgba(246,231,168,0)'); c.fillStyle = g; c.fillRect(x + d - 70, y, 140, 140);
    });
    // les pampilles, dont une qui pend de travers
    [-100, -50, 0, 50, 100].forEach((d, i) => { const sw = i === 3 ? 0.5 : 0.05 * S(t * 1.3 + i); at(x + d, y + 150, sw, 1, () => { begin(8340 + i); line([[0, 0], [0, 26]], 1.6, INK, 0.2); shape([[0, 26], [7, 38], [0, 52], [-7, 38]], '#d6e4ea', 1.8); }); });
  }
  function web(x, y, m, sd) {
    const X = v => x + m * v;
    for (let k = 0; k < 6; k++) { const a = k / 5 * Math.PI / 2; begin(sd + k); line([[X(0), y], [X(Co(a) * 190), y + S(a) * 190]], 1.3, rgba(CREAM, 0.7), 0.3); }
    for (let r = 40; r <= 180; r += 35) { const pts = []; for (let k = 0; k <= 5; k++) { const a = k / 5 * Math.PI / 2, rr = r * (k % 2 ? 0.92 : 1); pts.push([X(Co(a) * rr), y + S(a) * rr]); } begin(sd + 10 + r); line(pts, 1.1, rgba(CREAM, 0.6), 0.3); }
  }

  // ---------------------------------------------------------------- la commode et l'urne
  function urn(c, t) {
    // la commode
    begin(8400); shape([[1470, 700], [1760, 696], [1764, 860], [1466, 864]], WOOD2, 5);
    begin(8401); shape([[1450, 688], [1782, 684], [1784, 704], [1448, 708]], WOOD, 4);
    [740, 800].forEach((y, i) => { begin(8402 + i); shape([[1490, y - 22], [1740, y - 24], [1740, y + 22], [1490, y + 24]], null, 2.6, true, '#241a1e'); begin(8404 + i); blob(1615, y, 9, 7, GOLD, 2.4); });
    [1480, 1750].forEach((x, i) => { begin(8406 + i); shape([[x - 10, 862], [x + 10, 862], [x + 6, 892], [x - 6, 892]], WOOD, 3); });
    // l'urne de verre, pleine de bulletins tous pareils
    begin(8410); shape([[1500, 560], [1730, 556], [1724, 690], [1506, 692]], 'rgba(198,222,226,0.45)', 0);
    c.save(); CN.wpath([[1500, 560], [1730, 556], [1724, 690], [1506, 692]], true, 0); c.clip();
    for (let r = 0; r < 4; r++) for (let i = 0; i < 6; i++) { const x = 1518 + i * 38 + (r % 2) * 16, y = 676 - r * 26 - (i % 2) * 6; at(x, y, 0.25 * S(i * 1.7 + r), 0.62, () => ballot(0, 0, 1, 8420 + r * 10 + i)); }
    c.restore();
    begin(8460); shape([[1500, 560], [1730, 556], [1724, 690], [1506, 692]], null, 4);
    begin(8461); line([[1520, 576], [1528, 672]], 5, rgba('#ffffff', 0.55), 0.3);
    // le couvercle et sa fente
    begin(8462); shape([[1490, 540], [1740, 536], [1742, 562], [1488, 566]], GOLD, 3.5);
    begin(8463); shape([[1580, 546], [1650, 545], [1650, 553], [1580, 554]], INK, 0);
    // un bulletin à moitié dans la fente
    at(1615, 528, -0.08, 0.7, () => ballot(0, 0, 1, 8470));
  }

  // ---------------------------------------------------------------- la baignoire et Napoléon
  function tubBack(c, t) {
    // le dos de la baignoire (derrière lui)
    begin(8500); shape([[730, RIM], [770, 612], [1350, 612], [1392, RIM]], '#d9d2c2', 4.5);
  }
  function tubFront(c, t) {
    // le tas de bulletins et de pièces qui déborde
    for (let i = 0; i < 16; i++) { const x = 772 + i * 38, y = RIM - 18 - 10 * S(i * 1.9); at(x, y, 0.5 * S(i * 2.3), 0.85, () => ballot(0, 0, 1, 8510 + i)); }
    for (let i = 0; i < 9; i++) coin(800 + i * 66 + 14 * S(i), RIM - 6 - 8 * Co(i * 1.3), 0.9, 8540 + i);
    // le canard de bain couronné
    at(820, RIM - 40, -0.1, 1, () => {
      begin(8560); blob(0, 10, 34, 22, YELLOW, 3.5); begin(8561); blob(22, -14, 18, 17, YELLOW, 3.5);
      begin(8562); shape([[36, -14], [56, -10], [38, -4]], '#e07a2f', 2.4); dot(26, -20, 3);
      CN.crown(22, -34, 0.45, 0.1);
    });
    // la cuve, ses pattes de lion d'or
    begin(8570); shape([[720, RIM], [1400, RIM], [1380, 790], [1320, 860], [800, 860], [742, 790]], ENAMEL, 5.5);
    begin(8571); line([[722, RIM + 6], [1398, RIM + 6]], 6, '#cfc6b3', 0.4);
    begin(8572); line([[760, 780], [800, 842], [1320, 842], [1362, 780]], 3, '#cfc6b3', 0.5);
    [[820, 860, -1], [1300, 860, 1]].forEach((p, i) => at(p[0], p[1], 0, 1, () => {
      begin(8580 + i); shape([[-26, -12], [26, -12], [30, 22], [16, 40], [-16, 40], [-30, 22]], GOLD, 4);
      begin(8582 + i); [-14, 0, 14].forEach(d => line([[d, 26], [d, 40]], 2.4, INK, 0.3));
    }));
    // la robinetterie d'or, à gauche
    begin(8590); limb([[748, RIM - 2], [748, 640], [700, 640], [700, 660]], 12, GOLD);
    begin(8591); blob(748, 630, 14, 10, GOLD2, 3);
  }
  function napoleon(c, t, o) {
    const bob = 2 * S(t * 1.6), puff = (t * 0.6) % 1;
    at(0, bob, 0, 1, () => {
      // le peignoir rouge, ses revers d'or
      begin(8600); shape([[904, RIM], [920, 600], [970, 560], [1150, 560], [1200, 600], [1218, RIM]], ROBE, 5);
      begin(8601); shape([[1000, 562], [1060, 664], [1120, 562], [1094, 560], [1060, 620], [1026, 560]], GOLD, 3);
      begin(8602); shape([[1040, 600], [1080, 600], [1060, 640]], PINK, 0);
      begin(8603); line([[952, 640], [970, 690]], 3, ROBE2, 0.5); line([[1168, 640], [1150, 690]], 3, ROBE2, 0.5);
      // le N brodé sur le cœur, dans ses lauriers
      at(1132, 640, 0, 1, () => {
        begin(8610); line([[-20, 6], [-24, -6], [-18, -18]], 3, GOLD, 0.4); line([[20, 6], [24, -6], [18, -18]], 3, GOLD, 0.4);
        G.ctx.save(); G.ctx.font = 'bold 30px "DejaVu Serif", serif'; G.ctx.textAlign = 'center'; G.ctx.textBaseline = 'middle'; G.ctx.fillStyle = GOLD; G.ctx.fillText('N', 0, -4); G.ctx.restore();
      });
      // le pin's : une pyramide d'or, un œil dedans
      at(996, 604, -0.2, 1, () => { begin(8620); shape([[-15, 12], [15, 12], [0, -14]], GOLD, 2.6); begin(8621); blob(0, 3, 6, 3.6, CREAM, 1.4); dot(0, 3, 1.8); });
      // le bras gauche sur le rebord, le mirliton
      begin(8630); limb([[930, 610], [880, 660], [850, RIM - 6]], 34, ROBE);
      begin(8631); blob(844, RIM - 4, 20, 16, PINK, 3.5); begin(8632); line([[836, RIM + 6], [838, RIM + 14]], 2.4, INK, 0.3);
      // le cou, la tête
      begin(8640); blob(1060, 548, 70, 32, PINK2, 0);
      begin(8641); blob(1060, 468, 116, 100, PINK, 5);
      // les oreilles qui tombent
      begin(8642); shape([[972, 404], [930, 340], [916, 404], [950, 432]], PINK2, 4);
      begin(8643); shape([[1148, 404], [1190, 340], [1204, 404], [1170, 432]], PINK2, 4);
      // les joues, le groin
      begin(8644); blob(992, 500, 22, 14, '#f2b6b8', 0); blob(1128, 500, 22, 14, '#f2b6b8', 0);
      begin(8645); blob(1060, 498, 46, 32, SNOUT, 4); begin(8646); blob(1046, 496, 7, 10, INK, 0); blob(1074, 496, 7, 10, INK, 0);
      // les yeux mi-clos, contents d'eux ; les sourcils levés
      const bl = CN.M ? CN.M.blink(t, 'cat') : 0;
      [[1012, 438, 0.12], [1108, 438, -0.12]].forEach((e, i) => at(e[0], e[1], e[2], 1, () => {
        begin(8650 + i);
        if (bl > 0.5) { line([[-14, 0], [0, 3], [14, 0]], 3.5, INK, 0.3); return; }
        shape([[-15, 2], [-6, -7], [8, -7], [15, 2], [6, 6], [-6, 6]], CREAM, 3); shape([[-15, 0], [15, 0], [15, -8], [-15, -8]], PINK2, 0); line([[-15, 0], [15, 0]], 3.2, INK, 0.3); dot(0, 2.5, 3.6);
        begin(8652 + i); line([[-20, -24], [0, -30], [18, -24]], 3.6, INK, 0.3);
      }));
      // le sourire en coin, le cigare, sa braise et sa fumée
      begin(8660); line([[1020, 540], [1050, 550], [1090, 544], [1104, 534]], 3.4, INK, 0.4);
      at(1100, 540, 0.32, 1, () => {
        begin(8661); shape([[0, -7], [92, -9], [96, 0], [92, 9], [0, 7]], '#6b4433', 3);
        begin(8662); shape([[16, -8], [28, -8], [28, 8], [16, 8]], RED, 0); line([[16, -8], [16, 8]], 1.6, INK, 0.3); line([[28, -8], [28, 8]], 1.6, INK, 0.3);
        begin(8663); blob(96, 0, 6, 8, '#f08a3a', 0);
      });
      for (let k = 0; k < 4; k++) { const q = (puff + k / 4) % 1; at(1196 + 30 * q + 14 * S(q * 6 + k), 560 - 170 * q, 0, 1, () => { G.ctx.save(); G.ctx.globalAlpha = 0.7 * (1 - q); begin(8670 + k); blob(0, 0, 10 + 22 * q, 8 + 16 * q, '#e9e2d2', 2); G.ctx.restore(); }); }
      // le bras droit qui tend la couronne sur son coussin
      begin(8680); limb([[1190, 606], [1250, 612], [1300, 600]], 34, ROBE);
      begin(8681); blob(1308, 598, 20, 16, PINK, 3.5);
      at(1360, 584, -0.06, 1, () => {
        begin(8690); shape([[-74, -10], [-40, -22], [40, -26], [76, -16], [84, 10], [70, 26], [-60, 32], [-80, 16]], RED, 4.5);
        begin(8691); line([[-56, 4], [-10, -2], [60, -4]], 2.6, '#8f2a1e', 0.3); line([[-40, 18], [50, 14]], 2.2, '#8f2a1e', 0.3);
        [[-36, 6], [0, 2], [36, 0]].forEach((p, i) => { begin(8696 + i); dot(p[0], p[1] + 6, 3.4, GOLD); });
        // les glands d'or aux coins
        [[-80, 16], [84, 10]].forEach((p, i) => { begin(8692 + i); line([[p[0], p[1]], [p[0] + (i ? 6 : -6), p[1] + 26]], 3, GOLD, 0.3); blob(p[0] + (i ? 7 : -7), p[1] + 32, 7, 10, GOLD, 2.4); });
        // la couronne, en carton doré, un peu de travers
        at(4, -50, 0.08, 1, () => {
          begin(8700); shape([[-48, 30], [-56, -24], [-30, 4], [-16, -38], [0, 0], [16, -38], [30, 4], [56, -24], [48, 30]], YELLOW, 4.5);
          begin(8701); line([[-46, 18], [46, 18]], 2.4, GOLD2, 0.4);
          [[-30, 18, RED], [0, 18, BLUE], [30, 18, GREEN]].forEach((j, i) => { begin(8702 + i); blob(j[0], j[1] - 2, 6, 5, j[2], 2); });
          [[-56, -24], [-16, -38], [16, -38], [56, -24]].forEach((p, i) => { begin(8706 + i); dot(p[0], p[1] - 3, 5, YELLOW); });
          // l'étiquette du prix, pendue à une pointe
          begin(8710); line([[56, -22], [76, 4]], 1.8, INK, 0.3);
          at(86, 22, 0.25, 1, () => { begin(8711); shape([[-24, -16], [20, -16], [30, 0], [20, 16], [-24, 16]], CREAM, 2.6); dot(22, 0, 3, INK);
            G.ctx.save(); G.ctx.font = 'bold 20px "DejaVu Serif", serif'; G.ctx.textAlign = 'center'; G.ctx.textBaseline = 'middle'; G.ctx.fillStyle = INK; G.ctx.fillText('250', -3, 1); G.ctx.restore(); });
        });
        // l'éclat de la couronne
        const sp = 0.5 + 0.5 * S(t * 3.1); CN.spark(44, -92, 9 + 5 * sp, CREAM, t);
      });
    });
  }
  // le mirliton de la fanfare : rayé rouge et jaune, tombé par terre devant la baignoire
  function mirliton() {
    at(640, 948, -0.35, 1.3, () => {
      begin(8720); shape([[0, -6], [-70, -12], [-74, 12], [0, 6]], RED, 3);
      [-18, -36, -54].forEach((d, i) => { begin(8721 + i); line([[d, -8 - i], [d, 8 + i]], 5, YELLOW, 0.3); });
      begin(8725); blob(-80, 0, 8, 14, YELLOW, 2.6);
    });
  }

  // sa devise, dans une bulle
  function motto(c, t) {
    CN.K.bubble(1450, 290, 560, 124, 1190, 468, { k: 1, seed: 8800 }, () => {
      c.save(); c.font = 'bold 30px "DejaVu Serif", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = INK;
      c.fillText('Tous les animaux sont égaux.', 1450, 268); c.fillStyle = RED; c.fillText('Certains sont Chefs.', 1450, 312); c.restore();
    });
  }

  function scene(c, t, o) {
    G.ctx = c; CN.paper(c, CREAM);
    room(c, t); walls(c, t); urn(c, t);
    tubBack(c, t); napoleon(c, t, o); tubFront(c, t); mirliton();
    if (!o.noText) motto(c, t);
    CN.finish(c, { vignette: 0.32 });
  }

  window.FILMS = window.FILMS || {};
  window.FILMS.suite_napoleon = { dur: 6, fps: 24, draw(c, t, opt) { scene(c, t, opt || {}); } };

  // ---------------------------------------------------------------- les images de l'écran (Unity : UI/CombatScreen.Suite.cs)
  //   node rendu.js pieces suite <Resources/Decors> <Resources/Ui>   → suite_chambre (décor plein écran, sans bulle), suite_porte, suite_lueur,
  //                                                                    suite_tapis (le hall), et leurs .meta (un .meta déjà là est gardé)
  //   node rendu.js pieces suite                                     → out/pieces_suite/ et un aperçu des pièces du hall
  // Le hall (hall_carole) : tout au bout du couloir « CHAMBRES 101 À 144 », le mur du fond (x 480 à 548, y 343 à 480) reçoit une double porte
  // dorée qui s'écaille, une petite couronne au linteau, de la lumière dessous ; un tapis rouge mangé aux mites remonte le couloir jusqu'à elle.
  // Chaque pièce du hall est découpée à sa place d'écran (coin haut gauche, taille : HALLS) ; l'écran la repose au même endroit.
  const HALLS = { suite_lueur: [424, 330, 180, 200], suite_porte: [478, 368, 72, 116], suite_tapis: [440, 474, 150, 132] };
  function hallGlow() {
    const c = G.ctx, g = c.createRadialGradient(514, 438, 6, 514, 438, 92);
    g.addColorStop(0, 'rgba(255,214,120,0.62)'); g.addColorStop(0.45, 'rgba(240,180,80,0.26)'); g.addColorStop(1, 'rgba(240,180,80,0)');
    c.fillStyle = g; c.fillRect(424, 330, 180, 200);
  }
  function hallDoor() {
    // le chambranle doré, les deux battants, leurs panneaux, la dorure qui s'écaille (le bois sombre dessous), les poignées
    begin(9500); shape([[486, 392], [542, 392], [542, 480], [486, 480]], GOLD2, 2.6);
    begin(9501); shape([[490, 397], [513, 397], [513, 479], [490, 479]], GOLD, 2);
    begin(9502); shape([[515, 397], [538, 397], [538, 479], [515, 479]], GOLD, 2);
    [[493, 402, 510, 432], [518, 402, 535, 432], [493, 440, 510, 474], [518, 440, 535, 474]].forEach((b, i) => { begin(9503 + i); shape([[b[0], b[1]], [b[2], b[1]], [b[2], b[3]], [b[0], b[3]]], null, 1.3, true, GOLD2); });
    [[497, 418, 3.2, 2.4], [532, 455, 3.6, 2.6], [506, 463, 2.4, 2], [524, 409, 2.6, 2]].forEach((b, i) => { begin(9510 + i); blob(b[0], b[1], b[2], b[3], WOOD2, 0.8); });
    begin(9515); dot(510, 446, 2.2, ENAMEL); begin(9516); dot(518, 446, 2.2, ENAMEL);
    // la lumière qui passe sous les battants
    begin(9517); line([[491, 479], [537, 479]], 2.4, '#fff1c2', 0.9);
    // la petite couronne au linteau
    at(514, 384, 0, 1, () => { begin(9520); shape([[-11, 6], [-11, -3], [-6, 1], [0, -7], [6, 1], [11, -3], [11, 6]], GOLD, 1.8); begin(9521); dot(0, 2, 1.8, RED); });
  }
  function hallCarpet() {
    // le tapis rouge : du seuil de la Suite (y 480) vers le hall, en perspective, bordé d'or, troué par les mites
    begin(9530); shape([[501, 480], [527, 480], [568, 604], [460, 604]], ROBE, 2.2);
    begin(9531); line([[504, 482], [468, 602]], 1.6, GOLD, 0.8); begin(9532); line([[524, 482], [560, 602]], 1.6, GOLD, 0.8);
    [[512, 512, 2.4, 1.6], [497, 548, 3.2, 2], [530, 570, 3.6, 2.2], [508, 590, 2.6, 1.6]].forEach((b, i) => { begin(9533 + i); blob(b[0], b[1], b[2], b[3], '#2a2530', 0.6); });
  }
  function png(w, h, fn) { const cv = CN.canvas(w, h), x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); const o = G.ctx; G.ctx = x; G.u = 1; G.lwk = 1; G.t = 0; G.boil = 0; try { fn(x); } finally { G.ctx = o; } return cv.toDataURL('image/png'); }
  const crop = (box, fn) => png(box[2], box[3], x => { x.translate(-box[0], -box[1]); fn(); });
  function pieces() {
    const r = {};
    r['suite_lueur'] = crop(HALLS.suite_lueur, hallGlow);
    r['suite_porte'] = crop(HALLS.suite_porte, hallDoor);
    r['suite_tapis'] = crop(HALLS.suite_tapis, hallCarpet);
    r['D:suite_chambre'] = png(1920, 1080, x => scene(x, 0, { noText: true }));
    return r;
  }
  function hallSheet() { return png(1920, 1080, () => { hallGlow(); hallCarpet(); hallDoor(); }); }
  window.PIECES = window.PIECES || {};
  window.PIECES.suite = { pieces, hallSheet, HALLS };
})();
