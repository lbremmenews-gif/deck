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
