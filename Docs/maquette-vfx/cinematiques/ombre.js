// Le halo d'ombre du Hibou (demande de Loïc du 14 déc. 2026 : « j'aimerais bien aussi que le hibou ait un halo d'ombre autour de sa carte
// quand il passe en ombre »). Deux pièces que l'écran pose DERRIÈRE la carte du Hibou tant qu'il est en Ombre (UI/CombatScreen.Heroes.cs) :
//   ombre_halo    : une nappe d'encre violet-noir qui déborde de la carte, bord flou, hachures qui rayonnent (fixe, elle respire en alpha)
//   ombre_volutes : des volutes de fumée d'encre qui montent des coins et des flancs, quelques escarbilles ; l'écran en pose deux, l'une
//                   retournée, qui montent et s'effacent l'une après l'autre (rien ne saute : boucle par l'alpha)
//   ombre_bord    : posé DEVANT la carte : une bande d'encre qui ronge son bord et de courtes langues vers l'extérieur (bord() plus bas)
// Repère : la carte occupe CARTE dans l'image (300 × 469, rapport 384 × 600 des cartes) ; l'écran met l'image (560 × 760) à 1,867 × la
// largeur et 1,62 × la hauteur de la carte, son centre 5,2 % de la hauteur de la carte plus haut que celui de la carte (la fumée monte).
//   node rendu.js pieces ombre <Resources/Decors> <Resources/Ui>   → Ui/ombre_halo.png, Ui/ombre_volutes.png (+ .meta neufs)
//   node rendu.js pieces ombre                                     → out/pieces_ombre/
//   node rendu.js image ombre_apercu 0                             → out/ombre_apercu_0.00.jpg : le halo derrière une carte
(function () {
  const CN = window.CN, G = CN.G, C = CN.col;
  const INK = C.INK, CREAM = C.CREAM;
  const { begin, shape, line, dot, hatch } = CN;
  const W = 560, H = 760;
  const CARTE = [130, 170, 300, 469];               // la carte dans l'image (coin haut gauche, taille)
  const NIGHT = 'rgba(24,14,34,', VIOLET = '#6b3fa0', SMOKE = '#2a1838', SMOKE2 = '#3b2452';

  function rrect(c, x, y, w, h, r) { c.beginPath(); c.moveTo(x + r, y); c.arcTo(x + w, y, x + w, y + h, r); c.arcTo(x + w, y + h, x, y + h, r); c.arcTo(x, y + h, x, y, r); c.arcTo(x, y, x + w, y, r); c.closePath(); }
  function hash(a, b) { const s = Math.sin(a * 127.1 + b * 311.7) * 43758.5453; return s - Math.floor(s); }

  // la nappe : trois passes floues de plus en plus serrées, puis des hachures d'encre qui partent des bords de la carte
  function halo() {
    const c = G.ctx, [x, y, w, h] = CARTE;
    // Une nappe SERRÉE : autour d'une carte de héros, il n'y a presque pas de place libre (16 px jusqu'à la carte voisine, les cierges
    // 13 px au-dessus, la barre de vie 16 px en dessous). La nappe tient dans ~20 px autour de la carte : elle remplit l'écart entre
    // deux cartes, elle ne passe jamais derrière les cierges, les mots d'état ni la barre de vie.
    [[30, 12, 0.75], [16, 7, 0.92], [6, 3, 1]].forEach(([grow, blur, a]) => {
      c.save(); c.filter = 'blur(' + blur + 'px)'; c.fillStyle = NIGHT + a + ')';
      rrect(c, x - grow, y - grow * 0.35, w + grow * 2, h + grow * 1.1, 18 + grow * 0.5); c.fill(); c.restore();
    });
    // une lueur violette, à peine, au ras de la carte : l'Ombre du Hibou n'est pas du noir mort
    c.save(); c.filter = 'blur(6px)'; c.strokeStyle = 'rgba(107,63,160,0.55)'; c.lineWidth = 7; rrect(c, x - 9, y - 9, w + 18, h + 18, 16); c.stroke(); c.restore();
    // les hachures : de courts traits qui rayonnent, plus serrés en haut (la fumée monte)
    const cx = x + w / 2, cy = y + h / 2;
    for (let i = 0; i < 120; i++) {
      const t = i / 120, a = t * Math.PI * 2, ca = Math.cos(a), sa = Math.sin(a);
      // le point du bord de la carte dans cette direction
      const k = Math.min(Math.abs((w / 2 + 6) / (ca || 1e-6)), Math.abs((h / 2 + 6) / (sa || 1e-6)));
      // au-dessus du milieu de la carte, des traits courts (la place des cierges) ; plus longs sur les flancs
      const px = cx + ca * k, py = cy + sa * k, up = sa < -0.5 && Math.abs(px - cx) < w * 0.42 ? 0.4 : sa > 0.5 ? 0.6 : 1;
      const len = (8 + hash(i, 3) * 12) * up;
      begin(7000 + i);
      line([[px, py], [px + ca * len, py + sa * len]], 1.4 + hash(i, 5) * 1.2, i % 4 === 0 ? VIOLET : INK, 0.4);
    }
  }

  // une volute : une langue de fumée qui part d'un point du bord et monte en ondulant, large au pied, effilée au bout
  function tendril(seed, x0, y0, dx, rise, width, fill) {
    const n = 18, left = [], right = [], mid = [];
    for (let i = 0; i <= n; i++) {
      const t = i / n, wob = Math.sin(t * 5.2 + seed) * 16 * t + Math.sin(t * 11 + seed * 2) * 4 * t;
      const mx = x0 + dx * t + wob, my = y0 - rise * t;
      const hw = width * (1 - t) * (0.8 + 0.35 * Math.sin(t * 3.1 + seed)) + 1.2;
      // la normale de la ligne médiane (à peu près horizontale : la fumée monte)
      left.push([mx - hw, my]); right.push([mx + hw, my]); mid.push([mx, my]);
    }
    begin(8000 + seed * 13);
    shape(left.concat(right.reverse()), fill, 2.4);
    // une veine plus claire dans la volute, comme un trait de lavis
    begin(8001 + seed * 13);
    line(mid.slice(2, n - 3).map(([a, b], j) => [a + Math.sin(j + seed) * 2, b]), 1.6, VIOLET, 0.5);
  }

  function volutes() {
    const [x, y, w, h] = CARTE;
    // rien ne monte au-dessus du milieu de la carte (cierges, mots d'état, bulles) : deux volutes partent des coins du haut et
    // s'écartent un peu ; sur les flancs, de minces langues montent au ras de la carte (dans l'écart avec la carte voisine)
    tendril(4, x + 6, y + 26, -24, 84, 13, SMOKE2);
    tendril(5, x + w - 6, y + 32, 22, 78, 12, SMOKE);
    for (let i = 0; i < 4; i++) {
      tendril(10 + i, x - 7, y + 100 + i * 94, -6 - i * 2, 74 + hash(i, 1) * 26, 8, i % 2 ? SMOKE : SMOKE2);
      tendril(20 + i, x + w + 7, y + 130 + i * 90, 6 + i * 2, 70 + hash(i, 2) * 28, 8, i % 2 ? SMOKE2 : SMOKE);
    }
    // les escarbilles : des grains d'encre qui flottent au ras des flancs
    for (let i = 0; i < 14; i++) {
      begin(9000 + i);
      const side = i % 2 ? -1 : 1, gx = side > 0 ? x + w + 8 + hash(i, 7) * 14 : x - 8 - hash(i, 7) * 14;
      dot(gx, y + 30 + hash(i, 9) * (h - 80), 1.6 + hash(i, 11) * 2.4, i % 3 ? INK : VIOLET);
    }
  }

  // Le bord d'Ombre : posé DEVANT la carte (sous la pastille du tour, les plumes, les cierges et l'étiquette du nom), il ronge le
  // bord de la carte d'une bande d'encre qui ne sort JAMAIS de la carte : la surbrillance jaune (mon héros, cible qu'on vise) reste
  // entière autour. Ce qui déborde vit dans la nappe, derrière tout. Il se voit même quand les cartes voisines cachent la nappe.
  // Repère : la carte (384 × 600) occupe BORD_CARTE dans l'image BW × BH ; l'écran pose l'image à 460/384 × la largeur et
  // 680/600 × la hauteur de la carte. La bande mord ~15 px sur la carte (≈ 8 px à l'écran) : jamais jusqu'au cadre du titre ni au dessin.
  const BW = 460, BH = 680, BORD_CARTE = [38, 40, 384, 600];
  // un point du bord de la carte, t de 0 à 1 dans le sens des aiguilles d'une montre depuis le coin haut gauche ; n = normale sortante
  function edgePoint(t, x, y, w, h) {
    const P = 2 * (w + h); let d = ((t % 1) + 1) % 1 * P;
    if (d < w) return [x + d, y, 0, -1]; d -= w;
    if (d < h) return [x + w, y + d, 1, 0]; d -= h;
    if (d < w) return [x + w - d, y + h, 0, 1]; d -= w;
    return [x, y + h - d, -1, 0];
  }
  function bord() {
    const c = G.ctx, [x, y, w, h] = BORD_CARTE;
    c.save(); rrect(c, x, y, w, h, 14); c.clip();           // rien ne sort de la carte
    // la bande : des nuées d'encre floues le long du bord, d'épaisseur inégale
    c.save(); c.filter = 'blur(4px)';
    for (let i = 0; i < 150; i++) {
      const [px, py, nx, ny] = edgePoint(i / 150 + hash(i, 31) * 0.004, x, y, w, h);
      const r = 6 + hash(i, 33) * 6, out = 3 - hash(i, 35) * 5;
      c.fillStyle = NIGHT + (0.6 + hash(i, 37) * 0.35) + ')';
      c.beginPath(); c.ellipse(px + nx * out, py + ny * out, nx ? r * 0.8 : r * 1.6, ny ? r * 0.8 : r * 1.6, 0, 0, Math.PI * 2); c.fill();
    }
    c.restore();
    c.save(); c.filter = 'blur(1px)'; c.strokeStyle = NIGHT + '1)'; c.lineWidth = 8; rrect(c, x, y, w, h, 14); c.stroke(); c.restore();
    // la lueur violette, à peine, au ras de l'intérieur : l'Ombre du Hibou n'est pas du noir mort
    c.save(); c.filter = 'blur(2.5px)'; c.strokeStyle = 'rgba(122,72,182,0.6)'; c.lineWidth = 3; rrect(c, x + 7, y + 7, w - 14, h - 14, 10); c.stroke(); c.restore();
    // de petites volutes qui rampent du bord vers l'intérieur, sur les flancs et près des coins du haut (jamais au milieu du bas : le titre)
    const curls = [];
    for (let i = 0; i < 7; i++) curls.push([x, y + 60 + i * 76 + hash(i, 41) * 20, 1, 0]);
    for (let i = 0; i < 7; i++) curls.push([x + w, y + 80 + i * 72 + hash(i, 43) * 20, -1, 0]);
    [0.06, 0.16, 0.84, 0.94].forEach(f => curls.push([x + w * f, y, 0, 1]));
    curls.forEach(([px, py, nx, ny], i) => {
      const len = 9 + hash(i, 21) * 5, wd = 4 + hash(i, 23) * 2.5;
      const tx = -ny, ty = nx, curl = (hash(i, 25) < 0.5 ? -1 : 1) * (3 + hash(i, 27) * 4);
      const P = (u, side) => { const hw = wd * (1 - u) * (1 - u * 0.3), bend = curl * u * u; return [px + nx * len * u + tx * (bend + side * hw), py + ny * len * u + ty * (bend + side * hw)]; };
      const pts = [];
      for (let k = 0; k <= 6; k++) pts.push(P(k / 6, 1));
      for (let k = 6; k >= 0; k--) pts.push(P(k / 6, -1));
      begin(9500 + i);
      shape(pts, i % 3 ? SMOKE : SMOKE2, 1.2);
    });
    c.restore();
  }

  function png(w, h, fn) { const cv = CN.canvas(w, h), x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); const o = G.ctx; G.ctx = x; G.u = 1; G.lwk = 1; G.t = 0; G.boil = 0; try { fn(x); } finally { G.ctx = o; } return cv.toDataURL('image/png'); }
  function pieces() { return { ombre_halo: png(W, H, () => halo()), ombre_volutes: png(W, H, () => volutes()), ombre_bord: png(BW, BH, () => bord()) }; }
  window.PIECES = window.PIECES || {};
  window.PIECES.ombre = { pieces, W, H, CARTE, hallSheet: () => png(W, H, () => { halo(); volutes(); }) };   // hallSheet : l'aperçu que rendu.js pose sans dossiers

  // l'aperçu : le halo et ses volutes derrière une carte crème, sur le papier
  window.FILMS = window.FILMS || {};
  window.FILMS.ombre_apercu = { dur: 1, fps: 24, draw(c, t) {
    G.ctx = c; CN.paper(c, CREAM);
    c.save(); c.translate(720, 200); halo(); volutes();
    const [x, y, w, h] = CARTE; c.fillStyle = '#efe4c6'; rrect(c, x, y, w, h, 14); c.fill(); c.lineWidth = 4; c.strokeStyle = INK; c.stroke();
    c.translate(x, y); c.scale(w / 384, h / 600); c.translate(-BORD_CARTE[0], -BORD_CARTE[1]); bord();
    c.restore();
    CN.finish(c, { vignette: 0.2 });
  } };
})();
