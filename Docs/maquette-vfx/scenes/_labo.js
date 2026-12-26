// Le vieux laboratoire de « La Boîte de Schrödinger » (Loïc, 26 décembre : toutes les cartes en chats, « comme dans la vidéo TikTok »). Le même
// lieu, avant et après : lieu_boite.js (la boîte ronronne, on vote) et lieu_chats.js (le compte rendu : des chats partout).
// Les chats sont ceux des cartes (cardchats.js) : même tête, mêmes yeux, même queue. Rien d'écrit : le tableau noir parle en dessins et en chiffres.
//   LABO.decor(S, x, r, { apres }) : le mur, le tableau, l'étagère, la fenêtre, la paillasse, l'expérience ; apres : le tableau a changé d'avis.
window.LABO = (() => {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, YELLOW = K.YELLOW, CAT = window.cardCats;
  const { OR, GRIS, NUIT, ROSE } = CAT;
  const CRAIE = '#f0ead9', CARTON = ['#e2b678', '#bd894c'], OMBRE = '#1d2146';
  const at = (x, cx, cy, rot, k, fn) => { x.save(); x.translate(cx, cy); if (rot) x.rotate(rot); if (k && k !== 1) x.scale(k, k); fn(); x.restore(); };
  const rect = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];

  // ---------- les chats du lieu ----------
  // un membre ou une queue : l'encre, puis le poil ; des anneaux d'encre pour un chat rayé (crème pour un chat noir)
  const membre = (x, r, pts, w, col, raies) => {
    K.line(x, r, pts, w + 9, INK, 0.4); K.line(x, r, pts, w, col, 0.4);
    if (raies) for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], cx = (a[0] + b[0]) / 2, cy = (a[1] + b[1]) / 2, L = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, nx = -(b[1] - a[1]) / L * w * 0.46, ny = (b[0] - a[0]) / L * w * 0.46; K.line(x, r, [[cx - nx, cy - ny], [cx + nx, cy + ny]], w * 0.24, INK, 0.2); }
  };
  // une courbe souple par ces points (une queue, un chat long)
  const courbe = (p, n) => { const out = []; for (let i = 0; i < p.length - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.min(p.length - 1, i + 2)]; for (let k = 0; k < n; k++) { const t = k / n, t2 = t * t, t3 = t2 * t; out.push([0, 1].map(j => 0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t2 + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t3))); } } out.push(p[p.length - 1]); return out; };
  const queue = (x, r, pts, w, col, raies) => { const q = courbe(pts, 5); membre(x, r, q, w, col); if (raies) for (let i = 3; i < q.length - 2; i += 3) { const a = q[i - 1], b = q[i + 1], L = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, nx = -(b[1] - a[1]) / L * w * 0.46, ny = (b[0] - a[0]) / L * w * 0.46; K.line(x, r, [[q[i][0] - nx, q[i][1] - ny], [q[i][0] + nx, q[i][1] + ny]], w * 0.26, col === NUIT ? '#565164' : INK, 0.2); } };
  const tete = (x, r, cx, cy, k, rot, o) => CAT.tete(x, r, cx, cy, k, rot || 0, o);
  // deux doigts sur une patte ronde
  const patte = (x, r, cx, cy, w, h, col) => { K.blob(x, r, cx, cy, w, h, col, 4.5); [-0.28, 0.28].forEach(d => K.line(x, r, [[cx + d * w, cy + h * 0.2], [cx + d * w, cy + h * 0.8]], 2.6, col === NUIT ? '#6b6678' : INK, 0.1)); };
  // assis, de dos : il regarde dehors. Sa queue est une pièce à part (elle balance)
  const deDos = (x, r, cx, y, k, o) => at(x, cx, y, 0, k, () => { const col = o.col, enc = col === NUIT ? '#565164' : INK;
    [-1, 1].forEach(s => K.shape(x, r, [[s * 9, -118], [s * 31, -146], [s * 37, -106]], col, 4.5));
    K.shape(x, r, [[-24, -84], [24, -84], [43, -30], [38, 0], [-38, 0], [-43, -30]], col, 5); K.blob(x, r, 0, -100, 40, 32, col, 4.5); x.fillStyle = col; x.fillRect(-19, -90, 38, 24);
    if (o.raies) { [[-10, -130, -7, -116], [0, -132, 0, -116], [10, -130, 7, -116]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[2], q[3]]], 4, enc, 0.2)); [[-58, 34, 16], [-40, 40, 20], [-22, 41, 24]].forEach(q => [-1, 1].forEach(s => K.line(x, r, [[s * q[1], q[0]], [s * q[2], q[0] + 5]], 4.5, enc, 0.3))); } });
  // couché sur un rebord, une patte dans le vide ; o.dort : il dort
  const perche = (x, r, cx, y, k, o) => at(x, cx, y, 0, k, () => { const col = o.col;
    K.blob(x, r, -30, -28, 66, 29, col, 5); if (o.raies) [[-66, -48], [-46, -54], [-26, -55]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0] - 5, q[1] + 17]], 4.5, INK, 0.2));
    membre(x, r, [[14, -14], [18, 12]], 15, col); patte(x, r, 19, 20, 11.5, 9.5, col); patte(x, r, 66, -5, 15, 8, col); tete(x, r, 42, -36, 0.86, o.rot || 0, o); });

  // ---------- le tableau noir ----------
  const craie = (x, r, pts, w) => { x.save(); x.globalAlpha = 0.92; K.line(x, r, pts, w || 4.5, CRAIE, 1.1); x.globalAlpha = 0.25; K.line(x, r, pts, (w || 4.5) + 5, CRAIE, 2.4); x.restore(); };
  const chatCraie = (x, r, cx, cy, s, mort) => {
    const L = (p, w) => craie(x, r, p.map(q => [cx + q[0] * s, cy + q[1] * s]), w);
    L([[-30, -20], [-35, -52], [-12, -33], [12, -33], [35, -52], [30, -20], [39, 2], [27, 27], [0, 33], [-27, 27], [-39, 2], [-30, -20]]);
    if (mort) [-15, 15].forEach(e => { L([[e - 7, -9], [e + 7, 5]], 4); L([[e + 7, -9], [e - 7, 5]], 4); }); else [-15, 15].forEach(e => K.blob(x, r, cx + e * s, cy - 2 * s, 4.6 * s, 6 * s, CRAIE, 0));
    L([[-9, 13], [-4, 18], [0, 12], [4, 18], [9, 13]], 3.4); if (mort) L([[2, 18], [2, 27], [9, 27], [9, 17]], 3.2);
    [-1, 1].forEach(m => { L([[m * 25, 10], [m * 48, 5]], 2.6); L([[m * 25, 16], [m * 47, 18]], 2.6); });
  };
  const demi = (x, r, cx, cy, s) => { const L = p => craie(x, r, p.map(q => [cx + q[0] * s, cy + q[1] * s]), 4); L([[-9, -22], [-3, -27], [-3, -8]]); L([[-14, 2], [14, -3]]); L([[-7, 10], [-2, 6], [4, 10], [2, 17], [-7, 25], [6, 25]]); };
  const boiteCraie = (x, r, cx, cy, s) => { const L = (p, w) => craie(x, r, p.map(q => [cx + q[0] * s, cy + q[1] * s]), w); L([[-38, -14], [30, -14], [30, 34], [-38, 34], [-38, -14]]); L([[-38, -14], [-22, -34], [46, -34], [30, -14]]); L([[46, -34], [46, 14], [30, 34]]); };
  function tableau(S, x, r, apres) {
    const { P } = S, X0 = 540, X1 = 904, Y0 = 150, Y1 = 440;
    P.portee(x, c => { c.fillRect(X0, Y0, X1 - X0, Y1 - Y0); }, 9, 14, 9, 0.35, OMBRE);
    P.forme(x, r, rect(X0, Y0, X1, Y1), '#a8703f', '#6f4527', 6);
    const T = rect(X0 + 17, Y0 + 17, X1 - 17, Y1 - 17); P.forme(x, r, T, '#3a6a5a', '#28503f', 4.5);
    P.dans(x, r, T, 0, () => { x.save(); x.globalAlpha = 0.1; x.filter = 'blur(10px)'; x.fillStyle = CRAIE; [[620, 250, 80, 26], [800, 330, 90, 34], [700, 400, 120, 20], [840, 210, 60, 24]].forEach(q => { x.beginPath(); x.ellipse(q[0], q[1], q[2], q[3], -0.3, 0, 7); x.fill(); }); x.restore(); });
    if (apres) {   // il a refait ses calculs
      boiteCraie(x, r, 622, 236, 0.92); craie(x, r, [[690, 232], [728, 231]]); craie(x, r, [[690, 247], [728, 246]]);
      const inf = []; for (let i = 0; i <= 34; i++) { const a = i / 34 * Math.PI * 2, d = 1 + Math.sin(a) * Math.sin(a); inf.push([812 + 62 * Math.cos(a) / d, 238 + 74 * Math.sin(a) * Math.cos(a) / d]); } craie(x, r, inf, 7.5);
      [[606, 356], [722, 356], [838, 356]].forEach(q => chatCraie(x, r, q[0], q[1], 0.82)); [664, 780].forEach(cx => { craie(x, r, [[cx - 9, 354], [cx + 9, 354]]); craie(x, r, [[cx, 345], [cx, 363]]); });
    } else {
      boiteCraie(x, r, 700, 236, 0.95); craie(x, r, [[772, 232], [810, 231]]); craie(x, r, [[772, 247], [810, 246]]);
      demi(x, r, 582, 352, 1); chatCraie(x, r, 652, 356, 0.8); craie(x, r, [[704, 354], [724, 354]]); craie(x, r, [[714, 344], [714, 364]]); demi(x, r, 750, 352, 1); chatCraie(x, r, 822, 356, 0.8, 1);
    }
    // la rigole, une craie, l'éponge
    P.forme(x, r, rect(X0 - 6, Y1 - 8, X1 + 6, Y1 + 12), '#b98149', '#754a2a', 4.5); P.forme(x, r, rect(600, Y1 - 17, 640, Y1 - 8), '#fbf8ee', '#d8d0c0', 3); P.forme(x, r, rect(800, Y1 - 27, 862, Y1 - 8), '#e8b23c', '#b67a24', 3.5);
  }

  // ---------- la verrerie ----------
  const verre = (S, x, r, pts, eau, haut) => { const { P } = S; P.forme(x, r, pts, 'rgba(236,246,250,0.55)', 'rgba(196,220,236,0.45)', 0); if (eau) P.dans(x, r, pts, 0, () => { const bas = Math.max(...pts.map(q => q[1])); x.fillStyle = eau; x.fillRect(-50, haut, 2020, bas - haut + 8); K.line(x, r, [[0, haut], [1920, haut]], 3, INK, 0.3); }); K.shape(x, r, pts, null, 4.5); };
  const fiole = (S, x, r, cx, y, k, eau) => { const q = [[-9, -96], [9, -96], [9, -62], [38, -8], [32, 0], [-32, 0], [-38, -8], [-9, -62]].map(p => [cx + p[0] * k, y + p[1] * k]); verre(S, x, r, q, eau, y - 40 * k); K.line(x, r, [[cx - 13 * k, y - 96 * k], [cx + 13 * k, y - 96 * k]], 7, INK, 0.2); K.line(x, r, [[cx - 20 * k, y - 26 * k], [cx - 9 * k, y - 48 * k]], 4, '#ffffff', 0.2); };
  const bocal = (S, x, r, cx, y, w, h, eau, haut, couvercle) => { const q = [[cx - w / 2 + 6, y - h], [cx + w / 2 - 6, y - h], [cx + w / 2, y - h + 16], [cx + w / 2, y - 6], [cx + w / 2 - 6, y], [cx - w / 2 + 6, y], [cx - w / 2, y - 6], [cx - w / 2, y - h + 16]]; verre(S, x, r, q, eau, haut); if (couvercle) { S.P.forme(x, r, rect(cx - w / 2 + 2, y - h - 16, cx + w / 2 - 2, y - h + 2), couvercle, S.P.mix(couvercle, '#2a1830', 0.35), 4.5); } K.line(x, r, [[cx - w / 2 + 10, y - h + 28], [cx - w / 2 + 10, y - 26]], 4.5, '#ffffff', 0.3); };
  // une arête de poisson
  const arete = (x, r, cx, cy, k, rot, col, lw) => at(x, cx, cy, rot, k, () => { K.line(x, r, [[-30, 0], [26, 0]], lw || 4, col, 0.3); [-18, -6, 6, 18].forEach((d, i) => K.line(x, r, [[d + 4, -11 + i], [d, 0], [d + 4, 11 - i]], (lw || 4) * 0.8, col, 0.3)); K.shape(x, r, [[26, -9], [44, 0], [26, 10]], col, 0); K.line(x, r, [[-30, 0], [-42, -10]], lw || 4, col, 0.2); K.line(x, r, [[-30, 0], [-42, 10]], lw || 4, col, 0.2); });
  // une tête de mort en deux coups de pinceau (le poison)
  const crane = (x, r, cx, cy, k) => at(x, cx, cy, 0, k, () => { K.shape(x, r, [[-13, -6], [-9, -16], [0, -19], [9, -16], [13, -6], [10, 4], [6, 5], [6, 13], [-6, 13], [-6, 5], [-10, 4]], '#fffaf0', 3); [-5, 5].forEach(d => K.blob(x, r, d, -5, 3.2, 3.8, INK, 0)); K.line(x, r, [[0, 7], [0, 12]], 2.2, INK, 0.1); });
  const empreinte = (x, r, cx, cy, k, rot, col, a) => at(x, cx, cy, rot, k, () => { x.save(); x.globalAlpha = a; x.scale(1, 0.62); K.blob(x, r, 0, 6, 12, 10, col, 0); [[-13, -7], [-5, -15], [5, -15], [13, -7]].forEach(q => K.blob(x, r, q[0], q[1], 5, 6.4, col, 0)); x.restore(); });

  // ---------- le lieu ----------
  const FEN = { x0: 1622, x1: 1866, y0: 150, y1: 552 }, PAIL = { x0: 872, y: 690 };
  function decor(S, x, r, o) {
    const { P } = S, G = window.CARTE; o = o || {};
    // le mur bleu passé, ses briques sous le plâtre, deux tuyaux de cuivre
    P.mur(x, r, 0, 0, 1920, 624, { c0: '#7fa8cc', c1: '#5a80ad', dens: 0.2, traits: 0.2, bh: 66, bw: 158, fissures: 5, clair: '#dcecf6', sombre: '#27406e' });
    [[34, 15], [66, 9]].forEach(q => { P.portee(x, c => c.fillRect(0, q[0] - q[1], 1920, q[1] * 2), 0, 10, 6, 0.28, OMBRE); G.reflet(S, x, r, rect(-20, q[0] - q[1], 1940, q[0] + q[1]), ['#7a3f22', '#e79a5a', '#c4703a', '#6f3820'], [0, q[0] - q[1], 0, q[0] + q[1]], 4.5); });
    [150, 505, 930, 1580].forEach(cx => G.reflet(S, x, r, rect(cx - 13, 12, cx + 13, 82), G.METAL, [cx - 13, 0, cx + 13, 0], 4));
    // le lambris, sa cimaise
    P.forme(x, r, rect(-20, 624, 1940, 806), '#a06a3e', '#6d4327', 0); x.save(); x.globalAlpha = 0.6; for (let i = 0; i < 31; i++) K.line(x, r, [[i * 64 + 14, 640], [i * 64 + 14, 804]], 2.4, INK, 0.8); x.restore();
    P.brume(x, 640, 672, '30,16,30', 0.34, 0); P.forme(x, r, rect(-20, 612, 1940, 640), '#c78a52', '#8a5a34', 5);
    // le carrelage
    P.dallage(x, r, 800, 1090, 760, { c0: '#efdfb8', c1: '#b14b38', n: 16, rows: 5, large: 2700, vy: 470, air: '60,40,60', airA: 0.28, joints: 0.5 });
    P.forme(x, r, rect(-20, 790, 1940, 812), '#8a5a34', '#5b3a22', 4.5);

    // ---------- la fenêtre, la nuit, la lune
    const F = FEN; P.portee(x, c => c.fillRect(F.x0 - 22, F.y0 - 22, F.x1 - F.x0 + 44, F.y1 - F.y0 + 40), 8, 14, 10, 0.35, OMBRE);
    P.forme(x, r, rect(F.x0 - 22, F.y0 - 22, F.x1 + 22, F.y1 + 10), '#b98149', '#764a2a', 6);
    P.dans(x, r, rect(F.x0, F.y0, F.x1, F.y1), 5, () => { P.ciel(x, F.y0, F.y1, [[0, '#1c2760'], [0.6, '#40589f'], [1, '#7f96d2']], F.x0, F.x1); P.etoiles(x, r, 34, F.x0, F.y0, F.x1, F.y1 - 90); P.lune(x, r, 1786, 246, 44, { croissant: 0 });
      // des toits, une cheminée : le Paradis dort
      P.forme(x, r, [[1610, 560], [1610, 500], [1660, 462], [1712, 500], [1712, 560]], '#26346b', '#1b2551', 4); P.forme(x, r, [[1700, 560], [1700, 486], [1730, 486], [1730, 470], [1748, 470], [1748, 486], [1800, 486], [1840, 452], [1880, 486], [1880, 560]], '#2d3d7c', '#1f2a5c', 4); [[1652, 510], [1764, 512], [1842, 506]].forEach(q => P.forme(x, r, rect(q[0], q[1], q[0] + 15, q[1] + 20), '#ffd76a', '#e8a43c', 2.6)); });
    K.line(x, r, [[(F.x0 + F.x1) / 2, F.y0], [(F.x0 + F.x1) / 2, F.y1]], 15, INK, 0.3); K.line(x, r, [[(F.x0 + F.x1) / 2, F.y0], [(F.x0 + F.x1) / 2, F.y1]], 7.5, '#a8703f', 0.3); K.line(x, r, [[F.x0, 322], [F.x1, 322]], 15, INK, 0.3); K.line(x, r, [[F.x0, 322], [F.x1, 322]], 7.5, '#a8703f', 0.3);
    P.forme(x, r, rect(F.x0 - 40, F.y1 + 4, F.x1 + 40, F.y1 + 28), '#d59a60', '#8a5a34', 5);

    tableau(S, x, r, o.apres);

    // ---------- l'étagère du fond, à gauche : du poisson au sirop, une fiole, un bocal où il fait noir
    P.portee(x, c => c.fillRect(-10, 508, 214, 20), 6, 16, 8, 0.4, OMBRE); [36, 168].forEach(cx => P.forme(x, r, [[cx - 7, 528], [cx + 7, 528], [cx + 7, 582], [cx - 7, 566]], '#8a5a34', '#5b3a22', 4));
    bocal(S, x, r, 52, 508, 78, 118, 'rgba(240,196,96,0.75)', 416, '#c2412b'); arete(x, r, 50, 462, 0.78, -1.2, INK, 4.5);
    P.forme(x, r, rect(-14, 506, 206, 530), '#c78a52', '#8a5a34', 5);

    // ---------- la paillasse, ses tiroirs, un microscope, une cornue
    P.ombre(x, 1420, 940, 620, 22, 0.42, OMBRE); P.forme(x, r, rect(PAIL.x0 + 22, PAIL.y + 20, 1950, 934), '#4f7f8c', '#2f5665', 5.5);
    [[900, 1080], [1098, 1278], [1296, 1476], [1494, 1674], [1692, 1890]].forEach((q, i) => [[728, 806], [822, 916]].forEach((w, j) => { if (o.trou && i === 4 && j === 1) return; P.forme(x, r, rect(q[0], w[0], q[1], w[1]), '#639aa6', '#3d6a78', 4); G.reflet(S, x, r, rect((q[0] + q[1]) / 2 - 24, (w[0] + w[1]) / 2 - 7, (q[0] + q[1]) / 2 + 24, (w[0] + w[1]) / 2 + 6), G.OR, [0, (w[0] + w[1]) / 2 - 7, 0, (w[0] + w[1]) / 2 + 6], 3); }));
    P.forme(x, r, rect(PAIL.x0, PAIL.y - 4, 1950, PAIL.y + 24), '#f3ead6', '#c4b496', 5.5);

    // ---------- l'expérience, sur sa caisse : le poison, le marteau armé, le compteur, le fil qui part dans la boîte
    P.ombre(x, 86, 944, 120, 16, 0.4, OMBRE); P.forme(x, r, rect(-16, 774, 152, 940), '#b98149', '#764a2a', 5.5); [812, 852, 894].forEach(y => K.line(x, r, [[-14, y], [150, y + 1]], 3, INK, 0.5)); K.line(x, r, [[2, 936], [138, 780]], 13, INK, 0.3); K.line(x, r, [[2, 936], [138, 780]], 6, '#cf9458', 0.3);
  }
  // la lumière du lieu : la lampe tombe sur la boîte, la lune entre par la fenêtre
  function lumiere(S, x) {
    const { P } = S; P.lumiere(x, { ombre: '#2a2f66', force: 0.2, feux: [{ x: 350, y: 700, r: 640, k: 1, c: '255,214,130', a: 0.2 }, { x: 740, y: 300, r: 420, k: 0.8 }, { x: 1744, y: 340, r: 420, k: 0.9, c: '190,206,255', a: 0.14 }, { x: 1300, y: 560, r: 700, k: 0.6 }] });
    P.rayon(x, [[262, 392], [438, 392], [640, 950], [60, 950]], '255,226,150', 0.5, 16, [350, 392, 350, 980]); P.lueur(x, 350, 396, 150, '255,232,160', 0.5, 0.6); P.vignette(x, 0.24, 760, 560, 760, 1400, '24,22,58');
  }
  // la lampe d'émail, au bout de son fil (elle balance autour du plafond) ; ampoule allumée
  function lampe(S, nom, o) {
    const { P } = S, G = window.CARTE; o = o || {}; const H = 300;
    return S.piece(nom || 'lampe', 230, -10, 240, 420, (x, r) => {
      K.line(x, r, [[350, -12], [350, H]], 7, INK, 0.2); K.line(x, r, [[350, -12], [350, H]], 2.4, '#7d7688', 0.2);
      G.reflet(S, x, r, rect(334, H - 6, 366, H + 22), G.METAL, [334, 0, 366, 0], 4); K.blob(x, r, 350, 384, 21, 19, '#fff3b0', 4);
      const ab = [[330, H + 20], [370, H + 20], [392, H + 44], [452, H + 78], [456, H + 92], [244, H + 92], [248, H + 78], [308, H + 44]]; G.reflet(S, x, r, ab, ['#17523c', '#4fa06f', '#2f7a55', '#17523c'], [244, 0, 456, 0], 5.5); K.line(x, r, [[262, H + 74], [312, H + 50]], 5, '#c9f0d2', 0.3);
    });
  }
  return { at, rect, membre, courbe, queue, tete, patte, deDos, perche, craie, chatCraie, verre, fiole, bocal, arete, crane, empreinte, decor, lumiere, lampe, CARTON, OMBRE, FEN, PAIL, OR, GRIS, NUIT, ROSE };
})();
