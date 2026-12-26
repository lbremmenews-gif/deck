// Le bandeau peint en haut de la double page de la carte (24 décembre, « trop austère ») : presque blanc, teinté par le jeu à la couleur de l'étage
// (UI/CombatScreen.GridBand.cs). Mesures Gb… lues dans ce fichier.
//   carte_bandeau : rayons qui partent de la pliure, filet, petites étoiles, ombre de la pliure, bord d'encre tremblé.
//   node bandeau-carte.js <Resources/Ui | -> [maquette.png <capture de la carte 1920x1080> <thème 0 à 6> <nom de l'étage> <consigne à droite du nom> <titre de droite>]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), lire = n => fs.readFileSync(path.join(UNITY, `Scripts/UI/CombatScreen.${n}.cs`), 'utf8');
const b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [sortie, vue, capture, theme = '2', nom = 'Le Jardin', mot = 'Tribunal à la fin de l’étage', titre = 'Où aller ?'] = process.argv.slice(2), C = {}, cs = lire('GridBand');
  for (const m of cs.matchAll(/\b(Gb[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const teintes = [...cs.match(/GbHues = \{([^}]*)\}/)[1].matchAll(/0x(\w{6})/g)].map(m => '#' + m[1]);
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const files = await p.evaluate(async ({ C, hue, shot, nom, mot, titre }) => {
    const K = window.inkKit, INK = '#15131a', CREAM = '#efe4c8', W = 1920, H = C.GbH, res = {}, pli = C.GbFold;
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c; };
    mk('carte_bandeau', W, H, x => {
      const r = K.rnd(7301), bas = []; for (let i = 0; i <= 48; i++) bas.push([i * 40, H - 7 + (r() - .5) * 2.6]);
      const bord = () => { x.beginPath(); x.moveTo(0, -4); x.lineTo(W, -4); for (let i = 48; i >= 0; i--) x.lineTo(...bas[i]); x.closePath(); };
      bord(); x.fillStyle = '#ffffff'; x.fill(); x.save(); bord(); x.clip();
      x.fillStyle = '#e6e6e6'; for (let k = 0; k < 40; k++) { const a = k * Math.PI / 20, w = Math.PI / 40 * .9; x.beginPath(); x.moveTo(pli, H * 1.6); x.lineTo(pli + Math.cos(a - w) * 1500, H * 1.6 + Math.sin(a - w) * 1500); x.lineTo(pli + Math.cos(a + w) * 1500, H * 1.6 + Math.sin(a + w) * 1500); x.fill(); }
      const g = x.createLinearGradient(pli - 46, 0, pli + 46, 0); g.addColorStop(0, 'rgba(60,60,60,0)'); g.addColorStop(.5, 'rgba(60,60,60,.75)'); g.addColorStop(1, 'rgba(60,60,60,0)'); x.fillStyle = g; x.fillRect(pli - 46, 0, 92, H);
      x.restore(); K.setAmp(1); K.wobblyPath(x, [[-6, H - 16], [W + 6, H - 16]], K.rnd(7302), 1, false); x.strokeStyle = '#a6a6a6'; x.lineWidth = 2; x.stroke();
      x.beginPath(); bas.forEach((q, i) => i ? x.lineTo(...q) : x.moveTo(...q)); x.strokeStyle = INK; x.lineWidth = 6; x.lineJoin = 'round'; x.stroke();
      x.beginPath(); x.moveTo(pli, 0); x.lineTo(pli, H - 4); x.lineWidth = 3; x.stroke();
    });
    if (shot) {
      const i = new Image(); i.src = shot; await i.decode(); const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.drawImage(i, 0, 0, 1920, 1080);
      const teinte = s => { const c = document.createElement('canvas'); c.width = s.width; c.height = s.height; const y = c.getContext('2d'); y.drawImage(s, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = hue; y.fillRect(0, 0, c.width, c.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(s, 0, 0); return c; };
      const haut = document.createElement('canvas'); haut.width = 1920; haut.height = 70; haut.getContext('2d').drawImage(m, 0, 0);
      const sub = x.getImageData(945, 128, 760, 36);
      x.putImageData(sub, 945, 128 + C.GbSub - 134); x.drawImage(teinte(res.carte_bandeau), 0, C.GbY); x.drawImage(haut, 0, 0, 1920, 64, 0, 0, 1920, 64);
      x.textBaseline = 'middle'; x.fillStyle = CREAM; x.font = '46px "Titre"'; x.fillText(nom, 80, C.GbMid); x.fillText(titre, 950, C.GbMid); x.font = 'italic 21px "Serif"'; x.textAlign = 'right'; x.fillText(mot, 822, C.GbMid + 2); res.vue = m;
    }
    return Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL('image/png')]));
  }, { C, hue: teintes[+theme], shot: capture && b64(capture), nom, mot, titre });
  for (const [n, d] of Object.entries(files)) {
    const f = n === 'vue' ? vue : sortie === '-' ? null : path.join(sortie, n + '.png'); if (!f) continue;
    fs.writeFileSync(f, Buffer.from(d.split(',')[1], 'base64')); console.log(f, fs.statSync(f).size);
  }
  await b.close();
})();
