// La Suite présidentielle du Carole Hotel : Napoléon, le cochon qui vend la place de Chef de l'étage (demande de Loïc du 13 déc. 2026 au soir :
// « ajoutons dans le Carole Hotel la possibilité, en payant cher aussi, comme pour le Diable, de pouvoir devenir le chef ; étonne-moi pour le
// choix de ce personnage »). Règles : Prototype/Rules/Flow/ArcanaGame.Suite.cs ; notice : Docs/CHEF.md.
// Le 13 déc. à 22 h 49, Loïc trouve la première version (une grande scène peinte) « pas à la hauteur niveau graphisme » : tout est refait dans la
// DA du jeu, comme le Diable de la chambre 145. Napoléon est une carte de tarot animée (arcane IV, l'Empereur : Docs/maquette-vfx/cards.js,
// planche flip_napoleon) debout dans sa chambre ; la chambre est un décor vide, bâti comme celui du Diable (pacte_pieces.js) ; le prix est une
// affiche « À VENDRE » sur un chevalet, à la place du contrat.
//   node rendu.js pieces suite <Resources/Decors> <Resources/Ui>   → suite_chambre (décor plein écran), suite_a_vendre, suite_vendu, suite_lustre,
//                                                                    et les pièces du hall (suite_porte, suite_lueur, suite_tapis) ; leurs .meta
//   node rendu.js pieces suite                                     → out/pieces_suite/ (sans rien écrire dans le jeu)
//   node rendu.js image suite_apercu 0                             → out/suite_apercu_0.00.jpg : la chambre et ses pièces à leur place
// La chambre (repères de CombatScreen.Devil.cs, que l'écran de la Suite reprend) : le pied du mur à y 862 ; la carte de Napoléon debout à
// x 470 à 830, son pied à y 935 ; la réplique sur un carton au-dessus (x 310 à 990, y 230 à 342) ; le chevalet à droite (AV) ; le carton
// d'explication (x 970 à 1630, y 763 à 881) et le bouton (y 910 à 994) devant ses pieds ; la languette du retour en bas à gauche.
// Le décor : le papier peint bleu impérial semé d'abeilles d'or (le même que le fond de la carte), le lambrequin de velours et sa frange,
// la porte dorée entrouverte sur le couloir, le grand portrait officiel (lui, la patte dans le gilet, « PRÉSIDENT À VIE »), l'urne pleine de
// bulletins tous pareils, un rideau, du papier qui se décolle, une toile d'araignée : c'est toujours le Carole Hotel.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col;
  const INK = C.INK, RED = C.RED, YELLOW = C.YELLOW, CREAM = C.CREAM, GREEN = C.GREEN, BLUE = C.BLUE;
  const { begin, shape, blob, line, limb, dot, at, hatch, rgba } = CN;
  const S = Math.sin;
  const WALL = '#2b4f8f', WALL2 = '#244579', WOOD = '#3a2b2c', WOOD2 = '#5a3f33', GOLD = '#e0ac35', GOLD2 = '#b9852a', BRASS = '#d9a531';
  const ROBE = '#a12d2f', ENAMEL = '#f1ece0', PARCH = '#f3ead2', PIG = '#e7a493', PIG2 = '#c97a6c', SNOUT = '#f2bdae', PLASTER = '#d9ccad';
  const F = 862;                                   // le pied du mur
  const AV = [1050, 200, 500, 680];                // le chevalet « À VENDRE » (x, y, largeur, hauteur) : l'écran le pose là
  const PRICE = [1362, 550];                       // le milieu du prix, que l'écran écrit à droite de la pile de pièces (comme chez le Diable)
  const LUSTRE = [1190, -4, 300, 320];             // le lustre : pivot en haut au milieu (x + 150, y), il se balance doucement

  function text(c, txt, x, y, size, col, font, stroke) {
    c.save(); c.font = 'bold ' + size + 'px ' + (font || '"DejaVu Serif", serif'); c.textAlign = 'center'; c.textBaseline = 'middle';
    if (stroke) { c.lineWidth = stroke; c.strokeStyle = INK; c.lineJoin = 'round'; c.strokeText(txt, x, y); }
    c.fillStyle = col; c.fillText(txt, x, y); c.restore();
  }

  // ---------------------------------------------------------------- la chambre
  // une abeille d'or, vue de dessus : deux ailes crème, le corps rayé
  function bee(x, y, k, sd) {
    at(x, y, 0, k, () => {
      begin(sd); blob(-9, -8, 8, 5, CREAM, 2); blob(9, -8, 8, 5, CREAM, 2);
      begin(sd + 1); blob(0, 0, 7.5, 11, GOLD, 2.4); line([[-6, 1], [6, 1]], 2, INK, 0.2); line([[-5, 6], [5, 6]], 2, INK, 0.2);
      begin(sd + 2); blob(0, -12, 5, 5, GOLD, 2.2);
    });
  }
  // le plâtre qui se montre là où le papier s'est décollé : un lambeau qui retombe
  function peel(x, y, k, sd) {
    at(x, y, 0, k, () => {
      begin(sd); shape([[-34, -26], [10, -32], [38, -12], [30, 22], [-8, 30], [-36, 10]], PLASTER, 3);
      begin(sd + 1); shape([[10, -32], [38, -12], [52, 26], [24, 8]], '#3d63a6', 3);
      begin(sd + 2); line([[-20, -6], [4, 4], [16, -2]], 1.6, INK, 0.5);
    });
  }
  function room(o) {
    o = o || {};
    const c = G.ctx;
    // le papier peint : rayures impériales et abeilles d'or en quinconce
    c.fillStyle = WALL; c.fillRect(0, 0, 1920, F);
    for (let x = 24; x < 1920; x += 64) { begin(7000 + x); line([[x, -10], [x + 3, F - 150]], 22, WALL2, 1.1); }
    for (let j = 0; j < 6; j++) for (let x = 72 + (j % 2) * 64; x < 1920; x += 128) bee(x, 128 + j * 94, 1, 7100 + j * 40 + x);
    // la lumière chaude du lustre sur le mur
    { const g = c.createRadialGradient(1340, 170, 20, 1340, 170, 520); g.addColorStop(0, 'rgba(255,214,140,0.30)'); g.addColorStop(1, 'rgba(255,214,140,0)'); c.fillStyle = g; c.fillRect(780, 0, 1040, 700); }
    // le papier qui se décolle, une fissure, une toile d'araignée dans le coin
    peel(352, 590, 0.9, 7300); peel(1536, 676, 0.8, 7320);
    begin(7360); line([[1486, 60], [1498, 110], [1490, 152], [1512, 196], [1504, 236]], 2.6, INK, 0.6);
    begin(7361); line([[1498, 110], [1534, 132], [1544, 170]], 2.2, INK, 0.6);
    for (let i = 0; i < 6; i++) { const a = 0.08 + i * 0.27; begin(7370 + i); line([[0, 64], [Math.cos(a) * 150, 64 + Math.sin(a) * 150]], 1.8, CREAM, 0.4); }
    for (let k = 1; k <= 4; k++) { const pts = []; for (let i = 0; i < 6; i++) { const a = 0.08 + i * 0.27; pts.push([Math.cos(a) * 34 * k, 64 + Math.sin(a) * 34 * k]); } begin(7380 + k); line(pts, 1.6, CREAM, 0.6); }
    // la cimaise dorée, le soubassement de bois sombre et ses panneaux
    begin(7400); shape([[0, F - 150], [1920, F - 154], [1920, F], [0, F]], WOOD, 5);
    begin(7401); line([[0, F - 142], [1920, F - 146]], 6, BRASS, 0.6);
    for (let x = 20; x < 1920; x += 170) { begin(7402 + x); shape([[x + 16, F - 122], [x + 150, F - 124], [x + 150, F - 22], [x + 16, F - 20]], null, 2.6, true, '#2c2028'); }
    // la moquette rouge du Carole et ses losanges de laiton
    begin(7500); shape([[0, F], [1920, F - 4], [1920, 1080], [0, 1080]], '#7d2a22', 5);
    for (let r = 0; r < 3; r++) for (let x = 40 + r * 52; x < 1900; x += 156) { const y = 914 + r * 62; begin(7501 + r * 60 + x); shape([[x, y], [x + 24, y - 15], [x + 48, y], [x + 24, y + 15]], BRASS, 2.2); }
    begin(7600); hatch(80, 1040, 1840, 1050, 40, 22, 0.5, 1.8);
    door(); portrait(); drape(); urn();
    valance();
  }
  // le lambrequin de velours rouge, tout en haut, et sa frange d'or
  function valance() {
    begin(7700); shape([[-10, -10], [1930, -10], [1930, 52], [-10, 56]], RED, 5);
    for (let x = 0; x < 1920; x += 240) { begin(7701 + x); line([[x + 120, 6], [x + 126, 50]], 2.4, INK, 0.8); }
    for (let i = 0; i < 49; i++) { const x = 20 + i * 40; begin(7760 + i); shape([[x - 13, 54], [x + 13, 54], [x, 76]], GOLD, 2.4); }
  }
  // la porte de la Suite, vue de dedans, à gauche : blanche et or, entrouverte sur le couloir (sa lumière jaune entre)
  function door() {
    const c = G.ctx, dx = 150, dw = 230, dh = 560;
    begin(7800); shape([[dx - dw / 2 - 20, F], [dx - dw / 2 - 20, F - dh - 20], [dx + dw / 2 + 20, F - dh - 20], [dx + dw / 2 + 20, F]], GOLD2, 5);
    begin(7801); shape([[dx - dw / 2 - 8, F], [dx - dw / 2 - 8, F - dh - 8], [dx + dw / 2 + 8, F - dh - 8], [dx + dw / 2 + 8, F]], null, 2.4, true, INK);
    c.fillStyle = '#e8d49a'; c.fillRect(dx - dw / 2, F - dh, dw, dh);
    begin(7802); shape([[dx - dw / 2, F], [dx - dw / 2, F - dh], [dx + dw / 2 - 70, F - dh], [dx + dw / 2 - 70, F]], '#efe6d2', 5);
    begin(7803); shape([[dx - dw / 2 + 22, F - dh + 36], [dx + dw / 2 - 92, F - dh + 36], [dx + dw / 2 - 92, F - dh * 0.56], [dx - dw / 2 + 22, F - dh * 0.56]], null, 3.4, true, GOLD2);
    begin(7804); shape([[dx - dw / 2 + 22, F - dh * 0.48], [dx + dw / 2 - 92, F - dh * 0.48], [dx + dw / 2 - 92, F - 40], [dx - dw / 2 + 22, F - 40]], null, 3.4, true, GOLD2);
    begin(7805); blob(dx + dw / 2 - 86, F - dh * 0.52, 10, 10, GOLD, 3);
    // la couronne au linteau
    at(dx, F - dh - 44, 0, 1.6, () => { begin(7806); shape([[-22, 12], [-24, -10], [-12, 0], [0, -18], [12, 0], [24, -10], [22, 12]], GOLD, 3); begin(7807); dot(0, 4, 4, RED); });
    const g = c.createLinearGradient(dx + dw / 2 - 70, 0, dx + dw / 2 + 260, 0); g.addColorStop(0, 'rgba(246,231,168,0.35)'); g.addColorStop(1, 'rgba(246,231,168,0)');
    c.save(); c.fillStyle = g; c.beginPath(); c.moveTo(dx + dw / 2 - 70, F); c.lineTo(dx + dw / 2, F); c.lineTo(dx + dw / 2 + 300, 1080); c.lineTo(dx + dw / 2 + 60, 1080); c.closePath(); c.fill(); c.restore();
  }
  // le grand portrait officiel : lui, de trois quarts, bicorne, la patte glissée dans le gilet ; la plaque « PRÉSIDENT À VIE »
  function portrait() {
    const c = G.ctx, x0 = 1556, y0 = 150, w = 270, h = 380, mx = x0 + w / 2;
    c.save(); c.globalAlpha = 0.45; c.filter = 'blur(10px)'; c.fillStyle = '#0d1424'; c.fillRect(x0 + 10, y0 + 16, w, h); c.restore();
    begin(7900); shape([[x0 - 22, y0 - 22], [x0 + w + 22, y0 - 22], [x0 + w + 22, y0 + h + 22], [x0 - 22, y0 + h + 22]], GOLD, 5);
    begin(7901); shape([[x0 - 8, y0 - 8], [x0 + w + 8, y0 - 8], [x0 + w + 8, y0 + h + 8], [x0 - 8, y0 + h + 8]], GOLD2, 3);
    [[x0 - 22, y0 - 22], [x0 + w + 22, y0 - 22], [x0 - 22, y0 + h + 22], [x0 + w + 22, y0 + h + 22]].forEach((q, i) => { begin(7902 + i); blob(q[0], q[1], 14, 14, GOLD, 3); });
    begin(7910); shape([[x0, y0], [x0 + w, y0], [x0 + w, y0 + h], [x0, y0 + h]], '#5e2a2a', 4);
    { const g = c.createRadialGradient(mx, y0 + 140, 20, mx, y0 + 140, 240); g.addColorStop(0, 'rgba(240,190,110,0.35)'); g.addColorStop(1, 'rgba(240,190,110,0)'); c.save(); c.beginPath(); c.rect(x0, y0, w, h); c.clip(); c.fillStyle = g; c.fillRect(x0, y0, w, h);
      // le buste : l'habit bleu à revers rouges, les épaulettes d'or, le gilet crème où se glisse la patte
      begin(7911); shape([[mx - 104, y0 + h + 6], [mx - 92, y0 + 268], [mx - 46, y0 + 236], [mx + 46, y0 + 236], [mx + 92, y0 + 268], [mx + 104, y0 + h + 6]], BLUE, 5);
      begin(7912); shape([[mx - 34, y0 + 238], [mx + 34, y0 + 238], [mx + 26, y0 + h + 6], [mx - 26, y0 + h + 6]], CREAM, 4);
      begin(7913); shape([[mx - 46, y0 + 236], [mx - 30, y0 + 240], [mx - 18, y0 + h + 6], [mx - 52, y0 + h + 6]], RED, 4);
      begin(7914); shape([[mx + 46, y0 + 236], [mx + 30, y0 + 240], [mx + 18, y0 + h + 6], [mx + 52, y0 + h + 6]], RED, 4);
      [[-1], [1]].forEach((m, i) => { begin(7915 + i); blob(mx + m[0] * 86, y0 + 262, 26, 12, GOLD, 3.5); for (let k = 0; k < 5; k++) { begin(7917 + i * 5 + k); line([[mx + m[0] * (66 + k * 9), y0 + 272], [mx + m[0] * (66 + k * 9), y0 + 290]], 2.4, GOLD, 0.3); } });
      begin(7930); shape([[mx - 6, y0 + 300], [mx + 30, y0 + 296], [mx + 32, y0 + 320], [mx - 4, y0 + 326]], PIG, 3.5);
      begin(7931); line([[mx - 6, y0 + 300], [mx - 4, y0 + 326]], 4, INK, 0.3);
      [0, 1, 2].forEach(k => { begin(7932 + k); dot(mx, y0 + 342 + k * 16, 3.4, GOLD); });
      // la tête de cochon, le regard au loin, le bicorne posé en bataille
      begin(7940); shape([[mx - 54, y0 + 104], [mx - 70, y0 + 82], [mx - 62, y0 + 120]], PIG, 3.5); begin(7941); shape([[mx + 54, y0 + 104], [mx + 70, y0 + 82], [mx + 62, y0 + 120]], PIG, 3.5);
      begin(7942); blob(mx, y0 + 150, 62, 66, PIG, 5);
      c.save(); c.globalAlpha = 0.5; begin(7943); blob(mx - 36, y0 + 170, 12, 8, PIG2, 0); begin(7944); blob(mx + 36, y0 + 170, 12, 8, PIG2, 0); c.restore();
      begin(7945); blob(mx + 4, y0 + 172, 26, 19, SNOUT, 4); begin(7946); blob(mx - 5, y0 + 172, 4.5, 7, '#6e3a3a', 0); begin(7947); blob(mx + 13, y0 + 172, 4.5, 7, '#6e3a3a', 0);
      [[mx - 24, 0], [mx + 28, 1]].forEach(e => { begin(7948 + e[1] * 3); blob(e[0], y0 + 140, 12, 8, CREAM, 3); begin(7949 + e[1] * 3); dot(e[0] + 5, y0 + 142, 4, INK); begin(7950 + e[1] * 3); shape([[e[0] - 13, y0 + 140], [e[0] - 11, y0 + 132], [e[0], y0 + 130], [e[0] + 11, y0 + 132], [e[0] + 13, y0 + 140], [e[0] + 13, y0 + 138], [e[0] - 13, y0 + 138]], PIG, 2.6); });
      begin(7956); line([[mx - 38, y0 + 122], [mx - 12, y0 + 118]], 3.4, INK, 0.3); begin(7957); line([[mx + 16, y0 + 118], [mx + 42, y0 + 122]], 3.4, INK, 0.3);
      begin(7952); line([[mx - 20, y0 + 202], [mx + 4, y0 + 206], [mx + 26, y0 + 200]], 3, '#5a2733', 0.4);
      at(mx, y0 + 92, -0.06, 1, () => {
        begin(7960); shape([[-110, 8], [-72, -18], [-28, -32], [0, -36], [28, -32], [72, -18], [110, 8], [60, 16], [0, 20], [-60, 16]], INK, 4.5);
        begin(7961); line([[-100, 6], [-60, 13], [0, 17], [60, 13], [100, 6]], 3.4, GOLD, 0.4);
        begin(7962); shape([[-58, -16], [-26, -64], [0, -70], [26, -64], [58, -16], [0, -24]], INK, 4.5);
        begin(7963); blob(32, -30, 11, 11, BLUE, 2.6); begin(7964); blob(32, -30, 7, 7, CREAM, 1.8); begin(7965); dot(32, -30, 3.4, RED);
      });
      c.restore(); }
    begin(7970); shape([[x0, y0], [x0 + w, y0], [x0 + w, y0 + h], [x0, y0 + h]], null, 4, true, INK);
    // la plaque
    begin(7980); shape([[mx - 132, y0 + h + 40], [mx + 132, y0 + h + 40], [mx + 132, y0 + h + 84], [mx - 132, y0 + h + 84]], GOLD, 4);
    text(c, 'PRÉSIDENT À VIE', mx, y0 + h + 63, 20, INK);
  }
  // un rideau de velours qui retombe à droite, retenu par une embrasse dorée
  function drape() {
    begin(8000); shape([[1846, 40], [1930, 40], [1930, F - 10], [1900, F - 10], [1876, 600], [1862, 430], [1880, 300], [1858, 160]], RED, 5);
    begin(8001); line([[1880, 60], [1872, 260]], 2.4, INK, 0.8); begin(8002); line([[1904, 70], [1900, 400]], 2.4, INK, 0.8); begin(8003); line([[1890, 470], [1906, 820]], 2.4, INK, 0.8);
    begin(8004); blob(1882, 430, 22, 14, GOLD, 3.5); begin(8005); line([[1874, 444], [1866, 486]], 3, GOLD, 0.3); begin(8006); shape([[1858, 482], [1874, 482], [1878, 512], [1854, 512]], GOLD, 3);
  }
  // l'urne de verre sur sa console, pleine de bulletins tous pareils
  function urn() {
    const c = G.ctx;
    begin(8100); shape([[858, 652], [1012, 652], [1012, 670], [858, 670]], WOOD2, 4);
    begin(8101); line([[874, 670], [866, F - 2]], 7, WOOD, 0.4); begin(8102); line([[996, 670], [1004, F - 2]], 7, WOOD, 0.4);
    begin(8103); line([[870, 780], [1000, 780]], 4, WOOD2, 0.4);
    for (let i = 0; i < 9; i++) { const bx = 896 + (i % 3) * 38 + (i > 5 ? 10 : 0), by = 634 - Math.floor(i / 3) * 24; at(bx, by, (i % 2 ? 0.2 : -0.15), 1, () => { begin(8110 + i); shape([[-17, -10], [17, -10], [17, 10], [-17, 10]], PARCH, 2.2); begin(8130 + i); line([[-6, -4], [6, 4]], 2.6, RED, 0.2); begin(8150 + i); line([[6, -4], [-6, 4]], 2.6, RED, 0.2); }); }
    c.save(); c.globalAlpha = 0.28; c.fillStyle = '#cfe3ea'; c.fillRect(882, 552, 106, 100); c.restore();
    begin(8170); shape([[882, 552], [988, 552], [988, 652], [882, 652]], null, 4, true, INK);
    begin(8171); line([[892, 566], [904, 556]], 3, CREAM, 0.2); begin(8172); line([[892, 584], [918, 560]], 3, CREAM, 0.2);
    begin(8173); shape([[876, 540], [994, 540], [994, 554], [876, 554]], GOLD, 3.4);
    begin(8174); shape([[916, 545], [954, 545], [954, 549], [916, 549]], INK, 0);
    begin(8175); blob(935, 602, 13, 13, GOLD, 2.6); text(c, 'N', 935, 603, 15, INK);
  }

  // ---------------------------------------------------------------- le chevalet « À VENDRE » (à la place du contrat du Diable)
  // Le prix n'est pas peint : l'écran l'écrit à droite de la pile de pièces (PRICE). sold : la bande « VENDU » en travers.
  // Depuis le 19 décembre, Napoléon vend la place de Chef à vie : ce qu'on achète, c'est son bicorne (galon d'or, cocarde), plus une couronne.
  function crown(x, y, k) {
    at(x, y, -0.08, k, () => {
      // le bord relevé, d'une corne à l'autre
      begin(8300); shape([[-54, 16], [-39, 1], [-17, -10], [0, -14], [19, -10], [40, 1], [54, 16], [36, 20], [0, 24], [-36, 20]], INK, 4.5);
      begin(8301); line([[-49, 15], [-35, 19], [0, 22], [35, 19], [49, 15]], 3, GOLD, 0.4);
      // la calotte
      begin(8302); shape([[-33, 4], [-15, -29], [0, -33], [15, -29], [33, 4], [0, -1]], INK, 4.5);
      begin(8303); line([[-28, 1], [-13, -25], [0, -29], [13, -25], [28, 1]], 2.6, GOLD, 0.4);
      // la cocarde
      begin(8305); blob(22, -8, 8, 8, BLUE, 2.2); begin(8306); blob(22, -8, 5.2, 5.2, CREAM, 1.4); begin(8307); blob(22, -8, 2.6, 2.6, RED, 0);
    });
  }
  function coinStack(x, y, s) {
    for (let i = 0; i < 5; i++) { const yy = y + 26 * s - i * 12 * s; begin(8320 + i); shape([[x - 30 * s, yy], [x + 30 * s, yy], [x + 30 * s, yy - 10 * s], [x - 30 * s, yy - 10 * s]], i === 4 ? GOLD : '#c99a2e', 2.8); }
    begin(8330); blob(x, y - 34 * s, 30 * s, 10 * s, GOLD, 2.8); begin(8331); blob(x, y - 34 * s, 16 * s, 5 * s, null, 1.8);
  }
  function aVendre(sold) {
    const c = G.ctx, bx0 = 1090, bx1 = 1510, by0 = 238, by1 = 646, mx = (bx0 + bx1) / 2;
    // le chevalet : deux pieds devant, un derrière, la tablette où repose l'affiche
    begin(8200); line([[1300, 214], [1300, 872]], 12, WOOD, 0.4);
    begin(8201); limb([[1162, 220], [1108, 874]], 14, '#7a4a30'); begin(8202); limb([[1438, 220], [1492, 874]], 14, '#7a4a30');
    begin(8203); blob(1300, 218, 12, 9, BRASS, 3);
    // l'ombre de l'affiche sur le mur
    c.save(); c.globalAlpha = 0.4; c.filter = 'blur(12px)'; c.fillStyle = '#0d1424'; c.fillRect(bx0 + 14, by0 + 20, bx1 - bx0, by1 - by0); c.restore();
    // le cadre doré et le papier
    begin(8210); shape([[bx0 - 18, by0 - 18], [bx1 + 18, by0 - 18], [bx1 + 18, by1 + 18], [bx0 - 18, by1 + 18]], GOLD, 5);
    begin(8211); shape([[bx0 - 6, by0 - 6], [bx1 + 6, by0 - 6], [bx1 + 6, by1 + 6], [bx0 - 6, by1 + 6]], GOLD2, 2.6);
    const g = c.createRadialGradient(mx, (by0 + by1) / 2, 60, mx, (by0 + by1) / 2, 320); g.addColorStop(0, '#f6eedb'); g.addColorStop(1, '#e6d7b7');
    begin(8212); shape([[bx0, by0], [bx1, by0], [bx1, by1], [bx0, by1]], g, 3.4);
    begin(8213); shape([[bx0 + 16, by0 + 16], [bx1 - 16, by0 + 16], [bx1 - 16, by1 - 16], [bx0 + 16, by1 - 16]], null, 2, true, 'rgba(163,48,30,0.55)');
    begin(8214); shape([[1092, 652], [1508, 652], [1514, 676], [1086, 676]], '#7a4a30', 4);
    // « À VENDRE », la couronne, la pile de pièces (le prix à sa droite), le cachet au N
    text(c, 'À VENDRE', mx, by0 + 74, 64, '#a3301e', '"MelTitre", "DejaVu Serif", serif');
    begin(8220); line([[mx - 150, by0 + 116], [mx + 150, by0 + 114]], 3, '#a3301e', 0.6);
    crown(mx, by0 + 200, 1.7);
    coinStack(1236, PRICE[1] + 4, 1.05);
    begin(8240); blob(1468, 612, 22, 22, '#a3301e', 3.4); begin(8241); blob(1468, 612, 14, 14, '#7d2a22', 0); text(c, 'N', 1468, 613, 18, '#e6b8a0');
    begin(8242); line([[1452, 630], [1446, 652]], 5, '#a3301e', 0.3); begin(8243); line([[1484, 630], [1492, 650]], 5, '#a3301e', 0.3);
    if (sold) {
      c.save(); c.translate(mx, (by0 + by1) / 2 + 40); c.rotate(-0.2);
      begin(8250); shape([[-250, -42], [250, -42], [250, 42], [-250, 42]], '#a3301e', 5);
      c.restore();
      c.save(); c.translate(mx, (by0 + by1) / 2 + 40); c.rotate(-0.2); text(c, 'VENDU', 0, 2, 64, CREAM, '"MelTitre", "DejaVu Serif", serif'); c.restore();
    }
  }

  // ---------------------------------------------------------------- le lustre (pivot : le haut de la chaîne, au milieu de la pièce)
  // Cinq bras, trois bougies allumées : deux ont disparu, une autre est cassée. Des pendeloques de cristal. Sa lumière autour des flammes.
  function lustre() {
    const c = G.ctx, x = 150, y = 168;
    begin(8400); line([[x, 0], [x + 1, y - 66]], 4, INK, 0.3);
    for (let i = 0; i < 4; i++) { begin(8401 + i); blob(x, 14 + i * 22, 5, 9, null, 2.4); }
    const arms = [-112, -56, 0, 56, 112];
    arms.forEach((d, i) => { begin(8410 + i); line([[x, y - 8], [x + d * 0.5, y + 18], [x + d, y - 6]], 6, GOLD2, 0.4); });
    begin(8420); shape([[x - 30, y - 18], [x + 30, y - 18], [x + 18, y + 22], [x - 18, y + 22]], GOLD, 4);
    begin(8421); blob(x, y + 30, 10, 10, GOLD, 3);
    begin(8422); shape([[x - 14, y - 66], [x + 14, y - 66], [x + 8, y - 18], [x - 8, y - 18]], GOLD, 3.4);
    // les bobèches et les bougies (0 et 3 manquent, 4 est cassée)
    arms.forEach((d, i) => {
      const cx = x + d, cy = y - 6;
      begin(8430 + i); shape([[cx - 16, cy], [cx + 16, cy], [cx + 10, cy + 10], [cx - 10, cy + 10]], GOLD, 3);
      if (i === 0 || i === 3) return;
      const h = i === 4 ? 22 : 52;
      begin(8440 + i); shape([[cx - 7, cy], [cx + 7, cy], [cx + 7, cy - h], [cx - 7, cy - h]], CREAM, 3);
      if (i === 4) { begin(8450); shape([[cx - 7, cy - h], [cx + 7, cy - h - 6], [cx + 4, cy - h + 4]], CREAM, 2.4); return; }
      const g = c.createRadialGradient(cx, cy - h - 12, 2, cx, cy - h - 12, 70); g.addColorStop(0, 'rgba(255,224,150,0.7)'); g.addColorStop(1, 'rgba(255,200,120,0)');
      c.save(); c.globalCompositeOperation = 'lighter'; c.fillStyle = g; c.fillRect(cx - 70, cy - h - 82, 140, 140); c.restore();
      begin(8460 + i); blob(cx, cy - h - 12, 6, 12, '#f6d36a', 0); begin(8470 + i); blob(cx, cy - h - 9, 3.4, 6, '#fff3c0', 0);
      begin(8480 + i); line([[cx, cy - h], [cx, cy - h - 4]], 2, INK, 0.2);
    });
    // les pendeloques de cristal
    [-84, -28, 28, 84].forEach((d, i) => { begin(8490 + i); line([[x + d, y + 14], [x + d, y + 34]], 1.6, INK, 0.2); begin(8495 + i); shape([[x + d, y + 32], [x + d + 7, y + 44], [x + d, y + 58], [x + d - 7, y + 44]], '#e8f2f4', 2); });
  }

  // ---------------------------------------------------------------- le hall (pièces du fil prototype, le 13 déc. au soir)
  // Tout au bout du couloir « CHAMBRES 101 À 144 », le mur du fond (x 480 à 548, y 343 à 480) reçoit une double porte dorée qui s'écaille, une
  // petite couronne au linteau, de la lumière dessous ; un tapis rouge mangé aux mites remonte le couloir jusqu'à elle.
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

  // ---------------------------------------------------------------- l'export
  function png(w, h, fn) { const cv = CN.canvas(w, h), x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); const o = G.ctx; G.ctx = x; G.u = 1; G.lwk = 1; G.t = 0; G.boil = 0; try { fn(x); } finally { G.ctx = o; } return cv.toDataURL('image/png'); }
  const crop = (box, fn) => png(box[2], box[3], x => { x.translate(-box[0], -box[1]); fn(); });
  function pieces() {
    const r = {};
    r['suite_lueur'] = crop(HALLS.suite_lueur, hallGlow);
    r['suite_porte'] = crop(HALLS.suite_porte, hallDoor);
    r['suite_tapis'] = crop(HALLS.suite_tapis, hallCarpet);
    r['D:suite_chambre'] = png(1920, 1080, x => { if (CN.paperImg) x.drawImage(CN.paperImg, 0, 0, 1920, 1080); room(); });
    r['suite_a_vendre'] = crop(AV, () => aVendre(false));
    r['suite_vendu'] = crop(AV, () => aVendre(true));
    r['suite_lustre'] = png(LUSTRE[2], LUSTRE[3], () => lustre());
    return r;
  }
  function hallSheet() { return png(1920, 1080, () => { hallGlow(); hallCarpet(); hallDoor(); }); }
  window.PIECES = window.PIECES || {};
  window.PIECES.suite = { pieces, hallSheet, HALLS, AV, PRICE, LUSTRE, room, aVendre, crown, coinStack, lustre, text };   // le film « Coup d'État » (coup.js) reprend la chambre

  // un aperçu : la chambre, le chevalet et le lustre à leur place (la carte, les cartons et le bouton sont posés par l'écran)
  window.FILMS = window.FILMS || {};
  window.FILMS.suite_apercu = { dur: 1, fps: 24, draw(c, t, opt) {
    G.ctx = c; CN.paper(c, CREAM); room();
    c.save(); c.translate(AV[0], AV[1]); c.translate(-AV[0], -AV[1]); aVendre(!!(opt && opt.sold)); c.restore();
    c.save(); c.translate(LUSTRE[0], LUSTRE[1]); lustre(); c.restore();
    CN.finish(c, { vignette: 0.2 });
  } };
})();
