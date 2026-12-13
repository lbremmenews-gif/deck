// Aperçu des familiers du Serpent (familiersanim.js) : les trois bêtes côte à côte jouent chaque geste, avec son nom.
// node familiersvideo.js <dossier des images> [largeur=1280]   puis   ffmpeg -framerate 24 -i <dossier>/f_%04d.png … apercu.mp4
// Même cadence que dans le jeu : gestes à 12 images/s, boucle de repos à 8 images/s ; la morsure avance un peu la bête vers la droite.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2] || 'apercu'; const W = +(process.argv[3] || 1280), H = Math.round(W * 9 / 16);
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'familiersanim.js') });
  const total = await p.evaluate(([W, H]) => {
    const A = window.famAnim, FPS = 24;
    // le déroulé : [titre, geste ou 'repos', durée en s]
    const plan = [['Apparition', 'arrive', 1.0], ['Apparition', 'repos', 1.2], ['Au repos', 'repos', 2.0], ['Au repos (de temps en temps)', 'fioriture', 8 / 12], ['Au repos', 'repos', 0.8],
      ['Morsure', 'mord', 10 / 12], ['Morsure', 'repos', 0.6], ['Morsure', 'mord', 10 / 12], ['Morsure', 'repos', 0.9], ['Nourri', 'nourri', 8 / 12], ['Nourri', 'repos', 1.0],
      ['Coup reçu', 'touche', 0.5], ['Coup reçu', 'repos', 0.6], ['Coup reçu', 'touche', 0.5], ['Coup reçu', 'repos', 0.9], ['Mort', 'mort', 1.0], ['Mort', 'vide', 0.8]];
    const frames = []; let idle = 0;
    plan.forEach(([title, clip, dur]) => {
      const n = Math.round(dur * FPS);
      for (let k = 0; k < n; k++) {
        const t = k / FPS; let idx, dx = 0;
        if (clip === 'repos') { idx = Math.floor(idle * 8) % 8; idle += 1 / FPS; }
        else if (clip === 'vide') idx = -1;
        else if (clip === 'fioriture') idx = 8 + Math.min(7, Math.floor(t * 12));
        else { const c = A.clips[clip]; idx = c[0] + Math.min(c[1] - 1, Math.floor(t * 12)); if (clip === 'mord') dx = Math.sin(Math.min(1, Math.max(0, (t - 0.15) / 0.55)) * Math.PI) * 0.1; }
        if (clip !== 'repos') idle = 0;
        frames.push({ title, idx, dx });
      }
    });
    window.__frames = frames;
    window.__draw = i => {
      const f = window.__frames[i], c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d'), u = W / 1280;
      x.fillStyle = '#efe4c8'; x.fillRect(0, 0, W, H);
      x.fillStyle = '#15131a'; x.textAlign = 'center';
      x.font = 'bold ' + Math.round(22 * u) + 'px Georgia, serif'; x.fillText('Les familiers du Serpent', W / 2, 48 * u);
      x.font = 'bold ' + Math.round(46 * u) + 'px Georgia, serif'; x.fillText(f.title, W / 2, 112 * u);
      const names = ['La Couleuvre', "L'Hydre", 'Le Basilic'], cell = 384 * u, ground = 560 * u;
      A.names.forEach((n, j) => {
        const cx = (213 + j * 427) * u;
        if (f.idx >= 0) { x.save(); x.translate(cx - cell / 2 + f.dx * cell, ground - cell * (A.ground / A.frame)); x.scale(cell / A.frame, cell / A.frame); x.beginPath(); x.rect(0, 0, A.frame, A.frame); x.clip(); A.drawIndex(x, n, f.idx); x.restore(); }
        x.fillStyle = '#15131a'; x.font = 'bold ' + Math.round(28 * u) + 'px Georgia, serif'; x.fillText(names[j], cx, ground + 70 * u);
      });
      return c.toDataURL('image/png');
    };
    return frames.length;
  }, [W, H]);
  for (let i = 0; i < total; i++) {
    const d = await p.evaluate(i => window.__draw(i), i);
    fs.writeFileSync(path.join(out, 'f_' + String(i).padStart(4, '0') + '.png'), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close(); console.log(total + ' images');
})();
