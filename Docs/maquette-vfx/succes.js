// Icônes des succès Steam (26 décembre) : onze petites cartes carrées, dans la DA du jeu (cards.js : contour noir tremblé, aplats, papier crème, cadre double).
// Une idée pour toute la série : tant que le succès n'est pas gagné, tout dort (image grise, les yeux fermés) ; quand on le gagne, tout se réveille (couleurs, yeux ouverts).
// Règles de Steam (« Step by Step: Achievements », relue le 26 décembre) : PNG carré de 256 x 256 ; la version gagnée en couleur, l'autre en gris ;
// fichiers <NOM D'API>_ACHIEVED.png et <NOM D'API>_UNACHIEVED.png, que Steam range tout seul à l'import groupé (Bulk Import/Export).
// Steam les montre surtout en 64 x 64 : gros traits, un seul sujet par image, aucun mot (sept langues).
//   node succes.js <dossier de sortie> [PREMIERE_PARTIE,MOULIN,…]
// Sortent en plus, pour les regarder et rien d'autre (ne pas les donner à Steam) : regarder/planche.png, toute la série en 256, 64 et 32 pixels ; regarder/apercu.jpg, avec les noms.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
// nom d'API, titre, ce qu'il faut faire : les mêmes que dans SteamService.cs et Docs/STEAM.md ; ici ils ne servent qu'à l'aperçu
const SUCCES = [
  ['PREMIERE_PARTIE', 'Première page', 'Finir une partie.'], ['VICTOIRE_RESTES', 'Les Restes l’emportent', 'Battre Melchisedec avec la table.'], ['VICTOIRE_POSSEDE', 'Le pain est servi', 'Gagner en étant le possédé.'],
  ['EXORCISTE', 'Délivrance', 'Démasquer le possédé au tribunal.'], ['POISSON', 'Le bocal', 'Débloquer le Poisson.'], ['CHIEN', 'Sous la table', 'Débloquer le Chien.'],
  ['COUP_DU_SIECLE', 'Le coup du siècle', 'Faire le plus gros coup de la partie.'], ['MOULIN', 'Le moulin', 'Jouer le plus de cartes en un tour dans la partie.'], ['EN_LIGNE', 'Autour de la table', 'Finir une partie en ligne avec des amis.'],
  ['QUATRE_HEROS', 'Toute la ménagerie', 'Gagner avec le Rat, le Crapaud, le Hibou et le Serpent.'], ['TOUTES_PAGES', 'Le Livre ouvert', 'Ouvrir toutes les Pages du Livre.']];
const b64 = (f, mime) => 'data:' + mime + ';base64,' + fs.readFileSync(f).toString('base64');

