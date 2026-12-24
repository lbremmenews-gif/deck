// Les réglages en trois pages (24 décembre) : la feuille, neuf vignettes, le haut-parleur.
//   feuille_reglages 1320 x 880 : la feuille du Livre (1240 x 800 de papier, 40 px de marge pour l'ombre), même trait que feuille_avis (notes.js).
//   bandeau_reglages 1240 x 116 : le bandeau du titre, en gris clair ; le jeu le teinte à la couleur de la page (codes de triche : cobalt).
//   reglage_<réglage> 200 x 200, montrées en 100 : fond rouge pour le Son, vert pour le Jeu, bleu pour l'Image ; reglage_hp et reglage_hp_coupe 112 x 112.
//   node reglages.js <Resources/Ui | -> [maquette.png <page 0 à 3> <capture de l'accueil ou du combat> [en, es, it, de, ru ou zh : les mots traduits]]
// La page 3 est LANGUE : les noms des langues sont lus dans Rules/Runtime/Loc.cs. Dit aussi les mots trop larges pour leur place.
// Mesures (Sd…), noms, explications et choix : lus dans UI/SettingsDesk.cs.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, pageArg = '0', shot, lang = 'fr'] = process.argv.slice(2), C = {}, ext = { paper: b64(path.join(HERE, 'outils/papier.png')) };
  if (!outU) { console.log('usage : node reglages.js <Resources/Ui | -> [maquette.png <page> <capture>]'); process.exit(1); }
  const cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/SettingsDesk.cs'), 'utf8'); for (const m of cs.matchAll(/\b(Sd\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const rows = [...cs.slice(cs.indexOf('Rows =')).matchAll(/^\s+"([^"|]+)\|([^"|]*)\|([^"|]*)\|([^"]*)",$/gm)].map(m => m.slice(1, 5)), pages = [...(/Pages = \{ ([^}]*) \}/.exec(cs)[1]).matchAll(/"([^"]+)"/g)].map(m => m[1]);
  const names = [...(/Names = \{ ([^}]*) \}/.exec(fs.readFileSync(path.join(UNITY, 'Scripts/Rules/Runtime/Loc.cs'), 'utf8'))[1]).matchAll(/"([^"]+)"/g)].map(m => m[1]);
  const said = lang === 'fr' ? {} : Object.fromEntries(fs.readFileSync(path.join(UNITY, 'Resources/Loc/' + lang + '.txt'), 'utf8').split('\n').filter(l => l[0] !== '#' && l.includes('\t')).map(l => l.split('\t')));
  if (rows.length !== 9) throw new Error('réglages lus : ' + rows.length);
  if (preview) { ext.shot = b64(shot); for (const n of ['onglet_papier', 'notes_trait']) ext[n] = b64(path.join(UNITY, 'Resources/Ui/' + n + '.png')); for (const n of ['onglet_jaune', 'onglet_creme', 'bouton_creme', 'bouton_jaune']) ext[n] = b64(path.join(UNITY, 'Art/UI/' + n + '.png')); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'Art/Fonts/DejaVuSerif.ttf', SerifB: 'Art/Fonts/DejaVuSerif-Bold.ttf', Zh: 'Resources/Loc/Polices/chinois.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"', 'A中'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, C, rows, pages, page, preview, names, said, lang }) => {
    const low = Object.fromEntries(Object.entries(said).map(q => [q[0].toUpperCase(), q[1]])), T = s => said[s] || (low[s] ? low[s].toUpperCase() : s); // comme Loc : « RETOUR » trouve « Retour »
    const K = window.inkKit, { INK, CREAM, RED, GREEN, BLUE, YELLOW } = K, im = {}, res = {};
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };
    const M = 40, W = C.SdW, H = C.SdH;
    mk('feuille_reglages', W + 2 * M, H + 2 * M, 1, c => {
      const r = K.rnd(9701), edge = [[M, M], [M + W, M], [M + W, M + H], [M, M + H]]; K.setAmp(1.6);
      c.save(); c.shadowColor = 'rgba(8,5,3,0.55)'; c.shadowBlur = 30; c.shadowOffsetY = 12; K.shape(c, K.rnd(9701), edge, '#e9dfc6', 0); c.restore();
      c.save(); K.wobblyPath(c, edge, K.rnd(9701), 1.6, true); c.clip(); c.drawImage(im.paper, 200, 60, 1500, 1000, 0, 0, W + 2 * M, H + 2 * M); c.fillStyle = 'rgba(247,236,208,0.4)'; c.fillRect(0, 0, W + 2 * M, H + 2 * M);
      const g = c.createRadialGradient(M + W / 2, M + H / 2, H * 0.35, M + W / 2, M + H / 2, Math.hypot(W, H) * 0.56); g.addColorStop(0, 'rgba(120,84,40,0)'); g.addColorStop(1, 'rgba(120,84,40,0.2)'); c.fillStyle = g; c.fillRect(0, 0, W + 2 * M, H + 2 * M); c.restore();
      K.shape(c, K.rnd(9701), edge, null, 4.5); const a = 16, co = 58; K.line(c, r, [[M + a, M + a], [M + W - a, M + a], [M + W - a, M + H - a], [M + a, M + H - a], [M + a, M + a]], 1.5, INK, 1);
      [[M + a, M + a, 1, 1], [M + W - a, M + a, -1, 1], [M + W - a, M + H - a, -1, -1], [M + a, M + H - a, 1, -1]].forEach(q => { K.shape(c, r, [[q[0], q[1]], [q[0] + q[2] * co, q[1]], [q[0], q[1] + q[3] * co]], YELLOW, 2.4); K.blob(c, r, q[0] + q[2] * co * 0.27, q[1] + q[3] * co * 0.27, 5, 5, RED, 1.8); }); K.setAmp(2.2);
    });
    mk('bandeau_reglages', W + 8, C.SdBandH + 8, 1, c => {
      const w = W, h = C.SdBandH, edge = [[4, 4], [4 + w, 4], [4 + w, 4 + h], [4, 4 + h]], cx = 4 + w / 2, cy = 4 + h * 0.52; K.setAmp(1.4); K.shape(c, K.rnd(9702), edge, '#dcdcdc', 0);
      c.save(); K.wobblyPath(c, edge, K.rnd(9702), 1.4, true); c.clip(); c.fillStyle = '#ffffff';
      for (let i = 0; i < 26; i++) { const a = i * Math.PI / 13 + 0.06, d = Math.PI / 26; c.beginPath(); c.moveTo(cx, cy); c.lineTo(cx + 900 * Math.cos(a), cy + 900 * Math.sin(a)); c.lineTo(cx + 900 * Math.cos(a + d), cy + 900 * Math.sin(a + d)); c.fill(); }
      c.restore(); K.shape(c, K.rnd(9702), edge, null, 4.5); K.setAmp(2.2);
    });
    // ---------- les vignettes, dans un carré de 100
    const tile = (id, bg, seed, fn) => mk('reglage_' + id, 100, 100, 2, c => { K.setAmp(1); const r = K.rnd(seed), e = [[5, 5], [95, 5], [95, 95], [5, 95]]; K.shape(c, K.rnd(seed), e, bg, 0); c.save(); K.wobblyPath(c, e, K.rnd(seed), 1, true); c.clip(); fn(c, r); c.restore(); K.shape(c, K.rnd(seed), e, null, 4); K.setAmp(2.2); });
    const eye = (c, r, x, y, w, h, iris) => { K.almond(c, r, x, y, w, h, CREAM, 2.6, false, 1); K.blob(c, r, x, y, h * 0.72, h * 0.72, iris, 0); K.blob(c, r, x, y, h * 0.3, h * 0.42, INK, 0); };
    const rays = (c, x, y, n, a) => { c.save(); c.globalAlpha = a; c.fillStyle = CREAM; for (let i = 0; i < n; i++) { const q = i * 2 * Math.PI / n, d = Math.PI / n * 0.9; c.beginPath(); c.moveTo(x, y); c.lineTo(x + 120 * Math.cos(q), y + 120 * Math.sin(q)); c.lineTo(x + 120 * Math.cos(q + d), y + 120 * Math.sin(q + d)); c.fill(); } c.restore(); };
    const R = '#c2412b', V = '#4f7d55', B = '#2b4f8f';
    tile('musique', R, 9710, (c, r) => { rays(c, 50, 50, 12, 0.12); K.shape(c, r, [[38, 24], [76, 16], [76, 30], [43, 37], [43, 68], [38, 68]], CREAM, 2.6); K.shape(c, r, [[71, 28], [76, 28], [76, 60], [71, 60]], CREAM, 2.6); eye(c, r, 33, 70, 15, 10, YELLOW); eye(c, r, 66, 62, 15, 10, YELLOW); });
    tile('bruitages', R, 9711, (c, r) => { rays(c, 50, 48, 12, 0.12); K.shape(c, r, [[50, 20], [62, 25], [68, 40], [70, 58], [79, 68], [21, 68], [30, 58], [32, 40], [38, 25]], YELLOW, 3); K.blob(c, r, 50, 17, 5, 5, YELLOW, 2.6); K.blob(c, r, 50, 74, 7, 7, INK, 0); K.line(c, r, [[19, 34], [13, 44], [19, 54]], 3, CREAM, 1); K.line(c, r, [[81, 34], [87, 44], [81, 54]], 3, CREAM, 1); K.line(c, r, [[41, 34], [39, 52]], 2.6, CREAM, 1); });
    tile('lecteur', R, 9712, (c, r) => { rays(c, 50, 34, 14, 0.14); eye(c, r, 50, 32, 21, 13, BLUE); K.shape(c, r, [[50, 60], [32, 53], [13, 57], [13, 84], [32, 80], [50, 87]], CREAM, 3); K.shape(c, r, [[50, 60], [68, 53], [87, 57], [87, 84], [68, 80], [50, 87]], CREAM, 3); [[64, 61], [71, 68]].forEach(q => { K.line(c, r, [[20, q[0]], [43, q[0] + 3]], 1.6, INK, 1); K.line(c, r, [[57, q[0] + 3], [80, q[0]]], 1.6, INK, 1); }); });
    tile('salem', V, 9713, (c, r) => { rays(c, 50, 56, 12, 0.1); K.shape(c, r, [[24, 20], [40, 34], [60, 34], [76, 20], [80, 52], [72, 74], [50, 83], [28, 74], [20, 52]], '#17141c', 3); K.shape(c, r, [[28, 29], [37, 37], [29, 41]], RED, 0); K.shape(c, r, [[72, 29], [63, 37], [71, 41]], RED, 0); [37, 63].forEach(x => { K.almond(c, r, x, 54, 10, 8, YELLOW, 0, false, 1); K.blob(c, r, x, 54, 2.2, 7, INK, 0); }); K.shape(c, r, [[46, 65], [54, 65], [50, 70]], RED, 0); [[-1, 0], [1, 0]].forEach(q => [66, 71].forEach((y, i) => K.line(c, r, [[50 + q[0] * 14, y], [50 + q[0] * 40, y - 3 + i * 7]], 1.5, CREAM, 1))); });
    tile('clavier', V, 9714, (c, r) => { rays(c, 50, 50, 12, 0.1); K.shape(c, r, [[17, 27], [83, 27], [87, 84], [13, 84]], '#c9b88c', 3); K.shape(c, r, [[24, 20], [76, 20], [78, 68], [22, 68]], CREAM, 3); c.font = '36px SerifB'; c.fillStyle = INK; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('E', 50, 45); });
    tile('vitesse', V, 9715, (c, r) => { rays(c, 50, 50, 12, 0.1); K.shape(c, r, [[35, 26], [65, 26], [64, 38], [53, 50], [64, 62], [65, 74], [35, 74], [36, 62], [47, 50], [36, 38]], CREAM, 3); K.shape(c, r, [[39, 35], [61, 35], [50, 48]], YELLOW, 0); K.shape(c, r, [[38, 72], [50, 58], [62, 72]], YELLOW, 0); K.shape(c, r, [[29, 17], [71, 17], [71, 26], [29, 26]], RED, 3); K.shape(c, r, [[29, 74], [71, 74], [71, 83], [29, 83]], RED, 3); [[36, 8], [50, 14], [64, 8]].forEach(q => { K.line(c, r, [[8, q[0]], [8 + q[1], q[0]]], 3, CREAM, 1); K.line(c, r, [[92 - q[1], q[0]], [92, q[0]]], 3, CREAM, 1); }); });
    tile('affichage', B, 9716, (c, r) => { rays(c, 50, 50, 12, 0.12); K.line(c, r, [[38, 10], [50, 26], [64, 9]], 3, INK, 1); K.shape(c, r, [[13, 26], [87, 26], [87, 78], [13, 78]], YELLOW, 3.2); K.shape(c, r, [[20, 33], [70, 33], [70, 71], [20, 71]], CREAM, 2.6); eye(c, r, 45, 52, 19, 12, RED); K.blob(c, r, 78.5, 42, 3.4, 3.4, RED, 2); K.blob(c, r, 78.5, 56, 3.4, 3.4, RED, 2); K.line(c, r, [[26, 78], [21, 89]], 4, INK, 1); K.line(c, r, [[74, 78], [79, 89]], 4, INK, 1); });
    tile('secousses', B, 9717, (c, r) => { rays(c, 50, 50, 12, 0.12); const card = (a, dx, f, lw, al) => { c.save(); c.globalAlpha = al; c.translate(50 + dx, 50); c.rotate(a); K.shape(c, K.rnd(9730), [[-18, -29], [18, -29], [18, 29], [-18, 29]], f, lw); c.restore(); }; card(-0.32, -13, '#8fa6cf', 2.4, 0.7); card(0.34, 13, '#8fa6cf', 2.4, 0.7); card(0.05, 0, CREAM, 3, 1); K.shape(c, r, [[54, 26], [40, 53], [49, 53], [45, 75], [61, 45], [51, 45]], RED, 2.4); [[12, 20], [88, 20], [12, 80], [88, 80]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[0] + (50 - q[0]) * 0.2, q[1] + (50 - q[1]) * 0.2]], 3, CREAM, 1)); });
    tile('effets', B, 9718, (c, r) => { rays(c, 50, 50, 16, 0.14); K.rays(c, r, 50, 50, 29, 44, 38, 14, YELLOW, RED, 1.8); K.blob(c, r, 50, 50, 28, 28, CREAM, 3); c.save(); c.globalCompositeOperation = 'multiply'; [[43, 45, '#e0ac35'], [57, 45, '#c2412b'], [50, 57, '#5a86c9']].forEach(q => K.blob(c, r, q[0], q[1], 12, 12, q[2], 0)); c.restore(); });
    const hp = (name, off) => mk(name, 56, 56, 2, c => { const r = K.rnd(9740); K.setAmp(0.8); K.shape(c, r, [[7, 21], [16, 21], [29, 9], [29, 47], [16, 35], [7, 35]], off ? '#b9ad92' : YELLOW, 3); if (off) { K.line(c, r, [[36, 20], [50, 36]], 4, RED, 1); K.line(c, r, [[50, 20], [36, 36]], 4, RED, 1); } else { K.line(c, r, [[36, 20], [39, 28], [36, 36]], 3, INK, 1); K.line(c, r, [[43, 14], [48, 28], [43, 42]], 3, INK, 1); } K.setAmp(2.2); });
    hp('reglage_hp', false); hp('reglage_hp_coupe', true);
    if (preview) mk('apercu', 1920, 1080, 1, x => {
      x.drawImage(im.shot, 0, 0, 1920, 1080); x.textBaseline = 'middle';
      const font = (s, b) => x.font = s + 'px "' + (b ? 'SerifB' : 'Serif') + '", Zh', txt = (s, px, py, sz, col, bold, al, sp = 0, it) => { font(sz, bold); if (it) x.font = 'italic ' + x.font; x.letterSpacing = (sp * sz / 100) + 'px'; x.fillStyle = col; x.textAlign = al || 'left'; x.fillText(s, px, py); const w = x.measureText(s).width; x.letterSpacing = '0px'; return w; };
      const X = 960, Y = 540, pic = (i, cx, cy, w, h) => x.drawImage(i, X + cx - w / 2, Y + cy - h / 2, w, h); pic(res.feuille_reglages, 0, 0, W + 80, H + 80);
      const tint = (img, col) => { const c = document.createElement('canvas'); c.width = img.width; c.height = img.height; const y = c.getContext('2d'); y.drawImage(img, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, c.width, c.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(img, 0, 0); return c; };
      const bandY = -H / 2 + C.SdBandH / 2; pic(tint(res.bandeau_reglages, ['#c2412b', '#4f7d55', '#2b4f8f', '#b87a1e'][page]), 0, bandY, W + 8, C.SdBandH + 8);
      x.lineJoin = 'round'; x.lineWidth = 9; x.strokeStyle = INK; font(46, 1); x.letterSpacing = '3.7px'; x.textAlign = 'center'; x.strokeText(T('RÉGLAGES'), X, Y + bandY + 2); x.letterSpacing = '0px'; txt(T('RÉGLAGES'), X, Y + bandY + 2, 46, CREAM, 1, 'center', 8);
      const slice = (img, SX, SY, w0, h0, bd) => { const d = bd / 2, w = img.width, h = img.height, sx = [0, bd, w - bd, w], sy = [0, bd, h - bd, h], dx = [SX, SX + d, SX + w0 - d, SX + w0], dy = [SY, SY + d, SY + h0 - d, SY + h0]; for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) x.drawImage(img, sx[i], sy[j], sx[i + 1] - sx[i], sy[j + 1] - sy[j], dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]); };
      const tab = i => { const on = i === page, cx = X + (i - (pages.length - 1) / 2) * (C.SdTabW - 8), h = on ? C.SdTabH + 10 : C.SdTabH - 4, bot = Y + C.SdLineY + (on ? 5 : 1); slice(on ? im.onglet_papier : tint(im.onglet_papier, 'rgb(224,212,186)'), cx - C.SdTabW / 2, bot - h, C.SdTabW, h, 40); if (on) { x.fillStyle = [R, V, B, '#e0ac35'][i]; x.fillRect(cx - (C.SdTabW - 34) / 2, bot - h + 9, C.SdTabW - 34, 6); } if (txt(T(pages[i]), cx, bot - h / 2 + (on ? 4 : 0), 26, on ? INK : '#453d33', on, 'center', 4) > C.SdTabW - 24) console.log('onglet trop large', T(pages[i])); };
      pages.map((_, i) => i).filter(i => i !== page).forEach(tab); x.fillStyle = INK; x.fillRect(X - (W - 120) / 2, Y + C.SdLineY - 1.5, W - 120, 3); tab(page);
      if (page === 3) names.forEach((n, k) => { const alone = k === names.length - 1 && k % 2 === 0, w = 400, cx = alone ? 0 : (k % 2 ? 0.5 : -0.5) * (w + 40), y = C.SdLineY + 76 + (k >> 1) * 100; pic(k === ['fr', 'en', 'es', 'it', 'de', 'ru', 'zh'].indexOf(lang) ? im.bouton_jaune : im.bouton_creme, cx, y, w, 84); txt(n, X + cx - 3, Y + y - 5, 28, INK, 1, 'center', 1); });
      else for (let r = 0; r < 3; r++) {
        const [id, name, hint, ch] = rows[page * 3 + r].map((q, i) => i && i < 3 ? T(q) : q), y = C.SdRowY + r * C.SdRowStep; if (r) { x.globalAlpha = 0.35; pic(im.notes_trait, 0, y - C.SdRowStep / 2, W - 130, 6); x.globalAlpha = 1; }
        pic(res['reglage_' + id], C.SdIconX, y, C.SdIcon, C.SdIcon); if (txt(name, X + C.SdNameX, Y + y - 17, 28, INK, 1, 'left', 2) > C.SdNameW) console.log('nom trop long', name); const hw = txt(hint, X + C.SdNameX, Y + y + 21, 20, '#4f463b', 0, 'left', 0, 1); if (hw > C.SdNameW) console.log('trop long', hint);
        if (!ch) { const on = id === 'musique' ? 7 : 4; pic(res.reglage_hp, C.SdChoiceX + 26, y, 56, 56); for (let s = 1; s <= 10; s++) { const h = 20 + s * 3.4, cx = X + C.SdChoiceX + 50 + s * 36, cy = Y + y + (54 - h) / 2; x.fillStyle = INK; x.fillRect(cx - 15, cy - h / 2 - 2, 30, h + 4); x.fillStyle = s <= on ? R : '#dbd1b8'; x.fillRect(cx - 13, cy - h / 2, 26, h); } txt(on * 10 + ' %', X + C.SdChoiceX + C.SdChoiceW, Y + y, 20, '#4f463b', 0, 'right'); continue; }
        const ns = ch.split(',').map(T), ws = ns.map(n => Math.max(120, n.length * (lang === 'zh' ? 20 : 14) + 60)), sum = ws.reduce((a, q) => a + q, 0), room = C.SdChoiceW - C.SdGap * (ns.length - 1), g = sum > room || ns.length > 2 ? room / sum : 1; let bx = C.SdChoiceX;
        ns.forEach((n, k) => { const w = ws[k] * g; pic(k === 0 ? im.onglet_jaune : im.onglet_creme, bx + w / 2, y, w, C.SdChoiceH); const tw = txt(n, X + bx + w / 2, Y + y, 17, INK, 1, 'center', 1); if (tw > w - 14) console.log('choix trop large', n); bx += w + C.SdGap; });
      }
      [['RETOUR', -160], ['CRÉDITS', 160]].forEach(q => { pic(im.bouton_creme, q[1], C.SdFootY, 280, 76); txt(T(q[0]), X + q[1] - 3, Y + C.SdFootY - 5, 24, INK, 1, 'center', 3); });
    });
    return Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL('image/png')]));
  }, { ext, C, rows, pages, page: +pageArg, preview: !!preview, names, said, lang });
  await b.close();
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    if (outU === '-') continue;
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
