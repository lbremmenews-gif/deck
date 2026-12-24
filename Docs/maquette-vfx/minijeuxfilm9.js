// Les écrans du lot 9 pour l'aperçu en film (minijeuxfilm.js) : Le Passager en Trop.
// Mêmes mesures que UI/CombatScreen.LiveGames9.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans9 = k => {
  const { c, I, G, seat, teinte, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, N = 4, douce = u => u * u * (3 - 2 * u), saute = u => { const s = 1.70158, v = u - 1; return v * v * ((s + 1) * v + s) + 1; }, JOUR = '#f3ca55', VERT = '#7cf09a';
  // le plan : les mêmes nombres que Vaisseau (Rules/Flow/LiveGame9.cs)
  const X = [150, 345, 480, 625, 960, 1295, 1440, 1295, 960, 625, 700, 835, 960, 1085, 960, 1220, 742, 1178, 1178, 742, 1690], Y = [540, 540, 540, 285, 190, 285, 540, 795, 890, 795, 540, 540, 415, 540, 665, 540, 400, 400, 680, 680, 540];
  const COULOIRS = [[0, 1], [1, 2], [2, 3], [3, 4], [4, 5], [5, 6], [6, 7], [7, 8], [8, 9], [9, 2], [2, 10], [10, 11], [11, 12], [12, 13], [13, 14], [14, 11], [13, 15], [15, 6], [12, 4], [14, 8], [10, 16], [10, 19], [15, 17], [15, 18], [6, 20]];
  const SIEGES = [[100, 490], [100, 590], [184, 480], [184, 600]], ECART = [[-9, -8], [9, -8], [-9, 9], [9, 9]], TOUR = 1.2, TAILLE = 78;
  const auCouloir = (x, y) => Math.min(...COULOIRS.map(([a, b]) => { const dx = X[b] - X[a], dy = Y[b] - Y[a], l = dx * dx + dy * dy, u = cl(((x - X[a]) * dx + (y - Y[a]) * dy) / l, 0, 1); return Math.hypot(X[a] + dx * u - x, Y[a] + dy * u - y); }));
  // une image posée par son milieu
  const pose = (n, x, y, w, h, rot = 0, s = 1, a = 1, sx = 1) => { if (a <= 0) return; c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(rot); c.scale(s * sx, s); c.drawImage(I[n], -w / 2, -h / 2, w, h); c.restore(); };
  const ombre = (x, y, r) => { c.save(); c.globalAlpha *= 0.28; c.fillStyle = INK; c.beginPath(); c.ellipse(x, y, r, r * 0.42, 0, 0, TAU); c.fill(); c.restore(); };
  const cercle = (x, y, r, lw, col, a = 1, u0 = 0, u1 = 1) => { if (a <= 0) return; c.save(); c.globalAlpha *= a; c.lineWidth = lw; c.strokeStyle = col; c.beginPath(); c.arc(x, y, r, -Math.PI / 2 + u0 * TAU, -Math.PI / 2 + u1 * TAU); c.stroke(); c.restore(); };

  // un joueur : son médaillon, dans un bocal à poisson
  const pion = (now, s, x, y, o = {}) => {
    const z = o.z || 1, bob = o.marche ? 0.07 * Math.sin(now * 13 + s) : 0; ombre(x, y + 47 * z, 40 * z); if (o.moi) { cercle(x, y, 57 * z, 15, INK); cercle(x, y, 57 * z, 8, OCRE); }
    c.save(); c.translate(x, y); c.rotate(bob); c.scale(z, z); c.drawImage(I['lien_rond_' + HEROES[s]], -TAILLE / 2, -TAILLE / 2, TAILLE, TAILLE); c.drawImage(I.mini_passager_bocal, -53, -51, 106, 111); c.restore();
    if (o.serre > 0) { const q = 1 + 0.05 * Math.sin(now * 13); pose('mini_passager_chose_3', x, y - 2, 216 * 0.62, 214 * 0.62, 0.09 * Math.sin(now * 8), q * (o.arrive < 1 ? 0.5 + 0.5 * saute(cl(o.arrive, 0, 1)) : 1)); cercle(x, y, 72, 15, INK, 1, 0, o.serre / 7); cercle(x, y, 72, 8, HOT, 1, 0, o.serre / 7); }
    if (o.moi && !o.assis) { obox(x - 30, y - (o.serre > 0 ? 112 : 92) * z, 60, 26, OCRE, 3); txt('TOI', x - 30, y - (o.serre > 0 ? 112 : 92) * z, 60, 27, 19, INK, { one: 1 }); }
  };
  // Salem, posé sur ses pattes : 0 il se lave, 1 il file, 2 il est coincé, 3 on le porte
  const salem = (now, etat, x, y, sens, debat = 0) => {
    if (etat === 3) { const t = 0.05 * Math.sin(now * 3) + debat * 0.3 * Math.sin(now * 26); piece('mini_passager_salem_3', x + 44, y - 46, 140 * 0.5, 260 * 0.5, 0.5, 0.2, 1, t); return; }
    if (etat === 1 && auCouloir(x, y) > 60) { const r = 6 * Math.sin(now * 30); [-1, 1].forEach(q => { c.fillStyle = INK; c.beginPath(); c.arc(x + q * 13, y + r * 0.3, 13, 0, TAU); c.fill(); c.fillStyle = JOUR; c.beginPath(); c.ellipse(x + q * 13, y + r * 0.3, 8, 9, 0, 0, TAU); c.fill(); c.fillStyle = INK; c.beginPath(); c.ellipse(x + q * 13 + 2 * sens, y + r * 0.3, 3, 6, 0, 0, TAU); c.fill(); }); return; }   // dans un conduit : deux yeux
    ombre(x, y + 34, etat === 1 ? 58 : 44);
    if (etat === 1) { pose('mini_passager_salem_' + (Math.floor(now * 9) % 2 ? 4 : 1), x, y - 6 - 5 * Math.abs(Math.sin(now * 14)), 270 * 0.52, 170 * 0.52, 0, 1, 1, sens); return; }
    if (etat === 2) { pose('mini_passager_salem_2', x + 2.5 * Math.sin(now * 55), y - 14, 220 * 0.54, 210 * 0.54, 0, 1 + 0.03 * Math.sin(now * 30), 1, sens); return; }
    piece('mini_passager_salem_0', x - 190 * 0.25, y - 64, 95, 100, 0.45, 1, 1, 0.03 * Math.sin(now * 2.6));
  };
  const chose = (now, x, y, sens) => { ombre(x, y + 30, 40); pose('mini_passager_chose_' + (Math.floor(now * 10) % 2 ? 2 : 1), x, y - 3, 190 * 0.6, 160 * 0.6, 0.05 * Math.sin(now * 12), 1, 1, sens); };
  // la navette et ce qu'il y a dedans : elle part vers la gauche
  const navette = (now, dx, feu, plein) => {
    if (feu > 0) [441, 639].forEach((y, i) => { c.save(); c.translate(214 + dx, y); c.scale(feu * (0.9 + 0.1 * Math.sin(now * 40 + i)), 0.9); c.drawImage(I['mini_passager_flamme_' + (Math.floor(now * 14 + i) % 2)], 0, -38, 156, 76); c.restore(); });
    c.drawImage(I.mini_passager_navette, 3 + dx, 405); pose('mini_passager_panier_' + (plein ? 1 : 0), 141 + dx, 536, 160 * 0.46, 120 * 0.46, plein ? 0.05 * Math.sin(now * 7) : 0);
  };
  const montre = (now, m, t) => { // l'endroit montré : une flèche, et la tête de celui qui crie
    const u = cl(t / 0.18, 0, 1), a = cl((2.5 - t) / 0.3, 0, 1), y = m.y - 26 - 12 * Math.abs(Math.sin(t * 6)), col = m.kind === 1 ? '#f0624a' : m.kind === 2 ? '#7fc08f' : '#f0c04a'; c.save(); c.globalAlpha = a; cercle(m.x, m.y, 34 + 34 * ((t * 1.4) % 1), 6, col, 1 - (t * 1.4) % 1);
    c.translate(m.x, y); c.scale(saute(u), saute(u)); c.drawImage(teinte('mini_passager_fleche', col), -39, -84, 78, 84); c.drawImage(I['lien_rond_' + HEROES[m.seat]], -27, -128, 54, 54); c.restore();
  };
  const conseil = (s, col = CREAM) => { obox(44, 872, 430, 84, col, 5); txt(s, 56, 874, 406, 82, 28, INK); };

  const passager = (now, v) => {
    const m = v.passager, over = v.over, wo = over ? now - G.overAt : -1, S = G.pa = G.pa || { pos: [], etat: [], serre: [], sens: 1, chat: 0, cx: m.catX, fx: 0, fs: 1, bip: -9, pas: 0, alarme: 0, chouette: -9 };
    if (v.t < 0 && !S.oeuf) { S.oeuf = 1; snd(now + 0.4, 'mini_passager_oeuf', 0.8); }
    // les bruits, et les mots
    if (isNew('bip', m.blip)) { S.bip = now; S.bx = m.blipX; S.by = m.blipY; if (!over) snd(now, 'mini_passager_bip', 0.22 + 0.55 * m.near, 0.85 + 0.45 * m.near); }
    const qui = m.state.indexOf(1);
    if (isNew('hugs', m.hugs) && qui >= 0) { S.serre[qui] = now; snd(now, 'mini_passager_colle', qui === seat ? 1 : 0.75); shake(now, qui === seat ? 16 : 6); doPop(now, m.xs[qui], m.ys[qui] - 90, 'CÂLIN !', HOT); }
    for (let s = 0; s < N; s++) { if (S.etat[s] === 1 && m.state[s] !== 1 && !over) snd(now, 'mini_passager_decolle', 0.8); if (S.etat[s] !== undefined && S.etat[s] !== 2 && m.state[s] === 2) snd(now, 'mini_passager_sas', 0.55); S.etat[s] = m.state[s]; }
    if (m.cat !== S.chat) {
      if (m.cat === 1 && S.chat === 3) { snd(now, 'mini_passager_glisse', 0.8); doPop(now, m.catX, m.catY - 90, 'IL A FILÉ !', HOT); } else if (m.cat === 1 && now - S.chouette > 4) { S.chouette = now; snd(now, 'mini_passager_miaou', 0.55); }
      if (m.cat === 2) snd(now, 'mini_passager_crache', 0.55); if (m.cat === 3) { snd(now, 'mini_passager_attrape', 0.85); doPop(now, m.catX, m.catY - 90, 'ATTRAPÉ !', OCRE); }
      if (m.cat === 4) { snd(now, 'mini_passager_ronron', 0.9); doPop(now, 420, 300, 'SALEM EST À BORD !', OCRE); S.alarme = now + 0.6; } S.chat = m.cat;
    }
    if (m.cat === 4 && !over && now > S.alarme) { S.alarme = now + (m.leave < 4 ? 1.15 : 2.3); snd(now, 'mini_passager_alarme', 0.4); } const poste = m.state[seat] === 0 && Math.hypot(m.xs[seat] - X[16], m.ys[seat] - Y[16]) < 62; if (isNew('ecran', poste ? 1 : 0)) snd(now, 'mini_passager_ecran', 0.7);
    if (over && !S.parti) { S.parti = 1; snd(now + 0.3, 'mini_passager_depart', 1); shake(now + 0.45, 12); }
    if (Math.abs(m.catX - S.cx) > 0.5) S.sens = m.catX > S.cx ? 1 : -1; S.cx = m.catX; if (Math.abs(m.foeX - S.fx) > 0.5) S.fs = m.foeX > S.fx ? 1 : -1; S.fx = m.foeX;
    // où l'on voit chacun : à sa place dans la navette, sinon dans le couloir, un peu décalé
    const u = 1 - Math.exp(-14 / FPS); for (let s = 0; s < N; s++) { const A = m.state[s] === 2 ? SIEGES[s] : [m.xs[s] + ECART[s][0], m.ys[s] + ECART[s][1]], p = S.pos[s] || (S.pos[s] = { x: A[0], y: A[1], m: 0 }), x = lerp(p.x, A[0], u), y = lerp(p.y, A[1], u); p.m = Math.hypot(x - p.x, y - p.y) > 1.2; if (s === seat && p.m && !over) { S.pas += Math.hypot(x - p.x, y - p.y); if (S.pas > 74) { S.pas = 0; snd(now, 'mini_passager_pas', 0.16, 0.9 + 0.2 * ((now * 7) % 1)); } } p.x = x; p.y = y; }
    const part = over ? cl(wo - 0.7, 0, 9) : 0, dx = -620 * part * part, feu = over ? cl((wo - 0.3) / 0.25, 0, 1) : m.leave > 0 && m.leave < 3 ? 0.35 : 0;
    world(now, () => {
      navette(now, dx, feu, m.cat === 4);
      // l'écran de la salle verte bat à chaque bip, pour tout le monde
      const b = (now - S.bip) / TOUR; if (b < 1 && !over) { cercle(742, 336, 30 + 80 * b, 7, VERT, (1 - b) * (0.4 + 0.6 * m.near)); if (b < 0.2) { c.save(); c.globalAlpha = 0.6 * (1 - b / 0.2); c.fillStyle = '#d8ffdf'; c.beginPath(); c.arc(742, 336, 29, 0, TAU); c.fill(); c.restore(); } }
      const dedans = s => m.state[s] === 2, moi = [0, 1, 2, 3].filter(s => s !== seat).concat(seat);
      if (m.screen && !over && b < 1.15 && m.blipX > 0) pose('mini_passager_tache', m.blipX, m.blipY, 160, 160, 0, 0.95 + 0.25 * b, 1 - cl((b - 0.35) / 0.8, 0, 1));
      if (m.cat < 3) salem(now, m.cat, m.catX, m.catY, S.sens);
      for (const s of moi) { const p = S.pos[s]; pion(now, s, p.x + (dedans(s) ? dx : 0), p.y, { moi: s === seat, marche: p.m && !dedans(s), assis: dedans(s), z: dedans(s) ? 0.8 : 1, serre: m.hug[s], arrive: S.serre[s] ? (now - S.serre[s]) / 0.25 : 1 }); if (m.cat === 3 && m.carrier === s) salem(now, 3, p.x, p.y, 1, m.squirm); }
      if (m.foe && qui < 0 && !over) chose(now, m.foeX, m.foeY, S.fs);
      // devant l'écran : le trait balaie le vaisseau (la tache, elle, reste un instant sous les joueurs)
      if (m.screen && !over && v.t >= 0) { const x = ((v.t / TOUR) % 1) * 1920; c.save(); c.globalAlpha = 0.8; c.drawImage(I.mini_passager_balai, x - 260, 70, 260, 910); c.restore(); }
      for (const q of m.marks) montre(now, q, v.t - q.at);
    });
    if (!over && v.t >= 0) {
      if (m.state[seat] === 1) conseil('Tu ne vois plus rien. Un ami doit te toucher.', '#f2b8a6'); else if (m.cat === 4) conseil(m.state[seat] === 2 ? 'Tu es à bord. On attend les autres.' : 'Salem est à bord : rentre à la navette !', m.state[seat] === 2 ? CREAM : '#f6d98b'); else if (m.carrier === seat) conseil('Tu tiens Salem : à la navette, vite !', '#f6d98b');
      else if (poste) conseil("Reste là : devant l'écran, toi seul vois la chose.", '#bfe8c6'); else conseil('Salem fuit : il faut boucher toutes ses issues.');
      if (m.leave > 0) { const n = Math.ceil(m.leave), bat = 1 + 0.08 * cl(1 - (n - m.leave) / 0.3, 0, 1); c.save(); c.translate(150, 348); c.scale(bat, bat); obox(-118, -34, 236, 68, RED, 6); txt('DÉPART : ' + n, -114, -33, 228, 68, 38, CREAM, { one: 1 }); c.restore(); }
    }
    pop(now); if (v.t >= 0 || over) timer(150, 150, v, now);
  };
  return {
    passager: { draw: passager,
      brief: now => { // la partie en quatre secondes : le Crapaud montre la chose depuis l'écran, le Rat et le Hibou arrivent des deux côtés sur Salem, et le Rat l'attrape
        const t = now % 4, u = douce(cl(t / 1.9, 0, 1)), pris = t > 2.05, w = douce(cl((t - 2.3) / 1.5, 0, 1)); navette(now, 0, 0, false); pion(now, 0, 742, 412);
        const fx = lerp(560, 640, cl(t / 4, 0, 1)), fy = lerp(396, 262, cl(t / 4, 0, 1)), b = (t % TOUR) / TOUR; pose('mini_passager_tache', fx, fy, 160, 160, 0, 0.85 + 0.2 * b, 1 - 0.75 * b); chose(now, fx, fy, 1); cercle(742, 336, 30 + 80 * b, 7, VERT, 1 - b);
        if (t > 0.35) montre(now, { x: fx, y: fy, kind: 1, seat: 0 }, Math.min(2.1, t - 0.35));
        const cx = 960, cy = 870, rx = pris ? lerp(900, 700, w) : lerp(660, 900, u), ry = pris ? lerp(872, 812, w) : lerp(800, 872, u); if (!pris) salem(now, u > 0.75 ? 2 : 0, cx, cy, -1);
        pion(now, 2, lerp(960, 1010, u), lerp(610, 822, u), { marche: u < 1 }); pion(now, 1, rx, ry, { marche: u < 1 || (w > 0 && w < 1) }); if (pris) salem(now, 3, rx, ry, 1, 0.2); },
      words: v => v.level === 2 ? ['DÉCOLLAGE', 'Salem est à bord. Il a déjà pris votre place.'] : v.level === 1 ? ['PRESQUE TOUS À BORD', "Il en manque toujours un. C'est souvent Salem."] : ['LA NAVETTE EST PARTIE', "Dans l'espace, personne ne vous entend miauler."] }
  };
};
