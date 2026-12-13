// L'Enlèvement : la nuit devient verte. Au-dessus du chemin, quelque chose de rond tourne sans bruit et attend, poliment ; sa lumière descend.
window.SCENES = window.SCENES || {};
window.SCENES.enlevement = S => {
  const { C, K } = S;
  const GLOW = '150,240,150';
  S.layout('heros');
  S.decor((x, r) => {
    S.sky(x, 0, 700, '#13281c', '#2f5a3a');
    for (let i = 0; i < 70; i++) K.blob(x, r, r() * 1920, r() * 600, 1.5, 1.5, '#cfe8c8', 0);
    K.shape(x, r, [[-10, 660], [500, 620], [1100, 660], [1930, 630], [1930, 1090], [-10, 1090]], '#1e3324', 6);
    S.bande(x, r, 'herbe', { fill: '#cfd8b8' });
    // le chemin, et le cercle d'herbe couchée sous la lumière
    K.blob(x, r, 260, 950, 170, 36, '#2c4a32', 4); K.blob(x, r, 260, 950, 120, 24, null, 2);
    S.enseigne(x, r, 'parchemin');
  });
  const beam = S.piece('rayon', 40, 400, 440, 600, (x, r) => { x.save(); const g = x.createLinearGradient(0, 400, 0, 980); g.addColorStop(0, 'rgba(' + GLOW + ',0.75)'); g.addColorStop(1, 'rgba(' + GLOW + ',0.25)'); x.fillStyle = g; x.beginPath(); x.moveTo(210, 420); x.lineTo(310, 420); x.lineTo(440, 960); x.lineTo(80, 960); x.closePath(); x.fill(); x.restore(); });
  S.calque({ frames: [beam], alphaMin: 0.45, alphaT: 2.2 });
  const ufo = k => S.piece('soucoupe_' + k, 60, 290, 400, 160, (x, r) => {
    K.blob(x, r, 260, 400, 180, 38, '#9aa6a0', 5); K.blob(x, r, 260, 384, 80, 42, '#c8e8d0', 5); K.blob(x, r, 260, 412, 120, 14, '#6f7a74', 3);
    for (let i = 0; i < 7; i++) { const a = -0.9 + i * 0.3; K.blob(x, r, 260 + Math.sin(a) * 160, 404 + Math.cos(a) * 8, 7, 7, (i + k) % 2 ? C.YELLOW : C.RED, 2); }
  });
  S.calque({ frames: [ufo(0), ufo(1)], durees: [0.35, 0.35], bob: 10, bobT: 3.2, rot: 2, rotT: 4.4, sons: ['', ''], volume: 0.2 });
  const motes = k => S.piece('poussieres_' + k, 80, 420, 360, 540, (x, r) => { const rr = K.rnd(70 + k); for (let i = 0; i < 12; i++) K.blob(x, r, 140 + rr() * 240, 460 + rr() * 480, 2.5, 2.5, '#eaffea', 0); });
  S.calque({ frames: [motes(0), motes(1), motes(2)], durees: [0.4, 0.4, 0.4], bob: -30, bobT: 2.6 });
  S.bruit('ovni', 6.5, 0.14, 0);
};
