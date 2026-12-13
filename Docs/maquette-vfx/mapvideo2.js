// node mapvideo2.js <dossier> <images par chapitre> : la carte de chaque chapitre, animée, à la suite
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const dir = process.argv[2], n = +process.argv[3] || 36; fs.mkdirSync(dir, { recursive: true });
  await p.evaluate(async (paper) => { const img = new Image(); img.src = paper; await img.decode(); window.__paper = img; window.__c = document.createElement('canvas'); window.__c.width = 1920; window.__c.height = 1080; }, paper);
  let i = 0;
  for (const place of ['echelle', 'firmament', 'jardin', 'mer', 'cite', 'salem']) for (let k = 0; k < n; k++) {
    const d = await p.evaluate(([place, t]) => { window.drawMapMock(window.__c.getContext('2d'), window.__paper, t, place); return window.__c.toDataURL('image/jpeg', 0.9); }, [place, k / 12 + 0.001]);
    fs.writeFileSync(path.join(dir, 'f' + String(i++).padStart(4, '0') + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close();
})();
