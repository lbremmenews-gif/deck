// Les écrans du lot 13 pour l'aperçu en film (minijeuxfilm.js) : Pas Très Brillant.
// Mêmes mesures que UI/CombatScreen.LiveGames13.cs : si l'un change, l'autre aussi. Le couloir est peint par tricycle3d.js. k : les outils de minijeuxfilm.js.
window.ecrans13 = k => {
  const { c, I, G, seat, tr, HEROES, FPS, box, obox, txt, snd, isNew, doPop, pop, cl, lerp, INK, CREAM, OCRE, RED, HOT } = k; if (tr.id !== 'tricycle') return {};
  const T = window.tricycle3d, TAU = Math.PI * 2, PI = Math.PI, Z = c.canvas.width / 1920, F = T.F, MG = T.MARGE, douce = u => { u = cl(u, 0, 1); return u * u * (3 - 2 * u); }, saute = u => { const s = 1.70158, v = u - 1; return v * v * ((s + 1) * v + s) + 1; }, M = n => 'mini_tricycle_' + n;
  const Y0 = 430, TEINTES = [null, '#dfecd2', '#ffdccf', '#d6e4f2', '#fbeec2', '#f6d0c6'], ROULE = 0, VIRAGE = 1, TABLE = 2, MUR = 3, NET = 4;
  const pose = (n, x, y, w, h, rot = 0, s = 1, a = 1, sx = 1) => { if (a <= 0 || s <= 0) return; c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(rot); c.scale(s * sx, s); c.drawImage(I[n], -w / 2, -h / 2, w, h); c.restore(); };
  const off = document.createElement('canvas'); off.width = Math.round(2 * MG * Z); off.height = Math.round(1080 * Z); const oc = off.getContext('2d');

  // ---- où est l'œil : dans le repère du couloir (tricycle3d.js). g : de quel côté est le couloir d'où on vient
  const oeil = (m, now, S) => {
    const d = m.side, p = m.p;
    if (m.phase === VIRAGE) return { g: d, x: lerp(1.3 * d, m.x, 1 - (1 - p) * (1 - p)), z: lerp(d * m.fromX, 1.6, p * p), a: -PI / 2 * d * (1 - douce(p)) };
    if (m.phase === TABLE) {   // le mauvais côté : on tombe sur la table, on reste bête, on fait demi-tour devant la soupe qui arrive
      const g = -d; if (p < 0.2) { const u = p / 0.2; return { g, x: lerp(1.3 * g, 0, 1 - (1 - u) * (1 - u)), z: lerp(g * m.fromX, -1.5, u * u), a: -PI / 2 * g * (1 + douce(u)) }; }
      const u = douce((p - 0.6) / 0.36); return { g, x: lerp(0, m.x, u), z: p < 0.6 ? lerp(-1.5, -1.8, (p - 0.2) / 0.4) : lerp(-1.8, 1.6, u), a: -PI * g * (1 + u) };
    }
    return { g: S.g, x: m.x, z: m.s, a: m.lean * 0.075 + S.vx * 0.055 };
  };

  // ---- une image debout dans le couloir, posée au sol en (x, z), coupée par les murs qui passent devant ; w, h en mètres
  const sombres = {}, sombre = (n, b) => { const q = Math.round(b * 12); if (q >= 12) return I[n]; const key = n + q; if (sombres[key]) return sombres[key]; const im = I[n], z = Math.min(1, 640 / im.width), m = document.createElement('canvas'); m.width = im.width * z; m.height = im.height * z; const g = m.getContext('2d'); g.drawImage(im, 0, 0, m.width, m.height); g.globalCompositeOperation = 'source-atop'; g.fillStyle = 'rgba(28,20,36,' + (1 - q / 12) + ')'; g.fillRect(0, 0, m.width, m.height); return sombres[key] = m; };
  const debout = (cam, D, y0, n, x, z, w, h, o = {}) => {
    const p = T.point(cam, x, z, o.y || 0); if (p.t < 0.25) return; const W = w * p.s, H = h * p.s, X = MG + p.x, Y = y0 + p.y, im = sombre(n, o.b || T.clarte(p.d, p.x, o.lampe)), q = Z / T.PAS, i0 = Math.max(0, Math.floor((X - W / 2) * q)), i1 = Math.min(D.length, Math.ceil((X + W / 2) * q)); oc.globalAlpha = o.a === undefined ? 1 : o.a;
    if (o.rot) { oc.save(); oc.translate(X, Y - H / 2); oc.rotate(o.rot); oc.drawImage(im, -W / 2 * (o.sx || 1), -H / 2, W * (o.sx || 1), H); oc.restore(); oc.globalAlpha = 1; return; }
    let a = -1; for (let i = i0; i <= i1; i++) { const vu = i < i1 && D[i] > p.t - 0.03; if (vu && a < 0) a = i; if (!vu && a >= 0) { oc.save(); oc.beginPath(); oc.rect(a / q, 0, (i - a) / q, 1080); oc.clip(); oc.drawImage(im, X - W / 2, Y - H, W, H); oc.restore(); a = -1; } } oc.globalAlpha = 1;
  };
  const TAILLE = [[0.72, 0.94, 'chariot'], [0.6, 0.414, 'plateau'], [2.02, 0.476, 'salem_0']];

  // ---- le couloir, tout ce qui s'y trouve, puis la bascule du tricycle
  const couloir = (now, v, m, S, cam, o) => {
    if (G.saute) return; const roule = m.speed > 0.2 && m.phase === ROULE, y0 = Y0 + (roule ? (m.room % 2 ? 5 : 2) * Math.abs(Math.sin(m.s * 3.3)) : 0), gonfle = cl((now - S.at0) / 0.5, 0, 1);
    const L = m.len, D = (oc.setTransform(1, 0, 0, 1, 0, 0), T.couloir(oc, I, cam, o, Z, y0)); oc.setTransform(Z, 0, 0, Z, 0, 0); const la = o.lampe;
    // le mot peint à l'envers sur la boiserie du fond, dans le quatrième couloir
    if (m.room === 3 && (m.phase === ROULE || m.phase === NET || m.phase === MUR)) { const p = T.point(cam, 0, L + 1, 0.46); if (p.t > 0.3 && p.t < 15) { oc.save(); oc.translate(MG + p.x, y0 + p.y); oc.rotate(-0.05); oc.scale(p.s, p.s); oc.globalAlpha = T.clarte(p.d, 0, la); oc.font = '0.46px "Titre"'; oc.textAlign = 'center'; oc.textBaseline = 'middle'; oc.fillStyle = '#c9301f'; oc.fillText('EPUOS', 0, 0); [[-0.52, 0.2], [-0.12, 0.27], [0.33, 0.17]].forEach(q => oc.fillRect(q[0], 0.1, 0.035, q[1])); oc.restore(); } }
    const file = [];
    if (m.phase === TABLE) { file.push([-3.7, () => debout(cam, D, y0, M('table_' + (Math.floor(now * 6) % 2)), 0, -3.7, 1.98, 1.469, { b: 1 })]); const w = Math.max(1.3, m.gap - 1.6); file.push([99, () => debout(cam, D, y0, M('vague_' + (Math.floor(now * 7) % 2)), cam.g * w, 0, 2.05, 1.8, { b: 0.95 })]); }
    if (m.twins && m.phase !== VIRAGE && m.phase !== TABLE) { const loin = L - m.s; file.push([L, () => debout(cam, D, y0, M('soeurs_' + (loin < 6.5 || Math.floor(now * 0.7) % 3 === 0 ? 1 : 0)), 0.58 * m.twins, L - 0.1, 1.09, 1.34, { a: cl((T.F ? 14 - loin : 0) / 1.2, 0, 1) * (m.mine === 3 ? 1 : 0.85), b: Math.max(0.8, T.clarte(loin, 0, la)) })]); }
    for (const t of m.things) if (!t.gone) file.push([t.s, () => { const q = TAILLE[t.kind]; debout(cam, D, y0, M(q[2]), t.x, t.s, q[0], q[1] * (t.kind === 2 ? 1 + 0.04 * Math.sin(now * 2.2) : 1), { lampe: la }); }]);
    for (const q of S.vols) { const u = (now - q.at) / 0.85; if (u < 0 || u >= 1) continue; if (q.kind === 2) file.push([q.s - 1.2 * u, () => debout(cam, D, y0, M('salem_1'), q.x + q.d * 1.5 * u, Math.max(cam.z + 0.55, q.s - 1.4 * u), 1, 0.62, { y: 0.1 + 2.6 * u - 1.2 * u * u, b: 1, rot: q.d * 0.5 * u, sx: q.d })]); else file.push([q.s, () => { const k = TAILLE[q.kind]; debout(cam, D, y0, M(k[2]), q.x + q.d * 1.7 * u, Math.max(cam.z + 0.8, q.s + 1.3 * u), k[0], k[1], { y: 2.9 * u - 2.4 * u * u, b: 1, rot: q.d * 7 * u }); }]); }
    if (S.inonde !== undefined) file.push([-0.9, () => debout(cam, D, y0, M('vague_' + (Math.floor(now * 7) % 2)), 0, S.inonde, lerp(1.3, 2.05, cl((S.inonde + 0.95) * 1.6, 0, 1)), 1.6 * S.haut, { b: 1 })]);
    const loin = q => { const s = Math.sin(cam.a), k = Math.cos(cam.a); return (q - cam.z) * k; }; file.sort((a, b) => loin(b[0]) - loin(a[0])).forEach(q => q[1]());
    // la lampe : une clarté ronde au milieu
    if (la > 0.02) { oc.globalCompositeOperation = 'screen'; const g = oc.createRadialGradient(MG, Y0 + 30, 0, MG, Y0 + 30, 460); g.addColorStop(0, 'rgba(255,226,150,' + 0.34 * la + ')'); g.addColorStop(0.5, 'rgba(255,226,150,' + 0.13 * la + ')'); g.addColorStop(1, 'rgba(255,226,150,0)'); oc.fillStyle = g; oc.fillRect(MG - 460, Y0 - 430, 920, 920); oc.globalCompositeOperation = 'source-over'; }
    const s = (now - G.shakeAt) / 0.45, a = s >= 0 && s < 1 ? G.amp * (1 - s) : 0; c.save(); c.translate(960 + a * Math.sin(now * 71), Y0 + a * Math.cos(now * 57)); c.rotate(-S.pen * 0.045); c.drawImage(off, -MG, -Y0, 2 * MG, 1080); c.restore();
  };
  const secoue = (t, a) => { G.shakeAt = t; G.amp = a; };

  // ---- le tricycle, vu de la selle ; mes pattes sont sur ma commande, et seulement les miennes
  const HERO = HEROES[seat], patte = (x, y, rot, s = 0.62, sx = 1) => { c.save(); c.translate(x, y); c.rotate(rot); c.scale(s * sx, s); c.drawImage(I['mini_ouija_patte_' + HERO], -160, -84, 320, 420); c.restore(); };
  const guidon = (now, m, S) => {
    const bob = m.speed > 0.2 ? 3 * Math.sin(m.s * 6.6) : 0, my = m.phase === ROULE || m.phase === MUR || m.phase === NET ? m.mine : S.mienne, pousse = cl(1 - (now - S.pousseAt) / 0.16, 0, 1), sonne = cl(1 - (now - S.sonneAt) / 0.35, 0, 1);
    // les pédales tournent avec la roue
    [-1, 1].forEach(d => { const y = 928 + bob + 25 * d * Math.sin(S.roue); c.save(); c.translate(960 + d * 128 + 20 * S.pen, y); c.scale(0.78, 0.78); c.drawImage(I[M('pedale')], -95, -58, 190, 150); c.restore(); if (my === 2) patte(960 + d * 128 + 20 * S.pen, y - 6 + 9 * pousse, d * 0.16, 0.56, d); });
    c.save(); c.translate(960 + 26 * S.pen, 1092 + bob); c.rotate(S.pen * 0.19); c.scale(0.86, 0.86); c.translate(-500, -470);
    if (m.pullL) c.drawImage(I[M('lueur')], 132 - 195, 229 - 150, 390, 300); if (m.pullR) c.drawImage(I[M('lueur')], 868 - 195, 229 - 150, 390, 300);
    if (S.lampe > 0.05) { c.globalAlpha = S.lampe; const g = c.createRadialGradient(500, 60, 10, 500, 60, 170); g.addColorStop(0, 'rgba(255,240,170,0.9)'); g.addColorStop(1, 'rgba(255,240,170,0)'); c.fillStyle = g; c.fillRect(330, -110, 340, 340); c.globalAlpha = 1; }
    c.drawImage(I[M('guidon')], 0, 0, 1000, 520);
    if (sonne > 0) { c.strokeStyle = INK; c.lineWidth = 7; c.lineCap = 'round'; for (let i = 0; i < 3; i++) for (const d of [-1, 1]) { const q = 66 + i * 21 + 20 * (1 - sonne); c.globalAlpha = sonne; c.beginPath(); c.arc(678, 96, q, -PI / 2 + d * 0.5 - 0.22, -PI / 2 + d * 0.5 + 0.22); c.stroke(); } c.globalAlpha = 1; }
    if (my === 0) patte(130 - (m.pullL ? 9 : 0), 238 + (m.pullL ? 15 : 0), -0.3 - (m.pullL ? 0.1 : 0)); if (my === 1) patte(870 + (m.pullR ? 9 : 0), 238 + (m.pullR ? 15 : 0), 0.3 + (m.pullR ? 0.1 : 0), 0.62, -1); if (my === 3) patte(694, 128 + 13 * sonne, 0.06, 0.6, -1);
    c.restore();
  };

  // ---- la pancarte de la porte : ma commande. Elle se retourne quand les commandes changent de pattes, et vient d'abord au milieu, en grand
  const QUOI = [['TU AS LA GAUCHE', 'Garde le clic : on tourne à gauche.'], ['TU AS LA DROITE', 'Garde le clic : on tourne à droite.'], ['TU AS LES PÉDALES', "Clique vite : c'est toi le moteur."], ['TU AS LA LAMPE', 'Tu vois les jumelles, pas les autres. Un clic sonne et réveille Salem.'], ['TU ES DERRIÈRE', 'Tiens-toi bien, et crie ce que tu vois.']], COULEURS = ['#2f55a4', '#c9452f', '#a06a10', '#4f7a48', '#6b5a78'];
  const pancarte = (now, S) => {
    const t = now - S.carteAt, u = cl(t / 0.3, 0, 1), k = t < 0.15 ? S.avant : S.mienne, i = k < 0 ? 4 : k, plie = Math.abs(Math.cos(u * PI)), gros = S.carteAt > 0 ? douce(cl(t / 0.25, 0, 1)) * (1 - douce((t - 1.35) / 0.35)) : 0, x = lerp(196, 610, gros), y = lerp(740, 400, gros), s = lerp(0.86, 1.18, gros), ba = 0.05 * Math.sin(now * 1.7) * (1 - gros) + 0.12 * Math.exp(-3 * Math.max(0, t - 1.6)) * Math.sin((t - 1.6) * 11) * (t > 1.6 ? 1 : 0);
    c.save(); c.translate(x, y - 160 * s); c.rotate(ba); c.scale(s * Math.max(0.03, plie), s); c.translate(-165, -60); c.drawImage(I[M('pancarte_' + i)], 0, 0, 330, 440); txt(QUOI[i][0], 26, 248, 278, 50, 27, COULEURS[i], { one: 1 }); txt(QUOI[i][1], 32, 298, 266, 118, 25, INK, { thin: 1 }); c.restore();
  };

  // ---- le rétroviseur : la soupe, de plus en plus près
  const LOIN = [0.75, 1.5, 2.4, 3.4, 4.6, 6, 7.8, 10, 13, 16.5];
  const retro = (now, m, S) => { const x = 1530, y = 640, q = S.gap; let i = 0; while (i < 8 && LOIN[i + 1] < q) i++; const f = cl((q - LOIN[i]) / (LOIN[i + 1] - LOIN[i]), 0, 1), w = Math.max(0, 6 - q) * 1.1, dx = w * Math.sin(now * 31), dy = w * Math.cos(now * 27); pose(M('reflet_' + (i + 1)), x + dx, y + dy, 212, 212); pose(M('reflet_' + i), x + dx, y + dy, 212, 212, 0, 1, 1 - f); c.drawImage(I[M('retro')], x - 130 + dx, y - 126 + dy, 260, 500); };

  // ---- la course, en haut : de l'ascenseur à la sortie
  const course = (now, m, S) => { const x0 = 470, w = 980, y = 78; box(x0 - 8, y + 2, w + 16, 60, 'rgba(13,10,18,0.35)'); c.drawImage(I[M('bandeau')], x0 - 10, y + 4, 1000, 56); if (m.soup > 0) { const s = m.soup * w; box(x0, y + 12, Math.max(0, s - 20), 40, '#d8402a'); c.drawImage(I[M('ico_soupe')], x0 + s - 62, y - 3 + 3 * Math.sin(now * 7), 70, 70); } c.drawImage(I[M('ico_ascenseur')], x0 - 78, y - 8, 66, 81); c.drawImage(I[M('ico_sortie')], x0 + w + 12, y - 8, 66, 81); c.save(); c.translate(x0 + cl(m.done, 0, 1) * w, y + 26); c.rotate(m.speed > 0.2 ? 0.05 * Math.sin(now * 12) : 0); c.scale(-0.86, 0.86); c.drawImage(I[M('ico_tricycle')], -55, -58, 110, 90); c.restore(); };

  // ---- ce que la soupe envoie quand elle est tout près
  const gicle = (now, S) => { for (const q of S.gouttes) { const u = (now - q.at) / 1.3; if (u < 0 || u >= 1) continue; pose(M('giclee_' + q.k), q.x, q.y + 90 * u * u, 360, 360, q.r, q.s * saute(cl(u / 0.12, 0, 1)), cl((1 - u) / 0.4, 0, 1)); } const p = cl((6 - S.gap) / 6, 0, 1); if (p > 0) { const g = c.createLinearGradient(0, 984, 0, 984 - 420 * p); g.addColorStop(0, 'rgba(216,64,42,' + 0.75 * p + ')'); g.addColorStop(1, 'rgba(216,64,42,0)'); c.fillStyle = g; c.fillRect(0, 500, 1920, 484); } };

  const tricycle = (now, v) => {
    const m = v.tricycle, S = G.tri = G.tri || { at0: now, g: 0, oldLen: 17, len: m.len, room: 0, lookOld: 1, look: m.look, vx: 0, px: m.x, pen: 0, roue: 0, lampe: 0, gap: m.gap, vols: [], gouttes: [], vus: {}, mienne: m.mine, avant: m.mine, carteAt: -9, pousseAt: -9, sonneAt: -9, rouleAt: -9, frotteAt: -9, goutteAt: -9, soupeAt: -9 };
    // ---- ce qui vient de changer
    if (m.room !== S.room) { S.oldLen = S.len; S.lookOld = S.look; S.g = m.phase === TABLE ? -m.side : m.side; S.room = m.room; S.vus = {}; } S.len = m.len; S.look = m.look;
    if (isNew('trBump', m.bumps)) { const n = m.hit; if (n === 0) { snd(now, 'mini_tricycle_boum', 1); secoue(now, 26); doPop(now, 960, 330, 'BADABOUM !', HOT); } else if (n === 1) { snd(now, 'mini_tricycle_cloche', 1); secoue(now, 18); doPop(now, 960, 330, 'DZING !', HOT); } else if (n === 2) { snd(now, 'mini_tricycle_salem', 1); secoue(now, 16); doPop(now, 960, 330, 'MRAOU !', HOT); } else if (n === 3) { snd(now + 0.1, 'mini_tricycle_mur', 1); secoue(now + 0.1, 34); doPop(now + 0.12, 960, 330, 'AÏE, LE MUR !', HOT); } else { snd(now, 'mini_tricycle_virage', 0.8); snd(now + 0.45, 'mini_tricycle_jumelles', 1); snd(now + 0.62, 'mini_tricycle_couverts', 1); doPop(now + 0.62, 960, 640, 'À TABLE !', OCRE); } }
    if (isNew('trRing', m.rings)) { S.sonneAt = now; snd(now, 'mini_tricycle_sonnette', 0.8); } if (isNew('trPush', m.pushes)) { S.pousseAt = now; snd(now, 'mini_tricycle_pedale', m.mine === 2 ? 0.55 : 0.3, 0.92 + 0.16 * ((m.pushes * 7) % 5) / 4); }
    for (const t of m.things) { if (S.vus[t.id] === false && t.gone) { S.vols.push({ kind: t.kind, x: t.x, s: t.s, d: t.kind === 2 ? (t.id % 2 ? 1 : -1) : t.x > m.x ? 1 : -1, at: now }); if (t.kind === 2 && m.hit !== 2) snd(now, 'mini_tricycle_salem', 0.8); } S.vus[t.id] = t.gone; }
    if (isNew('trSwap', m.swaps)) { S.avant = S.mienne; S.mienne = m.mine; S.carteAt = now + (m.phase === TABLE ? 2.6 : m.phase === MUR ? 0.35 : 0); snd(S.carteAt, 'mini_tricycle_change', 0.9); if (m.phase === VIRAGE) snd(now, 'mini_tricycle_virage', 0.7); }
    if (m.phase === MUR || m.phase === TABLE) { if (now < S.carteAt) S.mienne = S.avant; else S.mienne = m.mine; } else S.mienne = m.mine;
    S.vx = lerp(S.vx, cl((m.x - S.px) * FPS, -2, 2) * (m.phase === ROULE ? 1 : 0), 0.18); S.px = m.x; S.pen = lerp(S.pen, m.lean + (m.phase === VIRAGE ? m.side * 1.1 * Math.sin(m.p * PI) : 0), 0.3); S.roue += (m.speed + (m.phase === VIRAGE ? 2.4 : m.phase === TABLE && m.p > 0.6 ? 1.6 : 0)) / FPS * 3.1; S.lampe = lerp(S.lampe, m.mine === 3 && m.phase !== TABLE ? 1 : 0, 0.16); S.gap = lerp(S.gap, m.gap, 0.25);
    if (v.over) return fin(now, v, m, S);
    // ---- les bruits qui durent : les roues, sourdes sur la moquette, sonores sur le parquet ; le mur qu'on frotte ; la soupe
    if (v.t >= 0 && m.phase === ROULE && m.speed > 0.25 && now - S.rouleAt > 0.5) { S.rouleAt = now; snd(now, m.room % 2 ? 'mini_tricycle_parquet' : 'mini_tricycle_tapis', (m.room % 2 ? 0.75 : 0.55) * cl(m.speed / 3, 0.2, 1), 0.85 + 0.1 * m.speed / 3); }
    if (m.rub && now - S.frotteAt > 0.3) { S.frotteAt = now; snd(now, 'mini_tricycle_frotte', 0.5); } if (v.t >= 0 && m.gap < 9 && now - S.soupeAt > 1.5) { S.soupeAt = now; snd(now, 'mini_tricycle_soupe', cl(1.1 - m.gap / 10, 0.15, 1)); }
    if (m.gap < 5.5 && now - S.goutteAt > 0.16 + 0.12 * m.gap) { S.goutteAt = now; const h = Math.abs(Math.sin(now * 91.7)), h2 = Math.abs(Math.sin(now * 37.3)); S.gouttes.push({ at: now, k: Math.floor(h * 3), x: h < 0.5 ? 90 + 900 * h : 1830 - 900 * (1 - h), y: 700 + 230 * h2, r: h2 * 6, s: 0.34 + 0.4 * h }); if (S.gouttes.length > 12) S.gouttes.shift(); }

    // ---- le départ : face à l'ascenseur ; il s'ouvre, tout déborde, demi-tour
    let cam = oeil(m, now, S), decals; S.inonde = undefined;
    if (v.t < 0) {
      const w = v.t + 3, ouvre = douce((w - 0.35) / 0.75), t2 = douce((w - 2.05) / 0.8); cam = { g: 0, x: 0, z: 1.6, a: -PI * (1 - t2) }; if (isNew('trDing', w > 0.05 ? 1 : 0)) snd(now, 'mini_tricycle_ascenseur', 0.9); if (isNew('trFlot', w > 0.75 ? 1 : 0)) { snd(now, 'mini_tricycle_flot', 1); secoue(now, 10); } if (isNew('trGo', w > 2.05 ? 1 : 0)) snd(now, 'mini_tricycle_virage', 0.8);
      const d = 0.6 * ouvre, L0 = 0.375; decals = [{ wall: 'ascenseur', room: 0, img: M('vague_' + (Math.floor(now * 7) % 2)), u: L0, w: 1.25, y: 0, h: 1.35 }, { wall: 'ascenseur', room: 0, img: M('battant_0'), u: L0, w: 0.625 - d, y: 0, h: 1.8086, a0: d / 0.625, a1: 1 }, { wall: 'ascenseur', room: 0, img: M('battant_1'), u: L0 + 0.625 + d, w: 0.625 - d, y: 0, h: 1.8086, a0: 0, a1: 1 - d / 0.625 }].filter(q => q.w > 0.001);
      if (w > 0.75) { S.inonde = lerp(-0.97, -0.35, douce((w - 0.75) / 1.5)); S.haut = lerp(0.35, 1, douce((w - 0.75) / 1)); }
    }
    const last = m.room === m.rooms - 1, o = { L: m.len, g: cam.g, old: S.oldLen, last, look: m.look, lookOld: S.lookOld, wax: m.room % 2 === 1, waxNext: m.room % 2 === 0, waxOld: m.room % 2 === 0, lampe: S.lampe, teintes: [TEINTES[m.room - 1], TEINTES[m.room], TEINTES[m.room + 1]], decals };
    couloir(now, v, m, S, cam, o);
    // ---- le mur qu'on frotte : des étincelles
    if (m.rub) { c.strokeStyle = OCRE; c.lineWidth = 6; c.lineCap = 'round'; for (let i = 0; i < 7; i++) { const a = Math.abs(Math.sin(now * 53 + i * 9)), b = Math.abs(Math.cos(now * 41 + i * 5)), x = m.rub < 0 ? 40 + 130 * a : 1880 - 130 * a, y = 780 + 170 * b; c.beginPath(); c.moveTo(x, y); c.lineTo(x - m.rub * (22 + 30 * b), y - 26 * a); c.stroke(); } }
    gicle(now, S); retro(now, m, S); guidon(now, m, S); if (v.t >= -0.9) course(now, m, S); pancarte(now, S); pop(now);
  };

  // ---- la fin : dehors, dans le hall ou dans le bol
  const rond = (s, x, y, w, rot = 0) => { c.save(); c.translate(x, y); c.rotate(rot); c.drawImage(I['lien_rond_' + HEROES[s]], -w / 2, -w / 2, w, w); c.restore(); };
  const fin = (now, v, m, S) => {
    const t = now - G.overAt, gagne = v.level === 2, coupe = gagne ? 0.45 : 0.62; if (!S.fini) { S.fini = 1; if (gagne) { snd(now + 0.12, 'mini_tricycle_sortie', 1); snd(now + 0.5, 'mini_tricycle_vent', 0.8); snd(now + 0.9, 'mini_tricycle_gele', 0.8); } else { snd(now, 'mini_tricycle_flot', 1); snd(now + 0.75, v.level ? 'mini_tricycle_soupe' : 'mini_tricycle_couverts', 0.9); if (!v.level) snd(now + 1, 'mini_tricycle_jumelles', 0.9); } }
    if (t < coupe) {
      const last = m.room === m.rooms - 1, u = cl(t / coupe, 0, 1), cam = gagne ? { g: S.g, x: m.x * (1 - u), z: lerp(m.s, m.len + 0.55, u * u), a: 0 } : oeil(m, now, S), o = { L: m.len, g: cam.g, old: S.oldLen, last, look: m.look, lookOld: S.lookOld, wax: m.room % 2 === 1, waxNext: m.room % 2 === 0, waxOld: m.room % 2 === 0, lampe: S.lampe, teintes: [TEINTES[m.room - 1], TEINTES[m.room], TEINTES[m.room + 1]] };
      couloir(now, v, m, S, cam, o); guidon(now, m, S);
    } else {
      const e = t - coupe, z = gagne ? 1 + 0.16 * (1 - douce(e / 0.6)) : 1; c.save(); c.translate(960, 540); c.scale(z, z); c.translate(-960, -540); c.drawImage(I[M(gagne ? 'dehors' : v.level ? 'hall' : 'diner')], 0, 0, 1920, 1080);
      if (gagne) { [[0, 1300, 338, 0], [1, 1468, 486, 0.05], [2, 1484, 384, -0.08], [3, 1592, 560, 0.1]].forEach((q, i) => { const h = 6 * Math.abs(Math.sin(now * 3 + i)); rond(q[0], q[1], q[2] - h, 112, q[3]); }); c.fillStyle = '#ffffff'; for (let i = 0; i < 90; i++) { const a = i * 97.3 % 1920, b = i * 53.7 % 1080, vit = 60 + i % 7 * 18, r = 3 + i % 4 * 1.6; c.globalAlpha = 0.85; c.beginPath(); c.arc((a + 40 * Math.sin(now * 0.9 + i)) % 1920, (b + vit * now) % 1000, r, 0, TAU); c.fill(); } c.globalAlpha = 1; }
      else if (v.level) [[0, 640, 640], [1, 850, 668], [2, 1560, 640], [3, 1690, 672]].forEach((q, i) => { const y = q[2] + 9 * Math.sin(now * 1.8 + i * 1.6); pose(M('radeau'), q[1], y + 30, 200, 100, 0.05 * Math.sin(now * 1.3 + i)); rond(q[0], q[1], y - 38, 118, 0.09 * Math.sin(now * 1.5 + i)); });
      else [[0, 330, 640], [1, 640, 676], [2, 1290, 676], [3, 1590, 640]].forEach((q, i) => { const y = q[2] + 10 * Math.sin(now * 1.6 + i * 1.6); pose(M('radeau'), q[1], y + 34, 240, 120, 0.05 * Math.sin(now * 1.3 + i)); rond(q[0], q[1], y - 44, 136, 0.08 * Math.sin(now * 1.4 + i)); });
      c.restore();
    }
    // la vague passe devant nous, et retombe
    if (!gagne && t < 1.15) { const y = t < coupe ? lerp(1000, -260, douce(t / coupe)) : lerp(-260, 1100, douce((t - coupe) / 0.53)); c.drawImage(I[M('vague_' + (Math.floor(now * 9) % 2))], -100, y, 2120, 1863); if (y > -800) box(0, y + 1500, 1920, 1200, '#a62a20'); }
  };

  // ---- la consigne : l'ascenseur tremble, la soupe pousse les portes
  const brief = now => { const s = 960 / 2.42, sol = Y0 + 0.62 * s, x0 = 640 - 0.625 * s, h = 1.8086 * s, w = 0.625 * s, d = w * (0.5 + 0.05 * Math.sin(now * 2.3) + (now % 1.9 < 0.25 ? 0.05 * Math.sin(now * 60) : 0)); c.save(); c.beginPath(); c.rect(x0, sol - h, 2 * w, h); c.clip(); c.drawImage(I[M('battant_0')], x0 - d, sol - h, w, h); c.drawImage(I[M('battant_1')], x0 + w + d, sol - h, w, h); c.restore(); };
  const words = v => v.level === 2 ? ['DEHORS !', "Il fait moins trente. La soupe a gelé avant d'avoir passé la porte."] : v.level ? ["JUSQU'AU HALL", 'La soupe vous a portés le reste du chemin. Elle manque de sel.'] : ['À TABLE !', 'Les jumelles vous ont gardé une place. Dans le bol.'];
  return { tricycle: { draw: tricycle, brief, words } };
};
