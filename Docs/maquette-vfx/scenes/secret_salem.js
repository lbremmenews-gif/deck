// Le Hangar, zone secrète de Salem (« ILS EN ONT RÉCUPÉRÉ UN. ILS L'ONT OUVERT. ») : un hangar de tôle, ses projecteurs, et sous une bâche une roue d'yeux.
// Une veste est épinglée au mur, bras en croix. Les réponses : les bocaux (les vider), la bâche (la soulever), la porte ouverte sur le désert (sortir).
window.SCENES = window.SCENES || {};
window.SCENES.secret_salem = S => {
  const { C, K, P } = S, R = (x, r, x0, y0, x1, y1, c0, c1, lw) => P.forme(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], c0, c1, lw);
  S.layout('objets'); S.sansFiche();
  S.decor((x, r) => {
    // la tôle ondulée, verte d'armée, sous une grande charpente
    P.ciel(x, 0, 820, [[0, '#b8c49a'], [1, '#8aa088']]); for (let i = 0; i < 40; i++) { x.save(); x.globalAlpha = i % 2 ? 0.12 : 0.06; x.fillStyle = i % 2 ? '#233028' : '#ffffff'; x.fillRect(i * 48, 0, 48, 820); x.restore(); }
    [0, 330, 1000, 1640].forEach(px => { K.line(x, r, [[px + 20, 0], [px + 20, 820]], 24, C.INK, 0.8); K.line(x, r, [[px + 20, 0], [px + 20, 820]], 13, '#d86a3c', 0.8); });
    K.line(x, r, [[-10, 118], [1930, 118]], 32, C.INK, 0.8); K.line(x, r, [[-10, 118], [1930, 118]], 20, '#d86a3c', 0.8); K.line(x, r, [[-10, 20], [1930, 20]], 14, C.INK, 0.8); for (let i = 0; i < 16; i++) K.line(x, r, [[i * 124, i % 2 ? 20 : 104], [i * 124 + 124, i % 2 ? 104 : 20]], 9, C.INK, 0.6);
    P.dallage(x, r, 820, 1080, 480, { c0: '#d8cfae', c1: '#a8a48c', n: 12, rows: 3, uni: 1, air: '60,60,50', airA: 0.2 });
    // la bande jaune et noire au sol
    P.dans(x, r, [[-20, 1010], [1940, 1010], [1940, 1052], [-20, 1052]], 5, () => { x.fillStyle = '#f2c14a'; x.fillRect(-20, 1000, 1980, 60); for (let i = 0; i < 34; i++) K.shape(x, r, [[i * 60, 1056], [i * 60 + 30, 1056], [i * 60 + 58, 1006], [i * 60 + 28, 1006]], '#2a2438', 0); });
    // les deux projecteurs
    [[330, 1], [640, -1]].forEach(q => { K.line(x, r, [[q[0], 120], [q[0], 170]], 8, C.INK, 0.3); P.forme(x, r, [[q[0] - 30, 168], [q[0] + 30, 168], [q[0] + 58, 226], [q[0] - 58, 226]], '#3a4a58', '#222c38', 5); K.shape(x, r, K.ellipsePts(q[0], 228, 56, 13, 24), '#fff6cc', 4); });
    // la veste épinglée, bras en croix, avec ses étiquettes
    P.forme(x, r, [[396, 268], [494, 268], [528, 296], [660, 290], [664, 344], [542, 356], [538, 520], [352, 520], [348, 356], [226, 344], [230, 290], [362, 296]], '#5a4f86', '#3a3260', 6);
    K.shape(x, r, [[412, 268], [478, 268], [446, 316]], '#fbf4e2', 4); K.line(x, r, [[446, 316], [446, 518]], 4, C.INK, 0.3); [360, 410, 460].forEach(y => K.blob(x, r, 458, y, 5, 5, '#f2c14a', 2)); [[236, 316], [654, 316], [446, 262]].forEach(q => K.blob(x, r, q[0], q[1], 10, 10, C.RED, 3));
    [[300, 340, -0.1], [590, 340, 0.12], [386, 440, 0.06]].forEach(q => { x.save(); x.translate(q[0], q[1]); x.rotate(q[2]); P.forme(x, r, [[-24, 0], [24, 0], [24, 32], [-24, 32]], '#fbf4e2', '#e0d0ac', 3); K.line(x, r, [[-14, 11], [14, 11]], 2.6, C.RED, 0.2); K.line(x, r, [[-14, 21], [10, 21]], 2.2, C.INK, 0.2); x.restore(); });
    // à droite : des caisses, une pancarte
    P.ombre(x, 1770, 934, 170, 14, 0.4); [[1650, 760, 1890, 930, '#c08250'], [1690, 610, 1860, 758, '#d29a5c']].forEach(q => { R(x, r, q[0], q[1], q[2], q[3], q[4], '#8a5634', 6); K.line(x, r, [[q[0] + 8, q[1] + 8], [q[2] - 8, q[3] - 8]], 9, '#8a5634', 0.5); K.shape(x, r, [[q[0] + 18, q[1] + 18], [q[2] - 18, q[1] + 18], [q[2] - 18, q[3] - 18], [q[0] + 18, q[3] - 18]], null, 3.5); });
    x.save(); x.translate(1772, 850); x.rotate(-0.06); S.text(x, 'FRAGILE', 0, 0, 36, C.CREAM, { spacing: 3 }); x.restore();
    R(x, r, 1700, 240, 1896, 384, '#fbf4e2', '#e0d0ac', 6); S.text(x, 'ICI, IL N’Y A', 1798, 286, 21, C.INK, { spacing: 1 }); S.text(x, 'RIEN', 1798, 334, 46, C.RED, { spacing: 5 });
    P.lumiere(x, { ombre: '#1c2030', force: 0.3, flou: 30, feux: [{ x: 440, y: 620, r: 720, k: 1, c: '255,240,190', a: 0.12 }, { x: 1300, y: 540, r: 800, k: 0.85 }], formes: [c => { P.poly(c, [[276, 228], [384, 228], [550, 960], [40, 960]], '#fff'); P.poly(c, [[586, 228], [694, 228], [900, 960], [380, 960]], '#fff'); }] });
    [[276, 384, 40, 550], [586, 694, 380, 900]].forEach(q => P.rayon(x, [[q[0], 230], [q[1], 230], [q[3], 960], [q[2], 960]], '255,246,204', 0.16, 14));
    P.vignette(x, 0.3, 900, 540, 780, 1400, '26,26,40');
  });
  // la bâche : dessous, la roue d'yeux ; un œil s'ouvre de temps en temps
  const bache = k => S.piece('bache_' + k, 230, 520, 500, 430, (x, r) => { P.ombre(x, 480, 934, 230, 18, 0.45);
    P.forme(x, r, [[362, 930], [372, 846], [420, 800], [560, 800], [606, 846], [616, 930]], '#2a2040', '#1a1428', 5); K.shape(x, r, [[372, 926], [388, 862], [586, 862], [604, 926]], '#e0ac35', 5); [[430, 896, 24], [488, 896, 26], [548, 896, 24]].forEach((q, i) => P.oeil(x, r, q[0], q[1], q[2], ['#c2412b', '#3566b8', '#5e8c61'][i], k && i === 1 ? 1 : i === 1 ? 0.03 : k ? 0.6 : 0.03, { lw: 4 }));
    P.forme(x, r, [[250, 932], [270, 760], [322, 640], [400, 566], [486, 544], [574, 566], [650, 640], [700, 760], [716, 932], [640, 936], [606, 852], [540, 816], [436, 816], [380, 852], [344, 936]], '#3f78c4', '#264c8c', 7);
    [[[400, 580], [350, 740], [318, 920]], [[450, 560], [430, 690], [420, 800]], [[520, 560], [536, 690], [560, 806]], [[580, 584], [640, 740], [676, 920]]].forEach(q => K.line(x, r, q, 4, C.INK, 0.8)); [[290, 700], [676, 700]].forEach(q => K.ring(x, r, q[0], q[1], 9, 9, 3, 3, '#e0ac35', 2.5)); });
  S.objet({ option: 1, piece: bache(0), bob: 2, bobT: 3.2, son: 'souffle' });
  S.calque({ frames: ['', bache(1), ''], durees: [4.4, 1.1, 1.8], bob: 2, bobT: 3.2 });
  // les bocaux : un œil dans chacun, sur une desserte
  const boc = S.piece('bocaux', 30, 610, 200, 340, (x, r) => { P.ombre(x, 130, 940, 90, 10, 0.4); [54, 206].forEach(q => K.line(x, r, [[q, 780], [q, 934]], 9, C.INK, 0.3)); K.line(x, r, [[54, 880], [206, 880]], 8, C.INK, 0.3); R(x, r, 40, 770, 220, 794, '#cfd6de', '#7a8894', 5);
    [[82, 0], [178, 1]].forEach((q, i) => { const cx = q[0]; P.forme(x, r, [[cx - 38, 768], [cx - 40, 676], [cx - 28, 654], [cx + 28, 654], [cx + 40, 676], [cx + 38, 768]], i ? '#bfe8d0' : '#f6d8c0', i ? '#6ab894' : '#e09a78', 5); P.oeil(x, r, cx, 718, 24, i ? '#c2412b' : '#3566b8', 1, { lw: 4 }); R(x, r, cx - 33, 632, cx + 33, 656, '#c2412b', '#8a2a24', 4.5); K.line(x, r, [[cx - 28, 690], [cx - 28, 744]], 5, '#ffffff', 0.2); }); });
  S.objet({ option: 0, piece: boc, son: 'verre' });
  // la porte ouverte sur le désert
  const o = S.piece('sortie', 736, 330, 196, 620, (x, r) => { R(x, r, 750, 418, 918, 940, '#d86a3c', '#a04628', 6); P.dans(x, r, [[766, 436], [902, 436], [902, 934], [766, 934]], 6, () => { P.ciel(x, 430, 940, [[0, '#4f9fd8'], [0.6, '#cfe8ea'], [0.62, '#f2c98a'], [1, '#d89a58']], 760, 910); K.blob(x, r, 868, 500, 24, 24, '#ffd860', 3.5); P.forme(x, r, [[760, 750], [800, 700], [850, 706], [910, 750]], '#c88a5a', '#a86a44', 4); K.line(x, r, [[812, 850], [812, 758]], 21, C.INK, 0.3); K.line(x, r, [[812, 850], [812, 758]], 12, '#5e8c61', 0.3); K.line(x, r, [[812, 806], [842, 806], [842, 774]], 16, C.INK, 0.3); K.line(x, r, [[812, 806], [842, 806], [842, 774]], 8, '#5e8c61', 0.3); });
    R(x, r, 766, 342, 902, 402, '#3f8a5e', '#2a6444', 5); S.text(x, 'SORTIE', 834, 374, 27, C.CREAM, { spacing: 2 }); });
  S.objet({ option: 2, piece: o, son: 'chemin' });
  S.bruit('neon', 9, 0.1, 2); S.bruit('goutte', 6, 0.12, 4);
};
