// Le Cercle dans les Blés (Page XII du Livre, « La Dernière Page ») : un champ de blé sous la lune, une ferme au loin. Au milieu, un cercle
// parfait, couché cette nuit ; au centre, quatre places aplaties à la taille du Rat, du Crapaud, du Hibou et du Serpent. Les réponses :
// les places du centre (entrer) et la clôture au bord du champ, avec sa lanterne (rester au bord). Les traits du cercle s'allument et
// s'éteignent ; une petite lumière glisse au-dessus de la ferme.
window.SCENES = window.SCENES || {};
window.SCENES.cercle = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const CX = 400, CY = 706, RX = 330, RY = 118, HOR = 440;   // le cercle, l'horizon
  const tour = (rx, ry, n) => { const p = K.ellipsePts(CX, CY, rx, ry, n); return p.concat([p[0]]); };
  const anneaux = (x, r, col, lw, a) => { x.save(); x.globalAlpha = a; [1, 0.78, 0.56, 0.36].forEach(k => K.line(x, r, tour(RX * k, RY * k, 48), lw * (k > 0.9 ? 1.4 : 1), col, 1));
    K.line(x, r, tour(RX + 46, RY + 16, 56), lw * 0.8, col, 1); x.restore(); };
  S.decor((x, r) => {
    // la nuit : bleu violet, étoiles, la lune à droite
    P.ciel(x, 0, HOR + 20, [[0, '#0d0e2c'], [0.7, '#2a2a5a'], [1, '#4a4478']]);
    P.etoiles(x, r, 220, 0, 0, 1920, HOR - 20);
    P.lune(x, r, 1800, 96, 40, { croissant: 1, fill: '#f2ecd2', nuit: '#14163a' });
    // la ferme au loin : la grange et sa fenêtre allumée, le silo, un arbre
    P.collines(x, r, HOR, 26, [0.4, 0.7, 0.5, 0.9, 0.6, 0.8, 0.5, 0.7, 0.4], '#1e2440', '#262c4c', 3, HOR + 40);
    P.forme(x, r, [[600, HOR - 2], [600, 372], [650, 338], [700, 372], [700, HOR - 2]], '#3a2230', '#2a1824', 4);
    x.fillStyle = '#f3d27a'; x.fillRect(640, 384, 18, 22);
    P.forme(x, r, [[716, HOR - 2], [716, 344], [746, 330], [776, 344], [776, HOR - 2]], '#2e3044', '#22243a', 4);
    P.arbre(x, r, 820, HOR, 110, { fill: '#141a30', bois: '#141826', lw: 3 });
    // le champ : du blé que la lune bleuit, des épis en traits, plus gros devant
    P.forme(x, r, [[-10, HOR], [1930, HOR], [1930, 1090], [-10, 1090]], '#6a6040', '#a8945a', 4);
    P.herbe(x, r, 0, HOR + 10, 1920, 1080, 1100, '#3a3420', 30);
    x.save(); x.globalAlpha = 0.6; P.herbe(x, r, 0, HOR + 30, 1920, 1080, 380, '#e2d29a', 26); x.restore();
    // le cercle couché : le blé aplati, plus clair, et ses anneaux en spirale
    P.ombre(x, CX, CY + 10, RX + 40, RY + 20, 0.25, '#1a1630');
    K.shape(x, r, K.ellipsePts(CX, CY, RX, RY, 56), '#d8c896', 5);
    x.save(); K.wobblyPath(x, K.ellipsePts(CX, CY, RX - 3, RY - 2, 56), r, 1, true); x.clip();
    x.globalAlpha = 0.35; for (let k = 0; k < 40; k++) { const a = k / 40 * Math.PI * 2, rr = 0.2 + (k % 5) * 0.18; K.line(x, r, [[CX + Math.cos(a) * RX * rr, CY + Math.sin(a) * RY * rr], [CX + Math.cos(a + 0.5) * RX * (rr + 0.16), CY + Math.sin(a + 0.5) * RY * (rr + 0.16)]], 2, '#8a7a4a', 2); }
    x.restore();
    anneaux(x, r, C.INK, 2.4, 0.55);
    // la clôture du bord du champ, à droite devant (sa barrière est la réponse « rester au bord »)
    P.ombre(x, 740, 900, 140, 12, 0.4);
    // la lumière : la nuit, le cercle qui garde un peu de clarté, la fenêtre de la grange
    P.lumiere(x, { ombre: '#0a0a26', force: 0.58, haut: 0.15,
      feux: [{ x: CX, y: CY, r: 420, sy: 0.45, k: 0.8, c: '210,255,220', a: 0.12 }, { x: 1800, y: 96, r: 400, k: 0.6, c: '190,200,255', a: 0.15 }, { x: 650, y: 395, r: 90, k: 0.6, c: '255,214,130', a: 0.3 }, { x: 1313, y: 560, r: 760, k: 0.7 }, { x: 740, y: 820, r: 200, k: 0.5 }] });
    S.fiche(x);
    S.support(x, r, 'panneau', { fill: '#efe6cf' });
    P.vignette(x, 0.5, 760, 600, 700, 1350, '4,4,22');
  });
  // les traits du cercle qui s'allument et s'éteignent, lentement
  const lueur = S.piece('anneaux', CX - RX - 60, CY - RY - 30, (RX + 60) * 2, (RY + 30) * 2, (x, r) => { x.save(); x.shadowColor = 'rgba(200,255,210,0.9)'; x.shadowBlur = 14; anneaux(x, r, '#e8ffe8', 3, 0.9); x.restore(); }, { brut: 1 });
  S.calque({ frames: [lueur], alphaMin: 0, alphaT: 5 });
  // une petite lumière qui glisse au-dessus de la ferme
  // (elle reste entre la feuille des PV, x 0 à 506, et le panneau du texte, qui commence à x 884 : rien ne passe sur l'une ni sur l'autre)
  const ovni = S.piece('ovni', 610, 190, 160, 80, (x, r) => { K.blob(x, r, 690, 236, 50, 10, '#c9ccd0', 3); K.blob(x, r, 690, 226, 20, 12, '#a9cbe0', 2.5); [660, 690, 720].forEach(px => K.blob(x, r, px, 240, 4, 3, '#ffe48a', 0)); P.halo(x, 690, 236, 70, '200,255,210', 0.25); });
  S.calque({ frames: [ovni], bx: 100, bobT: 11, bob: 12, sons: ['ovni'], durees: [11], volume: 0.08 });
  S.bruit('feuilles', 6, 0.16, 2);
  // les quatre places du centre, à la taille de chacun : entrer dans le cercle
  const places = S.piece('places', CX - 160, CY - 64, 320, 128, (x, r) => {
    P.halo(x, CX, CY, 150, '230,255,230', 0.35, 0.4);
    const f = '#b8a670';
    // le Rat (petit, avec sa queue), le Crapaud (rond), le Hibou (deux aigrettes), le Serpent (en S)
    K.blob(x, r, CX - 92, CY - 6, 22, 13, f, 2.5); K.line(x, r, [[CX - 70, CY - 4], [CX - 52, CY + 6], [CX - 40, CY - 2]], 2.4, C.INK, 1);
    K.blob(x, r, CX - 20, CY - 34, 30, 18, f, 2.5);
    K.shape(x, r, [[CX + 54, CY - 30], [CX + 62, CY - 44], [CX + 70, CY - 32], [CX + 86, CY - 32], [CX + 94, CY - 44], [CX + 102, CY - 30], [CX + 104, CY + 4], [CX + 52, CY + 4]], f, 2.5);
    K.line(x, r, [[CX - 50, CY + 30], [CX - 20, CY + 18], [CX + 10, CY + 36], [CX + 40, CY + 22], [CX + 64, CY + 34]], 9, '#8a7a4a', 2); K.line(x, r, [[CX - 50, CY + 30], [CX - 20, CY + 18], [CX + 10, CY + 36], [CX + 40, CY + 22], [CX + 64, CY + 34]], 5, f, 2);
  });
  // sur la carte : le cercle vu du ciel, avec les quatre places au centre
  const rond = S.piece('carte_rond', 0, 0, 260, 220, (x, r) => { S.P.forme(x, r, K.ellipsePts(130, 110, 122, 100, 40), '#c9ad5c', '#7d6428', 5); [[98, 80, '#8a6f30'], [80, 65, '#d9bd6a'], [58, 47, '#8a6f30'], [44, 35, '#e6cf86']].forEach(q => K.shape(x, r, K.ellipsePts(130, 110, q[0], q[1], 36), q[2], 2.5));
    [[130, 90], [152, 110], [130, 130], [108, 110]].forEach(q => K.blob(x, r, q[0], q[1], 8, 7, C.INK, 0)); [0, 1, 2].forEach(k => { const a = -0.5 + k * 2.1; K.blob(x, r, 130 + Math.cos(a) * 110, 110 + Math.sin(a) * 90, 9, 8, '#e6cf86', 2.5); }); });
  S.objet({ option: 0, piece: places, carte: rond, tag: [330, 955, 330, 110], son: 'feuilles' });
  // la barrière du bord du champ, et sa lanterne : rester au bord
  const barriere = S.piece('barriere', 610, 720, 270, 200, (x, r) => {
    [[640, 900, 636, 760], [850, 896, 846, 756]].forEach(l => P.forme(x, r, [[l[2] - 9, l[3]], [l[2] + 9, l[3]], [l[0] + 9, l[1]], [l[0] - 9, l[1]]], '#8a6a4a', '#4a3424', 4));
    [[630, 790, 860, 784], [630, 840, 860, 836]].forEach(l => P.forme(x, r, [[l[0], l[1] - 9], [l[2], l[3] - 9], [l[2], l[3] + 9], [l[0], l[1] + 9]], '#9a7a56', '#5b3f2a', 4));
    K.line(x, r, [[646, 840], [846, 784]], 8, '#6a4a32', 0.5);
    K.line(x, r, [[848, 756], [848, 736]], 3, C.INK, 0.2);
    K.shape(x, r, [[836, 736], [860, 736], [864, 770], [832, 770]], 'rgba(255,236,170,0.9)', 3); P.halo(x, 848, 754, 40, '255,214,130', 0.5);
  });
  S.objet({ option: 1, piece: barriere, tag: [712, 965, 300, 104], son: 'toc' });
};
