// La fausse piste du possédé : à quel joueur la Taupe la remettra (24 décembre). Mesures : UI/CombatScreen.Door.cs (Fp…).
//   node faussepiste.js <maquette.png>
const vue = require('./outils/theatre'), [sortie] = process.argv.slice(2);
vue({ sortie, mesures: ['Door'], images: { rat: 'CardFlips/flip_rat', crapaud: 'CardFlips/flip_crapaud', hibou: 'CardFlips/flip_hibou' },
  dessin: async g => {
    const { x, im, C, t } = g; g.scene(2, C.FpCardY);
    t('La fausse piste', 960, C.FpTitleY, 72, g.CREAM, 'Titre'); t('À la fin du combat, la Taupe la remettra à la place de la vraie. À qui ?', 960, C.FpTextY, 27, g.CREAM);
    ['rat', 'crapaud', 'hibou'].forEach((h, k) => { const cx = 960 + (k - 1) * C.FpStep; x.save(); x.translate(cx, C.FpCardY); x.rotate((k % 2 ? -1 : 1) * Math.PI / 180); g.carte(im[h], -C.FpCardW / 2, -C.FpCardH / 2, C.FpCardW, C.FpCardH); x.restore();
      g.bouton(k === 1 ? 'CHOISI' : 'LE ' + h.toUpperCase(), cx, C.FpNameY, C.FpNameW, C.FpNameH, 23, k === 1); });
    t("Une seule par étage. Tu peux changer jusqu'à la fin du combat.", 960, C.FpFootY, 22, g.CREAM); g.bouton('FERMER', 960, C.FpCloseY, 220, 64, 21);
  } });
