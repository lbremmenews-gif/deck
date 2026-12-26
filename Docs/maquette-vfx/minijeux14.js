// Les événements en mini-jeux, lot 14 (demande de Loïc du 25 décembre 2026 : un événement sur deux se joue) : Le Trésor du Borgne, clin d'œil aux Goonies. Suite de minijeux13.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames14.cs. Règles : Rules/Flow/LiveGame14.cs.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, COBALT = '#2f55a4', OCRE = '#e3a83c', SAUGE = '#86a97c', TAU = Math.PI * 2, PI = Math.PI;
  const lerp = (a, b, t) => a + (b - a) * t, pol = (cx, cy, q, a) => [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };
  const rond = (cx, cy, rx, ry, n) => K.ellipsePts(cx, cy, rx, ry || rx, n || 36), ferme = p => p.concat([p[0], p[1]]);
  const alpha = (c, a, fn) => { c.save(); c.globalAlpha = a; fn(); c.restore(); };
  const lisse = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n; i++) { const a = p[(i + n - 1) % n], b = p[i], d = p[(i + 1) % n], e = p[(i + 2) % n]; for (let k = 0; k < (m || 5); k++) { const t = k / (m || 5), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } return o; };
  const fil = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.min(n - 1, i + 2)]; for (let k = 0; k < (m || 6); k++) { const t = k / (m || 6), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } o.push(p[n - 1]); return o; };
  const degrade = (c, x0, y0, x1, y1, ...s) => { const g = c.createLinearGradient(x0, y0, x1, y1); s.forEach((q, i) => g.addColorStop(i / (s.length - 1), q)); return g; };
  const arrondi = (x0, y0, x1, y1, q, n) => [].concat(arc(x1 - q, y0 + q, q, q, -PI / 2, 0, n || 8), arc(x1 - q, y1 - q, q, q, 0, PI / 2, n || 8), arc(x0 + q, y1 - q, q, q, PI / 2, PI, n || 8), arc(x0 + q, y0 + q, q, q, PI, PI * 1.5, n || 8));
  const chemin = (c, pts) => { c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); };
  const dedans = (c, pts, fn) => { c.save(); chemin(c, pts); c.clip(); fn(); c.restore(); };
  const carre = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]];
  const grain = c => P.matiere(c, { atop: true, pigment: 0.34, grain: 0.5 });
  // plusieurs formes qui n'en font qu'une : un seul contour autour de toutes
  const fondre = (c, parts, fill, lw) => { c.save(); c.lineJoin = c.lineCap = 'round'; c.strokeStyle = INK; c.lineWidth = lw * 2; parts.forEach(p => { chemin(c, p); c.stroke(); }); c.fillStyle = fill; parts.forEach(p => { chemin(c, p); c.fill(); }); c.restore(); };

  // la carte déroulée en haut du pupitre : une place par dessin recollé (la première, l'écart), du bateau à la croix ; une demi-carte : le papier, et la marge de son image ;
  // la porte ronde ; le bord de la corniche. CombatScreen.LiveGames14.cs lit les mêmes nombres
  const PLACE0 = 704, PLACE = 64, PLACEY = 124, onde = i => (i % 2 ? 11 : -11), MX = 660, LARGE = 212, HAUTE = 318, MARGE = 12, PX = 1610, PY = 408, PR = 190, BORD = 622, OS = '#f1e4c4', OS2 = '#cdb68e', NUIT = '#1a1838', PARCH = '#ecd29a', PARCH2 = '#d3ad6b';

  // ================================================================== LA GROTTE : un orgue en os, une porte ronde, et le Séraphin Borgne

  // un os de dessin animé, d'un bout à l'autre
  function os(c, r, x0, y0, x1, y1, w, lw, col) {
    const a = Math.atan2(y1 - y0, x1 - x0), nx = -Math.sin(a), ny = Math.cos(a), ux = Math.cos(a), uy = Math.sin(a), q = w * 0.62, parts = [[[x0 + nx * w * 0.5, y0 + ny * w * 0.5], [x1 + nx * w * 0.42, y1 + ny * w * 0.42], [x1 - nx * w * 0.42, y1 - ny * w * 0.42], [x0 - nx * w * 0.5, y0 - ny * w * 0.5]]];
    [[x0, y0, -1], [x1, y1, 1]].forEach(e => [-1, 1].forEach(s => parts.push(rond(e[0] + nx * w * 0.5 * s + ux * e[2] * w * 0.12, e[1] + ny * w * 0.5 * s + uy * e[2] * w * 0.12, q * (0.94 + r() * 0.12), q, 20))));
    fondre(c, parts, col || degrade(c, x0 + nx * w, y0 + ny * w, x0 - nx * w, y0 - ny * w, OS2, OS, OS), lw || 4);
  }

  // un tuyau de l'orgue : un grand os, sa bouche en bas, une fêlure
  function tuyau(c, r, x, y0, y1, w) {
    os(c, r, x, y0, x, y1, w, 5, degrade(c, x - w, 0, x + w, 0, '#a98f6c', OS, '#f8efd6', '#c2a87c')); const y = y1 - w * 1.9;
    K.shape(c, r, [[x - w * 0.3, y], [x + w * 0.3, y], [x + w * 0.2, y + w * 0.62], [x - w * 0.2, y + w * 0.62]], '#2a1c2c', 4); K.line(c, r, arc(x, y - 4, w * 0.36, w * 0.3, PI * 1.08, PI * 1.92, 8), 3, '#8a7050', 0.4);
    const f = lerp(y0, y1, 0.2 + r() * 0.35), s = r() < 0.5 ? -1 : 1; K.line(c, r, [[x + s * w * 0.48, f], [x + s * w * 0.12, f + 12], [x + s * w * 0.22, f + 26], [x - s * w * 0.06, f + 44]], 3, '#6d5540', 0.5);
  }

  function rocher(c, r, pts, c0, c1, lw) { P.forme(c, r, pts, c0, c1, lw === undefined ? 6 : lw); }

  // la paroi : de grands pans de roche, des stalactites, un trou d'où tombe le jour
  function paroi(c, r) {
    c.fillStyle = degrade(c, 0, 0, 0, 1080, '#94697c', '#d39a88', '#9d7090', '#3f3b74', '#262a5a'); c.fillRect(0, 0, 1920, 1080);
    // les pans : des facettes un peu plus claires ou plus sombres
    const T = ['#e6b094', '#bd8480', '#a87482', '#f0be9c', '#cb948a']; for (let i = 0; i < 46; i++) { const x = r() * 1960 - 20, y = 40 + r() * 580, w = 90 + r() * 170, h = 60 + r() * 130, k = T[i % 5]; alpha(c, 0.42, () => K.shape(c, r, [[x - w * 0.5, y - h * 0.2], [x - w * 0.1, y - h * 0.5], [x + w * 0.45, y - h * 0.3], [x + w * 0.5, y + h * 0.25], [x + w * 0.05, y + h * 0.5], [x - w * 0.42, y + h * 0.32]], k, 0)); }
    alpha(c, 0.6, () => { for (let i = 0; i < 40; i++) { const x = r() * 1920, y = 70 + r() * 520, l = 40 + r() * 80, d = r() < 0.5 ? -1 : 1; K.line(c, r, [[x, y], [x + d * l * 0.5, y + l * 0.35], [x + d * l * 0.4, y + l * 0.8], [x + d * l, y + l]], 3, '#4d3448', 1); } });
    // des coquillages et un squelette de poisson pris dans la roche
    [[1330, 128, 0.8], [1888, 250, 1], [556, 118, 0.7]].forEach(q => at(c, q[0], q[1], q[2], () => { K.shape(c, r, [[-22, 10], [-26, -6], [-14, -20], [0, -25], [14, -20], [26, -6], [22, 10], [0, 18]], '#d9b48a', 4); [-13, -5, 5, 13].forEach(x => K.line(c, r, [[x * 0.4, 14], [x * 1.3, -16]], 2.6, '#7d5a4a', 0.4)); }, r() * 1.4 - 0.7));
    // les stalactites, en deux plans : au fond, des ombres ; devant, de la pierre qui goutte
    for (let i = 0; i < 22; i++) { const x = (i + 0.2 + r() * 0.6) * 1920 / 22, w = 24 + r() * 34, h = 60 + r() * 110; alpha(c, 0.55, () => K.shape(c, r, lisse([[x - w, -30], [x + w, -30], [x + w * 0.4, 70 + h * 0.4], [x + w * 0.12, 70 + h * 0.8], [x, 74 + h], [x - w * 0.16, 70 + h * 0.74], [x - w * 0.45, 70 + h * 0.36]], 3), '#6d4a66', 0)); }
    [[30, 34, 150], [98, 26, 90], [452, 22, 60], [1372, 30, 40], [1446, 24, 84], [1534, 34, 50], [1716, 30, 74], [1790, 24, 40], [1862, 38, 150]].forEach(q => { const x = q[0], w = q[1], h = q[2]; P.forme(c, r, lisse([[x - w * 1.9, -40], [x + w * 1.9, -40], [x + w * 1.05, 66 + h * 0.06], [x + w * 0.46, 80 + h * 0.5], [x + w * 0.24, 80 + h * 0.86], [x, 86 + h], [x - w * 0.26, 80 + h * 0.84], [x - w * 0.52, 80 + h * 0.46], [x - w * 1.1, 62 + h * 0.08]], 4), '#c9948c', '#8a6080', 6); alpha(c, 0.5, () => { K.line(c, r, [[x - w * 0.3, 70], [x - w * 0.14, 80 + h * 0.6]], 3.4, '#e0ab96', 0.6); K.line(c, r, [[x + w * 0.36, 70], [x + w * 0.16, 80 + h * 0.5]], 3, '#5d3f5a', 0.6); }); });
  }

  // la corniche où tout est posé, et le gouffre : l'eau noire en bas
  function gouffre(c, r) {
    c.fillStyle = degrade(c, 0, BORD, 0, 1080, '#5f579c', '#404a96', '#2d3674'); c.fillRect(0, BORD, 1920, 480);
    // les rochers sous la corniche, de plus en plus noirs
    [[0.95, '#61508a', '#434892', 10, 170], [0.95, '#8d6686', '#5a4f8c', 13, 96]].forEach(q => { for (let i = 0; i < q[3]; i++) { const x = (i + r()) * 1920 / q[3], w = 80 + r() * 90, h = q[4] * (0.5 + r() * 0.8); alpha(c, q[0], () => K.shape(c, r, [[x - w, BORD], [x + w, BORD], [x + w * 0.7, BORD + h * 0.5], [x + w * 0.2, BORD + h], [x - w * 0.4, BORD + h * 0.8], [x - w * 0.8, BORD + h * 0.4]], degrade(c, 0, BORD, 0, BORD + h, q[1], q[2]), 0)); } });
    const bord = [[-20, 640]]; for (let i = 0; i <= 26; i++) bord.push([i * 1960 / 26 - 20, BORD + 8 + (r() - 0.5) * 20 + (i % 3 ? 0 : 12)]); bord.push([1940, 560], [-20, 560]);
    P.forme(c, r, bord, '#b98a72', '#7d5966', 7); alpha(c, 0.55, () => { for (let i = 0; i < 60; i++) { const x = r() * 1920, y = 584 + r() * 36; K.line(c, r, [[x, y], [x + 18 + r() * 40, y + (r() - 0.5) * 5]], 3, i % 2 ? '#d9aa86' : '#5f4458', 0.5); } });
  }

  // l'orgue : deux tours de tuyaux, un pupitre bordé de vertèbres, et une mâchoire pour clavier
  function orgue(c, r) {
    [[470, 196, 38], [516, 150, 42], [566, 118, 46], [616, 232, 38]].forEach(q => tuyau(c, r, q[0], q[1], 560, q[2])); [[1304, 232, 38], [1352, 118, 46], [1398, 176, 38]].forEach(q => tuyau(c, r, q[0], q[1], 560, q[2]));
    // le buffet : des côtes qui serrent les tuyaux
    [[430, 640, 1], [1280, 1432, -1]].forEach(b => { P.forme(c, r, [[b[0], 520], [b[1], 512], [b[1], 612], [b[0], 612]], '#7c4a38', '#4b2c30', 7); [532, 566, 598].forEach((y, i) => { const n = 7; for (let k = 0; k < n; k++) { const x = lerp(b[0] + 14, b[1] - 14, k / (n - 1)); alpha(c, 0.9, () => K.blob(c, r, x, y, 5, 4, i === 1 ? OCRE : '#a5683f', 2.4)); } }); [b[0] + 4, b[1] - 4].forEach(x => K.line(c, r, [[x, 516], [x, 612]], 6, OS2, 0.6)); });
    // le pupitre : un fond de nuit, où se posent les deux moitiés du dessin
    const x0 = MX - 26, y0 = 40, x1 = MX + 626, y1 = 560; P.forme(c, r, carre(x0, y0, x1 - x0, y1 - y0), '#6b4034', '#452a30', 8);
    dedans(c, carre(MX - 6, 78, 612, 462), () => { c.fillStyle = degrade(c, MX, 78, MX + 600, 540, '#3a2638', '#2c2036', '#38263a'); c.fillRect(MX - 10, 70, 640, 480); P.halo(c, 960, 365, 330, '255,206,130', 0.2); for (let i = 0; i < 16; i++) { const y = 90 + i * 29; alpha(c, 0.3, () => K.line(c, r, [[MX - 6, y], [960, y + (r() - 0.5) * 6], [MX + 606, y]], 3, '#1f1628', 0.8)); } });
    K.shape(c, r, carre(MX - 6, 78, 612, 462), null, 6);
    // la bordure de vertèbres, sur les côtés ; deux mains d'os tiennent le bas
    for (let j = 0; j < 13; j++) [x0 + 9, x1 - 9].forEach((x, s) => { const y = 76 + j * 38; fondre(c, [rond(x, y, 11, 13, 16), [[x - 17, y - 5], [x + 17, y - 5], [x + 17, y + 5], [x - 17, y + 5]]], j % 2 ? OS : '#e4d2a8', 3.4); });
  }

  // la carte, déroulée en travers de l'orgue : le bateau, neuf places vides sur le chemin, et la croix
  function deroule(c, r) {
    const a = 604, b = 1316, h = 68, m = 184; P.ombre(c, 960, m + 6, 350, 16, 0.55); const p = [[a, h + 8]]; for (let i = 1; i < 24; i++) p.push([lerp(a, b, i / 24), h + (r() - 0.5) * 6]); p.push([b, h + 6], [b - 5, h + 40], [b + 4, h + 78], [b, m - 6]); for (let i = 23; i > 0; i--) p.push([lerp(a, b, i / 24), m + (r() - 0.5) * 6]); p.push([a, m - 8], [a + 6, m - 44], [a - 4, h + 44]);
    P.forme(c, r, p, '#f6e0ae', '#dcb274', 6.5); dedans(c, p, () => {
      alpha(c, 0.45, () => { for (let i = 0; i < 20; i++) { const x = a + 30 + r() * 650, y = h + 16 + r() * 88; K.line(c, r, fil([[x, y], [x + 8, y - 6], [x + 16, y], [x + 24, y - 6], [x + 32, y]], 4), 3, '#7fa3b0', 0.4); } });
      alpha(c, 0.4, () => { c.fillStyle = degrade(c, a, 0, b, 0, 'rgba(140,86,44,0.7)', 'rgba(160,100,50,0)', 'rgba(160,100,50,0)', 'rgba(140,86,44,0.7)'); c.fillRect(a - 10, h - 10, b - a + 20, m - h + 20); });
      const route = [[640, PLACEY + 6]]; for (let i = 0; i < 9; i++) route.push([PLACE0 + PLACE * i, PLACEY + onde(i)]); route.push([1280, PLACEY]);
      for (let i = 0; i + 1 < route.length; i++) { const q = route[i], n = route[i + 1]; [0.42, 0.5, 0.58].forEach(u => K.blob(c, r, lerp(q[0], n[0], u), lerp(q[1], n[1], u), 3.6, 3.2, '#b8392a', 0)); }
      for (let i = 0; i < 9; i++) { const x = PLACE0 + PLACE * i, y = PLACEY + onde(i); alpha(c, 0.3, () => K.blob(c, r, x, y, 25, 25, '#a8784a', 0)); alpha(c, 0.55, () => { for (let k = 0; k < 9; k++) K.line(c, r, arc(x, y, 25, 25, k * TAU / 9, (k + 0.6) * TAU / 9, 4), 2.6, '#8f6236', 0.3); }); }
    }); K.shape(c, r, p, null, 6.5); [[a + 16, h + 16], [b - 16, h + 16]].forEach(q => K.blob(c, r, q[0], q[1], 7, 7, '#e9b43e', 4));
    at(c, 640 - 27, PLACEY - 24, 0.45, () => bateau(c, r)); at(c, 1280 - 28, PLACEY - 30, 0.44, () => croix(c, r));
  }

  // le bas de la mâchoire : la gencive et l'os ; les dents sont à part, elles s'enfoncent
  function machoire(c, r) {
    P.ombre(c, 960, 628, 360, 18, 0.5); P.forme(c, r, lisse([[624, 566], [640, 556], [960, 566], [1280, 556], [1296, 566], [1304, 604], [1268, 632], [1100, 640], [960, 644], [820, 640], [652, 632], [616, 604]], 5), OS, '#b89a70', 7);
    P.forme(c, r, lisse([[650, 566], [960, 576], [1270, 566], [1272, 590], [1120, 600], [960, 603], [800, 600], [648, 590]], 5), '#d8705c', '#a8423f', 5); alpha(c, 0.6, () => { for (let i = 0; i < 12; i++) { const x = 690 + i * 48; K.line(c, r, [[x, 618], [x + 10, 624]], 3, '#8f7450', 0.4); } });
  }
  // une dent du clavier
  const dent = (c, r, k) => { const w = 42; P.forme(c, r, lisse([[5, 12], [12, 4], [w * 0.5, 7], [w - 12, 4], [w - 5, 12], [w - 6, 40], [w - 13, 62], [w * 0.5, 54], [13, 62], [6, 40]], 4), k ? '#f6edd2' : '#fffaf0', k ? '#d8c08e' : '#e6d6b0', 4.5); if (k === 2) P.forme(c, r, lisse([[8, 14], [w - 8, 14], [w - 9, 34], [9, 34]], 3), '#f0c14e', '#c48a26', 0); K.line(c, r, [[13, 15], [13, 32]], 3, '#ffffff', 0.3); };

  // une plume abîmée
  function plume(c, r, x, y, a, l, w, col, ombre) {
    at(c, x, y, 1, () => { const p = [[0, 0], [w * 0.5, l * 0.16], [w * 0.56, l * 0.5], [w * 0.38, l * 0.82], [0, l], [-w * 0.3, l * 0.84], [-w * 0.46, l * 0.55], [-w * 0.34, l * 0.18]]; const q = lisse(p, 4), n = Math.floor(r() * 5) + 8; q.splice(n, 0, [q[n][0] * 0.45, q[n][1] + 2]); P.forme(c, r, q, col, ombre, 4); K.line(c, r, [[0, 4], [1, l * 0.86]], 2.6, '#8d7a68', 0.4); }, a);
  }
  // une aile d'os : l'os du bras, et ce qui reste de ses plumes
  function aile(c, r, x, y, a, l, s) {
    at(c, x, y, 1, () => { c.scale(s, 1); for (let i = 5; i >= 0; i--) { if (i === 2) continue; const t = 0.24 + i * 0.15; plume(c, r, l * t, 4, -0.34 - 0.1 * i + r() * 0.1, 62 + 16 * i + r() * 14, 30, i % 2 ? '#e9dfc9' : '#d6cab8', '#a99cac'); } os(c, r, 0, 0, l * 0.56, -6, 13, 4); os(c, r, l * 0.6, -6, l, 12, 9, 3.6); }, a);
  }

  // un bandeau de borgne : la pièce de cuir et ses deux lanières
  function bandeau(c, r, x, y, w, a, l0, l1) { at(c, x, y, 1, () => { [[-1, l0], [1, l1]].forEach(q => K.line(c, r, [[q[0] * w * 0.4, -w * 0.18], [q[0] * q[1], -w * 0.18 - q[1] * 0.06]], 6, INK, 0.5)); P.forme(c, r, lisse([[-w * 0.5, -w * 0.28], [0, -w * 0.4], [w * 0.5, -w * 0.28], [w * 0.4, w * 0.24], [0, w * 0.46], [-w * 0.4, w * 0.24]], 4), '#4a3b52', '#2a2036', 4); K.line(c, r, [[-w * 0.26, -w * 0.14], [w * 0.1, -w * 0.2]], 3, '#8b7a96', 0.4); }, a); }

  // le tas d'or : des pièces, une coupe, un collier
  function tas(c, r, x0, x1, y, h) {
    const cx = (x0 + x1) / 2, p = [[x0, y]]; for (let i = 0; i <= 14; i++) { const u = i / 14; p.push([lerp(x0, x1, u), y - h * Math.pow(Math.sin(u * PI), 0.8) * (0.86 + 0.14 * r())]); } p.push([x1, y]); P.forme(c, r, p, '#f2bd45', '#b87a24', 6);
    dedans(c, p, () => { for (let i = 0; i < (x1 - x0) * h / 380; i++) { const x = lerp(x0, x1, r()), yy = y - r() * h * 1.02; K.blob(c, r, x, yy, 12, 7, ['#ffd978', '#e8a93a', '#f7c65a', '#cf8f2c'][i % 4], 2.8); } });
    K.shape(c, r, p, null, 6); [[0.2, 0.62], [0.36, 0.95], [0.66, 0.95], [0.83, 0.6]].forEach(q => { const x = lerp(x0, x1, q[0]), yy = y - h * q[1]; K.blob(c, r, x, yy, 15, 15, '#ffd978', 4); P.oeil(c, r, x, yy, 7, COBALT, 0.6, { lw: 2.4 }); });
  }

  // le Séraphin Borgne : un capitaine à six ailes ; des yeux partout, un bandeau sur chacun, sauf un
  function seraphin(c, r) {
    P.ombre(c, 262, 628, 250, 26, 0.55);
    [[196, 372, PI + 0.52, 176, -1], [344, 372, -0.52, 176, 1], [192, 396, PI + 0.02, 168, -1], [348, 396, -0.02, 168, 1], [200, 430, PI - 0.5, 150, -1], [340, 430, 0.5, 150, 1]].forEach(q => { c.save(); c.translate(q[0], q[1]); if (q[4] < 0) c.scale(-1, 1); aile(c, r, 0, 0, q[4] < 0 ? PI - q[2] : q[2], q[3], 1); c.restore(); });
    tas(c, r, 40, 498, 626, 92);
    // la cage, puis le manteau ouvert
    P.forme(c, r, lisse([[206, 352], [334, 352], [350, 470], [338, 590], [202, 590], [190, 470]], 4), '#3a2436', '#241a30', 5); os(c, r, 270, 350, 270, 560, 12, 3.6); for (let i = 0; i < 5; i++) [-1, 1].forEach(s => { const y = 384 + i * 32, w = 52 - Math.abs(i - 1.5) * 5; const q = fil([[270 + s * 6, y], [270 + s * w * 0.8, y - 8], [270 + s * w, y + 12], [270 + s * w * 0.6, y + 24]], 5); K.line(c, r, q, 13, INK, 0.3); K.line(c, r, q, 7, OS, 0.3); });
    [-1, 1].forEach(s => { const x = v => 270 + s * v; P.forme(c, r, lisse([[x(26), 344], [x(74), 336], [x(104), 362], [x(118), 440], [x(126), 560], [x(134), 626], [x(58), 630], [x(56), 540], [x(62), 450], [x(40), 390]], 4), '#cf4a35', '#8f2b2e', 7); K.line(c, r, fil([[x(44), 372], [x(66), 450], [x(60), 540], [x(62), 618]], 5), 8, OCRE, 0.5); [430, 470, 510, 550].forEach(y => K.blob(c, r, x(80), y, 7, 7, '#f7c65a', 3)); P.forme(c, r, lisse([[x(70), 330], [x(112), 344], [x(120), 366], [x(66), 356]], 4), '#f2bd45', '#b87a24', 5); for (let i = 0; i < 5; i++) K.line(c, r, [[x(76 + i * 10), 360], [x(78 + i * 10), 376]], 4, '#e8a93a', 0.4); });
    // le bras gauche tient la barbe du tas ; le bras droit est resté sur le clavier
    os(c, r, 376, 380, 436, 494, 15, 4); os(c, r, 446, 506, 588, 560, 13, 4); P.forme(c, r, lisse([[352, 350], [396, 362], [424, 440], [400, 470], [362, 430]], 4), '#cf4a35', '#8f2b2e', 6); P.forme(c, r, lisse([[392, 440], [432, 430], [440, 474], [402, 484]], 4), '#f6ead0', '#d8c39a', 5);
    [[-0.5, 40], [-0.16, 48], [0.16, 50], [0.5, 42]].forEach(q => { const e = pol(600, 562, q[1], q[0]); K.line(c, r, [[600, 562], e], 13, INK, 0.3); K.line(c, r, [[600, 562], e], 7, OS, 0.3); }); K.blob(c, r, 600, 562, 13, 12, OS, 4);
    os(c, r, 164, 380, 116, 488, 15, 4); os(c, r, 112, 500, 176, 566, 13, 4); P.forme(c, r, lisse([[188, 350], [144, 362], [116, 440], [142, 470], [180, 430]], 4), '#cf4a35', '#8f2b2e', 6); P.forme(c, r, lisse([[150, 442], [108, 430], [98, 472], [138, 484]], 4), '#f6ead0', '#d8c39a', 5);
    K.shape(c, r, [[168, 560], [212, 560], [204, 602], [176, 602]], '#f2bd45', 5); K.line(c, r, [[190, 602], [190, 620]], 8, '#b87a24', 0.3); K.line(c, r, [[172, 622], [208, 622]], 7, INK, 0.3);
    tete(c, r);
  }
  // sa tête : un crâne trop large, plein d'yeux ; un seul n'a pas de bandeau (l'iris est à part : il suit la case éclairée)
  const OEIL = [312, 238];
  function tete(c, r) {
    const crane = lisse([[176, 236], [186, 180], [226, 150], [272, 144], [318, 150], [356, 182], [364, 238], [346, 284], [328, 302], [324, 330], [298, 340], [270, 342], [242, 340], [216, 330], [212, 302], [194, 284]], 5); P.forme(c, r, crane, '#f8efd8', '#cbb48c', 7);
    K.shape(c, r, [[262, 268], [278, 268], [286, 290], [270, 284], [254, 290]], '#2a1c2c', 3); K.line(c, r, [[222, 312], [318, 312]], 4, INK, 0.6); for (let i = 0; i < 8; i++) K.line(c, r, [[228 + i * 12, 302], [228 + i * 12, 324]], 3.4, INK, 0.5); P.forme(c, r, carre(252, 303, 11, 9), '#ffd978', '#d8992c', 2.4);
    // les bandeaux : cinq yeux qu'on ne verra pas
    bandeau(c, r, 226, 236, 66, -0.05, 46, 40); bandeau(c, r, 262, 176, 34, 0.12, 60, 70); bandeau(c, r, 214, 188, 28, -0.4, 22, 34); bandeau(c, r, 200, 278, 26, 0.4, 16, 30); bandeau(c, r, 336, 284, 26, -0.4, 30, 14);
    K.blob(c, r, OEIL[0], OEIL[1], 34, 36, '#fffdf4', 6); K.line(c, r, arc(OEIL[0], OEIL[1] - 6, 42, 38, PI * 1.12, PI * 1.9, 10), 5, INK, 0.5);
    // le tricorne
    P.forme(c, r, lisse([[146, 172], [120, 122], [150, 92], [206, 104], [226, 60], [278, 48], [326, 62], [342, 104], [396, 94], [424, 124], [392, 174], [332, 158], [270, 152], [208, 158]], 5), '#3b66b8', '#22397a', 8); K.line(c, r, fil([[150, 160], [136, 124], [156, 104], [206, 118], [270, 126], [340, 116], [390, 106], [408, 126], [386, 162]], 5), 8, '#f2bd45', 0.6);
    K.blob(c, r, 272, 92, 20, 14, CREAM, 4.5); P.oeil(c, r, 272, 92, 15, COBALT, 0.9, { lw: 3 }); [-1, 1].forEach(s => [0, 1, 2].forEach(k => K.line(c, r, [[272 + s * 20, 90 - k * 4], [272 + s * (44 - k * 4), 84 - k * 9]], 4.5, CREAM, 0.4)));
  }

  // l'ouverture de pierre et l'or derrière : la meule est à part
  function porte(c, r) {
    P.ombre(c, PX, BORD - 10, 260, 26, 0.6); const a = P.archePts(PX, 604, 236, 336), b = P.archePts(PX, 606, 330, 392); P.forme(c, r, b, '#a57f74', '#6a4a5c', 8);
    for (let i = 0; i <= 9; i++) { const t = PI + PI * i / 9; K.line(c, r, [[PX + Math.cos(t) * 120, 412 + Math.sin(t) * 146], [PX + Math.cos(t) * 163, 412 + Math.sin(t) * 196]], 4, '#4b3244', 0.6); }
    [0.5, 2.5, 4.5, 6.5, 8.5].forEach(i => { const t = PI + PI * i / 9; P.oeil(c, r, PX + Math.cos(t) * 141, 412 + Math.sin(t) * 171, 17, '#c97a2c', i === 4.5 ? 1 : 0.7, { lw: 3.4 }); }); [470, 530].forEach(y => [-1, 1].forEach(s => K.line(c, r, [[PX + s * 120, y], [PX + s * 162, y - 4]], 4, '#4b3244', 0.6)));
    dedans(c, a, () => {
      c.fillStyle = degrade(c, 0, 250, 0, 610, '#fff0b0', '#ffc954', '#e08b2c'); c.fillRect(PX - 140, 240, 280, 380); for (let i = 0; i < 13; i++) { const t = -PI * 0.96 + i * PI * 0.92 / 12, u = pol(PX, 540, 420, t), v = pol(PX, 540, 420, t + 0.09); alpha(c, 0.5, () => { c.fillStyle = '#fff6cf'; chemin(c, [[PX, 540], u, v]); c.fill(); }); }
      [[PX - 40, 604, 66, 60], [PX + 62, 604, 52, 40]].forEach(q => { c.save(); K.blob(c, r, q[0], q[1], q[2], q[3], '#b06a1c', 5); c.restore(); }); for (let i = 0; i < 26; i++) K.blob(c, r, PX - 100 + r() * 200, 574 + r() * 30, 11, 7, i % 2 ? '#ffd978' : '#e8a93a', 2.6);
    }); K.shape(c, r, a, null, 8);
    // la rigole où roule la meule
    P.forme(c, r, [[1400, 602], [1930, 602], [1930, 620], [1400, 620]], '#54394e', '#3a2a44', 5);
  }

  function grotte(c, r) {
    paroi(c, r); gouffre(c, r); porte(c, r); orgue(c, r); deroule(c, r); machoire(c, r); seraphin(c, r);
    // des tonneaux et une ancre, contre la paroi
    at(c, 1868, 560, 1, () => { P.ombre(c, 0, 60, 70, 12, 0.5); P.forme(c, r, lisse([[-40, -56], [40, -56], [52, 0], [40, 58], [-40, 58], [-52, 0]], 4), '#a5683f', '#6b3d2c', 6); [-34, 34].forEach(y => K.line(c, r, [[-46, y], [46, y]], 8, '#4a3b52', 0.5)); [-16, 16].forEach(x => K.line(c, r, [[x, -54], [x * 1.25, 0], [x, 56]], 3, '#5a3027', 0.4)); });
    P.lumiere(c, { ombre: '#2a1f4a', force: 0.1, bas: 0.08, feux: [{ x: 960, y: 300, r: 620, k: 1, c: '255,206,130', a: 0.12 }, { x: 270, y: 330, r: 420, k: 0.85, c: '255,190,120', a: 0.1 }, { x: PX, y: 420, r: 360, k: 0.8, c: '255,200,110', a: 0.12 }] }); P.matiere(c, { pigment: 0.4, grain: 0.7 }); P.vignette(c, 0.2, 960, 480, 800, 1320);
  }

  // ================================================================== LES DEMI-CARTES

  // un aplat uni, ou rayé de biais : la même chose, mais on ne peut pas s'y tromper si l'on regarde bien
  function plein(c, r, pts, v, col, raye, lw) { K.shape(c, r, pts, v ? raye[0] : col, 0); if (v) dedans(c, pts, () => { for (let q = -200; q < 220; q += 25) K.shape(c, r, [[q, -100], [q + 12, -100], [q + 92, 100], [q + 80, 100]], raye[1], 0); }); K.shape(c, r, pts, null, lw === undefined ? 6 : lw); }

  // les quatorze dessins de la carte, autour de (0, 0), dans un carré de 140 ; coupé en deux, par n'importe quel bord, chacun se reconnaît. v : 1 s'il est rayé
  const DESSINS = [
    ['crane', (c, r, v) => { plein(c, r, lisse([[-52, -14], [-40, -48], [0, -62], [40, -48], [52, -14], [44, 18], [28, 28], [26, 54], [0, 60], [-26, 54], [-28, 28], [-44, 18]], 4), v, '#fbf1d8', ['#fbf1d8', '#d9604a']); [-1, 1].forEach(s => K.blob(c, r, s * 21, -6, 13, 15, INK, 0)); K.shape(c, r, [[0, 12], [8, 26], [-8, 26]], INK, 0); [-13, 0, 13].forEach(x => K.line(c, r, [[x, 38], [x, 57]], 4.5, INK, 0.4)); }],
    ['ancre', (c, r, v) => { K.ring(c, r, 0, -50, 15, 15, 7, 7, '#5b86c4', 5); plein(c, r, [[-8, -36], [8, -36], [8, 34], [26, 28], [40, 12], [30, 8], [60, -10], [62, 24], [54, 18], [36, 46], [0, 62], [-36, 46], [-54, 18], [-62, 24], [-60, -10], [-30, 8], [-40, 12], [-26, 28], [-8, 34]], v, '#5b86c4', ['#bcd4ee', '#3f68b0']); plein(c, r, arrondi(-32, -30, 32, -16, 6, 4), 0, '#5b86c4', null); }],
    ['baleine', (c, r, v) => { plein(c, r, lisse([[-62, 10], [-52, -20], [-22, -32], [14, -26], [34, -6], [44, -20], [38, -44], [54, -38], [62, -46], [66, -20], [58, 6], [40, 34], [0, 46], [-40, 42]], 4), v, '#4f79c0', ['#a9c6e8', '#3a5fa8']); dedans(c, lisse([[-62, 10], [-52, -20], [-22, -32], [14, -26], [34, -6], [44, -20], [38, -44], [54, -38], [62, -46], [66, -20], [58, 6], [40, 34], [0, 46], [-40, 42]], 4), () => K.shape(c, r, lisse([[-70, 18], [-30, 22], [10, 34], [20, 60], [-60, 60]], 3), '#fbf1d8', 4)); K.blob(c, r, -40, -2, 6, 7, INK, 0); K.line(c, r, fil([[-22, -34], [-26, -52], [-40, -58]], 4), 6, '#4f79c0', 0.4); K.line(c, r, fil([[-22, -34], [-18, -52], [-6, -58]], 4), 6, '#4f79c0', 0.4); }],
    ['palmier', (c, r, v) => { P.forme(c, r, lisse([[-56, 62], [-34, 44], [0, 40], [34, 44], [56, 62]], 4), '#f0cf86', '#d9a95a', 5); plein(c, r, lisse([[-10, 48], [-2, 14], [-6, -18], [8, -20], [12, 14], [12, 48]], 4), v, '#b0713c', ['#f0cf86', '#8a5230'], 5); [[-1.3, 0.5], [-1, -0.32], [1, -0.4], [1.3, 0.42], [0.2, -1]].forEach(q => { const x = q[0] * 46, y = -22 + q[1] * 40; plein(c, r, lisse([[0, -30], [x * 0.5, y - 14 - (q[1] < -0.8 ? 0 : 8)], [x, y], [x * 0.55, y + 10], [2, -16]], 4), v, '#5d9a5c', ['#a8d08e', '#3f7a4c'], 5); }); K.blob(c, r, -7, -14, 8, 8, '#8a5230', 4); K.blob(c, r, 10, -12, 8, 8, '#8a5230', 4); }],
    ['pieuvre', (c, r, v) => { [[-44, 1], [-22, 1], [0, 0], [22, -1], [44, -1]].forEach((q, i) => { const x = q[0]; plein(c, r, lisse([[x * 0.5 - 9, 8], [x * 0.5 + 9, 8], [x + 9, 38], [x + 4 + q[1] * -8, 60], [x - 8 - q[1] * 4, 58], [x - 8, 36]], 4), v, '#d9604a', ['#f3b39c', '#c4452f'], 5); }); plein(c, r, lisse([[-40, 10], [-46, -24], [-26, -56], [0, -62], [26, -56], [46, -24], [40, 10], [0, 20]], 4), v, '#d9604a', ['#f3b39c', '#c4452f']); [-1, 1].forEach(s => { K.blob(c, r, s * 17, -16, 11, 12, CREAM, 4); K.blob(c, r, s * 15, -14, 5, 6, INK, 0); }); }],
    ['crabe', (c, r, v) => { [-1, 1].forEach(s => { [[36, 20, 60, 34], [32, 30, 52, 50], [24, 36, 38, 60]].forEach(q => K.line(c, r, [[s * q[0], q[1] - 6], [s * q[2], q[3]]], 8, INK, 0.4)); K.line(c, r, fil([[s * 34, 2], [s * 54, -8], [s * 50, -28]], 4), 12, INK, 0.3); plein(c, r, lisse([[s * 38, -30], [s * 34, -54], [s * 50, -62], [s * 48, -46], [s * 58, -60], [s * 66, -40], [s * 54, -24]], 4), v, '#e8a13c', ['#ffd98a', '#c9762a'], 5); }); plein(c, r, lisse([[-44, 14], [-34, -10], [0, -18], [34, -10], [44, 14], [30, 36], [0, 42], [-30, 36]], 4), v, '#e8a13c', ['#ffd98a', '#c9762a']); [-1, 1].forEach(s => { K.line(c, r, [[s * 12, -14], [s * 14, -32]], 5, INK, 0.3); K.blob(c, r, s * 14, -34, 7, 8, CREAM, 3.5); K.blob(c, r, s * 14, -33, 3, 3.6, INK, 0); }); K.line(c, r, arc(0, 14, 16, 10, 0.2, PI - 0.2, 8), 4, INK, 0.3); }],
    ['bouteille', (c, r, v) => { plein(c, r, lisse([[-12, -40], [12, -40], [12, -18], [34, 2], [36, 50], [26, 60], [-26, 60], [-36, 50], [-34, 2], [-12, -18]], 4), v, '#7fb78c', ['#cfe8c8', '#4f8f68']); K.shape(c, r, [[-11, -62], [11, -62], [12, -40], [-12, -40]], '#b0713c', 5); K.shape(c, r, [[-18, 8], [16, 2], [20, 42], [-14, 48]], '#fbf1d8', 4.5); K.line(c, r, [[-8, 18], [10, 15]], 3.6, '#a8423f', 0.4); K.line(c, r, [[-6, 30], [12, 27]], 3.6, '#a8423f', 0.4); }],
    ['cle', (c, r, v) => { plein(c, r, [[-8, -10], [8, -10], [8, 28], [28, 28], [28, 40], [18, 40], [18, 48], [28, 48], [28, 62], [-8, 62]], v, '#e9b43e', ['#ffe49a', '#c08322']); plein(c, r, lisse([[0, -64], [26, -56], [36, -34], [24, -12], [0, -6], [-24, -12], [-36, -34], [-26, -56]], 4), v, '#e9b43e', ['#ffe49a', '#c08322']); P.oeil(c, r, 0, -35, 17, COBALT, 0.9, { lw: 4 }); }],
    ['aile', (c, r, v) => { [-1, 1].forEach(s => { [[62, -36, 20], [60, -10, 17], [50, 14, 15]].forEach(q => plein(c, r, lisse([[s * 14, q[1] * 0.3 - 6], [s * q[0] * 0.7, q[1] - q[2] * 0.7], [s * q[0], q[1]], [s * q[0] * 0.7, q[1] + q[2] * 0.8], [s * 14, q[1] * 0.3 + 12]], 4), v, '#fbf1d8', ['#fbf1d8', '#8d7fb8'], 5)); }); K.blob(c, r, 0, 4, 27, 27, '#fffdf4', 6); K.blob(c, r, 0, 4, 14, 15, '#8d5fa8', 4); K.blob(c, r, 0, 4, 6, 7, INK, 0); }],
    ['barre', (c, r, v) => { for (let k = 0; k < 8; k++) { const a = k * PI / 4; K.line(c, r, [pol(0, 0, 10, a), pol(0, 0, 58, a)], 13, INK, 0.3); K.line(c, r, [pol(0, 0, 10, a), pol(0, 0, 57, a)], 6, '#c98a54', 0.3); K.blob(c, r, pol(0, 0, 58, a)[0], pol(0, 0, 58, a)[1], 7, 7, '#c98a54', 4); } const b = rond(0, 0, 46, 46, 32); plein(c, r, b, v, '#b0713c', ['#fbe3a8', '#8a4a26']); K.blob(c, r, 0, 0, 23, 23, PARCH, 5); for (let k = 0; k < 8; k++) { const a = k * PI / 4; K.line(c, r, [pol(0, 0, 8, a), pol(0, 0, 23, a)], 7, INK, 0.2); K.line(c, r, [pol(0, 0, 8, a), pol(0, 0, 24, a)], 3, '#c98a54', 0.2); } K.blob(c, r, 0, 0, 10, 10, '#e9b43e', 5); }],
    ['sabres', (c, r, v) => { [-1, 1].forEach(s => { c.save(); c.scale(s, 1); plein(c, r, lisse([[-30, 34], [-4, 2], [28, -34], [56, -62], [58, -30], [40, -4], [12, 24], [-20, 44]], 4), v, '#c6cfe0', ['#eef2fa', '#7d8fb8'], 5); K.shape(c, r, [[-46, 22], [-20, 50], [-28, 58], [-54, 30]], '#e9b43e', 5); K.line(c, r, [[-40, 42], [-58, 60]], 13, INK, 0.3); K.line(c, r, [[-40, 42], [-57, 59]], 6, '#a8423f', 0.3); c.restore(); }); }],
    ['poisson', (c, r, v) => { plein(c, r, lisse([[30, 0], [60, -34], [56, 0], [60, 34]], 3), v, '#6fa0a0', ['#cfe6e0', '#47787c'], 5); plein(c, r, lisse([[-62, 4], [-40, -28], [-4, -38], [26, -20], [40, 0], [26, 22], [-4, 38], [-40, 32]], 4), v, '#6fa0a0', ['#cfe6e0', '#47787c']); K.shape(c, r, lisse([[-14, -36], [4, -56], [22, -42], [18, -24]], 3), '#e8a13c', 5); K.blob(c, r, -38, -6, 9, 10, CREAM, 4); K.blob(c, r, -39, -5, 4, 5, INK, 0); K.line(c, r, arc(-18, 2, 9, 22, -1.2, 1.2, 8), 4.5, INK, 0.3); K.line(c, r, [[-60, 12], [-46, 14]], 4, INK, 0.3); }],
    ['canon', (c, r, v) => { plein(c, r, lisse([[-52, -2], [-54, -26], [-38, -38], [44, -50], [54, -48], [58, -20], [50, -14], [-36, 8]], 3), v, '#6b6480', ['#c9c3d6', '#4a4362']); K.shape(c, r, [[42, -56], [56, -58], [62, -14], [48, -10]], '#4a4362', 5); K.blob(c, r, -58, -14, 9, 9, '#4a4362', 5); K.shape(c, r, [[-46, 14], [38, 4], [50, 26], [-54, 30]], '#b0713c', 5); [-26, 24].forEach(x => { K.blob(c, r, x, 38, 22, 22, '#c98a54', 6); for (let k = 0; k < 4; k++) K.line(c, r, [pol(x, 38, 4, k * PI / 4), pol(x, 38, 20, k * PI / 4), pol(x, 38, -20, k * PI / 4)], 3.4, INK, 0.2); K.blob(c, r, x, 38, 7, 7, '#4a4362', 4); }); }],
    ['coffre', (c, r, v) => { plein(c, r, lisse([[-54, 0], [-52, -28], [-34, -46], [34, -46], [52, -28], [54, 0]], 3), v, '#b0713c', ['#e6b072', '#8a4a2c']); plein(c, r, carre(-54, 0, 108, 52), v, '#a05f34', ['#e6b072', '#8a4a2c']); K.shape(c, r, carre(-58, -8, 116, 16), '#e9b43e', 5); [-40, 32].forEach(x => K.shape(c, r, carre(x, 8, 9, 44), '#e9b43e', 4)); K.shape(c, r, arrondi(-13, -10, 13, 22, 6, 5), '#ffe49a', 5); K.blob(c, r, 0, 2, 5, 5, INK, 0); K.line(c, r, [[0, 4], [0, 14]], 5, INK, 0.2); }]
  ];
  // l'image fait 340 : sur le pupitre, on le voit en grand
  function dessin(c, r, k, v) { c.save(); c.scale(340 / 160, 340 / 160); c.translate(80, 80); DESSINS[k][1](c, r, v); c.restore(); }

  // le papier d'une demi-carte : coupé net à gauche, là où le dessin s'arrête ; déchiré partout ailleurs
  function bordCoupe(r) {
    const a = MARGE, b = MARGE + LARGE, h = MARGE, m = MARGE + HAUTE, p = [[a, h]]; const cote = (x0, y0, x1, y1, nx, ny, n) => { for (let i = 1; i < n; i++) { const u = i / n, d = (r() - 0.45) * 8; p.push([lerp(x0, x1, u) + nx * d, lerp(y0, y1, u) + ny * d]); } p.push([x1, y1]); };
    cote(a, h, b, h, 0, 1, 7); cote(b, h, b, m, 1, 0, 10); cote(b, m, a, m, 0, 1, 7); return p;
  }
  // une demi-carte. k : ce qu'il y a dessous, très pâle (la mer, des collines, des dunes, une forêt)
  function carte(c, r, k) {
    const W = LARGE + 2 * MARGE, H = HAUTE + 2 * MARGE, p = bordCoupe(r); P.forme(c, r, p, '#f6e0ae', '#e3bd7c', 7); dedans(c, p, () => {
      alpha(c, 0.42, () => {
        if (k === 0) for (let i = 0; i < 15; i++) { const x = 22 + (i % 3) * 66 + (Math.floor(i / 3) % 2 ? 26 : 0), y = 46 + Math.floor(i / 3) * 62; K.line(c, r, fil([[x, y], [x + 10, y - 8], [x + 20, y], [x + 30, y - 8], [x + 40, y]], 4), 4, '#7fa3b0', 0.4); }
        else if (k === 1) [[60, 70], [150, 56], [196, 126], [70, 262], [170, 284], [186, 210]].forEach(q => { K.line(c, r, fil([[q[0] - 28, q[1] + 15], [q[0], q[1] - 15], [q[0] + 28, q[1] + 15]], 5), 4.4, '#a8784a', 0.5); K.line(c, r, [[q[0] + 5, q[1] - 8], [q[0] + 12, q[1] + 10]], 3.4, '#a8784a', 0.4); });
        else if (k === 2) for (let i = 0; i < 46; i++) K.blob(c, r, 20 + r() * (W - 40), 20 + r() * (H - 40), 3.2, 2.7, '#b98a50', 0);
        else [[54, 50], [150, 44], [196, 104], [204, 220], [60, 292], [140, 300]].forEach(q => { K.blob(c, r, q[0], q[1], 15, 16, '#a9bf82', 3.6); K.line(c, r, [[q[0], q[1] + 15], [q[0], q[1] + 28]], 4, '#a8784a', 0.3); });
      });
      alpha(c, 0.35, () => { c.fillStyle = degrade(c, 0, 0, W, 0, 'rgba(160,100,50,0)', 'rgba(160,100,50,0)', 'rgba(160,100,50,0.6)'); c.fillRect(0, 0, W, H); c.fillStyle = degrade(c, 0, 0, 0, H, 'rgba(160,100,50,0.45)', 'rgba(160,100,50,0)', 'rgba(160,100,50,0)', 'rgba(150,90,50,0.6)'); c.fillRect(0, 0, W, H); });
      alpha(c, 0.28, () => K.line(c, r, [[8, H * 0.5 + (r() - 0.5) * 24], [W - 8, H * 0.5 + (r() - 0.5) * 24]], 3, '#a8784a', 0.5));
    }); K.shape(c, r, p, null, 7); grain(c);
  }
  // le dos d'une demi-carte : du papier plus sombre, une rose des vents presque effacée
  function dos(c, r, k) {
    const X = MARGE + LARGE / 2, Y = MARGE + HAUTE / 2, p = bordCoupe(r); P.forme(c, r, p, '#d8b273', '#b98a4e', 7); dedans(c, p, () => { alpha(c, 0.34, () => { for (let i = 0; i < 8; i++) { const a = i * PI / 4 + (k - 1) * 0.12, q = i % 2 ? 48 : 80; K.shape(c, r, [[X, Y], pol(X, Y, 20, a - 0.4), pol(X, Y, q, a), pol(X, Y, 20, a + 0.4)], i % 2 ? '#8f6236' : '#7d4f2c', 0); } K.line(c, r, ferme(rond(X, Y, 90, 90, 30)), 4.4, '#7d4f2c', 0.5); [-1, 1].forEach(s => K.line(c, r, [[MARGE + 24, Y + s * 126], [MARGE + LARGE - 24, Y + s * 126]], 4, '#7d4f2c', 0.6)); }); [[48, 60, 17], [190, 270, 24], [176, 48, 12], [56, 292, 15]].forEach(q => alpha(c, 0.16, () => K.blob(c, r, q[0] + k * 5, q[1], q[2], q[2] * 0.9, '#5a3420', 0))); }); K.shape(c, r, p, null, 7); grain(c);
  }

  // le bateau du départ, et la croix de la fin
  function bateau(c, r) {
    c.save(); c.translate(60, 62); K.line(c, r, [[0, 26], [0, -48]], 7, INK, 0.4); P.forme(c, r, lisse([[4, -44], [40, -18], [36, 8], [4, 12]], 3), '#fbf1d8', '#e2c99a', 5); P.forme(c, r, lisse([[-4, -34], [-32, -14], [-30, 8], [-4, 12]], 3), '#fbf1d8', '#e2c99a', 5); K.shape(c, r, [[0, -52], [22, -58], [0, -40]], '#c9452f', 4.5); P.forme(c, r, lisse([[-44, 20], [44, 20], [32, 46], [-30, 46]], 3), '#b0713c', '#7a4a2c', 6); [-18, 0, 18].forEach(x => K.blob(c, r, x, 32, 5, 5, '#ffd978', 3)); c.restore();
  }
  function croix(c, r) { [[[22, 34], [36, 20], [66, 50], [100, 18], [112, 32], [80, 64], [114, 98], [98, 112], [65, 80], [34, 114], [18, 98], [50, 66]]].forEach(p => P.forme(c, r, lisse(p, 2), '#e0523a', '#a8302a', 7)); alpha(c, 0.5, () => K.line(c, r, [[34, 32], [54, 52]], 5, '#f7a58f', 0.5)); }

  // ce qui n'a rien à faire là : la photo de Salem, le menu de l'hôtel, une soucoupe floue, un dessin d'enfant
  function blague(c, r, k) {
    if (k === 0) { K.shape(c, r, carre(14, 10, 148, 156), '#fffaf0', 5.5); const q = carre(26, 22, 124, 108); K.shape(c, r, q, '#8fb3c9', 0); dedans(c, q, () => { K.shape(c, r, lisse([[34, 140], [40, 92], [58, 78], [118, 78], [136, 92], [144, 140]], 4), INK, 0); K.shape(c, r, lisse([[50, 70], [48, 30], [66, 48], [106, 48], [126, 28], [126, 70], [116, 92], [60, 92]], 3), INK, 0); [-1, 1].forEach(s => { K.shape(c, r, lisse([[88 + s * 10, 66], [88 + s * 20, 58], [88 + s * 30, 64], [88 + s * 20, 72]], 3), '#f0c14e', 0); K.line(c, r, [[88 + s * 20, 60], [88 + s * 20, 71]], 4, INK, 0.2); [0, 1].forEach(i => K.line(c, r, [[88 + s * 16, 80 + i * 4], [88 + s * 48, 76 + i * 10]], 2.6, CREAM, 0.3)); }); K.shape(c, r, [[80, 92], [96, 92], [100, 124], [88, 134], [76, 124]], '#c9452f', 0); }); K.shape(c, r, q, null, 4); K.line(c, r, fil([[44, 148], [62, 144], [80, 150], [104, 145], [130, 149]], 4), 4, '#6d6480', 0.4); }
    else if (k === 1) { P.forme(c, r, carre(18, 8, 140, 160), '#fffaf0', '#eadfc2', 5.5); K.shape(c, r, carre(28, 18, 120, 140), null, 3.4); [[64, 52], [88, 44], [112, 52]].forEach((q, i) => K.line(c, r, fil([[q[0], q[1] + 16], [q[0] - 6, q[1] + 6], [q[0] + 5, q[1] - 4], [q[0], q[1] - 14]], 4), 4.5, '#b9a58c', 0.5)); P.forme(c, r, [].concat(arc(88, 84, 46, 9, PI, 0, 12), arc(88, 84, 44, 40, 0, PI, 14)), '#d9604a', '#a8302a', 5.5); K.blob(c, r, 88, 84, 45, 9, '#f0a04c', 4.5); K.blob(c, r, 74, 83, 7, 4, CREAM, 3); K.blob(c, r, 100, 85, 7, 4, CREAM, 3); [138, 148].forEach((y, i) => K.line(c, r, [[46 + i * 10, y], [130 - i * 10, y]], 3.6, '#8a7c74', 0.5)); }
    else if (k === 2) { K.shape(c, r, carre(10, 24, 156, 128), '#fffaf0', 5.5); const q = carre(20, 34, 136, 98); c.fillStyle = degrade(c, 0, 34, 0, 132, '#3d5a8a', '#c9a27a', '#6a7a4c'); chemin(c, q); c.fill(); dedans(c, q, () => { c.save(); c.filter = 'blur(2.6px)'; K.blob(c, r, 92, 66, 15, 13, '#cfd6d2', 0); K.blob(c, r, 92, 74, 40, 10, '#8b93a0', 0); [68, 92, 116].forEach(x => K.blob(c, r, x, 78, 4, 3, '#ffe49a', 0)); K.shape(c, r, [[20, 134], [44, 116], [80, 122], [120, 112], [160, 124], [160, 140], [20, 140]], '#3f4f3c', 0); c.restore(); }); K.shape(c, r, q, null, 4); }
    else { P.forme(c, r, carre(12, 12, 152, 152), '#fffaf0', '#f0e6cc', 5.5); const cr = (p, col, w) => { for (let i = 0; i < 2; i++) K.line(c, r, p.map(q => [q[0] + (r() - 0.5) * 3, q[1] + (r() - 0.5) * 3]), w || 4, col, 1); }; cr([[50, 140], [50, 92], [84, 62], [118, 92], [118, 140], [50, 140]], '#c9452f'); cr([[50, 92], [118, 92]], '#c9452f'); cr([[76, 140], [76, 114], [92, 114], [92, 140]], '#2f55a4'); cr(arc(136, 40, 15, 15, 0, TAU, 14), '#e3a83c', 5); for (let i = 0; i < 7; i++) cr([pol(136, 40, 20, 0.9 + i * 0.6), pol(136, 40, 29, 0.9 + i * 0.6)], '#e3a83c'); K.blob(c, r, 136, 40, 6, 7, INK, 0); for (let i = 0; i < 9; i++) cr([[22 + i * 16, 150], [26 + i * 16, 141]], '#5d9a5c'); cr([[24, 132], [30, 106], [36, 132], [30, 122], [24, 132]], '#8d5fa8'); K.blob(c, r, 30, 99, 7, 7, '#8d5fa8', 0); }
    grain(c);
  }

  // ================================================================== CE QUI BOUGE DANS LA GROTTE

  // la pierre ronde qui ferme la porte : un œil gravé au milieu, fermé ; il tourne quand elle roule
  function meule(c, r) {
    const b = []; for (let i = 0; i < 44; i++) b.push(pol(200, 200, 184 + (r() - 0.5) * 9, i * TAU / 44)); P.forme(c, r, b, '#d9b6a4', '#94697c', 8);
    dedans(c, b, () => {
      for (let i = 0; i < 16; i++) { const p = pol(200, 200, 40 + r() * 140, r() * TAU), w = 50 + r() * 60; alpha(c, 0.3, () => K.shape(c, r, [[p[0] - w * 0.5, p[1] - w * 0.2], [p[0], p[1] - w * 0.4], [p[0] + w * 0.5, p[1] - w * 0.1], [p[0] + w * 0.3, p[1] + w * 0.4], [p[0] - w * 0.4, p[1] + w * 0.3]], i % 2 ? '#edcbb4' : '#a87c88', 0)); }
      for (let i = 0; i < 24; i++) { const a = i * TAU / 24; K.line(c, r, [pol(200, 200, 148, a), pol(200, 200, 178, a)], 4.5, '#6b4a5e', 0.6); }
      [[0.4, 128, 176, 0.5], [2.2, 120, 180, -0.6], [4.3, 96, 178, 0.4]].forEach(q => { const p = pol(200, 200, q[2], q[0]), m = pol(200, 200, (q[1] + q[2]) / 2, q[0] + q[3] * 0.25), e = pol(200, 200, q[1], q[0]); K.line(c, r, [p, m, e], 5, '#4b3244', 0.8); });
      [[1.2, 160, 30], [3.6, 166, 24]].forEach(q => { const p = pol(200, 200, q[1], q[0]); K.blob(c, r, p[0], p[1], q[2], q[2] * 0.7, '#86a97c', 0); K.blob(c, r, p[0] + 14, p[1] + 8, q[2] * 0.6, q[2] * 0.5, '#6d9168', 0); });
    });
    K.shape(c, r, b, null, 8); K.line(c, r, ferme(rond(200, 200, 142, 142, 40)), 6, '#4b3244', 0.8); K.line(c, r, ferme(rond(200, 200, 134, 134, 40)), 3, '#f3d8c2', 0.6);
    const oe = [].concat(arc(200, 200, 96, 52, PI, TAU, 16), arc(200, 200, 96, 52, 0, PI, 16)); P.forme(c, r, oe, '#c39a90', '#a87c88', 7); K.line(c, r, arc(200, 190, 94, 44, 0.06, PI - 0.06, 16), 9, INK, 0.4); [0.4, 0.95, PI / 2, PI - 0.95, PI - 0.4].forEach(a => { const p = [200 + Math.cos(a) * 94, 190 + Math.sin(a) * 44], q = [200 + Math.cos(a) * 118, 190 + Math.sin(a) * 76]; K.line(c, r, [p, q], 7, INK, 0.4); }); K.line(c, r, arc(200, 206, 86, 74, PI * 1.18, PI * 1.82, 12), 5, '#6b4a5e', 0.6);
    grain(c);
  }

  // la planche qui porte les trois cartes d'un héros, sur son bâton. Le milieu des cartes est en (232, 122)
  function planche(c, r) {
    P.forme(c, r, [[217, 220], [247, 220], [245, 324], [220, 324]], '#b0713c', '#6b3d2c', 6); K.line(c, r, [[228, 242], [229, 316]], 3, '#5a3027', 0.4);
    const p = [[9, 9], [112, 5], [234, 8], [350, 4], [455, 8], [451, 66], [457, 122], [452, 182], [456, 236], [342, 240], [230, 235], [122, 241], [8, 237], [13, 180], [7, 120], [12, 62]]; P.forme(c, r, p, '#cf9a62', '#99623f', 7);
    dedans(c, p, () => { [62, 122, 182].forEach(y => { K.line(c, r, [[0, y], [160, y + 2], [320, y - 2], [470, y + 1]], 4.5, '#5a3027', 0.5); K.line(c, r, [[0, y + 5], [470, y + 5]], 2.4, '#e9bd86', 0.5); }); alpha(c, 0.5, () => { for (let i = 0; i < 34; i++) { const x = r() * 440, y = 14 + r() * 214; K.line(c, r, [[x, y], [x + 30 + r() * 40, y + (r() - 0.5) * 4]], 2.4, '#8a5637', 0.4); } }); });
    for (let i = 0; i < 3; i++) { const x = 232 + (i - 1) * 144; alpha(c, 0.62, () => K.shape(c, r, arrondi(x - 66, 20, x + 66, 224, 9, 5), '#5e3a2e', 0)); } grain(c);
  }

  // une dalle du sol, son dessus et sa tranche ; k : une fêlure, de la mousse, ou un poisson gravé
  function dalle(c, r, k) {
    const d = [[16, 12], [384, 12], [396, 46], [4, 46]], f = [[4, 46], [396, 46], [390, 122], [300, 126], [200, 121], [90, 126], [10, 120]]; P.forme(c, r, f, '#a5788a', '#6f5078', 6); P.forme(c, r, d, '#edc8ac', '#d0a08e', 6);
    dedans(c, f, () => { for (let i = 0; i < 8; i++) { const x = r() * 400, y = 60 + r() * 50; alpha(c, 0.35, () => K.shape(c, r, [[x - 40, y - 8], [x + 10, y - 14], [x + 44, y], [x + 6, y + 16]], i % 2 ? '#c0929a' : '#7f5c80', 0)); }
      if (k === 0) { K.line(c, r, [[250, 46], [262, 70], [246, 88], [258, 124]], 4.5, '#3f2b46', 0.8); K.line(c, r, [[262, 70], [284, 82]], 3.6, '#3f2b46', 0.8); } if (k === 1) { [[60, 26], [84, 18], [330, 22]].forEach(q => K.blob(c, r, q[0], 48, q[1], 14, '#86a97c', 0)); K.line(c, r, [[130, 46], [122, 74], [136, 98]], 4.5, '#3f2b46', 0.8); } if (k === 2) { K.shape(c, r, lisse([[160, 84], [186, 68], [214, 74], [234, 84], [252, 70], [250, 98], [234, 86], [212, 98], [184, 98]], 4), null, 4.5); K.blob(c, r, 180, 80, 3, 3, INK, 0); } });
    alpha(c, 0.7, () => { [[60, 30], [150, 24], [240, 34], [320, 26]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[0] + 34, q[1] + 1]], 3, '#a87c78', 0.4)); }); K.shape(c, r, f, null, 6); K.shape(c, r, d, null, 6); grain(c);
  }
  // ce qui reste sous les pattes quand la dalle est tombée : un bout de pierre sur une colonne trop fine
  function pilier(c, r) {
    P.forme(c, r, [[50, 44], [92, 44], [84, 78], [90, 126], [52, 126], [58, 80]], '#a5788a', '#6f5078', 6); K.line(c, r, [[78, 52], [70, 74], [78, 96]], 4, '#3f2b46', 0.8);
    P.forme(c, r, [[12, 34], [128, 34], [118, 54], [96, 60], [70, 56], [44, 62], [22, 54]], '#a5788a', '#7f5c80', 6); P.forme(c, r, [[22, 10], [118, 10], [130, 35], [10, 35]], '#edc8ac', '#d0a08e', 6); grain(c);
  }

  // l'eau qui monte : une bande qui se répète tous les 480
  function eau(c) {
    const y = (x, k) => 30 + k * 34 + Math.sin(x * TAU / 160 + k * 1.7) * 8 + Math.sin(x * TAU / 240 + k) * 5; c.fillStyle = degrade(c, 0, 20, 0, 200, '#6fb3c0', '#4a86ac', '#3d6fa0'); c.beginPath(); c.moveTo(0, 200); for (let x = 0; x <= 480; x += 6) c.lineTo(x, y(x, 0)); c.lineTo(480, 200); c.fill();
    c.lineJoin = c.lineCap = 'round'; const t = (k, d, a, b, w, col) => { c.strokeStyle = col; c.lineWidth = w; c.beginPath(); for (let x = a; x <= b; x += 6) x === a ? c.moveTo(x, y(x, k) + d) : c.lineTo(x, y(x, k) + d); c.stroke(); };
    t(0, 9, -12, 492, 6, '#f3fbf4'); t(0, 0, -12, 492, 7, INK); [[1, 30, 110], [1, 230, 330], [1, 400, 452], [2, 90, 190], [2, 290, 350], [3, 20, 70], [3, 200, 300], [3, 390, 440]].forEach(q => t(q[0], 0, q[1], q[2], 4.5, q[0] === 1 ? '#a9dbd8' : '#7fbfcc'));
  }

  // ce qu'il reste du perroquet ; k : la tête droite, ou le bec qui frappe
  function perroquet(c, r, k) {
    c.translate(0, 20);
    [[-0.16, '#5fa87a'], [0.2, '#e0523a'], [0.58, '#5b86c4']].forEach(q => plume(c, r, 46, 108, 0.35 + q[0], 56, 24, q[1], q[1])); [[62, 128, 58, 158], [82, 128, 84, 160]].forEach(q => { K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 9, INK, 0.3); K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 4.5, OS, 0.3); [-9, 0, 10].forEach(x => K.line(c, r, [[q[2], q[3] - 2], [q[2] + x, q[3] + 6]], 5, INK, 0.3)); });
    // la cage : quatre côtes, et les plumes d'une aile
    P.forme(c, r, lisse([[52, 76], [84, 66], [100, 92], [90, 126], [58, 132], [42, 106]], 4), '#4a3350', '#2f2140', 5); [80, 94, 108, 120].forEach((y, i) => K.line(c, r, fil([[52 - i, y + 4], [72, y - 3], [95 - i * 2, y + 5]], 4), 6.5, OS, 0.3)); [[0.62, '#6fae5c'], [1, '#5fa87a'], [1.38, '#f2bd45']].forEach((q, i) => plume(c, r, 58 + i * 3, 80 + i * 7, q[0], 50 - i * 6, 24, q[1], q[1]));
    const hx = k ? 98 : 78, hy = k ? 66 : 42, a = k ? 0.62 : 0; const cou = fil([[74, 78], [k ? 88 : 72, 66], [hx - 4, hy + 14]], 4); cou.forEach(q => K.blob(c, r, q[0], q[1], 7, 7, OS, 3.6));
    at(c, hx, hy, 1, () => { [[-0.62, '#e0523a'], [-0.1, '#f2bd45'], [0.4, '#e0523a']].forEach(q => plume(c, r, -8, -14, PI + 0.3 + q[0], 36, 21, q[1], q[1])); K.blob(c, r, 0, 0, 27, 25, '#f8efd8', 6); P.forme(c, r, lisse([[18, -18], [44, -12], [56, 12], [46, 34], [40, 14], [20, 14]], 4), '#e8a13c', '#a8622a', 5.5); K.line(c, r, [[22, 12], [36, 16], [32, 24], [20, 22]], 5, INK, 0.3); K.blob(c, r, 2, -3, 11, 12, INK, 0); K.blob(c, r, 4, -4, 4, 4.4, '#ffb84a', 0); }, a); grain(c);
  }

  // l'iris du seul œil sans bandeau, et le nuage qui sort d'un tuyau
  function iris(c, r) { K.blob(c, r, 22, 22, 18, 18, '#3f7fc4', 4.5); K.blob(c, r, 22, 22, 8, 9, INK, 0); K.blob(c, r, 27, 16, 4, 4, '#ffffff', 0); }
  function souffle(c, r) { fondre(c, [rond(56, 88, 34, 30, 20), rond(92, 92, 36, 32, 20), rond(74, 58, 32, 32, 20), rond(110, 62, 20, 20, 16), rond(36, 60, 17, 17, 14)], '#fbf1dc', 4.5); [[44, 70, 14], [90, 66, 16], [78, 100, 15]].forEach(q => K.line(c, r, arc(q[0], q[1], q[2], q[2], 0.2, 2.2, 8), 3.6, '#c9b08c', 0.4)); }

  // la pancarte du dernier coffre, au bout de ses deux cordes ; une patte de chat a signé dans le coin
  function pancarte(c, r) {
    [74, 746].forEach(x => { K.line(c, r, [[x, -10], [x + 2, 60], [x, 128]], 17, INK, 0.6); K.line(c, r, [[x, -10], [x + 2, 60], [x, 128]], 9, '#d9ae6b', 0.6); for (let y = 0; y < 118; y += 15) K.line(c, r, [[x - 5, y + 7], [x + 6, y]], 3, '#8f6236', 0.3); });
    const p = [[14, 104], [210, 96], [410, 102], [620, 95], [806, 103], [800, 180], [810, 190], [801, 280], [808, 366], [600, 372], [400, 366], [200, 373], [12, 367], [20, 280], [10, 272], [18, 186]]; P.forme(c, r, p, '#dba86e', '#a06a42', 8);
    dedans(c, p, () => { [190, 280].forEach(y => { K.line(c, r, [[0, y], [280, y + 3], [560, y - 3], [820, y + 2]], 5, '#6b3d2c', 0.5); K.line(c, r, [[0, y + 6], [820, y + 6]], 3, '#f3cf9c', 0.5); }); alpha(c, 0.45, () => { for (let i = 0; i < 46; i++) { const x = r() * 780, y = 112 + r() * 246; K.line(c, r, [[x, y], [x + 40 + r() * 60, y + (r() - 0.5) * 5]], 3, '#8a5637', 0.4); } }); });
    [[40, 346], [780, 346]].forEach(q => K.blob(c, r, q[0], q[1], 9, 9, '#8b7a96', 4)); [74, 746].forEach(x => { K.blob(c, r, x, 126, 13, 13, '#e9b43e', 5); K.blob(c, r, x, 126, 5, 5, INK, 0); }); at(c, 754, 312, 0.92, () => patte(c, r, '#3a2436'), 0.3); grain(c);
  }
  // une empreinte de chat, autour de (0, 0)
  function patte(c, r, col) { K.shape(c, r, lisse([[-13, 12], [-9, 1], [0, -5], [9, 1], [13, 12], [6, 17], [-6, 17]], 4), col, 0); [[-15, -5], [-6, -15], [6, -15], [15, -5]].forEach(q => K.blob(c, r, q[0], q[1], 4.8, 6.4, col, 0)); }

  // ================================================================== DERRIÈRE LA PORTE : la salle du trésor, vide

  // un coffre ouvert, vide ; une araignée ou une mite a pris la place
  function vide(c, r, x, y, s, k) {
    at(c, x, y, s, () => {
      P.ombre(c, 0, 6, 120, 16, 0.5); P.forme(c, r, lisse([[-100, -84], [-92, -150], [-62, -176], [62, -176], [92, -150], [100, -84]], 3), '#8a5230', '#5a3027', 7); P.forme(c, r, lisse([[-82, -88], [-76, -140], [-54, -158], [54, -158], [76, -140], [82, -88]], 3), '#43273a', '#2f1d30', 5); [-66, 50].forEach(q => K.shape(c, r, carre(q, -172, 15, 84), '#e9b43e', 4.5));
      P.forme(c, r, [[-104, -86], [104, -86], [88, -62], [-88, -62]], '#2f1d30', '#43273a', 6); P.forme(c, r, [[-104, -84], [-88, -62], [88, -62], [104, -84], [98, 4], [-98, 4]], '#c08248', '#7a4a2c', 7); [-30].forEach(q => K.line(c, r, [[-98, q], [98, q]], 4, '#5a3027', 0.5)); [-72, 57].forEach(q => K.shape(c, r, carre(q, -64, 15, 68), '#e9b43e', 4.5)); K.shape(c, r, arrondi(-17, -66, 17, -26, 6, 5), '#ffe49a', 5); K.blob(c, r, 0, -50, 5, 5, INK, 0); K.line(c, r, [[0, -48], [0, -36]], 5, INK, 0.2);
      if (k === 0) { K.line(c, r, [[-30, -156], [-30, -112]], 3, CREAM, 0.3); K.blob(c, r, -30, -104, 11, 10, INK, 0); [-1, 1].forEach(q => [0, 1, 2].forEach(i => K.line(c, r, [[-30, -104], [-30 + q * (15 + i * 2), -112 + i * 7], [-30 + q * (20 + i), -100 + i * 8]], 3, INK, 0.4))); K.blob(c, r, -33, -105, 2.4, 2.6, '#ffd978', 0); K.blob(c, r, -26, -105, 2.4, 2.6, '#ffd978', 0); [[40, 0], [58, 20], [76, 44]].forEach(q => K.line(c, r, [[q[0], -157 + q[1] * 0.2], [80, -100 - q[1] * 0.3]], 2.4, '#d9c8c0', 0.4)); K.line(c, r, fil([[52, -154], [58, -136], [78, -128]], 4), 2.4, '#d9c8c0', 0.4); }
      if (k === 1) { [[-12, -196], [40, -214]].forEach(q => { [-1, 1].forEach(e => K.shape(c, r, lisse([[q[0], q[1]], [q[0] + e * 18, q[1] - 14], [q[0] + e * 22, q[1] + 2], [q[0] + e * 8, q[1] + 10]], 3), '#e9dfc9', 3.6)); K.line(c, r, [[q[0], q[1] - 7], [q[0], q[1] + 9]], 5, INK, 0.3); }); K.line(c, r, fil([[-12, -180], [-20, -164], [-4, -150], [-10, -132]], 5), 2.6, '#c9b0a0', 0.4); }
    });
  }
  // une torche au mur
  function torche(c, r, x, y) { P.halo(c, x, y - 40, 250, '255,207,110', 0.4); K.shape(c, r, [[x - 15, y], [x + 15, y], [x + 7, y + 92], [x - 7, y + 92]], '#7a4a2c', 6); K.shape(c, r, carre(x - 21, y - 8, 42, 18), '#8b7a96', 5); P.forme(c, r, lisse([[x - 22, y - 10], [x - 26, y - 42], [x - 6, y - 60], [x - 4, y - 96], [x + 16, y - 66], [x + 27, y - 38], [x + 20, y - 10]], 4), '#ffb03a', '#e0522e', 6); K.shape(c, r, lisse([[x - 9, y - 12], [x - 10, y - 32], [x + 2, y - 54], [x + 12, y - 30], [x + 9, y - 12]], 4), '#fff0b0', 0); }
  function salle(c, r) {
    c.fillStyle = degrade(c, 0, 0, 0, 700, '#d9a25c', '#f3cb86', '#dc9f5c'); c.fillRect(0, 0, 1920, 700);
    // les pierres du mur
    for (let j = 0; j < 8; j++) for (let i = -1; i < 11; i++) { const x = i * 196 + (j % 2) * 98 + (r() - 0.5) * 16, y = 14 + j * 84, w = 188; alpha(c, 0.5, () => K.shape(c, r, arrondi(x + 5, y + 5, x + w, y + 78, 12, 3), ['#e9b872', '#d59a56', '#f7d696', '#c98c50'][Math.floor(r() * 4)], 0)); alpha(c, 0.55, () => K.line(c, r, [[x + 4, y + 80], [x + w, y + 80]], 3.4, '#9a6438', 0.8)); alpha(c, 0.55, () => K.line(c, r, [[x + w + 1, y + 6], [x + w, y + 78]], 3.4, '#9a6438', 0.8)); }
    // des cadres dont on a volé la toile, et une étagère où il reste la trace d'un vase
    [[404, 236, 170, 210, -0.03], [1516, 230, 200, 150, 0.05]].forEach(q => at(c, q[0], q[1], 1, () => { P.forme(c, r, carre(-q[2] / 2, -q[3] / 2, q[2], q[3]), '#e9b43e', '#a8702a', 7); K.shape(c, r, carre(-q[2] / 2 + 20, -q[3] / 2 + 20, q[2] - 40, q[3] - 40), '#f9e3b4', 5); [[-1, -1], [1, -1], [1, 1], [-1, 1]].forEach(e => K.shape(c, r, [[e[0] * (q[2] / 2 - 21), e[1] * (q[3] / 2 - 21)], [e[0] * (q[2] / 2 - 50), e[1] * (q[3] / 2 - 21)], [e[0] * (q[2] / 2 - 36), e[1] * (q[3] / 2 - 34)], [e[0] * (q[2] / 2 - 21), e[1] * (q[3] / 2 - 44)]], '#8f6a78', 3.4)); }, q[4]));
    // les colonnes, un œil fermé sur chacune
    [96, 640, 1280, 1824].forEach((x, i) => { const w = 62; P.forme(c, r, [[x - w * 0.8, 70], [x + w * 0.8, 70], [x + w * 0.74, 640], [x - w * 0.74, 640]], '#fbe2ae', '#c9925a', 7); [-26, 0, 26].forEach(d => K.line(c, r, [[x + d, 132], [x + d, 600]], 4, '#b9824e', 0.6)); P.forme(c, r, carre(x - w - 10, 40, w * 2 + 20, 50), '#fff0c8', '#dcae72', 7); P.forme(c, r, carre(x - w - 6, 606, w * 2 + 12, 44), '#fff0c8', '#c9925a', 7); K.blob(c, r, x, 180, 40, 34, '#f3cb86', 5.5); K.line(c, r, arc(x, 172, 27, 17, 0.1, PI - 0.1, 10), 6, INK, 0.4); [0.6, PI / 2, PI - 0.6].forEach(a => K.line(c, r, [[x + Math.cos(a) * 27, 172 + Math.sin(a) * 17], [x + Math.cos(a) * 37, 172 + Math.sin(a) * 29]], 4.5, INK, 0.3)); });
    [[250, 330], [1670, 330]].forEach(q => torche(c, r, q[0], q[1]));
    // le sol : de grandes dalles, et de la poussière
    c.fillStyle = degrade(c, 0, 640, 0, 1080, '#c98c54', '#e6b476', '#b87a4c'); c.fillRect(0, 640, 1920, 440); K.line(c, r, [[-10, 646], [960, 643], [1930, 646]], 8, INK, 0.6); alpha(c, 0.6, () => { for (let i = -9; i <= 9; i++) K.line(c, r, [[960 + i * 108, 648], [960 + i * 262, 1090]], 4, '#8f5a3c', 0.6); [688, 746, 822, 916, 1030].forEach(y => K.line(c, r, [[-10, y], [1930, y]], 4, '#8f5a3c', 0.6)); });
    // le rayon qui tombe sur le socle, où il ne reste qu'un rond sans poussière
    c.save(); c.globalCompositeOperation = 'screen'; c.fillStyle = degrade(c, 0, 40, 0, 700, 'rgba(255,214,150,0.7)', 'rgba(255,210,146,0.45)', 'rgba(255,204,140,0.08)'); chemin(c, [[860, 0], [1060, 0], [1200, 690], [720, 690]]); c.fill(); c.restore();
    P.ombre(c, 960, 806, 330, 34, 0.5); [[300, 776, 40], [230, 736, 42], [164, 694, 44]].forEach((q, i) => { P.forme(c, r, [[960 - q[0], q[1]], [960 + q[0], q[1]], [960 + q[0] + 8, q[1] + q[2]], [960 - q[0] - 8, q[1] + q[2]]], '#fbe2ae', '#c08a58', 7); K.line(c, r, [[960 - q[0] + 12, q[1] + 9], [960 + q[0] - 12, q[1] + 9]], 4, '#fff6d8', 0.5); }); P.forme(c, r, lisse([[830, 694], [820, 662], [880, 648], [960, 654], [1040, 648], [1100, 662], [1090, 694], [960, 702]], 4), '#cf4a35', '#8f2b2e', 7); K.blob(c, r, 960, 670, 66, 13, '#f08a6c', 0); [[826, 664], [1094, 664], [834, 696], [1086, 696]].forEach(q => K.blob(c, r, q[0], q[1], 9, 9, '#f2bd45', 4)); K.line(c, r, arc(960, 670, 66, 13, 0, TAU, 24), 3.4, '#8f2b2e', 0.4);
    // les coffres
    vide(c, r, 330, 800, 1.18, 0); vide(c, r, 1580, 812, 1.24, 1); vide(c, r, 130, 700, 0.8, 2); vide(c, r, 1808, 706, 0.82, 2); at(c, 520, 742, 1, () => { P.ombre(c, 0, 26, 60, 9, 0.45); P.forme(c, r, lisse([[-46, -8], [-20, -30], [26, -30], [50, -8], [44, 18], [6, 28], [-40, 20]], 4), '#4f79c0', '#2f4a8a', 6); K.blob(c, r, 50, -4, 13, 22, '#22305e', 5); K.line(c, r, [[-20, -28], [-14, 0], [-24, 24]], 4, INK, 0.6); });
    // trois pièces oubliées, et les empreintes de celui qui est passé avant
    [[690, 900], [1236, 852], [1290, 968], [470, 962], [742, 846]].forEach(q => { P.ombre(c, q[0], q[1] + 7, 26, 6, 0.4); K.blob(c, r, q[0], q[1], 21, 12, '#ffd35e', 5); K.blob(c, r, q[0], q[1] - 1, 11, 6, '#f7e3a0', 0); });
    for (let i = 0; i < 11; i++) { const u = i / 10, x = lerp(1070, 1890, u), y = 858 + Math.sin(u * 5) * 26 + (i % 2 ? 17 : -17) + u * 40; alpha(c, 0.62, () => at(c, x, y, 0.95, () => { c.scale(1, 0.72); patte(c, r, '#6b3d2c'); }, 1.45)); }
    P.lumiere(c, { ombre: '#7a3a2a', force: 0.1, bas: 0.1, feux: [{ x: 250, y: 300, r: 420, k: 0.9, c: '255,214,130', a: 0.14 }, { x: 1670, y: 300, r: 420, k: 0.9, c: '255,214,130', a: 0.14 }, { x: 960, y: 560, r: 520, k: 0.9, c: '255,236,170', a: 0.12 }] }); P.matiere(c, { pigment: 0.4, grain: 0.7 }); P.vignette(c, 0.18, 960, 520, 820, 1320);
  }

  Object.assign(window.minijeux, { BORGNE: { PLACE0, PLACE, PLACEY, LARGE, HAUTE, MARGE, PX, PY, PR, OEIL }, grotteBorgne: grotte, dentBorgne: dent, DESSINS_BORGNE: DESSINS.map(q => q[0]), dessinBorgne: dessin, carteBorgne: carte, dosBorgne: dos, bateauBorgne: bateau, croixBorgne: croix, blagueBorgne: blague, meuleBorgne: meule, plancheBorgne: planche, dalleBorgne: dalle, pilierBorgne: pilier, eauBorgne: eau, perroquetBorgne: perroquet, irisBorgne: iris, souffleBorgne: souffle, pancarteBorgne: pancarte, salleBorgne: salle });
})();
