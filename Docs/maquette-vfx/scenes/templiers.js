// Le Trésor des Templiers : une crypte sous une chapelle de village, un code peint en rouge sur le mur, une flèche, un parchemin du
// « descendant (très) direct ». Mise en page « heros » : on désigne qui creuse. À gauche, la pelle plantée dans la terre fraîchement retournée,
// les bougies qui tremblent, l'eau qui goutte.
window.SCENES = window.SCENES || {};
window.SCENES.templiers = S => {
  const { C, K, P } = S;
  S.layout('heros');
  S.sansFiche();
  const JOUR = [[150, -20], [330, -20], [520, 1100], [20, 1100]];
  S.decor((x, r) => {
    // la crypte : des voûtes basses, des dalles, un soupirail d'où tombe le jour de la chapelle, juste sur la terre retournée
    P.mur(x, r, -10, 0, 1930, 700, { c0: '#c89a70', c1: '#8a5c50', clair: '#e0b484', sombre: '#6a4240', dens: 0.4, bh: 86, bw: 170 });
    [[480, 940], [960, 1420], [1440, 1900]].forEach(q => { const pts = P.archePts((q[0] + q[1]) / 2, 700, q[1] - q[0] - 80, 440, 1); P.forme(x, r, pts, '#4a3a5c', '#2c2444', 7); x.save(); x.globalAlpha = 0.5; P.dans(x, r, pts, 0, () => { for (let i = 0; i < 4; i++) K.line(x, r, [[q[0] + 80 + i * 90, 300], [q[0] + 60 + i * 100, 700]], 2, '#7a688c', 0.5); }); x.restore(); });
    [480, 940, 1420, 1900].forEach(cx => P.colonne(x, r, cx - 10, 250, 700, 64, { c0: '#f0d8b0', c1: '#a8785c' }));
    // une croix pattée gravée, une toile d'araignée
    [[-1, 0], [1, 0], [0, -1], [0, 1]].forEach(d => K.shape(x, r, [[1180 + d[0] * 6 - d[1] * 6, 500 + d[1] * 6 - d[0] * 6], [1180 + d[0] * 44 - d[1] * 18, 500 + d[1] * 44 - d[0] * 18], [1180 + d[0] * 44 + d[1] * 18, 500 + d[1] * 44 + d[0] * 18], [1180 + d[0] * 6 + d[1] * 6, 500 + d[1] * 6 + d[0] * 6]], '#e8503a', 3.5));
    x.save(); x.globalAlpha = 0.4; for (let i = 0; i < 6; i++) K.line(x, r, [[1920, 0], [1920 - Math.cos(i * 0.3) * 240, Math.sin(i * 0.3) * 240]], 1.4, '#e6e0d0', 0.2); [80, 150, 220].forEach(d => K.line(x, r, [0, 1, 2, 3, 4, 5].map(i => [1920 - Math.cos(i * 0.3) * d, Math.sin(i * 0.3) * d * (1 - 0.06 * (i % 2))]), 1.2, '#e6e0d0', 0.2)); x.restore();
    P.dallage(x, r, 690, 1090, 960, { c0: '#d8ae80', c1: '#8a5c50', n: 14, rows: 5, vy: 420, large: 3600, uni: 1 });
    S.bande(x, r, 'dalle', { fill: '#ddd2bc' });
    // le code peint, et la flèche vers le bas
    S.text(x, 'P.S. — 1 + 3 = TRÉSOR', 1672, 372, 20, '#e8503a', { rot: -0.04 });
    // la terre retournée et la pelle
    P.forme(x, r, K.ellipsePts(250, 930, 200, 54, 30), '#5a4632', '#1c140c', 6);
    for (let k = 0; k < 9; k++) K.blob(x, r, 90 + r() * 320, 900 + r() * 50, 12, 8, '#3a2c20', 2);
    [[180, 924], [230, 944], [300, 930]].forEach(q => { K.blob(x, r, q[0], q[1], 9, 6, C.YELLOW, 2.5); });
    K.line(x, r, [[290, 900], [330, 560]], 9, C.WOOD, 0.2); P.forme(x, r, [[260, 880], [320, 890], [312, 960], [262, 950]], '#c9ccd0', '#6a6e78', 4); K.line(x, r, [[316, 566], [348, 572]], 8, C.WOOD, 0.2);
    // le parchemin cloué
    P.forme(x, r, [[60, 360], [300, 350], [306, 520], [64, 530]], '#f6ecc8', '#d0bf90', 4);
    ['ICI EST CACHÉ', 'LE TRÉSOR', 'DES TEMPLIERS'].forEach((l, i) => S.text(x, l, 183, 392 + i * 28, 16, C.INK, { spacing: 1 }));
    S.text(x, '— un descendant (très) direct', 183, 490, 12, C.INK, { italic: 1 });
    K.line(x, r, [[380, 380], [420, 380], [420, 780]], 5, C.RED, 0.3); K.shape(x, r, [[404, 770], [436, 770], [420, 800]], C.RED, 3);
    // la lumière : le noir, les bougies, et le jour du soupirail
    P.lumiere(x, { ombre: '#3a1c34', force: 0.24, flou: 26, feux: [{ x: 1700, y: 372, r: 360, k: 0.8 }, { x: 1180, y: 500, r: 420, k: 0.5 }, { x: 150, y: 600, r: 380, k: 1, c: '255,190,110', a: 0.35 }, { x: 1035, y: 748, r: 760, sy: 0.18, k: 1 }, { x: 250, y: 920, r: 360, sy: 0.5, k: 0.8, c: '255,226,160', a: 0.2 }, ], formes: [c => P.poly(c, JOUR, 'rgba(255,255,255,0.6)')] });
    P.rayon(x, JOUR, '255,236,190', 0.1, 26);
    S.fiche(x);
    S.enseigne(x, r, 'pierre', { fill: '#cfc4ae' });
    S.cartel(x, r);
    P.vignette(x, 0.28, 960, 560, 780, 1380, '50,20,40');
  });
  S.halo(150, 590, 200, { min: 0.55, T: 0.9 });
  { const jour = S.piece('jour', 0, 280, 540, 740, (x, r) => { x.save(); x.beginPath(); JOUR.forEach((p, i) => i ? x.lineTo(p[0], p[1]) : x.moveTo(p[0], p[1])); x.clip(); P.poussiere(x, r, 60, 300, 500, 1000, 60, '255,240,200', { min: 1, max: 3 }); x.restore(); }, { brut: 1 }); S.calque({ frames: [jour], bob: 30, bobT: 14, bx: 10, alphaMin: 0.4, alphaT: 5 }); }
  // les bougies : elles tremblent
  const flame = k => S.piece('bougies_' + k, 30, 536, 220, 164, (x, r) => [80, 140, 200].forEach((cx, i) => { S.box(x, r, cx - 9, 600, cx + 9, 670, '#f1e7cf', 3); K.blob(x, r, cx + ((i + k) % 2 ? 2 : -2), 588, 7, 13, '#ffd04a', 2); S.glow(x, cx, 590, 40, 0.4, '255,210,120'); }));
  S.calque({ frames: [flame(0), flame(1)], durees: [0.18, 0.22] });
  S.bruit('goutte', 4.5, 0.25, 1);
};
