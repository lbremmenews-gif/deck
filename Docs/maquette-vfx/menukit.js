// Exporte les pièces des menus (écran de démarrage, choix de la partie, choix du personnage).  node menukit.js <dossier UI> <dossier Decors>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const ui = process.argv[2], dec = process.argv[3]; fs.mkdirSync(ui, { recursive: true }); fs.mkdirSync(dec, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, U = window.inkUI, res = {};
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/png'); };
    const box = (x, r, x0, y0, x1, y1, fill, lw) => K.shape(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
    mk('D:fond_titre', 1920, 1080, x => U.titleScene(x, 0, { bare: true }));
    mk('titre_pupille', 88, 88, x => K.blob(x, K.rnd(905), 44, 44, 36, 36, K.INK, 0));
    ['rat', 'crapaud', 'hibou', 'serpent'].forEach(cls => {
      mk('D:lavis_' + cls, 1920, 1080, x => U.heroWash(x, cls));
      mk('vignette_' + cls, 132, 160, x => U.heroTile(x, K.rnd(960), cls, 66, 80, 112, 140, 'libre'));
    });
    mk('vignette_surbrillance', 152, 180, x => box(x, K.rnd(960), 10, 10, 142, 170, K.YELLOW, 5));
    mk('languette_retour', 190, 120, x => { x.translate(0, 60); U.edgeTab(x, K.rnd(951), -1, 0, K.RED, 'retour'); });
    mk('languette_valider', 190, 120, x => { x.translate(-1730, 60); U.edgeTab(x, K.rnd(951), 1, 0, K.GREEN, 'coche'); });
    mk('languette_suite', 190, 120, x => { x.translate(-1730, 60); U.edgeTab(x, K.rnd(951), 1, 0, K.RED, 'suite'); });
    mk('fiche_perso', 790, 430, x => K.shape(x, K.rnd(951), [[10, 12], [770, 6], [776, 416], [6, 422]], '#1d1a23', 0));
    mk('panneau_mode', 400, 640, x => box(x, K.rnd(925), 10, 10, 390, 630, K.CREAM, 6));
    mk('panneau_mode_survol', 424, 664, x => { box(x, K.rnd(925), 10, 10, 414, 654, K.YELLOW, 6); box(x, K.rnd(925), 22, 22, 402, 642, K.CREAM, 6); });
    mk('panneau_mode_image', 320, 300, x => box(x, K.rnd(926), 10, 10, 310, 290, '#e6dcc0', 4));
    return res;
  });
  let n = 0; for (const k in files) { const d = k.startsWith('D:'); fs.writeFileSync(path.join(d ? dec : ui, (d ? k.slice(2) : k) + '.png'), Buffer.from(files[k].split(',')[1], 'base64')); n++; }
  console.log(n, 'images'); await b.close();
})();
