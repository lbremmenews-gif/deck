// node hitvideo.js <dossier d'images> : aperçu des coups des héros (une scène par coup : le héros, l'ange visé, le coup, la secousse, le nombre). 15 images par seconde.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'hits.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  await p.evaluate(async (paper) => { const img = new Image(); img.src = paper; await img.decode(); window.PAPER = img; }, paper);
  const dir = process.argv[2]; fs.mkdirSync(dir, { recursive: true });
  const segs = [['lame', 'rat', 'affame', 9], ['lancer', 'rat', 'clairon', 7], ['langue', 'crapaud', 'reflet', 12], ['epee', 'crapaud', 'justice', 24], ['choc', 'crapaud', 'pendu', 16], ['bec', 'hibou', 'delta', 8], ['lumiere', 'hibou', 'seraphin', 14], ['ombre', 'hibou', 'moissonneur', 18], ['crocs', 'serpent', 'amoureux', 11], ['venin', 'serpent', 'tamponneur', 9], ['feu', 'serpent', 'roue', 15], ['presage', 'serpent', 'delta', 0], ['coup', 'rat', 'affame', 6]];
  const PER = 24; let n = 0;
  for (let si = 0; si < segs.length; si++) for (let k = 0; k < PER; k++) {
    const d = await p.evaluate(a => { const [seg, k, si] = a, [hitName, hero, foe, dmg] = seg; const c = document.createElement('canvas'); c.width = 1280; c.height = 720; const x = c.getContext('2d');
      const f = k - 3, hit = k - 6;        // f : image du coup ; hit : images depuis l'impact
      const big = dmg >= 15, amp = big ? 1.5 : 1, sh = hit >= 0 && hit < 6 ? [16, -12, 9, -6, 3, -1][hit] * amp : 0;
      x.save(); x.translate(sh, hit >= 0 && hit < 6 ? -sh * 0.5 : 0);
      x.drawImage(window.PAPER, -30, -30, 1340, 780);
      x.strokeStyle = '#15131a'; x.lineWidth = 4; x.beginPath(); x.moveTo(60, 590); x.lineTo(1220, 588); x.stroke();
      const one = document.createElement('canvas'); one.width = 512; one.height = 800; const ox = one.getContext('2d');
      const put = (name, mode, tl, X, Y, w, rot, sx, sy) => { ox.clearRect(0, 0, 512, 800); window.drawCard(name, ox, mode, k / 15 + si * 2, tl, Math.floor(k / 5) % 3); const h = w * 800 / 512; x.save(); x.translate(X, Y + h / 2); x.rotate(rot || 0); x.scale(sx || 1, sy || 1); x.globalAlpha = 0.28; x.fillStyle = '#15131a'; x.fillRect(-w / 2 + 9, -h + 11, w, h); x.globalAlpha = 1; x.drawImage(one, -w / 2, -h, w, h); x.restore(); };
      const step = k < 3 ? k * 14 : k < 9 ? 42 : Math.max(0, 42 - (k - 8) * 10);
      put(hero, k < 12 ? 'attack' : 'idle', k / 15, 330 + step, 400 - (k >= 3 && k < 9 ? 8 : 0), 236, k >= 3 && k < 8 ? 0.04 : 0, 1.04, 1.04);
      const rec = hit >= 0 && hit < 5 ? [22, 16, 9, 4, 0][hit] * amp : 0, sq = hit === 0 ? [0.92, 1.06] : hit === 1 ? [1.04, 0.97] : [1, 1];
      put(foe, 'idle', k / 15 + 0.2, 950 + rec, 392, 240, hit >= 0 && hit < 4 ? 0.06 - hit * 0.015 : 0, sq[0], sq[1]);
      if (f >= 0 && f < 12) { x.save(); x.translate(950 + rec * 0.5 - 320 * 0.96, 392 - 470 * 0.96); x.scale(0.96, 0.96); window.drawHit(x, hitName, f); x.restore(); }
      if (hit === 0) { x.fillStyle = 'rgba(241,231,207,' + (big ? 0.6 : 0.4) + ')'; x.fillRect(-30, -30, 1340, 780); }
      if (dmg > 0 && hit >= 0 && hit < 14) { const t = hit / 13, s = (hit === 0 ? 1.5 : hit === 1 ? 1.15 : 1) * (big ? 1.25 : 1); x.save(); x.globalAlpha = hit > 10 ? (14 - hit) / 4 : 1; x.translate(1130, 250 - t * 50); x.rotate(0.08); x.scale(s, s); x.font = '900 88px Georgia, serif'; x.textAlign = 'center'; x.lineWidth = 12; x.strokeStyle = '#15131a'; x.strokeText('-' + dmg, 0, 0); x.fillStyle = '#c2412b'; x.fillText('-' + dmg, 0, 0); x.restore(); }
      x.restore();
      x.font = '700 30px Georgia, serif'; x.textAlign = 'center'; x.fillStyle = '#15131a'; x.fillText(window.hitInfo[hitName].nom.toUpperCase().split('').join(' '), 640, 668);
      x.font = 'italic 20px Georgia, serif'; x.fillText(window.hitInfo[hitName].quoi, 640, 698);
      return c.toDataURL('image/jpeg', 0.92); }, [segs[si], k, si]);
    fs.writeFileSync(path.join(dir, 'f' + String(n++).padStart(4, '0') + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close(); console.log(n + ' images');
})();
