// 21. « J'ai oublié de cocher UNE case » : le râleur se moque des blocs gris, le développeur en rajoute, puis il trouve la case « Art ». Mise en scène : les blocs sont fabriqués pour la blague.
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, L = V.L, INK = C.INK, { clamp, lerp, seg, kf, hash, TAU, mixc } = CN;
  const B = 3600 / 172.27;                                           // un temps de la musique, en images
  const S = V.suite('21-case', [['pilules', 4], ['okay', 7], ['rude', 4], ['quatre', 9], ['lequel', 5], ['lejeu', 3], ['ange', 6], ['cube', 16], ['ailes', 5], ['yeux', 9], ['fine', 7], ['plus1', 12], ['plus2', 4], ['plus3', 3], ['stop', -8], ['@fige', 0, { d: 34 }], ['attends', 0], ['ca', 14], ['@clic', 14, { d: 10 }], ['@noir', 0, { d: 42 }],
    ['oh', 0], ['mieux', 0, { cale: ['oh', B] }], ['joueurs', 3, { cale: ['oh', B] }], ['cartes', 0, { cale: ['oh', B] }], ['troppp', 0, { cale: ['oh', B] }], ['ami', 12, { cale: ['oh', B] }], ['toujours', 6, { cale: ['oh', B], tient: 26 }], ['beau', 20, { cale: ['oh', B] }], ['@carton', 0, { cale: ['oh', B] }]]);
  const t = S.t, fin = S.fin, A = V.appel(t.carton, [['03a', 14], ['03b', 8, { clic: 1 }]], { reste: 36, bt: t.carton + 12 }), N = A.N, X = [-1.95, -0.65, 0.65, 1.95];
  // un saut : hauteur et écrasement d'une capsule, d images de long, à partir de l'image a
  const saut = (f, a, d, h) => { const u = (f - a) / d; if (u < 0 || u > 1.4) return [0, 1]; if (u > 1) return [0, 1 - 0.22 * Math.sin((u - 1) / 0.4 * Math.PI)]; return [h * 4 * u * (1 - u), 1 + 0.12 * Math.sin(u * Math.PI)]; };
  const QUI = V.mot(S, 'quatre', L(3, 4));                            // « is EVIL », « UN TRAÎTRE »
  const CHOC = V.mot(S, 'ange', 2);                                   // le cube touche le sol sur « ANGEL! »
  const PLUS = [t.plus1 + 8, t.plus2 + 6, t.plus3 + 4];
  V.NYEUX = V.nyeux ? V.nyeux() : 380; const yeux = f => f < t.fine + 6 ? 0 : f < PLUS[0] ? Math.min(1, (f - t.fine - 6) / 5) : f < PLUS[1] ? 1 + 7 * seg(f, PLUS[0], PLUS[0] + 34) : f < PLUS[2] ? 8 + 52 * E.io2(seg(f, PLUS[1], PLUS[1] + 50)) : 60 + (V.NYEUX - 60) * E.in2(seg(f, PLUS[2], fin.stop - 20));
  // le compteur d'images s'effondre, et l'image avec : le temps de la scène avance par à-coups
  const fps = f => f < PLUS[1] ? 144 : kf(f, [[PLUS[1], 144], [PLUS[1] + 50, 58], [PLUS[2] + 40, 24], [t.stop + 40, 9], [fin.stop, 3]]);
  const saccade = f => { const a = t.stop + 6; if (f < a) return f; let x = a; while (true) { const pas = f < a + 40 ? 5 : f < a + 75 ? 10 : 20, y = x + pas; if (y > f) return x; x = y; } };
  const CAM = [ // [image, x, y, z, cible x, y, z, angle] ; « / » dans la 9e case : coupe franche
    [0, 0.7, 1.7, 12.0, 0, 1.2, 0, 44], [t.okay - 2, 0.2, 1.8, 11.4, 0, 1.25, 0, 44],
    [t.okay, -2.6, 1.3, 5.6, -0.4, 1.2, 0, 44, 1], [t.quatre - 6, -2.1, 1.3, 5.2, -0.4, 1.25, 0, 44],
    [t.quatre - 4, 4.6, 2.2, 9.4, 0.2, 0.9, 0, 44, 1], [t.quatre + 70, 1.0, 2.0, 9.8, 0, 0.9, 0, 46], [QUI - 4, -2.4, 1.7, 9.0, 0, 0.95, 0, 46],
    [QUI, 0, 1.5, 7.4, 0, 1.15, 0, 50, 1], [t.lequel - 3, 0, 1.45, 6.7, 0, 1.15, 0, 50],
    [t.lequel - 2, 0, 2.1, 12.2, 0, 1.0, 0, 44, 1], [t.lejeu - 1, 0.3, 2.1, 12.0, 0, 1.0, 0, 44], [t.lejeu, 2.8, 0.7, 7.2, 0.2, 1.7, 0, 50, 1], [t.ange - 2, 2.4, 0.7, 6.8, 0.2, 1.7, 0, 50],
    [t.ange, -1.6, 1.7, 16.2, 0, 2.6, -1.6, 44, 1], [CHOC, -0.6, 1.8, 16.0, 0, 2.7, -1.6, 44], [t.cube - 1, 0, 1.9, 15.4, 0, 2.6, -1.6, 44],
    [t.cube, 0, 1.55, 12.6, 0, 3.0, -1.6, 44, 1], [t.ailes - 2, 0, 1.55, 12.0, 0, 3.0, -1.6, 44],
    [t.ailes, 1.8, 1.5, 16.6, 0, 2.7, -1.6, 46, 1], [t.yeux - 2, 0.8, 1.6, 15.8, 0, 2.8, -1.6, 46],
    [t.yeux, -0.4, 1.7, 13.0, 0, 3.1, -1.6, 44, 1], [t.fine - 2, 0, 1.7, 11.6, 0, 2.7, -1.6, 44], [t.plus1 - 2, 0, 1.75, 9.6, 0, 2.0, -1.6, 44],
    [t.plus1, -1.4, 2.0, 9.4, 0, 1.9, -1.6, 44, 1], [t.plus2 - 1, -0.8, 1.9, 9.0, 0, 1.9, -1.6, 44], [t.plus2, 1.7, 2.6, 10.4, 0, 2.0, -1.6, 46, 1], [t.plus3 - 1, 1.2, 2.4, 10.0, 0, 2.0, -1.6, 46],
    [t.plus3, 0, 2.3, 13.0, 0, 2.3, -1.6, 48, 1], [fin.stop, 0, 2.2, 10.2, 0, 2.2, -1.6, 50], [N, 0, 2.2, 10.2, 0, 2.2, -1.6, 50]];
  const cam = f => { let i = 0; while (i < CAM.length - 1 && f >= CAM[i + 1][0]) i++; const a = CAM[i], b = CAM[i + 1]; if (!b || b[8]) return a.slice(1, 8); const u = E.io2(seg(f, a[0], b[0])); return a.slice(1, 8).map((v, j) => lerp(v, b[j + 1], u)); };
  const etat = F => {
    const f = saccade(F), Q = cam(F), e = { cam: Q, caps: [] }, chute = [-13, 1, -4, 8];
    for (let i = 0; i < 4; i++) {
      let [y, s] = [0, 1], tourne = 0, penche = 0, avant = 0, x = X[i], z = 0;
      if (f < t.okay) { const u = (f - chute[i]) / 11; if (u < 1) { y = lerp(9, 0, E.in2(clamp(u, 0, 1))); s = 1.18; } else { s = 1 - 0.34 * Math.exp(-(f - chute[i] - 11) / 6) * Math.cos((f - chute[i] - 11) * 0.6); } penche = 0.05 * Math.sin(f * 0.1 + i * 2) * seg(f, 40, 60); }
      else if (f < t.quatre - 4) { tourne = lerp(0, -0.42, E.back(seg(f, t.okay + 3 * i, t.okay + 3 * i + 9))); avant = -0.1 * seg(f, t.okay, t.okay + 9); const r = seg(f, t.rude + 1, t.rude + 6); avant += 0.16 * E.back(r); s = 1 - 0.1 * Math.sin(r * Math.PI); }
      else if (f < t.lequel - 2) { const a = V.mot(S, 'quatre', 1) - 2 + i * 7; [y, s] = saut(f, a, 16, 0.9); if (f >= QUI - 2) { [y, s] = [0, 1]; penche = 0.012 * Math.sin(f * 1.9 + i * 1.7); } }
      else if (f < t.lejeu) { const u = f - t.lequel; tourne = [1.2, -1.2, 1.2, -1.2][i] * E.io2(seg(u, 2 + 2 * i, 12 + 2 * i)) * (1 - 2 * E.io2(seg(u, 28 + i, 38 + i))); }
      else if (f < t.ange) { [y, s] = saut(f, t.lejeu + 14 + (i % 2) * 5, 20, 1.5); if (!y) [y, s] = saut(f, t.lejeu + 42 + (i % 2) * 5, 18, 0.8); }
      else { z = 2.1; x = [-2.62, -1.4, 1.4, 2.62][i]; tourne = Math.PI + [-0.55, -0.3, 0.3, 0.55][i] * (f < CHOC ? 1 : 1); if (f < CHOC) { avant = -0.24 * seg(f, t.ange + 8, t.ange + 26); } else { const [yy, ss] = saut(f, CHOC + 1 + i % 2, 24 + 3 * i, 1.7); y = yy; s = ss; penche = [-1, 1, -1, 1][i] * 0.3 * Math.sin(clamp((f - CHOC) / (24 + 3 * i), 0, 1) * Math.PI); }
        if (f >= t.cube) tourne = lerp(tourne, [0.35, 0.18, -0.18, -0.35][i], E.back(seg(f, t.cube + 26 + 2 * i, t.cube + 38 + 2 * i))); if (f >= t.ailes) tourne = Math.PI + [-0.5, -0.25, 0.25, 0.5][i]; if (f >= t.plus3) { const p = 14 - i, k = ((f - t.plus3 + i * 5) % p) / p; y = 1.0 * 4 * k * (1 - k); s = 1 + 0.15 * Math.sin(k * TAU); tourne = Math.PI + 1.6 * Math.sin(f * 0.3 + i * 2); } if (f >= fin.stop) { y = 0.3 * i; tourne = 0.2 * i; } }
      // la quatrième n'est pas comme les autres : quand tout le monde regarde l'ange, elle nous regarde (indice à trouver)
      if (i === 2 && f >= t.ailes + 20 && f < t.plus3) tourne = 0;
      e.caps.push({ x, y, z, tourne, penche, tasse: s, avant });
    }
    if (f >= t.ange) {
      const u = (f - CHOC + 13) / 13, y0 = u < 1 ? lerp(15, 0, E.in2(clamp(u, 0, 1))) : 0, r = f - CHOC; let y = y0, s = r < 0 ? 1.1 : 1 - 0.3 * Math.exp(-r / 7) * Math.cos(r * 0.5), penche = 0, av = 0; const vol = f >= t.ailes ? E.io2(seg(f, t.ailes + 24, t.ailes + 50)) * (1 - E.in2(seg(f, t.yeux + 40, t.yeux + 52))) : 0; y += vol * (0.95 + 0.22 * Math.sin(f * 0.24)); penche = vol * 0.07 * Math.sin(f * 0.17); if (f >= t.yeux + 52 && f < t.yeux + 80) s = 1 - 0.18 * Math.exp(-(f - t.yeux - 52) / 6) * Math.cos((f - t.yeux - 52) * 0.6); if (f >= t.fine + 6 && f < t.plus1) { const q = f - t.fine - 6; av = -0.1 * Math.exp(-q / 7) * Math.cos(q * 0.6); }
      const k = [t.plus1, t.plus2, t.plus3].reduce((a, b) => a + Math.max(0, f >= b + 6 ? Math.exp(-(f - b - 6) / 8) : 0), 0); s *= 1 - 0.1 * k; const fou = seg(f, t.plus3, fin.stop); e.cube = { x: 0, y, z: -1.6, tasse: s, penche: penche + 0.05 * fou * Math.sin(f * 0.9), avant: av, tourne: 0.05 * Math.sin(f * 0.05) };
      const a = f < t.ailes ? 0 : E.back(seg(f, V.mot(S, 'ailes', 1) - 4, V.mot(S, 'ailes', 1) + 8)); e.ailes = { u: a, bat: f < t.yeux + 40 ? 0.15 + 0.5 * Math.sin((f - t.ailes) * 0.42) * (vol * 0.7 + 0.3) : lerp(0.15, -0.5, E.back(seg(f, t.yeux + 40, t.yeux + 54))) + 0.08 * Math.sin(f * 0.1) };
      const h = f - CHOC - 14; e.halo = h < 0 ? { u: 0 } : { u: 1, y: y + (h < 9 ? lerp(8, 3.75, E.in2(h / 9)) : 3.75 + 0.22 * Math.exp(-(h - 9) / 10) * Math.abs(Math.cos((h - 9) * 0.3))), penche: 0.06 * Math.sin(f * 0.13) + 0.3 * Math.exp(-Math.max(0, h - 9) / 12) * Math.sin(h * 0.5) };
    } else e.cube = { vu: false };
    e.yeux = yeux(f); e.fou = clamp(seg(f, PLUS[1], PLUS[2]) * 0.4 + seg(f, PLUS[2], fin.stop) * 0.6, 0, 1) * (f < fin.stop ? 1 : 0); e.regard = f < PLUS[0] ? [0.36 * Math.sin((f - t.fine) * 0.16), -0.1] : [0, 0];
    const m = QUI; e.rouge = f >= m && f < t.lequel - 2 ? (f - m < 4 || f - m > 9 ? 1 : 0.2) : 0; return e;
  };
  // ================================================================ après le clic : le vrai jeu, coupé sur les temps
  const O = t.oh, b = k => Math.round(O + k * B), MEUX = V.mot(S, 'mieux', 3), MAL = V.mot(S, 'toujours', 1), YEUX = V.mot(S, 'troppp', 1), NOIR = b(Math.floor((t.ami - 12 - O) / B)); // le noir : le dernier temps avant « et l'un de tes potes » (le mur d'yeux doit rester jusqu'au bout de la réplique, plus longue en français)
  const P = [[O, 'c_seraphin', 37], [b(4), 'v_jardin', 51], [b(6), 'v_lune', 56], [MEUX - 3, 'v_justice', 42]];
  // les gros plans d'yeux : [carte, numéro de l'œil, demi-largeur à l'écran] ; puis le mur : quinze yeux à la fois
  const GROS = [['main', 0, 440], ['delta', 0, 430], ['roue', 24, 440], ['guetteur', 0, 430]], MUR = [['main', 0], ['gabriel', 14], ['seraphin', 7], ['guetteur', 0], ['tablee', 1], ['possede', 0], ['delta', 0], ['roue', 24], ['cherubin', 8], ['gabriel', 20], ['melchisedech', 20], ['seraphin', 6], ['gabriel', 27], ['pendu', 0], ['amoureux', 3]];
  // les coups qui font trembler l'écran, et leur force
  const COUPS = [[O, 26], [b(2), 18], [b(4) + 14, 16], [b(6) + 10, 14], [MEUX, 34], [t.joueurs, 18], [t.cartes, 14], [b(13), 10], [t.toujours + 3, 26], [MAL + 3, 34], [t.beau + 5, 10], [t.carton + 4, 22]];
  const suite = (c, F) => {
    const [sx, sy] = COUPS.reduce((p, q) => { const s = V.sec(F, q[0], q[1], 14); return [p[0] + s[0], p[1] + s[1]]; }, [0, 0]); c.save(); c.translate(540 + sx, 960 + sy); c.scale(1.04, 1.04); c.translate(-540, -960); const poing = f0 => lerp(1.16, 1, E.out4(seg(F, f0, f0 + 8)));
    if (F < t.joueurs) { const q = V.plan(P, F); V.jeu(c, q.prise, q.n, 0, 0, 1080, 1920, { z: poing(q.f0) }); }
    else if (F < t.cartes) { const n = 40 + F - t.joueurs, z = poing(t.joueurs), u = 1 - E.out4(seg(F, t.joueurs, t.joueurs + 7)); V.jeu(c, 'c_duo', n, 0, -300 * u, 1080, 952, { z }); V.jeu(c, 'c_heros', n, 0, 968 + 300 * u, 1080, 952, { z }); c.fillStyle = INK; c.fillRect(-60, 940, 1200, 40); c.fillStyle = C.CREAM; c.fillRect(-60, 952, 1200, 16); }
    else if (F < t.troppp) V.file(c, 'c_paquets', 376 + (F - t.cartes) * 0.8, F, [[t.cartes, 0.24], [t.cartes + Math.round(B * 0.72), 0.503], [t.cartes + Math.round(B * 1.36), 0.8]], { z: 1.08 });
    else if (F < YEUX) { const k = Math.min(GROS.length - 1, Math.floor((F - t.troppp) / (B / 2))), f0 = t.troppp + k * B / 2, g = GROS[k]; V.grosOeil(c, g[0], g[1], 20 + F, g[2] * lerp(1.35, 1, E.out4(seg(F, f0, f0 + 6))), { ouvert: 1 }); }
    else if (F < NOIR) { MUR.forEach((g, i) => { const x = (i % 3) * 360, y = Math.floor(i / 3) * 384, e = E.out4(seg(F, YEUX + (i * 7 % 15) * 0.8, YEUX + (i * 7 % 15) * 0.8 + 6)); if (e <= 0) return; c.save(); c.beginPath(); c.rect(x + 180 * (1 - e), y + 192 * (1 - e), 360 * e, 384 * e); c.clip(); c.translate(x + 180, y + 192); c.translate(-540, -860); V.grosOeil(c, g[0], g[1], 20 + F + i * 9, 150 * lerp(1.5, 1, e)); c.restore(); c.strokeStyle = INK; c.lineWidth = 12; c.strokeRect(x, y, 360, 384); }); V.paupieres(c, E.in2(seg(F, NOIR - 6, NOIR - 1))); }
    else if (F < t.ami) { c.fillStyle = '#000'; c.fillRect(-60, -60, 1200, 2040); }
    else if (F < t.toujours) { const A = [0.178, 0.391, 0.607, 0.822]; V.file(c, 'c_proces', 120 + (F - t.ami), F, A.map((x, i) => [Math.round(t.ami + i * B), x]), { z: 1.36, cy: 0.545, d: 7 }); }
    else if (F < MAL) { V.jeu(c, 'c_proces', 220 + (F - t.toujours), 0, 0, 1080, 1920, { cx: 0.391 }); const e = F - t.toujours; V.noirPlein(c, 0.9 * seg(F, t.toujours, t.toujours + 4)); V.gueule(c, e < 4 ? lerp(1250, 330, E.in2(e / 4)) : lerp(330, 300, seg(e, 4, 30)) + 14 * Math.exp(-(e - 4) / 5) * Math.cos((e - 4) * 0.9)); L([['The Toad', 0], ['reveals', 1], ['themselves', 2]], [['Le Crapaud', 0], ['se révèle', 1]]).forEach(([s, j], _, T) => TR.lettres(s, 540, 876 + (j - (T.length - 1) / 2) * 134, 128, { police: 'Lettrine', col: C.CREAM, trait: 0, alpha: seg(e, 6 + j * 4, 10 + j * 4) })); }
    else if (F < t.beau) { V.demon(c, F - MAL - 2, { k: 1.14, y: 1020 }); const e = F - MAL; if (e < 14) V.gueule(c, e < 3 ? lerp(300, 0, e / 3) : e < 5 ? 0 : lerp(0, 1400, E.in2((e - 5) / 9))); }
    else V.jeu(c, 'c_revele', 400 + (F - t.beau) * 1, 0, 0, 1080, 1920, { z: 1 });
    c.restore(); const eclat = Math.max(1 - seg(F, O, O + 7), 0.8 * (1 - seg(F, MEUX, MEUX + 5)) * (F >= MEUX ? 1 : 0)); if (eclat > 0) { c.fillStyle = 'rgba(255,246,220,' + eclat + ')'; c.fillRect(0, 0, 1080, 1920); }
    if (F >= t.beau) { V.comm(c, F, t.beau - 2, { qui: 'crapaud', nom: L('Toad', 'Crapaud'), texte: L('nice game', 'joli jeu'), ta: 112, likes: L('4 likes (all his)', '4 j’aime (les siens)'), y: 420, b: V.bouche(S, 'crapaud', F), pose: { demon: 1, dents: 0.7, mechant: 1, sourire: 1 } }); if (F >= t.carton) { V.noirPlein(c, 0.5 * seg(F, t.carton, t.carton + 8)); V.comm(c, F, t.beau - 2, { qui: 'crapaud', nom: L('Toad', 'Crapaud'), texte: L('nice game', 'joli jeu'), ta: 112, likes: L('4 likes (all his)', '4 j’aime (les siens)'), y: 420, b: V.bouche(A.S, 'crapaud', F), pose: { demon: 1, dents: 0.7, mechant: 1, sourire: 1 } }); // la même fenêtre de réglages que tout à l'heure, avec une case de plus
      V.souhait(c, F, A, { y: 690, bouton: 0, souris: 0, sy: 1490 }); if (F >= A.bt) { V.inspecteur(c, F, A.bt, { titre: L('Melchisedec · PC · early 2027', 'Melchisedec · PC · début 2027'), y: 960, survol: F >= A.clic - 14 ? 1 : -1, cases: [[L('Art', 'Dessins'), 1], [L('Wishlist on Steam', 'Wishlist sur Steam'), F >= A.clic + 1, 1]] }); if (F >= A.clic) { [[168, 1258, 90, 1], [930, 1190, 80, 5], [880, 1330, 60, 8]].forEach(q => V.etincelle(c, q[0], q[1], q[2], F - A.clic - q[3])); } V.souris(c, 540, 1258, F, A, { route: g => { const u = E.io3(seg(g, A.clic - 30, A.clic - 4)), v = E.io2(seg(g, A.clic + 14, A.clic + 34)); return [lerp(1130, 176, u) - 20 * v, lerp(1800, 1262, u) - 70 * Math.sin(Math.PI * u) + 78 * v]; } }); } } }
  };
  // les secousses de toute l'image
  const SEC = [[13, 7], [16, 7], [t.rude + 2, 9], [QUI, 16], [CHOC, 34], [t.yeux + 52, 14], [t.fine + 6, 16], [t.plus1 + 8, 8], [t.plus2 + 6, 14], [t.plus3 + 4, 22]];
  // ================================================================ les sons
  // les images où un œil de plus éclôt, pour un « plop » chacun
  const eclos = (a, z, pas) => { const R = []; let n = yeux(a), der = -99; for (let f = a; f < z; f++) { const m = yeux(f); if (Math.floor(m) > Math.floor(n) && f - der >= pas) { R.push([f, m]); der = f; } n = m; } return R; };
  const sons = () => {
    const s = [], sn = (f, nom, g, pano, demi, d, o) => s.push([f, nom, g || 0, pano || 0, demi || 0, d || 0, o || {}]);
    [[0, 0], [7, 2], [12, 1], [19, 3]].forEach(([f, i]) => { sn(f, 'pop', -4, X[i] * 0.3, -3 + i * 2); sn(f, 'sourd', -11, X[i] * 0.3); });
    [['pilules', 0], ['lequel', 0], ['cube', 0], ['yeux', 0]].forEach(([id]) => { sn(t[id], 'glisse', -13, 0, 5, 0.16); sn(t[id] + 5, 'pop', -9, 0, 7); });
    [0, 1, 2, 3].forEach(i => sn(t.okay + 3 * i + 2, 'couic', -15, X[i] * 0.3, i * 2)); sn(t.rude + 2, 'choc', -7, 0, 3);
    [0, 1, 2, 3].forEach(i => { const a = V.mot(S, 'quatre', 1) - 2 + i * 7; sn(a, 'pop', -9, X[i] * 0.3, i * 3); sn(a + 16, 'sourd', -12, X[i] * 0.3, i * 2); });
    sn(QUI, 'braam', -7, 0, 0, 1.1); [0, 1, 2, 3].forEach(i => { sn(t.lequel + 6 + 2 * i, 'couic', -16, X[i] * 0.3, 2 + i); sn(t.lequel + 32 + i, 'couic', -16, X[i] * 0.3, 5 + i); });
    [0, 5].forEach(k => { sn(t.lejeu + 14 + k, 'pop', -9, 0, 4 + k); sn(t.lejeu + 34 + k, 'sourd', -10); });
    sn(CHOC, 'aspire', -8, 0, 0, 0.75); sn(CHOC, 'fracas', -2); sn(CHOC, 'sourd', 0, 0, -4); sn(CHOC + 23, 'tinte', -8, 0, 5); [0, 1, 2, 3].forEach(i => sn(CHOC + 26 + 3 * i, 'sourd', -13, X[i] * 0.3, 4));
    const A = V.mot(S, 'ailes', 1); sn(A, 'claque', -6, -0.4); sn(A + 2, 'claque', -7, 0.4, -2); [0, 1, 2, 3, 4, 5].forEach(i => sn(t.ailes + 26 + i * 15, 'claque', -15, i % 2 ? 0.3 : -0.3, -5)); sn(t.yeux + 52, 'sourd', -2); sn(t.yeux + 52, 'claque', -7, 0, -6);
    sn(t.fine + 7, 'pop', 0, 0, -7); sn(t.fine + 8, 'glou', -10); eclos(PLUS[0], PLUS[1], 2).forEach(([f, n]) => sn(f, 'pop', -4, hash(n | 0, 1, 1) - 0.5, -4 + n)); eclos(PLUS[1], PLUS[2], 2).forEach(([f, n]) => sn(f, 'pop', -8, 1.2 * (hash(n | 0, 1, 1) - 0.5), hash(n | 0, 2, 2) * 9)); eclos(PLUS[2], fin.stop - 18, 2).forEach(([f, n]) => sn(f, 'pop', -10 + 3 * hash(n | 0, 3, 1), 1.6 * (hash(n | 0, 1, 1) - 0.5), -2 + hash(n | 0, 2, 2) * 14));
    for (let f = t.stop + 6, x = -1; f < fin.stop; f++) { const y = saccade(f); if (y !== x) { if (x >= 0) sn(f, 'jeu:bip', -17, 0, -12); x = y; } } sn(t.fige + 4, 'grillon', -9, 0.3, 0, 0.55);
    sn(t.attends - 6, 'glisse', -9, 0, -3, 0.22); sn(t.ca + 26, 'tic', -8, 0, 4); sn(t.clic + 1, 'jeu:clic', 2); sn(t.clic + 1, 'tic', 0, 0, -3); sn(O, 'aspire', -6, 0, -3, 0.62);
    // le vrai jeu
    sn(O, 'braam', -1, 0, 0, 2.2); sn(O, 'choc', 0); sn(O, 'cymbale', -7); [b(4), b(6)].forEach(f => sn(f, 'tampon', -7)); sn(MEUX, 'choc', 0, 0, -2); sn(MEUX, 'cymbale', -8); sn(t.joueurs, 'tampon', -2, -0.3); sn(t.joueurs + 3, 'tampon', -4, 0.3, 3);
    [0, 0.72, 1.36].forEach((k, i) => { sn(t.cartes + Math.round(B * k), 'jeu:carte_pioche', 0, (i - 1) * 0.3, i * 2); sn(t.cartes + Math.round(B * k), 'glisse', -9, (i - 1) * 0.4, 3 + i, 0.14); });
    GROS.forEach((g, i) => { if (t.troppp + i * B / 2 < YEUX - 3) sn(t.troppp + i * B / 2, 'oeil_ouvre', -5, 0, i * 2, 0.22); }); [0, 2, 4, 6, 8, 11].forEach((k, i) => sn(YEUX + k, 'oeil_ouvre', -7, (i % 3 - 1) * 0.6, i * 1.5, 0.26)); sn(YEUX, 'tampon', -3); sn(NOIR - 1, 'oeil_ferme', -1, 0, -4, 0.3);
    [0, 1, 2, 3].forEach(i => { const f = Math.round(t.ami + i * B); sn(f, 'tambour', -3, 0, -2); sn(f, 'tambour', -9, 0, -5); if (i) sn(f - 3, 'glisse', -12, [0, -0.3, 0.1, 0.5][i], 1, 0.14); });
    sn(t.toujours + 4, 'machoire', 1); sn(t.toujours + 4, 'sourd', 0, 0, -5); sn(MAL + 3, 'dents', 2); sn(MAL + 6, 'choc', 1, 0, -3); sn(MAL + 6, 'braam', 0, 0, -3, 1.8); sn(MAL + 9, 'rugit', -3); sn(t.beau + 5, 'tampon', -2); sn(t.beau + 7, 'tinte', -10, 0, 4); return s;
  };
  const musique = () => [['mus:course.mp3', 0.058, 0, fin.stop - 6, -4, 0.01, 0.01, { couleur: 'telephone', arret: 46 }], ['mus:course.mp3', 11.204, O, NOIR, 1.5, 0.004, 0.03], ['mus:course.mp3', 11.204 + (t.ami - O) / 60, t.ami, MAL, -3, 0.03, 0.02, { couleur: 'sourd' }], ['mus:course.mp3', 11.204 + (MAL + 4 - O) / 60, MAL + 4, t.beau, 1.5, 0.004, 0.02, { arret: 18 }], ['mus:course.mp3', 11.204 + (t.carton - O) / 60, t.carton, N, 1.5, 0.004, 0.06]];
  const jeu = () => [['c_seraphin', O, 37, 37 + b(4) - O, 1, {}, -3], ['v_jardin', b(4), 51, 51 + b(6) - b(4), 1, {}, -3], ['v_lune', b(6), 56, 56 + MEUX - 3 - b(6), 1, {}, -3], ['v_justice', MEUX - 3, 42, 42 + t.joueurs - MEUX + 3, 1, {}, -1], ['c_duo', t.joueurs, 40, 40 + t.cartes - t.joueurs, 1, {}, -4], ['c_revele', t.beau, 400, 400 + N - t.beau, 1, {}, -9]];
  V.film('case', { images: N, S, appel: A, sons, musique, jeu, prises: F => F < O ? [] : F < t.joueurs ? V.prises(P)(F) : F < t.cartes ? [['c_duo', 40 + F - t.joueurs], ['c_heros', 40 + F - t.joueurs]] : F < t.troppp ? [['c_paquets', 376 + (F - t.cartes) * 0.8]] : F >= t.ami && F < t.toujours ? [['c_proces', 120 + F - t.ami]] : F >= t.toujours && F < MAL ? [['c_proces', 220 + F - t.toujours]] : F >= t.beau ? [['c_revele', 400 + F - t.beau]] : [], dessine: (c, F) => {
    if (F < t.noir) { const [sx, sy] = SEC.reduce((p, q) => { const s = V.sec(F, q[0], q[1], 16); return [p[0] + s[0], p[1] + s[1]]; }, [0, 0]); c.save(); c.translate(540 + sx, 960 + sy); c.scale(1.03, 1.03); c.translate(-540, -960); V.blocs(c, etat(F)); c.restore();
      const montre = F >= t.attends - 8; if (montre) { c.fillStyle = 'rgba(12,12,16,' + 0.55 * seg(F, t.attends - 8, t.attends + 4) + ')'; c.fillRect(0, 0, 1080, 1920); }
      V.editeur(c, F, { fps: fps(F) + (fps(F) > 100 ? 3 * Math.sin(F * 0.7) : 0), fpsK: 1 + 0.5 * seg(F, PLUS[2], fin.stop) }); const cc = (id, texte, likes, f1) => V.comm(c, F, t[id] - 3, { brut: 1, qui: 'crapaud', nom: L('Toad', 'Crapaud'), texte, likes, y: 420, fin: f1 }); cc('pilules', L(['your game looks like', 'a box of pills'], ['ton jeu, on dirait', 'une boîte de médocs']), L('1 like (his own)', '1 j’aime (le sien)'), t.okay + 4); cc('lequel', L('which one??', 'lequel ??'), L('1 like (his own)', '1 j’aime (le sien)'), t.lejeu); cc('cube', L('that’s a cube.', 'c’est un cube.'), L('2 likes (both his)', '2 j’aime (les siens)'), t.ailes); cc('yeux', L('angels have eyes', 'un ange, ça a des yeux'), L('3 likes (all his)', '3 j’aime (les siens)'), t.fine);
      if (montre) { const cl = F >= t.clic + 2; V.inspecteur(c, F, t.attends - 8, { titre: L('Game Settings', 'Réglages du jeu'), y: 560, survol: F >= t.ca + 20 ? 3 : -1, cases: [[L('Physics', 'Physique'), 1], [L('Cards', 'Cartes'), 1], [L('Betrayal', 'Trahison'), 1], [L('Art', 'Dessins'), cl]] }); const u = E.io3(seg(F, t.ca - 6, t.ca + 28)); V.curseur(c, lerp(900, 176, u), lerp(1560, 560 + 118 + 3 * 122 + 60, u) - 90 * Math.sin(u * Math.PI), 2.6, F >= t.clic && F < t.clic + 5); } }
    else if (F < t.oh) V.ecran(c, F, t.noir, t.oh - t.noir, null);
    else suite(c, F);
    if (F < t.noir || F >= O) V.sous(c, F, S, { brut: F < t.noir, y: (f, r) => r.id === 'toujours' ? (F < MAL ? 1196 : 1515) : ({ joueurs: 960, cartes: 1500, ami: 1500, beau: 1545 })[r.id] || (F >= t.attends - 8 && F < t.noir ? 1420 : 1400), ta: (f, r) => r.id === 'toujours' && F >= MAL ? 230 : 108 });
  } });
})();
