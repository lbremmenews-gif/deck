// Les événements en mini-jeux (demande de Loïc du 24 décembre 2026) : décors et pièces du lot 1, la Planche Ouija, la Statue, la Garde de Nuit.
// Même peinture que le Carole Hotel (lieux.js, peinture.js). Export : minijeuxkit.js. Écrans : CombatScreen.Live*.cs. Règles : Rules/Flow/LiveGame.cs.
// Décors de 1920 x 1080 ; les 64 px du haut passent sous la barre du jeu, les 100 px du bas sous le bandeau de la table.
// Les places que le jeu utilise sont dans les constantes en capitales, recopiées dans le C#.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture, Fo = window.foire;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const OS = '#f3ead0', LAITON = '#d9a531', NUIT = '#17131f', PIERRE = '#a7a59c', PIERRE2 = '#7d7c7a', TAU = Math.PI * 2;
  const lerp = (a, b, t) => a + (b - a) * t;
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const at = (c, dx, dy, s, fn) => { c.save(); c.translate(dx, dy); if (s) c.scale(s, s); fn(); c.restore(); };

  // ================================================================== LA PLANCHE OUIJA
  // la place d'une lettre (LiveOuija.Spot) : deux arcs de treize
  const spot = l => { const u = (l % 13 - 6) / 6; return [960 + 640 * u, (l < 13 ? 440 : 610) + 70 * u * u]; };
  const BOUGIES = [[92, 540], [124, 730], [84, 912]];   // le pied de chaque bougie
  function planche(c, r, sansOmbre) {
    // la planche : un long ovale de bois clair, un liseré de laiton, des coins sculptés
    const pts = []; for (let i = 0; i < 64; i++) { const a = i / 64 * TAU, co = Math.cos(a), si = Math.sin(a); pts.push([960 + Math.sign(co) * Math.pow(Math.abs(co), 0.34) * 746, 632 + Math.sign(si) * Math.pow(Math.abs(si), 0.38) * 318]); }
    if (!sansOmbre) P.portee(c, x => K.shape(x, r, pts, '#000', 0), 14, 26, 18, 0.65);
    P.forme(c, r, pts, '#dcb77c', '#b98a4e', 9);
    P.dans(c, r, pts, 0, () => {
      for (let i = 0; i < 46; i++) { const y = 316 + i * 14; c.save(); c.globalAlpha = 0.1 + r() * 0.12; K.line(c, r, [[200, y], [620, y + (r() - 0.5) * 14], [1240, y + (r() - 0.5) * 14], [1720, y]], 1.5 + r() * 2, '#5a3518', 2); c.restore(); }
      [[520, 800], [1390, 700]].forEach(n => { for (let k = 0; k < 4; k++) { c.save(); c.globalAlpha = 0.25; K.blob(c, r, n[0], n[1], 40 - k * 9, 15 - k * 3.4, null, 2); c.restore(); } });
    });
    const inner = pts.map(p => [960 + (p[0] - 960) * 0.962, 632 + (p[1] - 632) * 0.94]);
    K.shape(c, r, inner, null, 3.5);
    // le soleil et la lune, qui dorment d'un œil
    K.rays(c, r, 344, 392, 32, 40, 56, 12, RED, YELLOW, 2.5); K.blob(c, r, 344, 392, 32, 32, YELLOW, 4); P.oeil(c, r, 344, 392, 17, RED, 0.8);
    K.shape(c, r, K.ellipsePts(1562, 392, 50, 50, 22, -2.1, 2.1).concat(K.ellipsePts(1538, 392, 40, 40, 16, 1.55, -1.55)), OS, 4); K.line(c, r, [[1586, 384], [1600, 388]], 3.5, INK, 0.5);
    L.txt(c, 'OUI', 470, 384, 40, { font: L.TITLE, spacing: 4 }); L.txt(c, 'NON', 1440, 384, 40, { font: L.TITLE, spacing: 4 });
    // la main de l'au-delà, au milieu du haut : un œil dans une paume
    P.oeil(c, r, 960, 376, 40, RED, 0.9, { fente: true, lw: 4 });
    for (let i = 0; i < 9; i++) { const a = -Math.PI + i / 8 * Math.PI; K.line(c, r, [[960 + Math.cos(a) * 56, 366 + Math.sin(a) * 30], [960 + Math.cos(a) * 74, 366 + Math.sin(a) * 42]], 3.5, INK, 0.5); }
    // les lettres, brûlées dans le bois
    for (let l = 0; l < 26; l++) { const p = spot(l), ch = String.fromCharCode(65 + l); L.txt(c, ch, p[0] + 2, p[1] + 3, 74, { font: L.TITLE, color: 'rgba(255,225,170,0.5)' }); L.txt(c, ch, p[0], p[1], 74, { font: L.TITLE, color: '#241318' }); }
    // en bas : l'adieu, entre deux yeux fermés
    L.txt(c, 'AU REVOIR', 960, 858, 44, { font: L.TITLE, spacing: 12 });
    [-1, 1].forEach(s => { K.line(c, r, [[960 + s * 250, 858], [960 + s * 330, 858]], 4, INK, 1); K.shape(c, r, [[960 + s * 346, 844], [960 + s * 360, 858], [960 + s * 346, 872], [960 + s * 332, 858]], RED, 3); });
  }
  function ouija(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    // le salon du fond : papier peint prune, un portrait de chaque côté, les rideaux tirés
    L.wallpaper(c, 7101, 0, 0, 1920, 330, { base: '#4a2b4f', baseA: 1, stripe: '#3d2244', stripeA: 0.95, lineA: 0.45, motif: LAITON, step: 96 });
    P.rideau(c, r, -20, 250, 40, 420, { c0: '#8d2c30', c1: '#4d1822' }); P.rideau(c, r, 1940, 1670, 40, 420, { c0: '#8d2c30', c1: '#4d1822' });
    // la nappe : un velours vert nuit qui tombe vers nous, à franges d'or
    P.forme(c, r, [[-30, 300], [1950, 300], [1950, 1100], [-30, 1100]], '#1f4a45', '#12302f', 6);
    for (let i = 0; i < 60; i++) { const x = r() * 1920, y = 320 + r() * 740; c.save(); c.globalAlpha = 0.18; K.line(c, r, [[x, y], [x + 60 + r() * 90, y + 6]], 3, '#0a1c1c', 2); c.restore(); }
    box(c, r, -10, 292, 1930, 312, LAITON, 4); for (let i = 0; i < 97; i++) K.line(c, r, [[i * 20, 312], [i * 20 + 2, 330]], 3.5, i % 2 ? LAITON : '#a87a22', 1);
    planche(c, r);
    // du sel renversé, trois allumettes, une clé
    for (let i = 0; i < 90; i++) { const a = r() * TAU, d = r() * 60; K.blob(c, r, 1812 + Math.cos(a) * d * 1.4, 556 + Math.sin(a) * d * 0.7, 1.6 + r() * 1.6, 1.4, OS, 0); }
    [[1776, 850, 0.5], [1822, 872, -0.3], [1800, 912, 0.15]].forEach(m => { const dx = Math.cos(m[2]) * 34, dy = Math.sin(m[2]) * 34; K.line(c, r, [[m[0] - dx, m[1] - dy], [m[0] + dx, m[1] + dy]], 6, '#caa36a', 1); K.blob(c, r, m[0] + dx, m[1] + dy, 6, 5, INK, 0); });
    L.key(c, r, 1800, 690, 1.0, LAITON, '145');
    // des coulures de cire sous les bougies
    BOUGIES.forEach((b, i) => { P.ombre(c, b[0] + 10, b[1] + 4, 84, 22, 0.6); K.blob(c, r, b[0], b[1], 54, 17, LAITON, 4); K.blob(c, r, b[0], b[1] - 5, 40, 11, '#e8d9b0', 3); });
    P.lumiere(c, { ombre: '#1a1430', force: 0.36, haut: 0.25, feux: [{ x: 120, y: 520, r: 900, k: 0.85, sy: 0.8, c: '255,190,110', a: 0.24 }, { x: 960, y: 600, r: 980, sy: 0.62, k: 1, c: '255,206,140', a: 0.14 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.38, 960, 600, 780, 1340);
  }
  // la goutte : un cœur de laiton percé d'une lentille, vu de dessus (260 x 300 ; le trou est au milieu, en (130, 130))
  function goutte(c, r) {
    P.ombre(c, 136, 160, 120, 120, 0.5);
    const pts = []; for (let i = 0; i < 40; i++) { const a = i / 40 * TAU - Math.PI / 2, k = Math.cos((a + Math.PI / 2) / 2), p = 98 + 6 * Math.cos(a * 2); pts.push([130 + Math.cos(a) * p * (0.9 + 0.1 * k), 130 + Math.sin(a) * p + (Math.sin(a) > 0 ? Math.pow(Math.sin(a), 6) * 52 : 0)]); }
    P.forme(c, r, pts, '#f0c65a', '#b57f22', 7); K.shape(c, r, pts.map(p => [130 + (p[0] - 130) * 0.88, 132 + (p[1] - 132) * 0.88]), null, 2.5);
    [[-58, 76], [58, 76], [0, -82]].forEach(p => { K.blob(c, r, 130 + p[0], 130 + p[1], 9, 9, '#7d5416', 2.5); });
    c.save(); c.globalCompositeOperation = 'destination-out'; c.beginPath(); c.arc(130, 130, 52, 0, TAU); c.fill(); c.restore();
    K.blob(c, r, 130, 130, 54, 54, 'rgba(210,235,240,0.16)', 7); K.line(c, r, [[100, 106], [114, 94]], 6, 'rgba(255,255,255,0.75)', 1); K.blob(c, r, 130, 130, 61, 61, null, 2);
    P.oeil(c, r, 130, 244, 18, RED, 0.9, { lw: 2.5 });
  }
  // une bougie de la table : allumée (la flamme bouge à part) ou éteinte, qui fume (120 x 240 ; le pied au milieu du bas, la mèche en (60, 92))
  function bougie(c, r, lit) {
    P.forme(c, r, [[36, 232], [38, 104], [84, 102], [86, 232]], '#f6ecd0', '#cbb890', 5);
    [[42, 108, 60], [58, 104, 34], [78, 108, 84]].forEach(d => K.limb(c, r, [[d[0], d[1]], [d[0] + 1, d[1] + d[2]]], 9, '#fbf4e0'));
    K.line(c, r, [[60, 104], [61, 90]], 4, INK, 0.5);
    if (!lit) { c.save(); c.globalAlpha = 0.7; K.line(c, r, [[61, 86], [50, 62], [70, 40], [54, 14]], 7, '#b9b4c4', 1); K.line(c, r, [[61, 86], [50, 62], [70, 40], [54, 14]], 2, INK, 1); c.restore(); }
  }
  function flamme(c, r, k) { P.halo(c, 80, 120, 80, '255,190,90', 0.5); P.flamme(c, 80, 150, 19, 78, k); }
  // le doigt posé d'un joueur : la patte de son héros, vue de sa place ; le dessin vient de la fête (foire_patte_<héros>)

  // ================================================================== LA STATUE
  // deux couloirs du même hôtel, côte à côte, séparés par un pilier ; le point de fuite de chacun
  const COULOIRS = [{ x: 480, y: 420 }, { x: 1440, y: 420 }];
  function couloir(c, r, seed, x0, x1, vx, vy, o) {
    c.save(); c.beginPath(); c.rect(x0, 0, x1 - x0, 1080); c.clip();
    const fw = 74, fh = 96, F = [[vx - fw, vy - fh], [vx + fw, vy - fh], [vx + fw, vy + fh], [vx - fw, vy + fh]], w = 620, top = -330, bot = 1190;
    const N = [[vx - w, top], [vx + w, top], [vx + w, bot], [vx - w, bot]], q = t => N.map((n, i) => [lerp(F[i][0], n[0], t), lerp(F[i][1], n[1], t)]);
    // les quatre faces
    K.shape(c, r, [N[0], N[1], F[1], F[0]], '#cfc6ad', 4);
    K.shape(c, r, [N[0], F[0], F[3], N[3]], o.mur, 5); K.shape(c, r, [N[1], F[1], F[2], N[2]], o.mur2, 5);
    // le tapis : une bande rouge à losanges qui fuit
    K.shape(c, r, [F[3], F[2], N[2], N[3]], '#3b2a2a', 5);
    const xs = (t, u) => lerp(q(t)[3][0], q(t)[2][0], u), ys = t => q(t)[2][1];
    K.shape(c, r, [[xs(0, 0.2), ys(0)], [xs(0, 0.8), ys(0)], [xs(1, 0.8), ys(1)], [xs(1, 0.2), ys(1)]], o.tapis, 4);
    let t = 0.03, k = 0; while (t < 1) { const t2 = Math.min(1, t * 1.42 + 0.012), tm = (t + t2) / 2; K.shape(c, r, [[xs(tm, 0.24), ys(tm)], [xs(t, 0.5), ys(t)], [xs(tm, 0.76), ys(tm)], [xs(t2, 0.5), ys(t2)]], k % 2 ? LAITON : '#2a1720', 2 + tm * 3); K.shape(c, r, [[xs(tm, 0.37), ys(tm)], [xs(lerp(t, tm, 0.5), 0.5), ys(lerp(t, tm, 0.5))], [xs(tm, 0.63), ys(tm)], [xs(lerp(tm, t2, 0.5), 0.5), ys(lerp(tm, t2, 0.5))]], o.tapis, 1.5 + tm * 2); t = t2; k++; }
    // boiseries, cimaise de laiton
    [[0, 3], [1, 2]].forEach(e => { const m = (p, z) => { const a = q(p); return [a[e[0]][0], lerp(a[e[0]][1], a[e[1]][1], z)]; };
      K.shape(c, r, [m(0, 0.66), m(1, 0.66), m(1, 1), m(0, 1)], L.WOOD, 4); K.shape(c, r, [m(0, 0.63), m(1, 0.63), m(1, 0.665), m(0, 0.665)], LAITON, 3);
      // les portes : elles rapetissent, chacune a son numéro
      [[0.05, 0.085], [0.12, 0.19], [0.27, 0.42], [0.6, 0.9]].forEach((d, i) => { K.shape(c, r, [m(d[0], 0.26), m(d[1], 0.26), m(d[1], 1), m(d[0], 1)], i === o.noire ? NUIT : o.porte, 2 + i * 1.4); if (i !== o.noire) { const a = lerp(d[0], d[1], 0.18), b = lerp(d[0], d[1], 0.82); K.shape(c, r, [m(a, 0.33), m(b, 0.33), m(b, 0.58), m(a, 0.58)], null, 1 + i * 0.8); K.shape(c, r, [m(a, 0.66), m(b, 0.66), m(b, 0.93), m(a, 0.93)], null, 1 + i * 0.8); const h = m(lerp(d[0], d[1], 0.86), 0.62); K.blob(c, r, h[0], h[1], 2 + i * 3, 2 + i * 3, LAITON, 1 + i * 0.6); } });
      // les appliques
      [[0.1, 0.35], [0.22, 0.55], [0.5, 1]].forEach(s => { const p = m(s[0], 0.42); L.glow(c, p[0], p[1] - 8 * s[1], 170 * s[1], 0.32); L.sconce(c, seed + s[0] * 100, p[0], p[1], s[1] * 1.2); }); });
    // le fond : une niche noire, un arc, un œil fermé gravé au-dessus
    K.shape(c, r, F, '#0e0b14', 5); K.shape(c, r, P.archePts(vx, vy + fh, 112, 168, false), '#1b1623', 4);
    // les caissons du plafond
    [0.1, 0.24, 0.5].forEach(p => { const a = q(p); K.line(c, r, [a[0], a[1]], 1.5 + p * 5, INK, 1); });
    c.restore();
  }
  function statue(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    couloir(c, r, 7200, 0, 960, COULOIRS[0].x, COULOIRS[0].y, { mur: '#39545a', mur2: '#2f484f', tapis: '#8d2c30', porte: '#5a3428', noire: 2 });
    couloir(c, r, 7300, 960, 1920, COULOIRS[1].x, COULOIRS[1].y, { mur: '#8a4133', mur2: '#76372c', tapis: '#2f5a4e', porte: '#33404a', noire: 1 });
    // le pilier du milieu : du marbre veiné, un écriteau
    P.colonne(c, r, 960, -20, 1100, 150, { c0: '#cbbf9f', c1: '#6a6058', nu: true });
    L.plaque(c, 7210, 960, 320, 300, 96, 'MERCI DE LES REGARDER', { size: 18, spacing: 1, sub: 'la direction', subSize: 16 });
    P.oeil(c, r, 960, 222, 40, RED, 1, { lw: 4 });
    P.lumiere(c, { ombre: '#17142a', force: 0.5, haut: 0.2, bas: 0.25, feux: COULOIRS.map(q => ({ x: q.x, y: 470, r: 640, k: 0.95, sy: 0.9, c: '255,205,140', a: 0.16 })) });
    COULOIRS.forEach(q => P.ombre(c, q.x, q.y + 20, 130, 130, 0.6));
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.45, 960, 560, 800, 1360);
  }
  // l'ange de pierre (760 x 960 ; ses pieds au milieu du bas). Pose 0 : un doigt sur les lèvres ; 1 : une main tendue ; 2 : tout près, les deux mains, la bouche ouverte.
  // Six ailes, un seul grand œil gravé sur chaque plume : il est de la famille des anges du Paradis.
  function ange(c, r, pose) {
    const S = PIERRE, S2 = PIERRE2, CL = '#c9c6b8', cx = 380;
    const plume = (bx, by, a, len, w, fill) => { const tx = bx + Math.cos(a) * len, ty = by + Math.sin(a) * len, nx = -Math.sin(a) * w, ny = Math.cos(a) * w; K.shape(c, r, [[bx, by], [lerp(bx, tx, 0.45) + nx, lerp(by, ty, 0.45) + ny], [tx + nx * 0.25, ty + ny * 0.25], [tx, ty], [lerp(bx, tx, 0.45) - nx * 0.5, lerp(by, ty, 0.45) - ny * 0.5]], fill, 4);
      const ex = lerp(bx, tx, 0.62), ey = lerp(by, ty, 0.62); c.save(); c.translate(ex, ey); c.rotate(a); P.oeil(c, r, 0, 0, w * 0.42, pose === 2 ? RED : '#4c4a4c', pose === 0 ? 0.02 : pose === 1 ? 0.55 : 1, { blanc: '#dcd8c8', lw: 2.5 }); c.restore(); };
    // les ailes : serrées, puis ouvertes, puis dressées
    [-1, 1].forEach(s => { const open = [0.2, 0.55, 0.95][pose]; for (let i = 0; i < 6; i++) { const a0 = Math.PI / 2 - 0.35 - i * (0.16 + open * 0.24), a = s > 0 ? a0 : Math.PI - a0; plume(cx + s * 46, 380, a, 340 - Math.abs(i - 3) * 22 + pose * 14, 46, i % 2 ? S : S2); } });
    // le socle et la robe à plis
    K.shape(c, r, [[176, 958], [196, 890], [564, 890], [584, 958]], S2, 6); K.shape(c, r, [[210, 892], [222, 858], [538, 858], [550, 892]], S, 5);
    P.forme(c, r, [[cx - 78, 366], [cx + 78, 366], [cx + 104, 560], [cx + 150, 862], [cx - 150, 862], [cx - 104, 560]], CL, S2, 6);
    [-96, -58, -20, 22, 62, 98].forEach((x, i) => K.line(c, r, [[cx + x * 0.45, 500 + (i % 2) * 30], [cx + x * 0.9, 690], [cx + x * 1.3, 856]], 4, 'rgba(40,36,44,0.55)', 2));
    K.shape(c, r, [[cx - 90, 520], [cx + 90, 520], [cx + 94, 552], [cx - 94, 552]], S, 4); K.line(c, r, [[cx + 30, 552], [cx + 44, 660]], 14, S2, 1); K.line(c, r, [[cx + 30, 552], [cx + 44, 660]], 3, INK, 1);
    // les bras
    const main = (x, y, a, k) => { c.save(); c.translate(x, y); c.rotate(a); c.scale(k, k); for (let i = 0; i < 4; i++) K.limb(c, r, [[(i - 1.5) * 13, 0], [(i - 1.5) * 19, -36], [(i - 1.5) * 21, -72 + Math.abs(i - 1.5) * 10]], 13, CL); K.limb(c, r, [[-20, 8], [-46, -16]], 14, CL); K.blob(c, r, 0, 0, 31, 28, CL, 4.5); c.restore(); };
    if (pose === 0) { K.limb(c, r, [[cx - 78, 410], [cx - 130, 520], [cx - 34, 590]], 46, S); K.blob(c, r, cx - 26, 592, 30, 24, CL, 4.5); K.limb(c, r, [[cx + 76, 410], [cx + 132, 500], [cx + 44, 348]], 44, S); K.blob(c, r, cx + 34, 330, 28, 26, CL, 4.5); }
    else if (pose === 1) { K.limb(c, r, [[cx - 78, 410], [cx - 140, 520], [cx - 116, 640]], 46, S); main(cx - 112, 662, Math.PI, 0.85); K.limb(c, r, [[cx + 74, 410], [cx + 120, 500], [cx + 58, 560]], 62, S); main(cx + 40, 590, -0.25, 1.45); }
    else [-1, 1].forEach(s => { K.limb(c, r, [[cx + s * 78, 400], [cx + s * 196, 470], [cx + s * 176, 610]], 66, S); main(cx + s * 168, 640, s * -0.22, 1.9); });
    // la tête : un visage lisse, des cheveux de pierre, une auréole ébréchée
    K.ring(c, r, cx, 150, 128, 34, 108, 24, '#b8b2a0', 4.5);
    K.shape(c, r, [[cx - 34, 330], [cx + 34, 330], [cx + 44, 392], [cx - 44, 392]], S, 5);
    P.forme(c, r, K.ellipsePts(cx, 256, 86, 104, 30), '#d5d1c2', '#9a978f', 6);
    for (let i = 0; i < 11; i++) { const a = Math.PI + i / 10 * Math.PI; K.blob(c, r, cx + Math.cos(a) * 84, 236 + Math.sin(a) * 92, 24, 21, i % 2 ? S : S2, 4); }
    if (pose === 0) { [-1, 1].forEach(s => { K.line(c, r, [[cx + s * 16, 256], [cx + s * 36, 264], [cx + s * 56, 254]], 5, INK, 0.6); }); K.line(c, r, [[cx - 14, 318], [cx + 14, 317]], 5, INK, 0.5); K.limb(c, r, [[cx + 24, 336], [cx + 6, 288]], 15, CL); }
    else if (pose === 1) { [-1, 1].forEach(s => { P.oeil(c, r, cx + s * 35, 254, 24, RED, 0.9, { blanc: '#1a161c', lw: 4 }); }); K.line(c, r, [[cx - 26, 312], [cx, 320], [cx + 26, 311]], 5, INK, 0.6); }
    else { [-1, 1].forEach(s => { K.blob(c, r, cx + s * 36, 246, 25, 28, '#0e0b12', 5); K.blob(c, r, cx + s * 36, 248, 8, 9, RED, 0); K.line(c, r, [[cx + s * 14, 212], [cx + s * 60, 204]], 6, INK, 0.6); }); K.blob(c, r, cx, 318, 34, 36, '#0e0b12', 5); for (let i = 0; i < 7; i++) { const x = cx - 24 + i * 8; K.shape(c, r, [[x - 4, 290 + Math.abs(i - 3) * 2], [x + 4, 290 + Math.abs(i - 3) * 2], [x, 304]], OS, 1.5); K.shape(c, r, [[x - 4, 346 - Math.abs(i - 3) * 2], [x + 4, 346 - Math.abs(i - 3) * 2], [x, 334]], OS, 1.5); } }
    // le temps : fissures, mousse, une larme de rouille
    [[330, 700], [440, 620], [348, 470]].forEach(p => { const q = [p.slice()]; for (let k = 0; k < 4; k++) q.push([q[k][0] + (r() - 0.5) * 34, q[k][1] + 16 + r() * 22]); K.line(c, r, q, 2.5, INK, 1); });
    for (let i = 0; i < 26; i++) K.blob(c, r, 210 + r() * 340, 846 + r() * 60, 5 + r() * 9, 3 + r() * 5, 'rgba(110,134,92,0.8)', 0);
    c.save(); c.globalAlpha = 0.55; K.line(c, r, [[cx - 36, 272], [cx - 39, 330], [cx - 34, 372]], 5, '#8a4a2c', 1); c.restore();
  }
  // sa main, posée sur une épaule (300 x 300), pour le compte rendu
  function mainPierre(c, r) { const CL = '#c9c6b8'; for (let i = 0; i < 4; i++) K.limb(c, r, [[96 + i * 36, 170], [88 + i * 42, 104], [84 + i * 44, 44 + Math.abs(i - 1.5) * 14]], 30, CL); K.limb(c, r, [[88, 200], [40, 150]], 32, CL); K.limb(c, r, [[150, 296], [150, 200]], 84, PIERRE); K.blob(c, r, 150, 192, 72, 62, CL, 6); K.line(c, r, [[126, 150], [150, 190], [140, 226]], 3, INK, 1); P.oeil(c, r, 152, 196, 26, RED, 1); }

  // ================================================================== LA GARDE DE NUIT
  // la loge : la télé au milieu, une porte de chaque côté, le plan de l'hôtel sur le bureau
  const GARDE = { tele: [510, 116, 1410, 672], portes: [[70, 190, 390, 850], [1530, 190, 1850, 850]], plan: [560, 772, 1360, 962] };
  function garde(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    Fo.murHotel(c, r, 7400, 720, 900, { base: '#3d5a52', stripe: '#334c46', frise: 92 });
    P.plancher(c, r, 894, 1080, 960, { c0: '#4c3322', c1: '#6d4a2c' });
    // les deux portes : leur cadre, et le noir du couloir derrière (la porte elle-même est une pièce qui descend)
    GARDE.portes.forEach((d, i) => { box(c, r, d[0] - 34, d[1] - 40, d[2] + 34, d[3] + 44, L.WOOD, 7); box(c, r, d[0] - 34, d[1] - 40, d[2] + 34, d[1] - 14, LAITON, 4);
      box(c, r, d[0], d[1], d[2], d[3] + 44, '#0b0911', 6);
      // le couloir qu'on devine
      c.save(); c.beginPath(); c.rect(d[0], d[1], d[2] - d[0], d[3] + 44 - d[1]); c.clip(); const mx = (d[0] + d[2]) / 2 + (i ? -30 : 30); K.shape(c, r, [[d[0], d[3] + 44], [mx - 34, 600], [mx + 34, 600], [d[2], d[3] + 44]], '#1c1620', 3); [[d[0], d[1]], [d[2], d[1]]].forEach(p => K.line(c, r, [p, [mx + (p[0] < mx ? -34 : 34), 420]], 3, '#2c2434', 2)); K.shape(c, r, [[mx - 34, 420], [mx + 34, 420], [mx + 34, 600], [mx - 34, 600]], '#050408', 2); c.restore();
      L.plaque(c, 7410 + i, (d[0] + d[2]) / 2, d[1] - 76, 260, 52, i ? 'PORTE DROITE' : 'PORTE GAUCHE', { size: 22, spacing: 2 }); });
    // la télé : un gros poste de bois, l'écran bombé reste noir (la caméra est une pièce)
    const T = GARDE.tele; P.portee(c, x => { x.fillRect(T[0] - 70, T[1] - 20, T[2] - T[0] + 140, T[3] - T[1] + 90); }, 12, 22, 16, 0.55);
    box(c, r, T[0] - 62, T[1] - 26, T[2] + 62, T[3] + 74, '#6b4229', 8); box(c, r, T[0] - 40, T[1] - 6, T[2] + 40, T[3] + 20, '#2a1d20', 6);
    for (let i = 0; i < 9; i++) { c.save(); c.globalAlpha = 0.25; K.line(c, r, [[T[0] - 54, T[1] + 10 + i * 66], [T[2] + 54, T[1] + 6 + i * 66]], 2, INK, 3); c.restore(); }
    box(c, r, T[0], T[1], T[2], T[3], '#0d1512', 6);
    [0, 1, 2, 3].forEach(i => { K.blob(c, r, T[2] - 40 - i * 58, T[3] + 47, 19, 19, i ? LAITON : RED, 4); K.line(c, r, [[T[2] - 40 - i * 58, T[3] + 47], [T[2] - 40 - i * 58 + 8, T[3] + 35]], 3, INK, 0.5); });
    for (let i = 0; i < 12; i++) K.line(c, r, [[T[0] + i * 16, T[3] + 34], [T[0] + i * 16, T[3] + 60]], 4, INK, 0.5);
    K.line(c, r, [[900, T[1] - 26], [820, 40]], 5, '#8b8790', 1); K.line(c, r, [[1010, T[1] - 26], [1100, 34]], 5, '#8b8790', 1); K.blob(c, r, 820, 40, 8, 8, LAITON, 3); K.blob(c, r, 1100, 34, 8, 8, LAITON, 3);
    // le bureau, le plan sous verre, le café froid, le trousseau
    box(c, r, 400, 748, 1520, 990, '#54352a', 7); box(c, r, 380, 736, 1540, 768, '#d8cba6', 6);
    const G = GARDE.plan; box(c, r, G[0], G[1] + 8, G[2], G[3], '#e8dfc4', 5); K.shape(c, r, [[G[0] + 12, G[1] + 20], [G[2] - 12, G[1] + 20], [G[2] - 12, G[3] - 12], [G[0] + 12, G[3] - 12]], null, 2);
    K.blob(c, r, 470, 818, 38, 12, '#2b1a16', 4); K.shape(c, r, [[432, 820], [508, 820], [498, 892], [442, 892]], OS, 5); K.blob(c, r, 470, 820, 38, 12, '#3a241c', 4); K.line(c, r, [[508, 834], [530, 846], [504, 872]], 6, INK, 1); L.txt(c, '145', 470, 860, 22, { font: L.TITLE, color: RED });
    L.key(c, r, 1450, 850, 1.0, LAITON, '6');
    // l'affiche des mascottes, un papier punaisé
    P.lumiere(c, { ombre: '#121a2a', force: 0.4, haut: 0.2, feux: [{ x: 960, y: 420, r: 900, k: 0.95, sy: 0.8, c: '150,220,190', a: 0.14 }, { x: 230, y: 90, r: 420, k: 0.8, c: '255,205,130', a: 0.2 }, { x: 1690, y: 90, r: 420, k: 0.8, c: '255,205,130', a: 0.2 }, { x: 960, y: 860, r: 620, sy: 0.4, k: 0.9, c: '255,210,150', a: 0.12 }] });
    P.matiere(c, { pigment: 0.4, grain: 0.5 }); L.vignette(c, 0.5, 960, 520, 780, 1360);
  }
  // les quatre caméras (900 x 556), gris-vert comme une vieille télé : le hall, l'escalier, la buanderie, le bazar
  const CAMS = ['LE HALL', "L'ESCALIER", 'LA BUANDERIE', 'LE BAZAR'];
  function camera(c, r, k) {
    const W = 900, H = 556, A = '#d6d3bd', B = '#8f9886', D = '#454f49', N = '#1b2222';
    c.save(); c.beginPath(); c.rect(0, 0, W, H); c.clip();
    c.fillStyle = B; c.fillRect(0, 0, W, H);
    if (k === 0) { // le hall : la réception, le casier à clés, la porte tambour
      for (let i = 0; i < 12; i++) if (i % 2) box(c, r, i * 80, -10, i * 80 + 80, 350, '#86907e', 0);
      K.shape(c, r, [[-10, 350], [910, 350], [910, 570], [-10, 570]], D, 5); for (let y = 0; y < 4; y++) for (let x = 0; x < 12; x++) if ((x + y) % 2) { const t = y / 4, t2 = (y + 1) / 4, X = (u, q) => 450 + (u / 12 - 0.5) * (1100 + 900 * q); K.shape(c, r, [[X(x, t), 350 + 206 * t * t], [X(x + 1, t), 350 + 206 * t * t], [X(x + 1, t2), 350 + 206 * t2 * t2], [X(x, t2), 350 + 206 * t2 * t2]], '#5d685f', 1.5); }
      box(c, r, 60, 230, 400, 400, N, 5); box(c, r, 40, 212, 420, 238, A, 5); for (let y = 0; y < 3; y++) for (let x = 0; x < 6; x++) { box(c, r, 90 + x * 48, 50 + y * 48, 130 + x * 48, 90 + y * 48, D, 3); if ((x * 3 + y) % 4) K.line(c, r, [[110 + x * 48, 62 + y * 48], [110 + x * 48, 80 + y * 48]], 4, A, 0.5); }
      K.blob(c, r, 380, 204, 20, 13, A, 4); K.blob(c, r, 700, 214, 128, 150, D, 6); box(c, r, 572, 214, 828, 370, D, 0); K.line(c, r, [[572, 214], [572, 366]], 6, INK, 1); K.line(c, r, [[828, 214], [828, 366]], 6, INK, 1); [600, 700, 800].forEach(x => K.line(c, r, [[x, x === 700 ? 66 : 130], [x, 366]], 5, INK, 1)); }
    else if (k === 1) { // l'escalier : une volée qui monte, sa rampe, une fenêtre à la lune
      box(c, r, 600, 50, 780, 250, N, 6); K.blob(c, r, 700, 130, 34, 34, A, 3); K.line(c, r, [[690, 50], [690, 250]], 5, INK, 1); K.line(c, r, [[600, 150], [780, 150]], 5, INK, 1);
      for (let i = 0; i < 9; i++) { const y = 520 - i * 50, x = 60 + i * 56; K.shape(c, r, [[x, y], [910, y], [910, y + 56], [x, y + 56]], i % 2 ? '#626d64' : '#717b70', 4); K.shape(c, r, [[x + 200 - i * 6, y], [x + 420 - i * 14, y], [x + 420 - i * 14, y + 52], [x + 200 - i * 6, y + 52]], '#3c4541', 2.5); }
      for (let i = 0; i < 9; i++) { const y = 520 - i * 50, x = 70 + i * 56; K.line(c, r, [[x, y], [x, y - 120]], 6, N, 1); } K.line(c, r, [[60, 402], [530, -16]], 16, N, 1); K.blob(c, r, 62, 392, 24, 24, A, 5); }
    else if (k === 2) { // la buanderie : quatre machines, des draps qui pendent
      for (let y = 0; y < 5; y++) for (let x = 0; x < 13; x++) box(c, r, x * 72 - 10, y * 72, x * 72 + 58, y * 72 + 68, (x + y) % 5 ? '#99a291' : '#8a9482', 1.5);
      box(c, r, -10, 400, 910, 570, D, 5);
      for (let i = 0; i < 4; i++) { const x = 40 + i * 214; box(c, r, x, 210, x + 190, 440, A, 6); box(c, r, x, 210, x + 190, 248, '#a9ad9a', 4); K.blob(c, r, x + 95, 344, 66, 66, D, 6); K.blob(c, r, x + 95, 344, 50, 50, N, 4); K.line(c, r, [[x + 66, 324], [x + 78, 312]], 6, A, 1); K.blob(c, r, x + 24, 229, 8, 8, i === 2 ? RED : N, 2.5); if (i === 1) { K.blob(c, r, x + 82, 350, 9, 9, A, 0); K.blob(c, r, x + 112, 350, 9, 9, A, 0); } }
      K.line(c, r, [[-10, 60], [910, 84]], 4, INK, 1); [[90, 150], [330, 180], [650, 140]].forEach(d => K.shape(c, r, [[d[0], 68 + d[0] * 0.02], [d[0] + d[1], 70 + d[0] * 0.02], [d[0] + d[1] - 8, 196], [d[0] + d[1] * 0.6, 186], [d[0] + d[1] * 0.3, 200], [d[0] + 6, 188]], '#c9c8b4', 4.5)); }
    else { // le bazar de Salem : des étagères, des bocaux, un chat en vitrine
      box(c, r, -10, 430, 910, 570, D, 5);
      for (let s = 0; s < 3; s++) { const y = 130 + s * 130; for (let i = 0; i < 9; i++) { const x = 60 + i * 96 + (s % 2) * 20, q = (i * 3 + s * 2 + (i > 5 ? 1 : 0)) % 5; if (q === 0) { K.shape(c, r, [[x, y], [x, y - 60], [x + 46, y - 60], [x + 46, y]], '#a9b3a4', 4); K.blob(c, r, x + 23, y - 26, 11, 11, A, 2.5); K.blob(c, r, x + 23, y - 26, 4, 4, N, 0); } else if (q === 1) K.shape(c, r, [[x, y], [x + 10, y - 80], [x + 30, y - 80], [x + 42, y]], N, 4); else if (q === 2) { for (let b = 0; b < 4; b++) box(c, r, x + b * 14, y - 60 - b * 5, x + b * 14 + 13, y, b % 2 ? D : A, 3); } else if (q === 3) K.blob(c, r, x + 24, y - 28, 26, 27, A, 4); else K.shape(c, r, [[x, y], [x + 24, y - 70], [x + 48, y]], '#6b756b', 4); } box(c, r, 30, y, 870, y + 18, N, 4); }
      box(c, r, 40, 400, 330, 520, N, 5); box(c, r, 26, 388, 344, 412, A, 5); }
    // l'image d'une vieille caméra : plus sombre aux bords
    const g = c.createRadialGradient(W / 2, H / 2, 160, W / 2, H / 2, 560); g.addColorStop(0, 'rgba(12,24,20,0.1)'); g.addColorStop(1, 'rgba(8,14,14,0.86)'); c.fillStyle = g; c.fillRect(0, 0, W, H);
    c.fillStyle = 'rgba(120,190,150,0.13)'; c.fillRect(0, 0, W, H); c.restore();
  }
  // les lignes et la neige de la télé (900 x 556, transparent), posées par-dessus la caméra
  function lignes(c, r) { for (let y = 0; y < 556; y += 5) { c.fillStyle = 'rgba(6,12,10,' + (0.2 + r() * 0.1) + ')'; c.fillRect(0, y, 900, 2); } for (let i = 0; i < 260; i++) { c.fillStyle = 'rgba(220,240,225,' + r() * 0.2 + ')'; c.fillRect(r() * 900, r() * 556, 1 + r() * 9, 1.5); } }
  // les mascottes de l'hôtel (420 x 560, les pieds en bas) : des costumes de petit déjeuner et de chambre, un peu trop souriants.
  // 0 Coco l'Œuf au plat ; 1 Madame Oreiller ; 2 Savonnette. Sous le masque, on ne sait pas qui.
  function dents(c, r, cx, cy, w, h, n) { P.forme(c, r, [[cx - w, cy - h * 0.5], [cx - w * 0.5, cy - h * 0.1], [cx, cy], [cx + w * 0.5, cy - h * 0.1], [cx + w, cy - h * 0.5], [cx + w * 0.72, cy + h * 0.5], [cx, cy + h], [cx - w * 0.72, cy + h * 0.5]], '#2a0f14', '#5b1a1f', 5); for (let i = 0; i < n; i++) { const t = (i + 0.5) / n * 2 - 1, x = cx + t * w * 0.88, y = cy - (1 - (1 - t * t)) * h * 0.42 + 2; K.shape(c, r, [[x - w / n * 0.8, y - 3], [x + w / n * 0.8, y - 3], [x + w / n * 0.66, y + h * 0.36], [x - w / n * 0.66, y + h * 0.36]], OS, 2.5); } }
  function yeux(c, r, cx, cy, d, s) { [-1, 1].forEach(k => { K.blob(c, r, cx + k * d, cy, 34 * s, 38 * s, OS, 5); K.blob(c, r, cx + k * d, cy + 2, 15 * s, 17 * s, INK, 0); K.blob(c, r, cx + k * d + 5 * s, cy - 5 * s, 4 * s, 4 * s, OS, 0); K.line(c, r, [[cx + k * (d + 30 * s), cy - 46 * s], [cx + k * (d - 14 * s), cy - 54 * s]], 6 * s, INK, 0.8); }); }
  function mascotte(c, r, k) {
    // les jambes et les bras de peluche, un gant blanc en l'air
    const corps = ['#fbf6e6', '#dfe3e6', '#e6a2a8'][k], corps2 = ['#d59a34', '#a9b4bf', '#b96a78'][k];
    [-1, 1].forEach(s => { K.limb(c, r, [[210 + s * 46, 430], [210 + s * 52, 520]], 34, corps2); K.blob(c, r, 210 + s * 62, 536, 46, 22, k === 1 ? BLUE : RED, 5); });
    K.limb(c, r, [[110, 330], [48, 380], [58, 450]], 30, corps2); K.blob(c, r, 60, 462, 27, 26, OS, 5);
    K.limb(c, r, [[310, 320], [374, 270], [366, 190]], 30, corps2); K.blob(c, r, 366, 170, 29, 28, OS, 5); for (let i = 0; i < 3; i++) K.limb(c, r, [[352 + i * 14, 156], [346 + i * 19, 126]], 13, OS);
    if (k === 0) { // l'œuf au plat : un blanc qui a coulé, un jaune bien rond qui sourit, une pincée de poivre
      const pts = []; for (let i = 0; i < 40; i++) { const a = i / 40 * TAU, k2 = 1 + 0.07 * Math.sin(a * 5 + 0.6) + 0.05 * Math.sin(a * 3 + 2); pts.push([210 + Math.cos(a) * 176 * k2, 272 + Math.sin(a) * 196 * k2]); }
      P.forme(c, r, pts, '#fbf6e6', '#d9cfb4', 7); K.shape(c, r, pts.map(p => [210 + (p[0] - 210) * 0.9, 272 + (p[1] - 272) * 0.9]), null, 2);
      P.forme(c, r, K.ellipsePts(210, 262, 128, 132, 34), '#ffc93f', '#e58d1f', 6); K.line(c, r, [[126, 212], [148, 172], [180, 150]], 9, 'rgba(255,255,255,0.75)', 1);
      for (let i = 0; i < 22; i++) K.blob(c, r, 70 + r() * 280, 100 + r() * 330, 2.2, 2, INK, 0);
      yeux(c, r, 210, 226, 50, 0.95); dents(c, r, 210, 312, 84, 58, 9); K.shape(c, r, [[210, 432], [160, 408], [162, 460], [210, 440], [258, 460], [260, 408]], RED, 5); K.blob(c, r, 210, 436, 13, 13, YELLOW, 3.5); }
    else if (k === 1) { // l'oreiller : quatre coins qui rebiquent, une rayure, un bonnet de nuit
      P.forme(c, r, [[44, 96], [120, 116], [210, 106], [300, 116], [376, 96], [356, 190], [364, 290], [354, 380], [378, 470], [300, 448], [210, 456], [120, 448], [42, 470], [64, 380], [56, 290], [64, 190]], '#f4f1e4', '#b9c1c6', 7);
      [110, 160, 260, 310].forEach(x => { c.save(); c.globalAlpha = 0.6; K.line(c, r, [[x, 126], [x + 4, 280], [x, 440]], 7, '#7f9bb5', 2); c.restore(); });
      [[44, 96], [376, 96], [378, 470], [42, 470]].forEach(p => K.blob(c, r, p[0], p[1], 14, 14, LAITON, 4));
      K.shape(c, r, [[104, 112], [120, 46], [210, 14], [318, 44], [392, 128], [366, 142], [312, 100], [316, 116], [210, 100]], BLUE, 6); K.blob(c, r, 382, 144, 20, 20, OS, 5);
      yeux(c, r, 210, 216, 58, 1.05); [-1, 1].forEach(s => K.blob(c, r, 210 + s * 112, 290, 24, 16, 'rgba(226,120,110,0.75)', 0)); dents(c, r, 210, 318, 78, 74, 7); }
    else { // la savonnette : un pain de savon rose dans une serviette, qui mousse
      const pts = K.ellipsePts(210, 268, 158, 186, 34).map(p => [210 + Math.sign(p[0] - 210) * Math.pow(Math.abs(p[0] - 210) / 158, 0.7) * 158, 268 + Math.sign(p[1] - 268) * Math.pow(Math.abs(p[1] - 268) / 186, 0.7) * 186]);
      P.forme(c, r, pts, '#f3bcbd', '#c77885', 7); K.shape(c, r, pts.map(p => [210 + (p[0] - 210) * 0.86, 268 + (p[1] - 268) * 0.88]), null, 3); L.txt(c, 'CAROLE', 210, 140, 34, { font: L.TITLE, color: '#a14e5e', spacing: 4 });
      [[90, 96, 34], [134, 66, 28], [180, 84, 24], [292, 78, 34], [336, 112, 24], [246, 58, 20]].forEach(b => { K.blob(c, r, b[0], b[1], b[2], b[2], '#eaf3f1', 4.5); K.line(c, r, [[b[0] - b[2] * 0.4, b[1] - b[2] * 0.3], [b[0] - b[2] * 0.1, b[1] - b[2] * 0.55]], 4, '#fff', 0.5); });
      yeux(c, r, 210, 226, 52, 1); dents(c, r, 210, 316, 86, 54, 10);
      K.shape(c, r, [[56, 392], [364, 392], [378, 462], [210, 482], [42, 462]], OS, 6); K.line(c, r, [[52, 440], [368, 440]], 7, BLUE, 1.5); }
    // les coutures du costume, une fermeture éclair un peu ouverte
    K.line(c, r, [[210, 412], [213, 470]], 4, 'rgba(30,20,28,0.7)', 1); P.matiere(c, { atop: true, pigment: 0.35, grain: 0.35 });
  }
  // la porte de fer qui descend (320 x 700)
  function porte(c, r) { P.forme(c, r, [[0, 0], [320, 0], [320, 698], [0, 698]], '#8b8a82', '#55555a', 8); [0, 1, 2, 3].forEach(i => { box(c, r, 24, 24 + i * 168, 296, 168 + i * 168, i % 2 ? '#74746f' : '#7f7e78', 4); }); [18, 302].forEach(x => { for (let i = 0; i < 9; i++) K.blob(c, r, x, 30 + i * 80, 6, 6, '#3f3f45', 2); }); P.oeil(c, r, 160, 108, 46, RED, 1, { lw: 5 }); box(c, r, 0, 640, 320, 698, LAITON, 5); for (let i = 0; i < 9; i++) K.shape(c, r, [[i * 40 - 20, 696], [i * 40, 642], [i * 40 + 20, 642], [i * 40, 696]], INK, 0); P.matiere(c, { atop: true, pigment: 0.4, grain: 0.4 }); }
  // le gros bouton d'une porte (160 x 110) : vert ouverte, rouge fermée
  function bouton(c, r, on) { box(c, r, 6, 34, 154, 106, '#c9bd98', 5); K.blob(c, r, 80, 52, 54, 30, '#2a1d20', 4); K.blob(c, r, 80, on ? 46 : 38, 48, 26, on ? RED : GREEN, 5); K.line(c, r, [[54, on ? 38 : 30], [80, on ? 32 : 24]], 5, 'rgba(255,255,255,0.6)', 1); }

  // ================================================================== le bandeau de la table (les quatre joueurs en bas) et la bulle qu'ils crient
  function bulle(c, r, w) { K.shape(c, r, [[8, 8], [w - 8, 8], [w - 8, 78], [92, 78], [66, 104], [62, 78], [8, 78]], CREAM, 5); }
  // un œil de joueur, pour la Statue : ce qu'il reste avant de cligner (360 x 200)
  function oeilJauge(c, r) { P.oeil(c, r, 180, 100, 150, BLUE, 1, { lw: 8 }); [[-1, -0.3], [-1, 0.35], [1, -0.25], [1, 0.4]].forEach(v => K.line(c, r, [[180 + v[0] * 128, 100 + v[1] * 26], [180 + v[0] * 100, 100 + v[1] * 40], [180 + v[0] * 74, 100 + v[1] * 34]], 3.5, RED, 2)); }

  window.minijeux = { spot, BOUGIES, COULOIRS, GARDE, CAMS, ouija, planche, goutte, bougie, flamme, statue, ange, mainPierre, garde, camera, lignes, mascotte, porte, bouton, bulle, oeilJauge };
})();
