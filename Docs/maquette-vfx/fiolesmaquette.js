// node fiolesmaquette.js <sortie.png> <scène> [capture de fond] : maquettes « Bois-moi » (fioles bien visibles, 13 décembre)
// sur une vraie capture du jeu. Scènes : combat (le moment « BOIS-MOI », avec la bande du Lecteur), nolecteur (le même sans le Lecteur),
// possede (vu du possédé, ses deux boutons à droite), arrivee (une nouvelle fiole s'annonce sur la feuille du combat), avant (la barre d'avant).
// Les pièces dessinées sont celles de fioleskit.js (exportées pour Unity par fiolesvisibles.js).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const VFX = __dirname;
const ROOT = path.join(__dirname, '..', '..');
const FIOLES = path.join(ROOT, 'Unity/Assets/_Project/Resources/Fioles');
// captures de fond (13 décembre) : le combat contre Gabriel en grand (fil des fonds de combat), la feuille du combat gagné (fil « beau »)
const FOND_COMBAT = path.join(ROOT, 'ArtDirection/fioles-visibles/fond_combat_gabriel.jpg');
const FOND_VICTOIRE = path.join(ROOT, 'ArtDirection/beau/apres/victoire_feuille_du_combat.jpg');
const BASES = { combat: FOND_COMBAT, possede: FOND_COMBAT, nolecteur: FOND_COMBAT, arrivee: FOND_VICTOIRE, avant: FOND_VICTOIRE };
// cadre du dessin de chaque flacon dans sa planche (fractions) ; topx : l'abscisse de son point le plus haut, où pend la ficelle
// (mêmes nombres que FlaskTops dans CombatScreen.FiolesVisibles.cs)
const bbox = {"bis_repetita": {"bbox": [0.176, 0.172, 0.828, 0.938], "topx": 0.496, "top50": 0.176}, "bouillon": {"bbox": [0.117, 0.098, 0.883, 0.934], "topx": 0.486, "top50": 0.098}, "cafe_de_sacristie": {"bbox": [0.141, 0.125, 0.859, 0.938], "topx": 0.455, "top50": 0.172}, "colle_a_hosties": {"bbox": [0.246, 0.051, 0.801, 0.938], "topx": 0.67, "top50": 0.387}, "eau_benite": {"bbox": [0.238, 0.117, 0.754, 0.938], "topx": 0.5, "top50": 0.117}, "eau_de_vie": {"bbox": [0.219, 0.125, 0.773, 0.938], "topx": 0.494, "top50": 0.129}, "eau_du_bain": {"bbox": [0.125, 0.207, 0.879, 0.938], "topx": 0.576, "top50": 0.219}, "encens_liquide": {"bbox": [0.266, 0.039, 0.797, 0.934], "topx": 0.496, "top50": 0.043}, "fond_de_calice": {"bbox": [0.211, 0.16, 0.789, 0.934], "topx": 0.533, "top50": 0.16}, "huile_de_coude": {"bbox": [0.184, 0.141, 0.848, 0.934], "topx": 0.768, "top50": 0.367}, "larmes_de_crocodile": {"bbox": [0.215, 0.094, 0.832, 0.938], "topx": 0.494, "top50": 0.094}, "liqueur_des_peres": {"bbox": [0.109, 0.074, 0.891, 0.938], "topx": 0.496, "top50": 0.078}, "philtre_du_lundi": {"bbox": [0.211, 0.121, 0.809, 0.941], "topx": 0.678, "top50": 0.367}, "sirop_de_cierge": {"bbox": [0.215, 0.055, 0.785, 0.938], "topx": 0.676, "top50": 0.344}, "tisane": {"bbox": [0.266, 0.105, 0.766, 0.938], "topx": 0.498, "top50": 0.152}, "vin_de_messe": {"bbox": [0.266, 0.082, 0.738, 0.938], "topx": 0.486, "top50": 0.082}, "vinaigre": {"bbox": [0.25, 0.156, 0.742, 0.934], "topx": 0.5, "top50": 0.16}};
const dataUrl = (p) => 'data:' + (p.endsWith('.png') ? 'image/png' : 'image/jpeg') + ';base64,' + fs.readFileSync(p).toString('base64');
const font = (p) => 'data:font/ttf;base64,' + fs.readFileSync(p).toString('base64');

