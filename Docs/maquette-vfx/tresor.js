// La chambre au trésor (24 décembre) : l'écran du coffre et des insignes.
//   tresor_coffre : le grand coffre ouvert, plein d'or ; tresor_sol : le sol violet, son bord d'encre et les tas de pièces sur les côtés.
//   node tresor.js <Resources/Ui | -> [maquette.png <capture pour la barre du haut> <coffre | insigne>]
// Mesures : UI/CombatScreen.Treasure.cs (Tr…).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/' + (/jpg$/.test(f) ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
const find = n => [path.join(UNITY, 'Resources/Ui', n + '.png'), path.join(UNITY, 'Art/UI', n + '.png')].find(fs.existsSync);
(async () => {
  const [outU, preview, shot, which] = process.argv.slice(2), C = {}, cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Treasure.cs'), 'utf8');
  for (const m of cs.matchAll(/\b(Tr\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const col = {}; for (const m of cs.matchAll(/\b(Tr\w+) = UiKit\.Hex\(0x(\w{6})\)/g)) col[m[1]] = '#' + m[2];
  const relics = which === 'insigne' ? [['langue_de_feu', 'La Langue de Feu', 'Quand un ange tombe, chaque héros gagne 1 énergie.'], ['aureole_cabossee', "L'Auréole Cabossée", 'À chaque combat, la première carte que tu joues est jouée deux fois.'], ['coeur_en_bocal', 'Le Cœur en Bocal', '+20 PV max.']]
    : [['allumette_mouillee', "L'Allumette Mouillée", 'Au début de chaque combat, pose 2 Brûlures sur chaque ennemi.', 'LE SERPENT'], ['clochette', 'La Clochette du Bedeau', 'Au début de chaque combat, le héros le plus blessé gagne 10 Armure.', '', 1], ['de_pipe', 'Le Dé Pipé', 'Au début de chaque combat, reçois 2 Babioles en main.', 'LE RAT'], ['chapelet', 'Le Chapelet sans Fin', 'Tous les 3 tours, gagne 1 énergie.']];
  const ext = {}, fonts = {};
  if (preview) {
    ext.shot = b64(shot); for (const n of ['notes_rayons', 'jouet_halo', 'jouet_piece', 'billet_papier', 'bouton_creme', 'pv_tampon', 'ruban_titre', 'signe_hibou']) { const f = find(n); if (f) ext[n] = b64(f); else console.log('absent', n); }
    const dir = path.join(UNITY, 'Resources/Relics'), all = fs.readdirSync(dir).filter(f => /png$/.test(f));
    relics.forEach((r, i) => { const f = all.find(q => q.startsWith(r[0])); if (f) ext['relique' + i] = b64(path.join(dir, f)); else console.log('absente', r[0]); });
    for (const [k, f] of [['Titre', 'MelchisedecTitre-SemiBold.ttf'], ['Serif', 'DejaVuSerif.ttf'], ['SerifB', 'DejaVuSerif-Bold.ttf']]) fonts[k] = 'data:font/ttf;base64,' + fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64');
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, fonts, C, col, relics, chest }) => {
    const K = window.inkKit, im = {}, res = {}, INK = '#15131a', CREAM = '#efe4c8', OCHRE = '#e0a92e', WOOD = '#8a3b2c', DARK = '#5e2a26', GOLD2 = '#c48a1f';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    for (const k in fonts) { const f = new FontFace(k, 'url(' + fonts[k] + ')'); await f.load(); document.fonts.add(f); }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c; };
    const coin = (x, s, cx, cy, rx, ry) => { K.blob(x, K.rnd(s), cx, cy + 5, rx, ry, GOLD2, 5); K.blob(x, K.rnd(s + 1), cx, cy, rx, ry, OCHRE, 5); K.blob(x, K.rnd(s + 2), cx, cy, rx * .5, ry * .5, null, 2.5); };
    // un tas : des rangées de pièces, de la plus large (en bas) à la pointe
    const pile = (x, s, cx, base, n, rx, ry) => { for (let r = 0; r < n; r++) for (let i = 0; i < n - r; i++) coin(x, s + r * 90 + i * 7, cx + (i - (n - r - 1) / 2) * rx * 1.5 + (r % 2 ? 5 : -3), base - r * ry * 1.35, rx, ry); };
    mk('tresor_coffre', C.TrChestW, C.TrChestH, x => {
      const W = C.TrChestW; K.setAmp(2.2);
      // le couvercle, basculé en arrière : on voit son dessous sombre
      K.shape(x, K.rnd(9301), [[62, 128], [40, 26], [70, 10], [W - 70, 10], [W - 40, 26], [W - 62, 128]], WOOD, 8);
      K.shape(x, K.rnd(9302), [[84, 128], [68, 40], [W - 68, 40], [W - 84, 128]], DARK, 6);
      [[150, 138], [W - 150, W - 138]].forEach((q, i) => K.shape(x, K.rnd(9303 + i), [[q[0] - 17, 128], [q[1] - 17 - (i ? -2 : 0), 12], [q[1] + 17, 12], [q[0] + 17, 128]], OCHRE, 5));
      // l'or qui déborde
      K.shape(x, K.rnd(9310), [[74, 160], [96, 112], [170, 92], [W / 2, 74], [W - 170, 92], [W - 96, 112], [W - 74, 160]], GOLD2, 6);
      for (const [r, n, y, sp] of [[0, 5, 92, 62], [1, 7, 116, 62], [2, 8, 142, 60]]) for (let i = 0; i < n; i++) coin(x, 9320 + r * 80 + i * 5, W / 2 + (i - (n - 1) / 2) * sp, y + Math.abs(i - (n - 1) / 2) * 3, 33, 17);
      K.shape(x, K.rnd(9550), [[118, 118], [128, 74], [146, 98], [164, 66], [182, 98], [200, 74], [210, 118]], OCHRE, 5.5); [128, 164, 200].forEach((q, i) => K.blob(x, K.rnd(9551 + i), q, i === 1 ? 62 : 70, 7, 7, '#c2412b', 4));   // une couronne
      K.shape(x, K.rnd(9560), [[W - 196, 66], [W - 132, 66], [W - 142, 100], [W - 158, 108], [W - 156, 128], [W - 172, 128], [W - 170, 108], [W - 186, 100]], CREAM, 5.5);   // un calice
      // la caisse
      K.shape(x, K.rnd(9400), [[44, 156], [W - 44, 156], [W - 56, 318], [56, 318]], WOOD, 8);
      K.line(x, K.rnd(9401), [[50, 214], [W - 50, 214]], 4); K.line(x, K.rnd(9402), [[53, 268], [W - 53, 268]], 4);
      [[140, 144], [W - 140, W - 144]].forEach((q, i) => K.shape(x, K.rnd(9403 + i), [[q[0] - 20, 156], [q[0] + 20, 156], [q[1] + 18, 318], [q[1] - 18, 318]], OCHRE, 5.5));
      K.shape(x, K.rnd(9405), [[38, 146], [W - 38, 146], [W - 42, 176], [42, 176]], OCHRE, 6);
      K.shape(x, K.rnd(9406), [[W / 2 - 42, 150], [W / 2 + 42, 150], [W / 2 + 38, 240], [W / 2, 256], [W / 2 - 38, 240]], OCHRE, 6);
      K.blob(x, K.rnd(9407), W / 2, 188, 11, 11, INK, 0); K.shape(x, K.rnd(9408), [[W / 2 - 5, 190], [W / 2 + 5, 190], [W / 2 + 10, 222], [W / 2 - 10, 222]], INK, 0);
    });
    mk('tresor_sol', 1920, 1080 - C.TrFloorY + 90, x => {
      K.setAmp(3); const y = 90; K.shape(x, K.rnd(9601), [[-20, y], [1940, y], [1940, 400], [-20, 400]], '#2d2145', 7);
      for (let i = 0; i < 7; i++) K.line(x, K.rnd(9610 + i), [[960 + (i - 3) * 330, y + 6], [960 + (i - 3) * 560, 300]], 3, '#1d1630');
      K.line(x, K.rnd(9620), [[-10, y + 72], [1930, y + 72]], 3, '#1d1630');
      K.setAmp(1.8); pile(x, 9700, 300, 168, 5, 34, 16); pile(x, 10300, 1690, 172, 4, 34, 16); [[520, 190], [1340, 182], [1440, 214], [86, 206], [596, 232]].forEach((q, i) => coin(x, 10900 + i * 9, q[0], q[1], 30, 13));
    });
    const out = Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL()]));
    if (ext.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.textBaseline = 'middle';
      const tint = (i, c, w, h) => { const o = document.createElement('canvas'); o.width = w; o.height = h; const y = o.getContext('2d'); y.drawImage(i, 0, 0, w, h); y.globalCompositeOperation = 'source-in'; y.fillStyle = c; y.fillRect(0, 0, w, h); return o; };
      const mul = (i, c, w, h) => { const o = tint(i, c, w, h), y = o.getContext('2d'); y.globalCompositeOperation = 'multiply'; y.drawImage(i, 0, 0, w, h); y.globalCompositeOperation = 'destination-in'; y.drawImage(i, 0, 0, w, h); return o; };
      const t = (s, px, py, sz, c, f, max) => { x.textAlign = 'center'; do { x.font = sz + 'px "' + (f || 'Serif') + '"'; sz--; } while (max && x.measureText(s).width > max); x.fillStyle = c || INK; x.fillText(s, px, py); };
      const wrap = (s, px, py, sz, c, w, lh) => { x.font = sz + 'px "Serif"'; const ls = []; let l = ''; for (const q of s.split(' ')) { if (x.measureText(l + q).width > w) { ls.push(l); l = ''; } l += q + ' '; } ls.push(l); ls.forEach((q, i) => t(q.trim(), px, py + (i - (ls.length - 1) / 2) * lh, sz, c)); };
      const nine = (i, dx, dy, dw, dh, e) => { const w = i.width, h = i.height, sx = [0, e, w - e, w], sy = [0, e, h - e, h], tx = [dx, dx + e, dx + dw - e, dx + dw], ty = [dy, dy + e, dy + dh - e, dy + dh]; for (let a = 0; a < 3; a++) for (let q = 0; q < 3; q++) x.drawImage(i, sx[a], sy[q], sx[a + 1] - sx[a], sy[q + 1] - sy[q], tx[a], ty[q], tx[a + 1] - tx[a], ty[q + 1] - ty[q]); };
      x.fillStyle = col.TrWall; x.fillRect(0, 0, 1920, 1080); const s = C.TrRaysSize; x.drawImage(tint(im.notes_rayons, col.TrGold, s, s), 960 - s / 2, C.TrRaysY - s / 2);
      if (im.jouet_halo) x.drawImage(im.jouet_halo, 440, C.TrRaysY - 420, 1040, 840);
      x.drawImage(res.tresor_sol, 0, C.TrFloorY - 90); x.drawImage(res.tresor_coffre, 960 - C.TrChestW / 2, C.TrChestY - C.TrChestH / 2); if (im.jouet_piece) x.drawImage(im.jouet_piece, 928, C.TrRaysY - 38, 64, 64);
      t(chest ? 'Le coffre' : 'Les insignes', 960, 128, 66, CREAM, 'Titre'); t(chest ? 'Choisis ta relique. Si deux joueurs veulent la même, le sort décide.' : 'Le Rat choisit son insigne.', 960, 200, 26, CREAM);
      const n = relics.length, step = Math.min(380, 1500 / n), w = Math.min(C.TrW, step - 22), H = C.TrH;
      relics.forEach((r, i) => {
        x.save(); x.translate(960 + (i - (n - 1) / 2) * step, C.TrY); x.rotate((i % 2 ? -.7 : .6) * Math.PI / 180);
        const pap = r[4] ? mul(im.billet_papier, '#f6e3a8', im.billet_papier.width, im.billet_papier.height) : r[3] ? mul(im.billet_papier, col.TrGrey, im.billet_papier.width, im.billet_papier.height) : im.billet_papier;
        nine(pap, -w / 2 - 8, -H / 2 - 9, w + 16, H + 18, 30); x.globalAlpha = r[3] ? .45 : 1; if (im['relique' + i]) x.drawImage(im['relique' + i], -94, -H / 2 + 30, 188, 188); x.globalAlpha = 1;
        t(r[1], 0, 38, 36, INK, 'Titre', w - 40); wrap(r[2], 0, 130, 23, col.TrSoft, w - 52, 31);
        if (r[3]) { x.save(); x.translate(0, -60); x.rotate(-7 * Math.PI / 180); const q = Math.min(290, w - 30); x.fillStyle = col.TrStamp; x.fillRect(8 - q / 2, -28, q - 16, 56); x.drawImage(im.pv_tampon, -q / 2, -36, q, 72); t('POUR ' + r[3], 0, 1, 25, '#c93f2a', 'SerifB', q - 44); x.restore(); }
        if (r[4]) { x.drawImage(mul(im.ruban_titre, '#e8573f', 260, 52), -130, -H / 2 - 24); t('TON CHOIX', 0, -H / 2 + 1, 21, CREAM, 'SerifB'); }
        x.restore();
      });
      if (chest) { x.drawImage(im.bouton_creme, C.TrAnyX - 150, C.TrAnyY - 37, 300, 74); t('PEU IMPORTE', C.TrAnyX, C.TrAnyY - 2, 27, INK, 'SerifB'); t('1 / 4 ont choisi', C.TrAnyX, C.TrAnyY + 62, 23, CREAM, 'SerifB'); }
      x.drawImage(im.shot, 0, 0, im.shot.width, im.shot.height * 64 / 1080, 0, 0, 1920, 64);
      out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, fonts, C, col, relics, chest: which !== 'insigne' });
  await b.close();
  for (const [n, u] of Object.entries(files)) {
    const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; }
    if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
