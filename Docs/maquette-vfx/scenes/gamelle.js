// La Gamelle (règle du 10 déc. au soir : la poule mouillée) : une gamelle pleine au milieu de rien, un nom qui n'est à aucun de vous,
// et un distributeur de tickets « Prenez un numéro ». Les deux réponses sont deux choses à cliquer : le distributeur (attendre son tour)
// et la gamelle elle-même, la cuillère dedans (se servir). Au-dessus, un écran « C'EST AU N° » qui avance tout seul, avec sa sonnette.
window.SCENES = window.SCENES || {};
window.SCENES.gamelle = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    // rien : un ciel pâle, un horizon, un sol où l'on a peint une ligne d'attente
    S.sky(x, 0, 640, '#dcd6c6', '#ece5d3');
    K.shape(x, r, [[-10, 640], [1930, 636], [1930, 1090], [-10, 1090]], '#d6ccb6', 5);
    S.shadow(x, 0.12, () => { for (let i = 0; i < 16; i++) K.line(x, r, [[i * 130, 650], [i * 160 - 320, 1010]], 1.4, C.INK, 0.3); });
    // la ligne d'attente peinte au sol, qui mène au distributeur
    [[700, 860], [600, 872], [500, 884], [400, 896], [300, 906]].forEach((q, i) => K.shape(x, r, [[q[0] - 34, q[1] - 6], [q[0] + 34, q[1] - 8], [q[0] + 36, q[1] + 4], [q[0] - 32, q[1] + 6]], i % 2 ? '#e9e1c8' : '#c9a75c', 2));
    // le tapis de la gamelle
    K.shape(x, r, [[400, 820], [740, 812], [764, 900], [384, 908]], '#b44a3a', 5); K.line(x, r, [[420, 832], [736, 826]], 2, C.CREAM, 0.4);
    // le pied de l'écran « C'EST AU N° », accroché à une potence
    K.line(x, r, [[760, 300], [760, 640]], 8, C.INK, 0.2); K.line(x, r, [[600, 304], [770, 304]], 7, C.INK, 0.2);
    K.line(x, r, [[620, 304], [620, 326]], 3, C.INK, 0.3); K.line(x, r, [[740, 304], [740, 326]], 3, C.INK, 0.3);
    S.box(x, r, 586, 326, 774, 420, '#2c2a33', 6);
    S.text(x, 'C\'EST AU N°', 680, 346, 15, C.CREAM, { spacing: 2 });
    S.vignette(x, 0.22, 560, 620, 420, 1200);
    S.support(x, r, 'feuille');
  });
  // l'écran : le numéro avance tout seul, avec un ding (personne n'a de ticket à ce numéro)
  const num = n => S.piece('numero_' + n, 600, 358, 160, 56, (x, r) => S.text(x, String(n).padStart(2, '0'), 680, 388, 38, '#ff6a4a', { spacing: 6 }));
  S.calque({ frames: [num(7), num(8), num(9)], durees: [3.2, 3.2, 3.2], sons: ['sonnette', 'sonnette', 'sonnette'], volume: 0.16, alphaMin: 0.75, alphaT: 0.9 });
  // le distributeur de tickets, sur son pied : attendre son tour
  const dispenser = S.piece('distributeur', 86, 330, 220, 590, (x, r) => {
    K.line(x, r, [[196, 470], [196, 876]], 12, C.INK, 0.2); K.line(x, r, [[196, 470], [196, 876]], 6, '#9a8f80', 0.2);
    K.blob(x, r, 196, 880, 70, 16, '#6f6559', 4);
    K.blob(x, r, 196, 450, 64, 64, C.RED, 6); K.blob(x, r, 196, 450, 40, 40, '#d4583e', 2);
    S.box(x, r, 104, 342, 288, 384, C.CREAM, 4);
    S.text(x, 'PRENEZ', 196, 356, 13, C.INK, { spacing: 2 }); S.text(x, 'UN NUMÉRO', 196, 373, 13, C.INK, { spacing: 2 });
    // le ticket qui dépasse
    K.shape(x, r, [[176, 500], [218, 500], [222, 568], [180, 572]], '#f6efdc', 3);
    S.text(x, 'N° 11', 199, 540, 12, C.INK, { rot: 0.06 });
  });
  S.objet({ option: 0, piece: dispenser, tag: [196, 940, 330, 118], son: 'feuilles' });
  // la gamelle, son nom, la cuillère plantée dedans : se servir
  const bowl = S.piece('gamelle', 380, 640, 400, 250, (x, r) => {
    K.shape(x, r, [[420, 770], [740, 770], [710, 870], [450, 870]], '#9db0b8', 6);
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
