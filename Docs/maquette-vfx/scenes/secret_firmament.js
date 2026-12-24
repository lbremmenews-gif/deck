// Le Mur de Glace, zone secrète du Firmament (« IL Y A UN MUR. ON NOUS MENT SUR LE BORD. ») : la nuit s'arrête contre un mur blanc, passé à la
// peinture ; les coulures sont encore fraîches. Dans un trou gratté, un œil cligne. Les réponses : le grattoir et son trou (gratter), l'étoile rouge
// commencée (la finir), l'échelle de corde vers la nuit (ressortir).
window.SCENES = window.SCENES || {};
window.SCENES.secret_firmament = S => {
  const { C, K, P } = S, R = (x, r, x0, y0, x1, y1, c0, c1, lw) => P.forme(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], c0, c1, lw);
  S.layout('objets'); S.sansFiche();
  S.decor((x, r) => {
    // la nuit par-dessus le mur
    P.ciel(x, 0, 420, [[0, '#1c2a64'], [1, '#4a62b0']]); P.etoiles(x, r, 150, 0, 0, 1920, 300, '#fff2c8'); P.lune(x, r, 1760, 130, 56, { nuit: '#24346e' });
    // le mur : une crête de glace peinte, puis du blanc très large, passé au rouleau
    const crete = [[-20, 330]]; for (let i = 0; i <= 24; i++) crete.push([i * 82 - 20, 286 + (i % 2 ? 26 : -18) + r() * 34]); crete.push([1950, 330], [1950, 900], [-20, 900]);
    P.dans(x, r, crete, 8, () => {
      P.ciel(x, 250, 900, [[0, '#fbfaf2'], [0.6, '#e6eef4'], [1, '#b8cede']]);
      for (let i = 0; i < 26; i++) { const px = i * 76 + r() * 20, h = 180 + r() * 340; x.save(); x.globalAlpha = 0.5; x.fillStyle = i % 2 ? '#ffffff' : '#d6e4ee'; x.fillRect(px, 250 + r() * 120, 62, h); x.restore(); }
      for (let i = 0; i < 22; i++) { const px = r() * 1920, y = 330 + r() * 240, h = 60 + r() * 150; K.line(x, r, [[px, y], [px + 2, y + h]], 9, '#ffffff', 0.4); K.blob(x, r, px + 2, y + h, 7, 10, '#ffffff', 0); }
      [[[640, 280], [618, 380], [660, 470], [632, 560], [668, 650]], [[960, 270], [1000, 400], [968, 520]], [[1650, 300], [1610, 450], [1660, 600], [1624, 740]], [[60, 300], [96, 420], [70, 520]]].forEach(q => { K.line(x, r, q, 4, '#4a6a8a', 2); K.line(x, r, [q[1], [q[1][0] + 60, q[1][1] + 50]], 3, '#4a6a8a', 2); });
    });
    // le sol : de la neige qui est de la peinture
    P.forme(x, r, [[-20, 846], [500, 832], [1100, 850], [1940, 836], [1940, 1100], [-20, 1100]], '#f4f6f4', '#a8c0d4', 7);
    [[300, 1000, 190, 26], [1240, 1010, 260, 30], [1700, 930, 150, 18]].forEach(q => { x.save(); x.globalAlpha = 0.6; K.blob(x, r, q[0], q[1], q[2], q[3], '#ffffff', 0); x.restore(); });
    // le seau, le grand rouleau contre le mur
    P.ombre(x, 640, 946, 90, 12, 0.35); P.forme(x, r, [[576, 818], [704, 818], [690, 944], [590, 944]], '#2f5da8', '#1d3d73', 6); K.shape(x, r, K.ellipsePts(640, 818, 64, 16, 24), '#ffffff', 5); K.line(x, r, [[600, 826], [602, 866]], 10, '#ffffff', 0.3); S.text(x, 'BLANC', 640, 892, 22, C.CREAM, { spacing: 2 });
    K.line(x, r, [[1690, 900], [1664, 500]], 15, C.INK, 0.5); K.line(x, r, [[1690, 900], [1664, 500]], 8, '#d8a868', 0.5); P.forme(x, r, [[1590, 436], [1734, 422], [1740, 486], [1596, 500]], '#fbfaf2', '#c8d6e0', 6);
    // une pancarte
    P.ombre(x, 1800, 984, 60, 8, 0.3); K.line(x, r, [[1800, 980], [1800, 850]], 10, '#8a623a', 0.4); R(x, r, 1720, 770, 1904, 856, '#f6edd8', '#d8c9a8', 5); S.text(x, 'BORD', 1812, 800, 24, C.RED, { spacing: 4 }); S.text(x, 'ne pas gratter', 1812, 832, 16, C.INK, { italic: 1 });
    P.lumiere(x, { ombre: '#16204a', force: 0.26, flou: 30, feux: [{ x: 460, y: 600, r: 700, k: 1 }, { x: 1250, y: 580, r: 760, k: 0.9 }, { x: 1760, y: 130, r: 420, k: 0.8, c: '200,215,255', a: 0.2 }] });
    P.vignette(x, 0.3, 860, 560, 780, 1400, '14,20,56');
  });
  // le trou gratté : la nuit derrière, et un œil qui cligne ; le grattoir est resté là
  const trou = k => S.piece('trou_' + k, 70, 440, 350, 330, (x, r) => {
    const T = [[120, 520], [176, 470], [262, 462], [340, 500], [360, 580], [318, 650], [226, 668], [140, 628]];
    P.dans(x, r, T, 7, () => { P.ciel(x, 450, 680, [[0, '#1a2250'], [1, '#2c2850']], 100, 380); P.etoiles(x, K.rnd(4), 26, 110, 460, 370, 670, '#ffe9b0'); P.oeil(x, r, 240, 566, 74, '#e0ac35', k ? 0.04 : 1, { lw: 5, trait: '#efe4c8' }); });
    [[150, 700], [196, 716], [262, 706], [310, 722]].forEach(q => P.forme(x, r, [[q[0], q[1]], [q[0] + 24, q[1] - 6], [q[0] + 14, q[1] + 18]], '#ffffff', '#c0d2e0', 3));
    K.line(x, r, [[330, 700], [398, 752]], 16, C.INK, 0.3); K.line(x, r, [[330, 700], [398, 752]], 9, '#c2412b', 0.3); P.forme(x, r, [[286, 690], [326, 652], [346, 672], [310, 712]], '#cfd6de', '#7a8894', 4);
  });
  S.objet({ option: 0, piece: trou(0), son: 'toc' });
  S.calque({ frames: ['', trou(1), ''], durees: [4.6, 0.16, 1.2], devant: true });
  // l'étoile rouge commencée : il manque deux branches
  const et = S.piece('etoile', 430, 400, 270, 280, (x, r) => { const cx = 552, cy = 530, p = k => { const a = -Math.PI / 2 + k * Math.PI * 4 / 5; return [cx + Math.cos(a) * 112, cy + Math.sin(a) * 112]; };
    K.line(x, r, [p(0), p(1), p(2), [p(2)[0] + (p(3)[0] - p(2)[0]) * 0.55, p(2)[1] + (p(3)[1] - p(2)[1]) * 0.55]], 17, '#d8402c', 1.2); x.save(); x.setLineDash([8, 14]); K.line(x, r, [p(3), p(4), p(0)], 4, '#c2412b', 0.4); x.restore();
    const q = [p(2)[0] + (p(3)[0] - p(2)[0]) * 0.55, p(2)[1] + (p(3)[1] - p(2)[1]) * 0.55]; K.line(x, r, [q, [q[0] + 70, q[1] + 104]], 13, C.INK, 0.3); K.line(x, r, [q, [q[0] + 70, q[1] + 104]], 7, '#d8a868', 0.3); K.blob(x, r, q[0] + 4, q[1] + 6, 11, 14, '#d8402c', 3); });
  S.objet({ option: 1, piece: et, son: 'plume' });
  // l'échelle de corde qui repasse par-dessus le mur
  const ec = S.piece('echelle', 740, 210, 170, 700, (x, r) => { [776, 872].forEach(q => { K.line(x, r, [[q, 220], [q + 6, 560], [q - 4, 890]], 12, C.INK, 0.8); K.line(x, r, [[q, 220], [q + 6, 560], [q - 4, 890]], 6, '#d8b878', 0.8); }); for (let k = 0; k < 9; k++) { const y = 290 + k * 70; P.forme(x, r, [[762, y], [890, y - 3], [890, y + 15], [762, y + 18]], '#b8854a', '#7a5230', 4); } });
  S.objet({ option: 2, piece: ec, bob: 2, bobT: 5, son: 'chemin' });
  const fl = k => S.piece('flocons_' + k, 0, 60, 1900, 900, (x, r) => { const rr = K.rnd(40 + k); for (let i = 0; i < 46; i++) K.blob(x, r, rr() * 1880 + 10, 70 + rr() * 860, 3 + rr() * 3, 3 + rr() * 3, '#ffffff', 0); }, { brut: 1 });
  S.calque({ frames: [fl(0)], bob: 40, bobT: 11, bx: 14, alphaMin: 0.4, alphaT: 5 });
  S.bruit('vent', 7, 0.2, 1); S.bruit('goutte', 5, 0.12, 3);
};
