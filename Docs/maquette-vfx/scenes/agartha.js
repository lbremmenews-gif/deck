// L'Ascenseur d'Agartha (la Terre creuse, son soleil intérieur et son roi) : une cabine d'ascenseur en laiton plantée dans le nuage, sans
// immeuble autour. Les deux réponses sont les deux gros boutons, « AGARTHA » et « PARKING » (on dit que les étiquettes ont été échangées).
// L'aiguille de l'étage hésite au-dessus des portes, avec un « ding ». Une petite musique d'ascenseur : la sonnette, de temps en temps.
window.SCENES = window.SCENES || {};
window.SCENES.agartha = S => {
  const { C, K, P } = S;
  const BRASS = '#d9a531', BRASS2 = '#a8792a';
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    const G = window.CARTE;
    // le soleil intérieur se lève entre la feuille des PV et le panneau du texte (à x 450, la feuille le cachait aux trois quarts)
    G.ciel(S, x, { ground: 800, seed: 23, heure: 'soir', sx: 668, sy: 206, loinX: 1820 });
    // la cabine : du laiton, deux portes, et la lumière d'en bas qui passe par la fente
    P.ombre(x, 450, 874, 420, 30, 0.5, '#34204e');
    P.forme(x, r, [[100, 330], [800, 330], [800, 870], [100, 870]], '#c99a36', '#7a5218', 7, [100, 0, 800, 0]);
    [[112, 342], [788, 342], [112, 858], [788, 858]].forEach(q => K.blob(x, r, q[0], q[1], 5, 5, BRASS, 2));
    P.forme(x, r, [[124, 400], [776, 400], [776, 850], [124, 850]], '#3b3026', '#17120e', 5);
    [[140, 446], [454, 760]].forEach(q => { P.forme(x, r, [[q[0], 416], [q[1], 416], [q[1], 840], [q[0], 840]], '#a8947a', '#5a4a3a', 4, [q[0], 0, q[1], 0]); for (let k = 0; k < 5; k++) { x.save(); x.globalAlpha = 0.25; K.line(x, r, [[q[0] + 30 + k * 58, 430], [q[0] + 30 + k * 58, 826]], 2, '#f6e7c0', 0.4); x.restore(); } });
    P.lueur(x, 450, 640, 150, '255,190,90', 0.9, 2.6); x.fillStyle = '#fff2c0'; x.fillRect(447, 418, 6, 420);
    P.forme(x, r, [[560, 300], [800, 300], [800, 340], [560, 340]], '#f0c552', '#b8862a', 5);
    S.text(x, 'LA TERRE EST CREUSE.', 680, 312, 12, C.INK, { spacing: 1, max: 220 }); S.text(x, 'L\'ASCENSEUR AUSSI.', 680, 328, 12, C.INK, { spacing: 1, max: 220 });
    // le cadran de l'étage
    P.lueur(x, 450, 370, 120, '255,226,150', 0.5);
    K.blob(x, r, 450, 370, 70, 40, '#fbf2d8', 5);
    S.text(x, 'RC', 400, 370, 13, C.INK); S.text(x, '−1', 450, 348, 13, C.INK); S.text(x, '−∞', 500, 370, 13, C.RED);
    // le paillasson de lumière devant les portes
    P.rayon(x, [[420, 870], [480, 870], [640, 1090], [260, 1090]], '255,200,110', 0.35, 16);
    G.lumiere(S, x, { cx: 450, cy: 600, feux: [{ x: 450, y: 900, r: 460, sy: 0.45, k: 1, c: '255,200,110', a: 0.3 }] });
    S.fiche(x);
    S.support(x, r, 'panneau', { wood: BRASS2 });
  });
  S.halo(450, 640, 130, { min: 0.5, T: 2.6, sy: 2.4 });
  window.CARTE.vie(S, { sansRais: 1, sansNuage: 1 });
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
  const sun = S.piece('soleil', 120, 660, 660, 300, (x, r) => S.glow(x, 450, 860, 300, 0.55, '255,170,60'), { doux: [130, 0, 60, 0] });
  S.calque({ frames: [sun], alphaMin: 0.2, alphaT: 4.2, devant: true });
};
