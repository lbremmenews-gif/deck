// Les Backrooms en plein écran (retour de Loïc, 10 décembre : « il faudrait que tout l'espace sur l'écran fasse vraiment penser aux backrooms »).
//   node backrooms.js <dossier Ui> <dossier Decors> [maquette.png]
// Écrit le décor backrooms_piece.png (1920 x 1080 : papier peint jaune, plafond à néons, moquette, une feuille scotchée au mur pour le texte),
// les trois portes à cliquer porte_neon.png, porte_entrouverte.png, porte_sortie.png (260 x 700, fond transparent), et, si on le demande,
// une maquette de l'écran entier avec ses textes, pour juger avant de passer par Unity (CombatScreen.Screens.cs, DrawBackrooms).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, res = {};
    const INK = '#15131a', CREAM = '#efe4c8', PAPER = '#f1e7cf', RED = '#c2412b', GREEN = '#4f7d55', YELLOW = '#e0ac35';
    const WALL = '#e3b23c', STRIPE = '#c99528', CARPET = '#b98a3c', NEON = '#fffdf2';
    const mk = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d')); return c; };
    const text = (x, s, cx, cy, size, color, opt) => { x.fillStyle = color || INK; x.font = ((opt && opt.italic) ? 'italic ' : 'bold ') + size + 'px Georgia, "DejaVu Serif", serif'; x.textAlign = (opt && opt.align) || 'center'; x.textBaseline = 'middle'; x.fillText(s, cx, cy); };

    // ---------- la pièce
    const room = mk(1920, 1080, x => {
      const r = K.rnd(4101);
      x.fillStyle = WALL; x.fillRect(0, 0, 1920, 1080);
      // le papier peint : des rayures, et le même petit motif, partout
      for (let i = 0; i < 31; i++) K.line(x, r, [[30 + i * 62, 100], [30 + i * 62, 1004]], 3, STRIPE, 0.5);
      for (let j = 0; j < 8; j++) for (let i = 0; i < 31; i++) { const cx = 61 + i * 62, cy = 170 + j * 112 + (i % 2) * 56; K.line(x, r, [[cx - 9, cy + 8], [cx, cy - 8], [cx + 9, cy + 8]], 2.5, STRIPE, 0.3); }
      // le plafond : des dalles, et quatre néons
      K.shape(x, r, [[-10, -10], [1930, -10], [1930, 98], [-10, 98]], CREAM, 7);
      for (let i = 1; i < 8; i++) K.line(x, r, [[i * 240, 0], [i * 240, 96]], 2.5, '#b9ac8f', 0.3);
      [120, 600, 1080, 1800].forEach(cx => { K.shape(x, r, [[cx - 84, 38], [cx + 84, 38], [cx + 84, 62], [cx - 84, 62]], NEON, 5); for (let k = -1; k <= 1; k++) K.line(x, r, [[cx + k * 60, 76], [cx + k * 74, 104 + 10 * Math.abs(k)]], 2.5, '#fff7d0', 0.3); });
      // la moquette humide
      K.shape(x, r, [[-10, 1004], [1930, 1000], [1930, 1090], [-10, 1090]], CARPET, 7);
      K.hatch(x, r, 40, 1030, 1880, 1034, 44, 26, 0.5);
      K.blob(x, r, 1500, 1052, 150, 16, '#8f6a2a', 0); K.blob(x, r, 330, 1060, 90, 11, '#8f6a2a', 0);
      // une plinthe, une prise
      K.line(x, r, [[0, 986], [1920, 984]], 4, STRIPE, 0.4);
      K.shape(x, r, [[836, 900], [868, 900], [868, 944], [836, 944]], CREAM, 4); K.blob(x, r, 846, 918, 3, 3, INK, 0); K.blob(x, r, 858, 918, 3, 3, INK, 0);
      // au feutre, sur le mur
      x.save(); x.translate(690, 250); x.rotate(-0.03); text(x, 'TU ES DÉJÀ PASSÉ ICI', 0, 0, 27, INK); x.restore();
      // la feuille scotchée au mur : le texte, la règle et le compte des bulletins s'y écrivent (x 920 à 1700 dans le jeu)
      x.save(); x.globalAlpha = 0.2; x.fillStyle = INK; x.fillRect(894, 162, 860, 834); x.restore();
      K.shape(x, r, [[884, 150], [1742, 152], [1740, 986], [886, 984]], PAPER, 6);
      [[884, 150, -0.7], [1742, 152, 0.7], [1740, 986, -0.7], [886, 984, 0.7]].forEach(t => { x.save(); x.translate(t[0], t[1]); x.rotate(t[2]); x.globalAlpha = 0.85; K.shape(x, r, [[-44, -15], [44, -15], [44, 15], [-44, 15]], '#d9cfae', 3); x.restore(); });
    });
    res['D:backrooms_piece'] = room.toDataURL('image/png');

    // ---------- les trois portes : toutes les mêmes, à un détail près
    const door = kind => mk(260, 700, x => {
      const r = K.rnd(4200 + kind.length);
      if (kind === 'entrouverte') {
        // du noir dans l'ouverture, et un œil
        K.shape(x, r, [[20, 694], [20, 126], [240, 126], [240, 694]], INK, 7);
        K.shape(x, r, [[20, 694], [20, 126], [196, 140], [196, 680]], CREAM, 7);
        K.blob(x, r, 176, 420, 9, 9, INK, 0);
        K.almond(x, r, 219, 380, 16, 10, YELLOW, 0, 1, 1);
      } else {
        K.shape(x, r, [[20, 694], [20, 126], [240, 126], [240, 694]], CREAM, 7);
        K.blob(x, r, kind === 'sortie' ? 46 : 214, 420, 9, 9, INK, 0);
      }
      if (kind === 'neon') {
        // un tube au-dessus : le seul qui tremble
        K.line(x, r, [[58, 58], [58, 30]], 4, INK, 0.2); K.line(x, r, [[202, 58], [202, 30]], 4, INK, 0.2);
        K.shape(x, r, [[44, 58], [216, 58], [216, 86], [44, 86]], NEON, 5);
        for (let k = -1; k <= 1; k++) K.line(x, r, [[130 + k * 60, 96], [130 + k * 72, 116]], 2.5, '#fff7d0', 0.3);
      }
      if (kind === 'sortie') {
        // un panneau vert ; sa flèche montre le mur
        K.shape(x, r, [[34, 34], [226, 34], [226, 96], [34, 96]], GREEN, 6);
        text(x, 'SORTIE', 108, 66, 27, CREAM);
        K.line(x, r, [[172, 66], [208, 66]], 4.5, CREAM, 0.2); K.line(x, r, [[194, 53], [210, 66], [194, 79]], 4.5, CREAM, 0.2);
      }
    });
    const doors = { neon: door('neon'), entrouverte: door('entrouverte'), sortie: door('sortie') };
    Object.keys(doors).forEach(k => { res['U:porte_' + k] = doors[k].toDataURL('image/png'); });

    // ---------- la maquette : l'écran comme le jeu le compose (portes dans l'ordre d'un joueur, feuille remplie)
    const mock = mk(1920, 1080, x => {
      x.drawImage(room, 0, 0);
      const order = ['sortie', 'neon', 'entrouverte'], names = { neon: 'LA PORTE AU NÉON', entrouverte: 'LA PORTE ENTROUVERTE', sortie: 'LA PORTE SORTIE' };
      const flav = { neon: ['Le néon au-dessus grésille.', 'C\'est la seule lumière', 'qui tremble.'], entrouverte: ['Quelqu\'un l\'a laissée', 'comme ça.', 'Ou quelque chose.'], sortie: ['Un panneau vert.', 'La flèche montre le mur.'] };
      order.forEach((k, i) => {
        const cx = 190 + i * 260; x.drawImage(doors[k], cx - 130, 292);
        const tx = cx - (k === 'entrouverte' ? 22 : 0); const w = names[k].split(' ');
        text(x, w.slice(0, 2).join(' '), tx, 480, 17); text(x, w.slice(2).join(' '), tx, 502, 17);
        flav[k].forEach((l, j) => text(x, l, tx, 548 + j * 20, 14, '#6f6559', { italic: 1 }));
      });
      // le ruban
      const r = K.rnd(9); K.shape(x, r, [[1075, 72], [1545, 72], [1525, 108], [1545, 145], [1075, 145], [1095, 108]], RED, 5);
      text(x, 'MICROS COUPÉS', 1270, 109, 24, CREAM); text(x, '0:24', 1460, 109, 24, CREAM);
      text(x, 'Les Backrooms', 1310, 196, 50, RED);
      const wrap = (s, x0, y0, w, size, lh, color, opt) => { x.font = ((opt && opt.italic) ? 'italic ' : (opt && opt.plain) ? '' : 'bold ') + size + 'px Georgia, "DejaVu Serif", serif'; let line = '', y = y0; s.split(' ').forEach(word => { if (x.measureText(line + word).width > w) { x.fillStyle = color; x.textAlign = 'left'; x.textBaseline = 'top'; x.fillText(line, x0, y); line = ''; y += lh; } line += word + ' '; }); x.fillStyle = color; x.textAlign = 'left'; x.textBaseline = 'top'; x.fillText(line, x0, y); return y + lh; };
      let y = wrap('Le sol a cédé sans bruit. De la moquette humide, du papier peint jaune, des néons qui bourdonnent, et la même pièce, encore, à perte de vue. Vous êtes passés à travers la page. Ici, le Lecteur ne lit plus, et personne ne vous entend. Chacun est seul devant trois portes.', 920, 250, 780, 22, 31, INK, { plain: 1 });
      const top = y + 10; x.fillStyle = INK; x.fillRect(920, top, 780, 236); x.fillStyle = '#f1ead7'; x.fillRect(922, top + 2, 776, 232); x.fillStyle = RED; x.fillRect(922, top + 2, 6, 232);
      text(x, 'L A   R È G L E', 942, top + 28, 19, RED, { align: 'left' });
      wrap('COUPEZ VOS MICROS. Sans vous parler, chacun choisit une porte en secret. Les portes ne sont pas rangées dans le même ordre chez tout le monde. Ceux qui prennent la même porte se retrouvent et boivent l\'eau d\'amande : 5 PV par héros derrière cette porte (10 PV chacun à deux, 15 à trois, 20 à quatre). Celui qui est seul derrière sa porte se perd : pas d\'eau, et « Déjà-vu » pendant 3 combats. Sa première carte de chaque tour est jouée deux fois, et le premier coup qu\'il reçoit à chaque tour, il le reçoit deux fois.', 942, top + 48, 740, 17, 23, INK, { plain: 1 });
      text(x, 'VOTE SECRET   ·   1 / 4', 1310, top + 276, 19, '#6f6559');
      for (let i = 0; i < 4; i++) { K.shape(x, r, [[1226 + i * 44, top + 302], [1262 + i * 44, top + 302], [1262 + i * 44, top + 328], [1226 + i * 44, top + 328]], i < 1 ? CREAM : null, 3); }
      text(x, 'Clique une porte. Personne ne voit laquelle.', 1310, top + 366, 20, '#6f6559', { italic: 1 });
      // le néon éteint, une image sur dix : un voile
      x.fillStyle = 'rgba(20,18,5,0.0)'; x.fillRect(0, 0, 1920, 1080);
    });
    res['M:maquette'] = mock.toDataURL('image/png');
    return res;
  });
  const dirs = { U: process.argv[2], D: process.argv[3] };
  for (const k of Object.keys(files)) {
    const kind = k[0], name = k.slice(2), data = Buffer.from(files[k].split(',')[1], 'base64');
    if (kind === 'M') { if (process.argv[4]) fs.writeFileSync(process.argv[4], data); continue; }
    fs.mkdirSync(dirs[kind], { recursive: true }); fs.writeFileSync(path.join(dirs[kind], name + '.png'), data);
  }
  await b.close();
})();
