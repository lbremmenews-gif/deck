// Les écrans du lot 12 pour l'aperçu en film (minijeuxfilm.js) : La Chaîne Fantôme.
// Mêmes mesures que UI/CombatScreen.LiveGames12.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans12 = k => {
  const { c, I, G, seat, tr, teinte, HEROES, NAMES, FPS, box, obox, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, N = 4, douce = u => u * u * (3 - 2 * u), saute = u => { const s = 1.70158, v = u - 1; return v * v * ((s + 1) * v + s) + 1; };
  const VX = 295, VY = 140, VW = 1100, VH = 700, CALME = 125, PZ = 0.6;   // la vitre ; le rond de neige calme ; la taille des pattes
  const TEINTES = { rat: '#e8604a', crapaud: '#7fb487', hibou: '#eebb4e', serpent: '#6a8fdc', poisson: '#f09a55', chien: '#b996dd' };
  const pose = (n, x, y, w, h, rot = 0, s = 1, a = 1, sx = 1) => { if (a <= 0 || s <= 0) return; c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(rot); c.scale(s * sx, s); c.drawImage(typeof n === 'string' ? I[n] : n, -w / 2, -h / 2, w, h); c.restore(); };

  // ---- la neige. Une seule image : dehors elle saute dix fois par seconde, dans mon rond elle ne bouge plus, et le fantôme en est un morceau qui se promène
  const neige = (dx, dy, sx = 1) => { dx = ((dx % VW) + VW) % VW; dy = ((dy % VH) + VH) % VH; c.save(); c.translate(VX + VW / 2, VY); c.scale(sx, 1); c.translate(-VW / 2, 0); for (const a of [dx, dx - VW]) for (const b of [dy, dy - VH]) c.drawImage(I.mini_chaine_neige, a, b, VW, VH); c.restore(); };
  // (la neige qui saute est recopiée à la taille du film, sans la redimensionner à chaque image : c'est ce qui coûtait le plus)
  const Z = c.canvas.width / 1920, GW = Math.ceil(VW * Z), GH = Math.ceil(VH * Z), petites = [1, -1].map(d => { const m = document.createElement('canvas'); m.width = GW; m.height = GH; const g = m.getContext('2d'); if (d < 0) { g.translate(GW, 0); g.scale(-1, 1); } g.drawImage(I.mini_chaine_neige || I['mini_' + tr.id], 0, 0, GW, GH); return m; });
  const bouillonne = now => { const q = Math.floor(now * 11), dx = q * 397 % GW, dy = q * 61 % GH, x0 = Math.floor(VX * Z), y0 = Math.floor(VY * Z); c.save(); c.setTransform(1, 0, 0, 1, 0, 0); for (const a of [dx, dx - GW]) for (const b of [dy, dy - GH]) c.drawImage(petites[q % 2], x0 + a, y0 + b); c.restore(); };
  const vitre = fn => { c.save(); c.beginPath(); c.rect(VX, VY, VW, VH); c.clip(); fn(); c.restore(); };
  // un morceau de neige en forme de fantôme (ou de chaise) ; son bas et son haut tombent toujours sur les rangées de cinq : arrêté, rien ne le trahit
  const decoupe = {}, morceau = (id, kind) => { const n = id + '_' + kind; if (decoupe[n]) return decoupe[n]; const m = document.createElement('canvas'); m.width = 200; m.height = 236; const g = m.getContext('2d'), a = id * 211 % 880, b = (id * 47 % 90) * 5; g.drawImage(I.mini_chaine_neige, -a, -b, VW, VH); g.globalCompositeOperation = 'destination-in'; g.drawImage(I['mini_chaine_forme_' + kind], 0, 0, 200, 236); return decoupe[n] = m; };
  const flotte = (t, vite) => { const x = t.x - 100, y = VY + Math.round((t.y - 114 - VY) / 5) * 5; c.drawImage(morceau(t.id, t.kind), x, y); if (vite > 0.02) { c.save(); c.globalAlpha = 0.17 * vite; c.drawImage(I['mini_chaine_forme_' + t.kind], x, y, 200, 236); c.restore(); } };
  const cadre = () => c.drawImage(I.mini_chaine_cadre, 255, 100, 1180, 780);

  // ---- le salon : les boutons, la molette, les chaises qui s'empilent, la poupée
  const BX = [1497, 1593], BY = [462, 534, 606], PILE = [[104, 0], [92, 3.04], [120, 0.1], [82, 1.45], [112, 3.3], [94, -0.16], [126, 1.7], [98, 0.05], [112, 3.1], [90, 0.2], [108, 1.5], [96, 0]], PZH = 0.5;
  const haut = i => 742 - 70 - i * 62, chaise = (x, y, rot = 0, s = PZH, a = 1, sx = 1) => pose('mini_chaine_chaise', x, y, 200, 280, rot, s, a, sx);
  const panneau = (now, m, S) => {
    pose('mini_chaine_molette', 1545, 330, 150, 150, S.cran);
    for (let i = 0; i < m.goal; i++) { const x = BX[i % 2], y = BY[i >> 1], on = i < m.freed && !(i === m.freed - 1 && now - S.prisAt < 0.75), cur = i === m.freed && Math.floor(now * 2.6) % 2 === 0, z = 0.9 + (i === m.freed - 1 ? 0.25 * Math.max(0, 1 - (now - S.prisAt - 0.75) / 0.3) * (now - S.prisAt > 0.75 ? 1 : 0) : 0); if (on) pose('mini_lueur', x, y, 170, 150, 0, 1, 0.5); pose('mini_chaine_bouton_' + (on || cur ? 1 : 0), x, y, 96, 72, 0, z, cur ? 0.85 : 1); txt('' + (i + 1), x - 40, y - 30, 80, 58, 32, on || cur ? INK : '#cfc6da', { one: 1 }); }
  };
  const pile = (now, S) => S.chaises.forEach((q, i) => { const p = PILE[i % PILE.length], y1 = haut(i), t = now - q.at; if (t < 0) return; if (q.de) { const u = cl(t / 0.75, 0, 1), e = douce(u); if (u < 1) { chaise(lerp(q.de[0], p[0], e), lerp(q.de[1], y1, e) - 230 * Math.sin(u * Math.PI), p[1] + (1 - e) * 7, lerp(0.7, PZH, e)); return; } } const v = t - (q.de ? 0.75 : 0), w = 0.16 * Math.exp(-3.4 * v) * Math.sin(v * 21); chaise(p[0], y1, p[1] + w, PZH * (q.de ? 1 : saute(cl(v / 0.2, 0, 1)))); });
  const poupee = (now, freed, lx, ly, S) => { const z = 0.62 + 0.045 * S.proche, x = 1790, y = 560, P2 = [[96, 132], [160, 128]]; c.save(); c.translate(x, y); c.rotate(0.02 * Math.sin(now * 0.9)); c.scale(z, z); c.drawImage(I.mini_chaine_poupee, -128, -130, 260, 400); S.rx = lerp(S.rx, lx, 0.25); S.ry = lerp(S.ry, ly, 0.25); P2.forEach(e => c.drawImage(I.mini_chaine_pupille, e[0] - 128 + 12 * S.rx - 16, e[1] - 130 + 12 * S.ry - 16, 32, 32)); c.restore(); };
  // une patte sur la vitre : la paume est au point, la manche descend et se perd
  const patte = (s, x, y, a = 1, z = PZ, rot = 0) => { c.save(); c.globalAlpha = a; c.translate(x, y); c.rotate(rot); c.scale(z, z); c.drawImage(I['mini_ouija_patte_' + HEROES[s]], -160, -84, 320, 420); c.restore(); };
  const conseil = (s, col = CREAM) => { obox(430, 914, 830, 54, col, 5); txt(s, 446, 915, 798, 54, 28, INK, { one: 1 }); };
  const mot = (now, x, y, s, col) => { G.ch.mot = { at: now, x: cl(x, VX + 290, VX + VW - 290), y: y < 470 ? y + 158 : y - 162, s, col }; };
  const leMot = now => { const q = G.ch.mot, t = q ? now - q.at : 9; if (t > 1.5) return; const z = saute(cl(t / 0.18, 0, 1)); c.save(); c.globalAlpha = cl((1.5 - t) / 0.25, 0, 1); c.translate(q.x, q.y); c.scale(z, z); c.drawImage(teinte('ruban_titre', q.col), -290, -40, 580, 80); txt(q.s, -225, -39, 450, 76, 34, q.col === OCRE ? INK : CREAM, { one: 1 }); c.restore(); };
  const LEGENDES = ['Météo : il neige partout, même dans la télé.', "C'est prêt : la soupe vous regarde.", 'Quatre chaises en bois, dont une possédée.', "La course d'escargots, en direct, troisième jour.", 'Avis de recherche : on ne sait plus qui.', 'Fin des programmes.'];
  const NOM = s => 'Le ' + NAMES[s][0] + NAMES[s].slice(1).toLowerCase();

  const chaine = (now, v) => {
    const m = v.chaine, over = v.over, S = G.ch = G.ch || { cran: 0, proche: 0, prisAt: -9, fuiAt: -9, jus: [-9, -9, -9, -9], choc: [0, 0, 0, 0], chaises: [{ at: -9 }], rx: 0, ry: 0, taps: {}, cris: {}, choses: {}, px: m.px.slice(), py: m.py.slice(), tenu: 0, main: 0 };
    // ---- ce qui vient de changer
    if (isNew('pris', m.caught)) { S.prisAt = now; S.pris = [m.cx, m.cy]; S.sens = m.cx < 845 ? -1 : 1; snd(now, 'mini_chaine_pop', 1); snd(now + 0.72, 'mini_chaine_bouton', 0.8); snd(now + 0.1, 'mini_chaine_clac', 0.8); if (!over) { snd(now + 0.18, 'mini_chaine_image_' + (m.freed - 1), 0.75); S.chaises.push({ at: now + 1.1 }); snd(now + 1.1, 'mini_chaine_chaise', 0.6); snd(now + 0.5, 'mini_chaine_pieds', 0.6); } shake(now, 9); }
    if (isNew('fui', m.fled)) { S.fuiAt = now; S.fui = [m.cx, m.cy]; snd(now, 'mini_chaine_rire', 0.9); mot(now, m.cx, m.cy, S.mains >= m.need - 1 && m.need > 1 ? 'IL MANQUAIT UNE PATTE !' : NAMES[m.first] + ', TROP TÔT !', HOT); }
    if (isNew('chaise', m.popped)) { S.chaises.push({ at: now, de: [m.hx, m.hy] }); snd(now, 'mini_chaine_chaise_sort', 1); snd(now + 0.75, 'mini_chaine_chaise', 0.8); shake(now, 12); mot(now, m.hx, m.hy, "CE N'ÉTAIT QU'UNE CHAISE !", OCRE); }
    for (let s = 0; s < N; s++) { if (m.shocks[s] > 0 && S.choc[s] === 0) { S.jus[s] = now; snd(now, 'mini_chaine_jus', s === seat ? 0.9 : 0.5); if (s === seat) shake(now, 14); } S.choc[s] = m.shocks[s]; }
    for (const q of m.taps) if (!S.taps[q.serial]) { S.taps[q.serial] = now; snd(now, q.on === 1 ? 'mini_chaine_touche' : 'mini_chaine_patte', q.on === 1 ? 0.8 : q.seat === seat ? 0.6 : 0.35, q.on === 1 ? 1 + 0.12 * m.hands.length : 1); }
    for (const q of m.calls) if (!S.cris[q.serial]) { S.cris[q.serial] = now; snd(now, 'mini_chaine_ici', q.seat === seat ? 0.5 : 0.8); }
    if (m.held) S.mains = m.hands.length; const f = 1 - Math.exp(-22 / FPS); for (let s = 0; s < N; s++) { S.px[s] = lerp(S.px[s], m.px[s], f); S.py[s] = lerp(S.py[s], m.py[s], f); }
    S.cran = lerp(S.cran, m.freed * TAU / 6, 1 - Math.exp(-14 / FPS)); S.proche = lerp(S.proche, m.freed, 1 - Math.exp(-3 / FPS));
    // ce qui flotte près de moi : la place, un peu lissée, et la vitesse
    const vus = {}; let bouge = null; for (const t of m.things) { const o = S.choses[t.id], d = o ? Math.hypot(t.x - o.vx, t.y - o.vy) * FPS : 0; vus[t.id] = { id: t.id, kind: t.kind, x: t.x, y: t.y, vx: t.x, vy: t.y, vite: o ? lerp(o.vite, cl(d / 190, 0, 1), 0.3) : 0 }; if (d > 60 && Math.hypot(t.x - S.px[seat], t.y - S.py[seat]) < CALME + 30) bouge = t; } S.choses = vus;
    if (bouge && now - (S.souffle || -9) > 1.1 && !m.show) { S.souffle = now; snd(now, 'mini_chaine_souffle', 0.55, 0.9 + 0.2 * Math.abs(Math.sin(now * 3))); }
    if (over) return fin(now, v, S);

    const jus = m.shocks[seat] > 0, montre = m.show > 0, bare = m.bare; let mx = S.px[seat], my = S.py[seat];
    world(now, () => {
      // la vitre
      vitre(() => {
        bouillonne(now); box(VX, VY, VW, VH, 'rgba(12,16,34,0.3)');
        if (v.t >= 0 && !montre) {
          if (!jus) { c.save(); c.beginPath(); c.arc(mx, my, CALME, 0, TAU); c.clip(); neige(0, 0); for (const q in vus) flotte(vus[q], vus[q].vite); c.restore(); }
          if (bare) for (const q in vus) c.drawImage(I['mini_chaine_contour_' + vus[q].kind], vus[q].x - 100, vus[q].y - 114, 200, 236);
          for (let q = 1; q <= N; q++) { const s = (seat + q) % N; if (!(m.shocks[s] > 0)) pose(teinte('mini_chaine_anneau', s === seat ? '#ffffff' : TEINTES[HEROES[s]]), S.px[s], S.py[s], 280, 280, 0, 0.995, s === seat ? 1 : 0.5); }
        }
        if (montre) { const a = 1 - m.show, u = cl(a / 0.09, 0, 1) * cl((1 - a) / 0.1, 0, 1); c.save(); c.globalAlpha = u; c.drawImage(I['mini_chaine_image_' + (m.freed - 1)], VX, VY, VW, VH); c.restore(); if (u > 0.95) { box(VX, 742, VW, 66, 'rgba(13,10,18,0.82)'); txt(LEGENDES[m.freed - 1], VX + 90, 743, VW - 180, 64, 38, CREAM, { one: 1 }); } }
        // le décompte : une main sort de la télé, tâte la pièce, et rentre
        if (v.t < 0) { const t = v.t + 3, u = t < 2.4 ? douce(cl(t / 1.1, 0, 1)) : 1 - douce(cl((t - 2.4) / 0.35, 0, 1)); if (t > 0 && !S.main) { S.main = 1; snd(now, 'mini_chaine_main', 0.9); } pose('mini_chaine_main', 600 + 16 * Math.sin(now * 2.1), 250 + 240 * u, 420, 520, 0.1 * Math.sin(now * 1.7), 0.35 + 1.0 * u, cl(u * 3, 0, 1)); }
      });
      cadre(); panneau(now, m, S); pile(now, S); poupee(now, m.freed, montre || v.t < 0 ? 0 : m.lookX, montre || v.t < 0 ? 0 : m.lookY, S);
      if (v.t < 0) return;
      // les traces de pattes qui restent sur la vitre
      for (const q of m.taps) { const t = now - S.taps[q.serial], h = HEROES[q.seat]; pose(teinte('mini_chaine_trace', TEINTES[h]), q.x, q.y, 100, 100, 0, 1 + 0.25 * Math.max(0, 1 - t / 0.12), 0.9 * cl(1 - t, 0, 1)); }
      // « Ici ! » : un rond qui s'élargit, le médaillon de celui qui crie
      for (const q of m.calls) { const t = now - S.cris[q.serial], h = HEROES[q.seat]; for (let i = 0; i < 2; i++) { const u = (t - 0.28 * i) / 0.9; if (u > 0 && u < 1) pose(teinte('mini_chaine_anneau', TEINTES[h]), q.x, q.y, 280, 280, 0, 0.3 + 1.1 * douce(u), 1 - u); } if (q.seat !== seat && t < 2) { const z = saute(cl(t / 0.2, 0, 1)); pose('lien_rond_' + h, q.x, q.y - 118, 78, 78, 0, z, cl((2 - t) / 0.3, 0, 1)); } }
      // le fantôme que quelqu'un touche : tout le monde le voit, le temps que les autres posent leur patte
      if (m.held) { if (!S.tenu) S.tenu = now; const u = saute(cl((now - S.tenu) / 0.12, 0, 1)); pose('mini_lueur', m.gx, m.gy, 420, 420, 0, 1, 0.7); pose('mini_chaine_drap_0', m.gx + 5 * Math.sin(now * 60), m.gy, 200, 236, 0.05 * Math.sin(now * 47), 0.85 + 0.2 * u); for (let i = 0; i < m.need; i++) { const x = m.gx + (i - (m.need - 1) / 2) * 62, y = m.gy - 152, on = i < m.hands.length; c.fillStyle = INK; c.beginPath(); c.arc(x, y, 30, 0, TAU); c.fill(); c.fillStyle = on ? TEINTES[HEROES[m.hands[i]]] : '#4a4256'; c.beginPath(); c.arc(x, y, 25, 0, TAU); c.fill(); pose('mini_chaine_trace', x, y, 38, 38, 0, 1, on ? 1 : 0.25); } } else S.tenu = 0;
      // les pattes, et mon rond
      for (let q = 1; q <= N; q++) { const s = (seat + q) % N, h = HEROES[s], me = s === seat, x = S.px[s], y = S.py[s], z = m.shocks[s] > 0, w = z ? 5 * Math.sin(now * 70 + s) : 0; patte(s, x + w, y, 1, PZ * (me ? 1 : 0.92)); if (z) pose('mini_chaine_jus_' + Math.floor(now * 14) % 2, x, y, 240, 240, 0, 0.72 + 0.25 * cl(1 - (now - S.jus[s]) / 0.3, 0, 1), cl(m.shocks[s] * 4, 0, 1)); }
      // il se sauve en riant
      const tf = now - S.fuiAt; if (tf < 0.6 && S.fui) pose('mini_chaine_drap_1', S.fui[0] + 10 * Math.sin(now * 40), S.fui[1] - 60 * tf, 200, 236, 0.12 * Math.sin(now * 33), 1.05 + 0.5 * tf, cl((0.6 - tf) / 0.35, 0, 1));
      // attrapé : le drap sort de la télé et file au bouton ; l'ange, tout nu, se sauve sur le tapis
      const tp = now - S.prisAt; if (tp < 0.8 && S.pris) { const i = m.freed - 1, u = cl((tp - 0.16) / 0.6, 0, 1), e = u * u, z = tp < 0.16 ? 1.05 + 0.45 * saute(tp / 0.16) : lerp(1.5, 0.16, e); pose('mini_chaine_drap_0', lerp(S.pris[0], BX[i % 2], e), lerp(S.pris[1], BY[i >> 1], e) - 170 * Math.sin(u * Math.PI), 200, 236, S.sens * 6.28 * e, z); }
      if (tp > 0.3 && tp < 1.9 && S.pris) { const u = (tp - 0.3) / 1.6, x = S.pris[0] + S.sens * 1500 * u * u; pose('mini_chaine_fuyard_' + Math.floor(now * 9) % 2, x, 896 - 14 * Math.abs(Math.sin(now * 14)), 200, 204, 0.06 * S.sens, saute(cl((tp - 0.3) / 0.15, 0, 1)) * 0.8, 1, S.sens); }
    });
    // ---- autour : l'heure (l'horloge de la télé), et ce qu'il faut faire
    timer(1545, 179, v, now);
    if (v.t >= 0) {
      const n = 'Chaîne ' + Math.min(m.goal, m.freed + 1) + ' sur ' + m.goal, chaises = m.freed === 2 || m.freed === 3 || m.freed === 5;
      if (montre || now - S.prisAt < 1.9) { /* l'ange passe */ }
      else if (jus) conseil('Tu as pris le jus : ta patte ne calme plus la neige.', '#f0b7a8');
      else if (bouge && !bare) conseil(chaises ? 'Ça bouge ! Un fantôme, ou une chaise ? Regarde bien.' : 'Il est là ! Clic droit pour crier « Ici ! », et suis-le.', '#f6d98b');
      else conseil(n + (m.freed >= 4 ? ' : ils sont deux. Choisissez le même !' : ' : il faut ' + m.need + ' pattes dessus, ensemble.'));
    }
    leMot(now); pop(now);
  };

  // ---- la fin. Gagné : la télé s'éteint, et les chaises s'en vont avec la table, à la queue leu leu. À moitié : de la publicité. Perdu : elle avale les meubles
  const fin = (now, v, S) => {
    const m = v.chaine, t = now - G.overAt, L = v.level; if (!S.fin) { S.fin = 1; if (L === 2) { snd(now + 0.1, 'mini_chaine_image_5', 0.7); snd(now + 1.15, 'mini_chaine_eteint', 1); for (let i = 0; i < 5; i++) snd(now + 1.7 + i * 0.42, 'mini_chaine_sautille', 0.7, 0.9 + 0.08 * (i % 3)); } else if (L === 1) { snd(now + 0.2, 'mini_chaine_image_2', 0.8); } else { snd(now + 0.15, 'mini_chaine_avale', 1); snd(now + 1.5, 'mini_chaine_rire', 0.9); } }
    world(now, () => {
      if (L === 2) {
        vitre(() => { box(VX, VY, VW, VH, '#0b0e18'); const a = cl(t / 0.12, 0, 1), u = cl((t - 1.1) / 0.16, 0, 1), w = cl((t - 1.26) / 0.18, 0, 1); if (u < 1) { const h = lerp(1, 0.012, u); c.save(); c.globalAlpha = a; c.drawImage(I.mini_chaine_image_5, VX, VY + VH / 2 * (1 - h), VW, VH * h); c.restore(); if (u > 0.6) box(VX, 490 - VH * h / 2, VW, VH * h, 'rgba(255,255,255,' + (u - 0.6) * 2 + ')'); } else if (w < 1) box(845 - 550 * (1 - w), 486, 1100 * (1 - w), 8, '#ffffff'); else { const g = cl(1 - (t - 1.44) / 1.4, 0, 1); pose('mini_lueur', 845, 490, 160, 160, 0, 0.4 + 0.6 * g, g); c.save(); c.globalAlpha = g; c.fillStyle = '#ffffff'; c.beginPath(); c.arc(845, 490, 9 * g + 2, 0, TAU); c.fill(); c.restore(); } });
        cadre(); panneau(now, m, S); poupee(now, 6, 0, 0, S);
        // les chaises descendent de la pile et partent sur le bandeau de fin, l'une derrière l'autre
        const n = Math.max(6, Math.min(S.chaises.length, 7)); for (let i = 0; i < n; i++) { const d = t - 1.5 - i * 0.34, p = PILE[i % PILE.length], y1 = haut(i); if (d < 0) { chaise(p[0], y1, p[1]); continue; } const u = cl(d / 0.5, 0, 1); if (u < 1) { chaise(lerp(p[0], 170, u), lerp(y1, 606, u * u) - 80 * Math.sin(u * Math.PI), p[1] * (1 - u), lerp(0.5, 0.74, u)); continue; } const w = d - 0.5, h = Math.abs(Math.sin(w * 7.2)); chaise(170 + 235 * w, 606 - 62 * h, 0.16 * Math.sin(w * 7.2), 0.74); }
        return;
      }
      if (L === 1) {
        vitre(() => { bouillonne(now); const a = 0.5 + 0.5 * Math.sin(now * 2.3) > 0.12 ? 0.86 : 0.35; c.save(); c.globalAlpha = a * cl(t / 0.3, 0, 1); c.drawImage(I.mini_chaine_image_2, VX, VY + (Math.sin(now * 2.3) < -0.7 ? 30 * Math.sin(now * 40) : 0), VW, VH); c.restore(); });
        cadre(); panneau(now, m, S); pile(now, S); poupee(now, m.freed, -1, 0, S); return;
      }
      // perdu : tout s'envole vers la vitre, en tournant ; il reste les murs, et une main qui salue
      const u = cl((t - 0.1) / 1.0, 0, 1); if (u < 1) c.drawImage(I.mini_chaine, 0, 0, 1920, 1080); c.save(); c.globalAlpha = douce(cl(t / 0.35, 0, 1)); c.drawImage(I.mini_chaine_vide, 0, 0, 1920, 1080); c.restore();
      vitre(() => { bouillonne(now); box(VX, VY, VW, VH, 'rgba(12,16,34,0.35)'); if (u >= 1) { const w = t - 1.1, z = saute(cl(w / 0.35, 0, 1)); poupeeDans(1130, 470, now, z); c.save(); c.translate(560 , 760); c.rotate(Math.PI + 0.24 * Math.sin(now * 5.2)); c.scale(1.15 * z, 1.15 * z); c.drawImage(I.mini_chaine_main, -210, 0, 420, 520); c.restore(); } });
      cadre(); panneau(now, m, S);
      if (u < 1) { const e = u * u; S.chaises.forEach((q, i) => { const p = PILE[i % PILE.length]; chaise(lerp(p[0], 845, e), lerp(haut(i), 490, e), p[1] + 9 * e * (i % 2 ? 1 : -1), lerp(0.5, 0.05, e)); }); c.save(); c.translate(lerp(1790, 845, e), lerp(560, 490, e)); c.rotate(-8 * e); const z = lerp(0.62, 0.05, e); c.scale(z, z); c.drawImage(I.mini_chaine_poupee, -128, -130, 260, 400); [[96, 132], [160, 128]].forEach(q => c.drawImage(I.mini_chaine_pupille, q[0] - 144, q[1] - 146, 32, 32)); c.restore(); }
    });
    pop(now);
  };
  const poupeeDans = (x, y, now, z) => { c.save(); c.translate(x, y); c.rotate(0.05 * Math.sin(now * 1.6)); c.scale(1.05 * z, 1.05 * z); c.drawImage(I.mini_chaine_poupee, -128, -130, 260, 400); [[96, 132], [160, 128]].forEach(q => c.drawImage(I.mini_chaine_pupille, q[0] - 144, q[1] - 146 + 5, 32, 32)); c.globalAlpha = 0.25; c.globalCompositeOperation = 'source-atop'; c.restore(); };

  return {
    chaine: { draw: chaine,
      brief: now => { // la partie en six secondes : une patte cherche, le fantôme bouge, elle crie, les autres arrivent, « hop », il sort
        const t = now % 6, S = { cran: 0, proche: 0, prisAt: -9, rx: 0, ry: 0, chaises: [{ at: -9 }] }, m = { goal: 6, freed: t > 4.4 ? 1 : 0 }, gx = 760 + 90 * Math.sin(t * 1.5), gy = 430 + 60 * Math.sin(t * 2.3), pris = t > 4.1;
        const x = t < 1.2 ? lerp(400, 700, douce(t / 1.2)) : lerp(700, gx, douce(cl((t - 1.2) / 0.5, 0, 1))), y = t < 1.2 ? lerp(640, 470, douce(t / 1.2)) : lerp(470, gy, douce(cl((t - 1.2) / 0.5, 0, 1)));
        vitre(() => { bouillonne(now); box(VX, VY, VW, VH, 'rgba(12,16,34,0.3)'); if (!pris) { c.save(); c.beginPath(); c.arc(x, y, CALME, 0, TAU); c.clip(); neige(0, 0); flotte({ id: 3, kind: 0, x: gx, y: gy }, 1.9); c.restore(); } }); cadre(); panneau(now, m, S); pile(now, S); poupee(now, 0, -0.98, -0.1, S);
        if (!pris) pose(teinte('mini_chaine_anneau', '#ffffff'), x, y, 280, 280); if (t > 2 && t < 3.4) { const u = (t - 2) / 0.9; if (u < 1) pose(teinte('mini_chaine_anneau', TEINTES.rat), x, y, 280, 280, 0, 0.3 + 1.1 * u, 1 - u); const z = saute(cl((t - 2) / 0.2, 0, 1)); c.save(); c.translate(x - 20, y - 190); c.scale(z, z); obox(-110, -36, 220, 72, CREAM, 6); txt('ICI !', -100, -36, 200, 72, 46, INK, { one: 1 }); c.restore(); }
        if (pris) { const u = cl((t - 4.1) / 0.18, 0, 1), w = cl((t - 4.9) / 0.6, 0, 1); pose('mini_lueur', gx, gy, 460, 460, 0, 1, 0.7 * (1 - w)); pose('mini_chaine_drap_0', gx + 4 * Math.sin(now * 50), gy - 60 * w, 200, 236, 0.05 * Math.sin(now * 41), 0.9 + 0.5 * saute(u), 1 - w); }
        const b = cl((t - 2.5) / 0.9, 0, 1), e = douce(b); [[2, 1080, 760, gx + 62, gy + 46], [0, 360, 800, gx - 66, gy + 40]].forEach(q => { if (b > 0) patte(q[0], lerp(q[1], q[3], e), lerp(q[2], q[4], e), 1, PZ); }); patte(1, x, y, 1, PZ); },
      words: v => v.level === 2 ? ['FIN DES PROGRAMMES', "Les fantômes ont rendu l'antenne. Les chaises, elles, vous suivent."] : v.level === 1 ? ['UNE PAGE DE PUBLICITÉ', 'La moitié des chaînes remarche. Les fantômes gardent les bonnes.'] : ['RENDEZ LA TÉLÉCOMMANDE', 'Les fantômes ont gardé la télé, et presque tous vos meubles.'] }
  };
};
