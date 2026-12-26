// Rendu des cinématiques : ouvre un Chromium, charge le moteur, les acteurs et les films, sort des images.
//   node rendu.js planche <film> <t0> <t1> <n> [colonnes] [largeur d'une vignette] [options json]   → out/<film>_planche.jpg
//   node rendu.js temps <film> "t1,t2,…" [colonnes] [largeur] [options json]                          → out/<film>_temps.jpg
//   node rendu.js image <film> <t> [largeur] [options json]                                         → out/<film>_<t>.jpg
//   node rendu.js zone <film> "t1,t2,…" "x,y,w,h" [colonnes] [agrandissement] [options json]      → out/<film>_zone.jpg (la même zone à plusieurs instants)
//   node rendu.js calc x "<expression JS>"                                                           → la valeur, en JSON
//   node rendu.js video <film> <dossier> [t0] [t1] [part] [parts] [options json]                    → <dossier>/%05d.jpg
//   node rendu.js pieces <lot> [<Resources/Decors> <Resources/Ui>]                                    → les images d'un écran (window.PIECES.<lot>, ex. diable :
//        pacte_pieces.js), en PNG transparents, avec leur .meta s'il manque ; sans dossiers : out/pieces_<lot>/ et un aperçu du hall
// OUT=nom.jpg devant « planche » ou « image » change le nom du fichier (pour en rendre plusieurs à la fois).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, VFX = require('path').resolve(__dirname, '..');
const FILES = ['moteur.js', 'acteurs.js', 'gestes.js', 'fusion.js', 'livre.js', 'decor.js', 'victoire.js', 'victoire2.js', 'fusionfilm.js', 'revelation.js', 'introkit.js', 'intro.js', 'intro2.js', 'delivrance.js', 'defaite.js', 'passage.js', 'porte.js', 'cartouche.js', 'pacte.js', 'pacte_pieces.js', 'suite.js', 'coup.js', 'enveloppe.js', 'ombre.js', 'essai.js', 'cartes.js', 'apercus.js'];
// Les vraies pièces du jeu (images de l'interface, illustrations de cartes, polices) : l'intro les anime.
const UNITY = path.resolve(VFX, '../../Unity/Assets/_Project');
const UI = ['boule_socle', 'boule_verre', 'boule_brume', 'boule_reflet', 'boule_rayons', 'boule_lueur', 'boule_eclat', 'picto_coeur', 'picto_couronne', 'picto_crane', 'picto_epee', 'picto_bouclier', 'picto_eclair', 'picto_inconnu', 'picto_oeil', 'picto_fleche', 'picto_etoile',
  'case_coffre', 'case_nuee', 'case_cloche', 'case_autel', 'case_secret', 'etat_scelle', 'etat_ombre', 'signe_rat', 'signe_crapaud', 'signe_hibou', 'signe_serpent', 'bulletin', 'fente', 'hotel_enseigne', 'hotel_sonnette', 'hotel_sonnette_sonnee',
  'orbe_energie', 'pile_pioche', 'pile_defausse', 'carte_dos', 'carte_cadre_rat', 'carte_cadre_crapaud', 'carte_cadre_hibou', 'carte_cadre_serpent', 'bulle_intention', 'ecu_armure', 'etiquette_prix_ok', 'corbeille', 'tampon_mention', 'crayon_hibou', 'crayon_rat', 'crayon_crapaud', 'crayon_serpent', 'vignette_crapaud', 'vignette_hibou', 'vignette_rat', 'vignette_serpent', 'etiquette_offert', 'picto_main', 'picto_boule', 'visee_pointe', 'pastille_pret', 'croix_oeil', 'bulletin_mini', 'cocarde'];
// les pièces du Poisson et du Chien (héros à débloquer) sont rangées dans Resources/Ui
const UI2 = ['cle_chambre', 'carte_cadre_poisson', 'carte_cadre_chien', 'crayon_poisson', 'crayon_chien', 'signe_poisson', 'signe_chien', 'vignette_poisson', 'vignette_chien'];
const ART = ['langue', 'dos_rond', 'pickpocket', 'esquive', 'coup_d_aile', 'aile_repliee', 'coup_de_croc', 'ecailles', 'gifle', 'opprobre', 'nageoire', 'plongeon', 'queue_de_poisson', 'coup_de_patte', 'en_boule', 'sur_la_piste'];
const FONTS = { MelTitre: 'Art/Fonts/MelchisedecTitre-SemiBold.ttf', MelTexte: 'Art/Fonts/MelchisedecTexte-Bold.ttf' };
function gameAssets() {
  const imgs = {}, fonts = {}; const put = (k, f) => { if (fs.existsSync(f)) imgs[k] = 'data:image/png;base64,' + fs.readFileSync(f).toString('base64'); else console.log('pièce absente :', f); };
  UI.forEach(n => put(n, path.join(UNITY, 'Art/UI', n + '.png'))); UI2.forEach(n => put(n, path.join(UNITY, 'Resources/Ui', n + '.png'))); ART.forEach(n => put('art_' + n, path.join(UNITY, 'Resources/CardArt', n + '.png')));
  for (const k in FONTS) { const f = path.join(UNITY, FONTS[k]); if (fs.existsSync(f)) fonts[k] = fs.readFileSync(f).toString('base64'); }
  return { imgs, fonts };
}

