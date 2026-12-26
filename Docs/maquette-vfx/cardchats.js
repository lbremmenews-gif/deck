// « La Boîte de Schrödinger » (Loïc, 26 décembre : « un événement qui fait que toutes les cartes du jeu, comme dans la vidéo TikTok, soient
// remplacées par des chats »). Chaque carte garde SA scène de cardart.js : le même geste, le même objet, le même ange, joués par un chat. On
// reconnaît donc sa carte du premier coup d'œil. À charger après cards.js, familiersanim.js et cardart.js.
//   window.drawCatArt(ctx, id) : la carte en chat, dans le repère 324 x 224 de cardart.js.
//   window.catEyes(id)         : où sont les yeux ouverts de cette carte (le jeu y pose des pupilles qui suivent la souris).
// Un chat par héros : le Rat en chat roux (le bouffon : son bonnet EST ses oreilles), le Crapaud en gros matou vert couronné, le Hibou en chat
// crème mitré, le Serpent en chat long, le Poisson en poisson-chat, le Chien en chat noir qui se fait passer pour un chien, Melchisedec en
// chat à un œil. Les seize dessins de la vidéo (Docs/reseaux/videos/chats.js) servent aux cartes qui n'ont pas de héros.
(function () {
  const K = window.inkKit, A = window.cardArtKit, CAT = window.cardCats;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const { S, G, NIGHT, PAPER, SHADE, WATER, GLASS, at, limb, dot, tri, paper, raye, rayeLimb } = A;
  const OR = '#e8943a', GRIS = '#8b8794', NUIT = '#34313b', ROSE = '#e7a08c';

  // ---------- les yeux : dessinés entiers, et notés (le jeu y pose des pupilles vivantes) ----------
  // Ronds francs, pas tremblés : à six pixels, le tremblé fait un œil sale. o.pup : 1 = une pupille ronde de chat curieux ; o.fente : en fente.
  let NOTES = null, TETE = 0;
  const rond = (c, x, y, rx, ry, col, lw) => { c.beginPath(); c.ellipse(x, y, rx, ry, 0, 0, Math.PI * 2); c.fillStyle = col; c.fill(); if (lw) { c.lineWidth = lw; c.strokeStyle = INK; c.stroke(); } };
  function oeil(c, r, x, y, rad, o) {
    const iris = o.iris || YELLOW, pup = rad * 0.56 * (o.pup || 1), lx = (o.lx || 0) * rad * 0.3, ly = (o.ly || 0) * rad * 0.3;
    rond(c, x, y, rad, rad, iris, 3.4);
    if (o.fente) rond(c, x + lx, y + ly, rad * 0.2, rad * 0.74, INK); else rond(c, x + lx, y + ly, pup, pup * 1.06, INK);
    rond(c, x + lx - rad * 0.2, y + ly - rad * 0.24, rad * 0.17, rad * 0.17, CREAM);
    if (NOTES) NOTES.push({ m: c.getTransform(), x, y, rad: rad - 1.7, iris, poil: o.poil || NUIT, trait: o.trait || CREAM, sourcil: o.sourcil || null, fente: o.fente ? 1 : 0, tete: TETE, large: o.fente ? 0 : o.pup || 1, vu: photo(c, x, y, rad - 1.7, o.sourcil) });
  }
  // les points d'un œil (dans son repère), sauf ceux que son sourcil couvre
  const POINTS = []; for (let i = 0; i < 24; i++) [0.35, 0.68, 0.94].forEach(q => POINTS.push([Math.cos(i / 12 * Math.PI) * q, Math.sin(i / 12 * Math.PI) * q]));
  function photo(c, x, y, rad, sourcil) {
    const m = c.getTransform();
    return POINTS.map(q => {
      const lx = x + q[0] * rad, ly = y + q[1] * rad;
      if (sourcil) { const a = sourcil[0], b = sourcil[1], ux = b[0] - a[0], uy = b[1] - a[1], t = Math.max(0, Math.min(1, ((lx - a[0]) * ux + (ly - a[1]) * uy) / (ux * ux + uy * uy))); if (Math.hypot(lx - a[0] - ux * t, ly - a[1] - uy * t) < 4.6) return null; }
      const px = Math.round(m.a * lx + m.c * ly + m.e), py = Math.round(m.b * lx + m.d * ly + m.f); return [px, py, pixel(c, px, py)];
    });
  }
  const pixel = (c, x, y) => { if (x < 0 || y < 0 || x >= c.canvas.width || y >= c.canvas.height) return -1; const d = c.getImageData(x, y, 1, 1).data; return d[0] << 16 | d[1] << 8 | d[2]; };

  const sourcil = (e, i) => [[e + (i ? 12 : -12), -19], [e + (i ? -9 : 9), -11]];

  // ---------- la tête : deux oreilles, deux yeux, un nez, des moustaches (repère de chats.js : crâne de 42 x 34 autour de 0, 0) ----------
  // o : col (poil), clair (museau), iris, gros (taille des yeux), pup, fente, lx, ly (regard, de -1 à 1), dir (de -1 à 1 : la face se tourne),
  //     mad (sourcils), dort (yeux clos), rit (yeux plissés), bouche ('v' content, 'o' miaou, 'cri' gueule ouverte, 'blep' bout de langue, 'non'),
  //     raies, taches, oreille (couleur du dedans), oreilles (function : les remplace), coiffe (function : posée entre les oreilles)
  function tete(c, r, x, y, k, rot, o) {
    o = o || {};
    at(c, x, y, rot || 0, k, () => {
      TETE++;
      const col = o.col || NUIT, sombre = col === NUIT || col === INK, trait = sombre ? CREAM : INK, d = o.dir || 0, dx = 7 * d;
      if (o.oreilles) o.oreilles(c, r);
      else [-1, 1].forEach(s => { K.shape(c, r, [[s * 11, -26], [s * 34, -53], [s * 40, -11]], col, 4.5); K.shape(c, r, [[s * 20, -28], [s * 32, -43], [s * 34, -20]], o.oreille || ROSE, 0); });
      K.blob(c, r, 0, 0, 42, 34, col, 4.5);
      if (o.capuche) o.capuche(c, r);
      if (o.raies) { [[-10, -32, -6, -20], [0, -34, 0, -20], [10, -32, 6, -20]].forEach(q => K.line(c, r, [[q[0] + dx * 0.5, q[1]], [q[2] + dx * 0.6, q[3]]], 3.6, INK, 0.2)); }
      if (o.taches) [[-26, -16, 5], [27, -14, 4.5], [0, -25, 4.5], [-34, 6, 4], [34, 8, 4]].forEach(q => K.blob(c, r, q[0], q[1], q[2], q[2], o.taches, 0));
      const clair = o.clair === undefined ? CREAM : o.clair;
      if (clair) { K.blob(c, r, dx - 8, 16, 12, 9.5, clair, 0); K.blob(c, r, dx + 8, 16, 12, 9.5, clair, 0); }
      const ex = [-17 + dx * 1.05, 17 + dx * 0.75], gr = 12.5 * (o.gros || 1), t2 = clair ? INK : trait;
      if (o.dort) ex.forEach(e => K.line(c, r, [[e - 10, -3], [e, 3], [e + 10, -3]], 4, trait, 0.2));
      else if (o.rit) ex.forEach(e => K.line(c, r, [[e - 10, 1], [e, -6], [e + 10, 1]], 4, trait, 0.2));
      else ex.forEach((e, i) => oeil(c, r, e, -4, gr * (d && (d > 0) === (i === 1) ? 0.93 : 1), { iris: o.iris, pup: o.pup, fente: o.fente, lx: (o.lx || 0) + d * 0.6, ly: o.ly || 0, poil: o.poil || col, trait, sourcil: o.mad ? sourcil(e, i) : null }));
      if (o.mad && !o.dort) ex.forEach((e, i) => K.line(c, r, sourcil(e, i), 5, trait, 0.2));
      const b = o.bouche || 'v';
      if (b === 'cri') { K.shape(c, r, [[dx - 15, 15], [dx + 15, 15], [dx + 11, 31], [dx - 11, 31]], INK, 3); K.shape(c, r, [[dx - 7, 29], [dx, 23], [dx + 7, 29], [dx + 6, 31], [dx - 6, 31]], RED, 0); [-10, 10].forEach(q => tri(c, r, [dx + q - 4, 15], [dx + q + 4, 15], [dx + q, 24], '#fffdf4', 1.6)); }
      else if (b === 'o') { K.blob(c, r, dx, 25, 7.5, 8.5, RED, 3); }
      else if (b === 'non') K.line(c, r, [[dx - 11, 25], [dx, 20], [dx + 11, 25]], 3, t2, 0.2);
      else { K.line(c, r, [[dx - 11, 20], [dx - 5, 24], [dx, 17], [dx + 5, 24], [dx + 11, 20]], 2.8, t2, 0.2); if (b === 'blep') K.shape(c, r, [[dx - 4.5, 22], [dx + 4.5, 22], [dx + 4, 31], [dx - 4, 31]], RED, 2.2); }
      K.shape(c, r, [[dx - 5.5, 8.5], [dx + 5.5, 8.5], [dx, 15]], RED, 2);
      if (!o.imberbe) [-1, 1].forEach(s => [0, 1, 2].forEach(i => K.line(c, r, [[dx * 0.6 + s * 22, 13 + i * 5], [dx * 0.4 + s * 55, 7 + i * 8]], 2, INK, 0.3)));
      if (o.coiffe) o.coiffe(c, r);
    });
  }

  // ---------- les morceaux communs ----------
  const queue = (c, r, pts, w, col, raies) => { limb(c, r, pts, w, col); if (raies) for (let i = 1; i < pts.length; i++) { const a = pts[i - 1], b = pts[i], u = 0.55, x = a[0] + (b[0] - a[0]) * u, y = a[1] + (b[1] - a[1]) * u, L = Math.hypot(b[0] - a[0], b[1] - a[1]), nx = -(b[1] - a[1]) / L, ny = (b[0] - a[0]) / L; K.line(c, r, [[x - nx * w * 0.5, y - ny * w * 0.5], [x + nx * w * 0.5, y + ny * w * 0.5]], 3, INK, 0.1); } };
  // une patte de devant posée au bout d'une manche : le coussin, deux petits traits pour les doigts
  const coussin = (c, r, x, y, ang, col, k) => at(c, x, y, ang, k || 1, () => { K.blob(c, r, 1, 0, 7.6, 6.6, col, 2.8); [-2.4, 2.4].forEach(d => K.line(c, r, [[5, d], [9, d]], 1.7, INK, 0.1)); });
  const pied = (c, r, x, y, col) => { K.blob(c, r, x + 2, y, 8.5, 5.2, col, 2.8); [3, 6].forEach(d => K.line(c, r, [[x + d, y - 1], [x + d + 1, y + 3]], 1.4, INK, 0.1)); };
  const bras = (c, r, x, y, ang, len, col, hand, hold) => {
    const ex = x + Math.cos(ang) * len, ey = y + Math.sin(ang) * len;
    if (col === 'raye') rayeLimb(c, r, [[x, y], [ex, ey]], 9); else limb(c, r, [[x, y], [ex, ey]], 8, col);
    coussin(c, r, ex, ey, ang, hand);
    if (hold) at(c, ex, ey, ang, 1, () => hold(c, r));
  };
  CAT.arm = (c, r, x, y, ang, len, col, hand, hold) => bras(c, r, x, y, ang, len, col, hand === FLESH ? OR : hand, hold);

  // ---------- le Rat, en chat roux : la capuche du bouffon a la forme de ses oreilles, un grelot à chaque pointe ----------
  const capuche = {
    oreilles: (c, r) => [[-1, RED], [1, BLUE]].forEach(q => { const s = q[0]; K.shape(c, r, [[s * 8, -24], [s * 24, -50], [s * 45, -62], [s * 44, -34], [s * 40, -8]], q[1], 4.5); K.blob(c, r, s * 47, -65, 6.5, 6.5, YELLOW, 3); }),
    capuche: (c, r) => { K.shape(c, r, [[0, -35], [-20, -33], [-36, -20], [-41, -4], [-30, -14], [-14, -20], [0, -13]], RED, 3.5); K.shape(c, r, [[0, -35], [20, -33], [36, -20], [41, -4], [30, -14], [14, -20], [0, -13]], BLUE, 3.5); }
  };
  CAT.rat = (c, r, x, y, k, o) => {
    o = o || {};
    at(c, x, y, o.lean || 0, k, () => {
      queue(c, r, [[-14, -32], [-34, -22], [-52, -32], [-55, -54], [-45, -70]], 7, OR, 1);
      const st = o.step || 0, L = o.legL || [-10 - 12 * st, -4], R = o.legR || [10 + 16 * st, -4];
      if (o.raye) { rayeLimb(c, r, [[-8, -34], L], 9); rayeLimb(c, r, [[8, -34], R], 9); } else { limb(c, r, [[-8, -34], L], 8, RED); limb(c, r, [[8, -34], R], 8, BLUE); }
      pied(c, r, L[0], L[1], OR); pied(c, r, R[0], R[1], OR);
      if (o.armL !== undefined) bras(c, r, -8, -68, o.armL, 30, o.raye ? 'raye' : YELLOW, OR, o.holdL);
      if (o.raye) raye(c, r, [[-19, -76], [0, -80], [19, -76], [18, -31], [0, -30], [-18, -32]], 4, -74, -30);
      else { K.shape(c, r, [[-19, -76], [0, -80], [0, -30], [-18, -32]], BLUE, 4); K.shape(c, r, [[0, -80], [19, -76], [18, -32], [0, -30]], RED, 4); [-66, -53, -40].forEach(yy => dot(c, r, 0, yy, 2.5, YELLOW)); }
      tete(c, r, 5, -99, 0.66, o.head || 0, Object.assign({ col: OR, raies: 0, iris: o.mad ? RED : YELLOW, mad: o.mad, dir: 0.75, gros: 1.06 }, o.raye ? { raies: 1 } : capuche, o.tete));
      bras(c, r, 8, -68, o.armR === undefined ? 0.5 : o.armR, 32, o.raye ? 'raye' : YELLOW, OR, o.hold);
    });
  };

  // ---------- le Crapaud, en gros matou vert : la même couronne, la même ceinture, le même ventre ----------
  const COURONNE = (c, r) => { K.shape(c, r, [[-22, 0], [-26, -24], [-12, -10], [0, -30], [12, -10], [26, -24], [22, 0]], YELLOW, 4); dot(c, r, 0, -8, 3, RED); };
  CAT.toad = (c, r, x, y, k, o) => {
    o = o || {};
    at(c, x, y, o.lean || 0, k, () => {
      const q = o.squash || 0, col = o.col || GREEN;
      queue(c, r, [[-34, -14], [-62, -12], [-74, -30], [-68, -50]], 10, col, 1);
      [-1, 1].forEach(s => K.shape(c, r, [[s * 44, -2], [s * (56 + 8 * q), -20], [s * 40, -38 + 8 * q], [s * 14, -6]], col, 4));
      K.blob(c, r, 0, -42 + 10 * q, 50 + 8 * q, 41 - 9 * q, col, 5);
      const hy = -80 + 15 * q;
      if (o.back) {   // de dos : trois rayures sur le dos rond, la queue par-dessus, la tête par-derrière
        [-1, 1].forEach(s => K.shape(c, r, [[s * 9, hy + 8], [s * 27, hy - 18], [s * 32, hy + 14]], col, 4));
        K.blob(c, r, 0, hy + 16, 33, 25, col, 4.5);
        [[-42, 0.2], [-24, 0], [-4, -0.1]].forEach((w, i) => [-1, 1].forEach(s => K.line(c, r, [[s * (46 - i * 3), w[0] + 10 * q], [s * (24 - i * 2), w[0] + 5 + 10 * q]], 4.5, INK, 0.3)));
        [[-8, 0], [0, 1], [8, 0]].forEach(w => K.line(c, r, [[w[0], hy + 2], [w[0] * 0.7, hy + 14]], 4, INK, 0.2));
      } else {
        if (o.raye) raye(c, r, [[-47, -46], [-30, -40], [0, -38], [30, -40], [47, -46], [49, -30], [34, -9], [0, -4], [-34, -9], [-49, -30]], 4, -40, 0);
        else {
          K.blob(c, r, 2, -26 + 8 * q, 30, 21 - 6 * q, FLESH, 3);
          K.shape(c, r, [[-45, -50 + 8 * q], [45, -50 + 8 * q], [41, -40 + 8 * q], [-41, -40 + 8 * q]], RED, 3); [-26, -8, 10, 28].forEach(xx => dot(c, r, xx, -45 + 8 * q, 2.6, YELLOW));
        }
        [-1, 1].forEach(s => { K.blob(c, r, s * 16, -5, 13, 7, col, 3.5); [-4, 2].forEach(d => K.line(c, r, [[s * 16 + d, -4], [s * 16 + d, 0]], 1.8, INK, 0.1)); });
        tete(c, r, 3, hy - 1, 0.84, o.crown ? o.crown * 0.4 : 0, Object.assign({ col, raies: 1, iris: o.mad ? RED : YELLOW, mad: o.mad, dir: 0.45, bouche: o.tongue ? 'o' : o.mouth ? 'cri' : 'v' }, o.tete));
        if (o.tongue) { const t = o.tongue, m = [6, hy + 20]; limb(c, r, [m, [(m[0] + t[0]) / 2, (m[1] + t[1]) / 2 - 10], t], 6.5, RED); K.blob(c, r, t[0], t[1], 8, 7, RED, 3); }
      }
      if (!o.noCrown) at(c, 3, hy - (o.back ? 6 : 27), o.crown || 0, 0.88, () => COURONNE(c, r));
      if (o.armR !== undefined) bras(c, r, 34, -44 + 8 * q, o.armR, 32, o.raye ? 'raye' : col, col, o.hold);
    });
  };

  // ---------- le Hibou, en chat crème : la même mitre, la même cape (une patte au bout de chaque pan) ----------
  CAT.owl = (c, r, x, y, k, o) => {
    o = o || {};
    at(c, x, y, o.lean || 0, k, () => {
      const dk = !!o.dark, CAPE = dk || o.darkWings ? SHADE : RED, POIL = dk ? '#8d8790' : CREAM, ROBE = dk ? NIGHT : CREAM;
      queue(c, r, [[-20, -14], [-44, -8], [-56, -22], [-50, -40]], 7, POIL, 1);
      [-12, 12].forEach(f => pied(c, r, f - 1, -4, POIL));
      if (o.staff) { K.line(c, r, [[46, 0], [46, -150]], 5, INK, 0.3); K.line(c, r, [[46, 0], [46, -150]], 2, YELLOW, 0.3); K.line(c, r, [[34, -134], [58, -134]], 5, INK, 0.2); K.line(c, r, [[34, -134], [58, -134]], 2, YELLOW, 0.2); }
      const corps = [[-30, -7], [-35, -56], [-22, -88], [22, -88], [35, -56], [30, -7]];
      if (o.raye) raye(c, r, corps, 4, -82, -6); else K.shape(c, r, corps, ROBE, 4);
      if (!o.raye) for (let j = 0; j < 3; j++) K.line(c, r, [[-16, -50 + j * 15], [-8, -42 + j * 15], [0, -50 + j * 15], [8, -42 + j * 15], [16, -50 + j * 15]], 2.2, dk ? CREAM : INK, 0.3);
      [-1, 1].forEach(s => at(c, s * 27, -74, -s * ((s < 0 ? o.wingL : o.wingR) || 0), 1, () => { coussin(c, r, s * 13, 68, Math.PI / 2, POIL); K.shape(c, r, [[0, -4], [s * 19, 4], [s * 25, 60], [s * 2, 62], [-s * 6, 20]], CAPE, 4); }));
      tete(c, r, 0, -98, 0.84, o.peck || 0, Object.assign({ col: POIL, clair: dk ? 0 : FLESH, iris: o.mad ? RED : YELLOW, mad: o.mad && !dk, dort: o.shut, gros: 1.16, pup: 0.95,
        coiffe: (cc, rr) => { K.shape(cc, rr, [[-17, -30], [-13, -50], [13, -50], [17, -30]], dk ? SHADE : RED, 4); tri(cc, rr, [-12, -50], [0, -69], [12, -50], dk ? RED : YELLOW, 4); } }, o.tete));
    });
  };

  // ---------- le Serpent, en chat long : le corps suit le même chemin, quatre petites pattes, la même coiffe de mage ----------
  const long = (p, u) => {   // le point à la fraction u du chemin, et sa direction
    let L = 0; const seg = []; for (let i = 1; i < p.length; i++) { const l = Math.hypot(p[i][0] - p[i - 1][0], p[i][1] - p[i - 1][1]); seg.push(l); L += l; }
    let d = u * L; for (let i = 0; i < seg.length; i++) { if (d <= seg[i] || i === seg.length - 1) { const t = d / seg[i], a = p[i], b = p[i + 1]; return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, Math.atan2(b[1] - a[1], b[0] - a[0]), L]; } d -= seg[i]; }
  };
  const CHAPEAU = (c, r) => { K.shape(c, r, [[-19, -33], [-14, -60], [15, -60], [20, -33]], RED, 4); K.shape(c, r, [[-34, -30], [-6, -38], [34, -32], [32, -25], [-32, -23]], YELLOW, 4); };
  // un chat long le long d'un chemin (queue vers tête). o : w (épaisseur), col, taches, k (tête), et les options de la tête
  function chatLong(c, r, p, o) {
    const w = o.w || 18, a = p[0], b = p[1], an = Math.atan2(a[1] - b[1], a[0] - b[0]);
    if (!o.sansQueue) { const q = [a, [a[0] + Math.cos(an) * 15, a[1] + Math.sin(an) * 15 - 6], [a[0] + Math.cos(an) * 20, a[1] + Math.sin(an) * 20 - 24]]; queue(c, r, q, w * 0.36, o.col); }
    // quatre petites pattes, par paires, du côté du ventre : vers le bas, ou du côté où regarde la tête quand le corps monte
    const regard = Math.sign(p[p.length - 1][0] - p[p.length - 2][0]) || 1;
    const patte = u => { const q = long(p, u); let nx = -Math.sin(q[2]), ny = Math.cos(q[2]); if (ny < -0.25 || (Math.abs(ny) <= 0.25 && nx * regard < 0)) { nx = -nx; ny = -ny; }
      const L = w * 0.5 + 9 * w / 18; limb(c, r, [[q[0], q[1]], [q[0] + nx * L, q[1] + ny * L]], w * 0.42, o.col); K.blob(c, r, q[0] + nx * (L + 2) + ny * 2.5 * regard, q[1] + ny * (L + 2) - nx * 2.5 * regard, w * 0.36, w * 0.3, o.pattes || o.col, 2.4); };
    if (!o.sansPattes) { const n = long(p, 0)[3], pas = Math.min(0.12, 15 * w / 18 / n), av = o.avant || 1 - Math.min(0.24, 30 * w / 18 / n), ar = o.arriere || Math.min(0.1, 12 / n); [av, av - pas, ar, ar + pas].forEach(patte); }
    K.line(c, r, p, w + 5, INK, 0.3); K.line(c, r, p, w, o.col, 0.3);
    if (o.taches) for (let u = 0.09; u < 0.9; u += 0.1) { const q = long(p, u); K.blob(c, r, q[0], q[1], w * 0.19, w * 0.19, o.taches, 0); }
    const e = p[p.length - 1], f = p[p.length - 2], dirx = e[0] - f[0], diry = e[1] - f[1]; let t = Math.atan2(diry, Math.abs(dirx) || 0.01); t = Math.max(-0.5, Math.min(0.5, t * 0.45)) * (dirx < 0 ? -1 : 1);
    tete(c, r, e[0] + Math.sign(dirx) * 5, e[1] - 2, o.k || 0.6, o.rot === undefined ? t : o.rot, Object.assign({ dir: dirx < 0 ? -0.7 : 0.7 }, o));
  }
  CAT.snake = (c, r, x, y, k, o) => {
    o = o || {};
    const p = o.path || [[-44, -9], [8, -10], [34, -30], [8, -52], [-20, -62], [-24, -86], [-4, -104], [24, -104]];
    at(c, x, y, o.lean || 0, k, () => {
      if (o.ghost) {   // la mue : un costume de chat vide, en pointillés
        c.save(); c.setLineDash([7, 7]); K.line(c, r, p, 21, INK, 0.3); c.restore(); K.line(c, r, p, 15, PAPER, 0.3);
        const e = p[p.length - 1]; at(c, e[0] + 4, e[1] - 2, 0, 0.6, () => { c.save(); c.setLineDash([9, 9]); [-1, 1].forEach(s => K.shape(c, r, [[s * 11, -26], [s * 34, -53], [s * 40, -11]], PAPER, 4.5)); K.blob(c, r, 0, 0, 42, 34, PAPER, 4.5); c.restore(); }); return;
      }
      chatLong(c, r, p, Object.assign({ col: BLUE, taches: YELLOW, clair: CREAM, iris: o.mad ? RED : YELLOW, mad: o.mad, dort: o.shut, bouche: o.mouth ? 'cri' : o.noTongue ? 'v' : 'blep', coiffe: o.noHat ? null : CHAPEAU }, o.chat, { tete: null }));
    });
  };

  // ---------- les familiers du Serpent : trois autres chats longs ----------
  CAT.couleuvre = (c, r, x, y, k, o) => { o = o || {}; const p = o.path || [[-22, -6], [6, -7], [16, -20], [4, -34], [-6, -46], [4, -60], [20, -62]]; at(c, x, y, o.lean || 0, k, () => chatLong(c, r, p, { w: 11, col: GREEN, k: 0.42, clair: CREAM, iris: o.mad ? RED : YELLOW, mad: o.mad, dort: o.shut, bouche: o.mouth ? 'cri' : 'v', coiffe: (cc, rr) => { K.shape(cc, rr, [[-16, 34], [0, 40], [-16, 48]], RED, 3); K.shape(cc, rr, [[16, 34], [0, 40], [16, 48]], RED, 3); } })); };
  CAT.hydre = (c, r, x, y, k, o) => {
    o = o || {};
    at(c, x, y, 0, k, () => {
      queue(c, r, [[-26, -12], [-50, -8], [-58, -24]], 7, YELLOW, 1);
      [[2, -88], [-28, -62], [30, -58]].forEach(h => limb(c, r, [[h[0] * 0.4, -22], [h[0] * 0.85, h[1] + 24], [h[0], h[1]]], 11, YELLOW));
      K.blob(c, r, 0, -20, 38, 21, YELLOW, 4.5); [[-18, -26], [4, -30], [20, -22]].forEach(q => K.blob(c, r, q[0], q[1], 4, 4, RED, 0)); [-1, 1].forEach(s => K.blob(c, r, s * 16, -4, 11, 6, YELLOW, 3));
      [[-30, -64, -0.2, -0.8], [32, -60, 0.2, 0.8], [2, -92, 0, 0.2]].forEach((h, i) => tete(c, r, h[0], h[1], 0.48, h[2], { col: YELLOW, taches: RED, clair: CREAM, iris: i === 2 ? RED : CREAM, mad: i === 2, dir: h[3], bouche: o.mouth === true || o.mouth === i ? 'cri' : i ? 'v' : 'non' }));
    });
  };
  CAT.basilic = (c, r, x, y, k, o) => { o = o || {}; const p = o.path || [[-50, -10], [2, -12], [30, -30], [6, -52], [-18, -68], [-10, -94], [14, -106]];
    at(c, x, y, o.lean || 0, k, () => chatLong(c, r, p, { w: 20, col: NIGHT, taches: CREAM, k: 0.74, clair: 0, iris: RED, fente: 1, mad: 1, bouche: o.mouth ? 'cri' : 'non', coiffe: (cc, rr) => K.shape(cc, rr, [[-20, -30], [-22, -56], [-9, -42], [0, -64], [10, -42], [23, -57], [20, -30]], RED, 4) })); };

  // ---------- la Taupe de l'hôtel, en chat gris à lunettes noires ----------
  CAT.taupe = (c, r, x, y, k, o) => {
    o = o || {};
    at(c, x, y, o.lean || 0, k, () => {
      queue(c, r, [[-26, -14], [-52, -10], [-60, -30], [-52, -46]], 8, GRIS, 1);
      [-16, 16].forEach(f => pied(c, r, f, -4, GRIS));
      K.blob(c, r, 0, -48, 37, 44, GRIS, 4.5);
      K.shape(c, r, [[-24, -80], [26, -80], [31, -24], [2, -8], [-29, -24]], RED, 3.5); K.shape(c, r, [[-5, -80], [8, -80], [6, -12], [-3, -12]], CREAM, 2.5); [-64, -46, -28].forEach(yy => dot(c, r, 2, yy, 2.2, YELLOW));
      tete(c, r, 3, -108, 0.86, 0, { col: GRIS, raies: 1, dir: 0.5, rit: 1, coiffe: (cc, rr) => { [-15, 21].forEach(e => K.blob(cc, rr, e, -4, 14, 11.5, INK, 3)); K.line(cc, rr, [[-4, -6], [10, -6]], 4.5, INK, 0.1); [-19, 17].forEach(e => K.line(cc, rr, [[e, -8], [e + 6, -11]], 3, CREAM, 0.1)); } });
      const q = o.cane || [70, 0], hx = 44, hy = -56;
      K.line(c, r, [[hx, hy], q], 5.5, INK, 0.2); K.line(c, r, [[hx, hy], q], 2.5, CREAM, 0.2); limb(c, r, [[24, -70], [hx, hy]], 9, GRIS); coussin(c, r, hx, hy, 0.4, GRIS);
    });
  };

  // ---------- le Poisson, en poisson-chat : une tête de chat, une queue de poisson ----------
  CAT.fishBody = (c, r, x, y, k, rot, o) => {
    o = o || {};
    at(c, x, y, rot || 0, k, () => {
      tri(c, r, [-19, 1], [-40, -14], [-37, 16], YELLOW, 3); tri(c, r, [-14, -8], [-5, -23], [3, -10], YELLOW, 3);
      K.shape(c, r, [[-24, 1], [-10, -12], [10, -14], [20, 0], [10, 14], [-10, 13]], o.col || RED, 3.5); [[-12, 0], [-5, 6], [-5, -5]].forEach(q => K.line(c, r, [[q[0], q[1] - 3], [q[0] + 3, q[1]], [q[0], q[1] + 3]], 1.8, INK, 0.1));
      tri(c, r, [-1, 7], [-11, 17], [6, 14], BLUE, 2.5);
      tete(c, r, 13, -2, 0.42, 0, Object.assign({ col: o.col || RED, clair: CREAM, iris: o.mad ? YELLOW : CREAM, mad: o.mad, dir: 0.6, gros: 1.15, bouche: o.mouth ? 'o' : 'v', oreille: YELLOW,
        coiffe: o.noHat ? null : (cc, rr) => { tri(cc, rr, [-14, -31], [3, -76], [16, -31], BLUE, 5); K.blob(cc, rr, 3, -78, 6, 6, YELLOW, 3); } }, o.tete));
    });
  };
  // dans son bocal : un chat est un liquide, il en prend la forme
  CAT.fishH = (c, r, x, y, k, o) => {
    o = o || {};
    at(c, x, y, o.lean || 0, k, () => {
      const st = o.step || 0;
      limb(c, r, [[-12, -20], [-13 - 10 * st, -3]], 6, RED); limb(c, r, [[12, -20], [13 + 12 * st, -3]], 6, BLUE);
      K.blob(c, r, 0, -52, 37, 35, GLASS, 4);
      const eau = [[-18, -74], [0, -71], [18, -74]].concat(K.ellipsePts(0, -52, 33.5, 31.5, 18, -0.72, Math.PI + 0.72));
      if (o.out) K.shape(c, r, eau, WATER, 2.2);
      else {
        K.shape(c, r, eau, WATER, 2.2); K.shape(c, r, K.ellipsePts(0, -52, 28.5, 27, 18, 0.05, Math.PI - 0.05), RED, 3); [[-20, -38, -11, -33], [20, -38, 11, -33], [0, -30, 0, -26]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 2.6, INK, 0.2));
        const f = o.fish || {}; tete(c, r, 1, -57, 0.54, (o.tilt || 0) * 0.5, { col: RED, clair: CREAM, iris: f.mad ? YELLOW : CREAM, mad: f.mad, dir: 0.4, gros: 1.1, bouche: f.mouth ? 'o' : 'v', oreille: YELLOW, imberbe: 1, coiffe: f.noHat ? null : (cc, rr) => { tri(cc, rr, [-13, -31], [3, -70], [15, -31], BLUE, 4.5); K.blob(cc, rr, 3, -72, 6, 6, YELLOW, 3); } });
      }
      K.line(c, r, K.ellipsePts(0, -86, 21, 5, 16, 0, Math.PI), 3.5, INK, 0.2); if (o.out) K.blob(c, r, 0, -86, 21, 5, CREAM, 3);
      K.line(c, r, [[-29, -64], [-32, -51], [-29, -38]], 2.4, CREAM, 0.3);
    });
  };

  // ---------- le Chien, en chat noir qui se fait passer pour un chien : la même casquette, le même foulard ----------
  const CASQUETTE = (c, r) => { K.shape(c, r, [[14, -34], [44, -31], [42, -22], [14, -25]], BLUE, 3.5); K.shape(c, r, [[-22, -29], [-17, -48], [0, -56], [17, -48], [23, -28]], RED, 4); K.shape(c, r, [[-7, -30], [-4, -54], [4, -55], [8, -30]], YELLOW, 2.5); K.line(c, r, [[0, -56], [0, -67]], 3.5, INK, 0.1); K.blob(c, r, -14, -69, 14, 5, YELLOW, 3.5); K.blob(c, r, 14, -69, 14, 5, RED, 3.5); dot(c, r, 0, -69, 3.6); };
  CAT.dogH = (c, r, x, y, k, o) => {
    o = o || {};
    at(c, x, y, o.lean || 0, k, () => {
      const st = o.step || 0, ta = o.tail === undefined ? -1.0 : o.tail;
      queue(c, r, [[-30, -46], [-46, -52], [-52 + Math.cos(ta) * 6, -72 + Math.sin(ta) * 6], [-44, -88]], 5.5, NUIT);
      limb(c, r, [[-22, -30], [-24 - 12 * st, -4]], 7.5, NUIT); pied(c, r, -24 - 12 * st, -4, NUIT);
      if (o.paw) { limb(c, r, [[20, -34]].concat(o.paw), 7.5, NUIT); const e = o.paw[o.paw.length - 1]; coussin(c, r, e[0], e[1], 0, CREAM); } else { limb(c, r, [[18, -30], [20 + 14 * st, -4]], 7.5, NUIT); pied(c, r, 20 + 14 * st, -4, CREAM); }
      K.shape(c, r, [[-33, -51], [-6, -58], [24, -54], [30, -28], [-31, -25]], NUIT, 4); K.blob(c, r, 20, -36, 8, 9, CREAM, 0);
      K.shape(c, r, [[13, -60], [31, -57], [33, -44], [15, -43]], RED, 3); [[20, -40], [28, -41]].forEach(q => tri(c, r, [q[0] - 3, q[1]], [q[0], q[1] + 7], [q[0] + 3, q[1]], YELLOW, 1.8));
      at(c, 34, -74, o.head || 0, 1, () => {
        tete(c, r, 2, 0, 0.62, 0, Object.assign({ col: NUIT, clair: CREAM, iris: o.mad ? RED : YELLOW, mad: o.mad, dir: 0.75, bouche: o.mouth ? 'cri' : 'blep', coiffe: o.noHat ? null : CASQUETTE }, o.tete));
        if (o.hold) at(c, 18, 14, 0, 1, () => o.hold(c, r));
      });
    });
  };
  CAT.dogHead = (c, r, x, y, rot, k, o) => at(c, x, y, rot || 0, k || 1, () => { o = o || {}; tete(c, r, 6, -2, 0.66, 0, { col: NUIT, clair: CREAM, dir: 0.75, bouche: o.mouth ? 'cri' : 'blep', coiffe: o.noHat ? null : CASQUETTE }); if (o.hold) at(c, 26, 12, 0, 1, () => o.hold(c, r)); });
  CAT.muzzle = (c, r, x, y, rot, k, hold) => at(c, x, y, rot || 0, k || 1, () => { tete(c, r, 16, 0, 0.5, 0, { col: NUIT, clair: CREAM, dir: 0.75 }); if (hold) at(c, 28, 12, 0, 1, () => hold(c, r)); });

  // ---------- Melchisedec, en chat : le même grand œil unique, deux oreilles sous la couronne, des moustaches ----------
  CAT.melch = (c, r, x, y, k, o) => {
    o = o || {};
    at(c, x, y, 0, k, () => {
      [-1, 1].forEach(s => K.shape(c, r, [[s * 30, -70], [s * 21, -70], [s * 38, 0], [s * 48, 0]], INK, 3)); K.line(c, r, [[-42, -24], [42, -24]], 6, INK, 0.2);
      queue(c, r, [[-34, -60], [-66, -58], [-82, -80], [-74, -108]], 9, NUIT);
      K.shape(c, r, [[-30, -70], [-32, -150], [-18, -164], [18, -164], [32, -150], [30, -70]], INK, 4); K.shape(c, r, [[-54, -80], [54, -80], [56, -66], [-56, -66]], INK, 4);
      const cuffs = [o.armL || [-62, -50], o.armR || [62, -50]];
      K.shape(c, r, [[-16, -126], [16, -126], [26, -96], [40, -40], [46, -12], [34, -18], [22, -8], [10, -18], [0, -6], [-10, -18], [-22, -8], [-34, -18], [-46, -12], [-40, -40], [-26, -96]], RED, 4.5);
      K.shape(c, r, [[-8, -122], [8, -122], [12, -30], [0, -18], [-12, -30]], CREAM, 3); [-96, -64].forEach(yy => { K.almond(c, r, 0, yy, 7, 4.5, YELLOW, 0, 1, 1); });
      cuffs.forEach((q, i) => { const s = i ? 1 : -1, sx = s * 18, sy = -116, mx = (sx + q[0]) / 2 + s * 6, my = Math.min(sy, q[1]) - (Math.abs(q[0] - sx) > 90 ? 34 : 4), an = Math.atan2(q[1] - my, q[0] - mx);
        limb(c, r, [[sx, sy], [mx, my], q], 15, RED); coussin(c, r, q[0] + Math.cos(an) * 9, q[1] + Math.sin(an) * 9, an, NUIT, 1.5); at(c, q[0], q[1], an - Math.PI / 2, 1, () => K.blob(c, r, 0, 0, 12, 5.5, CREAM, 3.5)); });
      const hy = -148;
      [-1, 1].forEach(s => { K.shape(c, r, [[s * 10, hy - 22], [s * 33, hy - 50], [s * 38, hy - 8]], NUIT, 4.5); K.shape(c, r, [[s * 19, hy - 25], [s * 31, hy - 39], [s * 32, hy - 17]], ROSE, 0); });
      K.blob(c, r, 0, hy, 40, 32, NUIT, 4.5);
      if (o.mad) for (let i = 0; i < 10; i++) { const a = i / 10 * Math.PI * 2; K.line(c, r, [[Math.cos(a) * 30, hy - 4 + Math.sin(a) * 23], [Math.cos(a) * 45, hy - 4 + Math.sin(a) * 34]], 3, RED, 0.2); }
      if (!o.noEye) K.almond(c, r, 0, hy - 4, o.mad ? 26 : 22, o.mad ? 17 : 13.5, RED, 0, 1, 1);
      K.shape(c, r, [[-4.5, hy + 13], [4.5, hy + 13], [0, hy + 18]], RED, 2); K.line(c, r, [[-9, hy + 23], [-4, hy + 25], [0, hy + 19], [4, hy + 25], [9, hy + 23]], 2.5, CREAM, 0.2);
      [-1, 1].forEach(s => [0, 1, 2].forEach(i => K.line(c, r, [[s * 24, hy + 11 + i * 4], [s * 56, hy + 5 + i * 8]], 2.2, INK, 0.3)));
      if (!o.noCrown) at(c, 2, hy - 29, -0.12, 0.95, () => COURONNE(c, r));
    });
  };

  // ---------- les gros plans : une main devient une patte ----------
  // la main qui se tend (origine au milieu, doigts vers la droite) : un avant-bras, une grosse patte, trois doigts
  CAT.handPic = (c, r, x, y, rot, k) => at(c, x, y, rot, k, () => { K.line(c, r, [[-46, 0], [2, 0]], 24, INK, 0.3); K.line(c, r, [[-46, 0], [2, 0]], 18, OR, 0.3); [-34, -22, -10].forEach(d => K.line(c, r, [[d, -9], [d + 2, -1]], 3.4, INK, 0.2)); K.blob(c, r, 12, 0, 16, 15, OR, 3.5); [-5, 4].forEach(d => K.line(c, r, [[18, d], [27, d]], 2.4, INK, 0.1)); });
  CAT.fist = (c, r, x, y, k) => at(c, x, y, 0, k || 1, () => { K.line(c, r, [[60, 0], [10, 0]], 27, INK, 0.3); K.line(c, r, [[60, 0], [10, 0]], 21, GRIS, 0.3); [26, 38, 50].forEach(d => K.line(c, r, [[d, -10], [d - 2, -1]], 3.6, INK, 0.2)); K.blob(c, r, -2, 0, 21, 18, GRIS, 3.5); [-6, 5].forEach(d => K.line(c, r, [[-10, d], [-22, d]], 2.6, INK, 0.1)); });
  CAT.talon = (c, r, x, y, rot, k) => at(c, x, y, rot, k || 1, () => { limb(c, r, [[0, -24], [0, 0]], 11, CREAM); K.blob(c, r, 0, 4, 14, 12, CREAM, 3.5); [-8, 0, 8].forEach(d => tri(c, r, [d - 3.4, 13], [d + 3.4, 13], [d, 25], INK, 0)); [-4, 4].forEach(d => K.line(c, r, [[d, 8], [d, 15]], 2.2, INK, 0.1)); });
  CAT.toadHand = (c, r, x, y, rot, k) => at(c, x, y, rot || 0, k || 1, () => { K.blob(c, r, 0, -8, 13, 12, GREEN, 3); K.blob(c, r, 0, -4, 5.5, 4.5, ROSE, 0); [[-7, -13], [0, -16], [7, -13]].forEach(q => K.blob(c, r, q[0], q[1], 2.8, 2.8, ROSE, 0)); });

  Object.assign(CAT, { tete, queue, coussin, pied, bras, chatLong, oeil, COURONNE, CHAPEAU, CASQUETTE, capuche, OR, GRIS, NUIT, ROSE, scenes: {} });

  // ---------- d'autres poses de chat, pour les cartes qui n'avaient pas de héros ----------
  // une grosse patte qui entre dans l'image (origine : le milieu du coussin, elle vient de la gauche)
  const grossePatte = (c, r, x, y, rot, k, col, L) => at(c, x, y, rot, k, () => { const l = L || 90; K.line(c, r, [[-l, 0], [-6, 0]], 27, INK, 0.3); K.line(c, r, [[-l, 0], [-6, 0]], 20, col, 0.3); for (let d = 26; d < l; d += 15) K.line(c, r, [[-d, -10], [-d + 3, 0]], 3.8, col === NUIT ? CREAM : INK, 0.2); K.blob(c, r, 0, 0, 18, 16, col, 3.8); [-5, 5].forEach(d => K.line(c, r, [[8, d], [17, d]], 2.6, INK, 0.1)); });
  // assis, de face : le dessin de la vidéo
  const assis = (c, r, x, y, k, o) => at(c, x, y, 0, k, () => { const col = o.col || NUIT; queue(c, r, o.queue || [[30, -10], [58, -14], [66, -40], [54, -58]], 9, col, o.raies);
    K.shape(c, r, [[-22, -72], [22, -72], [40, -22], [36, 0], [-36, 0], [-40, -22]], col, 4.5); if (o.ventre) K.blob(c, r, 0, -28, 17, 22, CREAM, 0);
    if (o.col2) o.col2(c, r); [-1, 1].forEach(s => { if (s === o.sansPatte) return; K.blob(c, r, s * 14, -4, 12, 7, col, 3.5); [-3, 2].forEach(d => K.line(c, r, [[s * 14 + d, -3], [s * 14 + d, 1]], 1.7, INK, 0.1)); });
    tete(c, r, 0, -96, 1, o.rot || 0, o); });
  // couché en boule
  const enBoule = (c, r, x, y, k, o) => at(c, x, y, 0, k, () => { const col = o.col; K.blob(c, r, 14, -38, 80, 42, col, 5); K.line(c, r, [[84, -56], [98, -30], [70, -4], [-10, -2]], 21, INK, 0.3); K.line(c, r, [[84, -56], [98, -30], [70, -4], [-10, -2]], 14.5, col, 0.3); tete(c, r, -42, -46, 0.92, 0.1, Object.assign({ dort: 1 }, o)); });
  // le chat-pain : les pattes rentrées
  const pain = (c, r, x, y, k, o) => at(c, x, y, 0, k, () => { const col = o.col; K.shape(c, r, [[-92, 0], [-96, -58], [-70, -82], [70, -82], [96, -58], [92, 0]], col, 5); [[24, -78], [48, -78], [72, -72]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[0] - 8, q[1] + 24]], 4.5, INK, 0.2)); K.line(c, r, [[-78, -4], [-40, -9], [0, -4]], 3, INK, 0.3); tete(c, r, -42, -62, 1, 0, o); });
  // allongé, la tête à droite, le menton sur les pattes
  const couche = (c, r, x, y, k, o) => at(c, x, y, 0, k, () => { const col = o.col; queue(c, r, [[-52, -10], [-74, -14], [-80, -34]], 8, col); K.blob(c, r, -6, -22, 56, 24, col, 4.5); K.blob(c, r, 44, -5, 13, 6.5, CREAM, 3); K.blob(c, r, 66, -4, 13, 6.5, CREAM, 3); tete(c, r, 52, -30, 0.72, o.rot || 0, o); });
  // de dos : il s'en va, la queue en l'air
  const deDos = (c, r, x, y, k, o) => at(c, x, y, 0, k, () => { const col = o.col; queue(c, r, [[0, -62], [-6, -98], [10, -122], [2, -138]], 9, col, 1); (o.oreilles || [col, col]).forEach((q, i) => { const s = i ? 1 : -1; K.shape(c, r, [[s * 10, -84], [s * 26, -108], [s * 34, -76]], q, 4); if (o.grelots) K.blob(c, r, s * 27, -112, 5, 5, YELLOW, 2.5); });
    K.shape(c, r, [[-34, -72], [0, -82], [34, -72], [42, -24], [26, -8], [-26, -8], [-42, -24]], col, 5); [-1, 1].forEach(s => { K.shape(c, r, [[s * 10, -14], [s * 30, -14], [s * 28, 0], [s * 11, 0]], col, 4); K.line(c, r, [[s * 30, -58], [s * 18, -54]], 4, INK, 0.2); K.line(c, r, [[s * 36, -42], [s * 22, -39]], 4, INK, 0.2); }); });
  Object.assign(CAT, { grossePatte, assis, enBoule, pain, couche, deDos });   // pour les lieux (scenes/_labo.js)
  const FOU = Object.assign({ col: OR, clair: CREAM }, capuche);
  const POISSON = (cc, rr) => { tri(cc, rr, [-14, -31], [3, -74], [16, -31], BLUE, 4.5); K.blob(cc, rr, 3, -76, 6, 6, YELLOW, 3); };
  const fleche = (c, r, x, y, a) => at(c, x, y, a, 1, () => { K.line(c, r, [[0, 0], [30, 0]], 3, INK, 0.2); tri(c, r, [30, -5], [40, 0], [30, 5], CREAM, 2.5); });
  const z3 = (c, r, x, y) => [[0, 0, 11], [20, -16, 15], [46, -30, 19]].forEach(q => K.line(c, r, [[x + q[0], y + q[1]], [x + q[0] + q[2], y + q[1]], [x + q[0], y + q[1] + q[2]], [x + q[0] + q[2], y + q[1] + q[2]]], 3.8, INK, 0.2));
  const { angel, bang, speed, spark, drop, shieldPic, bauble, card, bub, omen, orb, flame, puff, wavy, candle, hourglass, heart, sack, arc, KR, zig, bone, ring } = A;

  Object.assign(CAT.scenes, {
    // ----- le Rat -----
    babiole: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); K.shape(c, r, [[44, 224], [58, 172], [118, 170], [134, 224]], BLUE, 4.5); K.shape(c, r, [[88, 171], [118, 170], [134, 224], [90, 224]], RED, 4.5); bras(c, r, 112, 186, -0.78, 50, YELLOW, OR);
      tete(c, r, 86, 128, 1.05, 0.06, Object.assign({ dir: 0.5, lx: 0.6, ly: -0.9, bouche: 'o', gros: 1.12, pup: 1.15 }, FOU)); [[176, 118, 1.7], [222, 78, 1.35], [262, 52, 1]].forEach(b => bauble(c, r, b[0], b[1], b[2])); [[160, 138, 168, 128], [190, 106, 208, 90], [234, 68, 250, 58]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 2.5, INK, 0.4)); bang(c, r, 284, 38, 0.5); },
    croche_patte: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); K.shape(c, r, [[20, 160], [200, 160], [200, 178], [20, 178]], RED, 5); K.shape(c, r, [[170, 178], [186, 178], [182, 216], [172, 216]], RED, 4);
      queue(c, r, [[56, 150], [34, 144], [30, 118]], 8, OR, 1); K.shape(c, r, [[62, 98], [84, 94], [88, 158], [52, 158]], BLUE, 4.5); K.shape(c, r, [[84, 94], [106, 98], [118, 158], [88, 158]], RED, 4.5); [[70, 157], [100, 157]].forEach(q => K.blob(c, r, q[0], q[1], 13, 7, OR, 3.5));
      limb(c, r, [[100, 112], [146, 116], [184, 118]], 10, YELLOW); coussin(c, r, 188, 118, 0, OR, 1.5); tete(c, r, 86, 81, 0.85, 0, Object.assign({ dir: 0.9, gros: 1.08 }, FOU));
      angel(c, r, 240, 122, 0.88, { tilt: 0.75, noHalo: true, shut: true }); at(c, 268, 50, 0.6, 1, () => K.line(c, r, K.ellipsePts(0, 0, 18, 6, 12).concat([[18, 0]]), 4, YELLOW, 0.2)); [[222, 180], [246, 188], [268, 178]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[0], q[1] - 14]], 2.5, INK, 0.2)); },
    pas_de_cote: (c, r) => { paper(c, r); deDos(c, r, 112, G, 0.92, { col: OR, oreilles: [RED, BLUE], grelots: 1 }); CAT.fist(c, r, 228, 104, 1.0); speed(c, r, 292, 70, 24, 2); [[58, G - 4], [44, G - 1]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[0] + 8, q[1] - 5]], 2.5, INK, 0.3)); },
    contrefacon: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); K.shape(c, r, [[186, 36], [290, 30], [292, 116], [190, 120]], INK, 5); K.shape(c, r, [[194, 45], [282, 40], [284, 107], [198, 111]], BLUE, 0); [[222, 76, -0.08], [256, 74, 0.02]].forEach(q => card(c, r, q[0], q[1], q[2], 1.35)); K.line(c, r, [[236, 60], [244, 60]], 3, CREAM, 0.1); K.line(c, r, [[240, 56], [240, 64]], 3, CREAM, 0.1);
      K.shape(c, r, [[36, 168], [286, 168], [298, 204], [24, 204]], CREAM, 5); for (let i = 0; i < 11; i++) K.shape(c, r, [[48 + i * 21, 188], [62 + i * 21, 188], [63 + i * 21, 198], [47 + i * 21, 198]], GRIS, 2);
      queue(c, r, [[214, 166], [246, 154], [258, 132]], 9, OR, 1); K.shape(c, r, [[60, 126], [136, 118], [140, 180], [52, 180]], BLUE, 5); K.shape(c, r, [[134, 118], [184, 118], [222, 142], [222, 178], [138, 180]], RED, 5); [100, 186].forEach(x => K.blob(c, r, x, 180, 15, 9, OR, 4)); tete(c, r, 86, 104, 0.96, -0.08, Object.assign({ dir: 0.4 }, FOU)); },
    la_moufle: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); K.shape(c, r, [[122, 116], [162, 112], [162, 224], [104, 224]], BLUE, 4.5); K.shape(c, r, [[162, 112], [202, 116], [220, 224], [162, 224]], RED, 4.5); [138, 162, 186].forEach(y => dot(c, r, 162, y, 3.4, YELLOW));
      K.line(c, r, [[98, 178], [66, 120], [92, 44], [162, 30], [232, 44], [258, 120], [226, 178]], 2.5, INK, 1.2); tete(c, r, 162, 91, 1.05, 0, Object.assign({ gros: 1.18, bouche: 'v' }, FOU));
      const mit = (x, y, rot, fx) => at(c, x, y, rot, 1.22, () => { if (fx) c.scale(-1, 1); K.shape(c, r, [[-16, 30], [-18, -10], [-10, -30], [8, -32], [18, -14], [18, 2], [28, -8], [36, -2], [22, 18], [16, 30]], RED, 4); K.shape(c, r, [[-18, 30], [18, 30], [18, 42], [-18, 42]], CREAM, 3); [-9, 0, 9].forEach(xx => K.line(c, r, [[xx, 31], [xx, 41]], 1.8, INK, 0.1)); heart(c, r, -1, -4, 0.62, CREAM); });
      mit(84, 154, 0.5, false); mit(240, 154, -0.5, true); [[48, 60], [278, 66], [56, 196], [270, 196]].forEach(q => spark(c, r, q[0], q[1], 0.6, BLUE)); },
    // ----- le Crapaud -----
    dos_rond: (c, r) => { paper(c, r); const P = [[80, G], [104, G], [106, 152], [122, 128], [150, 118], [178, 124], [194, 146], [200, G], [222, G], [222, 132], [212, 96], [184, 70], [150, 62], [116, 72], [90, 102], [80, 140]];
      queue(c, r, [[88, 118], [66, 96], [58, 66], [66, 44]], 11, GREEN, 1); [[96, 88, -2.4], [116, 68, -2.05], [140, 59, -1.75], [166, 60, -1.45], [190, 70, -1.1], [208, 88, -0.75]].forEach(q => at(c, q[0], q[1], q[2], 1, () => tri(c, r, [-2, -8], [17, 0], [-2, 8], GREEN, 3.6)));
      K.shape(c, r, P, GREEN, 5); K.shape(c, r, [[112, 73], [124, 68], [138, 121], [125, 126]], RED, 3); [[122, 82], [126, 98], [130, 114]].forEach(q => dot(c, r, q[0], q[1], 2.6, YELLOW)); [[152, 64, 154, 84], [170, 66, 168, 86], [188, 76, 182, 94]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 4.5, INK, 0.3)); [[92, G - 2], [211, G - 2]].forEach(q => pied(c, r, q[0], q[1], GREEN));
      tete(c, r, 232, 112, 0.8, 0.12, { col: GREEN, raies: 1, mad: 1, iris: RED, bouche: 'cri', dir: 0.6, coiffe: (cc, rr) => at(cc, 0, -32, 0, 1, () => COURONNE(cc, rr)) }); fleche(c, r, 86, 36, 1.0); fleche(c, r, 206, 26, 1.9); bang(c, r, 118, 58, 0.36); bang(c, r, 186, 58, 0.36); },
    // la forteresse d'un chat : un carton, avec des créneaux
    forteresse: (c, r) => { paper(c, r, { zoom: 1 }); queue(c, r, [[232, 110], [258, 84], [250, 54]], 9, GREEN, 1); tete(c, r, 160, 86, 1.1, 0, { col: GREEN, raies: 1, dir: 0.2, gros: 1.08, coiffe: (cc, rr) => at(cc, 0, -31, 0, 0.9, () => COURONNE(cc, rr)) });
      K.shape(c, r, [[70, G + 6], [64, 112], [86, 112], [87, 126], [110, 126], [110, 112], [140, 112], [140, 126], [180, 126], [180, 112], [210, 112], [210, 126], [233, 126], [234, 112], [256, 112], [250, G + 6]], KR, 5); K.line(c, r, [[162, 128], [161, G + 4]], 10, CREAM, 0.3); [[88, 150], [88, 170]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[0] + 34, q[1] - 1]], 3, INK, 0.3));
      at(c, 216, 158, 0, 0.9, () => { [-10, 10].forEach(x => { K.line(c, r, [[x, 12], [x, -12]], 3.4, INK, 0.1); tri(c, r, [x - 6, -9], [x, -20], [x + 6, -9], INK, 0); }); }); [-1, 1].forEach(s => { K.blob(c, r, 160 + s * 34, 124, 14, 10, GREEN, 4); [-4, 3].forEach(d => K.line(c, r, [[160 + s * 34 + d, 126], [160 + s * 34 + d, 132]], 2, INK, 0.1)); }); },
    renfort: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); tete(c, r, 162, 82, 0.86, 0, Object.assign({ gros: 1.16, pup: 1.15, ly: 0.3 }, FOU)); shieldPic(c, r, 162, 140, 3.5, BLUE); dot(c, r, 162, 140, 9, YELLOW); [-1, 1].forEach(s => { K.blob(c, r, 162 + s * 31, 91, 13, 9.5, OR, 3.8); [-4, 3].forEach(d => K.line(c, r, [[162 + s * 31 + d, 93], [162 + s * 31 + d, 99]], 2, INK, 0.1)); }); grossePatte(c, r, 214, 150, Math.PI + 0.28, 0.95, GREEN, 110); },
    relais: (c, r) => { paper(c, r); CAT.rat(c, r, 88, G, 0.86, { lean: 0.16, step: 0.9, armR: -0.12, armL: 2.6 }); A.flip(c, 240, G, 0.78, () => CAT.toad(c, r, 0, 0, 1, { armR: -0.62, lean: 0.05 })); at(c, 164, 106, 0.02, 1, () => { K.shape(c, r, [[-40, -6.5], [40, -6.5], [40, 6.5], [-40, 6.5]], RED, 3.5); K.line(c, r, [[-18, -6], [-18, 6]], 3, YELLOW, 0.1); K.line(c, r, [[18, -6], [18, 6]], 3, YELLOW, 0.1); }); coussin(c, r, 124, 108, 0, OR, 1); coussin(c, r, 204, 106, Math.PI, GREEN, 1); speed(c, r, 64, 74, 24, 3); spark(c, r, 164, 76, 0.9, YELLOW); },
    // la porte de l'hôtel a une chatière
    la_porte: (c, r) => { S.la_porte(c, r); K.shape(c, r, [[132, G - 1], [132, 134], [192, 134], [192, G - 1]], INK, 3); tete(c, r, 162, 160, 0.62, 0, { col: GREEN, raies: 1, gros: 1.1, coiffe: (cc, rr) => at(cc, 0, -30, 0, 0.9, () => COURONNE(cc, rr)) }); [-1, 1].forEach(s => K.blob(c, r, 162 + s * 17, G - 3, 9, 6, GREEN, 3)); K.shape(c, r, [[130, 134], [194, 134], [190, 124], [134, 124]], KR, 3); },
    // ----- le Hibou -----
    aile_repliee: (c, r) => { paper(c, r); CAT.owl(c, r, 160, G, 1.0, { tete: { lx: 0.8, gros: 1.2 } }); K.shape(c, r, [[108, 108], [182, 100], [204, 122], [196, 170], [138, 178], [110, 152]], RED, 4.5); for (let j = 0; j < 3; j++) K.line(c, r, [[126 + j * 4, 126 + j * 14], [188, 118 + j * 16]], 2.2, INK, 0.3); [118, 176].forEach(x => K.blob(c, r, x, 106, 9, 7, CREAM, 3)); fleche(c, r, 256, 74, 2.7); fleche(c, r, 268, 128, 3.2); bang(c, r, 212, 114, 0.45); },
    patience: (c, r) => { paper(c, r, { zoom: 1 }); candle(c, r, 46, G, 26); pain(c, r, 138, G, 0.8, { col: CREAM, clair: FLESH, dort: 1, coiffe: (cc, rr) => { K.shape(cc, rr, [[-17, -30], [-13, -50], [13, -50], [17, -30]], RED, 4); tri(cc, rr, [-12, -50], [0, -69], [12, -50], YELLOW, 4); } }); hourglass(c, r, 254, G, 1.3); shieldPic(c, r, 262, 66, 0.9, BLUE); },
    serres: (c, r) => { paper(c, r); angel(c, r, 240, 150, 0.75, { tilt: 0.3, halo: 0.7, shut: true }); at(c, 200, 112, -0.55, 0.66, () => { CAT.owl(c, r, 0, 0, 1, { mad: true, wingL: 1.9, wingR: 1.9, tete: { bouche: 'cri' } }); [-12, 12].forEach(f => { K.blob(c, r, f, 4, 11, 9, CREAM, 3.5); [-6, 0, 6].forEach(d => tri(c, r, [f + d - 2.8, 11], [f + d + 2.8, 11], [f + d, 24], INK, 0)); }); }); bang(c, r, 226, 134, 0.5, RED); speed(c, r, 96, 150, 22, 3); },
    // le chat biblique : beaucoup trop d'yeux
    miracle: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); [-1, 1].forEach(s => [0, 1, 2].forEach(i => K.shape(c, r, [[162 + s * 28, 96 + i * 20], [162 + s * (112 - i * 12), 50 + i * 42], [162 + s * (118 - i * 14), 76 + i * 40], [162 + s * 32, 118 + i * 18]], CREAM, 4))); [-1, 1].forEach(s => [[82, 72], [62, 88], [84, 106], [58, 122], [76, 142]].forEach((q, i) => K.almond(c, r, 162 + s * q[0], q[1], 18, 10, [RED, BLUE, YELLOW][i % 3], s * -0.4, 1, 1)));
      assis(c, r, 162, 204, 0.94, { col: CREAM, clair: FLESH, gros: 1.1, queue: [[30, -10], [50, -12]], coiffe: (cc, rr) => K.line(cc, rr, K.ellipsePts(0, -60, 28, 8, 16).concat([[28, -60]]), 5, YELLOW, 0.2) }); [[-17, -44], [17, -44], [0, -27]].forEach(q => K.almond(c, r, 162 + q[0], 204 + q[1], 17, 9.5, RED, 0, 1, 1)); [[50, 46], [274, 46], [50, 184], [274, 184]].forEach(q => orb(c, r, q[0], q[1], 1.05)); },
    la_cloche: (c, r) => { paper(c, r, { zoom: 1 }); [[-1, 0], [1, 0]].forEach(q => K.shape(c, r, [[162 + q[0] * 26, 92], [162 + q[0] * 46, 100], [162 + q[0] * 58, G + 2], [162 + q[0] * 10, G + 2]], RED, 4.5)); K.shape(c, r, [[136, 92], [188, 92], [200, G], [124, G]], CREAM, 4.5); tete(c, r, 162, 70, 1.0, 0, { col: CREAM, clair: FLESH, gros: 1.14, bouche: 'non', ly: 0.6 }); K.shape(c, r, [[126, 98], [198, 98], [194, 110], [130, 110]], RED, 3.5);
      at(c, 162, 142, -0.12, 1.1, () => { K.line(c, r, [[0, -32], [0, -26]], 9, INK, 0.1); K.shape(c, r, [[-10, -30], [10, -30], [22, -6], [29, 20], [-29, 20], [-22, -6]], YELLOW, 4); K.line(c, r, [[-29, 20], [29, 20]], 5, INK, 0.2); K.blob(c, r, 6, 28, 7, 7, NIGHT, 3); }); arc(c, r, 162, 140, 62, 46, -0.6, 0.6, 3, INK); arc(c, r, 162, 140, 62, 46, Math.PI - 0.6, Math.PI + 0.6, 3, INK); [[262, 66, 0.3, RED], [274, 120, 0.6, BLUE], [50, 70, -0.3, GREEN]].forEach(q => card(c, r, q[0], q[1], q[2], 1.05, q[3])); },
    // ----- le Serpent -----
    fond_du_sac: (c, r) => { paper(c, r); tete(c, r, 128, 92, 0.8, -0.06, { col: BLUE, taches: YELLOW, clair: CREAM, gros: 1.16, dir: 0.5, coiffe: CHAPEAU }); at(c, 128, 181, 0, 1.3, () => sack(c, r, 0, 0, 1)); [-1, 1].forEach(s => K.blob(c, r, 128 + s * 20, 106, 9, 7, BLUE, 3)); bang(c, r, 236, 92, 1.1, RED); bang(c, r, 236, 92, 0.6, YELLOW); speed(c, r, 204, 84, 14, 2); },
    neuf_heures: (c, r) => { paper(c, r, { night: true, noGround: true, zoom: 1 }); queue(c, r, [[108, 180], [104, 198], [116, 214]], 9, BLUE); K.shape(c, r, [[70, 110], [146, 110], [158, 150], [142, 186], [74, 186], [58, 150]], BLUE, 4.5); tete(c, r, 108, 70, 1.0, 0, { col: BLUE, taches: YELLOW, clair: CREAM, gros: 1.18 }); K.blob(c, r, 108, 146, 35, 35, CREAM, 4); for (let i = 0; i < 12; i++) { const a = i / 12 * Math.PI * 2; K.line(c, r, [[108 + Math.cos(a) * 26, 146 + Math.sin(a) * 26], [108 + Math.cos(a) * 30, 146 + Math.sin(a) * 30]], i % 3 ? 1.6 : 3, INK, 0); } K.line(c, r, [[108, 146], [88, 146]], 4.5, INK, 0.1); K.line(c, r, [[108, 146], [108, 122]], 3, INK, 0.1); dot(c, r, 108, 146, 3.6, RED);
      at(c, 222, 88, -0.2, 1.7, () => { K.shape(c, r, [[-13, -16], [-2, -16], [-4, -5], [-1, 5], [-3, 16], [-13, 16]], CREAM, 2.5); tri(c, r, [-10, -3], [-6, 3], [-10, 9], RED, 0); }); at(c, 236, 92, 0.12, 1.7, () => { K.shape(c, r, [[1, -16], [12, -16], [12, 16], [0, 16], [2, 5], [-1, -5]], CREAM, 2.5); tri(c, r, [8, -3], [4, 3], [8, 9], RED, 0); });
      at(c, 230, 176, -1.5, 1.3, () => { K.shape(c, r, [[-2, -3], [40, -15], [50, -3], [4, 4]], CREAM, 3); K.shape(c, r, [[-2, 3], [40, 15], [50, 3], [4, -4]], CREAM, 3); K.blob(c, r, -11, -9, 8, 8, RED, 3); K.blob(c, r, -11, 9, 8, 8, RED, 3); dot(c, r, -11, -9, 3.5, NIGHT); dot(c, r, -11, 9, 3.5, NIGHT); }); spark(c, r, 270, 42, 0.9, YELLOW); },
    gueule_beante: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); K.shape(c, r, [[18, 10], [306, 10], [306, 214], [18, 214]], BLUE, 0); [[40, 40, 6], [286, 44, 6], [44, 190, 6], [284, 186, 6], [162, 26, 6]].forEach(q => K.blob(c, r, q[0], q[1], q[2], q[2], YELLOW, 0)); TETE++; [-1, 1].forEach(s => oeil(c, r, 162 + s * 56, 46, 22, { iris: RED, ly: 0.7, poil: BLUE })); [-1, 1].forEach(s => K.line(c, r, [[162 + s * 84, 16], [162 + s * 34, 30]], 7, INK, 0.2)); K.blob(c, r, 146, 80, 24, 15, CREAM, 0); K.blob(c, r, 178, 80, 24, 15, CREAM, 0); K.shape(c, r, [[151, 66], [173, 66], [162, 79]], RED, 3);
      K.blob(c, r, 162, 146, 116, 60, INK, 5); [[92, 101], [232, 101]].forEach(q => tri(c, r, [q[0] - 12, q[1]], [q[0] + 12, q[1]], [q[0], q[1] + 38], '#fffdf4', 2.5)); [122, 148, 176, 202].forEach(x => tri(c, r, [x - 7, 90], [x + 7, 90], [x, 104], '#fffdf4', 2)); K.shape(c, r, [[84, 194], [100, 160], [162, 150], [224, 160], [240, 194], [162, 206]], RED, 3.5); [[108, 190], [216, 190]].forEach(q => tri(c, r, [q[0] - 9, q[1] + 6], [q[0] + 9, q[1] + 6], [q[0], q[1] - 18], '#fffdf4', 2)); [[114, 156, 0.4], [162, 148, 0], [210, 156, -0.4]].forEach((a, i) => at(c, a[0], a[1], a[2], 1, () => angel(c, r, 0, -8, 0.42, { halo: 0.3 * (i - 1) }))); [-1, 1].forEach(s => [0, 1, 2].forEach(i => K.line(c, r, [[162 + s * 60, 80 + i * 7], [162 + s * 140, 66 + i * 16]], 3, INK, 0.3))); },
    gaver: (c, r) => { paper(c, r); CAT.snake(c, r, 88, G, 0.92, { path: [[-44, -9], [0, -11], [22, -32], [0, -56], [-8, -82], [14, -98], [40, -98]] }); K.line(c, r, [[138, 92], [186, 96]], 4, INK, 0.2); K.shape(c, r, [[182, 90], [206, 92], [202, 108], [186, 106]], NIGHT, 3); puff(c, r, 198, 70, 0.4, CREAM); drop(c, r, 206, 116, 0.55, GREEN); queue(c, r, [[252, 172], [274, 168], [280, 150]], 7, GREEN, 1); K.blob(c, r, 226, 160, 36, 23, GREEN, 4); K.blob(c, r, 226, 168, 20, 12, CREAM, 0); [-1, 1].forEach(s => K.blob(c, r, 226 + s * 15, G - 2, 9, 5, GREEN, 3)); tete(c, r, 220, 136, 0.52, -0.42, { col: GREEN, bouche: 'cri', gros: 1.15 }); },
    basilic: (c, r) => { paper(c, r); K.shape(c, r, [[168, G], [182, G - 14], [206, G - 8], [226, G - 16], [246, G - 6], [258, G]], NIGHT, 3); CAT.basilic(c, r, 226, G - 6, 0.98, { path: [[2, 4], [4, -22], [22, -40], [4, -58], [-22, -66], [-48, -72]] }); CAT.snake(c, r, 100, G, 0.62, { path: [[-44, -9], [8, -11], [30, -30], [6, -48], [-14, -60], [-10, -84], [-30, -90]] }); [[58, 118, 0.5], [70, 126, 0.4]].forEach(q => drop(c, r, q[0], q[1], q[2], BLUE)); },
    // ----- le Poisson -----
    plongeon: (c, r) => { paper(c, r); const X = 150; at(c, X, G, 0, 1.25, () => { limb(c, r, [[-12, -20], [-13, -3]], 6, RED); limb(c, r, [[12, -20], [13, -3]], 6, BLUE); K.blob(c, r, 0, -52, 37, 35, GLASS, 4); K.shape(c, r, [[-18, -74], [0, -71], [18, -74]].concat(K.ellipsePts(0, -52, 33.5, 31.5, 18, -0.72, Math.PI + 0.72)), WATER, 2.2); [-1, 1].forEach(s => { limb(c, r, [[s * 7, -76], [s * 11, -101]], 8, RED); K.blob(c, r, s * 12, -105, 8, 6, RED, 3); }); queue(c, r, [[0, -82], [-4, -108], [8, -124]], 6, RED, 1); K.shape(c, r, [[-15, -76], [15, -76], [19, -56], [-19, -56]], RED, 3.5); tete(c, r, 0, -44, 0.5, Math.PI, { col: RED, clair: CREAM, iris: CREAM, gros: 1.2, imberbe: 1, oreille: YELLOW }); K.line(c, r, K.ellipsePts(0, -86, 21, 5, 16, 0, Math.PI), 3.5, INK, 0.2); });
      [[108, 60], [196, 58], [98, 84]].forEach(q => drop(c, r, q[0], q[1], 0.6, WATER)); fleche(c, r, 268, 66, 2.9); },
    gros_poumons: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); at(c, 162, 126, 0, 0.93, () => { tri(c, r, [-70, 4], [-106, -20], [-102, 28], YELLOW, 4); [-1, 1].forEach(s => K.shape(c, r, [[s * 28, -58], [s * 48, -88], [s * 62, -44]], RED, 4.5)); [-1, 1].forEach(s => K.shape(c, r, [[s * 37, -60], [s * 47, -76], [s * 55, -50]], YELLOW, 0)); K.blob(c, r, 0, 0, 80, 70, RED, 5); [-1, 1].forEach(s => { K.blob(c, r, s * 62, 40, 11, 8, RED, 3.5); K.blob(c, r, s * 26, 66, 12, 8, RED, 3.5); }); [-1, 1].forEach(s => K.blob(c, r, s * 40, 18, 24, 19, '#d9694f', 0)); TETE++; [-1, 1].forEach(s => oeil(c, r, s * 26, -20, 15, { iris: CREAM, pup: 0.8, poil: RED, trait: INK })); K.shape(c, r, [[-6, -3], [6, -3], [0, 4]], YELLOW, 2); K.blob(c, r, 0, 16, 6, 6, INK, 0); [-1, 1].forEach(s => [0, 1, 2].forEach(i => K.line(c, r, [[s * 50, 8 + i * 6], [s * 96, 0 + i * 11]], 2.4, INK, 0.3))); tri(c, r, [-15, -66], [4, -100], [18, -66], BLUE, 4); K.blob(c, r, 4, -101, 6, 6, YELLOW, 3); }); spark(c, r, 272, 60, 1); spark(c, r, 46, 60, 0.8); },
    anguille: (c, r) => { paper(c, r); angel(c, r, 200, 98, 0.9, { tilt: -0.05 }); tri(c, r, [62, G - 10], [36, G - 26], [40, G + 4], YELLOW, 3); chatLong(c, r, [[60, G - 11], [110, G - 26], [150, G - 8], [206, G - 16], [250, G - 42], [246, 96]], { w: 13, col: RED, k: 0.52, sansQueue: 1, clair: CREAM, iris: CREAM, mad: 1, dir: -0.7, bouche: 'cri', oreille: YELLOW, coiffe: POISSON }); bang(c, r, 220, 100, 0.5, RED); },
    peau_visqueuse: (c, r) => { paper(c, r, { noGround: true }); grossePatte(c, r, 204, 160, Math.PI + 0.12, 1.35, GRIS, 90); bub(c, r, 190, 156, 11); CAT.fishBody(c, r, 112, 96, 1.25, -0.5, {}); speed(c, r, 146, 128, 18, 3, -0.75); [[72, 150], [96, 164]].forEach(q => drop(c, r, q[0], q[1], 0.5, WATER)); },
    eau_trouble: (c, r) => { paper(c, r); const V = '#b9ae96'; [[112, 86, 0.9], [224, 108, 0.72]].forEach((q, i) => at(c, q[0], q[1], i ? 0.04 : -0.08, q[2], () => [-1, 1].forEach(s => K.shape(c, r, [[s * 11, -20], [s * 34, -50], [s * 40, -4]], V, 4.5)))); puff(c, r, 120, 122, 2.2, V); puff(c, r, 208, 134, 1.9, V); puff(c, r, 164, 92, 1.4, V); [[112, 92, 0.9, 1], [226, 108, 0.72, 0]].forEach(q => { TETE++; [-1, 1].forEach(s => oeil(c, r, q[0] + s * 17 * q[2], q[1], 12.5 * q[2], { iris: q[3] ? CREAM : YELLOW, lx: 0.3, poil: V, trait: INK })); K.shape(c, r, [[q[0] - 5 * q[2], q[1] + 13 * q[2]], [q[0] + 5 * q[2], q[1] + 13 * q[2]], [q[0], q[1] + 19 * q[2]]], RED, 2); [-1, 1].forEach(s => [0, 1].forEach(i => K.line(c, r, [[q[0] + s * 22 * q[2], q[1] + (16 + i * 7) * q[2]], [q[0] + s * 50 * q[2], q[1] + (12 + i * 12) * q[2]]], 1.8, INK, 0.3))); }); spark(c, r, 266, 62, 0.8); },
    bulle_de_savon: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); angel(c, r, 262, 116, 0.9, { tilt: 0.1 }); bub(c, r, 122, 112, 68); K.shape(c, r, [[100, 132], [144, 132], [152, 166], [92, 166]], RED, 4); tri(c, r, [94, 156], [70, 142], [74, 168], YELLOW, 3); [-1, 1].forEach(s => K.blob(c, r, 122 + s * 34, 136, 9, 8, RED, 3.2)); tete(c, r, 122, 108, 0.92, 0, { col: RED, clair: CREAM, iris: CREAM, gros: 1.16, lx: 0.5, oreille: YELLOW }); arc(c, r, 122, 112, 58, 58, 3.4, 4.5, 3.4, BLUE); arc(c, r, 122, 112, 58, 58, 0.3, 1.1, 3.4, YELLOW); speed(c, r, 46, 104, 18, 3); },
    fretiller: (c, r) => { paper(c, r, { noGround: true }); grossePatte(c, r, 122, 74, 0.7, 1.0, GRIS, 100); grossePatte(c, r, 122, 162, -0.7, 1.0, GRIS, 100); CAT.fishBody(c, r, 206, 114, 1.4, 0.1, {}); card(c, r, 262, 128, 0.5, 0.9, BLUE); speed(c, r, 160, 104, 20, 3); },
    insaisissable: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); at(c, 162, 12, 0, 1, () => { [-1, 1].forEach(s => limb(c, r, [[s * 22, 74], [s * 36, 32], [s * 34, 6]], 11, RED)); K.shape(c, r, [[-24, 82], [24, 82], [30, 138], [18, 156], [-18, 156], [-30, 138]], RED, 5); [-1, 1].forEach(s => limb(c, r, [[s * 16, 148], [s * 20, 172]], 10, RED)); tri(c, r, [-8, 150], [-34, 178], [-6, 174], YELLOW, 3.5); tete(c, r, 0, 74, 0.98, 0, { col: RED, clair: CREAM, iris: CREAM, gros: 1.22, pup: 0.6, bouche: 'o', oreille: YELLOW, coiffe: (cc, rr) => { tri(cc, rr, [-12, -30], [2, -58], [14, -30], BLUE, 4); K.blob(cc, rr, 2, -60, 5, 5, YELLOW, 2.5); } }); });
      [[96, 28, 90, 58], [228, 28, 234, 58], [104, 24, 101, 42]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 3.5, INK, 0.2)); [[72, 192, -0.7], [252, 192, -2.44], [60, 126, -0.12], [264, 126, Math.PI + 0.12]].forEach(q => grossePatte(c, r, q[0], q[1], q[2], 0.78, GRIS, 100)); },
    banc_de_poissons: (c, r) => { paper(c, r, { noGround: true }); wavy(c, r, 30, 296, 44, 3, BLUE, 2.5); wavy(c, r, 30, 296, 186, 3, BLUE, 2.5); CAT.fishBody(c, r, 204, 88, 1.25, 0, {}); [[104, 78, GREEN], [96, 138, OR], [190, 150, BLUE]].forEach(q => CAT.fishBody(c, r, q[0], q[1], 1.0, 0, { col: q[2], noHat: 1 })); fleche(c, r, 296, 118, 3.14); },
    le_bocal: (c, r) => { paper(c, r, { noGround: true }); K.shape(c, r, [[40, 180], [284, 180], [284, 214], [40, 214]], KR, 4); bub(c, r, 162, 104, 78); K.shape(c, r, [[98, 70], [162, 76], [226, 70]].concat(K.ellipsePts(162, 104, 74, 74, 18, -0.46, Math.PI + 0.46)), WATER, 2.5); CAT.fishBody(c, r, 186, 98, 0.95, 0.1, {}); [[126, 100, GREEN, -0.1], [142, 144, OR, 0.1], [198, 142, BLUE, -0.1]].forEach(q => CAT.fishBody(c, r, q[0], q[1], 0.8, q[3], { col: q[2], noHat: 1 })); K.blob(c, r, 162, 28, 40, 7, CREAM, 3); },
    // ----- le Chien -----
    en_boule: (c, r) => { paper(c, r, { zoom: 1 }); enBoule(c, r, 152, G, 0.92, { col: NUIT, clair: CREAM, coiffe: CASQUETTE }); z3(c, r, 186, 78); fleche(c, r, 40, 40, 0.7); fleche(c, r, 286, 92, 2.6); },
    montrer_les_crocs: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); at(c, 158, 112, -0.05, 2.75, () => tete(c, r, 0, 0, 1, 0, { col: NUIT, clair: CREAM, iris: RED, mad: 1, bouche: 'cri', gros: 1.05 })); spark(c, r, 134, 184, 0.9); },
    cerbere: (c, r) => { paper(c, r); const X = 104; queue(c, r, [[X - 32, G - 46], [X - 50, G - 60], [X - 48, G - 88]], 6, NUIT); [[X - 22, X - 24], [X + 18, X + 20]].forEach((q, i) => { limb(c, r, [[q[0], G - 30], [q[1], G - 4]], 8, NUIT); pied(c, r, q[1], G - 4, i ? CREAM : NUIT); }); [[148, 94], [172, 124], [128, 124]].forEach(q => limb(c, r, [[X + 18, G - 44], [q[0] - 8, q[1] + 6]], 11, NUIT)); K.shape(c, r, [[X - 35, G - 53], [X - 4, G - 60], [X + 26, G - 57], [X + 32, G - 28], [X - 33, G - 25]], NUIT, 4);
      [[150, 86, -0.1], [125, 124, -0.12], [179, 124, 0.14]].forEach((q, i) => tete(c, r, q[0], q[1], 0.54, q[2], { col: NUIT, clair: CREAM, iris: RED, mad: 1, dir: 0.6, bouche: i === 1 ? 'non' : 'cri', coiffe: i ? null : CASQUETTE })); [[238, 52], [268, 108], [242, 160]].forEach(a => angel(c, r, a[0], a[1], 0.45, { tilt: 0.1 })); },
    collier: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); K.shape(c, r, [[56, 130], [172, 130], [196, 224], [34, 224]], NUIT, 5); K.blob(c, r, 114, 206, 30, 26, CREAM, 0); K.shape(c, r, [[52, 134], [176, 134], [182, 166], [46, 166]], RED, 4.5); [66, 98, 130, 162].forEach(x => tri(c, r, [x - 9, 142], [x + 9, 142], [x, 172], YELLOW, 3)); [[178, 142, 0], [180, 158, 0]].forEach(q => tri(c, r, [q[0], q[1] - 8], [q[0] + 26, q[1]], [q[0], q[1] + 8], YELLOW, 3)); tete(c, r, 114, 88, 1.42, 0, { col: NUIT, clair: CREAM, lx: 0.7, bouche: 'non' }); grossePatte(c, r, 250, 152, Math.PI, 0.9, FLESH, 80); bang(c, r, 222, 150, 0.55, RED); spark(c, r, 262, 84, 0.9); },
    niche: (c, r) => { paper(c, r); K.shape(c, r, [[92, G], [92, 104], [162, 50], [232, 104], [232, G]], RED, 4.5); K.shape(c, r, [[76, 110], [162, 42], [248, 110], [238, 120], [162, 62], [86, 120]], BLUE, 3.5); K.shape(c, r, [[124, G], [124, 126], [162, 100], [200, 126], [200, G]], INK, 3); tete(c, r, 162, 146, 0.72, 0, { col: NUIT, clair: CREAM, gros: 1.12 }); [-1, 1].forEach(s => K.blob(c, r, 162 + s * 16, G - 3, 11, 6.5, CREAM, 3)); card(c, r, 226, G - 6, 1.3, 0.9, BLUE); },
    chien_mechant: (c, r) => { paper(c, r); K.line(c, r, [[232, G], [232, 96]], 4.5, INK, 0.2); K.shape(c, r, [[190, 48], [276, 52], [274, 106], [192, 104]], CREAM, 3.5); at(c, 232, 80, 0, 0.42, () => { [-1, 1].forEach(s => K.shape(c, r, [[s * 11, -26], [s * 34, -53], [s * 40, -11]], RED, 6)); K.blob(c, r, 0, 0, 42, 34, RED, 6); [-1, 1].forEach(s => { K.line(c, r, [[s * 28, -14], [s * 9, -4]], 7, INK, 0.2); K.blob(c, r, s * 17, 4, 5, 6, INK, 0); }); K.line(c, r, [[-14, 22], [0, 14], [14, 22]], 6, INK, 0.2); }); couche(c, r, 118, G, 0.94, { col: NUIT, clair: CREAM, dir: 0.2, coiffe: CASQUETTE, bouche: 'non' }); },
    a_l_affut: (c, r) => { paper(c, r); angel(c, r, 244, 96, 0.8, { tilt: -0.05 }); tete(c, r, 104, 118, 0.92, 0, { col: NUIT, clair: CREAM, dir: 0.7, gros: 1.22, pup: 1.3, coiffe: CASQUETTE }); [[60, G - 22, 32], [104, G - 20, 34], [146, G - 20, 30]].forEach(q => K.blob(c, r, q[0], q[1], q[2], q[2] * 0.8, GREEN, 4)); },
    ronger_son_frein: (c, r) => { paper(c, r); couche(c, r, 120, G, 0.94, { col: NUIT, clair: CREAM, dir: 0.5, mad: 1, iris: RED, bouche: 'non', coiffe: CASQUETTE }); at(c, 236, G - 14, -0.12, 1.1, () => { K.line(c, r, [[-24, 0], [22, 0]], 6, INK, 0.2); K.line(c, r, [[-24, 0], [22, 0]], 2.5, CREAM, 0.2); [-12, -2, 8].forEach(x => { K.line(c, r, [[x - 3, -11], [x, 0], [x - 3, 11]], 5, INK, 0.2); K.line(c, r, [[x - 3, -11], [x, 0], [x - 3, 11]], 2, CREAM, 0.2); }); tri(c, r, [-24, 0], [-38, -11], [-36, 11], CREAM, 3); K.shape(c, r, [[16, -11], [36, -2], [36, 4], [16, 11]], CREAM, 3); dot(c, r, 26, -2, 2.4); }); spark(c, r, 226, 118, 1); spark(c, r, 250, 98, 0.7); },
    // ----- les cartes sans classe -----
    stigmate: (c, r) => { paper(c, r, { night: true, noGround: true, zoom: 1 }); K.line(c, r, [[162, 224], [162, 140]], 78, INK, 0.4); K.line(c, r, [[162, 224], [162, 140]], 69, CREAM, 0.4); [[98, 78, -0.45], [138, 52, -0.14], [186, 52, 0.14], [226, 78, 0.45]].forEach(q => at(c, q[0], q[1], q[2], 1, () => { tri(c, r, [-6, -20], [6, -20], [0, -40], INK, 0); K.blob(c, r, 0, 0, 24, 28, CREAM, 4.5); K.blob(c, r, 0, 2, 11, 14, ROSE, 0); })); K.blob(c, r, 162, 124, 64, 50, CREAM, 4.5); K.blob(c, r, 162, 128, 44, 33, ROSE, 0); K.almond(c, r, 162, 126, 50, 27, RED, 0, 1, 1); [[160, 160, 1.1], [150, 188, 0.9]].forEach(d => drop(c, r, d[0], d[1], d[2], RED)); },
    parasite: (c, r) => { paper(c, r, { night: true, noGround: true, zoom: 1 }); assis(c, r, 108, 204, 1.02, { col: GRIS, raies: 1, clair: CREAM, sansPatte: 1, lx: 0.9, ly: 0.2, gros: 1.12, bouche: 'o', queue: [[-30, -10], [-54, -16], [-60, -44]] }); c.save(); c.setLineDash([8, 8]); K.line(c, r, [[136, 146], [176, 118], [214, 100], [226, 84], [246, 84], [252, 104], [238, 118], [214, 122], [180, 140], [144, 166]], 3.4, CREAM, 0.2); K.line(c, r, [[232, 90], [232, 104]], 2.6, CREAM, 0.1); K.line(c, r, [[242, 92], [242, 106]], 2.6, CREAM, 0.1); c.restore(); K.line(c, r, [[250, 52], [256, 42], [268, 42], [272, 52], [262, 62], [262, 70]], 4, CREAM, 0.2); dot(c, r, 262, 80, 3, CREAM); },
    // il a la queue en feu, et tout va bien
    braise_ardente: (c, r) => { paper(c, r, { zoom: 1 }); [-0.45, -0.15, 0.15, 0.45].forEach((a, i) => card(c, r, 124 + Math.sin(a) * 90, 190 - Math.cos(a) * 14, a, 1.5, [RED, BLUE, GREEN, YELLOW][i])); at(c, 0, 0, 0, 1, () => queue(c, r, [[156, 158], [200, 164], [232, 144], [230, 108], [240, 92]], 9.5, GRIS, 1)); assis(c, r, 122, G - 6, 0.98, { col: GRIS, raies: 1, clair: CREAM, queue: [[20, -10], [30, -10]], gros: 1.04 }); flame(c, r, 242, 92, 1.7); puff(c, r, 252, 34, 0.5, CREAM); [[214, 62], [268, 66]].forEach(q => dot(c, r, q[0], q[1], 2.6, RED)); [[46, 60], [44, 92]].forEach(q => heart(c, r, q[0], q[1], 0.8, RED)); },
    courte_paille: (c, r) => { paper(c, r, { noGround: true }); [[136, 156, 118, 58], [154, 152, 148, 46], [172, 152, 178, 50], [190, 156, 208, 104]].forEach(q => { K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 7, INK, 0.2); K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 3.5, YELLOW, 0.2); }); K.line(c, r, [[162, 226], [162, 176]], 66, INK, 0.3); K.line(c, r, [[162, 226], [162, 176]], 57, GRIS, 0.3); K.blob(c, r, 162, 172, 48, 28, GRIS, 4.5); [134, 153, 172, 191].forEach(x => K.blob(c, r, x, 158, 11.5, 11, GRIS, 3.5)); [[-20, 0], [20, 0]].forEach(q => K.line(c, r, [[162 + q[0], 196], [162 + q[0] * 0.5, 199]], 4, INK, 0.2));
      at(c, 64, G, -0.2, 0.34, () => CAT.rat(c, r, 0, 0, 1, {})); at(c, 98, G, -0.1, 0.32, () => CAT.toad(c, r, 0, 0, 1, { mouth: true })); at(c, 228, G, 0.1, 0.32, () => CAT.owl(c, r, 0, 0, 1, {})); A.flip(c, 268, G, 0.32, () => CAT.snake(c, r, 0, 0, 1, {})); [[74, 110], [236, 104]].forEach(q => { drop(c, r, q[0], q[1], 0.5, BLUE); drop(c, r, q[0] + 12, q[1] + 8, 0.4, BLUE); }); },
    // le chat aux yeux laser
    rayon_laser: (c, r) => { paper(c, r, { zoom: 1 }); angel(c, r, 190, 112, 0.74, { tilt: 0.22, halo: 0.5, shut: true }); angel(c, r, 264, 114, 0.74, { tilt: -0.18, halo: -0.4, shut: true }); K.shape(c, r, [[38, 150], [106, 150], [120, G + 2], [24, G + 2]], GRIS, 4.5); queue(c, r, [[30, 172], [30, 150]], 6, GRIS); tete(c, r, 74, 112, 1.16, 0, { col: GRIS, raies: 1, clair: CREAM, iris: RED, mad: 1, gros: 1.1, dir: 0.4, bouche: 'non' }); [[60, 108], [98, 108]].forEach(q => { K.shape(c, r, [[q[0], q[1] - 5], [304, q[1] - 5 + (q[0] < 80 ? 2 : -3)], [304, q[1] + 5 + (q[0] < 80 ? 2 : -3)], [q[0], q[1] + 5]], RED, 2.5); }); K.line(c, r, [[64, 108], [302, 109]], 2.6, CREAM, 0.1); bang(c, r, 190, 108, 0.5, YELLOW); bang(c, r, 264, 108, 0.5, YELLOW); },
    // il pilote
    rayon_tracteur: (c, r) => { paper(c, r, { zoom: 1 }); K.shape(c, r, [[132, 84], [192, 84], [250, G], [74, G]], YELLOW, 0); K.blob(c, r, 162, 58, 44, 40, GLASS, 4.5); tete(c, r, 162, 54, 0.66, 0, { col: GRIS, raies: 1, clair: CREAM, ly: 0.8, gros: 1.15 }); K.blob(c, r, 162, 82, 88, 18, BLUE, 5); [-60, -30, 0, 30, 60].forEach(d => K.blob(c, r, 162 + d, 84, 6, 6, YELLOW, 2.6)); angel(c, r, 162, 142, 0.72, { tilt: 0.5, halo: 0.8, shut: true }); [[104, 164], [220, 160]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[0], q[1] - 14]], 2.4, INK, 0.2)); },
    signal_ovni: (c, r) => { paper(c, r, { zoom: 1 }); angel(c, r, 238, 122, 1.0, { tilt: 0.16, halo: 0.3 }); [[200, 62, RED], [224, 46, YELLOW], [252, 46, BLUE], [276, 62, GREEN]].forEach(q => { K.blob(c, r, q[0], q[1], 9, 9, q[2], 3); [[-13, -9], [0, -15], [13, -9]].forEach(d => K.line(c, r, [[q[0] + d[0] * 0.8, q[1] + d[1] * 0.8], [q[0] + d[0] * 1.25, q[1] + d[1] * 1.25]], 2, INK, 0.1)); }); assis(c, r, 92, G, 0.86, { col: GRIS, raies: 1, clair: CREAM, lx: 0.7, ly: -0.8, gros: 1.12, queue: [[-30, -10], [-54, -16], [-60, -44]], coiffe: (cc, rr) => { K.shape(cc, rr, [[-30, -22], [0, -62], [30, -22], [0, -31]], '#c9ced6', 4); K.line(cc, rr, [[0, -62], [0, -76]], 3.5, INK, 0.1); K.blob(cc, rr, 0, -78, 6, 6, RED, 3); } }); [[14, 0.95], [24, 0.6]].forEach(q => { c.save(); c.globalAlpha = q[1]; arc(c, r, 92, 30, q[0], q[0], -0.9, 0.9, 3.5, GREEN); arc(c, r, 92, 30, q[0], q[0], Math.PI - 0.9, Math.PI + 0.9, 3.5, GREEN); c.restore(); }); },
    implant: (c, r) => { paper(c, r, { zoom: 1 }); assis(c, r, 118, G, 1.0, { col: GRIS, raies: 1, clair: CREAM, sansPatte: 1, lx: 0.9, ly: 0.1, gros: 1.12, bouche: 'o', queue: [[-30, -10], [-54, -16], [-60, -44]] }); const M = '#c9ced6'; K.line(c, r, [[144, 122], [186, 134], [214, 104]], 17, INK, 0.2); K.line(c, r, [[144, 122], [186, 134], [214, 104]], 10.5, M, 0.2); K.blob(c, r, 186, 133, 7, 7, YELLOW, 3); K.blob(c, r, 218, 98, 15, 13, M, 3.6); [[-9, -10], [0, -14], [9, -10]].forEach(d => tri(c, r, [218 + d[0] - 3.4, 98 + d[1]], [218 + d[0] + 3.4, 98 + d[1]], [218 + d[0] * 1.5, 98 + d[1] - 13], INK, 0)); K.line(c, r, [[244, 56], [250, 46], [262, 46], [266, 56], [256, 66], [256, 74]], 4, INK, 0.2); dot(c, r, 256, 84, 3); [[196, 78], [240, 116]].forEach(q => spark(c, r, q[0], q[1], 0.6, YELLOW)); },
    // ----- les cartes de Melchisedec -----
    trou_de_memoire: (c, r) => { paper(c, r, { noGround: true, zoom: 1 }); K.shape(c, r, [[62, 128], [104, 96], [166, 106], [226, 92], [262, 130], [244, 178], [180, 196], [110, 188], [68, 164]], INK, 0); tete(c, r, 162, 118, 1.1, 0, { col: NUIT, clair: 0, iris: RED, gros: 1.15 }); K.shape(c, r, [[62, 146], [104, 152], [166, 148], [226, 154], [262, 146], [244, 182], [180, 198], [110, 190], [68, 172]], INK, 0); [-1, 1].forEach(s => { K.blob(c, r, 162 + s * 44, 152, 14, 10, NUIT, 4); [-4, 3].forEach(d => K.line(c, r, [[162 + s * 44 + d, 154], [162 + s * 44 + d, 160]], 2, CREAM, 0.1)); }); [[60, 122], [100, 90], [232, 86], [268, 130], [246, 186], [104, 194]].forEach(q => tri(c, r, [q[0] - 10, q[1] + 5], [q[0] + 2, q[1] - 10], [q[0] + 11, q[1] + 6], PAPER, 2.5)); omen(c, r, 58, 52, 1.2); at(c, 264, 50, 0.5, 1, () => { K.shape(c, r, [[-18, -10], [18, -10], [18, 10], [-18, 10]], RED, 3); K.shape(c, r, [[-18, -10], [-4, -10], [-4, 10], [-18, 10]], BLUE, 3); }); },
    sans_pere: (c, r) => { paper(c, r); K.line(c, r, [[190, 40], [190, 52]], 2.5, INK, 0.1); K.shape(c, r, [[122, 52], [258, 52], [258, 132], [122, 132]], KR, 4); [156, 224].forEach(x => { K.blob(c, r, x, 92, 26, 31, PAPER, 3); c.save(); c.setLineDash([5, 5]); at(c, x, 98, 0, 0.4, () => { [-1, 1].forEach(s => K.line(c, r, [[s * 14, -30], [s * 34, -53], [s * 40, -14]], 5, INK, 0.2)); K.line(c, r, K.ellipsePts(0, 0, 42, 34, 22).concat([[42, 0]]), 5, INK, 0.2); }); c.restore(); });
      at(c, 84, G, 0, 0.66, () => { queue(c, r, [[-24, -12], [-48, -14], [-54, -36]], 7, NUIT); K.shape(c, r, [[-20, -56], [20, -56], [32, -16], [28, 0], [-28, 0], [-32, -16]], NUIT, 4.5); [-1, 1].forEach(s => K.blob(c, r, s * 11, -4, 10, 6, NUIT, 3.5)); const hy = -84; [-1, 1].forEach(s => K.shape(c, r, [[s * 10, hy - 22], [s * 33, hy - 50], [s * 38, hy - 8]], NUIT, 4.5)); K.blob(c, r, 0, hy, 40, 32, NUIT, 4.5); K.almond(c, r, 0, hy - 4, 22, 14, RED, 0, 1, 1); K.shape(c, r, [[-4.5, hy + 13], [4.5, hy + 13], [0, hy + 18]], RED, 2); K.line(c, r, [[-10, hy + 26], [0, hy + 21], [10, hy + 26]], 2.6, CREAM, 0.2); [-1, 1].forEach(s => [0, 1, 2].forEach(i => K.line(c, r, [[s * 24, hy + 11 + i * 4], [s * 56, hy + 5 + i * 8]], 2.2, INK, 0.3))); at(c, 2, hy - 24, -0.16, 1.5, () => COURONNE(c, r)); }); }
  });

  window.drawCatArt = function (ctx, id, seed) {
    const f = CAT.scenes[id] || S[id]; if (!f) return false;
    CAT.on = 1; ctx.save(); try { f(ctx, K.rnd(seed || 41)); } finally { CAT.on = 0; ctx.restore(); }
    K.shape(ctx, K.rnd(77), [[22, 14], [162, 9], [302, 14], [306, 112], [302, 210], [162, 215], [22, 210], [18, 112]], null, 4.5); return true;
  };
  // Les yeux ouverts, en entier dans l'image : un œil à moitié caché (une patte, le cadre) garde sa pupille peinte, et l'autre œil de la même tête
  // aussi, sinon elle loucherait. Chaque œil : x, y, r (repère 324 x 224), iris, poil, trait, large (taille de la pupille, 0 = en fente),
  // sourcil (x1, y1, x2, y2, épaisseur) ou null, tete (pour cligner des deux ensemble).
  window.catEyes = function (id) {
    const k = 3, c = document.createElement('canvas'); c.width = 324 * k; c.height = 224 * k; const x = c.getContext('2d', { willReadFrequently: true }); x.scale(k, k);
    NOTES = []; let yeux; try { if (!window.drawCatArt(x, id)) return []; yeux = NOTES; } finally { NOTES = null; }
    const proche = (a, b) => Math.abs((a >> 16) - (b >> 16)) + Math.abs((a >> 8 & 255) - (b >> 8 & 255)) + Math.abs((a & 255) - (b & 255)) < 40;
    const cache = {}; yeux.forEach(o => { const pts = o.vu.filter(q => q), mal = pts.filter(q => q[2] < 0 || !proche(q[2], pixel(x, q[0], q[1]))).length; if (mal > 1) cache[o.tete] = 1; });
    const arr = v => Math.round(v * 10) / 10, t0 = yeux.length ? yeux[0].tete : 0;
    return yeux.filter(o => !cache[o.tete]).map(o => { const m = o.m, q = Math.sqrt(Math.abs(m.a * m.d - m.b * m.c)) / k, pt = (a, b) => [arr((m.a * a + m.c * b + m.e) / k), arr((m.b * a + m.d * b + m.f) / k)], s = o.sourcil;
      return { x: pt(o.x, o.y)[0], y: pt(o.x, o.y)[1], r: arr(o.rad * q), iris: o.iris, poil: o.poil, trait: o.trait, large: Math.round(o.large * 100) / 100, sourcil: s ? pt(s[0][0], s[0][1]).concat(pt(s[1][0], s[1][1]), [arr(5 * q)]) : null, tete: o.tete - t0 }; });
  };
})();
