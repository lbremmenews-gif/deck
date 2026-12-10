// Atelier des cinématiques de Melchisedec : le moteur.
// Tout est dessiné en code, dans le trait du jeu (contour d'encre tremblé, aplats du tarot, papier).
// Repère : un écran de 1920 × 1080. Le temps est en secondes. Rien n'est aléatoire d'une image à l'autre :
// le tremblé d'une forme dépend de la forme (et d'un « bouillonnement » lent), jamais de l'image.
(function () {
  const CN = window.CN = {};
  const INK = '#15131a', CREAM = '#efe4c8', PAPER = '#f1e7cf', RED = '#c2412b', GREEN = '#4f7d55', BLUE = '#2b4f8f', YELLOW = '#e0ac35', FLESH = '#eac39a', NIGHT = '#45424d';
  CN.col = { INK, CREAM, PAPER, RED, GREEN, BLUE, YELLOW, FLESH, NIGHT };
  CN.W = 1920; CN.H = 1080;

  // ---------------------------------------------------------------- maths
  const clamp = (x, a, b) => x < a ? a : x > b ? b : x;
  const lerp = (a, b, k) => a + (b - a) * k;
  const seg = (t, a, b) => clamp((t - a) / (b - a), 0, 1);
  const TAU = Math.PI * 2;
  const E = {
    lin: x => x,
    in2: x => x * x, out2: x => 1 - (1 - x) * (1 - x), io2: x => x < .5 ? 2 * x * x : 1 - 2 * (1 - x) * (1 - x),
    in3: x => x * x * x, out3: x => 1 - Math.pow(1 - x, 3), io3: x => x < .5 ? 4 * x * x * x : 1 - Math.pow(-2 * x + 2, 3) / 2,
    in4: x => x * x * x * x, out4: x => 1 - Math.pow(1 - x, 4), io4: x => x < .5 ? 8 * x * x * x * x : 1 - Math.pow(-2 * x + 2, 4) / 2,
    out5: x => 1 - Math.pow(1 - x, 5), in5: x => x * x * x * x * x,
    ss: x => x * x * (3 - 2 * x),
    back: x => { const c = 1.70158; return 1 + (c + 1) * Math.pow(x - 1, 3) + c * Math.pow(x - 1, 2); },
    back2: x => { const c = 2.6; return 1 + (c + 1) * Math.pow(x - 1, 3) + c * Math.pow(x - 1, 2); },
    inBack: x => { const c = 1.70158; return (c + 1) * x * x * x - c * x * x; },
    elastic: x => x <= 0 ? 0 : x >= 1 ? 1 : Math.pow(2, -10 * x) * Math.sin((x * 10 - 0.75) * TAU / 3) + 1,
    bounce: x => { const n = 7.5625, d = 2.75; if (x < 1 / d) return n * x * x; if (x < 2 / d) return n * (x -= 1.5 / d) * x + 0.75; if (x < 2.5 / d) return n * (x -= 2.25 / d) * x + 0.9375; return n * (x -= 2.625 / d) * x + 0.984375; },
    hold: x => x < 1 ? 0 : 1,
    arc: x => 4 * x * (1 - x),                 // 0 → 1 → 0 (la bosse d'un saut)
    spring: x => 1 - Math.exp(-6 * x) * Math.cos(x * 11),   // dépasse, revient, se pose
  };
  // bruit stable
  function hash(a, b, c) {
    let n = (Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(c | 0, 2147483647 / 3 | 0)) | 0;
    n = Math.imul(n ^ (n >>> 13), 1274126177); n = n ^ (n >>> 16);
    return (n >>> 0) / 4294967296;
  }
  function rnd(seed) { let s = (seed * 9301 + 49297) % 233280 + 1; return () => { s = (s * 16807) % 2147483647; return s / 2147483647; }; }
  // bruit lisse à une dimension (pour les balancements)
  function noise1(x, seed) { const i = Math.floor(x), f = x - i, u = f * f * (3 - 2 * f); return lerp(hash(i, seed || 0, 1), hash(i + 1, seed || 0, 1), u) * 2 - 1; }

  // mélange de valeurs (nombres, tableaux, objets) et images clés
  function mixv(a, b, k) {
    if (typeof a === 'number' && typeof b === 'number') return a + (b - a) * k;
    if (Array.isArray(a) && Array.isArray(b)) return a.map((v, i) => b[i] === undefined ? v : mixv(v, b[i], k));
    if (a && b && typeof a === 'object' && typeof b === 'object') { const o = {}; for (const key in a) o[key] = b[key] === undefined ? a[key] : mixv(a[key], b[key], k); for (const key in b) if (!(key in o)) o[key] = b[key]; return o; }
    return k < 0.5 ? a : b;
  }
  // keys : [[t, valeur, lissage vers cette clé], ...]
  function kf(t, keys) {
    if (t <= keys[0][0]) return keys[0][1];
    for (let i = 1; i < keys.length; i++) if (t <= keys[i][0]) { const a = keys[i - 1], b = keys[i]; return mixv(a[1], b[1], (b[2] || E.io2)((t - a[0]) / (b[0] - a[0]))); }
    return keys[keys.length - 1][1];
  }
  // couleurs
  const hex = c => { const n = parseInt(c.slice(1), 16); return [(n >> 16) & 255, (n >> 8) & 255, n & 255]; };
  const rgb = a => '#' + a.map(v => clamp(Math.round(v), 0, 255).toString(16).padStart(2, '0')).join('');
  const mixc = (c1, c2, k) => { const a = hex(c1), b = hex(c2); return rgb(a.map((v, i) => v + (b[i] - v) * k)); };
  const rgba = (c, al) => { const a = hex(c); return 'rgba(' + a[0] + ',' + a[1] + ',' + a[2] + ',' + al + ')'; };
  Object.assign(CN, { clamp, lerp, seg, TAU, E, hash, rnd, noise1, mixv, kf, mixc, rgba, hex, rgb });

  // ---------------------------------------------------------------- le trait
  // G.u : agrandissement des coordonnées d'un dessin (les marionnettes sont décrites en petit, dessinées en grand)
  // G.amp, G.step : tremblé et pas du trait, en pixels du dessin fini ; G.boil : variante lente du tremblé
  const G = CN.G = { ctx: null, boil: 0, seed: 7, n: 0, amp: 2.0, step: 17, u: 1, lwk: 1, t: 0 };
  function begin(seed) { G.seed = seed | 0; G.n = 0; }
  function wpath(pts, closed, amp, keep) {
    const c = G.ctx, u = G.u; if (!keep) c.beginPath();
    const sd = (Math.imul(G.seed, 7919) + Math.imul(G.n++, 104729)) | 0, A = amp === undefined ? G.amp : amp, B = G.boil;
    const n = pts.length, m = closed ? n : n - 1; let first = true;
    for (let i = 0; i < m; i++) {
      const a = pts[i], b = pts[(i + 1) % n];
      const ax = a[0] * u, ay = a[1] * u, bx = b[0] * u, by = b[1] * u;
      const steps = Math.max(1, Math.round(Math.hypot(bx - ax, by - ay) / G.step));
      const k1 = (closed && i === m - 1) ? steps - 1 : steps;
      for (let k = (i === 0 ? 0 : 1); k <= k1; k++) {
        const t = k / steps, id = i * 97 + k;
        const ox = A === 0 ? 0 : ((hash(sd, id, 11) - 0.5) * 1.5 + (hash(sd, id, 23 + B) - 0.5) * 0.55) * A;
        const oy = A === 0 ? 0 : ((hash(sd, id, 37) - 0.5) * 1.5 + (hash(sd, id, 51 + B) - 0.5) * 0.55) * A;
        const x = ax + (bx - ax) * t + ox, y = ay + (by - ay) * t + oy;
        if (first) { c.moveTo(x, y); first = false; } else c.lineTo(x, y);
      }
    }
    if (closed) c.closePath();
  }
  const LW = w => w * G.u * G.lwk;
  function shape(pts, fill, lw, closed, stroke) {
    const c = G.ctx; wpath(pts, closed !== false);
    if (fill) { c.fillStyle = fill; c.fill(); }
    if (lw) { c.lineWidth = LW(lw); c.strokeStyle = stroke || INK; c.lineJoin = 'round'; c.lineCap = 'round'; c.stroke(); }
  }
  function line(pts, lw, color, amp) { const c = G.ctx; wpath(pts, false, amp); c.lineWidth = LW(lw); c.strokeStyle = color || INK; c.lineCap = 'round'; c.lineJoin = 'round'; c.stroke(); }
  // membre : un trait de couleur cerné d'encre
  function limb(pts, w, color, edge) { const k = G.n; line(pts, w + (edge === undefined ? 3.2 : edge), INK, 0.8 / 1); G.n = k; line(pts, w, color, 0.8); }
  function ell(cx, cy, rx, ry, n, a0, a1) { const pts = []; a0 = a0 || 0; a1 = a1 === undefined ? TAU : a1; for (let i = 0; i < n; i++) { const a = a0 + (a1 - a0) * i / n; pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; }
  function blob(cx, cy, rx, ry, fill, lw, n) { const r = Math.min(rx, ry) * G.u, o = G.amp; G.amp = o * clamp(r / 34, 0.28, 1); shape(ell(cx, cy, rx, ry, n || (r > 60 ? 34 : 22)), fill, lw); G.amp = o; }
  // rond net (boule, soleil, iris en gros plan) : peu de tremblé
  function disc(cx, cy, r, fill, lw, amp) { const c = G.ctx; wpath(ell(cx, cy, r, r, 44), true, amp === undefined ? 0.8 : amp); if (fill) { c.fillStyle = fill; c.fill(); } if (lw) { c.lineWidth = LW(lw); c.strokeStyle = INK; c.lineJoin = 'round'; c.stroke(); } }
  function ring(cx, cy, R, r, fill, lw) { const c = G.ctx, o = G.amp; G.amp = o * clamp(R * G.u / 34, 0.28, 1); wpath(ell(cx, cy, R, R, 40), true); wpath(ell(cx, cy, r, r, 30).reverse(), true, undefined, true); if (fill) { c.fillStyle = fill; c.fill('evenodd'); } if (lw) { c.lineWidth = LW(lw); c.strokeStyle = INK; c.lineJoin = 'round'; c.stroke(); } G.amp = o; }
  function dot(x, y, r, col) { blob(x, y, r, r, col || INK, 0, 12); }
  function tri(a, b, c3, col, lw) { shape([a, b, c3], col, lw === undefined ? 3 : lw); }
  function hatch(x0, y0, x1, y1, n, len, ang, lw, col) { for (let i = 0; i < n; i++) { const t = n === 1 ? 0 : i / (n - 1), x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t, l = len * (0.6 + hash(G.seed, i, 77) * 0.6); line([[x, y], [x + Math.cos(ang) * l, y + Math.sin(ang) * l]], lw || 1.6, col || INK, 0.5); } }
  // œil en amande (celui des anges, de la couverture, du titre) : open de 0 (clos) à 1
  function almond(cx, cy, w, h, iris, o) {
    o = o || {}; const c = G.ctx, open = o.open === undefined ? 1 : o.open;
    c.save(); c.translate(cx * G.u, cy * G.u); c.rotate(o.rot || 0); const u = G.u; G.u = 1; w *= u; h *= u;
    const lw = Math.max(2.5, w * 0.11) * (o.lw || 1);
    if (open < 0.12) { line([[-w, 0], [-w * 0.5, h * 0.3], [w * 0.5, h * 0.3], [w, 0]], lw / G.lwk, INK, 1); if (o.lashes) [-0.6, -0.2, 0.2, 0.6].forEach(q => line([[w * q, h * 0.3], [w * q * 1.15, h * 0.62]], lw * 0.6 / G.lwk, INK, 0.5)); }
    else {
      const k = Math.min(1.2, open);
      const lid = [[-w, 0], [-w * 0.55, -h * 0.8 * k], [0, -h * k], [w * 0.55, -h * 0.8 * k], [w, 0], [w * 0.55, h * 0.8 * k], [0, h * k], [-w * 0.55, h * 0.8 * k]];
      shape(lid, o.white || CREAM, 0);
      c.save(); wpath(lid, true, 0); c.clip();
      const lx = (o.lx || 0) * w * 0.34, ly = (o.ly || 0) * h * 0.3, ir = h * 0.82 * (o.iris || 1);
      blob(lx, ly, ir, ir, iris, Math.max(1.5, w * 0.06) / G.lwk, 26);
      if (o.slit) blob(lx, ly, ir * 0.2 * (o.pupil || 1), ir * 0.78, INK, 0, 14); else blob(lx, ly, ir * 0.46 * (o.pupil || 1), ir * 0.46 * (o.pupil || 1), INK, 0, 16);
      if (o.glint !== 0) blob(lx - ir * 0.3, ly - ir * 0.34, ir * 0.13, ir * 0.13, CREAM, 0, 8);
      c.restore();
      G.n -= 0; wpath(lid, true); c.lineWidth = lw; c.strokeStyle = INK; c.lineJoin = 'round'; c.stroke();
    }
    G.u = u; c.restore();
  }
  // rayons de soleil en triangles (le soleil des cartes)
  function rays(cx, cy, r0, r1, r2, n, c1, c2, lw, rot) { const half = Math.PI / n * 0.62; for (let i = 0; i < n; i++) { const a = i / n * TAU + (rot || 0), l = i % 2 ? r2 : r1; shape([[cx + Math.cos(a - half) * r0, cy + Math.sin(a - half) * r0], [cx + Math.cos(a) * l, cy + Math.sin(a) * l], [cx + Math.cos(a + half) * r0, cy + Math.sin(a + half) * r0]], i % 2 ? c2 : c1, lw || 2.5); } }
  function sun(cx, cy, rad, col, rot, o) { o = o || {}; rays(cx, cy, rad * 0.96, rad * (o.r1 || 1.5), rad * (o.r2 || 1.9), o.n || 16, o.c1 || YELLOW, o.c2 || RED, o.lw || 2.5, rot); disc(cx, cy, rad, col || YELLOW, o.lw ? o.lw * 1.4 : 4, 1.2); }
  // transformations locales
  function at(x, y, rot, k, fn, ky) { const c = G.ctx; c.save(); c.translate(x * G.u, y * G.u); if (rot) c.rotate(rot); if (k !== undefined && k !== 1 || ky !== undefined) c.scale(k === undefined ? 1 : k, ky === undefined ? (k === undefined ? 1 : k) : ky); fn(); c.restore(); }
  function withU(u, fn) { const o = G.u; G.u = u; try { fn(); } finally { G.u = o; } }
  function withAmp(a, fn) { const o = G.amp; G.amp = a; try { fn(); } finally { G.amp = o; } }
  function withLw(k, fn) { const o = G.lwk; G.lwk = k; try { fn(); } finally { G.lwk = o; } }
  Object.assign(CN, { begin, wpath, shape, line, limb, ell, blob, disc, ring, dot, tri, hatch, almond, rays, sun, at, withU, withAmp, withLw, LW });

  // ---------------------------------------------------------------- images toutes faites (cartes du jeu) et calques
  const cache = {};
  function canvas(w, h) { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }
  // une carte du jeu (cards.js), dessinée une fois par variante de trait : name, pose de repos au temps « time »
  function card(name, time, scale) {
    const f = Math.floor((time || 0) * 3) % 3, key = name + '|' + f + '|' + (scale || 1) + '|' + Math.floor((time || 0) * 12);
    if (cache[key]) return cache[key];
    const s = scale || 1, cv = canvas(512 * s, 800 * s), x = cv.getContext('2d'); x.scale(s, s);
    window.drawCard(name, x, 'idle', time || 0, 0, f);
    const keys = Object.keys(cache); if (keys.length > 260) delete cache[keys[0]];
    return (cache[key] = cv);
  }
  // un calque fixe, dessiné une seule fois (décors)
  function still(key, w, h, fn) { if (cache['s|' + key]) return cache['s|' + key]; const cv = canvas(w, h), x = cv.getContext('2d'); const o = G.ctx; G.ctx = x; try { fn(x); } finally { G.ctx = o; } return (cache['s|' + key] = cv); }
  // dessine dans un calque à part puis le pose (pour les masques, les ombres, les silhouettes)
  let scratchPool = [];
  function layer(fn, w, h) { const cv = scratchPool.pop() || canvas(w || CN.W, h || CN.H); if (cv.width !== (w || CN.W) || cv.height !== (h || CN.H)) { cv.width = w || CN.W; cv.height = h || CN.H; } const x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); x.clearRect(0, 0, cv.width, cv.height); const o = G.ctx; G.ctx = x; try { fn(x); } finally { G.ctx = o; } return cv; }
  function release(cv) { if (scratchPool.length < 6) scratchPool.push(cv); }
  // silhouette : remplit d'une couleur tout ce qui est dessiné dans le calque
  function tint(cv, color) { const x = cv.getContext('2d'); x.save(); x.setTransform(1, 0, 0, 1, 0, 0); x.globalCompositeOperation = 'source-in'; x.fillStyle = color; x.fillRect(0, 0, cv.width, cv.height); x.restore(); return cv; }
  Object.assign(CN, { canvas, card, still, layer, release, tint, cache });

  // ---------------------------------------------------------------- papier, finition
  CN.paperImg = null;
  function paper(c, tone) {
    c.fillStyle = tone || CREAM; c.fillRect(0, 0, CN.W, CN.H);
    if (CN.paperImg) { c.save(); c.globalAlpha = 1; c.drawImage(CN.paperImg, 0, 0, CN.W, CN.H); c.restore(); if (tone) { c.save(); c.globalCompositeOperation = 'multiply'; c.fillStyle = tone; c.fillRect(0, 0, CN.W, CN.H); c.restore(); } }
  }
  // grain du papier par-dessus l'image finie (les aplats prennent la matière du papier) et léger vignettage
  let grainCv = null;
  function finish(c, o) {
    o = o || {};
    if (CN.paperImg && o.grain !== 0 && !CN.noGrain) {       // CN.noGrain : le film sort sans le grain (le jeu le repose par-dessus la vidéo)
      if (!grainCv) {
        grainCv = canvas(CN.W, CN.H); const x = grainCv.getContext('2d'); if (CN.grainBlur) x.filter = 'blur(' + CN.grainBlur + 'px)'; x.drawImage(CN.paperImg, 0, 0, CN.W, CN.H); x.filter = 'none';
        // on ne garde que la matière : le papier ramené vers le blanc
        x.globalCompositeOperation = 'screen'; x.fillStyle = '#a9a59a'; x.fillRect(0, 0, CN.W, CN.H);
      }
      c.save(); c.globalCompositeOperation = 'multiply'; c.globalAlpha = o.grain === undefined ? 0.85 : o.grain; c.drawImage(grainCv, 0, 0); c.restore();
    }
    if (o.vignette !== 0) { const g = c.createRadialGradient(CN.W / 2, CN.H / 2, CN.H * 0.45, CN.W / 2, CN.H / 2, CN.H * 1.05); g.addColorStop(0, 'rgba(21,19,26,0)'); g.addColorStop(1, 'rgba(21,19,26,' + (o.vignette === undefined ? 0.16 : o.vignette) + ')'); c.fillStyle = g; c.fillRect(0, 0, CN.W, CN.H); }
  }
  // bandes de cinéma : deux bords d'encre au trait du jeu ; k de 0 (absentes) à 1
  function bars(c, k, h) {
    if (k <= 0) return; h = (h || 86) * k; const o = G.ctx; G.ctx = c; const u = G.u; G.u = 1; begin(4242);
    const top = [[-20, -20], [CN.W + 20, -20], [CN.W + 20, h]], bot = [[CN.W + 20, CN.H + 20], [-20, CN.H + 20], [-20, CN.H - h]];
    for (let i = 8; i >= 0; i--) top.push([CN.W * i / 8, h + (hash(i, 5, 1) - 0.5) * 7]);
    for (let i = 0; i <= 8; i++) bot.push([CN.W * i / 8, CN.H - h + (hash(i, 9, 1) - 0.5) * 7]);
    withAmp(1.2, () => { shape(top, '#1d1a23', 0); shape(bot, '#1d1a23', 0); });
    G.u = u; G.ctx = o;
  }
  // éclair plein écran (impact) : couleur et force
  function flash(c, color, a) { if (a <= 0) return; c.save(); c.globalAlpha = clamp(a, 0, 1); c.fillStyle = color; c.fillRect(0, 0, CN.W, CN.H); c.restore(); }
  Object.assign(CN, { paper, finish, bars, flash });

  // ---------------------------------------------------------------- caméra
  // cam : { x, y, z, r } : le point du monde au centre de l'écran, le grossissement, la rotation ; shake : [dx, dy]
  function camera(c, cam, depth, fn) {
    const d = depth === undefined ? 1 : depth; c.save();
    c.translate(CN.W / 2 + (cam.sx || 0), CN.H / 2 + (cam.sy || 0)); if (cam.r) c.rotate(cam.r); const z = 1 + ((cam.z || 1) - 1) * (d === 0 ? 0 : 1); c.scale(z, z); c.translate(-(cam.x || 0) * d - (1 - d) * CN.W / 2, -(cam.y || 0) * d - (1 - d) * CN.H / 2);
    fn(); c.restore();
  }
  // secousse qui s'éteint : t depuis le choc
  function shake(t, amp, dur) { if (t < 0 || t > (dur || 0.5)) return [0, 0]; const k = 1 - t / (dur || 0.5), f = Math.floor(t * 30); return [(hash(f, 1, 9) - 0.5) * 2 * amp * k * k, (hash(f, 2, 9) - 0.5) * 2 * amp * k * k]; }
  Object.assign(CN, { camera, shake });

  // ---------------------------------------------------------------- petits objets et effets
  // plume
  function feather(x, y, rot, len, col) { at(x, y, rot, 1, () => { const l = len; shape([[-l * 0.5, 0], [-l * 0.2, -l * 0.17], [l * 0.3, -l * 0.15], [l * 0.52, 0], [l * 0.3, l * 0.13], [-l * 0.2, l * 0.15]], col || CREAM, Math.max(1.4, l * 0.045)); line([[-l * 0.62, 0], [l * 0.42, 0]], Math.max(1, l * 0.03), INK, 0.5); }); }
  // nuage de poussière : t de 0 à 1
  function puff(x, y, r, t, col, seed) { const c = G.ctx; if (t <= 0 || t >= 1) return; c.save(); c.globalAlpha = (1 - t) * (1 - t) * 0.95; const g = 0.35 + 0.65 * E.out3(t); const sd = seed || 1; for (let i = 0; i < 5; i++) { const a = hash(sd, i, 3) * TAU, d = r * 0.55 * g * hash(sd, i, 5); blob(x + Math.cos(a) * d, y + Math.sin(a) * d * 0.6 - r * 0.25 * t, r * g * (0.45 + 0.3 * hash(sd, i, 7)), r * g * (0.38 + 0.25 * hash(sd, i, 8)), col || CREAM, 2.2, 12); } c.restore(); }
  // étoile d'impact
  function bang(x, y, r, col, n, rot, lw) { const pts = []; n = n || 9; for (let i = 0; i < n * 2; i++) { const a = i / (n * 2) * TAU + (rot || 0), d = i % 2 ? r * 0.42 : r * (0.82 + 0.3 * hash(i, n, 3)); pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } shape(pts, col || YELLOW, lw === undefined ? 3 : lw); }
  // étincelle à quatre branches
  function spark(x, y, r, col, rot) { at(x, y, rot || 0, 1, () => shape([[0, -r], [r * 0.22, -r * 0.22], [r, 0], [r * 0.22, r * 0.22], [0, r], [-r * 0.22, r * 0.22], [-r, 0], [-r * 0.22, -r * 0.22]], col || YELLOW, Math.max(1.2, r * 0.09))); }
  // cœur
  function heart(x, y, k, col, lw) { at(x, y, 0, k, () => shape([[0, 13], [-14, -1], [-13, -11], [-6, -14], [0, -7], [6, -14], [13, -11], [14, -1]], col || RED, lw === undefined ? 3 : lw)); }
  // couronne du Chef
  function crown(x, y, k, rot) { at(x, y, rot || 0, k, () => { shape([[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], YELLOW, 4); dot(0, -8, 3.2, RED); dot(-13, -5, 2.2, BLUE); dot(13, -5, 2.2, BLUE); }); }
  // traits de vitesse
  function speedLines(x, y, len, n, ang, lw, col, spread) { for (let i = 0; i < n; i++) at(x, y + (i - (n - 1) / 2) * (spread || 12), ang || 0, 1, () => line([[0, 0], [-len * (0.55 + 0.45 * hash(i, n, 2)), 0]], lw || 3, col || INK, 0.6)); }
  Object.assign(CN, { feather, puff, bang, spark, heart, crown, speedLines });

  // ---------------------------------------------------------------- vue « livre animé » (projection cavalière)
  // Le monde : x vers la droite, y vers le haut, z vers le fond. À l'écran : X = x + kx·z, Y = −y − ky·z.
  // Une découpe debout (plan x–y) n'est jamais déformée : on la dessine comme de face, posée à sa profondeur.
  const V = CN.V = { kx: 0, ky: 0 };
  const P3 = (x, y, z) => [x + V.kx * z, -y - V.ky * z];
  // dessine dans un plan : o = origine (x, y, z), a = vecteur du « droite » local, b = vecteur du « bas » local (monde)
  function plane(o, a, b, fn) { const c = G.ctx, O = P3(o[0], o[1], o[2]), A = [a[0] + V.kx * a[2], -a[1] - V.ky * a[2]], B = [b[0] + V.kx * b[2], -b[1] - V.ky * b[2]]; c.save(); c.transform(A[0], A[1], B[0], B[1], O[0], O[1]); fn(); c.restore(); }
  // découpe debout, face à nous, posée en (x, 0, z), éventuellement couchée d'un angle « fold » autour de sa charnière (0 debout, 1 à plat vers −x ou +x)
  function upright(x, y, z, fn, fold, dir) {
    const c = G.ctx, O = P3(x, y, z); c.save(); c.translate(O[0], O[1]);
    if (fold) { const a = fold * Math.PI / 2 * (dir || -1); c.transform(1, 0, Math.sin(a) * 1, Math.cos(a), 0, 0); c.transform(1, 0, 0, 1, 0, 0); }
    fn(); c.restore();
  }
  // au sol (plan x–z) : le dessin local (u vers la droite, v vers le fond) est posé à plat
  function floor(x, y, z, fn) { plane([x, y, z], [1, 0, 0], [0, 0, -1], fn); }
  Object.assign(CN, { P3, plane, upright, floor });
})();
