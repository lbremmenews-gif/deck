// node strikevideo.js <dossier d'images> [anges|noms] [début] : aperçu des coups du Paradis (une scène par coup : l'ange, le héros visé, le coup, la secousse,
// le nombre). « anges » : les coups propres du 24 décembre (strikesanges.js). [début] : numéro de la première image (pour partager le rendu en plusieurs lancements).
// Puis : ffmpeg -framerate 12 -i <dossier>/f%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 20 -r 24 coups.mp4
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'strikes.js', 'strikesanges.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'outils/papier.png')).toString('base64');
  await p.evaluate(async (paper) => { const img = new Image(); img.src = paper; await img.decode(); window.PAPER = img; }, paper);
  const dir = process.argv[2]; fs.mkdirSync(dir, { recursive: true });
  const old = [['main', 'reflet', 'rat', 12], ['machoire', 'affame', 'crapaud', 16], ['rayon', 'delta', 'hibou', 18], ['glaive', 'justice', 'serpent', 22], ['trompette', 'clairon', 'rat', 11], ['plumes', 'seraphin', 'crapaud', 15], ['roue', 'roue', 'hibou', 20], ['corde', 'pendu', 'serpent', 13], ['faux', 'moissonneur', 'crapaud', 19], ['fleche', 'amoureux', 'hibou', 14], ['tampon', 'tamponneur', 'serpent', 12], ['gomme', 'blanc', 'rat', 10], ['etoile', 'voix', 'crapaud', 16], ['vague', 'eclusier', 'hibou', 15], ['calice', 'melchisedech', 'rat', 24]];
  const anges = [['fourche', 'epouvantail', 'rat', 15], ['note', 'choriste', 'crapaud', 11], ['cisailles', 'jardinier', 'hibou', 12], ['ecriteau', 'piquet', 'serpent', 15], ['fruit', 'raccrocheur', 'poisson', 12],
    ['aplomb', 'delta', 'chien', 14], ['projecteur', 'luminaire', 'hibou', 17], ['compte', 'guetteur', 'rat', 11], ['miroir', 'reflet', 'crapaud', 15], ['harpe', 'harpe', 'serpent', 6], ['verre', 'braise', 'chien', 12],
    ['rature', 'greffier', 'poisson', 17], ['rideau', 'guichetier', 'rat', 18], ['couverts', 'convive', 'crapaud', 16], ['cloche', 'tablee', 'hibou', 34], ['livre', 'papesse', 'serpent', 28], ['croissant', 'lune', 'rat', 32], ['epee_feu', 'cherubin', 'chien', 34], ['mille_yeux', 'gabriel', 'crapaud', 32]];
  const want = process.argv[3], segs = !want ? old : want === 'anges' ? anges : old.concat(anges).filter(s => want.split(',').indexOf(s[0]) >= 0);
  const PER = 24; let n = +(process.argv[4] || 0);
  for (let si = 0; si < segs.length; si++) for (let k = 0; k < PER; k++) {
    const d = await p.evaluate(a => { const [seg, k, si] = a, [strike, foe, hero, dmg] = seg; const c = document.createElement('canvas'); c.width = 1280; c.height = 720; const x = c.getContext('2d');
      const f = k < 3 ? -1 : k <= 8 ? k - 3 : k === 9 ? 5 : k <= 19 ? k - 4 : 16, hit = k - 8;        // hit : images depuis l'impact
      const sh = hit >= 0 && hit < 6 ? [18, -14, 10, -7, 4, -2][hit] : 0;
      x.save(); x.translate(sh, hit >= 0 && hit < 6 ? -sh * 0.6 : 0);
      x.drawImage(window.PAPER, -20, -20, 1320, 760);
      const dim = k < 3 ? k * 0.07 : k < 18 ? 0.22 : Math.max(0, 0.22 - (k - 17) * 0.04); x.fillStyle = 'rgba(21,19,26,' + dim + ')'; x.fillRect(-20, -20, 1320, 760);
      x.strokeStyle = '#15131a'; x.lineWidth = 4; x.beginPath(); x.moveTo(60, 590); x.lineTo(1220, 588); x.stroke();
      const one = document.createElement('canvas'); one.width = 512; one.height = 800; const ox = one.getContext('2d');
      const put = (name, mode, tl, X, Y, w, rot, sx, sy) => { ox.clearRect(0, 0, 512, 800); window.drawCard(name, ox, mode, k / 12 + si * 2, tl, Math.floor(k / 4) % 3); const h = w * 800 / 512; x.save(); x.translate(X, Y + h / 2); x.rotate(rot || 0); x.scale(sx || 1, sy || 1); x.globalAlpha = 0.28; x.fillStyle = '#15131a'; x.fillRect(-w / 2 + 9, -h + 11, w, h); x.globalAlpha = 1; x.drawImage(one, -w / 2, -h, w, h); x.restore(); };
      const lift = strike === 'corde' && hit >= 0 && hit < 5 ? [-40, -44, -30, -12, 0][hit] : 0;
      const rec = hit >= 0 && hit < 5 ? [-16, -12, -7, -3, 0][hit] : 0, sq = hit === 0 ? [1.07, 0.92] : hit === 1 ? [0.97, 1.04] : [1, 1];
      put(hero, hit >= 0 && hit < 6 ? 'hit' : 'idle', hit >= 0 ? hit / 12 : 0, 330 + rec, 400 + lift, 230, hit >= 0 && hit < 4 ? -0.05 + hit * 0.012 : 0, sq[0], sq[1]);
      put(foe, k < 14 ? 'attack' : 'idle', k / 12 + 0.2, 950 - (k >= 3 && k < 10 ? 24 : 0), 388 - (k < 3 ? k * 4 : k < 12 ? 12 : 0), 240, 0, k === 8 || k === 9 ? 1.06 : 1, k === 8 || k === 9 ? 1.06 : 1);
      if (f >= 0 && f < 16) { x.save(); x.translate(330 - 320 * 0.92, 400 - 470 * 0.92); x.scale(0.92, 0.92); window.drawStrike(x, strike, f); x.restore(); }
      if (hit === 0) { x.fillStyle = 'rgba(241,231,207,0.5)'; x.fillRect(-20, -20, 1320, 760); }
      if (hit >= 0 && hit < 12) { const t = hit / 11, s = hit === 0 ? 1.5 : hit === 1 ? 1.15 : 1; x.save(); x.globalAlpha = hit > 8 ? (11 - hit) / 3 : 1; x.translate(520, 250 - t * 46); x.rotate(-0.1); x.scale(s, s); x.font = '900 92px Georgia, serif'; x.textAlign = 'center'; x.lineWidth = 12; x.strokeStyle = '#15131a'; x.strokeText('-' + dmg, 0, 0); x.fillStyle = '#c2412b'; x.fillText('-' + dmg, 0, 0); x.restore(); }
      x.restore();
      x.font = '700 30px Georgia, serif'; x.textAlign = 'center'; x.fillStyle = '#15131a'; x.fillText(window.strikeInfo[strike].nom.toUpperCase().split('').join(' '), 640, 668);
      x.font = 'italic 20px Georgia, serif'; x.fillText(window.strikeInfo[strike].quoi, 640, 698);
      return c.toDataURL('image/jpeg', 0.92); }, [segs[si], k, si]);
    fs.writeFileSync(path.join(dir, 'f' + String(n++).padStart(4, '0') + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
  }
  await b.close(); console.log(n + ' images');
})();
