// Les nouvelles de l'étage sur la scène de théâtre (24 décembre) : « La Porte a changé de place », « La table a été détournée », « Les enveloppes », « La Nuit tombe ».
//   Dessins : nouvelle_porte (elle s'enfuit sur ses deux jambes), nouvelle_poteau, nouvelle_enveloppes, nouvelle_nuit (NwArt x NwArt, à 1,5). Mesures Nw… et Ce… lues dans UI/CombatScreen.NewsStage.cs.
//   node nouvelles.js <Resources/Ui | -> [maquette.png <capture> <porte | detour | enveloppes | nuit>]
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), os = require('os');
const UI = path.resolve(__dirname, '../../Unity/Assets/_Project/Scripts/UI'), COTE = +fs.readFileSync(path.join(UI, 'CombatScreen.NewsStage.cs'), 'utf8').match(/NwArt = (\d+)f/)[1];
const dessine = async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message)); await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const r = await p.evaluate(COTE => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#efe4c8', ROUGE = '#c2412b', OCRE = '#e0ac35', BLEU = '#2b4f8f', BOIS = '#8a5a33', res = {}; let s = 8000;
    const mk = (n, fn) => { const c = document.createElement('canvas'); c.width = c.height = COTE * 1.5; const x = c.getContext('2d'); x.scale(COTE * 1.5 / 640, COTE * 1.5 / 640); K.setAmp(2); fn(x); res[n] = c.toDataURL(); };
    const f = (x, pts, col, lw) => K.shape(x, K.rnd(s++), pts, col, lw === undefined ? 7 : lw), o = (x, cx, cy, rx, ry, col, lw) => K.blob(x, K.rnd(s++), cx, cy, rx, ry, col, lw === undefined ? 6 : lw), l = (x, pts, w, col) => K.line(x, K.rnd(s++), pts, w || 6, col || INK, 1.4);
    const nuage = (x, cx, cy, k, col) => { const q = [[-58, 22]]; [[-34, 6, 22], [-6, -12, 28], [28, 4, 23]].forEach(([u, v, r], n) => { for (let i = 0; i <= 8; i++) { const a = Math.PI * (1.05 + i * .115) + (n === 0 ? -.15 : n === 2 ? .12 : 0); q.push([u + r * Math.cos(a), v + r * Math.sin(a)]); } }); q.push([54, 22]); f(x, q.map(([u, v]) => [cx + u * k, cy + v * k]), col || CREAM, 5.5); };
    mk('nouvelle_porte', x => {
      // la place vide : un cadre, et le noir derrière
      l(x, [[18, 566], [622, 560]], 8);
      f(x, [[34, 226], [196, 218], [200, 562], [30, 564]], BOIS); f(x, [[60, 252], [170, 246], [172, 562], [58, 564]], INK, 4); K.almond(x, K.rnd(8801), 96, 372, 17, 11, OCRE, 0, 1); K.almond(x, K.rnd(8802), 140, 370, 17, 11, OCRE, 0, 1);
      nuage(x, 232, 536, .9); nuage(x, 288, 556, .6); [[214, 300, 262, 296], [220, 350, 286, 346], [212, 402, 258, 400]].forEach(([a, b, c, d]) => l(x, [[a, b], [c, d]], 6));
      // la porte qui file, penchée, ses jambes en chausses rouges
      x.save(); x.translate(438, 300); x.rotate(.16);
      l(x, [[-34, 170], [-70, 214], [-118, 200]], 24); l(x, [[-34, 170], [-70, 214], [-118, 200]], 13, ROUGE); f(x, [[-112, 180], [-146, 172], [-150, 212], [-120, 218]], INK, 4);
      l(x, [[44, 170], [84, 206], [70, 250]], 24); l(x, [[44, 170], [84, 206], [70, 250]], 13, ROUGE); f(x, [[56, 240], [116, 240], [120, 262], [56, 264]], INK, 4);
      f(x, [[-94, -190], [92, -190], [96, 180], [-92, 182]], OCRE, 9); f(x, [[-66, -162], [64, -162], [66, -44], [-64, -42]], '#c9912a', 5); f(x, [[-64, 40], [66, 38], [68, 152], [-64, 154]], '#c9912a', 5);
      K.almond(x, K.rnd(8810), 0, -102, 42, 27, ROUGE, 0, 1); l(x, [[-44, -140], [-14, -150]], 7); l(x, [[44, -140], [14, -150]], 7);
      o(x, 68, 0, 13, 13, ROUGE); l(x, [[-52, 6], [-22, -2], [4, 8]], 6);
      x.restore();
      // elle a chaud
      [[352, 92, -.5], [320, 150, -.9], [392, 62, -.1]].forEach(([a, b, q]) => { x.save(); x.translate(a, b); x.rotate(q); f(x, [[0, -20], [10, 4], [0, 14], [-10, 4]], '#cfe0ee', 4); x.restore(); }); });
    mk('nouvelle_poteau', x => { l(x, [[60, 606], [580, 602]], 8); f(x, [[296, 30], [344, 30], [348, 604], [292, 604]], BOIS, 8); [[306, 92, 308, 180], [330, 260, 328, 360], [310, 430, 312, 540]].forEach(([a, b, c, d]) => l(x, [[a, b], [c, d]], 3)); f(x, [[286, 34], [320, 4], [354, 34]], ROUGE, 6);
      f(x, [[238, 606], [262, 560], [300, 572], [342, 556], [384, 570], [404, 606]], '#6f8f66', 6); });
    mk('nouvelle_enveloppes', x => {
      // la porte d'une chambre, et ce qu'on a glissé dessous
      f(x, [[176, 24], [464, 20], [468, 400], [172, 402]], '#5b2f36', 9); f(x, [[206, 54], [306, 52], [306, 196], [206, 198]], '#7a3f43', 5); f(x, [[334, 52], [434, 52], [434, 196], [334, 196]], '#7a3f43', 5); f(x, [[206, 230], [306, 230], [306, 370], [206, 372]], '#7a3f43', 5); f(x, [[334, 230], [434, 230], [434, 370], [334, 370]], '#7a3f43', 5);
      o(x, 440, 214, 13, 13, OCRE); f(x, [[284, 96], [356, 94], [356, 134], [284, 136]], OCRE, 5); K.almond(x, K.rnd(8820), 320, 115, 24, 13, ROUGE, 0, 1); f(x, [[176, 392], [464, 390], [464, 410], [176, 412]], INK, 0); l(x, [[14, 412], [626, 408]], 8);
      const env = (cx, cy, a, k) => { x.save(); x.translate(cx, cy); x.rotate(a); x.scale(k, k); f(x, [[-112, -66], [112, -66], [112, 70], [-112, 70]], CREAM, 7 / k); l(x, [[-110, -64], [0, 22], [110, -64]], 6 / k); o(x, 0, 20, 27, 26, ROUGE, 5 / k); K.almond(x, K.rnd(8821), 0, 20, 15, 9, OCRE, 0, 1); x.restore(); };
      const sou = (cx, cy) => { o(x, cx, cy + 5, 25, 15, '#b8861f', 5); o(x, cx, cy, 25, 15, OCRE, 5); };
      env(160, 470, -.26, .84); env(478, 478, .22, .84); env(322, 520, -.04, 1.08); [[70, 566], [112, 588], [536, 574], [582, 548], [566, 604]].forEach(q => sou(...q)); });
    mk('nouvelle_nuit', x => {
      // la lune ouvre l'œil au-dessus de l'échelle
      const pts = []; for (let i = 0; i < 24; i++) { const a = i * Math.PI / 12, q = i % 2 ? 214 : 268; pts.push([320 + q * Math.cos(a), 270 + q * Math.sin(a)]); } f(x, pts, '#8fb0de', 8); o(x, 320, 270, 184, 184, CREAM, 0); x.save(); x.beginPath(); x.arc(320, 270, 184, 0, 7); x.clip(); x.fillStyle = '#c9b98f'; x.beginPath(); x.arc(320, 270, 200, 0, 7); x.arc(372, 236, 196, 0, 7, true); x.fill('evenodd'); x.restore(); o(x, 320, 270, 184, 184, null, 8); [[404, 366, 19], [300, 392, 12], [446, 306, 10]].forEach(([a, b, q]) => o(x, a, b, q, q * .85, '#d9ccab', 4));
      K.almond(x, K.rnd(8830), 320, 262, 112, 66, ROUGE, 0, 1); [[-88, -66, -112, -92], [-40, -84, -52, -118], [12, -88, 12, -122], [62, -78, 78, -110], [100, -54, 126, -76]].forEach(([a, b, c, d]) => l(x, [[320 + a, 262 + b], [320 + c, 262 + d]], 7));
      nuage(x, 118, 470, 1.7); nuage(x, 520, 486, 1.9); nuage(x, 316, 532, 1.6); [[60, 90], [590, 120], [570, 330], [44, 300]].forEach(([a, b]) => { const q = []; for (let i = 0; i < 8; i++) { const t = i * Math.PI / 4, w = i % 2 ? 6 : 19; q.push([a + w * Math.cos(t), b + w * Math.sin(t)]); } f(x, q, CREAM, 4); }); });
    return res;
  }, COTE); await b.close(); return r; };
