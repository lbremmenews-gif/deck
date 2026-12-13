// Le livre de l'intro dans le jeu (demande de Loïc du 10 décembre : « que les menus hors combat soient le livre comme dans l'intro,
// et que la map de l'intro soit la même que dans le jeu »).
// Cet outil charge l'atelier des cinématiques (Docs/maquette-vfx/cinematiques : moteur.js, acteurs.js, gestes.js, introkit.js, écrits par le
// fil des animations, jamais modifiés ici) et en tire des images fixes pour Unity : la double page, le plateau, ses cases, l'épingle, les pas.
//   node livrekit.js <Resources/Decors> <Resources/Ui> [apercu.png]
// Les .meta sont copiés d'un modèle voisin avec un nouvel identifiant, seulement pour les fichiers nouveaux. Ré-export identique.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, CINE = path.join(HERE, 'cinematiques'), UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const [outD, outU] = process.argv.slice(2);
if (!outD || !outU) { console.log('usage : node livrekit.js <Resources/Decors> <Resources/Ui>'); process.exit(1); }
const UI = ['picto_coeur', 'picto_couronne', 'picto_crane', 'picto_epee', 'picto_inconnu', 'picto_oeil', 'picto_fleche', 'case_coffre', 'case_nuee', 'case_cloche', 'case_autel', 'case_secret', 'etat_scelle', 'etat_ombre', 'orbe_energie'];

