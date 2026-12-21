// « Bois-moi » : les pièces des fioles qu'on voit (demande de Loïc du 13 décembre : « les potions ne sont pas assez visibles,
// peut-être mettre une note quand on en a une, étonne-moi »).   node fiolesvisibles.js <dossier Resources/Ui>
//
// Écrit, au double de la taille d'affichage (l'écran du jeu les montre à moitié) :
//   fiole_crochet.png    48 x 56   le crochet de laiton sous la barre du haut, d'où pend la ficelle d'une fiole (combat)
//   fiole_poche.png      136 x 120 la poche de papier de la barre (hors combat) : un carré crème, la fente de la poche en haut
//   fiole_poche_vide.png 136 x 120 la poche vide : un pointillé crème sur la barre sombre
//   fiole_etiquette.png  560 x 132 l'étiquette de pharmacie « BOIS-MOI » (vide : le mot et la raison sont écrits par le jeu) ;
//                                  le trou est en (30, 62), soit (15, 31) à l'écran : c'est là que la ficelle s'attache
//   fiole_manicule.png   128 x 60  la petite main des marges médiévales, qui pointe vers la droite
//   fiole_halo.png       256 x 256 un halo blanc très doux, plein au centre (teinté par le jeu : papier, or, violet)
// Même trait que les cartes et les flacons (cards.js : inkKit ; fioleskit.js : manicule, étiquette, crochet).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const ui = process.argv[2]; if (!ui) { console.log('usage : node fiolesvisibles.js <dossier Resources/Ui>'); process.exit(1); }
  fs.mkdirSync(ui, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  await p.addScriptTag({ path: path.resolve(__dirname, 'fioleskit.js') });
  const out = await p.evaluate(() => {
    const K = window.inkKit, FK = window.fioleKit, INK = K.INK, PAPER = FK.PAPER;
    const pieces = {};
    const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };

    // --- le crochet : une tige d'encre qui sort de la barre, un anneau de laiton
    {
      const [c, x] = canvas(48, 56), r = K.rnd(303);
      K.setAmp(0.8);
      K.line(x, r, [[24, 0], [24.5, 10], [24, 20]], 6, INK, 0.3);
      const ring = K.ellipsePts(24, 34, 11, 11, 18); ring.push(ring[0]);
      K.line(x, r, ring, 9, INK, 0.4); K.line(x, r, ring, 4.4, K.YELLOW, 0.4);
      pieces.fiole_crochet = c.toDataURL('image/png');
    }
    // --- la poche de papier (hors combat) : un carré crème au bord d'encre, la fente de la poche en haut
    {
      const [c, x] = canvas(136, 120), r = K.rnd(909);
      K.setAmp(1.4);
      K.shape(x, r, [[8, 12], [128, 7], [127, 110], [10, 113]], PAPER, 5);
      x.save(); x.globalAlpha = 0.13; x.fillStyle = INK; x.fillRect(16, 30, 104, 9); x.restore();
      K.line(x, r, [[16, 29], [68, 33], [120, 28]], 3.4, INK, 0.6);
      pieces.fiole_poche = c.toDataURL('image/png');
    }
    // --- la poche vide : un pointillé crème
    {
      const [c, x] = canvas(136, 120);
      x.save(); x.setLineDash([12, 10]); x.lineCap = 'round'; x.strokeStyle = 'rgba(239,228,200,0.62)'; x.lineWidth = 4;
      x.beginPath(); x.moveTo(14, 12); x.lineTo(122, 12); x.lineTo(122, 108); x.lineTo(14, 108); x.closePath(); x.stroke(); x.restore();
      pieces.fiole_poche_vide = c.toDataURL('image/png');
    }
    // --- l'étiquette : pentagone de papier, ombre portée, trou cerclé de laiton à gauche
    {
      const [c, x] = canvas(560, 132), r = K.rnd(4141);
      K.setAmp(2.2);
      const pts = [[6, 62], [44, 10], [546, 10], [546, 114], [44, 114]];
      x.save(); x.globalAlpha = 0.2; K.shape(x, K.rnd(4142), pts.map(q => [q[0] + 6, q[1] + 8]), INK, 0); x.restore();
      K.shape(x, r, pts, PAPER, 5);
      K.blob(x, r, 30, 62, 8, 8, '#c9a66b', 3.2);
      x.save(); x.globalAlpha = 0.5; K.line(x, r, [[52, 22], [52, 102]], 2, INK, 0.5); x.restore(); // le pli du carton
      pieces.fiole_etiquette = c.toDataURL('image/png');
    }
    // --- la manicule
    {
      const [c, x] = canvas(128, 60);
      x.save(); x.translate(2, 3); x.scale(0.857, 0.857); FK.manicule(x, 5); x.restore();
      pieces.fiole_manicule = c.toDataURL('image/png');
    }
    // --- le halo : plein jusqu'à 55 % du rayon, puis il s'efface
    {
      const [c, x] = canvas(256, 256);
      const g = x.createRadialGradient(128, 128, 0, 128, 128, 127);
      g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.55, 'rgba(255,255,255,0.92)');
      g.addColorStop(0.8, 'rgba(255,255,255,0.4)'); g.addColorStop(1, 'rgba(255,255,255,0)');
      x.fillStyle = g; x.fillRect(0, 0, 256, 256);
      pieces.fiole_halo = c.toDataURL('image/png');
    }
    return pieces;
  });
  for (const [name, url] of Object.entries(out)) {
    fs.writeFileSync(path.join(ui, name + '.png'), Buffer.from(url.split(',')[1], 'base64'));
    console.log(name + '.png');
  }
  await b.close();
})();
