// Les écrans du lot 2 pour l'aperçu en film (minijeuxfilm.js) : la Cassette Maudite, l'Effet Mandela, Zone 51.
// Mêmes mesures que UI/CombatScreen.LiveGames2.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans2 = k => {
  const { c, I, G, seat, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const jeton = (s, x, y, w, sc = 1) => { const h = w * 81 / 52; c.save(); c.translate(x, y); c.scale(sc, sc); box(-w / 2 - 4, -h / 2 - 4, w + 8, h + 8, s === seat ? OCRE : INK); c.drawImage(I['carte_' + HEROES[s]], -w / 2, -h / 2, w, h); c.restore(); };
  // une pièce blanche teintée (Image.color d'Unity), gardée en mémoire
  const teintes = {}, tint = (n, col) => { const q = n + col; if (teintes[q]) return teintes[q]; const im = I[n], o = document.createElement('canvas'); o.width = im.width; o.height = im.height; const x = o.getContext('2d'); x.drawImage(im, 0, 0); x.globalCompositeOperation = 'multiply'; x.fillStyle = col; x.fillRect(0, 0, o.width, o.height); x.globalCompositeOperation = 'destination-in'; x.drawImage(im, 0, 0); return teintes[q] = o; };

  // ------------------------------------------------------------------ la Cassette Maudite
  const KX = [593, 837, 1083, 1327], KC = ['#d9402c', '#3f6fd0', '#f0c233', '#3f9a5a'], KY = [[350, 20], [312, 0], [150, 0], [150, 250], [410, 0], [150, 60], [330, 24], [180, 0]];
  const NB = ['UN', 'DEUX', 'TROIS', 'QUATRE'], CO = ['ROUGE', 'BLEU', 'JAUNE', 'VERT'], MO = ['puits', 'échelles', 'chaises', 'mouches', 'mains', 'lunes', 'portes', 'clés'];
  const image = (m, n, col, now) => { c.drawImage(I['mini_cassette_fond_' + m], 0, 0, 900, 556); const N = n + 1, st = N <= 1 ? 0 : N === 2 ? 320 : N === 3 ? 240 : 200, py = m === 7 || m === 2 ? 0 : m === 3 || m === 5 ? 0.5 : 1; for (let i = 0; i < N; i++) { const ph = now * 1.7 + i * 1.9, fly = m === 3, x = 450 + (i - (N - 1) / 2) * st + (fly ? 16 * Math.sin(ph * 2.3) : 0), y = KY[m][0] + (i % 2) * KY[m][1] + (fly ? 12 * Math.cos(ph * 3.1) : m === 5 ? -8 * Math.sin(ph * 0.8) : 0); c.save(); c.translate(x, y - 150 + py * 300); c.rotate(-(fly ? 26 * Math.sin(ph * 0.7) : (m === 7 ? 4 : 1.6) * Math.sin(ph)) * Math.PI / 180); c.drawImage(tint('mini_cassette_motif_' + m, KC[col]), -120, -py * 300, 240, 300); c.restore(); } };
  const neige = (now, a) => { if (a <= 0) return; const f = Math.floor(now * 24); c.save(); c.globalAlpha = a; c.translate(450, 278); c.scale(f % 2 ? -1 : 1, f % 3 ? -1 : 1); c.drawImage(I.mini_cassette_neige, (f * 7 % 13) * 3, (f * 5 % 11) * 2, 405, 250, -450, -278, 900, 556); c.restore(); };
  const cassette = (now, v) => {
    const q = v.cassette, tape = q.phase === 0 && q.shot >= 0, reply = q.phase === 3, gr = '#86e0b4', rest = (1 - q.u) * 6.5;
    world(now, () => {
      c.save(); c.beginPath(); c.rect(510, 100, 900, 556); c.clip(); c.translate(510, 100);
      const hop = tape && q.hop, kick = hop ? 12 * Math.sin(now * 61) * (Math.sin(now * 7) > 0.2 ? 1 : 0.15) : 0;
      if (tape && G.shot !== q.shot) { snd(now, q.shot === 0 ? 'mini_bande' : 'mini_saut', 0.8); if (hop) snd(now, 'mini_neige', 0.5); G.shot = q.shot; }
      if ((tape && !q.snow) || reply) { c.save(); c.translate(kick, hop ? 9 * Math.sin(now * 43) : 0); image(q.motif, q.count, q.color, now); c.restore(); }
      neige(now, tape && q.snow ? 1 : tape ? cl(1 - q.u / 0.09, 0, 1) : reply ? 0 : 0.16); if (!tape && !reply) box(0, 0, 900, 556, 'rgba(8,13,13,0.62)');
      c.drawImage(I.mini_garde_lignes, 0, 8 * Math.sin(now * 3)); if (hop) box(0, 556 - (now * 340) % 600 - 22, 900, 44, 'rgba(255,255,255,0.35)');
      txt(tape ? 'LECTURE' : q.phase >= 2 ? 'QUESTION ' + (q.q + 1) + ' SUR 5' : '', 30, 16, 460, 44, 30, gr, { al: 'left', one: 1, stroke: 7 }); txt(tape ? 'IMAGE ' + (q.shot + 1) + ' SUR 5' : '', 560, 16, 310, 44, 30, gr, { al: 'right', one: 1, stroke: 7 });
      const say = tape ? (q.snow ? "Ta bande est brouillée. Les autres ont vu l'image." : q.hop ? 'Ta bande saute : tu as peut-être mal vu.' : '') : q.phase === 2 ? 'Clique ta réponse. La plus montrée compte.' : reply ? "C'était bien cette image." : ''; if (say) { box(0, 486, 900, 70, 'rgba(8,13,13,0.8)'); txt(say, 20, 490, 860, 62, 34, CREAM, { one: 1 }); }
      txt(q.phase === 1 ? 'Le téléphone sonne…' : q.phase === 2 ? (q.qKind === 0 ? 'Combien de ' + MO[q.qMotif] + '\u00a0?' : 'De quelle couleur étaient les ' + MO[q.qMotif] + '\u00a0?') : '', 60, 170, 780, 190, 78, CREAM, { font: 'Titre' }); c.restore();
      for (let i = 0; i < 5; i++) { c.fillStyle = INK; c.beginPath(); c.arc(748 + i * 50, 692, 16, 0, 7); c.fill(); c.fillStyle = i >= q.marks.length ? '#5b2a24' : q.marks[i] === '1' ? '#f6d04f' : INK; c.beginPath(); c.arc(748 + i * 50, 692, 11, 0, 7); c.fill(); }
      const t = tape ? '0:0' + cl(q.shot * 2 + Math.floor(q.u * 2), 0, 9) : q.phase === 2 ? '0:0' + cl(Math.ceil(rest), 0, 9) : '0:00'; if (G.cl !== t) { G.cl = t; if (q.phase === 2 && rest < 3) snd(now, 'tictac', 0.5); } txt(t, 1134, 720, 144, 48, 34, q.phase === 2 && rest < 3 ? HOT : gr, { one: 1 });
      const mine = q.votes[seat];
      for (let i = 0; i < 4; i++) { const good = reply && i === q.answer, bad = reply && i === q.chosen && !good; if (good || bad || (q.phase === 2 && i === mine)) box(KX[i] - 122, 804, 244, 160, good ? '#7fce6a' : bad ? HOT : OCRE); piece('mini_cassette_bande', KX[i] - 116, 810, 232, 148, 0.5, 0.5, 1, 0, 1, q.phase < 2 ? 'brightness(0.56)' : reply && !good && !bad ? 'brightness(0.66)' : undefined); if (q.phase >= 2) { if (q.qKind === 1) box(KX[i] - 116 + 27, 827, 178, 44, KC[i]); txt((q.qKind === 0 ? NB : CO)[i], KX[i] - 90, 825, 180, 48, 34, q.qKind === 1 && i !== 2 ? CREAM : INK, { one: 1 }); } }
      const slot = [0, 0, 0, 0]; if (q.phase >= 2) q.votes.forEach((a, s) => { if (a >= 0) jeton(s, KX[a] - 76 + 51 * slot[a]++, 920, 40); });
      const ring = q.phase === 1 && q.u < 0.86, on = ring && (q.u * 2.2) % 1.1 < 0.8; piece(q.phase >= 2 ? 'mini_cassette_telephone_1' : 'mini_cassette_telephone', 1536, 452, 340, 300, 0.5, 0.92, 1, (on ? 4 * Math.sin(now * 70) : q.phase === 2 ? 0.8 * Math.sin(now * 13) : 0) * Math.PI / 180);
      if (on) { c.save(); c.translate(1628, 416); c.rotate(-(6 + 3 * Math.sin(now * 40)) * Math.PI / 180); txt('DRING !', -170, -40, 340, 80, 58, OCRE, { stroke: 14 }); c.restore(); } if (ring && !(now - G.ring < 1.05)) { G.ring = now; snd(now, 'mini_telephone'); shake(now, 4); }
    });
    if (isNew('dec', q.phase >= 2 ? 1 : 0)) snd(now, 'mini_decroche', 0.9); if (q.phase === 2 && G.qs !== q.q) { G.qs = q.q; snd(now, 'mini_voix', 0.9, 0.94 + 0.04 * q.q); }
    if (isNew('rev', q.reveal)) { const ok = q.chosen === q.answer; doPop(now, 960, 380, ok ? 'JUSTE !' : q.chosen < 0 ? "PAS D'ACCORD !" : 'FAUX !', ok ? OCRE : HOT); snd(now, ok ? 'foire_juste' : 'foire_faux', 0.8); if (!ok) shake(now, 10); }
    pop(now);
  };

  // ------------------------------------------------------------------ l'Effet Mandela
  const MR = [[838, 84, 244, 316], [64, 196, 276, 612], [396, 150, 196, 664], [676, 328, 156, 190], [1664, 196, 212, 676], [1090, 300, 168, 218], [1326, 168, 232, 352], [684, 790, 236, 146], [1040, 752, 196, 184]];
  const MT = [440, 526, 480, 556, 526, 556, 486, 746, 710], MP = ['portrait', 'porte', 'horloge', 'chat', 'lampe', 'vase', 'fenetre', 'livres', 'bocal'], MN = ['le portrait', 'la porte', "l'horloge", 'le chat', 'la lampe', 'le vase', 'la fenêtre', 'les livres', 'le bocal'];
  const MW = [["Il n'avait pas de monocle.", 'Il avait un monocle.'], ["C'était la chambre 145.", "C'était la chambre 154."], ['Elle marquait trois heures.', 'Elle marquait neuf heures.'], ["Il levait l'autre patte.", "Il levait l'autre patte."], ['Son abat-jour était rouge.', 'Son abat-jour était vert.'], ['Ses fleurs étaient rouges.', 'Ses fleurs étaient jaunes.'], ['On y voyait la lune.', 'On y voyait une soucoupe.'], ['Il y en avait trois.', 'Il y en avait quatre.'], ["Il n'y avait qu'un poisson.", 'Il y avait deux poissons.']];
  const salon = (room, flip) => { MR.forEach((r, i) => c.drawImage(I['mini_mandela_' + MP[i] + '_' + (i === flip ? 1 - room[i] : room[i])], r[0], r[1], r[2], r[3])); c.drawImage(I.mini_mandela_fauteuil, 440, 636, 270, 330); };
  const cadre = (r, g, lw, col) => { box(r[0] - g - lw, r[1] - g - lw, r[2] + 2 * (g + lw), lw, col); box(r[0] - g - lw, r[1] + r[3] + g, r[2] + 2 * (g + lw), lw, col); box(r[0] - g - lw, r[1] - g, lw, r[3] + 2 * g, col); box(r[0] + r[2] + g, r[1] - g, lw, r[3] + 2 * g, col); };
  const REG = [[936, 232], [986, 232], [1758, 640], [1794, 640], [218, 700], [246, 700], [1362, 470], [1386, 470]];
  const mandela = (now, v) => {
    const m = v.mandela, dark = m.phase === 1, told = m.phase === 3 && m.changed >= 0; G.marks = G.marks || [0, 0, 0]; G.pk = G.pk || {}; G.night = G.night || 0;
    if (isNew('rev', m.reveal)) { const ok = m.chosen === m.changed; G.marks[m.round] = ok ? 1 : 2; G.popObj = now; snd(now, ok ? 'foire_juste' : 'foire_faux', 0.9); if (!ok) shake(now, 10); }
    if (isNew('ph', m.round * 4 + m.phase)) snd(now, dark ? 'mini_noir' : 'mini_lumiere', dark ? 1 : m.phase === 2 ? 0.9 : m.phase === 0 ? 0.6 : 0, 1);
    world(now, () => {
      salon(m.room, told && !v.over && (now - G.popObj) % 1 > 0.55 ? m.changed : -1); if (told) { const pu = 6 + 3 * Math.sin(now * 9); cadre(MR[m.changed], pu, 8, OCRE); }
      const slot = {}, tot = {}; m.picks.forEach(p => tot[p] = (tot[p] || 0) + 1);
      if (m.phase >= 2) m.picks.forEach((p, s) => { if (G.pk[s] !== p) { G.pk[s] = p; G['pt' + s] = now; if (p >= 0) snd(now, 'foire_pop', 0.5, 0.9 + 0.08 * s); } if (p < 0) return; slot[p] = slot[p] || 0; const u = cl((now - G['pt' + s]) / 0.16, 0, 1); jeton(s, MR[p][0] + MR[p][2] / 2 + (slot[p]++ - (tot[p] - 1) / 2) * 56, MT[p], 44, 0.5 + 0.5 * u + 0.15 * Math.sin(u * Math.PI)); }); else G.pk = {};
      G.night = toward(G.night, dark ? 0.985 : m.phase === 2 && m.u < 0.05 && Math.floor(now * 22) % 2 === 0 ? 0.7 : 0, (dark ? 12 : 9) / FPS); if (G.night > 0) box(-40, -40, 2000, 1160, 'rgba(5,4,10,' + G.night + ')');
      if (dark && m.u > 0.22) REG.forEach((e, i) => { const p = i >> 1; if (m.u < 0.22 + 0.12 * p) return; c.fillStyle = OCRE; c.beginPath(); c.ellipse(e[0], e[1], 7.5, Math.abs(Math.sin(now * 2.1 + p)) < 0.12 ? 1 : 9.5, 0, 0, 7); c.fill(); }); if (dark) txt('Ne bougez plus.', 460, 470, 1000, 100, 60, CREAM);
    });
    if (!v.over && (m.phase === 0 || m.phase === 2)) { box(32, 72, 590, 84, 'rgba(13,10,18,0.88)'); txt(m.phase === 0 ? 'Salon ' + (m.round + 1) + ' : retenez tout.' : "Qu'est-ce qui a changé ?", 48, 74, 558, 52, 36, CREAM, { one: 1 }); box(48, 130, 558, 16, INK); box(51, 133, 552 * (1 - m.u), 10, m.phase === 2 && m.u > 0.66 ? HOT : OCRE); }
    for (let i = 0; i < 3; i++) [[24, INK], [18, ['#4a4252', '#f6d04f', RED][G.marks[i]]]].forEach(q => { c.fillStyle = q[1]; c.beginPath(); c.arc(1724 + i * 62, 106, q[0], 0, 7); c.fill(); });
    if (told && !v.over) { const r = MR[m.changed], low = r[1] + r[3] > 700 && r[1] > 500, y = low ? 332 : 780; obox(560, y, 800, 176, '#f1ead7', 5); txt((m.chosen === m.changed ? 'Oui : ' : m.chosen < 0 ? "Pas d'accord : " : 'Non : ') + (m.changed === 7 ? "c'étaient " : "c'était ") + MN[m.changed] + '.', 584, y + 10, 752, 74, 54, RED, { font: 'Titre', one: 1 }); txt(MW[m.changed][m.room[m.changed] === '1' ? 0 : 1], 584, y + 82, 752, 40, 28, INK, { thin: 1 }); if (m.fooled >= 0) txt(m.fooled === seat ? 'Tu avais un faux souvenir.' : NAMES[m.fooled][0] + NAMES[m.fooled].slice(1).toLowerCase() + ' avait un faux souvenir.', 584, y + 122, 752, 40, 26, RED); }
  };

  // ------------------------------------------------------------------ Zone 51
  const ZL = [700, 772, 848, 928], ZS = [0.8, 0.87, 0.95, 1.04], Z0 = [424, 354, 284, 214], Z1 = [1620, 1578, 1536, 1494], LX = 1180, LY = 206;
  const coureur = (s, st, a, slot, now) => {
    const z = G['z' + s] = G['z' + s] || { was: -1, at: -9 }; if (z.was !== st) { z.was = st; z.at = now; } const u = cl((now - z.at) / 0.14, 0, 1), h = cl((now - z.at) / 0.5, 0, 1), run = st === 1, home = st === 3; let x = lerp(Z0[s], Z1[s], a / 100), y = ZL[s], q = ZS[s]; if (home) { x = lerp(Z1[s], 1640 + 78 * slot, h); y = lerp(ZL[s], 950, h); q = lerp(q, 0.62, h); } z.x = x;
    c.save(); c.translate(x, y); c.scale(q, q); c.fillStyle = 'rgba(26,13,26,0.35)'; c.beginPath(); c.ellipse(0, 0, 65, 10, 0, 0, 7); c.fill(); const step = Math.floor(now * 11) % 4, leg = run ? [0, 1, 2, 1][step] : 1; if (st !== 0) c.drawImage(I['mini_zone51_jambes_' + leg], -66, -66, 132, 66);
    c.save(); c.translate(st === 0 ? 14 * u : 0, -(58 + (run ? 7 * Math.abs(Math.sin(now * 17)) : 0) - (st === 0 ? 58 * u : 0))); c.rotate(-(run ? -7 + 3 * Math.sin(now * 17) : st === 2 ? 14 * Math.sin(now * 24) : home ? 4 * Math.sin(now * 7 + slot) : 0) * Math.PI / 180); box(-57, -167, 114, 172, s === seat ? OCRE : INK); c.filter = st === 2 ? 'sepia(1) saturate(4) hue-rotate(-40deg)' : st === 0 ? 'brightness(0.8)' : 'none'; c.drawImage(I['carte_' + HEROES[s]], -52, -162, 104, 162); c.restore();
    if (st === 0) { c.save(); c.rotate(-1.6 * Math.sin(now * 2.2 + s) * Math.PI / 180); c.scale(1, u + 0.18 * Math.sin(u * Math.PI)); c.drawImage(I.mini_zone51_cactus, -78, -198, 156, 198); c.restore(); } if (s === seat) txt('TOI', -70, -270, 140, 40, 30, OCRE, { stroke: 8 }); c.restore(); return z;
  };
  const lampe = on => piece(on ? 'mini_zone51_projecteur' : 'mini_zone51_projecteur_0', LX - 75, LY - 59, 150, 130);
  const zone51 = (now, v) => {
    const z = v.zone, see = v.t >= 0 && !v.over && z.watcher === seat;
    world(now, () => {
      G.lit = toward(G.lit || 0, z.light ? 1 : 0, 8 / FPS); if (G.lit) { c.save(); c.globalAlpha = G.lit; c.drawImage(I.mini_zone51_lumiere, 0, 0, 1920, 1080); c.restore(); }
      lampe(z.light); if (z.light) piece('mini_zone51_iris', LX - 13 + 13 * Math.sin(z.lamp * Math.PI * 4), LY - 13 + 2 * Math.sin(now * 5), 26, 26);
      let slot = 0; const zs = z.at.map((a, s) => coureur(s, z.state[s], a, z.state[s] === 3 ? slot++ : 0, now));
      if (isNew('ca', z.caught)) { snd(now, 'mini_sirene', 0.8); shake(now, 10); z.state.forEach((s, i) => { if (s === 2) doPop(now, zs[i].x, ZL[i] - 230, 'REPÉRÉ !', HOT); }); } if (z.state[seat] === 1 && !(now - G.pas < 0.17)) { G.pas = now; snd(now, 'mini_pas', 0.4, 0.95 + 0.1 * Math.abs(Math.sin(now * 31))); } if (isNew('me', z.state[seat] === 0 ? 1 : 0)) snd(now, 'mini_cactus', 0.7);
    });
    const awake = z.warn || z.light; if (see) piece('mini_zone51_jumelles_' + (awake ? 1 : 0), 470, 78, 504, 288, 0.5, 0.5, z.warn ? 1 + 0.03 * Math.sin(now * 30) : 1);
    const t = v.t < 0 || v.over ? '' : see ? (z.warn ? 'IL VA RALLUMER !' : z.light ? "Attendez qu'il éteigne." : 'Tu as les jumelles. Surveille-le.') : z.watcher >= 0 ? NAMES[z.watcher][0] + NAMES[z.watcher].slice(1).toLowerCase() + ' a les jumelles.' : ''; if (t) { const y = see ? 372 : 88; box(470, y, 504, 56, 'rgba(13,10,18,0.88)'); txt(t, 480, y + 2, 484, 52, 32, z.warn ? HOT : CREAM, { one: 1 }); }
    if (z.warn && !G.warned) snd(now, 'mini_alerte', 0.9); G.warned = z.warn; if (!v.over) { box(1372, 88, 342, 68, 'rgba(13,10,18,0.88)'); txt('AU HANGAR : ' + z.home + ' SUR 4', 1382, 90, 322, 64, 28, CREAM, { one: 1 }); }
    if (v.t >= 0 && !v.over) { box(700, 938, 520, 40, 'rgba(13,10,18,0.85)'); txt(z.state[seat] === 3 ? 'Tu es au hangar. Clic droit : aider les autres.' : z.light ? 'Clic droit : « Courez ! »' : 'Clic droit : « Stop ! »', 705, 938, 510, 40, 23, CREAM, { one: 1 }); }
    if (isNew('tu', z.turn)) snd(now, 'mini_projecteur', 0.9); if (isNew('ho', z.home)) { snd(now, 'ovni', 0.7); doPop(now, 1520, 560, z.home + (z.home > 1 ? ' SAUVÉS !' : ' SAUVÉ !'), OCRE); } pop(now); timer(1790, 122, v, now);
  };

  return {
    cassette: { draw: cassette, brief: now => { c.save(); c.beginPath(); c.rect(510, 100, 900, 556); c.clip(); c.translate(510, 100); image(5, 1, 0, now); c.drawImage(I.mini_garde_lignes, 0, 0); c.restore(); KX.forEach(x => c.drawImage(I.mini_cassette_bande, x - 116, 810, 232, 148)); },
      words: v => [v.level === 2 ? 'ELLE RACCROCHE' : v.level === 1 ? 'ELLE HÉSITE' : '« SEPT JOURS »', v.level === 2 ? "La voix n'a plus rien à demander." : v.level === 1 ? 'La voix hésite, puis raccroche.' : 'La voix a votre numéro, maintenant.'] },
    mandela: { draw: mandela, brief: () => salon('000000000', -1), words: v => [v.level === 2 ? "VOUS N'ÊTES PAS FOUS" : v.level === 1 ? 'PRESQUE SÛRS' : "ET SI C'ÉTAIT VOUS ?", v.level === 2 ? 'Le salon a bien changé, trois fois.' : v.level === 1 ? 'Un salon vous a échappé.' : "Le salon dit qu'il n'a jamais changé."] },
    zone51: { draw: zone51, brief: now => { lampe(false); for (let s = 0; s < 4; s++) coureur(s, s % 2 ? 0 : 1, 8 + 17 * s, 0, now); }, words: v => { const h = v.zone.home; return [h >= v.zone.at.length ? 'TOUS AU HANGAR' : h === 0 ? 'PERSONNE AU HANGAR' : h + ' AU HANGAR', v.level === 2 ? 'Ils ne pouvaient pas tous vous arrêter.' : v.level === 1 ? 'Les autres sont restés des cactus.' : 'Finalement, ils pouvaient tous vous arrêter.']; } }
  };
};
