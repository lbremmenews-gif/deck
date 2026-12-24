// Le Reliquaire : grand comme une armoire, fermé par un loquet d'enfant. De la lumière filtre entre les portes ; le loquet tremble, comme si on poussait.
window.SCENES = window.SCENES || {};
window.SCENES.reliquaire = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  const FAN = [[254, 960], [266, 960], [560, 1090], [-60, 1090]];
  S.decor((x, r) => {
    // la crypte du trésor : un mur violet, une tenture de velours en haut, deux torchères, le tapis
    P.mur(x, r, 0, 0, 1920, 700, { c0: '#9a70b8', c1: '#64468c', clair: '#bc94d4', sombre: '#4a2f6c', bh: 86, bw: 176 });
    for (let i = 0; i < 9; i++) { const cx = 120 + i * 240; P.forme(x, r, [[cx - 130, -10], [cx + 130, -10], [cx + 120, 50], [cx, 96], [cx - 120, 50]], '#d8483c', '#8a2434', 6); K.blob(x, r, cx, 104, 9, 14, '#f0c552', 3); K.line(x, r, [[cx - 118, 52], [cx, 90], [cx + 118, 52]], 3, '#f0c552', 1); }
    [1700].forEach(cx => P.colonne(x, r, cx, 110, 690, 70, { c0: '#f0e0d0', c1: '#8a70a4', cap: '#c9a24a', cap2: '#8a6a26' }));
    P.dallage(x, r, 700, 1080, 960, { c0: '#e8d8c8', c1: '#7a5298', n: 16, rows: 5, vy: 460, large: 3800, air: '60,30,90', airA: 0.2 });
    S.bande(x, r, 'tapis');
    // l'armoire-reliquaire, dorée, ses deux portes rouges cloutées d'yeux
    P.ombre(x, 260, 986, 260, 24, 0.6);
    P.forme(x, r, [[70, 980], [70, 360], [260, 290], [450, 360], [450, 980]], '#f0c552', '#8a6a26', 7);
    P.forme(x, r, [[100, 960], [100, 380], [258, 324], [258, 960]], '#d8483c', '#9a2834', 5); P.forme(x, r, [[262, 960], [262, 324], [420, 380], [420, 960]], '#d8483c', '#9a2834', 5);
    [[180, 520], [340, 520], [180, 760], [340, 760]].forEach(q => { K.rays(x, r, q[0], q[1], 46, 54, 62, 12, '#f0c552', '#f0c552', 2); K.ring(x, r, q[0], q[1], 46, 46, 30, 30, '#f0c552', 3); P.oeil(x, r, q[0], q[1], 24, '#3566b8', 1, { lw: 2.5 }); });
    [[110, 400], [248, 350], [272, 350], [410, 400], [110, 940], [248, 940], [272, 940], [410, 940]].forEach(q => K.blob(x, r, q[0], q[1], 6, 6, '#f0c552', 2.5));
    K.shape(x, r, [[240, 300], [280, 300], [276, 250], [244, 250]], '#f0c552', 3); K.rays(x, r, 260, 232, 16, 22, 30, 10, '#f0c552', C.RED, 2); K.blob(x, r, 260, 232, 15, 15, '#f0c552', 3);
    // deux torchères de fer
    [[36, 0], [486, 1]].forEach(q => { K.line(x, r, [[q[0], 600], [q[0], 990]], 8, C.INK, 0.5); K.line(x, r, [[q[0] - 22, 992], [q[0] + 22, 992]], 9, C.INK, 0.5); P.forme(x, r, [[q[0] - 20, 582], [q[0] + 20, 582], [q[0] + 12, 604], [q[0] - 12, 604]], '#f0c552', '#8a6a26', 3.5); });
    // la lumière : la crypte dans le noir, l'or qui filtre entre les portes et s'étale sur les dalles, les deux torchères
    P.lumiere(x, { ombre: '#30165c', force: 0.24, flou: 16,
      feux: [{ x: 260, y: 640, r: 420, k: 0.9, c: '255,214,120', a: 0.26 }, { x: 36, y: 540, r: 240, k: 0.9, c: '255,170,80', a: 0.3 }, { x: 486, y: 540, r: 240, k: 0.9, c: '255,170,80', a: 0.3 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 960, y: 200, r: 700, k: 0.35 }],
      formes: [c => P.poly(c, FAN, '#fff')] });
    P.rayon(x, FAN, '255,226,140', 0.3, 14);
    S.fiche(x);
    S.enseigne(x, r, 'bois', { wood: '#4a3020' });
    S.cartel(x, r);
    P.vignette(x, 0.26, 960, 560, 780, 1380, '40,14,70');
  });
  S.halo(36, 548, 130, { min: 0.5, T: 0.9 }); S.halo(486, 548, 130, { min: 0.5, T: 1.1, phase: 0.4 }); S.flamme(36, 584, 56, { k: 0 }); S.flamme(486, 584, 56, { k: 2, phase: 0.3 });
  const fan = S.piece('eventail', -80, 940, 660, 140, (x, r) => { x.filter = 'blur(14px)'; P.poly(x, FAN, 'rgba(255,226,140,0.3)'); x.filter = 'none'; }, { brut: 1 });
  S.calque({ frames: [fan], alphaMin: 0.2, alphaT: 2.2 });
  const crack = S.piece('lumiere', 200, 320, 120, 660, (x, r) => { x.fillStyle = 'rgba(255,240,180,0.95)'; x.fillRect(256, 330, 8, 630); P.halo(x, 260, 640, 60, '255,236,170', 0.6, 5); });
  S.calque({ frames: [crack], alphaMin: 0.2, alphaT: 2.2 });
  // le loquet d'enfant : en plastique, jaune et bleu
  const latch = k => S.piece('loquet_' + k, 220, 600, 80, 80, (x, r) => { S.box(x, r, 236, 620 + k * 3, 284, 656 + k * 3, C.YELLOW, 3); K.blob(x, r, 260, 638 + k * 3, 9, 9, C.BLUE, 2.5); });
  S.calque({ frames: [latch(0), latch(1), latch(0), latch(1), latch(0)], durees: [6.6, 0.08, 0.08, 0.08, 0.6], sons: ['', 'cadre', '', '', ''], volume: 0.25 });
};
