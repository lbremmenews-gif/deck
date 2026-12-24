// Le Dôme (le firmament des platistes, en contreplaqué peint) : le ciel s'arrête contre une paroi courbe peinte en bleu, avec des nuages
// au pochoir ; un coin s'écaille et laisse voir des dossiers scotchés. Les réponses : le grattoir (gratter la peinture) et le pot de bleu
// avec son pinceau (repeindre). Une goutte de peinture tombe du pinceau.
window.SCENES = window.SCENES || {};
window.SCENES.dome = S => {
  const { C, K, P } = S;
  const BLUE = '#7fb2d8';
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    // la paroi courbe, peinte : de près, on voit les panneaux, les rivets, les coulures ; le soleil est accroché à un rail
    P.ciel(x, 0, 770, [[0, '#4f8fc8'], [0.7, '#9fcbe6'], [1, '#d6ecf0']]);
    for (let i = 0; i < 9; i++) { K.line(x, r, [[i * 240 - 60, -10], [i * 240 - 10, 380], [i * 240 + 40, 770]], 2, '#3f7ab0', 0.4); for (let k = 0; k < 12; k++) K.blob(x, r, i * 240 - 54 + k * 8.5, 20 + k * 64, 2.5, 2.5, '#3a6a9a', 0); }
    [200, 480].forEach(yy => K.line(x, r, [[-10, yy], [1930, yy - 14]], 1.6, '#3f7ab0', 0.5));
    for (let i = 0; i < 12; i++) { const dx = r() * 1900, dy = r() * 400; x.save(); x.globalAlpha = 0.35; K.line(x, r, [[dx, dy], [dx + 2, dy + 40 + r() * 90]], 3, '#3f7ab0', 0.3); x.restore(); }
    // les nuages au pochoir : ils ne bougent pas, et ils n'ont pas d'ombre
    [[200, 360], [560, 320], [700, 520], [1600, 100], [80, 560]].forEach(q => { [[0, 0, 70, 30], [50, -14, 50, 30], [-50, -6, 46, 24]].forEach(b => K.blob(x, r, q[0] + b[0], q[1] + b[1], b[2], b[3], '#f4f8fa', 0)); });
    // le soleil sur son rail, avec sa poulie
    K.line(x, r, [[500, 300], [900, 250]], 4, '#3a6a9a', 0.2); K.line(x, r, [[780, 266], [780, 300]], 2, C.INK, 0.1); P.lueur(x, 780, 340, 240, '255,244,190', 0.6); K.rays(x, r, 780, 340, 46, 58, 76, 14, '#f6c542', '#e8842c', 3); K.blob(x, r, 780, 340, 40, 40, '#fff2b0', 4);
    // l'écaille : le contreplaqué et les dossiers
    x.save(); x.globalAlpha = 0.4; x.filter = 'blur(6px)'; P.poly(x, [[310, 530], [530, 490], [570, 650], [480, 710], [330, 690]], '#12305a'); x.restore();
    P.forme(x, r, [[300, 520], [520, 480], [560, 640], [470, 700], [320, 680]], '#d9b07a', '#8a6236', 5);
    for (let k = 0; k < 4; k++) K.line(x, r, [[310, 540 + k * 36], [540, 510 + k * 40]], 1.4, '#a5865a', 0.5);
    [[296, 600, 20, 30], [540, 660, 26, 20], [420, 476, 30, 14]].forEach(q => K.shape(x, r, [[q[0] - q[2], q[1]], [q[0], q[1] - q[3]], [q[0] + q[2], q[1] + 4], [q[0] + 4, q[1] + q[3]]], '#8fbfe0', 2.5));
    [[360, 560, -0.1], [450, 590, 0.12]].forEach(q => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); S.box(x, r, -40, -30, 40, 30, '#f1e2a8', 3); S.text(x, 'SECRET', 0, 0, 11, C.RED, { spacing: 1 }); x.restore(); });
    S.text(x, 'MERCI DE REPEINDRE DERRIÈRE VOUS', 400, 440, 15, '#1c4a86', { spacing: 2 });
    // le sol : un nuage plat ; et sur la paroi, l'ombre de ce qui est posé devant. Un ciel n'a pas d'ombres dessus.
    x.save(); x.globalAlpha = 0.3; x.filter = 'blur(8px)'; P.poly(x, [[560, 770], [600, 560], [760, 560], [800, 770]], '#12305a'); P.poly(x, [[120, 770], [140, 690], [330, 690], [350, 770]], '#12305a'); x.restore();
    P.forme(x, r, [[-10, 760], [1930, 760], [1930, 1090], [-10, 1090]], '#fbf8f0', '#b4c0d6', 6);
    for (let i = 0; i < 13; i++) K.blob(x, r, i * 160, 764 + (i % 2) * 8, 110, 20, '#fbf8f0', 0);
    [[220, 900, 150], [640, 900, 150]].forEach(q => P.ombre(x, q[0], q[1], q[2], 16, 0.35, '#3a5a8a'));
    // à droite, un escalier peint en ciel et une porte, au bout du monde ; elle est restée entrouverte
    { const n = 7; for (let k = n; k >= 0; k--) { const y = 900 - k * 34, x0 = 1572 + k * 18; P.forme(x, r, [[x0, y], [1932, y], [1932, y + 38], [x0, y + 38]], '#e8f2f8', '#8cb8dc', 5); } }
    P.ombre(x, 1740, 944, 190, 12, 0.3, '#3a5a8a'); P.forme(x, r, [[1716, 662], [1716, 372], [1880, 372], [1880, 662]], '#fbf0d8', '#d8c0a8', 7); P.forme(x, r, [[1734, 660], [1734, 392], [1862, 392], [1862, 660]], '#2c2450', '#4a2c5c', 5); [[1838, 440], [1812, 500], [1846, 560], [1826, 612]].forEach(q => K.blob(x, r, q[0], q[1], 3, 3, '#fbe49a', 0));
    P.forme(x, r, [[1734, 660], [1734, 392], [1804, 410], [1804, 690]], '#8cc4e8', '#5a9ccc', 6); K.blob(x, r, 1790, 552, 7, 7, '#f8d058', 3.5); K.blob(x, r, 1764, 470, 24, 10, '#f4f8fa', 0); K.blob(x, r, 1772, 460, 14, 10, '#f4f8fa', 0);
    P.forme(x, r, [[1748, 312], [1848, 312], [1848, 354], [1748, 354]], '#4fa868', '#2c7054', 5); K.line(x, r, [[1772, 333], [1820, 333]], 6, C.CREAM, 0.2); K.line(x, r, [[1806, 321], [1822, 333], [1806, 345]], 6, C.CREAM, 0.2);
    // les pots de peinture et le rouleau de l'équipe de nuit
    P.ombre(x, 1626, 1004, 110, 10, 0.35, '#3a5a8a'); [[1580, 944, '#6cb4e4'], [1652, 952, '#fbfaf4']].forEach(q => { P.forme(x, r, [[q[0] - 32, q[1]], [q[0] + 32, q[1]], [q[0] + 29, q[1] + 54], [q[0] - 29, q[1] + 54]], '#d4d8e4', '#8c94ac', 5); P.forme(x, r, K.ellipsePts(q[0], q[1], 32, 10, 20), q[2], q[2], 5); P.forme(x, r, [[q[0] - 18, q[1] + 2], [q[0] - 6, q[1] + 4], [q[0] - 7, q[1] + 34], [q[0] - 16, q[1] + 28]], q[2], q[2], 3); });
    // la lumière : un jour de théâtre
    P.lumiere(x, { ombre: '#1c3a6a', force: 0.16, feux: [{ x: 780, y: 340, r: 640, k: 1 }, { x: 430, y: 640, r: 600, k: 0.9 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.42, 760, 560, 700, 1350, '10,30,70');
  });
  S.halo(780, 340, 200, { c: 'or', min: 0.6, T: 4 });
  S.partage('scene_poudre', 100, 300, 700, 600, { bob: 20, bobT: 15, alphaMin: 0.2, alphaT: 6 });
  // le grattoir : gratter la peinture
  const scraper = S.piece('grattoir', 80, 720, 280, 180, (x, r) => { x.save(); x.translate(220, 820); x.rotate(-0.5); S.box(x, r, -80, -10, 30, 10, C.WOOD, 4); S.box(x, r, 30, -24, 70, 24, '#c9ccd0', 4); x.restore(); });
  S.objet({ option: 0, piece: scraper, tag: [230, 950, 330, 110], son: 'feuilles' });
  // le pot de bleu et le pinceau : repeindre
  const pot = S.piece('pot', 500, 640, 280, 260, (x, r) => { S.box(x, r, 560, 760, 700, 880, '#c9ccd0', 5); K.blob(x, r, 630, 760, 70, 14, BLUE, 4); K.line(x, r, [[660, 760], [720, 650]], 7, C.WOOD, 0.2); S.box(x, r, 712, 636, 740, 660, BLUE, 3); S.text(x, 'BLEU CIEL', 630, 820, 15, C.INK, { spacing: 1 }); });
  S.objet({ option: 1, piece: pot, tag: [640, 950, 330, 110], son: 'goutte' });
  // la goutte qui tombe du pinceau
  const drop = k => S.piece('goutte_' + k, 700, 640, 60, 140, (x, r) => K.blob(x, r, 730, 670 + k * 30, 6, 9, BLUE, 2));
  S.calque({ frames: [drop(0), drop(1), drop(2), drop(3), ''], durees: [1.6, 0.12, 0.12, 0.12, 1.2], sons: ['', '', '', 'goutte', ''], volume: 0.2 });
};
