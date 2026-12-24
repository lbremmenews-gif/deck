// L'avis « Coup d'État » sur la scène (24 décembre). Mesures Ce… lues dans UI/CombatScreen.CoupStage.cs.   node coup.js <maquette.png> <capture unity_coup_d_etat> [heros]
const vue = require('./outils/theatre'), [sortie, capture, qui = 'hibou'] = process.argv.slice(2);
vue({ sortie, capture, mesures: ['CoupStage'], images: { pig: 'CardFlips/flip_napoleon', hero: `CardFlips/flip_${qui}_bicorne` }, donnees: qui, dessin: (g, qui) => {
  const { x, C, im } = g; g.scene(3, C.CeCardY); const k = im.capture.width / 1920;
  x.drawImage(im.capture, 200 * k, 1014 * k, 1520 * k, 66 * k, 200, 1014, 1520, 66);
  x.drawImage(g.teinte(im.ruban_titre, '#e0ac35'), 580, C.CeRibY - 52, 760, 104); g.t("Coup d'État", 960, C.CeRibY + 3, 48, g.INK, 'Titre');
  const carte = (i, cx, cy, w, h, a) => { x.save(); x.translate(cx, cy); x.rotate(a * Math.PI / 180); g.carte(i, -w / 2, -h / 2, w, h); x.restore(); };
  carte(im.pig, C.CePigX, C.CePigY, C.CePigW, C.CePigH, -5); carte(im.hero, C.CeHeroX, C.CeCardY, C.CeHeroW, C.CeHeroH, 2);
  const L = C.CeSheetX - C.CeSheetW / 2, T = C.CeSheetY - C.CeSheetH / 2; g.feuille(L, T, C.CeSheetW, C.CeSheetH, C.CeBand, '#2f548f', '', 30); g.t('LE ' + qui.toUpperCase(), C.CeSheetX, T + C.CeBand / 2, 30, '#efe4c8', 'SerifB', 1);
  x.font = '25px "Serif"'; x.letterSpacing = '0px'; const w = C.CeSheetW - 96, o = []; [`Le ${qui[0].toUpperCase() + qui.slice(1)} a payé 250 pièces à Napoléon, qui lui a posé son bicorne sur la tête : le voilà Chef à vie.`, "Il n'y aura plus d'élection : il lira la boule jusqu'à la fin de la partie. Le Crapaud touche 50 pièces de parachute doré.", 'Pourquoi payer si cher pour lire une boule ? À vous de voir.'].forEach((p, i) => { if (i) o.push(null); let l = ''; p.split(' ').forEach(q => { const n = (l + ' ' + q).trim(); if (x.measureText(n).width > w) { o.push(l); l = q; } else l = n; }); o.push(l); });
  const H = o.reduce((a, q) => a + (q === null ? 24 : 31), 0); let y = T + C.CeBand + 14 + (C.CeTextH - H) / 2 + 15; o.forEach(q => { if (q === null) y += 24; else { g.t(q, C.CeSheetX, y, 25, g.INK, 'Serif'); y += 31; } });
  g.bouton('CONTINUER', C.CeSheetX, T + C.CeSheetH - 58, 320, 76, 26, true); } });
