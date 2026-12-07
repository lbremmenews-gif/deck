// Exporte, pour chaque carte, une planche d'images (flipbook) : d'abord la boucle de repos, puis l'action.
// node flipbooks.js <dossier de sortie> [fez]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const FW = 384, FH = 600, COLS = 9, IDLE = 12, ATTACK = 42, FPS = 12, T0 = 0.25;
(async () => {
  const out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: fs.existsSync(path.resolve(__dirname, 'cards.js')) ? path.resolve(__dirname, 'cards.js') : path.resolve(__dirname, '..', 'cards.js') });
  // troisième argument « fez » : seulement les porteurs du Fez (flip_<nom>_fez.png), sans toucher à flipbooks.json
  const only = process.argv[3] === 'fez';
  const names = await p.evaluate(only => only ? window.fezNames : window.cardNames, only);
  const rows = Math.ceil((IDLE + ATTACK) / COLS);
  for (const name of names) {
    const d = await p.evaluate(a => {
      const [name, FW, FH, COLS, IDLE, ATTACK, FPS, T0, rows] = a;
      const sheet = document.createElement('canvas'); sheet.width = FW * COLS; sheet.height = FH * rows; const sx = sheet.getContext('2d');
      const one = document.createElement('canvas'); one.width = 512; one.height = 800; const ox = one.getContext('2d');
      for (let k = 0; k < IDLE + ATTACK; k++) {
        const idle = k < IDLE, time = k / FPS, boil = Math.floor(k / 4) % 3;
        window.drawCard(name, ox, idle ? 'idle' : 'attack', time, idle ? 0 : T0 + (k - IDLE) / FPS, boil);
        sx.drawImage(one, (k % COLS) * FW, Math.floor(k / COLS) * FH, FW, FH);
      }
      return sheet.toDataURL('image/png');
    }, [name, FW, FH, COLS, IDLE, ATTACK, FPS, T0, rows]);
    fs.writeFileSync(path.join(out, 'flip_' + name + '.png'), Buffer.from(d.split(',')[1], 'base64'));
  }
  if (!only) fs.writeFileSync(path.join(out, 'flipbooks.json'), JSON.stringify({ frameWidth: FW, frameHeight: FH, columns: COLS, rows: rows, fps: FPS, idleFrames: IDLE, attackFrames: ATTACK, attackHitFrame: IDLE + Math.round((0.9 - T0) * FPS), order: 'ligne par ligne depuis le haut à gauche ; images 0 à ' + (IDLE - 1) + ' = repos en boucle, puis action jouée une fois', cards: names }, null, 2));
  await b.close();
})();