async function open() {
  const b = await chromium.launch({ args: ['--disable-gpu-vsync', '--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message, (e.stack || '').split('\n').slice(0, 4).join(' | ')));
  p.on('console', m => { if (m.type() === 'error' || m.text().startsWith('LOG')) console.log(m.text()); });
  await p.setContent('<html><body style="margin:0;background:#222"></body></html>');
  if (process.env.BOIL !== undefined) await p.evaluate(v => { window.BOIL = +v; }, process.env.BOIL);
  if (process.env.GRAIN_BLUR) await p.evaluate(v => { window.GRAIN_BLUR = +v; }, process.env.GRAIN_BLUR);
  const sansGrain = !!process.env.SANS_GRAIN;       // SANS_GRAIN=1 : le film sans le grain du papier (le jeu le repose par-dessus la vidéo, net, à la taille de l'écran)
  await p.addScriptTag({ path: path.join(VFX, 'cards.js') });
  for (const f of FILES) if (fs.existsSync(path.join(HERE, f))) await p.addScriptTag({ path: path.join(HERE, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.join(VFX, 'outils/papier.png')).toString('base64');
  await p.evaluate(async ({ imgs, fonts }) => {
    CN.img = {}; await Promise.all(Object.keys(imgs).map(async k => { const im = new Image(); im.src = imgs[k]; await im.decode(); CN.img[k] = im; }));
    for (const k in fonts) { try { const ff = new FontFace(k, 'url(data:font/ttf;base64,' + fonts[k] + ')'); await ff.load(); document.fonts.add(ff); } catch (e) { console.log('LOG police', k, e.message); } }
  }, gameAssets());
  if (sansGrain) await p.evaluate(() => { window.SANS_GRAIN = 1; });
  await p.evaluate(async (src) => {
    const img = new Image(); img.src = src; await img.decode(); CN.paperImg = img;
    try { await document.fonts.load('bold 40px "DejaVu Serif"'); } catch (e) { }
    if (window.GRAIN_BLUR) CN.grainBlur = window.GRAIN_BLUR;
    CN.noGrain = !!window.SANS_GRAIN;
    window._cv = CN.canvas(1920, 1080);
    window.renderAt = (name, t, opt) => { const f = window.FILMS[name]; if (!f) throw new Error('film inconnu : ' + name); const x = window._cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); x.globalAlpha = 1; x.globalCompositeOperation = 'source-over'; CN.G.ctx = x; CN.G.u = 1; CN.G.lwk = 1; CN.G.t = t; CN.G.boil = Math.floor(t * (window.BOIL === undefined ? 4 : window.BOIL)); f.draw(x, t, opt || {}); return window._cv; };
    window.frameJpg = (name, t, opt, w, q) => { const c = window.renderAt(name, t, opt); if (!w || w === 1920) return c.toDataURL('image/jpeg', q || 0.93); const s = CN.canvas(w, Math.round(w * 9 / 16)), x = s.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(c, 0, 0, s.width, s.height); return s.toDataURL('image/jpeg', q || 0.9); };
    // planche de détails : la même zone [x, y, w, h] de l'image, à plusieurs instants, agrandie k fois
    window.sheetCrop = (name, times, cols, box, k, opt) => { const w = Math.round(box[2] * k), h = Math.round(box[3] * k), rows = Math.ceil(times.length / cols), s = CN.canvas(cols * w, rows * h), x = s.getContext('2d'); x.imageSmoothingQuality = 'high';
      times.forEach((t, i) => { const c = window.renderAt(name, t, opt); const X = (i % cols) * w, Y = Math.floor(i / cols) * h; x.drawImage(c, box[0], box[1], box[2], box[3], X, Y, w, h); x.fillStyle = 'rgba(0,0,0,.6)'; x.fillRect(X, Y, 62, 20); x.fillStyle = '#fff'; x.font = '14px monospace'; x.fillText(t.toFixed(2), X + 5, Y + 15); x.strokeStyle = '#000'; x.strokeRect(X + 0.5, Y + 0.5, w, h); });
      return s.toDataURL('image/jpeg', 0.9); };
    window.sheet = (name, times, cols, w, opt) => { const h = Math.round(w * 9 / 16), rows = Math.ceil(times.length / cols), s = CN.canvas(cols * w, rows * h), x = s.getContext('2d'); x.imageSmoothingQuality = 'high';
      times.forEach((t, i) => { const c = window.renderAt(name, t, opt); const X = (i % cols) * w, Y = Math.floor(i / cols) * h; x.drawImage(c, X, Y, w, h); x.fillStyle = 'rgba(0,0,0,.6)'; x.fillRect(X, Y, 62, 20); x.fillStyle = '#fff'; x.font = '14px monospace'; x.fillText(t.toFixed(2), X + 5, Y + 15); x.strokeStyle = '#000'; x.strokeRect(X + 0.5, Y + 0.5, w, h); });
      return s.toDataURL('image/jpeg', 0.88); };
  }, paper);
  return { b, p };
}
const save = (dataUrl, file) => fs.writeFileSync(file, Buffer.from(dataUrl.split(',')[1], 'base64'));

(async () => {
  const [mode, film, ...a] = process.argv.slice(2);
  const { b, p } = await open(); fs.mkdirSync(path.join(HERE, 'out'), { recursive: true });
  try {
    if (mode === 'planche') {
      const t0 = +a[0], t1 = +a[1], n = +a[2], cols = +(a[3] || 4), w = +(a[4] || 480), opt = a[5] ? JSON.parse(a[5]) : {};
      const times = []; for (let i = 0; i < n; i++) times.push(n === 1 ? t0 : t0 + (t1 - t0) * i / (n - 1));
      const out = path.join(HERE, 'out', process.env.OUT || (film + '_planche.jpg')); save(await p.evaluate(([f, ts, c, w, o]) => window.sheet(f, ts, c, w, o), [film, times, cols, w, opt]), out); console.log(out);
    } else if (mode === 'temps') {   // une planche à des instants choisis : node rendu.js temps <film> "t1,t2,…" [colonnes] [largeur] [options]
      const times = a[0].split(',').map(Number), cols = +(a[1] || 4), w = +(a[2] || 480), opt = a[3] ? JSON.parse(a[3]) : {};
      const out = path.join(HERE, 'out', process.env.OUT || (film + '_temps.jpg')); save(await p.evaluate(([f, ts, c, w, o]) => window.sheet(f, ts, c, w, o), [film, times, cols, w, opt]), out); console.log(out);
    } else if (mode === 'zone') {    // détails : node rendu.js zone <film> "t1,t2,…" "x,y,w,h" [colonnes] [agrandissement] [options]
      const times = a[0].split(',').map(Number), box = a[1].split(',').map(Number), cols = +(a[2] || 4), k = +(a[3] || 1), opt = a[4] ? JSON.parse(a[4]) : {};
      const out = path.join(HERE, 'out', process.env.OUT || (film + '_zone.jpg')); save(await p.evaluate(([f, ts, c, bx, k, o]) => window.sheetCrop(f, ts, c, bx, k, o), [film, times, cols, box, k, opt]), out); console.log(out);
    } else if (mode === 'calc') {    // évalue une expression dans la page (pour lire des positions) : node rendu.js calc x "expression"
      console.log(JSON.stringify(await p.evaluate(src => (0, eval)(src), a[0])));
    } else if (mode === 'image') {
      const t = +a[0], w = +(a[1] || 1920), opt = a[2] ? JSON.parse(a[2]) : {};
      const out = path.join(HERE, 'out', process.env.OUT || (film + '_' + t.toFixed(2) + '.jpg')); save(await p.evaluate(([f, t, o, w]) => window.frameJpg(f, t, o, w, 0.92), [film, t, opt, w]), out); console.log(out);
    } else if (mode === 'flip') {   // planches du jeu de la carte fusionnée : node rendu.js flip <snake|toad|rat|owl|fish|dog|tous> [dossier]
      // même format que Docs/maquette-vfx/flipbooks.js : 9 colonnes de 384 × 600, 12 images de repos puis 42 d'action, 12 i/s, coup à 0,9 s
      const FR = { snake: 'serpent', toad: 'crapaud', rat: 'rat', owl: 'hibou', fish: 'poisson', dog: 'chien' };
      const list = film === 'tous' ? Object.keys(FR) : [film], dir = a[0] || path.join(HERE, 'out', 'flips'); fs.mkdirSync(dir, { recursive: true });
      for (const an of list) {
        const d = await p.evaluate(an => {
          const FW = 384, FH = 600, COLS = 9, IDLE = 12, ATTACK = 42, FPS = 12, T0 = 0.25, rows = Math.ceil((IDLE + ATTACK) / COLS);
          const sheet = CN.canvas(FW * COLS, FH * rows), sx = sheet.getContext('2d'); sx.imageSmoothingQuality = 'high';
          const one = CN.canvas(512, 800), ox = one.getContext('2d');
          for (let k = 0; k < IDLE + ATTACK; k++) {
            const idle = k < IDLE, time = k / FPS;
            ox.setTransform(1, 0, 0, 1, 0, 0); ox.globalAlpha = 1; ox.globalCompositeOperation = 'source-over'; ox.clearRect(0, 0, 512, 800);
            CN.G.ctx = ox; CN.G.u = 1; CN.G.lwk = 1; CN.G.t = time; CN.G.boil = 0; CN.G.loop = 1;   // G.loop : la boucle de repos se referme sans saut (fusion.js)
            try { CN.Fu.card(an, idle ? CN.Fu.idle(time) : CN.Fu.poseAt(T0 + (k - IDLE) / FPS, time), { k: 1 }); } finally { CN.G.loop = 0; }
            sx.drawImage(one, (k % COLS) * FW, Math.floor(k / COLS) * FH, FW, FH);
          }
          return sheet.toDataURL('image/png');
        }, an);
        const out = path.join(dir, 'flip_melchisedech_' + FR[an] + '.png'); save(d, out); console.log(out);
      }
    } else if (mode === 'pieces') {   // les images d'un écran : node rendu.js pieces <lot> [<Resources/Decors> <Resources/Ui>]
      const outD = a[0], outU = a[1], files = await p.evaluate(n => window.PIECES[n].pieces(), film);
      const crypto = require('crypto'), dirD = outD || path.join(HERE, 'out', 'pieces_' + film), dirU = outU || dirD; fs.mkdirSync(dirD, { recursive: true }); fs.mkdirSync(dirU, { recursive: true });
      // le .meta d'une image nouvelle : copié sur un modèle du même dossier (décor = texture, pièce = sprite), un guid neuf ; jamais réécrit
      const meta = (file, model, sprite) => { if (!outD || fs.existsSync(file + '.meta') || !fs.existsSync(model)) return; let m = fs.readFileSync(model, 'utf8'); m = m.replace(/guid: [0-9a-f]{32}/, 'guid: ' + crypto.randomBytes(16).toString('hex')); if (sprite) { const nm = path.basename(file, '.png') + '_0'; m = m.replace(/second: .*_0/, 'second: ' + nm).replace(/name: [a-z_]+_0/, 'name: ' + nm); } fs.writeFileSync(file + '.meta', m); };
      let n = 0; for (const k in files) { const dec = k.startsWith('D:'), dir = dec ? dirD : dirU, file = path.join(dir, k.replace('D:', '') + '.png'); save(files[k], file); meta(file, dec ? path.join(dirD, 'lavis_chien.png.meta') : path.join(dirU, 'cle_chambre.png.meta'), !dec); n++; }
      if (!outD) for (const beck of [0, 1]) save(await p.evaluate(([n, b]) => window.PIECES[n].hallSheet(b), [film, beck]), path.join(dirD, 'hall_' + beck + '.png'));
      console.log(n, 'images dans', dirD, outU ? 'et ' + dirU : '');
    } else if (mode === 'video') {
      const dir = a[0]; fs.mkdirSync(dir, { recursive: true });
      const info = await p.evaluate(f => ({ dur: window.FILMS[f].dur, fps: window.FILMS[f].fps || 24 }), film);
      const t0 = a[1] !== undefined && a[1] !== '' ? +a[1] : 0, t1 = a[2] !== undefined && a[2] !== '' ? +a[2] : info.dur, part = +(a[3] || 0), parts = +(a[4] || 1), opt = a[5] ? JSON.parse(a[5]) : {};
      const f0 = Math.round(t0 * info.fps), f1 = Math.round(t1 * info.fps); const T = Date.now(); let n = 0;
      for (let f = f0; f < f1; f++) { if (f % parts !== part) continue; save(await p.evaluate(([name, t, o]) => window.frameJpg(name, t, o, 1920, 0.95), [film, f / info.fps, opt]), path.join(dir, String(f - f0).padStart(5, '0') + '.jpg')); n++; }
      console.log('images', n, 'en', ((Date.now() - T) / 1000).toFixed(1), 's');
    }
  } finally { await b.close(); }
})();
