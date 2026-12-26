// Chaque événement dans son lieu (demande de Loïc, 10 décembre : « je veux que chaque event, comme pour les backroom, soit mieux travaillé »).
//   node scenes.js <dossier Resources d'Unity> [dossier des maquettes] [id id …]
// Pour chaque lieu (scenes/*.js, une fonction par événement), écrit :
//   Resources/Decors/scene_<id>.png           le décor, 1920 x 1080
//   Resources/Ui/scene_<id>_<pièce>.png       les pièces qui bougent et les réponses à cliquer (fond transparent)
//   Resources/Scenes/scene_<id>.json          où elles sont, leurs horloges, leurs bruits (lu par CombatScreen.Scenes.cs)
// et, si on donne un dossier, une maquette de l'écran entier (<id>.png) avec les textes de l'événement (lus dans ArcanaContent.cs).
// FILM=4 devant la commande : en plus, 4 s d'images de la maquette (film_<id>/000.jpg…, 12 par seconde) ; film_scenes.py en fait un film sonore.
// Les .meta des fichiers nouveaux sont copiés d'un voisin avec un nouvel identifiant ; un fichier déjà là garde le sien. Ré-export identique.
//
// Deux mises en page (voir CombatScreen.Scenes.cs) :
//   « objets » : le lieu en pleine lumière, ses choses à choisir à gauche de x 940 ; les réponses sur une colonne de papier dans la moitié vide
//                (COL dans scenekit.js : milieu x 1250, 580 de large ; S.colonne(x) la déplace) (demandes de Loïc des 22 et 23 décembre).
//                VOTE=1 devant la commande : la maquette une fois la deuxième réponse choisie ;
//   « heros »  : vote où l'on désigne un joueur ; le titre se lit sur l'enseigne du haut (x 500 à 1420, y 72 à 336), les cartes des joueurs
//                se tiennent sur la bande du milieu (y 409 à 721, noms à y 751), la chose de l'événement est à gauche (x 40 à 470, y 290 à 1000),
//                « Personne » à droite (x 1610 à 1840), le ruban du vocal à (960, 842), la ligne d'attente à y 962.
// Zones à laisser calmes partout : la colonne des PV des autres (x 0 à 490, y 66 à 270), la bande du Lecteur (x 210 à 1710, y 1020 à 1075).
// La feuille claire de cette colonne (scenekit.js, fiche) couvre x 0 à 506, y 40 à 292 avec ses rubans et son ombre : rien ne s'y glisse
// à moitié (12 déc. : l'enseigne du Guichet, de petits nuages et le soleil d'Agartha n'en sortaient qu'à demi).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const RES = process.argv[2], MOCKS = process.argv[3] && process.argv[3] !== '-' ? process.argv[3] : null, ONLY = process.argv.slice(4);
if (!RES) { console.log('usage : node scenes.js <Resources> [maquettes|-] [ids…]'); process.exit(1); }

