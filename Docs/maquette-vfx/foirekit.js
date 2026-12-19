// Exporte les images de la Fête foraine du Diable pour Unity.  node foirekit.js <Resources/Decors> <Resources/Ui>
// Sans dossiers : une planche de contrôle dans out/foire. Dessins : foire.js. Écran : CombatScreen.Fair*.cs.
// Écrit aussi le .meta de chaque image nouvelle (décor = texture, pièce = sprite), copié sur un modèle du même dossier.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
(async () => {
  let outD = process.argv[2], outU = process.argv[3]; const dry = !outD;
  if (dry) { outD = outU = path.resolve(__dirname, 'out/foire'); fs.mkdirSync(outD, { recursive: true }); }
  const fonts = process.env.FONTS || path.resolve(__dirname, '../../Unity/Assets/_Project/Art/Fonts');
  const F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error') console.log('ERR', m.text()); });
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js', 'lieux.js', 'peinture.js', 'foire.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const papier = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'outils/papier.png')).toString('base64');
  const files = await p.evaluate(async (papier) => {
    { const im = new Image(); im.src = papier; await im.decode(); window.foirePapier = im; }
    const K = window.inkKit, Fo = window.foire, res = {};
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = name.startsWith('D:') ? c.toDataURL('image/jpeg', 0.92) : c.toDataURL('image/png'); };
    // ---------------- les décors ----------------
    mk('D:foire_allee', 1920, 1080, x => Fo.allee(x, K.rnd(5001)));
    mk('D:foire_tir', 1920, 1080, x => Fo.tir(x, K.rnd(5002)));
    mk('D:foire_queue', 1920, 1080, x => Fo.queue(x, K.rnd(5003)));
    mk('D:foire_tape', 1920, 1080, x => Fo.tape(x, K.rnd(5004)));
    mk('D:foire_train', 1920, 1080, x => Fo.train(x, K.rnd(5005)));
    mk('D:foire_glaces', 1920, 1080, x => Fo.glaces(x, K.rnd(5006)));
    // ---------------- ce que voit chaque héros ----------------
    Fo.HEROS.forEach((h, i) => {
      mk('foire_carabine_' + h, 620, 760, x => Fo.carabine(x, K.rnd(5100 + i), h));
      mk('foire_anneau_' + h, 300, 620, x => Fo.anneau(x, K.rnd(5110 + i), h));
      mk('foire_maillet_' + h, 460, 560, x => Fo.maillet(x, K.rnd(5120 + i), h));
      mk('foire_wagon_' + h, 1920, 460, x => Fo.wagon(x, K.rnd(5130 + i), h));
      mk('foire_coiffe_' + h, 1920, 220, x => Fo.coiffe(x, K.rnd(5140 + i), h));
      mk('foire_museau_' + h, 600, 200, x => Fo.museau(x, K.rnd(5170 + i), h));
      mk('foire_patte_' + h, 320, 420, x => Fo.patte(x, K.rnd(5150 + i), h, 160, 90, 0.9, 0, 340));
      mk('foire_reflet_' + h, 300, 520, x => Fo.reflet(x, h, false));
      mk('foire_reflet_' + h + '_rouge', 300, 520, x => Fo.reflet(x, h, true));
    });
    mk('foire_bocal', 1920, 1080, x => Fo.bocal(x, K.rnd(5160)));
    // ---------------- les pièces ----------------
    mk('foire_anneau_diable', 200, 220, x => Fo.anneauDiable(x, K.rnd(5290)));
    ['ferme', 'ouvert', 'or', 'creve'].forEach((k, i) => mk('foire_oeil_' + k, 240, 150, x => Fo.oeilCible(x, K.rnd(5200 + i), k)));
    mk('foire_viseur', 120, 120, x => Fo.viseur(x, K.rnd(5210)));
    mk('foire_balle', 40, 76, x => Fo.balle(x, K.rnd(5211)));
    mk('foire_pif', 160, 160, x => Fo.pif(x, K.rnd(5212)));
    mk('foire_pif_rouge', 160, 160, x => Fo.pif(x, K.rnd(5213), K.RED));
    mk('foire_segment', 64, 64, x => Fo.segment(x, K.rnd(5220)));
    mk('foire_pointe', 120, 120, x => Fo.pointe(x, K.rnd(5221)));
    mk('foire_anneau', 300, 160, x => K.ring(x, K.rnd(5222), 150, 80, 70, 70, 52, 52, '#d9a531', 5));
    mk('foire_diablotin', 200, 230, x => Fo.diablotin(x, K.rnd(5230), false));
    mk('foire_diablotin_ko', 200, 230, x => Fo.diablotin(x, K.rnd(5231), true));
    mk('foire_taupe', 200, 230, x => Fo.taupeTrou(x, K.rnd(5232), false));
    mk('foire_taupe_ko', 200, 230, x => Fo.taupeTrou(x, K.rnd(5233), true));
    mk('foire_trou_devant', 340, 90, x => Fo.trouDevant(x, K.rnd(5234)));
    for (let i = 0; i < 8; i++) mk('foire_spectre_' + i, 360, 460, x => Fo.spectre(x, K.rnd(5240 + i), i));
    mk('foire_arche', 1400, 1000, x => Fo.arche(x, K.rnd(5250)));
    mk('foire_cadre', 360, 640, x => Fo.cadre(x, K.rnd(5260)));
    mk('foire_fissure', 300, 520, x => Fo.fissure(x, K.rnd(5261)));
    mk('foire_dent', 80, 100, x => Fo.dent(x, K.rnd(5270), 40, 50, 1));
    for (let m = 0; m < 4; m++) mk('foire_medaille_' + m, 110, 130, x => Fo.medaille(x, K.rnd(5280 + m), 55, 52, 1, m));
    mk('case_foire', 150, 150, x => Fo.caseFoire(x, K.rnd(5295)));
    return res;
  }, papier);
  const meta = (file, model, sprite) => { if (fs.existsSync(file + '.meta') || !fs.existsSync(model)) return; let m = fs.readFileSync(model, 'utf8'); const guid = crypto.randomBytes(16).toString('hex'); m = m.replace(/guid: [0-9a-f]{32}/, 'guid: ' + guid); if (sprite) m = m.replace(/second: .*_0/, 'second: ' + path.basename(file, '.png') + '_0'); fs.writeFileSync(file + '.meta', m); };
  let n = 0; for (const k in files) { const dec = k.startsWith('D:'), dir = dec ? outD : outU, file = path.join(dir, k.replace('D:', '') + (dec ? '.jpg' : '.png')); fs.writeFileSync(file, Buffer.from(files[k].split(',')[1], 'base64')); if (!dry) meta(file, dec ? path.join(outD, 'backrooms_piece.jpg.meta') : path.join(outU, 'cle_chambre.png.meta'), !dec); n++; }
  console.log(n, 'images'); await b.close();
})();
