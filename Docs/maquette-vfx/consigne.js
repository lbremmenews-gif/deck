// La consigne des mini-jeux (24 décembre) : trois étapes numérotées et une petite souris par geste, à la place d'un bloc de texte serré.
//   consigne_rond (64, à teinter) : la pastille des étapes ; souris_g, _t, _m, _d, _n (68 x 72) : cliquer, garder enfoncé, bouger, clic droit, lâcher.
//   node consigne.js <Resources/Ui | -> [maquette.png <mini-jeu> <capture de sa consigne> [souffle]]
// Mesures : les « const float Lb… » de UI/CombatScreen.LiveBrief.cs ; les phrases viennent des règles (ArcanaGame.Live.cs).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
(async () => {
  const [outU, preview, jeu, shot, souffle] = process.argv.slice(2);
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, { INK, RED } = K, BLUE = '#2b4f8f', res = {};
    const mk = (name, w, h, fn) => { const s = 3, c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); x.lineJoin = x.lineCap = 'round'; K.setAmp(0.7); fn(x); K.setAmp(2.2); res[name] = c.toDataURL('image/png'); };
    mk('consigne_rond', 64, 64, c => K.blob(c, K.rnd(9601), 32, 32, 27, 27, '#ffffff', 4));
    const souris = (code, gauche, droite, autour) => mk('souris_' + code, 68, 72, c => {
      const r = K.rnd(9610), corps = new Path2D('M34 14 C50 14 54 25 54 38 C54 56 47 66 34 66 C21 66 14 56 14 38 C14 25 18 14 34 14 Z');
      c.fillStyle = '#fbf5e4'; c.fill(corps); c.save(); c.clip(corps);
      if (gauche) { c.fillStyle = gauche; c.fillRect(10, 10, 24, 26); } if (droite) { c.fillStyle = droite; c.fillRect(34, 10, 24, 26); }
      c.restore(); c.strokeStyle = INK; c.lineWidth = 4; c.stroke(corps);
      K.line(c, r, [[15, 36], [53, 36]], 3, INK, 1); K.line(c, r, [[34, 15], [34, 35]], 3, INK, 1); K.blob(c, r, 34, 26, 3.6, 6, INK, 0);
      autour(c, r);
    });
    const traits = (c, r, L) => L.forEach(l => K.line(c, r, l, 3.4, INK, 1));
    souris('g', RED, null, (c, r) => traits(c, r, [[[13, 16], [6, 9]], [[21, 10], [18, 2]], [[8, 25], [1, 22]]]));
    souris('d', null, BLUE, (c, r) => traits(c, r, [[[55, 16], [62, 9]], [[47, 10], [50, 2]], [[60, 25], [67, 22]]]));
    souris('t', RED, null, (c, r) => { K.line(c, r, [[24, 0], [24, 8]], 4, RED, 1); K.shape(c, r, [[17, 5], [31, 5], [24, 13]], RED, 0); traits(c, r, [[[4, 44], [4, 60]], [[4, 60], [10, 66]]]); });
    souris('m', null, null, (c, r) => { [[7, -1], [61, 1]].forEach(q => K.shape(c, r, [[q[0], 32], [q[0] + q[1] * 6, 40], [q[0], 48]], INK, 0)); K.shape(c, r, [[27, 9], [34, 2], [41, 9]], INK, 0); });
    souris('n', null, null, (c, r) => { K.line(c, r, [[24, 6], [24, 11]], 4, BLUE, 1); K.shape(c, r, [[17, 8], [31, 8], [24, 0]], BLUE, 0); });
    return res;
  });
  await b.close();
  const dir = outU === '-' ? fs.mkdtempSync(path.join(require('os').tmpdir(), 'consigne-')) : outU;
  for (const k in files) {
    const f = path.join(dir, k + '.png'); fs.writeFileSync(f, Buffer.from(files[k].split(',')[1], 'base64'));
    if (outU !== '-' && !fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  if (!preview) return;
  const regle = fs.readFileSync(path.join(UNITY, 'Scripts/Rules/Flow/ArcanaGame.Live.cs'), 'utf8'), cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.LiveBrief.cs'), 'utf8');
  const m = new RegExp('\\{ "' + jeu + '", new LiveText \\{ Title = "([^"]+)",\\s+Rule = "([^"]+)",\\s+Hand = "([^"]+)",\\s+Whisper = "([^"]+)"').exec(regle), style = new RegExp('\\{ "' + jeu + '", \\("(\\w+)", 0x(\\w{6})\\) \\}').exec(cs);
  const images = Object.fromEntries(Object.keys(files).map(k => [k, path.resolve(dir, k + '.png')])); images.oeil = 'picto_oeil';
  const coupe = s => s.split(/(?<=\.)\s+/);
  await require('./outils/theatre')({ sortie: preview, capture: shot, mesures: ['LiveBrief'], images, donnees: { titre: m[1], etapes: coupe(m[2]), gestes: coupe(m[3]), souffle: souffle ? m[4] : '', code: style[1].toLowerCase(), teinte: '#' + style[2] }, dessin: (g, d) => {
    const { x, C, im } = g, n = d.gestes.length, H = C.LbBand + C.LbPad + 3 * C.LbStep + C.LbGap + n * C.LbHand + C.LbPrize + C.LbFoot, L = C.LbX, T = 66 + (984 - 66 - H) / 2;
    const bloc = (s, px, cy, sz, w) => { x.font = sz + 'px "Serif"'; x.letterSpacing = '0px'; const L = ['']; s.split(' ').forEach(q => { const t = (L[L.length - 1] + ' ' + q).trim(); if (x.measureText(t).width > w) L.push(q); else L[L.length - 1] = t; }); L.forEach((l, i) => g.t(l, px, cy + (i - (L.length - 1) / 2) * sz * 1.2, sz, g.INK, 'Serif', 0, 'left')); };
    x.drawImage(im.capture, 0, 0, 1920, 1080); x.fillStyle = 'rgba(0,0,0,.4)'; x.fillRect(L + 10, T + 14, C.LbW, H); g.feuille(L, T, C.LbW, H, C.LbBand, d.teinte, ''); g.t(d.titre, L + C.LbW / 2, T + C.LbBand / 2, 52, g.CREAM, 'Titre');
    let y = T + C.LbBand + C.LbPad; d.etapes.forEach((s, i) => { x.drawImage(g.teinte(im.consigne_rond, d.teinte), L + 34, y + C.LbStep / 2 - 30, 60, 60); g.t(String(i + 1), L + 64, y + C.LbStep / 2 + 1, 30, g.CREAM, 'SerifB'); bloc(s, L + 116, y + C.LbStep / 2, 27, C.LbW - 116 - 34); y += C.LbStep; });
    x.fillStyle = g.INK; x.fillRect(L + 34, y + C.LbGap / 2 - 1, C.LbW - 68, 3); y += C.LbGap;
    d.gestes.forEach((s, i) => { x.drawImage(im['souris_' + d.code[i]], L + 33, y + C.LbHand / 2 - 33, 62, 66); bloc(s, L + 116, y + C.LbHand / 2, 25, C.LbW - 116 - 34); y += C.LbHand; });
    x.fillStyle = '#f0c04a'; x.fillRect(L + 34, y + 10, C.LbW - 68, C.LbPrize - 20); x.strokeStyle = g.INK; x.lineWidth = 4; x.strokeRect(L + 34, y + 10, C.LbW - 68, C.LbPrize - 20); g.t('SI VOUS RÉUSSISSEZ', L + C.LbW / 2, y + 30, 19, '#8f2a1c', 'SerifB', 1.2); g.t('50 pièces et une fiole chacun.', L + C.LbW / 2, y + 62, 28, g.INK, 'SerifB', 1.6); y += C.LbPrize;
    x.fillStyle = g.ROUGE; x.fillRect(L + C.LbW / 2 - 180, y + 12, 360, 84); g.t('PRÊT', L + C.LbW / 2, y + 54, 36, g.CREAM, 'SerifB', 2);
    if (d.souffle) { x.fillStyle = '#2a1016'; x.fillRect(470, 806, 660, 150); x.strokeStyle = g.INK; x.lineWidth = 5; x.strokeRect(470, 806, 660, 150); const o = im.oeil, k = Math.min(84 / o.width, 80 / o.height); x.drawImage(o, 470 + 64 - o.width * k / 2, 881 - o.height * k / 2, o.width * k, o.height * k); x.save(); x.fillStyle = '#f3b09c'; const ink = g.INK; g.INK = '#f3b09c'; bloc('« ' + d.souffle + ' »', 598, 881, 26, 504); g.INK = ink; x.restore(); }
  } });
})();
