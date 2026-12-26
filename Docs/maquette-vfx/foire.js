// LA FÊTE FORAINE DU DIABLE (demandes de Loïc du 19 décembre : cinq mini-jeux à la première personne, « quand on est le chien, on voit les pattes
// du chien », tenue par le Diable, « un petit peu malsain »). Règles : Prototype/Rules/Flow/ArcanaGame.Fair.cs. Écran : Unity CombatScreen.Fair*.cs.
// Export des images : foirekit.js. Aperçus : foireshot.js. Repère : l'écran de 1920 x 1080 ; les pièces sont dessinées dans leur propre repère.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const NUIT = '#17131f', NUIT2 = '#241a2e', SANG = '#7d1f24', BRAISE = '#e8742c', BOIS = '#6b4a30', BOIS2 = '#3f2a22', OS = '#f3ead0', POURPRE = '#4a1f3d', LAITON = '#d9a531';
  const HEROS = ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'];
  const TAU = Math.PI * 2, lerp = (a, b, t) => a + (b - a) * t;
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const txt = L.txt;

  // ================================================================== les pattes de chaque héros, vues par ses propres yeux
  // Une patte qui monte du bas de l'écran et serre quelque chose en (x, y). dir : -1 elle vient de la gauche, 1 de la droite, 0 d'en bas.
  // s : échelle. Le bras descend jusqu'à y + len.
  function patte(c, r, hero, x, y, s, dir, len) {
    s = s || 1; len = len || 520; const bx = x + (dir || 0) * 150 * s, by = y + len;
    const arm = (col, w) => K.limb(c, r, [[bx, by], [lerp(bx, x, 0.5) + (dir || 0) * 22 * s, lerp(by, y, 0.5)], [x, y + 34 * s]], w * s, col);
    c.save();
    if (hero === 'rat') {
      arm(YELLOW, 54);
      // la manchette du bouffon, rouge et bleue, puis la main rose aux doigts fins
      K.shape(c, r, [[x - 44 * s, y + 96 * s], [x - 26 * s, y + 52 * s], [x, y + 88 * s], [x + 26 * s, y + 52 * s], [x + 44 * s, y + 96 * s], [x, y + 116 * s]], RED, 4);
      K.shape(c, r, [[x - 26 * s, y + 52 * s], [x, y + 88 * s], [x + 26 * s, y + 52 * s], [x, y + 40 * s]], BLUE, 3.5);
      K.blob(c, r, x, y + 10 * s, 44 * s, 40 * s, FLESH, 4.5);
      for (let i = 0; i < 4; i++) { const fx = x + (i - 1.5) * 22 * s; K.shape(c, r, [[fx - 10 * s, y + 4 * s], [fx - 9 * s, y - 34 * s], [fx, y - 44 * s], [fx + 9 * s, y - 34 * s], [fx + 10 * s, y + 4 * s]], FLESH, 3.5); K.line(c, r, [[fx, y - 44 * s], [fx, y - 54 * s]], 3 * s, INK, 0.5); }
    } else if (hero === 'crapaud') {
      arm(GREEN, 70);
      K.blob(c, r, x, y + 14 * s, 56 * s, 44 * s, GREEN, 5);
      // trois gros doigts palmés, le bout rond et clair
      for (let i = 0; i < 3; i++) { const fx = x + (i - 1) * 40 * s; K.shape(c, r, [[fx - 13 * s, y + 6 * s], [fx - 12 * s, y - 30 * s], [fx + 12 * s, y - 30 * s], [fx + 13 * s, y + 6 * s]], GREEN, 4); K.blob(c, r, fx, y - 38 * s, 19 * s, 17 * s, '#86b07c', 4); }
      for (let i = 0; i < 5; i++) K.blob(c, r, x - 26 * s + r() * 52 * s, y + 30 * s + r() * 40 * s, 5 * s, 5 * s, '#3a6142', 0);
    } else if (hero === 'hibou') {
      // l'aile sous la cape rouge : trois grandes plumes crème qui se referment comme des doigts
      K.limb(c, r, [[bx, by], [lerp(bx, x, 0.5) + (dir || 0) * 22 * s, lerp(by, y, 0.5)], [x, y + 60 * s]], 96 * s, RED);
      K.shape(c, r, [[x - 62 * s, y + 110 * s], [x - 40 * s, y + 66 * s], [x - 20 * s, y + 96 * s], [x, y + 62 * s], [x + 20 * s, y + 96 * s], [x + 40 * s, y + 66 * s], [x + 62 * s, y + 110 * s]], YELLOW, 4);
      for (let i = 0; i < 4; i++) { const fx = x + (i - 1.5) * 27 * s, top = y - (i === 1 || i === 2 ? 50 : 34) * s; K.shape(c, r, [[fx - 15 * s, y + 70 * s], [fx - 17 * s, top + 22 * s], [fx, top], [fx + 17 * s, top + 22 * s], [fx + 15 * s, y + 70 * s]], i % 2 ? '#e2d6b6' : OS, 4); K.line(c, r, [[fx, top + 14 * s], [fx, y + 56 * s]], 2, INK, 0.6); }
    } else if (hero === 'serpent') {
      // pas de pattes : sa queue fait deux tours autour de ce qu'elle tient
      const pts = [[bx, by], [lerp(bx, x, 0.4) + (dir || 1) * 60 * s, lerp(by, y, 0.55)], [x + 66 * s, y + 70 * s], [x + 58 * s, y + 24 * s], [x - 52 * s, y + 34 * s], [x - 60 * s, y - 2 * s], [x + 50 * s, y - 14 * s], [x + 40 * s, y - 44 * s], [x - 14 * s, y - 50 * s]];
      K.limb(c, r, pts, 46 * s, BLUE);
      K.shape(c, r, [[x - 6 * s, y - 70 * s], [x - 54 * s, y - 60 * s], [x - 8 * s, y - 32 * s]], BLUE, 4.5);
      for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i]; for (let k = 0; k < 2; k++) { const t = (k + 0.5) / 2; K.blob(c, r, lerp(a[0], b[0], t), lerp(a[1], b[1], t), 9 * s, 9 * s, YELLOW, 2); } }
    } else if (hero === 'poisson') {
      // une nageoire rouge, mouillée, aux rayons jaunes
      K.limb(c, r, [[bx, by], [lerp(bx, x, 0.5) + (dir || 0) * 22 * s, lerp(by, y, 0.5)], [x, y + 70 * s]], 60 * s, RED);
      K.shape(c, r, [[x - 70 * s, y + 80 * s], [x - 78 * s, y - 10 * s], [x - 40 * s, y - 52 * s], [x, y - 30 * s], [x + 40 * s, y - 56 * s], [x + 78 * s, y - 10 * s], [x + 70 * s, y + 80 * s], [x, y + 104 * s]], RED, 5);
      for (let i = 0; i < 5; i++) { const t = (i - 2) / 2; K.line(c, r, [[x + t * 20 * s, y + 80 * s], [x + t * 58 * s, y - 22 * s]], 5 * s, YELLOW, 0.8); }
      for (let i = 0; i < 4; i++) { const dx = x - 90 * s + r() * 180 * s, dy = y + 110 * s + r() * 160 * s; K.shape(c, r, [[dx, dy - 12 * s], [dx + 7 * s, dy + 4 * s], [dx, dy + 10 * s], [dx - 7 * s, dy + 4 * s]], '#bcd6e6', 2.5); }
    } else {
      // le chien : une grosse patte beige, quatre doigts ronds, de petites griffes
      arm('#e6c59c', 76);
      K.blob(c, r, x, y + 16 * s, 60 * s, 50 * s, '#e6c59c', 5);
      for (let i = 0; i < 4; i++) { const fx = x + (i - 1.5) * 31 * s, fy = y - (i === 1 || i === 2 ? 30 : 20) * s; K.blob(c, r, fx, fy, 19 * s, 22 * s, '#f0d6b4', 4); K.shape(c, r, [[fx - 4 * s, fy - 20 * s], [fx, fy - 34 * s], [fx + 4 * s, fy - 20 * s]], INK, 0); }
      K.blob(c, r, x - 34 * s, y + 96 * s, 16 * s, 12 * s, BLUE, 3);
    }
    c.restore();
  }

  // Ce que le héros a sur la tête, vu d'en dessous : le bord de sa coiffe en haut de l'écran (1920 x 220).
  function coiffe(c, r, hero) {
    c.save(); c.scale(1, 0.62); coiffe0(c, r, hero); c.restore();
  }
  function coiffe0(c, r, hero) {
    if (hero === 'rat') {
      // les deux cornes du bonnet de bouffon retombent devant ses yeux, grelot au bout
      K.shape(c, r, [[-20, -20], [520, -20], [360, 70], [250, 150], [200, 120], [120, 60]], RED, 6); K.blob(c, r, 236, 160, 30, 30, YELLOW, 5);
      K.shape(c, r, [[1940, -20], [1400, -20], [1560, 70], [1670, 150], [1720, 120], [1800, 60]], BLUE, 6); K.blob(c, r, 1684, 160, 30, 30, YELLOW, 5);
    } else if (hero === 'crapaud') {
      // les pointes de sa couronne, par en dessous
      const pts = [[540, -20]]; for (let i = 0; i < 7; i++) { pts.push([560 + i * 130, i % 2 ? 40 : 130]); } pts.push([1380, -20]);
      K.shape(c, r, pts, YELLOW, 6); for (let i = 0; i < 7; i += 2) K.blob(c, r, 560 + i * 130, 138, 17, 17, i === 2 || i === 4 ? RED : BLUE, 4);
    } else if (hero === 'hibou') {
      // ses deux aigrettes, et le bord de la tiare
      K.shape(c, r, [[-20, -20], [330, -20], [120, 190]], '#e2d6b6', 6); K.shape(c, r, [[1940, -20], [1590, -20], [1800, 190]], '#e2d6b6', 6);
      K.shape(c, r, [[700, -20], [1220, -20], [1180, 60], [740, 60]], RED, 6); box(c, r, 730, 60, 1190, 92, YELLOW, 5);
    } else if (hero === 'serpent') {
      // le grand bord de son chapeau
      K.shape(c, r, [[-20, -20], [1940, -20], [1940, 40], [1500, 120], [960, 150], [420, 120], [-20, 40]], YELLOW, 6);
      K.line(c, r, [[60, 30], [500, 96], [960, 122], [1420, 96], [1860, 30]], 4, INK, 1.5);
    } else if (hero === 'poisson') {
      // le bord du bocal (le reste du bocal est un autre calque, plein écran)
      K.shape(c, r, [[200, -20], [1720, -20], [1660, 60], [960, 100], [260, 60]], '#cfe4ee', 6);
      K.line(c, r, [[300, 24], [960, 60], [1620, 24]], 5, '#ffffff', 1);
    } else {
      // la visière de sa casquette, et deux pales de l'hélice qui dépassent
      K.shape(c, r, [[520, -20], [1400, -20], [1330, 96], [960, 132], [590, 96]], BLUE, 6);
      K.shape(c, r, [[960, -20], [700, 40], [640, -20]], RED, 5); K.shape(c, r, [[960, -20], [1220, 40], [1280, -20]], YELLOW, 5);
      K.shape(c, r, [[60, -20], [420, -20], [330, 150], [230, 200], [130, 150]], BLUE, 6); K.shape(c, r, [[1860, -20], [1500, -20], [1590, 150], [1690, 200], [1790, 150]], RED, 6);
    }
  }


  // Le bout de son propre nez, tout en bas de l'écran (600 x 200 ; le bas de l'image est le bas de l'écran). On ne le remarque qu'après coup.
  function museau(c, r, hero) {
    const x = 300;
    if (hero === 'rat') {
      K.shape(c, r, [[x - 150, 210], [x - 90, 96], [x, 60], [x + 90, 96], [x + 150, 210]], '#d9c2a2', 6); K.blob(c, r, x, 62, 34, 26, '#e8a0a0', 5);
      [-1, 1].forEach(sd => { for (let i = 0; i < 3; i++) K.line(c, r, [[x + sd * 60, 120 + i * 14], [x + sd * 290, 70 + i * 44]], 3, INK, 1.5); });
      K.shape(c, r, [[x - 16, 200], [x - 14, 150], [x + 14, 150], [x + 16, 200]], OS, 4); K.line(c, r, [[x, 152], [x, 200]], 3, INK, 0.3);
    } else if (hero === 'crapaud') {
      K.shape(c, r, [[x - 300, 210], [x - 250, 110], [x - 100, 66], [x + 100, 66], [x + 250, 110], [x + 300, 210]], GREEN, 6);
      [-1, 1].forEach(sd => K.blob(c, r, x + sd * 44, 96, 9, 6, INK, 0)); for (let i = 0; i < 6; i++) K.blob(c, r, x - 200 + i * 80, 150 + (i % 2) * 20, 9, 9, '#3a6142', 0);
      K.line(c, r, [[x - 240, 150], [x, 128], [x + 240, 150]], 5, INK, 2);
    } else if (hero === 'hibou') {
      K.shape(c, r, [[x - 70, 210], [x - 54, 110], [x, 40], [x + 54, 110], [x + 70, 210]], YELLOW, 6); K.line(c, r, [[x, 46], [x, 200]], 3, INK, 1);
      [-1, 1].forEach(sd => K.blob(c, r, x + sd * 22, 150, 6, 9, INK, 0));
    } else if (hero === 'serpent') {
      K.shape(c, r, [[x - 120, 210], [x - 80, 130], [x, 100], [x + 80, 130], [x + 120, 210]], BLUE, 6); [-1, 1].forEach(sd => K.blob(c, r, x + sd * 26, 132, 5, 8, INK, 0));
      K.line(c, r, [[x, 110], [x, 50]], 9, INK, 0.5); K.line(c, r, [[x, 110], [x, 50]], 5, RED, 0.5); K.line(c, r, [[x, 52], [x - 26, 14]], 5, RED, 0.5); K.line(c, r, [[x, 52], [x + 26, 14]], 5, RED, 0.5);
    } else if (hero === 'poisson') {
      K.shape(c, r, [[x - 90, 210], [x - 60, 130], [x, 106], [x + 60, 130], [x + 90, 210]], RED, 6); K.ring(c, r, x, 150, 40, 26, 26, 14, '#e8857a', 4);
      [[x - 30, 70, 12], [x + 16, 36, 8], [x + 44, 84, 6]].forEach(b => K.ring(c, r, b[0], b[1], b[2], b[2], b[2] - 3, b[2] - 3, '#ffffff', 2));
    } else {
      K.shape(c, r, [[x - 170, 210], [x - 120, 100], [x, 64], [x + 120, 100], [x + 170, 210]], '#e6c59c', 6); K.blob(c, r, x, 78, 50, 36, INK, 0); K.blob(c, r, x - 16, 66, 12, 7, '#5a5560', 0);
      K.shape(c, r, [[x + 60, 150], [x + 150, 150], [x + 160, 210], [x + 50, 210]], '#e8857a', 5); K.line(c, r, [[x + 105, 156], [x + 105, 206]], 3, '#c2412b', 0.5);
    }
  }

  // Le Poisson voit tout à travers son bocal : un calque plein écran, le verre, les reflets, quelques bulles.
  function bocal(c, r) {
    c.save(); c.fillStyle = 'rgba(120,180,215,0.10)'; c.fillRect(0, 0, 1920, 1080);
    const g = c.createRadialGradient(960, 520, 560, 960, 520, 1180); g.addColorStop(0, 'rgba(160,210,235,0)'); g.addColorStop(1, 'rgba(160,210,235,0.55)'); c.fillStyle = g; c.fillRect(0, 0, 1920, 1080);
    c.strokeStyle = 'rgba(255,255,255,0.55)'; c.lineWidth = 14; c.lineCap = 'round';
    c.beginPath(); c.arc(960, 540, 1010, Math.PI * 1.08, Math.PI * 1.3); c.stroke(); c.lineWidth = 7; c.beginPath(); c.arc(960, 540, 960, Math.PI * 1.1, Math.PI * 1.2); c.stroke();
    c.lineWidth = 10; c.beginPath(); c.arc(960, 540, 1010, Math.PI * 0.12, Math.PI * 0.22); c.stroke(); c.restore();
    [[150, 760, 20], [210, 640, 12], [1760, 300, 16], [1700, 420, 9], [1800, 820, 13], [120, 300, 10]].forEach(b => { K.ring(c, r, b[0], b[1], b[2], b[2], b[2] - 4, b[2] - 4, 'rgba(255,255,255,0.7)', 2); });
  }

  // ================================================================== les personnages
  // Le Diable forain : un bouc rouge en haut-de-forme. (x, y) = le menton ; s = échelle ; o.mouth : la bouche ouverte ; o.wink.
  function diable(c, r, x, y, s, o) {
    o = o || {};
    // les cornes
    [-1, 1].forEach(sd => K.shape(c, r, [[x + sd * 34 * s, y - 150 * s], [x + sd * 80 * s, y - 210 * s], [x + sd * 128 * s, y - 196 * s], [x + sd * 150 * s, y - 140 * s], [x + sd * 110 * s, y - 166 * s], [x + sd * 74 * s, y - 128 * s]], OS, 4.5));
    // les oreilles, la tête longue
    [-1, 1].forEach(sd => K.shape(c, r, [[x + sd * 62 * s, y - 118 * s], [x + sd * 140 * s, y - 104 * s], [x + sd * 70 * s, y - 84 * s]], SANG, 4));
    K.shape(c, r, [[x - 70 * s, y - 150 * s], [x + 70 * s, y - 150 * s], [x + 78 * s, y - 80 * s], [x + 44 * s, y - 14 * s], [x, y], [x - 44 * s, y - 14 * s], [x - 78 * s, y - 80 * s]], RED, 5);
    // la barbiche
    K.shape(c, r, [[x - 24 * s, y - 6 * s], [x, y + 62 * s], [x + 24 * s, y - 6 * s]], INK, 3);
    // les yeux de bouc : la pupille en rectangle couché
    [-1, 1].forEach(sd => { const ex = x + sd * 38 * s, ey = y - 100 * s;
      if (o.wink && sd > 0) { K.line(c, r, [[ex - 20 * s, ey], [ex, ey + 8 * s], [ex + 20 * s, ey]], 5 * s, INK, 0.5); return; }
      K.blob(c, r, ex, ey, 22 * s, 17 * s, YELLOW, 4); box(c, r, ex - 12 * s, ey - 4 * s, ex + 12 * s, ey + 4 * s, INK, 0); });
    K.line(c, r, [[x - 62 * s, y - 128 * s], [x - 18 * s, y - 116 * s]], 6 * s, INK, 0.5); K.line(c, r, [[x + 62 * s, y - 128 * s], [x + 18 * s, y - 116 * s]], 6 * s, INK, 0.5);
    // le museau, le sourire plein de dents
    K.shape(c, r, [[x - 12 * s, y - 62 * s], [x + 12 * s, y - 62 * s], [x, y - 50 * s]], INK, 0);
    if (o.mouth) { K.shape(c, r, [[x - 36 * s, y - 44 * s], [x + 36 * s, y - 44 * s], [x + 22 * s, y - 16 * s], [x - 22 * s, y - 16 * s]], INK, 3); for (let i = 0; i < 5; i++) K.shape(c, r, [[x - 30 * s + i * 13 * s, y - 43 * s], [x - 24 * s + i * 13 * s, y - 32 * s], [x - 18 * s + i * 13 * s, y - 43 * s]], OS, 1.5); }
    else { K.line(c, r, [[x - 36 * s, y - 42 * s], [x, y - 28 * s], [x + 36 * s, y - 42 * s]], 5 * s, INK, 0.8); for (let i = 0; i < 4; i++) K.shape(c, r, [[x - 24 * s + i * 13 * s, y - 36 * s], [x - 18 * s + i * 13 * s, y - 25 * s], [x - 12 * s + i * 13 * s, y - 34 * s]], OS, 1.5); }
    // le haut-de-forme
    if (!o.noHat) { box(c, r, x - 92 * s, y - 166 * s, x + 92 * s, y - 150 * s, INK, 3); K.shape(c, r, [[x - 58 * s, y - 166 * s], [x - 66 * s, y - 276 * s], [x + 66 * s, y - 276 * s], [x + 58 * s, y - 166 * s]], '#221c28', 4); box(c, r, x - 60 * s, y - 196 * s, x + 60 * s, y - 172 * s, RED, 3); }
  }
  // Le Diable en pied, bonimenteur : veste rayée, nœud papillon, les bras ouverts. (x, y) = ses sabots.
  function bonimenteur(c, r, x, y, s, o) {
    K.limb(c, r, [[x - 34 * s, y], [x - 30 * s, y - 120 * s]], 22 * s, '#221c28'); K.limb(c, r, [[x + 34 * s, y], [x + 30 * s, y - 120 * s]], 22 * s, '#221c28');
    box(c, r, x - 52 * s, y - 14 * s, x - 14 * s, y + 4 * s, INK, 2); box(c, r, x + 14 * s, y - 14 * s, x + 52 * s, y + 4 * s, INK, 2);
    // la queue
    K.line(c, r, [[x + 40 * s, y - 130 * s], [x + 120 * s, y - 90 * s], [x + 150 * s, y - 150 * s], [x + 118 * s, y - 190 * s]], 8 * s, SANG, 1.5); K.shape(c, r, [[x + 118 * s, y - 190 * s], [x + 96 * s, y - 196 * s], [x + 124 * s, y - 226 * s], [x + 142 * s, y - 192 * s]], SANG, 3);
    K.limb(c, r, [[x - 70 * s, y - 280 * s], [x - 150 * s, y - 300 * s], [x - 196 * s, y - 380 * s]], 26 * s, RED); K.limb(c, r, [[x + 70 * s, y - 280 * s], [x + 150 * s, y - 250 * s], [x + 206 * s, y - 296 * s]], 26 * s, RED);
    K.blob(c, r, x - 200 * s, y - 392 * s, 22 * s, 22 * s, RED, 4); K.blob(c, r, x + 214 * s, y - 302 * s, 22 * s, 22 * s, RED, 4);
    // la canne
    K.line(c, r, [[x + 214 * s, y - 330 * s], [x + 236 * s, y - 60 * s]], 7 * s, INK, 0.5); K.blob(c, r, x + 213 * s, y - 336 * s, 12 * s, 12 * s, LAITON, 3);
    K.shape(c, r, [[x - 84 * s, y - 300 * s], [x + 84 * s, y - 300 * s], [x + 70 * s, y - 110 * s], [x - 70 * s, y - 110 * s]], RED, 5);
    c.save(); K.wobblyPath(c, [[x - 84 * s, y - 300 * s], [x + 84 * s, y - 300 * s], [x + 70 * s, y - 110 * s], [x - 70 * s, y - 110 * s]], r, 1, true); c.clip();
    for (let i = -3; i <= 3; i++) { c.fillStyle = OS; c.fillRect(x + i * 26 * s - 5 * s, y - 310 * s, 10 * s, 210 * s); } c.restore();
    K.shape(c, r, [[x, y - 286 * s], [x - 34 * s, y - 306 * s], [x - 34 * s, y - 266 * s]], INK, 2); K.shape(c, r, [[x, y - 286 * s], [x + 34 * s, y - 306 * s], [x + 34 * s, y - 266 * s]], INK, 2);
    diable(c, r, x, y - 300 * s, s * 0.92, o);
  }
  // Un diablotin qui sort d'un trou (200 x 230 ; le bas de l'image est au fond du trou). ko : il vient de prendre le maillet.
  function diablotin(c, r, ko) {
    const x = 100, y = 230, F1 = '#211c26', F2 = '#3d3448';
    // sa petite veste verte, comme celle du patron
    K.shape(c, r, [[x - 60, y], [x - 64, y - 84], [x + 64, y - 84], [x + 60, y]], GREEN, 5);
    K.shape(c, r, [[x - 22, y - 84], [x, y - 40], [x + 22, y - 84]], OS, 3.5); K.shape(c, r, [[x - 8, y - 84], [x, y - 62], [x + 8, y - 84]], RED, 2.5);
    // les cornes en croissant, les oreilles couchées
    [-1, 1].forEach(sd => K.shape(c, r, [[x + sd * 22, y - 168], [x + sd * 30, y - 214], [x + sd * 62, y - 228], [x + sd * 50, y - 204], [x + sd * 46, y - 160]], OS, 4));
    [-1, 1].forEach(sd => K.shape(c, r, [[x + sd * 50, y - 140], [x + sd * 98, y - 150], [x + sd * 92, y - 128], [x + sd * 54, y - 116]], F1, 4));
    // la tête de chevreau : large en haut, le museau étroit
    K.shape(c, r, [[x - 56, y - 172], [x + 56, y - 172], [x + 60, y - 124], [x + 30, y - 72], [x - 30, y - 72], [x - 60, y - 124]], F1, 5);
    K.shape(c, r, [[x - 24, y - 96], [x + 24, y - 96], [x + 18, y - 74], [x - 18, y - 74]], F2, 0);
    if (ko) {
      [-1, 1].forEach(sd => { const ex = x + sd * 28, ey = y - 136; K.line(c, r, [[ex - 11, ey - 11], [ex + 11, ey + 11]], 5, YELLOW, 0.5); K.line(c, r, [[ex + 11, ey - 11], [ex - 11, ey + 11]], 5, YELLOW, 0.5); });
      K.shape(c, r, [[x - 6, y - 82], [x + 12, y - 52], [x + 20, y - 80]], '#d86a6a', 3);
      K.blob(c, r, x - 6, y - 186, 24, 15, '#e89a8a', 4);
    } else {
      [-1, 1].forEach(sd => { K.blob(c, r, x + sd * 28, y - 136, 15, 11, YELLOW, 3); box(c, r, x + sd * 28 - 9, y - 139, x + sd * 28 + 9, y - 133, INK, 0); });
      K.line(c, r, [[x - 20, y - 86], [x, y - 80], [x + 20, y - 86]], 3.5, RED, 0.6);
      K.shape(c, r, [[x - 8, y - 72], [x, y - 48], [x + 8, y - 72]], F1, 3);
    }
  }
  // La Taupe qui sort d'un trou par erreur (même taille) : les yeux cousus, le calot de groom, une pancarte « PAS MOI ». ko : elle a pris le coup.
  function taupeTrou(c, r, ko) {
    const x = 100, y = 230, FUR = '#5d5360';
    K.shape(c, r, [[x - 64, y], [x - 68, y - 90], [x + 68, y - 90], [x + 64, y]], '#8f2f2c', 5);
    for (let i = 0; i < 3; i++) K.blob(c, r, x, y - 20 - i * 26, 6, 6, LAITON, 2);
    K.blob(c, r, x, y - 124, 64, 58, FUR, 5);
    K.shape(c, r, [[x - 18, y - 110], [x, y - 82], [x + 18, y - 110]], '#e8a0a0', 4);
    [-1, 1].forEach(sd => { const ex = x + sd * 28, ey = y - 136; K.line(c, r, [[ex - 12, ey], [ex + 12, ey]], 4, INK, 0.5); for (let k = -1; k <= 1; k++) K.line(c, r, [[ex + k * 8 - 3, ey - 7], [ex + k * 8 + 3, ey + 7]], 3, INK, 0.3); });
    for (let i = 0; i < 3; i++) { K.line(c, r, [[x - 14, y - 96 + i * 5], [x - 52, y - 100 + i * 12]], 2, INK, 0.5); K.line(c, r, [[x + 14, y - 96 + i * 5], [x + 52, y - 100 + i * 12]], 2, INK, 0.5); }
    box(c, r, x - 40, y - 210, x + 40, y - 176, RED, 4); box(c, r, x - 40, y - 186, x + 40, y - 176, LAITON, 2.5);
    if (ko) { K.blob(c, r, x + 6, y - 214, 26, 16, '#e89a8a', 4); K.blob(c, r, x, y - 78, 12, 10, INK, 0); }
    else K.line(c, r, [[x - 14, y - 76], [x, y - 70], [x + 14, y - 76]], 4, INK, 0.5);
  }
  // Un spectre du Train fantôme (360 x 460) : un drap, deux trous, et une chose qui le distingue. kind 0..7.
  const SPECTRES = ['au fez', 'à l\'auréole', 'cornu', 'couronné', 'au chapeau d\'alu', 'à hélice', 'aux lunettes noires', 'à la queue de lézard'];
  function spectre(c, r, kind) {
    const x = 180, y = 250;
    if (kind === 7) { K.line(c, r, [[x + 60, y + 150], [x + 130, y + 180], [x + 160, y + 120], [x + 150, y + 60]], 26, GREEN, 2); K.line(c, r, [[x + 150, y + 60], [x + 140, y + 20]], 12, GREEN, 1); }
    const hem = []; for (let i = 0; i <= 6; i++) hem.push([x + 110 - i * 36.7, y + 190 - (i % 2 ? 34 : 0)]);
    K.shape(c, r, [[x - 110, y + 190], [x - 104, y - 40], [x - 70, y - 120], [x, y - 150], [x + 70, y - 120], [x + 104, y - 40]].concat(hem.slice(0, 6)), OS, 6);
    K.line(c, r, [[x - 60, y + 20], [x - 70, y + 150]], 2.5, INK, 1.5); K.line(c, r, [[x + 40, y + 40], [x + 56, y + 150]], 2.5, INK, 1.5);
    if (kind === 6) { box(c, r, x - 76, y - 62, x - 8, y - 22, INK, 3); box(c, r, x + 8, y - 62, x + 76, y - 22, INK, 3); K.line(c, r, [[x - 8, y - 46], [x + 8, y - 46]], 5, INK, 0.3); }
    else { K.blob(c, r, x - 38, y - 40, 22, 30, INK, 0); K.blob(c, r, x + 38, y - 40, 22, 30, INK, 0); K.blob(c, r, x - 34, y - 34, 6, 6, RED, 0); K.blob(c, r, x + 42, y - 34, 6, 6, RED, 0); }
    K.blob(c, r, x, y + 30, 20, 30, INK, 0);
    if (kind === 0) K.fez(c, r, x, y - 140, 130, 8, RED);
    if (kind === 1) K.ring(c, r, x, y - 196, 78, 20, 58, 10, YELLOW, 4);
    if (kind === 2) [-1, 1].forEach(sd => K.shape(c, r, [[x + sd * 40, y - 136], [x + sd * 64, y - 226], [x + sd * 100, y - 180], [x + sd * 84, y - 112]], RED, 5));
    if (kind === 3) { const p = [[x - 70, y - 124]]; for (let i = 0; i < 5; i++) p.push([x - 70 + i * 35, y - (i % 2 ? 176 : 226)]); p.push([x + 70, y - 124]); K.shape(c, r, p, YELLOW, 5); }
    if (kind === 4) { K.shape(c, r, [[x - 86, y - 116], [x, y - 236], [x + 86, y - 116]], '#c9ccd2', 5); K.line(c, r, [[x - 30, y - 150], [x + 6, y - 200], [x + 30, y - 140]], 2.5, INK, 1); }
    if (kind === 5) { K.shape(c, r, [[x - 74, y - 110], [x - 60, y - 166], [x, y - 186], [x + 60, y - 166], [x + 74, y - 110]], BLUE, 5); K.line(c, r, [[x, y - 186], [x, y - 212]], 5, INK, 0.3); K.shape(c, r, [[x, y - 212], [x - 70, y - 232], [x - 70, y - 200]], RED, 4); K.shape(c, r, [[x, y - 212], [x + 70, y - 232], [x + 70, y - 200]], YELLOW, 4); }
  }

  // ================================================================== les objets
  function dent(c, r, x, y, s, fill) {
    K.shape(c, r, [[x - 30 * s, y - 34 * s], [x - 10 * s, y - 42 * s], [x, y - 34 * s], [x + 10 * s, y - 42 * s], [x + 30 * s, y - 34 * s], [x + 32 * s, y - 4 * s], [x + 20 * s, y + 42 * s], [x + 8 * s, y + 10 * s], [x, y + 4 * s], [x - 8 * s, y + 10 * s], [x - 20 * s, y + 42 * s], [x - 32 * s, y - 4 * s]], fill || OS, Math.max(2.5, 4.5 * s));
    K.line(c, r, [[x - 16 * s, y - 22 * s], [x - 20 * s, y - 4 * s]], Math.max(1.5, 3 * s), '#cfc3a4', 0.3);
  }
  // Une médaille : 0 une croix (raté), 1 bronze, 2 argent, 3 or : une dent sur un disque, avec son ruban.
  function medaille(c, r, x, y, s, m) {
    if (m <= 0) { K.blob(c, r, x, y, 40 * s, 40 * s, '#3a3440', 4); K.line(c, r, [[x - 18 * s, y - 18 * s], [x + 18 * s, y + 18 * s]], 7 * s, '#8a8290', 0.5); K.line(c, r, [[x + 18 * s, y - 18 * s], [x - 18 * s, y + 18 * s]], 7 * s, '#8a8290', 0.5); return; }
    const col = m === 1 ? '#b9763f' : m === 2 ? '#c9ccd2' : YELLOW;
    K.shape(c, r, [[x - 26 * s, y - 20 * s], [x - 34 * s, y + 62 * s], [x - 12 * s, y + 46 * s], [x, y + 62 * s]], RED, 3.5); K.shape(c, r, [[x + 26 * s, y - 20 * s], [x + 34 * s, y + 62 * s], [x + 12 * s, y + 46 * s], [x, y + 62 * s]], BLUE, 3.5);
    K.blob(c, r, x, y, 42 * s, 42 * s, col, 5 * s); dent(c, r, x, y, 0.56 * s);
  }
  // Un œil d'ange sur le mur du tir (240 x 150 ; le centre en (120, 75)). kind : ferme, ouvert, or, creve.
  function oeilCible(c, r, kind) {
    const x = 120, y = 75;
    if (kind === 'ferme') { K.shape(c, r, [[x - 104, y], [x - 56, y - 30], [x, y - 40], [x + 56, y - 30], [x + 104, y], [x + 56, y + 30], [x, y + 40], [x - 56, y + 30]], '#c9a98a', 5); K.line(c, r, [[x - 100, y + 2], [x - 50, y + 24], [x, y + 30], [x + 50, y + 24], [x + 100, y + 2]], 5, INK, 1); for (let i = 0; i < 7; i++) K.line(c, r, [[x - 78 + i * 26, y + 26 - Math.abs(i - 3) * 3], [x - 82 + i * 27, y + 44 - Math.abs(i - 3) * 3]], 3, INK, 0.4); return; }
    K.shape(c, r, [[x - 104, y], [x - 56, y - 46], [x, y - 60], [x + 56, y - 46], [x + 104, y], [x + 56, y + 46], [x, y + 60], [x - 56, y + 46]], OS, 5.5);
    if (kind === 'creve') {
      K.blob(c, r, x, y, 46, 46, '#5a2733', 4); for (let i = 0; i < 9; i++) { const a = i / 9 * TAU + 0.3; K.line(c, r, [[x + Math.cos(a) * 14, y + Math.sin(a) * 14], [x + Math.cos(a) * (52 + (i % 3) * 16), y + Math.sin(a) * (40 + (i % 3) * 10)]], 5, INK, 1); }
      K.blob(c, r, x, y, 13, 13, INK, 0); K.shape(c, r, [[x - 8, y + 50], [x, y + 96], [x + 8, y + 50]], '#5a2733', 3); return;
    }
    const iris = kind === 'or' ? YELLOW : RED;
    K.blob(c, r, x, y, 48, 48, iris, 4.5); for (let i = 0; i < 12; i++) { const a = i / 12 * TAU; K.line(c, r, [[x + Math.cos(a) * 24, y + Math.sin(a) * 24], [x + Math.cos(a) * 42, y + Math.sin(a) * 42]], 2, INK, 0.3); }
    K.blob(c, r, x, y, 20, 20, INK, 0); K.blob(c, r, x - 14, y - 16, 8, 8, '#ffffff', 0);
    for (let i = 0; i < 5; i++) K.line(c, r, [[x - 84 + r() * 30, y - 6 + r() * 12], [x - 56, y - 2 + r() * 6]], 1.6, RED, 0.8), K.line(c, r, [[x + 84 - r() * 30, y - 6 + r() * 12], [x + 56, y - 2 + r() * 6]], 1.6, RED, 0.8);
  }
  // La carabine du Diable, vue par celui qui la tient (620 x 760 ; la crosse sort par le bas, le canon monte vers le haut). Un œil sert de mire.
  function carabine(c, r, hero) {
    // le canon, en fuite
    K.shape(c, r, [[268, 760], [286, 330], [296, 70], [324, 70], [334, 330], [352, 760]], '#3a3440', 6);
    K.line(c, r, [[310, 110], [310, 700]], 3, '#6f6878', 0.5);
    K.shape(c, r, [[236, 760], [262, 470], [358, 470], [384, 760]], BOIS, 6); K.line(c, r, [[280, 520], [270, 740]], 3, BOIS2, 1); K.line(c, r, [[340, 520], [350, 740]], 3, BOIS2, 1);
    // la mire : un petit œil ouvert au bout du canon
    K.shape(c, r, [[296, 70], [300, 30], [320, 30], [324, 70]], LAITON, 4); K.almond(c, r, 310, 22, 26, 15, RED, 0, 0, 1);
    box(c, r, 292, 318, 328, 338, LAITON, 3.5);
    if (hero) { patte(c, r, hero, 250, 400, 1.3, -1, 440); patte(c, r, hero, 384, 610, 1.4, 1, 260); }
  }
  // L'anneau au bout de sa baguette (300 x 620 ; le centre de l'anneau en (150, 80)).
  function anneau(c, r, hero) {
    K.line(c, r, [[150, 146], [150, 600]], 15, INK, 0.5); K.line(c, r, [[150, 146], [150, 600]], 8, BOIS, 0.5);
    K.ring(c, r, 150, 80, 70, 70, 52, 52, LAITON, 5);
    K.line(c, r, [[104, 44], [118, 30]], 4, '#fff3c4', 0.3);
    if (hero) patte(c, r, hero, 150, 340, 1.15, 0, 320);
  }
  // Le maillet (460 x 560 ; la tête en haut à gauche, centre (150, 130) ; la patte en (330, 430)).
  function maillet(c, r, hero) {
    K.line(c, r, [[176, 170], [350, 520]], 26, INK, 0.5); K.line(c, r, [[176, 170], [350, 520]], 17, BOIS, 0.5);
    c.save(); c.translate(150, 130); c.rotate(-0.46);
    box(c, r, -120, -66, 120, 66, RED, 6); box(c, r, -120, -66, -84, 66, LAITON, 4.5); box(c, r, 84, -66, 120, 66, LAITON, 4.5);
    K.line(c, r, [[-70, -44], [70, -44]], 3, '#e8857a', 0.5); c.restore();
    if (hero) patte(c, r, hero, 318, 440, 1.2, 1, 200);
  }
  // Le wagonnet du Train fantôme vu de la banquette (1920 x 460) : le capot en gueule, la barre, et les deux pattes dessus.
  function wagon(c, r, hero) {
    K.shape(c, r, [[260, 460], [330, 250], [560, 170], [960, 146], [1360, 170], [1590, 250], [1660, 460]], '#211c26', 7);
    K.shape(c, r, [[400, 460], [450, 300], [620, 236], [960, 216], [1300, 236], [1470, 300], [1520, 460]], '#3d1418', 5);
    for (let i = 0; i < 11; i++) { const t = i / 10, x = lerp(470, 1450, t), y = 300 - Math.sin(t * Math.PI) * 82; K.shape(c, r, [[x - 26, y + 4], [x, y + 62], [x + 26, y + 4]], OS, 4); }
    [-1, 1].forEach(sd => { K.blob(c, r, 960 + sd * 420, 214, 30, 22, YELLOW, 4); box(c, r, 960 + sd * 420 - 14, 209, 960 + sd * 420 + 14, 219, INK, 0); });
    // la barre de sécurité
    K.line(c, r, [[470, 360], [1450, 360]], 34, INK, 0.8); K.line(c, r, [[470, 360], [1450, 360]], 22, LAITON, 0.8); K.line(c, r, [[500, 352], [1420, 352]], 4, '#fff3c4', 0.5);
    if (hero) { patte(c, r, hero, 700, 366, 1.5, -1, 160); patte(c, r, hero, 1220, 366, 1.5, 1, 160); }
  }
  // Une arche du tunnel (1400 x 1000, le trou au milieu) : elle grandit en venant vers nous.
  function arche(c, r) {
    c.save(); const o = [[60, 1000], [60, 420], [200, 170], [460, 50], [700, 30], [940, 50], [1200, 170], [1340, 420], [1340, 1000]], i = [[1180, 1000], [1180, 450], [1070, 260], [880, 170], [700, 150], [520, 170], [330, 260], [220, 450], [220, 1000]];
    K.wobblyPath(c, o.concat(i), r, 2.5, true); c.fillStyle = '#3a2624'; c.fill(); c.lineWidth = 7; c.strokeStyle = INK; c.lineJoin = 'round'; c.stroke();
    for (let k = 0; k < 9; k++) { const a = o[k], b = i[8 - k]; K.line(c, r, [a, b], 4, INK, 1); }
    c.restore();
  }

  // L'anneau de commandement du Diable (200 x 220) : laiton, deux cornes, un œil rouge serti au chaton.
  function anneauDiable(c, r) {
    const x = 100, y = 136;
    K.ring(c, r, x, y, 70, 70, 48, 48, LAITON, 6);
    c.save(); c.globalAlpha = 0.6; K.line(c, r, [[x - 50, y + 26], [x - 30, y + 46], [x, y + 54]], 5, '#fff3c4', 0.6); c.restore();
    for (let i = 0; i < 7; i++) { const a = 0.5 + i * 0.36; K.line(c, r, [[x + Math.cos(a) * 52, y + Math.sin(a) * 52], [x + Math.cos(a) * 66, y + Math.sin(a) * 66]], 2.5, INK, 0.3); }
    [-1, 1].forEach(sd => K.shape(c, r, [[x + sd * 22, y - 66], [x + sd * 58, y - 122], [x + sd * 44, y - 62]], OS, 5));
    K.shape(c, r, [[x - 40, y - 60], [x - 26, y - 96], [x + 26, y - 96], [x + 40, y - 60], [x + 26, y - 44], [x - 26, y - 44]], LAITON, 5.5);
    K.almond(c, r, x, y - 70, 30, 17, RED, 0, 1);
  }
  // ================================================================== les décors (1920 x 1080)
  const guirlande = (c, r, x0, y0, x1, y1, sag, n) => { P.chainette(c, r, x0, y0, x1, y1, sag, 3, INK); for (let k = 1; k < n; k++) { const t = k / n, x = lerp(x0, x1, t), y = lerp(y0, y1, t) + Math.sin(t * Math.PI) * sag; const col = [YELLOW, RED, OS, BRAISE][k % 4]; P.lueur(c, x, y + 12, 46, col === RED ? '230,80,60' : '250,200,110', 0.5); K.blob(c, r, x, y + 12, 9, 12, col, 2.5); } };
  function cielNuit(c, r) {
    P.ciel(c, 0, 1080, [[0, '#0e0b16'], [0.5, '#2a1530'], [0.78, '#5a1d2a'], [1, '#17131f']]);
    P.etoiles(c, r, 150, 0, 0, 1920, 520);
    // la lune : un œil mi-clos
    P.lueur(c, 1560, 150, 300, '230,120,90', 0.35); K.blob(c, r, 1560, 150, 78, 78, '#f0d9b0', 5); K.blob(c, r, 1560, 156, 34, 34, RED, 3.5); K.blob(c, r, 1560, 156, 14, 14, INK, 0);
    c.save(); K.wobblyPath(c, K.ellipsePts(1560, 150, 76, 76, 28), r, 1, true); c.clip(); c.fillStyle = '#d9b98f'; c.fillRect(1470, 60, 180, 78); c.restore(); K.line(c, r, [[1484, 138], [1636, 138]], 4, INK, 1);
  }
  // Un stand de foire : un auvent rayé, une enseigne, un comptoir. (x0, y0)-(x1, y1) ; nom écrit sur l'enseigne.
  function stand(c, r, x0, y0, x1, y1, nom, col, fn) {
    const w = x1 - x0, mid = (x0 + x1) / 2;
    box(c, r, x0 + 14, y0 + 110, x1 - 14, y1, '#1b1320', 5);
    if (fn) { c.save(); c.beginPath(); c.rect(x0 + 18, y0 + 112, w - 36, y1 - y0 - 116); c.clip(); fn(); c.restore(); }
    box(c, r, x0 + 4, y0 + 96, x0 + 30, y1, BOIS, 4); box(c, r, x1 - 30, y0 + 96, x1 - 4, y1, BOIS, 4);
    // l'auvent à festons
    const n = 6, fw = w / n; for (let i = 0; i < n; i++) { const fx = x0 + i * fw; K.shape(c, r, [[fx, y0 + 60], [fx + fw, y0 + 60], [fx + fw, y0 + 118], [fx + fw / 2, y0 + 146], [fx, y0 + 118]], i % 2 ? OS : col, 4); }
    K.shape(c, r, [[x0 - 10, y0 + 64], [x0 + 30, y0 + 10], [x1 - 30, y0 + 10], [x1 + 10, y0 + 64]], col, 5);
    // l'enseigne
    K.shape(c, r, [[mid - w * 0.44, y0 - 54], [mid + w * 0.44, y0 - 60], [mid + w * 0.46, y0 + 22], [mid - w * 0.46, y0 + 26]], OS, 5);
    txt(c, nom, mid, y0 - 15, 30, { font: L.TITLE, spacing: 2, max: w * 0.82 });
    box(c, r, x0 - 4, y1 - 46, x1 + 4, y1 + 6, BOIS, 5); K.line(c, r, [[x0 + 6, y1 - 30], [x1 - 6, y1 - 30]], 3, BOIS2, 1);
  }
  // L'ALLÉE. La fête du Diable se tient dans la grande salle du Carole Hotel : son papier peint (rouge sang, comme la chambre 145), sa cimaise de
  // laiton, son lambris, sa moquette. Cinq portes dans le mur, une plaque de laiton sur chacune ; derrière chaque porte, un stand.
  // Le Diable et la Taupe sont leurs CARTES, posées par le jeu (flip_diable debout au milieu, flip_taupe derrière le comptoir de la Bouche).
  const FUR = '#211c26', FUR2 = '#3d3448', J = 640;
  const ALLEE = {
    // tir, queue, tape, train, glaces : l'ouverture de chaque porte [x0, y0, x1, y1]
    stands: [[82, 214, 318, J - 6], [462, 214, 698, J - 6], [1222, 214, 1458, J - 6], [842, 214, 1078, J - 6], [1602, 214, 1838, J - 6]],
    noms: ['LE TIR AUX YEUX', 'LA QUEUE DU DIABLE', 'TAPE-DIABLOTINS', 'LE TRAIN FANTÔME', 'LE PALAIS DES GLACES'],
    diable: [960, 775, 300, 469], taupe: [214, 806, 190, 297], bouche: [50, 660, 410, 1080], ardoise: [1340, 846, 1870, 1054], sortie: [1138, 906, 1312, 972]
  };
  function porteStand(c, seed, k) {
    const r = K.rnd(seed), [x0, y0, x1, y1] = ALLEE.stands[k], cx = (x0 + x1) / 2, w = x1 - x0, h = y1 - y0;
    c.save(); c.beginPath(); c.rect(x0, y0, w, h); c.clip();
    c.fillStyle = L.NIGHT; c.fillRect(x0, y0, w, h);
    if (k === 0) {            // le mur de tôle et ses paupières
      box(c, r, x0 + 14, y0 + 40, x1 - 14, y1 - 90, '#3d3642', 4);
      for (let i = 0; i < 6; i++) { c.save(); c.translate(x0 + 28 + (i % 2) * 96, y0 + 64 + Math.floor(i / 2) * 84); c.scale(0.36, 0.36); oeilCible(c, K.rnd(seed + 10 + i), i === 3 ? 'ouvert' : i === 4 ? 'creve' : 'ferme'); c.restore(); }
      box(c, r, x0 - 4, y1 - 70, x1 + 4, y1 + 4, L.WOOD, 4); box(c, r, x0 - 4, y1 - 78, x1 + 4, y1 - 64, L.BRASS, 3);
    } else if (k === 1) {     // le rideau, la queue qui dépasse, l'anneau
      for (let i = 0; i < 5; i++) K.line(c, r, [[x0 + 24 + i * 50, y0], [x0 + 26 + i * 50, y1]], 30, i % 2 ? '#8f262a' : '#7a1f26', 2);
      for (let i = 0; i < 6; i++) K.line(c, r, [[x0 + i * 50, y0], [x0 + 1 + i * 50, y1]], 2, INK, 2);
      K.limb(c, r, [[x1 + 10, y0 + 240], [cx + 40, y0 + 200], [cx - 10, y0 + 270], [cx - 60, y0 + 210]], 14, FUR2);
      K.shape(c, r, [[cx - 60, y0 + 210], [cx - 50, y0 + 186], [cx - 92, y0 + 178], [cx - 80, y0 + 222]], FUR2, 3.5);
      K.ring(c, r, cx + 16, y0 + 232, 40, 40, 30, 30, L.BRASS, 3.5);
      for (let i = 0; i < 7; i++) { const fx = x0 + 10 + i * 36; K.shape(c, r, [[fx - 22, y1 + 4], [fx - 8, y1 - 40], [fx, y1 - 70 - (i % 3) * 14], [fx + 10, y1 - 36], [fx + 22, y1 + 4]], i % 2 ? BRAISE : YELLOW, 3); }
    } else if (k === 2) {     // la table à trous, un diablotin qui sort
      K.shape(c, r, [[x0 + 30, y0 + 190], [x1 - 30, y0 + 190], [x1 + 30, y1 + 4], [x0 - 30, y1 + 4]], '#7a5632', 4);
      for (let i = 1; i < 4; i++) K.line(c, r, [[x0 + 30 + i * 44, y0 + 190], [x0 - 30 + i * 74, y1]], 2, BOIS2, 1.5);
      [[cx - 62, y0 + 232, 0.7], [cx + 62, y0 + 232, 0.7], [cx, y0 + 340, 1]].forEach((hh, i) => { K.blob(c, r, hh[0], hh[1], 46 * hh[2], 15 * hh[2], '#0a0608', 3); K.ring(c, r, hh[0], hh[1], 52 * hh[2], 19 * hh[2], 46 * hh[2], 15 * hh[2], L.BRASS, 2.5); });
      c.save(); c.beginPath(); c.rect(x0, y0, w, 346 - 6); c.clip(); c.translate(cx - 64, y0 + 196); c.scale(0.64, 0.64); diablotin(c, K.rnd(seed + 5), false); c.restore();
    } else if (k === 3) {     // le Train fantôme : le couloir de l'hôtel, sans lumière, des rails sur la moquette
      c.restore(); L.corridor(c, seed + 3, x0, y0, x1, y1); c.save(); c.beginPath(); c.rect(x0, y0, w, h); c.clip();
      c.fillStyle = 'rgba(20,10,24,0.62)'; c.fillRect(x0, y0, w, h);
      const vy = y0 + h * 0.5; K.line(c, r, [[cx - 70, y1 + 4], [cx - 8, vy + 30]], 5, '#b9b3c2', 1); K.line(c, r, [[cx + 70, y1 + 4], [cx + 8, vy + 30]], 5, '#b9b3c2', 1);
      for (let i = 0; i < 5; i++) { const t = i / 5, yy = lerp(y1 - 6, vy + 40, t), hw = lerp(84, 16, t); K.line(c, r, [[cx - hw, yy], [cx + hw, yy]], 6 - i, BOIS, 1); }
      K.almond(c, r, cx, vy - 2, 18, 11, RED, 0, 1); L.glow(c, cx, vy, 90, 0.5, '220,60,40');
    } else {                  // les glaces
      for (let i = 0; i < 3; i++) { const mx = x0 + 22 + i * 70; K.shape(c, r, [[mx, y1 - 30], [mx, y0 + 80], [mx + 26, y0 + 46], [mx + 52, y0 + 80], [mx + 52, y1 - 30]], '#9fc0c8', 4); K.line(c, r, [[mx + 10, y1 - 60], [mx + 34, y0 + 110]], 3, 'rgba(255,255,255,0.7)', 1.5); }
      K.almond(c, r, x0 + 22 + 70 + 26, y0 + 210, 16, 10, RED, 0, 1);
    }
    // le fusain : le haut et les bords de l'ouverture s'enfoncent dans le noir
    const g = c.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, 'rgba(29,26,35,0.75)'); g.addColorStop(0.35, 'rgba(29,26,35,0.1)'); g.addColorStop(1, 'rgba(29,26,35,0.3)'); c.fillStyle = g; c.fillRect(x0, y0, w, h);
    c.restore();
    // l'encadrement de bois, une marche, la plaque
    K.shape(c, r, [[x0 - 26, y1 + 6], [x0 - 26, y0 - 26], [x1 + 26, y0 - 26], [x1 + 26, y1 + 6], [x1, y1 + 6], [x1, y0], [x0, y0], [x0, y1 + 6]], L.WOOD, 5);
    L.plaque(c, seed + 1, cx, y0 - 58, 316, 46, ALLEE.noms[k], { size: 17, spacing: 1.5 });
    L.glow(c, cx, y0 + 30, 200, 0.22, k === 3 ? '220,60,40' : '240,190,80');
  }
  // Une porte de stand, en pièce à part (340 x 540) : le jeu en pose quatre dans l'allée, selon les stands tirés (demande du 20 décembre).
  // L'ouverture (52, 110)-(288, 530) montre le décor du stand, réduit et assombri ; l'encadrement de bois ; la plaque de laiton et son nom.
  const PORTES = { w: 340, h: 540, ox0: 52, oy0: 110, ox1: 288, oy1: 530, cx: [210, 590, 1330, 1710], top: 104 };
  function porteVide(c, seed, nom, decor, focus) {
    const r = K.rnd(seed), x0 = PORTES.ox0, y0 = PORTES.oy0, x1 = PORTES.ox1, y1 = PORTES.oy1, w = x1 - x0, h = y1 - y0, cx = (x0 + x1) / 2;
    c.save(); c.beginPath(); c.rect(x0, y0, w, h); c.clip();
    c.fillStyle = L.NIGHT; c.fillRect(x0, y0, w, h);
    if (decor) { const k = h / 1080 * 1.18, dw = 1920 * k, fx = (focus === undefined ? 960 : focus) * k; c.drawImage(decor, cx - fx, y0 - 0.09 * h, dw, 1080 * k); }
    const g = c.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, 'rgba(29,26,35,0.78)'); g.addColorStop(0.35, 'rgba(29,26,35,0.12)'); g.addColorStop(1, 'rgba(29,26,35,0.36)'); c.fillStyle = g; c.fillRect(x0, y0, w, h);
    const gs = c.createLinearGradient(x0, 0, x1, 0); gs.addColorStop(0, 'rgba(29,26,35,0.5)'); gs.addColorStop(0.2, 'rgba(29,26,35,0)'); gs.addColorStop(0.8, 'rgba(29,26,35,0)'); gs.addColorStop(1, 'rgba(29,26,35,0.5)'); c.fillStyle = gs; c.fillRect(x0, y0, w, h);
    c.restore();
    K.shape(c, r, [[x0 - 26, y1 + 6], [x0 - 26, y0 - 26], [x1 + 26, y0 - 26], [x1 + 26, y1 + 6], [x1, y1 + 6], [x1, y0], [x0, y0], [x0, y1 + 6]], L.WOOD, 5);
    for (let i = 0; i < 4; i++) K.blob(c, r, i % 2 ? x1 + 13 : x0 - 13, y0 + 40 + Math.floor(i / 2) * (h - 80), 3, 3, L.BRASS, 1.5);
    L.plaque(c, seed + 1, cx, y0 - 58, 316, 46, nom, { size: 17, spacing: 1.5, max: 290 });
  }
  function allee(c, r, o) {
    o = o || {};
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080); else { c.fillStyle = '#e2d6b6'; c.fillRect(0, 0, 1920, 1080); }
    // le mur : le papier peint sang, la frise de petits yeux, la cimaise, le lambris
    L.wallpaper(c, 5402, 0, 60, 1920, J - 86, { base: '#b8432f', baseA: 0.96, stripe: '#9c3427', stripeA: 0.95, lineA: 0.45, motif: L.BRASS, step: 96 });
    for (let i = 0; i < 20; i++) { const ex = 48 + i * 96, ey = 108 + (i % 2) * 10; K.almond(c, K.rnd(5440 + i), ex, ey, 11, 6, YELLOW, 0, 1); }
    box(c, r, -10, J - 92, 1930, J - 76, L.BRASS, 3.5); box(c, r, -10, J - 76, 1930, J, L.WOOD, 4);
    for (let x = 30; x < 1920; x += 150) box(c, r, x, J - 64, x + 120, J - 12, null, 2);
    // la moquette du Carole
    L.carpet(c, 5403, { vpx: 960, vpy: 300, yNear: 1080, yFar: J, x0: 0, x1: 1920, a: 92, b: 0.074 });
    c.save(); const gf = c.createLinearGradient(0, J, 0, 1080); gf.addColorStop(0, 'rgba(29,26,35,0.36)'); gf.addColorStop(0.35, 'rgba(29,26,35,0.08)'); gf.addColorStop(1, 'rgba(29,26,35,0.5)'); c.fillStyle = gf; c.fillRect(0, J, 1920, 1080 - J); c.restore();
    K.line(c, r, [[-10, J], [960, J + 2], [1930, J]], 6, INK, 1.5);
    // les cinq portes, et une applique entre deux portes
    // les quatre portes des stands tirés sont des pièces à part (porteVide, posées par le jeu) ; ici, leur ombre et leur lueur sur le mur
    PORTES.cx.forEach((x, i) => { L.glow(c, x, 250, 230, 0.22); box(c, K.rnd(5410 + i), x - 118, 214, x + 118, J - 6, L.NIGHT, 0); });
    [400, 1520].forEach((x, i) => L.sconce(c, 5520 + i, x, 340, 1.1));
    // au milieu, au-dessus du Diable : la grande enseigne de la fête, deux appliques, un cadre vide
    [800, 1120].forEach((x, i) => L.sconce(c, 5524 + i, x, 300, 1.1));
    L.plaque(c, 5530, 960, 210, 330, 92, 'LA FÊTE FORAINE', { size: 26, spacing: 3, sub: 'du Diable', subSize: 22 });
    (() => { const rr = K.rnd(5532); box(c, rr, 880, 300, 1040, 520, 'rgba(20,12,18,0.5)', 0); box(c, rr, 872, 290, 1048, 510, L.BRASS, 5); box(c, rr, 890, 308, 1030, 492, '#2a1c22', 3);
      K.almond(c, rr, 960, 400, 34, 20, RED, 0, 1); L.glow(c, 960, 400, 120, 0.3, '220,60,40'); })();
    // les lampions, d'un mur à l'autre
    guirlande(c, r, -20, 60, 640, 62, 34, 12); guirlande(c, r, 640, 62, 1280, 62, 30, 12); guirlande(c, r, 1280, 62, 1940, 60, 34, 12);
    // la Bouche : le comptoir des lots (la carte de la Taupe se pose derrière, par le jeu) ; dessus, des bocaux de dents
    if (o.cartes) o.cartes('taupe');
    (() => { const x0 = 56, x1 = 404, top = 930, bot = 1090;
      box(c, r, x0 + 10, top + 14, x1 + 12, bot, INK, 0); box(c, r, x0, top + 22, x1, bot, L.WOOD, 6);
      for (let i = 0; i < 2; i++) { const px = x0 + 20 + i * 168; box(c, r, px, top + 44, px + 148, bot - 6, '#57403a', 2.5); }
      box(c, r, x0 - 14, top, x1 + 14, top + 26, '#e8dcc0', 5);
      L.plaque(c, 5531, (x0 + x1) / 2, top + 84, 300, 72, 'LA BOUCHE', { size: 22, sub: 'les lots, contre des dents', subSize: 18 });
      [[x0 + 300, 0], [x0 + 340, 1]].forEach(q => { const bx = q[0], by = top; K.shape(c, r, [[bx - 20, by], [bx - 22, by - 50], [bx - 12, by - 60], [bx + 12, by - 60], [bx + 22, by - 50], [bx + 20, by]], 'rgba(190,220,225,0.55)', 3); box(c, r, bx - 14, by - 68, bx + 14, by - 58, L.BRASS, 2.5); for (let t = 0; t < 4; t++) dent(c, r, bx - 9 + (t % 2) * 18, by - 14 - Math.floor(t / 2) * 20 - q[1] * 4, 0.2); });
    })();
    // l'ardoise des scores, sur son chevalet (le jeu écrit dessus)
    (() => { const [x0, y0, x1, y1] = ALLEE.ardoise; P.ombre(c, (x0 + x1) / 2, y1 + 22, 300, 20, 0.5);
      K.limb(c, r, [[x0 + 40, y0 - 30], [x0 + 10, 1090]], 12, L.WOOD); K.limb(c, r, [[x1 - 40, y0 - 30], [x1 - 10, 1090]], 12, L.WOOD);
      box(c, r, x0 - 4, y0 - 4, x1 + 16, y1 + 20, INK, 0); box(c, r, x0 - 14, y0 - 14, x1 + 14, y1 + 14, L.WOOD, 5); box(c, r, x0, y0, x1, y1, '#1f2a26', 3.5);
      c.save(); c.beginPath(); c.rect(x0, y0, x1 - x0, y1 - y0); c.clip(); for (let i = 0; i < 26; i++) { const x = x0 + r() * (x1 - x0), y = y0 + r() * (y1 - y0); K.line(c, r, [[x, y], [x + 60 + r() * 80, y + r() * 14 - 7]], 10, 'rgba(255,255,255,0.035)', 2); } c.restore();
      [[x0 - 14, y0 - 14], [x1 + 14, y0 - 14], [x0 - 14, y1 + 14], [x1 + 14, y1 + 14]].forEach(q => K.blob(c, r, q[0] + (q[0] < 960 ? 8 : -8), q[1] + (q[1] < 900 ? 8 : -8), 3, 3, L.BRASS, 1.5));
    })();
    // la sortie : une plaque sur son pied
    (() => { const [x0, y0, x1, y1] = ALLEE.sortie, cx = (x0 + x1) / 2; P.ombre(c, cx, 1062, 60, 10, 0.5); K.limb(c, r, [[cx, y1 - 10], [cx, 1060]], 9, L.WOOD); box(c, r, cx - 34, 1050, cx + 34, 1066, L.WOOD, 3.5);
      L.plaque(c, 5541, cx, (y0 + y1) / 2, x1 - x0, y1 - y0, 'SORTIE', { size: 24, spacing: 4 }); })();
    if (o.cartes) o.cartes('diable');
    // l'ombre du haut et des coins, comme dans le hall
    L.vignette(c, 0.55, 960, 560, 560, 1300);
    c.save(); const g = c.createLinearGradient(0, 60, 0, 300); g.addColorStop(0, 'rgba(29,26,35,0.42)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(0, 60, 1920, 240); c.restore();
  }

  // Le stand de tir, vu du comptoir : un grand ange de tôle cloué au mur, douze paupières. Les places des yeux : TIR.eyes.
  const TIR = { eyes: [], gold: [300, 1620, 150] };
  for (let j = 0; j < 3; j++) for (let i = 0; i < 4; i++) TIR.eyes.push([420 + i * 360, 300 + j * 190]);
  // Le mur du Carole : papier peint, frise de petits yeux, cimaise de laiton, lambris. yc = le haut du lambris.
  function murHotel(c, r, seed, yc, yb, o) {
    o = o || {};
    L.wallpaper(c, seed, 0, 0, 1920, yc, { base: o.base || '#b8432f', baseA: 1, stripe: o.stripe || '#9c3427', stripeA: 0.95, lineA: 0.45, motif: L.BRASS, step: 96 });
    for (let i = 0; i < 20; i++) K.almond(c, K.rnd(seed + 40 + i), 48 + i * 96, (o.frise || 46) + (i % 2) * 10, 11, 6, YELLOW, 0, 1);
    box(c, r, -10, yc - 16, 1930, yc, L.BRASS, 3.5); box(c, r, -10, yc, 1930, yb, L.WOOD, 4);
    for (let x = 30; x < 1920; x += 150) box(c, r, x, yc + 12, x + 120, yb - 12, null, 2);
  }
  // Une applique et son halo sur le mur.
  const applique = (c, seed, x, y, k) => { L.glow(c, x, y - 10, 260 * (k || 1), 0.28); L.sconce(c, seed, x, y, k || 1.3); };
  function tir(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    murHotel(c, r, 5602, 870, 960, { base: '#a63a2b', stripe: '#8c2e24' });
    // l'ange de tôle : deux grandes ailes clouées au mur, derrière le panneau
    [-1, 1].forEach(sd => { for (let i = 0; i < 7; i++) { const a = (-0.25 - i * 0.17), len = 800 - i * 40; K.shape(c, r, [[960 + sd * 120, 560], [960 + sd * (120 + Math.cos(a) * len * 0.5), 560 + Math.sin(a) * len * 0.5 - 40], [960 + sd * (120 + Math.cos(a) * len), 560 + Math.sin(a) * len], [960 + sd * (120 + Math.cos(a) * len * 0.5), 560 + Math.sin(a) * len * 0.5 + 44]], i % 2 ? '#5b5560' : '#6f6878', 4); } });
    // le panneau : une tôle sombre dans un cadre de bois, coins de laiton, sur son ombre
    box(c, r, 236, 188, 1708, 836, 'rgba(20,12,18,0.55)', 0);
    box(c, r, 222, 162, 1698, 828, L.WOOD, 6); box(c, r, 250, 190, 1670, 800, '#3d3642', 5);
    [[222, 162], [1698, 162], [222, 828], [1698, 828]].forEach(q => { const sx = q[0] < 960 ? 1 : -1, sy = q[1] < 500 ? 1 : -1; K.shape(c, r, [[q[0], q[1]], [q[0] + sx * 70, q[1]], [q[0] + sx * 70, q[1] + sy * 14], [q[0] + sx * 14, q[1] + sy * 14], [q[0] + sx * 14, q[1] + sy * 70], [q[0], q[1] + sy * 70]], L.BRASS, 3); });
    for (let i = 0; i < 10; i++) K.blob(c, r, 280 + i * 152, 214, 7, 7, '#8a8290', 2), K.blob(c, r, 280 + i * 152, 776, 7, 7, '#8a8290', 2);
    for (let i = 0; i < 46; i++) { const x = 270 + r() * 1380, y = 210 + r() * 570; K.line(c, r, [[x, y], [x + 20 + r() * 50, y + r() * 6]], 1.5, 'rgba(0,0,0,0.25)', 1); }
    for (let i = 0; i < 7; i++) { const x = 300 + r() * 1320, y = 230 + r() * 530; K.blob(c, r, x, y, 5, 5, '#17131f', 0); K.ring(c, r, x, y, 9, 9, 6, 6, '#57505c', 0); }   // d'anciens impacts
    // le rail de l'œil d'or, en haut : une tringle de laiton sur deux équerres
    K.line(c, r, [[TIR.gold[0] - 60, TIR.gold[2] + 34], [TIR.gold[1] + 60, TIR.gold[2] + 34]], 9, INK, 1); K.line(c, r, [[TIR.gold[0] - 60, TIR.gold[2] + 33], [TIR.gold[1] + 60, TIR.gold[2] + 33]], 5, L.BRASS, 1);
    applique(c, 5611, 112, 430); applique(c, 5612, 1808, 430);
    // le comptoir, tout en bas : bois, tablette claire, tringle de laiton, les balles debout et un bocal de dents
    box(c, r, -10, 952, 1930, 1090, L.WOOD, 6); for (let x = 30; x < 1920; x += 236) box(c, r, x, 990, x + 200, 1074, '#57403a', 2.5);
    box(c, r, -20, 926, 1940, 956, '#e8dcc0', 5); box(c, r, -10, 956, 1930, 968, L.BRASS, 3);
    for (let i = 0; i < 9; i++) { const bx = 90 + i * 30, by = 926; box(c, r, bx - 7, by - 40, bx + 7, by, L.BRASS, 2.5); K.shape(c, r, [[bx - 7, by - 40], [bx, by - 58], [bx + 7, by - 40]], '#8a8290', 2.5); }
    (() => { const bx = 1790, by = 926; K.shape(c, r, [[bx - 34, by], [bx - 38, by - 84], [bx - 20, by - 100], [bx + 20, by - 100], [bx + 38, by - 84], [bx + 34, by]], 'rgba(190,220,225,0.5)', 3.5); box(c, r, bx - 24, by - 112, bx + 24, by - 98, L.BRASS, 3); for (let t = 0; t < 8; t++) dent(c, r, bx - 20 + (t % 3) * 20, by - 16 - Math.floor(t / 3) * 24, 0.26); })();
    guirlande(c, r, -20, 20, 640, 26, 40, 12); guirlande(c, r, 640, 26, 1280, 26, 36, 12); guirlande(c, r, 1280, 26, 1940, 20, 40, 12);
    // la lumière : la nuit du stand, trouée par les deux appliques et la rampe au-dessus du panneau
    P.lumiere(c, { ombre: '#241428', force: 0.62, haut: 0.3, bas: 0.25, feux: [{ x: 112, y: 420, r: 420, k: 1, c: '240,190,80', a: 0.3 }, { x: 1808, y: 420, r: 420, k: 1, c: '240,190,80', a: 0.3 }, { x: 960, y: 470, r: 1000, sy: 0.55, k: 0.85, c: '255,220,150', a: 0.1 }, { x: 960, y: 960, r: 1100, sy: 0.16, k: 0.6 }] });
    L.vignette(c, 0.5, 960, 500, 640, 1260);
  }
  // La Queue du Diable : il passe son derrière par le rideau, à droite ; sa queue traverse tout l'écran (dessinée par le jeu).
  const QUEUE = { x0: 220, x1: 1640, y: 560 };
  function queue(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    murHotel(c, r, 5620, 790, 880, { base: '#a63a2b', stripe: '#8c2e24', frise: 190 });
    // des cadres au mur : de petits portraits de famille, tous de dos
    [[330, 300], [1240, 286]].forEach((q, i) => { const rr = K.rnd(5630 + i), w = 150, h = 190; box(c, rr, q[0] - w / 2 + 8, q[1] - h / 2 + 10, q[0] + w / 2 + 8, q[1] + h / 2 + 10, 'rgba(20,12,18,0.5)', 0); box(c, rr, q[0] - w / 2, q[1] - h / 2, q[0] + w / 2, q[1] + h / 2, L.BRASS, 4.5); box(c, rr, q[0] - w / 2 + 16, q[1] - h / 2 + 16, q[0] + w / 2 - 16, q[1] + h / 2 - 16, '#e2d6b6', 3);
      K.blob(c, rr, q[0], q[1] + 4, 30, 36, FUR, 3.5); K.shape(c, rr, [[q[0] - 44, q[1] + 78], [q[0] - 30, q[1] + 34], [q[0] + 30, q[1] + 34], [q[0] + 44, q[1] + 78]], GREEN, 3.5); [-1, 1].forEach(sd => K.shape(c, rr, [[q[0] + sd * 16, q[1] - 24], [q[0] + sd * 34, q[1] - 66], [q[0] + sd * 26, q[1] - 22]], OS, 3)); });
    applique(c, 5641, 760, 330); applique(c, 5642, 1500, 330);
    L.plaque(c, 5643, 760, 176, 520, 76, 'NE LA TOUCHE PAS', { size: 32, spacing: 5 });
    // la porte 145, entrouverte à droite : son derrière passe par la fente, robe verte et poil noir
    box(c, r, 1606, 196, 1930, 900, L.WOOD, 6); box(c, r, 1640, 230, 1930, 890, '#120a10', 4);
    K.blob(c, r, 1806, 590, 150, 196, FUR, 6); K.line(c, r, [[1806, 430], [1806, 750]], 4, FUR2, 2);
    for (let i = 0; i < 12; i++) { const a = r() * TAU, d = 60 + r() * 70; K.line(c, r, [[1806 + Math.cos(a) * d, 600 + Math.sin(a) * d * 1.2], [1806 + Math.cos(a) * (d + 16), 600 + Math.sin(a) * (d + 16) * 1.2]], 2.5, FUR2, 1); }
    K.shape(c, r, [[1650, 230], [1930, 230], [1930, 474], [1880, 444], [1806, 478], [1730, 444], [1650, 474]], GREEN, 5); K.shape(c, r, [[1650, 392], [1930, 388], [1930, 414], [1650, 418]], YELLOW, 4);
    K.shape(c, r, [[1600, 196], [1650, 210], [1650, 900], [1600, 900]], '#7d2a22', 5); K.blob(c, r, 1626, 560, 9, 9, L.BRASS, 2.5);
    L.plaque(c, 5644, 1770, 150, 120, 56, '145', { size: 26 });
    // la cheminée, tout le long du bas : un manteau de bois et de laiton, le feu dedans
    box(c, r, -10, 880, 1930, 1090, '#120a10', 0);
    for (let i = 0; i < 40; i++) { const x = i * 50 - 20, h = 70 + (i * 53 % 80); K.shape(c, r, [[x - 34, 1090], [x - 20, 1080 - h * 0.5], [x, 1080 - h], [x + 14, 1080 - h * 0.6], [x + 34, 1090]], i % 3 === 0 ? RED : i % 2 ? BRAISE : YELLOW, 3.5); }
    for (let i = 0; i < 26; i++) { const x = i * 78 + 10, h = 40 + (i * 37 % 46); K.shape(c, r, [[x - 22, 1090], [x - 10, 1080 - h * 0.5], [x, 1080 - h], [x + 10, 1080 - h * 0.6], [x + 22, 1090]], '#ffe9a8', 2); }
    box(c, r, -20, 864, 1940, 900, L.WOOD, 5); box(c, r, -20, 852, 1940, 868, '#e8dcc0', 4); box(c, r, -10, 900, 1930, 910, L.BRASS, 3);
    for (let x = 60; x < 1920; x += 180) { K.shape(c, r, [[x - 22, 900], [x + 22, 900], [x + 12, 1090], [x - 12, 1090]], '#2a1c1e', 4); K.blob(c, r, x, 936, 9, 9, L.BRASS, 2.5); }
    P.lumiere(c, { ombre: '#2a1024', force: 0.66, haut: 0.35, feux: [{ x: 760, y: 320, r: 440, k: 1, c: '240,190,80', a: 0.3 }, { x: 1500, y: 320, r: 440, k: 1, c: '240,190,80', a: 0.3 }, { x: 960, y: 1040, r: 1500, sy: 0.3, k: 1, c: '255,130,50', a: 0.42 }, { x: 960, y: 560, r: 1300, sy: 0.3, k: 0.5 }] });
    L.vignette(c, 0.5, 960, 540, 700, 1280);
  }
  // Tape-Diablotins : la table vue de dessus et de face, neuf trous. TAPE.holes = le centre de chaque trou, et son échelle.
  const TAPE = { holes: [] };
  [[330, 0.82], [560, 0.94], [810, 1.08]].forEach(row => [-1, 0, 1].forEach(k => TAPE.holes.push([960 + k * 400 * row[1], row[0], row[1]])));
  function tape(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    // le mur du fond, en haut : papier peint sauge, cimaise ; il tourne sur les côtés
    L.wallpaper(c, 5604, 0, 0, 1920, 1080, { base: '#7e8f72', baseA: 1, stripe: '#66785e', stripeA: 0.95, lineA: 0.4, motif: L.BRASS, step: 96 });
    for (let i = 0; i < 20; i++) K.almond(c, K.rnd(5660 + i), 48 + i * 96, 30 + (i % 2) * 8, 11, 6, YELLOW, 0, 1);
    L.plaque(c, 5661, 960, 132, 560, 50, 'NE TAPE PAS LA TAUPE', { size: 24, spacing: 4 });
    applique(c, 5662, 160, 150, 1.2); applique(c, 5663, 1760, 150, 1.2);
    // la table, en fuite : un plateau de vieux bois, bordé de laiton, sur son ombre
    K.shape(c, r, [[300, 214], [1620, 214], [1960, 1100], [-40, 1100]], 'rgba(20,12,18,0.5)', 0);
    K.shape(c, r, [[330, 200], [1590, 200], [1920, 1080], [0, 1080]], '#7a5632', 7);
    for (let i = 1; i < 8; i++) { const t = i / 8; K.line(c, r, [[lerp(330, 1590, t), 200], [lerp(0, 1920, t), 1080]], 3, BOIS2, 2); }
    for (let i = 0; i < 120; i++) { const yy = 230 + r() * 830, k = (yy - 200) / 880, xx = lerp(330, 0, k) + r() * lerp(1260, 1920, k); K.line(c, r, [[xx, yy], [xx + 6 * k, yy + 60 + 80 * k]], 1.6, 'rgba(40,24,16,0.4)', 1); }
    for (let i = 0; i < 14; i++) { const yy = 260 + r() * 760, k = (yy - 200) / 880, xx = lerp(330, 0, k) + 60 + r() * (lerp(1260, 1920, k) - 120); K.ring(c, r, xx, yy, 22 * (0.6 + k), 8 * (0.6 + k), 17 * (0.6 + k), 6 * (0.6 + k), 'rgba(40,24,16,0.28)', 0); }   // des ronds de verre
    box(c, r, 322, 160, 1598, 206, L.WOOD, 5); box(c, r, 330, 196, 1590, 208, L.BRASS, 3);
    [[330, 200, 0, 1080], [1590, 200, 1920, 1080]].forEach(q => { K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 16, INK, 1); K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 9, L.BRASS, 1); });
    // les neuf trous : cerclés de laiton, une braise au fond
    TAPE.holes.forEach((h, i) => { K.blob(c, K.rnd(4300 + i), h[0], h[1], 140 * h[2], 46 * h[2], '#0a0608', 6);
      c.save(); c.beginPath(); c.ellipse(h[0], h[1], 134 * h[2], 42 * h[2], 0, 0, TAU); c.clip(); L.glow(c, h[0], h[1] + 40 * h[2], 150 * h[2], 0.55, '200,50,30'); c.restore();
      K.ring(c, K.rnd(4320 + i), h[0], h[1], 154 * h[2], 56 * h[2], 140 * h[2], 46 * h[2], LAITON, 4); });
    P.lumiere(c, { ombre: '#16202a', force: 0.6, bas: 0.3, feux: [{ x: 160, y: 140, r: 420, k: 1, c: '240,190,80', a: 0.3 }, { x: 1760, y: 140, r: 420, k: 1, c: '240,190,80', a: 0.3 }, { x: 960, y: 560, r: 1150, sy: 0.6, k: 0.95, c: '255,220,150', a: 0.1 }] });
    L.vignette(c, 0.5, 960, 560, 720, 1300);
  }
  // Le bord avant d'un trou (repasse devant la bête qui sort) : 340 x 90, le centre du trou en (170, 10).
  function trouDevant(c, r) { c.save(); c.beginPath(); c.rect(0, 10, 340, 80); c.clip(); K.ring(c, r, 170, 10, 154, 56, 140, 46, LAITON, 4); c.restore(); }
  // Le Train fantôme : le tunnel noir, les rails qui filent vers le point de fuite (960, 470).
  const TRAIN = { vx: 960, vy: 470 };
  function train(c, r) {
    // le couloir du Carole, la nuit : les portes de chaque côté, les lampes du plafond, et les rails posés sur la moquette
    L.corridor(c, 5680, 0, -140, 1920, 1080);
    c.save(); c.globalCompositeOperation = 'soft-light'; c.fillStyle = 'rgba(255,205,120,0.6)'; c.fillRect(0, 0, 1920, 1080); c.restore(); // les murs prennent la lumière chaude des lampes
    for (let i = 0; i < 16; i++) { const t = Math.pow(i / 15, 2.2), y = lerp(486, 1080, t), hw = lerp(18, 700, t); K.line(c, r, [[960 - hw * 1.22, y], [960 + hw * 1.22, y]], 2 + t * 24, '#2a1c16', 1); }
    [-1, 1].forEach(sd => { K.line(c, r, [[960 + sd * 14, 484], [960 + sd * 700, 1080]], 15, INK, 1); K.line(c, r, [[960 + sd * 14, 484], [960 + sd * 700, 1080]], 8, '#8a8290', 1); });
    P.lumiere(c, { ombre: '#0e0714', force: 0.86, feux: [{ x: 960, y: 470, r: 360, k: 0.9, c: '200,40,40', a: 0.5 }, { x: 960, y: 60, r: 620, sy: 0.6, k: 0.75, c: '240,190,80', a: 0.22 }, { x: 960, y: 1000, r: 900, sy: 0.35, k: 0.6 }] });
    P.vignette(c, 0.7, 960, 500, 480, 1150, '0,0,0');
  }
  // Le Palais des Glaces : cinq miroirs en enfilade. GLACES.mirrors = le rectangle du verre de chacun.
  const GLACES = { mirrors: [] };
  for (let i = 0; i < 5; i++) GLACES.mirrors.push([110 + i * 350, 230, 300, 520]);
  function glaces(c, r) {
    if (window.foirePapier) c.drawImage(window.foirePapier, 0, 0, 1920, 1080);
    L.wallpaper(c, 5606, 0, 0, 1920, 716, {});
    box(c, r, -10, 708, 1930, 724, L.BRASS, 3.5); box(c, r, -10, 724, 1930, 800, L.WOOD, 4);
    for (let x = 30; x < 1920; x += 150) box(c, r, x, 736, x + 120, 788, null, 2);
    L.carpet(c, 5607, { vpx: 960, vpy: 420, yNear: 1080, yFar: 800, x0: 0, x1: 1920, a: 100, b: 0.09 });
    c.fillStyle = 'rgba(16,28,34,0.5)'; c.fillRect(0, 0, 1920, 1080);
    K.line(c, r, [[0, 800], [1920, 798]], 5, INK, 2);
    GLACES.mirrors.forEach((m, i) => { const rr = K.rnd(4500 + i); box(c, rr, m[0] - 6, m[1] - 6, m[0] + m[2] + 6, m[1] + m[3] + 6, '#9fc0c8', 0); P.ombre(c, m[0] + m[2] / 2, m[1] + m[3] + 40, 170, 22, 0.5); });
    guirlande(c, r, 0, 40, 960, 60, 60, 12); guirlande(c, r, 960, 60, 1920, 40, 60, 12);
    L.vignette(c, 0.6, 960, 520, 640, 1280);
  }
  // Le cadre d'un miroir, posé par-dessus le reflet (360 x 640 ; le verre de 300 x 520 commence en (30, 90)) : des cornes, un œil au fronton.
  function cadre(c, r) {
    c.save(); const o = [[6, 634], [6, 96], [60, 30], [180, 8], [300, 30], [354, 96], [354, 634]], i = [[330, 610], [330, 90], [30, 90], [30, 610]];
    K.wobblyPath(c, o.concat(i), r, 2, true); c.fillStyle = LAITON; c.fill('evenodd'); c.lineWidth = 6; c.strokeStyle = INK; c.lineJoin = 'round'; c.stroke(); c.restore();
    box(c, r, 30, 90, 330, 610, null, 5);
    K.almond(c, r, 180, 52, 40, 22, RED, 0, 0, 1);
    for (let k = 0; k < 6; k++) K.blob(c, r, 18, 150 + k * 84, 7, 7, SANG, 2), K.blob(c, r, 342, 150 + k * 84, 7, 7, SANG, 2);
    K.line(c, r, [[60, 560], [130, 130]], 5, 'rgba(255,255,255,0.35)', 2); K.line(c, r, [[96, 580], [150, 250]], 3, 'rgba(255,255,255,0.25)', 2);
  }
  // Le miroir qui se fend quand on a trouvé (ou raté) l'imposteur (300 x 520).
  function fissure(c, r) { const x = 150, y = 230; for (let i = 0; i < 9; i++) { const a = i / 9 * TAU + 0.4, l = 150 + (i * 37 % 110); K.line(c, r, [[x, y], [x + Math.cos(a) * l * 0.5 + 10, y + Math.sin(a) * l * 0.5], [x + Math.cos(a) * l, y + Math.sin(a) * l * 1.5]], 4, INK, 3); K.line(c, r, [[x + 2, y + 2], [x + Math.cos(a) * l * 0.5 + 12, y + Math.sin(a) * l * 0.5 + 2]], 1.5, '#ffffff', 2); } }
  // Le reflet d'un héros : sa carte, sans le cadre, cadrée sur lui (300 x 520). red : les yeux de la possession, le sourire de trop.
  function reflet(c, hero, red) {
    const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(hero, one.getContext('2d'), 'idle', 0.3, 0, 0);
    c.fillStyle = '#b9d2d6'; c.fillRect(0, 0, 300, 520);
    c.drawImage(one, 46, 84, 420, 600, -30, -10, 360, 514);
    c.fillStyle = 'rgba(120,170,180,0.28)'; c.fillRect(0, 0, 300, 520);
    if (red) { c.fillStyle = 'rgba(120,10,20,0.45)'; c.fillRect(0, 0, 300, 520); const r = K.rnd(77); K.line(c, r, [[60, 400], [110, 440], [150, 450], [190, 440], [240, 400]], 9, INK, 1); for (let i = 0; i < 7; i++) K.shape(c, r, [[78 + i * 22, 418 + Math.sin(i / 6 * Math.PI) * 26], [89 + i * 22, 446 + Math.sin(i / 6 * Math.PI) * 26], [100 + i * 22, 418 + Math.sin((i + 1) / 6 * Math.PI) * 26]], OS, 2); }
  }
  // La case de la carte : un chapiteau rouge, deux cornes (150 x 150).
  function caseFoire(c, r) {
    K.shape(c, r, [[22, 128], [30, 78], [75, 30], [120, 78], [128, 128]], RED, 5); for (let i = 0; i < 3; i++) K.shape(c, r, [[40 + i * 28, 128], [75, 30], [54 + i * 28, 128]], OS, 2.5);
    [-1, 1].forEach(sd => K.shape(c, r, [[75 + sd * 10, 34], [75 + sd * 34, 6], [75 + sd * 50, 30], [75 + sd * 30, 30]], OS, 3.5));
    K.shape(c, r, [[60, 128], [60, 96], [75, 84], [90, 96], [90, 128]], INK, 0); K.line(c, r, [[12, 130], [138, 130]], 5, INK, 1);
  }
  // Les étoiles d'un coup : pif (160 x 160).
  function pif(c, r, col) { const p = []; for (let i = 0; i < 16; i++) { const a = i / 16 * TAU, l = i % 2 ? 34 : 74; p.push([80 + Math.cos(a) * l, 80 + Math.sin(a) * l]); } K.shape(c, r, p, col || YELLOW, 5); }
  function viseur(c, r) { K.ring(c, r, 60, 60, 44, 44, 38, 38, OS, 3); [[60, 6, 60, 36], [60, 84, 60, 114], [6, 60, 36, 60], [84, 60, 114, 60]].forEach(l => K.line(c, r, [[l[0], l[1]], [l[2], l[3]]], 5, OS, 0.3)); K.blob(c, r, 60, 60, 5, 5, RED, 0); }
  function segment(c, r) { K.blob(c, r, 32, 32, 26, 26, '#4a4058', 5); K.blob(c, r, 26, 24, 8, 6, '#6f6480', 0); }
  function pointe(c, r) { K.shape(c, r, [[8, 60], [70, 14], [58, 50], [112, 60], [58, 70], [70, 106]], '#4a4058', 5); }
  function balle(c, r) { box(c, r, 10, 26, 30, 70, LAITON, 3.5); K.shape(c, r, [[10, 26], [20, 4], [30, 26]], '#8a8290', 3.5); }

  window.foire = { murHotel, applique, guirlande, box, porteVide, PORTES, anneauDiable, HEROS, SPECTRES, ALLEE, TIR, QUEUE, TAPE, TRAIN, GLACES, patte, coiffe, museau, bocal, diable, bonimenteur, diablotin, taupeTrou, spectre, dent, medaille, oeilCible, carabine, anneau, maillet, wagon, arche,
    allee, tir, queue, tape, trouDevant, train, glaces, cadre, fissure, reflet, caseFoire, pif, viseur, segment, pointe, balle, guirlande };
})();
