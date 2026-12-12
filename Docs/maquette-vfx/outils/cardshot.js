// Rend les cartes dessinées en code : node cardshot.js <dossier de sortie>
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2] || 'out';
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch();
  const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, '..', 'cards.js') });
  const res = await p.evaluate(() => ({ heroes: window.buildCardAtlas().toDataURL(), monsters: window.buildMonsterAtlas().toDataURL(), monsters_gris: window.buildMonsterAtlas(true).toDataURL() }));
  for (const k of Object.keys(res)) fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(res[k].split(',')[1], 'base64'));
  await b.close();
})();
