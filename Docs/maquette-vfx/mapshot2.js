// node mapshot2.js <dossier> : une image fixe de la carte de chaque chapitre (décor en boucle, phase 0,2)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const dir = process.argv[2]; fs.mkdirSync(dir, { recursive: true });
  for (const place of (process.argv[3] || 'echelle,firmament,jardin,mer,cite,salem').split(',')) {
    const d = await p.evaluate(async ([paper, place]) => { const img = new Image(); img.src = paper; await img.decode(); const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; window.drawMapMock(c.getContext('2d'), img, undefined, place); return c.toDataURL('image/jpeg', 0.9); }, [paper, place]);
    fs.writeFileSync(path.join(dir, 'carte_' + place + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close();
})();
