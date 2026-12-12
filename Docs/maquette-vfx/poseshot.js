const { chromium } = require('playwright'); const fs = require('fs');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: '/home/user/vfx/cards.js' });
  const shots = JSON.parse(process.argv[3]);
  const d = await p.evaluate((shots) => { const c = document.createElement('canvas'); c.width = 512 * shots.length; c.height = 800; const x = c.getContext('2d'); const one = document.createElement('canvas'); one.width = 512; one.height = 800;
    shots.forEach((s, i) => { window.drawCard(s[0], one.getContext('2d'), s[1], s[2], s[3], 0); x.drawImage(one, i * 512, 0); }); return c.toDataURL('image/png'); }, shots);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64'));
  await b.close();
})();
