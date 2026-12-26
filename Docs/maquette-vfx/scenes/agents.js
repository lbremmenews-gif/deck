// Les Agents en Noir : la nuit, deux silhouettes en costume noir et lunettes noires. L'une lève le petit stylo argenté : un éclair blanc,
// de temps en temps, et l'on n'a rien vu. Les réponses : le stylo (regarder le flash) et l'étui de lunettes noires (passer pour un collègue).
window.SCENES = window.SCENES || {};
window.SCENES.agents = S => {
  const { C, K, P } = S;
  S.layout('objets');
  S.sansFiche();
  const CONE = [[738, 326], [782, 326], [1080, 1100], [330, 1100]];
  S.decor((x, r) => {
    // une rue, la nuit, après la pluie : un mur de brique, un réverbère, le pavé qui brille, une voiture noire moteur éteint
    P.ciel(x, 0, 300, [[0, '#1c2458'], [1, '#4a3f86']]); P.etoiles(x, r, 40, 0, 0, 1920, 200);
    P.mur(x, r, -10, 200, 1930, 764, { c0: '#a8504a', c1: '#6a2f48', clair: '#c8705c', sombre: '#5a2438', dens: 0.42 });
    P.forme(x, r, [[-10, 188], [1930, 188], [1930, 212], [-10, 212]], '#d8b88c', '#9a7a78', 5);
    P.lune(x, r, 1700, 92, 58, { nuit: '#2a2c68' });
    // une affiche à moitié arrachée : « VOUS N'AVEZ RIEN VU »
    x.save(); x.translate(694, 590); x.rotate(-0.03); P.forme(x, r, [[-80, -70], [80, -70], [80, 40], [30, 70], [-80, 60]], '#e6dcc0', '#b0a488', 3); S.text(x, 'VOUS N\'AVEZ', 0, -34, 15, C.INK, { spacing: 1 }); S.text(x, 'RIEN VU.', 0, -8, 20, C.RED, { spacing: 2 }); x.restore();
    P.dallage(x, r, 760, 1090, 760, { c0: '#8f86a8', c1: '#4c4470', n: 20, rows: 6, vy: 500, large: 3600, uni: 1 });
    P.lueur(x, 720, 900, 320, '255,220,140', 0.4, 0.4);
    // à droite, une cabine de téléphone rouge, décrochée, et le trottoir
    P.ombre(x, 1730, 912, 190, 20, 0.5, '#140c24');
    P.forme(x, r, [[1610, 906], [1610, 330], [1850, 330], [1850, 906]], '#d8402c', '#8a2430', 8); P.forme(x, r, [[1590, 334], [1604, 286], [1650, 262], [1810, 262], [1856, 286], [1870, 334]], '#e8573f', '#a82e34', 7);
    P.forme(x, r, [[1640, 860], [1640, 372], [1820, 372], [1820, 860]], '#f6dc9a', '#c89a6a', 5); P.forme(x, r, [[1690, 470], [1772, 470], [1772, 610], [1690, 610]], '#3a3448', '#1c1828', 5); for (let j = 0; j < 3; j++) for (let i = 0; i < 3; i++) K.blob(x, r, 1712 + i * 19, 528 + j * 20, 5, 5, '#f0e4c4', 1.5);
    K.line(x, r, [[1690, 500], [1668, 560], [1676, 640], [1664, 700]], 5, C.INK, 1); K.line(x, r, [[1650, 700], [1680, 752]], 15, C.INK, 0.4); [[1640, 536], [1640, 700]].forEach(q => K.line(x, r, [[q[0], q[1]], [1820, q[1]]], 6, '#a82e34', 0.6)); K.line(x, r, [[1730, 374], [1730, 470]], 6, '#a82e34', 0.6); K.line(x, r, [[1730, 612], [1730, 858]], 6, '#a82e34', 0.6);
    // un réverbère
    K.line(x, r, [[820, 300], [820, 900]], 8, C.INK, 0.2); K.line(x, r, [[820, 300], [760, 300]], 6, C.INK, 0.2); P.forme(x, r, [[736, 300], [784, 300], [776, 326], [744, 326]], '#3a3a44', '#17171c', 3); K.blob(x, r, 760, 330, 12, 7, '#fff2c0', 2);
    // les deux agents
    [[260, 1], [500, 0]].forEach(a => {
      const cx = a[0];
      P.ombre(x, cx + 30, 906, 120, 14, 0.7, '#000000');
      P.forme(x, r, [[cx - 80, 900], [cx - 70, 520], [cx + 70, 520], [cx + 80, 900]], '#1c1a24', '#050408', 6);
      x.save(); x.globalAlpha = 0.5; K.line(x, r, [[cx + 66, 540], [cx + 74, 880]], 4, '#f6d49a', 0.5); x.restore();
      K.shape(x, r, [[cx - 14, 520], [cx, 600], [cx + 14, 520]], '#f4f1ea', 2); K.line(x, r, [[cx, 524], [cx, 590]], 4, '#0c0a10', 0.2);
      P.forme(x, r, K.ellipsePts(cx, 470, 46, 52, 24), '#d9c49e', '#8a7458', 5);
      S.box(x, r, cx - 40, 456, cx - 4, 478, '#0c0a10', 2); S.box(x, r, cx + 4, 456, cx + 40, 478, '#0c0a10', 2); K.line(x, r, [[cx - 4, 466], [cx + 4, 466]], 3, '#0c0a10', 0.2);
      [[cx - 30, 462], [cx + 14, 462]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0] + 10, q[1]]], 2, '#f6d49a', 0.1));
      K.line(x, r, [[cx - 14, 500], [cx + 14, 500]], 2, C.INK, 0.3);
    });
    // la lumière
    P.lumiere(x, { ombre: '#1c1a4c', force: 0.24, flou: 26, feux: [{ x: 620, y: 780, r: 300, k: 0.8 }, { x: 380, y: 640, r: 460, k: 0.7 }, { x: 760, y: 330, r: 420, k: 0.9, c: '255,226,150', a: 0.4 }, { x: 380, y: 480, r: 300, k: 0.45 }, { x: 1313, y: 560, r: 760, k: 0.5 }], formes: [c => P.poly(c, CONE, 'rgba(255,255,255,0.75)')] });
    P.rayon(x, CONE, '255,226,150', 0.08, 26);
    S.fiche(x);
    S.support(x, r, 'fiche');
    P.vignette(x, 0.3, 960, 560, 760, 1350, '20,10,48');
  });
  S.halo(760, 334, 160, { min: 0.7, T: 5 });
  { const pluie = k => S.piece('bruine_' + k, 380, 330, 660, 700, (x, r) => { const rr = K.rnd(40 + k); x.save(); x.beginPath(); CONE.forEach((p, i) => i ? x.lineTo(p[0], p[1]) : x.moveTo(p[0], p[1])); x.clip(); x.strokeStyle = 'rgba(255,240,200,0.45)'; x.lineWidth = 1.5; for (let i = 0; i < 70; i++) { const px = 400 + rr() * 640, py = 340 + rr() * 680; x.beginPath(); x.moveTo(px, py); x.lineTo(px - 3, py + 14); x.stroke(); } x.restore(); }, { brut: 1 }); S.calque({ frames: [pluie(0), pluie(1), pluie(2)], durees: [0.09, 0.09, 0.09] }); }
  // l'éclair du stylo : une étoile au bout, jamais l'écran entier (Loïc ne veut aucun éclair blanc)
  const flash = S.piece('flash', 80, 560, 220, 220, (x, r) => { K.rays(x, r, 191, 670, 22, 52, 92, 12, '#fbe6a0', '#8fd0f0', 3); K.blob(x, r, 191, 670, 20, 20, '#fffdf0', 3); });
  S.calque({ frames: ['', flash, ''], durees: [5.2, 0.12, 0.3], sons: ['', 'souffle', ''], volume: 0.3, devant: true });
  // le stylo argenté : regarder le flash
  const pen = S.piece('stylo', 120, 600, 260, 260, (x, r) => { x.save(); x.translate(250, 740); x.rotate(-0.7); S.box(x, r, -14, -90, 14, 90, '#c9ccd0', 4); K.blob(x, r, 0, -92, 14, 10, '#ffffff', 3); x.restore(); });
  S.objet({ option: 0, piece: pen, tag: [230, 930, 330, 118], son: 'clic' });
  // l'étui et ses lunettes noires
  const glasses = S.piece('lunettes', 470, 680, 300, 180, (x, r) => { P.forme(x, r, [[500, 790], [740, 790], [740, 840], [500, 840]], '#6a4a5a', '#2a1c2a', 4); K.line(x, r, [[504, 804], [736, 804]], 2, '#17121c', 0.3); S.box(x, r, 606, 798, 634, 816, C.BRASS, 2.5); [[516, 834], [724, 834]].forEach(q => K.blob(x, r, q[0], q[1], 4, 4, C.BRASS, 1.5)); x.save(); x.globalAlpha = 0.5; K.line(x, r, [[512, 796], [596, 796]], 2, '#c9a0b4', 0.3); x.restore(); S.box(x, r, 520, 724, 604, 776, '#0c0a10', 4); S.box(x, r, 636, 724, 720, 776, '#0c0a10', 4); K.line(x, r, [[604, 740], [636, 740]], 4, '#0c0a10', 0.2); K.line(x, r, [[540, 740], [560, 732]], 3, '#ffffff', 0.4); });
  S.objet({ option: 1, piece: glasses, tag: [620, 930, 330, 118], son: 'clic' });
  S.bruit('grillons', 8, 0.15, 0);
};
