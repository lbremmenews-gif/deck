// node combatdecor.js <dossier> [capture.png] : planche en boucle du décor de combat de chaque chapitre (fond transparent),
// 24 images de 960 x 540 (4 colonnes, 6 lignes), 12 images par seconde. Avec une capture du jeu : image de contrôle, décor posé dessus.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const dir = process.argv[2]; fs.mkdirSync(dir, { recursive: true });
  const shot = process.argv[3] ? 'data:image/png;base64,' + fs.readFileSync(process.argv[3]).toString('base64') : null;
  for (const place of ['echelle', 'firmament', 'jardin', 'mer', 'cite', 'salem']) {
    const d = await p.evaluate((place) => { const c = document.createElement('canvas'); c.width = 960 * 4; c.height = 540 * 6; const ctx = c.getContext('2d');
      for (let k = 0; k < 24; k++) { ctx.save(); ctx.beginPath(); ctx.rect((k % 4) * 960, Math.floor(k / 4) * 540, 960, 540); ctx.clip(); ctx.translate((k % 4) * 960, Math.floor(k / 4) * 540); ctx.scale(0.5, 0.5); window.inkUI.combatDecor(ctx, place, k / 24, Math.floor(k / 4) % 3); ctx.restore(); }
      return c.toDataURL('image/png'); }, place);
    fs.writeFileSync(path.join(dir, 'decor_combat_' + place + '.png'), Buffer.from(d.split(',')[1], 'base64'));
    if (shot) { const d2 = await p.evaluate(async ([place, shot]) => { const img = new Image(); img.src = shot; await img.decode(); const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const ctx = c.getContext('2d'); ctx.drawImage(img, 0, 0, 1920, 1080); ctx.globalCompositeOperation = 'multiply'; window.inkUI.combatDecor(ctx, place, 0.2, 0); return c.toDataURL('image/jpeg', 0.85); }, [place, shot]);
      fs.writeFileSync(path.join(dir, 'controle_' + place + '.jpg'), Buffer.from(d2.split(',')[1], 'base64')); }
  }
  await b.close();
})();
