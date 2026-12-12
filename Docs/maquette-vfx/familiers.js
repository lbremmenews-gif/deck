// Les familiers du Serpent, animés (familiersanim.js) : une planche par bête pour Unity, et des planches de contrôle.
// node familiers.js <dossier Resources/Familiers|-> [contact.png] [bêtes séparées par des virgules] [gestes séparés par des virgules] [taille d'une case]
//   planche_<id>.png : 2048 × 2048, 8 × 8 images de 256 × 256 (ligne par ligne depuis le haut à gauche), fond transparent, sol en y = 226.
//   Gestes : repos 0–15 (boucle), arrive 16–27, mord 28–37 (claque à 33), touche 38–43, nourri 44–51, mort 52–63 (finit vide). 12 images/s.
//   contact.png : chaque geste de chaque bête sur une ligne, sur papier, avec son nom (pour vérifier à l'œil).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error') console.log('CONSOLE', m.text()); });
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'familiersanim.js') });
  const out = process.argv[2] && process.argv[2] !== '-' ? process.argv[2] : null;
  const only = process.argv[4] ? process.argv[4].split(',') : null;
  const names = (await p.evaluate(() => window.famAnim.names)).filter(n => !only || only.indexOf(n) >= 0);
  if (out) {
    fs.mkdirSync(out, { recursive: true });
    for (const n of names) {
      const d = await p.evaluate(n => { const A = window.famAnim, c = document.createElement('canvas'); c.width = A.frame * A.cols; c.height = A.frame * A.rows; const x = c.getContext('2d');
        for (let i = 0; i < A.cols * A.rows; i++) { x.save(); x.translate((i % A.cols) * A.frame, Math.floor(i / A.cols) * A.frame); x.beginPath(); x.rect(0, 0, A.frame, A.frame); x.clip(); A.drawIndex(x, n, i); x.restore(); }
        return c.toDataURL('image/png'); }, n);
      fs.writeFileSync(path.join(out, 'planche_' + n + '.png'), Buffer.from(d.split(',')[1], 'base64'));
    }
  }
  if (process.argv[3]) {
    const clips = process.argv[5] ? process.argv[5].split(',') : null, cell = +(process.argv[6] || 128);
    const d = await p.evaluate(([names, clips, cell]) => { const A = window.famAnim, ks = Object.keys(A.clips).filter(k => !clips || clips.indexOf(k) >= 0);
      const rows = []; names.forEach(n => ks.forEach(k => rows.push([n, k])));
      const c = document.createElement('canvas'); c.width = 16 * cell + 110; c.height = rows.length * cell; const x = c.getContext('2d');
      x.fillStyle = '#efe6d2'; x.fillRect(0, 0, c.width, c.height);
      rows.forEach(([n, k], j) => { const [s, len] = A.clips[k];
        x.fillStyle = '#15131a'; x.font = 'bold 15px sans-serif'; x.fillText(n, 6, j * cell + 20); x.font = '14px sans-serif'; x.fillText(k + (k === 'mord' ? ' (claque : ' + A.impact + ')' : ''), 6, j * cell + 40);
        for (let f = 0; f < len; f++) { x.save(); x.translate(110 + f * cell, j * cell); x.strokeStyle = 'rgba(0,0,0,0.12)'; x.strokeRect(0.5, 0.5, cell - 1, cell - 1); x.beginPath(); x.rect(0, 0, cell, cell); x.clip(); x.scale(cell / A.frame, cell / A.frame); A.draw(x, n, k, f); x.restore(); x.fillStyle = 'rgba(0,0,0,0.45)'; x.font = '11px sans-serif'; x.fillText(String(f), 110 + f * cell + 4, j * cell + cell - 5); } });
      return c.toDataURL('image/png'); }, [names, clips, cell]);
    fs.writeFileSync(process.argv[3], Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close(); console.log(names.length + ' familiers');
})();
