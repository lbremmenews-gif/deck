// L'Ascenseur d'Agartha (la Terre creuse, son soleil intérieur et son roi) : une cabine d'ascenseur en laiton plantée dans le nuage, sans
// immeuble autour. Les deux réponses sont les deux gros boutons, « AGARTHA » et « PARKING » (on dit que les étiquettes ont été échangées).
// L'aiguille de l'étage hésite au-dessus des portes, avec un « ding ». Une petite musique d'ascenseur : la sonnette, de temps en temps.
window.SCENES = window.SCENES || {};
window.SCENES.agartha = S => {
  const { C, K } = S;
  const BRASS = '#d9a531', BRASS2 = '#a8792a';
  S.layout('objets');
  S.decor((x, r) => {
    S.sky(x, 0, 760, '#e5dccb', '#f1e9d6');
    for (let i = 0; i < 12; i++) K.blob(x, r, i * 170, 800 + (i % 2) * 14, 140, 50, '#f6f2ea', 4);
    K.shape(x, r, [[-10, 812], [1930, 812], [1930, 1090], [-10, 1090]], '#f6f2ea', 0);
    // la cabine
    S.box(x, r, 100, 330, 800, 870, BRASS2, 7); S.box(x, r, 124, 400, 776, 850, '#3b3026', 5);
    S.box(x, r, 140, 416, 446, 840, '#8a7660', 4); S.box(x, r, 454, 416, 760, 840, '#8a7660', 4);
    K.line(x, r, [[450, 416], [450, 840]], 3, C.INK, 0.3);
    S.box(x, r, 560, 300, 800, 340, BRASS, 5);
    S.text(x, 'LA TERRE EST CREUSE.', 680, 312, 12, C.INK, { spacing: 1, max: 220 }); S.text(x, 'L\'ASCENSEUR AUSSI.', 680, 328, 12, C.INK, { spacing: 1, max: 220 });
    // le cadran de l'étage
    K.blob(x, r, 450, 370, 70, 40, C.CREAM, 5);
    S.text(x, 'RC', 400, 370, 13, C.INK); S.text(x, '−1', 450, 348, 13, C.INK); S.text(x, '−∞', 500, 370, 13, C.RED);
    S.vignette(x, 0.18, 450, 600, 420, 1200);
    S.support(x, r, 'panneau', { wood: BRASS2 });
  });
  // l'aiguille de l'étage : elle hésite
  const needle = S.piece('aiguille', 410, 340, 80, 60, (x, r) => K.line(x, r, [[450, 386], [450, 348]], 4, C.RED, 0.2));
  S.calque({ frames: [needle, needle], durees: [3.4, 0.3], sons: ['', 'sonnette'], volume: 0.18, rot: 50, rotT: 3.7, px: 0.5, py: 0.77 });
  // les deux boutons, sur leur plaque
  const button = (name, cy, label, col) => S.piece(name, 230, cy - 120, 440, 240, (x, r) => {
    S.box(x, r, 250, cy - 100, 650, cy + 100, BRASS, 6);
    K.blob(x, r, 340, cy, 64, 64, col, 6); K.blob(x, r, 340, cy, 44, 44, '#ffffff', 0); K.blob(x, r, 340, cy, 40, 40, col, 3);
    S.text(x, label, 520, cy, 28, C.INK, { spacing: 2, max: 230 });
  });
  const up = button('bouton_agartha', 530, 'AGARTHA', '#e8842c'), down = button('bouton_parking', 740, 'PARKING', '#6f6559');
  S.objet({ option: 0, piece: up, tag: [220, 950, 340, 112], son: 'clic' });
  S.objet({ option: 1, piece: down, tag: [640, 950, 340, 112], son: 'clic' });
  // une lueur orange monte d'en dessous : le soleil intérieur, peut-être
  const sun = S.piece('soleil', 120, 760, 660, 120, (x, r) => S.glow(x, 450, 860, 300, 0.55, '255,170,60'));
  S.calque({ frames: [sun], alphaMin: 0.2, alphaT: 4.2, devant: true });
};
