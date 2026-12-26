// L'atelier de la Taupe (24 décembre) : le fond des écrans de l'hôtel où l'on choisit une carte (améliorer, tamponner, oublier, le Grand Oubli).
//   atelier_etabli : l'établi, en bas de l'écran ; atelier_enclume ; atelier_marteau (un clic, il frappe l'enclume).
//   node atelier.js <Resources/Ui | -> [maquette.png <capture unity_clic_amelioration>]
// Mesures : UI/CombatScreen.Workshop.cs (Ws…).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/' + (/jpg$/.test(f) ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
const find = n => [path.join(UNITY, 'Resources/Ui', n + '.png'), path.join(UNITY, 'Art/UI', n + '.png')].find(fs.existsSync);
(async () => {
  const [outU, preview, shot] = process.argv.slice(2), C = {}, cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Workshop.cs'), 'utf8');
  for (const m of cs.matchAll(/\b(Ws\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const walls = [...cs.split('WsWalls')[1].split(';')[0].matchAll(/0x(\w{6})/g)].map(m => '#' + m[1]), ext = {}, fonts = {};
  if (preview) {
    ext.shot = b64(shot); for (const n of ['notes_rayons', 'ruban_titre', 'bouton_jaune', 'fleche_suite', 'languette_retour']) { const f = find(n); if (f) ext[n] = b64(f); else console.log('absent', n); }
    for (const [k, f] of [['Serif', 'DejaVuSerif.ttf'], ['SerifB', 'DejaVuSerif-Bold.ttf']]) fonts[k] = 'data:font/ttf;base64,' + fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64');
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, fonts, C, walls }) => {
    const K = window.inkKit, im = {}, res = {}, INK = '#15131a', CREAM = '#efe4c8', OCHRE = '#e0a92e', WOOD = '#8a5233', TOP = '#a8683f', DARK = '#63371f', IRON = '#565064', IRON2 = '#716a80';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    for (const k in fonts) { const f = new FontFace(k, 'url(' + fonts[k] + ')'); await f.load(); document.fonts.add(f); }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c; };
    mk('atelier_etabli', 1920, 1080 - C.WsBenchY + 10, x => {
      K.setAmp(2.6); let s = 8100; const box = (a, b, w, h, c, l) => K.shape(x, K.rnd(s++), [[a, b], [a + w, b], [a + w, b + h], [a, b + h]], c, l);
      box(-20, 10, 1960, 78, TOP, 7); box(-20, 88, 1960, 160, WOOD, 7);
      [[60, 34, 520], [700, 58, 1180], [1300, 30, 1420], [1690, 62, 1880], [180, 66, 420]].forEach(q => K.line(x, K.rnd(s++), [[q[0], q[1]], [(q[0] + q[2]) / 2, q[1] + 4], [q[2], q[1]]], 3, DARK));
      for (let i = 0; i < 6; i++) { box(40 + i * 316, 108, 260, 90, DARK, 4.5); K.blob(x, K.rnd(s++), 170 + i * 316, 146, 12, 12, OCHRE, 4.5); }
    });
    mk('atelier_enclume', C.WsAnvilW, C.WsAnvilH, x => {
      const W = C.WsAnvilW; K.setAmp(2); K.shape(x, K.rnd(8201), [[96, 12], [W - 14, 12], [W - 14, 52], [W - 78, 60], [W - 96, 92], [W - 92, 112], [118, 112], [122, 92], [108, 64], [58, 50], [8, 18]], IRON, 7);
      K.shape(x, K.rnd(8202), [[92, 12], [W - 14, 12], [W - 14, 28], [70, 28], [8, 18]], IRON2, 5); K.shape(x, K.rnd(8203), [[88, 112], [W - 62, 112], [W - 44, 146], [70, 146]], IRON, 7);
      K.line(x, K.rnd(8204), [[136, 100], [W - 112, 100]], 3);
    });
    mk('atelier_marteau', C.WsHammerW, C.WsHammerH, x => {
      K.setAmp(1.6); const H = C.WsHammerH, W = C.WsHammerW; K.shape(x, K.rnd(8301), [[6, H - 26], [W - 60, 38], [W - 54, 52], [12, H - 10]], '#b9783f', 5.5);
      x.save(); x.translate(W - 46, 48); x.rotate(-.32); K.shape(x, K.rnd(8302), [[-22, -36], [20, -36], [20, 30], [24, 38], [-26, 38], [-22, 30]], IRON2, 6); K.line(x, K.rnd(8303), [[-20, -20], [18, -20]], 3); x.restore();
    });
    const out = Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL()]));
    if (ext.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const g = m.getContext('2d'); g.textBaseline = 'middle';
      const t = (s, px, py, sz, c, f, sp) => { g.textAlign = 'center'; g.font = sz + 'px "' + (f || 'Serif') + '"'; g.letterSpacing = (sp || 0) + 'px'; g.fillStyle = c || INK; g.fillText(s, px, py); };
      g.fillStyle = walls[0]; g.fillRect(0, 0, 1920, 1080); const S = C.WsRaysSize; g.globalAlpha = C.WsRays; g.drawImage(im.notes_rayons, C.WsRaysX - S / 2, C.WsRaysY - S / 2, S, S); g.globalAlpha = 1;
      g.drawImage(res.atelier_etabli, 0, C.WsBenchY - 10); g.drawImage(res.atelier_enclume, C.WsAnvilX, C.WsAnvilY); g.drawImage(res.atelier_marteau, C.WsHammerX, C.WsHammerY);
      g.drawImage(im.ruban_titre, 560, 90, 800, 84); t('UNE AMÉLIORATION OFFERTE', 960, 130, 32, INK, 'SerifB', 6);
      const k = 1920 / im.shot.width, cut = (sx, sy, sw, sh, dx, dy, dw) => g.drawImage(im.shot, sx / k, sy / k, sw / k, sh / k, dx, dy, dw, dw * sh / sw);
      const cw = 185, n = 5; for (let i = 0; i < 10; i++) { const c = i % n, r = Math.floor(i / n); cut(250 + (i % 6) * 158.2, i < 6 ? 454 : 700, 140, 218, 210 + c * (cw + 20), 206 + r * (cw * 1.5625 + 20), cw); }
      cut(1258, 250, 234, 364, 1260, 250, 230); cut(1608, 250, 234, 364, 1610, 250, 230); g.drawImage(im.fleche_suite, 1499, 412, 96, 35);
      t('avant', 1375, 640, 23, CREAM); t('après', 1725, 640, 23, '#f0c04a', 'SerifB'); t('4 au lieu de 3.', 1550, 684, 25, '#f0c04a', 'SerifB'); g.drawImage(im.bouton_jaune, 1400, 712, 300, 76); t('AMÉLIORER', 1550, 748, 30, INK, 'SerifB');
      g.drawImage(im.languette_retour, -10, 890, 190, 120); g.drawImage(im.shot, 0, 0, im.shot.width, im.shot.height * 64 / 1080, 0, 0, 1920, 64); out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, fonts, C, walls });
  await b.close();
  for (const [n, u] of Object.entries(files)) {
    const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; }
    if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
