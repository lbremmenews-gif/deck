// 2. « Trouve le traître » : quatre joueurs, dix secondes, trois indices, puis la bande se rembobine et les montre. Une série : chaque numéro change de coupable et d'indices (NUMEROS, en bas).
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, L = V.L, INK = C.INK, { clamp, lerp, seg, kf, mixc } = CN; const COUL = TR.COUL;
  const ORD = ['rat', 'crapaud', 'hibou', 'serpent'], CEL = { rat: [22, 366], crapaud: [550, 366], hibou: [22, 978], serpent: [550, 978] }, LC = 508, HC = 600, MONTRE = [540, 972], T0 = 50, T1 = T0 + 600;
  const centre = n => [CEL[n][0] + LC / 2, CEL[n][1] + HC * 0.5];
  // la mouche : elle passe devant chacun, tout le monde la suit des yeux, le Crapaud la gobe
  const MX = [[84, -60], [128, 210], [150, 330], [172, 250], [200, 470], [224, 690], [238, 700]], MY = [[84, 470], [128, 640], [150, 520], [172, 600], [200, 540], [224, 640], [238, 660]], GOBE = 238;
  const mouche = t => [kf(t, MX) + 14 * Math.sin(t * 0.31), kf(t, MY) + 16 * Math.sin(t * 0.43)];
  // qui regarde quoi, et quand : [image, cible]. « toi » : droit dans l'écran.
  const REGARDS = { rat: [[0, 'toi'], [58, 'montre'], [92, 'mouche'], [258, 'crapaud'], [372, 'serpent'], [474, 'toi'], [500, 'hibou'], [536, 'montre']], crapaud: [[0, 'toi'], [55, 'montre'], [100, 'mouche'], [246, 'toi'], [340, 'rat'], [380, 'serpent'], [480, 'toi'], [541, 'montre']], hibou: [[0, 'toi'], [62, 'montre'], [104, 'mouche'], [264, 'crapaud'], [386, 'serpent'], [478, 'rat'], [538, 'montre']], serpent: [[0, 'toi'], [60, 'montre'], [110, 'mouche'], [262, 'crapaud'], [366, 'rat'], [386, 'crapaud'], [402, 'hibou'], [420, 'toi'], [500, 'crapaud'], [546, 'montre']] };
  const CLIGNE = { rat: [72, 304, 434], crapaud: [84, 328, 441], hibou: [66, 312, 448], serpent: [94, 344, 455] };
  const vise = (n, cible, t) => { if (cible === 'toi') return [0, 0]; const p = cible === 'mouche' ? mouche(t) : cible === 'montre' ? MONTRE : centre(cible), q = centre(n); return [clamp((p[0] - q[0]) / 240, -1, 1), clamp((p[1] - q[1] + 40) / 260, -1, 1)]; };
  const regard = (n, t, R) => { const s = R[n]; let i = 0; while (i < s.length - 1 && t >= s[i + 1][0]) i++; const a = vise(n, s[Math.max(0, i - 1)][1], t), b = vise(n, s[i][1], t), u = E.io2(seg(t, s[i][0], s[i][0] + 4)); return [lerp(a[0], b[0], u), lerp(a[1], b[1], u)]; };
  const paupiere = (t, l) => l.reduce((m, k) => Math.max(m, t < k ? 0 : t < k + 2 ? 0.6 : t < k + 5 ? 1 : t < k + 7 ? 0.5 : 0), 0);
  // ---------------------------------------------------------------- les indices : ce que le coupable laisse voir, et quand. montre : l'image arrêtée ; rond : où le cercler (dans son cadre, de 0 à 1)
  const INDICES = {
    ombre: { montre: 268, rond: [0.55, 0.2, 0.44, 0.17], dit: () => L('CLUE 1: HIS SHADOW.', 'INDICE 1 : SON OMBRE.'), pose: (n, t, o) => { o.cornes = E.back(seg(t, 232, 244)) * (1 - E.in2(seg(t, 284, 294))); } },
    yeux: { montre: 460, rond: [0.5, 0.655, 0.42, 0.17], dit: () => L('CLUE 2: HIS EYES.', 'INDICE 2 : SES YEUX.'), pose: (n, t, o) => { if (t >= 453 && t < 469) o.yeuxDemon = 1; o.cligne = Math.max(o.cligne, paupiere(t, [466])); } },
    regard: { montre: 604, rond: [0.5, 0.62, 0.45, 0.24], dit: () => L("CLUE 3: HE'S LOOKING AT YOU.", "INDICE 3 : IL TE REGARDE."), pose: (n, t, o) => { if (t > 530) { const u = E.io2(seg(t, 534, 540)); o.lx *= 1 - u; o.ly *= 1 - u; o.lourd = 0.28 * u; o.mechant = u; o.tete = 0.34 * E.io3(seg(t, 552, 640)); } } }
  };
  const film = (nom, coupable, indices, vire) => {
    const I = indices.map(k => INDICES[k]); const ALORS = T1, ROUL = [T1 + 6, T1 + 13, T1 + 20, T1 + 27, T1 + 35, T1 + 44, T1 + 55, T1 + 68], NON = T1 + 76, REMB = T1 + 142; const PH = []; let q = REMB + 28; I.forEach((k, i) => { PH.push([q, q + [104, 92, 108][i]]); q += [104, 92, 108][i] + 14; }); const REV = q - 8, FIN = REV + 62, A = V.appel(FIN, [['02a', 22], ['02b', 26, { clic: 1 }]], { reste: 34 }), N = A.N;
    // le film à l'instant t (0 à T1) : les quatre cadres, la mouche, le minuteur. vie : images qui passent pour le seul coupable quand tout est arrêté
    const scene = (c, t, F, vie) => {
      const tendu = seg(t, T0 + 420, T0 + 450);
      ORD.forEach((n, i) => {
        const tv = n === coupable ? t + (vie || 0) : t, [lx, ly] = regard(n, tv, REGARDS), o = { t: tv, ombre: 1, cornes: 0, lx, ly, cligne: paupiere(tv, CLIGNE[n]), sourire: { rat: 0.5, crapaud: 0.25, hibou: 0.4, serpent: 0.4 }[n], lourd: 0.1, nomH: i < 2 ? 1 : 0, tn: 42 }; o.lourd = { rat: 0.26, crapaud: 0.12, hibou: 0.14, serpent: 0.24 }[n];
        if (n === 'crapaud') { const g = seg(tv, GOBE + 10, GOBE + 20) * (1 - seg(tv, GOBE + 34, GOBE + 52)); o.goitre = 1.2 * g; if (tv > GOBE + 6 && tv < GOBE + 60) o.sourire = 0.9; if (tv > 300 && tv < 330) { o.goitre = 0.9 * Math.sin(Math.PI * seg(tv, 300, 330)); } }
        if (n === 'rat' && tv > 300 && tv < 372) { o.lourd = 0.42; o.sourire = -0.4; }
        if (n === 'serpent' && tv > 386 && tv < 520) { o.lourd = 0.02; o.sourire = 0; o.parle = tv > 420 && tv < 500 ? 1 : 0; }
        if (tendu && n !== coupable) { o.h = 0.5 * Math.sin(t * 0.5 + i) * tendu; o.lourd *= 1 - tendu; }
        if (n === coupable) indices.forEach(k => INDICES[k].pose(n, tv, o)); const [x, y] = CEL[n]; if (o.yeuxDemon) { const [ax, ay, k] = V.ancre(n, x, y, LC, HC); o.surimp = c => V.yeuxDemon(c, n, ax, ay, k, Object.assign({ souffle: tv * 0.09 + i, h: 0.18 * Math.sin(tv * 0.13 + i) }, o)); }
        V.cam(c, n, x, y, LC, HC, o);
        // la goutte des trois dernières secondes
        if (tendu > 0 && n !== coupable) { const g = ((t + i * 17) % 60) / 60; TR.H.tour(c, x + LC * 0.86, y + 150 + 170 * E.in2(g), 0, 0.42, () => TR.H.forme(c, [[0, -44, 1], [26, 6], [0, 34], [-26, 6]], '#bfe0e6', 12)); }
      });
      if (t > 84 && t < GOBE + 4) { const [x, y] = mouche(Math.min(t, GOBE)); V.mouche(c, x, y, 1.05, t, { rot: 0.4 * Math.sin(t * 0.2) }); }
      if (t > GOBE - 5 && t < GOBE + 9) { const u = t < GOBE ? seg(t, GOBE - 5, GOBE) : 1 - seg(t, GOBE + 2, GOBE + 9), [mx, my] = mouche(GOBE), [bx, by] = [CEL.crapaud[0] + LC * 0.5, CEL.crapaud[1] + HC * 0.735], X = lerp(bx, mx, u), Y = lerp(by, my, u); [[30, INK], [16, C.RED]].forEach(q => { c.lineCap = 'round'; c.strokeStyle = q[1]; c.lineWidth = q[0]; c.beginPath(); c.moveTo(bx, by); c.quadraticCurveTo((bx + X) / 2, (by + Y) / 2 + 34, X, Y); c.stroke(); }); if (t >= GOBE + 2) V.mouche(c, X, Y, 0.9, 0, { morte: 1 }); }
      V.bulle(c, L('BURP.', 'BURP.'), 830, 912, 50, 800, 822, t, 303, { fin: 372 }); V.bulle(c, L('WHY ME?', 'POURQUOI MOI ?'), 760, 1500, 50, 850, 1372, t, 424, { fin: 502 });
      const r = clamp((T1 - t) / 600, 0, 1), s = Math.max(0, Math.ceil((T1 - t) / 60)), bat = t < T1 && s <= 3 ? 1 + 0.16 * (1 - seg((t - T0) % 60, 0, 14)) : 1; V.minuteur(c, MONTRE[0], MONTRE[1], 92 * bat, Math.min(1, r), Math.min(10, s));
    };
    V.film(nom, { images: N, appel: A, dessine: (c, f) => {
      c.fillStyle = D.NOIR; c.fillRect(0, 0, 1080, 1920); const [cx, cy] = CEL[coupable], [sx, sy] = [V.sec(f, T1, 16, 14), V.sec(f, NON, 12, 12), V.sec(f, REV + 16, 26, 20)].reduce((a, b) => [a[0] + b[0], a[1] + b[1]], [0, 0]); c.save(); c.translate(sx, sy);
      const loupe = (u, k, fn) => { const X = cx + LC / 2, Y = cy + HC * 0.42, z = lerp(1, k, u); c.save(); c.translate(lerp(X, 540, u), lerp(Y, 940, u)); c.scale(z, z); c.translate(-X, -Y); fn(); c.restore(); };
      if (f < T1) scene(c, f, f);
      else if (f < REMB) { scene(c, T1 - 1, f); let k = -1; ROUL.forEach((x, i) => { if (f >= x) k = i; }); if (k >= 0) { const n = ORD[[0, 1, 3, 2][k % 4]], fixe = k === ROUL.length - 1, qui = fixe ? 'serpent' : n; ORD.forEach(m => { const [x, y] = CEL[m]; if (m !== qui) { c.fillStyle = 'rgba(13,11,16,.5)'; c.fillRect(x, y, LC, HC); } }); const [x, y] = CEL[qui]; if (fixe && f >= NON) V.cam(c, 'serpent', x, y, LC, HC, { t: f, ombre: 1, cornes: 0, bouche: 0.5 * E.back(seg(f, NON, NON + 7)), lourd: 0, lx: 0, ly: 0, tn: 42, pupille: 0.6 }); c.strokeStyle = C.YELLOW; c.lineWidth = 16; c.strokeRect(x + 12, y + 12, LC - 24, HC - 24); V.minuteur(c, MONTRE[0], MONTRE[1], 92, 0, 0); V.bulle(c, L('NOT AGAIN!', 'ENCORE MOI ?!'), 740, 1496, 56, 860, 1390, f, NON + 3, {}); } }
      else if (f < PH[0][0]) { const u = seg(f, REMB, PH[0][0]); scene(c, lerp(T1 - 1, I[0].montre, E.io2(u)), f); V.rembobine(c, f, Math.min(1, 4 * u, 5 * (1 - u) + 0.15)); V.fleches(c, 540, 700, 110, -1); }
      else if (f < REV) {
        let k = 0; PH.forEach((p, i) => { if (f >= p[0]) k = i; }); const p = PH[k], ap = k < 2 && f >= p[1];
        if (ap) { const u = seg(f, p[1], PH[k + 1][0]); scene(c, lerp(I[k].montre, I[k + 1].montre, u), f); V.rembobine(c, f, 0.8); V.fleches(c, 540, 700, 110, 1); }
        else { const e = f - p[0], u = E.out4(seg(e, 0, 10)), vie = k === 2 ? 44 * E.io3(seg(e, 40, 100)) : 0, [rx, ry, rw, rh] = I[k].rond; loupe(u, 1.62, () => { scene(c, I[k].montre, f, vie); ORD.forEach(m => { if (m !== coupable) { const [x, y] = CEL[m]; c.fillStyle = 'rgba(13,11,16,.55)'; c.fillRect(x, y, LC, HC); } }); if (k < 2 || f < p[0] + 36) V.rond(c, cx + LC * rx, cy + HC * ry, LC * rw, HC * rh, E.io2(seg(e, 12, 30)), C.RED, 12); }); }
      } else { // le coupable prend tout l'écran
        const u = E.io3(seg(f, REV, REV + 16)), d = seg(f, REV + 14, REV + 20), X = lerp(540 - LC * 0.81, 0, u), Y = lerp(940 - HC * 0.42 * 1.62, 0, u), W = lerp(LC * 1.62, 1080, u), H = lerp(HC * 1.62, 1920, u), co = COUL[coupable]; V.cam(c, coupable, X, Y, W, H, Object.assign({ t: f, ombre: 1, cornes: d, demon: d, nom: 0, lx: 0, ly: 0, sourire: 1, mechant: 0.6, lourd: 0, tete: 0.34 * (1 - u), z: lerp(1, 1.12, u), dy: lerp(0, -150, u), cligne: f > A.fin['02a'] + 4 && f < A.fin['02a'] + 10 ? 1 : 0, devant: V.bec(V.bouche(A.S, 'hibou', f)), fond: [mixc(co[0], '#7a1d24', d), mixc(co[1], INK, d)] }, vire ? vire(f - REV, d) : {})); }
      c.restore();
      const RT = { sd: 7 }; if (f < T1) V.titre(c, [[L('FIND THE TRAITOR.', 'TROUVE LE TRAÎTRE.'), { fin: T1 }], [L('10 seconds. 3 clues.', '10 secondes. 3 indices.'), { k: 0.62, fond: C.YELLOW, fin: T1 }]], 540, 168, 112, f, null);
      else if (f < REMB) V.titre(c, [[L('SO… WHO IS IT?', 'ALORS… C’EST QUI ?'), { fond: C.RED, col: C.CREAM, fin: REMB }]], 540, 210, 122, f, T1 + 1);
      I.forEach((k, i) => V.titre(c, [[k.dit(), { fond: C.RED, col: C.CREAM, fin: PH[i][1] + 2 }]], 540, 210, 108, f, PH[i][0] + 6)); V.souhait(c, f, A, { y: 196, b: 1500, sy: 0 }); if (f > FIN + 16) V.titre(c, [[L('How many clues', 'Tu avais vu'), { fin: A.bt }], [L('did you catch?', "combien d'indices ?"), { fin: A.bt }]], 540, 1452, 86, f, FIN + 16); V.grain(c, 0.45);
    }, sons: [[0, 'choc', -3, 0, 0, 1, { taille: 0.4 }]].concat(Array.from({ length: 10 }, (_, i) => [T0 + i * 60, i > 6 ? 'jeu:mini_point' : 'tic', i > 6 ? -3 : -2, 0, i > 6 ? 0 : i % 2 ? -2 : 0]), [[88, 'jeu:mini_souffle_radio', -14, -0.6, 7], [GOBE - 4, 'langue', 2, 0.4, 0], [GOBE + 12, 'glou', 1, 0.4, 0], [303, 'coassement', 1, 0.4, -5], [306, 'pop', -4, 0.4, 0], [424, 'pop', -3, 0.4, 4], [426, 'siffle', -4, 0.4, 0], [T1, 'gong', 1, 0, 0, 1.6, { baisse: 6 }], [T1, 'choc', 1, 0, 0, 1, { taille: 0.6 }], [T1 + 1, 'tampon', 0, 0, 0]], ROUL.map((x, i) => [x, 'jeu:foire_roue_clic', 0, [-0.4, 0.4, 0.4, -0.4][i % 4], i === 7 ? -5 : 0]), [[ROUL[7], 'jeu:accuse', -2, 0.3, 0], [NON, 'couic', 2, 0.4, -5], [NON + 3, 'pop', -2, 0.4, 0], [REMB, 'jeu:mini_bois_rembobine', 3, 0, 0], [REMB + 2, 'aspire', -5, 0, 0, 0.45, {}]], PH.flatMap((p, i) => [[p[0], 'jeu:mini_photo', -1, 0, 0], [p[0] + 6, 'tampon', 2, 0, -2 * i, 0, { rouge: 1 }], [p[0] + 12, 'crayon', 0, 0, 0]].concat(i < 2 ? [[p[1], 'glisse', -4, 0, 0, 0.25, {}]] : [])), [[PH[2][0] + 44, 'jeu:mini_cube_grille', -9, -0.3, -6], [REV - 4, 'aspire', -2, 0, 0, 0.35, {}], [REV + 16, 'braam', 1, 0, 0, 2.2, { baisse: 4 }], [REV + 16, 'choc', 4, 0, -2, 2.4, { taille: 1 }], [REV + 20, { rat: 'couic', crapaud: 'coassement', hibou: 'hulule', serpent: 'siffle' }[coupable], 2, 0, -4], [FIN + 17, 'pop', -6, 0, 0], [FIN + 27, 'pop', -6, 0, 3], [A.fin['02a'] + 5, 'oeil_cligne', -4, 0, 0, 0.24, {}]]),
      musique: [['mus:b.wav', 80 * 25 / 60, 0, T1, -5, 0, 0.03], ['mus:b.wav', 166 * 25 / 60, REV + 16, N, -4, 0.01, 0.3]] });
  };
  film('trouve-1', 'hibou', ['ombre', 'yeux', 'regard'], (e, d) => ({ ailes: 0.02 + 0.5 * E.back(seg(e, 16, 34)) }));
})();
