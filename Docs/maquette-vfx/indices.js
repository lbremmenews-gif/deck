// node indices.js <sortie.png> <veillee|envoyes> : maquettes 1920 × 1080 des écrans d'indices (la Veillée, l'épreuve des deux envoyés)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'ui.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const d = await p.evaluate(async ([paper, what]) => {
    const K = window.inkKit, img = new Image(); img.src = paper; await img.decode();
    const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d');
    const SERIF = 'Georgia, "DejaVu Serif", serif', INK = K.INK, COL = { rat: K.RED, crapaud: K.GREEN, hibou: '#d49a16', serpent: K.BLUE };
    const seats = [['rat', 'Toi'], ['crapaud', 'Maëlle'], ['hibou', 'Sacha'], ['serpent', 'Noa']];
    x.fillStyle = K.CREAM; x.fillRect(0, 0, 1920, 1080); x.globalAlpha = 0.55; x.drawImage(img, 0, 0, 1920, 1080); x.globalAlpha = 1;
    const txt = (s, X, Y, font, al, a) => { x.save(); x.font = font + ' ' + SERIF; x.textAlign = al || 'left'; x.globalAlpha = a || 1; x.fillStyle = INK; x.fillText(s, X, Y); x.restore(); };
    const wrap = (s, X, Y, W, font, lh, al) => { x.save(); x.font = font + ' ' + SERIF; x.textAlign = al || 'left'; x.fillStyle = INK; let line = '', y = Y; for (const w of s.split(' ')) { if (line && x.measureText(line + w).width > W) { x.fillText(line.trim(), X, y); y += lh; line = ''; } line += w + ' '; } x.fillText(line.trim(), X, y); x.restore(); return y; };
    const hero = (cls, X, Y, w) => { const one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(cls, one.getContext('2d'), 'idle', 0.3, 0, 0); x.drawImage(one, X - w / 2, Y - w * 0.78, w, w * 1.5625); };
    // un billet de papier un peu de travers : jamais un bouton
    const slip = (X, Y, W, H, rot, seed, fill) => { x.save(); x.translate(X, Y); x.rotate(rot); x.shadowColor = 'rgba(40,30,20,0.25)'; x.shadowBlur = 14; x.shadowOffsetY = 5; K.shape(x, K.rnd(seed), [[-W / 2, -H / 2], [W / 2, -H / 2], [W / 2, H / 2], [-W / 2, H / 2]], fill || '#f6efdc', 3); x.restore(); };
    const lecteur = s => { x.save(); x.globalAlpha = 0.9; K.line(x, K.rnd(3), [[380, 1002], [960, 1005], [1540, 1001]], 1.4, INK, 1); x.restore(); txt('Le Lecteur', 960, 1034, 'bold 20px', 'center', 0.7); txt(s, 960, 1064, 'italic 26px', 'center'); };
    if (what === 'veillee') {
      // la nuit, mais sur papier clair : un lavis bleu très léger, une lune, une bougie
      x.fillStyle = 'rgba(70,90,140,0.13)'; x.fillRect(0, 0, 1920, 1080);
      K.blob(x, K.rnd(9), 1740, 130, 62, 62, '#f3e7b8', 4); K.blob(x, K.rnd(10), 1766, 116, 50, 52, 'rgba(203,208,214,1)', 0);
      txt('La Veillée', 960, 104, 'bold 60px', 'center'); txt('Tout le monde dort. La Taupe répond à voix basse, à toi seul.', 960, 150, 'italic 26px', 'center', 0.8);
      txt('Nuit 2', 76, 92, 'bold 28px'); txt('Micros coupés', 76, 126, 'italic 22px', 'left', 0.7);
      // les quatre dormeurs ; deux sont choisis
      const X0 = 330, DX = 250, Y = 430;
      seats.forEach((s, i) => { const X = X0 + i * DX; hero(s[0], X, Y, 190); txt(s[1], X, Y + 198, 'bold 26px', 'center'); if (i === 0) txt('(toi)', X, Y + 226, 'italic 20px', 'center', 0.6); });
      [1, 3].forEach((i, n) => { const X = X0 + i * DX; K.blob(x, K.rnd(20 + i), X, Y - 8, 122, 164, null, 6); K.blob(x, K.rnd(30 + i), X + 96, Y - 150, 24, 24, '#f6efdc', 4); txt(String(n + 1), X + 96, Y - 140, 'bold 28px', 'center'); });
      K.line(x, K.rnd(40), [[X0 + DX, Y + 240], [X0 + DX + 10, Y + 276], [X0 + 2 * DX, Y + 284], [X0 + 3 * DX - 10, Y + 276], [X0 + 3 * DX, Y + 240]], 4, INK, 1.5);
      txt('Maëlle et Noa : que veux-tu savoir ?', X0 + 2 * DX, Y + 326, 'italic 26px', 'center');
      // les deux questions : des billets, pas des boutons
      slip(X0 + DX - 30, 874, 470, 164, -0.025, 51); txt('La Pesée', X0 + DX - 240, 842, 'bold 30px'); wrap('Lequel des deux a laissé le plus de miettes ?', X0 + DX - 240, 878, 430, '22px', 28); txt('gratuite, il t\'en reste 1', X0 + DX - 240, 934, 'italic 20px', 'left', 0.65);
      slip(X0 + 3 * DX + 30, 872, 470, 150, 0.03, 52, '#f1e3c0'); txt('Le Flair', X0 + 3 * DX - 180, 846, 'bold 30px'); wrap('Le possédé est-il l\'un de ces deux-là ?', X0 + 3 * DX - 180, 882, 430, '22px', 28); txt('coûte 1 bon, il t\'en reste 1', X0 + 3 * DX - 180, 928, 'italic 20px', 'left', 0.65);
      // mon carnet, à droite : les fiches déjà reçues
      txt('Mon carnet', 1440, 300, 'bold 30px'); K.line(x, K.rnd(60), [[1440, 312], [1600, 315], [1840, 311]], 1.6, INK, 1);
      slip(1640, 420, 400, 150, 0.02, 61); txt('Nuit 1 · La Pesée', 1460, 384, 'bold 22px'); wrap('Sacha a laissé plus de miettes que Maëlle.', 1460, 418, 360, '22px', 28);
      slip(1646, 600, 400, 150, -0.03, 62); txt('Nuit 1 · Le Témoin', 1464, 566, 'bold 22px'); wrap('Au Tronc, Noa n\'a glissé aucun pain.', 1464, 600, 360, '22px', 28);
      slip(1640, 770, 400, 120, 0.015, 63, 'rgba(246,239,220,0.5)'); txt('La réponse de cette nuit se glissera ici.', 1640, 778, 'italic 20px', 'center', 0.6);
      // dormir : une bougie qu'on souffle
      K.shape(x, K.rnd(70), [[1716, 960], [1744, 960], [1742, 900], [1718, 900]], '#f6efdc', 4); K.blob(x, K.rnd(71), 1730, 874, 12, 22, '#e9b23c', 3); txt('Je dors', 1768, 948, 'bold 34px'); K.line(x, K.rnd(72), [[1766, 962], [1830, 965], [1890, 960]], 5, INK, 1.2);
      lecteur('« Une seule question gratuite. Ne la gâche pas sur ton meilleur ami. »');
    } else {
      txt('Le Garde-Manger', 960, 104, 'bold 60px', 'center'); wrap('Deux d\'entre vous descendent à la cave. Chacun tire deux jetons et en remonte un seul. La table voit ce qui remonte, jamais ce qui est resté en bas.', 960, 150, 1300, 'italic 26px', 34, 'center');
      txt('Micros ouverts', 76, 92, 'bold 28px'); txt('Épreuve', 76, 126, 'italic 22px', 'left', 0.7);
      const X0 = 330, DX = 250, Y = 470;
      seats.forEach((s, i) => { const X = X0 + i * DX; hero(s[0], X, Y, 190); txt(s[1], X, Y + 198, 'bold 26px', 'center'); });
      // les deux envoyés, reliés par un trait ; les autres regardent
      [0, 2].forEach(i => { const X = X0 + i * DX; K.blob(x, K.rnd(20 + i), X, Y - 8, 122, 164, null, 6); slip(X, Y - 196, 150, 44, i ? 0.04 : -0.04, 80 + i, '#f1e3c0'); txt('envoyé', X, Y - 187, 'bold 22px', 'center'); });
      K.line(x, K.rnd(41), [[X0, Y + 222], [X0 + 60, Y + 262], [X0 + DX, Y + 280], [X0 + 2 * DX - 60, Y + 262], [X0 + 2 * DX, Y + 222]], 4, INK, 2);
      // mes deux jetons, en grand : Pain et Cendre
      txt('Tes deux jetons. Lequel remontes-tu ?', 1480, 330, 'bold 30px', 'center'); 
      const token = (X, Y2, seed, pain) => { x.save(); x.shadowColor = 'rgba(40,30,20,0.25)'; x.shadowBlur = 16; x.shadowOffsetY = 6; K.blob(x, K.rnd(seed), X, Y2, 118, 118, pain ? '#f3e2ae' : '#d9d5cf', 6); x.restore();
        if (pain) { K.blob(x, K.rnd(seed + 1), X, Y2 + 8, 72, 44, '#d79a45', 5); [-34, 0, 34].forEach((dx, n) => K.line(x, K.rnd(seed + 2 + n), [[X + dx - 10, Y2 - 14], [X + dx + 10, Y2 + 10]], 4, INK, 0.6)); }
        else { K.shape(x, K.rnd(seed + 1), [[X - 70, Y2 + 44], [X - 30, Y2 - 6], [X + 4, Y2 - 34], [X + 40, Y2 - 2], [X + 72, Y2 + 44]], '#5b5760', 5); [[-20, -50], [14, -66], [44, -44]].forEach((q, n) => K.blob(x, K.rnd(seed + 5 + n), X + q[0], Y2 + q[1], 5, 5, '#5b5760', 0)); }
        txt(pain ? 'Pain' : 'Cendre', X, Y2 + 168, 'bold 30px', 'center'); wrap(pain ? 'Si les deux remontent du Pain : 30 pièces pour chacun.' : 'Une seule Cendre : une malédiction dans chaque deck.', X, Y2 + 204, 250, '21px', 27, 'center'); };
      token(1340, 500, 100, true); token(1630, 500, 120, false);
      // l'autre envoyé a déjà posé le sien, face cachée
      K.blob(x, K.rnd(140), X0 + 2 * DX, Y + 352, 54, 54, '#efe6d0', 5); txt('?', X0 + 2 * DX, Y + 368, 'bold 46px', 'center'); txt('Sacha a posé son jeton.', X0 + 2 * DX, Y + 440, 'italic 22px', 'center', 0.75);
      txt('Maëlle et Noa regardent. Ils ne sauront pas ce que tu avais en main.', 1480, 800, 'italic 22px', 'center', 0.8);
      lecteur('« Du pain pour tous, ou de la cendre dans chaque poche. Souriez, on vous regarde. »');
    }
    return c.toDataURL('image/png');
  }, [paper, process.argv[3] || 'veillee']);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64')); await b.close(); console.log('ok');
})();
