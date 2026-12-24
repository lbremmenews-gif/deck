// Les écrans du lot 4 pour l'aperçu en film (minijeuxfilm.js) : la Chambre Rouge.
// Mêmes mesures que UI/CombatScreen.LiveGames4.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans4 = k => {
  const { c, I, G, seat, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, rond = (x, y, q, f) => { c.fillStyle = f; c.beginPath(); c.arc(x, y, q, 0, TAU); c.fill(); }, douce = u => u * u * (3 - 2 * u);
  const nom = s => NAMES[s][0] + NAMES[s].slice(1).toLowerCase(), envers = s => [...s].reverse().join('');

  // ------------------------------------------------------------------ la Chambre Rouge
  const MOTS = ['LA LAMPE', 'LE CAFÉ', 'LA TARTE', 'LA BÛCHE', 'LE DISQUE', 'LA CHOUETTE', 'LA BAGUE', 'LE MIROIR'], CHOSES = ['lampe', 'cafe', 'tarte', 'buche', 'disque', 'chouette', 'bague', 'miroir'];
  const SOCLES = [[185, 690], [455, 690], [1465, 690], [1735, 690], [320, 850], [590, 850], [1330, 850], [1600, 850]], SIEGES = [[590, 596], [1330, 596], [320, 596], [1600, 596]];
  const chose = (n, i, s = 1, dy = 0) => { const q = SOCLES[i]; piece('mini_chambre_' + CHOSES[n], q[0] - 75, q[1] - 143 + dy, 150, 150, 0.5, 0.95, s); };
  // le passage : la forêt derrière, les deux pans du rideau qui se resserrent vers les bords. u : 0 fermé, 1 ouvert
  const rideau = u => {
    c.save(); c.beginPath(); c.rect(772, 112, 376, 488); c.clip(); c.drawImage(I.mini_chambre_foret, 770, 112, 380, 488); c.restore();
    const s = 1 - 0.76 * u; [1, -1].forEach(d => { c.save(); c.translate(960 - d * 192, 96); c.scale(d * s, 1); c.drawImage(I.mini_chambre_pan, 0, 0, 201, 503); c.restore(); });
  };
  // u : il tombe dans son fauteuil ; fin : -1, il se retourne et disparaît (gagné) ; 1, il se lève (perdu)
  const double = (h, i, u, fin = 0) => { const q = SIEGES[i], g = Math.max(0, fin); if (u > 0 && fin > -1) piece('mini_chambre_double_' + h, q[0] - 108, q[1] - 334 - 90 * (1 - u) * (1 - u) - 34 * g, 216, 324, 0.5, 1, 1 + 0.12 * g, 0, 1 + Math.min(0, fin)); };
  // le carton : pour qui, le mot à l'envers, le temps qui reste. Il arrive retourné, comme le reste
  const carton = (to, mot, left, u, cry) => {
    c.save(); c.translate(960, 713); c.scale(lerp(-1, 1, douce(u)), 1); c.drawImage(I.mini_chambre_carton, -260, -95, 520, 190);
    c.drawImage(I['carte_' + HEROES[to]], -240, -64, 82, 128); txt('POUR ' + NAMES[to], -148, -68, 388, 34, 25, RED, { one: 1 }); txt(envers(mot), -148, -36, 388, 76, 62, INK, { one: 1 });
    box(-148, 46, 388, 14, INK); box(-145, 49, 382 * left, 8, left < 0.3 ? RED : OCRE); c.restore();
  };
  const plaque = (y, h, a, b, col, bar) => { obox(690, y, 540, h, '#0d0a12', 3); if (b) { txt(a, 700, y + 4, 520, 36, 28, col, { one: 1 }); txt(b, 700, y + 38, 520, 30, 21, CREAM, { one: 1, thin: 1 }); } else txt(a, 700, y + 4, 520, h - (bar === undefined ? 8 : 22), 28, col, { one: 1 }); if (bar !== undefined) { box(710, y + h - 18, 500, 10, '#4a4252'); box(710, y + h - 18, 500 * bar, 10, bar < 0.3 ? HOT : OCRE); } };
  const chambre = (now, v) => {
    const r = v.chambre, over = v.over; G.ouv = toward(G.ouv || 0, over && v.level === 2 ? 1 : 0.92 * r.done / r.need, (over ? 0.9 : 0.35) / FPS);
    if (isNew('st', r.stamp)) {
      const q = r.stampTouch >= 0 ? SOCLES[r.slots.indexOf(r.stampTouch)] : null, x = q ? q[0] : 960, y = q ? q[1] - 90 : 640; G.pat = q ? { at: now, x: q[0], y: q[1] - 70, to: r.stampTo, ok: r.stampKind === 1 } : null;
      if (r.stampKind === 1) { doPop(now, x, y - 60, 'JUSTE !', OCRE); snd(now, 'mini_chambre_juste', 0.9); snd(now + 0.1, 'mini_chambre_rideau', 0.9); }
      else { doPop(now, x, y - 60, r.stampKind === 2 ? 'TROP TARD !' : 'FAUX !', HOT); snd(now, 'mini_chambre_faux', 0.8); snd(now + 0.1, 'mini_chambre_double', 1); G.etait = { at: now, mot: r.stampWord, from: r.stampFrom, to: r.stampTo }; }
    }
    r.doubles.forEach((s, i) => { if (G['db' + i] === undefined) G['db' + i] = now + 0.86; });
    r.doubles.forEach((s, i) => { if (now >= G['db' + i] && !G['ds' + i]) { G['ds' + i] = 1; shake(now, 12); } });
    if (isNew('dk', r.dark ? 1 : 0)) snd(now, 'mini_chambre_vacille', 0.9); G.noir = toward(G.noir || 0, r.dark ? 1 : 0, (r.dark ? 9 : 5) / FPS);
    if (!r.dark || G.noir > 0.95 || !G.slots) G.slots = r.slots.slice();   // dans le noir complet, les choses changent de place
    world(now, () => {
      rideau(douce(G.ouv));
      const fin = over ? cl((now - G.overAt - 0.7 ) / 0.5, 0, 1) * (v.level === 2 ? -1 : r.doubles.length >= 4 ? 1 : 0) : 0; r.doubles.forEach((s, i) => double(HEROES[s], i, cl((now - G['db' + i]) / 0.16, 0, 1), fin));
      G.slots.forEach((n, i) => chose(n, i, 1 + (r.stampTouch === n && r.stampKind === 1 && now - (G.pat ? G.pat.at : -9) < 0.5 ? 0.12 * Math.sin(cl((now - G.pat.at) / 0.5, 0, 1) * Math.PI) : 0)));
      if (G.pat && now - G.pat.at < 0.9) { const u = (now - G.pat.at) / 0.9, l = cl(u / 0.12, 0, 1), o = cl((u - 0.7) / 0.3, 0, 1); c.save(); c.globalAlpha = 1 - o; c.lineWidth = 9; c.strokeStyle = G.pat.ok ? OCRE : HOT; c.beginPath(); c.arc(G.pat.x, G.pat.y, 80 + 26 * u, 0, TAU); c.stroke(); piece('mini_ouija_patte_' + HEROES[G.pat.to], G.pat.x - 70, G.pat.y - 6 + 190 * (1 - l) + 120 * o, 140, 184, 0.5, 0.11); c.restore(); }
      // la lumière vacille : tout est noir, sauf les yeux de ceux qui sont assis
      if (G.noir > 0) { box(-40, -40, 2000, 1160, 'rgba(8,4,8,' + 0.95 * G.noir + ')'); r.doubles.forEach((s, i) => { if (now < G['db' + i]) return; const q = SIEGES[i]; c.save(); c.globalAlpha = G.noir; [-15, 15].forEach(d => { c.fillStyle = '#f3ead0'; c.beginPath(); c.ellipse(q[0] + d, q[1] - 250, 10, 7, 0, 0, TAU); c.fill(); }); c.restore(); }); }
    });
    // le compteur, pendu à la tringle
    obox(890, 78, 140, 50, '#f1ead7', 4); txt(r.done + ' / ' + r.need, 890, 78, 140, 52, 32, r.done >= r.need ? RED : INK, { one: 1 });
    // mon mot
    if (r.word >= 0 && !over) { const key = r.word + '/' + r.to; if (G.mot !== key) { G.mot = key; G.motAt = now; snd(now + 0.12, 'mini_envers_' + r.word, 1); snd(now, 'mini_boite', 0.35, 1.3); } carton(r.to, MOTS[r.word], r.left, cl((now - G.motAt) / 0.35, 0, 1)); } else G.mot = null;
    if (!over && v.t >= 0) {
      if (r.mine > 0) plaque(822, 66, 'On a un mot pour toi. Écoute !', null, OCRE, r.mine); else if (r.word < 0) plaque(822, 50, 'La pièce se tait un instant.', null, '#9a90a4');
      const e = G.etait; if (e && now - e.at < 3.6) plaque(898, 72, "C'ÉTAIT " + MOTS[e.mot] + '.', nom(e.from) + ' l\'entendait, et c\'était pour ' + nom(e.to) + '.', HOT);
      else if (r.word >= 0) plaque(902, 44, 'Clic droit sur la chose : lui dire ce mot.', null, CREAM);
    }
    pop(now); timer(1790, 122, v, now);
  };

  return {
    chambre: { draw: chambre, brief: now => { rideau(douce(0.4 + 0.1 * Math.sin(now * 1.1))); double('hibou', 0, 1); [0, 1, 2, 3, 4, 5, 6, 7].forEach(i => chose(i, i)); carton(1, MOTS[2], 0.8, 1); },
      words: v => v.level === 2 ? ["LE RIDEAU S'OUVRE", "Dehors, il s'est passé vingt-cinq minutes. Ou vingt-cinq ans."] : v.level === 1 ? ['LE RIDEAU HÉSITE', 'Vous passez dessous, en rampant.'] : v.chambre.doubles.length >= 4 ? ['ILS SONT QUATRE', 'Vos doubles se lèvent. Ils vous ressemblent beaucoup.'] : ['LE RIDEAU RETOMBE', 'Derrière, il y avait un autre rideau.'] }
  };
};
