// Le logo du titre (20 décembre, « une version publiable ») : avant, « MELCHISEDEC » tapé dans la police du texte (DejaVu gras).
// Maintenant un logotype imprimé : la lettrine rouge des cartes (gothique UnifrakturCook) pour le M, puis « ELCHISEDEC » en capitales
// d'imprimerie espacées, un léger second passage rouge décalé, et l'encre un peu usée par le grain du papier.
//   logo_titre   1000 x 240, transparent.
//   node logo.js <Resources/Ui> [apercu.png fond.png]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = (f, mime) => 'data:' + mime + ';base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Lettrine: 'UnifrakturCook-Bold.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(' + b64(path.join(UNITY, 'Art/Fonts', F[k]), 'font/ttf') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('60px "' + x + '"'))); await document.fonts.ready; }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const ext = {}; if (preview && process.argv[4]) ext.back = b64(process.argv[4], 'image/png');
  const out = await p.evaluate(async ({ ext }) => {
    const K = window.inkKit, INK = K.INK, RED = K.RED, YELLOW = K.YELLOW;
    const im = {}; for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const W = 1000, H = 240, S = 2, WORD = 'MELCHISEDEC';
    const mkC = () => { const c = document.createElement('canvas'); c.width = W * S; c.height = H * S; const x = c.getContext('2d'); x.scale(S, S); return [c, x]; };
    // la lettrine rouge des cartes (gothique), puis le reste du mot en capitales d'imprimerie espacées
    const r = K.rnd(9501);
    const [c, x] = mkC();
    const LS = 168, RS = 86, sp = 10, base = 172;
    x.font = LS + 'px "Lettrine"'; const lw = x.measureText('M').width;
    x.font = RS + 'px "SerifB"'; const rest = 'ELCHISEDEC';
    const ws = [...rest].map(ch => x.measureText(ch).width), rw = ws.reduce((a, v) => a + v, 0) + sp * (rest.length - 1);
    const total = lw + 6 + rw, x0 = W / 2 - total / 2; console.log('largeur du logo ' + Math.round(total));
    const ink = (col, dx, dy) => {
      x.fillStyle = col; x.textBaseline = 'alphabetic';
      let px = x0 + lw + 6; const rr = K.rnd(9502);
      x.font = RS + 'px "SerifB"';
      [...rest].forEach((ch, i) => { const rot = (rr() - 0.5) * 0.03, up = (rr() - 0.5) * 3; x.save(); x.translate(px + ws[i] / 2 + dx, base + up + dy); x.rotate(rot); x.fillText(ch, -ws[i] / 2, 0); x.restore(); px += ws[i] + sp; });
    };
    // un voile rouge très léger, décalé (l'impression à deux passages), puis l'encre
    x.save(); x.globalAlpha = 0.35; ink(RED, 4, 3); x.restore();
    ink(INK, 0, 0);
    // la lettrine : rouge, son ombre d'encre, posée un peu plus bas que la ligne
    x.font = LS + 'px "Lettrine"';
    x.save(); x.globalAlpha = 0.9; x.fillStyle = INK; x.fillText('M', x0 + 4, base + 18 + 3); x.restore();
    x.fillStyle = RED; x.fillText('M', x0, base + 18);
    // l'usure, légère : le grain du papier mange un peu l'encre
    x.save(); x.globalCompositeOperation = 'destination-out';
    for (let i = 0; i < 1400; i++) { const px = x0 + r() * total, py = 40 + r() * 170, rad = 0.3 + r() * 0.9; x.globalAlpha = 0.25 + r() * 0.45; x.beginPath(); x.arc(px, py, rad, 0, Math.PI * 2); x.fill(); }
    for (let i = 0; i < 14; i++) { const py = 90 + r() * 90; x.globalAlpha = 0.12 + r() * 0.15; x.fillRect(x0 + lw + r() * rw * 0.7, py, 30 + r() * 140, 0.6); }
    x.restore();
    const logo = c.toDataURL('image/png');
    let ap = null;
    if (im.back) {
      const v = document.createElement('canvas'); v.width = 1920; v.height = 1080; const y = v.getContext('2d');
      y.drawImage(im.back, 0, 0, 1920, 1080);
      // on couvre l'ancien titre avec un bout du fond pris juste au-dessus, puis on pose le logo à la place prévue (centre 500, 300 ; 840 x 202)
      y.drawImage(im.back, 80, 120, 860, 110, 80, 236, 860, 120);
      y.drawImage(c, 500 - 420, 300 - 101, 840, 202);
      ap = v.toDataURL('image/png');
    }
    return [logo, ap];
  }, { ext });
  await b.close();
  const f = path.join(outU, 'logo_titre.png'); fs.writeFileSync(f, Buffer.from(out[0].split(',')[1], 'base64'));
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  if (out[1]) fs.writeFileSync(preview, Buffer.from(out[1].split(',')[1], 'base64'));
  console.log('logo_titre');
})();
