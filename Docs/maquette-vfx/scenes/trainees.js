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
    // à droite, une montgolfière monte voir de plus près ; elle a un œil, elle aussi
    P.ombre(x, 1752, 900, 130, 12, 0.35, '#1c3a1c'); { const d = []; for (let i = 0; i <= 22; i++) { const a = Math.PI * 0.86 + i / 22 * Math.PI * 1.28; d.push([1752 + Math.cos(a) * 160, 330 + Math.sin(a) * 178]); } d.push([1790, 560], [1714, 560]);
      P.dans(x, r, d, 8, () => { ['#e2503c', '#fbdc8c', '#3a78b8', '#fbdc8c', '#e2503c', '#fbdc8c', '#3a78b8'].forEach((c, i) => { x.fillStyle = c; x.beginPath(); const u = -1 + i * 2 / 7, v = -1 + (i + 1) * 2 / 7; x.moveTo(1752, 130); x.quadraticCurveTo(1752 + u * 262, 330, 1752 + u * 40, 570); x.lineTo(1752 + v * 40, 570); x.quadraticCurveTo(1752 + v * 262, 330, 1752, 130); x.fill(); K.line(x, r, Array.from({ length: 12 }, (_, k) => { const t = k / 11; return [1752 + 2 * t * (1 - t) * u * 262 + t * t * u * 40, (1 - t) * (1 - t) * 130 + 2 * t * (1 - t) * 330 + t * t * 570]; }), 4, C.INK, 0.4); }); }); }
    K.blob(x, r, 1752, 330, 74, 74, '#fbf0d8', 6); K.almond(x, r, 1752, 330, 52, 31, C.BLUE, 0, 0, 1); P.forme(x, r, [[1710, 552], [1794, 552], [1798, 578], [1706, 578]], '#d8483c', '#8a2834', 5);
    [[1712, 578, 1716, 672], [1792, 578, 1788, 672]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 4, C.INK, 0.2)); K.shape(x, r, [[1740, 632], [1752, 594], [1764, 632]], '#f8c040', 3.5); P.forme(x, r, [[1702, 668], [1802, 668], [1792, 746], [1712, 746]], '#d89c5c', '#8a5438', 6); [694, 720].forEach(y => K.line(x, r, [[1706, y], [1798, y]], 3, C.INK, 0.4)); [1728, 1752, 1776].forEach(q => K.line(x, r, [[q, 670], [q, 744]], 2.5, C.INK, 0.4)); P.forme(x, r, [[1694, 658], [1810, 658], [1810, 676], [1694, 676]], '#a86c44', '#6c3c34', 5);
    K.line(x, r, [[1716, 746], [1660, 840], [1612, 880]], 4, C.INK, 0.6); P.forme(x, r, [[1590, 880], [1632, 880], [1638, 912], [1584, 912]], '#c8a07c', '#8a6450', 5);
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
