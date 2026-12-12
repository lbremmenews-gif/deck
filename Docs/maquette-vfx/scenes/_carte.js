// Les lieux de la grande carte (Loïc, 10 déc. au soir : « change toutes ces interfaces », comme le Christ cosmique) : ce qu'ils partagent.
// Le Paradis vu de près : un ciel pâle, des nuages en bourrelets d'encre, un sol de nuage uni (calme sous la bande du Lecteur, y 1020 à 1075),
// et ses anges couverts d'yeux. Ce fichier ne déclare aucun lieu ; les lieux sont scenes/lieu_*.js. Sur la carte, pas de colonne des PV :
// chaque lieu appelle S.sansFiche().
window.CARTE = (() => {
  const CLOUD = '#f6f1e4', CLOUD2 = '#e6dccb';
  // l'heure qu'il est au Paradis : le dégradé du ciel, la couleur des nuages, de leur ombre, de la lumière et de la nuit qu'on pose dessus
  const HEURES = {
    matin: { ciel: [[0, '#5f95c4'], [0.5, '#a9cfdc'], [0.82, '#f6e6bc'], [1, '#fbd596']], cloud: '#fbf6ea', loin: '#eef0e6', ombreN: '196,160,170', soleil: '255,232,160', nuit: '#34406a', force: 0.3 },
    soir: { ciel: [[0, '#4a3f86'], [0.42, '#b86f98'], [0.78, '#f6ae74'], [1, '#fbe09a']], cloud: '#fbecdc', loin: '#f3cdb8', ombreN: '170,100,130', soleil: '255,200,130', nuit: '#34204e', force: 0.36 },
    or: { ciel: [[0, '#b9742e'], [0.4, '#eebb58'], [0.8, '#fbe9b0'], [1, '#fff6d8']], cloud: '#fff5da', loin: '#fbe2a8', ombreN: '200,130,70', soleil: '255,240,180', nuit: '#5a2c14', force: 0.3 },
    gris: { ciel: [[0, '#6f7e90'], [0.55, '#b4bfc6'], [1, '#e6e2d6']], cloud: '#f1eee6', loin: '#d9dcdc', ombreN: '120,126,150', soleil: '240,240,230', nuit: '#232a3c', force: 0.36 },
    azur: { ciel: [[0, '#2f5f9e'], [0.5, '#7fb4d6'], [0.85, '#d6ecec'], [1, '#f6efd0']], cloud: '#fbf8ee', loin: '#e2eef0', ombreN: '130,160,200', soleil: '255,244,200', nuit: '#1c3464', force: 0.26 },
    nuit: { ciel: [[0, '#0a0e2c'], [0.55, '#27386a'], [1, '#66789f']], cloud: '#b9c2dc', loin: '#5d6e9c', ombreN: '30,40,90', soleil: '200,216,255', nuit: '#060a24', force: 0.5 },
    braise: { ciel: [[0, '#1c1426'], [0.5, '#5a2a3a'], [0.85, '#c2552f'], [1, '#f0a04a']], cloud: '#e6cdb6', loin: '#8a4a48', ombreN: '110,40,50', soleil: '255,150,90', nuit: '#16081a', force: 0.48 },
  };
  let HEURE = HEURES.matin, SOL = [450, 520];
  // une rangée de bourrelets, le bas rempli : le sol de nuage. Le dessus est clair, le ventre prend l'ombre ; d'autres crêtes plus près de nous.
  function nuage(S, x, y0, seed, o) {
    const { K, P } = S; o = o || {};
    const h = HEURE, col = o.fill || h.cloud, x0 = o.x0 === undefined ? -40 : o.x0, x1 = o.x1 === undefined ? 1960 : o.x1, step = o.step || 150;
    const rang = (yy, st, sd, lw, a) => {
      const puffs = []; for (let i = 0, xx = x0; xx < x1 + st; i++, xx += st) puffs.push([xx + ((i * 37 + sd) % 50) - 25, yy + ((i * 53 + sd) % 34) - 17, st * 0.68 + ((i * 29) % 40), (46 + ((i * 17) % 22)) * st / 150]);
      let r = K.rnd(sd); x.save(); x.globalAlpha = a; puffs.forEach(p => K.blob(x, r, p[0], p[1], p[2], p[3], col, lw)); x.restore();
      r = K.rnd(sd); puffs.forEach(p => K.blob(x, r, p[0], p[1] + 3, p[2] - 6, p[3] - 6, col, 0));
      // le dessus de chaque bourrelet prend la lumière
      x.save(); x.globalCompositeOperation = 'screen'; puffs.forEach(p => { const g = x.createRadialGradient(p[0], p[1] - p[3] * 0.5, 0, p[0], p[1] - p[3] * 0.5, p[2] * 0.9); g.addColorStop(0, 'rgba(' + h.soleil + ',0.3)'); g.addColorStop(1, 'rgba(' + h.soleil + ',0)'); x.fillStyle = g; x.fillRect(p[0] - p[2], p[1] - p[3] * 1.2, p[2] * 2, p[3] * 1.4); }); x.restore();
    };
    rang(y0, step, seed, o.lw || 4, 1);
    if (!o.open) {
      const g = x.createLinearGradient(0, y0, 0, 1080); g.addColorStop(0, col); g.addColorStop(1, P.mix(col, '#' + h.ombreN.split(',').map(v => (+v).toString(16).padStart(2, '0')).join(''), 0.42));
      x.fillStyle = g; x.fillRect(x0 - 60, y0 + 14, x1 - x0 + 120, 1200);
      if (!o.flat) [[150, 210, 3], [330, 290, 7]].forEach(q => { const yy = y0 + q[0]; if (yy > 950) return;
        const sh = x.createLinearGradient(0, yy - 130, 0, yy + 10); sh.addColorStop(0, 'rgba(' + h.ombreN + ',0)'); sh.addColorStop(1, 'rgba(' + h.ombreN + ',0.4)'); x.fillStyle = sh; x.fillRect(x0 - 60, yy - 130, x1 - x0 + 120, 140);
        rang(yy, q[1], seed + q[2], 3, 0.4);
        const g2 = x.createLinearGradient(0, yy, 0, 1080); g2.addColorStop(0, col); g2.addColorStop(1, P.mix(col, '#' + h.ombreN.split(',').map(v => (+v).toString(16).padStart(2, '0')).join(''), 0.42)); x.fillStyle = g2; x.fillRect(x0 - 60, yy + 16, x1 - x0 + 120, 1200); });
    }
  }
  // le ciel du Paradis : un soleil bas derrière le sujet, ses rais, des bancs de nuages de plus en plus près, une colonnade très loin
  // o.heure : matin, soir, or, gris, azur, nuit, braise ; o.sx, o.sy : le soleil ; ground : le haut du sol de nuage
  function ciel(S, x, o) {
    const { K, P } = S; o = o || {};
    const ground = o.ground || 700, h = HEURE = HEURES[o.heure] || HEURES.matin, r = K.rnd(o.seed || 31);
    const sx = o.sx === undefined ? 450 : o.sx, sy = o.sy === undefined ? ground - 190 : o.sy; SOL = [sx, sy];
    P.ciel(x, 0, ground + 60, h.ciel);
    if (o.heure === 'nuit' || o.heure === 'braise') P.etoiles(x, r, 150, 0, 0, 1920, ground - 150);
    // le soleil (ou la lune) et sa gloire
    P.lueur(x, sx, sy, 760, h.soleil, 0.5); P.lueur(x, sx, sy, 300, '255,255,240', 0.55);
    for (let i = 0; i < 11; i++) { const a = -Math.PI * (0.06 + i * 0.088) - 0.02 + (r() - 0.5) * 0.05, w = 0.035 + r() * 0.03, L = 1500; P.rayon(x, [[sx, sy], [sx + Math.cos(a - w) * L, sy + Math.sin(a - w) * L], [sx + Math.cos(a + w) * L, sy + Math.sin(a + w) * L]], h.soleil, 0.1 + r() * 0.08, 14, [sx, sy, sx + Math.cos(a) * 900, sy + Math.sin(a) * 900]); }
    K.blob(x, r, sx, sy, 62, 62, o.heure === 'nuit' ? '#eef0e0' : '#fff6cf', 3);
    // les bancs lointains, noyés dans l'air
    const far = o.far || [[1700, ground - 250, 560, 150], [960, ground - 290, 420, 110], [120, ground - 240, 460, 130], [1330, ground - 120, 620, 150], [620, ground - 90, 520, 120], [-20, ground - 80, 420, 110]];
    far.forEach((f, i) => { if (i === 3) P.brume(x, ground - 420, ground + 20, P.tri(h.ciel[h.ciel.length - 1][1]), 0, 0.35); P.cumulus(x, r, f[0], f[1], f[2], f[3], i < 3 ? h.loin : P.mix(h.loin, h.cloud, 0.6), i < 3 ? 2.5 : 3.2, { ventre: h.ombreN, ventreA: 0.5 }); });
    // très loin, posée sur un banc : une colonnade. Le Paradis est grand.
    if (!o.nu) { const cx = o.loinX || 1330, cy = ground - 262; x.save(); x.globalAlpha = 0.55; [-48, -24, 0, 24, 48].forEach(d => K.shape(x, r, [[cx + d - 5, cy], [cx + d + 5, cy], [cx + d + 5, cy - 54], [cx + d - 5, cy - 54]], h.loin, 1.6)); K.shape(x, r, [[cx - 62, cy - 54], [cx + 62, cy - 54], [cx, cy - 84]], h.loin, 1.6); x.restore(); }
    P.brume(x, ground - 200, ground + 40, P.tri(h.ciel[h.ciel.length - 1][1]), 0, 0.4);
    nuage(S, x, ground, o.seed || 31, { fill: o.cloud });
  }
  // la lumière du lieu, à poser après le décor et avant la feuille du texte : l'ombre du soir partout, sauf autour du sujet (cx, cy)
  function lumiere(S, x, o) {
    const { P } = S; o = o || {}; const h = HEURE;
    P.lumiere(x, { ombre: o.ombre || h.nuit, force: o.force === undefined ? h.force : o.force, feux: [{ x: o.cx === undefined ? 450 : o.cx, y: o.cy === undefined ? 620 : o.cy, r: o.r || 760, k: 1 }, { x: SOL[0], y: SOL[1], r: 620, k: 0.9, c: h.soleil, a: 0.16 }, { x: 1313, y: 560, r: 760, k: 0.7 }].concat(o.feux || []) });
    P.vignette(x, o.vignette === undefined ? 0.4 : o.vignette, 760, 560, 700, 1350, P.tri(o.ombre || h.nuit));
  }
  // la vie du lieu : les rais du soleil qui respirent, un nuage qui passe, la poussière d'or
  function vie(S, o) {
    o = o || {}; const sx = o.sx === undefined ? 450 : o.sx, sy = o.sy === undefined ? (o.ground || 700) - 190 : o.sy;
    if (!o.sansRais) S.partage('scene_rais', sx - 620, sy - 620, 1240, 1240, { alphaMin: 0.35, alphaT: 7, rot: 5, rotT: 23 });
    if (!o.sansNuage) S.partage('scene_nuage', 60, o.nuageY === undefined ? 66 : o.nuageY, 250, 94, { bx: 260, bobT: 47, alphaMin: 0.75, alphaT: 11, phase: o.phase || 0 });
    S.partage('scene_poudre', 40, 260, 820, 700, { bob: 26, bobT: 13, bx: 30, alphaMin: 0.35, alphaT: 5 });
    S.partage('scene_poudre', 120, 200, 700, 640, { bob: -30, bobT: 17, bx: -24, alphaMin: 0.2, alphaT: 7, phase: 3 });
  }
  // un ange couvert d'yeux. cx, cy : le centre de la tête ; k : l'échelle ; o.open : 0 (fermés) à 1 ; o.dark : un ange de nuit
  function ange(S, x, r, cx, cy, k, o) {
    const { C, K } = S; o = o || {};
    const W = o.dark ? '#3a3646' : '#f7f2e6', H = o.dark ? '#2c2a33' : '#f1e6cf';
    x.save(); x.translate(cx, cy); x.scale(k, k);
    if (!o.noWings) [-1, 1].forEach(m => {
      S.P.forme(x, r, [[m * 24, 34], [m * 110, -46], [m * 168, -20], [m * 176, 52], [m * 140, 118], [m * 70, 128], [m * 34, 96]], W, o.dark ? '#22202c' : '#d6cfe0', 4);
      [0, 1, 2, 3].forEach(i => K.line(x, r, [[m * (54 + i * 26), 30 + i * 6], [m * (78 + i * 24), 110 + i * 2]], 2, C.INK, 0.4));
    });
    S.P.forme(x, r, [[-30, 38], [30, 38], [56, o.robe || 250], [-56, o.robe || 250]], W, o.dark ? '#22202c' : '#cfc6da', 4);
    K.line(x, r, [[-8, 60], [-14, (o.robe || 250) - 10]], 1.6, C.INK, 0.3); K.line(x, r, [[10, 70], [16, (o.robe || 250) - 10]], 1.6, C.INK, 0.3);
    K.blob(x, r, 0, 0, 44, 46, H, 4);
    const eyes = o.eyes || [[0, -4, 15], [-25, -22, 8], [24, -20, 8], [-27, 16, 7.5], [27, 15, 7.5], [0, 28, 8], [-11, -36, 5], [12, -37, 5]];
    eyes.forEach(e => K.almond(x, r, e[0], e[1], e[2], e[2] * 0.62, o.iris || C.BLUE, 0, false, o.open === undefined ? 1 : o.open));
    if (!o.noHalo) S.P.halo(x, 0, -64, 90, '255,226,130', 0.55, 0.5);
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
  // un aplat à plusieurs couleurs le long d'un axe g = [x0, y0, x1, y1] (le métal, le bois rond, le velours) ; l'encre par-dessus
  function reflet(S, x, r, pts, stops, g, lw) {
    S.K.wobblyPath(x, pts, r, 2.2, true);
    const gr = x.createLinearGradient(g[0], g[1], g[2], g[3]); stops.forEach((c, i) => gr.addColorStop(i / (stops.length - 1), c));
    x.fillStyle = gr; x.fill(); if (lw) { x.lineWidth = lw; x.strokeStyle = S.C.INK; x.lineJoin = 'round'; x.lineCap = 'round'; x.stroke(); }
  }
  const BOIS = ['#3e2a1c', '#8a6240', '#5b3f2a'], OR = ['#fff0a6', '#f0c552', '#a87a22'], METAL = ['#6d747e', '#f4f6f8', '#aab1ba', '#5a616a'];
  return { reflet, BOIS, OR, METAL, heure: n => { HEURE = HEURES[n] || HEURES.matin; SOL = [440, -400]; return HEURE; }, nuage, ciel, lumiere, vie, ange, ecriteau, CLOUD, CLOUD2, HEURES };
})();
