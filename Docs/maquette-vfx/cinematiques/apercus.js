// Aperçus pour Loïc (pas dans le jeu) : les six cartes de Melchisédech fusionné, côte à côte.
(function () {
  const CN = window.CN, G = CN.G, E = CN.E, Fu = CN.Fu, A = CN.A, clamp = CN.clamp;
  const seg = (t, a, b) => clamp((t - a) / (b - a), 0, 1);
  window.FILMS.fusionsix = { dur: 4.5, fps: 24, draw(c, t, opt) {
    G.ctx = c; G.amp = 1.3; G.step = 11; G.lwk = 0.86;
    c.fillStyle = '#24222b'; c.fillRect(0, 0, 1920, 1080);
    const names = ['rat', 'toad', 'owl', 'snake', 'fish', 'dog'], s = 0.58, w = 512 * s, gap = (1920 - 6 * w) / 7;
    names.forEach((n, i) => {
      const k = seg(t, 0.2 + 0.13 * i, 0.5 + 0.13 * i); if (k <= 0) return;
      const sc = 0.7 + 0.3 * E.back(k), x = gap + i * (w + gap) + w / 2, y = 540 + 400 * s + 6 * Math.sin(t * 1.7 + i);
      c.save(); c.globalAlpha = Math.min(1, k * 3); c.translate(x, y); c.rotate(0.02 * Math.sin(t * 1.3 + i * 2.1)); c.scale(s * sc, s * sc); c.translate(-256, -800);
      Fu.card(n, Fu.idle(t + i * 0.21), { k: 1 }); c.restore();
    });
    CN.finish(c, { vignette: 0.3 }); CN.bars(c, 1, 92);
    const f = Math.min(seg(t, 0, 0.25), 1 - seg(t, 4.2, 4.5)); if (f < 1) { c.fillStyle = 'rgba(12,10,16,' + (1 - f) + ')'; c.fillRect(0, 0, 1920, 1080); }
  } };
})();
