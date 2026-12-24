// La Clé (« La prison de Guantanamen », 24 décembre) : la nuit, au bout de la carte. Le geôlier dort sur sa chaise, tous ses yeux fermés, l'auréole
// de travers ; la clé de la cellule pend à un clou juste à côté de lui, bien en vue, sous la lanterne. Très loin, sur son nuage, la petite prison
// a encore de la lumière. Un compte rendu (écran MapInfo) : la chose à gauche, le texte du jeu sur la feuille de droite (x 884 et plus).
window.SCENES = window.SCENES || {};
window.SCENES.lieu_cle = S => {
  const { C, K, P } = S, G = window.CARTE, INK = C.INK;
  const KX = 560, KY = 452;   // le clou : la clé se balance autour
  S.sansFiche();
  S.textes({ name: 'La Clé', mode: 'Info', vocal: false, text: 'Elle pendait à un clou, bien en vue. Le Crapaud sort de prison et retrouve son jeu, ses reliques et ses fioles.', rules: '', options: [] });
  S.layout('objets');

  // la tête du geôlier : une boule couverte d'yeux ; ouvert : l'œil du milieu
  const HX = 262, HY = 520, HK = 1.42, HR = -0.24;
  const YEUX = [[0, -4, 15], [-25, -22, 8], [24, -20, 8], [-27, 16, 7.5], [27, 15, 7.5], [0, 28, 8], [-11, -36, 5], [12, -37, 5]];
  const tete = (x, r, ouvert) => { x.save(); x.translate(HX, HY); x.rotate(HR); x.scale(HK, HK);
    P.forme(x, r, K.ellipsePts(0, 0, 45, 47, 30), '#f6ead0', '#cdbccb', 3.6);
    YEUX.forEach((e, i) => K.almond(x, r, e[0], e[1], e[2], e[2] * 0.62, C.BLUE, 0, false, i ? 0 : ouvert)); x.restore(); };

  S.decor((x, r) => {
    G.ciel(S, x, { rapport: 1, ground: 760, seed: 73, heure: 'nuit', sx: 720, sy: 196, loinX: 1500 });

    // ---------- très loin, la petite prison sur son nuage : une fenêtre à barreaux encore allumée
    P.lueur(x, 766, 520, 130, '255,206,120', 0.45);
    P.forme(x, r, [[726, 500], [806, 500], [808, 596], [724, 596]], '#dfe2ee', '#9aa2c4', 3.6);
    P.forme(x, r, [[712, 504], [766, 460], [820, 504]], '#b8483a', '#6e2a34', 3.6); K.line(x, r, K.ellipsePts(766, 446, 15, 4.5, 18).concat([[781, 446]]), 6.5, INK, 0.1); K.line(x, r, K.ellipsePts(766, 446, 15, 4.5, 18).concat([[781, 446]]), 3, '#f0c552', 0.1);
    S.box(x, r, 746, 520, 786, 556, '#ffd98a', 3.4); [756, 766, 776].forEach(xx => K.line(x, r, [[xx, 520], [xx, 556]], 3, INK, 0.1));
    P.cumulus(x, r, 766, 652, 216, 50, '#a9b4d4', 3.4, { ventre: '30,40,90', ventreA: 0.5 });

    // ---------- le poteau, son clou, sa lanterne
    P.ombre(x, 572, 912, 150, 16, 0.6, '#0a1030');
    G.reflet(S, x, r, [[546, 356], [574, 354], [582, 910], [540, 910]], ['#3a2a22', '#8f6a48', '#5a4030'], [540, 0, 582, 0], 5);
    P.dans(x, r, [[546, 356], [574, 354], [582, 910], [540, 910]], 0, () => { x.save(); x.globalAlpha = 0.5; [[553, 380, 551, 620], [566, 420, 569, 760], [556, 700, 553, 900]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 2, INK, 1.4)); K.blob(x, r, 562, 806, 7, 12, null, 2); x.restore(); });
    // la potence de la lanterne, au-dessus du dormeur
    K.line(x, r, [[560, 380], [430, 372]], 17, INK, 0.3); K.line(x, r, [[560, 380], [432, 372]], 9, '#7a5a40', 0.3); K.line(x, r, [[552, 440], [492, 380]], 12, INK, 0.3); K.line(x, r, [[552, 440], [494, 382]], 5.5, '#7a5a40', 0.3);
    P.cumulus(x, r, 566, 922, 128, 34, '#b4bdd8', 3.4, { ventre: '30,40,90', ventreA: 0.35 });

    // ---------- le geôlier : la chaise d'abord, ses ailes qui pendent, sa robe, ses mains croisées
    P.ombre(x, 270, 914, 210, 20, 0.6, '#0a1030');
    [[150, 566, 142, 908], [178, 790, 176, 906]].forEach(q => G.reflet(S, x, r, [[q[0] - 7, q[1]], [q[0] + 7, q[1]], [q[2] + 7, q[3]], [q[2] - 7, q[3]]], G.BOIS, [q[0] - 9, 0, q[0] + 9, 0], 4));
    P.forme(x, r, [[196, 602], [118, 612], [64, 700], [58, 818], [92, 884], [150, 850], [188, 740]], '#dfe3f0', '#8e98bd', 4.5);
    [[104, 660, 92, 846], [134, 650, 128, 830], [164, 644, 160, 790]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 2.2, INK, 0.5));
    P.forme(x, r, [[146, 780], [346, 776], [348, 800], [146, 804]], '#a8744a', '#5a3a26', 4.5);
    [[334, 800, 338, 906]].forEach(q => G.reflet(S, x, r, [[q[0] - 7, q[1]], [q[0] + 7, q[1]], [q[2] + 7, q[3]], [q[2] - 7, q[3]]], G.BOIS, [q[0] - 9, 0, q[0] + 9, 0], 4));
    // les savates
    [[372, 902], [420, 904]].forEach(q => P.forme(x, r, [[q[0] - 26, q[1] + 6], [q[0] - 20, q[1] - 14], [q[0] + 10, q[1] - 12], [q[0] + 32, q[1]], [q[0] + 32, q[1] + 7]], '#c2412b', '#7c2420', 3.6));
    const robe = [[216, 574], [312, 570], [344, 650], [352, 742], [424, 760], [440, 890], [350, 892], [338, 822], [196, 800], [186, 700]];
    P.forme(x, r, robe, '#eef0f6', '#a4acc8', 5);
    P.dans(x, r, robe, 0, () => { x.save(); x.globalAlpha = 0.45; [[230, 640, 214, 796], [300, 720, 316, 806], [372, 770, 366, 886], [406, 772, 412, 886], [330, 750, 420, 764]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 2.4, INK, 1)); x.restore(); });
    // la ceinture et son trousseau : toutes les clés du Paradis, sauf la bonne
    K.line(x, r, [[190, 742], [270, 752], [350, 738]], 13, INK, 0.3); K.line(x, r, [[191, 742], [270, 752], [349, 738]], 6.5, '#7a4a30', 0.3);
    K.line(x, r, K.ellipsePts(214, 776, 17, 19, 18).concat([[231, 776]]), 7, INK, 0.2); K.line(x, r, K.ellipsePts(214, 776, 17, 19, 18).concat([[231, 776]]), 2.6, '#c9d0d8', 0.2);
    [[204, 794, 0.2], [216, 796, -0.05], [227, 790, -0.35]].forEach(q => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); K.line(x, r, [[0, 0], [0, 34]], 8, INK, 0.1); K.line(x, r, [[0, 28], [9, 28]], 7, INK, 0.1); K.line(x, r, [[0, 0], [0, 34]], 3.4, '#aab1ba', 0.1); K.line(x, r, [[0, 28], [8, 28]], 2.6, '#aab1ba', 0.1); x.restore(); });
    // les bras croisés sur le ventre
    P.forme(x, r, [[214, 586], [192, 640], [198, 700], [234, 724], [300, 706], [300, 668], [240, 670], [240, 610]], '#fafafc', '#aab2ce', 4.2);
    P.forme(x, r, [[314, 584], [344, 640], [340, 700], [306, 722], [232, 700], [236, 662], [298, 664], [290, 604]], '#fafafc', '#b6bdd6', 4.2);
    P.forme(x, r, [[238, 700], [232, 664], [220, 660], [210, 676], [214, 692]], '#f6ead0', '#cdbccb', 3.4); [[214, 672, 226, 676], [213, 681, 226, 685]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 1.8, INK, 0.2));
    // la tête penche sur l'épaule ; l'auréole a glissé
    tete(x, r, 0);
    x.save(); x.translate(214, 446); x.rotate(-0.62); P.halo(x, 0, 0, 90, '255,226,130', 0.5, 0.5); K.ring(x, r, 0, 0, 56, 15, 43, 8.5, '#f4c94e', 3.4); x.restore();
    // la tasse froide, par terre
    G.reflet(S, x, r, [[470, 872], [506, 872], [502, 908], [474, 908]], G.METAL, [470, 0, 506, 0], 3.6); K.line(x, r, [[506, 880], [520, 882], [518, 898], [503, 900]], 4, INK, 0.3);

    G.lumiere(S, x, { cx: 420, cy: 640, r: 760, force: 0.4, feux: [{ x: 434, y: 440, r: 420, k: 1, c: '255,200,120', a: 0.4 }, { x: KX, y: 600, r: 300, k: 0.9, c: '255,224,130', a: 0.3 }] });
    S.support(x, r, 'feuille', { y1: 700 });
  });

  // ---------- la lanterne, qui se balance à peine
  const lanterne = S.piece('lanterne', 384, 366, 100, 150, (x, r) => {
    P.halo(x, 434, 452, 50, '255,214,130', 0.7);
    K.line(x, r, [[434, 372], [434, 402]], 3.4, INK, 0.3); K.line(x, r, K.ellipsePts(434, 406, 9, 8, 12).concat([[443, 406]]), 3.4, INK, 0.2);
    P.forme(x, r, [[412, 424], [456, 424], [446, 410], [422, 410]], '#5a616a', '#2c313a', 3.6);
    P.forme(x, r, [[414, 426], [454, 426], [458, 482], [410, 482]], '#fff0b4', '#f2a83c', 3.8); K.line(x, r, [[434, 428], [434, 480]], 2.6, INK, 0.2);
    P.forme(x, r, [[406, 482], [462, 482], [460, 496], [408, 496]], '#5a616a', '#2c313a', 3.6);
  });
  S.calque({ frames: [lanterne], rot: 2.2, rotT: 4.1, px: 0.5, py: 0.06, durees: [] });
  S.halo(434, 452, 170, { c: 'feu', min: 0.55, T: 1.3 });

  // ---------- la clé de la cellule, énorme, avec son étiquette rayée
  S.halo(KX, 590, 230, { c: 'or', min: 0.5, T: 2.6 });
  const cle = S.piece('cle', KX - 110, KY - 24, 220, 330, (x, r) => {
    const x0 = KX;
    G.reflet(S, x, r, [[x0 - 14, 572], [x0 + 14, 572], [x0 + 13, 748], [x0 - 13, 748]], G.OR, [x0 - 14, 0, x0 + 14, 0], 5);
    G.reflet(S, x, r, [[x0 + 11, 656], [x0 + 52, 656], [x0 + 52, 678], [x0 + 11, 678]], G.OR, [0, 656, 0, 678], 4.4);
    G.reflet(S, x, r, [[x0 + 11, 700], [x0 + 66, 700], [x0 + 66, 730], [x0 + 11, 730]], G.OR, [0, 700, 0, 730], 4.4);
    G.reflet(S, x, r, [[x0 - 26, 584], [x0 + 26, 584], [x0 + 24, 604], [x0 - 24, 604]], G.OR, [x0 - 26, 0, x0 + 26, 0], 4.4);
    K.wobblyPath(x, K.ellipsePts(x0, 514, 62, 64, 40), r, 2, true); K.wobblyPath(x, K.ellipsePts(x0, 510, 29, 32, 30), r, 1.6, true, true);
    const g = x.createLinearGradient(x0 - 60, 450, x0 + 60, 578); g.addColorStop(0, '#fff6c0'); g.addColorStop(0.5, '#f4c94e'); g.addColorStop(1, '#a87a22'); x.fillStyle = g; x.fill('evenodd'); x.lineWidth = 5.4; x.lineJoin = 'round'; x.strokeStyle = INK; x.stroke();
    { const re = []; for (let k = 0; k <= 8; k++) { const a = Math.PI * (1.05 + 0.4 * k / 8); re.push([x0 + Math.cos(a) * 47, 513 + Math.sin(a) * 49]); } K.line(x, r, re, 5, '#fffbe2', 0.3); }
    K.line(x, r, [[x0 - 36, 562], [x0 - 58, 594], [x0 - 62, 618]], 3.6, INK, 0.4);
    K.shape(x, r, [[x0 - 88, 616], [x0 - 38, 620], [x0 - 42, 686], [x0 - 92, 680]], '#f6efdc', 4.6); [632, 648, 664].forEach(yy => K.line(x, r, [[x0 - 87, yy], [x0 - 44, yy + 3]], 6.4, INK, 0.2));
    // le clou, par-dessus l'anneau
    K.line(x, r, [[x0 - 8, 466], [x0 + 3, 456]], 14, INK, 0.1); G.reflet(S, x, r, K.ellipsePts(x0 + 4, 455, 12, 12, 16), G.METAL, [x0 - 8, 443, x0 + 16, 467], 4);
  });
  S.calque({ frames: [cle], rot: 2.6, rotT: 3.4, px: 0.5, py: 0.09, durees: [] });

  // ---------- il dort : un œil s'entrouvre, se referme ; les Z montent
  const oeil = (k, o) => S.piece('oeil_' + k, HX - 40, HY - 40, 80, 70, (x, r) => { x.save(); x.beginPath(); x.ellipse(HX, HY - 6, 30, 20, HR, 0, Math.PI * 2); x.clip(); tete(x, r, o); x.restore(); });
  S.calque({ frames: ['', oeil(0, 0.45), ''], durees: [6.2, 0.55, 1.1], sons: ['', 'paupiere', ''], volume: 0.12 });
  const zz = (n, cx, cy, t) => S.piece('z_' + n, cx - 40, cy - 40, 80, 80, (x, r) => { const p = [[cx - t, cy - t], [cx + t, cy - t - 2], [cx - t, cy + t], [cx + t, cy + t - 1]]; K.line(x, r, p, t * 0.62 + 5, INK, 0.3); K.line(x, r, p, t * 0.62, '#f6efdc', 0.3); });
  [[1, 344, 470, 11], [2, 372, 424, 15], [3, 346, 366, 20]].forEach((q, i) => S.calque({ frames: [zz(q[0], q[1], q[2], q[3])], durees: [], bob: 7, bobT: 3.2, phase: i * 0.7, alphaMin: 0.25, alphaT: 3.2 }));
  G.vie(S, { sansRais: 1, sansNuage: 1 });
  S.bruit('ronflement', 6, 0.18, 1); S.bruit('cles', 9, 0.1, 4);
};
