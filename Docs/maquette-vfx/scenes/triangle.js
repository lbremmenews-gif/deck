// Le Triangle des Bermudes : une mer de verre, un canot, et un triangle tracé sur l'eau au feutre, avec sa légende. Trois bouées numérotées
// sont les trois réponses ; elles dansent sur l'eau. Une chaussette flotte et tourne au milieu du triangle.
window.SCENES = window.SCENES || {};
window.SCENES.triangle = S => {
  const { C, K, P } = S;
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    // une mer de verre sous un ciel trop calme : un banc de brume à l'horizon, et sous l'eau, dans le triangle, quelque chose qui luit
    P.ciel(x, 0, 430, [[0, '#3a88a8'], [0.55, '#8cd8c8'], [1, '#fbf0b8']]);
    P.lueur(x, 440, 400, 520, '240,255,220', 0.5);
    // le petit nuage de gauche passe sous la feuille des PV (bas à y 280, ombre à 292) : descendu, il se voit en entier
    [[1400, 200, 520, 70], [330, 342, 240, 34]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#c9e0d6', 3, { ventre: '40,90,100', ventreA: 0.5 }));
    P.forme(x, r, [[-10, 420], [1930, 420], [1930, 1090], [-10, 1090]], '#9ce0d8', '#28789c', 6);
    P.brume(x, 330, 424, '236,246,236', 0, 0.8); P.brume(x, 424, 520, '236,246,236', 0.8, 0);
    for (let i = 0; i < 26; i++) { const wx = r() * 1900, wy = 470 + r() * 580; K.line(x, r, [[wx, wy], [wx + 40, wy - 4]], 2, '#e4f4f4', 0.5); }
    // sous l'eau : une lueur, et des ombres longues qui tournent en rond
    P.lueur(x, 440, 640, 300, '150,255,220', 0.5, 0.6);
    x.save(); x.globalAlpha = 0.2; [[360, 640, 0.3], [520, 690, -0.5], [440, 590, 1.2]].forEach(q => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); K.shape(x, r, [[-50, 0], [-10, -12], [40, -6], [64, -18], [58, 0], [64, 16], [40, 6], [-10, 12]], '#0c3a4a', 0); x.restore(); }); x.restore();
    // le triangle tracé au feutre
    K.line(x, r, [[150, 500], [720, 500], [440, 860], [150, 500]], 4, C.INK, 0.3);
    S.text(x, 'ICI DISPARAISSENT', 440, 548, 15, C.INK, { spacing: 2 });
    S.text(x, 'BATEAUX · AVIONS · CHAUSSETTES', 440, 572, 12, C.INK, { spacing: 1 });
    // une queue d'avion qui dépasse encore, un chapeau qui flotte
    P.forme(x, r, [[610, 640], [640, 560], [668, 566], [664, 640]], '#e6e2dc', '#9aa6b0', 3.5); K.shape(x, r, [[640, 572], [664, 576], [662, 590], [636, 586]], '#c2412b', 0); K.line(x, r, [[590, 644], [690, 642]], 2, '#e4f4f4', 1);
    // le canot et son reflet
    x.save(); x.globalAlpha = 0.3; K.shape(x, r, [[64, 446], [196, 446], [214, 476], [50, 476]], '#7a2a22', 0); x.restore();
    P.forme(x, r, [[40, 400], [220, 400], [196, 440], [64, 440]], '#d8503c', '#8a2a22', 5); K.line(x, r, [[120, 400], [124, 330]], 4, C.WOOD, 0.2); K.shape(x, r, [[126, 334], [170, 348], [126, 362]], '#f3ecd8', 2.5);
    // à droite, le phare : il éclaire surtout le brouillard
    P.poly(x, [[1716, 300], [1930, 210], [1930, 392]], 'rgba(255,240,170,.55)'); P.forme(x, r, [[1560, 640], [1600, 568], [1680, 540], [1800, 548], [1870, 590], [1900, 650], [1720, 676]], '#a88aa0', '#5f5480', 7);
    P.dans(x, r, [[1676, 566], [1694, 336], [1768, 336], [1786, 566]], 7, () => { for (let k = 0; k < 5; k++) { x.fillStyle = k % 2 ? '#fbf0d8' : '#d8483c'; x.fillRect(1660, 336 + k * 47, 140, 47); K.line(x, r, [[1660, 336 + k * 47], [1800, 336 + k * 47]], 4, C.INK, 0.5); } });
    P.forme(x, r, [[1676, 320], [1786, 320], [1786, 340], [1676, 340]], '#3a5a8c', '#24406c', 5); P.forme(x, r, [[1700, 262], [1762, 262], [1762, 320], [1700, 320]], '#fbe49a', '#f0b04a', 5); P.forme(x, r, [[1688, 264], [1731, 214], [1774, 264]], '#d8483c', '#8a2834', 6); K.shape(x, r, P.archePts(1731, 564, 34, 54, 1), '#4a3450', 4);
    // la lumière : laiteuse, verte dans le triangle
    P.lumiere(x, { ombre: '#15394c', force: 0.24, feux: [{ x: 440, y: 640, r: 520, k: 1, c: '150,255,220', a: 0.2 }, { x: 440, y: 380, r: 520, k: 0.7 }, { x: 440, y: 940, r: 520, sy: 0.4, k: 0.7 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'pierre', { fill: '#eef2f0' });
    P.vignette(x, 0.24, 940, 580, 780, 1380, '4,20,30');
  });
  S.halo(440, 640, 260, { c: 'vert', min: 0.3, T: 4.4, sy: 0.6 });
  { const brume = k => S.piece('brume_' + k, -240, 350, 1120, 176, (x, r) => { const rr = K.rnd(20 + k); x.filter = 'blur(14px)'; for (let i = 0; i < 6; i++) { x.fillStyle = 'rgba(240,250,240,0.5)'; x.beginPath(); x.ellipse(80 + rr() * 720, 420 + rr() * 50, 120 + rr() * 80, 18 + rr() * 10, 0, 0, Math.PI * 2); x.fill(); } }, { brut: 1 }); S.calque({ frames: [brume(0)], bx: 70, bobT: 31, alphaMin: 0.5, alphaT: 9 }); S.calque({ frames: [brume(1)], bx: -90, bobT: 43, alphaMin: 0.4, alphaT: 12, phase: 5 }); }
  // la chaussette qui tourne au milieu du triangle
  const sock = S.piece('chaussette', 400, 620, 90, 90, (x, r) => { K.shape(x, r, [[430, 630], [452, 630], [454, 680], [474, 690], [470, 702], [432, 696]], '#e0a0b0', 3); K.line(x, r, [[430, 642], [452, 642]], 3, C.CREAM, 0.3); });
  S.calque({ frames: [sock], rot: 40, rotT: 6, px: 0.5, py: 0.6 });
  // les trois bouées numérotées
  const buoy = (k, cx, cy) => S.piece('bouee_' + k, cx - 70, cy - 110, 140, 160, (x, r) => {
    K.blob(x, r, cx, cy, 56, 20, C.RED, 5); K.shape(x, r, [[cx - 40, cy], [cx - 22, cy - 90], [cx + 22, cy - 90], [cx + 40, cy]], '#f4f1ea', 5);
    for (let s = 0; s < 2; s++) K.line(x, r, [[cx - 36 + s * 8, cy - 30 - s * 30], [cx + 36 - s * 8, cy - 30 - s * 30]], 8, C.RED, 0.2);
    S.text(x, String(k + 1), cx, cy - 78, 20, C.INK);
  });
  [[150, 830], [440, 760], [720, 830]].forEach((q, k) => S.objet({ option: k, piece: buoy(k, q[0], q[1]), tag: [q[0], 950, 270, 100], bob: -6, bobT: 2.4 + k * 0.4, phase: k, son: 'splash' }));
  S.bruit('vent', 7, 0.2, 2);
};
