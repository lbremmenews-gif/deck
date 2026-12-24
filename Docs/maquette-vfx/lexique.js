// Le Lexique de la Collection en imagier (24 décembre) : les chapitres à gauche, une page à droite, une vignette par mot.
//   lexique_cadre 200 x 138 (dessiné en double) : le cadre d'encre des vignettes à picto, de la forme des illustrations de cartes.
//   node lexique.js <Resources/Ui | -> [maquette.png [n° du chapitre, 0 à 8 [capture d'un onglet de la Collection]]]
// Mêmes mesures que UI/CombatScreen.Lexicon.cs (LexChapters y est lu) ; les phrases viennent des règles
// (dotnet run --project Prototype/Sim -- lexique). La feuille et les étiquettes sont celles de commentjouer.js (Resources/Ui, aide_*).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto'), { execFileSync } = require('child_process');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
const find = (n, dirs) => { for (const d of dirs) for (const e of ['.png', '.jpg']) { const f = path.join(UNITY, d, n + e); if (fs.existsSync(f)) return b64(f); } console.log('introuvable :', n); return null; };
(async () => {
  const [outU, preview, pageArg, shot] = process.argv.slice(2), sel = +(pageArg || 0);
  const src = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Lexicon.cs'), 'utf8').split('LexChapters =')[1].split('};')[0];
  const chapters = [...src.matchAll(/\("([^"]+)", "(\w{6})", new\[\] \{([\s\S]*?)\}\)/g)].map(m => ({ title: m[1], words: [...m[3].matchAll(/"([^":]+):([^";]+)(?:;(\w{6}))?"/g)].map(w => ({ id: w[1], img: w[2], hue: w[3] || m[2] })) }));
  const bands = [.../LexBands = \{([^}]*)\}/.exec(fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Lexicon.cs'), 'utf8'))[1].matchAll(/0x(\w{6})/g)].map(m => '#' + m[1]);
  const ext = {}, SALEM = ' Mention du bazar de Salem, pour toute la partie.';
  if (preview) {
    const txt = execFileSync('dotnet', ['run', '--project', path.resolve(HERE, '../../Prototype/Sim'), '-c', 'Release', '--', 'lexique'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] });
    const say = Object.fromEntries(txt.split('\n').map(l => l.split('|')).filter(l => l.length === 3).map(l => [l[0], l]));
    chapters.forEach(c => c.words.forEach(w => { if (!say[w.id]) return console.log('mot inconnu des règles :', w.id); w.name = say[w.id][1]; w.text = say[w.id][2].replace(SALEM, ''); if (say[w.id][2].endsWith(SALEM)) c.note = 'Salem les ajoute à tes cartes, pour toute la partie.'; delete say[w.id]; }));
    if (Object.keys(say).length) console.log('mots sans chapitre :', Object.keys(say).join(' '));
    chapters.forEach(c => c.words = c.words.filter(w => w.name));
    ['aide_page', 'aide_chapitre', 'aide_chapitre_rouge', 'notes_trait', 'bandeau_reglages'].forEach(n => ext[n] = find(n, ['Resources/Ui']));
    chapters[sel].words.forEach(w => ext[w.img] = w.img.startsWith('c/') ? find(w.img.slice(2), ['Resources/CardArt']) : find(w.img, ['Art/UI', 'Resources/Ui']));
    ext.paper = b64(path.join(HERE, 'outils/papier.png')); if (shot) ext.shot = b64(shot);
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, bands, chapters, sel, wantPreview }) => {
    const K = window.inkKit, { INK, RED, CREAM } = K, im = {}, res = {};
    for (const k in ext) if (ext[k]) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };
    mk('lexique_cadre', 200, 138, 2, c => { K.setAmp(1.4); K.shape(c, K.rnd(9401), [[4, 4], [196, 4], [196, 134], [4, 134]], null, 4.5); K.setAmp(2.2); });
    if (wantPreview) mk('apercu', 1920, 1080, 1, x => {
      x.fillStyle = '#efe0b8'; x.fillRect(0, 0, 1920, 1080); if (im.shot) x.drawImage(im.shot, 0, 0, 1920, 1080); x.drawImage(im.paper, 60, 210, 1800, 860, 0, 192, 1920, 888); x.fillStyle = 'rgba(247,232,196,0.5)'; x.fillRect(0, 192, 1920, 888);
      const V = 196, put = (i, cx, cy, w, h, al) => { if (!i) return; x.save(); if (al) x.globalAlpha = al; x.drawImage(i, cx - w / 2, cy - h / 2, w, h); x.restore(); };
      const font = (sz, f) => x.font = sz + 'px "' + f + '"', txt = (s, px, py, sz, col, f, al) => { font(sz, f || 'Serif'); x.fillStyle = col; x.textAlign = al || 'left'; x.textBaseline = 'middle'; x.fillText(s, px, py); };
      const rom = ['I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X'];
      chapters.forEach((c, i) => { const on = i === sel, y = V + 24 + i * 83 + 35; put(on ? im.aide_chapitre_rouge : im.aide_chapitre, 274, y, 396, 70); txt(rom[i], 122, y - 1, 26, on ? CREAM : RED, 'SerifB', 'center'); txt(c.title, 170, y - 1, 23, on ? CREAM : INK, on ? 'SerifB' : 'Serif'); });
      const PX = 500, PY = V + 16; put(im.aide_page, PX + 672, PY + 419, 1404, 898); { const c = document.createElement('canvas'), i = im.bandeau_reglages; c.width = i.width; c.height = i.height; const y = c.getContext('2d'); y.drawImage(i, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = bands[sel]; y.fillRect(0, 0, 2000, 200); y.globalCompositeOperation = 'destination-in'; y.drawImage(i, 0, 0); put(c, PX + 672, PY + 56, 1352, 120); } txt(chapters[sel].title, PX + 36, PY + 58, 54, CREAM, 'Titre'); if (chapters[sel].note) txt(chapters[sel].note, PX + 1304, PY + 58, 23, CREAM, 'Serif', 'right');
      const W = chapters[sel].words, rows = Math.ceil(W.length / 2), step = Math.min(214, (818 - 136) / rows), tw = rows > 3 ? 160 : 200, th = tw * 336 / 486;
      const wrap = (s, w) => { const out = []; let l = ''; for (const q of s.split(' ')) { const t = l ? l + ' ' + q : q; if (x.measureText(t).width > w && l) { out.push(l); l = q; } else l = t; } out.push(l); return out; };
      W.forEach((w, i) => {
        const X = PX + 40 + (i % 2) * 648, Y = PY + 136 + Math.floor(i / 2) * step + step / 2;
        if (w.img.startsWith('c/')) put(im[w.img], X + tw / 2, Y, tw * 1.08, th * 1.08);
        else { x.fillStyle = '#' + w.hue; x.fillRect(X + tw * 0.0225, Y - th * 0.47, tw * 0.955, th * 0.94); put(res.lexique_cadre, X + tw / 2, Y, tw, th); const g = im[w.img], k = g ? Math.min(tw * 0.8 / g.width, th * 0.76 / g.height) : 0; if (g) put(g, X + tw / 2, Y, g.width * k, g.height * k); }
        const tx = X + tw + 24, wd = 616 - tw - 24, room = step - 56; let s = 21, L; const lh = () => s * 1.225; do { font(s, 'Serif'); L = wrap(w.text, wd); if (L.length * lh() <= room) break; s -= 0.5; } while (s > 16);
        const h = L.length * lh(), top = Y - (38 + h) / 2; txt(w.name, tx, top + 17, 27, INK, 'SerifB'); L.forEach((l, q) => txt(l, tx, top + 38 + lh() * (q + 0.5), s, INK));
        if (i % 2 === 0 && Math.floor(i / 2) < rows - 1) put(im.notes_trait, PX + 672, Y + step / 2, 1264, 8, 0.28);
      });
    });
    return Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL('image/png')]));
  }, { ext, bands, chapters, sel, wantPreview: !!preview });
  await b.close();
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    if (outU === '-') continue;
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
