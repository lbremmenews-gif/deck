// « Finis ton assiette » : les maquettes de la refonte du possédé (13 décembre, demande de Loïc : « la partie du gameplay du traître
// est mauvaise, propose-moi quelque chose de génial »). Même main que la page noire (ombrekit.js), qu'on réutilise pour la feuille.
// window.ASSIETTE.mocks : nom -> fonction qui rend un canvas 1920 x 1080. Les images (médaillons des héros, captures) arrivent dans window.__img.
(function () {
  const K = window.inkKit, TAU = Math.PI * 2, O = window.OMBRE;
  const CREAM = '#efe4c8', RED = '#c2412b', OCHRE = '#e0ac35', NIGHT = '#17141d', BLOOD = '#8a281d', DIM = '#b9ac8f', INK = '#2a2433';
  const SERIF = '"Serif", Georgia, serif', SERIFB = '"SerifB", Georgia, serif', TITRE = '"Titre", Georgia, serif', FRAK = '"Frak", Georgia, serif';
  const IMG = n => window.__img[n];
  const mk = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; if (draw) draw(c.getContext('2d')); return c; };
  const sh = (x, r, pts, fill, lw, col, amp) => { K.wobblyPath(x, pts, r, amp === undefined ? 2 : amp, true); if (fill) { x.fillStyle = fill; x.fill(); } if (lw) { x.lineWidth = lw; x.strokeStyle = col || CREAM; x.lineJoin = 'round'; x.lineCap = 'round'; x.stroke(); } };
  const bl = (x, r, cx, cy, rx, ry, fill, lw, col) => sh(x, r, K.ellipsePts(cx, cy, rx, ry, 30), fill, lw, col);
  const ln = (x, r, pts, lw, col, amp) => K.line(x, r, pts, lw, col || CREAM, amp === undefined ? 1.5 : amp);
  const rect = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];
  function text(x, s, cx, cy, size, color, o) {
    o = o || {}; x.save(); x.fillStyle = color || CREAM; x.textAlign = o.align || 'center'; x.textBaseline = 'middle';
    let z = size; const fam = o.font || (o.plain || o.italic ? SERIF : SERIFB); const f = () => (o.italic ? 'italic ' : '') + z + 'px ' + fam;
    x.font = f(); try { x.letterSpacing = (o.spacing || 0) + 'px'; } catch (e) {}
    if (o.max) while (x.measureText(s).width > o.max && z > 8) { z--; x.font = f(); }
    x.fillText(s, cx, cy); x.restore();
  }
  // texte en paragraphe ; align 'left' ou 'center' ; renvoie la hauteur écrite
  function wrap(x, s, x0, y0, w, size, lh, color, o) {
    o = o || {}; x.save(); x.font = (o.italic ? 'italic ' : '') + size + 'px ' + (o.font || (o.bold ? SERIFB : SERIF)); x.fillStyle = color || CREAM; x.textBaseline = 'top';
    x.textAlign = o.align === 'center' ? 'center' : 'left';
    const lines = []; let cur = '';
    (s || '').split(' ').forEach(wd => { const t = cur ? cur + ' ' + wd : wd; if (x.measureText(t).width > w && cur) { lines.push(cur); cur = wd; } else cur = t; }); if (cur) lines.push(cur);
    lines.forEach((l, i) => x.fillText(l, o.align === 'center' ? x0 + w / 2 : x0, y0 + i * lh)); x.restore(); return lines.length * lh;
  }
  function eye(x, r, cx, cy, w, o) {
    o = o || {}; const h = w * 0.56;
    const top = [], bot = []; for (let k = 0; k <= 10; k++) { const t = k / 10, a = Math.PI * t; top.push([cx - w + 2 * w * t, cy - Math.sin(a) * h]); bot.push([cx + w - 2 * w * t, cy + Math.sin(a) * h * 0.86]); }
    sh(x, r, top.concat(bot.slice(1, -1)), o.white || CREAM, 0, null, 1);
    bl(x, r, cx + (o.look || 0) * h * 0.3, cy, h * 0.74, h * 0.8, o.iris || RED, 0);
    sh(x, r, [[cx + (o.look || 0) * h * 0.3, cy - h * 0.66], [cx + (o.look || 0) * h * 0.3 + h * 0.2, cy], [cx + (o.look || 0) * h * 0.3, cy + h * 0.66], [cx + (o.look || 0) * h * 0.3 - h * 0.2, cy]], NIGHT, 0, null, 0.6);
    K.wobblyPath(x, top.concat(bot.slice(1, -1)), r, 1, true); x.lineWidth = o.lw || Math.max(3, w * 0.085); x.strokeStyle = o.line || NIGHT; x.lineJoin = 'round'; x.stroke();
  }

  // ---------- la cuillère, posée le long de l'angle ang ; (cx, cy) = le creux ; len = longueur totale
  function spoon(x, r, cx, cy, ang, len, o) {
    o = o || {};
    x.save(); x.translate(cx, cy); x.rotate(ang);
    const bw = len * 0.19, bh = len * 0.125, hw0 = len * 0.022, hw1 = len * 0.05;
    const handle = [[bw * 0.8, -hw0], [len * 0.58, -hw0 * 1.1], [len * 0.9, -hw1], [len, -hw1 * 0.55], [len * 1.012, 0], [len, hw1 * 0.55], [len * 0.9, hw1], [len * 0.58, hw0 * 1.1], [bw * 0.8, hw0]];
    const bowl = K.ellipsePts(0, 0, bw, bh, 30);
    if (o.empty) {
      x.save(); x.globalAlpha = o.alpha || 0.38; x.setLineDash([7, 7]);
      K.wobblyPath(x, bowl, r, 1, true); x.lineWidth = 2.4; x.strokeStyle = o.line || CREAM; x.stroke();
      K.wobblyPath(x, handle, r, 0.8, true); x.stroke(); x.restore();
    } else {
      if (o.shadow !== false) { x.save(); x.globalAlpha = 0.45; x.filter = 'blur(4px)'; x.translate(4, 6); sh(x, r, bowl, '#000', 0); sh(x, r, handle, '#000', 0); x.restore(); }
      const fill = o.fill || '#ddd3bd', line = o.line || NIGHT, lw = o.lw || Math.max(2.5, len * 0.028);
      sh(x, r, handle, fill, lw, line, 0.8); sh(x, r, bowl, fill, lw, line, 1);
      sh(x, r, K.ellipsePts(bw * 0.86, 0, hw0 * 2.4, hw0 * 1.4, 10), fill, 0);   // la jonction
      // le creux : un peu plus sombre, et ce qu'il restait dedans
      x.save(); K.wobblyPath(x, bowl, r, 1, true); x.clip();
      const g = x.createRadialGradient(-bw * 0.2, -bh * 0.3, 2, 0, 0, bw * 1.1); g.addColorStop(0, 'rgba(255,255,255,0.5)'); g.addColorStop(1, 'rgba(60,50,70,0.35)'); x.fillStyle = g; x.fillRect(-bw, -bh, bw * 2, bh * 2);
      if (o.stain) { x.globalAlpha = 0.85; sh(x, r, K.ellipsePts(bw * 0.12, bh * 0.15, bw * 0.55, bh * 0.45, 14), o.stain, 0, null, 3); }
      x.restore();
      x.save(); x.globalAlpha = 0.65; ln(x, r, [[len * 0.36, -hw0 * 0.4], [len * 0.86, -hw1 * 0.5]], Math.max(1.5, len * 0.012), '#fffaf0', 0.4); x.restore();
    }
    x.restore();
  }
  // ---------- l'assiette d'enfant vue de dessus : bord large, filet rouge, petites étoiles ocre sur l'aile
  function plate(x, r, cx, cy, R) {
    x.save(); x.globalAlpha = 0.6; x.filter = 'blur(10px)'; bl(x, r, cx + 8, cy + 14, R, R * 0.98, '#000', 0); x.restore();
    bl(x, r, cx, cy, R, R, '#e9dcbd', 0);
    x.save(); K.wobblyPath(x, K.ellipsePts(cx, cy, R, R, 30), r, 2, true); x.clip();
    const g = x.createRadialGradient(cx - R * 0.3, cy - R * 0.35, R * 0.1, cx, cy, R * 1.05); g.addColorStop(0, 'rgba(255,250,236,0.9)'); g.addColorStop(1, 'rgba(160,140,110,0.5)'); x.fillStyle = g; x.fillRect(cx - R, cy - R, R * 2, R * 2);
    if (window.__papier) { x.globalCompositeOperation = 'multiply'; x.globalAlpha = 0.35; x.drawImage(window.__papier, cx - R, cy - R, R * 2, R * 2); }
    x.restore();
    bl(x, r, cx, cy, R, R, null, 4, NIGHT);
    // le creux
    bl(x, r, cx, cy, R * 0.62, R * 0.62, 'rgba(120,100,80,0.16)', 2.5, 'rgba(23,20,29,0.55)');
    x.save(); x.globalAlpha = 0.9; bl(x, r, cx, cy, R * 0.82, R * 0.82, null, 3, RED); bl(x, r, cx, cy, R * 0.9, R * 0.9, null, 1.6, RED); x.restore();
    for (let k = 0; k < 12; k++) { const a = TAU * (k + 0.5) / 12 - Math.PI / 2, px = cx + Math.cos(a) * R * 0.71, py = cy + Math.sin(a) * R * 0.71, s = R * 0.035; sh(x, r, [[px, py - s * 2], [px + s * 0.6, py - s * 0.6], [px + s * 2, py], [px + s * 0.6, py + s * 0.6], [px, py + s * 2], [px - s * 0.6, py + s * 0.6], [px - s * 2, py], [px - s * 0.6, py - s * 0.6]], OCHRE, 0, null, 0.4); }
    // les restes au fond : trois traces rouges
    x.save(); x.globalAlpha = 0.5; ln(x, r, [[cx - R * 0.3, cy + R * 0.28], [cx - R * 0.05, cy + R * 0.36], [cx + R * 0.2, cy + R * 0.3]], R * 0.05, RED, 2); x.restore();
  }
  // ---------- un sceau de cire (comme ceux de la page noire)
  function seal(seed, art, size) {
    return mk(220, 220, x => {
      const r = K.rnd(seed), pts = []; for (let k = 0; k < 22; k++) { const a = TAU * k / 22, rr = 92 + (r() - 0.5) * 16 + (k % 5 === 0 ? 8 : 0); pts.push([110 + Math.cos(a) * rr, 112 + Math.sin(a) * rr]); }
      x.save(); x.globalAlpha = 0.55; x.filter = 'blur(6px)'; sh(x, r, pts.map(q => [q[0] + 4, q[1] + 8]), '#000', 0); x.restore();
      sh(x, r, pts, BLOOD, 0);
      x.save(); K.wobblyPath(x, pts, r, 2, true); x.clip();
      const g = x.createRadialGradient(84, 78, 10, 110, 112, 112); g.addColorStop(0, 'rgba(226,96,70,0.95)'); g.addColorStop(0.55, 'rgba(176,52,38,0.6)'); g.addColorStop(1, 'rgba(90,20,16,0)'); x.fillStyle = g; x.fillRect(0, 0, 220, 220);
      x.restore();
      sh(x, r, pts, null, 5, '#2a0c0a');
      x.save(); x.globalAlpha = 0.55; bl(x, r, 110, 112, 74, 74, null, 2.5, '#f2b8a0'); x.restore();
      x.save(); x.globalAlpha = 0.35; ln(x, r, [[58, 62], [78, 46], [104, 38]], 5, '#ffd9c8', 0.8); x.restore();
      x.save(); x.translate(110, 112); art(x, r); x.restore();
    });
  }
  const BETISE_ART = {
    // La Ronce : une tige qui s'enroule, des épines, une mûre
    ronce: (x, r) => {
      const st = []; for (let k = 0; k <= 24; k++) { const t = k / 24, a = t * TAU * 0.95 + 2.2, rr = 52 - t * 34; st.push([Math.cos(a) * rr, Math.sin(a) * rr + 4]); }
      ln(x, r, st, 7, CREAM, 0.6);
      for (let k = 2; k < 23; k += 3) { const p = st[k], q = st[k + 1], dx = q[0] - p[0], dy = q[1] - p[1], L = Math.hypot(dx, dy) || 1, nx = -dy / L, ny = dx / L, sd = k % 2 ? 1 : -1; sh(x, r, [[p[0] + nx * 3 * sd, p[1] + ny * 3 * sd], [p[0] + nx * 15 * sd + dx * 0.3, p[1] + ny * 15 * sd + dy * 0.3], [q[0] + nx * 3 * sd, q[1] + ny * 3 * sd]], CREAM, 0, null, 0.5); }
      [[-10, -6], [-2, 2], [-14, 6], [-4, 12]].forEach(q => bl(x, r, q[0] + 6, q[1] - 2, 7, 7, NIGHT, 2.5, CREAM));
      sh(x, r, [[34, -30], [56, -46], [48, -20]], OCHRE, 3, CREAM, 0.6);
    },
    // Le Mauvais Œil : l'œil qui regarde de côté, et la flèche qui part vers sa victime
    oeil: (x, r) => {
      eye(x, r, -6, -12, 36, { line: CREAM, lw: 3.5, white: '#e9dcc0', look: 1 });
      ln(x, r, [[-34, 34], [-6, 46], [26, 44], [48, 30]], 6, OCHRE, 0.8); sh(x, r, [[40, 18], [62, 22], [50, 42]], OCHRE, 0);
    },
    // Le Piège : la mâchoire d'un piège à loup ouverte
    piege: (x, r) => {
      const jaw = s => { const pts = []; for (let k = 0; k <= 8; k++) { const t = k / 8, a = Math.PI * t; pts.push([-48 + 96 * t, s * (6 + Math.sin(a) * 30)]); } return pts; };
      ln(x, r, jaw(-1), 6, CREAM, 0.6); ln(x, r, jaw(1), 6, CREAM, 0.6);
      for (let k = 1; k < 8; k++) { const t = k / 8, px = -48 + 96 * t, a = Math.PI * t, yy = 6 + Math.sin(a) * 30; sh(x, r, [[px - 6, -yy], [px, -yy + 13], [px + 6, -yy]], CREAM, 0, null, 0.4); sh(x, r, [[px - 6, yy], [px, yy - 13], [px + 6, yy]], CREAM, 0, null, 0.4); }
      bl(x, r, 0, 0, 9, 9, OCHRE, 3, CREAM); ln(x, r, [[-60, 0], [-48, 0]], 6); ln(x, r, [[48, 0], [62, 0]], 6);
      ln(x, r, [[0, 9], [0, 56]], 4, CREAM, 0.8); bl(x, r, 0, 60, 7, 5, null, 3, CREAM);
    },
    // le double fond d'un événement : une boîte dont le fond s'ouvre
    fond: (x, r) => {
      sh(x, r, [[-40, -30], [40, -30], [40, 26], [-40, 26]], '#3a1210', 5, CREAM);
      ln(x, r, [[-40, 26], [-18, 50]], 5); ln(x, r, [[40, 26], [18, 50]], 5); ln(x, r, [[-18, 50], [18, 50]], 3, CREAM, 0.6);
      [[-12, 40], [2, 56], [12, 44]].forEach(q => bl(x, r, q[0], q[1] + 8, 4, 4, OCHRE, 0));
      text(x, '?', 0, -2, 34, OCHRE);
    },
    // l'agneau : un innocent condamné
    agneau: (x, r) => {
      bl(x, r, -2, 6, 40, 28, CREAM, 0); [[-30, -8], [-12, -20], [10, -20], [28, -8], [34, 14], [-34, 16]].forEach(q => bl(x, r, q[0], q[1] + 6, 13, 13, CREAM, 0));
      bl(x, r, 40, -10, 14, 11, NIGHT, 3, CREAM); [[-22, 30], [-6, 32], [12, 32], [26, 30]].forEach(q => ln(x, r, [[q[0], q[1]], [q[0], q[1] + 18]], 5, CREAM, 0.5));
      ln(x, r, [[-50, -46], [50, 46]], 6, RED, 1);
    },
  };
  const SEALS = { ronce: () => seal(71, BETISE_ART.ronce), oeil: () => seal(77, BETISE_ART.oeil), boule: () => O.pieces.ombre_sceau_3(), piege: () => seal(83, BETISE_ART.piege), fond: () => seal(89, BETISE_ART.fond), agneau: () => seal(97, BETISE_ART.agneau) };

  // ---------- une bulle de murmure, à l'encre rouge (la tête est à (tx, ty))
  function whisper(x, r, x0, y0, w, h, tx, ty, lines) {
    const pts = rect(x0, y0, x0 + w, y0 + h);
    x.save(); x.globalAlpha = 0.5; x.filter = 'blur(6px)'; sh(x, r, pts.map(q => [q[0] + 5, q[1] + 8]), '#000', 0); x.restore();
    const bx = Math.max(x0 + 40, Math.min(x0 + w - 40, tx));
    const tail = ty < y0 ? [[bx - 18, y0 + 2], [tx, ty], [bx + 18, y0 + 2]] : [[bx - 18, y0 + h - 2], [tx, ty], [bx + 18, y0 + h - 2]];
    sh(x, r, tail, BLOOD, 4, CREAM, 0.8); sh(x, r, pts, BLOOD, 4, CREAM, 1.5); sh(x, r, tail.map((q, i) => i === 1 ? [q[0], q[1] + (ty < y0 ? 6 : -6)] : [q[0], q[1] + (ty < y0 ? 5 : -5)]), BLOOD, 0, null, 0.5);
    x.save(); K.wobblyPath(x, pts, r, 1.5, true); x.clip(); const g = x.createLinearGradient(0, y0, 0, y0 + h); g.addColorStop(0, 'rgba(255,170,140,0.18)'); g.addColorStop(1, 'rgba(0,0,0,0.12)'); x.fillStyle = g; x.fillRect(x0, y0, w, h); x.restore();
    eye(x, r, x0 + 40, y0 + h / 2, 20, { line: CREAM, lw: 2.5, white: '#e9dcc0' });
    lines.forEach((l, i) => text(x, l[0], x0 + 78, y0 + h / 2 + (i - (lines.length - 1) / 2) * 30, l[1] || 22, CREAM, { align: 'left', italic: 1, max: w - 96 }));
  }

  // ===================== (a) la nouvelle page noire : « Finis ton assiette »
  const BETISES = [
    ['ronce', 'La Ronce', 'EN COMBAT', 'Une Ronce pousse dans le deck d\'un héros. Elle pique à chaque tour où il l\'a en main, tant qu\'il ne l\'a pas arrachée.', 'fait'],
    ['oeil', 'Le Mauvais Œil', 'EN COMBAT', 'Ce tour-ci, l\'ange qui frappe le plus fort vise le héros de ton choix, et frappe moitié plus fort.', 'prête', 1],
    ['boule', 'La Boule troublée', 'SUR LA CARTE', 'La prochaine fois qu\'un autre Chef lit la boule, elle ment de 2 pas. Il n\'en sait rien.', 'prête'],
    ['piege', 'Le Piège', 'SUR LA CARTE', 'Une case voisine devient pire : l\'événement tourne mal, le combat devient un ange majeur. La table voit l\'ancienne case.', 'prête'],
  ];
  function mockPage() {
    return mk(1920, 1080, x => {
      const r = K.rnd(5);
      if (IMG('fond_combat')) { x.drawImage(IMG('fond_combat'), 0, 0, 1920, 1080); x.fillStyle = 'rgba(23,20,29,0.80)'; x.fillRect(0, 0, 1920, 1080); }
      else { x.fillStyle = '#cfc4a8'; x.fillRect(0, 0, 1920, 1080); x.fillStyle = 'rgba(29,26,35,0.78)'; x.fillRect(0, 0, 1920, 1080); }
      x.drawImage(O.pieces.ombre_page(), 210, 80);
      const X = v => 960 + v, Y = v => 540 + v;
      text(x, 'ONGLET', X(-34), Y(-350), 30, CREAM, { spacing: 7, align: 'right' }); text(x, 'SOMBRE', X(34), Y(-353), 30, CREAM, { spacing: 7, align: 'left' });
      text(x, 'Toi seul vois', X(-34), Y(-316), 16, DIM, { italic: 1, align: 'right' }); text(x, 'cette page.', X(34), Y(-319), 16, DIM, { italic: 1, align: 'left' });
      // ---- page de gauche : l'assiette
      text(x, 'SON ASSIETTE', X(-680), Y(-270), 15, RED, { spacing: 4, align: 'left' });
      text(x, 'ce que Melchisédech a mangé', X(-70), Y(-270), 14, DIM, { italic: 1, align: 'right' });
      const pcx = X(-385), pcy = Y(-52), R = 104, eaten = 5;
      plate(x, r, pcx, pcy, R);
      for (let k = 0; k < 12; k++) {
        const a = TAU * k / 12 - Math.PI / 2, d0 = R + 22;
        spoon(x, K.rnd(100 + k), pcx + Math.cos(a) * d0, pcy + Math.sin(a) * d0, a, 92, k < eaten ? { stain: k % 2 ? 'rgba(194,65,43,0.75)' : 'rgba(160,52,36,0.7)' } : { empty: 1 });
      }
      text(x, String(eaten), pcx, pcy - 10, 70, OCHRE);
      text(x, 'SUR 12', pcx, pcy + 38, 15, NIGHT, { spacing: 3 });
      wrap(x, 'Chaque Bêtise lui donne une cuillère. Au dernier combat, chaque cuillère devient une carte de plus dans sa main.', X(-680), Y(196), 600, 17, 24, CREAM);
      text(x, 'Si on te démasque, il en recrache la moitié.', X(-680), Y(258), 15, OCHRE, { italic: 1, align: 'left' });
      x.drawImage(O.pieces.ombre_filet(), X(-690), Y(278), 640, 20);
      text(x, 'SA FAIM', X(-680), Y(316), 15, RED, { spacing: 4, align: 'left' });
      spoon(x, K.rnd(3), X(-668), Y(358), -0.5, 56, { stain: 'rgba(194,65,43,0.75)' });
      spoon(x, K.rnd(4), X(-618), Y(358), -0.5, 56, { empty: 1, alpha: 0.55 });
      text(x, 'Cet étage, il a mangé 1 cuillère sur 2.', X(-560), Y(336), 19, CREAM, { align: 'left' });
      wrap(x, 'S\'il a encore faim à la Porte, il fait un caprice : il dit à toute la table un vrai indice sur toi.', X(-560), Y(352), 500, 15, 21, DIM, { italic: 1 });
      // ---- page de droite : les Bêtises
      text(x, 'TES BÊTISES', X(60), Y(-270), 15, RED, { spacing: 4, align: 'left' });
      text(x, 'une de chaque par étage', X(680), Y(-270), 14, DIM, { italic: 1, align: 'right' });
      BETISES.forEach((b, i) => {
        const cy = -186 + i * 118, done = b[4] === 'fait';
        x.save(); if (done) x.globalAlpha = 0.45; x.drawImage(SEALS[b[0]](), X(52), Y(cy - 52), 104, 104); x.restore();
        if (done) x.drawImage(O.pieces.ombre_fait(), X(52), Y(cy - 52), 104, 104);
        text(x, b[1], X(174), Y(cy - 34), 22, done ? DIM : CREAM, { align: 'left' });
        x.save(); x.font = 'bold 22px ' + SERIFB; const nw = x.measureText(b[1]).width; x.restore();
        text(x, b[2], X(174) + nw + 16, Y(cy - 33), 11, done ? DIM : STEELC, { align: 'left', spacing: 2 });
        if (b[5]) { x.save(); x.globalAlpha = 0.95; bl(x, K.rnd(40 + i), X(104), Y(cy), 62, 62, null, 4, RED); x.restore(); }
        text(x, done ? 'FAITE CET ÉTAGE' : 'PRÊTE', X(680), Y(cy - 34), 13, done ? DIM : OCHRE, { align: 'right', spacing: 2 });
        wrap(x, b[3], X(174), Y(cy - 16), 506, 15, 20.5, done ? DIM : CREAM);
      });
      text(x, 'La table voit qu\'une Bêtise a eu lieu. Jamais qui l\'a faite.', X(370), Y(250), 15, DIM, { italic: 1 });
      // le murmure, qui montre la bonne Bêtise (l'anneau rouge autour de son sceau)
      whisper(x, K.rnd(9), X(84), Y(282), 596, 66, X(150), Y(262), [['Une cuillère pour le Crapaud ? Il n\'a plus que 9 PV.', 20]]);
      // fermer
      sh(x, r, rect(X(-100), Y(374), X(100), Y(438)), CREAM, 5, NIGHT); text(x, 'FERMER', X(0), Y(407), 20, NIGHT, { spacing: 3 });
    });
  }
  const STEELC = '#9fb0c4';

  // ===================== (b) « Le Repas » : la table découvre tout ce que le possédé a fait
  function spoonCard(seed, cost, title1, title2, tag, effect, victim, sealName) {
    return mk(250, 372, x => {
      const r = K.rnd(seed);
      x.save(); x.globalAlpha = 0.55; x.filter = 'blur(8px)'; x.fillStyle = '#000'; x.fillRect(16, 22, 226, 344); x.restore();
      sh(x, r, rect(8, 8, 242, 362), INK, 0, null, 1.5);
      sh(x, r, rect(18, 18, 232, 352), CREAM, 0, null, 1.2);
      x.save(); K.wobblyPath(x, rect(18, 18, 232, 352), r, 1.2, true); x.clip();
      if (window.__papier) { x.globalCompositeOperation = 'multiply'; x.globalAlpha = 0.4; x.drawImage(window.__papier, 0, 0, 250, 372); x.globalCompositeOperation = 'source-over'; x.globalAlpha = 1; }
      const g = x.createRadialGradient(125, 160, 30, 125, 190, 230); g.addColorStop(0, 'rgba(255,255,255,0)'); g.addColorStop(1, 'rgba(120,96,70,0.28)'); x.fillStyle = g; x.fillRect(0, 0, 250, 372);
      x.restore();
      sh(x, r, rect(18, 18, 232, 352), null, 3, INK, 1.2);
      // le titre
      text(x, title1, 136, 44, 21, INK, { font: TITRE, max: 170 }); text(x, title2, 136, 70, 21, INK, { font: TITRE, max: 190 });
      // le coût
      bl(x, r, 34, 34, 21, 21, OCHRE, 3.5, INK); text(x, String(cost), 34, 35, 22, INK);
      // le dessin : la cuillère en travers, et la victime dans le creux
      sh(x, r, rect(32, 90, 218, 222), 'rgba(224,172,53,0.16)', 2.5, INK, 1);
      x.save(); K.wobblyPath(x, rect(32, 90, 218, 222), r, 1, true); x.clip();
      for (let k = 0; k < 9; k++) { const a = -Math.PI / 2 + (k - 4) * 0.22; x.save(); x.globalAlpha = 0.35; ln(x, r, [[150 + Math.cos(a) * 60, 140 + Math.sin(a) * 60], [150 + Math.cos(a) * 120, 140 + Math.sin(a) * 120]], 3, OCHRE, 0.5); x.restore(); }
      spoon(x, K.rnd(seed + 1), 152, 138, 2.42, 175, { fill: '#f6efdc', line: INK, lw: 3.5, stain: 'rgba(194,65,43,0.6)' });
      x.restore();
      if (victim && IMG('rond_' + victim)) x.drawImage(IMG('rond_' + victim), 112, 100, 78, 78);
      else if (sealName) x.drawImage(SEALS[sealName](), 112, 98, 80, 80);
      // la ligne de l'étage
      text(x, tag, 125, 240, 11.5, RED, { spacing: 1.5, max: 196 });
      x.save(); x.globalAlpha = 0.5; ln(x, r, [[44, 254], [206, 254]], 1.5, INK, 0.6); x.restore();
      wrap(x, effect.replace(/ :/g, '\u00a0:'), 34, 262, 182, 15, 19.5, INK, { align: 'center' });
      // le cartouche du bas
      text(x, 'MELCHISÉDECH', 125, 338, 10.5, INK, { spacing: 3 });
    });
  }
  const REPAS = [
    [1, 'Une cuillère', 'pour le Hibou', 'ÉTAGE 1 · LA RONCE', 'Une Ronce dans la pioche de chaque héros.', 'hibou', null],
    [1, 'Une cuillère', 'pour le Rat', 'ÉTAGE 1 · LE MAUVAIS ŒIL', 'Frappe le Rat deux fois : 2 × 12.', 'rat', null],
    [0, 'Une cuillère', 'pour la boule', 'ÉTAGE 1 · LA BOULE TROUBLÉE', 'Ses intentions restent cachées ce tour-ci.', null, 'boule'],
    [1, 'Une cuillère', 'pour le Crapaud', 'JUGEMENT · L\'AGNEAU', 'Vous l\'avez condamné à tort. Frappe le Crapaud : 25.', 'crapaud', null],
    [2, 'Une cuillère', 'pour le chemin', 'ÉTAGE 2 · LE PIÈGE', 'Un ange majeur descend l\'aider.', null, 'piege'],
    [1, 'Une cuillère', 'pour le Crapaud', 'ÉTAGE 2 · LE MAUVAIS ŒIL', 'Frappe le Crapaud deux fois : 2 × 12.', 'crapaud', null],
    [1, 'Une cuillère', 'pour la gourmandise', 'ÉTAGE 2 · LE DOUBLE FOND', 'Il se ressert : +2 Force jusqu\'à la fin du combat.', null, 'fond'],
  ];
  function mockRepas() {
    return mk(1920, 1080, x => {
      const r = K.rnd(17);
      if (IMG('fond_final')) x.drawImage(IMG('fond_final'), 0, 0, 1920, 1080); else { x.fillStyle = '#9b9488'; x.fillRect(0, 0, 1920, 1080); }
      x.fillStyle = 'rgba(16,13,20,0.84)'; x.fillRect(0, 0, 1920, 1080);
      const v = x.createRadialGradient(960, 540, 300, 960, 540, 1100); v.addColorStop(0, 'rgba(0,0,0,0)'); v.addColorStop(1, 'rgba(0,0,0,0.6)'); x.fillStyle = v; x.fillRect(0, 0, 1920, 1080);
      const tg = x.createLinearGradient(0, 0, 0, 300); tg.addColorStop(0, 'rgba(10,8,12,0.7)'); tg.addColorStop(1, 'rgba(10,8,12,0)'); x.fillStyle = tg; x.fillRect(0, 0, 1920, 300);
      // le titre
      text(x, 'Le Repas', 960, 150, 92, CREAM, { font: FRAK });
      x.save(); x.globalAlpha = 0.85; ln(x, r, [[760, 206], [1160, 206]], 3, RED, 1.2); x.restore();
      text(x, '« Il a bien mangé. Sept cuillères. Voyons pour qui. »', 960, 244, 24, DIM, { italic: 1 });
      // les cartes, en éventail
      const n = REPAS.length, cw = 250, gap = 14, total = n * cw + (n - 1) * gap, x0 = (1920 - total) / 2;
      REPAS.forEach((c, i) => {
        const t = (i - (n - 1) / 2) / ((n - 1) / 2), cx = x0 + i * (cw + gap) + cw / 2, cy = 600 + t * t * 34;
        x.save(); x.translate(cx, cy); x.rotate(t * 0.07); x.drawImage(spoonCard(300 + i * 13, c[0], c[1], c[2], c[3], c[4], c[5], c[6]), -cw / 2, -186); x.restore();
      });
      text(x, 'Chaque cuillère est une carte de plus dans sa main pour le dernier combat.', 960, 868, 24, CREAM);
      text(x, 'Toute la table découvre enfin ce que le possédé a fait, et à qui.', 960, 906, 19, DIM, { italic: 1 });
      sh(x, r, rect(860, 960, 1060, 1020), CREAM, 5, NIGHT); text(x, 'AU COMBAT', 960, 991, 20, NIGHT, { spacing: 3 });
    });
  }

  // ===================== (c) ce que voit toute la table : le Mauvais Œil en plein combat
  function mockOeil() {
    return mk(1920, 1080, x => {
      const r = K.rnd(29);
      if (IMG('fond_combat')) x.drawImage(IMG('fond_combat'), 0, 0, 1920, 1080);
      // l'ange du milieu tourne les yeux : un regard rouge, une flèche qui passe au-dessus de la table jusqu'au Crapaud
      x.save(); x.globalAlpha = 0.25; x.fillStyle = BLOOD; x.fillRect(0, 0, 1920, 1080); x.restore();
      const v = x.createRadialGradient(960, 520, 200, 960, 520, 1100); v.addColorStop(0, 'rgba(0,0,0,0)'); v.addColorStop(1, 'rgba(40,0,0,0.5)'); x.fillStyle = v; x.fillRect(0, 0, 1920, 1080);
      const path = []; for (let k = 0; k <= 40; k++) { const t = k / 40; path.push([1490 + (150 - 1490) * t, 236 - Math.sin(Math.PI * t) * 120 + t * 160]); }
      x.save(); x.shadowColor = 'rgba(0,0,0,0.6)'; x.shadowBlur = 10; x.setLineDash([22, 14]); K.line(x, r, path, 9, RED, 1); x.restore();
      sh(x, r, [[150 - 26, 372], [150 + 26, 372], [150, 412]], RED, 4, NIGHT, 0.6);
      // l'œil rouge au-dessus de l'ange
      eye(x, r, 1510, 206, 40, { line: NIGHT, lw: 4, white: CREAM, look: -1 });
      sh(x, r, rect(1572, 186, 1700, 228), CREAM, 4, NIGHT, 1); text(x, '+50 %', 1636, 208, 24, RED);
      // la cible : le Crapaud
      x.save(); x.globalAlpha = 0.9; bl(x, r, 138, 556, 108, 160, null, 7, RED); x.restore();
      // le bandeau que tout le monde lit
      sh(x, r, rect(520, 80, 1400, 186), CREAM, 4, NIGHT, 1.5);
      text(x, 'LE MAUVAIS ŒIL', 960, 112, 26, RED, { spacing: 5 });
      text(x, 'Les yeux de l\'ange se tournent vers le Crapaud. Quelqu\'un, à cette table, l\'a voulu.', 960, 156, 22, NIGHT, { italic: 1, max: 840 });
    });
  }

  window.ASSIETTE = { mocks: { finis_ton_assiette_page_noire: mockPage, le_repas_dernier_combat: mockRepas, mauvais_oeil_vu_par_la_table: mockOeil }, seals: SEALS, spoon, plate };
})();
