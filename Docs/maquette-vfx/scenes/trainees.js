// Les Traînées Blanches (les « chemtrails ») : un petit avion passe et repasse en laissant ses traînées, quelque chose de sucré retombe.
// Les réponses : une barbe à papa sur son bâton (respirer à fond), un parapluie ouvert (on revend les parapluies), et, pour le possédé seul,
// un bidon « PRODUIT B » (changer le produit, le bulletin de plus).
window.SCENES = window.SCENES || {};
window.SCENES.trainees = S => {
  const { C, K } = S;
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 760, '#a9cbe0', '#e6eef0');
    // des traînées déjà là, qui se croisent en grille
    [[[-10, 340], [900, 300]], [[-10, 560], [900, 420]], [[100, 300], [700, 640]], [[-10, 420], [500, 690]]].forEach(l => K.line(x, r, l, 14, '#ffffff', 0.6));
    K.shape(x, r, [[-10, 760], [1930, 740], [1930, 1090], [-10, 1090]], '#a8c07a', 6);
    for (let i = 0; i < 40; i++) K.line(x, r, [[r() * 880, 780 + r() * 200], [r() * 880 + 4, 770 + r() * 200]], 1.6, '#7a9a5a', 0.4);
    S.support(x, r, 'feuille');
  });
  // le petit avion : il passe et repasse
  const plane = S.piece('avion', 300, 270, 300, 140, (x, r) => {
    K.line(x, r, [[310, 340], [380, 336]], 18, '#ffffff', 0.8);
    K.shape(x, r, [[380, 330], [560, 322], [590, 336], [560, 350], [380, 350]], '#f4f1ea', 4);
    K.shape(x, r, [[450, 330], [490, 290], [510, 290], [490, 332]], '#e4dfd4', 3); K.shape(x, r, [[390, 330], [400, 300], [414, 300], [414, 332]], C.RED, 3);
    S.text(x, 'AUCUN PRODUIT', 490, 342, 8, C.INK);
  });
  S.calque({ frames: [plane], bx: 120, bobT: 6, bob: 0 });
  S.bruit('vent', 6, 0.18, 1);
  S.bruit('ovni', 9, 0.08, 4);
  // la barbe à papa : respirer à fond
  const candy = S.piece('barbe_a_papa', 90, 560, 240, 320, (x, r) => { K.line(x, r, [[210, 860], [210, 700]], 6, '#f4f1ea', 0.2); K.blob(x, r, 210, 650, 90, 80, '#f7b6c8', 5); K.blob(x, r, 180, 630, 40, 30, '#fbd2de', 0); });
  S.objet({ option: 0, piece: candy, tag: [210, 930, 300, 118], bob: -4, bobT: 3 });
  // le parapluie : on le revend
  const umb = S.piece('parapluie', 360, 560, 260, 320, (x, r) => { K.shape(x, r, [[380, 680], [490, 580], [600, 680]], C.BLUE, 5); [420, 450, 490, 530, 560].forEach(px => K.line(x, r, [[490, 590], [px, 676]], 1.6, C.INK, 0.3)); K.line(x, r, [[490, 680], [490, 850], [470, 860]], 5, C.INK, 0.2); });
  S.objet({ option: 1, piece: umb, tag: [500, 930, 280, 118], bob: -3, bobT: 3.6, phase: 1 });
  // le bidon du possédé
  const can = S.piece('bidon', 650, 680, 200, 200, (x, r) => { S.box(x, r, 680, 720, 820, 860, '#6f6559', 5); S.box(x, r, 760, 700, 800, 722, '#6f6559', 4); S.box(x, r, 694, 760, 806, 812, C.CREAM, 3); S.text(x, 'PRODUIT B', 750, 786, 15, C.RED, { spacing: 1 }); });
  S.objet({ option: -9, piece: can, tag: [760, 930, 220, 118], son: 'goutte' });
  // la poussière sucrée qui retombe
  const dust = k => S.piece('poussiere_' + k, 0, 300, 880, 600, (x, r) => { for (let i = 0; i < 50; i++) K.blob(x, r, r() * 870, 310 + (r() * 580 + k * 30) % 580, 2.4, 2.4, '#ffffff', 0); });
  S.calque({ frames: [dust(0), dust(1), dust(2)], durees: [0.6, 0.6, 0.6], alphaMin: 0.4, alphaT: 3, bob: 8, bobT: 1.8 });
};
