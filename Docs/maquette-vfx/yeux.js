// Les maquettes des « trois yeux de Melchisédech » (refonte du possédé, 13 décembre). Voir yeuxkit.js.
//   node yeux.js <dossier de sortie> [échelle]
// Écrit les_trois_yeux_page_noire.jpg et oeil_qui_frappe_vu_par_la_table.jpg (1920 x 1080 x échelle).
//   node yeux.js <dossier de sortie> <échelle> <Resources/Ui d'Unity>
// écrit aussi les pièces du jeu (window.YEUX.pieces, fond transparent) dans Resources/Ui, et une planche yeux_pieces.png dans le dossier de sortie.
// Les .meta des fichiers nouveaux sont copiés d'un voisin (porte_neon.png.meta), avec un guid neuf.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), ART = path.resolve(HERE, '../../ArtDirection');
const OUT = process.argv[2], SCALE = +(process.argv[3] || 1), UI = process.argv[4];
if (!OUT) { console.log('usage : node yeux.js <sortie> [échelle]'); process.exit(1); }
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
  for (const f of ['cards.js', 'ui.js', 'peinture.js', 'ombrekit.js', 'yeuxkit.js']) await p.addScriptTag({ path: path.join(HERE, f) });
  fs.mkdirSync(OUT, { recursive: true });
  for (const m of await p.evaluate(() => Object.keys(window.YEUX.mocks))) {
    const d = await p.evaluate(a => { const c = window.YEUX.mocks[a[0]](); if (a[1] === 1) return c.toDataURL('image/jpeg', 0.92); const o = document.createElement('canvas'); o.width = c.width * a[1]; o.height = c.height * a[1]; const x = o.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(c, 0, 0, o.width, o.height); return o.toDataURL('image/jpeg', 0.92); }, [m, SCALE]);
    fs.writeFileSync(path.join(OUT, m + '.jpg'), Buffer.from(d.split(',')[1], 'base64')); console.log(m);
  }
  if (UI) {
    const names = await p.evaluate(() => Object.keys(window.YEUX.pieces)), metaSrc = path.join(UI, 'porte_neon.png.meta');
    for (const n of names) {
      const d = await p.evaluate(n => window.YEUX.pieces[n]().toDataURL('image/png'), n);
      const file = path.join(UI, n + '.png'); fs.writeFileSync(file, Buffer.from(d.split(',')[1], 'base64'));
      if (!fs.existsSync(file + '.meta') && fs.existsSync(metaSrc)) fs.writeFileSync(file + '.meta', fs.readFileSync(metaSrc, 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
    }
    const sheet = await p.evaluate(names => { const c = document.createElement('canvas'); c.width = 1500; c.height = 760; const x = c.getContext('2d'); x.fillStyle = '#5a5262'; x.fillRect(0, 0, 750, 760); x.fillStyle = '#d8ccb0'; x.fillRect(750, 0, 750, 760);
      let px = 10, py = 10, rowH = 0; names.forEach(n => { const k = window.YEUX.pieces[n](); if (px + k.width > 1490) { px = 10; py += rowH + 24; rowH = 0; } x.drawImage(k, px, py); x.fillStyle = '#fff'; x.font = '13px sans-serif'; x.fillText(n, px, py + k.height + 14); px += k.width + 14; rowH = Math.max(rowH, k.height); });
      return c.toDataURL('image/png'); }, names);
    fs.writeFileSync(path.join(OUT, 'yeux_pieces.png'), Buffer.from(sheet.split(',')[1], 'base64')); console.log(names.length + ' pièces');
  }
  await b.close();
})();