(async () => {
  const [out, sortie, capture, quoi = 'porte'] = process.argv.slice(2), r = await dessine(), d = out === '-' ? fs.mkdtempSync(path.join(os.tmpdir(), 'nouvelles-')) : path.resolve(out);
  for (const k in r) fs.writeFileSync(path.join(d, k + '.png'), Buffer.from(r[k].split(',')[1], 'base64')); if (!sortie) return;
  const Q = { porte: [2, 'La Porte a changé de place', 'SABOTAGE', '#5d4585', ["En un clin d'œil, la Porte de l'étage est partie loin de sa place : le possédé l'a voulu. Qui est-ce ? Personne ne le sait.", "Toutes les annonces d'avant ne valent plus rien. Le Chef relira la boule.", "Il ne pourra plus le faire avant l'étage suivant."], 'nouvelle_porte'],
    detour: [3, 'La table a été détournée', 'SABOTAGE', '#5d4585', ["La table partait à l'est. Elle se retrouve au nord.", "Le possédé l'a voulu. Qui est-ce ? Personne ne le sait.", "Il ne pourra plus le faire avant l'étage suivant."], 'nouvelle_poteau'],
    enveloppes: [1, 'Les enveloppes', 'CAROLE HOTEL', '#a8321f', ['Au Carole Hotel, des enveloppes ont glissé sous les portes. Les pièces sont arrivées aussitôt.', 'Le Crapaud a reçu 50 pièces.', 'Personne ne sait qui les a glissées. Un cadeau, un pot-de-vin, ou un piège : à vous de voir.'], 'nouvelle_enveloppes'],
    nuit: [0, 'La Nuit tombe', 'TROP DE PAS', '#a8321f', ['Vous avez fait trop de pas : le gardien de la Porte vient à vous.', 'Il a eu le temps de se préparer : +20 % de PV.'], 'nouvelle_nuit'] }[quoi];
  await require('./outils/theatre')({ sortie, capture, mesures: ['CoupStage', 'NewsStage'], images: { art: path.join(d, Q[5] + '.png'), est: 'panneau_dir_1', barre: 'panneau_dir_barre_1', nord: 'panneau_dir_0', nordr: 'panneau_dir_rouge_0' }, donnees: [Q, quoi], dessin: (g, [[hue, titre, tete, col, lignes], quoi]) => {
    const { x, C, im } = g, k = im.capture.width / 1920; g.scene(hue, C.CeCardY); x.drawImage(im.capture, 200 * k, 1014 * k, 1520 * k, 66 * k, 200, 1014, 1520, 66);
    x.drawImage(g.teinte(im.ruban_titre, '#e0ac35'), 960 - C.NwRibW / 2, C.CeRibY - 52, C.NwRibW, 104); g.t(titre, 960, C.CeRibY + 3, 48, g.INK, 'Titre'); x.drawImage(im.art, C.NwX - C.NwArt / 2, C.NwY - C.NwArt / 2, C.NwArt, C.NwArt);
    if (quoi === 'detour') [[C.NwSign1, im.est, im.barre, 'EST', 1, 'LA TABLE VOULAIT'], [C.NwSign2, im.nord, im.nordr, 'NORD', 0, 'ELLE EST PARTIE']].forEach(([dy, a, b, s, d, cap]) => { const w = (d ? 280 : 230) * C.NwSignK, h = 76 * C.NwSignK, cy = C.NwY + dy; x.drawImage(a, C.NwX - w / 2, cy - h / 2, w, h); x.globalAlpha = d ? .45 : 1; x.drawImage(b, C.NwX - w / 2, cy - h / 2, w, h); x.globalAlpha = 1; g.t(s, C.NwX - (d ? 17 * C.NwSignK : 0), cy + (d ? 0 : 11 * C.NwSignK), 26 * C.NwSignK, d ? g.INK : g.ROUGE, 'SerifB', 4); x.drawImage(g.teinte(im.ruban_titre, '#efe4c8'), C.NwX - 170, cy - h / 2 - 46, 340, 44); g.t(cap, C.NwX, cy - h / 2 - 25, 19, g.INK, 'SerifB', 1); });
    const L = C.CeSheetX - C.CeSheetW / 2, T = C.CeSheetY - C.CeSheetH / 2; g.feuille(L, T, C.CeSheetW, C.CeSheetH, C.CeBand, col, '', 30); g.t(tete, C.CeSheetX, T + C.CeBand / 2, 30, '#efe4c8', 'SerifB', 3);
    x.font = '27px "Serif"'; x.letterSpacing = '0px'; const w = C.CeSheetW - 96, o = []; lignes.forEach((p, i) => { if (i) o.push(null); let l = ''; p.split(' ').forEach(q => { const n = (l + ' ' + q).trim(); if (x.measureText(n).width > w) { o.push(l); l = q; } else l = n; }); o.push(l); });
    const H = o.reduce((a, q) => a + (q === null ? 26 : 34), 0); let y = T + C.CeBand + 14 + (C.CeTextH - H) / 2 + 17; o.forEach(q => { if (q === null) y += 26; else { g.t(q, C.CeSheetX, y, 27, g.INK, 'Serif'); y += 34; } }); g.bouton('CONTINUER', C.CeSheetX, T + C.CeSheetH - 58, 320, 76, 26, true); } });
})();
