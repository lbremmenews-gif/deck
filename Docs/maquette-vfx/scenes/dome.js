// Le Dôme (le firmament des platistes, en contreplaqué peint) : le ciel s'arrête contre une paroi courbe peinte en bleu, avec des nuages
// au pochoir ; un coin s'écaille et laisse voir des dossiers scotchés. Les réponses : le grattoir (gratter la peinture) et le pot de bleu
// avec son pinceau (repeindre). Une goutte de peinture tombe du pinceau.
window.SCENES = window.SCENES || {};
window.SCENES.dome = S => {
  const { C, K } = S;
  const BLUE = '#7fb2d8';
  S.layout('objets');
  S.decor((x, r) => {
    // la paroi courbe, peinte
    x.fillStyle = BLUE; x.fillRect(0, 0, 1920, 1080);
    for (let i = 0; i < 9; i++) K.line(x, r, [[i * 240 - 60, -10], [i * 240 + 40, 760]], 2, '#6a9cc2', 0.4);
    [[200, 360], [560, 320], [700, 520], [1600, 100]].forEach(q => { [[0, 0, 70, 30], [50, -14, 50, 30], [-50, -6, 46, 24]].forEach(b => K.blob(x, r, q[0] + b[0], q[1] + b[1], b[2], b[3], '#eef4f8', 0)); });
    // l'écaille : le contreplaqué et les dossiers
    K.shape(x, r, [[300, 520], [520, 480], [560, 640], [470, 700], [320, 680]], '#c9a06a', 5);
    for (let k = 0; k < 4; k++) K.line(x, r, [[310, 540 + k * 36], [540, 510 + k * 40]], 1.4, '#a5865a', 0.5);
    [[360, 560, -0.1], [450, 590, 0.12]].forEach(q => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); S.box(x, r, -40, -30, 40, 30, '#f1e2a8', 3); S.text(x, 'SECRET', 0, 0, 11, C.RED, { spacing: 1 }); x.restore(); });
    // le sol : un nuage plat
    K.shape(x, r, [[-10, 760], [1930, 760], [1930, 1090], [-10, 1090]], '#f2f0ea', 6);
    S.text(x, 'MERCI DE REPEINDRE DERRIÈRE VOUS', 400, 440, 15, '#3b6fa8', { spacing: 2 });
    S.support(x, r, 'feuille');
  });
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
