// Le compte rendu de « La Boîte de Schrödinger » : la boîte est grande ouverte, et tout ce que la vidéo promettait en sort. Un chat pendu à la lampe,
// un chat liquide dans son bocal, un chat qui pousse le poison de la caisse en vous regardant, un chat professeur devant le tableau (il a refait ses
// calculs : la boîte vaut l'infini), un chat biblique à la fenêtre, un chat beaucoup trop près, et un chat long qui fait le tour de l'écran : sa tête
// est à gauche, son corps sort par la droite, sa queue rentre par la gauche. Entre les chats volent des cartes : elles aussi.
window.SCENES = window.SCENES || {};
window.SCENES.lieu_chats = S => {
  const { C, K, P } = S, G = window.CARTE, L = window.LABO, CAT = window.cardCats, { at, rect, OR, GRIS, NUIT } = L, INK = C.INK, CREME = C.CREAM;
  S.sansFiche();
  S.textes({ name: 'Des chats partout', mode: 'Info', vocal: false, text: "Le chat est vivant. Tous les autres aussi. Jusqu'à la fin de l'étage, toutes les cartes sont des chats. Elles font la même chose qu'avant. Un chat retombe sur ses pattes : le premier héros qui tombe se relève avec 9 PV.", rules: '', options: [] });
  S.layout('objets');
  const SOL = 938;
  // une tête qui cligne : la même pièce, yeux ouverts puis fermés
  const cligne = (nom, box, dessin, durees, o) => { const a = S.piece(nom + '_0', ...box, (x, r) => dessin(x, r, false)), b = S.piece(nom + '_1', ...box, (x, r) => dessin(x, r, true)); S.calque(Object.assign({ frames: [a, b], durees: durees || [3.1, 0.14] }, o || {})); };

  S.decor((x, r) => {
    L.decor(S, x, r, { apres: true });
    // l'expérience a mal fini : le compteur, l'aiguille bloquée au bout ; le marteau pend, il n'a servi à rien
    P.chainette(x, r, 58, 752, 196, 806, 34, 9, INK); P.chainette(x, r, 58, 752, 196, 806, 34, 4, '#c2412b');
    // le tabouret du ruban, son rouleau vide par terre, un long ruban déroulé
    [[704, 800, 688, 936], [840, 800, 856, 936], [748, 800, 742, 918], [798, 800, 804, 918]].forEach((q, i) => { const c = i > 1 ? ['#5b3a22', '#7a4f2e', '#4a2e1a'] : ['#7a4f2e', '#c78a52', '#7a4f2e']; G.reflet(S, x, r, [[q[0] - 8, q[1]], [q[0] + 8, q[1]], [q[2] + 7, q[3]], [q[2] - 7, q[3]]], c, [Math.min(q[0], q[2]) - 8, 0, Math.max(q[0], q[2]) + 8, 0], 4.5); });
    K.line(x, r, [[696, 872], [848, 872]], 13, INK, 0.3); K.line(x, r, [[696, 872], [848, 872]], 6, '#a06a3e', 0.3);
    P.forme(x, r, K.ellipsePts(772, 792, 92, 20, 34), '#c78a52', '#8a5a34', 5); P.forme(x, r, K.ellipsePts(772, 784, 92, 20, 34), '#e0a868', '#c08048', 4.5);
    P.ombre(x, 368, SOL + 4, 300, 28, 0.55, L.OMBRE); P.ombre(x, 772, 940, 108, 15, 0.45, L.OMBRE); P.ombre(x, 1300, 1012, 760, 20, 0.5, L.OMBRE);
    // la boîte éventrée : le fond, le rabat de derrière, les deux rabats des côtés
    P.forme(x, r, [[206, 596], [518, 596], [540, 664], [184, 664]], '#6a4428', '#24161a', 5); P.forme(x, r, [[206, 598], [518, 598], [536, 524], [192, 516]], '#c99255', '#e2b678', 5);
    P.forme(x, r, [[178, 664], [208, 598], [104, 556], [58, 626]], '#e9c184', '#c08c50', 5.5); P.forme(x, r, [[546, 664], [516, 598], [626, 552], [672, 618]], '#e9c184', '#b98549', 5.5);
    L.lumiere(S, x);
    S.support(x, r, 'feuille');
  });

  // ---------- le chat pendu à la lampe : il balance avec elle
  const pendu = S.piece('pendu', 200, -10, 320, 640, (x, r) => {
    K.line(x, r, [[350, -12], [350, 300]], 7, INK, 0.2); K.line(x, r, [[350, -12], [350, 300]], 2.4, '#7d7688', 0.2);
    at(x, 350, 392, 0, 1, () => { L.queue(x, r, [[8, 150], [48, 168], [58, 128], [84, 118]], 12, NUIT); K.shape(x, r, [[-26, 60], [26, 60], [34, 132], [22, 158], [-22, 158], [-34, 132]], NUIT, 5); [-1, 1].forEach(s => { L.membre(x, r, [[s * 17, 148], [s * 21, 182]], 13, NUIT); K.blob(x, r, s * 22, 188, 11, 9, NUIT, 4); }); });
    G.reflet(S, x, r, rect(334, 294, 366, 322), G.METAL, [334, 0, 366, 0], 4); K.blob(x, r, 350, 384, 21, 19, '#fff3b0', 4);
    G.reflet(S, x, r, [[330, 320], [370, 320], [392, 344], [452, 378], [456, 392], [244, 392], [248, 378], [308, 344]], ['#17523c', '#4fa06f', '#2f7a55', '#17523c'], [244, 0, 456, 0], 5.5); K.line(x, r, [[262, 374], [312, 350]], 5, '#c9f0d2', 0.3);
    at(x, 350, 392, 0, 1, () => { [-1, 1].forEach(s => { L.membre(x, r, [[s * 20, 78], [s * 52, 34], [s * 60, -2]], 14, NUIT); K.blob(x, r, s * 61, -8, 13, 11, NUIT, 4); [-5, 0, 5].forEach(d => K.line(x, r, [[s * 61 + d, -14], [s * 61 + d, -22]], 3, CREME, 0.1)); }); L.tete(x, r, 0, 62, 1.02, 0, { col: NUIT, gros: 1.24, pup: 0.55, bouche: 'o' }); });
  });
  S.calque({ frames: [pendu], rot: 5, rotT: 3.4, py: 0, sons: [''] });

  // ---------- le chat liquide, dans le bocal où il faisait noir
  cligne('liquide', [84, 290, 126, 226], (x, r, z) => { P.forme(x, r, rect(98, 384, 194, 508), 'rgba(236,246,250,0.6)', 'rgba(196,220,236,0.5)', 0); const q = [[107, 392], [185, 392], [186, 488], [178, 501], [114, 501], [106, 488]]; P.forme(x, r, q, OR, '#c8702a', 4); [[109, 430, 124, 436], [183, 430, 168, 436], [109, 460, 126, 465], [183, 460, 166, 465]].forEach(w => K.line(x, r, [[w[0], w[1]], [w[2], w[3]]], 4.5, INK, 0.3));
    L.patte(x, r, 128, 482, 12, 8, OR); L.patte(x, r, 164, 482, 12, 8, OR); K.shape(x, r, [[104, 384], [188, 384], [195, 396], [195, 502], [189, 508], [103, 508], [97, 502], [97, 396]], null, 5); K.line(x, r, [[104, 404], [104, 482]], 4.5, '#ffffff', 0.3); K.line(x, r, [[112, 494], [150, 495]], 3.5, '#ffffff', 0.3); L.tete(x, r, 146, 358, 0.98, 0, { col: OR, raies: 1, iris: CREME, dort: z }); K.line(x, r, [[100, 384], [118, 390], [146, 392], [174, 390], [192, 384]], 11, INK, 0.2); K.line(x, r, [[100, 384], [118, 390], [146, 392], [174, 390], [192, 384]], 4.5, '#e4f0f6', 0.2); }, [2.6, 0.14]);

  // ---------- le professeur : ses lunettes, sa craie, il montre l'infini
  cligne('prof', [664, 470, 260, 340], (x, r, z) => at(x, 772, 786, 0, 1.12, () => {
    L.queue(x, r, [[-30, -12], [-62, -8], [-74, -34], [-60, -54]], 11, GRIS, 1);
    K.shape(x, r, [[-22, -74], [22, -74], [42, -22], [37, 0], [-37, 0], [-42, -22]], GRIS, 5); K.blob(x, r, 0, -30, 18, 22, CREME, 0); K.shape(x, r, [[-13, -66], [0, -59], [13, -66], [13, -50], [0, -57], [-13, -50]], C.RED, 3.4); K.blob(x, r, 0, -58, 4, 4, C.YELLOW, 2.4);
    L.membre(x, r, [[-31, -62], [-50, -44], [-32, -26]], 13, GRIS); K.blob(x, r, -26, -24, 11, 9, GRIS, 4);
    L.patte(x, r, -15, -4, 13, 8, GRIS); L.patte(x, r, 16, -4, 13, 8, GRIS);
    L.tete(x, r, 0, -100, 1.0, 0.04, { col: GRIS, raies: 1, dir: 0.35, ly: z ? 0 : -0.6, dort: z, coiffe: (c, q) => { [-14.5, 19.5].forEach(e => { c.beginPath(); c.arc(e, -4, 16.5, 0, 7); c.lineWidth = 3.6; c.strokeStyle = INK; c.stroke(); }); K.line(c, q, [[1.5, -6], [3.5, -6]], 3.6, INK, 0); K.shape(c, q, [[-22, -34], [22, -34], [17, -22], [-17, -22]], '#34313b', 3.4); K.shape(c, q, [[-46, -42], [0, -58], [46, -42], [0, -27]], '#34313b', 4); K.line(c, q, [[0, -42], [40, -38], [42, -18]], 3, C.YELLOW, 0.2); K.blob(c, q, 42, -15, 4.5, 6, C.YELLOW, 2); } });
    L.membre(x, r, [[32, -62], [62, -92], [66, -126]], 14, GRIS); K.blob(x, r, 67, -133, 12, 11, GRIS, 4); K.line(x, r, [[66, -142], [63, -162]], 9, INK, 0.1); K.line(x, r, [[66, -142], [63, -162]], 5, '#fffdf4', 0.1); }), [3.4, 0.14], { phase: 1.1 });
  // celui du tableau dort toujours, sa queue pend
  const qn = S.piece('queue_tableau', 560, 118, 110, 180, (x, r) => L.queue(x, r, [[636, 138], [612, 168], [606, 208], [622, 240], [604, 264]], 15, '#f3ead6'));
  S.calque({ frames: [qn], rot: 5, rotT: 4.4, px: 0.69, py: 0.11 });
  S.calque({ frames: [S.piece('dort', 580, 10, 250, 176, (x, r) => L.perche(x, r, 706, 148, 1.02, { col: '#f3ead6', clair: '#e7a08c', dort: 1 }))], bob: 1.6, bobT: 3.6 });
  [[806, 66, 13], [832, 40, 17], [866, 8, 22]].forEach((q, i) => S.calque({ frames: [S.piece('z' + i, q[0] - 8, q[1] - 8, q[2] + 16, q[2] + 16, (x, r) => { const l = [[q[0], q[1]], [q[0] + q[2], q[1]], [q[0], q[1] + q[2]], [q[0] + q[2], q[1] + q[2]]]; K.line(x, r, l, 9, INK, 0.2); K.line(x, r, l, 4, CREME, 0.2); })], alphaMin: 0, alphaT: 3.2, phase: -0.55 * i, bob: 4, bobT: 3.2 }));

  // ---------- celui qui pousse le poison de la caisse, sans vous quitter des yeux
  const pousse = k => S.piece('pousse_' + k, -40, 560, 240, 226, (x, r) => { const d = [0, 9, 15][k];
    at(x, 131 + d, 770, [0, 0.05, 0.16][k], 0.7, () => { L.fiole(S, x, r, 0, 0, 1, 'rgba(120,200,90,0.9)'); L.crane(x, r, 0, -21, 1); });
    at(x, 44, 772, 0, 0.98, () => { K.shape(x, r, [[-22, -74], [22, -74], [40, -22], [36, 0], [-36, 0], [-40, -22]], NUIT, 5); L.patte(x, r, -14, -4, 12, 8, NUIT); L.membre(x, r, [[18, -50], [48, -46], [64 + d, -40]], 14, NUIT); K.blob(x, r, 70 + d, -40, 12, 10, NUIT, 4); L.tete(x, r, 0, -100, 1, -0.05, { col: NUIT, bouche: k === 2 ? 'v' : 'non', pup: 0.8 }); }); });
  { const f = [0, 1, 2].map(pousse); S.calque({ frames: [f[0], f[1], f[2], f[1], f[0]], durees: [1.7, 0.3, 0.9, 0.24, 1.1], sons: ['', 'mini_touche', '', '', ''], volume: 0.1 }); }

  // ---------- la boîte et ceux qui en sortent : trois têtes l'une derrière l'autre, qui montent et descendent
  const tetes = [[262, 602, 0.98, -0.1, { col: '#f3ead6', clair: '#e7a08c', bouche: 'o', lx: -0.8, coiffe: (c, q) => at(c, 0, -30, 0, 0.92, () => CAT.COURONNE(c, q)) }, 2.2, 0.3], [462, 600, 0.98, 0.12, { col: NUIT, lx: 0.8 }, 2.7, 1.4]];
  tetes.forEach((q, i) => cligne('sort_' + i, [q[0] - 74, q[1] - 82, 148, 138], (x, r, z) => L.tete(x, r, q[0], q[1], q[2], q[3], Object.assign({ dort: z }, q[4])), [2.4 + i * 0.7, 0.14], { bob: 7, bobT: q[5], phase: q[6] }));
  cligne('sort_2', [276, 536, 178, 150], (x, r, z) => L.tete(x, r, 364, 616, 1.2, 0, { col: OR, raies: 1, gros: 1.1, bouche: 'v', dort: z }), [3.3, 0.14], { bob: 4, bobT: 3.1 });
  const face = S.piece('boite', 150, 640, 430, 312, (x, r) => { const f = [[176, 662], [548, 662], [540, 936], [184, 936]]; P.forme(x, r, f, L.CARTON[0], L.CARTON[1], 6);
    P.dans(x, r, f, 0, () => { P.brume(x, 662, 690, '70,34,20', 0.32, 0); x.save(); x.globalAlpha = 0.22; [[216, 730, 60], [300, 900, 90], [452, 890, 56]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0] + q[2], q[1] + 1]], 2.4, '#5b2f16', 0.6)); x.restore(); });
    // le tampon : le cœur a gagné
    x.save(); x.globalAlpha = 0.86; at(x, 246, 842, -0.1, 1, () => K.shape(x, r, [[0, 21], [-22, -2], [-20, -17], [-9, -20], [0, -10], [9, -20], [20, -17], [22, -2]], '#b8352a', 0)); K.line(x, r, [[280, 866], [300, 818]], 6, '#b8352a', 0.4); at(x, 334, 842, 0.08, 1, () => { K.shape(x, r, [[-17, -4], [-13, -18], [0, -23], [13, -18], [17, -4], [12, 7], [8, 8], [8, 20], [-8, 20], [-8, 8], [-12, 7]], '#b8352a', 0); [-6.5, 6.5].forEach(d => K.blob(x, r, d, -5, 4.2, 5, '#dcae70', 0)); }); x.lineWidth = 5; x.strokeStyle = '#b8352a'; K.wobblyPath(x, [[208, 804], [372, 800], [375, 882], [210, 886]], r, 2.4, true); x.stroke(); K.line(x, r, [[308, 816], [362, 870]], 7, '#b8352a', 0.4); K.line(x, r, [[362, 814], [306, 872]], 7, '#b8352a', 0.4); x.restore();
    [[462, 720], [490, 742], [462, 764]].forEach(q => K.blob(x, r, q[0], q[1], 7.5, 7.5, '#2a1a18', 3)); K.shape(x, r, [[478, 812], [500, 800], [522, 812], [528, 838], [512, 860], [486, 856], [472, 836]], '#1b1220', 4.5);
    [[318, OR], [410, OR]].forEach(q => L.patte(x, r, q[0], 664, 21, 15, q[1])); });
  S.calque({ frames: [face] });
  S.calque({ frames: [S.piece('queue_boite', 480, 690, 170, 170, (x, r) => L.queue(x, r, [[500, 836], [548, 846], [588, 820], [596, 776], [574, 742]], 19, NUIT))], rot: 9, rotT: 2.1, px: 0.14, py: 0.86 });

  // ---------- des cartes s'envolent de la boîte : sur chacune, un chat
  [[500, 352, -0.16, C.RED, OR, 3.1], [586, 500, 0.26, C.BLUE, NUIT, 2.6], [654, 632, 0.6, C.GREEN, '#f3ead6', 3.7]].forEach((q, i) => S.calque({ frames: [S.piece('carte_' + i, q[0] - 60, q[1] - 74, 120, 148, (x, r) => at(x, q[0], q[1], q[2], 1, () => {
    K.shape(x, r, [[-36, -52], [36, -52], [36, 52], [-36, 52]], '#f6edd8', 4.5); K.shape(x, r, [[-28, -44], [28, -44], [28, 18], [-28, 18]], q[3], 3); L.tete(x, r, 0, -8, 0.52, 0, { col: q[4], raies: q[4] === OR ? 1 : 0, clair: q[4] === '#f3ead6' ? '#e7a08c' : undefined }); [28, 38].forEach((y, j) => K.line(x, r, [[-22 + j * 6, y], [22 - j * 6, y]], 3, INK, 0.3)); }))], bob: 11, bobT: q[5], rot: 6, rotT: q[5] * 1.7, phase: i * 0.9 }));

  // ---------- à la fenêtre : le chat biblique, six ailes et beaucoup trop d'yeux
  cligne('biblique', [1622, 150, 246, 210], (x, r, z) => { x.save(); x.beginPath(); x.rect(L.FEN.x0 + 3, L.FEN.y0 + 3, L.FEN.x1 - L.FEN.x0 - 6, 396); x.clip(); at(x, 1794, 258, 0, 0.86, () => {
    [-1, 1].forEach(s => [0, 1, 2].forEach(i => K.shape(x, r, [[s * 24, -14 + i * 18], [s * (112 - i * 12), -74 + i * 44], [s * (118 - i * 14), -44 + i * 42], [s * 28, 8 + i * 18]], CREME, 4.5))); if (!z) [-1, 1].forEach(s => [[82, -46], [62, -22], [88, 4], [60, 24], [72, 54]].forEach((q, i) => K.almond(x, r, s * q[0], q[1], 14, 8, [C.RED, C.BLUE, C.YELLOW][i % 3], s * -0.3, 1, 1)));
    L.tete(x, r, 0, 8, 1.05, 0, { col: CREME, clair: '#e7a08c', iris: C.RED, fente: 1, dort: z, coiffe: (c, q) => K.line(c, q, K.ellipsePts(0, -58, 28, 8, 16).concat([[28, -58]]), 6, C.YELLOW, 0.2) }); }); x.restore(); }, [3.6, 0.16], { bob: 8, bobT: 5.2 });
  S.calque({ frames: [S.piece('croisee', 1612, 140, 264, 424, (x, r) => { const m = (L.FEN.x0 + L.FEN.x1) / 2; [[[m, L.FEN.y0], [m, L.FEN.y1]], [[L.FEN.x0, 322], [L.FEN.x1, 322]]].forEach(l => { K.line(x, r, l, 15, INK, 0.3); K.line(x, r, l, 7.5, '#a8703f', 0.3); }); K.shape(x, r, rect(L.FEN.x0, L.FEN.y0, L.FEN.x1, L.FEN.y1), null, 5); })] });
  S.calque({ frames: [S.piece('fenetre', 1770, 420, 150, 150, (x, r) => { L.deDos(x, r, 1842, 556, 0.92, { col: OR, raies: 1 }); })] });

  // ---------- sur la paillasse : un chat-pain, tout juste sorti du four ; une bagarre
  cligne('pain', [900, 560, 210, 136], (x, r, z) => CAT.pain(x, r, 1004, 690, 0.92, { col: OR, clair: CREME, dort: z, dir: -0.2 }), [2.9, 0.14], { phase: 0.4 });
  [[1000, 0], [1030, 0.7], [1062, 1.5]].forEach((q, i) => S.calque({ frames: [S.piece('vapeur_' + i, q[0] - 14, 548, 28, 58, (x, r) => { const l = L.courbe([[q[0] - 4, 600], [q[0] + 6, 586], [q[0] - 5, 572], [q[0] + 4, 556]], 4); K.line(x, r, l, 7.5, INK, 0.2); K.line(x, r, l, 3.2, CREME, 0.2); })], alphaMin: 0.1, alphaT: 2.2, phase: q[1], bob: 5, bobT: 2.2 }));
  const bagarre = k => S.piece('bagarre_' + k, 1480, 546, 230, 160, (x, r) => at(x, 1594, 628, [0, 0.12, -0.1][k], 0.86, () => {
    const pts = []; for (let i = 0; i < 26; i++) { const a = i / 26 * Math.PI * 2 + k * 0.4, d = i % 2 ? 52 : 70 + (i * 7 + k * 5) % 11; pts.push([Math.cos(a) * d * 1.3, Math.sin(a) * d * 0.84]); }
    [[[-92, -44, -60, -26, NUIT], [96, -48, 62, -28, OR], [-100, 34, -64, 20, OR], [98, 38, 64, 20, NUIT]], [[-80, -58, -52, -34, OR], [104, -22, 66, -14, NUIT], [-104, 8, -66, 6, NUIT], [80, 54, 52, 34, OR]], [[-104, -16, -66, -10, NUIT], [74, -60, 48, -36, OR], [-82, 52, -54, 34, OR], [104, 12, 66, 8, NUIT]]][k].forEach(q => { L.membre(x, r, [[q[2], q[3]], [q[0], q[1]]], 13, q[4]); K.blob(x, r, q[0], q[1], 12, 10, q[4], 4); });
    K.shape(x, r, pts, CREME, 5); L.tete(x, r, -32 + k * 4, -6, 0.68, -0.35 + k * 0.3, { col: NUIT, gros: 1.2, bouche: 'cri', mad: 1 }); L.tete(x, r, 36 - k * 5, 8, 0.68, 0.4 - k * 0.3, { col: OR, raies: 1, gros: 1.2, bouche: 'o' }); }));
  { const f = [0, 1, 2].map(bagarre); S.calque({ frames: [f[0], f[1], f[2], f[1]], durees: [0.16, 0.14, 0.17, 0.15] }); }

  // ---------- le chat long : il fait le tour de l'écran
  const RAYURES = (x, r, x0, x1, y, h) => { for (let q = x0; q < x1; q += 58) K.line(x, r, [[q, y - h], [q - 7, y - h + 30]], 8, INK, 0.4); };
  const long = z => (x, r) => { [[752, 1008], [664, 1010]].forEach(q => { L.membre(x, r, [[q[0] + 4, 970], [q[0], q[1] - 6]], 32, GRIS); L.patte(x, r, q[0] - 6, q[1], 29, 16, GRIS); }); K.line(x, r, [[676, 962], [1300, 956], [1990, 962]], 95, INK, 0.5); K.line(x, r, [[676, 962], [1300, 956], [1990, 962]], 84, GRIS, 0.5); x.save(); x.globalAlpha = 0.16; K.line(x, r, [[676, 990], [1300, 984], [1990, 990]], 28, INK, 0.4); x.restore(); RAYURES(x, r, 800, 1930, 960, 40);
    L.tete(x, r, 640, 916, 1.52, -0.03, { col: GRIS, raies: 1, iris: '#ffd23c', dort: z, dir: -0.25 }); };
  { const box = [540, 800, 1380, 240], a = S.piece('long_0', ...box, long(false)), b = S.piece('long_1', ...box, long(true)); S.calque({ frames: [a, b, a, b], durees: [2.9, 0.14, 0.5, 0.14] }); }
  S.calque({ frames: [S.piece('long_queue', -30, 830, 220, 200, (x, r) => L.queue(x, r, [[-60, 986], [40, 990], [112, 966], [140, 906], [120, 862]], 27, GRIS, 1))], rot: 6, rotT: 2.4, px: 0.1, py: 0.8 });

  // ---------- celui-là est beaucoup trop près
  cligne('pres', [1716, 600, 230, 360], (x, r, z) => at(x, 1946, 790, -0.14, 3.0, () => L.tete(x, r, 0, 0, 1, 0, { col: OR, raies: 1, gros: 1.1, pup: 1.2, lx: -0.7, dort: z })), [4.2, 0.18], { bx: 5, bobT: 6, devant: true });

  S.partage('scene_poudre', 110, 380, 520, 560, { bob: 24, bobT: 13, bx: 22, alphaMin: 0.35, alphaT: 5 });
  S.bruit('miaou', 9.5, 0.22, 1.2); S.bruit('mini_passager_miaou', 13, 0.2, 5); S.bruit('mini_passager_ronron', 8, 0.4, 3);
};
