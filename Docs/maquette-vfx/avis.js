// La scène des avis (24 décembre) : un fond de couleur, des rayons et un rideau de théâtre, à la place du noir derrière les comptes rendus.
//   avis_rideau : le rideau de gauche (blanc, teinté par le jeu ; à droite, le même retourné) ; avis_lambrequin : la frise du haut.
//   node avis.js <Resources/Ui | -> [maquette.png <capture d'un avis sur fond noir> <0 bleu | 1 sauge | 2 violet>]
// Mesures et couleurs : UI/CombatScreen.NoticeStage.cs (Ns…).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, shot, which] = process.argv.slice(2), C = {}, cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.NoticeStage.cs'), 'utf8');
  for (const m of cs.matchAll(/\b(Ns\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const list = n => [...cs.slice(cs.indexOf(n + ' =')).split('\n')[0].matchAll(/0x(\w{6})/g)].map(m => '#' + m[1]);
  const flats = list('NsFlats'), cloths = list('NsCloths'), ext = preview ? { shot: b64(shot), rays: b64(path.join(UNITY, 'Resources/Ui/notes_rayons.png')) } : {};
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, C, flat, cloth }) => {
    const K = window.inkKit, im = {}, res = {}, INK = '#15131a', OCHRE = '#e0a92e';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c; };
    // le rideau tombe droit, son bord libre ondule ; trois plis d'encre et des aplats d'ombre
    mk('avis_rideau', C.NsCurtainW, 1080, x => {
      K.setAmp(1.8); const W = C.NsCurtainW, edge = y => W - 26 - 14 * Math.sin(y / 118) - 34 * Math.exp(-Math.pow((y - 700) / 90, 2)), pts = [[-20, -20]];
      for (let y = -20; y <= 1100; y += 28) pts.push([edge(y), y]); pts.push([-20, 1100]); K.shape(x, K.rnd(9101), pts, '#ffffff', 7);
      x.save(); x.beginPath(); pts.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.closePath(); x.clip();
      [0.2, 0.48, 0.76].forEach((f, k) => { const at = y => edge(y) * f, l = []; for (let y = -20; y <= 1100; y += 40) l.push([at(y), y]);
        x.fillStyle = 'rgba(21,19,26,.2)'; x.beginPath(); l.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); l.slice().reverse().forEach(q => x.lineTo(q[0] - W * .1, q[1])); x.fill(); K.line(x, K.rnd(9110 + k), l, 4, INK, 1.5); });
      x.restore();
    });
    mk('avis_lambrequin', 1920, C.NsValanceH, x => {
      K.setAmp(1.8); const n = 12, w = 1920 / n, h = C.NsValanceH;
      for (let i = 0; i < n; i++) { const l = i * w, pts = [[l, -10], [l + w, -10], [l + w, h - 58]]; for (let k = 1; k < 10; k++) { const a = Math.PI * k / 10; pts.push([l + w / 2 + Math.cos(a) * w / 2, h - 58 + Math.sin(a) * 48]); } pts.push([l, h - 58]);
        K.shape(x, K.rnd(9130 + i), pts, '#ffffff', 6); K.line(x, K.rnd(9150 + i), [[l + w * .33, -4], [l + w * .36, h - 44]], 3); K.line(x, K.rnd(9170 + i), [[l + w * .67, -4], [l + w * .64, h - 44]], 3); }
    });
    const out = Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL()]));
    if (ext.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d');
      const tint = c => { const o = document.createElement('canvas'); o.width = c.width; o.height = c.height; const y = o.getContext('2d'); y.drawImage(c, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = cloth; y.fillRect(0, 0, o.width, o.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(c, 0, 0); return o; };
      x.fillStyle = flat; x.fillRect(0, 0, 1920, 1080); x.globalAlpha = C.NsRays; const s = C.NsRaysSize; x.drawImage(im.rays, 960 - s / 2, C.NsRaysY - s / 2, s, s); x.globalAlpha = 1;
      const r = tint(res.avis_rideau); x.drawImage(r, 0, 0); x.save(); x.translate(1920, 0); x.scale(-1, 1); x.drawImage(r, 0, 0); x.restore(); x.drawImage(tint(res.avis_lambrequin), 0, 0);
      // l'avis de la capture, sans son fond noir : on garde ce qui n'est pas du noir relié au bord
      const o = document.createElement('canvas'); o.width = 1920; o.height = 1080; const y = o.getContext('2d'); y.drawImage(im.shot, 0, 0); const d = y.getImageData(0, 0, 1920, 1080), a = d.data, seen = new Uint8Array(1920 * 1080), st = [0, 1919, 1919 + 1920 * 1000, 1920 * 1000];
      const dark = i => { const q = i * 4; return a[q] < 135 && a[q + 1] < 110 && a[q + 2] < 70 && Math.max(a[q], a[q + 1], a[q + 2]) < 135 && a[q] + a[q + 1] + a[q + 2] > 62; };
      while (st.length) { const i = st.pop(); if (seen[i] || !dark(i)) continue; seen[i] = 1; const cx = i % 1920; if (cx) st.push(i - 1); if (cx < 1919) st.push(i + 1); if (i >= 1920) st.push(i - 1920); if (i < 1920 * 1079) st.push(i + 1920); }
      for (let i = 0; i < seen.length; i++) if (seen[i]) a[i * 4 + 3] = 0; y.putImageData(d, 0, 0); x.drawImage(o, 0, 0);
      out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, C, flat: flats[+which || 0], cloth: cloths[+which || 0] });
  await b.close();
  for (const [n, u] of Object.entries(files)) {
    const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; }
    if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