(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error') console.log(m.text()); });
  const fonts = process.env.FONTS || path.join(UNITY, 'Art/Fonts'), F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body style="margin:0"></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js', 'lieux.js']) await p.addScriptTag({ path: path.join(HERE, f) });
  for (const f of ['moteur.js', 'acteurs.js', 'gestes.js', 'introkit.js']) await p.addScriptTag({ path: path.join(CINE, f) });
  const imgs = {}; UI.forEach(n => { const f = path.join(UNITY, 'Art/UI', n + '.png'); if (fs.existsSync(f)) imgs[n] = 'data:image/png;base64,' + fs.readFileSync(f).toString('base64'); });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.join(HERE, 'outils/papier.png')).toString('base64');
  const files = await p.evaluate(async ({ imgs, paper }) => {
    CN.img = {}; await Promise.all(Object.keys(imgs).map(async k => { const im = new Image(); im.src = imgs[k]; await im.decode(); CN.img[k] = im; }));
    const pi = new Image(); pi.src = paper; await pi.decode(); CN.paperImg = pi;
    const G = CN.G, K = CN.K, C = CN.col, { begin, shape, line, blob } = CN;
    const res = {};
    // une pièce : toile de w × h, traits de l'intro (scènes à plat : tremblé 1,3, pas 11, trait 0,86)
    const mk = (name, w, h, fn) => { const cv = CN.canvas(w, h), x = cv.getContext('2d'); G.ctx = x; G.u = 1; G.amp = 1.3; G.step = 11; G.lwk = 0.86; fn(x); res[name] = cv.toDataURL('image/png'); };

    // ---------- la double page : le papier, les deux marges rouges, la pliure. o.gutter : où passe la pliure ; o.margins : [gauche, droite]
    // une marge rouge. À gauche elle commence sous la colonne des PV des autres joueurs (leurs petites icônes vont de x 8 à 60, jusqu'à y 280) ;
    // à droite elle passe à x 1911, hors de l'onglet sombre du possédé (qui finit à x 1898) : retours du PC, 10 décembre
    const marge = mx => line([[mx, mx < 960 ? 296 : 22], [mx + (mx < 960 ? 2 : -2), 1058]], 3, C.RED, 0.8);
    const pages = (x, o) => {
      o = o || {}; const m = o.margins || [52, 1868];
      G.ctx = x; G.u = 1; CN.paper(x, o.tone);
      begin(3001); m.forEach(mx => marge(mx));
      if (!o.later) gutter(x, o);
    };
    // l'ombre de la pliure, par-dessus le dessin de la page. o.gutter : où elle passe (null : pas de pliure) ; o.gutterW : sa demi-largeur
    const gutter = (x, o) => {
      if (o.gutter === null) return; const gx = o.gutter === undefined ? 960 : o.gutter, gw = o.gutterW || 100;
      const g = x.createLinearGradient(gx - gw, 0, gx + gw, 0); g.addColorStop(0, 'rgba(21,19,26,0)'); g.addColorStop(0.42, 'rgba(21,19,26,0.1)'); g.addColorStop(0.5, 'rgba(21,19,26,0.4)'); g.addColorStop(0.58, 'rgba(21,19,26,0.1)'); g.addColorStop(1, 'rgba(21,19,26,0)');
      x.fillStyle = g; x.fillRect(gx - gw, 0, 2 * gw, 1080);
    };
    // le sol ocre des héros (K.ground de l'intro, bords plus calmes pour que les noms s'écrivent dessus) ; rows : les rangs de hachures
    const sol = (x0, x1, y0, y1, seed, rows) => {
      begin(seed); const n = Math.max(3, Math.round((x1 - x0) / 230)), top = [], bot = [];
      for (let i = 0; i <= n; i++) { const px = x0 + (x1 - x0) * i / n; top.push([px, y0 + (i % 2 ? -6 : 5)]); bot.push([px, y1 + (i % 2 ? 5 : -4)]); }
      shape(top.concat(bot.reverse()), '#e3b54a', 5);
      (rows || []).forEach(y => CN.hatch(x0 + 50, y, x1 - 50, y + 7, Math.round((x1 - x0) / 46), 24, 0.5, 2.2));
    };
    // un écran du jeu dans le livre : le papier et ses marges, les sols (under), les objets du lieu (lieux.js, option book : sans mur ni sol), la pliure
    const L = window.lieux;
    const ecran = (name, o, under, objets) => mk('D:' + name, 1920, 1080, x => { pages(x, Object.assign({ later: 1 }, o)); if (under) under(x); G.ctx = x; if (objets) objets(x); G.ctx = x; gutter(x, o); });
    // La carte (CombatScreen.Grid.cs) : le plateau tient sur la page de gauche (x 66 à 836), ce qu'il faut faire s'écrit sur la page de droite
    // (x 950 à 1880). La pliure passe entre les deux (x 896) ; rien n'est posé dessus. Les marges rouges restent hors de tout texte.
    mk('D:livre_carte', 1920, 1080, x => pages(x, { gutter: 896, gutterW: 56, margins: [30, 1911] }));

    // ---------- les autres écrans hors combat, dans le même livre (mêmes noms de fichiers qu'avant : le jeu ne change pas)
    // Le jeu garde sa mise en page ; le livre se cale dessus : on regarde tantôt la page de gauche de près (la pliure passe à droite,
    // devant le carnet), tantôt la page de droite (la pliure passe à gauche, derrière la grande carte), tantôt une page seule.
    const B = { toys: 1, book: 1 };
    // les chambres des indices : les cartes des héros (x 242 à 1168, pieds à y 608, noms jusqu'à y 691) debout sur le sol ocre ;
    // le carnet ou le registre sur la page de droite (x 1440 à 1840)
    // la pliure passe à x 1418, entre la phrase du titre (jusqu'à x 1396) et le carnet (dès x 1440). Le sol s'arrête sous les noms
    // (dépositions : sous les billets posés devant les cartes, jusqu'à y 758, et il commence après la plume du bureau) ; un petit sol sous le meuble du coin, hors de la phrase du Lecteur
    const chambre = k => ecran('chambre_' + k, { margins: [14], gutter: 1418, gutterW: 44 }, x => { sol(k === 'depositions' ? 196 : 30, 1380, 560, k === 'depositions' ? 772 : 704, 3301, [598]); sol(26, 204, 992, 1046, 3302); }, x => L.chambre(x, k, B));
    ['veillee', 'depositions', 'epreuve'].forEach(chambre);
    // le tribunal et les événements où l'on nomme un joueur : la grande carte sur la page de gauche (x 107 à 417), les quatre cartes
    // à désigner debout sur le sol ocre de la page de droite (x 525 à 1535, pieds à y 721, noms jusqu'à y 766)
    const vote = { margins: [1911], gutter: 470, gutterW: 60 }, solVote = x => sol(486, 1574, 652, 792, 3303, [700]);
    ecran('salle_tribunal', vote, solVote, x => L.salleTribunal(x, B));
    ecran('page_vote', vote, solVote, x => L.livreLecteur(x, CN.paperImg, { toys: 1, book: 1, single: 1 }));
    // le livre des événements : la double page de l'intro (carte de l'événement à gauche, les choix à droite)
    ecran('livre_lecteur', { margins: [30, 1911], gutter: 884, gutterW: 60 }, null, x => L.livreLecteur(x, CN.paperImg, B));
    // une page seule (la pliure est dans le bord gauche de l'écran) : le Conseil, le Bagage, le coffre et l'insigne
    const seule = { margins: [1911], gutter: 0, gutterW: 70 };
    ecran('salle_conseil', seule, null, x => L.salleConseil(x, B));
    // les valises ouvertes (y 290 à 850) posées sur une bande de nuage, comme ce que les héros découvrent dans l'intro
    ecran('bagagerie', seule, x => K.cloudGround(40, 1880, 836, 884, 3304), x => L.bagagerie(x, B));
    // les reliques (y 265 à 475) posées sur leur nuage ; « TON CHOIX » s'écrit dessous, dès y 532 (CombatScreen.Relics.cs)
    ecran('mur_reliques', seule, x => K.cloudGround(160, 1760, 470, 514, 3305), x => L.murReliques(x, B));
    // tous les autres écrans de papier (récompenses, Collection, fin de partie…) : la marge rouge de la page, sur fond transparent, posée
    // par-dessus le papier du jeu (BookMargins). Une seule, à gauche : au bord droit sort la languette « suite » (x 1760 à 1920).
    mk('D:livre_marges', 1920, 1080, x => { G.ctx = x; G.u = 1; begin(3001); marge(14); });

    // ---------- l'ambiance (CombatScreen.Ambience.cs)
    // (Unity importe tout Resources/Decors en compression fidèle, BC7 : DecorSheetImporter. Vu bon sur le PC le 10 décembre ; ne pas forcer autre chose dans les .meta.)
    // la lueur de la bougie : rien au milieu, les bords du livre à peine plus sombres et plus chauds (le jeu la fait respirer)
    mk('D:livre_lueur', 480, 270, x => {
      x.save(); x.translate(240, 128); x.scale(1.35, 1); const g = x.createRadialGradient(0, 0, 60, 0, 0, 230);
      g.addColorStop(0, 'rgba(58,34,12,0)'); g.addColorStop(0.45, 'rgba(58,34,12,0.04)'); g.addColorStop(0.75, 'rgba(58,34,12,0.17)'); g.addColorStop(1, 'rgba(58,34,12,0.4)');
      x.fillStyle = g; x.fillRect(-240, -160, 480, 320); x.restore();
    });
    // l'ombre de la page qui tourne : sombre contre le bord (à gauche), plus rien à droite
    mk('D:livre_ombre', 128, 8, x => { for (let i = 0; i < 128; i++) { const u = 1 - i / 127; x.fillStyle = 'rgba(21,19,26,' + (0.6 * Math.pow(u, 1.5)).toFixed(4) + ')'; x.fillRect(i, 0, 1, 8); } });

    // ---------- le plateau de l'intro (introkit.js : K.sheet, K.tile, K.pawn, K.pips)
    // la feuille crème sous les cases : panneau de 770 × 770 posé en (6, 6), son ombre portée dessous
    mk('plateau_feuille', 800, 800, x => { x.fillStyle = 'rgba(21,19,26,0.2)'; x.fillRect(14, 16, 770, 770); begin(3100); K.panel(6, 6, 770, 770, 16, '#e6d9b8', 6); });
    // une case : blanche (le jeu la teinte : sombre face cachée, crème découverte), cernée d'encre, coins ronds
    mk('case_tuile', 128, 128, x => { G.amp = 1.0; begin(3110); K.panel(5, 5, 118, 118, 13, '#ffffff', 5.6); });
    // le losange du dos d'une case (quand l'étage n'a pas son motif)
    mk('case_losange', 64, 64, x => { begin(3111); shape([[32, 6], [58, 32], [32, 58], [6, 32]], null, 3.4, true, '#8d8996'); });
    // un cadre blanc aux coins ronds (le jeu le teinte : rouge « ici », ocre, violet)
    mk('case_cadre', 128, 128, x => { G.amp = 1.0; begin(3190); shape(K.rr(8, 8, 112, 112, 14), null, 9.5, true, '#ffffff'); });
    // l'épingle rouge de la table : sa pointe en bas au milieu
    mk('pion_epingle', 72, 112, x => { K.pawn(36, 108, 124); });
    // un pas : l'empreinte vide (à faire) et pleine (fait), tournée vers la droite
    const foot = (x, full) => { x.save(); x.translate(20, 14); x.rotate(Math.PI / 2); begin(3210); blob(0, 3, 8, 12, full ? C.INK : null, 2.8, 14); blob(0, -14, 5.2, 4.4, full ? C.INK : null, 2.8, 10); x.restore(); };
    mk('pas_vide', 40, 28, x => foot(x, false));
    mk('pas_fait', 40, 28, x => foot(x, true));
    return res;
  }, { imgs, paper });
  const meta = (file, model) => { if (fs.existsSync(file + '.meta') || !fs.existsSync(model)) return; let m = fs.readFileSync(model, 'utf8'); m = m.replace(/guid: [0-9a-f]{32}/, 'guid: ' + crypto.randomBytes(16).toString('hex')); fs.writeFileSync(file + '.meta', m); };
  let n = 0;
  for (const k in files) {
    const dec = k.startsWith('D:'), file = path.join(dec ? outD : outU, k.replace('D:', '') + '.png');
    fs.writeFileSync(file, Buffer.from(files[k].split(',')[1], 'base64')); meta(file, dec ? path.join(outD, 'table_carte.png.meta') : path.join(outU, 'jouet_flamme.png.meta')); n++;
  }
  console.log(n, 'images'); await b.close();
})();
