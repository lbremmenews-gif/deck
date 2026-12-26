// Les écrans du lot 11 pour l'aperçu en film (minijeuxfilm.js) : Au Coin du Bois.
// Mêmes mesures que UI/CombatScreen.LiveGames11.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans11 = k => {
  const { c, I, G, seat, tr, teinte, HEROES, NAMES, FPS, box, obox, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, N = 4, douce = u => u * u * (3 - 2 * u), saute = u => { const s = 1.70158, v = u - 1; return v * v * ((s + 1) * v + s) + 1; };
  const PX = [330, 750, 1170, 1590], TX = [120, 540, 960, 1380, 1800], PY = 668, FW = 560, FH = 420, BLIND = 125;
  const SACS = { rat: '#e8604a', crapaud: '#7fb487', hibou: '#eebb4e', serpent: '#6a8fdc', poisson: '#f09a55', chien: '#b996dd' };
  // une image posée par son milieu
  const pose = (n, x, y, w, h, rot = 0, s = 1, a = 1, sx = 1) => { if (a <= 0 || s <= 0) return; c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(rot); c.scale(s * sx, s); c.drawImage(typeof n === 'string' ? I[n] : n, -w / 2, -h / 2, w, h); c.restore(); };
  // la Maîtresse, dans une feuille de 640 x 820 ; (x, y) : son milieu. n : '' en couleurs, '_n' dans le viseur
  const dame = (now, q, n, a = 1) => {
    let img = 0, x = q.x, y = q.y, s = 0.56, rot = 0, sx = q.dir; const pas = Math.floor(now / 0.16) % 2;
    if (q.pose === 0) { img = pas; y -= 10 * Math.abs(Math.sin(now * 9.8)); rot = 0.05 * q.dir; }
    else if (q.pose === 1) { const d = q.x < 260 ? 1 : q.x > 1660 ? -1 : q.dir; sx = d; x += 74 * d; rot = 0.1 * d + 0.03 * Math.sin(now * 2.3); }   // elle dépasse de l'arbre, jamais hors de l'écran
    else if (q.pose === 2) { img = pas; const u = cl((q.y - 392) / 70, 0, 1); s = lerp(0.56, 0.84, u); y -= 10 * Math.abs(Math.sin(now * 9.8)); }
    else if (q.pose === 3) { img = 2; s = lerp(0.84, 0.98, douce(q.u)); y += 6 * Math.sin(now * 3.1) - 16 * q.u; rot = 0.025 * Math.sin(now * 2.2); sx = 1; }
    else if (q.pose === 4) { img = 4; s = 0.9; sx = q.x > 960 ? -1 : 1; rot = 0.03 * Math.sin(now * 16); }
    else { img = q.peur ? 3 : pas; s = q.peur ? 0.8 : 0.6; rot = q.peur ? 0.06 * Math.sin(now * 40) : 0.16 * q.dir; y -= q.peur ? 30 : 14 * Math.abs(Math.sin(now * 15)); }
    pose('mini_bois_maitresse_' + img + n, x, y, 640, 820, rot, s, a, sx);
  };
  const arbres = n => TX.forEach((x, i) => c.drawImage(I['mini_bois_arbre_' + [1, 0, 2, 1, 0][i] + n], x - 180, -140, 360, 800));
  const feu = (now, n) => { c.drawImage(I['mini_bois_feu_' + Math.floor(now * 8) % 3 + n], 860, 734, 200, 215); c.drawImage(I['mini_bois_pierres' + n], 770, 890, 380, 110); };
  // un joueur dans son sac : 0 assis, 1 retourné, 2 il a le tournis, 3 au coin. u : ce qu'il reste de cette pose ; tour : 0 à 1, il est en train de se tourner
  const joueur = (now, s, x, y, p, o = {}) => {
    const n = o.n || '', dos = p === 1 || p === 3, z = o.z || 1, h = HEROES[s], b = 1 + 0.012 * Math.sin(now * 2.4 + s * 1.7), tour = o.tour === undefined ? 1 : o.tour, sx = Math.abs(Math.cos((1 - tour) * Math.PI)) * 0.94 + 0.06, face = tour < 0.5 ? !dos : dos;
    c.save(); c.translate(x, y + 172 * z); c.rotate((o.rot || 0) + (p === 2 ? 0.07 * Math.sin(now * 5) : p === 3 ? 0.02 * Math.sin(now * 21) : 0)); c.scale(z * sx, z * b); c.translate(0, -172);
    const sac = 'mini_bois_sac' + (face ? '_dos' : '') + n; c.drawImage(n ? I[sac] : teinte(sac, SACS[h]), -96, -94, 192, 267);
    if (!face) { if (o.moi && !n) { c.lineWidth = 17; c.strokeStyle = INK; c.beginPath(); c.arc(0, 0, 73, 0, TAU); c.stroke(); c.lineWidth = 9; c.strokeStyle = OCRE; c.beginPath(); c.arc(0, 0, 73, 0, TAU); c.stroke(); } c.drawImage(n ? teinte('lien_rond_' + h, '#5fd07c') : I['lien_rond_' + h], -69, -69, 138, 138); }
    if (p === 3) { const u = cl((now - (o.puni || -9)) / 0.3, 0, 1); c.drawImage(I['mini_bois_bonnet' + n], -101, -212 - 90 * (1 - saute(u)), 202, 157); }
    c.restore();
    if (p === 2) for (let i = 0; i < 4; i++) { const a = now * 4.4 + i * TAU / 4, d = Math.sin(a); if (o.derriere ? d > 0 : d <= 0) continue; pose('mini_bois_tournis_' + i % 2, x + 82 * Math.cos(a), y - 78 + 18 * d, 44, 44, now * 3, 0.85 + 0.2 * d); }
    if (o.moi && !n) { obox(x - 34, y + 92, 68, 28, OCRE, 3); txt('TOI', x - 34, y + 92, 68, 29, 21, INK, { one: 1 }); }
  };
  const camera = (x, y, rot, s, nez, sx = 1) => pose('mini_bois_camera_' + (nez ? 1 : 0), x, y, 190, 150, rot, s, 1, sx);
  const SENS = s => PX[s] > 960 ? -1 : 1;   // la caméra est du côté du feu
  // le compteur : la cassette, ses deux bobines, la bande qui avance ; à sa droite, ce qu'il faut faire. Tout tient au-dessus du cadre
  const compteur = (now, S, m) => {
    c.drawImage(I.mini_bois_compteur, 710, 72, 500, 104); const u = cl(m.film / m.goal, 0, 1); [[60, 1], [440, -1]].forEach(q => pose('mini_bois_bobine', 710 + q[0], 124, 52, 52, S.tourne * q[1]));
    box(817, 131, 286, 15, '#1c1e33'); box(817, 131, 286 * u, 15, m.rolling ? '#ff6a48' : '#d9a531'); const vu = m.rolling && Math.floor(now * 2.4) % 2 === 0; c.fillStyle = m.rolling ? (vu ? '#ff4a30' : '#7a2a26') : '#6b7090'; c.beginPath(); c.arc(826, 104, 11, 0, TAU); c.fill();
    txt(Math.floor(m.film) + ' s sur ' + m.goal, 842, 84, 262, 42, 31, m.rolling ? CREAM : '#b9bfd8', { one: 1 });
  };
  const conseil = (s, col = CREAM) => { obox(1262, 82, 600, 84, col, 5); txt(s, 1282, 83, 560, 84, 28, INK); };
  // on m'a crié dessus : le médaillon de celui qui crie, et sa bulle, au-dessus de moi
  const cri = (now, q, at) => { const t = now - at, u = saute(cl(t / 0.2, 0, 1)), z = 1.12 * u, x = cl(PX[q.to], 250, 1670), y = PY - 134; c.save(); c.globalAlpha *= cl((2.2 - t) / 0.3, 0, 1); c.translate(x + 5 * Math.sin(now * 34), y); c.scale(z, z); obox(-150, -36, 334, 64, '#ffd45e', 6); c.fillStyle = INK; c.beginPath(); c.moveTo(-4, 32); c.lineTo(38, 32); c.lineTo(12, 58); c.fill(); txt('DERRIÈRE TOI !', -106, -36, 286, 64, 33, INK, { one: 1 }); pose('lien_rond_' + HEROES[q.seat], -152, -4, 82, 82); c.restore(); };
  const neige = (x, y, w, h, now) => { c.save(); c.beginPath(); c.rect(x, y, w, h); c.clip(); const dx = Math.floor(now * 18) * 97 % 180, dy = Math.floor(now * 18) * 61 % 90; c.drawImage(I.mini_cassette_neige, x - dx, y - dy, Math.max(900, w + 200), Math.max(560, h + 120)); c.restore(); };

  // ce que la caméra filme : le même bois, en vert ; dans mon dos, rien que de la neige
  const viseur = (now, m, fx, fy) => {
    c.save(); c.beginPath(); c.rect(fx - FW / 2, fy - FH / 2, FW, FH); c.clip(); c.drawImage(I.mini_bois_n, 0, 0, 1920, 1080); if (m.she && m.pose < 2) dame(now, G.bo.elle, '_n'); arbres('_n'); if (m.she && m.pose >= 2) dame(now, G.bo.elle, '_n');
    for (let s = 0; s < N; s++) if (s !== seat) joueur(now, s, PX[s], PY, m.poses[s], { n: '_n' }); feu(now, '_n'); neige(PX[seat] - BLIND, 0, 2 * BLIND, 1080, now); c.save(); c.globalAlpha = 0.45; box(PX[seat] - BLIND, 0, 2 * BLIND, 1080, '#0f3a20'); c.restore(); txt('?', PX[seat] - 100, 330, 200, 240, 210, '#e8ffde', { one: 1, stroke: 16 }); txt('TON DOS', PX[seat] - 115, 560, 230, 60, 40, '#e8ffde', { one: 1, stroke: 9 });
    const y = fy - FH / 2 + ((now * 90) % (FH + 60)) - 60; c.globalAlpha = 0.1; box(fx - FW / 2, y, FW, 56, '#e8ffde'); c.restore();
    c.drawImage(I.mini_bois_cadre, fx - 320, fy - 250, 640, 500); if (m.rolling) { c.fillStyle = Math.floor(now * 2.4) % 2 ? '#7a2a26' : '#ff4a30'; c.beginPath(); c.arc(fx - 206, fy - 160, 11, 0, TAU); c.fill(); txt('REC', fx - 188, fy - 184, 110, 48, 32, '#fbf4df', { one: 1, stroke: 7, al: 'left' }); }
  };

  const bois = (now, v) => {
    const m = v.bois, over = v.over, S = G.bo = G.bo || { holder: m.holder, poses: [0, 0, 0, 0], posAt: [-9, -9, -9, -9], puni: [-9, -9, -9, -9], cris: {}, fx: m.fx, fy: m.fy, tourne: 0, fumee: 0, elle: null, crac: -9, dos: -9, selfie: -9, peur: -9, coin: -9, tenu: now };
    if (over) return fin(now, v, S);
    // ---- ce qui vient de changer
    if (isNew('crac', m.crack)) { S.crac = now; snd(now, 'mini_bois_crac', 0.95); shake(now, 9); }
    if (m.holder !== S.holder) { if (m.holder < 0) { snd(now, 'mini_bois_lance', 0.8); S.lance = now; } else { snd(now, 'mini_bois_attrape', 0.8); S.tenu = now; if (m.holder === seat) { S.fx = m.fx; S.fy = m.fy; } } S.holder = m.holder; }
    for (let s = 0; s < N; s++) if (m.poses[s] !== S.poses[s]) { const a = S.poses[s], b = m.poses[s]; S.poses[s] = b; if ((a === 1 || a === 3) !== (b === 1 || b === 3)) S.posAt[s] = now; if (b === 1) snd(now, 'mini_bois_tourne', s === seat ? 0.8 : 0.45); if (b === 2 && s === seat) snd(now, 'mini_bois_tournis', 0.7); if (b === 3) { S.puni[s] = now; } if (s === seat) { if (b === 1) { S.dos = now; snd(now + 0.14, m.behind ? 'mini_bois_bouh' : 'mini_bois_personne', 0.9); } if (b === 3) S.coin = now; if (a === 3) S.sorti = now; } }
    if (isNew('peur', m.scared)) { S.peur = now; snd(now + 0.05, 'mini_bois_fuit', 0.8); if (m.scaredBy !== seat) doPop(now, PX[m.scaredBy], 905, 'OUSTE !', OCRE); }
    if (isNew('puni', m.punished)) { snd(now, 'mini_bois_regle', 1); snd(now + 0.12, 'mini_bois_coin', 0.8); snd(now + 0.6, 'mini_bois_rembobine', 0.7); shake(now, 18); if (m.victim !== seat) doPop(now, PX[m.victim], 905, 'AU COIN !', HOT); }
    for (const q of m.calls) if (!S.cris[q.serial]) { S.cris[q.serial] = now; if (q.to === seat && q.seat !== seat) { snd(now, 'mini_bois_derriere', 0.9); } }
    if (m.selfie && !S.nez) { S.selfie = now; snd(now, 'mini_bois_selfie', 0.8); } S.nez = m.selfie; if (m.rolling) S.tourne += 2.6 / FPS; if (m.rolling !== S.roule) { S.roule = m.rolling; if (v.t >= 0) snd(now, m.rolling ? 'mini_bois_rec' : 'mini_bois_stop', 0.35); }
    S.fumee = lerp(S.fumee, m.smoke, 1 - Math.exp(-4 / FPS)); if (m.she) { const e = S.elle, f = !e || Math.hypot(e.x - m.sx, e.y - m.sy) > 320 ? 1 : 1 - Math.exp(-18 / FPS); S.elle = { x: e ? lerp(e.x, m.sx, f) : m.sx, y: e ? lerp(e.y, m.sy, f) : m.sy, pose: m.pose, dir: m.dir, u: m.su, peur: m.pose === 5 && now - S.peur < 0.4 }; } else S.elle = null;
    { const f = 1 - Math.exp(-16 / FPS); S.fx = lerp(S.fx, m.fx, f); S.fy = lerp(S.fy, m.fy, f); }
    const tient = m.holder === seat, possede = seat === tr.possessed, debout = m.poses[seat] === 0 || m.poses[seat] === 2;
    world(now, () => {
      if (possede && S.elle && m.pose < 2) dame(now, S.elle, ''); arbres(''); if (possede && S.elle && m.pose >= 2) dame(now, S.elle, '');
      c.save(); c.globalAlpha = 0.62; c.translate(960, 838); c.rotate(S.fumee * 0.42 + 0.02 * Math.sin(now * 1.3)); c.scale(1, 1 + 0.03 * Math.sin(now * 2.1)); c.drawImage(I['mini_bois_fumee_' + Math.floor(now * 2.2) % 2], -122, -480, 245, 490); c.restore();
      if (m.holder >= 0 && !m.selfie && m.poses[m.holder] !== 1) pose('mini_bois_lampe', S.fx, S.fy, 760, 600, 0, 1 + 0.02 * Math.sin(now * 13));
      for (let s = 0; s < N; s++) joueur(now, s, PX[s], PY, m.poses[s], { moi: s === seat, tour: cl((now - S.posAt[s]) / 0.22, 0, 1), puni: S.puni[s], derriere: 1 });
      feu(now, '');
      if (m.holder >= 0) { const d = SENS(m.holder), t = cl((now - S.tenu) / 0.2, 0, 1); camera(PX[m.holder] + 104 * d, PY + 62, (m.selfie ? 0.2 : -0.5 + 0.0002 * (S.fy - 700)) * d, 0.62 * (0.8 + 0.2 * saute(t)), m.selfie, m.selfie ? -d : d); if (m.selfie) { c.save(); c.globalAlpha = 0.4 + 0.1 * Math.sin(now * 20); pose('mini_bois_lampe', PX[m.holder], PY, 300, 250); c.restore(); } }
      else if (m.to >= 0) { const a = PX[m.from] + 104 * SENS(m.from), b = PX[m.to] + 104 * SENS(m.to), u = m.fly; camera(lerp(a, b, u), PY + 62 - 250 * Math.sin(u * Math.PI), u * 9 * (b > a ? 1 : -1), 0.7 + 0.15 * Math.sin(u * Math.PI)); }
      else camera(PX[Math.max(0, m.from)] + 104, PY + 150, 0.5, 0.6);
      if (tient && !m.selfie && debout) viseur(now, m, S.fx, S.fy);
      for (const q of m.calls) if (q.to === seat && now - S.cris[q.serial] < 2.2) cri(now, q, S.cris[q.serial]);   // les autres le lisent dans la bulle de celui qui crie
      if (now - S.crac < 0.95) { const t = now - S.crac, u = saute(cl(t / 0.16, 0, 1)); c.save(); c.globalAlpha = cl((0.95 - t) / 0.25, 0, 1); c.translate(tient ? (S.fx < 960 ? 1500 : 420) : 960, 356); c.rotate(-0.05); c.scale(u, u); c.drawImage(I.mini_bois_crac, -300, -121, 600, 242); txt('CRAC !', -165, -62, 330, 122, 80, RED, { one: 1 }); c.restore(); }
      if (m.selfie && tient) { // le selfie : un nez énorme, et ce qu'il y a derrière
        const u = saute(cl((now - S.selfie) / 0.25, 0, 1)); c.save(); c.translate(960, 500); c.rotate(-0.06 + 0.02 * Math.sin(now * 3)); c.scale(1.22 * u, 1.22 * u); c.drawImage(I['mini_bois_nez_' + HEROES[seat]], -280, -210, FW, FH); if (m.behind) c.drawImage(I.mini_bois_dos, -280, -210, FW, FH); c.drawImage(I.mini_bois_cadre, -320, -250, 640, 500); c.restore(); }
      // je me suis retourné : tout l'écran avec moi
      const td = now - S.dos; if (m.poses[seat] === 1 || (td < 1.65 && S.dos > 0)) {
        const u = td < 0.2 ? douce(td / 0.2) : td > 1.4 ? 1 - douce(cl((td - 1.4) / 0.2, 0, 1)) : 1; if (m.poses[seat] === 1) S.vue = m.behind; c.save(); c.translate(1920 * (1 - u), 0); c.drawImage(I.mini_bois_derriere, 0, 0, 1920, 1080);
        if (S.vue) { const f = cl((td - 0.55) / 0.75, 0, 1); pose('mini_bois_maitresse_' + (f > 0.02 ? Math.floor(now / 0.1) % 2 : 3), 960 + 420 * f * f, lerp(600, 530, f), 640, 820, f > 0.02 ? 0.12 : 0.05 * Math.sin(now * 44), lerp(0.98, 0.3, douce(f))); }
        else pose('mini_bois_champignon', 960, 620, 240, 262, 0.04 * Math.sin(now * 3), 0.92 + 0.06 * saute(cl(td / 0.3, 0, 1)));
        c.restore(); if (u > 0.9) ruban(S.vue ? 'BOUH !' : 'PERSONNE', S.vue ? "C'est elle qui a eu peur." : 'Juste un champignon. La tête te tourne.', S.vue ? OCRE : HOT, td);
      }
      if (m.poses[seat] === 3 || (S.sorti && now - S.sorti < 0.25)) auCoin(now, m, S);
      if (m.claws > 0 && debout) { const u = douce(m.claws), w = 14 * Math.sin(now * 17) * u; c.drawImage(I.mini_bois_doigts, -430 + 380 * u + w, 170, 430, 760); c.save(); c.translate(1920, 0); c.scale(-1, 1); c.drawImage(I.mini_bois_doigts, -430 + 380 * u - w, 150, 430, 760); c.restore(); if (S.griffe !== m.crack) { S.griffe = m.crack; snd(now, 'mini_bois_doigts', 0.9); } }
    });
    // ---- autour : la cassette, l'heure, ce qu'il faut faire
    compteur(now, S, m); timer(150, 150, v, now); if (v.t >= 0 && m.poses[seat] !== 3 && now - S.dos > 1.6) {
      if (tient) conseil(m.behind ? 'Elle est dans ton dos ! Lance la caméra, et retourne-toi !' : m.selfie ? 'Elle ne filme plus que ton nez : lance-la à un ami !' : m.rolling ? m.pose === 3 ? "Elle est derrière quelqu'un : clic droit, vite !" : 'Garde-la dans le cadre.' : "Trouve-la. Si elle n'est nulle part, elle est derrière toi !", m.behind ? '#f0b7a8' : m.selfie ? '#f6d98b' : CREAM);
      else if (m.poses[seat] === 2) conseil('Tu as le tournis : tu ne peux plus te retourner.', '#f0b7a8'); else if (m.holder >= 0) conseil(m.selfie ? NAMES_(m.holder) + ' filme son nez.' : m.rolling ? NAMES_(m.holder) + " l'a dans le cadre. Écoute !" : NAMES_(m.holder) + ' ne la voit pas…');
    }
    pop(now);
  };
  const NAMES_ = s => 'Le ' + NAMES[s][0] + NAMES[s].slice(1).toLowerCase();
  const ruban = (a, b, col, t) => { const k = t < 0.36 ? 0.7 + 0.3 * saute(cl((t - 0.2) / 0.16, 0, 1)) : 1; c.save(); c.translate(960, 838); c.scale(k, k); c.drawImage(teinte('ruban_titre', col), -430, -84, 860, 168); txt(a, -330, -70, 660, 136, 84, col === OCRE ? INK : CREAM, { one: 1 }); c.restore(); obox(960 - 330, 918, 660, 52, CREAM, 5); txt(b, 960 - 320, 919, 640, 52, 29, INK, { one: 1 }); };
  // au coin : le nez contre l'écorce ; la punition s'écrit, chaque clic ajoute une lettre
  const LIGNE = 'Je ne filmerai plus la Maîtresse.';
  const auCoin = (now, m, S) => {
    const t = now - S.coin, out = S.sorti && S.sorti > S.coin ? douce(cl((now - S.sorti) / 0.25, 0, 1)) : 0, u = douce(cl(t / 0.3, 0, 1)); c.save(); c.translate(0, -1080 * (1 - u) - 1080 * out); c.drawImage(I.mini_bois_ecorce, 0, 0, 1920, 1080);
    const f = out ? 1 : 1 - m.lefts[seat], tot = 3 * LIGNE.length, n = Math.floor(f * tot + 0.001); obox(330, 416, 1260, 384, '#2c5449', 12);
    for (let i = 0; i < 3; i++) { const a = LIGNE.slice(0, cl(n - i * LIGNE.length, 0, LIGNE.length)); txt(LIGNE, 400, 440 + i * 114, 1130, 108, 86, 'rgba(255,255,255,0.13)', { al: 'left', one: 1, font: 'Texte' }); txt(a, 400, 440 + i * 114, 1130, 108, 86, '#fbf6e4', { al: 'left', one: 1, font: 'Texte' }); }
    if (Math.floor(n / 4) !== S.craie && !out) { S.craie = Math.floor(n / 4); if (t > 0.3) snd(now, 'mini_bois_craie', 0.45, 0.9 + 0.2 * Math.abs(Math.sin(n))); } pose('mini_bois_bonnet', 960, 306, 337, 262, 0.03 * Math.sin(now * 5)); obox(660, 846, 600, 60, '#f6d98b', 6); txt('Clique pour écrire plus vite !', 670, 847, 580, 60, 33, INK, { one: 1 }); c.restore();
  };

  // la fin : la caméra est tombée par terre, et elle filme encore. Au milieu du bois, un coin
  const fin = (now, v, S) => {
    const m = v.bois, t = now - G.overAt, L = v.level; if (!S.fin) { S.fin = 1; snd(now, 'mini_bois_tombe', 0.9); snd(now + 0.5, 'mini_bois_neige', 0.6); if (L === 2) snd(now + 1.1, 'mini_bois_renifle', 0.8); else if (L === 0) snd(now + 0.95, 'mini_bois_regle', 1); }
    world(now, () => {
      if (t < 0.45) { c.save(); c.translate(960, 540); c.rotate(1.1 * (t / 0.45) * (t / 0.45)); const z = 1 + 0.9 * t; c.scale(z, z); c.translate(-960, -540); c.drawImage(I.mini_bois_n, 0, 0, 1920, 1080); arbres('_n'); for (let s = 0; s < N; s++) joueur(now, s, PX[s], PY, m.poses[s], { n: '_n' }); c.restore(); return; }
      const w = t - 0.45; c.save(); c.translate(960, 370); c.rotate(-0.07 + 0.02 * Math.exp(-6 * w) * Math.sin(w * 40)); c.scale(1.3, 1.3); c.translate(-960, -540); c.drawImage(I.mini_bois_fin, 0, 0, 1920, 1080);   // tout se passe au-dessus du bandeau de fin
      if (L === 2) { pose('mini_bois_maitresse_5', 960 + 3 * Math.sin(now * 23), 566, 640, 820, 0.012 * Math.sin(now * 7), 0.6); [[600, 0], [752, 1], [1168, 2], [1320, 3]].forEach(q => joueur(now, q[1], q[0], 676 - 14 * Math.abs(Math.sin(now * 5 + q[1])), 0, { moi: q[1] === seat, z: 0.8 })); }
      else if (L === 1) { const u = douce(cl((w - 0.35) / 1.1, 0, 1)); pose('mini_bois_maitresse_' + (u > 0 && u < 1 ? Math.floor(now / 0.12) % 2 : 3), lerp(1130, 1900, u), 560, 640, 820, u > 0 ? 0.1 : 0.04 * Math.sin(now * 40), 0.6); [[590, 0], [740, 1], [890, 2], [1290, 3]].forEach(q => joueur(now, q[1], q[0], 676, 0, { moi: q[1] === seat, z: 0.8 })); }
      else { [[752, 662, 0], [888, 640, 1], [1032, 640, 2], [1168, 662, 3]].forEach(q => joueur(now, q[2], q[0], q[1], 3, { moi: q[2] === seat, z: 0.7, puni: G.overAt + 0.5 + 0.1 * q[2] })); pose('mini_bois_maitresse_4', 500, 560, 640, 820, 0.02 * Math.sin(now * 6), 0.64); }
      c.restore(); const g = L === 1 ? cl((w - 1.3) / 0.6, 0, 0.75) : 0; if (g > 0) { c.save(); c.globalAlpha = g; neige(0, 0, 1920, 1080, now); c.restore(); }
      [[70, 100, 1, 1], [1850, 100, -1, 1], [1850, 940, -1, -1], [70, 940, 1, -1]].forEach(q => { [[17, INK], [8, '#fbf4df']].forEach(b => { c.lineWidth = b[0]; c.strokeStyle = b[1]; c.lineCap = 'round'; c.beginPath(); c.moveTo(q[0], q[1] + 90 * q[3]); c.lineTo(q[0], q[1]); c.lineTo(q[0] + 90 * q[2], q[1]); c.stroke(); }); });
      if (Math.floor(now * 2.4) % 2 === 0 || L === 1) { c.fillStyle = L === 1 ? '#8a8fa8' : '#ff4a30'; c.beginPath(); c.arc(128, 158, 17, 0, TAU); c.fill(); } txt(L === 1 ? 'FIN DE BANDE' : 'REC', 160, 122, 420, 74, 50, '#fbf4df', { one: 1, stroke: 9, al: 'left' });
      if (w < 0.42) { c.save(); c.globalAlpha = 1 - cl((w - 0.2) / 0.22, 0, 1); neige(0, 0, 1920, 1080, now); c.restore(); }
    });
    pop(now);
  };
  return {
    bois: { draw: bois,
      brief: now => { // la partie en six secondes : elle arrive derrière le Rat, la caméra la voit, on crie, il se retourne, elle s'enfuit
        const t = now % 6, X = [220, 590, 960], H = [0, 1, 2], tours = t > 3.1 && t < 4.9, x = t < 0.9 ? lerp(-120, 400, t / 0.9) : t < 1.5 ? 400 : t < 2 ? lerp(400, 590, (t - 1.5) / 0.5) : t < 3.2 ? 590 : lerp(590, 1500, (t - 3.2) / 1), pz = t < 0.9 ? 0 : t < 1.5 ? 1 : t < 2 ? 2 : t < 3.2 ? 3 : 5, y = t < 1.5 ? 392 : t < 2 ? lerp(392, 462, (t - 1.5) / 0.5) : t < 3.2 ? 462 : 400;
        const q = { x, y, pose: pz, dir: 1, u: cl((t - 2) / 1.4, 0, 1), peur: t > 3.2 && t < 3.6 }, fx = cl(x, 280, 860), TXB = [30, 405, 775, 1140], bois = n => TXB.forEach((a, i) => c.drawImage(I['mini_bois_arbre_' + i % 3 + n], a - 180, -140, 360, 800)), sacs = n => H.forEach(s => { if (n && s === 2) return; joueur(now, s, X[s], PY, s === 1 && tours ? 1 : 0, { n, tour: s === 1 ? cl(t < 4 ? (t - 3.1) / 0.22 : (t - 4.9) / 0.22, 0, 1) : 1 }); });
        bois(''); sacs(''); camera(X[2] - 104, PY + 62, 0.5, 0.62, false, -1); if (t < 4.3) { c.save(); c.beginPath(); c.rect(fx - FW / 2, 236, FW, FH); c.clip(); c.drawImage(I.mini_bois_n, 0, 0, 1920, 1080); if (pz < 2) dame(now, q, '_n'); bois('_n'); if (pz >= 2) dame(now, q, '_n'); sacs('_n'); c.restore(); c.drawImage(I.mini_bois_cadre, fx - 320, 196, 640, 500); }
        if (t > 2.35 && t < 3.6) { c.save(); c.translate(590, PY + 130); const u = saute(cl((t - 2.35) / 0.2, 0, 1)); c.scale(u, u); obox(-150, -36, 334, 64, CREAM, 6); txt('DERRIÈRE TOI !', -106, -36, 286, 64, 33, INK, { one: 1 }); pose('lien_rond_hibou', -152, -4, 82, 82); c.restore(); } },
      words: v => v.level === 2 ? ["C'EST DANS LA BOÎTE", "Elle s'est vue dans le film. Elle est allée au coin toute seule."] : v.level === 1 ? ['PLUS DE BANDE', 'On y voit surtout des arbres, et un nez.'] : ['AU COIN !', 'Toute la classe est punie. Et sans rature.'] }
  };
};
