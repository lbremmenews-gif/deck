// Les chiffres posés sur les cartes de la main (24 décembre) : une étiquette de papier, talon rouge à l'épée ou bleu au bouclier.
//   node coupdoeil.js <Resources/Ui | -> [maquette.png <capture unity_main_de_dieu>]       Mesures Gl… : UI/CombatScreen.Glance.cs
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), crypto = require('crypto'); const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), [ui, vue, shot] = process.argv.slice(2);
(async () => {
  const C = {}; for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Glance.cs'), 'utf8').matchAll(/\b(Gl\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent(`<style>@font-face{font-family:B;src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts/DejaVuSerif-Bold.ttf')).toString('base64')})}</style>`); await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const out = await p.evaluate(async ({ C, im }) => {
    await document.fonts.load('30px B'); const K = window.inkKit, W = C.GlW, H = C.GlH, S = 2, CREAM = '#f4ead0', INK = '#15131a', o = {}; let s = 9100;
    for (const [n, col] of [['main_degats', '#c2412b'], ['main_armure', '#2b4f8f']]) {
      const c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S); K.setAmp(1.1);
      K.shape(x, K.rnd(s++), [[4, 4], [W - 4, 4], [W - 4, H - 4], [4, H - 4]], CREAM, 5); K.shape(x, K.rnd(s++), [[4, 4], [C.GlStub, 4], [C.GlStub, H - 4], [4, H - 4]], col, 5);
      x.save(); x.translate((4 + C.GlStub) / 2, H / 2);
      if (n === 'main_degats') { x.rotate(.7); x.fillStyle = CREAM; x.beginPath(); x.moveTo(0, -20); x.lineTo(4.5, -14); x.lineTo(4.5, 6); x.lineTo(-4.5, 6); x.lineTo(-4.5, -14); x.fill(); x.fillRect(-10, 6, 20, 4.5); x.fillRect(-2.6, 10, 5.2, 9); }
      else { x.fillStyle = CREAM; x.beginPath(); x.moveTo(-13, -14); x.lineTo(13, -14); x.lineTo(13, 0); x.quadraticCurveTo(11, 11, 0, 17); x.quadraticCurveTo(-11, 11, -13, 0); x.fill(); x.fillStyle = col; x.fillRect(-1.8, -10, 3.6, 21); x.fillRect(-9, -5, 18, 3.6); }
      x.restore(); o[n] = c.toDataURL();
    }
    if (im) {
      const g = document.createElement('canvas'); g.width = 1920; g.height = 1080; const x = g.getContext('2d'), load = async u => { const i = new Image(); i.src = u; await i.decode(); return i; }, base = await load(im), d = await load(o.main_degats), a = await load(o.main_armure);
      x.drawImage(base, 0, 0, 1920, 1080); const k = 208 / 384;
      [['4', ''], ['', '9'], ['12', '', '#1c7d36'], ['', '5'], ['7×2', '5']].forEach(([dg, ar, col], i) => { const r = i - 2; x.save(); x.translate(960 + r * 214, 908 + 5 * r * r + 162.5); x.rotate(1.6 * r * Math.PI / 180); x.scale(k, k); let y = C.GlY; for (const [v, q] of [[dg, d], [ar, a]]) { if (!v) continue; x.drawImage(q, C.GlX - W / 2, y - H / 2, W, H); let z = 38; do { x.font = z + 'px B'; z--; } while (x.measureText(v).width > W - C.GlStub - 14); x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = col || INK; x.fillText(v, C.GlX + C.GlStub / 2, y + 2); y += C.GlStep; } x.restore(); });
      o.__vue = g.toDataURL();
    }
    return o;
  }, { C, im: shot && 'data:image/jpeg;base64,' + fs.readFileSync(shot).toString('base64') });
  await b.close();
  for (const [n, u] of Object.entries(out)) { const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(vue, data); continue; } if (ui === '-') continue; const f = path.join(ui, n + '.png'); fs.writeFileSync(f, data); if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/page_enluminure.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.createHash('md5').update(n).digest('hex')).replace(/jouet_salem_0/g, n + '_0')); }
})();
