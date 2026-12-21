// REMPLACÉ le 13 décembre par fondslivre.js et fondslivrekit.js (les combats dans le Livre ; Loïc trouvait ces fonds laids et chargés
// derrière les cartes). Ne plus lancer cet outil : il écraserait les fonds du jeu (Resources/Decors/fond_combat_*.jpg).
// Les fonds de combat peints (demande de Loïc, 12 décembre : « le fond dans les combats aussi, tout le jeu doit être plus beau »).
// Avant : du papier pâle et un décor au trait presque effacé. Maintenant, chaque combat a son lieu peint comme les lieux des événements :
// un ciel, une lumière, des plans qui s'éloignent, un sol clair où les cartes se tiennent, et le décor du combat (decors.js) posé dedans
// comme un découpage de papier. Le haut à gauche garde une feuille claire sous la colonne des autres joueurs ; le bas s'assombrit sous la main.
//   node fonds.js <dossier Resources/Decors d'Unity> [dossier de contrôle] [ch1 | ch3_boss …]
// Écrit fond_combat_<rencontre>.jpg (1920 x 1080), un par rencontre des six lieux (ch1_a … ch6_boss), plus fond_combat_main (la Main de Dieu),
// fond_combat_revelation (le possédé révélé) et fond_combat_final (Melchisédech joué par le possédé). Les .meta neufs sont copiés d'un voisin.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname;
const OUT = process.argv[2], CTL = process.argv[3] && process.argv[3] !== '-' ? process.argv[3] : null, ONLY = process.argv.slice(4);
if (!OUT) { console.log('usage : node fonds.js <Resources/Decors> [contrôle|-] [ids…]'); process.exit(1); }
(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error' || m.type() === 'log') console.log(m.text()); });
  await p.setContent('<html><body style="margin:0"></body></html>');
  await p.evaluate(async src => { const img = new Image(); img.src = src; await img.decode(); window.__papier = img; }, 'data:image/png;base64,' + fs.readFileSync(path.join(HERE, 'outils/papier.png')).toString('base64'));
  for (const f of ['cards.js', 'ui.js', 'peinture.js']) await p.addScriptTag({ path: path.join(HERE, f) });
  // le décor au trait de chaque combat (decors.js), repris tel quel mais plus appuyé, sans ses lavis ni ses lignes de fond (le lieu peint les remplace)
  let src = fs.readFileSync(path.join(HERE, 'decors.js'), 'utf8');
  src = src.replace('const A = a => { ctx.globalAlpha = a; };', 'const A = a => { ctx.globalAlpha = Math.min(1, a * (window.__boost || 1.7)); };')
    .replace(/const wash = .*$/m, 'const wash = () => {};')
    .replace('window.inkUI.fightDecor = fightDecor;', 'window.inkUI.fightMotif = fightDecor;')
    // la note du Complotiste : rouge sur un fond clair, crème sur un mur sombre ou rouge (fondskit.js pose window.__noteCol)
    .replace("ctx.fillStyle = RED; ctx.textAlign = 'left'; ctx.fillText(txt, 0, 0);", "ctx.fillStyle = window.__noteCol ? window.__noteCol(x, y) : RED; ctx.textAlign = 'left'; ctx.fillText(txt, 0, 0);");
  if (!src.includes('window.__noteCol')) { console.log('ERR : la note de decors.js a changé, la couleur selon le fond n\'est pas branchée'); process.exit(1); }
  const lines = src.split('\n'); let head = false;
  for (let i = 0; i < lines.length; i++) {
    if (/^    if \(ch === \d\) \{/.test(lines[i])) { head = true; continue; }
    if (head && /^      if \(slot === 'a'\)/.test(lines[i])) head = false;
    if (head && /^      (A\(|wash\(|\[450)/.test(lines[i])) lines[i] = '';
  }
  await p.addScriptTag({ content: lines.join('\n') });
  await p.addScriptTag({ path: path.join(HERE, 'fondskit.js') });
  const ids = await p.evaluate(() => window.FONDS.ids);
  const want = ONLY.length ? ids.filter(i => ONLY.some(o => i.startsWith(o))) : ids;
  fs.mkdirSync(OUT, { recursive: true });
  const model = [path.join(OUT, 'scene_champ.jpg.meta'), path.join(HERE, '../../Unity/Assets/_Project/Resources/Decors/scene_champ.jpg.meta')].find(f => fs.existsSync(f));
  for (const id of want) {
    const d = await p.evaluate(id => window.FONDS.paint(id).toDataURL('image/jpeg', 0.9), id);
    const file = path.join(OUT, 'fond_combat_' + id + '.jpg'); fs.writeFileSync(file, Buffer.from(d.split(',')[1], 'base64'));
    if (model && !fs.existsSync(file + '.meta')) fs.writeFileSync(file + '.meta', fs.readFileSync(model, 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(want.length + ' fonds');
  // les deux grains de la vie du fond, dans Resources/Ui (à côté de Resources/Decors)
  const UI = path.join(OUT, '../Ui');
  if (!ONLY.length && fs.existsSync(path.join(UI, 'porte_neon.png.meta'))) {
    for (const n of await p.evaluate(() => Object.keys(window.FONDS.pieces))) {
      const d = await p.evaluate(n => window.FONDS.pieces[n]().toDataURL('image/png'), n);
      const file = path.join(UI, n + '.png'); fs.writeFileSync(file, Buffer.from(d.split(',')[1], 'base64'));
      if (!fs.existsSync(file + '.meta')) fs.writeFileSync(file + '.meta', fs.readFileSync(path.join(UI, 'porte_neon.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
    }
  }
  if (CTL) {
    fs.mkdirSync(CTL, { recursive: true });
    // la peinture de l'écran de démarrage, sans ses traits d'encre (outils/titre.py les repose)
    fs.writeFileSync(path.join(CTL, 'titre_peint.png'), Buffer.from((await p.evaluate(() => window.FONDS.titre().toDataURL('image/png'))).split(',')[1], 'base64'));
    const groups = {}; want.forEach(id => { const g = /^ch\d/.test(id) ? id.slice(0, 3) : 'autres'; (groups[g] = groups[g] || []).push(id); });
    for (const g of Object.keys(groups)) {
      const d = await p.evaluate(list => window.FONDS.sheet(list).toDataURL('image/jpeg', 0.88), groups[g]);
      fs.writeFileSync(path.join(CTL, 'fonds_' + g + '.jpg'), Buffer.from(d.split(',')[1], 'base64'));
    }
    if (ONLY.length === 1 && want.length === 1) { const d = await p.evaluate(id => window.FONDS.mock(id).toDataURL('image/jpeg', 0.9), want[0]); fs.writeFileSync(path.join(CTL, 'fond_' + want[0] + '.jpg'), Buffer.from(d.split(',')[1], 'base64')); }
  }
  await b.close();
})();
