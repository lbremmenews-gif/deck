// node hitsrevelevideo.js <dossier d'images> [noms] : aperçu des coups du révélé, vus de la table (le révélé est à droite, sous sa forme
// démoniaque ; il frappe un héros à gauche, la planche retournée). Une scène par coup : l'élan, l'impact, les répliques, le nombre. 15 images par seconde.
// Puis : ffmpeg -framerate 15 -i <dossier>/f%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 22 -r 30 coups-du-revele.mp4
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'hits.js', 'hitsrevele.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'outils/papier.png')).toString('base64');
  await p.evaluate(async (paper) => { const img = new Image(); img.src = paper; await img.decode(); window.PAPER = img; }, paper);
  const dir = process.argv[2]; fs.mkdirSync(dir, { recursive: true });
  const VICTIM = { rat: 'hibou', crapaud: 'serpent', hibou: 'rat', serpent: 'crapaud', poisson: 'chien', chien: 'poisson' };
  const ECHO = { rat_queue: [8, 10], rat_eclipse: [7, 8], crapaud_fleau: [8], hibou_serres: [10], serpent_etreinte: [8, 10], chien_cerbere: [8, 10] };
  const BIG = { rat_eclipse: 1, crapaud_epee: 1, hibou_regard: 1, serpent_etreinte: 1, poisson_maree: 1, chien_cerbere: 1 };
  const only = process.argv[3] ? process.argv[3].split(',') : null;
  const names = (await p.evaluate(() => window.revealedHitNames)).filter(n => !only || only.indexOf(n) >= 0);
  const PER = 36, LEAD = 4; let n = 0;
  for (let si = 0; si < names.length; si++) for (let k = 0; k < PER; k++) {
    const d = await p.evaluate(a => { const [name, k, si, VICTIM, ECHO, BIG, LEAD] = a, info = window.revealedHitInfo[name], hero = info.heros, dmg = BIG[name] ? 17 : 8;
      const c = document.createElement('canvas'); c.width = 1280; c.height = 720; const x = c.getContext('2d');
      const f = k - LEAD, hit = f - 6;        // f : image de la planche ; hit : images depuis l'impact
      const echoes = (ECHO[name] || []).map(e => f - e).filter(g => g >= 0 && g < 3), eg = echoes.length ? Math.min.apply(null, echoes) : -1;
      const amp = BIG[name] ? 1.3 : 1, sh = (hit >= 0 && hit < 6 ? [22, -16, 12, -8, 4, -2][hit] * amp : 0) + (eg >= 0 ? [9, -6, 3][eg] : 0);
      x.save(); x.translate(sh, -sh * 0.5);
      x.drawImage(window.PAPER, -40, -40, 1360, 800);
      x.strokeStyle = '#15131a'; x.lineWidth = 4; x.beginPath(); x.moveTo(60, 590); x.lineTo(1220, 588); x.stroke();
      const one = document.createElement('canvas'); one.width = 512; one.height = 800; const ox = one.getContext('2d');
      const put = (nm, mode, tl, X, Y, w, rot, sx, sy) => { ox.clearRect(0, 0, 512, 800); window.drawCard(nm, ox, mode, k / 15 + si * 2, tl, Math.floor(k / 5) % 3); const h = w * 800 / 512; x.save(); x.translate(X, Y + h / 2); x.rotate(rot || 0); x.scale(sx || 1, sy || 1); x.globalAlpha = 0.28; x.fillStyle = '#15131a'; x.fillRect(-w / 2 + 9, -h + 11, w, h); x.globalAlpha = 1; x.drawImage(one, -w / 2, -h, w, h); x.restore(); };
      // le révélé, à droite : il fait son pas vers la gauche
      const step = k < 3 ? k * 14 : k < 12 ? 42 : Math.max(0, 42 - (k - 11) * 10);
      put(hero + '_demon', k < 16 ? 'attack' : 'idle', k / 15, 950 - step, 400 - (k >= 3 && k < 12 ? 8 : 0), 240, k >= 3 && k < 10 ? -0.04 : 0, 1.04, 1.04);
      // le héros frappé, à gauche : il recule vers la gauche et s'écrase
      const rec = (hit >= 0 && hit < 7 ? [34, 28, 20, 13, 7, 3, 0][hit] * amp : 0) + (eg >= 0 ? [14, 8, 3][eg] : 0), sq = hit === 0 ? [0.88, 1.09] : hit === 1 ? [1.05, 0.96] : eg === 0 ? [0.95, 1.04] : [1, 1];
      const VX = 330, VY = 392;
      put(VICTIM[hero], 'idle', k / 15 + 0.2, VX - rec, VY, 240, hit >= 0 && hit < 4 ? -0.06 + hit * 0.015 : 0, sq[0], sq[1]);
      // la planche, retournée : le coup vient de la droite
      if (f >= 0 && f < 20) { x.save(); x.translate(VX - rec * 0.5, VY); x.scale(-0.96, 0.96); x.translate(-320, -470); window.drawRevealedHit(x, name, f); x.restore(); }
      if (hit >= 0 && hit < 16) { const t = hit / 15, s = (hit === 0 ? 1.5 : hit === 1 ? 1.15 : 1) * (BIG[name] ? 1.25 : 1); x.save(); x.globalAlpha = hit > 12 ? (16 - hit) / 4 : 1; x.translate(130, 190 - t * 50); x.rotate(-0.08); x.scale(s, s); x.font = '900 88px Georgia, "DejaVu Serif", serif'; x.textAlign = 'center'; x.lineWidth = 12; x.strokeStyle = '#15131a'; x.strokeText('-' + dmg, 0, 0); x.fillStyle = '#c2412b'; x.fillText('-' + dmg, 0, 0); x.restore(); }
      x.restore();
      x.font = '700 26px Georgia, "DejaVu Serif", serif'; x.textAlign = 'center'; x.fillStyle = '#15131a'; x.fillText(('Le ' + hero + ' révélé : ' + info.nom).toUpperCase().split('').join(' '), 640, 660);
      x.font = 'italic 20px Georgia, "DejaVu Serif", serif'; x.fillText(info.quoi, 640, 694);
      return c.toDataURL('image/jpeg', 0.92); }, [names[si], k, si, VICTIM, ECHO, BIG, LEAD]);
    fs.writeFileSync(path.join(dir, 'f' + String(n++).padStart(4, '0') + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close(); console.log(n + ' images');
})();
