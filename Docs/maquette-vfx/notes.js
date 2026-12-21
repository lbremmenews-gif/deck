// Les notes de mise à jour refaites (Loïc, 19 décembre : « si l'écran de note de mise à jour n'est vraiment pas beau, fais un truc
// beau, agréable à lire, quelque chose de vraiment pro »).
// Un feuillet glissé dans le Livre : le soleil à l'œil de la couverture en haut (sa pupille suit la souris), un ruban rouge pour la
// bêta, « À LA UNE » sur un lavis jaune avec une carte du jeu, puis les changements rangés par rubrique sur deux colonnes.
//   feuille_notes     le feuillet (1400 x 960 de papier, 40 px de marge transparente pour l'ombre : toile 1480 x 1040) ;
//   feuille_avis      la même feuille en petit (900 x 600, toile 980 x 680) : le message « vocal sur Discord » ;
//   notes_soleil      le soleil de la couverture, l'œil ouvert sans iris (180 x 180) ; notes_pupille : l'iris rouge fendu (56 x 56) ;
//   notes_ruban       le ruban rouge de la bêta (440 x 60) ;
//   notes_filet       le filet à l'encre avec son losange (1240 x 20) ; notes_trait : un trait fin tremblé (600 x 8) ;
//   notes_puce        la puce des lignes (24 x 24) ;
//   notes_cul_de_lampe l'ornement qui ferme une colonne restée courte (300 x 150) ;
//   notes_onglet      l'onglet d'une bêta d'avant, qui dépasse à droite de la feuille (124 x 48) ; notes_onglet_rouge : celui qu'on lit.
//   node notes.js <Resources/Ui> [maquette.png [fond.jpg [n° de la bêta, 0 = la dernière [menu]]]]   (écrit aussi les .meta, copiés sur celui de jouet_salem.png)
// La maquette reprend, chiffre pour chiffre, la mise en page de UI/TitleMenu.Notes.cs (objet L plus bas) et lit le texte dans ce fichier.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = (f, mime) => 'data:' + mime + ';base64,' + fs.readFileSync(f).toString('base64');

// le texte des notes, lu dans le code du jeu : une seule source
function readNotes() {
  const src = fs.readFileSync(path.join(UNITY, 'Scripts/UI/TitleMenu.Notes.cs'), 'utf8');
  const strs = t => (t.match(/"((?:[^"\\]|\\.)*)"/g) || []).map(q => q.slice(1, -1).replace(/\\"/g, '"'));
  const title = (src.match(/const string Title = "([^"]*)"/) || [])[1] || '';
  return src.split('new Release(').slice(1).map(chunk => {
    const parts = chunk.split('new Section('), h = strs(parts[0]);
    return { title, id: h[0], tab: h[1], subtitle: h[2], card: h[3], headline: h[4], sub: h[5],
      sections: parts.slice(1).map(q => { const v = strs(q.split('),')[0].split('))')[0]); return { title: v[0], picto: v[1], lines: v.slice(2) }; }) };
  });
}