// ---------- les textes des événements, pour les maquettes : lus dans les règles (ArcanaContent.cs, et ArcanaPages.cs pour ceux des Pages du Livre)
function readEvents() {
  const src = ['ArcanaContent.cs', 'ArcanaPages.cs'].map(f => path.resolve(HERE, '../../Prototype/Rules/Arcana', f)).filter(f => fs.existsSync(f)).map(f => fs.readFileSync(f, 'utf8')).join('\n');
  const lit = s => { const out = []; const re = /"((?:[^"\\]|\\.)*)"/g; let m; while ((m = re.exec(s))) out.push(m[1].replace(/\\"/g, '"')); return out; };
  const field = (chunk, name) => { const i = chunk.indexOf(name + ' = '); if (i < 0) return ''; let j = i + name.length + 3, s = '';
    // une suite de chaînes jointes par +
    for (;;) { while (/\s/.test(chunk[j])) j++; if (chunk[j] !== '"') break; let k = j + 1; while (chunk[k] !== '"' || chunk[k - 1] === '\\') k++; s += chunk.slice(j + 1, k).replace(/\\"/g, '"'); j = k + 1; while (/\s/.test(chunk[j])) j++; if (chunk[j] !== '+') break; j++; }
    return s; };
  const opts = s => { const out = []; const re = /Opt\(("(?:[^"\\]|\\.)*")\s*,\s*("(?:[^"\\]|\\.)*")/g; let m; while ((m = re.exec(s))) out.push({ label: lit(m[1])[0], text: lit(m[2])[0] }); return out; };
  const ev = {};
  src.split('new VoteEvent {').slice(1).forEach(raw => {
    const id = (raw.match(/Id = "([^"]+)"/) || [])[1]; if (!id) return;
    let chunk = raw; const end = chunk.search(/\}\s*\}\);|\}\s*\};/); if (end > 0) chunk = chunk.slice(0, end + 1);
    const oi = chunk.indexOf('Options = {'), oe = chunk.length;
    const body = oi >= 0 ? chunk.slice(oi, oe) : '';
    const extraI = chunk.indexOf('Extra = Opt('), spoilI = chunk.indexOf('Spoiled = Opt(');
    ev[id] = { id, name: (chunk.match(/Name = "([^"]+)"/) || [])[1], text: field(chunk, 'Text'), rules: field(chunk, 'Rules'),
      mode: (chunk.match(/Mode = VoteMode\.(\w+)/) || [])[1], vocal: /Vocal = true/.test(chunk), secs: +((chunk.match(/DiscussSeconds = (\d+)/) || [])[1] || 0),
      options: opts(body.replace(/Extra = Opt\([^;]*$/, '').replace(/Spoiled = Opt\([^;]*$/, '')), extra: extraI >= 0 ? opts(chunk.slice(extraI))[0] : null, spoil: spoilI >= 0 ? opts(chunk.slice(spoilI))[0] : null };
  });
  // les zones secrètes (une par chapitre) : leurs textes sont dans FlowContent.cs (SecretEvent)
  const flow = path.resolve(HERE, '../../Prototype/Rules/Flow/FlowContent.cs');
  if (fs.existsSync(flow)) fs.readFileSync(flow, 'utf8').split('new ChapterDef').slice(1).forEach(raw => {
    const id = (raw.match(/Id = "([^"]+)"/) || [])[1], labels = raw.match(/SecretLabels = new\[\] \{([^}]*)\}/); if (!id || !labels) return;
    const gain = ['Chacun choisit un souvenir parmi trois cartes et perd 6 PV.', 'Chacun améliore une carte au hasard. Un œil de Melchisédech se rouvre.', 'Il ne se passe rien.'];
    ev['secret_' + id] = { id: 'secret_' + id, name: field(raw, 'SecretName'), text: "Au bout d'une ficelle rouge : « " + field(raw, 'SecretSign') + ' » ' + field(raw, 'SecretText'), rules: '', mode: 'Secret', vocal: true, secs: 45,
      options: lit(labels[1]).map((label, i) => ({ label, text: gain[i] })), extra: null, spoil: null };
  });
  return ev;
}

