// Le Karaoké du King : un cabaret au bord du nuage. Rideau de velours, boule à facettes, l'écran des paroles et sa bille qui saute,
// le micro sur son pied (la chose de l'événement : « un micro dans une seule patte »), et la cape blanche du patron sur un buste.
window.SCENES = window.SCENES || {};
window.SCENES.karaoke = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  const star = (x, r, cx, cy, R, fill, lw) => { const pts = []; for (let k = 0; k < 10; k++) { const a = -Math.PI / 2 + k * Math.PI / 5, q = k % 2 ? R * 0.45 : R; pts.push([cx + Math.cos(a) * q, cy + Math.sin(a) * q]); } K.shape(x, r, pts, fill, lw); };
  const BULBS = []; for (let k = 0; k <= 14; k++) { const t = k / 14; BULBS.push([520 + t * 1380, 30 + Math.sin(t * Math.PI) * 26 + (k % 2 ? 4 : 0)]); }
  S.decor((x, r) => {
    // le rideau de velours, pli après pli
    for (let i = 0; i < 27; i++) { const cx = i * 74 - 10 + r() * 14; P.forme(x, r, [[cx, -10], [cx + 78, -10], [cx + 84, 836], [cx - 6, 836]], i % 2 ? '#c8407c' : '#e0588c', i % 2 ? '#7a2460' : '#8c2c68', 0, null); K.line(x, r, [[cx, -10], [cx - 4, 836]], 2.2, '#2a0a1c', 1.5); }
    for (let i = 0; i < 16; i++) star(x, r, 540 + r() * 1340, 360 + r() * 300, 7 + r() * 9, '#f2d27a', 2);
    P.forme(x, r, [[-10, 820], [1930, 820], [1930, 846], [-10, 846]], '#d9a531', '#8a6420', 4);
    P.plancher(x, r, 846, 1080, 960, { c0: '#a8503c', c1: '#d88a50', n: 18 });
    // la guirlande
    P.chainette(x, r, 520, 30, 1900, 30, 34, 2.5, C.INK);
    BULBS.forEach((b, i) => K.blob(x, r, b[0], b[1] + 12, 8, 10, ['#f6d06a', '#ff8aa8', '#8ad0ff'][i % 3], 2.5));
    // la scène et l'enseigne
    S.bande(x, r, 'planches', { fill: '#e0b070' });
    // l'écran des paroles, sur son meuble à roulettes
    P.ombre(x, 210, 968, 170, 18, 0.5);
    P.forme(x, r, [[110, 700], [310, 700], [322, 950], [98, 950]], '#8a6cb0', '#54407c', 6); K.blob(x, r, 120, 958, 10, 10, C.INK, 0); K.blob(x, r, 300, 958, 10, 10, C.INK, 0);
    P.forme(x, r, [[60, 430], [360, 430], [360, 690], [60, 690]], '#d8ccb0', '#8a7f6a', 6);
    P.forme(x, r, [[82, 452], [338, 452], [338, 640], [82, 640]], '#3a4aa8', '#1a1c5a', 4);
    S.text(x, '♪  je suis son sosie  ♪', 210, 520, 20, '#f6eed6', { max: 236 });
    S.text(x, 'depuis 1977', 210, 566, 26, '#f6d06a', { max: 236 });
    [0, 1, 2, 3].forEach(k => K.blob(x, r, 110 + k * 22, 664, 6, 6, k ? '#3a3644' : C.RED, 2));
    // l'enseigne au néon
    P.forme(x, r, [[70, 316], [430, 312], [432, 396], [72, 400]], '#1c1226', '#0c0812', 5);
    S.text(x, 'SOSIE OFFICIEL', 251, 357, 30, '#ff9ac8', { spacing: 3, max: 330 });
    // la cape blanche du patron, sur un buste de couturière
    P.ombre(x, 420, 1004, 80, 12, 0.5);
    K.line(x, r, [[420, 900], [420, 1000]], 7, C.INK, 0.3); K.line(x, r, [[380, 1002], [460, 1002]], 7, C.INK, 0.3);
    P.forme(x, r, [[372, 700], [392, 664], [448, 664], [468, 700], [486, 908], [354, 908]], '#fbf6ea', '#cfc4d8', 5);
    P.forme(x, r, [[388, 668], [372, 620], [408, 650], [432, 650], [468, 620], [452, 668]], '#fbf6ea', '#d8cfe0', 4);
    for (let k = 0; k < 14; k++) K.blob(x, r, 372 + r() * 96, 716 + r() * 180, 3, 3, k % 2 ? '#f2c63a' : '#d8402c', 0);
    K.line(x, r, [[366, 800], [474, 800]], 6, '#d9a531', 0.4); K.blob(x, r, 420, 800, 13, 10, '#f2c63a', 3);
    // la boule à facettes
    K.line(x, r, [[1680, -10], [1680, 150]], 3, C.INK, 0.3);
    P.forme(x, r, K.ellipsePts(1680, 218, 68, 68, 26), '#e6eaf2', '#6a708a', 5);
    for (let k = -2; k <= 2; k++) { K.line(x, r, K.ellipsePts(1680, 218 + k * 24, Math.sqrt(68 * 68 - k * k * 576), 6, 14).slice(0, 8), 1.4, '#4a4e66', 0.3); K.line(x, r, [[1680 + k * 24, 152 + Math.abs(k) * 8], [1680 + k * 26, 284 - Math.abs(k) * 8]], 1.4, '#4a4e66', 0.3); }
    // la lumière : la salle dans le noir, la poursuite sur la scène, le néon, l'écran
    P.lumiere(x, { ombre: '#4a1650', force: 0.24, flou: 30,
      feux: [{ x: 1035, y: 600, r: 760, sy: 0.6, k: 1, c: '255,230,170', a: 0.14 }, { x: 250, y: 360, r: 300, k: 0.9, c: '255,130,190', a: 0.3 }, { x: 210, y: 560, r: 300, k: 0.9, c: '130,150,255', a: 0.2 },
        { x: 420, y: 800, r: 260, k: 0.7 }, { x: 1680, y: 218, r: 260, k: 0.9 }, { x: 1200, y: 30, r: 900, sy: 0.16, k: 0.7 }, { x: 1160, y: 960, r: 520, sy: 0.3, k: 0.5 }] });
    S.fiche(x);
    S.enseigne(x, r, 'bois', { wood: '#5a2a3c' });
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '10,2,16');
  });
  // le néon grésille, les ampoules clignent une sur deux
  S.halo(250, 357, 230, { c: 'rose', min: 0.35, T: 0.7, sy: 0.5 });
  const amp = k => S.piece('ampoules_' + k, 470, 0, 1450, 120, (x, r) => BULBS.forEach((b, i) => { if (i % 2 === k) S.glow(x, b[0], b[1] + 12, 26, 0.8, ['255,214,120', '255,140,170', '140,210,255'][i % 3]); }), { brut: 1 });
  S.calque({ frames: [amp(0), amp(1)], durees: [0.6, 0.6] });
  // les éclats de la boule courent sur le rideau
  const dots = k => S.piece('eclats_' + k, 480, 340, 1420, 340, (x, r) => { const rr = K.rnd(40 + k); for (let i = 0; i < 26; i++) { const dx = 500 + rr() * 1380, dy = 360 + rr() * 300; x.save(); x.globalAlpha = 0.35 + rr() * 0.4; x.translate(dx, dy); x.rotate(rr()); x.fillStyle = '#fff6d8'; x.fillRect(-7, -5, 14, 10); x.restore(); } }, { brut: 1 });
  S.calque({ frames: [dots(0)], bx: 60, bobT: 9, alphaMin: 0.4, alphaT: 2.3 });
  S.calque({ frames: [dots(1)], bx: -50, bobT: 7, alphaMin: 0.3, alphaT: 3.1, phase: 2 });
  S.halo(1680, 218, 130, { c: 'blanc', min: 0.4, T: 1.6 });
  // la bille saute sur les paroles
  const bille = S.piece('bille', 96, 478, 22, 22, (x, r) => K.blob(x, r, 107, 489, 8, 8, '#f6d06a', 2.5));
  S.calque({ frames: [bille], bx: 96, bobT: 4, bob: -8 });
  // le micro sur son pied, dans la poursuite : il larsène de temps en temps
  const micro = S.piece('micro', 400, 440, 90, 230, (x, r) => { K.line(x, r, [[444, 520], [444, 660]], 6, '#8d88a8', 0.3); P.forme(x, r, K.ellipsePts(444, 484, 24, 30, 18), '#c9ccd8', '#5a5e70', 4); for (let k = -1; k <= 1; k++) K.line(x, r, [[424, 484 + k * 12], [464, 484 + k * 12]], 1.4, '#3a3e50', 0.3); P.forme(x, r, [[432, 510], [456, 510], [452, 560], [436, 560]], '#2a2230', '#17141f', 3); });
  S.calque({ frames: [micro], rot: 1.2, rotT: 5, px: 0.5, py: 1 });
  S.halo(444, 484, 80, { c: 'or', min: 0.3, T: 2.4 });
  // les notes qui montent de l'écran
  const note = k => S.piece('note_' + k, 330 + k * 30, 520 - k * 60, 50, 60, (x, r) => { const cx = 350 + k * 30, cy = 560 - k * 60; K.blob(x, r, cx, cy, 9, 7, '#f6eed6', 2.5); K.line(x, r, [[cx + 8, cy], [cx + 8, cy - 34], [cx + 22, cy - 28]], 3, '#f6eed6', 0.2); });
  S.calque({ frames: [note(0), note(1), ''], durees: [0.7, 0.7, 2.2], bob: -10, bobT: 2, alphaMin: 0.5, alphaT: 1.4 });
  S.bruit('flute', 11, 0.12, 2); S.bruit('verre', 17, 0.1, 6);
};
