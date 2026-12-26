// La fin de chaque film : le nom, « 4 joueurs, 1 traître », et un bouton « wishlist » qu'une souris clique pendant qu'un personnage le demande, avec la blague de son film.
// Les phrases : voix/souhaits.<langue>.txt. Le mot « Steam » est écrit, jamais son logo (règles de marque de Valve). À publier une fois la page Steam en ligne.
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, L = V.L, INK = C.INK, { clamp, lerp, seg, hash, TAU, mixc } = CN;
  const VERT = '#3f9a55', APPUI = 5;
  // le déroulé. f0 : l'image où le nom tombe. Q = [[réplique, silence avant, options], …] ; { clic: 1 } : celle qui dit « wishlist » (pas de sous-titre, le bouton l'écrit) ; la souris clique sur ce mot-là
  // o : reste (images après le dernier mot), clic (l'image du clic, si ce n'est pas le mot), bt (l'image où le bouton arrive), voix (un autre fichier de voix que « souhaits »), des (la première image que la fin change, pour raccord.sh)
  V.appel = (f0, Q, o) => {
    o = o || {}; const S = V.suite(o.voix || 'souhaits', [['@avant', 0, { d: f0 }]].concat(Q.map(([id, av, p]) => [id, av, Object.assign({ muet: p && p.clic ? 1 : 0 }, p)]))), q = Q.find(r => r[2] && r[2].clic), r = q && S.P.find(p => p.id === q[0]), i = r ? Math.max(0, r.mots.findIndex(m => /WISHLIST/.test(m[1]))) : 0;
    const clic = o.clic !== undefined ? (typeof o.clic === 'function' ? o.clic(S) : o.clic) : r ? r.f0 + r.mots[i][0] + 9 : f0 + 60, bt = o.bt !== undefined ? (typeof o.bt === 'function' ? o.bt(S) : o.bt) : Math.max(f0 + 12, Math.min(clic - 22, r ? r.f0 - 6 : f0 + 12)); return { S, t: S.t, fin: S.fin, f0, des: o.des === undefined ? f0 : o.des, clic, bt, N: S.N + (o.reste === undefined ? 32 : o.reste), sans: o.sans || {} };
  };
  // le bouton. o : k (grossissement), large. u : cliqué (0..1)
  const texte = () => L('WISHLIST ON STEAM', 'WISHLIST SUR STEAM');
  const bouton = V.bouton = (c, x, y, f, A, o) => {
    o = o || {}; const e = f - A.bt; if (e < 0) return; const fait = f >= A.clic, ap = f >= A.clic - 2 && f < A.clic + APPUI, k = lerp(0.2, 1, E.back(seg(e, 0, 11))) * (ap ? 0.93 : fait ? 1 + 0.09 * Math.exp(-(f - A.clic - APPUI) / 5) : 1) * (o.k || 1), ta = o.ta || 78, s = texte(), w = TR.larg(s, ta, { police: 'MelTexte' }), ic = ta * 1.02, W = w + ic + ta * 1.35, H = ta * 1.86, [sx, sy] = TR.sec(f - A.clic, 12, 12, 7);
    c.save(); c.translate(x + sx, y + sy + (ap ? 9 : 0)); c.rotate(o.rot === undefined ? -0.012 : o.rot); c.scale(k, k);
    // l'éclat derrière, au moment du clic
    if (fait && f < A.clic + 22) { const g = f - A.clic, r = E.out4(seg(g, 0, 16)); c.strokeStyle = C.CREAM; c.lineCap = 'round'; for (let i = 0; i < 16; i++) { const a = i / 16 * TAU + 0.2, ax = Math.cos(a), ay = Math.sin(a) * 0.62, d0 = lerp(W * 0.42, W * 0.6, r), d1 = d0 + W * 0.11 * (1 - r); c.lineWidth = 15 * (1 - r) + 0.01; c.beginPath(); c.moveTo(ax * d0, ay * d0); c.lineTo(ax * d1, ay * d1); c.stroke(); } }
    V.papier(c, W, H, fait ? VERT : C.YELLOW, 4, { trait: 13, dec: ap ? 4 : 15 }); const X = -W / 2 + ta * 0.42 + ic / 2;
    c.fillStyle = INK; c.beginPath(); c.roundRect(X - ic / 2, -ic / 2, ic, ic, ic * 0.2); c.fill(); c.strokeStyle = fait ? '#fff6df' : C.YELLOW; c.lineWidth = ic * 0.17; c.lineCap = c.lineJoin = 'round'; c.beginPath(); if (fait) { const u = seg(f, A.clic + 1, A.clic + 9), p = [[-0.27, 0.02], [-0.07, 0.22], [0.29, -0.2]], v = u * 3; c.moveTo(X + p[0][0] * ic, p[0][1] * ic); const q = Math.min(1, v); c.lineTo(X + lerp(p[0][0], p[1][0], q) * ic, lerp(p[0][1], p[1][1], q) * ic); if (v > 1) { const z = (v - 1) / 2; c.lineTo(X + lerp(p[1][0], p[2][0], z) * ic, lerp(p[1][1], p[2][1], z) * ic); } } else { c.moveTo(X - ic * 0.25, 0); c.lineTo(X + ic * 0.25, 0); c.moveTo(X, -ic * 0.25); c.lineTo(X, ic * 0.25); } c.stroke();
    TR.lettres(s, X + ic / 2 + ta * 0.3 + w / 2, ta * 0.03, ta, { police: 'MelTexte', col: fait ? '#fff6df' : INK, trait: fait ? ta * 0.13 : 0 });
    // le nom écrit en clair, à recopier dans la recherche
    if (o.nom !== 0) { const t2 = 42, s2 = L('Melchisedec · PC · early 2027', 'Melchisedec · PC · début 2027'), w2 = TR.larg(s2, t2, { police: 'MelTexte' }); c.save(); c.translate(0, -H / 2 - 20); c.rotate(0.016); V.papier(c, w2 + 40, 62, C.CREAM, 3, { trait: 7, dec: 5 }); TR.lettres(s2, 0, 1, t2, { police: 'MelTexte', trait: 0, col: INK }); c.restore(); }
    c.restore();
    if (fait) [[-0.52, -0.6, 70, 2], [0.5, -0.75, 84, 5], [0.56, 0.62, 62, 9], [-0.44, 0.72, 56, 12]].forEach(q => V.etincelle(c, x + q[0] * W * k, y + q[1] * H * k, q[2], f - A.clic - q[3]));
  };
  // la souris : elle arrive d'en bas à droite, clique, et s'écarte. o : a (l'image où elle entre), de (d'où elle vient), ecart (où elle se range, compté depuis le clic), route (f => [x, y])
  V.ouSouris = (x, y, f, A, o) => { o = o || {}; if (o.route) return o.route(f); const a = o.a === undefined ? Math.max(A.bt + 2, A.clic - 30) : o.a, u = E.io3(seg(f, a, A.clic - 4)), v = E.io2(seg(f, A.clic + 12, A.clic + 34)); const [x0, y0] = o.de || [1130, y + 560], [dx, dy] = o.ecart || [70, 96]; return [lerp(x0, x + 196, u) + dx * v - 60 * Math.sin(Math.PI * u), lerp(y0, y + 14, u) + dy * v]; };
  V.souris = (c, x, y, f, A, o) => { o = o || {}; if (f < (o.a === undefined ? Math.max(A.bt + 2, A.clic - 30) : o.a)) return; const P = V.ouSouris(x, y, f, A, o); V.curseur(c, P[0], P[1], 2.5, f >= A.clic - 2 && f < A.clic + APPUI); };
  // ce que dit le personnage, en dehors de la phrase du bouton : les mots s'ajoutent, et restent jusqu'à la fin
  const dit = (c, f, A, y, ta, o) => { let r = null, q; for (const p of A.S.P) if (f >= p.f0) r = p; if (!r || r.muet) return; const G = r.mots.filter(m => f >= r.f0 + m[0]); if (!G.length) return; const v = x => typeof x === 'function' ? x(f, r) : x; q = V.mots(c, G.map(m => m[1]).join(' '), 540, v(y), v(ta), f, r.f0 + G[G.length - 1][0], Object.assign({ base: V.TEINTE[r.qui], large: 940, k0: G.length > 1 ? 1.14 : 1.42 }, o)); return q; };
  // tout ensemble. o : y (le nom), pas (jusqu'à « 4 joueurs »), b (le milieu du bouton), x, sy et sta (les mots du personnage : place et taille), titre / bouton / souris / sy : 0 pour s'en passer, ou les options de chacun
  V.souhait = (c, f, A, o) => {
    o = o || {}; const e = f - A.f0, y = o.y || 196, b = o.b || 1450;
    if (e >= 0 && o.titre !== 0) { TR.lettres('MELCHISEDEC', 540, y, o.tn || 128, { police: 'MelTitre', col: C.CREAM, ombre: INK, dec: 9, trait: 20, k: lerp(1.5, 1, E.out4(seg(e, 0, 8))), alpha: seg(e, 0, 3), esp: 2 }); V.bandeau(c, L('4 players. 1 traitor.', '4 joueurs. 1 traître.'), 540, y + (o.pas || 134), o.tp || 64, f, A.f0 + 7, { rot: -0.015 }); }
    if (o.bouton !== 0) bouton(c, o.x || 540, b, f, A, o.bouton); if (o.sy !== 0) dit(c, f, A, o.sy || 1250, o.sta || 112, o.mots); if (o.souris !== 0) V.souris(c, o.x || 540, b, f, A, o.souris);
  };
  // les sons de la fin (sans : { bruit: 1 } pour un film qui les fait lui-même, { souris: 1 } pour ôter celui de la souris)
  V.sonsSouhait = A => A.sans.bruit ? [] : [[A.f0, 'tampon', 0, 0, -3, 0, { gros: 1 }], [A.f0 + 7, 'tampon', -3, 0, 2], [A.bt + 1, 'pop', -3, 0, 2], [A.clic - 1, 'jeu:clic', 5, 0, 0], [A.clic, 'tampon', -5, 0, 5], [A.clic + 3, 'tinte', -4, -0.1, 4], [A.clic + 9, 'tinte', -3, 0.15, 9], [A.clic + 4, 'etincelle', -8, 0, 0]].concat(A.sans.souris ? [] : [[Math.max(A.bt + 2, A.clic - 30) + 8, 'glisse', -13, 0.4, 3, 0.25, {}]]);
})();