(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error' || m.type() === 'log') console.log(m.text()); });
  // FONTS=<dossier> devant la commande : pour un clone partiel qui n'a pas Art/Fonts
  const fonts = process.env.FONTS || path.join(UNITY, 'Art/Fonts'), F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body style="margin:0"></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  // le papier de l'intro : sa matière passe sur chaque décor et chaque pièce (peinture.js)
  await p.evaluate(async src => { const img = new Image(); img.src = src; await img.decode(); window.__papier = img; }, 'data:image/png;base64,' + fs.readFileSync(path.join(HERE, 'outils/papier.png')).toString('base64'));
  // les cartes des héros (première image de leur planche), pour les maquettes des votes qui désignent un joueur
  await p.evaluate(async src => { window.__heros = await Promise.all(src.map(async u => { const i = new Image(); i.src = u; await i.decode(); return i; })); }, MOCKS ? ['rat', 'crapaud', 'hibou', 'serpent'].map(h => 'data:image/png;base64,' + fs.readFileSync(path.join(UNITY, 'Resources/CardFlips/flip_' + h + '.png')).toString('base64')) : []);
  // les signes des héros et le voile de la colonne des PV, pour les mêmes maquettes
  await p.evaluate(async o => { window.__signes = {}; for (const k in o) { const i = new Image(); i.src = o[k]; await i.decode(); if (k === 'voile') window.__voile = i; else window.__signes[k] = i; } }, MOCKS ? Object.fromEntries([['rat', 'signe_rat'], ['crapaud', 'signe_crapaud'], ['hibou', 'signe_hibou'], ['serpent', 'signe_serpent'], ['voile', 'voile_papier']].map(q => [q[0], path.join(UNITY, q[0] === 'voile' ? 'Resources/Ui' : 'Art/UI', q[1] + '.png')]).filter(q => fs.existsSync(q[1])).map(q => [q[0], 'data:image/png;base64,' + fs.readFileSync(q[1]).toString('base64')])) : {});
  for (const f of ['cards.js', 'ui.js', 'lieux.js', 'peinture.js', 'familiersanim.js', 'cardart.js', 'cardchats.js', 'scenekit.js']) await p.addScriptTag({ path: path.join(HERE, f) });
  for (const f of fs.readdirSync(path.join(HERE, 'scenes')).filter(f => f.endsWith('.js')).sort()) await p.addScriptTag({ path: path.join(HERE, 'scenes', f) });
  await p.evaluate(v => { window.__vote = v; }, !!process.env.VOTE);
  const events = readEvents();
  const ids = await p.evaluate(() => Object.keys(window.SCENES));
  const want = ONLY.length ? ids.filter(i => ONLY.includes(i)) : ids;
  const metaOf = (model, file) => { if (fs.existsSync(file + '.meta')) return; const m = fs.readFileSync(model, 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')); fs.writeFileSync(file + '.meta', m); };
  const UI_META = path.join(RES, 'Ui/porte_neon.png.meta'), DEC_META = [path.join(RES, 'Decors/backrooms_piece.jpg.meta'), path.join(RES, 'Decors/backrooms_piece.png.meta')].find(f => fs.existsSync(f)), JSON_META = path.join(RES, 'Audio/voix_off.json.meta');
  fs.mkdirSync(path.join(RES, 'Scenes'), { recursive: true });
  if (!fs.existsSync(path.join(RES, 'Scenes.meta'))) fs.writeFileSync(path.join(RES, 'Scenes.meta'), fs.readFileSync(path.join(RES, 'Ui.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  // l'étiquette des réponses : une seule pour tous les lieux
  const shared = await p.evaluate(() => window.SK.shared());
  for (const k of Object.keys(shared)) { const f = path.join(RES, 'Ui', k + '.png'); fs.writeFileSync(f, Buffer.from(shared[k].split(',')[1], 'base64')); metaOf(UI_META, f); }
  for (const id of want) {
    const out = await p.evaluate(({ id, ev, mock, film }) => window.SK.build(id, ev, mock, film), { id, ev: events[id] || null, mock: !!MOCKS, film: Number(process.env.FILM || 0) });
    // le décor part en JPEG (qualité 0,95) : peint avec le grain du papier, un PNG pèse 3 Mo, le JPEG 300 Ko, sans différence à l'œil.
    // Unity le charge par son nom, sans extension ; le .meta de l'ancien PNG suit (même guid).
    const dec = path.join(RES, 'Decors', 'scene_' + id + '.jpg'), old = path.join(RES, 'Decors', 'scene_' + id + '.png');
    if (fs.existsSync(old)) fs.unlinkSync(old);
    if (fs.existsSync(old + '.meta')) { if (fs.existsSync(dec + '.meta')) fs.unlinkSync(old + '.meta'); else fs.renameSync(old + '.meta', dec + '.meta'); }
    fs.writeFileSync(dec, Buffer.from(out.decor.split(',')[1], 'base64')); metaOf(DEC_META, dec);
    if (out.decorInfo) { const inf = path.join(RES, 'Decors', 'scene_' + id + '_info.jpg'); fs.writeFileSync(inf, Buffer.from(out.decorInfo.split(',')[1], 'base64')); metaOf(DEC_META, inf); }
    for (const k of Object.keys(out.pieces)) { const f = path.join(RES, 'Ui', k + '.png'); fs.writeFileSync(f, Buffer.from(out.pieces[k].split(',')[1], 'base64')); metaOf(UI_META, f); }
    const js = path.join(RES, 'Scenes', 'scene_' + id + '.json'); fs.writeFileSync(js, JSON.stringify(out.spec, null, 1) + '\n'); metaOf(JSON_META, js);
    if (MOCKS && out.mock) { fs.mkdirSync(MOCKS, { recursive: true }); fs.writeFileSync(path.join(MOCKS, id + '.png'), Buffer.from(out.mock.split(',')[1], 'base64')); }
    if (MOCKS && out.film) { const d = path.join(MOCKS, 'film_' + id); fs.mkdirSync(d, { recursive: true }); out.film.forEach((u, i) => fs.writeFileSync(path.join(d, String(i).padStart(3, '0') + '.jpg'), Buffer.from(u.split(',')[1], 'base64'))); fs.writeFileSync(path.join(d, 't0.txt'), String(out.filmT0)); }
    console.log(id + ' : ' + Object.keys(out.pieces).length + ' pièces, ' + out.spec.objets.length + ' réponses, ' + out.spec.calques.length + ' calques');
  }
  await b.close();
})();
