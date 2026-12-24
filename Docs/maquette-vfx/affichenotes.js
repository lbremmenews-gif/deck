// L'écran des notes de mise à jour, refait en affiche (Loïc, 24 décembre : « J'aimerais que l'écran de note de mise à jour soit plus beau aussi »).
// À gauche, une affiche aux rayons qui tournent avec la carte de la bêta ; à droite, la grande nouvelle, une vignette illustrée par
// rubrique (on survole : ses nouveautés s'écrivent dessous, une rubrique à la fois) ; en bas, les bêtas en main de cartes.
//   feuille_notes 1720 x 860 (40 px de marge pour l'ombre) ; notes_affiche 520 x 808 et notes_rayons 900 x 900 : à teinter ;
//   notes_vignette 330 x 222 : le cadre à l'encre, vide au milieu ; notes_etiquette et notes_etiquette_rouge 330 x 46 : sous la vignette.
//   notes_marque 30 x 18 : la pointe rouge sous la vignette ouverte.
//   node affichenotes.js <Resources/Ui | -> [maquette.png [fond.jpg [n° de la bêta [n° de la rubrique]]]]
// Mêmes mesures que UI/TitleMenu.Notes.cs. Les autres pièces (notes_soleil, notes_filet, notes_puce…) viennent de notes.js.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
function readNotes() {
  const src = fs.readFileSync(path.join(UNITY, 'Scripts/UI/TitleMenu.Notes.cs'), 'utf8');
  const strs = t => (t.match(/"((?:[^"\\]|\\.)*)"/g) || []).map(q => q.slice(1, -1).replace(/\\"/g, '"'));
  return src.slice(src.indexOf('Release[] All')).split('new Release(').slice(1).map(chunk => {
    chunk = chunk.split('<summary>')[0]; const parts = chunk.split('new Section('), h = strs(parts[0]);
    return { id: h[0], tab: h[1], subtitle: h[2], card: h[3], headline: h[4], sub: h[5],
      sections: parts.slice(1).map(q => { const i = q.indexOf('.Pic('), v = strs(q.slice(0, i < 0 ? undefined : i)); return { title: v[0], picto: v[1], lines: v.slice(2), pic: i < 0 ? '' : strs(q.slice(i))[0] }; }) };
  });
}
const find = (n, dirs) => { for (const d of dirs) for (const e of ['.png', '.jpg']) { const f = path.join(UNITY, d, n + e); if (fs.existsSync(f)) return b64(f); } return null; };
(async () => {
  const [outU, preview, back, wi, si] = process.argv.slice(2), all = readNotes(), which = +(wi || 0), notes = all[which];
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Lettrine: 'UnifrakturCook-Bold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const ext = { paper: b64(path.join(HERE, 'outils/papier.png')) };
  if (preview) {
    ['notes_soleil', 'notes_pupille', 'notes_filet', 'notes_puce', 'notes_trait', 'bouton_jaune', ...notes.sections.map(s => s.picto)].forEach(n => ext[n] = find(n, ['Art/UI', 'Resources/Ui']));
    all.forEach(r => ext['c_' + r.card] = find('carte_' + r.card, ['Art/Placeholders']));
    notes.sections.forEach((s, i) => ext['v' + i] = find(s.pic, ['Resources/CardArt', 'Resources/Decors']));
    if (back && fs.existsSync(back)) ext.back = b64(back);
  }
  const files = await p.evaluate(async ({ ext, all, which, sel, wantPreview }) => {
    const K = window.inkKit, { INK, RED, CREAM, YELLOW, BLUE } = K, im = {}, res = {}, notes = all[which];
    for (const k in ext) if (ext[k]) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };
    const box = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], M = 40, W = 1720, H = 860;

    mk('feuille_notes', W + 80, H + 80, 1, c => {
      const e = box(M, M, W, H), r = K.rnd(9201); K.setAmp(1.6);
      c.save(); c.shadowColor = 'rgba(8,5,3,0.6)'; c.shadowBlur = 30; c.shadowOffsetY = 12; K.shape(c, K.rnd(9201), e, '#e9dfc6', 0); c.restore();
      c.save(); K.wobblyPath(c, e, K.rnd(9201), 1.6, true); c.clip();
      c.drawImage(im.paper, 60, 60, 1800, 940, 0, 0, W + 80, H + 80); c.fillStyle = 'rgba(247,238,214,0.42)'; c.fillRect(0, 0, W + 80, H + 80);
      const g = c.createRadialGradient(M + 1140, M + 430, 300, M + 1140, M + 430, 1000); g.addColorStop(0, 'rgba(120,84,40,0)'); g.addColorStop(1, 'rgba(120,84,40,0.22)'); c.fillStyle = g; c.fillRect(0, 0, W + 80, H + 80); c.restore();
      K.shape(c, K.rnd(9201), e, null, 5); K.setAmp(2.2);
    });
    // l'affiche : du papier presque blanc, que le jeu teinte de la couleur de la bêta ; le bord d'encre reste noir
    mk('notes_affiche', 520, 808, 1, c => {
      const e = box(4, 4, 512, 800); K.setAmp(1.8);
      c.save(); K.wobblyPath(c, e, K.rnd(9210), 1.8, true); c.clip(); c.filter = 'grayscale(1) brightness(1.12) contrast(1.25)'; c.drawImage(im.paper, 300, 100, 520, 808, 0, 0, 520, 808); c.filter = 'none';
      c.fillStyle = 'rgba(255,255,255,0.45)'; c.fillRect(0, 0, 520, 808);
      const g = c.createRadialGradient(260, 370, 180, 260, 370, 560); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,0.42)'); c.fillStyle = g; c.fillRect(0, 0, 520, 808); c.restore();
      K.shape(c, K.rnd(9210), e, null, 5); K.setAmp(2.2);
    });
    mk('notes_rayons', 900, 900, 1, c => {
      const r = K.rnd(9220), n = 14; K.setAmp(1.4);
      for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2, d = Math.PI / n * (i % 2 ? 0.42 : 0.62), R = 446; const g = c.createRadialGradient(450, 450, 60, 450, 450, R); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(1, 'rgba(255,255,255,0.25)');
        c.fillStyle = g; K.wobblyPath(c, [[450, 450], [450 + Math.cos(a - d) * R, 450 + Math.sin(a - d) * R], [450 + Math.cos(a + d) * R, 450 + Math.sin(a + d) * R]], r, 1.4, true); c.fill(); }
      K.setAmp(2.2);
    });
    mk('notes_vignette', 330, 222, 2, c => { K.setAmp(1.6); K.shape(c, K.rnd(9230), box(4, 4, 322, 214), null, 5); K.setAmp(2.2); });
    const tag = (n, fill) => mk(n, 330, 46, 2, c => { K.setAmp(1.4); K.shape(c, K.rnd(9240), box(4, 3, 322, 40), fill, 4); K.setAmp(2.2); });
    tag('notes_etiquette', '#f3e9cf'); tag('notes_etiquette_rouge', RED);

    mk('notes_marque', 30, 18, 3, c => { K.setAmp(0.8); K.shape(c, K.rnd(9250), [[2, 2], [28, 2], [15, 16]], RED, 0); K.setAmp(2.2); });

    if (wantPreview) mk('apercu', 1920, 1080, 1, x => {
      if (im.back) x.drawImage(im.back, 0, 0, 1920, 1080); else { x.fillStyle = '#4a3323'; x.fillRect(0, 0, 1920, 1080); }
      x.fillStyle = 'rgba(12,8,6,0.66)'; x.fillRect(0, 0, 1920, 1080);
      const X = 100, Y = 30, tint = { bleu: '#2c4f9e', rouge: '#c23c26', vert: '#4d7f56', ocre: '#d79a2b', nuit: '#4b3a63' };
      const colorOf = { melchisedech: 'rouge', hibou: 'bleu', crapaud: 'ocre', seraphin: 'bleu', gabriel: 'rouge', possede: 'nuit', roue: 'vert', cherubin: 'nuit', serpent: 'ocre', rat: 'vert' };
      const put = (i, cx, cy, w, h, o = {}) => { if (!i) return; x.save(); x.translate(cx, cy); x.rotate(o.rot || 0); x.globalAlpha = o.al === undefined ? 1 : o.al; if (o.sh) { x.shadowColor = 'rgba(8,5,3,0.5)'; x.shadowBlur = 16; x.shadowOffsetY = 9; } if (o.crop) x.drawImage(i, ...o.crop, -w / 2, -h / 2, w, h); else x.drawImage(i, -w / 2, -h / 2, w, h); x.restore(); };
      const tinted = (i, col) => { const c = document.createElement('canvas'); c.width = i.width; c.height = i.height; const g = c.getContext('2d'); g.drawImage(i, 0, 0); g.globalCompositeOperation = 'multiply'; g.fillStyle = col; g.fillRect(0, 0, c.width, c.height); g.globalCompositeOperation = 'destination-in'; g.drawImage(i, 0, 0); return c; };
      const txt = (s, px, py, sz, col, o = {}) => { x.font = (o.it ? 'italic ' : '') + sz + 'px "' + (o.f || (o.b ? 'SerifB' : 'Serif')) + '"'; x.fillStyle = col; x.textAlign = o.al || 'left'; x.textBaseline = o.base || 'middle'; x.letterSpacing = (o.sp || 0) + 'px'; x.fillText(s, px, py); const w = x.measureText(s).width; x.letterSpacing = '0px'; return w; };
      // la main des bêtas, en bas : elle dépasse de derrière la feuille
      all.forEach((r, i) => { const cur = i === which, cx = 214 + i * 104, cy = cur ? 990 : 1022, m = i - (all.length - 1) / 2; put(im['c_' + r.card], cx, cy, 92, 144, { rot: m * 0.012, sh: 1 }); if (!cur) { x.save(); x.translate(cx, cy); x.rotate(m * 0.012); x.fillStyle = 'rgba(12,8,6,0.42)'; x.fillRect(-46, -72, 92, 144); x.restore(); }
        put(cur ? res.notes_etiquette_rouge : res.notes_etiquette, cx, cy + 34, 84, 32); txt(r.tab, cx, cy + 33, 17, cur ? CREAM : INK, { b: 1, al: 'center' }); });
      put(res.feuille_notes, X + W / 2, Y + H / 2, W + 80, H + 80);
      // l'affiche
      const ax = X + 26, ay = Y + 26, col = tint[colorOf[notes.card]] || tint.bleu;
      put(tinted(res.notes_affiche, col), ax + 260, ay + 404, 520, 808);
      x.save(); x.beginPath(); x.rect(ax + 9, ay + 9, 502, 790); x.clip(); put(res.notes_rayons, ax + 260, ay + 372, 1180, 1180, { rot: 0.12, al: 0.17 }); x.restore();
      put(im.notes_soleil, ax + 260, ay + 100, 176, 176); put(im.notes_pupille, ax + 264, ay + 102, 52, 52);
      put(im['c_' + notes.card], ax + 260, ay + 392, 296, 463, { rot: -0.035, sh: 1 });
      x.shadowColor = 'rgba(0,0,0,0.35)'; x.shadowOffsetY = 4; txt('Bêta ' + notes.tab, ax + 260, ay + 700, 92, CREAM, { f: 'Lettrine', al: 'center' }); x.shadowColor = 'transparent'; x.shadowOffsetY = 0;
      txt((notes.subtitle.split('·')[1] || '').trim(), ax + 260, ay + 764, 22, CREAM, { it: 1, al: 'center', sp: 1 });
      // la grande nouvelle
      const tx = X + 592, tw = 1080; txt('NOTES DE MISE À JOUR', tx, Y + 54, 19, RED, { b: 1, sp: 6 });
      let hs = 50; x.font = hs + 'px "SerifB"'; while (x.measureText(notes.headline).width > tw - 30 && hs > 34) { hs--; x.font = hs + 'px "SerifB"'; }
      const lw = txt(notes.headline[0], tx - 3, Y + 138, hs * 1.75, RED, { f: 'Lettrine', base: 'alphabetic' }); txt(notes.headline.slice(1), tx + lw, Y + 138, hs, INK, { b: 1, base: 'alphabetic' });
      txt(notes.sub, tx, Y + 176, 25, '#6f6559', { it: 1 });
      put(im.notes_filet, tx + tw / 2, Y + 216, tw, 18);
      // les vignettes
      const n = notes.sections.length, gap = 24, vw = Math.min(344, (tw - gap * (n - 1)) / n), vh = 222;
      notes.sections.forEach((s, i) => { const on = i === sel, cx = tx + vw / 2 + i * (vw + gap), y0 = Y + 246 - (on ? 8 : 0), I = im['v' + i]; if (I) { const cardArt = I.width === 486, scene = s.pic.startsWith('scene_'), part = cardArt ? 0.86 : scene ? 0.8 : 1, a = (vw - 8) / (vh - 8); let ch = I.height * part, cw = ch * a; if (cw > I.width * part && !scene) { cw = I.width * part; ch = cw / a; }
          put(I, cx, y0 + vh / 2, vw - 8, vh - 8, { crop: [scene ? 0 : (I.width - cw) / 2, scene ? I.height * 0.95 - ch : (I.height - ch) / 2, cw, ch] }); }
        if (!on) { x.fillStyle = 'rgba(40,26,14,0.26)'; x.fillRect(cx - vw / 2 + 4, y0 + 4, vw - 8, vh - 8); }
        put(res.notes_vignette, cx, y0 + vh / 2, vw, vh); put(on ? res.notes_etiquette_rouge : res.notes_etiquette, cx, y0 + vh + 16, vw, 46);
        const small = vw < 300 ? 17 : 19; x.font = small + 'px "SerifB"'; x.letterSpacing = '2px'; const w = x.measureText(s.title).width; x.letterSpacing = '0px'; put(im[s.picto], cx - w / 2 - 6, y0 + vh + 15, 30, 30); txt(s.title, cx + 16, y0 + vh + 15, small, on ? CREAM : INK, { b: 1, al: 'center', sp: 2 });
        if (on) put(res.notes_marque, cx, y0 + vh + 48, 30, 18); });
      // les nouveautés de la rubrique
      const S = notes.sections[sel], few = S.lines.length <= 3, step = few ? 66 : Math.min(58, 284 / S.lines.length); let fs = few ? 30 : 28, y = Y + 546 + step / 2 + (284 - step * S.lines.length) * 0.25;
      const over = () => { x.font = fs + 'px "Serif"'; return S.lines.some(l => x.measureText(l).width > tw - 50); }; while (over() && fs > 20) fs--;
      S.lines.forEach((l, i) => { put(im.notes_puce, tx + 16, y, 22, 22); txt(l, tx + 46, y, fs, INK); if (i < S.lines.length - 1) put(im.notes_trait, tx + 46 + (tw - 46) / 2, y + step / 2, tw - 46, 8, { al: 0.28 }); y += step; });
      put(im.bouton_jaune, 1660, 984, 290, 78); txt('C\'EST LU', 1660, 983, 25, INK, { b: 1, al: 'center', sp: 3 }); txt('ou Entrée', 1660, 1042, 17, 'rgba(240,227,199,0.85)', { it: 1, al: 'center' });
    });
    return Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL('image/png')]));
  }, { ext, all, which, sel: +(si || 0), wantPreview: !!preview });
  await b.close();
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    if (outU === '-') continue;
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
