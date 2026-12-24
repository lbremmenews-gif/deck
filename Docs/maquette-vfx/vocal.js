// « En vocal sur Discord » (24 décembre) : la première feuille du jeu. Mesures Vo… lues dans UI/TitleMenu.Vocal.cs.
//   vocal_bande : la bande bleue à rayons, casque au milieu ; vocal_bulle_0 à 3 : ce que dit chaque héros (le dernier ment, sa bulle est rouge).
//   node vocal.js <Resources/Ui | -> [maquette.png <ancienne capture, 1600x900> <capture de l'accueil, 1600x900>]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
const trouve = n => ['Resources/Ui', 'Art/UI'].map(d => path.join(UNITY, d, n + '.png')).find(f => fs.existsSync(f));
(async () => {
  const [out, preview, shot, home] = process.argv.slice(2), C = {};
  for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/TitleMenu.Vocal.cs'), 'utf8').matchAll(/\b(Vo[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const ext = { picto_casque: b64(trouve('picto_casque')) }; if (shot) { ext.shot = b64(shot); ext.home = b64(home); for (const n of ['paquet_feuille', 'bouton_jaune']) ext[n] = b64(trouve(n)); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent(`<style>${[['Seri', 'DejaVuSerif'], ['SerifB', 'DejaVuSerif-Bold']].map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f + '.ttf')).toString('base64')})}`).join('')}</style>`);
  await p.evaluate(() => Promise.all([document.fonts.load('30px Seri'), document.fonts.load('30px SerifB')]));
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const r = await p.evaluate(async ({ C, ext }) => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#f1e7cd', ROUGE = '#c2412b', BLEU = '#2b4f8f', OCRE = '#e0ac35', im = {}, res = {};
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); im[n] = c; res[n] = c.toDataURL(); };
    const rond = (cx, cy, r) => Array.from({ length: 24 }, (_, i) => [cx + r * Math.cos(i * Math.PI / 12), cy + r * Math.sin(i * Math.PI / 12)]);
    mk('vocal_bande', Math.round(C.VoBandW * 1.5), Math.round(C.VoBand * 1.5), x => {
      const w = Math.round(C.VoBandW * 1.5), h = Math.round(C.VoBand * 1.5), cx = w / 2, cy = h * .56; K.setAmp(2);
      const f = [[5, 5], [w - 6, 5], [w - 6, h - 6], [5, h - 6]]; K.shape(x, K.rnd(7301), f, BLEU, 0);
      x.save(); x.beginPath(); x.rect(7, 7, w - 14, h - 14); x.clip(); x.fillStyle = '#365da0'; for (let k = 0; k < 14; k++) { const a = k * Math.PI / 7 + .12; x.beginPath(); x.moveTo(cx, cy); x.lineTo(cx + 1500 * Math.cos(a), cy + 1500 * Math.sin(a)); x.lineTo(cx + 1500 * Math.cos(a + .22), cy + 1500 * Math.sin(a + .22)); x.fill(); } x.restore();
      K.shape(x, K.rnd(7301), f, null, 9);
      K.shape(x, K.rnd(7302), rond(cx, cy, 104), OCRE, 9); K.shape(x, K.rnd(7303), rond(cx, cy, 86), CREAM, 5); x.drawImage(im.picto_casque, cx - 66, cy - 68, 132, 132); });
    // la bulle, pointe en bas ; dedans : une bouche de lignes, un doute, une exclamation, un mensonge (l'œil)
    const bulle = (i, col, fn) => mk('vocal_bulle_' + i, 192, 160, x => { K.setAmp(1.6); const pts = [[14, 10], [178, 10], [184, 20], [184, 104], [176, 114], [108, 114], [94, 148], [82, 114], [16, 114], [8, 104], [8, 20]];
      x.save(); x.translate(6, 7); x.fillStyle = 'rgba(21,19,26,.35)'; x.beginPath(); pts.forEach((a, k) => k ? x.lineTo(...a) : x.moveTo(...a)); x.fill(); x.restore(); K.shape(x, K.rnd(7310 + i), pts, col, 7); fn(x); });
    const mot = (x, s, c) => { x.font = '84px SerifB'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = c; x.fillText(s, 96, 66); };
    bulle(0, CREAM, x => [48, 96, 144].forEach((u, k) => K.shape(x, K.rnd(7320 + k), rond(u, 62, 13), INK, 0))); bulle(1, CREAM, x => mot(x, '?', BLEU)); bulle(2, CREAM, x => mot(x, '!', ROUGE));
    bulle(3, ROUGE, x => { K.shape(x, K.rnd(7331), [[34, 62], [64, 36], [96, 27], [128, 36], [158, 62], [128, 88], [96, 97], [64, 88]], CREAM, 6); K.shape(x, K.rnd(7332), rond(96, 62, 25), OCRE, 5); K.shape(x, K.rnd(7333), [[96, 40], [104, 62], [96, 84], [88, 62]], INK, 0); });
    if (!im.shot) return res;
    const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.drawImage(im.shot, 0, 0, 1920, 1080); x.textBaseline = 'middle';
    const t = (s, a, b, z, f, sp) => { x.font = z + 'px ' + f; x.letterSpacing = (sp || 0) + 'px'; x.textAlign = 'center'; x.fillStyle = INK; x.fillText(s, a, b); };
    const X = 960, Y = 540, L = X - C.VoW / 2, T = Y - C.VoH / 2; x.fillStyle = 'rgba(21,19,26,.4)'; x.fillRect(L + 12, T + 14, C.VoW, C.VoH); x.drawImage(im.paquet_feuille, L, T, C.VoW, C.VoH); x.drawImage(im.vocal_bande, X - C.VoBandW / 2, T, C.VoBandW, C.VoBand);
    [924, 1010, 1270, 1356].forEach((s, i) => { const cx = X + (i < 2 ? -1 : 1) * (i == 0 || i == 3 ? C.VoFar : C.VoNear), rt = [6, -4, 4, -6][i], w = C.VoCard; x.save(); x.translate(cx, T + C.VoCardY); x.rotate(-rt * Math.PI / 180); x.fillStyle = 'rgba(21,19,26,.35)'; x.fillRect(-w / 2 + 5, -w * .78 + 7, w, w * 1.56); x.drawImage(im.home, s, 619, 74, 115, -w / 2, -w * .78, w, w * 1.56); x.restore(); x.drawImage(im['vocal_bulle_' + i], cx - C.VoBubble / 2 + 20, T + C.VoBubbleY - C.VoBubble * .417, C.VoBubble, C.VoBubble * .833); });
    t('POUR JOUER, IL FAUT ÊTRE', X, T + C.VoTitleY - 25, C.VoTitle, 'SerifB', 3); t('EN VOCAL SUR DISCORD', X, T + C.VoTitleY + 25, C.VoTitle, 'SerifB', 3); t('Ici tout se décide à voix haute :', X, T + C.VoTextY - 19, C.VoText, 'Seri'); t('on vote, on se soupçonne, on ment.', X, T + C.VoTextY + 19, C.VoText, 'Seri');
    x.drawImage(im.bouton_jaune, X - 170, T + C.VoOkY - 42, 340, 84); t("C'EST COMPRIS", X, T + C.VoOkY - 3, 26, 'SerifB', 3);
    res.vue = m.toDataURL(); return res;
  }, { C, ext });
  await b.close(); const buf = s => Buffer.from(s.split(',')[1], 'base64');
  if (out !== '-') for (const n in r) if (n !== 'vue') { const f = path.join(out, n + '.png'); fs.writeFileSync(f, buf(r[n]));
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/page_enluminure.png.meta'), 'utf8').replace(/guid: \w+/, 'guid: ' + crypto.createHash('md5').update(n).digest('hex')).replaceAll('jouet_salem_0', n + '_0')); }
  if (preview) fs.writeFileSync(preview, buf(r.vue));
})();
