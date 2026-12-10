// Les lieux de la grande carte (Loïc, 10 déc. au soir : « change toutes ces interfaces », comme le Christ cosmique) : ce qu'ils partagent.
// Le Paradis vu de près : un ciel pâle, des nuages en bourrelets d'encre, un sol de nuage uni (calme sous la bande du Lecteur, y 1020 à 1075),
// et ses anges couverts d'yeux. Ce fichier ne déclare aucun lieu ; les lieux sont scenes/lieu_*.js. Sur la carte, pas de colonne des PV :
// chaque lieu appelle S.sansFiche().
window.CARTE = (() => {
  const CLOUD = '#f6f1e4', CLOUD2 = '#e6dccb';
  // une rangée de bourrelets, le bas rempli : le sol de nuage
  function nuage(S, x, y0, seed, o) {
    const { K } = S; o = o || {};
    const col = o.fill || CLOUD, x0 = o.x0 === undefined ? -40 : o.x0, x1 = o.x1 === undefined ? 1960 : o.x1, step = o.step || 150;
    const puffs = []; for (let i = 0, xx = x0; xx < x1 + step; i++, xx += step) puffs.push([xx + ((i * 37) % 50) - 25, y0 + ((i * 53) % 34) - 17, step * 0.68 + ((i * 29) % 40), 46 + ((i * 17) % 22)]);
    let r = K.rnd(seed); puffs.forEach(p => K.blob(x, r, p[0], p[1], p[2], p[3], col, o.lw || 4));
    r = K.rnd(seed); puffs.forEach(p => K.blob(x, r, p[0], p[1] + 3, p[2] - 6, p[3] - 6, col, 0));
    if (!o.open) { x.fillStyle = col; x.fillRect(x0 - 60, y0 + 14, x1 - x0 + 120, 1200); }
    // quelques ombres douces dans le nuage
    if (!o.flat) { x.save(); x.globalAlpha = 0.1; r = K.rnd(seed + 1); for (let i = 0; i < 9; i++) K.blob(x, r, x0 + r() * (x1 - x0), y0 + 70 + r() * 200, 120 + r() * 80, 14 + r() * 8, '#8a7f6a', 0); x.restore(); }
  }
  // le ciel et ses nuages lointains ; ground : le haut du sol de nuage
  function ciel(S, x, o) {
    const { K } = S; o = o || {};
    const ground = o.ground || 700;
    S.sky(x, 0, ground + 40, o.top || '#cdd8df', o.bottom || '#f1e8d4');
    const r = K.rnd(o.seed || 31);
    (o.far || [[150, 330, 0.7], [620, 250, 0.9], [1820, 300, 0.6]]).forEach(f => {
      x.save(); x.globalAlpha = 0.75;
      [[-60, 6, 70, 24], [0, -6, 80, 30], [64, 6, 64, 22]].forEach(p => K.blob(x, r, f[0] + p[0] * f[2], f[1] + p[1] * f[2], p[2] * f[2], p[3] * f[2], '#fbf8f0', 2.5));
      x.restore();
    });
    nuage(S, x, ground, o.seed || 31, { fill: o.cloud });
  }
  // un ange couvert d'yeux. cx, cy : le centre de la tête ; k : l'échelle ; o.open : 0 (fermés) à 1 ; o.dark : un ange de nuit
  function ange(S, x, r, cx, cy, k, o) {
    const { C, K } = S; o = o || {};
    const W = o.dark ? '#3a3646' : '#f7f2e6', H = o.dark ? '#2c2a33' : '#f1e6cf';
    x.save(); x.translate(cx, cy); x.scale(k, k);
    if (!o.noWings) [-1, 1].forEach(m => {
      K.shape(x, r, [[m * 24, 34], [m * 110, -46], [m * 168, -20], [m * 176, 52], [m * 140, 118], [m * 70, 128], [m * 34, 96]], W, 4);
      [0, 1, 2, 3].forEach(i => K.line(x, r, [[m * (54 + i * 26), 30 + i * 6], [m * (78 + i * 24), 110 + i * 2]], 2, C.INK, 0.4));
    });
    K.shape(x, r, [[-30, 38], [30, 38], [56, o.robe || 250], [-56, o.robe || 250]], W, 4);
    K.line(x, r, [[-8, 60], [-14, (o.robe || 250) - 10]], 1.6, C.INK, 0.3); K.line(x, r, [[10, 70], [16, (o.robe || 250) - 10]], 1.6, C.INK, 0.3);
    K.blob(x, r, 0, 0, 44, 46, H, 4);
    const eyes = o.eyes || [[0, -4, 15], [-25, -22, 8], [24, -20, 8], [-27, 16, 7.5], [27, 15, 7.5], [0, 28, 8], [-11, -36, 5], [12, -37, 5]];
    eyes.forEach(e => K.almond(x, r, e[0], e[1], e[2], e[2] * 0.62, o.iris || C.BLUE, 0, false, o.open === undefined ? 1 : o.open));
    if (!o.noHalo) K.ring(x, r, 0, -64, 40, 10, 31, 5, C.YELLOW, 3);
    x.restore();
  }
  // une étiquette de bois clouée (un petit écriteau dans le décor)
  function ecriteau(S, x, r, cx, cy, w, h, lines, o) {
    const { C, K } = S; o = o || {};
    if (o.post) K.line(x, r, [[cx, cy + h / 2], [cx, cy + h / 2 + o.post]], 8, '#5b3f2a', 0.2);
    K.shape(x, r, [[cx - w / 2, cy - h / 2], [cx + w / 2, cy - h / 2 + 2], [cx + w / 2 - 2, cy + h / 2], [cx - w / 2 + 2, cy + h / 2 - 2]], o.fill || C.CREAM, 4);
    lines.forEach((l, i) => S.text(x, l, cx, cy - (lines.length - 1) * 11 + i * 22, o.size || 15, o.color || C.INK, { spacing: 2, max: w - 20 }));
  }
  return { nuage, ciel, ange, ecriteau, CLOUD, CLOUD2 };
})();
