// Les noms écrits au bas des cartes (héros, anges, événements), dans la langue de LANGUE : une étiquette par nom et par taille.
//   LANGUE=en node -r ./traduire.js cartes.js <dossier de sortie>
// Quatre tailles : 512 (cartes fixes, 512 x 800), 384 (planches flip_*, 384 x 600 par image), 320 (planches evt_*, 320 x 500), 256 (visage_*, 256 x 400).
// L'étiquette est la même sur les 54 images d'une planche et sur toutes les tenues d'un héros (fez, bicorne, démon, prison, forge, robots) : refaire.py la repose partout.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const ZONES = { 512: [48, 692, 416, 60], 384: [36, 520, 312, 44], 320: [32, 436, 256, 32], 256: [24, 348, 208, 28] };   // au milieu de l'étiquette, sans toucher à ses traits ; multiples de 4
(async () => {
  const out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>'); await p.addScriptTag({ path: path.resolve(__dirname, '../../../maquette-vfx/cards.js') });
  const names = await p.evaluate(() => window.cardNames.concat(window.eventNames.concat(window.extraPlaces || []).map(n => 'evt_' + n)));
  const files = await p.evaluate(([names, zones]) => {
    const o = [], cv = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
    for (const n of new Set(names)) {
      const one = cv(512, 800); window.drawCard(n, one.getContext('2d'), 'idle', 0, 0, 0);
      const planche = cv(384, 600); planche.getContext('2d').drawImage(one, 0, 0, 384, 600);
      for (const k in zones) {
        const [x, y, w, h] = zones[k], f = cv(+k, +k * 1.5625), g = f.getContext('2d'), s = cv(w, h);
        if (+k === 256) g.imageSmoothingQuality = 'high'; g.drawImage(+k === 256 ? planche : one, 0, 0, f.width, f.height);   // visages.js part de la planche
        s.getContext('2d').drawImage(f, -x, -y); o.push([n + '_' + k, s.toDataURL('image/png')]);
      }
    }
    return o;
  }, [names, ZONES]);
  // les deux phrases de la cinématique du possédé (Art/Cinematics/texte_*.png, blanches sur du vide ; le nuanceur Possession les écrit à l'encre)
  files.push(...await p.evaluate(async phrases => {
    const o = [];
    for (const n in phrases) {
      const c = document.createElement('canvas'); c.width = 2048; c.height = 128; const x = c.getContext('2d');
      x.fillStyle = '#fff'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = 'bold 76px Georgia, "DejaVu Serif", serif'; x.letterSpacing = '14px';
      x.fillText(phrases[n], 1024, 66); o.push([n, c.toDataURL('image/png')]);
    }
    return o;
  }, { texte_sort: 'LE SORT EST TOMBÉ SUR TOI', texte_loyal: "L'UN DE VOUS N'EST PLUS SEUL" }));
  for (const [n, d] of files) fs.writeFileSync(path.join(out, n + '.png'), Buffer.from(d.split(',')[1], 'base64'));
  console.log((files.length - 2) / 4 + ' étiquettes'); await b.close();
})();
