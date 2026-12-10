// Le décor du livre : les découpes en relief posées sur les deux pages (côté héros à gauche, côté Paradis à droite).
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, V = CN.V, A = CN.A, Bk = CN.Bk, Fu = CN.Fu, INK = C.INK;
  const { shape, blob, line, limb, dot, tri, at, begin, hash, clamp, lerp, E, TAU, mixc, ell, almond, rays, ring } = CN;
  const PW = Bk.PW, PD = Bk.PD, ss = Bk.ss;
  const D = CN.D = {};
  const NIGHT = '#45424d', DAY = '#f6eed9';

  // ---------------------------------------------------------------- la toile de fond : un panorama sur les deux pages (3000 × 640)
  D.BH = 600;
  D.backdrop = function (kind) {
    return CN.still('fond' + kind, 3000, D.BH, x => {
      const u = G.u; G.u = 1; const night = kind === 'nuit';
      x.fillStyle = night ? NIGHT : DAY; x.fillRect(0, 0, 3000, D.BH); begin(night ? 1001 : 1002);
      if (night) {
        // des rayons gravés autour du soleil noir, et des étoiles
        for (let i = 0; i < 40; i++) { const a = i / 40 * TAU, r0 = 260 + 30 * (i % 2), r1 = 520 + 240 * hash(i, 3, 1); line([[1650 + Math.cos(a) * r0, 200 + Math.sin(a) * r0], [1650 + Math.cos(a) * r1, 200 + Math.sin(a) * r1]], 2.2, '#5d5966', 0.8); }
        for (let i = 0; i < 90; i++) { const sx = hash(i, 1, 1) * 3000, sy = hash(i, 1, 2) * 430 + 16, k = hash(i, 1, 3); if (Math.hypot(sx - 1650, sy - 200) < 250) continue; if (k > 0.8) CN.spark(sx, sy, 9 + 7 * hash(i, 1, 4), C.CREAM, 0.3); else blob(sx, sy, 2.6 + 2 * k, 2.6 + 2 * k, C.CREAM, 0, 8); }
      } else {
        for (let i = 0; i < 13; i++) { const cx = 120 + i * 232 + (hash(i, 2, 1) - 0.5) * 120, cy = 70 + hash(i, 2, 2) * 250, w = 46 + 30 * hash(i, 2, 3); line([[cx - w, cy], [cx - w * 0.5, cy - w * 0.36], [cx, cy], [cx + w * 0.5, cy - w * 0.36], [cx + w, cy]], 2.6, '#b1a791', 0.8); }
      }
      G.u = u;
    });
  };
  // un pan de la toile, de x0 à x1 (dans le panorama) : jour, et la nuit là où la couleur n'est pas encore revenue
  // wipe : { x, y, r } en coordonnées du monde (x) et hauteur (y vers le haut), r le rayon déjà rendu au jour ; null = nuit entière ; 'jour' = jour entier ;
  // { x, y, r, inv: true } : l'inverse, la nuit tombe dans le rayon r
  D.panel = function (x0, x1, wipe) {
    const c = G.ctx, w = x1 - x0, H = D.BH;
    const e = x1 < 3000 ? 3 : 0;   // les pans se recouvrent d'un rien : pas de fente entre deux
    if (wipe === 'jour') c.drawImage(D.backdrop('jour'), x0, 0, w + e, H, 0, -H, w + e, H);
    else if (!wipe) c.drawImage(D.backdrop('nuit'), x0, 0, w + e, H, 0, -H, w + e, H);
    else if (wipe.inv) { c.drawImage(D.backdrop('jour'), x0, 0, w + e, H, 0, -H, w + e, H); c.save(); c.beginPath(); c.rect(0, -H, w + e, H); c.clip(); c.beginPath(); c.arc(wipe.x + 1500 - x0, -wipe.y, wipe.r, 0, TAU); c.clip(); c.drawImage(D.backdrop('nuit'), x0, 0, w + e, H, 0, -H, w + e, H); c.restore(); }   // inv : la nuit gagne depuis le centre
    else { c.drawImage(D.backdrop('jour'), x0, 0, w + e, H, 0, -H, w + e, H); c.save(); c.beginPath(); c.rect(0, -H, w + e, H); c.clip(); c.beginPath(); c.rect(-4, -H - 4, w + e + 8, H + 8); c.arc(wipe.x + 1500 - x0, -wipe.y, wipe.r, 0, TAU); c.clip('evenodd'); c.drawImage(D.backdrop('nuit'), x0, 0, w + e, H, 0, -H, w + e, H); c.restore(); }
    begin(1010 + Math.round(x0 / 50)); const u = G.u; G.u = 1; line([[0, -H], [w, -H]], 5, INK, 1.2); if (x0 % 1500 === 0) line([[0, 0], [0, -H]], 5, INK, 1.2); if (x1 % 1500 === 0) line([[w, 0], [w, -H]], 5, INK, 1.2); G.u = u;
  };
  // une bande de nuages (au ras de la page), de largeur w
  D.clouds = function (w, seed, night) {
    const pts = [[0, 0]], u = G.u; G.u = 1; let x = 0, i = 0;
    while (x < w) { const r = 46 + 26 * hash(seed, i, 1), h = 60 + 46 * hash(seed, i, 2), x1 = Math.min(w, x + r * 2); for (let k = 0; k <= 6; k++) { const a = Math.PI * (1 - k / 6); pts.push([(x + x1) / 2 + Math.cos(a) * (x1 - x) / 2, -h * 0.45 - Math.sin(a) * h * 0.55]); } x = x1; i++; }
    pts.push([w, 0]); begin(1100 + seed); shape(pts, mixc('#fbf6ea', '#807b88', (night || 0) * 0.85), 4);
    G.u = u;
  };
  // le soleil en carton sur sa tige : ecl de 1 (éclipse : le disque noir le couvre) à 0 (le disque noir est parti), jour 0..1
  D.sun = function (ecl, jour, t) {
    const u = G.u; G.u = 1; begin(1200);
    shape([[-14, 0], [14, 0], [10, -280], [-10, -280]], '#e9dfc6', 4);
    const cy = -400, r = 132, c1 = mixc('#8f2f25', C.YELLOW, jour), c2 = mixc('#5a2733', C.RED, jour);
    begin(1201); rays(0, cy, r * 0.96, r * 1.36, r * 1.62, 20, c1, c2, 4, (t || 0) * 0.12);
    begin(1202); blob(0, cy, r, r, mixc('#a8843c', C.YELLOW, jour), 5, 44);
    if (ecl > 0.01) { const k = 1 - ecl, c = G.ctx; c.save(); c.globalAlpha *= clamp(ecl * 3, 0, 1); begin(1203); blob(k * 330, cy - k * 230, r * 1.02, r * 1.02, '#1d1a23', 5, 44); c.restore(); }
    G.u = u;
  };
  // une carte du jeu en découpe debout (un ange spectateur) : name, k = échelle, gris 0..1
  D.cardCut = function (name, k, gris) {
    const c = G.ctx, cv = CN.card(name, 0.3, 0.5), w = 512 * k, h = 800 * k, u = G.u; G.u = 1;
    begin(1300); shape([[-w * 0.3, 0], [-w * 0.22, -14], [w * 0.22, -14], [w * 0.3, 0]], '#e9dfc6', 3);
    if (gris > 0.01) { c.save(); c.filter = 'grayscale(' + clamp(gris, 0, 1).toFixed(2) + ') brightness(' + (1 - 0.06 * gris).toFixed(2) + ')'; c.drawImage(cv, -w / 2, -h - 8, w, h); c.restore(); } else c.drawImage(cv, -w / 2, -h - 8, w, h);
    G.u = u;
  };
  // le Carole Hotel en découpe (300 × 400) : vieille façade, enseigne verticale, cœur rouge
  // door : 0 (fermée) à 1 (ouverte : l'embrasure noire, le battant rabattu vers nous sur ses gonds de gauche)
  D.hotel = function (lit, door) {
    const u = G.u, c = G.ctx; G.u = 1; begin(1400);
    shape([[-150, 0], [-150, -340], [-128, -340], [-128, -372], [128, -372], [128, -340], [150, -340], [150, 0]], '#d9ccae', 5);
    line([[-150, -300], [150, -300]], 3, INK, 0.8); line([[-150, -110], [150, -110]], 3, INK, 0.8);
    for (let j = 0; j < 2; j++) for (let i = 0; i < 4; i++) { const wx = -112 + i * 62, wy = -272 + j * 86, on = hash(i, j, 9) > (lit ? 0.45 : 0.8); shape([[wx, wy], [wx + 38, wy], [wx + 38, wy + 56], [wx, wy + 56]], on ? C.YELLOW : '#4a4652', 3.5); line([[wx + 19, wy], [wx + 19, wy + 56]], 2, INK, 0.4); }
    begin(1405);
    if ((door || 0) > 0.01) {
      shape([[-34, 0], [-34, -84], [0, -100], [34, -84], [34, 0]], '#2a2730', 4.5);
      const a = door * 1.95, xe = -34 + 68 * Math.cos(a), sn = Math.sin(a);
      begin(1406); shape([[-34, 0], [-34, -84], [(xe - 34) / 2, -100 - 6 * sn], [xe, -84 - 10 * sn], [xe, 9 * sn]], C.RED, 4.5); blob(lerp(-34, xe, 0.8), -42 + 3 * sn, 4, 4, C.YELLOW, 2, 8);
    } else { shape([[-34, 0], [-34, -84], [0, -100], [34, -84], [34, 0]], C.RED, 4.5); blob(20, -42, 4, 4, C.YELLOW, 2, 8); }
    begin(1407);
    shape([[-58, -100], [58, -100], [70, -86], [-70, -86]], C.BLUE, 3.5);
    // l'enseigne verticale et son cœur
    shape([[-196, -360], [-152, -360], [-152, -96], [-196, -96]], C.RED, 4.5);
    c.fillStyle = C.CREAM; c.font = 'bold 34px Georgia, "DejaVu Serif", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; 'HOTEL'.split('').forEach((ch, i) => c.fillText(ch, -174, -336 + i * 52 + 26));
    begin(1410); CN.heart(-174, -392, 1.5, C.RED, 4);
    G.u = u;
  };
  // une colline d'ocre et ses touffes
  D.hill = function (w, h, seed, k) {
    const u = G.u; G.u = 1; begin(1500 + seed); const pts = [[-w / 2, 0]]; for (let i = 0; i <= 10; i++) { const a = Math.PI * (1 - i / 10); pts.push([Math.cos(a) * w / 2, -Math.sin(a) * h * (0.9 + 0.1 * Math.sin(i * 1.7 + seed))]); } pts.push([w / 2, 0]);
    shape(pts, mixc('#d8ccb0', C.YELLOW, k === undefined ? 1 : k), 4.5);
    for (let i = 0; i < 3; i++) { const x = -w * 0.28 + i * w * 0.26, y = -h * (0.72 + 0.14 * (i % 2)); shape([[x - 9, y + 6], [x - 4, y - 16], [x + 1, y + 4]], C.GREEN, 3); shape([[x + 1, y + 5], [x + 7, y - 22], [x + 13, y + 6]], C.GREEN, 3); }
    G.u = u;
  };
  D.tuft = function (h, seed) { const u = G.u; G.u = 1; begin(1600 + seed); shape([[-14, 0], [-8, -h * 0.8], [-2, 0]], C.GREEN, 3); shape([[-5, 0], [2, -h * 1.25], [9, 0]], C.GREEN, 3); shape([[6, 0], [13, -h * 0.75], [18, 0]], C.GREEN, 3); G.u = u; };

  // ---------------------------------------------------------------- le livre animé : comment les découpes se replient quand il se ferme
  // Chaque découpe est un carton collé sur sa page par un pli, au pied. Comme dans un vrai livre à système, chacune a sa façon de se ranger :
  //  – le ciel est fait de pans pliés en accordéon : ils se tassent sur place (pleat : 0 déplié, π/2 à plat) ;
  //  – le soleil bascule vers nous et claque sur la page (tip > 0) ;
  //  – les cartes, les nuages, les collines, l'hôtel tombent à la renverse (tip < 0), et une découpe qui tombe couche celle qui est derrière (push).
  // Ce qui les déclenche : les deux pans du milieu sont collés par-dessus la gouttière, ils cèdent dès que la page de droite se soulève, et la
  // vague gagne le bord de la page ; sur la page de gauche, c'est le couvercle qui couche ce qu'il touche (cover).
  const HALF = Math.PI / 2, DEG = Math.PI / 180;
  // la découpe qui tombe (penchée de pb, haute de hb) rencontre celle qui se tient dz plus loin (haute de hf) : de combien celle-ci doit pencher
  D.push = function (pb, dz, hf, hb) {
    hb -= 30;                                             // un rien de jeu : deux cartons qui se frôlent ne se poussent pas
    if (hb * Math.sin(pb) < dz) return 0;
    const q = dz * Math.cos(pb) / hf, p1 = q >= 1 ? 0 : pb - Math.asin(q), p2 = Math.atan2(hb * Math.sin(pb) - dz, hb * Math.cos(pb));
    return Math.max(0, Math.min(p1, p2));
  };
  // le couvercle (angle th) couche une découpe de gauche haute de h, dont le bout le plus proche de la gouttière en est à x
  D.cover = function (th, x, h) { return th <= HALF ? 0 : Math.acos(clamp(x * Math.tan(Math.max(0, Math.PI - th - 0.06)) / h, 0, 1)); };
  // un carton qui tombe : il part doucement et claque à plat
  const flop = k => HALF * Math.pow(clamp(k, 0, 1), 1.7);
  D.flop = flop;
  // les habits vides laissés sur la scène : ils tombent à la renverse quand la page penche pour de bon
  D.debrisTip = th => -flop((th / DEG - 16) / 14);
  // tous les angles (positifs), pour un angle de page donné
  D.tips = function (th) {
    const d = th / DEG, push = D.push, cover = (x, h) => D.cover(th, x, h), T = {};
    T.R = [0, 1, 2, 3, 4, 5].map(i => flop((d - 1.5 - 3.6 * i) / 13));                       // les pans du ciel, page de droite (0 = contre la gouttière)
    T.L = [0, 1, 2, 3, 4, 5].map(i => i === 5 ? T.R[0] : cover((5 - i) * 250, D.BH));        // page de gauche (5 = contre la gouttière)
    T.sun = flop((d - 1) / 9);
    T.cards = [800, 1010, 1220, 1405].map(x => flop((d - 6 - 16 * x / 1500) / 7));
    // les bandes de nuages de droite (0 = contre la gouttière) : la première s'efface devant le soleil, les autres sont couchées par les cartes
    T.cloudR = [flop((d - 0.5) / 4.5), Math.max(push(T.cards[0], 140, 110, 258), flop((d - 20) / 8)), Math.max(push(T.cards[1], 140, 110, 258), flop((d - 24) / 8))];
    T.hotel = cover(890, 410);
    T.hillA = cover(270, 150);
    T.hillB = Math.max(push(T.hotel, 190, 120, 410), cover(1180, 120));
    // celles de gauche (0 = au bord, 2 = contre la gouttière)
    T.cloudL = [Math.max(push(T.hotel, 100, 110, 410), cover(1000, 110)), Math.max(push(T.hotel, 100, 110, 410), cover(500, 110)), T.cloudR[0]];
    T.tuft = (x, h) => cover(Math.max(0, x - 18), h);
    return T;
  };

  // ---------------------------------------------------------------- tout le décor fixe, en découpes
  // o : wipe (voir D.panel), ecl, jour, night (nuages), th (angle de la page de droite), gris (anges), t, door
  D.scenery = function (o) {
    const sp = [], th = o.th || 0, T = D.tips(th), wipeR = o.wipe;
    // la toile de fond, en six pans par page
    for (let i = 0; i < 6; i++) {
      sp.push({ where: 'L', x: PW - i * 250, z: 990, h: D.BH, o: -1, pleat: T.L[i], pw: [0, 250], draw: () => D.panel(i * 250, i * 250 + 250, wipeR) });
      sp.push({ where: 'R', x: i * 250, z: 990, h: D.BH, o: -1, pleat: T.R[i], pw: [0, 250], draw: () => D.panel(1500 + i * 250, 1750 + i * 250, wipeR) });
    }
    sp.push({ where: 'R', x: 150, z: 860, h: 600, tip: T.sun - (o.sunBump || 0), draw: () => { if (th > 0.2) { const c = G.ctx; c.beginPath(); c.rect(-150 - 70 * (1 - ss(0.2, 0.7, th)), -1200, 3000, 2400); c.clip(); }   // couché en travers de la gouttière : elle avale ses rayons quand la page se lève
      D.sun(o.ecl === undefined ? 1 : o.ecl, o.jour || 0, o.t); } });
    for (let i = 0; i < 3; i++) {
      sp.push({ where: 'L', x: PW - i * 500, z: 740, h: 110, tip: -T.cloudL[i], draw: () => D.clouds(500, 3 + i, o.night) });
      sp.push({ where: 'R', x: i * 500, z: 740, h: 110, tip: -T.cloudR[i], draw: () => D.clouds(500, 7 + i, o.night) });
    }
    [['gabriel', 800], ['seraphin', 1010], ['cherubin', 1220], ['roue', 1405]].forEach((q, i) => { const fall = o.fall ? o.fall[i] || 0 : 0; sp.push({ where: 'R', x: q[1], z: 600, h: 250, tip: -Math.max(T.cards[i], fall * HALF), draw: () => D.cardCut(q[0], 0.3, o.gris || 0), back: () => D.cardBack(0.3) }); });
    sp.push({ where: 'L', x: 1040, z: 640, h: 400, tip: -T.hotel, draw: () => D.hotel(true, o.door || 0), back: () => D.hotelBack() });
    sp.push({ where: 'L', x: 480, z: 830, h: 150, tip: -T.hillA, draw: () => D.hill(420, 150, 1) });
    sp.push({ where: 'L', x: 1330, z: 830, h: 120, tip: -T.hillB, draw: () => D.hill(300, 120, 2) });
    [[260, 520, 30], [700, 470, 26], [1280, 300, 30], [560, 170, 24], [1120, 200, 26], [150, 640, 26]].forEach((q, i) => sp.push({ where: 'L', x: q[0], z: q[1], h: q[2] * 1.25, tip: -T.tuft(q[0], q[2] * 1.25), draw: () => D.tuft(q[2], i) }));
    return sp;
  };
  // le dos d'une carte du jeu en découpe (même taille que D.cardCut)
  D.cardBack = function (k) {
    const c = G.ctx, w = 512 * k, h = 800 * k, u = G.u, im = CN.img && CN.img.carte_dos; G.u = 1;
    begin(1300); shape([[-w * 0.3, 0], [-w * 0.22, -14], [w * 0.22, -14], [w * 0.3, 0]], '#e9dfc6', 3);
    if (im) c.drawImage(im, -w / 2, -h - 8, w, h); else { begin(1301); shape([[-w / 2, -8], [-w / 2, -h - 8], [w / 2, -h - 8], [w / 2, -8]], C.BLUE, 4); }
    G.u = u;
  };
  // l'envers de la façade de l'hôtel : du carton nu, deux bandes de renfort collées en croix, l'enseigne vue de dos
  D.hotelBack = function () {
    const u = G.u; G.u = 1; begin(1420);
    shape([[-150, 0], [-150, -340], [-128, -340], [-128, -372], [128, -372], [128, -340], [150, -340], [150, 0]], '#d8ccae', 5);
    begin(1421); shape([[-142, -22], [-122, -6], [142, -318], [122, -334]], '#efe6cd', 3); shape([[142, -22], [122, -6], [-142, -318], [-122, -334]], '#efe6cd', 3);
    begin(1422); for (let j = 0; j < 4; j++) line([[-96 + j * 9, -352 + j * 3], [-30 + j * 9, -350 + j * 3]], 2, '#8d846f', 0.5);
    shape([[-196, -360], [-152, -360], [-152, -96], [-196, -96]], '#a8392a', 4.5);
    begin(1423); CN.heart(-174, -392, 1.5, '#a8392a', 4);
    G.u = u;
  };
  // l'endroit de l'écran (repère du monde) où s'applique un pli : pour les pans de gauche, le milieu du pan
  // (Bk.draw plie une découpe de gauche selon s.x : on lui donne le milieu avec hx)
})();
