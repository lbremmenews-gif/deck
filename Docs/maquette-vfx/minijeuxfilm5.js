// Les écrans du lot 5 pour l'aperçu en film (minijeuxfilm.js) : Aux Frontières du Champ.
// Mêmes mesures que UI/CombatScreen.LiveGames5.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans5 = k => {
  const { c, I, G, seat, tr, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, douce = u => u * u * (3 - 2 * u), nom = s => NAMES[s][0] + NAMES[s].slice(1).toLowerCase();

  // ------------------------------------------------------------------ Aux Frontières du Champ
  const LIEUX = ['grange', 'silo', 'cabane', 'meule', 'vache_0', 'puits', 'epouvantails', 'vache_1', 'camion', 'vache_2'], ORDRE = [1, 2, 3, 0, 6, 5, 8, 4, 7, 9];
  const PL = [[300, 600, 460, 370], [650, 556, 150, 330], [930, 566, 150, 220], [1440, 590, 300, 210], [250, 912, 360, 250], [742, 748, 230, 260], [1205, 742, 320, 300], [985, 958, 360, 250], [1690, 806, 410, 270], [1420, 962, 370, 230]];
  // la forme derrière chaque cachette : les pieds, l'échelle, la pente en degrés, d'où elle sort
  const FO = [[80, 600, 0.42, -10, 70, 0], [566, 556, 0.4, -10, 60, 0], [1000, 566, 0.4, 10, -60, 0], [1440, 500, 0.46, 0, 0, 110], [212, 824, 0.56, 0, 0, 130], [856, 748, 0.5, 10, -50, 0], [1205, 662, 0.5, 0, 0, 60], [1035, 876, 0.58, 0, 0, 130], [1835, 752, 0.54, 0, 0, 130], [1375, 932, 0.58, 0, 0, 130]];
  const MOTS = ['RIEN !', 'LA VOILÀ !', 'UN CERF !', 'UN OURS !', 'UN LAPIN !', 'UNE VACHE !'], vache = i => i === 4 || i === 7 || i === 9, sujet = p => p.kind === 0 && vache(p.place) ? 5 : p.kind, vise = i => [FO[i][0] * 0.45 + PL[i][0] * 0.55, (FO[i][1] - 330 * FO[i][2]) * 0.5 + (PL[i][1] - PL[i][3] / 2) * 0.5];
  const NOMS = ['LA GRANGE', 'LE SILO', 'LA CABANE', 'LA MEULE', 'LA VACHE DE GAUCHE', 'LE PUITS', 'LES ÉPOUVANTAILS', 'LA VACHE DU MILIEU', 'LE CAMION', 'LA VACHE DE DROITE'];
  // le nom de la cachette sous la souris
  const pancarte = i => { const q = PL[i], w = NOMS[i].length > 12 ? 270 : 190; obox(q[0] - w / 2, Math.min(934, q[1] + 6), w, 36, '#0d0a12', 3); txt(NOMS[i], q[0] - w / 2 + 6, Math.min(934, q[1] + 6), w - 12, 37, 22, CREAM, { one: 1 }); };
  const forme = (i, kind, e, now) => { const f = FO[i], w = 300 * f[2], h = 420 * f[2], q = 1 - e; c.save(); c.globalAlpha = cl(e * 2.6, 0, 1); piece('mini_champ_forme_' + kind, f[0] - w / 2 + f[4] * q, f[1] - h + f[5] * q + 2 * Math.sin(now * 2.3 + i), w, h, 0.5, 1, 1, (f[3] * e + 1.2 * Math.sin(now * 1.7 + i * 2)) * Math.PI / 180); c.restore(); };
  const lieu = (i, now, s = 1) => { const q = PL[i]; piece('mini_champ_' + LIEUX[i], q[0] - q[2] / 2, q[1] - q[3], q[2], q[3], 0.5, 1, s, 0, 1); };
  const place = i => [300 + 98 * i, 90 + 10 * Math.sin((i + 0.5) / 14 * Math.PI)], pente = i => [-3, 2, -1.5, 3, -2.5, 1.5, 2.5][i % 7] * Math.PI / 180;
  const cliche = (p, x, y, s, rot) => { c.save(); c.translate(x + 44, y); c.rotate(rot); c.scale(s, s); c.drawImage(I['mini_champ_photo_' + sujet(p)], -44, 0, 88, 100); txt(nom(p.seat), -40, 72, 80, 24, 15, INK, { one: 1 }); c.restore(); };
  // la ficelle, les pinces, les photos ; à gauche, ce que j'ai pour moi
  const corde = (now, a) => {
    c.beginPath(); c.moveTo(286, 86); c.quadraticCurveTo(990, 112, 1694, 86); c.lineWidth = 9; c.strokeStyle = INK; c.stroke(); c.lineWidth = 4.5; c.strokeStyle = RED; c.stroke();
    for (let i = 0; i < 14; i++) { const q = place(i), p = a.photos[i], u = p && i === a.photos.length - 1 ? now - G.photoAt : 9; if (p && u > 1.1) cliche(p, q[0], q[1], 1, pente(i)); c.drawImage(I.mini_champ_pince, q[0] + 31, q[1] - 22, 26, 43); }
  };
  const carnet = (now, shoot) => { const u = cl((now - (G.roleAt || -9)) / 0.4, 0, 1), s = 1 + 0.35 * Math.sin(u * Math.PI); obox(22, 80, 244, 124, '#f1ead7', 4); piece(shoot ? 'mini_champ_appareil' : 'mini_champ_temoin', 32, 84, 110, 88, 0.5, 0.5, s); txt(shoot ? 'TU AS' : 'TU', 144, 86, 116, 38, 27, shoot ? RED : '#2b4f8f', { one: 1 }); txt(shoot ? "L'APPAREIL" : 'LA VOIS', 142, 120, 120, 38, shoot ? 20 : 27, shoot ? RED : '#2b4f8f', { one: 1 }); txt(shoot ? 'Écoute, puis clique.' : 'Clique pour la crier.', 28, 170, 232, 30, 21, INK, { one: 1, thin: 1 }); };
  const champ = (now, v) => {
    const a = v.champ, shoot = a.roles[seat] === '1', over = v.over; G.form = G.form || PL.map(() => ({ e: 0, kind: 1 }));
    if (G.role !== shoot) { if (G.role !== undefined) snd(now, 'mini_champ_echange', 0.9); G.role = shoot; G.roleAt = now; }
    if (isNew('ph', a.stamp)) { const p = a.photos[a.photos.length - 1], q = vise(p.place), k = sujet(p); G.photoAt = now; doPop(now + 0.1, q[0], Math.max(330, q[1] - 150), MOTS[k], p.kind === 1 ? OCRE : HOT); snd(now, 'mini_photo', 0.8); snd(now + 0.12, 'mini_champ_polaroid', 0.6); if (k === 5) snd(now + 0.2, 'mini_champ_meuh', 0.8); else if (p.kind === 1) snd(now + 0.2, 'mini_chambre_juste', 0.7); shake(now, 4); if (p.seat === seat) G.chargeAt = now + 2.6; }
    if (G.chargeAt && now >= G.chargeAt) { G.chargeAt = 0; if (shoot && !over) snd(now, 'mini_champ_prete', 0.6); }
    const vu = {}; a.shapes.forEach(s => { vu[s.place] = s; }); let neuf = false; G.form.forEach((f, i) => { const s = vu[i]; if (s) { if (f.e === 0) neuf = true; f.kind = s.kind; } f.e = toward(f.e, s ? 1 : 0, (s ? 4.5 : 7) / FPS); }); if (neuf && now - (G.fro || -9) > 0.7) { G.fro = now; snd(now, 'mini_champ_froisse', 0.5); }
    world(now, () => {
      ORDRE.forEach(i => { const f = G.form[i]; if (f.e > 0) forme(i, f.kind, douce(f.e), now); lieu(i, now); });
      if (a.prints >= 0) { const q = PL[a.prints], u = a.printsU; c.save(); c.globalAlpha = Math.min(1, u * 9, (1 - u) * 3.4); piece('mini_champ_traces', q[0] - 150, q[1] - 74, 300, 141, 0.5, 0.5, 1); c.restore(); }
      if (over && v.level === 2) { const w = now - G.overAt - 0.15; if (w > 0) { const o = cl(w / 0.25, 0, 1), m = cl((w - 0.9) / 1.3, 0, 1); c.save(); const g = c.createLinearGradient(0, 0, 0, 880); g.addColorStop(0, 'rgba(190,255,225,' + 0.62 * o + ')'); g.addColorStop(1, 'rgba(190,255,225,' + 0.2 * o + ')'); c.fillStyle = g; c.beginPath(); c.moveTo(616, -40); c.lineTo(676, -40); c.lineTo(778, 868); c.ellipse(646, 868, 132, 42, 0, 0, Math.PI); c.lineTo(514, 868); c.fill(); c.globalAlpha = o; piece('mini_champ_forme_1', 646 - 93, 868 - 260 - 980 * m * m, 186, 260, 0.5, 1, 1 - 0.55 * m, 0.09 * Math.sin(now * 9)); c.restore(); } }
      // l'éclair : une boule de lumière à la cachette, jamais tout l'écran ; puis la photo monte à sa pince
      const u = now - (G.photoAt === undefined ? -9 : G.photoAt); if (u < 0.32) { const q = vise(a.photos[a.photos.length - 1].place), r = 250 + 300 * u, g = c.createRadialGradient(q[0], q[1], 0, q[0], q[1], r), z = 1 - u / 0.32; g.addColorStop(0, 'rgba(255,253,240,' + z + ')'); g.addColorStop(0.35, 'rgba(255,250,225,' + 0.7 * z + ')'); g.addColorStop(1, 'rgba(255,250,225,0)'); c.fillStyle = g; c.fillRect(q[0] - r, q[1] - r, 2 * r, 2 * r); }
    });
    corde(now, a); const u = now - (G.photoAt === undefined ? -9 : G.photoAt);
    if (u >= 0 && u <= 1.1) { const n = a.photos.length - 1, p = a.photos[n], q = vise(p.place), d = place(n), m = douce(cl((u - 0.65) / 0.45, 0, 1)); cliche(p, lerp(q[0] - 44, d[0], m), lerp(q[1] - 60, d[1], m), lerp(0.7 + 1.3 * cl(u / 0.14, 0, 1), 1, m), pente(n) * (1 + 1.5 * (1 - m))); }
    carnet(now, shoot);
    obox(22, 214, 244, 40, '#0d0a12', 3); txt('BONNES PHOTOS : ' + a.good + ' / ' + a.need, 26, 214, 236, 41, 22, a.good >= a.need ? OCRE : CREAM, { one: 1 });
    // le viseur suit la souris ; il se remplit pendant que le flash se recharge
    if (shoot && !over && v.t >= 0) {
      const f = tr.frames, i0 = Math.min(f.length - 1, Math.round((now - 4.5) * FPS)); let but = null; for (let i = i0; i < Math.min(f.length, i0 + 45); i++) { const z = f[i][seat].champ; if (z.stamp > a.stamp) { const p = z.photos[a.stamp]; if (p.seat === seat) but = vise(p.place); break; } }
      const w = but || [960 + 420 * Math.sin(now * 0.7), 640 + 90 * Math.sin(now * 1.3)]; G.vx = G.vx === undefined ? w[0] : lerp(G.vx, w[0], 0.16); G.vy = G.vy === undefined ? w[1] : lerp(G.vy, w[1], 0.16);
      const sous = PL.findIndex((q, i) => { const z = vise(i); return Math.hypot(z[0] - G.vx, z[1] - G.vy) < 70; }); if (sous >= 0) pancarte(sous);
      piece('mini_champ_viseur', G.vx - 160, G.vy - 120, 320, 240, 0.5, 0.5, 1 + 0.12 * a.flash); if (a.flash > 0) { box(G.vx - 82, G.vy + 82, 164, 18, INK); box(G.vx - 78, G.vy + 86, 156 * (1 - a.flash), 10, OCRE); }
    }
    const cri = v.barks.find(b => b.seat === seat); if (cri && !shoot && !over) { const i = NOMS.indexOf(cri.text.replace(/ !$/, '')); if (G.cri !== cri.serial) { G.cri = cri.serial; G.criAt = now; } if (i >= 0 && now - G.criAt < 1.1) pancarte(i); }
    pop(now); timer(1790, 122, v, now);
    if (a.swap > 0 && !over) { const e = 1 - a.swap, y = -260 * (1 - douce(cl(e / 0.1, 0, 1))) - 260 * douce(cl((e - 0.86) / 0.14, 0, 1)), o = Math.min(cl(e / 0.06, 0, 1), cl((1 - e) / 0.1, 0, 1)); c.save(); c.globalAlpha = o; c.translate(0, y * 0.3); obox(560, 420, 800, 210, '#f1ead7', 6); piece(shoot ? 'mini_champ_appareil' : 'mini_champ_temoin', 590, 448, 190, 152, 0.5, 0.5, 1 + 0.06 * Math.sin(now * 8)); txt('ON ÉCHANGE !', 800, 436, 540, 100, 66, RED, { one: 1, font: 'Titre' }); txt(shoot ? "À toi l'appareil. Tu ne vois plus rien." : 'Maintenant, tu la vois. Crie où elle est !', 800, 536, 540, 70, 27, INK, { thin: 1 }); c.restore(); }
  };
  // sur chaque carte du bas : un œil ou un appareil
  const insignes = v => { if (v.over || v.t < 0) return; for (let s = 0; s < 4; s++) piece(v.champ.roles[s] === '1' ? 'mini_champ_appareil' : 'mini_champ_temoin', s * 480 + 34, 1036, 50, 40); };

  return {
    champ: { draw: champ, after: insignes, brief: now => { ORDRE.forEach(i => { const e = i === 4 ? 1 : i === 5 || i === 2 ? 1 : 0; if (e) forme(i, i === 4 ? 1 : i === 5 ? 2 : 4, 1, now); lieu(i, now); }); },
      words: v => v.level === 2 ? ['ELLE EXISTE', "Elle marche debout, et elle n'a pas un poil."] : v.level === 1 ? ['PHOTO FLOUE', "On voit une forme. Ou un doigt sur l'objectif."] : ["C'ÉTAIT UNE VACHE", 'Le dossier est refermé. Il sentait la vache.'] }
  };
};
