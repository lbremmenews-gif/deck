// node strikesheet.js <dossier de sortie|-> [contact.jpg] [noms] [carte visée] [images] : une planche 4 x 4 (16 images de 640 x 800) par coup, coup_<nom>.png ;
// et une planche contact (une ligne par coup, posé sur une carte de héros) pour vérifier. « anges » à la place des noms : les coups de strikesanges.js.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'strikes.js', 'strikesanges.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const arg = process.argv[4] && process.argv[4] !== '-' ? process.argv[4] : null, victim = process.argv[5] || 'hibou';
  const only = arg === 'anges' ? await p.evaluate(() => window.strikeSoft) : arg ? arg.split(',') : null;
  const names = (await p.evaluate(() => window.strikeNames)).filter(n => !only || only.indexOf(n) >= 0);
  // une image du coup ; bords fondus pour les coups propres aux anges (sinon coupés net sur la carte du voisin)
  await p.evaluate(() => { const o = document.createElement('canvas'); o.width = 640; o.height = 800; const x = o.getContext('2d');
    window.strikeCell = (n, f) => { x.globalCompositeOperation = 'source-over'; x.clearRect(0, 0, 640, 800); window.drawStrike(x, n, f);
      if (window.strikeSoft.indexOf(n) >= 0) { x.globalCompositeOperation = 'destination-in'; const h = x.createLinearGradient(0, 0, 640, 0); [[0, 0], [0.045, 1], [0.955, 1], [1, 0]].forEach(q => h.addColorStop(q[0], 'rgba(0,0,0,' + q[1] + ')')); x.fillStyle = h; x.fillRect(0, 0, 640, 800);
        const v = x.createLinearGradient(0, 0, 0, 800); [[0, 0], [0.06, 1], [0.965, 1], [1, 0]].forEach(q => v.addColorStop(q[0], 'rgba(0,0,0,' + q[1] + ')')); x.fillStyle = v; x.fillRect(0, 0, 640, 800); }
      return o; }; });
  if (process.argv[2] && process.argv[2] !== '-') { fs.mkdirSync(process.argv[2], { recursive: true });
    for (const n of names) { const d = await p.evaluate(n => { const c = document.createElement('canvas'); c.width = 2560; c.height = 3200; const x = c.getContext('2d'); for (let f = 0; f < 16; f++) x.drawImage(window.strikeCell(n, f), (f % 4) * 640, Math.floor(f / 4) * 800); return c.toDataURL('image/png'); }, n);
      fs.writeFileSync(path.join(process.argv[2], 'coup_' + n + '.png'), Buffer.from(d.split(',')[1], 'base64')); } }
  if (process.argv[3]) { const frames = process.argv[6] ? process.argv[6].split(',').map(Number) : [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 11, 13], big = !!process.argv[6];
    const d = await p.evaluate(a => { const [names, victim, frames, big] = a, w = big ? 320 : 160, h = w * 1.25, c = document.createElement('canvas'); c.width = frames.length * w; c.height = names.length * h; const x = c.getContext('2d'); x.fillStyle = '#e9dfc6'; x.fillRect(0, 0, c.width, c.height);
      const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(victim, one.getContext('2d'), 'idle', 0.3, 0, 0);
      names.forEach((n, j) => frames.forEach((f, i) => { x.save(); x.translate(i * w, j * h); x.scale(w / 640, h / 800); x.drawImage(one, 195, 275, 250, 390); x.drawImage(window.strikeCell(n, f), 0, 0); x.restore(); x.fillStyle = '#15131a'; x.font = '12px sans-serif'; x.fillText(n + ' ' + f, i * w + 4, j * h + 12); }));
      return c.toDataURL('image/jpeg', 0.9); }, [names, victim, frames, big]);
    fs.writeFileSync(process.argv[3], Buffer.from(d.split(',')[1], 'base64')); }
  await b.close(); console.log(names.length + ' coups');
})();
