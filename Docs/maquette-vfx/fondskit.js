// REMPLACÉ le 13 décembre par fondslivre.js et fondslivrekit.js (les combats dans le Livre ; Loïc trouvait ces fonds laids et chargés
// derrière les cartes). Ne plus lancer cet outil : il écraserait les fonds du jeu (Resources/Decors/fond_combat_*.jpg).
// Les lieux peints des combats (voir fonds.js). Un lieu par étage du Paradis, cinq humeurs par lieu (a, b, c, élite, gardien).
// Règles de lisibilité, tenues par tous les lieux :
//   - la bande du sol, de y 700 à 860, reste claire et calme : on y lit les PV, les états et la règle de chaque ange, écrits à l'encre ;
//   - le coin haut gauche (x 0 à 520, y 68 à 282) porte une feuille claire : la colonne des autres joueurs s'y écrit à l'encre ;
//   - le bas (y 860 à 1080) s'assombrit : la main du joueur s'y détache ;
//   - rien de très sombre derrière les cartes : les effets d'encre noire doivent se voir.
(function () {
  const K = window.inkKit, P = window.peinture, U = window.inkUI, INK = K.INK, TAU = Math.PI * 2;
  if (window.__papier) P.setPapier(window.__papier);
  const W = 1920, H = 1080, PALE = '#f7f1e0', RED = K.RED, YELLOW = K.YELLOW, BLUE = K.BLUE, CREAM = K.CREAM;
  const mk = P.mk, mix = P.mix;
  const line = (x, r, pts, lw, col, a, amp) => { x.save(); x.globalAlpha = a === undefined ? 1 : a; K.line(x, r, pts, lw, col || INK, amp === undefined ? 1.5 : amp); x.restore(); };
  const sky = (x, y1, cols) => P.ciel(x, 0, y1, cols.map((c, i) => [i / (cols.length - 1), c]));
  const fill = (x, y0, y1, cols) => P.ciel(x, y0, y1, cols.map((c, i) => [i / (cols.length - 1), c]));
  const dots = (x, r, n, x0, y0, x1, y1, col, a, s) => { x.save(); x.fillStyle = col; for (let i = 0; i < n; i++) { x.globalAlpha = a * (0.4 + r() * 0.6); x.beginPath(); x.arc(x0 + r() * (x1 - x0), y0 + r() * (y1 - y0), (s || 1.5) * (0.5 + r()), 0, TAU); x.fill(); } x.restore(); };

  // ---------- les humeurs : [ciel…], couleur profonde du lieu (nuit, bas de l'écran), force de la nuit
  const MOOD = {
    1: { a: { sky: ['#7fbfc4', '#c6e2cf', '#f8ecc0', '#fbd79e'], deep: '#4a2f1e', sun: [1500, 520, '#f7c85a'] },
      b: { sky: ['#4f9fb4', '#9fd0cc', '#e6efca', '#f6e4aa'], deep: '#3f3320', sun: [420, 300, '#fbe9a0'] },
      c: { sky: ['#4f8f9c', '#a9c9b4', '#f6dca6', '#f7b987'], deep: '#4a2a22', sun: [1320, 560, '#e0452c'] },
      elite: { sky: ['#8fae9f', '#cfd9bd', '#f0ecd0', '#efe0ac'], deep: '#33382a', sun: null },
      boss: { sky: ['#37304f', '#6f5373', '#d18a66', '#f4c47c'], deep: '#2a1c30', sun: [960, 600, '#f7a05a'] } },
    2: { a: { wall: ['#1b2d62', '#2f4f97', '#6187c6'], deep: '#131b3a', glow: '120,160,255' },
      b: { wall: ['#123847', '#1f6676', '#63a6ad'], deep: '#0e2630', glow: '120,230,220' },
      c: { wall: ['#221f55', '#3d3f92', '#7480c8'], deep: '#16143a', glow: '255,220,140' },
      elite: { wall: ['#2a1d4c', '#4d3a88', '#8f7cc6'], deep: '#1c1236', glow: '200,150,255' },
      boss: { wall: ['#0f1736', '#213670', '#4c6eae'], deep: '#0b1026', glow: '230,235,255' } },
    3: { a: { sky: ['#9ed6cf', '#d3ecd3', '#f6f1cb'], deep: '#1f3a2a', lawn: ['#9cc983', '#74ab62'], far: '#8fb79a' },
      b: { sky: ['#93cbd6', '#e2edcb', '#fbe5ae'], deep: '#2c3a1e', lawn: ['#b3cc78', '#86a955'], far: '#9db38a' },
      c: { sky: ['#b5c8c3', '#dde6d7', '#f1edd9'], deep: '#26352e', lawn: ['#93b98a', '#6f9e73'], far: '#93aaa0' },
      elite: { sky: ['#7dafb9', '#e4c8bf', '#f8dab0'], deep: '#33263a', lawn: ['#8fb98a', '#5f9a72'], far: '#a39aa8' },
      boss: { sky: ['#5c7ca8', '#ee9e72', '#fbe7b2'], deep: '#3a1f24', lawn: ['#a9c27a', '#7a9c58'], far: '#b08a7a' } },
    4: { a: { sky: ['#6b67a6', '#c38eb0', '#f6c8a6', '#fbe9c8'], sea: ['#f2d9c4', '#a9d9d2', '#d6f0e8'], deep: '#1d3440', sun: [700, 400, '#f7b07a'] },
      b: { sky: ['#9fc3de', '#dce8ee', '#fbf2da'], sea: ['#f3efd8', '#b9e0de', '#e2f3ee'], deep: '#21404a', sun: [1250, 400, '#fff0b8'] },
      c: { sky: ['#2c3656', '#665876', '#c67e68'], sea: ['#c98a72', '#5f9098', '#a8cccb'], deep: '#1a1c2e', sun: null },
      elite: { sky: ['#8d9db0', '#c8d2d8', '#eef0e8'], sea: ['#e6ebe4', '#aecbcf', '#dcebe8'], deep: '#26343c', sun: null },
      boss: { sky: ['#e8a64e', '#f8d894', '#fff2cc'], sea: ['#fbe6b0', '#b6dccb', '#e3f2e2'], deep: '#3a2a1c', sun: [960, 400, '#fff6d8'] } },
    5: { a: { sky: ['#e5b34a', '#f2d284', '#fbeec2'], deep: '#3f2a14', c0: '#f6ebc6', c1: '#e7cf86', far: '#f0d48e' },
      b: { sky: ['#8cbccd', '#e6e1b2', '#f8eaba'], deep: '#2f3a3a', c0: '#f5eccd', c1: '#dfd09a', far: '#e9dcae' },
      c: { sky: ['#8a6634', '#b8904a', '#e3c47c'], deep: '#2e1e12', c0: '#f1e2b8', c1: '#d4b46c', far: '#c9a25c' },
      elite: { sky: ['#4a3836', '#7a5740', '#c2935a'], deep: '#1f1516', c0: '#eedcae', c1: '#c9a560', far: '#9a7448' },
      boss: { sky: ['#4c2026', '#8c3c30', '#dc9e50'], deep: '#240e14', c0: '#f0dcb0', c1: '#cf9c5c', far: '#b05c3c' } },
    6: { a: { sky: ['#cfc3a8', '#e9dfc6', '#f8f1dc'], deep: '#3a3228' },
      b: { sky: ['#d9d6cf', '#ecebe4', '#f8f7f0'], deep: '#33333a' },
      c: { sky: ['#bcc1c8', '#dee0e1', '#f2f1ec'], deep: '#2b3038' },
      elite: { sky: ['#b99a98', '#e3cec4', '#f6ead8'], deep: '#3a2226' },
      boss: { sky: ['#2c2832', '#5c5762', '#bcb4aa'], deep: '#17141d' } },
  };
  const HORIZON = { 1: 598, 2: 700, 3: 640, 4: 400, 5: 640, 6: 640 };

  // ---------- les six lieux : tout sauf le décor propre au combat
  const PLACE = {
    // I · L'Échelle : les blés du premier barreau, sur une page lignée
    1: (x, r, s, m) => {
      sky(x, 606, m.sky);
      if (m.sun) { P.lueur(x, m.sun[0], m.sun[1], 620, s === 'c' || s === 'boss' ? '255,150,90' : '255,226,150', 0.5, 0.8); x.save(); x.globalAlpha = s === 'b' ? 0.9 : 1; K.blob(x, r, m.sun[0], m.sun[1], s === 'boss' ? 120 : 74, s === 'boss' ? 120 : 74, m.sun[2], s === 'boss' ? 0 : 5); x.restore(); }
      if (s === 'boss') for (let k = 0; k < 11; k++) { const a = -Math.PI * (0.06 + k * 0.088); x.save(); x.globalAlpha = 0.13; P.poly(x, [[960, 600], [960 + Math.cos(a - 0.028) * 1500, 600 + Math.sin(a - 0.028) * 1500], [960 + Math.cos(a + 0.028) * 1500, 600 + Math.sin(a + 0.028) * 1500]], '#ffe2a8'); x.restore(); }
      // la page lignée : à peine, comme un souvenir du cahier
      for (let y = 118; y < 590; y += 54) line(x, r, [[0, y], [W, y]], 2, '#2b4f8f', 0.1, 0.5);
      line(x, r, [[150, 64], [150, 600]], 2.5, RED, 0.22, 0.5);
      const cl = s === 'boss' ? '#cdb4c0' : s === 'elite' ? '#f3f0df' : '#fbf0d6';
      [[330, 250, 300, 50], [1240, 190, 360, 58], [1730, 330, 250, 42], [800, 150, 200, 34]].forEach((q, i) => { if (s === 'elite' && i % 2) return; P.nuage(x, r, q[0], q[1], q[2], q[3], cl, 3.5); });
      P.collines(x, r, 566, 70, [0.5, 0.9, 0.4, 0.2, 0.7, 0.5, 1, 0.6, 0.3], mix(m.sky[1], '#5f7f9a', 0.45), mix(m.sky[2], '#8fa58a', 0.4), 3, 630);
      P.collines(x, r, 586, 40, [0.9, 0.4, 0.7, 0.2, 0.1, 0.6, 0.3, 0.8, 0.5], '#b9a85c', '#d9bf6a', 3.5, 640);
      // le champ : des rangs qui fuient, de plus en plus serrés vers l'horizon
      P.forme(x, r, [[-10, 600], [480, 594], [960, 600], [1440, 592], [1930, 598], [1930, 716], [-10, 716]], '#f1d27a', '#d8a63c', 4);
      x.save(); x.beginPath(); x.rect(0, 600, W, 108); x.clip();
      for (let i = -24; i <= 44; i++) { x.globalAlpha = 0.32; K.line(x, r, [[960 + i * 22, 600], [960 + i * 58, 712]], 1.6, '#9a6a1c', 1.5); }
      for (let d = 0; d < 5; d++) { const y = 606 + d * 21, n = 150 - d * 14, h = 7 + d * 4.5; for (let i = 0; i < n; i++) { const sx = r() * W, sy = y + r() * 16; x.globalAlpha = 0.55 + d * 0.08; K.line(x, r, [[sx, sy], [sx + 1.5, sy - h]], 1 + d * 0.22, '#7a5418', 0.4); x.fillStyle = i % 3 ? '#b8811f' : '#fbe7a4'; x.beginPath(); x.ellipse(sx + 2, sy - h - 2 - d * 0.6, 1.6 + d * 0.5, 4 + d * 1.2, 0.15, 0, TAU); x.fill(); } }
      x.restore();
      // le sol où l'on se bat : un chemin de paille claire
      fill(x, 706, H, ['#f6eac2', '#f0dfa8', '#dcc078', '#b98f48']);
      for (let i = 0; i < 150; i++) { const sx = r() * W, sy = 716 + r() * 330, l = 6 + r() * 14; line(x, r, [[sx, sy], [sx + l, sy - 2 + r() * 4]], 1.4, '#a8802c', 0.22 + r() * 0.2, 0.4); }
      line(x, r, [[-10, 706], [420, 702], [900, 707], [1400, 701], [1930, 705]], 4, INK, 0.8, 2);
      return { hy: 706 };
    },
    // II · Le Firmament : l'intérieur de la coupole, des étoiles clouées
    2: (x, r, s, m) => {
      fill(x, 0, 704, m.wall);
      const dome = px => 96 + 0.00012 * (px - 960) * (px - 960);
      // les côtes de la coupole, qui montent vers la clef
      for (let k = -7; k <= 7; k++) { if (!k) continue; const bx = 960 + k * 150; const pts = []; for (let t = 0; t <= 10; t++) { const u = t / 10; pts.push([bx + (960 - bx) * u * u * 0.82, 700 - 640 * u]); } line(x, r, pts, 2.2, '#0c1230', 0.16, 1); }
      for (let k = 1; k <= 3; k++) { const pts = []; for (let px = -20; px <= 1940; px += 80) pts.push([px, dome(px) + k * 150 + 0.00004 * k * (px - 960) * (px - 960)]); line(x, r, pts, 2, '#0c1230', 0.12, 1); }
      P.lueur(x, 960, 420, 900, m.glow, 0.2, 0.7);
      // les étoiles : des clous à tête dorée, leur petite ombre
      const rs = K.rnd(771 + s.length * 13);
      for (let i = 0; i < 70; i++) { const sx = rs() * W, sy = dome(sx) + 26 + rs() * 430, k = 0.6 + rs() * 1.1; x.save(); x.globalAlpha = 0.25; x.fillStyle = '#060a1c'; x.beginPath(); x.arc(sx + 3, sy + 5, 4 * k, 0, TAU); x.fill(); x.restore(); K.blob(x, r, sx, sy, 4.2 * k, 4.2 * k, i % 5 ? '#f6eed6' : YELLOW, 1.6); if (i % 4 === 0) { line(x, r, [[sx - 11 * k, sy], [sx + 11 * k, sy]], 1.4, '#f6eed6', 0.7, 0.3); line(x, r, [[sx, sy - 11 * k], [sx, sy + 11 * k]], 1.4, '#f6eed6', 0.7, 0.3); } }
      // le bord de la coupole
      { const pts = []; for (let px = -20; px <= 1940; px += 80) pts.push([px, dome(px)]); x.save(); K.wobblyPath(x, [[-20, 60]].concat(pts, [[1940, 60]]), r, 1.5, true); x.fillStyle = mix(m.wall[0], '#05060f', 0.55); x.fill(); x.restore(); line(x, r, pts, 6, INK, 0.9, 2); line(x, r, pts.map(q => [q[0], q[1] + 16]), 2.5, YELLOW, 0.5, 1.5); for (let px = 30; px <= 1890; px += 100) K.blob(x, r, px, dome(px) + 32, 4.5, 4.5, YELLOW, 1.5); }
      // la brume au pied du mur, puis le plancher clair de la scène
      P.brume(x, 520, 704, P.tri(mix(m.wall[2], '#ffffff', 0.45)), 0, 0.55);
      P.plancher(x, r, 700, H, 960, { c0: mix(m.wall[2], '#ffffff', 0.62), c1: '#eef0ef', n: 18, airA: 0.12, air: P.tri(m.wall[1]) });
      return { hy: 700 };
    },
    // III · Le Jardin : trop bien tenu
    3: (x, r, s, m) => {
      sky(x, 650, m.sky);
      P.lueur(x, s === 'boss' ? 960 : 1480, s === 'boss' ? 610 : 300, 700, s === 'boss' ? '255,170,110' : '255,244,200', 0.5, 0.8);
      [[260, 210, 320, 52], [1100, 160, 300, 46], [1640, 260, 340, 56]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#fbf6e4', 3.5, { ventre: P.tri(m.sky[0]), ventreA: 0.35 }));
      // le fond du jardin : une rangée d'arbres ronds, tous pareils, dans la brume ; puis la haie
      for (let i = 0; i < 26; i++) { const tx = -30 + i * 80 + (i % 2) * 8, th = 150 + (i % 3) * 14; x.save(); x.globalAlpha = 0.9; K.blob(x, r, tx, 600 - th * 0.55, th * 0.42, th * 0.46, mix(m.far, m.sky[1], 0.25), 2.5); x.restore(); line(x, r, [[tx, 640], [tx, 600 - th * 0.2]], 4, mix(m.far, '#3a3a2a', 0.5), 0.6, 0.6); }
      P.brume(x, 440, 640, P.tri(m.sky[2]), 0, 0.5);
      P.forme(x, r, [[-10, 596], [W + 10, 592], [W + 10, 650], [-10, 650]], mix(m.lawn[1], '#2f5a3a', 0.45), mix(m.lawn[1], '#2f5a3a', 0.25), 4);
      for (let px = 14; px < W; px += 22) line(x, r, [[px, 598 + (px % 5)], [px + 4, 612 + (px % 7)]], 1.6, '#1f3a2a', 0.3, 0.4);
      // la pelouse tondue en bandes, puis l'allée de gravier clair
      fill(x, 640, 712, m.lawn);
      x.save(); x.beginPath(); x.rect(0, 640, W, 70); x.clip(); for (let i = -30; i <= 30; i++) { if (i % 2) continue; x.globalAlpha = 0.13; P.poly(x, [[960 + i * 40, 640], [960 + (i + 1) * 40, 640], [960 + (i + 1) * 74, 712], [960 + i * 74, 712]], '#f6ffd8'); } x.restore();
      P.herbe(x, r, 0, 690, W, 708, 130, '#2f5a3a', 11);
      fill(x, 706, H, ['#f4edd4', '#ece2c2', '#d6c79c', '#a9a070']);
      dots(x, r, 900, 0, 712, W, H, '#8a7a52', 0.35, 1.6); dots(x, r, 400, 0, 712, W, H, '#ffffff', 0.5, 1.5);
      line(x, r, [[-10, 706], [640, 703], [1280, 707], [1930, 704]], 4, INK, 0.8, 2);
      return { hy: 706 };
    },
    // IV · La Mer de Verre : une vitre à perte de vue
    4: (x, r, s, m) => {
      sky(x, 404, m.sky);
      if (m.sun) { P.lueur(x, m.sun[0], m.sun[1], 560, s === 'boss' ? '255,240,190' : '255,190,140', 0.6, 0.7); x.save(); x.beginPath(); x.rect(0, 0, W, 402); x.clip(); K.blob(x, r, m.sun[0], m.sun[1] + 6, 96, 96, m.sun[2], 5); x.restore(); }
      [[300, 170, 380, 40], [1500, 120, 420, 44], [1040, 250, 260, 30]].forEach(q => { x.save(); x.globalAlpha = 0.85; P.nuage(x, r, q[0], q[1], q[2], q[3], mix(m.sky[m.sky.length - 1], '#ffffff', 0.5), 3, { n: 6 }); x.restore(); });
      // la mer : du verre, plus clair vers nous ; des reflets couchés
      fill(x, 400, 712, m.sea);
      if (m.sun) { x.save(); x.globalCompositeOperation = 'screen'; const g = x.createLinearGradient(0, 400, 0, 700); g.addColorStop(0, 'rgba(255,236,190,0.6)'); g.addColorStop(1, 'rgba(255,236,190,0)'); x.fillStyle = g; P.poly(x, [[m.sun[0] - 70, 400], [m.sun[0] + 70, 400], [m.sun[0] + 230, 704], [m.sun[0] - 230, 704]], g); x.restore(); }
      const rs = K.rnd(431 + s.length);
      for (let k = 0; k < 9; k++) { const y = 416 + Math.pow(k / 8, 1.5) * 270; line(x, r, [[0, y], [960, y + 2], [W, y]], 1.4 + k * 0.25, '#2b4f8f', 0.1 + k * 0.012, 1); for (let j = 0; j < 7; j++) { const px = rs() * W, l = 30 + rs() * (40 + k * 16); line(x, r, [[px, y - 5 - k * 0.5], [px + l, y - 5 - k * 0.5]], 2 + k * 0.3, '#ffffff', 0.65, 0.4); } }
      line(x, r, [[0, 402], [960, 398], [W, 402]], 3.5, INK, 0.7, 1.5);
      if (s === 'c') [[420, 560, 1.2], [760, 640, 1.6], [1500, 590, 1.3], [1180, 500, 0.8], [200, 660, 1.5], [1760, 670, 1.7]].forEach(e => { P.lueur(x, e[0], e[1], 150 * e[2], '255,90,50', 0.55, 0.4); });
      // la glace sous nos pieds
      fill(x, 706, H, ['#eef6f2', '#dcebe8', '#b5d0d2', '#7fa5ad']);
      for (let i = 0; i < 26; i++) { const px = rs() * W, py = 720 + rs() * 330, l = 60 + rs() * 200; line(x, r, [[px, py], [px + l, py + 3]], 2.5, '#ffffff', 0.6, 0.6); }
      for (let i = 0; i < 9; i++) { let cx = rs() * W, cy = 730 + rs() * 250; const pts = [[cx, cy]]; for (let k = 0; k < 4; k++) { cx += 30 + rs() * 50; cy += (rs() - 0.5) * 26; pts.push([cx, cy]); } line(x, r, pts, 1.6, '#3f6f7a', 0.35, 1); }
      line(x, r, [[-10, 706], [640, 704], [1280, 707], [1930, 705]], 3, '#3f6f7a', 0.55, 1.5);
      return { hy: 706 };
    },
    // V · La Douane du Paradis : or pâle, guichets, registres
    5: (x, r, s, m) => {
      sky(x, 650, m.sky);
      const inside = s === 'c' || s === 'elite' || s === 'boss';
      if (!inside) {
        P.lueur(x, 960, 560, 900, '255,236,170', 0.5, 0.6);
        // la ville d'or au loin : des tours pâles dans la poussière
        const rs = K.rnd(905 + s.length);
        for (let i = 0; i < 30; i++) { const bx = -20 + i * 68 + rs() * 16, bw = 44 + rs() * 30, bh = 90 + rs() * 220 * (0.4 + 0.6 * Math.abs(Math.sin(i * 0.9))); x.save(); x.globalAlpha = 0.75; K.shape(x, r, [[bx, 644], [bx, 644 - bh], [bx + bw * 0.5, 644 - bh - (i % 3 ? 0 : 26)], [bx + bw, 644 - bh], [bx + bw, 644]], mix(m.far, m.sky[2], 0.35), 2); x.restore(); for (let wy = 644 - bh + 16; wy < 628; wy += 26) for (let wx = bx + 9; wx < bx + bw - 10; wx += 16) { x.save(); x.globalAlpha = 0.28; x.fillStyle = '#8a5a1c'; x.fillRect(wx, wy, 6, 10); x.restore(); } }
        P.brume(x, 380, 644, P.tri(m.sky[2]), 0, 0.6);
      } else {
        // dedans : un mur de registres dans la pénombre dorée, deux hautes fenêtres
        P.mur(x, r, 0, 60, W, 644, { c0: m.sky[0], c1: m.sky[1], bh: 62, bw: 150, dens: 0.22, traits: 0.5, clair: '#ffe6b0', sombre: '#1a0e0a', fissures: 0 });
        [[300, 0], [1620, 0]].forEach(q => { const pts = P.archePts(q[0], 600, 190, 430, true); x.save(); K.wobblyPath(x, pts, r, 1.5, true); x.fillStyle = mix(m.sky[2], '#fff6d8', 0.6); x.fill(); x.restore(); K.shape(x, r, pts, null, 5); line(x, r, [[q[0], 172], [q[0], 600]], 4, INK, 0.8, 1); line(x, r, [[q[0] - 95, 400], [q[0] + 95, 400]], 4, INK, 0.8, 1); P.rayon(x, [[q[0] - 95, 200], [q[0] + 95, 200], [q[0] + (q[0] < 960 ? 520 : -140), 1000], [q[0] + (q[0] < 960 ? 140 : -520), 1000]], '255,226,160', 0.2, 30); });
        P.brume(x, 420, 644, P.tri(m.sky[2]), 0, 0.4);
      }
      // la grande place dallée
      P.dallage(x, r, 640, H, 960, { c0: m.c0, c1: m.c1, n: 18, rows: 7, joints: 0.3, airA: 0.22, air: P.tri(mix(m.sky[1], '#ffffff', 0.3)), vy: 330, large: 3400 });
      fill(x, 700, 880, ['rgba(250,243,220,0.55)', 'rgba(250,243,220,0)']);
      return { hy: 640 };
    },
    // VI · Salem : presque plus rien sur la page
    6: (x, r, s, m) => {
      sky(x, 650, m.sky);
      fill(x, 640, H, [mix(m.sky[2], '#ffffff', 0.4), mix(m.sky[2], '#ffffff', 0.15), mix(m.sky[1], '#b8ae98', 0.4), mix(m.sky[0], '#6a6258', 0.5)]);
      // la lumière vient du point de fuite ; tout le reste n'est que traits de construction
      P.lueur(x, 1000, 300, s === 'boss' ? 760 : 900, s === 'boss' ? '255,240,210' : '255,255,245', s === 'boss' ? 0.75 : 0.5, 0.8);
      const dash = (pts, a, lw) => { x.save(); x.globalAlpha = a; x.strokeStyle = '#45424d'; x.lineWidth = lw || 1.6; x.setLineDash([16, 10]); x.beginPath(); pts.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.stroke(); x.restore(); };
      for (let k = -6; k <= 6; k++) dash([[1000, 300], [1000 + k * 330, 1090]], 0.3);
      for (let k = -5; k <= 5; k++) dash([[1000, 300], [1000 + k * 520, 60]], 0.16);
      [660, 700, 760, 850, 980].forEach((y, i) => dash([[0, y], [W, y]], 0.18 + i * 0.03));
      dash([[0, 640], [W, 640]], 0.55, 2.2);
      // des coups de gomme, des pelures
      const rs = K.rnd(615 + s.length);
      for (let i = 0; i < 7; i++) { const gx = 200 + rs() * 1500, gy = 130 + rs() * 420; x.save(); x.globalAlpha = 0.5; x.filter = 'blur(10px)'; x.translate(gx, gy); x.rotate(-0.3 + rs() * 0.6); x.fillStyle = '#ffffff'; x.fillRect(-90 - rs() * 80, -12, 180 + rs() * 160, 24 + rs() * 14); x.restore(); }
      for (let i = 0; i < 40; i++) { const gx = rs() * W, gy = 720 + rs() * 320; line(x, r, [[gx, gy], [gx + 6 + rs() * 8, gy + 2]], 2.5, i % 3 ? '#d9cfc0' : '#b8aea0', 0.7, 0.8); }
      if (s !== 'b') { x.save(); x.globalAlpha = 0.5; K.hatch(x, r, 40, 120, 500, 620, 46, 90, 1.2); K.hatch(x, r, 1500, 140, 1890, 600, 40, 80, 1.2); x.restore(); }
      return { hy: 640 };
    },
  };

  // ---------- la feuille claire sous la colonne des autres joueurs (la même que dans les lieux des événements, un peu plus large)
  function fiche(x, r) {
    const x0 = -16, y0 = 70, x1 = 524, y1 = 284;
    x.save(); x.globalAlpha = 0.45; x.filter = 'blur(12px)'; x.fillStyle = '#0e0a18'; x.fillRect(12 + 8, y0 + 14, x1 - 12, y1 - y0); x.restore();
    const g = x.createRadialGradient(260, 176, 60, 260, 176, 420); g.addColorStop(0, '#f5ecd6'); g.addColorStop(1, '#e6dabd');
    K.shape(x, r, [[x0, y0 + 2], [x1, y0], [x1 - 2, y1], [x0 + 2, y1 - 2]], g, 5);
    [[52, y0 + 2, -0.6], [x1 - 40, y0, 0.6]].forEach(t => { x.save(); x.translate(t[0], t[1]); x.rotate(t[2]); x.globalAlpha = 0.85; K.shape(x, r, [[-34, -12], [34, -12], [34, 12], [-34, 12]], '#d9cfae', 3); x.restore(); });
  }

  // ---------- un fond : le lieu, le décor du combat, la lumière, la feuille, le bas assombri, la matière
  function paintIn(x, ch, slot, motif, extra, noFiche) {
    const m = MOOD[ch][slot] || MOOD[ch].a, r = K.rnd(9001 + ch * 131 + slot.length * 17 + slot.charCodeAt(0));
    x.fillStyle = '#efe6cf'; x.fillRect(0, 0, W, H);
    const info = PLACE[ch](x, r, slot, m);
    // le décor du combat : son ombre d'abord (il est debout dans le lieu), puis lui
    if (motif) {
      // La note en marge prend la couleur qui se lit sur CE fond, là où elle est écrite : rouge sur un ciel clair, crème sur la nuit du
      // Firmament ou le mur rouge de la Douane (capture du 12 décembre : « il n'est pas… » en rouge sur le mur rouge ne se lisait pas).
      window.__noteCol = (nx, ny) => {
        const d = x.getImageData(Math.max(0, Math.min(W - 240, Math.round(nx))), Math.max(0, Math.min(H - 30, Math.round(ny) - 24)), 240, 30).data;
        let R = 0, G = 0, B = 0, n = d.length / 4; for (let i = 0; i < d.length; i += 4) { R += d[i]; G += d[i + 1]; B += d[i + 2]; } R /= n; G /= n; B /= n;
        const lum = 0.299 * R + 0.587 * G + 0.114 * B;
        return lum < 150 || (R - (G + B) / 2 > 45 && lum < 190) ? '#f6ecd0' : RED;
      };
      const layer = mk(W, H, c => { window.__boost = ch === 2 ? 1.9 : 1.7; U.fightMotif(c, motif, 0.2, 0); });
      window.__noteCol = null;
      x.save(); x.globalAlpha = ch === 2 ? 0.35 : 0.22; x.filter = 'blur(7px)'; const sh = mk(W, H, c => { c.drawImage(layer, 0, 0); c.globalCompositeOperation = 'source-in'; c.fillStyle = m.deep; c.fillRect(0, 0, W, H); }); x.drawImage(sh, 10, 12); x.restore();
      x.drawImage(layer, 0, 0);
    }
    if (extra) extra(x, r, m);
    // l'œil du milieu, sur la ligne du sol
    x.save(); x.fillStyle = mix(m.deep, '#ffffff', 0.86); x.globalAlpha = 0.9; x.beginPath(); x.ellipse(960, 702, 60, 20, 0, 0, TAU); x.fill(); x.restore();
    K.almond(x, r, 960, 702, 34, 19, RED, 0, 1, 1);
    // la lumière : le lieu respire autour du milieu de la scène, les coins se ferment
    P.vignette(x, 0.38, 960, 470, 760, 1500, P.tri(m.deep));
    // le bas : la table où l'on pose sa main
    { const g = x.createLinearGradient(0, 850, 0, H); g.addColorStop(0, P.rgba(P.tri(m.deep), 0)); g.addColorStop(0.45, P.rgba(P.tri(m.deep), 0.5)); g.addColorStop(1, P.rgba(P.tri(m.deep), 0.86)); x.fillStyle = g; x.fillRect(0, 850, W, H - 850); }
    // le haut, sous le bandeau : une ombre fine
    { const g = x.createLinearGradient(0, 56, 0, 130); g.addColorStop(0, P.rgba(P.tri(m.deep), 0.4)); g.addColorStop(1, P.rgba(P.tri(m.deep), 0)); x.fillStyle = g; x.fillRect(0, 56, W, 80); }
    // le sol sous les cartes (noms, états en rouge, dégâts annoncés) : s'il est trop sombre pour l'encre rouge, on l'éclaircit
    // (capture du 12 décembre : « Pleine lune » en rouge sur le plancher gris-bleu du Firmament ne se lisait pas)
    { const d = x.getImageData(200, 728, 1520, 60).data; let L = 0; for (let i = 0; i < d.length; i += 16) L += 0.299 * d[i] + 0.587 * d[i + 1] + 0.114 * d[i + 2]; L /= d.length / 16;
      if (L < 188) { const a = Math.min(0.5, (188 - L) / 90), g = x.createLinearGradient(0, 700, 0, 870); g.addColorStop(0, 'rgba(246,240,226,0)'); g.addColorStop(0.14, 'rgba(246,240,226,' + a + ')'); g.addColorStop(0.62, 'rgba(246,240,226,' + a + ')'); g.addColorStop(1, 'rgba(246,240,226,0)'); x.fillStyle = g; x.fillRect(0, 700, W, 170); } }
    // la feuille des autres joueurs : pas au dernier combat ni à la Révélation, où la colonne n'est pas affichée (un papier vide)
    if (!noFiche) fiche(x, K.rnd(77));
    P.matiere(x, { pigment: 0.3, grain: 0.7, seed: 11 + ch });
    return info;
  }

  // les trois combats hors des lieux : la Main de Dieu, le possédé révélé, Melchisédech joué par le possédé
  const SPECIAL = {
    // la carte du chemin vue de tout près : la feuille, les cases, les pions renversés
    main: x => paintIn(x, 6, 'a', null, (c, r, m) => {
      const g = c.createLinearGradient(0, 64, 0, 700); g.addColorStop(0, 'rgba(120,96,60,0.28)'); g.addColorStop(1, 'rgba(120,96,60,0)'); c.fillStyle = g; c.fillRect(0, 64, W, 640);
      for (let i = 0; i < 6; i++) for (let j = 0; j < 3; j++) { const px = 560 + i * 150 + (j % 2) * 30, py = 150 + j * 150; c.save(); c.translate(px, py); c.rotate(-0.04 + ((i * 7 + j * 3) % 5) * 0.02); c.globalAlpha = 0.85; K.shape(c, r, [[-58, -58], [58, -58], [58, 58], [-58, 58]], (i + j) % 3 ? '#3f4a5a' : '#f1e7cf', 4); if ((i + j) % 3) K.shape(c, r, [[0, -18], [18, 0], [0, 18], [-18, 0]], '#56637a', 0); c.restore(); }
      c.save(); c.globalAlpha = 0.9; K.line(c, r, [[600, 520], [760, 430], [930, 470], [1100, 330], [1300, 380]], 7, RED, 3); c.restore();
      [[840, 610, 1.2], [1090, 590, -1.3], [1000, 640, 0.4]].forEach(q => { c.save(); c.translate(q[0], q[1]); c.rotate(q[2]); K.shape(c, r, [[-9, 0], [9, 0], [14, 46], [-14, 46]], RED, 4); K.blob(c, r, 0, -10, 15, 15, RED, 4); c.restore(); });
    }),
    // la Révélation : l'éclipse, le Paradis en rouge
    revelation: x => paintIn(x, 1, 'boss', null, (c, r, m) => {
      c.save(); c.globalCompositeOperation = 'multiply'; c.fillStyle = '#c2553f'; c.globalAlpha = 0.55; c.fillRect(0, 0, W, 706); c.restore();
      P.lueur(c, 960, 330, 620, '255,120,70', 0.7); for (let k = 0; k < 24; k++) { const a = TAU * k / 24; c.save(); c.globalAlpha = 0.5; K.line(c, r, [[960 + Math.cos(a) * 150, 330 + Math.sin(a) * 150], [960 + Math.cos(a) * (k % 2 ? 210 : 250), 330 + Math.sin(a) * (k % 2 ? 210 : 250)]], 4, k % 2 ? YELLOW : RED, 2); c.restore(); }
      K.blob(c, r, 960, 330, 132, 132, '#17141d', 6); c.save(); c.globalAlpha = 0.9; K.almond(c, r, 960, 330, 74, 42, RED, 0, 1, 1); c.restore();
    }, true),
    // le dernier combat : la salle du Trône, le rideau rouge, le siège vide
    final: x => paintIn(x, 6, 'boss', 'ch6_boss', (c, r, m) => {
      [[0, 300, 1], [W, 1620, -1]].forEach(q => P.rideau(c, r, q[0], q[1], 64, 660, { c0: '#8a281d', c1: '#c2412b' }));
      P.rayon(c, [[820, 64], [1180, 64], [1480, 706], [520, 706]], '255,236,190', 0.28, 40);
    }, true),
  };

  const ids = []; for (let ch = 1; ch <= 6; ch++) ['a', 'b', 'c', 'elite', 'boss'].forEach(s => ids.push('ch' + ch + '_' + s)); ids.push('main', 'revelation', 'final');
  function paint(id) {
    return mk(W, H, x => { const m = /^ch(\d)_(\w+)$/.exec(id); if (m) paintIn(x, +m[1], m[2], id); else SPECIAL[id](x); });
  }
  // une maquette : le fond, des silhouettes de cartes là où le jeu les pose, le bandeau, de quoi juger la lisibilité
  function mock(id) {
    return mk(W, H, x => {
      x.drawImage(paint(id), 0, 0); const r = K.rnd(5);
      x.fillStyle = '#1d1a23'; x.fillRect(0, 0, W, 64);
      [[137, 572, 160, 250], [325, 572, 160, 250], [513, 572, 160, 250], [746, 510, 232, 366]].forEach(q => { x.save(); x.globalAlpha = 0.35; x.filter = 'blur(8px)'; x.fillStyle = '#000'; x.fillRect(q[0] - q[2] / 2 + 8, q[1] - q[3] / 2 + 12, q[2], q[3]); x.restore(); K.shape(x, r, [[q[0] - q[2] / 2, q[1] - q[3] / 2], [q[0] + q[2] / 2, q[1] - q[3] / 2], [q[0] + q[2] / 2, q[1] + q[3] / 2], [q[0] - q[2] / 2, q[1] + q[3] / 2]], '#efe4c8', 6); });
      [1276, 1510, 1744].forEach(cx => { x.save(); x.globalAlpha = 0.35; x.filter = 'blur(8px)'; x.fillStyle = '#000'; x.fillRect(cx - 102 + 8, 366 + 12, 204, 322); x.restore(); K.shape(x, r, [[cx - 102, 366], [cx + 102, 366], [cx + 102, 688], [cx - 102, 688]], '#efe4c8', 6); K.shape(x, r, [[cx - 66, 252], [cx + 66, 252], [cx + 66, 326], [cx + 12, 326], [cx, 344], [cx - 12, 326], [cx - 66, 326]], '#efe4c8', 5);
        x.fillStyle = '#15131a'; x.font = 'bold 17px Georgia'; x.textAlign = 'center'; x.fillText('VOTRE IMAGE', cx, 744); x.fillStyle = '#c2412b'; x.font = '15px Georgia'; x.fillText('Seul Le Rat le blesse pleinement', cx, 764); x.font = 'bold 11px Georgia'; x.fillText('ENTAILLE', cx, 836); x.fillStyle = '#8f2a1e'; x.fillRect(cx - 82, 706, 164, 16); });
      x.fillStyle = '#15131a'; x.font = '19px Georgia'; x.textAlign = 'left'; ['59/80', '35/92', '7/66'].forEach((t, i) => { x.fillText(t, 180, 106 + i * 66); x.fillStyle = '#8f2a1e'; x.fillRect(66, 94 + i * 66, 104, 10); x.fillStyle = '#15131a'; });
      for (let i = 0; i < 8; i++) { x.save(); x.translate(300 + i * 175, 1010 - Math.sin(i / 7 * Math.PI) * 60); x.rotate((i - 3.5) * 0.03); K.shape(x, r, [[-80, -90], [80, -90], [80, 160], [-80, 160]], '#efe4c8', 6); x.restore(); }
    });
  }
  // une planche de contrôle : les fonds d'un lieu côte à côte, en petit, avec les silhouettes
  function sheet(list) {
    const cols = list.length > 3 ? 3 : list.length, rows = Math.ceil(list.length / cols);
    return mk(cols * 960, rows * 540, x => list.forEach((id, i) => { x.drawImage(mock(id), (i % cols) * 960, Math.floor(i / cols) * 540, 960, 540); x.fillStyle = '#fff'; x.font = 'bold 22px Georgia'; x.fillText(id, (i % cols) * 960 + 14, Math.floor(i / cols) * 540 + 26); }));
  }
  // les deux grains de la vie du fond (BackdropLife.cs) : un point doux, un éclat à quatre branches ; blancs, teintés par le jeu
  const pieces = {
    fond_grain: () => mk(32, 32, x => { const g = x.createRadialGradient(16, 16, 0, 16, 16, 16); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.45, 'rgba(255,255,255,0.75)'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, 32, 32); }),
    fond_eclat: () => mk(64, 64, x => { const g = x.createRadialGradient(32, 32, 0, 32, 32, 14); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = g; x.fillRect(0, 0, 64, 64);
      x.fillStyle = '#ffffff'; [[30, 2], [2, 30]].forEach((q, i) => { x.beginPath(); if (i) { x.moveTo(1, 32); x.quadraticCurveTo(30, 30, 32, 29); x.quadraticCurveTo(34, 30, 63, 32); x.quadraticCurveTo(34, 34, 32, 35); x.quadraticCurveTo(30, 34, 1, 32); } else { x.moveTo(32, 1); x.quadraticCurveTo(34, 30, 35, 32); x.quadraticCurveTo(34, 34, 32, 63); x.quadraticCurveTo(30, 34, 29, 32); x.quadraticCurveTo(30, 30, 32, 1); } x.fill(); }); }),
  };
  // ---------- l'écran de démarrage : le petit matin sur les blés, l'œil en guise de soleil. Seulement la peinture : l'échelle, l'œil,
  // l'enseigne et l'étiquette de l'ancien fond (traits d'encre) sont reposés dessus par outils/titre.py. Tout le côté gauche reste clair
  // et calme : le titre et le menu s'y écrivent à l'encre.
  function titre() {
    return mk(W, H, x => {
      const r = K.rnd(4107), HY = 902;
      sky(x, HY + 6, ['#6fb2bd', '#a9d3cb', '#e3ecd0', '#f8ecc4', '#fbdc9e']);
      // les dernières étoiles, tout en haut
      const rs = K.rnd(88); for (let i = 0; i < 46; i++) { const sx = rs() * W, sy = 70 + rs() * 170, k = 0.5 + rs(); x.save(); x.globalAlpha = 0.5 * (1 - sy / 260); x.fillStyle = '#fffbe8'; x.beginPath(); x.arc(sx, sy, 1.6 * k, 0, TAU); x.fill(); x.restore(); }
      // l'œil est le soleil : sa lueur, ses rayons larges et doux
      P.lueur(x, 1470, 214, 900, '255,232,160', 0.75, 1);
      for (let k = 0; k < 14; k++) { const a = TAU * k / 14 + 0.2; x.save(); x.globalAlpha = 0.1; P.poly(x, [[1470, 214], [1470 + Math.cos(a - 0.05) * 1700, 214 + Math.sin(a - 0.05) * 1700], [1470 + Math.cos(a + 0.05) * 1700, 214 + Math.sin(a + 0.05) * 1700]], '#fff3c4'); x.restore(); }
      // la page lignée, à peine
      for (let y = 150; y < 860; y += 62) line(x, r, [[0, y], [W, y]], 2, '#2b4f8f', 0.07, 0.5);
      // quelques nuages plats, loin du titre : en haut à droite et au ras de l'horizon
      [[1010, 150, 230, 34], [1800, 600, 220, 32], [1150, 660, 180, 26]].forEach(q => P.nuage(x, r, q[0], q[1], q[2], q[3], '#fdf4dc', 3.5));
      // les collines, basses à gauche (le menu s'écrit devant le ciel), plus hautes vers l'échelle
      P.collines(x, r, 890, 66, [0, 0, 0, 0, 0.05, 0.4, 0.8, 0.6, 0.9, 0.7], '#8fb7b4', '#b9cdb0', 3, 915);
      P.collines(x, r, 897, 36, [0, 0, 0, 0, 0.1, 0.8, 0.6, 1, 0.5, 0.8], '#c2b266', '#dcc474', 3, 915);
      // les blés au pied de l'échelle, de plus en plus clairsemés vers la gauche
      x.save(); for (let i = 0; i < 420; i++) { const u = Math.pow(rs(), 0.55), sx = 930 + u * 1010, hgt = 14 + rs() * 30 * (0.4 + 0.6 * u), sy = HY + 2; x.globalAlpha = 0.5 + 0.4 * rs(); K.line(x, r, [[sx, sy], [sx + 2, sy - hgt]], 1.4, '#7a5418', 0.4); x.fillStyle = i % 3 ? '#c08a22' : '#fbe7a4'; x.beginPath(); x.ellipse(sx + 3, sy - hgt - 4, 2.4, 6.5, 0.15, 0, TAU); x.fill(); } x.restore();
      // le sol : la paille claire, puis l'ombre du bas de la page
      fill(x, HY, H, ['#f3e2ae', '#e2c783', '#b98f48']);
      for (let i = 0; i < 90; i++) { const sx = rs() * W, sy = HY + 14 + rs() * 150, l = 6 + rs() * 14; line(x, r, [[sx, sy], [sx + l, sy - 2 + rs() * 4]], 1.4, '#8a6520', 0.2 + rs() * 0.2, 0.4); }
      P.vignette(x, 0.34, 900, 460, 820, 1500, P.tri('#3f2a14'));
      P.matiere(x, { pigment: 0.3, grain: 0.7, seed: 17 });
    });
  }
  window.FONDS = { ids, paint, mock, sheet, pieces, titre };
})();
