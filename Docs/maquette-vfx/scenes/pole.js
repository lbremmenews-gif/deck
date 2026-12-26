// Le Trou du Pôle (l'entrée nord de la Terre creuse) : un trou parfaitement rond dans la banquise, une rambarde, un panneau de l'office du
// tourisme, et une corde sur un seul piquet. Mise en page « heros » : on désigne qui tient la corde. La corde se balance au-dessus du vide,
// le vent souffle, quelque chose ronfle tout au fond.
window.SCENES = window.SCENES || {};
window.SCENES.pole = S => {
  const { C, K, P } = S;
  S.layout('heros');
  S.sansFiche();
  const PUITS = [[110, 912], [390, 912], [520, 250], [-20, 250]];
  S.decor((x, r) => {
    // la nuit polaire : une aurore au-dessus de la banquise, et le trou qui éclaire le ciel par en dessous
    P.ciel(x, 0, 680, [[0, '#050c26'], [0.6, '#10305a'], [1, '#2f6a86']]);
    P.etoiles(x, r, 200, 0, 0, 1920, 600);
    x.save(); x.globalCompositeOperation = 'screen'; x.filter = 'blur(7px)';
    [[150, 0.9, '90,255,170'], [300, 0.6, '120,230,255'], [230, 0.5, '230,120,220']].forEach((b, k) => { for (let i = 0; i < 130; i++) { const px = i * 15, top = b[0] + Math.sin(i * 0.11 + k * 2) * 70 + Math.sin(i * 0.29 + k) * 26, hh = 170 + Math.sin(i * 0.37 + k) * 70; const g = x.createLinearGradient(0, top, 0, top + hh); g.addColorStop(0, 'rgba(' + b[2] + ',0)'); g.addColorStop(0.75, 'rgba(' + b[2] + ',' + (0.5 * b[1] * (0.6 + 0.4 * Math.sin(i * 0.9))) + ')'); g.addColorStop(1, 'rgba(' + b[2] + ',0)'); x.fillStyle = g; x.fillRect(px, top, 16, hh); } });
    x.restore();
    // des icebergs au loin, la banquise
    [[1500, 640, 300, 150], [1100, 650, 180, 80], [640, 646, 240, 110], [1800, 650, 200, 90]].forEach(q => P.forme(x, r, [[q[0] - q[2] / 2, q[1]], [q[0] - q[2] * 0.2, q[1] - q[3]], [q[0] + q[2] * 0.1, q[1] - q[3] * 0.7], [q[0] + q[2] * 0.3, q[1] - q[3] * 0.9], [q[0] + q[2] / 2, q[1]]], '#cfe6ef', '#4a7aa0', 3.5));
    P.brume(x, 560, 680, '120,200,220', 0, 0.3);
    P.forme(x, r, [[-10, 640], [500, 610], [1200, 640], [1930, 620], [1930, 1090], [-10, 1090]], '#eaf4f6', '#5f86b0', 6);
    for (let i = 0; i < 14; i++) { const sx = r() * 1900, sy = 720 + r() * 340; x.save(); x.globalAlpha = 0.5; K.line(x, r, [[sx, sy], [sx + 50 + r() * 90, sy - 4 + r() * 8]], 2, '#7fa6c8', 1); x.restore(); }
    S.bande(x, r, 'herbe', { fill: '#e6eef0' });
    // le trou, parfaitement rond, et sa rambarde
    P.forme(x, r, K.ellipsePts(250, 900, 190, 64, 34), '#cfe6ef', '#6fa0c0', 6); K.blob(x, r, 250, 912, 160, 50, '#1d1a23', 0);
    P.lueur(x, 250, 925, 150, '255,170,60', 0.9, 0.36);
    [80, 160, 340, 420].forEach(px => K.line(x, r, [[px, 900 - Math.abs(250 - px) * 0.1], [px, 820 - Math.abs(250 - px) * 0.1]], 5, C.INK, 0.2));
    K.line(x, r, [[70, 830], [430, 826]], 5, C.RED, 0.2);
    // le panneau de l'office du tourisme
    K.line(x, r, [[120, 560], [120, 820]], 7, C.WOOD2, 0.2);
    P.forme(x, r, [[40, 380], [460, 380], [460, 560], [40, 560]], '#34806a', '#1c4a3e', 5); S.box(x, r, 52, 392, 448, 548, null, 2);
    S.text(x, 'ENTRÉE NORD', 250, 420, 24, C.CREAM, { spacing: 3 });
    S.text(x, 'DE LA TERRE CREUSE', 250, 454, 20, C.CREAM, { spacing: 2 });
    S.text(x, 'Visites guidées : annulées', 250, 506, 17, '#cfe6d8', { italic: 1 });
    // le piquet
    K.line(x, r, [[440, 760], [446, 880]], 10, C.WOOD, 0.2);
    // la lumière : tout est bleu nuit ; le soleil du dedans monte par le trou
    P.lumiere(x, { ombre: '#151f4c', force: 0.24, flou: 24, feux: [{ x: 250, y: 900, r: 460, k: 1, c: '255,170,70', a: 0.4 }, { x: 250, y: 470, r: 330, k: 0.7 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }], formes: [c => P.poly(c, PUITS, 'rgba(255,255,255,0.6)')] });
    P.rayon(x, PUITS, '255,180,80', 0.34, 26, [250, 912, 250, 250]);
    S.fiche(x);
    S.enseigne(x, r, 'parchemin');
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '2,6,22');
  });
  S.halo(250, 915, 200, { min: 0.5, T: 3, sy: 0.4 });
  { const puits = S.piece('puits_lueur', -40, 230, 580, 700, (x, r) => P.rayon(x, PUITS, '255,190,90', 0.2, 22, [250, 912, 250, 250]), { brut: 1, doux: [0, 0, 50, 0] }); S.calque({ frames: [puits], alphaMin: 0.35, alphaT: 4 }); }
  // la corde : elle part du piquet et pend dans le trou ; elle se balance
  const rope = S.piece('corde', 230, 740, 230, 240, (x, r) => { K.line(x, r, [[442, 766], [360, 800], [280, 860], [262, 970]], 5, '#c9a75c', 0.25); });
  S.calque({ frames: [rope], rot: 4, rotT: 2.6, px: 0.92, py: 0.1 });
  S.bruit('vent', 6, 0.3, 0.4);
  S.bruit('ronflement', 9, 0.2, 4);
};
