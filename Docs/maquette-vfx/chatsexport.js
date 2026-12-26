// node chatsexport.js <dossier des images> <fichier des yeux> [ids] : la version chat de chaque carte (<id>.png, 486 x 336, comme CardArt), et la
// table des yeux (yeux.txt) que le jeu lit pour poser des pupilles qui suivent la souris. Une ligne par carte :
//   <id> TAB <œil>;<œil>...    œil = x y r iris poil trait large tête [x1 y1 x2 y2 épaisseur du sourcil]    repère 324 x 224, y vers le bas
// Ensuite, comme pour toute illustration : python3 outils/fonddecarte.py - <dossier>/*.png
// node chatsexport.js --oreille <dossier> : l'oreille de papier qui dépasse d'une carte de la main et de la table (chat_oreille.png, l'autre est son reflet).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const oreille = process.argv[2] === '--oreille', [out, table, seuls] = process.argv.slice(oreille ? 3 : 2), k = 1.5;
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => { console.log('ERR', e.message); process.exitCode = 1; });
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'familiersanim.js', 'cardart.js', 'cardchats.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  if (oreille) {
    const d = await p.evaluate(() => {
      const K = window.inkKit, c = document.createElement('canvas'); c.width = 128; c.height = 112; const x = c.getContext('2d'), r = K.rnd(9);
      K.shape(x, r, [[10, 112], [16, 60], [30, 9], [76, 46], [116, 88], [118, 112]], K.CREAM, 7);
      K.shape(x, r, [[32, 104], [34, 64], [41, 34], [70, 62], [90, 96], [90, 104]], '#e7a08c', 0);
      return c.toDataURL('image/png');
    });
    fs.mkdirSync(out, { recursive: true }); fs.writeFileSync(path.join(out, 'chat_oreille.png'), Buffer.from(d.split(',')[1], 'base64')); await b.close(); return;
  }
  const tout = await p.evaluate(() => window.cardArtNames), names = seuls ? seuls.split(',') : tout, lignes = [];
  fs.mkdirSync(out, { recursive: true });
  for (const n of names) {
    const d = await p.evaluate(([n, k]) => { const c = document.createElement('canvas'); c.width = 324 * k; c.height = 224 * k; const x = c.getContext('2d'); x.scale(k, k); window.drawCatArt(x, n); return { png: c.toDataURL('image/png'), yeux: window.catEyes(n) }; }, [n, k]);
    fs.writeFileSync(path.join(out, n + '.png'), Buffer.from(d.png.split(',')[1], 'base64'));
    if (d.yeux.length) lignes.push(n + '\t' + d.yeux.map(o => [o.x, o.y, o.r, o.iris.slice(1), o.poil.slice(1), o.trait.slice(1), o.large, o.tete].concat(o.sourcil || []).join(' ')).join(';'));
  }
  if (table && table !== '-') fs.writeFileSync(table, lignes.join('\n') + '\n');
  await b.close(); console.log(names.length + ' cartes, ' + lignes.length + ' avec des yeux vivants');
})();
