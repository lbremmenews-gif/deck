// Ouvre un Chromium avec tout ce qu'il faut pour dessiner : le moteur des cinématiques, les héros et les lettres du trailer, puis compositions.js.
// Les dessins viennent de Docs/steam/trailer et de Docs/maquette-vfx : rien n'est redessiné ici, seulement composé.
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');

const DEPOT = process.env.DEPOT || path.resolve(__dirname, '../..');
const VFX = path.join(DEPOT, 'Docs/maquette-vfx'), CINE = path.join(VFX, 'cinematiques'), TRAILER = path.join(DEPOT, 'Docs/steam/trailer');
const UNITY = path.join(DEPOT, 'Unity/Assets/_Project');

const SCRIPTS = [
  ...['cards.js', 'familiersanim.js', 'cardart.js'].map(f => path.join(VFX, f)),
  ...['moteur.js', 'acteurs.js', 'gestes.js', 'fusion.js', 'livre.js', 'decor.js', 'victoire.js', 'victoire2.js', 'fusionfilm.js', 'revelation.js'].map(f => path.join(CINE, f)),
];
const DESSINS = [
  ...['base.js', 'dessins.js', 'heros.js', 'melchi.js', 'plan.js', 'actes1.js', 'gags.js', 'neufs.js', 'actes2.js', 'actes3.js'].map(f => path.join(TRAILER, f)),
  path.join(__dirname, 'compositions.js'),
];
const POLICES = { MelTitre: 'MelchisedecTitre-SemiBold.ttf', MelTexte: 'MelchisedecTexte-Bold.ttf', Lettrine: 'UnifrakturCook-Bold.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
const base64 = f => fs.readFileSync(f).toString('base64');

// langue : 'en' ou 'fr'. Rend { b, p } : le navigateur (à fermer) et la page prête à dessiner (RS.images, RS.rend).
module.exports = async langue => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] });
  const p = await b.newPage();
  p.on('pageerror', e => console.log('ERREUR', e.message, (e.stack || '').split('\n').slice(0, 4).join(' | ')));
  p.on('console', m => { if (m.type() === 'error') console.log(m.text()); });
  await p.setContent('<html><body></body></html>');
  for (const f of SCRIPTS) await p.addScriptTag({ path: f });
  const polices = {}, images = { papier: base64(path.join(VFX, 'outils/papier.png')), logo: base64(path.join(UNITY, 'Resources/Ui/logo_titre.png')) };
  for (const k in POLICES) polices[k] = base64(path.join(UNITY, 'Art/Fonts', POLICES[k]));
  await p.evaluate(async ({ polices, images, langue }) => {
    for (const k in polices) { const f = new FontFace(k, `url(data:font/ttf;base64,${polices[k]})`); await f.load(); document.fonts.add(f); }
    CN.img = {};
    for (const k in images) { const i = new Image(); i.src = 'data:image/png;base64,' + images[k]; await i.decode(); CN.img[k] = i; }
    CN.paperImg = CN.img.papier; window.LANGUE = langue;
  }, { polices, images, langue });
  for (const f of DESSINS) await p.addScriptTag({ path: f });
  if (process.env.ESSAI) await p.addScriptTag({ path: process.env.ESSAI }); // des compositions en plus, pour un essai
  return { b, p };
};
