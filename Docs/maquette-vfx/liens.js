// Repères des anges qui désignent un héros, et dessins des coups d'ange qui n'avaient qu'un « ? » (Loïc, 11 décembre :
// « un symbole avec un cœur ou un portrait cœur de celui qu'il choisit », « on ne comprend pas ce que va faire le boss »).
//   node liens.js <dossier>           exporte les PNG (fond transparent) pour Unity/Assets/_Project/Resources/Ui
// Les médaillons avec le portrait de chaque héros (lien_coeur_<héros>, lien_rond_<héros>) sont faits ensuite par liens_portraits.py.
// lien_<forme>_fond : la silhouette pleine (sert de masque au portrait du héros) ; lien_<forme>_trait : son contour, posé par-dessus.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, U = window.inkUI, res = {};
    const { CREAM, RED, BLUE, YELLOW, GREEN, INK } = K;
    const GREY = '#9aa3ad', TIN = '#b9c2c4', DARK = '#3a3640';
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/png'); };
    const scale = (pts, k) => pts.map(([x, y]) => [x * k, y * k]);
    // ---------- les silhouettes (boîte de ±50) ----------
    const HEART = [[0, -20], [12, -38], [30, -44], [46, -32], [48, -8], [30, 18], [0, 46], [-30, 18], [-48, -8], [-46, -32], [-30, -44], [-12, -38]];
    const ROUND = K.ellipsePts(0, 0, 44, 44, 28);
    const SHAPES = {
      coeur: { fond: (c, r) => K.shape(c, r, HEART, CREAM, 0), trait: (c, r, r2) => { K.line(c, r2, scale(HEART, 0.84).concat([scale(HEART, 0.84)[0]]), 9, RED, 1); K.shape(c, r, HEART, null, 7); } },
      rond: { fond: (c, r) => K.shape(c, r, ROUND, CREAM, 0), trait: (c, r, r2) => { K.line(c, r2, scale(ROUND, 0.88).concat([scale(ROUND, 0.88)[0]]), 6, YELLOW, 1); K.shape(c, r, ROUND, null, 7); } },
    };
    Object.keys(SHAPES).forEach((k, i) => {
      mk('lien_' + k + '_fond', 160, 160, x => U.at(x, 80, 80, 1.5, () => SHAPES[k].fond(x, K.rnd(41 + i))));
      mk('lien_' + k + '_trait', 160, 160, x => U.at(x, 80, 80, 1.5, () => SHAPES[k].trait(x, K.rnd(41 + i), K.rnd(77 + i))));
    });
    // ---------- les pictos (boîte de ±50) ----------
    const G = {
      // le miroir d'un Reflet : une glace ovale à manche
      miroir: (c, r) => { K.shape(c, r, [[-7, 18], [7, 18], [9, 46], [-9, 46]], YELLOW, 5); K.blob(c, r, 0, -12, 30, 34, YELLOW, 6); K.blob(c, r, 0, -12, 20, 24, '#cfe3ea', 4); K.line(c, r, [[-8, -24], [4, -30]], 4, CREAM, 1); K.line(c, r, [[-10, -12], [-4, -16]], 3, CREAM, 1); },
      // l'écho : une bouche ouverte et trois ondes qui en partent
      echo: (c, r) => { K.blob(c, r, -26, 0, 16, 20, RED, 6); K.blob(c, r, -26, 0, 7, 10, DARK, 0); [[-2, 16], [16, 28], [34, 40]].forEach(([x, h]) => K.line(c, r, [[x, -h], [x + 10, -h * 0.5], [x + 13, 0], [x + 10, h * 0.5], [x, h]], 6, INK, 1)); },
      // attend : un sablier
      attend: (c, r) => { K.shape(c, r, [[-30, -44], [30, -44], [30, -36], [6, 0], [30, 36], [30, 44], [-30, 44], [-30, 36], [-6, 0], [-30, -36]], CREAM, 6); K.shape(c, r, [[-18, -32], [18, -32], [2, -6], [-2, -6]], YELLOW, 0); K.shape(c, r, [[-2, 6], [2, 6], [20, 36], [-20, 36]], YELLOW, 0); K.line(c, r, [[-36, -44], [36, -44]], 7, INK, 1); K.line(c, r, [[-36, 44], [36, 44]], 7, INK, 1); },
      // écluse : un mur entre un héros et les autres (le même dessin que l'état « Isolé »)
      ecluse: (c, r) => { K.blob(c, r, -30, 6, 13, 13, CREAM, 5); K.shape(c, r, [[-8, -44], [8, -44], [8, 44], [-8, 44]], GREY, 6); K.line(c, r, [[-8, -14], [8, -14]], 3, INK, 0); K.line(c, r, [[-8, 14], [8, 14]], 3, INK, 0); K.blob(c, r, 30, -8, 9, 9, CREAM, 4); K.blob(c, r, 32, 18, 9, 9, CREAM, 4); },
      // projecteur : une lampe en haut à gauche, son cône jaune qui tombe
      projecteur: (c, r) => { K.shape(c, r, [[-16, -22], [44, 44], [-28, 44]], YELLOW, 5); K.grp(c, -22, -30, -0.7, 0, 0, 1, 1, () => { K.shape(c, r, [[-16, -12], [14, -16], [18, 12], [-16, 10]], DARK, 5); K.shape(c, r, [[-26, -6], [-16, -8], [-16, 6], [-26, 4]], GREY, 4); }); },
      // tampon : le tampon de bois et, dessous, sa marque rouge
      tampon: (c, r) => { K.shape(c, r, [[-10, -46], [10, -46], [12, -14], [-12, -14]], YELLOW, 5); K.shape(c, r, [[-30, -14], [30, -14], [34, 8], [-34, 8]], YELLOW, 6); K.shape(c, r, [[-34, 22], [34, 22], [34, 44], [-34, 44]], null, 0); K.line(c, r, [[-34, 24], [34, 24], [34, 44], [-34, 44], [-34, 24]], 6, RED, 1); K.line(c, r, [[-20, 34], [20, 34]], 6, RED, 1); },
      // rature : une carte barrée d'un trait rouge
      rature: (c, r) => { K.grp(c, 0, 0, -0.12, 0, 0, 1, 1, () => { K.shape(c, r, [[-28, -42], [28, -42], [28, 42], [-28, 42]], CREAM, 6); K.line(c, r, [[-16, -24], [16, -24]], 4, INK, 1); K.line(c, r, [[-16, -8], [16, -8]], 4, INK, 1); K.line(c, r, [[-16, 8], [8, 8]], 4, INK, 1); }); K.line(c, r, [[-44, 30], [-12, 6], [10, 14], [44, -22]], 10, RED, 1); },
      // braise : un charbon noir, rouge et jaune au cœur, deux étincelles
      braise: (c, r) => { K.shape(c, r, [[-38, 12], [-24, -14], [2, -22], [30, -10], [40, 16], [22, 38], [-14, 40]], DARK, 6); K.shape(c, r, [[-18, 14], [-6, -4], [14, -6], [24, 14], [10, 26], [-8, 26]], RED, 0); K.shape(c, r, [[-6, 14], [2, 4], [12, 10], [6, 20]], YELLOW, 0); K.line(c, r, [[-20, -30], [-16, -42]], 5, RED, 1); K.line(c, r, [[14, -34], [20, -46]], 5, RED, 1); K.line(c, r, [[-2, -34], [-2, -40]], 4, YELLOW, 1); },
      // appel : une cloche qu'on sonne
      appel: (c, r) => { K.shape(c, r, [[-6, -44], [6, -44], [8, -34], [-8, -34]], YELLOW, 5); K.shape(c, r, [[-14, -34], [14, -34], [26, -8], [30, 22], [40, 32], [-40, 32], [-30, 22], [-26, -8]], YELLOW, 6); K.blob(c, r, 0, 38, 9, 8, RED, 5); K.line(c, r, [[44, -30], [52, -40]], 5, INK, 1); K.line(c, r, [[48, -10], [58, -12]], 5, INK, 1); K.line(c, r, [[-44, -30], [-52, -40]], 5, INK, 1); K.line(c, r, [[-48, -10], [-58, -12]], 5, INK, 1); },
      // index : une main, l'index tendu vers le bas
      index: (c, r) => { K.shape(c, r, [[-30, -44], [26, -44], [30, -10], [-26, -6]], CREAM, 6); K.shape(c, r, [[-24, -8], [-6, -8], [-8, 44], [-22, 44]], CREAM, 6); K.line(c, r, [[-4, -8], [-2, 10], [8, 10], [8, -8]], 5, INK, 1); K.line(c, r, [[8, -8], [10, 8], [19, 8], [19, -10]], 5, INK, 1); K.shape(c, r, [[26, -34], [42, -28], [40, -10], [28, -12]], CREAM, 5); K.shape(c, r, [[-30, -52], [28, -52], [28, -42], [-30, -42]], BLUE, 5); },
    };
    Object.keys(G).forEach((k, i) => mk('picto_' + k, 128, 128, x => U.at(x, 64, 64, 1.05, () => G[k](x, K.rnd(17 + i)))));
    return res;
  }).catch(e => { console.log('ERR', e.message); return {}; });
  for (const k of Object.keys(files)) fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(files[k].split(',')[1], 'base64'));
  console.log(Object.keys(files).length + ' images');
  await b.close();
})();
