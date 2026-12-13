// fioleskit.js : « Bois-moi », les fioles qu'on voit (13 décembre). À charger après cards.js.
// Pièces du jeu : node fiolesvisibles.js <Resources/Ui> ; maquette sur une vraie capture : node fiolesmaquette.js <sortie.png> <scène>.
// window.fioleKit : manicule (la petite main des marges médiévales), étiquette « BOIS-MOI », crochet, ficelle, poche de papier.
// Même trait que les cartes (inkKit : lignes tremblées, encre #15131a, papier #efe4c8, rouge #c2412b, ocre #e0ac35).
(function () {
  const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, YELLOW = K.YELLOW;
  const PAPER = '#f1ead7';

  // La manicule : une main qui pointe vers la droite, manchette froncée à gauche. Boîte 140 x 64, la pointe du doigt en (136, 26).
  function manicule(ctx, seed, ink) {
    const r = K.rnd(seed || 7), col = ink || INK;
    ctx.save();
    ctx.lineJoin = 'round'; ctx.lineCap = 'round';
    const old = 1.1; K.setAmp(old);
    // manchette froncée (papier, bord en dents)
    const cuff = [[6, 12], [14, 8], [10, 18], [18, 16], [12, 26], [20, 26], [13, 36], [21, 37], [13, 46], [21, 48], [10, 56], [30, 56], [34, 10]];
    K.shape(ctx, r, cuff, PAPER, 3);
    K.line(ctx, r, [[24, 14], [26, 52]], 2, col, 0.6);
    // dos de la main
    K.shape(ctx, r, [[32, 14], [52, 12], [70, 16], [76, 24], [74, 44], [62, 52], [40, 54], [32, 50]], PAPER, 3);
    // index, long, qui pointe
    K.shape(ctx, r, [[66, 17], [104, 18], [128, 20], [136, 25], [130, 31], [104, 32], [70, 31]], PAPER, 3);
    K.line(ctx, r, [[124, 21], [126, 30]], 1.6, col, 0.3); // l'ongle
    // trois doigts repliés sous l'index
    [[70, 36, 10], [68, 43, 9], [64, 49, 8]].forEach(q => K.shape(ctx, r, [[q[0] - 4, q[1] - 4], [q[0] + q[2], q[1] - 4], [q[0] + q[2] + 4, q[1]], [q[0] + q[2], q[1] + 4], [q[0] - 4, q[1] + 4]], PAPER, 2.6));
    // pouce par-dessus
    K.shape(ctx, r, [[46, 14], [58, 4], [70, 6], [72, 12], [62, 16], [54, 20]], PAPER, 2.8);
    ctx.restore();
  }

  // L'étiquette de pharmacie : pentagone, trou et ficelle à gauche, le mot en rouge. (x, y) = le trou. Rend la largeur.
  function tag(ctx, seed, x, y, text, angle, scale) {
    const r = K.rnd(seed || 11), k = scale || 1;
    ctx.save(); ctx.translate(x, y); ctx.rotate(angle || 0); ctx.scale(k, k);
    ctx.font = 'bold 17px "DejaVu Serif", Georgia, serif';
    const tw = ctx.measureText(text).width, w = tw + 34, h = 30;
    K.setAmp(1.2);
    ctx.save(); ctx.globalAlpha = 0.18; K.shape(ctx, r, [[-6 + 3, 4], [10 + 3, -h / 2 + 4], [w + 3, -h / 2 + 4], [w + 3, h / 2 + 4], [10 + 3, h / 2 + 4]], INK, 0); ctx.restore();
    K.shape(ctx, r, [[-6, 0], [10, -h / 2], [w, -h / 2], [w, h / 2], [10, h / 2]], PAPER, 2.6);
    K.blob(ctx, r, 3, 0, 3.6, 3.6, '#c9a66b', 1.6);
    ctx.fillStyle = RED; ctx.textAlign = 'left'; ctx.textBaseline = 'middle';
    ctx.fillText(text, 20, 1);
    ctx.restore();
    return (tw + 34) * k;
  }

  // Le crochet de laiton sous la barre du haut.
  function hook(ctx, seed, x, y) {
    const r = K.rnd(seed || 3);
    K.setAmp(0.6);
    K.line(ctx, r, [[x, y - 8], [x, y - 1]], 3, INK, 0.2);
    const p = K.ellipsePts(x, y + 3, 5, 5, 14); p.push(p[0]);
    K.line(ctx, r, p, 5, INK, 0.3); K.line(ctx, r, p, 2.4, YELLOW, 0.3);
  }

  // La ficelle : un fil d'encre un peu tremblé, avec un petit nœud au bout.
  function string(ctx, seed, x0, y0, x1, y1) {
    const r = K.rnd(seed || 5);
    K.line(ctx, r, [[x0, y0], [(x0 + x1) / 2 + 0.6, (y0 + y1) / 2], [x1, y1]], 2, INK, 0.5);
    K.blob(ctx, r, x1, y1 + 1, 3, 2.4, INK, 0);
  }

  // La poche de papier dans la barre sombre (hors combat) : un petit carré crème au bord d'encre. Centre (x, y).
  function pocket(ctx, seed, x, y, w, h, empty) {
    const r = K.rnd(seed || 9);
    K.setAmp(1.0);
    if (empty) {
      ctx.save(); ctx.setLineDash([5, 5]); ctx.strokeStyle = 'rgba(239,228,200,0.55)'; ctx.lineWidth = 2;
      ctx.strokeRect(x - w / 2 + 2, y - h / 2 + 2, w - 4, h - 4); ctx.restore();
      return;
    }
    K.shape(ctx, r, [[x - w / 2, y - h / 2 + 3], [x + w / 2, y - h / 2], [x + w / 2 - 1, y + h / 2], [x - w / 2 + 1, y + h / 2 - 1]], PAPER, 2.6);
  }

  window.fioleKit = { manicule, tag, hook, string, pocket, PAPER };
})();
