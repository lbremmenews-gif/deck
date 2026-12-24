// La Gamelle (règle du 10 déc. au soir : la poule mouillée) : une gamelle pleine au milieu de rien, un nom qui n'est à aucun de vous,
// et un distributeur de tickets « Prenez un numéro ». Les deux réponses sont deux choses à cliquer : le distributeur (attendre son tour)
// et la gamelle elle-même, la cuillère dedans (se servir). Au-dessus, un écran « C'EST AU N° » qui avance tout seul, avec sa sonnette.
window.SCENES = window.SCENES || {};
window.SCENES.gamelle = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const CONE = [[520, -30], [640, -30], [960, 900], [860, 950], [570, 968], [280, 950], [180, 900]];
  S.decor((x, r) => {
    // une salle d'attente : un mur en deux tons, une pendule, une rangée de chaises vides, et un projecteur sur la gamelle, sans raison
    P.ciel(x, 0, 640, [[0, '#e0b45c'], [0.62, '#d89a50'], [0.621, '#4f8f7c'], [1, '#33685e']]); x.save(); x.globalAlpha = 0.18; for (let i = 0; i < 26; i++) { x.fillStyle = '#fbe6b0'; x.fillRect(i * 76, 0, 30, 392); } x.restore(); K.line(x, r, [[-10, 397], [1930, 396]], 9, C.INK, 1);
    P.forme(x, r, [[-10, 640], [1930, 636], [1930, 1090], [-10, 1090]], '#c88a6c', '#7a4a54', 6);
    [[1728, 190, 78]].forEach(q => { P.forme(x, r, K.ellipsePts(q[0], q[1], q[2], q[2], 34), '#fbf0d4', '#dcc79c', 7); for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6; K.line(x, r, [[q[0] + Math.cos(a) * 54, q[1] + Math.sin(a) * 54], [q[0] + Math.cos(a) * 62, q[1] + Math.sin(a) * 62]], 4, C.INK, 0.2); } K.line(x, r, [[q[0], q[1]], [q[0] + 4, q[1] - 46]], 5, C.INK, 0.3); K.line(x, r, [[q[0], q[1]], [q[0] - 30, q[1] + 18]], 6, C.RED, 0.3); });
    P.ombre(x, 1720, 850, 260, 20, 0.45); K.line(x, r, [[1546, 716], [1930, 716]], 13, C.INK, 0.4); K.line(x, r, [[1546, 716], [1930, 716]], 6, '#a8a4b0', 0.4); [1572, 1900].forEach(q => K.line(x, r, [[q, 716], [q, 846]], 12, C.INK, 0.3));
    [[1610, '#e8633f'], [1736, '#3a78b8'], [1862, '#e8633f']].forEach(q => { P.forme(x, r, [[q[0] - 54, 690], [q[0] - 50, 520], [q[0] - 34, 500], [q[0] + 34, 500], [q[0] + 50, 520], [q[0] + 54, 690]], q[1], P.mix(q[1], '#2a1838', 0.4), 6); P.forme(x, r, [[q[0] - 60, 686], [q[0] + 60, 686], [q[0] + 66, 718], [q[0] - 66, 718]], P.mix(q[1], '#fff0d0', 0.2), P.mix(q[1], '#2a1838', 0.25), 6); });
    x.save(); x.globalAlpha = 0.4; for (let i = -16; i <= 28; i++) K.line(x, r, [[570 + i * 30, 642], [570 + i * 220, 1090]], 1.8, C.INK, 1.5);
    [660, 690, 734, 800, 900, 1040].forEach(y => K.line(x, r, [[0, y], [1920, y - 2]], 1.6, C.INK, 1.5)); x.restore();
    P.brume(x, 560, 700, '120,70,80', 0, 0.14); P.brume(x, 700, 640, '120,70,80', 0, 0.14);
    // la ligne d'attente peinte au sol, qui mène au distributeur
    [[700, 860], [600, 872], [500, 884], [400, 896], [300, 906]].forEach((q, i) => K.shape(x, r, [[q[0] - 34, q[1] - 6], [q[0] + 34, q[1] - 8], [q[0] + 36, q[1] + 4], [q[0] - 32, q[1] + 6]], i % 2 ? '#f3ecd8' : '#e0ac35', 2.5));
    // le tapis de la gamelle
    P.forme(x, r, [[400, 820], [740, 812], [764, 900], [384, 908]], '#c2412b', '#7c2420', 5); K.shape(x, r, [[416, 830], [728, 823], [746, 890], [402, 896]], null, 2); for (let i = 0; i < 20; i++) { K.line(x, r, [[386 + i * 2, 908], [382 + i * 2, 920]], 1.6, C.INK, 0); K.line(x, r, [[762 - i * 2, 900], [766 - i * 2, 912]], 1.6, C.INK, 0); }
    // le pied de l'écran « C'EST AU N° », accroché à une potence
    K.line(x, r, [[760, 300], [760, 640]], 10, C.INK, 0.2); K.line(x, r, [[760, 300], [760, 640]], 4, '#6a6470', 0.2); K.line(x, r, [[600, 304], [770, 304]], 8, C.INK, 0.2);
    K.blob(x, r, 760, 642, 40, 9, '#3a3440', 4);
    K.line(x, r, [[620, 304], [620, 326]], 3, C.INK, 0.3); K.line(x, r, [[740, 304], [740, 326]], 3, C.INK, 0.3);
    P.forme(x, r, [[586, 326], [774, 326], [774, 420], [586, 420]], '#3a3644', '#17141f', 6);
    S.text(x, 'C\'EST AU N°', 680, 346, 15, '#f3ecd8', { spacing: 2 });
    // la lumière : la salle garde ses couleurs, le cône du projecteur, l'écran rouge et le voyant du distributeur
    P.lumiere(x, { ombre: '#3a1c3c', force: 0.3, flou: 34,
      feux: [{ x: 680, y: 380, r: 220, k: 0.9, c: '255,90,60', a: 0.3 }, { x: 196, y: 450, r: 300, k: 0.8, c: '255,120,90', a: 0.16 }, { x: 196, y: 880, r: 260, sy: 0.4, k: 0.5 }],
      formes: [c => P.poly(c, CONE, '#fff')] });
    P.rayon(x, CONE, '255,240,200', 0.13, 34);
    P.lueur(x, 570, 890, 360, '255,236,190', 0.2, 0.26);
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.28, 960, 620, 760, 1350, '50,16,40');
  });
  // le cône du projecteur et sa poussière
  const cone = S.piece('cone', 100, 0, 940, 1050, (x, r) => { x.filter = 'blur(34px)'; P.poly(x, CONE, 'rgba(255,240,205,0.14)'); x.filter = 'none'; }, { brut: 1 });
  S.calque({ frames: [cone], alphaMin: 0.45, alphaT: 5 });
  const dust = k => S.piece('poussiere_' + k, 240, 100, 660, 760, (x, r) => { x.save(); x.beginPath(); CONE.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.closePath(); x.clip(); P.poussiere(x, K.rnd(90 + k), 240, 100, 900, 860, 36, '255,244,214', { flou: 1 }); x.restore(); }, { brut: 1 });
  S.calque({ frames: [dust(0)], bob: -24, bobT: 12, bx: 10, alphaMin: 0.3, alphaT: 6 });
  S.calque({ frames: [dust(1)], bob: 18, bobT: 15, bx: -12, alphaMin: 0.25, alphaT: 8, phase: 4 });
  // l'écran : le numéro avance tout seul, avec un ding (personne n'a de ticket à ce numéro)
  const num = n => S.piece('numero_' + n, 600, 358, 160, 56, (x, r) => S.text(x, String(n).padStart(2, '0'), 680, 388, 38, '#ff6a4a', { spacing: 6 }));
  S.calque({ frames: [num(7), num(8), num(9)], durees: [3.2, 3.2, 3.2], sons: ['sonnette', 'sonnette', 'sonnette'], volume: 0.16, alphaMin: 0.75, alphaT: 0.9 });
  // le distributeur de tickets, sur son pied : attendre son tour
  const dispenser = S.piece('distributeur', 86, 330, 220, 590, (x, r) => {
    K.line(x, r, [[196, 470], [196, 876]], 12, C.INK, 0.2); K.line(x, r, [[196, 470], [196, 876]], 6, '#9a8f80', 0.2);
    K.blob(x, r, 196, 880, 70, 16, '#6f6559', 4);
    P.forme(x, r, K.ellipsePts(196, 450, 64, 64, 28), '#e0553a', '#8f2a22', 6); K.blob(x, r, 196, 450, 40, 40, '#e8684a', 2); K.blob(x, r, 180, 432, 12, 9, '#f6a48c', 0);
    S.box(x, r, 104, 342, 288, 384, C.CREAM, 4);
    S.text(x, 'PRENEZ', 196, 356, 13, C.INK, { spacing: 2 }); S.text(x, 'UN NUMÉRO', 196, 373, 13, C.INK, { spacing: 2 });
    // le ticket qui dépasse
    K.shape(x, r, [[176, 500], [218, 500], [222, 568], [180, 572]], '#f6efdc', 3);
    S.text(x, 'N° 11', 199, 540, 12, C.INK, { rot: 0.06 });
  });
  S.objet({ option: 0, piece: dispenser, tag: [196, 940, 330, 118], son: 'feuilles' });
  // la gamelle, son nom, la cuillère plantée dedans : se servir
  const bowl = S.piece('gamelle', 380, 640, 400, 250, (x, r) => {
    P.forme(x, r, [[420, 770], [740, 770], [710, 870], [450, 870]], '#c4d4d8', '#6a7c86', 6, [420, 0, 740, 0]);
    K.blob(x, r, 580, 770, 160, 30, '#b9c8cc', 5);
    K.blob(x, r, 580, 760, 132, 30, '#a5643a', 4);
    [[520, 750], [570, 740], [630, 752], [550, 770], [610, 768]].forEach(q => K.blob(x, r, q[0], q[1], 18, 9, '#8c4f2c', 2.5));
    S.text(x, 'FIDÈLE', 580, 832, 26, C.INK, { spacing: 6 });
    K.line(x, r, [[650, 760], [722, 664]], 7, '#8a989e', 0.2); K.blob(x, r, 650, 760, 14, 9, '#8a989e', 3);
  });
  S.objet({ option: 1, piece: bowl, tag: [580, 940, 360, 118], son: 'tasse' });
  const steam = k => S.piece('fumee_' + k, 460, 520, 240, 240, (x, r) => { [[520, 0], [580, 1], [640, 0]].forEach((q, i) => { const d = (k + i) % 2 ? 12 : -12; K.line(x, r, [[q[0], 740], [q[0] + d, 690], [q[0] - d, 640], [q[0] + d, 590], [q[0], 560]], 4, '#ffffff', 1); }); });
  S.calque({ frames: [steam(0), steam(1)], durees: [0.6, 0.6], alphaMin: 0.35, alphaT: 2.6, bob: -6, bobT: 2.4 });
  S.bruit('tasse', 8, 0.15, 3);
};
