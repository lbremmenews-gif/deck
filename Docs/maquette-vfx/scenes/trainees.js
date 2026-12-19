// Les Traînées Blanches (les « chemtrails ») : un petit avion passe et repasse en laissant ses traînées, quelque chose de sucré retombe.
// Les réponses : une barbe à papa sur son bâton (respirer à fond), un parapluie ouvert (on revend les parapluies), et, pour le possédé seul,
// un bidon « PRODUIT B » (changer le produit, le bulletin de plus).
window.SCENES = window.SCENES || {};
window.SCENES.trainees = S => {
  const { C, K, P } = S;
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    // un grand ciel d'été, quadrillé : les traînées s'étalent, le soleil passe au travers
    P.ciel(x, 0, 770, [[0, '#3f86c8'], [0.6, '#9fd0e6'], [1, '#e6f2e0']]);
    P.lueur(x, 760, 330, 620, '255,244,200', 0.6); K.blob(x, r, 760, 330, 44, 44, '#fff8d8', 3);
    x.save(); x.filter = 'blur(7px)'; x.globalAlpha = 0.7; [[[-10, 340], [900, 300], 30], [[-10, 560], [900, 420], 22], [[100, 300], [700, 640], 26], [[-10, 420], [500, 690], 18], [[300, 290], [900, 600], 14], [[900, 320], [1930, 180], 28], [[1000, 100], [1930, 500], 20]].forEach(l => { x.strokeStyle = '#ffffff'; x.lineWidth = l[2]; x.lineCap = 'round'; x.beginPath(); x.moveTo(l[0][0], l[0][1]); x.lineTo(l[1][0], l[1][1]); x.stroke(); }); x.restore();
    [[[-10, 340], [900, 300]], [[-10, 560], [900, 420]], [[100, 300], [700, 640]], [[-10, 420], [500, 690]]].forEach(l => K.line(x, r, l, 6, '#ffffff', 0.6));
    // la campagne : des collines, un village au loin, le pré
    P.collines(x, r, 730, 60, [0.3, 0.7, 0.4, 0.9, 0.5, 0.2, 0.6, 0.8, 0.4], '#8fb48a', '#7aa070', 3, 790);
    [[150, 716], [190, 712], [224, 718]].forEach(q => { K.shape(x, r, [[q[0] - 14, q[1]], [q[0] - 14, q[1] - 18], [q[0], q[1] - 30], [q[0] + 14, q[1] - 18], [q[0] + 14, q[1]]], '#f1e7cf', 2); }); K.shape(x, r, [[250, 716], [250, 670], [258, 650], [266, 670], [266, 716]], '#f1e7cf', 2);
    P.brume(x, 640, 770, '230,244,230', 0, 0.45);
    P.forme(x, r, [[-10, 760], [1930, 740], [1930, 1090], [-10, 1090]], '#b4d07a', '#4a7a3a', 6);
    P.herbe(x, r, 0, 770, 1920, 1070, 200, '#3a6a2a', 14);
    for (let i = 0; i < 40; i++) { const fx = r() * 1900, fy = 790 + r() * 270; K.blob(x, r, fx, fy, 4, 4, ['#f4f1ea', '#f4c542', '#f0a0b4'][i % 3], 1.5); }
    [[210, 884, 110], [490, 884, 120], [750, 884, 90]].forEach(q => P.ombre(x, q[0], q[1], q[2], 14, 0.4, '#1c3a1c'));
    // la lumière : plein jour, un peu trop blanc
    P.lumiere(x, { ombre: '#24406a', force: 0.26, feux: [{ x: 760, y: 330, r: 700, k: 1 }, { x: 450, y: 800, r: 620, k: 0.9 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.4, 760, 560, 700, 1350, '14,30,60');
  });
  S.partage('scene_rais', 760 - 480, 330 - 480, 960, 960, { alphaMin: 0.3, alphaT: 6, rot: 6, rotT: 26 });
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
