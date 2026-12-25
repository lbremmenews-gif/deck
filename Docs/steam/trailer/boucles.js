// LES PETITES VIDÉOS DE LA PAGE STEAM : des boucles muettes, sans texte ajouté, en bandeau de 1170 x 500, montées avec les plans du trailer.
//   node atelier.js boucles                                   la liste, avec les durées
//   MUET=1 node atelier.js boucle <nom> <dossier> <part> <parts>          les images
//   MUET=1 node atelier.js bplanche <nom> <nombre d'images> [colonnes] [largeur]
//   LENT=1.5 PRISES=~/film/lent devant : la version ralentie (prises : camera-du-nuage/lent.sh)
(function () {
  const TR = window.TR, CN = window.CN, C = CN.col, G = CN.G, E = CN.E, D = TR.D, { clamp, lerp, seg, kf, hash } = CN, { suit } = TR; const LG = 1170, HT = 500, HB = 1920 * HT / LG; // HB : hauteur gardée dans l'image de 1080
  const B = TR.boucles = {};
  // un morceau : n images ; y : haut du bandeau ; puis « film » (temps du trailer, sans ses textes, v = vitesse), « jeu » ([prise, images], coups) ou « dessine »
  const film = (a, b, o) => Object.assign({ n: Math.round((b - a) * 25 / ((o && o.v) || 1)), film: a }, o || {});
  const jeu = (prise, pts, n, o) => Object.assign({ n, jeu: prise, pts }, o || {});

  // ================================================================ 1. L'œil choisit. Boucle parfaite : elle repart sur un clignement.
  const PX = [390, 770, 1150, 1530], PY = 790, N1 = 312, VISEE = [[18, 0], [46, 1], [74, 3], [112, 0], [140, 2]], ELU = 140, FIN = 252;
  const oeil = (c, f) => {
    c.fillStyle = D.NOIR; c.fillRect(0, 0, 1920, 1080); const op = kf(f, [[0, 0.03], [3, 0.03], [11, 1.08, E.out2], [16, 1], [FIN + 42, 1], [FIN + 52, 0.03, E.in2], [N1, 0.03]]), pris = f >= ELU ? TR.choc(f - ELU, 26) : 0, rouge = f >= ELU ? 1 - E.io2(seg(f, FIN - 26, FIN)) : 0, fil = E.out3(seg(f, 14, 20)) * (1 - E.in2(seg(f, FIN, FIN + 12)));
    let x = 960, cible = -1; VISEE.forEach(([b, i]) => { if (f >= b) { const p = cible < 0 ? PX[i] : PX[cible]; cible = i; x = lerp(p, PX[i], E.out4(seg(f, b, b + 7))); } }); if (f < 18) x = PX[0];
    const lx = f < 14 ? lerp(0, -0.89, E.io2(seg(f, 9, 14))) : clamp((x - 960) / 640, -1, 1) * (1 - E.io2(seg(f, FIN + 14, FIN + 24))), [sx, sy] = f >= ELU ? TR.sec(f - ELU, 26, 16, 3) : [0, 0]; c.save(); c.translate(sx, sy); D.halo(c, 960, 292, 560, C.RED, (0.2 + 0.2 * pris) * clamp(op, 0, 1)); if (rouge > 0) D.halo(c, PX[2], PY, 420, '#e2341d', 0.75 * rouge);
    if (fil > 0.01) D.fil(c, 960 + lx * 107, 346, lerp(960 + lx * 107, x, fil), lerp(346, PY - 78, fil), (40 * Math.sin(f * 0.36) * (1 - rouge) + 20) * fil, 6 + 5 * pris);
    D.oeil(c, 960, 292, 0.365 * (1 + 0.05 * pris), { open: op, lx, ly: 0.95 * (1 - E.io2(seg(f, FIN + 14, FIN + 24)) * 0.4), fente: rouge > 0.5 ? 0.09 : 0.17, rayons: clamp(op, 0, 1) });
    // une fois le sort tombé, les quatre se regardent : lequel ?
    const RG = [[[0, 0], [FIN + 6, 0], [FIN + 12, 0.95], [N1, 0]], [[0, 0], [FIN + 10, 0], [FIN + 16, -0.95], [FIN + 34, -0.95], [FIN + 40, 0.9], [N1, 0]], [[0, 0], [FIN + 18, 0], [FIN + 24, 0.95], [FIN + 40, 0], [N1, 0]], [[0, 0], [FIN + 8, 0], [FIN + 14, -0.95], [N1, 0]]];
    PX.forEach((X, i) => { const vise = f >= 18 && f < FIN + 6, dt = Math.abs(x - X), peur = vise && dt < 150 && !(i === 2 && f >= ELU), cl = !peur && ((f + i * 71) % 156) < 5, elu = i === 2 ? rouge : 0; D.yeux(c, X, PY + (elu ? -14 * pris : 0), { k: 1.3 * (1 + 0.16 * (i === 2 ? pris : 0)), open: peur || cl ? 0.05 : 1, lx: vise ? clamp((x - X) / 420, -1, 1) : kf(f, RG[i]), ly: f < FIN + 6 ? -0.75 * E.io2(seg(f, 6, 14)) : -0.75 * (1 - E.io2(seg(f, FIN + 6, FIN + 14))), rouge: elu }); }); c.restore();
  };
  B['1-oeil'] = [{ n: N1, y: 44, dessine: oeil }];

  // ================================================================ 2. Les combats : le vrai jeu, un héros après l'autre
  B['2-combats'] = [jeu('rat2', 58, 66, { y: 104, coups: [[3, 12], [28, 20], [53, 24]] }), jeu('crapaud2', [[0, 28], [14, 54], [50, 86], [84, 120]], 76, { y: 104, coups: [[18, 24], [36, 14]] }), jeu('hibou2', [[0, 22], [9, 31], [34, 71], [54, 98], [79, 121], [90, 132]], 92, { y: 104, coups: [[9, 16], [34, 18], [79, 22]] }), jeu('serpent2', [[0, 46], [10, 56], [36, 82], [60, 106], [92, 138]], 92, { y: 104, coups: [[10, 18], [60, 18]] }), jeu('lune', 40, 66, { y: 104, coups: [[16, 20], [41, 10]] })];
  // ================================================================ 3. Le deck : on ouvre, on améliore, on mise tout
  B['3-deck'] = [film(58, 61, { y: 6 }), film(61, 64, { y: 120 }), film(65.2, 68, { y: 60 })];
  // ================================================================ 4. Le traître : un ami peint un œil sur ta carte, et les anges te tombent dessus
  B['4-traitre'] = [film(115.08, 117.96, { y: 0 }), film(118, 120, { y: 0 }), film(120, 125.4, { y: 60 })];
  // ================================================================ 5. Les soupçons : duel de regards, tribunal, trois doigts, verdict
  B['5-tribunal'] = [film(126, 131, { y: 130 }), film(134.4, 136.48, { y: 96 }), film(136.48, 139, { y: 16 }), film(139.4, 141.5, { y: 215 }), film(142, 143.8, { y: 140 })];
  // ================================================================ 6. Le boss, c'est lui
  B['6-boss'] = [film(163.96, 166, { y: 60 }), film(168, 170, { y: 60 }), film(174, 178, { y: 130 }), film(182.8, 185.9, { y: 20 }), film(188, 190.52, { y: 130 }), film(192.96, 195, { y: 130 })];
  // ================================================================ 7. Le Paradis est dérangé : couloir, pilules, complots, soucoupe
  B['7-paradis-derange'] = [film(85, 90, { y: 30 }), film(90.3, 93.9, { y: 90 }), jeu('evt_reptiliens', 6, 34, { y: 56, coups: [[0, 12]] }), jeu('evt_loch', 6, 34, { y: 56, coups: [[0, 12]] }), film(103.4, 105.9, { y: 100 })];
  // ================================================================ 8. Les mini-jeux
  B['8-mini-jeux'] = [film(69.6, 72.4, { y: 230 }), film(73.6, 75.9, { y: 200 }), film(77.6, 79.6, { y: 230 }), film(80.5, 82.4, { y: 60 }), jeu('cube', 74, 58, { y: 130, coups: [[0, 10]] }), jeu('bois', 28, 46, { y: 130, coups: [[2, 14]] }), jeu('passager', 14, 40, { y: 130, coups: [[4, 10]] }), jeu('seau', 12, 44, { y: 130, coups: [[4, 10]] })];
  // ================================================================ 9. Et si c'était toi ? Du noir au noir : boucle parfaite
  B['9-toi'] = [film(198, 206, { y: 130 })];

  // ================================================================ LA VERSION RALENTIE (demande de Loïc du 25 décembre au soir) : les mêmes scènes, une fois et demie plus lentes
  // et plus longues, avec de vraies images de plus (prises tournées au ralenti) ; plus aucun passage accéléré. Les durées et les instants restent en images d'origine.
  if (window.LENT) {
    B['2-combats'] = [jeu('rat2', 50, 95, { y: 104, coups: [[11, 12], [36, 20], [61, 24]] }), jeu('crapaud2', 30, 95, { y: 104, coups: [[28, 24], [43, 14]] }), jeu('hibou2', 22, 115, { y: 104, coups: [[9, 16], [49, 18], [99, 22]] }), jeu('serpent2', 46, 95, { y: 104, coups: [[10, 18], [60, 18]] }), jeu('lune', 38, 76, { y: 104, coups: [[18, 20], [43, 10]] })];
    B['3-deck'] = [jeu('paquet', 2, 90, { y: 6, coups: [[24, 8]] }), jeu('enclume', 6, 78, { y: 120, py: 590, pz: 1.1, coups: [[8, 10], [20, 12]] }), jeu('manchot2', 44, 88, { y: 60, coups: [[26, 14]] })];
    B['4-traitre'] = [film(115.08, 117.96, { y: 0 }), jeu('crimea', 8, 42, { y: 0, coups: [[11, 14], [32, 8]] }), jeu('crimea', 50, 82, { y: 60, coups: [[48, 10], [57, 10], [66, 12], [80, 26]] }), jeu('crimeb', 32, 98, { y: 60, coups: [[-2, 26], [48, 16]] })];
    B['5-tribunal'] = [film(126, 131, { y: 130 }), jeu('tribunal2', 12, 78, { y: 96, py: 520, pz: 1.04 }), film(136.48, 139, { y: 16 }), jeu('accuse2', 40, 88, { y: 215, coups: [[40, 8]] }), jeu('verdict3', 0, 55, { y: 140, coups: [[0, 30]] })];
    B['6-boss'] = [film(163.96, 166, { y: 60 }), film(168, 170, { y: 60 }), jeu('duel2', 36, 114, { y: 130, coups: [[7, 16], [81, 12], [106, 14]] }), film(182.8, 185.9, { y: 20 }), jeu('fin2', 56, 72, { y: 130, coups: [[9, 16], [30, 18], [51, 22]] }), film(193, 194, { y: 130 }), jeu('fin2', 196, 46, { y: 130, coups: [[17, 26]] })];
    B['7-paradis-derange'] = [film(85, 90, { y: 30 }), film(90.3, 93.9, { y: 90 }), jeu('evt_reptiliens', 3, 72, { y: 56, coups: [[3, 12]] }), jeu('evt_loch', 3, 72, { y: 56, coups: [[3, 12]] }), jeu('soucoupe', 20, 94, { y: 100 })];
    B['8-mini-jeux'] = [jeu('tricycle_net', 132, 96, { y: 60, coups: [[39, 8]] }), jeu('tricycle_net', 260, 60, { y: 200, coups: [[18, 16]] }), jeu('zone51', 48, 76, { y: 230, coups: [[16, 10]] }), jeu('pape', 14, 72, { y: 60, coups: [[17, 12]] }), jeu('cube', 66, 84, { y: 130, coups: [[8, 10]] }), jeu('bois', 16, 72, { y: 130, coups: [[14, 14]] }), jeu('passager', 8, 70, { y: 130, coups: [[10, 10]] }), jeu('seau', 6, 70, { y: 130, coups: [[10, 10]] })];
  }
  const VL = window.LENT || 1; TR.bduree = nom => Math.round(B[nom].reduce((s, m) => s + m.n, 0) * VL); const cv = CN.canvas(1920, 1080);
  TR.brend = async (nom, f) => {
    let g = (f % TR.bduree(nom)) / VL, i = 0; while (g >= B[nom][i].n) g -= B[nom][i++].n; const m = B[nom][i]; const x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); x.globalAlpha = 1; x.globalCompositeOperation = 'source-over'; x.filter = 'none'; x.fillStyle = '#0d0b10'; x.fillRect(0, 0, 1920, 1080); G.ctx = x; G.u = 1; G.lwk = 1; G.amp = 2; G.step = 17; G.boil = 0; G.t = f / 60;
    if (m.film !== undefined) { const F = m.film * 25 + g * (m.v || 1), r = TR.a(F); if (r) { const [p, q] = r; if (p.prises) await Promise.all(p.prises(q).map(k => TR.charge(TR.url(k[0], k[1])))); p.dessine(x, q); } }
    else if (m.jeu) { const n = Math.max(0, TR.ronde(typeof m.pts === 'number' ? m.pts + g : suit(m.pts, g))); await TR.charge(TR.url(m.jeu, n)); let sx = 0, sy = 0, k = 1; (m.coups || []).forEach(([f0, amp]) => { const s = TR.sec(g - f0, amp, 12, f0 + 3); sx += s[0]; sy += s[1]; k = Math.max(k, 1 + 0.018 * TR.choc(g - f0, 10) * amp / 10); }); TR.jeu(x, m.jeu, n, { x: m.px, y: m.py, z: k * (m.pz || 1), sx, sy }); }
    else m.dessine(x, g);
    const o = CN.canvas(LG, HT), y = o.getContext('2d'); y.imageSmoothingQuality = 'high'; y.drawImage(cv, 0, clamp(m.y || 0, 0, 1080 - HB), 1920, HB, 0, 0, LG, HT); return o;
  };
  TR.bjpg = async (nom, f) => (await TR.brend(nom, f)).toDataURL('image/jpeg', 0.95);
  TR.bplanche = async (nom, k, cols, w) => { const N = TR.bduree(nom), h = Math.round(w * HT / LG), s = CN.canvas(cols * w, Math.ceil(k / cols) * h), x = s.getContext('2d'); x.imageSmoothingQuality = 'high'; for (let i = 0; i < k; i++) { const f = Math.floor((i + 0.5) * N / k), o = await TR.brend(nom, f), X = (i % cols) * w, Y = Math.floor(i / cols) * h; x.drawImage(o, X, Y, w, h); x.fillStyle = 'rgba(0,0,0,.6)'; x.fillRect(X, Y, 40, 18); x.fillStyle = '#fff'; x.font = '13px monospace'; x.fillText(f, X + 4, Y + 14); } return s.toDataURL('image/jpeg', 0.88); };
})();