(async () => {
  const out = process.argv[2], scene = process.argv[3] || 'combat', fond = process.argv[4];
  const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1920, height: 1080 } });
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => console.log('LOG', m.text()));
  await p.setContent(`<html><head><style>
    @font-face { font-family: 'DejaVu Serif'; src: url(${font(path.join(ROOT, 'Unity/Assets/_Project/Art/Fonts/DejaVuSerif.ttf'))}); }
    @font-face { font-family: 'DejaVu Serif'; font-weight: bold; src: url(${font(path.join(ROOT, 'Unity/Assets/_Project/Art/Fonts/DejaVuSerif-Bold.ttf'))}); }
    body{margin:0}</style></head><body><canvas id=c width=1920 height=1080></canvas></body></html>`);
  for (const f of ['cards.js']) await p.addScriptTag({ path: path.join(VFX, f) });
  await p.addScriptTag({ path: path.join(VFX, 'fioleskit.js') });
  const imgs = { base: dataUrl(fond || BASES[scene] || BASES.combat) };
  for (const id of Object.keys(bbox)) imgs[id] = dataUrl(path.join(FIOLES, id + '.png'));
  const d = await p.evaluate(async ({ imgs, bbox, scene }) => {
    await document.fonts.load('bold 20px "DejaVu Serif"'); await document.fonts.load('20px "DejaVu Serif"');
    const load = (src) => new Promise(res => { const i = new Image(); i.onload = () => res(i); i.src = src; });
    const I = {}; for (const k of Object.keys(imgs)) I[k] = await load(imgs[k]);
    const c = document.getElementById('c'), x = c.getContext('2d');
    const K = window.inkKit, FK = window.fioleKit, RED = '#c2412b', INK = '#15131a';
    // italique de TextMesh Pro : la police droite, penchée
    const ital = (t, px, py, size, align, col) => { x.save(); x.font = size + 'px "DejaVu Serif"'; x.fillStyle = col; x.textAlign = align || 'left'; x.textBaseline = 'middle';
      x.translate(px, py); x.transform(1, 0, -0.21, 1, 0, 0); x.fillText(t, 0, 0); const w = x.measureText(t).width; x.restore(); return w; };
    x.drawImage(I.base, 0, 0);

    if (scene !== 'arrivee' && scene !== 'avant') {
    // --- barre du haut : les fioles passent à droite, à place fixe (x 1558 à 1702) ; reliques et carnet à leur gauche
    const strip = (sx, dx, w) => x.drawImage(I.base, sx, 0, w, 63, dx, 0, w, 63);
    const icon = (cx, ncx, w) => x.drawImage(I.base, cx - w / 2, 2, w, 60, ncx - w / 2, 2, w, 60);
    strip(1080, 1390, 360);                // efface carnet, fioles et reliques (x 1390 à 1750)
    icon(1477, 1425, 52);                  // carnet
    icon(1671, 1477, 46); icon(1717, 1523, 46); // les deux reliques
    // HP : 12/70 dans la barre
    x.drawImage(I.base, 1100, 8, 100, 46, 126, 8, 100, 46);
    x.fillStyle = '#e8573f'; x.font = 'bold 27px "DejaVu Serif"'; x.textBaseline = 'middle'; x.fillText('12/70', 129, 32);
    // HP sous ma carte : 12 / 70
    x.fillStyle = '#45424d'; x.fillRect(657, 708, 178, 14);
    x.fillStyle = '#c2412b'; x.fillRect(657, 708, Math.round(178 * 12 / 70), 14);
    x.strokeStyle = INK; x.lineWidth = 2.5; x.strokeRect(656, 707, 180, 16);
    x.fillStyle = '#efe4c8'; x.font = 'bold 18px "DejaVu Serif"'; x.textAlign = 'center'; x.fillText('12 / 70', 746, 716); x.textAlign = 'left';

    // --- la bande du Lecteur, resserrée (x 550 à 1430 au lieu de 550 à 1550) : le coin des fioles est libre
    if (scene !== 'nolecteur') {
      x.fillStyle = 'rgba(241,234,215,0.86)'; x.fillRect(550, 81, 880, 84);
      ital('Gabriel aux Mille Yeux. Vous en avez huit, à vous quatre.', 990, 107, 24, 'center', INK);
      ital('Faites le calcul.', 990, 139, 24, 'center', INK);
    }
    // --- les trois fioles suspendues sous la barre, côte à côte (x 1436 à 1704 : à gauche des boutons du possédé)
    const hooks = [1486, 1570, 1654];
    const set = [
      { id: 'eau_benite', len: 26, ang: -0.035 },
      { id: 'vinaigre', len: 30, ang: 0.03 },
      { id: 'cafe_de_sacristie', len: 26, ang: -0.02 },
    ];
    const S = 104; // côté de l'image du flacon
    set[0].len = 16; set[1].len = 20; set[2].len = 16;
    const HY = 62; // les crochets, juste sous la barre
    const halo = (cx, cy, rx, ry, a) => { x.save(); x.translate(cx, cy); x.scale(rx / ry, 1); const g = x.createRadialGradient(0, 0, 2, 0, 0, ry); g.addColorStop(0, 'rgba(241,234,215,' + a + ')'); g.addColorStop(0.62, 'rgba(241,234,215,' + (a * 0.85) + ')'); g.addColorStop(1, 'rgba(241,234,215,0)'); x.fillStyle = g; x.beginPath(); x.arc(0, 0, ry, 0, Math.PI * 2); x.fill(); x.restore(); };
    const gold = (cx, cy, r) => { const g = x.createRadialGradient(cx, cy, 2, cx, cy, r); g.addColorStop(0, 'rgba(224,172,53,0.36)'); g.addColorStop(1, 'rgba(224,172,53,0)'); x.fillStyle = g; x.beginPath(); x.arc(cx, cy, r, 0, Math.PI * 2); x.fill(); };
    set.forEach((f, i) => { const bb = bbox[f.id]; f.top = HY + f.len - bb.top50 * S + 2; f.mid = f.top + S * 0.56; });
    halo(1570, 128, 168, 78, 0.9);
    set.forEach((f, i) => gold(hooks[i], set[i].mid, S * 0.42));
    set.forEach((f, i) => {
      const hx = hooks[i], hy = HY, bb = bbox[f.id];
      x.save(); x.translate(hx, hy); x.rotate(f.ang);
      const attachY = f.len, top = attachY - bb.top50 * S + 2;
      FK.string(x, 20 + i, 0, 4, 0, attachY);
      x.drawImage(I[f.id], -S / 2, top, S, S);
      x.restore();
      FK.hook(x, 30 + i, hx, hy);
      f.bottom = hy + f.len + (bb.bbox[3] - bb.top50) * S; f.cx = hx + Math.sin(f.ang) * (f.len + S * 0.5);
    });

    if (scene === 'combat' || scene === 'possede' || scene === 'nolecteur') {
      // --- le moment : l'Eau Bénite secoue son étiquette (le mot, et pourquoi), une manicule imprimée dessus
      const f0 = set[0];
      const w = 214, h = 50, tcx = f0.cx - 8, ttop = f0.bottom + 6;
      const tx = tcx - w / 2, ty = ttop + h / 2; // la pointe gauche de l'étiquette
      K.line(x, K.rnd(77), [[f0.cx, f0.bottom - 30], [f0.cx - 6, f0.bottom - 6], [tx + 4, ty]], 1.6, INK, 0.5);
      const r = K.rnd(41); K.setAmp(1.2);
      x.save(); x.translate(tx, ty); x.rotate(-0.03);
      x.save(); x.globalAlpha = 0.18; K.shape(x, r, [[-8 + 3, 4], [12 + 3, -h / 2 + 4], [w + 3, -h / 2 + 4], [w + 3, h / 2 + 4], [12 + 3, h / 2 + 4]], INK, 0); x.restore();
      K.shape(x, r, [[-8, 0], [12, -h / 2], [w, -h / 2], [w, h / 2], [12, h / 2]], FK.PAPER, 2.6);
      K.blob(x, r, 3, 0, 3.8, 3.8, '#c9a66b', 1.6);
      x.save(); x.translate(22, -1); x.scale(0.36, 0.36); x.translate(0, -26); FK.manicule(x, 5); x.restore();
      x.fillStyle = RED; x.textAlign = 'center'; x.textBaseline = 'middle';
      x.font = 'bold 21px "DejaVu Serif"'; x.fillText('BOIS-MOI', 128, -9);
      ital('il te reste 12 PV', 128, 13, 16, 'center', RED);
      x.restore();
      console.log('etiquette', Math.round(tx - 8), Math.round(ttop), Math.round(tx + w), Math.round(ttop + h), 'flacons bas', set.map(f => Math.round(f.bottom)).join(','));
    }
    }
    if (scene === 'arrivee') {
      // --- hors combat : la barre garde trois poches de papier, à la même place que les crochets du combat
      const strip = (sx, dx, w) => x.drawImage(I.base, sx, 0, w, 63, dx, 0, w, 63);
      const icon = (cx, ncx, w) => x.drawImage(I.base, cx - w / 2, 2, w, 60, ncx - w / 2, 2, w, 60);
      strip(1080, 1390, 360);
      icon(1568, 1410, 52);                  // carnet, à gauche des poches
      const pockets = [1486, 1570, 1654];
      // un voile léger : le moment de l'arrivée
      x.fillStyle = 'rgba(21,19,26,0.42)'; x.fillRect(0, 64, 1920, 1016);
      FK.pocket(x, 61, pockets[0], 32, 62, 54, false);
      x.drawImage(I['vinaigre'], pockets[0] - 31, 32 - 33, 62, 62);
      // la poche qui attend : bord doré
      FK.pocket(x, 62, pockets[1], 32, 62, 54, true);
      x.save(); x.strokeStyle = 'rgba(224,172,53,0.95)'; x.lineWidth = 3; x.setLineDash([]); x.strokeRect(pockets[1] - 33, 3, 66, 58); x.restore();
      FK.pocket(x, 63, pockets[2], 32, 62, 54, true);
      // la fiole surgit au milieu, sur sa fiche, puis file dans sa poche
      const cx = 960, cy = 470, W = 620, H = 300;
      x.save(); x.globalAlpha = 0.25; x.fillStyle = INK; x.fillRect(cx - W / 2 + 8, cy - H / 2 + 9, W, H); x.restore();
      K.setAmp(1.4); K.shape(x, K.rnd(12), [[cx - W / 2, cy - H / 2 + 2], [cx + W / 2, cy - H / 2 - 2], [cx + W / 2 - 2, cy + H / 2], [cx - W / 2 + 2, cy + H / 2 - 2]], FK.PAPER, 3);
      const fx = cx - 170, fy = cy + 6;
      const g = x.createRadialGradient(fx, fy, 4, fx, fy, 130); g.addColorStop(0, 'rgba(224,172,53,0.6)'); g.addColorStop(1, 'rgba(224,172,53,0)');
      x.fillStyle = g; x.beginPath(); x.arc(fx, fy, 130, 0, Math.PI * 2); x.fill();
      for (let k = 0; k < 12; k++) { const a = k / 12 * Math.PI * 2 + 0.2; K.line(x, K.rnd(80 + k), [[fx + Math.cos(a) * 92, fy + Math.sin(a) * 88], [fx + Math.cos(a) * 116, fy + Math.sin(a) * 110]], 3, '#e0ac35', 0.4); }
      x.drawImage(I['encens_liquide'], fx - 92, fy - 96, 184, 184);
      x.fillStyle = INK; x.textBaseline = 'middle'; x.textAlign = 'left';
      const tx0 = cx - 40;
      x.font = 'bold 15px "DejaVu Serif"'; x.fillStyle = RED; x.fillText('N O U V E L L E   F I O L E', tx0, cy - 92);
      x.fillStyle = INK; x.font = 'bold 30px "DejaVu Serif"'; x.fillText("L'ENCENS", tx0, cy - 50); x.fillText('LIQUIDE', tx0, cy - 14);
      K.line(x, K.rnd(3), [[tx0, cy + 12], [tx0 + 300, cy + 10]], 2, INK, 0.4);
      ital('9 dégâts à tous les ennemis.', tx0, cy + 42, 21, 'left', INK);
      ital('Gratuite, pour le prochain combat.', tx0, cy + 76, 16, 'left', '#6e6657');
      // la trajectoire vers la poche
      x.save(); x.setLineDash([3, 10]); x.lineCap = 'round'; x.strokeStyle = 'rgba(224,172,53,0.95)'; x.lineWidth = 4;
      x.beginPath(); x.moveTo(fx + 40, fy - 120); x.bezierCurveTo(fx + 200, 120, pockets[1] - 260, 70, pockets[1] - 40, 46); x.stroke(); x.restore();
      K.shape(x, K.rnd(5), [[pockets[1] - 58, 36], [pockets[1] - 38, 46], [pockets[1] - 56, 58]], null, 3.4);
    }
    if (scene === 'possede') {
      // contrôle : les deux boutons du possédé (x 1708 à 1904, y 82 à 178) ne touchent rien
      const btn = (cy, txt, col) => { x.fillStyle = col; x.fillRect(1708, cy - 22, 196, 44); x.fillStyle = '#efe4c8'; x.font = 'bold 15px "DejaVu Serif"'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(txt, 1806, cy); x.textAlign = 'left'; };
      btn(104, 'ONGLET SOMBRE', '#2b2833'); btn(156, 'SE RÉVÉLER', '#a3301e');
    }
    return c.toDataURL('image/png');
  }, { imgs, bbox, scene });
  fs.writeFileSync(out, Buffer.from(d.split(',')[1], 'base64'));
  await b.close();
})();
