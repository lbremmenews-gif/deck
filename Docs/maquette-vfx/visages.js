// Les six têtes de Melchisédech (une par hôte) en petites images fixes, pour l'éventail de sa page dans la Collection (24 décembre).
//   node visages.js <Resources/Ui | -> [maquette.png <capture unity_collection_melchisedech>]      Mesures : UI/CombatScreen.HeroPage.cs (Hp…).
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), crypto = require('crypto'); const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project');
const IDS = ['rat', 'crapaud', 'hibou', 'serpent', 'poisson', 'chien'], [ui, vueF, cap] = process.argv.slice(2), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(), faces = {};
  for (const id of IDS) {
    faces[id] = await p.evaluate(async s => { const i = new Image(); i.src = s; await i.decode(); const c = document.createElement('canvas'); c.width = 256; c.height = 400; const x = c.getContext('2d'); x.imageSmoothingQuality = 'high'; x.drawImage(i, 0, 0, i.width / 9, i.height / 6, 0, 0, 256, 400); return c.toDataURL(); }, b64(path.join(UNITY, `Resources/CardFlips/flip_melchisedech_${id}.png`)));
    if (ui !== '-') { const f = path.join(ui, `visage_${id}.png`); fs.writeFileSync(f, Buffer.from(faces[id].split(',')[1], 'base64')); if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Ui/page_enluminure.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.createHash('md5').update('visage_' + id).digest('hex')).replace(/jouet_salem_0/g, `visage_${id}_0`)); }
  }
  await b.close(); if (!vueF) return;
  await require('./outils/theatre')({ sortie: vueF, capture: cap, mesures: ['HeroPage'], donnees: { faces, IDS }, dessin: async (g, { faces, IDS }) => {
    const { x, C, im } = g; x.drawImage(im.capture, 0, 0, 1920, 1080); const OX = 76, OY = 212, W = C.HpW;
    x.fillStyle = '#3b2d52'; x.fillRect(OX + 280, OY + 14, W - 300, C.HpH - 40);
    g.t('Melchisédech', OX + C.HpTextX, OY + 60, 60, g.CREAM, 'Titre', 0, 'left');
    const bloc = (h, s, y) => { g.t(h, OX + C.HpTextX, OY + y + 13, 17, '#f0cf7a', 'SerifB', 1, 'left'); x.font = '25px "Serif"'; let l = '', yy = OY + y + 46; const put = q => { g.t(q, OX + C.HpTextX, yy, 25, g.CREAM, 'Serif', 0, 'left'); yy += 31; }; s.split(' ').forEach(q => { const n = (l + ' ' + q).trim(); if (x.measureText(n).width > C.HpBossW) { put(l); l = q; } else l = n; }); put(l); };
    bloc('LE DERNIER COMBAT', 'Le possédé le prend en main et joue ces cartes contre vous.', 108); bloc('SIX VISAGES', 'Il prend la tête du héros possédé, et trois cartes faites avec ses dons.', 222);
    for (let i = 0; i < 6; i++) { const f = new Image(); f.src = faces[IDS[i]]; await f.decode(); const t = i - 2.5, w = C.HpFacesW, h = w * 1.5625; x.save(); x.translate(OX + C.HpFacesX + t * C.HpFacesStep, OY + C.HpFanY - 4 + t * t * 4); x.rotate(t * 3 * Math.PI / 180); x.fillStyle = 'rgba(8,5,3,.35)'; x.fillRect(-w / 2 - 5, -h / 2 + 7, w, h); x.drawImage(f, -w / 2, -h / 2, w, h); x.restore(); } } });
})();