// ------------------------------------------------------------------ dans la page : tout se dessine dans un carré de 256 x 256
function atelier() {
  const K = window.inkKit, { INK, CREAM, RED, BLUE, YELLOW, FLESH, GREEN } = K, TAU = Math.PI * 2;
  const BLANC = '#fff8e6', NUIT = '#231b2c', EAU = '#bcd3e0', CIEL = '#a5c8bd', CROUTE = '#d6923a', MIE = '#f2cf85', BOIS = '#d9a860', BRUN = '#8a5a34';
  // Le crayon : comme inkKit, mais les points passent d'abord par le repère courant. Le trait garde donc la même épaisseur et le même tremblé à toutes les tailles.
  function crayon(ctx, graine) {
    const r = K.rnd(graine); let M = [1, 0, 0, 1, 0, 0];
    const P = (x, y) => [M[0] * x + M[2] * y + M[4], M[1] * x + M[3] * y + M[5]], k = () => Math.hypot(M[0], M[1]), ep = (lw, d) => (lw === undefined ? d : lw) * c.gros;
    const c = {
      r, ctx, P, k, gros: 1,   // gros : tous les traits d'un dessin d'un coup, plus fins ou plus épais
      // repère : (x, y) où se pose le point (ox, oy) du dessin, à l'échelle s, tourné de a
      dans(x, y, s, a, ox, oy, fn) { const v = M, q = P(x, y), ca = Math.cos(a) * s, sa = Math.sin(a) * s, N = [v[0] * ca + v[2] * sa, v[1] * ca + v[3] * sa, -v[0] * sa + v[2] * ca, -v[1] * sa + v[3] * ca]; M = [N[0], N[1], N[2], N[3], q[0] - N[0] * ox - N[2] * oy, q[1] - N[1] * ox - N[3] * oy]; fn(); M = v; },
      forme(pts, col, lw) { K.shape(ctx, r, pts.map(p => P(p[0], p[1])), col, ep(lw, 7)); },
      trait(pts, lw, col) { K.line(ctx, r, pts.map(p => P(p[0], p[1])), ep(lw, 5), col || INK, 1); },
      // une courbe souple qui passe par les points (Catmull-Rom)
      souple(pts, n) { const o = []; n = n || 8; for (let i = 0; i < pts.length - 1; i++) { const a = pts[Math.max(0, i - 1)], b = pts[i], d = pts[i + 1], e = pts[Math.min(pts.length - 1, i + 2)]; for (let j = 0; j < n; j++) { const t = j / n, t2 = t * t, t3 = t2 * t; o.push([0, 1].map(q => 0.5 * (2 * b[q] + (d[q] - a[q]) * t + (2 * a[q] - 5 * b[q] + 4 * d[q] - e[q]) * t2 + (3 * b[q] - a[q] - 3 * d[q] + e[q]) * t3))); } } o.push(pts[pts.length - 1]); return o; },
      // un trait d'un seul geste, sans tremblé (fils, vapeur, fumée)
      fil(pts, lw, col) { ctx.beginPath(); c.souple(pts).forEach((p, i) => { const q = P(p[0], p[1]); i ? ctx.lineTo(q[0], q[1]) : ctx.moveTo(q[0], q[1]); }); ctx.lineWidth = ep(lw, 5); ctx.strokeStyle = col || INK; ctx.lineCap = ctx.lineJoin = 'round'; ctx.stroke(); },
      // un œil fermé dans le noir : un arc, rien d'autre
      clos(x, y, R, lw, col) { c.fil([[x - R, y - R * 0.1], [x - R * 0.6, y + R * 0.38], [x, y + R * 0.56], [x + R * 0.6, y + R * 0.38], [x + R, y - R * 0.1]], lw, col); },
      // une forme aux bords souples, sans tremblé
      doux(pts, col, lw) { ctx.beginPath(); pts.forEach((p, i) => { const q = P(p[0], p[1]); i ? ctx.lineTo(q[0], q[1]) : ctx.moveTo(q[0], q[1]); }); ctx.closePath(); if (col) { ctx.fillStyle = col; ctx.fill(); } const e = ep(lw, 7); if (e) { ctx.lineWidth = e; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.stroke(); } },
      // un rond à la main : il ondule un peu, lentement, au lieu de trembler à chaque pas (à 64 pixels, le tremblé des ronds devient une corde)
      rond(x, y, rx, ry, col, lw) {
        ry = ry === undefined ? rx : ry; const R = Math.min(rx, ry) * k(), am = Math.min(1.15, R * 0.05), f = [r() * TAU, r() * TAU, r() * TAU]; ctx.beginPath();
        for (let i = 0; i < 64; i++) { const a = i / 64 * TAU, d = am * (0.55 * Math.sin(2 * a + f[0]) + 0.5 * Math.sin(3 * a + f[1]) + 0.35 * Math.sin(5 * a + f[2])) / k(), q = P(x + Math.cos(a) * (rx + d), y + Math.sin(a) * (ry + d)); i ? ctx.lineTo(q[0], q[1]) : ctx.moveTo(q[0], q[1]); }
        ctx.closePath(); if (col) { ctx.fillStyle = col; ctx.fill(); } const e = ep(lw, 6); if (e) { ctx.lineWidth = e; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.stroke(); }
      },
      // hachures d'encre
      hach(x0, y0, x1, y1, n, len, a, lw, col) { ctx.strokeStyle = col || INK; ctx.lineWidth = ep(lw, 3); ctx.lineCap = 'round'; for (let i = 0; i < n; i++) { const t = n > 1 ? i / (n - 1) : 0, l = len * (0.6 + r() * 0.6), x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t, p = P(x, y), q = P(x + Math.cos(a) * l, y + Math.sin(a) * l); ctx.beginPath(); ctx.moveTo(p[0], p[1]); ctx.lineTo(q[0], q[1]); ctx.stroke(); } },
      rogne(pts, fn) { ctx.save(); ctx.beginPath(); pts.forEach((p, i) => { const q = P(p[0], p[1]); i ? ctx.lineTo(q[0], q[1]) : ctx.moveTo(q[0], q[1]); }); ctx.closePath(); ctx.clip(); fn(); ctx.restore(); },
      // l'œil en amande de Melchisedec ; w, h : demi-largeur et demi-hauteur. Fermé : le pli de la paupière et ses cils, à l'encre sur sa peau (peau), ou en crème dans le noir (sans peau)
      amande(x, y, w, h, iris, a, fente, ouvert, lw, peau) {
        lw = lw || 5; c.dans(x, y, 1, a || 0, 0, 0, () => {
          if (!ouvert) {
            const t = peau ? INK : CREAM; if (peau) c.forme([[-w, 0], [-w * 0.55, h * 0.62], [0, h * 0.86], [w * 0.55, h * 0.62], [w, 0], [w * 0.5, -h * 0.55], [0, -h * 0.8], [-w * 0.5, -h * 0.55]], peau, 0);
            c.fil([[-w, -h * 0.05], [-w * 0.6, h * 0.42], [0, h * 0.62], [w * 0.6, h * 0.42], [w, -h * 0.05]], lw, t); (w > 20 ? [-0.66, -0.23, 0.23, 0.66] : [-0.5, 0, 0.5]).forEach(u => c.fil([[u * w, h * (0.62 - 0.52 * u * u)], [u * w * 1.26, h * (1.32 - 0.62 * u * u)]], lw * 0.8, t)); return;
          }
          c.forme([[-w, 0], [-w * 0.55, -h * 0.8], [0, -h], [w * 0.55, -h * 0.8], [w, 0], [w * 0.55, h * 0.8], [0, h], [-w * 0.55, h * 0.8]], BLANC, lw);
          c.rond(0, 0, h * 0.78, h * 0.78, iris || RED, lw * 0.6); if (fente) c.rond(0, 0, h * 0.2, h * 0.6, INK, 0); else c.rond(0, 0, h * 0.36, h * 0.36, INK, 0);
          c.rond(-h * 0.3, -h * 0.34, h * 0.15, h * 0.15, BLANC, 0);
        });
      },
      // l'œil rond des héros ; peau : la couleur de la paupière quand il dort ; fente : la pupille du possédé
      oeil(x, y, R, peau, ouvert, iris, lw, fente) {
        lw = lw || 4.5; if (!ouvert) { c.rond(x, y, R, R, peau, lw); c.trait([[x - R * 0.92, y + R * 0.05], [x - R * 0.4, y + R * 0.42], [x + R * 0.4, y + R * 0.42], [x + R * 0.92, y + R * 0.05]], lw); return; }
        c.rond(x, y, R, R, BLANC, lw); c.rond(x, y, R * 0.66, R * 0.66, iris || YELLOW, lw * 0.6); if (fente) c.rond(x, y, R * 0.16, R * 0.56, INK, 0); else c.rond(x + R * 0.06, y, R * 0.32, R * 0.32, INK, 0); c.rond(x - R * 0.22, y - R * 0.28, R * 0.13, R * 0.13, BLANC, 0);
      },
    };
    return c;
  }
  // le fond : un aplat, et un soleil de rayons ton sur ton
  function fond(c, col, clair, cx, cy, n, alpha) {
    const x = c.ctx; x.fillStyle = col; x.fillRect(0, 0, 256, 256); if (!clair) return; x.save(); x.globalAlpha = alpha === undefined ? 1 : alpha; x.fillStyle = clair; n = n || 12;
    for (let i = 0; i < n; i++) { const a = (i + 0.25) / n * TAU, d = Math.PI / n * 0.5; x.beginPath(); x.moveTo(cx, cy); x.lineTo(cx + Math.cos(a - d) * 400, cy + Math.sin(a - d) * 400); x.lineTo(cx + Math.cos(a + d) * 400, cy + Math.sin(a + d) * 400); x.closePath(); x.fill(); } x.restore();
  }
  // les pointes d'or et de rouge du soleil de Melchisedec
  function soleil(c, cx, cy, r0, l1, l2, n, lw) { const d = Math.PI / n * 0.92; for (let k = 1; k >= 0; k--) for (let i = k; i < n; i += 2) { const a = i / n * TAU - Math.PI / 2, l = i % 2 ? l2 : l1; c.forme([[cx + Math.cos(a - d) * r0, cy + Math.sin(a - d) * r0], [cx + Math.cos(a) * l, cy + Math.sin(a) * l], [cx + Math.cos(a + d) * r0, cy + Math.sin(a + d) * r0]], i % 2 ? RED : YELLOW, lw); } }
  // le cadre double des cartes du jeu : papier, gros trait, papier, petit trait
  const DEDANS = 20;
  function cadre(c) {
    const x = c.ctx; x.fillStyle = CREAM; x.beginPath(); x.rect(0, 0, 256, 256); x.rect(DEDANS, DEDANS, 256 - 2 * DEDANS, 256 - 2 * DEDANS); x.fill('evenodd');
    const g = c.gros; c.gros = 1; c.forme([[9, 9], [247, 9], [247, 247], [9, 247]], null, 6.5); c.forme([[DEDANS, DEDANS], [256 - DEDANS, DEDANS], [256 - DEDANS, 256 - DEDANS], [DEDANS, 256 - DEDANS]], null, 3.6); c.gros = g;
  }

  // ------------------------------------------------------------------ les héros, repris de leurs cartes (repère de cards.js)
  const rat = (c, o) => {
    c.forme([[172, 262], [206, 208], [290, 200], [346, 238], [400, 282], [394, 304], [328, 322], [232, 332], [182, 310]], FLESH);
    [-1.3, 0, 1.3].forEach(i => c.trait([[376, 296], [424, 300 + i * 22]], 3));
    c.rond(204, 236, 36, 36, FLESH, 6); c.rond(206, 239, 18, 18, RED, 4);
    c.oeil(300, 252, 29, FLESH, o); c.rond(402, 290, 16, 15, INK, 0); c.trait([[318, 306], [356, 308], [380, 300]], 4); c.forme([[338, 308], [347, 332], [358, 307]], BLANC, 3.5);
    c.forme([[182, 240], [168, 162], [126, 142], [192, 134], [246, 194]], RED); c.rond(124, 144, 17, 17, YELLOW, 5); c.forme([[236, 200], [262, 122], [318, 100], [300, 152], [306, 214]], BLUE); c.rond(322, 98, 17, 17, YELLOW, 5);
  };
  const couronne = (c, x, y, k, a) => c.dans(x, y, k, a || 0, 256, 232, () => { c.forme([[196, 232], [184, 156], [222, 194], [256, 134], [290, 194], [328, 156], [316, 232]], YELLOW); c.rond(256, 208, 12, 12, RED, 4); });
  const crapaud = (c, o) => {
    c.rond(256, 332, 156, 96, GREEN, 7); c.trait([[116, 342], [190, 386], [256, 396], [322, 386], [396, 342]], 5.5); c.rond(236, 318, 7, 7, INK, 0); c.rond(276, 318, 7, 7, INK, 0);
    [[150, 338, 11], [178, 322, 7], [364, 338, 10]].forEach(q => c.rond(q[0], q[1], q[2], q[2], null, 3)); c.oeil(166, 256, 52, GREEN, o); c.oeil(346, 256, 52, GREEN, o); couronne(c, 256, 242, 1, 0);
  };
  const hibou = (c, o) => {
    c.forme([[160, 250], [138, 134], [204, 192], [256, 182], [308, 192], [374, 134], [352, 250], [340, 320], [256, 356], [172, 320]], FLESH);
    c.oeil(206, 256, 52, FLESH, o); c.oeil(306, 256, 52, FLESH, o); c.forme([[236, 288], [256, 340], [276, 288]], YELLOW, 5);
    c.forme([[202, 196], [216, 144], [296, 144], [310, 196]], RED, 6); c.forme([[216, 144], [230, 108], [282, 108], [296, 144]], YELLOW, 6); c.forme([[230, 108], [256, 66], [282, 108]], RED, 6); c.rond(256, 60, 14, 14, YELLOW, 4.5);
  };
  const serpent = (c, o, cou) => {
    if (cou) { const q = c.souple(cou), n = q.length, k = c.k(), L = 33, bord = m => q.map((p, i) => { const a = q[Math.max(0, i - 1)], b = q[Math.min(n - 1, i + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1; return [p[0] - m * (b[1] - a[1]) / l * L, p[1] + m * (b[0] - a[0]) / l * L]; }); c.doux(bord(1).concat(bord(-1).reverse()), BLUE); let s = 0; for (let i = 1; i < n; i++) { s += Math.hypot(q[i][0] - q[i - 1][0], q[i][1] - q[i - 1][1]); if (s > 15 / k) { s = 0; c.dans(q[i][0], q[i][1], 1, Math.atan2(q[i][1] - q[i - 1][1], q[i][0] - q[i - 1][0]), 0, 0, () => c.rond(0, 0, 4.6 / k, 3 / k, YELLOW, 0)); } } }
    [[[418, 266], [458, 274], [488, 252]], [[458, 274], [486, 298]]].forEach(q => c.trait(q, 4.5, RED));
    c.forme([[288, 226], [340, 206], [404, 222], [436, 258], [398, 298], [336, 306], [288, 284]], BLUE); c.oeil(350, 252, 29, BLUE, o); c.rond(414, 252, 5, 5, INK, 0);
    c.forme([[262, 208], [216, 172], [262, 144], [330, 144], [398, 158], [452, 196], [398, 218], [330, 212]], YELLOW, 6); c.forme([[296, 154], [308, 104], [368, 108], [380, 160]], RED, 6);
  };
  const chien = (c, o) => {
    c.forme([[156, 204], [112, 216], [84, 304], [124, 338], [164, 270]], BLUE); c.forme([[356, 204], [400, 216], [428, 304], [388, 338], [348, 270]], RED);
    c.forme([[152, 200], [360, 200], [380, 296], [340, 366], [172, 366], [132, 296]], FLESH); c.rond(196, 254, 49, 46, BLUE, 5); c.oeil(196, 254, 31, BLUE, o); c.oeil(316, 254, 31, FLESH, o);
    c.forme([[206, 318], [306, 318], [292, 356], [220, 356]], INK, 4); if (o) c.forme([[238, 334], [274, 334], [278, 372], [256, 386], [234, 372]], RED, 5);
    c.rond(256, 304, 70, 36, BLANC, 6); c.rond(256, 284, 28, 19, INK, 0); c.trait([[256, 300], [256, 326]], 4);
    const q = Math.PI / 4, dome = (a0, a1) => { const p = []; for (let i = 0; i <= 8; i++) { const a = a0 + (a1 - a0) * i / 8; p.push([256 - Math.cos(a) * 88, 206 - Math.sin(a) * 80]); } return p; };
    [[0, q, RED], [q, 2 * q, YELLOW], [2 * q, 3 * q, BLUE], [3 * q, 4 * q, RED]].forEach(w => c.forme(dome(w[0], w[1]).concat([[256, 206]]), w[2], 5)); c.trait(dome(0, Math.PI), 6); c.forme([[188, 200], [324, 200], [302, 226], [256, 234], [210, 226]], BLUE, 5.5);
    c.trait([[256, 128], [256, 96]], 7); c.dans(256, 92, 1, o ? -0.13 : 0.03, 256, 92, () => { c.rond(204, 92, 50, 16, YELLOW, 5.5); c.rond(308, 92, 50, 16, RED, 5.5); c.rond(256, 92, 13, 13, BLANC, 5); });
  };
  const poisson = (c, o) => {
    c.forme([[180, 420], [126, 362], [148, 420], [124, 482]], YELLOW); c.forme([[214, 372], [232, 316], [300, 326], [300, 366]], YELLOW, 6);
    c.forme([[168, 420], [206, 370], [270, 352], [334, 374], [370, 420], [334, 466], [270, 488], [206, 470]], RED, 7); c.forme([[236, 474], [250, 512], [290, 498], [288, 478]], YELLOW, 5);
    [202, 230].forEach(x => c.trait([[x, 396], [x + 13, 420], [x, 446]], 4)); c.forme([[290, 434], [250, 440], [240, 470], [284, 460]], BLUE, 5); c.oeil(314, 406, 29, RED, o); if (o) c.rond(366, 432, 9, 11, INK, 0); else c.trait([[352, 442], [366, 438]], 5);
    c.forme([[250, 366], [284, 288], [322, 376]], BLUE, 6); c.forme([[238, 360], [328, 368], [330, 388], [236, 380]], YELLOW, 5); c.rond(284, 284, 13, 13, YELLOW, 4.5);
  };

  // ------------------------------------------------------------------ les onze images. o : gagné (1) ou pas encore (0)
  // c.cadre() pose le cadre : ce qui est dessiné après passe par-dessus. Sans cet appel, le cadre vient à la fin.
  const S = {};
  // Première page : la lettrine du Livre, et ce qui regarde dessous
  S.PREMIERE_PARTIE = (c, o) => {
    fond(c, BLUE, '#3b64aa', 128, 128, 12);
    c.dans(127, 130, 1, -0.07, 0, 0, () => {
      c.forme([[-76, -96], [74, -96], [74, 94], [-76, 94]], NUIT); c.amande(44, 63, 29, 16, RED, -0.83, 1, o, o ? 3 : 4.5);
      c.forme([[-76, -96], [74, -96], [74, 6], [-6, 94], [-76, 94]], BLANC); c.trait([[-59, -92], [-59, 90]], 3, RED);
      c.doux(c.souple([[74, 6], [32, 5], [-15, 14]]).concat(c.souple([[-15, 14], [-15, 54], [-6, 94]])), '#e2cf9f', 6.5); c.hach(-2, 26, 30, 26, 5, 13, 2.3, 3, '#b39b63');
      const x = c.ctx, q = c.P(-6, -37); x.save(); x.translate(q[0], q[1]); x.rotate(-0.07); x.font = '108px Lettrine'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.lineJoin = 'round'; x.strokeStyle = INK; x.lineWidth = 9; x.strokeText('M', 0, 0); x.fillStyle = RED; x.fillText('M', 0, 0); x.restore();
      [[-46, -27, 24], [-46, -30, 42], [-46, -26, 60], [-46, -32, 78]].forEach(l => c.trait([[l[0], l[2]], [l[1], l[2]]], 5));
    });
  };
  // Les Restes l'emportent : l'as d'épées du tarot, la couronne de Melchisedec percée ; ils sont quatre à tenir l'épée
  S.VICTOIRE_RESTES = (c, o) => {
    fond(c, CREAM, '#dfc78a', 128, 110, 14);
    // les quatre bras, un de chaque bord
    c.forme([[8, 204], [110, 218], [110, 244], [8, 244]], BLUE, 6.5); [28, 52, 76].forEach(x => c.rond(x, 224 + (x - 28) * 0.08, 8, 5, YELLOW, 0));
    c.forme([[248, 182], [146, 200], [146, 224], [248, 222]], RED, 6.5); c.forme([[8, 160], [110, 176], [110, 202], [8, 198]], GREEN, 6.5); c.forme([[248, 142], [146, 160], [146, 184], [248, 180]], YELLOW, 6.5);
    c.cadre();
    c.rond(128, 104, 56, 12, '#9c6d1b', 6.5);
    c.forme([[112, 46], [128, 10], [144, 46], [145, 150], [111, 150]], BLANC, 7.5); c.trait([[128, 42], [128, 90]], 3.6);
    c.forme([[72, 108], [58, 62], [86, 86], [99, 58], [113, 94], [143, 94], [157, 58], [170, 86], [198, 62], [184, 108], [158, 122], [128, 126], [98, 122]], YELLOW, 7.5); c.amande(128, 106, 22, 13.5, RED, 0, 1, o, 4.5, '#efc258');
    c.forme([[84, 138], [172, 138], [174, 156], [82, 156]], YELLOW, 7.5); c.rond(128, 147, 5, 5, RED, 0);
    // les quatre pattes, l'une sur l'autre
    const poing = (y, w, col) => { c.rond(128, y, w, 14, col, 7); [-13, 1, 15].forEach(d => c.trait([[128 + d, y - 6], [128 + d, y + 6]], 3.4)); };
    c.rond(128, 232, 34, 14, BLUE, 7); [112, 128, 144].forEach(x => c.rond(x, 232, 6, 4, YELLOW, 0)); poing(211, 28, BLANC); poing(190, 31, GREEN); poing(170, 28, FLESH);
  };
  // Le pain est servi : la miche ouvre l'œil
  S.VICTOIRE_POSSEDE = (c, o) => {
    fond(c, NUIT, '#4a1f26', 128, 124, 12);
    if (o) [86, 128, 170].forEach((x, i) => c.fil([[x, 62], [x + 8, 53], [x - 6, 43], [x + 4, i === 1 ? 26 : 32]], 6, RED));
    c.rond(128, 176, 102, 44, BLANC, 7); c.rond(128, 173, 78, 30, '#dccb9f', 4);
    c.forme([[38, 142], [48, 106], [82, 82], [128, 74], [174, 82], [208, 106], [218, 142], [204, 170], [166, 184], [90, 184], [52, 170]], CROUTE, 8);
    c.rogne([[42, 142], [52, 108], [84, 86], [128, 78], [172, 86], [204, 108], [214, 142], [200, 168], [164, 180], [92, 180], [56, 168]], () => { c.forme([[34, 134], [50, 98], [84, 76], [128, 68], [174, 76], [208, 98], [216, 122], [172, 98], [128, 90], [84, 98]], MIE, 0); c.hach(66, 178, 200, 174, 15, 18, -1.3, 3.2, BRUN); });
    [[70, 0], [186, 0]].forEach(q => c.dans(q[0], 130, 1, 0.42, 0, 0, () => c.doux(c.souple([[0, -28], [9, 0], [0, 28]]).concat(c.souple([[0, 28], [-9, 0], [0, -28]])), MIE, 5.5)));
    c.amande(128, 131, 41, 27, RED, 0, 1, o, 7, '#e3a851');
    [[38, 208, 5], [58, 218, 4], [212, 210, 5], [194, 220, 4]].forEach(q => c.rond(q[0], q[1], q[2], q[2] * 0.8, CROUTE, 3.5));
  };
  // Délivrance : les ciseaux du tribunal coupent les fils du possédé
  S.EXORCISTE = (c, o) => {
    fond(c, YELLOW, '#edc667', 128, 176, 12);
    // les fils : tendus tant qu'on ne l'a pas démasqué, coupés net ensuite
    if (!o) [[84, 64, 96], [128, 128, 106], [172, 192, 96]].forEach(q => c.fil([[q[0], 14], [q[1], q[2]]], 5));
    else { [[88, 44], [128, 46], [166, 40]].forEach(q => c.fil([[q[0], 14], [q[0] + 1, q[1]]], 5)); c.fil([[128, 108], [125, 99], [133, 91], [128, 83]], 5); c.fil([[64, 96], [54, 90], [52, 80], [40, 80], [36, 90]], 5); }
    [[86, 130, -1], [170, 130, 1]].forEach(q => c.forme([[q[0], q[1] + 8], [q[0] + q[2] * 20, q[1] - 8], [q[0] + q[2] * 23, q[1] - 36], [q[0] + q[2] * 3, q[1] - 22], [q[0] - q[2] * 14, q[1] - 2]], BLANC, 6.5));
    c.forme([[128, 104], [164, 122], [190, 162], [206, 248], [50, 248], [66, 162], [92, 122]], RED, 8); c.rogne([[128, 90], [128, 256], [36, 256], [58, 158], [88, 116]], () => c.forme([[134, 101], [134, 254], [50, 248], [66, 162], [92, 122]], BLUE, 8)); c.trait([[128, 106], [128, 134]], 6); c.hach(70, 186, 60, 236, 6, 17, 0.2, 3.2); c.hach(188, 186, 197, 236, 6, 17, 2.95, 3.2);
    c.rond(128, 184, 48, 48, INK, 0);
    if (o) { c.oeil(107, 174, 20, INK, 1, RED, 4); c.oeil(149, 174, 20, INK, 1, RED, 4); c.rond(128, 211, 10, 12, BLANC, 0); c.rond(128, 212, 5.5, 7.5, INK, 0); }
    else { [106, 150].forEach(x => c.clos(x, 170, 15, 5.5, CREAM)); c.doux(c.souple([[96, 194], [128, 208], [160, 194]]).concat(c.souple([[160, 194], [128, 227], [96, 194]])), CREAM, 0); [112, 128, 144].forEach(x => c.trait([[x, 200], [x, 218]], 3)); }
    c.cadre();
    c.dans(158, 66, 1, 0.02, 0, 0, () => { const e = o ? 0.09 : 0.27; [[e, 1], [-e, -1]].forEach(q => c.dans(0, 0, 1, q[0], 0, 0, () => { c.forme([[-98, q[1]], [-72, -10], [4, -10], [18, -5], [18, 9], [2, 10], [-72, 9]], BLANC, 6.5); c.trait([[14, 0], [32, 12 * q[1]]], 15); c.trait([[14, 0], [32, 12 * q[1]]], 6, RED); c.rond(52, 21 * q[1], 22, 16, RED, 6.5); c.rond(52, 21 * q[1], 10, 6, YELLOW, 5); })); c.rond(5, 0, 6, 6, YELLOW, 4.5); });
  };
  // Le bocal
  S.POISSON = (c, o) => {
    fond(c, GREEN, '#639068', 128, 132, 12);
    c.forme([[70, 216], [186, 216], [194, 244], [62, 244]], RED, 6.5); [84, 106, 128, 150, 172].forEach(x => c.rond(x, 228, 4.5, 4.5, YELLOW, 0));
    c.rond(128, 132, 98, 92, '#f6efdc', 0);
    const bord = []; for (let i = 0; i < 48; i++) { const a = i / 48 * TAU; bord.push([128 + Math.cos(a) * 97, 132 + Math.sin(a) * 91]); }
    c.rogne(bord, () => { c.forme([[10, 94], [54, 88], [90, 96], [128, 89], [168, 96], [204, 88], [246, 94], [246, 240], [10, 240]], EAU, 5); [[52, 124, 72, 122], [186, 184, 206, 182], [62, 188, 86, 190]].forEach(q => c.trait([[q[0], q[1]], [q[2], q[3]]], 3.4, '#7fa3b8')); });
    c.rogne(bord, () => c.dans(126, 146, 0.69, o ? -0.07 : 0.06, 248, 420, () => poisson(c, o)));
    if (o) [[204, 126, 5], [208, 106, 7.5]].forEach(q => c.rond(q[0], q[1], q[2], q[2], '#f6efdc', 4.5));
    c.rond(128, 132, 98, 92, null, 8); c.fil([[48, 112], [43, 134], [48, 158]], 5, BLANC); c.fil([[196, 184], [184, 198]], 5, BLANC);
    c.rond(128, 44, 60, 11, '#f6efdc', 7);
  };
  // Sous la table : la casquette à hélice soulève la nappe
  S.CHIEN = (c, o) => {
    fond(c, '#2c2340', '#3d3258', 128, 160, 12);
    c.dans(128, 236, 0.57, 0, 256, 372, () => chien(c, o));
    c.forme([[10, 10], [246, 10], [246, 38], [10, 38]], BOIS, 7); c.trait([[40, 29], [96, 28]], 3, BRUN); c.trait([[150, 29], [210, 28]], 3, BRUN);
    c.forme([[10, 36], [246, 36], [246, 172], [230, 154], [224, 114], [208, 80], [174, 58], [128, 50], [82, 58], [48, 80], [32, 114], [26, 154], [10, 172]], BLANC, 7);
    c.fil([[12, 56], [60, 50], [94, 45]], 5, RED); c.fil([[162, 45], [196, 50], [244, 56]], 5, RED); [[36, 40, 24, 150], [64, 40, 50, 74], [192, 40, 206, 74], [220, 40, 232, 150]].forEach(q => c.trait([[q[0], q[1]], [q[2], q[3]]], 5, RED)); [[90, 0], [126, 1]].forEach(q => { c.trait([[12, q[0]], [38 - 7 * q[1], q[0] - 3]], 5, RED); c.trait([[218 + 7 * q[1], q[0] - 3], [244, q[0]]], 5, RED); });
  };
  // Le coup du siècle : la patte du Crapaud, si fort que ça sort du cadre, et les plumes qui volent
  S.COUP_DU_SIECLE = (c, o) => {
    const X = 158, Y = 112; fond(c, RED, '#d6583f', X, Y, 14); c.cadre();
    const etoile = (n, r0, r1, col, lw, d) => { const p = []; for (let i = 0; i < n * 2; i++) { const a = i / (n * 2) * TAU + d, l = i % 2 ? r0 : r1 * (0.88 + 0.24 * c.r()); p.push([X + Math.cos(a) * l, Y + Math.sin(a) * l]); } c.forme(p, col, lw); };
    etoile(12, 68, 106, YELLOW, 7.5, 0.26); etoile(11, 52, 76, BLANC, 5.5, 0.12);
    [[48, 46, -0.9], [206, 216, 2.5], [96, 218, -2.7]].forEach(q => c.dans(q[0], q[1], 1, q[2], 0, 0, () => { c.forme([[-4, 28], [-14, 4], [-11, -20], [0, -31], [11, -20], [14, 4], [4, 28]], BLANC, 6); c.trait([[0, 26], [0, -16]], 3.6); }));
    c.dans(122, 128, 1.02, 1.22, 0, 0, () => {
      c.forme([[-30, 44], [32, 44], [48, 220], [-46, 220]], GREEN, 7.5); c.forme([[-44, 62], [46, 62], [52, 94], [-50, 94]], BLUE, 7); [-28, 0, 28].forEach(x => c.rond(x, 78, 6, 6, YELLOW, 0));
      c.forme([[-58, -14], [58, -14], [62, 26], [42, 56], [-38, 56], [-60, 28]], GREEN, 7.5); c.hach(20, 46, 50, 34, 4, 12, -1.9, 3.2);
      [-45, -15, 15, 45].forEach((x, i) => { const y = [-4, 0, 0, -4][i]; c.forme([[x - 16, 14], [x - 17, -30 + y], [x - 11, -44 + y], [x, -49 + y], [x + 11, -44 + y], [x + 17, -30 + y], [x + 16, 14], [x + 8, 22], [x - 8, 22]], GREEN, 7); c.trait([[x - 6, -33 + y], [x + 6, -33 + y]], 4, '#a9c79f'); });
      c.forme([[-66, 6], [-50, -4], [-10, 10], [14, 14], [24, 26], [14, 40], [-16, 40], [-56, 34]], GREEN, 7.5); c.trait([[4, 22], [14, 26]], 4, '#a9c79f');
    });
  };
  // Le moulin : ses ailes sont des cartes
  S.MOULIN = (c, o) => {
    fond(c, CIEL, '#bad7cc', 128, 108, 12);
    c.forme([[182, 70], [186, 60], [196, 58], [203, 50], [214, 55], [224, 59], [228, 70]], BLANC, 5); c.forme([[28, 160], [32, 150], [42, 148], [48, 141], [58, 146], [66, 150], [70, 160]], BLANC, 5);
    c.forme([[8, 212], [70, 204], [150, 212], [248, 202], [248, 250], [8, 250]], YELLOW, 6.5); c.hach(30, 228, 66, 228, 4, 15, 0.5, 3.2); c.hach(190, 226, 226, 226, 4, 15, 0.5, 3.2);
    c.forme([[98, 132], [158, 132], [178, 244], [78, 244]], BLANC, 7.5); [[102, 162, 118, 162], [142, 178, 162, 178], [92, 198, 106, 198], [152, 208, 168, 208]].forEach(q => c.trait([[q[0], q[1]], [q[2], q[3]]], 3.6)); c.forme([[112, 244], [112, 206], [120, 194], [136, 194], [144, 206], [144, 244]], INK, 5);
    c.forme([[84, 138], [100, 94], [128, 72], [156, 94], [172, 138]], RED, 7.5);
    c.cadre();
    [RED, BLUE, GREEN, YELLOW].forEach((col, i) => c.dans(128, 112, 1, i * TAU / 4 + 0.42, 0, 0, () => { c.trait([[0, 0], [0, -40]], 9); c.forme([[-24, -25], [24, -25], [24, -96], [-24, -96]], BLANC, 7.5); c.forme([[-14, -35], [14, -35], [14, -86], [-14, -86]], col, 4); c.forme([[0, -75], [8, -60.5], [0, -46], [-8, -60.5]], BLANC, 3.4); }));
    c.rond(128, 112, 22, 22, YELLOW, 7); c.amande(128, 112, 15, 10, RED, 0, 1, o, 4, '#efc258');
  };
  // Autour de la table : quatre paires d'yeux autour d'une bougie, et l'une des quatre n'est pas une amie
  S.EN_LIGNE = (c, o) => {
    fond(c, '#4a3b6b', '#584880', 128, 168, 16);
    const yeux = (x, y, d, R, fente) => [-1, 1].forEach(m => { if (o) c.oeil(x + m * d, y, R, INK, 1, fente ? RED : YELLOW, 3.4, fente); else c.clos(x + m * d, y, R * 0.95, 5, CREAM); });
    // au fond, le Crapaud et le Hibou
    c.forme([[42, 190], [54, 136], [48, 108], [52, 82], [68, 66], [106, 66], [122, 82], [124, 108], [118, 136], [126, 190]], '#1d3326', 6); couronne(c, 87, 72, 0.34, -0.05); yeux(87, 91, 17, 13);
    c.forme([[130, 190], [138, 136], [132, 108], [128, 50], [150, 72], [168, 68], [186, 72], [208, 50], [204, 108], [198, 136], [212, 190]], '#3f2b28', 6); c.forme([[151, 72], [156, 50], [180, 50], [185, 72]], RED, 6); c.forme([[156, 50], [168, 27], [180, 50]], YELLOW, 6); c.rond(168, 25, 6, 6, RED, 4); yeux(168, 92, 18, 14, 1);
    if (o) { c.rond(128, 158, 36, 36, YELLOW, 0); c.rond(128, 158, 25, 25, '#f6dd9a', 0); }
    // sur les côtés, le Rat et le Serpent
    c.forme([[-4, 250], [10, 208], [22, 192], [20, 166], [34, 150], [62, 150], [76, 166], [74, 192], [86, 210], [96, 250]], '#33293f', 6); c.rond(19, 160, 10, 10, '#33293f', 5.5); c.rond(77, 160, 10, 10, '#33293f', 5.5);
    c.forme([[50, 160], [30, 154], [18, 128], [32, 114], [46, 126], [54, 148]], RED, 6); c.forme([[46, 160], [66, 154], [80, 126], [68, 110], [54, 124], [44, 148]], BLUE, 6); c.rond(31, 112, 7, 7, YELLOW, 4.5); c.rond(69, 108, 7, 7, YELLOW, 4.5); yeux(48, 176, 13, 10);
    c.forme([[160, 250], [172, 212], [186, 194], [182, 168], [196, 152], [222, 152], [236, 168], [232, 194], [246, 210], [260, 250]], '#182743', 6); c.forme([[164, 160], [180, 144], [208, 139], [238, 144], [254, 160], [230, 168], [188, 168]], YELLOW, 6); c.forme([[188, 146], [193, 118], [225, 118], [230, 146]], RED, 6); yeux(209, 181, 13, 10);
    // la table, la bougie, les cartes
    c.rond(128, 240, 128, 34, BOIS, 7.5); if (o) c.rond(128, 232, 66, 14, '#f0cd84', 0);
    [[76, 224, -0.16, BLUE], [180, 224, 0.16, GREEN]].forEach(q => c.dans(q[0], q[1], 1, q[2], 0, 0, () => { c.forme([[-16, -10], [16, -10], [18, 11], [-18, 11]], BLANC, 5.5); c.forme([[-7, -4], [7, -4], [8, 5], [-8, 5]], q[3], 0); }));
    c.rond(128, 226, 23, 7, YELLOW, 6); c.forme([[118, 176], [138, 176], [139, 224], [117, 224]], BLANC, 6.5); c.trait([[124, 184], [124, 202]], 3.4);
    if (o) { c.doux(c.souple([[128, 130], [139, 152], [136, 168], [128, 173], [120, 168], [117, 152], [128, 130]]), YELLOW, 6); c.doux(c.souple([[128, 146], [133, 158], [128, 168], [123, 158], [128, 146]]), RED, 0); } else { c.trait([[128, 176], [128, 168]], 4.5); c.fil([[128, 162], [134, 150], [122, 138], [130, 124]], 5, CREAM); }
  };
  // Toute la ménagerie : les quatre premiers héros
  S.QUATRE_HEROS = (c, o) => {
    const x = c.ctx; [[0, 0, YELLOW, '#edc667'], [128, 0, RED, '#d6583f'], [0, 128, BLUE, '#3b64aa'], [128, 128, GREEN, '#639068']].forEach(q => { x.save(); x.beginPath(); x.rect(q[0], q[1], 128, 128); x.clip(); fond(c, q[2], q[3], q[0] + (q[0] ? 54 : 74), q[1] + (q[1] ? 54 : 74), 10); x.restore(); });
    c.gros = 0.8; c.trait([[128, 18], [128, 238]], 8.5); c.trait([[18, 128], [238, 128]], 8.5);
    c.dans(75, 78, 0.33, 0, 268, 222, () => rat(c, o)); c.dans(182, 78, 0.32, 0, 256, 284, () => crapaud(c, o)); c.dans(74, 184, 0.34, 0, 256, 214, () => hibou(c, o)); c.dans(186, 172, 0.35, 0, 346, 204, () => serpent(c, o, [[336, 270], [268, 306], [262, 352], [320, 384], [322, 450]]));
    c.gros = 1;
  };
  // Le Livre ouvert, et l'œil qui en sort
  S.TOUTES_PAGES = (c, o) => {
    fond(c, BLUE, '#3b64aa', 128, 92, 12); c.cadre();
    if (o) soleil(c, 128, 92, 43, 83, 70, 16, 5.5); c.rond(128, 92, 47, 47, YELLOW, 7.5); c.rond(128, 92, 35, 35, '#233f78', 5.5); c.amande(128, 92, 30, 18, RED, 0, 1, o, 5.5);
    c.forme([[18, 160], [128, 176], [238, 160], [244, 232], [128, 246], [12, 232]], RED, 7.5);
    [-1, 1].forEach(m => { const X = u => 128 + m * u; [[14, 4], [7, 2], [0, 0]].forEach((d, i) => c.forme([[X(0), 172 + d[0]], [X(26), 154 + d[0]], [X(62), 148 + d[0]], [X(99 + d[1]), 155 + d[0]], [X(101 + d[1]), 214 + d[0]], [X(64), 208 + d[0]], [X(28), 214 + d[0]], [X(0), 230 + d[0]]], i === 2 ? BLANC : '#dcc894', i === 2 ? 7 : 5)); [[170, 24, 84], [185, 24, 88], [200, 24, 72]].forEach(l => c.fil([[X(l[1]), l[0] + 4], [X((l[1] + l[2]) / 2), l[0] - 4], [X(l[2]), l[0] - 2]], 4.6)); });
    c.trait([[128, 172], [128, 232]], 5.5);
  };

  // ------------------------------------------------------------------ le rendu : dessiné quatre fois trop grand, puis réduit
  let papier = null; window.pose = async u => { papier = new Image(); papier.src = u; await papier.decode(); };
  const ORDRE = Object.keys(S);
  const toile = n => { const t = document.createElement('canvas'); t.width = t.height = n; return t; };
  const moitie = t => { const n = toile(t.width / 2), x = n.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(t, 0, 0, n.width, n.width); return n; };
  window.icone = (nom, gagne) => {
    const t = toile(1024), x = t.getContext('2d'); x.scale(4, 4); K.setAmp(1.5); const c = crayon(x, 4001 + 131 * ORDRE.indexOf(nom));
    let pose = 0; c.cadre = () => { pose = 1; cadre(c); }; S[nom](c, gagne ? 1 : 0); if (!pose) cadre(c);
    // le grain du papier, léger, sur toute l'image
    x.save(); x.globalCompositeOperation = 'multiply'; x.globalAlpha = 0.5; x.drawImage(papier, 300, 120, 800, 800, 0, 0, 256, 256); x.restore();
    const f = moitie(moitie(t)); if (gagne) return f;
    // la version grise : un mélange des trois couleurs qui garde rouge, vert et bleu bien distincts, puis un contraste un peu éteint
    const y = f.getContext('2d'), d = y.getImageData(0, 0, 256, 256), p = d.data; for (let i = 0; i < p.length; i += 4) { const g = p[i] * 0.52 + p[i + 1] * 0.4 + p[i + 2] * 0.08; p[i] = p[i + 1] = p[i + 2] = Math.round(26 + g * 0.74); } y.putImageData(d, 0, 0); return f;
  };
  // la planche de contrôle : chaque icône en 256, 64 et 32 pixels, sur le bleu nuit de Steam
  window.planche = (noms, petits) => {
    const col = 6, L = 256 + 14, H = 256 * 2 + 14 + (petits ? 84 : 6), rang = Math.ceil(noms.length / col), t = document.createElement('canvas'); t.width = col * L + 14; t.height = rang * H + 14; const x = t.getContext('2d'); x.fillStyle = '#1b2838'; x.fillRect(0, 0, t.width, t.height); x.imageSmoothingQuality = 'high';
    noms.forEach((n, i) => { const X = 14 + (i % col) * L, Y = 14 + Math.floor(i / col) * H; [1, 0].forEach(g => { const f = window.icone(n, g); x.drawImage(f, X, Y + (g ? 0 : 262)); if (petits) { const m = moitie(moitie(f)), q = moitie(m); x.drawImage(m, X + (g ? 0 : 132), Y + 526); x.drawImage(q, X + (g ? 72 : 204), Y + 526); } }); }); return t;
  };
}

(async () => {
  const out = process.argv[2], choix = process.argv[3] ? process.argv[3].split(',') : null; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERREUR', e.message)); p.on('console', m => console.log(m.text()));
  await p.setContent('<html><head><style>@font-face{font-family:Lettrine;src:url(' + b64(path.join(UNITY, 'Art/Fonts/UnifrakturCook-Bold.ttf'), 'font/ttf') + ')}</style></head><body></body></html>');
  await p.evaluate(async () => { await document.fonts.load('40px Lettrine', 'M'); await document.fonts.ready; });
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') }); await p.evaluate(atelier); await p.evaluate(u => window.pose(u), b64(path.join(HERE, 'outils/papier.png'), 'image/png'));
  const noms = choix || SUCCES.map(q => q[0]), voir = path.join(out, 'regarder'), ecrit = (f, u) => fs.writeFileSync(f, Buffer.from(u.split(',')[1], 'base64')), im = {}; fs.mkdirSync(voir, { recursive: true });
  for (const n of noms) for (const g of [1, 0]) { const f = n + (g ? '_ACHIEVED' : '_UNACHIEVED') + '.png'; im[f] = await p.evaluate(([n, g]) => window.icone(n, g).toDataURL('image/png'), [n, g]); ecrit(path.join(out, f), im[f]); }
  ecrit(path.join(voir, 'planche.png'), await p.evaluate(n => window.planche(n, true).toDataURL('image/png'), noms));
  // l'aperçu : chaque succès, gagné puis pas encore, avec son titre
  const q = await b.newPage({ viewport: { width: 980, height: 600 }, deviceScaleFactor: 2 }), police = (n, f) => '@font-face{font-family:' + n + ';src:url(' + b64(path.join(UNITY, 'Art/Fonts', f), 'font/ttf') + ')}';
  await q.setContent('<html><head><style>' + police('Titre', 'MelchisedecTitre-SemiBold.ttf') + police('Texte', 'MelchisedecTexte-Medium.ttf') + '*{margin:0}body{width:908px;padding:34px 36px 40px;background:#efe4c8;color:#15131a;font:17px/1.3 Texte}h1{font:34px/1.15 Titre}h1+p{margin:6px 0 26px}main{display:grid;grid-template-columns:repeat(3,268px);gap:28px 52px}img{width:128px;height:128px;display:block}div{display:flex;gap:12px}h2{font:22px/1.2 Titre;margin-top:9px}</style></head><body><h1>Les onze succès de Melchisedec</h1><p>À gauche, gagné. À droite, pas encore : tout dort.</p><main>'
    + SUCCES.filter(s => noms.includes(s[0])).map(s => '<section><div><img src="' + im[s[0] + '_ACHIEVED.png'] + '"><img src="' + im[s[0] + '_UNACHIEVED.png'] + '"></div><h2>' + s[1] + '</h2><p>' + s[2] + '</p></section>').join('') + '</main></body></html>');
  await q.evaluate(() => document.fonts.ready); await q.screenshot({ path: path.join(voir, 'apercu.jpg'), type: 'jpeg', quality: 92, fullPage: true });
  await b.close(); console.log(noms.length * 2 + ' icônes dans ' + out);
})();
