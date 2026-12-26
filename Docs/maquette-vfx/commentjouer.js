// « Comment jouer » en livre d'images (24 décembre) : les chapitres à gauche, une seule page ouverte à droite.
//   aide_page 1404 x 898 (1344 x 838 de papier, 30 px de marge pour l'ombre) ; aide_cadre 1284 x 330 : le cadre de l'image ;
//   aide_chapitre et aide_chapitre_rouge 396 x 70 ; aide_touche 92 x 88 et aide_touche_large 186 x 88 : les touches ; notes_disque 190 x 190.
//   node commentjouer.js <Resources/Ui | -> [maquette.png [n° de la page, 0 à 9 [capture de l'onglet Rat de la Collection]]]
// Mêmes mesures que UI/CombatScreen.HowTo.cs ; les images des pages (HowToScenes) et les touches y sont lues, les textes viennent des
// règles (dotnet run --project Prototype/Sim -- comment-jouer). La capture sert de fond et prête ses vraies cartes à la maquette.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto'), { execFileSync } = require('child_process');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
const find = (n, dirs) => { for (const d of dirs) for (const e of ['.png', '.jpg']) { const f = path.join(UNITY, d, n + e); if (fs.existsSync(f)) return b64(f); } console.log('introuvable :', n); return null; };
(async () => {
  const [outU, preview, pageArg, shot] = process.argv.slice(2), sel = +(pageArg || 0);
  const src = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.HowTo.cs'), 'utf8');
  const scenes = {}; for (const m of src.matchAll(/\["([^"]+)"\] = new\[\] \{([\s\S]*?)\},\n/g)) scenes[m[1]] = [...m[2].matchAll(/"([^"]*)"/g)].map(q => q[1].split(','));
  const keys = [...src.slice(src.indexOf('HowToKeys =')).split('};')[0].matchAll(/\("([^"]+)", "([^"]+)"\)/g)].map(m => [m[1], m[2]]);
  const ext = { paper: b64(path.join(HERE, 'outils/papier.png')) }; let pages = [];
  if (preview) {
    const txt = execFileSync('dotnet', ['run', '--project', path.resolve(HERE, '../../Prototype/Sim'), '-c', 'Release', '--no-restore', '--', 'comment-jouer'], { encoding: 'utf8' });
    const low = Object.fromEntries(Object.keys(scenes).map(k => [k.toUpperCase(), k]));
    pages = txt.split(/\n(?=\d+\. )/).slice(1).map(b => { const [h, ...l] = b.trim().split('\n'); const t = h.replace(/^\d+\. /, ''); return { title: low[t] || t, lines: l.filter(Boolean) }; });
    ['notes_puce', 'notes_trait', 'notes_rayons', 'bandeau_reglages'].forEach(n => ext['u_' + n] = find(n, ['Resources/Ui']));
    (scenes[(pages[sel] || {}).title] || []).forEach(p => { if (p[0] === 'd') ext['d_' + p[1]] = find(p[1], ['Resources/Decors']); if (p[0] === 'c') ext['c_' + p[1]] = find('carte_' + p[1], ['Art/Placeholders']); if (p[0] === 'u' && p[1] !== 'notes_disque') ext['u_' + p[1]] = find(p[1], ['Art/UI', 'Resources/Ui']); });
    if (shot) ext.shot = b64(shot);
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: "DejaVuSerif-Bold.ttf", Titre: "MelchisedecTitre-SemiBold.ttf" }; 
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, scenes, keys, pages, sel, wantPreview }) => {
    const K = window.inkKit, { INK, RED, CREAM } = K, im = {}, res = {};
    for (const k in ext) if (ext[k]) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };
    const box = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]];
    mk('aide_page', 1404, 898, 1, c => {
      const e = box(30, 30, 1344, 838); K.setAmp(1.6);
      c.save(); c.shadowColor = 'rgba(40,24,10,0.45)'; c.shadowBlur = 20; c.shadowOffsetY = 7; K.shape(c, K.rnd(9301), e, '#f1e7cd', 0); c.restore();
      c.save(); K.wobblyPath(c, e, K.rnd(9301), 1.6, true); c.clip(); c.drawImage(im.paper, 200, 80, 1404, 898, 0, 0, 1404, 898); c.fillStyle = 'rgba(250,243,223,0.62)'; c.fillRect(0, 0, 1404, 898); c.restore();
      K.shape(c, K.rnd(9301), e, null, 4); K.setAmp(2.2);
    });
    mk('aide_cadre', 1284, 330, 1, c => { K.setAmp(1.5); K.shape(c, K.rnd(9302), box(3, 3, 1278, 324), null, 5); K.setAmp(2.2); });
    const strip = (n, fill, line) => mk(n, 396, 70, 2, c => { K.setAmp(1.3); c.save(); c.shadowColor = 'rgba(40,24,10,0.3)'; c.shadowBlur = 8; c.shadowOffsetY = 6; K.shape(c, K.rnd(9303), box(5, 4, 386, 58), fill, 0); c.restore(); K.shape(c, K.rnd(9303), box(5, 4, 386, 58), fill, 3); c.globalAlpha = 0.5; K.line(c, K.rnd(9304), [[82, 14], [82, 52]], 1.6, line, 0.8); c.globalAlpha = 1; K.setAmp(2.2); });
    strip('aide_chapitre', '#f3ead2', RED); strip('aide_chapitre_rouge', RED, CREAM);
    const cap = (n, w) => mk(n, w, 88, 2, c => { K.setAmp(1.2); K.shape(c, K.rnd(9305), box(4, 8, w - 8, 76), '#b9a988', 4); K.shape(c, K.rnd(9306), box(4, 4, w - 8, 66), '#fbf4e0', 4); K.setAmp(2.2); });
    cap('aide_touche', 92); cap('aide_touche_large', 186);
    mk('notes_disque', 190, 190, 2, c => { K.setAmp(1.8); K.blob(c, K.rnd(9307), 95, 95, 88, 88, '#f3ead2', 5); K.setAmp(2.2); });

    if (wantPreview) mk('apercu', 1920, 1080, 1, x => {
      x.fillStyle = '#efe0b8'; x.fillRect(0, 0, 1920, 1080); if (im.shot) x.drawImage(im.shot, 0, 0); x.drawImage(im.paper, 60, 210, 1800, 860, 0, 192, 1920, 888); x.fillStyle = 'rgba(247,232,196,0.5)'; x.fillRect(0, 192, 1920, 888);
      const V = 196, put = (i, cx, cy, w, h, rot, al) => { if (!i) return; x.save(); x.translate(cx, cy); x.rotate((rot || 0) * Math.PI / 180); if (al) x.globalAlpha = al; x.drawImage(i, -w / 2, -h / 2, w, h); x.restore(); };
      const txt = (s, px, py, sz, col, o = {}) => { x.font = (o.it ? 'italic ' : '') + sz + 'px "' + (o.f || (o.b ? 'SerifB' : 'Serif')) + '"'; x.fillStyle = col; x.textAlign = o.al || 'left'; x.textBaseline = 'middle'; x.fillText(s, px, py); };
      const rom = ['I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X'], all = pages.map(q => q.title).concat('Les touches');
      all.forEach((t, i) => { const on = i === sel, y = V + 24 + i * 83 + 35; put(on ? res.aide_chapitre_rouge : res.aide_chapitre, 76 + 198, y, 396, 70); txt(rom[i], 76 + 46, y - 1, 26, on ? CREAM : RED, { b: 1, al: 'center' }); let s = 23; x.font = s + 'px "' + (on ? 'SerifB' : 'Serif') + '"'; while (x.measureText(t).width > 288) { s--; x.font = s + 'px "' + (on ? 'SerifB' : 'Serif') + '"'; } txt(t, 76 + 94, y - 1, s, on ? CREAM : INK, { b: on }); });
      const PX = 500, PY = V + 16; put(res.aide_page, PX + 672, PY + 419, 1404, 898);
      const title = (t, y, col = INK) => txt(t, PX + 36, PY + y, 54, col, { f: 'Titre' });
      if (sel < pages.length) {
        const bx = PX + 30, by = PY + 30, W = 1284, H = 330; x.save(); x.beginPath(); x.rect(bx, by, W, H); x.clip();
        const faces = { esquive: [77, 297], pickpocket: [295, 297], flechette: [295, 692], cape: [513, 692], chapardage: [731, 692], coup_fourre: [949, 692] };
        (scenes[pages[sel].title] || [['r', '2c4f9e']]).forEach(p => { const n = p.map(Number);
          if (p[0] === 'd') { const i = im['d_' + p[1]], uw = n[4] * i.width; x.drawImage(i, n[2] * i.width, n[3] * i.height, uw, uw * H / W, bx, by, W, H); }
          if (p[0] === 'r') { x.fillStyle = '#' + p[1]; x.fillRect(bx, by, W, H); put(im.u_notes_rayons, bx + W / 2, by + H / 2 + 40, 1500, 1500, 8, 0.16); }
          if (p[0] === 'c') { const w = n[4], h = w * 1.5625; x.save(); x.translate(bx + n[2], by + n[3]); x.rotate(n[5] * Math.PI / 180); x.fillStyle = 'rgba(8,5,3,0.3)'; x.fillRect(-w / 2 + 5, -h / 2 + 7, w, h); x.drawImage(im['c_' + p[1]], -w / 2, -h / 2, w, h); x.restore(); }
          if (p[0] === 'f') { const f = faces[p[1]], w = n[4], h = w * 1.5625; if (!f || !im.shot) return; x.save(); x.translate(bx + n[2], by + n[3]); x.rotate(n[5] * Math.PI / 180); x.drawImage(im.shot, f[0], f[1], 188, 294, -w / 2, -h / 2, w, h); x.restore(); }
          if (p[0] === 'u') { const i = p[1] === 'notes_disque' ? res.notes_disque : im['u_' + p[1]], k = Math.min(n[4] / i.width, n[5] / i.height); put(i, bx + n[2], by + n[3], i.width * k, i.height * k, n[6]); }
          if (p[0] === 't') txt(p[1], bx + n[2], by + n[3], n[4], '#' + p[5], { b: 1, al: 'center' }); });
        x.restore(); put(res.aide_cadre, bx + W / 2, by + H / 2, W, H); title(pages[sel].title, 420);
        const L = pages[sel].lines, step = Math.min(68, 336 / L.length), tw = 1224; let fs = 28; const wide = () => { x.font = fs + 'px "Serif"'; return L.some(l => x.measureText(l).width > tw); }; while (wide()) fs -= 0.5;
        L.forEach((l, i) => { const y = PY + 468 + step * (i + 0.5); put(im.u_notes_puce, PX + 52, y, 22, 22); txt(l, PX + 84, y, fs, INK); if (i < L.length - 1) put(im.u_notes_trait, PX + 84 + tw / 2, y + step / 2, tw, 8, 0, 0.28); });
      } else {
        { const c = document.createElement('canvas'), i = im.u_bandeau_reglages; c.width = i.width; c.height = i.height; const y = c.getContext('2d'); y.drawImage(i, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = '#2b4f8f'; y.fillRect(0, 0, 2000, 200); y.globalCompositeOperation = 'destination-in'; y.drawImage(i, 0, 0); x.drawImage(c, PX - 4, PY - 4, 1352, 120); } title('Les touches', 58, '#efe4c8');
        keys.forEach(([k, t], i) => { const cx = PX + 50 + (i % 2) * 640, y = PY + 226 + (i >> 1) * 136, big = k.length > 2; put(big ? res.aide_touche_large : res.aide_touche, cx + 93, y, big ? 186 : 92, 88); txt(k, cx + 93, y - 6, big ? 25 : 34, INK, { b: 1, al: 'center' }); txt(t, cx + 206, y - 4, 25, INK); });
        txt('Les chiffres et E se coupent dans les Réglages.', PX + 50, PY + 776, 23, '#6f6559', { it: 1 });
      }
    });
    return Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL('image/png')]));
  }, { ext, scenes, keys, pages, sel, wantPreview: !!preview });
  await b.close();
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    if (outU === '-') continue;
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
