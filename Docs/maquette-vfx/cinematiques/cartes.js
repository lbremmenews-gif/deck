(function () { const CN = window.CN; window.FILMS = window.FILMS || {};
  window.FILMS.cartes = { dur: 1, draw(c, t, opt) { CN.paper(c); const names = opt.names || ['melchisedech', 'possede', 'gabriel', 'seraphin', 'cherubin', 'roue', 'taupe', 'colporteur', 'justice', 'lune', 'rat', 'serpent'];
    names.forEach((n, i) => { try { const cv = CN.card(n, 0.3, 1); c.drawImage(cv, 20 + (i % 6) * 316, 10 + Math.floor(i / 6) * 535, 330, 516); } catch (e) { console.log('LOG ' + n + ' ' + e.message); } }); } };
})();
