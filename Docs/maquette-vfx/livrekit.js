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
  await p.setContent('<html><body style="margin:0"></body></html>');
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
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
    const pages = (x, o) => {
      o = o || {}; const m = o.margins || [52, 1868], gx = o.gutter === undefined ? 960 : o.gutter, gw = o.gutterW || 100;
      G.ctx = x; G.u = 1; CN.paper(x, o.tone);
      begin(3001); line([[m[0], 22], [m[0] + 2, 1058]], 3, C.RED, 0.8); line([[m[1], 22], [m[1] - 2, 1058]], 3, C.RED, 0.8);
      const g = x.createLinearGradient(gx - gw, 0, gx + gw, 0); g.addColorStop(0, 'rgba(21,19,26,0)'); g.addColorStop(0.42, 'rgba(21,19,26,0.1)'); g.addColorStop(0.5, 'rgba(21,19,26,0.4)'); g.addColorStop(0.58, 'rgba(21,19,26,0.1)'); g.addColorStop(1, 'rgba(21,19,26,0)');
      x.fillStyle = g; x.fillRect(gx - gw, 0, 2 * gw, 1080);
    };
    // La carte (CombatScreen.Grid.cs) : le plateau tient sur la page de gauche (x 66 à 836), ce qu'il faut faire s'écrit sur la page de droite
    // (x 950 à 1880). La pliure passe entre les deux, là où est posé le feutre (x 896). Les marges rouges restent hors de tout texte.
    mk('D:livre_carte', 1920, 1080, x => pages(x, { gutter: 896, gutterW: 56, margins: [30, 1898] }));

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
