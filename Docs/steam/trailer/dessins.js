// Les dessins du trailer : le grand œil, les paires d'yeux, les fonds, les héros en gros plan.
(function () {
  const TR = window.TR, CN = window.CN, G = CN.G, C = CN.col, E = CN.E, A = CN.A, INK = C.INK, { clamp, lerp, seg, TAU, hash, shape, line, blob, at, begin, mixc, rgba, kf } = CN;
  const D = TR.D = {}; const NOIR = D.NOIR = '#0d0b10';
  const clip = (c, pts, fn) => { c.save(); c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.clip(); fn(); c.restore(); }; D.clip = clip;
  // courbe de paupière : de coin à coin, bombée de h (vers le haut si h > 0) ; pli : décale le sommet
  const lid = (w, h, n, pli) => { const o = []; for (let i = 0; i <= n; i++) { const u = i / n, x = -w + 2 * w * u, s = Math.sin(Math.PI * Math.pow(u, pli || 1)); o.push([x, -h * Math.pow(s, 0.82)]); } return o; };
  const trait = (c, pts, lw, col, taper) => { // trait d'encre plein et délié
    c.fillStyle = col || INK; c.beginPath(); const n = pts.length, up = [], dn = []; for (let i = 0; i < n; i++) { const a = pts[Math.max(0, i - 1)], b = pts[Math.min(n - 1, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, u = i / (n - 1), k = lw * 0.5 * (taper === 0 ? 1 : Math.pow(Math.sin(Math.PI * clamp(u, 0.02, 0.98)), taper || 0.5)); up.push([pts[i][0] - dy / l * k, pts[i][1] + dx / l * k]); dn.push([pts[i][0] + dy / l * k, pts[i][1] - dx / l * k]); }
    up.concat(dn.reverse()).forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.fill(); }; D.trait = trait;
  // ---------------------------------------------------------------- le grand œil de Melchisédech, gravé
  // s : 1 = plein écran. o : open 0..1.1, lx, ly (regard -1..1), fente (largeur de la pupille), iris (couleur), rayons 0..1, cils (longueur, 1 par défaut), rot
  D.oeil = function (c, x, y, s, o) {
    o = o || {}; const op = o.open === undefined ? 1 : o.open, w = 700, hU = 330 * op, hL = 262 * op, R = 268 * (o.gros || 1); c.save(); c.translate(x, y); if (o.rot) c.rotate(o.rot); c.scale(s, s); G.ctx = c;
    if (o.rayons) { const k = o.rayons; begin(900); for (let i = 0; i < 28; i++) { const a = -Math.PI * (i + 0.5) / 28 * 2, rx = 820 + 0 * i, ry = 470, L = (i % 2 ? 150 : 250) * k, ca = Math.cos(a), sa = Math.sin(a), x0 = ca * rx, y0 = sa * ry, half = 0.045; c.fillStyle = i % 2 ? C.RED : C.YELLOW; c.beginPath(); c.moveTo(Math.cos(a - half) * rx, Math.sin(a - half) * ry); c.lineTo(x0 + ca * L, y0 + sa * L); c.lineTo(Math.cos(a + half) * rx, Math.sin(a + half) * ry); c.closePath(); c.fill(); } }
    if (op < 0.03) { trait(c, lid(w, -36, 40), 30, o.trait || C.CREAM, 0.6); c.restore(); return; }
    const up = lid(w, hU, 48, 0.94), dn = lid(w, -hL, 48, 1.05), loop = up.concat(dn.slice().reverse());
    clip(c, loop, () => {
      c.fillStyle = o.blanc || C.CREAM; c.fillRect(-w, -400, w * 2, 800);
      // l'ombre de la paupière, en hachures
      c.strokeStyle = 'rgba(21,19,26,.42)'; c.lineWidth = 3.4; c.lineCap = 'round'; for (let i = 0; i < 74; i++) { const u = (i + 0.5) / 74, X = -w + 2 * w * u, Y = -hU * Math.pow(Math.sin(Math.PI * u), 0.82), L = 46 + 40 * hash(i, 3, 1) + 30 * Math.sin(Math.PI * u); c.beginPath(); c.moveTo(X, Y - 6); c.lineTo(X - 10, Y + L); c.stroke(); }
      // veines
      c.strokeStyle = 'rgba(194,65,43,.8)'; c.lineWidth = 3; for (let i = 0; i < 16; i++) { const sd = i % 2 ? 1 : -1, y0 = (hash(i, 8, 2) - 0.5) * 210; let px = sd * (w - 20 - 40 * hash(i, 1, 1)), py = y0 * 0.6; c.beginPath(); c.moveTo(px, py); for (let j = 0; j < 5; j++) { px -= sd * (26 + 22 * hash(i, j, 4)); py += (hash(i, j, 5) - 0.5) * 44; c.lineTo(px, py); } c.stroke(); }
      const ix = (o.lx || 0) * 300, iy = (o.ly || 0) * 120 - 8; c.save(); c.translate(ix, iy); const sq = 1 - 0.16 * Math.abs(o.lx || 0); c.scale(sq, 1);
      c.fillStyle = INK; c.beginPath(); c.arc(0, 0, R + 15, 0, TAU); c.fill(); c.fillStyle = o.iris || C.RED; c.beginPath(); c.arc(0, 0, R, 0, TAU); c.fill();
      // l'iris gravé : fibres claires et sombres
      for (let i = 0; i < 96; i++) { const a = i / 96 * TAU, r0 = R * (0.36 + 0.10 * hash(i, 1, 7)), r1 = R * (0.78 + 0.20 * hash(i, 2, 7)); c.strokeStyle = i % 3 === 0 ? 'rgba(224,172,53,.75)' : 'rgba(60,14,14,.55)'; c.lineWidth = i % 3 === 0 ? 5 : 4; c.beginPath(); c.moveTo(Math.cos(a) * r0, Math.sin(a) * r0); c.lineTo(Math.cos(a + 0.03) * r1, Math.sin(a + 0.03) * r1); c.stroke(); }
      c.strokeStyle = 'rgba(21,19,26,.55)'; c.lineWidth = 16; c.beginPath(); c.arc(0, 0, R - 14, 0, TAU); c.stroke();
      const f = (o.fente === undefined ? 0.2 : o.fente) * R; c.fillStyle = C.YELLOW; c.beginPath(); c.ellipse(0, 0, f + 15, R * 0.86, 0, 0, TAU); c.fill(); c.fillStyle = INK; c.beginPath(); c.ellipse(0, 0, f, R * 0.82, 0, 0, TAU); c.fill();
      c.fillStyle = '#fff6df'; c.beginPath(); c.ellipse(-R * 0.42, -R * 0.44, R * 0.17, R * 0.11, -0.6, 0, TAU); c.fill(); c.beginPath(); c.ellipse(-R * 0.62, -R * 0.12, R * 0.05, R * 0.07, 0, 0, TAU); c.fill();
      if (o.reflet) o.reflet(c, R); c.restore();
    });
    trait(c, up, 58, INK, 0.45); trait(c, dn, 30, INK, 0.5); const cr = o.bord === undefined ? C.CREAM : o.bord; if (cr) { const lu = lid(w + 34, hU + 58, 48, 0.94), ld = lid(w + 34, -hL - 40, 48, 1.05); trait(c, lu, 13, cr, 0.5); trait(c, ld, 9, cr, 0.6); }
    if (o.cils !== 0) for (let i = 0; i < 13; i++) { const u = 0.08 + 0.84 * i / 12, X = -w + 2 * w * u, Y = -(hU + 22) * Math.pow(Math.sin(Math.PI * Math.pow(u, 0.94)), 0.82), a = -Math.PI / 2 + (u - 0.5) * 1.7, L = (86 + 46 * Math.sin(Math.PI * u)) * clamp(op, 0.35, 1) * (o.cils === undefined ? 1 : o.cils), b = 15; c.fillStyle = INK; c.strokeStyle = cr || INK; c.lineWidth = 7; c.lineJoin = 'round'; c.beginPath(); c.moveTo(X - b, Y + 6); c.quadraticCurveTo(X + Math.cos(a) * L * 0.5 - 6, Y + Math.sin(a) * L * 0.5, X + Math.cos(a - 0.16) * L, Y + Math.sin(a - 0.16) * L); c.quadraticCurveTo(X + Math.cos(a) * L * 0.45 + 10, Y + Math.sin(a) * L * 0.4, X + b, Y + 6); c.closePath(); if (cr) c.stroke(); c.fill(); }
    c.restore(); G.ctx = c;
  };
  // ---------------------------------------------------------------- une paire d'yeux dans le noir (les quatre sont identiques)
  // o : open 0..1, lx, ly, rouge 0..1 (le regard de Melchisédech), k (taille), sq (écrasement), filé [dx, dy] (traînée)
  D.yeux = function (c, x, y, o) {
    o = o || {}; const k = o.k === undefined ? 1 : o.k; if (k <= 0) return; const op = o.open === undefined ? 1 : o.open, r = o.rouge || 0; c.save(); c.translate(x, y); if (o.rot) c.rotate(o.rot); c.scale(k * (1 + (o.sq || 0)), k * (1 - (o.sq || 0)));
    [-1, 1].forEach(s => { const X = s * 47, rx = 37, ry = 45 * op; if (op < 0.12) { c.strokeStyle = C.CREAM; c.lineWidth = 9; c.lineCap = 'round'; c.beginPath(); c.moveTo(X - 30, 0); c.quadraticCurveTo(X, 14, X + 30, 0); c.stroke(); return; }
      c.fillStyle = r > 0.02 ? mixc(C.CREAM, '#ffd9a0', r) : C.CREAM; c.beginPath(); c.ellipse(X, 0, rx, ry, 0, 0, TAU); c.fill(); c.save(); c.beginPath(); c.ellipse(X, 0, rx, ry, 0, 0, TAU); c.clip(); const px = X + (o.lx || 0) * 15, py = (o.ly || 0) * 17; if (r > 0.02) { c.fillStyle = mixc(INK, '#e2341d', clamp(r * 1.4, 0, 1)); c.beginPath(); c.arc(px, py, 17 + 15 * r, 0, TAU); c.fill(); c.fillStyle = INK; c.beginPath(); c.ellipse(px, py, lerp(17, 6.5, r), lerp(17, 27, r), 0, 0, TAU); c.fill(); } else { c.fillStyle = INK; c.beginPath(); c.arc(px, py, 17, 0, TAU); c.fill(); } c.fillStyle = C.CREAM; c.beginPath(); c.arc(px - 6, py - 7, 4.6, 0, TAU); c.fill(); c.restore(); });
    c.restore();
  };
  // halo doux (dégradé radial)
  D.halo = (c, x, y, r, col, a) => { if (a <= 0) return; const g = c.createRadialGradient(x, y, 0, x, y, r); g.addColorStop(0, rgba(col, a)); g.addColorStop(0.45, rgba(col, a * 0.42)); g.addColorStop(1, rgba(col, 0)); c.fillStyle = g; c.fillRect(x - r, y - r, r * 2, r * 2); };
  // fil rouge tendu entre deux points, un peu mou
  D.fil = (c, x0, y0, x1, y1, mou, lw, col) => { const mx = (x0 + x1) / 2, my = (y0 + y1) / 2 + (mou || 0); c.strokeStyle = INK; c.lineWidth = (lw || 7) + 7; c.lineCap = 'round'; c.beginPath(); c.moveTo(x0, y0); c.quadraticCurveTo(mx, my, x1, y1); c.stroke(); c.strokeStyle = col || C.RED; c.lineWidth = lw || 7; c.stroke(); };
  // fond de rayons qui tournent (deux couleurs)
  D.rayons = (c, x, y, n, c1, c2, rot, r) => { c.fillStyle = c1; c.fillRect(-2400, -1600, 6720, 4280); c.fillStyle = c2; r = r || 2400; for (let i = 0; i < n; i++) { const a = i / n * TAU + rot, h = Math.PI / n * 0.5 * 1; c.beginPath(); c.moveTo(x, y); c.lineTo(x + Math.cos(a - h) * r, y + Math.sin(a - h) * r); c.lineTo(x + Math.cos(a + h) * r, y + Math.sin(a + h) * r); c.closePath(); c.fill(); } };
  // grain de papier par-dessus (multiplié), une seule fois préparé
  D.grain = (c, a) => { const g = CN.still('grainTR', 1920, 1080, x => { x.drawImage(CN.paperImg, 0, 0, 1920, 1080); x.globalCompositeOperation = 'screen'; x.fillStyle = '#9b978d'; x.fillRect(0, 0, 1920, 1080); }); c.save(); c.globalCompositeOperation = 'multiply'; c.globalAlpha = a === undefined ? 0.8 : a; c.drawImage(g, 0, 0); c.restore(); };
})();
