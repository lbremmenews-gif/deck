// Les compositions : chaque image des réseaux, posée avec les dessins du trailer.
// Partout la même idée : quatre volets de couleur, un héros par volet, et le ruban crème qui porte le nom du jeu.
(function () {
  const TR = window.TR, CN = window.CN, C = CN.col, G = CN.G, D = TR.D, L = TR.L, INK = C.INK, { hash, mixc, TAU } = CN;
  const RS = window.RS = { images: {} }, COUL = TR.COUL;

  // Repères d'une tête, en unités du dessin (le cou est en 0, 0) : haut du chapeau, bas du menton.
  const TETE = { rat: [-690, 165], crapaud: [-560, 200], hibou: [-660, 215], serpent: [-430, 160] };

  // Le grain du papier sur toute l'image, quelle que soit sa taille.
  const grain = (c, W, Hh, a) => {
    const g = CN.still('grainRS', 1920, 1080, x => {
      x.drawImage(CN.paperImg, 0, 0, 1920, 1080);
      x.globalCompositeOperation = 'screen'; x.fillStyle = '#9b978d'; x.fillRect(0, 0, 1920, 1080);
    });
    const k = Math.max(1, Math.min(W / 1920, Hh / 1080));
    c.save(); c.globalCompositeOperation = 'multiply'; c.globalAlpha = a === undefined ? 0.5 : a;
    for (let y = 0; y < Hh; y += 1080 * k) for (let x = 0; x < W; x += 1920 * k) c.drawImage(g, x, y, 1920 * k, 1080 * k);
    c.restore();
  };

  // Un héros posé sur une ligne : le menton dépasse de `sous` unités sous cette ligne, le ruban le cache.
  const surLigne = (nom, ligne, k, sous) => ligne - k * (TETE[nom][1] - (sous === undefined ? 30 : sous));

  // Les quatre volets. V : [{ nom, x0, x1, x, y, k, pose, nuit }] ; pente : décalage des séparations entre le haut et le bas ;
  // nuit : 0, la couleur du héros ; 1, le fond noir du possédé ; o.tourne : angle ajouté aux rayons.
  const volets = (c, V, Hh, pente, o) => {
    o = o || {};
    V.forEach((v, i) => {
      const premier = i === 0, dernier = i === V.length - 1;
      const g = premier ? -20 : v.x0, d = dernier ? v.x1 + 20 : v.x1, pg = premier ? 0 : pente, pd = dernier ? 0 : pente;
      const coins = [[g + pg, -10], [d + pd, -10], [d - pd, Hh + 10], [g - pg, Hh + 10]];
      D.clip(c, coins, () => {
        const nuit = v.nuit || 0, fond = mixc(COUL[v.nom][0], '#3a1420', nuit), rayon = mixc(COUL[v.nom][1], '#15131a', nuit);
        D.rayons(c, v.x, v.y, o.rayons || 16, fond, rayon, 0.1 + i + (o.tourne || 0), 3600);
        const pose = { souffle: i, sourire: 0.6, langue: 0, ailes: 0.02 };
        if (v.nom === 'serpent') Object.assign(pose, { corps: TR.corps(0.4), miroir: 1 });
        TR.pose(c, v.nom, v.x, v.y, v.k, Object.assign(pose, v.pose || {}));
      });
    });
    c.save(); c.strokeStyle = INK; c.lineWidth = o.trait || 20; c.lineCap = 'butt';
    V.slice(1).forEach(v => { c.beginPath(); c.moveTo(v.x0 + pente, -10); c.lineTo(v.x0 - pente, Hh + 10); c.stroke(); });
    c.restore();
  };

  // Le ruban crème : centré en (x, y), haut de h ; le logo, large de lw, est centré à lx du milieu.
  const ruban = (c, x, y, h, rot, lx, lw, o) => {
    o = o || {}; const W = 4000, bord = o.bord || 11, lh = lw * 480 / 2000;
    c.save(); c.translate(x, y); c.rotate(rot);
    c.fillStyle = INK; c.fillRect(-W, -h / 2 - bord, W * 2, h + 2 * bord);
    c.fillStyle = C.CREAM; c.fillRect(-W, -h / 2, W * 2, h);
    c.imageSmoothingQuality = 'high'; c.drawImage(CN.img.logo, lx - lw / 2, -lh / 2 - lw * 0.0065 + (o.ly || 0), lw, lh);
    if (o.fn) o.fn(c);
    c.restore();
  };

  // Les lettres : cernées avec une ombre (mot), ou simplement à l'encre (net).
  const mot = (c, s, x, y, ta, o) => { G.ctx = c; TR.lettres(s, x, y, ta, Object.assign({ police: 'MelTexte', ombre: INK, dec: ta * 0.05, trait: ta * 0.13 }, o || {})); };
  const net = (c, s, x, y, ta, o) => { G.ctx = c; TR.lettres(s, x, y, ta, Object.assign({ police: 'MelTexte', col: INK, trait: 0 }, o || {})); };

  // Des yeux dans le noir. o : n paires, à partir de x0 tous les pas, entre y0 et y0 + dy, de taille k0 à k0 + dk ;
  // cible : l'abscisse que tous regardent ; rouge : le numéro de la paire qui n'est pas comme les autres ; ouvert(i) : 0 fermé, 1 ouvert.
  const yeuxDansLeNoir = (c, o) => {
    for (let i = 0; i < o.n; i++) {
      const x = o.x0 + i * o.pas + (hash(i, 2, 4) - 0.5) * o.pas * 0.3, y = o.y0 + hash(i, 5, 4) * o.dy;
      D.yeux(c, x, y, { k: o.k0 + o.dk * hash(i, 3, 4), lx: Math.max(-1, Math.min(1, (o.cible - x) / 1100)), ly: -0.9, rouge: i === o.rouge ? 1 : 0, open: o.ouvert ? o.ouvert(i) : 1 });
    }
  };

  // ------------------------------------------------------------------------------------------------ YouTube
  // 2560 x 1440. Téléphone : 1546 x 423 au milieu ; ordinateur : toute la largeur, 423 de haut ; télévision : tout.
  const LIGNE = 802, PLACES = {
    rat: { x0: 0, x1: 893, x: 657, k: 0.345 }, crapaud: { x0: 893, x1: 1280, x: 1087, k: 0.385 },
    hibou: { x0: 1280, x1: 1667, x: 1473, k: 0.365 }, serpent: { x0: 1667, x1: 2560, x: 1871, k: 0.385 },
  };
  // jeu : { heros: { rat: { pose, nuit, dy }… }, tourne, oeil, cible, ouvert }
  const banniereYouTube = (c, W, Hh, jeu) => {
    volets(c, Object.keys(PLACES).map(nom => {
      const v = PLACES[nom], h = jeu.heros[nom];
      return Object.assign({ nom, y: surLigne(nom, LIGNE, v.k, 20) + (h.dy || 0), pose: h.pose, nuit: h.nuit }, v);
    }), Hh, 40, { trait: 18, tourne: jeu.tourne });
    // en bas, télévision seulement : on nous regarde
    c.save(); c.translate(1280, 985); c.rotate(-0.012); c.fillStyle = INK; c.fillRect(-1500, 0, 3000, 700); c.restore();
    yeuxDansLeNoir(c, { n: 15, x0: 124, pas: 162, y0: 1110, dy: 220, k0: 0.62, dk: 0.36, cible: jeu.cible, rouge: 10, ouvert: jeu.ouvert });
    // en haut, télévision seulement : l'œil
    D.oeil(c, 1280, 258, 0.33, Object.assign({ fente: 0.13, rayons: 1 }, jeu.oeil));
    ruban(c, 1280, 866, 116, -0.009, 0, 1040, {
      bord: 10,
      fn: c => { net(c, L('CO-OP DECKBUILDER', 'DECKBUILDER COOP'), -1000, 2, 46); net(c, L('4 PLAYERS.  1 TRAITOR.', '4 JOUEURS.  1 TRAÎTRE.'), 1000, 2, 46); },
    });
    // à gauche et à droite, ordinateur et télévision : la phrase du trailer
    mot(c, L('ONE OF', "L'UN"), 236, 592, 116, { rot: -0.035 });
    mot(c, L('THEM', "D'EUX"), 242, 712, 132, { rot: -0.035 });
    mot(c, L('IS LYING', 'TE'), 2312, 592, 108, { rot: -0.035, col: C.RED });
    mot(c, L('TO YOU.', 'MENT.'), 2316, 712, 116, { rot: -0.035, col: C.RED });
    grain(c, W, Hh);
  };
  // Le regard au repos, à l'écran (-1 à gauche, 1 à droite) : ils se surveillent. Le Serpent est dessiné en miroir, son regard aussi.
  const REPOS = { rat: 0.95, crapaud: 0.9, hibou: -0.9, serpent: -0.9 }, sens = (nom, r) => nom === 'serpent' ? -r : r;
  RS.images['youtube-banniere'] = {
    w: 2560, h: 1440,
    dessine: (c, W, Hh) => {
      const heros = {};
      for (const nom in PLACES) heros[nom] = { pose: { lx: sens(nom, REPOS[nom]), pupille: nom === 'hibou' ? 0.9 : 1 } };
      banniereYouTube(c, W, Hh, { heros, cible: 1280, oeil: { open: 1, lx: 0.2, ly: 0.9 } });
    },
  };

  // La bannière animée : 20 s en boucle, sans son. Quatre fois, trois héros regardent ailleurs, et le quatrième montre ce qu'il est.
  const MENTEURS = ['crapaud', 'serpent', 'rat', 'hibou'], SCENE = 5, RANG = Object.keys(PLACES);
  // valeur entre des repères [[temps, valeur], …], en douceur
  const suit = (t, cles) => {
    if (t <= cles[0][0]) return cles[0][1];
    for (let i = 1; i < cles.length; i++) if (t < cles[i][0]) { const [a, va] = cles[i - 1], [b, vb] = cles[i], u = (t - a) / (b - a); return va + (vb - va) * u * u * (3 - 2 * u); }
    return cles[cles.length - 1][1];
  };
  // clignement de 0,2 s centré sur chacun des instants donnés : 0 ouvert, 1 fermé
  const cligne = (t, instants) => Math.max(0, ...instants.map(m => 1 - Math.pow(Math.abs(t - m) / 0.1, 2)));
  const jeuDesRegards = t => {
    const scene = Math.floor(t / SCENE) % 4, u = t - Math.floor(t / SCENE) * SCENE, menteur = MENTEURS[scene], tour = t / (SCENE * 4), heros = {};
    RANG.forEach((nom, i) => {
      const repos = REPOS[nom], d = 0.05 * i, vers = Math.sign(RANG.indexOf(menteur) - i); // vers : où est le menteur, vu d'ici
      const pose = { souffle: i + TAU * 5 * tour, h: 0.25 * Math.sin(i + TAU * 6 * tour), pupille: nom === 'hibou' ? 0.9 : 1 };
      let regard, dy = 0, nuit = 0;
      if (nom === menteur) {
        nuit = suit(u, [[1.02, 0], [1.14, 1], [2.24, 1], [2.34, 0]]);
        const loin = i < 2 ? -0.9 : 0.9; // l'innocent qui regarde en l'air, de l'autre côté
        regard = suit(u, [[0.86, repos], [1, 0], [2.26, 0], [2.4, loin], [4.05, loin], [4.2, repos]]);
        Object.assign(pose, {
          ly: suit(u, [[2.26, 0], [2.4, -0.95], [4.05, -0.95], [4.2, 0]]), demon: nuit, dents: nuit > 0.5 ? 1 : 0, mechant: nuit, lourd: 0.3 * nuit,
          bouche: suit(u, [[1.1, 0], [1.28, 0.5], [2.12, 0.5], [2.26, 0]]), sourire: 0.6 + 0.4 * nuit, cligne: cligne(u, [0.93, 2.32, 3.05, 3.3]),
        });
        dy = -9 * nuit * Math.abs(Math.sin(TAU * 2.2 * (u - 1.3))) * (u > 1.3 && u < 2.12 ? 1 : 0); // il ricane
      } else {
        regard = suit(u, [[0.55 + d, repos], [0.69 + d, -vers], [2.4 + d, -vers], [2.52 + d, vers], [4 + d, vers], [4.14 + d, repos]]);
        Object.assign(pose, { ly: suit(u, [[0.55 + d, 0], [0.69 + d, -0.45], [2.4 + d, -0.45], [2.52 + d, 0]]), sourire: suit(u, [[2.4, 0.6], [2.6, 0.2], [4, 0.2], [4.3, 0.6]]), cligne: cligne(u, [0.62 + d, 2.46 + d, 3.5 + 0.17 * i]) });
      }
      pose.lx = sens(nom, regard);
      if (nom === 'serpent') pose.corps = TR.corps(0.4 + TAU * 4 * tour);
      heros[nom] = { pose, dy, nuit };
    });
    const cible = suit(u, [[0.5, 1280], [0.95, PLACES[menteur].x], [4.3, PLACES[menteur].x], [4.75, 1280]]);
    return {
      heros, cible, tourne: TAU / 8 * tour,
      oeil: { open: 1 - 0.98 * cligne(u, [4.55]), lx: (cible - 1280) / 700, ly: 0.9 },
      ouvert: i => 1 - cligne(u, [0.4 + 4.2 * hash(i, scene, 7)]),
    };
  };
  RS.films = { 'youtube-banniere-animee': { w: 2560, h: 1440, duree: SCENE * 4, ips: 30, dessine: (c, W, Hh, t) => banniereYouTube(c, W, Hh, jeuDesRegards(t)) } };

  // ------------------------------------------------------------------------------------------------ X, Bluesky
  // 3000 x 1000 (X : 1500 x 500). La photo de profil couvre le bas à gauche : x de 80 à 750, y à partir de 664.
  RS.images['x-banniere'] = {
    w: 3000, h: 1000, langue: false, // aucun mot, à part le nom du jeu : la même pour toutes les langues
    dessine: (c, W, Hh) => {
      const ligne = 742;
      volets(c, [
        { nom: 'rat', x0: 0, x1: 760, x: 330, y: surLigne('rat', ligne, 0.70, 20), k: 0.70, pose: { lx: 0.95 } },
        { nom: 'crapaud', x0: 760, x1: 1510, x: 1135, y: surLigne('crapaud', ligne, 0.75, 20), k: 0.75, pose: { lx: 0.9 } },
        { nom: 'hibou', x0: 1510, x1: 2240, x: 1875, y: surLigne('hibou', ligne, 0.78, 20), k: 0.78, pose: { lx: -0.9, pupille: 0.9 } },
        { nom: 'serpent', x0: 2240, x1: 3000, x: 2632, y: surLigne('serpent', ligne, 0.74, 20), k: 0.74, pose: { lx: 0.9 } },
      ], Hh, 30, { trait: 30 });
      ruban(c, 1500, 858, 208, -0.008, 390, 1880, { bord: 17 });
      grain(c, W, Hh);
    },
  };

  // ------------------------------------------------------------------------------------------------ rendu
  const toiles = {};
  const peint = (I, t) => {
    const cle = I.w + 'x' + I.h, cv = toiles[cle] = toiles[cle] || CN.canvas(I.w, I.h), c = cv.getContext('2d');
    c.setTransform(1, 0, 0, 1, 0, 0); c.globalAlpha = 1; c.globalCompositeOperation = 'source-over'; c.fillStyle = INK; c.fillRect(0, 0, I.w, I.h);
    Object.assign(G, { ctx: c, u: 1, lwk: 1, amp: 2, step: 17, boil: 0, t: t || 0 });
    I.dessine(c, I.w, I.h, t);
    return cv;
  };
  RS.rend = (nom, format) => peint(RS.images[nom]).toDataURL(format === 'jpg' ? 'image/jpeg' : 'image/png', 0.94);
  RS.image = (nom, n) => { const F = RS.films[nom]; return peint(F, n / F.ips).toDataURL('image/jpeg', 0.96); };
})();
