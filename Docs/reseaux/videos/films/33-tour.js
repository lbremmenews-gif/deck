// 33. « Un seul tour » : du jeu pur. Gabriel n'a plus que 400 PV, et il tue toute la table au prochain tour. Quatre joueurs, un plan en cinq étapes, et le Crapaud garde le dernier coup.
// Le vrai combat, les vraies règles (les mains sont choisies) : un œil ouvert arrête tout coup de plus de 10, « Langue Collante » double les dégâts des alliés, et le possédé peut se révéler même en plein combat de gardien.
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, L = V.L, INK = C.INK, { clamp, lerp, seg } = CN;
  // un temps de la musique = 24 images (150 à la minute)
  const t = { mourir: 48, plan: 96, rat: 120, langue: 264, hibou: 360, serpent: 552, reste: 744, fin: 816, glisse: 912, bouton: 1050, dents: 1160, duel: 1280, avait: 1400, carton: 1472 }, A = V.appel(t.carton, [['08a', 22, { clic: 1 }], ['08b', 10]], { reste: 40 }), N = A.N;
  // chaque étape : la prise, puis les repères [image du film, image de la prise] entre lesquels elle défile
  const P = {
    boss: [[0, 0], [120, 120]],
    rat: [[t.rat, 10], [t.rat + 36, 45], [t.rat + 84, 93], [t.rat + 120, 122], [t.langue, 146]],
    langue: [[t.langue, 14], [t.langue + 36, 50], [t.hibou, 99]],
    hibou: [[t.hibou, 26], [t.hibou + 48, 74], [t.hibou + 96, 110], [t.hibou + 144, 158], [t.serpent, 199]],
    serpent: [[t.serpent, 24], [t.serpent + 144, 168], [t.serpent + 167, 189], [t.serpent + 168, 191], [t.serpent + 190, 215], [t.reste, 215]],
    reste: [[t.reste, 0], [t.fin, 24]],
    fin: [[t.fin, 24], [t.glisse, 99]],
  };
  const va = (K, f) => { let i = 0; while (i < K.length - 2 && f >= K[i + 1][0]) i++; const [a, x] = K[i], [b, y] = K[i + 1]; return Math.round(clamp(lerp(x, y, (f - a) / (b - a)), Math.min(x, y), Math.max(x, y))); };
  const ORDRE = [['boss', 0], ['rat', t.rat], ['langue', t.langue], ['hibou', t.hibou], ['serpent', t.serpent], ['reste', t.reste], ['fin', t.fin]], etape = f => { let r = ORDRE[0]; for (const q of ORDRE) if (f >= q[1]) r = q; return r; };
  const pr = e => 'u_' + (e === 'reste' ? 'fin' : e);
  // les coups : [image, PV qui restent, force de la secousse]
  const COUPS = [[t.rat + 36, 390, 8], [t.rat + 48, 380, 8], [t.rat + 60, 370, 8], [t.rat + 72, 360, 8], [t.rat + 84, 350, 8], [t.rat + 120, 324, 18], [t.hibou + 24, 310, 10], [t.hibou + 48, 296, 10], [t.hibou + 96, 224, 24], [t.hibou + 144, 144, 26], [t.serpent + 144, 132, 14], [t.serpent + 168, 4, 40]];
  const pv = f => { let r = 400; for (const q of COUPS) if (f >= q[0]) r = q[1]; return r; };
  // la grande barre de vie, posée sur la petite du jeu : le morceau jaune est ce qu'on vient d'enlever
  const barre = (c, y, v, f, o) => { o = o || {}; const max = o.max || 820, x = 110, w = 860, h = 84; let d = null; for (const q of o.coups || COUPS) if (f >= q[0]) d = q; const i = d ? (o.coups || COUPS).indexOf(d) : -1, avant = d ? (i > 0 ? (o.coups || COUPS)[i - 1][1] : 400) : v, e = d ? f - d[0] : 99, fant = lerp(avant, v, E.io2(seg(e, 9, 24))), k = 1 + 0.1 * (1 - E.out4(seg(e, 0, 9)));
    c.save(); c.translate(540, y); c.scale(1 + (k - 1) * 0.4, k); c.translate(-540, -y); const R = (q, r, col) => { c.fillStyle = col; c.beginPath(); c.roundRect(x - r, y - h / 2 - r, Math.max(0, q) + 2 * r, h + 2 * r, 12 + r); c.fill(); }; c.fillStyle = 'rgba(0,0,0,.4)'; c.beginPath(); c.roundRect(x - 12, y - h / 2 - 2, w + 30, h + 24, 22); c.fill(); R(w, 13, INK); R(w, 5, C.CREAM); R(w, 0, '#33262a');
    c.save(); c.beginPath(); c.roundRect(x, y - h / 2, w, h, 12); c.clip(); if (!o.monte) { c.fillStyle = C.YELLOW; c.fillRect(x, y - h / 2, w * fant / max, h); } c.fillStyle = C.RED; c.fillRect(x, y - h / 2, Math.max(o.monte ? 0 : 7, w * v / max), h); c.fillStyle = 'rgba(255,255,255,.16)'; c.fillRect(x, y - h / 2, w * v / max, h * 0.34); c.restore();
    TR.lettres(String(Math.round(v)), 540, y + 3, 92 * (1 + 0.28 * (1 - E.out4(seg(e, 0, 8)))), { police: 'MelTexte', col: C.CREAM, trait: 22 }); c.restore(); };
  const haut = (c, prise, n, o) => { o = o || {}; c.save(); c.beginPath(); c.rect(-80, -80, 1240, 1006); c.clip(); V.jeu(c, prise, n, -22 + (o.dx || 0), -19, 1124, 968, { z: o.z || 1, cx: 0.5, cy: o.cy || 0.52 }); c.restore(); };
  const bas = (c, prise, n, o) => { o = o || {}; c.save(); c.beginPath(); c.rect(-80, 934, 1240, 1080); c.clip(); V.jeu(c, prise, n, -22 + (o.dx || 0), 926, 1124, 1031, { z: o.z || 1, cx: 0.5, cy: o.cy || 0.5 }); c.restore(); };
  const joint = (c, dx) => { c.fillStyle = INK; c.fillRect(-80 + (dx || 0), 916, 1240, 26); c.fillStyle = C.CREAM; c.fillRect(-80 + (dx || 0), 926, 1240, 6); };
  // une carte de héros, découpée dans sa prise (à l'échelle 1) : elle jaillit du bas, penchée
  const ami = (c, prise, n, x, y, f, f0, rot, k) => { if (f < f0) return; const e = E.back(seg(f, f0, f0 + 9)), w = 330 * (k || 1), h = 498 * (k || 1); c.save(); c.translate(x, lerp(2300, y, e)); c.rotate(rot * (2 - e)); c.fillStyle = 'rgba(0,0,0,.45)'; c.fillRect(-w / 2 + 12, -h / 2 + 16, w, h); V.jeu(c, prise, n, -w / 2, -h / 2, w, h, { z: 1.98, cx: 0.4965, cy: 0.2812 }); c.strokeStyle = INK; c.lineWidth = 9; c.strokeRect(-w / 2, -h / 2, w, h); c.restore(); };
  const AMIS = [['u_rat_b', t.bouton + 34, 195, -0.05, 'TOAD.', 'CRAPAUD.'], ['u_hibou_b', t.bouton + 58, 540, 0.03, 'TOAD?!', 'CRAPAUD ?!'], ['u_serpent_b', t.bouton + 82, 885, 0.06, '_NO!!_', '_NON !!_']];
  // « ou on meurt tous » : le coup qui attend chacun, tamponné sur sa carte
  const TAMPONS = [[t.mourir + 6, 118, 1330, -0.09], [t.mourir + 12, 388, 1330, 0.07], [t.mourir + 18, 658, 1330, -0.06], [t.mourir + 24, 905, 1290, 0.09]];
  const YEUX = [t.rat + 36, t.rat + 48, t.rat + 60, t.rat + 72, t.rat + 84];
  const CHOCS = COUPS.map(q => [q[0], q[2]]).concat([[t.mourir, 14], ...TAMPONS.map(q => [q[0], 7]), [t.plan, 10], [t.rat, 10], [t.langue, 10], [t.langue + 36, 14], [t.hibou, 10], [t.serpent, 10], [t.reste, 12], [t.fin, 14], [t.dents, 46], [t.duel, 18], [t.avait, 14], [t.carton, 14]]);
  const nGlisse = f => Math.min(239, 96 + f - t.glisse), nBouton = f => Math.min(335, 226 + f - t.bouton), nDents = f => f < t.dents + 112 ? 336 + f - t.dents : 497 + f - t.dents - 112, nDuel = f => Math.min(719, 508 + f - t.duel);
  // la bande à dents du jeu, coupée en deux : « Le Crapaud » en haut, « se révèle » en bas
  const dents = () => [L('u_dents_a', 'u_dents_c'), L('u_dents_b', 'u_dents_d')];
  // la phrase tient sur deux panneaux : chacun couvre de noir de bouche le mot que l'autre montre. bord : où passe la coupure entre les deux mots, en points du jeu (les lettres s'écartent peu à peu)
  const CADRE = { u_dents_a: [680, 5.2], u_dents_b: [1095, 2.95], u_dents_c: [825, 4.8], u_dents_d: [1125, 5.65] }, bord = n => L(823 - (n - 349) / 7, 990);
  const cache = (c, prise, n, z, yc, sens) => { if (n > 501) return; const [X, zo] = CADRE[prise], k = 0.5625 * zo * 1.041 * z, x = 540 + (bord(n) - X) * k, y1 = yc - 63 * k, y2 = yc + 65 * k, g = c.createLinearGradient(0, y1, 0, y2); [[0, 0], [0.1, 1], [0.88, 1], [1, 0]].forEach(q => g.addColorStop(q[0], 'rgba(23,11,23,' + q[1] * seg(n, 342, 345) + ')')); c.fillStyle = g; c.fillRect(sens > 0 ? x : x - 1200, y1, 1200, y2 - y1); };
  // le possédé révélé prend la place du boss : la barre se remplit de ses points de vie à lui
  const monte = f => lerp(4, 1268, E.io2(seg(f, t.duel + 34, t.duel + 74))) + (f >= A.clic + 6 ? 1 : 0);
  V.film('tour', { images: N, appel: A,
    prises: f => { if (f >= t.duel) return [['u_dents', nDuel(f)], ['u_duel_b', nDuel(f)]]; if (f >= t.dents) return dents().map(q => [q, nDents(f)]); if (f >= t.bouton) return [['u_bouton', nBouton(f)], ['u_langue_b', 14], ...AMIS.map(a => [a[0], 14])]; if (f >= t.glisse) return [['u_suit', nGlisse(f)]]; const [e] = etape(f), n = va(P[e], f); return [[pr(e) + '_a', n], [pr(e) + '_b', n]]; },
    dessine: (c, f) => {
      const [sx, sy] = CHOCS.reduce((a, [q, k]) => { const s = V.sec(f, q, k, k > 30 ? 26 : 13); return [a[0] + s[0], a[1] + s[1]]; }, [0, 0]); c.save(); c.translate(sx, sy);
      const m = (s, a, b, y, ta, o) => { if (f >= a && f < b) V.mots(c, s, 540, y, ta, f, a, Object.assign({ large: 990, k0: 1.25 }, o)); };
      if (f < t.glisse) { const [e, f0] = etape(f), n = va(P[e], f), p = pr(e), g = f - f0; let z = 1; for (const q of COUPS) if (f >= q[0] && f < q[0] + 12 && q[2] > 9) z = lerp(1 + q[2] / 260, 1, E.out4(seg(f, q[0], q[0] + 11)));
        const merci = e === 'langue' && f >= t.langue + 60, entre = e === 'boss' || e === 'reste' ? 0 : 1 - E.out4(seg(g, 0, 9)); c.fillStyle = INK; c.fillRect(-80, -80, 1240, 2080);
        haut(c, p + '_a', n, { z: e === 'boss' && f < t.mourir ? lerp(1.12, 1, E.out4(seg(f, 0, 14))) : e === 'reste' ? lerp(1.5, 1.36, E.out4(seg(g, 0, 12))) : z });
        bas(c, p + '_b', n, { dx: entre * (e === 'langue' || e === 'serpent' || e === 'fin' ? 1160 : -1160), z: e === 'boss' && f >= t.mourir ? lerp(1.18, 1, E.out4(seg(f, t.mourir, t.mourir + 11))) : merci ? lerp(2.1, 1.9, E.out4(seg(f, t.langue + 60, t.langue + 70))) : 1, cy: merci ? 0.23 : 0.5 }); joint(c);
        if (e === 'rat') { const o = E.out4(seg(g, 4, 14)) * (1 - E.in3(seg(f, t.langue - 12, t.langue - 2))); c.save(); c.translate(0, -290 * (1 - o)); c.fillStyle = 'rgba(13,11,16,.86)'; c.fillRect(-80, -80, 1240, 350); c.fillStyle = C.CREAM; c.fillRect(-80, 262, 1240, 8); YEUX.forEach((q, i) => { const s = seg(f, q, q + 6), b = 1 + 0.25 * (1 - E.out4(seg(f, q, q + 10))) * (f >= q ? 1 : 0); D.oeil(c, 540 + (i - 2) * 198, 176, 0.128 * b, { open: f >= q ? Math.max(0, 1 - s * 1.2) : 1, lx: 0.5 * Math.sin(f * 0.05 + i), cils: 0.7, trait: C.CREAM }); }); c.restore(); }
        barre(c, 836, pv(f), f); }
      else if (f < t.bouton) V.jeu(c, 'u_suit', nGlisse(f), -24, -42, 1128, 2004);
      else if (f < t.dents) { const g = f - t.bouton, sur = g >= 27; c.fillStyle = INK; c.fillRect(-80, -80, 1240, 2080);
        c.save(); c.beginPath(); c.rect(-80, -80, 1240, 1006); c.clip(); V.jeu(c, 'u_bouton', nBouton(f), -22, -19, 1124, 968, { z: sur ? lerp(1.7, 1.5, E.out4(seg(g, 27, 36))) : lerp(1.15, 1, E.out4(seg(g, 0, 9))), cx: sur ? 0.67 : 0.5, cy: sur ? 0.27 : 0.355 }); c.restore();
        c.save(); c.beginPath(); c.rect(-80, 934, 1240, 1080); c.clip(); D.rayons(c, 540, 1440, 34, '#5c1a1c', '#3a1114', 0.05); ami(c, 'u_langue_b', 14, 540, 1400, f, t.bouton - 9, 0, 1.55); if (g >= 30) { c.fillStyle = 'rgba(13,11,16,' + 0.6 * seg(g, 30, 38) + ')'; c.fillRect(-80, 934, 1240, 1080); } AMIS.forEach(a => ami(c, a[0], 14, a[2], 1290, f, a[1], a[3], 1)); c.restore(); joint(c); }
      else if (f < t.duel) { const n = nDents(f), k = lerp(1.3, 1, E.out4(seg(f, t.dents, t.dents + 10))), [a, b] = dents(); c.fillStyle = INK; c.fillRect(-80, -80, 1240, 2080); haut(c, a, n, { z: k }); cache(c, a, n, k, 465, 1); c.save(); c.beginPath(); c.rect(-80, 934, 1240, 1080); c.clip(); bas(c, b, n, { z: k }); cache(c, b, n, k, 1441, -1); c.restore(); joint(c); }
      else { const n = nDuel(f), v = f >= t.avait; c.fillStyle = INK; c.fillRect(-80, -80, 1240, 2080);
        haut(c, 'u_dents', n, { z: v ? lerp(1.75, 1.6, E.out4(seg(f, t.avait, t.avait + 10))) : lerp(1.2, 1, E.out4(seg(f, t.duel, t.duel + 12))), cy: v ? 0.42 : 0.52 }); bas(c, 'u_duel_b', n, { z: v ? lerp(1.2, 1.1, E.out4(seg(f, t.avait, t.avait + 10))) : 1 });
        if (f >= t.carton) { c.fillStyle = 'rgba(13,11,16,' + 0.86 * E.out4(seg(f, t.carton, t.carton + 9)) + ')'; c.fillRect(-80, 934, 1240, 1080); } joint(c); barre(c, 836, monte(f), 1e6, { max: 1268, monte: 1, coups: [] }); }
      c.restore();
      // les mots
      const pas = (k, a, b) => { if (f >= a && f < b) V.bandeau(c, L('STEP ', 'ÉTAPE ') + k, 540, 934, 62, f, a, { rot: -0.02, fond: C.YELLOW }); };
      if (f < t.mourir) { V.mots(c, L('*400 HP* LEFT.', 'PLUS QUE *400 PV.*'), 540, 985, 150, f, null, { large: 990 }); V.mots(c, L('_ONE TURN._', '_UN SEUL TOUR._'), 540, 1150, 190, f, null, { large: 990 }); }
      TAMPONS.forEach(([a, x, y, rot]) => { if (f >= a && f < t.plan) V.bandeau(c, '−34', x, y, 118, f, a, { rot, fond: C.RED, col: C.CREAM }); });
      m(L('OR WE ALL _DIE._', 'OU ON _MEURT TOUS._'), t.mourir, t.plan, 1700, 160); m(L('THE *PLAN:*', 'LE *PLAN :*'), t.plan, t.rat, 1000, 190);
      pas(1, t.rat, t.langue); m(L('CLOSE HIS *EYES.*', 'FERMER SES *YEUX.*'), t.rat + 6, t.langue, 1036, 128);
      pas(2, t.langue, t.langue + 60); m(L('*DOUBLE* DAMAGE.', 'DÉGÂTS *DOUBLÉS.*'), t.langue + 6, t.langue + 60, 1036, 128); m(L('THANKS, TOAD.', 'MERCI, CRAPAUD.'), t.langue + 60, t.hibou, 1640, 140);
      pas(3, t.hibou, t.serpent); m(L('HIT HIM.', 'COGNER.'), t.hibou + 6, t.hibou + 84, 1036, 128); m(L('*HARDER.*', '*PLUS FORT.*'), t.hibou + 84, t.hibou + 132, 1036, 140); m(L('_HARDER!_', '_PLUS FORT !_'), t.hibou + 132, t.serpent, 1036, 158);
      pas(4, t.serpent, t.reste); m(L('BURN HIM.', 'BRÛLER.'), t.serpent + 6, t.serpent + 96, 1036, 128); m(L('*DOUBLE IT.*', '*DOUBLER.*'), t.serpent + 96, t.serpent + 160, 1036, 140); m(L('_BOOM._', '_BOUM._'), t.serpent + 168, t.reste, 1050, 230);
      m(L('*4 HP* LEFT.', 'PLUS QUE *4 PV.*'), t.reste, t.fin, 1050, 180);
      pas(5, t.fin, t.glisse); m(L('TOAD. *FINISH HIM.*', 'CRAPAUD, *ACHÈVE-LE.*'), t.fin + 6, t.glisse, 1036, 128);
      m(L('…TOAD?', '…CRAPAUD ?'), t.glisse + 92, t.bouton + 27, 1560, 170);
      if (f < t.dents) AMIS.forEach(a => { if (f >= a[1]) V.mots(c, L(a[4], a[5]), a[2], 1590, 92, f, a[1] + 3, { large: 320 }); });
      m(L('THE BOSS HAD *4.*', 'LE BOSS EN AVAIT *4.*'), t.duel + 4, t.duel + 60, 1020, 128); m(L('THE TOAD HAS _1268._', 'LE CRAPAUD, _1268._'), t.duel + 60, t.avait, 1020, 128); m(L('WE HAD IT.', 'ON L’AVAIT.'), t.avait, t.carton, 1020, 190);
      if (f >= t.carton) { V.souhait(c, f, A, { y: 1050, pas: 126, b: 1390, sy: 1552, souris: { ecart: [232, 62] } }); V.bandeau(c, L('+1 HP', '+1 PV'), 860, 700, 104, f, A.clic + 6, { rot: 0.06, fond: C.RED, col: C.CREAM }); }
      V.grain(c, 0.28);
    },
    sons: () => { const s = []; const sn = (f, nom, g, pano, demi, d, o) => s.push([Math.round(f), nom, g || 0, pano || 0, demi || 0, d || 0, o || {}]);
      sn(0, 'choc', 1, 0, -3, 1.2, { taille: 0.8 }); sn(t.mourir, 'choc', 1, 0, -5, 1.2, { taille: 0.8 }); TAMPONS.forEach(([a, x], i) => { sn(a, 'tampon', 1, (x - 540) / 900, -i); sn(a, 'jeu:coup_' + (1 + i % 3), 2, (x - 540) / 900, -2); }); sn(t.plan, 'tampon', -1, 0, 0); sn(t.plan + 4, 'aspire', -5, 0, 0, 0.32);
      [t.rat, t.langue, t.hibou, t.serpent, t.fin].forEach((q, i) => { sn(q, 'glisse', -4, i % 2 ? 0.5 : -0.5, i, 0.2); sn(q + 1, 'tampon', -3, 0, i); });
      YEUX.forEach((q, i) => sn(q, 'oeil_ferme', 0, (i - 2) * 0.2, i, 0.2)); COUPS.forEach(([q, , k]) => { if (k > 9) sn(q, 'choc', k > 30 ? 6 : k > 20 ? 2 : -3, 0, k > 30 ? -7 : -3, k > 30 ? 2 : 1, { taille: Math.min(1, k / 30), baisse: k > 30 ? 6 : 0 }); });
      sn(t.langue + 36, 'langue', 1); sn(t.langue + 60, 'pop', -4); sn(t.serpent + 122, 'aspire', 0, 0, 0, 0.55); sn(t.serpent + 168, 'braam', -1, 0, 0, 1.2); sn(t.reste, 'tampon', 0, 0, -3);
      // le silence : la souris s'en va, deux battements de cœur, la corde se tend
      [[88, -6], [100, -9], [124, -5], [136, -8]].forEach(([d, g]) => sn(t.glisse + d, 'sourd', g, 0, d % 24 ? -2 : 0)); [[12, -5], [22, -8], [40, -4], [50, -7], [66, -3], [75, -6], [90, -2], [98, -4]].forEach(([d, g]) => sn(t.bouton + d, 'sourd', g)); sn(t.glisse + 92, 'tension', -17, 0, 0, (t.dents - t.glisse - 92) / 60, { monte: 2.2, lent: 6, vite: 40 }); sn(t.bouton, 'glisse', -5, 0, -2, 0.2);
      AMIS.forEach((a, i) => { sn(a[1], 'pop', 0, (i - 1) * 0.5, i * 2); sn(a[1] + 4, 'tampon', -3, (i - 1) * 0.5, i); });
      // la révélation, la mâchoire qui claque, la barre qui se remplit, et plus personne ne parle
      sn(t.dents, 'choc', 6, 0, -6, 2.2, { taille: 1, baisse: 5 }); sn(t.dents, 'braam', 0, 0, 0, 1.7); sn(t.dents + 6, 'rugit', 1, 0, 0, 1.3); sn(t.dents, 'jeu:tribunal', 4); sn(t.dents + 3, 'jeu:murmure', 4); sn(t.duel - 2, 'machoire', 5); sn(t.duel - 2, 'jeu:morsure', 6); sn(t.duel - 2, 'choc', 2, 0, -4, 1.2, { taille: 0.7 }); sn(t.duel + 74, 'montee', -5, 0, 0, 0.66); sn(t.duel + 74, 'choc', 5, 0, -5, 1.6, { taille: 1 });
      sn(t.avait, 'tampon', 0, 0, -4); sn(t.avait + 14, 'coassement', 3, 0, -1); sn(t.avait + 34, 'grillon', 4, 0.4, 0, 0.62); sn(A.clic + 6, 'jeu:mini_point', 0); sn(A.t['08b'] - 4, 'haleine', -6, 0, -4, 1.2); return s; },
    jeu: () => { const J = []; for (const [e, regle, g] of [['rat', { enchainement: 9, palier: 5, survol: null, viser: null, malus: null, debut_tour: null, bonus: null, armure: null, melange: null, carte_pioche: null, carte_defausse: null, carte_prise: -4 }, 1], ['langue', { survol: null, viser: null, carte_prise: -4 }, 1], ['hibou', { enchainement: 9, carnage: 6, survol: null, viser: null, debut_tour: null, bonus: null, armure: null, melange: null, carte_pioche: null, carte_prise: -4 }, 2], ['serpent', { enchainement: 9, survol: null, viser: null, carte_prise: -4 }, 2], ['reste', {}, -6], ['fin', {}, 0]]) for (let i = 0; i < P[e].length - 1; i++) { const [a, x] = P[e][i], [b, y] = P[e][i + 1]; if (y > x) J.push([pr(e) + '_b', a, x, y, (y - x) / (b - a), regle, g]); }
      return J.concat([['u_suit', t.glisse, 96, 234, 1, {}, 4], ['u_bouton', t.bouton, 226, 334, 1, { '*': null, clic: 6 }, 8]]); },
    musique: () => [['jeu:elite', 0.2, 0, t.glisse + 84, -3, 0.0, 0.05, { arret: 46 }], ['jeu:revelation_2', 0, t.dents, t.avait, -2, 0.0, 0.04], ['jeu:revelation_2', 20, t.carton, N, -6, 0.02, 0.3]] });
})();
