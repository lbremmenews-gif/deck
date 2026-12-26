// La fiche du héros, refaite (Loïc, 20 décembre : « des plus beaux menus… que le jeu sorte de son aspect beta, amateur »).
// Avant : un pavé gris foncé posé sur le lavis. Maintenant : une feuille du Livre punaisée à côté de la grande carte, écrite à l'encre,
// avec le nom, la vie et les pièces, les trois façons de jouer en liste, et le don de naissance dans un médaillon au soleil.
//   fiche_heros     la feuille (940 x 680 de papier, 40 px de marge pour l'ombre : toile 1020 x 760) ;
//   fiche_table     la même, étroite, pour la table en ligne (700 x 680, toile 780 x 760) ;
//   fiche_medaillon le médaillon du don : un soleil jaune cerné d'encre, le cœur crème (130 x 130) ;
//   fiche_punaise   la punaise rouge qui tient la feuille (44 x 44).
//   feuille_haute   une feuille haute pour l'écran du code en ligne (840 x 780, toile 920 x 860).
//   node fiche.js <Resources/Ui> [maquette.png fond.png]   (écrit aussi les .meta, copiés sur celui de jouet_salem.png)
// La maquette reprend les chiffres de UI/TitleMenu.cs (DrawHero).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = (f, mime) => 'data:' + mime + ';base64,' + fs.readFileSync(f).toString('base64');

