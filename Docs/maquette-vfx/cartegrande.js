// La carte en grand (touche C) et la scène du pas sur la couleur de l'étage (24 décembre). Mesures : UI/CombatScreen.Grid.cs (Cg…).
//   node cartegrande.js <maquette.png> <capture de la carte ouverte, jeu en 1600x900, dont on garde la barre et le plateau> <étage 1 à 6> [pas]
const vue = require('./outils/theatre'), [sortie, capture, theme = '3', pas] = process.argv.slice(2);
vue({ sortie, capture, mesures: ['Grid'], images: { motif: 'motif_etage_' + theme, tuile: 'case_tuile', combat: 'picto_epee' }, donnees: { theme: +theme, pas },
  dessin: async (g, { theme, pas }) => {
    const { x, im, C, t } = g, fond = g.melange(['#8a8478', '#b9a07a', '#7f9fc4', '#7fae7a', '#6fb3b0', '#c79a5a', '#b8736a'][theme], 0.34), k = im.capture.width / 1920;
    x.fillStyle = fond; x.fillRect(0, 0, 1920, 1080); const s = C.NsRaysSize; x.globalAlpha = C.NsRays; x.drawImage(im.notes_rayons, 960 - s / 2, C.CgY + C.CgSide / 2 - s / 2, s, s); x.globalAlpha = 1;
    x.drawImage(im.capture, 0, 0, 1920 * k, 66 * k, 0, 0, 1920, 66);
    const m = (C.CgSide + 40) / C.CgSide, w = 750 * m; x.drawImage(im.capture, (585 - 18.5) * k, (150 - 18.5) * k, w * k, w * k, C.CgX - 20, C.CgY - 20, C.CgSide + 40, C.CgSide + 40);
    if (!pas) x.drawImage(im.capture, 585 * k, 926 * k, 750 * k, 34 * k, C.CgX, C.CgY + C.CgSide + 30, C.CgSide, 34);
    t('ÉTAGE 1 SUR 3', C.CgTextX, C.CgFloorY, 26, g.CREAM, 'SerifB', 4); t(['', "L'Échelle", 'Le Firmament', 'Le Jardin', 'La Mer de Verre', 'La Cité', 'Salem'][theme], C.CgTextX, C.CgNameY, 66, g.CREAM, 'Titre');
    if (pas) { const q = C.CgCase; t("Vers l'ouest", C.CgRightX, C.CgDirY, 30, g.CREAM); x.drawImage(im.tuile, C.CgRightX - q / 2, C.CgCaseY - q / 2, q, q); x.drawImage(im.combat, C.CgRightX - q * .31, C.CgCaseY - q * .31, q * .62, q * .62); return t('Combat', C.CgRightX, C.CgKindY, 50, g.CREAM, 'Titre'); }
    const c = document.createElement('canvas'); c.width = im.motif.width; c.height = im.motif.height; const y = c.getContext('2d'); y.drawImage(im.motif, 0, 0); y.globalCompositeOperation = 'source-in'; y.fillStyle = g.CREAM; y.fillRect(0, 0, c.width, c.height);
    x.globalAlpha = 0.45; x.drawImage(c, C.CgRightX - C.CgMotif / 2, C.CgMotifY - C.CgMotif / 2, C.CgMotif, C.CgMotif); x.globalAlpha = 1;
    t('C ou Échap pour refermer', C.CgRightX, C.CgHintY, 22, g.CREAM);
  } });
