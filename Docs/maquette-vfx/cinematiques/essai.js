// essais divers : planche de cartes du jeu (anges) au repos et à l'attaque
(function () {
  const CN = window.CN, G = CN.G;
  window.FILMS = window.FILMS || {};
  const NAMES = ['gabriel', 'roue', 'seraphin', 'cherubin', 'clairon', 'choriste', 'greffier', 'voix', 'delta', 'melchisedech', 'taupe', 'colporteur'];
  window.FILMS.anges = { dur: 4, fps: 24, draw(c, t, opt) {
    c.fillStyle = '#efe4c8'; c.fillRect(0, 0, 1920, 1080);
    NAMES.forEach((n, i) => { const x = 20 + (i % 6) * 316, y = 20 + Math.floor(i / 6) * 520; const cv = CN.canvas(512, 800), x2 = cv.getContext('2d'); try { window.drawCard(n, x2, t > 0.01 ? 'attack' : 'idle', 0, t, 0); } catch (e) { x2.fillText(e.message, 20, 40); } c.drawImage(cv, x, y, 300, 469); c.fillStyle = '#000'; c.font = '20px monospace'; c.fillText(n, x + 6, y + 494); });
  } };
})();
// essai : la Taupe et le chat, toutes leurs poses (t fait défiler les cycles)
(function () {
  const CN = window.CN, G = CN.G, A = CN.A, M = CN.M;
  window.FILMS.pantins = { dur: 4, fps: 24, draw(c, t, opt) {
    c.fillStyle = '#efe4c8'; c.fillRect(0, 0, 1920, 1080); G.ctx = c; G.amp = 1.6; G.step = 14; G.lwk = 1;
    const u = opt.u || 2, lab = (s, x, y) => { c.fillStyle = '#000'; c.font = '18px monospace'; c.fillText(s, x - 60, y + 26); };
    const cats = [['sit', {}], ['sit paw', { paw: 1, lick: 1, head: 0.2 }], ['sit ear', { ear: 1, wide: true, look: [1, 0] }], ['walk', { mode: 'walk', ph: t * 8 }], ['walk b', { mode: 'walk', ph: t * 8 + 1.6, tail: 0.6 }], ['run 1', { mode: 'run', ph: Math.PI / 2, ear: 0.7 }], ['run -1', { mode: 'run', ph: -Math.PI / 2, ear: 0.7 }], ['run 0', { mode: 'run', ph: 0 + t * 12, ear: 0.7 }], ['leap', { mode: 'leap', ear: 0.5, wide: true }], ['land', { mode: 'leap', k: 1 }], ['arch', { mode: 'arch', ear: 1, wide: true, mouth: 1 }]];
    cats.forEach((q, i) => { const x = 110 + (i % 6) * 320, y = 250 + Math.floor(i / 6) * 250; A.cat(x, y, u, Object.assign({ blink: 0 }, q[1])); lab(q[0], x, y); });
    const kinds = opt.kinds || ['idle', 'walk', 'call', 'startle', 'dizzy', 'grope', 'laugh', 'sun', 'cheer', 'carried', 'down'];
    kinds.forEach((k, i) => { const x = 110 + (i % 6) * 320, y = 800 + Math.floor(i / 6) * 270; A.taupe(x, y, u * 0.75, M.pose('taupe', k, t, t * 11)); lab(k, x, y); });
  } };
})();
// essai : les six héros côte à côte, dans les poses de l'intro, avec le repère de tête (croix rouge) et de couronne (croix bleue)
(function () {
  const CN = window.CN, G = CN.G, A = CN.A, M = CN.M, K = CN.K;
  window.FILMS.tablee = { dur: 4, fps: 24, draw(c, t, opt) {
    c.fillStyle = '#efe4c8'; c.fillRect(0, 0, 1920, 1080); G.ctx = c; G.amp = 1.3; G.step = 11; G.lwk = 0.86; G.u = 1;
    const I = CN.I, U = 1.5, kinds = opt.kinds || ['idle', 'sit', 'strike'], all = ['snake', 'toad', 'rat', 'owl', 'fish', 'dog'];
    kinds.forEach((kd, r) => all.forEach((n, i) => {
      const x = 170 + i * 310, y = 330 + r * 350, pose = M.pose(n, kd, t, t * 9);
      c.strokeStyle = '#999'; c.lineWidth = 1; c.beginPath(); c.moveTo(x - 140, y); c.lineTo(x + 140, y); c.stroke(); c.beginPath(); c.moveTo(x, y - 300); c.lineTo(x, y + 10); c.stroke();
      K.hero(n, { x, y, u: U }, pose, { crown: opt.crown ? 1 : 0, t });
      const h = I.headOff(n), hx = x + h[0], hy = y - A.height[n] * U - h[1];
      c.strokeStyle = '#d00'; c.lineWidth = 3; c.beginPath(); c.moveTo(hx - 14, hy); c.lineTo(hx + 14, hy); c.moveTo(hx, hy - 14); c.lineTo(hx, hy + 14); c.stroke();
      const tp = M.local({ x, y, u: U }, K.TOP[n]); c.strokeStyle = '#06c'; c.beginPath(); c.moveTo(tp[0] - 10, tp[1] - 10); c.lineTo(tp[0] + 10, tp[1] + 10); c.moveTo(tp[0] + 10, tp[1] - 10); c.lineTo(tp[0] - 10, tp[1] + 10); c.stroke();
      c.fillStyle = '#000'; c.font = '18px monospace'; c.fillText(n + ' ' + kd, x - 130, y + 30);
    }));
  } };
})();
