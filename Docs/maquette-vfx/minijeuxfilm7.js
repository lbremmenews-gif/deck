// Les écrans du lot 7 pour l'aperçu en film (minijeuxfilm.js) : Le Machin.
// Mêmes mesures que UI/CombatScreen.LiveGames7.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans7 = k => {
  const { c, I, G, seat, tr, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, douce = u => u * u * (3 - 2 * u), saute = u => { const s = 1.70158, v = u - 1; return v * v * ((s + 1) * v + s) + 1; };
  const N = 4, BLOC = 0.86, VITRES = [[612, 104, 234, 468], [866, 104, 188, 468], [1074, 104, 234, 468]], FICHE = [1356, 146], COUPE = 868, SANG = 863, LIGNE0 = 290, LIGNEH = 52;
  const OBJETS = ['UN BEIGNET', 'UN PNEU', 'UN SAUCISSON', 'UN TECKEL', 'UN CACTUS', 'UN HÉRISSON', 'UN PARAPLUIE', 'UNE CHAUVE-SOURIS', 'UN FANTÔME', 'UN DRAP', 'UNE PIZZA', 'UNE HORLOGE', 'UNE PIEUVRE', 'UN LUSTRE', 'UNE SOUCOUPE', 'UN CHAPEAU', 'UN ACCORDÉON', 'UN RADIATEUR'];
  const FAITS = ['ÇA SE MANGE', "C'EST SUCRÉ", 'ÇA ROULE', 'ÇA SE GONFLE', "C'EST ROND", 'IL Y A UN TROU AU MILIEU', 'ÇA SE COUPE EN RONDELLES', 'ÇA PEND À UNE FICELLE', 'ÇA ABOIE', 'ÇA COURT APRÈS LA BALLE', "C'EST TOUT EN LONGUEUR", 'ÇA SENT FORT', 'ÇA VIT DANS UN POT', 'ÇA FAIT DES FLEURS', 'ÇA MANGE DES LIMACES', 'ÇA SE MET EN BOULE', 'ÇA PIQUE', 'ÇA NE SE CARESSE PAS', 'ÇA SERT QUAND IL PLEUT', "ÇA S'OUBLIE DANS LE TRAIN", 'ÇA VOLE', 'ÇA DORT LA TÊTE EN BAS', "C'EST NOIR", "ÇA S'OUVRE EN GRAND", 'ÇA FAIT PEUR', 'ÇA TRAVERSE LES MURS', 'ÇA SE REPASSE', 'ÇA VA SUR UN LIT', "C'EST BLANC", 'ÇA FLOTTE AU VENT', 'ÇA SORT DU FOUR', 'ÇA SE PARTAGE', 'ÇA FAIT TIC-TAC', "ÇA DONNE L'HEURE", "C'EST ROND ET PLAT", 'ÇA FAIT QUATRE QUARTS', "ÇA VIT DANS L'EAU", "ÇA CRACHE DE L'ENCRE", 'ÇA PEND AU PLAFOND', "ÇA S'ALLUME LE SOIR", 'ÇA A PLEIN DE BRAS', 'ÇA PREND DE LA PLACE', 'ÇA VIENT DU CIEL', 'ÇA ENLÈVE LES VACHES', 'ÇA SE MET SUR LA TÊTE', 'ÇA CACHE LES OREILLES', 'IL Y A UN REBORD', "ÇA S'ENVOLE", 'ÇA JOUE DE LA MUSIQUE', "ÇA S'ÉTIRE", 'ÇA CHAUFFE', "IL Y A DE L'EAU DEDANS", "C'EST PLEIN DE PLIS", "C'EST LOURD"];
  const cxs = s => (s + 0.5) * 1920 / N, jeton = (s, x, y, w, rot = 0, a = 1) => { c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(rot); c.drawImage(I['lien_rond_' + HEROES[s]], -w / 2, -w / 2, w, w); c.restore(); };
  // la tempête derrière les vitres : des traits de neige, puis le cadre par-dessus. beau : elle est finie (0 à 1)
  const fenetre = (now, beau) => {
    c.save(); c.beginPath(); VITRES.forEach(v => c.rect(...v)); c.clip();
    if (beau > 0) { c.save(); c.globalAlpha = beau; c.drawImage(I.mini_machin_dehors, 604, 98); c.restore(); }
    if (beau < 1) for (let i = 0; i < 34; i++) { const v = 620 + (i * 137 % 420), l = 46 + (i * 53 % 80), x = 1400 - ((now * v + i * 211) % 980), y = 60 + ((i * 97) % 520) + (1400 - x) * 0.36 - 90; c.globalAlpha = (0.35 + (i % 5) * 0.12) * (1 - beau); c.strokeStyle = '#ffffff'; c.lineWidth = 3 + i % 4 * 1.6; c.lineCap = 'round'; c.beginPath(); c.moveTo(x, y); c.lineTo(x + l, y - l * 0.36); c.stroke(); }
    c.globalAlpha = 1; if (beau > 0) { const u = saute(cl((beau - 0.45) / 0.55, 0, 1)); piece('mini_machin_bonhomme', 1122, 398 + 240 * (1 - u), 158, 224, 0.5, 1, 1, 0.05 * Math.sin(now * 3)); }
    c.restore(); c.drawImage(I.mini_machin_fenetre, 584, 78);
  };
  // le bloc au bout de sa chaîne : l'objet pris dedans, et l'étiquette qui dit ce que TU vois
  const bloc = (now, dy, thing, nom, a = 1) => {
    if (dy < -640) return; c.save(); c.translate(960, 40 + dy); c.rotate(0.016 * Math.sin(now * 1.15) + 0.00004 * dy * Math.sin(now * 9)); c.translate(-960, -40);
    for (let y = 68; y > -480; y -= 444) c.drawImage(I.mini_machin_chaine, 940, y - 456, 40, 480); const X = 758, Y = 162; c.drawImage(I.mini_machin_bloc, X, Y, 470 * BLOC, 440 * BLOC); if (thing >= 0) piece('mini_machin_objet_' + thing, X + 207 * BLOC - 118, Y + 243 * BLOC - 118, 236, 236); c.drawImage(I.mini_machin_glace, X, Y, 470 * BLOC, 440 * BLOC); piece('mini_machin_pince', 960 - 82, 70, 164, 146);
    if (nom) { c.drawImage(I.mini_machin_etiquette, 710, 528, 500, 84); txt('TU VOIS : ' + nom, 760, 542, 400, 62, 31, INK, { one: 1 }); } c.restore();
  };
  const cube = (now, x, dy, thing, haut, bas, col) => {
    if (dy < -640) return; c.save(); c.translate(x, 40 + dy); c.rotate(0.02 * Math.sin(now * 1.3 + x)); c.translate(-x, -40); for (let y = 108; y > -480; y -= 444) c.drawImage(I.mini_machin_chaine, x - 20, y - 456, 40, 480); const X = x - 164, Y = 162; c.drawImage(I.mini_machin_cube, X, Y); piece('mini_machin_objet_' + thing, X + 145 - 98, Y + 180 - 98, 196, 196); c.drawImage(I.mini_machin_cube_glace, X, Y); piece('mini_machin_pince', x - 62, 78, 124, 110); c.drawImage(I.mini_machin_etiquette, x - 170, 480, 340, 86); txt(haut, x - 140, 492, 280, 40, 26, col, { one: 1 }); txt(bas, x - 140, 526, 280, 32, 21, INK, { one: 1, thin: 1 }); c.restore();
  };
  const PLACES = [[-172, -34], [172, -34], [-178, 42], [178, 42]], acote = d => cxs(d) + (d < N / 2 ? 1 : -1) * 1920 / N;   // le mot saute à côté de la coupelle, pas dessus
  const bocalX = (i, n) => 48 + 524 * (i + 0.5) / n;
  const bocaux = (now, m, pleinA) => {
    for (let i = 0; i < m.rounds; i++) { const x = bocalX(i, m.rounds), k = m.marks[i], plein = k === '1' && !(i === m.marks.length - 1 && now < pleinA), u = cl((now - pleinA) / 0.3, 0, 1), s = i === m.marks.length - 1 && k === '1' && u < 1 && now >= pleinA ? 1 + 0.18 * Math.sin(u * Math.PI) : 1; if (k === '0') piece('mini_machin_bocal', x - 56, 466 - 112 - 15, 112, 142, 0.5, 0.5, 1, -Math.PI / 2); else piece(plein ? 'mini_machin_bocal_plein' : 'mini_machin_bocal', x - 56, 466 - 142, 112, 142, 0.5, 1, s, plein ? 0.02 * Math.sin(now * 5 + i * 2) : 0); }
    const n = [...m.marks].filter((q, i) => q === '1' && !(i === m.marks.length - 1 && now < pleinA)).length; obox(196, 490, 228, 30, '#f1ead7', 3); txt(n > m.need ? n + ' EN BOCAL !' : 'EN BOCAL : ' + n + ' SUR ' + m.need, 200, 490, 220, 31, 20, n >= m.need ? RED : INK, { one: 1 });
  };
  const fiche = (now, m, act) => {
    const [X, Y] = FICHE; c.drawImage(I.mini_machin_fiche, X, Y); const mine = m.said.filter(q => Math.floor(q / 10) === seat).map(q => q % 10), n = 2 - mine.length, on = m.phase === 0;
    txt(on ? n > 1 ? 'ENCORE 2 À DIRE' : n ? 'ENCORE 1 À DIRE' : 'TU AS TOUT DIT' : 'ON PIQUE !', X + 44, 224, 420, 54, 30, RED, { one: 1 });
    for (let i = 0; i < 6; i++) { const y = LIGNE0 + i * LIGNEH, dit = mine.includes(i); if (act === i) { box(X + 44, y + 2, 420, LIGNEH - 4, 'rgba(217,165,49,0.4)'); } obox(X + 54, y + 12, 28, 28, '#fffaf0', 2.5); if (dit) c.drawImage(I.mini_machin_coche, X + 50, y + 2, 48, 41); c.save(); c.globalAlpha = dit || (on && n > 0) ? 1 : 0.42; txt(FAITS[m.facts[i]], X + 98, y, 362, LIGNEH, 25, INK, { al: 'left', one: 1 }); c.restore(); }
  };
  const papiers = (now, m) => { const seen = {}; m.said.forEach((q, i) => { const s = Math.floor(q / 10), n = seen[s] = (seen[s] || 0) + 1, key = m.round + '-' + q; G.dits = G.dits || {}; if (!G.dits[key]) { G.dits[key] = now; snd(now, 'mini_machin_papier', 0.6, 0.9 + 0.05 * s); } const u = cl((now - G.dits[key]) / 0.22, 0, 1), y = n === 1 ? 682 : 740, x = cxs(s); piece('mini_machin_papier', x - 214, y - 27 + 60 * (1 - u), 428, 55, 0.5, 0.5, 0.6 + 0.4 * saute(u), (s * 7 + n * 3) % 5 * 0.007 - 0.014); if (u > 0.4) txt(FAITS[m.facts[q % 10]], x - 198, y - 26, 386, 50, 27, INK, { one: 1 }); }); };
  const vise = (m, u) => { // où est le fil : au-dessus de ceux qu'on montre le plus, puis de celui qu'il a choisi
    const n = [0, 1, 2, 3].map(d => m.votes.filter(q => q === d).length), most = Math.max(...n), L = [0, 1, 2, 3].filter(d => most > 0 && n[d] === most); return u < 0.62 && L.length > 1 ? L[Math.floor(u * 7) % L.length] : m.target;
  };
  const scene = (now, m, v) => {
    const over = v.over;
    // ce qui commence
    if (m.phase !== G.phase || m.round !== G.round) {
      if (m.round !== G.round && v.t >= 0) { snd(now, 'mini_machin_treuil', 0.7); }
      if (m.phase === 1 && m.target >= 0) { snd(now, 'mini_machin_chauffe', 0.7); } if (m.phase === 1 && m.target < 0) doPop(now, 960, 600, 'PERSONNE ?', HOT);
      if (m.phase === 2 && m.target >= 0) { G.finA = now; G.cible = m.target; G.hit = m.hit; if (m.hit) { snd(now, 'mini_machin_bond', 1); snd(now + 2.55, 'mini_machin_bocal', 0.9); shake(now, 16); doPop(now + 0.1, acote(m.target), 800, 'ÇA BOUGE !', HOT); G.pleinA = now + 2.6; G.blocs = [m.mine, m.other, m.copy]; } else { snd(now, 'mini_machin_pschit', 0.9); doPop(now + 0.1, acote(m.target), 800, 'SANG NORMAL !', OCRE); G.vapA = now; } }
      G.phase = m.phase; G.round = m.round;
    }
    const w = now - (G.finA === undefined ? -99 : G.finA), trouve = m.phase === 2 && m.hit;
    // le bloc et les deux petits
    const la = m.phase < 2 || (!m.hit && m.u < 0.8), lb = trouve && m.u > 0.06 && m.u < 0.9 && !(over && now - G.overAt > 0.3); G.dy = G.dy === undefined ? -700 : toward(G.dy, la && !over && v.t >= 0 ? 0 : -700, (la ? Math.max(240, -G.dy * 5.5) : 1700) / FPS); G.dy2 = G.dy2 === undefined ? -700 : toward(G.dy2, lb ? 0 : -700, (lb ? Math.max(260, -G.dy2 * 6) : 1700) / FPS); if (m.phase < 2 && !over) G.vu = m.mine;
    return { w, trouve };
  };
  const creature = (now, w, s, i, n) => { // le sang bondit, montre sa tête, puis file dans son bocal
    if (w < 0 || w >= 2.6) return; const x0 = cxs(s), bx = bocalX(i, n); let x = x0, y, k, z, r = 0;
    if (w < 0.2) { k = 0; z = 0.2 + 0.7 * w / 0.2; y = 812; } else if (w < 0.95) { const u = (w - 0.2) / 0.75; k = 1; z = 0.9 + 0.15 * Math.sin(u * Math.PI); y = 812 - 60 * u - 230 * Math.sin(u * Math.PI); r = 0.12 * Math.sin(w * 30); } else if (w < 1.85) { const u = (w - 0.95) / 0.9; k = 2; z = 0.9 + 0.08 * Math.sin(cl(u * 5, 0, 1) * Math.PI); y = 752; x = x0 + 9 * Math.sin(w * 21); r = 0.07 * Math.sin(w * 21); } else { const u = (w - 1.85) / 0.75; k = 1; z = lerp(0.9, 0.36, u); x = lerp(x0, bx, u); y = lerp(752, 410, u) - 210 * Math.sin(u * Math.PI); r = -u * 2.4 * Math.sign(x0 - bx || 1); }
    c.save(); c.translate(x, y); c.rotate(r); c.scale(z, z); c.drawImage(I['mini_machin_sang' + ['_0', '_1', ''][k]], -150, -150); jeton(s, 4, [-6, -40, -36][k], 74, -0.16); [[-34, -24, -0.7], [40, -18, 0.6]].forEach(q => { c.save(); c.translate(4 + q[0], [-6, -40, -36][k] + q[1]); c.rotate(q[2]); box(-17, -6, 34, 12, 'rgba(250,240,205,0.92)'); c.restore(); }); c.restore();
  };
  const machin = (now, v) => {
    const m = v.machin, over = v.over, wo = over ? now - G.overAt : -1, fin = over ? v.level : -1;
    if (over && !G.fin) { G.fin = 1; if (fin === 2) snd(now + 0.3, 'mini_machin_calme', 0.9); else if (fin === 0) { snd(now + 0.15, 'mini_machin_noir', 1); snd(now + 1.2, 'mini_machin_souffle', 0.9); } else snd(now + 0.3, 'mini_machin_the', 0.8); }
    world(now, () => {
      fenetre(now, fin === 2 ? douce(cl(wo / 1.3, 0, 1)) : 0); const e = scene(now, m, v);
      bocaux(now, m, G.pleinA === undefined ? -9 : G.pleinA); fiche(now, m, G.curs && G.curs.ligne);
      bloc(now, G.dy, G.vu === undefined ? -1 : G.vu, G.vu >= 0 ? OBJETS[G.vu] : '');
      if (G.blocs) { const moi = seat === G.blocs[2]; cube(now, 782, G.dy2, moi ? G.blocs[1] : G.blocs[0], 'LES AUTRES', OBJETS[moi ? G.blocs[1] : G.blocs[0]], INK); cube(now, 1138, G.dy2, moi ? G.blocs[0] : G.blocs[1], 'LA COPIE : ' + NAMES[G.blocs[2]], OBJETS[moi ? G.blocs[0] : G.blocs[1]], RED); }
      // le possédé sait tout : l'autre objet, et chez qui
      if (m.phase < 2 && m.copy >= 0 && !over && G.dy > -60) { obox(1180, 262, 144, 232, '#f1ead7', 4); obox(1180, 262, 144, 30, RED, 3); txt('TOI, TU SAIS', 1184, 262, 136, 31, 17, CREAM, { one: 1 }); txt(seat === m.copy ? 'LES AUTRES' : 'LA COPIE', 1184, 296, 136, 28, 18, INK, { one: 1 }); if (seat !== m.copy) txt(NAMES[m.copy], 1184, 322, 136, 30, 22, RED, { one: 1 }); piece('mini_machin_objet_' + m.other, 1194, 360, 116, 116); }
      papiers(now, m);
      const vide = (m.phase === 2 && m.hit) || (over && G.hit); for (let s = 0; s < N; s++) { const act = G.curs && G.curs.coupe === s && m.phase === 0; piece(vide && s === G.cible ? 'mini_machin_coupelle_vide' : 'mini_machin_coupelle', cxs(s) - 140, COUPE - 68, 280, 150, 0.5, 0.5, act ? 1.06 : 1); }
      // les médaillons de ceux qui montrent ce sang
      G.tok = G.tok || []; for (let s = 0; s < N; s++) { const d = m.votes[s] === undefined ? -1 : m.votes[s], t = G.tok[s] = G.tok[s] || { x: cxs(s), y: 1010, d: -1, a: 0 }; if (d !== t.d) { if (d >= 0) { snd(now, 'mini_machin_jeton', 0.6, 0.9 + 0.06 * s); if (t.d < 0) { t.x = cxs(s); t.y = 1000; } } t.d = d; } t.a = toward(t.a, d >= 0 ? 1 : 0, 6 / FPS); if (d >= 0) { const n = m.votes.slice(0, s).filter(q => q === d).length, p = PLACES[n], f = 1 - Math.exp(-14 / FPS); t.x = lerp(t.x, cxs(d) + p[0], f); t.y = lerp(t.y, COUPE + p[1], f); } if (t.a > 0.01) jeton(s, t.x, t.y, 74 * t.a, 0, t.a); }
      // le fil de cuivre
      if (m.phase === 1 && m.target >= 0) { const x = cxs(vise(m, m.u)); G.filX = G.filX === undefined ? x : lerp(G.filX, x, 1 - Math.exp(-13 / FPS)); G.filY = m.u < 0.2 ? lerp(-40, 640, douce(m.u / 0.2)) : m.u < 0.8 ? 640 + 12 * Math.sin(now * 7) : lerp(640, SANG, Math.pow((m.u - 0.8) / 0.2, 2)); G.filA = now; } else if (G.filY !== undefined) { if (now - G.filA > 0.2) G.filY -= 2400 / FPS; if (G.filY < -80) { G.filY = undefined; G.filX = undefined; } }
      if (G.filY !== undefined) piece('mini_machin_aiguille', G.filX - 60, G.filY - 326, 120, 340, 0.5, 0.96, 1, 0.05 * Math.sin(now * 5));
      if (G.vapA !== undefined) { const u = (now - G.vapA) / 1.1; if (u < 1) { const s = 0.3 + 0.5 * douce(Math.min(1, u * 2)); c.save(); c.globalAlpha = 0.9 * (1 - cl((u - 0.35) / 0.65, 0, 1)); piece('mini_machin_vapeur', cxs(G.cible) - 110, 830 - 176 - 120 * u, 220, 220, 0.5, 0.8, s, 0.2 * u); c.restore(); } }
      if (G.hit) creature(now, e.w, G.cible, m.marks.length - 1, m.rounds);
      if (over && fin === 1) { /* dehors, la tempête continue ; la trappe bat */ }
    });
    if (fin === 0) { const a = wo < 0.15 ? 0 : wo < 0.3 ? 0.9 : wo < 0.42 ? 0.25 : 0.93; box(0, 0, 1920, 984, 'rgba(8,5,16,' + a + ')'); [[330, 300, 0, 1], [1540, 236, 1, 1.35], [960, 330, 2, 1.7], [1240, 660, 0, 2.05], [470, 620, 1, 2.3]].forEach(q => { const u = cl((wo - q[3]) / 0.16, 0, 1); if (u > 0) { const cligne = Math.sin(now * 1.7 + q[3] * 9) > 0.96 ? 0.1 : 1; c.save(); c.translate(q[0], q[1]); c.scale(1, u * cligne); c.drawImage(I['mini_machin_yeux_' + q[2]], -150, -80); c.restore(); } }); }
    pop(now); if (m.phase === 0) timer(1790, 122, v, now);
    // la main du joueur : elle va cliquer ce que le robot clique
    if (!over && G.curs) { const q = G.curs; c.drawImage(I.visee_point, q.x - 20, q.y - 20, 40, 40); }
  };
  // les gestes du siège filmé, relevés d'avance : sa souris part un peu avant
  const gestes = []; { let dits = 0, vote = -1, rnd = -1; if (tr.id === 'machin') tr.frames.forEach((f, i) => { const m = f[seat].machin; if (m.round !== rnd) { rnd = m.round; dits = 0; vote = -1; } const mine = m.said.filter(q => Math.floor(q / 10) === seat); if (mine.length > dits) { dits = mine.length; gestes.push({ i, ligne: mine[dits - 1] % 10 }); } if (m.votes[seat] >= 0 && m.votes[seat] !== vote) { vote = m.votes[seat]; gestes.push({ i, coupe: vote }); } }); }
  const souris = i => { const g = gestes.find(q => q.i >= i), p = [...gestes].reverse().find(q => q.i < i), au = q => q.ligne !== undefined ? [FICHE[0] + 250, LIGNE0 + (q.ligne + 0.6) * LIGNEH] : [cxs(q.coupe) + 40, COUPE + 6], a = p ? au(p) : [1500, 700], b = g ? au(g) : a, n = 20, u = g ? douce(cl(1 - (g.i - i) / n, 0, 1)) : 0; const pres = g && g.i - i < 4 ? g : p && i - p.i < 4 ? p : {}; return { x: lerp(a[0], b[0], u), y: lerp(a[1], b[1], u) - 40 * Math.sin(u * Math.PI), ligne: pres.ligne, coupe: pres.coupe }; };
  return {
    machin: { draw: (now, v) => { G.img = tr.frames.findIndex(f => f[seat] === v); G.curs = v.t >= 0 ? souris(G.img) : null; machin(now, v); },
      brief: now => { fenetre(now, 0); const t = Math.floor(now / 1.5) % 2; bocaux(now, { rounds: 3, marks: '', need: 2 }, -9); bloc(now, 0, t ? 1 : 0, t ? OBJETS[1] : OBJETS[0]); [240, 720].forEach(x => c.drawImage(I.mini_machin_coupelle, x - 140, COUPE - 68)); piece('mini_machin_sang', 720 - 100, 690 - 20 * Math.abs(Math.sin(now * 5)), 200, 200, 0.5, 1); },
      words: v => v.level === 2 ? ['EN BOCAL', "La tempête s'arrête. Dehors, un bonhomme de neige vous fait signe. Personne ne l'a fait."] : v.level === 1 ? ['IL EN RESTE', "Une copie est en bocal. Les autres reprennent du thé avec vous."] : ['LUMIÈRES ÉTEINTES', "Aucune copie n'est en bocal. Et quelqu'un respire juste derrière vous."] }
  };
};
