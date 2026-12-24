// Le choix d'un paquet après un combat (24 décembre) : une grande feuille par paquet, à bandeau de couleur.
//   paquet_feuille : la feuille crème et son cadre d'encre ; paquet_bandeau : le bandeau blanc cerné d'encre (teinté par le jeu).
//   node paquets.js <Resources/Ui | -> [maquette.png <capture 1920x1080 dont on garde le haut et le papier> <paquets.json>]
// paquets.json : [{ "name", "text", "mine", "links", "cards": [image de carte, …] }, …]. Mesures : UI/CombatScreen.Packs.cs (Pk…).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, shot, spec] = process.argv.slice(2), C = {}, ext = {}, cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Packs.cs'), 'utf8');
  for (const m of cs.matchAll(/\b(Pk\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const hues = [...cs.slice(cs.indexOf('PkHues')).split('\n')[0].matchAll(/0x(\w{6})/g)].map(m => '#' + m[1]);
  let packs = null;
  if (preview) {
    packs = JSON.parse(fs.readFileSync(spec, 'utf8')); ext.shot = b64(shot);
    for (const n of ['ruban_titre', 'bouton_jaune', 'bouton_creme']) ext[n] = b64([`Art/UI/${n}.png`, `Resources/Ui/${n}.png`].map(q => path.join(UNITY, q)).find(q => fs.existsSync(q)));
    packs.forEach((q, i) => q.cards.forEach((f, j) => ext['c' + i + '_' + j] = b64(f)));
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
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
    const out = Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL()]));
    if (packs) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.textBaseline = 'middle'; x.textAlign = 'center';
      x.drawImage(im.shot, 0, 0); for (let y = 280; y < 1080; y += 160) x.drawImage(im.shot, 520, 845, 1100, 40, 0, y, 1920, 160); x.drawImage(im.shot, 520, 845, 1100, 40, 260, 72, 1660, 210);
      const tint = (n, col) => { const c = document.createElement('canvas'); c.width = im[n] ? im[n].width : res[n].width; c.height = im[n] ? im[n].height : res[n].height; const y = c.getContext('2d'), s = im[n] || res[n]; y.drawImage(s, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, c.width, c.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(s, 0, 0); return c; };
      const t = (s, px, py, sz, col, f, sp) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.letterSpacing = (sp || 0) + 'px'; x.fillStyle = col || INK; x.fillText(s, px, py); }, wrap = (s, px, py, sz, w, col, f, lh) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.letterSpacing = '0px'; const L = ['']; s.split(' ').forEach(q => { const n = (L[L.length - 1] + ' ' + q).trim(); if (x.measureText(n).width > w) L.push(q); else L[L.length - 1] = n; }); L.forEach((l, i) => t(l, px, py + (i - (L.length - 1) / 2) * lh, sz, col, f)); };
      x.drawImage(tint('ruban_titre', '#e0a92e'), 550, 96, 820, 76); t('CHOISIS UN PAQUET', 960, 132, 38, INK, 'SerifB', 4); t('Ses 3 cartes entrent dans ton deck, 3 cartes de base en sortent.', 960, 202, 24);
      const n = packs.length, col = Math.min(600, 1800 / n), w = col - 16, inner = w - 34, cw = Math.min(C.PkCardW, (inner - 2 * C.PkCardGap) / 3); let hue = 0;
      packs.forEach((q, i) => {
        const cx = 960 + (i - (n - 1) / 2) * col, Y = C.PkTop, c = q.mine ? '#e0a92e' : hues[hue++ % hues.length];
        x.drawImage(res.paquet_feuille, cx - w / 2, Y, w, H); x.drawImage(tint('paquet_bandeau', c), cx - w / 2, Y, w, B);
        t(q.name.toUpperCase(), cx, Y + B / 2 + 1, 30, q.mine ? INK : CREAM, 'SerifB', 1.5); wrap(q.text, cx, Y + C.PkText, 20, inner - 10, INK, 'Serif', 28);
        if (q.mine) { x.fillStyle = INK; x.fillRect(cx - 81.5, Y - 25.5, 163, 37); x.fillStyle = CREAM; x.fillRect(cx - 79, Y - 23, 158, 32); t('TON STYLE', cx, Y - 6, 18, '#c2412b', 'SerifB', 1); }
        q.cards.forEach((_, j) => x.drawImage(im['c' + i + '_' + j], cx + (j - (q.cards.length - 1) / 2) * (cw + C.PkCardGap) - cw / 2, Y + C.PkCards + (C.PkCardW - cw) * 0.78, cw, cw * 1.5625));
        if (q.links) wrap(q.links, cx, Y + C.PkLinks + 8, 19, inner - 20, '#2f6b45', 'SerifB', 25);
        x.drawImage(im[q.mine ? 'bouton_jaune' : 'bouton_creme'], cx - 140, Y + C.PkButton - 31, 280, 62); t('PRENDRE', cx, Y + C.PkButton - 2, 25, INK, 'SerifB', 1);
      });
      x.drawImage(im.bouton_creme, 1500, 960, 240, 70); t('PASSER', 1620, 993, 26, INK, 'SerifB', 1); t('La table voit quel paquet tu prends, pas ses cartes.', 960, 998, 20);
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
