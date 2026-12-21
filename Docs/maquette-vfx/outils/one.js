// node one.js <out.png> <name> [t] [scale] : une carte seule
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1400, height: 900 } });
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: '/home/user/vfx/cards.js' });
  const names = process.argv[3].split(','), t = parseFloat(process.argv[4] || '0.4');
  const d = await p.evaluate(([names, t]) => { const c = document.createElement('canvas'); c.width = 512 * names.length; c.height = 800; const x = c.getContext('2d'); const one = document.createElement('canvas'); one.width = 512; one.height = 800;
    names.forEach((nm, i) => { window.drawCard(nm, one.getContext('2d'), 'idle', t, 0, 0); x.drawImage(one, i * 512, 0); }); return c.toDataURL('image/png'); }, [names, t]);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64'));
  await b.close();
})();
