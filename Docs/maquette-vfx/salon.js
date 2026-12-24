// Le salon d'une partie à plusieurs (24 décembre) : la feuille de la table, à gauche de la fiche du héros, montre les quatre sièges.
//   siege_vide : le portrait d'un siège libre (un robot en pointillés) ; siege_pret : la coche verte d'un joueur prêt.
//   node salon.js <Resources/Ui | -> [maquette.png <capture 1920x1080 du salon> <joueurs 1 à 4> <steam 0 ou 1>]
// Mesures : UI/TitleMenu.Lobby.cs (Lb…), en pixels de l'écran 1920 x 1080.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, shot, players, steam] = process.argv.slice(2), C = {}, ext = {}, cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/TitleMenu.Lobby.cs'), 'utf8');
  for (const m of cs.matchAll(/\b(Lb\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  if (preview) {
    ext.shot = b64(shot);
    for (const n of ['billet_papier', 'bouton_creme', 'bouton_jaune', 'vignette_rat', 'vignette_crapaud', 'vignette_hibou', 'pastille_attente'])
      ext[n] = b64([`Art/UI/${n}.png`, `Resources/Ui/${n}.png`].map(q => path.join(UNITY, q)).find(q => fs.existsSync(q)));
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, C, players, steam }) => {
    const K = window.inkKit, im = {}, res = {}, INK = '#15131a', CREAM = '#f3e8cd', RED = '#c2412b', SAGE = '#4f7d55', MUTED = '#7d7468';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c; };
    mk('siege_vide', 128, 156, x => {
      K.setAmp(1.2); x.setLineDash([12, 9]); K.shape(x, K.rnd(8101), [[8, 8], [120, 8], [120, 148], [8, 148]], 'rgba(21,19,26,.06)', 5); x.setLineDash([]);
      x.globalAlpha = .55; K.line(x, K.rnd(8102), [[64, 44], [64, 28]], 5); K.blob(x, K.rnd(8103), 64, 24, 6, 6, CREAM, 4.5);
      K.shape(x, K.rnd(8104), [[32, 46], [96, 46], [96, 98], [32, 98]], CREAM, 5.5); K.blob(x, K.rnd(8105), 50, 68, 8, 8, CREAM, 4.5); K.blob(x, K.rnd(8106), 78, 68, 8, 8, CREAM, 4.5); K.line(x, K.rnd(8107), [[48, 86], [80, 86]], 4.5);
      K.shape(x, K.rnd(8108), [[42, 106], [86, 106], [92, 134], [36, 134]], CREAM, 5.5);
    });
    mk('siege_pret', 80, 80, x => { K.setAmp(1.2); K.blob(x, K.rnd(8111), 40, 40, 33, 33, SAGE, 5.5); K.line(x, K.rnd(8112), [[24, 42], [36, 54], [57, 28]], 9, CREAM, 1); });
    const out = Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL()]));
    if (ext.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.textBaseline = 'middle';
      const t = (s, px, py, sz, col, f, al, sp) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.letterSpacing = (sp || 0) + 'px'; x.textAlign = al || 'left'; x.fillStyle = col || INK; x.fillText(s, px, py); };
      x.drawImage(im.shot, 0, 0); x.drawImage(im.shot, 40, 270, 400, 230, 0, 0, 464, 280); x.fillStyle = 'rgba(0,0,0,0)';
      const h = C.LbName + 88 + (steam ? 60 : 0), X = C.LbX, Y = C.LbY, W = C.LbW, L = X + C.LbPad, R = X + W - C.LbPad;
      const nine = (i, dx, dy, dw, dh, e) => { const w = i.width, hh = i.height, sx = [0, e, w - e, w], sy = [0, e, hh - e, hh], tx = [dx, dx + e, dx + dw - e, dx + dw], ty = [dy, dy + e, dy + dh - e, dy + dh]; for (let a = 0; a < 3; a++) for (let q = 0; q < 3; q++) x.drawImage(i, sx[a], sy[q], sx[a + 1] - sx[a], sy[q + 1] - sy[q], tx[a], ty[q], tx[a + 1] - tx[a], ty[q + 1] - ty[q]); };
      nine(im.billet_papier, X - 8, Y - 8, W + 16, h + 18, 30);
      t('CODE DE LA TABLE', L, Y + C.LbHead, 17, INK, 'SerifB', 'left', 3); t('87GHMB', L, Y + C.LbCode, 41, RED, 'SerifB', 'left', 4); x.drawImage(im.bouton_creme, R - 118, Y + C.LbCode - 27, 118, 54); t('COPIER', R - 59, Y + C.LbCode - 2, 18, INK, 'SerifB', 'center', 1);
      x.fillStyle = INK; x.fillRect(L, Y + C.LbRule, R - L, 2);
      const who = [['Marie', 'rat', 'Le Rat', 1], ['Loïck', 'crapaud', 'Le Crapaud', 0], ['Joueur 3', '', '', 0], ['Zoé', 'hibou', 'Le Hibou', 1]];
      for (let i = 0; i < 4; i++) { const cy = Y + C.LbSeat + i * C.LbStep, s = i < players ? who[i] : null, tx = L + 76;
        x.drawImage(s && s[1] ? im['vignette_' + s[1]] : res.siege_vide, L, cy - 36.5, 60, 73); if (s && !s[1]) { x.fillStyle = '#eadfc3'; x.fillRect(L + 3, cy - 33, 54, 66); x.drawImage(im.pastille_attente, L + 12, cy - 18, 36, 36); }
        if (!s) { t('Un robot', tx, cy, 21, MUTED); continue; }
        t(s[0] + (i ? '' : ' (toi)'), tx, cy - 14, 23, INK, i ? 'Serif' : 'SerifB'); t(s[3] ? s[2] + ', prêt' : s[1] ? s[2] : 'choisit son héros…', tx, cy + 15, 19, s[3] ? '#3d6a45' : MUTED, s[3] ? 'SerifB' : 'Serif'); if (s[3]) x.drawImage(res.siege_pret, R - 40, cy - 20, 40, 40); }
      x.fillStyle = INK; x.globalAlpha = 1; x.fillRect(L, Y + C.LbName - 20, R - L, 2);
      t('Ton nom', L, Y + C.LbName + 26, 19, INK, 'SerifB'); x.fillStyle = 'rgba(255,250,235,.5)'; x.fillRect(L + 104, Y + C.LbName + 4, R - L - 104, 44); x.fillStyle = INK; x.fillRect(L + 104, Y + C.LbName + 46, R - L - 104, 2.5); t('Marie', L + 114, Y + C.LbName + 26, 23, INK);
      if (steam) { const y = Y + C.LbName + 68, w = (R - L - 12) / 2; x.drawImage(im.bouton_creme, L, y, w, 48); t('INVITER', L + w / 2, y + 22, 18, INK, 'SerifB', 'center', 1); x.drawImage(im.bouton_jaune, R - w, y, w, 48); t('PUBLIQUE', R - w / 2, y + 22, 18, INK, 'SerifB', 'center', 1); }
      out.__vue = m.toDataURL();
    }
    return out;
  }, { ext, C, players: +players || 2, steam: +steam });
  await b.close();
  for (const [n, u] of Object.entries(files)) {
    const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; }
    if (outU === '-') continue; const f = path.join(outU, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/heros_affiche.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
