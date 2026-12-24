// La prison de Guantanamen (Loïc, 24 décembre : « la prison de quelque chose », un jeu de mots) : une carte postale du Paradis, ciel d'azur et
// palmier, et au milieu une cellule en forme de chapelle, deux mains jointes au fronton, menottées. Le grillage est coiffé d'auréoles en guise de
// barbelés. Un ange couvert d'yeux garde le mirador. Quatre boulets attendent au soleil, un par joueur : on clique le boulet de celui qui entre.
// La clé, à son clou, sur le mur : refuser (la case 9, « Refuser », dans le jeu). Les boulets sont tous pareils : le jeu range les joueurs par
// siège, pas par héros ; c'est le signe posé dessus qui dit à qui est le boulet, d'où la pièce centrée sur la boule.
window.SCENES = window.SCENES || {};
window.SCENES.lieu_prison = S => {
  const { C, K, P } = S, G = window.CARTE;
  const CHAUX = ['#fdf8ec', '#efe6d2'], OMBRE = '#8d93b4', FER = ['#565d68', '#c9d0d8', '#7d858f', '#3c424c'];
  // la feuille d'un compte rendu commence à x 884 : le palmier, la chapelle et le mirador se serrent à sa gauche (décalages de chaque groupe)
  const DP = -60, DC = -80, DM = -76, SX = 530, SY = 184;
  const BOULETS = [120, 312, 504, 696];
  const pousse = (x, dx, fn) => { x.save(); x.translate(dx, 0); fn(); x.restore(); };
  S.sansFiche();
  S.textes({
    name: 'La prison de Guantanamen', mode: 'Public', vocal: false,
    text: "Une cellule libre. Si l'un de vous y entre, chacun des autres reçoit 2 reliques et 2 cartes améliorées.",
    rules: "Il sort à l'étage suivant, ou quand la table prend la clé, marquée sur la carte. À égalité, le Chef tranche.",
    groupe: { de: 0, a: 3, titre: 'Qui entre en prison ?', texte: 'Il se bat depuis sa cellule, sans son jeu' },
    options: [{ label: 'Le Rat', text: '' }, { label: 'Le Crapaud', text: '' }, { label: 'Le Hibou', text: '' }, { label: 'Le Serpent', text: '' }],
    // la case 9 : « Refuser » (le jeu la trouve par son nom)
    more: [9, { label: 'Refuser', text: "Personne n'entre, personne ne gagne rien." }],
  });
  S.layout('objets');
  // un barreau rond, du fer
  const barreau = (x, r, xa, ya, xb, yb, w) => G.reflet(S, x, r, [[xa - w, ya], [xa + w, ya], [xb + w, yb], [xb - w, yb]], FER, [Math.min(xa, xb) - w, 0, Math.max(xa, xb) + w, 0], 2.6);
  // l'arche de la porte : du seuil au seuil, en ogive
  const ogive = (x0, x1, bas, epaule, pointe) => { const m = (x0 + x1) / 2, p = [[x0, bas], [x0, epaule]]; for (let i = 1; i <= 7; i++) { const t = i / 7; p.push([x0 + (m - x0) * Math.sin(t * Math.PI / 2) ** 1.25, epaule + (pointe - epaule) * Math.sin(t * Math.PI / 2)]); } for (let i = 6; i >= 0; i--) { const t = i / 7; p.push([x1 + (m - x1) * Math.sin(t * Math.PI / 2) ** 1.25, epaule + (pointe - epaule) * Math.sin(t * Math.PI / 2)]); } p.push([x1, bas]); return p; };

  S.decor((x, r) => {
    G.ciel(S, x, { ground: 716, seed: 71, heure: 'azur', sx: SX, sy: SY, loinX: 1800 });

    // ---------- le grillage du fond : poteaux, mailles, et par-dessus un rouleau d'auréoles
    const Y0 = 520, Y1 = 742;
    x.save(); x.beginPath(); x.rect(-20, Y0, 712, Y1 - Y0); x.clip(); x.globalAlpha = 0.5;
    for (let i = -8; i < 32; i++) { K.line(x, r, [[i * 30, Y0], [i * 30 + (Y1 - Y0) * 0.8, Y1]], 1.7, '#3d4a66', 0.6); K.line(x, r, [[i * 30, Y0], [i * 30 - (Y1 - Y0) * 0.8, Y1]], 1.7, '#3d4a66', 0.6); } x.restore();
    K.line(x, r, [[-20, Y0], [692, Y0 - 2]], 4.5, C.INK, 0.4); K.line(x, r, [[-20, Y0 - 1], [692, Y0 - 3]], 1.6, '#aab6cc', 0.4);
    [124, 636].forEach(px => { barreau(x, r, px, Y0 - 20, px, Y1 + 8, 6); });
    for (let i = 0; i < 22; i++) { const cx = -8 + i * 32.5, cy = 492 + Math.sin(i * 1.7) * 4; x.save(); x.translate(cx, cy); x.rotate(0.28 + 0.12 * Math.sin(i * 2.3)); K.ring(x, r, 0, 0, 23, 29, 16.5, 22.5, i % 2 ? '#f0c552' : '#ffe084', 2.6); x.restore(); }

    // ---------- le palmier de la carte postale
    pousse(x, DP, () => {
    P.ombre(x, 128, 838, 120, 16, 0.32, '#1c3464');
    const tronc = [[132, 836], [118, 740], [98, 640], [92, 548], [104, 452], [118, 452], [112, 548], [122, 638], [146, 738], [164, 836]];
    G.reflet(S, x, r, tronc, ['#6b4526', '#c08a52', '#8a5c34'], [90, 0, 160, 0], 4.5);
    P.dans(x, r, tronc, 0, () => { x.save(); x.globalAlpha = 0.5; for (let i = 0; i < 13; i++) { const yy = 476 + i * 29; K.line(x, r, [[80, yy - 5], [124, yy + 5], [176, yy - 3]], 2.4, C.INK, 0.8); } x.restore(); });
    [[-148, 26, 60], [-132, -40, 20], [-70, -92, -34], [18, -112, -56], [92, -76, -26], [138, -18, 26], [104, 62, 78], [-92, 78, 84]].forEach((f, i) => {
      const tx = 112, ty = 450, mx = tx + f[0] * 0.52, my = ty + f[2] - 34, ex = tx + f[0], ey = ty + f[1] + 26, dx = ex - tx, L = Math.abs(dx) || 1, s = dx < 0 ? -1 : 1;
      P.forme(x, r, [[tx, ty - 7], [mx - s * 8, my - 16], [ex - s * 26, ey - 34], [ex, ey], [ex - s * 34, ey - 6], [mx + s * 6, my + 18], [tx, ty + 9]], i % 2 ? '#7fb26a' : '#5f9a5c', '#2f6147', 3.8);
      K.line(x, r, [[tx, ty], [mx, my + 2], [ex - s * 10, ey - 10]], 1.8, C.INK, 0.4);
    });
    [[100, 466], [122, 470], [112, 482]].forEach(q => { P.forme(x, r, K.ellipsePts(q[0], q[1], 13, 13, 16), '#b88350', '#5b3a22', 3.2); K.blob(x, r, q[0] - 4, q[1] - 4, 2, 2, C.INK, 0); });

    });

    // ---------- le mirador, ses échelons, sa guérite
    pousse(x, DM, () => {
    P.ombre(x, 838, 836, 130, 16, 0.36, '#1c3464');
    [[776, 440, 748, 834], [894, 440, 924, 834]].forEach(q => G.reflet(S, x, r, [[q[0] - 7, q[1]], [q[0] + 7, q[1]], [q[2] + 8, q[3]], [q[2] - 8, q[3]]], G.BOIS, [Math.min(q[0], q[2]) - 8, 0, Math.max(q[0], q[2]) + 8, 0], 4));
    [[[770, 512], [906, 640]], [[902, 512], [762, 640]], [[762, 650], [914, 776]], [[912, 650], [754, 776]]].forEach(l => { K.line(x, r, l, 9, C.INK, 0.3); K.line(x, r, l, 4.5, '#8a6240', 0.3); });
    G.reflet(S, x, r, [[738, 428], [932, 426], [932, 448], [738, 450]], ['#c98f58', '#7a5230'], [0, 426, 0, 450], 4.5);
    // les ailes de l'ange dépassent des deux côtés : la guérite est trop petite pour lui
    [-1, 1].forEach(m => { P.forme(x, r, [[836 + m * 40, 366], [836 + m * 84, 300], [836 + m * 112, 312], [836 + m * 114, 352], [836 + m * 98, 396], [836 + m * 60, 408]], '#ffffff', '#cfd6ea', 4); [0, 1].forEach(i => K.line(x, r, [[836 + m * (84 + i * 14), 338 + i * 4], [836 + m * (80 + i * 14), 386 - i * 6]], 2, C.INK, 0.4)); });
    // l'ombre de la guérite, derrière l'ange
    P.forme(x, r, [[764, 262], [906, 262], [906, 428], [764, 428]], '#3f5a8c', '#26365f', 3);

    });

    // ---------- la cellule : une chapelle passée à la chaux
    pousse(x, DC, () => {
    P.ombre(x, 470, 836, 292, 26, 0.42, '#1c3464');
    const mur = [[262, 400], [676, 400], [684, 832], [254, 832]];
    P.forme(x, r, mur, CHAUX[0], CHAUX[1], 6);
    P.dans(x, r, mur, 0, () => {
      // l'ombre du toit, le côté loin du soleil, quelques coups de badigeon, le bas sali
      P.brume(x, 400, 452, P.tri(OMBRE), 0.6, 0); const g = x.createLinearGradient(250, 0, 420, 0); g.addColorStop(0, 'rgba(110,120,165,0.42)'); g.addColorStop(1, 'rgba(110,120,165,0)'); x.fillStyle = g; x.fillRect(240, 396, 200, 440);
      P.brume(x, 760, 834, '120,110,120', 0, 0.45);
      x.save(); x.globalAlpha = 0.3; [[286, 470, 40], [612, 446, 44], [596, 742, 60], [272, 760, 36], [640, 780, 30]].forEach(q => { K.line(x, r, [[q[0], q[1]], [q[0] + q[2], q[1] - 2]], 2, C.STONE2, 0.6); K.line(x, r, [[q[0] + 8, q[1] + 10], [q[0] + q[2] - 6, q[1] + 9]], 2, C.STONE2, 0.6); }); x.restore();
    });
    // l'intérieur, sombre ; un rai par la lucarne, un lit, sa couverture rayée, un seau
    const porte = ogive(362, 560, 832, 566, 452);
    P.forme(x, r, porte, '#3a3658', '#1b1a30', 5);
    P.dans(x, r, porte, 0, () => {
      P.forme(x, r, [[362, 806], [560, 806], [566, 840], [356, 840]], '#4c4668', '#2a2746', 3);
      P.rayon(x, [[440, 540], [482, 540], [540, 812], [420, 812]], '214,232,255', 0.34, 8, [460, 540, 470, 830]);
      S.box(x, r, 436, 512, 486, 560, '#bfe2f2', 3.5); [452, 469].forEach(xx => K.line(x, r, [[xx, 512], [xx, 560]], 4, C.INK, 0.2));
      // le lit de camp : deux pieds, un matelas, la couverture rayée comme un pyjama, l'oreiller
      [398, 540].forEach(xx => K.line(x, r, [[xx, 760], [xx, 812]], 6, C.INK, 0.2));
      P.forme(x, r, [[384, 734], [570, 734], [570, 764], [384, 764]], '#d8cdb8', '#8f86a0', 4);
      const couv = [[436, 724], [572, 724], [572, 786], [440, 784]]; P.forme(x, r, couv, '#f6efdc', '#b7abb8', 4); P.dans(x, r, couv, 0, () => [452, 474, 496, 518, 540, 562].forEach(xx => K.line(x, r, [[xx, 720], [xx + 2, 790]], 8, '#2a2840', 0.4))); K.shape(x, r, couv, null, 4);
      P.forme(x, r, [[384, 716], [428, 712], [432, 736], [382, 738]], '#ffffff', '#b9b2cc', 3.5);
      G.reflet(S, x, r, [[372, 786], [404, 786], [400, 822], [376, 822]], G.METAL, [372, 0, 404, 0], 3); K.line(x, r, [[372, 786], [388, 768], [404, 786]], 2.4, C.INK, 0.4);
    });
    // l'encadrement de pierre, claire du côté du soleil
    { const de = ogive(340, 582, 832, 560, 424), dd = ogive(362, 560, 832, 566, 452); x.save(); K.wobblyPath(x, de, K.rnd(5), 1.6, true); K.wobblyPath(x, dd, K.rnd(6), 1.6, true, true); const g = x.createLinearGradient(340, 0, 582, 0); g.addColorStop(0, '#c9b38c'); g.addColorStop(0.6, '#f0dcae'); g.addColorStop(1, '#e2c68c'); x.fillStyle = g; x.fill('evenodd'); x.restore();
      K.shape(x, r, de, null, 5); K.shape(x, r, dd, null, 4);
      x.save(); x.globalAlpha = 0.7; [[340, 640, 362, 640], [340, 724, 362, 726], [560, 640, 582, 640], [560, 724, 582, 722], [352, 516, 374, 528], [570, 516, 548, 528], [402, 450, 416, 474], [520, 450, 506, 474]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 2.2, C.INK, 0.3)); x.restore(); }
    // le toit en fronton, ses tuiles, et sa petite auréole au faîte
    const front = [[234, 408], [468, 268], [704, 408]];
    P.portee(x, c => { c.beginPath(); front.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.fill(); }, 4, 14, 8, 0.22, '#1c3464');
    P.forme(x, r, front, '#fdf8ec', '#e2d6c0', 5);
    [[[222, 414], [468, 262], [468, 244], [204, 408]], [[716, 414], [468, 262], [468, 244], [734, 408]]].forEach((p, i) => P.forme(x, r, p, i ? '#d8563c' : '#b8402c', i ? '#b8402c' : '#8e2f24', 4.5));
    K.ring(x, r, 468, 218, 38, 12, 27, 6.5, C.YELLOW, 3);
    // l'emblème : deux mains jointes, menottées (« amen »)
    P.forme(x, r, K.ellipsePts(468, 352, 47, 47, 30), '#4a7cbc', '#28508f', 0);
    P.dans(x, r, K.ellipsePts(468, 352, 47, 47, 30), 0, () => {
      // les avant-bras écartés, les manches rouges, les paumes l'une contre l'autre, un bracelet à chaque poignet, la chaîne entre les deux
      [-1, 1].forEach(m => { P.forme(x, r, [[468 + m * 14, 376], [468 + m * 26, 368], [468 + m * 52, 398], [468 + m * 34, 410]], '#d8563c', '#9c3122', 3);
        P.forme(x, r, [[468, 366], [468 + m * 10, 377], [468 + m * 24, 366], [468 + m * 17, 346], [468 + m * 7, 314], [468 + m, 312]], '#f8d8b8', '#d8a080', 3);
        K.line(x, r, [[468 + m * 9, 352], [468 + m * 5, 332]], 1.8, C.INK, 0.2);
        K.line(x, r, [[468 + m * 9, 379], [468 + m * 27, 367]], 9.5, C.INK, 0.2); K.line(x, r, [[468 + m * 9.5, 378.5], [468 + m * 26, 367.5]], 4.6, '#eef2f6', 0.2); });
      K.line(x, r, [[460, 382], [464, 390], [472, 390], [476, 382]], 6.5, C.INK, 0.2); K.line(x, r, [[460, 382], [464, 390], [472, 390], [476, 382]], 2.4, '#eef2f6', 0.2);
    });
    K.shape(x, r, K.ellipsePts(468, 352, 47, 47, 30), null, 4.5);

    // la grille, grande ouverte contre le mur : elle attend
    const g0 = [362, 574], g1 = [290, 536], bas0 = 830, bas1 = 862;
    x.save(); x.globalAlpha = 0.28; P.forme(x, r, [[300, 556], [352, 584], [352, 834], [300, 840]], '#56608c', null, 0); x.restore();
    [0, 0.25, 0.5, 0.75, 1].forEach(t => barreau(x, r, g0[0] + (g1[0] - g0[0]) * t, g0[1] + (g1[1] - g0[1]) * t, g0[0] + (g1[0] - g0[0]) * t, bas0 + (bas1 - bas0) * t, t === 0 || t === 1 ? 5.5 : 4));
    [[g0[1] + 2, g1[1] + 2], [700, 700], [bas0 - 8, bas1 - 8]].forEach(q => { K.line(x, r, [[g0[0] + 3, q[0]], [g1[0] - 3, q[1]]], 12, C.INK, 0.3); K.line(x, r, [[g0[0] + 3, q[0]], [g1[0] - 3, q[1]]], 6, '#8a929c', 0.3); });
    G.reflet(S, x, r, [[286, 684], [312, 684], [312, 722], [286, 722]], G.OR, [286, 684, 312, 722], 3.2); K.blob(x, r, 299, 698, 3.6, 4.6, C.INK, 0); K.line(x, r, [[299, 700], [299, 711]], 3, C.INK, 0.1);

    });

    // l'ombre des boulets, sur le nuage devant le seuil
    BOULETS.forEach(cx => P.ombre(x, cx + 16, 962, 86, 13, 0.42, '#1c3464'));
    G.lumiere(S, x, { cx: 400, cy: 600, r: 900, force: 0.18, vignette: 0.28 });
    S.support(x, r, 'feuille');
  });

  // ---------- l'ange du mirador : il regarde partout ; ses yeux clignent tous ensemble
  const garde = (k, ouvert) => S.piece('garde_' + k, 752 + DM, 226, 176, 210, (x, r) => { x.translate(DM, 0);
    x.save(); x.beginPath(); x.rect(752, 226, 176, 202); x.clip();
    G.ange(S, x, r, 836, 346, 0.86, { noWings: true, robe: 150, open: ouvert }); x.restore();
    // la rambarde devant lui
    K.line(x, r, [[758, 398], [914, 396]], 9, C.INK, 0.3); K.line(x, r, [[758, 397], [914, 395]], 4.5, '#a8744a', 0.3); [776, 806, 866, 896].forEach(xx => { K.line(x, r, [[xx, 398], [xx, 430]], 7, C.INK, 0.2); K.line(x, r, [[xx, 398], [xx, 430]], 3, '#a8744a', 0.2); });
  });
  const go = garde(0, 1), gm = garde(1, 0.4), gf = garde(2, 0);
  S.calque({ frames: [go, gm, gf, gm, go], durees: [3.6, 0.07, 0.12, 0.07, 1.7], sons: ['', 'paupiere', '', '', ''], volume: 0.12 });
  // le toit de la guérite passe devant lui
  const toit = S.piece('toit', 716 + DM, 176, 240, 110, (x, r) => { x.translate(DM, 0);
    [[764, 262], [906, 262]].forEach(q => G.reflet(S, x, r, [[q[0] - 6, 256], [q[0] + 6, 256], [q[0] + 6, 284], [q[0] - 6, 284]], G.BOIS, [q[0] - 6, 0, q[0] + 6, 0], 3.4));
    P.forme(x, r, [[726, 268], [835, 188], [946, 268]], '#d8563c', '#8e2f24', 5);
    P.dans(x, r, [[726, 268], [835, 188], [946, 268]], 0, () => { x.save(); x.globalAlpha = 0.4; [212, 236, 256].forEach((yy, i) => { for (let k = -5; k <= 5; k++) K.line(x, r, [[835 + k * 22 + (i % 2) * 11 - 9, yy], [835 + k * 22 + (i % 2) * 11, yy + 7], [835 + k * 22 + (i % 2) * 11 + 9, yy]], 2, C.INK, 0.3); }); x.restore(); });
  });
  S.calque({ frames: [toit], durees: [] });

  // ---------- quatre boulets, un par joueur
  BOULETS.forEach((cx, i) => {
    const cy = 908, boulet = S.piece('boulet_' + i, cx - 108, cy - 66, 216, 132, (x, r) => {
      // la chaîne part derrière la boule et se couche dans le nuage, jusqu'à son anneau ouvert
      [[60, 20, 1.0], [75, 31, 0.25]].forEach(q => { x.save(); x.translate(cx + q[0], cy + q[1]); x.rotate(q[2]); K.line(x, r, K.ellipsePts(0, 0, 10, 6.5, 16).concat([[10, 0]]), 8, C.INK, 0.1); K.line(x, r, K.ellipsePts(0, 0, 10, 6.5, 16).concat([[10, 0]]), 3.4, '#c9d0d8', 0.1); x.restore(); });
      x.save(); x.translate(cx + 91, cy + 34); [[10.5, C.INK], [5, '#c9d0d8']].forEach(q => K.line(x, r, [[-9, -2], [-4, -13], [7, -13], [13, -3], [11, 9], [1, 15], [-8, 10]], q[0], q[1], 0.2)); x.restore();
      // la boule : un fer sombre, une lune de reflet
      const boule = K.ellipsePts(cx, cy, 52, 51, 34);
      K.wobblyPath(x, boule, r, 1.8, true); const g = x.createRadialGradient(cx - 18, cy - 22, 4, cx, cy, 60); g.addColorStop(0, '#8d97a8'); g.addColorStop(0.35, '#4c5262'); g.addColorStop(1, '#1f1e2c'); x.fillStyle = g; x.fill(); x.lineWidth = 5; x.lineJoin = 'round'; x.strokeStyle = C.INK; x.stroke();
      const re = []; for (let k = 0; k <= 8; k++) { const a = Math.PI * (1.08 + 0.42 * k / 8); re.push([cx + Math.cos(a) * 40, cy + Math.sin(a) * 39]); } K.line(x, r, re, 4.5, '#dfe5ec', 0.3);
      G.reflet(S, x, r, [[cx + 34, cy - 14], [cx + 52, cy - 12], [cx + 52, cy + 12], [cx + 36, cy + 12]], FER, [cx + 34, 0, cx + 54, 0], 3);
    });
    S.objet({ option: i, piece: boulet, son: 'chaine', bob: 0, phase: i * 0.8 });
  });
  // la clé à son clou, sur le mur : refuser, on la laisse là
  const cle = S.piece('cle', 584 + DC, 486, 96, 220, (x, r) => { x.translate(DC, 0);
    x.save(); x.globalAlpha = 0.3; x.filter = 'blur(5px)'; K.ring(x, K.rnd(3), 640, 574, 25, 27, 11, 13, '#3a4470', 0); K.line(x, K.rnd(3), [[640, 598], [640, 688]], 12, '#3a4470', 0); x.restore();
    G.reflet(S, x, r, [[625, 594], [639, 594], [638, 686], [626, 686]], G.OR, [624, 0, 640, 0], 4);
    G.reflet(S, x, r, [[637, 640], [657, 640], [657, 652], [637, 652]], G.OR, [0, 640, 0, 652], 3.4); G.reflet(S, x, r, [[637, 662], [663, 662], [663, 677], [637, 677]], G.OR, [0, 662, 0, 677], 3.4);
    G.reflet(S, x, r, [[620, 604], [644, 604], [643, 613], [621, 613]], G.OR, [620, 0, 644, 0], 3);
    { K.wobblyPath(x, K.ellipsePts(632, 566, 29, 30, 30), r, 1.6, true); K.wobblyPath(x, K.ellipsePts(632, 564, 13, 14, 22), r, 1.2, true, true); const g = x.createLinearGradient(604, 536, 660, 596); g.addColorStop(0, '#fff0a6'); g.addColorStop(0.5, '#f0c552'); g.addColorStop(1, '#a87a22'); x.fillStyle = g; x.fill('evenodd'); x.lineWidth = 4.4; x.lineJoin = 'round'; x.strokeStyle = C.INK; x.stroke(); }
    // le clou, et l'étiquette rayée au bout de sa ficelle
    K.line(x, r, [[628, 552], [640, 545]], 9, C.INK, 0.1); G.reflet(S, x, r, K.ellipsePts(642, 544, 7.5, 7.5, 14), G.METAL, [635, 537, 650, 552], 3);
    K.line(x, r, [[616, 588], [606, 604], [604, 618]], 2.6, C.INK, 0.4); K.shape(x, r, [[592, 618], [617, 620], [615, 652], [590, 649]], '#f6efdc', 3.4); [627, 636, 645].forEach(yy => K.line(x, r, [[593, yy], [613, yy + 1]], 3.4, C.INK, 0.2));
  });
  S.objet({ option: 9, piece: cle, son: 'cles', bob: 0 });
  S.halo(632 + DC, 590, 110, { c: 'or', min: 0.3, T: 2.6 });
  G.vie(S, { sx: SX, sy: SY, ground: 716 });
  S.bruit('chaine', 9, 0.1, 2); S.bruit('vent', 13, 0.1, 5);
};
