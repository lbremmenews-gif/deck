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
    K.line(x, r, [[40, 316], [860, 310]], 9, C.INK, 0.2); K.line(x, r, [[44, 314], [856, 308]], 3, '#8a8478', 0.2); [40, 860].forEach(px => G.reflet(S, x, r, K.ellipsePts(px, 313, 10, 10, 16), G.OR, [px - 8, 305, px + 8, 321], 3));
    // le billot et son hachoir
    S.P.ombre(x, 260, 904, 150, 18, 0.4, '#232a3c'); S.P.ombre(x, 630, 902, 100, 12, 0.35, '#232a3c'); S.P.forme(x, r, [[150, 790], [370, 786], [380, 900], [140, 904]], '#9a6a40', '#4a2c1a', 5);
    S.P.dans(x, r, [[150, 790], [370, 786], [380, 900], [140, 904]], 0, () => { x.save(); x.globalAlpha = 0.35; [190, 236, 288, 330].forEach(xx => K.line(x, r, [[xx, 800], [xx + (xx - 260) * 0.08, 900]], 2, C.INK, 2)); x.restore(); });
    G.reflet(S, x, r, K.ellipsePts(260, 788, 112, 22, 30), ['#e8cfa4', '#c9a47a', '#9a7a52'], [200, 766, 300, 810], 4.5); [30, 52, 74].forEach(rr => K.blob(x, r, 260, 788, rr, rr * 0.2, null, 1.4));
    // une entaille sombre dans le billot, et le hachoir planté
    K.line(x, r, [[300, 790], [340, 780]], 5, '#4a2c1a', 0.3);
    G.reflet(S, x, r, [[300, 760], [356, 744], [366, 772], [312, 788]], G.METAL, [300, 744, 366, 788], 4); K.line(x, r, [[304, 766], [356, 750]], 2, '#ffffff', 0.3);
    G.reflet(S, x, r, [[356, 752], [420, 732], [424, 742], [360, 762]], G.BOIS, [0, 732, 0, 762], 3);
    G.lumiere(S, x, { cx: 300, cy: 760, r: 620 });
    S.support(x, r, 'feuille');
  });
  // quatre manches vides, une par joueur
  [130, 330, 530, 730].forEach((cx, i) => {
    const sleeve = S.piece('manche_' + i, cx - 70, 300, 140, 300, (x, r) => {
      K.line(x, r, [[cx, 312], [cx, 340]], 2.5, C.INK, 0.3); K.shape(x, r, [[cx - 30, 340], [cx + 30, 340], [cx + 4, 354], [cx - 4, 354]], C.INK, 2);
      // une manche de lin vide : les plis, l'ombre dedans, le bord de la manchette
      const manche = [[cx - 34, 352], [cx + 34, 352], [cx + 40, 500], [cx + 26, 560], [cx - 20, 566], [cx - 36, 500]];
      G.reflet(S, x, r, manche, ['#a89c84', '#f6efdc', '#e2d6bc', '#9c907a'], [cx - 38, 0, cx + 40, 0], 4.5);
      S.P.dans(x, r, manche, 0, () => { x.save(); x.globalAlpha = 0.35; [[-14, 360, -10, 540], [8, 360, 14, 550], [24, 420, 28, 520]].forEach(l => K.line(x, r, [[cx + l[0], l[1]], [cx + l[2], l[3]]], 1.8, C.INK, 2)); x.restore(); });
      G.reflet(S, x, r, [[cx - 24, 534], [cx + 28, 528], [cx + 26, 560], [cx - 20, 566]], ['#5a5048', '#2a2420'], [0, 530, 0, 566], 3);
      K.line(x, r, [[cx - 24, 534], [cx + 28, 528]], 5, '#f6efdc', 0.4);
    });
    S.objet({ option: i, piece: sleeve, tag: [cx, 640, 190, 92], son: 'plume', bob: 3, bobT: 3.2, phase: i * 0.8 });
  });
  // le linge plié sur son tabouret : refuser
  const linen = S.piece('linge', 500, 740, 260, 170, (x, r) => {
    [-1, 1].forEach(m => G.reflet(S, x, r, [[630 + m * 60 - 4, 822], [630 + m * 60 + 4, 822], [630 + m * 70 + 4, 900], [630 + m * 70 - 4, 900]], G.BOIS, [630 + m * 65 - 6, 0, 630 + m * 65 + 6, 0], 3));
    S.P.forme(x, r, [[550, 800], [710, 800], [714, 824], [546, 824]], '#b48a5c', '#5b3f2a', 4);
    S.P.forme(x, r, [[566, 770], [694, 768], [700, 800], [560, 802]], '#ffffff', '#d9d0bc', 4); K.line(x, r, [[566, 784], [696, 782]], 1.6, C.STONE2, 0.3);
    K.line(x, r, [[600, 770], [600, 800]], 3, '#c2412b', 0.3);
  });
  S.objet({ option: 9, piece: linen, tag: [640, 960, 300, 92], son: 'feuilles' });
  G.vie(S, { sx: 450, sy: 250, ground: 720 });
  S.bruit('chaine', 8, 0.12, 2);
};
