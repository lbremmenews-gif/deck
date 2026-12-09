// Planche d'essai : les acteurs à la taille « gros plan », pour juger le trait.
(function () {
  const CN = window.CN, A = CN.A, C = CN.col; window.FILMS = window.FILMS || {};
  window.FILMS.essai = { dur: 4, fps: 24, draw(c, t, opt) {
    CN.paper(c);
    const G = CN.G; G.ctx = c;
    const gy = 500, u = 2.2;
    CN.begin(1); CN.line([[60, gy], [1860, gy]], 5, C.INK, 1.5);
    const ph = t * 9;
    A.rat(200, gy, u, Object.assign({ blink: t % 2 > 1.85 ? 1 : 0 }, t > 1 ? A.ratRun(ph) : { armR: 0.5, tail: Math.sin(t * 3) * 0.5 }));
    A.toad(560, gy, u, Object.assign({ armR: -0.6, hold: A.sword }, A.toadHop(t * 0.8)));
    A.owl(930, gy, u, { staff: true, wingL: 0.2 + 0.2 * Math.sin(t * 4), wingR: 0.1, look: [Math.sin(t * 2), 0] });
    A.snake(1260, gy, u, { sway: Math.sin(t * 2.5) });
    A.fish(1520, gy, u, A.fishRun(ph));
    A.dog(1760, gy, u, A.dogRun(ph));
    const gy2 = 1010, u2 = 1.9;
    CN.begin(2); CN.line([[60, gy2], [1860, gy2]], 5, C.INK, 1.5);
    A.rat(180, gy2, u2, { demon: 1, armR: -0.4, hold: A.knife });
    A.toad(470, gy2, u2, { demon: 1 });
    A.owl(760, gy2, u2, { demon: 1, wingL: 1.9, wingR: 1.9 });
    A.snake(1040, gy2, u2, { demon: 1, mouth: 1 });
    A.fish(1300, gy2, u2, { demon: 1 });
    A.dog(1540, gy2, u2, { demon: 1, mouth: 1 });
    A.taupe(1780, gy2, u2 * 0.8, {});
    CN.finish(c);
  } };
})();
