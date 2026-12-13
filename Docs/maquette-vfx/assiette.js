// Les maquettes de « Finis ton assiette » (refonte du possédé, 13 décembre). Voir assiettekit.js.
//   node assiette.js <dossier de sortie> [échelle]
// Écrit finis_ton_assiette_page_noire.jpg, le_repas_dernier_combat.jpg, mauvais_oeil_vu_par_la_table.jpg (1920 x 1080 x échelle).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), ART = path.resolve(HERE, '../../ArtDirection');
const OUT = process.argv[2], SCALE = +(process.argv[3] || 1);
if (!OUT) { console.log('usage : node assiette.js <sortie> [échelle]'); process.exit(1); }
(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error' || m.type() === 'log') console.log(m.text()); });
  const fonts = path.join(UNITY, 'Art/Fonts'), F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf', Frak: 'UnifrakturCook-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body style="margin:0"></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  const load = async (key, file, mime) => p.evaluate(async a => { const img = new Image(); img.src = a[1]; await img.decode(); (window.__img = window.__img || {})[a[0]] = img; if (a[0] === '__papier') window.__papier = img; }, [key, 'data:' + mime + ';base64,' + fs.readFileSync(file).toString('base64')]);
  await load('__papier', path.join(HERE, 'outils/papier.png'), 'image/png');
  for (const h of ['hibou', 'crapaud', 'rat', 'serpent']) await load('rond_' + h, path.join(UNITY, 'Resources/Ui/lien_rond_' + h + '.png'), 'image/png');
  await load('fond_final', path.join(ART, 'beau/apres/combat_final_melchisedech.jpg'), 'image/jpeg');
  await load('fond_combat', path.join(ART, 'beau/apres/combat_01_etage1_jardin_anges.jpg'), 'image/jpeg');
  for (const f of ['cards.js', 'ui.js', 'peinture.js', 'ombrekit.js', 'assiettekit.js']) await p.addScriptTag({ path: path.join(HERE, f) });
  fs.mkdirSync(OUT, { recursive: true });
  for (const m of await p.evaluate(() => Object.keys(window.ASSIETTE.mocks))) {
    const d = await p.evaluate(a => { const c = window.ASSIETTE.mocks[a[0]](); if (a[1] === 1) return c.toDataURL('image/jpeg', 0.92); const o = document.createElement('canvas'); o.width = c.width * a[1]; o.height = c.height * a[1]; const x = o.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(c, 0, 0, o.width, o.height); return o.toDataURL('image/jpeg', 0.92); }, [m, SCALE]);
    fs.writeFileSync(path.join(OUT, m + '.jpg'), Buffer.from(d.split(',')[1], 'base64')); console.log(m);
  }
  await b.close();
})();
