// node lieuxshot.js <sortie.png> <hall|comptoir|carte|tribunal|menu|...> : maquettes des écrans hors combat (lieux.js + lieuxmocks.js).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const fonts = process.env.FONTS || ['../../Unity/Assets/_Project/Art/Fonts', '../proto/Unity/Assets/_Project/Art/Fonts'].map(d => path.resolve(__dirname, d)).find(d => fs.existsSync(d));
  const F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => console.log('LOG', m.text()));
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js', 'lieux.js', 'lieuxmocks.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(['out/paper_0.png', 'outils/papier.png'].map(f => path.resolve(__dirname, f)).find(f => fs.existsSync(f))).toString('base64');
  const d = await p.evaluate(async ([paper, what]) => { const img = new Image(); img.src = paper; await img.decode(); const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d'); window.drawLieuMock(x, img, what); return c.toDataURL('image/png'); }, [paper, process.argv[3] || 'hall']);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64')); await b.close();
})();
