// Le Bug de l'An 2000 : un abri de béton plein de conserves. L'ordinateur beige affiche 31/12/1999, 23:59 ; les deux points clignent.
// Les réponses : le réveil (laisser sonner minuit), la multiprise (débrancher) ; le bulletin en plus du possédé : l'éphéméride (avancer l'horloge).
window.SCENES = window.SCENES || {};
window.SCENES.bug2000 = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const CANS = ['#d8402c', '#3566b8', '#f2c63a', '#4a8a4a', '#e8842c'];
  const can = (x, r, cx, by, w, h, col) => { P.forme(x, r, [[cx - w, by - h], [cx + w, by - h], [cx + w, by], [cx - w, by]], '#c9ccd8', '#6a6e80', 3, [cx - w, 0, cx + w, 0]); P.forme(x, r, [[cx - w, by - h * 0.78], [cx + w, by - h * 0.78], [cx + w, by - h * 0.22], [cx - w, by - h * 0.22]], col, P.mix(col, '#1c1024', 0.4), 2, [cx - w, 0, cx + w, 0]); };
  S.decor((x, r) => {
    // le béton, ses coulures, un tuyau
    P.mur(x, r, 0, 0, 1920, 770, { c0: '#a8c48c', c1: '#6c9a7c', clair: '#c0d8a0', sombre: '#4c7a68', bh: 190, bw: 380 });
    for (let i = 0; i < 9; i++) { const sx = 520 + r() * 380, sy = r() * 200; x.save(); x.globalAlpha = 0.2; K.line(x, r, [[sx, sy], [sx + 4, sy + 120 + r() * 200]], 5 + r() * 6, '#2a3028', 1); x.restore(); }
    P.forme(x, r, [[500, 290], [1930, 290], [1930, 306], [500, 306]], '#e08048', '#a04c34', 5); [620, 860].forEach(q => S.box(x, r, q - 8, 284, q + 8, 312, '#5a4a3e', 2.5));
    P.dallage(x, r, 770, 1080, 440, { c0: '#e8d8a8', c1: '#5a8a78', n: 12, rows: 3 });
    // à droite, les lits superposés, et la guirlande de la fête qu'on n'a pas osé enlever
    P.ombre(x, 1744, 920, 210, 18, 0.45); [1576, 1906].forEach(q => { K.line(x, r, [[q, 400], [q, 916]], 17, C.INK, 0.3); K.line(x, r, [[q, 402], [q, 912]], 9, '#d8483c', 0.3); }); [[560, '#3a78b8', '#28508a'], [800, '#e8b040', '#b87a34']].forEach(q => { P.forme(x, r, [[1580, q[0] - 34], [1902, q[0] - 34], [1902, q[0] + 8], [1580, q[0] + 8]], '#fbf0d8', '#d0bc98', 5); P.forme(x, r, [[1580, q[0] - 46], [1810, q[0] - 48], [1816, q[0] + 26], [1580, q[0] + 24]], q[1], q[2], 6); P.forme(x, r, [[1826, q[0] - 66], [1896, q[0] - 68], [1898, q[0] - 32], [1828, q[0] - 30]], '#fffaf0', '#d8d0c0', 5); P.forme(x, r, [[1570, q[0] + 24], [1912, q[0] + 22], [1912, q[0] + 42], [1570, q[0] + 44]], '#d8483c', '#8a2834', 5); });
    K.line(x, r, [[-10, 60], [300, 130], [640, 60], [980, 130], [1320, 60], [1640, 130], [1930, 60]], 5, C.INK, 0.8); for (let i = 0; i < 24; i++) { const q = 20 + i * 82, k = (q + 10) % 332 / 332, y = 60 + 70 * (1 - Math.abs(k * 2 - 1)); K.shape(x, r, [[q - 18, y], [q + 18, y], [q, y + 40]], ['#e8633f', '#f8d058', '#3a78b8', '#fbf0d8'][i % 4], 4); }
    // l'étagère des conserves
    P.ombre(x, 96, 778, 100, 12, 0.5);
    [[20, 310], [172, 310]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0], 772]], 8, '#3a3e44', 0.3));
    [400, 500, 600, 700].forEach((sy, k) => { P.forme(x, r, [[12, sy], [180, sy], [180, sy + 10], [12, sy + 10]], '#6a6e78', '#3a3e44', 3); for (let i = 0; i < 4; i++) can(x, r, 40 + i * 37, sy, 15, 50 + ((i + k) % 3) * 8, CANS[(i + k * 2) % 5]); });
    // la pancarte
    S.drop(x, 208, 316, 490, 412, 0.4, 8);
    P.forme(x, r, [[208, 318], [488, 314], [490, 408], [210, 412]], '#f2c63a', '#c99a20', 5);
    S.text(x, 'ABRI', 349, 346, 26, C.INK, { spacing: 6 }); S.text(x, 'complet depuis 1999', 349, 384, 17, C.INK, { italic: 1, max: 250 });
    // la table de camp, l'ordinateur beige, son clavier
    P.ombre(x, 500, 912, 340, 20, 0.5);
    [[220, 712, 204, 904], [780, 712, 796, 904]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[2], q[3]]], 10, '#3a3e44', 0.3));
    P.forme(x, r, [[190, 690], [810, 690], [820, 720], [180, 720]], '#7a8a5a', '#3a4a30', 5);
    P.forme(x, r, [[300, 660], [430, 660], [440, 690], [290, 690]], '#cfc4a4', '#8a8068', 4);
    P.forme(x, r, [[236, 452], [494, 452], [494, 662], [236, 662]], '#e0d6b8', '#a89c7c', 6);
    P.forme(x, r, [[260, 474], [470, 474], [470, 624], [260, 624]], '#12301c', '#06140c', 4);
    S.text(x, '31/12/1999', 365, 520, 24, '#7af08a', { spacing: 2, max: 190 }); S.text(x, '23 59', 365, 574, 42, '#7af08a', { spacing: 4 });
    K.blob(x, r, 456, 644, 5, 5, '#7af08a', 2); for (let k = 0; k < 3; k++) K.line(x, r, [[262 + k * 14, 640], [262 + k * 14, 650]], 2, '#8a8068', 0.2);
    P.forme(x, r, [[210, 668], [520, 668], [540, 690], [196, 690]], '#d8ceb0', '#9a9074', 4); for (let k = 0; k < 11; k++) K.line(x, r, [[226 + k * 27, 674], [224 + k * 28, 686]], 1.6, '#6a6250', 0.2);
    // le casque de l'homme en treillis, posé au bout de la table
    P.forme(x, r, [[742, 690], [746, 656], [776, 640], [806, 656], [812, 690]], '#5a6a3a', '#2a3a20', 5); [[760, 664], [788, 672], [772, 652]].forEach(q => K.blob(x, r, q[0], q[1], 8, 5, '#3a4a28', 0));
    // une pyramide de conserves, par terre
    P.ombre(x, 430, 884, 110, 12, 0.5);
    [[380, 880], [430, 880], [480, 880], [405, 822], [455, 822], [430, 764]].forEach((q, i) => can(x, r, q[0], q[1], 23, 56, CANS[i % 5]));
    // le gyrophare, au mur
    S.box(x, r, 818, 330, 862, 350, '#3a3e44', 3); P.forme(x, r, [[824, 330], [826, 296], [854, 296], [856, 330]], '#d8402c', '#7a1c18', 4);
    P.lumiere(x, { ombre: '#1c4840', force: 0.22, flou: 34,
      feux: [{ x: 365, y: 550, r: 380, k: 1, c: '120,240,140', a: 0.16 }, { x: 840, y: 312, r: 300, k: 0.9, c: '255,90,70', a: 0.22 }, { x: 349, y: 364, r: 240, k: 0.8 }, { x: 96, y: 560, r: 300, k: 0.6 },
        { x: 480, y: 860, r: 520, sy: 0.4, k: 0.75 }, { x: 660, y: 600, r: 240, k: 0.7 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.24, 900, 560, 780, 1380, '16,50,40');
  });
  // l'écran : les deux points clignent, à la seconde
  const points = S.piece('points', 352, 552, 26, 46, (x, r) => { K.blob(x, r, 365, 564, 4.5, 4.5, '#7af08a', 0); K.blob(x, r, 365, 586, 4.5, 4.5, '#7af08a', 0); }, { brut: 1 });
  S.calque({ frames: [points, ''], durees: [0.5, 0.5], sons: ['tictac', ''], volume: 0.14 });
  S.halo(365, 550, 190, { c: 'vert', min: 0.55, T: 1 });
  S.halo(840, 312, 150, { c: 'rouge', min: 0.15, T: 1.7 });
  // le réveil à cloches : laisser sonner minuit
  const reveil = S.piece('reveil', 560, 520, 170, 180, (x, r) => {
    K.line(x, r, [[610, 676], [596, 694]], 6, C.INK, 0.2); K.line(x, r, [[680, 676], [694, 694]], 6, C.INK, 0.2);
    [[604, 556], [686, 556]].forEach(q => P.forme(x, r, K.ellipsePts(q[0], q[1], 26, 18, 14), '#d9a531', '#8a6420', 4)); K.line(x, r, [[645, 536], [645, 560]], 4, C.INK, 0.2); K.blob(x, r, 645, 534, 6, 6, C.INK, 0);
    P.forme(x, r, K.ellipsePts(645, 624, 64, 64, 26), '#d8402c', '#8a2420', 6); P.forme(x, r, K.ellipsePts(645, 624, 50, 50, 24), '#fbf6ea', '#d8cfc0', 3);
    for (let k = 0; k < 12; k++) { const a = k * Math.PI / 6; K.line(x, r, [[645 + Math.cos(a) * 40, 624 + Math.sin(a) * 40], [645 + Math.cos(a) * 46, 624 + Math.sin(a) * 46]], 2, C.INK, 0); }
    K.line(x, r, [[645, 624], [645, 586]], 4, C.INK, 0.1); K.line(x, r, [[645, 624], [640, 590]], 2.5, C.RED, 0.1); K.blob(x, r, 645, 624, 4, 4, C.INK, 0);
  });
  S.objet({ option: 0, piece: reveil, tag: [650, 800, 320, 118], bob: 1.5, bobT: 0.5, son: 'sonnette' });
  // la multiprise : débrancher
  const prise = S.piece('multiprise', 50, 790, 300, 110, (x, r) => {
    K.line(x, r, [[330, 850], [370, 880], [420, 870]], 6, C.INK, 0.4);
    P.forme(x, r, [[70, 820], [330, 820], [336, 880], [64, 880]], '#f1ead7', '#b8b09a', 5);
    [110, 180, 250].forEach((px, i) => { if (i === 1) { P.forme(x, r, [[px - 22, 800], [px + 22, 800], [px + 22, 846], [px - 22, 846]], '#2a2a32', '#101014', 4); K.line(x, r, [[px, 800], [px + 6, 792]], 6, C.INK, 0.3); } else { K.blob(x, r, px - 8, 850, 4, 6, C.INK, 0); K.blob(x, r, px + 8, 850, 4, 6, C.INK, 0); } });
    K.blob(x, r, 310, 850, 7, 7, '#ff5a3a', 2.5);
  });
  S.objet({ option: 1, piece: prise, tag: [220, 960, 320, 104], son: 'clic' });
  // l'éphéméride : le bulletin en plus du possédé (avancer l'horloge)
  const ephe = S.piece('ephemeride', 520, 316, 110, 140, (x, r) => {
    K.blob(x, r, 574, 326, 5, 5, C.INK, 0);
    P.forme(x, r, [[530, 334], [620, 332], [622, 448], [532, 450]], '#fbf6ea', '#d8cfc0', 4); P.forme(x, r, [[530, 334], [620, 332], [620, 362], [530, 364]], '#d8402c', '#a32a22', 3);
    S.text(x, 'DÉC.', 575, 349, 14, C.CREAM, { spacing: 2 }); S.text(x, '31', 575, 408, 46, C.INK);
  });
  S.calque({ frames: [ephe], rot: 1.5, rotT: 4, px: 0.5, py: 0.05 });
  S.objet({ option: -9, piece: ephe, tag: [752, 386, 230, 118] });
  S.bruit('bip', 9, 0.1, 3); S.bruit('neon', 19, 0.08, 8);
};
