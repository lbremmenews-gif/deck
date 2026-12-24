// Les événements en mini-jeux, lot 4 (demande de Loïc du 24 décembre 2026, 13 h 20) : la Chambre Rouge. Suite de minijeux3.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames4.cs. Règles : Rules/Flow/LiveGame4.cs. Les places en capitales sont recopiées dans le C#.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const OS = '#f3ead0', LAITON = '#d9a531', TAU = Math.PI * 2;
  const lerp = (a, b, t) => a + (b - a) * t;
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const rondPts = (x0, y0, x1, y1, q) => { const pts = []; [[x1 - q, y0 + q, -Math.PI / 2], [x1 - q, y1 - q, 0], [x0 + q, y1 - q, Math.PI / 2], [x0 + q, y0 + q, Math.PI]].forEach(k => { for (let i = 0; i <= 4; i++) { const a = k[2] + i / 4 * Math.PI / 2; pts.push([k[0] + Math.cos(a) * q, k[1] + Math.sin(a) * q]); } }); return pts; };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };

  // ================================================================== LA CHAMBRE ROUGE
  // du velours rouge tout autour, un sol en zigzag, quatre fauteuils noirs au fond, huit choses sur des colonnes de marbre
  const CHAMBRE = {
    socles: [[185, 690], [455, 690], [1465, 690], [1735, 690], [320, 850], [590, 850], [1330, 850], [1600, 850]],   // le dessus de chaque colonne
    fauteuils: [[590, 596], [1330, 596], [320, 596], [1600, 596]],                                                  // les pieds de chaque fauteuil, dans l'ordre où les doubles s'assoient
    passage: [770, 112, 380, 488], carton: [700, 618, 520, 190]
  };
  const VEL = ['#7c1a22', '#c8402c', '#ee6a4c', '#4a0f1c'];
  // un pan de velours : des plis profonds, une lumière sur chaque bosse, l'ourlet qui traîne
  function velours(c, r, x0, x1, y0, y1, n, o) {
    o = o || {}; const w = (x1 - x0) / n, bas = []; for (let i = 0; i <= n * 4; i++) { const u = i / 4; bas.push([x0 + u * w, y1 + Math.sin(u * TAU - Math.PI / 2) * 9 + 4]); }
    const pts = [[x0, y0], [x1, y0]].concat(bas.reverse()); c.save(); K.wobblyPath(c, pts, r, 2, true); c.clip(); c.fillStyle = VEL[0]; c.fillRect(x0 - 10, y0 - 10, x1 - x0 + 20, y1 - y0 + 40);
    for (let i = 0; i < n; i++) {
      const X = x0 + i * w, k = 0.86 + r() * 0.28, g = c.createLinearGradient(X, 0, X + w, 0); g.addColorStop(0, VEL[3]); g.addColorStop(0.16, VEL[0]); g.addColorStop(0.42 * k, VEL[1]); g.addColorStop(0.52 * k, VEL[2]); g.addColorStop(0.64 * k, VEL[1]); g.addColorStop(0.9, VEL[0]); g.addColorStop(1, VEL[3]);
      const s = (r() - 0.5) * w * 0.3; c.fillStyle = g; c.beginPath(); c.moveTo(X, y0 - 5); c.lineTo(X + w + 1, y0 - 5); c.quadraticCurveTo(X + w + s, (y0 + y1) / 2, X + w + 1, y1 + 30); c.lineTo(X, y1 + 30); c.quadraticCurveTo(X + s, (y0 + y1) / 2, X, y0 - 5); c.fill();
      K.line(c, r, [[X, y0], [X + s * 0.8, (y0 + y1) / 2], [X, y1 + 12]], 5, INK, 1.4);
      c.save(); c.globalAlpha = 0.5; const m = X + w * (0.3 + r() * 0.12), h0 = lerp(y0, y1, 0.05 + r() * 0.3), h1 = lerp(y0, y1, 0.62 + r() * 0.34); K.line(c, r, [[m, h0], [m + s * 0.5, (h0 + h1) / 2], [m - 2, h1]], 2.4, VEL[3], 1.4); if (r() < 0.6) K.line(c, r, [[X + w * 0.72, lerp(y0, y1, 0.3 + r() * 0.3)], [X + w * 0.74, y1 - 8]], 2.2, VEL[3], 1.4); c.restore();
    }
    const g = c.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, 'rgba(30,5,20,' + (o.haut === undefined ? 0.5 : o.haut) + ')'); g.addColorStop(0.35, 'rgba(30,5,20,0)'); g.addColorStop(0.82, 'rgba(30,5,20,0)'); g.addColorStop(1, 'rgba(30,5,20,0.45)'); c.fillStyle = g; c.fillRect(x0 - 10, y0 - 10, x1 - x0 + 20, y1 - y0 + 40); c.restore(); K.shape(c, r, pts, null, 6);
  }
  // le sol : des zigzags noirs et crème qui fuient vers le fond
  function zigzag(c, r, y0, y1) {
    const VX = 960, VY = 372, C = 1080 - VY, Q = (X, d) => [VX + X / d, VY + C / d], pas = 150, dep = 0.118, amp = 0.135;
    c.save(); c.beginPath(); c.rect(0, y0, 1920, y1 - y0); c.clip(); c.fillStyle = '#f2e8cd'; c.fillRect(0, y0, 1920, y1 - y0);
    for (let k = 16; k >= -4; k--) { const d0 = 0.9 + k * dep * 2, haut = [], bas = []; const M = Math.ceil(1000 * (d0 + 0.4) / pas) + 2; for (let i = -M; i <= M; i++) { const e = i % 2 ? amp : 0; haut.push(Q(i * pas, Math.max(0.5, d0 + e + dep))); bas.push(Q(i * pas, Math.max(0.5, d0 + e))); }
      K.shape(c, r, haut.concat(bas.reverse()), '#1b1620', 0); }
    // le rouge des rideaux dans le vernis, puis l'ombre au pied du mur
    const g = c.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, 'rgba(150,24,24,0.62)'); g.addColorStop(0.3, 'rgba(190,50,34,0.3)'); g.addColorStop(1, 'rgba(210,90,50,0.06)'); c.fillStyle = g; c.fillRect(0, y0, 1920, y1 - y0); P.brume(c, y0, y0 + 60, '20,4,14', 0.6, 0); c.restore();
    K.line(c, r, [[0, y0], [1920, y0]], 6, INK, 1.5);
  }
  // un fauteuil club, noir, sans personne dedans
  function fauteuil(c, r, cx, by, s) {
    at(c, cx, by, s, () => {
      const N0 = '#2f2a38', N1 = '#131019', LU = '#6f6884';
      P.ombre(c, 0, 2, 150, 20, 0.75); [[-84, 0], [84, 0], [-66, -6], [66, -6]].forEach(p => K.shape(c, r, [[p[0] - 9, p[1] - 20], [p[0] + 9, p[1] - 20], [p[0] + 6, p[1] + 2], [p[0] - 6, p[1] + 2]], LAITON, 4));
      const dos = [[-88, -60], [-94, -170], [-86, -226], [-60, -254], [0, -264], [60, -254], [86, -226], [94, -170], [88, -60]]; P.forme(c, r, dos, N0, N1, 8);
      c.save(); c.globalAlpha = 0.9; K.line(c, r, [[-72, -90], [-78, -172], [-70, -220], [-48, -240], [0, -249], [40, -243]], 5, LU, 1); c.restore(); [-34, 0, 34].forEach(x => { K.line(c, r, [[x, -236], [x * 0.9, -110]], 3, '#0a080d', 1.4); }); [[-34, -196], [0, -200], [34, -196], [-17, -158], [17, -158]].forEach(p => { K.blob(c, r, p[0], p[1], 5, 5, '#0a080d', 0); K.blob(c, r, p[0] - 1.5, p[1] - 1.5, 1.8, 1.8, LU, 0); });
      P.forme(c, r, [[-80, -100], [80, -100], [86, -62], [84, -20], [-84, -20], [-86, -62]], '#3a3444', '#17131d', 7); K.line(c, r, [[-66, -88], [58, -90]], 4.5, LU, 1); K.line(c, r, [[-82, -58], [82, -58]], 4, INK, 1);
      [-1, 1].forEach(m => { const bras = [[m * 72, -20], [m * 70, -112], [m * 78, -134], [m * 100, -140], [m * 120, -130], [m * 126, -108], [m * 122, -20]]; P.forme(c, r, bras, '#383242', '#141019', 8); K.ring(c, r, m * 98, -108, 20, 20, 13, 13, '#1f1a27', 3.5); K.blob(c, r, m * 98, -108, 4, 4, LU, 0); K.line(c, r, [[m * 82, -124], [m * 100, -130], [m * 114, -122]], 4, LU, 0.8); });
    });
  }
  // une colonne de marbre, coupée à hauteur de main : (cx, y) est le milieu du dessus
  function socle(c, r, cx, y, h, w) {
    P.ombre(c, cx + 6, y + h + 3, w * 1.05, 15, 0.75); const M0 = '#fbf5e4', M1 = '#a99a92';
    P.forme(c, r, [[cx - w * 0.72, y + h - 16], [cx + w * 0.72, y + h - 16], [cx + w * 0.78, y + h + 4], [cx - w * 0.78, y + h + 4]], '#e6dcc6', '#8f827c', 6);
    P.forme(c, r, [[cx - w * 0.5, y + 24], [cx + w * 0.5, y + 24], [cx + w * 0.56, y + h - 14], [cx - w * 0.56, y + h - 14]], M0, M1, 6, [cx - w * 0.5, 0, cx + w * 0.6, 0]);
    [-0.28, 0, 0.28].forEach(k => K.line(c, r, [[cx + w * k, y + 34], [cx + w * k * 1.1, y + h - 22]], 3, '#8d7f7c', 0.9)); c.save(); c.globalAlpha = 0.55; K.line(c, r, [[cx - w * 0.42, y + 40], [cx - w * 0.1, y + h * 0.55], [cx + w * 0.3, y + h * 0.7]], 2, '#6b6070', 2.4); c.restore();
    P.forme(c, r, [[cx - w * 0.7, y + 4], [cx + w * 0.7, y + 4], [cx + w * 0.62, y + 28], [cx - w * 0.62, y + 28]], '#fffaf0', '#bdb0a4', 6); K.blob(c, r, cx, y, w * 0.72, 13, '#fffdf4', 5.5); c.save(); c.globalAlpha = 0.35; K.blob(c, r, cx + 4, y + 2, w * 0.5, 7, '#7c6f78', 0); c.restore();
  }
  // un séraphin de marbre : trois paires d'ailes, un seul œil. Il y en a deux, exactement pareils.
  function seraphin(c, r, cx, by, s, m) {
    at(c, cx, by, 1, () => { c.scale(s * m, s); const M0 = '#fbf6ea', M1 = '#b4a7a4';
      P.ombre(c, 4, 0, 90, 14, 0.7); P.forme(c, r, [[-52, -70], [52, -70], [62, 0], [-62, 0]], '#efe6d6', '#94878a', 7); K.line(c, r, [[-54, -52], [54, -52]], 4, '#8d7f7c', 1); L.txt(c, m > 0 ? 'VII' : 'VII', 0, -26, 24, { font: L.TITLE, color: '#5b5058' });
      // une aile : cinq plumes en éventail, la plus longue au milieu
      const aile = (a, l, w) => at(c, 0, -210, 1, () => { [-2, 2, -1, 1, 0].forEach(k => at(c, 0, 0, 1, () => { const q = l * (1 - Math.abs(k) * 0.13); P.forme(c, r, K.ellipsePts(q * 0.56, 0, q * 0.48, w * 0.27, 20), k % 2 ? '#e4dad2' : M0, M1, 5.5); K.line(c, r, [[q * 0.3, 0], [q * 0.92, 1]], 3, '#8d7f8a', 0.8); }, k * 0.2)); }, a);
      [[-2.12, 150, 62], [-1.02, 150, 62], [2.2, 122, 54], [0.94, 122, 54], [Math.PI + 0.02, 138, 60], [-0.02, 138, 60]].forEach(q => aile(q[0], q[1], q[2]));
      K.blob(c, r, 0, -210, 46, 44, M0, 7); P.oeil(c, r, 0, -210, 32, '#8d7f8a', 0.95, { lw: 4.5, blanc: '#fffdf6' }); });
  }
  function chambre(c, r) {
    velours(c, r, -30, 1950, 40, 596, 25); const p = CHAMBRE.passage;
    // au milieu, le rideau qu'on ouvre : sa tringle de laiton
    velours(c, r, p[0], p[0] + p[2], p[1], p[1] + p[3], 6, { haut: 0.3 }); K.line(c, r, [[p[0] - 34, p[1] - 6], [p[0] + p[2] + 34, p[1] - 6]], 17, INK, 0.6); K.line(c, r, [[p[0] - 34, p[1] - 6], [p[0] + p[2] + 34, p[1] - 6]], 9, LAITON, 0.6); [p[0] - 38, p[0] + p[2] + 38].forEach(x => { K.blob(c, r, x, p[1] - 6, 14, 14, LAITON, 5); K.blob(c, r, x - 3, p[1] - 10, 4, 4, '#fff3c0', 0); });
    zigzag(c, r, 590, 1080);
    seraphin(c, r, 72, 668, 1.12, 1); seraphin(c, r, 1848, 668, 1.12, -1);
    CHAMBRE.fauteuils.forEach(f => fauteuil(c, r, f[0], f[1], 0.98));
    CHAMBRE.socles.forEach((s, i) => socle(c, r, s[0], s[1], i < 4 ? 84 : 116, i < 4 ? 96 : 108));
    P.lumiere(c, { ombre: '#2a0a22', force: 0.46, haut: 0.3, bas: 0.14, feux: [{ x: 960, y: 360, r: 760, k: 1, sy: 0.9, c: '255,200,150', a: 0.16 }, { x: 960, y: 800, r: 1050, k: 0.95, sy: 0.5, c: '255,226,180', a: 0.12 }, { x: 330, y: 660, r: 460, k: 0.75, c: '255,190,140', a: 0.1 }, { x: 1590, y: 660, r: 460, k: 0.75, c: '255,190,140', a: 0.1 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.42, 960, 560, 820, 1380);
  }
  // ce qu'il y a derrière (760 x 976) : la nuit, deux montagnes jumelles, des sapins, et un feu rouge pour personne
  function foret(c, r) {
    P.ciel(c, 0, 976, [[0, '#101a3a'], [0.45, '#2d4a78'], [0.72, '#7f93a4'], [1, '#26403e']], 0, 760); P.etoiles(c, r, 60, 0, 0, 760, 380, '#f6eed6'); P.lune(c, r, 556, 170, 58, { croissant: 0 });
    const mont = (cx, h, w) => { const y = 640; P.forme(c, r, [[cx - w, y], [cx - w * 0.42, y - h * 0.62], [cx - w * 0.2, y - h * 0.8], [cx, y - h], [cx + w * 0.24, y - h * 0.74], [cx + w * 0.5, y - h * 0.48], [cx + w, y]], '#5a6d8e', '#8499a4', 6); K.shape(c, r, [[cx - w * 0.2, y - h * 0.8], [cx, y - h], [cx + w * 0.24, y - h * 0.74], [cx + w * 0.12, y - h * 0.68], [cx + w * 0.05, y - h * 0.78], [cx - w * 0.06, y - h * 0.66], [cx - w * 0.12, y - h * 0.76]], '#f4efe0', 4); };
    mont(210, 330, 250); mont(500, 330, 250); P.brume(c, 520, 660, '200,212,214', 0, 0.7, 0, 760);
    [[40, 300], [130, 250], [220, 210], [330, 180], [430, 190], [540, 220], [640, 260], [730, 310]].forEach((q, i) => P.arbre(c, r, q[0], 690, q[1], { sapin: 1, fill: i % 2 ? '#38605a' : '#2f5450', lw: 4 })); P.brume(c, 600, 720, '190,206,206', 0, 0.6, 0, 760);
    P.forme(c, r, [[-20, 680], [780, 680], [780, 1000], [-20, 1000]], '#33564a', '#16292b', 0); P.forme(c, r, [[300, 690], [420, 690], [640, 980], [90, 980]], '#a08d6c', '#4a4038', 5); [[-10, 860], [70, 640], [150, 500]].forEach((q, i) => { P.arbre(c, r, q[0] + 20, 830 + (2 - i) * 60, 620 - i * 110, { sapin: 1, fill: '#1f3d38', fill2: '#274a41', lw: 5 }); P.arbre(c, r, 740 - q[0], 830 + (2 - i) * 60, 600 - i * 110, { sapin: 1, fill: '#1c3834', fill2: '#24463e', lw: 5 }); });
    // le feu rouge, pendu à son fil, au-dessus du chemin
    P.chainette(c, r, 60, 420, 700, 420, 46, 4, INK); at(c, 380, 466, 1, () => { K.line(c, r, [[0, -4], [0, 16]], 6, INK, 0.5); K.shape(c, r, rondPts(-34, 14, 34, 164, 12), '#d9a531', 7); [[44, '#ff5a3c'], [90, '#5c4a1c'], [136, '#2c4a32']].forEach((q, i) => { K.blob(c, r, 0, q[0], 19, 19, q[1], 5); K.line(c, r, arc(0, q[0] - 4, 23, 20, Math.PI * 1.05, Math.PI * 1.95, 8), 6, INK, 0.5); if (!i) K.blob(c, r, -6, q[0] - 6, 6, 5, '#ffd0b8', 0); }); }); P.lueur(c, 380, 512, 190, '255,80,50', 0.75); P.lueur(c, 380, 800, 240, '255,80,50', 0.22, 0.4);
    // quelqu'un regarde, sur une branche
    K.line(c, r, [[-10, 560], [96, 548], [150, 556]], 9, '#1a1420', 1.4); K.shape(c, r, [[62, 548], [58, 506], [66, 478], [76, 486], [90, 486], [100, 478], [108, 506], [104, 548]], '#1a1420', 0); [[74, 502], [92, 502]].forEach(q => { K.blob(c, r, q[0], q[1], 7, 7, YELLOW, 0); K.blob(c, r, q[0], q[1], 3, 3, INK, 0); });
    P.herbe(c, r, 0, 760, 760, 970, 90, '#0f1f20', 26); P.voile(c, '#101a3a', 0.12, 'multiply'); c.save(); const g = c.createRadialGradient(380, 520, 200, 380, 520, 640); g.addColorStop(0, 'rgba(8,10,24,0)'); g.addColorStop(1, 'rgba(8,10,24,0.6)'); c.fillStyle = g; c.fillRect(0, 0, 760, 976); c.restore();
  }
  // un des deux pans du passage (400 x 1000) : le bord libre est à droite
  function pan(c, r) {
    velours(c, r, 4, 396, 24, 976, 6, { haut: 0.3 }); K.line(c, r, [[388, 26], [386, 500], [389, 974]], 13, INK, 1); K.line(c, r, [[388, 26], [386, 500], [389, 974]], 7, LAITON, 1);
    for (let i = 0; i < 7; i++) { const x = 30 + i * 57; K.ring(c, r, x, 14, 14, 13, 8, 7, LAITON, 3.5); }
  }
  // le carton où s'écrit le mot (1040 x 380) : du papier, un zigzag en haut et en bas
  function carton(c, r) {
    P.portee(c, x => K.shape(x, r, rondPts(16, 16, 1024, 356, 16), '#000', 0), 6, 10, 8, 0.55); K.shape(c, r, rondPts(14, 12, 1024, 356, 16), '#fbf4df', 8); c.save(); K.wobblyPath(c, rondPts(18, 16, 1020, 352, 14), r, 1, true); c.clip();
    [[14, 1], [312, -1]].forEach(q => { box(c, r, 0, q[0], 1040, q[0] + 44, RED, 0); const z = []; for (let i = 0; i <= 40; i++) z.push([i * 26, q[0] + (i % 2 ? 34 : 8)]); K.line(c, r, z, 9, '#fbf4df', 0.8); K.line(c, r, [[0, q[1] > 0 ? q[0] + 45 : q[0] - 1], [1040, q[1] > 0 ? q[0] + 45 : q[0] - 1]], 5, INK, 1); }); c.restore(); K.shape(c, r, rondPts(14, 12, 1024, 356, 16), null, 8); P.matiere(c, { atop: true, pigment: 0.35, grain: 0.5 });
  }

  // ---------- les huit choses (300 x 300, posées sur leur colonne à y = 286)
  const CHOSES = ['lampe', 'cafe', 'tarte', 'buche', 'disque', 'chouette', 'bague', 'miroir'];
  const FAIRE = {
    lampe(c, r) {
      P.halo(c, 150, 118, 146, '255,226,140', 0.75, 0.9); P.ombre(c, 150, 286, 74, 11, 0.55); P.forme(c, r, [[92, 286], [98, 262], [130, 252], [170, 252], [202, 262], [208, 286]], '#e0ac35', '#9a6a1c', 6);
      P.forme(c, r, [[136, 254], [122, 224], [128, 196], [142, 180], [158, 180], [172, 196], [178, 224], [164, 254]], '#3f6fb0', '#22406f', 6); K.line(c, r, [[134, 230], [134, 206], [142, 194]], 5, '#b7cfe8', 0.8); box(c, r, 142, 158, 158, 182, LAITON, 5);
      P.forme(c, r, [[60, 162], [98, 34], [202, 34], [240, 162]], '#fff3c4', '#f2b84a', 7); [[84, 160, 114, 38], [118, 162, 132, 36], [150, 162, 150, 36], [182, 162, 168, 36], [216, 160, 186, 38]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 2.6, '#b9792a', 1)); K.line(c, r, [[60, 160], [240, 160]], 9, '#c2412b', 0.8); K.line(c, r, [[98, 36], [202, 36]], 7, '#c2412b', 0.8);
      K.line(c, r, [[186, 164], [188, 204]], 2.6, INK, 0.6); K.blob(c, r, 188, 210, 7, 9, LAITON, 3.5);
    },
    cafe(c, r) {
      P.ombre(c, 146, 284, 108, 12, 0.55); P.forme(c, r, K.ellipsePts(146, 266, 112, 21, 34), '#f7f1e2', '#b9b0a4', 7); K.blob(c, r, 146, 262, 80, 12, null, 3); K.shape(c, r, arc(232, 196, 34, 36, -Math.PI * 0.55, Math.PI * 0.6, 12).concat(arc(228, 196, 17, 19, Math.PI * 0.6, -Math.PI * 0.55, 12)), '#fffdf6', 6.5);
      P.forme(c, r, [[62, 152], [230, 152], [224, 206], [198, 246], [172, 260], [120, 260], [94, 246], [68, 206]], '#fffdf6', '#d3c9ba', 7); c.save(); K.wobblyPath(c, [[62, 152], [230, 152], [224, 206], [198, 246], [172, 260], [120, 260], [94, 246], [68, 206]], r, 1.5, true); c.clip(); const z = []; for (let i = 0; i <= 14; i++) z.push([54 + i * 14, i % 2 ? 196 : 214]); K.line(c, r, z, 9, INK, 0.6); c.restore();
      P.forme(c, r, K.ellipsePts(146, 152, 85, 19, 30), '#fffdf6', '#e8dfd0', 6.5); P.forme(c, r, K.ellipsePts(146, 155, 71, 13, 28), '#2a1510', '#4a2616', 4); K.line(c, r, [[104, 152], [132, 149]], 3.5, '#a86a3c', 0.5);
      // la fumée : elle tourne deux fois sur elle-même
      [[118, 0], [150, 1], [180, 2]].forEach(q => { const p = []; for (let i = 0; i <= 14; i++) { const u = i / 14; p.push([q[0] + Math.sin(u * 7 + q[1]) * (5 + 13 * u), 132 - u * (104 - 10 * q[1])]); } c.save(); c.globalAlpha = 0.85; K.line(c, r, p, 10, INK, 0.6); K.line(c, r, p, 5.5, '#f4ecd8', 0.6); c.restore(); });
    },
    tarte(c, r) {
      P.ombre(c, 150, 286, 118, 12, 0.55); P.forme(c, r, K.ellipsePts(150, 266, 126, 22, 36), '#dfeaf0', '#8ea6b4', 7); K.blob(c, r, 150, 262, 96, 14, null, 3);
      // la part, vue de trois quarts : la pointe vers nous, la croûte derrière
      K.shape(c, r, [[50, 250], [44, 196], [214, 128], [258, 168], [254, 232]], '#a3202a', 0); P.forme(c, r, [[50, 254], [42, 196], [256, 172], [254, 236]], '#c5302f', '#7a1522', 7); [[84, 226, 15], [118, 230, 14], [152, 220, 15], [186, 222, 14], [220, 212, 15], [100, 206, 10], [170, 202, 11], [204, 196, 10]].forEach(q => { K.blob(c, r, q[0], q[1], q[2], q[2] * 0.92, '#e2483c', 4.5); K.blob(c, r, q[0] - 4, q[1] - 5, 3.5, 3, '#ffd6c4', 0); });
      P.forme(c, r, [[48, 262], [50, 246], [254, 228], [256, 246]], '#e9b25a', '#b5752a', 6); const dessus = [[40, 196], [196, 104], [262, 168]]; P.forme(c, r, dessus, '#f3c676', '#d1913d', 7);
      c.save(); K.wobblyPath(c, dessus, r, 1.5, true); c.clip(); [0, 1, 2, 3].forEach(i => K.shape(c, r, [[80 + i * 46, 210], [96 + i * 46, 206], [172 + i * 26, 96], [160 + i * 26, 96]], '#b32a2c', 3.5)); [0, 1].forEach(i => K.line(c, r, [[60, 176 - i * 34], [270, 190 - i * 34]], 9, '#f3c676', 1)); c.restore(); K.shape(c, r, dessus, null, 7);
      K.limb(c, r, [[196, 106], [220, 122], [240, 142], [258, 168]], 24, '#dfa04a'); [[204, 108], [220, 122], [236, 138], [250, 156]].forEach(p => K.line(c, r, [[p[0] - 7, p[1] + 7], [p[0] + 6, p[1] - 8]], 3.5, '#8a5420', 0.5)); [[96, 262, 24], [164, 258, 16], [214, 250, 20]].forEach(g => { K.limb(c, r, [[g[0], g[1] - 14], [g[0], g[1] + g[2] * 0.4]], 9, '#c5302f'); });
      // une cerise, posée dessus
      K.blob(c, r, 150, 120, 20, 19, '#e2483c', 5.5); K.blob(c, r, 143, 113, 5, 4, '#ffd6c4', 0); K.line(c, r, [[152, 102], [162, 74], [184, 58]], 5, INK, 1);
    },
    buche(c, r) {
      P.ombre(c, 150, 288, 120, 11, 0.55); P.forme(c, r, [[34, 268], [46, 232], [92, 238], [150, 230], [208, 238], [254, 232], [266, 268], [208, 284], [150, 280], [92, 284]], '#4a78b8', '#25477c', 7); K.line(c, r, [[60, 256], [150, 250], [240, 256]], 3, '#16294a', 1.6); [[36, 266, -1], [264, 266, 1]].forEach(q => { K.blob(c, r, q[0], q[1], 9, 9, LAITON, 4); [-1, 0, 1].forEach(k => K.line(c, r, [[q[0], q[1] + 6], [q[0] + q[2] * 6 + k * 5, q[1] + 24]], 3.5, LAITON, 0.6)); });
      const corps = [[70, 118], [212, 96], [238, 118], [246, 166], [232, 210], [92, 238], [64, 220], [52, 176]]; P.forme(c, r, corps, '#a26a3c', '#5a3420', 7.5); P.dans(c, r, corps, 0, () => { for (let i = 0; i < 12; i++) { const y = 118 + i * 9.5 + r() * 5, x = 96 + r() * 60; K.line(c, r, [[x, y + 6], [x + 50 + r() * 60, y - 4]], 3.2, '#3a2016', 1.8); } }); K.shape(c, r, corps, null, 7.5);
      // la coupe, ses cernes ; un nœud du bois qui regarde ; une branche cassée, une feuille
      P.forme(c, r, K.ellipsePts(82, 178, 40, 58, 30), '#f0cf94', '#cf9d58', 7); [[28, 42], [18, 27], [8, 13]].forEach(q => K.blob(c, r, 82, 180, q[0], q[1], null, 3.4)); K.line(c, r, [[86, 180], [108, 146]], 3, INK, 0.8);
      P.oeil(c, r, 178, 164, 25, YELLOW, 0.85, { lw: 5, blanc: '#e9c78c' }); K.line(c, r, arc(178, 166, 38, 30, Math.PI * 1.1, Math.PI * 1.9, 10), 3.5, '#3a2016', 1); K.limb(c, r, [[200, 104], [212, 66], [204, 44]], 15, '#8a5832'); K.shape(c, r, [[208, 62], [236, 40], [258, 46], [240, 66]], '#5f8f5a', 5); K.line(c, r, [[212, 60], [248, 49]], 2.6, INK, 0.5);
    },
    disque(c, r) {
      P.ombre(c, 150, 288, 124, 11, 0.55); P.forme(c, r, [[24, 214], [276, 214], [268, 282], [32, 282]], '#d2553c', '#8a2a20', 7.5); K.line(c, r, [[30, 232], [270, 232]], 3.5, INK, 0.8); for (let i = 0; i < 9; i++) K.line(c, r, [[58 + i * 12, 244], [58 + i * 12, 270]], 4, '#4a1512', 0.4); [[206, 257], [238, 257]].forEach(p => { K.blob(c, r, p[0], p[1], 11, 11, OS, 4.5); K.line(c, r, [[p[0], p[1]], [p[0] + 5, p[1] - 7]], 3.5, INK, 0.3); });
      P.forme(c, r, [[40, 214], [54, 184], [246, 184], [260, 214]], '#f3e6c4', '#c9b488', 6);
      // le disque, dressé vers nous pour qu'on le voie
      K.blob(c, r, 140, 112, 100, 98, '#17131c', 7); [84, 70, 56, 44].forEach(q => { c.save(); c.globalAlpha = 0.75; K.blob(c, r, 140, 112, q, q * 0.98, null, 0); c.strokeStyle = '#514a60'; c.lineWidth = 2; c.beginPath(); c.ellipse(140, 112, q, q * 0.98, 0, 0, TAU); c.stroke(); c.restore(); });
      c.save(); c.globalAlpha = 0.4; [[-2.5, -2.1], [0.6, 1]].forEach(a => { c.beginPath(); c.moveTo(140, 112); c.arc(140, 112, 92, a[0], a[1]); c.closePath(); c.fillStyle = '#9a92b4'; c.fill(); }); c.restore(); K.blob(c, r, 140, 112, 34, 33, RED, 5.5); const z = []; for (let i = 0; i <= 8; i++) z.push([116 + i * 6, i % 2 ? 98 : 106]); K.line(c, r, z, 4, OS, 0.4); K.blob(c, r, 140, 112, 6, 6, OS, 3.5);
      K.blob(c, r, 252, 184, 15, 12, LAITON, 5); K.line(c, r, [[252, 182], [256, 92], [226, 56], [196, 74]], 12, INK, 0.8); K.line(c, r, [[252, 182], [256, 92], [226, 56], [196, 74]], 6, '#e9e2d2', 0.8); K.shape(c, r, [[204, 60], [184, 72], [190, 92], [212, 80]], '#e9e2d2', 5);
    },
    chouette(c, r) {
      P.ombre(c, 150, 288, 96, 11, 0.55); P.forme(c, r, [[56, 270], [244, 266], [250, 288], [50, 288]], '#7a5232', '#4a2d1c', 6.5); K.limb(c, r, [[62, 262], [150, 254], [242, 258]], 22, '#8a6240'); K.blob(c, r, 62, 262, 9, 11, '#e2bd86', 4);
      const corps = [[150, 40], [196, 58], [222, 112], [224, 176], [204, 232], [176, 256], [124, 256], [96, 232], [76, 176], [78, 112], [104, 58]]; P.forme(c, r, corps, '#a98a62', '#67503a', 7.5);
      [-1, 1].forEach(m => { K.shape(c, r, [[150 + m * 58, 116], [150 + m * 82, 160], [150 + m * 74, 224], [150 + m * 44, 246], [150 + m * 46, 180]], '#7b6047', 6); [150, 176, 202].forEach(y => K.line(c, r, [[150 + m * 50, y], [150 + m * 70, y + 10]], 3.4, '#33261c', 1)); });
      K.shape(c, r, [[112, 150], [188, 150], [184, 224], [150, 248], [116, 224]], '#ecd9ae', 5); for (let j = 0; j < 4; j++) for (let i = 0; i < 4 - (j > 2); i++) { const x = 124 + i * 17 + (j % 2) * 7, y = 168 + j * 18; K.line(c, r, [[x - 5, y - 4], [x, y + 3], [x + 5, y - 4]], 3.4, '#7b5a38', 0.5); }
      [-1, 1].forEach(m => K.shape(c, r, [[150 + m * 22, 66], [150 + m * 60, 20], [150 + m * 56, 82]], '#7b6047', 6)); [-1, 1].forEach(m => { K.blob(c, r, 150 + m * 32, 104, 37, 37, '#f4e6c2', 6.5); for (let i = 0; i < 12; i++) { const a = i / 12 * TAU; K.line(c, r, [[150 + m * 32 + Math.cos(a) * 27, 104 + Math.sin(a) * 27], [150 + m * 32 + Math.cos(a) * 34, 104 + Math.sin(a) * 34]], 2.4, '#7b5a38', 0.4); } K.blob(c, r, 150 + m * 32, 104, 22, 22, '#f0b429', 5); K.blob(c, r, 150 + m * 32, 104, 11, 11, INK, 0); K.blob(c, r, 150 + m * 32 - 5, 98, 4, 4, '#fffdf0', 0); });
      K.shape(c, r, [[138, 120], [162, 120], [150, 148]], '#e0862c', 5); [128, 172].forEach(x => [-9, 0, 9].forEach(d => K.limb(c, r, [[x + d, 246], [x + d, 262]], 7, '#e0862c'))); K.line(c, r, [[96, 128], [204, 128]], 0, INK, 0);
      // empaillée : la couture, et l'étiquette du taxidermiste
      K.line(c, r, [[196, 232], [226, 244]], 2.6, INK, 0.6); at(c, 240, 250, 1, () => { K.shape(c, r, [[-14, -10], [16, -10], [16, 10], [-14, 10], [-20, 0]], OS, 4); K.line(c, r, [[-6, -2], [10, -2]], 2.2, INK, 0.3); K.line(c, r, [[-6, 4], [6, 4]], 2.2, INK, 0.3); }, 0.2);
    },
    bague(c, r) {
      P.ombre(c, 150, 288, 104, 11, 0.55); P.forme(c, r, [[62, 28], [238, 28], [248, 148], [52, 148]], '#a02a34', '#5a121e', 7.5); P.forme(c, r, [[80, 44], [220, 44], [228, 138], [72, 138]], '#fbf3e0', '#cdbfa4', 5); [104, 128, 152, 176, 200].forEach((x, i) => K.line(c, r, [[x, 48], [x + (i - 2) * 3, 136]], 2.6, '#a8987c', 1));
      P.forme(c, r, [[46, 206], [254, 206], [246, 282], [54, 282]], '#c5353c', '#6d1622', 7.5); K.line(c, r, [[56, 222], [244, 222]], 3.5, '#4a0f18', 0.8); K.blob(c, r, 150, 244, 12, 12, LAITON, 5); P.forme(c, r, [[52, 208], [62, 178], [238, 178], [248, 208]], '#3a1520', '#5d1c2a', 6);
      // l'anneau, et sa pierre verte qui a vu passer du monde
      K.ring(c, r, 150, 152, 56, 56, 40, 40, '#e8b83c', 6.5); K.line(c, r, arc(150, 152, 49, 49, Math.PI * 0.75, Math.PI * 1.15, 8), 5, '#fff3c0', 0.5); P.forme(c, r, [[52, 208], [58, 192], [242, 192], [248, 208]], '#8a2230', '#5d1c2a', 0); K.line(c, r, [[58, 192], [242, 192]], 5, INK, 0.8);
      const p = [[112, 88], [128, 66], [172, 66], [188, 88], [172, 114], [128, 114]]; P.forme(c, r, p, '#59b984', '#1f6b48', 6.5); K.line(c, r, [[112, 88], [188, 88]], 3, '#12402c', 0.5); [[128, 66, 136, 88, 128, 114], [172, 66, 164, 88, 172, 114]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]], [l[4], l[5]]], 3, '#12402c', 0.5)); K.shape(c, r, [[124, 72], [140, 70], [134, 84], [120, 84]], 'rgba(255,255,255,0.65)', 0); [[196, 56], [104, 58]].forEach(q => { K.line(c, r, [[q[0] - 9, q[1]], [q[0] + 9, q[1]]], 3.5, '#fff6d0', 0.3); K.line(c, r, [[q[0], q[1] - 9], [q[0], q[1] + 9]], 3.5, '#fff6d0', 0.3); });
    },
    miroir(c, r) {
      P.ombre(c, 150, 288, 86, 11, 0.55); P.forme(c, r, [[94, 286], [106, 262], [136, 254], [164, 254], [194, 262], [206, 286]], '#e0ac35', '#8f611a', 6.5); K.limb(c, r, [[150, 256], [150, 214]], 17, LAITON);
      P.forme(c, r, K.ellipsePts(150, 122, 92, 104, 40), '#efbf45', '#a87420', 7.5); for (let i = 0; i < 16; i++) { const a = i / 16 * TAU; K.blob(c, r, 150 + Math.cos(a) * 82, 122 + Math.sin(a) * 94, 7, 7, '#fbe39a', 3.5); } const v = K.ellipsePts(150, 122, 70, 82, 36); P.forme(c, r, v, '#bcd9ea', '#5f8fb8', 6);
      // dedans : la même pièce, et quelqu'un qui n'est pas dans la pièce
      P.dans(c, r, v, 0, () => { box(c, r, 60, 20, 240, 132, '#c8402c', 0); for (let i = 0; i < 8; i++) K.line(c, r, [[70 + i * 22, 30], [70 + i * 22, 132]], 5, '#7c1a22', 0.8); box(c, r, 60, 132, 240, 220, '#f2e8cd', 0); for (let k = 0; k < 3; k++) { const z = []; for (let i = 0; i <= 14; i++) z.push([60 + i * 14, 146 + k * 22 + (i % 2 ? 10 : 0)]); K.line(c, r, z, 9, '#1b1620', 0.5); }
        K.shape(c, r, [[120, 214], [124, 150], [136, 132], [164, 132], [176, 150], [180, 214]], '#17131c', 5); K.blob(c, r, 150, 110, 25, 29, '#17131c', 5); P.oeil(c, r, 150, 108, 17, '#e8e2d4', 0.9, { lw: 3.5, blanc: '#fffdf6' }); c.save(); c.globalAlpha = 0.4; K.shape(c, r, [[84, 90], [128, 40], [146, 40], [84, 116]], '#ffffff', 0); K.shape(c, r, [[184, 200], [222, 150], [222, 168], [200, 200]], '#ffffff', 0); c.restore(); }); K.shape(c, r, v, null, 6);
      K.blob(c, r, 150, 16, 13, 13, '#c2412b', 5); K.blob(c, r, 146, 12, 4, 3, '#ffd6c4', 0);
    }
  };
  function choseRouge(c, r, k) { FAIRE[CHOSES[k]](c, r); P.matiere(c, { atop: true, pigment: 0.4, grain: 0.5 }); }

  // ---------- le double d'un héros (360 x 540) : sa carte à l'envers, en costume noir, les yeux blancs. Il s'est assis.
  const YEUX = { rat: [[299, 250, 21]], crapaud: [[173, 261, 42], [343, 261, 42]], hibou: [[212, 256, 49], [304, 256, 49]], serpent: [[356, 244, 19]], poisson: [[316, 404, 21]], chien: [[199, 250, 22], [315, 250, 22]] };
  function double(c, r, im, h) {
    const w = 210, k = w / 512, H = 800 * k, X = 75, Y = 26;
    // les bras de l'habit, sur les accoudoirs
    [-1, 1].forEach(m => { K.limb(c, r, [[180 + m * 96, 168], [180 + m * 142, 236], [180 + m * 146, 306]], 42, '#211c29'); K.line(c, r, [[180 + m * 130, 210], [180 + m * 154, 258]], 4, '#5d5670', 1); K.shape(c, r, [[180 + m * 146 - 22, 300], [180 + m * 146 + 22, 300], [180 + m * 146 + 20, 320], [180 + m * 146 - 20, 320]], OS, 5); K.blob(c, r, 180 + m * 147, 336, 20, 19, '#fffdf6', 6); [-8, 1, 10].forEach(d => K.line(c, r, [[180 + m * 147 + d, 340], [180 + m * 147 + d, 352]], 3, INK, 0.4)); });
    P.portee(c, x => x.fillRect(X, Y, w, H), 6, 8, 8, 0.6); c.save(); c.translate(X + w, Y); c.scale(-k, k); c.drawImage(im, 0, 0, 512, 800);
    (YEUX[h] || []).forEach(q => { K.blob(c, r, q[0], q[1], q[2] * 1.06, q[2] * 1.06, '#fffef8', 9); c.save(); c.globalAlpha = 0.5; K.blob(c, r, q[0], q[1] + q[2] * 0.2, q[2] * 0.7, q[2] * 0.55, '#d9dfe6', 0); c.restore(); }); c.restore();
    // l'ombre sur la carte : il est assis au fond
    c.save(); c.globalCompositeOperation = 'source-atop'; const g = c.createLinearGradient(0, Y, 0, Y + H); g.addColorStop(0, 'rgba(60,8,30,0.12)'); g.addColorStop(1, 'rgba(40,6,30,0.42)'); c.fillStyle = g; c.fillRect(X, Y, w, H); c.restore(); K.shape(c, r, [[X, Y], [X + w, Y], [X + w, Y + H], [X, Y + H]], null, 6);
    // la cravate et les jambes croisées
    K.shape(c, r, [[168, Y + H - 34], [192, Y + H - 34], [196, Y + H - 4], [180, Y + H + 12], [164, Y + H - 4]], RED, 5);
    P.forme(c, r, [[84, 336], [276, 336], [284, 392], [250, 414], [110, 414], [76, 392]], '#2b2534', '#15111b', 7); K.limb(c, r, [[232, 388], [206, 452], [196, 508]], 44, '#1b1722'); K.limb(c, r, [[120, 384], [212, 412], [282, 436], [300, 470]], 44, '#262030'); K.line(c, r, [[136, 376], [212, 398], [270, 418]], 4, '#5d5670', 1);
    K.shape(c, r, [[172, 506], [216, 506], [222, 530], [150, 532], [152, 518]], '#0f0c14', 6); K.line(c, r, [[160, 520], [178, 514]], 4, '#8d86a2', 0.5); K.shape(c, r, [[284, 462], [318, 474], [322, 502], [306, 524], [290, 512], [280, 488]], '#0f0c14', 6); K.line(c, r, [[312, 484], [312, 502]], 4, '#8d86a2', 0.5);
  }
  // le fauteuil seul, pour le compte rendu (300 x 300)
  const fauteuilSeul = (c, r) => fauteuil(c, r, 150, 290, 1.04);

  // un rond à main levée, blanc cerné de noir : l'écran le teinte (or : juste, rouge : faux). 240 x 240
  function rond(c, r) { K.shape(c, r, K.ellipsePts(120, 120, 98, 98, 40), null, 24); const p = K.ellipsePts(120, 120, 98, 98, 40); c.save(); c.strokeStyle = '#ffffff'; c.lineWidth = 13; c.lineJoin = 'round'; K.wobblyPath(c, p, r, 1.5, true); c.stroke(); c.restore(); }

  Object.assign(window.minijeux, { rond, CHAMBRE, CHOSES, chambre, foret, pan, carton, choseRouge, double, fauteuilSeul });
})();
