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
      c.globalAlpha = o.stripeA === undefined ? 0.55 : o.stripeA; K.line(c, r, [[x, y0], [x + 3, y1]], 26, o.stripe || SAGE, 2); c.globalAlpha = 1;
      c.globalAlpha = o.lineA === undefined ? 1 : o.lineA; K.line(c, r, [[x - 19, y0], [x - 17, y1]], 1.6, INK, 1.5); K.line(c, r, [[x + 19, y0], [x + 21, y1]], 1.6, INK, 1.5); c.globalAlpha = 1;
      if (!o.noMotif) for (let y = y0 + 40 + (i % 2) * 56; y < y1; y += 112) {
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

  // ---------- LA TABLE DE LA CARTE : le décor de l'écran de la grande carte (CombatScreen.Grid.cs). ----------
  // Une table sombre ; dessus, la feuille de la carte (plateau, nom de l'étage, onglets des étages : x 22 à 880) et la feuille du Chef
  // (ce qu'il faut faire, la boule, ce qui a été dit : x 928 à 1900). Entre les deux, le carton du feutre et une bougie.
  // Tout ce qui s'écrit à l'encre dans le jeu reste sur du papier : rien n'est à recolorer.
  const TABLE = { candle: [902, 800], pins: [[38, 90], [862, 90], [38, 1000], [862, 1000], [946, 999], [1882, 999]] };
  function tableCarte(c, paper, o) {
    o = o || {}; const r = K.rnd(1801);
    c.fillStyle = '#231f29'; c.fillRect(0, 0, 1920, 1080);
    c.save(); c.globalAlpha = 0.55;
    for (let y = 150; y < 1080; y += 170) K.line(c, r, [[0, y], [960, y + 6], [1920, y - 4]], 2.5, '#0f0d13', 3);
    for (let i = 0; i < 46; i++) { const x = r() * 1920, y = 70 + r() * 1000; K.line(c, r, [[x, y], [x + 60 + r() * 120, y + (r() - 0.5) * 6]], 1.4, '#0f0d13', 1); }
    c.restore();
    const leaf = (seed, pts, tint) => {
      c.save(); c.globalAlpha = 0.55; K.shape(c, K.rnd(seed), pts.map(q => [q[0] + 10, q[1] + 12]), '#0c0a10', 0); c.restore();
      c.save(); K.wobblyPath(c, pts, K.rnd(seed), 4, true); c.clip(); c.drawImage(paper, 0, 0, 1920, 1080); if (tint) { c.fillStyle = tint; c.fillRect(0, 0, 1920, 1080); } c.restore();
      K.shape(c, K.rnd(seed), pts, null, 5);
    };
    leaf(1802, [[22, 76], [300, 72], [600, 77], [878, 73], [881, 380], [876, 700], [880, 1014], [600, 1018], [300, 1013], [20, 1016], [24, 700], [19, 380]], 'rgba(196,160,98,0.10)');
    leaf(1803, [[928, 74], [1250, 78], [1580, 73], [1900, 76], [1897, 400], [1901, 720], [1898, 1015], [1580, 1012], [1250, 1017], [930, 1013], [926, 720], [931, 400]], null);
    // le carton du feutre, posé à cheval sur les deux feuilles
    sheet(c, 1804, 860, 172, 940, 302, { jit: 3, lw: 3.5 });
    // la bougie : une soucoupe de laiton, la cire qui a coulé, la mèche (la flamme est une pièce à part : on peut la souffler)
    const cx = TABLE.candle[0], by = TABLE.candle[1];
    c.save(); c.globalAlpha = 0.4; K.blob(c, r, cx + 6, by + 8, 36, 9, '#0c0a10', 0); c.restore();
    K.blob(c, r, cx, by, 31, 8, BRASS, 3.5);
    K.shape(c, r, [[cx - 14, by - 2], [cx - 13, by - 80], [cx - 6, by - 86], [cx + 7, by - 84], [cx + 14, by - 78], [cx + 14, by - 2]], '#efe6cc', 3.5);
    K.shape(c, r, [[cx - 14, by - 62], [cx - 20, by - 44], [cx - 17, by - 30], [cx - 13, by - 40]], '#efe6cc', 2.5); K.shape(c, r, [[cx + 14, by - 70], [cx + 19, by - 50], [cx + 15, by - 44]], '#efe6cc', 2.5);
    K.line(c, r, [[cx, by - 85], [cx + 1, by - 96]], 2.6, INK, 0.4);
    if (!o.toys) { flame(c, 1805, cx - 13, by - 136); TABLE.pins.forEach((q, i) => pin(c, 1810 + i, q[0], q[1])); }
  }
  // La flamme (26 x 44, sa base au milieu du bas) et la punaise (28 x 28 autour de son centre).
  function flame(c, seed, x, y) {
    const r = K.rnd(seed);
    K.shape(c, r, [[x + 13, y + 3], [x + 21, y + 21], [x + 20, y + 33], [x + 13, y + 41], [x + 6, y + 33], [x + 5, y + 21]], YELLOW, 2.5);
    K.shape(c, r, [[x + 13, y + 18], [x + 17, y + 29], [x + 13, y + 37], [x + 9, y + 29]], '#e8842c', 0);
  }
  function pin(c, seed, x, y) {
    const r = K.rnd(seed);
    c.save(); c.globalAlpha = 0.4; K.blob(c, r, x + 4, y + 5, 9, 6, '#0c0a10', 0); c.restore();
    K.blob(c, r, x, y, 9, 9, RED, 3); c.save(); c.globalAlpha = 0.5; K.blob(c, r, x - 3, y - 3, 2.6, 2.2, CREAM, 0); c.restore();
  }

  // ---------- LA SALLE DU PETIT-DÉJEUNER : le décor du tribunal (CombatScreen.VoteCards.cs, DrawTribunalCards). ----------
  // En haut le mur : la pendule, l'avis punaisé où s'écrivent le titre et le compte des bulletins (x 425 à 1495, y 80 à 312), la plaque de la salle.
  // En bas la table et sa nappe : les cartes des joueurs, leurs noms, leurs fiches. Tout ce qui s'écrit à l'encre reste sur du clair.
  const SALLE = { table: 372, gavel: [180, 850], cup: [1680, 836], pendulum: [1556, 222] };
  function salleTribunal(c, o) {
    o = o || {}; const r = K.rnd(1901), T = SALLE.table;
    if (!o.book) {
    wallpaper(c, 1902, 0, 60, 1920, T - 44, { baseA: 0.55, stripeA: 0.3, noMotif: 1 }); // un mur calme : les barres de vie des joueurs s'écrivent dessus, en haut à gauche
    box(c, r, -10, T - 50, 1930, T - 36, BRASS, 3.5); box(c, r, -10, T - 36, 1930, T, WOOD, 4);
    // la nappe : un vichy pâle, le bord de la table en haut
    c.save(); c.fillStyle = 'rgba(244,238,222,0.92)'; c.fillRect(0, T, 1920, 1080 - T);
    c.fillStyle = 'rgba(190,60,45,0.10)'; for (let x = 24; x < 1920; x += 104) c.fillRect(x, T, 30, 1080 - T); for (let y = T + 40; y < 1080; y += 104) c.fillRect(0, y, 1920, 30);
    const g = c.createLinearGradient(0, T, 0, T + 70); g.addColorStop(0, 'rgba(29,26,35,0.28)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(0, T, 1920, 70); c.restore();
    K.line(c, r, [[-10, T], [960, T + 2], [1930, T]], 6, INK, 1.5);
    }
    // la pendule : une caisse de bois, un cadran, une fenêtre où bat le balancier (pièce à part dans le jeu)
    const px = SALLE.pendulum[0], py = SALLE.pendulum[1];
    box(c, r, px - 46, 96, px + 46, 318, WOOD, 5); K.shape(c, r, [[px - 56, 98], [px, 76], [px + 56, 98]], WOOD, 5);
    K.blob(c, r, px, 156, 36, 36, '#f2e9d2', 4); for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6; K.line(c, r, [[px + Math.cos(a) * 27, 156 + Math.sin(a) * 27], [px + Math.cos(a) * 32, 156 + Math.sin(a) * 32]], 2, INK, 0.2); }
    K.line(c, r, [[px, 156], [px + 2, 134]], 3.4, INK, 0.3); K.line(c, r, [[px, 156], [px + 20, 164]], 2.6, INK, 0.3); K.blob(c, r, px, 156, 3.4, 3.4, RED, 0);
    box(c, r, px - 30, 206, px + 30, 306, NIGHT, 3);
    if (!o.toys) pendulum(c, 1903, px, py);
    // l'avis punaisé (le titre du tribunal s'écrit dessus), la plaque de la salle
    if (!o.book) { sheet(c, 1904, 510, 80, 1410, 312, { jit: 5 }); pin(c, 1905, 532, 100); pin(c, 1906, 1388, 100); }
    if (!o.book) plaque(c, 1907, 1760, 168, 240, 40, 'PETIT-DÉJEUNER', { size: 14, spacing: 2 });
    sconce(c, 1908, 1760, 262, 1.0);
    // sur la nappe : le billot du marteau, la soucoupe et sa cuillère (marteau et tasse : pièces à part)
    const gx = SALLE.gavel[0], gy = SALLE.gavel[1];
    c.save(); c.globalAlpha = 0.3; K.blob(c, r, gx + 158, gy + 96, 62, 16, INK, 0); c.restore();
    K.blob(c, r, gx + 152, gy + 88, 58, 15, WOOD, 4); K.blob(c, r, gx + 152, gy + 82, 58, 15, '#57403a', 3.5);
    const ux = SALLE.cup[0], uy = SALLE.cup[1];
    c.save(); c.globalAlpha = 0.28; K.blob(c, r, ux + 68, uy + 104, 76, 18, INK, 0); c.restore();
    K.blob(c, r, ux + 60, uy + 96, 74, 18, '#f7f1e1', 4); K.blob(c, r, ux + 60, uy + 94, 44, 9, null, 2);
    K.line(c, r, [[ux + 126, uy + 106], [ux + 176, uy + 118]], 5, INK, 0.4); K.blob(c, r, ux + 122, uy + 104, 9, 6, '#c9bea2', 2.5);
    if (!o.toys) { gavel(c, 1909, gx, gy); cup(c, 1910, ux, uy); }
    if (!o.book) vignette(c, 0.42, 960, 560, 620, 1300);
  }
  // Le balancier (40 x 96, attaché en haut au milieu), le marteau (200 x 130, tenu par le bout du manche en bas à gauche), la tasse (120 x 100).
  function pendulum(c, seed, x, y) { const r = K.rnd(seed); K.line(c, r, [[x, y - 14], [x, y + 56]], 3, BRASS, 0.3); K.blob(c, r, x, y + 62, 13, 13, BRASS, 3); }
  function gavel(c, seed, x, y) {
    const r = K.rnd(seed);
    K.line(c, r, [[x + 20, y + 108], [x + 142, y + 52]], 13, INK, 0.5); K.line(c, r, [[x + 20, y + 108], [x + 142, y + 52]], 7, '#8a5a3c', 0.3);
    c.save(); c.translate(x + 150, y + 48); c.rotate(-0.43); box(c, r, -24, -40, 24, 40, '#8a5a3c', 4.5); box(c, r, -26, -40, 26, -28, BRASS, 3); box(c, r, -26, 28, 26, 40, BRASS, 3); c.restore();
  }
  function cup(c, seed, x, y) {
    const r = K.rnd(seed);
    K.ring(c, r, x + 100, y + 56, 16, 18, 8, 10, '#f7f1e1', 3.5);
    K.shape(c, r, [[x + 22, y + 26], [x + 98, y + 26], [x + 92, y + 78], [x + 78, y + 92], [x + 42, y + 92], [x + 28, y + 78]], '#f7f1e1', 4);
    K.blob(c, r, x + 60, y + 27, 38, 8, '#3a2b2c', 3); K.line(c, r, [[x + 30, y + 52], [x + 90, y + 52]], 4, RED, 0.5);
  }

  // ---------- LE LIVRE DU LECTEUR : le décor d'un événement (CombatScreen.Screens.cs, DrawEventV2). ----------
  // Un grand livre ouvert sur le papier : la carte de l'événement est posée sur la page de gauche (x 340 à 840), le texte et les réponses
  // s'écrivent sur la page de droite (x 915 à 1705). Dans la marge de gauche, sous les barres de vie : le paquet des événements, l'encrier et sa plume.
  // o.single : la page du vote (événement où la table nomme l'un des siens, CombatScreen.VoteCards.cs, DrawDesignateCards) : le même livre, vu sur
  // une seule grande page, la reliure dans le bord gauche. Sous la carte de l'événement (x 107 à 417, jusqu'à y 806) : le sablier et l'encrier, pièces à part.
  const LIVRE = { deck: [90, 470], quill: [96, 742], glass: [56, 850], ink: [134, 896] };
  function livreLecteur(c, paper, o) {
    o = o || {}; const single = !!o.single, r = K.rnd(1951), X0 = -40, X1 = 1960, Y0 = 30, Y1 = 1008, M = single ? -200 : 884; // l'écran entier est le livre ouvert : aucun bord ne passe sous les barres de vie ni sous le ruban « vocal » ; seul le bas du livre se voit
    if (!o.book) {
    c.save(); c.globalAlpha = 0.3; K.shape(c, r, [[X0 + 12, Y0 + 16], [X1 + 14, Y0 + 16], [X1 + 14, Y1 + 12], [X0 + 12, Y1 + 12]], INK, 0); c.restore();
    box(c, r, X0, Y0, X1, Y1, '#5a2b27', 6);
    [[X0, Y0, 1, 1], [X1, Y0, -1, 1], [X0, Y1, 1, -1], [X1, Y1, -1, -1]].forEach(q => K.shape(c, r, [[q[0], q[1]], [q[0] + q[2] * 46, q[1]], [q[0], q[1] + q[3] * 46]], BRASS, 3));
    const page = (seed, pts) => { c.save(); K.wobblyPath(c, pts, K.rnd(seed), 3, true); c.clip(); c.drawImage(paper, 0, 0, 1920, 1080); c.fillStyle = 'rgba(255,250,236,0.5)'; c.fillRect(0, 0, 1920, 1080); c.restore(); K.shape(c, K.rnd(seed), pts, null, 4); };
    if (single) page(1958, [[X0 + 14, Y0 + 10], [X1 - 14, Y0 + 12], [X1 - 14, Y1 - 12], [X0 + 14, Y1 - 10]]);
    else { page(1952, [[X0 + 14, Y0 + 12], [M, Y0 + 8], [M, Y1 - 8], [X0 + 14, Y1 - 12]]); page(1953, [[M, Y0 + 8], [X1 - 14, Y0 + 12], [X1 - 14, Y1 - 12], [M, Y1 - 8]]); }
    // l'épaisseur des pages, le creux de la reliure
    c.save(); c.globalAlpha = 0.35; [6, 12].forEach(d => { K.line(c, r, [[X0 + 14 + d, Y0 + 16], [X0 + 14 + d, Y1 - 16]], 1.4, INK, 0.6); K.line(c, r, [[X1 - 14 - d, Y0 + 16], [X1 - 14 - d, Y1 - 16]], 1.4, INK, 0.6); }); c.restore();
    c.save(); const g = c.createLinearGradient(M - 46, 0, M + 46, 0); g.addColorStop(0, 'rgba(29,26,35,0)'); g.addColorStop(0.5, 'rgba(29,26,35,0.26)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(M - 46, Y0 + 10, 92, Y1 - Y0 - 20); c.restore();
    }
    if (single) {
      // la reliure, dans le bord gauche ; puis les ombres du sablier et de l'encrier
      if (!o.book) { c.save(); const g2 = c.createLinearGradient(0, 0, 90, 0); g2.addColorStop(0, 'rgba(29,26,35,0.3)'); g2.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g2; c.fillRect(0, Y0 + 10, 90, Y1 - Y0 - 20); c.restore(); }
      const gx = LIVRE.glass[0], gy = LIVRE.glass[1], ix = LIVRE.ink[0], iy = LIVRE.ink[1];
      c.save(); c.globalAlpha = 0.3; K.blob(c, r, gx + 32, gy + 96, 36, 8, INK, 0); K.blob(c, r, ix + 42, iy + 86, 44, 9, INK, 0); c.restore();
      if (!o.toys) { sablier(c, 1959, gx, gy); encrier(c, 1960, ix, iy); }
      return;
    }
    // dans la marge : le paquet des événements (la carte du dessus est une pièce à part), l'encrier (la plume aussi)
    const dx = LIVRE.deck[0], dy = LIVRE.deck[1];
    [[10, 12], [5, 6]].forEach((q, i) => cardBack(c, 1954 + i, dx + q[0], dy + q[1]));
    const qx = LIVRE.quill[0], qy = LIVRE.quill[1];
    c.save(); c.globalAlpha = 0.3; K.blob(c, r, qx + 60, qy + 232, 46, 10, INK, 0); c.restore();
    K.shape(c, r, [[qx + 22, qy + 228], [qx + 18, qy + 190], [qx + 36, qy + 172], [qx + 36, qy + 158], [qx + 72, qy + 158], [qx + 72, qy + 172], [qx + 90, qy + 190], [qx + 86, qy + 228]], NIGHT2, 4);
    box(c, r, qx + 30, qy + 150, qx + 78, qy + 162, BRASS, 3); K.shape(c, r, [[qx + 34, qy + 196], [qx + 74, qy + 196], [qx + 74, qy + 216], [qx + 34, qy + 216]], CREAM, 2);
    if (!o.toys) { cardBack(c, 1956, dx, dy); quill(c, 1957, qx, qy); }
  }
  // Le sablier (60 x 96, il se retourne autour de son milieu) et l'encrier seul (80 x 88) de la page du vote.
  function sablier(c, seed, x, y) {
    const r = K.rnd(seed);
    [8, 52].forEach(d => K.line(c, r, [[x + d, y + 10], [x + d, y + 86]], 3, WOOD, 0.3));
    K.shape(c, r, [[x + 13, y + 12], [x + 47, y + 12], [x + 33, y + 48], [x + 47, y + 84], [x + 13, y + 84], [x + 27, y + 48]], '#f4efe0', 3);
    K.shape(c, r, [[x + 19, y + 16], [x + 41, y + 16], [x + 30, y + 40]], BRASS, 0);
    K.shape(c, r, [[x + 19, y + 80], [x + 30, y + 56], [x + 41, y + 80]], BRASS, 0); // le même dessin retourné : après un demi-tour, rien ne saute
    K.line(c, r, [[x + 30, y + 42], [x + 30, y + 54]], 1.6, BRASS, 0.2);
    box(c, r, x + 3, y + 2, x + 57, y + 13, WOOD, 3.5); box(c, r, x + 3, y + 83, x + 57, y + 94, WOOD, 3.5);
  }
  function encrier(c, seed, x, y) {
    const r = K.rnd(seed);
    K.shape(c, r, [[x + 8, y + 82], [x + 4, y + 44], [x + 22, y + 26], [x + 22, y + 12], [x + 58, y + 12], [x + 58, y + 26], [x + 76, y + 44], [x + 72, y + 82]], NIGHT2, 4);
    box(c, r, x + 16, y + 4, x + 64, y + 16, BRASS, 3); K.shape(c, r, [[x + 20, y + 50], [x + 60, y + 50], [x + 60, y + 70], [x + 20, y + 70]], CREAM, 2);
  }
  // Un dos de carte du paquet des événements (120 x 170) et la plume (150 x 170, sa pointe en bas à gauche, à (54, 160)).
  function cardBack(c, seed, x, y) {
    const r = K.rnd(seed);
    box(c, r, x, y, x + 120, y + 170, NIGHT, 4); box(c, r, x + 9, y + 9, x + 111, y + 161, null, 2);
    c.save(); c.globalAlpha = 0.9; K.line(c, r, [[x + 12, y + 12], [x + 108, y + 12], [x + 108, y + 158], [x + 12, y + 158], [x + 12, y + 12]], 1.6, BRASS, 0.4); c.restore();
    K.almond(c, r, x + 60, y + 85, 26, 15, RED, 0, 1);
  }
  function quill(c, seed, x, y) {
    const r = K.rnd(seed);
    K.shape(c, r, [[x + 54, y + 160], [x + 70, y + 96], [x + 104, y + 34], [x + 140, y + 6], [x + 132, y + 52], [x + 104, y + 104], [x + 66, y + 150]], CREAM, 3.5);
    K.line(c, r, [[x + 54, y + 160], [x + 92, y + 82], [x + 138, y + 8]], 2.2, INK, 0.4);
    [[84, 78, 100, 84], [96, 58, 114, 66], [108, 40, 124, 48]].forEach(q => K.line(c, r, [[x + q[0], y + q[1]], [x + q[2], y + q[3]]], 1.4, INK, 0.3));
  }

  // ---------- LES CHAMBRES DES INDICES : la Veillée, les dépositions, les épreuves (CombatScreen.Clues.cs). ----------
  // Même construction pour les trois : un mur calme (tout ce que le jeu écrit à l'encre reste lisible), l'avis punaisé sous le titre,
  // une plinthe et un plancher clair où les cartes se tiennent debout (leur pied à y 608), les noms écrits dessous.
  // Les objets sont tous dans la marge gauche (x 16 à 200, sous les barres de vie) : rien d'autre ne s'y écrit sur ces trois écrans.
  // La fenêtre de la Veillée tient entre l'avis et l'« onglet sombre » du possédé (x 1708) : le jeu y pose sa lune (CHAMBRE.moon).
  const CHAMBRE = { floor: 612, portrait: [48, 322], lamp: [72, 815], clock: [112, 796], flap: [62, 384], quill: [30, 652], stamp: [128, 804], hole: [112, 590], eyes: [92, 574], jar: [56, 792], window: [1514, 80, 1692, 234], moon: [1601, 158], eyes2: [1520, 191] };
  function chambre(c, kind, o) {
    o = o || {}; const r = K.rnd(2001), FL = CHAMBRE.floor;
    const wall = kind === 'veillee' ? { base: '#cdd3d6', stripe: '#8fa0ad' } : kind === 'epreuve' ? { base: '#e4d3a4', stripe: DUST } : { base: '#e2d6b6', stripe: SAGE };
    if (!o.book) {
    wallpaper(c, 2002, 0, 60, 1920, FL - 22, { base: wall.base, baseA: 0.6, stripe: wall.stripe, stripeA: 0.28, noMotif: 1, lineA: 0.22 });
    // le plancher : des lames claires, une ombre au pied du mur
    c.save(); c.fillStyle = 'rgba(244,238,222,0.92)'; c.fillRect(0, FL, 1920, 1080 - FL);
    c.globalAlpha = 0.16; for (let y = FL + 78, i = 0; y < 1080; y += 78, i++) { K.line(c, r, [[-10, y], [960, y + 2], [1930, y]], 2, INK, 1.5); for (let x = 140 + (i % 2) * 330; x < 1920; x += 660) K.line(c, r, [[x, y - 78], [x + 1, y]], 2, INK, 0.5); }
    c.globalAlpha = 1; const g = c.createLinearGradient(0, FL, 0, FL + 64); g.addColorStop(0, 'rgba(29,26,35,0.24)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(0, FL, 1920, 64); c.restore();
    // la plinthe
    box(c, r, -10, FL - 22, 1930, FL, WOOD, 4); K.line(c, r, [[-10, FL - 22], [960, FL - 21], [1930, FL - 22]], 3, BRASS, 1);
    K.line(c, r, [[-10, FL], [960, FL + 1], [1930, FL]], 6, INK, 1.5);
    }
    // l'avis punaisé : le titre de l'écran et sa phrase s'écrivent dessus
    if (!o.book) { sheet(c, 2003, 510, 80, 1410, 276, { jit: 5 }); pin(c, 2004, 532, 100); pin(c, 2005, 1388, 100); }
    if (kind === 'veillee') {
      // la fenêtre : la lune du jeu se pose sur sa nuit ; deux yeux y viennent quand on frappe au carreau (pièce à part)
      const W = CHAMBRE.window;
      box(c, r, W[0], W[1], W[2], W[3], WOOD, 5); box(c, r, W[0] + 10, W[1] + 10, W[2] - 10, W[3] - 10, NIGHT, 3);
      [[1536, 104, 2.6], [1672, 214, 2.2], [1675, 104, 1.8]].forEach(q => K.blob(c, r, q[0], q[1], q[2], q[2], '#f6ecbf', 0));
      box(c, r, W[0] - 6, W[3], W[2] + 6, W[3] + 10, WOOD, 3.5);
      // le clou du tableau, la table de nuit et sa lampe (le réveil est une pièce à part)
      const px = CHAMBRE.portrait[0], py = CHAMBRE.portrait[1];
      K.blob(c, r, px + 68, py + 12, 4, 4, INK, 0);
      if (!o.toys) portrait(c, 1414, px + 62, py + 108, 100, 124, 0.06);
      c.save(); c.globalAlpha = 0.28; K.blob(c, r, 114, 1006, 92, 9, INK, 0); c.restore();
      box(c, r, 34, 868, 186, 1004, WOOD, 5); box(c, r, 46, 884, 174, 934, '#57403a', 3); K.blob(c, r, 110, 909, 7, 7, BRASS, 2.5); box(c, r, 46, 946, 174, 992, '#57403a', 3); K.blob(c, r, 110, 969, 7, 7, BRASS, 2.5);
      const lx = CHAMBRE.lamp[0], ly = CHAMBRE.lamp[1];
      glow(c, lx, ly - 6, 150, 0.45);
      K.blob(c, r, lx, 862, 22, 7, BRASS, 3); K.line(c, r, [[lx, 858], [lx, ly + 14]], 5, INK, 0.4);
      K.shape(c, r, [[lx - 34, ly + 16], [lx + 34, ly + 16], [lx + 20, ly - 36], [lx - 20, ly - 36]], BRASS, 4);
      if (!o.toys) alarm(c, 2010, CHAMBRE.clock[0], CHAMBRE.clock[1]);
    } else if (kind === 'depositions') {
      // la boîte aux dépositions (son clapet de laiton est une pièce à part)
      box(c, r, 52, 350, 168, 540, '#7d2a22', 5); box(c, r, 64, 362, 156, 528, null, 2);
      box(c, r, 72, 392, 148, 406, NIGHT, 2.5);
      box(c, r, 70, 436, 150, 468, CREAM, 2.5); txt(c, 'DÉPOSITIONS', 110, 453, 10, { max: 70 });
      K.blob(c, r, 110, 500, 9, 9, BRASS, 3); K.line(c, r, [[110, 497], [110, 505]], 2.4, INK, 0.2);
      if (!o.toys) flap(c, 2011, CHAMBRE.flap[0], CHAMBRE.flap[1]);
      // le pupitre : l'encrier (la plume et le tampon sont des pièces à part)
      c.save(); c.globalAlpha = 0.28; K.blob(c, r, 114, 1006, 92, 9, INK, 0); c.restore();
      box(c, r, 28, 880, 192, 898, WOOD, 4.5); box(c, r, 44, 898, 60, 1004, WOOD, 4); box(c, r, 160, 898, 176, 1004, WOOD, 4); box(c, r, 60, 912, 160, 950, '#57403a', 3); K.blob(c, r, 110, 931, 6, 6, BRASS, 2.5);
      const qx = CHAMBRE.quill[0], qy = CHAMBRE.quill[1];
      K.shape(c, r, [[qx + 22, qy + 228], [qx + 18, qy + 190], [qx + 36, qy + 172], [qx + 36, qy + 158], [qx + 72, qy + 158], [qx + 72, qy + 172], [qx + 90, qy + 190], [qx + 86, qy + 228]], NIGHT2, 4);
      box(c, r, qx + 30, qy + 150, qx + 78, qy + 162, BRASS, 3); K.shape(c, r, [[qx + 34, qy + 196], [qx + 74, qy + 196], [qx + 74, qy + 216], [qx + 34, qy + 216]], CREAM, 2);
      if (!o.toys) { quill(c, 1957, qx, qy); stamp(c, 2012, CHAMBRE.stamp[0], CHAMBRE.stamp[1]); }
    } else {
      // la réserve : une applique, un trou de souris dans la plinthe (deux yeux y viennent : pièce à part), une caisse et ses boîtes (le bocal est une pièce à part)
      sconce(c, 2013, 110, 420, 1.0);
      const hx = CHAMBRE.hole[0];
      K.shape(c, r, [[hx - 28, FL], [hx - 28, FL - 24], [hx - 18, FL - 40], [hx, FL - 46], [hx + 18, FL - 40], [hx + 28, FL - 24], [hx + 28, FL]], '#0c0a10', 3.5);
      c.save(); c.globalAlpha = 0.28; K.blob(c, r, 114, 1006, 92, 9, INK, 0); c.restore();
      box(c, r, 34, 884, 186, 1004, '#b9935e', 5); [914, 944, 974].forEach(y => K.line(c, r, [[36, y], [184, y]], 2, INK, 0.6)); box(c, r, 34, 884, 52, 1004, '#a07a48', 3); box(c, r, 168, 884, 186, 1004, '#a07a48', 3);
      txt(c, 'CAROLE H.', 110, 959, 13, { spacing: 2 });
      [[134, 846], [158, 846], [146, 808]].forEach((q, i) => { box(c, r, q[0] - 12, q[1], q[0] + 12, q[1] + 38, i === 2 ? RED : '#c9bea2', 3); box(c, r, q[0] - 12, q[1] + 11, q[0] + 12, q[1] + 26, CREAM, 1.6); });
      if (!o.toys) jar(c, 2014, CHAMBRE.jar[0], CHAMBRE.jar[1]);
    }
  }
  // Les pièces des chambres. Réveil 64 x 72 (ses pieds en bas), clapet 96 x 30 (sa charnière en haut), tampon 56 x 76, bocal 64 x 92.
  function alarm(c, seed, x, y) {
    const r = K.rnd(seed);
    K.line(c, r, [[x + 16, y + 62], [x + 10, y + 71]], 4, INK, 0.3); K.line(c, r, [[x + 48, y + 62], [x + 54, y + 71]], 4, INK, 0.3);
    K.blob(c, r, x + 16, y + 14, 11, 8, BRASS, 3); K.blob(c, r, x + 48, y + 14, 11, 8, BRASS, 3); K.line(c, r, [[x + 32, y + 4], [x + 32, y + 14]], 3, INK, 0.2); K.blob(c, r, x + 32, y + 4, 3.5, 3.5, INK, 0);
    K.blob(c, r, x + 32, y + 40, 26, 26, RED, 4); K.blob(c, r, x + 32, y + 40, 19, 19, '#f2e9d2', 2.5);
    K.line(c, r, [[x + 32, y + 40], [x + 32, y + 27]], 2.6, INK, 0.2); K.line(c, r, [[x + 32, y + 40], [x + 41, y + 45]], 2.2, INK, 0.2);
  }
  function flap(c, seed, x, y) {
    const r = K.rnd(seed);
    box(c, r, x + 3, y + 3, x + 93, y + 27, BRASS, 3.5); K.line(c, r, [[x + 6, y + 6], [x + 90, y + 6]], 3, INK, 0.3); K.blob(c, r, x + 48, y + 18, 3.5, 3.5, INK, 0);
  }
  function stamp(c, seed, x, y) {
    const r = K.rnd(seed);
    K.blob(c, r, x + 28, y + 12, 13, 11, WOOD, 3.5); box(c, r, x + 22, y + 20, x + 34, y + 48, WOOD, 3.5);
    box(c, r, x + 6, y + 46, x + 50, y + 62, BRASS, 3.5); box(c, r, x + 4, y + 62, x + 52, y + 73, RED, 3);
  }
  function jar(c, seed, x, y) {
    const r = K.rnd(seed);
    K.shape(c, r, [[x + 8, y + 90], [x + 6, y + 30], [x + 16, y + 18], [x + 48, y + 18], [x + 58, y + 30], [x + 56, y + 90]], '#c7d6c9', 4);
    box(c, r, x + 14, y + 4, x + 50, y + 18, BRASS, 3.5);
    c.save(); c.globalAlpha = 0.5; K.line(c, r, [[x + 10, y + 40], [x + 54, y + 40]], 1.6, INK, 0.6); c.restore();
    K.blob(c, r, x + 32, y + 62, 15, 15, '#f7f1e1', 3); K.blob(c, r, x + 35, y + 63, 7, 7, RED, 2); K.blob(c, r, x + 36, y + 63, 3, 3, INK, 0);
    c.save(); c.globalAlpha = 0.6; K.line(c, r, [[x + 14, y + 34], [x + 14, y + 80]], 2.4, '#ffffff', 0.4); c.restore();
  }

  // ---------- LA BAGAGERIE : l'écran du Bagage (CombatScreen.Bag.cs). ----------
  // Un mur clair en haut (barres de vie, avis du titre, pastilles), la moquette du Carole vue de dessus, et une valise ouverte par bagage
  // (pièce à part, 576 x 560, posée par le jeu sous chaque colonne : le nom et le texte dans le couvercle, les cartes et le bouton dans le fond).
  const BAGAGES = { wall: 292, rail: 150, tags: [1480, 1550, 1620] };
  function bagagerie(c, o) {
    o = o || {}; const r = K.rnd(2101), W = BAGAGES.wall;
    if (!o.book) {
    wallpaper(c, 2102, 0, 60, 1920, W - 20, { baseA: 0.6, stripeA: 0.28, noMotif: 1, lineA: 0.22 });
    // la moquette, à plat : le même treillis que dans le hall
    c.save(); c.beginPath(); c.rect(0, W, 1920, 1080 - W); c.clip(); c.fillStyle = RED; c.fillRect(0, W, 1920, 1080 - W);
    const a = 96, b = 62; let row = 0;
    for (let y = W - b; y < 1080 + b; y += b, row++) for (let x = -a + (row % 2 ? a : 0); x < 1920 + a; x += a * 2) {
      const d = k => [[x - a * k, y], [x, y - b * k], [x + a * k, y], [x, y + b * k]];
      K.shape(c, r, d(0.9), BRASS, 4); K.shape(c, r, d(0.56), '#7d2a22', 3); K.shape(c, r, d(0.22), WOOD, 0);
    }
    c.fillStyle = 'rgba(29,26,35,0.34)'; c.fillRect(0, W, 1920, 1080 - W);
    const g = c.createLinearGradient(0, W, 0, W + 90); g.addColorStop(0, 'rgba(29,26,35,0.45)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(0, W, 1920, 90); c.restore();
    box(c, r, -10, W - 20, 1930, W, WOOD, 4); K.line(c, r, [[-10, W - 20], [960, W - 19], [1930, W - 20]], 3, BRASS, 1); K.line(c, r, [[-10, W], [960, W + 1], [1930, W]], 6, INK, 1.5);
    }
    // l'avis du titre, la tringle des étiquettes (les étiquettes sont des pièces à part), le carton du bas (une phrase du jeu s'écrit dessus)
    if (!o.book) { sheet(c, 2103, 510, 80, 1410, 266, { jit: 5 }); pin(c, 2104, 532, 100); pin(c, 2105, 1388, 100); }
    const R = BAGAGES.rail; K.line(c, r, [[1450, R], [1650, R]], 6, INK, 0.4); K.line(c, r, [[1450, R - 1], [1650, R - 1]], 2.6, BRASS, 0.4); [1450, 1650].forEach(x => K.blob(c, r, x, R, 6, 6, BRASS, 3));
    if (!o.toys) BAGAGES.tags.forEach((x, i) => etiquette(c, 2110 + i, x - 22, R, i));
    if (!o.book) sheet(c, 2106, 290, 974, 1630, 1024, { jit: 4, lw: 3.5 });
  }
  // Une valise ouverte, vue de dessus (576 x 560) : couvercle en haut (y 6 à 172), charnière, fond (y 180 à 530), poignée en bas.
  function valise(c, seed, tint) {
    const r = K.rnd(seed), L = tint || '#7a4a2e', IN = '#f2e9d2';
    c.save(); c.globalAlpha = 0.4; box(c, r, 16, 20, 576, 540, INK, 0); c.restore();
    K.line(c, r, [[232, 530], [242, 551], [334, 551], [344, 530]], 13, INK, 0.5); K.line(c, r, [[232, 530], [242, 551], [334, 551], [344, 530]], 7, '#d9b98a', 0.5);
    box(c, r, 6, 6, 570, 172, L, 5); box(c, r, 18, 16, 558, 166, IN, 3);
    box(c, r, 6, 180, 570, 530, L, 5); box(c, r, 18, 188, 558, 520, IN, 3);
    box(c, r, 6, 171, 570, 181, NIGHT2, 3); [110, 466].forEach(x => box(c, r, x - 22, 166, x + 22, 186, BRASS, 3));
    // la doublure : un piqué de losanges très pâle
    c.save(); c.globalAlpha = 0.07; for (let x = -500; x < 600; x += 46) { K.line(c, r, [[x, 20], [x + 500, 520]], 1.6, INK, 0.4); K.line(c, r, [[x + 500, 20], [x, 520]], 1.6, INK, 0.4); } c.restore();
    box(c, r, 18, 16, 558, 166, null, 3); box(c, r, 18, 188, 558, 520, null, 3);
    // les coins de laiton, les deux fermoirs
    [[6, 6, 1, 1], [570, 6, -1, 1], [6, 530, 1, -1], [570, 530, -1, -1]].forEach(q => K.shape(c, r, [[q[0], q[1]], [q[0] + q[2] * 34, q[1]], [q[0], q[1] + q[3] * 34]], BRASS, 3));
    [150, 426].forEach(x => { box(c, r, x - 16, 520, x + 16, 536, BRASS, 3); K.blob(c, r, x, 528, 3, 3, INK, 0); });
  }
  // Une étiquette de bagage pendue à sa ficelle (44 x 100, le nœud en haut au milieu).
  function etiquette(c, seed, x, y, i) {
    const r = K.rnd(seed), col = [RED, BLUE, GREEN, YELLOW][(i || 0) % 4];
    K.line(c, r, [[x + 22, y], [x + 22, y + 30]], 2, INK, 0.3);
    K.shape(c, r, [[x + 6, y + 44], [x + 14, y + 30], [x + 30, y + 30], [x + 38, y + 44], [x + 38, y + 96], [x + 6, y + 96]], '#f2e9d2', 3);
    K.blob(c, r, x + 22, y + 40, 3.4, 3.4, INK, 0); box(c, r, x + 6, y + 56, x + 38, y + 66, col, 2);
    K.line(c, r, [[x + 12, y + 76], [x + 32, y + 76]], 1.6, INK, 0.3); K.line(c, r, [[x + 12, y + 84], [x + 26, y + 84]], 1.6, INK, 0.3);
  }

  // ---------- LA SALLE DU CONSEIL (CombatScreen.Council.cs) : tout l'écran est le tapis vert pâle de la table. ----------
  // Le Bilan et la Réquisition écrivent dès y 298 : pas de mur ni de bande. Sous « Conseil n° » (x 1500 à 1880), une cloche de table et un bougeoir.
  const CONSEIL = { bell: [1556, 190], candle: [1800, 214] };
  function salleConseil(c, o) {
    o = o || {}; const r = K.rnd(2201);
    if (!o.book) {
    c.save(); c.fillStyle = 'rgba(244,238,222,0.92)'; c.fillRect(0, 60, 1920, 1020); c.fillStyle = 'rgba(70,120,80,0.14)'; c.fillRect(0, 60, 1920, 1020);
    // le feutre : un grain très léger
    c.globalAlpha = 0.05; for (let i = 0; i < 2600; i++) { const x = r() * 1920, y = 60 + r() * 1020; c.fillStyle = INK; c.fillRect(x, y, 2 + r() * 5, 1.4); }
    c.globalAlpha = 1; const g = c.createLinearGradient(0, 60, 0, 150); g.addColorStop(0, 'rgba(29,26,35,0.20)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(0, 60, 1920, 90); c.restore();
    }
    if (!o.book) { sheet(c, 2203, 510, 80, 1410, 252, { jit: 5 }); pin(c, 2204, 532, 100); pin(c, 2205, 1388, 100); } // les étapes du Conseil s'écrivent dessous, de y 267 à 296
    // posés sur le tapis, sous « Conseil n° » : l'ombre de la cloche (la cloche est une pièce à part), le bougeoir (la flamme aussi)
    const bx = CONSEIL.bell[0], by = CONSEIL.bell[1];
    c.save(); c.globalAlpha = 0.28; K.blob(c, r, bx + 39, by + 98, 36, 7, INK, 0); c.restore();
    if (!o.toys) cloche(c, 2210, bx, by);
    const kx = CONSEIL.candle[0], ky = CONSEIL.candle[1];
    c.save(); c.globalAlpha = 0.28; K.blob(c, r, kx + 6, ky + 82, 40, 7, INK, 0); c.restore();
    glow(c, kx, ky - 14, 130, 0.4);
    K.blob(c, r, kx, ky + 76, 34, 9, BRASS, 3.5); K.blob(c, r, kx, ky + 68, 14, 6, BRASS, 3);
    box(c, r, kx - 11, ky, kx + 11, ky + 68, '#f2e9d2', 3.5); K.line(c, r, [[kx - 4, ky + 6], [kx - 6, ky + 30]], 2, '#d8c98f', 0.6); K.line(c, r, [[kx, ky], [kx, ky - 8]], 2.4, INK, 0.2);
    if (!o.toys) flame(c, 1805, kx - 13, ky - 50);
  }
  // La cloche du Conseil (70 x 100, posée : elle se balance sur son bord du bas) : une cloche de table en laiton, à manche de bois.
  function cloche(c, seed, x, y) {
    const r = K.rnd(seed);
    box(c, r, x + 29, y + 6, x + 41, y + 40, WOOD, 3.5); K.blob(c, r, x + 35, y + 8, 9, 7, WOOD, 3.5);
    K.shape(c, r, [[x + 12, y + 84], [x + 16, y + 58], [x + 25, y + 40], [x + 45, y + 40], [x + 54, y + 58], [x + 58, y + 84], [x + 64, y + 92], [x + 6, y + 92]], BRASS, 4);
    K.line(c, r, [[x + 18, y + 80], [x + 52, y + 80]], 1.8, INK, 0.4);
  }

  // ---------- LE MUR DES RELIQUES : le coffre et l'insigne (CombatScreen.Relics.cs). ----------
  // Un mur clair, l'avis du titre, une vraie planche sous les reliques (le jeu trace son étagère à y 472), deux appliques,
  // et dans le coin bas gauche le coffre ouvert (la pièce d'or qui en dépasse est une pièce à part).
  const RELIQUES = { shelf: 472, lamps: [[96, 400], [1824, 400]], coin: [150, 792] };
  function murReliques(c, o) {
    o = o || {}; const r = K.rnd(2301), S = RELIQUES.shelf;
    if (!o.book) wallpaper(c, 2302, 0, 60, 1920, 1080, { base: '#e2d6b6', baseA: 0.6, stripe: SAGE, stripeA: 0.28, noMotif: 1, lineA: 0.22 });
    if (!o.book) { sheet(c, 2303, 506, 100, 1414, 238, { jit: 5 }); pin(c, 2304, 528, 120); pin(c, 2305, 1392, 120); }
    // la planche et ses deux consoles, une ombre dessous
    if (!o.book) {
    c.save(); const g = c.createLinearGradient(0, S + 20, 0, S + 56); g.addColorStop(0, 'rgba(29,26,35,0.22)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(168, S + 20, 1584, 36); c.restore();
    [230, 1690].forEach(x => K.shape(c, r, [[x - 8, S + 18], [x + 8, S + 18], [x + 8, S + 30], [x - 2, S + 62], [x - 8, S + 62]], WOOD, 3.5));
    box(c, r, 160, S - 2, 1760, S + 20, '#8a6a4a', 4.5); K.line(c, r, [[166, S + 8], [1754, S + 9]], 1.6, INK, 0.8);
    }
    RELIQUES.lamps.forEach((q, i) => sconce(c, 2306 + i, q[0], q[1], 1.0));
    // le coffre ouvert : couvercle relevé, de l'or dedans
    const x0 = 46, y0 = 800;
    c.save(); c.globalAlpha = 0.28; K.blob(c, r, x0 + 138, y0 + 204, 150, 12, INK, 0); c.restore();
    K.shape(c, r, [[x0 + 8, y0 + 86], [x0 + 20, y0 + 10], [x0 + 256, y0 + 10], [x0 + 268, y0 + 86]], '#57403a', 5); K.shape(c, r, [[x0 + 30, y0 + 78], [x0 + 38, y0 + 26], [x0 + 238, y0 + 26], [x0 + 246, y0 + 78]], NIGHT2, 3);
    glow(c, x0 + 138, y0 + 84, 120, 0.55);
    [[60, 80], [96, 72], [136, 78], [176, 70], [212, 80], [118, 86], [158, 88]].forEach(q => K.blob(c, r, x0 + q[0], y0 + q[1], 17, 9, BRASS, 3));
    box(c, r, x0, y0 + 86, x0 + 276, y0 + 200, WOOD, 5); [x0 + 34, x0 + 242].forEach(x => box(c, r, x - 12, y0 + 86, x + 12, y0 + 200, BRASS, 3));
    box(c, r, x0 + 120, y0 + 100, x0 + 156, y0 + 140, BRASS, 3.5); K.blob(c, r, x0 + 138, y0 + 116, 5, 5, INK, 0); K.line(c, r, [[x0 + 138, y0 + 118], [x0 + 138, y0 + 132]], 3, INK, 0.2);
    if (!o.toys) piece(c, 2310, RELIQUES.coin[0], RELIQUES.coin[1]);
  }
  // Une pièce d'or debout (64 x 64) : un œil gravé dessus.
  function piece(c, seed, x, y) {
    const r = K.rnd(seed);
    K.blob(c, r, x + 32, y + 32, 27, 27, BRASS, 4); K.blob(c, r, x + 32, y + 32, 20, 20, null, 2); K.almond(c, r, x + 32, y + 32, 12, 7, '#f6ecbf', 2, 1);
  }

  // ---------- LE CARTON DU MENU : « Ne pas déranger », pendu à une poignée (760 x 960, le panneau du menu Échap, CombatScreen.cs ShowMenuPopup). ----------
  // Le carton commence à y 80 du panneau (au-dessus passe le bandeau du narrateur). Coins du haut coupés, un trou (380, 108) fendu jusqu'au bord : le carton tourne autour de lui.
  function menuCarton(c, paper) {
    const r = K.rnd(1851), T = 80, pts = [[70, T], [690, T], [748, T + 58], [748, 944], [10, 944], [10, T + 58]];
    K.shape(c, K.rnd(1852), pts.map(q => [q[0] + 8, q[1] + 9]), INK, 0);
    c.save(); K.wobblyPath(c, pts, K.rnd(1853), 3, true); c.clip(); c.drawImage(paper, 0, 0, 760, 960, 0, 0, 760, 960); c.fillStyle = 'rgba(255,246,222,0.35)'; c.fillRect(0, 0, 760, 960); c.restore();
    K.shape(c, K.rnd(1853), pts, null, 6);
    // le filet rouge des cartons d'hôtel, interrompu en haut par le trou et en bas par le bouton FERMER (x 280 à 480, y 874 à 938)
    [[20, 3], [30, 1.6]].forEach(q => { const d = q[0], e = d - 20;
      K.line(c, r, [[346, T + d], [84 + e, T + d], [10 + d, T + 54 + d], [10 + d, 944 - d], [258, 944 - d]], q[1], RED, 0.6);
      K.line(c, r, [[502, 944 - d], [748 - d, 944 - d], [748 - d, T + 54 + d], [676 - e, T + d], [414, T + d]], q[1], RED, 0.6); });
    // le trou (380, 108) et sa fente
    c.save(); c.globalCompositeOperation = 'destination-out'; c.beginPath(); c.arc(380, 108, 20, 0, Math.PI * 2); c.fill(); c.fillRect(375, T - 8, 10, 20); c.restore();
    K.blob(c, r, 380, 108, 21, 21, null, 5);
    c.save(); c.globalCompositeOperation = 'destination-out'; c.fillRect(376, T - 8, 8, 18); c.restore();
    K.line(c, r, [[375, T - 2], [375, T + 9]], 4, INK, 0.3); K.line(c, r, [[385, T - 2], [385, T + 9]], 4, INK, 0.3);
  }

  // ---------- LE HALL DU CAROLE : le décor entier (derrière les cartes) ----------
  const HALL = { junction: 640, ground: 812 };
  function hotelHall(c, o) {
    o = o || {}; const r = K.rnd(1401), J = HALL.junction;
    // le mur : papier peint, cimaise, lambris sombre
    wallpaper(c, 1402, 0, 60, 1920, J - 86, {});
    box(c, r, -10, J - 92, 1930, J - 76, BRASS, 3.5);
    box(c, r, -10, J - 76, 1930, J, '#7d4a2b', 5);
    for (let x = 30; x < 1920; x += 150) box(c, r, x, J - 62, x + 120, J - 14, '#935a35', 3);
    // la moquette : bordeaux, de grands losanges d'un ton plus clair, un point d'or (24 décembre ; avant, un damier noir et jaune qui vibrait sous les héros)
    c.fillStyle = '#7d2a30'; c.fillRect(0, J, 1920, 1080 - J);
    c.save(); c.beginPath(); c.rect(0, J, 1920, 1080 - J); c.clip();
    { const P = (u, z) => [960 + u / z, 300 + (J - 300) / z], DU = 190, DZ = 0.17;
      for (let k = 0; k < 9; k++) for (let i = -8; i <= 8; i++) { const z = 1.03 - k * DZ / 2, u = (i + (k & 1) * 0.5) * DU, L = (a, h, col, lw) => K.shape(c, r, [P(u, z + h), P(u + a, z), P(u, z - h), P(u - a, z)], col, lw); if (z - DZ / 2 < 0.3) continue; L(DU * 0.42, DZ * 0.42, '#93383a', 0); L(DU * 0.1, DZ * 0.11, BRASS, 3 / z * 0.7); } }
    c.restore();
    K.line(c, r, [[-10, J], [960, J + 2], [1930, J]], 6, INK, 1.5);
    // à gauche : le couloir
    // (les barres de vie des autres joueurs occupent le haut gauche, jusqu'à x 340 et y 270 : le couloir et sa plaque commencent après)
    corridor(c, 1410, 376, 190, 650, J - 6);
    plaque(c, 1411, 513, 152, 260, 40, 'CHAMBRES 101 À 144', { size: 14, spacing: 2 });
    sconce(c, 1412, 86, 300, 1.1); sconce(c, 1413, 730, 290, 1.1);
    // o.toys : les pièces qu'on peut cliquer dans le jeu (tableau, plante, clés) ne sont pas dans le décor, elles sont exportées à part (lieuxkit.js)
    if (!o.toys) { portrait(c, 1414, 838, 300, 100, 124, 0.06); plant(c, 1415, 906, J + 70, 1.0); }
    // à droite : le tableau des clés, derrière la réception
    keyRack(c, 1420, 1290, 110, 9, 3, 56, 74, { first: 101, gone: [103, 108, 112, 117, 121, 126], eyes: [112], mail: [105, 119, 124], loose: !!o.toys });
    sconce(c, 1421, 1856, 300, 1.1);
    // l'ombre du haut et des coins
    vignette(c, 0.24, 960, 560, 700, 1300);
    c.save(); const g = c.createLinearGradient(0, 60, 0, 300); g.addColorStop(0, 'rgba(29,26,35,0.14)'); g.addColorStop(1, 'rgba(29,26,35,0)'); c.fillStyle = g; c.fillRect(0, 60, 1920, 240); c.restore();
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

  window.lieux = { sablier, encrier, murReliques, RELIQUES, piece, salleConseil, CONSEIL, cloche, bagagerie, BAGAGES, valise, etiquette, chambre, CHAMBRE, alarm, flap, stamp, jar, portrait, sconce, livreLecteur, LIVRE, cardBack, quill, salleTribunal, SALLE, pendulum, gavel, cup, menuCarton, tableCarte, TABLE, flame, pin, salem, bazar, BAZAR, ticket, sheet, cartouche, flask, priceTag, crystal, NIGHT, NIGHT2, WOOD, BRASS, SAGE, DUST, GREY, TITLE, TEXTE, txt, wrap, box, putCard, putFace, vignette, glow, carpet, wallpaper, sconce, key, keyRack, door, corridor, portrait, plant, bell, luggage, hotelSign, plaque, hanger, hotelHall, hotelDesk, HALL };
})();
