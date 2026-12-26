// L'Onction (règle du 10 déc. au soir : le possédé sait) : deux fioles d'huile tiède sur un plateau d'argent, posé sur l'autel d'une niche.
// L'une sent le pain chaud, l'autre presque. Les deux réponses sont les deux fioles ; une lueur passe de l'une à l'autre, sans rien dire.
window.SCENES = window.SCENES || {};
window.SCENES.onction = S => {
  const { C, K, P } = S;
  const OIL = '#d9a531', GLASS = '#e8f0e8', SILVER = '#c9ccd0';
  S.layout('objets'); S.sansFiche();
  S.decor((x, r) => {
    // une chapelle de pierre blonde ; la niche est tapissée d'or, un soleil y rayonne derrière les fioles
    P.mur(x, r, 0, 0, 1920, 1000, { c0: '#f0cc88', c1: '#d09a64', clair: '#fbe4b0', sombre: '#a87048', bh: 92, bw: 180 });
    P.forme(x, r, [[96, 1000], [96, 474], [470, 300], [844, 474], [844, 1000]], '#d9c9a4', '#8d7f66', 7);
    P.dans(x, r, [[140, 1000], [140, 498], [470, 356], [800, 498], [800, 1000]], 5, () => { P.ciel(x, 340, 1000, [[0, '#3f6cb8'], [0.6, '#2c4a90'], [1, '#22356c']], 130, 810);
      x.save(); x.globalAlpha = 0.95; K.rays(x, r, 470, 640, 150, 250, 420, 20, '#f2c63a', '#d8802c', 2.5); K.ring(x, r, 470, 640, 150, 150, 136, 136, '#f6e7b4', 2.5); x.restore();
      x.save(); x.globalAlpha = 0.25; for (let i = 0; i < 16; i++) for (let j = 0; j < 14; j++) K.blob(x, r, 150 + i * 44 + (j % 2) * 22, 360 + j * 44, 3, 3, '#fbe6a0', 0); x.restore(); });
    [[96, 474], [844, 474]].forEach(q => P.forme(x, r, [[q[0] - 26, 462], [q[0] + 26, 462], [q[0] + 26, 494], [q[0] - 26, 494]], '#e8dfc8', '#b9a682', 4));
    K.shape(x, r, [[440, 300], [470, 270], [500, 300], [470, 330]], '#f0c552', 4);
    // l'autel, sa nappe blanche à bande rouge, le plateau d'argent
    P.ombre(x, 470, 1002, 340, 16, 0.5);
    P.forme(x, r, [[180, 780], [760, 780], [760, 1000], [180, 1000]], '#e8dfc8', '#a39678', 6);
    P.forme(x, r, [[160, 756], [780, 756], [780, 790], [160, 790]], '#f6efdc', '#d9cfb4', 5);
    P.forme(x, r, [[400, 790], [540, 790], [540, 960], [470, 990], [400, 960]], '#c2412b', '#7c2420', 5); K.rays(x, r, 470, 870, 14, 26, 36, 10, '#f0c552', '#f0c552', 2); K.blob(x, r, 470, 870, 14, 14, '#f0c552', 3);
    P.forme(x, r, K.ellipsePts(470, 742, 250, 22, 28), '#eef0f2', '#8d98a0', 5); K.blob(x, r, 470, 738, 220, 14, '#f6f8fa', 2);
    // deux grands cierges sur l'autel
    [[206, 100], [734, 100]].forEach(q => { P.forme(x, r, [[q[0] - 22, 742], [q[0] + 22, 742], [q[0] + 14, 758], [q[0] - 14, 758]], '#f0c552', '#a87a22', 3.5); P.bougie(x, r, q[0], 742, q[1], 24, '#f3ecd8'); });
    // à droite : le vitrail de la colombe et la vasque d'eau bénite
    { const pts = P.archePts(1730, 520, 200, 380, 1); P.forme(x, r, P.archePts(1730, 536, 236, 416, 1), '#f6e4bc', '#c89a70', 6); P.dans(x, r, pts, 7, () => { P.ciel(x, 130, 520, [[0, '#7ac0e8'], [1, '#f6d880']], 1620, 1840); K.rays(x, r, 1730, 330, 62, 100, 150, 14, '#f8d058', '#e8633f', 3); K.blob(x, r, 1730, 330, 62, 62, '#fff4d0', 4); P.forme(x, r, [[1690, 340], [1716, 318], [1700, 282], [1738, 306], [1764, 312], [1784, 322], [1762, 332], [1746, 352], [1712, 358]], '#ffffff', '#d8e0ec', 4); K.blob(x, r, 1758, 318, 3, 3, C.INK, 0); for (let k = 0; k < 4; k++) { x.fillStyle = k % 2 ? '#3a9a78' : '#c2412b'; x.fillRect(1630 + k * 50, 450, 50, 80); K.line(x, r, [[1630 + k * 50, 450], [1630 + k * 50, 530]], 4, C.INK, 0.6); } K.line(x, r, [[1620, 450], [1840, 450]], 5, C.INK, 0.6); }); }
    P.ombre(x, 1730, 1004, 130, 14, 0.4); P.forme(x, r, [[1700, 1000], [1712, 800], [1748, 800], [1760, 1000]], '#f0e0c0', '#b89470', 6); P.forme(x, r, [[1626, 720], [1834, 720], [1800, 800], [1766, 822], [1694, 822], [1660, 800]], '#fbf0d8', '#c8a480', 7); P.forme(x, r, K.ellipsePts(1730, 720, 104, 22, 28), '#8fd0e8', '#5aa0d0', 6);
    // le sol : uni sous la bande du Lecteur
    P.forme(x, r, [[-10, 1000], [1930, 996], [1930, 1090], [-10, 1090]], '#c2412b', '#8a2a34', 6);
    // la lumière : le soir dans la chapelle, les deux cierges, l'or de la niche qui renvoie tout
    P.lumiere(x, { ombre: '#5a2838', force: 0.22,
      feux: [{ x: 206, y: 610, r: 330, k: 0.95, c: '255,190,100', a: 0.3 }, { x: 734, y: 610, r: 330, k: 0.95, c: '255,190,100', a: 0.3 }, { x: 470, y: 690, r: 420, k: 0.8, c: '255,214,130', a: 0.22 }, { x: 470, y: 900, r: 400, k: 0.5 }] });
    S.fiche(x);
    S.support(x, r, 'parchemin');
    P.vignette(x, 0.24, 900, 640, 780, 1380, '80,30,40');
  });
  // les flammes des deux cierges, leur halo, la fumée d'encens qui monte derrière
  [[206, 0], [734, 1]].forEach(q => { S.halo(q[0], 612, 170, { min: 0.5, T: 0.9 + q[1] * 0.2, phase: q[1] * 0.5 }); S.flamme(q[0], 640, 60, { k: q[1], phase: q[1] * 0.4 }); });
  const fum = k => S.piece('encens_' + k, 400, 340, 140, 320, (x, r) => { x.filter = 'blur(6px)'; x.strokeStyle = 'rgba(255,246,220,0.4)'; x.lineWidth = 10; x.lineCap = 'round'; x.beginPath(); x.moveTo(470, 650); x.bezierCurveTo(430 + k * 80, 580, 510 - k * 80, 480, 470 + k * 16 - 8, 360); x.stroke(); }, { brut: 1 });
  S.calque({ frames: [fum(0), fum(1)], durees: [1.8, 1.8], bob: -12, bobT: 3.6, alphaMin: 0.25, alphaT: 3.6 });
  // une fiole ronde, debout sur le plateau
  const vial = (name, cx, tilt) => S.piece(name, cx - 80, 540, 160, 210, (x, r) => {
    x.save(); x.translate(cx, 690); x.rotate(tilt);
    P.forme(x, r, K.ellipsePts(0, 0, 52, 46, 28), '#f4faf4', '#b8ccc0', 5);
    x.save(); x.beginPath(); x.rect(-60, 2, 120, 60); x.clip(); K.blob(x, r, 0, 0, 48, 42, OIL, 0); x.restore();
    K.line(x, r, [[-48, 2], [48, 2]], 2, C.INK, 0.3);
    S.box(x, r, -14, -92, 14, -40, GLASS, 4); S.box(x, r, -17, -110, 17, -90, '#7a4a2a', 3);
    K.line(x, r, [[-30, -18], [-20, -30]], 3, '#ffffff', 0.4);
    x.restore();
  });
  const left = vial('fiole_gauche', 340, -0.05), right = vial('fiole_droite', 600, 0.05);
  // une lueur passe d'une fiole à l'autre : elle ne dit rien
  const halo = cx => S.piece('lueur_' + (cx < 470 ? 'g' : 'd'), cx - 130, 560, 260, 240, (x, r) => P.halo(x, cx, 690, 120, '255,226,150', 0.6));
  S.calque({ frames: [halo(340), halo(600)], durees: [2.4, 2.4], alphaMin: 0.35, alphaT: 2.4 });
  S.objet({ option: 0, piece: left, tag: [300, 912, 320, 118], bob: -3, bobT: 3.2, son: 'verre' });
  S.objet({ option: 1, piece: right, tag: [640, 912, 320, 118], bob: -3, bobT: 3.2, phase: 1.6, son: 'verre' });
  S.bruit('goutte', 6.5, 0.25, 1);
};
