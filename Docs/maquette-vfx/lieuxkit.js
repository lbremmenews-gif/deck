// Exporte les décors et les pièces des lieux pour Unity.  node lieuxkit.js <Resources/Decors> <Resources/Ui>
// Écrit aussi le .meta de chaque image nouvelle (décor = texture, pièce = sprite), copié sur un modèle du même dossier.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
(async () => {
  const outD = process.argv[2], outU = process.argv[3];
  const fonts = process.env.FONTS || path.resolve(__dirname, '../../Unity/Assets/_Project/Art/Fonts');
  const F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js', 'lieux.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paperFile = [path.resolve(__dirname, 'out/paper_0.png'), path.resolve(__dirname, 'outils/papier.png')].find(f => fs.existsSync(f));
  const paper = 'data:image/png;base64,' + fs.readFileSync(paperFile).toString('base64');
  const files = await p.evaluate(async (paper) => {
    const K = window.inkKit, L = window.lieux, res = {};
    const img = new Image(); img.src = paper; await img.decode();
    // mk : une pièce sur fond transparent ; crop : un morceau de l'écran 1920 x 1080 (x, y, w, h) ; full : l'écran entier sur le papier
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/png'); };
    const crop = (name, x0, y0, w, h, fn) => mk(name, w, h, x => { x.translate(-x0, -y0); fn(x); });
    const full = (name, fn) => mk('D:' + name, 1920, 1080, x => { x.drawImage(img, 0, 0, 1920, 1080); fn(x); });
    // --- le Carole Hotel
    full('hall_carole', x => L.hotelHall(x, { toys: 1 }));
    full('bazar_salem', x => L.bazar(x, { toys: 1 }));
    crop('hotel_enseigne_neon', 680, 50, 560, 150, x => L.hotelSign(x, 1502, 960, 96, 0.92));
    crop('hotel_reception', 920, 620, 880, 240, x => L.hotelDesk(x, { toys: 1 }));
    mk('plaque_laiton', 380, 96, x => L.plaque(x, 1520, 190, 48, 360, 76, null));
    mk('carton_note', 240, 56, x => K.shape(x, K.rnd(1522), [[10, 8], [230, 8], [230, 48], [10, 48]], K.CREAM, 3.5));
    mk('carton_aide', 1260, 170, x => L.sheet(x, 1661, 10, 10, 1250, 160, { jit: 4, lw: 3.5 }));
    // --- les jouets : ce qu'on clique pour le plaisir (Loïc, 9 déc. : « la sonnette fait cling et s'anime, trouve plein d'autres endroits »)
    // Chaque pièce est découpée à sa place d'écran : CombatScreen.Toys.cs la repose au même endroit et la fait bouger autour de son point d'attache.
    crop('jouet_sonnette', 1296, 620, 100, 62, x => L.bell(x, 1432, 1346, 670, 0.95));
    crop('jouet_portrait', 776, 192, 124, 180, x => L.portrait(x, 1414, 838, 300, 100, 124, 0.06));
    crop('jouet_plante', 826, 470, 160, 250, x => L.plant(x, 1415, 906, 710, 1.0));
    crop('jouet_salem', 1700, 72, 140, 224, x => L.salem(x, 1456, 1750, 190));
    mk('jouet_cle', 28, 38, x => L.key(x, K.rnd(1471), 14, 12, 0.62, L.BRASS));
    mk('jouet_cle_pale', 28, 38, x => L.key(x, K.rnd(1472), 14, 12, 0.62, '#c9bea2'));
    mk('jouet_halo', 300, 300, x => L.glow(x, 150, 150, 150, 0.9));
    // une tête qui se penche par la porte restée ouverte : une ombre et deux yeux
    mk('jouet_yeux', 40, 34, x => { const r = K.rnd(1473); K.blob(x, r, 21, 18, 15, 13, '#0c0a10', 2.5); K.almond(x, r, 14, 16, 5.5, 3.8, K.RED, 0, 1); K.almond(x, r, 27, 16, 5.5, 3.8, K.RED, 0, 1); });
    // --- la table de la grande carte
    mk('D:table_carte', 1920, 1080, x => L.tableCarte(x, img, { toys: 1 }));
    mk('jouet_flamme', 26, 44, x => L.flame(x, 1805, 0, 0));
    mk('jouet_punaise', 28, 28, x => L.pin(x, 1810, 13, 13));
    // --- le menu Échap
    mk('menu_carton', 760, 960, x => L.menuCarton(x, img));
    // --- le tribunal : la salle du petit-déjeuner
    full('salle_tribunal', x => L.salleTribunal(x, { toys: 1 }));
    mk('jouet_balancier', 40, 96, x => L.pendulum(x, 1903, 20, 16));
    mk('jouet_marteau', 200, 130, x => L.gavel(x, 1909, 0, 0));
    mk('jouet_tasse', 120, 100, x => L.cup(x, 1910, 0, 0));
    // --- les événements : le livre du Lecteur
    mk('D:livre_lecteur', 1920, 1080, x => { x.drawImage(img, 0, 0, 1920, 1080); L.livreLecteur(x, img, { toys: 1 }); });
    mk('jouet_carte_dos', 128, 178, x => L.cardBack(x, 1956, 4, 4));
    mk('jouet_plume', 150, 170, x => L.quill(x, 1957, 0, 0));
    // --- les événements où la table nomme l'un des siens : une seule grande page du même livre
    mk('D:page_vote', 1920, 1080, x => { x.drawImage(img, 0, 0, 1920, 1080); L.livreLecteur(x, img, { toys: 1, single: 1 }); });
    mk('jouet_sablier', 60, 96, x => L.sablier(x, 1959, 0, 0));
    mk('jouet_encrier', 80, 88, x => L.encrier(x, 1960, 0, 0));
    // --- les chambres des indices : Veillée, dépositions, épreuves
    ['veillee', 'depositions', 'epreuve'].forEach(k => full('chambre_' + k, x => L.chambre(x, k, { toys: 1 })));
    mk('jouet_reveil', 64, 72, x => L.alarm(x, 2010, 0, 0));
    mk('jouet_clapet', 96, 30, x => L.flap(x, 2011, 0, 0));
    mk('jouet_tampon', 56, 76, x => L.stamp(x, 2012, 0, 0));
    mk('jouet_bocal', 64, 92, x => L.jar(x, 2014, 0, 0));
    // --- le Bagage : la bagagerie, une valise ouverte par bagage, les étiquettes pendues
    full('bagagerie', x => L.bagagerie(x, { toys: 1 }));
    mk('valise_ouverte', 576, 560, x => L.valise(x, 2120));
    [0, 1, 2, 3].forEach(i => mk('jouet_etiquette_' + i, 44, 100, x => L.etiquette(x, 2110 + i, 0, 0, i)));
    // --- le Conseil
    full('salle_conseil', x => L.salleConseil(x, { toys: 1 }));
    mk('jouet_cloche', 70, 100, x => L.cloche(x, 2210, 0, 0));
    // --- le coffre et l'insigne
    full('mur_reliques', x => L.murReliques(x, { toys: 1 }));
    mk('jouet_piece', 64, 64, x => L.piece(x, 2310, 0, 0));
    return res;
  }, paper);
  const meta = (file, model, sprite) => { if (fs.existsSync(file + '.meta') || !fs.existsSync(model)) return; let m = fs.readFileSync(model, 'utf8'); const guid = crypto.randomBytes(16).toString('hex'); m = m.replace(/guid: [0-9a-f]{32}/, 'guid: ' + guid); if (sprite) m = m.replace(/second: .*_0/, 'second: ' + path.basename(file, '.png') + '_0'); fs.writeFileSync(file + '.meta', m); };
  let n = 0; for (const k in files) { const dec = k.startsWith('D:'), dir = dec ? outD : outU, file = path.join(dir, k.replace('D:', '') + '.png'); fs.writeFileSync(file, Buffer.from(files[k].split(',')[1], 'base64')); meta(file, dec ? path.join(outD, 'lavis_chien.png.meta') : path.join(outU, 'cle_chambre.png.meta'), !dec); n++; }
  console.log(n, 'images'); await b.close();
})();
