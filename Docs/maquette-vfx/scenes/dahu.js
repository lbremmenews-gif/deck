// La Chasse au Dahu : une montagne la nuit, un sentier qui tourne autour. Le dahu passe sur la pente, de temps en temps (pattes courtes d'un côté).
// Les réponses : les deux flèches du poteau. Au pied : le sac ouvert et la lampe.
window.SCENES = window.SCENES || {};
window.SCENES.dahu = S => {
  const { C, K, P } = S;
  S.layout('objets'); S.sansFiche();
  const MONT = [[90, 812], [300, 560], [420, 470], [560, 318], [690, 480], [800, 590], [960, 812]];
  S.decor((x, r) => {
    P.ciel(x, 0, 820, [[0, '#141a44'], [0.6, '#2c3a78'], [1, '#56609a']]);
    P.etoiles(x, r, 150, 500, 0, 1920, 600); P.etoiles(x, r, 30, 0, 300, 500, 560);
    P.lune(x, r, 800, 250, 50, { nuit: '#1c2458' });
    P.collines(x, r, 700, 130, [0.4, 0.8, 0.3, 0.9, 0.5, 0.7, 0.2, 0.6], '#2a3466', '#1e2650', 0, 820);
    // la montagne : un cône raide, la neige au sommet, le sentier qui s'enroule
    P.forme(x, r, MONT, '#6a70a0', '#262a52', 6, [300, 0, 900, 0]);
    P.forme(x, r, [[480, 404], [560, 318], [636, 414], [600, 400], [566, 426], [530, 398], [504, 420]], '#f1f0f6', '#b8bcd8', 4);
    [[[236, 640], [420, 690], [640, 680], [846, 640]], [[340, 530], [480, 566], [620, 560], [748, 534]], [[150, 760], [400, 800], [700, 800], [912, 760]]].forEach(q => { x.save(); x.globalAlpha = 0.75; K.line(x, r, q, 5, '#c9b88a', 1.2); x.restore(); });
    for (let i = 0; i < 9; i++) { const t = r(), bx = 200 + r() * 660, by = 600 + r() * 190; if (Math.abs(bx - 560) < (by - 318) * 0.7) P.arbre(x, r, bx, by, 40 + t * 26, { sapin: 1, fill: '#1e3a3a', fill2: '#16302e', lw: 2.5, bois: '#2a1c14' }); }
    // le pré
    P.forme(x, r, [[-10, 806], [500, 790], [1100, 808], [1930, 796], [1930, 1090], [-10, 1090]], '#3a5a52', '#12241e', 5);
    P.herbe(x, r, 0, 820, 900, 1070, 120, '#0c1a16', 16);
    // le poteau
    P.ombre(x, 430, 912, 60, 10, 0.5);
    P.forme(x, r, [[418, 620], [442, 620], [446, 908], [414, 908]], '#7a5a3a', '#3a2618', 5);
    // le sac ouvert, la lampe
    P.ombre(x, 760, 906, 120, 14, 0.5);
    P.forme(x, r, [[690, 900], [676, 800], [720, 770], [800, 776], [834, 812], [826, 900]], '#b89a62', '#5e4a2a', 6);
    P.forme(x, r, K.ellipsePts(758, 782, 52, 17, 18), '#2a1c14', '#120a08', 4);
    S.text(x, 'DAHU', 756, 850, 22, '#3a2618', { spacing: 3, rot: -0.04 });
    K.line(x, r, [[610, 812], [610, 792], [636, 792], [636, 812]], 3, C.INK, 0.3);
    P.forme(x, r, [[598, 812], [648, 812], [644, 892], [602, 892]], '#fbe6a0', '#e8a83a', 4); P.forme(x, r, [[592, 890], [654, 890], [654, 904], [592, 904]], '#4a4652', '#17141f', 3); P.forme(x, r, [[596, 806], [650, 806], [646, 818], [600, 818]], '#4a4652', '#17141f', 3);
    P.lumiere(x, { ombre: '#060a24', force: 0.5, flou: 34,
      feux: [{ x: 623, y: 850, r: 400, k: 1, c: '255,200,110', a: 0.3 }, { x: 800, y: 250, r: 360, k: 0.9 }, { x: 540, y: 520, r: 460, k: 0.6 }, { x: 430, y: 700, r: 360, k: 0.6 }, { x: 430, y: 950, r: 480, sy: 0.4, k: 0.55 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'parchemin');
    P.vignette(x, 0.5, 620, 600, 680, 1350, '4,6,24');
  });
  // la lampe
  S.halo(623, 850, 170, { min: 0.55, T: 1.1 }); S.flamme(623, 880, 46, {});
  // le dahu : sur la pente, le corps bien à plat grâce à ses pattes (courtes côté montagne). face = 1 : il regarde à gauche
  const dahu = (n, cx, cy, s, pente, eyes) => S.piece(n, cx - 70 * s, cy - 80 * s, 140 * s, 130 * s, (x, r) => {
    x.save(); x.translate(cx, cy); x.scale(s, s);
    const col = '#14182e';
    [[-26, 1], [-14, 1], [16, 0], [28, 0]].forEach(q => { const len = 14 + (pente > 0 ? (q[0] < 0 ? 22 : 0) : (q[0] > 0 ? 22 : 0)); K.line(x, r, [[q[0], 0], [q[0], len]], 5, col, 0.2); });
    K.blob(x, r, 0, -12, 36, 18, col, 0);
    K.blob(x, r, -42 * pente, -30, 15, 12, col, 0); K.line(x, r, [[-30 * pente, -18], [-40 * pente, -28]], 12, col, 0);
    K.line(x, r, [[-44 * pente, -40], [-36 * pente, -62], [-24 * pente, -68]], 4, col, 0.2); K.line(x, r, [[-50 * pente, -40], [-46 * pente, -60], [-36 * pente, -70]], 3, col, 0.2);
    K.line(x, r, [[34 * pente, -18], [46 * pente, -28]], 4, col, 0.2); K.line(x, r, [[-52 * pente, -22], [-54 * pente, -12]], 3, col, 0.2);
    if (eyes) K.blob(x, r, -46 * pente, -32, 3, 3, '#f6d06a', 0);
    x.restore();
  });
  const d1 = dahu('dahu_a', 372, 474, 0.8, 1, 1), d1b = dahu('dahu_a2', 372, 474, 0.8, 1, 0), d2 = dahu('dahu_b', 722, 478, 0.8, -1, 1);
  S.calque({ frames: ['', d1, d1b, d1, '', d2, ''], durees: [3, 1.6, 0.15, 1.2, 4, 2.2, 2], sons: ['', 'chemin', '', '', '', 'chemin', ''], volume: 0.18, phase: 4 });
  // les deux flèches du poteau
  const fleche = (n, dir, y, label) => S.piece(n, dir < 0 ? 150 : 400, y - 46, 310, 92, (x, r) => {
    const x0 = dir < 0 ? 196 : 410, x1 = dir < 0 ? 450 : 664, tip = dir < 0 ? 158 : 702;
    const pts = dir < 0 ? [[tip, y], [x0, y - 38], [x1, y - 34], [x1, y + 34], [x0, y + 38]] : [[x0, y - 34], [x1, y - 38], [tip, y], [x1, y + 38], [x0, y + 34]];
    P.forme(x, r, pts, '#e8d2a0', '#b08a52', 5); S.text(x, label, (x0 + x1) / 2, y + 1, 21, C.INK, { spacing: 1, max: 226 }); K.blob(x, r, 430, y, 5, 5, C.INK, 0);
  });
  S.objet({ option: 0, piece: fleche('gauche', -1, 668, 'PAR LA GAUCHE'), tag: [240, 980, 330, 118], son: 'feuilles' });
  S.objet({ option: 1, piece: fleche('droite', 1, 752, 'PAR LA DROITE'), tag: [640, 980, 330, 118], son: 'feuilles' });
  S.bruit('grillons', 8, 0.12, 1); S.bruit('vent', 15, 0.1, 6);
};
