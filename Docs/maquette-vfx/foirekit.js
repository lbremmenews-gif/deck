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
  for (const f of ['cards.js', 'ui.js', 'lieux.js', 'peinture.js', 'foire.js', 'foire2.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const papier = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'outils/papier.png')).toString('base64');
  const files = await p.evaluate(async (papier) => {
    { const im = new Image(); im.src = papier; await im.decode(); window.foirePapier = im; }
    const K = window.inkKit, Fo = window.foire, res = {};
    // 24 décembre : les stands en pleine lumière (Loïc : pas de demi-pénombre dans les événements). Restent noirs ceux dont c'est le jeu.
    const P = window.peinture, lampe = P.lumiere, NOIRS = ['train', 'grandhuit', 'plateau', 'ascenseur']; let jour = 1;
    P.lumiere = (x, o) => lampe(x, Object.assign({}, o, { force: (o.force === undefined ? 0.6 : o.force) * jour, haut: (o.haut || 0) * jour, bas: (o.bas || 0) * jour }));
    const Li = window.lieux, bords = Li.vignette; Li.vignette = (c, a, ...q) => bords(c, a * jour, ...q);
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); jour = name.startsWith('D:') && !NOIRS.includes(name.slice(8)) ? 0.3 : 1; fn(x); res[name] = name.startsWith('D:') ? c.toDataURL('image/jpeg', 0.92) : c.toDataURL('image/png'); };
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

    // ---------------- les quinze stands du 20 décembre (foire2.js) ----------------
    const F2 = window.foire2, decs = {};
    const canv = (fn, id) => { jour = !id || NOIRS.includes(id) ? 1 : 0.3; const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; fn(c.getContext('2d')); return c; };
    Object.keys(F2.DECORS).forEach((id, i) => { res['D:foire_' + id] = canv(x => F2.DECORS[id](x, K.rnd(6000 + i * 7)), id).toDataURL('image/jpeg', 0.92); decs[id] = canv(x => F2.vitrine(x, id), id); });
    // les cinq premiers stands, vus derrière leur porte avec leurs pièces en place (yeux, queue, diablotins, spectre, reflets)
    const at = (x, dx, dy, fn, sc) => { x.save(); x.translate(dx, dy); if (sc) x.scale(sc, sc); fn(); x.restore(); };
    decs.tir = canv(x => { Fo.tir(x, K.rnd(5002)); Fo.TIR.eyes.forEach((e, i) => at(x, e[0] - 120, e[1] - 75, () => Fo.oeilCible(x, K.rnd(90 + i), i === 8 ? 'creve' : i % 3 === 1 ? 'ouvert' : 'ferme'))); }, 'tir');
    decs.queue = canv(x => { Fo.queue(x, K.rnd(5003)); const Q = Fo.QUEUE, pts = []; for (let i = 0; i <= 44; i++) { const t = i / 44; pts.push([Q.x0 + (Q.x1 - Q.x0) * t, Q.y + Math.sin(t * 9) * 120 * (0.4 + t * 0.6) + Math.sin(t * 23) * 30]); }
      K.line(x, K.rnd(1), pts, 46, K.INK, 0); K.line(x, K.rnd(1), pts, 34, '#7d1f24', 0); at(x, pts[0][0] - 96, pts[0][1] - 60, () => Fo.pointe(x, K.rnd(2))); }, 'queue');
    decs.tape = canv(x => { Fo.tape(x, K.rnd(5004)); const H = Fo.TAPE.holes; [[1, 0], [5, 1], [6, 0]].forEach(a => { const h = H[a[0]]; at(x, h[0] - 100 * h[2], h[1] - 200 * h[2], () => { a[1] === 1 ? Fo.taupeTrou(x, K.rnd(7), false) : Fo.diablotin(x, K.rnd(8 + a[0]), false); }, h[2]); at(x, h[0] - 170 * h[2], h[1] - 10 * h[2], () => Fo.trouDevant(x, K.rnd(9)), h[2]); }); }, 'tape');
    decs.train = canv(x => { Fo.train(x, K.rnd(5005)); at(x, 780, 260, () => Fo.spectre(x, K.rnd(5243), 3), 1.0); });
    decs.glaces = canv(x => { Fo.glaces(x, K.rnd(5006)); Fo.GLACES.mirrors.forEach((m, i) => { at(x, m[0], m[1], () => Fo.reflet(x, 'rat', false)); at(x, m[0] - 30, m[1] - 90, () => Fo.cadre(x, K.rnd(40 + i))); }); }, 'glaces');
    const NOMS = { tir: 'LE TIR AUX YEUX', queue: 'LA QUEUE DU DIABLE', tape: 'TAPE-DIABLOTINS', train: 'LE TRAIN FANTÔME', glaces: 'LE PALAIS DES GLACES', peche: 'LA PÊCHE AUX ÂMES', chamboule: 'LE CHAMBOULE-TÊTES', bonneteau: 'LE BONNETEAU', roue: 'LA ROUE DES SUPPLICES', marteau: 'LE MARTEAU', ascenseur: "L'ASCENSEUR", bougies: "L'ANNIVERSAIRE", escargots: 'LES ESCARGOTS', ballons: "LES BALLONS D'ANGES", plateau: 'LE ROOM-SERVICE', grandhuit: 'LE GRAND HUIT', cartes: 'LA DISEUSE', erreurs: 'LA CHAMBRE 145', cornes: 'LE LANCER DE CORNES', pince: 'LA PINCE' };
    const FOCUS = { roue: 960, marteau: 1040, escargots: 900, pince: 960 };
    Object.keys(NOMS).forEach((id, i) => mk('foire_porte_' + id, Fo.PORTES.w, Fo.PORTES.h, x => Fo.porteVide(x, 5600 + i * 3, NOMS[id], decs[id], FOCUS[id])));
    mk('foire_ame', 140, 110, x => F2.ame(x, K.rnd(6201), false)); mk('foire_ame_or', 140, 110, x => F2.ame(x, K.rnd(6202), true));
    mk('foire_main_eau', 200, 260, x => F2.mainEau(x, K.rnd(6203))); mk('foire_hamecon', 60, 90, x => F2.hamecon(x, K.rnd(6204))); mk('foire_canne', 120, 760, x => F2.canne(x, K.rnd(6205)));
    mk('foire_tete', 112, 130, x => F2.tete(x, K.rnd(6206))); mk('foire_boule', 80, 80, x => F2.boule(x, K.rnd(6207)));
    mk('foire_gobelet', 220, 200, x => F2.gobelet(x, K.rnd(6208))); mk('foire_dent_or', 80, 100, x => F2.dentOr(x, K.rnd(6209))); mk('foire_main_diable', 260, 220, x => F2.mainDiable(x, K.rnd(6210)));
    mk('foire_roue', 820, 820, x => F2.roue(x, K.rnd(6211))); mk('foire_roue_fleche', 120, 160, x => F2.roueFleche(x, K.rnd(6212)));
    mk('foire_palet', 110, 70, x => F2.palet(x, K.rnd(6213))); mk('foire_aiguille', 40, 214, x => F2.aiguille(x, K.rnd(6214)));
    mk('foire_bouton', 120, 120, x => F2.bouton(x, K.rnd(6215), false)); mk('foire_bouton_on', 120, 120, x => F2.bouton(x, K.rnd(6216), true));
    mk('foire_bougie', 60, 220, x => F2.bougie(x, K.rnd(6217))); mk('foire_flamme', 60, 90, x => F2.flamme(x, K.rnd(6218))); mk('foire_souffle', 160, 120, x => F2.souffle(x, K.rnd(6219)));
    const COQ = { rat: '#8a8290', crapaud: '#6f9a5a', hibou: '#d9a531', serpent: '#3f7f8a', poisson: '#5b8fc9', chien: '#c27a3a' };
    Fo.HEROS.forEach((h, i) => mk('foire_escargot_' + h, 280, 200, x => F2.escargot(x, K.rnd(6220 + i), COQ[h], false)));
    mk('foire_escargot_diable', 280, 200, x => F2.escargot(x, K.rnd(6230), K.RED, true));
    ['#e8dcc0', '#c97a8a', '#8ab0c9', '#a9c98a'].forEach((col, i) => mk('foire_ballon_' + i, 160, 260, x => F2.ballon(x, K.rnd(6240 + i), col, false)));
    mk('foire_ballon_or', 160, 260, x => F2.ballon(x, K.rnd(6245), null, true)); mk('foire_flechette', 60, 180, x => F2.flechette(x, K.rnd(6246)));
    mk('foire_plateau', 380, 80, x => F2.plateauPiece(x, K.rnd(6247))); mk('foire_verre', 70, 120, x => F2.verre(x, K.rnd(6248)));
    mk('foire_main_ange', 420, 520, x => F2.mainAnge(x, K.rnd(6249)));
    mk('foire_carte_dos', 140, 215, x => F2.carteDos(x, K.rnd(6250))); for (let k = 0; k < 6; k++) mk('foire_carte_' + k, 140, 215, x => F2.carteFace(x, K.rnd(6251 + k), k));
    mk('foire_erreurs_a', 900, 620, x => F2.chambre(x, K.rnd(6260), false)); mk('foire_erreurs_b', 900, 620, x => F2.chambre(x, K.rnd(6260), true)); mk('foire_rond', 120, 120, x => F2.rond(x, K.rnd(6261)));
    mk('foire_cerceau', 200, 80, x => F2.cerceau(x, K.rnd(6262)));
    mk('foire_pince_ouverte', 220, 260, x => F2.pinceTete(x, K.rnd(6263), false)); mk('foire_pince_fermee', 220, 260, x => F2.pinceTete(x, K.rnd(6264), true));
    for (let k = 0; k < 5; k++) mk('foire_lot_' + k, 180, 180, x => F2.lot(x, K.rnd(6270 + k), k));
    mk('case_foire', 150, 150, x => Fo.caseFoire(x, K.rnd(5295)));
    return res;
  }, papier);
  const meta = (file, model, sprite) => { if (fs.existsSync(file + '.meta') || !fs.existsSync(model)) return; let m = fs.readFileSync(model, 'utf8'); const guid = crypto.randomBytes(16).toString('hex'); m = m.replace(/guid: [0-9a-f]{32}/, 'guid: ' + guid); if (sprite) m = m.replace(/second: .*_0/, 'second: ' + path.basename(file, '.png') + '_0'); fs.writeFileSync(file + '.meta', m); };
  let n = 0; for (const k in files) { const dec = k.startsWith('D:'), dir = dec ? outD : outU, file = path.join(dir, k.replace('D:', '') + (dec ? '.jpg' : '.png')); fs.writeFileSync(file, Buffer.from(files[k].split(',')[1], 'base64')); if (!dry) meta(file, dec ? path.join(outD, 'backrooms_piece.jpg.meta') : path.join(outU, 'cle_chambre.png.meta'), !dec); n++; }
  console.log(n, 'images'); await b.close();
})();
