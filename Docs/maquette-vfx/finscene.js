// La feuille de fin de partie sur la scène de théâtre (24 décembre). Mesures : UI/CombatScreen.EndStage.cs (Es…).
//   node finscene.js <maquette.png> <capture dont on garde la barre du haut> <restes | melchisedech>
const vue = require('./outils/theatre'), [sortie, capture, qui = 'restes'] = process.argv.slice(2), win = qui === 'restes';
vue({ sortie, capture, mesures: ['EndStage'], images: { rat: 'CardFlips/flip_rat', crapaud: 'CardFlips/flip_crapaud', hibou: 'CardFlips/flip_hibou', serpent: 'CardFlips/flip_serpent', cocarde: 'cocarde', tampon: 'tampon_ordonne', couronne: 'picto_couronne', p0: 'picto_epee', p1: 'picto_eclair', p2: 'picto_etoile', p3: 'picto_crane', p4: 'picto_coeur' },
  donnees: { win, titre: win ? 'Il reste toujours un reste' : 'Prêtre pour toujours', phrase: win ? 'Melchisédech tombe et lâche Le Hibou. Le Paradis se referme comme un livre.' : "Les Restes sont tombés. Le Hibou portait Melchisédech, et s'assoit à table. Le pain est servi.",
    prix: [['LA MAIN LOURDE', 'serpent', '1847', 'dégâts en tout'], ['LE COUP DU SIÈCLE', 'serpent', '358', "dégâts d'un seul geste"], ['LE MOULIN', 'rat', '×12', 'cartes dans le même tour'], ['LE DERNIER MOT', 'serpent', '6', 'anges achevés'], ['LE PAILLASSON', 'crapaud', '144', 'PV laissés aux anges']] },
  dessin: async (g, d) => {
    const { x, im, C, t } = g; g.scene(d.win ? 1 : 3, C.EsTitleY);
    g.ruban(d.win ? "LES RESTES L'EMPORTENT" : "MELCHISÉDECH L'EMPORTE", C.EsHeadY, 900, 36, d.win ? g.OCRE : g.CREAM);
    t(d.titre, 960, C.EsTitleY, 74, g.CREAM, 'Titre'); t(d.phrase, 960, C.EsTextY, 25, g.CREAM);
    x.save(); x.translate(C.EsHostX, C.EsTop + C.EsH / 2); x.rotate(2 * Math.PI / 180); g.carte(im.hibou, -C.EsHostW / 2, -C.EsH / 2, C.EsHostW, C.EsH); x.restore();
    x.save(); x.translate(C.EsHostX, C.EsTop + C.EsH / 2 + 20); x.rotate(-11 * Math.PI / 180); x.drawImage(im.tampon, -172, -50, 344, 100); x.restore();
    const billet = (cx, cy, w, h, s, c, f) => { x.fillStyle = g.INK; x.fillRect(cx - w / 2 - 3, cy - h / 2 - 3, w + 6, h + 6); x.fillStyle = '#f3e8cd'; x.fillRect(cx - w / 2, cy - h / 2, w, h); t(s, cx, cy, 21, c, f); };
    billet(C.EsHostX, C.EsHostLineY, 390, 66, '2 yeux ouverts, jamais pris.', g.INK);
    d.prix.forEach(([n, h, v, l], i) => { const cx = C.EsX + (i - 2) * C.EsStep, L = cx - C.EsW / 2, Y = C.EsTop;
      g.feuille(L, Y, C.EsW, C.EsH, C.EsBand, g.melange(g.HEROS[h], h === 'hibou' ? .2 : .1), n, 21); g.carte(im[h], cx + C.EsCardX - C.EsCardW / 2, Y + C.EsCardY, C.EsCardW, C.EsCardH);
      x.drawImage(im.cocarde, cx + C.EsMedalX - C.EsMedalW / 2, Y + C.EsMedalY, C.EsMedalW, C.EsMedalH); const p = im['p' + i], k = 34 / Math.max(p.width, p.height); x.drawImage(p, cx + C.EsMedalX - p.width * k / 2, Y + C.EsMedalY + C.EsMedalH / 2 - 15.5 - p.height * k / 2, p.width * k, p.height * k);
      t(v, cx, Y + C.EsNumY, 52, g.ROUGE, 'SerifB'); g.lignes(l, cx, Y + C.EsLegendY, 20, C.EsW - 34, g.INK, 'Serif', 26); });
    const B = C.EsBestX - C.EsBestW / 2; x.drawImage(im.ruban_titre, B, C.EsBestY - 34, C.EsBestW, 68); x.drawImage(im.couronne, B + 64, C.EsBestY - 19, 40, 34); t('LE MEILLEUR TOUR', B + 124, C.EsBestY - 1, 23, g.INK, 'SerifB', 1.5, 'left'); t('la table : 512 dégâts en un seul tour', B + C.EsBestW - 96, C.EsBestY - 1, 22, g.INK, 'Serif', 0, 'right');
    t('Étages franchis : 3    ·    Délivrances : 1    ·    Erreurs du tribunal : 0', C.EsBestX, C.EsStatsY, 22, g.CREAM);
    g.bouton('REJOUER', C.EsButtonX, C.EsReplayY, 270, 70, 28, true); g.bouton('QUITTER', C.EsButtonX, C.EsQuitY, 200, 54, 21); billet(C.EsButtonX, C.EsNoteY, 390, 44, "Nina t'attend à la table.", g.VERT, 'SerifB');
  } });
