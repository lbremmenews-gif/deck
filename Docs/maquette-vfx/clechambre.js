// La clé de chambre du Carole Hotel, article « Une nuit de plus » du comptoir.  node clechambre.js <dossier UI>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const ui = process.argv[2]; fs.mkdirSync(ui, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const data = await p.evaluate(() => {
    const K = window.inkKit, c = document.createElement('canvas'); c.width = 200; c.height = 200; const x = c.getContext('2d');
    const r = K.rnd(1313);
    // la tige et ses dents, en laiton
    K.shape(x, r, [[84, 74], [160, 150], [150, 160], [74, 84]], K.YELLOW, 4.5);
    K.shape(x, r, [[136, 146], [150, 132], [162, 144], [148, 158]], K.YELLOW, 4);
    K.shape(x, r, [[120, 130], [130, 120], [140, 130], [130, 140]], K.YELLOW, 4);
    // l'anneau
    K.ring(x, r, 64, 64, 34, 34, 17, 17, K.YELLOW, 5);
    // la cordelette et la plaque de bois, avec un cœur rouge
    K.line(x, r, [[44, 88], [40, 106], [44, 120]], 3.5, K.INK, 1.2);
    K.shape(x, r, [[44, 118], [72, 146], [44, 190], [16, 146]], K.CREAM, 4.5);
    K.blob(x, r, 37, 146, 9, 9, K.RED, 0); K.blob(x, r, 51, 146, 9, 9, K.RED, 0);
    K.shape(x, r, [[29, 150], [59, 150], [44, 168]], K.RED, 0);
    return c.toDataURL('image/png');
  });
  fs.writeFileSync(path.join(ui, 'cle_chambre.png'), Buffer.from(data.split(',')[1], 'base64'));
  console.log('cle_chambre.png'); await b.close();
})();
