// 90. Les couvertures : une image par vidéo, à choisir au moment de publier (TikTok et Instagram). Ce n'est pas un film : une image par vidéo, dans l'ordre de la liste COUV.
//   node atelier.js planche couvertures 22 11 180      toutes d'un coup
//   ./couvertures.sh en|fr                            toutes en grand, prêtes à publier
// La grille d'un profil coupe l'image en 3:4 et la montre large comme un timbre : tout ce qui compte tient entre y = 240 et y = 1680, avec trois ou quatre mots, très gros.
// Le dessin vient de la vidéo elle-même (une image du film, sans ses mots) : la couverture ne promet rien qu'on ne verra pas.
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, D = TR.D, L = V.L, INK = C.INK;
  // une image d'un film, sans ses sous-titres, ses bandeaux, son carton de fin ni le bouton des souhaits ; o : z (zoom), x, y (décalage, en points de la vidéo)
  const MOTS = ['souhait', 'bouton', 'souris', 'sous', 'mots', 'carton', 'tampon', 'bandeau', 'titre', 'gros', 'comm', 'etiquette', 'minuteur', 'noir', 'titres', 'grain'];
  const nu = (c, film, f, o) => {
    o = o || {}; const avant = MOTS.map(m => V[m]); MOTS.forEach(m => { if (V[m] && !(o.garde || []).includes(m)) V[m] = () => 0; }); c.save(); c.translate(540 + (o.x || 0), 960 + (o.y || 0)); c.scale(o.z || 1, o.z || 1); c.translate(-540, -960);
    try { V.films[film].dessine(c, f); } finally { MOTS.forEach((m, i) => { V[m] = avant[i]; }); c.restore(); }
  };
  // la phrase id d'un film à voix, plus d images
  const quand = (film, id, d) => { const p = V.films[film].S.P.find(q => q.id === id); return p.f0 + (d || 0); };
  const titre = (c, lignes, y, ta, pas, o) => lignes.forEach((s, i) => V.mots(c, s, 540, y + i * pas, Array.isArray(ta) ? ta[i] : ta, 0, null, Object.assign({ large: 1000, trait: 46, rot: i % 2 ? 0.012 : -0.016 }, o)));
  // un voile sombre derrière le titre, en haut ou en bas, quand le dessin est trop chargé
  const voile = (c, y0, y1, a) => { const g = c.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, 'rgba(13,11,16,0)'); g.addColorStop(1, 'rgba(13,11,16,' + a + ')'); c.fillStyle = g; c.fillRect(0, Math.min(y0, y1), 1080, Math.abs(y1 - y0)); };
  const COUV = [
    // 1. pas moi : le coupable, tout sourire
    { nom: '01-pas-moi', film: 'pas-moi', f: () => 528, d: (c, f) => { nu(c, 'pas-moi', f, { y: 20 }); titre(c, [L('NOT _ME._', 'PAS _MOI._')], 1500, 262, 0); } },
    // 2. trouve le traître : quatre suspects, une ombre à cornes
    { nom: '02-trouve-le-traitre', d: c => { c.fillStyle = INK; c.fillRect(0, 0, 1080, 1920); [['rat', 22, 60], ['crapaud', 550, 60], ['hibou', 22, 982], ['serpent', 550, 982]].forEach(([n, x, y], i) => V.cam(c, n, x, y, 508, 878, { t: 20 + i * 7, nom: 0, z: 1.16, dy: y > 500 ? -70 : 50, lourd: 0.25, lx: [0.9, -0.9, 0.8, -0.8][i], ly: y > 500 ? -0.6 : 0.6, ombre: n === 'hibou' ? 1 : 0, cornes: 1, oy: -0.1 })); titre(c, [L('FIND THE', 'TROUVE'), L('*TRAITOR.*', 'LE *TRAÎTRE.*')], 872, L([150, 236], [150, 196]), 180); } },
    // 3. la case : au-dessus, les blocs gris ; au-dessous, le jeu
    { nom: '03-le-bouton-rouge', film: 'case', f: () => quand('case', 'plus1', 38), d: (c, f) => { c.save(); c.beginPath(); c.moveTo(-10, -10); c.lineTo(1090, -10); c.lineTo(1090, 850); c.lineTo(-10, 1030); c.closePath(); c.clip(); nu(c, 'case', f, { z: 1, y: -300 }); c.restore();
      c.save(); c.beginPath(); c.moveTo(-10, 1030); c.lineTo(1090, 850); c.lineTo(1090, 1930); c.lineTo(-10, 1930); c.closePath(); c.clip(); D.rayons(c, 540, 1500, 18, '#c8452f', '#a33525', 0.1, 2400); V.carte(c, 'serpent', 905, 1590, 0.95, 0.12, 20); V.carte(c, 'rat', 175, 1610, 0.95, -0.12, 20); V.carte(c, 'crapaud', 540, 1560, 1.12, 0.01, 20); c.restore();
      c.save(); [[INK, 40], [C.CREAM, 16]].forEach(([k, w]) => { c.strokeStyle = k; c.lineWidth = w; c.beginPath(); c.moveTo(-20, 1032); c.lineTo(1100, 848); c.stroke(); }); c.restore(); titre(c, [L('I FORGOT', 'J’AI OUBLIÉ'), L('*ONE BOX.*', '*UNE CASE.*')], 890, L([165, 225], [150, 215]), 180, { rot: -0.05 }); } },
    // 4. l'épée trop forte : elle sort de l'image
    { nom: '04-l-epee-trop-forte', film: 'epee', f: () => quand('epee', 'assez1', -1), d: (c, f) => { nu(c, 'epee', f, { y: -90 }); titre(c, ['_9999_', L('DAMAGE', 'DÉGÂTS')], 470, [330, 210], 232); } },
    // 5. quelqu'un sabote mon jeu : lequel des quatre
    { nom: '05-quelqu-un-sabote-mon-jeu', film: 'sabotage', f: () => quand('sabotage', 'traitre', 26), d: (c, f) => { c.fillStyle = INK; c.fillRect(0, 0, 1080, 1920); [[0, 960, 40], [960, 960, -130]].forEach(([y, h, dy]) => { c.save(); c.beginPath(); c.rect(0, y, 1080, h); c.clip(); nu(c, 'sabotage', f, { y: dy }); c.restore(); }); titre(c, [L('WHO BROKE', 'QUI A CASSÉ'), L('*MY GAME?*', '*MON JEU ?*')], 880, L([155, 205], [145, 195]), 180); } },
    // 6. ne cligne pas
    { nom: L('06-dont-blink', '06-ne-cligne-pas'), film: 'statue', f: () => 846, d: (c, f) => { nu(c, 'statue', f, { z: 1.02, y: -40 }); voile(c, 860, 0, 0.8); titre(c, [L('DON’T', 'NE'), L('_BLINK._', '_CLIGNE PAS._')], 370, L([180, 270], [170, 196]), 210); } },
    // 7. qu'est-ce qui a changé
    { nom: L('07-what-changed', '07-qu-est-ce-qui-a-change'), film: 'salon', f: () => 60, d: (c, f) => { c.fillStyle = '#120b0e'; c.fillRect(0, 0, 1080, 1920); nu(c, 'salon', f, { y: 50 }); V.rond(c, L(180, 232), 750, 150, 172, 1, C.RED, 20); titre(c, [L('WHAT', 'QU’EST-CE QUI'), L('*CHANGED?*', 'A *CHANGÉ ?*')], 1130, L([200, 224], [150, 200]), 205); } },
    // 8. un seul tour : l'ange n'a plus que quatre points de vie
    { nom: L('08-one-turn', '08-un-seul-tour'), film: 'tour', f: () => 800, d: (c, f) => { D.rayons(c, 540, 500, 18, '#eccb7d', '#dcb563', 0.1, 1800); V.carte(c, 'gabriel', 540, 506, 0.66, 0, 20); c.save(); c.beginPath(); c.roundRect(97, 781, 886, 110, 25); c.clip(); nu(c, 'tour', f, {}); c.restore(); c.save(); c.beginPath(); c.rect(0, 924, 1080, 1000); c.clip(); D.rayons(c, 540, 1500, 18, '#5c1a1c', '#3a1114', 0.1, 2400); ['rat', 'crapaud', 'hibou', 'serpent'].forEach((n, i) => V.carte(c, n, 150 + i * 260, 1610 + (i % 2) * 26, 0.56, [-0.08, 0.04, -0.04, 0.08][i], 20)); c.restore(); c.fillStyle = INK; c.fillRect(0, 914, 1080, 26); c.fillStyle = C.CREAM; c.fillRect(0, 924, 1080, 6); titre(c, [L('*4 HP* LEFT.', '*4 PV.*'), L('_ONE TURN._', '_UN SEUL TOUR._')], 1090, L([196, 204], [240, 170]), 205); } },
    // 9. tous les complots : le pigeon est un robot, et le Hibou n'a rien vu
    { nom: L('09-every-conspiracy', '09-tous-les-complots'), film: 'complots', f: () => V.films.complots.S.fin.quel - 8, d: (c, f) => { nu(c, 'complots', f, { z: 1.12, y: -70 }); titre(c, [L('WHAT', 'QUEL'), L('*PIGEON?*', '*PIGEON ?*')], 1356, [150, 236], 184); } },
    // 10. les vrais anges de la Bible
    { nom: L('10-biblically-accurate-angels', '10-les-vrais-anges-de-la-bible'), film: 'anges', f: () => quand('anges', 'titre', 92), d: (c, f) => { nu(c, 'anges', f, { y: 120 }); titre(c, [L('BIBLICALLY', 'LES *VRAIS*'), L('*ACCURATE*', 'ANGES')], 380, L([172, 196], [190, 236]), 192); } },
    // 11. tu es un cactus
    { nom: L('11-you-are-a-cactus', '11-tu-es-un-cactus'), film: 'appel', f: () => quand('appel', 'eteint', -30), d: (c, f) => { nu(c, 'appel', f, { y: 250 }); titre(c, [L('YOU ARE A', 'TU ES UN'), '*CACTUS.*'], 370, [156, 250], 190); } },
    // 12. le Paradis attaque : tous les yeux
    { nom: L('12-heaven-vs-my-game', '12-le-paradis-m-attaque'), film: 'paradis', f: () => quand('paradis', 'yeux', 36), d: (c, f) => { nu(c, 'paradis', f, { y: -20 }); voile(c, 1000, 1920, 0.75); titre(c, [L('*HEAVEN*', '*LE PARADIS*'), L('IS _SUING_ ME.', 'M’_ATTAQUE._')], 1350, L([220, 150], [168, 172]), 180); } },
    // 13. la grand-mère : trois victoires
    { nom: L('13-grandma-broke-my-game', '13-mamie-a-casse-mon-jeu'), film: 'mamie', f: () => quand('mamie', 'trois', 35), d: (c, f) => { nu(c, 'mamie', f, { y: -110 }); titre(c, [L('*GRANDMA*', '*MAMIE*'), L('BROKE MY GAME.', 'A CASSÉ MON JEU.')], 1390, L([215, 128], [270, 118]), 180); } },
    // 14. un chat : ses yeux
    { nom: L('14-one-cat', '14-un-chat'), film: 'chat', f: () => quand('chat', 'un', L(24, 40)), d: (c, f) => { nu(c, 'chat', f, { y: -50 }); titre(c, [L('I ADDED', 'J’AI AJOUTÉ'), L('*ONE CAT.*', '*UN CHAT.*')], 1358, L([160, 214], [132, 214]), 182); } },
    // 15. le Diable vend quelque chose
    { nom: '15-pay-to-win', film: 'diable', f: () => quand('diable', 'envie', 38), d: (c, f) => { nu(c, 'diable', f, { y: -90 }); titre(c, ['PAY TO', '*WIN?*'], 1284, [200, 290], 230); } },
    // 16. la chaise jugée : le mot est écrit dessus
    { nom: L('16-pizza-trial', '16-la-pizza'), film: 'pizza', f: () => quand('pizza', 'remords', 24), d: (c, f) => { nu(c, 'pizza', f, { y: 110 }); titre(c, [L('_GUILTY?_', '_COUPABLE ?_')], 384, L(262, 190), 0); } },
    // 17. on a trop dit son nom : il a décroché
    { nom: L('17-nobody-can-say-it', '17-personne-ne-sait-le-dire'), film: 'nom', f: () => quand('nom', 'oui', 16), d: (c, f) => { nu(c, 'nom', f, { y: -40 }); titre(c, [L('DON’T SAY', 'NE DIS PAS'), L('_HIS NAME._', '_SON NOM._')], 1352, L([172, 208], [162, 226]), 186); } },
    // 18. le boss, c'est l'un des quatre
    { nom: L('18-boss-too-easy', '18-boss-trop-facile'), film: 'boss', f: () => quand('boss', 'pote', 24), d: (c, f) => { nu(c, 'boss', f, { y: -150 }); titre(c, [L('BOSS TOO', 'BOSS TROP'), L('*EASY?*', '*FACILE ?*')], L(1300, 1324), L([176, 290], [168, 226]), 214); } },
    // 19. le son est coupé
    { nom: L('19-no-sound', '19-pas-de-son'), film: 'son', f: () => quand('son', 'son', L(62, 54)), d: (c, f) => { nu(c, 'son', f, { y: 20 }); titre(c, [L('NO *SOUND?*', 'PAS DE *SON ?*')], 1540, L(206, 178), 0); } },
    // 20. quatre joueurs, un tricycle, et la soupe derrière
    { nom: L('20-one-tricycle', '20-un-tricycle'), film: 'tricycle', f: () => quand('tricycle', 'soupeD', 24), d: (c, f) => { nu(c, 'tricycle', f, { y: -40 }); titre(c, [L('4 PLAYERS.', '4 JOUEURS.'), '*1 TRICYCLE.*'], 1374, [168, 186], 178); } },
    // 21. un feutre chacun, et voilà ce qu'ils en font
    { nom: L('21-one-marker', '21-un-feutre'), film: 'feutre', f: () => quand('feutre', 'qui', 40), d: (c, f) => { nu(c, 'feutre', f, { y: 60 }); titre(c, [L('I GAVE THEM', 'JE LEUR AI DONNÉ'), L('*A MARKER.*', '*UN FEUTRE.*')], 1366, L([150, 206], [118, 206]), 180); } },
    // 22. le classement, et la main de Dieu qui y range le Rat
    { nom: L('22-angel-tier-list', '22-tierlist-des-anges'), film: 'tier', f: () => quand('tier', 'quoi', 84), d: (c, f) => { nu(c, 'tier', f, { y: -24 }); titre(c, [L('ANGEL *TIER LIST*', '*TIERLIST* DES ANGES')], 1572, L(156, 132), 0); } },
    // 23. personne ne lit les tutos : il est en feu, et il a compris
    { nom: L('23-nobody-reads-tutorials', '23-personne-ne-lit-les-tutos'), film: 'tuto', f: () => quand('tuto', 'bon2', -6), d: (c, f) => { D.rayons(c, 540, 1500, 18, '#c8452f', '#a33525', 0.1, 2400); c.save(); c.beginPath(); c.rect(0, 0, 1080, 1040); c.clip(); const [pa, le] = [V.papier, TR.lettres]; V.papier = (c, w, h, ...r) => h === 64 ? 0 : pa(c, w, h, ...r); TR.lettres = (s, ...r) => s === L('THE TOAD', 'LE CRAPAUD') ? 0 : le(s, ...r); try { nu(c, 'tuto', f, { z: 1.66, y: 632 }); } finally { V.papier = pa; TR.lettres = le; } c.restore(); c.fillStyle = INK; c.fillRect(0, 1032, 1080, 20); voile(c, 640, 0, 0.6);
      c.save(); c.translate(540, 1480); c.rotate(-0.02); V.papier(c, L(560, 760), 176, C.YELLOW, 5, { trait: 15, dec: 16 }); TR.lettres(L('GOT IT', 'J’AI COMPRIS'), 0, 4, L(124, 112), { police: 'MelTexte', trait: 0, col: INK }); c.restore(); V.curseur(c, L(760, 850), 1490, 3.6, 0); titre(c, [L('NOBODY READS', 'PERSONNE NE LIT')], 322, L(142, 128), 0); titre(c, [L('*TUTORIALS*', '*LES TUTOS*')], 1206, L(196, 204), 0); } },
    // 24. le jeu à un euro : une patate, neuf yeux
    { nom: L('24-when-the-budget-drops', '24-quand-le-budget-baisse'), film: 'budget', f: () => quand('budget', 'mignon', L(16, 40)), d: (c, f) => { nu(c, 'budget', f, { z: 1.1, y: -120 }); titre(c, [L('MY *$1* GAME', 'MON JEU À *1 €*')], 1500, L(196, 170), 0); } },
    // 25. ne scrolle pas : ils la retiennent, cette vidéo
    { nom: L('25-dont-scroll', '25-ne-scrolle-pas'), film: 'scrolle', f: () => quand('scrolle', 'mieux', 20), d: (c, f) => { nu(c, 'scrolle', f, { y: 26, z: 1.06, garde: ['bandeau'] }); } },
    // 26. les anges notent le jeu : une étoile
    { nom: L('26-heaven-reviewed-my-game', '26-les-anges-notent-mon-jeu'), film: 'avis', f: () => quand('avis', 'rude', 0), d: (c, f) => { nu(c, 'avis', f, { y: 40 }); titre(c, [L('HEAVEN *REVIEWED* IT', 'LE PARADIS *ME NOTE*')], 1590, L(124, 124), 0); } },
  ];
  V.COUV = COUV.map(q => q.nom); // les mêmes noms que les vidéos
  V.film('couvertures', { images: COUV.length,
    prises: i => { const q = COUV[i], p = q.film && V.films[q.film].prises ? V.films[q.film].prises(q.f()) : []; return [...p, ...(q.prises ? q.prises() : [])]; },
    dessine: (c, i) => { const q = COUV[i], grain = V.grain; q.d(c, q.f ? q.f() : 0); grain(c, 0.42); } });
})();
