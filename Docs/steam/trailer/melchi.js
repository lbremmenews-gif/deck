// Melchisédech en gros plan, gravé comme les héros : la chevelure noire, la couronne, les deux roues d'yeux, l'œil de l'ouverture.
(function () {
  const TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, H = TR.H, INK = C.INK, { clamp, lerp, seg, TAU, hash, mixc } = CN;
  const rond = (x, y, r, n) => { const o = []; n = n || 48; for (let i = 0; i < n; i++) o.push([x + Math.cos(i / n * TAU) * r, y + Math.sin(i / n * TAU) * r]); return o; };
  // petit œil en amande, porté par les roues et la robe
  const amande = (c, x, y, a, s, lx, col, op) => { op = op === undefined ? 1 : op; c.save(); c.translate(x, y); c.rotate(a); c.scale(s, s); const h = 30 * op; c.beginPath(); c.moveTo(-52, 0); c.quadraticCurveTo(0, -h * 1.9, 52, 0); c.quadraticCurveTo(0, h * 1.9, -52, 0); c.closePath(); c.lineJoin = 'round'; c.strokeStyle = INK; c.lineWidth = 14; c.stroke(); c.fillStyle = C.CREAM; c.fill(); if (op > 0.2) { c.save(); c.clip(); c.fillStyle = INK; c.beginPath(); c.arc(lx * 14, 0, 25, 0, TAU); c.fill(); c.fillStyle = col || C.RED; c.beginPath(); c.arc(lx * 14, 0, 20, 0, TAU); c.fill(); c.fillStyle = INK; c.beginPath(); c.ellipse(lx * 14, 0, 6, 15, -a, 0, TAU); c.fill(); c.restore(); } c.restore(); };
  // une roue d'Ophanim : anneau d'or gravé, huit yeux, quatre rayons, moyeu rouge
  const roue = H.roue = (c, x, y, r, rot, o) => { o = o || {}; c.save(); c.translate(x, y); c.rotate(rot); const k = r / 330; c.scale(k, k);
    H.forme(c, rond(0, 0, 330, 60), C.YELLOW, 18, () => { for (let i = 0; i < 90; i++) { const a = i / 90 * TAU; c.strokeStyle = 'rgba(110,66,8,.55)'; c.lineWidth = 5; c.beginPath(); c.moveTo(Math.cos(a) * 330, Math.sin(a) * 330); c.lineTo(Math.cos(a + 0.05) * (296 - 12 * (i % 3)), Math.sin(a + 0.05) * (296 - 12 * (i % 3))); c.stroke(); } }, true);
    H.forme(c, rond(0, 0, 212, 48), o.fond || C.CREAM, 15, () => { for (let i = 0; i < 70; i++) { const a = i / 70 * TAU; c.strokeStyle = 'rgba(21,19,26,.3)'; c.lineWidth = 4; c.beginPath(); c.moveTo(Math.cos(a) * 212, Math.sin(a) * 212); c.lineTo(Math.cos(a + 0.05) * (186 - 14 * (i % 2)), Math.sin(a + 0.05) * (186 - 14 * (i % 2))); c.stroke(); } }, true);
    for (let i = 0; i < 4; i++) { const a = i * TAU / 4 + 0.5; c.strokeStyle = INK; c.lineWidth = 15; c.beginPath(); c.moveTo(Math.cos(a) * 60, Math.sin(a) * 60); c.lineTo(Math.cos(a) * 206, Math.sin(a) * 206); c.stroke(); } H.forme(c, rond(0, 0, 72, 30), C.RED, 14, () => H.hach(c, 70, -50, 60, 60, 9, Math.PI, 50, 6, 'rgba(21,19,26,.5)', 4), true);
    for (let i = 0; i < 8; i++) { const a = i / 8 * TAU + 0.2; amande(c, Math.cos(a) * 272, Math.sin(a) * 272, a + Math.PI / 2, 0.92, o.lx || 0, C.RED, (o.open === undefined ? 1 : o.open) * ((o.t || 0) * 3 + i * 1.7 > 0 ? 1 : 1)); } c.restore(); };
  // le visage. o : open (ouverture de l'œil), lx, ly, fente, roue (angle), vent (phase des cheveux), cou 0..1 (hauteur), k
  H.melchi = (c, o) => {
    o = o || {}; const v = o.vent || 0, w = (i, a) => Math.sin(v + i * 0.8) * a, op = o.open === undefined ? 1 : o.open;
    [-1, 1].forEach(m => roue(c, m * 610, -70, 372, m * (o.roue || 0), { lx: o.lx || 0, open: Math.min(1, 0.15 + op) }));
    // la robe rouge : les épaules, et le cou coupé
    H.forme(c, [[-900, 1100, 1], [-760, 760], [-430, 560], [-170, 520, 1], [170, 520, 1], [430, 560], [760, 760], [900, 1100, 1]], C.RED, 20, () => { H.hach(c, 260, 560, 900, 1000, 40, Math.PI * 0.62, 190, 8, 'rgba(21,19,26,.5)', 3); H.hach(c, -880, 1000, -300, 560, 30, 0.9, 110, 7, 'rgba(21,19,26,.35)', 5); });
    H.forme(c, [[-150, 520, 1], [150, 520, 1], [190, 1100, 1], [-190, 1100, 1]], C.CREAM, 17, () => H.hach(c, 150, 560, 190, 1080, 26, Math.PI, 70, 6, 'rgba(21,19,26,.45)', 6)); [650, 850].forEach((y, i) => amande(c, 0, y, 0, 1.3, o.lx || 0, C.YELLOW));
    H.forme(c, rond(0, 0, 1, 36).map(p => [p[0] * 205, 520 + p[1] * 58]), C.CREAM, 16, () => { c.fillStyle = INK; c.beginPath(); c.ellipse(0, 516, 158, 36, 0, 0, TAU); c.fill(); }, true);
    // la chevelure : un rideau noir, mèches gravées
    const g = [[-300, 560 + w(0, 14), 1], [-322 + w(1, 8), 300], [-330, 20], [-316, -270], [-240, -470], [-90, -566], [90, -566], [240, -470], [316, -270], [330, 20], [322 + w(2, 8), 300], [300, 560 + w(3, 14), 1], [214, 470 + w(4, 12)], [150, 588 + w(5, 16), 1], [70, 480 + w(6, 12)], [0, 600 + w(7, 18), 1], [-74, 482 + w(8, 12)], [-150, 590 + w(9, 16), 1], [-220, 474 + w(10, 12)]];
    H.forme(c, g, INK, 10, () => { for (let i = 0; i < 46; i++) { const u = i / 45, x0 = lerp(-120, 120, u), x1 = lerp(-316, 316, u) + w(i, 5); if (Math.abs(u - 0.5) < 0.13) continue; c.strokeStyle = i % 3 === 0 ? 'rgba(150,138,170,.75)' : 'rgba(106,96,124,.55)'; c.lineWidth = i % 3 === 0 ? 6 : 4; c.beginPath(); c.moveTo(x0, -560); c.bezierCurveTo(lerp(-250, 250, u), -470, x1, -250, x1, 40); c.lineTo(x1 * 0.98 + w(i, 9), 420 + 130 * hash(i, 3, 3)); c.stroke(); } });
    // un liseré crème : la silhouette se détache du noir
    c.save(); c.strokeStyle = 'rgba(239,228,200,.9)'; c.lineWidth = 7; c.lineJoin = 'round'; c.beginPath(); H.lisse(g, true, 8).forEach((p, i) => i ? c.lineTo(p[0] * 1.035, p[1] * 1.02) : c.moveTo(p[0] * 1.035, p[1] * 1.02)); c.closePath(); c.stroke(); c.restore();
    // la couronne, un peu de travers
    c.save(); c.translate(0, -300); c.rotate(-0.07 + 0.02 * Math.sin(v * 0.7)); H.forme(c, [[-258, 70, 1], [-306, -186, 1], [-140, -66, 1], [0, -262, 1], [140, -66, 1], [306, -186, 1], [258, 70, 1], [0, 104]], C.YELLOW, 19, () => { H.hach(c, 250, -110, 230, 80, 16, Math.PI - 0.3, 130, 7, 'rgba(110,66,8,.75)', 8); H.hach(c, -230, 80, 230, 84, 38, -1.5, 34, 6, 'rgba(110,66,8,.6)', 9); }); [[-150, C.BLUE], [0, C.RED], [150, C.BLUE]].forEach(q => H.forme(c, rond(q[0], 26 + (q[0] ? 0 : 6), q[0] ? 30 : 40, 26), q[1], 12, () => {}, true)); [[-306, -186], [0, -262], [306, -186]].forEach(q => H.forme(c, rond(q[0], q[1], 26, 24), C.RED, 12, () => {}, true)); c.restore();
    // l'œil
    D.oeil(c, 0, 90, 0.37 * (o.grand || 1), { open: op, lx: o.lx, ly: o.ly, fente: o.fente === undefined ? 0.16 : o.fente, rayons: o.rayons || 0 });
    // des larmes d'encre ? non : deux fils rouges qui sortent des manches, tendus vers le bas
  };
})();
