// Le Chantier des Pyramides (« ce sont les extraterrestres qui les ont bâties ») : une pyramide aux trois quarts finie, des grues en forme de
// soucoupe, un contremaître à antennes qui regarde sa montre. Les réponses : un bloc de pierre sur son traîneau (porter une pierre) et une
// chaise longue sous un parasol (regarder). Les soucoupes flottent et bourdonnent.
window.SCENES = window.SCENES || {};
window.SCENES.pyramides = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 700, '#f0d9a2', '#f6ead0');
    K.blob(x, r, 1820, 120, 70, 70, '#f6c05a', 0);
    K.shape(x, r, [[-10, 700], [600, 680], [1930, 700], [1930, 1090], [-10, 1090]], '#e2c27a', 6);
    for (let i = 0; i < 10; i++) K.line(x, r, [[r() * 860, 740 + r() * 200], [r() * 860 + 60, 740 + r() * 200]], 1.4, '#c9a75c', 0.5);
    // la pyramide sans sa pointe
    K.shape(x, r, [[180, 700], [380, 400], [520, 400], [720, 700]], '#d8b46a', 7);
    for (let k = 1; k < 7; k++) K.line(x, r, [[380 - k * 28.5, 400 + k * 43], [520 + k * 28.5, 400 + k * 43]], 2, '#b08a46', 0.5);
    K.line(x, r, [[380, 400], [520, 400]], 4, C.INK, 0.2);
    // le contremaître à antennes
    K.blob(x, r, 790, 620, 28, 60, '#9fb097', 5); K.blob(x, r, 790, 540, 30, 30, '#9fb097', 5);
    K.blob(x, r, 780, 536, 8, 10, C.INK, 0); K.blob(x, r, 800, 536, 8, 10, C.INK, 0);
    [[778, 512, 766, 480], [802, 512, 814, 480]].forEach(l => { K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 2, C.INK, 0.2); K.blob(x, r, l[2], l[3], 5, 5, C.RED, 0); });
    K.blob(x, r, 818, 610, 8, 8, '#f1e7cf', 2);
    S.support(x, r, 'pierre', { fill: '#efe2c0' });
  });
  // une soucoupe-grue qui flotte au-dessus, son câble pend vers la pointe manquante
  const crane = S.piece('soucoupe', 300, 290, 300, 120, (x, r) => {
    K.blob(x, r, 450, 330, 120, 22, '#c9ccd0', 5); K.blob(x, r, 450, 316, 50, 26, '#a9cbe0', 4);
    K.line(x, r, [[450, 350], [450, 400]], 2, C.INK, 0.3); K.blob(x, r, 450, 400, 6, 6, C.INK, 0);
    [380, 420, 480, 520].forEach(px => K.blob(x, r, px, 340, 5, 4, '#ffe48a', 0));
  });
  S.calque({ frames: [crane], bob: 10, bobT: 3.2, bx: 14, sons: ['ovni'], durees: [6], volume: 0.12 });
  // le bloc de pierre sur son traîneau : porter une pierre
  const block = S.piece('bloc', 80, 720, 300, 170, (x, r) => { S.box(x, r, 120, 740, 330, 840, '#d8b46a', 6); K.line(x, r, [[100, 860], [350, 856]], 8, C.WOOD, 0.2); K.line(x, r, [[350, 856], [380, 830]], 6, C.WOOD, 0.2); K.line(x, r, [[160, 760], [200, 820]], 1.4, '#b08a46', 0.5); });
  S.objet({ option: 0, piece: block, tag: [230, 950, 330, 110], son: 'gros_coup' });
  // la chaise longue et son parasol : regarder
  const chair = S.piece('chaise_longue', 500, 600, 330, 280, (x, r) => {
    K.line(x, r, [[520, 860], [600, 790], [760, 790], [790, 860]], 5, C.WOOD, 0.2); K.shape(x, r, [[600, 790], [760, 790], [740, 800], [596, 802]], '#e0a0b0', 3); K.line(x, r, [[600, 790], [560, 740]], 5, C.WOOD, 0.2);
    K.line(x, r, [[700, 860], [700, 640]], 4, C.INK, 0.2); K.shape(x, r, [[580, 680], [700, 610], [820, 680]], '#e8842c', 4);
  });
  S.objet({ option: 1, piece: chair, tag: [640, 950, 330, 110], son: 'souffle' });
};
