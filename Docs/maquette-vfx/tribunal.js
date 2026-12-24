// Le tribunal (24 décembre, « trop austère ») : une vraie salle d'audience à la place de la page crème.
// Le mur rouge à rayons et ses boiseries, la balance, l'horloge, la barre des accusés, le pupitre de la Taupe et la table du greffier.
//   node tribunal.js <Resources/Decors | -> [maquette.png <capture pour la barre du haut>]
// Mesures : UI/CombatScreen.VoteCards.cs (Vote…, Blank…) et CombatScreen.Toys.cs (TribunalToys : le balancier, le marteau et la tasse se posent sur ce décor).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/' + (/jpg$/.test(f) ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
const find = n => [path.join(UNITY, 'Resources/Ui', n + '.png'), path.join(UNITY, 'Art/UI', n + '.png'), path.join(UNITY, 'Resources/CardFlips', n + '.png')].find(fs.existsSync);
(async () => {
  const [out, preview, shot] = process.argv.slice(2), ext = {}, fonts = {};
  const toys = {}; for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Toys.cs'), 'utf8').split('private void TribunalToys()')[1].split('private void ')[0].matchAll(/"(jouet_\w+)", (\d+), (\d+), (\d+), (\d+)/g)) toys[m[1]] = m.slice(2, 6).map(Number);
  if (preview) {
    ext.shot = b64(shot); for (const n of ['notes_rayons', 'billet_papier', 'bulletin', 'bulletin_petit_pose', 'bulletin_petit_attente', 'flip_taupe', 'flip_rat', 'flip_crapaud', 'flip_hibou', 'flip_serpent', ...Object.keys(toys)]) { const f = find(n); if (f) ext[n] = b64(f); else console.log('absent', n); }
    for (const [k, f] of [['Titre', 'MelchisedecTitre-SemiBold.ttf'], ['Serif', 'DejaVuSerif.ttf'], ['SerifB', 'DejaVuSerif-Bold.ttf'], ['SerifI', 'DejaVuSerif-Italic.ttf']]) { const q = path.join(UNITY, 'Art/Fonts', f); if (fs.existsSync(q)) fonts[k] = 'data:font/ttf;base64,' + fs.readFileSync(q).toString('base64'); }
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, fonts, toys }) => {
    const K = window.inkKit, im = {}, INK = '#15131a', CREAM = '#efe4c8', OCHRE = '#e0a92e', GOLD2 = '#c48a1f', WALL = '#8c3328', RAY = '#963b2e', WOOD = '#6d3a26', DARK = '#53291d', LIGHT = '#85492f';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    for (const k in fonts) { const f = new FontFace(k, 'url(' + fonts[k] + ')'); await f.load(); document.fonts.add(f); }
    const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d');
    let seed = 7100; const R = () => K.rnd(seed++), box = (a, b2, w, h, col, lw) => K.shape(x, R(), [[a, b2], [a + w, b2], [a + w, b2 + h], [a, b2 + h]], col, lw);
    // le mur : de grands rayons ton sur ton, qui partent du rang des accusés
    x.fillStyle = WALL; x.fillRect(0, 0, 1920, 1080); x.fillStyle = RAY;
    for (let i = 0; i < 18; i++) { const a = i * Math.PI / 9, w = Math.PI / 22; x.beginPath(); x.moveTo(1030, 560); x.lineTo(1030 + 1700 * Math.cos(a - w), 560 + 1700 * Math.sin(a - w)); x.lineTo(1030 + 1700 * Math.cos(a + w), 560 + 1700 * Math.sin(a + w)); x.fill(); }
    // les boiseries : une cimaise et des panneaux
    K.setAmp(2.4); box(-20, 640, 1960, 260, WOOD, 7); box(-20, 622, 1960, 30, OCHRE, 6);
    for (let i = 0; i < 9; i++) box(16 + i * 214, 676, 176, 176, DARK, 4);
    // le sol : un damier vu de face
    K.setAmp(0); x.fillStyle = '#3a2230'; x.fillRect(0, 880, 1920, 200); x.fillStyle = '#4b2d3a';
    const ys = [880, 916, 968, 1040, 1130], cx = 960; for (let r = 0; r < 4; r++) for (let q = -16; q < 16; q++) if ((q + r) & 1) { const a = 100 * (1 + r * .0), k0 = .8 + (ys[r] - 880) / 260, k1 = .8 + (ys[r + 1] - 880) / 260; x.beginPath(); x.moveTo(cx + q * a * k0, ys[r]); x.lineTo(cx + (q + 1) * a * k0, ys[r]); x.lineTo(cx + (q + 1) * a * k1, ys[r + 1]); x.lineTo(cx + q * a * k1, ys[r + 1]); x.fill(); }
    K.setAmp(2.6); K.line(x, R(), [[-10, 880], [1930, 880]], 7);
    // la balance de la justice, au mur à gauche
    { const X = 180, Y = 96; K.setAmp(1.8); K.shape(x, R(), [[X - 7, Y + 12], [X + 7, Y + 12], [X + 9, Y + 172], [X - 9, Y + 172]], OCHRE, 5); K.shape(x, R(), [[X - 44, Y + 190], [X - 24, Y + 168], [X + 24, Y + 168], [X + 44, Y + 190]], OCHRE, 5);
      K.shape(x, R(), [[X - 104, Y + 40], [X, Y + 18], [X + 104, Y + 6], [X + 104, Y + 18], [X, Y + 32], [X - 104, Y + 54]], OCHRE, 5); K.blob(x, R(), X, Y + 6, 14, 14, '#c2412b', 5);
      for (const [px, py] of [[X - 98, Y + 48], [X + 98, Y + 14]]) { K.line(x, R(), [[px, py], [px - 34, py + 66]], 3.5); K.line(x, R(), [[px, py], [px + 34, py + 66]], 3.5); K.shape(x, R(), [[px - 44, py + 66], [px + 44, py + 66], [px + 26, py + 88], [px - 26, py + 88]], OCHRE, 5); }
      K.shape(x, R(), [[X - 112, Y + 112], [X - 98, Y + 86], [X - 84, Y + 112]], CREAM, 4); }
    // l'horloge : le balancier du jeu bat dans sa fenêtre
    { const [bx, by] = toys.jouet_balancier, X = bx + 20, top = by - 116; K.setAmp(2); box(X - 58, top + 26, 116, 236, WOOD, 6); K.shape(x, R(), [[X - 74, top + 30], [X, top - 6], [X + 74, top + 30]], DARK, 6); box(X - 34, by - 8, 68, 122, '#241a24', 4.5); K.blob(x, R(), X, top + 66, 40, 40, CREAM, 6);
      for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6; K.line(x, R(), [[X + 32 * Math.cos(a), top + 66 + 32 * Math.sin(a)], [X + 27 * Math.cos(a), top + 66 + 27 * Math.sin(a)]], 2.5); } K.line(x, R(), [[X, top + 66], [X, top + 42]], 4.5); K.line(x, R(), [[X, top + 66], [X + 17, top + 72]], 4, '#c2412b'); }
    // la barre des accusés : une main courante dorée, un drap ocre où s'écrivent les noms, et des balustres
    K.setAmp(2.2); for (let i = 0; i < 16; i++) { const q = 508 + i * 69.6; K.shape(x, R(), [[q - 9, 786], [q + 9, 786], [q + 13, 808], [q + 6, 832], [q + 13, 868], [q - 13, 868], [q - 6, 832], [q - 13, 808]], LIGHT, 4.5); }
    box(470, 862, 1120, 26, WOOD, 6); box(462, 666, 1136, 126, OCHRE, 7); box(450, 654, 1160, 24, LIGHT, 6);
    for (let i = 0; i < 25; i++) K.line(x, R(), [[486 + i * 45.4, 786], [486 + i * 45.4 - 5, 776]], 2.5, GOLD2);
    // le pupitre de la Taupe, sous sa carte ; le marteau se pose dessus
    { const [mx, my, mw, mh] = toys.jouet_marteau, y = my + mh - 22; box(66, y + 14, 392, 200, WOOD, 7); box(96, y + 46, 150, 130, DARK, 4); box(278, y + 46, 150, 130, DARK, 4); box(40, y - 10, 444, 32, LIGHT, 7); }
    // la table du greffier, sous la tasse
    { const [tx, ty, tw, th] = toys.jouet_tasse, y = ty + th - 14; box(tx - 74, y + 12, 270, 210, WOOD, 7); box(tx - 48, y + 44, 218, 120, DARK, 4); box(tx - 96, y - 8, 314, 28, LIGHT, 7); K.setAmp(1.4); K.shape(x, R(), [[tx - 74, y - 4], [tx - 14, y - 4], [tx - 20, y - 16], [tx - 68, y - 16]], CREAM, 4); K.shape(x, R(), [[tx - 70, y - 16], [tx - 18, y - 16], [tx - 24, y - 27], [tx - 64, y - 27]], '#c9bfa6', 4); }
    const out = { salle_tribunal: c.toDataURL() };
    if (ext.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const g = m.getContext('2d'); g.textBaseline = 'middle'; g.drawImage(c, 0, 0);
      const t = (s, px, py, sz, col, f, sp) => { g.textAlign = 'center'; g.font = sz + 'px "' + (f || 'Serif') + '"'; g.letterSpacing = (sp || 0) + 'px'; g.fillStyle = col || INK; g.fillText(s, px, py); };
      const card = (n, cx, cy, w, h, r) => { g.save(); g.translate(cx, cy); g.rotate(r * Math.PI / 180); g.fillStyle = 'rgba(21,19,26,.3)'; g.fillRect(-w / 2 + 10, -h / 2 + 12, w, h); const i = im[n]; g.drawImage(i, 0, 0, i.width / 9, i.height / 6, -w / 2, -h / 2, w, h); g.restore(); };
      t('Le tribunal', 960, 124, 66, CREAM, 'Titre'); t('Qui Melchisédech habite-t-il ? Pose ta fiche sur un nom,', 960, 192, 25, CREAM); t('ou glisse-la blanche. Vote secret.', 960, 226, 25, CREAM);
      t('Bulletins : 1 / 4', 910, 296, 21, '#f0c04a', 'SerifB', 1); for (let i = 0; i < 4; i++) g.drawImage(im[i ? 'bulletin_petit_attente' : 'bulletin_petit_pose'], 1062 + i * 30, 286, 26, 19);
      for (const k in toys) if (im[k]) g.drawImage(im[k], ...toys[k]);
      card('flip_taupe', 262, 560, 310, 484, 1.2);
      ['rat', 'crapaud', 'hibou', 'serpent'].forEach((n, i) => { const X = 1030 + (i - 1.5) * 270; card('flip_' + n, X, 565, 200, 312, i % 2 ? .7 : -.6); t(i === 2 ? 'toi' : ['Le Rat', 'Le Crapaud', '', 'Le Serpent'][i], X, 751, 21, INK, i === 2 ? 'SerifI' : 'SerifB'); });
      g.save(); g.translate(1725, 565); g.rotate(.8 * Math.PI / 180); g.fillStyle = INK; g.fillRect(-118, -138, 236, 276); g.fillStyle = '#efe4c8'; g.fillRect(-113, -133, 226, 266); g.fillStyle = INK; g.fillRect(-75, -77, 150, 14); t('FICHE BLANCHE', 0, 40, 18, INK, 'SerifB', 1); t("tu n'accuses personne", 0, 74, 17); g.restore();
      g.drawImage(im.bulletin, 1030 - .5 * 270 + 18 - 56, 605 - 38, 112, 76);
      g.drawImage(im.billet_papier, 1030 - 268, 960 - 62, 536, 124); g.textAlign = 'left'; t('Toujours deux suspects', 1030, 934, 26, INK, 'SerifB'); t('Les vraies pistes laissent toujours deux suspects :', 1030, 968, 18, '#4a4038'); t('le possédé et un innocent.', 1030, 992, 18, '#4a4038');
      g.drawImage(im.shot, 0, 0, im.shot.width, im.shot.height * 64 / 1080, 0, 0, 1920, 64); out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, fonts, toys });
  await b.close();
  for (const [n, u] of Object.entries(files)) { const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') fs.writeFileSync(preview, data); else if (out !== '-') fs.writeFileSync(path.join(out, n + '.png'), data); }
})();
