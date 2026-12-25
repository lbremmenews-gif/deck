// ACTES 2 À 4 : le monde fou du jeu, le traître à l'œuvre, le duel de regards, le tribunal.
(function () {
  const TR = window.TR, CN = window.CN, C = CN.col, G = CN.G, E = CN.E, D = TR.D, H = TR.H, L = TR.L, INK = C.INK, { clamp, lerp, seg, kf, hash, TAU, mixc } = CN; const { scene, devise, slam, pose, COUL, ORDRE } = TR;
  // ================================================================ ACTE 2 (58 à 110) : des ordres de plus en plus idiots, tous vrais
  // deja : la bande est restée du plan d'avant, le premier mot tombe avec la coupe ; pas : 6,25 images (un quart de temps) pour les phrases longues, 12,5 pour les courtes
  const ordre = (a, b, mots, ta, o) => { o = o || {}; TR.calque({ a, b, dessine: (c, q) => devise(c, mots, o.y || 940, q.f, o.deja ? 1 : 4, o.pas || 6.25, ta || 150, 0, undefined, o.deja) }); }, SUITE = { deja: 1 }, SUITE2 = { deja: 1, pas: 12.5 };
  // 58 à 68 : le deck
  scene(58, 61, 'paquet', 8, { coups: [[18, 8]] }); ordre(58, 61, L(['BUILD', 'YOUR DECK.'], ['CONSTRUIS', 'TON DECK.']));
  scene(61, 64, 'enclume', [[0, 14], [25, 26], [75, 76]], { y: 590, z: 1.1, coups: [[0, 10], [25, 12]] }); ordre(61, 64, L(['UPGRADE', 'IT.'], ['AMÉLIORE', 'TOUT.']), 150, SUITE2);
  scene(64, 68, 'manchot2', 20, { coups: [[50, 14]] }); ordre(64, 68, L(['GAMBLE', 'IT ALL.'], ['MISE', 'TOUT.']), 150, SUITE2);
  // 68 à 85 : les mini-jeux, joués pour de vrai. Le tricycle : le chariot, le virage, les jumelles au temps 71, la vague de soupe au temps 74
  scene(68, 76, 'tricycle', [[0, 12], [50, 120], [55, 135], [56, 146], [66, 163], [75, 178], [115, 234], [138, 268], [150, 281], [200, 329]], { coups: [[75, 8], [150, 16]] });
  ordre(68, 72.2, L(['SURVIVE', 'THE MINI-GAMES.'], ['SURVIS', 'AUX MINI-JEUX.']), L(118, 130), { y: 150 }); ordre(73, 76, L(['OUTRUN', 'THE SOUP.'], ['SÈME', 'LA SOUPE.']));
  scene(76, 80, 'zone51', 14, { coups: [[50, 10]] }); ordre(76, 80, L(['DRESS', 'AS A CACTUS.'], ['DÉGUISE-TOI', 'EN CACTUS.']), L(150, 130), SUITE2);
  scene(80, 83, 'pape', 6, { coups: [[25, 12]] }); ordre(80, 83, L(['UNMASK', 'THE POPE.'], ['DÉMASQUE', 'LE PAPE.']), 150, SUITE);
  scene(83, 84, 'cube', 74, { coups: [[0, 10]] }); scene(84, 85, 'bois', 28, { coups: [[2, 16]] });
  // 85 à 98 : trois événements du jeu, joués par nos héros dans leurs vrais décors
  const gag = (a, b, nom, fn) => TR.plan({ a, b, nom, dessine: (c, q) => { fn(c, q.f); D.grain(c, 0.5); } });
  gag(85, 90, 'backrooms', TR.gagCouloir); ordre(85, 89, L(['GET', 'LOST.'], ['VA', 'TE PERDRE.']), 150, { pas: 12.5 });
  gag(90, 94, 'pilule', TR.gagPilule); ordre(90, 93, L(['PICK', 'A PILL.'], ['CHOISIS', 'TA PILULE.']));
  gag(94, 98, 'ile', TR.gagIle); ordre(94, 98, L(['ASK', 'NO QUESTIONS.'], ['NE POSE', 'PAS DE QUESTIONS.']), L(140, 108));
  // 98 à 103 : cinq événements, un par temps ; la phrase tombe en deux temps, un mot par demi-temps
  ['lune', 'loch', 'reptiliens', 'pyramides', 'pigeons'].forEach((n, i) => scene(98 + i, 99 + i, 'evt_' + n, 6, { coups: [[0, 13]] }));
  TR.calque({ a: 98, b: 103, dessine: (c, q) => devise(c, L(['EVERY', 'CONSPIRACY', 'IS', 'TRUE.'], ['TOUS', 'LES COMPLOTS', 'SONT', 'VRAIS.']), 940, q.f, 1, 12.5, L(138, 112), 0, undefined, 1) });
  scene(103, 106, 'soucoupe', [[0, 14], [75, 100]]); ordre(103, 106, L(['GET', 'ABDUCTED.'], ['FAIS-TOI', 'ENLEVER.']), 150, SUITE);
  scene(106, 110, 'main2', [[0, 12], [24, 36], [25, 43], [99, 117]], { coups: [[25, 28]] }); ordre(106, 110, L(['HIGH-FIVE', 'GOD.'], ['TAPES-EN CINQ', 'À DIEU.']), L(150, 130), SUITE2);
  // ================================================================ ACTE 3 (110 à 126) : quelqu'un, à cette table…
  // la mâchoire du jeu : elle s'ouvre, dit sa phrase le temps de la lire (un battement de cœur par temps), et claque
  // dans la prise, la phrase s'écarte jusqu'à sortir du cadre : on l'efface (une bande de noir voisine par-dessus) et on la repose, plus petite et tenue plus longtemps
  // en anglais, on corrige aussi la liste de la carte (« à 1 steps », « to the pas 3 » : traduction oubliée dans le jeu)
  TR.retouches.gueule2 = (img, n) => {
    const cv = CN.canvas(1920, 1080), x = cv.getContext('2d'); x.drawImage(img, 0, 0);
    if (n > 16 && n < 170) { x.drawImage(img, 0, 420, 1920, 62, 0, 484, 1920, 62); x.drawImage(img, 0, 420, 1920, 62, 0, 546, 1920, 62); }
    if (!TR.fr) [[857, 3, 5, 176], [916, 4, 4, 174], [975, 1, 3, 0], [1035, 2, 2, 0]].forEach(q => { if (n < q[3]) return; const y = q[0]; TR.efface(x, img, 1086, y - 23, 548, 47, y + 26, y + 26, 8); x.textAlign = 'left'; x.textBaseline = 'alphabetic'; x.fillStyle = '#1c1319'; x.font = '37px SerifB'; x.fillText(q[1] + (q[1] > 1 ? ' steps' : ' step'), 1096, y + 12); x.fillStyle = '#62544a'; x.font = 'italic 31px "DejaVu Serif"'; x.fillText('The Toad, step ' + q[2], 1290, y + 11); });
    return cv; };
  scene(110, 115, 'gueule2', [[0, 17], [13, 30], [114, 167], [115, 174], [119, 178], [125, 178]], { coups: [[0, 18], [25, 7], [50, 8], [75, 9], [100, 10], [119, 24]] });
  TR.calque({ a: 110, b: 115, dessine: (c, q) => { const f = q.f; if (f >= 115) return; c.save(); c.globalAlpha = seg(f, -2, 3); TR.lettres(L('Something horrible is about to happen', "Quelque chose d'horrible va se passer"), 960, 547, L(92, 92), { police: 'MelTexte', trait: 0, col: '#f1e4c2', esp: 1 + f * 0.07 }); c.restore(); } });
  TR.plan({ a: 115, b: 118, nom: 'la marque', dessine: (c, q) => { TR.marque(c, q.f); D.grain(c, 0.5); } });
  TR.calque({ a: 115, b: 118.68, dessine: (c, q) => devise(c, [L('BECAUSE ONE OF YOU', "PARCE QUE L'UN DE VOUS")], 945, q.f, 3, 10, L(140, 122), 0, 92) });
  scene(118, 120, 'crimea', [[0, 11], [8, 19], [50, 48]], { coups: [[8, 14], [36, 8]] });
  scene(120, 122.08, 'crimea', 80, { coups: [[18, 10], [27, 10], [36, 12], [50, 26]] }); scene(122.08, 126, 'crimeb', 32, { coups: [[-2, 26], [48, 16]] });
  TR.calque({ a: 120, b: 126, dessine: (c, q) => devise(c, L(['WORKS', 'FOR THE BOSS.'], ['TRAVAILLE', 'POUR LE BOSS.']), 945, q.f, 10, 14, 140) });
  // ---------------------------------------------------------------- 126 à 134 : le duel de regards, façon western. o.zoom 0..1 : on ouvre le cadre du Crapaud (pour le retour en arrière)
  const ARR = [-3, 9, 22, 34];
  const REG = { rat: [[0, 0], [49, 0], [52, 0.9], [74, 0.9], [77, -0.9], [92, -0.9], [95, 0.2], [136, 0.2], [139, 0.3]], crapaud: [[0, 0], [55, 0], [58, -0.9], [80, -0.9], [83, 0.9], [92, 0.9], [95, 0], [200, 0]], hibou: [[0, 0], [61, 0], [64, 0.9], [86, 0.9], [89, -0.9], [97, -0.9], [100, 0], [200, 0]], serpent: [[0, 0.2], [67, 0.2], [70, -0.9], [92, -0.9], [95, 0.3], [146, 0.3], [149, -0.8], [162, -0.8], [165, 0.6], [200, 0.6]] };
  TR.duel = (c, f, o) => {
    o = o || {}; const z = o.zoom || 0, z1 = clamp(z / 1.66, 0, 1), hs = [270, 270, 270, 270].map((h, i) => Math.max(0, i === 1 ? lerp(h, 760, z) : lerp(h, 107, z))); // à 1,66 le cadre du Crapaud prend tout l'écran
    let y = 0; const [bx, by] = TR.sec(f, 14, 8, 1);
    ORDRE.forEach((n, i) => {
      const y0 = y, h = hs[i], yc = y0 + h / 2; y += h; const e = seg(f, ARR[i], ARR[i] + 9); if (e <= 0) return; const sg = i % 2 ? 1 : -1, dx = sg * 2100 * (1 - E.back(e)), [sx, sy] = TR.sec(f - ARR[i] - 6, 12, 8, i + 2); const pli = 9;
      D.clip(c, [[-20, y0 - pli * sg], [1940, y0 + pli * sg], [1940, y0 + h - pli * sg], [-20, y0 + h + pli * sg]], () => {
        c.save(); c.translate(dx + sx, sy); D.rayons(c, 700, yc, 20, COUL[n][0], COUL[n][1], i + f * 0.0025, 2600); const bas = f >= 137, lx = kf(f, REG[n]), ly = n === 'serpent' ? (f > 146 ? -0.9 : 0) : bas ? (n === 'crapaud' && f >= 170 ? kf(f, [[170, 1], [174, 0]]) : kf(f, [[137, 0], [141, 1]])) : 0;
        const cl = { rat: f > 104 && f < 108, crapaud: f > 116 && f < 120, hibou: (f > 128 && f < 132) || (f > 72 && f < 76), serpent: f > 152 && f < 156 }[n] ? 1 : 0, p = { lx, ly, cligne: cl, souffle: f * 0.09 + i, h: 0.2 * Math.sin(f * 0.1), sourire: 0.5 };
        if (n === 'rat') pose(c, n, 470, yc + 122, 1.22, Object.assign(p, { lourd: 0.34 })); else if (n === 'crapaud') { const s = lerp(0.98, 1.12, z1); pose(c, n, lerp(700, 960, z1), yc + lerp(261, 170, z1), s, Object.assign(p, { lourd: f >= 170 ? 0.26 : 0.1, bas: f >= 170 ? 0.3 : 0, sourire: f >= 170 || z ? 0.95 : 0.2, dents: z1 * 0.55 })); } else if (n === 'hibou') pose(c, n, 660, yc + 42, 0.92, Object.assign(p, { lourd: 0.2 })); else pose(c, n, 420, yc + 51, 1.5, Object.assign(p, { lourd: f > 146 ? 0.05 : 0.3, langue: 0, corps: null, pupille: f > 146 ? 0.7 : 1 }));
        // la goutte de sueur du Serpent
        if (n === 'serpent' && f > 150) { const g = seg(f, 150, 196), Y = yc - 96 + 190 * E.in2(g); c.save(); c.translate(870, Y); H.forme(c, [[0, -44, 1], [26, 6], [0, 34], [-26, 6]], '#bfe0e6', 9); c.restore(); }
        c.restore(); });
      c.strokeStyle = INK; c.lineWidth = 20; if (i && e > 0.2) { c.beginPath(); c.moveTo(-20, y0 - pli * sg); c.lineTo(1940, y0 + pli * sg); c.stroke(); }
    });
    if (!z) { const T = (s, i, f0, ta, col) => slam(s, 1500, 135 + 270 * i, ta, f, f0, { rot: -0.03, col: col || C.CREAM, fort: 10 }); const non = L('NOT ME.', 'PAS MOI.'); T(non, 0, 100, 176); T(non, 1, 112, 176); T(non, 2, 125, 176); T(L('…WHAT?', '…QUOI ?'), 3, 157, 200, C.RED); }
  };
  TR.plan({ a: 126, b: 134, nom: 'duel', dessine: (c, q) => { c.fillStyle = D.NOIR; c.fillRect(0, 0, 1920, 1080); TR.duel(c, q.f); D.grain(c, 0.5); } });
  // ================================================================ ACTE 4 (134 à 150) : le tribunal
  scene(134, 136.48, 'tribunal2', 30, { y: 520, z: 1.04 }); TR.plan({ a: 136.48, b: 139, nom: 'trois doigts', dessine: (c, q) => { TR.accuse(c, q.f); D.grain(c, 0.5); } }); scene(139, 141.76, 'accuse2', 36, { coups: [[44, 8]] });
  TR.plan({ a: 141.76, b: 142, nom: 'le tampon tombe', prises: q => [['accuse2', 105 + q.f]], dessine: (c, q) => { TR.jeu(c, 'accuse2', 105 + q.f, {}); TR.tampon(c, q.f / 6); } });
  scene(142, 144, 'verdict3', 0, { coups: [[0, 30]] });
  TR.calque({ a: 134, b: 141.76, dessine: (c, q) => { const m = L(['TALK.', 'ACCUSE.', 'VOTE.'], ['PARLEZ.', 'ACCUSEZ.', 'VOTEZ.']), i = q.f < 62 ? 0 : q.f < 125 ? 1 : 2; devise(c, [m[i]], 945, q.f - [0, 62, 125][i] + 6, 8, 10, 170, 0); } });
  // 144 à 148 : le Serpent, pas étonné. Il laisse passer un silence, puis parle.
  TR.plan({ a: 144, b: 148, nom: 'serpent innocent', dessine: (c, q) => { const f = q.f; D.rayons(c, 640, 560, 16, COUL.serpent[0], COUL.serpent[1], 0.2 + f * 0.003, 2400); pose(c, 'serpent', 470, 640, 1.12, { souffle: f * 0.1, corps: TR.corps(f * 0.06), sourire: 0.1, langue: 0, lourd: 0.5, lx: kf(f, [[0, 0.7], [9, 0.7], [12, -0.6], [19, -0.6], [23, 0]]), cligne: (f > 4 && f < 10) || (f > 38 && f < 44) || (f > 82 && f < 87) ? 1 : 0, tete: 0.04 * Math.sin(f * 0.07) });
    slam(L('TOLD', 'JE VOUS'), L(1420, 1460), 330, L(300, 190), f, 25, { rot: -0.035, col: C.CREAM, fort: 14 }); slam(L('YOU.', "L'AVAIS DIT."), L(1420, 1460), L(610, 560), L(300, 148), f, 31.25, { rot: -0.035, col: C.RED, fort: 14 }); D.grain(c, 0.5); } });
  // 148 à 150 : on rallume le noir
  const PX = [390, 770, 1150, 1530]; TR.PX = PX;
  TR.plan({ a: 148, b: 150, nom: 'alors qui', dessine: (c, q) => { const f = q.f; c.fillStyle = D.NOIR; c.fillRect(0, 0, 1920, 1080); PX.forEach((X, i) => D.yeux(c, X, 790, { k: 1.3, open: f < 3 ? 0.05 : i === 1 && f > 28 ? 0.05 : 1, lx: i === 1 ? 0 : kf(f, [[0, 0], [12, 0], [15, i ? -0.9 : 0.9], [24, i ? -0.9 : 0.9], [27, i ? 0.8 : -0.6]]), ly: 0 })); TR.lettres(L('THEN WHO?', 'ALORS QUI ?'), 960, 330, 230, { police: 'MelTexte', trait: 0, k: lerp(1.5, 1, E.out4(seg(f, 0, 7))) }); } });
})();
