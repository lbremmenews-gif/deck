// Short « tu es un cactus » : une partie de la Zone 51 comme un appel entre amis. Quatre webcams en haut, le vrai jeu en dessous, et le Crapaud qui « oublie » de crier stop.
// La règle s'entend : la musique joue quand la lumière est éteinte ; dès qu'elle s'allume, plus rien, un grillon.
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, H = TR.H, L = V.L, INK = C.INK, { clamp, lerp, seg, hash, TAU, mixc } = CN;
  const T = (window.VOIX || {})['26-appel'] || {}, d = id => (T[id] || { d: 40 }).d;
  // les prises aux jumelles : à quelle image on y entre (les voix françaises sont plus courtes)
  const RAT0 = L(4, 40), CRA0 = L(4, 30);
  const S = V.suite('26-appel', [
    ['@debut', 0, { d: 34 }], ['bouge', 7], ['cac1', 5], ['cac2', 4], ['cac3', 5],
    ['@noir', 14, { d: 8 }], ['eteint', 0], ['go', 3], ['stop1', L(22, 14)], ['atchi1', 12], ['atchi2', 10], ['@calme', 2, { d: 24 }], ['atchoum', 0], ['@vu', 1, { d: 34 }], ['pas', 0],
    ['@deux', 10, { d: 8 }], ['amoi', 0], ['jum', 4], ['stop2', 150 - RAT0 - 8 - d('amoi') - 4 - d('jum')], ['ha', 66 - d('stop2')], ['fort', 2],
    ['@trois', 7, { d: 7 }], ['amoi2', 0], ['bon1', 7], ['avance', L(12, 9)], ['bon2', 172 - CRA0 - 7 - d('amoi2') - 7 - d('bon1') - L(12, 9) - d('avance')], ['quoi', 268 - 172 - d('bon2')], ['dit', 2],
    ['@gene', 5, { d: 46 }], ['oups1', 0],
    ['@quatre', 12, { d: 5 }], ['bon3', 0], ['aah', 61 - 5 - d('bon3')], ['oups2', 6],
    ['@cinq', 9, { d: 22 }], ['ici', 0], ['toi', 6], ['tresbon', 6],
    ['@six', 10, { d: 14 }], ['ok', 0], ['traitre', 4], ['@doute', 0, { d: 30 }], ['rat1', 0], ['rat2', 4], ['rat3', 4], ['quoi2', 9]
  ]), t = S.t, fin = S.fin, mot = (id, i) => V.mot(S, id, i);
  const FIN = S.N + 5, A = V.appel(FIN + 6, [['11a', 52], ['11b', 26, { clic: 1 }]], { reste: 46, bt: FIN + 24, sans: { souris: 1 } }), NUIT0 = A.clic - 17, NUIT1 = A.clic + 9, N = A.N;
  if (window.TEMPS) console.log('LOG appel ' + Object.entries(t).map(([k, v]) => k + ' ' + (v / 60).toFixed(2)).join('  ') + '  FIN ' + (FIN / 60).toFixed(2) + '  N ' + (N / 60).toFixed(2));

  // ================================================================ le vrai jeu : les plans, dans la fenêtre du bas
  const Y0 = 420, P = [
    [0, 'y_cactus', 0], [t.cac1 - 3, 'y_cactus', 150], [t.cac2 - 3, 'y_cactus', 260], [t.cac3 - 3, 'y_cactus', 370],
    [t.noir, 'y_court', 0], [t.stop1 - 4, 'y_atchi', 160], [t.atchi1 - 8, 'y_atchi', 226], [t.atchi2 - 2, 'y_atchi', 286], [t.calme, 'y_atchi', 346], [t.vu, 'y_atchi', 382], [t.deux, 'y_rat', RAT0], [t.ha - 3, 'y_rat', 300], [t.trois, 'y_crapaud', CRA0], [t.quatre, 'y_encore', 4],
    [t.cinq, 'y_arrive', 4], [t.toi - 2, 'y_arrive', 92], [mot('toi', 1) - 1, 'y_arrive', 202], [t.tresbon - 3, 'y_arrive', 322], [t.six, null]
  ];
  // la lumière : [image, allumée ou non]
  const lumR = t.deux + 198 - RAT0, lumC = t.trois + 236 - CRA0, LUM = [[0, 0], [34, 1], [t.noir + 4, 0], [t.stop1 + 26, 1], [t.deux, 0], [lumR, 1], [t.trois, 0], [lumC, 1], [t.quatre, 0], [t.quatre + 56, 1], [t.cinq, 0], [t.cinq + 36, 1], [t.six, 0], [FIN, 1], [NUIT0, 0], [NUIT1, 1], [N - 7, 0]];
  const lum = f => { let r = LUM[0]; for (const q of LUM) if (f >= q[0]) r = q; return r; };
  // ce que fait chacun : il court, il est cactus, on l'a repéré, il est arrivé
  // la bouche : le bec du Hibou et la mâchoire du Crapaud se posent devant leur tête
  const parle = (n, b, so) => n === 'hibou' ? { devant: V.bec(b) } : n === 'crapaud' ? { devant: V.machoire(b, so) } : {};
  const COURT = 'court', CAC = 'cactus', VU = 'vu', SAUF = 'sauf', vus = t.trois + 257 - CRA0, seme = t.trois + 206 - CRA0, tous = (f, e) => V.ORD.map(n => [n, f, e]);
  const FAIT = [...tous(0, COURT), ...tous(28, CAC), ...tous(t.noir + 7, COURT), ['rat', t.stop1 + 1, CAC], ['crapaud', t.stop1 + 2, CAC], ['serpent', t.stop1, CAC], ['hibou', t.stop1 + 3, CAC], ['hibou', t.vu, VU],
    ...tous(t.deux, COURT), ['rat', t.stop2 + 2, CAC], ['crapaud', t.stop2 + 5, CAC], ['hibou', t.stop2 + 7, CAC], ['serpent', t.stop2 + 4, CAC],
    ...tous(t.trois, COURT), ['crapaud', seme, CAC], ['rat', vus, VU], ['hibou', vus, VU], ['serpent', vus, VU],
    ...tous(t.quatre, COURT), ['crapaud', t.quatre, CAC], ['rat', t.quatre + 78, VU], ['hibou', t.quatre + 78, VU], ['serpent', t.quatre + 78, VU],
    ...tous(t.cinq, CAC), ['crapaud', t.cinq, COURT], ['crapaud', t.cinq + 21, SAUF]];
  const fait = (n, f) => { let r = [n, 0, COURT], av = r; for (const q of FAIT) if (q[0] === n && f >= q[1]) { av = r; r = q; } return [r[2], r[1], av[2]]; };
  // une coupe : tout repart sans transition
  const COUPES = [t.vu, t.deux, t.trois, t.quatre, t.cinq], coupe = f0 => COUPES.includes(f0);
  const pousse = (n, f) => { const [e, f0, av] = fait(n, f); return e === CAC ? coupe(f0) ? 1 : seg(f, f0, f0 + 9) : av === CAC && !coupe(f0) ? 1 - seg(f, f0, f0 + 5) : 0; };

  // ================================================================ les webcams : celui qui parle prend de la place
  const poids = (n, f) => 1 + 0.95 * S.P.reduce((m, r) => r.qui !== n ? m : Math.max(m, E.io2(seg(f, r.f0 - 6, r.f0 + 2)) * (1 - E.io2(seg(f, r.f1 + 3, r.f1 + 13)))), 0);
  const JAUNE = ['#f6dc8c', '#dda83c'], ROUGE = ['#ff5a3c', '#8d1f1a'], VERT = ['#8fe3b0', '#2f8a5c'], NUIT = '#1d1540', nuit = (n, k) => TR.COUL[n].map(q => mixc(q, NUIT, k));
  // la mine de chacun : [image, pose]
  const peur = { pupille: 0.5, lourd: 0, sourire: 0, ly: 0 }, calme = { pupille: 1, lourd: 0.12, sourire: 0.4, lx: 0, ly: 0, mechant: 0 }, droit = { pupille: 0.75, lourd: 0, lx: 0, ly: 0, sourire: 0 }, course = (x, s) => ({ pupille: 0.8, lourd: 0, lx: x, ly: 0.1, sourire: s === undefined ? 0.8 : s, d: 4 });
  const J3 = t.trois, alerte = J3 + 170 - CRA0;
  const K = {
    rat: [[0, course(0.6)], [28, droit], [t.cac1, { lx: 0.7 }], [t.cac3, { lx: 0.5, ly: 0.4 }], [t.noir + 7, course(0.4)], [t.stop1, peur], [t.atchi1 + 6, { lx: 0.9 }], [t.atchi2 + 8, { pupille: 0.36, d: 3 }], [t.vu + 8, { pupille: 0.75 }], [t.deux, course(0.3)], [t.jum, { lx: 0.2, ly: -0.5, lourd: 0.1 }], [t.deux + 132 - RAT0, { pupille: 0.45, lourd: 0, d: 3 }], [t.stop2 + 44, droit], [t.ha, { lx: 0.6, sourire: 0.8 }], [J3, course(0.5, 0.9)], [J3 + 90, { lx: -0.5 }], [J3 + 140, { lx: 0.8 }], [lumC, peur], [t.dit, { lx: 0.7, lourd: 0.35 }], [t.quatre, course(0.6)], [t.quatre + 57, peur], [t.cinq, Object.assign({}, droit, { lourd: 0.4 })], [t.toi, { lx: 0.8 }]],
    crapaud: [[0, course(0.4)], [28, droit], [t.cac1, { lx: 0.8, lourd: 0.2 }], [t.cac3 - 4, { lx: 0, lourd: 0.3 }], [t.noir + 7, course(0.3)], [t.stop1, droit], [t.atchi1 + 10, { lx: 0.85 }], [t.atchi2 + 12, { pupille: 0.42, d: 3 }], [t.vu + 8, { pupille: 0.9, lourd: 0.35 }], [t.deux, course(-0.4, 0.5)], [t.stop2, droit], [t.ha, { lx: 0.7 }], [J3, course(0, 0.6)], [t.bon1 - 2, { lx: 0.7, ly: 0, lourd: 0.3 }], [t.avance, { lx: -0.7, lourd: 0.35 }], [alerte + 2, { lx: 0, ly: -0.9, pupille: 0.5, lourd: 0, d: 3 }], [alerte + 20, { ly: 0, lx: 0.85, pupille: 0.9, lourd: 0.45, sourire: 1.05, d: 5 }], [seme + 2, { lx: 0, lourd: 0.5 }], [lumC, { lx: 0.8, lourd: 0.3, sourire: 0.2 }], [t.dit, { lx: 0.9 }], [t.dit + 40, { lx: -0.9, ly: -0.5 }], [t.quatre, { lx: 0.6, ly: 0, lourd: 0.45, sourire: 1 }], [t.quatre + 57, { lx: 0, lourd: 0.2 }], [t.cinq, course(0.5, 1)], [t.cinq + 21, { lourd: 0.2, sourire: 1.1, lx: 0 }], [t.toi, { lx: 0.8 }], [t.tresbon, { lx: 0, lourd: 0.4, sourire: 1.1 }]],
    hibou: [[0, course(-0.3)], [28, droit], [t.cac1, { lx: 0.7 }], [t.cac3, { lx: -0.8 }], [t.noir + 7, course(-0.3)], [t.stop1 + 3, droit], [t.atchi1 - 6, { lx: 0, ly: -0.5, lourd: 0.34, pupille: 0.6, d: 5 }], [t.atchi2 - 2, { ly: -0.95, lourd: 0.62, pupille: 0.5, d: 14 }], [t.calme + 3, { ly: 0, lourd: 0, pupille: 1, sourire: 0.8, d: 5 }], [t.vu, peur], [t.deux, course(-0.6, 0.3)], [t.stop2 + 4, droit], [t.ha - 4, { lourd: 0.1, sourire: 1 }], [J3, course(-0.4)], [J3 + 100, { lx: -0.8 }], [lumC, peur], [t.dit, { lx: -0.8, lourd: 0, mechant: 0.6 }], [t.quatre, course(-0.4)], [t.quatre + 57, peur], [t.cinq, Object.assign({}, droit, { lourd: 0.4, mechant: 0 })], [t.toi, { lx: -0.7 }]],
    serpent: [[0, course(-0.4)], [28, droit], [t.cac2, { lx: -0.8 }], [t.cac3, { lx: -0.9, ly: 0 }], [t.noir + 7, course(-0.3)], [t.stop1 - 3, { lx: 0, lourd: 0, pupille: 0.6 }], [t.atchi1 + 8, { lx: -0.9 }], [t.atchi2 + 10, { pupille: 0.4, d: 3 }], [t.vu + 8, { lx: -0.9, lourd: 0.4, pupille: 0.8 }], [t.deux, course(-0.3)], [t.stop2 + 2, droit], [t.ha, { lx: -0.7 }], [J3, course(-0.4)], [J3 + 60, { lx: -0.8 }], [lumC, peur], [t.dit, { lx: -0.9, lourd: 0.3 }], [t.quatre, course(-0.4)], [t.quatre + 57, peur], [t.cinq, Object.assign({}, droit, { lourd: 0.35 })], [t.toi, { lx: -0.9, lourd: 0.4 }]]
  };
  // les jumelles, dans le repère du héros : le Rat de profil, le Crapaud de face (o.bas : posées sous les yeux)
  const verre = (c, x, y, r) => { c.beginPath(); c.arc(x, y, r, 0, TAU); c.fillStyle = '#2b2833'; c.fill(); c.strokeStyle = INK; c.lineWidth = 22; c.stroke(); c.beginPath(); c.arc(x, y, r * 0.74, 0, TAU); c.fillStyle = '#6f4bb0'; c.fill(); c.lineWidth = 12; c.stroke(); c.save(); c.clip(); c.fillStyle = 'rgba(255,246,223,.75)'; c.beginPath(); c.moveTo(x - r * 0.7, y + r * 0.1); c.lineTo(x + r * 0.1, y - r * 0.8); c.lineTo(x + r * 0.42, y - r * 0.6); c.lineTo(x - r * 0.42, y + r * 0.42); c.closePath(); c.fill(); c.restore(); };
  const jumelles = { rat: c => { c.save(); c.translate(116, -104); c.rotate(-0.12); H.forme(c, [[-70, -84, 1], [60, -96, 1], [230, -120, 1], [240, 116, 1], [60, 92, 1], [-70, 80, 1]], '#3d3847', 20, () => { c.fillStyle = 'rgba(255,246,223,.18)'; c.fillRect(-80, -84, 340, 40); }); H.forme(c, [[222, -140, 1], [292, -140, 1], [292, 136, 1], [222, 136, 1]], C.YELLOW, 18); H.forme(c, [[-92, -96, 1], [-44, -96, 1], [-44, 92, 1], [-92, 92, 1]], '#2b2833', 18); c.restore(); }, crapaud: (c, b) => { c.save(); c.translate(0, lerp(-262, 236, b)); H.forme(c, [[-150, -60, 1], [150, -60, 1], [150, 60, 1], [-150, 60, 1]], '#3d3847', 20); [-292, 292].forEach(x => verre(c, x * 0.94, 0, 190)); c.restore(); } };
  const tient = (n, f) => n === 'rat' && f >= t.jum - 6 && f < t.stop2 + 2 ? 0 : n === 'crapaud' && f >= t.amoi2 - 4 && f < seme + 4 ? E.io2(seg(f, t.bon1 - 10, t.bon1 - 2)) - E.io2(seg(f, alerte + 200, alerte + 201)) : -1;
  const cadre = (c, n, f, x, y, w, h, o) => {
    o = o || {}; const [e, f0] = fait(n, f), l = lum(f)[1], b = V.bouche(S, n, f), pa = clamp((poids(n, f) - 1) / 0.95, 0, 1), u = pousse(n, f), cours = e === COURT || e === SAUF && f < f0 + 14, vu = e === VU, choc = vu ? TR.choc(f - f0, 18) : 0, [sx, sy] = vu ? V.sec(f, f0, 14, 16) : [0, 0], i = V.ORD.indexOf(n), bat = cours ? Math.abs(Math.sin(f * 0.3 + i * 0.9)) : 0, m = V.mime(K[n], f), jb = tient(n, f), bas = n === 'serpent' ? 0.13 * h * u : 0; // son chapeau tient dans le cadre
    const cl = !vu && (f + i * 61) % (170 + 31 * i) < 5 && f > 40 ? { cligne: 1 } : {}, z = 1 + 0.16 * choc;
    V.cam(c, n, x + sx, y + sy, w, h, Object.assign({ t: f, parle: pa, bouche: b, tn: lerp(28, 40, pa), fond: vu ? ROUGE : e === SAUF ? VERT : l ? JAUNE : nuit(n, 0.34), dy: bas - 30 * bat * (h / 420), dx: 0, rot: cours ? 0.05 * Math.sin(f * 0.3 + i) : 0, z, h: cours ? 0.8 * Math.sin(f * 0.6 + i) : 0.18 * Math.sin(f * 0.13 + i) }, m, parle(n, b, m.sourire), cl, vu ? { pupille: 0.42, lourd: 0, bouche: Math.max(b, 0.55 * (1 - seg(f, f0 + 22, f0 + 34))) } : {}, o, { surimp: g => {
      const [X, Y, k] = V.ancre(n, x + sx, y + sy, w, h, z); if (jb >= 0) { g.save(); g.translate(X, Y - 30 * bat * (h / 420)); g.scale(k, k); jumelles[n](g, jb); g.restore(); }
      if (u > 0) V.cactusEn(g, n, X, Y + bas, k, u, { bouche: b, coiffe: 1 }); if (!l && !vu && e !== SAUF) { g.fillStyle = 'rgba(24,12,60,.2)'; g.fillRect(x, y, w, h); }
    } }));
  };
  const bande = (c, f) => { const W = V.ORD.map(n => poids(n, f)), tot = W.reduce((a, b) => a + b, 0); let x = 0; V.ORD.forEach((n, i) => { const w = 1080 * W[i] / tot; cadre(c, n, f, x, 0, w, Y0); x += w; }); c.fillStyle = INK; c.fillRect(0, Y0 - 9, 1080, 18); };

  // ================================================================ en plein écran : la tête d'un seul
  const rayons = (c, col, f, y, v) => D.rayons(c, 540, y, 16, col[0], col[1], 0.1 + f * (v === undefined ? 0.004 : v), 2400);
  // un coup de poing dans l'image à chaque repère : la tête avance d'un cran
  const cran = (f, R) => { let z = R[0][1], a = z, f0 = -99; for (const q of R) if (f >= q[0]) { a = z; z = q[1]; f0 = q[0]; } return lerp(a, z, E.out4(seg(f, f0, f0 + 5))) * (1 + 0.05 * TR.choc(f - f0, 10)); };
  // le héros en cactus, tout l'écran pour lui. (x, y) : où tombe le milieu de ses yeux
  const MILIEU = { rat: [116, -100], crapaud: [0, -266], hibou: [0, -46], serpent: [146, -34] };
  const gros = (c, n, f, k, o) => { const [mx, my] = MILIEU[n], x = (o.x === undefined ? 540 : o.x) - mx * k, y = (o.y || 860) - my * k, b = Math.max(o.bec || 0, V.bouche(S, n, f)); if (o.cactus === 0) { V.tete(c, n, x, y, k, f, b, Object.assign({ souffle: 0 }, parle(n, b, o.pose.sourire), o.pose)); return; } c.save(); c.beginPath(); (n === 'crapaud' ? [-292, 292] : n === 'hibou' ? [-172, 172] : [mx]).forEach(q => { c.moveTo(x + (q + 170) * k, y + my * k); c.arc(x + q * k, y + my * k, 170 * k, 0, TAU); }); if (n === 'hibou' || n === 'rat') c.rect(x - 900 * k, y - 1300 * k, 1800 * k, 1200 * k); c.clip(); // on ne garde du héros que les yeux, et la coiffe qui dépasse
    V.tete(c, n, x, y, k, f, 0, Object.assign({ souffle: 0 }, o.pose)); c.restore(); V.cactusEn(c, n, x, y, k, 1, { net: 1.5, bouche: b, sourire: o.sourire, fache: o.fache, coiffe: 1 }); };
  const secoue = (c, f, L2, fn) => { const [sx, sy] = L2.map(q => V.sec(f, q[0], q[1], q[2] || 14)).reduce((a, b) => [a[0] + b[0], a[1] + b[1]], [0, 0]); c.save(); c.translate(sx, sy); fn(); c.restore(); };
  const postillons = (c, f, f0, x, y) => { const e = f - f0; if (e < 0 || e > 34) return; for (let i = 0; i < 34; i++) { const a = -0.25 + 3.64 * hash(i, 1, 3), v = 14 + 36 * hash(i, 2, 3), X = x + Math.cos(a) * v * e * 0.8, Y = y + Math.sin(a) * v * e * 0.55 + 0.35 * e * e, r = (9 + 21 * hash(i, 3, 3)) * (0.6 + e / 26) * (1 - seg(e, 24, 34)); c.beginPath(); c.arc(X, Y, r, 0, TAU); c.fillStyle = '#cfeaf6'; c.fill(); c.strokeStyle = INK; c.lineWidth = 6; c.stroke(); } };
  const LE = mot('cac3', 1) - 1, CACT = mot('cac3', 2) - 1, SNEE = mot('pas', 2) - 1, TCH = mot('atchoum', 1) - 1, GENE = t.gene - 2, TB = mot('tresbon', 1) - 1, TC = mot('tresbon', 2) - 1, OUP2 = t.oups2 - 5;
  const PLEIN = [
    // « je suis LE cactus » : très près, très sérieux
    [LE, t.noir, (c, f) => { rayons(c, JAUNE, f, 860); gros(c, 'crapaud', f, cran(f, [[LE, 1.0], [CACT, 1.3]]), { y: 820, pose: { lx: 0, ly: 0, lourd: 0.34, pupille: 0.8 } }); }],
    // l'éternuement : il se retient, il se retient, et le costume s'envole
    [t.atchoum - 2, t.vu, (c, f) => secoue(c, f, [[TCH, 40, 26]], () => { const e = f - TCH, o = e >= 0, y = o ? 800 : 800 - 60 * E.out2(seg(f, t.atchoum - 2, TCH - 3)); rayons(c, o ? ROUGE : JAUNE, f, 860, o ? 0.02 : 0.004);
      if (!o) { gros(c, 'hibou', f, 1.02 + 0.05 * seg(f, t.atchoum - 2, TCH), { y, pose: { lx: 0, ly: -0.95, lourd: 0.72, pupille: 0.5 } }); return; }
      gros(c, 'hibou', f, cran(f, [[t.atchoum - 2, 1.05], [TCH, 1.4]]), { cactus: 0, y: y + 60 * E.out4(seg(e, 0, 4)), bec: Math.max(0.35, 1 - e / 40), pose: { lx: 0, ly: 0.2, lourd: 0, cligne: e < 26 ? 1 : 0, pupille: 0.5, h: Math.sin(f * 0.9), tete: 0.04 * Math.sin(f * 1.1) * (1 - seg(e, 0, 24)) } });
      const k = 1.25, my = MILIEU.hibou[1]; if (e < 18) { const X = 540 + 12 * e, Y = y - my * k - 120 * e - 3 * e * e, rot = 0.034 * e; V.cactusEn(c, 'hibou', X, Y, k, 1, { net: 1.5, rot }); c.save(); c.translate(X, Y); c.rotate(rot); c.scale(k, k); c.fillStyle = INK; c.fillRect(-365, 1326, 730, 30); c.restore(); } postillons(c, f, TCH, 540, 1040); })],
    // « un cactus, ça n'éternue pas »
    [t.pas - 3, t.deux, (c, f) => secoue(c, f, [[SNEE, 34, 26]], () => { const r = f >= SNEE; rayons(c, r ? ROUGE : JAUNE, f, 860, r ? 0.02 : 0.004); gros(c, 'serpent', f, cran(f, [[t.pas - 3, 1.12], [SNEE, 1.42]]), { y: 800, fache: 1, pose: { lx: 0, ly: 0, lourd: r ? 0.12 : 0.3, pupille: r ? 0.45 : 0.8 } }); })],
    // « on est trop forts ! » : le Hibou, juste avant la catastrophe
    [t.fort - 1, t.trois, (c, f) => { rayons(c, JAUNE, f, 860, 0.012); gros(c, 'hibou', f, cran(f, [[t.fort - 1, 1.08], [mot('fort', 1) - 1, 1.36]]), { y: 850, pose: { lx: 0, ly: -0.1, lourd: 0, pupille: 1.05 } }); }],
    // le Crapaud ne dit rien. On le regarde. Il regarde ailleurs.
    [GENE, t.quatre, (c, f) => { rayons(c, JAUNE, 0, 860, 0); const e = f - GENE, q = clamp((e - 13) / 5, 0, 1), r = clamp((e - 31) / 5, 0, 1); gros(c, 'crapaud', f, 1.0, { y: 820, sourire: f >= fin.oups1 ? 1 : 0, pose: { lx: lerp(0, -0.95, E.io3(q)) + 1.9 * E.io3(r), ly: 0, lourd: 0.12, pupille: 0.8, cligne: e > 23 && e < 28 || Math.abs(f - fin.oups1 - 3) < 2 ? 1 : 0 } }); }],
    // la deuxième fois, il ne fait même plus semblant
    [OUP2, t.cinq, (c, f) => { rayons(c, JAUNE, 0, 860, 0); gros(c, 'crapaud', f, 1.3, { y: 820, sourire: 1, pose: { lx: 0, ly: 0, lourd: 0.42, pupille: 0.9 } }); }],
    [TB, t.six, (c, f) => { const r = f >= TC; rayons(c, VERT, f, 860, 0.012); gros(c, 'crapaud', f, cran(f, [[TB, 0.94], [TC, 1.24]]), { cactus: 0, y: 800, pose: { lx: 0, ly: 0, lourd: 0.42, pupille: 0.9, sourire: 1.1 } }); }]
  ];
  const plein = f => PLEIN.find(q => f >= q[0] && f < q[1]);

  // ================================================================ qui est le traître ? les quatre en grand, lumière éteinte
  const HG = 830, HB = 1090, A1 = mot('rat1', 0) - 1, A2 = mot('rat2', 1) - 1, A3 = mot('rat3', 1) - 1, QUOI = t.quoi2 - 3, ACC = [[A1, 150, 250, -0.2], [A2, 392, 196, 0.13], [A3, 270, 700, -0.07]];
  const COINS = { rat: [0, 0, HG], crapaud: [540, 0, HG], hibou: [0, HG, HB], serpent: [540, HG, HB] };
  const RG = {
    rat: [[t.six, { lx: 0.8, ly: 0, lourd: 0.4, sourire: 0, pupille: 0.9 }], [t.traitre + 30, { lx: 0.1, ly: 0.8 }], [t.doute + 8, { lx: 0.9, ly: 0, d: 4 }], [A1 + 2, { lx: 0.9, ly: 0, pupille: 0.6, lourd: 0, d: 3 }], [A2, { lx: 0, ly: 0.8, pupille: 0.45, d: 3 }], [A3, { lx: 0.7, ly: 0.7, pupille: 0.36, d: 3 }]],
    crapaud: [[t.six, { lx: -0.8, ly: 0, lourd: 0.4, sourire: 0.2 }], [t.traitre + 40, { lx: 0, ly: 0.7 }], [t.doute + 2, { lx: 0, ly: -0.6, lourd: 0.1, d: 4 }], [t.doute + 16, { lx: -0.9, ly: 0, lourd: 0.4, d: 4 }], [fin.rat1 + 6, { lx: 0, ly: 0, sourire: 1.1, lourd: 0.45 }], [A3, { lx: -0.9, sourire: 0.6 }]],
    hibou: [[t.six, { lx: 0.8, ly: 0, lourd: 0.4, sourire: 0 }], [t.traitre + 20, { lx: 0, ly: -0.8 }], [t.doute + 12, { lx: 0.8, ly: -0.5, d: 4 }], [t.rat2, { lx: -0.1, ly: -0.9 }]],
    serpent: [[t.six, { lx: -0.8, ly: 0, lourd: 0.35, sourire: 0 }], [t.traitre - 2, { lx: 0, ly: 0, lourd: 0.5 }], [t.traitre + 36, { lx: -0.9, ly: 0 }], [t.doute + 18, { lx: 0, ly: -0.9, d: 4 }], [t.rat1 + 10, { lx: -0.8, ly: -0.8 }]]
  };
  const tribunal = (c, f) => {
    const [sx, sy] = [[A1, 14], [A2, 18], [A3, 26]].map(q => V.sec(f, q[0] + 2, q[1], 14)).reduce((a, b) => [a[0] + b[0], a[1] + b[1]], [0, 0]); c.save(); c.translate(sx, sy); const qui = V.parle(S, f);
    V.ORD.slice().sort((a, b) => (a === qui) - (b === qui)).forEach(n => { const [x, y, h] = COINS[n], b = V.bouche(S, n, f), pa = clamp((poids(n, f) - 1) / 0.95, 0, 1), i = V.ORD.indexOf(n), g = 34 * pa, ac = n === 'rat' ? ACC.filter(q => f >= q[0]).length : 0, y1 = Math.max(0, y - g), x1 = x ? x - g : 0; V.cam(c, n, x1, y1, 540 + g, h + (y ? y - y1 : g), Object.assign({ t: f, parle: pa, bouche: b, tn: 44, z: 1.34 + 0.06 * pa, dy: y ? -170 : -20, fond: ac ? [mixc(ROUGE[0], NUIT, 0.36 - 0.12 * ac), mixc(ROUGE[1], NUIT, 0.36 - 0.12 * ac)] : nuit(n, 0.42) }, V.mime(RG[n], f), parle(n, b, V.mime(RG[n], f).sourire), (f + i * 47) % (130 + 23 * i) < 5 ? { cligne: 1 } : {})); });
    ACC.forEach(q => V.tampon(c, L('RAT', 'RAT'), q[1], q[2], 96, f, q[0] + 2, { rot: q[3] })); c.restore();
  };
  // « quoi ?! » : le Rat, couvert de tampons
  const quoi = (c, f) => secoue(c, f, [[QUOI, 30, 24]], () => { rayons(c, ROUGE, f, 860, 0.02); gros(c, 'rat', f, cran(f, [[QUOI, 1.18]]), { cactus: 0, x: 440, y: 800, pose: { lx: 0, ly: 0, lourd: 0, pupille: 0.3, h: Math.sin(f * 0.9), tete: -0.06 } }); [[240, 330, -0.22, 150], [800, 420, 0.16, 170], [250, 1330, 0.1, 150], [850, 1290, -0.12, 130]].forEach((q, i) => V.tampon(c, 'RAT', q[0], q[1], q[3], f, i < 3 ? QUOI - 9 : QUOI + 16, { rot: q[2] })); });

  // ================================================================ la lumière se rallume : quatre cactus, et l'un d'eux a des cornes
  const corneCactus = (g, X, Y, k, r) => { if (r <= 0) return; g.save(); g.translate(X, Y); g.scale(k, k); H.corne(g, -250, -500, -1, r, 1.15); H.corne(g, 250, -500, 1, r, 1.15); g.restore(); };
  const REV = FIN + 30, fini = (c, f) => {
    const l = f < N - 7 && !(f >= NUIT0 && f < NUIT1), r = E.back(seg(f, REV, REV + 12)), qui = 'crapaud'; c.fillStyle = l ? '#c9912f' : '#1d1540'; c.fillRect(0, 0, 1080, 1920); if (l) D.rayons(c, 540, 300, 18, JAUNE[0], JAUNE[1], f * 0.003, 1400);
    V.webcams(c, f, {}, { grille: 1, par: (n, g, i, R) => { const [X, Y0b, k] = V.ancre(n, R[0], R[1], R[2], R[3]), tr = n === qui, ca = f - FIN, bas = n === 'serpent' ? 0.13 * R[3] : 0, Y = Y0b + bas; return Object.assign({ bouche: 0, sourire: 0, lourd: tr ? 0.1 : 0.05, pupille: tr ? 1 : 0.7, lx: tr ? 0 : { rat: 0.8, hibou: 0.7, serpent: -0.8 }[n] * (f % 70 < 40 ? 1 : 0), ly: tr ? 0 : { rat: 0, hibou: -0.8, serpent: -0.8 }[n], demon: tr ? seg(f, REV, REV + 6) : 0, fond: !l ? nuit(n, 0.34) : tr && f >= REV ? ROUGE : JAUNE, cligne: tr && Math.abs(f - A.fin['11b'] - 8) < 3 ? 1 : ca % (60 + 13 * i) > 54 + 13 * i && !tr ? 1 : 0, dy: bas }, { surimp: g2 => { if (tr) corneCactus(g2, X, Y, k, r); V.cactusEn(g2, n, X, Y, k, seg(f, FIN - 3, FIN + 6), { bouche: tr ? 0.42 * V.bouche(A.S, 'crapaud', f) : 0, sourire: tr ? 1.4 * seg(f, REV, REV + 6) : 0, coiffe: tr && f >= REV ? 0 : 1 }); if (!l) { g2.fillStyle = 'rgba(24,12,60,.45)'; g2.fillRect(R[0], R[1], R[2], R[3]); } } }); } });
    V.souhait(c, f, A, { y: 190, pas: 122, b: 508, sy: 1158, sta: 140, bouton: { k: 0.92 }, souris: { a: FIN + 34, route: g => { const u = E.out3(seg(g, FIN + 34, A.t['11a'] - 6)), v = E.io3(seg(g, NUIT0 + 1, A.clic - 3)); return [lerp(lerp(1150, 905, u), 742, v), lerp(lerp(1240, 860, u), 522, v)]; } } });
  };

  // ================================================================ le film
  // les sous-titres : où il y a de la place, plan par plan
  const ySous = f => { if (f >= t.six) return f >= QUOI ? 1560 : HG; if (plein(f)) return 1500; const q = V.plan(P, f); if (q.prise === 'y_rat') return q.n < 300 ? 1040 : 560; if (q.prise === 'y_crapaud') return q.n >= 170 && q.n < 238 ? 1290 : 1040; if (q.prise === 'y_encore') return 790; if (q.prise === 'y_atchi') return q.n >= 226 && q.n < 346 ? 610 : 900; if (q.prise === 'y_cactus') return q.n < 150 ? 960 : 600; if (q.prise === 'y_arrive') return q.n < 90 ? 960 : q.n < 200 ? 980 : q.n < 300 ? 600 : 560; return q.prise === 'y_court' ? 890 : 960; };
  const COUPE = P.map(q => q[0]).concat(PLEIN.map(q => q[0]), PLEIN.map(q => q[1]), [QUOI, FIN, lumC + 2]).sort((a, b) => a - b);
  // l'image où commence le mot affiché ; il ne survit pas à une coupe
  const motDit = f => { let r = null; for (const q of S.P) if (f >= q.f0) r = q; if (!r) return -1; let m0 = r.f0; for (const m of r.mots) if (f >= r.f0 + m[0]) m0 = r.f0 + m[0]; return m0; };
  const coupeAvant = f => { let r = 0; for (const q of COUPE) if (f >= q) r = q; return r; };
  const regle = (c, f) => {
    V.bandeau(c, L('LIGHT ON: YOU’RE A CACTUS', 'ALLUMÉ : TU ES UN CACTUS'), 424, 514, 66, f, 37, { fin: t.cac1 - 3, fond: C.YELLOW, rot: -0.014 });
    V.bandeau(c, L('LIGHT OFF: RUN', 'ÉTEINT : COURS'), 540, 508, 72, f, t.noir + 8, { fin: t.stop1 - 5, fond: '#2a2156', col: C.CREAM, rot: 0.012 });
  };
  const flash = (c, f) => { for (const [f0, on] of LUM) if (on && f >= f0 && f < f0 + 7) { c.fillStyle = 'rgba(255,243,200,' + 0.62 * (1 - (f - f0) / 7) + ')'; c.fillRect(0, 0, 1080, 1920); } };
  const CHOCS = [[34, 12], [t.stop1 + 26, 14], [t.vu, 18], [lumR, 10], [lumC, 16], [vus, 22], [t.quatre + 56, 16], [t.quatre + 78, 18], [t.cinq + 36, 8], [FIN, 20]];
  // ================================================================ le son. Lumière éteinte : la musique. Allumée : rien, le grillon.
  const sons = () => {
    const s = [], sn = (f, nom, g, pano, demi, dur, o) => s.push([Math.round(f), nom, g || 0, pano || 0, demi || 0, dur || 0, o || {}]);
    const PAN = { rat: -0.55, crapaud: -0.2, hibou: 0.2, serpent: 0.55 }, grillon = (f, dur, g) => sn(f, 'grillon', g === undefined ? -7 : g, 0.45, 0, dur || 1.2);
    // la lumière : un gros interrupteur
    LUM.forEach(([f, on], i) => { if (!i || f === t.six) return; if (on) { sn(f, 'jeu:mini_projecteur', 5); sn(f, 'claque', -3, 0, -4); sn(f, 'sourd', -2, 0, -3); } else { sn(f, 'claque', -8, 0, -9); sn(f, 'jeu:mini_projecteur', -5, 0, -7); } });
    // on plante : un coup de frein, quatre cactus qui poussent
    const plante = (f, g) => { sn(f, 'couic', (g || 0) - 6, -0.2, -3); sn(f + 2, 'couic', (g || 0) - 10, 0.3, 1); [0, 2, 4, 6].forEach((k, i) => sn(f + 1 + k, 'pop', (g || 0) - 8, [-0.5, 0.4, -0.2, 0.2][i], i * 2 - 2)); };
    plante(28); grillon(39, 0.6, -10); sn(37, 'glisse', -9, 0, 3, 0.2);
    ['cac1', 'cac2', 'cac3'].forEach((id, i) => { sn(t[id] - 3, 'pop', -4, [0.55, 0.2, -0.2][i], 1 + 2 * i); sn(t[id] - 3, 'claque', -12, 0, i); }); grillon(fin.cac1 - 6, 0.5, -11);
    sn(LE, 'choc', -4); sn(LE, 'sourd', -2, 0, -2); sn(CACT, 'choc', -1, 0, -3); sn(CACT, 'sourd', 0, 0, -5); sn(CACT, 'tinte', -10, 0, 4); grillon(fin.cac3 + 1, 0.25, -8);
    sn(t.noir + 8, 'glisse', -8, 0, 4, 0.2); sn(t.go, 'souffle', -10, 0, 3, 0.4);
    // l'éternuement : le silence, il aspire, tout part
    plante(t.stop1 + 5, -1); grillon(t.stop1 + 40, 0.4, -9); sn(t.atchi1 - 8, 'pop', -8, 0.2, 2); sn(t.atchi2 - 2, 'pop', -6, 0.2, 5); grillon(t.calme + 4, 0.38, -6); sn(TCH, 'aspire', -5, 0, 5, 0.32);
    sn(TCH, 'choc', 0); sn(TCH, 'fracas', -5, 0, 2); sn(TCH, 'souffle', -3, 0, 5, 0.6); sn(TCH, 'jet', -6, 0, 3, 0.5); sn(TCH + 1, 'twang', -3, 0.1, 4); sn(TCH + 2, 'glisse', -6, 0.3, 7, 0.4); for (let i = 0; i < 6; i++) sn(TCH + 9 + i * 3, 'goutte', -9, hash(i, 1, 5) * 1.6 - 0.8, i - 2);
    sn(t.vu, 'braam', -7, 0, 3, 0.8); sn(t.vu, 'tampon', -4, 0.1); sn(t.pas - 3, 'claque', -9); sn(SNEE, 'choc', -1); sn(SNEE, 'sourd', -1, 0, -4);
    // le Rat aux jumelles
    sn(t.jum - 6, 'claque', -9, -0.5, 6); sn(t.jum - 4, 'tic', -5, -0.5, 3); plante(t.stop2 + 6, -1); grillon(lumR + 9, 0.34, -7); sn(t.ha - 3, 'pop', -7, 0, 3); sn(t.fort - 1, 'tampon', -8, 0, 4); sn(mot('fort', 1) - 1, 'tinte', -3, 0, 5); sn(mot('fort', 1) - 1, 'cymbale', -11, 0, 2, 0.7);
    // le Crapaud aux jumelles : il voit, il se tait
    sn(t.bon1 - 11, 'claque', -13, -0.2, 4); sn(t.bon1 - 9, 'tic', -9, -0.2, 1); sn(alerte + 2, 'aspire', -8, 0, -5, 0.3); sn(alerte + 3, 'tension', -8, 0, -3, (lumC - alerte) / 60); [6, 13, 34, 41].forEach((k, i) => sn(alerte + k, 'tambour', i % 2 ? -8 : -5, 0, -9)); sn(alerte + 21, 'coassement', -9, -0.2, -5); sn(seme, 'pop', -4, -0.2, -2); sn(seme + 1, 'couic', -10, -0.2, -5);
    sn(vus, 'braam', -3, 0, 0, 1.1); sn(vus, 'choc', -1); [0, 4, 8].forEach((k, i) => sn(vus + k, 'tampon', -6, [-0.5, 0.2, 0.5][i], i * 2)); sn(t.quoi, 'claque', -9, -0.4); sn(mot('dit', 1) - 1, 'choc', -5); 
    // le silence
    sn(GENE, 'claque', -10); grillon(GENE + 4, 0.4, -4); sn(GENE + 13, 'couic', -12, -0.3, 6); sn(GENE + 25, 'tic', -8, 0, 5); grillon(GENE + 29, 0.3, -5); sn(GENE + 31, 'couic', -12, 0.3, 7);
    // la deuxième fois
    sn(t.aah - 2, 'souffle', -8, 0, 6, 0.3); sn(t.quatre + 78, 'braam', -4, 0, 3, 0.8); sn(t.quatre + 78, 'tampon', -4); sn(OUP2, 'claque', -9); grillon(OUP2 + 2, 0.3, -7); sn(fin.oups2 - 2, 'coassement', -11, 0, -3);
    // il est arrivé
    sn(t.cinq + 21, 'tinte', -5, -0.2, 7); sn(t.ici, 'choeur', -12, 0, 5, 1.1); sn(t.toi - 2, 'claque', -10, 0.4); sn(mot('toi', 1) - 1, 'pop', -4, 0.4); sn(mot('toi', 1) - 1, 'choc', -9); sn(t.tresbon - 3, 'pop', -6, -0.2, -2); sn(TB, 'claque', -7); sn(TC, 'choc', -3); sn(TC, 'sourd', -3, 0, -3); sn(fin.tresbon - 6, 'coassement', -5, 0, -4);
    // le tribunal
    sn(t.six, 'claque', -2, 0, -8); sn(t.six, 'sourd', 0, 0, -6); sn(t.six, 'bourdon', -11, 0, -7, (QUOI - t.six) / 60, { ferme: 1 }); sn(mot('traitre', 1) + 10, 'sourd', -3, 0, -7); for (let i = 0; i < 4; i++) sn(fin.traitre + 2 + i * 8, 'tic', -5, i % 2 ? 0.3 : -0.3, i % 2 ? -3 : 0); [8, 16].forEach((k, i) => sn(t.doute + k, 'regard', -9, i ? -0.3 : 0.4, i * 3));
    [[A1, 0], [A2, 2], [A3, 4]].forEach(([f, k], i) => { sn(f, 'jeu:marteau', 1 + i, 0, k - 2); sn(f, 'tampon', -1 + 0.5 * i, [-0.4, -0.1, -0.3][i], k - 3); }); sn(A3, 'choc', -4);
    sn(QUOI, 'choc', 1); sn(QUOI, 'fracas', -6); sn(QUOI + 16, 'tampon', -3, 0.4, 2);
    // la fin : quatre cactus, deux cornes
    sn(REV, 'coassement', 0, 0.2, -7); sn(REV, 'tampon', -3, 0.2, -4); sn(REV + 2, 'twang', -9, 0.2, -4); grillon(REV + 22, 0.9, -7); grillon(NUIT1 + 12, 0.9, -7); sn(NUIT0 + 1, 'glisse', -4, 0.4, 6, 0.2); return s;
  };
  // les bruits du jeu : ses pas, ses cactus, son alerte, sa sirène ; l'interrupteur et les cris, c'est nous
  const TU = { mini_projecteur: null, mini_cri: null }, bruit = (prise, f, n0, n1, o) => [prise, f, n0, n1, 1, Object.assign({}, TU, { mini_pas: 5, mini_cactus: 6, mini_alerte: 7, mini_sirene: 5, ovni: 5 }, o), 0];
  const jeu = [bruit('y_cactus', 0, 0, 60), bruit('y_court', t.noir, 0, 140), bruit('y_atchi', t.stop1 - 4, 160, 220), bruit('y_atchi', t.vu, 381, 414), bruit('y_rat', t.deux, RAT0, 232), bruit('y_crapaud', t.trois, CRA0, 300, { mini_pas: 1 }), bruit('y_encore', t.quatre, 4, 120), bruit('y_arrive', t.cinq, 4, 60)];
  // la musique repart à chaque fois au début d'une mesure (168 à la noire : une mesure, 1,4286 s), un peu plus loin dans le morceau
  const mes = n => 0.186 + n * 1.42857, B = (n, a, b, g, o) => ['mus:cactus.mp3', mes(n), Math.round(a), Math.round(b), g || 0, 0.004, 0.02, o || {}], COUP = 23.62;
  const musique = () => [B(0, 0, 34, 3), B(1, t.noir + 5, t.stop1 + 26, 5), B(4, t.deux + 1, lumR, 4), B(7, t.trois + 1, alerte + 3, 0.5), B(7 + (alerte + 2 - t.trois) / 85.714, alerte + 3, lumC, 6, { couleur: 'sourd' }), B(12, t.quatre + 1, t.quatre + 56, 5), B(13, t.cinq + 1, t.cinq + 36, 4),
    // la fin du morceau : son dernier coup tombe sur les cornes
    ['mus:cactus.mp3', COUP - (REV + 4 - FIN) / 60, FIN, REV + 40, 4, 0.004, 0.2, {}],
    // le bout de noir où la souris file cliquer
    B(1, NUIT0 + 1, NUIT1, 5)];
  V.film('appel', { images: N, appel: A, prises: f => f >= t.six || plein(f) ? [] : V.prises(P)(f), dessine: (c, f) => {
    c.fillStyle = INK; c.fillRect(0, 0, 1080, 1920); const p = plein(f), [sx, sy] = CHOCS.map(q => V.sec(f, q[0], q[1], 13)).reduce((a, b) => [a[0] + b[0], a[1] + b[1]], [0, 0]);
    c.save(); c.translate(sx, sy); if (f >= FIN) fini(c, f); else if (f >= QUOI) quoi(c, f); else if (f >= t.six) tribunal(c, f); else if (p) p[2](c, f); else { V.fenetre(c, P, f, 0, Y0, 1080, 1500); bande(c, f); regle(c, f); if (f > alerte + 2 && f < lumC) V.rond(c, 540, 1125, 530, 92, E.out2(seg(f, alerte + 3, alerte + 15)), C.YELLOW, 15); } c.restore();
    flash(c, f); if (f < FIN && motDit(f) >= coupeAvant(f) - 1) V.sous(c, f, S, { y: ySous, x: (g, q) => q.id === 'ha' ? 330 : 540, ta: g => g >= QUOI && g < FIN ? 150 : plein(g) ? 132 : g >= t.six ? 118 : 108, tient: 8 }); V.grain(c, 0.42);
  }, S, sons, musique, jeu });
})();
