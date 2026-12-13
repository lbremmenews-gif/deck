// La Cène (refonte du possédé, 13 décembre : « certains événements doivent tirer parti du traître ») : une longue table dressée au milieu
// de nulle part, une nappe trop blanche, treize couverts, un pain encore chaud devant chaque assiette. Personne n'est assis.
// Vote « heros » : chacun tend son pain à un autre joueur (les cartes des joueurs sur la bande du milieu), la table à gauche.
window.SCENES = window.SCENES || {};
window.SCENES.cene = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  // la table, vue de trois quarts : le bord proche en bas (y 892), le bout du fond à y 596 ; tout tient dans x 40 à 470
  // DY : toute la table remonte de 40 (capture du PC, 13 décembre : le bouton « Empoisonner mon pain », y 960, touchait ses pieds)
  const DY = -40, T = { fx0: 56, fx1: 464, fy: 892 + DY, bx0: 140, bx1: 380, by: 596 + DY };
  const lerp = (a, b, t) => a + (b - a) * t;
  // un point sur la nappe : u de 0 (gauche) à 1 (droite), v de 0 (devant) à 1 (au fond)
  const at = (u, v) => { const y = lerp(T.fy, T.by, Math.pow(v, 0.8)), x0 = lerp(T.fx0, T.bx0, Math.pow(v, 0.8)), x1 = lerp(T.fx1, T.bx1, Math.pow(v, 0.8)); return [lerp(x0, x1, u), y, (x1 - x0) / (T.fx1 - T.fx0)]; };
  const seats = []; for (let i = 0; i < 6; i++) { const v = 0.1 + i * 0.155; seats.push([0.16, v], [0.84, v]); } seats.push([0.5, 0.93]);   // treize couverts
  const bread = (x, r, cx, cy, k) => {
    P.ombre(x, cx, cy + 9 * k, 22 * k, 5 * k, 0.3);
    K.blob(x, r, cx, cy, 22 * k, 12 * k, '#c98a4a', Math.max(1.5, 3 * k));
    K.blob(x, r, cx - 2 * k, cy - 3 * k, 14 * k, 6 * k, '#dba466', 0);
    [-8, 0, 8].forEach(d => K.line(x, r, [[cx + (d - 3) * k, cy - 6 * k], [cx + (d + 3) * k, cy + 2 * k]], Math.max(1, 2 * k), '#8a5228', 0.2));
  };
  S.decor((x, r) => {
    // un champ au crépuscule : ciel mauve et orange, rien jusqu'à l'horizon
    P.ciel(x, 0, 700, [[0, '#2f2450'], [0.45, '#6a4a78'], [0.78, '#d98a6a'], [1, '#f2c48a']]);
    P.lueur(x, 1320, 660, 760, '255,190,120', 0.5, 0.6);
    // des nuages hauts seulement : rien ne dépasse entre les cartes des joueurs (bande du milieu, y 380 à 720)
    [[1640, 300, 360, 56, '#8e6c8e'], [700, 200, 520, 80, '#7a5a82'], [250, 352, 280, 40, '#b07a86']].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], q[4], 4));
    P.collines(x, r, 690, 40, [0.3, 0.6, 0.4, 0.8, 0.5, 0.3, 0.6, 0.7, 0.4], '#4a3a52', '#5a4862', 3, 710);
    P.forme(x, r, [[-10, 700], [1930, 694], [1930, 1090], [-10, 1090]], '#8a7a5a', '#5a4a32', 6);
    P.herbe(x, r, 0, 712, 1920, 1070, 60, '#3a3220', 12);
    S.bande(x, r, 'dalle');
    // l'ombre longue de la table
    x.save(); x.globalAlpha = 0.35; x.filter = 'blur(8px)'; P.poly(x, [[T.fx0 + 20, T.fy + 30], [T.fx1 + 40, T.fy + 30], [T.fx1 + 260, T.fy + 120], [T.fx0 + 160, T.fy + 120]], '#1a1020'); x.restore();
    // les pieds, puis la nappe trop blanche qui tombe jusqu'à terre sur le devant
    [[T.fx0 + 16, T.fy], [T.fx1 - 16, T.fy], [T.bx0 + 6, T.by + 4], [T.bx1 - 6, T.by + 4]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0], q[1] + (q[1] > 800 ? 70 : 24)]], q[1] > 800 ? 8 : 4, C.INK, 0.2));
    // les deux pans de la nappe qui tombent sur les côtés, puis le dessus, d'un blanc trop blanc
    P.forme(x, r, [[T.fx0, T.fy], [T.bx0, T.by], [T.bx0 - 3, T.by + 14], [T.fx0 - 8, T.fy + 54]], '#e6e2d6', '#a9a49a', 4);
    P.forme(x, r, [[T.fx1, T.fy], [T.bx1, T.by], [T.bx1 + 3, T.by + 14], [T.fx1 + 8, T.fy + 54]], '#e6e2d6', '#a9a49a', 4);
    P.forme(x, r, [[T.fx0, T.fy], [T.bx0, T.by], [T.bx1, T.by], [T.fx1, T.fy]], '#ffffff', '#a9a49a', 5);
    P.forme(x, r, [[T.fx0, T.fy], [T.fx1, T.fy], [T.fx1 + 6, T.fy + 54], [T.fx0 - 6, T.fy + 54]], '#f3f1ea', '#a9a49a', 5);
    for (let i = 1; i < 6; i++) { x.save(); x.globalAlpha = 0.35; const px = lerp(T.fx0, T.fx1, i / 6); K.line(x, r, [[px, T.fy + 4], [px + (i - 3) * 2, T.fy + 52]], 2, '#b9b4a8', 0.8); x.restore(); }
    // les couverts, du fond vers le devant : assiette, pain chaud
    seats.slice().sort((a, b) => b[1] - a[1]).forEach((sv, i) => {
      const [cx, cy, k] = at(sv[0], sv[1]);
      K.blob(x, r, cx, cy, 26 * k, 10 * k, '#f6f2e6', Math.max(1.2, 2.5 * k)); K.blob(x, r, cx, cy, 15 * k, 5.5 * k, '#ece6d6', 0);
      bread(x, r, cx, cy - 6 * k, k * 0.9);
    });
    // un chandelier au milieu, éteint d'un côté
    const [mx, my, mk] = at(0.5, 0.45);
    K.shape(x, r, [[mx - 18 * mk, my], [mx + 18 * mk, my], [mx + 8 * mk, my - 14 * mk], [mx - 8 * mk, my - 14 * mk]], C.BRASS, 3);
    K.line(x, r, [[mx, my - 14 * mk], [mx, my - 64 * mk]], 5 * mk, C.BRASS, 0.2);
    K.line(x, r, [[mx - 26 * mk, my - 60 * mk], [mx + 26 * mk, my - 60 * mk]], 4 * mk, C.BRASS, 0.2);
    [-26, 26].forEach(d => K.shape(x, r, [[mx + d * mk - 4 * mk, my - 60 * mk], [mx + d * mk + 4 * mk, my - 60 * mk], [mx + d * mk + 4 * mk, my - 86 * mk], [mx + d * mk - 4 * mk, my - 86 * mk]], '#f4ecd6', 2));
    // la carte du menu, debout sur le devant de la table
    P.ombre(x, 262, 884 + DY, 30, 5, 0.3);
    K.shape(x, r, [[234, 824 + DY], [284, 821 + DY], [287, 880 + DY], [237, 883 + DY]], '#f6efdc', 3);
    S.text(x, 'MENU', 260, 838 + DY, 10, C.RED, { spacing: 2, rot: -0.04 }); [854 + DY, 864 + DY].forEach(yy => K.line(x, r, [[244, yy], [278, yy - 2]], 1.2, C.INK, 0.2));
    // le soir : tout se dore, les coins tombent dans le violet
    P.voile(x, '#ff9a60', 0.08, 'soft-light');
    P.lumiere(x, { ombre: '#24143a', force: 0.28, feux: [{ x: 1320, y: 640, r: 1100, k: 1 }, { x: 260, y: 700 + DY, r: 440, k: 1, c: '255,250,236', a: 0.3 }, { x: mx, y: my - 80, r: 220, k: 0.9, c: '255,210,140', a: 0.2 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 0.8 }] });
    S.fiche(x);
    S.enseigne(x, r, 'pierre');
    S.cartel(x, r);
    P.vignette(x, 0.45, 960, 560, 720, 1350, '30,14,40');
    // retient les deux bougies pour les flammes
    T.c1 = [mx - 26 * mk, my - 86 * mk, mk]; T.c2 = [mx + 26 * mk, my - 86 * mk, mk];
  });
  // la nappe trop blanche luit doucement, comme si elle attendait
  S.halo(260, 760 + DY, 250, { c: 'blanc', min: 0.35, T: 3.5, sy: 0.6 });
  // une seule bougie brûle (l'autre est éteinte)
  S.flamme(T.c1[0], T.c1[1] + 2, 26 * T.c1[2] + 12);
  S.halo(T.c1[0], T.c1[1] - 10, 60, { c: 'feu', min: 0.6, T: 1.3 });
  // la vapeur des pains les plus proches : trois fils qui montent et se défont
  const steam = k => S.piece('vapeur_' + k, 60, 560 + DY, 420, 380, (x, r) => {
    x.save(); x.globalAlpha = 0.5;
    seats.filter(sv => sv[1] < 0.5).forEach((sv, i) => { const [cx, cy, s] = at(sv[0], sv[1]); const h = 60 * s, ph = (k + i) % 3;
      K.line(x, r, [[cx, cy - 16 * s], [cx + (ph - 1) * 6 * s, cy - 16 * s - h * 0.5], [cx + (1 - ph) * 5 * s, cy - 16 * s - h]], 2.2 * s, '#fffaf0', 1.4); });
    x.restore();
  }, { brut: true });
  S.calque({ frames: [steam(0), steam(1), steam(2)], durees: [0.5, 0.5, 0.5], alphaMin: 0.5, alphaT: 2.2 });
};
