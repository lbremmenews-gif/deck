// Pièces du Carole Hotel et de l'écran de vote (fond transparent) pour Unity.  node hotelkit.js <dossier UI> <dossier Decors>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2], outD = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const files = await p.evaluate(async (paper) => {
    const K = window.inkKit, U = window.inkUI, res = {}, GREY = '#cfc4a8';
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/png'); };
    const box = (x, r, x0, y0, x1, y1, fill, lw) => K.shape(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
    mk('hotel_enseigne', 560, 130, x => { const r = K.rnd(511); K.line(x, r, [[80, 0], [80, 36]], 3, K.INK, 0.5); K.line(x, r, [[480, 0], [480, 36]], 3, K.INK, 0.5); box(x, r, 20, 34, 540, 112, K.CREAM, 6); 'CAROLE HOTEL'.split('').forEach((ch, i) => U.text(x, ch, 64 + i * 39.5, 74, 40, { color: i === 4 ? '#c9bea2' : K.INK })); });
    mk('hotel_sonnette', 240, 140, x => { const r = K.rnd(512); K.blob(x, r, 120, 112, 96, 20, K.INK, 0); K.shape(x, r, [[40, 106], [51, 62], [89, 36], [151, 36], [189, 62], [200, 106]], K.YELLOW, 6); K.blob(x, r, 120, 30, 12, 10, K.RED, 4); });
    mk('hotel_sonnette_sonnee', 240, 140, x => { const r = K.rnd(512); K.blob(x, r, 120, 112, 96, 20, K.INK, 0); K.shape(x, r, [[40, 106], [51, 68], [89, 44], [151, 44], [189, 68], [200, 106]], K.GREEN, 6); K.blob(x, r, 120, 42, 12, 8, K.RED, 4); });
    [['ok', K.YELLOW], ['grise', GREY]].forEach(([n, col]) => mk('etiquette_prix_' + n, 120, 52, x => { const r = K.rnd(513); K.shape(x, r, [[10, 8], [90, 8], [106, 26], [90, 44], [10, 44]], col, 4); K.blob(x, r, 90, 26, 4, 4, K.INK, 0); }));
    mk('tampon_mention', 150, 150, x => { const r = K.rnd(514); K.blob(x, r, 75, 75, 64, 64, K.CREAM, 5); K.ring(x, r, 75, 75, 56, 56, 50, 50, K.RED, 2); });
    mk('corbeille', 120, 130, x => { const r = K.rnd(515); K.shape(x, r, [[12, 12], [108, 12], [96, 114], [24, 114]], GREY, 5); });
    mk('ruban_vocal', 500, 80, x => K.shape(x, K.rnd(531), [[20, 10], [480, 10], [458, 40], [480, 70], [20, 70], [42, 40]], K.RED, 5));
    mk('ruban_titre', 780, 84, x => K.shape(x, K.rnd(511), [[20, 10], [756, 10], [726, 42], [756, 74], [20, 74], [50, 42]], K.CREAM, 5));
    mk('panneau_texte', 1400, 160, x => box(x, K.rnd(531), 14, 10, 1384, 148, K.CREAM, 5));
    mk('bulletin', 180, 124, x => { const r = K.rnd(532); box(x, r, 12, 12, 168, 112, K.CREAM, 5); K.line(x, r, [[30, 56], [150, 56]], 2, K.INK, 0.5); K.line(x, r, [[92, 90], [152, 90]], 2, K.RED, 0.5); });
    [['pose', K.CREAM], ['attente', GREY]].forEach(([n, col]) => mk('bulletin_petit_' + n, 56, 44, x => box(x, K.rnd(560), 8, 8, 48, 36, col, 3.5)));
    mk('fente', 264, 284, x => { const r = K.rnd(533); box(x, r, 12, 12, 252, 272, GREY, 6); box(x, r, 56, 182, 208, 198, K.INK, 0); });
    mk('evenement_guichet', 360, 544, x => { const r = K.rnd(534); box(x, r, 14, 14, 344, 530, K.CREAM, 7); box(x, r, 30, 30, 328, 514, null, 3); box(x, r, 68, 108, 290, 328, '#45424d', 6); K.shape(x, r, [[68, 328], [290, 328], [302, 356], [56, 356]], K.YELLOW, 5); K.almond(x, r, 179, 212, 50, 30, K.RED, 0, 1, 1); U.text(x, 'PRENEZ UN NUMÉRO', 179, 70, 20, { spacing: 2 }); box(x, r, 144, 380, 214, 448, K.CREAM, 4); U.text(x, '81', 179, 415, 30, { color: K.RED }); });
    mk('cocarde', 130, 170, x => { const rr = K.rnd(580); K.shape(x, rr, [[35, 82], [59, 82], [51, 150], [39, 136], [25, 148]], K.RED, 4); K.shape(x, rr, [[71, 82], [95, 82], [105, 148], [91, 136], [79, 150]], K.BLUE, 4); K.blob(x, rr, 65, 60, 50, 50, K.YELLOW, 5); K.blob(x, rr, 65, 60, 36, 36, K.CREAM, 4); });
    mk('tampon_ordonne', 380, 110, x => { const r = K.rnd(571); box(x, r, 14, 14, 366, 96, null, 6); x.globalAlpha = 0.9; box(x, r, 20, 20, 360, 90, K.RED, 0); x.globalAlpha = 1; U.text(x, "L'ORDONNÉ", 190, 57, 40, { color: K.CREAM, spacing: 5 }); });
    mk('titre_melchisedec', 960, 260, x => { const r = K.rnd(611); U.text(x, 'MELCHISEDEC', 480, 100, 96, { spacing: 10 }); K.line(x, r, [[130, 166], [390, 166]], 4, K.INK, 1); U.glyph(x, 'oeil', 480, 166, 0.8, 613); K.line(x, r, [[570, 166], [830, 166]], 4, K.INK, 1); U.text(x, 'Il reste toujours un reste.', 480, 220, 26, { plain: 1 }); });
    mk('note_complotiste', 280, 80, x => { const r = K.rnd(611); K.shape(x, r, [[10, 10], [270, 10], [270, 70], [10, 70]], K.CREAM, 3.5); U.text(x, 'ILS NOUS REGARDENT', 140, 41, 15, {}); });
    mk('etiquette_joueur_jaune', 190, 60, x => box(x, K.rnd(645), 9, 8, 181, 52, K.YELLOW, 4.5));
    mk('etiquette_joueur_creme', 190, 60, x => box(x, K.rnd(646), 9, 8, 181, 52, K.CREAM, 4.5));
    mk('etiquette_joueur_grise', 190, 60, x => box(x, K.rnd(648), 9, 8, 181, 52, GREY, 4.5));
    mk('etiquette_joueur_libre', 190, 60, x => box(x, K.rnd(647), 9, 8, 181, 52, null, 3));
    const img = new Image(); img.src = paper; await img.decode();
    mk('__fond_hotel', 1920, 1080, x => { const r = K.rnd(511); x.drawImage(img, 0, 0, 1920, 1080); x.save(); x.globalAlpha = 0.07; for (let xx = 30; xx < 1920; xx += 70) K.line(x, r, [[xx, 80], [xx + 4, 800]], 14, K.RED, 2); x.restore(); x.save(); x.globalAlpha = 0.5; K.shape(x, r, [[-10, 806], [1930, 800], [1930, 1090], [-10, 1090]], '#b9ac8f', 5); K.hatch(x, r, 40, 900, 1880, 910, 40, 30, 0.5); x.restore(); });
    mk('__fond_vote', 1920, 1080, x => { const r = K.rnd(531); x.drawImage(img, 0, 0, 1920, 1080); x.save(); x.globalAlpha = 0.5; K.shape(x, r, [[-10, 846], [1930, 840], [1930, 1090], [-10, 1090]], '#b9ac8f', 5); x.restore(); });
    return res;
  }, paper);
  let n = 0; for (const k in files) { const dir = k.startsWith('__') ? outD : out; fs.writeFileSync(path.join(dir, k.replace('__', '') + '.png'), Buffer.from(files[k].split(',')[1], 'base64')); n++; }
  console.log(n, 'images'); await b.close();
})();
