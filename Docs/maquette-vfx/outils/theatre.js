// Pour les maquettes des écrans posés sur la scène de théâtre : charge les vraies images et les vraies mesures du jeu, puis dessine.
//   const vue = require('./outils/theatre');
//   await vue({ sortie, capture, mesures: ['EndStage'], images: { nom: fichier }, donnees, dessin: async (g, d) => { … } });
// mesures : les « const float Xx… = 12f » de UI/CombatScreen.<nom>.cs, dans g.C. dessin s'exécute dans la page ; g y porte : x (le contexte
// 1920x1080), im, C, t(texte, x, y, taille, couleur, police, interlettrage, alignement), lignes(texte, x, y, taille, largeur, couleur, police, interligne),
// teinte(image, couleur), melange(couleur, part d'encre), scene(teinte 0 à 3, y des rayons), ruban(texte, y, largeur, taille, couleur), feuille(x, y, l, h, bandeau, couleur, titre),
// carte(image de planche, x, y, l, h), bouton(texte, cx, cy, l, h, taille, jaune).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const UNITY = path.resolve(__dirname, '../../../Unity/Assets/_Project'), UI = n => path.join(UNITY, `Scripts/UI/CombatScreen.${n}.cs`);
const b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
const image = n => { const f = path.isAbsolute(n) ? n : ['Resources/Ui/', 'Art/UI/', 'Resources/'].map(d => path.join(UNITY, d, n + '.png')).find(q => fs.existsSync(q)); if (!f) throw new Error('image introuvable : ' + n); return b64(f); };
module.exports = async ({ sortie, capture, mesures = [], images = {}, donnees = {}, dessin }) => {
  const C = {}, ns = fs.readFileSync(UI('NoticeStage'), 'utf8'), ext = {};
  for (const n of ['NoticeStage', ...mesures]) for (const m of fs.readFileSync(UI(n), 'utf8').matchAll(/\b([A-Z]\w+) = (-?[\d.]+)f?[,;]/g)) C[m[1]] = +m[2];
  const liste = n => [...ns.slice(ns.indexOf(n + ' =')).split('\n')[0].matchAll(/0x(\w{6})/g)].map(m => '#' + m[1]);
  for (const n of ['notes_rayons', 'avis_rideau', 'avis_lambrequin', 'ruban_titre', 'paquet_feuille', 'paquet_bandeau', 'bouton_jaune', 'bouton_creme']) ext[n] = image(n);
  for (const [k, f] of Object.entries(images)) ext[k] = image(f);
  if (capture) ext.capture = b64(capture);
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  const url = await p.evaluate(async ({ ext, C, flats, cloths, donnees, code }) => {
    const im = {}, INK = '#15131a', CREAM = '#efe4c8', m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const x = m.getContext('2d'); x.textBaseline = 'middle';
    await Promise.all(Object.entries(ext).map(async ([k, s]) => { const i = new Image(); i.src = s; await i.decode(); im[k] = i; }));
    const g = { x, im, C, INK, CREAM, OR: '#f0c04a', ROUGE: '#c2412b', OCRE: '#e0ac35', BLEU: '#2b4f8f', VERT: '#2f6b45', HEROS: { rat: '#c2412b', crapaud: '#4f7d55', hibou: '#d49a16', serpent: '#2b4f8f', poisson: '#3f8f9a', chien: '#a5683a' } };
    g.t = (s, px, py, sz, col, f, sp, al) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.letterSpacing = (sp || 0) + 'px'; x.textAlign = al || 'center'; x.fillStyle = col || INK; x.fillText(s, px, py); };
    g.lignes = (s, px, py, sz, w, col, f, lh) => { x.font = sz + 'px "' + (f || 'Serif') + '"'; x.letterSpacing = '0px'; const L = ['']; s.split(' ').forEach(q => { const n = (L[L.length - 1] + ' ' + q).trim(); if (x.measureText(n).width > w) L.push(q); else L[L.length - 1] = n; }); L.forEach((l, i) => g.t(l, px, py + (i - (L.length - 1) / 2) * (lh || sz * 1.3), sz, col, f)); };
    g.teinte = (i, col) => { const c = document.createElement('canvas'); c.width = i.width; c.height = i.height; const y = c.getContext('2d'); y.drawImage(i, 0, 0); y.globalCompositeOperation = 'multiply'; y.fillStyle = col; y.fillRect(0, 0, c.width, c.height); y.globalCompositeOperation = 'destination-in'; y.drawImage(i, 0, 0); return c; };
    g.melange = (col, k) => '#' + [1, 3, 5].map((q, j) => Math.round(parseInt(col.slice(q, q + 2), 16) * (1 - k) + [21, 19, 26][j] * k).toString(16).padStart(2, '0')).join('');
    g.scene = (hue, ry) => { const s = C.NsRaysSize; x.fillStyle = flats[hue]; x.fillRect(0, 0, 1920, 1080); x.globalAlpha = C.NsRays; x.drawImage(im.notes_rayons, 960 - s / 2, ry - s / 2, s, s); x.globalAlpha = 1;
      const r = g.teinte(im.avis_rideau, cloths[hue]); x.drawImage(r, 0, 0); x.save(); x.translate(1920, 0); x.scale(-1, 1); x.drawImage(r, 0, 0); x.restore(); x.drawImage(g.teinte(im.avis_lambrequin, cloths[hue]), 0, im.capture ? 52 : 0); if (im.capture) x.drawImage(im.capture, 0, 0, im.capture.width, im.capture.height * 62 / 1080, 0, 0, 1920, 62); };
    g.ruban = (s, cy, w, sz, col) => { x.drawImage(g.teinte(im.ruban_titre, col || g.OCRE), 960 - w / 2, cy - 38, w, 76); g.t(s, 960, cy - 2, sz, INK, 'SerifB', sz * 0.1); };
    g.feuille = (px, py, w, h, bh, col, titre, sz) => { x.drawImage(im.paquet_feuille, px, py, w, h); x.drawImage(g.teinte(im.paquet_bandeau, col), px, py, w, bh); if (titre) { let z = sz; do { x.font = z + 'px "SerifB"'; x.letterSpacing = z * 0.05 + 'px'; } while (x.measureText(titre).width > w - 26 && --z > 11); g.t(titre, px + w / 2, py + bh / 2, z, CREAM, 'SerifB', z * 0.05); } };
    g.carte = (i, px, py, w, h) => { x.fillStyle = 'rgba(21,19,26,.22)'; x.fillRect(px + 10, py + 12, w, h); x.drawImage(i, 0, 0, i.width / 9, i.height / 6, px, py, w, h); };
    g.bouton = (s, cx, cy, w, h, sz, jaune) => { x.drawImage(jaune ? im.bouton_jaune : im.bouton_creme, cx - w / 2, cy - h / 2, w, h); g.t(s, cx, cy - 2, sz, INK, 'SerifB', 1); };
    await (new Function('return (' + code + ')')())(g, donnees);
    return m.toDataURL();
  }, { ext, C, flats: liste('NsFlats'), cloths: liste('NsCloths'), donnees, code: dessin.toString() });
  await b.close(); fs.writeFileSync(sortie, Buffer.from(url.split(',')[1], 'base64'));
};
