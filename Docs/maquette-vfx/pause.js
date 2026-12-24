// Le menu de pause, Échap (24 décembre) : un carton « Ne pas déranger » à tête bleue, pendu à un clou de laiton. Mesures Mp… lues dans UI/CombatScreen.Pause.cs.
//   pause_carton_0 (seul), _1 (en ligne), _2 (chez l'hôte) ; pause_billet : le code ; pause_regles, pause_nouvelle, pause_sortie, pause_accueil : les dessins des fiches.
//   Les plaques et les autres dessins sont ceux de l'accueil (accueil.js).   node pause.js <Resources/Ui | -> [maquette.png <capture de fond, 1920x1080> [seul | ligne | hote]]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [out, preview, shot, mode] = process.argv.slice(2), C = {}, ext = {};
  for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Pause.cs'), 'utf8').matchAll(/\b(Mp[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  if (shot) { ext.shot = b64(shot); for (const n of ['accueil_seul', 'accueil_fiche', 'accueil_fiche_on', 'accueil_collection', 'accueil_reglages', 'accueil_quitter', 'onglet_creme', 'onglet_jaune']) ext[n] = b64(['Resources/Ui', 'Art/UI'].map(d => path.join(UNITY, d, n + '.png')).find(f => fs.existsSync(f))); ext.hero = b64(path.join(UNITY, 'Art/Placeholders/carte_crapaud.png')); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent(`<style>${[['Serif', 'DejaVuSerif'], ['SerifB', 'DejaVuSerif-Bold'], ['Titre', 'MelchisedecTitre-SemiBold']].filter(([, f]) => fs.existsSync(path.join(UNITY, 'Art/Fonts', f + '.ttf'))).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f + '.ttf')).toString('base64')})}`).join('')}</style>`);
  await p.evaluate(() => Promise.all(['Serif', 'SerifB', 'Titre'].map(f => document.fonts.load('30px ' + f).catch(() => 0))));
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const r = await p.evaluate(async ({ C, ext, mode }) => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#f1e7cd', ROUGE = '#c2412b', BLEU = '#2b4f8f', OCRE = '#e0ac35', im = {}, res = {};
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); im[n] = c; res[n] = c.toDataURL(); };
    // le carton : la tête bleue à rayons autour du trou, le corps crème au filet rouge, la ficelle et le clou au-dessus
    const carton = (n, H) => mk(n, C.MpW * 1.5, H * 1.5, x => {
      x.scale(1.5, 1.5); const W = C.MpW, T = 80, B = H - 16, cx = W / 2, hy = C.MpHole, tete = C.MpHead, form = [[70, T], [W - 70, T], [W - 12, T + 58], [W - 12, B], [10, B], [10, T + 58]], r = K.rnd(1861);
      const voie = q => { x.beginPath(); q.forEach((a, i) => i ? x.lineTo(...a) : x.moveTo(...a)); x.closePath(); };
      x.save(); x.translate(9, 11); x.fillStyle = 'rgba(21,19,26,.4)'; voie(form); x.fill(); x.restore();
      K.setAmp(1.8); K.shape(x, K.rnd(1862), form, CREAM, 0);
      x.save(); voie(form); x.clip(); x.fillStyle = BLEU; x.fillRect(0, T, W, tete - T); x.fillStyle = '#365da0'; for (let k = 0; k < 16; k++) { const a = k * Math.PI / 8 + .1; x.beginPath(); x.moveTo(cx, hy); x.lineTo(cx + 900 * Math.cos(a), hy + 900 * Math.sin(a)); x.lineTo(cx + 900 * Math.cos(a + .19), hy + 900 * Math.sin(a + .19)); x.fill(); } x.fillStyle = CREAM; x.fillRect(0, tete, W, H); x.restore();
      K.line(x, r, [[10, tete], [W / 2, tete + 2], [W - 12, tete]], 6, INK, 1); K.line(x, r, [[14, tete + 13], [W - 16, tete + 13]], 2.4, ROUGE, .6);
      K.line(x, r, [[30, tete + 13], [30, B - 20], [W - 32, B - 20], [W - 32, tete + 13]], 2.4, ROUGE, .6);
      x.strokeStyle = CREAM; x.lineWidth = 2; x.setLineDash([10, 7]); x.lineCap = 'round'; voie([[78, T + 17], [W - 78, T + 17], [W - 29, T + 65], [W - 29, tete - 15], [27, tete - 15], [27, T + 65]]); x.stroke(); x.setLineDash([]);
      K.shape(x, K.rnd(1862), form, null, 6.5);
      x.save(); x.globalCompositeOperation = 'destination-out'; x.beginPath(); x.arc(cx, hy, 19, 0, 7); x.fill(); x.restore(); K.blob(x, r, cx, hy, 21, 21, null, 5.5);
      const ficelle = (w, col) => { K.line(x, K.rnd(1866), [[cx - 5, C.MpNail], [cx - 15, hy - 30], [cx - 10, hy + 8], [cx, hy + 14], [cx + 10, hy + 8], [cx + 15, hy - 30], [cx + 5, C.MpNail]], w, col, .8); }; ficelle(9, INK); ficelle(4.5, ROUGE);
      K.blob(x, r, cx, C.MpNail, 15, 15, OCRE, 5); K.blob(x, r, cx - 4, C.MpNail - 4, 3.5, 3.5, CREAM, 0); });
    [C.MpShort, C.MpMid, C.MpH].forEach((H, i) => carton('pause_carton_' + i, H));
    mk('pause_billet', C.MpPlateW * 2, 176, x => { const w = C.MpPlateW * 2, q = 22, f = [[6, 6], [w - 12, 6], [w - 12, 62], [w - 12 - q, 82], [w - 12, 102], [w - 12, 164], [6, 164], [6, 102], [6 + q, 82], [6, 62]]; x.save(); x.translate(8, 10); K.shape(x, K.rnd(7401), f, 'rgba(21,19,26,.3)', 0); x.restore(); K.setAmp(1.8); K.shape(x, K.rnd(7401), f, OCRE, 8); });
    const picto = (n, fn) => mk(n, 96, 96, x => { K.setAmp(1.2); let s = 7300 + n.length * 7; fn(x, (pts, col, lw) => K.shape(x, K.rnd(s++), pts, col, lw || 5), (pts, w, col) => K.line(x, K.rnd(s++), pts, w, col || INK, .6)); });
    picto('pause_regles', (x, f, l) => { f([[8, 22], [46, 30], [46, 84], [8, 74]], CREAM); f([[88, 22], [50, 30], [50, 84], [88, 74]], CREAM); f([[43, 28], [53, 28], [53, 86], [43, 86]], ROUGE, 4); [40, 52, 64].forEach(y => { l([[17, y - 5], [37, y]], 3.6); l([[59, y], [79, y - 5]], 3.6); }); });
    picto('pause_nouvelle', (x, f) => { const rot = a => [[-19, -29], [19, -29], [19, 29], [-19, 29]].map(([u, v]) => [48 + u * Math.cos(a) - v * Math.sin(a), 50 + u * Math.sin(a) + v * Math.cos(a)]); f(rot(-.38).map(q => [q[0] - 12, q[1]]), BLEU); f(rot(.16).map(q => [q[0] + 10, q[1]]), CREAM); f([[58, 34], [62, 46], [74, 47], [64, 54], [68, 66], [58, 58], [48, 66], [52, 54], [43, 47], [54, 46]], ROUGE, 3.4); });
    picto('pause_sortie', (x, f, l) => { l([[24, 90], [24, 8]], 8); f([[26, 10], [84, 14], [70, 32], [84, 52], [26, 50]], CREAM); l([[14, 90], [38, 90]], 7); });
    picto('pause_accueil', (x, f) => { f([[16, 46], [80, 46], [80, 88], [16, 88]], CREAM); f([[6, 48], [48, 10], [90, 48]], ROUGE); f([[40, 60], [58, 60], [58, 88], [40, 88]], BLEU, 4); });
    if (!im.shot) return res;
    const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'), n = mode === 'hote' ? 2 : mode === 'ligne' ? 1 : 0, H = [C.MpShort, C.MpMid, C.MpH][n], Y = 540 - H / 2, w = C.MpPlateW, h = C.MpPlateH; x.textBaseline = 'middle';
    const t = (s, px, py, sz, col, f, al, sp) => { x.font = sz + 'px ' + (f || 'Serif'); x.letterSpacing = (sp || 0) + 'px'; x.textAlign = al || 'center'; x.fillStyle = col || INK; x.fillText(s, px, py); };
    x.drawImage(im.shot, 0, 0, 1920, 1080); x.fillStyle = 'rgba(29,26,35,.72)'; x.fillRect(0, 0, 1920, 1080); x.drawImage(im['pause_carton_' + n], 960 - C.MpW / 2, Y, C.MpW, H);
    t('Ne pas déranger', 960, Y + C.MpTitle, C.MpTitleFont, CREAM, 'Titre'); t('le monde attend dehors', 960, Y + C.MpSub, 22, CREAM, 'Serif');
    const py = Y + C.MpPlateY; x.drawImage(im.accueil_seul, 960 - w / 2, py - h / 2, w, h);
    x.save(); x.translate(960 - w / 2 + 92, py - 2); x.rotate(-7 * Math.PI / 180); x.fillStyle = 'rgba(8,5,3,.3)'; x.fillRect(-C.MpCard / 2 + 4, -C.MpCard * .78 + 5, C.MpCard, C.MpCard * 1.5625); x.drawImage(im.hero, -C.MpCard / 2, -C.MpCard * .78, C.MpCard, C.MpCard * 1.5625); x.restore();
    t('REPRENDRE', 960 - w / 2 + 180, py - 4, 32, CREAM, 'SerifB', 'left', 3);
    const fiche = (s, ic, i, on, seule) => { const cx = seule ? 960 : 960 + (i % 2 ? C.MpDx : -C.MpDx), cy = Y + C.MpRowY + (i >> 1) * C.MpRow - (on ? 4 : 0); x.drawImage(im[on ? 'accueil_fiche_on' : 'accueil_fiche'], cx - C.MpFicheW / 2, cy - C.MpFicheH / 2, C.MpFicheW, C.MpFicheH); x.drawImage(im[ic], cx - C.MpFicheW / 2 + 16, cy - 25, 44, 44); let z = 21; do { z--; x.font = z + 'px SerifB'; x.letterSpacing = '1px'; } while (x.measureText(s).width > C.MpFicheW - 92 && z > 12); t(s, cx - C.MpFicheW / 2 + 74, cy - 4, z, INK, 'SerifB', 'left', 1); };
    fiche('RÈGLES', 'pause_regles', 0); fiche('COLLECTION', 'accueil_collection', 1, true); fiche('RÉGLAGES', 'accueil_reglages', 2);
    if (!n) { fiche('NOUVELLE PARTIE', 'pause_nouvelle', 3); fiche('ACCUEIL', 'pause_accueil', 4); fiche('QUITTER LE JEU', 'accueil_quitter', 5); t("Ta partie est gardée : tu la reprendras à l'accueil.", 960, Y + C.MpNoteY, 20); }
    else { fiche('QUITTER LA PARTIE', 'pause_sortie', 3); fiche('QUITTER LE JEU', 'accueil_quitter', 4, false, true); const ty = Y + C.MpCodeY; x.drawImage(im.pause_billet, 960 - w / 2, ty - 44, w, 88); t('CODE DE LA TABLE', 960 - w / 2 + 30, ty - 2, 18, INK, 'SerifB', 'left', 1); t('K7QM', 960 - w / 2 + 360, ty - 2, 44, INK, 'SerifB', 'center', 4); x.drawImage(im.onglet_creme, 960 + w / 2 - 92 - 63, ty - 26, 126, 52); t('COPIER', 960 + w / 2 - 94, ty - 5, 16, INK, 'SerifB'); }
    if (n === 2) { t('Un joueur ne répond plus ? Confie son siège au robot :', 960, Y + C.MpHostY, 20); ['MARIE', 'PAUL (ROBOT)', 'NINA'].forEach((s, k) => { const q = 960 + (k - 1) * 208; x.drawImage(im[k === 1 ? 'onglet_jaune' : 'onglet_creme'], q - 98, Y + C.MpHostY + 27, 196, 58); t(s, q - 3, Y + C.MpHostY + 51, 16, INK, 'SerifB'); }); }
    res['>maquette'] = m.toDataURL(); return res;
  }, { C, ext, mode });
  for (const k in r) { if (k[0] === '>') fs.writeFileSync(preview, Buffer.from(r[k].split(',')[1], 'base64')); else if (out !== '-') fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(r[k].split(',')[1], 'base64')); }
  await b.close();
})();
