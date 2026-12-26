// La Longue-Vue : une longue-vue de cuivre vissée au bord du nuage, braquée sur l'étage ; à ses pieds, une malle ficelée.
// Les deux réponses : la longue-vue (regarder, un fait vrai sur la Porte) et la malle (fouiller, un paquet de cartes pour chacun).
window.SCENES = window.SCENES || {};
window.SCENES.lieu_longue_vue = S => {
  const { C, K } = S, G = window.CARTE;
  S.sansFiche();
  S.textes({
    name: 'La Longue-Vue', mode: 'Public', vocal: false,
    text: 'Une longue-vue de cuivre, vissée au bord du nuage. On peut y regarder une fois : chercher la Porte, ou fouiller la malle à ses pieds.',
    rules: 'Vote à patte levée. À égalité, le Chef tranche.',
    options: [{ label: 'Regarder', text: 'Un fait vrai sur la Porte, dit à tous' }, { label: 'Fouiller', text: 'Un paquet de cartes pour chacun' }],
  });
  S.layout('objets');
  S.decor((x, r) => {
    G.ciel(S, x, { ground: 1300, seed: 45, ville: 0, heure: 'azur', sx: 760, sy: 200, nu: 1, far: [[1500, 330, 520, 130], [120, 250, 380, 100], [700, 660, 300, 70]] });
    S.P.ombre(x, 330, 480, 300, 110, 0.25, '#1c3464');
    // une trouée dans les nuages : loin en bas, l'étage, ses cases comme des champs vus d'avion
    K.blob(x, r, 330, 470, 270, 96, '#b9c6a8', 4);
    x.save(); x.beginPath(); x.ellipse(330, 470, 262, 90, 0, 0, Math.PI * 2); x.clip(); x.globalAlpha = 0.55;
    for (let i = -6; i < 7; i++) for (let j = -3; j < 4; j++) { const cx = 330 + (i - j) * 46, cy = 470 + (i + j) * 17; K.shape(x, r, [[cx, cy - 15], [cx + 44, cy], [cx, cy + 15], [cx - 44, cy]], (i * 7 + j * 3) % 4 ? '#d4dcb8' : '#e6d6a0', 1.2); }
    x.restore();
    S.P.lueur(x, 420, 452, 70, '255,236,160', 0.9); S.text(x, '?', 420, 452, 30, C.RED, { spacing: 0 });
    // le bord du nuage, en avant
    G.nuage(S, x, 700, 45, {});
    G.ville(S, x, 0, S.vue() === 'info' ? 1700 : 1748, S.vue() === 'info' ? 990 : 880);
    [[190, 884, 130], [540, 884, 120]].forEach(q => S.P.ombre(x, q[0], q[1], q[2], 14, 0.35, '#3a4a7a'));
    G.lumiere(S, x, { cx: 400, cy: 560 });
    S.support(x, r, 'feuille');
  });
  // la longue-vue sur son trépied
  const scope = S.piece('longue_vue', 360, 440, 360, 460, (x, r) => {
    [[440, 880], [540, 888], [640, 878]].forEach(f => G.reflet(S, x, r, [[536, 720], [544, 720], [f[0] + 4, f[1]], [f[0] - 4, f[1]]], G.BOIS, [Math.min(540, f[0]) - 6, 0, Math.max(540, f[0]) + 6, 0], 3.5));
    G.reflet(S, x, r, K.ellipsePts(540, 716, 12, 10, 18), G.OR, [530, 706, 550, 726], 3);
    x.save(); x.translate(540, 708); x.rotate(Math.PI + 0.62);   // braquée sur la trouée, en haut à gauche
    const CUIVRE = ['#7a4e18', '#e8b45a', '#fff0b8', '#c98a2e', '#5a3410'];
    G.reflet(S, x, r, [[-90, -20], [120, -20], [120, 20], [-90, 20]], CUIVRE, [0, -20, 0, 20], 5);
    G.reflet(S, x, r, [[120, -25], [160, -25], [160, 25], [120, 25]], ['#6a4214', '#d6a446', '#f6dc96', '#a87a22', '#4a2c0c'], [0, -25, 0, 25], 4);
    G.reflet(S, x, r, [[-118, -12], [-90, -12], [-90, 12], [-118, 12]], ['#3e2414', '#8a6240', '#3e2414'], [0, -12, 0, 12], 4);
    G.reflet(S, x, r, K.ellipsePts(160, 0, 6, 22, 16), ['#e6f2ff', '#7fa6c8'], [160, -22, 160, 22], 3);
    [-20, 40].forEach(xx => K.line(x, r, [[xx, -20], [xx, 20]], 2.5, C.INK, 0.3));
    x.restore();
  });
  S.objet({ option: 0, piece: scope, tag: [560, 950, 340, 110], son: 'verre' });
  // la malle ficelée
  const trunk = S.piece('malle', 60, 700, 260, 200, (x, r) => {
    S.P.forme(x, r, [[80, 760], [300, 756], [304, 880], [76, 884]], '#9a7048', '#4a2e1c', 5);
    S.P.forme(x, r, [[76, 760], [80, 724], [300, 720], [304, 756]], '#b48a5c', '#7a5a3a', 5);
    [140, 240].forEach(xx => G.reflet(S, x, r, [[xx - 5, 722], [xx + 5, 722], [xx + 7, 882], [xx - 3, 882]], ['#a87a22', '#f6d36a', '#7a5418'], [xx - 5, 0, xx + 5, 0], 2.5));
    // la ficelle qui fait le tour, nouée
    K.line(x, r, [[78, 812], [190, 808], [302, 806]], 5, '#7a4a2a', 0.5); K.line(x, r, [[78, 812], [190, 808], [302, 806]], 2, '#d9b47a', 0.5);
    K.line(x, r, [[190, 808], [178, 836]], 3.5, '#d9b47a', 0.5); K.line(x, r, [[190, 808], [206, 834]], 3.5, '#d9b47a', 0.5);
    G.reflet(S, x, r, [[178, 764], [204, 764], [204, 792], [178, 792]], G.OR, [178, 764, 204, 792], 3);
  });
  S.objet({ option: 1, piece: trunk, tag: [190, 950, 300, 110], son: 'cles' });
  // le vent fait passer un petit nuage devant la longue-vue
  const cloudlet = S.piece('nuage_passe', 120, 330, 360, 140, (x, r) => [[-50, 6, 50, 18], [0, -4, 60, 24], [50, 6, 46, 16]].forEach(p => K.blob(x, r, 300 + p[0], 400 + p[1], p[2], p[3], '#fbf8f0', 2.5)));
  S.calque({ frames: [cloudlet], bx: 90, bobT: 9, alphaMin: 0.4, alphaT: 9 });
  G.vie(S, { sx: 760, sy: 200, sansNuage: 1 });
  S.bruit('vent', 9, 0.18, 4);
};
