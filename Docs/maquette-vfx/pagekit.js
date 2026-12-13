// La page de droite du livre, sur l'écran de la carte : des pièces dessinées à l'encre pour remplacer les boîtes et les boutons
// (Loïc, 10 décembre, 21 h 03 : « j'aime pas, c'est pas beau, rends ça agréable à regarder », sur « Où aller ? »).
//   rose_vents            la rose des vents où l'on montre une direction (300 x 300, rendue en x 2), branches nord, est, sud, ouest ;
//   rose_rouge_<d>        le lavis rouge posé sur la branche qu'on montre (même toile) ;
//   rose_barre_<d>        la rature sur une branche qui mène hors de la carte (même toile) ;
//   cercle_encre          le rond à l'encre rouge autour du sceau pour qui l'on vote (120 x 120) ;
//   coche_encre, attente_encre   a répondu / n'a pas encore répondu (36 x 36) ;
//   case_encre, case_encre_cochee  la case à cocher d'une annonce (28 x 28) ;
//   lavis_jaune           le surligneur d'une annonce cochée (900 x 34) ; souligne_encre : le trait sous un titre de section (900 x 8).
//   node pagekit.js <Resources/Ui> [aperçu.png]      (écrit aussi les .meta, copiés sur celui de jouet_salem.png)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const files = await p.evaluate((wantPreview) => {
    const K = window.inkKit, INK = K.INK, RED = K.RED, CREAM = K.CREAM, GREEN = K.GREEN, YELLOW = K.YELLOW;
    const S = 2, res = {};
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w * S; c.height = h * S; const x = c.getContext('2d'); x.scale(S, S); fn(x); res[name] = c; };
    const C = 150, R = 136;
    const dir = d => { const a = -Math.PI / 2 + d * Math.PI / 2; return [Math.cos(a), Math.sin(a)]; };
    const at = (u, n, along, side) => [C + u[0] * along + n[0] * side, C + u[1] * along + n[1] * side];
    // une branche : deux moitiés, l'une à l'encre, l'autre crème, comme sur les vieilles cartes
    const arm = (c, r, a, len, w, accent) => {
      const u = [Math.cos(a), Math.sin(a)], n = [-u[1], u[0]];
      const tip = at(u, n, len, 0), s1 = at(u, n, len * 0.2, w), s2 = at(u, n, len * 0.2, -w), o = [C, C];
      K.shape(c, r, [o, tip, s2], CREAM, 2.6); K.shape(c, r, [o, tip, s1], accent || INK, 2.6);
    };
    mk('rose_vents', 300, 300, c => {
      const r = K.rnd(2110);
      // les cercles et leurs graduations
      K.line(c, r, K.ellipsePts(C, C, R * 0.64, R * 0.64, 44), 2, INK, 1.2);
      K.line(c, r, K.ellipsePts(C, C, R * 0.7, R * 0.7, 44), 1.4, INK, 1.2);
      for (let i = 0; i < 32; i++) { const a = i * Math.PI / 16, l = i % 4 === 0 ? 0 : i % 2 === 0 ? 7 : 4; if (!l) continue;
        K.line(c, r, [[C + Math.cos(a) * R * 0.64, C + Math.sin(a) * R * 0.64], [C + Math.cos(a) * (R * 0.64 + l), C + Math.sin(a) * (R * 0.64 + l)]], 1.3, INK, 0.3); }
      // les quatre petites branches en biais, puis les quatre grandes
      for (let d = 0; d < 4; d++) arm(c, r, -Math.PI / 4 + d * Math.PI / 2, R * 0.48, 10);
      for (let d = 0; d < 4; d++) arm(c, r, -Math.PI / 2 + d * Math.PI / 2, R, 19, d === 0 ? RED : null);
      K.blob(c, r, C, C, 10, 10, RED, 2.6); K.blob(c, r, C, C, 3.5, 3.5, INK, 0);
    });
    for (let d = 0; d < 4; d++) {
      const u = dir(d), n = [-u[1], u[0]];
      mk('rose_rouge_' + d, 300, 300, c => { const r = K.rnd(2120 + d); c.globalAlpha = 0.5;
        K.shape(c, r, [[C, C], at(u, n, R * 0.2, 30), at(u, n, R + 8, 0), at(u, n, R * 0.2, -30)], RED, 0); c.globalAlpha = 1; });
      mk('rose_barre_' + d, 300, 300, c => { const r = K.rnd(2130 + d);
        K.line(c, r, [at(u, n, R * 0.5, 30), at(u, n, R * 0.98, -24)], 5, INK, 1.5); K.line(c, r, [at(u, n, R * 0.5, -30), at(u, n, R * 0.98, 24)], 5, INK, 1.5); });
    }
    mk('cercle_encre', 120, 120, c => { const r = K.rnd(2140);
      const pts = []; for (let i = 0; i <= 46; i++) { const a = -2.2 + i / 40 * Math.PI * 2, k = 1 + 0.05 * Math.sin(i * 0.7); pts.push([60 + Math.cos(a) * 50 * k, 60 + Math.sin(a) * 46 * k]); }
      K.line(c, r, pts, 5, RED, 1.2); });
    mk('coche_encre', 36, 36, c => K.line(c, K.rnd(2141), [[6, 19], [14, 28], [31, 6]], 4.5, GREEN, 0.8));
    mk('attente_encre', 36, 36, c => { const r = K.rnd(2142); [9, 18, 27].forEach(x => K.blob(c, r, x, 20, 2.6, 2.6, INK, 0)); });
    mk('case_encre', 28, 28, c => K.shape(c, K.rnd(2143), [[4, 4], [24, 4], [24, 24], [4, 24]], CREAM, 2.4));
    mk('case_encre_cochee', 28, 28, c => { const r = K.rnd(2143); K.shape(c, r, [[4, 4], [24, 4], [24, 24], [4, 24]], CREAM, 2.4);
      K.line(c, r, [[7, 15], [12, 22], [26, 2]], 3.6, RED, 0.6); });
    mk('lavis_jaune', 900, 34, c => { const r = K.rnd(2144); c.globalAlpha = 0.42;
      K.shape(c, r, [[6, 9], [300, 5], [620, 8], [894, 6], [890, 27], [560, 30], [240, 26], [10, 28]], YELLOW, 0); c.globalAlpha = 1; });
    mk('souligne_encre', 900, 8, c => K.line(c, K.rnd(2145), [[3, 4], [300, 3], [600, 5], [897, 4]], 2, INK, 1));
    const out = {};
    for (const k in res) out[k] = res[k].toDataURL('image/png');
    if (wantPreview) {
      const c = document.createElement('canvas'); c.width = 1300; c.height = 700; const x = c.getContext('2d');
      x.fillStyle = '#e8dfc8'; x.fillRect(0, 0, c.width, c.height);
      x.drawImage(res['rose_vents'], 20, 20, 600, 600); x.drawImage(res['rose_rouge_1'], 20, 20, 600, 600); x.drawImage(res['rose_barre_3'], 20, 20, 600, 600);
      x.drawImage(res['rose_vents'], 660, 20, 300, 300);
      x.drawImage(res['cercle_encre'], 980, 20, 120, 120); x.drawImage(res['coche_encre'], 1120, 30, 36, 36); x.drawImage(res['attente_encre'], 1170, 30, 36, 36);
      x.drawImage(res['case_encre'], 1120, 90, 28, 28); x.drawImage(res['case_encre_cochee'], 1170, 90, 28, 28);
      x.drawImage(res['lavis_jaune'], 660, 400, 600, 34); x.drawImage(res['souligne_encre'], 660, 460, 600, 8);
      out['apercu'] = c.toDataURL('image/png');
    }
    return out;
  }, !!preview);
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'images');
})();
