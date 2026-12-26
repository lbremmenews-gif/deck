// L'Enlèvement : la nuit devient verte. Au-dessus du chemin, quelque chose de rond tourne sans bruit et attend, poliment ; sa lumière descend.
window.SCENES = window.SCENES || {};
window.SCENES.enlevement = S => {
  const { C, K, P } = S;
  const GLOW = '150,240,150';
  S.layout('heros'); S.sansFiche();
  const BEAM = [[205, 420], [315, 420], [470, 980], [50, 980]];
  S.decor((x, r) => {
    // la nuit devient verte : un ciel d'encre, la campagne, une ferme au loin, et le rond d'herbe couchée sous la lumière
    P.ciel(x, 0, 700, [[0, '#173a4c'], [0.55, '#2f7468'], [1, '#9cc46a']]);
    P.etoiles(x, r, 220, 0, 0, 1920, 600, '#dff6e0');
    P.lune(x, r, 1740, 170, 46, { fill: '#e6f6dc', nuit: '#0a2226', halo: '170,255,200' });
    P.collines(x, r, 650, 90, [0.4, 0.8, 0.5, 0.9, 0.3, 0.6, 1, 0.5, 0.7], '#4f8a5c', '#336a50', 5, 720);
    P.brume(x, 560, 700, '120,220,170', 0, 0.2);
    // la ferme et son éolienne, toutes petites
    K.shape(x, r, [[1560, 640], [1560, 600], [1600, 574], [1640, 600], [1640, 640]], '#c24a3c', 5); x.fillStyle = '#f4c542'; x.fillRect(1590, 610, 12, 12);
    K.line(x, r, [[1690, 642], [1690, 560]], 3, '#0a1a18', 0.5); [0, 1, 2, 3].forEach(k => K.line(x, r, [[1690, 560], [1690 + Math.cos(k * 1.57 + 0.4) * 22, 560 + Math.sin(k * 1.57 + 0.4) * 22]], 3, '#0a1a18', 0.3));
    for (let i = 0; i < 9; i++) P.arbre(x, r, 560 + i * 120 + r() * 50, 664 + r() * 10, 40 + r() * 24, { fill: '#2f7a54', bois: '#4a3428', lw: 4 });
    P.forme(x, r, [[-10, 672], [500, 640], [1100, 668], [1930, 644], [1930, 1090], [-10, 1090]], '#7ab04c', '#2f6c48', 7);
    P.herbe(x, r, 0, 700, 1920, 1070, 170, '#2a5a34', 16);
    S.bande(x, r, 'herbe', { fill: '#e2ecc2' });
    // le rond d'herbe couchée : trois cercles, comme dans les journaux
    [[176, 40, 4], [128, 28, 2.5], [76, 16, 2]].forEach((q, i) => P.forme(x, r, K.ellipsePts(260, 950, q[0], q[1], 30), i % 2 ? '#2a5a3c' : '#5a8a52', i % 2 ? '#1c4030' : '#3a6a40', q[2]));
    for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2; K.line(x, r, [[260 + Math.cos(a) * 130, 950 + Math.sin(a) * 28], [260 + Math.cos(a + 0.25) * 172, 950 + Math.sin(a + 0.25) * 39]], 2, '#0c2418', 0.5); }
    // la lumière : tout est noir et vert, sauf sous la soucoupe
    P.lumiere(x, { ombre: '#103a40', force: 0.26, flou: 22,
      feux: [{ x: 260, y: 950, r: 420, sy: 0.4, k: 1, c: '150,255,170', a: 0.4 }, { x: 260, y: 400, r: 300, k: 0.8, c: '170,255,190', a: 0.2 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 1740, y: 170, r: 400, k: 0.6 }],
      formes: [c => P.poly(c, BEAM, '#fff')] });
    P.rayon(x, BEAM, '150,255,170', 0.2, 22);
    S.fiche(x);
    S.enseigne(x, r, 'parchemin');
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '10,50,40');
  });
  // la vache qui monte dans le rayon, tranquille, et redescend
  const vache = S.piece('vache', 185, 585, 165, 130, (x, r) => { x.translate(265, 650); x.rotate(-0.25);
    [[-30, 14], [-14, 16], [16, 16], [30, 14]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0] + 2, q[1] + 20]], 6, C.INK, 0.3));
    P.forme(x, r, K.ellipsePts(0, 0, 44, 24, 18), '#f6f0e0', '#cfc6b0', 4); K.blob(x, r, -14, -6, 12, 9, C.INK, 0); K.blob(x, r, 18, 6, 10, 7, C.INK, 0);
    P.forme(x, r, K.ellipsePts(50, -12, 17, 14, 14), '#f6f0e0', '#cfc6b0', 3.5); K.blob(x, r, 60, -8, 8, 6, '#f0b4ae', 2.5); K.blob(x, r, 48, -16, 2.5, 2.5, C.INK, 0);
    K.line(x, r, [[40, -24], [36, -34]], 3, C.INK, 0.2); K.line(x, r, [[56, -25], [62, -34]], 3, C.INK, 0.2); K.line(x, r, [[-44, -4], [-58, 8]], 3, C.INK, 0.5); });
  S.calque({ frames: [vache], bob: 90, bobT: 13, rot: 8, rotT: 4.5 });
  S.halo(260, 950, 260, { c: 'vert', min: 0.45, T: 2.2, sy: 0.35 });
  const beam = S.piece('rayon', 0, 380, 520, 640, (x, r) => { x.save(); x.filter = 'blur(8px)'; const g = x.createLinearGradient(0, 400, 0, 980); g.addColorStop(0, 'rgba(' + GLOW + ',0.5)'); g.addColorStop(1, 'rgba(' + GLOW + ',0.12)'); x.fillStyle = g; x.beginPath(); x.moveTo(210, 420); x.lineTo(310, 420); x.lineTo(440, 960); x.lineTo(80, 960); x.closePath(); x.fill(); x.restore(); }, { brut: 1 });
  S.calque({ frames: [beam], alphaMin: 0.45, alphaT: 2.2 });
  const ufo = k => S.piece('soucoupe_' + k, 60, 290, 400, 160, (x, r) => {
    P.forme(x, r, K.ellipsePts(260, 400, 180, 38, 28), '#c9d6d0', '#5a6a66', 5); P.forme(x, r, K.ellipsePts(260, 384, 80, 42, 24), '#e6fff0', '#8fd0b0', 5); K.blob(x, r, 240, 372, 16, 10, '#ffffff', 0); K.blob(x, r, 260, 412, 120, 14, '#4a5652', 3);
    for (let i = 0; i < 7; i++) { const a = -0.9 + i * 0.3; K.blob(x, r, 260 + Math.sin(a) * 160, 404 + Math.cos(a) * 8, 7, 7, (i + k) % 2 ? C.YELLOW : C.RED, 2); }
  });
  S.calque({ frames: [ufo(0), ufo(1)], durees: [0.35, 0.35], bob: 10, bobT: 3.2, rot: 2, rotT: 4.4, sons: ['', ''], volume: 0.2 });
  const motes = k => S.piece('poussieres_' + k, 80, 420, 360, 540, (x, r) => { const rr = K.rnd(70 + k); for (let i = 0; i < 12; i++) K.blob(x, r, 140 + rr() * 240, 460 + rr() * 480, 2.5, 2.5, '#eaffea', 0); });
  S.calque({ frames: [motes(0), motes(1), motes(2)], durees: [0.4, 0.4, 0.4], bob: -30, bobT: 2.6 });
  S.bruit('ovni', 6.5, 0.14, 0);
};
