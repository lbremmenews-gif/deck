// Le Sacre : une couronne, une seule, qui flotte au-dessus de quatre tabourets de velours. Chaque tabouret est un joueur : on vote
// en cliquant celui qu'on couronne. La couronne passe doucement de l'un à l'autre, comme si elle hésitait.
// Tous les tabourets du même velours : les sièges ne suivent pas l'ordre des héros ; l'étiquette dit qui est assis là.
window.SCENES = window.SCENES || {};
window.SCENES.lieu_sacre = S => {
  const { C, K } = S, G = window.CARTE;
  S.sansFiche();
  S.textes({
    name: 'Le Sacre', mode: 'Public', vocal: false,
    text: 'Une couronne, une seule. Celui que la table couronne gagne 12 PV max, se soigne en entier, améliore 2 cartes et prend un paquet de cartes. Les autres regardent.',
    rules: 'Vote à patte levée. La couronne va à qui a le plus de voix. À égalité, le Chef tranche.',
    options: [{ label: 'Le Rat', text: '' }, { label: 'Le Crapaud', text: '' }, { label: 'Le Hibou', text: '' }, { label: 'Le Serpent', text: '' }],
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
      [-1, 1].forEach(m => K.line(x, r, [[cx + m * 44, 760], [cx + m * 52, 868]], 8, '#5b3f2a', 0.2));
      K.shape(x, r, [[cx - 62, 740], [cx + 62, 740], [cx + 58, 770], [cx - 58, 770]], C.BRASS, 4);
      K.blob(x, r, cx, 728, 64, 24, '#7a2f3a', 4.5);
      [-1, 0, 1].forEach(m => K.blob(x, r, cx + m * 40, 752, 7, 8, C.YELLOW, 2));
    });
    S.objet({ option: i, piece: stool, tag: [cx, 948, 190, 84], son: 'plume', bob: 0 });
  });
  // la couronne, au-dessus, qui passe d'un tabouret à l'autre
  const crown = k => S.piece('couronne_' + k, 60 + k * 200, 420, 200, 200, (x, r) => {
    const cx = 130 + k * 200, cy = 540;
    S.P.halo(x, cx, cy, 96, '255,226,130', 0.7);
    K.shape(x, r, [[cx - 48, cy + 26], [cx - 52, cy - 22], [cx - 26, cy], [cx, cy - 34], [cx + 26, cy], [cx + 52, cy - 22], [cx + 48, cy + 26]], C.YELLOW, 4.5);
    [[cx - 52, cy - 26], [cx, cy - 38], [cx + 52, cy - 26]].forEach(q => K.blob(x, r, q[0], q[1], 7, 7, C.RED, 2.5));
    K.blob(x, r, cx, cy + 12, 8, 8, C.BLUE, 2.5);
  });
  G.vie(S, { sx: 450, sy: 470, ground: 700 });
  S.calque({ frames: [crown(0), crown(1), crown(2), crown(3), crown(2), crown(1)], durees: [1.6, 1.6, 1.6, 1.6, 1.6, 1.6], sons: ['', 'tictac', '', 'tictac', '', 'tictac'], volume: 0.12, bob: -8, bobT: 1.8 });
};
