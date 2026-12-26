// Le cartouche des films (le nom de l'étage dans passage.js, « LA PORTE A CHANGÉ DE PLACE » dans porte.js), en pièces, sans ses mots.
// Les films gardent leurs mots français : dans une autre langue, UI/FilmWords.cs repose ce cartouche par-dessus, au même endroit et au même
// moment, avec les mots traduits. Mêmes traits, mêmes couleurs et mêmes tailles que « caption » dans ces deux films.
//   node rendu.js pieces cartouche <Resources/Decors> <Resources/Ui>  → film_cartouche, film_cartouche_nuit (à étirer : 72 px fixes à chaque
//                                                                       bout, « spriteBorder » dans leur .meta), film_pastille, film_pastille_nuit,
//                                                                       film_oeil, film_cloche (leur .meta naît avec eux)
//   node rendu.js pieces cartouche                                    → out/pieces_cartouche/ (sans rien écrire dans le jeu)
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, INK = C.INK, RED = C.RED, CREAM = '#fbf6ea', NIGHT = '#2f2b36';
  const { begin, shape, blob, almond } = CN;
  const W = 420, H = 132, M = 8;                   // la plaque entre ses deux pointes, sa hauteur, la marge autour
  function png(w, h, fn) { const cv = CN.canvas(w, h), x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, w / 2, h / 2); const o = G.ctx; G.ctx = x; G.u = 1; G.lwk = 1; G.t = 0; G.boil = 0; try { fn(x); } finally { G.ctx = o; } return cv.toDataURL('image/png'); }
  function plate(night) {
    const w = W, h = H; begin(7950); shape([[-w / 2, -h / 2], [w / 2, -h / 2], [w / 2 + 34, 0], [w / 2, h / 2], [-w / 2, h / 2], [-w / 2 - 34, 0]], night ? NIGHT : CREAM, 6);
    shape([[-w / 2 + 14, -h / 2 + 12], [w / 2 - 14, -h / 2 + 12], [w / 2 + 14, 0], [w / 2 - 14, h / 2 - 12], [-w / 2 + 14, h / 2 - 12], [-w / 2 - 14, 0]], null, 2.4, true, RED);
  }
  const badge = col => { begin(7951); blob(0, 0, 58, 58, col, 6, 30); blob(0, 0, 46, 46, null, 2.4, 26); };
  const eye = () => { begin(8202); almond(0, 0, 36, 21, '#d8392b', { open: 1, slit: 1, lw: 0.9, lx: 0 }); };
  const bell = x => { x.translate(0, -30); begin(8203); shape([[-6, 0], [6, 0], [10, 12], [14, 32], [22, 45], [31, 53], [-31, 53], [-22, 45], [-14, 32], [-10, 12]], C.YELLOW, 3.6); blob(0, 59, 6, 6, CREAM, 2.6, 10); };
  function pieces() {
    return {
      film_cartouche: png(W + 68 + 2 * M, H + 2 * M, () => plate(false)), film_cartouche_nuit: png(W + 68 + 2 * M, H + 2 * M, () => plate(true)),
      film_pastille: png(132, 132, () => badge(RED)), film_pastille_nuit: png(132, 132, () => badge('#1d1a23')),
      film_oeil: png(84, 56, eye), film_cloche: png(76, 104, bell),
    };
  }
  window.PIECES = window.PIECES || {};
  window.PIECES.cartouche = { pieces, hallSheet: () => png(1920, 1080, () => plate(false)) };
})();
