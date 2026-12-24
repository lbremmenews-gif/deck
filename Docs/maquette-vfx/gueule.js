// La gueule qui s'ouvre en travers de l'écran pour « Quelque chose d'horrible va se passer » et « … se révèle » (24 décembre).
// Mesures Om… lues dans UI/CombatScreen.Omen.cs. Une seule image, la mâchoire du haut ; le jeu la retourne pour celle du bas.
//   gueule_machoire : 1920 x OmJawH, la lèvre vermillon en haut, les dents crème qui pendent ; elle se raccorde à elle-même en miroir (écrans très larges).
//   node gueule.js <Resources/Ui | -> [maquette.png <capture 1920x1080 ou 1600x900>]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [out, preview, shot] = process.argv.slice(2), C = {};
  for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Omen.cs'), 'utf8').matchAll(/\b(Om[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const r = await p.evaluate(async ({ C, shot, oeil }) => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#efe4c8', RED = '#c2412b', H = C.OmJawH, GUM = C.OmGum, W = 1920;
    const jaw = document.createElement('canvas'); jaw.width = W; jaw.height = H; const x = jaw.getContext('2d'), R = K.rnd(6601);
    // les dents d'abord : la gencive leur passe dessus. Longues sur les bords, courtes au milieu, là où passe la phrase
    const n = 24, step = W / n;
    for (let i = 0; i < n; i++) {
      const cx = (i + 0.5) * step, far = Math.abs(cx - W / 2) / (W / 2), len = (H - GUM - 8) * (0.62 + 0.3 * far + (R() - 0.5) * 0.14), w = step * (0.4 + R() * 0.08), tip = cx + (R() - 0.5) * 14;
      K.setAmp(1.6); K.shape(x, K.rnd(6610 + i), [[cx - w, GUM - 18], [cx + w, GUM - 18], [cx + w * 0.62, GUM + len * 0.45], [tip, GUM + len], [cx - w * 0.62, GUM + len * 0.45]], CREAM, 5.5);
      x.strokeStyle = 'rgba(21,19,26,.4)'; x.lineWidth = 2; for (let k = 0; k < 3; k++) { const a = cx + w * (0.2 + k * 0.14), y = GUM + 12 + k * 5; x.beginPath(); x.moveTo(a, y); x.lineTo(a - 3, y + len * (0.32 - k * 0.08)); x.stroke(); }
    }
    // la gencive festonnée, puis la lèvre
    const gum = [[-20, 14]]; for (let i = 0; i <= n * 2; i++) gum.push([i * step / 2, GUM + (i % 2 ? -10 : 9)]); gum.push([W + 20, 14]);
    K.setAmp(1.4); K.shape(x, K.rnd(6650), gum, '#8a2a1f', 6);
    const lip = [[-20, 16]]; for (let i = 0; i <= 16; i++) lip.push([i * W / 16, 12 + (i % 2 ? 7 : 0)]); lip.push([W + 20, 16]); for (let i = 16; i >= 0; i--) lip.push([i * W / 16, GUM - 42 + (i % 2 ? 6 : -4)]);
    K.setAmp(2); K.shape(x, K.rnd(6660), lip, RED, 8);
    x.strokeStyle = INK; x.lineWidth = 3; x.lineCap = 'round'; for (let i = 0; i < 70; i++) { const a = R() * W, y = 30 + R() * (GUM - 96), l = 14 + R() * 26; x.globalAlpha = 0.55; x.beginPath(); x.moveTo(a, y); x.lineTo(a + l, y + 5); x.stroke(); } x.globalAlpha = 1;
    const res = { gueule_machoire: jaw.toDataURL() };
    if (shot) {
      const load = async s => { const i = new Image(); i.src = s; await i.decode(); return i; }, m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const g = m.getContext('2d'), eye = await load(oeil);
      g.drawImage(await load(shot), 0, 0, 1920, 1080); g.fillStyle = 'rgba(29,26,35,.42)'; g.fillRect(0, 66, 1920, 1014); const cy = C.OmY, o = C.OmOpen;
      g.fillStyle = '#17111a'; g.fillRect(0, cy - o - 10, 1920, 2 * o + 20); g.drawImage(jaw, 0, cy - o - GUM); g.save(); g.translate(1920, cy + o + GUM); g.rotate(Math.PI); g.drawImage(jaw, 0, 0); g.restore();
      g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillStyle = CREAM; g.font = '66px Titre'; g.letterSpacing = '4px'; g.fillText("Quelque chose d'horrible va se passer", 960, cy + C.OmLineY); g.font = 'italic 24px Serif'; g.letterSpacing = '0px'; g.fillText("Il ne lui en reste que 3. Seul un nouveau possédé les retrouverait tous.", 960, cy + C.OmSubY);
      for (const s of [-1, 1]) g.drawImage(eye, 960 + s * C.OmEyeX - 52, cy - 34, 104, 68); res.vue = m.toDataURL();
    }
    return res;
  }, { C, shot: shot ? b64(shot) : null, oeil: b64([path.join(UNITY, 'Art/UI/picto_oeil.png'), path.join(UNITY, 'Resources/Ui/picto_oeil.png')].find(f => fs.existsSync(f))) });
  await b.close(); const buf = s => Buffer.from(s.split(',')[1], 'base64');
  if (out !== '-') { const f = path.join(out, 'gueule_machoire.png'); fs.writeFileSync(f, buf(r.gueule_machoire));
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/page_enluminure.png.meta'), 'utf8').replace(/guid: \w+/, 'guid: ' + crypto.createHash('md5').update('gueule_machoire').digest('hex')).replace(/jouet_salem_0/g, 'gueule_machoire_0')); }
  if (preview) fs.writeFileSync(preview, buf(r.vue));
})();
