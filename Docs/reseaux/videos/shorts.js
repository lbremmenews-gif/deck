// Les shorts racontés : un développeur (le Hibou), un râleur (le Crapaud), des sous-titres mot à mot, des cartes de commentaire, un écran noir au milieu.
// La recette vient de l'étude des 28 shorts de Vedinad (LISEZMOI.md). Les voix : voix/<short>.<langue>.txt, coupées par voix.py, lues ici dans window.VOIX.
// Deux habillages : « brut » (police par défaut, gris de logiciel : le jeu sans dessins) et le nôtre (papier, encre, lettres du jeu).
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, L = V.L, INK = C.INK, { clamp, lerp, seg, hash, TAU, mixc } = CN;
  const BRUT = V.BRUT = 'Inter Black', DOUX = 'Inter SemiBold';

  // ---------------------------------------------------------------- le déroulé : les répliques l'une après l'autre
  // Q = [[réplique, images de silence avant, options], …] ; « @nom » : un moment sans voix, long de d images. Rend t (où chacun commence), fin (où il s'arrête), P (les répliques posées), N (la fin).
  // Tout le film s'accroche à ces repères : changer de langue ou de voix ne demande pas de retoucher les images.
  V.suite = (short, Q) => { const T = (window.VOIX || {})[short] || {}, t = {}, fin = {}, P = []; let f = 0; for (const [id, avant, o] of Q) { f += avant || 0; if (id[0] === '@') { t[id.slice(1)] = f; f += (o && o.d) || 0; fin[id.slice(1)] = f; continue; } const r = T[id]; if (!r) { console.log('LOG voix absente : ' + short + ' ' + id); continue; } t[id] = f; P.push(Object.assign({ id, f0: f, f1: f + r.d }, r, o)); f += r.d; fin[id] = f; } return { short, t, fin, P, N: f }; };
  // la bouche de quelqu'un, 0..1 ; et le mot qu'on dit
  V.bouche = (S, qui, f) => { for (const r of S.P) if (r.qui === qui && f >= r.f0 && f < r.f1) return r.bouche[f - r.f0] || 0; return 0; };
  V.parle = (S, f) => { for (const r of S.P) if (f >= r.f0 && f < r.f1) return r.qui; return null; };
  // les voix pour son.py : [réplique, image, dB]
  V.voix = S => S.P.map(r => [S.short, r.id, r.f0, r.db || 0]);
  // le quantième mot d'une réplique : l'image où il tombe
  V.mot = (S, id, i) => { const r = S.P.find(q => q.id === id); return r ? r.f0 + (r.mots[i] ? r.mots[i][0] : 0) : 0; };

  // ---------------------------------------------------------------- les textes en couleurs : *jaune* _rouge_
  const VERT = '#a7e07e', JAUNE = '#ffd23c', ROUGE = '#ff5a45';
  const decoupe = s => { const R = []; let i = 0; s.replace(/\*([^*]+)\*|_([^_]+)_/g, (m, a, b, k) => { if (k > i) R.push([s.slice(i, k), 0]); R.push([a || b, a ? 1 : 2]); i = k + m.length; return m; }); if (i < s.length) R.push([s.slice(i), 0]); return R; };
  // o : brut, base (couleur des mots simples), large, k0 (grossissement au départ), trait
  V.mots = (c, s, x, y, ta, f, f0, o) => {
    o = o || {}; const e = f0 === null ? 1 : seg(f, f0, f0 + 5); if (f0 !== null && f < f0) return; const police = o.police || (o.brut ? BRUT : 'MelTexte'), R = decoupe(s), base = o.base || (o.brut ? '#ffffff' : C.CREAM), fort = R.some(r => r[1] === 2);
    c.save(); c.font = ta + 'px "' + police + '"'; let W = R.reduce((w, r) => w + c.measureText(r[0]).width, 0); const lm = o.large || 900; if (W > lm) { ta *= lm / W; c.font = ta + 'px "' + police + '"'; W = R.reduce((w, r) => w + c.measureText(r[0]).width, 0); }
    const k = f0 === null ? 1 : e < 1 ? lerp(o.k0 || 1.42, 1, E.back(e)) : 1, [sx, sy] = fort && f0 !== null ? TR.sec(f - f0 - 2, 11, 12, f0 + 3) : [0, 0]; c.translate(x + sx, y + sy); if (o.rot) c.rotate(o.rot); c.scale(k, k); c.textBaseline = 'alphabetic'; c.textAlign = 'left'; c.lineJoin = 'round'; const dy = ta * 0.35, tr = o.trait === undefined ? ta * 0.21 : o.trait;
    for (const passe of [0, 1, 2]) { let X = -W / 2; for (const [m, q] of R) { if (passe === 0) { c.fillStyle = c.strokeStyle = 'rgba(0,0,0,.55)'; c.lineWidth = tr; c.strokeText(m, X + ta * 0.04, dy + ta * 0.075); } else if (passe === 1) { c.strokeStyle = o.brut ? '#000' : INK; c.lineWidth = tr; c.strokeText(m, X, dy); } else { c.fillStyle = q === 1 ? JAUNE : q === 2 ? ROUGE : base; c.fillText(m, X, dy); } X += c.measureText(m).width; } }
    c.restore();
  };
  // les sous-titres : un à trois mots à la fois. o : y (nombre ou fonction), ta, brut (booléen ou fonction), tient (images où le dernier mot reste après la voix)
  V.sous = (c, f, S, o) => { o = o || {}; let r = null; for (const q of S.P) if (f >= q.f0) r = q; if (!r || !r.mots.length || r.muet) return; let g = null; for (const m of r.mots) if (f >= r.f0 + m[0]) g = m; if (!g || f >= r.f1 + (r.tient === undefined ? o.tient === undefined ? 7 : o.tient : r.tient)) return; const val = v => typeof v === 'function' ? v(f, r) : v, brut = val(o.brut); V.mots(c, g[1], val(o.x) || 540, val(o.y) || 1330, val(o.ta) || 104, f, r.f0 + g[0], { brut, base: r.qui === 'hibou' ? undefined : r.qui === 'crapaud' ? VERT : r.qui === 'rat' ? '#ffb7a6' : '#9fc6ff', large: o.large }); };

  // ---------------------------------------------------------------- le Hibou parle : le bec s'ouvre (posé devant sa tête, dans o.devant)
  V.bec = b => c => { if (b < 0.06) return; const j = 26 + 74 * b; c.save(); c.lineJoin = 'round'; c.beginPath(); c.moveTo(-46, 84); c.lineTo(46, 84); c.lineTo(30, 132 + j); c.lineTo(0, 164 + j); c.lineTo(-30, 132 + j); c.closePath(); c.fillStyle = '#7a1d24'; c.fill(); c.strokeStyle = INK; c.lineWidth = 15; c.stroke(); c.beginPath(); c.moveTo(-36, 118 + j * 0.86); c.quadraticCurveTo(0, 96 + j * 0.86, 36, 118 + j * 0.86); c.lineTo(0, 176 + j); c.closePath(); c.fillStyle = C.YELLOW; c.fill(); c.stroke(); c.beginPath(); c.moveTo(-52, 40); c.quadraticCurveTo(0, 6, 52, 40); c.quadraticCurveTo(50, 80, 36, 104); c.lineTo(0, 158); c.lineTo(-36, 104); c.quadraticCurveTo(-50, 80, -52, 40); c.closePath(); c.fill(); c.stroke(); c.restore(); };
  // un héros en gros qui parle, sans cadre ; o : les options de TR.pose, b = ouverture de la bouche
  V.tete = (c, nom, x, y, k, f, b, o) => { const oo = Object.assign({ souffle: f * 0.09, sourire: 0.2, lx: 0, ly: 0, pupille: 1 }, o); if (nom === 'hibou') { oo.devant = V.bec(b); if (oo.ailes === undefined) oo.ailes = 0.02; } else { oo.bouche = Math.max(oo.bouche || 0, b * 0.9); if (nom === 'serpent' && oo.corps === undefined) oo.corps = TR.corps(f * 0.05); } TR.pose(c, nom, x, y, k, oo, oo.rot); };

  // ---------------------------------------------------------------- la carte de commentaire : signée par un personnage du jeu, jamais par un faux joueur
  const coeur = (c, x, y, r) => { c.beginPath(); c.moveTo(x, y + r * 0.9); c.bezierCurveTo(x - r * 1.5, y - r * 0.1, x - r * 0.8, y - r * 1.1, x, y - r * 0.35); c.bezierCurveTo(x + r * 0.8, y - r * 1.1, x + r * 1.5, y - r * 0.1, x, y + r * 0.9); c.closePath(); };
  const visage = { crapaud: [0, 0.2, 0.17], hibou: [0, 0.16, 0.18], rat: [-0.12, 0.2, 0.17], serpent: [-0.1, 0.16, 0.19] };
  // o : qui, nom, texte (une ou deux lignes), likes, y, brut, b (bouche), pose, fin, fond
  V.comm = (c, f, f0, o) => {
    if (f < f0 || o.fin !== undefined && f >= o.fin + 6) return; const y = o.y || 330, e = E.out4(seg(f, f0, f0 + 8)), s = o.fin === undefined ? 0 : E.in2(seg(f, o.fin, o.fin + 6)), [sx, sy] = TR.sec(f - f0 - 5, 9, 10, 5), T = Array.isArray(o.texte) ? o.texte : [o.texte], h = 216 + 66 * (T.length - 1), w = 920;
    c.save(); c.translate(540 + sx, y + sy - 700 * (1 - e) - 700 * s); c.rotate(o.brut ? 0 : lerp(0.09, o.rot === undefined ? -0.018 : o.rot, e)); const av = -w / 2 + 122;
    if (o.brut) {
      c.save(); c.shadowColor = 'rgba(0,0,0,.45)'; c.shadowBlur = 34; c.shadowOffsetY = 12; c.fillStyle = '#ffffff'; c.beginPath(); c.roundRect(-w / 2, -h / 2, w, h, 34); c.fill(); c.restore();
      c.fillStyle = '#3f9a55'; c.beginPath(); c.arc(av, 0, 74, 0, TAU); c.fill(); c.fillStyle = '#ffffff'; c.beginPath(); c.roundRect(av - 24, -46, 48, 92, 24); c.fill(); c.fillStyle = '#15131a'; c.beginPath(); c.roundRect(av - 6, -26, 36, 14, 4); c.fill();
    } else {
      V.papier(c, w, h, o.fond || C.CREAM, 5, { trait: 11, dec: 13 }); c.save(); c.beginPath(); c.arc(av, 0, 86, 0, TAU); c.fillStyle = (TR.COUL[o.qui] || [C.GREEN, C.GREEN])[1]; c.fill(); c.clip(); const q = visage[o.qui]; V.tete(c, o.qui, av + q[0] * 172, q[1] * 172, q[2], f, o.b || 0, Object.assign({ sourire: 0 }, o.pose)); c.restore(); c.beginPath(); c.arc(av, 0, 86, 0, TAU); c.strokeStyle = INK; c.lineWidth = 10; c.stroke();
    }
    const X = av + 112, y0 = -h / 2, fin = o.brut ? DOUX : 'MelTexte'; c.textAlign = 'left'; c.textBaseline = 'alphabetic'; c.fillStyle = o.brut ? '#77777f' : 'rgba(21,19,26,.62)'; c.font = '34px "' + fin + '"'; c.fillText('@' + o.nom, X, y0 + 54);
    let ta = 58; c.font = ta + 'px "' + (o.brut ? 'Inter ExtraBold' : 'MelTexte') + '"'; const lm = w / 2 - X - 34, W = Math.max(...T.map(l => c.measureText(l).width)); if (W > lm) { ta *= lm / W; c.font = ta + 'px "' + (o.brut ? 'Inter ExtraBold' : 'MelTexte') + '"'; } c.fillStyle = o.brut ? '#111114' : INK; T.forEach((l, i) => c.fillText(l, X, y0 + 118 + i * 66));
    c.fillStyle = o.brut ? '#77777f' : C.RED; coeur(c, X + 16, h / 2 - 36, 17); c.fill(); if (!o.brut) { c.strokeStyle = INK; c.lineWidth = 5; c.stroke(); } c.fillStyle = o.brut ? '#77777f' : 'rgba(21,19,26,.62)'; c.font = '32px "' + fin + '"'; c.fillText(o.likes || '', X + 46, h / 2 - 25); c.restore();
  };

  // ---------------------------------------------------------------- l'étiquette du haut, qui change à chaque cran
  V.etiquette = (c, s, f, f0, o) => { o = o || {}; if (f < f0 || o.fin !== undefined && f >= o.fin) return; const y = o.y || 178; if (o.brut) { const e = E.out4(seg(f, f0, f0 + 7)); c.save(); c.font = '44px "Inter ExtraBold"'; const w = c.measureText(s).width + 56; c.translate(540, y); c.scale(lerp(1.3, 1, e), lerp(1.3, 1, e)); c.fillStyle = 'rgba(20,20,24,.82)'; c.beginPath(); c.roundRect(-w / 2, -40, w, 80, 16); c.fill(); c.fillStyle = '#fff'; c.textAlign = 'center'; c.textBaseline = 'alphabetic'; c.fillText(s, 0, 16); c.restore(); } else V.bandeau(c, s, 540, y, o.ta || 62, f, f0, Object.assign({ rot: -0.014, fond: C.YELLOW }, o, { fin: undefined })); };
  // l'écran noir : une petite phrase penchée, une image de silence avant qu'elle tombe
  V.ecran = (c, f, f0, d, s, o) => { if (f < f0 || f >= f0 + d) return; o = o || {}; c.fillStyle = '#000'; c.fillRect(0, 0, 1080, 1920); if (s) { const T = Array.isArray(s) ? s : [s]; T.forEach((l, i) => V.mots(c, l, 540, 940 + (i - (T.length - 1) / 2) * 150, o.ta || 118, f, f0 + (o.avant === undefined ? 7 : o.avant), { rot: -0.035, k0: 1.12, trait: 0, police: o.police || 'MelTexte' })); } };

  // ---------------------------------------------------------------- le logiciel de fabrication de jeux : barre du haut, compteur d'images, panneau de réglages, souris. Aucun logo : c'est n'importe quel moteur.
  // o : fps (nombre affiché), joue (bouton lecture allumé), onglets
  V.editeur = (c, f, o) => {
    o = o || {}; c.fillStyle = '#26262a'; c.fillRect(0, 0, 1080, 108); c.fillStyle = '#3a3a40'; c.fillRect(0, 104, 1080, 4); c.font = '30px "' + DOUX + '"'; c.textBaseline = 'alphabetic'; c.textAlign = 'left';
    (o.onglets || [L('Scene', 'Scène'), L('Game', 'Jeu')]).forEach((s, i) => { const x = 24 + i * 150; c.fillStyle = i ? '#45454d' : '#33333a'; c.beginPath(); c.roundRect(x, 44, 138, 62, [12, 12, 0, 0]); c.fill(); c.fillStyle = i ? '#fff' : '#9a9aa4'; c.fillText(s, x + 24, 86); });
    [0, 1, 2].forEach(i => { const x = 540 + (i - 1) * 78 + 130; c.fillStyle = i === 0 && o.joue !== 0 ? '#3d7de0' : '#3c3c43'; c.beginPath(); c.roundRect(x - 34, 40, 68, 56, 10); c.fill(); c.fillStyle = '#e8e8ec'; c.beginPath(); if (i === 0) { c.moveTo(x - 11, 52); c.lineTo(x + 15, 68); c.lineTo(x - 11, 84); } else if (i === 1) { c.rect(x - 13, 53, 9, 30); c.rect(x + 4, 53, 9, 30); } else { c.moveTo(x - 14, 54); c.lineTo(x + 6, 68); c.lineTo(x - 14, 82); c.closePath(); c.rect(x + 9, 54, 6, 28); } c.closePath(); c.fill(); });
    if (o.fps !== undefined) { const n = Math.round(o.fps), col = n > 50 ? '#6fe08a' : n > 20 ? '#ffd23c' : '#ff4a3a', k = o.fpsK || 1; c.save(); c.translate(40, 172); c.scale(k, k); c.font = '46px "JetBrains Mono ExtraBold"'; c.lineJoin = 'round'; c.strokeStyle = 'rgba(0,0,0,.8)'; c.lineWidth = 10; c.strokeText('FPS ' + n, 0, 0); c.fillStyle = col; c.fillText('FPS ' + n, 0, 0); c.restore(); }
  };
  // le panneau de réglages ; o : cases [[nom, cochée], …], survol (numéro de la ligne), titre, y
  V.inspecteur = (c, f, f0, o) => { if (f < f0) return; const e = E.out4(seg(f, f0, f0 + 12)), n = o.cases.length, H = 132 + n * 122 + 28, y = (o.y || 700) + 900 * (1 - e); c.save(); c.translate(90, y); c.shadowColor = 'rgba(0,0,0,.6)'; c.shadowBlur = 50; c.fillStyle = '#2d2d33'; c.beginPath(); c.roundRect(0, 0, 900, H, 22); c.fill(); c.shadowBlur = 0; c.fillStyle = '#1f1f24'; c.beginPath(); c.roundRect(0, 0, 900, 96, [22, 22, 0, 0]); c.fill(); c.font = '40px "Inter ExtraBold"'; c.textBaseline = 'alphabetic'; c.textAlign = 'left'; c.fillStyle = '#e8e8ec'; c.fillText(o.titre, 38, 63);
    o.cases.forEach(([s, v], i) => { const Y = 118 + i * 122; if (o.survol === i) { c.fillStyle = '#3d5f9c'; c.beginPath(); c.roundRect(16, Y, 868, 112, 12); c.fill(); } c.fillStyle = v ? '#3d7de0' : '#17171b'; c.strokeStyle = '#7a7a86'; c.lineWidth = 5; c.beginPath(); c.roundRect(44, Y + 22, 68, 68, 12); c.fill(); c.stroke(); if (v) { c.strokeStyle = '#fff'; c.lineWidth = 11; c.lineCap = c.lineJoin = 'round'; c.beginPath(); c.moveTo(60, Y + 57); c.lineTo(74, Y + 72); c.lineTo(98, Y + 40); c.stroke(); } c.font = '56px "' + (v ? DOUX : 'Inter ExtraBold') + '"'; c.fillStyle = v ? '#b9b9c4' : '#ffffff'; c.fillText(s, 150, Y + 76); }); c.restore(); };
  V.curseur = (c, x, y, k, appui) => { c.save(); c.translate(x, y); c.scale(k * (appui ? 0.86 : 1), k * (appui ? 0.86 : 1)); c.beginPath(); [[0, 0], [0, 46], [11, 36], [19, 54], [28, 50], [20, 33], [35, 33]].forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); c.shadowColor = 'rgba(0,0,0,.5)'; c.shadowBlur = 10; c.shadowOffsetY = 4; c.fillStyle = '#fff'; c.fill(); c.shadowBlur = 0; c.shadowOffsetY = 0; c.lineWidth = 4; c.lineJoin = 'round'; c.strokeStyle = '#000'; c.stroke(); c.restore(); };
})();
