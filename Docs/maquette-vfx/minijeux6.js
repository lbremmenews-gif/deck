// Les événements en mini-jeux, lot 6 (demande de Loïc du 24 décembre 2026, 13 h 20) : La Porte des Étables. Suite de minijeux5.js.
// Export : minijeuxkit.js. Les signes : signes.js. Écrans : CombatScreen.LiveGames6.cs. Règles : Rules/Flow/LiveGame6.cs. Les places en capitales sont recopiées dans le C#.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture, S = window.signes;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, YELLOW = K.YELLOW;
  const OS = '#f3ead0', LAITON = '#d9a531', TAU = Math.PI * 2;
  const lerp = (a, b, t) => a + (b - a) * t, pol = (cx, cy, q, a) => [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };
  const alpha = (c, a, fn) => { c.save(); c.globalAlpha = a; fn(); c.restore(); };
  // un morceau d'anneau : entre deux rayons et deux angles
  const part = (cx, cy, q0, q1, a0, a1, n) => arc(cx, cy, q1, q1, a0, a1, n).concat(arc(cx, cy, q0, q0, a1, a0, n));
  // plusieurs formes, un seul contour
  const union = (c, r, formes, fill, lw) => { formes.forEach(p => K.shape(c, r, p, fill, lw * 2)); formes.forEach(p => { c.save(); K.wobblyPath(c, p, r, 0.6, true); c.fillStyle = fill; c.fill(); c.restore(); }); };

  // ================================================================== LA PORTE DES ÉTABLES
  // sous le Carole Hotel, un grand anneau de pierre et d'eau, debout dans une niche ; à gauche un chariot à bagages porte la tablette, à droite l'ardoise
  const PORTE = { cx: 960, cy: 532, eau: 266, anneau: 404, cadre: 446, chevron: 436, signe: 333, ardoise: [1530, 214, 1880, 806], tablette: [226, 566] };

  function chariot(c, r) {
    c.save(); c.translate(-10, 0); c.scale(0.983, 1);
    P.ombre(c, 240, 902, 220, 20, 0.6); const tube = (pts, w) => { K.line(c, r, pts, w + 9, INK, 0.8); K.line(c, r, pts, w, LAITON, 0.8); K.line(c, r, pts.map(p => [p[0] - w * 0.22, p[1] - 1]), w * 0.28, '#ffe9a6', 0.8); };
    // les roues, puis le plateau et son tapis
    [[96, 890], [384, 890]].forEach(q => { K.blob(c, r, q[0], q[1], 24, 24, '#221d28', 6); K.blob(c, r, q[0], q[1], 10, 10, LAITON, 4); });
    // l'arrière de la cage, plus sombre
    alpha(c, 0.75, () => { K.line(c, r, [[104, 842], [104, 330]].concat(arc(240, 330, 136, 96, Math.PI, TAU, 14)).concat([[376, 842]]), 14, INK, 1); K.line(c, r, [[104, 842], [104, 330]].concat(arc(240, 330, 136, 96, Math.PI, TAU, 14)).concat([[376, 842]]), 7, '#a87a28', 1); });
    P.forme(c, r, [[92, 806], [388, 806], [430, 850], [50, 850]], '#c9452f', '#8e2d25', 6); alpha(c, 0.55, () => { K.line(c, r, [[104, 816], [378, 816]], 3, YELLOW, 1); K.line(c, r, [[72, 840], [410, 840]], 3, YELLOW, 1); });
    P.forme(c, r, [[46, 850], [434, 850], [434, 876], [46, 876]], '#e8bd52', '#a9762a', 7);
    // les deux montants et l'arceau, une boule en haut
    tube([[62, 852], [62, 320]].concat(arc(240, 320, 178, 118, Math.PI, TAU, 18)).concat([[418, 852]]), 13);
    [[62, 846], [418, 846]].forEach(q => K.blob(c, r, q[0], q[1], 13, 9, LAITON, 5)); K.blob(c, r, 240, 194, 15, 15, LAITON, 6); c.restore();
  }
  function ardoise(c, r) {
    const [x0, y0, x1, y1] = PORTE.ardoise; [x0 + 50, x1 - 50].forEach(x => { K.line(c, r, [[x, 60], [x, y0]], 7, INK, 0.6); K.line(c, r, [[x, 60], [x, y0]], 3, '#a4a08e', 0.6); });
    alpha(c, 0.35, () => { c.filter = 'blur(10px)'; box(c, r, x0 + 14, y0 + 18, x1 + 14, y1 + 18, '#1a1430', 0); c.filter = 'none'; });
    P.forme(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], '#b9834f', '#7a4d2d', 8); P.forme(c, r, [[x0 + 20, y0 + 20], [x1 - 20, y0 + 20], [x1 - 20, y1 - 20], [x0 + 20, y1 - 20]], '#33443f', '#1f2d2b', 6);
    for (let i = 0; i < 16; i++) { const x = x0 + 40 + r() * (x1 - x0 - 90), y = y0 + 44 + r() * (y1 - y0 - 100); alpha(c, 0.05 + r() * 0.06, () => { c.filter = 'blur(5px)'; K.line(c, r, [[x, y], [x + 60 + r() * 80, y - 14 + r() * 28]], 16 + r() * 22, OS, 3); c.filter = 'none'; }); }
    [[x0 + 10, y0 + 10], [x1 - 10, y0 + 10], [x0 + 10, y1 - 10], [x1 - 10, y1 - 10]].forEach(q => K.blob(c, r, q[0], q[1], 4, 4, INK, 0));
    // la rigole, une craie, une éponge
    P.forme(c, r, [[x0 + 24, y1 - 10], [x1 - 24, y1 - 10], [x1 - 14, y1 + 12], [x0 + 14, y1 + 12]], '#c9925c', '#8a5a34', 6); K.line(c, r, [[x0 + 70, y1 - 13], [x0 + 118, y1 - 13]], 13, INK, 0.6); K.line(c, r, [[x0 + 70, y1 - 13], [x0 + 118, y1 - 13]], 7, OS, 0.6); P.forme(c, r, [[x1 - 134, y1 - 32], [x1 - 70, y1 - 32], [x1 - 66, y1 - 8], [x1 - 136, y1 - 8]], '#f0cd6e', '#c98e3a', 5);
    // un fer à cheval, pour la chance
    at(c, (x0 + x1) / 2, y0 - 8, 1, () => { const U = q => arc(0, 0, q, q * 1.12, Math.PI * 0.68, Math.PI * 2.32, 20); K.line(c, r, U(27), 25, INK, 0.6); K.line(c, r, U(27), 15, '#98a2b8', 0.6); [0.78, 0.98, 1.24, 1.76, 2.02, 2.22].forEach(k => K.blob(c, r, Math.cos(Math.PI * k) * 27, Math.sin(Math.PI * k) * 30, 3, 3, INK, 0)); }, Math.PI);
  }
  function lampe(c, r, x) { K.line(c, r, [[x, 0], [x, 74]], 8, INK, 0.6); P.forme(c, r, [[x - 20, 72], [x + 20, 72], [x + 74, 122], [x - 74, 122]], '#d8553c', '#8e2d25', 6); K.blob(c, r, x, 124, 26, 13, '#fff3c4', 4); }
  function gyro(c, r, x, y) { P.forme(c, r, [[x - 30, y + 44], [x + 30, y + 44], [x + 24, y + 26], [x - 24, y + 26]], '#5d6680', '#39425c', 5); P.forme(c, r, [[x - 21, y + 27], [x - 21, y]].concat(arc(x, y, 21, 26, Math.PI, TAU, 10)).concat([[x + 21, y + 27]]), '#e8604a', '#8e2d25', 5.5); alpha(c, 0.7, () => K.line(c, r, [[x - 9, y + 14], [x - 10, y - 6]], 5, '#ffd2bd', 0.6)); }
  function etables(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    // le mur en deux couleurs, comme dans tous les sous-sols administratifs
    P.mur(c, r, 0, 0, 1920, 560, { c0: '#d3ecd0', c1: '#b4dabf', bh: 140, bw: 320, dens: 0, traits: 0.6, fissures: 5 }); P.mur(c, r, 0, 560, 1920, 816, { c0: '#6fae96', c1: '#3f7f70', bh: 128, bw: 320, dens: 0, traits: 0.6, fissures: 3 });
    box(c, r, -20, 548, 1940, 568, '#c9452f', 5); for (let i = 0; i < 60; i++) { const x = r() * 1920, y = 90 + r() * 640; alpha(c, 0.1, () => K.blob(c, r, x, y, 3 + r() * 6, 2 + r() * 4, INK, 0)); }
    P.dallage(c, r, 816, 1080, 960, { uni: 1, c0: '#ecd9a8', rows: 4, n: 10, air: '70,56,80', airA: 0.28 });
    // des tuyaux au plafond, à gauche et à droite de la niche
    [[-20, 88, 420, '#7f8db0'], [1500, 88, 1940, '#7f8db0']].forEach(q => { K.line(c, r, [[q[0], q[1]], [q[2], q[1]]], 24, INK, 1); K.line(c, r, [[q[0], q[1]], [q[2], q[1]]], 15, q[3], 1); K.line(c, r, [[q[0], q[1] - 4], [q[2], q[1] - 4]], 3.5, '#c3cde2', 1); });
    // la niche : des claveaux de grès, le noir derrière
    const q0 = 492, q1 = 556, fond = [[960 - q0, 850]].concat(arc(960, 532, q0, q0, Math.PI, TAU, 40)).concat([[960 + q0, 850]]); P.forme(c, r, fond, '#2b2b4d', '#141126', 0);
    c.save(); K.wobblyPath(c, fond, r, 1, true); c.clip(); for (let i = 0; i < 26; i++) { const a = r() * TAU, q = 452 + r() * 40; alpha(c, 0.35, () => K.line(c, r, arc(960, 532, q, q, a, a + 0.12 + r() * 0.2, 6), 2.5, '#6a6f9e', 1)); } P.lueur(c, 960, 532, 560, '96,150,205', 0.4); c.restore();
    for (let i = 0; i < 17; i++) { const a0 = Math.PI + i * Math.PI / 17, a1 = Math.PI + (i + 1) * Math.PI / 17, t = r(); P.forme(c, r, part(960, 532, q0, i === 8 ? q1 + 14 : q1, a0, a1, 5), t < 0.4 ? '#e2c58c' : t < 0.75 ? '#d5b478' : '#eacf9a', t < 0.5 ? '#c39a5c' : '#cda76a', 6, [0, 532 - q1, 0, 560]); }
    [-1, 1].forEach(m => { for (let k = 0; k < 4; k++) { const y0 = 532 + k * 80, x0 = 960 + m * q0, x1 = 960 + m * (q1 + (k === 3 ? 16 : 0)); P.forme(c, r, [[x0, y0], [x1, y0], [x1, y0 + 80], [x0, y0 + 80]], k % 2 ? '#dcbc80' : '#d0ad70', k % 2 ? '#bd9558' : '#b18a50', 6); } });
    // des hiéroglyphes de l'hôtel sur quelques pierres : une clé, une valise, un œil fermé
    at(c, 436, 650, 1, () => { K.line(c, r, arc(0, -12, 8, 8, 0, TAU, 14), 4.5, '#8a6a35', 0.4); K.line(c, r, [[0, -2], [0, 24]], 4.5, '#8a6a35', 0.4); K.line(c, r, [[0, 16], [9, 16]], 4, '#8a6a35', 0.3); K.line(c, r, [[0, 24], [9, 24]], 4, '#8a6a35', 0.3); });
    at(c, 1484, 650, 1, () => { K.line(c, r, arc(0, -8, 14, 9, 0, Math.PI, 8), 4, '#8a6a35', 0.4); [-10, 0, 10].forEach(x => K.line(c, r, [[x, 1], [x * 1.4, 10]], 3.5, '#8a6a35', 0.3)); });
    at(c, 1484, 736, 1, () => { box(c, r, -15, -8, 15, 14, null, 0); K.line(c, r, [[-15, -8], [15, -8], [15, 14], [-15, 14], [-15, -8]], 4, '#8a6a35', 0.4); K.line(c, r, [[-6, -8], [-6, -16], [6, -16], [6, -8]], 4, '#8a6a35', 0.4); });
    lampe(c, r, 226); lampe(c, r, 1604); gyro(c, r, 452, 100); gyro(c, r, 1468, 100);
    // le sable qui passe sous la porte, le balai de celui qui en a assez
    P.ombre(c, 560, 940, 150, 22, 0.4); P.forme(c, r, [[404, 944], [444, 918], [490, 900], [540, 884], [584, 902], [640, 914], [700, 944]], '#efd08a', '#cfa355', 6); alpha(c, 0.6, () => { K.line(c, r, [[470, 922], [520, 908], [560, 916]], 3, '#a87a35', 1.4); K.line(c, r, [[560, 930], [610, 922], [650, 932]], 3, '#a87a35', 1.4); }); for (let i = 0; i < 40; i++) { const x = 380 + r() * 380; alpha(c, 0.7, () => K.blob(c, r, x, 938 + r() * 20, 1.6 + r() * 2, 1.4 + r(), '#d9ae60', 0)); }
    at(c, 486, 904, 1, () => { K.line(c, r, [[0, 0], [0, -250]], 14, INK, 0.8); K.line(c, r, [[0, 0], [0, -250]], 7.5, '#b9834f', 0.8); P.forme(c, r, [[-13, -10], [13, -10], [34, 46], [-34, 46]], '#e2b956', '#a9762a', 5.5); [-18, -6, 7, 19].forEach(x => K.line(c, r, [[x * 0.5, 0], [x * 1.4, 42]], 2.8, '#7a5520', 0.8)); K.line(c, r, [[-16, 2], [16, 2]], 6, RED, 0.4); }, 0.14);
    chariot(c, r); ardoise(c, r);
    // le panneau du sol mouillé
    P.ombre(c, 1384, 970, 84, 12, 0.55); K.shape(c, r, [[1352, 846], [1424, 846], [1452, 962], [1434, 966]], '#a9762a', 6); P.forme(c, r, [[1346, 844], [1418, 844], [1440, 972], [1320, 972]], '#f6d264', '#dda335', 7); K.line(c, r, [[1366, 844], [1370, 832], [1394, 832], [1398, 844]], 6, INK, 0.5);
    at(c, 1381, 884, 1, () => { K.blob(c, r, 0, 6, 14, 11, INK, 0); [[-15, -6], [-6, -15], [6, -15], [15, -6]].forEach(q => K.blob(c, r, q[0], q[1], 5, 6.5, INK, 0)); });
    // les objets trouvés : une pyramide, un parapluie, une chaussette, un bras de momie
    P.ombre(c, 1690, 984, 170, 16, 0.6); P.forme(c, r, [[1586, 880], [1650, 800], [1716, 880]], '#f0cd6e', '#cf9b45', 6); K.line(c, r, [[1650, 800], [1676, 880]], 4, INK, 0.8); alpha(c, 0.5, () => { K.line(c, r, [[1624, 836], [1664, 836]], 2.6, '#8a6a35', 0.8); K.line(c, r, [[1604, 858], [1670, 858]], 2.6, '#8a6a35', 0.8); });
    K.line(c, r, [[1752, 884], [1776, 806], [1772, 792], [1758, 792]], 13, INK, 0.6); K.line(c, r, [[1752, 884], [1776, 806], [1772, 792], [1758, 792]], 6.5, '#3f63a8', 0.6);
    at(c, 1812, 884, 1, () => { K.line(c, r, [[0, 0], [4, -48]], 30, INK, 0.8); K.line(c, r, [[0, 0], [4, -48]], 21, OS, 0.8); [-8, -20, -32, -44].forEach((y, i) => K.line(c, r, [[-9, y], [13, y - (i % 2 ? 7 : -5)]], 2.6, '#a99a78', 0.6)); [[-8, -62], [0, -70], [9, -70], [17, -62]].forEach(q => { K.line(c, r, [[4, -50], q], 10, INK, 0.4); K.line(c, r, [[4, -50], q], 5.5, OS, 0.4); }); });
    P.forme(c, r, [[1540, 872], [1846, 872], [1836, 980], [1550, 980]], '#cf9a63', '#94623a', 7); P.forme(c, r, [[1528, 862], [1858, 862], [1856, 886], [1532, 886]], '#dcaa74', '#a8744a', 6); [1608, 1778].forEach(x => K.line(c, r, [[x, 890], [x, 976]], 3, '#6b4229', 1)); box(c, r, 1576, 904, 1810, 958, OS, 5); K.shape(c, r, [[1550, 868], [1540, 902], [1552, 920], [1566, 918], [1572, 868]], '#c9452f', 5); K.line(c, r, [[1545, 886], [1571, 886]], 5, OS, 0.6);
    P.lumiere(c, { ombre: '#2a2150', force: 0.08, haut: 0.12, bas: 0.08, feux: [{ x: 960, y: 520, r: 880, k: 0.9, c: '170,205,235', a: 0.12 }, { x: 226, y: 380, r: 560, k: 1, c: '255,232,170', a: 0.2 }, { x: 1650, y: 400, r: 580, k: 1, c: '255,232,170', a: 0.16 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.26, 960, 540, 860, 1400);
  }

  // le pied de la porte (620 x 150), devant le cadre : une rampe, deux mâchoires de béton, et la plaque de cuivre
  function socle(c, r) {
    P.forme(c, r, [[84, 20], [536, 20], [612, 160], [8, 160]], '#9aa2b4', '#6b7388', 7); c.save(); c.beginPath(); c.moveTo(84, 20); c.lineTo(536, 20); c.lineTo(612, 160); c.lineTo(8, 160); c.clip(); for (let i = -4; i <= 4; i++) K.line(c, r, [[310 + i * 44, 20], [310 + i * 62, 160]], 3, '#474e63', 1); [66, 96, 128].forEach(y => K.line(c, r, [[0, y], [620, y]], 3, '#474e63', 1));
    [-1, 1].forEach(m => { for (let k = 0; k < 9; k++) { const y0 = 16 + k * 17, u = y => 310 + m * lerp(226, 302, (y - 20) / 140), w = 30; K.shape(c, r, [[u(y0), y0], [u(y0) - m * w, y0], [u(y0 + 17) - m * w, y0 + 17], [u(y0 + 17), y0 + 17]], k % 2 ? '#2b2438' : YELLOW, 0); } }); c.restore();
    [-1, 1].forEach(m => { const x = 310 + m * 238; P.forme(c, r, [[x - 38, 78], [x - 34, 2], [x + 34, 2], [x + 38, 78]], '#c9c1b0', '#8b8596', 7); [[-16, 24], [16, 24], [-16, 54], [16, 54]].forEach(q => K.blob(c, r, x + q[0], q[1], 5, 5, '#5d6680', 3)); });
    L.plaque(c, 4, 310, 30, 350, 50, '', {});
  }
  // le cadre (960 x 960) : l'anneau de dehors, qui ne tourne pas
  function cadre(c, r) {
    const X = 480; P.ombre(c, X, X + 10, 476, 476, 0.5); const g = c.createLinearGradient(0, 30, 0, 930); g.addColorStop(0, '#a9b5d4'); g.addColorStop(0.55, '#7583ab'); g.addColorStop(1, '#4b577f');
    K.ring(c, r, X, X, 447, 447, 398, 398, g, 9); alpha(c, 0.8, () => { K.line(c, r, arc(X, X, 437, 437, 0, TAU, 90), 3, '#cfd8ec', 0.8); K.line(c, r, arc(X, X, 410, 410, 0, TAU, 90), 3, '#39456a', 0.8); });
    // entre deux chevrons, une paupière close gravée : la porte dort
    for (let k = 0; k < 9; k++) { const a = -Math.PI / 2 + (k + 0.5) * TAU / 9, q = pol(X, X, 423, a); at(c, q[0], q[1], 1, () => { K.line(c, r, arc(0, -8, 24, 13, Math.PI * 0.08, Math.PI * 0.92, 10), 4.5, '#2f3a60', 0.4); [-14, 0, 14].forEach(x => K.line(c, r, [[x, 5 - Math.abs(x) * 0.16], [x * 1.3, 13 - Math.abs(x) * 0.12]], 3.5, '#2f3a60', 0.3)); }, a + Math.PI / 2); [-0.2, 0.2].forEach(d => { const w = pol(X, X, 423, a + d); K.blob(c, r, w[0], w[1], 4.5, 4.5, '#39456a', 0); }); }
    P.matiere(c, { atop: true, pigment: 0.4, grain: 0.45 });
  }
  // un chevron (110 x 96), la pointe vers le centre ; on : allumé
  function chevron(c, r, on) {
    P.forme(c, r, [[6, 8], [104, 8], [80, 88], [30, 88]], '#c0cae2', '#5f6d97', 7); K.shape(c, r, [[24, 16], [86, 16], [68, 80], [42, 80]], '#39456a', 4);
    P.forme(c, r, [[31, 18], [79, 18], [64, 72], [46, 72]], on ? '#ffb06a' : '#a3483a', on ? '#e4452b' : '#5c2026', 4); alpha(c, on ? 0.95 : 0.35, () => K.line(c, r, [[42, 26], [49, 58]], 6, on ? '#fff3cf' : '#e8a08a', 0.5));
  }
  // la mâchoire du haut (210 x 140) : elle se referme sur le signe
  function machoire(c, r, on) {
    [-1, 1].forEach(m => { const X = 105; P.forme(c, r, [[X + m * 12, 8], [X + m * 74, 8], [X + m * 98, 58], [X + m * 86, 112], [X + m * 60, 128], [X + m * 66, 84], [X + m * 46, 62], [X + m * 16, 58]], '#c0cae2', '#5f6d97', 7); K.blob(c, r, X + m * 68, 38, 6, 6, '#39456a', 3); });
    P.forme(c, r, [[52, 4], [158, 4], [126, 96], [84, 96]], '#d3dbee', '#7583ab', 7); K.shape(c, r, [[70, 12], [140, 12], [117, 86], [93, 86]], '#39456a', 4); P.forme(c, r, [[78, 14], [132, 14], [113, 78], [97, 78]], on ? '#ffb06a' : '#a3483a', on ? '#e4452b' : '#5c2026', 4); alpha(c, on ? 0.95 : 0.35, () => K.line(c, r, [[92, 22], [100, 62]], 7, on ? '#fff3cf' : '#e8a08a', 0.5));
  }
  // l'anneau qui tourne (824 x 824) : pas d'ombre d'un seul côté, il tourne
  function anneau(c, r) {
    const X = 412; const g = c.createRadialGradient(X, X, 262, X, X, 404); g.addColorStop(0, '#b99a62'); g.addColorStop(0.12, '#e9d5a4'); g.addColorStop(0.5, '#f5e9c6'); g.addColorStop(0.88, '#e6cf9a'); g.addColorStop(1, '#b08f58');
    K.ring(c, r, X, X, 404, 404, 262, 262, g, 8); alpha(c, 0.75, () => { K.line(c, r, arc(X, X, 393, 393, 0, TAU, 90), 3, '#8a6a35', 0.8); K.line(c, r, arc(X, X, 273, 273, 0, TAU, 70), 3, '#8a6a35', 0.8); });
    for (let k = 0; k < 12; k++) { const a = -Math.PI / 2 + (k + 0.5) * TAU / 12, u = pol(X, X, 276, a), w = pol(X, X, 390, a); K.line(c, r, [u, w], 5, '#7a5a2c', 1); K.line(c, r, [pol(X, X, 276, a + 0.016), pol(X, X, 390, a + 0.012)], 2.5, '#fff8e2', 1); const m = pol(X, X, 333, a); at(c, m[0], m[1], 1, () => { K.shape(c, r, [[0, -10], [9, 0], [0, 10], [-9, 0]], '#d9a531', 4); }, a); }
    for (let i = 0; i < 70; i++) { const q = pol(X, X, 280 + r() * 108, r() * TAU); alpha(c, 0.35, () => K.blob(c, r, q[0], q[1], 1.5 + r() * 2.5, 1.2 + r() * 1.6, '#8a6a35', 0)); }
    for (let i = 0; i < 7; i++) { const a = r() * TAU, q = 285 + r() * 60, p = [pol(X, X, q, a)]; for (let k = 1; k < 5; k++) p.push(pol(X, X, q + k * 11, a + (r() - 0.5) * 0.05)); alpha(c, 0.5, () => K.line(c, r, p, 2.2, '#6d4f27', 1)); }
    P.matiere(c, { atop: true, pigment: 0.4, grain: 0.45 });
  }
  // l'eau, debout dans l'anneau (540 x 540) : sombre au milieu, là où l'on dessine
  function eau(c, r) {
    const X = 270; c.save(); c.beginPath(); c.arc(X, X, 266, 0, TAU); c.clip(); const g = c.createRadialGradient(X, X, 20, X, X, 266); g.addColorStop(0, '#1b2f6b'); g.addColorStop(0.55, '#21407f'); g.addColorStop(0.8, '#2f68a6'); g.addColorStop(0.94, '#68aac8'); g.addColorStop(1, '#a9d6dc'); c.fillStyle = g; c.fillRect(0, 0, 540, 540);
    [48, 92, 132, 168, 200, 228, 250].forEach((q, i) => { const n = 3 + i; for (let k = 0; k < n; k++) { const a = r() * TAU, d = 0.3 + r() * 0.7; alpha(c, 0.1 + i * 0.05, () => K.line(c, r, arc(X, X, q + (r() - 0.5) * 8, q + (r() - 0.5) * 8, a, a + d, 14), 2.5 + i * 0.35, '#bfe6ea', 1.5)); } });
    alpha(c, 0.35, () => { K.line(c, r, arc(X, X, 238, 238, Math.PI * 1.1, Math.PI * 1.42, 16), 9, '#f2fbf6', 1); K.line(c, r, arc(X, X, 240, 240, Math.PI * 0.2, Math.PI * 0.34, 10), 6, '#f2fbf6', 1); }); c.restore(); K.blob(c, r, X, X, 265, 265, null, 7);
  }
  // une onde (540 x 540), que le jeu fait grandir et s'effacer
  function onde(c, r) { const X = 270; [[262, 5, 0.9], [240, 3, 0.45]].forEach(q => alpha(c, q[2], () => K.line(c, r, arc(X, X, q[0], q[0], 0, TAU, 80), q[1], '#dff4f2', 2))); }
  // un signe (160 x 160), blanc : le jeu le teinte
  const signe = (c, r, k, w, col, lw) => (k === S.SIGNES.length ? S.fins.ICI : S.fins.SIGNES[k][2]).forEach(t => { const p = t.map(q => [w / 2 + (q[0] - 50) * w * 0.0082, w / 2 + (q[1] - 50) * w * 0.0082]); if (p.length === 1) K.blob(c, r, p[0][0], p[0][1], lw * 0.95, lw * 0.95, col, 0); else K.line(c, r, p, lw, col, w * 0.006); });
  // une case à la craie (132 x 132), blanche elle aussi
  function caseCraie(c, r) { for (let k = 0; k < 2; k++) alpha(c, 0.55, () => K.line(c, r, [[10, 12], [121, 9], [123, 121], [9, 122], [10, 12]].map(q => [q[0] + (r() - 0.5) * 4, q[1] + (r() - 0.5) * 4]), 4, '#ffffff', 2.4)); }

  // la tablette (330 x 400) : devant, la place du signe ; derrière, une étiquette
  const DALLE = [[22, 34], [58, 14], [150, 18], [236, 10], [300, 22], [316, 62], [310, 160], [318, 258], [308, 350], [270, 386], [170, 380], [96, 390], [34, 374], [14, 330], [22, 220], [12, 120]];
  function tablette(c, r, dos) {
    c.save(); if (dos) { c.translate(330, 0); c.scale(-1, 1); } K.shape(c, r, DALLE.map(p => [p[0] + 7, p[1] + 9]), '#6d5a3c', 8); P.forme(c, r, DALLE, dos ? '#c9b890' : '#ead9ae', dos ? '#94825e' : '#bfa677', 8);
    c.save(); K.wobblyPath(c, DALLE, r, 1, true); c.clip(); for (let i = 0; i < 60; i++) alpha(c, 0.3, () => K.blob(c, r, 14 + r() * 300, 14 + r() * 370, 1.5 + r() * 4, 1.2 + r() * 2.4, '#7a5f35', 0)); [[[22, 120], [52, 138], [48, 168], [74, 184]], [[316, 300], [286, 290], [276, 262]]].forEach(p => K.line(c, r, p, 3, '#6d4f27', 1.2)); c.restore();
    if (!dos) { K.line(c, r, [[46, 50], [282, 44], [286, 312], [44, 316], [46, 50]], 5, '#8a6a35', 1.4); K.line(c, r, [[56, 60], [272, 55], [276, 302], [54, 306], [56, 60]], 2.5, '#a88a50', 1.2); for (let i = 0; i < 7; i++) { const x = 60 + i * 34, k = Math.floor(r() * 4); if (k === 0) K.line(c, r, [[x, 336], [x + 14, 362]], 4, '#8a6a35', 0.6); else if (k === 1) K.blob(c, r, x + 7, 349, 6, 9, '#8a6a35', 0); else if (k === 2) K.line(c, r, [[x, 362], [x + 8, 336], [x + 16, 362]], 4, '#8a6a35', 0.6); else { K.line(c, r, [[x, 340], [x + 16, 340]], 4, '#8a6a35', 0.6); K.line(c, r, [[x, 356], [x + 16, 356]], 4, '#8a6a35', 0.6); } } }
    else { for (let i = 0; i < 26; i++) { const x = 40 + r() * 230, y = 40 + r() * 320; alpha(c, 0.5, () => K.line(c, r, [[x, y], [x + 14 + r() * 26, y + 6 + r() * 12]], 2.6, '#7a6540', 0.8)); } }
    c.restore(); if (dos) at(c, 165, 292, 1, () => { box(c, r, -112, -44, 112, 44, '#fbf6ea', 5); box(c, r, -103, -35, 103, 35, null, 2); K.shape(c, r, [[-20, -56], [22, -60], [24, -38], [-18, -34]], 'rgba(240,226,170,0.85)', 0); }, -0.05);
    P.matiere(c, { atop: true, pigment: 0.35, grain: 0.45 });
  }

  // une courbe fermée et douce par ces points
  const lisse = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n; i++) { const a = p[(i + n - 1) % n], b = p[i], d = p[(i + 1) % n], e = p[(i + 2) % n]; for (let k = 0; k < (m || 5); k++) { const t = k / (m || 5), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } return o; };
  // la vague (900 x 900), vue de face : la porte crache une gerbe d'eau
  function vague(c, r) {
    const X = 450, doigts = (n, q0, q1, dq) => { const p = []; for (let i = 0; i < n; i++) { const a = i * TAU / n + (r() - 0.5) * 0.08, b = q1 * (1 - dq * r()), w = TAU / n; p.push(pol(X, X, q0, a - w * 0.5), pol(X, X, lerp(q0, b, 0.55), a - w * 0.17), pol(X, X, lerp(q0, b, 0.86), a - w * 0.17), pol(X, X, b, a), pol(X, X, lerp(q0, b, 0.86), a + w * 0.17), pol(X, X, lerp(q0, b, 0.55), a + w * 0.15)); } return lisse(p); };
    const g = (a, b, q) => { const k = c.createRadialGradient(X, X, 40, X, X, q); k.addColorStop(0, a); k.addColorStop(1, b); return k; };
    K.shape(c, r, doigts(19, 250, 430, 0.32), g('#bfe6ea', '#3f7fb8', 430), 9); K.shape(c, r, doigts(15, 180, 330, 0.3), g('#eefaf4', '#79bcd4', 330), 6); K.shape(c, r, doigts(12, 90, 210, 0.3), g('#ffffff', '#cdeeed', 210), 5);
    for (let i = 0; i < 34; i++) { const q = pol(X, X, 300 + r() * 140, r() * TAU), s = 4 + r() * 11; K.blob(c, r, q[0], q[1], s, s * 1.1, r() < 0.5 ? '#dff4f2' : '#79bcd4', 4); }
  }

  // ------------------------------------------------------------------ les trois fins, dans le rond de l'eau (540 x 540)
  const rond = (c, r, q, fn) => { const X = 270; c.save(); c.beginPath(); c.arc(X, X, q, 0, TAU); c.clip(); fn(); c.restore(); K.blob(c, r, X, X, q - 1, q - 1, null, 7); };
  // réussi : une étable, une soucoupe garée dedans, une contravention
  function etable(c, r) {
    rond(c, r, 266, () => {
      P.ciel(c, 0, 360, [[0, '#6b4229'], [1, '#a87446']], 0, 540); for (let x = 0; x < 540; x += 38) K.line(c, r, [[x, 0], [x + 2, 352]], 4, '#4a2c1c', 1.4); for (let i = 0; i < 40; i++) { const x = r() * 540, y = r() * 330; alpha(c, 0.5, () => K.line(c, r, [[x, y], [x + 1, y + 18 + r() * 22]], 2.4, '#4a2c1c', 0.8)); }
      // la fenêtre : la nuit, et une pyramide
      box(c, r, 78, 96, 186, 196, '#20305e', 7); c.save(); c.beginPath(); c.rect(80, 98, 104, 96); c.clip(); P.ciel(c, 96, 196, [[0, '#1c2d63'], [1, '#6d8fb4']], 78, 186); P.etoiles(c, r, 14, 80, 98, 184, 160); K.shape(c, r, [[104, 196], [142, 142], [180, 196]], '#e2b956', 4); K.shape(c, r, [[142, 142], [180, 196], [154, 196]], '#a9762a', 0); K.blob(c, r, 168, 116, 9, 9, OS, 3); c.restore(); K.line(c, r, [[132, 96], [132, 196]], 6, INK, 0.6); K.line(c, r, [[78, 146], [186, 146]], 6, INK, 0.6); box(c, r, 78, 96, 186, 196, null, 7);
      [[0, 60, 540, 74], [396, 0, 420, 360]].forEach(q => P.forme(c, r, [[q[0], q[1]], [q[2], q[1]], [q[2], q[3]], [q[0], q[3]]], '#8a5a34', '#5e3a22', 6));
      // la lanterne
      K.line(c, r, [[338, 72], [338, 104]], 5, INK, 0.5); P.lueur(c, 338, 132, 190, '255,224,140', 0.75); box(c, r, 322, 108, 354, 154, '#ffe9a6', 5); K.shape(c, r, [[318, 108], [338, 94], [358, 108]], '#39425c', 4.5); box(c, r, 318, 152, 358, 162, '#39425c', 4);
      // la paille
      P.forme(c, r, [[-10, 350], [120, 338], [270, 344], [420, 334], [550, 348], [550, 550], [-10, 550]], '#f0cd6e', '#b98a34', 6); for (let i = 0; i < 170; i++) { const x = r() * 540, y = 352 + r() * 190, s = 10 + r() * 18; K.line(c, r, [[x, y], [x + (r() - 0.5) * s * 1.6, y + (r() - 0.5) * s * 0.7]], 2.6, r() < 0.45 ? '#fbe7a6' : '#8f6424', 1); }
      // la soucoupe : trois pieds, un hublot par passager, une contravention sous l'essuie-glace
      P.ombre(c, 300, 434, 190, 20, 0.55); [[196, 376, 172, 430], [300, 390, 300, 442], [404, 376, 430, 430]].forEach(q => { K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 15, INK, 0.6); K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 8, '#98a2b8', 0.6); K.blob(c, r, q[2], q[3] + 4, 19, 7, '#5d6680', 5); });
      P.forme(c, r, arc(300, 296, 86, 92, Math.PI, TAU, 20).concat([[386, 312], [214, 312]]), '#dff4f2', '#79bcd4', 7); alpha(c, 0.85, () => K.line(c, r, arc(300, 296, 66, 72, Math.PI * 1.12, Math.PI * 1.36, 8), 8, '#ffffff', 0.8)); K.line(c, r, [[372, 252], [350, 294]], 5, INK, 0.5); at(c, 356, 284, 1, () => box(c, r, -13, -18, 13, 18, '#fff3b0', 4), 0.35);
      const D = K.ellipsePts(300, 338, 188, 46, 40); P.forme(c, r, D, '#c3cde2', '#6a769b', 8); P.forme(c, r, arc(300, 326, 150, 24, 0, TAU, 30), '#dfe6f2', '#a9b5d0', 5); for (let k = 0; k < 7; k++) { const x = 300 + (k - 3) * 50, y = 354 + 14 * Math.cos((k - 3) * 0.42); K.blob(c, r, x, y, 10, 8, k % 2 ? YELLOW : RED, 4); }
      // une vache qui a tout vu, encore
      c.save(); c.translate(-54, 306); c.scale(0.66, 0.66); window.minijeux.CACHES[4](c, r); c.restore();
      P.lumiere(c, { ombre: '#2a1738', force: 0.16, feux: [{ x: 330, y: 170, r: 430, k: 1, c: '255,224,140', a: 0.26 }] });
    });
  }
  // à moitié : une machine à laver ; d'abord ce qui tourne (rond de 236)
  function lessive(c, r) {
    const X = 270; rond(c, r, 238, () => {
      const g = c.createRadialGradient(X, X, 20, X, X, 240); g.addColorStop(0, '#8fc4d6'); g.addColorStop(0.7, '#4f8fb8'); g.addColorStop(1, '#2f5f92'); c.fillStyle = g; c.fillRect(0, 0, 540, 540);
      for (let k = 0; k < 5; k++) { const p = []; for (let i = 0; i <= 16; i++) { const u = i / 16; p.push(pol(X, X, 30 + u * 200, k * TAU / 5 + u * 1.7)); } alpha(c, 0.5, () => K.line(c, r, p, 9, '#dff4f2', 2)); }
      // les chaussettes : jamais deux pareilles
      [['#c9452f', OS, 0], ['#3f63a8', YELLOW, 1.26], [YELLOW, '#c9452f', 2.5], ['#7f9a86', OS, 3.75], [OS, '#c9452f', 5.02]].forEach((s, i) => { const q = pol(X, X, 134, s[2]); at(c, q[0], q[1], 1.12, () => { const F = [[-20, -58], [20, -60], [22, 4], [50, 22], [54, 44], [34, 56], [-4, 44], [-20, 20]]; P.dans(c, r, F, 6, () => { c.fillStyle = s[0]; c.fillRect(-60, -70, 130, 140); [-46, -26, -6].forEach(y => { c.fillStyle = s[1]; c.fillRect(-30, y, 62, i % 2 ? 6 : 10); }); }); K.shape(c, r, [[34, 20], [52, 28], [54, 44], [36, 54]], s[1], 4); }, s[2] + 0.9 + i * 0.3); });
      for (let i = 0; i < 46; i++) { const q = pol(X, X, 70 + r() * 165, r() * TAU), s = 5 + r() * 17; alpha(c, 0.85, () => K.blob(c, r, q[0], q[1], s, s, '#f6fdfb', 3)); }
    });
  }
  function joint(c, r) {
    const X = 270; const g = c.createLinearGradient(0, 0, 540, 540); g.addColorStop(0, '#f1f4fa'); g.addColorStop(0.5, '#a9b5d0'); g.addColorStop(1, '#6a769b'); K.ring(c, r, X, X, 266, 266, 214, 214, g, 8); K.ring(c, r, X, X, 218, 218, 200, 200, '#39425c', 5); alpha(c, 0.8, () => K.line(c, r, arc(X, X, 244, 244, Math.PI * 1.06, Math.PI * 1.5, 18), 8, '#ffffff', 0.8));
    P.forme(c, r, [[470, 232], [522, 232], [530, 270], [522, 308], [470, 308], [462, 270]], '#dfe6f2', '#7583ab', 6); alpha(c, 0.45, () => K.line(c, r, arc(X, X, 170, 170, Math.PI * 1.1, Math.PI * 1.4, 14), 14, '#ffffff', 1));
  }
  // raté : l'iris ; h : ce qui reste ouvert (1 : tout, 0 : fermé)
  function irisPorte(c, r, h) {
    const X = 270, n = 14; c.save(); c.beginPath(); c.arc(X, X, 266, 0, TAU); if (h > 0) c.arc(X, X, 266 * h, 0, TAU, true); c.clip();
    const bord = (k, m) => { const o = []; for (let i = 0; i <= 12; i++) { const u = i / 12; o.push(pol(X, X, lerp(270, 266 * h, u), k * TAU / n + u * (1.15 - h * 0.5) + (m || 0))); } return o; };
    for (let k = 0; k < n; k++) { const a = bord(k), b = bord(k + 1), q = pol(X, X, 180, k * TAU / n), g = c.createLinearGradient(X, X, q[0], q[1]), clair = 0.5 + 0.5 * Math.cos(k * TAU / n + 2.2); g.addColorStop(0, P.mix('#79839f', '#c3cde2', clair)); g.addColorStop(1, P.mix('#4d5775', '#98a2b8', clair)); K.shape(c, r, a.concat(b.reverse()), g, 6); alpha(c, 0.6, () => K.line(c, r, bord(k, 0.05), 2.6, '#e6ecf7', 0.8)); const s = pol(X, X, 240, (k + 0.62) * TAU / n + 0.1); K.blob(c, r, s[0], s[1], 5, 5, '#39425c', 0); }
    c.restore(); K.blob(c, r, X, X, 265, 265, null, 7); if (h > 0) K.blob(c, r, X, X, 266 * h, 266 * h, null, 6); else { K.blob(c, r, X, X, 26, 26, '#98a2b8', 6); K.line(c, r, [[X - 11, X - 8], [X + 11, X + 8]], 5, INK, 0.4); }
  }
  // une bosse (190 x 190) : le métal garde la tête de celui qui arrivait
  const TETES = {
    rat: [K.ellipsePts(95, 108, 44, 42, 24), K.ellipsePts(54, 62, 26, 26, 20), K.ellipsePts(136, 62, 26, 26, 20)],
    crapaud: [K.ellipsePts(95, 112, 62, 40, 24), K.ellipsePts(60, 72, 20, 20, 18), K.ellipsePts(130, 72, 20, 20, 18)],
    hibou: [K.ellipsePts(95, 102, 50, 52, 24), [[50, 92], [46, 38], [84, 62]], [[140, 92], [144, 38], [106, 62]]],
    serpent: [K.ellipsePts(95, 72, 36, 31, 22), [[76, 92], [114, 92], [128, 128], [104, 164], [60, 160], [58, 142], [88, 138], [94, 122]]],
    poisson: [K.ellipsePts(86, 98, 54, 36, 24), [[128, 98], [168, 62], [160, 98], [168, 134]], [[72, 66], [104, 40], [112, 68]]],
    chien: [K.ellipsePts(95, 112, 42, 42, 24), K.ellipsePts(48, 114, 17, 38, 18), K.ellipsePts(142, 114, 17, 38, 18), [[60, 84], [68, 58], [122, 58], [130, 84]], [[92, 60], [92, 40], [98, 40], [98, 60]], [[54, 42], [54, 32], [136, 32], [136, 42]]]
  };
  for (const h in TETES) TETES[h] = TETES[h].map(p => p.reduce((s, q, i) => { const n = p[(i + 1) % p.length]; return s + q[0] * n[1] - n[0] * q[1]; }, 0) < 0 ? p.slice().reverse() : p);
  function bosse(c, r, h) {
    for (let i = 0; i < 11; i++) { const a = i * TAU / 11 + r() * 0.3, q = 74 + r() * 14; K.line(c, r, [pol(95, 98, 60, a), pol(95, 98, q, a + 0.04), pol(95, 98, q + 6 + r() * 10, a - 0.05)], 3.5, INK, 1); }
    c.save(); c.translate(4, 5); union(c, r, TETES[h], '#eef2fa', 3); c.restore(); union(c, r, TETES[h], '#3b4462', 6); c.save(); c.beginPath(); TETES[h].forEach(p => { p.forEach((q, i) => i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1])); c.closePath(); }); c.clip(); const g = c.createRadialGradient(112, 122, 6, 95, 100, 84); g.addColorStop(0, 'rgba(150,164,196,0.95)'); g.addColorStop(0.6, 'rgba(90,102,138,0.7)'); g.addColorStop(1, 'rgba(40,46,72,0)'); c.fillStyle = g; c.fillRect(0, 0, 190, 190); c.restore();
  }
  // la vignette du compte rendu (300 x 300) : une tôle, quatre bosses
  function tole(c, r) {
    P.forme(c, r, [[18, 22], [282, 16], [286, 282], [14, 286]], '#aab4cc', '#69739a', 8); [[34, 38], [266, 34], [268, 266], [32, 268]].forEach(q => K.blob(c, r, q[0], q[1], 7, 7, '#39425c', 3)); [['rat', 26, 26, 0.66, -0.1], ['crapaud', 150, 44, 0.62, 0.14], ['hibou', 40, 148, 0.62, 0.08], ['serpent', 148, 150, 0.68, -0.08]].forEach(q => at(c, q[1], q[2], q[3], () => bosse(c, r, q[0]), q[4]));
  }

  // deux vignettes de compte rendu (300 x 300) : un signe raté dans l'eau, et une loupe qui louche
  function pireDessin(c, r) {
    K.blob(c, r, 150, 156, 134, 118, '#3d6ea6', 8); alpha(c, 0.55, () => { [[112, 97], [86, 74]].forEach(q => K.line(c, r, arc(150, 156, q[0], q[1], 0, TAU, 40), 4, '#9fd2e4', 1.4)); });
    const T = '#fff6d8', trait = (p, w) => { K.line(c, r, p, w + 9, 'rgba(143,208,224,0.35)', 1.4); K.line(c, r, p, w, T, 2.2); };
    const spire = []; for (let i = 0; i <= 34; i++) { const g = i / 34, a = -0.6 + g * TAU * 2.1; spire.push([168 + Math.cos(a) * (6 + 46 * g) * (1 + 0.16 * Math.sin(a * 3)), 132 + Math.sin(a) * (6 + 40 * g) * (1 - 0.12 * Math.cos(a * 2))]); }
    trait(spire, 9); trait([[70, 196], [104, 184], [150, 200], [204, 186], [236, 198]], 9); [[96, 188, 84, 226], [138, 198, 146, 232], [188, 192, 176, 226]].forEach(q => trait([[q[0], q[1]], [q[2], q[3]]], 8));
    trait([[74, 194], [62, 156], [44, 138]], 8); trait([[66, 162], [84, 134]], 8); K.blob(c, r, 40, 132, 9, 9, T, 0); K.blob(c, r, 88, 128, 13, 12, T, 0); trait([[214, 92], [236, 72], [226, 100], [250, 88]], 6); P.matiere(c, { atop: true, pigment: 0.3, grain: 0.4 });
  }
  function loupe(c, r) {
    c.save(); c.translate(128, 122); c.rotate(-0.72); K.shape(c, r, [[-17, 96], [17, 96], [23, 206], [-23, 206]], '#8a4a2c', 8); K.shape(c, r, [[-14, 84], [14, 84], [14, 108], [-14, 108]], LAITON, 7); c.restore();
    K.blob(c, r, 128, 122, 102, 102, LAITON, 8); K.blob(c, r, 128, 122, 80, 80, '#eef6f2', 7); const oeil = arc(128, 122, 66, 42, Math.PI, TAU, 14).concat(arc(128, 122, 66, 40, 0, Math.PI, 14)); K.shape(c, r, oeil, '#fffaf0', 6);
    K.blob(c, r, 128, 122, 32, 32, '#3f6fb8', 6); [[-1, -1, 1, 1], [-1, 1, 1, -1]].forEach(q => { K.line(c, r, [[128 + q[0] * 15, 122 + q[1] * 15], [128 + q[2] * 15, 122 + q[3] * 15]], 11, INK, 0.6); }); [[-46, -40], [0, -56], [46, -40]].forEach(q => K.line(c, r, [[128 + q[0] * 0.86, 122 + q[1] * 0.84], [128 + q[0] * 1.14, 122 + q[1] * 1.14]], 7, INK, 0.6));
    alpha(c, 0.5, () => K.line(c, r, arc(128, 122, 68, 68, Math.PI * 1.08, Math.PI * 1.42, 10), 8, '#ffffff', 0.4)); P.matiere(c, { atop: true, pigment: 0.3, grain: 0.4 });
  }

  Object.assign(window.minijeux, { PORTE, pireDessin, loupe, etables, socle, cadre, chevron, machoire, anneau, eau, onde, signe, caseCraie, tablette, vague, etable, lessive, joint, irisPorte, bosse, tole });
})();
