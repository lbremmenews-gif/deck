// La page noire du possédé (demande de Loïc, 12 décembre : « rends le jeu plus beau, le menu du saboteur et ses objectifs »).
// L'onglet sombre n'était qu'une fenêtre crème à deux colonnes de texte. C'est maintenant l'envers du livre : une double page d'encre,
// écrite en crème et en rouge, où l'objectif secret est une carte de tarot noire, les sabotages des sceaux de cire, la Dîme des pièces.
//   node ombre.js <dossier Resources/Ui d'Unity> [dossier des maquettes]
// Écrit (fond transparent) : ombre_page (1500 x 920), ombre_feuille (1000 x 640), ombre_objectif_<id> et ombre_objectif_dos (300 x 460),
// ombre_sceau_<0..3> (220 x 220), ombre_fait, ombre_dime, ombre_filet, ombre_onglet. Les .meta des fichiers nouveaux sont copiés d'un voisin.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const OUT = process.argv[2], MOCKS = process.argv[3];
if (!OUT) { console.log('usage : node ombre.js <Resources/Ui> [maquettes]'); process.exit(1); }
(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error' || m.type() === 'log') console.log(m.text()); });
  const fonts = path.join(UNITY, 'Art/Fonts'), F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body style="margin:0"></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  await p.evaluate(async src => { const img = new Image(); img.src = src; await img.decode(); window.__papier = img; }, 'data:image/png;base64,' + fs.readFileSync(path.join(HERE, 'outils/papier.png')).toString('base64'));
  for (const f of ['cards.js', 'ui.js', 'peinture.js', 'ombrekit.js', 'bazarkit.js']) await p.addScriptTag({ path: path.join(HERE, f) });
  const names = await p.evaluate(() => Object.keys(window.OMBRE.pieces));
  const metaOf = file => { if (fs.existsSync(file + '.meta')) return; const m = fs.readFileSync(path.join(OUT, 'porte_neon.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')); fs.writeFileSync(file + '.meta', m); };
  for (const n of names) {
    const d = await p.evaluate(n => window.OMBRE.pieces[n]().toDataURL('image/png'), n);
    const file = path.join(OUT, n + '.png'); fs.writeFileSync(file, Buffer.from(d.split(',')[1], 'base64'));
    if (fs.existsSync(path.join(OUT, 'porte_neon.png.meta'))) metaOf(file);
  }
  console.log(names.length + ' pièces');
  if (MOCKS) {
    fs.mkdirSync(MOCKS, { recursive: true });
    for (const m of await p.evaluate(() => Object.keys(window.OMBRE.mocks))) {
      const d = await p.evaluate(m => window.OMBRE.mocks[m]().toDataURL('image/jpeg', 0.9), m);
      fs.writeFileSync(path.join(MOCKS, m + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
    }
  }
  await b.close();
})();
