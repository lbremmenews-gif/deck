// L'atelier du trailer : ouvre un Chromium, charge le moteur des cinématiques, les acteurs, les films du jeu et trailer.js, sort des images.
//   node atelier.js planche <b0> <b1> <n> [colonnes] [largeur]   (en temps forts : 1 = 25 images)   → out/<OUT ou planche>.jpg
//   node atelier.js temps "b1,b2,…" [colonnes] [largeur]
//   node atelier.js image <b> [nom]
//   node atelier.js video <dossier> <f0> <f1> <part> <parts>
//   node atelier.js boucles | boucle <nom> <dossier> <part> <parts> | bplanche <nom> <n> [colonnes] [largeur]   : les petites vidéos de la page (boucles.js)
//   LANGUE=fr|en (en par défaut), MUET=1 : sans texte, LENT=1.5 PRISES=…/lent : les petites vidéos ralenties (boucles.js)
const { chromium } = require('playwright'); const fs = require('fs'), os = require('os'), path = require('path');
const DEPOT = process.env.DEPOT || path.resolve(__dirname, '../../..'), VFX = DEPOT + '/Docs/maquette-vfx', CINE = VFX + '/cinematiques', UNITY = DEPOT + '/Unity/Assets/_Project', PRISES = process.env.PRISES || path.join(os.homedir(), 'film/prises');
const LANG = process.env.LANGUE || 'en';
const FILMS = ['moteur.js', 'acteurs.js', 'gestes.js', 'fusion.js', 'livre.js', 'decor.js', 'victoire.js', 'victoire2.js', 'fusionfilm.js', 'revelation.js'];
const FONTS = { MelTitre: 'Art/Fonts/MelchisedecTitre-SemiBold.ttf', MelTexte: 'Art/Fonts/MelchisedecTexte-Bold.ttf', Lettrine: 'Art/Fonts/UnifrakturCook-Bold.ttf', SerifB: 'Art/Fonts/DejaVuSerif-Bold.ttf' };
const IMGS = { picto_couronne: 'Art/UI/picto_couronne.png', picto_epee: 'Art/UI/picto_epee.png', picto_crane: 'Art/UI/picto_crane.png', picto_oeil: 'Art/UI/picto_oeil.png', gueule: 'Resources/Ui/gueule_machoire.png', logo: 'Resources/Ui/logo_titre.png' };
// les noms des cartes dans la langue du film, lus dans la liste des mots peints du jeu (« L E   R A T » : une lettre sur deux)
const NOMS = () => { const F = path.join(VFX, '../outils/langue/peints/mots.txt'); if (!fs.existsSync(F)) return {}; const L = fs.readFileSync(F, 'utf8').split('\n').filter(l => l && l[0] !== '#').map(l => l.split('\t')), k = ['fr', 'en', 'es', 'it', 'de', 'ru', 'zh'].indexOf(LANG), o = {}; for (const c of L) if (c[0].length > 2 && c[0].indexOf('|') < 0 && c[k] && c[k] !== '=') o[c[0].split('').join(' ')] = c[k].replace(/\^[\d.]+$/, '').split('').join(' '); return o; };
(async () => {
  const [mode, ...a] = process.argv.slice(2); const b = await chromium.launch({ args: ['--force-color-profile=srgb', '--disable-gpu-vsync'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message, (e.stack || '').split('\n').slice(0, 4).join(' | '))); p.on('console', m => { if (m.type() === 'error' || m.text().startsWith('LOG')) console.log(m.text()); });
  await p.route('http://prises.local/**', r => { const u = decodeURIComponent(new URL(r.request().url()).pathname); if (u === '/') return r.fulfill({ status: 200, contentType: 'text/html', body: '<html><body style="margin:0;background:#222"></body></html>' }); const f = path.join(PRISES, u); if (!fs.existsSync(f)) return r.fulfill({ status: 404, body: '' }); return r.fulfill({ status: 200, contentType: 'image/jpeg', body: fs.readFileSync(f) }); });
  await p.goto('http://prises.local/'); await p.addScriptTag({ path: VFX + '/cards.js' }); await p.addScriptTag({ path: VFX + '/familiersanim.js' }); await p.addScriptTag({ path: VFX + '/cardart.js' });
  if (LANG !== 'fr') await p.evaluate(noms => { const P = CanvasRenderingContext2D.prototype, ecrit = P.fillText; P.fillText = function (s, x, y) { const n = noms[String(s).replace(/\u200a/g, ' ')]; if (!n) return ecrit.apply(this, arguments); const t = s.includes('\u200a') ? n.split('').map((q, i) => i % 2 ? '\u200a' : q).join('') : n; const w = this.measureText(t).width; this.save(); this.translate(x, y); if (w > 404) this.scale(404 / w, 404 / w); ecrit.call(this, t, 0, 0); this.restore(); }; }, NOMS());
  for (const f of FILMS) await p.addScriptTag({ path: path.join(CINE, f) });
  const fonts = {}, imgs = { papier: 'data:image/png;base64,' + fs.readFileSync(VFX + '/outils/papier.png').toString('base64') }; for (const k in FONTS) fonts[k] = fs.readFileSync(path.join(UNITY, FONTS[k])).toString('base64'); for (const k in IMGS) { const f = path.join(UNITY, IMGS[k]); if (fs.existsSync(f)) imgs[k] = 'data:image/png;base64,' + fs.readFileSync(f).toString('base64'); else console.log('absente', f); }
  for (const d of ['/pieces/', '/pieces_' + LANG + '/']) for (const f of fs.existsSync(__dirname + d) ? fs.readdirSync(__dirname + d) : []) imgs[f.replace(/\.\w+$/, '')] = 'data:image/' + (f.endsWith('.png') ? 'png' : 'jpeg') + ';base64,' + fs.readFileSync(__dirname + d + f).toString('base64'); // pieces_en : les mêmes, leurs mots en anglais
  await p.evaluate(async ({ fonts, imgs, lang, muet, lent }) => { for (const k in fonts) { const ff = new FontFace(k, 'url(data:font/ttf;base64,' + fonts[k] + ')'); await ff.load(); document.fonts.add(ff); } CN.img = {}; for (const k in imgs) { const i = new Image(); i.src = imgs[k]; await i.decode(); CN.img[k] = i; } CN.paperImg = CN.img.papier; window.LANGUE = lang; window.MUET = muet; window.LENT = lent; }, { fonts, imgs, lang: LANG, muet: !!process.env.MUET, lent: +(process.env.LENT || 0) });
  const prises = fs.existsSync(PRISES) ? fs.readdirSync(PRISES).filter(n => fs.existsSync(path.join(PRISES, n, LANG))).reduce((o, n) => { o[n] = fs.readdirSync(path.join(PRISES, n, LANG)).filter(x => x.endsWith('.jpg')).length; return o; }, {}) : {}; await p.evaluate(x => { window.PRISES = x; }, prises);
  for (const f of ['base.js', 'dessins.js', 'heros.js', 'melchi.js', 'plan.js', 'actes1.js', 'gags.js', 'neufs.js', 'actes2.js', 'actes3.js', 'boucles.js', 'essai.js']) if (fs.existsSync(path.join(__dirname, f))) await p.addScriptTag({ path: path.join(__dirname, f) });
  const save = (d, f) => fs.writeFileSync(f, Buffer.from(d.split(',')[1], 'base64')); const nom = d => path.join(__dirname, 'out', (process.env.OUT || d) + '.jpg');
  try {
    if (mode === 'planche' || mode === 'temps') {
      const ts = mode === 'temps' ? a[0].split(',').map(Number) : Array.from({ length: +a[2] }, (_, i) => +a[0] + (+a[1] - +a[0]) * i / (+a[2] - 1 || 1)); const off = mode === 'temps' ? 1 : 3, cols = +(a[off] || 5), w = +(a[off + 1] || 380);
      save(await p.evaluate(([ts, c, w]) => window.TR.planche(ts, c, w), [ts, cols, w]), nom('planche')); console.log(nom('planche'));
    } else if (mode === 'image') { save(await p.evaluate(b => window.TR.jpg(Math.round(b * 25), 0.92), +a[0]), nom('image_' + a[0])); console.log(nom('image_' + a[0])); }
    else if (mode === 'calc') console.log(JSON.stringify(await p.evaluate(s => (0, eval)(s), a[0])));
    else if (mode === 'boucles') console.log(await p.evaluate(() => Object.keys(TR.boucles).map(k => k + ' : ' + TR.bduree(k) + ' images, ' + (TR.bduree(k) / 60).toFixed(1) + ' s').join('\n')));
    else if (mode === 'bplanche') { save(await p.evaluate(([n, k, c, w]) => window.TR.bplanche(n, k, c, w), [a[0], +a[1], +(a[2] || 5), +(a[3] || 390)]), nom('boucle_' + a[0])); console.log(nom('boucle_' + a[0])); }
    else if (mode === 'boucle') { const dir = a[1], part = +(a[2] || 0), parts = +(a[3] || 1), N = await p.evaluate(n => TR.bduree(n), a[0]); fs.mkdirSync(dir, { recursive: true }); for (let f = part; f < N; f += parts) save(await p.evaluate(([n, f]) => window.TR.bjpg(n, f), [a[0], f]), path.join(dir, String(f).padStart(5, '0') + '.jpg')); console.log(a[0] + ' : ' + N + ' images'); }
    else if (mode === 'video') { const dir = a[0], f0 = +a[1], f1 = +a[2], part = +(a[3] || 0), parts = +(a[4] || 1); fs.mkdirSync(dir, { recursive: true }); const t0 = Date.now(); let n = 0; for (let f = f0; f < f1; f++) { if (f % parts !== part) continue; save(await p.evaluate(f => window.TR.jpg(f, 0.95), f), path.join(dir, String(f).padStart(5, '0') + '.jpg')); n++; } console.log(n + ' images en ' + ((Date.now() - t0) / 1000).toFixed(0) + ' s'); }
  } finally { await b.close(); }
})();
