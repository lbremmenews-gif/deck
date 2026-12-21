// Les images de l'écran pour le Diable de la chambre 145 (Unity : UI/CombatScreen.Devil.cs), tirées des dessins des films du pacte (pacte.js).
//   node rendu.js pieces diable <Resources/Decors> <Resources/Ui>      → les PNG et leurs .meta (un .meta déjà là est gardé)
//   node rendu.js pieces diable-apercu                                  → out/diable_*.png (sans rien écrire dans le jeu)
// Le hall (hall_carole) : sur le mur à gauche du couloir « CHAMBRES 101 À 144 », une porte de trop, la 145, entrouverte (charnière à gauche,
// le jour à droite, du côté du couloir). Le Diable passe la tête par l'entrebâillement, une main fait « viens », une lueur rouge déborde.
// Chaque pièce du hall est découpée à sa place d'écran (coin haut gauche, taille : HALL ci-dessous) ; l'écran la repose au même endroit.
// La chambre (« diable_chambre », décor plein écran) : le papier peint couleur sang de la 145, une ampoule nue, un pupitre pour le contrat.
// L'avis du pacte (« diable_chambre_avis ») : la même chambre, un parchemin pendu au mur au-dessus du lutrin, où le jeu écrit « Le pacte » (lieu_pacte).
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, K = CN.K, P = CN.Pc, E = CN.E;
  const { begin, shape, blob, line, limb, at, rgba, lerp, hatch } = CN;
  const INK = C.INK, RED = C.RED, YELLOW = C.YELLOW, GREEN = C.GREEN, CREAM = C.CREAM;
  const S = Math.sin;
  const FUR = P.FUR, FUR2 = P.FUR2, BRASS = P.BRASS, WOOD = P.WOOD;

  // ---------------------------------------------------------------- le hall
  // la porte : le milieu du seuil en (x, y) sur la ligne du sol du hall, à l'échelle k de celle du film (470 de haut → 310) ; open : l'entrebâillement
  const HD = { x: 236, y: 636, k: 0.66, open: 0.42, leaf: '#74271d' };
  // la tête, le cou, la main, la bulle : en coordonnées d'écran
  const HEAD = { x: 334, y: 430, rot: 0.2, s: 0.54 };
  const NECK = [[306, 500], [318, 482], [330, 466]];
  const HAND = { x: 314, y: 536, s: 1.0, reach: 78 };
  const BUBBLE = { x: 522, y: 312, w: 178, h: 76, tx: 380, ty: 418 };
  // les boîtes de découpe (x, y, w, h) : CombatScreen.Devil.cs reprend les mêmes nombres
  const HALL = {
    diable_porte: [126, 300, 220, 345], diable_lueur: [110, 270, 400, 400], diable_tete: [236, 300, 200, 250],
    diable_paupieres: [236, 300, 200, 250], diable_main_a: [290, 410, 150, 130], diable_main_b: [290, 410, 150, 130], diable_bulle: [396, 268, 228, 170],
  };
  const inHall = fn => { const c = G.ctx; c.save(); c.translate(HD.x, HD.y - P.FLOOR * HD.k); c.scale(HD.k, HD.k); fn(); c.restore(); };
  // le milieu de l'entrebâillement (charnière à gauche : le battant va de -w/2 à -w/2 + w·kx, le jour de là jusqu'à w/2)
  const gapX = () => HD.x + HD.k * P.D145.w * Math.cos(HD.open * 1.32) / 2;

  function hallDoor() { inHall(() => P.door(0, P.D145.w, P.D145.h, '145', { open: HD.open, hingeLeft: true, leaf: HD.leaf, inside: () => P.room145(0.6, 0) })); }
  function hallGlow() {
    const c = G.ctx, gx = gapX(), gy = HD.y - P.D145.h * HD.k * 0.5;
    let g = c.createRadialGradient(gx, gy, 10, gx, gy, 190); g.addColorStop(0, rgba('#e0502f', 0.55)); g.addColorStop(0.5, rgba('#e0502f', 0.22)); g.addColorStop(1, rgba('#e0502f', 0));
    c.fillStyle = g; c.fillRect(gx - 200, gy - 200, 400, 400);
    // le trait de lumière de l'entrebâillement, du haut en bas
    const top = HD.y - P.D145.h * HD.k; g = c.createLinearGradient(gx - 22, 0, gx + 22, 0); g.addColorStop(0, rgba('#ff7a4a', 0)); g.addColorStop(0.5, rgba('#ff9a5a', 0.55)); g.addColorStop(1, rgba('#ff7a4a', 0));
    c.fillStyle = g; c.fillRect(gx - 22, top, 44, HD.y - top);
  }
  function hallHead(lids) {
    if (!lids) { begin(9100); limb(NECK, 30, FUR); }
    at(HEAD.x, HEAD.y, HEAD.rot, HEAD.s, () => at(-262, -300, 0, 1, () => P.goat(0, 0, 0.3, lids ? { lids: 1 } : { shut: 0 })));
  }
  // la main sort de l'entrebâillement vers la droite et fait « viens » : beck 0 (l'index dressé) … 1 (replié vers la paume)
  function hallHand(beck) { hand(HAND.x, HAND.y, HAND.s, beck, true, HAND.reach); }
  function hand(x, y, s, beck, toRight, reach) {
    const c = G.ctx; c.save(); c.translate(x, y); c.scale(toRight ? -s : s, s);
    const wx = -(reach || 56), wy = -24;
    begin(8500); limb([[8, 6], [-30, 2], [wx, wy]], 15, GREEN); begin(8501); blob(wx + 1, wy + 3, 10, 8, YELLOW, 3);
    const hx = wx - 2, hy = wy - 18;
    begin(8502); shape([[hx - 15, hy + 14], [hx - 17, hy - 6], [hx - 9, hy - 15], [hx + 10, hy - 15], [hx + 16, hy - 4], [hx + 13, hy + 14]], FUR, 4);
    begin(8503); shape([[hx - 9, hy + 9], [hx - 10, hy - 4], [hx - 4, hy - 9], [hx + 7, hy - 9], [hx + 10, hy - 2], [hx + 8, hy + 9]], FUR2, 0);
    begin(8504); shape([[hx + 12, hy + 7], [hx + 27, hy - 1], [hx + 28, hy - 8], [hx + 13, hy - 4]], FUR, 3);
    begin(8505); [[hx - 1, hy - 15], [hx + 6, hy - 14], [hx + 12, hy - 11]].forEach(q => blob(q[0], q[1], 4.6, 4.6, FUR, 2.6));
    const a1 = -Math.PI / 2 - 0.15 + 1.1 * beck, a2 = a1 + 1.9 * beck, b0 = [hx - 10, hy - 13], b1 = [b0[0] + 17 * Math.cos(a1), b0[1] + 17 * Math.sin(a1)], b2 = [b1[0] + 14 * Math.cos(a2), b1[1] + 14 * Math.sin(a2)];
    begin(8506); limb([b0, b1, b2], 7.5, FUR); at(b2[0], b2[1], a2, 1, () => shape([[-1.5, -4], [10, 0], [-1.5, 4]], CREAM, 1.8));
    c.restore();
  }
  function hallBubble() { const b = BUBBLE; K.bubble(b.x, b.y, b.w, b.h, b.tx, b.ty, { k: 1, seed: 9150 }, () => { }); }

  // ---------------------------------------------------------------- la chambre 145 (l'écran du contrat)
  const ROOM = { floor: 862, lectern: 1300, bulb: [1600, 0, 250] };       // le pied du mur, le milieu du pupitre, l'ampoule (x, haut du fil, longueur)
  function room(o) {
    const c = G.ctx, F = ROOM.floor;
    // le papier peint couleur sang, ses rayures, une frise de petits yeux qui ne clignent pas
    c.fillStyle = '#b8432f'; c.fillRect(0, 0, 1920, F);
    for (let x = 24; x < 1920; x += 64) { begin(9200 + x); line([[x, -10], [x + 3, F - 150]], 22, '#9d3527', 1.1); }
    for (let x = 56; x < 1920; x += 128) { const y = 210 + 18 * S(x * 0.07); begin(9300 + x); blob(x, y, 11, 6, '#e3c06a', 2); begin(9301 + x); blob(x, y, 3, 4, INK, 0); }
    // la cimaise, le soubassement, la moquette
    begin(9400); shape([[0, F - 150], [1920, F - 154], [1920, F], [0, F]], '#4a2f2a', 5);
    begin(9401); line([[0, F - 142], [1920, F - 146]], 5, '#8a6a4e', 0.6);
    for (let x = 20; x < 1920; x += 170) { begin(9402 + x); shape([[x + 16, F - 122], [x + 150, F - 124], [x + 150, F - 22], [x + 16, F - 20]], null, 2.6, true, '#2c2028'); }
    begin(9500); shape([[0, F], [1920, F - 4], [1920, 1080], [0, 1080]], '#6e241d', 5);
    for (let r = 0; r < 3; r++) for (let x = 40 + r * 52; x < 1900; x += 156) { const y = 914 + r * 62; begin(9501 + r * 60 + x); shape([[x, y], [x + 24, y - 15], [x + 48, y], [x + 24, y + 15]], '#b88a2a', 2.2); }
    begin(9600); hatch(80, 1040, 1840, 1050, 40, 22, 0.5, 1.8);
    // la porte de la chambre, vue de dedans, à gauche : entrouverte sur le couloir (sa lumière jaune entre)
    const dx = 150, dw = 230, dh = 560;
    begin(9610); shape([[dx - dw / 2 - 18, F], [dx - dw / 2 - 18, F - dh - 18], [dx + dw / 2 + 18, F - dh - 18], [dx + dw / 2 + 18, F]], WOOD, 5);
    c.fillStyle = '#e8d49a'; c.fillRect(dx - dw / 2, F - dh, dw, dh);
    begin(9611); shape([[dx - dw / 2, F], [dx - dw / 2, F - dh], [dx + dw / 2 - 70, F - dh], [dx + dw / 2 - 70, F]], '#74271d', 5);
    begin(9612); shape([[dx - dw / 2 + 24, F - dh + 40], [dx + dw / 2 - 94, F - dh + 40], [dx + dw / 2 - 94, F - dh * 0.55], [dx - dw / 2 + 24, F - dh * 0.55]], null, 3, true, '#2c2028');
    begin(9613); blob(dx + dw / 2 - 88, F - dh * 0.48, 10, 10, BRASS, 3);
    let g = c.createLinearGradient(dx + dw / 2 - 70, 0, dx + dw / 2 + 260, 0); g.addColorStop(0, 'rgba(246,231,168,0.35)'); g.addColorStop(1, 'rgba(246,231,168,0)');
    c.save(); c.fillStyle = g; c.beginPath(); c.moveTo(dx + dw / 2 - 70, F); c.lineTo(dx + dw / 2, F); c.lineTo(dx + dw / 2 + 300, 1080); c.lineTo(dx + dw / 2 + 60, 1080); c.closePath(); c.fill(); c.restore();
    if (!o || o.lectern !== false) lectern();
  }
  // le pupitre du contrat : un lutrin de bois sombre, une bougie noire, l'encrier
  function lectern() {
    const c = G.ctx, F = ROOM.floor, lx = ROOM.lectern;
    let g;
    begin(9700); shape([[lx - 40, F + 30], [lx + 40, F + 30], [lx + 26, 780], [lx - 26, 780]], WOOD, 5);
    begin(9701); shape([[lx - 130, F + 46], [lx + 130, F + 46], [lx + 100, F + 22], [lx - 100, F + 22]], '#2c2028', 4);
    begin(9702); shape([[lx - 250, 790], [lx + 250, 790], [lx + 220, 740], [lx - 220, 740]], '#4a3530', 5);
    begin(9703); shape([[lx + 150, 742], [lx + 196, 742], [lx + 192, 712], [lx + 154, 712]], INK, 3); blob(lx + 173, 712, 23, 6, '#2c2a33', 3);
    begin(9704); shape([[lx - 214, 742], [lx - 186, 742], [lx - 186, 650], [lx - 214, 650]], '#2a2530', 3); line([[lx - 200, 650], [lx - 198, 636]], 2.5, INK, 0.3);
    begin(9705); blob(lx - 199, 624, 7, 13, '#f6d36a', 0); blob(lx - 199, 628, 4, 7, '#fff3c0', 0);
    g = c.createRadialGradient(lx - 199, 624, 4, lx - 199, 624, 150); g.addColorStop(0, 'rgba(255,214,120,0.45)'); g.addColorStop(1, 'rgba(255,214,120,0)'); c.fillStyle = g; c.fillRect(lx - 350, 474, 300, 300);
    // l'ampoule et sa lumière se balancent à l'écran : diable_ampoule, à part
  }
  // l'ampoule nue : le fil part du haut de l'image (pivot), l'ampoule au bout ; la lumière autour
  function bulb() {
    const c = G.ctx, x = 140, L = ROOM.bulb[2];
    let g = c.createRadialGradient(x, L + 30, 8, x, L + 30, 130); g.addColorStop(0, 'rgba(255,238,170,0.75)'); g.addColorStop(1, 'rgba(255,200,120,0)'); c.fillStyle = g; c.fillRect(x - 140, L - 110, 280, 280);
    begin(9800); line([[x, 0], [x + 1, L]], 3, INK, 0.3);
    begin(9801); shape([[x - 10, L], [x + 10, L], [x + 10, L + 16], [x - 10, L + 16]], '#7a7468', 3);
    begin(9802); blob(x, L + 36, 20, 24, '#fff1b8', 3.5); line([[x - 6, L + 30], [x, L + 40], [x + 6, L + 30]], 2, '#d9a531', 0.3);
  }
  // le contrat, grand, accroché à sa tringle : (x, y) = le milieu de la tringle ; sans le prix (l'écran l'écrit) ; signed : la signature rouge
  const CK = 1.5;
  function bigContract(signed) {
    const c = G.ctx; c.save(); c.translate(250, 40); c.scale(CK, CK); P.contract(0, 0, 1, { sign: signed ? 1 : 0, noPrice: 1 }); c.restore();
  }

  // ---------------------------------------------------------------- l'avis « Le pacte » (lieu_pacte, CombatScreen.MapScenes.cs)
  // Le jeu y écrit le compte rendu en quittant l'hôtel (EventHeader : titre de y 157 à 227, texte dès y 254, de x 920 à 1700 ; CONTINUER
  // au plus bas à y 760). Un grand parchemin pendu à sa tringle, comme le contrat, sur le papier peint de la chambre 145.
  const AVIS = { x0: 884, x1: 1742, y0: 140, y1: 700 };
  function avisSheet() {
    const c = G.ctx, { x0, x1, y0, y1 } = AVIS, mx = (x0 + x1) / 2, my = (y0 + y1) / 2;
    c.save(); c.globalAlpha = 0.5; c.filter = 'blur(16px)'; c.fillStyle = '#1a0a0c'; c.fillRect(x0 + 14, y0 + 22, x1 - x0, y1 - y0); c.restore();
    // le papier des autres lieux (scenekit.js, paperFill) : plus clair au centre, un peu bruni vers les bords
    const g = c.createRadialGradient(mx, my, 80, mx, my, Math.max(x1 - x0, y1 - y0) * 0.75); g.addColorStop(0, '#f5ecd6'); g.addColorStop(1, '#e3d4b6');
    begin(9900); shape([[x0 + 8, y0 + 6], [x1 - 8, y0 + 6], [x1 - 12, y1], [x0 + 12, y1]], g, 5);
    // un filet rouge, comme sur les actes, loin du texte (le jeu écrit de x 920 à 1700, le titre de y 157 à 227)
    begin(9902); shape([[x0 + 22, y0 + 18], [x1 - 22, y0 + 18], [x1 - 25, y1 - 22], [x0 + 25, y1 - 22]], null, 2, true, 'rgba(163,48,30,0.5)');
    // la tringle et ses deux bouts de laiton, le rouleau du bas
    begin(9903); shape([[x0 - 14, y0 - 14], [x1 + 14, y0 - 14], [x1 + 14, y0 + 12], [x0 - 14, y0 + 12]], '#7a4a30', 4);
    begin(9904); blob(x0 - 20, y0 - 1, 11, 17, BRASS, 3.5); blob(x1 + 20, y0 - 1, 11, 17, BRASS, 3.5);
    begin(9905); shape([[x0 + 2, y1 - 12], [x1 - 2, y1 - 12], [x1 - 2, y1 + 12], [x0 + 2, y1 + 12]], '#e3d6b4', 4);
    begin(9906); blob(x0 + 2, y1, 9, 12, '#cdbb92', 3); blob(x1 - 2, y1, 9, 12, '#cdbb92', 3);
  }

  // ---------------------------------------------------------------- l'export
  function png(w, h, fn) { const cv = CN.canvas(w, h), x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); const o = G.ctx; G.ctx = x; G.u = 1; G.lwk = 1; G.t = 0; G.boil = 0; try { fn(x); } finally { G.ctx = o; } return cv.toDataURL('image/png'); }
  const crop = (box, fn) => png(box[2], box[3], x => { x.translate(-box[0], -box[1]); fn(); });
  function pieces() {
    const r = {};
    r['diable_porte'] = crop(HALL.diable_porte, hallDoor);
    r['diable_lueur'] = crop(HALL.diable_lueur, hallGlow);
    r['diable_tete'] = crop(HALL.diable_tete, () => hallHead(false));
    r['diable_paupieres'] = crop(HALL.diable_paupieres, () => hallHead(true));
    r['diable_main_a'] = crop(HALL.diable_main_a, () => hallHand(0));
    r['diable_main_b'] = crop(HALL.diable_main_b, () => hallHand(1));
    r['diable_bulle'] = crop(HALL.diable_bulle, hallBubble);
    r['D:diable_chambre'] = png(1920, 1080, x => { x.drawImage(CN.paperImg, 0, 0, 1920, 1080); room(); });
    r['D:diable_chambre_avis'] = png(1920, 1080, x => { x.drawImage(CN.paperImg, 0, 0, 1920, 1080); room({ lectern: false }); avisSheet(); lectern(); });
    r['diable_ampoule'] = png(280, 420, () => bulb());
    r['diable_contrat'] = png(500, 560, () => bigContract(false));
    r['diable_contrat_signe'] = png(500, 560, () => bigContract(true));
    return r;
  }
  // un aperçu du hall : toutes les pièces à leur place, sur un fond transparent (le script colle le hall du jeu dessous)
  function hallSheet(beck) {
    return png(1920, 1080, () => { hallGlow(); hallDoor(); hallHead(false); hallHand(beck || 0); hallBubble(); });
  }
  window.PIECES = window.PIECES || {};
  window.PIECES.diable = { pieces, hallSheet, HALL, ROOM, HD, HEAD, HAND, BUBBLE, AVIS };
})();
