// Les fonds de combat dans le Livre (demande de Loïc, 12 décembre au soir : « j'aime pas les nouveaux fonds d'écran dans les combats,
// c'est laid, je veux quelque chose dans le lore du jeu et plus joli à voir, surtout que là il y a plein de choses derrière les cartes,
// on comprend pas »).
// Le combat se joue dans le Livre, comme dans l'intro : la double page ouverte sur la table, les héros sur la page de gauche, debout
// sur leur bande de terre ocre, les anges sur la page de droite, sur le sol du ciel où l'on se bat. Chaque ciel est peint en vignette
// dans le haut de la double page, comme une illustration de livre d'images : le ciel, l'horizon très haut, et le sol qui descend calme
// jusqu'aux bandes de terre. L'image est encadrée d'encre et peinte en aplats.
// Règles de lisibilité, tenues par tous les fonds :
//   - les choses du lieu vivent au-dessus des cartes (y 0 à 250 à droite, 0 à 320 au-dessus de ma carte) et dans le pli ;
//   - derrière les cartes, rien que le sol qui descend : un lavis calme, sans objet ni trait fort ;
//   - la colonne des autres joueurs (x 0 à 400, y 64 à 290) a ses fiches de papier plein : rien d'important dessous ;
//   - le pli (x 890 à 1080) porte la chose du lieu, sans toucher ma carte (son cadre va jusqu'à x 870) ni pendre au-dessus d'elle
//     plus bas que y 250 ; dessous y 560, les familiers du Serpent se posent (x 848 à 1132) : rien de fin ;
//   - sous les bandes de terre (y 700 à 880 : PV, états, règles des anges, dégâts annoncés), la page nue ;
//   - la main se tient au-dessus de la table sombre, sous le bord du livre (y 896).
// Le lore (LORE.md, LORE_CHAPITRES.md) : la page blanchit en montant (L'Échelle est la plus peinte, Salem presque rien) ; la couleur
// est ce qui reste de l'arc ; les yeux des anges regardent à côté des héros ; la marge est du rouge de l'œil ; les numéros des pages
// sont les versets du lieu (Genèse 28:12 pour L'Échelle…) ; jamais de mots dans le décor.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col;
  const { shape, line, blob, disc, ring, dot, hatch, almond, begin, at, withAmp, mixc, rgba, hash, clamp, lerp, TAU, ell, wpath } = CN;
  const W = 1920, H = 1080, INK = C.INK, CREAM = C.CREAM, RED = C.RED, BLUE = C.BLUE, YELLOW = C.YELLOW, GREEN = C.GREEN;
  const OCHRE = '#e3b54a', COVER = '#2b4f8f', EDGE = '#e6dcc2', WOOD = '#c99b5f', WOOD2 = '#a77a45', WHITE = '#fcf9f1';
  // La mise en page du combat (CombatScreen.cs) : pieds des cartes à y 690, ma carte de x 630 à 862 (haut 327), les alliés de 52 à 600
  // (haut 421), les anges de 1088 à 1892 (haut 359, bulles d'intention de 250 à 345), les familiers de 848 à 1132 (haut 559).
  const L = { gx: 960, feet: 690, ground: 700, pageB: 896, mL: 30, mR: 1902, x0: 44, x1: 1888 };
  const OPT = window.FONDS_OPT || {};

  const mk = (w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); if (fn) { const o = G.ctx; G.ctx = x; try { fn(x); } finally { G.ctx = o; } } return c; };
  const A = (a, fn) => { const c = G.ctx; c.save(); c.globalAlpha *= a; try { fn(); } finally { c.restore(); } };
  const rect = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];
  const grad = (c, x0, y0, x1, y1, stops) => { const g = c.createLinearGradient(x0, y0, x1, y1); stops.forEach(s => g.addColorStop(s[0], s[1])); return g; };
  const radial = (c, x, y, r0, r1, stops) => { const g = c.createRadialGradient(x, y, r0, x, y, r1); stops.forEach(s => g.addColorStop(s[0], s[1])); return g; };
  const layer = (fn, post) => { const cv = mk(W, H, fn); if (post) { const x = cv.getContext('2d'); const o = G.ctx; G.ctx = x; try { post(x); } finally { G.ctx = o; } } return cv; };
  const put = (c, cv, a, op) => { c.save(); if (a !== undefined) c.globalAlpha = a; if (op) c.globalCompositeOperation = op; c.drawImage(cv, 0, 0); c.restore(); };
  // efface un calque vers le bas (de ya, encore entier, à yb, disparu) ; vers la gauche (de xb, entier, à xa, disparu)
  const fadeDown = (x, ya, yb) => { x.save(); x.globalCompositeOperation = 'destination-out'; x.fillStyle = grad(x, 0, ya, 0, yb, [[0, 'rgba(0,0,0,0)'], [1, 'rgba(0,0,0,1)']]); x.fillRect(0, ya, W, yb - ya); x.fillStyle = '#000'; x.fillRect(0, yb, W, H - yb); x.restore(); };
  const fadeLeft = (x, xa, xb) => { x.save(); x.globalCompositeOperation = 'destination-out'; x.fillStyle = grad(x, xa, 0, xb, 0, [[0, 'rgba(0,0,0,1)'], [1, 'rgba(0,0,0,0)']]); x.fillRect(xa, 0, xb - xa, H); x.fillStyle = '#000'; x.fillRect(0, 0, xa, H); x.restore(); };
  // teinte tout ce qui est dessiné dans un calque vers une couleur (le lointain se perd dans l'air du lieu)
  const hazeOf = (x, col, a) => { x.save(); x.globalCompositeOperation = 'source-atop'; x.globalAlpha = a; x.fillStyle = col; x.fillRect(0, 0, W, H); x.restore(); };
  const glow = (c, x, y, r, col, a, op) => { c.save(); c.globalCompositeOperation = op || 'screen'; c.fillStyle = radial(c, x, y, 0, r, [[0, rgba(col, a)], [0.45, rgba(col, a * 0.45)], [1, rgba(col, 0)]]); c.fillRect(x - r, y - r, r * 2, r * 2); c.restore(); };
  // des rais de lumière qui tombent d'un point, en éventail, flous
  function beams(c, x, y, list, len, col, a) {
    const cv = layer(xx => { list.forEach(b => { const a0 = b[0], w = b[1]; xx.save(); xx.translate(x, y); xx.rotate(a0); xx.fillStyle = grad(xx, 0, 0, 0, len, [[0, rgba(col, a)], [0.6, rgba(col, a * 0.4)], [1, rgba(col, 0)]]); xx.beginPath(); xx.moveTo(-w * 0.15, 0); xx.lineTo(w * 0.15, 0); xx.lineTo(w, len); xx.lineTo(-w, len); xx.closePath(); xx.fill(); xx.restore(); }); });
    c.save(); c.filter = 'blur(10px)'; c.globalCompositeOperation = 'screen'; c.drawImage(cv, 0, 0); c.restore();
  }

  // ---------------------------------------------------------------- la nappe, sous le bord du livre
  // 24 décembre (« trop austère ») : le bois presque noir laisse la place au velours bordeaux d'une table de tirage, semé de losanges et d'étoiles
  // passées, deux fils d'or le long du livre. Sombre et sans contraste : la main de cartes posée dessus reste ce qu'on voit.
  function table(c) {
    const y0 = L.pageB; c.fillStyle = '#4d1c24'; c.fillRect(0, 0, W, H);
    for (let r = 0; r < 3; r++) for (let k = -1; k < 21; k++) {
      const x = k * 96 + (r % 2) * 48, y = y0 + 74 + r * 62;
      begin(8200 + r * 40 + k); shape([[x, y - 27], [x + 41, y], [x, y + 27], [x - 41, y]], '#5b222a', 0);
      begin(8400 + r * 40 + k); shape([[x, y - 8], [x + 2.6, y - 2.6], [x + 8, y], [x + 2.6, y + 2.6], [x, y + 8], [x - 2.6, y + 2.6], [x - 8, y], [x - 2.6, y - 2.6]], '#8a5530', 0);
    }
    [[40, 3.4], [48, 1.6]].forEach((q, i) => { begin(8600 + i); line([[-10, y0 + q[0]], [W * 0.3, y0 + q[0] + 1], [W * 0.7, y0 + q[0] - 1], [W + 10, y0 + q[0]]], q[1], '#b98233', 0.8); });
    c.fillStyle = grad(c, 0, y0, 0, H, [[0, 'rgba(18,6,12,0.42)'], [0.35, 'rgba(18,6,12,0)'], [1, 'rgba(18,6,12,0.3)']]); c.fillRect(0, y0, W, H - y0);
    c.fillStyle = grad(c, 0, 0, W, 0, [[0, 'rgba(14,6,10,0.34)'], [0.24, 'rgba(14,6,10,0)'], [0.76, 'rgba(14,6,10,0)'], [1, 'rgba(14,6,10,0.34)']]); c.fillRect(0, y0, W, H - y0);
  }

  // ---------------------------------------------------------------- la double page
  function book(c, tone, fn) {
    table(c);
    const pb = L.pageB;
    c.save(); c.globalAlpha = 0.7; c.filter = 'blur(14px)'; c.fillStyle = '#050307'; c.fillRect(-40, pb + 12, W + 80, 44); c.restore();
    begin(5501);
    shape([[-20, pb - 4], [W + 20, pb - 4], [W + 20, pb + 30], [W * 0.75, pb + 29], [W * 0.5, pb + 31], [W * 0.25, pb + 29], [-20, pb + 30]], COVER, 4);
    A(0.35, () => { G.ctx.fillStyle = grad(G.ctx, 0, pb + 14, 0, pb + 30, [[0, 'rgba(0,0,0,0)'], [1, 'rgba(0,0,10,0.9)']]); G.ctx.fillRect(0, pb + 14, W, 16); });
    shape([[-20, pb - 6], [W + 20, pb - 6], [W + 20, pb + 17], [W * 0.5, pb + 18], [-20, pb + 17]], EDGE, 3);
    A(0.55, () => { for (let k = 1; k < 5; k++) line([[-10, pb + k * 3.4], [W * 0.5, pb + k * 3.4 + 0.6], [W + 10, pb + k * 3.4]], 1.1, '#9d927a', 0.4); });
    // le signet rouge, qui sort du bas des pages près du pli et pend sur la table
    begin(5505); shape([[L.gx + 34, pb + 8], [L.gx + 60, pb + 8], [L.gx + 62, pb + 64], [L.gx + 48, pb + 52], [L.gx + 36, pb + 66]], RED, 3);
    const pg = mk(W, pb, x => { paperBase(x, tone); if (fn) fn(x); });
    c.drawImage(pg, 0, 0);
    begin(5502); line([[-10, pb], [W * 0.25, pb + 1], [W * 0.5, pb - 1], [W * 0.75, pb + 1], [W + 10, pb]], 3.5, INK, 1);
  }
  // le papier de l'intro, plus clair (le papier des écrans du Livre dans le jeu), à peine teinté selon le lieu
  function paperBase(x, tone) {
    x.fillStyle = '#f1e7cf'; x.fillRect(0, 0, W, H);
    if (CN.paperImg) { x.save(); x.globalAlpha = 0.85; x.drawImage(CN.paperImg, 0, 0, W, H); x.restore(); }
    x.save(); x.globalCompositeOperation = 'screen'; x.fillStyle = 'rgba(255,248,230,0.42)'; x.fillRect(0, 0, W, H); x.restore();
    if (tone) { x.save(); x.globalCompositeOperation = 'multiply'; x.fillStyle = tone; x.fillRect(0, 0, W, H); x.restore(); }
  }
  // l'ombre du pli et la courbe des pages, par-dessus le dessin
  function fold(c) {
    const pb = L.pageB, gx = L.gx;
    c.save(); c.beginPath(); c.rect(0, 0, W, pb); c.clip();
    c.fillStyle = grad(c, gx - 170, 0, gx + 170, 0, [[0, 'rgba(21,19,26,0)'], [0.28, rgba(INK, 0.03)], [0.43, rgba(INK, 0.1)], [0.5, rgba(INK, 0.28)], [0.57, rgba(INK, 0.1)], [0.72, rgba(INK, 0.03)], [1, 'rgba(21,19,26,0)']]);
    c.fillRect(gx - 170, 0, 340, pb);
    c.fillStyle = grad(c, 0, pb - 46, 0, pb, [[0, 'rgba(21,19,26,0)'], [1, rgba(INK, 0.18)]]); c.fillRect(0, pb - 46, W, 46);
    c.restore();
    begin(5503); A(0.32, () => line([[gx, 0], [gx + 1, 420], [gx - 1, pb]], 2, INK, 0.6));
  }
  // les marges rouges (le rouge de l'œil)
  function margins(c, col, a) {
    begin(5504); A(a === undefined ? 0.55 : a, () => { line([[L.mL, 40], [L.mL + 1, L.pageB - 16]], 2.5, col || RED, 0.8); line([[L.mR, 40], [L.mR - 1, L.pageB - 16]], 2.5, col || RED, 0.8); });
  }
  // les numéros des pages : le verset du lieu (chapitre à gauche, verset à droite), en petit, au bas de chaque page
  function folios(c, a, b, col) {
    c.save(); c.fillStyle = rgba(col || INK, 0.5); c.font = 'italic 22px "Serif", Georgia, serif'; c.textAlign = 'center'; c.textBaseline = 'middle';
    c.fillText('— ' + a + ' —', 480, L.pageB - 30); c.fillText('— ' + b + ' —', 1440, L.pageB - 30); c.restore();
  }
  // la lumière de la bougie : elle tombe d'en haut sur le milieu du livre ; les coins s'éteignent
  function light(c, o) {
    o = o || {}; const dark = o.dark || 0;
    c.save(); c.beginPath(); c.rect(0, 0, W, L.pageB); c.clip();
    c.globalCompositeOperation = 'multiply';
    c.fillStyle = radial(c, 940, 470, 460, 1320, [[0, 'rgba(255,255,255,1)'], [0.55, mixc('#ffffff', '#efe4d2', 0.5 + dark)], [1, mixc('#dccdb3', '#7f6c58', dark)]]); c.fillRect(0, 0, W, L.pageB);
    c.globalCompositeOperation = 'screen';
    c.fillStyle = radial(c, 820, 380, 30, 1000, [[0, 'rgba(255,224,170,' + (0.1 + 0.04 * dark) + ')'], [1, 'rgba(255,224,170,0)']]); c.fillRect(0, 0, W, L.pageB);
    c.restore();
  }

  // ---------------------------------------------------------------- la vignette peinte
  // Le contour : une image encadrée d'encre, sur toute la largeur de la double page, du haut jusqu'aux bandes de terre. (Jusqu'au 24 décembre,
  // un lavis aux bords flous qui laissait le coin des autres joueurs en papier nu ; leurs fiches sont maintenant des papiers pleins, posés sur le ciel.)
  function vigPts(seed) {
    const pts = [[L.x0, -40], [L.x1, -40]], yb = L.ground + 2, jit = (i, q) => (hash(seed, i, q) - 0.5) * 5;
    for (let y = 30; y < yb; y += 60) pts.push([L.x1 + jit(y, 1), y]);
    pts.push([L.x1, yb], [L.x0, yb]);
    for (let y = yb - 60; y >= 0; y -= 60) pts.push([L.x0 + jit(y, 3), y]);
    return pts;
  }
  function vigMask(seed) { return mk(W, H, () => { begin(seed); withAmp(1.2, () => shape(vigPts(seed), '#000', 0)); }); }
  function vigEdge(seed) { begin(seed); withAmp(1.2, () => shape(vigPts(seed), null, 5)); }
  const masked = (cv, m) => { const x = cv.getContext('2d'); x.save(); x.globalCompositeOperation = 'destination-in'; x.drawImage(m, 0, 0); x.restore(); return cv; };
  // un lavis : le ciel jusqu'à l'horizon, puis le sol qui descend jusqu'aux bandes de terre. Depuis le 24 décembre (bêta-testeurs : « un
  // peu trop austère ») le sol a la vraie couleur du lieu, pas une teinte de papier : les cartes crème s'en détachent.
  function plein(hex, more) {
    const v = [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16)), m = (v[0] + v[1] + v[2]) / 3;
    return '#' + v.map(q => Math.round(clamp(m - 14 + (q - m) * more, 0, 255)).toString(16).padStart(2, '0')).join('');
  }
  // Le ciel en trois ou quatre aplats, le sol en trois : des bords francs, à peine ondulés, comme une affiche ; deux tons voisins, jamais plus,
  // pour que rien ne se dispute avec les cartes posées devant.
  function tonAt(stops, t) { for (let i = 1; i < stops.length; i++) if (t <= stops[i][0]) return mixc(stops[i - 1][1], stops[i][1], (t - stops[i - 1][0]) / (stops[i][0] - stops[i - 1][0])); return stops[stops.length - 1][1]; }
  function aplats(x, y0, y1, stops, cuts, amp, seed) {
    x.fillStyle = tonAt(stops, cuts[0] * 0.5); x.fillRect(0, y0 - 1, W, y1 - y0 + 1);
    cuts.forEach((q, i) => {
      const y = lerp(y0, y1, q), pts = [[-20, y1]]; for (let k = 0; k <= 32; k++) pts.push([k * 62 - 20, y + Math.sin(k * 0.42 + seed + i * 2.1) * amp + Math.sin(k * 1.13 + i) * amp * 0.35]);
      pts.push([W + 20, y1]); x.fillStyle = tonAt(stops, (q + (cuts[i + 1] || 1)) / 2); begin(seed + i); withAmp(0.6, () => { wpath(pts, true); x.fill(); });
    });
  }
  function skyGround(x, hz, sky, ground, more) {
    if (more) ground = ground.map(q => [q[0], plein(q[1], more)]);
    x.save(); x.beginPath(); x.rect(0, 0, W, hz + 1); x.clip(); aplats(x, 0, hz, sky, [0.3, 0.52, 0.74, 0.9], 9, 71); x.restore();
    aplats(x, hz, L.ground + 10, ground, [0.16, 0.42, 0.74], 5, 83);
  }
  // le lavis prend la matière du papier : il est un peu plus dense là où le papier boit
  function bloom(x, a) { if (!CN.paperImg) return; x.save(); x.globalCompositeOperation = 'source-atop'; x.globalAlpha = a; x.filter = 'contrast(1.6)'; x.drawImage(CN.paperImg, 0, 0, W, H); x.restore(); }

  // ---------------------------------------------------------------- les sols
  function band(c, pts, fill, lw) {
    A(0.2, () => { G.ctx.filter = 'blur(5px)'; shape(pts.map(p => [p[0] + 6, p[1] + 8]), INK, 0); G.ctx.filter = 'none'; });
    shape(pts, fill, lw === undefined ? 5 : lw);
  }
  function bandPts(x0, x1, y0, y1, n, up, dn, seed) {
    begin(seed); const top = [], bot = [];
    for (let i = 0; i <= n; i++) { const x = lerp(x0, x1, i / n); top.push([x, y0 + (i % 2 ? -up : up)]); bot.push([x, y1 + (i % 2 ? dn : -dn * 0.6)]); }
    return top.concat(bot.reverse());
  }
  // la bande de terre des héros (l'ocre de l'intro), son bord avant juste sous leurs pieds
  function heroGround(c, o) {
    o = o || {}; const y0 = 630, y1 = L.ground, x0 = 46, x1 = 936;
    band(c, bandPts(x0, x1, y0, y1, 6, 5, 3, 3010), o.col || OCHRE);
    begin(3011); A(0.5, () => { hatch(x0 + 60, y0 + 22, x1 - 60, y0 + 26, 17, 22, 0.5, 2.2); hatch(x0 + 90, y1 - 22, x1 - 80, y1 - 18, 15, 20, 0.5, 2.2); });
  }

  // ---------------------------------------------------------------- petites choses dessinées
  const eye = (x, y, w, iris, o) => almond(x, y, w, w * 0.56, iris || RED, Object.assign({ lx: -0.75, ly: 0.25, lw: 0.9 }, o || {}));
  // un nuage du Livre : le dessus en bosses, le dessous presque plat, l'ombre douce en bas
  function cloudPts(cx, cy, w, h, seed, n) {
    n = n || Math.max(3, Math.round(w / (h * 0.95))); const bw = w / n, bumps = [];
    for (let i = 0; i < n; i++) { const t = (i + 0.5) / n; bumps.push({ bx: cx - w / 2 + (i + 0.5) * bw + (hash(seed, i, 3) - 0.5) * bw * 0.3, r: h * (0.42 + 0.58 * Math.sin(Math.PI * t)) * (0.78 + 0.44 * hash(seed, i, 1)), rx: bw * (0.6 + 0.16 * hash(seed, i, 2)) }); }
    const x0 = bumps[0].bx - bumps[0].rx + 2, x1 = bumps[n - 1].bx + bumps[n - 1].rx - 2, pts = [];
    for (let x = x0; x <= x1; x += 9) { let y = cy; bumps.forEach(b => { const d = (x - b.bx) / b.rx; if (Math.abs(d) < 1) y = Math.min(y, cy - b.r * Math.sqrt(1 - d * d)); }); pts.push([x, y]); }
    pts.push([x1, cy], [x1 - w * 0.06, cy + h * 0.1], [cx, cy + h * 0.14], [x0 + w * 0.06, cy + h * 0.1], [x0, cy]);
    return pts;
  }
  function cloud(cx, cy, w, h, seed, o) {
    o = o || {}; const c = G.ctx, pts = cloudPts(cx, cy, w, h, seed, o.n);
    begin(seed); shape(pts, o.fill || WHITE, 0);
    c.save(); begin(seed); wpath(pts, true); c.clip();
    c.fillStyle = grad(c, 0, cy - h, 0, cy + h * 0.16, [[0, 'rgba(255,255,255,0)'], [0.5, 'rgba(255,255,255,0)'], [1, o.shade || 'rgba(140,160,185,0.42)']]); c.fillRect(cx - w, cy - h * 1.6, w * 2, h * 2);
    if (o.lit) { c.fillStyle = grad(c, 0, cy - h, 0, cy - h * 0.2, [[0, rgba(o.lit, 0.55)], [1, rgba(o.lit, 0)]]); c.fillRect(cx - w, cy - h * 1.6, w * 2, h * 1.5); }
    c.restore();
    begin(seed); shape(pts, null, o.lw === undefined ? 3 : o.lw, true, o.stroke || INK);
  }
  // une paire de chaussures, pointes vers le haut de la page (L'Échelle) : ils sont montés pieds nus
  function shoes(x, y, k, col, seed) {
    begin(seed); at(x, y, 0, k, () => { [-9, 9].forEach(d => { shape([[d - 6, 0], [d - 7, -14], [d - 4, -22], [d + 4, -22], [d + 7, -14], [d + 6, 0]], col || '#5c4334', 2.4); A(0.5, () => line([[d - 3, -15], [d + 3, -15]], 1.4, CREAM, 0.3)); }); });
  }
  // un ange tout petit, sur l'échelle : une robe, des ailes, un œil pour tête, l'anneau d'or ; up : il monte (vu de dos, l'œil en haut)
  function tinyAngel(x, y, k, up, seed, col) {
    at(x, y, 0, k, () => {
      begin(seed);
      shape([[-5, -34], [-26, -50], [-30, -30], [-12, -22]], '#f3eee2', 2.2); shape([[5, -34], [26, -50], [30, -30], [12, -22]], '#f3eee2', 2.2);
      shape([[-9, -38], [9, -38], [14, 0], [-14, 0]], col || WHITE, 2.6);
      A(0.5, () => line([[0, -32], [1, -4]], 1.4, '#b9b1a1', 0.4));
      disc(0, -47, 9.5, WHITE, 2.4);
      eye(0, -47, 6.5, up ? BLUE : RED, { lw: 0.7, lx: up ? 0.1 : -0.7, ly: up ? -0.9 : 0.7 });
      A(0.95, () => { G.ctx.save(); G.ctx.translate(0, -62); G.ctx.scale(1, 0.34); ring(0, 0, 11, 7, YELLOW, 1.8); G.ctx.restore(); });
    });
  }

  // ---------------------------------------------------------------- les six cieux
  // Chaque lieu : tone (le papier), verse ([chapitre, verset]), hz (l'horizon), pal(s) (les couleurs selon le combat), wash (le lavis
  // du ciel et du sol), far (le lointain, perdu dans l'air), near (le haut de la page : nuages, branches), center (la chose du pli),
  // ground (le sol des anges, x 986 à 1888, y 630 à 700). s : a, b, c, elite, boss.
  const PLACES = {};

  // ---------------------------------------------------------------- choses partagées par les cieux
  // la bande de nuage de l'intro, sous les anges (x 986 à 1888, y 636 à 700)
  function cloudStrip(x, fill, mark, seed) {
    const x0 = 986, x1 = L.x1, y0 = 640, y1 = L.ground, n = 16, pts = [];
    for (let i = 0; i <= n; i++) pts.push([lerp(x0, x1, i / n), y0 + (i % 2 ? 9 : -7) + (hash(seed, i, 1) - 0.5) * 6]);
    pts.push([x1, y1 + 2], [lerp(x0, x1, 0.5), y1 + 4], [x0, y1 + 1]);
    band(x, pts, fill || WHITE);
    A(0.75, () => { for (let i = 0; i < 4; i++) { const cx = x0 + 120 + i * 230 + (hash(seed, i, 7) - 0.5) * 60, cy = y0 + 32; begin(seed + 10 + i); line([[cx - 40, cy], [cx - 20, cy - 10], [cx, cy], [cx + 20, cy - 10], [cx + 40, cy]], 2.2, mark || '#a9a091', 0.8); } });
  }
  // des oiseaux au loin (trois traits)
  function birds(list, col) { list.forEach((q, i) => { begin(900 + i); const k = q[2] || 1; line([[q[0] - 10 * k, q[1] - 2 * k], [q[0] - 5 * k, q[1] - 6 * k], [q[0], q[1]], [q[0] + 5 * k, q[1] - 6 * k], [q[0] + 10 * k, q[1] - 2 * k]], 2.2 * Math.min(1, k), col || INK, 0.3); }); }
  // une harpe de Dieu (Apocalypse 15:2), abandonnée debout : la colonne, la console cintrée, la caisse en biais ; des cordes tendues
  // pour qu'on la reconnaisse, deux qui ont cassé et pendent
  function harp(x, cx, y, k, seed, col) {
    col = col || YELLOW;
    at(cx, y, 0, k, () => {
      begin(seed);
      const C = [-24, -88], B = [-20, 0], N = [26, -60], F = [-2, 0];
      // la caisse (en biais, plus épaisse en bas)
      shape([[N[0] - 4, N[1] - 2], [N[0] + 4, N[1] + 2], [F[0] + 12, F[1]], [F[0] - 8, F[1]]], mixc(col, '#8a5a1c', 0.25), 3);
      // la colonne
      shape([[C[0] - 4, C[1]], [C[0] + 4, C[1]], [B[0] + 4, B[1]], [B[0] - 5, B[1]]], col, 3);
      // la console : la courbe du haut, de la colonne à la caisse
      line([[C[0], C[1]], [-10, -96], [6, -86], [16, -70], [N[0], N[1]]], 9, INK, 0.3);
      line([[C[0], C[1]], [-10, -96], [6, -86], [16, -70], [N[0], N[1]]], 5, col, 0.3);
      // les cordes : de la console à la caisse (ou au pied, près de la colonne) ; la 3e et la 6e ont cassé et pendent
      const top = sx => { const P = [C, [-10, -96], [6, -86], [16, -70], N]; for (let i = 0; i < P.length - 1; i++) { const a = P[i], b = P[i + 1]; if (sx >= a[0] && sx <= b[0]) return lerp(a[1], b[1], (sx - a[0]) / (b[0] - a[0])) + 5; } return N[1]; };
      const bot = sx => sx < F[0] ? -2 : lerp(F[1], N[1], (sx - F[0]) / (N[0] - F[0])) - 2;
      A(0.85, () => { [-16, -10, -4, 2, 8, 14, 20].forEach((sx, i) => {
        const t = top(sx), b = bot(sx);
        if (b - t < 8) return;
        if (i === 2 || i === 5) { line([[sx, t], [sx + 0.5, t + (b - t) * 0.42], [sx - 2.5, t + (b - t) * 0.5]], 1.2, '#6b4e1c', 0.15); line([[sx, b], [sx + 1.5, b - (b - t) * 0.2]], 1.2, '#6b4e1c', 0.15); }
        else line([[sx, t], [sx, b]], 1.2, '#6b4e1c', 0.1);
      }); });
      A(0.8, () => { [[-14, -92], [-4, -91], [6, -85], [14, -76], [21, -66]].forEach(q => dot(q[0], q[1] + 6, 1.8, '#6b4e1c')); });
      line([[-26, 0], [14, 0]], 3.5, INK, 0.4);
    });
  }
  // une petite flamme (cœur clair, bord orange) et sa lueur ; cy = sa base
  function flame(x, cx, cy, h, seed, a) {
    glow(x, cx, cy - h * 0.4, h * 1.3, '#ff9a5a', 0.45 * a);
    A(a, () => {
      begin(seed); const lean = (hash(seed, 1, 9) - 0.5) * h * 0.3;
      shape([[cx, cy], [cx - h * 0.3, cy - h * 0.32], [cx - h * 0.12, cy - h * 0.7], [cx + lean, cy - h], [cx + h * 0.2, cy - h * 0.62], [cx + h * 0.3, cy - h * 0.3]], '#e8663a', 0);
      begin(seed + 1); shape([[cx, cy - 1], [cx - h * 0.14, cy - h * 0.25], [cx + lean * 0.5, cy - h * 0.62], [cx + h * 0.14, cy - h * 0.25]], '#ffc46a', 0);
    });
  }
  // un Delta (l'œil dans le triangle) : posé, ou en vol comme une mouette
  function delta(cx, cy, k, fly, seed) {
    at(cx, cy, 0, k, () => {
      begin(seed);
      if (fly) { line([[-30, -6], [-16, -14], [-6, -4]], 2.6, INK, 0.4); line([[30, -6], [16, -14], [6, -4]], 2.6, INK, 0.4); }
      shape([[-12, 0], [12, 0], [0, -21]], '#f4ead0', 2.5); dot(0, -7, 2.8, INK);
    });
  }
  // une tête de clou dorée dans la voûte : c'est une étoile ; son ombre, sa lueur
  function nailStar(x, sx, sy, r, col, seed) {
    glow(x, sx, sy, r * 5, '#fff2c8', 0.32);
    A(0.4, () => dot(sx + r * 0.45, sy + r * 0.6, r * 1.05, '#050a1c'));
    begin(seed); disc(sx, sy, r, col, Math.max(1.6, r * 0.32));
    A(0.75, () => dot(sx - r * 0.35, sy - r * 0.35, r * 0.32, '#ffffff'));
  }
  // une écluse des cieux : un hublot boulonné, scellé à la cire rouge ; open : la porte battue, l'eau d'en haut qui passe
  function sluice(x, cx, cy, r, open, seed, fish) {
    begin(seed);
    disc(cx, cy, r * 0.82, open ? '#6a9ad6' : '#3f6cb0', 0);
    x.save(); begin(seed); wpath(ell(cx, cy, r * 0.82, r * 0.82, 30), true, 0); x.clip();
    x.fillStyle = grad(x, 0, cy - r, 0, cy + r, [[0, 'rgba(10,20,60,0.35)'], [1, 'rgba(160,200,240,0.3)']]); x.fillRect(cx - r, cy - r, r * 2, r * 2);
    A(0.7, () => { for (let k = 0; k < 4; k++) line([[cx - r * 0.8, cy - r * 0.45 + k * r * 0.3], [cx - r * 0.2, cy - r * 0.5 + k * r * 0.3], [cx + r * 0.3, cy - r * 0.42 + k * r * 0.3], [cx + r * 0.8, cy - r * 0.47 + k * r * 0.3]], 1.8, '#cfe2f6', 0.6); });
    if (fish) { begin(seed + 7); at(cx + r * 0.1, cy + r * 0.1, 0.15, r / 40, () => { shape([[-22, 0], [-6, -10], [12, -8], [22, 0], [12, 8], [-6, 10]], '#22345e', 0); shape([[18, 0], [32, -10], [30, 10]], '#22345e', 0); dot(-12, -2, 2, '#cfe2f6'); }); }
    x.restore();
    ring(cx, cy, r, r * 0.8, '#b28a4a', 3);
    for (let k = 0; k < 10; k++) { const a = k / 10 * TAU + 0.2; dot(cx + Math.cos(a) * r * 0.9, cy + Math.sin(a) * r * 0.9, Math.max(2.2, r * 0.07), '#5a4424'); }
    A(0.6, () => { begin(seed + 5); line(ell(cx, cy, r * 0.72, r * 0.72, 12, 3.6, 4.6), 2.4, '#ffffff', 0.4); });
    if (open) { begin(seed + 1); shape([[cx + r * 0.95, cy - r * 0.8], [cx + r * 1.55, cy - r * 0.62], [cx + r * 1.55, cy + r * 0.62], [cx + r * 0.95, cy + r * 0.8]], '#9c7a42', 3); A(0.6, () => line([[cx + r * 1.1, cy - r * 0.5], [cx + r * 1.12, cy + r * 0.5]], 2, '#d7b77a', 0.3)); }
    else {
      begin(seed + 2); line([[cx - r * 0.9, cy + r * 0.2], [cx + r * 0.9, cy - r * 0.1]], 2.4, '#8a1c14', 0.4);
      begin(seed + 3); blob(cx + r * 0.1, cy + r * 0.92, r * 0.3, r * 0.27, RED, 2.6); A(0.7, () => blob(cx + r * 0.04, cy + r * 0.86, r * 0.11, r * 0.09, '#e57a62', 0));
      [[0.6, 1], [0.95, 0.8]].forEach((q, i) => { begin(seed + 4 + i * 2); at(cx + r * 0.12, cy + r * (1.3 + q[0]), 0, q[1] * Math.max(0.7, r / 40), () => shape([[0, -8], [5, 2], [0, 7], [-5, 2]], '#bcd0ea', 2)); });
    }
  }

  // ---------- I · L'Échelle : la Terre d'après, à l'aube ; un champ jusqu'à l'horizon ; l'échelle de Jacob plantée dans le pli monte
  // jusqu'à la porte des cieux (Genèse 28:17), une trouée de lumière en haut de la page ; des anges la montent et la descendent ;
  // au pied, des chaussures par paires.
  PLACES[1] = {
    tone: '#fbf1dc', verse: [28, 12], hz: 306,
    pal(s) {
      const P = {
        a: { sky: ['#a6c6d8', '#d2e2df', '#f3dfba', '#f5d6a6'], haze: '#f1e4c8', hill: '#a9bfb6', hill2: '#c8cfae', field: '#ecdba8', ground: ['#f2e8c8', '#ece0b8', '#e5d5a4'], sun: '#fff3d6', cloud: WHITE, shade: 'rgba(150,165,190,0.42)', lit: '#ffdcaa', ray: '#f2cd6e', ray2: '#f8e7b2' },
        b: { sky: ['#8cb8d4', '#c2dae2', '#e7e7d4', '#f1e4c2'], haze: '#e8e6d4', hill: '#9fb8b4', hill2: '#c1cfac', field: '#e9dca6', ground: ['#efe8ca', '#e8dfb8', '#e0d4a4'], sun: '#fffbea', cloud: WHITE, shade: 'rgba(130,150,180,0.45)', lit: '#fff1d4', ray: '#f2d37c', ray2: '#faefc8' },
        c: { sky: ['#b5c4cf', '#e5d8c0', '#f1cb96', '#ecb47a'], haze: '#efd9b4', hill: '#b2a99c', hill2: '#d4c294', field: '#e8cd8c', ground: ['#f1e2bc', '#ead5a4', '#e0c68e'], sun: '#ffe6b8', cloud: '#fdf4e4', shade: 'rgba(170,140,140,0.42)', lit: '#ffc993', ray: '#eebd62', ray2: '#f7dfaa' },
        elite: { sky: ['#6d6f98', '#ad97aa', '#e5ab90', '#f0b880'], haze: '#e6be9c', hill: '#8f8093', hill2: '#b69c8c', field: '#dfbb88', ground: ['#eed9bb', '#e5cca4', '#dbbd8f'], sun: '#ffd4a8', cloud: '#f7ebe5', shade: 'rgba(110,90,130,0.5)', lit: '#ffbc90', ray: '#eba56c', ray2: '#f6d2a6' },
        boss: { sky: ['#58596f', '#8c8191', '#d6b077', '#efc86c'], haze: '#dcc295', hill: '#7f7a80', hill2: '#a79b80', field: '#dbbc72', ground: ['#ecdcb6', '#e2cd9e', '#d6bc86'], sun: '#ffeaa8', cloud: '#efeae1', shade: 'rgba(80,75,100,0.55)', lit: '#ffd77a', ray: '#e8b84c', ray2: '#f6dc8e' },
      };
      return P[s] || P.a;
    },
    wash(x, s, p) {
      const hz = this.hz;
      skyGround(x, hz, [[0, p.sky[0]], [0.5, p.sky[1]], [0.84, p.sky[2]], [1, p.sky[3]]], [[0, p.ground[0]], [0.35, p.ground[1]], [1, p.ground[2]]], 1.75);
      glow(x, 960, 30, 620, p.sun, 0.85);
      x.fillStyle = grad(x, 0, hz - 60, 0, hz + 30, [[0, rgba(p.haze, 0)], [0.7, rgba(p.haze, 0.7)], [1, rgba(p.haze, 0)]]); x.fillRect(0, hz - 60, W, 90);
    },
    far(x, s, p) {
      const hz = this.hz;
      begin(1010); shape(hillPts(hz - 6, 58, 30, 1010, 0.004), p.hill, 3);
      begin(1011); shape(hillPts(hz + 2, 30, 18, 1011, 0.007), p.hill2, 3);
      begin(1012); shape([[0, hz + 4]].concat(Array.from({ length: 49 }, (_, i) => [i * 40, hz - 2 + (hash(i, 1, 1012) - 0.5) * 5])).concat([[W, hz + 4], [W + 20, hz + 14], [-20, hz + 14]]), p.field, 0);
      begin(1013); line([[0, hz - 2], [W * 0.3, hz], [W * 0.7, hz - 3], [W, hz - 1]], 3, INK, 1);
      A(0.5, () => { for (let i = 0; i < 230; i++) { const px = 40 + i * 8.2 + hash(i, 1, 9) * 5, py = hz + 2 + hash(i, 2, 9) * 3; line([[px, py], [px + 1, py - 6 - hash(i, 3, 9) * 4]], 1.5, mixc(p.field, '#8a6420', 0.6), 0.3); } });
      [[452, 1.05], [484, 0.85], [612, 1], [642, 0.8], [1250, 0.9], [1286, 1.1], [1720, 1], [1752, 0.8], [1782, 0.95]].forEach((q, i) => { begin(1020 + i); const h = 74 * q[1]; shape([[q[0], hz - h], [q[0] + 11, hz - h * 0.55], [q[0] + 9, hz - 4], [q[0] - 9, hz - 4], [q[0] - 11, hz - h * 0.55]], '#6f8a74', 2); });
      barn(x, 768, hz - 2, p);
      [[1082, 0.9], [1140, 0.7], [1500, 0.8], [1546, 1]].forEach((q, i) => { begin(1030 + i); blob(q[0], hz - 7 * q[1], 13 * q[1], 9 * q[1], '#dcb764', 1.8); A(0.6, () => line([[q[0] - 7 * q[1], hz - 8 * q[1]], [q[0] + 7 * q[1], hz - 9 * q[1]]], 1.2, '#8a6420', 0.3)); });
      if (s !== 'boss') scarecrow(1404, hz - 2, 0.9, 1040);
      if (s === 'c') [[1180, 1], [1215, 0.9], [1610, 1], [1650, 0.85], [700, 0.8], [1840, 0.9]].forEach((q, i) => sheaf(q[0], hz + 4, q[1] * 0.75, 1050 + i));
      hazeOf(x, p.haze, 0.4);
    },
    near(x, s, p) {
      const lines = layer(() => { for (let k = 0; k < 5; k++) { begin(110 + k); line([[L.x0, 92 + k * 46], [W - 30, 92 + k * 46 + 1]], 1.6, '#3f62a0', 0.5); } }, xx => fadeDown(xx, 170, 300));
      put(x, lines, 0.15);
      beams(x, 960, 20, [[-0.95, 60], [-0.62, 70], [-0.34, 50], [0.3, 60], [0.6, 46], [0.92, 80]], 520, p.sun, 0.42);
      const sh = p.shade, lit = p.lit;
      cloud(1560, 150, 440, 84, 121, { fill: p.cloud, shade: sh, lit });
      cloud(1250, 226, 230, 50, 122, { fill: p.cloud, shade: sh, lit, lw: 2.6 });
      cloud(1820, 238, 150, 38, 123, { fill: p.cloud, shade: sh, lit, lw: 2.4 });
      cloud(500, 172, 260, 56, 126, { fill: p.cloud, shade: sh, lit, lw: 2.6 }); cloud(210, 120, 330, 62, 127, { fill: p.cloud, shade: sh, lit, lw: 2.6 });
      birds([[1380, 112, 0.9], [1412, 100, 0.7], [1440, 118, 0.8], [700, 236, 0.7], [726, 248, 0.6], [1700, 250, 0.6]]);
      if (s === 'b') robes(x);
      if (s === 'elite') ophanim(x, p);
    },
    center(x, s, p) {
      heavenGateBack(x, 960, p);
      ladder(x, s, p);
      heavenGate(x, 960, 24, p, s);
      if (s === 'boss') gabriel(x, p);
    },
    ground(x, s, p) { cloudStrip(x, s === 'boss' ? '#f3eee4' : WHITE, '#b1a690', 3101); },
  };
  function hillPts(y, amp, amp2, seed, f) {
    const pts = [[0, y + 40]]; for (let i = 0; i <= 96; i++) { const px = i * 20; pts.push([px, y - amp * (0.5 + 0.5 * Math.sin(px * f + seed)) - amp2 * (0.5 + 0.5 * Math.sin(px * f * 2.7 + seed * 1.7))]); } pts.push([W, y + 40]); return pts;
  }
  function barn(x, cx, y, p) {
    begin(1060);
    shape([[cx - 46, y], [cx - 46, y - 34], [cx - 52, y - 32], [cx - 26, y - 58], [cx + 26, y - 58], [cx + 52, y - 32], [cx + 46, y - 34], [cx + 46, y]], '#b9654a', 2.6);
    shape([[cx - 14, y], [cx - 14, y - 26], [cx + 14, y - 26], [cx + 14, y]], '#4a3a34', 2.2);
    A(0.7, () => { line([[cx - 14, y - 26], [cx + 14, y]], 1.6, '#c99a7c', 0.3); line([[cx + 14, y - 26], [cx - 14, y]], 1.6, '#c99a7c', 0.3); });
    shape([[cx - 8, y - 46], [cx + 8, y - 46], [cx + 8, y - 36], [cx - 8, y - 36]], '#4a3a34', 1.8);
  }
  function scarecrow(cx, y, k, seed) {
    at(cx, y, 0, k, () => { begin(seed); line([[0, 0], [0, -62]], 3, '#6b5134', 0.4); line([[-22, -46], [22, -48]], 3, '#6b5134', 0.4); shape([[-18, -50], [18, -50], [14, -24], [-14, -24]], '#7b8fb0', 2.2); shape([[-14, -60], [14, -60], [10, -66], [-10, -66]], '#7a5c3a', 2); line([[-20, -60], [20, -60]], 2.4, '#7a5c3a', 0.3); });
  }
  function sheaf(x, y, k, seed) { begin(seed); at(x, y, 0, k, () => { for (let i = -4; i <= 4; i++) line([[i * 2, 0], [i * 5, -56]], 2.2, '#8a6420', 0.5); for (let i = -4; i <= 4; i++) blob(i * 5, -62, 3, 8, '#d6a43a', 1.4); shape([[-10, -30], [10, -30], [10, -24], [-10, -24]], RED, 2); }); }
  function ladder(x, s, p) {
    const xl = 922, xr = 998, y1 = L.ground - 4;
    begin(120);
    A(0.2, () => { x.filter = 'blur(5px)'; shape([[xl - 2, 60], [xr + 20, 60], [xr + 24, y1 + 8], [xl + 2, y1 + 8]], INK, 0); x.filter = 'none'; });
    for (let k = 0; ; k++) { const y = 92 + k * 46; if (y > y1 - 20) break; begin(130 + k); shape([[xl, y - 5], [xr, y - 6], [xr, y + 5], [xl, y + 6]], WOOD, 3); A(0.55, () => line([[xl + 4, y - 2], [xr - 6, y - 3]], 2, '#f2dcae', 0.3)); }
    begin(121); shape([[xl - 10, 40], [xl + 6, 40], [xl + 8, y1], [xl - 9, y1 + 2]], WOOD2, 4);
    begin(122); shape([[xr - 6, 40], [xr + 10, 40], [xr + 9, y1 + 2], [xr - 8, y1]], WOOD2, 4);
    A(0.5, () => { begin(123); line([[xl - 4, 60], [xl - 3, y1 - 6]], 2, '#e8c98f', 0.4); line([[xr - 1, 60], [xr, y1 - 6]], 2, '#e8c98f', 0.4); });
    A(0.7, () => { [520, 556, 590, 640].forEach((y, i) => { begin(140 + i); line([[xl - 8, y], [xl + 6, y]], 1.8, INK, 0.2); }); });
    if (s !== 'boss') { tinyAngel(944, 318, 0.86, true, 146); tinyAngel(978, 456, 0.92, false, 147); tinyAngel(958, 236, 0.74, true, 148); }
    shoes(896, 692, 0.9, '#5c4334', 150); shoes(1032, 694, 0.85, '#3f4a5a', 151); shoes(870, 696, 0.8, '#7a2e22', 152);
  }
  // la porte des cieux (Genèse 28:17) : le haut de l'échelle entre dans un grand nuage éclairé du dedans ; la lumière en tombe le long
  // des barreaux
  function heavenGateBack(x, cx, p) {
    glow(x, cx, 150, 460, p.sun, 0.75);
    beams(x, cx, 176, [[-0.62, 46], [-0.36, 34], [-0.16, 26], [0.16, 26], [0.36, 34], [0.62, 46]], 460, '#fffaf0', 0.5);
    glow(x, cx, 168, 150, '#ffffff', 0.85);
  }
  function heavenGate(x, cx, cy, p, s) {
    cloud(cx - 210, 150, 250, 54, 164, { fill: p.cloud, shade: p.shade, lit: p.lit, lw: 2.6 });
    cloud(cx + 222, 142, 270, 60, 165, { fill: p.cloud, shade: p.shade, lit: p.lit, lw: 2.6 });
    cloud(cx + 6, 178, 330, 96, 163, { fill: p.cloud, shade: 'rgba(255,214,140,0.55)', lit: p.lit });
    // le dessous du grand nuage s'allume là où l'échelle entre
    glow(x, cx, 176, 90, '#fff6d8', 0.9);
  }
  function robes(x) {
    [[1180, 130, 0.5, WHITE], [1660, 186, -0.6, '#ece6d8']].forEach((q, i) => at(q[0], q[1], q[2], 0.75, () => { begin(180 + i); shape([[-20, -40], [20, -40], [34, 40], [10, 34], [0, 44], [-12, 34], [-34, 40]], q[3], 3); line([[-20, -40], [-40, -14]], 3, INK, 0.5); line([[20, -40], [40, -10]], 3, INK, 0.5); }));
  }
  function ophanim(x, p) {
    const lay = layer(() => { const cx = 1470, cy = 170; begin(170); ring(cx, cy, 150, 136, '#f4e6c8', 3); ring(cx, cy, 96, 86, '#f4e6c8', 3); for (let k = 0; k < 14; k++) { const a = k / 14 * TAU; eye(cx + Math.cos(a) * 143, cy + Math.sin(a) * 143, 10, RED, { lw: 0.7 }); } for (let k = 0; k < 8; k++) { const a = k / 8 * TAU + 0.2; begin(171 + k); line([[cx + Math.cos(a) * 86, cy + Math.sin(a) * 86], [cx + Math.cos(a) * 136, cy + Math.sin(a) * 136]], 2.4, INK, 0.4); } });
    put(x, lay, 0.6);
  }
  function gabriel(x, p) {
    const pts = [[790, 104, 22, 0], [1150, 112, 26, 1], [770, 190, 17, 0], [1186, 200, 19, 0], [1110, 268, 14, 2], [826, 262, 15, 0], [1260, 140, 15, 0], [700, 140, 13, 0], [1230, 236, 12, 0], [740, 236, 12, 0]];
    pts.forEach((q, i) => { begin(160 + i); ring(q[0], q[1], q[2] * 1.5, q[2] * 1.18, YELLOW, 2.5); eye(q[0], q[1], q[2], q[3] === 1 ? BLUE : q[3] === 2 ? GREEN : RED); });
  }

  // ---------- II · Le Firmament : on est sous la coupole (Genèse 1:6) ; la voûte est peinte en nuit, des têtes de clous dorées y font
  // les étoiles, il en manque ; derrière, les eaux d'en haut, gardées par des écluses scellées à la cire ; dans le pli, un luminaire sur
  // sa perche (les astres sont des lampes).
  PLACES[2] = {
    tone: '#f1efe6', verse: [1, 6], hz: 300,
    pal(s) {
      const P = {
        a: { vault: ['#15265a', '#22407e', '#5577b6'], floor: ['#b4c8e8', '#9db5de', '#829fd0'], star: '#f4e7c4', haze: '#c9d4e6', grid: '#9fb7e2', lamp: '#fff6d8' },
        b: { vault: ['#183062', '#2a4d8c', '#6187c2'], floor: ['#b6d0ea', '#9ec0e0', '#82aad2'], star: '#f4e7c4', haze: '#cbd8e8', grid: '#a7c0e6', lamp: '#fff6d8' },
        c: { vault: ['#0f1a44', '#1c2f68', '#41609e'], floor: ['#a9b8e0', '#90a2d2', '#7488c0'], star: '#f6ecd0', haze: '#c4cbe0', grid: '#8ea5d6', lamp: '#fff2c4' },
        elite: { vault: ['#1d1640', '#3a2a66', '#6b5a9a'], floor: ['#c4b4e4', '#ab98d6', '#9180c2'], star: '#f3e0b0', haze: '#cfc8e0', grid: '#a99cd6', lamp: '#ffe9c0' },
        boss: { vault: ['#0b1230', '#18275a', '#384f8e'], floor: ['#a2b0d8', '#8898c8', '#6c7eb4'], star: '#f6ecd0', haze: '#c1c8dd', grid: '#7d93c8', lamp: '#fdf3d6' },
      };
      return P[s] || P.a;
    },
    wash(x, s, p) {
      const hz = this.hz;
      skyGround(x, hz, [[0, p.vault[0]], [0.62, p.vault[1]], [1, p.vault[2]]], [[0, p.floor[0]], [0.4, p.floor[1]], [1, p.floor[2]]]);
      // la voûte s'éclaire un peu au ras du bord
      x.fillStyle = grad(x, 0, hz - 90, 0, hz, [[0, rgba(p.haze, 0)], [1, rgba(p.haze, 0.45)]]); x.fillRect(0, hz - 90, W, 90);
    },
    far(x, s, p) {
      const hz = this.hz, vx = 1236, vy = -760;
      // les fuseaux et les cercles de la coupole
      const grid = layer(() => {
        for (let i = -6; i < 17; i++) { const bx = 560 + i * 86; begin(2010 + i); line([[bx, hz], [lerp(bx, vx, 0.18) + (bx - vx) * 0.04, hz - 120], [lerp(bx, vx, 0.34), 0]], 1.6, p.grid, 0.4); }
        [90, 170, 240].forEach((d, i) => { begin(2030 + i); const pts = []; for (let px = 0; px <= W; px += 40) pts.push([px, hz - d - 30 * Math.sin(px / W * Math.PI)]); line(pts, 1.6, p.grid, 0.4); });
      });
      put(x, grid, 0.28);
      // les étoiles : têtes de clous ; il en manque, il reste le trou (et parfois un œil dedans : les Veilleurs)
      const stars = [[640, 118, 5], [700, 214, 4], [760, 150, 6], [836, 236, 4], [1060, 110, 6], [1114, 200, 4], [1170, 142, 5], [1236, 232, 4], [1300, 96, 6], [1352, 176, 5], [1430, 118, 4], [1484, 230, 6], [1540, 158, 4], [1606, 96, 5], [1660, 206, 5], [1716, 140, 4], [1780, 236, 5], [1836, 112, 6], [1870, 190, 4], [1010, 250, 4], [600, 260, 4], [430, 110, 6], [478, 196, 4], [540, 142, 5], [452, 262, 4], [250, 110, 5], [120, 150, 4]];
      stars.forEach((q, i) => {
        if (i % 6 === 4) { begin(2050 + i); dot(q[0], q[1], q[2] + 0.5, '#0a1028'); A(0.5, () => line([[q[0] - 7, q[1] + 6], [q[0] + 8, q[1] - 5]], 1.2, p.grid, 0.2)); if (s === 'a') eye(q[0], q[1], q[2] + 3, YELLOW, { lw: 0.6, lx: -0.4, ly: 0.5 }); return; }
        nailStar(x, q[0], q[1], q[2], i % 3 ? p.star : YELLOW, 2050 + i);
        if (i % 4 === 1) { A(0.85, () => CN.spark(q[0], q[1], q[2] * 3.2, '#fff4cc', 0.3)); }
      });
      // les écluses des eaux d'en haut
      sluice(x, 1560, 150, 44, false, 2080, true); if (s !== 'b') sluice(x, 740, 126, 28, false, 2084);
      // le bord de la coupole : un rail d'or et ses rivets
      begin(2090); shape([[40, hz - 10], [W - 26, hz - 12], [W - 26, hz + 4], [40, hz + 6]], '#d9b257', 3);
      A(0.8, () => { for (let px = 70; px < W - 30; px += 46) dot(px, hz - 3, 2.6, '#7a5a20'); });
      if (s === 'c') [[1180, 0.9], [1440, 1], [1700, 0.85], [700, 0.8]].forEach((q, i) => lampPost(x, q[0], hz - 4, q[1] * 0.55, p, 2100 + i, true));
      hazeOf(x, p.haze, 0.08);
    },
    near(x, s, p) {
      if (s === 'c') [[1180, 0.9, 2.7], [1440, 1, -2.8], [1700, 0.85, 2.9], [700, 0.8, -2.6]].forEach(q => beams(x, q[0], 296 - 520 * q[1] * 0.55, [[q[2], 34]], 420, '#fff3d0', 0.4));
    },
    center(x, s, p) {
      if (s === 'b') return waterfall(x, p);
      if (s === 'elite') return hangedStar(x, p);
      if (s === 'boss') return moonPole(x, p);
      lampPost(x, 960, L.ground - 6, 1, p, 2120);
    },
    ground(x, s, p) { cloudStrip(x, '#f3f5f8', '#9aa6bd', 3201); },
  };
  // un luminaire : une perche, un globe de lumière, son cône sur le sol
  function lampPost(x, cx, y, k, p, seed, beamUp) {
    const top = y - 520 * k, r = 30 * k;
    if (!beamUp) { x.save(); x.globalCompositeOperation = 'screen'; x.filter = 'blur(8px)'; x.fillStyle = grad(x, 0, top, 0, y, [[0, rgba(p.lamp, 0.7)], [1, rgba(p.lamp, 0.05)]]); x.beginPath(); x.moveTo(cx - r * 0.6, top + r); x.lineTo(cx + r * 0.6, top + r); x.lineTo(cx + 130 * k, y); x.lineTo(cx - 130 * k, y); x.closePath(); x.fill(); x.restore(); }
    glow(x, cx, top, r * 6, p.lamp, 0.6);
    if (!beamUp) { x.save(); x.globalCompositeOperation = 'screen'; x.translate(cx, y - 4); x.scale(1, 0.22); x.fillStyle = radial(x, 0, 0, 0, 190 * k, [[0, rgba(p.lamp, 0.7)], [1, rgba(p.lamp, 0)]]); x.fillRect(-190 * k, -190 * k, 380 * k, 380 * k); x.restore(); }
    begin(seed); shape([[cx - 5 * k, y], [cx - 4 * k, top + r], [cx + 4 * k, top + r], [cx + 5 * k, y]], '#4d5566', 3 * Math.max(0.6, k));
    begin(seed + 1); shape([[cx - 18 * k, y], [cx + 18 * k, y], [cx + 12 * k, y - 12 * k], [cx - 12 * k, y - 12 * k]], '#4d5566', 3 * Math.max(0.6, k));
    begin(seed + 2); disc(cx, top, r, p.lamp, 3 * Math.max(0.6, k));
    A(0.5, () => { begin(seed + 3); blob(cx - r * 0.3, top - r * 0.3, r * 0.3, r * 0.22, '#ffffff', 0); });
    begin(seed + 4); shape([[cx - r * 0.5, top + r * 0.9], [cx + r * 0.5, top + r * 0.9], [cx + r * 0.4, top + r * 1.25], [cx - r * 0.4, top + r * 1.25]], '#4d5566', 2.4 * Math.max(0.6, k));
  }
  // L'Écluse : la grande écluse du pli est ouverte, les eaux d'en haut tombent en un filet jusqu'au sol
  function waterfall(x, p) {
    const cx = 960;
    x.save(); x.globalAlpha = 0.85; x.fillStyle = grad(x, 0, 150, 0, L.ground, [[0, '#7fa8de'], [1, 'rgba(160,196,236,0.5)']]); begin(2140); wpath([[cx - 13, 150], [cx + 13, 150], [cx + 16, L.ground - 8], [cx - 16, L.ground - 8]], true); x.fill(); x.restore();
    A(0.8, () => { for (let k = 0; k < 9; k++) { begin(2141 + k); const y = 180 + k * 56; line([[cx - 6 + (k % 2) * 6, y], [cx - 6 + (k % 2) * 6, y + 30]], 2, '#e2efff', 0.3); } });
    begin(2152); [[-30, 0.9], [26, 1], [-12, 0.7], [40, 0.6]].forEach((q, i) => { begin(2153 + i); at(cx + q[0], L.ground - 16 - i * 4, 0, q[1], () => shape([[0, -10], [6, 2], [0, 8], [-6, 2]], '#bcd0ea', 2)); });
    sluice(x, cx, 118, 46, true, 2160);
  }
  // Le Pendu : une étoile décrochée, pendue tête en bas par une branche à une corde de la voûte
  function hangedStar(x, p) {
    const cx = 960;
    begin(2170); line([[cx, 40], [cx + 2, 250]], 2.6, '#c9b48a', 0.4);
    glow(x, cx, 300, 200, '#ffe9b0', 0.6);
    at(cx, 300, Math.PI, 1, () => { begin(2171); const pts = []; for (let k = 0; k < 10; k++) { const a = -Math.PI / 2 + k / 10 * TAU, r = k % 2 ? 22 : 54; pts.push([Math.cos(a) * r, Math.sin(a) * r]); } shape(pts, YELLOW, 3.5); A(0.6, () => blob(-10, -12, 8, 6, '#fff1c0', 0)); });
    begin(2172); line([[cx - 5, 246], [cx + 6, 252]], 3, '#8a6a3a', 0.3);
  }
  // La Lune : un disque pâle au bout d'une perche, un œil fermé, sa lumière froide
  function moonPole(x, p) {
    const cx = 960, cy = 196;
    glow(x, cx, cy, 380, '#e8eeff', 0.7);
    begin(2180); shape([[cx - 6, L.ground - 4], [cx - 5, cy + 60], [cx + 5, cy + 60], [cx + 6, L.ground - 4]], '#4d5566', 3.5);
    begin(2181); shape([[cx - 22, L.ground - 4], [cx + 22, L.ground - 4], [cx + 14, L.ground - 18], [cx - 14, L.ground - 18]], '#4d5566', 3);
    begin(2182); disc(cx, cy, 84, '#f2efe4', 4);
    A(0.55, () => { [[-30, -24, 14], [26, 30, 10], [34, -36, 7], [-16, 40, 8]].forEach((q, i) => { begin(2183 + i); blob(cx + q[0], cy + q[1], q[2], q[2] * 0.8, '#d9d3c2', 1.6); }); });
    eye(cx - 4, cy + 2, 26, BLUE, { open: 0.05, lashes: 1 });
  }

  // ---------- III · Le Jardin : trop bien tenu ; le seul ciel vert ; une haie au cordeau, des arbres ronds tous pareils ; les branches
  // entrent par le haut de la page, leurs fruits sont des yeux (Genèse 3:7) ; dans le pli, l'épée de feu qui tourne (Genèse 3:24).
  PLACES[3] = {
    tone: '#f6f2dc', verse: [3, 24], hz: 314,
    pal(s) {
      const P = {
        a: { sky: ['#bcd9c0', '#d9e9cf', '#eef0d4'], haze: '#e8efd2', hedge: '#4f7d55', tree: '#7ea870', ground: ['#e4ecc8', '#d3e2b4', '#c0d6a2'], leaf: '#3f6e48', leaf2: '#5f9160', glow: '#ffd8a0' },
        b: { sky: ['#c6dcc0', '#e6ebcc', '#f4ecc9'], haze: '#eeedcf', hedge: '#557f52', tree: '#86ab6c', ground: ['#e8edc6', '#d8e2b0', '#c4d69c'], leaf: '#46704a', leaf2: '#6a9a5c', glow: '#ffd8a0' },
        c: { sky: ['#b3d3c4', '#d3e6d6', '#e9efdb'], haze: '#e3eedb', hedge: '#4a7655', tree: '#77a37a', ground: ['#e2ebce', '#cfe0b8', '#bad3a6'], leaf: '#3c6a4c', leaf2: '#5a8c66', glow: '#ffd8a0' },
        elite: { sky: ['#c99a9a', '#e6c2a6', '#f2dcb4'], haze: '#ecd5b6', hedge: '#4c6a4c', tree: '#7f9a68', ground: ['#eae2c0', '#dbd9aa', '#c8cc96'], leaf: '#3f5e40', leaf2: '#5e8253', glow: '#ffb890' },
        boss: { sky: ['#9a7a72', '#cfa07c', '#ecc890'], haze: '#e2c79c', hedge: '#44603f', tree: '#76905e', ground: ['#e6deb8', '#d4d2a0', '#c0c38c'], leaf: '#37543a', leaf2: '#567a4c', glow: '#ffb070' },
      };
      return P[s] || P.a;
    },
    wash(x, s, p) {
      const hz = this.hz;
      skyGround(x, hz, [[0, p.sky[0]], [0.6, p.sky[1]], [1, p.sky[2]]], [[0, p.ground[0]], [0.4, p.ground[1]], [1, p.ground[2]]], 1.4);
      x.fillStyle = grad(x, 0, hz - 50, 0, hz + 24, [[0, rgba(p.haze, 0)], [0.75, rgba(p.haze, 0.75)], [1, rgba(p.haze, 0)]]); x.fillRect(0, hz - 50, W, 74);
      x.save(); x.globalAlpha = 0.12; for (let k = 0; k < 6; k++) { x.fillStyle = k % 2 ? '#ffffff' : 'rgba(0,0,0,0)'; const y0 = hz + 8 + k * k * 9, y1 = hz + 8 + (k + 1) * (k + 1) * 9; x.fillRect(0, y0, W, y1 - y0); } x.restore();
    },
    far(x, s, p) {
      const hz = this.hz;
      for (let i = -6; i < 15; i++) { const tx = 620 + i * 92; if (tx > 1880) break; begin(3020 + i); line([[tx, hz - 20], [tx, hz - 52]], 4, '#5a4a36', 0.3); blob(tx, hz - 74, 28, 28, p.tree, 2.6); A(0.35, () => blob(tx - 9, hz - 84, 10, 8, '#d9ecc4', 0)); }
      begin(3010); shape([[40, hz + 2], [40, hz - 26], [W - 26, hz - 28], [W - 26, hz + 2]], p.hedge, 2.6);
      A(0.4, () => { for (let i = 0; i < 60; i++) { const px = 60 + i * 30; begin(3011 + i); line([[px, hz - 22], [px + 8, hz - 8]], 1.4, '#2f4f36', 0.3); } });
      if (s === 'b') [[760, 0], [1240, 1], [1612, 0]].forEach((q, i) => { begin(3040 + i); at(q[0], hz - 4, q[1] ? 0.12 : -0.1, 0.9, () => { line([[-10, 0], [-2, -92]], 2.4, '#6b5134', 0.4); line([[10, 0], [6, -92]], 2.4, '#6b5134', 0.4); for (let k = 1; k < 7; k++) line([[-10 + k * 1.2, -k * 13], [10 - k * 0.6, -k * 13]], 1.8, '#6b5134', 0.3); }); });
      if (s === 'c') for (let i = -8; i < 18; i++) { const px = 620 + i * 72; begin(3050 + i); line([[px, hz + 14], [px, hz - 6]], 2, '#6b5134', 0.3); shape(rect(px - 9, hz - 18, px + 9, hz - 6), WHITE, 1.6); }
      if (s === 'boss') bellJar(x, 742, hz - 4, 0.95);
      hazeOf(x, p.haze, 0.36);
    },
    near(x, s, p) {
      canopy(x, [[1010, -40], [1050, 120], [1150, 156], [1290, 142], [1410, 172], [1540, 146], [1680, 168], [1800, 136], [1900, 156], [1960, -40]], 3300, p);
      canopy(x, [[L.x0 - 20, -40], [L.x0 - 10, 96], [190, 122], [330, 104], [470, 128], [660, 132], [760, 118], [850, 144], [892, 92], [905, -40]], 3301, p);
      [[1130, 200, 0, 0], [1282, 206, 0, 1], [1416, 224, 1, 0], [1530, 198, 0, 0], [1660, 220, 2, 0], [1786, 190, 0, 1], [1870, 210, 0, 0], [700, 176, 0, 0], [804, 190, 0, 0], [560, 182, 0, 1], [440, 172, 1, 0]].forEach((q, i) => fruit(q[0], q[1], q[2], q[3], 330 + i));
      if (s === 'elite') figLeaves(x);
    },
    center(x, s, p) { sword(x, s, p); },
    ground(x, s, p) { lawn(x, s, p); },
  };
  function canopy(x, pts, seed, p) {
    const lay = layer(xx => {
      const path = []; for (let i = 0; i < pts.length - 1; i++) { const a = pts[i], b = pts[i + 1]; const n = Math.max(1, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 34)); for (let k = 0; k < n; k++) { const t = k / n, px = lerp(a[0], b[0], t), py = lerp(a[1], b[1], t); path.push([px, py]); if (a[1] > 0 && b[1] > 0) path.push([px + (b[0] - a[0]) / n / 2, py + (b[1] - a[1]) / n / 2 + 14 + hash(seed, i * 10 + k, 1) * 8]); } }
      path.push(pts[pts.length - 1]);
      begin(seed); shape(path, p.leaf, 4);
      for (let i = 0; i < path.length; i += 2) { const q = path[i]; if (q[1] < 10) continue; begin(seed + 100 + i); at(q[0], q[1] - 10, (hash(seed, i, 4) - 0.5) * 2.4, 1, () => shape([[0, 0], [14, -9], [30, -2], [14, 9]], p.leaf2, 2.2)); }
      xx.save(); begin(seed); wpath(path, true); xx.clip(); xx.fillStyle = grad(xx, 0, 40, 0, 180, [[0, 'rgba(10,30,20,0.25)'], [1, 'rgba(10,30,20,0)']]); xx.fillRect(0, 0, W, 200); xx.restore();
    });
    put(x, lay);
  }
  function fruit(cx, cy, tied, blue, seed) {
    begin(seed);
    if (tied === 1) line([[cx + 26, cy - 90], [cx + 4, cy - 26]], 1.8, RED, 0.6);
    else line([[cx, cy - 19], [cx + 2, cy - 48]], 2.5, INK, 0.3);
    A(0.22, () => dot(cx + 4, cy + 6, 20, '#000'));
    blob(cx, cy, 19, 19, tied === 2 ? '#c96a4a' : '#d9573f', 3);
    A(0.5, () => blob(cx - 7, cy - 7, 5, 4, '#f3a08a', 0));
    eye(cx, cy + 1, 12, blue ? BLUE : '#b8892b', { lw: 0.8, open: tied === 2 ? 0.05 : 1 });
  }
  function figLeaves(x) { [[1190, 262, 0.3], [1460, 252, -0.4], [1700, 270, 0.9], [760, 240, 0.5]].forEach((q, i) => at(q[0], q[1], q[2], 1.2, () => { begin(360 + i); shape([[0, -14], [10, -8], [16, 4], [6, 6], [0, 14], [-6, 6], [-16, 4], [-10, -8]], '#5f8f55', 2); })); }
  function bellJar(x, cx, y, k) {
    at(cx, y, 0, k, () => { begin(390); shape([[-30, 0], [-26, -22], [-14, -30], [14, -30], [26, -22], [30, 0]], '#8a6a44', 2.6); A(0.7, () => { for (let r = 6; r < 24; r += 6) shape(ell(0, -30, r, r * 0.28, 16), null, 1.2, true, '#5a4630'); }); begin(391); shape([[-40, 2], [-40, -60], [-30, -86], [0, -96], [30, -86], [40, -60], [40, 2]], 'rgba(220,240,240,0.35)', 2.4); A(0.7, () => line([[-26, -70], [-30, -20]], 3, '#ffffff', 0.4)); blob(0, -100, 8, 6, 'rgba(220,240,240,0.5)', 2); });
  }
  function sword(x, s, p) {
    const cx = 960, y0 = 160, y1 = 520;
    glow(x, cx, (y0 + y1) / 2, 300, p.glow, 0.55);
    glow(x, cx, (y0 + y1) / 2, 160, '#fff0c8', 0.5);
    A(0.55, () => { [[0.2, 1], [3.4, 0.8]].forEach((q, i) => { begin(376 + i); line(ell(cx, 330, 92, 22, 16, q[0], q[0] + 1.9), 2.4, '#c7672f', 0.4); }); });
    begin(371); shape([[cx - 7, y0 - 50], [cx + 7, y0 - 50], [cx + 7, y0], [cx - 7, y0]], '#6b5a3c', 3);
    begin(372); blob(cx, y0 - 58, 11, 11, YELLOW, 3);
    begin(373); shape([[cx - 50, y0], [cx + 50, y0], [cx + 42, y0 + 15], [cx - 42, y0 + 15]], YELLOW, 3.5);
    for (let k = 0; k < 7; k++) { const y = y0 + 38 + k * 46; [-1, 1].forEach(sd => { begin(380 + k * 2 + (sd > 0 ? 1 : 0)); const w = 28 + (k % 2) * 10 - k * 1.5; shape([[cx + sd * 8, y - 18], [cx + sd * (w + 6), y - 4], [cx + sd * (w - 2), y + 6], [cx + sd * (w + 12), y + 22], [cx + sd * 8, y + 26]], k % 2 ? YELLOW : '#e2682f', 2.4); }); }
    begin(374); shape([[cx - 9, y0 + 15], [cx + 9, y0 + 15], [cx + 7, y1 - 30], [cx, y1], [cx - 7, y1 - 30]], '#efe9dc', 3.5);
    A(0.6, () => { begin(375); line([[cx - 2, y0 + 24], [cx - 1, y1 - 34]], 2, '#ffffff', 0.3); });
  }
  function lawn(x, s, p) {
    const x0 = 986, x1 = L.x1, y0 = 632, y1 = L.ground;
    band(x, bandPts(x0, x1, y0, y1, 8, 3, 3, 3301), '#8fb27f');
    x.save(); begin(3301); wpath(bandPts(x0, x1, y0, y1, 8, 3, 3, 3301), true, 0); x.clip(); x.globalAlpha = 0.28; for (let k = 0; k < 10; k++) { x.fillStyle = k % 2 ? '#d2e8bd' : 'rgba(0,0,0,0)'; x.fillRect(x0 + k * 92, y0 - 10, 92, y1 - y0 + 20); } x.restore();
    A(0.75, () => { for (let i = 0; i < 64; i++) { const px = x0 + 12 + i * 14.2, py = y0 + 1; begin(3310 + i); line([[px, py + 5], [px + 1, py - 6]], 1.6, '#2f5a3a', 0.3); } });
  }

  // ---------- IV · La Mer de Verre : presque plus de décor (Apocalypse 4:6) ; un ciel de nacre, une mer de verre jusqu'à l'horizon ;
  // un soleil bas posé sur l'horizon, dans le pli, et sa colonne de reflets ; des harpes sans cordes, des Deltas posés comme des mouettes.
  PLACES[4] = {
    tone: '#f3f4ee', verse: [4, 6], hz: 302,
    pal(s) {
      const P = {
        a: { sky: ['#a6c2d6', '#d4e1e6', '#f5dcc4'], sea: ['#e6f0ee', '#cce4e2', '#aad3d1'], sun: '#fff2de', haze: '#eef0ea', line: '#4f8088', streak: '#ffffff', harp: '#e0ac35' },
        b: { sky: ['#b4c4cf', '#e5dfcb', '#f3d4a2'], sea: ['#eeebdd', '#d9e3d2', '#bcd7c9'], sun: '#ffedcc', haze: '#f0e9d8', line: '#6e8c86', streak: '#fffaf0', harp: '#e6b23a' },
        c: { sky: ['#a47d86', '#dbb1a3', '#f1ceb0'], sea: ['#f0e3dc', '#e3cbc2', '#d3b2a7'], sun: '#ffdcbe', haze: '#efdccc', line: '#8a6a62', streak: '#fff3ea', harp: '#d99a3a' },
        elite: { sky: ['#7a8f9e', '#adbec4', '#d8e0dc'], sea: ['#dfe9e9', '#c0d7d9', '#9fc3c8'], sun: '#f2f4f0', haze: '#dbe3e2', line: '#4c7279', streak: '#ffffff', harp: '#c9a24a' },
        boss: { sky: ['#d6c6ae', '#eee1cb', '#faefdc'], sea: ['#f4f2ea', '#e0eae5', '#c4dcd8'], sun: '#fffaf0', haze: '#f6efe2', line: '#86866e', streak: '#ffffff', harp: '#e0ac35' },
      };
      return P[s] || P.a;
    },
    wash(x, s, p) {
      const hz = this.hz;
      skyGround(x, hz, [[0, p.sky[0]], [0.58, p.sky[1]], [1, p.sky[2]]], [[0, p.sea[0]], [0.28, p.sea[1]], [1, p.sea[2]]], 2.2);
      glow(x, 966, hz - 8, 560, p.sun, 0.75);
      glow(x, 966, hz - 6, 200, '#ffd99a', 0.55);
      // la colonne de reflets du soleil, dans le pli
      x.save(); x.globalCompositeOperation = 'screen'; x.filter = 'blur(12px)'; x.fillStyle = grad(x, 0, hz, 0, L.ground, [[0, rgba(p.sun, 0.95)], [1, rgba(p.sun, 0.15)]]); x.beginPath(); x.moveTo(930, hz); x.lineTo(1002, hz); x.lineTo(1040, L.ground); x.lineTo(892, L.ground); x.closePath(); x.fill(); x.restore();
      // le ciel se reflète dans le verre : une bande plus claire sous l'horizon
      x.fillStyle = grad(x, 0, hz, 0, hz + 90, [[0, rgba(p.sky[2], 0.85)], [1, rgba(p.sky[2], 0)]]); x.fillRect(0, hz, W, 90);
      x.save(); x.globalAlpha = 0.55; for (let k = 0; k < 34; k++) { const t = hash(k, 1, 404), y = hz + 6 + t * t * 320, px = 60 + hash(k, 2, 404) * 1760, w = 60 + hash(k, 3, 404) * 220 * (0.4 + t); x.fillStyle = p.streak; x.fillRect(px, y, w, 2 + t * 2.4); } x.restore();
    },
    far(x, s, p) {
      const hz = this.hz;
      [[1300, 112, 320], [1720, 150, 240], [480, 120, 260], [780, 128, 220], [1100, 176, 160]].forEach((q, i) => { begin(4100 + i); A(0.85, () => { line([[q[0] - q[2] / 2, q[1]], [q[0] + q[2] / 2, q[1] - 2]], 3.2, '#ffffff', 0.6); line([[q[0] - q[2] / 3, q[1] + 10], [q[0] + q[2] / 2.4, q[1] + 9]], 2.2, '#ffffff', 0.6); }); });
      // le soleil bas, posé sur l'horizon dans le pli
      x.save(); x.beginPath(); x.rect(0, 0, W, hz); x.clip(); begin(4001); x.fillStyle = radial(x, 966, hz, 0, 64, [[0, '#fffaf0'], [0.55, mixc(p.sun, '#f6c86e', 0.35)], [1, mixc(p.sun, '#eea85a', 0.55)]]); wpath(ell(966, hz + 4, 60, 60, 40), true, 0.8); x.fill(); x.lineWidth = 2.6; x.strokeStyle = INK; x.stroke(); x.restore();
      begin(4002); line([[44, hz], [800, hz - 1], [1300, hz + 1], [W - 30, hz]], 2.4, p.line, 0.6);
      A(0.95, () => { for (let k = 0; k < 10; k++) { const y = hz + 12 + k * k * 4.4, w = 54 - k * 3 + hash(k, 1, 4) * 18; begin(4010 + k); line([[966 - w / 2, y], [966 + w / 2, y]], 2.6, '#ffffff', 0.4); } });
      const harps = s === 'b' ? [[1160, 1.9], [1440, 1.5], [1730, 1.75], [700, 1.4], [500, 1.6]] : [[1160, 1.35], [1440, 1.05], [1730, 1.25], [720, 0.9], [500, 1.15]];
      harps.forEach((q, i) => harp(x, q[0], hz, q[1], 4020 + i, p.harp));
      [[1260, 0.9], [1296, 0.75], [1580, 0.85], [1848, 0.7], [610, 0.6], [440, 0.7], [1050, 0.6], [820, 0.7]].forEach((q, i) => delta(q[0], hz - 2, q[1], false, 4030 + i));
      // Les Braises : le feu sous le verre affleure à l'horizon, une lueur basse et de petites flammes debout
      if (s === 'c') {
        x.save(); x.globalCompositeOperation = 'multiply'; x.fillStyle = grad(x, 0, hz - 10, 0, hz + 26, [[0, 'rgba(255,170,120,0)'], [0.45, 'rgba(250,150,100,0.5)'], [1, 'rgba(255,170,120,0)']]); x.fillRect(0, hz - 10, W, 36); x.restore();
        for (let i = 0; i < 11; i++) { const px = 420 + hash(i, 1, 46) * 1440; if (Math.abs(px - 966) < 70) continue; flame(x, px, hz + 3, 9 + hash(i, 2, 46) * 7, 4060 + i, 0.9); }
      }
      hazeOf(x, p.haze, 0.16);
    },
    near(x, s, p) {
      [[1500, 112, 0.8], [1560, 140, 0.6], [1190, 170, 0.7], [840, 222, 0.55]].forEach((q, i) => delta(q[0], q[1], q[2], true, 4110 + i));
      if (s === 'boss') seraph(x, p);
    },
    center(x, s, p) { if (s === 'elite') vigie(x, p); },
    ground(x, s, p) { glass(x, s, p); },
  };
  // une aile de plumes, en éventail depuis l'épaule : n plumes longues, de la plus haute à la plus basse
  function wing(cx, cy, len, a0, a1, sd, col, seed, n) {
    n = n || 7;
    for (let f = n - 1; f >= 0; f--) {
      const t = f / (n - 1), a = lerp(a0, a1, t), l = len * (1 - 0.42 * t), w = 15 + 4 * (1 - t);
      at(cx, cy, sd > 0 ? a : Math.PI - a, 1, () => { begin(seed + f); shape([[0, 0], [l * 0.25, -w * 0.9], [l * 0.75, -w * 0.7], [l, 0], [l * 0.75, w * 0.55], [l * 0.25, w * 0.7]], f % 2 ? col : mixc(col, '#d9cbb0', 0.35), 2.2); A(0.4, () => line([[l * 0.08, 0], [l * 0.85, 0]], 1.4, '#9a8a6a', 0.3)); });
    }
  }
  // Le Séraphin : six ailes (Ésaïe 6:2) : deux lui couvrent la face, deux les pieds, deux volent ; on ne voit qu'un œil entre les plumes
  function seraph(x, p) {
    const lay = layer(() => {
      const cx = 1440, cy = 150;
      glow(G.ctx, cx, cy, 300, '#fff4dc', 0.8);
      [-1, 1].forEach(sd => { wing(cx + sd * 26, cy - 10, 300, -0.95, -0.15, sd, '#fbf5e6', 4300 + (sd > 0 ? 0 : 20), 8); });
      [-1, 1].forEach(sd => { wing(cx + sd * 20, cy + 26, 170, 0.35, 1.15, sd, '#f3ead6', 4340 + (sd > 0 ? 0 : 20), 6); });
      begin(4380); disc(cx, cy, 34, '#fbf6ea', 3);
      [-1, 1].forEach(sd => { wing(cx + sd * 4, cy - 34, 74, 1.2, 1.9, sd, '#efe4cc', 4390 + (sd > 0 ? 0 : 10), 5); });
      eye(cx, cy + 6, 13, RED, { lx: -0.6, ly: 0.4 });
    });
    put(x, lay, 0.92);
  }
  function vigie(x, p) {
    const cx = 960;
    begin(4200); shape([[cx - 6, L.ground - 4], [cx - 5, 150], [cx + 5, 150], [cx + 6, L.ground - 4]], '#7a5c3a', 3.5);
    begin(4201); line([[cx - 70, 300], [cx + 70, 296]], 4, '#7a5c3a', 0.4);
    begin(4202); shape([[cx - 46, 150], [cx + 46, 150], [cx + 38, 196], [cx - 38, 196]], '#9c7a50', 3.5);
    A(0.5, () => { for (let k = 1; k < 5; k++) line([[cx - 46 + k * 18, 152], [cx - 40 + k * 16, 194]], 1.6, INK, 0.3); });
    eye(cx, 128, 26, RED, { lx: -0.9, ly: 0.4 });
    begin(4203); line([[cx, 150], [cx - 64, L.ground - 6]], 1.6, '#7a5c3a', 0.5); line([[cx, 150], [cx + 64, L.ground - 6]], 1.6, '#7a5c3a', 0.5);
  }
  function glass(x, s, p) {
    const x0 = 986, x1 = L.x1, y0 = 634, y1 = L.ground;
    band(x, [[x0, y0 + 4], [x1, y0 - 2], [x1, y1 + 2], [x0, y1]], '#cfe7e4');
    // « une mer de verre mêlée de feu » (Apocalypse 15:2) : de petites flammes prises sous le verre, à demi couvertes par les reflets
    const emb = s === 'c' ? 9 : 5;
    for (let i = 0; i < emb; i++) { const px = x0 + 50 + hash(i, 1, 44) * (x1 - x0 - 100), py = y0 + 40 + hash(i, 2, 44) * 20; flame(x, px, py, 12 + hash(i, 3, 44) * 8, 3440 + i, 0.55); }
    A(0.85, () => { for (let i = 0; i < 9; i++) { const px = x0 + 40 + i * 92 + hash(i, 1, 4) * 40, py = y0 + 14 + hash(i, 2, 4) * 30; begin(3410 + i); line([[px, py], [Math.min(x1 - 14, px + 50 + hash(i, 3, 4) * 50), py - 1]], 2.6, '#ffffff', 0.4); } });
    A(0.55, () => { for (let g = 0; g < 3; g++) { const bx = 1460 + g * 34; begin(3420 + g); for (let k = 0; k < 4; k++) line([[bx + k * 6, y1 - 24], [bx + k * 6 + 1, y1 - 8]], 1.6, '#3f6f7a', 0.3); if (g < 2) line([[bx - 3, y1 - 12], [bx + 23, y1 - 20]], 1.6, '#3f6f7a', 0.3); } });
  }

  // ---------- V · La Cité aux Douze Portes (la Douane du Paradis) : or pâle sur papier presque blanc ; la muraille et ses douze portes,
  // chacune d'une seule perle, toutes ouvertes et gardées par un ange (un œil fermé) ; au pied, les douze fondements de pierres de couleur,
  // ce qui reste de l'arc (Apocalypse 21:12-21) ; dans le pli, la clé qui ne tourne pas pour des pattes.
  PLACES[5] = {
    tone: '#fbf4e2', verse: [21, 12], hz: 264,
    pal(s) {
      const P = {
        a: { sky: ['#ead8a8', '#f4e8c6', '#fbf2dc'], wall: '#f2e2b0', wall2: '#e2c98a', pearl: '#fbf6ea', light: '#ffe7a0', ground: ['#f8e6c0', '#f3d6a4', '#ebc284'], haze: '#f8eed2' },
        b: { sky: ['#e2d6b4', '#efe6cc', '#f8f0dc'], wall: '#efe0b6', wall2: '#dcc690', pearl: '#faf6ec', light: '#ffeab0', ground: ['#f6eed4', '#eee1bc', '#e5d3a0'], haze: '#f4ecd4' },
        c: { sky: ['#e8d6b0', '#f2e6ca', '#faf2e0'], wall: '#f0dfb2', wall2: '#dfc58e', pearl: '#faf5ea', light: '#ffe4a8', ground: ['#f7edd2', '#efe0ba', '#e6d29e'], haze: '#f6ecd4' },
        elite: { sky: ['#d9c094', '#ead8b0', '#f6ead0'], wall: '#ead6a0', wall2: '#d4b878', pearl: '#f8f2e4', light: '#ffdc90', ground: ['#f4e8c8', '#ebd9ac', '#e0c88e'], haze: '#f1e4c4' },
        boss: { sky: ['#c9a678', '#e2c79a', '#f2e2c0'], wall: '#e6cf98', wall2: '#cfae6e', pearl: '#f6efe0', light: '#ffd27a', ground: ['#f2e4c2', '#e8d3a2', '#dcc184'], haze: '#ecdcb8' },
      };
      return P[s] || P.a;
    },
    wash(x, s, p) {
      const hz = this.hz;
      skyGround(x, hz, [[0, p.sky[0]], [0.6, p.sky[1]], [1, p.sky[2]]], [[0, p.ground[0]], [0.4, p.ground[1]], [1, p.ground[2]]], 1.7);
      // la place est d'or pur, comme du verre : les portes s'y reflètent
      x.save(); x.globalAlpha = 0.35; for (let i = -5; i < 12; i++) { const gx2 = 640 + i * 109; x.fillStyle = grad(x, 0, hz, 0, hz + 120, [[0, rgba(p.light, 0.9)], [1, rgba(p.light, 0)]]); x.fillRect(gx2 - 18, hz, 36, 120); } x.restore();
    },
    far(x, s, p) {
      const hz = this.hz, top = hz - 116;
      if (s === 'c') [[1180, 0.8], [1330, 1], [1660, 0.9], [1820, 0.75], [760, 0.8], [520, 0.95]].forEach((q, i) => paperStack(x, q[0], top - 2, q[1], 5070 + i));
      // la muraille (créneaux), puis les douze portes
      begin(5001); const wallPts = [[14, hz], [14, top]]; for (let px = 14; px < W - 30; px += 36) { wallPts.push([px, top], [px, top - 12], [px + 20, top - 12], [px + 20, top]); } wallPts.push([W - 27, top], [W - 27, hz]);
      shape(wallPts, p.wall, 3);
      A(0.35, () => { for (let r = 1; r < 5; r++) { begin(5002 + r); line([[14, top + r * 23], [W - 34, top + r * 23 + 1]], 1.4, '#9a7a2e', 0.4); } });
      for (let i = -5; i < 12; i++) gate(x, 640 + i * 109, hz - 16, p, 5010 + (i + 12) % 12);
      // les douze fondements : une bande de pierres de couleur au pied de la muraille
      const stones = ['#5f8f6a', '#3f62a0', '#8fa3b8', '#3f8a5a', '#c96a4a', '#b8402e', '#c8c060', '#6fb0a8', '#e0ac35', '#8fc07a', '#d98a4a', '#8a5aa0'];
      for (let i = -16; i < 36; i++) { const x0 = 590 + i * 36.6; begin(5046 + i); shape(rect(x0, hz - 16, x0 + 36.6, hz), stones[(i + 24) % 12], 2); }
      hazeOf(x, p.haze, 0.12);
    },
    near(x, s, p) {},
    center(x, s, p) {
      if (s === 'boss') return justiceScale(x, p);
      if (s === 'elite') return pillars(x, p);
      if (s === 'b') return bigSilo(x, p);
      if (s === 'c') return ledgerTower(x, p);
      key(x, s, p);
    },
    ground(x, s, p) { tiles(x, p); },
  };
  // une porte d'une seule perle, ouverte, toute allumée ; au-dessus, l'ange qui la garde : un œil fermé
  function gate(x, cx, base, p, seed) {
    const hw = 26, ht = 84;
    glow(x, cx, base - ht * 0.45, 70, p.light, 0.5);
    begin(seed);
    const arch = [[cx - hw - 9, base], [cx - hw - 9, base - ht + hw], [cx - hw * 0.72 - 6, base - ht + hw * 0.25 - 6], [cx, base - ht - 12], [cx + hw * 0.72 + 6, base - ht + hw * 0.25 - 6], [cx + hw + 9, base - ht + hw], [cx + hw + 9, base]];
    shape(arch, p.pearl, 3);
    A(0.5, () => { begin(seed + 1); line([[cx - hw - 3, base - 6], [cx - hw - 3, base - ht + hw + 2], [cx - hw * 0.5, base - ht + 6]], 2, '#ffffff', 0.3); });
    const door = [[cx - hw, base], [cx - hw, base - ht + hw], [cx - hw * 0.72, base - ht + hw * 0.25], [cx, base - ht], [cx + hw * 0.72, base - ht + hw * 0.25], [cx + hw, base - ht + hw], [cx + hw, base]];
    x.save(); begin(seed + 2); wpath(door, true); x.fillStyle = radial(x, cx, base - 20, 4, ht, [[0, '#fffbe8'], [0.6, p.light], [1, mixc(p.light, '#d9a640', 0.4)]]); x.fill(); x.lineWidth = 2.6; x.strokeStyle = INK; x.stroke(); x.restore();
    eye(cx, base - ht - 30, 9, YELLOW, { open: 0.05, lw: 0.8 });
  }
  // Les Silos : un silo plein d'yeux fermés dans le pli, son échelle de service (on y range ceux qui dorment)
  function bigSilo(x, p) {
    const cx = 960, top = 120, bot = L.ground - 4;
    glow(x, cx, 300, 220, '#fff0c0', 0.4);
    begin(5100); shape([[cx - 62, bot], [cx - 62, top + 40], [cx - 40, top + 8], [cx, top], [cx + 40, top + 8], [cx + 62, top + 40], [cx + 62, bot]], '#f6efdc', 3.5);
    A(0.45, () => { for (let k = 1; k < 9; k++) { begin(5101 + k); line([[cx - 60, top + 40 + k * 56], [cx + 60, top + 40 + k * 56 + 2]], 1.6, '#9a7a2e', 0.4); } });
    for (let r = 0; r < 4; r++) for (let q = 0; q < 2; q++) eye(cx - 22 + q * 44, top + 80 + r * 64, 13, YELLOW, { open: 0.05, lw: 0.8 });
    eye(cx + 22, top + 80 + 64, 13, BLUE, { lx: -0.8, ly: 0.3, lw: 0.8 });
    begin(5110); line([[cx + 76, bot], [cx + 74, top + 60]], 2.4, '#7a5c3a', 0.3); line([[cx + 94, bot], [cx + 92, top + 60]], 2.4, '#7a5c3a', 0.3);
    A(0.9, () => { for (let k = 0; k < 11; k++) line([[cx + 75, top + 80 + k * 46], [cx + 93, top + 80 + k * 46]], 2, '#7a5c3a', 0.2); });
  }
  // Le Greffe : une tour de registres, ficelée de rouge, qui penche dans le pli
  function ledgerTower(x, p) {
    const cx = 960, bot = L.ground - 4;
    for (let q = 0; q < 13; q++) { const y = bot - q * 34, sh = Math.sin(q * 0.5) * 6 + q * 1.2, w = 70 - (q % 3) * 6; begin(5120 + q); shape(rect(cx - w + sh, y - 32, cx + w + sh, y), q % 2 ? '#f7f1e2' : '#e9dfc6', 2.6); A(0.6, () => line([[cx - w + sh + 6, y - 10], [cx + w + sh - 6, y - 10]], 1.4, '#9a8a6a', 0.3)); if (q % 4 === 1) { begin(5140 + q); shape(rect(cx - 8 + sh, y - 34, cx + 8 + sh, y + 2), RED, 1.8); } }
    begin(5160); shape([[cx - 30, bot - 13 * 34 - 4], [cx + 40, bot - 13 * 34 - 20], [cx + 48, bot - 13 * 34 - 8], [cx - 22, bot - 13 * 34 + 8]], '#fbf8ee', 2.2);
  }
  function paperStack(x, cx, y, k, seed) {
    at(cx, y, 0, k, () => { for (let q = 0; q < 7; q++) { begin(seed + q); shape(rect(-30 + (hash(seed, q, 1) - 0.5) * 8, -q * 14, 30 + (hash(seed, q, 2) - 0.5) * 8, -q * 14 + 12), q % 2 ? '#fbf8ee' : '#efe7d2', 1.8); } begin(seed + 9); shape([[-6, -112], [8, -112], [8, -98], [-6, -98]], RED, 1.6); });
  }
  function key(x, s, p) {
    const cx = 960;
    glow(x, cx, 300, 200, '#fff0c0', 0.5);
    begin(540); line([[cx - 30, 40], [cx, 120], [cx + 30, 40]], 3, RED, 0.5);
    begin(541); ring(cx, 158, 38, 21, YELLOW, 4);
    A(0.5, () => { begin(546); blob(cx - 18, 144, 7, 5, '#fff3c4', 0); });
    begin(542); shape([[cx - 9, 194], [cx + 9, 194], [cx + 9, 400], [cx - 9, 400]], YELLOW, 4);
    begin(543); shape([[cx + 9, 350], [cx + 44, 350], [cx + 44, 368], [cx + 28, 368], [cx + 28, 384], [cx + 9, 384]], YELLOW, 3.5);
    begin(545); shape([[cx + 9, 318], [cx + 30, 318], [cx + 30, 332], [cx + 9, 332]], YELLOW, 3);
    begin(544); A(0.5, () => line([[cx - 3, 202], [cx - 3, 392]], 2, '#fff3c4', 0.3));
  }
  // La Papesse : deux colonnes de part et d'autre du pli, une noire, une blanche ; entre elles le voile, brodé de grenades ; au-dessus,
  // le croissant
  function pillars(x, p) {
    const top = 210, bot = L.ground - 4;
    [[914, '#2c2a33', '#5a5664'], [1048, '#f6f0e2', '#ffffff']].forEach((q, i) => {
      begin(560 + i);
      shape([[q[0] - 22, bot], [q[0] + 22, bot], [q[0] + 22, bot - 14], [q[0] - 22, bot - 14]], q[1], 3);
      shape([[q[0] - 16, bot - 14], [q[0] - 14, top + 24], [q[0] + 14, top + 24], [q[0] + 16, bot - 14]], q[1], 3.5);
      A(0.5, () => line([[q[0] - 6, bot - 20], [q[0] - 5, top + 30]], 2, q[2], 0.3));
      shape([[q[0] - 26, top + 24], [q[0] + 26, top + 24], [q[0] + 20, top + 6], [q[0] - 20, top + 6]], q[1], 3);
      blob(q[0], top - 6, 22, 14, q[1], 3);
    });
    x.save(); x.globalAlpha = 0.9; begin(565); shape([[936, top + 40], [1026, top + 40], [1022, 420], [1002, 446], [981, 430], [959, 448], [940, 420]], '#efe0f2', 2.5); x.restore();
    A(0.45, () => { for (let k = 0; k < 4; k++) { begin(566 + k); line([[948 + k * 22, top + 50], [946 + k * 23, 418]], 1.4, '#9a7aa8', 0.4); } });
    [[958, 300], [1004, 330], [970, 380], [998, 270]].forEach((q, i) => { begin(570 + i); blob(q[0], q[1], 9, 10, '#c2412b', 2); line([[q[0] - 3, q[1] - 10], [q[0], q[1] - 15], [q[0] + 3, q[1] - 10]], 1.6, INK, 0.2); });
    begin(575); const cr = []; for (let k = 0; k <= 12; k++) { const a = Math.PI * 0.15 + k / 12 * Math.PI * 1.7; cr.push([981 + Math.cos(a) * 30, 150 + Math.sin(a) * 30]); } for (let k = 12; k >= 0; k--) { const a = Math.PI * 0.15 + k / 12 * Math.PI * 1.7; cr.push([993 + Math.cos(a) * 24, 146 + Math.sin(a) * 24]); } shape(cr, '#f3ead2', 2.6);
  }
  function justiceScale(x, p) {
    // la balance pend haut, au-dessus des cartes : ses plateaux s'arrêtent à y 240 (le haut de ma carte est à 327)
    const cx = 960;
    glow(x, cx, 170, 240, '#fff0c0', 0.5);
    begin(550); line([[cx, 40], [cx, 98]], 3.5, INK, 0.4);
    begin(551); shape([[cx - 150, 108], [cx + 150, 98], [cx + 150, 111], [cx - 150, 121]], YELLOW, 3.5);
    [[-140, 1], [140, 0]].forEach((q, i) => { const y = 196 + q[1] * 26; begin(552 + i); line([[cx + q[0], 114 - q[1] * 2], [cx + q[0] - 40, y]], 2, INK, 0.3); line([[cx + q[0], 114 - q[1] * 2], [cx + q[0] + 40, y]], 2, INK, 0.3); shape([[cx + q[0] - 50, y], [cx + q[0] + 50, y], [cx + q[0] + 30, y + 20], [cx + q[0] - 30, y + 20]], YELLOW, 3); });
    begin(556); blob(cx, 102, 13, 13, YELLOW, 3);
    begin(557); shape([[cx - 5, 118], [cx + 5, 118], [cx + 4, 520], [cx, 540], [cx - 4, 520]], '#efe9dc', 3);
  }
  function tiles(x, p) {
    const x0 = 986, x1 = L.x1, y0 = 634, y1 = L.ground;
    band(x, [[x0, y0], [x1, y0 - 2], [x1, y1 + 2], [x0, y1]], '#f0d68c');
    A(0.5, () => { begin(3501); line([[x0, y0 + 32], [x1, y0 + 31]], 1.8, '#9a7a2e', 0.4); for (let i = 1; i < 18; i++) { const px = x0 + i * 51; begin(3502 + i); line([[px + (i % 2) * 20, y0 + 4], [px + (i % 2) * 20, y0 + 30]], 1.6, '#9a7a2e', 0.3); line([[px, y0 + 34], [px, y1 - 4]], 1.6, '#9a7a2e', 0.3); } });
  }

  // ---------- VI · Salem : la page presque blanche (Genèse 14:18) ; des traits de construction au crayon ; au fond, le Trône, vu de dos
  // seulement, dans une lumière blanche, et le siège vide à sa droite ; dans le pli, une chaise à votre taille d'avant, un coussin à votre
  // taille de maintenant.
  PLACES[6] = {
    tone: '#fbf8f1', verse: [14, 18], hz: 254,
    pal(s) {
      const P = {
        a: { sky: ['#cf5a3c', '#e58e58', '#f5c884'], ground: ['#f7dca6', '#efc286', '#e0a266'], pencil: '#332d3a', glow: '#fffaf0', gold: '#e8c86a' },
        b: { sky: ['#e6b0a0', '#f2cfbc', '#f9e6d6'], ground: ['#f6e4da', '#eed0c4', '#e0b6aa'], pencil: '#7a7480', glow: '#ffffff', gold: '#eed48a' },
        c: { sky: ['#8a4a6a', '#c07a80', '#ecb48e'], ground: ['#f3d3b8', '#e6b69c', '#d49a86'], pencil: '#332d3a', glow: '#fffaf0', gold: '#e8c86a' },
        elite: { sky: ['#a83a34', '#d06a48', '#eeae72'], ground: ['#f3cf9c', '#e6ae78', '#d38c58'], pencil: '#332d3a', glow: '#fff4e0', gold: '#e2bc5a' },
        boss: { sky: ['#6e2434', '#b04a3c', '#e6a058'], ground: ['#f0c890', '#e0a468', '#c98048'], pencil: '#332d3a', glow: '#fff3d0', gold: '#e0b44a' },
      };
      return P[s] || P.a;
    },
    wash(x, s, p) {
      const hz = this.hz;
      skyGround(x, hz, [[0, p.sky[0]], [0.6, p.sky[1]], [1, p.sky[2]]], [[0, p.ground[0]], [0.4, p.ground[1]], [1, p.ground[2]]]);
      glow(x, 1450, 190, 420, p.glow, 0.9);
    },
    far(x, s, p) {
      const hz = this.hz, vx = 1450, vy = 200;
      const lay = layer(() => {
        for (let k = -9; k <= 9; k++) { begin(600 + k + 9); line([[vx, vy], [vx + k * 170, hz + 380]], 1.3, p.pencil, 0.4); }
        begin(620); line([[0, hz], [W, hz + 1]], 1.4, p.pencil, 0.4);
        for (let k = 1; k <= 3; k++) { begin(621 + k); line([[0, hz + k * k * 18], [W - 30, hz + k * k * 18 + 1]], 1.2, p.pencil, 0.3); }
      }, xx => { fadeDown(xx, hz - 10, hz + 90); fadeLeft(xx, 40, 300); });
      put(x, lay, s === 'b' ? 0.14 : 0.22);
      // des rayons au crayon autour du Trône
      A(0.3, () => { for (let k = 0; k < 18; k++) { const a = Math.PI + k / 17 * Math.PI; begin(630 + k); line([[vx + Math.cos(a) * 80, vy + Math.sin(a) * 80], [vx + Math.cos(a) * (150 + (k % 2) * 50), vy + Math.sin(a) * (150 + (k % 2) * 50)]], 1.4, p.pencil, 0.3); } });
      throneBack(x, vx, hz - 4, 1, p, s);
      if (s === 'a' || s === 'boss') farTable(x, p, s);
      if (s === 'elite') [1040, 1130, 1220, 1310, 1600, 1690, 1780, 1860, 680, 770, 590, 500, 410].forEach((cx, i) => smallChair(x, cx, hz - 2, 0.62, p, 680 + i));
      if (s === 'c') [[1180, 0], [1300, 1], [1640, 2], [1780, 0], [720, 1], [480, 2]].forEach((q, i) => clothesChair(x, q[0], hz - 2, 0.7, q[1], p, 700 + i));
    },
    near(x, s, p) {},
    center(x, s, p) { if (s === 'boss') breadWine(x, 976, 420, 1.0, p); else chair(x, s, p); },
    ground(x, s, p) { cloth(x, s, p); },
  };
  // le Trône, vu de dos seulement : un haut dossier blanc, son liseré d'or, sa lumière ; à sa droite, le siège vide (Psaume 110:1)
  function throneBack(x, cx, y, k, p, s) {
    glow(x, cx, y - 70 * k, 170 * k, '#ffffff', 0.9);
    at(cx, y, 0, k, () => {
      begin(640);
      // les pieds, les accoudoirs qui dépassent, le dossier haut et cintré, ses deux pommeaux d'or
      [[-34, 1], [34, 1]].forEach(q => line([[q[0], -8], [q[0] * 1.08, 0]], 3, p.pencil, 0.3));
      shape([[-58, -40], [-40, -40], [-40, -52], [-58, -52]], '#fdfbf6', 2.2, true, p.pencil);
      shape([[58, -40], [40, -40], [40, -52], [58, -52]], '#fdfbf6', 2.2, true, p.pencil);
      shape([[-44, -6], [-40, -104], [-28, -126], [0, -136], [28, -126], [40, -104], [44, -6]], '#fdfbf6', 2.8, true, p.pencil);
      A(0.9, () => { begin(641); shape([[-34, -14], [-31, -98], [-21, -116], [0, -124], [21, -116], [31, -98], [34, -14]], null, 2.2, true, p.gold); });
      A(0.5, () => { begin(644); line([[-20, -40], [-18, -100]], 1.6, p.pencil, 0.3); line([[20, -40], [18, -100]], 1.6, p.pencil, 0.3); });
      begin(645); blob(-40, -112, 7, 7, p.gold, 2); blob(40, -112, 7, 7, p.gold, 2);
      begin(642); line([[-52, 0], [52, 0]], 2.6, p.pencil, 0.4);
      // à sa droite, le siège vide (Psaume 110:1)
      begin(643); shape([[84, 0], [86, -50], [116, -50], [118, 0]], '#fdfbf6', 2, true, p.pencil); line([[80, -24], [122, -24]], 2, p.pencil, 0.3);
    });
  }
  function farTable(x, p, s) {
    const y = 254 - 2;
    begin(650); shape([[10, y - 22], [W - 10, y - 22], [W - 10, y - 6], [10, y - 6]], '#fdfbf6', 3, true, p.pencil);
    A(0.6, () => { begin(651); line([[10, y - 6], [W - 10, y - 6]], 3, RED, 0.4); });
    for (let i = -7; i < 9; i++) { const cx = 1080 + i * 92; if (Math.abs(cx - 1450) < 60) continue; begin(659 + i); if (i % 2) { shape([[cx - 5, y - 22], [cx + 5, y - 22], [cx + 7, y - 36], [cx - 7, y - 36]], '#b8402e', 1.6, true, p.pencil); } else blob(cx, y - 27, 11, 6, '#e3c48a', 1.6); }
  }
  function smallChair(x, cx, y, k, p, seed) { at(cx, y, 0, k, () => { begin(seed); shape([[-16, -70], [16, -70], [16, -36], [-16, -36]], null, 2, true, p.pencil); line([[-20, -36], [20, -36]], 2.4, p.pencil, 0.3); line([[-18, -36], [-18, 0]], 2, p.pencil, 0.3); line([[18, -36], [18, 0]], 2, p.pencil, 0.3); }); }
  function clothesChair(x, cx, y, k, kind, p, seed) {
    smallChair(x, cx, y, k, p, seed);
    at(cx, y, 0, k, () => { begin(seed + 50); if (kind === 0) shape([[-18, -66], [18, -66], [22, -30], [-22, -30]], '#7b8fb0', 2); else if (kind === 1) shape([[-14, -40], [14, -40], [18, -8], [-18, -8]], '#b9654a', 2); else { shape([[-16, -76], [16, -76], [10, -84], [-10, -84]], '#5a4632', 2); line([[-20, -76], [20, -76]], 2.4, '#5a4632', 0.3); } });
  }
  function chair(x, s, p) {
    // une chaise à barreaux à taille d'homme, vue de trois quarts : la place qui vous attendait avant. Dessus, un coussin rouge à taille
    // de bête (La Table Mise, La Tablée) ; aux Vêtements Vides, une robe d'ange posée sur le dossier et l'auréole tombée sur l'assise ;
    // à la Page Blanche, la chaise est à moitié gommée.
    const lay = layer(() => {
      const K = 0.84, ox = 972, oy = 440, P = (q) => [ox + q[0] * K, oy + q[1] * K], pts = (a) => a.map(P);
      const pen = p.pencil, WH = '#fdfbf6';
      // les pieds de derrière (cachés en partie par l'assise)
      A(0.75, () => { begin(670); line(pts([[-36, -168], [-36, -40]]), 2.8, pen, 0.3); begin(671); line(pts([[110, -168], [110, -40]]), 2.8, pen, 0.3); });
      // le dossier : deux montants, le haut cintré, deux barreaux
      begin(672); line(pts([[-36, -180], [-38, -296]]), 3.2, pen, 0.3); begin(673); line(pts([[112, -180], [114, -296]]), 3.2, pen, 0.3);
      begin(674); shape(pts([[-48, -294], [38, -314], [126, -296], [126, -276], [38, -292], [-48, -274]]), WH, 2.8, true, pen);
      [[-250, 0], [-214, 1]].forEach((q, i) => { begin(675 + i); line(pts([[-37, q[0] + 4], [38, q[0] - 7], [113, q[0] + 4]]), 2.4, pen, 0.3); });
      // l'assise : le dessus en losange, l'épaisseur devant et sur le côté
      begin(677); shape(pts([[-80, -140], [70, -140], [114, -180], [-36, -180]]), WH, 3, true, pen);
      begin(678); shape(pts([[-80, -140], [70, -140], [70, -127], [-80, -127]]), '#efebe2', 2.6, true, pen);
      begin(679); shape(pts([[70, -140], [114, -180], [114, -167], [70, -127]]), '#e6e1d6', 2.6, true, pen);
      // les pieds de devant, la traverse de devant et celle du côté
      begin(680); line(pts([[-76, -127], [-77, 0]]), 3.4, pen, 0.3); begin(681); line(pts([[66, -127], [67, 0]]), 3.4, pen, 0.3);
      begin(682); line(pts([[-76, -50], [66, -50]]), 2.2, pen, 0.3);
      A(0.7, () => { begin(683); line(pts([[66, -62], [110, -96]]), 2, pen, 0.3); });
      if (s === 'c') {
        // la robe vide, jetée sur le dossier ; l'auréole tombée sur l'assise
        begin(684); shape(pts([[-46, -290], [38, -310], [124, -294], [126, -240], [112, -192], [96, -150], [72, -116], [46, -138], [14, -110], [-20, -134], [-50, -112], [-66, -150], [-54, -200], [-54, -250]]), '#f6f1f8', 2.6, true, '#7d6a8a');
        A(0.55, () => { [[-30, -286, -40, -130], [10, -300, 10, -118], [52, -300, 50, -136], [96, -292, 86, -150]].forEach((q, i) => { begin(686 + i); line(pts([[q[0], q[1]], [(q[0] + q[2]) / 2 + 5, (q[1] + q[3]) / 2], [q[2], q[3]]]), 1.6, '#9a88a6', 0.4); }); });
        begin(690); G.ctx.save(); G.ctx.translate(ox + 20 * K, oy - 158 * K); G.ctx.scale(K, 0.38 * K); ring(0, 0, 30, 22, p.gold || '#e8c86a', 2.4); G.ctx.restore();
      } else {
        // le coussin de bête, tout petit sur la grande assise
        begin(684); shape(pts([[-22, -150], [28, -150], [44, -165], [-6, -165]]), RED, 2.4);
        begin(685); shape(pts([[-22, -150], [28, -150], [28, -143], [-22, -143]]), '#8f2a1c', 1.8);
      }
    });
    put(x, lay, s === 'b' ? 0.5 : 0.92);
  }
  // Melchisédech fit apporter du pain et du vin (Genèse 14:18)
  function breadWine(x, cx, y, k, p) {
    glow(x, cx, y - 60, 240, '#fff1c8', 0.7);
    at(cx, y, 0, k, () => {
      begin(660); shape([[-80, 0], [80, 0], [80, 14], [-80, 14]], '#fdfbf6', 2.6, true, p.pencil);
      begin(661); line([[-70, 14], [-70, 190]], 2.6, p.pencil, 0.3); line([[70, 14], [70, 190]], 2.6, p.pencil, 0.3);
      begin(662); blob(-30, -16, 34, 18, '#e3b36a', 3); A(0.7, () => { [-46, -30, -14].forEach(q => line([[q - 4, -26], [q + 6, -10]], 1.8, '#8a5a2a', 0.3)); });
      begin(663); shape([[26, 0], [50, 0], [44, -10], [40, -14], [40, -30], [58, -40], [56, -64], [20, -64], [18, -40], [36, -30], [36, -14], [32, -10]], '#f3efe6', 2.6, true, p.pencil);
      begin(664); shape([[22, -58], [54, -58], [54, -44], [38, -36], [22, -44]], '#9e2a2a', 0);
    });
  }
  function cloth(x, s, p) {
    const x0 = 986, x1 = L.x1, y0 = 640, y1 = L.ground;
    band(x, [[x0, y0], [x1, y0 - 2], [x1, y1 + 2], [x0, y1]], '#fbf9f3');
    A(0.45, () => { for (let i = 1; i < 9; i++) { begin(3610 + i); line([[x0 + i * 101, y0 + 4], [x0 + i * 101 + 3, y1 - 4]], 1.6, '#b8b0a2', 0.6); } begin(3601); line([[x0 + 8, y1 - 14], [x1 - 8, y1 - 15]], 3, RED, 0.6); });
  }

  // ---------- Les combats à part
  // La Main de Dieu : la page a été touchée. Deux empreintes immenses, à l'encre passée, sur le haut des pages ; le ciel s'est vidé.
  PLACES.main = {
    tone: '#f6f2e8', verse: [4, 6], hz: 300,
    pal() { return { sky: ['#5a3f74', '#8f6d9e', '#cda9bd'], ground: ['#e4cfe0', '#cfb3d2', '#b796c2'], ink: '#3a1430' }; },
    wash(x, s, p) { skyGround(x, this.hz, [[0, p.sky[0]], [0.6, p.sky[1]], [1, p.sky[2]]], [[0, p.ground[0]], [0.4, p.ground[1]], [1, p.ground[2]]]); },
    far(x, s, p) {
      begin(3790); { const pts = [[-20, 330], [-20, 292]]; for (let i = 0; i <= 26; i++) pts.push([i * 76, 292 + (i % 2 ? 12 : -10) + (hash(3790, i, 1) - 0.5) * 10]); pts.push([W + 20, 330]); shape(pts, '#eadcea', 3); }
      fingerprint(x, 1690, 150, 150, 196, -0.35, p.ink, 7000);
      fingerprint(x, 780, 120, 130, 170, 0.5, p.ink, 7050);
    },
    near(x) {},
    center() {},
    ground(x) { cloudStrip(x, '#f6f3ec', '#a9a091', 3701); },
  };
  // une empreinte de doigt : des boucles serrées autour d'un tourbillon, coupées çà et là, l'encre plus pâle sur les bords
  function fingerprint(x, cx, cy, rx, ry, rot, col, seed) {
    const lay = layer(xx => {
      xx.save(); xx.translate(cx, cy); xx.rotate(rot);
      for (let k = 1; k <= 17; k++) {
        const t = k / 17, ax = rx * t, ay = ry * t, n = 36 + k * 3;
        let seg = [];
        for (let i = 0; i <= n; i++) {
          const a = i / n * TAU, gap = hash(seed, k, Math.floor(i / 6)) < 0.14 + 0.1 * t;
          const wob = 1 + 0.04 * Math.sin(a * 3 + k) + (hash(seed, k, i) - 0.5) * 0.02;
          const px = Math.cos(a) * ax * wob + (1 - t) * rx * 0.12, py = Math.sin(a) * ay * wob - (1 - t) * ry * 0.1 + (a > Math.PI ? 0 : ay * 0.1 * t);
          if (gap) { if (seg.length > 1) { begin(seed + k * 50 + i); line(seg, 2.6 - t * 0.8, col, 0.3); } seg = []; } else seg.push([px, py]);
        }
        if (seg.length > 1) { begin(seed + k * 50 + 999); line(seg, 2.6 - t * 0.8, col, 0.3); }
      }
      xx.restore();
      xx.save(); xx.globalCompositeOperation = 'destination-out'; xx.fillStyle = radial(xx, cx, cy, Math.min(rx, ry) * 0.5, Math.max(rx, ry) * 1.1, [[0, 'rgba(0,0,0,0)'], [1, 'rgba(0,0,0,1)']]); xx.fillRect(cx - rx * 2, cy - ry * 2, rx * 4, ry * 4); xx.restore();
    });
    put(x, lay, 0.8, 'multiply');
  }
  // La Révélation : le possédé passe du côté des anges ; le ciel de la page brûle, une éclipse au haut du pli, l'encre rouge coule du
  // haut de la page.
  PLACES.revelation = {
    tone: '#f3ebe0', verse: [6, 12], hz: 300,
    pal() { return { sky: ['#2c1418', '#6a2422', '#c0583a'], ground: ['#eeb890', '#de946c', '#c87450'], haze: '#d9886a' }; },
    wash(x, s, p) {
      skyGround(x, this.hz, [[0, p.sky[0]], [0.62, p.sky[1]], [1, p.sky[2]]], [[0, p.ground[0]], [0.4, p.ground[1]], [1, p.ground[2]]]);
      glow(x, 960, 150, 520, '#ff7a40', 0.45);
    },
    far(x, s, p) {
      const hills = layer(() => { begin(7200); shape(hillPts(300, 38, 20, 7200, 0.005), '#3a1a1c', 3); });
      put(x, hills);
      // des braises qui montent
      for (let i = 0; i < 40; i++) { const px = 60 + hash(i, 1, 72) * 1830, py = 80 + hash(i, 2, 72) * 210; glow(x, px, py, 9, '#ffb070', 0.9); }
    },
    near(x) {
      // l'encre rouge coule du haut de la page
      for (let i = 0; i < 21; i++) { const px = 60 + hash(i, 1, 73) * 1820, len = 40 + hash(i, 2, 73) * 150, w = 5 + hash(i, 3, 73) * 8; begin(7210 + i); shape([[px - w / 2, -10], [px + w / 2, -10], [px + w * 0.4, len], [px, len + w * 0.8], [px - w * 0.4, len]], '#7a1612', 0); }
    },
    center(x) {
      const cx = 960, cy = 150;
      glow(x, cx, cy, 300, '#ff5a30', 0.8);
      A(0.95, () => CN.rays(cx, cy, 84, 150, 120, 20, '#e2682f', '#c2412b', 2.2, 0.1));
      begin(7230); disc(cx, cy, 84, '#14101a', 4);
      A(0.8, () => { begin(7231); ring(cx, cy, 90, 84, '#ffcf8a', 0); });
    },
    ground(x) {
      const x0 = 986, x1 = L.x1, y0 = 634, y1 = L.ground;
      band(x, bandPts(x0, x1, y0, y1, 8, 4, 3, 7301), '#3a2a2e');
      A(0.9, () => { for (let i = 0; i < 12; i++) { const px = x0 + 40 + hash(i, 1, 74) * (x1 - x0 - 80), py = y0 + 16 + hash(i, 2, 74) * 40; glow(x, px, py, 14, '#ff7a40', 0.9); } });
    },
  };
  // Melchisédech : la page la plus blanche ; tout en haut, le Trône vu de dos dans sa gloire d'or, le siège vide à sa droite ;
  // la longue table mise, le pain et le vin (Genèse 14:18).
  PLACES.final = {
    tone: '#fbf8f0', verse: [14, 18], hz: 262,
    pal() { return { sky: ['#d08a24', '#ecb84c', '#f9dc92'], ground: ['#fbe6ae', '#f2cc7e', '#e2ae54'], pencil: '#332d3a', glow: '#fff3d0', gold: '#d9a840' }; },
    wash(x, s, p) {
      skyGround(x, this.hz, [[0, p.sky[0]], [0.6, p.sky[1]], [1, p.sky[2]]], [[0, p.ground[0]], [0.4, p.ground[1]], [1, p.ground[2]]]);
      glow(x, 960, 150, 820, '#fff6dc', 0.95);
    },
    far(x, s, p) {
      const hz = this.hz;
      // la gloire : de fins rayons d'or, longs et courts, autour du Trône
      A(0.55, () => { for (let k = 0; k < 64; k++) { const a = Math.PI + 0.06 + k / 63 * (Math.PI - 0.12), r0 = 120, r1 = 230 + (k % 3 === 0 ? 260 : k % 3 === 1 ? 150 : 90) + hash(k, 1, 7) * 60; begin(7380 + k); line([[960 + Math.cos(a) * r0, 196 + Math.sin(a) * r0], [960 + Math.cos(a) * r1, 196 + Math.sin(a) * r1]], k % 3 === 0 ? 2.4 : 1.4, p.gold, 0.3); } });
      // la longue table mise, d'une page à l'autre, le pain et le vin
      begin(7400); shape([[10, hz - 26], [W - 10, hz - 28], [W - 10, hz - 8], [10, hz - 6]], '#fdfbf6', 3, true, p.pencil);
      A(0.7, () => { begin(7401); line([[10, hz - 7], [W - 10, hz - 9]], 3, RED, 0.4); });
      for (let i = -2; i < 13; i++) { const cx = 640 + i * 98; if (Math.abs(cx - 960) < 90) continue; begin(7404 + i); if (i % 2) shape([[cx - 6, hz - 26], [cx + 6, hz - 26], [cx + 8, hz - 42], [cx - 8, hz - 42]], '#9e2a2a', 1.6, true, p.pencil); else blob(cx, hz - 32, 13, 7, '#e3b36a', 1.6, 14); }
    },
    near(x, s, p) { beams(x, 960, 60, [[-1.15, 60], [-0.8, 50], [-0.45, 44], [0.45, 44], [0.8, 50], [1.15, 60]], 560, '#fff2c8', 0.45); },
    center(x, s, p) {
      glow(x, 960, 170, 280, '#ffffff', 0.9);
      throneBack(x, 960, 250, 1.35, p, 'final');
      breadWine(x, 976, 480, 0.98, p);
    },
    ground(x, s, p) { cloth(x, s, p); },
  };

  // ---------------------------------------------------------------- un fond
  const IDS = []; for (let ch = 1; ch <= 6; ch++) ['a', 'b', 'c', 'elite', 'boss'].forEach(s => IDS.push('ch' + ch + '_' + s)); IDS.push('main', 'revelation', 'final');
  function paint(id) {
    const m = /^ch(\d)_(\w+)$/.exec(id), key = m ? +m[1] : id, s = m ? m[2] : 'a';
    const P = PLACES[key], p = P.pal(s);
    return mk(W, H, c => {
      book(c, P.tone, x => {
        const msk = vigMask(4400 + (m ? key : 9));
        put(x, masked(layer(xx => { P.wash(xx, s, p); bloom(xx, 0.1); }), msk), 0.92);
        if (P.far) put(x, masked(layer(xx => P.far(xx, s, p)), msk));
        if (P.near) put(x, masked(layer(xx => P.near(xx, s, p)), msk));
        vigEdge(4400 + (m ? key : 9));
        if (P.center) P.center(x, s, p);
        heroGround(x);
        P.ground(x, s, p);
        folios(x, P.verse[0], P.verse[1]);
        margins(x);
        if (P.after) P.after(x, s, p);
        fold(x);
        light(x, { dark: s === 'boss' || id === 'revelation' ? 0.3 : s === 'elite' ? 0.15 : 0 });
      });
      CN.finish(c, { grain: 0.4, vignette: 0.1 });
    });
  }
  window.FONDSLIVRE = { ids: IDS, paint, L };
})();
