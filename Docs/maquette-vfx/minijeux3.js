// Les événements en mini-jeux, lot 3 (demande de Loïc du 24 décembre 2026) : la Radio des Nombres, le Direct du Pape Reptilien. Suite de minijeux2.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames3.cs. Règles : Rules/Flow/LiveGame3.cs. Les places en capitales sont recopiées dans le C#.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture, Fo = window.foire;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const OS = '#f3ead0', LAITON = '#d9a531', NUIT = '#17131f', TAU = Math.PI * 2;
  const lerp = (a, b, t) => a + (b - a) * t;
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const rondPts = (x0, y0, x1, y1, q) => { const pts = []; [[x1 - q, y0 + q, -Math.PI / 2], [x1 - q, y1 - q, 0], [x0 + q, y1 - q, Math.PI / 2], [x0 + q, y0 + q, Math.PI]].forEach(k => { for (let i = 0; i <= 4; i++) { const a = k[2] + i / 4 * Math.PI / 2; pts.push([k[0] + Math.cos(a) * q, k[1] + Math.sin(a) * q]); } }); return pts; };
  const rond = (c, r, x0, y0, x1, y1, q, fill, lw) => K.shape(c, r, rondPts(x0, y0, x1, y1, q), fill, lw);
  // un pigeon, de profil (il en faut toujours un qui regarde) ; antenne : celui-là n'est pas un vrai
  function pigeon(c, r, x, y, s, d, antenne) {
    at(c, x, y, 1, () => { c.scale(s * d, s);
      [[-6, 0], [8, 0]].forEach(p => { K.line(c, r, [[p[0], -16], [p[0] + 1, 0]], 5, '#c8513e', 0.5); K.line(c, r, [[p[0] - 7, 1], [p[0] + 9, 1]], 5, '#c8513e', 0.5); });
      K.shape(c, r, [[-30, -30], [-78, -14], [-76, -30], [-26, -52]], '#5d6780', 5); P.forme(c, r, K.ellipsePts(-4, -44, 42, 31, 24), '#a3acc0', '#6f7993', 6);
      K.shape(c, r, [[-34, -52], [6, -58], [20, -40], [-10, -28], [-46, -26]], '#7d879f', 5); K.line(c, r, [[-34, -38], [4, -42]], 3.5, INK, 1);
      K.shape(c, r, [[14, -40], [36, -34], [50, -58], [48, -78], [24, -74]], '#5f8f74', 5); K.blob(c, r, 38, -84, 21, 20, '#8d97ae', 6); K.shape(c, r, [[56, -88], [76, -80], [56, -76]], LAITON, 4);
      K.blob(c, r, 43, -88, 8, 8, RED, 3.5); K.blob(c, r, 44, -88, 3, 3, INK, 0);
      if (antenne) { K.line(c, r, [[32, -102], [26, -128]], 3.5, INK, 1); K.blob(c, r, 25, -131, 6, 6, RED, 3); } });
  }
  // des écailles dans une forme : des rangées d'arcs, quelques-unes plus claires, d'autres plus sombres
  function ecailles(c, r, pts, q, a, b, lw) {
    const xs = pts.map(p => p[0]), ys = pts.map(p => p[1]), x0 = Math.min(...xs), x1 = Math.max(...xs), y0 = Math.min(...ys), y1 = Math.max(...ys);
    c.save(); K.wobblyPath(c, pts, r, 2, true); c.clip(); const g = c.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, a); g.addColorStop(1, b); c.fillStyle = g; c.fillRect(x0 - 4, y0 - 4, x1 - x0 + 8, y1 - y0 + 8);
    for (let j = 0, y = y0 - q; y < y1 + q; j++, y += q * 0.6) for (let x = x0 - q + (j % 2) * q / 2; x < x1 + q; x += q) { const p = K.ellipsePts(x, y, q * 0.5, q * 0.62, 8, 0.05, Math.PI - 0.05), t = r(); if (t < 0.3) { c.save(); c.globalAlpha = 0.32; K.shape(c, r, p.concat([[x - q * 0.5, y]]), t < 0.17 ? '#e6f0a0' : '#173d2b', 0); c.restore(); } K.line(c, r, p, Math.max(1.8, q * 0.075), '#1b3a29', 0.6); }
    c.restore(); if (lw) K.shape(c, r, pts, null, lw);
  }

  // ================================================================== LA RADIO DES NOMBRES
  // l'abri n° 6 : le gros poste de bois sur la table, la feuille devant, la porte blindée et son clavier à droite
  const RADIO = { cadran: [170, 390, 1070, 660], oeil: [620, 350], poupee: [142, 82, 252, 336], feuille: [118, 716, 1122, 900], bouton: [1555, 481, 380, 361], code: [1555, 193], alarmes: [1425, 1555, 1685, 806] };
  function radio(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    // le béton coffré : de grandes banches, les trous des tirants, une coulure de rouille
    P.mur(c, r, 0, 0, 1920, 1100, { c0: '#93a296', c1: '#5b6a65', bh: 168, bw: 420, dens: 0.4, traits: 0.95, fissures: 7, clair: '#dfeede', sombre: '#20302f' });
    for (let y = 0; y < 5; y++) for (let x = 0; x < 10; x++) { K.blob(c, r, 60 + x * 210 + (y % 2) * 100, 120 + y * 168, 6, 6, '#3c4a47', 0); }
    // quelqu'un a voulu poser le papier peint de l'hôtel ; il se décolle
    const pap = [[-20, 30], [742, 30], [748, 108], [716, 150], [738, 214], [700, 262], [716, 372], [-20, 372]];
    c.save(); K.wobblyPath(c, pap, r, 3, true); c.clip(); L.wallpaper(c, 9011, 0, 0, 800, 400, { base: '#c97f62', baseA: 1, stripe: '#b86c52', stripeA: 0.95, lineA: 0.45, motif: LAITON, step: 96 }); for (let i = 0; i < 8; i++) K.almond(c, K.rnd(9012 + i), 48 + i * 96, 84 + (i % 2) * 10, 11, 6, YELLOW, 0, 1); c.restore(); K.shape(c, r, pap, null, 5);
    P.portee(c, x => K.shape(x, r, [[748, 108], [716, 150], [738, 214], [700, 262], [752, 250], [796, 190], [788, 128]], '#000', 0), 8, 12, 8, 0.4); P.forme(c, r, [[748, 108], [716, 150], [738, 214], [700, 262], [752, 250], [796, 190], [788, 128]], '#efe3c6', '#b3a182', 5); K.line(c, r, [[762, 132], [744, 176], [762, 226]], 3, '#8d7c60', 2);
    // les tuyaux du plafond, une vanne
    [[86, 34, '#b5653a'], [112, 16, '#7d8a86']].forEach(t => { c.save(); K.line(c, r, [[-10, t[0]], [1930, t[0]]], t[1] + 9, INK, 1); K.line(c, r, [[-10, t[0]], [1930, t[0]]], t[1], t[2], 1); K.line(c, r, [[-10, t[0] - t[1] * 0.24], [1930, t[0] - t[1] * 0.24]], t[1] * 0.18, 'rgba(255,240,210,0.5)', 1); c.restore(); }); [260, 700, 1190, 1660].forEach(x => box(c, r, x - 13, 62, x + 13, 110, LAITON, 5));
    // la meurtrière : la nuit, la lune, et trois pigeons qui prennent des notes
    P.forme(c, r, [[836, 138], [1190, 138], [1190, 282], [836, 282]], '#aab8ab', '#78877f', 7); P.forme(c, r, [[862, 160], [1164, 160], [1164, 262], [862, 262]], '#1d2a52', '#47598c', 6);
    c.save(); c.beginPath(); c.rect(865, 163, 296, 96); c.clip(); P.etoiles(c, r, 26, 866, 164, 1160, 230, '#f3ead0'); K.blob(c, r, 1112, 192, 20, 20, OS, 3); K.blob(c, r, 1106, 187, 4, 3, '#cfc39f', 0); [[912, 1, 0], [992, 1, 1], [1066, -1, 0]].forEach((p, i) => pigeon(c, r, p[0], 262, 0.62, p[1], p[2])); c.restore();
    // la porte blindée : son bâti, son battant, ses rivets, ses gonds
    P.forme(c, r, [[1222, 128], [1910, 128], [1910, 962], [1222, 962]], '#51605b', '#313c3a', 8);
    const bat = rondPts(1248, 128, 1872, 950, 34); P.portee(c, x => K.shape(x, r, bat, '#000', 0), 10, 12, 12, 0.5); P.forme(c, r, bat, '#a3b39c', '#5f6f66', 9);
    P.dans(c, r, bat, 0, () => { for (let i = 0; i < 80; i++) { const x = 1256 + r() * 610, y = 140 + r() * 800; c.save(); c.globalAlpha = 0.14 + r() * 0.14; K.line(c, r, [[x, y], [x + (r() - 0.5) * 20, y + 20 + r() * 60]], 2 + r() * 3, r() < 0.5 ? '#e9f2dc' : '#26332f', 2); c.restore(); }
      // la bande de danger, tout en bas
      box(c, r, 1240, 874, 1880, 938, '#e8b935', 0); for (let i = -1; i < 12; i++) K.shape(c, r, [[1240 + i * 62, 940], [1290 + i * 62, 872], [1322 + i * 62, 872], [1272 + i * 62, 940]], INK, 0); });
    K.shape(c, r, bat, null, 9); [[1248, 874], [1248, 938]].forEach(p => K.line(c, r, [p, [1872, p[1]]], 5, INK, 1));
    for (let i = 0; i < 9; i++) [1274, 1846].forEach(x => { K.blob(c, r, x, 172 + i * 84, 9, 9, '#c4d0b8', 3.5); K.blob(c, r, x - 2, 169 + i * 84, 3, 3, '#f4f8e8', 0); });
    [250, 760].forEach(y => { P.forme(c, r, [[1860, y - 60], [1908, y - 60], [1908, y + 60], [1860, y + 60]], '#7f8f86', '#3f4d49', 6); [-28, 0, 28].forEach(d => K.line(c, r, [[1862, y + d], [1906, y + d]], 4, INK, 0.5)); });
    // la poignée, à gauche du gros bouton
    box(c, r, 1288, 392, 1312, 416, '#2a3330', 5); box(c, r, 1288, 556, 1312, 580, '#2a3330', 5); K.limb(c, r, [[1300, 384], [1300, 588]], 18, '#c5412d');
    // la réglette du code, au-dessus ; le bâti du gros bouton ; la consigne émaillée ; le socle des trois alarmes
    rond(c, r, 1276, 142, 1834, 246, 16, '#2b3336', 7); box(c, r, 1290, 154, 1820, 234, '#0e1417', 4);
    P.portee(c, x => x.fillRect(1326, 288, 458, 388), 6, 10, 10, 0.45); rond(c, r, 1328, 288, 1782, 674, 22, '#39444a', 7); rond(c, r, 1340, 300, 1770, 662, 16, '#232c31', 4); [[1346, 306], [1764, 306], [1346, 656], [1764, 656]].forEach(p => { K.blob(c, r, p[0], p[1], 7, 7, '#9aa5a0', 3); K.line(c, r, [[p[0] - 4, p[1] - 3], [p[0] + 4, p[1] + 3]], 2.2, INK, 0); });
    L.plaque(c, 9021, 1555, 710, 452, 48, 'UNE SEULE PATTE CHACUN', { size: 22, spacing: 2 });
    rond(c, r, 1352, 836, 1758, 866, 12, '#39444a', 6);
    // la table : de grosses planches, un sous-main de cuir vert
    P.forme(c, r, [[-20, 694], [1196, 694], [1240, 1100], [-20, 1100]], '#8a5832', '#4d2f1e', 9); for (let i = 0; i < 26; i++) { const y = 712 + r() * 360, x = r() * 1000; c.save(); c.globalAlpha = 0.22; K.line(c, r, [[x, y], [x + 120 + r() * 160, y + 3]], 2.6, '#2c1810', 2); c.restore(); } [820, 940].forEach(y => K.line(c, r, [[-20, y], [1212, y]], 3, '#33201a', 2));
    rond(c, r, 60, 708, 1166, 964, 16, '#2f6153', 6); rond(c, r, 72, 718, 1154, 954, 12, null, 2.5); [[60, 708, 1, 1], [1166, 708, -1, 1], [60, 964, 1, -1], [1166, 964, -1, -1]].forEach(q => K.shape(c, r, [[q[0], q[1]], [q[0] + q[2] * 44, q[1]], [q[0], q[1] + q[3] * 44]], LAITON, 4));
    // le poste : un gros meuble de noyer, une bosse au milieu pour l'œil magique
    const corps = [[96, 700], [96, 396], [108, 368], [140, 352], [486, 352], [520, 318], [566, 288], [620, 278], [674, 288], [720, 318], [754, 352], [1100, 352], [1132, 368], [1144, 396], [1144, 700]];
    P.ombre(c, 620, 706, 560, 20, 0.7); P.portee(c, x => K.shape(x, r, corps, '#000', 0), 12, 6, 14, 0.45); P.forme(c, r, corps, '#bd7a3c', '#6f3d1f', 9);
    P.dans(c, r, corps, 0, () => { for (let i = 0; i < 60; i++) { const y = 290 + r() * 410, x = 90 + r() * 800; c.save(); c.globalAlpha = 0.16 + r() * 0.16; K.line(c, r, [[x, y], [x + 90, y + (r() - 0.5) * 10], [x + 200 + r() * 90, y + (r() - 0.5) * 14]], 1.6 + r() * 2.4, '#3d1f12', 3); c.restore(); } });
    K.line(c, r, [[116, 690], [116, 402], [128, 380], [148, 372], [494, 372]], 4, LAITON, 1); K.line(c, r, [[1124, 690], [1124, 402], [1112, 380], [1092, 372], [746, 372]], 4, LAITON, 1);
    K.ring(c, r, 620, 350, 68, 68, 54, 54, LAITON, 6); K.blob(c, r, 620, 350, 53, 53, '#0c1410', 4);
    // le cadran de verre, éclairé par-derrière : les stations où personne n'émet
    rond(c, r, 140, 418, 1100, 646, 26, LAITON, 8); const verre = rondPts(156, 432, 1084, 632, 18); P.forme(c, r, verre, '#ffe9b4', '#eda84e', 6);
    P.dans(c, r, verre, 0, () => { P.lueur(c, 620, 536, 520, '255,248,214', 0.75, 0.5);
      K.line(c, r, [[160, 534], [1080, 534]], 4, '#6b2f16', 0.6); for (let i = 0; i <= 60; i++) { const x = 170 + i * 15, h = i % 10 === 0 ? 24 : i % 5 === 0 ? 17 : 10; K.line(c, r, [[x, 534 - h], [x, 534]], i % 10 ? 2.4 : 4, '#6b2f16', 0.3); }
      for (let i = 0; i <= 6; i++) L.txt(c, ['3', '6', '6', '6', '13', '33', '145'][i], 176 + i * 148, 560, 22, { font: L.TITLE, color: '#6b2f16' });
      [['AGARTHA', 250, 464], ['VATICAN', 420, 486], ['LUNE (STUDIO 2)', 640, 462], ['BIELEFELD', 830, 486], ['ZONE 51', 990, 464], ['ATLANTIDE', 262, 600], ['NULLE PART', 470, 612], ['CAROLE', 640, 598], ['ICI', 790, 612], ['LE PARADIS', 950, 600]].forEach(s => L.txt(c, s[0], s[1], s[2], 25, { font: L.TEXTE, color: '#7c3416', spacing: 1 }));
      c.save(); c.globalAlpha = 0.5; K.shape(c, r, [[200, 432], [330, 432], [230, 632], [100, 632]], 'rgba(255,255,255,0.5)', 0); K.shape(c, r, [[360, 432], [390, 432], [290, 632], [260, 632]], 'rgba(255,255,255,0.4)', 0); c.restore(); });
    K.shape(c, r, verre, null, 5);
    // sous le verre : deux boutons, cinq touches d'ivoire
    [208, 1032].forEach(x => { K.blob(c, r, x, 673, 30, 21, '#4a2a1c', 5); K.blob(c, r, x, 669, 23, 16, LAITON, 4); K.line(c, r, [[x, 669], [x + 9, 658]], 4, INK, 0.5); }); for (let i = 0; i < 5; i++) box(c, r, 498 + i * 50, 655, 542 + i * 50, 692, i === 2 ? RED : OS, 4.5); L.txt(c, 'CAROLE RADIO', 366, 674, 23, { font: L.TEXTE, color: '#f0c65a', spacing: 3 }); L.txt(c, 'GRANDES OREILLES', 874, 674, 20, { font: L.TEXTE, color: '#f0c65a', spacing: 2 });
    // sur le poste, à droite : la petite pancarte
    [884, 1076].forEach(x => K.shape(c, r, [[x - 12, 354], [x + 12, 354], [x + 5, 330], [x - 5, 330]], LAITON, 4)); L.plaque(c, 9022, 980, 318, 276, 46, "ICI, PERSONNE N'ÉCOUTE", { size: 18, spacing: 1 });
    // la feuille où l'on note ; un crayon mâché ; une tasse
    at(c, 620, 808, 1, () => { P.portee(c, x => x.fillRect(-500, -90, 1004, 186), 6, 9, 8, 0.4); P.forme(c, r, [[-502, -92], [470, -94], [502, -62], [502, 94], [-502, 92]], '#fbf5e4', '#e9dfc4', 5); K.shape(c, r, [[470, -94], [470, -62], [502, -62]], '#cfc3a2', 4); for (let i = 0; i < 5; i++) { c.save(); c.globalAlpha = 0.35; K.line(c, r, [[-490, -48 + i * 34], [490, -48 + i * 34]], 2, '#8fa9c4', 0.6); c.restore(); } }, -0.004);
    at(c, 700, 932, 1, () => { K.shape(c, r, [[-170, -10], [120, -10], [120, 10], [-170, 10]], RED, 5); K.shape(c, r, [[120, -10], [162, 0], [120, 10]], '#e7c79a', 4); K.shape(c, r, [[148, -4], [162, 0], [148, 4]], INK, 0); K.line(c, r, [[-160, -2], [112, -2]], 3, '#f08a76', 0.5); box(c, r, -190, -10, -168, 10, LAITON, 4); [[-120, 6], [-96, -8], [-70, 7]].forEach(m => K.blob(c, r, m[0], m[1], 5, 3, '#8d2c30', 2)); }, 0.02);
    P.ombre(c, 30, 800, 60, 14, 0.5); P.forme(c, r, [[-24, 716], [46, 716], [42, 804], [-20, 804]], '#3f6fb0', '#274a7c', 6); K.blob(c, r, 11, 716, 35, 10, '#e8f0f2', 5); K.blob(c, r, 11, 718, 27, 7, '#3a2018', 0); P.oeil(c, r, 12, 764, 19, RED, 1, { lw: 3.5 });
    // un biscuit entamé et ses miettes ; une plume, laissée par un des trois
    K.shape(c, r, K.ellipsePts(214, 930, 30, 24, 22, 0.5, 5.4).concat([[222, 922], [212, 934]]), '#d99a4e', 5.5); [[204, 922], [218, 942], [198, 936]].forEach(p => K.blob(c, r, p[0], p[1], 3, 3, '#7a4a22', 0)); for (let i = 0; i < 12; i++) K.blob(c, r, 250 + r() * 50, 916 + r() * 30, 2 + r() * 2, 2, '#c98f4a', 0);
    at(c, 1040, 932, 1, () => { K.shape(c, r, [[-46, 4], [-20, -13], [20, -12], [46, -2], [20, 10], [-20, 13]], '#a3acc0', 5); K.line(c, r, [[-62, 6], [40, -1]], 3.5, INK, 0.6); [-24, -6, 12].forEach(x => K.line(c, r, [[x, 2], [x + 12, -10]], 2.4, INK, 0.5)); }, -0.12);
    P.lumiere(c, { ombre: '#121a30', force: 0.38, haut: 0.22, bas: 0.08, feux: [{ x: 620, y: 530, r: 900, k: 1, sy: 0.66, c: '255,200,120', a: 0.24 }, { x: 1555, y: 440, r: 640, k: 0.95, sy: 1.1, c: '225,240,215', a: 0.12 }, { x: 270, y: 220, r: 420, k: 0.8, c: '255,214,150', a: 0.12 }, { x: 620, y: 850, r: 800, sy: 0.32, k: 0.95, c: '255,226,180', a: 0.1 }, { x: 1012, y: 200, r: 260, k: 0.7, c: '150,180,240', a: 0.14 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.34, 900, 540, 860, 1380);
  }
  // l'œil magique (140 x 140) : éteint, ou allumé. L'écran n'en montre qu'une part ; plus la voix est proche, plus il se ferme.
  function oeilMagique(c, r, on) {
    K.blob(c, r, 70, 70, 62, 62, on ? '#57d96a' : '#12301d', 5); c.save(); c.beginPath(); c.arc(70, 70, 60, 0, TAU); c.clip(); const g = c.createRadialGradient(70, 70, 14, 70, 70, 62); if (on) { g.addColorStop(0, '#eaffc0'); g.addColorStop(0.5, '#6fe777'); g.addColorStop(1, '#1f9a4a'); } else { g.addColorStop(0, '#1d4a2c'); g.addColorStop(1, '#0a1f13'); } c.fillStyle = g; c.fillRect(0, 0, 140, 140);
    for (let i = 0; i < 40; i++) { const a = i / 40 * TAU; c.save(); c.globalAlpha = on ? 0.3 : 0.2; K.line(c, r, [[70 + Math.cos(a) * 24, 70 + Math.sin(a) * 24], [70 + Math.cos(a) * 58, 70 + Math.sin(a) * 58]], 2, on ? '#0d5a2a' : '#4a8a5c', 0.5); c.restore(); } c.restore();
    K.ring(c, r, 70, 70, 62, 62, 56, 56, null, 5); K.blob(c, r, 70, 70, 20, 20, '#0b0d10', 4); K.blob(c, r, 63, 62, 5, 4, 'rgba(255,255,255,0.75)', 0);
  }
  // la poupée (300 x 400) : une robe rouge, des chaussettes rayées, et un pavillon à la place du visage
  function poupee(c, r) {
    [-1, 1].forEach(s => { K.limb(c, r, [[150 + s * 32, 300], [150 + s * 42, 366]], 24, OS); [318, 336, 354].forEach(y => K.line(c, r, [[150 + s * (33 + (y - 300) * 0.14) - 11, y], [150 + s * (33 + (y - 300) * 0.14) + 11, y + 1]], 7, RED, 0.5)); K.shape(c, r, [[150 + s * 28, 366], [150 + s * 58, 362], [150 + s * 78, 384], [150 + s * 74, 392], [150 + s * 28, 392]], '#2b2430', 6); });
    K.limb(c, r, [[118, 206], [74, 246], [92, 300]], 21, '#f2d6bd'); K.limb(c, r, [[182, 206], [226, 246], [208, 300]], 21, '#f2d6bd'); [[92, 306], [208, 306]].forEach(p => K.blob(c, r, p[0], p[1], 13, 12, '#f2d6bd', 5));
    P.forme(c, r, [[118, 184], [182, 184], [202, 238], [244, 318], [56, 318], [98, 238]], '#dc5540', '#96281c', 8); for (let i = 0; i < 9; i++) K.shape(c, r, K.ellipsePts(68 + i * 20.5, 318, 11, 12, 10, 0, Math.PI), OS, 4); [[126, 240, 104, 306], [150, 244, 150, 308], [174, 240, 196, 306]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 3.5, '#6d1b14', 2)); box(c, r, 100, 226, 200, 242, '#2b2430', 5); K.blob(c, r, 150, 234, 11, 11, LAITON, 4);
    [[106, 200], [194, 200]].forEach(p => K.blob(c, r, p[0], p[1], 23, 21, '#dc5540', 6)); K.shape(c, r, [[116, 180], [150, 200], [184, 180], [176, 208], [150, 214], [124, 208]], OS, 5);
    K.limb(c, r, [[150, 196], [150, 160]], 20, LAITON);
    // le pavillon : huit pétales de laiton autour d'un trou noir, et tout au fond quelque chose qui écoute
    const cx = 150, cy = 96; for (let i = 0; i < 8; i++) { const a = i / 8 * TAU + 0.2; K.blob(c, r, cx + Math.cos(a) * 62, cy + Math.sin(a) * 58, 33, 32, i % 2 ? '#e3b13f' : '#cf9428', 6); }
    const g = c.createRadialGradient(cx, cy, 16, cx, cy, 80); g.addColorStop(0, '#5b2f12'); g.addColorStop(0.45, '#b9791f'); g.addColorStop(1, '#f6d06a'); c.save(); c.beginPath(); c.ellipse(cx, cy, 78, 73, 0, 0, TAU); c.fillStyle = g; c.fill(); c.restore(); for (let i = 0; i < 16; i++) { const a = i / 16 * TAU + 0.2; K.line(c, r, [[cx + Math.cos(a) * 34, cy + Math.sin(a) * 32], [cx + Math.cos(a) * 80, cy + Math.sin(a) * 75]], 3, '#5a3210', 1); }
    K.blob(c, r, cx, cy, 34, 32, '#160d12', 5); P.oeil(c, r, cx, cy, 21, RED, 0.85, { lw: 3 });
    // le nœud, planté de travers
    at(c, 206, 30, 1, () => { [-1, 1].forEach(s => K.shape(c, r, [[0, 0], [s * 40, -22], [s * 44, 18]], RED, 6)); K.blob(c, r, 0, 0, 11, 11, '#f08a76', 5); }, 0.45);
  }
  // une alarme (160 x 170) : le gyrophare, éteint ou allumé
  function alarme(c, r, on) {
    if (on) P.lueur(c, 80, 78, 78, '255,90,60', 0.85); box(c, r, 24, 128, 136, 158, '#2b3336', 6); box(c, r, 36, 114, 124, 132, LAITON, 5);
    const p = [[42, 116], [42, 66], [54, 38], [80, 26], [106, 38], [118, 66], [118, 116]]; P.forme(c, r, p, on ? '#ff8a66' : '#8d3a30', on ? '#d92c1c' : '#4d1c1c', 7); K.shape(c, r, [[64, 112], [64, 74], [80, 62], [96, 74], [96, 112]], on ? '#fff0c0' : '#6a2a26', 4); K.line(c, r, [[54, 100], [54, 64], [64, 46]], 6, on ? 'rgba(255,255,255,0.85)' : 'rgba(255,255,255,0.35)', 1);
  }
  // le gros bouton rouge (400 x 380), de face : un collier rayé de noir et de jaune, un dôme ; sous les pattes, il s'enfonce et s'allume
  function grosBouton(c, r, on) {
    K.shape(c, r, K.ellipsePts(208, 204, 184, 170, 48), 'rgba(0,0,0,0.45)', 0); P.forme(c, r, K.ellipsePts(200, 190, 184, 172, 48), '#f3c84b', '#c08a22', 9);
    c.save(); c.beginPath(); c.ellipse(200, 190, 180, 168, 0, 0, TAU); c.clip(); for (let i = 0; i < 14; i++) { const a = i / 14 * TAU, p = (b, q) => [200 + Math.cos(b) * 190 * q, 190 + Math.sin(b) * 178 * q]; K.shape(c, r, [p(a, 0.7), p(a + 0.1, 1.02), p(a + 0.33, 1.02), p(a + 0.23, 0.7)], INK, 0); } c.restore();
    K.shape(c, r, K.ellipsePts(200, 190, 184, 172, 48), null, 9); K.shape(c, r, K.ellipsePts(200, 192, 146, 136, 44), '#2a1512', 7);
    if (on) P.lueur(c, 200, 192, 150, '255,120,70', 0.55);
    const y = on ? 200 : 180, w = on ? 126 : 134, h = on ? 116 : 124; if (!on) K.shape(c, r, K.ellipsePts(200, 200, 134, 124, 44), '#8d2118', 7);
    P.forme(c, r, K.ellipsePts(200, y, w, h, 44), on ? '#ff9468' : '#f0604a', on ? '#dd3a22' : '#b52d20', 9); K.shape(c, r, K.ellipsePts(200, y, w - 26, h - 24, 40), null, 3.5);
    K.line(c, r, [[116, y - 34], [140, y - 70], [186, y - 90], [226, y - 90]], 13, on ? 'rgba(255,255,255,0.75)' : 'rgba(255,255,255,0.55)', 1.5); K.blob(c, r, 262, y - 76, 9, 7, on ? 'rgba(255,255,255,0.75)' : 'rgba(255,255,255,0.55)', 0);
  }
  // le doigt de quelqu'un (200 x 260) : un gant blanc, sans nom
  function gant(c, r) {
    P.forme(c, r, [[62, 262], [66, 196], [142, 196], [150, 262]], '#2b2430', '#0f0b14', 6); K.shape(c, r, [[56, 212], [58, 188], [148, 188], [152, 212]], OS, 6);
    K.limb(c, r, [[86, 140], [82, 34]], 34, '#fffdf6'); K.shape(c, r, K.ellipsePts(104, 156, 46, 42, 22), '#fffdf6', 7); K.shape(c, r, K.ellipsePts(92, 142, 26, 22, 14), '#fffdf6', 0); [[122, 122], [140, 136], [148, 158]].forEach(p => K.blob(c, r, p[0], p[1], 15, 14, '#fffdf6', 6)); K.limb(c, r, [[66, 168], [46, 142], [54, 118]], 22, '#fffdf6'); K.shape(c, r, K.ellipsePts(98, 162, 32, 24, 14), '#fffdf6', 0); [[92, 150, 90, 178], [106, 150, 108, 180], [120, 152, 124, 176]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 4, '#a9a08a', 1));
  }
  // la porte du bunker, ouverte (688 x 834, posée en 1222, 128) : derrière, exactement la même pièce, sa radio, sa poupée, et sa porte ouverte
  function bunkerOuvert(c, r, fond) {
    P.forme(c, r, [[6, 8], [694, 8], [694, 842], [6, 842]], '#51605b', '#313c3a', 8);
    // l'épaisseur du béton : quatre joues autour du passage
    const O = [32, 14, 656, 834], I = [84, 62, 604, 772]; box(c, r, O[0], O[1], O[2], O[3], '#1b2222', 0);
    [[[O[0], O[1]], [O[2], O[1]], [I[2], I[1]], [I[0], I[1]], '#4d5c58', '#2f3b39'], [[O[0], O[1]], [I[0], I[1]], [I[0], I[3]], [O[0], O[3]], '#8c9d92', '#5d6d65'], [[O[2], O[1]], [I[2], I[1]], [I[2], I[3]], [O[2], O[3]], '#6d7d74', '#46544f'], [[O[0], O[3]], [I[0], I[3]], [I[2], I[3]], [O[2], O[3]], '#b9c4b0', '#7f8d81']].forEach(q => P.forme(c, r, q.slice(0, 4), q[4], q[5], 6));
    [0.2, 0.5, 0.8].forEach(u => { [[O[0], I[0]], [O[2], I[2]]].forEach(q => K.blob(c, r, (q[0] + q[1]) / 2, lerp(60, 790, u), 8, 9, '#c4d0b8', 3.5)); });
    c.save(); c.beginPath(); c.rect(I[0], I[1], I[2] - I[0], I[3] - I[1]); c.clip();
    // le plafond et ses tuyaux, le plancher et ses planches : tout file vers le mur du fond
    const B = [74, 236, 614, 540], mx = 344; box(c, r, 60, 50, 640, 790, '#5b3a24', 0); P.forme(c, r, [[-120, 40], [810, 40], [B[2], B[1]], [B[0], B[1]]], '#5f706b', '#87988c', 5); [-250, -90, 90, 250].forEach((d, i) => { K.line(c, r, [[mx + d * 1.9, 40], [mx + d, B[1]]], i % 3 ? 15 : 9, INK, 1); K.line(c, r, [[mx + d * 1.9, 40], [mx + d, B[1]]], i % 3 ? 9 : 4, i % 3 ? '#b5653a' : '#93a59e', 1); });
    P.forme(c, r, [[-160, 800], [850, 800], [B[2], B[3]], [B[0], B[3]]], '#a86d3e', '#6e4226', 5); for (let i = -6; i <= 6; i++) K.line(c, r, [[mx + i * 86, 800], [mx + i * 45, B[3]]], 3.5, '#3d2316', 1); [590, 668].forEach(y => K.line(c, r, [[60, y], [640, y]], 2.5, '#3d2316', 1.5));
    if (fond) c.drawImage(fond, B[0], B[1], B[2] - B[0], B[3] - B[1]); K.shape(c, r, [[B[0], B[1]], [B[2], B[1]], [B[2], B[3]], [B[0], B[3]]], null, 5);
    // une ampoule au bout de son fil ; et quelqu'un qui attendait que la porte s'ouvre
    K.line(c, r, [[344, 40], [344, 150]], 5, INK, 1.5); K.shape(c, r, [[330, 146], [358, 146], [354, 168], [334, 168]], '#2b3336', 5); K.blob(c, r, 344, 186, 20, 22, '#fff0b0', 5); P.lueur(c, 344, 190, 190, '255,236,170', 0.6, 0.9);
    P.ombre(c, 206, 602, 52, 10, 0.55); pigeon(c, r, 200, 600, 1.02, 1, 1); P.lueur(c, 344, 410, 420, '255,226,160', 0.42, 0.9); c.restore(); K.shape(c, r, [[I[0], I[1]], [I[2], I[1]], [I[2], I[3]], [I[0], I[3]]], null, 7);
    // le battant, rabattu à droite, vu par la tranche : le volant dépasse
    P.portee(c, x => K.shape(x, r, [[650, 20], [700, -14], [700, 864], [650, 828]], '#000', 0), -10, 6, 12, 0.5); P.forme(c, r, [[650, 20], [704, -14], [704, 864], [650, 828]], '#c2d0ba', '#74857a', 8); [120, 300, 540, 720].forEach(y => K.blob(c, r, 680, y, 8, 11, '#eef4e2', 3.5)); K.ring(c, r, 668, 424, 17, 86, 9, 72, '#c5412d', 5); K.line(c, r, [[668, 344], [668, 504]], 6, '#c5412d', 1);
    P.lumiere(c, { ombre: '#121a30', force: 0.3, haut: 0.14, bas: 0.14, feux: [{ x: 344, y: 420, r: 520, k: 1, sy: 1.2, c: '255,214,150', a: 0.2 }] }); P.matiere(c, { pigment: 0.3, grain: 0.45 });
  }
  // la pièce telle qu'on la voit de loin : le décor, sa poupée, son œil vert, et dans sa porte la pièce d'après
  function bunkerFond(prof) {
    const f = document.createElement('canvas'); f.width = 1920; f.height = 1080; const c = f.getContext('2d'); radio(c, K.rnd(9001)); at(c, 142, 82, 0.84, () => poupee(c, K.rnd(9033))); at(c, 567, 297, 106 / 140, () => oeilMagique(c, K.rnd(9031), 1));
    if (prof > 0) { const g = document.createElement('canvas'); g.width = 700; g.height = 850; bunkerOuvert(g.getContext('2d'), K.rnd(9037), bunkerFond(prof - 1)); c.drawImage(g, 1216, 120); }
    return f;
  }
  const porteBunker = (c, r) => bunkerOuvert(c, r, bunkerFond(2));
  // la porte ouverte (460 x 420) : derrière, la même pièce, la même radio, et une autre porte
  function porteOuverte(c, r) {
    const piece = (x, y, w, h, n) => { const X = u => x + u * w, Y = v => y + v * h; c.save(); c.beginPath(); c.rect(x, y, w, h); c.clip(); P.ciel(c, y, y + h, [[0, '#8b9a8e'], [1, '#55645f']], x, x + w); box(c, r, X(-0.05), Y(-0.05), X(0.5), Y(0.42), '#c97f62', Math.max(1, w * 0.008)); for (let i = 0; i < 5; i++) K.line(c, r, [[X(0.05 + i * 0.1), Y(0)], [X(0.05 + i * 0.1), Y(0.42)]], w * 0.03, '#b86c52', 0.5); box(c, r, X(-0.05), Y(0.72), X(1.05), Y(1.05), '#7a4c2b', w * 0.012);
      K.shape(c, r, [[X(0.06), Y(0.76)], [X(0.06), Y(0.44)], [X(0.24), Y(0.42)], [X(0.32), Y(0.34)], [X(0.4), Y(0.42)], [X(0.58), Y(0.44)], [X(0.58), Y(0.76)]], '#a9662f', w * 0.014); box(c, r, X(0.1), Y(0.5), X(0.54), Y(0.66), '#ffdf9a', w * 0.01); K.line(c, r, [[X(0.36), Y(0.5)], [X(0.36), Y(0.66)]], w * 0.012, RED, 0.3); K.blob(c, r, X(0.32), Y(0.42), w * 0.03, w * 0.03, '#57d96a', w * 0.008);
      if (n > 0) { box(c, r, X(0.68), Y(0.18), X(0.95), Y(0.84), '#313c3a', w * 0.014); piece(X(0.71), Y(0.23), w * 0.21, h * 0.58, n - 1); } else box(c, r, X(0.68), Y(0.18), X(0.95), Y(0.84), '#7f8f86', w * 0.014); c.restore(); };
    P.ombre(c, 230, 404, 210, 14, 0.5); P.forme(c, r, [[92, 14], [448, 14], [448, 402], [92, 402]], '#51605b', '#313c3a', 9); piece(120, 40, 300, 350, 2); box(c, r, 120, 40, 420, 390, null, 7);
    // le battant, ouvert vers nous : la tranche épaisse, le volant
    P.forme(c, r, [[118, 26], [12, 2], [12, 418], [118, 396]], '#a3b39c', '#5f6f66', 9); K.shape(c, r, [[118, 26], [134, 30], [134, 392], [118, 396]], '#3f4d49', 6); [[30, 34], [30, 386], [100, 48], [100, 374]].forEach(p => K.blob(c, r, p[0], p[1], 7, 8, '#c4d0b8', 3)); K.ring(c, r, 64, 210, 34, 58, 24, 46, RED, 5); [0, 1, 2].forEach(i => { const a = i / 3 * Math.PI + 0.3; K.line(c, r, [[64 - Math.cos(a) * 28, 210 - Math.sin(a) * 50], [64 + Math.cos(a) * 28, 210 + Math.sin(a) * 50]], 8, INK, 0.5); K.line(c, r, [[64 - Math.cos(a) * 28, 210 - Math.sin(a) * 50], [64 + Math.cos(a) * 28, 210 + Math.sin(a) * 50]], 4, RED, 0.5); }); K.blob(c, r, 64, 210, 9, 13, LAITON, 4);
  }

  // ================================================================== LE DIRECT DU PAPE REPTILIEN
  // la régie : ma caméra à gauche, l'antenne à droite, la console en bas avec le gros bouton
  const PAPE = { camera: [100, 120, 1000, 676], antenne: [1110, 150, 1800, 576], bouton: [960, 852], pellicule: [150, 806, 100, 92], ampoules: [1224, 1364, 1504, 1644, 800], scandales: [1330, 1420, 1510, 640] };
  const PEAU = '#eab691', PEAU2 = '#cd9270', RIDE = '#9a5c44', BLANC = '#fbf5e6', BLANC2 = '#d3c8aa', VERT = '#8cc063', VERT2 = '#3f7d49', VERTI = '#1b3a29';
  // le Pape, de la taille au bout de la mitre (240 x 330 autour de (0, 0), les pieds en bas) : un vieux monsieur, personne en particulier
  function pape(c, r, k) {
    P.forme(c, r, [[-96, 150], [-90, 40], [-58, 4], [-30, -8], [30, -8], [58, 4], [90, 40], [96, 150]], '#f0c04a', '#b57a22', 7); K.shape(c, r, [[-26, -6], [26, -6], [40, 150], [-40, 150]], BLANC, 6); [-1, 1].forEach(s => { K.line(c, r, [[s * 34, 2], [s * 52, 150]], 6, RED, 1); [40, 78, 116].forEach(y => K.shape(c, r, [[s * 68, y - 11], [s * 68 + 9, y], [s * 68, y + 11], [s * 68 - 9, y]], RED, 3)); });
    K.shape(c, r, K.ellipsePts(0, -48, 44, 50, 24), PEAU, 6); [-1, 1].forEach(s => { K.blob(c, r, s * 45, -46, 9, 13, PEAU, 5); K.line(c, r, [[s * 8, -66], [s * 20, -72], [s * 32, -66]], 7, BLANC, 1); K.blob(c, r, s * 19, -54, 5, 6, INK, 0); K.line(c, r, [[s * 26, -36], [s * 34, -26]], 3, RIDE, 1); }); K.shape(c, r, [[-9, -46], [9, -46], [13, -28], [-13, -28]], '#dc9a77', 4);
    if (k) K.blob(c, r, 0, -14, 15, 11, '#5a1d1d', 4); else K.line(c, r, [[-15, -15], [0, -11], [15, -15]], 5, INK, 1);
    P.forme(c, r, [[-50, -84], [-56, -126], [-34, -178], [0, -214], [34, -178], [56, -126], [50, -84]], BLANC, BLANC2, 7); box(c, r, -50, -98, 50, -80, LAITON, 5); K.line(c, r, [[0, -206], [0, -98]], 9, LAITON, 0.6); [-26, 26].forEach(x => K.shape(c, r, [[x, -152], [x + 8, -140], [x, -128], [x - 8, -140]], RED, 3)); [-34, 0, 34].forEach((x, i) => K.blob(c, r, x, -89, 5, 5, i === 1 ? RED : BLUE, 2.5));
    // les mains : il lit son papier, ou il bénit
    K.limb(c, r, [[-74, 40], [-72, 84], [-34, 66]], 26, '#e0a93a'); K.blob(c, r, -30, 62, 13, 11, PEAU, 5);
    if (k) { K.limb(c, r, [[74, 46], [110, 30], [112, -20]], 26, '#e0a93a'); K.blob(c, r, 112, -34, 14, 14, PEAU, 5); K.limb(c, r, [[108, -42], [106, -66]], 8, PEAU); K.limb(c, r, [[117, -42], [118, -68]], 8, PEAU); } else { K.limb(c, r, [[74, 40], [72, 84], [34, 66]], 26, '#e0a93a'); K.blob(c, r, 30, 62, 13, 11, PEAU, 5); }
    at(c, k ? -20 : 0, 46, 1, () => { K.shape(c, r, [[-34, -25], [34, -25], [31, 23], [-31, 23]], '#fffdf4', 4.5); [-13, -2, 9].forEach(y => K.line(c, r, [[-23, y], [21, y]], 2.4, '#8a8278', 0.8)); }, k ? -0.14 : 0);
  }
  // le même, sans sa peau : un lézard en chape, la mitre de travers, les bras au ciel, et une mouche au bout de la langue
  function reptile(c, r) {
    [[-62, 30, -0.9], [62, 30, 0.9], [-78, 74, -1.1], [78, 74, 1.1]].forEach(p => at(c, p[0], p[1], 1, () => P.forme(c, r, [[-13, 12], [0, -36], [13, 12]], '#c9ec86', '#3f7d49', 5), p[2]));
    P.forme(c, r, [[-96, 150], [-90, 40], [-58, 4], [-30, -8], [30, -8], [58, 4], [90, 40], [96, 150]], '#f0c04a', '#b57a22', 7); ecailles(c, r, [[-26, -10], [26, -10], [44, 150], [-44, 150]], 20, '#b9dd84', '#6fa85c', 6);
    [-1, 1].forEach(s => { K.shape(c, r, [[s * 24, -4], [s * 50, 4], [s * 60, 60], [s * 42, 54], [s * 48, 92], [s * 34, 84]], '#f0c04a', 5); [78, 116].forEach(y => K.shape(c, r, [[s * 72, y - 11], [s * 72 + 9, y], [s * 72, y + 11], [s * 72 - 9, y]], RED, 3));
      K.limb(c, r, [[s * 72, 36], [s * 108, 0], [s * 104, -58]], 26, '#e0a93a'); K.blob(c, r, s * 104, -76, 17, 16, VERT, 6); [-0.7, 0, 0.7].forEach(a => at(c, s * 104 + Math.sin(a) * 15, -76 - Math.cos(a) * 14, 1, () => { K.line(c, r, [[0, 0], [0, -16]], 15, INK, 0.5); K.line(c, r, [[0, 2], [0, -14]], 8, VERT, 0.5); K.shape(c, r, [[-5, -15], [0, -31], [5, -15]], '#f3ead0', 3); }, a)); });
    // la tête : plate et large, les yeux sur les côtés
    ecailles(c, r, [[-58, -20], [-72, -52], [-60, -86], [-28, -100], [28, -100], [60, -86], [72, -52], [58, -20], [30, 6], [0, 12], [-30, 6]], 19, VERT, VERT2, 7);
    [-1, 1].forEach(s => { K.blob(c, r, s * 50, -82, 24, 23, '#f3c92c', 6); K.shape(c, r, [[s * 50 - 5, -82], [s * 50, -101], [s * 50 + 5, -82], [s * 50, -63]], INK, 0); K.blob(c, r, s * 50 - 9, -90, 4, 4, '#fff', 0); K.blob(c, r, s * 9, -66, 3.5, 3.5, INK, 0); });
    K.shape(c, r, [[-58, -48], [-30, -42], [0, -40], [30, -42], [58, -48], [46, -16], [22, 0], [0, 4], [-22, 0], [-46, -16]], '#5a1d1d', 6); [-40, -24, -8, 8, 24, 40].forEach(x => K.shape(c, r, [[x - 6, -43], [x + 6, -43], [x, -31]], '#fffbe9', 2.5));
    const l = [[0, -14], [-46, 8], [-104, -14], [-150, -72]]; K.line(c, r, l, 19, INK, 1); K.line(c, r, l, 11, '#e04a35', 1); [[-172, -84], [-150, -98]].forEach(q => { K.line(c, r, [[-150, -72], q], 12, INK, 0.5); K.line(c, r, [[-149, -70], q], 6, '#e04a35', 0.5); });
    at(c, -166, -104, 0.42, () => { [-1, 1].forEach(s => { [-14, 2, 16].forEach(y => K.line(c, r, [[s * 8, y], [s * 34, y - 8], [s * 42, y + 10]], 6, INK, 0.6)); }); K.blob(c, r, 0, 6, 17, 26, '#3a3a52', 7); K.blob(c, r, 0, -20, 14, 12, '#2b2430', 6); [-1, 1].forEach(s => { K.blob(c, r, s * 9, -28, 9, 10, RED, 4); at(c, s * 17, 4, 1, () => K.blob(c, r, 0, 8, 12, 30, 'rgba(230,240,250,0.9)', 5), -s * 0.5); }); }, 0.5);
    at(c, 20, -92, 0.92, () => { P.forme(c, r, [[-50, 6], [-56, -36], [-34, -88], [0, -124], [34, -88], [56, -36], [50, 6]], BLANC, BLANC2, 7); box(c, r, -50, -8, 50, 10, LAITON, 5); K.line(c, r, [[0, -116], [0, -8]], 9, LAITON, 0.6); [-26, 26].forEach(x => K.shape(c, r, [[x, -62], [x + 8, -50], [x, -38], [x - 8, -50]], RED, 3)); [-34, 0, 34].forEach((x, i) => K.blob(c, r, x, 1, 5, 5, i === 1 ? RED : BLUE, 2.5)); }, 0.3);
  }
  // la foule, vue de dos : des chapeaux, des parapluies, des chaises pliantes, une pancarte
  function foule(c, r, y0, y1, w) {
    const cols = ['#8d2c30', '#3f6fb0', '#c7973f', '#4f7a72', '#6b3f52', '#2b2430', '#b5653a']; for (let k = 0; k < 4; k++) { const y = lerp(y0, y1, k / 3), s = 0.55 + k * 0.2; for (let x = -20 + (k % 2) * 24 * s; x < w + 30; x += 50 * s) { const col = cols[Math.floor(r() * 7)], yy = y + (r() - 0.5) * 10; K.shape(c, r, [[x - 26 * s, yy + 60 * s], [x - 24 * s, yy + 24 * s], [x, yy + 14 * s], [x + 24 * s, yy + 24 * s], [x + 26 * s, yy + 60 * s]], cols[Math.floor(r() * 7)], 4 * s + 1); K.blob(c, r, x, yy, 16 * s, 18 * s, r() < 0.5 ? '#5a3a28' : r() < 0.5 ? '#e4c9a0' : '#9a9088', 4 * s + 1); if (r() < 0.35) { K.blob(c, r, x, yy - 6 * s, 25 * s, 6 * s, col, 3.5 * s + 1); K.shape(c, r, [[x - 14 * s, yy - 7 * s], [x - 12 * s, yy - 25 * s], [x + 12 * s, yy - 25 * s], [x + 14 * s, yy - 7 * s]], col, 3.5 * s + 1); } } }
  }
  // le plan large de l'antenne (900 x 556) : il lit, il bénit, il n'a plus sa peau
  function balcon(c, r, k) {
    c.save(); c.beginPath(); c.rect(0, 0, 900, 556); c.clip(); P.ciel(c, 0, 420, [[0, '#6fa8c9'], [1, '#e8dcb6']], 0, 900); P.nuage(c, K.rnd(9201), 90, 90, 170, 46, OS, 4); P.nuage(c, K.rnd(9202), 830, 130, 150, 40, OS, 4);
    const q = K.rnd(9203); K.shape(c, q, [[-20, 414], [920, 414], [920, 580], [-20, 580]], '#c9b489', 5); [[40, 414, 70, 96], [820, 414, 78, 120], [890, 414, 60, 84]].forEach(b => { P.forme(c, q, [[b[0] - b[2] / 2, b[1]], [b[0] - b[2] / 2, b[1] - b[3]], [b[0], b[1] - b[3] - 26], [b[0] + b[2] / 2, b[1] - b[3]], [b[0] + b[2] / 2, b[1]]], '#d9a88a', '#b57f68', 5); [-14, 14].forEach(d => box(c, q, b[0] + d - 6, b[1] - b[3] + 16, b[0] + d + 6, b[1] - b[3] + 38, '#5a3a4a', 2.5)); }); P.forme(c, q, [[130, -20], [770, -20], [770, 470], [130, 470]], '#e9dcba', '#b9a888', 6); [170, 262, 638, 730].forEach(x => P.colonne(c, q, x, 40, 400, 46, { c0: '#f3e8ca', c1: '#a5957a', lw: 5 })); K.shape(c, q, [[110, 24], [790, 24], [790, 52], [110, 52]], '#f3e8ca', 5);
    K.shape(c, q, P.archePts(450, 420, 270, 372, false), '#c9b88f', 6); K.shape(c, q, P.archePts(450, 420, 232, 340, false), '#2a1a22', 5); c.save(); K.wobblyPath(c, P.archePts(450, 420, 230, 338, false), q, 1, true); c.clip(); P.rideau(c, q, 326, 420, 70, 430, { c0: '#a5342b', c1: '#5a1a20', lw: 4 }); P.rideau(c, q, 574, 480, 70, 430, { c0: '#a5342b', c1: '#5a1a20', lw: 4 }); c.restore();
    at(c, 450, 318, 0.95, () => k === 2 ? reptile(c, K.rnd(9204)) : pape(c, K.rnd(9204), k));
    box(c, q, 210, 396, 690, 422, '#f6ecd0', 6); for (let i = 0; i < 12; i++) { const x = 236 + i * 39; K.shape(c, q, [[x - 9, 424], [x + 9, 424], [x + 14, 446], [x + 7, 470], [x - 7, 470], [x - 14, 446]], '#e4d7b2', 4); }
    P.forme(c, q, [[330, 408], [570, 408], [564, 520], [450, 542], [336, 520]], '#c13c2c', '#7c211c', 6); K.line(c, q, [[338, 512], [450, 533], [562, 512]], 7, LAITON, 1); K.ring(c, q, 450, 464, 34, 36, 26, 28, LAITON, 4); K.line(c, q, [[434, 476], [440, 456], [456, 462], [450, 446], [464, 448]], 6, '#8cc063', 1); K.line(c, q, [[464, 448], [472, 444]], 3, RED, 0.4);
    if (k === 2) { // la queue, par-dessus la rambarde
      const bord = [[532, 352], [568, 344], [608, 352], [644, 386], [654, 440], [632, 488], [590, 510], [562, 502], [574, 487], [604, 470], [614, 438], [602, 410], [576, 397], [534, 397]]; P.portee(c, x => K.shape(x, q, bord, '#000', 0), 4, 8, 8, 0.4); ecailles(c, q, bord, 18, VERT, VERT2, 7); [[566, 337, -0.05], [612, 347, 0.4], [648, 380, 0.9], [662, 430, 1.5], [645, 480, 2.2]].forEach(p => at(c, p[0], p[1], 1, () => P.forme(c, q, [[-11, 8], [0, -20], [11, 8]], '#c9ec86', '#3f7d49', 4.5), p[2])); }
    else [[250, 392, 1], [664, 392, -1]].forEach(p => pigeon(c, K.rnd(9205), p[0], p[1], 0.42, p[2], 0));
    foule(c, K.rnd(9206), 482, 560, 900);
    if (k === 2) [[92, 398, -0.5, '#c7973f'], [196, 352, 0.4, '#3f6fb0'], [300, 420, 0.9, '#8d2c30'], [694, 330, -0.3, '#4f7a72'], [604, 434, 0.6, '#2b2430']].forEach(h => at(c, h[0], h[1], 1, () => { K.shape(c, q, [[-13, -4], [-11, -23], [11, -23], [13, -4]], h[3], 4.5); K.blob(c, q, 0, -2, 25, 6, h[3], 4.5); }, h[2]));   // les chapeaux en l'air
    at(c, 806, 406, 1, () => { K.line(c, q, [[0, 136], [0, 0]], 9, INK, 0.5); K.line(c, q, [[0, 136], [0, 0]], 5, '#a87a42', 0.5); K.shape(c, q, [[-66, -40], [66, -44], [64, 16], [-64, 14]], '#fffdf4', 5); L.txt(c, "JE L'AI VU", 0, -24, 24, { font: L.TEXTE, color: RED }); L.txt(c, 'MUER', 0, 0, 26, { font: L.TEXTE, color: RED }); }, 0.06);
    P.lueur(c, 450, 200, 420, '255,240,200', 0.25); P.matiere(c, { pigment: 0.35, grain: 0.35 }); c.restore();
  }
  // les gros plans (900 x 556). cam : 0 l'œil, 1 la main, 2 la bouche, 3 la mitre. e : 0 rien, 1 la peau glisse, 2 et 3 une fausse alerte.
  const rides = (c, r, L2) => L2.forEach(l => K.line(c, r, l[0], l[1], RIDE, 2));
  function gros(c, r, cam, e) {
    c.save(); c.beginPath(); c.rect(0, 0, 900, 556); c.clip();
    const main = [grosOeil, grosMain, grosBouche, grosMitre][cam]; main(c, r, e); P.matiere(c, { pigment: 0.35, grain: 0.35 }); c.restore();
  }
  function grosOeil(c, r, e) {
    P.ciel(c, 0, 556, [[0, PEAU], [1, PEAU2]], 0, 900); c.save(); c.globalAlpha = 0.35; K.blob(c, r, 690, 480, 190, 90, '#e07a5c', 0); c.restore();
    // l'arête du nez, à gauche
    P.forme(c, r, [[-20, 120], [96, 150], [120, 260], [150, 400], [196, 580], [-20, 580]], '#dc9f7a', '#b87a5a', 0); K.line(c, r, [[92, 150], [118, 260], [148, 400], [194, 570]], 7, RIDE, 3);
    if (e === 1) { // la peau s'ouvre : des écailles tout autour de l'œil
      const bord = [[214, 236], [270, 166], [372, 178], [470, 142], [590, 160], [676, 130], [770, 176], [826, 260], [806, 356], [846, 430], [764, 512], [640, 486], [540, 526], [420, 484], [310, 500], [258, 420], [200, 350]];
      P.portee(c, x => K.shape(x, r, bord, '#000', 0), 0, 10, 10, 0.45); ecailles(c, r, bord, 44, VERT, VERT2, 8); [[270, 166, 372, 178, 300, 120], [676, 130, 770, 176, 748, 104], [764, 512, 640, 486, 700, 548], [258, 420, 200, 350, 176, 412]].forEach(f => K.shape(c, r, [[f[0], f[1]], [f[4], f[5]], [f[2], f[3]]], '#f3c9a8', 6)); }
    // le bandeau de la mitre
    P.forme(c, r, [[-20, -20], [920, -20], [920, 72], [-20, 96]], BLANC, BLANC2, 8); K.line(c, r, [[-20, 74], [920, 50]], 16, INK, 0.6); K.line(c, r, [[-20, 74], [920, 50]], 9, LAITON, 0.6); [90, 280, 470, 660, 850].forEach((x, i) => { const y = 32 - x * 0.012; K.shape(c, r, [[x, y - 22], [x + 20, y], [x, y + 22], [x - 20, y]], i % 2 ? BLUE : RED, 5); K.blob(c, r, x - 5, y - 7, 4, 4, 'rgba(255,255,255,0.8)', 0); });
    // le sourcil, en broussaille
    for (let i = 0; i < 46; i++) { const t = i / 45, x = lerp(262, 700, t), y = 206 - Math.sin(t * Math.PI) * 44 + (r() - 0.5) * 14, d = lerp(-26, 46, t); K.line(c, r, [[x, y + 18], [x + d * 0.5, y - 6], [x + d + 14, y - 22 - r() * 16]], 9, INK, 2); } for (let i = 0; i < 46; i++) { const t = i / 45, x = lerp(262, 700, t), y = 206 - Math.sin(t * Math.PI) * 44 + (r() - 0.5) * 14, d = lerp(-26, 46, t); K.line(c, r, [[x, y + 16], [x + d * 0.5, y - 6], [x + d + 12, y - 20 - r() * 14]], 5, i % 3 ? BLANC : '#cfc5ae', 2); }
    if (e === 2) { // il cligne
      K.shape(c, r, [[250, 336], [340, 270], [470, 246], [600, 270], [690, 338], [600, 372], [470, 386], [340, 372]], '#e2a37d', 0); K.line(c, r, [[246, 340], [340, 376], [470, 392], [600, 376], [694, 340]], 11, INK, 1); for (let i = 0; i < 11; i++) { const t = i / 10, x = lerp(290, 650, t); K.line(c, r, [[x, 362 + Math.sin(t * Math.PI) * 26], [x + (t - 0.5) * 40, 396 + Math.sin(t * Math.PI) * 32]], 5, INK, 0.6); } K.line(c, r, [[300, 300], [470, 268], [640, 300]], 5, RIDE, 2); }
    else { P.oeil(c, r, 470, 326, 224, e === 1 ? '#f3c92c' : BLUE, 0.96, { lw: 11, blanc: e === 1 ? '#efe9a4' : '#fdf8ec', fente: e === 1, dx: e === 3 ? 0.3 : 0 }); K.blob(c, r, (e === 3 ? 537 : 470) - 32, 292, 16, 14, 'rgba(255,255,255,0.9)', 0);
      if (e !== 1) { [[-0.8, 0], [0.85, 0.1], [0.72, -0.35], [-0.66, 0.35]].forEach(v => K.line(c, r, [[470 + v[0] * 214, 326 + v[1] * 60], [470 + v[0] * 170, 326 + v[1] * 90], [470 + v[0] * 142, 326 + v[1] * 70]], 3, '#d9654c', 2)); K.line(c, r, [[262, 270], [360, 208 + 34], [470, 224], [590, 240], [690, 282]], 6, RIDE, 2); } }
    if (e !== 1) rides(c, r, [[[[700, 330], [780, 300], [846, 262]], 5], [[[704, 348], [790, 346], [862, 330]], 5], [[[694, 368], [780, 392], [850, 400]], 5], [[[276, 420], [400, 470], [560, 470], [680, 424]], 6], [[[320, 474], [450, 512], [590, 502]], 4]]);
    if (e === 3) { // une mouche se promène
      at(c, 706, 418, 1.5, () => { [-1, 1].forEach(s => [[-14, 24, -26], [2, 32, 0], [16, 26, 26]].forEach(l => K.line(c, r, [[s * 8, l[0]], [s * l[1], l[0] + l[2] * 0.4 - 6], [s * (l[1] + 10), l[0] + l[2]]], 4, INK, 0.6))); K.blob(c, r, 0, 6, 17, 26, '#3a3a52', 5); K.blob(c, r, 0, -20, 14, 12, '#2b2430', 5); [-1, 1].forEach(s => { K.blob(c, r, s * 9, -28, 8, 9, RED, 3.5); at(c, s * 15, 4, 1, () => K.blob(c, r, 0, 8, 10, 27, 'rgba(230,240,250,0.85)', 4), -s * 0.4); }); }, 0.7); }
  }
  // une main levée : x, y du creux de la paume. o : col, col2, griffes, croise
  function mainLevee(c, r, o) {
    const co = o.col, F = (a, b, m, w) => { K.line(c, r, [a, m, b], w + 11, INK, 1); K.line(c, r, [a, m, b], w - 5, co, 1); };
    if (o.croise) { F([500, 292], [440, 92], [488, 190], 46); F([444, 296], [500, 82], [452, 190], 46); } else { F([438, 296], [420, o.long ? 60 : 92], [426, 190], 46); F([502, 292], [506, o.long ? 34 : 74], [506, 180], 47); }
    K.shape(c, r, [[404, 300], [420, 268], [560, 262], [596, 318], [592, 410], [556, 470], [452, 474], [412, 420]], co, 9); if (o.ecailles) ecailles(c, r, [[414, 306], [426, 280], [552, 274], [584, 322], [580, 406], [550, 458], [458, 462], [424, 414]], 34, VERT, VERT2, 0);
    // l'annulaire et l'auriculaire repliés, la bague, le pouce qui les tient
    [[548, 282, 30, 40], [590, 312, 26, 36]].forEach(f => { K.shape(c, r, K.ellipsePts(f[0], f[1], f[2], f[3], 20), co, 8); if (o.ecailles) ecailles(c, r, K.ellipsePts(f[0], f[1], f[2] - 5, f[3] - 5, 20), 24, VERT, VERT2, 0); });
    K.ring(c, r, 548, 262, 34, 13, 26, 7, LAITON, 5); P.forme(c, r, [[526, 252], [536, 226], [560, 226], [570, 252], [548, 268]], '#ff6a4c', '#a31c14', 6); K.line(c, r, [[538, 236], [546, 230]], 5, 'rgba(255,255,255,0.85)', 0.5);
    F([418, 404], [532, 334], [456, 344], 40); if (!o.ecailles) { rides(c, r, [[[[442, 430], [500, 424], [556, 396]], 5], [[[470, 456], [540, 444]], 4]]); } else { [[420, 60, -0.06], [506, 34, 0.02], [532, 334, 1.1]].forEach(g => at(c, g[0], g[1], 1, () => K.shape(c, r, [[-17, 8], [0, -58], [17, 8]], '#f3ead0', 6), g[2])); [[430, 120, 210], [506, 100, 200]].forEach(f => { for (let y = f[1]; y < f[2]; y += 22) K.line(c, r, K.ellipsePts(f[0], y, 17, 10, 6, 0.2, Math.PI - 0.2), 3.5, VERTI, 0.5); }); }
  }
  function grosMain(c, r, e) {
    P.ciel(c, 0, 400, [[0, '#7fb2cc'], [1, '#e9dcb6']], 0, 900); P.nuage(c, r, 150, 120, 220, 60, OS, 5); P.nuage(c, r, 780, 90, 200, 54, OS, 5); foule(c, K.rnd(9211), 380, 440, 900);
    // le balcon : le marbre, le velours, la frange
    box(c, r, -20, 440, 920, 492, '#f3e8ca', 8); P.forme(c, r, [[-20, 486], [920, 486], [920, 580], [-20, 580]], '#c13c2c', '#7c211c', 7); for (let i = 0; i < 31; i++) K.line(c, r, [[i * 30, 488], [i * 30, 512]], 8, i % 2 ? LAITON : '#f0c65a', 0.5);
    at(c, 0, e === 3 ? 92 : 0, 1, () => {
      // la manche : le brocart, la dentelle
      P.forme(c, r, [[560, 640], [470, 560], [440, 480], [586, 446], [700, 500], [800, 640]], '#f0c04a', '#b57a22', 9); [[560, 540], [620, 590], [690, 560]].forEach(p => K.shape(c, r, [[p[0], p[1] - 20], [p[0] + 15, p[1]], [p[0], p[1] + 20], [p[0] - 15, p[1]]], RED, 4)); for (let i = 0; i < 7; i++) K.blob(c, r, 436 + i * 26, 484 - i * 6, 21, 21, BLANC, 6); K.shape(c, r, [[430, 486], [444, 452], [588, 420], [604, 448]], BLANC, 7); for (let i = 0; i < 6; i++) K.blob(c, r, 452 + i * 26, 468 - i * 6, 4, 4, INK, 0);
      mainLevee(c, r, e === 1 ? { col: '#7db35a', ecailles: true, long: true } : { col: PEAU, croise: e === 2 });
      if (e === 3) { // une perruche, verte, tout à fait normale
        at(c, 462, 78, 1.05, () => { K.shape(c, r, [[-8, 14], [-30, 104], [-8, 98], [10, 20]], '#3f8f4e', 6); P.forme(c, r, K.ellipsePts(0, -30, 36, 54, 24), '#a4d65a', '#4f9a4a', 7); K.shape(c, r, [[-34, -44], [-6, -52], [2, -4], [-26, 26]], '#3f8f4e', 6); K.blob(c, r, 8, -88, 30, 28, '#f3d84c', 7); K.shape(c, r, [[30, -94], [52, -82], [32, -70]], '#e0702f', 5); K.blob(c, r, 14, -94, 6, 6, INK, 0); K.blob(c, r, 12, -96, 2, 2, '#fff', 0); K.blob(c, r, 20, -78, 6, 5, BLUE, 0); [-10, 12].forEach(x => K.line(c, r, [[x, 20], [x + 2, 34]], 7, '#e0702f', 0.5)); }); }
    });
  }
  function grosBouche(c, r, e) {
    P.ciel(c, 0, 556, [[0, PEAU], [1, PEAU2]], 0, 900); c.save(); c.globalAlpha = 0.3; [[110, 220], [800, 220]].forEach(p => K.blob(c, r, p[0], p[1], 150, 100, '#e07a5c', 0)); c.restore();
    if (e === 1) { const bord = [[150, 150], [260, 120], [350, 160], [450, 132], [560, 164], [660, 122], [760, 170], [800, 280], [760, 380], [690, 468], [560, 520], [440, 500], [330, 524], [214, 462], [130, 370], [104, 250]]; P.portee(c, x => K.shape(x, r, bord, '#000', 0), 0, 10, 10, 0.45); ecailles(c, r, bord, 44, VERT, VERT2, 8); [[150, 150, 104, 250, 84, 170], [660, 122, 760, 170, 740, 92], [690, 468, 560, 520, 660, 540]].forEach(f => K.shape(c, r, [[f[0], f[1]], [f[4], f[5]], [f[2], f[3]]], '#f3c9a8', 6)); }
    // le bas du nez
    P.forme(c, r, [[330, -20], [570, -20], [604, 60], [580, 108], [520, 104], [450, 124], [380, 104], [320, 108], [296, 60]], '#e2a681', '#c98968', 8); [[372, 88], [528, 88]].forEach(p => K.blob(c, r, p[0], p[1], 26, 13, '#5a2c22', 0));
    if (e !== 1) rides(c, r, [[[[296, 110], [240, 190], [218, 290], [240, 370]], 7], [[[604, 110], [660, 190], [684, 290], [660, 370]], 7], [[[360, 440], [450, 462], [540, 440]], 5], [[[150, 240], [130, 330], [160, 420]], 4], [[[770, 240], [790, 330], [760, 420]], 4]]);
    const ouvert = e === 1 ? 86 : e === 3 ? 44 : 58, lev = e === 1 ? '#4f8a4a' : '#cf6f5e';
    K.shape(c, r, [[270, 288], [350, 250], [420, 234], [450, 246], [480, 234], [550, 250], [630, 288], [590, 300 + ouvert], [450, 330 + ouvert], [310, 300 + ouvert]], lev, 9); K.shape(c, r, [[302, 290], [380, 272], [450, 278], [520, 272], [598, 290], [560, 284 + ouvert], [450, 302 + ouvert], [340, 284 + ouvert]], '#3d1216', 7);
    // les dents : bien rangées, ou pas du tout
    if (e === 1) { for (let i = 0; i < 9; i++) { const x = 330 + i * 30; K.shape(c, r, [[x - 13, 278], [x + 13, 278], [x + 1, 324]], '#fffbe9', 4.5); if (i > 0 && i < 8) K.shape(c, r, [[x - 12, 366 + Math.sin(i / 8 * Math.PI) * 14], [x + 12, 366 + Math.sin(i / 8 * Math.PI) * 14], [x, 332 + Math.sin(i / 8 * Math.PI) * 10]], '#fffbe9', 4.5); } }
    else { K.shape(c, r, [[334, 288], [450, 280], [566, 288], [552, 314], [450, 316], [348, 314]], '#fffbe9', 5); [380, 414, 450, 486, 520].forEach(x => K.line(c, r, [[x, 285], [x, 315]], 3, '#a89f8a', 0.4)); }
    if (e === 1) { // la langue : longue, et fourchue
      const p = [[450, 372], [520, 396], [620, 372], [690, 300], [742, 216]]; K.line(c, r, p, 42, INK, 2); K.line(c, r, p, 30, '#d9402c', 2); [[742, 216, 730, 140], [742, 216, 812, 176]].forEach(l => { K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 28, INK, 1); K.line(c, r, [[l[0] - 4, l[1] + 6], [l[2], l[3]]], 16, '#d9402c', 1); }); K.line(c, r, [[460, 370], [540, 384], [630, 350], [700, 276]], 4, '#ff9a80', 2); }
    if (e === 2) { // il se lèche les babines
      K.shape(c, r, [[470, 344], [520, 330], [580, 290], [612, 226], [660, 214], [684, 250], [652, 320], [580, 372], [500, 384]], '#ef8f8a', 9); K.line(c, r, [[520, 356], [596, 312], [650, 246]], 5, '#c4605c', 1); }
    if (e === 3) { // une feuille de salade
      P.forme(c, r, [[430, 330], [470, 318], [540, 340], [600, 326], [640, 370], [700, 380], [690, 430], [730, 480], [660, 486], [630, 530], [570, 490], [510, 500], [500, 440], [440, 420]], '#b5dd6a', '#5fa045', 8); K.line(c, r, [[450, 340], [540, 400], [660, 460]], 6, '#e9f5c0', 1); [[520, 386, 560, 352], [560, 414, 548, 466], [600, 432, 650, 398], [610, 436, 612, 496]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 4, '#e9f5c0', 1)); }
    // le menton, le col, le micro
    if (e !== 1) K.line(c, r, [[330, 500], [450, 528], [570, 500]], 7, RIDE, 2); P.forme(c, r, [[-20, 510], [180, 530], [330, 580], [-20, 580]], BLANC, BLANC2, 8); P.forme(c, r, [[920, 510], [740, 530], [600, 580], [920, 580]], BLANC, BLANC2, 8);
    at(c, 170, 470, 1, () => { K.limb(c, r, [[-60, 130], [-16, 40]], 24, '#2b2430'); P.forme(c, r, K.ellipsePts(0, 0, 54, 62, 26), '#8a93a0', '#4d5563', 9); for (let i = -2; i <= 2; i++) { K.line(c, r, [[-50, i * 20], [50, i * 20]], 3, INK, 1); K.line(c, r, [[i * 20, -58], [i * 20, 58]], 3, INK, 1); } K.shape(c, r, [[-58, 30], [58, 22], [58, 46], [-58, 54]], RED, 6); L.txt(c, 'CAROLE TV', 0, 38, 17, { font: L.TITLE, color: OS }); }, 0.3);
  }
  function grosMitre(c, r, e) {
    P.ciel(c, 0, 460, [[0, '#6fa8c9'], [1, '#e9dcb6']], 0, 900); P.nuage(c, r, 140, 110, 230, 62, OS, 5); P.nuage(c, r, 770, 150, 210, 56, OS, 5); foule(c, K.rnd(9221), 350, 470, 900); box(c, r, -20, 486, 920, 580, '#f3e8ca', 8);
    // la chape, de dos : l'or, les losanges, le galon
    P.forme(c, r, [[110, 580], [150, 440], [260, 372], [370, 340], [530, 340], [640, 372], [750, 440], [790, 580]], '#f0c04a', '#b57a22', 10); for (let j = 0; j < 3; j++) for (let i = 0; i < 9; i++) { const x = 190 + i * 65 + (j % 2) * 32, y = 420 + j * 56; if (Math.abs(x - 450) < 270 - (2 - j) * 70) K.shape(c, r, [[x, y - 17], [x + 13, y], [x, y + 17], [x - 13, y]], RED, 4); }
    // la nuque et les oreilles
    const vert = e === 1, dy = vert ? -26 : 0; if (vert) { ecailles(c, r, [[372, 366], [356, 250], [380, 190], [520, 190], [544, 250], [528, 366]], 34, VERT, VERT2, 9); } else { P.forme(c, r, [[376, 356], [360, 250], [382, 196], [518, 196], [540, 250], [524, 356]], PEAU, PEAU2, 9); [-1, 1].forEach(s => { K.blob(c, r, 450 + s * 96, 252, 21, 32, PEAU, 8); K.line(c, r, [[450 + s * 98, 236], [450 + s * 104, 256], [450 + s * 94, 268]], 4, RIDE, 1); }); for (let i = 0; i < 22; i++) { const x = 376 + i * 7; K.line(c, r, [[x, 232], [x + (x - 450) * 0.06, 278 + r() * 14]], 8, i % 3 ? BLANC : '#cfc5ae', 1); } rides(c, r, [[[[392, 312], [450, 322], [508, 312]], 5], [[[398, 334], [450, 342], [502, 334]], 4]]); }
    K.shape(c, r, [[330, 372], [390, 340], [450, 334], [510, 340], [570, 372], [520, 392], [450, 398], [380, 392]], BLANC, 8);
    if (vert) { // la crête se dresse, et déchire la chape
      [[450, 222, 50], [450, 292, 70], [450, 366, 84], [450, 446, 94], [450, 530, 96]].forEach((p, i) => { P.forme(c, r, [[p[0] - 34 - i * 2, p[1] + 50], [p[0] + 12, p[1] - p[2] * 0.72], [p[0] + 36 + i * 2, p[1] + 50]], '#c9ec86', '#3f7d49', 8); });
      // et la queue, qui n'était pas prévue au programme
      const bord = [[640, 600], [700, 500], [770, 430], [800, 340], [778, 262], [726, 236], [690, 262], [700, 292], [728, 286], [742, 322], [716, 392], [640, 452], [560, 560], [560, 600]]; P.portee(c, x => K.shape(x, r, bord, '#000', 0), 6, 10, 8, 0.4); ecailles(c, r, bord, 32, VERT, VERT2, 9); [[752, 462, 0.9], [796, 392, 0.4], [806, 312, -0.1], [770, 244, -0.8]].forEach(q => at(c, q[0], q[1], 1, () => K.shape(c, r, [[-6, 18], [30, 0], [-6, -18]], '#c9ec86', 6), -q[2] * 0.6)); [[404, 392], [410, 470], [498, 400], [500, 480]].forEach(p => K.line(c, r, [[p[0], p[1]], [p[0] + (p[0] < 450 ? -26 : 26), p[1] + 34]], 6, '#7c4a12', 2)); }
    // la mitre : deux pointes, le galon, les deux rubans
    const mitre = () => { P.forme(c, r, [[-108, 0], [-124, -70], [-92, -146], [0, -232], [92, -146], [124, -70], [108, 0]], BLANC, BLANC2, 10); K.line(c, r, [[-118, -86], [0, -190], [118, -86]], 5, '#b3a584', 2); K.line(c, r, [[0, -220], [0, -28]], 22, INK, 0.5); K.line(c, r, [[0, -218], [0, -28]], 14, LAITON, 0.5); box(c, r, -114, -34, 114, 4, LAITON, 8); [-80, -28, 28, 80].forEach((x, i) => K.shape(c, r, [[x, -28], [x + 13, -15], [x, -2], [x - 13, -15]], i % 2 ? BLUE : RED, 4)); [-1, 1].forEach(s => { K.shape(c, r, [[s * 62 - 17, 0], [s * 62 + 17, 0], [s * 70 + 22, 128], [s * 70 - 20, 128]], BLANC, 7); K.line(c, r, [[s * 70 - 18, 108], [s * 70 + 20, 108]], 8, LAITON, 0.5); [-14, -4, 6, 16].forEach(d => K.line(c, r, [[s * 70 + d, 130], [s * 71 + d, 144]], 4, LAITON, 0.5)); }); };
    if (e === 3) { // un coup de vent : dessous, il gardait une pomme pour quatre heures
      K.shape(c, r, K.ellipsePts(450, 206, 82, 60, 26, Math.PI, TAU).concat([[532, 214], [368, 214]]), PEAU, 9); K.line(c, r, [[414, 176], [440, 166]], 6, 'rgba(255,255,255,0.7)', 1); P.forme(c, r, [[450, 100], [482, 88], [506, 108], [500, 146], [474, 162], [450, 156], [426, 162], [400, 146], [394, 108], [418, 88]], '#a9d75c', '#4f9a3c', 8); K.line(c, r, [[450, 100], [456, 74]], 7, '#5b3a26', 1); K.shape(c, r, [[458, 82], [492, 64], [484, 88]], '#3f8f4e', 5); K.blob(c, r, 424, 112, 8, 10, 'rgba(255,255,255,0.6)', 0);
      at(c, 624, 196, 0.98, mitre, 0.55); [[250, 96, 340, 84], [226, 134, 330, 124], [270, 170, 350, 160]].forEach(l => K.line(c, r, [[l[0], l[1]], [(l[0] + l[2]) / 2, l[1] - 12], [l[2], l[3]]], 5, '#fffdf4', 2)); }
    else at(c, 450 + (vert ? 14 : 0), 232 + dy, 1, mitre, vert ? 0.09 : 0);
    if (e === 2) pigeon(c, r, 452, 6 + 112, 1.02, 1, 0);
  }
  // la régie
  function regie(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    // le mur : le papier peint de l'hôtel, en bleu nuit
    Fo.murHotel(c, r, 9101, 700, 760, { base: '#3f5f7c', stripe: '#36536e', frise: 82 });
    const M = PAPE.camera, A = PAPE.antenne;
    // mon moniteur : un gros poste gris-vert, ses boutons, un voyant
    P.portee(c, x => x.fillRect(M[0] - 58, M[1] - 24, M[2] - M[0] + 116, M[3] - M[1] + 70), 12, 18, 16, 0.5); P.forme(c, r, rondPts(M[0] - 58, M[1] - 32, M[2] + 58, M[3] + 50, 34), '#9fb0a4', '#5b6c66', 9); rond(c, r, M[0] - 26, M[1] - 14, M[2] + 26, M[3] + 16, 22, '#1e2527', 6); box(c, r, M[0], M[1], M[2], M[3], '#0d1512', 5);
    for (let i = 0; i < 18; i++) K.line(c, r, [[M[0] + 10 + i * 13, M[3] + 26], [M[0] + 10 + i * 13, M[3] + 42]], 4, INK, 0.4); [0, 1, 2].forEach(i => { K.blob(c, r, M[2] - 20 - i * 46, M[3] + 34, 13, 13, i ? LAITON : RED, 4); });
    // le poste de l'antenne : de la bakélite rouge, et son enseigne
    P.portee(c, x => x.fillRect(A[0] - 44, A[1] - 24, A[2] - A[0] + 88, A[3] - A[1] + 60), 12, 18, 16, 0.5); P.forme(c, r, rondPts(A[0] - 44, A[1] - 30, A[2] + 44, A[3] + 34, 34), '#c5452f', '#7c281f', 9); rond(c, r, A[0] - 20, A[1] - 14, A[2] + 20, A[3] + 14, 20, '#2a1d20', 6); box(c, r, A[0], A[1], A[2], A[3], '#0d1512', 5);
    // l'enseigne lumineuse, au-dessus
    K.line(c, r, [[1300, 60], [1300, 92]], 6, INK, 0.5); K.line(c, r, [[1610, 60], [1610, 92]], 6, INK, 0.5); rond(c, r, 1262, 76, 1648, 128, 12, '#5a1a18', 6); P.lueur(c, 1455, 102, 190, '255,120,80', 0.45, 0.3); L.txt(c, "À L'ANTENNE", 1455, 103, 36, { font: L.TITLE, color: '#ffd9a8', spacing: 6 });
    // la tablette sous l'antenne : le compte des scandales (les ampoules sont des pièces)
    rond(c, r, 1120, 626, 1590, 700, 14, '#2b3336', 6); L.txt(c, 'SCANDALES', 1222, 665, 28, { font: L.TEXTE, color: '#ffb59a', spacing: 2 });
    // la console : un grand pupitre incliné, des rangées de boutons, des aiguilles
    P.portee(c, x => x.fillRect(-20, 742, 1960, 60), 0, -10, 12, 0.5); P.forme(c, r, [[-30, 744], [1950, 744], [1950, 1100], [-30, 1100]], '#c9b98f', '#8f7c58', 9); box(c, r, -30, 732, 1950, 758, L.WOOD, 7);
    const petits = [RED, LAITON, '#4f8f5c', BLUE, OS]; for (let j = 0; j < 2; j++) for (let i = 0; i < 9; i++) { const x = 34 + (i % 3) * 32, y = 786 + Math.floor(i / 3) * 34 + j * 104; if (j < 2) K.blob(c, r, x, y, 11, 10, petits[(i * 3 + j) % 5], 4); }
    // la pellicule des preuves : une bande noire, ses trous
    P.portee(c, x => x.fillRect(136, 778, 628, 150), 4, 8, 8, 0.4); box(c, r, 136, 778, 764, 926, '#1c1820', 7); for (let i = 0; i < 20; i++) [789, 915].forEach(y => box(c, r, 146 + i * 31, y - 6, 162 + i * 31, y + 6, '#c9b98f', 0)); for (let i = 0; i < 6; i++) box(c, r, 150 + i * 100, 806, 250 + i * 100 - 8, 898, '#39323f', 4);
    L.txt(c, 'PREUVES', 450, 950, 27, { font: L.TEXTE, color: INK, spacing: 6 });
    // le puits du gros bouton
    K.blob(c, r, 960, 868, 150, 90, '#6d5c3c', 8); K.blob(c, r, 960, 862, 132, 78, '#2b2430', 6); for (let i = 0; i < 24; i++) { const a = i / 24 * TAU; K.shape(c, r, [[960 + Math.cos(a) * 134, 865 + Math.sin(a) * 80], [960 + Math.cos(a + 0.13) * 134, 865 + Math.sin(a + 0.13) * 80], [960 + Math.cos(a + 0.13) * 149, 867 + Math.sin(a + 0.13) * 89], [960 + Math.cos(a) * 149, 867 + Math.sin(a) * 89]], i % 2 ? '#e8b935' : INK, 0); }
    // le pupitre des quatre doigts : quatre culots d'ampoule, leur plaque
    P.portee(c, x => x.fillRect(1156, 776, 556, 190), 4, 8, 8, 0.4); rond(c, r, 1156, 776, 1712, 968, 18, '#2f3a40', 7); rond(c, r, 1168, 788, 1700, 956, 12, null, 2.5); [[1176, 796], [1692, 796], [1176, 948], [1692, 948]].forEach(p => K.blob(c, r, p[0], p[1], 5, 5, LAITON, 2.5));
    // à droite : deux aiguilles qui tremblent, un café, un mot
    [[1800, 800]].forEach(p => { rond(c, r, p[0] - 70, p[1] - 34, p[0] + 74, p[1] + 50, 10, '#2b2430', 6); K.shape(c, r, K.ellipsePts(p[0], p[1] + 34, 58, 54, 18, Math.PI, TAU), '#fdf3d4', 4); K.line(c, r, [[p[0], p[1] + 32], [p[0] + 30, p[1] - 6]], 5, RED, 0.4); });
    at(c, 1812, 912, 1, () => { P.portee(c, x => x.fillRect(-72, -44, 146, 92), 3, 6, 6, 0.35); K.shape(c, r, [[-74, -46], [72, -48], [74, 40], [-72, 46]], '#f3d84c', 4); L.txt(c, 'NE PAS FILMER', 0, -19, 19, { font: L.TEXTE }); L.txt(c, 'LA QUEUE', 0, 10, 29, { font: L.TEXTE, color: RED }); }, -0.07);
    P.lumiere(c, { ombre: '#121830', force: 0.4, haut: 0.24, bas: 0.06, feux: [{ x: 550, y: 400, r: 760, k: 0.95, sy: 0.8, c: '170,215,235', a: 0.12 }, { x: 1455, y: 360, r: 620, k: 0.95, sy: 0.85, c: '255,190,150', a: 0.16 }, { x: 960, y: 860, r: 1100, sy: 0.24, k: 1, c: '255,226,170', a: 0.16 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.3, 960, 560, 880, 1400);
  }
  // le gros bouton rouge (320 x 260) : levé, ou enfoncé
  function bouton(c, r, on) { const y = on ? 24 : 0; K.shape(c, r, K.ellipsePts(160, 150, 112, 66, 34, 0, Math.PI).concat(K.ellipsePts(160, 100 + y, 112, 66, 34, Math.PI, 0)), '#7f2016', 9); P.forme(c, r, K.ellipsePts(160, 100 + y, 112, 66, 34), on ? '#ff7a55' : '#e8503a', on ? '#c9301f' : '#b32c1e', 9); K.shape(c, r, K.ellipsePts(160, 98 + y, 84, 47, 30), null, 4); K.line(c, r, [[84, 82 + y], [116, 58 + y], [166, 48 + y]], 10, 'rgba(255,255,255,0.55)', 1); at(c, 160, 104 + y, 1, () => { c.scale(1, 0.74); P.forme(c, r, rondPts(-46, -26, 46, 34, 9), OS, '#e2d3ac', 6); K.shape(c, r, [[-20, -26], [-13, -42], [13, -42], [20, -26]], OS, 6); K.blob(c, r, 0, 4, 22, 22, '#2b2430', 6); K.blob(c, r, 0, 4, 11, 11, '#7fb2cc', 0); K.blob(c, r, -4, 0, 4, 4, '#fff', 0); K.blob(c, r, 33, -13, 5, 5, RED, 3); }); }
  // une ampoule (120 x 160) : éteinte, ou allumée
  function ampoule(c, r, on) { if (on) P.lueur(c, 60, 62, 60, '255,232,140', 0.95); P.forme(c, r, [[44, 122], [40, 100], [22, 78], [18, 50], [34, 24], [60, 14], [86, 24], [102, 50], [98, 78], [80, 100], [76, 122]], on ? '#fffbd8' : '#a9aea6', on ? '#ffd24a' : '#6d7470', 7); K.line(c, r, [[48, 96], [46, 62], [60, 74], [74, 62], [72, 96]], 4, on ? '#d9762c' : INK, 0.6); K.line(c, r, [[34, 58], [40, 38]], 6, 'rgba(255,255,255,0.8)', 0.6); box(c, r, 42, 120, 78, 148, LAITON, 5); [129, 138].forEach(y => K.line(c, r, [[43, y], [77, y]], 3, INK, 0.4)); }
  // un voyant de scandale (100 x 100) : éteint, ou allumé
  function voyant(c, r, on) { if (on) P.lueur(c, 50, 50, 50, '255,90,60', 0.9); K.blob(c, r, 50, 50, 30, 30, LAITON, 5); P.forme(c, r, K.ellipsePts(50, 50, 22, 22, 20), on ? '#ff9a72' : '#6d2a24', on ? '#e0301c' : '#3f1614', 4); K.blob(c, r, 43, 42, 6, 5, on ? 'rgba(255,255,255,0.9)' : 'rgba(255,255,255,0.35)', 0); }
  // un petit poste qui montre l'œil, pour le compte rendu (460 x 340)
  function petitPoste(c, r, e) { P.ombre(c, 230, 322, 190, 12, 0.5); [120, 340].forEach(x => K.line(c, r, [[x, 296], [x + (x < 230 ? -16 : 16), 326]], 14, INK, 0.5)); K.line(c, r, [[196, 34], [150, 4]], 7, INK, 0.5); K.line(c, r, [[264, 34], [318, 2]], 7, INK, 0.5); P.forme(c, r, rondPts(14, 30, 446, 304, 34), '#c5452f', '#7c281f', 9); rond(c, r, 34, 48, 368, 284, 22, '#2a1d20', 6); c.save(); K.wobblyPath(c, rondPts(44, 58, 358, 274, 18), r, 1, true); c.clip(); c.translate(26, 58); c.scale(0.39, 0.39); grosOeil(c, r, e); c.restore(); rond(c, r, 44, 58, 358, 274, 18, null, 6); [98, 150].forEach(y => { K.blob(c, r, 406, y, 19, 19, LAITON, 5); K.line(c, r, [[406, y], [415, y - 11]], 4, INK, 0.4); }); for (let i = 0; i < 5; i++) K.line(c, r, [[388, 200 + i * 15], [426, 200 + i * 15]], 5, INK, 0.4); }
  // une chaise pliante, en plein vol (340 x 340)
  function chaise(c, r) { at(c, 170, 172, 1, () => { [[-120, 118, 40, -128], [-76, 128, 84, -118]].forEach(l => K.limb(c, r, [[l[0], l[1]], [l[2], l[3]]], 15, '#8d97a0')); [[96, 124, -34, -30], [138, 112, 8, -40]].forEach(l => K.limb(c, r, [[l[0], l[1]], [l[2], l[3]]], 15, '#6d7680')); P.forme(c, r, [[-62, 6], [70, -16], [100, 22], [-34, 46]], '#e9b56a', '#a8692f', 7); [[-48, 20, 84, -2], [-40, 34, 92, 10]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 3, '#6d3f1c', 1)); [[8, -126, 92, -138, 82, -112, 0, -100], [-8, -92, 74, -104, 64, -78, -18, -66]].forEach(q => P.forme(c, r, [[q[0], q[1]], [q[2], q[3]], [q[4], q[5]], [q[6], q[7]]], '#e9b56a', '#c08444', 6)); }, -0.28); [[34, 60, 78, 74], [22, 104, 60, 112], [262, 292, 300, 312], [284, 254, 318, 264]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 7, OS, 1)); }

  Object.assign(window.minijeux, { RADIO, radio, oeilMagique, poupee, alarme, grosBouton, gant, porteOuverte, porteBunker, PAPE, regie, balcon, gros, bouton2: bouton, ampoule, voyant, petitPoste, chaise });
})();
