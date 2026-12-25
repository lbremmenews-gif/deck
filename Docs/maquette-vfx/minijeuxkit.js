// Exporte les images des événements en mini-jeux pour Unity.  node minijeuxkit.js <Resources/Decors> <Resources/Ui>
// Sans dossiers : une planche de contrôle dans out/minijeux. Dessins : minijeux.js. Écrans : CombatScreen.Live*.cs.
// Écrit aussi le .meta de chaque image nouvelle (décor = texture, pièce = sprite), copié sur un modèle du même dossier, comme foirekit.js.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
(async () => {
  let outD = process.argv[2], outU = process.argv[3]; const dry = !outD;
  if (dry) { outD = outU = path.resolve(__dirname, 'out/minijeux'); fs.mkdirSync(outD, { recursive: true }); }
  const fonts = process.env.FONTS || path.resolve(__dirname, '../../Unity/Assets/_Project/Art/Fonts');
  const F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error') console.log('ERR', m.text()); });
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js', 'lieux.js', 'peinture.js', 'foire.js', 'minijeux.js', 'minijeux2.js', 'minijeux3.js', 'minijeux4.js', 'minijeux5.js', 'signes.js', 'minijeux6.js', 'minijeux7.js', 'minijeux8.js', 'minijeux9.js', 'minijeux10.js', 'minijeux11.js', 'minijeux12.js', 'tricycle3d.js', 'minijeux13.js', 'minijeux14.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const papier = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'outils/papier.png')).toString('base64');
  // les pattes des héros (foire_patte_*) : à la séance, elles sortent de l'ombre, le bras s'efface
  const pattes = {}; for (const h of ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien']) pattes[h] = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, '../../Unity/Assets/_Project/Resources/Ui/foire_patte_' + h + '.png')).toString('base64');
  // ONLY=cassette : seulement les images dont le nom contient ce mot (plus rapide pendant qu'on dessine)
  // les cartes des héros : dans la Chambre Rouge, leurs doubles s'assoient
  const heros = {}; for (const h in pattes) heros[h] = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, '../../Unity/Assets/_Project/Art/Placeholders/carte_' + h + '.png')).toString('base64');
  // les médaillons ronds : au Casse-Tête, la grille les coupe en neuf
  const ronds = {}; for (const h in pattes) ronds[h] = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, '../../Unity/Assets/_Project/Resources/Ui/lien_rond_' + h + '.png')).toString('base64');
  const files = await p.evaluate(async ([papier, pattes, heros, ronds, only]) => {
    { const im = new Image(); im.src = papier; await im.decode(); window.foirePapier = im; window.peinture.setPapier(im); }
    const K = window.inkKit, M = window.minijeux, res = {};
    const mk = (name, w, h, fn) => { if (only && !name.includes(only)) return; const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[name] = name.startsWith('D:') ? c.toDataURL('image/jpeg', 0.92) : c.toDataURL('image/png'); };
    // la Planche Ouija
    mk('D:mini_ouija', 1920, 1080, x => M.ouija(x, K.rnd(7001)));
    mk('mini_ouija_goutte', 260, 300, x => M.goutte(x, K.rnd(7010)));
    mk('mini_ouija_planche', 560, 260, x => { x.scale(0.36, 0.36); x.translate(-182, -272); M.planche(x, K.rnd(7011), true); });
    mk('mini_ouija_bougie_0', 120, 240, x => M.bougie(x, K.rnd(7012), false)); mk('mini_ouija_bougie_1', 120, 240, x => M.bougie(x, K.rnd(7012), true));
    for (let k = 0; k < 3; k++) mk('mini_flamme_' + k, 160, 200, x => M.flamme(x, K.rnd(7013), k));
    for (const h in pattes) { const im = new Image(); im.src = pattes[h]; await im.decode(); mk('mini_ouija_patte_' + h, 320, 420, x => { x.drawImage(im, 0, 0); const g = x.createLinearGradient(0, 190, 0, 410); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,1)'); x.globalCompositeOperation = 'destination-out'; x.fillStyle = g; x.fillRect(0, 0, 320, 420); }); }
    // la Statue
    mk('D:mini_statue', 1920, 1080, x => M.statue(x, K.rnd(7002)));
    for (let k = 0; k < 3; k++) mk('mini_statue_' + k, 760, 960, x => { M.ange(x, K.rnd(7020 + k), k); window.peinture.matiere(x, { atop: true, pigment: 0.5, grain: 0.5 }); });
    mk('mini_statue_main', 300, 300, x => M.mainPierre(x, K.rnd(7024)));
    mk('mini_statue_oeil', 360, 200, x => M.oeilJauge(x, K.rnd(7025)));
    // la Garde de Nuit
    mk('D:mini_garde', 1920, 1080, x => M.garde(x, K.rnd(7003)));
    for (let k = 0; k < 4; k++) mk('D:mini_garde_cam_' + k, 900, 556, x => M.camera(x, K.rnd(7030 + k), k));
    mk('mini_garde_lignes', 900, 556, x => M.lignes(x, K.rnd(7034)));
    for (let k = 0; k < 3; k++) mk('mini_garde_masque_' + k, 420, 560, x => M.mascotte(x, K.rnd(7040 + k), k));
    mk('mini_garde_porte', 320, 700, x => M.porte(x, K.rnd(7044)));
    mk('mini_garde_bouton_0', 160, 110, x => M.bouton(x, K.rnd(7045), false)); mk('mini_garde_bouton_1', 160, 110, x => M.bouton(x, K.rnd(7045), true));
    // la bulle de celui qui crie
    mk('mini_bulle', 440, 110, x => M.bulle(x, K.rnd(7050), 440));
    // la Cassette Maudite
    mk('D:mini_cassette', 1920, 1080, x => M.cassette(x, K.rnd(8001)));
    for (let k = 0; k < 8; k++) { mk('D:mini_cassette_fond_' + k, 900, 556, x => M.bande(x, K.rnd(8010 + k), k)); mk('mini_cassette_motif_' + k, 240, 300, x => M.motif(x, K.rnd(8020 + k), k)); }
    mk('D:mini_cassette_neige', 450, 278, x => M.neige(x));
    mk('mini_cassette_bande', 464, 296, x => M.k7(x, K.rnd(8030)));
    mk('mini_cassette_telephone', 680, 600, x => M.telephone(x, K.rnd(8031), false)); mk('mini_cassette_telephone_1', 680, 600, x => M.telephone(x, K.rnd(8031), true));
    // l'Effet Mandela : neuf choses, deux états, au double de leur taille
    mk('D:mini_mandela', 1920, 1080, x => M.mandela(x, K.rnd(8002)));
    ['portrait', 'porte', 'horloge', 'chat', 'lampe', 'vase', 'fenetre', 'livres', 'bocal'].forEach((n, k) => { for (let s = 0; s < 2; s++) mk('mini_mandela_' + n + '_' + s, M.MANDELA[k][2] * 1.5, M.MANDELA[k][3] * 1.5, x => { x.scale(1.5, 1.5); M.chose(x, K.rnd(8040 + k), k, s); }); });
    mk('mini_mandela_fauteuil', 270, 330, x => M.fauteuil(x, K.rnd(8055), 560 - M.FAUTEUIL[0], 940 - M.FAUTEUIL[1], 1));
    // Zone 51
    mk('D:mini_zone51', 1920, 1080, x => M.zone51(x, K.rnd(8003)));
    for (let k = 0; k < 3; k++) mk('mini_zone51_jambes_' + k, 240, 120, x => M.jambes(x, K.rnd(8060 + k), k));
    mk('mini_zone51_cactus', 300, 380, x => M.cactus(x, K.rnd(8063)));
    mk('mini_zone51_jumelles_0', 560, 320, x => M.jumelles(x, K.rnd(8064), 0)); mk('mini_zone51_jumelles_1', 560, 320, x => M.jumelles(x, K.rnd(8064), 1));
    mk('mini_zone51_lumiere', 480, 270, x => M.lumiereZone(x)); mk('mini_zone51_iris', 80, 80, x => M.iris(x, K.rnd(8067)));
    mk('mini_zone51_projecteur', 300, 260, x => M.projecteur(x, K.rnd(8065), 1)); mk('mini_zone51_projecteur_0', 300, 260, x => M.projecteur(x, K.rnd(8065), 0)); mk('mini_zone51_hangar', 420, 320, x => M.hangar(x, K.rnd(8066)));
    // la Radio des Nombres
    mk('D:mini_radio', 1920, 1080, x => M.radio(x, K.rnd(9001)));
    for (let k = 0; k < 2; k++) { mk('mini_radio_oeil_' + k, 140, 140, x => M.oeilMagique(x, K.rnd(9031), k)); mk('mini_radio_alarme_' + k, 160, 170, x => M.alarme(x, K.rnd(9032), k)); }
    mk('mini_radio_poupee', 300, 400, x => M.poupee(x, K.rnd(9033))); mk('mini_radio_touche', 260, 220, x => M.touche(x, K.rnd(9034))); mk('mini_radio_gant', 200, 260, x => M.gant(x, K.rnd(9035))); mk('mini_radio_porte_1', 460, 420, x => M.porteOuverte(x, K.rnd(9036))); mk('D:mini_radio_ouverte', 688, 834, x => { x.translate(-6, -8); M.porteBunker(x, K.rnd(9037)); });
    // le Direct du Pape Reptilien : la régie, l'antenne en deux poses, quatre caméras et leurs quatre images
    mk('D:mini_pape', 1920, 1080, x => M.regie(x, K.rnd(9002)));
    for (let k = 0; k < 2; k++) mk('D:mini_pape_antenne_' + k, 900, 556, x => M.balcon(x, K.rnd(9040), k));
    for (let cam = 0; cam < 4; cam++) for (let e = 0; e < 4; e++) mk('D:mini_pape_cam_' + cam + e, 900, 556, x => M.gros(x, K.rnd(9050 + cam), cam, e));
    for (let k = 0; k < 2; k++) { mk('mini_pape_bouton_' + k, 320, 260, x => M.bouton2(x, K.rnd(9061), k)); mk('mini_pape_ampoule_' + k, 120, 160, x => M.ampoule(x, K.rnd(9062), k)); mk('mini_pape_voyant_' + k, 100, 100, x => M.voyant(x, K.rnd(9063), k)); mk('mini_pape_oeil_' + k, 460, 340, x => M.petitPoste(x, K.rnd(9064), k)); }
    mk('mini_pape_chaise', 340, 340, x => M.chaise(x, K.rnd(9065)));
    // la Chambre Rouge : la pièce, ce qu'il y a derrière le rideau, les huit choses, les doubles
    mk('D:mini_chambre', 1920, 1080, x => M.chambre(x, K.rnd(9101))); mk('D:mini_chambre_foret', 760, 976, x => M.foret(x, K.rnd(9102))); mk('mini_chambre_pan', 400, 1000, x => M.pan(x, K.rnd(9103))); mk('mini_chambre_carton', 1040, 380, x => M.carton(x, K.rnd(9104))); mk('mini_chambre_fauteuil', 300, 300, x => M.fauteuilSeul(x, K.rnd(9105))); mk('mini_rond', 240, 240, x => M.rond(x, K.rnd(9106)));
    M.CHOSES.forEach((n, k) => mk('mini_chambre_' + n, 300, 300, x => M.choseRouge(x, K.rnd(9110 + k), k)));
    for (const h in heros) { const im = new Image(); im.src = heros[h]; await im.decode(); mk('mini_chambre_double_' + h, 360, 540, x => M.double(x, K.rnd(9120), im, h)); }
    // Aux Frontières du Champ : le champ, dix cachettes à part, quatre formes, six photos
    mk('D:mini_champ', 1920, 1080, x => M.champ(x, K.rnd(9201))); M.CACHES.forEach((f, k) => mk('mini_champ_' + M.CHAMP.noms[k], M.CHAMP.places[k][2], M.CHAMP.places[k][3], x => f(x, K.rnd(9210 + k))));
    for (let k = 1; k < 5; k++) mk('mini_champ_forme_' + k, 300, 420, x => M.forme(x, K.rnd(9230 + k), k)); for (let k = 0; k < 6; k++) mk('mini_champ_photo_' + k, 176, 200, x => M.photo(x, K.rnd(9240 + k), k));
    mk('mini_champ_pince', 36, 60, x => M.pince(x, K.rnd(9250))); mk('mini_champ_traces', 320, 150, x => M.traces(x, K.rnd(9251))); mk('mini_champ_viseur', 320, 240, x => M.viseur(x, K.rnd(9252))); mk('mini_champ_appareil', 150, 120, x => M.appareil(x, K.rnd(9253))); mk('mini_champ_temoin', 150, 120, x => M.temoin(x, K.rnd(9254))); mk('mini_champ_rayon', 300, 930, x => M.rayon(x)); mk('mini_lueur', 256, 256, x => M.lueur(x));
    // la Porte des Étables : le décor, la porte en morceaux, les signes (blancs, le jeu les teinte), la tablette, les trois fins
    mk('D:mini_etables', 1920, 1080, x => M.etables(x, K.rnd(9301))); mk('mini_etables_cadre', 960, 960, x => M.cadre(x, K.rnd(9302))); mk('mini_etables_anneau', 824, 824, x => M.anneau(x, K.rnd(9303))); mk('mini_etables_eau', 540, 540, x => M.eau(x, K.rnd(9304))); mk('mini_etables_onde', 540, 540, x => M.onde(x, K.rnd(9305)));
    mk('mini_etables_socle', 620, 170, x => M.socle(x, K.rnd(9306))); for (let k = 0; k < 2; k++) { mk('mini_etables_chevron_' + k, 110, 96, x => M.chevron(x, K.rnd(9307), k)); mk('mini_etables_machoire_' + k, 210, 140, x => M.machoire(x, K.rnd(9308), k)); }
    for (let k = 0; k <= 40; k++) mk('mini_etables_signe_' + k, 160, 160, x => M.signe(x, K.rnd(9320 + k), k, 160, '#ffffff', 11)); mk('mini_etables_case', 132, 132, x => M.caseCraie(x, K.rnd(9309)));
    mk('mini_etables_tablette', 330, 400, x => M.tablette(x, K.rnd(9310), false)); mk('mini_etables_tablette_dos', 330, 400, x => M.tablette(x, K.rnd(9311), true)); mk('mini_etables_vague', 900, 900, x => M.vague(x, K.rnd(9312)));
    mk('mini_etables_etable', 540, 540, x => M.etable(x, K.rnd(9313))); mk('mini_etables_lessive', 540, 540, x => M.lessive(x, K.rnd(9314))); mk('mini_etables_joint', 540, 540, x => M.joint(x, K.rnd(9315))); mk('mini_etables_hublot', 540, 540, x => { M.lessive(x, K.rnd(9314)); M.joint(x, K.rnd(9315)); });
    [['iris', 0], ['iris_1', 0.33], ['iris_2', 0.66]].forEach(q => mk('mini_etables_' + q[0], 540, 540, x => M.irisPorte(x, K.rnd(9316), q[1]))); mk('mini_etables_bosse', 300, 300, x => M.tole(x, K.rnd(9317))); for (const h in heros) mk('mini_etables_bosse_' + h, 190, 190, x => M.bosse(x, K.rnd(9318), h));
    // le Machin : la station, la fenêtre et ce qu'on y voit, le bloc de glace en deux couches, la table, les dix-huit objets
    mk('D:mini_machin', 1920, 1080, x => M.machin(x, K.rnd(9401))); mk('D:mini_machin_dehors', 712, 480, x => { M.dehors(x, K.rnd(9402), 0, 0, 712, 480, true); }); mk('mini_machin_fenetre', 752, 528, x => M.cadreFenetre(x, K.rnd(9403))); mk('mini_machin_bonhomme', 240, 340, x => M.bonhomme(x, K.rnd(9404)));
    mk('mini_machin_bloc', 470, 440, x => M.blocFond(x, K.rnd(9405))); mk('mini_machin_glace', 470, 440, x => M.blocDevant(x, K.rnd(9406))); mk('mini_machin_cube', 320, 320, x => M.cube(x, K.rnd(9405), false)); mk('mini_machin_cube_glace', 320, 320, x => M.cube(x, K.rnd(9406), true));
    mk('mini_machin_pince', 190, 170, x => M.pinceGlace(x, K.rnd(9407))); mk('mini_machin_chaine', 40, 480, x => M.chaine(x, K.rnd(9408))); mk('mini_machin_etiquette', 500, 84, x => M.etiquette(x, K.rnd(9409)));
    mk('mini_machin_coupelle', 280, 150, x => M.coupelle(x, K.rnd(9410), true)); mk('mini_machin_coupelle_vide', 280, 150, x => M.coupelle(x, K.rnd(9410), false)); mk('mini_machin_aiguille', 120, 340, x => M.aiguille(x, K.rnd(9411))); mk('mini_machin_vapeur', 220, 220, x => M.vapeur(x, K.rnd(9412)));
    for (let k = 0; k < 3; k++) { mk('mini_machin_sang' + (k === 2 ? '' : '_' + k), 300, 300, x => M.sang(x, K.rnd(9413), k)); mk('mini_machin_yeux_' + k, 300, 160, x => M.yeuxNoirs(x, K.rnd(9416 + k), k)); }
    mk('mini_machin_bocal', 150, 190, x => M.bocal(x, K.rnd(9420), false)); mk('mini_machin_bocal_plein', 150, 190, x => M.bocal(x, K.rnd(9420), true)); mk('mini_machin_fiche', 510, 490, x => M.ficheMachin(x, K.rnd(9421))); mk('mini_machin_coche', 70, 60, x => M.coche(x, K.rnd(9422))); mk('mini_machin_papier', 440, 56, x => M.papierDit(x, K.rnd(9423)));
    for (let k = 0; k < 18; k++) mk('mini_machin_objet_' + k, 300, 300, x => M.objetGele(x, K.rnd(9430 + k), k));
    // Seau
    mk('D:mini_seau', 1920, 1080, x => M.salleDeBain(x, K.rnd(9501))); mk('mini_seau_robinet', 160, 80, x => { M.robinetBain(x, K.rnd(9578), 880, 520); window.peinture.matiere(x, { atop: true, pigment: 0.38, grain: 0.5, ox: 880, oy: 520 }); }); mk('mini_seau_bord', 1088, 90, x => { M.bordBain(x, K.rnd(9501)); window.peinture.matiere(x, { atop: true, pigment: 0.38, grain: 0.5, ox: 416, oy: 900 }); });
    for (let k = 0; k < 16; k++) mk('mini_seau_objet_' + k, M.TAILLES_SEAU[k][0], M.TAILLES_SEAU[k][1], x => M.objetBain(x, K.rnd(9510 + k), k));
    for (let k = 0; k < 12; k++) { mk('mini_seau_cle_' + k, 178, 88, x => M.cleSeau(x, K.rnd(9530 + k), k)); mk('mini_seau_forme_' + k, 80, 80, x => M.gravure(x, K.rnd(9550 + k), k)); }
    mk('mini_seau_serrure', 80, 80, x => M.serrureInconnue(x, K.rnd(9562))); mk('mini_seau_noeud', 70, 60, x => M.noeudSeau(x, K.rnd(9563))); mk('mini_seau_verrou', 74, 30, x => M.verrouSeau(x, K.rnd(9577))); mk('mini_seau_anse', 170, 120, x => M.anse(x, K.rnd(9564))); mk('mini_seau_coulee', 260, 440, x => M.coulee(x, K.rnd(9565))); mk('mini_seau_chaine', 260, 60, x => M.maillons(x, K.rnd(9566)));
    for (let k = 0; k < 2; k++) { mk('mini_seau_seau_' + k, 200, 190, x => M.seau(x, K.rnd(9567 + k), k)); mk('mini_seau_cadenas_' + k, 140, 180, x => M.cadenas(x, K.rnd(9569 + k), k === 1)); mk('mini_seau_petit_' + k, 44, 54, x => M.cadenasPetit(x, K.rnd(9571 + k), k === 1)); mk('mini_seau_porte_' + k, 176, 350, x => { M.porteSeau(x, K.rnd(9573 + k), k === 1); window.peinture.matiere(x, { atop: true, pigment: 0.4, grain: 0.5 }); }); }
    for (let k = 0; k < 3; k++) mk('mini_seau_plume_' + k, 70, 110, x => M.plumeSeau(x, K.rnd(9575 + k), k)); for (let k = 0; k < 4; k++) mk('mini_seau_marionnette_' + k, 270, 220, x => M.marionnette(x, K.rnd(9580 + k), k));
    for (const h in heros) { const im = new Image(); im.src = heros[h]; await im.decode(); mk('mini_seau_heros_' + h, 240, 340, x => M.herosEnchaine(x, K.rnd(9590), im, h, false)); mk('mini_seau_plumes_' + h, 280, 400, x => M.herosEnchaine(x, K.rnd(9590), im, h, true)); }
    // Le Passager en Trop
    mk('D:mini_passager', 1920, 1080, x => M.vaisseauPassager(x, K.rnd(9701)));
    [[190, 200, 8, 18], [270, 170, 14, 22], [220, 210, 12, 8], [140, 260, 8, 0], [270, 170, 14, 22]].forEach((q, k) => mk('mini_passager_salem_' + k, q[0], q[1], x => { x.translate(q[2], q[3]); M.salemPassager(x, K.rnd(9710 + k), k); })); for (let k = 0; k < 2; k++) mk('mini_passager_panier_' + k, 160, 120, x => M.panierSalem(x, K.rnd(9715), k === 1));
    [[210, 224, 4, 6], [190, 160, 16, 4], [190, 160, 16, 4], [216, 214, 4, 14]].forEach((q, k) => mk('mini_passager_chose_' + k, q[0], q[1], x => { x.translate(q[2], q[3]); M.chosePassager(x, K.rnd(9720 + (k === 2 ? 1 : k)), k); }));
    mk('mini_passager_oeuf', 170, 204, x => M.oeufPassager(x, K.rnd(9725))); mk('mini_passager_navette', 280, 270, x => { x.save(); x.translate(5, 10); M.navette(x, K.rnd(9730)); x.restore(); window.peinture.matiere(x, { atop: true, pigment: 0.4, grain: 0.5 }); }); for (let k = 0; k < 2; k++) mk('mini_passager_flamme_' + k, 156, 76, x => { x.translate(4, 3); M.flammeNavette(x, K.rnd(9731), k); });
    mk('mini_passager_bocal', 200, 210, x => M.bocalPassager(x, K.rnd(9732))); mk('mini_passager_tache', 160, 160, x => M.tachePassager(x, K.rnd(9733))); mk('mini_passager_balai', 260, 16, x => M.balaiPassager(x)); mk('mini_passager_fleche', 120, 130, x => M.flechePassager(x, K.rnd(9734)));
    mk('mini_passager_anneau', 150, 150, x => M.anneauPassager(x)); mk('mini_passager_onde', 160, 160, x => M.ondePassager(x)); mk('mini_passager_ombre', 120, 52, x => M.ombrePassager(x)); mk('mini_passager_yeux', 64, 34, x => M.yeuxPassager(x, K.rnd(9735)));
    // le Casse-Tête : la salle est en blanc cassé, l'écran la teinte ; elle est plus grande que l'écran, pour pouvoir rouler
    mk('D:mini_cube', 1920, 1080, x => M.entreCube(x, K.rnd(9801))); mk('D:mini_cube_salle', M.CUBE.COTE, M.CUBE.COTE, x => M.salleCube(x, K.rnd(9802))); mk('D:mini_cube_dehors', 1920, 1080, x => M.dehorsCube(x, K.rnd(9803)));
    for (let k = 0; k < 3; k++) { mk('mini_cube_porte_' + k, 240, 240, x => M.porteCube(x, K.rnd(9810 + k), k)); mk('mini_cube_trappe_' + k, 520, 270, x => M.trappeCube(x, K.rnd(9813 + k), k)); mk('mini_cube_piege_' + k, 200, 200, x => M.piegeCube(x, K.rnd(9820 + k), k)); }
    for (let k = 0; k < 4; k++) mk('mini_cube_oeil_' + k, 140, 110, x => M.oeilCube(x, K.rnd(9825 + k), k)); for (let k = 0; k < 2; k++) { mk('mini_cube_forme_' + k, 150, 150, x => M.formeCube(x, K.rnd(9830 + k), k)); mk('mini_cube_case_' + k, 72, 72, x => M.caseCube(x, K.rnd(9835 + k), k === 1)); mk('mini_cube_jouet_' + k, 1000, 640, x => { M.jouetCube(x, K.rnd(9840), k === 1); window.peinture.matiere(x, { atop: true, pigment: 0.26, grain: 0.42 }); }); }
    for (const h in ronds) { const im = new Image(); im.src = ronds[h]; await im.decode(); mk('mini_cube_morceaux_' + h, 150, 150, x => M.morceauxCube(x, K.rnd(9845), im)); }
    mk('mini_cube_botte', 190, 190, x => M.botteCube(x, K.rnd(9850))); mk('mini_cube_miettes', 160, 110, x => M.miettesCube(x, K.rnd(9851))); mk('mini_cube_croix', 170, 170, x => M.croixCube(x, K.rnd(9852))); mk('mini_cube_planches', 260, 210, x => M.planchesCube(x, K.rnd(9853))); mk('mini_cube_plaque', 104, 42, x => M.plaqueCube(x, K.rnd(9854))); mk('mini_cube_plan', 260, 240, x => M.planCube(x, K.rnd(9855)));
    // Au Coin du Bois : chaque chose que la caméra peut filmer a son double, « _n » : la nuit verte du viseur
    const nuit = (name, w, h, fn, gain) => { mk(name, w, h, fn); mk(name + '_n', w, h, x => { fn(x); M.nuitVerte(x.canvas, gain); }); }, grain = x => window.peinture.matiere(x, { atop: true, pigment: 0.34, grain: 0.5 });
    nuit('D:mini_bois', 1920, 1080, x => M.clairiereBois(x, K.rnd(10001)), 1.5); mk('D:mini_bois_derriere', 1920, 1080, x => M.derriereBois(x, K.rnd(10002))); mk('D:mini_bois_ecorce', 1920, 1080, x => M.ecorceBois(x, K.rnd(10003))); mk('D:mini_bois_fin', 1920, 1080, x => M.finBois(x, K.rnd(10004)));
    for (let k = 0; k < 6; k++) nuit('mini_bois_maitresse_' + k, 640, 820, x => { x.save(); x.translate(0, 120); M.maitresseBois(x, K.rnd(10010 + k), k); x.restore(); grain(x); }, 1.35);
    for (let k = 0; k < 3; k++) { nuit('mini_bois_arbre_' + k, 360, 800, x => { M.arbreBois(x, K.rnd(10020 + k), k); grain(x); }, 1.5); nuit('mini_bois_feu_' + k, 260, 280, x => M.feuBois(x, K.rnd(10024), k), 1.3); } for (let k = 0; k < 2; k++) { mk('mini_bois_fumee_' + k, 260, 520, x => M.fumeeBois(x, K.rnd(10028 + k), k)); mk('mini_bois_tournis_' + k, 60, 60, x => M.tournisBois(x, K.rnd(10030 + k), k)); mk('mini_bois_camera_' + k, 190, 150, x => M.cameraBois(x, K.rnd(10032), k)); }
    nuit('mini_bois_sac', 240, 334, x => { M.sacBois(x, K.rnd(10034), false); grain(x); }, 1); nuit('mini_bois_sac_dos', 240, 334, x => { M.sacBois(x, K.rnd(10035), true); grain(x); }, 1); nuit('mini_bois_bonnet', 270, 210, x => { x.translate(135, 186); M.bonnetBois(x, K.rnd(10036)); }, 1); nuit('mini_bois_pierres', 380, 110, x => { M.pierresBois(x, K.rnd(10037)); grain(x); }, 1.2);
    mk('mini_bois_cadre', 640, 500, x => M.cadreBois(x, K.rnd(10040))); mk('mini_bois_lampe', 380, 300, x => M.lampeBois(x)); mk('mini_bois_compteur', 620, 128, x => M.cassetteBois(x, K.rnd(10041))); mk('mini_bois_bobine', 72, 72, x => M.bobineBois(x, K.rnd(10042))); mk('mini_bois_cassette', 240, 164, x => M.petiteBois(x, K.rnd(10043))); mk('mini_bois_crac', 520, 210, x => M.cracBois(x, K.rnd(10044))); mk('mini_bois_doigts', 430, 760, x => M.doigtsBois(x, K.rnd(10045)));
    mk('mini_bois_champignon', 240, 262, x => M.champignonBois(x, K.rnd(10046))); mk('mini_bois_dos', 560, 420, x => { x.translate(476, 284); x.rotate(0.1); x.scale(0.62, 0.62); x.translate(-320, -290); M.maitresseBois(x, K.rnd(10012), 2); }); mk('mini_bois_regle', 200, 180, x => M.regleBois(x, K.rnd(10047), 44, 146, -0.72, 158)); mk('mini_bois_punie', 420, 540, x => { x.save(); x.scale(0.66, 0.66); x.translate(0, 116); M.maitresseBois(x, K.rnd(10015), 5); x.restore(); grain(x); });
    for (const h in heros) { const im = new Image(); im.src = heros[h]; await im.decode(); mk('D:mini_bois_nez_' + h, 560, 420, x => M.nezBois(x, K.rnd(10050), im, h)); }
    // La Chaîne Fantôme : le salon, la vitre et sa neige, ce qui s'y cache (découpé dans la même neige), les images des chaînes retrouvées
    mk('D:mini_chaine', 1920, 1080, x => M.salonChaine(x, K.rnd(11001), false)); mk('D:mini_chaine_vide', 1920, 1080, x => M.salonChaine(x, K.rnd(11001), true)); mk('D:mini_chaine_neige', 1100, 700, x => M.neigeChaine(x)); for (let k = 0; k < 6; k++) mk('D:mini_chaine_image_' + k, 1100, 700, x => M.imageChaine(x, K.rnd(11010 + k), k));
    mk('mini_chaine_cadre', 1180, 780, x => M.cadreChaine(x, K.rnd(11002))); mk('mini_chaine_calme', 256, 256, x => M.calmeChaine(x)); mk('mini_chaine_anneau', 280, 280, x => M.anneauChaine(x, K.rnd(11003))); mk('mini_chaine_pupille', 32, 32, x => M.pupilleChaine(x, K.rnd(11004)));
    for (let k = 0; k < 2; k++) { mk('mini_chaine_forme_' + k, 200, 236, x => M.formeChaine(x, k)); mk('mini_chaine_contour_' + k, 200, 236, x => M.contourChaine(x, K.rnd(11020 + k), k)); mk('mini_chaine_drap_' + k, 200, 236, x => { M.drapChaine(x, K.rnd(11022 + k), k); M.grainChaine(x); }); mk('mini_chaine_fuyard_' + k, 200, 204, x => { M.fuyardChaine(x, K.rnd(11024 + k), k); M.grainChaine(x); }); mk('mini_chaine_bouton_' + k, 96, 72, x => M.boutonChaine(x, K.rnd(11026 + k), k === 1)); mk('mini_chaine_jus_' + k, 240, 240, x => M.jusChaine(x, K.rnd(11028 + k), k)); }
    mk('mini_chaine_chaise', 200, 280, x => { M.chaiseChaine(x, K.rnd(11030)); M.grainChaine(x); }); mk('mini_chaine_molette', 150, 150, x => M.moletteChaine(x, K.rnd(11031))); mk('mini_chaine_poupee', 260, 400, x => { M.poupeeChaine(x, K.rnd(11032)); M.grainChaine(x); }); mk('mini_chaine_trace', 100, 100, x => M.traceChaine(x, K.rnd(11033))); mk('mini_chaine_main', 420, 520, x => M.mainChaine(x, K.rnd(11034)));
    mk('mini_chaine_telecommande', 180, 260, x => { M.telecommandeChaine(x, K.rnd(11035)); M.grainChaine(x); }); mk('mini_chaine_linge', 260, 230, x => { M.lingeChaine(x, K.rnd(11036)); M.grainChaine(x); });
    // Le Trésor du Borgne : la grotte et l'orgue
    mk('D:mini_borgne', 1920, 1080, x => M.grotteBorgne(x, K.rnd(13001)));
    for (let k = 0; k < 14; k++) for (let v = 0; v < 2; v++) mk('mini_borgne_dessin_' + (k * 2 + v), 160, 160, x => { M.dessinBorgne(x, K.rnd(13010 + k), k, v); grain(x); });
    for (let k = 0; k < 4; k++) { mk('mini_borgne_morceau_' + k, 176, 176, x => M.morceauBorgne(x, K.rnd(13040 + k), k)); mk('mini_borgne_blague_' + k, 176, 176, x => M.blagueBorgne(x, K.rnd(13050 + k), k)); } for (let k = 0; k < 3; k++) mk('mini_borgne_dos_' + k, 176, 176, x => M.dosBorgne(x, K.rnd(13045 + k), k));
    for (let k = 0; k < 2; k++) mk('mini_borgne_chemin_' + k, 176, 176, x => M.cheminBorgne(x, K.rnd(13055 + k), k === 1)); mk('mini_borgne_bateau', 120, 120, x => M.bateauBorgne(x, K.rnd(13057))); mk('mini_borgne_croix', 132, 132, x => { M.croixBorgne(x, K.rnd(13058)); grain(x); }); for (let k = 0; k < 3; k++) mk('mini_borgne_dent_' + k, 42, 68, x => M.dentBorgne(x, K.rnd(13060 + k), k));
    mk('mini_borgne_meule', 400, 400, x => M.meuleBorgne(x, K.rnd(13070))); mk('mini_borgne_planche', 490, 270, x => M.plancheBorgne(x, K.rnd(13071))); for (let k = 0; k < 3; k++) mk('mini_borgne_dalle_' + k, 400, 132, x => M.dalleBorgne(x, K.rnd(13072 + k), k)); mk('mini_borgne_pilier', 140, 132, x => M.pilierBorgne(x, K.rnd(13076)));
    mk('mini_borgne_eau', 480, 200, x => M.eauBorgne(x)); for (let k = 0; k < 2; k++) mk('mini_borgne_perroquet_' + k, 160, 192, x => M.perroquetBorgne(x, K.rnd(13080), k)); mk('mini_borgne_iris', 44, 44, x => M.irisBorgne(x, K.rnd(13082))); mk('mini_borgne_souffle', 150, 140, x => M.souffleBorgne(x, K.rnd(13083))); mk('mini_borgne_etiquette', 56, 56, x => M.etiquetteBorgne(x, K.rnd(13084)));
    mk('mini_borgne_pancarte', 820, 384, x => M.pancarteBorgne(x, K.rnd(13085))); mk('D:mini_borgne_salle', 1920, 1080, x => M.salleBorgne(x, K.rnd(13090)));
    // Pas Très Brillant : les morceaux du couloir, à plat ; l'écran les met en perspective
    { const { U, HM } = M.TRICYCLE; mk('D:mini_tricycle_sol_0', 2 * U, 2 * U, x => M.moquette(x, K.rnd(12001))); mk('D:mini_tricycle_sol_1', 2 * U, 2 * U, x => M.parquet(x, K.rnd(12002))); mk('D:mini_tricycle_plafond', U, 2 * U, x => M.plafondTricycle(x, K.rnd(12003)));
      mk('D:mini_tricycle_mur_g', 4 * U, HM, x => M.murGauche(x, K.rnd(12004))); mk('D:mini_tricycle_mur_d', 4 * U, HM, x => M.murDroit(x, K.rnd(12005)));
      mk('D:mini_tricycle_portrait_g', 2 * U, HM, x => M.portraitTricycle(x, K.rnd(12006), -1)); mk('D:mini_tricycle_portrait_d', 2 * U, HM, x => M.portraitTricycle(x, K.rnd(12006), 1)); mk('D:mini_tricycle_sortie', 2 * U, HM, x => M.sortieTricycle(x, K.rnd(12007)));
      mk('D:mini_tricycle_ascenseur', 2 * U, HM, x => M.ascenseurTricycle(x, K.rnd(12008))); for (let k = 0; k < 2; k++) mk('mini_tricycle_battant_' + k, 320, M.TRICYCLE.CAGE.h, x => M.battantTricycle(x, K.rnd(12009 + k), k * 2 - 1)); }
    mk('mini_tricycle_chariot', 560, 730, x => M.chariotTricycle(x, K.rnd(12020))); mk('mini_tricycle_plateau', 420, 290, x => M.plateauTricycle(x, K.rnd(12021))); mk('mini_tricycle_salem_0', 1400, 330, x => M.salemLong(x, K.rnd(12022))); mk('mini_tricycle_salem_1', 680, 420, x => M.salemSaut(x, K.rnd(12023)));
    for (let k = 0; k < 2; k++) { mk('mini_tricycle_soeurs_' + k, 660, 810, x => M.jumellesTricycle(x, K.rnd(12030), k)); mk('mini_tricycle_table_' + k, 1240, 920, x => M.dinerTricycle(x, K.rnd(12034), k)); mk('mini_tricycle_vague_' + k, 1024, 900, x => M.vagueSoupe(x, K.rnd(12050), k)); } for (let k = 0; k < 3; k++) mk('mini_tricycle_giclee_' + k, 360, 360, x => M.gicleeTricycle(x, K.rnd(12055 + k), k));
    mk('mini_tricycle_guidon', 1000, 520, x => M.guidonTricycle(x, K.rnd(12060))); mk('mini_tricycle_lueur', 260, 200, x => M.lueurPoignee(x, K.rnd(12061))); mk('mini_tricycle_pedale', 190, 150, x => M.pedaleTricycle(x, K.rnd(12062))); mk('mini_tricycle_tricycle', 620, 500, x => M.tricycleEntier(x, K.rnd(12063))); for (let k = 0; k < 5; k++) mk('mini_tricycle_pancarte_' + k, 330, 440, x => M.pancarteTricycle(x, K.rnd(12064), k));
    mk('mini_tricycle_retro', 260, 500, x => M.retroTricycle(x, K.rnd(12070))); mk('mini_tricycle_bandeau', 1000, 56, x => M.bandeauTricycle(x, K.rnd(12071))); mk('mini_tricycle_ico_ascenseur', 90, 110, x => M.petitAscenseur(x, K.rnd(12072))); mk('mini_tricycle_ico_sortie', 90, 110, x => M.petiteSortie(x, K.rnd(12073))); mk('mini_tricycle_ico_tricycle', 110, 90, x => M.petitTricycle(x, K.rnd(12063))); mk('mini_tricycle_ico_soupe', 80, 80, x => M.teteSoupe(x, K.rnd(12074)));
    mk('mini_tricycle_radeau', 260, 130, x => M.radeauCrouton(x, K.rnd(12083)));
    // les tableaux, et ce que montre le rétroviseur : le couloir derrière, la soupe de plus en plus près
    if (!only || /tricycle/.test(only)) {
      const T = window.tricycle3d, { U, HM } = M.TRICYCLE, tx = (w, h, fn) => window.peinture.mk(w, h, fn), I = { mini_tricycle_sol_0: tx(2 * U, 2 * U, x => M.moquette(x, K.rnd(12001))), mini_tricycle_sol_1: tx(2 * U, 2 * U, x => M.parquet(x, K.rnd(12002))), mini_tricycle_plafond: tx(U, 2 * U, x => M.plafondTricycle(x, K.rnd(12003))), mini_tricycle_mur_g: tx(4 * U, HM, x => M.murGauche(x, K.rnd(12004))), mini_tricycle_mur_d: tx(4 * U, HM, x => M.murDroit(x, K.rnd(12005))), mini_tricycle_ascenseur: tx(2 * U, HM, x => M.ascenseurTricycle(x, K.rnd(12008))) }; I.mini_tricycle_portrait_d = I.mini_tricycle_portrait_g = I.mini_tricycle_ascenseur;
      mk('D:mini_tricycle', 1920, 1080, x => { const cv = tx(2600, 1080, y => T.couloir(y, I, { x: 0, z: M.AFFICHE.z, a: Math.PI }, { L: 17, g: 0, look: 1, marge: 1300 }, 1, M.AFFICHE.y)); M.afficheTricycle(x, K.rnd(12091), cv); }); mk('D:mini_tricycle_dehors', 1920, 1080, x => M.dehorsTricycle(x, K.rnd(12093))); mk('D:mini_tricycle_hall', 1920, 1080, x => M.hallTricycle(x, K.rnd(12094))); mk('D:mini_tricycle_diner', 1920, 1080, x => M.fondDuBol(x, K.rnd(12095)));
      const v = [0, 1].map(k => tx(1024, 900, x => M.vagueSoupe(x, K.rnd(12050), k))); for (let k = 0; k < 10; k++) mk('mini_tricycle_reflet_' + k, 220, 220, x => { const q = 0.2, cv = tx(Math.round(2 * T.MARGE * q), Math.round(1080 * q), y => { T.couloir(y, I, { x: 0, z: 19.5, a: Math.PI }, { L: 21, g: 0, look: 1 }, q, 430); const g = [0.75, 1.5, 2.4, 3.4, 4.6, 6, 7.8, 10, 13, 16.5][k], s = T.F / g * q, X = y.canvas.width / 2; y.drawImage(v[k % 2], X - s * 1.02, 430 * q + T.HC * s - s * 1.75, s * 2.04, s * 1.79); }); x.beginPath(); x.arc(110, 110, 108, 0, 7); x.clip(); x.save(); x.translate(220, 0); x.scale(-1, 1); const z = cv.height * 0.8; x.drawImage(cv, cv.width / 2 - z / 2, 430 * q - z * 0.46, z, z, 0, 0, 220, 220); x.restore(); });
    }
    mk('mini_tricycle_moquette', 300, 300, x => M.rouleauMoquette(x, K.rnd(12080))); mk('mini_tricycle_bol', 300, 300, x => M.bolSoupe(x, K.rnd(12081))); mk('mini_tricycle_lampe', 300, 300, x => M.lampeSeule(x, K.rnd(12082)));
    // le compte rendu montre aussi les jumelles ; au combat suivant, le tricycle passe sur sa moquette : le cadre, ses roues, une pédale, le rouleau vu du bout
    mk('mini_tricycle_jumelles', 300, 300, x => { x.translate(18, -22); x.scale(0.4, 0.4); M.jumellesTricycle(x, K.rnd(12030), 1); });
    mk('mini_tricycle_cadre', 620, 500, x => M.tricycleEntier(x, K.rnd(12100), true)); mk('mini_tricycle_roue_0', 270, 270, x => M.grandeRoueTricycle(x, K.rnd(12101))); mk('mini_tricycle_roue_1', 150, 150, x => M.petiteRoueTricycle(x, K.rnd(12102))); mk('mini_tricycle_patin', 90, 44, x => M.patinTricycle(x, K.rnd(12103))); mk('mini_tricycle_rouleau', 170, 170, x => M.boutRouleau(x, K.rnd(12104)));
    return res;
  }, [papier, pattes, heros, ronds, process.env.ONLY || '']);
  // Ce que l'écran met en perspective (Pas Très Brillant) : réduit de loin sans papilloter, et, pour les murs et les sols, répété sans fin.
  const LOIN = /^mini_tricycle_(sol_|mur_|plafond|portrait_|sortie\.|ascenseur\.|battant_|chariot|plateau|salem_|soeurs_|table_|vague_)/, REPETE = /^mini_tricycle_(sol_|mur_|plafond|portrait_|sortie\.|ascenseur\.)/;
  const meta = (file, model, sprite) => { if (fs.existsSync(file + '.meta') || !fs.existsSync(model)) return; let m = fs.readFileSync(model, 'utf8'); const nom = path.basename(file); if (LOIN.test(nom)) m = m.replace('enableMipMap: 0', 'enableMipMap: 1').replace(/filterMode: \d/, 'filterMode: 2').replace(/aniso: \d/, 'aniso: 8'); if (REPETE.test(nom)) m = m.replace(/wrapU: \d/, 'wrapU: 0').replace(/wrapV: \d/, 'wrapV: 0'); const guid = crypto.randomBytes(16).toString('hex'); m = m.replace(/guid: [0-9a-f]{32}/, 'guid: ' + guid); if (sprite) m = m.replace(/second: .*_0/, 'second: ' + path.basename(file, '.png') + '_0'); fs.writeFileSync(file + '.meta', m); };
  let n = 0; for (const k in files) { const dec = k.startsWith('D:'), dir = dec ? outD : outU, file = path.join(dir, k.replace('D:', '') + (dec ? '.jpg' : '.png')); fs.writeFileSync(file, Buffer.from(files[k].split(',')[1], 'base64')); if (!dry) meta(file, dec ? path.join(outD, 'backrooms_piece.jpg.meta') : path.join(outU, 'cle_chambre.png.meta'), !dec); n++; }
  console.log(n, 'images'); await b.close();
})();
