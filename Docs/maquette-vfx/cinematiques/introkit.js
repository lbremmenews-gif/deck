// Atelier des cinématiques : la boîte à outils de l'intro. Les vraies pièces du jeu (boule, cases, bulletins, cartes, enseigne)
// et de quoi les animer : la double page du Livre, la page qu'on tourne, le plateau, le curseur, les bulles, les barres de vie.
// Tout se dessine dans le repère de l'écran (1920 × 1080), la gouttière du livre en x = 960.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, A = CN.A, M = CN.M, E = CN.E;
  const INK = C.INK, CREAM = C.CREAM, PAPER = C.PAPER, RED = C.RED, GREEN = C.GREEN, BLUE = C.BLUE, YELLOW = C.YELLOW, NIGHT = C.NIGHT;
  const { clamp, lerp, TAU, hash, begin, shape, line, blob, dot, at, ell, mixc, rgba } = CN;
  const K = CN.K = {};
  const ss = K.ss = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  // une bosse : monte de a à b, tient, redescend de c à d
  K.hump = (t, a, b, c2, d) => ss(a, b, t) * (1 - ss(c2, d, t));
  // surgit avec un rebond à partir de t0 (0 avant, 1 après)
  K.pop = (t, t0, dur) => { const k = (t - t0) / (dur || 0.3); return k <= 0 ? 0 : k >= 1 ? 1 : E.back2(k); };
  // un battement bref à l'instant t0 : 0 → 1 → 0
  K.beat = (t, t0, dur) => { const k = (t - t0) / (dur || 0.3); return k <= 0 || k >= 1 ? 0 : Math.sin(k * Math.PI); };
  const FONT_T = '"MelTitre", "DejaVu Serif", Georgia, serif', FONT_B = '"MelTexte", "DejaVu Serif", Georgia, serif';

  // ---------------------------------------------------------------- images du jeu, chiffres
  // une pièce du jeu, centrée en (x, y), haute de h (ou large de o.w)
  K.pic = function (name, x, y, h, o) {
    const im = CN.img && CN.img[name]; if (!im) return; o = o || {}; const c = G.ctx;
    const k = o.w ? o.w / im.width : h / im.height, w = im.width * k, hh = im.height * k;
    c.save(); c.translate(x, y); if (o.rot) c.rotate(o.rot); if (o.kx !== undefined || o.ky !== undefined) c.scale(o.kx === undefined ? 1 : o.kx, o.ky === undefined ? 1 : o.ky);
    if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    c.drawImage(im, -w * (o.ax === undefined ? 0.5 : o.ax), -hh * (o.ay === undefined ? 0.5 : o.ay), w, hh); c.restore();
  };
  // un chiffre ou un signe (pas de mots dans ce film) : cerné d'encre
  K.num = function (txt, x, y, size, o) {
    o = o || {}; const c = G.ctx; c.save(); c.translate(x, y); if (o.rot) c.rotate(o.rot); if (o.k !== undefined) c.scale(o.k, o.k); if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    c.font = (o.weight || '600') + ' ' + size + 'px ' + (o.body ? FONT_B : FONT_T); c.textAlign = o.align || 'center'; c.textBaseline = 'alphabetic'; c.lineJoin = 'round';
    const dy = size * 0.35;
    if (o.lw !== 0) { c.lineWidth = o.lw || size * 0.17; c.strokeStyle = o.stroke || INK; c.strokeText(txt, 0, dy); }
    c.fillStyle = o.fill || CREAM; c.fillText(txt, 0, dy); c.restore();
  };
  // rectangle aux coins ronds, au trait du jeu
  const rr = K.rr = (x, y, w, h, r) => { const p = []; [[x + w - r, y + r, -Math.PI / 2], [x + w - r, y + h - r, 0], [x + r, y + h - r, Math.PI / 2], [x + r, y + r, Math.PI]].forEach(q => { for (let i = 0; i <= 3; i++) { const a = q[2] + i / 3 * Math.PI / 2; p.push([q[0] + Math.cos(a) * r, q[1] + Math.sin(a) * r]); } }); return p; };
  K.panel = (x, y, w, h, r, fill, lw, stroke) => shape(rr(x, y, w, h, r), fill, lw, true, stroke);
  // ombre portée douce d'un objet posé sur la page
  K.drop = function (x, y, w, h, a) { const c = G.ctx; c.save(); c.fillStyle = rgba(INK, a === undefined ? 0.16 : a); c.beginPath(); c.ellipse(x, y, w, h, 0, 0, TAU); c.fill(); c.restore(); };

  // ---------------------------------------------------------------- la double page
  // le papier des deux pages, leurs marges rouges ; o.tone : teinte du papier
  K.pages = function (c, o) {
    o = o || {}; G.ctx = c; G.u = 1; CN.paper(c, o.tone);
    begin(3001); line([[52, 22], [54, 1058]], 3, o.margin || RED, 0.8); line([[1868, 22], [1866, 1058]], 3, o.margin || RED, 0.8);
  };
  // l'ombre de la gouttière, par-dessus l'image de la page
  K.gutter = function (c, a) { a = a === undefined ? 1 : a; const g = c.createLinearGradient(860, 0, 1060, 0); g.addColorStop(0, 'rgba(21,19,26,0)'); g.addColorStop(0.42, 'rgba(21,19,26,' + 0.1 * a + ')'); g.addColorStop(0.5, 'rgba(21,19,26,' + 0.4 * a + ')'); g.addColorStop(0.58, 'rgba(21,19,26,' + 0.1 * a + ')'); g.addColorStop(1, 'rgba(21,19,26,0)'); c.fillStyle = g; c.fillRect(860, 0, 200, 1080); };
  // le sol des héros, sur la page de gauche (l'ocre du grand livre) ; x0..x1, y0 = le haut, y1 = le bas
  K.ground = function (x0, x1, y0, y1, col, seed) {
    begin(seed || 3010); const n = Math.max(3, Math.round((x1 - x0) / 230)), top = [], bot = [];
    for (let i = 0; i <= n; i++) { const x = lerp(x0, x1, i / n); top.push([x, y0 + (i % 2 ? -9 : 8)]); bot.push([x, y1 + (i % 2 ? 9 : -7)]); }
    shape(top.concat(bot.reverse()), col || '#e3b54a', 5);
    CN.hatch(x0 + 60, y0 + 44, x1 - 60, y0 + 52, Math.round((x1 - x0) / 46), 26, 0.5, 2.2);
    CN.hatch(x0 + 90, y1 - 46, x1 - 80, y1 - 40, Math.round((x1 - x0) / 52), 26, 0.5, 2.2);
  };
  // le sol de nuage de la page de droite (le Paradis)
  K.cloudGround = function (x0, x1, y0, y1, seed, col) {
    begin(seed || 3020); const n = Math.round((x1 - x0) / 110), pts = [];
    for (let i = 0; i <= n; i++) { const x = lerp(x0, x1, i / n); pts.push([x, y0 + (i % 2 ? 22 : 0)]); if (i < n) pts.push([x + (x1 - x0) / n / 2, y0 - 14 + (i % 2 ? 22 : 0)]); }
    for (let i = n; i >= 0; i--) pts.push([lerp(x0, x1, i / n), y1 + (i % 2 ? 16 : 0)]);
    shape(pts, col || '#fbf6ea', 5);
    for (let i = 0; i < Math.round((x1 - x0) / 220); i++) { const cx = x0 + 120 + i * 220 + (hash(i, 7, seed || 1) - 0.5) * 60, cy = lerp(y0, y1, 0.42 + 0.3 * hash(i, 3, 9)); line([[cx - 46, cy], [cx - 23, cy - 14], [cx, cy], [cx + 23, cy - 14], [cx + 46, cy]], 2.4, '#a9a091', 0.8); }
  };

  // tourne la page : a = l'image d'avant, b = l'image d'après (deux toiles 1920 × 1080), k de 0 à 1.
  // La page de droite se lève, passe debout, et se rabat à gauche ; dessous, la page de droite suivante.
  K.flip = function (c, a, b, k) {
    const H = 1080, ang = E.io2(clamp(k, 0, 1)) * Math.PI, cs = Math.cos(ang), sn = Math.sin(ang), N = 80, front = cs >= 0, xe = 960 + 960 * cs, lf = 0.2;
    c.save(); c.setTransform(1, 0, 0, 1, 0, 0);
    c.drawImage(a, 0, 0, 960, H, 0, 0, 960, H);
    c.drawImage(b, 960, 0, 960, H, 960, 0, 960, H);
    // l'ombre de la page sur ce qu'elle survole
    const sw = 60 + 200 * sn, g = front ? c.createLinearGradient(xe, 0, xe + sw, 0) : c.createLinearGradient(xe, 0, xe - sw, 0);
    g.addColorStop(0, 'rgba(21,19,26,' + (0.34 * sn + 0.08) + ')'); g.addColorStop(1, 'rgba(21,19,26,0)'); c.fillStyle = g; if (front) c.fillRect(xe, 0, sw, H); else c.fillRect(xe - sw, 0, sw, H);
    // la page, en bandes : son bord libre se rapproche de nous
    const src = front ? a : b, w = 960 / N;
    for (let i = 0; i < N; i++) {
      const d0 = i * w, d1 = d0 + w, x0 = 960 + d0 * cs, x1 = 960 + d1 * cs, h = H * (1 + lf * sn * (d0 + d1) / 1920), y = 540 - h / 2;
      c.drawImage(src, front ? 960 + d0 : 960 - d1, 0, w, H, Math.min(x0, x1) - 0.4, y, Math.abs(x1 - x0) + 0.8, h);
    }
    // son ombrage : elle s'assombrit en se dressant, un reflet le long du pli
    const he = H * (1 + lf * sn), quad = () => { c.beginPath(); c.moveTo(960, 0); c.lineTo(xe, 540 - he / 2); c.lineTo(xe, 540 + he / 2); c.lineTo(960, H); c.closePath(); };
    const g2 = c.createLinearGradient(960, 0, xe, 0); g2.addColorStop(0, 'rgba(21,19,26,' + 0.5 * sn + ')'); g2.addColorStop(0.35, 'rgba(21,19,26,' + 0.22 * sn + ')'); g2.addColorStop(1, 'rgba(21,19,26,' + (front ? 0.06 : 0.2) * sn + ')'); quad(); c.fillStyle = g2; c.fill();
    // le bord libre et les deux tranches, à l'encre
    c.strokeStyle = INK; c.lineWidth = 5; c.lineJoin = 'round'; c.beginPath(); c.moveTo(960, -2); c.lineTo(xe, 540 - he / 2); c.lineTo(xe, 540 + he / 2); c.lineTo(960, H + 2); c.stroke();
    c.restore();
  };

  // ---------------------------------------------------------------- la boule de voyance (les pièces du jeu, empilées)
  // (x, y) = le centre du verre, r son rayon. o : mist (angle de la brume), light (0..1 : elle s'éclaire), glow (0..1 : halo et rayons),
  // num (le chiffre lu), numK (son surgissement), clock (1 → 0 : le décompte), tint (couleur de la brume troublée), shake
  K.ball = function (x, y, r, o) {
    o = o || {}; const c = G.ctx, k = r / 91, ox = x - 129 * k, oy = y - 112.5 * k, glow = o.glow || 0;
    const d = (n, al, kk) => { const im = CN.img && CN.img[n]; if (!im) return; c.save(); if (al !== undefined) c.globalAlpha *= al; if (kk) { c.translate(x, y); c.scale(kk, kk); c.translate(-x, -y); } c.drawImage(im, ox, oy, 256 * k, 256 * k); c.restore(); };
    if (glow > 0.01) {
      const g = c.createRadialGradient(x, y, r * 0.7, x, y, r * 2.1); g.addColorStop(0, rgba(YELLOW, 0.55 * glow)); g.addColorStop(1, rgba(YELLOW, 0)); c.fillStyle = g; c.beginPath(); c.arc(x, y, r * 2.1, 0, TAU); c.fill();
      d('boule_rayons', Math.min(1, glow * 1.4), 1 + 0.07 * Math.sin((o.t || 0) * 7));
    }
    d('boule_socle'); d('boule_verre');
    c.save(); c.beginPath(); c.arc(x, y - r * 0.005, r * 0.9, 0, TAU); c.clip();
    if (o.tint) { c.fillStyle = o.tint; c.globalAlpha = o.tintA === undefined ? 0.55 : o.tintA; c.fillRect(x - r, y - r, 2 * r, 2 * r); c.globalAlpha = 1; }
    const im = CN.img && CN.img.boule_brume; if (im) { c.save(); c.translate(x, y); c.rotate(o.mist || 0); c.globalAlpha *= (o.mistA === undefined ? 0.95 : o.mistA); c.drawImage(im, -140.5 * k, -120 * k, 256 * k, 256 * k); c.restore(); }
    if (o.light > 0.01) { c.fillStyle = rgba('#fff8e2', 0.9 * o.light); c.fillRect(x - r, y - r, 2 * r, 2 * r); }
    c.restore();
    if (o.num !== undefined && (o.numK === undefined || o.numK > 0.01)) K.num(String(o.num), x, y - r * 0.02, r * 1.25, { fill: o.numCol || INK, lw: r * 0.1, stroke: '#fff8e2', k: o.numK === undefined ? 1 : o.numK });
    d('boule_reflet', 0.9);
    // le décompte : un anneau rouge qui se vide autour du verre
    if (o.clock !== undefined) {
      c.save(); c.lineCap = 'round'; c.strokeStyle = INK; c.lineWidth = r * 0.2; c.beginPath(); c.arc(x, y, r * 1.2, -Math.PI / 2, -Math.PI / 2 + TAU * clamp(o.clock, 0.001, 1)); c.stroke();
      c.strokeStyle = o.clock < 0.34 ? '#d8392b' : RED; c.lineWidth = r * 0.11; c.beginPath(); c.arc(x, y, r * 1.2, -Math.PI / 2, -Math.PI / 2 + TAU * clamp(o.clock, 0.001, 1)); c.stroke(); c.restore();
    }
  };
  // l'éclat de la boule quand on la clique : k de 0 à 1
  K.sparkle = function (x, y, r, k, rot) { if (k <= 0 || k >= 1) return; const s = r * (0.5 + 0.9 * E.out3(k)); K.pic('boule_eclat', x, y, s, { alpha: 1 - k * k, rot: rot || 0 }); };

  // ---------------------------------------------------------------- le curseur (la main du joueur)
  // o.press (0..1 : il appuie), o.rip (0..1 : les ronds du clic), o.crown : c'est le Chef qui clique
  K.cursor = function (x, y, o) {
    o = o || {}; const c = G.ctx, s = (o.s || 2.5) * (1 - 0.13 * (o.press || 0));
    if (o.rip > 0 && o.rip < 1) for (let i = 0; i < 2; i++) { const q = clamp(o.rip * 1.25 - i * 0.25, 0, 1); if (q <= 0 || q >= 1) continue; const R = 18 + 84 * E.out3(q); c.save(); c.globalAlpha = (1 - q) * (1 - q); c.lineWidth = 11; c.strokeStyle = INK; c.beginPath(); c.arc(x, y, R, 0, TAU); c.stroke(); c.lineWidth = 5; c.strokeStyle = o.ripCol || YELLOW; c.beginPath(); c.arc(x, y, R, 0, TAU); c.stroke(); c.restore(); }
    if (o.alpha !== undefined && o.alpha <= 0.01) return;
    c.save(); if (o.alpha !== undefined) c.globalAlpha *= o.alpha; c.translate(x, y); c.scale(s, s);
    const path = () => { c.beginPath(); c.moveTo(0, 0); c.lineTo(0, 30); c.lineTo(7.5, 23.5); c.lineTo(13, 35.5); c.lineTo(18.5, 33); c.lineTo(13, 21.5); c.lineTo(23, 21.5); c.closePath(); };
    c.save(); c.translate(2.2, 3); path(); c.fillStyle = 'rgba(21,19,26,0.28)'; c.fill(); c.restore();
    path(); c.lineJoin = 'round'; c.lineWidth = 5.2; c.strokeStyle = INK; c.stroke(); c.fillStyle = '#fbf6ea'; c.fill();
    c.restore();
    if (o.crown) K.pic('picto_couronne', x + 34 * s / 2.5, y + 96 * s / 2.5, 46 * s / 2.5, { rot: 0.12 });
  };

  // ---------------------------------------------------------------- le plateau : la carte de l'étage, 7 × 7 cases
  K.ICON = { epee: 'picto_epee', coffre: 'case_coffre', inconnu: 'picto_inconnu', crane: 'picto_crane', nuee: 'case_nuee', cloche: 'case_cloche', autel: 'case_autel', hotel: 'picto_coeur', porte: 'etat_scelle', depart: 'picto_fleche', oeil: 'picto_oeil', secret: 'case_secret' };
  K.cell = (B, i, j) => [B.x + (i + 0.5) * B.s, B.y + (j + 0.5) * B.s];
  // la feuille sous les cases
  K.sheet = function (B, o) {
    o = o || {}; const c = G.ctx, m = B.s * 0.3, x = B.x - m, y = B.y - m, w = B.s * B.n + 2 * m;
    c.save(); c.fillStyle = 'rgba(21,19,26,0.2)'; c.fillRect(x + 12, y + 16, w, w); c.restore();
    begin(3100); K.panel(x, y, w, w, 16, o.col || '#e6d9b8', 6);
  };
  // une case. o.face (0 = dos sombre … 1 = face), o.icon, o.dim (traversée : l'image pâlit), o.here (la table y est),
  // o.hl (0..1 surlignée), o.hlCol, o.chef (vue du seul Chef : pointillés et petite couronne), o.lift, o.dark (0..1 : la nuit)
  K.tile = function (cx, cy, s, o) {
    o = o || {}; const c = G.ctx, f = o.face || 0, kx = Math.max(0.03, Math.abs(Math.cos(Math.PI * f))), front = f > 0.5, w = s * 0.88, lift = (o.lift || 0) + s * 0.16 * Math.sin(Math.PI * f);
    c.save(); c.translate(cx, cy - lift); c.scale(kx * (o.k === undefined ? 1 : o.k), o.k === undefined ? 1 : o.k);
    if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    begin(3110 + (o.seed || 0));
    if (lift > 1) { c.save(); c.fillStyle = 'rgba(21,19,26,0.22)'; c.fillRect(-w / 2 + 5, -w / 2 + 6 + lift, w, w); c.restore(); }
    if (!front) {
      K.panel(-w / 2, -w / 2, w, w, s * 0.1, o.backCol || mixc('#3b3843', '#1f1c2b', o.dark || 0), 4.2);
      shape([[0, -w * 0.2], [w * 0.2, 0], [0, w * 0.2], [-w * 0.2, 0]], null, 2.4, true, mixc('#5a5664', '#3a3650', o.dark || 0));
    } else {
      K.panel(-w / 2, -w / 2, w, w, s * 0.1, o.col || mixc('#f3ead3', '#8f8aa6', (o.dark || 0) * 0.75), 4.2);
      const ic = K.ICON[o.icon] || o.icon; if (ic) K.pic(ic, 0, 0, w * (o.iconK || 0.7), { alpha: o.dim ? 0.4 : 1 });
      if (o.chef) { c.save(); c.setLineDash([9, 7]); c.lineWidth = 4; c.strokeStyle = YELLOW; c.strokeRect(-w / 2 + 7, -w / 2 + 7, w - 14, w - 14); c.restore(); }
    }
    if (o.here) { begin(3190); shape(rr(-w / 2 - 3, -w / 2 - 3, w + 6, w + 6, s * 0.12), null, 7, true, RED); }
    c.restore();
    if (o.hl > 0.01) { c.save(); c.globalAlpha *= clamp(o.hl, 0, 1); c.translate(cx, cy - lift); const q = 1 + 0.05 * (o.hlPulse || 0); c.scale(q, q); begin(3195); shape(rr(-w / 2 - 6, -w / 2 - 6, w + 12, w + 12, s * 0.14), null, 12, true, INK); shape(rr(-w / 2 - 6, -w / 2 - 6, w + 12, w + 12, s * 0.14), null, 6, true, o.hlCol || YELLOW); c.restore(); }
    if (front && o.chef && kx > 0.6) K.pic('picto_couronne', cx - w * 0.36, cy - lift - w * 0.4, s * 0.34, { rot: -0.25 });
  };
  // le pion de la table : une épingle rouge, plantée en (x, y)
  K.pawn = function (x, y, s, o) {
    o = o || {}; const c = G.ctx; c.save(); c.translate(x, y - (o.dy || 0)); c.scale((o.k === undefined ? 1 : o.k) * (1 + (o.sq || 0) * 0.5), (o.k === undefined ? 1 : o.k) * (1 - (o.sq || 0)));
    begin(3198); const R = s * 0.24;
    shape([[0, 0], [-R * 0.78, -R * 1.5], [-R, -R * 2.3], [-R * 0.7, -R * 3.05], [0, -R * 3.35], [R * 0.7, -R * 3.05], [R, -R * 2.3], [R * 0.78, -R * 1.5]], RED, 4.5);
    blob(0, -R * 2.3, R * 0.42, R * 0.42, '#fbf6ea', 3, 12);
    c.restore();
  };
  // le compte des pas avant la Nuit : n empreintes, k faites ; au bout, le soleil devient l'éclipse
  K.pips = function (x, y, n, k, o) {
    o = o || {}; const c = G.ctx, gap = o.gap || 62, night = clamp(o.night || 0, 0, 1);
    for (let i = 0; i < n; i++) {
      const px = x + i * gap, done = clamp(k - i, 0, 1), py = y + (i % 2 ? 7 : -7); begin(3210 + i);
      c.save(); c.translate(px, py); c.rotate(0.35 * (i % 2 ? 1 : -1) + Math.PI / 2); const q = 1 + 0.35 * Math.sin(Math.PI * clamp(done, 0, 1)) * (done < 1 ? 1 : 0); c.scale(q, q);
      blob(0, 3, 9, 13, done > 0.5 ? INK : null, 3.2, 14); blob(0, -15, 6, 5, done > 0.5 ? INK : null, 3.2, 10);
      c.restore();
    }
    const sx = x + n * gap + 30;
    if (night < 0.5) K.pic('orbe_energie', sx, y, 78, { kx: Math.cos(night * Math.PI) }); else K.pic('etat_ombre', sx, y, 74, { kx: -Math.cos(night * Math.PI) });
  };

  // ---------------------------------------------------------------- vie, bulles
  // barre de vie : k de 0 à 1 ; o.h, o.flash (0..1 touché), o.gain (0..1 : elle vient de remonter), o.shield (chiffre d'Armure)
  K.hp = function (x, y, w, k, o) {
    o = o || {}; const c = G.ctx, h = o.h || 22; k = clamp(k, 0, 1); begin(3300 + (o.seed || 0));
    const p = rr(x - w / 2, y - h / 2, w, h, h * 0.42);
    shape(p, '#3a3640', 0);
    if (k > 0.005) { c.save(); CN.wpath(p, true, 0); c.clip(); c.fillStyle = o.gain ? mixc(RED, '#ff8a6a', o.gain) : RED; c.fillRect(x - w / 2, y - h / 2, w * k, h); if (o.flash) { c.fillStyle = rgba('#fff8e2', o.flash * 0.8); c.fillRect(x - w / 2, y - h / 2, w, h); } c.restore(); }
    G.n -= 1; shape(p, null, 4.2);
    K.pic('picto_coeur', x - w / 2 - 2, y, h * 1.9 * (1 + 0.25 * (o.gain || 0)));
    if (o.shield !== undefined && o.shieldK !== 0) { const sk = o.shieldK === undefined ? 1 : o.shieldK; c.save(); c.translate(x + w / 2 + 6, y - 2); c.scale(sk, sk); K.pic('ecu_armure', 0, 0, h * 2.5); K.num(String(o.shield), 0, -2, h * 1.25, { fill: '#fbf6ea', lw: 5 }); c.restore(); }
  };
  // bulle de parole (queue vers tx, ty) ou de pensée (o.think) ; o.k = surgissement ; fn dessine dedans (centre en x, y)
  K.bubble = function (x, y, w, h, tx, ty, o, fn) {
    o = o || {}; const k = o.k === undefined ? 1 : o.k; if (k <= 0.01) return; const c = G.ctx;
    c.save(); c.translate(tx, ty); c.scale(k, k); c.translate(-tx, -ty); if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    begin(o.seed || 3400); const fill = o.fill || '#fbf6ea';
    if (o.think) {
      const n = 22, pts = []; for (let i = 0; i < n; i++) { const a = i / n * TAU, q = 1 + 0.085 * Math.cos(a * 7 + 0.6); pts.push([x + Math.cos(a) * w / 2 * q, y + Math.sin(a) * h / 2 * q]); }
      const dx = tx - x, dy = ty - y, L = Math.hypot(dx, dy) || 1;
      [[0.9, 7], [0.76, 11], [0.6, 16]].forEach(q => blob(x + dx * q[0], y + dy * q[0], q[1], q[1] * 0.85, fill, 3.6, 12));
      shape(pts, fill, 4.6);
    } else {
      const p = rr(x - w / 2, y - h / 2, w, h, Math.min(w, h) * 0.26), up = ty < y, px = clamp(tx, x - w / 2 + 44, x + w / 2 - 44), tw = 20;
      // la queue s'insère dans le bord du bas (ou du haut) : un seul contour
      if (!up) p.splice(8, 0, [px + tw, y + h / 2], [tx, ty], [px - tw, y + h / 2]); else p.splice(16, 0, [px - tw, y - h / 2], [tx, ty], [px + tw, y - h / 2]);
      shape(p, fill, 4.6);
    }
    if (fn) fn();
    c.restore();
  };
  // un point d'interrogation ou d'exclamation qui surgit au-dessus d'une tête
  K.mark = function (ch, x, y, size, k, col) { if (k <= 0.01) return; K.num(ch, x, y - size * 0.12 * (1 - k), size, { fill: col || YELLOW, k: k, lw: size * 0.2 }); };

  // ---------------------------------------------------------------- les cartes à jouer du jeu
  // cls : rat, crapaud, hibou, serpent ; art : l'illustration ; o.cost, o.picto + o.val (l'effet en image), o.back, o.glow, o.kx
  K.card = function (cls, art, x, y, h, o) {
    o = o || {}; const c = G.ctx, k = h / 600; c.save(); c.translate(x, y); if (o.rot) c.rotate(o.rot); c.scale(k * (o.kx === undefined ? 1 : o.kx), k * (o.ky === undefined ? 1 : o.ky)); if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    if (o.shadow !== 0) { c.fillStyle = 'rgba(21,19,26,0.2)'; c.fillRect(-192 + 12, -300 + 16, 384, 600); }
    if (o.glow > 0.01) { c.save(); c.globalAlpha *= o.glow; c.fillStyle = YELLOW; c.fillRect(-192 - 16, -300 - 16, 384 + 32, 600 + 32); c.strokeStyle = INK; c.lineWidth = 6; c.strokeRect(-192 - 16, -300 - 16, 384 + 32, 600 + 32); c.restore(); }
    if (o.back || (o.kx !== undefined && o.kx < 0)) { const im = CN.img.carte_dos; if (im) c.drawImage(im, -192, -300, 384, 600); }
    else {
      const fr = CN.img['carte_cadre_' + cls]; if (fr) c.drawImage(fr, -192, -300, 384, 600);
      const a = CN.img['art_' + art]; if (a) c.drawImage(a, 30 - 192, 80 - 300, 324, 224);
      K.num(String(o.cost === undefined ? 1 : o.cost), 48 - 192, 45 - 300, 52, { fill: INK, lw: 0, body: true, weight: '700' });
      if (o.picto) { K.pic(o.picto, -70, 152, 150); K.num(String(o.val), 74, 156, 150, { fill: INK, lw: 0 }); }
    }
    c.restore();
  };
  // l'orbe d'énergie et son chiffre
  K.energy = function (x, y, h, n, o) { o = o || {}; K.pic('orbe_energie', x, y, h, { rot: o.rot || 0, kx: o.k, ky: o.k }); K.num(String(n), x, y, h * 0.36, { fill: INK, lw: 0, k: o.numK }); };
  // la bulle d'intention d'un ange : ce qu'il va faire au prochain tour (une épée et ses dégâts)
  K.intent = function (x, y, h, val, o) { o = o || {}; const c = G.ctx, k = o.k === undefined ? 1 : o.k; if (k <= 0.01) return; c.save(); c.translate(x, y + h * 0.5); c.scale(k, k); c.translate(-x, -y - h * 0.5); K.pic('bulle_intention', x, y, h); K.pic(o.picto || 'picto_epee', x - h * 0.27, y - h * 0.08, h * 0.56); K.num(String(val), x + h * 0.27, y - h * 0.08, h * 0.5, { fill: o.col || RED, lw: 0 }); c.restore(); };

  // ---------------------------------------------------------------- les héros dans la page
  // où flotte la couronne du Chef au-dessus de chaque animal (repère de la marionnette)
  K.TOP = { rat: [2, -176], toad: [0, -142], owl: [0, -190], snake: [30, -168], fish: [0, -112], dog: [30, -124] };
  // un héros : pl = { x, y, u, flip }, sa pose ; o.crown (0..1 : la couronne du Chef posée), o.shadow
  K.hero = function (n, pl, pose, o) {
    o = o || {}; if (o.shadow !== 0) A.shadow(pl.x, pl.y + 4, 46 * pl.u, 0.15);
    M.draw(n, pl, pose);
    if (o.crown > 0.01) { const p = M.local(Object.assign({ dy: (pose && pose.dy) || 0, lean: (pose && pose.lean) || 0, sq: (pose && pose.sq) || 0 }, pl), K.TOP[n]); K.crownAt(p[0], p[1] - (1 - o.crown) * 200, pl.u, o.t || 0, o.crown); }
  };
  // la couronne du Chef : celle du jeu, qui flotte et brille
  K.crownAt = function (x, y, u, t, k) { const b = 4 * Math.sin(t * 3.1); K.pic('picto_couronne', x, y + b, 74 * u, { rot: 0.05 * Math.sin(t * 2.3), alpha: clamp(k * 3, 0, 1) }); };
  // n'importe lequel des quatre : une ombre qui passe d'un animal à l'autre (on ne dit jamais lequel est possédé).
  // K.party (facultatif) : les quatre héros de la tablée, quand ce ne sont pas les quatre de base.
  K.anyone = function (x, y, u, t, o) {
    o = o || {}; const c = G.ctx, n = (K.party || A.HEROES)[Math.floor(t * (o.rate || 5)) % 4];
    const cv = CN.layer(() => { const pose = Object.assign({}, M.pose(n, o.kind || 'idle', t), o.pose || {}, o.horns ? { hornL: 1, hornR: 1 } : {}); M.draw(n, { x, y, u, flip: o.flip }, pose); });
    CN.tint(cv, o.col || '#1d1a23'); c.save(); if (o.alpha !== undefined) c.globalAlpha *= o.alpha; c.drawImage(cv, 0, 0); c.restore(); CN.release(cv);
    if (o.eyes) { const h = A.height[n] * u; [[-0.11, 0], [0.11, 0]].forEach(q => blob(x + (o.flip ? -1 : 1) * 12 * u + q[0] * 120 * u, y - h * 0.72, 7 * u, 4.5 * u, '#d8392b', 0, 10)); }
  };
  // petits effets : un cœur du jeu qui monte, un Z de sommeil, une goutte de sueur
  K.heartUp = function (x, y, size, k) { if (k <= 0 || k >= 1) return; K.pic('picto_coeur', x + 14 * Math.sin(k * 7), y - 110 * E.out2(k), size * (0.6 + 0.6 * E.out3(Math.min(1, k * 3))), { alpha: 1 - Math.pow(k, 3) }); };
  K.zed = function (x, y, size, k) { if (k <= 0 || k >= 1) return; K.num('z', x + 26 * k + 8 * Math.sin(k * 9), y - 90 * k, size * (0.6 + 0.8 * k), { fill: '#fbf6ea', alpha: 1 - k * k, lw: size * 0.16 }); };
  // ---------------------------------------------------------------- les cartes de tarot du jeu (les anges, Melchisédech)
  // name : une carte de cards.js ; o.time (repos animé), o.atk (temps de son attaque), o.ash (0..1 : elle part en cendres), o.flash
  const atkCv = {}; let ashCv = null;
  function ashed(src, a) {
    const cv = ashCv || (ashCv = CN.canvas(512, 800)), x = cv.getContext('2d'), cs = 32;
    x.setTransform(1, 0, 0, 1, 0, 0); x.globalAlpha = 1; x.globalCompositeOperation = 'source-over'; x.clearRect(0, 0, 512, 800); x.drawImage(src, 0, 0);
    x.globalCompositeOperation = 'destination-out';
    for (let j = 0; j < 25; j++) for (let i = 0; i < 16; i++) if (hash(i, j, 5) * 0.55 + (j / 25) * 0.45 < a * 1.25) x.fillRect(i * cs - 1, j * cs - 1, cs + 2, cs + 2);
    x.globalCompositeOperation = 'source-over';
    for (let j = 0; j < 25; j++) for (let i = 0; i < 16; i++) { const age = a * 1.25 - (hash(i, j, 5) * 0.55 + (j / 25) * 0.45); if (age > 0 && age < 0.36) { x.globalAlpha = 1 - age / 0.36; x.fillStyle = hash(i, j, 9) < 0.5 ? '#6f6878' : '#2a2730'; const s2 = 7 + 8 * hash(i, j, 2); x.fillRect(i * cs + cs / 2 + (hash(i, j, 3) - 0.5) * 150 * age, j * cs + age * age * 1500, s2, s2); } }
    x.globalAlpha = 1; return cv;
  }
  K.tarot = function (name, x, y, h, o) {
    o = o || {}; const c = G.ctx, k = h / 800; let cv;
    if (o.atk !== undefined) { cv = atkCv[name] || (atkCv[name] = CN.canvas(512, 800)); const x2 = cv.getContext('2d'); x2.setTransform(1, 0, 0, 1, 0, 0); x2.clearRect(0, 0, 512, 800); x2.save(); window.drawCard(name, x2, 'attack', o.time || 0, o.atk, 0); x2.restore(); }
    else cv = CN.card(name, o.time || 0, 1);
    if (o.ash > 0) cv = ashed(cv, o.ash);
    c.save(); c.translate(x, y); if (o.rot) c.rotate(o.rot); c.scale(k * (o.kx === undefined ? 1 : o.kx), k * (o.ky === undefined ? 1 : o.ky)); if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    if (o.shadow !== 0 && !(o.ash > 0)) { c.fillStyle = 'rgba(21,19,26,0.2)'; c.fillRect(-256 + 18, -400 + 22, 512, 800); }
    c.drawImage(cv, -256, -400);
    if (o.flash > 0.01) { c.globalAlpha *= clamp(o.flash, 0, 1); c.fillStyle = o.flashCol || '#fbf6ea'; c.fillRect(-248, -392, 496, 784); }
    c.restore();
  };
  // une Porte : (x, y) = le milieu du seuil, h sa hauteur ; o.open (0..1 : le battant pivote), o.glow (0..1 : la lumière derrière)
  K.door = function (x, y, h, o) {
    o = o || {}; const c = G.ctx, w = h * 0.6; begin(3500 + (o.seed || 0));
    shape([[x - w / 2 - 9, y], [x - w / 2 - 9, y - h - 9], [x + w / 2 + 9, y - h - 9], [x + w / 2 + 9, y]], INK, 4);
    shape([[x - w / 2, y], [x - w / 2, y - h], [x + w / 2, y - h], [x + w / 2, y]], mixc('#1d1a23', '#fff3c4', o.glow || 0), 0);
    const kx = Math.cos((o.open || 0) * 1.3); c.save(); c.translate(x - w / 2, y); c.scale(kx, 1);
    shape([[0, 0], [0, -h], [w, -h], [w, 0]], YELLOW, 5);
    shape([[w * 0.2, -h * 0.9], [w * 0.8, -h * 0.9], [w * 0.8, -h * 0.57], [w * 0.2, -h * 0.57]], null, 3.6);
    shape([[w * 0.2, -h * 0.44], [w * 0.8, -h * 0.44], [w * 0.8, -h * 0.1], [w * 0.2, -h * 0.1]], null, 3.6);
    dot(w * 0.84, -h * 0.5, h * 0.035);
    c.restore();
  };
  // un chemin en pointillés qui se trace : p de 0 à 1 ; rend le bout
  K.dash = function (pts, p, o) {
    o = o || {}; if (p <= 0) return null; const c = G.ctx, L = [0]; for (let i = 1; i < pts.length; i++) L.push(L[i - 1] + Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]));
    const d = L[L.length - 1] * clamp(p, 0, 1); let tip = pts[0], ang = 0;
    c.save(); c.lineCap = 'round'; c.lineJoin = 'round'; if (o.dash !== 0) c.setLineDash(o.dash || [22, 18]); c.lineWidth = o.lw || 8; c.strokeStyle = o.col || RED; if (o.alpha !== undefined) c.globalAlpha *= o.alpha; c.beginPath(); c.moveTo(pts[0][0], pts[0][1]);
    for (let i = 1; i < pts.length; i++) { ang = Math.atan2(pts[i][1] - pts[i - 1][1], pts[i][0] - pts[i - 1][0]); if (L[i] <= d) { c.lineTo(pts[i][0], pts[i][1]); tip = pts[i]; } else { const k = (d - L[i - 1]) / (L[i] - L[i - 1]); tip = [lerp(pts[i - 1][0], pts[i][0], k), lerp(pts[i - 1][1], pts[i][1], k)]; c.lineTo(tip[0], tip[1]); break; } }
    c.stroke(); c.restore();
    if (o.arrow) { c.save(); if (o.alpha !== undefined) c.globalAlpha *= o.alpha; c.translate(tip[0], tip[1]); c.rotate(ang); begin(3600); shape([[20, 0], [-14, -18], [-6, 0], [-14, 18]], o.col || RED, 4); c.restore(); }
    return [tip[0], tip[1], ang];
  };
  // deux épées qui se croisent (un combat) : k de 0 à 1
  K.clash = function (x, y, size, k) {
    if (k <= 0 || k >= 1) return; const c = G.ctx, s = 0.45 + 0.75 * E.back(Math.min(1, k * 3.2)), al = 1 - ss(0.7, 1, k);
    c.save(); c.globalAlpha *= al; begin(3610); CN.bang(x, y, size * 0.8 * s, YELLOW, 9, 0.3, 4);
    K.pic('picto_epee', x, y, size * s, { rot: -0.1 - 0.5 * (1 - Math.min(1, k * 3.2)) }); K.pic('picto_epee', x, y, size * s, { rot: 0.1 + 0.5 * (1 - Math.min(1, k * 3.2)), kx: -1 }); c.restore();
  };
  // pastille « oui » (verte, coche) ou « non » (rouge, croix)
  K.badge = function (kind, x, y, r, k) {
    if (k <= 0.01) return; const c = G.ctx; c.save(); c.translate(x, y); c.scale(k, k); begin(3620);
    blob(0, 0, r, r, kind === 'ok' ? GREEN : RED, 5, 26);
    c.lineCap = 'round'; c.lineJoin = 'round'; c.strokeStyle = '#fbf6ea'; c.lineWidth = r * 0.24; c.beginPath();
    if (kind === 'ok') { c.moveTo(-r * 0.46, 0); c.lineTo(-r * 0.12, r * 0.36); c.lineTo(r * 0.5, -r * 0.36); } else { c.moveTo(-r * 0.38, -r * 0.38); c.lineTo(r * 0.38, r * 0.38); c.moveTo(r * 0.38, -r * 0.38); c.lineTo(-r * 0.38, r * 0.38); }
    c.stroke(); c.restore();
  };
  // une paire d'yeux dans le noir : o.shut (0..1), o.red (possédé), o.look [dx, dy]
  K.eyes = function (x, y, r, o) {
    o = o || {}; const c = G.ctx, lk = o.look || [0, 0]; c.save(); if (o.alpha !== undefined) c.globalAlpha *= o.alpha;
    [-1, 1].forEach(s => { const ex = x + s * r * 1.4;
      if ((o.shut || 0) > 0.75) { c.strokeStyle = o.red ? '#d8392b' : '#f1e7cf'; c.lineWidth = r * 0.3; c.lineCap = 'round'; c.beginPath(); c.moveTo(ex - r, y); c.lineTo(ex + r, y); c.stroke(); return; }
      const ry = r * (1 - 0.8 * (o.shut || 0)); c.fillStyle = o.red ? '#e8472f' : '#f1e7cf'; c.beginPath(); c.ellipse(ex, y, r, ry, 0, 0, TAU); c.fill();
      c.fillStyle = '#15131a'; c.beginPath(); if (o.red) c.ellipse(ex + lk[0] * r * 0.3, y, r * 0.2, ry * 0.86, 0, 0, TAU); else c.ellipse(ex + lk[0] * r * 0.45, y + lk[1] * ry * 0.4, r * 0.45, Math.min(ry, r * 0.45), 0, 0, TAU); c.fill(); });
    c.restore();
  };
  // un trait de feutre sur la carte, qui se trace : pts, p de 0 à 1 ; rend le bout du trait
  K.pen = function (pts, p, col, lw, seed) {
    if (p <= 0) return null; const c = G.ctx, L = [0]; for (let i = 1; i < pts.length; i++) L.push(L[i - 1] + Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]));
    const d = L[L.length - 1] * clamp(p, 0, 1), out = [pts[0]]; let tip = pts[0];
    for (let i = 1; i < pts.length; i++) { if (L[i] <= d) { out.push(pts[i]); tip = pts[i]; } else { const k = (d - L[i - 1]) / (L[i] - L[i - 1]); tip = [lerp(pts[i - 1][0], pts[i][0], k), lerp(pts[i - 1][1], pts[i][1], k)]; out.push(tip); break; } }
    if (out.length > 1) { begin(seed || 3700); c.save(); c.globalAlpha *= 0.92; CN.withAmp(3.2, () => line(out, (lw || 9) / G.lwk, col, 3.2)); c.restore(); }
    return tip;
  };
})();
