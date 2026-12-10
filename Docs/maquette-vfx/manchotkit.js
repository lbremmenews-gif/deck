// Exporte les images du Manchot (la machine à sous du Carole Hotel) pour Unity.  node manchotkit.js <Resources/Decors> <Resources/Ui>
// Dessins : manchot.js. Chaque pièce est découpée à sa place d'écran : CombatScreen.Slot.cs la repose au même endroit (coin haut gauche, taille).
// Écrit aussi le .meta de chaque image nouvelle (décor = texture, pièce = sprite), copié sur un modèle du même dossier ; ré-export identique.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
(async () => {
  const outD = process.argv[2], outU = process.argv[3];
  if (!outD || !outU) { console.log('usage : node manchotkit.js <Resources/Decors> <Resources/Ui>'); process.exit(1); }
  const fonts = process.env.FONTS || path.resolve(__dirname, '../../Unity/Assets/_Project/Art/Fonts');
  const F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js', 'lieux.js', 'manchot.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paperFile = [path.resolve(__dirname, 'out/paper_0.png'), path.resolve(__dirname, 'outils/papier.png')].find(f => fs.existsSync(f));
  const paper = 'data:image/png;base64,' + fs.readFileSync(paperFile).toString('base64');
  const files = await p.evaluate(async (paper) => {
    const K = window.inkKit, L = window.lieux, M = window.manchot, G = M.G, res = {};
    const img = new Image(); img.src = paper; await img.decode();
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/png'); };
    const crop = (name, x0, y0, w, h, fn) => mk(name, w, h, x => { x.translate(-x0, -y0); fn(x); });
    const FU = M.FULL, HA = M.HALL;
    // ---------------- l'écran de la machine (CombatScreen.Slot.cs, DrawSlot) ----------------
    mk('D:manchot_coin', 1920, 1080, x => { x.drawImage(img, 0, 0, 1920, 1080); M.corner(x); });
    const full = parts => x => M.machine(x, FU.ox, FU.oy, 1, { parts });
    crop('manchot_corps', 480, 180, 900, 900, full(['body']));
    crop('manchot_aureole', 796, 186, 268, 74, full(['halo']));
    crop('manchot_feux_a', 600, 240, 660, 240, full(['bulbsA']));
    crop('manchot_feux_b', 600, 240, 660, 240, full(['bulbsB']));
    crop('manchot_oeil_ouvert', 480, 180, 900, 580, full(['eyeOpen']));
    crop('manchot_oeil_reptile', 480, 180, 900, 580, full(['eyeReptile']));
    crop('manchot_vitre', 680, 556, 500, 216, full(['glass']));
    crop('manchot_queue', 1010, 907, 76, 86, full(['tail']));
    crop('manchot_rotule', FU.ox + G.hub[0] - 30, FU.oy + G.hub[1] - 30, 60, 60, full(['hub']));
    // le bras : l'épaule (le pivot) à (80, 345) dans une image de 150 x 360
    mk('manchot_bras', 150, 360, x => { x.translate(80, 345); M.arm(x, K.rnd(2509)); });
    // les six symboles des roues, nets et filés (cases de 150 x 150)
    M.SYMBOLS.forEach((s, i) => {
      mk('manchot_' + s, 150, 150, x => { M.cell(x, K.rnd(2610 + i), 0, 0, 150, 150); M.symbol(x, K.rnd(2600 + i), s, 75, 75, 138); });
      mk('manchot_' + s + '_flou', 150, 150, x => { M.cell(x, K.rnd(2620 + i), 0, 0, 150, 150); M.symbolBlur(x, K.rnd(2630 + i), s, 75, 75, 138); });
      // seul, sans sa case : le tableau des gains, et ce qui sort de la bouche (le pain, la fiole)
      mk('manchot_' + s + '_seul', 120, 120, x => M.symbol(x, K.rnd(2640 + i), s, 60, 62, 118));
    });
    // le lézard qui sort de la bouche : le cou entre dans la bouche en (300, 110)
    mk('manchot_bete', 310, 200, x => { x.translate(300, 110); M.beast(x, K.rnd(2970)); });
    // ---------------- la machine du hall (CombatScreen.Slot.cs, SlotHall) : même découpe pour toutes ses pièces ----------------
    const H = [1686, 636, 234, 262], small = parts => x => M.machine(x, HA.ox, HA.oy, HA.k, { small: 1, parts, reels: [1, 0, 5] });
    crop('manchot_petit', H[0], H[1], H[2], H[3], small(['body', 'reels', 'glass', 'halo']));
    crop('manchot_petit_feux_a', H[0], H[1], H[2], H[3], small(['bulbsA']));
    crop('manchot_petit_feux_b', H[0], H[1], H[2], H[3], small(['bulbsB']));
    crop('manchot_petit_oeil', H[0], H[1], H[2], H[3], small(['eyeOpen']));
    crop('manchot_petit_reptile', H[0], H[1], H[2], H[3], small(['eyeReptile']));
    crop('manchot_petit_queue', H[0], H[1], H[2], H[3], small(['tail']));
    crop('manchot_petit_rotule', H[0], H[1], H[2], H[3], small(['hub']));
    // le petit bras : l'épaule à (24, 100) dans une image de 44 x 110
    mk('manchot_petit_bras', 44, 110, x => { x.translate(24, 100); x.scale(HA.k, HA.k); M.armSmall(x, HA.k); });
    return res;
  }, paper);
  const meta = (file, model, sprite) => { if (fs.existsSync(file + '.meta') || !fs.existsSync(model)) return; let m = fs.readFileSync(model, 'utf8'); const guid = crypto.randomBytes(16).toString('hex'); m = m.replace(/guid: [0-9a-f]{32}/, 'guid: ' + guid); if (sprite) m = m.replace(/second: .*_0/, 'second: ' + path.basename(file, '.png') + '_0'); fs.writeFileSync(file + '.meta', m); };
  let n = 0; for (const k in files) { const dec = k.startsWith('D:'), dir = dec ? outD : outU, file = path.join(dir, k.replace('D:', '') + '.png'); fs.writeFileSync(file, Buffer.from(files[k].split(',')[1], 'base64')); meta(file, dec ? path.join(outD, 'lavis_chien.png.meta') : path.join(outU, 'cle_chambre.png.meta'), !dec); n++; }
  console.log(n, 'images'); await b.close();
})();
