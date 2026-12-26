// La Fouille : un portique au milieu du chemin, sans mur autour. Sa lampe passe du vert au rouge et il sonne ; devant, ce qu'on a vidé de ses poches.
window.SCENES = window.SCENES || {};
window.SCENES.fouille = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  const CONE = [[250, 240], [270, 240], [560, 1100], [-40, 1100]];
  S.decor((x, r) => {
    // la Douane du Paradis, la nuit : des nuages sous la lune, des projecteurs qui fouillent le ciel au loin, une barrière, et le portique tout seul
    P.ciel(x, 0, 700, [[0, '#24347c'], [0.6, '#4f78bc'], [1, '#c0a8cc']]);
    P.etoiles(x, r, 160, 0, 0, 1920, 560);
    P.lune(x, r, 1500, 400, 40, { croissant: 0, fill: '#eef0e0' });
    [[300, 600, 520, 110], [900, 650, 600, 90], [1600, 620, 560, 120]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3] * 1.3, '#7a8cc8', 4.5, { ventre: '60,60,130' }));
    [[1250, 700, 380, 80], [600, 700, 420, 70], [1800, 700, 300, 90], [100, 700, 300, 80]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3] * 1.3, '#c4cce8', 5, { ventre: '90,90,160' }));
    // le sol : des dalles de pierre claire posées sur les nuages
    P.dallage(x, r, 700, 1080, 960, { c0: '#f0ead8', c1: '#a8b4d0', n: 14, rows: 5, vy: 480, large: 3600, air: '60,70,140', airA: 0.2 });
    // la guérite et la barrière rayée, à droite
    P.forme(x, r, [[1640, 520], [1790, 520], [1790, 706], [1640, 706]], '#e8b040', '#b87a34', 6); P.forme(x, r, [[1626, 500], [1804, 500], [1790, 524], [1640, 524]], '#c2412b', '#7c2420', 4); P.forme(x, r, [[1664, 550], [1766, 550], [1766, 620], [1664, 620]], '#f6e7a0', '#e0ac35', 3);
    K.line(x, r, [[1600, 706], [1600, 640]], 9, C.INK, 0.3); P.dans(x, r, [[1340, 640], [1606, 632], [1606, 652], [1340, 660]], 3.5, () => { for (let i = 0; i < 9; i++) { x.fillStyle = i % 2 ? '#f3ecd8' : '#c2412b'; x.fillRect(1330 + i * 32, 620, 32, 50); } });
    S.bande(x, r, 'dalle', { fill: '#e6e2d0' });
    // le portique : deux montants de tôle, un linteau, « DOUANE »
    P.ombre(x, 260, 994, 230, 20, 0.55);
    [[90, 140], [380, 430]].forEach(q => { P.forme(x, r, [[q[0], 330], [q[1], 330], [q[1], 990], [q[0], 990]], '#c0cad0', '#56626c', 6, [q[0], 0, q[1], 0]); for (let i = 0; i < 9; i++) K.line(x, r, [[q[0] + 10, 380 + i * 66], [q[1] - 10, 380 + i * 66]], 2, C.INK, 0.2); P.forme(x, r, [[q[0] - 10, 972], [q[1] + 10, 972], [q[1] + 10, 994], [q[0] - 10, 994]], '#6a7680', '#3a444c', 4); });
    P.forme(x, r, [[80, 300], [440, 300], [440, 350], [80, 350]], '#a8b2ba', '#56626c', 6); S.text(x, 'DOUANE', 260, 326, 22, C.INK, { spacing: 10 });
    P.forme(x, r, [[366, 270], [406, 270], [406, 300], [366, 300]], '#5a5560', '#2a2630', 3);   // le pied du voyant, sur le montant de droite : au milieu, la vie du troisième joueur le cachait à moitié
    // ce qui est étalé par terre : des clés, des pièces, une carte, un bonbon
    K.ring(x, r, 210, 960, 12, 12, 6, 6, C.BRASS, 2.5); K.line(x, r, [[220, 966], [248, 980]], 4, C.BRASS, 0.2);
    [[300, 970], [320, 960], [330, 980]].forEach(q => K.blob(x, r, q[0], q[1], 9, 6, C.YELLOW, 2.5));
    x.save(); x.translate(400, 950); x.rotate(0.3); S.box(x, r, -22, -32, 22, 32, C.CREAM, 3); K.blob(x, r, 0, 0, 8, 8, C.RED, 2); x.restore();
    K.blob(x, r, 160, 990, 12, 8, C.RED, 2.5);
    // la lumière : la nuit bleue, le voyant du portique qui éclaire dessous, la guérite allumée
    P.lumiere(x, { ombre: '#1c2868', force: 0.22, flou: 30,
      feux: [{ x: 260, y: 700, r: 460, k: 0.85, c: '150,255,170', a: 0.14 }, { x: 1715, y: 590, r: 260, k: 0.9, c: '255,220,130', a: 0.3 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 1500, y: 400, r: 460, k: 0.7 }],
      formes: [c => P.poly(c, CONE, 'rgba(255,255,255,0.7)')] });
    S.fiche(x);
    S.enseigne(x, r, 'pierre');
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '24,30,90');
  });
  // deux projecteurs fouillent le ciel, au loin
  const proj = k => S.piece('projecteur_' + k, 560 + k * 480, 330, 240, 380, (x, r) => { const bx = 680 + k * 480; const g = x.createLinearGradient(0, 700, 0, 330); g.addColorStop(0, 'rgba(220,230,255,0.42)'); g.addColorStop(1, 'rgba(220,230,255,0)'); x.fillStyle = g; x.filter = 'blur(4px)'; x.beginPath(); x.moveTo(bx - 6, 700); x.lineTo(bx + 6, 700); x.lineTo(bx + 60, 340); x.lineTo(bx - 60, 340); x.closePath(); x.fill(); }, { brut: 1 });
  S.calque({ frames: [proj(0)], rot: 24, rotT: 11, px: 0.5, py: 0.97 }); S.calque({ frames: [proj(1)], rot: -20, rotT: 14, px: 0.5, py: 0.97, phase: 4 });
  const lamp = col => S.piece('lampe_' + (col === C.RED ? 'rouge' : 'verte'), 340, 216, 92, 92, (x, r) => { K.blob(x, r, 386, 262, 20, 14, col, 3); P.halo(x, 386, 262, 40, col === C.RED ? '255,90,70' : '130,255,150', 0.8); });
  S.calque({ frames: [lamp(C.GREEN), lamp(C.RED), lamp(C.GREEN), lamp(C.RED), lamp(C.GREEN)], durees: [5.2, 0.25, 0.15, 0.25, 0.8], sons: ['', 'bip', '', 'bip', ''], volume: 0.25 });
  const scan = S.piece('balayage', 140, 340, 240, 640, (x, r) => { x.fillStyle = 'rgba(160,230,160,0.35)'; x.fillRect(142, 340, 236, 10); });
  S.calque({ frames: [scan], bob: 300, bobT: 3, alphaMin: 0.2, alphaT: 1.5 });
};
