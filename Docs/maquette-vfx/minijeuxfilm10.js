// Les écrans du lot 10 pour l'aperçu en film (minijeuxfilm.js) : Le Casse-Tête.
// Mêmes mesures que UI/CombatScreen.LiveGames10.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans10 = k => {
  const { c, I, G, seat, teinte, HEROES, NAMES, FPS, box, obox, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, N = 4, douce = u => u * u * (3 - 2 * u), saute = u => { const s = 1.70158, v = u - 1; return v * v * ((s + 1) * v + s) + 1; };
  const CX = 960, CY = 524, COTE = 2202, RP = 316, RM = 384, RC = 236, TEINTES = ['#ee6a50', '#5b93dd', '#f4bd4c', '#7cbd92', '#b08ad0', '#f09a62'];
  // une image posée par son milieu
  const pose = (n, x, y, w, h, rot = 0, s = 1, a = 1) => { if (a <= 0 || s <= 0) return; c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(rot); c.scale(s, s); c.drawImage(typeof n === 'string' ? I[n] : n, -w / 2, -h / 2, w, h); c.restore(); };
  const cercle = (x, y, r, lw, col) => { c.lineWidth = lw; c.strokeStyle = col; c.beginPath(); c.arc(x, y, r, 0, TAU); c.stroke(); };
  const ombre = (x, y, r) => { c.save(); c.globalAlpha *= 0.28; c.fillStyle = INK; c.beginPath(); c.ellipse(x, y, r, r * 0.42, 0, 0, TAU); c.fill(); c.restore(); };
  // la salle roule de ang quarts de tour : où est une porte, où se tient un joueur (à la porte p, ou dans son coin)
  const porte = (d, ang, r = RP) => { if (d === 0) return [0, 0]; const a = (d - 1 + ang) * Math.PI / 2; return [Math.sin(a) * r, -Math.cos(a) * r]; };
  const debout = (s, p, ang, picks) => {
    if (p < 0) { const a = ([3, 0, 2, 1][s] + 0.5 + ang) * Math.PI / 2, r = RC * Math.SQRT2; return [Math.sin(a) * r, -Math.cos(a) * r]; } const tous = [0, 1, 2, 3].filter(q => picks[q] === p), i = tous.indexOf(s) - (tous.length - 1) / 2;
    if (p === 0) return [i * 74, 150]; const q = porte(p, ang, RM), a = (p - 1 + ang) * Math.PI / 2; return [q[0] + Math.cos(a) * i * 84, q[1] + Math.sin(a) * i * 84];
  };
  const spot = (d, turn) => d <= 0 ? 0 : ((d - 1 + turn) % 4 + 4) % 4 + 1;

  // les murs et les portes : tout ce qui roule. etat[d] : 0 fermée, 1 ouverte sur la suite, 2 ouverte avec des dents ; lueur : la bonne porte, pour le possédé
  const murs = (now, room, ang, etat, m, lueur) => {
    c.save(); c.rotate(ang * Math.PI / 2); c.drawImage(teinte('mini_cube_salle', TEINTES[room % TEINTES.length]), -COTE / 2, -COTE / 2);
    for (let d = 1; d < 5; d++) { c.save(); c.rotate((d - 1) * Math.PI / 2); c.drawImage(I['mini_cube_trappe_' + etat[d]], -260, -474, 520, 270); if (lueur === d) { c.globalAlpha = 0.52 + 0.2 * Math.sin(now * 4); c.drawImage(I.mini_cube_trappe_1, -260, -474, 520, 270); } c.restore(); }
    c.drawImage(I['mini_cube_porte_' + etat[0]], -120, -120, 240, 240); if (lueur === 0) { c.save(); c.globalAlpha = 0.52 + 0.2 * Math.sin(now * 4); c.drawImage(I.mini_cube_porte_1, -120, -120, 240, 240); c.restore(); }
    if (m) for (let d = 0; d < 5; d++) { c.save(); if (d) c.rotate((d - 1) * Math.PI / 2); c.translate(0, d ? -207 : -128); c.drawImage(I.mini_cube_plaque, -41, -17, 82, 34); txt('' + m.plates[d], -41, -17, 82, 34, 23, CREAM, { one: 1 }); c.restore(); }
    c.restore();
  };
  // un joueur : son médaillon, ou ce qu'un piège en a fait
  const pion = (now, s, x, y, o = {}) => {
    const z = o.z === undefined ? 1 : o.z; if (z <= 0.02) return; const f = o.forme === undefined ? -1 : o.forme; ombre(x, y + 40 * z, 38 * z); c.save(); c.translate(x, y); c.rotate(o.rot || 0); c.scale(z, z);
    if (o.moi && f < 0) { cercle(0, 0, 45, 15, INK); cercle(0, 0, 45, 8, OCRE); }
    if (f === 1) { c.drawImage(I.mini_cube_forme_1, -54, -62, 112, 112); c.drawImage(I['lien_rond_' + HEROES[s]], -36, -30, 64, 64); } else if (f === 2) c.drawImage(I['mini_cube_morceaux_' + HEROES[s]], -50, -50, 100, 100); else c.drawImage(I['lien_rond_' + HEROES[s]], -39, -39, 78, 78);
    if (f === 0) c.drawImage(I.mini_cube_forme_0, -54, -60, 112, 112); if (o.botte) c.drawImage(I.mini_cube_botte, 18, 12, 38, 38); c.restore();
    if (o.moi && z > 0.6) { const e = y < -330 && !o.dehors ? y + 50 : y - 74 - (f === 0 || f === 1 ? 10 : 0); obox(x - 26, e, 52, 24, OCRE, 3); txt('TOI', x - 26, e, 52, 25, 18, INK, { one: 1 }); }
  };
  const croix = (x, y, t, seats) => { const u = cl(t / 0.2, 0, 1); pose('mini_cube_croix', x, y, 132, 132, 0, 0.4 + 0.6 * saute(u)); seats.forEach((s, i) => pose('lien_rond_' + HEROES[s], x + 50 - i * 40, y + 48, 50, 50, 0, saute(u))); };
  const conseil = (s, col = CREAM) => { obox(44, 872, 430, 84, col, 5); txt(s, 56, 874, 406, 82, 28, INK); };
  const PIEGE = ['froid', 'presse', 'grille'];

  const cube = (now, v) => {
    const m = v.cube, over = v.over, S = G.cu = G.cu || { phase: -1, at: now, room: -1, ang: 0, dir: 0, pos: [], son: {}, marks: {}, rollAt: -9, sprung: [-1, -1, -1, -1, -1], sprAt: [-9, -9, -9, -9, -9], proved: false, forms: [-1, -1, -1, -1], formAt: -9 };
    if (over) return dehors(now, v, S);
    // ---- ce qui vient de changer
    if (m.room !== S.room) { S.room = m.room; S.ang = 0; S.turn = 0; S.sprung = [-1, -1, -1, -1, -1]; S.proved = false; S.flights = {}; }
    if (m.phase !== S.phase) {
      S.phase = m.phase; S.at = now; if (m.phase === 1 && v.t >= -3) snd(now + 0.25, 'mini_cube_oeil', 0.6); if (m.phase === 0 && m.room > 0) snd(now + 0.45, 'mini_cube_porte', 0.35);
      if (m.phase === 2) { S.dir = m.good ? spot(m.safe, m.turn) : -1; snd(now, 'mini_cube_porte', 0.9); [0, 1, 2].filter(q => m.forms.includes(q)).forEach((q, i) => snd(now + 0.45 + 0.12 * i, 'mini_cube_' + PIEGE[q], 0.8)); if (m.forms.some(f => f >= 0)) shake(now + 0.45, m.good ? 8 : 20); if (!m.good || m.passed < m.goal) snd(now + 1.6, m.good ? 'mini_cube_salle' : 'mini_cube_roule', 0.8); doPop(now + 0.55, CX, 330, m.good ? 'ON PASSE !' : 'REMÉLANGÉS !', m.good ? OCRE : HOT); S.formAt = now + 0.5; S.avant = S.forms; }
    }
    if (m.phase !== 2) S.forms = m.forms.slice(); if (m.soon && !S.soon) snd(now, 'mini_cube_tremble', 0.8); S.soon = m.soon; if (m.turn !== S.turn) { S.turn = m.turn; snd(now, 'mini_cube_roule', 1); S.rollAt = now; S.from = S.ang; }
    { const u = cl((now - S.rollAt) / 0.8, 0, 1); if (S.rollAt > 0 && u < 1) S.ang = lerp(S.from, S.turn, u < 0.8 ? 1.04 * douce(u / 0.8) : 1.04 - 0.04 * douce((u - 0.8) / 0.2)); else S.ang = m.turn; if (u >= 1 && S.cale !== S.rollAt) { S.cale = S.rollAt; if (S.rollAt > 0) shake(now, 14); } }
    for (const q of m.marks) if (S.marks[q.seat] !== q.serial) { S.marks[q.seat] = q.serial; S['m' + q.serial] = now; snd(now, 'mini_cube_croix', q.seat === seat ? 0.7 : 0.45, 0.9 + 0.08 * q.seat); }
    for (const f of m.flights) if (!S.son[f.serial]) { S.son[f.serial] = 1; snd(now, 'mini_cube_botte', 0.8); }
    for (let d = 0; d < 5; d++) if (m.sprung[d] !== S.sprung[d]) { S.sprung[d] = m.sprung[d]; S.sprAt[d] = now; if (m.phase === 1) { snd(now, 'mini_cube_' + PIEGE[m.sprung[d]], 0.9); shake(now, 12); doPop(now, CX, d ? CY + 30 : 300, 'PIÈGE !', HOT); } }
    if (m.proved && !S.proved) { snd(now, 'mini_cube_rien', 0.9); doPop(now, CX, m.safe ? CY + 30 : 300, 'RIEN NE BOUGE !', OCRE); } S.proved = m.proved;
    // ---- la caméra : on arrive, ou on s'en va par la porte
    const t = now - S.at, V = [[0, 0], [0, -1], [1, 0], [0, 1], [-1, 0]]; let ox = 0, oy = 0, ech = 1, tour = 0;
    if (m.phase === 0) { const u = 1 - Math.pow(1 - cl(t / 0.7, 0, 1), 3); if (m.room === 0) ech = lerp(0.9, 1, u); else if (S.dir === 0) ech = lerp(0.42, 1, u); else { const w = S.dir > 0 ? V[S.dir] : [0, -1]; ox = w[0] * 1700 * (1 - u); oy = w[1] * 1500 * (1 - u); } }
    if (m.phase === 2 && t > 1.65 && !(m.good && m.passed >= m.goal)) { const u = Math.pow(cl((t - 1.65) / 0.65, 0, 1), 2); if (S.dir === 0) ech = lerp(1, 4.6, u); else { const w = S.dir > 0 ? V[S.dir] : [0, -1]; ox = -w[0] * 1700 * u; oy = -w[1] * 1500 * u; if (S.dir < 0) tour = 0.5 * u; } }
    const etat = [0, 1, 2, 3, 4].map(d => m.phase === 2 && t > 0.1 ? d === m.safe ? 1 : d === m.seal ? 0 : 2 : m.sprung[d] >= 0 ? 2 : m.proved && d === m.safe ? 1 : 0), ouvre = m.phase === 2 ? cl((t - 0.1) / 0.3, 0, 1) : 1;
    world(now, () => {
      c.save(); c.translate(CX + ox + (m.soon ? 4 * Math.sin(now * 61) : 0), CY + oy + (m.soon ? 4 * Math.cos(now * 53) : 0)); c.scale(ech, ech); c.rotate(tour * Math.PI);
      murs(now, m.room, S.ang, etat, m, m.phase === 1 && !m.proved ? m.safe : -1);
      // ce qui reste droit quand la salle roule : les yeux, les pièges, les planches, les croix, les joueurs
      for (let d = 0; d < 5; d++) {
        const q = porte(d, S.ang); if (d === m.seal) { pose('mini_cube_planches', q[0], q[1], 208, 168); continue; }
        if (etat[d] === 2) { const k = m.sprung[d], u = cl((now - S.sprAt[d]) / 0.25, 0, 1); if (k >= 0) pose('mini_cube_piege_' + k, q[0], q[1], 132, 132, k === 0 ? now * 0.5 : 0, saute(u) * (1 + 0.04 * Math.sin(now * 9 + d))); continue; }
        if (etat[d] === 1) continue; const mien = m.phase === 1 && m.wink === d && t > 0.25, r = (t - 0.25) % 1.7; pose('mini_cube_oeil_' + (mien ? r > 1.2 && r < 1.45 ? 2 : m.shifty ? 3 : 1 : 0), q[0], q[1], 112, 88, 0, mien ? 1.12 + 0.1 * Math.sin(Math.min(1, t * 3) * Math.PI) : 1);
      }
      if (m.phase === 1) for (let d = 0; d < 5; d++) { const l = m.marks.filter(q => q.door === d); if (l.length) { const q = porte(d, S.ang); croix(q[0], q[1], now - S['m' + l[l.length - 1].serial], l.map(z => z.seat)); } }
      const ordre = [0, 1, 2, 3].filter(s => s !== seat).concat(seat);
      for (const s of ordre) {
        let A = debout(s, m.picks[s], S.ang, m.picks), z = 1, forme = S.forms[s], rot = 0; const pris = m.phase === 2 && m.picks[s] !== m.safe;
        if (m.phase === 0) { z = m.room === 0 && v.t < -2.4 ? 0 : saute(cl((t - 0.25 - 0.06 * s) / 0.3, 0, 1)); S.pos[s] = { x: A[0], y: A[1] }; }
        if (m.phase === 2) { forme = pris ? (now > S.formAt ? m.forms[s] : S.avant[s]) : now > S.formAt ? -1 : S.avant[s]; if (pris && t > 0.2 && t < 0.62) { A = [A[0] + 5 * Math.sin(now * 70 + s), A[1]]; } if (m.good) { const d0 = pris ? 1.15 : 0.75 + 0.1 * s, u = douce(cl((t - d0) / 0.42, 0, 1)), q = porte(m.safe, S.ang); A = [lerp(A[0], q[0], u), lerp(A[1], q[1], u) - 70 * Math.sin(u * Math.PI)]; z = 1 - u; rot = u * (pris ? 3 : 0.8); if (u > 0 && !S['p' + m.room + s]) { S['p' + m.room + s] = 1; } } }
        const p = S.pos[s] || (S.pos[s] = { x: A[0], y: A[1] }), e = m.phase === 2 || now - S.rollAt < 0.85 ? 1 : 1 - Math.exp(-13 / FPS); p.x = lerp(p.x, A[0], e); p.y = lerp(p.y, A[1], e);
        pion(now, s, p.x, p.y, { moi: s === seat, z, forme, rot, botte: m.boots[s] > 0 && m.phase < 2 });
      }
      for (const f of m.flights) { const p = f.seat === seat ? [1750 - CX, 800 - CY] : [S.pos[f.seat].x, S.pos[f.seat].y], q = porte(f.door, S.ang), u = f.u; pose('mini_cube_botte', lerp(p[0], q[0], u), lerp(p[1], q[1], u) - 190 * Math.sin(u * Math.PI), 120, 120, u * 9, lerp(1.1, 0.62, u)); }
      for (let d = 0; d < 5; d++) { const w = (now - S.sprAt[d]) / 0.9; if (m.phase === 1 && m.sprung[d] >= 0 && w < 1) { const q = porte(d, S.ang); pose('mini_cube_miettes', q[0], q[1] + 40 + 160 * w * w, 130, 90, w * 0.7, 1, 1 - w * w); } }
      c.restore();
    });
    // ---- autour : les salles passées, la botte, ce qu'il faut faire
    for (let i = 0; i < m.goal; i++) { const y = 292 + i * 92, fait = i < m.passed; if (isNew('salle' + i, fait ? 1 : 0)) S['s' + i] = now; const u = cl((now - (S['s' + i] === undefined ? -9 : S['s' + i])) / 0.3, 0, 1); pose('mini_cube_case_' + (fait ? 1 : 0), 150, y, 72, 72, 0, fait ? 0.6 + 0.4 * saute(u) : 1); }
    if (v.t >= 0 && m.phase === 1) {
      if (m.wait < 4.05 && m.wait > 0) { const n = Math.ceil(m.wait), bat = 1 + 0.1 * cl(1 - (n - m.wait) / 0.3, 0, 1); if (isNew('ouvre' + m.room, 10 - n)) snd(now, 'tictac', 0.45, 0.8); c.save(); c.translate(1716, 150); c.scale(bat, bat); obox(-160, -34, 320, 68, RED, 6); txt("ÇA S'OUVRE : " + n, -154, -33, 308, 68, 36, CREAM, { one: 1 }); c.restore(); }
      const crie = m.marks.some(q => q.seat === seat); conseil(m.proved ? "Rien n'a bougé : c'est la bonne porte !" : !crie ? m.safe >= 0 ? 'La porte dorée est la bonne. Dis le contraire !' : "Une porte te fait de l'œil. Crie-la aux autres !" : m.picks[seat] < 0 ? 'Écoute bien : quelle porte personne ne nomme ?' : 'Tu as choisi. Tu peux encore changer.', m.proved ? '#f6d98b' : CREAM);
    }
    if (v.t >= -3 && m.phase < 2) { const a = m.boots[seat] > 0; obox(1640, 712, 236, 236, a ? '#f0c04a' : '#6d6478', 6); if (a) pose('mini_cube_botte', 1758, 812, 170, 170, 0.05 * Math.sin(now * 3)); txt(a ? 'TA BOTTE' : 'PLUS DE BOTTE', 1648, 896, 220, 46, a ? 30 : 24, a ? INK : CREAM, { one: 1 }); }
    pop(now); timer(150, 150, v, now);
  };
  // la fin : la salle n'était qu'une case. Le jouet, et celui qui joue avec
  const JX = 501, JY = 150;
  const dehors = (now, v, S) => {
    const m = v.cube, t = now - G.overAt, L = v.level; if (!S.fin) { S.fin = 1; snd(now + 0.05, 'mini_cube_dehors', 0.9); if (L < 2) [1.5, 2.3].forEach(d => snd(now + d, 'mini_cube_tour', 0.9)); }
    const tourne = L < 2 && t > 1.5 && Math.floor((t - 1.5) / 0.4) % 2 === 0 ? 1 : 0, u = douce(cl(t / 0.75, 0, 1)), ech = Math.exp(lerp(0, Math.log(132 / COTE), u));
    world(now, () => {
      c.drawImage(I.mini_cube_dehors, 0, 0, 1920, 1080); c.save(); const z = lerp(2.6, 1, u); c.translate(960, 500); c.scale(z, z); c.translate(-960, -500); c.drawImage(I['mini_cube_jouet_' + tourne], JX, JY, 1000, 640); c.restore();
      if (t < 1.1) { c.save(); c.globalAlpha = 1 - cl((t - 0.8) / 0.3, 0, 1); c.translate(lerp(CX, 952, u), lerp(CY, 501, u)); c.scale(ech, ech); murs(now, S.room, S.ang, [0, 1, 2, 3, 4].map(d => d === m.safe ? 1 : d === m.seal ? 0 : 2), null, -1); c.restore(); }
      const OUT = [[560, 300], [770, 168], [1150, 168], [1370, 300]], IN = [[952, 501], [952, 638], [1090, 501], [1090, 638]];
      for (let s = 0; s < N; s++) { const w = cl((t - 0.95 - 0.17 * s) / 0.45, 0, 1); if (w <= 0) continue; if (L === 2) { const q = OUT[s], x = lerp(952, q[0], w), y = lerp(501, q[1], w) - 190 * Math.sin(w * Math.PI), saut = w >= 1 ? 9 * Math.abs(Math.sin(now * 5 + s)) : 0; pion(now, s, x, y - saut, { moi: s === seat, z: 0.3 + 0.95 * w, rot: (1 - w) * 6, dehors: 1 }); } else pion(now, s, IN[s][0], IN[s][1] + (tourne ? 4 * Math.sin(now * 60 + s) : 0), { z: 0.72 * saute(w), forme: m.forms[s] }); }
    });
    pop(now);
  };
  return {
    cube: { draw: cube,
      brief: now => { // la partie en six secondes : quatre portes ont leur croix, la cinquième n'en a pas ; tout le monde y va, et elle s'ouvre
        const t = now % 6, P = [4, 1, 2, 3], ouvre = t > 4.3; c.save(); c.translate(600, CY); c.scale(1.2, 1.2); murs(now, 0, 0, [ouvre ? 1 : 0, 0, 0, 0, 0], null, -1);
        for (let d = 0; d < 5; d++) { if (d === 0 && ouvre) continue; const q = porte(d, 0), s = P.indexOf(d), a = 0.3 + 0.6 * s, vu = s >= 0 && t > a && t < a + 0.6; pose('mini_cube_oeil_' + (vu ? 1 : 0), q[0], q[1], 112, 88); }
        for (let s = 0; s < N; s++) { const d = P[s], q = porte(d, 0), a = 0.7 + 0.6 * s; if (t > a) croix(q[0], q[1], t - a, [s]); const A = debout(s, -1, 0, [-1, -1, -1, -1]), B = debout(s, 0, 0, [0, 0, 0, 0]), u = douce(cl((t - 3.3 - 0.1 * s) / 0.5, 0, 1)), w = douce(cl((t - 4.6 - 0.1 * s) / 0.4, 0, 1)); pion(now, s, lerp(lerp(A[0], B[0], u), 0, w), lerp(lerp(A[1], B[1], u), 0, w) - 40 * Math.sin(u * Math.PI), { z: 1 - w }); }
        c.restore(); },
      words: v => v.level === 2 ? ['VOUS ÊTES SORTIS', "Dehors, quelqu'un vous tient dans sa main."] : v.level === 1 ? ['PRESQUE DEHORS', "On vous a tournés du mauvais côté."] : ['ON VOUS REMÉLANGE', "Quelqu'un s'amuse avec vous, et il n'est pas doué."] }
  };
};
