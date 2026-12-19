// « Le Grand Oubli » au bazar de Salem (demande de Loïc du 12 décembre, 23 h 17 : « dans le shop de Salem, permets de réduire son deck à
// 20 cartes en échange d'une somme d'argent » ; règles du fil cartes, ArcanaRun.Trim). L'article posé sur la troisième planche de
// l'armoire, à côté de la corbeille « OUBLIER une carte » :
//   grand_oubli   une liasse de cartes (les dos du jeu, Art/UI/carte_dos.png) ficelée de rouge, nœud dessus (150 x 150).
// Le trait vient de l'atelier des cinématiques (moteur.js, jamais modifié ici).
//   node oublikit.js <Resources/Ui>          (écrit aussi le .meta, copié sur celui de jouet_flamme.png, seulement pour un fichier nouveau)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, CINE = path.join(HERE, 'cinematiques'), UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const outU = process.argv[2];
if (!outU) { console.log('usage : node oublikit.js <Resources/Ui>'); process.exit(1); }

(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error') console.log(m.text()); });
  await p.setContent('<html><body style="margin:0"></body></html>');
  await p.addScriptTag({ path: path.join(CINE, 'moteur.js') });
  const dos = 'data:image/png;base64,' + fs.readFileSync(path.join(UNITY, 'Art/UI/carte_dos.png')).toString('base64');
  const files = await p.evaluate(async dos => {
    const im = new Image(); im.src = dos; await im.decode();
    const G = CN.G, { begin, shape, line, blob } = CN, res = {};
    const S = 2; // rendu en x 2
    const mk = (name, w, h, fn) => { const cv = CN.canvas(w * S, h * S), x = cv.getContext('2d'); x.scale(S, S); G.ctx = x; G.u = 1; G.amp = 1.1; G.step = 9; G.lwk = 0.86; fn(x); res[name] = cv.toDataURL('image/png'); };
    mk('grand_oubli', 150, 150, x => {
      // cinq cartes en tas, un peu de travers ; une ombre douce dessous
      x.fillStyle = 'rgba(21,19,26,0.28)'; x.beginPath(); x.ellipse(77, 134, 54, 9, 0, 0, Math.PI * 2); x.fill();
      const W = 70, H = 109, cards = [[-9, 4, -0.16], [8, 2, 0.13], [-3, -2, -0.06], [5, -4, 0.07], [0, -6, 0]];
      cards.forEach(([dx, dy, a], k) => {
        x.save(); x.translate(75 + dx, 74 + dy); x.rotate(a);
        x.drawImage(im, -W / 2, -H / 2, W, H);
        G.ctx = x; begin(3400 + k); shape([[-W / 2, -H / 2], [W / 2, -H / 2], [W / 2, H / 2], [-W / 2, H / 2]], null, 2.6);
        x.restore();
      });
      // la ficelle rouge, en croix autour du tas, et le nœud avec ses deux boucles
      G.ctx = x; begin(3410);
      const RED = '#c2412b', INK = '#15131a';
      line([[37, 70], [75, 66], [113, 71]], 5.5, INK, 0.5); line([[37, 70], [75, 66], [113, 71]], 3.4, RED, 0.5);
      line([[76, 17], [74, 66], [77, 129]], 5.5, INK, 0.5); line([[76, 17], [74, 66], [77, 129]], 3.4, RED, 0.5);
      blob(62, 58, 11, 7, RED, 2.2); blob(88, 58, 11, 7, RED, 2.2);
      blob(75, 66, 6, 6, RED, 2.2);
      line([[73, 70], [66, 88]], 3, RED, 0.6); line([[78, 70], [86, 90]], 3, RED, 0.6);
    });
    return res;
  }, dos);
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_flamme.png.meta'), 'utf8');
  for (const k in files) {
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, Buffer.from(files[k].split(',')[1], 'base64'));
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'image(s)');
})();
