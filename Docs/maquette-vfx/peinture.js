// La peinture des lieux (demande de Loïc, 11 décembre : « refais tous les graphismes des événements, beaucoup plus immersif et surtout plus joli »).
// Le trait reste celui des cartes (inkKit de cards.js). Ce fichier ajoute ce qui manquait aux lieux :
//   - une vraie lumière : une nuit colorée posée en « multiply » sur tout le lieu, trouée par les sources (fenêtre, feu, lune, néon), puis leur lueur ;
//   - de la profondeur : des plans qui s'éloignent dans la brume, des ombres portées floues, un premier plan sombre ;
//   - la matière : le papier de l'intro (outils/papier.png) passé sur le décor et sur chaque pièce, des aplats qui ne sont plus tout à fait plats ;
//   - des éléments de décor soignés et partagés (murs, dallages en perspective, arches, colonnes, rideaux, ciels, astres, arbres, bougies…).
// Tout est dessiné une fois dans le décor (une image) ; ce qui bouge (poussière, flammes, lueurs) passe par les calques de scenekit.js.
(function () {
  const K = window.inkKit, INK = K.INK;
  const W = 1920, H = 1080, TAU = Math.PI * 2;
  const mk = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; if (draw) draw(c.getContext('2d')); return c; };
  const rgba = (c, a) => 'rgba(' + c + ',' + a + ')';
  // '#rrggbb' -> 'r,g,b'
  const tri = h => { const n = parseInt(h.slice(1), 16); return ((n >> 16) & 255) + ',' + ((n >> 8) & 255) + ',' + (n & 255); };
  const mix = (a, b, t) => { const pa = tri(a).split(',').map(Number), pb = tri(b).split(',').map(Number); return '#' + pa.map((v, i) => Math.round(v + (pb[i] - v) * t).toString(16).padStart(2, '0')).join(''); };
  const lerp = (a, b, t) => a + (b - a) * t;

  // ---------- la matière
  let PAPIER = null, grainCv = null, pigCv = {};
  function setPapier(img) { PAPIER = img; grainCv = null; }
  // le grain du papier seul (ramené vers le blanc), comme la fin des films (moteur.js, finish)
  function grainTex() {
    if (grainCv || !PAPIER) return grainCv;
    grainCv = mk(W, H, x => { x.drawImage(PAPIER, 0, 0, W, H); x.globalCompositeOperation = 'screen'; x.fillStyle = '#a9a59a'; x.fillRect(0, 0, W, H); });
    return grainCv;
  }
  // un bruit doux à grandes taches (le pigment qui n'a pas pris partout pareil)
  function pigmentTex(seed) {
    if (pigCv[seed]) return pigCv[seed];
    const r = K.rnd(seed), small = mk(96, 54, x => {
      const d = x.createImageData(96, 54);
      for (let i = 0; i < 96 * 54; i++) { const v = 200 + Math.floor(r() * 55); d.data[i * 4] = v; d.data[i * 4 + 1] = v; d.data[i * 4 + 2] = v; d.data[i * 4 + 3] = 255; }
      x.putImageData(d, 0, 0);
    });
    const mid = mk(24, 14, x => { x.imageSmoothingEnabled = true; x.drawImage(small, 0, 0, 24, 14); });
    pigCv[seed] = mk(W, H, x => { x.imageSmoothingEnabled = true; x.imageSmoothingQuality = 'high'; x.filter = 'blur(14px)'; x.drawImage(small, -40, -40, W + 80, H + 80); x.globalAlpha = 0.6; x.globalCompositeOperation = 'multiply'; x.filter = 'blur(40px)'; x.drawImage(mid, -80, -80, W + 160, H + 160); });
    return pigCv[seed];
  }
  // passe la matière sur ce qui est déjà peint (atop : une pièce garde son fond transparent) ; ox, oy : le coin de la pièce dans l'écran
  function matiere(x, o) {
    o = o || {}; const g = grainTex();
    x.save(); x.setTransform(1, 0, 0, 1, 0, 0);
    x.globalCompositeOperation = o.atop ? 'source-atop' : 'multiply';
    if (o.atop) {   // multiply limité à ce qui est peint : on passe par un calque
      const c = x.canvas, tmp = mk(c.width, c.height, t => { t.drawImage(c, 0, 0); t.globalCompositeOperation = 'multiply'; t.globalAlpha = o.pigment === undefined ? 0.5 : o.pigment; t.drawImage(pigmentTex(o.seed || 11), -(o.ox || 0), -(o.oy || 0));
        if (g) { t.globalAlpha = o.grain === undefined ? 0.8 : o.grain; t.drawImage(g, -(o.ox || 0), -(o.oy || 0)); }
        t.globalAlpha = 1; t.globalCompositeOperation = 'destination-in'; t.drawImage(c, 0, 0); });
      x.globalCompositeOperation = 'copy'; x.drawImage(tmp, 0, 0);
    } else {
      x.globalAlpha = o.pigment === undefined ? 0.5 : o.pigment; x.drawImage(pigmentTex(o.seed || 11), 0, 0);
      if (g) { x.globalAlpha = o.grain === undefined ? 0.8 : o.grain; x.drawImage(g, 0, 0); }
    }
    x.restore();
  }

  // ---------- la lumière
  // o.ombre : la couleur de la nuit du lieu ; o.force : 0 (plein jour) à 1 ; o.feux : [{ x, y, r, k (0 à 1, ce que la source enlève de nuit), sy (ovale), c ('r,g,b' de sa lueur), a }]
  // o.formes : [fn(c)] des formes blanches peintes dans la carte de nuit (un rayon de fenêtre, une porte ouverte) ; o.flou : leur flou
  function lumiere(x, o) {
    const d = mk(W, H, c => {
      c.fillStyle = '#fff'; c.fillRect(0, 0, W, H);
      c.globalAlpha = o.force === undefined ? 0.6 : o.force; c.fillStyle = o.ombre || '#1b1830'; c.fillRect(0, 0, W, H); c.globalAlpha = 1;
      if (o.haut) { const g = c.createLinearGradient(0, 0, 0, H); g.addColorStop(0, rgba(tri(o.ombre || '#1b1830'), o.haut)); g.addColorStop(0.6, rgba(tri(o.ombre || '#1b1830'), 0)); c.fillStyle = g; c.fillRect(0, 0, W, H); }
      if (o.bas) { const g = c.createLinearGradient(0, H, 0, 0); g.addColorStop(0, rgba(tri(o.ombre || '#1b1830'), o.bas)); g.addColorStop(0.45, rgba(tri(o.ombre || '#1b1830'), 0)); c.fillStyle = g; c.fillRect(0, 0, W, H); }
      (o.feux || []).forEach(f => { c.save(); c.translate(f.x, f.y); c.scale(f.sx || 1, f.sy || 1);
        const g = c.createRadialGradient(0, 0, f.r0 || 0, 0, 0, f.r), k = f.k === undefined ? 1 : f.k; g.addColorStop(0, rgba('255,255,255', k)); g.addColorStop(0.5, rgba('255,255,255', k * 0.45)); g.addColorStop(1, 'rgba(255,255,255,0)');
        c.fillStyle = g; c.fillRect(-f.r, -f.r, f.r * 2, f.r * 2); c.restore(); });
      if (o.formes) { c.save(); c.filter = 'blur(' + (o.flou === undefined ? 10 : o.flou) + 'px)'; o.formes.forEach(fn => fn(c)); c.restore(); }
    });
    x.save(); x.globalCompositeOperation = 'multiply'; x.drawImage(d, 0, 0);
    x.globalCompositeOperation = 'screen';
    (o.feux || []).forEach(f => { if (!f.c) return; x.save(); x.translate(f.x, f.y); x.scale(f.sx || 1, f.sy || 1);
      const rr = f.rc || f.r * 0.8, g = x.createRadialGradient(0, 0, 0, 0, 0, rr), a = f.a === undefined ? 0.35 : f.a; g.addColorStop(0, rgba(f.c, a)); g.addColorStop(0.4, rgba(f.c, a * 0.4)); g.addColorStop(1, rgba(f.c, 0));
      x.fillStyle = g; x.fillRect(-rr, -rr, rr * 2, rr * 2); x.restore(); });
    x.restore();
  }
  // un rayon de lumière (polygone) : à peindre en blanc dans lumiere({ formes }) ET en lueur par-dessus avec rayon()
  const poly = (c, pts, fill) => { c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.fillStyle = fill; c.fill(); };
  function rayon(x, pts, col, a, flou, grad) {
    x.save(); x.globalCompositeOperation = 'screen'; x.filter = 'blur(' + (flou === undefined ? 14 : flou) + 'px)';
    let fill = rgba(col || '255,236,180', a === undefined ? 0.2 : a);
    if (grad) { const g = x.createLinearGradient(grad[0], grad[1], grad[2], grad[3]); g.addColorStop(0, rgba(col || '255,236,180', a)); g.addColorStop(1, rgba(col || '255,236,180', 0)); fill = g; }
    poly(x, pts, fill); x.restore();
  }
  function lueur(x, cx, cy, r, col, a, sy) {
    x.save(); x.globalCompositeOperation = 'screen'; x.translate(cx, cy); x.scale(1, sy || 1);
    const g = x.createRadialGradient(0, 0, 0, 0, 0, r); g.addColorStop(0, rgba(col, a)); g.addColorStop(0.35, rgba(col, a * 0.45)); g.addColorStop(1, rgba(col, 0));
    x.fillStyle = g; x.fillRect(-r, -r, r * 2, r * 2); x.restore();
  }
  // une lueur pour une pièce (pas de « screen » sur un fond transparent : couleur + alpha)
  function halo(x, cx, cy, r, col, a, sy) {
    x.save(); x.translate(cx, cy); x.scale(1, sy || 1);
    const g = x.createRadialGradient(0, 0, 0, 0, 0, r); g.addColorStop(0, rgba(col, a)); g.addColorStop(0.3, rgba(col, a * 0.5)); g.addColorStop(0.65, rgba(col, a * 0.14)); g.addColorStop(1, rgba(col, 0));
    x.fillStyle = g; x.fillRect(-r, -r, r * 2, r * 2); x.restore();
  }
  // une ombre au sol, floue (sous un objet)
  function ombre(x, cx, cy, rx, ry, a, col) {
    if (col && col[0] === '#') col = tri(col);
    x.save(); x.translate(cx, cy); x.scale(1, ry / rx);
    const g = x.createRadialGradient(0, 0, rx * 0.15, 0, 0, rx); g.addColorStop(0, rgba(col || '16,12,28', a === undefined ? 0.45 : a)); g.addColorStop(1, rgba(col || '16,12,28', 0));
    x.fillStyle = g; x.fillRect(-rx, -rx, rx * 2, rx * 2); x.restore();
  }
  // l'ombre portée de ce que dessine fn : sa silhouette, décalée, floue
  function portee(x, fn, dx, dy, flou, a, col) {
    const s = mk(W, H, c => { fn(c); c.globalCompositeOperation = 'source-in'; c.fillStyle = col || '#120e1e'; c.fillRect(0, 0, W, H); });
    x.save(); x.globalAlpha = a === undefined ? 0.35 : a; x.filter = 'blur(' + (flou === undefined ? 8 : flou) + 'px)'; x.drawImage(s, dx, dy); x.restore();
  }
  // une couche d'air entre deux plans : un voile de couleur, plus épais en bas ou en haut
  function brume(x, y0, y1, col, a0, a1, x0, x1) {
    const g = x.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, rgba(col, a0)); g.addColorStop(1, rgba(col, a1));
    x.save(); x.fillStyle = g; x.fillRect(x0 === undefined ? 0 : x0, Math.min(y0, y1), (x1 === undefined ? W : x1) - (x0 === undefined ? 0 : x0), Math.abs(y1 - y0)); x.restore();
  }
  function voile(x, col, a, mode) { x.save(); x.globalCompositeOperation = mode || 'source-over'; x.globalAlpha = a; x.fillStyle = col; x.fillRect(0, 0, W, H); x.restore(); }
  function vignette(x, a, cx, cy, r0, r1, col) {
    x.save(); const g = x.createRadialGradient(cx, cy, r0, cx, cy, r1); g.addColorStop(0, rgba(col || '14,10,24', 0)); g.addColorStop(1, rgba(col || '14,10,24', a));
    x.fillStyle = g; x.fillRect(0, 0, W, H); x.restore();
  }
  // un dégradé vertical à plusieurs arrêts : [[0, '#..'], [0.5, '#..'], [1, '#..']]
  function ciel(x, y0, y1, stops, x0, x1) { const g = x.createLinearGradient(0, y0, 0, y1); stops.forEach(s => g.addColorStop(s[0], s[1])); x.fillStyle = g; x.fillRect(x0 || 0, y0, (x1 || W) - (x0 || 0), y1 - y0); }
  // un aplat à dégradé dans une forme tremblée (l'encre par-dessus)
  function forme(x, r, pts, c0, c1, lw, g) {
    K.wobblyPath(x, pts, r, 2.2, true);
    if (c1) { let y0 = 1e9, y1 = -1e9; pts.forEach(p => { y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }); const gr = g ? x.createLinearGradient(g[0], g[1], g[2], g[3]) : x.createLinearGradient(0, y0, 0, y1); gr.addColorStop(0, c0); gr.addColorStop(1, c1); x.fillStyle = gr; } else x.fillStyle = c0;
    x.fill(); if (lw) { x.lineWidth = lw; x.strokeStyle = INK; x.lineJoin = 'round'; x.lineCap = 'round'; x.stroke(); }
  }
  // dessiner dans une forme (clip), puis retracer son contour
  function dans(x, r, pts, lw, fn) { x.save(); K.wobblyPath(x, pts, r, 2.2, true); x.clip(); fn(); x.restore(); if (lw) K.shape(x, r, pts, null, lw); }

  // ---------- les ciels et les astres
  function etoiles(x, r, n, x0, y0, x1, y1, col) {
    for (let i = 0; i < n; i++) { const sx = x0 + r() * (x1 - x0), sy = y0 + r() * (y1 - y0), s = r(); x.save(); x.globalAlpha = 0.35 + r() * 0.65; x.fillStyle = col || '#f6eed6';
      if (s > 0.92) { x.translate(sx, sy); x.rotate(r()); x.beginPath(); for (let k = 0; k < 8; k++) { const a = k * TAU / 8, q = k % 2 ? 1.6 : 6.5; x.lineTo(Math.cos(a) * q, Math.sin(a) * q); } x.closePath(); x.fill(); }
      else { x.beginPath(); x.arc(sx, sy, 0.8 + s * 1.6, 0, TAU); x.fill(); } x.restore(); }
  }
  function lune(x, r, cx, cy, rad, o) {
    o = o || {}; lueur(x, cx, cy, rad * 5, o.halo || '190,200,255', 0.3); lueur(x, cx, cy, rad * 2, o.halo || '220,225,255', 0.4);
    K.blob(x, r, cx, cy, rad, rad, o.fill || '#f4ecd2', 4);
    if (o.croissant !== 0) { x.save(); K.wobblyPath(x, K.ellipsePts(cx, cy, rad - 2, rad - 2, 28), r, 1, true); x.clip(); x.fillStyle = o.nuit || '#27305a'; x.beginPath(); x.arc(cx + rad * 0.42, cy - rad * 0.18, rad * 0.92, 0, TAU); x.fill(); x.restore(); }
    else { x.save(); x.globalAlpha = 0.18; [[-0.3, -0.2, 0.22], [0.25, 0.3, 0.16], [0.1, -0.4, 0.1]].forEach(q => K.blob(x, r, cx + q[0] * rad, cy + q[1] * rad, q[2] * rad, q[2] * rad, '#8a84a0', 0)); x.restore(); }
  }
  function soleil(x, r, cx, cy, rad, o) {
    o = o || {}; lueur(x, cx, cy, rad * 6, o.halo || '255,214,130', 0.35);
    K.rays(x, r, cx, cy, rad * 1.1, rad * 1.5, rad * 1.9, o.n || 16, o.c1 || K.YELLOW, o.c2 || K.RED, 3);
    K.blob(x, r, cx, cy, rad, rad, o.fill || K.YELLOW, 5);
  }
  // un nuage en bourrelets, plat dessous (ceux du Paradis)
  function nuage(x, r, cx, cy, w, h, fill, lw, o) {
    o = o || {}; const n = o.n || 5, pts = [];
    pts.push([cx - w / 2, cy]);
    for (let i = 0; i < n; i++) { const t0 = i / n, t1 = (i + 1) / n, xm = cx - w / 2 + w * (t0 + t1) / 2, hh = h * (0.55 + 0.45 * Math.sin((t0 + t1) / 2 * Math.PI)) * (0.8 + r() * 0.4);
      for (let k = 1; k < 8; k++) { const a = Math.PI - k / 8 * Math.PI; pts.push([xm + Math.cos(a) * w / n * 0.56, cy - Math.sin(a) * hh]); } }
    pts.push([cx + w / 2, cy]);
    K.shape(x, r, pts, fill, lw === undefined ? 4 : lw);
  }
  // un cumulus : des boules qui se chevauchent, un seul contour, plat dessous, le ventre ombré
  function cumulus(x0, r, cx, cy, w, h, fill, lw, o) {
    o = o || {}; lw = lw === undefined ? 4 : lw; const n = o.n || Math.max(3, Math.round(w / h * 1.5)), bs = [];
    for (let i = 0; i < n; i++) { const t = (i + 0.5) / n, rad = h * (0.3 + 0.36 * Math.sin(t * Math.PI)) * (0.8 + r() * 0.45); bs.push([cx - w / 2 + rad * 0.9 + (w - rad * 1.8) * t, cy - rad * (0.55 + r() * 0.3), rad]); }
    bs.push([cx - w * 0.12, cy - h * 0.62, h * 0.4], [cx + w * 0.14, cy - h * 0.5, h * 0.36]);
    const c = mk(W, H), x = c.getContext('2d');
    bs.forEach(b => K.blob(x, r, b[0], b[1], b[2], b[2], fill, lw * 2));
    bs.forEach(b => K.blob(x, r, b[0], b[1], b[2] - lw * 0.4, b[2] - lw * 0.4, fill, 0));
    x.fillStyle = fill; x.fillRect(cx - w / 2 + h * 0.3, cy - h * 0.3, w - h * 0.6, h * 0.3);
    if (o.ventre) { const g = x.createLinearGradient(0, cy - h * 0.7, 0, cy); g.addColorStop(0, rgba(o.ventre, 0)); g.addColorStop(1, rgba(o.ventre, o.ventreA === undefined ? 0.5 : o.ventreA)); x.globalCompositeOperation = 'source-atop'; x.fillStyle = g; x.fillRect(0, cy - h, W, h); x.globalCompositeOperation = 'source-over'; }
    x.clearRect(0, cy, W, H - cy);
    if (lw) K.line(x, r, [[cx - w / 2 + h * 0.2, cy - lw / 2], [cx + w / 2 - h * 0.2, cy - lw / 2]], lw, INK, 1);
    x0.drawImage(c, 0, 0);
  }
  // une ligne de collines : hs = hauteurs relatives (0 à 1) à intervalles réguliers
  function collines(x, r, y, amp, hs, c0, c1, lw, y1) {
    const pts = [[-20, y - amp * hs[0]]]; const n = hs.length - 1;
    for (let i = 0; i <= n * 6; i++) { const t = i / (n * 6), k = Math.min(n - 1, Math.floor(t * n)), u = t * n - k, s = u * u * (3 - 2 * u); pts.push([t * (W + 40) - 20, y - amp * lerp(hs[k], hs[k + 1], s)]); }
    pts.push([W + 20, (y1 || H) + 20], [-20, (y1 || H) + 20]);
    forme(x, r, pts, c0, c1, lw === undefined ? 5 : lw);
  }
  // des brins d'herbe à l'encre
  function herbe(x, r, x0, y0, x1, y1, n, col, len) {
    x.save(); x.strokeStyle = col || INK; x.lineCap = 'round';
    for (let i = 0; i < n; i++) { const gx = x0 + r() * (x1 - x0), gy = y0 + r() * (y1 - y0), s = (len || 12) * (0.6 + r() * 0.8) * (0.5 + 0.8 * (gy - y0) / Math.max(1, y1 - y0)); x.lineWidth = 1.4 + s / 14;
      for (let k = -1; k <= 1; k++) { x.beginPath(); x.moveTo(gx + k * s * 0.22, gy); x.quadraticCurveTo(gx + k * s * 0.3, gy - s * 0.6, gx + k * s * 0.55 + (r() - 0.5) * 4, gy - s * (k ? 0.8 : 1.1)); x.stroke(); } }
    x.restore();
  }
  // un arbre naïf : tronc et boule(s) de feuilles, ou sapin (o.sapin), ou arbre mort (o.mort)
  function arbre(x, r, cx, by, h, o) {
    o = o || {}; const tw = h * 0.07, col = o.fill || '#3f6b4a', bois = o.bois || '#5b3f2a', lw = o.lw === undefined ? 4 : o.lw;
    if (o.sapin) { K.shape(x, r, [[cx - tw, by], [cx + tw, by], [cx + tw * 0.8, by - h * 0.2], [cx - tw * 0.8, by - h * 0.2]], bois, lw);
      for (let k = 0; k < 3; k++) { const y0 = by - h * (0.15 + k * 0.25), ww = h * (0.34 - k * 0.07); K.shape(x, r, [[cx - ww, y0], [cx + ww, y0], [cx, y0 - h * 0.4]], k % 2 && o.fill2 ? o.fill2 : col, lw); } return; }
    K.shape(x, r, [[cx - tw * 1.3, by], [cx + tw * 1.3, by], [cx + tw * 0.7, by - h * 0.55], [cx - tw * 0.7, by - h * 0.55]], bois, lw);
    if (o.mort) { [[-1, 0.5, 0.75], [1, 0.42, 0.8], [-0.6, 0.62, 0.98], [0.5, 0.6, 1]].forEach(b => K.line(x, r, [[cx, by - h * b[1]], [cx + b[0] * h * 0.2, by - h * (b[1] + 0.14)], [cx + b[0] * h * 0.34, by - h * b[2]]], Math.max(3, tw * 0.7), INK, 2)); return; }
    K.blob(x, r, cx, by - h * 0.72, h * 0.3, h * 0.3, col, lw);
    if (o.fill2) { x.save(); K.wobblyPath(x, K.ellipsePts(cx, by - h * 0.72, h * 0.3 - 2, h * 0.3 - 2, 24), r, 1, true); x.clip(); K.blob(x, r, cx + h * 0.12, by - h * 0.64, h * 0.3, h * 0.3, o.fill2, 0); x.restore(); K.blob(x, r, cx, by - h * 0.72, h * 0.3, h * 0.3, null, lw); }
  }

  // ---------- la pierre, le bois, le tissu
  // un mur : un aplat à dégradé, et seulement quelques pierres marquées (un mur entièrement quadrillé fait carrelage de salle de bain)
  function mur(x, r, x0, y0, x1, y1, o) {
    o = o || {}; const c0 = o.c0 || '#8f8676', c1 = o.c1 || '#5e5a5c';
    x.save(); x.beginPath(); x.rect(x0, y0, x1 - x0, y1 - y0); x.clip();
    ciel(x, y0, y1, [[0, c0], [1, c1]], x0, x1);
    const bh = o.bh || 78, bw = o.bw || 170, n = Math.ceil((y1 - y0) / bh);
    for (let row = 0; row < n; row++) for (let i = -1; i < (x1 - x0) / bw + 1; i++) {
      const bx = x0 + i * bw + (row % 2) * bw / 2 + (r() - 0.5) * 10, by = y0 + row * bh, p = r();
      if (p < (o.dens === undefined ? 0.3 : o.dens)) { x.save(); x.globalAlpha = 0.1 + r() * 0.16; x.fillStyle = r() < 0.5 ? (o.clair || '#fff2d0') : (o.sombre || '#1a1626'); x.fillRect(bx + 4, by + 4, bw - 8, bh - 8); x.restore(); }
      if (p < (o.traits === undefined ? 0.55 : o.traits)) { x.save(); x.globalAlpha = 0.5; const q = Math.floor(r() * 4);
        if (q !== 0) K.line(x, r, [[bx, by + bh], [bx + bw, by + bh]], 2, INK, 2); if (q !== 1) K.line(x, r, [[bx, by], [bx, by + bh]], 2, INK, 2); if (q === 3) K.line(x, r, [[bx, by], [bx + bw * 0.6, by]], 2, INK, 2); x.restore(); }
    }
    for (let i = 0; i < (o.fissures || 3); i++) { let cx = x0 + r() * (x1 - x0), cy = y0 + r() * (y1 - y0) * 0.7; const pts = [[cx, cy]]; for (let k = 0; k < 5; k++) { cx += (r() - 0.5) * 34; cy += 14 + r() * 22; pts.push([cx, cy]); } x.save(); x.globalAlpha = 0.45; K.line(x, r, pts, 1.8, INK, 1); x.restore(); }
    x.restore();
  }
  // un sol en perspective : dalles en damier qui fuient vers (vx, vy) ; y0 = l'horizon du sol, y1 = le bas
  function dallage(x, r, y0, y1, vx, o) {
    o = o || {}; const c0 = o.c0 || '#d9ccab', c1 = o.c1 || '#3b3440', vy = o.vy === undefined ? y0 - 260 : o.vy, n = o.n || 14, rows = o.rows || 6, x0 = o.x0 === undefined ? 0 : o.x0, x1 = o.x1 === undefined ? W : o.x1;
    x.save(); x.beginPath(); x.rect(x0, y0, x1 - x0, y1 - y0); x.clip();
    x.fillStyle = c0; x.fillRect(x0, y0, x1 - x0, y1 - y0);
    // les rangées se resserrent vers l'horizon
    const ys = []; for (let k = 0; k <= rows; k++) { const t = k / rows; ys.push(y0 + (y1 - y0) * Math.pow(t, 1.7)); }
    const span = (o.large || 2600), xa = y => { const t = (y - vy) / (y1 - vy); return i => vx + (i / n - 0.5) * span * t; };
    for (let k = 0; k < rows; k++) for (let i = 0; i < n; i++) { if ((i + k) % 2 === 0 && !o.uni) { const a = xa(ys[k]), b = xa(ys[k + 1]); x.beginPath(); x.moveTo(a(i), ys[k]); x.lineTo(a(i + 1), ys[k]); x.lineTo(b(i + 1), ys[k + 1]); x.lineTo(b(i), ys[k + 1]); x.closePath(); x.fillStyle = c1; x.fill(); } }
    x.globalAlpha = o.joints === undefined ? 0.55 : o.joints;
    for (let k = 1; k < rows; k++) K.line(x, r, [[x0, ys[k]], [x1, ys[k]]], 1.6 + k * 0.25, INK, 1.5);
    for (let i = 0; i <= n; i++) { const a = xa(y0), b = xa(y1); K.line(x, r, [[a(i), y0], [b(i), y1]], 2, INK, 1.5); }
    x.globalAlpha = 1; brume(x, y0, y0 + (y1 - y0) * 0.6, o.air || '30,24,48', o.airA === undefined ? 0.45 : o.airA, 0);
    x.restore(); if (o.bord !== 0) K.line(x, r, [[x0, y0], [x1, y0]], 5, INK, 2);
  }
  // un plancher : lattes qui fuient vers vx
  function plancher(x, r, y0, y1, vx, o) {
    o = o || {}; const n = o.n || 16, vy = o.vy === undefined ? y0 - 300 : o.vy;
    x.save(); x.beginPath(); x.rect(0, y0, W, y1 - y0); x.clip();
    ciel(x, y0, y1, [[0, o.c0 || '#6b4a30'], [1, o.c1 || '#8a6238']]);
    const xa = (y, i) => vx + (i / n - 0.5) * (o.large || 2800) * (y - vy) / (y1 - vy);
    for (let i = 0; i <= n; i++) { if (i < n && i % 2) { x.save(); x.globalAlpha = 0.1; x.beginPath(); x.moveTo(xa(y0, i), y0); x.lineTo(xa(y0, i + 1), y0); x.lineTo(xa(y1, i + 1), y1); x.lineTo(xa(y1, i), y1); x.closePath(); x.fillStyle = '#1a1020'; x.fill(); x.restore(); }
      x.globalAlpha = 0.6; K.line(x, r, [[xa(y0, i), y0], [xa(y1, i), y1]], 2.4, INK, 1.5);
      for (let k = 0; k < 2; k++) { const t = 0.15 + r() * 0.8, yy = y0 + (y1 - y0) * t; x.globalAlpha = 0.5; K.line(x, r, [[xa(yy, i), yy], [xa(yy, i + 1), yy]], 1.8, INK, 1); } }
    x.globalAlpha = 1; brume(x, y0, y0 + (y1 - y0) * 0.7, o.air || '20,12,24', o.airA === undefined ? 0.4 : o.airA, 0);
    x.restore(); if (o.bord !== 0) K.line(x, r, [[0, y0], [W, y0]], 5, INK, 2);
  }
  // une colonne : fût à dégradé (le côté de la lumière), base et chapiteau
  function colonne(x, r, cx, y0, y1, w, o) {
    o = o || {}; const c0 = o.c0 || '#b9ad94', c1 = o.c1 || '#4d4852', cote = o.cote === undefined ? 1 : o.cote;
    const g = x.createLinearGradient(cx - w / 2, 0, cx + w / 2, 0); g.addColorStop(0, cote > 0 ? c1 : c0); g.addColorStop(cote > 0 ? 0.75 : 0.25, cote > 0 ? c0 : c1); g.addColorStop(1, cote > 0 ? mix(c0, '#ffffff', 0.25) : mix(c1, '#000000', 0.2));
    K.wobblyPath(x, [[cx - w / 2, y0], [cx + w / 2, y0], [cx + w / 2, y1], [cx - w / 2, y1]], r, 2, true); x.fillStyle = g; x.fill(); x.lineWidth = o.lw || 5; x.strokeStyle = INK; x.lineJoin = 'round'; x.stroke();
    x.save(); x.globalAlpha = 0.35; for (let k = 1; k < 4; k++) K.line(x, r, [[cx - w / 2 + k * w / 4, y0 + 14], [cx - w / 2 + k * w / 4, y1 - 14]], 1.8, INK, 1.5); x.restore();
    if (o.nu) return;
    [[y0, 1], [y1, -1]].forEach(e => { K.shape(x, r, [[cx - w * 0.72, e[0] - 16 * e[1] - 14], [cx + w * 0.72, e[0] - 16 * e[1] - 14], [cx + w * 0.72, e[0] - 16 * e[1] + 14], [cx - w * 0.72, e[0] - 16 * e[1] + 14]], o.cap || c0, o.lw || 5);
      K.shape(x, r, [[cx - w * 0.6, e[0] + 10 * e[1] - 12], [cx + w * 0.6, e[0] + 10 * e[1] - 12], [cx + w * 0.6, e[0] + 10 * e[1] + 12], [cx - w * 0.6, e[0] + 10 * e[1] + 12]], o.cap2 || mix(c0, c1, 0.4), o.lw || 5); });
  }
  // les points d'une arche (plein cintre ou brisée) : du pied gauche au pied droit
  function archePts(cx, by, w, h, brisee) {
    const pts = [[cx - w / 2, by]], sh = Math.min(h * 0.55, w * (brisee ? 0.75 : 0.5)), y0 = by - h + sh;
    pts.push([cx - w / 2, y0]);
    for (let k = 1; k < 16; k++) { const t = k / 16;
      if (brisee) { const u = t < 0.5 ? t * 2 : (1 - t) * 2, xx = cx + (t < 0.5 ? -1 : 1) * (w / 2) * (1 - Math.pow(u, 1.5)), yy = y0 - sh * Math.sin(u * Math.PI / 2); pts.push([xx, yy]); }
      else { const a = Math.PI - t * Math.PI; pts.push([cx + Math.cos(a) * w / 2, y0 - Math.sin(a) * sh]); } }
    pts.push([cx + w / 2, y0], [cx + w / 2, by]); return pts;
  }
  // un rideau lourd : xa = le bord tenu (côté mur), xb = le bord libre, resserré par une embrasse puis qui retombe
  function rideau(x, r, xa, xb, y0, y1, o) {
    o = o || {}; const c0 = o.c0 || '#a33a2c', c1 = o.c1 || '#571d22', n = o.plis || 5, drape = o.drape === undefined ? 0.4 : o.drape, w = xb - xa;
    const pts = [[xa, y0], [xb, y0]];
    for (let k = 1; k <= 12; k++) { const t = k / 12, pinch = t < 0.62 ? Math.sin(t / 0.62 * Math.PI / 2) * drape : drape * (1 - (t - 0.62) / 0.38 * 0.45); pts.push([xb - pinch * w, y0 + (y1 - y0) * t]); }
    pts.push([xa, y1]);
    x.save(); K.wobblyPath(x, pts, r, 2.4, true); const g = x.createLinearGradient(xa, 0, xb, 0);
    for (let k = 0; k <= n * 2; k++) g.addColorStop(k / (n * 2), k % 2 ? c0 : c1);
    x.fillStyle = g; x.fill(); x.clip(); brume(x, y0, y1, '10,6,20', 0.05, 0.5, Math.min(xa, xb) - 40, Math.max(xa, xb) + 40);
    x.globalAlpha = 0.5; for (let k = 1; k < n; k++) { const xx = xa + w * k / n * (1 - drape * 0.5); K.line(x, r, [[xa + w * k / n, y0], [xx, y0 + (y1 - y0) * 0.62], [xx + w * 0.02, y1]], 2.4, INK, 3); }
    x.restore(); K.shape(x, r, pts, null, o.lw || 6);
    if (o.embrasse !== 0) { const ey = y0 + (y1 - y0) * 0.62, ex = xb - drape * w; K.shape(x, r, [[xa, ey - 14], [ex, ey - 10], [ex, ey + 12], [xa, ey + 16]], o.or || '#d9a531', 4); K.blob(x, r, ex, ey + 24, 9, 15, o.or || '#d9a531', 3); }
  }
  // une bougie posée (cire, mèche) ; la flamme est une pièce animée (flamme)
  function bougie(x, r, cx, by, h, w, col) {
    forme(x, r, [[cx - w / 2, by], [cx + w / 2, by], [cx + w / 2, by - h], [cx - w / 2, by - h]], col || '#f1e7cf', mix(col || '#f1e7cf', '#8a7a60', 0.45), 4);
    K.line(x, r, [[cx - w / 2 + 3, by - h + 4], [cx - w / 2 + 3, by - h + 18 + r() * 14]], 4, '#f8f1dc', 1); K.line(x, r, [[cx, by - h], [cx + 1, by - h - 9]], 2.5, INK, 0.5);
  }
  // une flamme : une goutte tracée à la main ; k : l'image (0, 1, 2), elle penche et s'étire
  function flamme(x, cx, by, w, h, k, o) {
    o = o || {}; const lean = [0, 0.16, -0.14, 0.07][k % 4] * w * 2, hh = h * [1, 1.12, 0.94, 1.05][k % 4];
    const goutte = (ww, hg, col, lw) => { x.beginPath(); x.moveTo(cx - ww, by - hg * 0.18);
      x.bezierCurveTo(cx - ww * 1.25, by - hg * 0.55, cx - ww * 0.15 + lean * 0.4, by - hg * 0.72, cx + lean, by - hg);
      x.bezierCurveTo(cx + ww * 0.25 + lean * 0.4, by - hg * 0.68, cx + ww * 1.25, by - hg * 0.5, cx + ww, by - hg * 0.18);
      x.bezierCurveTo(cx + ww * 0.8, by + hg * 0.04, cx - ww * 0.8, by + hg * 0.04, cx - ww, by - hg * 0.18); x.closePath(); x.fillStyle = col; x.fill(); if (lw) { x.lineWidth = lw; x.strokeStyle = INK; x.lineJoin = 'round'; x.stroke(); } };
    x.save(); goutte(w, hh, o.c0 || '#e8842c', o.lw === undefined ? 3.5 : o.lw); goutte(w * 0.58, hh * 0.66, o.c1 || '#f4c542', 0); goutte(w * 0.26, hh * 0.36, o.c2 || '#fff3c4', 0); x.restore();
  }
  // des grains de poussière dans la lumière (pour une pièce transparente qui dérive lentement)
  function poussiere(x, r, x0, y0, x1, y1, n, col, o) {
    o = o || {}; x.save(); for (let i = 0; i < n; i++) { const px = x0 + r() * (x1 - x0), py = y0 + r() * (y1 - y0), s = (o.min || 1.2) + r() * r() * (o.max || 4.2); x.globalAlpha = 0.25 + r() * 0.6; x.fillStyle = rgba(col || '255,240,200', 1);
      if (o.flou && r() < 0.4) { x.filter = 'blur(2px)'; x.beginPath(); x.arc(px, py, s * 1.8, 0, TAU); x.fill(); x.filter = 'none'; } else { x.beginPath(); x.arc(px, py, s, 0, TAU); x.fill(); } } x.restore();
  }
  // un œil qui regarde depuis le noir (le Paradis surveille) : amande claire, iris de couleur ; open de 0 à 1
  function oeil(x, r, cx, cy, w, col, open, o) {
    o = o || {}; const hgt = w * 0.5 * (open === undefined ? 1 : open);
    if (hgt < w * 0.06) { K.line(x, r, [[cx - w, cy], [cx + w, cy]], o.lw || 3, o.trait || INK, 0.5); return; }
    x.save(); x.beginPath(); x.moveTo(cx - w, cy); x.quadraticCurveTo(cx, cy - hgt * 2, cx + w, cy); x.quadraticCurveTo(cx, cy + hgt * 2, cx - w, cy); x.closePath(); x.fillStyle = o.blanc || '#f1e7cf'; x.fill(); x.lineWidth = o.lw || 3; x.strokeStyle = o.trait || INK; x.lineJoin = 'round'; x.stroke(); x.clip();
    x.fillStyle = col || '#c2412b'; x.beginPath(); x.arc(cx + (o.dx || 0) * w, cy, w * 0.42, 0, TAU); x.fill(); x.fillStyle = INK; x.beginPath(); x.ellipse(cx + (o.dx || 0) * w, cy, w * (o.fente ? 0.1 : 0.2), w * (o.fente ? 0.4 : 0.2), 0, 0, TAU); x.fill(); x.restore();
  }
  // une ficelle ou une chaîne qui pend entre deux points
  function chainette(x, r, x0, y0, x1, y1, sag, lw, col) { const pts = []; for (let k = 0; k <= 12; k++) { const t = k / 12; pts.push([lerp(x0, x1, t), lerp(y0, y1, t) + Math.sin(t * Math.PI) * sag]); } K.line(x, r, pts, lw || 3, col || INK, 1); }

  window.peinture = { W, H, mk, rgba, tri, mix, lerp, setPapier, matiere, pigmentTex, lumiere, poly, rayon, lueur, halo, ombre, portee, brume, voile, vignette, ciel, forme, dans,
    etoiles, lune, soleil, nuage, cumulus, collines, herbe, arbre, mur, dallage, plancher, colonne, archePts, rideau, bougie, flamme, poussiere, oeil, chainette };
})();
