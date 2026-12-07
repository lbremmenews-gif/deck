const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, '../cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, '../ui.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'papier.png')).toString('base64');
  const d = await p.evaluate(async ([paper, DECOR]) => { const img = new Image(); img.src = paper; await img.decode(); const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d'); if (DECOR === 'butin') window.drawRewardMock(x, img); else if (DECOR === 'carte') window.drawMapMock(x, img); else window.drawCombatMock(x, img, { decor: DECOR }); return c.toDataURL('image/png'); }, [paper, process.argv[3] || 'fusain']);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64')); await b.close();
})();
