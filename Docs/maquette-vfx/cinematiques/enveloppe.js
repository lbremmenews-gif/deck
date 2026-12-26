// L'enveloppe du Carole Hotel (idée proposée à Loïc le 13 déc. 2026 au soir, sa réponse : « aller met ça » ; règles :
// Prototype/Rules/Flow/ArcanaGame.Envelope.cs, notice Docs/CHEF.md). À chaque passage, chacun peut glisser UNE enveloppe de 25, 50 ou 100 pièces
// sous la porte d'un autre ; celui qui la reçoit l'apprend à l'oreille, sans nom ; en repartant, la table lit qui a reçu combien, jamais de qui.
// Tout est dans la DA du jeu, comme la Suite et la chambre 145 : des pièces découpées que l'écran pose à leur place.
//   node rendu.js pieces enveloppe <Resources/Decors> <Resources/Ui>  → enveloppe_couloir (décor plein écran), enveloppe_porte, enveloppe,
//                                                                       enveloppe_pieces_25/50/100, enveloppe_casier (le casier du hall) ; leurs .meta
//   node rendu.js pieces enveloppe                                    → out/pieces_enveloppe/ (sans rien écrire dans le jeu)
//   node rendu.js image enveloppe_apercu 0                            → out/enveloppe_apercu_0.00.jpg : le couloir et ses pièces à leur place
// Repères de l'écran (UI/CombatScreen.Envelope.cs) : le pied du mur à y 700 ; les portes (PORTE, 250 × 470) debout sur la moquette, leur bas à
// y 690 ; le casier du hall sur le mur entre le portrait et le tableau des clés (CASIER) ; l'enveloppe qui glisse (ENV) ; les piles (PIECES).
(function () {
  const CN = window.CN, G = CN.G, C = CN.col;
  const INK = C.INK, RED = C.RED, CREAM = C.CREAM;
  const { begin, shape, blob, line, dot, at, hatch } = CN;
  const F = 700;                                   // le pied du mur
  const PORTE = [0, 0, 250, 470];                  // une porte de chambre (l'écran la pose : son bas sur y 690)
  const CASIER = [930, 206, 300, 148];             // le casier à courrier, sur le mur du hall (coin haut gauche, taille)
  const ENV = [0, 0, 220, 150];                    // l'enveloppe fermée, son cachet de cire
  const PIECES = [0, 0, 160, 120];                 // une pile de pièces
  const PAPER = '#efe4c6', PAPER2 = '#d9cba4', STRIPE = '#d6d2bb', WOOD = '#4a2f28', WOOD2 = '#6a4535', DOOR = '#7a2e26', DOOR2 = '#5c201b';
  const BRASS = '#d9a531', GOLD = '#e0ac35', GOLD2 = '#b9852a', CARPET = '#7d2a22', CARPET2 = '#2c2228', WAX = '#b3261e';

  function text(c, txt, x, y, size, col, stroke) {
    c.save(); c.font = 'bold ' + size + 'px "DejaVu Serif", serif'; c.textAlign = 'center'; c.textBaseline = 'middle';
    if (stroke) { c.lineWidth = stroke; c.strokeStyle = INK; c.lineJoin = 'round'; c.strokeText(txt, x, y); }
    c.fillStyle = col; c.fillText(txt, x, y); c.restore();
  }
  // un losange rouge du papier peint du hall
  function diamond(x, y, k, sd) { begin(sd); shape([[x, y - 13 * k], [x + 8 * k, y], [x, y + 13 * k], [x - 8 * k, y]], '#c0392b', 1.6); }

  // ---------------------------------------------------------------- le couloir (décor plein écran, sans les portes)
  function corridor() {
    const c = G.ctx;
    // le papier peint du hall : crème, rayures pâles, losanges rouges en quinconce
    c.fillStyle = PAPER; c.fillRect(0, 0, 1920, F);
    for (let x = 30; x < 1920; x += 76) { begin(6000 + x); line([[x, 60], [x + 2, F - 160]], 18, STRIPE, 1); }
    for (let j = 0; j < 5; j++) for (let x = 68 + (j % 2) * 76; x < 1920; x += 152) diamond(x, 150 + j * 92, 1, 6100 + j * 50 + x);
    // la corniche sombre en haut, ses denticules
    begin(6300); shape([[0, 0], [1920, 0], [1920, 54], [0, 58]], WOOD, 5);
    for (let x = 10; x < 1920; x += 38) { begin(6301 + x); shape([[x, 54], [x + 22, 54], [x + 22, 70], [x, 70]], WOOD2, 2); }
    // la lumière jaune des appliques, en flaques sur le mur (l'écran pose les portes entre elles)
    [330, 1590].forEach(lx => { const g = c.createRadialGradient(lx, 350, 10, lx, 350, 330); g.addColorStop(0, 'rgba(255,214,140,0.42)'); g.addColorStop(1, 'rgba(255,214,140,0)'); c.fillStyle = g; c.fillRect(lx - 340, 0, 680, F); });
    // deux appliques entre les bords et les portes, abat-jour jaune, comme dans le hall ; plus bas que les barres de vie
    // de la table (à gauche, jusqu'à x 240 et y 270) : rien du décor ne passe sous elles (7e passage)
    [330, 1590].forEach((lx, i) => {
      begin(6400 + i); shape([[lx - 6, 362], [lx + 6, 362], [lx + 6, 416], [lx - 6, 416]], GOLD2, 2.4);
      begin(6410 + i); shape([[lx - 30, 400], [lx + 30, 400], [lx + 22, 430], [lx - 22, 430]], WOOD, 3);
      begin(6420 + i); shape([[lx - 34, 296], [lx + 34, 296], [lx + 48, 362], [lx - 48, 362]], '#f0c24a', 4);
      begin(6430 + i); line([[lx - 40, 356], [lx + 40, 356]], 2, '#c99a2a', 0.4);
    });
    // le papier qui se décolle, une fissure, une tache d'humidité : c'est toujours le Carole Hotel
    // un lambeau de papier peint qui retombe : le plâtre gris dessous, le papier roulé sur lui-même, un losange à l'envers
    begin(6500); shape([[1750, 404], [1812, 396], [1840, 430], [1826, 486], [1772, 494], [1748, 452]], '#bdb39a', 3);
    begin(6501); hatch(1760, 440, 1810, 470, 6, 10, 0.4, 1.2, '#8e8670');
    begin(6502); shape([[1812, 396], [1840, 430], [1856, 512], [1838, 540], [1818, 500], [1822, 452]], PAPER, 3);
    begin(6503); line([[1826, 420], [1840, 520]], 8, STRIPE, 0.6);
    begin(6504); line([[1840, 430], [1858, 514], [1838, 540]], 2.4, '#7a6a4a', 0.4);
    diamond(1834, 478, 0.7, 6505);
    begin(6510); line([[402, 80], [410, 116], [398, 150], [414, 186]], 2.4, INK, 0.6);
    { const g = c.createRadialGradient(250, 620, 10, 250, 620, 120); g.addColorStop(0, 'rgba(120,96,48,0.22)'); g.addColorStop(1, 'rgba(120,96,48,0)'); c.fillStyle = g; c.fillRect(120, 500, 260, 240); }
    // le soubassement de bois sombre, sa cimaise de laiton, ses panneaux
    begin(6600); shape([[0, F - 150], [1920, F - 152], [1920, F], [0, F]], WOOD, 5);
    begin(6601); line([[0, F - 142], [1920, F - 144]], 6, BRASS, 0.6);
    for (let x = 18; x < 1920; x += 160) { begin(6602 + x); shape([[x + 14, F - 122], [x + 142, F - 124], [x + 142, F - 22], [x + 14, F - 20]], null, 2.6, true, '#2c1c1a'); }
    // la moquette du hall : losanges rouges et sombres, filets de laiton, en perspective douce
    begin(6700); shape([[0, F], [1920, F - 2], [1920, 1080], [0, 1080]], CARPET, 5);
    for (let r = 0; r < 5; r++) {
      const y = F + 40 + r * 78, w = 70 + r * 10, h = 22 + r * 6;
      for (let x = (r % 2) * w; x < 1980; x += w * 2) { begin(6701 + r * 97 + x); shape([[x, y], [x + w * 0.5, y - h], [x + w, y], [x + w * 0.5, y + h]], CARPET2, 2.2); begin(6702 + r * 97 + x); dot(x + w * 0.5, y, 3.2, BRASS); }
    }
    begin(6900); line([[0, F + 6], [1920, F + 4]], 4, BRASS, 0.5);
    begin(6901); hatch(60, 1050, 1860, 1056, 46, 20, 0.5, 1.6);
  }

  // ---------------------------------------------------------------- une porte de chambre (250 × 470, son bas à y 470)
  // Bois rouge sombre, deux panneaux, poignée de laiton, plaque de laiton vide (l'écran y pose le signe du héros et son numéro),
  // un œilleton, et la fente sous la porte où passe un peu de lumière : c'est par là que glisse l'enveloppe.
  function door() {
    begin(7000); shape([[6, 470], [6, 10], [244, 10], [244, 470]], WOOD, 4);                       // le chambranle
    begin(7001); shape([[22, 452], [22, 26], [228, 26], [228, 452]], DOOR, 4);                     // le battant
    [[44, 52, 206, 206], [44, 236, 206, 430]].forEach((b, i) => { begin(7002 + i); shape([[b[0], b[1]], [b[2], b[1]], [b[2], b[3]], [b[0], b[3]]], DOOR2, 2.6); begin(7010 + i); line([[b[0] + 6, b[1] + 6], [b[2] - 6, b[1] + 6]], 1.6, '#9a4436', 0.4); });
    // la plaque de laiton (le numéro et le signe sont écrits par l'écran au milieu : x 125, y 128)
    begin(7020); shape([[72, 96], [178, 96], [178, 160], [72, 160]], BRASS, 3);
    begin(7021); shape([[80, 103], [170, 103], [170, 153], [80, 153]], null, 1.6, true, GOLD2);
    [[78, 100], [172, 100], [78, 156], [172, 156]].forEach((p, i) => { begin(7022 + i); dot(p[0], p[1], 1.8, INK); });
    // l'œilleton
    begin(7030); blob(125, 72, 7, 7, BRASS, 2.2); begin(7031); dot(125, 72, 2.6, INK);
    // la poignée, sa rosace
    begin(7040); blob(200, 268, 13, 22, BRASS, 2.6); begin(7041); shape([[188, 262], [214, 262], [214, 276], [188, 276]], GOLD, 2.4); begin(7042); dot(201, 284, 2.4, INK);
    // une éraflure, une écaille de peinture
    begin(7050); line([[60, 330], [96, 318]], 1.8, '#3a1512', 0.5); begin(7051); blob(176, 392, 6, 4, '#4a1813', 1);
    // la fente sous la porte : du noir, et un fil de lumière
    begin(7060); shape([[22, 452], [228, 452], [228, 464], [22, 464]], '#1a1418', 2);
    begin(7061); line([[30, 460], [220, 460]], 2.2, '#fff1c2', 0.8);
    // le paillasson usé devant
    begin(7070); shape([[30, 466], [220, 466], [214, 470], [36, 470]], '#5a4a30', 1.4);
  }

  // ---------------------------------------------------------------- l'enveloppe fermée (220 × 150)
  function envelope() {
    at(110, 75, -0.06, 1, () => {
      begin(7100); shape([[-92, -56], [92, -56], [92, 56], [-92, 56]], CREAM, 4);
      begin(7101); line([[-90, 54], [-8, -2], [8, -2], [90, 54]], 2, INK, 0.3);
      begin(7102); shape([[-92, -56], [0, 12], [92, -56]], '#f4ecd8', 3.4);
      begin(7103); blob(0, 12, 17, 16, WAX, 2.6);
      begin(7104); blob(0, 12, 9, 8, null, 1.6);
      begin(7105); shape([[-12, 24], [-18, 38], [-6, 30]], WAX, 1.6);
      begin(7106); hatch(-80, 44, -40, 48, 5, 8, -0.9, 1.2, '#b9a888');
    });
  }

  // ---------------------------------------------------------------- les piles de pièces (160 × 120)
  function coin(x, y, sd) { begin(sd); blob(x, y + 6, 30, 11, GOLD2, 2.6); begin(sd + 1); blob(x, y, 30, 11, GOLD, 2.6); begin(sd + 2); blob(x, y, 18, 6, null, 1.4); }
  function stack(x, n, sd) { for (let i = 0; i < n; i++) coin(x, 100 - i * 11, sd + i * 5); }
  function pile(amount) {
    if (amount === 25) { stack(80, 3, 7200); }
    else if (amount === 50) { stack(62, 5, 7300); stack(104, 3, 7340); }
    else { stack(44, 7, 7400); stack(84, 5, 7460); stack(122, 6, 7500); }
  }

  // ---------------------------------------------------------------- le casier à courrier du hall (300 × 148, posé à CASIER)
  // Un casier de bois au mur, quatre cases de laiton numérotées, deux enveloppes qui dépassent ; au-dessus, « COURRIER » sur une plaque.
  function casier() {
    const c = G.ctx;
    begin(7600); shape([[70, 4], [230, 4], [230, 32], [70, 32]], WOOD, 3);
    text(c, 'COURRIER', 150, 19, 15, '#f3ecd8');
    begin(7601); line([[150, 32], [150, 40]], 2, INK, 0.2);
    begin(7610); shape([[8, 40], [292, 40], [292, 144], [8, 144]], WOOD, 4);
    for (let i = 0; i < 4; i++) {
      const x0 = 22 + i * 68;
      begin(7620 + i); shape([[x0, 54], [x0 + 58, 54], [x0 + 58, 128], [x0, 128]], '#1d1a23', 3);
      begin(7630 + i); shape([[x0 + 14, 132], [x0 + 44, 132], [x0 + 44, 142], [x0 + 14, 142]], BRASS, 1.8);
      text(c, String(141 + i), x0 + 29, 137.5, 8, INK);
    }
    // deux enveloppes qui dépassent de leur case, une de travers
    at(56, 84, -0.18, 0.42, () => { begin(7650); shape([[-60, -40], [60, -40], [60, 40], [-60, 40]], CREAM, 6); begin(7651); line([[-58, -38], [0, 6], [58, -38]], 3, INK, 0.3); begin(7652); blob(0, 6, 12, 11, WAX, 4); });
    at(192, 90, 0.08, 0.42, () => { begin(7660); shape([[-60, -40], [60, -40], [60, 40], [-60, 40]], '#f4ecd8', 6); begin(7661); line([[-58, -38], [0, 6], [58, -38]], 3, INK, 0.3); begin(7662); blob(0, 6, 12, 11, WAX, 4); });
    begin(7670); line([[10, 146], [290, 146]], 3, '#2c1c1a', 0.4);
  }

  // ---------------------------------------------------------------- l'export
  function png(w, h, fn) { const cv = CN.canvas(w, h), x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); const o = G.ctx; G.ctx = x; G.u = 1; G.lwk = 1; G.t = 0; G.boil = 0; try { fn(x); } finally { G.ctx = o; } return cv.toDataURL('image/png'); }
  function pieces() {
    const r = {};
    r['D:enveloppe_couloir'] = png(1920, 1080, x => { if (CN.paperImg) x.drawImage(CN.paperImg, 0, 0, 1920, 1080); corridor(); });
    r['enveloppe_porte'] = png(PORTE[2], PORTE[3], () => door());
    r['enveloppe'] = png(ENV[2], ENV[3], () => envelope());
    [25, 50, 100].forEach(a => { r['enveloppe_pieces_' + a] = png(PIECES[2], PIECES[3], () => pile(a)); });
    r['enveloppe_casier'] = png(CASIER[2], CASIER[3], () => casier());
    return r;
  }
  // le hall du fil prototype (rendu.js le pose sans dossiers) : le casier seul à sa place
  function hallSheet() { return png(1920, 1080, x => { x.translate(CASIER[0], CASIER[1]); casier(); }); }
  window.PIECES = window.PIECES || {};
  window.PIECES.enveloppe = { pieces, hallSheet, PORTE, CASIER, ENV, PIECES };

  // un aperçu : le couloir, trois portes, l'enveloppe et les piles à la place que l'écran leur donne
  window.FILMS = window.FILMS || {};
  window.FILMS.enveloppe_apercu = { dur: 1, fps: 24, draw(c, t) {
    G.ctx = c; CN.paper(c, CREAM); corridor();
    [580, 960, 1340].forEach(cx => { c.save(); c.translate(cx - 125, 690 - 470); door(); c.restore(); });
    [1040, 1210, 1380].forEach((cx, i) => { c.save(); c.translate(cx - 80, 790 - 60); pile([25, 50, 100][i]); c.restore(); });
    c.save(); c.translate(560 - 110, 860 - 75); envelope(); c.restore();
    CN.finish(c, { vignette: 0.2 });
  } };
})();
