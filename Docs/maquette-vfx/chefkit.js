// « Qui sera Chef ? » sur la page de droite de la carte (Loïc, 13 décembre, 0 h 15, sur la capture de l'élection : « c'est vraiment
// laid, rends ça beau »). Les cartes des quatre héros y sont debout sur le sol ocre de l'intro, comme au tribunal (livrekit.js, salle_tribunal).
// Cet outil tire de l'atelier des cinématiques (Docs/maquette-vfx/cinematiques, jamais modifié ici) les pièces qui manquent :
//   sol_chef   le sol ocre sous les cartes (940 x 170 ; le sol lui-même va de x 17 à 923 et de y 16 à 154), même dessin que celui du tribunal ;
//   sabot_reste, sabot_parti   le compte des sabotages du possédé en bas de la page (40 x 40) : goutte de cire rouge, rond vide barré.
// La couronne (picto_couronne), ses rayons (scene_couronnement_rayons), le bulletin plié (bulletin) et les marques à l'encre (pagekit.js)
// existent déjà.
//   node chefkit.js <Resources/Ui>          (écrit aussi le .meta, copié sur celui de jouet_flamme.png, seulement pour un fichier nouveau)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, CINE = path.join(HERE, 'cinematiques');
const outU = process.argv[2];
if (!outU) { console.log('usage : node chefkit.js <Resources/Ui>'); process.exit(1); }

(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error') console.log(m.text()); });
  await p.setContent('<html><body style="margin:0"></body></html>');
  for (const f of ['moteur.js']) await p.addScriptTag({ path: path.join(CINE, f) });
  const files = await p.evaluate(() => {
    const G = CN.G, { begin, shape } = CN, res = {};
    const mk = (name, w, h, fn) => { const cv = CN.canvas(w, h), x = cv.getContext('2d'); G.ctx = x; G.u = 1; G.amp = 1.3; G.step = 11; G.lwk = 0.86; fn(x); res[name] = cv.toDataURL('image/png'); };
    // le sol ocre des héros : le même que livrekit.js (K.ground de l'intro, bords calmes pour que les noms s'écrivent dessus)
    const sol = (x0, x1, y0, y1, seed, rows) => {
      begin(seed); const n = Math.max(3, Math.round((x1 - x0) / 230)), top = [], bot = [];
      for (let i = 0; i <= n; i++) { const px = x0 + (x1 - x0) * i / n; top.push([px, y0 + (i % 2 ? -6 : 5)]); bot.push([px, y1 + (i % 2 ? 5 : -4)]); }
      shape(top.concat(bot.reverse()), '#e3b54a', 5);
      (rows || []).forEach(y => CN.hatch(x0 + 50, y, x1 - 50, y + 7, Math.round((x1 - x0) / 46), 24, 0.5, 2.2));
    };
    // les hachures passent sous les pieds des cartes (y 60 dans la pièce), les noms s'écrivent dessous sur l'ocre uni
    mk('sol_chef', 940, 170, x => sol(17, 923, 16, 154, 3311, [52]));
    // le compte des sabotages du possédé, vu de toute la table : une goutte de cire rouge par sabotage qui lui reste, un rond vide
    // par sabotage parti. Les mêmes pour tous : on ne sait jamais lequel est parti (règle du 10 décembre).
    const { blob, line } = CN;
    mk('sabot_reste', 40, 40, x => { begin(3321); blob(20, 21, 14, 13, '#c2412b', 3); blob(16, 17, 4, 3, 'rgba(255,236,214,0.55)', 0); });
    mk('sabot_parti', 40, 40, x => { begin(3322); blob(20, 21, 13, 12, null, 2.2); line([[11, 30], [29, 12]], 2.2, '#15131a', 0.4); });
    return res;
  });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_flamme.png.meta'), 'utf8');
  for (const k in files) {
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, Buffer.from(files[k].split(',')[1], 'base64'));
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'image(s)');
})();
