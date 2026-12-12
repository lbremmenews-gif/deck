// node evtsheet.js <contact.jpg> [dossier de planches]  : planche contact des cartes d'événements, et planches de repos (36 images 320 x 500, 6 x 6, boucle de 2π secondes soit 5,73 images par seconde)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1400, height: 900 } });
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const names = await p.evaluate(() => window.eventNames.concat(window.extraPlaces || []));
  const d = await p.evaluate(names => { const c = document.createElement('canvas'); const n = names.length, cols = Math.min(5, n), rows = Math.ceil(n / cols); c.width = cols * 300; c.height = rows * 470; const x = c.getContext('2d'); x.fillStyle = '#ddd'; x.fillRect(0, 0, c.width, c.height); const one = document.createElement('canvas'); one.width = 512; one.height = 800;
    names.forEach((nm, i) => { window.drawCard('evt_' + nm, one.getContext('2d'), 'idle', 0.4, 0, 0); x.drawImage(one, (i % cols) * 300 + 6, Math.floor(i / cols) * 470 + 10, 288, 450); }); return c.toDataURL('image/jpeg', 0.88); }, names);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64'));
  if (process.argv[3]) for (const nm of names) {
    const s = await p.evaluate(nm => { const N = 36, FW = 320, FH = 500, sheet = document.createElement('canvas'); sheet.width = FW * 6; sheet.height = FH * 6; const sx = sheet.getContext('2d'); const one = document.createElement('canvas'); one.width = 512; one.height = 800;
      for (let k = 0; k < N; k++) { window.drawCard('evt_' + nm, one.getContext('2d'), 'idle', k / N * Math.PI * 2, 0, Math.floor(k / 3) % 3); sx.drawImage(one, (k % 6) * FW, Math.floor(k / 6) * FH, FW, FH); } return sheet.toDataURL('image/png'); }, nm);
    fs.writeFileSync(path.join(process.argv[3], 'evt_' + nm + '.png'), Buffer.from(s.split(',')[1], 'base64'));
  }
  await b.close();
})();
