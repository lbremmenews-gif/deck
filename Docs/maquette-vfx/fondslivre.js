// Les fonds de combat dans le Livre (voir fondslivrekit.js).
//   node fondslivre.js <dossier de sortie> [ids…]          → <sortie>/fond_combat_<id>.jpg (1920 x 1080)
//   OPT='{"cle":valeur}' devant la commande : options d'essai passées au dessin (window.FONDS_OPT).
// Charge le moteur des films (cinematiques/moteur.js : le trait tremblé, le papier de l'intro) et cards.js (les cartes du jeu).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, CIN = path.join(HERE, 'cinematiques');
const OUT = process.argv[2], ONLY = process.argv.slice(3);
if (!OUT) { console.log('usage : node fondslivre.js <sortie> [ids…]'); process.exit(1); }
(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message, (e.stack || '').split('\n').slice(0, 3).join(' | ')));
  p.on('console', m => { if (m.type() === 'error' || m.type() === 'log') console.log(m.text()); });
  // les polices du jeu (les numéros des pages)
  const fonts = path.resolve(HERE, '../../Unity/Assets/_Project/Art/Fonts'), F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body style="margin:0"></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  if (process.env.OPT) await p.evaluate(o => { window.FONDS_OPT = JSON.parse(o); }, process.env.OPT);
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  await p.addScriptTag({ path: path.join(CIN, 'moteur.js') });
  await p.evaluate(async src => { const i = new Image(); i.src = src; await i.decode(); window.CN.paperImg = i; }, 'data:image/png;base64,' + fs.readFileSync(path.join(HERE, 'outils/papier.png')).toString('base64'));
  await p.addScriptTag({ path: path.join(HERE, 'fondslivrekit.js') });
  const ids = await p.evaluate(() => window.FONDSLIVRE.ids);
  const want = ONLY.length ? ids.filter(i => ONLY.some(o => i === o || i.startsWith(o + '_') || (o.endsWith('_') && i.startsWith(o)))) : ids;
  fs.mkdirSync(OUT, { recursive: true });
  for (const id of want) {
    const d = await p.evaluate(id => window.FONDSLIVRE.paint(id).toDataURL('image/jpeg', 0.92), id);
    fs.writeFileSync(path.join(OUT, 'fond_combat_' + id + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
  }
  console.log(want.length + ' fonds');
  await b.close();
})();
