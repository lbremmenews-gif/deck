// Le Bras droit : un billot, un linge propre, un hachoir. Au-dessus, quatre manches vides pendues à une tringle, une par joueur :
// on clique la manche de celui qui donne son bras. Le linge plié, sur son tabouret : refuser (la case 9, « Refuser », dans le jeu).
// Les manches sont toutes de lin : le jeu range les joueurs par siège, pas par héros ; c'est l'étiquette qui dit à qui est la manche.
window.SCENES = window.SCENES || {};
window.SCENES.lieu_bras = S => {
  const { C, K } = S, G = window.CARTE;
  S.sansFiche();
  S.textes({
    name: 'Le Bras droit', mode: 'Public', vocal: false,
    text: "Un billot, un linge propre. La table donne le bras de l'un des siens : il n'aura plus d'énergie un tour sur deux. En échange, une relique et 2 cartes améliorées pour chacun. On dit qu'un bras, ici, peut repousser.",
    rules: "Vote à patte levée. Le bras d'un joueur, ou rien. À égalité, le Chef tranche.",
    options: [{ label: 'Le Rat', text: "Plus d'énergie un tour sur deux." }, { label: 'Le Crapaud', text: "Plus d'énergie un tour sur deux." }, { label: 'Le Hibou', text: "Plus d'énergie un tour sur deux." }, { label: 'Le Serpent', text: "Plus d'énergie un tour sur deux." }],
    // la case 9 : « Refuser » (le jeu la trouve par son nom)
    more: [9, { label: 'Refuser', text: 'Le billot reste propre. Personne ne gagne rien.' }],
  });
  S.layout('objets');
  S.decor((x, r) => {
    G.ciel(S, x, { ground: 720, seed: 47, heure: 'gris', sx: 450, sy: 250 });
    // la tringle
    K.line(x, r, [[40, 316], [860, 310]], 7, C.INK, 0.2); [40, 860].forEach(px => K.blob(x, r, px, 313, 9, 9, C.BRASS, 3));
    // le billot et son hachoir
    S.P.ombre(x, 260, 904, 150, 18, 0.4, '#232a3c'); S.P.ombre(x, 630, 902, 100, 12, 0.35, '#232a3c'); S.P.forme(x, r, [[150, 790], [370, 786], [380, 900], [140, 904]], '#9a6a40', '#4a2c1a', 5);
    K.blob(x, r, 260, 788, 112, 22, '#c9a47a', 4.5); [30, 52, 74].forEach(rr => K.blob(x, r, 260, 788, rr, rr * 0.2, null, 1.4));
    K.shape(x, r, [[300, 760], [356, 744], [366, 772], [312, 788]], '#c9ccd0', 4); K.line(x, r, [[358, 756], [420, 736]], 7, '#5b3f2a', 0.2);
    G.lumiere(S, x, { cx: 300, cy: 760, r: 620 });
    S.support(x, r, 'feuille');
  });
  // quatre manches vides, une par joueur
  [130, 330, 530, 730].forEach((cx, i) => {
    const sleeve = S.piece('manche_' + i, cx - 70, 300, 140, 300, (x, r) => {
      K.line(x, r, [[cx, 312], [cx, 340]], 2.5, C.INK, 0.3); K.shape(x, r, [[cx - 30, 340], [cx + 30, 340], [cx + 4, 354], [cx - 4, 354]], C.INK, 2);
      K.shape(x, r, [[cx - 34, 352], [cx + 34, 352], [cx + 40, 500], [cx + 26, 560], [cx - 20, 566], [cx - 36, 500]], ['#e9e0c8', '#ddd2b8', '#e9e0c8', '#ddd2b8'][i], 4.5);
      K.line(x, r, [[cx - 22, 540], [cx + 22, 536]], 3, C.CREAM, 0.4);
    });
    S.objet({ option: i, piece: sleeve, tag: [cx, 640, 190, 92], son: 'plume', bob: 3, bobT: 3.2, phase: i * 0.8 });
  });
  // le linge plié sur son tabouret : refuser
  const linen = S.piece('linge', 500, 740, 260, 170, (x, r) => {
    [-1, 1].forEach(m => K.line(x, r, [[630 + m * 60, 820], [630 + m * 70, 900]], 7, '#5b3f2a', 0.2));
    K.shape(x, r, [[550, 800], [710, 800], [714, 824], [546, 824]], '#8a6a46', 4);
    K.shape(x, r, [[566, 770], [694, 768], [700, 800], [560, 802]], '#fbf8f0', 4); K.line(x, r, [[566, 784], [696, 782]], 1.6, C.STONE2, 0.3);
  });
  S.objet({ option: 9, piece: linen, tag: [640, 960, 300, 92], son: 'feuilles' });
  G.vie(S, { sx: 450, sy: 250, ground: 720 });
  S.bruit('chaine', 8, 0.12, 2);
};
