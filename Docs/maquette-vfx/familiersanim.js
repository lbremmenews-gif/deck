// Les familiers du Serpent, animés image par image (demande de Loïc du 10 décembre : « il faut que les invocations du serpent
// soient toutes différentes et animées, pas juste un jpeg qui bouge pas »). Même trait que les cartes (window.inkKit de cards.js).
// Trois bêtes bien à elles :
//   la Couleuvre : petite, verte, ventre crème, nœud papillon rouge ; dressée en point d'interrogation, très fière d'elle ; sort d'un œuf ;
//   l'Hydre : ocre tachée de rouge, un corps en motte et trois têtes qui se chamaillent (la grincheuse, la bêta, la dormeuse) ;
//   le Basilic : gros, sombre, losanges crème, crête et barbillons de coq, petit bec ; un œil cousu, l'autre qui glace le sang.
// Six gestes par bête, 64 images de 256 × 256 (planche 8 × 8 de 2048 × 2048, 12 images/s), sol en y = 226 :
//   repos 0–15 (0–7 : boucle calme ; 8–15 : une fioriture, jouée de temps en temps, qui part et revient sur l'image 0), arrive 16–27, mord 28–37 (la gueule claque à l'image 33 = mord + 5), touche 38–43, nourri 44–51, mort 52–63 (finit vide).
// window.famAnim.draw(ctx, id, geste, image) dessine une image dans un carré de 256 × 256 (fond transparent).
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW;
  const NIGHT = '#45424d', PAPER = '#f1e7cf', MAW = '#6e1f17', STONE = '#a8a397', STONE_D = '#857f74', OCHRE_D = '#b9862a';
  const GY = 226, JIT = 2.4;
  const CLIPS = { repos: [0, 16], arrive: [16, 12], mord: [28, 10], touche: [38, 6], nourri: [44, 8], mort: [52, 12] };
  const IMPACT = 5;

  // ---------- petits calculs ----------
  const clamp = (x, a, b) => Math.max(a, Math.min(b, x));
  const lerp = (a, b, t) => a + (b - a) * t;
  const ss = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  const mix = (a, b, t) => Array.isArray(a) ? a.map((v, i) => mix(v, b[i], t)) : lerp(a, b, t);
  // clés [[image, valeur], …] : valeur à l'image f (adoucie)
  function key(f, keys) {
    if (f <= keys[0][0]) return keys[0][1];
    for (let i = 0; i < keys.length - 1; i++) {
      const a = keys[i], b = keys[i + 1];
      if (f <= b[0]) { let t = (f - a[0]) / (b[0] - a[0]); t = t * t * (3 - 2 * t); return mix(a[1], b[1], t); }
    }
    return keys[keys.length - 1][1];
  }
  const shift = (pts, dx, dy) => pts.map(q => [q[0] + dx, q[1] + dy]);
  // un mélange de couleurs (#rrggbb)
  function tint(a, b, t) {
    const pa = [1, 3, 5].map(i => parseInt(a.substr(i, 2), 16)), pb = [1, 3, 5].map(i => parseInt(b.substr(i, 2), 16));
    return '#' + pa.map((v, i) => Math.round(lerp(v, pb[i], clamp(t, 0, 1))).toString(16).padStart(2, '0')).join('');
  }
  const at = (ctx, x, y, rot, k, fn) => { ctx.save(); ctx.translate(x, y); if (rot) ctx.rotate(rot); if (k !== undefined && k !== 1) { if (Array.isArray(k)) ctx.scale(k[0], k[1]); else ctx.scale(k, k); } fn(); ctx.restore(); };
  // un ovale tremblé mais doux (les petits ronds de K.blob, trop hachés à cette taille, faisaient des taches noires)
  function oval(ctx, r, x, y, rx, ry, fill, lw) {
    const n = Math.max(9, Math.min(22, Math.round((rx + ry) * 0.8))), amp = Math.min(1.5, (rx + ry) * 0.06), q = [];
    for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2; q.push([x + Math.cos(a) * rx + (r() - 0.5) * amp, y + Math.sin(a) * ry + (r() - 0.5) * amp]); }
    ctx.beginPath();
    const m = (a, b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2];
    let s = m(q[n - 1], q[0]); ctx.moveTo(s[0], s[1]);
    for (let i = 0; i < n; i++) { const c = q[i], e = m(q[i], q[(i + 1) % n]); ctx.quadraticCurveTo(c[0], c[1], e[0], e[1]); }
    ctx.closePath();
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (lw) { ctx.lineWidth = lw; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.stroke(); }
  }
  const dot = (ctx, r, x, y, k, col) => oval(ctx, r, x, y, k, k, col || INK, 0);
  // des points tournés autour d'une charnière ; jaw : les points d'une mâchoire dessinée depuis sa charnière h, tournée de a
  const rot = (pts, h, a) => pts.map(q => { const dx = q[0] - h[0], dy = q[1] - h[1], c = Math.cos(a), s = Math.sin(a); return [h[0] + dx * c - dy * s, h[1] + dx * s + dy * c]; });
  const jaw = (pts, h, a) => rot(pts.map(q => [q[0] + h[0], q[1] + h[1]]), h, a);

  // ---------- la colonne et le corps ----------
  function spline(pts, per) {
    const out = [];
    for (let i = 0; i < pts.length - 1; i++) {
      const p0 = pts[Math.max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.min(pts.length - 1, i + 2)];
      for (let k = 0; k < per; k++) {
        const t = k / per, t2 = t * t, t3 = t2 * t;
        out.push([0, 1].map(j => 0.5 * (2 * p1[j] + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3)));
      }
    }
    out.push(pts[pts.length - 1].slice());
    return out;
  }
  function resample(p, step) {
    const d = [0];
    for (let i = 1; i < p.length; i++) d.push(d[i - 1] + Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]));
    const L = d[d.length - 1], n = Math.max(2, Math.round(L / step)), out = [];
    let j = 0;
    for (let k = 0; k <= n; k++) {
      const s = L * k / n;
      while (j < p.length - 2 && d[j + 1] < s) j++;
      const t = (s - d[j]) / Math.max(1e-6, d[j + 1] - d[j]);
      out.push([lerp(p[j][0], p[j + 1][0], t), lerp(p[j][1], p[j + 1][1], t)]);
    }
    return out;
  }
  // Un corps effilé le long d'une colonne (de la queue à la tête). o.w(u) : largeur (u = 0 au bout de la queue, 1 au cou).
  // o.pieces : tronçons [u0, u1] dessinés dans cet ordre (une boucle qui passe devant vient après) ; o.deco(ctx, B, i0, i1) : motifs du tronçon.
  // Rend le repère de la colonne (points, normales, largeurs) pour poser la tête et le reste.
  function tube(ctx, r, spine, o) {
    const p = resample(spline(spine, 6), o.step || 7), n = p.length;
    const B = { p: p, n: n, u: [], nx: [], ny: [], tx: [], ty: [], w: [], L: [], R: [] };
    for (let i = 0; i < n; i++) {
      const a = p[Math.max(0, i - 1)], b = p[Math.min(n - 1, i + 1)];
      let tx = b[0] - a[0], ty = b[1] - a[1]; const l = Math.hypot(tx, ty) || 1; tx /= l; ty /= l;
      const u = i / (n - 1), w = Math.max(1, o.w(u)) / 2;
      B.u.push(u); B.tx.push(tx); B.ty.push(ty); B.nx.push(ty); B.ny.push(-tx); B.w.push(w);
      B.L.push([p[i][0] + ty * w + (r() - 0.5) * JIT, p[i][1] - tx * w + (r() - 0.5) * JIT]);
      B.R.push([p[i][0] - ty * w + (r() - 0.5) * JIT, p[i][1] + tx * w + (r() - 0.5) * JIT]);
    }
    const path = pts => { ctx.beginPath(); pts.forEach((q, k) => k ? ctx.lineTo(q[0], q[1]) : ctx.moveTo(q[0], q[1])); };
    for (const pc of (o.pieces || [[0, 1]])) {
      const i0 = clamp(Math.round(pc[0] * (n - 1)), 0, n - 1), i1 = clamp(Math.round(pc[1] * (n - 1)), 0, n - 1);
      const s1 = B.L.slice(i0, i1 + 1), s2 = B.R.slice(i0, i1 + 1);
      path(s1.concat(s2.slice().reverse())); ctx.closePath();
      ctx.fillStyle = o.fill; ctx.fill();
      if (o.deco) { ctx.save(); ctx.clip(); o.deco(ctx, B, i0, i1); ctx.restore(); }
      ctx.lineWidth = o.lw; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.lineCap = 'round';
      path(s1); ctx.stroke(); path(s2); ctx.stroke();
      if (i0 === 0) { path([s1[0], s2[0]]); ctx.stroke(); }
      if (o.capEnd && i1 === n - 1) { path([s1[s1.length - 1], s2[s2.length - 1]]); ctx.stroke(); }
    }
    return B;
  }
  // le bout de la colonne : position et angle (pour poser une tête)
  const tip = B => { const i = B.n - 1, j = Math.max(0, B.n - 3); return [B.p[i][0], B.p[i][1], Math.atan2(B.p[i][1] - B.p[j][1], B.p[i][0] - B.p[j][0])]; };
  // un point de la colonne à l'abscisse u, avec sa normale et sa demi-largeur
  const along = (B, u) => { const i = clamp(Math.round(u * (B.n - 1)), 0, B.n - 1); return { x: B.p[i][0], y: B.p[i][1], nx: B.nx[i], ny: B.ny[i], tx: B.tx[i], ty: B.ty[i], w: B.w[i] }; };
  // bande du ventre : du bord droit (côté R) jusqu'à « part » de la demi-largeur vers le milieu
  function belly(ctx, r, B, i0, i1, side, part, col) {
    const s = side || -1, pts = [], inner = [];
    for (let i = i0; i <= i1; i++) {
      const w = B.w[i];
      pts.push([B.p[i][0] + s * B.nx[i] * w * 1.6, B.p[i][1] + s * B.ny[i] * w * 1.6]);
      inner.push([B.p[i][0] + s * B.nx[i] * w * (1 - part * 2) + (r() - 0.5) * 1.4, B.p[i][1] + s * B.ny[i] * w * (1 - part * 2) + (r() - 0.5) * 1.4]);
    }
    ctx.beginPath(); pts.concat(inner.slice().reverse()).forEach((q, k) => k ? ctx.lineTo(q[0], q[1]) : ctx.moveTo(q[0], q[1])); ctx.closePath();
    ctx.fillStyle = col || CREAM; ctx.fill();
    ctx.beginPath(); inner.forEach((q, k) => k ? ctx.lineTo(q[0], q[1]) : ctx.moveTo(q[0], q[1]));
    ctx.lineWidth = 2.2; ctx.strokeStyle = INK; ctx.lineCap = 'round'; ctx.stroke();
  }

  // ---------- les effets ----------
  function bang(ctx, r, x, y, k, col, inner) {
    const pts = [];
    for (let i = 0; i < 14; i++) { const a = i / 14 * Math.PI * 2 + 0.3, d = (i % 2 ? 8 : 19 + 6 * r()) * k; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); }
    K.shape(ctx, r, pts, col || YELLOW, 3.5); K.blob(ctx, r, x, y, 5 * k, 5 * k, inner || CREAM, 0);
  }
  function star(ctx, r, x, y, k, col) { const pts = []; for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, d = (i % 2 ? 3.2 : 8) * k; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } K.shape(ctx, r, pts, col || YELLOW, 2.5); }
  function sparkle(ctx, r, x, y, k) { [[0, -1], [1, 0], [0, 1], [-1, 0]].forEach(d => K.line(ctx, r, [[x + d[0] * 3 * k, y + d[1] * 3 * k], [x + d[0] * 10 * k, y + d[1] * 10 * k]], 2.6, INK, 0.1)); }
  const heart = (ctx, r, x, y, k, col) => at(ctx, x, y, 0, k, () => K.shape(ctx, r, [[0, 12], [-13, -1], [-12, -10], [-5, -13], [0, -7], [5, -13], [12, -10], [13, -1]], col || RED, 3));
  const drop = (ctx, r, x, y, k, col) => K.shape(ctx, r, [[x, y - 9 * k], [x + 6 * k, y + 2 * k], [x, y + 8 * k], [x - 6 * k, y + 2 * k]], col || BLUE, 2.5);
  function speed(ctx, r, x, y, len, n, ang, gap) { for (let i = 0; i < n; i++) at(ctx, x, y + (i - (n - 1) / 2) * (gap || 10), ang || 0, 1, () => K.line(ctx, r, [[0, 0], [-len * (0.6 + 0.4 * r()), 0]], 2.6, INK, 0.3)); }
  function puff(ctx, r, x, y, k, col) { [[-10, 2, 8], [0, -4, 10], [11, 1, 8]].forEach(q => K.blob(ctx, r, x + q[0] * k, y + q[1] * k, q[2] * k, q[2] * k * 0.85, col || CREAM, 2.5)); }
  function zz(ctx, r, x, y, k) { K.line(ctx, r, [[x, y], [x + 8 * k, y], [x, y + 8 * k], [x + 8 * k, y + 8 * k]], 2.4, INK, 0.1); }
  function shadow(ctx, x, w, a) { ctx.save(); ctx.globalAlpha *= a === undefined ? 0.16 : a; ctx.fillStyle = INK; ctx.beginPath(); ctx.ellipse(x, GY + 1, w, 6, 0, 0, Math.PI * 2); ctx.fill(); ctx.restore(); }
  function dust(ctx, r, x, k, t) { if (t <= 0 || t >= 1) return; ctx.save(); ctx.globalAlpha *= 1 - t; [-1, 1].forEach(s => puff(ctx, r, x + s * (24 + 30 * t) * k, GY - 6 - 6 * t, 0.55 * k * (0.7 + t), PAPER)); ctx.restore(); }
  function feather(ctx, r, x, y, rot, k) { at(ctx, x, y, rot, k, () => { K.shape(ctx, r, [[-20, 0], [-7, -8], [12, -7], [22, 0], [12, 6], [-7, 7]], CREAM, 3); K.line(ctx, r, [[-28, 0], [20, 0]], 2, INK, 0.1); }); }
  function halo(ctx, r, x, y, rot, k) { at(ctx, x, y, rot, k, () => { const e = K.ellipsePts(0, 0, 17, 6, 14).concat([[17, 0]]); K.line(ctx, r, e, 7.5, INK, 0.2); K.line(ctx, r, e, 3.8, YELLOW, 0.2); }); }
  function eyeball(ctx, r, x, y, k, look) { at(ctx, x, y, 0, k, () => { K.blob(ctx, r, 0, 0, 12, 12, CREAM, 3.5); K.blob(ctx, r, (look || 0) * 4, 1, 6.5, 6.5, RED, 2.2); dot(ctx, r, (look || 0) * 5, 1, 2.8); [[-11, -3], [-9, 6]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[0] - 4, q[1] + 1]], 1.6, RED, 0.1)); }); }
  // œuf, trou, faille : d'où sortent les bêtes
  function egg(ctx, r, x, y, k, rot, crack, top) {
    at(ctx, x, y, rot || 0, k, () => {
      if (top === undefined) { oval(ctx, r, 0, -27, 22, 28, CREAM, 4.5); [[-8, -40], [9, -22], [-4, -14]].forEach(q => dot(ctx, r, q[0], q[1], 2.6, GREEN)); }
      if (crack) K.line(ctx, r, [[-20, -30], [-12, -24], [-6, -32], [2, -25], [8, -33], [14, -26], [20, -31]].slice(0, 2 + Math.round(crack * 5)), 3, INK, 0.2);
    });
  }
  function eggCup(ctx, r, x, y, k, rot) { at(ctx, x, y, rot || 0, k, () => { K.shape(ctx, r, [[-22, -26], [-14, -20], [-7, -28], [1, -21], [8, -29], [15, -21], [22, -27], [21, -12], [14, -2], [0, 1], [-14, -2], [-21, -12]], CREAM, 4.5); dot(ctx, r, 9, -12, 2.4, GREEN); }); }
  function eggCap(ctx, r, x, y, k, rot) { at(ctx, x, y, rot || 0, k, () => { K.shape(ctx, r, [[-20, 0], [-18, -14], [-8, -24], [6, -24], [16, -15], [20, 0], [13, -6], [6, 2], [-1, -6], [-8, 2], [-14, -5]], CREAM, 4); dot(ctx, r, -6, -14, 2.4, GREEN); }); }
  function hole(ctx, r, x, w, h) { if (w < 2) return; K.blob(ctx, r, x, GY - 1, w, h, NIGHT, 3.5); }
  function crack(ctx, r, x, w, k) {
    if (k <= 0) return;
    const pts = [[-1, 0], [-0.8, -0.18], [-0.55, 0.05], [-0.3, -0.3], [-0.05, 0.02], [0.2, -0.25], [0.42, 0.04], [0.66, -0.2], [0.85, 0.02], [1, -0.05], [0.7, 0.3], [0.3, 0.22], [0, 0.35], [-0.4, 0.24], [-0.75, 0.3]];
    K.shape(ctx, r, pts.map(q => [x + q[0] * w * k, GY - 2 + q[1] * 16 * k]), NIGHT, 3.5);
  }
  function rays(ctx, r, x, y, k, a) {
    if (a <= 0) return;
    ctx.save(); ctx.globalAlpha *= clamp(a, 0, 1);
    for (let i = 0; i < 14; i++) {
      const ang = i / 14 * Math.PI * 2 + 0.1, l0 = 15 * k, l1 = (i % 2 ? 27 : 38) * k * (0.7 + 0.3 * a), h = i % 2 ? 0.17 : 0.21;
      K.shape(ctx, r, [[x + Math.cos(ang - h) * l0, y + Math.sin(ang - h) * l0], [x + Math.cos(ang) * l1, y + Math.sin(ang) * l1], [x + Math.cos(ang + h) * l0, y + Math.sin(ang + h) * l0]], i % 2 ? RED : YELLOW, 2);
    }
    ctx.restore();
  }
  // une âme qui monte : la forme en pointillés, rien que du papier
  function ghostWisp(ctx, r, x, y, k, a, f, bow) {
    if (a <= 0) return;
    ctx.save(); ctx.globalAlpha *= clamp(a, 0, 1);
    at(ctx, x, y, 0, k, () => {
      const s = Math.sin(f * 1.7) * 4;
      ctx.setLineDash([5, 5]);
      K.shape(ctx, r, K.ellipsePts(2, -7, 12, 10, 12), PAPER, 2.5); K.line(ctx, r, [[-6, 0], [-2, 10], [-6, 20], [-1, 30 + s]], 2.5, INK, 0.3);
      ctx.setLineDash([]);
      dot(ctx, r, -1, -8, 1.8); dot(ctx, r, 6, -8, 1.8);
      if (bow) { K.shape(ctx, r, [[1, 4], [-7, 0], [-7, 8]], RED, 1.8); K.shape(ctx, r, [[3, 4], [11, 0], [11, 8]], RED, 1.8); dot(ctx, r, 2, 4, 2, RED); }
    });
    ctx.restore();
  }

  // ---------- les yeux ----------
  // e : 'open' | 'proud' (paupière mi-close, très fière) | 'shut' | 'x' | 'mad' (iris rouge) | 'wide' (petite pupille) | 'sleepy' | 'glare'
  function eye(ctx, r, x, y, rad, e, lid, look) {
    const lx = look ? look[0] : 0, ly = look ? look[1] : 0;
    if (e === 'shut') { K.line(ctx, r, [[x - rad, y - rad * 0.1], [x - rad * 0.3, y + rad * 0.4], [x + rad * 0.4, y + rad * 0.4], [x + rad, y - rad * 0.15]], Math.max(2.4, rad * 0.34), INK, 0.15); return; }
    if (e === 'x') { [-1, 1].forEach(d => K.line(ctx, r, [[x - d * rad * 0.75, y - rad * 0.75], [x + d * rad * 0.75, y + rad * 0.75]], Math.max(2.4, rad * 0.32), INK, 0.1)); return; }
    oval(ctx, r, x, y, rad, rad, CREAM, Math.max(2, rad * 0.26));
    if (e === 'wide') { oval(ctx, r, x + rad * 0.12 + lx * rad * 0.4, y + ly * rad * 0.4, rad * 0.26, rad * 0.26, INK, 0); return; }
    const ix = x + lx * rad * 0.28 + rad * 0.1, iy = y + ly * rad * 0.28;
    oval(ctx, r, ix, iy, rad * 0.62, rad * 0.62, e === 'mad' || e === 'glare' ? RED : YELLOW, Math.max(1.2, rad * 0.13));
    oval(ctx, r, ix + rad * 0.06, iy, rad * 0.3, rad * 0.3, INK, 0);
    oval(ctx, r, ix - rad * 0.12, iy - rad * 0.16, rad * 0.11, rad * 0.11, CREAM, 0);
    if (e === 'proud' || e === 'sleepy' || e === 'glare') {
      const k = e === 'sleepy' ? 0.6 : e === 'glare' ? 0.42 : 0.34; // part de l'œil sous la paupière
      const tilt = e === 'glare' ? rad * 0.35 : 0, top = y - rad * 1.2, cut = y - rad + rad * 2 * k;
      K.shape(ctx, r, [[x - rad * 1.2, top], [x + rad * 1.2, top], [x + rad * 1.15, cut - tilt], [x - rad * 1.15, cut + tilt]], lid || GREEN, 0);
      K.line(ctx, r, [[x - rad * 1.05, cut + tilt], [x + rad * 1.05, cut - tilt]], Math.max(2.2, rad * 0.3), INK, 0.15);
    }
  }
  // la langue fourchue, depuis le bout du museau (repère de la tête)
  function tongue(ctx, r, x, y, len, ang, droop) {
    if (len <= 0.05) return;
    at(ctx, x, y, ang || 0, 1, () => {
      const L = 16 * len, d = droop || 0;
      K.line(ctx, r, [[0, 0], [L * 0.5, d * 6], [L, -2 + d * 12]], 3.2, RED, 0.2);
      K.line(ctx, r, [[L, -2 + d * 12], [L + 6, -6 + d * 12]], 2.8, RED, 0.1); K.line(ctx, r, [[L, -2 + d * 12], [L + 6, 2 + d * 12]], 2.8, RED, 0.1);
    });
  }

  // =====================================================================================================
  // LA COULEUVRE : petite, verte, ventre crème, nœud papillon rouge. Très fière d'elle.
  // =====================================================================================================
  const C_REST = [[34, 210], [50, 225], [92, 225], [124, 216], [142, 194], [138, 168], [120, 148], [108, 124], [112, 100], [130, 84], [152, 78]];
  const C_COIL = [[34, 210], [50, 225], [90, 225], [118, 218], [132, 202], [124, 184], [106, 172], [96, 154], [100, 136], [114, 124], [130, 120]];
  const C_LUNGE = [[42, 212], [58, 226], [96, 225], [124, 218], [144, 204], [154, 186], [161, 170], [168, 158], [175, 150], [182, 146], [188, 144]];
  const C_BACK = [[34, 210], [50, 225], [92, 225], [120, 216], [134, 196], [126, 174], [106, 160], [90, 142], [86, 122], [94, 106], [110, 98]];
  const C_DOWN = [[52, 196], [38, 206], [36, 216], [56, 214], [78, 209], [100, 214], [122, 209], [140, 213], [154, 211], [164, 212], [174, 213]];
  const C_EGG = C_REST.map((q, i) => [112 + (q[0] - 112) * 0.3, 214 + (q[1] - 214) * (i < 3 ? 0.1 : 0.5)]);
  const LEAF = '#36603e', BELLY = '#f0d690';
  const cW = (u, bul) => 1.5 + 24.5 * ss(0, 0.3, u) - 4 * ss(0.65, 1, u) + (bul ? bul.a * Math.exp(-Math.pow((u - bul.u) / 0.08, 2)) : 0);

  function couleuvreHead(ctx, r, P) {
    const m = P.mouth || 0, e = P.eye || 'proud';
    if (P.flip) ctx.scale(1, -1);
    if (m > 0.08) {
      // gueule ouverte : la mâchoire du bas tombe, celle du haut se lève, l'intérieur sombre et deux crocs
      const up = -0.4 * m, dn = 0.6 * m;
      K.shape(ctx, r, jaw([[-4, -2], [12, 0], [34, 0], [44, -3]], [-6, 2], up).concat(jaw([[37, 4], [28, 1], [12, 0], [-4, -2]], [-6, 2], dn)), MAW, 0);
      at(ctx, -6, 2, dn, 1, () => K.shape(ctx, r, [[-4, -2], [12, 0], [28, 1], [37, 4], [26, 11], [6, 12], [-6, 8]], GREEN, 4));
      at(ctx, -6, 2, up, 1, () => {
        K.shape(ctx, r, [[-4, -15], [10, -20], [26, -18], [38, -11], [44, -3], [34, 0], [12, 0], [-4, -2]], GREEN, 4);
        [[30, 0], [21, 0]].forEach(q => K.shape(ctx, r, [[q[0] - 3, q[1] - 1], [q[0], q[1] + 8], [q[0] + 3, q[1] - 1]], CREAM, 1.8));
        eye(ctx, r, 15, -8, 8.5, e === 'proud' ? 'mad' : e, GREEN, P.look);
        dot(ctx, r, 37, -9, 1.8);
      });
      return;
    }
    K.shape(ctx, r, [[-10, -13], [6, -17], [24, -15], [36, -8], [41, 0], [34, 8], [16, 12], [-2, 12], [-11, 6]], GREEN, 4);
    K.line(ctx, r, [[40, 2], [30, 5], [19, 4]], 2.4, INK, 0.2);
    dot(ctx, r, 33, -6, 1.8);
    eye(ctx, r, 11, -4, 8.5, e, GREEN, P.look);
    tongue(ctx, r, 41, 1, P.tongue || 0, 0.12, P.droop);
  }
  function bowTie(ctx, r, B, u, k, rot) {
    const a = along(B, u), ang = Math.atan2(a.ty, a.tx) + Math.PI / 2 + (rot || 0);
    at(ctx, a.x, a.y, ang, k || 1, () => {
      K.shape(ctx, r, [[-2, 0], [-14, -9], [-15, 9]], RED, 3); K.shape(ctx, r, [[2, 0], [14, -9], [15, 9]], RED, 3);
      K.blob(ctx, r, 0, 0, 4.4, 5, RED, 2.6); dot(ctx, r, -9, 0, 1.5, CREAM); dot(ctx, r, 9, 0, 1.5, CREAM);
    });
  }
  function drawCouleuvre(ctx, r, P) {
    const spine = P.spine;
    if (!P.noShadow) shadow(ctx, (spine[1][0] + spine[4][0]) / 2, 50 * (P.shadowK || 1));
    const B = tube(ctx, r, spine, { w: u => cW(u, P.bulge) * (P.thin || 1), fill: GREEN, lw: 4.5, step: 8,
      deco: (c, B, i0, i1) => {
        belly(c, r, B, i0, i1, P.bellyTop ? 1 : -1, 0.3, BELLY);
        for (let i = i0 + 2; i <= i1 - 2; i += 3) { const w = B.w[i] * 0.5, s = P.bellyTop ? -1 : 1; K.line(c, r, [[B.p[i][0] + s * B.nx[i] * w - B.tx[i] * 3, B.p[i][1] + s * B.ny[i] * w - B.ty[i] * 3], [B.p[i][0] + s * B.nx[i] * w * 0.1 + B.tx[i] * 3, B.p[i][1] + s * B.ny[i] * w * 0.1 + B.ty[i] * 3]], 3.2, LEAF, 0.1); }
      } });
    const t = tip(B);
    at(ctx, t[0], t[1], t[2] + (P.headRot || 0), P.headK || 1.2, () => couleuvreHead(ctx, r, P));
    if (!P.noBow) bowTie(ctx, r, B, 0.84, 1.3, P.bowRot);
    return B;
  }

  function poseCouleuvre(clip, f) {
    const P = { spine: C_REST, eye: 'proud', headRot: -0.14, fx: [] };
    if (clip === 'repos') {
      // 0–7 : la boucle calme (elle se balance, fière) ; 8–15 : la fioriture (langue deux fois, menton levé, clin d'œil), jouée de temps en temps
      const calm = f < 8, g = f - 8, ph = calm ? f / 8 * Math.PI * 2 : 0;
      P.spine = C_REST.map((q, i) => { const wg = i < 3 ? 0 : Math.pow((i - 2) / 8, 1.5); return [q[0] + 5 * Math.sin(ph) * wg + (i === 0 ? 2 * Math.cos(ph * 2) : 0), q[1] - 2.5 * Math.sin(ph * 2) * wg + (i === 0 ? 2 * Math.sin(ph * 2) : 0)]; });
      P.headRot = calm ? -0.16 + 0.06 * Math.sin(ph + 0.7) : key(g, [[0, -0.16], [2, -0.34], [5, -0.34], [7, -0.16]]);
      P.tongue = calm ? 0 : ({ 1: 0.6, 2: 1, 3: 0.3, 4: 0.7, 5: 1, 6: 0.2 }[g] || 0);
      if (!calm && g === 6) P.eye = 'shut';
      P.look = [0.4, 0];
      P.bowRot = calm ? 0.1 * Math.sin(ph * 2) : 0.14 * Math.sin(g * 1.6);
      return P;
    }
    if (clip === 'arrive') {
      // l'œuf saute, tremble, se fend : la Couleuvre sort, très fière, la coquille roule
      const eggK = key(f, [[0, 0.35], [1, 0.85], [2, 1.05], [3, 1]]), hop = f === 1 ? -12 : 0;
      P.egg = { k: eggK, hop: hop, rot: { 3: -0.16, 4: 0.16, 5: -0.05 }[f] || 0, crack: f >= 3 ? Math.min(1, (f - 2) / 2) : 0, sq: f === 2 ? [1.1, 0.9] : 1 };
      P.hidden = f < 6;
      if (f === 5) P.peek = true;
      if (f >= 6) {
        const t = key(f, [[6, 0.15], [7, 0.55], [8, 1.1], [9, 0.96], [10, 1]]);
        P.spine = mix(C_EGG, C_REST, t).map(q => [q[0], q[1] - (f === 8 ? 6 : 0)]);
        P.mouth = f === 6 || f === 7 ? 0.7 : 0; P.eye = f <= 7 ? 'wide' : 'proud'; P.headRot = f <= 7 ? -0.35 : -0.16;
        P.thin = f === 8 ? 0.92 : 1; P.headK = f === 6 ? 1.0 : 1.2;
      }
      P.cap = f === 5 ? [0, -6, 0.1, 1] : f === 6 ? [22, -36, 0.7, 1] : f === 7 ? [44, -50, 1.4, 0.6] : null;
      P.cup = f >= 6 ? (f <= 8 ? [0, 0, 0, 1] : f === 9 ? [-22, -5, -0.6, 1] : f === 10 ? [-40, -11, -1.3, 0.6] : [-52, -15, -1.8, 0.25]) : null;
      P.dust = f <= 2 ? f / 3 + 0.15 : -1;
      if (f >= 10) P.fx.push((c, r) => { sparkle(c, r, 214, 58, f === 10 ? 1 : 0.6); sparkle(c, r, 84, 70, f === 10 ? 0.7 : 0.4); });
      return P;
    }
    if (clip === 'mord') {
      const s = key(f, [[0, 0], [1, 1], [2, 1.08], [3, 1.6], [4, 2], [5, 2.04], [6, 1.94], [7, 1.45], [8, 1.1], [9, 0]]);
      P.spine = s <= 1 ? mix(C_REST, C_COIL, s) : mix(C_COIL, C_LUNGE, s - 1);
      P.eye = f >= 1 && f <= 6 ? 'mad' : 'proud';
      P.mouth = { 2: 0.3, 3: 1, 4: 1 }[f] || 0;
      P.headRot = f >= 3 && f <= 6 ? 0.06 : f <= 2 ? 0.1 : -0.12;
      if (f === 1 || f === 2) P.spine = shift(P.spine, (f % 2 ? 1 : -1) * 1.5, 0);
      if (f === 3 || f === 4) { const h = P.spine[P.spine.length - 1]; P.fx.push((c, r) => speed(c, r, h[0] - 26, h[1] - 6, 30, 3, 0, 10)); }
      if (f === 5) P.fx.push((c, r) => bang(c, r, 228, 150, 0.8, YELLOW));
      if (f === 6) P.fx.push((c, r) => bang(c, r, 228, 148, 0.5, RED));
      return P;
    }
    if (clip === 'touche') {
      const s = key(f, [[0, 0.75], [1, 1], [2, 0.6], [3, 0.25], [4, -0.06], [5, 0]]);
      P.spine = s >= 0 ? mix(C_REST, C_BACK, s) : shift(C_REST, 2, 0);
      P.eye = f <= 1 ? 'x' : f <= 3 ? 'shut' : f === 4 ? 'wide' : 'proud';
      P.mouth = f <= 1 ? 0.45 : 0; P.headRot = -0.16 - 0.25 * Math.max(0, s);
      if (f <= 2) P.fx.push((c, r) => { const a = f === 0 ? 0 : 1; star(c, r, 88 - 10 * a, 70 + 4 * a, 0.9); star(c, r, 126 + 6 * a, 58, 0.7); if (f >= 1) drop(c, r, 140, 76, 0.6); });
      if (f === 0) P.fx.push((c, r) => bang(c, r, 136, 140, 0.6, CREAM, RED));
      return P;
    }
    if (clip === 'nourri') {
      P.headRot = key(f, [[0, -0.5], [1, -0.7], [2, -0.45], [3, -0.2], [7, -0.16]]);
      P.mouth = { 0: 0.3, 1: 1, 2: 0.7 }[f] || 0; P.eye = f <= 2 ? 'wide' : 'proud';
      P.look = f <= 2 ? [0.3, -1] : [0.4, 0];
      if (f >= 3 && f <= 6) P.bulge = { u: [0.9, 0.76, 0.6, 0.44][f - 3], a: 16 };
      const lean = f === 6 ? -4 : 0;
      P.spine = C_REST.map((q, i) => [q[0] + lean * (i > 3 ? (i - 3) / 7 : 0), q[1] - (f === 6 && i > 3 ? 2 : 0)]);
      if (f <= 2) P.fx.push((c, r) => feather(c, r, [186, 180, 172][f], [24, 46, 68][f], [0.5, 1.3, 2.1][f], 0.6));
      if (f >= 5) P.fx.push((c, r) => heart(c, r, 196, f === 5 ? 56 : f === 6 ? 42 : 30, f === 7 ? 0.6 : 0.8));
      return P;
    }
    if (clip === 'mort') {
      // elle tombe sur le dos, la langue dehors ; son âme monte
      const s = key(f, [[0, 0], [1, 0.35], [2, 0.75], [3, 1]]);
      const C_FALL = C_REST.map((q, i) => [q[0] + i * 2.5, q[1] + (226 - q[1]) * 0.5]);
      P.spine = f === 0 ? shift(mix(C_REST, C_BACK, 0.5), 1, 0) : s < 0.75 ? mix(C_REST, C_FALL, s / 0.75) : mix(C_FALL, C_DOWN, (s - 0.75) / 0.25);
      if (f >= 4) P.spine = C_DOWN.map((q, i) => [q[0], q[1] - (f === 4 && i < 2 ? 5 * (2 - i) : 0)]);
      P.eye = 'x'; P.mouth = f === 0 ? 0.5 : 0; P.tongue = f >= 3 ? 0.8 : 0; P.droop = f >= 3 ? 1 : 0;
      P.headRot = f >= 3 ? 0.05 : f === 2 ? 0.6 : 0.2; P.flip = f >= 3; P.bellyTop = f >= 3;
      P.bowRot = f >= 3 ? 0.5 : 0;
      P.alpha = key(f, [[5, 1], [6, 0.85], [7, 0.65], [8, 0.42], [9, 0.22], [10, 0.08], [11, 0]]);
      if (f >= 6) P.fx.push((c, r) => ghostWisp(c, r, [200, 192, 186, 180, 176, 174][f - 6], [180, 148, 116, 86, 58, 34][f - 6], 1.3, key(f, [[6, 0.5], [7, 0.9], [9, 0.8], [11, 0.15]]), f, true));
      return P;
    }
    return P;
  }
  function renderCouleuvre(ctx, r, P) {
    if (P.egg) {
      const E = P.egg;
      if (P.dust >= 0) dust(ctx, r, 112, 1, P.dust);
      shadow(ctx, 112, 26 * E.k);
      if (P.hidden) {
        at(ctx, 112, GY + E.hop, E.rot, Array.isArray(E.sq) ? E.sq : E.k, () => {
          egg(ctx, r, 0, 0, 1, 0, E.crack);
          if (P.peek) { K.shape(ctx, r, [[-16, -30], [-6, -36], [6, -34], [16, -30], [8, -26], [-8, -26]], INK, 0); K.blob(ctx, r, 2, -31, 3.4, 3, YELLOW, 1.2); }
        });
      }
    }
    if (P.cap) { ctx.save(); ctx.globalAlpha *= P.cap[3]; eggCap(ctx, r, 112 + P.cap[0], GY - 52 + P.cap[1], 1, P.cap[2]); ctx.restore(); }
    if (!P.hidden) {
      ctx.save(); if (P.alpha !== undefined) ctx.globalAlpha *= P.alpha;
      if (P.alpha === undefined || P.alpha > 0) drawCouleuvre(ctx, r, Object.assign({ noShadow: !!P.egg }, P));
      ctx.restore();
    }
    if (P.cup) { ctx.save(); ctx.globalAlpha *= P.cup[3]; eggCup(ctx, r, 112 + P.cup[0], GY + P.cup[1], 1, P.cup[2]); ctx.restore(); }
    P.fx.forEach(fn => fn(ctx, r));
  }

  // =====================================================================================================
  // L'HYDRE : corps en motte, ocre taché de rouge ; trois têtes qui se chamaillent : la grincheuse (à gauche), la bêta (au milieu), la dormeuse (à droite).
  // =====================================================================================================
  const H_NECK = [
    [[96, 208], [84, 182], [70, 160], [62, 138], [72, 118]],
    [[110, 206], [112, 176], [118, 148], [116, 120], [128, 96]],
    [[124, 208], [138, 188], [152, 174], [168, 168], [184, 166]],
  ];
  const H_ROT = [0.35, 0.55, 0.18];
  const H_BACK = [
    [[96, 208], [88, 188], [76, 172], [64, 160], [56, 148]],
    [[110, 206], [108, 184], [104, 166], [96, 150], [90, 136]],
    [[124, 208], [128, 192], [130, 180], [126, 168], [120, 158]],
  ];
  const H_LUNGE = [
    [[96, 208], [104, 182], [120, 154], [140, 130], [160, 112]],
    [[110, 206], [128, 188], [150, 172], [170, 162], [188, 156]],
    [[124, 208], [146, 206], [166, 204], [184, 206], [196, 208]],
  ];
  const H_LROT = [0.0, 0.05, 0.08];
  const H_TAIL = [[36, 186], [30, 200], [40, 214], [60, 220], [80, 216]];
  const hW = (u, bul) => 9.5 + 9.5 * ss(0, 0.35, u) - 1.5 * ss(0.7, 1, u) + (bul ? bul.a * Math.exp(-Math.pow((u - bul.u) / 0.09, 2)) : 0);
  const KINDS = ['grincheuse', 'beta', 'dormeuse'];

  function hydraHead(ctx, r, kind, H) {
    const m = H.mouth || 0, e = H.eye || (kind === 'grincheuse' ? 'glare' : kind === 'dormeuse' ? 'sleepy' : 'wide');
    const lid = YELLOW;
    if (H.flip) ctx.scale(1, -1);
    if (m > 0.08) {
      const up = -0.45 * m, dn = 0.6 * m;
      K.shape(ctx, r, jaw([[-3, 0], [7, 2], [23, 2], [30, 0]], [-3, 2], up).concat(jaw([[27, 4], [20, 1], [8, 0], [-3, -2]], [-3, 2], dn)), MAW, 0);
      at(ctx, -3, 2, dn, 1, () => K.shape(ctx, r, [[-3, -2], [8, 0], [20, 1], [27, 4], [19, 9], [4, 9], [-5, 6]], YELLOW, 3.5));
      at(ctx, -3, 2, up, 1, () => {
        K.shape(ctx, r, [[-3, -10], [7, -13], [18, -11], [27, -6], [30, 0], [23, 2], [7, 2], [-3, 0]], YELLOW, 3.5);
        [[21, 2], [14, 2]].forEach(q => K.shape(ctx, r, [[q[0] - 2.5, q[1] - 1], [q[0], q[1] + 6], [q[0] + 2.5, q[1] - 1]], CREAM, 1.5));
        eye(ctx, r, 8, -5, 5.8, e === 'sleepy' || e === 'wide' ? (e === 'wide' ? 'wide' : 'mad') : e, lid, H.look);
        if (kind === 'grincheuse') K.line(ctx, r, [[1, -14], [15, -9]], 3, INK, 0.1);
      });
      return;
    }
    if (kind === 'beta') {
      K.shape(ctx, r, [[-6, -10], [6, -14], [18, -12], [27, -5], [30, 2], [23, 8], [8, 10], [-6, 7]], YELLOW, 3.5);
      eye(ctx, r, 9, -4, 7, e, lid, H.look);
      K.line(ctx, r, [[29, 3], [20, 5], [12, 4]], 2.2, INK, 0.2);
      tongue(ctx, r, 24, 5, H.tongue === undefined ? 0.7 : H.tongue, 0.7, 0.6);
    } else if (kind === 'grincheuse') {
      K.shape(ctx, r, [[-6, -9], [8, -12], [20, -10], [29, -4], [31, 2], [24, 7], [8, 9], [-6, 6]], YELLOW, 3.5);
      eye(ctx, r, 9, -3, 5.8, e, lid, H.look);
      K.line(ctx, r, [[1, -12], [16, -6]], 3.2, INK, 0.1);
      K.line(ctx, r, [[30, 3], [20, 4], [12, 6]], 2.2, INK, 0.2);
      K.shape(ctx, r, [[17, 4], [19, 11], [21, 4]], CREAM, 1.6);
      tongue(ctx, r, 31, 2, H.tongue || 0, 0);
    } else {
      K.shape(ctx, r, [[-6, -8], [6, -11], [18, -9], [27, -3], [29, 3], [22, 8], [8, 9], [-6, 6]], YELLOW, 3.5);
      eye(ctx, r, 9, -2, 5.6, e, lid, H.look);
      K.line(ctx, r, [[28, 4], [20, 6], [13, 5]], 2.2, INK, 0.2);
      tongue(ctx, r, 29, 3, H.tongue || 0, 0.3);
    }
    dot(ctx, r, kind === 'beta' ? 25 : 26, -4, 1.5);
  }
  function drawHydra(ctx, r, P) {
    const M = P.mound || { cx: 110, cy: 204, rx: 44, ry: 26 };
    if (!P.noShadow) shadow(ctx, M.cx, M.rx + 10);
    ctx.save();
    if (P.clipY) { ctx.beginPath(); ctx.rect(0, 0, 256, P.clipY); ctx.clip(); }
    // la queue derrière la motte
    tube(ctx, r, P.tail || shift(H_TAIL, 0, P.mound ? P.mound.cy - 204 : 0), { w: u => 2.5 + 10 * ss(0, 0.8, u), fill: YELLOW, lw: 4, step: 7 });
    // les trois cous et leurs têtes : la dormeuse derrière, puis la grincheuse, la bêta devant
    const order = P.order || [2, 0, 1];
    order.forEach(k => {
      const N = P.necks[k];
      if (!N || N.hide) return;
      const B = tube(ctx, r, N.spine, { w: u => hW(u, N.bulge), fill: YELLOW, lw: 4, step: 6,
        deco: (c, B, i0, i1) => { for (let i = i0 + 3; i <= i1 - 2; i += 5) dot(c, r, B.p[i][0] + B.nx[i] * B.w[i] * 0.3, B.p[i][1] + B.ny[i] * B.w[i] * 0.3, 2.2, RED); } });
      const t = tip(B);
      at(ctx, t[0], t[1], t[2] + (N.rot || 0), N.k || 1.3, () => hydraHead(ctx, r, KINDS[k], N));
    });
    // la motte, par-dessus le pied des cous
    at(ctx, M.cx, M.cy, 0, [1 + (M.sx || 0), 1 + (M.sy || 0)], () => {
      const pts = [];
      for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2, c = Math.cos(a), s = Math.sin(a); pts.push([c * M.rx, s > 0 ? s * (M.ry - 1) * 0.55 + s * 2 : s * M.ry]); }
      K.shape(ctx, r, pts, YELLOW, 4.5);
      [[-22, -8, 5.5], [4, -14, 4.5], [22, -4, 5], [-6, 2, 3.5], [30, -14, 3]].forEach(q => K.blob(ctx, r, q[0], q[1], q[2], q[2] * 0.85, RED, 2));
      K.hatch(ctx, r, -30, 9, 30, 9, 9, 6, 1.4);
    });
    ctx.restore();
  }

  function poseHydra(clip, f) {
    const P = { necks: H_NECK.map((s, k) => ({ spine: s, rot: H_ROT[k] })), fx: [] };
    if (clip === 'repos') {
      // 0–7 : la boucle calme (les cous ondulent, la dormeuse ronfle) ; 8–15 : la dispute (la grincheuse pince la bêta, qui la fusille du regard)
      const calm = f < 8, g = f - 8, ph = calm ? f / 8 * Math.PI * 2 : 0;
      P.necks.forEach((N, k) => { N.spine = N.spine.map((q, i) => [q[0] + 3 * Math.sin(ph + k * 2.1) * (i / 4), q[1] + 1.5 * Math.cos(ph * 2 + k) * (i / 4)]); });
      const G = P.necks[0], B = P.necks[1], D = P.necks[2];
      const nip = calm ? 0 : key(g, [[0, 0], [1, 0.7], [2, 1], [3, 0.5], [4, 0]]);
      G.spine = mix(G.spine, [[96, 208], [88, 184], [82, 164], [88, 148], [98, 140]], nip);
      G.rot = lerp(H_ROT[0], -0.1, nip); G.mouth = !calm && g === 1 ? 0.7 : 0; G.eye = !calm && g >= 4 && g <= 6 ? 'shut' : 'glare';
      const fl = calm ? 0 : key(g, [[1, 0], [2, 1], [3, 0.8], [5, 0.3], [6, 0.3], [7, 0]]);
      B.spine = B.spine.map((q, i) => [q[0] + fl * 5 * (i / 4), q[1] - fl * 3 * (i / 4)]);
      B.eye = !calm && (g === 2 || g === 3) ? 'shut' : !calm && g >= 4 && g <= 6 ? 'mad' : 'wide'; B.mouth = !calm && g === 2 ? 0.45 : 0;
      B.rot = H_ROT[1] + (!calm && g >= 4 && g <= 6 ? 0.55 : 0); B.look = !calm && g >= 4 && g <= 6 ? [-1, 0.6] : [0.2, -0.6];
      B.tongue = !calm && g >= 2 && g <= 6 ? 0 : 0.7 + 0.3 * Math.sin(ph * 2);
      D.eye = 'sleepy'; D.rot = H_ROT[2] + 0.12 + 0.05 * Math.sin(ph);
      if (!calm && g === 2) P.fx.push((c, r) => bang(c, r, 104, 136, 0.4, CREAM, RED));
      if (calm && f >= 1 && f <= 6) P.fx.push((c, r) => { c.save(); c.globalAlpha *= f === 1 || f === 6 ? 0.5 : 1; zz(c, r, 214 + f * 2, 146 - f * 6, 0.8 + f * 0.08); c.restore(); });   // le « z » naît et s'efface en fondu
      return P;
    }
    if (clip === 'arrive') {
      // un trou noir s'ouvre, la motte en sort, puis les têtes une à une ; elles se disputent déjà
      P.hole = key(f, [[0, 0.4], [1, 1], [4, 1], [6, 0.7], [9, 0.35], [10, 0]]);
      const rise = key(f, [[1, 44], [2, 30], [3, 12], [4, -4], [5, 0]]);
      P.mound = { cx: 110, cy: 204 + rise, rx: 44, ry: 26, sx: f === 4 ? -0.06 : f === 5 ? 0.06 : 0, sy: f === 4 ? 0.08 : f === 5 ? -0.08 : 0 };
      P.clipY = f <= 4 ? GY + 1 : 0;
      P.hidden = f < 1;
      const pop = (start, k) => { const t = key(f, [[start - 1, 0], [start, 0.6], [start + 1, 1.08], [start + 2, 1]]); P.necks[k].hide = f < start; P.necks[k].spine = mix(H_NECK[k].map(q => [110 + (q[0] - 110) * 0.2, 206]), H_NECK[k], t); if (f === start) P.fx.push((c, r) => { const e = H_NECK[k][4]; sparkle(c, r, e[0] + 10, e[1] - 8, 0.9); }); };
      pop(5, 1); pop(6, 0); pop(7, 2);
      if (f >= 8 && f <= 9) { P.necks[0].rot = 0.9; P.necks[0].mouth = f === 9 ? 0.8 : 0.3; P.necks[1].rot = 1.2; P.necks[1].mouth = f === 9 ? 0.6 : 0; P.necks[1].eye = 'mad'; P.necks[2].eye = 'open'; }
      if (f >= 8 && f <= 9) P.fx.push((c, r) => { bang(c, r, 100, 102, 0.35, CREAM, RED); });
      P.dust = f >= 1 && f <= 4 ? (f - 1) / 4 : -1;
      return P;
    }
    if (clip === 'mord') {
      const s = key(f, [[0, 0], [1, 0.85], [2, 1], [3, 1.7], [4, 2], [5, 2.03], [6, 1.95], [7, 1.4], [8, 1.1], [9, 0]]);
      P.necks.forEach((N, k) => {
        N.spine = s <= 1 ? mix(H_NECK[k], H_BACK[k], s) : mix(H_BACK[k], H_LUNGE[k], s - 1);
        N.rot = s <= 1 ? lerp(H_ROT[k], 0.2, s) : lerp(0.2, H_LROT[k], Math.min(1, s - 1));
        N.mouth = f === 3 || f === 4 ? 1 : f === 2 ? 0.3 : 0;
        N.eye = f >= 1 && f <= 6 ? (k === 1 ? 'mad' : 'glare') : undefined;
      });
      if (f === 1 || f === 2) P.mound = { cx: 108, cy: 205, rx: 45, ry: 25, sx: 0.04, sy: -0.04 };
      if (f === 3 || f === 4) P.fx.push((c, r) => speed(c, r, 124, 150, 30, 4, 0, 14));
      if (f === 5) P.fx.push((c, r) => { bang(c, r, 198, 84, 0.6, YELLOW); bang(c, r, 228, 146, 0.7, YELLOW); bang(c, r, 232, 214, 0.55, YELLOW); });
      if (f === 6) P.fx.push((c, r) => { bang(c, r, 196, 86, 0.35, RED); bang(c, r, 226, 146, 0.4, RED); bang(c, r, 230, 212, 0.3, RED); });
      return P;
    }
    if (clip === 'touche') {
      // les trois têtes se cognent entre elles
      const s = key(f, [[0, 0.8], [1, 1], [2, 0.55], [3, 0.2], [4, -0.05], [5, 0]]);
      const BONK = [[[96, 208], [92, 184], [90, 160], [96, 140], [106, 126]], [[110, 206], [108, 180], [104, 158], [104, 140], [110, 126]], [[124, 208], [128, 186], [128, 166], [124, 150], [116, 140]]];
      P.necks.forEach((N, k) => { N.spine = s >= 0 ? mix(H_NECK[k], BONK[k], s) : shift(H_NECK[k], 2, 0); N.rot = lerp(H_ROT[k], [0.5, -0.9, 2.4][k], Math.max(0, s)); N.eye = f <= 1 ? 'x' : f <= 3 ? 'shut' : undefined; N.mouth = f <= 1 && k === 1 ? 0.5 : 0; });
      P.mound = { cx: 110, cy: 204, rx: 44, ry: 26, sx: f <= 1 ? 0.07 : 0, sy: f <= 1 ? -0.1 : 0 };
      if (f <= 3) P.fx.push((c, r) => { const a = f / 3; star(c, r, 96 - 14 * a, 108 - 10 * a, 0.9); star(c, r, 124 + 14 * a, 102 - 8 * a, 0.75); star(c, r, 108, 92 - 12 * a, 0.6); });
      if (f === 0) P.fx.push((c, r) => bang(c, r, 110, 126, 0.55, CREAM, RED));
      return P;
    }
    if (clip === 'nourri') {
      // une auréole tombe : elles se jettent toutes dessus, la bêta l'attrape, les deux autres boudent
      const UP = [[[96, 208], [92, 180], [94, 152], [104, 128], [116, 110]], [[110, 206], [114, 176], [122, 146], [128, 116], [134, 90]], [[124, 208], [138, 184], [148, 160], [150, 136], [146, 116]]];
      const g = key(f, [[0, 0.5], [1, 1], [2, 1], [3, 0.4], [4, 0], [7, 0]]);
      P.necks.forEach((N, k) => { N.spine = mix(H_NECK[k], UP[k], g); N.rot = lerp(H_ROT[k], [-0.5, -0.9, -1.2][k], g); N.eye = f <= 2 ? 'wide' : k === 1 ? 'proud' : 'glare'; N.mouth = (f === 1 || f === 2) && k !== 1 ? 0.8 : f === 1 && k === 1 ? 1 : 0; N.look = f <= 2 ? [0, -1] : k === 0 ? [1, -0.5] : k === 2 ? [-1, -0.5] : null; });
      P.necks[1].eye = f <= 2 ? 'wide' : 'proud';
      if (f >= 3 && f <= 5) P.necks[1].bulge = { u: [0.9, 0.6, 0.3][f - 3], a: 8 };
      if (f === 5 || f === 6) P.mound = { cx: 110, cy: 202, rx: 47, ry: 27, sx: 0.04, sy: 0.05 };
      if (f <= 2) P.fx.push((c, r) => halo(c, r, 150, [26, 58, 78][f], 0.15 * f, 0.8));
      if (f === 2) P.fx.push((c, r) => bang(c, r, 120, 110, 0.35, CREAM, RED));
      if (f >= 5) P.fx.push((c, r) => heart(c, r, 150, f === 5 ? 76 : f === 6 ? 62 : 50, 0.7));
      if (f >= 4) P.fx.push((c, r) => { K.line(c, r, [[64, 102], [74, 96]], 3, INK, 0.1); K.line(c, r, [[196, 124], [206, 130]], 3, INK, 0.1); });
      return P;
    }
    if (clip === 'mort') {
      // la dormeuse tombe, puis la grincheuse ; la bêta regarde ses sœurs, prend peur, tombe ; la motte s'affaisse et trois âmes montent
      const DOWN = [[[96, 208], [84, 214], [72, 218], [62, 220], [54, 220]], [[110, 206], [122, 196], [138, 198], [152, 204], [164, 208]], [[124, 208], [140, 214], [156, 218], [170, 220], [182, 220]]];
      const fall = (k, a, b) => { const t = key(f, [[a, 0], [b, 1]]); P.necks[k].spine = mix(H_NECK[k], DOWN[k], t); P.necks[k].rot = lerp(H_ROT[k], [Math.PI - 0.1, 0.05, 0.1][k], t); if (t > 0.5) { P.necks[k].eye = 'x'; P.necks[k].tongue = [0, 0.5, 0.8][k]; } };
      fall(2, 0, 2); fall(0, 2, 4); fall(1, 5, 7);
      if (f === 0) P.necks.forEach(N => { N.eye = 'wide'; });
      if (f >= 4 && f <= 5) { P.necks[1].eye = 'wide'; P.necks[1].look = [f === 4 ? -1 : 1, 0.6]; P.fx.push((c, r) => drop(c, r, 112, 96, 0.6)); }
      P.necks[0].flip = f >= 3;
      const sag = key(f, [[6, 0], [8, 1]]);
      P.mound = { cx: 110, cy: 204 + 6 * sag, rx: 44, ry: 26, sx: 0.1 * sag, sy: -0.25 * sag };
      P.alpha = key(f, [[7, 1], [8, 0.8], [9, 0.5], [10, 0.22], [11, 0]]);
      if (f >= 8) P.fx.push((c, r) => { const t = (f - 8) / 3, a = key(f, [[8, 0.7], [10, 0.7], [11, 0.2]]); ghostWisp(c, r, 70 + 4 * Math.sin(f), 170 - 110 * t, 0.75, a, f); ghostWisp(c, r, 112, 150 - 116 * t, 0.85, a, f + 1); ghostWisp(c, r, 156 - 4 * Math.sin(f), 174 - 104 * t, 0.75, a, f + 2); });
      return P;
    }
    return P;
  }
  function renderHydra(ctx, r, P) {
    if (P.hole !== undefined) { hole(ctx, r, 110, 52 * P.hole, 9 * P.hole); if (P.dust >= 0) dust(ctx, r, 110, 1, P.dust); }
    if (P.hidden) return;
    ctx.save(); if (P.alpha !== undefined) ctx.globalAlpha *= P.alpha;
    if (P.alpha === undefined || P.alpha > 0) drawHydra(ctx, r, Object.assign({ noShadow: P.hole !== undefined && P.hole > 0.3 }, P));
    ctx.restore();
    P.fx.forEach(fn => fn(ctx, r));
  }

  // =====================================================================================================
  // LE BASILIC : gros, sombre, losanges crème ; crête et barbillons rouges de coq, petit bec jaune ; un œil cousu, l'autre qui glace le sang.
  // =====================================================================================================
  const B_REST = [[66, 194], [48, 202], [52, 212], [80, 212], [118, 212], [150, 206], [164, 190], [154, 170], [130, 160], [112, 142], [114, 118], [130, 100], [148, 90]];
  const B_COIL = [[66, 194], [48, 202], [52, 212], [80, 212], [118, 212], [150, 206], [162, 190], [150, 176], [126, 170], [104, 158], [96, 140], [104, 124], [118, 116]];
  const B_LUNGE = [[66, 194], [48, 202], [52, 212], [80, 212], [118, 212], [150, 206], [166, 192], [170, 174], [162, 158], [156, 144], [160, 132], [168, 126], [176, 124]];
  const B_BACK = [[66, 194], [48, 202], [52, 212], [80, 212], [118, 212], [150, 206], [162, 190], [150, 172], [122, 164], [100, 148], [92, 126], [96, 108], [110, 98]];
  const bW = (u, bul, br) => (3 + 31 * ss(0, 0.3, u) - 7 * ss(0.72, 1, u)) * (1 + (br || 0)) + (bul ? bul.a * Math.exp(-Math.pow((u - bul.u) / 0.07, 2)) : 0);

  function basilicHead(ctx, r, P, col) {
    const m = P.mouth || 0, st = P.stone || 0;
    const C = { body: col.body, crest: tint(RED, STONE, st), beak: tint(YELLOW, STONE, st), wat: tint(RED, STONE_D, st) };
    // crête de coq (quatre lobes), à plat quand il a mal
    if (!P.noCrest) at(ctx, 0, -18, 0, [1, 1 - 0.5 * (P.crestFlat || 0)], () => {
      const j = P.crestJig || 0;
      K.shape(ctx, r, [[-12, 2], [-14, -12 + j], [-6, -8], [-2, -26 - j], [6, -12], [14, -30 + j], [20, -12], [30, -24 - j], [32, -8], [40, -10 + j], [38, 2]], C.crest, 3.5);
    });
    const open = m > 0.08;
    // barbillons
    at(ctx, 30, 13, (P.watJig || 0) + 0.4 * m, 1, () => { K.shape(ctx, r, [[-6, 0], [-3, 16], [3, 18], [4, 2]], C.wat, 3); K.shape(ctx, r, [[6, 0], [10, 12], [15, 12], [14, 0]], C.wat, 3); });
    if (open) {
      K.shape(ctx, r, jaw([[-6, 0], [10, 2], [36, 0], [56, 2]], [-8, 6], -0.35 * m).concat(jaw([[50, 6], [36, 2], [12, 0], [-6, -2]], [-8, 6], 0.55 * m)), MAW, 0);
      at(ctx, -8, 6, 0.55 * m, 1, () => { K.shape(ctx, r, [[-6, -2], [12, 0], [36, 2], [50, 6], [36, 14], [8, 16], [-8, 10]], C.body, 4.5); });
    }
    at(ctx, -8, 6, open ? -0.35 * m : 0, 1, () => {
      ctx.translate(8, -6);
      K.shape(ctx, r, [[-14, -18], [4, -25], [26, -25], [44, -17], [56, -7], [58, 2], [48, 8], [28, open ? 6 : 15], [2, open ? 8 : 17], [-14, open ? 6 : 10]], C.body, 5);
      if (open) [[46, 6], [36, 6], [24, 7]].forEach(q => K.shape(ctx, r, [[q[0] - 3, q[1] - 1], [q[0], q[1] + 9], [q[0] + 3, q[1] - 1]], CREAM, 1.8));
      else K.line(ctx, r, [[54, 5], [36, 8], [18, 8]], 2.6, INK, 0.2);
      // petit bec crochu
      K.shape(ctx, r, [[52, -8], [68, -4], [72, 4], [64, 2], [54, 7]], C.beak, 3);
      // l'œil cousu (près du bec)
      const tw = P.twitch || 0;
      if (tw > 0) { K.blob(ctx, r, 33, -8, 6, 4 * tw, MAW, 2); dot(ctx, r, 33, -8, 2 * tw, RED); }
      K.line(ctx, r, [[26, -9], [30, -6], [36, -6], [40, -9]], 2.8, INK, 0.1);
      [[28, -12, 28, -4], [33, -11, 33, -3], [38, -12, 38, -4]].forEach(q => K.line(ctx, r, [[q[0], q[1]], [q[2], q[3]]], 2.3, CREAM, 0.1));
      // le grand œil, celui qui fait peur même au Serpent
      const o = P.eyeOpen === undefined ? 1 : P.eyeOpen;
      if (o < 0.2) K.line(ctx, r, [[0, -7], [6, -3], [14, -3], [20, -7]], 3.2, INK, 0.2);
      else {
        const lx = (P.look || 0) * 3;
        oval(ctx, r, 10, -7, 12.5, 12.5 * Math.min(1, o), CREAM, 3.5);
        oval(ctx, r, 10 + lx, -7, 9, 9 * Math.min(1, o), tint(YELLOW, STONE, st), 2.2);
        oval(ctx, r, 10 + lx, -7, 5.6, 5.6 * Math.min(1, o), tint(RED, STONE_D, st), 0);
        oval(ctx, r, 10 + lx, -7, P.pupilW || 1.9, 6.2 * Math.min(1, o), INK, 0);
        if (!st) dot(ctx, r, 6 + lx, -11, 1.8, CREAM);
        if (o < 0.9) K.shape(ctx, r, [[-4, -22], [24, -22], [23, -7 - 12 * o], [-3, -7 - 12 * o]], C.body, 0);
        if (o < 0.9) K.line(ctx, r, [[-2, -7 - 12 * o + 1], [22, -7 - 12 * o + 1]], 2.8, INK, 0.1);
      }
      dot(ctx, r, 50, -4, 1.8);
    });
    tongue(ctx, r, 66, 2, P.tongue || 0, 0.15);
  }
  function drawBasilic(ctx, r, P) {
    const st = P.stone || 0, col = { body: tint(NIGHT, STONE, st) };
    if (!P.noShadow) shadow(ctx, 104, 62);
    const B = tube(ctx, r, P.spine, { w: u => bW(u, P.bulge, P.breath), fill: col.body, lw: 5, step: 8,
      deco: (c, B, i0, i1) => {
        belly(c, r, B, i0, i1, -1, 0.2, tint(OCHRE_D, STONE_D, st));
        for (let i = i0 + 2; i <= i1 - 1; i += 3) { const w = B.w[i] * 0.42, x = B.p[i][0] + B.nx[i] * w, y = B.p[i][1] + B.ny[i] * w; at(c, x, y, Math.atan2(B.ty[i], B.tx[i]), 1, () => K.shape(c, r, [[-6, 0], [0, -4.5], [6, 0], [0, 4.5]], tint(CREAM, '#cfcac0', st), 1.8)); }
        for (let i = i0 + 1; i <= i1; i += 3) { const w = B.w[i]; K.line(c, r, [[B.p[i][0] - B.nx[i] * w * 0.45, B.p[i][1] - B.ny[i] * w * 0.45], [B.p[i][0] - B.nx[i] * w * 0.85, B.p[i][1] - B.ny[i] * w * 0.85]], 1.6, INK, 0.1); }
      } });
    if (st > 0.05) {
      // la pierre se fend
      const cr = clamp((st - 0.05) / 0.95, 0, 1);
      [[0.3, 0.5], [0.45, 0.62], [0.6, 0.78], [0.72, 0.88], [0.16, 0.3]].forEach((q, j) => { if (cr < j * 0.15) return; const a = along(B, q[0]), b = along(B, q[1]); K.line(ctx, r, [[a.x + a.nx * a.w * 0.6, a.y + a.ny * a.w * 0.6], [lerp(a.x, b.x, 0.5) - a.nx * 4, lerp(a.y, b.y, 0.5)], [b.x - b.nx * b.w * 0.5, b.y - b.ny * b.w * 0.5]], 2.2, INK, 0.3); });
    }
    const t = tip(B);
    at(ctx, t[0], t[1], t[2] + (P.headRot || 0), 1, () => basilicHead(ctx, r, P, col));
    if (st > 0.5) { const a = along(B, 1); K.line(ctx, r, [[a.x - 6, a.y - 34], [a.x + 4, a.y - 18], [a.x - 2, a.y - 6]], 2.2, INK, 0.2); }
    return B;
  }

  // l'éboulement : des morceaux de pierre qui tombent et se tassent au sol
  const CHUNKS = (() => { const r = K.rnd(4242), out = []; for (let i = 0; i < 17; i++) { const u = 0.06 + i / 16 * 0.94; out.push({ u: u, dx: (r() - 0.5) * 14, dy: (r() - 0.5) * 10, sz: 9 + r() * 8 + (u > 0.9 ? 6 : 0), rot: (r() - 0.5) * 2.4, gx: (r() - 0.5) * 2, pts: [0, 1, 2, 3, 4, 5].map(k => { const a = k / 6 * Math.PI * 2 + r() * 0.5; return [Math.cos(a) * (0.75 + r() * 0.35), Math.sin(a) * (0.75 + r() * 0.35)]; }) }); } return out; })();
  // le tas de cailloux, posé de gauche à droite au pied du Basilic
  const PILE = CHUNKS.map((c, i) => [70 + (i % 6) * 22 + (Math.floor(i / 6) % 2) * 11, GY - c.sz * 0.55 - Math.floor(i / 6) * 11]);
  function crumble(ctx, r, B, t, alpha) {
    ctx.save(); ctx.globalAlpha *= alpha;
    CHUNKS.forEach((c, i) => {
      const a = along(B, c.u), d = (1 - c.u) * 0.45, lt = clamp((t - d) / (1 - d), 0, 1), g = lt * lt;
      const x0 = a.x + c.dx, y0 = a.y + c.dy - (c.u > 0.95 ? 16 : 0), x1 = PILE[i][0], y1 = PILE[i][1];
      at(ctx, lerp(x0, x1, lt), lerp(y0, y1, g), c.rot * lt, 1, () => K.shape(ctx, r, c.pts.map(q => [q[0] * c.sz, q[1] * c.sz]), i % 3 === 0 ? STONE_D : STONE, 3));
    });
    ctx.restore();
  }

  function poseBasilic(clip, f) {
    const P = { spine: B_REST, fx: [] };
    if (clip === 'repos') {
      // 0–7 : la boucle calme (il respire, la crête ballotte, la pupille bat) ; 8–15 : la fioriture (il fouille du regard, l'œil cousu tressaille, la langue)
      const calm = f < 8, g = f - 8, ph = calm ? f / 8 * Math.PI * 2 : 0;
      P.breath = 0.05 * Math.sin(ph);
      P.spine = B_REST.map((q, i) => { const wg = i < 6 ? 0 : (i - 5) / 7; return [q[0] + 3 * Math.sin(ph + 0.5) * wg, q[1] - 2 * Math.sin(ph) * wg]; });
      P.headRot = calm ? 0.04 * Math.sin(ph + 1) : 0.04 * Math.sin(1);
      P.crestJig = calm ? 2.2 * Math.sin(ph * 2) : 2.2 * Math.sin(g * 1.3); P.watJig = calm ? 0.12 * Math.sin(ph * 2 + 1) : 0.12 * Math.sin(g * 1.3 + 1);
      P.look = calm ? 0.6 : key(g, [[0, 0.6], [2, 0], [4, -0.8], [6, -0.8], [7, 0.6]]);
      P.pupilW = calm ? 1.6 + 1.6 * (0.5 + 0.5 * Math.sin(ph * 2)) : 1.4;
      P.twitch = calm ? 0 : ({ 3: 0.5, 4: 1, 5: 0.4 }[g] || 0);
      P.tongue = calm ? 0 : ({ 1: 0.7, 2: 1, 3: 0.3 }[g] || 0);
      return P;
    }
    if (clip === 'arrive') {
      // le sol se fend ; la crête sort d'abord, puis la tête ; le grand œil s'ouvre dans un éclair
      P.crack = key(f, [[0, 0.4], [1, 1], [7, 1], [9, 0.6], [11, 0]]);
      const rise = key(f, [[1, 150], [2, 128], [3, 104], [4, 70], [5, 34], [6, -6], [7, 2], [8, 0]]);
      P.spine = B_REST.map((q, i) => [q[0] + (i < 6 ? 0 : 0), q[1] + rise * (i < 6 ? 1 : 1)]);
      P.clipY = f <= 6 ? GY : 0;
      P.hidden = f < 2;
      P.eyeOpen = f <= 6 ? 0 : 1.2; P.mouth = f === 7 || f === 8 ? 0.85 : f === 9 ? 0.3 : 0;
      P.crestFlat = f === 6 ? 0.5 : 0; P.crestJig = f === 8 ? 4 : f === 9 ? -3 : 0;
      P.raysA = { 7: 0.8, 8: 1, 9: 0.6, 10: 0.25 }[f] || 0;
      P.dust = f >= 1 && f <= 6 ? (f - 1) / 6 : -1;
      if (f >= 2 && f <= 6) P.fx.push((c, r) => { [[64, -1], [150, 1]].forEach((q, j) => at(c, q[0] + q[1] * f * 5, GY - 10 - f * 3 + (j * 4), f * 0.6, 1, () => K.shape(c, r, [[-5, -4], [4, -5], [6, 3], [-3, 5]], NIGHT, 2))); });
      return P;
    }
    if (clip === 'mord') {
      // le regard d'abord (il affaiblit), puis le coup de tête, lourd
      const s = key(f, [[0, 0], [1, 0.4], [2, 1], [3, 1.7], [4, 2], [5, 2.04], [6, 1.95], [7, 1.4], [8, 1.1], [9, 0]]);
      P.spine = s <= 1 ? mix(B_REST, B_COIL, s) : mix(B_COIL, B_LUNGE, s - 1);
      P.headRot = s <= 1 ? lerp(0, -0.15, s) : lerp(-0.15, 0.32, Math.min(1, s - 1));
      P.eyeOpen = f <= 2 ? 1.25 : 1; P.pupilW = f <= 2 ? 1.1 : 1.9;
      P.raysA = { 0: 0.7, 1: 1, 2: 0.6 }[f] || 0;
      P.mouth = { 2: 0.4, 3: 1, 4: 1 }[f] || 0;
      P.crestJig = f === 5 ? 4 : f === 6 ? -3 : 0;
      if (f === 3 || f === 4) P.fx.push((c, r) => speed(c, r, 150, 120, 34, 3, 0.3, 13));
      if (f === 5) P.fx.push((c, r) => bang(c, r, 226, 156, 0.85, YELLOW));
      if (f === 6) P.fx.push((c, r) => bang(c, r, 224, 154, 0.55, RED));
      return P;
    }
    if (clip === 'touche') {
      const s = key(f, [[0, 0.8], [1, 1], [2, 0.55], [3, 0.22], [4, -0.06], [5, 0]]);
      P.spine = s >= 0 ? mix(B_REST, B_BACK, s) : shift(B_REST, 2, 0);
      P.headRot = -0.3 * Math.max(0, s); P.eyeOpen = f <= 2 ? 0 : 1; P.crestFlat = f <= 2 ? 0.8 : 0;
      P.mouth = f <= 1 ? 0.35 : 0;
      if (f === 3) P.pupilW = 1.2;
      if (f <= 2) P.fx.push((c, r) => { const a = f / 2; at(c, 136 - 20 * a, 54 - 16 * a, 1.5 * a, 1, () => K.shape(c, r, [[-5, 0], [0, -8], [5, 0], [0, 4]], RED, 2.2)); at(c, 104 - 10 * a, 62 - 22 * a, -1.2 * a, 1, () => K.shape(c, r, [[-4, 0], [0, -7], [4, 0], [0, 3]], RED, 2.2)); star(c, r, 90 - 6 * a, 92, 0.8); });
      if (f === 0) P.fx.push((c, r) => bang(c, r, 150, 120, 0.6, CREAM, RED));
      return P;
    }
    if (clip === 'nourri') {
      // il gobe un œil d'ange
      P.headRot = key(f, [[0, -0.45], [1, -0.6], [2, -0.4], [3, -0.12], [7, 0]]);
      P.mouth = { 0: 0.4, 1: 1, 2: 0.8 }[f] || 0; P.eyeOpen = f >= 5 && f <= 6 ? 0.45 : 1;
      if (f >= 3 && f <= 6) P.bulge = { u: [0.93, 0.76, 0.58, 0.4][f - 3], a: 14 };
      if (f === 3 || f === 4) P.crestJig = f === 3 ? 4 : -3;
      if (f <= 2) P.fx.push((c, r) => eyeball(c, r, [204, 196, 186][f], [26, 50, 70][f], 0.9, f - 1));
      if (f >= 5) P.fx.push((c, r) => { c.save(); c.globalAlpha *= f === 7 ? 0.5 : 1; puff(c, r, 214, f === 5 ? 70 : f === 6 ? 58 : 48, 0.9); c.restore(); });
      return P;
    }
    if (clip === 'mort') {
      // il se change en pierre, la peur dans l'œil ; la pierre se fend, la crête tombe, tout s'éboule
      P.spine = f === 0 ? shift(mix(B_REST, B_BACK, 0.35), (f % 2 ? 1 : -1) * 2, 0) : mix(B_REST, B_BACK, 0.35);
      P.headRot = -0.2; P.eyeOpen = 1.3; P.pupilW = 1.0; P.mouth = 0.45;
      P.stone = key(f, [[0, 0], [1, 0.35], [2, 0.7], [3, 1]]);
      P.noCrest = f >= 5;
      if (f >= 5 && f <= 7) P.fx.push((c, r) => at(c, 142 + (f - 5) * 8, 60 + (f - 5) * 52 + (f === 7 ? 30 : 0), 0.6 + (f - 5) * 0.9, 1, () => K.shape(c, r, [[-14, 2], [-16, -12], [-6, -8], [-2, -26], [6, -12], [14, -24], [20, -10], [26, 2]], STONE, 3)));
      P.crumble = f >= 6 ? key(f, [[6, 0.05], [7, 0.4], [8, 0.8], [9, 1]]) : 0;
      P.alpha = key(f, [[9, 1], [10, 0.6], [11, 0]]);
      return P;
    }
    return P;
  }
  function renderBasilic(ctx, r, P) {
    if (P.crack !== undefined) { crack(ctx, r, 110, 56, P.crack); if (P.dust >= 0) dust(ctx, r, 110, 1.2, P.dust); }
    if (!P.hidden) {
      ctx.save();
      if (P.clipY) { ctx.beginPath(); ctx.rect(0, 0, 256, P.clipY); ctx.clip(); }
      if (P.crumble > 0) {
        const Bx = tubeFrame(P.spine, u => bW(u));
        crumble(ctx, r, Bx, P.crumble, P.alpha === undefined ? 1 : P.alpha);
        if (P.crumble < 0.18) { ctx.save(); ctx.globalAlpha *= 1 - P.crumble / 0.18; drawBasilic(ctx, r, Object.assign({ noShadow: true }, P)); ctx.restore(); }
      } else {
        if (P.alpha !== undefined) ctx.globalAlpha *= P.alpha;
        const B = drawBasilic(ctx, r, Object.assign({ noShadow: P.crack !== undefined && P.crack > 0.3 }, P));
        if (P.raysA) {
          // l'éclair du regard : une couronne de rayons autour du grand œil
          const t = tip(B), ang = t[2] + (P.headRot || 0);
          rays(ctx, r, t[0] + Math.cos(ang) * 10 + Math.sin(ang) * 7, t[1] + Math.sin(ang) * 10 - Math.cos(ang) * 7, 1, P.raysA);
          const e = [t[0] + Math.cos(ang) * 10 + Math.sin(ang) * 7, t[1] + Math.sin(ang) * 10 - Math.cos(ang) * 7];
          oval(ctx, r, e[0], e[1], 12.5, 12.5, CREAM, 3.5); oval(ctx, r, e[0], e[1], 9, 9, YELLOW, 2.2); oval(ctx, r, e[0], e[1], 5.6, 5.6, RED, 0); oval(ctx, r, e[0], e[1], 1.1, 6.2, INK, 0);
        }
      }
      ctx.restore();
    }
    P.fx.forEach(fn => fn(ctx, r));
  }
  // repère de la colonne sans rien dessiner (pour l'éboulement)
  function tubeFrame(spine, w) {
    const p = resample(spline(spine, 6), 8), n = p.length, B = { p: p, n: n, nx: [], ny: [], tx: [], ty: [], w: [] };
    for (let i = 0; i < n; i++) { const a = p[Math.max(0, i - 1)], b = p[Math.min(n - 1, i + 1)]; let tx = b[0] - a[0], ty = b[1] - a[1]; const l = Math.hypot(tx, ty) || 1; tx /= l; ty /= l; B.tx.push(tx); B.ty.push(ty); B.nx.push(ty); B.ny.push(-tx); B.w.push(w(i / (n - 1)) / 2); }
    return B;
  }

  // ---------- l'entrée ----------
  const POSE = { couleuvre: poseCouleuvre, hydre: poseHydra, basilic: poseBasilic };
  const RENDER = { couleuvre: renderCouleuvre, hydre: renderHydra, basilic: renderBasilic };
  const SEED = { couleuvre: 53, hydre: 71, basilic: 89 };
  const names = ['couleuvre', 'hydre', 'basilic'];
  // image i (0–63) de la planche → [geste, image du geste]
  function clipOf(i) { for (const k in CLIPS) { const c = CLIPS[k]; if (i >= c[0] && i < c[0] + c[1]) return [k, i - c[0]]; } return ['repos', 0]; }
  // Le trait change toutes les deux images. Dans la boucle calme (0–7), quatre tracés : 0,0,1,1,2,2,3,3 puis la boucle repart,
  // le rythme reste régulier d'une boucle à l'autre (avec trois tracés, le même trait durait quatre images à la jointure).
  // Trait « posé » (inkKit.steady) : une forme qui grandit ou un œil qui se ferme ne font pas trembler le reste de la bête.
  function draw(ctx, id, clip, f, boilAt) {
    const g = CLIPS[clip][0] + f, boil = boilAt !== undefined ? boilAt : g < 8 ? Math.floor(g / 2) % 4 : Math.floor(g / 2) % 3;
    const r = K.rnd(SEED[id] + boil * 977 + 1);
    ctx.save(); ctx.lineJoin = 'round'; ctx.lineCap = 'round';
    if (K.steady) K.steady(1);
    try { RENDER[id](ctx, r, POSE[id](clip, f)); } finally { if (K.steady) K.steady(0); ctx.restore(); }
  }
  window.famAnim = { names: names, clips: CLIPS, impact: IMPACT, frame: 256, cols: 8, rows: 8, fps: 12, ground: GY, clipOf: clipOf, draw: draw,
    drawIndex: (ctx, id, i) => { const c = clipOf(i); draw(ctx, id, c[0], c[1]); } };
})();
