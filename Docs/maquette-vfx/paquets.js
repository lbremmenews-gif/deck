// Le choix d'un paquet après un combat (24 décembre) : une grande feuille par paquet, à bandeau de couleur.
//   paquet_feuille : la feuille crème et son cadre d'encre ; paquet_bandeau : le bandeau blanc cerné d'encre (teinté par le jeu).
//   paquet_cout : le soleil du coût ; paquet_losange : le losange de la rareté (blanc, teinté par le jeu).
//   node paquets.js <Resources/Ui | -> [maquette.png <capture 1920x1080 dont on garde la barre du haut> <vue.json>]
// vue.json, le choix : [{ "name", "text", "mine", "links", "cards": [{ "id", "name", "text", "cost", "kind", "gem" }, …] }, …] ; le choix fait :
// { "took", "gold", "fioles": [[qui, nom, image], …], "heroes": [{ "id", "name", "dmg", "combo", "hit" }, …] }.
// Mesures : UI/CombatScreen.Packs.cs (Pk…), CombatScreen.RewardStage.cs (Rs…), CombatScreen.NoticeStage.cs (Ns…, la scène sauge derrière).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, shot, spec] = process.argv.slice(2), C = {}, ext = {}, cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Packs.cs'), 'utf8');
  for (const m of cs.matchAll(/\b(Pk\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  for (const n of ['RewardStage', 'NoticeStage']) for (const m of fs.readFileSync(path.join(UNITY, `Scripts/UI/CombatScreen.${n}.cs`), 'utf8').matchAll(/\b((?:Rs|Ns)\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const hues = [...cs.slice(cs.indexOf('PkHues')).split('\n')[0].matchAll(/0x(\w{6})/g)].map(m => '#' + m[1]);
  let packs = null;
  if (preview) {
    packs = JSON.parse(fs.readFileSync(spec, 'utf8')); ext.shot = b64(shot);
    for (const n of ['ruban_titre', 'bouton_jaune', 'bouton_creme']) ext[n] = b64([`Art/UI/${n}.png`, `Resources/Ui/${n}.png`].map(q => path.join(UNITY, q)).find(q => fs.existsSync(q)));
    for (const n of ['notes_rayons', 'avis_rideau', 'avis_lambrequin', 'billet_papier']) ext[n] = b64(path.join(UNITY, `Resources/Ui/${n}.png`));
    if (packs.heroes) { packs.heroes.forEach(q => ext['h_' + q.id] = b64(path.join(UNITY, `Resources/CardFlips/flip_${q.id}.png`))); (packs.fioles || []).forEach((q, i) => ext['f' + i] = b64(q[2])); }
    else ext.fond = b64(path.join(UNITY, 'Resources/Ui/carte_fond_dessin.png')), packs.forEach((q, i) => q.cards.forEach(f => ext['c_' + f.id] = b64(path.join(UNITY, `Resources/CardArt/${f.id}.png`))));
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf', TexteB: 'MelchisedecTexte-Bold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, C, hues, packs }) => {
    const K = window.inkKit, im = {}, res = {}, W = 584, H = C.PkH, B = C.PkBand, INK = '#15131a', CREAM = '#f3e8cd';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c; };
    const box = (w, h, d) => [[d, d], [w - d, d], [w - d, h - d], [d, h - d]];
    mk('paquet_feuille', W, H, x => { K.setAmp(1.6); const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#f8f0da'); g.addColorStop(1, '#efe3c4'); K.shape(x, K.rnd(9801), box(W, H, 5), g, 5.5); });
    mk('paquet_bandeau', W, B, x => { K.setAmp(1.6); K.shape(x, K.rnd(9803), box(W, B, 5), '#ffffff', 5.5); });
    const star = (n, a, b, c) => Array.from({ length: n * 2 }, (_, i) => { const t = i * Math.PI / n - Math.PI / 2, q = i % 2 ? b : a; return [c + q * Math.cos(t), c + q * Math.sin(t)]; });
    mk('paquet_cout', 92, 92, x => { K.setAmp(0.8); K.shape(x, K.rnd(9811), star(14, 43, 34, 46), '#e0a92e', 4.5); K.shape(x, K.rnd(9813), star(12, 30, 30, 46), '#ecb93f', 4); });
    mk('paquet_losange', 52, 52, x => { K.setAmp(0.8); K.shape(x, K.rnd(9815), [[26, 5], [47, 26], [26, 47], [5, 26]], '#ffffff', 5); });
    const out = Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL()]));
    if (packs) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.textBaseline = 'middle'; x.textAlign = 'center';
      const tint = (n, col) => { const c = document.createElement('canvas'); c.width = im[n] ? im[n].width : res[n].width; c.height = im[n] ? im[n].height : res[n].height; const y = c.getContext('2d'), s = im[n] || res[n]; y.drawImage(s, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, c.width, c.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(s, 0, 0); return c; };
      const t = (s, px, py, sz, col, f, sp) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.letterSpacing = (sp || 0) + 'px'; x.fillStyle = col || INK; x.fillText(s, px, py); }, wrap = (s, px, py, sz, w, col, f, lh) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.letterSpacing = '0px'; const L = ['']; s.split(' ').forEach(q => { const n = (L[L.length - 1] + ' ' + q).trim(); if (x.measureText(n).width > w) L.push(q); else L[L.length - 1] = n; }); L.forEach((l, i) => t(l, px, py + (i - (L.length - 1) / 2) * lh, sz, col, f)); };
      // la scène : fond sauge, rayons, rideaux, frise sous la barre du jeu
      const FLAT = '#42694a', CLOTH = '#335439', GOLD = '#f0c04a', RS = C.NsRaysSize;
      x.fillStyle = FLAT; x.fillRect(0, 0, 1920, 1080); x.globalAlpha = C.NsRays; x.drawImage(im.notes_rayons, 960 - RS / 2, 590 - RS / 2, RS, RS); x.globalAlpha = 1;
      const cu = tint('avis_rideau', CLOTH); x.drawImage(cu, 0, 0); x.save(); x.translate(1920, 0); x.scale(-1, 1); x.drawImage(cu, 0, 0); x.restore(); x.drawImage(tint('avis_lambrequin', CLOTH), 0, 52);
      x.drawImage(im.shot, 0, 0, 1920, 62, 0, 0, 1920, 62);
      const done = !!packs.heroes, rw = done ? 640 : 820; x.drawImage(tint('ruban_titre', '#e0a92e'), 960 - rw / 2, 96, rw, 76); t(done ? 'VICTOIRE' : 'CHOISIS UN PAQUET', 960, 132, done ? 46 : 38, INK, 'SerifB', done ? 5 : 4);
      const gold = done ? packs.gold : 15, gx = C.RsCoinX - 26, gy = C.RsCoinY - C.RsCoinH / 2; x.fillStyle = INK; x.fillRect(gx - 3, gy - 3, C.RsCoinW + 6, C.RsCoinH + 6); x.fillStyle = CREAM; x.fillRect(gx, gy, C.RsCoinW, C.RsCoinH);
      x.fillStyle = '#e0a92e'; x.beginPath(); x.arc(C.RsCoinX, C.RsCoinY, 15, 0, 7); x.fill(); x.lineWidth = 3; x.strokeStyle = INK; x.stroke(); x.textAlign = 'left'; t('+' + gold + ' PIÈCES', C.RsCoinX + 28, C.RsCoinY, 25, INK, 'SerifB', 1); x.textAlign = 'center';
      if (done) {
        const HU = { rat: '#c2412b', crapaud: '#4f7d55', hibou: '#d49a16', serpent: '#2b4f8f', poisson: '#3f8f9a', chien: '#a5683a' }, HS = packs.heroes, tags = q => (q.hit ? 1 : 0) + (q.combo ? 1 : 0), h = C.RsH + C.RsTagStep * Math.max(...HS.map(tags)), best = Math.max(...HS.map(q => q.dmg));
        HS.forEach((q, i) => {
          const cx = 960 + (i - (HS.length - 1) / 2) * C.RsStep, L = cx - C.RsW / 2, Y = C.RsTop, dk = q.id === 'hibou' ? 0.2 : 0.1, hx = HU[q.id], col = '#' + [1, 3, 5].map((k, j) => Math.round(parseInt(hx.slice(k, k + 2), 16) * (1 - dk) + [21, 19, 26][j] * dk).toString(16).padStart(2, '0')).join('');
          x.drawImage(res.paquet_feuille, L, Y, C.RsW, h); x.drawImage(tint('paquet_bandeau', col), L, Y, C.RsW, C.RsBand); t(q.name, cx, Y + C.RsBand / 2, 27, CREAM, 'SerifB', 2);
          const f = im['h_' + q.id]; x.fillStyle = 'rgba(21,19,26,.22)'; x.fillRect(L + 36, Y + C.RsCardY + 12, C.RsCardW, C.RsCardH); x.drawImage(f, 0, 0, f.width / 9, f.height / 6, L + 26, Y + C.RsCardY, C.RsCardW, C.RsCardH);
          const tx = cx + (C.RsCardW + 26) / 2; t('' + q.dmg, tx, Y + C.RsCardY + 76, 68, '#c2412b', 'SerifB'); t('dégâts', tx, Y + C.RsCardY + 134, 24);
          x.fillStyle = '#c9bfa8'; x.fillRect(L + 26, Y + C.RsBarY - 8, C.RsW - 52, 16); x.fillStyle = '#c2412b'; x.fillRect(L + 26, Y + C.RsBarY - 8, (C.RsW - 52) * q.dmg / best, 16);
          let k = 0; [q.hit && ['PLUS GROS COUP  ' + q.hit, '#e0ac35', INK], q.combo && ['ENCHAÎNEMENT  ×' + q.combo, CREAM, '#2b4f8f']].filter(Boolean).forEach(g => { const y = Y + C.RsTagY + C.RsTagStep * k++; x.fillStyle = INK; x.fillRect(L + 28, y - 20, C.RsW - 56, 40); x.fillStyle = g[1]; x.fillRect(L + 30, y - 18, C.RsW - 60, 36); t(g[0], cx, y, 19, g[2], 'SerifB', 1); });
        });
        let y = C.RsTop + h; const fi = packs.fioles || [];
        if (fi.length) { fi.forEach((q, i) => { const cx = 960 + (i - (fi.length - 1) / 2) * 330, g = im['f' + i], fh = 46, fw = g.width * fh / g.height; x.drawImage(g, cx - 124 - fw / 2, y + 58 - fh / 2, fw, fh); x.textAlign = 'left'; t(q[0], cx - 88, y + 46, 15, q[0] === 'TOI' ? GOLD : CREAM, 'SerifB', 1); t(q[1], cx - 88, y + 69, 18, CREAM); x.textAlign = 'center'; }); y += 84; }
        t('Tu as pris « ' + packs.took + ' ».', 960, y + 64, 26, CREAM); t('Choix fait. En attente des autres…', 960, y + 128, 30, GOLD, 'SerifB');
        out.__vue = m.toDataURL(); return out;
      }
      t('Ses 3 cartes entrent dans ton deck.', 960, 202, 25, CREAM);
      const n = packs.length, col = Math.min(600, 1800 / n), w = col - 16, inner = w - 34, low = packs.some(q => q.links) ? C.PkLinks - 18 : C.PkCardsLow, rh = Math.min(C.PkRowMax, (low - C.PkCards - 2 * C.PkCardGap) / 3), rs = rh + C.PkCardGap; let hue = 0;
      packs.forEach((q, i) => {
        const cx = 960 + (i - (n - 1) / 2) * col, Y = C.PkTop, c = q.mine ? '#e0a92e' : hues[hue++ % hues.length];
        x.drawImage(res.paquet_feuille, cx - w / 2, Y, w, H); x.drawImage(tint('paquet_bandeau', c), cx - w / 2, Y, w, B);
        t(q.name.toUpperCase(), cx, Y + B / 2 + 1, 30, q.mine ? INK : CREAM, 'SerifB', 1.5); wrap(q.text, cx, Y + C.PkText, 20, inner - 10, INK, 'Serif', 28);
        if (q.mine) { x.fillStyle = INK; x.fillRect(cx - 81.5, Y - 25.5, 163, 37); x.fillStyle = CREAM; x.fillRect(cx - 79, Y - 23, 158, 32); t('TON STYLE', cx, Y - 6, 18, '#c2412b', 'SerifB', 1); }
        q.cards.forEach((o, j) => {
          const cy = Y + (C.PkCards + low) / 2 + (j - (q.cards.length - 1) / 2) * rs, T = cy - rh / 2, L = cx - inner / 2 + C.PkInset, aw = Math.round(rh * 324 / 224), tx = L + aw + 20, tw = cx + inner / 2 - tx;
          if (j) { x.fillStyle = '#cdbf9f'; x.fillRect(cx - inner / 2 + 4, cy - rs / 2 - 1, inner - 8, 2); }
          x.drawImage(tint('fond', { attaque: '#e8946a', parade: '#8fb4d6', pouvoir: '#b39ad2' }[o.kind]), L, T, aw, rh); x.drawImage(im['c_' + o.id], L, T, aw, rh);
          const u = C.PkSun; x.drawImage(res.paquet_cout, L + 8 - u / 2, T + 8 - u / 2, u, u); t('' + o.cost, L + 8, T + 9, 25, INK, 'TexteB');
          x.textAlign = 'left'; t(o.name, tx, T + 16, 30, INK, 'Titre'); if (o.gem) x.drawImage(tint('paquet_losange', o.gem), cx + inner / 2 - 26, T + 4, 26, 26);
          let sz = 23, Z; for (; sz >= 15; sz--) { x.font = sz + 'px Texte'; Z = ['']; o.text.split(' ').forEach(k => { const n = (Z[Z.length - 1] + ' ' + k).trim(); if (x.measureText(n).width > tw) Z.push(k); else Z[Z.length - 1] = n; }); if (Z.length * sz * 1.2 <= rh - 38) break; }
          Z.forEach((l, k) => t(l, tx, T + 38 + sz * 1.2 * (k + 0.5), sz, INK, 'Texte')); x.textAlign = 'center'; console.log(o.name, sz, Z.length);
        });
        if (q.links) wrap(q.links, cx, Y + C.PkLinks + 8, 19, inner - 20, '#2f6b45', 'SerifB', 25);
        x.drawImage(im[q.mine ? 'bouton_jaune' : 'bouton_creme'], cx - 140, Y + C.PkButton - 31, 280, 62); t('PRENDRE', cx, Y + C.PkButton - 2, 25, INK, 'SerifB', 1);
      });
      x.drawImage(im.bouton_creme, 1500, 960, 240, 70); t('PASSER', 1620, 993, 26, INK, 'SerifB', 1); t('La table voit quel paquet tu prends, pas ses cartes.', 960, 998, 22, CREAM);
      out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, C, hues, packs });
  await b.close();
  for (const [n, u] of Object.entries(files)) {
    const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; }
    if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
