const { chromium } = require('playwright'); const fs = require('fs');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1920, height: 1080 }, deviceScaleFactor: 1 });
  await p.setContent('<html><body style="margin:0"></body></html>');
  await p.addScriptTag({ path: '/home/user/vfx/cards.js' });
  const mode = process.argv[3];
  const out = await p.evaluate((mode) => {
    const INK = '#15131a', CREAM = '#efe5cc', RED = '#c4402b', YEL = '#e0aa32';
    const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d');
    const card = (id, cx, cy, k, locked) => { const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(id, one.getContext('2d'), 'idle', 0, 0, 0);
      if (locked) { // carte retournée : ni dessin, ni nom, ni numéro
        const g = one.getContext('2d'); g.fillStyle = CREAM; g.fillRect(0, 0, 512, 800); g.fillStyle = INK; g.fillRect(16, 16, 480, 768); g.strokeStyle = YEL; g.lineWidth = 5; g.strokeRect(40, 40, 432, 720);
        g.strokeStyle = '#2c2735'; g.lineWidth = 3; g.save(); g.beginPath(); g.rect(44, 44, 424, 712); g.clip(); for (let a = -800; a < 1300; a += 48) { g.beginPath(); g.moveTo(a, 40); g.lineTo(a - 760, 800); g.stroke(); g.beginPath(); g.moveTo(a, 40); g.lineTo(a + 760, 800); g.stroke(); } g.restore();
        g.fillStyle = INK; g.beginPath(); g.arc(256, 400, 120, 0, Math.PI * 2); g.fill(); g.strokeStyle = YEL; g.lineWidth = 5; g.stroke();
        g.fillStyle = YEL; g.font = 'bold 190px Georgia'; g.textAlign = 'center'; g.fillText('?', 256, 464); }
      x.save(); x.translate(cx, cy); x.scale(k, k); x.drawImage(one, -256, -400); x.restore(); };
    const txt = (s, cx, cy, size, col, bold, ls) => { x.font = (bold ? 'bold ' : '') + size + 'px Georgia'; x.fillStyle = col; x.textAlign = 'center'; if (ls) x.letterSpacing = ls + 'px'; x.fillText(s, cx, cy); x.letterSpacing = '0px'; };
    if (mode === 'poisson' || mode === 'chien') {
      const fish = mode === 'poisson';
      x.fillStyle = INK; x.fillRect(0, 0, 1920, 1080);
      for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2; x.beginPath(); x.moveTo(640, 540); x.lineTo(640 + Math.cos(a - 0.05) * 1400, 540 + Math.sin(a - 0.05) * 1400); x.lineTo(640 + Math.cos(a + 0.05) * 1400, 540 + Math.sin(a + 0.05) * 1400); x.closePath(); x.fillStyle = i % 2 ? '#231f2b' : '#1c1923'; x.fill(); }
      card(mode, 640, 540, 1.12);
      txt('NOUVEAU HÉROS', 1330, 250, 44, YEL, true, 10);
      txt(fish ? 'LE POISSON' : 'LE CHIEN', 1330, 370, 110, CREAM, true, 6);
      x.fillStyle = RED; x.fillRect(1130, 410, 400, 6);
      const lines = fish
        ? ['Les Restes ont fait tomber Melchisédech.', 'Dans les décombres du Paradis,', 'un bocal est resté debout.', '', 'Il souffle des bulles qui éclatent au tour suivant,', 'glisse entre les coups', 'et repêche ses meilleures cartes.']
        : ['Melchisédech a gagné. Le pain est servi.', 'Sous la table, quelqu\'un attendait les restes.', '', 'Il mord l\'ange que ses alliés attaquent,', 'traque une Proie', 'et encaisse les coups à la place des autres.'];
      lines.forEach((l, i) => txt(l, 1330, 490 + i * 46, 30, i < (fish ? 3 : 2) ? '#bdb39c' : CREAM, false));
      txt('Jouable par toute la table dès la prochaine partie.', 1330, 850, 28, YEL, false);
      x.fillStyle = CREAM; x.fillRect(1180, 900, 300, 76); x.strokeStyle = YEL; x.lineWidth = 5; x.strokeRect(1180, 900, 300, 76); txt('CONTINUER', 1330, 950, 34, INK, true, 4);
    } else {
      x.fillStyle = '#e6dcc2'; x.fillRect(0, 0, 1920, 1080);
      txt('CHOISIS TON HÉROS', 960, 110, 60, INK, true, 8);
      const ids = ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'];
      ids.forEach((id, i) => card(id, 185 + i * 310, 520, 0.58, id === 'chien'));
      txt('Débloqué !', 185 + 4 * 310, 800, 30, RED, true);
      txt('???', 185 + 5 * 310, 800, 30, INK, true);
    }
    return c.toDataURL('image/png');
  }, mode);
  fs.writeFileSync(process.argv[2], Buffer.from(out.split(',')[1], 'base64')); await b.close();
})();
