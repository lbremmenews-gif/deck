// Les Backrooms en plein écran (retour de Loïc, 10 décembre : « il faudrait que tout l'espace sur l'écran fasse vraiment penser aux backrooms »).
//   node backrooms.js <dossier Ui> <dossier Decors> [maquette.png] [dossier des images du film]
// Écrit le décor backrooms_piece.png (1920 x 1080 : papier peint jaune, plafond à néons, moquette, une feuille scotchée au mur pour le texte),
// les trois portes à cliquer porte_neon.png, porte_entrouverte.png, porte_sortie.png (260 x 700, fond transparent), et, si on le demande,
// une maquette de l'écran entier avec ses textes, pour juger avant de passer par Unity (CombatScreen.Screens.cs, DrawBackrooms).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const files = await p.evaluate(WANT_FILM => {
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
      for (let i = 0; i < 31; i++) K.line(x, r, [[30 + i * 62, 80], [30 + i * 62, 1004]], 3, STRIPE, 0.5);
      for (let j = 0; j < 8; j++) for (let i = 0; i < 31; i++) { const cx = 61 + i * 62, cy = 170 + j * 112 + (i % 2) * 56; K.line(x, r, [[cx - 9, cy + 8], [cx, cy - 8], [cx + 9, cy + 8]], 2.5, STRIPE, 0.3); }
      // le plafond : des dalles, et quatre néons. Son bord s'arrête à y 78 : la colonne des PV commence à y 90 (retour du PC, 10 décembre au soir :
      // le bord barrait le premier PV, x 180 à 230, y 90 à 108)
      K.shape(x, r, [[-10, -10], [1930, -10], [1930, 76], [-10, 76]], CREAM, 7);
      for (let i = 1; i < 8; i++) K.line(x, r, [[i * 240, 0], [i * 240, 74]], 2.5, '#b9ac8f', 0.3);
      [120, 600, 1080, 1800].forEach(cx => { K.shape(x, r, [[cx - 84, 28], [cx + 84, 28], [cx + 84, 50], [cx - 84, 50]], NEON, 5); if (cx > 200) for (let k = -1; k <= 1; k++) K.line(x, r, [[cx + k * 60, 62], [cx + k * 74, 92 + 10 * Math.abs(k)]], 2.5, '#fff7d0', 0.3); });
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
      } else {
        K.shape(x, r, [[20, 694], [20, 126], [240, 126], [240, 694]], CREAM, 7);
        K.blob(x, r, kind === 'sortie' ? 46 : 214, 420, 9, 9, INK, 0);
      }
      if (kind === 'neon') {
        // son tube cassé est dessiné à part (neonTube) : le jeu l'allume et l'éteint
      }
      if (kind === 'sortie') {
        // un panneau vert ; sa flèche montre le mur
        K.shape(x, r, [[34, 34], [226, 34], [226, 96], [34, 96]], GREEN, 6);
        text(x, 'SORTIE', 108, 66, 27, CREAM);
        K.line(x, r, [[172, 66], [208, 66]], 4.5, CREAM, 0.2); K.line(x, r, [[194, 53], [210, 66], [194, 79]], 4.5, CREAM, 0.2);
      }
    });
    // le néon cassé (260 x 130, à poser en haut de la porte au néon) : un fil a lâché, le tube pend de travers, un bout est fêlé.
    // allumé : blanc, avec ses rayons ; éteint : gris, rien autour ; l'étincelle : trois petits traits au bout fêlé, le temps d'un claquement.
    const neonTube = lit => mk(260, 130, x => {
      const r = K.rnd(4307);
      K.line(x, r, [[58, 52], [58, 26]], 4, INK, 0.2);                       // le fil qui tient
      K.line(x, r, [[202, 40], [206, 26]], 4, INK, 0.2);                     // le fil qui a lâché : un bout au plafond
      K.line(x, r, [[196, 78], [190, 64], [198, 56]], 3, INK, 0.4);          // l'autre bout, qui pend du tube
      K.shape(x, r, [[44, 50], [214, 74], [210, 100], [40, 76]], lit ? NEON : '#a59d88', 5);
      K.line(x, r, [[176, 70], [184, 82], [178, 94]], 2.5, INK, 0.3);        // la fêlure
      K.line(x, r, [[184, 82], [194, 80]], 2, INK, 0.3);
      if (lit) for (let k = -1; k <= 1; k++) K.line(x, r, [[124 + k * 56, 104 + k * 8], [124 + k * 68, 124 + k * 8 - 4 * Math.abs(k)]], 2.5, '#fff7d0', 0.3);
    });
    const spark = mk(60, 60, x => { const r = K.rnd(4311); [[30, 30, 52, 12], [30, 30, 54, 34], [30, 30, 40, 54], [30, 30, 14, 46]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 3, '#fff7d0', 0.4)); K.blob(x, r, 30, 30, 5, 5, NEON, 0); });
    res['U:neon_casse_allume'] = neonTube(true).toDataURL('image/png');
    res['U:neon_casse_eteint'] = neonTube(false).toDataURL('image/png');
    res['U:neon_etincelle'] = spark.toDataURL('image/png');
    // l'œil dans le noir de la porte entrouverte (48 x 40) : ouvert, à demi, fermé (un trait). Éteint : le jeu ne montre plus rien.
    const eye = k => mk(48, 40, x => {
      const r = K.rnd(4320);
      if (k === 0) K.almond(x, r, 24, 20, 16, 10, YELLOW, 0, 1, 1);
      else if (k === 1) { K.almond(x, r, 24, 21, 16, 5, YELLOW, 0, 1, 1); K.line(x, r, [[8, 17], [24, 14], [40, 17]], 3, INK, 0.2); }
      else K.line(x, r, [[9, 20], [24, 24], [39, 20]], 3, YELLOW, 0.2);
    });
    const eyes = [eye(0), eye(1), eye(2)];
    ['oeil_porte_ouvert', 'oeil_porte_mi', 'oeil_porte_ferme'].forEach((n, i) => { res['U:' + n] = eyes[i].toDataURL('image/png'); });
    const tubes = { on: neonTube(true), off: neonTube(false) };

    const doors = { neon: door('neon'), entrouverte: door('entrouverte'), sortie: door('sortie') };
    Object.keys(doors).forEach(k => { res['U:porte_' + k] = doors[k].toDataURL('image/png'); });

    // ---------- la maquette : l'écran comme le jeu le compose (portes dans l'ordre d'un joueur, feuille remplie)
    // Les mêmes horloges que le jeu (CombatScreen.Screens.cs, BackroomNeon et BackroomEye) :
    // le néon : 0 éteint, 1 allumé, 2 allumé avec l'étincelle ; boucle de 7 s. L'œil : 0 ouvert, 1 à demi, 2 fermé, 3 éteint ; boucle de 11 s.
    const neonAt = t => { const u = t % 7; if (u < 2) return 1; if (u < 2.08) return 0; if (u < 2.16) return 1; if (u < 2.22) return 0; if (u < 2.4) return 1; if (u < 4.2) return 0; if (u < 4.26) return 2; if (u < 4.4) return 0; if (u < 4.46) return 2; if (u < 4.5) return 1; if (u < 4.56) return 0; return 1; };
    const eyeAt = t => { const u = t % 11; if (u >= 1.5 && u < 1.58) return 1; if (u >= 1.58 && u < 1.68) return 2; if (u >= 1.68 && u < 1.76) return 1; if (u < 5) return 0; if (u < 5.25) return 1; if (u < 5.9) return 2; if (u < 8.6) return 3; if (u < 8.9) return 2; if (u < 9.05) return 1; return 0; };
    const eyeAlpha = t => { const u = t % 11; return u >= 5.25 && u < 5.9 ? 1 - (u - 5.25) / 0.65 : u >= 8.6 && u < 8.9 ? (u - 8.6) / 0.3 : 1; };
    const mockAt = t => mk(1920, 1080, x => {
      x.drawImage(room, 0, 0);
      const order = ['sortie', 'neon', 'entrouverte'], names = { neon: 'LA PORTE AU NÉON', entrouverte: 'LA PORTE ENTROUVERTE', sortie: 'LA PORTE SORTIE' };
      const flav = { neon: ['Le néon au-dessus grésille.', 'C\'est la seule lumière', 'qui tremble.'], entrouverte: ['Quelqu\'un l\'a laissée', 'comme ça.', 'Ou quelque chose.'], sortie: ['Un panneau vert.', 'La flèche montre le mur.'] };
      order.forEach((k, i) => {
        const cx = 190 + i * 260; x.drawImage(doors[k], cx - 130, 292);
        if (k === 'neon') { const n = neonAt(t); x.drawImage(n ? tubes.on : tubes.off, cx - 130, 292); if (n === 2) x.drawImage(spark, cx - 130 + 160, 292 + 56); }
        if (k === 'entrouverte') { const e = eyeAt(t); if (e < 3) { x.save(); x.globalAlpha = eyeAlpha(t); x.drawImage(eyes[e], cx - 130 + 219 - 24, 292 + 380 - 20); x.restore(); } }
        const tx = cx - (k === 'entrouverte' ? 22 : 0); const w = names[k].split(' ');
        const ns = k === 'entrouverte' ? 17 : 19; text(x, w.slice(0, 2).join(' '), tx, 478, ns); text(x, w.slice(2).join(' '), tx, 502, ns);
        flav[k].forEach((l, j) => text(x, l, tx, 548 + j * 22, 16, '#544b40', { italic: 1 }));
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
      // quand le néon cassé s'éteint, la pièce perd un peu de lumière
      if (neonAt(t) === 0) { x.fillStyle = 'rgba(20,18,5,0.14)'; x.fillRect(0, 0, 1920, 1080); }
    });
    res['M:maquette'] = mockAt(0).toDataURL('image/png');
    // le film de la maquette : 14 s à 12,5 images par seconde, en demi-taille
    if (WANT_FILM) for (let f = 0; f < 175; f++) { const big = mockAt(f * 0.08); res['F:' + String(f).padStart(3, '0')] = mk(960, 540, x => x.drawImage(big, 0, 0, 960, 540)).toDataURL('image/jpeg', 0.9); }
    return res;
  }, !!process.argv[5]);
  const dirs = { U: process.argv[2], D: process.argv[3] };
  for (const k of Object.keys(files)) {
    const kind = k[0], name = k.slice(2), data = Buffer.from(files[k].split(',')[1], 'base64');
    if (kind === 'F') { fs.mkdirSync(process.argv[5], { recursive: true }); fs.writeFileSync(path.join(process.argv[5], name + '.jpg'), data); continue; }
    if (kind === 'M') { if (process.argv[4]) fs.writeFileSync(process.argv[4], data); continue; }
    fs.mkdirSync(dirs[kind], { recursive: true }); fs.writeFileSync(path.join(dirs[kind], name + '.png'), data);
  }
  await b.close();
})();
