// node fightdecor.js <dossier des planches> [dossier de contrôle] : une planche en boucle par combat (decor_combat_ch1_a.png ...),
// fond transparent, 12 images de 960 x 540 (4 colonnes, 3 lignes), à jouer à 6 images par seconde.
// Avec un dossier de contrôle : une image par chapitre (les cinq décors posés sur du papier) pour juger à l'œil.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'ui.js', 'decors.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const dir = process.argv[2], ctl = process.argv[3]; fs.mkdirSync(dir, { recursive: true }); if (ctl) fs.mkdirSync(ctl, { recursive: true });
  const ids = await p.evaluate(() => window.inkUI.fightDecorIds);
  const only = process.argv[4];
  for (const id of ids) {
    if (only && !id.startsWith(only)) continue;
    const d = await p.evaluate((id) => { const c = document.createElement('canvas'); c.width = 960 * 4; c.height = 540 * 3; const ctx = c.getContext('2d');
      for (let k = 0; k < 12; k++) { ctx.save(); ctx.beginPath(); ctx.rect((k % 4) * 960, Math.floor(k / 4) * 540, 960, 540); ctx.clip(); ctx.translate((k % 4) * 960, Math.floor(k / 4) * 540); ctx.scale(0.5, 0.5); window.inkUI.fightDecor(ctx, id, k / 12, k % 3); ctx.restore(); }
      return c.toDataURL('image/png'); }, id);
    fs.writeFileSync(path.join(dir, 'decor_combat_' + id + '.png'), Buffer.from(d.split(',')[1], 'base64'));
  }
  if (ctl) for (let ch = 1; ch <= 6; ch++) {
    if (only && !('ch' + ch).startsWith(only.slice(0, 3))) continue;
    const d = await p.evaluate((ch) => { const c = document.createElement('canvas'); c.width = 1920; c.height = 1620; const ctx = c.getContext('2d');
      ['a', 'b', 'c', 'elite', 'boss'].forEach((s, i) => { ctx.save(); ctx.translate((i % 2) * 960, Math.floor(i / 2) * 540); ctx.beginPath(); ctx.rect(0, 0, 960, 540); ctx.clip(); ctx.scale(0.5, 0.5);
        ctx.fillStyle = '#efe6cf'; ctx.fillRect(0, 0, 1920, 1080); ctx.fillStyle = '#2a2530'; ctx.fillRect(0, 760, 1920, 320);
        window.inkUI.fightDecor(ctx, 'ch' + ch + '_' + s, 0.2, 0);
        ctx.globalAlpha = 0.25; ctx.fillStyle = '#1b1a22'; [200, 400, 600, 800].forEach(x => ctx.fillRect(x - 50, 520, 100, 180)); [1250, 1500, 1750].forEach(x => ctx.fillRect(x - 70, 440, 140, 260));
        ctx.globalAlpha = 1; ctx.fillStyle = '#b3261e'; ctx.font = 'bold 30px Georgia'; ctx.fillText('ch' + ch + '_' + s, 30, 50); ctx.restore(); });
      return c.toDataURL('image/jpeg', 0.88); }, ch);
    fs.writeFileSync(path.join(ctl, 'controle_ch' + ch + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close();
})();
