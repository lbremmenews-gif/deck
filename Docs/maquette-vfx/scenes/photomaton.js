// Le Photomaton (Page IV du Livre, « Le Coin oublié ») : une cabine de photos dans un couloir de métro carrelé, la nuit. Le rideau est
// tiré à moitié ; dedans, un tabouret, et le flash part quatre fois de suite (une lueur dans la cabine seulement, jamais l'écran entier).
// Les réponses : la bande de quatre sourires punaisée au mur (sourire) et le gobelet du rendu de monnaie, plein de pièces (grimacer).
window.SCENES = window.SCENES || {};
window.SCENES.photomaton = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const OX0 = 284, OX1 = 506, OY0 = 396, OY1 = 864;   // l'ouverture de la cabine
  S.decor((x, r) => {
    // le couloir : carreaux de métro biseautés couleur crème, une frise vert bouteille, des affiches arrachées
    P.ciel(x, 0, 770, [[0, '#cfc6ac'], [1, '#e7dfc6']]);
    for (let yy = 0; yy < 770; yy += 34) for (let xx = (yy / 34) % 2 ? -36 : 0; xx < 1920; xx += 72) { x.save(); x.globalAlpha = 0.22; K.shape(x, r, [[xx + 3, yy + 3], [xx + 69, yy + 3], [xx + 69, yy + 31], [xx + 3, yy + 31]], null, 1.4); x.globalAlpha = 0.18; x.fillStyle = '#ffffff'; x.fillRect(xx + 6, yy + 5, 58, 5); x.restore(); }
    P.forme(x, r, [[-10, 584], [1930, 584], [1930, 620], [-10, 620]], '#2f5a48', '#1f4034', 3);
    P.forme(x, r, [[-10, 300], [1930, 300], [1930, 316], [-10, 316]], '#2f5a48', '#1f4034', 2.5);
    // la plaque de la station, à droite de la cabine
    P.forme(x, r, [[620, 330], [860, 330], [860, 376], [620, 376]], '#1f3c78', '#16305e', 4); S.text(x, 'PORTE DES LIMBES', 740, 354, 17, C.CREAM, { spacing: 2, max: 220 });
    // le sol : petits carreaux gris, l'air du couloir
    P.dallage(x, r, 770, 1080, 420, { c0: '#a8a69c', c1: '#8a887e', n: 22, rows: 6, vy: 520, large: 3000, air: '30,30,36', airA: 0.4, joints: 0.4 });
    // la cabine : le toit et son enseigne, le flanc dans l'ombre, la façade de tôle, l'ouverture éclairée
    P.ombre(x, 340, 920, 300, 26, 0.55);
    P.forme(x, r, [[520, 372], [600, 340], [600, 880], [520, 912]], '#4a5c6a', '#2c3a46', 5);
    P.forme(x, r, [[96, 372], [520, 372], [520, 912], [96, 912]], '#7e93a2', '#53687a', 6, [96, 0, 520, 0]);
    P.forme(x, r, [[86, 300], [530, 300], [530, 376], [86, 376]], '#c2412b', '#8a2a1e', 6);
    P.forme(x, r, [[530, 300], [610, 272], [610, 344], [530, 376]], '#8a2a1e', '#5a1a14', 5);
    S.text(x, 'PHOTOS', 308, 340, 40, C.YELLOW, { spacing: 10 });
    // l'ouverture : dedans, le fond clair de la photo et le tabouret
    P.forme(x, r, [[OX0, OY0], [OX1, OY0], [OX1, OY1], [OX0, OY1]], '#f3ead2', '#d8c9a4', 5);
    K.blob(x, r, 396, 520, 52, 52, '#f8f2e0', 0);
    P.forme(x, r, [[350, 760], [442, 760], [436, 778], [356, 778]], '#c2412b', '#7c2420', 4);
    [[362, 778, 352, 862], [430, 778, 440, 862]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 6, C.INK, 0.3));
    K.line(x, r, [[OX0 - 6, OY0 - 4], [OX1 + 6, OY0 - 4]], 6, C.INK, 0.3);
    // la façade de gauche : le petit écriteau, la fente des pièces, la grille d'où sort la bande
    P.forme(x, r, [[122, 410], [262, 410], [262, 500], [122, 500]], '#f3ead2', '#d8c9a4', 4);
    S.text(x, '4 POSES', 192, 440, 18, C.INK, { spacing: 2 }); S.text(x, '30 pièces', 192, 474, 16, C.RED, { italic: 1 });
    P.forme(x, r, [[150, 530], [234, 530], [234, 586], [150, 586]], '#c6cbcf', '#8e969c', 4); K.shape(x, r, [[186, 542], [198, 542], [198, 574], [186, 574]], C.INK, 0);
    P.forme(x, r, [[140, 790], [244, 790], [244, 820], [140, 820]], '#3a4650', '#22282e', 4); for (let i = 0; i < 6; i++) K.line(x, r, [[150 + i * 16, 798], [150 + i * 16, 812]], 2, '#8e969c', 0.2);
    // la lumière : le couloir sombre, la cabine allumée, le néon du plafond
    P.lumiere(x, { ombre: '#2a334c', force: 0.24, haut: 0.25,
      feux: [{ x: 396, y: 600, r: 420, k: 0.9, c: '255,220,160', a: 0.25 }, { x: 640, y: -60, r: 700, k: 0.7 }, { x: 1313, y: 560, r: 760, k: 0.7 }],
      formes: [c => P.poly(c, [[OX0, OY0], [OX1, OY0], [OX1 + 260, 1080], [OX0 - 120, 1080]], 'rgba(255,255,255,0.45)')] });
    S.fiche(x);
    S.support(x, r, 'panneau', { fill: '#efe6cf' });
    P.vignette(x, 0.24, 940, 580, 780, 1380, '12,14,24');
  });
  // le rideau, à moitié tiré sur la droite de l'ouverture (devant le flash)
  const rideau = S.piece('rideau', OX0 + 90, OY0 - 10, OX1 - OX0 - 70, OY1 - OY0 - 40, (x, r) => P.rideau(x, r, OX1, OX0 + 110, OY0, OY1 - 60, { c0: '#a33a2c', c1: '#5a1d22', plis: 4, drape: 0.25, embrasse: 0 }));
  // le flash : quatre éclairs dans la cabine, une seconde entre chaque
  const flash = S.piece('flash', OX0, OY0, OX1 - OX0, OY1 - OY0, (x, r) => { P.halo(x, 396, 540, 260, '255,252,240', 0.85); }, { brut: 1 });
  S.calque({ frames: ['', flash, '', flash, '', flash, '', flash], durees: [4.2, 0.09, 0.85, 0.09, 0.85, 0.09, 0.85, 0.09], sons: ['', 'clic', '', 'clic', '', 'clic', '', 'clic'], volume: 0.3 });
  S.calque({ frames: [rideau] });
  // les ampoules de l'enseigne qui clignotent en chenillard
  const ampoules = k => S.piece('ampoules_' + k, 86, 296, 450, 84, (x, r) => { for (let i = 0; i < 12; i++) { const on = (i % 2) === k, px = 104 + i * 37.5; K.blob(x, r, px, 310, 6, 6, on ? '#fff2a0' : '#7a5a2a', 2); if (on) P.halo(x, px, 310, 16, '255,230,140', 0.7); K.blob(x, r, px, 366, 6, 6, on ? '#7a5a2a' : '#fff2a0', 2); if (!on) P.halo(x, px, 366, 16, '255,230,140', 0.7); } });
  S.calque({ frames: [ampoules(0), ampoules(1)], durees: [0.5, 0.5] });
  // la bande des quatre sourires, punaisée au mur : sourire
  const bande = S.piece('bande', 640, 400, 130, 420, (x, r) => {
    P.ombre(x, 712, 816, 50, 6, 0.3);
    x.save(); x.translate(705, 610); x.rotate(0.04);
    P.forme(x, r, [[-50, -200], [50, -200], [50, 200], [-50, 200]], '#f6efdc', '#e4d8bc', 4);
    // quatre visages sur fond sépia : le Rat, le Crapaud, le Hibou, le Serpent, et tous sourient
    [-150, -52, 46, 144].forEach((dy, i) => {
      P.forme(x, r, [[-40, dy - 42], [40, dy - 42], [40, dy + 42], [-40, dy + 42]], '#c9b08a', '#9a7e5a', 2.5);
      const fy = dy + 6;
      if (i === 0) { K.blob(x, r, -18, fy - 26, 10, 10, '#e8dcc4', 2); K.blob(x, r, 18, fy - 26, 10, 10, '#e8dcc4', 2); }
      if (i === 2) { K.shape(x, r, [[-24, fy - 20], [-16, fy - 36], [-8, fy - 22]], '#e8dcc4', 2); K.shape(x, r, [[8, fy - 22], [16, fy - 36], [24, fy - 20]], '#e8dcc4', 2); }
      K.blob(x, r, 0, fy, i === 3 ? 18 : 24, i === 1 ? 18 : 22, '#e8dcc4', 2.5);
      if (i === 1) { K.blob(x, r, -12, fy - 16, 8, 8, '#e8dcc4', 2); K.blob(x, r, 12, fy - 16, 8, 8, '#e8dcc4', 2); }
      K.blob(x, r, -8, fy - 4, 2.6, 2.6, C.INK, 0); K.blob(x, r, 8, fy - 4, 2.6, 2.6, C.INK, 0);
      x.lineWidth = 2.4; x.strokeStyle = C.INK; x.lineCap = 'round'; x.beginPath(); x.arc(0, fy + 2, 10, 0.15 * Math.PI, 0.85 * Math.PI); x.stroke();
    });
    K.blob(x, r, 0, -196, 8, 8, C.RED, 2.5);
    x.restore();
  });
  S.objet({ option: 0, piece: bande, tag: [715, 905, 300, 110], son: 'clic' });
  // le gobelet du rendu de monnaie, plein de pièces : grimacer
  const gobelet = S.piece('gobelet', 116, 612, 160, 150, (x, r) => {
    P.forme(x, r, [[136, 650], [256, 650], [244, 742], [148, 742]], '#c6cbcf', '#7e868c', 5);
    K.blob(x, r, 196, 650, 60, 12, '#3a4046', 4);
    [[170, 642], [196, 636], [222, 644], [184, 630], [210, 628], [196, 620]].forEach(q => K.blob(x, r, q[0], q[1], 15, 7, C.YELLOW, 2.5));
    S.text(x, '30', 196, 704, 24, C.INK, { spacing: 1 });
  });
  S.objet({ option: 1, piece: gobelet, tag: [215, 960, 330, 110], son: 'or' });
};