(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  if (!outU) { console.log('usage : node fiche.js <Resources/Ui> [maquette.png fond.png]'); process.exit(1); }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(' + b64(path.join(UNITY, 'Art/Fonts', F[k]), 'font/ttf') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const ui = n => { for (const d of ['Art/UI', 'Resources/Ui']) { const f = path.join(UNITY, d, n + '.png'); if (fs.existsSync(f)) return b64(f, 'image/png'); } return null; };
  const ext = { paper: b64(path.join(HERE, 'outils/papier.png'), 'image/png') };
  if (preview) {
    ['notes_filet', 'notes_trait', 'picto_coeur', 'pastille_compte', 'signe_rat', 'notes_cul_de_lampe'].forEach(n => { ext[n] = ui(n); });
    if (process.argv[4] && fs.existsSync(process.argv[4])) ext.back = b64(process.argv[4], 'image/png');
  }
  const files = await p.evaluate(async ({ ext, wantPreview }) => {
    const K = window.inkKit, INK = K.INK, RED = K.RED, CREAM = K.CREAM, YELLOW = K.YELLOW;
    const im = {}; for (const k in ext) { if (!ext[k]) continue; const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const res = {};
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };

    const M = 40;
    const sheet = (name, W, H, seed) => mk(name, W + 2 * M, H + 2 * M, 1, c => {
      const r = K.rnd(seed);
      const edge = [[M, M], [M + W, M], [M + W, M + H], [M, M + H]];
      K.setAmp(1.6);
      c.save(); c.shadowColor = 'rgba(40,20,10,0.42)'; c.shadowBlur = 26; c.shadowOffsetX = 6; c.shadowOffsetY = 12; K.shape(c, K.rnd(seed), edge, '#e9dfc6', 0); c.restore();
      c.save(); K.wobblyPath(c, edge, K.rnd(seed), 1.6, true); c.clip();
      // le morceau de papier lu doit rester DANS papier.png (1920 x 1080) : avant, il en sortait par le bas et une bande plus claire,
      // sans grain, traversait le bas de la feuille (revue PC 20 du 20 déc.)
      const sw = Math.min(1500, 980 * (W + 2 * M) / (H + 2 * M));
      c.drawImage(im.paper, 120, 90, sw, sw * (H + 2 * M) / (W + 2 * M), 0, 0, W + 2 * M, H + 2 * M);
      c.fillStyle = 'rgba(244,234,208,0.38)'; c.fillRect(0, 0, W + 2 * M, H + 2 * M);
      const g = c.createRadialGradient(M + W / 2, M + H / 2, Math.min(W, H) * 0.3, M + W / 2, M + H / 2, Math.hypot(W, H) * 0.56);
      g.addColorStop(0, 'rgba(120,84,40,0)'); g.addColorStop(1, 'rgba(120,84,40,0.22)'); c.fillStyle = g; c.fillRect(0, 0, W + 2 * M, H + 2 * M);
      // un coin corné en bas à droite (ombre douce) et quelques rousseurs
      const cx = M + W, cy = M + H, q = c.createLinearGradient(cx - 70, cy - 70, cx, cy); q.addColorStop(0, 'rgba(90,60,30,0)'); q.addColorStop(1, 'rgba(90,60,30,0.16)');
      c.fillStyle = q; c.beginPath(); c.moveTo(cx - 90, cy); c.lineTo(cx, cy - 90); c.lineTo(cx, cy); c.fill();
      for (let i = 0; i < 8; i++) { const px = M + 30 + r() * (W - 60), py = M + 30 + r() * (H - 60), rad = 6 + r() * 15; const o = c.createRadialGradient(px, py, 0, px, py, rad); o.addColorStop(0, 'rgba(150,104,52,0.10)'); o.addColorStop(1, 'rgba(150,104,52,0)'); c.fillStyle = o; c.fillRect(px - rad, py - rad, 2 * rad, 2 * rad); }
      c.restore();
      K.shape(c, K.rnd(seed), edge, null, 4.5);
      const a = 15; K.line(c, r, [[M + a, M + a], [M + W - a, M + a], [M + W - a, M + H - a], [M + a, M + H - a], [M + a, M + a]], 1.4, INK, 1);
      // la marge rouge des cahiers, à gauche
      c.globalAlpha = 0.55; K.line(c, r, [[M + 40, M + a + 6], [M + 40, M + H - a - 6]], 1.6, RED, 1); c.globalAlpha = 1;
      K.setAmp(2.2);
    });
    sheet('fiche_heros', 940, 680, 9301);
    sheet('fiche_table', 700, 680, 9302);
    sheet('feuille_haute', 840, 780, 9303);   // l'écran du code de la table en ligne (Net/OnlineGame.cs), toile 920 x 860

    mk('fiche_medaillon', 130, 130, 2, c => {
      const r = K.rnd(9310), C = 65;
      K.rays(c, r, C, C, 44, 63, 18, 10, YELLOW, RED, 2);
      K.blob(c, r, C, C, 46, 46, YELLOW, 2.8);
      K.blob(c, r, C, C, 38, 38, CREAM, 2.2);
    });
    mk('fiche_punaise', 44, 44, 3, c => {
      const r = K.rnd(9320);
      c.save(); c.globalAlpha = 0.3; K.blob(c, r, 25, 27, 13, 9, '#3a2010', 0); c.restore();
      K.blob(c, r, 22, 21, 13, 13, RED, 2.2);
      K.blob(c, r, 22, 21, 6, 6, '#8f2d1d', 0);
      c.globalAlpha = 0.8; K.blob(c, r, 17, 16, 3.4, 2.6, '#f6d9cf', 0); c.globalAlpha = 1;
    });

    const out = {};
    for (const k in res) out[k] = res[k].toDataURL('image/png');

    if (wantPreview) {
      // mêmes chiffres que DrawHero (seul : feuille de x 176 à 1116, y 100 à 780)
      const X = 176, Y = 100, W = 940, H = 680;
      const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d');
      if (im.back) x.drawImage(im.back, 0, 0, 1920, 1080); else { x.fillStyle = '#e8d8cc'; x.fillRect(0, 0, 1920, 1080); }
      const put = (n, cx, cy, w, h, rot, al) => { const i = res[n] || im[n]; if (!i) return; x.save(); x.translate(cx, cy); if (rot) x.rotate(rot); if (al !== undefined) x.globalAlpha = al; x.drawImage(i, -w / 2, -h / 2, w, h); x.restore(); };
      const font = (sz, bold, it) => (it ? 'italic ' : '') + sz + 'px "' + (bold ? 'SerifB' : 'Serif') + '"';
      const txt = (s, px, py, sz, col, o) => { o = o || {}; x.font = font(sz, o.bold, o.it); x.fillStyle = col; x.textAlign = o.al || 'left'; x.textBaseline = 'middle'; x.letterSpacing = (o.sp || 0) + 'px'; x.fillText(s, px, py); x.letterSpacing = '0px'; return x.measureText(s).width; };
      const wrap = (s, sz, w, bold) => { x.font = font(sz, bold); const o = []; let cur = ''; s.split(' ').forEach(wd => { const t = cur ? cur + ' ' + wd : wd; if (x.measureText(t).width > w && cur) { o.push(cur); cur = wd; } else cur = t; }); if (cur) o.push(cur); return o; };
      x.save(); x.translate(X + W / 2, Y + H / 2); x.rotate(-0.006); x.drawImage(res.fiche_heros, -W / 2 - M, -H / 2 - M, W + 2 * M, H + 2 * M); x.restore();
      put('fiche_punaise', X + W / 2, Y + 18, 40, 40);
      const L = X + 80;   // après la marge rouge
      txt('FICHE DU HÉROS  ·  ARCANE 0  ·  LE MAT', L, Y + 56, 16, RED, { bold: 1, sp: 3 });
      txt('LE RAT', L - 4, Y + 120, 72, INK, { bold: 1, sp: 2 });
      put('picto_coeur', L + 16, Y + 190, 34, 34); txt('70 PV', L + 42, Y + 191, 26, '#a8321f', { bold: 1 });
      put('pastille_compte', L + 196, Y + 190, 30, 30); txt('30 pièces', L + 220, Y + 191, 26, '#8a5d12', { bold: 1 });
      put('notes_filet', X + W / 2 + 20, Y + 232, W - 140, 16);
      txt('SA FAÇON DE JOUER', L, Y + 270, 17, RED, { bold: 1, sp: 4 });
      const styles = [['La Pluie', 'des Babioles à 0 énergie et des Copies de ses cartes.'], ['Le Bonneteau', 'enchaîne les cartes, la dernière frappe pour toutes.'], ['La Saisie', 'pose du Gage sur un ange ; il tombe dès que ses PV descendent à ce Gage.']];
      let y = Y + 304; const fs = 23, lh = 31;
      styles.forEach(s => {
        x.fillStyle = RED; x.beginPath(); x.moveTo(L + 8, y - 7); x.lineTo(L + 15, y); x.lineTo(L + 8, y + 7); x.lineTo(L + 1, y); x.fill();
        const words = wrap(s[0] + ' : ' + s[1], fs, W - 190);
        words.forEach((ln, i) => { if (i === 0) { const bw = txt(s[0], L + 30, y, fs, INK, { bold: 1 }); txt(ln.slice(s[0].length), L + 30 + bw, y, fs, INK); } else txt(ln, L + 30, y, fs, INK); y += lh; });
        y += 10;
      });
      put('notes_trait', X + W / 2 + 20, Y + 500, W - 140, 8, 0, 0.5);
      put('fiche_medaillon', L + 56, Y + 588, 124, 124); put('signe_rat', L + 56, Y + 588, 60, 60);
      txt('DON DE NAISSANCE', L + 140, Y + 543, 16, RED, { bold: 1, sp: 4 });
      txt('Mains Lestes', L + 140, Y + 576, 28, INK, { bold: 1 });
      wrap('Au début de chaque combat, reçoit 2 Babioles (0 énergie, 4 dégâts).', 21, W - 300).forEach((ln, i) => txt(ln, L + 140, Y + 614 + i * 27, 21, '#3b342c', { it: 1 }));
      out.apercu = c.toDataURL('image/png');
    }
    return out;
  }, { ext, wantPreview: !!preview });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'images');
})();
