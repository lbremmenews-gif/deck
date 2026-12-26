// L'enluminure de la page de droite de la carte (24 décembre, « trop austère ») : un grand panneau blanc teinté par le jeu (UI/CombatScreen.Compass.cs,
// PagePlate), bleu derrière la boussole, violet derrière la boule. Mesures Pn… et Compass… lues dans ce fichier.
//   page_enluminure : cadre d'encre, filet, soleil de rayons autour de la boussole, petites étoiles ; fleche_courbe_claire : la flèche de la consigne, en crème.
//   node enluminure.js <Resources/Ui | -> [maquette.png <capture de la carte 1920x1080> <boussole | boule | chiffre> <étage 1 à 6 : son paysage derrière la boussole>]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64'), ui = n => b64(['Resources/Ui', 'Art/UI'].map(d => path.join(UNITY, d, n + '.png')).find(f => fs.existsSync(f)));
(async () => {
  const [outU, preview, shot, vue = 'boussole', etage] = process.argv.slice(2), C = {}, cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Compass.cs'), 'utf8');
  for (const m of cs.matchAll(/\b((?:Pn|Compass)[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const fr = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Fresque.cs'), 'utf8'), horizons = ((fr.match(/FresqueHorizon = \{([^}]*)\}/) || [])[1] || '').split(',').map(parseFloat), voile = '#' + ((fr.match(/FresqueVeil = UiKit\.Hex\(0x(\w+)\)/) || [])[1] || 'a0a0a8');
  const hue = n => '#' + cs.match(new RegExp(n + ' = UiKit\\.Hex\\(0x(\\w+)\\)'))[1], ext = { fleche: ui('fleche_courbe') };
  if (etage) ext.fresque = b64(path.join(UNITY, `Resources/Decors/fresque_${etage}.jpg`)); if (preview) { ext.shot = b64(shot); for (const n of ['boussole_cadran', 'boussole_aiguille', 'boussole_oeil', 'boussole_pupille', 'panneau_dir_0', 'panneau_dir_1', 'panneau_dir_2', 'panneau_dir_3', 'case_tuile', 'boule_rayons', 'boule_socle', 'boule_verre', 'boule_brume', 'boule_reflet', 'fleche_suite', 'bouton_creme', 'motif_etage_1', 'souligne_encre']) ext[n] = ui(n); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const files = await p.evaluate(async ({ ext, C, blue, violet, vue, etage, horizons, voile }) => {
    const K = window.inkKit, im = {}, res = {}, INK = '#15131a', CREAM = '#efe4c8', GOLD = '#f0c04a', W = C.PnW, H = C.PnH, X = 950;
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c; }, box = d => [[d, d], [W - d, d], [W - d, H - d], [d, H - d]];
    mk('page_enluminure', W, H, x => {
      K.setAmp(1.8); K.shape(x, K.rnd(6101), box(5), '#ffffff', 6); x.save(); x.beginPath(); x.rect(8, 8, W - 16, H - 16); x.clip();
      const cx = C.CompassX - X, cy = C.CompassY - C.PnY, r = K.rnd(6102); x.fillStyle = '#e4e4e4';
      for (let k = 0; k < 20; k++) { const a = k * Math.PI / 10, w = Math.PI / 20 * .92; x.beginPath(); x.moveTo(cx + Math.cos(a - w) * 122, cy + Math.sin(a - w) * 122); x.lineTo(cx + Math.cos(a - w) * 1100, cy + Math.sin(a - w) * 1100); x.lineTo(cx + Math.cos(a + w) * 1100, cy + Math.sin(a + w) * 1100); x.lineTo(cx + Math.cos(a + w) * 122, cy + Math.sin(a + w) * 122); x.fill(); }
      x.restore(); K.setAmp(1.1); K.wobblyPath(x, box(17), K.rnd(6103), 1.1, true); x.strokeStyle = '#a9a9a9'; x.lineWidth = 2.5; x.stroke();
      [[30, 30], [W - 30, 30], [W - 30, H - 30], [30, H - 30]].forEach(([a, b]) => { x.fillStyle = '#ffffff'; x.fillRect(a - 16, b - 16, 32, 32); x.fillStyle = '#a9a9a9'; x.beginPath(); for (let i = 0; i < 8; i++) { const q = i * Math.PI / 4, d = i % 2 ? 4 : 13; x.lineTo(a + Math.cos(q) * d, b + Math.sin(q) * d); } x.fill(); });
    });
    // le même cadre, vide : il se pose sur le paysage de l'étage (CombatScreen.Fresque.cs, FresqueView)
    mk('page_enluminure_trait', W, H, x => {
      K.setAmp(1.1); K.wobblyPath(x, box(17), K.rnd(6103), 1.1, true); x.strokeStyle = 'rgba(239,228,200,.5)'; x.lineWidth = 2.5; x.stroke();
      [[30, 30], [W - 30, 30], [W - 30, H - 30], [30, H - 30]].forEach(([a, b]) => { x.fillStyle = GOLD; x.strokeStyle = INK; x.lineWidth = 3; x.lineJoin = 'round'; x.beginPath(); for (let i = 0; i < 8; i++) { const q = i * Math.PI / 4, d = i % 2 ? 5 : 15; x.lineTo(a + Math.cos(q) * d, b + Math.sin(q) * d); } x.closePath(); x.stroke(); x.fill(); });
      K.setAmp(1.8); K.shape(x, K.rnd(6101), box(5), null, 6);
    });
    mk('fleche_courbe_claire', im.fleche.width, im.fleche.height, x => { x.drawImage(im.fleche, 0, 0); x.globalCompositeOperation = 'source-in'; x.fillStyle = GOLD; x.fillRect(0, 0, 999, 999); });
    const out = Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL()]));
    if (im.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.textBaseline = 'middle'; x.drawImage(im.shot, 0, 0);
      const t = (s, px, py, sz, col, f, sp, al) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.letterSpacing = (sp || 0) + 'px'; x.textAlign = al || 'center'; if (im.fresque && col !== INK) { x.lineJoin = 'round'; x.strokeStyle = INK; x.lineWidth = 5.5; x.strokeText(s, px, py); } x.fillStyle = col; x.fillText(s, px, py); }, P = (n, cx, cy, w, h) => x.drawImage(im[n], cx - w / 2, cy - h / 2, w, h);
      const tint = (i, col) => { const c = document.createElement('canvas'); c.width = i.width; c.height = i.height; const y = c.getContext('2d'); y.drawImage(i, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, c.width, c.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(i, 0, 0); return c; };
      // la rangée des joueurs remonte de 32 ; le papier derrière est repris de la capture
      const row = document.createElement('canvas'); row.width = 930; row.height = 84; row.getContext('2d').drawImage(im.shot, 945, 226, 930, 84, 0, 0, 930, 84); for (let y = 185; y < 652; y += 60) x.drawImage(im.shot, 945, 896, 930, 60, 945, y, 930, 60); x.drawImage(row, 945, 194);
      x.drawImage(tint(res.page_enluminure, vue === 'boussole' ? blue : violet), X, C.PnY);
      if (im.fresque) { const e = etage - 1, S = im.fresque.width, w = W - 18, h = H - 18, sh = S * h / w, sy = S * horizons[e] - sh / 2; x.drawImage(im.fresque, 0, sy, S, sh, X + 9, C.PnY + 9, w, h); x.globalCompositeOperation = 'multiply'; x.fillStyle = voile; x.fillRect(X + 9, C.PnY + 9, w, h); x.globalCompositeOperation = 'source-over'; x.drawImage(res.page_enluminure_trait, X, C.PnY); }
      if (vue === 'boussole') { const D = C.CompassSize, cx = C.CompassX, cy = C.CompassY, half = D / 2; x.fillStyle = CREAM; x.beginPath(); x.arc(cx, cy, half - 3, 0, 7); x.fill(); P('boussole_cadran', cx, cy, D, D); P('boussole_aiguille', cx, cy, D, D); P('boussole_oeil', cx, cy, 54, 54); P('boussole_pupille', cx, cy + 1, 20, 20);
        ['NORD', 'EST', 'SUD', 'OUEST'].forEach((n, d) => { const v = d % 2 === 0, w = v ? 200 : 236, h = v ? 62 : 60, sx = d === 1 ? 1 : d === 3 ? -1 : 0, sy = d === 2 ? 1 : d === 0 ? -1 : 0, a = cx + sx * (half + 14 + w / 2), b = cy + sy * (half + 4 + h / 2); P('panneau_dir_' + d, a, b, w, h); t(n, v ? a : a - sx * 17, v ? b - sy * 11 + 6 : b, v ? 24 : 26, INK, 'SerifB', 2);
          const mx = v ? a + w / 2 + 39 : d === 1 ? a - w / 2 + 31 : a + w / 2 - 31, my = v ? b - sy * 4 : b + h / 2 + 32; x.drawImage(tint(im.case_tuile, d === 3 ? '#d8cba9' : '#556b57'), mx - 25, my - 25, 50, 50); if (d === 3) t('déjà traversée', mx - 37, my, 21, CREAM, 'Serif', 0, 'right'); });
        t('À TOI :', 1130, 312, 24, GOLD, 'SerifB', 1); x.fillStyle = INK; x.fillRect(967.5, 330.5, 325, 47); x.fillStyle = '#e0ac35'; x.fillRect(970, 333, 320, 42); t('CLIQUE UNE DIRECTION', 1130, 353, 21, INK, 'SerifB', .5); x.drawImage(res.fleche_courbe_claire, 1118, 379, 64, 48);
      } else { const s = vue === 'boule' ? 290 : 270, cx = vue === 'boule' ? 1415 : 1108, cy = vue === 'boule' ? 450 : 466, gy = .05625 * s; x.drawImage(im.boule_rayons, cx - s / 2, cy - s / 2 - gy, s, s); P('boule_socle', cx, cy, s, s); P('boule_verre', cx, cy, s, s); P('boule_brume', cx, cy - gy, s * .68, s * .68); P('boule_reflet', cx, cy, s, s);
        if (vue === 'boule') { t('À TOI, CHEF :', 1118, 366, 22, GOLD, 'SerifB', 1); t('CLIQUE LA BOULE', 1118, 400, 26, CREAM, 'SerifB', 0); P('fleche_suite', 1118, 452, 140, 51); ['elle te dira, à toi seul,', 'à combien de pas', 'est la Porte'].forEach((l, i) => t(l, 1118, 503 + i * 25, 19, CREAM)); t('Encore 12 s, sinon la table élit un autre Chef.', 1415, 618, 20, CREAM, 'SerifB'); }
        else { t('4', cx, cy - gy - s * .03, s * .3, '#c2412b', 'SerifB'); t('PAS', cx, cy - gy + s * .165, s * .07, INK, 'SerifB', 1); t('Ce que tu annonces à la table :', 1270, 329, 24, CREAM, 'SerifB', 0, 'left'); for (let k = 1; k <= 12; k++) { const a = 1335 + (k - 1) % 4 * 146, b = 386 + Math.floor((k - 1) / 4) * 64; P('bouton_creme', a, b, 136, 56); t('' + k, a, b - 2, 28, INK, 'SerifB'); } t('Encore 24 s, sinon la table élit un autre Chef.', 1270, 566, 21, CREAM, 'SerifB', 0, 'left'); } }
      out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, C, blue: hue('PnBlue'), violet: hue('PnViolet'), vue, etage, horizons, voile });
  await b.close();
  for (const [n, u] of Object.entries(files)) { const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; } if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex'))); }
})();
