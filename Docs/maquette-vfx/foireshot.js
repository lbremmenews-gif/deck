// Aperçus de la Fête foraine du Diable (maquettes des écrans, pour juger avant Unity).  node foireshot.js [dossier]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2] || path.resolve(__dirname, 'out/foire'); fs.mkdirSync(out, { recursive: true });
  const fonts = process.env.FONTS || path.resolve(__dirname, '../../Unity/Assets/_Project/Art/Fonts');
  const F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  for (const f of ['cards.js', 'ui.js', 'lieux.js', 'peinture.js', 'foire.js', 'foire2.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const papier = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'outils/papier.png')).toString('base64');
  const files = await p.evaluate(async (papier) => {
    { const im = new Image(); im.src = papier; await im.decode(); window.foirePapier = im; }
    const K = window.inkKit, L = window.lieux, Fo = window.foire, res = {}, OS = '#f3ead0';
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/jpeg', 0.9); };
    const at = (x, dx, dy, fn, s) => { x.save(); x.translate(dx, dy); if (s) x.scale(s, s); fn(); x.restore(); };
    const bandeau = (x, titre, score, temps) => { x.fillStyle = 'rgba(12,8,14,0.78)'; x.fillRect(0, 0, 1920, 0); L.txt(x, titre, 960, 1040, 30, { color: OS, font: L.TITLE, spacing: 4 }); if (score) L.txt(x, score, 150, 1040, 34, { color: OS, font: L.TITLE }); if (temps) L.txt(x, temps, 1770, 1040, 34, { color: OS, font: L.TITLE }); };
    const carte = (x, nom) => { const q = Fo.ALLEE[nom], one = document.createElement('canvas'); one.width = 512; one.height = 800; window.drawCard(nom, one.getContext('2d'), 'idle', 0.3, 0, 0); x.fillStyle = 'rgba(21,19,26,0.5)'; x.fillRect(q[0] - q[2] / 2 + 8, q[1] - q[3] / 2 + 10, q[2], q[3]); x.drawImage(one, q[0] - q[2] / 2, q[1] - q[3] / 2, q[2], q[3]); };
    const F2 = window.foire2, vit = id => { const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; F2.vitrine(c.getContext('2d'), id); return c; };
    const NOMS = { roue: 'LA ROUE DES SUPPLICES', tir: 'LE TIR AUX YEUX', bougies: "L'ANNIVERSAIRE", pince: 'LA PINCE' };
    mk('1_allee', 1920, 1080, x => { Fo.allee(x, K.rnd(5001), { cartes: n => carte(x, n) });
      ['roue', 'tir', 'bougies', 'pince'].forEach((id, i) => { const d = document.createElement('canvas'); d.width = Fo.PORTES.w; d.height = Fo.PORTES.h; Fo.porteVide(d.getContext('2d'), 5600 + i * 3, NOMS[id], id === 'tir' ? (() => { const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; Fo.tir(c.getContext('2d'), K.rnd(5002)); return c; })() : vit(id)); x.drawImage(d, Fo.PORTES.cx[i] - 170, Fo.PORTES.top); }); const A = Fo.ALLEE.ardoise;
      L.txt(x, 'GROS LOT : 14 / 32 DENTS', (A[0] + A[2]) / 2, A[1] + 24, 21, { color: OS, spacing: 2 });
      ['Le Rat', 'Le Crapaud', 'Le Hibou', 'Le Chien'].forEach((n, i) => { const y = A[1] + 62 + i * 40, col = i === 3 ? '#d9a531' : OS, tot = [150, 240, 210, 330][i]; L.txt(x, n, A[0] + 14, y, 20, { color: col, align: 'left' }); for (let k = 0; k < 4; k++) Fo.medaille(x, K.rnd(60 + i * 5 + k), A[0] + 187 + k * 38, y - 2, 0.3, (i * 3 + k * 2) % 4); L.txt(x, tot + ' pts', A[0] + 450, y, 19, { color: col, align: 'right' }); L.txt(x, String(2 + i * 2), A[0] + 490, y, 19, { color: OS, align: 'right' }); Fo.dent(x, K.rnd(80 + i), A[0] + 506, y + 2, 0.2, OS); }); });
    mk('2_tir_chien', 1920, 1080, x => { Fo.tir(x, K.rnd(5002)); Fo.TIR.eyes.forEach((e, i) => at(x, e[0] - 120, e[1] - 75, () => Fo.oeilCible(x, K.rnd(90 + i), i === 8 ? 'creve' : i === 1 || i === 6 ? 'ouvert' : 'ferme')));
      at(x, 900, 75, () => Fo.oeilCible(x, K.rnd(95), 'or'), 1); at(x, 1080, 330, () => Fo.viseur(x, K.rnd(96)));
      at(x, 890, 400, () => Fo.carabine(x, K.rnd(5105), 'chien'), 1.05); Fo.coiffe(x, K.rnd(5145), 'chien'); at(x, 420, 880, () => Fo.museau(x, K.rnd(1), 'chien')); bandeau(x, 'LE TIR AUX YEUX', '40', '7 balles'); });
    mk('3_queue_serpent', 1920, 1080, x => { Fo.queue(x, K.rnd(5003)); const Q = Fo.QUEUE; const pts = []; for (let i = 0; i <= 44; i++) { const t = i / 44, px = Q.x0 + (Q.x1 - Q.x0) * t; pts.push([px, Q.y + Math.sin(t * 9) * 120 * (0.4 + t * 0.6) + Math.sin(t * 23) * 30]); }
      K.line(x, K.rnd(1), pts, 46, K.INK, 0); K.line(x, K.rnd(1), pts, 34, '#7d1f24', 0); at(x, pts[0][0] - 96, pts[0][1] - 60, () => Fo.pointe(x, K.rnd(2)));
      at(x, pts[16][0] - 150, pts[16][1] - 80, () => Fo.anneau(x, K.rnd(5113), 'serpent')); Fo.coiffe(x, K.rnd(5143), 'serpent'); bandeau(x, 'LA QUEUE DU DIABLE', '36 %', '19 s'); });
    mk('4_tape_crapaud', 1920, 1080, x => { Fo.tape(x, K.rnd(5004)); const H = Fo.TAPE.holes; [[1, 0], [5, 1], [6, 2]].forEach(a => { const h = H[a[0]]; at(x, h[0] - 100 * h[2], h[1] - 200 * h[2], () => { a[1] === 1 ? Fo.taupeTrou(x, K.rnd(7), false) : Fo.diablotin(x, K.rnd(8 + a[1]), a[1] === 2); }, h[2]); at(x, h[0] - 170 * h[2], h[1] - 10 * h[2], () => Fo.trouDevant(x, K.rnd(9)), h[2]); });
      at(x, H[6][0] - 60, H[6][1] - 330, () => Fo.pif(x, K.rnd(3))); at(x, H[6][0] - 20, H[6][1] - 420, () => Fo.maillet(x, K.rnd(5121), 'crapaud'), 1.3); Fo.coiffe(x, K.rnd(5141), 'crapaud'); bandeau(x, 'TAPE-DIABLOTINS', '44', '11 s'); });
    mk('5_train_hibou', 1920, 1080, x => { Fo.train(x, K.rnd(5005)); [0.25, 0.5, 0.95].forEach((s, i) => at(x, 960 - 700 * s, 470 - 430 * s, () => Fo.arche(x, K.rnd(20 + i)), s)); at(x, 1050, 250, () => Fo.spectre(x, K.rnd(5243), 3), 1.1);
      at(x, 0, 620, () => Fo.wagon(x, K.rnd(5132), 'hibou')); Fo.coiffe(x, K.rnd(5142), 'hibou'); bandeau(x, 'LE TRAIN FANTÔME', 'Retiens-les.', '3 / 5'); });
    mk('6_glaces_rat', 1920, 1080, x => { Fo.glaces(x, K.rnd(5006)); Fo.GLACES.mirrors.forEach((m, i) => { at(x, m[0], m[1], () => { if (i === 3) { x.translate(300, 0); x.scale(-1, 1); } Fo.reflet(x, 'rat', i === 3); }); at(x, m[0] - 30, m[1] - 90, () => Fo.cadre(x, K.rnd(40 + i))); });
      at(x, 760, 700, () => Fo.patte(x, K.rnd(5150), 'rat', 160, 90, 1, 0, 340)); Fo.coiffe(x, K.rnd(5140), 'rat'); bandeau(x, 'LE PALAIS DES GLACES', 'Lequel n\'est pas toi ?', '2 / 5'); });
    mk('7_tir_poisson', 1920, 1080, x => { Fo.tir(x, K.rnd(5002)); at(x, 890, 400, () => Fo.carabine(x, K.rnd(5104), 'poisson'), 1.05); Fo.bocal(x, K.rnd(5160)); Fo.coiffe(x, K.rnd(5144), 'poisson'); });
    mk('8_pattes', 1920, 1080, x => { x.fillStyle = '#e9dfc6'; x.fillRect(0, 0, 1920, 1080); Fo.HEROS.forEach((h, i) => { at(x, 10 + i * 318, 30, () => Fo.carabine(x, K.rnd(5100 + i), h), 0.5); at(x, 60 + i * 318, 400, () => Fo.maillet(x, K.rnd(5120 + i), h), 0.5); at(x, 80 + i * 318, 700, () => Fo.anneau(x, K.rnd(5110 + i), h), 0.55); L.txt(x, h.toUpperCase(), 160 + i * 318, 30, 26, { font: L.TITLE, spacing: 3 }); }); });
    mk('9_pieces', 1920, 1080, x => { x.fillStyle = '#e9dfc6'; x.fillRect(0, 0, 1920, 1080); Fo.HEROS.forEach((h, i) => at(x, 20 + i * 316, 930, () => Fo.museau(x, K.rnd(5170 + i), h), 0.5)); for (let i = 0; i < 8; i++) at(x, 10 + i * 238, 10, () => Fo.spectre(x, K.rnd(5240 + i), i), 0.64);
      at(x, 520, 360, () => Fo.diablotin(x, K.rnd(1), false)); at(x, 740, 360, () => Fo.diablotin(x, K.rnd(2), true)); at(x, 960, 360, () => Fo.taupeTrou(x, K.rnd(3), false)); at(x, 1180, 360, () => Fo.taupeTrou(x, K.rnd(4), true));
      ['ferme', 'ouvert', 'or', 'creve'].forEach((k, i) => at(x, 520 + i * 250, 640, () => Fo.oeilCible(x, K.rnd(5 + i), k))); for (let m = 0; m < 4; m++) Fo.medaille(x, K.rnd(9 + m), 580 + m * 130, 900, 1, m); Fo.dent(x, K.rnd(13), 1120, 900, 1); at(x, 1220, 830, () => Fo.caseFoire(x, K.rnd(14))); at(x, 1400, 380, () => Fo.cadre(x, K.rnd(15)), 0.9); at(x, 1427, 461, () => Fo.reflet(x, 'chien', false), 0.9); at(x, 1427, 461, () => Fo.fissure(x, K.rnd(16)), 0.9); });
    const tete = (x, h, k) => { Fo.coiffe(x, K.rnd(5140 + k), h); at(x, 660, 880, () => Fo.museau(x, K.rnd(5170 + k), h)); };
    const patte = (x, h, k, px, py, rot) => at(x, px, py, () => { x.rotate(rot || 0); x.translate(-160, -90); Fo.patte(x, K.rnd(5150 + k), h, 160, 90, 0.9, 0, 340); });
    mk('10_peche_chien', 1920, 1080, x => { x.drawImage(vit('peche'), 0, 0); at(x, 1100, 330, () => F2.canne(x, K.rnd(1)), 1); K.line(x, K.rnd(2), [[1158, 350], [1130, 690]], 3, K.INK, 0.3); at(x, 1100, 680, () => F2.hamecon(x, K.rnd(3))); patte(x, 'chien', 5, 1150, 900, 0.1); tete(x, 'chien', 5); bandeau(x, 'LA PÊCHE AUX ÂMES', '35 pts', '18 s'); });
    mk('11_roue_hibou', 1920, 1080, x => { x.drawImage(vit('roue'), 0, 0); patte(x, 'hibou', 2, 1560, 880, -0.35); tete(x, 'hibou', 2); bandeau(x, 'LA ROUE DES SUPPLICES', '32 pts', 'tour 3 / 5'); });
    mk('12_bougies_crapaud', 1920, 1080, x => { x.drawImage(vit('bougies'), 0, 0); at(x, 860, 380, () => F2.souffle(x, K.rnd(4))); tete(x, 'crapaud', 1); bandeau(x, "L'ANNIVERSAIRE DU DIABLE", '29 pts', '12 s'); });
    mk('13_cartes_poisson', 1920, 1080, x => { x.drawImage(vit('cartes'), 0, 0); patte(x, 'poisson', 4, 1080, 560, -0.1); Fo.bocal(x, K.rnd(5160)); Fo.coiffe(x, K.rnd(5144), 'poisson'); bandeau(x, 'LA DISEUSE', '32 pts', '27 s'); });
    mk('14_grandhuit_rat', 1920, 1080, x => { x.drawImage(vit('grandhuit'), 0, 0); at(x, 0, 620, () => Fo.wagon(x, K.rnd(5130), 'rat')); Fo.coiffe(x, K.rnd(5140), 'rat'); bandeau(x, 'LE GRAND HUIT', '41 pts', '17 s'); });
    mk('15_cornes_serpent', 1920, 1080, x => { x.drawImage(vit('cornes'), 0, 0); patte(x, 'serpent', 3, 1000, 900, -0.15); at(x, 900, 840, () => F2.cerceau(x, K.rnd(5)), 1.2); tete(x, 'serpent', 3); bandeau(x, 'LE LANCER DE CORNES', '25 pts', '5 cerceaux'); });
    mk('16_chamboule_chien', 1920, 1080, x => { x.drawImage(vit('chamboule'), 0, 0); at(x, 920, 380, () => F2.boule(x, K.rnd(6)), 1); patte(x, 'chien', 5, 1300, 880, -0.3); tete(x, 'chien', 5); bandeau(x, 'LE CHAMBOULE-TÊTES', '0 pts', '5 balles'); });
    mk('17_pince_rat', 1920, 1080, x => { x.drawImage(vit('pince'), 0, 0); patte(x, 'rat', 0, 1520, 960, -0.2); tete(x, 'rat', 0); bandeau(x, 'LA PINCE', '0 pts', '3 essais'); });
    return res;
  }, papier);
  for (const k in files) fs.writeFileSync(path.join(out, k + '.jpg'), Buffer.from(files[k].split(',')[1], 'base64'));
  console.log(Object.keys(files).length, 'aperçus dans', out); await b.close();
})();
