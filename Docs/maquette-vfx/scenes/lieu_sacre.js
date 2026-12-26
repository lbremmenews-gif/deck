// Le Sacre : une couronne, une seule, qui flotte au-dessus de quatre tabourets de velours. Chaque tabouret est un joueur : on vote
// en cliquant celui qu'on couronne. La couronne passe doucement de l'un à l'autre, comme si elle hésitait.
// Tous les tabourets du même velours : les sièges ne suivent pas l'ordre des héros ; l'étiquette dit qui est assis là.
window.SCENES = window.SCENES || {};
window.SCENES.lieu_sacre = S => {
  const { C, K } = S, G = window.CARTE;
  S.sansFiche();
  S.textes({
    name: 'Le Sacre', mode: 'Public', vocal: false,
    text: 'Une couronne, une seule. Elle hésite.',
    rules: 'La couronne va à celui qui a le plus de voix. À égalité, le Chef tranche.',
    groupe: { de: 0, a: 3, titre: 'Qui portera la couronne ?', texte: 'Il gagne 12 PV max, un soin complet, 2 cartes améliorées et un paquet de cartes' },
    options: [{ label: 'Le Rat', text: 'Porte la couronne.' }, { label: 'Le Crapaud', text: 'Porte la couronne.' }, { label: 'Le Hibou', text: 'Porte la couronne.' }, { label: 'Le Serpent', text: 'Porte la couronne.' }],
  });
  S.layout('objets');
  S.decor((x, r) => {
    G.ciel(S, x, { ground: 700, seed: 43, heure: 'or', sx: 450, sy: 470 });
    // deux bannières qui tombent du ciel
    [[90, C.RED], [790, C.BLUE]].forEach(b => { S.P.forme(x, r, [[b[0] - 34, -10], [b[0] + 34, -10], [b[0] + 34, 300], [b[0], 270], [b[0] - 34, 300]], b[1], S.P.mix(b[1], '#1a1020', 0.45), 5); K.blob(x, r, b[0], 120, 16, 16, C.YELLOW, 3); });
    // un tapis rouge sous les tabourets
    S.P.ombre(x, 446, 906, 440, 22, 0.35, '#6a3a1a'); S.P.forme(x, r, [[40, 830], [840, 824], [870, 900], [20, 906]], '#c2412b', '#7c2420', 5); [130, 330, 530, 730].forEach(cx => S.P.ombre(x, cx, 868, 66, 10, 0.4)); K.shape(x, r, [[60, 842], [820, 836], [840, 890], [44, 894]], null, 2);
    G.lumiere(S, x, { cx: 450, cy: 600 });
    S.support(x, r, 'parchemin');
  });
  // quatre tabourets de velours, un par joueur
  [130, 330, 530, 730].forEach((cx, i) => {
    const stool = S.piece('tabouret_' + i, cx - 80, 660, 160, 220, (x, r) => {
      // des pieds tournés, une ceinture de laiton, un coussin de velours bombé qui brille dessus
      [-1, 1].forEach(m => G.reflet(S, x, r, [[cx + m * 44 - 5, 762], [cx + m * 44 + 5, 762], [cx + m * 52 + 4, 868], [cx + m * 52 - 4, 868]], G.BOIS, [cx + m * 48 - 6, 0, cx + m * 48 + 6, 0], 3.5));
      G.reflet(S, x, r, [[cx - 62, 740], [cx + 62, 740], [cx + 58, 770], [cx - 58, 770]], G.OR, [0, 740, 0, 770], 4);
      G.reflet(S, x, r, K.ellipsePts(cx, 726, 64, 26, 28), ['#c25a66', '#8a3442', '#4a1620'], [cx - 20, 700, cx + 10, 752], 4.5);
      S.P.halo(x, cx - 14, 716, 30, '255,200,200', 0.35, 0.4);
      [-1, 0, 1].forEach(m => G.reflet(S, x, r, K.ellipsePts(cx + m * 40, 754, 7, 8, 14), G.OR, [cx + m * 40 - 6, 746, cx + m * 40 + 6, 762], 2));
    });
    S.objet({ option: i, piece: stool, tag: [cx, 948, 190, 84], son: 'plume', bob: 0 });
  });
  // la couronne, au-dessus, qui passe d'un tabouret à l'autre
  const crown = k => S.piece('couronne_' + k, 20 + k * 200, 420, 240, 230, (x, r) => {
    const cx = 130 + k * 200, cy = 540;
    S.P.halo(x, cx, cy, 96, '255,226,130', 0.7);
    const cour = [[cx - 48, cy + 26], [cx - 52, cy - 22], [cx - 26, cy], [cx, cy - 34], [cx + 26, cy], [cx + 52, cy - 22], [cx + 48, cy + 26]];
    G.reflet(S, x, r, cour, ['#a87a22', '#f6d36a', '#fff4c0', '#d9a531', '#7a5418'], [cx - 52, 0, cx + 52, 0], 4.5);
    G.reflet(S, x, r, [[cx - 50, cy + 10], [cx + 50, cy + 10], [cx + 48, cy + 26], [cx - 48, cy + 26]], ['#f0c552', '#a87a22'], [0, cy + 10, 0, cy + 26], 3);
    [[cx - 52, cy - 26], [cx, cy - 38], [cx + 52, cy - 26]].forEach(q => { G.reflet(S, x, r, K.ellipsePts(q[0], q[1], 7, 7, 14), ['#ff8a6a', '#c2412b', '#6e1c18'], [q[0] - 5, q[1] - 5, q[0] + 5, q[1] + 5], 2.5); });
    G.reflet(S, x, r, K.ellipsePts(cx, cy + 18, 8, 6, 14), ['#8ab4e8', '#3f6b8e', '#1c3464'], [cx - 6, cy + 12, cx + 6, cy + 24], 2.5);
  });
  G.vie(S, { sx: 450, sy: 470, ground: 700 });
  S.calque({ frames: [crown(0), crown(1), crown(2), crown(3), crown(2), crown(1)], durees: [1.6, 1.6, 1.6, 1.6, 1.6, 1.6], sons: ['', 'tictac', '', 'tictac', '', 'tictac'], volume: 0.12, bob: -8, bobT: 1.8 });
};
