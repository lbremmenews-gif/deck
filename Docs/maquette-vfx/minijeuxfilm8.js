// Les écrans du lot 8 pour l'aperçu en film (minijeuxfilm.js) : Seau.
// Mêmes mesures que UI/CombatScreen.LiveGames8.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans8 = k => {
  const { c, I, G, seat, tr, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, DEG = Math.PI / 180, N = 4, douce = u => u * u * (3 - 2 * u), saute = u => { const s = 1.70158, v = u - 1; return v * v * ((s + 1) * v + s) + 1; };
  const PORTE = N === 3 ? 1240 : 985, CLE = 100, BAS = 474, HEROS = 0.8, LIGNE = 545, CREME = '#f1ead7';
  const FORMES = ['LE CŒUR', 'LA FRAISE', 'LA LUNE', 'LE CROISSANT', "L'ÉTOILE", "L'ÉTOILE DE MER", 'LE POISSON', 'LE BONBON', "L'OS", 'LE NŒUD PAPILLON', 'LA MAIN', 'LE CACTUS'];
  const LARG = [176, 236, 150, 216, 160, 156, 112, 196, 176, 156, 210, 206, 206, 240, 180, 120], HAUT = [156, 120, 180, 116, 112, 116, 226, 126, 196, 106, 160, 140, 150, 106, 124, 120];
  const cxs = s => (s + 0.5) * 1920 / N, lx = s => cxs(s) + 101, taille = g => g >= CLE ? [178, 88] : [LARG[g], HAUT[g]], image = g => g >= CLE ? 'mini_seau_cle_' + (g - CLE) : 'mini_seau_objet_' + g;
  // une image posée par son milieu
  const pose = (n, x, y, w, h, rot = 0, s = 1, a = 1, sy = 1) => { if (a <= 0) return; c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(rot); c.scale(s, s * sy); c.drawImage(I[n], -w / 2, -h / 2, w, h); c.restore(); };
  const mot = s => cxs(s) + (s < N / 2 ? -60 : 80);   // le mot saute au-dessus d'un poste, sans passer sur l'heure
  // un nom de forme en deux lignes de même longueur
  const coupe = s => { const m = s.split(' '); if (m.length < 2 || s.length < 9) return s; let b = s, L = 99; for (let i = 1; i < m.length; i++) { const u = m.slice(0, i).join(' '), v = m.slice(i).join(' '), l = Math.max(u.length, v.length); if (l < L) { L = l; b = u + '\n' + v; } } return b; };
  const etiquette = (s, x, y, col, fond = CREME) => { obox(x - 91, y, 182, 56, fond, 4); txt(coupe(s), x - 86, y + 1, 172, 54, s.length < 9 ? 32 : 24, col); };

  // un joueur à son poste : le seau au-dessus de lui, la chaîne à son pied, et le cadenas du moment à sa droite
  const poste = (now, s, o) => {
    const x = cxs(s), moi = s === seat, e = moi ? 0.86 : 0.72, w = 140 * e, h = 180 * e, X = lx(s);
    if (o.vise) box(x - 168, 246, 374, 310, 'rgba(240,192,74,0.5)');
    // le seau, sa corde
    pose('mini_seau_noeud', x, 92, 63, 54); c.drawImage(I.mini_seau_anse, x - 53, 104, 106, 75); piece(o.vide ? 'mini_seau_seau_1' : 'mini_seau_seau_0', x - 62, 138, 124, 118, 0.5, 60 / 190, 1, o.penche);
    // le héros, sur ses deux pattes
    const hx = x - 156, hy = 280 - (o.saut || 0); if (o.emplume) { const q = cl(o.emplume / 0.35, 0, 1), z = 1 + 0.22 * Math.sin(q * Math.PI * 2) * (1 - q); c.save(); c.translate(x - 60, 552); c.scale(2 - z, z); c.drawImage(I['mini_seau_plumes_' + HEROES[s]], -112, -317, 224, 320); c.restore(); }
    else piece('mini_seau_heros_' + HEROES[s], hx, hy, 192, 272, 0.5, 1, 1, o.dodo || 0);
    if (moi && !o.emplume) { obox(x - 100, 256, 80, 28, OCRE, 3); txt('TOI', x - 100, 256, 80, 29, 20, INK, { one: 1 }); }
    // la chaîne, et ses trois petits cadenas
    if (!o.libre) pose('mini_seau_chaine', x + 84, 492, 166, 38, -0.02); for (let i = 0; i < 3; i++) { const ok = i < o.open; pose(ok ? 'mini_seau_petit_1' : 'mini_seau_petit_0', x + 44 + 42 * i, 506, 33, 40, 0.05 * Math.sin(now * 2 + i + s)); }
    // le grand : la forme, et son nom si je la connais
    if (o.libre && !(o.tombe < 1)) { etiquette('LIBRE !', X, 372, INK, '#a9c8a0'); return; }
    const cad = (n, forme, dx, dy, rot, z, a) => { c.save(); c.globalAlpha *= a; c.translate(X + dx, BAS - h / 2 + dy); c.rotate(rot); c.scale(z, z); c.drawImage(I[n], -w / 2, -h / 2, w, h); c.drawImage(I[forme >= 0 ? 'mini_seau_forme_' + forme : 'mini_seau_serrure'], (30 - 70) * e, (78 - 90) * e, 80 * e, 80 * e); c.restore(); };
    if (o.tombe < 1) { const u = o.tombe, t = Math.max(0, u - 0.5) * 2; cad('mini_seau_cadenas_1', o.ancien, 26 * t, -16 * Math.sin(Math.min(1, u * 3) * Math.PI) + 250 * t * t, 0.9 * t, u < 0.2 ? 1 + 0.25 * Math.sin(u * 5 * Math.PI) : 1, 1 - cl((t - 0.7) / 0.3, 0, 1)); return; }
    const z = o.neuf < 1 ? 0.4 + 0.6 * saute(cl(o.neuf, 0, 1)) : 1; cad('mini_seau_cadenas_0', o.forme, o.secoue ? 11 * o.secoue * Math.sin(now * 60) : 0, 0, 0.02 * Math.sin(now * 1.7 + s), (o.vise ? 1.12 : 1) * z, 1);
    if (o.forme >= 0) etiquette(FORMES[o.forme], X, BAS - h - 64, o.rouge ? CREAM : INK, o.rouge ? RED : CREME);
  };
  const porte = (ouverte, now, verrous) => {
    c.drawImage(I[ouverte ? 'mini_seau_porte_1' : 'mini_seau_porte_0'], PORTE - 88, 196); verrous.forEach((t, i) => { const y = 262 + 84 * i; if (t < 0) pose('mini_seau_verrou', PORTE + 62, y, 74, 30); else if (t < 0.7) pose('mini_seau_verrou', PORTE + 62 + 60 * t, y - 160 * t + 900 * t * t, 74, 30, 5 * t); });
  };
  const tele = (now, k) => { c.save(); c.beginPath(); c.rect(86, 640, 270, 220); c.clip(); c.drawImage(I['mini_seau_marionnette_' + k], 86, 640 + 3 * Math.sin(now * (k === 1 ? 24 : 2.2)), 270, 220); c.globalAlpha = 0.3; c.drawImage(I.mini_garde_lignes, 86, 640 + 6 * Math.sin(now * 3), 450, 278); c.restore(); };
  const objet = (g, x, y, a, s = 1, al = 1) => { const [w, h] = taille(g); pose(image(g), x, y, w, h, a * DEG, s, al); };
  const patte = (x, y, colle) => { const h = HEROES[seat], tip = h === 'serpent' ? 0.45 : 0.5, r = cl((x - 960) * 0.0004, -0.4, 0.4); piece('mini_ouija_patte_' + h, x - tip * 220, y - 0.13 * 289, 220, 289, tip, 0.13, 1, r); if (colle) { pose('mini_seau_plume_0', x - 34, y + 20, 56, 88, -0.7); pose('mini_seau_plume_1', x + 32, y + 34, 56, 88, 0.6); pose('mini_seau_plume_2', x + 2, y - 18, 56, 88, 0.1); } };

  const seau = (now, v) => {
    const m = v.seau, over = v.over, wo = over ? now - G.overAt : -1, fin = over ? v.level : -1, sec = 1 / FPS;
    G.st = G.st || { ouvre: [], ancien: [], neuf: [], rate: [], libre: [], verrou: [], chute: [], it: {}, vol: {}, mood: [0, 0], max: -1, tiens: null, grince: 9 };
    const S = G.st, open = m.open.slice(), libres = open.filter(n => n >= 3).length;
    // une clé vient d'arriver
    if (isNew('stamp', m.stamp)) {
      const s = m.stampSeat;
      if (m.stampKind === 1) { S.ouvre[s] = now; S.ancien[s] = m.stampShape; S.neuf[s] = now + 0.62; S.mood = [2, now + 1.3]; snd(now, 'mini_seau_ouvre', 0.9, 0.95 + 0.05 * open[s]); if (open[s] >= 3) { S.libre[s] = now; if (libres <= N - 1) S.verrou[libres - 1] = now + 0.35; doPop(now, mot(s), 195, 'LIBRE !', OCRE); } }
      else { S.rate[s] = now; S.mood = [1, now + 2.2]; snd(now, 'mini_seau_rate', 0.95); snd(now + 0.15, 'mini_seau_colle', 0.8); shake(now, 12); doPop(now, mot(s), 195, 'RATÉ !', HOT); S.moins = now; }
    }
    // la baignoire : ce qui y tombe, ce qui en sort
    const tub = []; for (let i = 0; i < m.tub.length; i += 5) tub.push({ id: m.tub[i], g: m.tub[i + 1], x: m.tub[i + 2], y: m.tub[i + 3], a: m.tub[i + 4] });
    let pluie = 0; for (const o of tub) if (!S.it[o.id]) { const neuf = S.max >= 0 && o.id > S.max; S.it[o.id] = { at: S.max < 0 ? -9 : now + (neuf ? 0.12 * pluie++ : 0), haut: neuf }; if (S.max >= 0) snd(now + (neuf ? 0.36 + 0.12 * (pluie - 1) : 0.1), 'mini_seau_plouf', 0.45, 0.85 + 0.3 * ((o.id * 7) % 10) / 10); }
    S.max = Math.max(S.max, ...tub.map(o => o.id));
    const tenu = tub.find(o => o.id === m.hold), avant = S.tiens; if (tenu && (!avant || avant.id !== tenu.id)) snd(now, 'mini_seau_prise', 0.4, 0.9 + 0.2 * ((tenu.id * 3) % 10) / 10);
    if (avant && !tenu && !tub.some(o => o.id === avant.id)) { const f = m.flights.find(q => q.from === seat && !S.vol[q.serial]); if (f) S.vol[f.serial] = avant; else { S.chute.push({ ...avant, at: now }); snd(now, avant.g === 0 ? 'mini_seau_coin' : 'mini_seau_jette', avant.g === 0 ? 0.3 : 0.45, 0.9 + 0.25 * ((avant.id * 5) % 10) / 10); } }
    S.tiens = tenu ? { ...tenu } : null;
    m.flights.forEach(f => { if (!S.vol[f.serial]) S.vol[f.serial] = {}; if (!S.vol[f.serial].dit) { S.vol[f.serial].dit = 1; snd(now, 'mini_seau_lance', 0.6, 0.95 + 0.07 * f.from); } });
    // les seaux penchent, et grincent de plus en plus
    const p = cl(1 - v.left / 60, 0, 1), peur = !over && v.left < 10 && v.t >= 0; if (!over && v.t > 2 && now > S.grince) { S.grince = now + (peur ? 1.6 : 7); snd(now, 'mini_seau_grince', peur ? 0.4 : 0.25, 0.85 + 0.03 * (now % 7)); }
    const verse = s => over ? wo - 0.35 - 0.22 * open.slice(0, s).filter(n => n < 3).length : -1;   // les seaux se renversent l'un après l'autre
    if (over && !G.fin) { G.fin = 1; for (let s = 0; s < N; s++) if (open[s] < 3) { snd(now + 0.35 + 0.3 + 0.22 * open.slice(0, s).filter(n => n < 3).length, 'mini_seau_splaf', 0.9, 0.92 + 0.06 * s); G.secoue = now + 0.7; } if (open.some(n => n < 3)) snd(now + 1.1, 'mini_seau_plumes', 0.8); if (fin === 2) snd(now + 0.5, 'mini_seau_porte', 0.9); if (fin !== 0) snd(now + 1.4, 'mini_seau_boude', 0.6); }
    if (G.secoue && now >= G.secoue) { G.secoue = 0; shake(now, 22); }
    const cur = G.curs, vise = !over && tenu && cur.y < LIGNE ? Math.floor(cur.x / (1920 / N)) : -1;
    world(now, () => {
      const verrous = Array.from({ length: N - 1 }, (_, i) => S.verrou[i] === undefined || now < S.verrou[i] ? -1 : now - S.verrou[i]); porte(fin === 2 && wo > 0.5, now, fin === 2 && wo > 0.5 ? [] : verrous);
      for (let s = 0; s < N; s++) {
        const libre = open[s] >= 3, z = verse(s), u = S.ouvre[s] === undefined ? 1 : (now - S.ouvre[s]) / 0.62, r = S.rate[s] === undefined ? 0 : cl(1 - (now - S.rate[s]) / 0.6, 0, 1), saut = libre && !over ? 22 * Math.abs(Math.sin((now - S.libre[s]) * 6)) * cl(1.6 - (now - S.libre[s]), 0, 1) : over && libre ? 26 * Math.abs(Math.sin(now * 5 + s)) : 0;
        const penche = z >= 0 && !libre ? -DEG * lerp(26, 122, saute(cl(z / 0.3, 0, 1))) : libre ? 0.02 * Math.sin(now * 1.3 + s) : -DEG * (3 + 23 * p) + 0.02 * Math.sin(now * 1.3 + s * 2) + (peur ? 0.035 * Math.sin(now * 38 + s) : 0);
        poste(now, s, { open: open[s], libre, tombe: u, ancien: S.ancien[s], neuf: S.neuf[s] === undefined ? 1 : (now - S.neuf[s]) / 0.3, forme: m.shapes[s], rouge: s !== seat || r > 0 || (S.rate[s] !== undefined && now - S.rate[s] < 4), secoue: r, vise: vise === s && s !== seat, penche, vide: z > 0.45 && !libre, saut, emplume: z > 0.5 && !libre ? z - 0.5 : 0 });
        if (m.glue[s] > 0 && !over) { pose('mini_seau_plume_0', cxs(s) - 118, 400, 50, 78, -0.6); pose('mini_seau_plume_2', cxs(s) - 12, 366, 50, 78, 0.5); pose('mini_seau_plume_1', cxs(s) - 64, 440, 50, 78, 0.15); }
        // la colle : elle descend, reste un instant, puis finit de couler
        if (z > 0.2 && z < 1.15 && !libre) { const a = cl((z - 0.2) / 0.28, 0, 1), b = cl((z - 0.75) / 0.4, 0, 1), x = cxs(s) - 60, y0 = 178, H = 392; c.save(); c.beginPath(); c.rect(x - 140, y0 + H * b, 280, H * (a - b)); c.clip(); c.drawImage(I.mini_seau_coulee, x - 116, y0, 232, H); c.restore(); }
      }
      c.drawImage(I.mini_seau_robinet, 880, 520); tele(now, over && wo > 0.6 ? (fin === 2 ? 3 : fin === 1 ? 2 : 1) : now < S.mood[1] ? S.mood[0] : 0);
      // la baignoire, du fond vers le dessus ; le rebord de devant passe par-dessus
      const dessus = !tenu && !over && v.t >= 0 && cur.y > LIGNE ? [...tub].reverse().find(o => { const [w, h] = taille(o.g), a = -o.a * DEG, dx = cur.x - o.x, dy = cur.y - o.y, u = (dx * Math.cos(a) - dy * Math.sin(a)) / (w / 2), q = (dx * Math.sin(a) + dy * Math.cos(a)) / (h / 2); return o.g >= CLE ? Math.abs(u) < 1 && Math.abs(q) < 1 : u * u + q * q < 1; }) : null;
      for (const o of tub) { if (o === tenu) continue; const t = now - S.it[o.id].at; if (t < 0) continue; const q = cl(t / 0.36, 0, 1), r = cl((t - 0.36) / 0.25, 0, 1), y = S.it[o.id].haut ? lerp(-160, o.y, q * q) : lerp(600, o.y, douce(cl(t / 0.16, 0, 1))); objet(o.g, o.x, y + (t > 1 ? 1.6 * Math.sin(now * 1.6 + o.id) : 0), o.a, (o === dessus ? 1.07 : 1) * (S.it[o.id].haut && r < 1 && r > 0 ? 1 + 0.12 * Math.sin(r * Math.PI) : 1)); }
      c.drawImage(I.mini_seau_bord, 416, 900);
      for (const q of S.chute) { const t = now - q.at; if (t < 1.2) objet(q.g, q.x + (q.x - 960) * 0.5 * t, q.y - 120 * t + 1500 * t * t, q.a + 220 * t * (q.x < 960 ? -1 : 1)); }
      // ce qui vole
      for (const f of m.flights) { const moi = f.from === seat, d = S.vol[f.serial], u = f.u, A = f.back ? [lx(f.to), 410] : moi && d.x !== undefined ? [d.x, d.y] : [cxs(f.from) - 60, 380], B = f.back ? (moi ? [960, 620] : [cxs(f.from) - 60, 400]) : f.kind >= CLE ? [lx(f.to), 410] : [cxs(f.to) - 60, 310], z = f.back ? lerp(0.5, moi ? 1 : 0.35, u) : lerp(moi ? 1 : 0.62, 0.45, u); objet(f.kind, lerp(A[0], B[0], u), lerp(A[1], B[1], u) - (moi && !f.back ? 70 : 170) * Math.sin(u * Math.PI), (d.a || 0) * (1 - u) + (f.back ? -1 : 1) * 360 * u, z); }
      if (tenu) { objet(tenu.g, tenu.x + 6, tenu.y + 12, tenu.a, 1.06, 0.25); objet(tenu.g, tenu.x, tenu.y, tenu.a, 1.06); }
      if (!over && v.t >= 0) patte(cur.x, cur.y, m.glue[seat] > 0);
      // des plumes, un peu partout, quand un seau s'est renversé
      if (over) for (let s = 0; s < N; s++) if (open[s] < 3) for (let i = 0; i < 9; i++) { const t = verse(s) - 0.5 - i * 0.05; if (t < 0 || t > 3) continue; const x = cxs(s) - 60 + (i - 4) * 34 * Math.min(1, t * 2.4) + 26 * Math.sin(t * 2.6 + i * 1.9), y = 330 - 150 * Math.sin(Math.min(1, t * 1.7) * Math.PI) + 92 * t * (1 + (i % 3) * 0.25); pose('mini_seau_plume_' + i % 3, x, y, 42, 66, 0.9 * Math.sin(t * 2.6 + i), 1, cl(3 - t, 0, 1)); }
    });
    pop(now); if (v.t >= 0 || over) timer(PORTE, 148, v, now); if (S.moins && now - S.moins < 1.4 && !over) txt('-3 S', PORTE + 66, 120 - 26 * (now - S.moins), 120, 60, 40, HOT, { stroke: 9, one: 1 });
    if (m.glue[seat] > 0 && !over) { const y = Math.min(cur.y + 150, 930); obox(cur.x - 130, y, 260, 40, CREME, 4); txt('TA PATTE COLLE !', cur.x - 126, y, 252, 41, 24, RED, { one: 1 }); }
  };
  // la souris du siège filmé : sur l'objet qu'il tient, et entre deux, en route vers le suivant
  const route = []; if (tr.id === 'seau') { tr.frames.forEach((f, i) => { const m = f[seat].seau, j = m.tub.indexOf(m.hold); let q = null; if (m.hold >= 0) for (let k = 0; k < m.tub.length; k += 5) if (m.tub[k] === m.hold) q = [m.tub[k + 2], m.tub[k + 3]]; route[i] = q; }); }
  const souris = i => { if (route[i]) return { x: route[i][0], y: route[i][1] }; let a = i, b = i; while (a >= 0 && !route[a]) a--; while (b < route.length && !route[b]) b++; const A = a >= 0 ? route[a] : [960, 960], B = b < route.length ? route[b] : A, n = Math.max(1, b - a), u = douce(cl(1 - (b - i) / Math.min(n, 14), 0, 1)); return { x: lerp(A[0], B[0], u), y: lerp(A[1], B[1], u) }; };
  return {
    seau: { draw: (now, v) => { G.img = tr.frames.findIndex(f => f[seat] === v); G.curs = souris(G.img); seau(now, v); },
      brief: now => { // la partie en trois secondes et demie : le Rat crie sa forme, ta patte sort la clé de ta baignoire et la lui apporte, son cadenas saute
        const t = now % 3.6, u = douce(cl((t - 0.9) / 1.1, 0, 1)), donne = t > 2.05, x = lerp(700, lx(1), u), y = lerp(810, 420, u) - 60 * Math.sin(u * Math.PI); porte(false, now, [-1, -1, -1]);
        [0, 1].forEach(s => poste(now, s, { open: s === 1 && donne ? 1 : 0, forme: s ? -1 : 5, ancien: 4, tombe: s === 1 && donne ? cl((t - 2.05) / 0.9, 0, 0.45) : 1, neuf: 1, vise: s === 1 && u > 0.5 && !donne, penche: -0.09 + 0.05 * Math.sin(now * 1.6 + s) })); c.drawImage(I.mini_seau_robinet, 880, 520); tele(now, donne ? 2 : 0);
        if (t > 0.25 && !donne) { const z = saute(cl((t - 0.25) / 0.2, 0, 1)); c.save(); c.translate(738, 322); c.scale(z, z); c.drawImage(I.mini_bulle, -40, -66, 264, 66); txt("L'ÉTOILE !", -30, -63, 244, 44, 28, INK, { one: 1 }); c.restore(); }
        [[0, 560, 800, -12], [1, 780, 690, 10], [11, 930, 840, -20], [8, 1060, 720, 8]].forEach(q => objet(q[0], q[1], q[2] + 3 * Math.sin(now * 1.6 + q[1]), q[3])); c.drawImage(I.mini_seau_bord, 416, 900); if (!donne) objet(CLE + 4, x, y, 14 * (1 - u), lerp(1, 0.8, u)); patte(x + 30 * cl((t - 2.05) / 0.5, 0, 1), y + 60 * cl((t - 2.05) / 0.5, 0, 1), false); },
      words: v => v.level === 2 ? ['LIBRES', "La marionnette boude. Elle avait prévu d'autres seaux."] : v.level === 1 ? ['À MOITIÉ LIBRES', 'La moitié des cadenas a sauté. Les seaux, eux, sont tombés.'] : ['DES PLUMES PARTOUT', 'De loin, on dirait des anges.'] }
  };
};
