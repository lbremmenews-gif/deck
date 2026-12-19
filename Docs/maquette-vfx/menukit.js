// Exporte les pièces des menus (écran de démarrage, choix de la partie, choix du personnage).  node menukit.js <dossier UI> <dossier Decors>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const ui = process.argv[2], dec = process.argv[3]; fs.mkdirSync(ui, { recursive: true }); fs.mkdirSync(dec, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, U = window.inkUI, res = {};
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/png'); };
    const box = (x, r, x0, y0, x1, y1, fill, lw) => K.shape(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
    mk('D:fond_titre', 1920, 1080, x => U.titleScene(x, 0, { bare: true }));
    mk('titre_pupille', 88, 88, x => K.blob(x, K.rnd(905), 44, 44, 36, 36, K.INK, 0));
    ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'].forEach(cls => {
      mk('D:lavis_' + cls, 1920, 1080, x => U.heroWash(x, cls));
      mk('vignette_' + cls, 132, 160, x => U.heroTile(x, K.rnd(960), cls, 66, 80, 112, 140, 'libre'));
    });
    // un héros pas encore débloqué : la vignette sombre, un point d'interrogation
    mk('vignette_verrou', 132, 160, x => { const r = K.rnd(960); box(x, r, 10, 10, 122, 150, '#1d1a23', 5); x.fillStyle = K.CREAM; x.font = 'bold 84px Georgia, serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText('?', 66, 84); });
    mk('vignette_surbrillance', 152, 180, x => box(x, K.rnd(960), 10, 10, 142, 170, K.YELLOW, 5));
    // le Fez : la pièce qu'on pose sur l'écusson du porteur (et qui vole du portemanteau à sa tête)
    mk('fez', 200, 200, x => K.fez(x, K.rnd(731), 86, 168, 124, 0));
    // le bicorne de Napoléon : la pièce posée sur l'écusson du Chef à vie (Resources/Ui/bicorne.png ; `node menukit.js <dossier> <dossier> bicorne` ne sort qu'elle)
    mk('bicorne', 200, 200, x => K.bicorne(x, K.rnd(733), 100, 178, 104, 0));
    // tracer sur la carte : la pastille de craie (blanche, à teinter à la couleur du joueur, à poser tous les 4 px le long du trait) et le crayon de chaque classe (la pointe en bas, au point 20 × 96)
    mk('trait_pastille', 24, 24, x => { const rr = K.rnd(1260), pts = []; for (let k = 0; k < 14; k++) { const a = k / 14 * Math.PI * 2, d = 8.6 + rr() * 1.8; pts.push([12 + Math.cos(a) * d, 12 + Math.sin(a) * d]); } x.fillStyle = '#ffffff'; x.beginPath(); pts.forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.closePath(); x.fill(); });
    ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'].forEach(cls => mk('crayon_' + cls, 40, 100, x => { const r = K.rnd(1261); x.translate(20, 70); K.shape(x, r, [[-8, -62], [8, -62], [8, 6], [0, 26], [-8, 6]], U.traceColor(cls), 3.5); K.shape(x, r, [[-8, -62], [8, -62], [8, -48], [-8, -48]], K.CREAM, 3); K.shape(x, r, [[-4, 15], [4, 15], [0, 26]], K.INK, 0); }));
    mk('languette_retour', 190, 120, x => { x.translate(0, 60); U.edgeTab(x, K.rnd(951), -1, 0, K.RED, 'retour'); });
    mk('languette_valider', 190, 120, x => { x.translate(-1730, 60); U.edgeTab(x, K.rnd(951), 1, 0, K.GREEN, 'coche'); });
    mk('languette_suite', 190, 120, x => { x.translate(-1730, 60); U.edgeTab(x, K.rnd(951), 1, 0, K.RED, 'suite'); });
    mk('fiche_perso', 790, 430, x => K.shape(x, K.rnd(951), [[10, 12], [770, 6], [776, 416], [6, 422]], '#1d1a23', 0));
    mk('panneau_mode', 400, 640, x => box(x, K.rnd(925), 10, 10, 390, 630, K.CREAM, 6));
    mk('panneau_mode_survol', 424, 664, x => { box(x, K.rnd(925), 10, 10, 414, 654, K.YELLOW, 6); box(x, K.rnd(925), 22, 22, 402, 642, K.CREAM, 6); });
    mk('panneau_mode_image', 320, 300, x => box(x, K.rnd(926), 10, 10, 310, 290, '#e6dcc0', 4));
    // événement, tribunal, hôtel, carte du chapitre
    const bar = (x, fill, sel) => { if (sel) K.shape(x, K.rnd(975), [[22, 4], [802, 4], [824, 67], [802, 130], [22, 130], [0, 67]], K.YELLOW, 4); K.shape(x, K.rnd(975), [[28, 12], [796, 12], [812, 67], [796, 122], [28, 122], [12, 67]], fill, 5); };
    mk('option_barre_choisie', 824, 134, x => bar(x, '#2c2a33', true));
    mk('bulletin_mini', 76, 56, x => { x.translate(38, 28); x.rotate(-0.1); const r = K.rnd(975); K.shape(x, r, [[-30, -20], [30, -20], [30, 20], [-30, 20]], K.CREAM, 3.5); K.line(x, r, [[-18, -4], [18, -4]], 2, K.INK, 0.5); K.line(x, r, [[-18, 6], [8, 6]], 2, K.RED, 0.5); });
    mk('bulletin_pose', 44, 32, x => box(x, K.rnd(560), 6, 5, 38, 27, K.CREAM, 3)); mk('bulletin_attendu', 44, 32, x => box(x, K.rnd(560), 6, 5, 38, 27, '#cfc4a8', 3));
    mk('pancarte_large', 460, 96, x => K.shape(x, K.rnd(981), [[10, 10], [450, 10], [450, 62], [244, 62], [230, 80], [216, 62], [10, 62]], K.CREAM, 5));
    mk('pancarte', 300, 96, x => K.shape(x, K.rnd(981), [[10, 10], [290, 10], [290, 62], [164, 62], [150, 80], [136, 62], [10, 62]], K.CREAM, 5));
    mk('etiquette_offert', 104, 44, x => { x.translate(52, 22); K.shape(x, K.rnd(981), [[-44, -15], [44, -15], [44, 15], [-44, 15]], K.YELLOW, 3.5); U.text(x, 'offert', 0, 1, 16, {}); });
    mk('feuille_carte', 1248, 1000, x => { x.translate(-340, -80); x.globalAlpha = 0.3; x.fillStyle = K.INK; x.fillRect(362, 104, 1220, 970); x.globalAlpha = 1; K.shape(x, K.rnd(991), [[352, 92], [960, 86], [1568, 94], [1574, 560], [1566, 1064], [960, 1070], [356, 1062], [346, 560]], '#f1e8cf', 6); });
    mk('legende_carte', 280, 460, x => { x.translate(-1618, -290); K.shape(x, K.rnd(991), [[1626, 300], [1890, 306], [1884, 742], [1632, 736]], K.CREAM, 5); });
    mk('panneau_chemin', 300, 244, x => { x.translate(-24, -288); K.shape(x, K.rnd(991), [[36, 300], [312, 296], [316, 520], [32, 524]], K.CREAM, 5); });
    mk('etape_zone_secrete', 96, 96, x => { const r = K.rnd(991); K.blob(x, r, 48, 48, 40, 40, '#45424d', 6); K.shape(x, r, [[48, 22], [76, 66], [20, 66]], K.YELLOW, 3.5); K.almond(x, r, 48, 51, 13, 8, K.RED, 0, 1); });
    return res;
  });
  let n = 0; for (const k in files) { const d = k.startsWith('D:'); fs.writeFileSync(path.join(d ? dec : ui, (d ? k.slice(2) : k) + '.png'), Buffer.from(files[k].split(',')[1], 'base64')); n++; }
  console.log(n, 'images'); await b.close();
})();
