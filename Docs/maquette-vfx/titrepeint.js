// Le fond de l'écran de démarrage, en affiche (24 décembre, « trop austère ») : le ciel en grands anneaux d'aplats autour de l'œil, ses rayons, et un
// pays en couleurs sous l'échelle. Remplace la peinture de outils/titre.py. Les traits d'encre (l'œil, l'échelle, l'enseigne, l'étiquette, la ligne
// du sol) viennent toujours de titleScene dans ui.js, au même pixel : le jeu y pose la pupille (1470, 214), les cartes des héros et l'escargot (y 902).
//   node titrepeint.js <Resources/Decors | -> [maquette.png]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const [sortie, vue] = process.argv.slice(2), b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' }, fonts = path.resolve(__dirname, '../../Unity/Assets/_Project/Art/Fonts');
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(fonts, f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js']) await p.addScriptTag({ path: path.join(__dirname, f) });
  const url = await p.evaluate(async papier => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#efe4c8', W = 1920, H = 1080, SOL = 902, ox = 1470, oy = 214;
    const c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d'), h = i => { const v = Math.sin(i * 127.1 + 311.7) * 43758.5453; return v - Math.floor(v); };
    // le ciel : des anneaux, du jaune pâle près de l'œil au bleu-vert au loin
    const anneaux = [[2200, '#6fb0ae'], [1420, '#7fbbb4'], [1180, '#93c7ba'], [950, '#abd1be'], [740, '#c5dabf'], [550, '#dfe0b6'], [390, '#f1dfa2'], [262, '#f8e7b4']];
    anneaux.forEach(([r, col], k) => { x.fillStyle = col; x.beginPath(); for (let i = 0; i <= 120; i++) { const a = i / 120 * Math.PI * 2, q = r * (1 + Math.sin(a * 7 + k * 1.7) * .006 + Math.sin(a * 13 + k) * .004); x.lineTo(ox + Math.cos(a) * q, oy + Math.sin(a) * q * .94); } x.fill(); });
    // les rayons de l'œil, par-dessus les anneaux
    x.fillStyle = 'rgba(255,250,224,.17)'; for (let i = 0; i < 26; i++) { const a = i / 26 * Math.PI * 2 + .05, w = Math.PI / 26 * .82; x.beginPath(); x.moveTo(ox + Math.cos(a - w) * 210, oy + Math.sin(a - w) * 150); x.lineTo(ox + Math.cos(a - w) * 2300, oy + Math.sin(a - w) * 2300); x.lineTo(ox + Math.cos(a + w) * 2300, oy + Math.sin(a + w) * 2300); x.lineTo(ox + Math.cos(a + w) * 210, oy + Math.sin(a + w) * 150); x.fill(); }
    // les nuages : crème, le dessous ombré d'un aplat
    const nuage = (cx, cy, w, hh, s) => { const n = Math.max(4, Math.round(w / 52)), pts = [[cx - w / 2, cy]]; for (let i = 0; i < n; i++) { const t = (i + .5) / n, r = hh * (.5 + .55 * Math.sin(Math.PI * t)) * (.85 + .3 * h(s + i)); for (let k = 0; k <= 8; k++) { const a = Math.PI + k / 8 * Math.PI; pts.push([cx - w / 2 + (i + .5) * w / n + Math.cos(a) * w / n * .56, cy + Math.sin(a) * r]); } } pts.push([cx + w / 2, cy]); K.setAmp(.8); K.shape(x, K.rnd(s), pts, '#fbf4e2', 4); x.save(); K.wobblyPath(x, pts, K.rnd(s), .8, true); x.clip(); x.fillStyle = 'rgba(150,176,170,.35)'; x.fillRect(cx - w, cy - hh * .26, w * 2, hh); x.restore(); };
    nuage(1010, 148, 236, 44, 40); nuage(1800, 598, 230, 44, 50); nuage(1156, 654, 190, 34, 60); nuage(610, 70, 300, 40, 70);
    // le pays : montagnes, collines, champs
    const relief = (y0, l, col, lw, s) => { const pts = [[-20, SOL + 6]]; for (let i = 0; i <= 64; i++) { const px = -20 + i * 30.7; pts.push([px, y0 - l.reduce((q, [cx, w, a]) => q + a * Math.exp(-(((px - cx) / w) ** 2)), 0) - Math.sin(px * .021 + s) * 3]); } pts.push([W + 20, SOL + 6]); K.setAmp(1); K.shape(x, K.rnd(s), pts, col, lw); };
    relief(872, [[1180, 190, 92], [1760, 210, 118], [560, 260, 44], [40, 170, 40]], '#5b97a0', 4, 81);
    const VERT = [[930, 230, 58], [1500, 260, 70], [1900, 120, 40], [330, 240, 26]], pente = px => 888 - VERT.reduce((q, [cx, w, a]) => q + a * Math.exp(-(((px - cx) / w) ** 2)), 0) - Math.sin(px * .021 + 82) * 3;
    relief(884, VERT, '#7fae74', 4, 82);
    const cypres = (cx, k) => { const y = pente(cx) + 8; K.setAmp(.8); K.shape(x, K.rnd(cx | 0), [[cx, y - 74 * k], [cx + 12 * k, y - 38 * k], [cx + 9 * k, y - 4], [cx - 9 * k, y - 4], [cx - 12 * k, y - 38 * k]], '#33683f', 3); };
    [[700, .8], [728, 1], [756, .75], [1012, .85], [1040, .65], [1640, .85], [1668, .62]].forEach(q => cypres(...q));
    // la grange rouge et, au pied de l'enseigne, l'hôtel : trois étages, une fenêtre allumée
    K.setAmp(1); K.shape(x, K.rnd(90), [[820, 868], [820, 834], [812, 836], [846, 806], [880, 836], [872, 834], [872, 868]], '#c2412b', 3.5); K.shape(x, K.rnd(91), [[837, 868], [837, 844], [855, 844], [855, 868]], '#3a2320', 2.5);
    K.shape(x, K.rnd(92), [[236, SOL], [236, 786], [330, 786], [330, SOL]], '#c9583f', 4); K.shape(x, K.rnd(93), [[226, 788], [226, 774], [340, 774], [340, 788]], '#7c2c26', 3.5); K.shape(x, K.rnd(94), [[272, SOL], [272, 872], [294, 872], [294, SOL]], '#3a2320', 3);
    for (let j = 0; j < 3; j++) for (let i = 0; i < 3; i++) if (j < 2 || i !== 1) K.shape(x, K.rnd(95 + j * 3 + i), [[248 + i * 27, 798 + j * 26], [264 + i * 27, 798 + j * 26], [264 + i * 27, 814 + j * 26], [248 + i * 27, 814 + j * 26]], i === 2 && j === 1 ? '#f0c04a' : '#2b3550', 2);
    // les blés, puis la terre
    relief(890, [[1400, 520, 14]], '#e6b840', 4, 83);
    for (let i = 0; i < 250; i++) { const px = 900 + i * 4.1 + h(i) * 3, t = 14 + h(i + 500) * 14; if (px > W) break; x.strokeStyle = i % 3 ? '#b07c1e' : '#f6dc86'; x.lineWidth = 2; x.beginPath(); x.moveTo(px, SOL); x.lineTo(px + (h(i + 90) - .5) * 5, SOL - t); x.stroke(); }
    x.fillStyle = '#dda63a'; x.fillRect(0, SOL - 1, W, H); [[948, '#d2982f'], [1002, '#c48827'], [1048, '#b27820']].forEach(([y, col], k) => { x.fillStyle = col; x.beginPath(); x.moveTo(0, H); for (let i = 0; i <= 40; i++) x.lineTo(i * 48, y + Math.sin(i * .55 + k * 2) * 5); x.lineTo(W, H); x.fill(); });
    x.strokeStyle = 'rgba(21,19,26,.4)'; x.lineWidth = 2.2; for (let i = 0; i < 60; i++) { const px = h(i + 7) * W, py = 962 + h(i + 77) * 104; x.beginPath(); x.moveTo(px, py); x.lineTo(px + 16 + h(i) * 14, py + 3); x.stroke(); }
    // le grain du papier, puis l'encre
    const g = new Image(); g.src = papier; await g.decode(); x.save(); x.globalCompositeOperation = 'soft-light'; x.globalAlpha = .55; x.drawImage(g, 0, 0, W, H); x.restore();
    K.setAmp(1.5); window.inkUI.titleScene(x, 0, { bare: true }); return c.toDataURL('image/png');
  }, 'data:image/png;base64,' + fs.readFileSync(path.join(__dirname, 'outils/papier.png')).toString('base64'));
  const d = Buffer.from(url.split(',')[1], 'base64'); if (vue) fs.writeFileSync(vue, d); if (sortie !== '-') fs.writeFileSync(path.join(sortie, 'fond_titre.png'), d);
  await b.close();
})();
