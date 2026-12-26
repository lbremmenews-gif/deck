// Les lieux de la grande carte (Loïc, 10 déc. au soir : « change toutes ces interfaces », comme le Christ cosmique) : ce qu'ils partagent.
// Le Paradis vu de près : un ciel pâle, des nuages en bourrelets d'encre, un sol de nuage uni (calme sous la bande du Lecteur, y 1020 à 1075),
// et ses anges couverts d'yeux. Ce fichier ne déclare aucun lieu ; les lieux sont scenes/lieu_*.js. Sur la carte, pas de colonne des PV :
// chaque lieu appelle S.sansFiche().
window.CARTE = (() => {
  const CLOUD = '#f6f1e4', CLOUD2 = '#e6dccb';
  // l'heure qu'il est au Paradis : le dégradé du ciel, la couleur des nuages, de leur ombre, de la lumière et de la nuit qu'on pose dessus
  const HEURES = {
    matin: { ciel: [[0, '#5f95c4'], [0.5, '#a9cfdc'], [0.82, '#f6e6bc'], [1, '#fbd596']], cloud: '#fbf6ea', loin: '#eef0e6', ombreN: '196,160,170', soleil: '255,232,160', nuit: '#34406a', force: 0.18 },
    soir: { ciel: [[0, '#4a3f86'], [0.42, '#b86f98'], [0.78, '#f6ae74'], [1, '#fbe09a']], cloud: '#fbecdc', loin: '#f3cdb8', ombreN: '170,100,130', soleil: '255,200,130', nuit: '#44286a', force: 0.2 },
    or: { ciel: [[0, '#b9742e'], [0.4, '#eebb58'], [0.8, '#fbe9b0'], [1, '#fff6d8']], cloud: '#fff5da', loin: '#fbe2a8', ombreN: '200,130,70', soleil: '255,240,180', nuit: '#7a3c1c', force: 0.18 },
    gris: { ciel: [[0, '#5a7cb0'], [0.5, '#a8b4dc'], [0.82, '#ecccd4'], [1, '#fbe2c0']], cloud: '#f8f2ec', loin: '#dcdcec', ombreN: '140,134,186', soleil: '255,240,214', nuit: '#343a6a', force: 0.2 },
    azur: { ciel: [[0, '#2f5f9e'], [0.5, '#7fb4d6'], [0.85, '#d6ecec'], [1, '#f6efd0']], cloud: '#fbf8ee', loin: '#e2eef0', ombreN: '130,160,200', soleil: '255,244,200', nuit: '#28488c', force: 0.16 },
    nuit: { ciel: [[0, '#1c2660'], [0.55, '#3c58a4'], [1, '#8ca4dc']], cloud: '#c8d2ee', loin: '#7488c4', ombreN: '60,70,150', soleil: '216,228,255', nuit: '#141c50', force: 0.24, air: 0.3 },
    braise: { ciel: [[0, '#4c2458'], [0.45, '#a8404c'], [0.8, '#ec7c3c'], [1, '#fbc464']], cloud: '#f8dcc4', loin: '#d47c6c', ombreN: '170,70,90', soleil: '255,190,110', nuit: '#401440', force: 0.22, air: 0.16 },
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
        const g2 = x.createLinearGradient(0, yy + 16, 0, 1080); g2.addColorStop(0, col); g2.addColorStop(1, P.mix(col, '#' + h.ombreN.split(',').map(v => (+v).toString(16).padStart(2, '0')).join(''), 0.42)); x.fillStyle = g2; x.fillRect(x0 - 60, yy + 16, x1 - x0 + 120, 1200); });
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
    if (!o.nu && o.ville === 0) { const cx = o.loinX || 1330, cy = ground - 262; x.save(); x.globalAlpha = 0.55; [-48, -24, 0, 24, 48].forEach(d => K.shape(x, r, [[cx + d - 5, cy], [cx + d + 5, cy], [cx + d + 5, cy - 54], [cx + d - 5, cy - 54]], h.loin, 1.6)); K.shape(x, r, [[cx - 62, cy - 54], [cx + 62, cy - 54], [cx, cy - 84]], h.loin, 1.6); x.restore(); }
    P.brume(x, ground - 200, ground + 40, P.tri(h.ciel[h.ciel.length - 1][1]), 0, 0.4);
    nuage(S, x, ground, o.seed || 31, { fill: o.cloud });
    const bas = o.rapport || S.vue() === 'info';   // un compte rendu : sa feuille s'arrête à mi-hauteur, le quartier se tient dessous
    if (o.ville !== 0) ville(S, x, o.ville === undefined ? (o.seed || 31) % 3 : o.ville, o.villeX || (bas ? 1700 : 1748), o.villeY || (bas ? 990 : Math.min(ground + 96, 880)));
  }
  // un quartier du Paradis, à droite de la colonne des textes : 0 le temple à l'œil et sa coupole d'or, 1 la grille et son escalier, 2 deux îles qui flottent
  function ville(S, x, genre, bx, by) {
    const { C, K, P } = S, h = HEURE, r = K.rnd(400 + genre), t = c => P.mix(c, h.loin, h.air || 0.08);
    const f = (pts, a, b, lw) => P.forme(x, r, pts.map(q => [bx + q[0], by + q[1]]), t(a), t(b), lw === undefined ? 5 : lw), bl = (cx, cy, rx, ry, c, lw) => K.blob(x, r, bx + cx, by + cy, rx, ry, t(c), lw), li = (pts, lw, c) => K.line(x, r, pts.map(q => [bx + q[0], by + q[1]]), lw, c || C.INK, 0.4);
    const PIERRE = ['#fff6e2', '#dcc4cc'], TOIT = ['#e2543c', '#a02c38'], DORE = ['#ffdc6c', '#d8922c'], BLEU = ['#4488cc', '#24508c'], VERT = ['#4f9a68', '#24604c'];
    const oeil = (cx, cy, w) => { x.save(); K.almond(x, r, bx + cx, by + cy, w, w * 0.56, C.BLUE, 0, false, 1); x.restore(); };
    const cypres = (cx, y, H) => { li([[cx, y], [cx, y - 16]], 7); f([[cx - H * 0.14, y - 14], [cx - H * 0.17, y - H * 0.34], [cx - H * 0.07, y - H * 0.8], [cx, y - H], [cx + H * 0.08, y - H * 0.78], [cx + H * 0.17, y - H * 0.34], [cx + H * 0.14, y - 14]], VERT[0], VERT[1]); };
    const fanion = (cx, y, H, c) => { li([[cx, y], [cx, y - H]], 5); K.shape(x, r, [[bx + cx + 3, by + y - H], [bx + cx + 50, by + y - H + 12], [bx + cx + 3, by + y - H + 26]], t(c), 4); };
    const colonne = (cx, y, H, w) => { f([[cx - w, y], [cx - w * 0.84, y - H], [cx + w * 0.84, y - H], [cx + w, y]], PIERRE[0], PIERRE[1], 4.5); li([[cx - w * 0.25, y - 6], [cx - w * 0.2, y - H + 6]], 2); f([[cx - w * 1.4, y - H + 2], [cx + w * 1.4, y - H + 2], [cx + w * 1.4, y - H - 11], [cx - w * 1.4, y - H - 11]], PIERRE[0], PIERRE[1], 4); f([[cx - w * 1.4, y + 6], [cx + w * 1.4, y + 6], [cx + w * 1.4, y - 7], [cx - w * 1.4, y - 7]], PIERRE[0], PIERRE[1], 4); };
    P.ombre(x, bx, by + 12, 230, 22, 0.3, P.mix('#806090', h.nuit, 0.3));
    if (genre === 0) {
      // la coupole d'or derrière, deux tours, puis le temple
      [[-128, 330, '#c2412b'], [128, 356, '#2a55a4']].forEach(q => { f([[q[0] - 34, -30], [q[0] - 30, -q[1]], [q[0] + 30, -q[1]], [q[0] + 34, -30]], PIERRE[0], PIERRE[1]); f([[q[0] - 42, -q[1] + 4], [q[0], -q[1] - 78], [q[0] + 42, -q[1] + 4]], TOIT[0], TOIT[1]); if (q[0] > 0) fanion(q[0], -q[1] - 74, 56, q[2]); K.shape(x, r, P.archePts(bx + q[0], by - q[1] + 78, 17, 48, 1), t('#5a4a8c'), 4); });
      { const d = [[-86, -262]]; for (let i = 0; i <= 14; i++) { const a = Math.PI - i / 14 * Math.PI; d.push([Math.cos(a) * 86, -262 - Math.sin(a) * 96]); } f(d, DORE[0], DORE[1], 6); [-40, 0, 40].forEach(a => li([[a * 1.5, -264], [a * 0.9, -326], [0, -356]], 2.5)); li([[0, -356], [0, -394]], 6); bl(0, -400, 11, 11, '#ffdc6c', 4); }
      f([[-120, -262], [120, -262], [120, -234], [-120, -234]], PIERRE[0], PIERRE[1]); f([[-134, -196], [0, -268], [134, -196]], TOIT[0], TOIT[1], 6); f([[-96, -204], [0, -254], [96, -204]], PIERRE[0], PIERRE[1], 4); oeil(0, -220, 25);
      f([[-116, -170], [116, -170], [116, -28], [-116, -28]], '#7a6cb0', '#4a3c80', 4); K.shape(x, r, P.archePts(bx, by - 28, 40, 110, 1), t('#ffe49a'), 4.5); [-104, -58, 58, 104].forEach(cx => colonne(cx, -34, 130, 12)); f([[-140, -196], [140, -196], [140, -172], [-140, -172]], PIERRE[0], PIERRE[1]);
      [[168, 0], [154, 14], [140, 28]].forEach(q => f([[-q[0], -q[1]], [q[0], -q[1]], [q[0], -q[1] + 16], [-q[0], -q[1] + 16]], PIERRE[0], PIERRE[1], 4.5)); cypres(-160, 6, 150); cypres(160, 6, 128);
    } else if (genre === 1) {
      // la grille : deux piliers, deux vantaux d'or, l'arc et son œil ; l'escalier descend vers nous
      cypres(-168, -40, 190); cypres(172, -40, 214);
      f([[-86, -60], [-86, -300], [86, -300], [86, -60]], '#fff0c0', '#f8c87c', 0); K.rays(x, r, bx, by - 180, 30, 60, 92, 14, t('#ffdc6c'), t('#ffdc6c'), 0);
      for (let i = -3; i <= 3; i++) { const cx = i * 26, H = 300 + 34 * Math.cos(i / 3 * 1.35); li([[cx, -62], [cx, -H]], 9); li([[cx, -64], [cx, -H + 3]], 4.5, t('#f8c84c')); K.blob(x, r, bx + cx, by - H - 6, 6.5, 8, t('#ffdc6c'), 3); }
      [-120, -250].forEach(y => { li([[-88, y], [88, y]], 11); li([[-86, y], [86, y]], 5.5, t('#f8c84c')); }); [-46, 46].forEach(cx => { K.ring(x, r, bx + cx, by - 186, 27, 27, 18, 18, t('#f8c84c'), 3.5); }); bl(-8, -160, 5, 5, '#c2412b', 3); bl(8, -160, 5, 5, '#c2412b', 3);
      [-114, 114].forEach(cx => { f([[cx - 28, -46], [cx - 25, -310], [cx + 25, -310], [cx + 28, -46]], PIERRE[0], PIERRE[1], 6); [-110, -174, -238].forEach(y => li([[cx - 25, y], [cx + 25, y]], 2.5)); f([[cx - 38, -308], [cx + 38, -308], [cx + 38, -330], [cx - 38, -330]], PIERRE[0], PIERRE[1]); bl(cx, -356, 26, 26, '#ffdc6c', 5); oeil(cx, -356, 15); });
      for (let k = 0; k < 5; k++) { const w = 104 + k * 17, y = -52 + k * 17; f([[-w, y], [w, y], [w + 6, y + 19], [-w - 6, y + 19]], PIERRE[0], PIERRE[1], 4.5); } f([[-26, -52], [26, -52], [44, 34], [-44, 34]], TOIT[0], TOIT[1], 4); [-33, -16, 1, 18].forEach((y, k) => li([[-28 - k * 4, y], [28 + k * 4, y]], 2.5));
    } else {
      // deux îles : une chapelle bleue et son jardin ; plus haut, un kiosque ; une cascade tombe dans les nuages
      const ile = (cx, y, w, H) => { f([[cx - w, y], [cx - w * 0.72, y + H * 0.42], [cx - w * 0.3, y + H * 0.66], [cx - w * 0.08, y + H], [cx + w * 0.26, y + H * 0.6], [cx + w * 0.66, y + H * 0.46], [cx + w, y]], '#c88c70', '#7c4c70', 6); f([[cx - w - 8, y + 8], [cx - w * 0.7, y - 15], [cx, y - 21], [cx + w * 0.7, y - 15], [cx + w + 8, y + 8], [cx + w * 0.5, y + 19], [cx, y + 13], [cx - w * 0.5, y + 21]], '#8cc470', '#4f9a68', 5); };
      ile(-6, -128, 166, 158); f([[-120, -118], [-96, -118], [-90, 10], [-126, 10]], '#d4f0fa', '#8cc8e8', 4); li([[-108, -108], [-108, -6]], 2.5, '#ffffff');
      cypres(-74, -140, 116); cypres(136, -136, 92); f([[-40, -144], [-40, -244], [74, -244], [74, -144]], PIERRE[0], PIERRE[1]); f([[-56, -240], [17, -312], [90, -240]], BLEU[0], BLEU[1], 6); K.shape(x, r, P.archePts(bx + 17, by - 144, 19, 58, 1), t('#5a3448'), 4.5); K.ring(x, r, bx + 17, by - 258, 13, 13, 6, 6, t('#ffdc6c'), 3); li([[17, -312], [17, -350]], 6); li([[4, -336], [30, -336]], 6); [-20, 54].forEach(q => bl(q, -196, 9, 13, '#ffdc6c', 4));
      ile(66, -424, 88, 84); [22, 66, 110].forEach(cx => colonne(cx, -438, 66, 7)); { const d = []; for (let i = 0; i <= 12; i++) { const a = Math.PI - i / 12 * Math.PI; d.push([66 + Math.cos(a) * 62, -514 - Math.sin(a) * 46]); } f(d, DORE[0], DORE[1], 5); } bl(66, -566, 8, 8, '#e2543c', 4);
    }
    // des nuages au pied : le quartier est posé dessus
    const fl = [[-170, 26, 170, 46], [150, 30, 190, 50], [-20, 44, 210, 46]]; fl.forEach(q => P.cumulus(x, r, bx + q[0], by + q[1], q[2], q[3], h.cloud, 4, { ventre: h.ombreN, ventreA: 0.4 }));
  }
  // la lumière du lieu, à poser après le décor et avant la feuille du texte : l'ombre du soir partout, sauf autour du sujet (cx, cy)
  function lumiere(S, x, o) {
    const { P } = S; o = o || {}; const h = HEURE;
    P.lumiere(x, { ombre: o.ombre || h.nuit, force: o.force === undefined ? h.force : o.force, feux: [{ x: o.cx === undefined ? 450 : o.cx, y: o.cy === undefined ? 620 : o.cy, r: o.r || 760, k: 1 }, { x: SOL[0], y: SOL[1], r: 620, k: 0.9, c: h.soleil, a: 0.16 }, { x: 1313, y: 560, r: 760, k: 0.7 }].concat(o.feux || []) });
    P.vignette(x, o.vignette === undefined ? 0.2 : o.vignette, 760, 560, 700, 1350, P.tri(o.ombre || h.nuit));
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
  return { ville, reflet, BOIS, OR, METAL, heure: n => { HEURE = HEURES[n] || HEURES.matin; SOL = [440, -400]; return HEURE; }, nuage, ciel, lumiere, vie, ange, ecriteau, CLOUD, CLOUD2, HEURES };
})();
