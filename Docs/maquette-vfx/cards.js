// Cartes provisoires dessinées en code, pour la maquette des effets uniquement.
// Les vraies illustrations viendront plus tard ; ici on veut juste une base encre + aplats façon tarot.
(function () {
  const W = 512, H = 800;
  const INK = '#15131a', CREAM = '#efe4c8', HOT = '#c2412b';
  let RED = '#c2412b', GREEN = '#4f7d55';   // « let » : la forme démoniaque d'un héros (DEMON) les assombrit le temps du dessin
  let BLUE = '#2b4f8f', YELLOW = '#e0ac35', FLESH = '#eac39a';

  function rnd(seed) { let s = seed; return () => { s = (s * 16807) % 2147483647; return s / 2147483647; }; }

  // Trait « posé » (drawCard le met à 1 le temps d'une carte) : chaque segment ne prend qu'un seul tirage au hasard, quel que soit son découpage,
  // et un œil fermé en use autant qu'un œil ouvert. Une forme qui grandit ou un clignement ne font donc plus trembler tout le reste de la carte
  // à cette image-là : seule la chose qui bouge change. Hors des cartes (inkKit pour les autres outils), le trait reste celui d'avant, au tirage près.
  let STEADY = 0;
  // Trait à la main : on découpe le segment et on le fait trembler un peu.
  function wobblyPath(ctx, pts, r, amp, closed, keep) {
    if (!keep) ctx.beginPath();
    const n = pts.length;
    for (let i = 0; i < (closed ? n : n - 1); i++) {
      const a = pts[i], b = pts[(i + 1) % n];
      const steps = Math.max(2, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 14));
      const rr = STEADY ? rnd(1 + Math.floor(r() * 2147483645)) : r;
      for (let k = 0; k <= steps; k++) {
        const t = k / steps;
        const x = a[0] + (b[0] - a[0]) * t + (rr() - 0.5) * amp;
        const y = a[1] + (b[1] - a[1]) * t + (rr() - 0.5) * amp;
        if (i === 0 && k === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      }
    }
    if (closed) ctx.closePath();
  }

  let AMP = 2.2;
  function shape(ctx, r, pts, fill, lw, closed) {
    wobblyPath(ctx, pts, r, AMP, closed !== false);
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (lw) { ctx.lineWidth = lw; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.lineCap = 'round'; ctx.stroke(); }
  }

  function ellipsePts(cx, cy, rx, ry, n, a0, a1) {
    const pts = []; a0 = a0 || 0; a1 = a1 === undefined ? Math.PI * 2 : a1;
    for (let i = 0; i < n; i++) { const a = a0 + (a1 - a0) * i / n; pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); }
    return pts;
  }

  function blob(ctx, r, cx, cy, rx, ry, fill, lw) { shape(ctx, r, ellipsePts(cx, cy, rx, ry, 28), fill, lw); }

  function hatch(ctx, r, x0, y0, x1, y1, n, len, ang) {
    ctx.strokeStyle = INK; ctx.lineWidth = 1.6; ctx.lineCap = 'round';
    for (let i = 0; i < n; i++) {
      const t = i / (n - 1), x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t, l = len * (0.6 + r() * 0.6);
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + Math.cos(ang) * l, y + Math.sin(ang) * l); ctx.stroke();
    }
  }

  function frame(ctx, r, numeral, name, sky) {
    if (DEMON) { sky = HOT; numeral = 'XV'; }
    if (PRISON) sky = WALL;
    ctx.fillStyle = CREAM; ctx.fillRect(0, 0, W, H);
    ctx.fillStyle = sky; ctx.fillRect(40, 96, W - 80, H - 208);
    if (PRISON) cellWall(ctx, name);
    shape(ctx, r, [[18, 18], [W - 18, 18], [W - 18, H - 18], [18, H - 18]], null, 9);
    shape(ctx, r, [[40, 96], [W - 40, 96], [W - 40, H - 112], [40, H - 112]], null, 4);
    shape(ctx, r, [[40, 40], [W - 40, 40], [W - 40, 96], [40, 96]], null, 4);
    shape(ctx, r, [[40, H - 112], [W - 40, H - 112], [W - 40, H - 42], [40, H - 42]], null, 4);
    ctx.fillStyle = INK; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.font = 'bold 38px Georgia, "DejaVu Serif", serif'; ctx.fillText(numeral, W / 2, 70);
    ctx.font = 'bold 40px Georgia, "DejaVu Serif", serif'; ctx.fillText(name.split('').join(' '), W / 2, H - 76);
  }

  // « heroGround » : le sol jaune des cartes de héros. (Il s'appelait « ground », comme le sol des cartes d'événement plus bas, qui le remplaçait : les planches exportées le 8 décembre n'avaient plus de sol.)
  function heroGround(ctx, r, color) {
    if (DEMON) color = '#2b2433';
    if (PRISON) { cellFloor(ctx); return; }
    shape(ctx, r, [[42, 600], [150, 572], [300, 590], [470, 566], [470, H - 114], [42, H - 114]], color, 4);
    hatch(ctx, r, 70, 640, 440, 650, 22, 22, 0.5);
    for (let i = 0; i < 5; i++) { const x = 80 + i * 84 + r() * 20; shape(ctx, r, [[x, 606], [x + 6, 584], [x + 12, 606]], GREEN, 3); }
  }

  function sun(ctx, r, cx, cy, rad, color) {
    for (let i = 0; i < 16; i++) {
      const a = i / 16 * Math.PI * 2, l = i % 2 ? rad * 1.9 : rad * 1.5;
      shape(ctx, r, [[cx + Math.cos(a - 0.12) * rad, cy + Math.sin(a - 0.12) * rad], [cx + Math.cos(a) * l, cy + Math.sin(a) * l], [cx + Math.cos(a + 0.12) * rad, cy + Math.sin(a + 0.12) * rad]], i % 2 ? RED : YELLOW, 2.5);
    }
    blob(ctx, r, cx, cy, rad, rad, color, 4);
  }
  // L'éclipse (demande de Loïc, 9 décembre : « au lieu du soleil j'aimerais qu'il y ait une éclipse ») : le soleil du Rat révélé.
  // Un disque noir devant le soleil : il n'en reste qu'un mince anneau de feu et ses rayons.
  function eclipse(ctx, r, cx, cy, rad) {
    for (let i = 0; i < 16; i++) {
      const a = i / 16 * Math.PI * 2, l = i % 2 ? rad * 1.9 : rad * 1.5;
      shape(ctx, r, [[cx + Math.cos(a - 0.12) * rad, cy + Math.sin(a - 0.12) * rad], [cx + Math.cos(a) * l, cy + Math.sin(a) * l], [cx + Math.cos(a + 0.12) * rad, cy + Math.sin(a + 0.12) * rad]], YELLOW, 2.5);
    }
    blob(ctx, r, cx, cy, rad * 1.14, rad * 1.14, YELLOW, 3.5);
    blob(ctx, r, cx, cy, rad * 0.88, rad * 0.88, '#17131c', 0);
  }

  function eye(ctx, r, cx, cy, rad, iris, pup) {
    // forme démoniaque : l'œil luit, jaune, fendu d'une pupille verticale
    if (DEMON) { blob(ctx, r, cx, cy, rad, rad, YELLOW, 5); blob(ctx, r, cx, cy, rad * 0.56, rad * 0.56, HOT, 3); blob(ctx, r, cx, cy, rad * 0.13, rad * 0.5, INK, 0); return; }
    blob(ctx, r, cx, cy, rad, rad, CREAM, 5);
    blob(ctx, r, cx, cy, rad * 0.62, rad * 0.62, iris, 3);
    blob(ctx, r, cx + rad * 0.08, cy, rad * (pup || 0.3), rad * (pup || 0.3), INK, 0);
  }

  // Les cornes de la forme démoniaque, posées là où le héros porte son chapeau : x, y = milieu du front, w = largeur de la tête.
  function horns(ctx, r, x, y, w) {
    [-1, 1].forEach(m => shape(ctx, r, [[x + m * w * 0.14, y + 2], [x + m * w * 0.44, y - w * 0.02], [x + m * w * 0.66, y - w * 0.34], [x + m * w * 0.6, y - w * 0.74], [x + m * w * 0.44, y - w * 0.4], [x + m * w * 0.26, y - w * 0.24]], CREAM, 6));
    [-1, 1].forEach(m => line(ctx, r, [[x + m * w * 0.36, y - w * 0.16], [x + m * w * 0.5, y - w * 0.1]], 3, INK, 0.3));
  }

  // Une partie du dessin qui bouge : pivot, rotation, décalage, étirement.
  function grp(ctx, px, py, ang, dx, dy, sx, sy, fn) {
    ctx.save(); ctx.translate(px + (dx || 0), py + (dy || 0)); ctx.rotate(ang || 0); ctx.scale(sx || 1, sy || 1); ctx.translate(-px, -py); fn(); ctx.restore();
  }
  // ---------- Boucles de repos parfaites (demande de Loïc du 13 décembre : « je veux que les animations des cartes comme celle du diable soient des loops parfaites ») ----------
  // Le jeu rejoue sans fin les 12 premières images d'une planche (une seconde à 12 images/s) ; une carte d'événement, ses 36 images (2π secondes).
  // Tout ce qui vit au repos doit donc retomber exactement sur sa première image au bout de la boucle : un balancement fait un nombre entier
  // d'allers-retours par boucle (osc), une roue tourne d'un nombre entier de crans, un œil cligne toujours à la même image, ce qui monte ou tombe
  // naît et s'efface sans à-coup, et rien ne change le tremblé du reste de la carte (voir STEADY, closedLike).
  // Contrôle : node outils/boucles.js tout (l'image d'après la dernière doit redonner l'image 0, au pixel près, et le cadre ne doit jamais bouger).
  let LOOP = 1;   // durée de la boucle de repos de la carte en train d'être dessinée : drawCard la règle (1 s, ou 2π s pour une carte d'événement)
  const TAU1 = Math.PI * 2;
  // n allers-retours par boucle, déphasés de ph ; sur une carte figée (P.t = 0) il vaut sin(ph), comme les sinus qu'il remplace
  const osc = (P, n, ph) => Math.sin((P.t || 0) * TAU1 / LOOP * (n || 1) + (ph || 0));
  // l'horloge de la planche (image k : k / 12 s), la même pendant l'action que pendant le repos : après un coup, la vie de repos reprend sans saut
  const loopT = P => (P.lc !== undefined ? P.lc : (P.t || 0));
  // Pose d'une carte : an = élan avant le coup, st = coup porté (retombe vite), act = effet tenu,
  // hop = petit sursaut, t = temps local, f = numéro d'image (le trait « bout » sur 3 variantes).
  const Z = { an: 0, st: 0, act: 0, hop: 0, t: 0, f: 0 };
  const ss = (a, b, x) => { const t = Math.max(0, Math.min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
  function poseAt(t, f) {
    const hit = ss(0.80, 0.92, t);
    return { an: ss(0.30, 0.72, t) * (1 - ss(0.78, 0.90, t)), st: hit * (1 - ss(1.5, 2.3, t)), act: hit * (1 - ss(2.9, 3.6, t)),
             hop: t > 0.92 ? Math.exp(-(t - 0.92) * 4.5) : hit, t: t, f: f || 0 };
  }

  // ---------- L'Enlèvement : le héros enlevé par l'ovni revient avec un membre en fer-blanc, et l'ancien traîne à ses pieds, plein de parasites ----------
  // ROBOT : -1 personne, sinon le membre remplacé (0 bras gauche, 1 bras droit, 2 jambe gauche, 3 jambe droite).
  let ROBOT = -1;
  const TIN = '#b9c2c4', TIN2 = '#8b979b', ALIEN = '#a6d13c';   // ALIEN : le vert acide de tout ce qui vient de l'ovni
  const LC = (i, col) => ROBOT === i ? TIN : col;          // la couleur d'un membre : fer-blanc s'il a été remplacé
  // les rivets le long d'un membre en fer-blanc, et la rotule au coude ou au genou
  function tinDeco(ctx, r, a, b, joint) {
    const n = Math.max(2, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 26));
    for (let i = 0; i < n; i++) { const t = (i + 0.5) / n; blob(ctx, r, a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, 4.2, 4.2, INK, 0); }
    if (joint) { blob(ctx, r, joint[0], joint[1], 15, 15, TIN2, 5); blob(ctx, r, joint[0], joint[1], 4.5, 4.5, INK, 0); }
  }
  // la pince au bout d'un bras en fer-blanc
  function tinClaw(ctx, r, x, y, ang) {
    grp(ctx, x, y, ang, 0, 0, 1, 1, () => {
      shape(ctx, r, [[x - 4, y - 14], [x + 26, y - 20], [x + 30, y - 9], [x + 8, y - 4]], TIN, 4.5);
      shape(ctx, r, [[x - 4, y + 14], [x + 26, y + 20], [x + 30, y + 9], [x + 8, y + 4]], TIN, 4.5);
      blob(ctx, r, x, y, 11, 11, TIN2, 4.5);
    });
  }
  // la petite antenne à ampoule rouge : elle clignote doucement
  function tinBulb(ctx, r, x, y, dx, dy, P) {
    line(ctx, r, [[x, y], [x + dx, y + dy]], 4, INK, 0.5);
    const on = 0.5 + 0.5 * Math.sin(loopT(P) * Math.PI * 2);
    blob(ctx, r, x + dx, y + dy, 8 + 1.5 * on, 8 + 1.5 * on, RED, 3.5);
    blob(ctx, r, x + dx - 2, y + dy - 2, 2.2, 2.2, CREAM, 0);
  }
  // un parasite : une petite tique verte, pattes écartées
  function tick(ctx, r, x, y, k, a) {
    grp(ctx, x, y, a || 0, 0, 0, 1, 1, () => {
      ctx.lineWidth = 2.6; ctx.strokeStyle = INK; ctx.lineCap = 'round';
      for (let i = -1; i <= 1; i++) { ctx.beginPath(); ctx.moveTo(x - 13 * k, y + i * 5 * k - 4 * k); ctx.lineTo(x + 13 * k, y + i * 5 * k + 4 * k); ctx.stroke(); }
      blob(ctx, r, x, y, 9.5 * k, 8 * k, ALIEN, 3.2); blob(ctx, r, x + 4.5 * k, y - 1.5 * k, 2 * k, 2 * k, INK, 0);
    });
  }
  // le membre arraché, couché au premier plan. c1 : la manche ou la peau ; c2 : la main, la patte ou le bout ; toes : des doigts au bout
  function torn(ctx, r, cx, cy, c1, c2, toes, P, dots) {
    const t = loopT(P);
    ctx.save(); ctx.translate(cx, cy); ctx.scale(1.2, 1.2); ctx.translate(-cx, -cy);
    grp(ctx, cx, cy, -0.05, 0, 0, 1, 1, () => {
      // le bout : main, patte ou pointe
      // toujours trois doigts écartés au bout : on doit lire une main (ou une patte) au premier coup d'œil, jamais un simple bout rond
      const dl = toes ? 96 : 88;
      for (let i = -1; i <= 1; i++) shape(ctx, r, [[cx + 62, cy + i * 9 - 5], [cx + dl, cy + i * 16 - 4], [cx + dl + 3, cy + i * 16 + 1], [cx + dl, cy + i * 16 + 5], [cx + 62, cy + i * 9 + 5]], c2, 4);
      blob(ctx, r, cx + 56, cy, 17, 16, c2, 5);
      // la manche, déchirée du côté gauche
      shape(ctx, r, [[cx - 62, cy - 18], [cx - 50, cy - 8], [cx - 66, cy - 1], [cx - 52, cy + 8], [cx - 64, cy + 18], [cx + 44, cy + 17], [cx + 44, cy - 17]], c1, 5);
      if (dots) for (let i = 0; i < 3; i++) blob(ctx, r, cx - 26 + i * 26, cy, 5, 5, YELLOW, 0);
      // quelques fils qui pendent, et la coupure
      line(ctx, r, [[cx - 58, cy - 10], [cx - 80, cy - 16]], 2.6, INK, 1); line(ctx, r, [[cx - 60, cy + 2], [cx - 84, cy + 4]], 2.6, INK, 1); line(ctx, r, [[cx - 58, cy + 12], [cx - 78, cy + 20]], 2.6, INK, 1);
      blob(ctx, r, cx - 54, cy, 4.5, 9, RED, 0);
    });
    // les parasites : ils grouillent dessus, lentement, et deux s'en vont sur le sol
    const w = i => Math.sin(t * Math.PI * 2 + i * 1.7);
    tick(ctx, r, cx - 24 + 3 * w(0), cy - 5 + 2 * w(1), 1, 0.3 + 0.2 * w(2));
    tick(ctx, r, cx + 10 + 3 * w(3), cy + 6 + 2 * w(4), 0.9, -0.5 + 0.2 * w(5));
    tick(ctx, r, cx + 40 + 2 * w(6), cy - 6 + 2 * w(7), 0.8, 1.1 + 0.2 * w(8));
    tick(ctx, r, cx - 96 + 4 * w(9), cy + 16 + 1.5 * w(10), 0.85, 2.6 + 0.15 * w(11));
    tick(ctx, r, cx - 122 + 4 * w(12), cy - 8 + 1.5 * w(13), 0.7, 3.4 + 0.15 * w(14));
    ctx.restore();
  }

  // ---------- La prison de Guantanamen : le héros en cellule ----------
  // (demande de Loïc du 24 décembre : « ça serait bien qu'en combat, on voit que la personne soit emprisonnée »)
  // PRISON : la même carte, mais au cachot. Mur d'ardoise, lucarne à barreaux et rayon de lune, dalles de pierre, habits rayés, boulet au pied,
  // et plus d'arme : une cuillère, un gobelet, un balai, une lime. Le chapeau, le nom et la silhouette restent, on doit savoir qui c'est.
  // Planches flip_<classe>_prison ; la grille, elle, est une image à part (prison_cage dans etats.js), pour que le héros vive derrière.
  let PRISON = 0, STRIPE = null;
  const WALL = '#4b5160', WALL2 = '#3a3f4c', WALL3 = '#5c6373', SLAB = '#8f9299', SLAB2 = '#6f737c', STEEL = '#aab3ba', STEEL2 = '#7d868d', NIGHT0 = '#1c2036';
  const HB = col => PRISON ? STRIPE : col;   // un habit : rayé en prison
  // la vie du prisonnier au repos : il tapote son gobelet, balaie, lime… un aller-retour (ou n) par boucle d'une seconde, 0 hors de prison
  const bored = (P, n) => PRISON ? Math.sin(loopT(P) * TAU1 * (n || 1)) : 0;
  // la toile rayée crème et noire, un peu tremblée comme le reste du trait ; trois variantes pour le trait qui « bout »
  function prisonCloth(ctx, f) {
    const c = document.createElement('canvas'); c.width = 512; c.height = 528; const x = c.getContext('2d'), q = rnd(401 + 977 * f), step = 44;
    x.fillStyle = CREAM; x.fillRect(0, 0, 512, 528); x.fillStyle = INK;
    for (let y = 0; y < 528; y += step) {
      const up = [], dn = [];
      for (let k = 0; k <= 32; k++) { const e = k === 0 || k === 32 ? 0 : 1; up.push([k * 16, y + 11 + (q() - 0.5) * 2.6 * e]); dn.push([k * 16, y + 32 + (q() - 0.5) * 2.6 * e]); }
      x.beginPath(); up.concat(dn.reverse()).forEach((p, i) => i ? x.lineTo(p[0], p[1]) : x.moveTo(p[0], p[1])); x.closePath(); x.fill();
    }
    return ctx.createPattern(c, 'repeat');
  }
  // où sont la lucarne (son milieu) et les jours comptés à la craie (cinq, cinq, deux), pour chaque héros : là où sa silhouette laisse de la place
  const CELLS = {
    'LE RAT': [[398, 178], [362, 462], [414, 462], [362, 510]], 'LE CRAPAUD': [[104, 178], [354, 138], [406, 138], [354, 186]], 'LE HIBOU': [[420, 184], [54, 250], [54, 298], [54, 346]],
    'LE SERPENT': [[150, 170], [402, 318], [402, 366], [402, 414]], 'LE POISSON': [[112, 180], [54, 262], [54, 310], [54, 358]], 'LE CHIEN': [[420, 160], [58, 430], [108, 430], [58, 478]] };
  function cellWall(ctx, name) {
    const q = rnd(613), C = CELLS[name] || CELLS['LE RAT'], wx = C[0][0], wy = C[0][1];
    ctx.save(); ctx.beginPath(); ctx.rect(40, 96, W - 80, H - 208); ctx.clip();
    // les pierres du mur
    for (let row = 0; row < 11; row++) {
      const y = 96 + row * 50; line(ctx, q, [[36, y + 50], [476, y + 48]], 3.2, WALL2, 1.4);
      for (let i = 0; i < 6; i++) { const x = 40 + ((row % 2) ? 46 : 0) + i * 92 + (q() - 0.5) * 14; line(ctx, q, [[x, y + 2], [x + 2, y + 48]], 3.2, WALL2, 1.2); if (q() < 0.3) { ctx.save(); ctx.globalAlpha = 0.5; ctx.fillStyle = WALL3; ctx.fillRect(x + 8, y + 7, 70, 34); ctx.restore(); } }
    }
    // le rayon de lune, de la lucarne au sol
    ctx.save(); ctx.globalAlpha = 0.16; ctx.fillStyle = '#e9e6c8'; const s = wx > 256 ? -1 : 1;
    ctx.beginPath(); ctx.moveTo(wx - 34, wy - 40); ctx.lineTo(wx + 34, wy - 40); ctx.lineTo(wx + 34 + s * 250, 700); ctx.lineTo(wx - 34 + s * 170, 700); ctx.closePath(); ctx.fill(); ctx.restore();
    // la lucarne : la nuit, un croissant de lune, trois barreaux
    shape(ctx, q, [[wx - 48, wy - 50], [wx + 48, wy - 50], [wx + 48, wy + 50], [wx - 48, wy + 50]], SLAB2, 5);
    shape(ctx, q, [[wx - 35, wy - 37], [wx + 35, wy - 37], [wx + 35, wy + 37], [wx - 35, wy + 37]], NIGHT0, 4);
    blob(ctx, q, wx + 6, wy - 4, 19, 19, '#f3e7b4', 0); blob(ctx, q, wx + 15, wy - 10, 16, 16, NIGHT0, 0);
    [-18, 0, 18].forEach(d => { line(ctx, q, [[wx + d, wy - 36], [wx + d, wy + 36]], 9, INK, 0.4); line(ctx, q, [[wx + d, wy - 35], [wx + d, wy + 35]], 4.5, STEEL, 0.4); });
    // les jours comptés à la craie
    [5, 5, 2].forEach((n, g) => { const [tx, ty] = C[g + 1]; for (let i = 0; i < Math.min(4, n); i++) line(ctx, q, [[tx + i * 9, ty], [tx + i * 9 + 1.5, ty + 32]], 3.6, '#d9d8d2', 0.8); if (n === 5) line(ctx, q, [[tx - 6, ty + 25], [tx + 33, ty + 6]], 3.6, '#d9d8d2', 0.8); });
    ctx.restore();
  }
  function cellFloor(ctx) {
    const q = rnd(617);
    shape(ctx, q, [[42, 584], [470, 580], [470, H - 114], [42, H - 114]], SLAB, 4);
    line(ctx, q, [[44, 632], [468, 629]], 3, SLAB2, 1);
    [[128, 584, 96, 630], [246, 583, 236, 630], [364, 582, 384, 629], [170, 632, 146, 684], [310, 630, 322, 684], [432, 630, 462, 676]].forEach(a => line(ctx, q, [[a[0], a[1]], [a[2], a[3]]], 3, SLAB2, 0.8));
  }
  // le boulet et sa chaîne : du pied (fx, fy) à la boule (x, y)
  function boulet(ctx, r, fx, fy, x, y, k) {
    k = k || 1; const n = Math.max(3, Math.round(Math.hypot(x - fx, y - fy) / 19));
    for (let i = 0; i < n; i++) { const u = (i + 0.35) / n, cx = fx + (x - fx) * u, cy = fy + (y - fy) * u + 12 * Math.sin(Math.PI * u); blob(ctx, r, cx, cy, i % 2 ? 6 : 9, i % 2 ? 4 : 6.5, null, 7.5); ctx.strokeStyle = STEEL; ctx.lineWidth = 3; ctx.stroke(); }
    blob(ctx, r, x, y, 36 * k, 36 * k, '#2c2f38', 6); blob(ctx, r, x - 12 * k, y - 13 * k, 9 * k, 7 * k, '#7f8794', 0);
    shape(ctx, r, [[x - 9 * k, y - 34 * k], [x + 9 * k, y - 34 * k], [x + 9 * k, y - 46 * k], [x - 9 * k, y - 46 * k]], STEEL2, 4.5);
  }
  // l'anneau de fer à la cheville
  const shackle = (ctx, r, x, y, w) => { shape(ctx, r, [[x - w, y - 8], [x + w, y - 8], [x + w, y + 8], [x - w, y + 8]], STEEL, 4.5); };
  // la cuillère du Rat : (x, y) = le poing, le creux vers le haut quand ang = 0
  function spoon(ctx, r, x, y, ang) {
    grp(ctx, x, y, ang, 0, 0, 1, 1, () => {
      shape(ctx, r, [[x - 6, y + 26], [x - 5, y - 66], [x + 5, y - 66], [x + 6, y + 26]], STEEL, 4.5);
      blob(ctx, r, x, y - 92, 21, 31, STEEL, 5.5); blob(ctx, r, x + 2, y - 92, 12, 20, STEEL2, 0); line(ctx, r, [[x - 9, y - 104], [x - 11, y - 88]], 3, CREAM, 0.3);
    });
  }
  // le gobelet de fer-blanc : (x, y) = le milieu
  function tinCup(ctx, r, x, y, ang, k) {
    grp(ctx, x, y, ang, 0, 0, k || 1, k || 1, () => {
      line(ctx, r, [[x + 34, y - 26], [x + 62, y - 20], [x + 60, y + 14], [x + 32, y + 20]], 13, INK, 0.5); line(ctx, r, [[x + 34, y - 26], [x + 62, y - 20], [x + 60, y + 14], [x + 32, y + 20]], 5.5, STEEL, 0.5);
      shape(ctx, r, [[x - 42, y - 46], [x + 42, y - 46], [x + 34, y + 44], [x - 34, y + 44]], STEEL, 6);
      line(ctx, r, [[x - 38, y - 26], [x + 38, y - 26]], 4, INK, 0.4); line(ctx, r, [[x - 24, y - 12], [x - 20, y + 30]], 5, CREAM, 0.4);
    });
  }

  // le couteau du Rat : (x, y) = le poing qui le tient, lame vers le haut quand ang = 0
  function ratKnife(ctx, r, x, y, ang) {
    grp(ctx, x, y, ang, 0, 0, 1, 1, () => {
      shape(ctx, r, [[x - 11, y - 20], [x - 11, y - 92], [x + 1, y - 128], [x + 12, y - 86], [x + 12, y - 20]], CREAM, 5);
      line(ctx, r, [[x, y - 34], [x, y - 88]], 2.4, INK, 0.3);
      shape(ctx, r, [[x - 7, y - 14], [x + 7, y - 14], [x + 7, y + 19], [x - 7, y + 19]], RED, 4.5);
      shape(ctx, r, [[x - 20, y - 24], [x + 20, y - 24], [x + 20, y - 14], [x - 20, y - 14]], YELLOW, 4.5);
      blob(ctx, r, x, y + 23, 7.5, 7.5, YELLOW, 4);
    });
  }
  function rat(ctx, P) {
    P = P || Z; const sd = 11 + 977 * (P.f % 3);
    const r = rnd(sd); frame(ctx, r, '0', 'LE RAT', '#f1e7cf'); heroGround(ctx, r, YELLOW);
    if (!PRISON) grp(ctx, 396, 168, P.act * P.t * 1.6, 0, 0, 1, 1, () => DEMON ? eclipse(ctx, r, 396, 168, 26 + 5 * P.act) : sun(ctx, r, 396, 168, 26 + 5 * P.act, YELLOW));
    grp(ctx, 250, 622, -0.07 * P.an + 0.10 * P.st, -12 * P.an + 16 * P.st, 0, 1, 1, () => {
      // queue qui fouette
      const tw = 30 * P.st - 12 * P.an;
      const tail = [[226, 520], [196, 552], [120, 590], [84 - tw, 540 - tw * 0.6], [106 - tw * 1.4, 486 + tw * 0.4], [146 - tw, 514 - tw * 0.3]];   // elle part de sous le manteau (Loïc : « la queue n'est pas collée »)
      if (DEMON) {
        // la queue de diable (demande de Loïc, 9 décembre : « pas mal si la queue du rat devient une queue de diable ») :
        // plus épaisse, elle se dresse et finit en pointe de flèche. Une seule queue : celle-ci remplace l'autre.
        const dt = [[226, 520], [196, 552], [124, 588], [80 - tw, 548 - tw * 0.6], [92 - tw * 1.3, 492 + tw * 0.4]];
        wobblyPath(ctx, dt, rnd(sd + 3), 3, false); ctx.lineWidth = 15; ctx.lineCap = 'round'; ctx.lineJoin = 'round'; ctx.strokeStyle = INK; ctx.stroke();
        wobblyPath(ctx, dt, rnd(sd + 3), 3, false); ctx.lineWidth = 8; ctx.strokeStyle = DEVIL_TAIL; ctx.stroke();
        const a = dt[3], b = dt[4], d = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, ux = (b[0] - a[0]) / d, uy = (b[1] - a[1]) / d;
        shape(ctx, rnd(sd + 5), [[b[0] + ux * 40, b[1] + uy * 40], [b[0] - uy * 22 - ux * 6, b[1] + ux * 22 - uy * 6], [b[0] + ux * 5, b[1] + uy * 5], [b[0] + uy * 22 - ux * 6, b[1] - ux * 22 - uy * 6]], DEVIL_TAIL, 4.5);
      } else {
      wobblyPath(ctx, tail, r, 3, false); ctx.lineWidth = 9; ctx.strokeStyle = INK; ctx.stroke();
      wobblyPath(ctx, tail, rnd(sd), 3, false); ctx.lineWidth = 4; ctx.strokeStyle = FLESH; ctx.stroke();
      }
      // jambes
      shape(ctx, r, [[214, 520], [204, 604], [176, 610], [176, 622], [236, 622], [246, 524]], LC(2, HB(RED)), 5);
      shape(ctx, r, [[268, 524], [276, 606], [252, 612], [252, 624], [312, 624], [304, 520]], LC(3, HB(BLUE)), 5);
      if (PRISON) { shackle(ctx, r, 291, 598, 22); boulet(ctx, r, 312, 602, 410, 626); }
      if (ROBOT === 2) { tinDeco(ctx, r, [228, 556], [216, 612], [229, 552]); tinBulb(ctx, r, 216, 552, -30, -8, P); }
      if (ROBOT === 3) { tinDeco(ctx, r, [288, 556], [290, 612], [287, 552]); tinBulb(ctx, r, 300, 552, 30, -8, P); }
      // corps
      shape(ctx, r, [[196, 330], [320, 330], [344, 440], [330, 540], [190, 540], [176, 440]], HB(BLUE), 6);
      if (PRISON) line(ctx, r, [[258, 334], [259, 538]], 4, INK, 0.6);
      else {
      shape(ctx, r, [[258, 330], [320, 330], [344, 440], [330, 540], [258, 540]], RED, 4);
      hatch(ctx, r, 200, 380, 200, 520, 12, 26, 0.15);
      }
      for (let i = 0; i < 4; i++) blob(ctx, r, 258, 362 + i * 46, 7, 7, PRISON ? STEEL : YELLOW, 3);
      // bras et baluchon : il l'abat comme une massue
      grp(ctx, 322, 356, -0.40 * P.an + (PRISON ? 0.22 : 0.5) * P.st + 0.05 * bored(P), 0, 0, 1, 1, () => {
        if (PRISON) {   // il tape contre les barreaux avec son gobelet
          shape(ctx, r, [[318, 350], [372, 352], [374, 380], [326, 392]], STRIPE, 5);
          tinCup(ctx, r, 392, 338, 0.06, 0.8); blob(ctx, r, 376, 364, 15, 14, FLESH, 4.5); return;
        }
        shape(ctx, r, [[322, 356], [398, 300], [410, 316], [336, 392]], LC(1, YELLOW), 5);
        if (ROBOT === 1) { tinDeco(ctx, r, [344, 356], [398, 314], [336, 366]); tinBulb(ctx, r, 344, 384, 36, 14, P); }
        wobblyPath(ctx, [[420, 330], [330, 150]], r, 2, false); ctx.lineWidth = 7; ctx.strokeStyle = INK; ctx.stroke();
        blob(ctx, r, 322, 150, 34, 30, FLESH, 5); hatch(ctx, r, 300, 140, 340, 140, 6, 22, 1.4);
      });
      grp(ctx, 196, 356, 0.35 * P.an - 0.55 * P.st, 0, 0, 1, 1, () => {
        // le couteau, lame dressée à l'écart du manteau (demande de Loïc) : dans la patte, ou serré par la pince en fer-blanc
        if (ROBOT === 0) { ratKnife(ctx, r, 117, 444, -0.15); tinClaw(ctx, r, 132, 430, 2.4); }   // plus droit : la pince le tient plus loin du corps, il toucherait le cadre pendant l'élan
        else if (PRISON) spoon(ctx, r, 131, 431, -0.42);
        else ratKnife(ctx, r, 131, 431, -0.47);
        shape(ctx, r, [[196, 356], [128, 420], [142, 436], [206, 392]], LC(0, HB(YELLOW)), 5);
        if (ROBOT === 0) { tinDeco(ctx, r, [186, 386], [140, 426], [194, 372]); tinBulb(ctx, r, 190, 356, -30, -30, P); }
        else { blob(ctx, r, 131, 431, 14, 13, FLESH, 4.5); line(ctx, r, [[123, 427], [137, 437]], 2.2, INK, 0.3); }
      });
      // tête
      grp(ctx, 258, 326, -0.10 * P.an + 0.12 * P.st, 0, 0, 1, 1, () => {
        shape(ctx, r, [[176, 250], [214, 206], [286, 204], [340, 244], [404, 284], [396, 300], [330, 318 + 10 * P.st], [230, 326], [184, 300]], FLESH, 6);
        blob(ctx, r, 206, 214, 34, 34, FLESH, 6); blob(ctx, r, 208, 216, 18, 18, RED, 3);
        eye(ctx, r, 300, 252, 17 + 5 * P.st, P.st > 0.5 ? RED : YELLOW, 0.3 - 0.12 * P.st);
        blob(ctx, r, 402, 290, 9, 9, INK, 0);
        ctx.lineWidth = 2; ctx.strokeStyle = INK;
        for (let i = -2; i <= 2; i++) { ctx.beginPath(); ctx.moveTo(376, 294); ctx.lineTo(430 + r() * 16, 290 + i * (13 + 6 * P.st)); ctx.stroke(); }
        wobblyPath(ctx, [[330, 308 + 8 * P.st], [362, 306], [384, 298]], r, 1.5, false); ctx.lineWidth = 3; ctx.stroke();
        shape(ctx, r, [[344, 306], [348, 322 + 8 * P.st], [356, 306]], CREAM, 2.5);
        // bonnet de fou : les pointes retombent avec un temps de retard
        if (DEMON) grp(ctx, 244, 212, -0.34 - 0.10 * P.st + 0.06 * P.an, 0, 0, 1, 1, () => horns(ctx, r, 246, 216, 92));
        else if (FEZ) grp(ctx, 244, 212, -0.34 - 0.10 * P.st + 0.06 * P.an, 0, 0, 1, 1, () => fez(ctx, r, 244, 212, 112, tass(P)));
        else {
        grp(ctx, 190, 226, -0.30 * P.st + 0.15 * P.an, 0, 0, 1, 1, () => { shape(ctx, r, [[190, 226], [150, 150], [112, 130], [176, 132], [236, 196]], RED, 6); blob(ctx, r, 108, 128, 11, 11, YELLOW, 4); });
        grp(ctx, 262, 200, -0.35 * P.st + 0.18 * P.an, 0, 0, 1, 1, () => { shape(ctx, r, [[236, 196], [262, 118], [306, 96], [296, 150], [300, 206]], BLUE, 6); blob(ctx, r, 310, 92, 11, 11, YELLOW, 4); });
        }
      });
    });
    if (ROBOT === 0 || ROBOT === 1) torn(ctx, r, 340, 657, YELLOW, FLESH, false, P);
    if (ROBOT === 2) torn(ctx, r, 340, 657, RED, RED, false, P);
    if (ROBOT === 3) torn(ctx, r, 340, 657, BLUE, BLUE, false, P);
  }

  function toad(ctx, P) {
    P = P || Z; const r = rnd(23 + 977 * (P.f % 3)); frame(ctx, r, 'VII', 'LE CRAPAUD', '#f1e7cf'); heroGround(ctx, r, YELLOW);
    // pattes arrière
    blob(ctx, r, 140, 560, 78, 52, LC(2, GREEN), 6); blob(ctx, r, 372, 560, 78, 52, LC(3, GREEN), 6);
    shape(ctx, r, [[70, 596], [44, 622], [84, 614], [100, 628], [124, 612], [160, 624], [170, 600]], LC(2, GREEN), 5);
    shape(ctx, r, [[342, 600], [352, 624], [388, 612], [412, 628], [428, 614], [468, 622], [442, 596]], LC(3, GREEN), 5);
    if (ROBOT === 2) { tinDeco(ctx, r, [74, 566], [128, 600], [82, 548]); tinBulb(ctx, r, 70, 540, -18, -34, P); }
    if (ROBOT === 3) { tinDeco(ctx, r, [438, 566], [384, 600], [430, 548]); tinBulb(ctx, r, 442, 540, 16, -34, P); }
    const puff = 0.24 * P.act * (1 + 0.10 * Math.sin(P.t * 9));
    grp(ctx, 256, 604, 0, 0, 0, 1 + 0.05 * P.an - 0.015 * P.act, 1 - 0.07 * P.an + 0.035 * P.act, () => {
      // corps, et la gorge qui se gonfle
      blob(ctx, r, 256, 470, 150, 130, GREEN, 7);
      if (PRISON) {   // le maillot rayé, tendu sur son ventre
        const pj = 1 + puff * 0.35;
        shape(ctx, r, [[136, 408], [376, 408], [398, 462], [394, 520], [360, 572], [256, 594], [152, 572], [118, 520], [114, 462]].map(q => [256 + (q[0] - 256) * pj, 500 + (q[1] - 500) * pj]), STRIPE, 6);
      } else {
      blob(ctx, r, 256, 510 - 8 * P.act, 96 * (1 + puff), 84 * (1 + puff), FLESH, 4);
      hatch(ctx, r, 180, 500, 330, 500, 16, 30, 1.7);
      // armure
      shape(ctx, r, [[150, 420], [362, 420], [344, 470], [168, 470]], RED, 5);
      for (let i = 0; i < 6; i++) blob(ctx, r, 178 + i * 31, 444, 7, 7, YELLOW, 3);
      }
      // pattes avant
      shape(ctx, r, [[150, 470], [116, 560], [96, 590], [130, 584], [146, 598], [166, 582], [188, 590], [180, 500]], LC(0, GREEN), 6);
      if (ROBOT === 0) { tinDeco(ctx, r, [160, 500], [142, 574], [162, 486]); tinBulb(ctx, r, 150, 476, -30, -22, P); }
      // À Forge 20 (demande de Loïc, 9 décembre : « le crapaud reçoit une armure en plus de sa grosse épée ») : une cuirasse bleue à liseré
      // doré par-dessus le ventre, sous sa bande rouge qui devient le col. Une seule idée lisible : le Crapaud est en armure. Les yeux ne bougent pas.
      if (FORGE >= 4) {
        const pf = 1 + puff * 0.95, pg = q => [256 + (q[0] - 256) * pf, 462 + (q[1] - 462) * (1 + puff * 0.3) - (q[1] > 500 ? 6 * P.act : 0)];   // la cuirasse suit la gorge qui se gonfle
        shape(ctx, r, [[160, 462], [352, 462], [356, 520], [330, 576], [256, 600], [182, 576], [156, 520]].map(pg), BLUE, 6);
        line(ctx, r, [[256, 470], [256, 592]].map(pg), 3, INK, 0.4);
        line(ctx, r, [[176, 536], [214, 560], [256, 568], [298, 560], [336, 536]].map(pg), 5, YELLOW, 0.5);
        [[196, 500], [316, 500]].forEach(q => { const c = pg(q); blob(ctx, r, c[0], c[1], 6, 6, YELLOW, 3); });
      }
      { const fx = [0, 4, 8, 12, 18][FORGE]; shape(ctx, r, [[344, 462], [398 + fx, 478], [404 + fx, 510 - (30 - 6 * FORGE) * P.act], [352 + fx * 0.6, 520], [330, 496]], LC(1, GREEN), 6); }   // le bras suit l'épée quand la Forge la décale
      if (ROBOT === 1) tinDeco(ctx, r, [350, 480], [392, 498], null);
      // épaulières de l'armure (Forge 20), posées sur le haut des pattes avant
      if (FORGE >= 4) [[146, 452, -1], [366, 452, 1]].forEach(q => { shape(ctx, r, [[q[0] - 44, q[1] + 30], [q[0] - 40, q[1] - 6], [q[0] - 14, q[1] - 30], [q[0] + 18, q[1] - 30], [q[0] + 42, q[1] - 4], [q[0] + 44, q[1] + 30]], BLUE, 6); line(ctx, r, [[q[0] - 40, q[1] + 22], [q[0] + 40, q[1] + 22]], 5, YELLOW, 0.5); blob(ctx, r, q[0], q[1] - 6, 6, 6, YELLOW, 3); });
      // tête
      blob(ctx, r, 256, 330, 156, 96, GREEN, 7);
      wobblyPath(ctx, [[120, 350], [190, 384 + 10 * P.act], [256, 390 + 14 * P.act], [322, 384 + 10 * P.act], [392, 350]], r, 2, false); ctx.lineWidth = 6; ctx.strokeStyle = INK; ctx.stroke();
      blob(ctx, r, 226, 316, 5, 4, INK, 0); blob(ctx, r, 286, 316, 5, 4, INK, 0);
      const er = 40 - 5 * P.an + 6 * P.act;
      eye(ctx, r, 170, 262, er, YELLOW, 0.3 - 0.1 * P.act); eye(ctx, r, 342, 262, er, YELLOW, 0.3 - 0.1 * P.act);
      const rw = rnd(5);
      for (let i = 0; i < 14; i++) blob(ctx, r, 130 + rw() * 250, 300 + rw() * 60, 5 + rw() * 5, 5 + rw() * 4, null, 2.5);
      // couronne qui saute
      grp(ctx, 256, 232, -0.12 * P.hop * P.st, 0, 10 * P.an - 26 * P.hop * (P.st > 0 ? 1 : 0), 1, 1, () => {
        if (DEMON) { horns(ctx, r, 256, 238, 150); return; }
        if (FEZ) { fez(ctx, r, 256, 234, 124, tass(P)); return; }
        shape(ctx, r, [[196, 232], [186, 160], [222, 196], [256, 140], [290, 196], [326, 160], [316, 232]], YELLOW, 6);
        blob(ctx, r, 256, 208, 9, 9, RED, 3); blob(ctx, r, 214, 214, 6, 6, BLUE, 3); blob(ctx, r, 298, 214, 6, 6, BLUE, 3);
      });
      // épée, devant le crapaud : il prend son élan puis la dresse.
      // La Forge (demande de Loïc, 8 décembre : « l'épée pourrait être de plus en plus grande ou épaisse ») : cinq tailles, FORGE 0 à 4.
      // Plus elle est lourde, moins il prend d'élan et moins il la soulève ; elle glisse vers la droite pour ne pas cacher son œil.
      if (PRISON) {   // plus d'épée : un gobelet de fer-blanc, qu'il cogne contre les barreaux
        grp(ctx, 376, 506, 0.10 * P.an - 0.12 * P.act + 0.05 * bored(P), -4, 12 * P.an - 18 * P.act, 1, 1, () => {
          tinCup(ctx, r, 392, 440, 0.10, 1.05);
          shape(ctx, r, [[354, 478], [370, 466], [408, 466], [424, 480], [420, 506], [402, 516], [366, 516], [352, 502]], GREEN, 6);
          ctx.lineWidth = 3; ctx.strokeStyle = INK; for (let i = 0; i < 3; i++) { ctx.beginPath(); ctx.moveTo(372 + i * 15, 470); ctx.lineTo(370 + i * 15, 492); ctx.stroke(); }
        });
        return;
      }
      const F = FORGE, hwB = [16, 22, 29, 35, 42][F], hwT = [10, 14, 19, 24, 29][F], tipY = [150, 142, 132, 122, 112][F], shY = tipY + 46 + 4 * F;
      const gw = [54, 57, 57, 54, 50][F], gTop = 452 - 3 * F, SDX = [0, 4, 8, 12, 18][F];   // garde et décalage réglés pour que rien ne touche le cadre pendant l'élan
      grp(ctx, 376, 506, 0.22 * P.an * (1 - 0.19 * F) - 0.07 * P.act, SDX, 16 * P.an * (1 - 0.15 * F) - (30 - 6 * F) * P.act, 1, 1, () => {
        shape(ctx, r, [[376 - hwT, shY], [376 + hwT, shY], [376 + hwB, gTop], [376 - hwB, gTop]], CREAM, 6);
        if (F < 2) { wobblyPath(ctx, [[376, shY + 18], [376, gTop - 10]], r, 1.5, false); ctx.lineWidth = 2.5; ctx.strokeStyle = INK; ctx.stroke(); }
        else [-1, 1].forEach(m => { wobblyPath(ctx, [[376 + m * hwT * 0.36, shY + 18], [376 + m * hwB * 0.36, gTop - 12]], r, 1.5, false); ctx.lineWidth = 2.5; ctx.strokeStyle = INK; ctx.stroke(); });
        shape(ctx, r, [[376 - hwT, shY], [376, tipY], [376 + hwT, shY]], CREAM, 6);
        hatch(ctx, r, 376 + hwT * 0.55, shY + 34, 376 + hwB * 0.6, gTop - 22, 14, 7 + 2 * F, 0.2);
        // à partir de la troisième taille, le fil de la lame rougeoie ; à la dernière, les deux fils, et le cœur de la lame est doré
        if (F >= 4) shape(ctx, r, [[376 - hwT * 0.3, shY + 12], [376 + hwT * 0.3, shY + 12], [376 + hwB * 0.3, gTop - 8], [376 - hwB * 0.3, gTop - 8]], YELLOW, 2.5);
        if (F >= 3) line(ctx, r, [[376 + hwT - 7, shY + 6], [376 + hwB - 8, gTop - 8]], 4, RED, 0.6);
        if (F >= 4) line(ctx, r, [[376 - hwT + 7, shY + 6], [376 - hwB + 8, gTop - 8]], 4, RED, 0.6);
        shape(ctx, r, [[376 - gw, gTop], [376 + gw, gTop], [376 + gw, 474], [376 - gw, 474]], YELLOW, 6);
        if (F >= 2) { blob(ctx, r, 376, (gTop + 474) / 2, 6 + F, 6 + F, RED, 3); }
        if (F >= 3) [-1, 1].forEach(m => blob(ctx, r, 376 + m * (gw - 16), (gTop + 474) / 2, 6, 6, BLUE, 3));
        shape(ctx, r, [[365, 474], [387, 474], [387, 548], [365, 548]], RED, 5);
        blob(ctx, r, 376, 560, 13 + F, 13 + F, YELLOW, 5);
        // patte qui serre la poignée
        shape(ctx, r, [[346, 486], [360, 480], [394, 482], [408, 492], [408, 520], [394, 532], [358, 532], [344, 520]], LC(1, GREEN), 6);
        if (ROBOT === 1) tinBulb(ctx, r, 406, 506, 30, -10, P);
        ctx.lineWidth = 3; ctx.strokeStyle = INK;
        for (let i = 0; i < 3; i++) { ctx.beginPath(); ctx.moveTo(350, 496 + i * 11); ctx.lineTo(402, 494 + i * 11); ctx.stroke(); }
      });
    });
    if (ROBOT >= 0) torn(ctx, r, 300, 657, GREEN, GREEN, true, P);
    if (PRISON) { shackle(ctx, r, 384, 598, 30); boulet(ctx, r, 372, 612, 328, 640, 0.9); }
  }

  function owl(ctx, P) {
    P = P || Z; const sd = 37 + 977 * (P.f % 3);
    const r = rnd(sd); frame(ctx, r, 'V', 'LE HIBOU', OMBRE ? OMB.sky : '#f1e7cf'); heroGround(ctx, r, OMBRE ? OMB.ground : YELLOW);
    // colonnes
    if (!PRISON) {
    shape(ctx, r, [[62, 140], [108, 140], [108, 600], [62, 600]], BLUE, 5); shape(ctx, r, [[404, 140], [450, 140], [450, 600], [404, 600]], BLUE, 5);
    hatch(ctx, r, 70, 160, 70, 590, 30, 30, 0); hatch(ctx, r, 412, 160, 412, 590, 30, 30, 0);
    const cap = OMBRE ? OMB.cap : YELLOW;
    shape(ctx, r, [[52, 118], [118, 118], [118, 142], [52, 142]], cap, 5); shape(ctx, r, [[394, 118], [460, 118], [460, 142], [394, 142]], cap, 5);
    }
    // auréole qui jaillit derrière lui
    if (P.act > 0.03) { const R = 150 * P.act; for (let i = 0; i < 18; i++) { const a = i / 18 * Math.PI * 2 + P.t * 0.5, l = (i % 2 ? 1.0 : 0.78) * R; shape(ctx, r, [[256 + Math.cos(a - 0.17) * 60, 262 + Math.sin(a - 0.17) * 60], [256 + Math.cos(a) * (60 + l), 262 + Math.sin(a) * (60 + l)], [256 + Math.cos(a + 0.17) * 60, 262 + Math.sin(a + 0.17) * 60]], i % 2 ? RED : YELLOW, 2.5); } }
    // manteau qui s'ouvre
    const w = 22 * P.act - 10 * P.an;
    shape(ctx, r, [[176, 330], [336, 330], [398 + w, 520], [380 + w, 604], [132 - w, 604], [114 - w, 520]], HB(RED), 7);
    shape(ctx, r, [[222, 340], [290, 340], [316, 604], [196, 604]], OMBRE ? OMB.belly : CREAM, 5);
    for (let row = 0; row < 6; row++) for (let i = 0; i < 3; i++) {
      const x = 226 + i * 30 + (row % 2) * 8, y = 372 + row * 38 + 5 * P.act * Math.sin(P.t * 10 + row * 1.3);
      wobblyPath(ctx, [[x - 12, y], [x, y + 14], [x + 12, y]], r, 1.5, false); ctx.lineWidth = 3; ctx.strokeStyle = OMBRE ? CREAM : INK; ctx.stroke();
    }
    if (!PRISON) { hatch(ctx, r, 130, 520, 190, 590, 10, 30, 1.2); hatch(ctx, r, 330, 590, 384, 520, 10, 30, 1.9); }
    else boulet(ctx, r, 330, 612, 424, 636);
    // crosse levée
    grp(ctx, 152, 610, 0.05 * P.an - 0.06 * P.act + 0.03 * bored(P), 0, 10 * P.an - 30 * P.act, 1, 1, () => {
      if (PRISON) {   // un balai : c'est lui de corvée
        line(ctx, r, [[152, 612], [150, 236]], 17, INK, 0.8); line(ctx, r, [[152, 610], [150, 238]], 8, '#c99a5b', 0.8);
        shape(ctx, r, [[128, 236], [172, 236], [188, 150], [172, 156], [160, 142], [148, 156], [134, 142], [126, 156], [110, 148]], YELLOW, 5.5);
        [[138, 226, 126, 170], [150, 226, 148, 168], [162, 226, 172, 170]].forEach(a => line(ctx, r, [[a[0], a[1]], [a[2], a[3]]], 3, INK, 0.5));
        shape(ctx, r, [[124, 232], [176, 232], [178, 250], [122, 250]], RED, 5);
        shape(ctx, r, [[118, 436], [180, 420], [190, 456], [128, 474]], STRIPE, 5); blob(ctx, r, 151, 446, 19, 17, FLESH, 5);
        return;
      }
      const cr = [[152, 610], [152, 250], [150, 214], [176, 196], [198, 216], [186, 240], [170, 232]];
      wobblyPath(ctx, cr, r, 2, false); ctx.lineWidth = 9; ctx.strokeStyle = INK; ctx.stroke();
      wobblyPath(ctx, cr, rnd(sd), 2, false); ctx.lineWidth = 4; ctx.strokeStyle = YELLOW; ctx.stroke();
      if (ROBOT === 0 || ROBOT === 1) {
        // la main qui tient la crosse : une pince de fer-blanc sortie de la manche
        shape(ctx, r, [[176, 420], [214, 410], [222, 444], [184, 456]], TIN, 5); tinDeco(ctx, r, [186, 436], [216, 428], null);
        shape(ctx, r, [[120, 436], [178, 420], [188, 456], [128, 474]], TIN, 5);
        blob(ctx, r, 152, 448, 12, 12, TIN2, 4.5); blob(ctx, r, 152, 448, 4, 4, INK, 0);
        tinBulb(ctx, r, 206, 414, 14, -34, P);
      } else shape(ctx, r, [[124, 440], [176, 424], [184, 452], [132, 470]], FLESH, 5);
    });
    if (ROBOT === 2 || ROBOT === 3) {
      // une patte de fer-blanc dépasse sous le manteau
      const fx = ROBOT === 2 ? 206 : 306;
      shape(ctx, r, [[fx - 12, 574], [fx + 12, 574], [fx + 12, 606], [fx - 12, 606]], TIN, 5); blob(ctx, r, fx, 588, 4, 4, INK, 0);
      for (let i = -1; i <= 1; i++) shape(ctx, r, [[fx + i * 14 - 6, 604], [fx + i * 22 - 7, 626], [fx + i * 22 + 7, 626], [fx + i * 14 + 6, 604]], TIN, 4.5);
      blob(ctx, r, fx, 604, 13, 10, TIN2, 4.5);
      tinBulb(ctx, r, fx + (ROBOT === 2 ? -14 : 14), 580, ROBOT === 2 ? -26 : 26, -14, P);
    }
    // tête : elle penche pendant l'élan, puis se redresse d'un coup, les yeux grands ouverts
    grp(ctx, 256, 330, 0.30 * P.an, 0, -8 * P.act, 1, 1, () => {
      shape(ctx, r, [[160, 250], [146, 150], [204, 196], [256, 186], [308, 196], [366, 150], [352, 250], [340, 320], [256, 350], [172, 320]], FLESH, 7);
      if (P.an > 0.55) {
        blob(ctx, r, 210, 256, 44, 44, FLESH, 5); blob(ctx, r, 302, 256, 44, 44, FLESH, 5);
        line(ctx, r, [[176, 258], [210, 272], [244, 258]], 5, INK, 1.5); line(ctx, r, [[268, 258], [302, 272], [336, 258]], 5, INK, 1.5);
      } else {
        const iris = OMBRE ? HOT : P.act > 0.4 ? RED : YELLOW;
        eye(ctx, r, 210, 256, 44 + 5 * P.act, iris, 0.3 - 0.14 * P.act); eye(ctx, r, 302, 256, 44 + 5 * P.act, iris, 0.3 - 0.14 * P.act);
      }
      blob(ctx, r, 210, 256, 54 + 5 * P.act, 54 + 5 * P.act, null, 2.5); blob(ctx, r, 302, 256, 54 + 5 * P.act, 54 + 5 * P.act, null, 2.5);
      shape(ctx, r, [[240, 288], [256, 330 + 6 * P.act], [272, 288]], YELLOW, 5);
      // tiare
      grp(ctx, 256, 192, 0, 0, -20 * P.hop * (P.act > 0 ? 1 : 0), 1, 1, () => {
        if (DEMON) { horns(ctx, r, 256, 200, 120); return; }
        if (FEZ) { fez(ctx, r, 256, 194, 104, tass(P), OMBRE && !BICORNE ? HOT : undefined); return; }   // le Fez reste rouge : on doit le reconnaître
        const band = OMBRE ? HOT : YELLOW;   // en Ombre : la tiare noire à bandeau et pointe rouges, celle de ses cartes
        shape(ctx, r, [[206, 192], [216, 150], [296, 150], [306, 192]], RED, 6);
        shape(ctx, r, [[220, 150], [228, 116], [284, 116], [292, 150]], band, 6);
        shape(ctx, r, [[234, 116], [256, 84], [278, 116]], RED, 6);
        blob(ctx, r, 256, 76, 8 + 5 * P.act, 8 + 5 * P.act, band, 3);
      });
    });
    if (ROBOT === 0 || ROBOT === 1) torn(ctx, r, 300, 657, RED, FLESH, false, P);
    if (ROBOT === 2 || ROBOT === 3) torn(ctx, r, 300, 657, CREAM, YELLOW, true, P);
  }

  function snake(ctx, P) {
    P = P || Z; const sd = 53 + 977 * (P.f % 3);
    const r = rnd(sd); frame(ctx, r, 'I', 'LE SERPENT', '#f1e7cf'); heroGround(ctx, r, YELLOW);
    const hop = P.hop * (P.act > 0 ? 1 : 0);
    // table
    shape(ctx, r, [[70, 470], [442, 470], [442, 500], [70, 500]], FLESH, 6);
    shape(ctx, r, [[96, 500], [118, 500], [112, 604], [100, 604]], FLESH, 5); shape(ctx, r, [[394, 500], [416, 500], [412, 604], [400, 604]], FLESH, 5);
    hatch(ctx, r, 84, 478, 430, 478, 30, 16, 1.2);
    // objets qui sautent sur la table
    if (PRISON) {   // la gamelle, le quignon et le gobelet
      grp(ctx, 122, 448, -0.2 * hop, 0, -22 * hop, 1, 1, () => tinCup(ctx, r, 118, 443, 0, 0.56));
      grp(ctx, 200, 460, 0, 0, -26 * hop, 1, 1, () => { shape(ctx, r, [[176, 466], [180, 444], [206, 436], [228, 446], [230, 466]], '#d9a866', 5); line(ctx, r, [[192, 450], [198, 460]], 3, INK, 0.3); line(ctx, r, [[208, 446], [214, 458]], 3, INK, 0.3); });
      grp(ctx, 392, 466, 0.15 * hop, 0, -14 * hop, 1, 1, () => { shape(ctx, r, [[352, 452], [434, 452], [420, 470], [366, 470]], STEEL, 5); });
    } else {
    grp(ctx, 119, 470, -0.2 * hop, 0, -22 * hop, 1, 1, () => shape(ctx, r, [[104, 470], [98, 430], [140, 430], [134, 470]], YELLOW, 5));
    blob(ctx, r, 180, 456 - 30 * hop, 14, 14, RED, 4); blob(ctx, r, 216, 460 - 18 * hop, 10, 10, BLUE, 4);
    grp(ctx, 384, 470, 0.15 * hop, 0, -14 * hop, 1, 1, () => shape(ctx, r, [[360, 470], [372, 420], [396, 420], [408, 470]], BLUE, 5));
    }
    // corps enroulé : la tête recule, puis frappe
    const hx = -20 * P.an + 26 * P.st, hy = 8 * P.an - 4 * P.st;
    const body = [[256, 470], [330, 452], [356, 400], [318, 356], [236, 352], [176, 316], [178, 250], [236 + hx * 0.4, 214 + hy * 0.4], [300 + hx, 222 + hy], [330 + hx, 260 + hy]];
    wobblyPath(ctx, body, r, 2, false); ctx.lineWidth = 62; ctx.strokeStyle = INK; ctx.lineCap = 'round'; ctx.lineJoin = 'round'; ctx.stroke();
    wobblyPath(ctx, body, rnd(sd), 2, false); ctx.lineWidth = 48; ctx.strokeStyle = PRISON ? CREAM : BLUE; ctx.stroke();
    // les écailles coulent le long du corps
    if (PRISON) { ctx.lineCap = 'butt'; ctx.setLineDash([20, 21]); ctx.lineDashOffset = -10; wobblyPath(ctx, body, rnd(sd), 2, false); ctx.lineWidth = 48; ctx.strokeStyle = INK; ctx.stroke(); ctx.setLineDash([]); ctx.lineDashOffset = 0; ctx.lineCap = 'round'; }
    else {
    ctx.setLineDash([10, 22]); ctx.lineDashOffset = -P.act * P.t * 46; wobblyPath(ctx, body, rnd(sd), 2, false); ctx.lineWidth = 20; ctx.strokeStyle = YELLOW; ctx.stroke(); ctx.setLineDash([]); ctx.lineDashOffset = 0;
    hatch(ctx, r, 300, 372, 348, 440, 8, 18, 0.3); hatch(ctx, r, 186, 262, 190, 310, 6, 18, 0.2);
    }
    if (PRISON) { shape(ctx, r, [[282, 432], [300, 426], [306, 494], [288, 496]], STEEL, 5); boulet(ctx, r, 298, 496, 366, 636); }
    if (ROBOT >= 0) {
      // le Serpent n'a ni bras ni jambes : c'est le bout de sa queue qui est en fer-blanc
      const tail = [[250, 470], [326, 454], [352, 416]];
      wobblyPath(ctx, tail, rnd(sd + 3), 2, false); ctx.lineWidth = 62; ctx.strokeStyle = INK; ctx.lineCap = 'round'; ctx.lineJoin = 'round'; ctx.stroke();
      wobblyPath(ctx, tail, rnd(sd + 3), 2, false); ctx.lineWidth = 48; ctx.strokeStyle = TIN; ctx.stroke();
      tinDeco(ctx, r, [262, 468], [330, 452], null);
      line(ctx, r, [[330, 398], [374, 420]], 9, INK, 1); line(ctx, r, [[330, 398], [374, 420]], 4, TIN2, 1);
      tinBulb(ctx, r, 240, 452, -30, -30, P);
    }
    // tête
    grp(ctx, 330, 250, 0.10 * P.st - 0.08 * P.an, hx, hy, 1, 1, () => {
      if (P.st > 0.3) shape(ctx, r, [[336, 288], [392, 284], [414, 262], [404, 300 + 14 * P.st], [344, 306 + 10 * P.st]], RED, 5);
      shape(ctx, r, [[296, 232], [340, 214], [396, 226], [420, 256], [392, 286], [336, 292], [300, 276]], BLUE, 7);
      if (P.st > 0.3) { shape(ctx, r, [[384, 284], [390, 304], [398, 282]], CREAM, 2.5); shape(ctx, r, [[362, 288], [367, 304], [374, 287]], CREAM, 2.5); }
      eye(ctx, r, 356, 246, 17 + 4 * P.act, P.act > 0.4 ? RED : YELLOW, 0.3 - 0.1 * P.act);
      blob(ctx, r, 404, 250, 3.5, 3.5, INK, 0);
      const tl = 1 + 0.9 * P.st;
      wobblyPath(ctx, [[418, 262], [418 + 34 * tl, 268], [418 + 52 * tl, 252]], r, 1.5, false); ctx.lineWidth = 4; ctx.strokeStyle = RED; ctx.stroke();
      wobblyPath(ctx, [[418 + 34 * tl, 268], [418 + 50 * tl, 284]], r, 1.5, false); ctx.stroke();
      // chapeau du bateleur, en retard sur la tête
      grp(ctx, 330, 190, -0.16 * hop, -10 * P.st * hop, -20 * hop, 1, 1, () => {
        if (DEMON) { ctx.save(); ctx.translate(384, 226); ctx.rotate(0.1); horns(ctx, r, 0, 0, 96); ctx.restore(); return; }
        if (FEZ) { ctx.save(); ctx.translate(390, 220); ctx.rotate(0.1); fez(ctx, r, 0, 0, 100, tass(P)); ctx.restore(); return; }
        shape(ctx, r, [[262, 208], [222, 176], [262, 150], [330, 150], [392, 164], [440, 196], [398, 216], [330, 210]], YELLOW, 6);
        shape(ctx, r, [[300, 156], [310, 118], [362, 122], [372, 162]], RED, 6);
      });
    });
    // baguette : l'étincelle grossit et tourne
    grp(ctx, 150, 250, -0.20 * P.an + 0.30 * P.st, 0, 0, 1, 1, () => {
      if (PRISON) {   // une lime, cachée dans le pain
        grp(ctx, 118, 300, -0.42, 2 * bored(P, 2), -5 * bored(P, 2), 1, 1, () => {
          shape(ctx, r, [[108, 296], [108, 226], [118, 206], [128, 226], [128, 296]], STEEL, 5); for (let i = 0; i < 6; i++) line(ctx, r, [[111, 286 - i * 11], [125, 280 - i * 11]], 2.4, INK, 0.2);
          shape(ctx, r, [[107, 296], [129, 296], [131, 344], [105, 344]], RED, 5);
        });
        return;
      }
      wobblyPath(ctx, [[150, 250], [96, 160]], r, 2, false); ctx.lineWidth = 8; ctx.strokeStyle = INK; ctx.stroke();
      const sr = 10 + 8 * P.act, n = 6 + (P.act > 0.5 ? 6 : 0);
      for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2 + P.act * P.t * 3, l0 = sr + 8, l1 = sr + 20 + 22 * P.act * (i % 2 ? 1 : 0.5); ctx.beginPath(); ctx.moveTo(92 + Math.cos(a) * l0, 152 + Math.sin(a) * l0); ctx.lineTo(92 + Math.cos(a) * l1, 152 + Math.sin(a) * l1); ctx.lineWidth = 2.5 + P.act; ctx.strokeStyle = INK; ctx.stroke(); }
      blob(ctx, r, 92, 152, sr, sr, P.act > 0.4 ? RED : YELLOW, 4);
    });
    if (ROBOT >= 0) torn(ctx, r, 300, 657, BLUE, BLUE, false, P, true);
  }

  // ---------- Bestiaire du Paradis, le possédé et Melchisédech (même trait, mêmes aplats) ----------
  function line(ctx, r, pts, lw, color, amp) {
    wobblyPath(ctx, pts, r, amp === undefined ? 2 : amp, false);
    ctx.lineWidth = lw; ctx.strokeStyle = color || INK; ctx.lineCap = 'round'; ctx.lineJoin = 'round'; ctx.stroke();
  }
  function limb(ctx, r, pts, lw, color) { line(ctx, r, pts, lw + 5, INK, 0); line(ctx, r, pts, lw, color, 0); }

  // Un œil fermé (clignement) use autant de hasard que l'œil ouvert : le trait tremblé du reste de la carte ne bouge pas à cette image.
  // openDraw(rr) dessine la version ouverte, closedDraw(rr) la version fermée ; rr est le hasard à utiliser.
  function closedLike(ctx, r, openDraw, closedDraw) {
    if (!STEADY) { closedDraw(r); return; }
    let n = 0; ctx.save(); ctx.globalAlpha = 0; openDraw(() => (n++, 0.5)); ctx.restore();
    let m = 0; closedDraw(() => (m++, r()));
    for (; m < n; m++) r();
  }
  // Œil en amande qui fixe le joueur.
  function almondOpen(ctx, r, w, h, iris, slit, k) {
    shape(ctx, r, [[-w, 0], [-w * 0.55, -h * 0.8 * k], [0, -h * k], [w * 0.55, -h * 0.8 * k], [w, 0], [w * 0.55, h * 0.8 * k], [0, h * k], [-w * 0.55, h * 0.8 * k]], CREAM, Math.max(2.5, w * 0.13));
    blob(ctx, r, 0, 0, h * 0.8, h * 0.8 * Math.min(1, k), iris, Math.max(1.5, w * 0.07));
    if (slit) blob(ctx, r, 0, 0, h * 0.17, h * 0.62 * Math.min(1, k), INK, 0); else blob(ctx, r, 0, 0, h * 0.36, h * 0.36 * Math.min(1, k), INK, 0);
  }
  function almond(ctx, r, cx, cy, w, h, iris, rot, slit, open) {
    ctx.save(); ctx.translate(cx, cy); ctx.rotate(rot || 0);
    const old = AMP; AMP = Math.min(2.2, w * 0.06);
    if (open !== undefined && open < 0.25) {
      closedLike(ctx, r, rr => almondOpen(ctx, rr, w, h, iris, slit, 1), rr => line(ctx, rr, [[-w, 0], [-w * 0.5, h * 0.35], [w * 0.5, h * 0.35], [w, 0]], Math.max(2.5, w * 0.13), INK, AMP));
      AMP = old; ctx.restore(); return;
    }
    almondOpen(ctx, r, w, h, iris, slit, open === undefined ? 1 : Math.min(1.25, open));
    AMP = old; ctx.restore();
  }
  // Clignement : chaque œil a son heure ; pendant l'action, tous restent grands ouverts.
  // Une fois par boucle de repos (trois fois sur une carte d'événement), toujours à la même image : la boucle se referme sans saut.
  function blink(P, i) {
    if (!P.t && !P.f) return 1;
    const ph = (P.t / LOOP * (LOOP > 2 ? 3 : 1) + (i * 0.618) % 1) % 1;
    return ph > 0.9 ? 0 : 1 + 0.2 * P.act;
  }
  // Un œil posé sur une roue qui tourne : il se ferme en passant devant le repère a0 (demi-largeur w, en radians).
  // Un clignement lié à son rang ne se refermerait pas : au bout de la boucle la roue a tourné d'un cran, chaque œil a pris la place de son voisin.
  function ringBlink(P, a, a0, w) {
    if (!P.t && !P.f) return 1;
    const d = ((a - a0) % TAU1 + TAU1) % TAU1;
    return Math.min(d, TAU1 - d) < w ? 0 : 1 + 0.2 * P.act;
  }

  function feather(ctx, r, x, y, ang, len, wid, fill, lw, iris) {
    const dx = Math.cos(ang), dy = Math.sin(ang), px = -dy, py = dx;
    const P = (t, s) => [x + dx * len * t + px * wid * s, y + dy * len * t + py * wid * s];
    shape(ctx, r, [P(0, 0.35), P(0.35, 1), P(0.8, 0.85), P(1, 0), P(0.8, -0.85), P(0.35, -1), P(0, -0.35)], fill, lw || 5);
    if (iris) { const c = P(0.66, 0); almond(ctx, r, c[0], c[1], wid * 0.66, wid * 0.42, iris, ang + Math.PI / 2, 0, blink(CUR, Math.round(ang * 7 + len))); }
    else line(ctx, r, [P(0.2, 0), P(0.86, 0)], 2, INK, 1);
  }
  let CUR = Z;
  let FEZ = 0;   // 1 : le héros dessiné porte le Fez à la place de son chapeau
  let BICORNE = 0;   // 1 (avec FEZ) : c'est le bicorne de Napoléon qu'il porte, pas le fez (le Chef à vie)
  const BLUE_COCARDE = '#3f6fb0', RED_COCARDE = '#c8452f';
  const DEVIL_TAIL = '#6f6878';   // la queue de diable du Rat révélé : le gris de son corps (un rouge se perdait dans le ciel rouge)
  let DEMON = 0;   // 1 : le héros est dessiné sous sa forme démoniaque (la Révélation du possédé) : ciel rouge, corps sombre, cornes, yeux fendus
  let OMBRE = 0;   // 1 : le Hibou en Ombre, aux couleurs de ses cartes <id>_ombre (cardart.js) : ciel violet, plumage noir, yeux rouges (planches flip_hibou*_ombre)
  let FORGE = 0;   // 0 à 4 : la taille de l'épée du Crapaud (planches flip_crapaud_forge1 à 4)
  const tass = (P, k) => (k || 1) * (7 * Math.sin(loopT(P) * Math.PI * 2) + 16 * P.st - 10 * P.an);
  function fan(ctx, r, x, y, a0, a1, n, len0, len1, wid, fills, lw, iris) {
    for (let i = 0; i < n; i++) {
      const t = n > 1 ? i / (n - 1) : 0;
      feather(ctx, r, x, y, (a0 + (a1 - a0) * t) * Math.PI / 180, len0 + (len1 - len0) * t, wid, fills[i % fills.length], lw, iris);
    }
  }
  function rays(ctx, r, cx, cy, r0, r1, r2, n, c1, c2, lw) {
    const half = Math.PI / n * 0.62;
    for (let i = 0; i < n; i++) {
      const a = i / n * Math.PI * 2, l = i % 2 ? r2 : r1;
      shape(ctx, r, [[cx + Math.cos(a - half) * r0, cy + Math.sin(a - half) * r0], [cx + Math.cos(a) * l, cy + Math.sin(a) * l], [cx + Math.cos(a + half) * r0, cy + Math.sin(a + half) * r0]], i % 2 ? c2 : c1, lw || 2.5);
    }
  }
  function ring(ctx, r, cx, cy, rxo, ryo, rxi, ryi, fill, lw) {
    wobblyPath(ctx, ellipsePts(cx, cy, rxo, ryo, 40), r, 2.2, true);
    wobblyPath(ctx, ellipsePts(cx, cy, rxi, ryi, 32), r, 2.2, true, true);
    ctx.fillStyle = fill; ctx.fill('evenodd');
    ctx.lineWidth = lw; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.stroke();
  }
  function clouds(ctx, r, y0) {
    const row = (y, step, off) => {
      const pts = [[30, H]];
      for (let x = 30 - off; x < 490; x += step) for (let k = 0; k <= 5; k++) { const a = Math.PI + Math.PI * k / 5; pts.push([x + step / 2 + Math.cos(a) * step / 2, y + Math.sin(a) * step * 0.42]); }
      pts.push([490, H]); shape(ctx, r, pts, CREAM, 5);
    };
    row(y0, 78, 22); hatch(ctx, r, 60, y0 + 14, 452, y0 + 14, 24, 13, 1.2);
    row(y0 + 38, 62, 0); hatch(ctx, r, 70, y0 + 54, 440, y0 + 54, 20, 13, 1.2);
  }
  function card(ctx, seed, numeral, name, sky, draw) {
    const r = rnd(seed + 977 * (CUR.f % 3));
    ctx.fillStyle = CREAM; ctx.fillRect(0, 0, W, H);
    ctx.fillStyle = sky; ctx.fillRect(40, 96, W - 80, H - 208);
    ctx.save(); ctx.beginPath(); ctx.rect(40, 96, W - 80, H - 208); ctx.clip(); draw(r); ctx.restore();
    shape(ctx, r, [[18, 18], [W - 18, 18], [W - 18, H - 18], [18, H - 18]], null, 9);
    shape(ctx, r, [[40, 96], [W - 40, 96], [W - 40, H - 112], [40, H - 112]], null, 4);
    shape(ctx, r, [[40, 40], [W - 40, 40], [W - 40, 96], [40, 96]], null, 4);
    shape(ctx, r, [[40, H - 112], [W - 40, H - 112], [W - 40, H - 42], [40, H - 42]], null, 4);
    ctx.fillStyle = INK; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    if (numeral) { ctx.font = 'bold 38px Georgia, "DejaVu Serif", serif'; ctx.fillText(numeral, W / 2, 70); }
    else almond(ctx, r, W / 2, 68, 30, 15, RED, 0, true);
    const label = name.split('').join(' '); let size = 40;
    do { ctx.font = 'bold ' + size + 'px Georgia, "DejaVu Serif", serif'; size -= 2; } while (ctx.measureText(label).width > 404 && size > 18);
    ctx.fillStyle = INK; ctx.fillText(label, W / 2, H - 76);
  }

  function gabriel(ctx, P) {
    P = CUR = P || Z; const fl = 5 * osc(P, 1) * (P.t ? 1 : 0) + 10 * P.act - 6 * P.an;
    card(ctx, 71, 'XX', 'GABRIEL', '#f1e7cf', r => {
      rays(ctx, r, 256, 226, 58, 98 + 30 * P.act, 124 + 40 * P.act, 18, YELLOW, RED); blob(ctx, r, 256, 226, 62, 62, YELLOW, 5);
      fan(ctx, r, 214, 344, 140 - fl * 0.3, 255 + fl, 7, 120, 190, 25, [CREAM], 5, BLUE);
      fan(ctx, r, 298, 344, 40 + fl * 0.3, -75 - fl, 7, 120, 190, 25, [CREAM], 5, BLUE);
      // robe couverte d'yeux
      shape(ctx, r, [[204, 322], [308, 322], [334, 470], [356, 700], [156, 700], [178, 470]], BLUE, 6);
      const re = rnd(9);
      [[256, 404, 34, 20, RED, 1], [212, 462, 17, 10, YELLOW], [300, 456, 17, 10, YELLOW], [240, 506, 20, 12, YELLOW], [290, 520, 16, 10, YELLOW], [198, 546, 17, 10, YELLOW],
       [256, 566, 21, 13, RED, 1], [318, 566, 16, 10, YELLOW], [218, 598, 16, 10, YELLOW], [296, 604, 18, 11, YELLOW], [226, 372, 12, 7, YELLOW], [288, 368, 12, 7, YELLOW]]
        .forEach((e, i) => almond(ctx, r, e[0], e[1], e[2], e[3], P.act > 0.5 ? RED : e[4], (re() - 0.5) * 0.5, e[5] || P.act > 0.5, blink(P, i)));
      // bras gauche qui pend, main aux doigts trop longs
      shape(ctx, r, [[206, 328], [182, 336], [136, 440], [160, 452], [216, 374]], YELLOW, 5);
      const fk = 1 + 0.45 * P.act + 0.06 * osc(P, 1, 1.4) * (P.t ? 1 : 0);
      [[134, 470, 118, 540], [142, 474, 134, 552], [150, 476, 150, 558], [158, 474, 166, 550], [164, 468, 180, 534]].forEach(f => limb(ctx, r, [[f[0], f[1]], [f[0] + (f[2] - f[0]) * fk, f[1] + (f[3] - f[1]) * fk]], 5, FLESH));
      blob(ctx, r, 148, 458, 19, 19, FLESH, 5); almond(ctx, r, 148, 458, 11, 7, RED, 0, 1, blink(P, 31));
      // tête sans visage : un seul œil
      blob(ctx, r, 256, 240, 42, 50, FLESH, 6);
      almond(ctx, r, 252, 228, 26, 16, RED, 0, P.act > 0.5, 1 + 0.25 * P.act - 0.7 * P.an);
      // trompette du Jugement : elle sonne
      grp(ctx, 266, 264, 0.10 * P.an - 0.06 * P.act, 0, 0, 1, 1, () => {
        if (P.act > 0.05) for (let i = 0; i < 5; i++) { const a = -0.95 + i * 0.28, l0 = 40, l1 = 40 + 46 * P.act * (i % 2 ? 1 : 0.7); line(ctx, r, [[452 + Math.cos(a) * l0, 172 + Math.sin(a) * l0], [452 + Math.cos(a) * l1, 172 + Math.sin(a) * l1]], 4, INK, 1); }
        shape(ctx, r, [[262, 258], [268, 272], [420, 198], [414, 184]], YELLOW, 5);
        const bl = 1 + 0.22 * P.act;
        shape(ctx, r, [[406, 176], [430, 210], [430 + 40 * bl, 210 - 8 * bl], [406 + 34 * bl, 176 - 38 * bl]], YELLOW, 6);
        blob(ctx, r, 456, 170, 9, 30, INK, 0);
        shape(ctx, r, [[372, 222], [410, 204], [420, 276 + 6 * osc(P, 1)], [396, 260], [382, 286 + 6 * osc(P, 1, 1)]], RED, 5);
        almond(ctx, r, 396, 240, 10, 6, YELLOW, 1.2);
        shape(ctx, r, [[300, 326], [328, 334], [366, 252], [344, 238]], YELLOW, 5);
        blob(ctx, r, 354, 238, 14, 14, FLESH, 5);
      });
      clouds(ctx, r, 612);
    });
  }

  function wheel(ctx, P) {
    P = CUR = P || Z;
    card(ctx, 83, 'X', 'LA ROUE', '#f1e7cf', r => {
      // trois roues l'une dans l'autre, chacune tourne d'un cran entier par seconde (l'anneau d'yeux d'un œil, les rayons d'un rayon) : la boucle se referme
      const cx = 256, cy = 362, tt = P.t || 0, sp = tt * TAU1 / 12 + P.act * tt * 1.2, spIn = tt * TAU1 / 12 + P.act * tt * 0.84, spR = tt * TAU1 / 8 + P.act * tt * 1.2, fl = (P.f % 2) * 10 * (P.t ? 1 : 0);
      rays(ctx, r, cx, cy, 150, 198 + fl + 20 * P.act, 226 - fl + 26 * P.act, 24, RED, YELLOW);
      ring(ctx, r, cx, cy, 78, 190, 48, 160, BLUE, 6);
      const nT = Math.floor(tt);   // crans entiers déjà tournés : l'ordre de dessin suit les places
      for (let e = 0; e < 12; e++) { const i = (e + nT) % 12, a = (i + 0.5) / 12 * Math.PI * 2 - spIn; almond(ctx, r, cx + Math.cos(a) * 63, cy + Math.sin(a) * 175, 13, 8, YELLOW, Math.atan2(175 * Math.cos(a), -63 * Math.sin(a)), 0, ringBlink(P, a, 0, 0.05)); }
      for (let e = 0; e < 8; e++) { const i = ((e - nT) % 8 + 8) % 8, a = i / 8 * Math.PI * 2 + 0.39 + spR; limb(ctx, r, [[cx + Math.cos(a) * 50, cy + Math.sin(a) * 50], [cx + Math.cos(a) * 118, cy + Math.sin(a) * 118]], 5, RED); }
      ring(ctx, r, cx, cy, 152, 152, 114, 114, YELLOW, 7);
      for (let e = 0; e < 12; e++) { const i = ((e - nT) % 12 + 12) % 12, a = i / 12 * Math.PI * 2 + sp; almond(ctx, r, cx + Math.cos(a) * 133, cy + Math.sin(a) * 133, 16, 10, P.act > 0.5 ? RED : BLUE, a + Math.PI / 2, 0, Math.min(ringBlink(P, a, 2.2, 0.05), ringBlink(P, a, 5.6, 0.05))); }
      blob(ctx, r, cx, cy, 62 + 6 * P.act, 62 + 6 * P.act, INK, 0);
      almond(ctx, r, cx, cy, 52 + 6 * P.act, 33, RED, 0, 1, 1 + 0.25 * P.act - 0.85 * P.an);
      clouds(ctx, r, 618);
    });
  }

  function seraph(ctx, P) {
    P = CUR = P || Z; const fl = 4 * osc(P, 1) * (P.t ? 1 : 0), op = 30 * P.act - 6 * P.an;
    card(ctx, 97, 'XIV', 'LE SERAPHIN', '#f1e7cf', r => {
      rays(ctx, r, 256, 356, 150, 186 + 24 * P.act, 206 + 30 * P.act, 28, YELLOW, P.act > 0.5 ? RED : YELLOW, 2.5);
      blob(ctx, r, 256, 356, 154, 154, YELLOW, 5);
      // ailes du milieu, déployées, un œil par plume
      fan(ctx, r, 238, 380, 162 - fl, 200 + fl, 3, 170, 196, 30, [RED], 5, YELLOW);
      fan(ctx, r, 274, 380, 18 + fl, -20 - fl, 3, 170, 196, 30, [RED], 5, YELLOW);
      // pieds nus, puis les ailes du bas qui les cachent mal
      const kick = 8 * osc(P, 1, 1.2) * (P.t ? 1 : 0);
      shape(ctx, r, [[236, 580], [252, 580], [252, 650 + kick], [216, 662 + kick], [214, 646 + kick], [236, 638 + kick]], FLESH, 5);
      shape(ctx, r, [[276, 580], [260, 580], [260, 650 - kick], [296, 662 - kick], [298, 646 - kick], [276, 638 - kick]], FLESH, 5);
      fan(ctx, r, 244, 400, 124 + fl, 101, 3, 196, 226, 31, [RED], 5);
      fan(ctx, r, 268, 400, 56 - fl, 79, 3, 196, 226, 31, [RED], 5);
      // tête dans l'ombre : un œil, des dents
      blob(ctx, r, 256, 262, 44, 58, INK, 0);
      almond(ctx, r, 256, 240, 21, 13, P.act > 0.5 ? RED : YELLOW, 0, P.act > 0.5, 1 + 0.25 * P.act);
      const mo = 12 * P.act;
      shape(ctx, r, [[237 - mo * 0.4, 280], [275 + mo * 0.4, 280], [271 + mo * 0.3, 297 + mo], [241 - mo * 0.3, 297 + mo]], CREAM, 2.5);
      for (let i = 1; i < 6; i++) line(ctx, r, [[237 + i * 6.3, 281], [237 + i * 6.3, 296 + mo]], 1.6, INK, 0);
      if (mo > 3) line(ctx, r, [[238, 289 + mo * 0.5], [274, 289 + mo * 0.5]], 2, INK, 0);
      // ailes du haut : presque refermées sur le visage, elles s'écartent quand il frappe
      fan(ctx, r, 238, 368, 232 - op, 254 - op * 0.9, 3, 226, 214, 30, [RED], 5);
      fan(ctx, r, 274, 368, 308 + op, 286 + op * 0.9, 3, 226, 214, 30, [RED], 5);
      blob(ctx, r, 256, 382, 32, 32, YELLOW, 5); almond(ctx, r, 256, 382, 21, 13, RED, Math.PI / 2, 1, blink(P, 3));
      clouds(ctx, r, 664);
    });
  }

  function cherub(ctx, P) {
    P = CUR = P || Z; const fl = 5 * osc(P, 1) * (P.t ? 1 : 0) + 8 * P.act, bob = 4 * osc(P, 1, 2) * (P.t ? 1 : 0);
    card(ctx, 109, 'XXI', 'LE CHERUBIN', '#f1e7cf', r => {
      blob(ctx, r, 256, 266, 132, 132, YELLOW, 5);
      fan(ctx, r, 212, 376, 185 - fl * 0.4, 245 + fl, 5, 150, 195, 25, [CREAM], 5);
      fan(ctx, r, 300, 376, -5 + fl * 0.4, -65 - fl, 5, 150, 195, 25, [CREAM], 5);
      fan(ctx, r, 214, 392, 142, 106, 4, 150, 205, 27, [CREAM], 5, BLUE);
      fan(ctx, r, 298, 392, 38, 74, 4, 150, 205, 27, [CREAM], 5, BLUE);
      // jambes droites, sabots de veau
      [[226, 250], [262, 286]].forEach(l => {
        shape(ctx, r, [[l[0], 540], [l[1], 540], [l[1], 612], [l[0], 612]], FLESH, 5);
        shape(ctx, r, [[l[0] - 5, 612], [l[1] + 5, 612], [l[1] + 7, 636], [l[0] - 7, 636]], INK, 3);
        line(ctx, r, [[(l[0] + l[1]) / 2, 618], [(l[0] + l[1]) / 2, 634]], 2.5, CREAM, 0);
      });
      shape(ctx, r, [[206, 372], [306, 372], [328, 550], [184, 550]], BLUE, 6);
      shape(ctx, r, [[197, 446], [315, 446], [318, 468], [194, 468]], YELLOW, 5);
      // aigle (en haut)
      ctx.save(); ctx.translate(0, -bob - 10 * P.act);
      shape(ctx, r, [[232, 168], [240, 146], [250, 162], [258, 142], [266, 162], [278, 148], [280, 170]], CREAM, 4);
      blob(ctx, r, 256, 194, 37, 34, CREAM, 6);
      shape(ctx, r, [[262, 194], [302, 198], [290, 218], [282, 207], [262, 210]], YELLOW, 4);
      almond(ctx, r, 248, 186, 10, 6, YELLOW, 0.25); line(ctx, r, [[234, 174], [262, 182]], 4, INK, 1);
      if (P.act > 0.3) shape(ctx, r, [[262, 210], [296, 214 + 16 * P.act], [284, 226 + 16 * P.act], [262, 220]], YELLOW, 4);
      ctx.restore();
      // lion (à gauche)
      ctx.save(); ctx.translate(-bob - 8 * P.act, 0);
      rays(ctx, r, 176, 290, 40, 66 + 16 * P.act, 60 + 16 * P.act, 14, RED, RED, 3);
      blob(ctx, r, 176, 290, 45, 43, YELLOW, 6);
      almond(ctx, r, 160, 280, 9, 6, RED, 0); almond(ctx, r, 188, 280, 9, 6, RED, 0);
      shape(ctx, r, [[164, 296], [184, 296], [174, 308]], INK, 2);
      line(ctx, r, [[174, 308], [174, 316]], 3, INK, 0); line(ctx, r, [[160, 322], [174, 316], [188, 322]], 3, INK, 1);
      if (P.act > 0.3) { shape(ctx, r, [[160, 318], [188, 318], [184, 318 + 16 * P.act], [164, 318 + 16 * P.act]], INK, 2); shape(ctx, r, [[164, 318], [168, 326], [172, 318]], CREAM, 1.5); shape(ctx, r, [[176, 318], [180, 326], [184, 318]], CREAM, 1.5); }
      ctx.restore();
      // bœuf (à droite)
      ctx.save(); ctx.translate(bob + 8 * P.act, 0);
      shape(ctx, r, [[312, 262], [296, 244], [292, 212], [306, 236], [322, 250]], CREAM, 5);
      shape(ctx, r, [[354, 262], [370, 244], [374, 212], [360, 236], [344, 250]], CREAM, 5);
      blob(ctx, r, 334, 290, 44, 42, RED, 6);
      almond(ctx, r, 318, 280, 9, 6, YELLOW, 0); almond(ctx, r, 350, 280, 9, 6, YELLOW, 0);
      blob(ctx, r, 334, 310, 25, 16, FLESH, 4); blob(ctx, r, 325, 310, 3.5, 4.5, INK, 0); blob(ctx, r, 343, 310, 3.5, 4.5, INK, 0);
      ctx.restore();
      // visage (au centre), orbites vides
      blob(ctx, r, 256, 284, 44, 58, FLESH, 6);
      blob(ctx, r, 240, 274, 9, 11, INK, 0); blob(ctx, r, 272, 274, 9, 11, INK, 0);
      blob(ctx, r, 241, 276, 2.5 + 3 * P.act, 2.5 + 3 * P.act, P.act > 0.5 ? RED : YELLOW, 0); blob(ctx, r, 273, 276, 2.5 + 3 * P.act, 2.5 + 3 * P.act, P.act > 0.5 ? RED : YELLOW, 0);
      line(ctx, r, [[256, 272], [256, 300], [249, 303]], 3, INK, 1);
      line(ctx, r, [[228 - 6 * P.act, 310 - 4 * P.act], [242, 322 + 4 * P.act], [270, 322 + 4 * P.act], [284 + 6 * P.act, 310 - 4 * P.act]], 3.5, INK, 1);
      blob(ctx, r, 228, 300, 5, 5, RED, 0); blob(ctx, r, 284, 300, 5, 5, RED, 0);
      // mains jointes
      shape(ctx, r, [[243, 404], [256, 378], [269, 404], [265, 440], [247, 440]], FLESH, 5); line(ctx, r, [[256, 386], [256, 438]], 2.5, INK, 0);
      clouds(ctx, r, 652);
    });
  }

  function mini(ctx, r, kind, x, y, fill) {
    const old = AMP; AMP = 1.2;
    if (kind === 0) { shape(ctx, r, [[x - 13, y], [x - 15, y - 34], [x - 13, y - 48], [x - 5, y - 39], [x + 5, y - 39], [x + 13, y - 48], [x + 15, y - 34], [x + 13, y]], fill, 3.5); }
    if (kind === 1) { limb(ctx, r, [[x - 12, y - 6], [x - 30, y - 2], [x - 34, y - 16]], 3, fill); shape(ctx, r, [[x - 12, y], [x - 14, y - 24], [x - 4, y - 38], [x + 12, y - 34], [x + 24, y - 25], [x + 10, y - 19], [x + 12, y]], fill, 3.5); blob(ctx, r, x - 6, y - 40, 7, 7, fill, 3.5); }
    if (kind === 2) { blob(ctx, r, x - 10, y - 27, 7, 7, fill, 3.5); blob(ctx, r, x + 10, y - 27, 7, 7, fill, 3.5); blob(ctx, r, x, y - 13, 23, 14, fill, 3.5); }
    if (kind === 3) { limb(ctx, r, [[x - 16, y - 5], [x + 9, y - 6], [x + 10, y - 19], [x - 8, y - 22], [x - 6, y - 37], [x + 12, y - 39]], 7, fill); }
    AMP = old;
  }

  // Melchisédech : une chaise haute, noire, deux roues d'yeux derrière, et dessus les habits du prêtre, vides et trop grands
  // (chasuble rouge, manches trop longues), un seul œil là où devrait être le visage. On ne voit jamais personne.
  function melchisedech(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, TAU = Math.PI * 2;
    const sway = 0.03 * osc(P, 1) * live, lift = 46 * P.act, breathe = 3 * osc(P, 1, 1) * live;
    card(ctx, 131, null, 'MELCHISEDECH', '#f1e7cf', r => {
      // les deux roues d'yeux, derrière : lentes au repos, folles quand il agit
      [[128, 262, 1], [384, 262, -1]].forEach((w, wi) => {
        // un œil par seconde : au bout de la boucle, chaque œil a pris la place de son voisin ; huit rayons, pour qu'eux aussi se retrouvent
        const rot = w[2] * (P.t * TAU / 8 + P.act * 2.4);
        ring(ctx, r, w[0], w[1], 96, 96, 62, 62, YELLOW, 6);
        const nT = Math.floor(P.t || 0) * w[2];   // crans entiers déjà tournés : l'ordre de dessin suit les places
        for (let e = 0; e < 8; e++) { const i = ((e - nT) % 8 + 8) % 8, a = rot + i * TAU / 8; almond(ctx, r, w[0] + Math.cos(a) * 79, w[1] + Math.sin(a) * 79, 13, 8, RED, a + Math.PI / 2, 0, P.act > 0.3 ? 1 : ringBlink(P, a, Math.PI / 2 + wi * 0.4, 0.07)); }
        for (let e = 0; e < 8; e++) { const i = ((e - nT) % 8 + 8) % 8, a = rot + i * TAU / 8 + 0.4; line(ctx, r, [[w[0] + Math.cos(a) * 20, w[1] + Math.sin(a) * 20], [w[0] + Math.cos(a) * 60, w[1] + Math.sin(a) * 60]], 3, INK, 1); }
        blob(ctx, r, w[0], w[1], 20, 20, RED, 5);
      });
      // sol
      shape(ctx, r, [[30, 652], [150, 646], [300, 654], [490, 644], [490, 700], [30, 700]], YELLOW, 4);
      // la chaise haute : noire, trop haute, avec sa tablette et son repose-pieds
      shape(ctx, r, [[198, 474], [194, 214], [214, 176], [256, 164], [298, 176], [318, 214], [314, 474]], INK, 6);
      line(ctx, r, [[214, 222], [256, 204], [298, 222], [298, 440], [214, 440], [214, 222]], 2.5, '#6b6475', 1);
      [[204, 470, 164, 652], [308, 470, 348, 652]].forEach(l => shape(ctx, r, [[l[0] - 9, l[1]], [l[0] + 9, l[1]], [l[2] + 9, l[3]], [l[2] - 9, l[3]]], INK, 5));
      shape(ctx, r, [[180, 556], [332, 556], [334, 570], [178, 570]], INK, 4);
      shape(ctx, r, [[170, 604], [342, 604], [346, 622], [166, 622]], INK, 5);
      shape(ctx, r, [[146, 452], [366, 452], [370, 482], [142, 482]], INK, 6);
      blob(ctx, r, 214, 176, 8, 8, RED, 3); blob(ctx, r, 298, 176, 8, 8, RED, 3);
      // les fils qui pendent d'une manche, et les quatre âmes, minuscules
      const cuffL = [142 - 10 * P.act, 548 - lift], cuffR = [370 + 10 * P.act, 548 - lift];
      const tx = 96 + live * 5 * osc(P, 1) * (0.3 + P.act), ty = 648 - 16 * P.act - 10 * P.hop * (P.act > 0 ? 1 : 0);
      [-10, -4, 2, 8].forEach((o, i) => line(ctx, r, [[cuffL[0] + o, cuffL[1] + 8], [tx + (i - 1.5) * 9, ty - 34 - (i % 2) * 8]], 2, INK, 0));
      mini(ctx, r, 1, tx, ty, RED); mini(ctx, r, 0, 404, 650, CREAM); mini(ctx, r, 2, 444, 652, CREAM); mini(ctx, r, 3, 54, 652, CREAM);
      // deux petites chaussures, bien rangées devant le trône
      [[232, 640], [268, 642]].forEach(sh => shape(ctx, r, [[sh[0] - 13, sh[1] - 14], [sh[0] - 2, sh[1] - 14], [sh[0], sh[1] - 4], [sh[0] + 15, sh[1]], [sh[0] + 17, sh[1] + 8], [sh[0] - 13, sh[1] + 8]], RED, 4));
      // les habits du prêtre, vides et bien trop grands, posés sur la chaise
      ctx.save(); ctx.translate(256, 470); ctx.rotate(sway); ctx.translate(-256, -470);
      // manches trop longues : elles pendent de la tablette, et se lèvent quand il agit
      shape(ctx, r, [[222, 384], [200, 392], [160, 440 - lift * 0.4], [cuffL[0] - 18, cuffL[1]], [cuffL[0] + 18, cuffL[1] + 6], [186, 452 - lift * 0.3], [218, 424]], RED, 6);
      shape(ctx, r, [[290, 384], [312, 392], [352, 440 - lift * 0.4], [cuffR[0] + 18, cuffR[1]], [cuffR[0] - 18, cuffR[1] + 6], [326, 452 - lift * 0.3], [294, 424]], RED, 6);
      blob(ctx, r, cuffL[0], cuffL[1] + 4, 17, 7, CREAM, 4); blob(ctx, r, cuffL[0], cuffL[1] + 4, 10, 3.5, INK, 0);
      blob(ctx, r, cuffR[0], cuffR[1] + 4, 17, 7, CREAM, 4); blob(ctx, r, cuffR[0], cuffR[1] + 4, 10, 3.5, INK, 0);
      // la chasuble : elle déborde du siège et traîne presque par terre
      shape(ctx, r, [[222, 378 - breathe], [290, 378 - breathe], [306, 440], [330, 540], [344, 606], [322, 594], [300, 612], [278, 594], [256, 614], [234, 594], [212, 612], [190, 594], [168, 606], [182, 540], [206, 440]], RED, 7);
      shape(ctx, r, [[238, 384 - breathe], [274, 384 - breathe], [284, 580], [256, 602], [228, 580]], CREAM, 5);
      for (let i = 0; i < 3; i++) almond(ctx, r, 256, 424 + i * 54, 15, 9, P.act > 0.5 ? RED : YELLOW, 0, P.act > 0.5, blink(P, i + 30));
      hatch(ctx, r, 196, 500, 204, 580, 7, 24, 1.35); hatch(ctx, r, 316, 500, 308, 580, 7, 24, 1.8);
      // le col : un trou, rien dedans
      blob(ctx, r, 256, 378 - breathe, 36, 13, CREAM, 6); blob(ctx, r, 256, 376 - breathe, 22, 6, INK, 3);
      ctx.restore();
      // là où devrait être le visage : un œil, seul, qui flotte
      { const ey = 318 - breathe - 6 * P.act, ew = 30 + 16 * P.act, eh = 18 + 12 * P.act;
        if (P.act > 0.3) rays(ctx, r, 256, ey, eh + 10, eh + 26, eh + 44 + 10 * P.act, 14, CREAM, RED, 2);
        almond(ctx, r, 256, ey, ew, eh, RED, 0, 1, P.act > 0.2 ? 1 : blink(P, 21)); }
      // une couronne trop grande, qui ne tient sur rien
      ctx.save(); ctx.translate(256, 250 - breathe - 10 * P.act); ctx.rotate(-0.12 + sway * 2 + 0.1 * P.act);
      if (FEZ) fez(ctx, r, 0, 24, 98, 8 * Math.sin((P.t || 0) * Math.PI * 2) + 14 * P.act);
      else {
      shape(ctx, r, [[-44, 22], [-52, -30], [-26, -4], [0, -44], [26, -4], [52, -30], [44, 22]], YELLOW, 6);
      blob(ctx, r, 0, 6, 7, 7, RED, 3); blob(ctx, r, -26, 10, 5, 5, BLUE, 2.5); blob(ctx, r, 26, 10, 5, 5, BLUE, 2.5);
      }
      ctx.restore();
    });
  }

  // La Taupe, tenancière du Carole Hotel (IX, l'Hermite) : les yeux cousus d'un point soigneux, la lanterne, la bobine dans le gilet.
  function mole(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sw = 0.16 * osc(P, 1) * live, bob = 3 * osc(P, 1, 0.8) * live, up = 60 * P.act;
    card(ctx, 163, 'IX', 'LA TAUPE', '#f1e7cf', r => {
      // le tableau des clés : il en manque une
      shape(ctx, r, [[92, 118], [420, 118], [420, 214], [92, 214]], YELLOW, 5);
      for (let i = 0; i < 6; i++) { const x = 122 + i * 54; blob(ctx, r, x, 138, 4, 4, INK, 0); if (i !== 4) { const a = 0.08 * osc(P, 1, i) * live; grp(ctx, x, 138, a, 0, 0, 1, 1, () => { line(ctx, r, [[x, 140], [x, 176]], 4, INK, 0.5); ring(ctx, r, x, 186, 10, 10, 5, 5, CREAM, 3); line(ctx, r, [[x, 160], [x + 8, 160]], 3, INK, 0.3); line(ctx, r, [[x, 168], [x + 6, 168]], 3, INK, 0.3); }); } }
      // sol : la moquette
      shape(ctx, r, [[42, 600], [470, 596], [470, 686], [42, 686]], RED, 4); hatch(ctx, r, 60, 640, 450, 644, 20, 22, 0.5);
      // la lanterne, au bout du bras
      const lx = 388 + 14 * sw * 3, ly = 386 - up + 6 * Math.abs(sw) * 4;
      if (P.act > 0.05 || live) rays(ctx, r, lx, ly + 34, 38, 52 + 16 * P.act + 3 * osc(P, 1) * live, 70 + 40 * P.act, 14, CREAM, YELLOW, 2);
      limb(ctx, r, [[326, 392], [362, 372 - up * 0.6], [lx, ly - 8]], 12, '#45424d');
      line(ctx, r, [[lx, ly - 8], [lx, ly + 8]], 3, INK, 0.3);
      shape(ctx, r, [[lx - 22, ly + 8], [lx + 22, ly + 8], [lx + 18, ly + 62], [lx - 18, ly + 62]], YELLOW, 5); shape(ctx, r, [[lx - 26, ly], [lx + 26, ly], [lx + 22, ly + 10], [lx - 22, ly + 10]], INK, 3); shape(ctx, r, [[lx - 22, ly + 60], [lx + 22, ly + 60], [lx + 24, ly + 70], [lx - 24, ly + 70]], INK, 3);
      shape(ctx, r, [[lx, ly + 22], [lx + 8, ly + 40], [lx, ly + 52], [lx - 8, ly + 40]], RED, 2.5);
      // le corps : rond, sombre, en gilet
      blob(ctx, r, 244, 470 + bob, 112, 140, '#45424d', 7);
      shape(ctx, r, [[176, 400 + bob], [312, 400 + bob], [330, 560 + bob], [244, 600 + bob], [158, 560 + bob]], RED, 6);
      shape(ctx, r, [[228, 402 + bob], [260, 402 + bob], [252, 592 + bob], [236, 592 + bob]], CREAM, 4);
      for (let i = 0; i < 4; i++) blob(ctx, r, 244, 430 + i * 38 + bob, 5, 5, YELLOW, 2.5);
      // la bobine de fil dans la poche, et l'aiguille
      shape(ctx, r, [[276, 496 + bob], [316, 496 + bob], [312, 530 + bob], [280, 530 + bob]], RED, 4);
      shape(ctx, r, [[286, 478 + bob], [306, 478 + bob], [306, 502 + bob], [286, 502 + bob]], CREAM, 3); for (let i = 0; i < 3; i++) line(ctx, r, [[286, 484 + i * 6 + bob], [306, 484 + i * 6 + bob]], 2, INK, 0.3);
      line(ctx, r, [[310, 470 + bob], [300, 500 + bob]], 2.5, INK, 0.2);
      // les pattes de fouisseuse
      limb(ctx, r, [[168, 420 + bob], [124, 470 + bob], [118, 520 + bob]], 12, '#45424d');
      [[-16, 14], [-6, 22], [5, 22], [15, 14]].forEach(c => shape(ctx, r, [[118 + c[0] - 5, 520 + bob], [118 + c[0] + 5, 520 + bob], [118 + c[0] * 1.3, 520 + c[1] + 18 + bob]], CREAM, 3));
      blob(ctx, r, 118, 518 + bob, 22, 16, FLESH, 5);
      [[188, 600], [300, 600]].forEach(f => blob(ctx, r, f[0], f[1], 30, 13, FLESH, 5));
      // la tête : un museau, pas d'yeux. Deux coutures.
      blob(ctx, r, 244, 322 + bob, 84, 76, '#45424d', 7);
      shape(ctx, r, [[218, 330 + bob], [270, 330 + bob], [262, 388 + bob + 4 * P.act], [244, 400 + bob + 6 * P.act], [226, 388 + bob + 4 * P.act]], FLESH, 5);
      blob(ctx, r, 244, 394 + bob + 6 * P.act, 13, 10, RED, 4);
      [[-1, 0], [1, 0]].forEach(sd => { const x = 244 + sd[0] * 44, y = 306 + bob; line(ctx, r, [[x - 20, y], [x + 20, y + sd[0] * 2]], 3.5, CREAM, 0.6); for (let k = -2; k <= 2; k++) line(ctx, r, [[x + k * 8 - 3, y - 6], [x + k * 8 + 3, y + 6]], 2.5, CREAM, 0.3); });
      [[-1], [1]].forEach(sd => { for (let k = 0; k < 3; k++) line(ctx, r, [[244 + sd[0] * 28, 366 + k * 7 + bob], [244 + sd[0] * (64 + 6 * osc(P, 1, k) * live), 360 + k * 12 + bob]], 2, CREAM, 0.3); });
      // le calot de la réception
      shape(ctx, r, [[196, 262 + bob], [292, 262 + bob], [286, 222 + bob], [202, 222 + bob]], BLUE, 5); line(ctx, r, [[198, 250 + bob], [290, 250 + bob]], 3, YELLOW, 0.5); blob(ctx, r, 244, 220 + bob, 7, 7, YELLOW, 3);
    });
  }

  // Le Colporteur : le chat qui tient boutique derrière la vitre de la réception de nuit, avec ses bocaux.
  function peddler(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, bob = 2.5 * osc(P, 1) * live, tail = osc(P, 1, 1.2) * live + 1.5 * P.act;
    card(ctx, 167, ' ', 'SALEM', '#45424d', r => {
      // les étagères et les bocaux : dans chacun, quelque chose
      [[150, 0], [276, 1]].forEach(sh => {
        shape(ctx, r, [[58, sh[0] + 70], [454, sh[0] + 70], [454, sh[0] + 82], [58, sh[0] + 82]], YELLOW, 4);
        for (let i = 0; i < 4; i++) { const x = 100 + i * 104 + (sh[1] ? 14 : 0), y = sh[0];
          if (sh[1] && (i === 1 || i === 2)) continue;
          shape(ctx, r, [[x - 24, y + 10], [x + 24, y + 10], [x + 28, y + 70], [x - 28, y + 70]], '#cfe0d8', 4); shape(ctx, r, [[x - 20, y], [x + 20, y], [x + 20, y + 12], [x - 20, y + 12]], RED, 3);
          const k = (i + sh[1] * 2) % 4, fl = 4 * osc(P, 1, i * 2) * live;
          if (k === 0) almond(ctx, r, x, y + 42 + fl, 15, 9, BLUE, 0, 1, blink(P, i + 40));
          else if (k === 1) { shape(ctx, r, [[x - 5, y + 28 + fl], [x + 5, y + 28 + fl], [x + 6, y + 58 + fl], [x - 6, y + 58 + fl]], FLESH, 3); line(ctx, r, [[x - 4, y + 44 + fl], [x + 4, y + 44 + fl]], 2, INK, 0.2); }
          else if (k === 2) shape(ctx, r, [[x - 9, y + 32 + fl], [x + 9, y + 32 + fl], [x + 7, y + 48 + fl], [x + 3, y + 58 + fl], [x, y + 46 + fl], [x - 3, y + 58 + fl], [x - 7, y + 48 + fl]], CREAM, 3);
          else { blob(ctx, r, x, y + 44 + fl, 11, 9, RED, 3); line(ctx, r, [[x - 6, y + 40 + fl], [x + 6, y + 48 + fl]], 2, INK, 0.2); }
        } });
      // la queue, derrière
      { const pts = []; for (let k = 0; k <= 8; k++) { const u = k / 8; pts.push([330 + 70 * u + 26 * tail * u * u, 560 - 190 * u + 18 * osc(P, 1, u * 5) * live * u]); } limb(ctx, r, pts, 12, INK); }
      // le chat : noir, assis bien droit
      shape(ctx, r, [[196, 380 + bob], [316, 380 + bob], [352, 600], [160, 600]], INK, 6);
      blob(ctx, r, 256, 330 + bob, 74, 62, INK, 6);
      shape(ctx, r, [[192, 300 + bob], [200, 226 + bob - 8 * P.act], [240, 280 + bob]], INK, 5); shape(ctx, r, [[320, 300 + bob], [312, 226 + bob - 8 * P.act], [272, 280 + bob]], INK, 5);
      shape(ctx, r, [[204, 280 + bob], [206, 250 + bob], [222, 276 + bob]], RED, 2); shape(ctx, r, [[308, 280 + bob], [306, 250 + bob], [290, 276 + bob]], RED, 2);
      almond(ctx, r, 226, 326 + bob, 19 + 5 * P.act, 12 + 6 * P.act, YELLOW, -0.12, 1, P.act > 0.3 ? 1 : blink(P, 7)); almond(ctx, r, 286, 326 + bob, 19 + 5 * P.act, 12 + 6 * P.act, YELLOW, 0.12, 1, P.act > 0.3 ? 1 : blink(P, 7));
      shape(ctx, r, [[250, 350 + bob], [262, 350 + bob], [256, 358 + bob]], RED, 2); line(ctx, r, [[244, 368 + bob], [256, 360 + bob], [268, 368 + bob]], 2.5, CREAM, 0.4);
      [[-1], [1]].forEach(sd => { for (let k = 0; k < 3; k++) line(ctx, r, [[256 + sd[0] * 22, 356 + k * 5 + bob], [256 + sd[0] * 78, 346 + k * 12 + bob]], 1.8, CREAM, 0.3); });
      // un col, une petite cravate rouge
      shape(ctx, r, [[232, 388 + bob], [280, 388 + bob], [268, 404 + bob], [244, 404 + bob]], CREAM, 3); shape(ctx, r, [[250, 404 + bob], [262, 404 + bob], [266, 446 + bob], [256, 458 + bob], [246, 446 + bob]], RED, 3);
      // le comptoir et la vitre
      shape(ctx, r, [[42, 560], [470, 560], [470, 686], [42, 686]], RED, 5); shape(ctx, r, [[36, 548], [476, 548], [476, 566], [36, 566]], YELLOW, 5); hatch(ctx, r, 70, 610, 440, 614, 16, 26, 0.5);
      line(ctx, r, [[60, 120], [60, 548]], 3, CREAM, 0.5); line(ctx, r, [[452, 120], [452, 548]], 3, CREAM, 0.5); line(ctx, r, [[96, 180], [132, 150]], 2.5, CREAM, 0.3); line(ctx, r, [[96, 204], [150, 158]], 2.5, CREAM, 0.3);
      // les pattes sur le comptoir, et les pièces qu'il empile
      [[206, 546], [306, 546]].forEach(pw => blob(ctx, r, pw[0], pw[1], 24, 13, INK, 5));
      for (let i = 0; i < 4; i++) blob(ctx, r, 386, 540 - i * 9, 20, 6, YELLOW, 3);
      { const fy = 500 - 70 * Math.sin(Math.PI * Math.min(1, P.act)) - (live && !P.act ? 0 : 0), sq = Math.abs(Math.cos(P.t * 14)) * (P.act > 0 ? 1 : 0); if (P.act > 0.02) blob(ctx, r, 386, fy, 20, 3 + 14 * sq, YELLOW, 3); }
      blob(ctx, r, 120, 540, 26, 9, CREAM, 4); line(ctx, r, [[102, 538], [138, 538]], 2, INK, 0.3);
    });
  }

  function possessed(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sway = 0.035 * osc(P, 1) * live + 0.05 * P.st;
    card(ctx, 151, 'XV', 'LE POSSEDE', '#f1e7cf', r => {
      heroGround(ctx, r, YELLOW);
      // l'ombre n'est pas la sienne
      { const g = 12 * P.act; shape(ctx, r, [[262, 612], [340, 596 - g], [404, 604 - g], [404, 590 - g * 2], [414, 600 - g * 1.5], [422, 584 - g * 2.4], [430, 600 - g * 1.5], [440, 588 - g * 2], [440, 608 - g], [462, 622], [440, 644], [330, 646]], INK, 0); }
      // la main qui descend du haut de la carte
      shape(ctx, r, [[190, 90], [322, 90], [318, 132], [194, 132]], RED, 6);
      [[206, 250], [231, 262], [256, 268], [281, 262], [306, 250]].forEach(f => shape(ctx, r, [[f[0] - 9, 186], [f[0] + 9, 186], [f[0] + 7, f[1]], [f[0] - 7, f[1]]], FLESH, 5));
      shape(ctx, r, [[200, 130], [312, 130], [320, 176], [300, 200], [212, 200], [192, 176]], FLESH, 6);
      almond(ctx, r, 256, 164, 28, 17, RED, 0, 1, blink(P, 2));
      ctx.save(); ctx.translate(256, 300); ctx.rotate(sway); ctx.translate(-256, -300);
      // fils
      [[206, 252, 164, 448], [231, 264, 216, 398], [256, 270, 256, 304], [281, 264, 296, 398], [306, 252, 348, 446]].forEach(f => line(ctx, r, [[f[0], f[1]], [f[2], f[3]]], 2, INK, 0));
      // poignard dans le dos
      shape(ctx, r, [[346, 462], [362, 462], [357, 548], [352, 548]], CREAM, 4);
      shape(ctx, r, [[336, 454], [372, 454], [372, 464], [336, 464]], YELLOW, 4);
      // cape et capuche
      shape(ctx, r, [[298, 398], [350, 436], [338, 458], [292, 436]], BLUE, 6);
      blob(ctx, r, 350, 446, 13, 13, FLESH, 5);
      shape(ctx, r, [[214, 606], [212, 620], [192, 626], [246, 626], [246, 606]], INK, 3); shape(ctx, r, [[266, 606], [266, 626], [320, 626], [300, 620], [298, 606]], INK, 3);
      shape(ctx, r, [[210, 390], [302, 390], [342, 606], [170, 606]], BLUE, 7);
      shape(ctx, r, [[256, 420], [300, 400], [342, 606], [256, 606]], RED, 4);
      hatch(ctx, r, 196, 470, 184, 580, 10, 28, 0.2);
      shape(ctx, r, [[204, 404], [212, 332], [256, 300], [300, 332], [308, 404], [256, 422]], BLUE, 7);
      blob(ctx, r, 256, 366, 33, 37, INK, 0);
      almond(ctx, r, 242, 358, 10, 6.5, P.act > 0.5 ? RED : YELLOW, 0, P.act > 0.5, blink(P, 7)); almond(ctx, r, 271, 358, 10 + 3 * P.act, 6.5 + 2 * P.act, RED, 0, 1);
      line(ctx, r, [[240, 380], [256, 389], [272, 380]], 3, CREAM, 1);
      // la main qui salue
      grp(ctx, 220, 420, 0.35 * osc(P, 1, 0.6) * live * (1 - P.act), 0, 0, 1, 1, () => { shape(ctx, r, [[214, 402], [158, 452], [174, 472], [228, 438]], BLUE, 6); blob(ctx, r, 162, 450, 14, 14, FLESH, 5); });
      ctx.restore();
    });
  }


  // ---------- Bestiaire du combat à deck (fil combat) ----------
  // Ruban (phylactère) le long d'une ligne.
  function ribbon(ctx, r, pts, wid, fill) {
    const L = [], R = [];
    for (let i = 0; i < pts.length; i++) {
      const a = pts[Math.max(0, i - 1)], b = pts[Math.min(pts.length - 1, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1;
      L.push([pts[i][0] - dy / l * wid, pts[i][1] + dx / l * wid]); R.unshift([pts[i][0] + dy / l * wid, pts[i][1] - dx / l * wid]);
    }
    const e = pts[pts.length - 1], p = pts[pts.length - 2], dx = e[0] - p[0], dy = e[1] - p[1], l = Math.hypot(dx, dy) || 1;
    shape(ctx, r, L.concat([[e[0] - dx / l * wid * 0.9, e[1] - dy / l * wid * 0.9]]).concat(R), fill, 5);
    for (let i = 1; i < pts.length - 1; i++) { const q = L[i], w = R[pts.length - 1 - i]; line(ctx, r, [[q[0] * 0.75 + w[0] * 0.25, q[1] * 0.75 + w[1] * 0.25], [q[0] * 0.3 + w[0] * 0.7, q[1] * 0.3 + w[1] * 0.7]], 1.8, INK, 1); }
  }

  // L'Affamé : une tête de poupon ailée, sereine, avec beaucoup trop de dents.
  function hungry(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, fl = 0.22 * osc(P, 1) * live + 0.3 * P.st, bob = 6 * osc(P, 1, Math.PI / 2) * live - 12 * P.an + 16 * P.st;
    const open = 0.10 + 0.9 * P.act + 0.12 * P.an;
    card(ctx, 163, 'XI', "L'AFFAME", '#f1e7cf', r => {
      rays(ctx, r, 256, 336, 168, 204 + 16 * P.act, 228 + 22 * P.act, 20, YELLOW, P.act > 0.5 ? RED : YELLOW, 2.5);
      ctx.save(); ctx.translate(0, bob);
      grp(ctx, 156, 356, -fl, 0, 0, 1, 1, () => fan(ctx, r, 156, 356, 148, 212, 4, 96, 128, 23, [CREAM], 5));
      grp(ctx, 356, 356, fl, 0, 0, 1, 1, () => fan(ctx, r, 356, 356, 32, -32, 4, 96, 128, 23, [CREAM], 5));
      ring(ctx, r, 256, 198, 78, 22, 58, 11, YELLOW, 5);
      blob(ctx, r, 256, 344, 126, 122 + 12 * P.act, CREAM, 7);
      line(ctx, r, [[244, 226], [262, 208], [276, 222], [262, 234]], 4, INK, 1);
      blob(ctx, r, 168, 352, 17, 12, RED, 0); blob(ctx, r, 344, 352, 17, 12, RED, 0);
      if (P.act < 0.3) { line(ctx, r, [[192, 300], [208, 311], [226, 300]], 5, INK, 1); line(ctx, r, [[286, 300], [304, 311], [320, 300]], 5, INK, 1); }
      else { blob(ctx, r, 208, 300, 20, 20, INK, 0); blob(ctx, r, 304, 300, 20, 20, INK, 0); blob(ctx, r, 208, 300, 5, 5, RED, 0); blob(ctx, r, 304, 300, 5, 5, RED, 0); }
      line(ctx, r, [[249, 330], [256, 339], [263, 330]], 3, INK, 1);
      // la bouche : un sourire plein de dents, qui s'ouvre bien trop grand
      const mw = 84 + 14 * P.act, my = 378 - 6 * P.act, mh = 14 + 74 * open, n = 13;
      const top = u => [256 - mw + 2 * mw * u, my + 12 * Math.sin(Math.PI * u) * (1 - open)], bot = u => [256 - mw + 2 * mw * u, my + (12 + mh) * Math.pow(Math.sin(Math.PI * u), 0.75)];
      const pts = []; for (let i = 0; i <= 12; i++) pts.push(top(i / 12)); for (let i = 12; i >= 0; i--) pts.push(bot(i / 12));
      shape(ctx, r, pts, INK, 5);
      if (open > 0.5) almond(ctx, r, 256, my + mh * 0.55, 20 * open, 12 * open, RED, 0, 1);
      const th = Math.min(17, 5 + mh * 0.3);
      for (let i = 0; i < n; i++) { const a = top((i + 0.08) / n), b = top((i + 0.92) / n), c = top((i + 0.5) / n); shape(ctx, r, [a, b, [c[0], c[1] + th]], CREAM, 2); }
      for (let i = 1; i < n - 1; i++) { const a = bot((i + 0.08) / n), b = bot((i + 0.92) / n), c = bot((i + 0.5) / n); shape(ctx, r, [a, b, [c[0], c[1] - th * 0.85]], CREAM, 2); }
      ctx.restore();
      clouds(ctx, r, 640);
    });
  }

  // Le Clairon : un ange dont la tête est une trompette.
  function bugle(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sw = -0.42 + 0.03 * osc(P, 1) * live - 0.2 * P.an + 0.12 * P.st, fl = 5 * osc(P, 1, 0.8) * live;
    const px = 200, py = 404, rot = (x, y) => { const c = Math.cos(sw), n = Math.sin(sw); return [px + (x - px) * c - (y - py) * n, py + (x - px) * n + (y - py) * c]; };
    card(ctx, 173, 'XVI', 'LE CLAIRON', '#f1e7cf', r => {
      rays(ctx, r, 200, 330, 130, 166 + 14 * P.act, 184 + 20 * P.act, 20, YELLOW, P.act > 0.5 ? RED : YELLOW, 2.5);
      blob(ctx, r, 200, 330, 134, 134, YELLOW, 5);
      fan(ctx, r, 166, 436, 150 - fl * 0.5, 214 + fl, 5, 130, 178, 25, [CREAM], 5);
      fan(ctx, r, 234, 436, 30 + fl * 0.5, -34 - fl, 5, 130, 178, 25, [CREAM], 5);
      shape(ctx, r, [[150, 414], [250, 414], [318, 660], [82, 660]], BLUE, 7);
      shape(ctx, r, [[184, 470], [216, 470], [236, 660], [164, 660]], RED, 4);
      hatch(ctx, r, 132, 490, 106, 620, 9, 26, 0.2); hatch(ctx, r, 268, 490, 294, 620, 9, 26, 2.9);
      shape(ctx, r, [[146, 406], [254, 406], [262, 436], [138, 436]], YELLOW, 5);
      // la trompette (cou, tube, pavillon) : elle se cabre, puis sonne
      grp(ctx, px, py, sw, 0, 0, 1, 1, () => {
        shape(ctx, r, [[188, 410], [212, 410], [212, 270], [188, 270]], YELLOW, 6);
        shape(ctx, r, [[252, 292], [322, 292], [322, 376], [287, 358], [252, 376]], RED, 5);
        blob(ctx, r, 287, 324, 11, 11, CREAM, 3); blob(ctx, r, 287, 324, 4, 4, INK, 0);
        const k = 1 + 0.22 * P.st;
        shape(ctx, r, [[184, 252], [306, 248], [384, 256 - 66 * k], [404, 256], [384, 256 + 66 * k], [306, 290], [184, 294]], YELLOW, 7);
        for (let i = 0; i < 3; i++) { const dn = live ? 5 * Math.max(0, osc(P, 1, i * 2.1)) : 0; shape(ctx, r, [[224 + i * 26, 226 + dn], [240 + i * 26, 226 + dn], [240 + i * 26, 250], [224 + i * 26, 250]], CREAM, 4); blob(ctx, r, 232 + i * 26, 222 + dn, 11, 6, RED, 3); }
        blob(ctx, r, 390, 256, 21, 66 * k, INK, 0);
        almond(ctx, r, 390, 256, 42 * k, 12, RED, Math.PI / 2, 1, P.act > 0.3 ? 1.2 : blink(P, 4));
        if (P.act > 0.15) for (let i = 0; i < 3; i++) { const g = ((P.t * 2.2 + i / 3) % 1); line(ctx, r, ellipsePts(420 + g * 80, 256, 12 + g * 18, 46 + g * 90, 12, -1.15, 1.15), 6 - g * 3, RED, 1.5); }
      });
      // manches et mains qui tiennent le tube
      const h1 = rot(232, 300), h2 = rot(296, 296);
      limb(ctx, r, [[160, 430], [150, 360], h1], 20, BLUE); blob(ctx, r, h1[0], h1[1], 14, 14, FLESH, 5);
      limb(ctx, r, [[244, 432], [286, 390], h2], 20, BLUE); blob(ctx, r, h2[0], h2[1], 14, 14, FLESH, 5);
      clouds(ctx, r, 652);
    });
  }

  // Le Choriste : trois têtes, une seule robe, une seule note. Il soigne en chantant.
  function chorister(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0;
    card(ctx, 181, 'III', 'LE CHORISTE', '#f1e7cf', r => {
      rays(ctx, r, 256, 300, 150, 190 + 16 * P.act, 210 + 22 * P.act, 22, YELLOW, YELLOW, 2.5);
      fan(ctx, r, 170, 452, 158, 214, 4, 120, 160, 25, [CREAM], 5);
      fan(ctx, r, 342, 452, 22, -34, 4, 120, 160, 25, [CREAM], 5);
      shape(ctx, r, [[168, 440], [344, 440], [396, 660], [116, 660]], RED, 7);
      const hem = [[160, 436], [352, 436], [378, 560]]; for (let i = 0; i < 8; i++) hem.push([378 - (i + 0.5) * 30.5, 584], [378 - (i + 1) * 30.5, 560]);
      shape(ctx, r, hem, CREAM, 6);
      hatch(ctx, r, 170, 470, 160, 548, 7, 22, 0.25); hatch(ctx, r, 338, 470, 350, 548, 7, 22, 2.9);
      // les trois cous et les trois têtes
      const heads = [[168, 316, 216], [256, 250, 256], [344, 316, 296]];
      heads.forEach((h, i) => {
        const sw = 7 * osc(P, 1, i * 2.1) * live, x = h[0] + sw, y = h[1] - 12 * P.act + 6 * P.an;
        limb(ctx, r, [[h[2], 446], [(h[2] + x) / 2 + (i - 1) * 6, (446 + y) / 2 + 30], [x, y + 36]], 15, CREAM);
        ring(ctx, r, x, y - 52, 40, 12, 28, 5, YELLOW, 4);
        blob(ctx, r, x, y, 44, 46, CREAM, 6);
        if (P.act > 0.4) { blob(ctx, r, x - 16, y - 10, 7, 7, RED, 3); blob(ctx, r, x + 16, y - 10, 7, 7, RED, 3); }
        else { line(ctx, r, [[x - 25, y - 12], [x - 16, y - 6], [x - 7, y - 12]], 3.5, INK, 1); line(ctx, r, [[x + 7, y - 12], [x + 16, y - 6], [x + 25, y - 12]], 3.5, INK, 1); }
        const m = 7 + 4 * Math.max(0, osc(P, 1, i * 2.1 + 1.2)) * live + 10 * P.act;
        blob(ctx, r, x, y + 18, m * 0.85, m, INK, 0);
        blob(ctx, r, x - 28, y + 6, 5, 4, RED, 0); blob(ctx, r, x + 28, y + 6, 5, 4, RED, 0);
        // les notes qui soignent
        if (P.act > 0.15) for (let k = 0; k < 2; k++) { const g = (P.t * 0.9 + i * 0.37 + k * 0.5) % 1, nx = x + (i - 1) * 30 * g + 14 * Math.sin(g * 9 + i), ny = y - 70 - g * 110, sz = 9 + 5 * (1 - g); shape(ctx, r, [[nx, ny - sz * 1.5], [nx + sz, ny], [nx, ny + sz * 1.5], [nx - sz, ny]], GREEN, 3.5); }
      });
      // col et livre de chant
      shape(ctx, r, [[176, 430], [336, 430], [322, 462], [256, 476], [190, 462]], RED, 6);
      shape(ctx, r, [[186, 510], [326, 510], [330, 584], [182, 584]], RED, 5);
      shape(ctx, r, [[194, 502], [256, 512], [256, 576], [194, 570]], CREAM, 4); shape(ctx, r, [[318, 502], [256, 512], [256, 576], [318, 570]], CREAM, 4);
      for (let i = 0; i < 4; i++) { line(ctx, r, [[204, 520 + i * 12], [246, 526 + i * 12]], 1.8, INK, 0.5); line(ctx, r, [[266, 526 + i * 12], [308, 520 + i * 12]], 1.8, INK, 0.5); }
      blob(ctx, r, 188, 548, 13, 13, FLESH, 5); blob(ctx, r, 324, 548, 13, 13, FLESH, 5);
      clouds(ctx, r, 664);
    });
  }

  // Le Greffier : il tient le registre du Paradis et raye les noms.
  function clerk(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, arm = 0.05 * osc(P, 2) * live * (1 - P.act) - 0.55 * P.an + 0.5 * P.st, GREY = '#45424d';
    card(ctx, 191, 'IV', 'LE GREFFIER', '#f1e7cf', r => {
      fan(ctx, r, 206, 400, 160, 222, 4, 120, 168, 25, [CREAM], 5);
      fan(ctx, r, 306, 400, 20, -42, 4, 120, 168, 25, [CREAM], 5);
      // auréole carrée, robe, tête à un œil
      shape(ctx, r, [[200, 208], [312, 208], [312, 320], [200, 320]], YELLOW, 6);
      shape(ctx, r, [[214, 336], [298, 336], [330, 470], [182, 470]], GREY, 7);
      shape(ctx, r, [[228, 332], [284, 332], [272, 372], [256, 352], [240, 372]], CREAM, 5);
      blob(ctx, r, 256, 280, 40, 52, CREAM, 6);
      almond(ctx, r, 256, 272, 24, 14, P.act > 0.5 ? RED : BLUE, 0, P.act > 0.5, blink(P, 5));
      ring(ctx, r, 256, 272, 32, 24, 27, 19, YELLOW, 3); line(ctx, r, [[288, 276], [300, 320], [292, 352]], 2, INK, 1);
      line(ctx, r, [[244, 310], [268, 310]], 3.5, INK, 1);
      // pupitre et registre qui déroule
      shape(ctx, r, [[146, 474], [366, 474], [366, 660], [146, 660]], YELLOW, 7);
      shape(ctx, r, [[166, 494], [346, 494], [346, 660], [166, 660]], null, 3);
      hatch(ctx, r, 174, 520, 174, 640, 8, 20, 0);
      shape(ctx, r, [[130, 450], [382, 450], [382, 476], [130, 476]], RED, 6);
      shape(ctx, r, [[210, 440], [302, 440], [302, 632], [210, 632]], CREAM, 5);
      blob(ctx, r, 256, 636, 50, 13, CREAM, 5); blob(ctx, r, 210, 636, 6, 9, INK, 0);
      const struck = 2 + Math.round(3 * P.act);
      for (let i = 0; i < 9; i++) { const y = 462 + i * 18, w = 50 + ((i * 37) % 24); line(ctx, r, [[222, y], [222 + w, y]], 2.2, INK, 0.8); if (i < struck) line(ctx, r, [[216, y + 2], [228 + w, y - 2]], 3.5, RED, 1); }
      if (P.act > 0.2) line(ctx, r, [[204, 470], [308, 606]], 7, RED, 2);
      blob(ctx, r, 222, 444, 14, 12, FLESH, 5);
      shape(ctx, r, [[340, 424], [366, 424], [370, 450], [336, 450]], INK, 3);
      // le bras et la plume
      grp(ctx, 306, 372, arm, 0, 0, 1, 1, () => {
        limb(ctx, r, [[304, 372], [338, 410], [322, 452]], 20, GREY);
        feather(ctx, r, 318, 452, -1.05, 150, 19, RED, 5);
        line(ctx, r, [[318, 452], [300, 482]], 4, INK, 0);
        blob(ctx, r, 320, 452, 14, 14, FLESH, 5);
      });
      clouds(ctx, r, 672);
    });
  }

  // La Voix sans Bouche : une robe vide, des rubans de paroles, et un œil qui n'est pas à elle.
  function voice(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, bob = 7 * osc(P, 1) * live - 10 * P.an, GREY = '#45424d', ext = 0.55 + 0.45 * P.act + 0.1 * P.an;
    card(ctx, 199, 'XVII', 'LA VOIX', '#f1e7cf', r => {
      rays(ctx, r, 256, 290, 120, 176 + 20 * P.act, 204 + 28 * P.act, 18, CREAM, P.act > 0.5 ? RED : YELLOW, 2.5);
      ctx.save(); ctx.translate(0, bob);
      ring(ctx, r, 256, 262, 112, 112, 92, 92, YELLOW, 6);
      // manches vides
      shape(ctx, r, [[178, 356], [118, 470], [150, 500], [204, 420]], GREY, 6); blob(ctx, r, 134, 486, 20, 11, INK, 0);
      shape(ctx, r, [[334, 356], [394, 470], [362, 500], [308, 420]], GREY, 6); blob(ctx, r, 378, 486, 20, 11, INK, 0);
      // robe qui flotte, sans pieds
      const hw = 5 * osc(P, 1, 1) * live;
      shape(ctx, r, [[256, 168], [326, 226], [342, 330], [384, 556], [350, 604 + hw], [320, 566], [290, 616 - hw], [256, 574], [222, 616 + hw], [192, 566], [162, 604 - hw], [128, 556], [170, 330], [186, 226]], GREY, 7);
      hatch(ctx, r, 180, 400, 150, 540, 9, 30, 1.3); hatch(ctx, r, 332, 400, 362, 540, 9, 30, 1.8);
      blob(ctx, r, 256, 288, 56, 74, INK, 0);
      // les rubans sortent là où il devrait y avoir une bouche
      const rib = (dir, len, ph) => { const pts = []; const n = Math.max(3, Math.round(9 * len)); for (let i = 0; i <= n; i++) { const u = i / 9; pts.push([256 + dir * (20 + 190 * u - 60 * u * u), 322 + 150 * u * (1 - u * 1.25) * 1.2 - 190 * u * u + 12 * osc(P, 1, u * 7 + ph) * live * u]); } ribbon(ctx, r, pts, 15, CREAM); };
      rib(-1, ext, 0); rib(1, ext, 2);
      if (P.act > 0.2) { const pts = []; for (let i = 0; i <= 7; i++) { const u = i / 7; pts.push([256 + 26 * Math.sin(u * 6 + P.t * 3), 330 + 230 * u * P.act]); } ribbon(ctx, r, pts, 15, CREAM); }
      // l'œil
      almond(ctx, r, 256, 268, 30 + 8 * P.act, 18 + 4 * P.act, RED, 0, 1, P.act > 0.3 ? 1.25 : (blink(P, 9) ? 0.2 + 0.25 * P.an : 0));
      ctx.restore();
      clouds(ctx, r, 664);
    });
  }

  // ---------- Les anges des six cieux (bestiaire du 7 décembre, deuxième série) ----------
  function delta(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, bob = 8 * osc(P, 1) * live - 14 * P.an + 10 * P.st, tilt = 0.04 * osc(P, 1, 0.7) * live, sway = 10 * osc(P, 1, 1.9) * live;
    card(ctx, 211, 'XIX', 'LE DELTA', '#f1e7cf', r => {
      rays(ctx, r, 256, 340 + bob, 150, 200 + 16 * P.act, 232 + 26 * P.act, 24, CREAM, P.act > 0.5 ? RED : YELLOW, 2.5);
      if (P.act > 0.2) { ctx.save(); ctx.globalAlpha = 0.55 * P.act; shape(ctx, r, [[232, 440 + bob], [280, 440 + bob], [350, 700], [162, 700]], RED, 0); ctx.restore(); }
      grp(ctx, 256, 340, tilt, 0, bob, 1, 1, () => {
        fan(ctx, r, 190, 372, 150, 215, 4, 104, 150, 24, [CREAM], 5);
        fan(ctx, r, 322, 372, 30, -35, 4, 104, 150, 24, [CREAM], 5);
        shape(ctx, r, [[256, 186], [400, 440], [112, 440]], YELLOW, 8);
        shape(ctx, r, [[256, 236], [356, 414], [156, 414]], null, 3);
        almond(ctx, r, 256, 356, 60 + 6 * P.act, 33 + 5 * P.act, P.act > 0.5 ? RED : BLUE, 0, 1, blink(P, 3));
        // fil à plomb
        line(ctx, r, [[256, 440], [256 + sway, 540]], 3, INK, 0.5);
        shape(ctx, r, [[244 + sway, 540], [268 + sway, 540], [256 + sway, 576]], RED, 4);
      });
      clouds(ctx, r, 664);
    });
  }

  function hanged(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sway = 0.07 * osc(P, 1) * live - 0.2 * P.an + 0.28 * P.st;
    card(ctx, 223, 'XII', 'LE PENDU', '#f1e7cf', r => {
      [84, 400].forEach(x => { shape(ctx, r, [[x, 120], [x + 28, 120], [x + 28, 700], [x, 700]], YELLOW, 6); for (let k = 0; k < 4; k++) blob(ctx, r, x + (x < 200 ? 30 : -2), 220 + k * 110, 9, 9, RED, 3); });
      shape(ctx, r, [[66, 132], [446, 132], [446, 160], [66, 160]], YELLOW, 6);
      grp(ctx, 256, 160, sway, 0, 0, 1, 1, () => {
        line(ctx, r, [[256, 160], [256, 216]], 4, INK, 0.5);
        fan(ctx, r, 210, 430, 100, 150, 4, 110, 150, 24, [CREAM], 5);
        fan(ctx, r, 302, 430, 80, 30, 4, 110, 150, 24, [CREAM], 5);
        limb(ctx, r, [[256, 216], [256, 304]], 18, BLUE);
        limb(ctx, r, [[272, 304], [318, 264], [264, 246]], 16, RED);
        blob(ctx, r, 256, 212, 15, 10, FLESH, 4); blob(ctx, r, 262, 244, 13, 9, FLESH, 4);
        shape(ctx, r, [[226, 294], [290, 294], [332, 474], [180, 474]], BLUE, 7);
        hatch(ctx, r, 216, 340, 196, 450, 6, 24, 1.3);
        limb(ctx, r, [[202, 452], [174, 540], [188, 596]], 16, BLUE); blob(ctx, r, 190, 604, 13, 12, FLESH, 5);
        limb(ctx, r, [[310, 452], [338, 540], [324, 596]], 16, BLUE); blob(ctx, r, 322, 604, 13, 12, FLESH, 5);
        blob(ctx, r, 256, 514, 42, 48, CREAM, 6);
        almond(ctx, r, 256, 522, 26, 15, P.act > 0.5 ? RED : BLUE, Math.PI, 1, blink(P, 4));
        line(ctx, r, [[244, 486], [268, 486]], 3.5, INK, 1);
        ring(ctx, r, 256, 588 + 8 * P.act, 46, 14, 34, 8, YELLOW, 4);
        if (P.act > 0.2) for (let i = 0; i < 5; i++) blob(ctx, r, 200 + i * 28, 612 + 46 * P.act + (i % 2) * 18, 9, 9, YELLOW, 3);
      });
      clouds(ctx, r, 664);
    });
  }

  function lovers(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, lean = 6 * osc(P, 1) * live + 10 * P.an, beat = 1 + 0.08 * osc(P, 1, 1) * live + 0.3 * P.act, drop = 12 * P.an * -1 + 150 * P.st + 110 * P.act;
    card(ctx, 229, 'VI', 'L\'AMOUREUX', '#f1e7cf', r => {
      rays(ctx, r, 256, 166, 30, 54, 66, 14, YELLOW, RED, 2); blob(ctx, r, 256, 166, 30, 30, YELLOW, 5); almond(ctx, r, 256, 166, 16, 9, BLUE, 0, 0, blink(P, 1));
      fan(ctx, r, 172, 410, 160, 220, 4, 104, 146, 24, [CREAM], 5);
      fan(ctx, r, 340, 410, 20, -40, 4, 104, 146, 24, [CREAM], 5);
      shape(ctx, r, [[176, 424], [256, 412], [256, 700], [124, 700]], RED, 7);
      shape(ctx, r, [[256, 412], [336, 424], [388, 700], [256, 700]], BLUE, 7);
      for (let y = 430; y < 660; y += 26) line(ctx, r, [[247, y], [265, y + 8]], 3, INK, 0.5);
      ring(ctx, r, 256, 288, 100, 22, 84, 12, YELLOW, 4);
      blob(ctx, r, 208 + lean * 0.5, 356, 46, 54, CREAM, 6); blob(ctx, r, 304 - lean * 0.5, 356, 46, 54, CREAM, 6);
      almond(ctx, r, 186 + lean * 0.5, 350, 15, 9, BLUE, 0, 0, 0.1); almond(ctx, r, 326 - lean * 0.5, 350, 15, 9, BLUE, 0, 0, 0.1);
      line(ctx, r, [[190 + lean * 0.5, 382], [208 + lean * 0.5, 386]], 3, INK, 1); line(ctx, r, [[322 - lean * 0.5, 382], [304 - lean * 0.5, 386]], 3, INK, 1);
      // l'œil qu'ils partagent
      almond(ctx, r, 256, 354, 32, 19, RED, Math.PI / 2, 1, P.act > 0.3 ? 1.25 : blink(P, 6));
      // le cœur qu'ils tiennent à deux
      { const hs = 34 * beat, cy = 530; shape(ctx, r, [[256, cy + hs], [256 - hs * 1.1, cy - hs * 0.1], [256 - hs * 0.9, cy - hs * 0.8], [256 - hs * 0.35, cy - hs], [256, cy - hs * 0.5], [256 + hs * 0.35, cy - hs], [256 + hs * 0.9, cy - hs * 0.8], [256 + hs * 1.1, cy - hs * 0.1]], RED, 6); }
      blob(ctx, r, 218, 552, 16, 13, FLESH, 5); blob(ctx, r, 294, 552, 16, 13, FLESH, 5);
      // la flèche du petit soleil
      line(ctx, r, [[256, 204 + drop], [256, 262 + drop]], 4, INK, 0.5); shape(ctx, r, [[245, 262 + drop], [267, 262 + drop], [256, 286 + drop]], RED, 4);
      line(ctx, r, [[248, 208 + drop], [256, 220 + drop], [264, 208 + drop]], 3, INK, 0.5);
      clouds(ctx, r, 664);
    });
  }

  function popess(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, open = 0.12 * osc(P, 1) * live + 0.5 * P.an + 0.9 * P.act;
    card(ctx, 233, 'II', 'LA PAPESSE', '#f1e7cf', r => {
      [92, 390].forEach(x => { shape(ctx, r, [[x, 196], [x + 30, 196], [x + 30, 700], [x, 700]], BLUE, 6); shape(ctx, r, [[x - 8, 172], [x + 38, 172], [x + 38, 198], [x - 8, 198]], YELLOW, 5); });
      shape(ctx, r, [[122, 204], [390, 204], [390, 330], [256, 296], [122, 330]], CREAM, 5); hatch(ctx, r, 140, 232, 372, 232, 12, 34, 1.57);
      shape(ctx, r, [[196, 388], [316, 388], [376, 700], [136, 700]], RED, 7);
      shape(ctx, r, [[228, 388], [284, 388], [300, 700], [212, 700]], BLUE, 5);
      shape(ctx, r, [[214, 306], [298, 306], [290, 266], [222, 266]], YELLOW, 6);
      shape(ctx, r, [[226, 266], [286, 266], [278, 232], [234, 232]], YELLOW, 6);
      shape(ctx, r, [[238, 232], [274, 232], [256, 194]], YELLOW, 6); blob(ctx, r, 256, 190, 7, 7, RED, 3);
      blob(ctx, r, 256, 346, 44, 50, CREAM, 6);
      // le livre ouvert devant le visage : ce sont les pages qui regardent
      const lift = 22 * open, eyeOpen = P.act > 0.3 ? 1.25 : (0.1 + 0.5 * P.an);
      [-1, 1].forEach(sg => {
        shape(ctx, r, [[256, 336], [256 + sg * 92, 324 - lift], [256 + sg * 92, 422 - lift], [256, 434]], CREAM, 6);
        almond(ctx, r, 256 + sg * 48, 358 - lift * 0.5, 20, 12, RED, sg * -0.1, 1, eyeOpen);
        for (let k = 0; k < 3; k++) line(ctx, r, [[256 + sg * 16, 390 + k * 12 - lift * 0.15], [256 + sg * 78, 386 + k * 12 - lift * 0.8]], 2, INK, 0.8);
        blob(ctx, r, 256 + sg * 86, 428 - lift, 15, 13, FLESH, 5);
      });
      line(ctx, r, [[256, 336], [256, 434]], 4, INK, 0.5);
      if (P.act > 0.2) grp(ctx, 330, 250, 0.6 + P.t * 2, 60 * P.act, -40 * P.act, 1, 1, () => { shape(ctx, r, [[306, 232], [354, 232], [354, 268], [306, 268]], CREAM, 4); almond(ctx, r, 330, 250, 14, 8, RED, 0, 1, 1.2); });
      clouds(ctx, r, 664);
    });
  }

  function supper(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, GREY = '#45424d', rise = 14 * P.an + 30 * P.act;
    card(ctx, 239, ' ', 'LA TABLÉE', '#f1e7cf', r => {
      [[146, 0], [256, 1], [366, 2]].forEach(a => { const x = a[0], i = a[1], up = i === 1 ? 26 : 0, b = 5 * osc(P, 1, i * 2) * live;
        ring(ctx, r, x, 196 + b - up, 36, 10, 26, 5, YELLOW, 3);
        shape(ctx, r, [[x, 214 + b - up], [x + 62, 304 + b], [x + 72, 480], [x - 72, 480], [x - 62, 304 + b]], GREY, 7);
        blob(ctx, r, x, 322 + b - up * 0.5, 34, 44, INK, 0);
        almond(ctx, r, x, 316 + b - up * 0.5, 21, 12, RED, 0, 1, P.act > 0.3 ? 1.25 : blink(P, 2 + i * 3)); });
      shape(ctx, r, [[66, 452], [446, 452], [446, 488], [66, 488]], YELLOW, 7);
      shape(ctx, r, [[84, 488], [428, 488], [412, 626], [100, 626]], CREAM, 6);
      hatch(ctx, r, 110, 506, 404, 506, 15, 96, 1.57);
      // la coupe, le pain rompu
      shape(ctx, r, [[322, 396], [362, 396], [352, 430], [332, 430]], RED, 5); line(ctx, r, [[342, 430], [342, 448]], 5, INK, 0.5); blob(ctx, r, 342, 450, 16, 5, RED, 4);
      const gap = 26 * P.act;
      shape(ctx, r, [[176 - gap, 446 - rise], [182 - gap, 418 - rise], [222 - gap, 410 - rise], [228 - gap, 446 - rise]], YELLOW, 6);
      shape(ctx, r, [[232 + gap, 446 - rise], [238 + gap, 410 - rise], [278 + gap, 418 - rise], [284 + gap, 446 - rise]], YELLOW, 6);
      blob(ctx, r, 180 - gap, 448 - rise, 15, 12, FLESH, 5); blob(ctx, r, 280 + gap, 448 - rise, 15, 12, FLESH, 5);
      blob(ctx, r, 120, 454, 15, 11, FLESH, 5); blob(ctx, r, 398, 454, 15, 11, FLESH, 5);
      // la chaise vide, de dos : la vôtre
      shape(ctx, r, [[200, 560], [312, 560], [312, 700], [200, 700]], BLUE, 7);
      shape(ctx, r, [[218, 578], [294, 578], [294, 700], [218, 700]], null, 3);
      for (let k = 0; k < 3; k++) line(ctx, r, [[232 + k * 24, 584], [232 + k * 24, 690]], 3, INK, 0.6);
      blob(ctx, r, 200, 556, 9, 9, YELLOW, 3); blob(ctx, r, 312, 556, 9, 9, YELLOW, 3);
    });
  }

  function moon(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, bob = 6 * osc(P, 1) * live - 12 * P.an, cy = 304 + bob;
    card(ctx, 241, 'XVIII', 'LA LUNE', '#f1e7cf', r => {
      rays(ctx, r, 256, cy, 132, 172 + 14 * P.act, 204 + 24 * P.act, 22, CREAM, P.act > 0.5 ? RED : YELLOW, 2.5);
      blob(ctx, r, 256, cy, 126, 126, BLUE, 7);
      [[306, cy - 54], [340, cy + 18], [298, cy + 72]].forEach((s, i) => { rays(ctx, r, s[0], s[1], 4, 12, 9, 8, CREAM, CREAM, 1.5); });
      // le croissant et son profil
      { const outer = ellipsePts(256, cy, 126, 126, 22, Math.PI / 2, Math.PI * 1.5), inner = ellipsePts(316, cy, 104, 126, 22, Math.PI / 2, Math.PI * 1.5).reverse();
        outer.push([256, cy - 126]); shape(ctx, r, outer.concat([[316, cy - 126]], inner, [[316, cy + 126]]), YELLOW, 7); }
      shape(ctx, r, [[212, cy - 6], [190, cy + 22], [214, cy + 26]], YELLOW, 5);
      almond(ctx, r, 180, cy - 26, 24, 14, RED, 0.15, 1, P.act > 0.3 ? 1.25 : 0.1 + 0.5 * P.an);
      line(ctx, r, [[178, cy + 52], [204, cy + 58]], 3.5, INK, 1);
      // ce qui en tombe
      // une chute par boucle pour chacune : elle naît toute petite sous la lune et fond avant d'arriver en bas (ni apparition ni disparition d'un coup)
      for (let i = 0; i < 7; i++) { const x = 118 + i * 46, ph = live ? ((P.t + i * 0.37) % 1) : ((i * 0.37) % 1), y = 458 + 170 * ph, k = Math.min(1, ph / 0.18, (1 - ph) / 0.18);
        const dr = rr => shape(ctx, rr, [[x, y - 15 * k], [x + 8 * k, y + 3 * k], [x, y + 12 * k], [x - 8 * k, y + 3 * k]], P.act > 0.5 ? RED : (i % 2 ? YELLOW : BLUE), 3 * Math.min(1, k * 2));
        if (k > 0.04) dr(r); else closedLike(ctx, r, dr, () => {}); }   // une goutte trop petite pour se voir use quand même son hasard
      // les deux tours
      [80, 372].forEach(x => { shape(ctx, r, [[x, 566], [x + 60, 566], [x + 60, 700], [x, 700]], CREAM, 6);
        shape(ctx, r, [[x - 6, 544], [x + 10, 544], [x + 10, 556], [x + 22, 556], [x + 22, 544], [x + 38, 544], [x + 38, 556], [x + 50, 556], [x + 50, 544], [x + 66, 544], [x + 66, 568], [x - 6, 568]], YELLOW, 5);
        blob(ctx, r, x + 30, 610, 9, 14, INK, 0); });
      clouds(ctx, r, 664);
    });
  }

  function justice(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, tip = 0.06 * osc(P, 1) * live + 0.3 * P.an - 0.45 * P.act, sw = -0.35 * P.an + 0.8 * P.st + 0.25 * P.act;
    card(ctx, 251, 'VIII', 'LA JUSTICE', '#f1e7cf', r => {
      shape(ctx, r, [[150, 214], [362, 214], [362, 700], [150, 700]], YELLOW, 7); shape(ctx, r, [[170, 234], [342, 234], [342, 700], [170, 700]], null, 3);
      blob(ctx, r, 150, 212, 12, 12, RED, 4); blob(ctx, r, 362, 212, 12, 12, RED, 4);
      fan(ctx, r, 196, 384, 165, 225, 3, 104, 136, 24, [CREAM], 5); fan(ctx, r, 316, 384, 15, -45, 3, 104, 136, 24, [CREAM], 5);
      shape(ctx, r, [[206, 376], [306, 376], [358, 700], [154, 700]], RED, 7);
      shape(ctx, r, [[236, 376], [276, 376], [290, 700], [222, 700]], CREAM, 5);
      blob(ctx, r, 256, 322, 42, 50, CREAM, 6);
      shape(ctx, r, [[218, 280], [294, 280], [300, 244], [276, 262], [256, 236], [236, 262], [212, 244]], YELLOW, 6);
      // le bandeau : elle ne regarde pas, elle sait
      shape(ctx, r, [[210, 302], [302, 302], [302, 328], [210, 328]], RED, 5);
      line(ctx, r, [[302, 314], [330, 334], [322, 362]], 6, RED, 1);
      line(ctx, r, [[244, 350], [268, 350]], 3.5, INK, 1);
      if (P.act > 0.3) almond(ctx, r, 256, 315, 27, 15, RED, 0, 1, 1.25);
      // la balance : un œil d'un côté, une plume de l'autre
      limb(ctx, r, [[216, 396], [178, 384], [150, 404]], 16, RED);
      grp(ctx, 150, 404, tip, 0, 0, 1, 1, () => {
        line(ctx, r, [[92, 404], [208, 404]], 5, INK, 0.5);
        [92, 208].forEach(x => { line(ctx, r, [[x, 404], [x - 18, 456]], 2.5, INK, 0.5); line(ctx, r, [[x, 404], [x + 18, 456]], 2.5, INK, 0.5); shape(ctx, r, [[x - 28, 456], [x + 28, 456], [x + 16, 476], [x - 16, 476]], YELLOW, 4); });
        almond(ctx, r, 92, 446, 13, 8, BLUE, 0, 0, blink(P, 2)); feather(ctx, r, 194, 452, -0.3, 30, 6, CREAM, 3);
      });
      blob(ctx, r, 150, 404, 13, 12, FLESH, 5);
      // l'épée
      limb(ctx, r, [[296, 396], [336, 404], [350, 444]], 16, RED);
      grp(ctx, 350, 440, sw, 0, 0, 1, 1, () => {
        shape(ctx, r, [[342, 204], [350, 180], [358, 204], [362, 424], [338, 424]], CREAM, 5); line(ctx, r, [[350, 214], [350, 414]], 2, INK, 0.6);
        shape(ctx, r, [[316, 424], [384, 424], [384, 440], [316, 440]], YELLOW, 5);
        shape(ctx, r, [[343, 440], [357, 440], [357, 474], [343, 474]], BLUE, 4);
      });
      blob(ctx, r, 350, 450, 13, 12, FLESH, 5);
      clouds(ctx, r, 664);
    });
  }

  // mono = true : les anges passent en noir et gris, seuls les yeux restent rouges.
  // time (secondes) : les cartes vivent (clignements, ailes) et attaquent chacune à leur tour.
  // boss = true : Melchisédech ouvre les yeux à 3,3 s et les garde ouverts (cinématique d'apparition).
  window.buildMonsterAtlas = function (mono, time, canvas, boss) {
    const list = [gabriel, wheel, seraph, cherub, melchisedech, possessed];
    const keep = [BLUE, YELLOW, FLESH];
    const atlas = canvas || document.createElement('canvas'); atlas.width = W * list.length; atlas.height = H;
    const ctx = atlas.getContext('2d');
    list.forEach((draw, i) => {
      if (mono && i < 4) { BLUE = '#45424d'; YELLOW = '#aaa391'; FLESH = '#d8cfba'; } else { BLUE = keep[0]; YELLOW = keep[1]; FLESH = keep[2]; }
      let P = Z;
      if (time !== undefined && time !== null) { let t = Math.floor(((time + 4 - i * 0.6) % 4) * 12) / 12; if (boss && i === 4) t = time < 2.4 ? 0 : Math.min(time - 2.4, 2.6); P = poseAt(t, Math.floor(time * 5)); P.t = Math.floor(time * 12) / 12 + 0.001; P.lt = t; }
      ctx.save(); ctx.translate(i * W, 0); ctx.beginPath(); ctx.rect(0, 0, W, H); ctx.clip(); draw(ctx, P); ctx.restore();
    });
    BLUE = keep[0]; YELLOW = keep[1]; FLESH = keep[2]; CUR = Z;
    return atlas;
  };

  // time (secondes) : chaque carte joue son animation, décalée comme dans la maquette des effets.
  // Sans time : cartes au repos.
  window.buildCardAtlas = function (time, canvas) {
    const atlas = canvas || document.createElement('canvas'); atlas.width = W * 4; atlas.height = H;
    const ctx = atlas.getContext('2d');
    [rat, toad, owl, snake].forEach((draw, i) => {
      let P = Z;
      if (time !== undefined && time !== null) { const t = Math.floor(((time + i * 0.35) % 4) * 12) / 12; P = poseAt(t, Math.floor(time * 5)); }
      ctx.save(); ctx.translate(i * W, 0); ctx.beginPath(); ctx.rect(0, 0, W, H); ctx.clip(); draw(ctx, P); ctx.restore();
    });
    return atlas;
  };
  // Dessine une seule carte dans une pose donnée (pour exporter des planches d'images vers Unity).
  // mode 'idle' : la carte vit sans attaquer ; mode 'attack' : tl = temps local de l'action (0 à 4 s).
  // ---------- Les anges du bestiaire (Docs/BESTIAIRE.md) : un par règle. Numéros au-delà de XXI : le Paradis a plus d'arcanes que le jeu. ----------
  const TAU2 = Math.PI * 2, GREYA = '#45424d', SKYA = '#f1e7cf';
  const lp = (P, k, ph) => (P.t ? 1 : 0) * Math.sin(P.t * TAU2 * (k || 1) + (ph || 0));
  const soil = (ctx, r, y, fill) => { shape(ctx, r, [[30, y], [482, y - 4], [482, 700], [30, 700]], fill, 5); hatch(ctx, r, 70, y + 40, 440, y + 40, 16, 14, 1.2); };
  const robeA = (ctx, r, x, y, w, h, fill, sw) => shape(ctx, r, [[x - w * 0.5, y], [x + w * 0.5, y], [x + w * 0.8 + (sw || 0), y + h], [x + w * 0.3, y + h - 14], [x, y + h + 6], [x - w * 0.3, y + h - 14], [x - w * 0.8 + (sw || 0), y + h]], fill, 7);
  function scarecrow(ctx, P) {
    P = CUR = P || Z; const sw = 8 * lp(P) - 26 * P.an + 40 * P.st, arm = 0.12 * lp(P, 1, 1) - 0.5 * P.an + 0.9 * P.st;
    card(ctx, 301, 'XXII', "L'ÉPOUVANTAIL", SKYA, r => {
      soil(ctx, r, 600, YELLOW);
      for (let i = 0; i < 9; i++) { const x = 70 + i * 46; line(ctx, r, [[x, 604], [x + 6 * lp(P, 1, i), 548]], 3, INK, 1); blob(ctx, r, x + 6 * lp(P, 1, i), 540, 5, 12, YELLOW, 2.5); }
      line(ctx, r, [[256, 660], [256, 180]], 10, INK, 1);
      grp(ctx, 256, 270, arm * 0.3, 0, 0, 1, 1, () => {
        line(ctx, r, [[110, 270], [402, 270]], 9, INK, 1);
        robeA(ctx, r, 256, 250, 120, 300, CREAM, sw);
        shape(ctx, r, [[196, 256], [104, 250], [96, 300], [190, 318]], CREAM, 6); shape(ctx, r, [[316, 256], [408, 250], [416, 300], [322, 318]], CREAM, 6);
        [[100, 276], [412, 276], [226, 552], [290, 556]].forEach((q, i) => { for (let k = -2; k <= 2; k++) line(ctx, r, [[q[0], q[1]], [q[0] + (i < 2 ? (i ? 30 : -30) : k * 9), q[1] + (i < 2 ? k * 10 : 34 + 16 * P.act)]], 3, YELLOW, 1); });
        hatch(ctx, r, 220, 330, 300, 520, 10, 26, 1.4);
        shape(ctx, r, [[216, 176], [296, 176], [304, 250], [208, 250]], YELLOW, 7);
        almond(ctx, r, 256, 212, 26, 15, P.act > 0.4 ? RED : BLUE, 0, 1, blink(P, 2)); line(ctx, r, [[230, 238], [244, 232], [256, 240], [268, 232], [282, 238]], 3, INK, 1);
        ring(ctx, r, 256, 160, 56, 14, 40, 6, YELLOW, 4);
      });
      if (P.act > 0.2) for (let i = 0; i < 10; i++) { const a = TAU2 * i / 10; line(ctx, r, [[256 + 90 * Math.cos(a), 380 + 90 * Math.sin(a)], [256 + (120 + 60 * P.act) * Math.cos(a), 380 + (120 + 60 * P.act) * Math.sin(a)]], 4, YELLOW, 1); }
    });
  }
  function reaper(ctx, P) {
    P = CUR = P || Z; const bob = 6 * lp(P), sc = -0.25 + 0.06 * lp(P, 1, 1) - 0.7 * P.an + 1.9 * P.st;
    card(ctx, 302, 'XXIII', 'LE MOISSONNEUR', SKYA, r => {
      soil(ctx, r, 610, YELLOW);
      [[90, 600], [150, 606], [400, 602]].forEach(q => { shape(ctx, r, [[q[0] - 22, q[1]], [q[0] - 6, q[1] - 70], [q[0] + 6, q[1] - 70], [q[0] + 22, q[1]]], YELLOW, 5); line(ctx, r, [[q[0] - 12, q[1] - 38], [q[0] + 12, q[1] - 38]], 3, RED, 1); });
      ctx.save(); ctx.translate(0, bob);
      fan(ctx, r, 200, 300, 160, 220, 4, 110, 170, 26, [CREAM], 5); fan(ctx, r, 312, 300, 20, -40, 4, 110, 170, 26, [CREAM], 5);
      robeA(ctx, r, 256, 250, 130, 380, GREYA, 6 * lp(P));
      shape(ctx, r, [[256, 150], [322, 230], [306, 300], [206, 300], [190, 230]], GREYA, 7); blob(ctx, r, 256, 240, 38, 46, INK, 0);
      almond(ctx, r, 256, 240, 26, 15, RED, 0, 1, blink(P, 1));
      ring(ctx, r, 256, 138, 58, 14, 42, 6, YELLOW, 4);
      ctx.restore();
      grp(ctx, 330, 380, sc, 0, bob, 1, 1, () => { line(ctx, r, [[330, 640], [330, 150]], 9, INK, 1); shape(ctx, r, [[330, 150], [210, 120], [110, 170], [220, 160], [330, 186]], CREAM, 6); blob(ctx, r, 330, 400, 22, 16, FLESH, 5); });
      if (P.st > 0.2) line(ctx, r, [[60, 520], [200, 470], [330, 470], [450, 520]], 6, RED, 3);
    });
  }
  function lockkeeper(ctx, P) {
    P = CUR = P || Z; const gap = 96 + 8 * lp(P) + 30 * P.an - 80 * P.act, bob = 5 * lp(P, 1, 1);
    card(ctx, 303, 'XXIV', "L'ÉCLUSIER", '#dfe3e6', r => {
      [-1, 1].forEach(sg => { const x = 256 + sg * gap; shape(ctx, r, [[x, 96], [x + sg * 260, 96], [x + sg * 260, 690], [x, 690]], BLUE, 7); for (let k = 0; k < 8; k++) { const y = 150 + k * 66; line(ctx, r, [[x + sg * 20, y + 6 * lp(P, 1, k)], [x + sg * 70, y - 8 + 6 * lp(P, 1, k)], [x + sg * 120, y + 6 * lp(P, 1, k)]], 3, CREAM, 1); } });
      ctx.save(); ctx.translate(0, bob);
      robeA(ctx, r, 256, 300, 80, 300, CREAM, 0);
      limb(ctx, r, [[226, 330], [256 - gap + 6, 300]], 12, CREAM); limb(ctx, r, [[286, 330], [256 + gap - 6, 300]], 12, CREAM);
      blob(ctx, r, 256 - gap + 4, 298, 14, 20, FLESH, 5); blob(ctx, r, 256 + gap - 4, 298, 14, 20, FLESH, 5);
      grp(ctx, 256, 250, 0.4 * lp(P) + 2 * P.act, 0, 0, 1, 1, () => { ring(ctx, r, 256, 250, 56, 56, 40, 40, YELLOW, 6); for (let i = 0; i < 4; i++) { const a = TAU2 * i / 4; line(ctx, r, [[256 + 40 * Math.cos(a), 250 + 40 * Math.sin(a)], [256 - 40 * Math.cos(a), 250 - 40 * Math.sin(a)]], 5, INK, 1); } });
      almond(ctx, r, 256, 250, 20, 12, P.act > 0.4 ? RED : BLUE, 0, 1, blink(P, 4));
      ctx.restore();
      shape(ctx, r, [[206, 620], [306, 620], [300, 660], [212, 660]], CREAM, 5); blob(ctx, r, 256, 640, 16, 12, RED, 4);
    });
  }
  function lamp(ctx, P) {
    P = CUR = P || Z; const tilt = 0.1 * lp(P) - 0.2 * P.an + 0.3 * P.st, w = 60 + 90 * P.act;
    card(ctx, 304, 'XXV', 'LE LUMINAIRE', '#dcdde6', r => {
      soil(ctx, r, 620, CREAM);
      [[90, 150], [420, 190], [130, 300]].forEach((q, i) => { line(ctx, r, [[q[0], 96], [q[0], q[1] - 16]], 2, INK, 1); rays(ctx, r, q[0], q[1], 6, 18, 12, 8, YELLOW, YELLOW, 2); });
      line(ctx, r, [[256, 430], [190, 660]], 8, INK, 1); line(ctx, r, [[256, 430], [322, 660]], 8, INK, 1); line(ctx, r, [[256, 430], [256, 650]], 8, INK, 1);
      grp(ctx, 256, 330, tilt, 0, 0, 1, 1, () => {
        fan(ctx, r, 196, 330, 170, 230, 3, 90, 130, 22, [CREAM], 5); fan(ctx, r, 316, 330, 10, -50, 3, 90, 130, 22, [CREAM], 5);
        ctx.save(); ctx.globalAlpha = 0.3 + 0.3 * P.act; shape(ctx, r, [[210, 400], [302, 400], [256 + w + 80, 700], [256 - w - 80, 700]], P.act > 0.4 ? RED : YELLOW, 0); ctx.restore();
        shape(ctx, r, [[180, 250], [332, 250], [316, 410], [196, 410]], GREYA, 8); shape(ctx, r, [[166, 232], [346, 232], [332, 250], [180, 250]], INK, 4);
        blob(ctx, r, 256, 336, 54, 54, YELLOW, 6); almond(ctx, r, 256, 336, 40, 24, P.act > 0.4 ? RED : BLUE, 0, 0, blink(P, 5));
      });
    });
  }
  function gardener(ctx, P) {
    P = CUR = P || Z; const op = 0.34 + 0.06 * lp(P) + 0.3 * P.an - 0.6 * P.st, bob = 6 * lp(P, 1, 2);
    card(ctx, 305, 'XXVI', 'LE JARDINIER', SKYA, r => {
      soil(ctx, r, 600, GREEN);
      shape(ctx, r, [[40, 600], [40, 500], [472, 500], [472, 600]], GREEN, 6); hatch(ctx, r, 60, 520, 450, 520, 22, 40, 1.5);
      ctx.save(); ctx.translate(0, bob);
      [op, -op].forEach(a => grp(ctx, 256, 420, a, 0, 0, 1, 1, () => shape(ctx, r, [[246, 420], [236, 190], [256, 140], [276, 190], [266, 420]], CREAM, 6)));
      [-1, 1].forEach(sg => { grp(ctx, 256, 420, -sg * op, 0, 0, 1, 1, () => ring(ctx, r, 256 + sg * 4, 500, 30, 50, 18, 36, RED, 6)); });
      fan(ctx, r, 214, 410, 160, 215, 3, 70, 110, 20, [CREAM], 5); fan(ctx, r, 298, 410, 20, -35, 3, 70, 110, 20, [CREAM], 5);
      blob(ctx, r, 256, 410, 50, 46, FLESH, 7); eye(ctx, r, 238, 404, 9, BLUE); eye(ctx, r, 274, 404, 9, BLUE);
      line(ctx, r, [[240, 430], [256, 436], [272, 430]], 3, INK, 1);
      ring(ctx, r, 256, 354, 44, 11, 32, 5, YELLOW, 4);
      ctx.restore();
      if (P.st > 0.2) for (let i = 0; i < 6; i++) shape(ctx, r, [[120 + i * 50, 470 - 30 * P.act], [132 + i * 50, 478 - 30 * P.act], [120 + i * 50, 488 - 30 * P.act], [110 + i * 50, 478 - 30 * P.act]], GREEN, 3);
    });
  }
  function rehanger(ctx, P) {
    P = CUR = P || Z; const bob = 5 * lp(P), reach = 14 * lp(P, 1, 1) - 30 * P.an + 60 * P.act;
    card(ctx, 306, 'XXVII', 'LE RACCROCHEUR', SKYA, r => {
      soil(ctx, r, 610, GREEN);
      shape(ctx, r, [[400, 660], [408, 300], [432, 300], [440, 660]], CREAM, 6); blob(ctx, r, 380, 240, 110, 90, CREAM, 7); hatch(ctx, r, 310, 220, 440, 240, 8, 30, 1.2);
      [[330, 300], [420, 320]].forEach((q, i) => { line(ctx, r, [[q[0], q[1] - 30], [q[0], q[1]]], 2, RED, 1); blob(ctx, r, q[0], q[1] + 12 + 3 * lp(P, 1, i), 13, 13, RED, 4); });
      line(ctx, r, [[120, 660], [190, 250]], 7, INK, 1); line(ctx, r, [[200, 660], [230, 250]], 7, INK, 1); for (let k = 0; k < 6; k++) line(ctx, r, [[130 + k * 11, 600 - k * 62], [204 + k * 5, 600 - k * 62]], 5, INK, 1);
      ctx.save(); ctx.translate(0, bob);
      fan(ctx, r, 170, 330, 170, 230, 3, 80, 120, 20, [CREAM], 5);
      robeA(ctx, r, 200, 300, 80, 230, CREAM, 0);
      blob(ctx, r, 200, 270, 34, 38, CREAM, 7); almond(ctx, r, 200, 270, 22, 13, BLUE, 0, 1, blink(P, 6)); ring(ctx, r, 200, 222, 44, 11, 32, 5, YELLOW, 4);
      limb(ctx, r, [[226, 320], [290, 300 - reach * 0.5], [300, 250 - reach]], 11, CREAM); blob(ctx, r, 300, 244 - reach, 13, 15, FLESH, 5);
      line(ctx, r, [[300, 258 - reach], [300, 300 - reach]], 2, RED, 1);
      if (P.an + P.act > 0.2) robeA(ctx, r, 300, 300 - reach, 34, 70, GREYA, 0); else blob(ctx, r, 300, 312 - reach, 13, 13, RED, 4);
      ctx.restore();
    });
  }
  function stake(ctx, P) {
    P = CUR = P || Z; const tilt = 0.05 * lp(P) - 0.2 * P.an + 0.35 * P.st, flip = P.act > 0.4;
    card(ctx, 307, 'XXVIII', 'LE PIQUET', SKYA, r => {
      soil(ctx, r, 610, GREEN);
      [[100, 600, 0.5], [420, 604, 0.5]].forEach(q => { line(ctx, r, [[q[0], q[1]], [q[0], q[1] - 70]], 5, INK, 1); shape(ctx, r, [[q[0] - 34, q[1] - 100], [q[0] + 34, q[1] - 100], [q[0] + 34, q[1] - 66], [q[0] - 34, q[1] - 66]], CREAM, 4); line(ctx, r, [[q[0] - 20, q[1] - 82], [q[0] + 20, q[1] - 84]], 3, GREYA, 2); });
      grp(ctx, 256, 640, tilt, 0, 0, 1, 1, () => {
        line(ctx, r, [[256, 660], [256, 380]], 12, INK, 1);
        fan(ctx, r, 190, 300, 170, 220, 3, 70, 100, 18, [CREAM], 5); fan(ctx, r, 322, 300, 10, -40, 3, 70, 100, 18, [CREAM], 5);
        shape(ctx, r, [[120, 220], [392, 220], [392, 390], [120, 390]], flip ? RED : CREAM, 8);
        almond(ctx, r, 256, 270, 34, 19, flip ? YELLOW : BLUE, 0, 1, blink(P, 7));
        ctx.fillStyle = INK; ctx.font = 'bold 34px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(flip ? 'PARADE' : 'ATTAQUE', 256, 340);
        line(ctx, r, [[150, 366], [360, 360]], 3, GREYA, 3); line(ctx, r, [[156, 372], [352, 368]], 3, GREYA, 3);
        ring(ctx, r, 256, 200, 50, 12, 36, 5, YELLOW, 4);
      });
    });
  }
  function mirror(ctx, P) {
    P = CUR = P || Z; const late = 10 * lp(P, 1, -1), now = 10 * lp(P), up = 40 * P.an - 120 * P.act;
    card(ctx, 308, 'XXIX', 'LE REFLET', '#dfe3e6', r => {
      shape(ctx, r, [[30, 330], [482, 326], [482, 700], [30, 700]], '#c9d2dc', 5);
      for (let k = 0; k < 5; k++) line(ctx, r, [[60 + k * 80 + 20 * lp(P, 1, k), 380 + k * 60], [130 + k * 80 + 20 * lp(P, 1, k), 380 + k * 60]], 3, CREAM, 1);
      // le petit, au-dessus : une bête debout sur le verre
      ctx.save(); ctx.translate(now, 0); blob(ctx, r, 256, 290, 22, 30, INK, 0); blob(ctx, r, 256, 250, 16, 15, INK, 0); shape(ctx, r, [[244, 240], [240, 222], [252, 236]], INK, 0); shape(ctx, r, [[268, 240], [272, 222], [260, 236]], INK, 0); ctx.restore();
      // le grand, en dessous : tête en bas, debout, en retard d'un geste
      ctx.save(); ctx.translate(late, up * 0.3);
      shape(ctx, r, [[206, 332], [306, 332], [340, 560], [172, 560]], CREAM, 7); hatch(ctx, r, 210, 380, 190, 540, 9, 30, 1.4);
      limb(ctx, r, [[212, 370], [150, 470 + up], [130, 520 + up * 1.4]], 12, CREAM); limb(ctx, r, [[300, 370], [362, 470 + up], [382, 520 + up * 1.4]], 12, CREAM);
      blob(ctx, r, 128, 530 + up * 1.4, 15, 18, FLESH, 5); blob(ctx, r, 384, 530 + up * 1.4, 15, 18, FLESH, 5);
      blob(ctx, r, 256, 606, 48, 52, CREAM, 7); almond(ctx, r, 256, 606, 32, 18, P.act > 0.4 ? RED : BLUE, Math.PI, 1, blink(P, 8));
      ring(ctx, r, 256, 668, 50, 11, 36, 5, YELLOW, 4);
      ctx.restore();
      if (P.act > 0.3) for (let i = 0; i < 7; i++) { const a = TAU2 * i / 7; line(ctx, r, [[256, 330], [256 + 150 * Math.cos(a) * P.act, 330 + 40 * Math.sin(a) * P.act]], 3, INK, 4); }
    });
  }
  function harp(ctx, P) {
    P = CUR = P || Z; const tilt = 0.04 * lp(P) - 0.1 * P.an + 0.12 * P.st, vib = P.act;
    card(ctx, 309, 'XXX', 'LA HARPE', '#dfe3e6', r => {
      shape(ctx, r, [[30, 600], [482, 596], [482, 700], [30, 700]], '#c9d2dc', 5);
      grp(ctx, 256, 600, tilt, 0, 0, 1, 1, () => {
        fan(ctx, r, 170, 330, 170, 230, 4, 90, 140, 22, [CREAM], 5);
        shape(ctx, r, [[150, 610], [158, 170], [190, 170], [186, 610]], CREAM, 7);
        const neck = []; for (let j = 0; j <= 8; j++) { const u = j / 8; neck.push([186 + 200 * Math.sin(u * Math.PI * 0.6), 176 + 250 * u * u]); }
        line(ctx, r, neck, 14, INK, 1); line(ctx, r, neck, 7, YELLOW, 1); line(ctx, r, [neck[8], [186, 596]], 12, INK, 1); line(ctx, r, [neck[8], [186, 596]], 6, YELLOW, 1);
        // les cordes manquent : on ne voit que leurs trous, et, quand elle joue, leur tremblement
        for (let k = 0; k < 6; k++) { const x = 214 + k * 26; blob(ctx, r, x, 210 + k * 22, 4, 4, INK, 0); const st = rr => line(ctx, rr, [[x, 214 + k * 22], [x + 8 * osc(P, 6, k), 380], [x - 20 + k * 2, 560 - k * 8]], 2, vib > 0.15 ? RED : GREYA, 2);
          if (vib > 0.15 || lp(P, 1, k) > 0.85) st(r); else closedLike(ctx, r, st, () => {}); }   // corde cachée : elle use quand même son hasard
        almond(ctx, r, 170, 300, 13, 22, P.act > 0.4 ? RED : BLUE, Math.PI / 2, 1, blink(P, 9));
        blob(ctx, r, 172, 160, 16, 16, YELLOW, 5); ring(ctx, r, 172, 130, 40, 10, 28, 4, YELLOW, 4);
      });
      [[360, 640], [410, 650]].forEach(q => { blob(ctx, r, q[0], q[1], 22, 18, CREAM, 4); line(ctx, r, [[q[0] - 16, q[1] - 6], [q[0] + 16, q[1]]], 2, INK, 1); line(ctx, r, [[q[0] - 16, q[1] + 4], [q[0] + 14, q[1] + 8]], 2, INK, 1); });
    });
  }
  function emberA(ctx, P) {
    P = CUR = P || Z; const g = 1 + 0.08 * lp(P, 2) + 0.25 * P.an + 0.6 * P.act;
    card(ctx, 310, 'XXXI', 'LA BRAISE', '#dfe3e6', r => {
      shape(ctx, r, [[30, 560], [482, 556], [482, 700], [30, 700]], '#c9d2dc', 5);
      shape(ctx, r, [[120, 200], [392, 190], [420, 560], [96, 566]], '#e9eef2', 8); line(ctx, r, [[150, 230], [180, 520]], 3, CREAM, 2);
      for (let i = 0; i < 8; i++) { const a = TAU2 * i / 8 + 0.3, L = 70 + 90 * (P.an + P.act) + 16 * (i % 3); line(ctx, r, [[256 + 60 * Math.cos(a), 380 + 60 * Math.sin(a)], [256 + (60 + L * 0.5) * Math.cos(a) + 10, 380 + (60 + L * 0.5) * Math.sin(a) - 8], [256 + (60 + L) * Math.cos(a), 380 + (60 + L) * Math.sin(a)]], 3, INK, 3); }
      ctx.save(); ctx.globalAlpha = 0.35; blob(ctx, r, 256, 380, 110 * g, 100 * g, RED, 0); ctx.restore();
      rays(ctx, r, 256, 380, 60 * g, 84 * g, 100 * g, 14, YELLOW, RED, 2.5);
      blob(ctx, r, 256, 380, 62 * g, 56 * g, RED, 7); blob(ctx, r, 244, 366, 26 * g, 20 * g, YELLOW, 0);
      almond(ctx, r, 256, 384, 34, 19, YELLOW, 0, 1, blink(P, 10));
      if (P.act > 0.3) rays(ctx, r, 256, 380, 120, 230 * P.act, 180 * P.act, 12, RED, YELLOW, 3);
    });
  }
  function watcher(ctx, P) {
    P = CUR = P || Z; const bob = 5 * lp(P), nod = 0.14 + 0.04 * lp(P, 1, 1) + 0.2 * P.an - 0.1 * P.st;
    card(ctx, 311, 'XXXII', 'LE GUETTEUR', '#dfe3e6', r => {
      shape(ctx, r, [[30, 590], [482, 586], [482, 700], [30, 700]], '#c9d2dc', 5);
      for (let k = 0; k < 3; k++) { const x = 70 + k * 40; for (let j = 0; j < 4; j++) line(ctx, r, [[x + j * 7, 620], [x + j * 7 + 2, 656]], 3, INK, 1); line(ctx, r, [[x - 5, 650], [x + 28, 626]], 3, INK, 1); }
      line(ctx, r, [[236, 500 + bob], [226, 586]], 5, YELLOW, 1); line(ctx, r, [[276, 500 + bob], [286, 586]], 5, YELLOW, 1); [226, 286].forEach(x => line(ctx, r, [[x - 14, 590], [x, 584], [x + 14, 590]], 4, YELLOW, 1));
      grp(ctx, 256, 500, nod, 0, bob, 1, 1, () => {
        fan(ctx, r, 200, 420, 180, 235, 3, 80, 120, 20, [CREAM], 5); fan(ctx, r, 312, 420, 0, -55, 3, 80, 120, 20, [CREAM], 5);
        shape(ctx, r, [[256, 210], [396, 500], [116, 500]], CREAM, 8); shape(ctx, r, [[256, 262], [352, 474], [160, 474]], null, 3);
        almond(ctx, r, 256, 400, 54 + 8 * P.act, 30 + 6 * P.act, P.act > 0.4 ? RED : BLUE, 0, 1, P.act > 0.2 ? 1.2 : blink(P, 11));
        blob(ctx, r, 256, 412, 9, 9, INK, 0);
      });
      ctx.fillStyle = RED; ctx.font = 'italic 24px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; if (P.act > 0.4) ctx.fillText('on vous voit.', 256, 160);
    });
  }
  function teller(ctx, P) {
    P = CUR = P || Z; const shut = 150 * P.act, bob = 4 * lp(P), hand = 10 * lp(P, 1, 1) + 30 * P.an - 20 * P.st;
    card(ctx, 312, 'XXXIII', 'LE GUICHETIER', '#ece2c4', r => {
      shape(ctx, r, [[60, 150], [452, 150], [452, 690], [60, 690]], CREAM, 8);
      shape(ctx, r, [[80, 166], [432, 166], [432, 214], [80, 214]], GREYA, 4); ctx.fillStyle = CREAM; ctx.font = 'bold 26px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('GUICHET', 256, 190);
      shape(ctx, r, [[110, 240], [402, 240], [402, 520], [110, 520]], '#dfe3e6', 6);
      ctx.save(); ctx.beginPath(); ctx.rect(112, 242, 288, 276); ctx.clip();
      robeA(ctx, r, 256, 360 + bob, 110, 220, GREYA, 0); blob(ctx, r, 256, 330 + bob, 42, 46, CREAM, 7); almond(ctx, r, 256, 330 + bob, 28, 16, BLUE, 0, 1, blink(P, 12)); ring(ctx, r, 256, 276 + bob, 50, 12, 36, 5, YELLOW, 4);
      if (shut > 4) { shape(ctx, r, [[110, 240], [402, 240], [402, 240 + shut * 1.8], [110, 240 + shut * 1.8]], GREYA, 5); ctx.fillStyle = RED; ctx.font = 'bold 30px Georgia, "DejaVu Serif", serif'; ctx.fillText('IL MANQUE', 256, 232 + shut * 0.9); ctx.fillText('UNE PIÈCE', 256, 268 + shut * 0.9); }
      ctx.restore();
      line(ctx, r, [[256, 240], [256, 520]], 2, INK, 1);
      blob(ctx, r, 256, 520, 60, 14, GREYA, 5);
      blob(ctx, r, 256 + hand, 548, 26, 16, FLESH, 5); shape(ctx, r, [[200 + hand, 560], [310 + hand, 556], [316 + hand, 620], [206 + hand, 626]], CREAM, 4); for (let k = 0; k < 3; k++) line(ctx, r, [[216 + hand, 576 + k * 14], [300 + hand, 573 + k * 14]], 2, INK, 1);
      ['1', '2', '3'].forEach((t, i) => { blob(ctx, r, 150 + i * 106, 660, 18, 18, i < 2 ? YELLOW : CREAM, 4); ctx.fillStyle = INK; ctx.font = 'bold 20px Georgia, "DejaVu Serif", serif'; ctx.fillText(t, 150 + i * 106, 661); });
    });
  }
  function stamper(ctx, P) {
    P = CUR = P || Z; const y = -20 + 12 * lp(P) - 90 * P.an + 190 * P.st + 60 * P.act * (1 - P.st);
    card(ctx, 313, 'XXXIV', 'LE TAMPONNEUR', '#ece2c4', r => {
      shape(ctx, r, [[30, 600], [482, 596], [482, 700], [30, 700]], CREAM, 5);
      shape(ctx, r, [[130, 590], [390, 580], [398, 668], [136, 676]], CREAM, 5); for (let k = 0; k < 4; k++) line(ctx, r, [[156, 606 + k * 16], [370, 598 + k * 16]], 2, INK, 1);
      if (P.act > 0.3) { ctx.save(); ctx.translate(262, 630); ctx.rotate(-0.12); ctx.strokeStyle = RED; ctx.lineWidth = 5; ctx.strokeRect(-92, -26, 184, 52); ctx.fillStyle = RED; ctx.font = 'bold 40px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('REFUSÉ', 0, 2); ctx.restore(); }
      ctx.save(); ctx.translate(0, y);
      fan(ctx, r, 206, 250, 170, 225, 3, 90, 130, 22, [CREAM], 5); fan(ctx, r, 306, 250, 10, -45, 3, 90, 130, 22, [CREAM], 5);
      shape(ctx, r, [[216, 96], [296, 96], [300, 250], [212, 250]], CREAM, 7); hatch(ctx, r, 226, 120, 286, 120, 6, 100, 1.57);
      blob(ctx, r, 256, 290, 62, 52, FLESH, 7); for (let i = 0; i < 4; i++) blob(ctx, r, 212 + i * 30, 338, 15, 30, FLESH, 6); blob(ctx, r, 330, 300, 16, 34, FLESH, 6);
      almond(ctx, r, 256, 284, 26, 15, P.act > 0.4 ? RED : BLUE, 0, 1, blink(P, 13));
      shape(ctx, r, [[232, 350], [280, 350], [276, 410], [236, 410]], GREYA, 6); shape(ctx, r, [[196, 410], [316, 410], [322, 446], [190, 446]], RED, 7);
      ctx.restore();
    });
  }
  function sleeper(ctx, P) {
    P = CUR = P || Z; const open = P.act > 0.25 ? 0.4 + P.act : (P.an > 0.3 ? 0.3 : 0), br = 1 + 0.03 * lp(P, 1);
    card(ctx, 314, 'XXXV', "L'ŒIL FERMÉ", '#ece2c4', r => {
      soil(ctx, r, 620, CREAM);
      rays(ctx, r, 256, 360, 150, 190 + 30 * P.act, 214 + 40 * P.act, 20, CREAM, P.act > 0.4 ? RED : YELLOW, 2.5);
      fan(ctx, r, 150, 380, 150, 210, 4, 90, 130, 22, [CREAM], 5); fan(ctx, r, 362, 380, 30, -30, 4, 90, 130, 22, [CREAM], 5);
      grp(ctx, 256, 360, 0, 0, 0, br, br, () => {
        shape(ctx, r, [[96, 360], [170, 290], [256, 262], [342, 290], [416, 360], [342, 430], [256, 458], [170, 430]], CREAM, 9);
        if (open > 0.2) { blob(ctx, r, 256, 360, 76, 76 * Math.min(1, open), RED, 6); blob(ctx, r, 256, 360, 16, 60 * Math.min(1, open), INK, 0); }
        else { line(ctx, r, [[120, 360], [190, 392], [256, 402], [322, 392], [392, 360]], 8, INK, 1); for (let k = 0; k < 7; k++) line(ctx, r, [[150 + k * 36, 384 + 12 * Math.sin(Math.PI * k / 6)], [144 + k * 38, 414 + 14 * Math.sin(Math.PI * k / 6)]], 4, INK, 1); }
      });
      // le mouchoir : on lui a essuyé toute larme
      const sw = 6 * lp(P, 1, 1); line(ctx, r, [[90, 520], [200, 530]], 2, INK, 1); shape(ctx, r, [[112, 522], [170, 528], [176 + sw, 590], [116 + sw, 584]], CREAM, 4);
      if (!open) ['z', 'z', 'Z'].forEach((t, i) => { ctx.fillStyle = INK; ctx.font = 'bold ' + (20 + i * 8) + 'px Georgia, "DejaVu Serif", serif'; ctx.fillText(t, 380 + i * 22, 250 - i * 34 + 6 * lp(P, 1, i)); });
    });
  }
  function guest(ctx, P) {
    P = CUR = P || Z; const bob = 4 * lp(P), lean = 0.03 * lp(P, 1, 1) - 0.12 * P.an + 0.2 * P.st, cup = 10 * lp(P, 1, 2) - 50 * P.act;
    card(ctx, 315, 'XXXVI', 'LE CONVIVE', '#efe9da', r => {
      shape(ctx, r, [[150, 200], [362, 200], [372, 560], [140, 560]], CREAM, 7); line(ctx, r, [[190, 220], [186, 540]], 3, INK, 1); line(ctx, r, [[322, 220], [326, 540]], 3, INK, 1);
      grp(ctx, 256, 520, lean, 0, bob, 1, 1, () => {
        shape(ctx, r, [[190, 330], [322, 330], [352, 540], [160, 540]], GREYA, 7); hatch(ctx, r, 200, 380, 180, 520, 8, 28, 1.4);
        blob(ctx, r, 256, 280, 52, 58, CREAM, 7);
        almond(ctx, r, 234, 270, 15, 9, BLUE, 0, 0, blink(P, 14)); almond(ctx, r, 278, 270, 15, 9, BLUE, 0, 0, blink(P, 15));
        // pas de bouche : la peau est lisse, deux points de couture
        blob(ctx, r, 244, 310, 2.5, 2.5, INK, 0); blob(ctx, r, 268, 310, 2.5, 2.5, INK, 0);
        ring(ctx, r, 256, 216, 54, 12, 40, 5, GREYA, 4);
        limb(ctx, r, [[316, 380], [370, 440], [380, 470 + cup]], 11, GREYA); blob(ctx, r, 382, 474 + cup, 14, 16, FLESH, 5);
        shape(ctx, r, [[366, 430 + cup], [400, 430 + cup], [394, 470 + cup], [372, 470 + cup]], RED, 5);
      });
      shape(ctx, r, [[30, 540], [482, 536], [482, 700], [30, 700]], CREAM, 7); hatch(ctx, r, 70, 590, 450, 590, 14, 36, 1.5);
      blob(ctx, r, 200, 566, 54, 13, CREAM, 5); blob(ctx, r, 200, 560, 30, 9, YELLOW, 4); line(ctx, r, [[120, 550], [120, 584]], 4, INK, 1); line(ctx, r, [[280, 550], [280, 584]], 4, INK, 1);
      blob(ctx, r, 400, 640, 46, 18, BLUE, 5);
    });
  }
  function blank(ctx, P) {
    P = CUR = P || Z; const step = lp(P, 2), x0 = 300 + 10 * lp(P) + 60 * P.an - 150 * P.st, wipe = 0.4 + 0.6 * P.act;
    card(ctx, 316, 'XXXVII', 'LE BLANC', '#efe9da', r => {
      ctx.save(); ctx.setLineDash([12, 8]); ctx.strokeStyle = GREYA; ctx.lineWidth = 2; ctx.globalAlpha = 0.6; ctx.beginPath(); ctx.moveTo(40, 600); ctx.lineTo(472, 600); ctx.moveTo(256, 300); ctx.lineTo(40, 690); ctx.moveTo(256, 300); ctx.lineTo(472, 690); ctx.rect(90, 200, 120, 160); ctx.stroke(); ctx.restore();
      // la traînée : là où il est passé, il n'y a plus rien, même pas le cadre
      ctx.fillStyle = CREAM; ctx.fillRect(x0 + 40, 330, 440 * wipe, 220); ctx.fillRect(x0 + 60, 300, 440 * wipe, 40);
      for (let i = 0; i < 9; i++) line(ctx, r, [[x0 + 90 + i * 34, 600 + (i % 3) * 14], [x0 + 102 + i * 34, 596 + (i % 3) * 14], [x0 + 108 + i * 34, 604 + (i % 3) * 14]], 3, GREYA, 2);
      grp(ctx, x0, 440, -0.12 + 0.04 * step, 0, 0, 1, 1, () => {
        line(ctx, r, [[x0 - 30, 540], [x0 - 40 - 14 * step, 600]], 7, INK, 1); line(ctx, r, [[x0 + 30, 540], [x0 + 40 + 14 * step, 600]], 7, INK, 1);
        shape(ctx, r, [[x0 - 80, 330], [x0 + 80, 330], [x0 + 80, 550], [x0 - 80, 550]], CREAM, 9); shape(ctx, r, [[x0 - 80, 330], [x0 + 80, 330], [x0 + 80, 410], [x0 - 80, 410]], BLUE, 7);
        almond(ctx, r, x0, 474, 34, 19, P.act > 0.4 ? RED : BLUE, 0, 1, blink(P, 16));
        ring(ctx, r, x0, 308, 54, 12, 40, 5, YELLOW, 4);
      });
    });
  }

  // La Main de Dieu (sous-boss, demande de Loïc du 8 décembre) : la main de l'écran du chemin, descendue sur la page.
  // pose : 5, 4, 3, 2 doigts levés, 1 = poing fermé, 'index' = elle montre un héros du doigt.
  function godHand(ctx, P, pose, bare) {
    P = CUR = P || Z;
    const fist = pose === 1, point = pose === 'index', n = point ? 0 : pose;
    const dy = 5 * lp(P, 1) - 40 * P.an + (fist ? 190 : 120) * P.st, sh = P.st > 0.25 ? 5 * lp(P, 6) : 0;
    const drawHand = r => grp(ctx, 256, 96, 0.02 * lp(P, 1, 1), sh, dy, 1.2, 1.2, () => {
      if (fist) {
        shape(ctx, r, [[206, -240], [306, -240], [330, 190], [182, 190]], FLESH, 7);
        shape(ctx, r, [[160, 170], [352, 170], [362, 340], [336, 384], [176, 384], [150, 340]], FLESH, 7);
        for (let i = 0; i < 4; i++) { const x = 187 + i * 46; blob(ctx, r, x, 378, 25, 22, FLESH, 6); line(ctx, r, [[x - 12, 366], [x + 12, 366]], 3, INK, 1); if (i) line(ctx, r, [[x - 23, 300], [x - 23, 372]], 3, INK, 1); }
        shape(ctx, r, [[140, 282], [300, 294], [312, 318], [300, 340], [146, 330], [132, 306]], FLESH, 6); shape(ctx, r, [[272, 300], [300, 303], [298, 328], [272, 326]], CREAM, 3);
        almond(ctx, r, 256, 226, 50, 27, RED, 0, 1, blink(P, 3));
        return;
      }
      // le poignet coupé par le bord de la carte, la paume
      shape(ctx, r, [[202, -240], [310, -240], [332, 180], [352, 300], [334, 330], [178, 330], [160, 300], [180, 180]], FLESH, 7);
      // le pouce
      if (n >= 2) { shape(ctx, r, [[170, 212], [146, 240], [104, 306], [94, 346], [110, 362], [134, 350], [164, 300], [184, 262]], FLESH, 6); shape(ctx, r, [[100, 330], [118, 338], [112, 356], [98, 348]], CREAM, 3); }
      else shape(ctx, r, [[164, 262], [246, 276], [252, 304], [170, 300]], FLESH, 6);
      // les quatre doigts : levés (longs, ils pianotent) ou repliés (une bosse)
      const len = [point ? 222 : 168, 196, 182, 140];
      for (let i = 0; i < 4; i++) {
        const x = 187 + i * 46, up = point ? i === 0 : i < n - 1;
        if (!up) { shape(ctx, r, [[x - 21, 318], [x + 21, 318], [x + 22, 352], [x + 12, 364], [x - 12, 364], [x - 22, 352]], FLESH, 6); line(ctx, r, [[x - 13, 346], [x + 13, 346]], 3, INK, 1); continue; }
        const L = len[i] - (point ? 0 : 14 * Math.max(0, lp(P, 1, -i * 0.9))) * (1 - P.an), y = 318;
        shape(ctx, r, [[x - 21, y], [x + 21, y], [x + 22, y + L * 0.55], [x + 16, y + L], [x - 16, y + L], [x - 22, y + L * 0.55]], FLESH, 6);
        line(ctx, r, [[x - 12, y + L * 0.5], [x + 12, y + L * 0.5]], 3, INK, 1);
        shape(ctx, r, [[x - 11, y + L - 28], [x + 11, y + L - 28], [x + 10, y + L - 7], [x - 10, y + L - 7]], CREAM, 3);
      }
      // l'œil dans la paume : jaune au repos, rouge quand elle frappe ou qu'elle montre quelqu'un
      almond(ctx, r, 256, 236, 46, 25, point || P.st > 0.3 || P.an > 0.3 ? RED : YELLOW, 0, 1, blink(P, 3));
    });
    if (bare) { drawHand(rnd(733 + 977 * (P.f % 3))); return; }
    card(ctx, 733, 'V', 'LA MAIN DE DIEU', '#efe6d2', r => {
      // la page du chemin, vue de tout près : le trait de crayon, trois étapes, une flèche
      ctx.save(); ctx.globalAlpha = 0.55;
      ctx.setLineDash([16, 12]); line(ctx, r, [[70, 676], [150, 600], [120, 520], [214, 470], [330, 500], [410, 430], [380, 330], [440, 250]], 4, GREYA, 2); ctx.setLineDash([]);
      [[150, 600], [330, 500], [410, 430]].forEach((q, i) => { blob(ctx, r, q[0], q[1], 22, 20, CREAM, 3.5); if (i === 1) { line(ctx, r, [[q[0] - 9, q[1] - 9], [q[0] + 9, q[1] + 9]], 3, INK, 1); line(ctx, r, [[q[0] + 9, q[1] - 9], [q[0] - 9, q[1] + 9]], 3, INK, 1); } else blob(ctx, r, q[0], q[1], 6, 6, INK, 0); });
      for (let i = 0; i < 6; i++) line(ctx, r, [[60 + i * 70, 560 + (i % 2) * 90], [84 + i * 70, 556 + (i % 2) * 90]], 2, GREYA, 2);
      ctx.restore();
      // les quatre pions, renversés ; ils sautent quand elle frappe
      const hop = 26 * P.hop * P.st;
      [[104, 648, -1.35, RED], [200, 664, 1.5, GREEN], [318, 656, -1.6, YELLOW], [414, 640, 1.25, BLUE]].forEach((q, i) => grp(ctx, q[0], q[1], q[2] + 0.5 * P.hop * P.st * (i % 2 ? 1 : -1), 0, -hop * (1 + (i % 2) * 0.5), 1, 1, () => {
        shape(ctx, r, [[q[0] - 15, q[1]], [q[0] - 8, q[1] - 30], [q[0] + 8, q[1] - 30], [q[0] + 15, q[1]]], q[3], 4.5); blob(ctx, r, q[0], q[1] - 40, 12, 12, q[3], 4.5); }));
      // l'ombre de la main sur la page : elle grandit quand la main descend
      ctx.save(); ctx.globalAlpha = 0.16 + 0.2 * P.an; blob(ctx, r, 256, 668, 150 + 50 * P.an, 16 + 8 * P.an, INK, 0); ctx.restore();
      if (point) { ctx.save(); ctx.setLineDash([10, 9]); line(ctx, r, [[176, 612 + dy], [190, 632]], 4, RED, 1); ctx.setLineDash([]); ctx.lineWidth = 5; ctx.strokeStyle = RED; wobblyPath(ctx, ellipsePts(200, 650, 40, 26, 16), r, 2, true); ctx.stroke(); ctx.restore(); }
      drawHand(r);
      // le choc sur la page
      if (P.st > 0.2) { ctx.save(); ctx.globalAlpha = Math.min(1, P.st * 1.4); for (let i = 0; i < 9; i++) { const a = Math.PI + Math.PI * (i + 0.5) / 9, d0 = 150, d1 = 196 + (i % 2) * 26; line(ctx, r, [[256 + Math.cos(a) * d0, 676 + Math.sin(a) * d0 * 0.42], [256 + Math.cos(a) * d1, 676 + Math.sin(a) * d1 * 0.42]], 5, INK, 1); } ctx.restore(); }
    });
  }

  // ---------- Les deux héros à débloquer (9 décembre) : le Poisson (XVII, L'Étoile) et le Chien (XI, La Force) ----------
  const WATER = '#c3d4e2';
  function star8(ctx, r, cx, cy, r0, r1, rot) {
    const pts = []; for (let i = 0; i < 16; i++) { const a = rot + i / 16 * Math.PI * 2, l = i % 2 ? r0 : r1; pts.push([cx + Math.cos(a) * l, cy + Math.sin(a) * l]); }
    shape(ctx, r, pts, YELLOW, 4); blob(ctx, r, cx, cy, r0 * 0.5, r0 * 0.5, RED, 3);
  }
  function bubble(ctx, r, x, y, rad) { blob(ctx, r, x, y, rad, rad, '#f6efdc', 3.5); line(ctx, r, [[x - rad * 0.5, y - rad * 0.1], [x - rad * 0.2, y - rad * 0.5]], 2.2, INK, 0.3); }
  function fish(ctx, P) {
    P = P || Z; const sd = 71 + 977 * (P.f % 3);
    const r = rnd(sd); frame(ctx, r, 'XVII', 'LE POISSON', '#f1e7cf'); heroGround(ctx, r, YELLOW);
    if (!PRISON) {
    grp(ctx, 112, 176, P.act * P.t * 1.2, 0, 0, 1, 1, () => star8(ctx, r, 112, 176, 20 + 3 * P.act, 46 + 8 * P.act, 0.2));
    [[400, 150, 7], [432, 196, 5], [78, 262, 5]].forEach(q => star8(ctx, r, q[0], q[1], q[2], q[2] * 2.1, 0));
    }
    // le tabouret
    shape(ctx, r, [[170, 546], [342, 546], [350, 570], [162, 570]], PRISON ? STEEL : RED, 6);
    shape(ctx, r, [[184, 570], [206, 570], [196, 610], [176, 610]], PRISON ? STEEL2 : BLUE, 5); shape(ctx, r, [[306, 570], [328, 570], [336, 610], [316, 610]], PRISON ? STEEL2 : BLUE, 5);
    for (let i = 0; i < 5; i++) blob(ctx, r, 190 + i * 33, 558, 5, 5, PRISON ? CREAM : YELLOW, 2.5);
    if (PRISON) { shackle(ctx, r, 326, 592, 20); boulet(ctx, r, 344, 598, 420, 632); }
    // le bocal : le verre, puis l'eau jusqu'à la ligne
    const slosh = 6 * P.st - 4 * P.an;
    blob(ctx, r, 256, 404, 152, 148, '#f6efdc', 7);
    const wl = 300, wpts = [[190, wl - 5 - slosh], [256, wl + 4], [322, wl - 5 + slosh]];
    ellipsePts(256, 404, 145, 141, 26, -0.80, Math.PI + 0.80).forEach(q => wpts.push(q));
    shape(ctx, r, wpts, WATER, 4);
    hatch(ctx, r, 150, 470, 200, 520, 7, 26, 0.5);
    // le poisson : il recule, puis donne un grand coup de queue
    grp(ctx, 250, 420, 0.10 * P.an - 0.16 * P.st, -14 * P.an + 20 * P.st, -4 * P.act, 1, 1, () => {
      const tw = 26 * P.st - 14 * P.an;
      shape(ctx, r, [[178, 420], [128, 366 - tw], [146, 420], [126, 478 + tw]], LC(0, YELLOW), 6);          // la queue (en fer-blanc après l'Enlèvement)
      if (ROBOT === 0) { tinDeco(ctx, r, [134, 380 - tw * 0.8], [162, 414], null); tinDeco(ctx, r, [134, 462 + tw * 0.8], [162, 426], null); blob(ctx, r, 172, 420, 12, 12, TIN2, 5); blob(ctx, r, 172, 420, 4, 4, INK, 0); tinBulb(ctx, r, 132, 372 - tw, -16, -22, P); }
      shape(ctx, r, [[214, 372], [236, 318], [298, 328], [300, 366]], YELLOW, 6);                             // la nageoire du dos
      shape(ctx, r, [[168, 420], [206, 372], [270, 356], [330, 376], [362, 420], [330, 464], [270, 484], [206, 468]], RED, 7);   // le corps
      if (PRISON) {   // le maillot rayé, coupé dans la hauteur : la tête reste rouge
        ctx.save(); wobblyPath(ctx, [[168, 420], [206, 372], [270, 356], [292, 364], [300, 420], [290, 478], [270, 484], [206, 468]], rnd(sd + 9), 1.5, true); ctx.clip(); ctx.translate(230, 420); ctx.rotate(Math.PI / 2); ctx.translate(-230, -420); ctx.fillStyle = STRIPE; ctx.fillRect(100, 280, 260, 280); ctx.restore();
        wobblyPath(ctx, [[168, 420], [206, 372], [270, 356], [292, 364], [300, 420], [290, 478], [270, 484], [206, 468]], rnd(sd + 9), 1.5, true); ctx.lineWidth = 6; ctx.strokeStyle = INK; ctx.stroke();
      }
      shape(ctx, r, [[236, 470], [252, 506], [288, 494], [286, 474]], YELLOW, 5);                             // la nageoire du ventre
      if (!PRISON) for (let i = 0; i < 3; i++) wobblyPath(ctx, [[204 + i * 26, 396], [216 + i * 26, 420], [204 + i * 26, 446]], r, 1.5, false), ctx.lineWidth = 3, ctx.strokeStyle = INK, ctx.stroke();
      grp(ctx, 286, 436, 0.5 * P.st - 0.3 * P.an, 0, 0, 1, 1, () => shape(ctx, r, [[286, 430], [252, 440], [244, 464], [280, 452]], BLUE, 5));   // la nageoire qui gifle
      eye(ctx, r, 316, 404, 19 + 4 * P.st, P.st > 0.5 ? RED : YELLOW, 0.3 - 0.1 * P.st);
      const mo = 5 + 7 * P.act;
      blob(ctx, r, 360, 428, mo, mo, INK, 0);                                                                // la bouche en rond
      // le chapeau pointu à étoile, qui dépasse de l'eau
      grp(ctx, 286, 360, -0.2 * P.hop * P.st, 0, -10 * P.hop * (P.st > 0 ? 1 : 0), 1, 1, () => {
        if (FEZ) { fez(ctx, r, 290, 352, 96, tass(P)); return; } if (DEMON) { horns(ctx, r, 290, 356, 70); return; }
        shape(ctx, r, [[252, 366], [284, 300], [316, 372]], BLUE, 6);
        shape(ctx, r, [[244, 362], [322, 368], [324, 384], [242, 378]], YELLOW, 5);
        star8(ctx, r, 284, 292, 6, 14, 0.3);
      });
    });
    // les bulles : elles naissent à la bouche, montent, sortent du bocal et se fondent dans la grosse bulle (qui grossit quand il souffle).
    // Trois bulles qui mettent 3 s chacune : au bout d'une seconde, chacune a pris la place de la suivante, la boucle d'une seconde revient pile à son image.
    // Elles sont dessinées de la plus basse à la plus haute, pour que le trait tremblé soit lui aussi le même d'une boucle à l'autre.
    const bu = [0, 1, 2].map(j => (((P.t || 0) / 3 + j / 3) % 1 + 1) % 1).sort((a, b) => a - b);
    bu.forEach(u => {
      const g = Math.min(1, u / 0.1) * (u > 0.8 ? Math.max(0, (1 - u) / 0.2) : 1);
      ctx.save(); ctx.globalAlpha *= Math.min(1, u / 0.05);
      bubble(ctx, r, 368 + 20 * u + 16 * Math.sin(Math.PI * u) * (1 - 0.3 * u), 426 - 204 * u, Math.max(0.5, (5 + 10 * u) * g));
      ctx.restore();
    });
    bubble(ctx, r, 388, 222 - 10 * P.act, 20 + 12 * P.act); bubble(ctx, r, 430, 268, 8);
    // le bord du verre par-dessus, et ses reflets
    wobblyPath(ctx, ellipsePts(256, 404, 152, 148, 28), r, 2, true); ctx.lineWidth = 7; ctx.strokeStyle = INK; ctx.stroke();
    shape(ctx, r, ellipsePts(256, 262, 86, 13, 18), '#f6efdc', 6);
    line(ctx, r, [[146, 360], [136, 410], [146, 458]], 4, CREAM, 1); line(ctx, r, [[366, 470], [350, 500]], 4, CREAM, 1);
    if (ROBOT >= 0) {   // l'ancienne queue, couchée à ses pieds, coupée net, et ses parasites
      const t = P.t || 0, w = i => Math.sin(t * Math.PI * 2 + i * 1.7);
      grp(ctx, 300, 644, -0.08, 0, 0, 1, 1, () => {
        shape(ctx, r, [[350, 644], [270, 616], [292, 644], [268, 672]], YELLOW, 6);
        blob(ctx, r, 352, 644, 5, 10, RED, 0);
        line(ctx, r, [[354, 637], [372, 632]], 2.6, INK, 1); line(ctx, r, [[354, 651], [374, 656]], 2.6, INK, 1);
      });
      tick(ctx, r, 300 + 3 * w(0), 636 + 2 * w(1), 0.85, 0.3 + 0.2 * w(2));
      tick(ctx, r, 322 + 3 * w(3), 654 + 2 * w(4), 0.75, -0.5 + 0.2 * w(5));
      tick(ctx, r, 226 + 4 * w(6), 660 + 1.5 * w(7), 0.7, 2.6 + 0.15 * w(8));
    }
  }

  function dog(ctx, P) {
    P = P || Z; const sd = 83 + 977 * (P.f % 3);
    const r = rnd(sd); frame(ctx, r, 'XI', 'LE CHIEN', '#f1e7cf'); heroGround(ctx, r, YELLOW);
    // la queue qui bat
    const wag = 18 * Math.sin(P.t * 9) * P.act + 14 * P.st + 9 * bored(P, 2);
    limb(ctx, r, [[350, 560], [408, 530], [424 + wag, 470], [410 + wag * 1.4, 430]], 16, FLESH);
    // cuisses
    blob(ctx, r, 156, 566, 62, 46, LC(2, HB(FLESH)), 6); blob(ctx, r, 356, 566, 62, 46, LC(3, HB(FLESH)), 6);
    if (ROBOT === 2) { tinDeco(ctx, r, [108, 566], [150, 566], [128, 566]); tinBulb(ctx, r, 112, 540, -22, -26, P); }
    if (ROBOT === 3) { tinDeco(ctx, r, [362, 566], [404, 566], [384, 566]); tinBulb(ctx, r, 400, 540, 22, -26, P); }
    grp(ctx, 256, 604, 0, 0, 0, 1 + 0.03 * P.an, 1 - 0.05 * P.an + 0.03 * P.st, () => {
      // corps
      shape(ctx, r, [[178, 372], [334, 372], [368, 566], [144, 566]], HB(FLESH), 7);
      if (!PRISON) { blob(ctx, r, 256, 486, 56, 70, CREAM, 4); hatch(ctx, r, 214, 470, 300, 470, 9, 26, 1.6); }
      // pattes avant
      shape(ctx, r, [[190, 440], [234, 440], [240, 596], [184, 596]], LC(0, HB(FLESH)), 6); shape(ctx, r, [[278, 440], [322, 440], [328, 596], [272, 596]], LC(1, HB(FLESH)), 6);
      blob(ctx, r, 210, 602, 34, 16, LC(0, FLESH), 5); blob(ctx, r, 302, 602, 34, 16, LC(1, FLESH), 5);
      [196, 210, 224, 288, 302, 316].forEach(x => line(ctx, r, [[x, 596], [x, 612]], 2.5, INK, 0.3));
      if (ROBOT === 0) { tinDeco(ctx, r, [212, 452], [212, 588], [212, 520]); tinBulb(ctx, r, 196, 452, -28, -22, P); }
      if (ROBOT === 1) { tinDeco(ctx, r, [300, 452], [300, 588], [300, 520]); tinBulb(ctx, r, 316, 452, 28, -22, P); }
      // le collier à pointes, et la laisse cassée qui pend
      if (!PRISON) {
      for (let i = 0; i < 4; i++) { const cy = 404 + i * 22; blob(ctx, r, 256 + (i % 2 ? 4 : -4), cy, 8, 12, null, 4); }
      line(ctx, r, [[258, 488], [250, 508], [262, 520]], 4, INK, 1);
      }
      shape(ctx, r, [[172, 356], [340, 356], [346, 392], [166, 392]], RED, 6);
      for (let i = 0; i < 6; i++) { const x = 186 + i * 28; shape(ctx, r, [[x - 8, 392], [x, 412], [x + 8, 392]], YELLOW, 3.5); }
      // la tête : elle recule, puis part en avant, gueule ouverte
      grp(ctx, 256, 356, -0.05 * P.an + 0.05 * P.st, 0, 10 * P.an + 8 * P.st, 1, 1, () => {
        const o = 8 + 30 * P.st + 6 * P.act;
        // oreilles tombantes
        grp(ctx, 150, 206, 0.25 * P.st - 0.15 * P.an, 0, 0, 1, 1, () => shape(ctx, r, [[156, 204], [112, 216], [90, 304], [126, 332], [164, 270]], BLUE, 6));
        grp(ctx, 362, 206, -0.25 * P.st + 0.15 * P.an, 0, 0, 1, 1, () => shape(ctx, r, [[356, 204], [400, 216], [422, 304], [386, 332], [348, 270]], RED, 6));
        shape(ctx, r, [[152, 200], [360, 200], [378, 296], [340, 356], [172, 356], [134, 296]], FLESH, 7);
        blob(ctx, r, 198, 252, 46, 42, BLUE, 4);
        eye(ctx, r, 198, 252, 22 + 3 * P.st, P.st > 0.5 ? RED : YELLOW, 0.3 - 0.1 * P.st); eye(ctx, r, 314, 252, 22 + 3 * P.st, P.st > 0.5 ? RED : YELLOW, 0.3 - 0.1 * P.st);
        // la gueule : mâchoire du bas, langue, crocs
        shape(ctx, r, [[204, 322], [308, 322], [296, 336 + o], [216, 336 + o]], INK, 5);
        blob(ctx, r, 256, 334 + o, 20, 12 + o * 0.25, RED, 4);
        for (let i = 0; i < 6; i++) { const x = 212 + i * 16.5; shape(ctx, r, [[x - 7, 322], [x, 322 + 10 + o * 0.3], [x + 7, 322]], CREAM, 2.5); }
        blob(ctx, r, 256, 304, 66, 34, CREAM, 6);
        blob(ctx, r, 256, 286, 22, 15, INK, 0);
        line(ctx, r, [[256, 300], [256, 322]], 3, INK, 0.3);
        [[214, 306], [226, 316], [298, 306], [286, 316]].forEach(q => blob(ctx, r, q[0], q[1], 2.6, 2.6, INK, 0));
        // la casquette à hélice des gamins : calotte à quartiers, petite visière, hélice qui tourne
        grp(ctx, 256, 200, -0.10 * P.hop * P.st, 0, 8 * P.an - 8 * P.hop * (P.st > 0 ? 1 : 0), 1, 1, () => {
          if (FEZ) { fez(ctx, r, 256, 204, 124, tass(P)); return; }
          if (DEMON) { horns(ctx, r, 256, 204, 130); return; }
          const dome = (a0, a1) => { const pts = []; for (let k = 0; k <= 8; k++) { const a = a0 + (a1 - a0) * k / 8; pts.push([256 - Math.cos(a) * 84, 204 - Math.sin(a) * 78]); } return pts; };
          const q = Math.PI / 4;
          [[0, q, RED], [q, 2 * q, YELLOW], [2 * q, 3 * q, BLUE], [3 * q, 4 * q, RED]].forEach(w => shape(ctx, r, dome(w[0], w[1]).concat([[256, 204]]), w[2], 5));
          line(ctx, r, dome(0, Math.PI), 6, INK, 0.4);
          shape(ctx, r, [[196, 198], [316, 198], [300, 222], [256, 230], [212, 222]], BLUE, 5);
          line(ctx, r, [[256, 126], [256, 100]], 6, INK, 0.3);
          const sp = Math.cos((P.t || 0) * TAU1 * 2 + P.f * 1.3), w = 20 + 44 * Math.abs(sp), tl = 0.12 * sp;
          grp(ctx, 256, 98, tl, 0, 0, 1, 1, () => { blob(ctx, r, 256 - w * 0.55, 98, w * 0.55, 11, YELLOW, 5); blob(ctx, r, 256 + w * 0.55, 98, w * 0.55, 11, RED, 5); });
          blob(ctx, r, 256, 98, 9, 9, CREAM, 4);
        });
      });
    });
    if (PRISON) { shackle(ctx, r, 300, 584, 34); boulet(ctx, r, 330, 594, 422, 634); return; }
    // l'os, posé devant lui
    grp(ctx, 410, 628, -0.2, 0, 0, 1, 1, () => { shape(ctx, r, [[384, 622], [436, 622], [436, 634], [384, 634]], CREAM, 4); [[382, 620], [382, 636], [438, 620], [438, 636]].forEach(q => blob(ctx, r, q[0], q[1], 8, 8, CREAM, 4)); });
    if (ROBOT >= 0) torn(ctx, r, 230, 657, FLESH, FLESH, true, P);   // l'ancienne patte, à ses pieds
  }

  // LE DIABLE de la chambre 145 (demande de Loïc du 12 décembre : « je vois bien le diable, qui sort d'une des portes en faisant pssst… »).
  // Au Carole Hotel, les chambres vont de 101 à 144 ; la 145 n'existe pas, et pourtant il y loge. Un bouc noir en veste d'intérieur verte,
  // le contrat dans une main, la plume avec ; de l'autre, il fait signe d'approcher. Yeux jaunes, pupilles couchées (c'est un bouc).
  // Repos : l'index se plie et se déplie (« viens… »), la queue balance, l'ampoule nue se balance. Action : il tend le contrat, qui se déroule,
  // la plume rougeoie, les yeux s'allument et il sourit de toutes ses dents. Règles : Prototype/Rules/Flow/ArcanaGame.Devil.cs.
  function devilHorn(ctx, r, m, bone) {
    // une corne en croissant : de la base (sur le front) vers la pointe, qui revient vers l'intérieur ; m = -1 à gauche, 1 à droite
    const X = v => 262 + m * v, B = (u, a, c, e) => (1 - u) * (1 - u) * a + 2 * u * (1 - u) * c + u * u * e;
    const C = u => [B(u, 22, 30, 86), B(u, 246, 168, 126)], outer = [], inner = [];
    for (let k = 0; k <= 12; k++) {
      const u = k / 12, p = C(u), q = C(Math.min(1, u + 0.02)), dx = q[0] - p[0], dy = q[1] - p[1], l = Math.hypot(dx, dy) || 1, w = 15 * (1 - u) + 2;
      outer.push([X(p[0] + dy / l * w), p[1] - dx / l * w]); inner.push([X(p[0] - dy / l * w), p[1] + dx / l * w]);
    }
    shape(ctx, r, outer.concat(inner.reverse()), bone, 5);
    for (let k = 1; k <= 4; k++) { const u = 0.12 + k * 0.15, p = C(u), w = 15 * (1 - u); line(ctx, r, [[X(p[0] - w * 0.8), p[1] + w * 0.35], [X(p[0] + w * 0.8), p[1] - w * 0.1]], 2.2, INK, 0.4); }
  }
  function devil(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0;
    // une seconde de vie, qui se referme sur elle-même : il se balance, l'index fait « viens » une fois, l'ampoule et la queue vont et reviennent
    const bob = 2.5 * osc(P, 1) * live - 8 * P.st;
    const beck = live && P.act < 0.3 ? 0.5 - 0.5 * osc(P, 1, Math.PI / 2) : 0;   // 0 : l'index tendu ; 1 : replié (« viens »)
    const swing = 0.12 * osc(P, 1, 2) * live + 0.1 * P.st;
    const tw = osc(P, 1, 0.9) * live + 1.2 * P.act;
    const FUR = '#211c26', FUR2 = '#3d3448', GOWN = GREEN, WOOD = '#3a2b2c', BRASS = '#d9a531', BONE = '#efe4c8';
    card(ctx, 145, 'CXLV', 'LE DIABLE', HOT, r => {
      // le papier peint de la chambre : des rayures sang sur le rouge
      for (let x = 62; x < 480; x += 66) line(ctx, r, [[x, 96], [x + 2, 596]], 24, '#a8372a', 1.5);
      // la plinthe, la moquette du Carole et ses losanges de laiton
      shape(ctx, r, [[40, 584], [472, 580], [472, 604], [40, 608]], WOOD, 4);
      shape(ctx, r, [[40, 604], [472, 600], [472, 700], [40, 700]], '#7d2a22', 4);
      for (let i = 0; i < 6; i++) { const x = 66 + i * 76; shape(ctx, r, [[x, 652], [x + 24, 636], [x + 48, 652], [x + 24, 668]], BRASS, 2.5); blob(ctx, r, x + 24, 652, 5, 4, WOOD, 0); }
      // l'ampoule nue, au bout de son fil, qui se balance
      grp(ctx, 96, 96, swing, 0, 0, 1, 1, () => {
        line(ctx, r, [[96, 96], [96, 166]], 3, INK, 0.4);
        shape(ctx, r, [[88, 164], [104, 164], [104, 178], [88, 178]], '#6b6475', 2.5);
        rays(ctx, r, 96, 196, 22, 34 + 10 * P.act, 48 + 16 * P.act, 12, CREAM, YELLOW, 1.8);
        blob(ctx, r, 96, 194, 16, 18, '#f6e7a8', 3.5);
      });
      // tout le personnage, un peu plus grand que nature, posé sur la moquette
      grp(ctx, 262, 642, 0, 0, 0, 1.04, 1.04, () => {
        // la queue, derrière : elle balance, et finit en pointe de flèche
        { const pts = []; for (let k = 0; k <= 8; k++) { const u = k / 8; pts.push([336 + 96 * u + 10 * tw * u * u, 548 - 30 * u - 50 * u * u - 14 * tw * u * u + 10 * osc(P, 1, u * 4) * live * u]); }
          limb(ctx, r, pts, 9, FUR); const e = pts[8], d = pts[7], an = Math.atan2(e[1] - d[1], e[0] - d[0]);
          grp(ctx, e[0], e[1], an, 0, 0, 1, 1, () => shape(ctx, r, [[e[0] - 6, e[1]], [e[0] - 10, e[1] - 16], [e[0] + 24, e[1]], [e[0] - 10, e[1] + 16]], FUR, 4)); }
        // les pattes de bouc et les sabots fendus
        [[218, 204], [306, 318]].forEach(l => { limb(ctx, r, [[l[0], 556], [l[0] + (l[1] - l[0]) * 0.4, 600], [l[1], 626]], 15, FUR);
          [-1, 1].forEach(m => shape(ctx, r, [[l[1] + m * 2, 622], [l[1] + m * 15, 624], [l[1] + m * 17, 642], [l[1] + m * 2, 642]], INK, 3)); });
        // la veste d'intérieur : du velours vert, le col châle crème, une lavallière rouge
        shape(ctx, r, [[186, 388 + bob], [338, 388 + bob], [372, 568], [152, 568]], GOWN, 6);
        hatch(ctx, r, 170, 520, 188, 560, 5, 18, 1.4); hatch(ctx, r, 354, 520, 336, 560, 5, 18, 1.8);
        shape(ctx, r, [[230, 390 + bob], [294, 390 + bob], [262, 470]], RED, 4);
        shape(ctx, r, [[208, 388 + bob], [234, 388 + bob], [262, 476], [256, 498], [226, 470]], CREAM, 4);
        shape(ctx, r, [[316, 388 + bob], [290, 388 + bob], [262, 476], [268, 498], [298, 470]], CREAM, 4);
        // la ceinture nouée, ses deux glands
        shape(ctx, r, [[166, 486], [358, 482], [360, 504], [164, 508]], YELLOW, 4);
        blob(ctx, r, 300, 496, 15, 13, YELLOW, 4);
        [[292, 2], [310, -2]].forEach((q, i) => { const sw = 5 * osc(P, 1, i) * live; line(ctx, r, [[q[0], 506], [q[0] + q[1] + sw, 540]], 4, INK, 0.5); shape(ctx, r, [[q[0] + q[1] + sw - 7, 536], [q[0] + q[1] + sw + 7, 536], [q[0] + q[1] + sw + 9, 556], [q[0] + q[1] + sw - 9, 556]], YELLOW, 3); });
        // le bras qui tient le contrat (et la plume) ; à l'action, il le tend, et la feuille se déroule
        const reach = 30 * P.act + 12 * P.st, ux = 168 - reach * 0.4, uy = 486 - reach;
        limb(ctx, r, [[196, 404 + bob], [136, 450], [ux, uy]], 22, GOWN);
        blob(ctx, r, ux + 4, uy + 2, 14, 10, YELLOW, 4);
        { const roll = 30 + 100 * P.act;
          shape(ctx, r, [[ux - 48, uy + 8], [ux + 72, uy + 8], [ux + 68, uy + 16 + roll], [ux - 44, uy + 16 + roll]], CREAM, 4);
          for (let i = 0; i < 4; i++) { const yy = uy + 26 + i * 22; if (yy < uy + roll) line(ctx, r, [[ux - 32, yy], [ux + 50 - (i % 2) * 18, yy]], 2, INK, 0.6); }
          if (roll > 100) { line(ctx, r, [[ux - 28, uy + roll - 6], [ux + 40, uy + roll - 6]], 2, INK, 0.3); line(ctx, r, [[ux - 24, uy + roll - 20], [ux - 10, uy + roll - 8]], 3.5, RED, 0.5); line(ctx, r, [[ux - 10, uy + roll - 20], [ux - 24, uy + roll - 8]], 3.5, RED, 0.5); }
          shape(ctx, r, [[ux - 54, uy - 12], [ux + 78, uy - 12], [ux + 78, uy + 14], [ux - 54, uy + 14]], CREAM, 4);
          blob(ctx, r, ux - 54, uy + 1, 8, 13, '#d8c9a4', 3.5); blob(ctx, r, ux + 78, uy + 1, 8, 13, '#d8c9a4', 3.5);
          // le sceau de cire, au bout de son ruban
          line(ctx, r, [[ux + 40, uy + 14], [ux + 46, uy + 46 + roll * 0.25]], 3, RED, 0.5); blob(ctx, r, ux + 46, uy + 54 + roll * 0.25, 12, 12, RED, 3.5); blob(ctx, r, ux + 46, uy + 54 + roll * 0.25, 4, 4, '#7d2a22', 0); }
        // la main, et la plume dressée : sa pointe rougeoie quand il tend le contrat
        { const qx = ux + 14, qy = uy - 10;
          if (P.act > 0.05) { ctx.save(); ctx.globalAlpha = P.act; blob(ctx, r, qx + 1, qy + 6, 9 + 6 * P.act, 9 + 6 * P.act, YELLOW, 0); ctx.restore(); }
          line(ctx, r, [[qx, qy + 6], [qx - 14, qy - 84]], 3, INK, 0.3);
          feather(ctx, r, qx - 10, qy - 46, -1.72, 64, 13, CREAM, 3.5);
          shape(ctx, r, [[qx - 3, qy], [qx + 3, qy], [qx + 1, qy + 12]], P.act > 0.3 ? RED : INK, 2);
          blob(ctx, r, ux, uy, 16, 13, FUR, 4); [-9, 0, 9].forEach(o => blob(ctx, r, ux + o, uy - 10, 5.5, 5.5, FUR, 3)); }
        // l'autre bras, levé : la paume vers nous, l'index fait « viens »
        { const hx = 396, hy = 322 + bob * 0.5 - 14 * P.act;
          limb(ctx, r, [[328, 404 + bob], [408, 432], [hx + 2, hy + 22]], 22, GOWN);
          blob(ctx, r, hx + 2, hy + 26, 15, 10, YELLOW, 4);
          shape(ctx, r, [[hx - 20, hy + 18], [hx - 22, hy - 6], [hx - 10, hy - 16], [hx + 14, hy - 16], [hx + 22, hy - 4], [hx + 18, hy + 18]], FUR, 4.5);   // le dos de la main
          shape(ctx, r, [[hx - 13, hy + 12], [hx - 14, hy - 4], [hx - 4, hy - 10], [hx + 10, hy - 10], [hx + 14, hy - 2], [hx + 11, hy + 12]], FUR2, 0);   // la paume
          shape(ctx, r, [[hx - 18, hy + 6], [hx - 38, hy - 4], [hx - 40, hy - 12], [hx - 20, hy - 8]], FUR, 3.5);   // le pouce
          [[hx + 10, hy - 14], [hx + 20, hy - 8]].forEach(q => blob(ctx, r, q[0], q[1], 6, 6, FUR, 3));          // les doigts repliés
          const a1 = -1.45 + 1.15 * beck, a2 = a1 - 0.1 + 2.1 * beck, b0 = [hx - 4, hy - 16], b1 = [b0[0] + 30 * Math.cos(a1), b0[1] + 30 * Math.sin(a1)], b2 = [b1[0] + 25 * Math.cos(a2), b1[1] + 25 * Math.sin(a2)];
          limb(ctx, r, [b0, b1, b2], 9, FUR);
          grp(ctx, b2[0], b2[1], a2, 0, 0, 1, 1, () => shape(ctx, r, [[b2[0] - 2, b2[1] - 6], [b2[0] + 18, b2[1]], [b2[0] - 2, b2[1] + 6]], BONE, 2.2)); }
        // la tête de bouc
        grp(ctx, 262, 300, 0.04 * osc(P, 1, 1.4) * live - 0.06 * P.an, 0, bob, 1.1, 1.1, () => {
          // à l'action, une lueur rouge derrière la tête
          if (P.act > 0.05) { ctx.save(); ctx.globalAlpha = 0.55 * P.act; blob(ctx, r, 262, 270, 92 + 14 * P.act, 96 + 14 * P.act, YELLOW, 0); ctx.globalAlpha = 0.7 * P.act; blob(ctx, r, 262, 270, 72, 76, '#f6e7a8', 0); ctx.restore(); }
          devilHorn(ctx, r, -1, BONE); devilHorn(ctx, r, 1, BONE);
          // les oreilles tombantes
          [-1, 1].forEach(m => { const X = v => 262 + m * v;
            shape(ctx, r, [[X(40), 262], [X(82), 268], [X(108), 290], [X(78), 300], [X(42), 286]], FUR, 4.5);
            shape(ctx, r, [[X(54), 273], [X(82), 279], [X(95), 290], [X(76), 292], [X(54), 284]], RED, 0); });
          // la tête : longue, un museau qui s'affine ; le bout du nez plus clair
          shape(ctx, r, [[238, 238], [286, 238], [304, 268], [296, 312], [280, 352], [262, 368], [244, 352], [228, 312], [220, 268]], FUR, 6);
          shape(ctx, r, [[246, 338], [278, 338], [274, 358], [262, 368], [250, 358]], FUR2, 3);
          blob(ctx, r, 255, 350, 3.5, 2.5, INK, 0); blob(ctx, r, 269, 350, 3.5, 2.5, INK, 0);
          // la barbiche
          shape(ctx, r, [[250, 364], [274, 364], [272, 392], [262, 420 + 4 * osc(P, 1, 0.5) * live], [254, 388]], FUR, 4);
          // le sourire : fin au repos, plein de dents à l'action
          if (P.act > 0.25) { shape(ctx, r, [[238, 322], [286, 322], [278, 338], [246, 338]], '#5a2733', 3); for (let i = 0; i < 6; i++) shape(ctx, r, [[241 + i * 7.5, 323], [248 + i * 7.5, 323], [244.5 + i * 7.5, 331]], BONE, 1.4); }
          else line(ctx, r, [[240, 320], [250, 328], [262, 330], [274, 328], [284, 320]], 3, '#5a2733', 0.5);
          // les yeux : jaunes, les pupilles couchées
          [[243, 0.18], [281, -0.18]].forEach((e, i) => { const op = P.act > 0.2 ? 1 : blink(P, 145);
            grp(ctx, e[0], 284, e[1], 0, 0, 1, 1, () => {
              const openEye = rr => { blob(ctx, rr, e[0], 284, 14 + 2 * P.act, 9 + 2 * P.act, YELLOW, 3.5);
                shape(ctx, rr, [[e[0] - 9, 282], [e[0] + 9, 282], [e[0] + 9, 286.5], [e[0] - 9, 286.5]], INK, 0); };
              if (op < 0.25) { closedLike(ctx, r, openEye, rr => line(ctx, rr, [[e[0] - 13, 285], [e[0] + 13, 285]], 3.5, YELLOW, 0.4)); return; }
              openEye(r); }); });
        });
      });
    });
  }
  // NAPOLÉON, le cochon de la Suite présidentielle du Carole Hotel (arcane IV, l'Empereur ; demande de Loïc du 13 décembre au soir :
  // « ajoutons dans le Carole Hotel la possibilité, en payant cher aussi, comme pour le Diable, de pouvoir devenir le chef, étonne-moi »).
  // Il trône dans sa baignoire à pattes de lion, pleine de bulletins de vote et de pièces, en peignoir rouge brodé d'un N, bicorne sur la tête,
  // cigare au bec, et tend la couronne de Chef sur son coussin, étiquette « 250 ». Un canard en caoutchouc couronné garde le rebord.
  // Repos (boucle d'une seconde) : la fumée du cigare monte, le coussin et le canard se balancent, l'éclat de la couronne clignote.
  // Action : la couronne quitte le coussin et rayonne, des bulletins s'envolent de la baignoire, il sourit de toutes ses dents.
  // Règles : Prototype/Rules/Flow/ArcanaGame.Suite.cs.
  function napoleon(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, lt = loopT(P);
    const PIG = '#e7a493', PIG2 = '#c97a6c', SNOUT = '#f2bdae', WALL = '#2b4f8f', WALL2 = '#244579', BRASS = '#d9a531', ENAMEL = '#f4ecd8', ROBE = RED, GOLD = YELLOW, HOOF = '#3a2b2c';
    const bob = 2.2 * osc(P, 1) * live + 4 * P.hop * (P.act > 0 ? 1 : 0);
    card(ctx, 404, 'IV', 'NAPOLÉON', WALL, r => {
      // le papier peint de la Suite : rayures impériales et abeilles d'or
      for (let x = 66; x < 480; x += 64) line(ctx, r, [[x, 96], [x + 2, 600]], 22, WALL2, 1.5);
      for (let j = 0; j < 5; j++) for (let i = 0; i < 4; i++) {
        const bx = 98 + i * 106 + (j % 2) * 53, by = 172 + j * 80;
        blob(ctx, r, bx - 7, by - 7, 6, 4, CREAM, 1.8); blob(ctx, r, bx + 7, by - 7, 6, 4, CREAM, 1.8); blob(ctx, r, bx, by, 6.5, 9, GOLD, 2.2);
        line(ctx, r, [[bx - 5, by + 1], [bx + 5, by + 1]], 1.8, INK, 0.2);
      }
      // les rideaux de velours, tenus par des embrasses dorées, la frange d'or en haut
      [-1, 1].forEach(m => {
        const X = v => 256 + m * v;
        shape(ctx, r, [[X(220), 96], [X(150), 96], [X(176), 210], [X(196), 300], [X(222), 330], [X(232), 290], [X(226), 200]], ROBE, 5);
        line(ctx, r, [[X(176), 120], [X(196), 250]], 2.4, INK, 0.8); line(ctx, r, [[X(204), 110], [X(212), 230]], 2.4, INK, 0.8);
        blob(ctx, r, X(206), 300, 13, 10, GOLD, 3.5);
      });
      shape(ctx, r, [[40, 96], [472, 96], [472, 128], [40, 128]], ROBE, 4);
      for (let i = 0; i < 11; i++) { const x = 56 + i * 40; shape(ctx, r, [[x - 12, 128], [x + 12, 128], [x, 148]], GOLD, 2.6); }
      // la plinthe et la moquette du Carole, ses losanges de laiton
      shape(ctx, r, [[40, 584], [472, 580], [472, 604], [40, 608]], '#3a2b2c', 4);
      shape(ctx, r, [[40, 604], [472, 600], [472, 700], [40, 700]], '#7d2a22', 4);
      for (let i = 0; i < 6; i++) { const x = 66 + i * 76; shape(ctx, r, [[x, 662], [x + 24, 648], [x + 48, 662], [x + 24, 676]], BRASS, 2.5); }
      // l'ombre de la baignoire sur la moquette
      ctx.save(); ctx.globalAlpha = 0.35; blob(ctx, r, 262, 650, 196, 14, INK, 0); ctx.restore();
      // les pattes de lion de la baignoire
      [[122, -1], [402, 1]].forEach(f => {
        const x = f[0], m = f[1];
        shape(ctx, r, [[x - 15, 584], [x + 15, 584], [x + 12 + 5 * m, 616], [x + 20 * m + 10, 638], [x - 16, 640], [x - 13, 616]], GOLD, 4);
        [[-12, 636], [0, 638], [12, 636]].forEach(q => blob(ctx, r, x + q[0] + 4 * m, q[1], 7, 6, GOLD, 3));
      });
      // l'intérieur de la baignoire, derrière lui
      blob(ctx, r, 262, 468, 186, 24, '#d8cdb2', 4);
      // le corps : le peignoir de velours rouge, col châle doré, le N brodé
      grp(ctx, 262, 470, 0, 0, bob, 1, 1, () => {
        shape(ctx, r, [[166, 370], [346, 370], [380, 476], [136, 476]], ROBE, 6);
        hatch(ctx, r, 154, 430, 164, 470, 4, 16, 1.3); hatch(ctx, r, 362, 430, 352, 470, 4, 16, 1.8);
        shape(ctx, r, [[230, 372], [282, 372], [256, 438]], SNOUT, 3.5);
        shape(ctx, r, [[200, 370], [232, 370], [256, 444], [248, 476], [216, 442]], GOLD, 4);
        shape(ctx, r, [[312, 370], [280, 370], [256, 444], [264, 476], [296, 442]], GOLD, 4);
        shape(ctx, r, [[296, 404], [334, 402], [336, 438], [298, 440]], ROBE, 3);
        line(ctx, r, [[304, 432], [305, 410], [326, 432], [327, 409]], 4, GOLD, 0.3);
      });
      // la tête : grosse et ronde, le bicorne posé dessus de travers
      grp(ctx, 244, 300, 0.03 * osc(P, 1, 1.3) * live - 0.05 * P.an + 0.04 * P.st, -8, bob * 1.2 - 4 * P.act, 1, 1, () => {
        // les oreilles, qui retombent vers l'avant
        shape(ctx, r, [[176, 236], [146, 196], [150, 252], [180, 270]], PIG, 4.5); shape(ctx, r, [[170, 238], [154, 214], [158, 252]], PIG2, 0);
        shape(ctx, r, [[324, 236], [356, 196], [352, 252], [322, 270]], PIG, 4.5); shape(ctx, r, [[330, 238], [348, 214], [344, 252]], PIG2, 0);
        shape(ctx, r, ellipsePts(250, 290, 90, 82, 34), PIG, 6.5);
        ctx.save(); ctx.globalAlpha = 0.55; blob(ctx, r, 186, 316, 18, 12, PIG2, 0); blob(ctx, r, 314, 316, 18, 12, PIG2, 0); ctx.restore();
        // les yeux mi-clos, contents d'eux : à l'action, grands ouverts
        [[214, 268], [288, 268]].forEach((e, i) => {
          const op = P.act > 0.2 ? 1 : blink(P, 404 + i);
          const lid = 0.55 - 0.45 * Math.min(1, P.act * 1.6);
          const openEye = rr => {
            shape(ctx, rr, ellipsePts(e[0], e[1], 15, 10, 16), CREAM, 3.5);
            blob(ctx, rr, e[0] + 2, e[1] + 2, 5.5, 5.5, INK, 0);
            shape(ctx, rr, [[e[0] - 17, e[1] - 1], [e[0] - 15, e[1] - 10], [e[0], e[1] - 13], [e[0] + 15, e[1] - 10], [e[0] + 17, e[1] - 1], [e[0] + 17, e[1] - 12 + 20 * lid], [e[0] - 17, e[1] - 12 + 20 * lid]], PIG, 3);
          };
          if (op < 0.25) { closedLike(ctx, r, openEye, rr => line(ctx, rr, [[e[0] - 16, e[1] + 2], [e[0], e[1] + 6], [e[0] + 16, e[1] + 2]], 3.5, INK, 0.4)); return; }
          openEye(r);
        });
        // les sourcils : l'un levé, l'autre froncé
        line(ctx, r, [[196, 246], [214, 240], [232, 246]], 4, INK, 0.4); line(ctx, r, [[272, 248], [290, 248 - 6 * (1 - P.act)], [306, 240 - 4 * P.act]], 4, INK, 0.4);
        // le groin
        blob(ctx, r, 250, 312, 38, 27, SNOUT, 5);
        blob(ctx, r, 238, 312, 6.5, 10, '#6e3a3a', 0); blob(ctx, r, 262, 312, 6.5, 10, '#6e3a3a', 0);
        // la bouche : un rictus qui remonte du côté du cigare ; à l'action, un grand sourire plein de dents
        if (P.act > 0.25) { shape(ctx, r, [[204, 344], [296, 346], [282, 368], [218, 368]], '#5a2733', 3.5); for (let i = 0; i < 7; i++) shape(ctx, r, [[209 + i * 12, 345], [219 + i * 12, 345], [214 + i * 12, 355]], i === 4 ? GOLD : ENAMEL, 1.5); }
        else line(ctx, r, [[206, 344], [230, 354], [262, 356], [290, 350]], 3.5, '#5a2733', 0.5);
        // le cigare, au coin gauche de la bouche, sa bague d'or, son bout qui rougeoie
        grp(ctx, 212, 348, 0.2 + 0.25 * P.act, 0, 0, 1, 1, () => {
          shape(ctx, r, [[214, 342], [150, 340], [148, 352], [214, 356]], '#7a4a30', 3.5);
          shape(ctx, r, [[196, 341], [186, 341], [186, 354], [196, 355]], GOLD, 2);
          blob(ctx, r, 148, 346, 4.5, 6, '#4a3530', 2);
          const glow = 0.6 + 0.4 * osc(P, 1, 0.4) * live;
          ctx.save(); ctx.globalAlpha = glow; blob(ctx, r, 146, 346, 4, 5, '#f08a3a', 0); ctx.restore();
        });
        // le bicorne, de travers, galonné d'or, sa cocarde
        grp(ctx, 250, 214, -0.12 + 0.06 * P.hop * (P.act > 0 ? 1 : 0), 0, -8 * P.hop * (P.act > 0 ? 1 : 0), 1, 1, () => {
          shape(ctx, r, [[126, 222], [160, 190], [210, 168], [250, 160], [292, 168], [340, 190], [374, 222], [330, 230], [250, 238], [170, 230]], INK, 5);
          line(ctx, r, [[134, 220], [170, 228], [250, 234], [330, 228], [366, 220]], 4, GOLD, 0.4);
          shape(ctx, r, [[176, 196], [216, 128], [250, 120], [284, 128], [324, 196], [250, 186]], INK, 5);
          line(ctx, r, [[186, 190], [220, 136], [250, 128], [280, 136], [314, 190]], 3.5, GOLD, 0.4);
          blob(ctx, r, 300, 170, 15, 15, BLUE, 3); blob(ctx, r, 300, 170, 10, 10, CREAM, 2); blob(ctx, r, 300, 170, 5, 5, RED, 0);
        });
      });
      // le bras droit : il tend la couronne sur son coussin ; à l'action, il la pousse vers nous
      const up = 26 * P.act + 10 * P.an, hx = 396, hy = 356 - up + 2 * osc(P, 1, 0.6) * live;
      limb(ctx, r, [[340, 392 + bob], [404, 418 - up * 0.5], [hx, hy + 22]], 26, ROBE);
      blob(ctx, r, hx, hy + 22, 18, 9, GOLD, 4);
      shape(ctx, r, [[hx - 13, hy + 2], [hx + 13, hy + 2], [hx + 12, hy + 22], [hx - 12, hy + 22]], PIG, 4);
      // le coussin de velours, ses glands d'or, l'étiquette du prix qui pend dessous
      const cx = hx - 8, cy = hy - 6;
      { const tx = cx + 30, ty = cy + 62 + 3 * osc(P, 1, 2.1) * live;
        line(ctx, r, [[cx + 50, cy + 18], [tx + 4, ty - 14]], 2, INK, 0.3);
        shape(ctx, r, [[tx - 30, ty - 14], [tx + 26, ty - 14], [tx + 34, ty], [tx + 26, ty + 14], [tx - 30, ty + 14]], CREAM, 3);
        blob(ctx, r, tx + 22, ty, 3, 3, INK, 0);
        ctx.save(); ctx.fillStyle = INK; ctx.font = 'bold 20px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText('250', tx - 4, ty + 1); ctx.restore(); }
      shape(ctx, r, [[cx - 60, cy + 6], [cx - 46, cy - 10], [cx + 46, cy - 12], [cx + 60, cy + 4], [cx + 48, cy + 18], [cx - 48, cy + 20]], ROBE, 4.5);
      [[cx - 28, cy + 4], [cx, cy + 3], [cx + 28, cy + 2]].forEach(q => blob(ctx, r, q[0], q[1], 2.6, 2.6, GOLD, 0));
      [[cx - 60, cy + 6, -1], [cx + 60, cy + 4, 1]].forEach((q, i) => {
        const sw = 4 * osc(P, 1, i * 1.7) * live;
        line(ctx, r, [[q[0], q[1]], [q[0] + 4 * q[2] + sw, q[1] + 18]], 3, GOLD, 0.3);
        shape(ctx, r, [[q[0] + 4 * q[2] + sw - 6, q[1] + 16], [q[0] + 4 * q[2] + sw + 6, q[1] + 16], [q[0] + 4 * q[2] + sw + 8, q[1] + 32], [q[0] + 4 * q[2] + sw - 8, q[1] + 32]], GOLD, 2.6);
      });
      // la couronne de Chef, posée sur le coussin : à l'action elle s'en détache, grandit et rayonne
      { const kx = cx, ky = cy - 22 - 22 * P.act, ks = 1 + 0.22 * P.act;
        if (P.act > 0.05) rays(ctx, r, kx, ky - 8, 44, 66 + 24 * P.act, 84 + 30 * P.act, 14, CREAM, GOLD, 2.2);
        grp(ctx, kx, ky, 0, 0, 0, ks, ks, () => {
          shape(ctx, r, [[kx - 40, ky + 12], [kx - 46, ky - 26], [kx - 22, ky - 6], [kx, ky - 36], [kx + 22, ky - 6], [kx + 46, ky - 26], [kx + 40, ky + 12]], GOLD, 4.5);
          [[kx - 46, ky - 28], [kx, ky - 38], [kx + 46, ky - 28]].forEach(q => blob(ctx, r, q[0], q[1], 4.6, 4.6, GOLD, 2.4));
          blob(ctx, r, kx, ky + 2, 6.5, 6.5, RED, 2.6); blob(ctx, r, kx - 24, ky + 4, 4.5, 4.5, BLUE, 2.2); blob(ctx, r, kx + 24, ky + 4, 4.5, 4.5, BLUE, 2.2);
        });
        // l'éclat qui court sur la couronne : il naît et s'éteint une fois par seconde
        const tw = live ? Math.max(0, Math.sin(lt * TAU1)) : 0.6, sx = kx + 30, sy = ky - 20;
        ctx.save(); ctx.globalAlpha = Math.min(1, tw * 1.2 + P.act);
        const s = 4 + 9 * tw + 8 * P.act;
        shape(ctx, r, [[sx, sy - s * 1.6], [sx + s * 0.32, sy - s * 0.32], [sx + s * 1.6, sy], [sx + s * 0.32, sy + s * 0.32], [sx, sy + s * 1.6], [sx - s * 0.32, sy + s * 0.32], [sx - s * 1.6, sy], [sx - s * 0.32, sy - s * 0.32]], CREAM, 2);
        ctx.restore(); }
      // la baignoire : émail crème, rebord roulé, un bandeau d'or et le médaillon au N ; les bulletins et les pièces débordent
      shape(ctx, r, [[70, 474], [454, 474], [446, 540], [420, 578], [380, 594], [144, 594], [104, 578], [78, 540]], ENAMEL, 6);
      shape(ctx, r, [[80, 496], [444, 496], [442, 510], [82, 510]], GOLD, 2.6);
      hatch(ctx, r, 104, 556, 150, 586, 5, 14, 2.4); hatch(ctx, r, 420, 556, 380, 586, 5, 14, 0.8);
      blob(ctx, r, 262, 546, 30, 30, GOLD, 4); blob(ctx, r, 262, 546, 22, 22, ROBE, 2.6);
      line(ctx, r, [[252, 558], [253, 535], [271, 558], [272, 534]], 4, GOLD, 0.3);
      [-1, 1].forEach(m => { for (let k = 0; k < 4; k++) { const a = Math.PI / 2 + m * (0.5 + k * 0.42), x = 262 + Math.cos(a) * 40, y = 546 + Math.sin(a) * 36; blob(ctx, r, x, y, 7, 4, GREEN, 2); } });
      shape(ctx, r, [[62, 466], [462, 466], [462, 482], [62, 482]], ENAMEL, 5);
      // les bulletins entassés sur le rebord, croix rouges ou cases vides, et les pièces d'or
      const BAL = [[150, 456, 0.25], [178, 448, -0.15], [330, 452, -0.25], [362, 448, 0.15], [394, 458, -0.4], [428, 452, 0.25]];
      BAL.forEach((b, i) => grp(ctx, b[0], b[1], b[2], 0, 0, 1, 1, () => {
        shape(ctx, r, [[b[0] - 18, b[1] - 12], [b[0] + 18, b[1] - 12], [b[0] + 18, b[1] + 12], [b[0] - 18, b[1] + 12]], CREAM, 2.6);
        if (i % 2) { line(ctx, r, [[b[0] - 7, b[1] - 6], [b[0] + 7, b[1] + 6]], 3, RED, 0.3); line(ctx, r, [[b[0] + 7, b[1] - 6], [b[0] - 7, b[1] + 6]], 3, RED, 0.3); }
        else { shape(ctx, r, [[b[0] - 6, b[1] - 6], [b[0] + 6, b[1] - 6], [b[0] + 6, b[1] + 6], [b[0] - 6, b[1] + 6]], null, 2); }
      }));
      [[238, 462], [300, 460], [446, 468], [380, 468]].forEach(q => { blob(ctx, r, q[0], q[1], 11, 8, GOLD, 3); blob(ctx, r, q[0], q[1], 5, 3.5, null, 1.6); });
      // le bras gauche, posé sur le rebord ; la patte et ses deux sabots pendent dehors
      limb(ctx, r, [[170, 392 + bob], [118, 430], [96, 468]], 26, ROBE);
      blob(ctx, r, 94, 474, 18, 9, GOLD, 4);
      shape(ctx, r, [[80, 478], [108, 478], [106, 506], [82, 506]], PIG, 4); line(ctx, r, [[94, 492], [94, 506]], 3, INK, 0.3);
      shape(ctx, r, [[80, 504], [93, 504], [93, 518], [80, 516]], HOOF, 3); shape(ctx, r, [[95, 504], [108, 504], [108, 516], [95, 518]], HOOF, 3);
      // le canard en caoutchouc couronné, sur le rebord, qui se dandine
      grp(ctx, 214, 462, 0.12 * osc(P, 1, 2.6) * live, 0, -2 * Math.abs(osc(P, 1, 2.6)) * live, 1, 1, () => {
        blob(ctx, r, 214, 448, 20, 14, GOLD, 3.5); blob(ctx, r, 204, 428, 11, 11, GOLD, 3.5);
        shape(ctx, r, [[196, 428], [182, 430], [194, 436]], '#e07a2a', 2.2); blob(ctx, r, 202, 424, 2.2, 2.2, INK, 0);
        shape(ctx, r, [[194, 418], [194, 408], [199, 412], [203, 405], [207, 412], [212, 408], [212, 418]], GOLD, 2);
      });
      // la fumée du cigare : trois bouffées qui montent, grossissent et s'effacent ; la boucle se referme sans saut
      for (let i = 0; i < 3; i++) {
        const ph = ((lt * (live ? 1 : 0)) + i / 3) % 1, a = Math.sin(ph * Math.PI);
        const sxp = 136 - 22 * ph + 6 * Math.sin(ph * TAU1 + i), syp = 330 - 150 * ph - 30 * P.act;
        ctx.save(); ctx.globalAlpha = 0.85 * a; blob(ctx, r, sxp, syp, 9 + 14 * ph, 7 + 10 * ph, CREAM, 3); ctx.restore();
      }
      // à l'action : des bulletins s'envolent de la baignoire, de part et d'autre
      if (P.act > 0.05) [[120, -1, -0.6, 150], [176, -1, 0.5, 210], [360, 1, -0.4, 200], [420, 1, 0.7, 140]].forEach(b => {
        const u = Math.min(1, P.act * 1.15), x = b[0] + b[1] * 34 * u, y = 446 - b[3] * u;
        grp(ctx, x, y, b[2] * u * 3, 0, 0, 1, 1, () => {
          shape(ctx, r, [[x - 16, y - 11], [x + 16, y - 11], [x + 16, y + 11], [x - 16, y + 11]], CREAM, 2.6);
          line(ctx, r, [[x - 6, y - 5], [x + 6, y + 5]], 3, RED, 0.3); line(ctx, r, [[x + 6, y - 5], [x - 6, y + 5]], 3, RED, 0.3);
        });
      });
    });
  }
  const ALL = { rat: rat, crapaud: toad, hibou: owl, serpent: snake, gabriel: gabriel, roue: wheel, seraphin: seraph, cherubin: cherub, melchisedech: melchisedech, possede: possessed, affame: hungry, clairon: bugle, choriste: chorister, greffier: clerk, voix: voice, delta: delta, pendu: hanged, amoureux: lovers, papesse: popess, tablee: supper, lune: moon, justice: justice, taupe: mole, colporteur: peddler,
    epouvantail: scarecrow, moissonneur: reaper, eclusier: lockkeeper, luminaire: lamp, jardinier: gardener, raccrocheur: rehanger, piquet: stake, reflet: mirror, harpe: harp, braise: emberA, guetteur: watcher, guichetier: teller, tamponneur: stamper, oeil_ferme: sleeper, convive: guest, blanc: blank };
  ALL.poisson = fish; ALL.chien = dog;
  ALL.diable = devil;   // le Diable de la chambre 145 (planche flip_diable)
  ALL.napoleon = napoleon;   // Napoléon de la Suite présidentielle (planche flip_napoleon)
  ALL.main = (c, P) => godHand(c, P, 5); ALL.main_4 = (c, P) => godHand(c, P, 4); ALL.main_3 = (c, P) => godHand(c, P, 3); ALL.main_2 = (c, P) => godHand(c, P, 2); ALL.main_poing = (c, P) => godHand(c, P, 1); ALL.main_index = (c, P) => godHand(c, P, 'index');
  window.cardNames = Object.keys(ALL);
  // les porteurs du Fez : même carte, le chapeau remplacé (planches flip_<nom>_fez)
  window.fezNames = ['rat', 'crapaud', 'hibou', 'serpent', 'melchisedech'].map(k => k + '_fez');
  ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien', 'melchisedech'].forEach(k => { const base = ALL[k]; ALL[k + '_fez'] = (ctx, P) => { FEZ = 1; try { base(ctx, P); } finally { FEZ = 0; } }; });
  // les Chefs à vie : même carte, le bicorne de Napoléon à la place du chapeau (planches flip_<nom>_bicorne ; il passe avant le Fez)
  window.bicorneNames = ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'].map(k => { const base = ALL[k], name = k + '_bicorne';
    ALL[name] = (ctx, P) => { FEZ = 1; BICORNE = 1; try { base(ctx, P); } finally { FEZ = 0; BICORNE = 0; } }; return name; });
  // La forme démoniaque (la Révélation, demande de Loïc du 9 décembre : le possédé révélé combat la table « sous sa forme démoniaque ») :
  // la même carte, arcane XV, ciel rouge, corps sombre, cornes à la place du chapeau, yeux jaunes fendus. Planches flip_<classe>_demon.
  window.demonNames = ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'].map(k => { const base = ALL[k], name = k + '_demon';
    ALL[name] = (ctx, P) => { const keep = [BLUE, GREEN, FLESH, RED]; DEMON = 1; BLUE = '#2f2838'; GREEN = '#3d3448'; FLESH = '#6f6878'; RED = '#5a2733';
      try { base(ctx, P); } finally { DEMON = 0; BLUE = keep[0]; GREEN = keep[1]; FLESH = keep[2]; RED = keep[3]; } }; return name; });
  // les prisonniers de Guantanamen : même héros, en pyjama rayé dans sa cellule (planches flip_<classe>_prison)
  window.prisonNames = ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'].map(k => { const base = ALL[k], name = k + '_prison';
    ALL[name] = (ctx, P) => { PRISON = 1; STRIPE = prisonCloth(ctx, ((P && P.f) || 0) % 3); try { base(ctx, P); } finally { PRISON = 0; STRIPE = null; } }; return name; });
  // la Forge du Crapaud : même carte, l'épée de plus en plus grande (planches flip_crapaud_forge1 à 4 ; 0 = la carte normale)
  window.forgeNames = [1, 2, 3, 4].map(t => { const base = ALL.crapaud, name = 'crapaud_forge' + t; ALL[name] = (ctx, P) => { FORGE = t; try { base(ctx, P); } finally { FORGE = 0; } }; return name; });
  // les héros enlevés par l'ovni : même carte, un membre en fer-blanc et l'ancien à leurs pieds (planches flip_<nom>_robot<membre>, et flip_<nom>_fez_robot<membre>)
  // Le Hibou n'a qu'un bras visible (0) et une patte à gauche ou à droite (2, 3) ; le Serpent n'a que sa queue (0).
  // Le Poisson n'a que sa nageoire (0) ; le Chien, ses quatre pattes (0 et 1 devant, 2 et 3 derrière).
  const ROBOTS = { rat: [0, 1, 2, 3], crapaud: [0, 1, 2, 3], hibou: [0, 2, 3], serpent: [0], poisson: [0], chien: [0, 1, 2, 3] };
  window.robotNames = [];
  Object.keys(ROBOTS).forEach(k => ROBOTS[k].forEach(m => ['', '_fez'].forEach(fz => {
    const base = ALL[k + fz], name = k + fz + '_robot' + m;
    ALL[name] = (ctx, P) => { ROBOT = m; try { base(ctx, P); } finally { ROBOT = -1; } };
    window.robotNames.push(name);
  })));
  // Le Hibou en Ombre (Loïc, 24 décembre) : la même carte, geste pour geste, aux couleurs de ses cartes <id>_ombre. L'écran échange les deux
  // planches quand il change de forme (UI/CombatScreen.OwlShadow.cs) ; il en faut une par tenue qu'il peut porter en combat.
  const OMB = { sky: '#786c98', ground: '#4d4270', cap: '#8d8790', belly: '#45424d', robe: '#23202a', column: '#372b57', skin: '#8d8790', tuft: '#23202a' };
  window.shadowNames = ['hibou', 'hibou_fez', 'hibou_bicorne', 'hibou_robot0', 'hibou_robot2', 'hibou_robot3'].map(k => { const base = ALL[k], name = k + '_ombre';
    ALL[name] = (ctx, P) => { const keep = [BLUE, GREEN, FLESH, RED]; OMBRE = 1; BLUE = OMB.column; GREEN = OMB.tuft; FLESH = OMB.skin; RED = OMB.robe;
      try { base(ctx, P); } finally { OMBRE = 0; BLUE = keep[0]; GREEN = keep[1]; FLESH = keep[2]; RED = keep[3]; } }; return name; });
  // ---------- Les cartes des événements votés : un lieu, un objet, un détail qui dérange. Repos seulement. ----------
  const SKY = '#f1e7cf', NIGHT = '#45424d';
  function ground(ctx, r, y, fill) { shape(ctx, r, [[30, y], [482, y - 4], [482, 700], [30, 700]], fill || YELLOW, 5); hatch(ctx, r, 70, y + 44, 440, y + 48, 14, 24, 0.5); }
  function evBalance(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, tilt = 0.07 * Math.sin(P.t * 1) * live;
    card(ctx, 701, ' ', 'LA BALANCE', SKY, r => {
      ground(ctx, r, 590);
      shape(ctx, r, [[244, 220], [268, 220], [276, 590], [236, 590]], INK, 4); shape(ctx, r, [[196, 590], [316, 590], [336, 620], [176, 620]], RED, 5);
      const ax = 256, ay = 226, L = 168, c = Math.cos(tilt), s = Math.sin(tilt), lx = ax - L * c, ly = ay - L * s, rx = ax + L * c, ry = ay + L * s;
      line(ctx, r, [[lx, ly], [rx, ry]], 12, INK, 0); line(ctx, r, [[lx, ly], [rx, ry]], 6, YELLOW, 0);
      [[lx, ly], [rx, ry]].forEach((p, i) => { line(ctx, r, [[p[0], p[1]], [p[0] - 52, p[1] + 150]], 2.5, INK, 0.3); line(ctx, r, [[p[0], p[1]], [p[0] + 52, p[1] + 150]], 2.5, INK, 0.3);
        shape(ctx, r, [[p[0] - 66, p[1] + 150], [p[0] + 66, p[1] + 150], [p[0] + 44, p[1] + 176], [p[0] - 44, p[1] + 176]], i ? BLUE : RED, 5); });
      blob(ctx, r, ax, ay, 26, 26, CREAM, 5); almond(ctx, r, ax, ay, 19, 11, RED, 0, 1, blink(P, 3));
      blob(ctx, r, 256, 640, 20, 13, CREAM, 4); line(ctx, r, [[246, 636], [262, 640]], 2, INK, 0.3);
      shape(ctx, r, [[366, 470], [456, 470], [456, 524], [366, 524]], CREAM, 4); line(ctx, r, [[410, 524], [410, 590]], 4, INK, 0.3); [484, 498, 512].forEach((y, i) => line(ctx, r, [[378, y], [444 - i * 14, y]], 2.2, INK, 0.3));
    });
  }
  function evArc(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, pu = 1 + 0.03 * Math.sin(P.t * 2) * live;
    card(ctx, 702, ' ', 'L\'ARC', SKY, r => {
      rays(ctx, r, 256, 600, 150 * pu, 250 * pu, 290 * pu, 16, YELLOW, YELLOW, 2);
      ground(ctx, r, 600, GREEN);
      [[250, RED], [214, YELLOW], [178, BLUE], [142, GREEN], [106, RED], [70, YELLOW], [34, SKY]].forEach((b, i) => { const pts = []; for (let k = 0; k <= 20; k++) { const a = Math.PI * (1 + k / 20); pts.push([256 + b[0] * Math.cos(a), 600 + b[0] * 1.5 * Math.sin(a)]); } pts.push([256 + b[0], 610], [256 - b[0], 610]); shape(ctx, r, pts, b[1], i === 6 ? 4 : 3.5); });
      // un morceau manque déjà
      shape(ctx, r, [[372, 300], [446, 318], [426, 392], [356, 366]], SKY, 0); line(ctx, r, [[372, 300], [384, 322], [366, 338], [380, 356], [356, 366]], 3, INK, 1); line(ctx, r, [[446, 318], [434, 344], [448, 364], [426, 392]], 3, INK, 1);
      { const u = live ? (P.t / Math.PI) % 1 : 0, k = live ? Math.min(1, u / 0.15, (1 - u) / 0.15) : 1;
        ctx.save(); ctx.globalAlpha *= Math.min(1, 2 * k); blob(ctx, r, 404, 420 + 120 * u * u, Math.max(0.5, 5 * k), Math.max(0.5, 8 * k), RED, 2); ctx.restore(); }
      blob(ctx, r, 256, 606, 22, 8, CREAM, 3);
    });
  }
  function evChamp(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sw = Math.sin(P.t * 2) * live;
    card(ctx, 703, ' ', 'LE CHAMP', SKY, r => {
      blob(ctx, r, 396, 190, 34, 34, RED, 5);
      ground(ctx, r, 520);
      for (let i = 0; i < 15; i++) { const x = 56 + i * 29, b = 6 * Math.sin(P.t * 2 + i * 0.7) * live; line(ctx, r, [[x, 560], [x + b * 0.5, 500], [x + b, 452]], 2.5, INK, 0.3); feather(ctx, r, x + b, 452, -90 + b * 2, 34, 9, YELLOW, 2.5); }
      // les habits, debout tout seuls, les bras en croix : personne dedans
      line(ctx, r, [[256, 250], [256, 600]], 5, INK, 0.3);
      shape(ctx, r, [[92, 300 + 4 * sw], [420, 300 - 4 * sw], [420, 338 - 4 * sw], [306, 348], [314, 520], [198, 520], [206, 348], [92, 338 + 4 * sw]], RED, 6);
      line(ctx, r, [[256, 350], [256, 518]], 3, INK, 0.3); [380, 420, 460].forEach(y => blob(ctx, r, 256, y, 5, 5, YELLOW, 2));
      shape(ctx, r, [[236, 296], [276, 296], [270, 322], [242, 322]], INK, 0);
      shape(ctx, r, [[92, 300 + 4 * sw], [70, 340 + 10 * sw], [92, 338 + 4 * sw]], INK, 0); shape(ctx, r, [[420, 300 - 4 * sw], [444, 344 - 10 * sw], [420, 338 - 4 * sw]], INK, 0);
      shape(ctx, r, [[196, 262 + 3 * sw], [316, 262 + 3 * sw], [296, 248 + 3 * sw], [286, 196 + 3 * sw], [226, 196 + 3 * sw], [216, 248 + 3 * sw]], BLUE, 5);
      for (let i = 0; i < 14; i++) { const x = 44 + i * 32, b = 7 * Math.sin(P.t * 2 + i) * live; line(ctx, r, [[x, 690], [x + b * 0.5, 620], [x + b, 566]], 3, INK, 0.3); feather(ctx, r, x + b, 566, -90 + b * 2, 42, 11, YELLOW, 3); }
    });
  }
  function evTrou(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, g = 1 + 0.04 * Math.sin(P.t * 1) * live;
    card(ctx, 704, ' ', 'LE TROU', SKY, r => {
      [150, 190, 230, 590, 630].forEach((y, i) => line(ctx, r, [[70, y], [440 - (i % 3) * 50, y]], 2.2, '#b9ac8f', 0.3));
      const pts = []; for (let k = 0; k < 18; k++) { const a = k / 18 * Math.PI * 2, rr = (118 + 26 * Math.sin(k * 2.3) + 10 * Math.sin(k * 5.1)) * g; pts.push([256 + rr * 1.2 * Math.cos(a), 410 + rr * Math.sin(a)]); }
      shape(ctx, r, pts, INK, 7);
      almond(ctx, r, 204, 372, 26, 15, YELLOW, -0.1, 1, blink(P, 2)); almond(ctx, r, 308, 372, 26, 15, YELLOW, 0.1, 1, blink(P, 2));
      { const m = []; for (let k = 0; k <= 10; k++) { const u = k / 10; m.push([176 + 160 * u, 430 + 46 * Math.sin(Math.PI * u)]); } for (let k = 10; k >= 0; k--) { const u = k / 10; m.push([176 + 160 * u, 430 + 16 * Math.sin(Math.PI * u)]); } shape(ctx, r, m, CREAM, 3); for (let k = 1; k < 8; k++) line(ctx, r, [[176 + 20 * k, 432 + 16 * Math.sin(Math.PI * k / 8)], [176 + 20 * k, 432 + 44 * Math.sin(Math.PI * k / 8)]], 2, INK, 0.2); }
      // la gomme, et ses miettes
      ctx.save(); ctx.translate(396, 214); ctx.rotate(0.5); shape(ctx, r, [[-44, -22], [44, -22], [44, 22], [-44, 22]], RED, 5); shape(ctx, r, [[-44, -22], [-6, -22], [-6, 22], [-44, 22]], BLUE, 4); ctx.restore();
      [[330, 262], [352, 280], [318, 290], [366, 258], [300, 270]].forEach(c => blob(ctx, r, c[0], c[1], 5, 3, RED, 1.5));
      line(ctx, r, [[256, 96], [256, 300]], 2.5, INK, 0.5); blob(ctx, r, 256, 304, 7, 7, CREAM, 3);
    });
  }
  function evGamelle(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0;
    card(ctx, 705, ' ', 'LA GAMELLE', SKY, r => {
      ground(ctx, r, 560, '#d8ccb0');
      for (let i = 0; i < 3; i++) { const pts = []; for (let k = 0; k <= 8; k++) { const u = k / 8; pts.push([206 + i * 50 + 12 * Math.sin(u * 6 + P.t * 2 + i) * (live || 1), 440 - 190 * u]); } line(ctx, r, pts, 3, '#b9ac8f', 0.3); }
      blob(ctx, r, 256, 470, 120, 30, FLESH, 5); for (let i = 0; i < 6; i++) blob(ctx, r, 180 + i * 30, 462 + (i % 2) * 8, 13, 9, RED, 2.5);
      shape(ctx, r, [[120, 470], [392, 470], [420, 590], [92, 590]], RED, 6);
      shape(ctx, r, [[176, 506], [336, 506], [336, 560], [176, 560]], CREAM, 4); line(ctx, r, [[190, 524], [214, 540], [232, 520], [256, 544], [280, 522], [322, 536]], 3, INK, 1.5); line(ctx, r, [[190, 550], [300, 550]], 2, INK, 0.3);
      // une laisse, coupée
      line(ctx, r, [[420, 600], [450, 620], [430, 648], [470, 660]], 5, INK, 0.5); blob(ctx, r, 420, 600, 9, 9, YELLOW, 3);
      const fx = 256 + 110 * Math.cos(P.t * 2) * (live || 0.6), fy = 330 + 40 * Math.sin(P.t * 4) * live; blob(ctx, r, fx, fy, 5, 4, INK, 0); line(ctx, r, [[fx - 8, fy - 6], [fx, fy], [fx + 8, fy - 6]], 1.6, INK, 0.2);
    });
  }
  function evGuichet(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0;
    card(ctx, 706, ' ', 'LE GUICHET', SKY, r => {
      ground(ctx, r, 620, '#d8ccb0');
      shape(ctx, r, [[86, 170], [426, 170], [426, 620], [86, 620]], BLUE, 6);
      shape(ctx, r, [[120, 130], [392, 130], [392, 184], [120, 184]], CREAM, 5); ctx.fillStyle = INK; ctx.font = 'bold 21px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; ctx.fillText('PRENEZ UN NUMÉRO', 256, 158);
      shape(ctx, r, [[136, 220], [376, 220], [376, 440], [136, 440]], NIGHT, 6);
      almond(ctx, r, 256, 326, 58, 34, RED, 0, 1, blink(P, 5)); for (let i = 0; i < 4; i++) line(ctx, r, [[166 + i * 60, 220], [166 + i * 60, 440]], 2.5, INK, 0.2);
      shape(ctx, r, [[112, 440], [400, 440], [416, 474], [96, 474]], YELLOW, 5);
      shape(ctx, r, [[222, 500], [290, 500], [290, 572], [222, 572]], CREAM, 4); ctx.fillStyle = RED; ctx.font = 'bold 34px Georgia, "DejaVu Serif", serif'; ctx.fillText('81', 256, 538);
      const dy = 6 * Math.sin(P.t * 2) * live; shape(ctx, r, [[322, 452 + dy * 0.2], [380, 446 + dy * 0.2], [384, 468], [326, 474]], CREAM, 3); line(ctx, r, [[332, 460], [372, 456]], 2, INK, 0.2);
    });
  }
  function evMarteau(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, tr = 0.012 * Math.sin(P.t * 9) * live * (Math.sin(P.t * 1) > 0.6 ? 1 : 0);
    card(ctx, 707, ' ', 'LE MARTEAU', SKY, r => {
      ground(ctx, r, 580, GREEN);
      shape(ctx, r, [[150, 470], [362, 470], [384, 640], [128, 640]], FLESH, 6); blob(ctx, r, 256, 470, 106, 26, CREAM, 5); ring(ctx, r, 256, 470, 70, 17, 62, 14, INK, 0); ring(ctx, r, 256, 470, 36, 9, 30, 7, INK, 0);
      [[176, 520], [216, 560], [300, 530], [336, 590]].forEach(c => line(ctx, r, [[c[0], c[1]], [c[0] + 4, c[1] + 40]], 2.2, INK, 0.3));
      ctx.save(); ctx.translate(256, 452); ctx.rotate(-0.3 + tr);
      shape(ctx, r, [[-11, 0], [11, 0], [9, -230], [-9, -230]], YELLOW, 5);
      shape(ctx, r, [[-96, -306], [96, -306], [96, -218], [-96, -218]], RED, 7); shape(ctx, r, [[-96, -306], [-66, -306], [-66, -218], [-96, -218]], YELLOW, 4); shape(ctx, r, [[66, -306], [96, -306], [96, -218], [66, -218]], YELLOW, 4);
      almond(ctx, r, 0, -262, 26, 14, CREAM, 0, 1, blink(P, 4)); ctx.restore();
      line(ctx, r, [[300, 474], [326, 468], [340, 480]], 2.2, INK, 0.3);
    });
  }
  function evOnction(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, dy = ((P.t / (Math.PI / 2)) % 1), pu = 1 + 0.04 * Math.sin(P.t * 2) * live;
    card(ctx, 708, ' ', 'L\'ONCTION', SKY, r => {
      rays(ctx, r, 276, 300, 120 * pu, 190 * pu, 230 * pu, 14, YELLOW, RED, 2.5);
      ground(ctx, r, 600, RED);
      ctx.save(); ctx.translate(276, 300); ctx.rotate(-2.2);
      shape(ctx, r, [[-22, -150], [22, -150], [22, -96], [58, -60], [58, 96], [-58, 96], [-58, -60], [-22, -96]], '#cfe0d8', 6);
      shape(ctx, r, [[-52, -20], [52, -20], [52, 90], [-52, 90]], YELLOW, 3); shape(ctx, r, [[-26, -176], [26, -176], [26, -148], [-26, -148]], FLESH, 4);
      ctx.restore();
      const hx = 134, hy = 400; blob(ctx, r, hx, hy + 14, 9, 12, YELLOW, 3);
      if (live) { const k = Math.min(1, dy / 0.15, (1 - dy) / 0.1); ctx.save(); ctx.globalAlpha *= Math.min(1, 2 * k); blob(ctx, r, hx, hy + 34 + 160 * dy * dy, Math.max(0.5, 8 * k), Math.max(0.5, (12 + 6 * dy) * k), YELLOW, 3); ctx.restore(); }
      blob(ctx, r, 134, 612, 40 + 6 * Math.sin(P.t * 4) * live, 10, YELLOW, 3);
      // un front attend : juste un bandeau de lin plié
      shape(ctx, r, [[290, 590], [430, 584], [436, 620], [296, 628]], CREAM, 4); line(ctx, r, [[300, 606], [430, 600]], 2, INK, 0.3);
    });
  }
  function evGarde(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, fl = 1 + 0.08 * Math.sin(P.t * 7) * live;
    card(ctx, 709, ' ', 'LE TOUR DE GARDE', NIGHT, r => {
      // le rideau qui tombe
      for (let i = 0; i < 8; i++) { const x = 40 + i * 56, d = 8 * Math.sin(P.t * 1 + i) * live; shape(ctx, r, [[x, 90], [x + 58, 90], [x + 58, 250 + d + (i % 2) * 16], [x + 29, 272 + d + (i % 2) * 16], [x, 250 + d + (i % 2) * 16]], RED, 4); }
      shape(ctx, r, [[30, 590], [482, 586], [482, 700], [30, 700]], '#2c2a33', 5);
      // la lanterne
      rays(ctx, r, 256, 520, 40 * fl, 86 * fl, 110 * fl, 12, YELLOW, YELLOW, 2);
      shape(ctx, r, [[236, 486], [276, 486], [284, 560], [228, 560]], YELLOW, 5); shape(ctx, r, [[230, 474], [282, 474], [276, 488], [236, 488]], INK, 3); line(ctx, r, [[256, 474], [256, 452]], 3, CREAM, 0.3); shape(ctx, r, [[224, 560], [288, 560], [292, 574], [220, 574]], INK, 3);
      // trois qui dorment
      [[110, 610, BLUE], [392, 606, GREEN], [330, 646, CREAM]].forEach((s, i) => { const br = 3 * Math.sin(P.t * 2 + i * 2) * live; blob(ctx, r, s[0], s[1], 54, 20 + br, s[2], 5); line(ctx, r, [[s[0] - 26, s[1] - 4], [s[0] - 12, s[1] - 1]], 2.5, INK, 0.2); });
      ctx.fillStyle = CREAM; ctx.font = 'bold 22px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; const zz = ((P.t / Math.PI) % 1); ctx.globalAlpha = live ? Math.min(1, zz / 0.15) * (1 - zz) : 1; ctx.fillText('z', 150 + 20 * zz, 570 - 50 * zz); ctx.fillText('z', 430 + 14 * zz, 566 - 40 * zz); ctx.globalAlpha = 1;
      // celui qui veille : on ne voit que ses yeux
      almond(ctx, r, 230, 350, 20, 12, YELLOW, 0, 1, blink(P, 8)); almond(ctx, r, 286, 350, 20, 12, YELLOW, 0, 1, blink(P, 8));
      // et, dans le rideau, un œil de trop
      almond(ctx, r, 410, 214, 13, 8, CREAM, 0.2, 1, blink(P, 9));
    });
  }
  function evFouille(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, on = !live || Math.sin(P.t * 5) > 0;
    card(ctx, 710, ' ', 'LA FOUILLE', SKY, r => {
      ground(ctx, r, 590, '#d8ccb0');
      shape(ctx, r, [[120, 180], [392, 180], [392, 600], [336, 600], [336, 240], [176, 240], [176, 600], [120, 600]], BLUE, 7);
      blob(ctx, r, 256, 168, 22, 16, on ? RED : CREAM, 5);
      if (live) { const rz = rr => rays(ctx, rr, 256, 164, 26, 44, 54, 9, RED, RED, 2); if (on) rz(r); else closedLike(ctx, r, rz, () => {}); }
      almond(ctx, r, 148, 300, 15, 9, CREAM, 1.57, 1, blink(P, 1)); almond(ctx, r, 364, 300, 15, 9, CREAM, 1.57, 1, blink(P, 2));
      // les poches vidées, devant tout le monde
      blob(ctx, r, 96, 640, 13, 13, YELLOW, 3); blob(ctx, r, 124, 656, 13, 13, YELLOW, 3);
      line(ctx, r, [[190, 646], [236, 646]], 5, INK, 0.2); blob(ctx, r, 184, 646, 11, 11, null, 4); line(ctx, r, [[224, 646], [224, 658]], 4, INK, 0.2); line(ctx, r, [[236, 646], [236, 660]], 4, INK, 0.2);
      ctx.save(); ctx.translate(300, 648); ctx.rotate(-0.2); shape(ctx, r, [[-22, -30], [22, -30], [22, 30], [-22, 30]], CREAM, 4); almond(ctx, r, 0, 0, 13, 8, RED, 0, 1, 1); ctx.restore();
      shape(ctx, r, [[366, 634], [384, 634], [382, 650], [378, 664], [375, 652], [372, 664], [368, 650]], CREAM, 3);
      blob(ctx, r, 430, 650, 16, 10, RED, 3); line(ctx, r, [[420, 646], [440, 654]], 2, INK, 0.2);
    });
  }
  // ----- Le Fez (événement unique) : un portemanteau tout seul, un fez rouge à gland noir -----
  // x, y : milieu du bas du chapeau ; s : largeur du bas ; sw : balancement du gland (en pixels)
  // ----- Le bicorne de Napoléon (19 décembre) : le Chef à vie le porte à la place de son chapeau, comme le Fez -----
  // mêmes repères que fez() : x, y = milieu du bas du chapeau ; s = largeur de la tête ; sw : la cocarde et le plumet suivent le balancement
  function bicorne(ctx, r, x, y, s, sw) {
    const k = s * 1.72 / 248, lw = Math.max(2.5, 5 * k), q = (px, py) => [x + (px - 250) * k, y + (py - 236) * k];
    const tilt = -0.10 + (sw || 0) * 0.004;
    ctx.save(); ctx.translate(x, y); ctx.rotate(tilt); ctx.translate(-x, -y);
    // le bord relevé, d'une corne à l'autre
    shape(ctx, r, [[126, 222], [160, 190], [210, 168], [250, 160], [292, 168], [340, 190], [374, 222], [330, 230], [250, 238], [170, 230]].map(p => q(p[0], p[1])), INK, lw);
    line(ctx, r, [[134, 220], [170, 228], [250, 234], [330, 228], [366, 220]].map(p => q(p[0], p[1])), Math.max(2, 4 * k), YELLOW, 0.4);
    // la calotte
    shape(ctx, r, [[176, 196], [216, 128], [250, 120], [284, 128], [324, 196], [250, 186]].map(p => q(p[0], p[1])), INK, lw);
    line(ctx, r, [[186, 190], [220, 136], [250, 128], [280, 136], [314, 190]].map(p => q(p[0], p[1])), Math.max(1.8, 3.5 * k), YELLOW, 0.4);
    // la cocarde
    const c = q(300, 170);
    blob(ctx, r, c[0], c[1], 15 * k, 15 * k, BLUE_COCARDE, Math.max(1.5, 3 * k)); blob(ctx, r, c[0], c[1], 10 * k, 10 * k, CREAM, Math.max(1, 2 * k)); blob(ctx, r, c[0], c[1], 5 * k, 5 * k, RED_COCARDE, 0);
    ctx.restore();
  }
  function fez(ctx, r, x, y, s, sw, fill) {
    if (BICORNE && !fill) { bicorne(ctx, r, x, y, s, sw); return; }
    const lw = Math.max(2.5, s * 0.065);
    shape(ctx, r, [[x - s * 0.5, y], [x - s * 0.37, y - s * 0.78], [x + s * 0.37, y - s * 0.78], [x + s * 0.5, y]], fill || RED, lw);
    const a = [x, y - s * 0.78], b = [x + s * 0.5, y - s * 1.0], c = [x + s * 0.66 + sw, y - s * 0.26], pts = [];
    for (let i = 0; i <= 8; i++) { const u = i / 8, v = 1 - u; pts.push([v * v * a[0] + 2 * u * v * b[0] + u * u * c[0], v * v * a[1] + 2 * u * v * b[1] + u * u * c[1]]); }
    line(ctx, r, pts, Math.max(2, s * 0.045), INK, 0.12);
    blob(ctx, r, c[0], c[1] + s * 0.12, s * 0.075, s * 0.16, INK, 0);
    blob(ctx, r, x, y - s * 0.78, s * 0.06, s * 0.035, INK, 0);
  }
  function evFezCard(ctx, P, empty) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sw = 9 * Math.sin(P.t * 2) * live, sw2 = 7 * Math.sin(P.t * 2 + 2.2) * live;
    card(ctx, 731, ' ', 'LE FEZ', SKY, r => {
      ground(ctx, r, 590, '#d8ccb0');
      // l'ombre du portemanteau : elle a des épaules, et elle garde son chapeau même quand le crochet est vide
      ctx.save(); ctx.translate(258, 606); ctx.rotate(0.19); ctx.globalAlpha = 0.42;
      shape(ctx, r, [[0, -4], [74, -5], [84, -12], [128, -30], [136, -8], [136, 8], [128, 30], [84, 12], [74, 5], [0, 4]], NIGHT, 0);
      blob(ctx, r, 154, 0, 19, 17, NIGHT, 0);
      shape(ctx, r, [[168, -16], [198, -12], [198, 12], [168, 16]], NIGHT, 0);
      line(ctx, r, [[198, -4], [210, -14], [206 + sw2 * 0.4, -26 + sw2 * 0.5]], 3, NIGHT, 0.1);
      ctx.globalAlpha = 1; almond(ctx, r, 152, 0, 10, 6, CREAM, 1.57, 1, blink(P, 5));
      ctx.restore();
      // le portemanteau : un pied, un mât, quatre crochets
      shape(ctx, r, [[250, 600], [250, 250], [262, 250], [262, 600]], NIGHT, 4);
      line(ctx, r, [[256, 560], [196, 606]], 6, INK, 0.2); line(ctx, r, [[256, 560], [316, 606]], 6, INK, 0.2); line(ctx, r, [[256, 566], [256, 612]], 6, INK, 0.2);
      [[-1, 312], [1, 312], [-1, 356], [1, 356]].forEach(h => line(ctx, r, [[256, h[1]], [256 + h[0] * 34, h[1] - 6], [256 + h[0] * 46, h[1] - 26]], 5, INK, 0.15));
      blob(ctx, r, 256, 246, 10, 8, NIGHT, 3);
      // un ticket de vestiaire oublié à un crochet
      line(ctx, r, [[210, 330], [206, 356]], 2, INK, 0.1);
      ctx.save(); ctx.translate(204, 378); ctx.rotate(0.08 + 0.05 * Math.sin(P.t * 1) * live); shape(ctx, r, [[-17, -22], [17, -22], [17, 22], [-17, 22]], CREAM, 3); lab(ctx, 'N°', 0, -9, 11); lab(ctx, '33', 0, 8, 17, RED); ctx.restore();
      if (!empty) fez(ctx, r, 256, 240, 104, sw);
    });
  }
  function evFez(ctx, P) { evFezCard(ctx, P, false); }
  function evFezVide(ctx, P) { evFezCard(ctx, P, true); }
  // ----- Les Backrooms (événement rare, 10 décembre) : papier peint jaune, néons, trois portes, et une ombre que personne ne projette -----
  function evBackrooms(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0;
    // le néon du milieu grésille : il s'éteint par à-coups
    const on = !live || (Math.sin(P.t * 11) > -0.2 && Math.sin(P.t * 3 + 1) > -0.75);
    const sw = 3 * Math.sin(P.t * 2) * live;
    const WALL = '#e3b23c', STRIPE = '#c99528', CARPET = '#b98a3c', DOOR = '#efe4c8';
    card(ctx, 741, ' ', 'LES BACKROOMS', WALL, r => {
      // le papier peint : des rayures, et un petit motif qui revient toujours pareil
      for (let i = 0; i < 10; i++) line(ctx, r, [[62 + i * 44, 150], [62 + i * 44, 566]], 2.4, STRIPE, 0.3);
      for (let j = 0; j < 4; j++) for (let i = 0; i < 9; i++) { const x = 84 + i * 44, y = 196 + j * 96 + (i % 2) * 48; line(ctx, r, [[x - 7, y + 6], [x, y - 6], [x + 7, y + 6]], 2, STRIPE, 0.2); }
      // le plafond : des dalles, trois néons
      shape(ctx, r, [[30, 90], [482, 90], [482, 152], [30, 152]], CREAM, 4);
      [142, 256, 370].forEach(x => line(ctx, r, [[x - 57, 96], [x - 57, 150]], 2, '#b9ac8f', 0.2));
      [[86, true], [256, on], [426, true]].forEach(n => { shape(ctx, r, [[n[0] - 34, 114], [n[0] + 34, 114], [n[0] + 34, 130], [n[0] - 34, 130]], n[1] ? '#fffdf2' : '#8f8a80', 3.5); const glow = rr => { for (let k = -1; k <= 1; k++) line(ctx, rr, [[n[0] + k * 26, 138], [n[0] + k * 32, 152 + 6 * Math.abs(k)]], 1.8, '#fff7d0', 0.2); };
        if (n[1]) glow(r); else closedLike(ctx, r, glow, () => {}); });   // néon éteint : sa lueur use quand même son hasard
      // la moquette humide
      shape(ctx, r, [[30, 566], [482, 562], [482, 700], [30, 700]], CARPET, 5); hatch(ctx, r, 60, 600, 452, 604, 16, 20, 0.5);
      blob(ctx, r, 396, 648, 52, 14, '#8f6a2a', 0);
      // trois portes, toutes les mêmes
      const doorAt = x => shape(ctx, r, [[x - 50, 566], [x - 50, 286], [x + 50, 286], [x + 50, 566]], DOOR, 5);
      // 1. la porte au néon : un tube au-dessus, qui tremble
      doorAt(118); blob(ctx, r, 150, 432, 7, 7, INK, 0);
      shape(ctx, r, [[80, 252], [156, 252], [156, 268], [80, 268]], on ? '#8f8a80' : '#fffdf2', 3.5);
      line(ctx, r, [[84, 252], [84, 240]], 2.5, INK, 0.1); line(ctx, r, [[152, 252], [152, 240]], 2.5, INK, 0.1);
      // 2. la porte entrouverte : du noir dans l'ouverture, et un œil
      shape(ctx, r, [[206, 566], [206, 286], [306, 286], [306, 566]], INK, 5);
      shape(ctx, r, [[206, 566], [206, 286], [262 + sw, 300], [262 + sw, 552]], DOOR, 5); blob(ctx, r, 250 + sw, 432, 7, 7, INK, 0);
      almond(ctx, r, 286, 398, 15, 9, YELLOW, 0, 1, blink(P, 3));
      // 3. la porte SORTIE : un panneau vert, et sa flèche montre le mur
      doorAt(394); blob(ctx, r, 362, 432, 7, 7, INK, 0);
      shape(ctx, r, [[346, 236], [442, 236], [442, 270], [346, 270]], GREEN, 4); lab(ctx, 'SORTIE', 384, 254, 15, CREAM);
      line(ctx, r, [[418, 254], [434, 254]], 2.5, CREAM, 0.1); line(ctx, r, [[428, 248], [435, 254], [428, 260]], 2.5, CREAM, 0.1);
      // au feutre, sur le mur
      ctx.save(); ctx.translate(256, 196); ctx.rotate(-0.03); lab(ctx, 'TU ES DÉJÀ PASSÉ ICI', 0, 0, 15, INK); ctx.restore();
      // sur la moquette : une ombre debout, et personne pour la faire
      ctx.save(); ctx.translate(190, 694); ctx.rotate(-0.42); ctx.scale(1.3, 1.3); ctx.globalAlpha = 0.55;
      shape(ctx, r, [[-16, 0], [-22, -62], [-12, -92], [12, -92], [22, -62], [16, 0]], NIGHT, 0); blob(ctx, r, 0, -108, 14, 15, NIGHT, 0);
      ctx.globalAlpha = 1; ctx.restore();
    });
  }
  // ----- Les zones secrètes (une par chapitre) : même format que les cartes d'événements -----
  function lab(ctx, str, x, y, size, color) { ctx.fillStyle = color || INK; ctx.font = 'bold ' + size + 'px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(str, x, y); }
  function puff(ctx, r, x, y, k) { shape(ctx, r, [[x - 30 * k, y + 10 * k], [x - 34 * k, y - 6 * k], [x - 16 * k, y - 20 * k], [x + 2 * k, y - 26 * k], [x + 22 * k, y - 16 * k], [x + 34 * k, y - 2 * k], [x + 28 * k, y + 10 * k]], CREAM, 3.5); }
  // L'Échelle : la Fabrique de Nuages. Ce qu'on efface fait des tas ; on en fait des nuages.
  function secFabrique(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, ph = (P.t / (Math.PI * 2)) % 1;
    card(ctx, 721, ' ', 'LA FABRIQUE', SKY, r => {
      ground(ctx, r, 610, '#d8ccb0');
      // le plafond bas, et les crochets qui tiennent l'atelier sous le ciel
      shape(ctx, r, [[30, 96], [482, 96], [482, 140], [30, 146]], NIGHT, 5); [110, 256, 400].forEach(x => line(ctx, r, [[x, 96], [x, 124]], 3, CREAM, 0.3));
      // la machine : une trémie, une cuve, un tuyau
      shape(ctx, r, [[250, 330], [400, 330], [400, 610], [250, 610]], BLUE, 6); shape(ctx, r, [[236, 270], [414, 270], [384, 330], [266, 330]], YELLOW, 5);
      blob(ctx, r, 325, 440, 40, 40, CREAM, 5); line(ctx, r, [[325, 440], [325 + 30 * Math.cos(P.t * 2 * live), 440 + 30 * Math.sin(P.t * 2 * live)]], 5, RED, 0.3); blob(ctx, r, 325, 440, 7, 7, INK, 0);
      shape(ctx, r, [[400, 380], [446, 380], [446, 200], [420, 200], [420, 356], [400, 356]], BLUE, 5);
      // les nuages sortent du tuyau, un par un
      for (let i = 0; i < 3; i++) { const u = live ? (ph + i / 3) % 1 : 0.2 + i * 0.3; ctx.save(); ctx.globalAlpha = live ? Math.min(1, u / 0.12, (1 - u) / 0.15) : 1; puff(ctx, r, 432 - 60 * u * u, 190 - 40 * u, 0.5 + u * 0.7); ctx.restore(); }
      // le tapis, et les tas : ce qui reste quand on efface
      shape(ctx, r, [[60, 520], [250, 500], [250, 520], [60, 542]], NIGHT, 4); for (let i = 0; i < 6; i++) { const u = live ? (i / 6 + ph) % 1 : i / 6, k = live ? Math.min(1, u / 0.1, (1 - u) / 0.1) : 1; ctx.save(); ctx.globalAlpha *= Math.min(1, 2 * k); blob(ctx, r, 70 + 170 * u, 512 - 20 * u, Math.max(0.5, 7 * k), Math.max(0.5, 5 * k), CREAM, 2.5); ctx.restore(); }
      [[100, 610, 62, 54], [186, 616, 44, 34]].forEach(t => shape(ctx, r, [[t[0] - t[2], t[1]], [t[0] - t[2] * 0.4, t[1] - t[3] * 0.8], [t[0], t[1] - t[3]], [t[0] + t[2] * 0.5, t[1] - t[3] * 0.7], [t[0] + t[2], t[1]]], CREAM, 5));
      // dans un tas : une monture de lunettes
      blob(ctx, r, 86, 584, 9, 8, null, 2.5); blob(ctx, r, 110, 580, 9, 8, null, 2.5); line(ctx, r, [[95, 583], [101, 581]], 2.5, INK, 0.2);
      shape(ctx, r, [[262, 560], [388, 560], [388, 594], [262, 594]], CREAM, 3.5); lab(ctx, 'C\'EST PLUS PROPRE', 325, 578, 11);
    });
  }
  // Le Firmament : le Mur de Glace. Ce n'est pas de la glace. Quelqu'un a passé du blanc.
  function secMur(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0;
    card(ctx, 722, ' ', 'LE MUR DE GLACE', SKY, r => {
      ground(ctx, r, 620, '#d8ccb0');
      shape(ctx, r, [[30, 120], [482, 110], [482, 620], [30, 620]], '#fbf6e6', 6);
      [[[90, 120], [120, 220], [96, 300], [140, 380]], [[380, 112], [350, 200], [392, 262]], [[250, 620], [270, 540], [236, 480]], [[430, 620], [410, 520], [440, 450]]].forEach(c => line(ctx, r, c, 2.5, INK, 2));
      // là où c'est gratté : dessous, quelqu'un regarde
      shape(ctx, r, [[150, 240], [210, 222], [262, 236], [270, 300], [222, 330], [160, 316], [138, 280]], NIGHT, 4); almond(ctx, r, 206, 278, 36, 20, YELLOW, 0, 0, blink(P, 3));
      [[150, 340], [176, 352], [198, 344], [226, 356]].forEach(c => shape(ctx, r, [[c[0], c[1]], [c[0] + 12, c[1] + 4], [c[0] + 4, c[1] + 12]], '#fbf6e6', 2));
      // l'étoile commencée, à la craie rouge : il manque deux traits
      { const st = []; for (let i = 0; i < 5; i++) { const a = -Math.PI / 2 + i * Math.PI * 2 / 5; st.push([360 + 64 * Math.cos(a), 400 + 64 * Math.sin(a)]); } line(ctx, r, [st[0], st[2]], 5, RED, 1.5); line(ctx, r, [st[2], st[4]], 5, RED, 1.5); line(ctx, r, [st[4], st[1]], 5, RED, 1.5); blob(ctx, r, st[1][0] + 8, st[1][1] + 6, 7, 4, RED, 2); }
      // le rouleau, le seau de blanc
      line(ctx, r, [[96, 620], [124, 470]], 6, YELLOW, 0.5); shape(ctx, r, [[92, 430], [168, 444], [162, 474], [86, 460]], CREAM, 5);
      { const d = live ? ((P.t / (Math.PI * 2)) * 2) % 1 : 0.4, k = live ? Math.min(1, d / 0.15, (1 - d) / 0.15) : 1;
        ctx.save(); ctx.globalAlpha *= Math.min(1, 2 * k); blob(ctx, r, 128, 478 + d * 120, Math.max(0.5, 4 * k), Math.max(0.5, 6 * k), '#fbf6e6', 2.5); ctx.restore(); }
      shape(ctx, r, [[176, 560], [248, 560], [240, 620], [184, 620]], BLUE, 5); blob(ctx, r, 212, 560, 36, 8, '#fbf6e6', 3.5);
    });
  }
  // Le Jardin : Agartha. Le verso de la page. Le soleil est une lanterne pendue à un clou.
  function secAgartha(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sw = 0.12 * Math.sin(P.t) * live;
    card(ctx, 723, ' ', 'AGARTHA', NIGHT, r => {
      shape(ctx, r, [[30, 96], [482, 96], [482, 150], [330, 164], [180, 152], [30, 170]], '#6b5a48', 5); for (let i = 0; i < 9; i++) line(ctx, r, [[60 + i * 48, 150 + (i % 2) * 8], [56 + i * 48, 178 + (i % 3) * 8]], 2.5, '#6b5a48', 1);
      // la lanterne, au bout de son clou
      ctx.save(); ctx.translate(256, 150); ctx.rotate(sw); line(ctx, r, [[0, 0], [0, 86]], 3, CREAM, 0.3);
      rays(ctx, r, 0, 136, 46, 78 + 6 * Math.sin(P.t * 3) * live, 62, 14, YELLOW, YELLOW, 2.5);
      shape(ctx, r, [[-26, 100], [26, 100], [32, 172], [-32, 172]], YELLOW, 5); shape(ctx, r, [[-16, 88], [16, 88], [26, 100], [-26, 100]], RED, 4); shape(ctx, r, [[-12, 116], [12, 116], [14, 158], [-14, 158]], CREAM, 3); ctx.restore();
      blob(ctx, r, 256, 150, 6, 6, CREAM, 3);
      // le sol : des taupinières à perte de vue, une chaussure sur chacune
      shape(ctx, r, [[30, 470], [482, 462], [482, 700], [30, 700]], '#6b5a48', 5);
      [[110, 452, 0.5], [230, 446, 0.45], [350, 450, 0.5], [440, 456, 0.4], [70, 520, 0.75], [210, 512, 0.8], [360, 520, 0.75], [140, 624, 1.25], [372, 630, 1.3]].forEach((m, i) => { const k = m[2];
        shape(ctx, r, [[m[0] - 60 * k, m[1] + 34 * k], [m[0] - 36 * k, m[1] - 4 * k], [m[0], m[1] - 20 * k], [m[0] + 36 * k, m[1] - 4 * k], [m[0] + 60 * k, m[1] + 34 * k]], '#8a745c', 4 * Math.max(0.7, k));
        const sx = m[0] - 4 * k, sy = m[1] - 26 * k, c = [RED, BLUE, CREAM, YELLOW][i % 4];
        shape(ctx, r, [[sx - 16 * k, sy - 14 * k], [sx - 2 * k, sy - 14 * k], [sx, sy - 2 * k], [sx + 20 * k, sy + 2 * k], [sx + 22 * k, sy + 10 * k], [sx - 16 * k, sy + 10 * k]], c, 3 * Math.max(0.7, k)); });
    });
  }
  // La Mer de Verre : le Triangle. Trois fêlures qui se rejoignent ; dans l'épaisseur du verre, tout ce qui a disparu, étiqueté.
  function secTriangle(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sw = 0.25 * Math.sin(P.t * 2) * live;
    card(ctx, 724, ' ', 'LE TRIANGLE', '#dfe6e2', r => {
      for (let i = 0; i < 7; i++) line(ctx, r, [[60 + i * 20, 130 + i * 80], [150 + i * 20, 120 + i * 80]], 2, CREAM, 0.5);
      const A = [256, 170], B = [96, 590], C = [420, 600];
      shape(ctx, r, [A, B, C], '#b9c9cf', 0); line(ctx, r, [[256, 96], A, B, [30, 660]], 4, INK, 3); line(ctx, r, [A, C, [482, 690]], 4, INK, 3); line(ctx, r, [[30, 560], B, C, [482, 570]], 4, INK, 3);
      // dans le verre : une coque, une aile, des clés, un vêtement à plat. Chacun son étiquette.
      const tag = (x, y, a) => { ctx.save(); ctx.translate(x, y); ctx.rotate(a); line(ctx, r, [[0, 0], [0, 18]], 2, INK, 0.2); shape(ctx, r, [[-10, 18], [10, 18], [10, 44], [-10, 44]], CREAM, 2.5); line(ctx, r, [[-5, 28], [5, 28]], 1.5, RED, 0.2); line(ctx, r, [[-5, 35], [3, 35]], 1.5, INK, 0.2); ctx.restore(); };
      shape(ctx, r, [[206, 300], [306, 300], [290, 336], [222, 336]], RED, 4); line(ctx, r, [[256, 300], [256, 250]], 3, INK, 0.3); shape(ctx, r, [[256, 254], [286, 290], [256, 290]], CREAM, 3); tag(300, 318, sw);
      shape(ctx, r, [[150, 430], [250, 400], [262, 416], [168, 452]], CREAM, 4); line(ctx, r, [[176, 436], [246, 414]], 2, INK, 0.3); tag(170, 448, -sw * 0.6);
      [[300, 470], [322, 486], [344, 468], [316, 452]].forEach((k, i) => { ring(ctx, r, k[0], k[1], 10, 10, 5, 5, YELLOW, 2.5); line(ctx, r, [[k[0] + 8, k[1] + 6], [k[0] + 24, k[1] + 20]], 3.5, YELLOW, 0.2); }); tag(350, 486, sw * 0.8);
      shape(ctx, r, [[196, 520], [236, 510], [252, 524], [300, 524], [316, 510], [356, 520], [344, 548], [312, 540], [306, 580], [246, 580], [240, 540], [208, 548]], BLUE, 4); tag(300, 572, -sw);
      // un reflet qui passe
      const g = live ? ((P.t / (Math.PI * 2)) % 1) : 0.3; ctx.save(); ctx.globalAlpha = live ? 0.6 * Math.sin(Math.PI * g) : 0.6; line(ctx, r, [[60 + 360 * g, 200], [20 + 360 * g, 300]], 6, '#ffffff', 0.5); ctx.restore();
    });
  }
  // La Cité : la Treizième Porte. Une porte de service, « LOGE », un mot : « Je reviens. » Et le courrier, jamais ouvert.
  function secLoge(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sw = 0.3 * Math.sin(P.t * 2) * live, d = live ? (P.t / (Math.PI * 2)) % 1 : 0.5;
    card(ctx, 725, ' ', 'PORTE XIII', SKY, r => {
      ground(ctx, r, 630, '#d8ccb0');
      shape(ctx, r, [[150, 170], [340, 170], [340, 630], [150, 630]], GREEN, 6); shape(ctx, r, [[172, 196], [318, 196], [318, 380], [172, 380]], null, 3); blob(ctx, r, 316, 420, 9, 9, YELLOW, 4);
      shape(ctx, r, [[196, 128], [294, 128], [294, 164], [196, 164]], YELLOW, 4); lab(ctx, '13', 245, 147, 26);
      shape(ctx, r, [[196, 216], [294, 216], [294, 250], [196, 250]], CREAM, 3.5); lab(ctx, 'LOGE', 245, 234, 20);
      ctx.save(); ctx.translate(245, 300); ctx.rotate(-0.06); shape(ctx, r, [[-48, -22], [48, -22], [48, 22], [-48, 22]], CREAM, 3); ctx.fillStyle = INK; ctx.font = 'italic 17px Georgia, "DejaVu Serif", serif'; ctx.textAlign = 'center'; ctx.fillText('Je reviens.', 0, 2); blob(ctx, r, 0, -20, 4, 4, RED, 2); ctx.restore();
      // la fente : une lettre de plus
      shape(ctx, r, [[206, 452], [284, 452], [284, 464], [206, 464]], INK, 0); ctx.save(); ctx.globalAlpha = live ? Math.min(1, d / 0.1) * (d > 0.8 ? (1 - d) * 5 : 1) : 1; ctx.translate(245, 470 + d * 120); ctx.rotate(d * 1.4); shape(ctx, r, [[-22, -14], [22, -14], [22, 14], [-22, 14]], CREAM, 3); line(ctx, r, [[-22, -14], [0, 2], [22, -14]], 2, INK, 0.2); ctx.restore();
      // le tableau de clés : il en manque une
      shape(ctx, r, [[370, 220], [462, 220], [462, 340], [370, 340]], YELLOW, 5);
      [[390, 250], [416, 250], [442, 250], [390, 296], [442, 296]].forEach((k, i) => { ctx.save(); ctx.translate(k[0], k[1]); ctx.rotate(i === 2 ? sw : 0); blob(ctx, r, 0, 0, 4, 4, INK, 0); ring(ctx, r, 0, 12, 7, 7, 3, 3, CREAM, 2); line(ctx, r, [[0, 19], [0, 34]], 3, INK, 0.2); ctx.restore(); }); blob(ctx, r, 416, 296, 4, 4, INK, 0);
      // le courrier, jusqu'au plafond
      for (let i = 0; i < 26; i++) { const y = 626 - i * 20, x = 50 + (r() - 0.5) * 16; ctx.save(); ctx.translate(x + 40, y); ctx.rotate((r() - 0.5) * 0.3); shape(ctx, r, [[-40, -9], [40, -9], [40, 9], [-40, 9]], i % 5 === 2 ? '#d8ccb0' : CREAM, 2.5); if (i % 3 === 0) blob(ctx, r, 26, 0, 4, 4, RED, 1.5); ctx.restore(); }
      for (let i = 0; i < 7; i++) { ctx.save(); ctx.translate(180 + i * 34 + r() * 10, 640 + r() * 30); ctx.rotate((r() - 0.5) * 1.2); shape(ctx, r, [[-22, -13], [22, -13], [22, 13], [-22, 13]], CREAM, 2.5); ctx.restore(); }
    });
  }
  // Salem : le Hangar. Une roue d'yeux sous une bâche, des peaux d'anges sur des cintres, une veste épinglée bras en croix.
  function secHangar(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sw = 0.05 * Math.sin(P.t) * live;
    card(ctx, 726, ' ', 'LE HANGAR', '#d8ccb0', r => {
      ground(ctx, r, 600, '#b9ac8f');
      // la tringle, les cintres, les peaux
      line(ctx, r, [[40, 150], [472, 146]], 5, INK, 0.5);
      [96, 196].forEach((x, i) => { ctx.save(); ctx.translate(x, 150); ctx.rotate(sw * (i ? -1 : 1)); line(ctx, r, [[0, 0], [0, 22]], 3, INK, 0.2); line(ctx, r, [[-40, 46], [0, 22], [40, 46]], 3.5, INK, 0.3);
        shape(ctx, r, [[-40, 46], [40, 46], [34, 250], [12, 236], [-8, 256], [-34, 240]], CREAM, 4); feather(ctx, r, -36, 70, Math.PI * 0.72, 70, 16, CREAM, 3); feather(ctx, r, 36, 70, Math.PI * 0.28, 70, 16, CREAM, 3);
        blob(ctx, r, 0, 60, 14, 6, YELLOW, 2.5); ctx.restore(); });
      // la veste, épinglée bras en croix, avec ses étiquettes
      shape(ctx, r, [[262, 220], [316, 204], [356, 204], [410, 220], [470, 214], [470, 250], [404, 262], [396, 400], [276, 400], [268, 262], [262, 250]], NIGHT, 5); line(ctx, r, [[336, 206], [336, 400]], 2.5, CREAM, 0.3);
      [[270, 232], [462, 232], [336, 212]].forEach(p => blob(ctx, r, p[0], p[1], 5, 5, RED, 2.5));
      [[300, 300, 0.1], [372, 330, -0.1], [440, 250, 0.2]].forEach(t => { ctx.save(); ctx.translate(t[0], t[1]); ctx.rotate(t[2]); shape(ctx, r, [[-13, -9], [13, -9], [13, 9], [-13, 9]], CREAM, 2); line(ctx, r, [[-7, 0], [7, 0]], 1.5, RED, 0.2); ctx.restore(); });
      // sous la bâche : une roue. Un œil dépasse.
      shape(ctx, r, [[60, 600], [84, 500], [150, 452], [250, 440], [350, 456], [420, 510], [450, 600]], BLUE, 6); for (let i = 0; i < 5; i++) line(ctx, r, [[130 + i * 60, 470 + (i % 2) * 14], [112 + i * 64, 590]], 2.5, INK, 2);
      shape(ctx, r, [[196, 600], [226, 566], [290, 566], [318, 600]], NIGHT, 4); almond(ctx, r, 258, 584, 26, 13, YELLOW, 0, 0, blink(P, 8));
      // les bocaux
      [[392, 628], [432, 636]].forEach(b => { shape(ctx, r, [[b[0] - 14, b[1] - 24], [b[0] + 14, b[1] - 24], [b[0] + 14, b[1] + 20], [b[0] - 14, b[1] + 20]], CREAM, 3); shape(ctx, r, [[b[0] - 16, b[1] - 32], [b[0] + 16, b[1] - 32], [b[0] + 16, b[1] - 24], [b[0] - 16, b[1] - 24]], RED, 2.5); });
    });
  }
  const EVENTS = { balance: evBalance, arc: evArc, champ: evChamp, trou: evTrou, gamelle: evGamelle, guichet: evGuichet, marteau: evMarteau, onction: evOnction, garde: evGarde, fouille: evFouille, fez: evFez, fez_vide: evFezVide, backrooms: evBackrooms, secret_echelle: secFabrique, secret_firmament: secMur, secret_jardin: secAgartha, secret_mer: secTriangle, secret_cite: secLoge, secret_salem: secHangar };
  window.eventNames = Object.keys(EVENTS);
  Object.keys(EVENTS).forEach(k => { ALL['evt_' + k] = EVENTS[k]; });
  window.drawCard = function (name, ctx, mode, time, tl, f) {
    let P;
    LOOP = name.indexOf('evt_') === 0 ? Math.PI * 2 : 1;   // la boucle de repos : 12 images en 1 s, ou 36 images en 2π s (cartes d'événement)
    // Pendant l'action, les quatre héros d'origine (et leurs variantes : Fez, forme démoniaque, Forge, fer-blanc) vivent sur le temps du geste ;
    // toutes les autres cartes, Poisson et Chien compris, sur le temps de la planche (image k = k / 12 s) : leur vie de repos continue pendant le coup.
    const hero = /^(rat|crapaud|hibou|serpent)(_|$)/.test(name);
    if (mode === 'attack') { P = poseAt(tl, f); if (!hero) P.t = time + 0.001; }
    else P = { an: 0, st: 0, act: 0, hop: 0, t: time + 0.001, f: f };
    P.lc = time + 0.001;   // l'horloge de la planche (loopT)
    try { STEADY = 1; ctx.save(); ctx.beginPath(); ctx.rect(0, 0, W, H); ctx.clip(); ALL[name](ctx, P); ctx.restore(); }
    finally { CUR = Z; LOOP = 1; STEADY = 0; }
  };
  window.cardPoseAt = poseAt;
  // La main seule, sans sa carte (pour l'écran du chemin) : même repère 512 × 800, poignet en haut. pose : 5, 4, 3, 2, 1 (poing) ou 'index'.
  window.drawGodHand = function (ctx, pose, time, tl, f) { const P = tl ? poseAt(tl, f) : { an: 0, st: 0, act: 0, hop: 0, t: (time || 0) + 0.001, f: f || 0 }; if (tl) P.t = (time || 0) + 0.001; godHand(ctx, P, pose, true); CUR = Z; };
  // Boîte à outils du trait, pour dessiner l'interface dans le même style (ui.js).
  window.inkKit = { W: W, H: H, rnd: rnd, wobblyPath: wobblyPath, shape: shape, blob: blob, line: line, limb: limb, almond: almond, hatch: hatch, rays: rays, ring: ring, ellipsePts: ellipsePts, grp: grp, fez: fez, bicorne: bicorne,
    setAmp: v => { AMP = v; }, steady: v => { STEADY = v ? 1 : 0; }, INK: INK, CREAM: CREAM, RED: RED, GREEN: GREEN, BLUE: BLUE, YELLOW: YELLOW, FLESH: FLESH };
})();
