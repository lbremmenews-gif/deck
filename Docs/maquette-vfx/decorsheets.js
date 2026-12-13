// node decorsheets.js <dossier> : planche en boucle du décor de chaque carte de chapitre, sur fond transparent.
// 24 images de 876 x 464 (4 colonnes, 6 lignes), 12 images par seconde, boucle de 2 s.
// Le décor couvre la zone 84,78 à 1836,1006 de l'écran 1920 x 1080 (l'intérieur du cadre de la carte).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const dir = process.argv[2]; fs.mkdirSync(dir, { recursive: true });
  for (const place of ['echelle', 'firmament', 'jardin', 'mer', 'cite', 'salem']) {
    const d = await p.evaluate((place) => { const c = document.createElement('canvas'); c.width = 876 * 4; c.height = 464 * 6; const ctx = c.getContext('2d');
      for (let k = 0; k < 24; k++) { ctx.save(); ctx.beginPath(); ctx.rect((k % 4) * 876, Math.floor(k / 4) * 464, 876, 464); ctx.clip(); ctx.translate((k % 4) * 876, Math.floor(k / 4) * 464); ctx.scale(0.5, 0.5); ctx.translate(-84, -78); window.inkUI.chapterDecor(ctx, place, k / 24, Math.floor(k / 4) % 3); ctx.restore(); }
      return c.toDataURL('image/png'); }, place);
    fs.writeFileSync(path.join(dir, 'decor_carte_' + place + '.png'), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close();
})();
