// La fiche d'un stand et le comptoir de la Bouche, à la fête foraine (24 décembre) : une affiche crème sous un auvent rayé.
//   foire_fiche : l'affiche (feuille, cadre d'encre, auvent) ; foire_prix_<id> : les quatre lots de la Taupe (pieces, fiole, carte, relique).
//   foire_ticket, foire_ticket_petit (papier blanc, teinté par le jeu) et foire_choix : le Champion et le résultat d'un stand.
//   node foirefiche.js <Resources/Ui | -> [maquette.png <capture 1920x1080 de l'allée> <stand | lots | champion>]
// Mesures : UI/CombatScreen.FairPoster.cs (Fp…) et FairStage.cs (Fc…), en pixels de l'écran 1920 x 1080.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, shot, view] = process.argv.slice(2), C = {}, ext = {}, cs = ['FairPoster', 'FairStage'].map(n => fs.readFileSync(path.join(UNITY, `Scripts/UI/CombatScreen.${n}.cs`), 'utf8')).join('\n');
  for (const m of cs.matchAll(/\b(F[pc]\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  if (preview) {
    ext.shot = b64(shot);
    for (const n of ['bouton_rouge', 'bouton_jaune', 'bouton_sombre', 'foire_porte_queue', 'foire_medaille_1', 'foire_medaille_2', 'foire_medaille_3', 'foire_dent', 'foire_anneau_diable'])
      ext[n] = b64([`Art/UI/${n}.png`, `Resources/Ui/${n}.png`].map(q => path.join(UNITY, q)).find(q => fs.existsSync(q)));
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, C, view }) => {
    const K = window.inkKit, im = {}, res = {}, INK = '#15131a', CREAM = '#f3e8cd', RED = '#c2412b', OCHRE = '#e0a92e', BLUE = '#2b4f8f', SAGE = '#4f7d55';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c; };
    // ---- l'affiche : la feuille descend de l'auvent, qui déborde de 20 px de chaque côté
    const W = C.FpW, H = C.FpH, A = C.FpAwning;
    mk('foire_fiche', W, H, x => {
      K.setAmp(1.6);
      const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#f8f0da'); g.addColorStop(1, '#efe3c4');
      K.shape(x, K.rnd(7101), [[24, 30], [W - 24, 30], [W - 24, H - 8], [24, H - 8]], g, 7);
      K.shape(x, K.rnd(7102), [[42, 30], [W - 42, 30], [W - 42, H - 26], [42, H - 26]], null, 2.5);
      // l'ombre de l'auvent sur la feuille : un aplat, pas un flou
      x.fillStyle = 'rgba(21,19,26,.13)'; x.fillRect(28, A - 26, W - 56, 44);
      const n = 14, w = (W - 12) / n;
      for (let i = 0; i < n; i++) {
        const l = 6 + i * w, pts = [[l, 8], [l + w, 8], [l + w, A - 34]];
        for (let k = 1; k < 9; k++) { const a = Math.PI * k / 9; pts.push([l + w / 2 + Math.cos(a) * w / 2, A - 34 + Math.sin(a) * 28]); }
        pts.push([l, A - 34]); K.shape(x, K.rnd(7110 + i), pts, i % 2 ? CREAM : RED, 5.5);
      }
      K.shape(x, K.rnd(7140), [[4, 5], [W - 4, 5], [W - 4, 24], [4, 24]], OCHRE, 5.5);
    });
    // ---- les tickets : les petits côtés sont mordus de demi-ronds, un filet pointillé fait le tour
    const ticket = (n, w, h, s) => mk(n, w, h, x => {
      K.setAmp(1.2); const pts = [[6, 6], [w - 6, 6]], k = Math.round((h - 12) / 28), r = (h - 12) / k / 2;
      const bite = (cx, cy, a0, dir) => { for (let i = 1; i < 6; i++) { const a = a0 + dir * Math.PI * i / 6; pts.push([cx + Math.cos(a) * (r - 4), cy + Math.sin(a) * (r - 4)]); } };
      for (let i = 0; i < k; i++) { const cy = 6 + r * (2 * i + 1); pts.push([w - 6, cy - r + 4]); bite(w - 6, cy, -Math.PI / 2, -1); pts.push([w - 6, cy + r - 4]); }
      pts.push([w - 6, h - 6], [6, h - 6]);
      for (let i = k - 1; i >= 0; i--) { const cy = 6 + r * (2 * i + 1); pts.push([6, cy + r - 4]); bite(6, cy, Math.PI / 2, -1); pts.push([6, cy - r + 4]); }
      K.shape(x, K.rnd(s), pts, '#ffffff', 6); x.setLineDash([11, 8]); K.shape(x, K.rnd(s + 1), [[34, 17], [w - 34, 17], [w - 34, h - 17], [34, h - 17]], null, 2.5); x.setLineDash([]);
    });
    ticket('foire_ticket', C.FcTitleW, C.FcTitleH, 7601); ticket('foire_ticket_petit', C.FcResultW, C.FcResultH, 7611);
    mk('foire_choix', C.FcW, C.FcH, x => { K.setAmp(1.5); const w = C.FcW, h = C.FcH; K.shape(x, K.rnd(7621), [[6, 6], [w - 6, 6], [w - 6, h - 6], [6, h - 6]], '#f5ebd1', 6.5); K.shape(x, K.rnd(7622), [[17, 17], [w - 17, 17], [w - 17, h - 17], [17, h - 17]], null, 2.5); });
    // ---- les quatre lots
    const coin = (x, s, cx, cy, c) => { K.blob(x, K.rnd(s), cx, cy + 7, 34, 15, c || OCHRE, 5); K.blob(x, K.rnd(s + 1), cx, cy, 34, 15, c || OCHRE, 5); K.blob(x, K.rnd(s + 2), cx, cy, 19, 7, null, 2.5); };
    mk('foire_prix_pieces', 200, 170, x => { K.setAmp(1.4); [[62, 134], [62, 116], [62, 98], [134, 138], [134, 120], [134, 102], [134, 84], [134, 66], [98, 146]].forEach((q, i) => coin(x, 7200 + i * 5, q[0], q[1])); K.line(x, K.rnd(7260), [[62, 40], [62, 62]], 4); K.line(x, K.rnd(7261), [[34, 50], [44, 68]], 4); K.line(x, K.rnd(7262), [[90, 50], [80, 68]], 4); });
    mk('foire_prix_fiole', 200, 170, x => {
      K.setAmp(1.4); const body = [[82, 44], [82, 74], [54, 104], [48, 132], [64, 156], [136, 156], [152, 132], [146, 104], [118, 74], [118, 44]];
      K.shape(x, K.rnd(7301), body, '#f8f0da', 6); x.save(); x.beginPath(); body.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.clip(); x.fillStyle = RED; x.fillRect(40, 108, 120, 60); x.restore();
      K.shape(x, K.rnd(7301), body, null, 6); K.line(x, K.rnd(7303), [[54, 109], [80, 105], [104, 111], [146, 107]], 4); K.shape(x, K.rnd(7304), [[78, 18], [122, 18], [118, 46], [82, 46]], OCHRE, 6);
      K.blob(x, K.rnd(7305), 82, 132, 6, 6, CREAM, 3); K.blob(x, K.rnd(7306), 108, 124, 4.5, 4.5, CREAM, 3); K.blob(x, K.rnd(7307), 120, 140, 7, 7, CREAM, 3);
    });
    mk('foire_prix_carte', 200, 170, x => {
      K.setAmp(1.4); const card = (rot, dx, c, s) => { x.save(); x.translate(100 + dx, 92); x.rotate(rot); K.shape(x, K.rnd(s), [[-46, -72], [46, -72], [46, 72], [-46, 72]], c, 6); return () => x.restore(); };
      card(-0.24, -26, BLUE, 7401)(); const end = card(0.09, 12, '#f8f0da', 7402); K.shape(x, K.rnd(7403), [[-36, -62], [36, -62], [36, 62], [-36, 62]], null, 2.5);
      const st = []; for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, q = i % 2 ? 12 : 29; st.push([Math.cos(a) * q, Math.sin(a) * q]); } K.shape(x, K.rnd(7404), st, OCHRE, 5); end();
    });
    mk('foire_prix_relique', 200, 170, x => {
      // un petit coffret ouvert, un œil dedans
      K.setAmp(1.4); K.shape(x, K.rnd(7501), [[40, 84], [160, 84], [152, 156], [48, 156]], SAGE, 6); K.shape(x, K.rnd(7502), [[40, 84], [30, 34], [170, 34], [160, 84]], INK, 6);
      K.blob(x, K.rnd(7503), 100, 64, 32, 32, '#f8f0da', 6); K.blob(x, K.rnd(7504), 100, 64, 16, 16, BLUE, 4); K.blob(x, K.rnd(7505), 100, 64, 6, 6, INK, 0);
      K.shape(x, K.rnd(7506), [[34, 84], [166, 84], [164, 102], [36, 102]], OCHRE, 6); K.shape(x, K.rnd(7507), [[88, 96], [112, 96], [112, 122], [88, 122]], CREAM, 5); K.line(x, K.rnd(7508), [[100, 106], [100, 114]], 5);
    });
    const out = Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL()]));
    if (ext.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.textBaseline = 'middle';
      const t = (s, px, py, sz, col, f, al) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.textAlign = al || 'center'; x.fillStyle = col || INK; x.fillText(s, px, py); };
      const wrap = (s, px, py, sz, w, lh, al, col) => { x.font = sz + 'px "Serif"'; let l = '', ls = []; for (const q of s.split(' ')) { if (x.measureText(l + q).width > w) { ls.push(l.trim()); l = ''; } l += q + ' '; } ls.push(l.trim()); ls.forEach((q, i) => t(q, px, py + (i - (ls.length - 1) / 2) * lh, sz, col, 'Serif', al)); };
      const tint = (c, col) => { const o = document.createElement('canvas'); o.width = c.width; o.height = c.height; const y = o.getContext('2d'); y.drawImage(c, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, o.width, o.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(c, 0, 0); return o; };
      x.drawImage(im.shot, 0, 0); x.fillStyle = 'rgba(10,5,13,' + (view === 'champion' ? .34 : .6) + ')'; x.fillRect(0, 0, 1920, 1080); if (view !== 'champion') x.drawImage(res.foire_fiche, C.FpX, C.FpY);
      if (view === 'champion') {
        x.drawImage(tint(res.foire_ticket, OCHRE), 960 - C.FcTitleW / 2, C.FcTitleY); t('Champion du festival', 960, C.FcTitleY + 54, 54, INK, 'Titre'); t('Le Hibou · 360 points', 960, C.FcTitleY + 107, 29, INK, 'SerifB');
        x.drawImage(im.foire_anneau_diable, 846, 282, 228, 251);
        const ch = (cx, a, w, h, s, l, bt, col) => { const X = cx - C.FcW / 2, Y = C.FcTop; x.drawImage(res.foire_choix, X, Y); x.drawImage(res[a] || im[a], X + 104 - w / 2, Y + 86 - h / 2, w, h); wrap(s, X + 194, Y + 88, 23, 262, 29, 'left'); x.drawImage(im[bt], cx - 200, Y + C.FcButton - 37, 400, 74); t(l, cx, Y + C.FcButton - 2, 26, col, 'SerifB'); };
        ch(C.FcLeft, 'foire_prix_pieces', 160, 136, 'Tout de suite, dans ta bourse.', 'PRENDRE 250 PIÈCES', 'bouton_jaune', INK); ch(C.FcRight, 'foire_anneau_diable', 116, 128, 'Allume-le sur la carte. Tu choisis seul les 3 routes suivantes.', "PRENDRE L'ANNEAU", 'bouton_rouge', CREAM);
        x.drawImage(tint(res.foire_ticket_petit, CREAM), 40, 850); x.drawImage(im.foire_medaille_2, 92, 875, 104, 123); t('Le Tir aux Yeux', 220, 887, 23, INK, 'Serif', 'left'); t('ARGENT · 70', 220, 933, 42, INK, 'SerifB', 'left'); t('+2 dents', 220, 981, 24, RED, 'SerifB', 'left');
      } else if (view === 'lots') {
        t('La Bouche', 960, C.FpY + C.FpLotTitle, 58, INK, 'Titre'); x.drawImage(im.foire_dent, 900, C.FpY + C.FpLotTeeth - 24, 38, 48); t('× 4', 950, C.FpY + C.FpLotTeeth, 32, INK, 'SerifB', 'left');
        const L = [['pieces', 'Des pièces', '+60 pièces.', 1, 1], ['fiole', 'Une fiole', 'Au hasard.', 2, 1], ['carte', 'Une carte rare', 'De ta classe, déjà améliorée.', 4, 1], ['relique', 'Une relique', 'Au hasard.', 7, 0]];
        L.forEach((q, k) => { const cx = 960 + (k - 1.5) * C.FpLotStep, Y = C.FpY;
          x.globalAlpha = q[4] ? 1 : .45; x.drawImage(res['foire_prix_' + q[0]], cx - 100, Y + C.FpLotArt); x.globalAlpha = 1; wrap(q[1], cx, Y + C.FpLotName, 25, 226, 30, 'center'); wrap(q[2], cx, Y + C.FpLotText, 20, 220, 26, 'center', '#4a4450');
          x.drawImage(im[q[4] ? 'bouton_jaune' : 'bouton_sombre'], cx - 110, Y + C.FpLotButton - 35, 220, 70); t(q[3] + (q[3] > 1 ? ' DENTS' : ' DENT'), cx, Y + C.FpLotButton - 2, 25, q[4] ? INK : CREAM, 'SerifB'); });
        t('En partant, chaque dent restante est rachetée.', 960, C.FpY + C.FpLotFoot, 20, '#4a4450');
      } else {
        x.save(); x.translate(C.FpX + C.FpDoorX, C.FpY + C.FpDoorY); x.rotate(-.035); x.drawImage(im.foire_porte_queue, -C.FpDoorW / 2, -C.FpDoorW * 540 / 680, C.FpDoorW, C.FpDoorW * 540 / 340); x.restore();
        const cx = C.FpX + C.FpColX, Y = C.FpY; t('La Queue du Diable', cx, Y + C.FpName, 58, INK, 'Titre'); t('PRÉCISION', cx, Y + C.FpSkill, 22, RED, 'SerifB'); wrap('Lance tes anneaux sur la queue du Diable. Elle bouge.', cx, Y + C.FpRule, 27, 620, 36, 'center');
        [40, 65, 85].forEach((v, k) => { const mx = cx + (k - 1) * C.FpMedalStep; x.drawImage(im['foire_medaille_' + (k + 1)], mx - 88, Y + C.FpMedal - 47, 80, 94); t(v + ' pts', mx + 4, Y + C.FpMedal - 16, 26, INK, 'SerifB', 'left'); t(k + 1 + (k ? ' dents' : ' dent'), mx + 4, Y + C.FpMedal + 16, 22, '#4a4450', 'Serif', 'left'); });
        t('Ton record : 71 · argent', cx, Y + C.FpRecord, 23, INK); x.drawImage(im.bouton_rouge, cx - 210, Y + C.FpPlay - 42, 420, 84); t('REJOUER · 25 PIÈCES', cx, Y + C.FpPlay - 2, 25, CREAM, 'SerifB'); t('Il te reste 2 revanches. Le meilleur score compte.', cx, Y + C.FpFoot, 20, '#4a4450');
      }
      out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, C, view });
  await b.close();
  for (const [n, u] of Object.entries(files)) {
    const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; }
    if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
