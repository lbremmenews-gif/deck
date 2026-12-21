// node manchotshot.js <dossier> : aperçus du Manchot (la machine à sous du Carole Hotel). Écrit hall.png, hall_vide.png, machine.png, machine_cagnotte.png,
// machine_lezard.png, planche.png dans le dossier. Même trait que le jeu : cards.js, ui.js, lieux.js, lieuxmocks.js, manchot.js.
// Les textes posés par le jeu (tableau des gains, feuille du tirage, boutons) sont imités ici aux places de CombatScreen.Slot.cs.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2] || '.';
  const fonts = process.env.FONTS || path.resolve(__dirname, '../../Unity/Assets/_Project/Art/Fonts');
  const F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => console.log('LOG', m.text()));
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js', 'lieux.js', 'lieuxmocks.js', 'manchot.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(['out/paper_0.png', 'outils/papier.png'].map(f => path.resolve(__dirname, f)).find(f => fs.existsSync(f))).toString('base64');
  const shots = await p.evaluate(async (paper) => {
    const K = window.inkKit, U = window.inkUI, L = window.lieux, M = window.manchot, res = {};
    const img = new Image(); img.src = paper; await img.decode();
    const canvas = (w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); return c.toDataURL('image/png'); };
    const { txt, wrap } = L;
    // ---- le hall : la machine au bout du comptoir, à droite
    // le hall sans la machine : le film du Manchot (film_manchot.py) y pose les pièces découpées pour le jeu, comme Unity
    res.hall_vide = canvas(1920, 1080, c => window.drawLieuMock(c, img, 'hall'));
    res.hall = canvas(1920, 1080, c => {
      window.drawLieuMock(c, img, 'hall');
      M.machine(c, M.HALL.ox, M.HALL.oy, M.HALL.k, { small: 1, parts: ['body', 'halo', 'reels', 'glass', 'bulbsA', 'arm', 'tail'] });
    });
    // ---- l'écran de la machine
    const screen = (c, st) => {
      c.drawImage(img, 0, 0, 1920, 1080); M.corner(c);
      const F0 = M.FULL, G = M.G, ox = F0.ox, oy = F0.oy;
      const parts = ['body', 'reels', 'glass', 'halo', 'arm'].concat(st.lights ? [st.lights] : []).concat(st.eye ? [st.eye] : []).concat(st.tail ? ['tail'] : []);
      M.machine(c, ox, oy, 1, { parts, reels: st.reels, pull: st.pull, eyesOpen: st.eye === 'eyeOpen' });
      // la cagnotte et la mise, écrites par le jeu
      txt(c, String(st.pot), ox + 62, oy + (G.counter[1] + G.counter[3]) / 2 + 2, 38, { color: K.YELLOW, font: L.TITLE, spacing: 4 });
      txt(c, '10', ox + (G.slot[0] + G.slot[2]) / 2, oy + G.slot[3] - 13, 17, {});
      // le tableau des gains
      const P = F0.pay, rows = [['oeil', 'oeil', 'oeil', 'LA CAGNOTTE'], ['fez', 'fez', 'fez', '50 pièces'], ['terre', 'terre', 'terre', '30 pièces'], ['fiole', 'fiole', 'fiole', 'une fiole'], ['pain', 'pain', 'pain', '+5 PV'], ['lezard', 'lezard', 'lezard', 'il mord : −5 PV'], ['fez', 'fez', null, 'deux pareils : ta pièce revient']];
      rows.forEach((row, i) => {
        const cy = P[1] + 108 + F0.row * (i + 0.5);
        for (let j = 0; j < 3; j++) if (row[j]) M.symbol(c, K.rnd(2900 + i * 3 + j), row[j], P[0] + 70 + j * 50, cy, 52);
        if (i === 6) wrap(c, row[3], P[0] + 300, cy, 20, 230, 22, { bold: 1 });
        else txt(c, row[3], P[0] + 316, cy, i === 0 ? 24 : 23, { color: i === 5 ? K.RED : i === 4 ? '#3f7a4a' : K.INK, max: 250 });
      });
      wrap(c, 'Sinon, il garde ta pièce. La moitié va dans la cagnotte.', (P[0] + P[2]) / 2, P[3] - 50, 18, 380, 22, { italic: 1 });
      // la feuille du tirage
      const S = F0.sheet, sx = (S[0] + S[2]) / 2;
      txt(c, 'TON TIRAGE', sx, S[1] + 44, 24, { spacing: 5 });
      wrap(c, st.text, sx, S[1] + 140, 25, 400, 32, {});
      if (st.gain) txt(c, st.gain, sx, S[1] + 236, 40, { color: st.gainColor || '#3f7a4a', font: L.TITLE });
      txt(c, 'Tirages : ' + st.left + ' sur 5', sx - 100, S[3] - 46, 21, { plain: 1 });
      txt(c, 'Tu as ' + st.gold + ' pièces', sx + 112, S[3] - 46, 21, { plain: 1 });
      // le bouton
      L.ticket(c, 2950, sx, 690, 420, 86, 'TIRER LE BRAS  ·  10', { fill: K.YELLOW, size: 28, spacing: 3 });
      if (st.rig) { L.ticket(c, 2951, sx, 820, 360, 60, 'GLISSER UN LÉZARD', { fill: L.NIGHT2, color: K.CREAM, size: 21, spacing: 2 }); wrap(c, 'Une fois par partie. Le prochain qui tire se fait mordre. Sa queue dépasse.', sx, 884, 17, 380, 21, { italic: 1, color: K.CREAM }); }
      // le ruban du titre et la languette du retour
      L.ticket(c, 2952, 960, 132, 520, 80, 'LE MANCHOT', { size: 32, spacing: 8 });
      K.shape(c, K.rnd(2953), [[-10, 892], [160, 892], [184, 950], [160, 1008], [-10, 1008]], K.RED, 5); txt(c, 'retour', 84, 950, 24, { color: K.CREAM });
      // ce qui sort de la bouche
      if (st.coins) for (let i = 0; i < st.coins; i++) { c.save(); c.translate(ox - 90 + i * 30 + (i % 2) * 6, oy + G.tray[1] + 10 - (i % 3) * 7); c.scale(0.62, 0.62); L.piece(c, 2960 + i, -32, -32); c.restore(); }
      if (st.beast) { c.save(); c.translate(ox - 40, oy + (G.mouth[1] + G.mouth[3]) / 2); c.scale(1.2, 1.2); M.beast(c, K.rnd(2970)); c.restore(); }
      U.topBar && U.topBar(c, { cls: 'rat', hp: st.hp || 57, hpMax: 70, gold: st.gold, dime: 4, dimeMax: 36, room: 'coeur', step: 5, chapter: 'ÉTAGE 1  ·  L\'ÉCHELLE  ·  CAROLE HOTEL', deck: 13, mates: [{ cls: 'crapaud', hp: 68, hpMax: 80 }, { cls: 'hibou', hp: 61, hpMax: 72 }, { cls: 'serpent', hp: 66, hpMax: 66 }] });
    };
    res.machine = canvas(1920, 1080, c => screen(c, { reels: [1, 1, 3], pot: 72, text: 'Deux fez. Le troisième regarde ailleurs. Il te rend ta pièce.', gain: '+10 pièces', left: 3, gold: 94, lights: 'bulbsA', rig: 1, pull: 1 }));
    res.machine_cagnotte = canvas(1920, 1080, c => screen(c, { reels: [0, 0, 0], pot: 50, text: 'Trois yeux. Le Manchot te regarde de tous ses yeux, et il vomit la cagnotte.', gain: '+88 pièces', left: 2, gold: 182, lights: 'bulbsAll', eye: 'eyeOpen', coins: 7 }));
    res.machine_lezard = canvas(1920, 1080, c => screen(c, { reels: [5, 5, 5], pot: 77, text: 'Quelqu\'un avait glissé un lézard dans le Manchot. Il te mord.', gain: '−5 PV', gainColor: K.RED, left: 4, gold: 84, hp: 52, eye: 'eyeReptile', beast: 1, pull: -0.85 }));
    // ---- la planche : les pièces une à une
    res.planche = canvas(1920, 1080, c => {
      c.drawImage(img, 0, 0, 1920, 1080);
      txt(c, 'LE MANCHOT  ·  les pièces', 960, 56, 40, { font: L.TITLE, spacing: 6 });
      M.SYMBOLS.forEach((s, i) => { const x = 120 + i * 180; M.cell(c, K.rnd(3000 + i), x - 75, 120, 150, 150); M.symbol(c, K.rnd(3010 + i), s, x, 195, 138); M.cell(c, K.rnd(3020 + i), x - 75, 290, 150, 150); M.symbolBlur(c, K.rnd(3030 + i), s, x, 365, 138); txt(c, s, x, 462, 22, {}); });
      // le bras : droit, à mi-course, tiré
      [1, 0.25, -0.85].forEach((k, i) => { c.save(); c.translate(1240 + i * 170, 460); c.scale(1, k); M.arm(c, K.rnd(3040)); c.restore(); K.blob(c, K.rnd(3041), 1240 + i * 170, 460, 24, 24, L.BRASS, 4.5); });
      // le lézard qui sort, la queue qui attend
      c.save(); c.translate(1500, 960); M.beast(c, K.rnd(3050)); c.restore();
      c.save(); c.translate(1560, 860); c.scale(1.6, 1.6); M.tail(c, K.rnd(3051)); c.restore();
      // la machine entière, petite (le hall), éteinte et allumée
      M.machine(c, 220, 530, 0.5, { small: 1, parts: ['body', 'halo', 'reels', 'glass', 'arm'] });
      M.machine(c, 560, 530, 0.5, { small: 1, parts: ['body', 'halo', 'reels', 'glass', 'arm', 'bulbsAll', 'eyeOpen'], reels: [0, 0, 0] });
      M.machine(c, 900, 530, 0.5, { small: 1, parts: ['body', 'halo', 'reels', 'glass', 'eyeReptile', 'tail'], reels: [5, 5, 5], pull: -0.8 });
    });
    return res;
  }, paper);
  fs.mkdirSync(out, { recursive: true });
  for (const k in shots) fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(shots[k].split(',')[1], 'base64'));
  console.log(Object.keys(shots).length, 'images dans', out); await b.close();
})();
