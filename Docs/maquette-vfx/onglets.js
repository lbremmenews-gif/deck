// Les onglets de la Collection et la page « Pour tous » (24 décembre) : les héros sont des médaillons, les autres onglets restent des mots.
//   node onglets.js <maquette.png> <numéro d'onglet> <capture ou maquette d'une page de la Collection, 16/9>
// Onglet 5 : la page « Pour tous » est dessinée aussi (son affiche ; ses cartes, sans leur dessin). Les autres pages viennent de la capture.
// Mêmes mesures que UI/CombatScreen.Collection.cs (Ct…) et UI/CombatScreen.HeroPage.cs (Hp…, textes), lues dans ces fichiers. Aucune image fabriquée ici.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [out, tabArg = '1', shot] = process.argv.slice(2), tab = +tabArg, C = {}, ext = {};
  const col = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Collection.cs'), 'utf8'), page = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.HeroPage.cs'), 'utf8');
  for (const m of (col + page).matchAll(/\b((?:Hp|Ct)\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const arr = n => JSON.parse('[' + new RegExp(n + ' = \\{ ([^}]*) \\}').exec(col)[1] + ']'), tabs = arr('ColTabs'), cls = arr('ColClass'), order = arr('ColOrderAll');
  const shared = page.slice(page.indexOf('float DrawSharedCards'), page.indexOf('string[] ids')), texts = [...shared.matchAll(/"((?:[^"\\]|\\.)*)"/g)].map(m => m[1].replace(/\\n/g, '\n'));
  const heroes = ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'];
  heroes.forEach(h => { ext['m_' + h] = b64(path.join(UNITY, 'Resources/Ui/lien_rond_' + h + '.png')); ext['c_' + h] = b64(path.join(UNITY, 'Art/Placeholders/carte_' + h + '.png')); });
  for (const n of ['onglet_papier', 'heros_affiche', 'notes_rayons']) ext[n] = b64(path.join(UNITY, 'Resources/Ui/' + n + '.png'));
  ext.paper = b64(path.join(HERE, 'outils/papier.png')); ext.shot = b64(shot);
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  const url = await p.evaluate(async ({ ext, C, tabs, cls, order, tab, texts, heroes }) => {
    const im = {}; for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const INKS = { rat: [194, 65, 43], crapaud: [79, 125, 85], hibou: [212, 154, 22], serpent: [43, 79, 143], poisson: [63, 143, 154], chien: [165, 104, 58] }, INK = '#15131a', CREAM = '#f3e8cd', GOLD = '#f0cf7a';
    const cv = document.createElement('canvas'); cv.width = 1920; cv.height = 1080; const x = cv.getContext('2d'); x.textBaseline = 'middle';
    x.drawImage(im.shot, 0, 0, 1920, 1080);
    const wipe = (y, h) => { x.drawImage(im.paper, 60, 210, 1800, Math.min(860, h), 0, y, 1920, h); x.fillStyle = 'rgba(247,232,196,0.5)'; x.fillRect(0, y, 1920, h); };
    wipe(114, 82); if (tab === 5) wipe(192, 888);
    const font = (s, f) => x.font = s + 'px "' + (f || 'Serif') + '"', txt = (s, px, py, sz, c, f, al) => { font(sz, f); x.fillStyle = c; x.textAlign = al || 'left'; x.fillText(s, px, py); };
    const tint = (img, rgb) => { const c = document.createElement('canvas'); c.width = img.width; c.height = img.height; const y = c.getContext('2d'); y.drawImage(img, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = `rgb(${rgb})`; y.fillRect(0, 0, c.width, c.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(img, 0, 0); return c; };
    const slice = (img, X, Y, W, H, bd) => { const d = bd / 2, w = img.width, h = img.height, sx = [0, bd, w - bd, w], sy = [0, bd, h - bd, h], dx = [X, X + d, X + W - d, X + W], dy = [Y, Y + d, Y + H - d, Y + H]; for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) x.drawImage(img, sx[i], sy[j], sx[i + 1] - sx[i], sy[j + 1] - sy[j], dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]); };
    // les onglets : même calcul que DrawColTabs
    const x0 = 76, full = 1760, line = 184, gap = -8, face = id => cls[id].length > 0; let size = 28, pad = 21;
    const words = order.map(id => { if (face(id) && id !== tab) return 0; font(size, id === tab ? 'SerifB' : 'Serif'); return x.measureText(tabs[id]).width; }), n = order.length, faces = order.filter(face).length, sum = words.reduce((a, q) => a + q, 0);
    const fixed = (n - 1) * gap + (n - faces) * pad * 2 + faces * C.CtFaceTab + (face(tab) ? C.CtFaceOpen : 0), k = Math.min(1, (full - fixed) / sum); size *= k; pad += Math.min(14, Math.max(0, (full - sum * k - fixed) / (2 * (n - faces))));
    let X = x0; const rects = order.map((id, i) => { const w = words[i] * k + (face(id) ? C.CtFaceTab + (id === tab ? C.CtFaceOpen : 0) : pad * 2), r = { id, x: X, w }; X += w + gap; return r; }); console.log('bord droit', X - gap, 'taille', size);
    const mix = (a, q, t) => a.map((v, i) => Math.round(v + (q[i] - v) * t)), shut = [224, 212, 186];
    const draw = r => { const on = r.id === tab, top = on ? line - 58 : line - 48, bot = on ? line + 5 : line + 1; slice(on ? im.onglet_papier : tint(im.onglet_papier, face(r.id) ? mix(shut, INKS[cls[r.id]], 0.42) : shut), r.x, top, r.w, bot - top, 40);
      if (on) { const bx = face(r.id) ? r.x + C.CtFaceTab - 14 : r.x + 15, bw = r.x + r.w - 15 - bx; x.save(); x.translate(bx + bw / 2, top + 12); x.rotate(0.6 * Math.PI / 180); x.fillStyle = `rgb(${face(r.id) ? INKS[cls[r.id]] : [194, 65, 43]})`; x.fillRect(-bw / 2, -2.5, bw, 5); x.restore(); }
      if (face(r.id)) { const cx = on ? r.x + C.CtFaceTab / 2 - 2 : r.x + r.w / 2; x.drawImage(im['m_' + cls[r.id]], cx - C.CtFace / 2, line - 29 - C.CtFace / 2, C.CtFace, C.CtFace); if (!on) return; }
      const lx = face(r.id) ? r.x + C.CtFaceTab - 8 : r.x + 10, lw = face(r.id) ? r.w - C.CtFaceTab : r.w - 20; txt(tabs[r.id], lx + lw / 2, top + (on ? 12 : 2) + (bot - top - (on ? 16 : 6)) / 2, size, on ? INK : '#453d33', on ? 'SerifB' : 'Serif', 'center'); };
    const open = rects.find(r => r.id === tab); rects.filter(r => r !== open).forEach(draw); x.fillStyle = INK; x.fillRect(x0, line - 1.5, open.x + 2 - x0, 3); x.fillRect(open.x + open.w - 2, line - 1.5, 1844 - open.x - open.w + 2, 3); draw(open);
    if (tab === 5) {
      const PX = C.HpX, PY = 196 + C.HpY, W = C.HpW, H = C.HpH, TX = PX + C.HpSharedX;
      x.save(); x.beginPath(); x.rect(PX + 5, PY + 5, W - 10, H - 10); x.clip(); x.fillStyle = `rgb(${mix([185, 117, 47], [21, 19, 26], 0.3)})`; x.fillRect(PX, PY, W, H); x.globalAlpha = 0.13; x.drawImage(im.notes_rayons, PX + C.HpArtX - 1350, PY + H * 0.52 - 1350, 2700, 2700); x.restore(); x.drawImage(im.heros_affiche, PX, PY);
      const [name, h1, l1, h2, l2] = texts; txt(name, TX, PY + 60, 60, CREAM, 'Titre'); txt(h1, TX, PY + 121, 17, GOLD, 'SerifB'); txt(l1, TX, PY + 138 + 14, 23, CREAM); txt(h2, TX, PY + 209, 17, GOLD, 'SerifB');
      l2.split('\n').forEach((l, i) => { const y = PY + 226 + i * 34, m = /<b>(.*?)<\/b>(.*)/.exec(l); x.save(); x.translate(TX + 9, y + 14); x.rotate(Math.PI / 4); x.fillStyle = GOLD; x.fillRect(-4.5, -4.5, 9, 9); x.restore(); txt(m[1], TX + 28, y + 14, 22, CREAM, 'SerifB'); const w = x.measureText(m[1]).width; txt(m[2], TX + 28 + w, y + 14, 22, CREAM); });
      heroes.forEach((q, i) => { const t = i - 2.5, w = C.HpFanW, h = w * 1.5625; x.save(); x.translate(PX + C.HpFanX + t * C.HpFanStep, PY + C.HpFanY + t * t * 5); x.rotate(t * 4 * Math.PI / 180); x.fillStyle = 'rgba(8,5,3,0.3)'; x.fillRect(-w / 2 - 5, -h / 2 + 7, w, h); x.drawImage(im['c_' + q], -w / 2, -h / 2, w, h); x.restore(); });
    }
    return cv.toDataURL('image/png');
  }, { ext, C, tabs, cls, order, tab, texts, heroes });
  await b.close(); fs.writeFileSync(out, Buffer.from(url.split(',')[1], 'base64'));
})();