(async () => {
  const outU = process.argv[2], preview = process.argv[3], which = parseInt(process.argv[5] || '0', 10);
  if (!outU) { console.log('usage : node notes.js <Resources/Ui> [maquette.png]'); process.exit(1); }
  const all = readNotes(), notes = all[which]; notes.tabs = all.map(r => r.tab); notes.index = which; notes.launch = process.argv[6] !== 'menu';
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Lettrine: 'UnifrakturCook-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(' + b64(path.join(UNITY, 'Art/Fonts', F[k]), 'font/ttf') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const ext = { paper: b64(path.join(HERE, 'outils/papier.png'), 'image/png') };
  if (preview) {
    const ui = n => { for (const d of ['Art/UI', 'Resources/Ui']) { const f = path.join(UNITY, d, n + '.png'); if (fs.existsSync(f)) return b64(f, 'image/png'); } return null; };
    ['picto_epee', 'picto_oeil', 'picto_boule', 'picto_etoile', 'picto_main', 'picto_couronne', 'picto_casque', 'bouton_jaune'].forEach(n => { ext[n] = ui(n); });
    const card = [path.join(UNITY, 'Art/Placeholders/carte_' + notes.card + '.png'), path.join(HERE, '../../ArtDirection/cartes/carte_' + notes.card + '.png')].find(f => fs.existsSync(f));
    if (card) ext.card = b64(card, 'image/png');
    if (process.argv[4] && fs.existsSync(process.argv[4])) ext.back = b64(process.argv[4], 'image/jpeg');
  }
  const files = await p.evaluate(async ({ ext, notes, wantPreview }) => {
    const K = window.inkKit, INK = K.INK, RED = K.RED, CREAM = K.CREAM, YELLOW = K.YELLOW, BLUE = K.BLUE;
    const im = {}; for (const k in ext) { if (!ext[k]) continue; const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const res = {};
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };

    // ---------- une feuille : papier du Livre, bords à peine tremblés, cadre double, quatre coins dorés à clou rouge, une pliure douce
    const M = 40;
    const sheet = (name, W, H, seed) => mk(name, W + 2 * M, H + 2 * M, 1, c => {
      const r = K.rnd(seed);
      const edge = [[M, M], [M + W, M], [M + W, M + H], [M, M + H]];
      K.setAmp(1.6);
      // l'ombre portée sur la table
      c.save(); c.shadowColor = 'rgba(8,5,3,0.55)'; c.shadowBlur = 30; c.shadowOffsetY = 12; K.shape(c, K.rnd(seed), edge, '#e9dfc6', 0); c.restore();
      // le papier, découpé au bord
      c.save(); K.wobblyPath(c, edge, K.rnd(seed), 1.6, true); c.clip();
      c.drawImage(im.paper, 200, 60, 1500, 1500 * (H + 2 * M) / (W + 2 * M), 0, 0, W + 2 * M, H + 2 * M);
      c.fillStyle = 'rgba(244,234,208,0.34)'; c.fillRect(0, 0, W + 2 * M, H + 2 * M);              // un rien plus clair : c'est une feuille à lire
      const g = c.createRadialGradient(M + W / 2, M + H / 2, Math.min(W, H) * 0.35, M + W / 2, M + H / 2, Math.hypot(W, H) * 0.56);
      g.addColorStop(0, 'rgba(120,84,40,0)'); g.addColorStop(1, 'rgba(120,84,40,0.2)'); c.fillStyle = g; c.fillRect(0, 0, W + 2 * M, H + 2 * M);
      // la pliure : la feuille a voyagé pliée en deux dans le Livre
      const fy = M + H * 0.5, f = c.createLinearGradient(0, fy - 16, 0, fy + 16);
      f.addColorStop(0, 'rgba(60,40,20,0)'); f.addColorStop(0.47, 'rgba(60,40,20,0.07)'); f.addColorStop(0.5, 'rgba(255,250,235,0.2)'); f.addColorStop(0.53, 'rgba(60,40,20,0.05)'); f.addColorStop(1, 'rgba(60,40,20,0)');
      c.fillStyle = f; c.fillRect(M, fy - 16, W, 32);
      // quelques rousseurs
      for (let i = 0; i < 9; i++) { const px = M + 30 + r() * (W - 60), py = M + 30 + r() * (H - 60), rad = 6 + r() * 16; const q = c.createRadialGradient(px, py, 0, px, py, rad); q.addColorStop(0, 'rgba(150,104,52,0.10)'); q.addColorStop(1, 'rgba(150,104,52,0)'); c.fillStyle = q; c.fillRect(px - rad, py - rad, 2 * rad, 2 * rad); }
      c.restore();
      // le bord à l'encre, le filet du dedans
      K.shape(c, K.rnd(seed), edge, null, 4.5);
      const a = 16; K.line(c, r, [[M + a, M + a], [M + W - a, M + a], [M + W - a, M + H - a], [M + a, M + H - a], [M + a, M + a]], 1.5, INK, 1);
      // les coins de la couverture, en petit
      const co = 58;
      [[M + a, M + a, 1, 1], [M + W - a, M + a, -1, 1], [M + W - a, M + H - a, -1, -1], [M + a, M + H - a, 1, -1]].forEach(q => {
        K.shape(c, r, [[q[0], q[1]], [q[0] + q[2] * co, q[1]], [q[0], q[1] + q[3] * co]], YELLOW, 2.4);
        K.blob(c, r, q[0] + q[2] * co * 0.27, q[1] + q[3] * co * 0.27, 5, 5, RED, 1.8);
      });
      K.setAmp(2.2);
    });
    sheet('feuille_notes', 1400, 960, 9101);
    sheet('feuille_avis', 900, 600, 9102);

    // ---------- le soleil à l'œil de la couverture (l'iris est une pièce à part : il suit la souris)
    mk('notes_soleil', 180, 180, 2, c => {
      const r = K.rnd(9110), C = 90;
      K.rays(c, r, C, C, 50, 86, 70, 20, YELLOW, RED, 2.2);
      K.blob(c, r, C, C, 58, 58, YELLOW, 3);
      K.blob(c, r, C, C, 47, 47, '#22407a', 2.4);
      K.almond(c, r, C, C, 40, 21, CREAM, 0, false, 1);            // l'iris de l'amande est recouvert juste après
      K.blob(c, K.rnd(9111), C, C, 17.5, 17.5, CREAM, 0);
    });
    mk('notes_pupille', 56, 56, 2, c => {
      const r = K.rnd(9112);
      K.blob(c, r, 28, 28, 16.5, 16.5, RED, 2.4);
      K.blob(c, r, 28, 28, 3.6, 12.5, INK, 0);
      c.globalAlpha = 0.85; K.blob(c, r, 22, 21, 3, 3, '#f6d9cf', 0); c.globalAlpha = 1;
    });

    // ---------- le ruban rouge, ses deux queues fendues repliées derrière
    mk('notes_ruban', 440, 60, 2, c => {
      const r = K.rnd(9120);
      const tail = s => { const x0 = s < 0 ? 46 : 394, x1 = s < 0 ? 4 : 436, xn = s < 0 ? 22 : 418; K.shape(c, r, [[x0, 16], [x1, 16], [xn, 36], [x1, 56], [x0, 56]], '#8f2d1d', 2.4); };
      tail(-1); tail(1);
      K.shape(c, r, [[30, 6], [410, 6], [410, 48], [30, 48]], RED, 2.8);
      // le pli sombre entre le ruban et chaque queue
      K.shape(c, r, [[30, 48], [46, 56], [46, 48]], '#5e1d12', 1.6); K.shape(c, r, [[410, 48], [394, 56], [394, 48]], '#5e1d12', 1.6);
      c.globalAlpha = 0.5; K.line(c, r, [[40, 12], [400, 12]], 1.2, '#f0c9b8', 0.6); K.line(c, r, [[40, 42], [400, 42]], 1.2, '#f0c9b8', 0.6); c.globalAlpha = 1;
    });

    // ---------- le filet (un trait, un losange rouge au milieu, deux points) et le trait fin des rubriques
    mk('notes_filet', 1240, 20, 2, c => {
      const r = K.rnd(9130);
      K.line(c, r, [[4, 10], [592, 10]], 2.4, INK, 1.2); K.line(c, r, [[648, 10], [1236, 10]], 2.4, INK, 1.2);
      K.shape(c, r, [[620, 2], [630, 10], [620, 18], [610, 10]], RED, 2);
      K.blob(c, r, 600, 10, 2.4, 2.4, INK, 0); K.blob(c, r, 640, 10, 2.4, 2.4, INK, 0);
    });
    mk('notes_trait', 600, 8, 2, c => { K.line(c, K.rnd(9131), [[2, 4], [598, 4]], 1.5, INK, 1.1); });
    mk('notes_puce', 24, 24, 3, c => { K.setAmp(0.8); K.shape(c, K.rnd(9132), [[12, 4], [20, 12], [12, 20], [4, 12]], RED, 1.8); K.setAmp(2.2); });

    // ---------- les onglets : une languette de papier arrondie à droite ; celle qu'on lit est rouge
    const tab = (name, fill, seed) => mk(name, 124, 48, 2, c => {
      const r = K.rnd(seed); K.setAmp(1.2);
      const pts = [[3, 4], [100, 4]].concat(K.ellipsePts(100, 24, 20, 20, 9, -Math.PI / 2, Math.PI / 2), [[100, 44], [3, 44]]);
      K.shape(c, r, pts, fill, 2.6);
      c.globalAlpha = 0.35; K.line(c, r, [[30, 10], [98, 10]], 1.1, fill === RED ? '#f0c9b8' : '#8d8674', 0.6); c.globalAlpha = 1;
      K.setAmp(2.2);
    });
    tab('notes_onglet', '#efe4c8', 9140); tab('notes_onglet_rouge', RED, 9141);

    // ---------- le cul-de-lampe : l'ornement qui ferme une colonne restée courte (un œil, trois gouttes, deux volutes)
    mk('notes_cul_de_lampe', 300, 150, 2, c => {
      const r = K.rnd(9150), C = 150;
      K.setAmp(1.4);
      const vol = sg => { const pts = []; for (let i = 0; i <= 26; i++) { const t = i / 26, a = t * Math.PI * 2.6, rad = 22 * (1 - t * 0.72); pts.push([C + sg * (112 - Math.cos(a) * rad - t * 8), 44 + Math.sin(a) * rad * 0.9]); } K.line(c, r, [[C + sg * 46, 46]].concat([[C + sg * 70, 36], [C + sg * 90, 44]], pts), 3, INK, 0.8); };
      vol(-1); vol(1);
      K.almond(c, r, C, 46, 40, 20, RED, 0, true, 1);
      [[0, 86, 7], [-22, 78, 4.5], [22, 78, 4.5], [0, 112, 4.5], [0, 132, 2.8]].forEach(q => K.shape(c, r, [[C + q[0], q[1] - q[2] * 1.5], [C + q[0] + q[2], q[1]], [C + q[0], q[1] + q[2] * 1.5], [C + q[0] - q[2], q[1]]], q[2] > 5 ? YELLOW : INK, q[2] > 5 ? 2 : 0));
      K.setAmp(2.2);
    });

    const out = {};
    for (const k in res) out[k] = res[k].toDataURL('image/png');

    if (wantPreview) {
      // ---------- la maquette : l'écran du jeu (1920 x 1080), mêmes chiffres que TitleMenu.Notes.cs
      const L = { W: 1400, H: 960, X: 260, Y: 68, colX: [80, 730], colW: 590, colTop: 366, colBottom: 850 };
      const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d');
      if (im.back) x.drawImage(im.back, 0, 0, 1920, 1080, 0, 0, 1920, 1080); else { x.fillStyle = '#4a3323'; x.fillRect(0, 0, 1920, 1080); }
      x.fillStyle = 'rgba(12,8,6,0.62)'; x.fillRect(0, 0, 1920, 1080);
      const put = (n, cx, cy, w, h, rot, al) => { const i = res[n] || im[n]; if (!i) return; x.save(); x.translate(L.X + cx, L.Y + cy); if (rot) x.rotate(rot); if (al !== undefined) x.globalAlpha = al; x.drawImage(i, -w / 2, -h / 2, w, h); x.restore(); };
      const font = (sz, bold, it) => (it ? 'italic ' : '') + sz + 'px "' + (bold ? 'SerifB' : 'Serif') + '"';
      const txt = (s, px, py, sz, col, o) => {
        o = o || {}; x.font = font(sz, o.bold, o.it); x.fillStyle = col; x.textAlign = o.al || 'left'; x.textBaseline = 'middle';
        x.letterSpacing = (o.sp || 0) + 'px'; x.fillText(s, L.X + px, L.Y + py); x.letterSpacing = '0px';
      };
      // la ponctuation française ne passe jamais seule à la ligne : « mot, mot !, mot », mot :
      const glue = s => { const o = []; s.split(' ').forEach(w => { if (o.length && (/^[!?:;»]/.test(w) || o[o.length - 1] === '«' || /(^|\s)«$/.test(o[o.length - 1]))) o[o.length - 1] += ' ' + w; else o.push(w); }); return o; };
      const wrap = (s, sz, w) => { x.font = font(sz); const out = []; let cur = ''; glue(s).forEach(wd => { const t = cur ? cur + ' ' + wd : wd; if (x.measureText(t).width > w && cur) { out.push(cur); cur = wd; } else cur = t; }); if (cur) out.push(cur); return out; };
      notes.tabs.forEach((t, i) => { const cur = i === notes.index, tx = L.W + (cur ? 50 : 36), ty = 250 + i * 56; put(cur ? 'notes_onglet_rouge' : 'notes_onglet', tx, ty, 124, 48); txt(t, tx + 10, ty - 1, 19, cur ? CREAM : INK, { bold: 1, al: 'center', sp: 1 }); });
      txt('les bêtas', L.W + 62, 250 + notes.tabs.length * 56 - 2, 15, 'rgba(240,227,199,0.8)', { it: 1, al: 'center' }); txt('d\'avant', L.W + 62, 250 + notes.tabs.length * 56 + 18, 15, 'rgba(240,227,199,0.8)', { it: 1, al: 'center' });
      put('feuille_notes', L.W / 2, L.H / 2, L.W + 80, L.H + 80);
      put('notes_soleil', 700, 8, 150, 150); put('notes_pupille', 703, 9, 44, 44);
      txt(notes.title, 700, 112, 38, INK, { bold: 1, al: 'center', sp: 5 });
      put('notes_ruban', 700, 164, 400, 54); txt(notes.subtitle, 700, 161, 20, CREAM, { bold: 1, al: 'center', sp: 2 });
      put('notes_filet', 700, 206, 1240, 20);
      // à la une
      x.save(); x.globalAlpha = 0.5; x.fillStyle = YELLOW; x.fillRect(L.X + 92, L.Y + 232, 1216, 108); x.restore();
      if (im.card) { x.save(); x.translate(L.X + 166, L.Y + 276); x.rotate(-0.09); x.shadowColor = 'rgba(8,5,3,0.4)'; x.shadowBlur = 12; x.shadowOffsetY = 5; x.drawImage(im.card, -54, -84.5, 108, 169); x.restore(); }
      txt('À LA UNE', 262, 247, 17, RED, { bold: 1, sp: 5 });
      // la lettrine : la première lettre du titre, en gothique rouge
      x.font = '60px "Lettrine"'; x.fillStyle = RED; x.textAlign = 'left'; x.textBaseline = 'alphabetic'; x.fillText(notes.headline[0], L.X + 260, L.Y + 304);
      const lw = x.measureText(notes.headline[0]).width;
      x.font = font(34, 1); x.fillStyle = INK; x.fillText(notes.headline.slice(1), L.X + 262 + lw, L.Y + 302);
      txt(notes.sub, 264, 324, 21, '#6f6559', { it: 1 });
      // les deux colonnes : on verse les rubriques l'une après l'autre, la colonne la plus courte reçoit la suivante
      const lay = fs => { const lh = Math.round(fs * 1.34), cols = [[], []], hgt = [0, 0];
        notes.sections.forEach(s => { const k = hgt[0] <= hgt[1] ? 0 : 1; const items = s.lines.map(t => wrap(t, fs, L.colW - 40)); const h = 52 + items.reduce((a, it) => a + it.length * lh + 10, 0) + 16; cols[k].push({ s, items, y: hgt[k] }); hgt[k] += h; });
        return { cols, hgt, lh }; };
      let fs = 22, R = lay(fs); while (Math.max(R.hgt[0], R.hgt[1]) - 16 > L.colBottom - L.colTop && fs > 18) { fs--; R = lay(fs); }
      x.save(); x.translate(L.X + 700, L.Y + (L.colTop + L.colBottom) / 2); x.rotate(Math.PI / 2); x.globalAlpha = 0.55; x.drawImage(res.notes_trait, -(L.colBottom - L.colTop) / 2, -4, L.colBottom - L.colTop, 8); x.restore();
      R.cols.forEach((col, k) => col.forEach(blk => {
        const x0 = L.colX[k]; let y = L.colTop + blk.y;
        put(blk.s.picto, x0 + 22, y + 20, 40, 40); txt(blk.s.title, x0 + 54, y + 21, 20, RED, { bold: 1, sp: 4 });
        put('notes_trait', x0 + L.colW / 2, y + 44, L.colW, 8, 0, 0.6);
        y += 52;
        blk.items.forEach(lines => { put('notes_puce', x0 + 18, y + R.lh / 2, 16, 16); lines.forEach((ln, i) => txt(ln, x0 + 40, y + R.lh * (i + 0.5), fs, INK)); y += lines.length * R.lh + 10; });
      }));
      // le cul-de-lampe ferme la colonne la plus courte, s'il lui reste de la place
      { const k = R.hgt[0] <= R.hgt[1] ? 0 : 1, used = Math.max(0, R.hgt[k] - 16), left = (L.colBottom - L.colTop) - used; if (left >= 190) put('notes_cul_de_lampe', L.colX[k] + L.colW / 2, L.colTop + used + left / 2 + 6, 320, 160, 0, 0.9); }
      put('bouton_jaune', 700, 900, 300, 72); txt(notes.launch ? 'C\'EST LU' : 'FERMER', 700, 900, 23, INK, { bold: 1, al: 'center', sp: 3 });
      txt('ou Entrée', 866, 902, 17, '#6f6559', { it: 1 });
      out.apercu = c.toDataURL('image/png');
      out.info = 'écriture ' + fs + ', colonnes ' + R.hgt.map(h => h - 16).join(' / ') + ' sur ' + (L.colBottom - L.colTop);
    }
    return out;
  }, { ext, notes, wantPreview: !!preview });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  for (const k in files) {
    if (k === 'info') { console.log(files[k]); continue; }
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'images');
})();
