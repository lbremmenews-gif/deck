// Les anges de la Collection, rangés par lieu (24 décembre) : un bandeau peint par lieu, pris au fond de ses combats, puis ses anges.
//   bandeau_lieu 1768 x 214 : le cadre d'encre du bandeau ; plaque_lieu 520 x 214 : la plaque du nom, claire, teintée par le jeu.
//   node bestiaire.js <Resources/Ui | -> [maquette.png [défilement en px [capture d'un onglet de la Collection]]]
// Mêmes mesures que UI/CombatScreen.Bestiary.cs (Be… et BestiaryPlaces, lus dans ce fichier) ; textes : dotnet run --project Prototype/Sim -- anges.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto'), { execFileSync } = require('child_process');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, scroll = '0', shot] = process.argv.slice(2), C = {}, ext = {}; let places = [];
  const src = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Bestiary.cs'), 'utf8');
  for (const m of src.matchAll(/\b(Be\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  if (preview) {
    const names = Object.fromEntries([...fs.readFileSync(path.join(UNITY, 'Scripts/UI/GreyboxArt.cs'), 'utf8').matchAll(/case "(\w+)": return "(\w+)";/g)].map(m => [m[1], m[2]]));
    const foes = execFileSync('dotnet', ['run', '--project', path.resolve(HERE, '../../Prototype/Sim'), '-c', 'Release', '--', 'anges'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).split('\n').map(l => l.split('|')).filter(l => l.length === 7);
    const own = Object.fromEntries([...src.matchAll(/case "(\w+)": return "([^"]+)";/g)].map(m => [m[1], m[2]])); foes.forEach(f => { f[6] = own[f[1]] || f[6]; });
    places = [...src.matchAll(/\((\d), "([^"]+)", "([^"]+)", "(\w+)", ([\d.]+)f, 0x(\w+)\)/g)].map(m => ({ hue: '#' + m[6], name: m[2], motto: m[3], art: m[4], top: +m[5], foes: foes.filter(f => f[0] === m[1] && f[6]) }));
    places.forEach(p => { ext['d_' + p.art] = b64(path.join(UNITY, 'Resources/Decors', p.art + '.jpg')); p.foes.forEach(f => { f[7] = names[f[1]] || 'possede'; ext['c_' + f[7]] = b64(path.join(UNITY, 'Art/Placeholders/carte_' + f[7] + '.png')); }); });
    ext.paper = b64(path.join(HERE, 'outils/papier.png')); if (shot) ext.shot = b64(shot);
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, places, C, scroll, wantPreview }) => {
    const K = window.inkKit, { INK, RED } = K, im = {}, res = {};
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };
    mk('bandeau_lieu', 1768, C.BeBandH, 1, c => { K.setAmp(1.7); K.shape(c, K.rnd(9701), [[4, 4], [1764, 4], [1764, C.BeBandH - 4], [4, C.BeBandH - 4]], null, 5.5); K.setAmp(2.2); });
    mk('plaque_lieu', C.BePlaque, C.BeBandH, 1, c => { const h = C.BeBandH - 4, w = C.BePlaque; K.setAmp(1.7); const e = [[4, 4], [w - 8, 4], [w - 52, h], [4, h]]; K.shape(c, K.rnd(9702), e, '#d8d8d8', 0); c.save(); K.wobblyPath(c, e, K.rnd(9702), 1.7, true); c.clip(); c.fillStyle = '#ffffff';
      for (let i = 0; i < 22; i++) { const a = i * Math.PI / 11 + 0.1, d = Math.PI / 22; c.beginPath(); c.moveTo(60, h); c.lineTo(60 + 900 * Math.cos(a), h + 900 * Math.sin(a)); c.lineTo(60 + 900 * Math.cos(a + d), h + 900 * Math.sin(a + d)); c.fill(); } c.restore(); K.shape(c, K.rnd(9702), e, null, 5.5); K.setAmp(2.2); });
    const tint = (img, col) => { const c = document.createElement('canvas'); c.width = img.width; c.height = img.height; const y = c.getContext('2d'); y.drawImage(img, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, c.width, c.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(img, 0, 0); return c; };
    if (wantPreview) mk('apercu', 1920, 1080, 1, x => {
      x.fillStyle = '#efe0b8'; x.fillRect(0, 0, 1920, 1080); if (im.shot) x.drawImage(im.shot, 0, 0, 1920, 1080); x.drawImage(im.paper, 60, 210, 1800, 860, 0, 192, 1920, 888); x.fillStyle = 'rgba(247,232,196,0.5)'; x.fillRect(0, 192, 1920, 888);
      x.save(); x.beginPath(); x.rect(0, 196, 1920, 884); x.clip(); x.translate(0, 196 - scroll); x.textBaseline = 'middle';
      const font = (s, f) => x.font = (f === 'it' ? 'italic ' + s + 'px "Serif"' : s + 'px "' + (f || 'Serif') + '"'), txt = (s, px, py, sz, col, f) => { font(sz, f); x.fillStyle = col; x.fillText(s, px, py); };
      const wrap = (words, w, s) => { const out = [[]]; let cx = 0; for (const [q, f] of words) { font(s, f); const ww = x.measureText(q).width, sp = x.measureText(' ').width; if (cx + ww > w && cx) { out.push([]); cx = 0; } out[out.length - 1].push([q, f, cx]); cx += ww + sp; } return out; };
      let y = 14; const ch = C.BeCardW * 1.5625, bh = ch + C.BeRowGap;
      places.forEach(p => {
        x.drawImage(im['d_' + p.art], C.BeSrcX, p.top, C.BeSrcW, C.BeSrcW * (C.BeBandH - 8) / 1760, 80, y + 4, 1760, C.BeBandH - 8); x.drawImage(tint(res.plaque_lieu, p.hue), 76, y); x.drawImage(res.bandeau_lieu, 76, y);
        let s = 58; font(s, 'Titre'); while (x.measureText(p.name).width > 410) font(--s, 'Titre'); txt(p.name, 116, y + 80, s, '#efe4c8', 'Titre'); wrap(p.motto.split(' ').map(q => [q, 'it']), 400, 23).forEach((l, i) => l.forEach(([q, f, cx]) => txt(q, 118 + cx, y + 137 + i * 28, 23, '#efe4c8', f)));
        y += C.BeBandH + C.BeGap;
        p.foes.forEach((f, i) => {
          const X = 76 + (i % 3) * C.BeColW, T = y + Math.floor(i / 3) * bh, tx = X + C.BeCardW + 28, w = C.BeColW - C.BeCardW - 60;
          x.save(); x.translate(X + C.BeCardW / 2 + 4, T + ch / 2 + 6); x.rotate((i % 3 - 1) * 0.8 * Math.PI / 180); x.fillStyle = 'rgba(8,5,3,0.18)'; x.fillRect(-C.BeCardW / 2 + 9, -ch / 2 + 11, C.BeCardW, ch); x.drawImage(im['c_' + f[7]], -C.BeCardW / 2, -ch / 2, C.BeCardW, ch); x.restore();
          let n = 28; font(n, 'SerifB'); while (x.measureText(f[2]).width > w) font(--n, 'SerifB'); txt(f[2], tx, T + 23, n, INK, 'SerifB'); txt(+f[3] > 1 ? f[3] + ' PV' + (f[4] ? '  ·  ' + f[4] : '') : 'une carte de héros', tx, T + 60, 21, RED, 'SerifB');
          let z = 21, L; const words = [...(f[5] ? (f[5] + '.').split(' ').map(q => [q, 'SerifB']) : []), ...f[6].split(' ').map(q => [q, 'Serif'])]; do { L = wrap(words, w, z); if (L.length * z * 1.23 <= ch - 76) break; z -= 0.5; } while (z > 12); L.forEach((l, k) => l.forEach(([q, g, cx]) => txt(q, tx + cx, T + 86 + (k + 0.55) * z * 1.23, z, INK, g)));
        });
        y += Math.ceil(p.foes.length / 3) * bh + C.BeAfter;
      });
      console.log(y); x.restore();
    });
    return Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL('image/png')]));
  }, { ext, places, C, scroll: +scroll, wantPreview: !!preview });
  await b.close();
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    if (outU === '-') continue;
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
