// Un film des réseaux (la bannière animée de YouTube), image par image, puis encodé par ffmpeg.
//   node film.js planche <nom> "0.5,1.6,2.8" [sortie.jpg]     quelques instants, en secondes, côte à côte
//   node film.js <nom> <sortie.mp4>                           LANGUE=en|fr (en par défaut), MAINS=4 (navigateurs en parallèle)
const fs = require('fs'), os = require('os'), path = require('path'), { spawnSync } = require('child_process'), atelier = require('./atelier.js');
const LANGUE = process.env.LANGUE || 'en', MAINS = +(process.env.MAINS || 4);

(async () => {
  if (process.argv[2] === 'planche') {
    const [nom, instants, sortie] = process.argv.slice(3), { b, p } = await atelier(LANGUE);
    try {
      const d = await p.evaluate(async ([nom, ts]) => {
        const F = RS.films[nom], w = 960, h = Math.round(w * F.h / F.w), cols = 3, cv = CN.canvas(cols * w, Math.ceil(ts.length / cols) * h), c = cv.getContext('2d');
        for (let i = 0; i < ts.length; i++) { const im = new Image(); im.src = RS.image(nom, Math.round(ts[i] * F.ips)); await im.decode(); c.drawImage(im, i % cols * w, Math.floor(i / cols) * h, w, h); }
        return cv.toDataURL('image/jpeg', 0.88);
      }, [nom, instants.split(',').map(Number)]);
      fs.writeFileSync(sortie || 'planche.jpg', Buffer.from(d.split(',')[1], 'base64'));
    } finally { await b.close(); }
    return;
  }
  const [nom, sortie] = process.argv.slice(2), dossier = fs.mkdtempSync(path.join(os.tmpdir(), 'film-'));
  let n, ips;
  await Promise.all([...Array(MAINS).keys()].map(async main => {
    const { b, p } = await atelier(LANGUE);
    try {
      const F = await p.evaluate(nom => ({ duree: RS.films[nom].duree, ips: RS.films[nom].ips }), nom);
      n = F.duree * F.ips; ips = F.ips;
      for (let f = main; f < n; f += MAINS) {
        const d = await p.evaluate(([nom, f]) => RS.image(nom, f), [nom, f]);
        fs.writeFileSync(path.join(dossier, `${String(f).padStart(5, '0')}.jpg`), Buffer.from(d.split(',')[1], 'base64'));
      }
    } finally { await b.close(); }
  }));
  const r = spawnSync('ffmpeg', ['-y', '-loglevel', 'error', '-framerate', String(ips), '-i', path.join(dossier, '%05d.jpg'), '-c:v', 'libx264', '-preset', 'medium', '-crf', '15', '-pix_fmt', 'yuv420p', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-vf', 'scale=in_range=pc:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709', '-movflags', '+faststart', sortie], { stdio: 'inherit' });
  fs.rmSync(dossier, { recursive: true });
  if (r.status) process.exit(r.status);
  console.log(`${sortie}  ${n} images  ${(fs.statSync(sortie).size / 1048576).toFixed(1)} Mo`);
})();
