// La Laverie (Page IV du Livre, « Le Coin oublié ») : une laverie ouverte toute la nuit, carrelée vert d'eau, sous un néon qui grésille.
// À gauche, la grosse machine du vote : derrière son hublot, des habits tournent seuls (quatre images). Par la vitrine, l'enseigne se lit
// à l'envers (on est dedans). Une chaise en plastique, une flaque où crèvent des bulles. Personne ne viendra chercher ce linge.
window.SCENES = window.SCENES || {};
window.SCENES.laverie = S => {
  const { C, K, P } = S;
  S.layout('heros'); S.sansFiche();
  const HX = 255, HY = 700, HR = 118;   // le hublot de la grosse machine
  // une machine à laver de face : caisse émaillée, bandeau des boutons, hublot chromé
  const lave = (x, r, x0, y0, x1, y1, o) => {
    o = o || {}; const w = x1 - x0, h = y1 - y0, cx = (x0 + x1) / 2, hy = o.hy || y0 + h * 0.6, hr = o.hr || w * 0.3;
    P.forme(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], o.c0 || '#f4f1e6', o.c1 || '#aeb2a8', o.lw || 6, [x0, 0, x1, 0]);
    K.line(x, r, [[x0 + 8, y0 + h * 0.2], [x1 - 8, y0 + h * 0.2]], 3, C.INK, 0.5);
    K.shape(x, r, [[x0 + w * 0.1, y0 + h * 0.06], [x0 + w * 0.46, y0 + h * 0.06], [x0 + w * 0.46, y0 + h * 0.14], [x0 + w * 0.1, y0 + h * 0.14]], o.ecran || '#2f4a40', 2.5);
    [0.62, 0.8].forEach(t => K.blob(x, r, x0 + w * t, y0 + h * 0.1, w * 0.055, w * 0.055, '#d9d4c2', 2.5));
    K.blob(x, r, cx, hy, hr * 1.22, hr * 1.22, '#c6cbcf', o.lw || 6);
    K.blob(x, r, cx, hy, hr * 1.05, hr * 1.05, '#8e969c', 3);
    K.blob(x, r, cx, hy, hr, hr, o.vitre || '#22323a', 4);
    K.shape(x, r, [[x0 + w * 0.3, y1 - h * 0.06], [x1 - w * 0.3, y1 - h * 0.06]], null, 2.5);
  };
  S.decor((x, r) => {
    // le mur : carrelage vert d'eau, jauni vers le plafond, des joints en grille et quelques carreaux tachés
    P.ciel(x, 0, 720, [[0, '#7c9d93'], [0.55, '#a8c4b8'], [1, '#c6d9cc']]);
    x.save(); x.globalAlpha = 0.26;
    for (let yy = 34; yy < 720; yy += 64) K.line(x, r, [[0, yy], [1920, yy + 2]], 1.6, C.INK, 1);
    for (let xx = 30; xx < 1920; xx += 64) K.line(x, r, [[xx, 0], [xx + 1, 720]], 1.4, C.INK, 1);
    x.restore();
    for (let i = 0; i < 26; i++) { const tx = 30 + Math.floor(r() * 30) * 64, ty = 34 + Math.floor(r() * 10) * 64; x.save(); x.globalAlpha = 0.1 + r() * 0.14; x.fillStyle = r() < 0.5 ? '#fff6dc' : '#1f3a33'; x.fillRect(tx + 3, ty + 3, 58, 58); x.restore(); }
    // la frise foncée à hauteur de main
    P.forme(x, r, [[-10, 548], [1930, 548], [1930, 580], [-10, 580]], '#4d776d', '#36594f', 3);
    // la vitrine, à droite : la rue de nuit, et l'enseigne qui se lit à l'envers depuis dedans
    P.forme(x, r, [[1452, 46], [1890, 46], [1890, 404], [1452, 404]], '#141a2e', '#2a2f4a', 7);
    P.etoiles(x, r, 26, 1470, 60, 1880, 200);
    [[1500, 404, 70, 170], [1600, 404, 90, 230], [1730, 404, 80, 150], [1830, 404, 70, 200]].forEach(q => P.forme(x, r, [[q[0] - q[2] / 2, q[1]], [q[0] - q[2] / 2, q[1] - q[3]], [q[0] + q[2] / 2, q[1] - q[3]], [q[0] + q[2] / 2, q[1]]], '#0c0f1c', '#1a1d30', 2));
    [[1490, 300], [1586, 236], [1610, 320], [1716, 290], [1846, 254]].forEach(q => { x.fillStyle = '#f3d27a'; x.fillRect(q[0], q[1], 12, 16); });
    K.line(x, r, [[1671, 46], [1671, 404]], 6, C.INK, 0.5); K.line(x, r, [[1452, 226], [1890, 226]], 4, C.INK, 0.5);
    // l'affichette scotchée dans la vitrine : OUVERT 24 H / 24
    x.save(); x.translate(1790, 338); x.rotate(-0.04); P.forme(x, r, [[-76, -44], [76, -44], [76, 44], [-76, 44]], '#f6eed8', '#e2d6b8', 4); S.text(x, 'OUVERT', 0, -12, 24, C.RED, { spacing: 3 }); S.text(x, '24 H / 24', 0, 20, 18, C.INK, { spacing: 2 });
    [[-70, -44, -0.6], [70, -44, 0.6]].forEach(t => { x.save(); x.translate(t[0], t[1]); x.rotate(t[2]); x.globalAlpha = 0.85; K.shape(x, r, [[-22, -8], [22, -8], [22, 8], [-22, 8]], '#d9cfae', 2); x.restore(); }); x.restore();
    // le sol : damier noir et blanc, un peu sale
    P.dallage(x, r, 720, 1080, 960, { c0: '#e9e4d2', c1: '#3c3d47', n: 16, rows: 5, vy: 430, large: 3300, air: '20,34,32', airA: 0.42 });
    // la rangée des autres machines, au fond (on les devine entre les cartes)
    for (let i = 0; i < 5; i++) { const x0 = 520 + i * 222; P.ombre(x, x0 + 100, 724, 110, 10, 0.35); lave(x, r, x0, 482, x0 + 200, 724, { hy: 640, hr: 52, lw: 5, vitre: '#3a4a50' }); }
    // la grosse machine du vote, à gauche ; un baril de lessive posé dessus
    P.ombre(x, 255, 936, 230, 24, 0.55);
    lave(x, r, 64, 420, 446, 930, { hy: HY, hr: HR });
    P.forme(x, r, [[300, 330], [410, 330], [404, 420], [306, 420]], '#e8842c', '#b05a1e', 5); P.forme(x, r, [[296, 318], [414, 318], [414, 336], [296, 336]], '#f4f1e6', '#c9c4b4', 4);
    S.text(x, 'LESSIVE', 355, 372, 17, C.CREAM, { spacing: 1, max: 90 });
    // une chaussette tombée par terre, une flaque devant le hublot
    K.blob(x, r, 300, 990, 150, 20, 'rgba(150,200,220,0.55)', 2.5);
    K.shape(x, r, [[520, 960], [556, 958], [560, 990], [592, 996], [590, 1008], [536, 1004], [520, 990]], C.RED, 3);
    // la chaise en plastique, à droite, sous « Personne »
    P.ombre(x, 1735, 990, 120, 14, 0.45);
    P.forme(x, r, [[1660, 760], [1800, 752], [1806, 860], [1666, 866]], '#e8842c', '#b05a1e', 5);
    P.forme(x, r, [[1640, 860], [1830, 852], [1834, 884], [1644, 892]], '#f08a34', '#b05a1e', 5);
    [[1656, 890, 1646, 990], [1820, 884, 1832, 984], [1700, 890, 1712, 970], [1782, 886, 1772, 966]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 6, C.INK, 0.3));
    S.bande(x, r, 'dalle', { fill: '#e8ece2' });
    // la lumière : le néon froid du plafond, la vitrine qui découpe la nuit, le hublot qui luit
    P.lumiere(x, { ombre: '#1f3f4c', force: 0.24, haut: 0.35,
      feux: [{ x: 700, y: -40, r: 900, k: 0.9, c: '200,235,255', a: 0.18 }, { x: 1300, y: -40, r: 760, k: 0.8 }, { x: HX, y: HY, r: 260, k: 0.7, c: '180,220,255', a: 0.2 }, { x: 1670, y: 150, r: 300, k: 0.6, c: '255,110,150', a: 0.25 }, { x: 1035, y: 760, r: 760, sy: 0.2, k: 1 }] });
    S.fiche(x);
    S.enseigne(x, r, 'pierre', { fill: '#eef0e4' });
    S.cartel(x, r);
    P.vignette(x, 0.24, 940, 580, 780, 1380, '6,16,20');
  });
  // l'enseigne de la vitrine, à l'envers depuis dedans, qui grésille
  const neon = on => S.piece('neon_' + (on ? 'allume' : 'eteint'), 1470, 70, 400, 120, (x, r) => {
    if (on) P.halo(x, 1670, 128, 210, '255,90,140', 0.4, 0.4);
    x.save(); x.translate(1670, 128); x.scale(-1, 1); S.text(x, 'LAVERIE', 0, 0, 52, on ? '#ffd2e4' : '#6a3a52', { spacing: 8 }); x.restore();
    if (on) { x.save(); x.globalAlpha = 0.5; x.translate(1670, 128); x.scale(-1, 1); S.text(x, 'LAVERIE', 0, 0, 52, '#ff5c9a', { spacing: 8 }); x.restore(); }
  });
  S.calque({ frames: [neon(true), neon(false), neon(true), neon(false), neon(true)], durees: [4.6, 0.08, 0.12, 0.1, 1.6], sons: ['', 'neon', '', 'neon', ''], volume: 0.18 });
  // le linge qui tourne tout seul derrière le hublot : quatre images
  const linge = k => S.piece('linge_' + k, HX - HR, HY - HR, HR * 2, HR * 2, (x, r) => {
    x.save(); x.beginPath(); x.arc(HX, HY, HR - 3, 0, Math.PI * 2); x.clip();
    const a = k * Math.PI / 2, at = (d, rad) => [HX + Math.cos(a + d) * rad, HY + Math.sin(a + d) * rad];
    const pt = (d, rad, dx, dy) => { const p = at(d, rad); return [p[0] + dx, p[1] + dy]; };
    // une chemise bleue (manches et col), une serviette jaune rayée, une chaussette rouge : chacune tourne avec le tambour, et sur elle-même
    const rot = (d, rad, pts) => { const c = at(d, rad), q = a + d; return pts.map(p => [c[0] + p[0] * Math.cos(q) - p[1] * Math.sin(q), c[1] + p[0] * Math.sin(q) + p[1] * Math.cos(q)]); };
    K.shape(x, r, rot(0.6, 60, [[-22, -30], [-8, -24], [8, -24], [22, -30], [44, -10], [32, 2], [22, -6], [22, 30], [-22, 30], [-22, -6], [-32, 2], [-44, -10]]), C.BLUE, 3);
    K.shape(x, r, rot(0.6, 60, [[-8, -24], [0, -14], [8, -24]]), '#f4f1e6', 2);
    const ser = rot(2.5, 58, [[-34, -20], [34, -20], [34, 22], [-34, 22]]); K.shape(x, r, ser, C.YELLOW, 3);
    [-12, 6].forEach(d => K.line(x, r, rot(2.5, 58, [[-32, d], [32, d]]), 4, C.RED, 0.3));
    K.shape(x, r, rot(4.3, 56, [[-10, -30], [10, -30], [10, 8], [30, 14], [30, 30], [-10, 30]]), C.RED, 3);
    K.line(x, r, rot(4.3, 56, [[-10, -20], [10, -20]]), 3, '#f4f1e6', 0.3);
    x.globalAlpha = 0.35; K.blob(x, r, HX, HY, 20, 20, '#8ab0c4', 0);
    x.restore();
  }, { brut: 1 });
  S.calque({ frames: [0, 1, 2, 3].map(linge), durees: [0.14, 0.14, 0.14, 0.14] });
  // le reflet sur la vitre du hublot, par-dessus le linge
  const reflet = S.piece('reflet', HX - HR, HY - HR, HR * 2, HR * 2, (x, r) => { x.save(); x.globalAlpha = 0.5; x.strokeStyle = '#f4fbff'; x.lineWidth = 9; x.lineCap = 'round'; x.beginPath(); x.arc(HX, HY, HR - 22, Math.PI * 1.08, Math.PI * 1.42); x.stroke(); x.lineWidth = 5; x.beginPath(); x.arc(HX, HY, HR - 22, Math.PI * 1.5, Math.PI * 1.58); x.stroke(); x.restore(); }, { brut: 1 });
  S.calque({ frames: [reflet] });
  // la machine tremble un peu à l'essorage
  S.halo(HX, HY, 180, { c: 'froid', min: 0.35, T: 2.4 });
  // les bulles qui montent de la flaque et crèvent
  const bulles = S.piece('bulles', 180, 900, 240, 100, (x, r) => { [[220, 970, 9], [270, 950, 6], [330, 975, 11], [380, 958, 5]].forEach(q => { K.blob(x, r, q[0], q[1], q[2], q[2], 'rgba(230,248,255,0.6)', 2); x.save(); x.globalAlpha = 0.8; K.blob(x, r, q[0] - q[2] * 0.3, q[1] - q[2] * 0.3, q[2] * 0.25, q[2] * 0.25, '#ffffff', 0); x.restore(); }); });
  S.calque({ frames: [bulles], bob: 10, bobT: 2.2, alphaMin: 0, alphaT: 2.2 });
  S.bruit('goutte', 5.5, 0.2, 1.2);
};
