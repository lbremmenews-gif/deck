// Rendu des cinématiques : ouvre un Chromium, charge le moteur, les acteurs et les films, sort des images.
//   node rendu.js planche <film> <t0> <t1> <n> [colonnes] [largeur d'une vignette] [options json]   → out/<film>_planche.jpg
//   node rendu.js image <film> <t> [largeur] [options json]                                         → out/<film>_<t>.jpg
//   node rendu.js video <film> <dossier> [t0] [t1] [part] [parts] [options json]                    → <dossier>/%05d.jpg
// OUT=nom.jpg devant « planche » ou « image » change le nom du fichier (pour en rendre plusieurs à la fois).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, VFX = require('path').resolve(__dirname, '..');
const FILES = ['moteur.js', 'acteurs.js', 'gestes.js', 'fusion.js', 'livre.js', 'decor.js', 'victoire.js', 'victoire2.js', 'fusionfilm.js', 'intro.js', 'essai.js', 'cartes.js', 'apercus.js'];

async function open() {
  const b = await chromium.launch({ args: ['--disable-gpu-vsync', '--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message, (e.stack || '').split('\n').slice(0, 4).join(' | ')));
  p.on('console', m => { if (m.type() === 'error' || m.text().startsWith('LOG')) console.log(m.text()); });
  await p.setContent('<html><body style="margin:0;background:#222"></body></html>');
  if (process.env.BOIL !== undefined) await p.evaluate(v => { window.BOIL = +v; }, process.env.BOIL);
  if (process.env.GRAIN_BLUR) await p.evaluate(v => { window.GRAIN_BLUR = +v; }, process.env.GRAIN_BLUR);
  await p.addScriptTag({ path: path.join(VFX, 'cards.js') });
  for (const f of FILES) if (fs.existsSync(path.join(HERE, f))) await p.addScriptTag({ path: path.join(HERE, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.join(VFX, 'outils/papier.png')).toString('base64');
  await p.evaluate(async (src) => {
    const img = new Image(); img.src = src; await img.decode(); CN.paperImg = img;
    try { await document.fonts.load('bold 40px "DejaVu Serif"'); } catch (e) { }
    if (window.GRAIN_BLUR) CN.grainBlur = window.GRAIN_BLUR;
    window._cv = CN.canvas(1920, 1080);
    window.renderAt = (name, t, opt) => { const f = window.FILMS[name]; if (!f) throw new Error('film inconnu : ' + name); const x = window._cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); x.globalAlpha = 1; x.globalCompositeOperation = 'source-over'; CN.G.ctx = x; CN.G.u = 1; CN.G.lwk = 1; CN.G.t = t; CN.G.boil = Math.floor(t * (window.BOIL === undefined ? 4 : window.BOIL)); f.draw(x, t, opt || {}); return window._cv; };
    window.frameJpg = (name, t, opt, w, q) => { const c = window.renderAt(name, t, opt); if (!w || w === 1920) return c.toDataURL('image/jpeg', q || 0.93); const s = CN.canvas(w, Math.round(w * 9 / 16)), x = s.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(c, 0, 0, s.width, s.height); return s.toDataURL('image/jpeg', q || 0.9); };
    window.sheet = (name, times, cols, w, opt) => { const h = Math.round(w * 9 / 16), rows = Math.ceil(times.length / cols), s = CN.canvas(cols * w, rows * h), x = s.getContext('2d'); x.imageSmoothingQuality = 'high';
      times.forEach((t, i) => { const c = window.renderAt(name, t, opt); const X = (i % cols) * w, Y = Math.floor(i / cols) * h; x.drawImage(c, X, Y, w, h); x.fillStyle = 'rgba(0,0,0,.6)'; x.fillRect(X, Y, 62, 20); x.fillStyle = '#fff'; x.font = '14px monospace'; x.fillText(t.toFixed(2), X + 5, Y + 15); x.strokeStyle = '#000'; x.strokeRect(X + 0.5, Y + 0.5, w, h); });
      return s.toDataURL('image/jpeg', 0.88); };
  }, paper);
  return { b, p };
}
const save = (dataUrl, file) => fs.writeFileSync(file, Buffer.from(dataUrl.split(',')[1], 'base64'));

(async () => {
  const [mode, film, ...a] = process.argv.slice(2);
  const { b, p } = await open(); fs.mkdirSync(path.join(HERE, 'out'), { recursive: true });
  try {
    if (mode === 'planche') {
      const t0 = +a[0], t1 = +a[1], n = +a[2], cols = +(a[3] || 4), w = +(a[4] || 480), opt = a[5] ? JSON.parse(a[5]) : {};
      const times = []; for (let i = 0; i < n; i++) times.push(n === 1 ? t0 : t0 + (t1 - t0) * i / (n - 1));
      const out = path.join(HERE, 'out', process.env.OUT || (film + '_planche.jpg')); save(await p.evaluate(([f, ts, c, w, o]) => window.sheet(f, ts, c, w, o), [film, times, cols, w, opt]), out); console.log(out);
    } else if (mode === 'image') {
      const t = +a[0], w = +(a[1] || 1920), opt = a[2] ? JSON.parse(a[2]) : {};
      const out = path.join(HERE, 'out', process.env.OUT || (film + '_' + t.toFixed(2) + '.jpg')); save(await p.evaluate(([f, t, o, w]) => window.frameJpg(f, t, o, w, 0.92), [film, t, opt, w]), out); console.log(out);
    } else if (mode === 'video') {
      const dir = a[0]; fs.mkdirSync(dir, { recursive: true });
      const info = await p.evaluate(f => ({ dur: window.FILMS[f].dur, fps: window.FILMS[f].fps || 24 }), film);
      const t0 = a[1] !== undefined && a[1] !== '' ? +a[1] : 0, t1 = a[2] !== undefined && a[2] !== '' ? +a[2] : info.dur, part = +(a[3] || 0), parts = +(a[4] || 1), opt = a[5] ? JSON.parse(a[5]) : {};
      const f0 = Math.round(t0 * info.fps), f1 = Math.round(t1 * info.fps); const T = Date.now(); let n = 0;
      for (let f = f0; f < f1; f++) { if (f % parts !== part) continue; save(await p.evaluate(([name, t, o]) => window.frameJpg(name, t, o, 1920, 0.95), [film, f / info.fps, opt]), path.join(dir, String(f - f0).padStart(5, '0') + '.jpg')); n++; }
      console.log('images', n, 'en', ((Date.now() - T) / 1000).toFixed(1), 's');
    }
  } finally { await b.close(); }
})();
