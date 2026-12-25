// Les images des réseaux (YouTube, X, Bluesky), dessinées en code avec les héros, l'œil et les lettres du trailer.
//   node reseaux.js liste                               les images possibles
//   node reseaux.js <nom,nom|tout> [dossier de sortie]  LANGUE=en|fr (en par défaut), FORMAT=png|jpg
// La photo de profil vient de Docs/maquette-vfx/steam.js : node steam.js <sortie> photo_de_profil_1024
const fs = require('fs'), path = require('path'), atelier = require('./atelier.js');
const LANGUE = process.env.LANGUE || 'en', FORMAT = process.env.FORMAT || 'png';

(async () => {
  const [quoi, dossier] = process.argv.slice(2), sortie = dossier || path.join(__dirname, 'out');
  const { b, p } = await atelier(LANGUE);
  try {
    const images = await p.evaluate(() => Object.entries(RS.images).map(([nom, i]) => ({ nom, w: i.w, h: i.h, langue: i.langue !== false })));
    if (!quoi || quoi === 'liste') return images.forEach(i => console.log(`${i.nom}  ${i.w} x ${i.h}`));
    fs.mkdirSync(sortie, { recursive: true });
    for (const i of images) {
      if (quoi !== 'tout' && !quoi.split(',').includes(i.nom)) continue;
      const donnees = await p.evaluate(([nom, format]) => RS.rend(nom, format), [i.nom, FORMAT]);
      const f = path.join(sortie, `${i.nom}${i.langue ? '-' + LANGUE.toUpperCase() : ''}-${i.w}x${i.h}.${FORMAT}`);
      fs.writeFileSync(f, Buffer.from(donnees.split(',')[1], 'base64'));
      console.log(`${f}  ${(fs.statSync(f).size / 1024).toFixed(0)} Ko`);
    }
  } finally { await b.close(); }
})();
