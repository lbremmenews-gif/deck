// 32. « Qu'est-ce qui a changé ? » : du jeu pur, et c'est le spectateur qui joue. Trois manches ; à la troisième, le jeu lui a donné un faux souvenir… et le Serpent l'appuie. Pourquoi ?
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, L = V.L, INK = C.INK, { clamp, lerp, seg } = CN, U = 1920;
  const PR = 'p_salon';
  // le déroulé, et pour chaque morceau la première image de la prise (regarder, noir, chercher, réponse)
  // un temps de la musique de l'hôtel = 42,86 images (84 à la minute)
  const B = 60 * 60 / 84, b = k => Math.round(k * B), t = { r1: 0, n1: b(3), c1: b(4), a1: b(7), r2: b(9), n2: b(12), c2: b(13), a2: b(16), r3: b(18), n3: b(21), c3: b(22), a3: b(26) }; t.menti = t.a3 + 86; t.serpent = t.menti + 70; t.menteur = t.serpent + 68; t.carton = t.menteur + 72; const A = V.appel(t.carton, [['07a', 26], ['07b', 32, { clic: 1 }]], { clic: S => S.fin['07a'] + 16, bt: t.carton + 12, reste: 40, sans: { souris: 1 } }), NO = [A.clic - 9, A.clic + 7], N = A.N;
  const M = [[t.r1, 332 - b(3)], [t.n1, 332], [t.c1, 408], [t.a1, 572], [t.r2, 1047 - b(3)], [t.n2, 1047], [t.c2, 1127], [t.a2, 1432], [t.r3, 1912 - b(3)], [t.n3, 1912], [t.c3, 1987], [t.a3, 2313]];
  const n = f => { let q = M[0]; for (const m of M) if (f >= m[0]) q = m; return f >= t.serpent ? nBocal(f) : f >= t.a3 ? q[1] + Math.floor((f - t.a3) * 0.78) : q[1] + f - q[0]; };
  // le salon en entier (prise de 760 points du jeu de large, de 592 à 1352), un peu plus large en français : la phrase de la réponse est plus longue. Ce qui dépasse en bas reste dans le noir de la barre des joueurs.
  const K = L(1.636, 1.5), PX = 1244 / 760; // un point du jeu = K points de la vidéo
  const salon = (c, k, z) => { const h = Math.min(1960, 1080 * K * z), ks = K * z / PX; V.jeu(c, PR, k, -30, 0, 1140, h, { z: ks / Math.max(1140 / 1244, h / 1767) }); if (h < 1920) { const g = c.createLinearGradient(0, h - 40, 0, h); g.addColorStop(0, 'rgba(18,11,14,0)'); g.addColorStop(1, '#120b0e'); c.fillStyle = g; c.fillRect(-60, h - 40, 1200, 42); c.fillStyle = '#120b0e'; c.fillRect(-60, h, 1200, 2000 - h); } };
  const point = (x, y) => [540 + (x - 972) * K, y * K]; // où tombe un point du jeu quand on voit tout le salon
  // les gros plans, filmés de près : [début, fin, prise]
  const PRES = [[t.a1 + 3, t.r2, 'p_salon_portrait'], [t.a2 + 3, t.r3, 'p_salon_chat'], [t.serpent, t.menteur, 'p_salon_bocal'], [t.menteur, N + 1, 'p_salon_serpent']], pres = f => PRES.find(q => f >= q[0] && f < q[1]);
  const nBocal = f => 2134 + Math.min(28, Math.floor((f - t.serpent) * 0.2));
  // un cercle rouge tracé d'un trait, et une petite pancarte au-dessus d'une carte
  const cercle = (c, x, y, rx, ry, f, f0) => { const e = seg(f, f0, f0 + 11); if (e <= 0) return; c.save(); c.translate(x, y); c.rotate(-0.03); c.lineCap = 'round'; for (const [col, l] of [[INK, 22], [C.RED, 13]]) { c.beginPath(); for (let i = 0; i <= 60 * e; i++) { const a = -2.2 + i / 60 * 6.75, d = 1 + 0.05 * Math.sin(a * 1.7 + 1) + i / 60 * 0.05; c.lineTo(Math.cos(a) * rx * d, Math.sin(a) * ry * d); } c.strokeStyle = col; c.lineWidth = l; c.stroke(); } c.restore(); };
  const CHOCS = [[t.c1, 10], [t.a1, 12], [t.r2, 12], [t.c2, 10], [t.a2, 12], [t.r3, 14], [t.c3, 10], [t.a3, 26], [t.menti, 18], [t.serpent, 22], [t.menteur, 26], [t.carton, 14], [NO[1], 10]];
  V.film('salon', { images: N, appel: A, prises: f => { const p = pres(f); return [[p ? p[2] : PR, n(f)]]; },
    dessine: (c, f) => {
      const [sx, sy] = CHOCS.reduce((a, [q, k]) => { const s = V.sec(f, q, k, 13); return [a[0] + s[0], a[1] + s[1]]; }, [0, 0]); c.save(); c.translate(sx, sy); const k = n(f);
      const p = pres(f);
      if (p) { V.jeu(c, p[2], k, -28, -50, 1136, 2020, { z: lerp(1.28, 1, E.out4(seg(f, p[0], p[0] + 9))) });
        if (f >= t.serpent) { c.fillStyle = 'rgba(13,11,16,.2)'; c.fillRect(-60, -60, 1200, 2040); if (f < t.menteur) { V.bandeau(c, L('YOU', 'TOI'), L(486, 486), 580, 62, f, t.serpent + 8, { rot: -0.05 }); V.bandeau(c, L('SNAKE', 'SERPENT'), L(770, 790), 584, 62, f, t.serpent + 16, { rot: 0.04, fond: C.YELLOW }); } else cercle(c, 577, 1014, 186, 268, f, t.menteur + 6); } } // qui a voté quoi : le bocal, ta carte et celle du Serpent
      else { const d = [t.r2, t.r3, t.c1, t.c2, t.c3, t.a3].reduce((a, q) => f >= q && f < q + 10 ? lerp(q === t.a3 ? 1.25 : 1.12, 1, E.out4(seg(f, q, q + 9))) : a, 1); salon(c, k, d); if (f >= t.menti) cercle(c, ...point(960, 478), 212 * K, 36 * K, f, t.menti); }
      c.restore();
      const m = (s, a, b, y, ta, o) => { if (f >= a && f < b) V.mots(c, s, 540, y, ta, f, a, Object.assign({ large: 960 }, o)); }, dit = (s, a, b, y, ta, o) => { if (f >= a && f < b) V.bandeau(c, s, 540, y, ta, f, a, Object.assign({ rot: -0.014, large: 980 }, o)); };
      // manche 1
      if (f < t.n1) { V.bandeau(c, L('WHAT CHANGED?', 'QU’EST-CE QUI A CHANGÉ ?'), 540, 1120, L(124, 96), f, null, { rot: -0.014, large: 980 }); m(f < 60 ? L('LOOK CLOSELY.', 'REGARDE BIEN.') : L('MEMORIZE *EVERYTHING.*', 'RETIENS *TOUT.*'), f < 60 ? 0 : 60, f < 60 ? 60 : t.n1, 1290, 96); }
      m(L('WHAT CHANGED?', 'QU’EST-CE QUI A CHANGÉ ?'), t.c1 + 4, t.a1, 1150, L(124, 100)); m(L('*EASY.*', '*FACILE.*'), t.a1 + 14, t.r2, 1400, 170);
      // manche 2
      dit(L('ROUND 2', 'MANCHE 2'), t.r2 + 2, t.n2, 1150, 124); m(L('WHAT CHANGED?', 'QU’EST-CE QUI A CHANGÉ ?'), t.c2 + 4, t.a2, 1210, L(124, 100)); m(L('*THE CAT’S PAW.*', '*LA PATTE DU CHAT.*'), t.a2 + 12, t.r3, 1560, 120);
      // manche 3
      dit(L('LAST ROUND', 'DERNIÈRE MANCHE'), t.r3 + 2, t.n3, 1130, 118, { fond: C.RED, col: C.CREAM }); m(L('WHAT CHANGED?', 'QU’EST-CE QUI A CHANGÉ ?'), t.c3 + 4, t.c3 + 44, 1080, L(124, 100)); m(L('*THE FISH!*', '*LE POISSON !*'), t.c3 + 46, t.c3 + 84, 960, 160); m(L('THE SNAKE SAW IT TOO.', 'LE SERPENT L’A VU AUSSI.'), t.c3 + 86, t.a3, 980, 108); // au-dessus des deux cartes qui votent
      for (const [a, b] of [[t.c1, t.a1], [t.c2, t.a2], [t.c3, t.a3 - 6]]) if (f >= a + 6 && f < b - 4) { const u = 1 - seg(f, a + 6, b - 4), s = Math.max(1, Math.ceil(u * 3)); V.minuteur(c, 540, 1420, 78, u, s); }
      m(L('_NOPE._', '_RATÉ._'), t.a3 + 6, t.menti, 930, 230); m(L('THE GAME *LIED* TO YOU.', 'LE JEU T’A *MENTI.*'), t.menti + 10, t.serpent, 930, L(112, 124));
      m(L('SO WHY DID THE *SNAKE*', 'ALORS POURQUOI LE *SERPENT*'), t.serpent + 4, t.menteur, 260, L(112, 100)); m(L('SEE IT TOO?', 'L’A VU AUSSI ?'), t.serpent + 30, t.menteur, 400, 124); m(L('_LIAR._', '_MENTEUR._'), t.menteur + 4, t.carton, 420, L(260, 210));
      if (f >= t.carton) { c.fillStyle = 'rgba(13,11,16,' + 0.5 * E.out4(seg(f, t.carton, t.carton + 9)) + ')'; c.fillRect(0, 0, 1080, 1920); V.souhait(c, f, A, { y: 300, b: 1480, sy: 1270, souris: 0 }); if (f >= NO[0] && f < NO[1]) V.noirPlein(c, 1); }
      V.grain(c, 0.28);
    },
    sons: () => { const s = []; const sn = (f, nom, g, pano, demi, d, o) => s.push([Math.round(f), nom, g || 0, pano || 0, demi || 0, d || 0, o || {}]);
      sn(0, 'choc', 3, 0, 0, 1.2, { taille: 0.7 }); sn(0, 'tampon', 0, 0, 0); sn(1, 'cymbale', -7, 0, 0, 1.4); sn(30, 'tic', -4, -0.2, 2); sn(45, 'tic', -4, 0.2, 5); sn(60, 'pop', -5, 0, 2); [[t.r2, 0], [t.r3, -3]].forEach(([f, d]) => { sn(f, 'choc', -1, 0, d, 0.9, { taille: 0.55 }); sn(f + 2, 'tampon', -3, 0, d); });
      for (const [a, b] of [[t.c1, t.a1], [t.c2, t.a2], [t.c3, t.a3 - 6]]) for (let i = 0; i < 3; i++) sn(lerp(a + 6, b - 4, i / 3), 'tic', -3, 0, i * 2);
      sn(t.a1 + 4, 'glisse', -6, 0, 3, 0.2); sn(t.a2 + 4, 'glisse', -6, -0.3, 1, 0.2); sn(t.c3 + 46, 'pop', -1, 0.3, 3); sn(t.a3 - 34, 'aspire', -3, 0, 0, 0.55); sn(t.a3 + 1, 'choc', 4, 0, -5, 1.8, { taille: 1, baisse: 5 }); sn(t.a3 + 6, 'tampon', 1, 0, -4, 0, { rouge: 1 });
      sn(t.menti, 'choc', 1, 0, -3, 1.2, { taille: 0.7 }); sn(t.serpent, 'choc', 2, 0, -4, 1.4, { taille: 0.8 }); sn(t.menteur, 'choc', 5, 0, -7, 2, { taille: 1, baisse: 5 }); sn(t.menteur, 'braam', -1, 0, -2, 1.4); sn(NO[0], 'jeu:mini_noir', 4); sn(NO[1], 'choc', -3, 0, 2, 0.7, { taille: 0.4 }); return s; },
    jeu: () => M.filter((q, i) => i % 4 !== 0).map(q => { const i = M.indexOf(q), fin = (M[i + 1] || [t.menti])[0]; return [PR, q[0], q[1] - (i % 4 === 2 ? 1 : 0), q[1] + fin - q[0], 1, { foire_juste: i === 11 ? null : 0 }, 2]; }),
    musique: () => [['jeu:hotel', 0.63, 0, 64, 0, 0.0, 0.3], ['jeu:hotel', 0.63 + 64 / 60, 64, t.a3 - 4, -3, 0.3, 0.05], ['jeu:hotel', 0.63 + 28 * B / 60, t.carton, N, -4, 0.02, 0.3]] });
})();
