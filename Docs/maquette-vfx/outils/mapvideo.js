const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, '../cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, '../ui.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'papier.png')).toString('base64');
  await p.evaluate(async (paper) => { const img = new Image(); img.src = paper; await img.decode(); window.PAPER = img; window.C = document.createElement('canvas'); C.width = 1920; C.height = 1080; }, paper);
  const dir = process.argv[2], N = +(process.argv[3] || 96); fs.mkdirSync(dir, { recursive: true });
  for (let k = 0; k < N; k++) { const d = await p.evaluate(k => { window.drawMapMock(C.getContext('2d'), window.PAPER, k / 12); return C.toDataURL('image/jpeg', 0.92); }, k); fs.writeFileSync(path.join(dir, 'f' + String(k).padStart(4, '0') + '.jpg'), Buffer.from(d.split(',')[1], 'base64')); }
  await b.close();
})();
