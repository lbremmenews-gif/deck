// Les lieux : décors et pièces des écrans hors combat (demande de Loïc du 9 décembre : « les menus font trop prototype »,
// « le Carole Hotel doit faire penser à un vieil hôtel de film d'horreur »). Même trait que les cartes : cards.js (inkKit) et ui.js (inkUI).
// Chaque fonction dessine sur un canevas 1920 x 1080. Les maquettes (drawLieuMock) posent par-dessus ce que le jeu affiche.
(function () {
  const K = window.inkKit, U = window.inkUI;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const NIGHT = '#1d1a23', NIGHT2 = '#2c2a33', GREY = '#cfc4a8', WOOD = '#3a2b2c', SAGE = '#9fb097', DUST = '#b9ac8f', BRASS = '#d9a531';
  const TITLE = '"Titre", Georgia, serif', TEXTE = '"Texte", Georgia, serif', SERIF = 'Georgia, "DejaVu Serif", serif';
  const box = (c, r, x0, y0, x1, y1, fill, lw) => K.shape(c, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  const quad = (c, r, p, fill, lw) => K.shape(c, r, p, fill, lw);
  function txt(c, s, x, y, size, o) {
    o = o || {}; c.save(); c.fillStyle = o.color || INK; c.textAlign = o.align || 'center'; c.textBaseline = 'middle';
    let z = size; const f = o.font || SERIF, w = o.plain ? '' : (o.italic ? 'italic ' : 'bold ');
    c.font = w + z + 'px ' + f; try { c.letterSpacing = (o.spacing || 0) + 'px'; } catch (e) {}
    if (o.max) while (c.measureText(s).width > o.max && z > 8) { z -= 1; c.font = w + z + 'px ' + f; }
    if (o.rot) { c.translate(x, y); c.rotate(o.rot); c.fillText(s, 0, 0); } else c.fillText(s, x, y); c.restore();
  }
  function wrap(c, s, x, y, size, maxW, lh, o) {
    o = o || {}; c.save(); c.font = (o.italic ? 'italic ' : o.bold ? 'bold ' : '') + size + 'px ' + (o.font || SERIF); c.fillStyle = o.color || INK; c.textAlign = o.align || 'center'; c.textBaseline = 'middle';
    const words = s.split(' '), lines = []; let cur = '';
    words.forEach(w => { const t = cur ? cur + ' ' + w : w; if (c.measureText(t).width > maxW && cur) { lines.push(cur); cur = w; } else cur = t; }); if (cur) lines.push(cur);
    lines.forEach((l, i) => c.fillText(l, x, y + (o.top ? i : i - (lines.length - 1) / 2) * lh)); c.restore(); return lines.length;
  }
  function putCard(c, name, x, y, w, rot, shade) {
    const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(name, one.getContext('2d'), 'idle', 0.3, 0, 0);
    const h = w * 800 / 512; c.save(); c.translate(x + w / 2, y + h / 2); c.rotate(rot || 0);
    if (shade !== 0) { c.globalAlpha = 0.3; c.fillStyle = INK; c.fillRect(-w / 2 + 8, -h / 2 + 10, w, h); c.globalAlpha = 1; }
    c.drawImage(one, -w / 2, -h / 2, w, h); c.restore(); return h;
  }
  function putFace(c, d, x, y, w, rot, seed) {
    const face = document.createElement('canvas'); face.width = 384; face.height = 600; U.cardFace(face.getContext('2d'), d, seed);
    const h = w * 600 / 384; c.save(); c.translate(x + w / 2, y + h / 2); c.rotate(rot || 0); c.globalAlpha = 0.3; c.fillStyle = INK; c.fillRect(-w / 2 + 7, -h / 2 + 9, w, h); c.globalAlpha = 1; c.drawImage(face, -w / 2, -h / 2, w, h); c.restore(); return h;
  }
  // Fusain : un voile sombre en dégradé (radial ou droit), pour creuser les coins et le fond des couloirs.
  function vignette(c, a, cx, cy, r0, r1) {
    c.save(); const g = c.createRadialGradient(cx || 960, cy || 520, r0 || 520, cx || 960, cy || 520, r1 || 1250);
    g.addColorStop(0, 'rgba(29,26,35,0)'); g.addColorStop(1, 'rgba(29,26,35,' + a + ')'); c.fillStyle = g; c.fillRect(0, 0, 1920, 1080); c.restore();
  }
  function glow(c, x, y, rad, a, col) {
    c.save(); const g = c.createRadialGradient(x, y, 4, x, y, rad); g.addColorStop(0, 'rgba(' + (col || '240,190,80') + ',' + a + ')'); g.addColorStop(1, 'rgba(' + (col || '240,190,80') + ',0)'); c.fillStyle = g; c.fillRect(x - rad, y - rad, rad * 2, rad * 2); c.restore();
  }

  // ---------- la moquette du Carole : un treillis de losanges, en perspective. Notre motif, pas celui d'un film. ----------
  // P(X, z) : X en pixels au premier plan, z la profondeur (1 = bas de l'écran). VP = point de fuite.
  function carpet(c, seed, o) {
    const r = K.rnd(seed), VPx = o.vpx, VPy = o.vpy, yN = o.yNear, yF = o.yFar, zF = (yN - VPy) / (yF - VPy);
    const P = (X, z) => [VPx + X / z, VPy + (yN - VPy) / z];
    c.save(); c.beginPath(); c.rect(o.x0, yF, o.x1 - o.x0, yN - yF + 4); c.clip();
    c.fillStyle = o.base || RED; c.fillRect(o.x0, yF, o.x1 - o.x0, yN - yF + 4);
    const a = o.a || 120, b = o.b || 0.085, span = Math.max(VPx - o.x0, o.x1 - VPx) * zF + a * 2;
    let row = 0;
    for (let z = zF + b; z > 0.86; z -= b, row++) {
      const k = 1 / z, lw = Math.max(1.2, 5 * k);
      for (let X = -span - (row % 2 ? a : 0); X < span; X += a * 2) {
        const p0 = P(X, z); if (p0[0] < o.x0 - 300 || p0[0] > o.x1 + 300) continue;
        const d = (aa, bb) => [P(X - aa, z), P(X, z + bb), P(X + aa, z), P(X, z - bb)];
        K.shape(c, r, d(a * 0.9, b * 0.9), o.c1 || BRASS, lw);
        K.shape(c, r, d(a * 0.56, b * 0.56), o.c2 || '#7d2a22', lw * 0.7);
        K.shape(c, r, d(a * 0.22, b * 0.22), o.c3 || WOOD, 0);
      }
    }
    c.restore();
  }

  // ---------- papier peint : rayures pâles et petits yeux fermés, comme un motif qui dort ----------
  function wallpaper(c, seed, x0, y0, x1, y1, o) {
    o = o || {}; const r = K.rnd(seed);
    c.save(); c.beginPath(); c.rect(x0, y0, x1 - x0, y1 - y0); c.clip();
    c.fillStyle = o.base || '#e2d6b6'; c.globalAlpha = o.baseA === undefined ? 0.75 : o.baseA; c.fillRect(x0, y0, x1 - x0, y1 - y0); c.globalAlpha = 1;
    const step = o.step || 96;
    for (let x = x0 + 20, i = 0; x < x1; x += step, i++) {
      c.globalAlpha = 0.55; K.line(c, r, [[x, y0], [x + 3, y1]], 26, o.stripe || SAGE, 2); c.globalAlpha = 1;
      K.line(c, r, [[x - 19, y0], [x - 17, y1]], 1.6, INK, 1.5); K.line(c, r, [[x + 19, y0], [x + 21, y1]], 1.6, INK, 1.5);
      for (let y = y0 + 40 + (i % 2) * 56; y < y1; y += 112) {
        const cx = x + step / 2;
        K.shape(c, r, [[cx, y - 15], [cx + 10, y], [cx, y + 15], [cx - 10, y]], o.motif || RED, 2);
      }
    }
    c.restore();
  }

  // Une applique : un petit abat-jour ocre et son halo.
  function sconce(c, seed, x, y, k) {
    const r = K.rnd(seed); k = k || 1;
    glow(c, x, y - 6 * k, 150 * k, 0.5);
    K.line(c, r, [[x, y + 30 * k], [x, y + 8 * k]], 4 * k, INK, 0.5);
    K.shape(c, r, [[x - 12 * k, y + 28 * k], [x + 12 * k, y + 28 * k], [x + 8 * k, y + 40 * k], [x - 8 * k, y + 40 * k]], WOOD, 3 * k);
    K.shape(c, r, [[x - 22 * k, y + 10 * k], [x + 22 * k, y + 10 * k], [x + 13 * k, y - 26 * k], [x - 13 * k, y - 26 * k]], BRASS, 4 * k);
  }
  // Une clé d'hôtel : anneau, tige, dents, et sa plaque à numéro.
  function key(c, r, x, y, k, col, num) {
    K.ring(c, r, x, y, 9 * k, 9 * k, 4 * k, 4 * k, col || BRASS, 2.2 * k);
    K.line(c, r, [[x, y + 9 * k], [x, y + 34 * k]], 3.4 * k, INK, 0.4); K.line(c, r, [[x, y + 26 * k], [x + 7 * k, y + 26 * k]], 3 * k, INK, 0.3); K.line(c, r, [[x, y + 33 * k], [x + 7 * k, y + 33 * k]], 3 * k, INK, 0.3);
    if (num !== undefined) { K.shape(c, r, [[x - 12 * k, y + 40 * k], [x + 12 * k, y + 40 * k], [x + 12 * k, y + 62 * k], [x, y + 70 * k], [x - 12 * k, y + 62 * k]], RED, 2.2 * k); txt(c, String(num), x, y + 52 * k, 13 * k, { color: CREAM }); }
  }
  // Le tableau des clés : des casiers numérotés. Des clés manquent : des chambres sont prises. On ne dit pas par qui.
  function keyRack(c, seed, x, y, cols, rows, cw, ch, o) {
    o = o || {}; const r = K.rnd(seed), w = cols * cw, h = rows * ch;
    box(c, r, x - 16, y - 16, x + w + 16, y + h + 16, WOOD, 6);
    box(c, r, x - 4, y - 4, x + w + 4, y + h + 4, '#57403a', 3);
    let n = o.first || 101;
    for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++, n++) {
      const cx = x + i * cw, cy = y + j * ch, gone = (o.gone || []).indexOf(n) >= 0, eye = (o.eyes || []).indexOf(n) >= 0;
      box(c, r, cx + 4, cy + 4, cx + cw - 4, cy + ch - 4, gone ? NIGHT : '#e8dcc0', 3);
      txt(c, String(n), cx + cw / 2, cy + 15, 12, { color: gone ? DUST : INK, spacing: 1 });
      if (eye) K.almond(c, r, cx + cw / 2, cy + ch * 0.6, 13, 8, RED, 0, 1);
      else if (!gone) { K.blob(c, r, cx + cw / 2, cy + 25, 2.5, 2.5, INK, 0); if (!o.loose) key(c, r, cx + cw / 2, cy + 33, 0.62, i % 3 === 1 ? '#c9bea2' : BRASS); }
      if ((o.mail || []).indexOf(n) >= 0) K.shape(c, r, [[cx + 8, cy + ch - 20], [cx + cw - 12, cy + ch - 24], [cx + cw - 10, cy + ch - 8], [cx + 9, cy + ch - 7]], CREAM, 2);
    }
  }
  // Une porte de chambre vue de face, avec son numéro et son carton à la poignée.
  function door(c, seed, x, y, w, h, num, o) {
    o = o || {}; const r = K.rnd(seed);
    box(c, r, x - w * 0.09, y - h * 0.04, x + w * 1.09, y + h, WOOD, 4 * (o.k || 1));
    box(c, r, x, y, x + w, y + h, o.fill || '#7d2a22', 4 * (o.k || 1));
    box(c, r, x + w * 0.16, y + h * 0.08, x + w * 0.84, y + h * 0.42, null, 2.4 * (o.k || 1)); box(c, r, x + w * 0.16, y + h * 0.52, x + w * 0.84, y + h * 0.92, null, 2.4 * (o.k || 1));
    if (num) { box(c, r, x + w * 0.32, y + h * 0.13, x + w * 0.68, y + h * 0.24, BRASS, 2); txt(c, String(num), x + w / 2, y + h * 0.19, h * 0.07, {}); }
    K.blob(c, r, x + w * 0.86, y + h * 0.5, w * 0.05, w * 0.05, BRASS, 2);
    if (o.tag) { K.shape(c, r, [[x + w * 0.78, y + h * 0.5], [x + w * 0.96, y + h * 0.5], [x + w * 0.96, y + h * 0.72], [x + w * 0.78, y + h * 0.72]], CREAM, 2); K.line(c, r, [[x + w * 0.82, y + h * 0.6], [x + w * 0.92, y + h * 0.6]], 1.6, RED, 0.3); K.line(c, r, [[x + w * 0.82, y + h * 0.65], [x + w * 0.92, y + h * 0.65]], 1.6, RED, 0.3); }
  }

  // ---------- le couloir : une enfilade de portes, la moquette qui file, et au bout, quelque chose qui regarde ----------
  function corridor(c, seed, x0, y0, x1, y1) {
    const r = K.rnd(seed), cx = (x0 + x1) / 2, vy = y0 + (y1 - y0) * 0.5, w = x1 - x0, h = y1 - y0;
    c.save(); c.beginPath(); c.rect(x0, y0, w, h); c.clip();
    // le fond : un rectangle au loin. Tout ce qui est sur un mur file vers lui.
    const fw = w * 0.12, fh = h * 0.15, fx0 = cx - fw, fx1 = cx + fw, fy0 = vy - fh, fy1 = vy + fh;
    const X = (s, t) => (s < 0 ? x0 + (fx0 - x0) * t : x1 + (fx1 - x1) * t), T = t => y0 + (fy0 - y0) * t, B = t => y1 + (fy1 - y1) * t, at = (t, f) => B(t) - (B(t) - T(t)) * f;
    // le plafond (sombre), le sol (la moquette), les deux murs (papier clair en haut, lambris sombre en bas)
    quad(c, r, [[x0, y0], [x1, y0], [fx1, fy0], [fx0, fy0]], '#a89c80', 0);
    carpet(c, seed + 1, { vpx: cx, vpy: vy, yNear: y1, yFar: fy1, x0: x0, x1: x1, a: w * 0.2, b: 0.16, base: RED });
    [-1, 1].forEach(s => {
      quad(c, r, [[X(s, 0), T(0)], [X(s, 1), T(1)], [X(s, 1), B(1)], [X(s, 0), B(0)]], '#e2d6b6', 0);
      c.save(); c.globalAlpha = 0.5; for (let k = 1; k < 7; k++) K.line(c, r, [[X(s, 0), at(0, 0.30 + k * 0.1)], [X(s, 1), at(1, 0.30 + k * 0.1)]], 5, SAGE, 0.8); c.restore();
      quad(c, r, [[X(s, 0), at(0, 0.26)], [X(s, 1), at(1, 0.26)], [X(s, 1), B(1)], [X(s, 0), B(0)]], WOOD, 0);
      K.line(c, r, [[X(s, 0), at(0, 0.26)], [X(s, 1), at(1, 0.26)]], 3, BRASS, 0.8);
    });
    // les arêtes : mur et plafond, mur et sol
    [-1, 1].forEach(s => { K.line(c, r, [[X(s, 0), T(0)], [X(s, 1), T(1)]], 4, INK, 1); K.line(c, r, [[X(s, 0), B(0)], [X(s, 1), B(1)]], 5, INK, 1); });
    // les portes : posées sur le sol, plaquées au mur, de plus en plus serrées
    [[0.10, 0.34], [0.46, 0.60], [0.68, 0.76], [0.82, 0.87], [0.91, 0.94]].forEach((d, i) => {
      [-1, 1].forEach(s => {
        const ta = d[0], tb = d[1], k = 1 - ta * 0.85, open = i === 2 && s > 0;
        // le chambranle, puis le battant
        const fr = 0.012 * (1 - ta);
        quad(c, r, [[X(s, ta - fr), at(ta - fr, 0.84)], [X(s, tb + fr), at(tb + fr, 0.84)], [X(s, tb + fr), B(tb + fr)], [X(s, ta - fr), B(ta - fr)]], WOOD, Math.max(1.2, 3.5 * k));
        quad(c, r, [[X(s, ta), at(ta, 0.80)], [X(s, tb), at(tb, 0.80)], [X(s, tb), B(tb)], [X(s, ta), B(ta)]], open ? NIGHT : '#8a2f25', Math.max(1.2, 3.5 * k));
        if (i < 3 && !open) {
          const tm = (ta + tb) / 2;
          // deux panneaux, la plaque du numéro, la poignée (du côté du fond)
          [[0.46, 0.72], [0.08, 0.38]].forEach(q => quad(c, r, [[X(s, ta + (tb - ta) * 0.2), at(ta + (tb - ta) * 0.2, q[1])], [X(s, tb - (tb - ta) * 0.2), at(tb - (tb - ta) * 0.2, q[1])], [X(s, tb - (tb - ta) * 0.2), at(tb - (tb - ta) * 0.2, q[0])], [X(s, ta + (tb - ta) * 0.2), at(ta + (tb - ta) * 0.2, q[0])]], null, Math.max(1, 2 * k)));
          K.blob(c, r, X(s, tm), at(tm, 0.76), 9 * k, 6 * k, BRASS, 1.6 * k);
          K.blob(c, r, X(s, tb - (tb - ta) * 0.1), at(tb, 0.42), 5 * k, 5 * k, BRASS, 1.6 * k);
        }
        if (open) { c.save(); c.globalAlpha = 0.5; quad(c, r, [[X(s, ta), B(ta)], [X(s, tb), B(tb)], [X(s, tb) - s * 60, B(tb) + 22], [X(s, ta) - s * 90, B(ta) + 30]], NIGHT, 0); c.restore(); }
      });
      // une lampe au plafond, par travée
      const tl = d[0] + 0.02, ly = T(tl), k = 1 - d[0] * 0.85; glow(c, cx, ly + 16 * k, 120 * k, 0.5); K.line(c, r, [[cx, ly - 2], [cx, ly + 12 * k]], 2.5 * k, INK, 0.3); K.shape(c, r, [[cx - 22 * k, ly + 28 * k], [cx + 22 * k, ly + 28 * k], [cx + 11 * k, ly + 12 * k], [cx - 11 * k, ly + 12 * k]], BRASS, 3 * k);
    });
    // le fond : noir, et un œil qui ne cligne pas
    box(c, r, fx0, fy0, fx1, fy1, NIGHT, 4);
    K.almond(c, r, cx, vy - 2, fw * 0.5, fw * 0.3, RED, 0, 1);
    // le fusain : plus c'est loin, plus c'est sombre
    const g = c.createRadialGradient(cx, vy, fw * 0.6, cx, vy, w * 0.75); g.addColorStop(0, 'rgba(29,26,35,0.66)'); g.addColorStop(0.4, 'rgba(29,26,35,0.30)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(x0, y0, w, h);
    c.restore();
    // l'encadrement : une arche de bois
    K.shape(c, r, [[x0 - 26, y1], [x0 - 26, y0 - 26], [x1 + 26, y0 - 26], [x1 + 26, y1], [x1, y1], [x1, y0], [x0, y0], [x0, y1]], WOOD, 5);
  }

  // Un tableau accroché de travers : un portrait dont il ne reste que l'œil.
  function portrait(c, seed, x, y, w, h, rot) {
    const r = K.rnd(seed); c.save(); c.translate(x, y); c.rotate(rot || 0);
    K.line(c, r, [[-w * 0.3, -h / 2], [0, -h / 2 - 34], [w * 0.3, -h / 2]], 2, INK, 0.5); K.blob(c, r, 0, -h / 2 - 34, 4, 4, INK, 0);
    box(c, r, -w / 2, -h / 2, w / 2, h / 2, BRASS, 5); box(c, r, -w / 2 + 12, -h / 2 + 12, w / 2 - 12, h / 2 - 12, NIGHT2, 3);
    K.blob(c, r, 0, h * 0.02, w * 0.2, h * 0.26, '#45424d', 2.5); K.shape(c, r, [[-w * 0.3, h / 2 - 12], [-w * 0.18, h * 0.2], [w * 0.18, h * 0.2], [w * 0.3, h / 2 - 12]], '#45424d', 2.5);
    K.almond(c, r, 0, -h * 0.02, w * 0.13, h * 0.07, RED, 0, 0);
    c.restore();
  }
  // Une plante verte qui a connu mieux.
  function plant(c, seed, x, y, k) {
    const r = K.rnd(seed);
    [[-52, -150, -0.5], [-20, -190, -0.15], [22, -180, 0.2], [56, -140, 0.55], [0, -120, 0]].forEach((l, i) => {
      K.line(c, r, [[x, y - 60 * k], [x + l[0] * 0.5 * k, y + l[1] * 0.6 * k], [x + l[0] * k, y + l[1] * k]], 3 * k, INK, 0.6);
      const ex = x + l[0] * k, ey = y + l[1] * k; c.save(); c.translate(ex, ey); c.rotate(l[2]); K.shape(c, r, [[0, 14 * k], [-13 * k, -6 * k], [0, -34 * k], [13 * k, -6 * k]], i === 3 ? '#8b7d4f' : GREEN, 3 * k); c.restore();
    });
    K.shape(c, r, [[x - 40 * k, y - 62 * k], [x + 40 * k, y - 62 * k], [x + 28 * k, y], [x - 28 * k, y]], RED, 5 * k); K.shape(c, r, [[x - 46 * k, y - 74 * k], [x + 46 * k, y - 74 * k], [x + 46 * k, y - 58 * k], [x - 46 * k, y - 58 * k]], RED, 4 * k);
  }
  // La sonnette de réception.
  function bell(c, seed, x, y, k) {
    const r = K.rnd(seed);
    K.blob(c, r, x, y, 42 * k, 8 * k, WOOD, 3 * k);
    K.shape(c, r, K.ellipsePts(x, y - 4 * k, 32 * k, 30 * k, 16, Math.PI, Math.PI * 2).concat([[x + 32 * k, y - 4 * k]]), BRASS, 4 * k);
    K.blob(c, r, x, y - 38 * k, 6 * k, 5 * k, RED, 2.5 * k);
  }
  // Un chariot à bagages : arceau de laiton, valises empilées.
  function luggage(c, seed, x, y, k) {
    const r = K.rnd(seed);
    K.line(c, r, [[x - 70 * k, y - 20 * k], [x - 70 * k, y - 250 * k], [x - 30 * k, y - 290 * k], [x + 30 * k, y - 290 * k], [x + 70 * k, y - 250 * k], [x + 70 * k, y - 20 * k]], 7 * k, INK, 0.6);
    K.line(c, r, [[x - 70 * k, y - 20 * k], [x - 70 * k, y - 250 * k], [x - 30 * k, y - 290 * k], [x + 30 * k, y - 290 * k], [x + 70 * k, y - 250 * k], [x + 70 * k, y - 20 * k]], 3 * k, BRASS, 0.2);
    box(c, r, x - 62 * k, y - 96 * k, x + 62 * k, y - 28 * k, '#7d2a22', 4 * k); box(c, r, x - 50 * k, y - 150 * k, x + 44 * k, y - 98 * k, BLUE, 4 * k); box(c, r, x - 30 * k, y - 190 * k, x + 36 * k, y - 152 * k, BRASS, 4 * k);
    K.line(c, r, [[x - 20 * k, y - 96 * k], [x - 20 * k, y - 28 * k]], 3 * k, INK, 0.3); K.line(c, r, [[x + 20 * k, y - 96 * k], [x + 20 * k, y - 28 * k]], 3 * k, INK, 0.3);
    K.shape(c, r, [[x + 6 * k, y - 130 * k], [x + 28 * k, y - 130 * k], [x + 28 * k, y - 114 * k], [x + 6 * k, y - 114 * k]], CREAM, 2 * k);
    box(c, r, x - 84 * k, y - 28 * k, x + 84 * k, y - 14 * k, WOOD, 4 * k); K.blob(c, r, x - 60 * k, y - 4 * k, 11 * k, 11 * k, NIGHT2, 3 * k); K.blob(c, r, x + 60 * k, y - 4 * k, 11 * k, 11 * k, NIGHT2, 3 * k);
  }
  // L'enseigne : des lettres dans des cases à ampoules, le L est mort. Elle pend à deux chaînes.
  function hotelSign(c, seed, cx, y, k, label, deadAt) {
    const r = K.rnd(seed), s = label || 'CAROLE HOTEL', cw = 44 * k; if (deadAt === undefined) deadAt = 4;
    const w = s.length * cw + 40 * k, x0 = cx - w / 2, h = 96 * k;
    [x0 + 60 * k, x0 + w - 60 * k].forEach(x => { for (let yy = y - 44 * k; yy < y; yy += 11 * k) K.blob(c, r, x, yy + 4 * k, 3.4 * k, 5 * k, null, 2); });
    box(c, r, x0 + 8, y + 10, x0 + w + 8, y + h + 10, INK, 0);
    box(c, r, x0, y, x0 + w, y + h, NIGHT2, 6 * k); box(c, r, x0 + 10 * k, y + 10 * k, x0 + w - 10 * k, y + h - 10 * k, null, 2.5);
    for (let i = 0; i <= 26; i++) { const bx = x0 + 16 * k + (w - 32 * k) * i / 26; [y + 5 * k, y + h - 5 * k].forEach((by, j) => { const dead = (i * 7 + j * 3) % 11 === 0; K.blob(c, r, bx, by, 3.6 * k, 3.6 * k, dead ? '#57534f' : YELLOW, 1.2); }); }
    s.split('').forEach((ch, i) => { if (ch === ' ') return; const lx = x0 + 20 * k + cw * (i + 0.5), dead = i === deadAt; if (!dead) glow(c, lx, y + h / 2, 34 * k, 0.35); txt(c, ch, lx, y + h / 2 + 2, 52 * k, { color: dead ? '#4b4750' : YELLOW, font: TITLE }); });
  }
  // Une plaque de laiton vissée : le nom d'un service, d'un personnage, d'un bouton.
  function plaque(c, seed, cx, cy, w, h, label, o) {
    o = o || {}; const r = K.rnd(seed);
    box(c, r, cx - w / 2 + 5, cy - h / 2 + 6, cx + w / 2 + 5, cy + h / 2 + 6, INK, 0);
    box(c, r, cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2, o.fill || BRASS, 4.5);
    box(c, r, cx - w / 2 + 7, cy - h / 2 + 7, cx + w / 2 - 7, cy + h / 2 - 7, null, 1.6);
    [[-1, -1], [1, -1], [1, 1], [-1, 1]].forEach(q => K.blob(c, r, cx + q[0] * (w / 2 - 15), cy + q[1] * (h / 2 - 15), 2.6, 2.6, INK, 0));
    if (label) txt(c, label, cx, cy + (o.sub ? -h * 0.13 : 1), o.size || h * 0.36, { spacing: o.spacing === undefined ? 3 : o.spacing, max: w - 46, color: o.color || INK, font: o.font });
    if (o.sub) txt(c, o.sub, cx, cy + h * 0.24, o.subSize || h * 0.22, { plain: 1, italic: 1, max: w - 46, color: o.color || INK });
  }
  // Un carton « Ne pas déranger » pendu à une poignée : la forme de nos fiches et de nos bulletins.
  function hanger(c, seed, cx, y, w, h, fill) {
    const r = K.rnd(seed); const x0 = cx - w / 2, x1 = cx + w / 2;
    K.shape(c, r, [[x0 + 5, y + 6], [x1 + 5, y + 6], [x1 + 5, y + h + 6], [x0 + 5, y + h + 6]], INK, 0);
    K.shape(c, r, [[x0, y + w * 0.16], [x0 + w * 0.16, y], [x1 - w * 0.16, y], [x1, y + w * 0.16], [x1, y + h], [x0, y + h]], fill || CREAM, 5);
    K.blob(c, r, cx, y + w * 0.3, w * 0.17, w * 0.17, NIGHT, 4);
  }

  // ---------- LE HALL DU CAROLE : le décor entier (derrière les cartes) ----------
  const HALL = { junction: 640, ground: 812 };
  function hotelHall(c, o) {
    o = o || {}; const r = K.rnd(1401), J = HALL.junction;
    // le mur : papier peint, cimaise, lambris sombre
    wallpaper(c, 1402, 0, 60, 1920, J - 86, {});
    box(c, r, -10, J - 92, 1930, J - 76, BRASS, 3.5);
    box(c, r, -10, J - 76, 1930, J, WOOD, 4);
    for (let x = 30; x < 1920; x += 150) box(c, r, x, J - 64, x + 120, J - 12, null, 2);
    // la moquette
    carpet(c, 1403, { vpx: 960, vpy: 300, yNear: 1080, yFar: J, x0: 0, x1: 1920, a: 92, b: 0.074 });
    c.save(); const gf = c.createLinearGradient(0, J, 0, 1080); gf.addColorStop(0, 'rgba(29,26,35,0.30)'); gf.addColorStop(0.35, 'rgba(29,26,35,0.05)'); gf.addColorStop(1, 'rgba(29,26,35,0.42)'); c.fillStyle = gf; c.fillRect(0, J, 1920, 1080 - J); c.restore();
    K.line(c, r, [[-10, J], [960, J + 2], [1930, J]], 6, INK, 1.5);
    // à gauche : le couloir
    corridor(c, 1410, 170, 150, 650, J - 6);
    plaque(c, 1411, 410, 112, 300, 40, 'CHAMBRES 101 À 144', { size: 15, spacing: 2 });
    sconce(c, 1412, 86, 300, 1.1); sconce(c, 1413, 730, 290, 1.1);
    // o.toys : les pièces qu'on peut cliquer dans le jeu (tableau, plante, clés) ne sont pas dans le décor, elles sont exportées à part (lieuxkit.js)
    if (!o.toys) { portrait(c, 1414, 838, 300, 100, 124, 0.06); plant(c, 1415, 906, J + 70, 1.0); }
    // à droite : le tableau des clés, derrière la réception
    keyRack(c, 1420, 1290, 110, 9, 3, 56, 74, { first: 101, gone: [103, 108, 112, 117, 121, 126], eyes: [112], mail: [105, 119, 124], loose: !!o.toys });
    sconce(c, 1421, 1856, 300, 1.1);
    // l'ombre du haut et des coins
    vignette(c, 0.5, 960, 560, 560, 1300);
    c.save(); const g = c.createLinearGradient(0, 60, 0, 300); g.addColorStop(0, 'rgba(29,26,35,0.38)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(0, 60, 1920, 240); c.restore();
  }
  // Le comptoir de la réception : il passe DEVANT les cartes de la Taupe et de Salem (ils sont derrière leur comptoir).
  function hotelDesk(c, o) {
    o = o || {}; const r = K.rnd(1431), x0 = 944, x1 = 1760, top = 672, bot = 838;
    box(c, r, x0 + 10, top + 14, x1 + 12, bot + 12, INK, 0);
    box(c, r, x0, top + 22, x1, bot, WOOD, 6);
    for (let i = 0; i < 4; i++) { const px = x0 + 22 + i * 200; box(c, r, px, top + 44, px + 172, bot - 18, '#57403a', 2.5); }
    box(c, r, x0 - 14, top, x1 + 14, top + 26, '#e8dcc0', 5);
    box(c, r, x0, bot - 8, x1, bot + 4, BRASS, 3);
    // sur le comptoir : la sonnette, le registre, le téléphone
    if (!o.toys) bell(c, 1432, 1346, top - 2, 0.95);
    K.shape(c, r, [[1700, top - 6], [1790, top - 12], [1794, top + 4], [1704, top + 8]], CREAM, 3.5); K.line(c, r, [[1714, top - 4], [1778, top - 8]], 1.6, INK, 0.3); K.line(c, r, [[1716, top + 1], [1760, top - 2]], 1.6, RED, 0.3);
  }

  // Un ticket : le bouton de papier du jeu. Coins échancrés, ombre d'encre décalée.
  function ticket(c, seed, cx, cy, w, h, label, o) {
    o = o || {}; const r = K.rnd(seed), n = Math.min(12, h * 0.22), x0 = cx - w / 2, x1 = cx + w / 2, y0 = cy - h / 2, y1 = cy + h / 2;
    const pts = d => [[x0 + n + d, y0 + d], [x1 - n + d, y0 + d], [x1 + d, y0 + n + d], [x1 + d, y1 - n + d], [x1 - n + d, y1 + d], [x0 + n + d, y1 + d], [x0 + d, y1 - n + d], [x0 + d, y0 + n + d]];
    K.shape(c, r, pts(6), INK, 0); K.shape(c, r, pts(0), o.fill || CREAM, o.lw || 4.5);
    if (o.rule !== 0) K.shape(c, r, [[x0 + n + 4, y0 + 6], [x1 - n - 4, y0 + 6], [x1 - 6, y0 + n + 4], [x1 - 6, y1 - n - 4], [x1 - n - 4, y1 - 6], [x0 + n + 4, y1 - 6], [x0 + 6, y1 - n - 4], [x0 + 6, y0 + n + 4]], null, 1.4);
    if (label) txt(c, label, cx, cy + 1, o.size || h * 0.4, { spacing: o.spacing === undefined ? 3 : o.spacing, max: w - 34, color: o.color || INK, font: o.font });
  }
  // Une feuille posée : papier crème, bord un peu de travers, ombre. tape : un bout de ruban adhésif en haut. pin : une punaise.
  function sheet(c, seed, x0, y0, x1, y1, o) {
    o = o || {}; const r = K.rnd(seed), j = () => (r() - 0.5) * (o.jit === undefined ? 8 : o.jit);
    const pts = [[x0 + j(), y0 + j()], [x1 + j(), y0 + j()], [x1 + j(), y1 + j()], [x0 + j(), y1 + j()]];
    c.save(); c.globalAlpha = 0.35; K.shape(c, r, pts.map(q => [q[0] + 9, q[1] + 11]), INK, 0); c.restore();
    K.shape(c, r, pts, o.fill || '#f2e9d2', o.lw === undefined ? 4 : o.lw);
    if (o.tape) { c.save(); c.translate((x0 + x1) / 2, y0 + 2); c.rotate(-0.04); c.globalAlpha = 0.85; box(c, r, -46, -13, 46, 13, '#d8c98f', 2); c.restore(); }
    if (o.pin) { K.blob(c, r, (x0 + x1) / 2 + 3, y0 + 17, 9, 5, 'rgba(21,19,26,0.35)', 0); K.blob(c, r, (x0 + x1) / 2, y0 + 12, 9, 9, o.pin === true ? RED : o.pin, 3); }
  }
  // Le titre d'un écran : un cartouche de carte (double filet, nom en capitales espacées, un œil de chaque côté).
  function cartouche(c, seed, cx, cy, w, h, label, o) {
    o = o || {}; const r = K.rnd(seed);
    box(c, r, cx - w / 2 + 6, cy - h / 2 + 8, cx + w / 2 + 6, cy + h / 2 + 8, INK, 0);
    box(c, r, cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2, o.fill || CREAM, 5.5); box(c, r, cx - w / 2 + 9, cy - h / 2 + 9, cx + w / 2 - 9, cy + h / 2 - 9, null, 1.8);
    txt(c, label, cx, cy + 2, o.size || h * 0.46, { spacing: o.spacing === undefined ? 8 : o.spacing, max: w - 170, font: o.font, color: o.color });
    if (o.eyes !== 0) [-1, 1].forEach(sd => K.almond(c, r, cx + sd * (w / 2 - 50), cy, 22, 13, RED, 0, 1));
    if (o.num) { box(c, r, cx - 34, cy - h / 2 - 24, cx + 34, cy - h / 2 + 12, o.fill || CREAM, 4); txt(c, o.num, cx, cy - h / 2 - 5, 20, {}); }
  }
  // Une fiole toute simple.
  function flask(c, seed, x, y, k, col) {
    const r = K.rnd(seed);
    K.shape(c, r, [[x - 9 * k, y - 62 * k], [x + 9 * k, y - 62 * k], [x + 9 * k, y - 38 * k], [x + 26 * k, y - 6 * k], [x + 22 * k, y], [x - 22 * k, y], [x - 26 * k, y - 6 * k], [x - 9 * k, y - 38 * k]], '#e8f0ea', 4 * k);
    K.shape(c, r, [[x - 17 * k, y - 22 * k], [x + 17 * k, y - 22 * k], [x + 24 * k, y - 6 * k], [x + 20 * k, y - 2 * k], [x - 20 * k, y - 2 * k], [x - 24 * k, y - 6 * k]], col, 0);
    box(c, r, x - 11 * k, y - 72 * k, x + 11 * k, y - 60 * k, WOOD, 3 * k);
  }
  // Une étiquette de prix qui pend à sa ficelle.
  function priceTag(c, seed, x, y, price, ok, sold) {
    const r = K.rnd(seed); K.line(c, r, [[x - 30, y - 30], [x - 34, y]], 1.6, INK, 0.4);
    K.shape(c, r, [[x - 50, y - 18], [x + 30, y - 18], [x + 48, y], [x + 30, y + 18], [x - 50, y + 18]], sold ? GREY : ok ? YELLOW : GREY, 4); K.blob(c, r, x + 32, y, 4, 4, INK, 0);
    txt(c, sold ? 'vendu' : String(price), x - 10, y + 1, sold ? 17 : 24, { color: ok || sold ? INK : '#7a7264' });
  }
  // La boule de voyance sur son pied.
  function crystal(c, seed, x, y, k, label) {
    const r = K.rnd(seed);
    glow(c, x, y - 70 * k, 190 * k, 0.5, '140,120,230');
    K.shape(c, r, [[x - 62 * k, y], [x + 62 * k, y], [x + 40 * k, y - 30 * k], [x - 40 * k, y - 30 * k]], BRASS, 5 * k);
    K.blob(c, r, x, y - 92 * k, 74 * k, 74 * k, '#3b3470', 6 * k);
    c.save(); c.globalAlpha = 0.55; K.blob(c, r, x - 24 * k, y - 118 * k, 20 * k, 13 * k, '#b9b2ee', 0); c.restore();
    K.line(c, r, K.ellipsePts(x, y - 92 * k, 50 * k, 50 * k, 8, Math.PI * 1.05, Math.PI * 1.5), 3 * k, '#b9b2ee', 0.5);
    if (label) txt(c, label, x, y - 88 * k, 58 * k, { color: CREAM, font: TITLE });
  }

  // ---------- LE BAZAR DE SALEM : le décor de l'écran d'achat. Les places sont celles du jeu (CombatScreen.HotelV2.cs, DrawCounter). ----------
  // Vitrine des cartes : x 60 à 1384, planche à y 584 (les cartes y sont posées, leurs étiquettes pendent à y 622) ; la clé « une nuit de plus » pend à gauche (190, 380).
  // Armoire de droite : trois planches (y 352, 542, 732) pour les articles centrés à y 280, 470, 660 en x 1500 et 1700 ; étiquettes à y + 118.
  // Salem, assis : deux yeux, une cravate, la queue qui pend.
  function salem(c, seed, x, y) {
    const r = K.rnd(seed);
    K.line(c, r, [[x + 34, y - 6], [x + 70, y + 10], [x + 78, y + 60], [x + 66, y + 96]], 9, INK, 1);
    K.shape(c, r, [[x - 38, y], [x - 34, y - 50], [x - 22, y - 76], [x + 22, y - 76], [x + 34, y - 50], [x + 38, y]], '#0c0a10', 4);
    K.shape(c, r, [[x - 30, y - 70], [x - 34, y - 108], [x - 10, y - 90]], '#0c0a10', 3); K.shape(c, r, [[x + 30, y - 70], [x + 34, y - 108], [x + 10, y - 90]], '#0c0a10', 3);
    K.blob(c, r, x, y - 74, 30, 24, '#0c0a10', 3);
    K.almond(c, r, x - 12, y - 78, 8, 5.5, YELLOW, 0, 1); K.almond(c, r, x + 12, y - 78, 8, 5.5, YELLOW, 0, 1);
    K.shape(c, r, [[x - 5, y - 52], [x + 5, y - 52], [x + 3, y - 24], [x, y - 16], [x - 3, y - 24]], RED, 2);
  }
  const BAZAR = { rows: [280, 470, 660], cols: [1500, 1700] };
  function bazar(c, o) {
    o = o || {}; const r = K.rnd(1451);
    hotelHall(c); c.save(); c.globalAlpha = 0.8; c.fillStyle = NIGHT; c.fillRect(0, 0, 1920, 1080); c.restore();
    const cabinet = (x0, y0, x1, y1, boards, seed) => {
      box(c, r, x0 + 12, y0 + 14, x1 + 12, y1 + 14, '#0c0a10', 0);
      box(c, r, x0, y0, x1, y1, WOOD, 7);
      wallpaper(c, seed, x0 + 18, y0 + 18, x1 - 18, y1 - 18, { base: '#3a3440', baseA: 1, stripe: '#4a4350', motif: '#5c2c2c', step: 120 });
      box(c, r, x0 + 18, y0 + 18, x1 - 18, y1 - 18, null, 3);
      boards.forEach(y => { box(c, r, x0 + 6, y, x1 - 6, y + 24, '#57403a', 5); c.save(); c.globalAlpha = 0.35; c.fillStyle = '#0c0a10'; c.fillRect(x0 + 20, y + 26, x1 - x0 - 40, 16); c.restore(); });
    };
    // la vitrine des cartes
    cabinet(60, 196, 1384, 676, [584], 1452);
    K.line(c, r, [[190, 214], [190, 300]], 2.2, CREAM, 0.5); K.blob(c, r, 190, 214, 6, 6, BRASS, 2.5);
    // l'armoire aux petits articles
    cabinet(1392, 196, 1812, 836, BAZAR.rows.map(y => y + 72), 1454);
    plaque(c, 1455, 1556, 196, 290, 40, 'MENTIONS  ·  FIOLES  ·  OUBLI', { size: 13, spacing: 2 });
    glow(c, 1750, 150, 150, 0.16);
    if (!o.toys) salem(c, 1456, 1750, 190);
    vignette(c, 0.5, 960, 540, 640, 1300);
  }

  window.lieux = { salem, bazar, BAZAR, ticket, sheet, cartouche, flask, priceTag, crystal, NIGHT, NIGHT2, WOOD, BRASS, SAGE, DUST, GREY, TITLE, TEXTE, txt, wrap, box, putCard, putFace, vignette, glow, carpet, wallpaper, sconce, key, keyRack, door, corridor, portrait, plant, bell, luggage, hotelSign, plaque, hanger, hotelHall, hotelDesk, HALL };
})();
