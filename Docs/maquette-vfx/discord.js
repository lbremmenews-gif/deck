// Le bouton « Rejoindre le Discord » (25 décembre) : la plaque bleue de l'accueil en petit, et le symbole de Discord. Mesures Dc… lues dans UI/TitleMenu.Discord.cs.
//   bouton_discord : la plaque de l'accueil et de la couverture ; bouton_discord_grand : celle du message « en vocal sur Discord » ; bouton_discord_court : celle du salon ;
//   discord_symbole : le symbole officiel, en blanc (tracé de Simple Icons, CC0). C'est une marque de Discord : on ne le redessine pas, on ne le penche pas, et il
//   ne se pose qu'en blanc, en noir ou en bleu Discord (https://discord.com/branding). Le jeu écrit le texte lui-même, dans sa langue.
//   node discord.js <Resources/Ui>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project');
const SYMBOLE = 'M20.317 4.3698a19.7913 19.7913 0 00-4.8851-1.5152.0741.0741 0 00-.0785.0371c-.211.3753-.4447.8648-.6083 1.2495-1.8447-.2762-3.68-.2762-5.4868 0-.1636-.3933-.4058-.8742-.6177-1.2495a.077.077 0 00-.0785-.037 19.7363 19.7363 0 00-4.8852 1.515.0699.0699 0 00-.0321.0277C.5334 9.0458-.319 13.5799.0992 18.0578a.0824.0824 0 00.0312.0561c2.0528 1.5076 4.0413 2.4228 5.9929 3.0294a.0777.0777 0 00.0842-.0276c.4616-.6304.8731-1.2952 1.226-1.9942a.076.076 0 00-.0416-.1057c-.6528-.2476-1.2743-.5495-1.8722-.8923a.077.077 0 01-.0076-.1277c.1258-.0943.2517-.1923.3718-.2914a.0743.0743 0 01.0776-.0105c3.9278 1.7933 8.18 1.7933 12.0614 0a.0739.0739 0 01.0785.0095c.1202.099.246.1981.3728.2924a.077.077 0 01-.0066.1276 12.2986 12.2986 0 01-1.873.8914.0766.0766 0 00-.0407.1067c.3604.698.7719 1.3628 1.225 1.9932a.076.076 0 00.0842.0286c1.961-.6067 3.9495-1.5219 6.0023-3.0294a.077.077 0 00.0313-.0552c.5004-5.177-.8382-9.6739-3.5485-13.6604a.061.061 0 00-.0312-.0286zM8.02 15.3312c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9555-2.4189 2.157-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.9555 2.4189-2.1569 2.4189zm7.9748 0c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9554-2.4189 2.1569-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.946 2.4189-2.1568 2.4189Z';
(async () => {
  const out = process.argv[2], C = {};
  for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/TitleMenu.Discord.cs'), 'utf8').matchAll(/\b(Dc[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent(''); await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const r = await p.evaluate(({ C, SYMBOLE }) => {
    const K = window.inkKit, CREAM = '#f1e7cd', BLEU = '#2b4f8f', RAYON = '#365da0', res = {};
    const mk = (n, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; fn(c.getContext('2d')); res[n] = c.toDataURL(); };
    const trace = (x, pts) => { x.beginPath(); pts.forEach((a, i) => i ? x.lineTo(...a) : x.moveTo(...a)); x.closePath(); };
    // la plaque de « Jouer à plusieurs » (accueil.js) : coins de ticket, rayons, bord cousu ; ici les rayons partent du symbole, qui les couvre
    const plaque = (n, W, H, cx, seed) => mk(n, W * 2, H * 2, x => {
      const w = W * 2, h = H * 2, q = h * .15, u = .7, form = d => [[d + q, d], [w - 8 - d - q, d], [w - 8 - d - q, d + q * u], [w - 8 - d, d + q * u], [w - 8 - d, h - 11 - d - q * u], [w - 8 - d - q, h - 11 - d - q * u], [w - 8 - d - q, h - 11 - d], [d + q, h - 11 - d], [d + q, h - 11 - d - q * u], [d, h - 11 - d - q * u], [d, d + q * u], [d + q, d + q * u]];
      x.save(); x.translate(6, 8); x.fillStyle = 'rgba(21,19,26,.34)'; trace(x, form(4)); x.fill(); x.restore();
      K.setAmp(1.7); K.shape(x, K.rnd(seed), form(5), BLEU, 0);
      x.save(); trace(x, form(5)); x.clip(); x.fillStyle = RAYON;
      for (let k = 0; k < 14; k++) { const a = k * Math.PI / 7 + .1; trace(x, [[cx * 2, h / 2], [cx * 2 + 1400 * Math.cos(a), h / 2 + 1400 * Math.sin(a)], [cx * 2 + 1400 * Math.cos(a + .2), h / 2 + 1400 * Math.sin(a + .2)]]); x.fill(); } x.restore();
      K.shape(x, K.rnd(seed), form(5), null, 7.5);
      x.strokeStyle = CREAM; x.lineWidth = 2.6; x.setLineDash([13, 9]); x.lineCap = 'round'; trace(x, form(15)); x.stroke();
    });
    plaque('bouton_discord', C.DcW, C.DcH, C.DcPic, 7301);
    plaque('bouton_discord_grand', C.DcBigW, C.DcBigH, C.DcBigPic, 7302);
    plaque('bouton_discord_court', C.DcSmallW, C.DcSmallH, C.DcSmallPic, 7303);
    // le symbole remplit 24 sur 18,3 dans son dessin d'origine : on le cadre au plus près, sans le déformer
    mk('discord_symbole', 148, 114, x => { const z = 6; x.translate(74 - 12 * z, 57 - 12 * z); x.scale(z, z); x.fillStyle = '#fff'; x.fill(new Path2D(SYMBOLE)); });
    return res;
  }, { C, SYMBOLE });
  await b.close();
  for (const n in r) { const f = path.join(out, n + '.png'); fs.writeFileSync(f, Buffer.from(r[n].split(',')[1], 'base64'));
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/page_enluminure.png.meta'), 'utf8').replace(/guid: \w+/, 'guid: ' + crypto.createHash('md5').update(n).digest('hex')).replaceAll('jouet_salem_0', n + '_0')); }
})();
