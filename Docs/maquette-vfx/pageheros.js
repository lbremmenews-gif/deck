// La page d'un héros dans la Collection (24 décembre) : une affiche à sa couleur, puis ses cartes.
//   heros_affiche 1768 x 398 : le cadre d'encre de l'affiche.
//   carte_fermee 384 x 600 : une carte pas encore gagnée (son numéro de page est écrit par ColCard).
//   node pageheros.js <Resources/Ui | -> [maquette.png [héros [capture unity_collection_heros_N ou de l'onglet du héros]]]
// Mêmes mesures que UI/CombatScreen.HeroPage.cs (Hp…, lues dans ce fichier) ; textes : dotnet run --project Prototype/Sim -- heros.
// La capture prête ses vraies cartes : les deux de départ, et les rangées du dessous (ancienne page : départ à y 297, communes à y 692).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto'), { execFileSync } = require('child_process');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
const INKS = { rat: 'c2412b', crapaud: '4f7d55', hibou: 'd49a16', serpent: '2b4f8f', poisson: '3f8f9a', chien: 'a5683a' };
(async () => {
  const [outU, preview, who = 'rat', shot] = process.argv.slice(2), C = {}, ext = {}; let hero = null;
  for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.HeroPage.cs'), 'utf8').matchAll(/\b(Hp\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  if (preview) {
    const l = execFileSync('dotnet', ['run', '--project', path.resolve(HERE, '../../Prototype/Sim'), '-c', 'Release', '--', 'heros'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).split('\n').map(q => q.split('|')).find(q => q[0] === who);
    let lines = l[6].split(/(?<=[.!?])\s+(?=[A-ZÀ-Ý])/); hero = { id: who, name: l[1], hp: l[2], gift: l[3], giftText: l[4], names: l[5].split(', '), lines };
    ext.card = b64(path.join(UNITY, 'Art/Placeholders/carte_' + who + '.png')); lines.forEach((_, i) => { const f = path.join(UNITY, `Resources/Ui/style_${who}_${i}.png`); if (fs.existsSync(f)) ext['style_' + i] = b64(f); }); ext.rays = b64(path.join(UNITY, 'Resources/Ui/notes_rayons.png')); ext.heart = b64(path.join(UNITY, 'Art/UI/picto_coeur.png')); ext.paper = b64(path.join(HERE, 'outils/papier.png')); if (shot) ext.shot = b64(shot);
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, hero, C, INKS }) => {
    const K = window.inkKit, { INK, CREAM } = K, GOLD = '#f0cf7a', im = {}, res = {};
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };
    mk('heros_affiche', C.HpW, C.HpH, 1, c => { K.setAmp(1.7); K.shape(c, K.rnd(9601), [[5, 5], [C.HpW - 5, 5], [C.HpW - 5, C.HpH - 5], [5, C.HpH - 5]], null, 6); c.globalAlpha = 0.55; K.setAmp(1.2); K.wobblyPath(c, [[17, 17], [C.HpW - 17, 17], [C.HpW - 17, C.HpH - 17], [17, C.HpH - 17]], K.rnd(9602), 1.2, true); c.lineWidth = 2; c.strokeStyle = CREAM; c.stroke(); K.setAmp(2.2); });
    // une carte d'une page du Livre pas encore ouverte : l'œil du dos des cartes, fermé
    mk('carte_fermee', 384, 600, 1, c => {
      const e = (m) => [[m, m], [384 - m, m], [384 - m, 600 - m], [m, 600 - m]]; K.setAmp(2); K.shape(c, K.rnd(9610), e(6), '#2d2540', 0);
      c.save(); K.wobblyPath(c, e(6), K.rnd(9610), 2, true); c.clip(); c.globalAlpha = 0.09; c.fillStyle = CREAM; for (let i = 0; i < 24; i += 2) { const q = i * Math.PI / 12, r = 700; c.beginPath(); c.moveTo(192, 230); c.lineTo(192 + Math.cos(q) * r, 230 + Math.sin(q) * r); c.lineTo(192 + Math.cos(q + 0.13) * r, 230 + Math.sin(q + 0.13) * r); c.fill(); } c.restore();
      K.shape(c, K.rnd(9610), e(6), null, 10); K.wobblyPath(c, e(28), K.rnd(9611), 2, true); c.lineWidth = 4; c.strokeStyle = '#c99a3a'; c.stroke(); K.wobblyPath(c, e(38), K.rnd(9612), 1.6, true); c.lineWidth = 1.8; c.stroke();
      const lid = []; for (let i = 0; i <= 20; i++) { const t = i / 20; lid.push([92 + 200 * t, 222 + Math.sin(t * Math.PI) * 46]); } c.lineCap = 'round'; K.wobblyPath(c, lid, K.rnd(9613), 2, false); c.lineWidth = 9; c.strokeStyle = CREAM; c.stroke();
      [0.12, 0.3, 0.5, 0.7, 0.88].forEach((t, i) => { const x = 92 + 200 * t, y = 222 + Math.sin(t * Math.PI) * 46, dx = (t - 0.5) * 46; K.wobblyPath(c, [[x, y + 6], [x + dx, y + 36]], K.rnd(9614 + i), 1.6, false); c.lineWidth = 7; c.stroke(); });
      [[192, 104], [192, 536]].forEach(([x, y], i) => K.shape(c, K.rnd(9620 + i), [[x, y - 13], [x + 11, y], [x, y + 13], [x - 11, y]], '#c2412b', 3.5)); K.setAmp(2.2);
    });
    if (hero) mk('apercu', 1920, 1080, 1, x => {
      x.fillStyle = '#efe0b8'; x.fillRect(0, 0, 1920, 1080); if (im.shot) x.drawImage(im.shot, 0, 0, 1920, 1080); x.drawImage(im.paper, 60, 210, 1800, 860, 0, 192, 1920, 888); x.fillStyle = 'rgba(247,232,196,0.5)'; x.fillRect(0, 192, 1920, 888);
      const X = C.HpX, Y = 196 + C.HpY, W = C.HpW, H = C.HpH, k = hero.id === 'hibou' ? 0.38 : 0.26, mix = (a, b2) => Math.round(a + (b2 - a) * k), n = parseInt(INKS[hero.id], 16);
      x.textBaseline = 'middle'; const font = (s, f) => x.font = s + 'px "' + (f || 'Serif') + '"', txt = (s, px, py, sz, col, f, al) => { font(sz, f); x.fillStyle = col; x.textAlign = al || 'left'; x.fillText(s, px, py); };
      x.save(); x.beginPath(); x.rect(X + 5, Y + 5, W - 10, H - 10); x.clip(); x.fillStyle = `rgb(${mix(n >> 16, 21)},${mix(n >> 8 & 255, 19)},${mix(n & 255, 26)})`; x.fillRect(X, Y, W, H); x.globalAlpha = 0.13; x.drawImage(im.rays, X + C.HpArtX - 1350, Y + H * 0.52 - 1350, 2700, 2700); x.restore();
      x.drawImage(res.heros_affiche, X, Y); const h = C.HpArtW * 1.5625;
      x.save(); x.translate(X + C.HpArtX, Y + H / 2); x.rotate(-2.5 * Math.PI / 180); x.fillStyle = 'rgba(8,5,3,0.35)'; x.fillRect(-C.HpArtW / 2 + 6, -h / 2 + 8, C.HpArtW, h); x.drawImage(im.card, -C.HpArtW / 2, -h / 2, C.HpArtW, h); x.restore();
      const TX = X + C.HpTextX; txt(hero.name, TX, Y + 60, 60, CREAM, 'Titre'); const tw = x.measureText(hero.name).width; x.drawImage(im.heart, TX + tw + 34, Y + 38, 46, 46); txt(hero.hp + ' PV', TX + tw + 90, Y + 62, 30, CREAM, 'SerifB');
      // un texte avec un début en gras, qui passe à la ligne
      const flow = (bold, rest, px, w, s, draw, py) => { let cx = 0, line = 0; const words = [...bold.split(' ').filter(Boolean).map(q => [q, 'SerifB']), ...rest.split(' ').filter(Boolean).map(q => [q, 'Serif'])]; for (const [q, f] of words) { font(s, f); const ww = x.measureText(q).width; if (cx + ww > w && cx) { cx = 0; line++; } if (draw) txt(q, px + cx, py + s * 0.6 + line * s * 1.17, s, CREAM, f); font(s, f); cx += ww + x.measureText(' ').width; } return (line + 1) * s * 1.17; };
      const block = (title, items, y, size, room, dots) => { txt(title, TX, Y + y + 13, 17, GOLD, 'SerifB'); const dx = dots ? 28 : 0, w = C.HpTextW - dx; let s = size; while (s > 16 && items.reduce((a, q) => a + flow(q[0], q[1], 0, w, s) + 8, -8) > room) s -= 0.5; let yy = Y + y + 30; items.forEach(q => { const hh = flow(q[0], q[1], TX + dx, w, s, true, yy); if (dots) { x.save(); x.translate(TX + 9, yy + s * 0.62); x.rotate(Math.PI / 4); x.fillStyle = GOLD; x.fillRect(-4.5, -4.5, 9, 9); x.restore(); } yy += hh + 8; }); };
      block('SON DON', [[hero.gift, ': ' + hero.giftText]], 102, 23, 58, false);
      txt('SA FAÇON DE JOUER', TX, Y + 213, 17, GOLD, 'SerifB'); { const st = C.HpStylesH / hero.lines.length, w = C.HpTextW - C.HpStyleX, L = hero.lines.map(l => { const m = hero.names.find(q => l.startsWith(q + ' :')); return m ? [m, l.slice(m.length + 1)] : ['', l]; }); let s = 22; while (s > 15 && L.some(q => flow(q[0], q[1], 0, w, s) > st + 1)) s -= 0.5;
        L.forEach((q, i) => { const cy = Y + 232 + (i + .5) * st; x.drawImage(im['style_' + i], TX, cy - C.HpStylePic / 2, C.HpStylePic, C.HpStylePic); flow(q[0], q[1], TX + C.HpStyleX, w, s, true, cy - flow(q[0], q[1], 0, w, s) / 2); }); }
      txt('SES CARTES DE DÉPART', X + C.HpCardX + C.HpCardStep / 2, Y + 41, 17, GOLD, 'SerifB', 'center');
      if (im.shot) { const q = im.shot.width / 1920, cut = (sx, sy, sw, sh, dx, dy, dw, dh) => x.drawImage(im.shot, sx * q, sy * q, sw * q, sh * q, dx, dy, dw, dh); [77, 295].forEach((sx, i) => { const w = C.HpCardW, hh = w * 1.5625; cut(sx, 297, 188, 294, X + C.HpCardX + i * C.HpCardStep - w / 2, Y + C.HpCardY - hh / 2, w, hh); }); const y0 = Y + H + 26; cut(76, 640, 1768, 440, 76, y0 - 6, 1768, 440); }
    });
    return Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL('image/png')]));
  }, { ext, hero, C, INKS });
  await b.close();
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    if (outU === '-') continue;
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
