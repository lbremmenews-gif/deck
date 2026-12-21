// Les finitions (Loïc, 19 décembre : « mets un bon coup de polish au jeu, que ça fasse moins amateur »).
// Les petites pièces qui remplacent des rectangles nus :
//   lecteur_bande     la bande de papier du Lecteur (sous-titres), en neuf tranches : 160 x 72, bords de 26 px. Le papier, un filet
//                     à l'encre, une ombre courte dessous. Son .meta porte spriteBorder (26 partout).
//   billet_papier     le billet de papier des Ticket (Comment jouer, épreuves, dépositions), neuf tranches : 200 x 140, bords de 30 px.
//   node finitions.js <Resources/Ui> [aperçu.png]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.join(HERE, 'outils/papier.png')).toString('base64');
  const files = await p.evaluate(async ({ paper, wantPreview }) => {
    const K = window.inkKit, INK = K.INK;
    const pi = new Image(); pi.src = paper; await pi.decode();
    const res = {};
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c; };
    mk('lecteur_bande', 160, 72, c => {
      const edge = [[8, 6], [152, 6], [152, 60], [8, 60]];
      K.setAmp(1.1);
      c.save(); c.shadowColor = 'rgba(8,5,3,0.45)'; c.shadowBlur = 7; c.shadowOffsetY = 4; K.shape(c, K.rnd(9201), edge, '#efe4c8', 0); c.restore();
      c.save(); K.wobblyPath(c, edge, K.rnd(9201), 1.1, true); c.clip();
      c.globalAlpha = 0.96; c.drawImage(pi, 600, 400, 320, 144, 0, 0, 160, 72); c.globalAlpha = 1;
      c.fillStyle = 'rgba(246,238,214,0.42)'; c.fillRect(0, 0, 160, 72);
      c.restore();
      K.shape(c, K.rnd(9201), edge, null, 2.6);
      c.globalAlpha = 0.5; K.line(c, K.rnd(9202), [[14, 12], [146, 12], [146, 54], [14, 54], [14, 12]], 1, INK, 0.5); c.globalAlpha = 1;
      K.setAmp(2.2);
    });
    // le billet de papier (CombatScreen.Ticket : Comment jouer, épreuves, dépositions…), en neuf tranches : 200 x 140, bords de 30 px
    mk('billet_papier', 200, 140, c => {
      const edge = [[8, 6], [192, 6], [192, 130], [8, 130]];
      K.setAmp(1.2);
      c.save(); c.shadowColor = 'rgba(8,5,3,0.38)'; c.shadowBlur = 7; c.shadowOffsetX = 2; c.shadowOffsetY = 4; K.shape(c, K.rnd(9211), edge, '#f1e8d0', 0); c.restore();
      c.save(); K.wobblyPath(c, edge, K.rnd(9211), 1.2, true); c.clip();
      c.globalAlpha = 0.95; c.drawImage(pi, 300, 700, 400, 280, 0, 0, 200, 140); c.globalAlpha = 1;
      c.fillStyle = 'rgba(248,241,222,0.5)'; c.fillRect(0, 0, 200, 140);
      c.restore();
      K.shape(c, K.rnd(9211), edge, null, 2.8);
      K.setAmp(2.2);
    });
    const out = {};
    for (const k in res) out[k] = res[k].toDataURL('image/png');
    if (wantPreview) {
      // la bande étirée comme dans le jeu (neuf tranches) : 880 x 52 en combat, 1500 x 56 hors combat
      const c = document.createElement('canvas'); c.width = 1600; c.height = 220; const x = c.getContext('2d');
      x.fillStyle = '#b9ad8e'; x.fillRect(0, 0, 1600, 220);
      const nine = (im, B, X, Y, W, H) => { const w = im.width, h = im.height, xs = [0, B, w - B, w], ys = [0, B, h - B, h], dx = [X, X + B, X + W - B, X + W], dy = [Y, Y + B, Y + H - B, Y + H];
        for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) x.drawImage(im, xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j], dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]); };
      nine(res.lecteur_bande, 26, 360, 20, 880, 66); nine(res.lecteur_bande, 26, 50, 130, 1500, 66);
      x.font = 'italic 24px Georgia, serif'; x.fillStyle = INK; x.textAlign = 'center'; x.textBaseline = 'middle';
      x.fillText('Un grondement. La Porte a bougé. Ce n\'est pas la cloche. C\'est l\'un de vous.', 800, 50);
      x.font = 'italic 22px Georgia, serif'; x.fillText('Un grondement. La Porte a bougé. Ce n\'est pas la cloche. C\'est l\'un de vous.', 800, 160);
      out.apercu = c.toDataURL('image/png');
    }
    return out;
  }, { paper, wantPreview: !!preview });
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  const borders = { lecteur_bande: '{x: 26, y: 26, z: 26, w: 26}', billet_papier: '{x: 30, y: 30, z: 30, w: 30}' };
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    let meta = fs.existsSync(f + '.meta') ? fs.readFileSync(f + '.meta', 'utf8') : model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex'));
    if (borders[k]) meta = meta.replace(/spriteBorder: \{[^}]*\}/, 'spriteBorder: ' + borders[k]);
    fs.writeFileSync(f + '.meta', meta);
  }
  console.log(Object.keys(files).length, 'images');
})();
