// Les images du Discord de Melchisedec (25 décembre), dessinées avec le trait du jeu.
// Tout vient des outils du jeu (Docs/maquette-vfx, branche claude/project-thread-wz5vjs) : cards.js pour les cartes et le trait, papier.png pour
// le papier, logo_titre.png pour le titre, mots.txt pour le nom des cartes dans chaque langue. Aucune image prise ailleurs.
//   ART=/dossier/du/depot node visuels.js <dossier de sortie> [images, séparées par des virgules]
// Tailles lues sur la doc de Discord le 25 décembre 2026 : portrait 512 x 512 (rond à l'écran), emoji 128 x 128 et moins de 256 Ko,
// autocollant 320 x 320 et moins de 512 Ko, bannière de Salem 680 x 240 au moins.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const RACINE = process.env.ART || path.resolve(__dirname, '../..'), DESSINS = path.join(RACINE, 'Docs/maquette-vfx'), UNITY = path.join(RACINE, 'Unity/Assets/_Project');
const b64 = (f, mime) => 'data:' + mime + ';base64,' + fs.readFileSync(f).toString('base64');
const LANGUES = ['fr', 'en', 'es', 'it', 'de', 'ru', 'zh'];
const PHRASES = {   // les accroches du trailer et de la page Steam, mot pour mot
  fr: ['Quatre montent au Paradis.', 'L’un d’eux ment.'], en: ['Four climb to Heaven.', 'One of them is lying.'], es: ['Cuatro suben al Paraíso.', 'Uno de ellos miente.'],
  it: ['Quattro salgono in Paradiso.', 'Uno di loro mente.'], de: ['Vier steigen ins Paradies auf.', 'Einer von ihnen lügt.'], ru: ['Четверо поднимаются в Рай.', 'Один из них лжёт.'], zh: ['四个登上天堂。', '其中一个在说谎。'] };
// cards.js écrit les noms avec une espace entre les lettres : { 'L E   R A T': 'T H E   R A T' }
function noms(lang) {
  const k = LANGUES.indexOf(lang), o = {};
  for (const c of fs.readFileSync(path.join(RACINE, 'Docs/outils/langue/peints/mots.txt'), 'utf8').split('\n').filter(l => l && l[0] !== '#').map(l => l.split('\t')))
    if (c[0].length > 2 && !c[0].includes('|') && c[k] && c[k] !== '=') o[c[0].split('').join(' ')] = c[k].replace(/\^[\d.]+$/, '').split('').join(' ');
  return o;
}
const TETES = ['rat', 'toad', 'owl', 'snake', 'possessed', 'salem'], OBJETS = ['the_eye', 'angel', 'tinfoil', 'guilty', 'innocent', 'coin', 'ladder', 'drink_me', 'dagger', 'card'];
// L'icône du serveur n'est pas ici : c'est la même photo de profil que sur YouTube et les réseaux (reseaux/images/photo-de-profil.png, réduite à 512).
const JOBS = { 'salem-avatar-512': { type: 'avatar', w: 512, h: 512 }, 'salem-avatar-1024': { type: 'avatar', w: 1024, h: 1024 }, 'salem-banniere-1360x480': { type: 'yeux', w: 1360, h: 480 },
  'accueil-1600x900': { type: 'accueil', w: 1600, h: 900, lang: 'en', jpg: true } };
LANGUES.forEach(l => { JOBS['banniere-' + l + '-1600x560'] = { type: 'langue', w: 1600, h: 560, lang: l, jpg: true }; });
[...TETES, ...OBJETS].forEach(n => { JOBS['emoji/' + n] = { type: 'emoji', w: 128, h: 128, nom: n }; });

(async () => {
  const out = process.argv[2], seul = process.argv[3] ? process.argv[3].split(',') : null; fs.mkdirSync(path.join(out, 'emoji'), { recursive: true });
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => console.log(m.text()));
  const F = { 'DejaVu Serif': ['Art/Fonts/DejaVuSerif-Bold.ttf', 'bold'], Titre: ['Art/Fonts/MelchisedecTitre-SemiBold.ttf', 'normal'], Cyr: ['Resources/Loc/Polices/cyrillique_gras.ttf', 'normal'], Chi: ['Resources/Loc/Polices/chinois.ttf', 'normal'] };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";font-weight:' + F[k][1] + ';src:url(' + b64(path.join(UNITY, F[k][0]), 'font/ttf') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async () => { await Promise.all(['bold 40px "DejaVu Serif"', '40px "Titre"', '40px "Cyr"', '40px "Chi"'].map((f, i) => document.fonts.load(f, ['A', 'A', 'Ч', '四'][i]))); await document.fonts.ready; });
  await p.addScriptTag({ path: path.join(DESSINS, 'cards.js') });
  const imgs = { papier: b64(path.join(DESSINS, 'outils/papier.png'), 'image/png'), logo: b64(path.join(UNITY, 'Resources/Ui/logo_titre.png'), 'image/png') };
  await p.evaluate(async ({ imgs, NOMS, PHRASES }) => {
    const im = {}; for (const k in imgs) { const i = new Image(); i.src = imgs[k]; await i.decode(); im[k] = i; }
    const K = window.inkKit, { INK, CREAM, RED, YELLOW, BLUE, GREEN, FLESH } = K, NOIR = '#0c0a10', NUIT = '#233f78', ETAIN = '#b9c0c6';
    // le nom des cartes dans la langue de la bannière
    let LANG = 'fr'; const P = CanvasRenderingContext2D.prototype, ecrit = P.fillText;
    P.fillText = function (s, x, y) {
      const n = (NOMS[LANG] || {})[String(s).replace(/\u200a/g, ' ')]; if (!n) return ecrit.apply(this, arguments);
      const t = String(s).includes('\u200a') ? n.split('').map((q, i) => i % 2 ? '\u200a' : q).join('') : n, w = this.measureText(t).width;
      this.save(); this.translate(x, y); if (w > 404) this.scale(404 / w, 404 / w); ecrit.call(this, t, 0, 0); this.restore();
    };
    // la page du Livre : ciel en dégradé, grain du papier, lignes, marge rouge (comme les images de Steam)
    function page(x, W, H, oeil) {
      const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#7fb2b4'); g.addColorStop(0.55, '#b9d3c4'); g.addColorStop(1, '#efe2bd'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      x.save(); x.globalCompositeOperation = 'multiply'; x.globalAlpha = 0.55; const ps = Math.max(W / 1920, H / 1080); x.drawImage(im.papier, 0, 0, 1920, 1080, 0, 0, 1920 * ps, 1080 * ps); x.restore();
      if (oeil) { const [cx, cy] = [oeil[0] * W, oeil[1] * H], R = Math.max(W, H); x.save(); x.globalAlpha = 0.13; x.fillStyle = '#fff6d8';
        for (let i = 0; i < 18; i++) { const a = Math.PI * 0.08 + i / 18 * Math.PI * 0.84, d = 0.035; x.beginPath(); x.moveTo(cx, cy); x.lineTo(cx + Math.cos(a - d) * R, cy + Math.sin(a - d) * R); x.lineTo(cx + Math.cos(a + d) * R, cy + Math.sin(a + d) * R); x.fill(); } x.restore(); }
      const pas = H / 17; x.save(); x.strokeStyle = 'rgba(60,90,110,0.13)'; x.lineWidth = Math.max(1, H / 500); for (let y = pas * 1.5; y < H; y += pas) { x.beginPath(); x.moveTo(0, y); x.lineTo(W, y); x.stroke(); } x.restore();
      { x.save(); x.strokeStyle = 'rgba(200,70,50,0.55)'; x.lineWidth = Math.max(2, H / 320); const mx = H * 0.07; x.beginPath(); x.moveTo(mx, 0); x.lineTo(mx, H); x.stroke(); x.restore(); }
      const v = x.createRadialGradient(W / 2, H * 0.45, Math.min(W, H) * 0.35, W / 2, H * 0.5, Math.max(W, H) * 0.75); v.addColorStop(0, 'rgba(60,35,10,0)'); v.addColorStop(1, 'rgba(60,35,10,0.28)'); x.fillStyle = v; x.fillRect(0, 0, W, H);
    }
    function nuage(x, r, cx, cy, s) { const pts = [], n = 4; for (let i = 0; i < n; i++) { const bx = cx + (i - (n - 1) / 2) * 52 * s; for (let k = 0; k <= 6; k++) { const a = Math.PI + Math.PI * k / 6; pts.push([bx + Math.cos(a) * 30 * s, cy + Math.sin(a) * 26 * s]); } } pts.push([cx + n * 26 * s + 6 * s, cy], [cx - n * 26 * s - 6 * s, cy]); K.shape(x, r, pts, CREAM, 4.2 * s); }
    // l'œil-soleil de Melchisedec ; « court » : rayons courts et traits épais, pour rester lisible en tout petit
    function oeil(x, r, cx, cy, R, court) {
      const s = R / 100, g = court ? 1.5 : 1;
      K.rays(x, r, cx, cy, 98 * s, (court ? 146 : 168) * s, (court ? 124 : 138) * s, court ? 18 : 24, YELLOW, RED, 4 * s * g);
      K.blob(x, r, cx, cy, 100 * s, 100 * s, YELLOW, 5 * s * g); K.blob(x, r, cx, cy, 82 * s, 82 * s, NUIT, 4.5 * s * g);
      if (!court) for (let i = 0; i < 7; i++) { const a = -Math.PI / 2 + (i - 3) * 0.24; K.line(x, r, [[cx + Math.cos(a) * 44 * s, cy - 10 * s + Math.sin(a) * 40 * s], [cx + Math.cos(a) * 60 * s, cy - 10 * s + Math.sin(a) * 56 * s]], 3.5 * s, INK, 1); }
      K.almond(x, r, cx, cy + (court ? 0 : 4 * s), (court ? 72 : 66) * s, (court ? 40 : 32) * s, RED, 0, 1); K.blob(x, r, cx - 9 * s, cy - 9 * s, 5.5 * s, 5.5 * s, '#fff2df', 0);
    }
    function echelle(x, r, cx, haut, bas, l0, l1, s) { const L = (t, c) => [cx + c * (l0 + (l1 - l0) * t), haut + (bas - haut) * t]; [-1, 1].forEach(c => K.line(x, r, [L(0, c), L(1, c)], 5 * s, INK, 1.5)); for (let i = 1; i < 16; i++) { const t = Math.pow(i / 16, 1.15); K.line(x, r, [L(t, -1), L(t, 1)], 3.2 * s, INK, 1); } }
    function carte(x, nom, cx, cy, h, deg) { const k = h / 800; x.save(); x.translate(cx, cy); x.rotate(deg * Math.PI / 180); x.save(); x.shadowColor = 'rgba(30,15,5,0.42)'; x.shadowBlur = 52 * k; x.shadowOffsetX = 10 * k; x.shadowOffsetY = 16 * k; x.fillStyle = CREAM; x.fillRect(-256 * k, -400 * k, 512 * k, 800 * k); x.restore(); x.scale(k, k); x.translate(-256, -400); window.drawCard(nom, x, 'idle', 0.4, 0, 0); x.restore(); }
    function halo(x, cx, cy, w, h) { x.save(); x.translate(cx, cy); x.scale(1, h / w); const g = x.createRadialGradient(0, 0, 0, 0, 0, w / 2); g.addColorStop(0, 'rgba(246,238,214,0.72)'); g.addColorStop(0.65, 'rgba(246,238,214,0.42)'); g.addColorStop(1, 'rgba(246,238,214,0)'); x.fillStyle = g; x.beginPath(); x.arc(0, 0, w / 2, 0, Math.PI * 2); x.fill(); x.restore(); }
    function logo(x, cx, cy, w) { const h = w * 480 / 2000; x.drawImage(im.logo, cx - w / 2, cy - h / 2, w, h); }
    function phrase(x, lang, n, cx, cy, taille, largeur, coul) {   // l'accroche sur deux lignes, à la même taille : n = 0 ou 1
      const L = PHRASES[lang], police = q => q + 'px ' + (lang === 'ru' ? '"Cyr", "Titre"' : lang === 'zh' ? '"Chi"' : '"Titre"'); x.save(); x.textAlign = 'center'; x.textBaseline = 'middle';
      x.font = police(taille); const w = Math.max(...L.map(t => x.measureText(t).width)); x.font = police(taille * Math.min(1, largeur / w)); x.fillStyle = coul; ecrit.call(x, L[n], cx, cy); x.restore(); }
    // quatre paires d'yeux dans le noir ; l'une est rouge (l'image du trailer que Loïc aime)
    function yeux(x, r, W, H) {
      x.fillStyle = '#100e16'; x.fillRect(0, 0, W, H); x.save(); x.globalCompositeOperation = 'screen'; x.globalAlpha = 0.05; const ps = Math.max(W / 1920, H / 1080); x.drawImage(im.papier, 0, 0, 1920, 1080, 0, 0, 1920 * ps, 1080 * ps); x.restore();
      const v = x.createRadialGradient(W / 2, H / 2, H * 0.1, W / 2, H / 2, W * 0.6); v.addColorStop(0, 'rgba(60,52,84,0.55)'); v.addColorStop(1, 'rgba(0,0,0,0)'); x.fillStyle = v; x.fillRect(0, 0, W, H);
      const s = H / 240, ye = (cx, cy, rx, iris, pup, fente) => { K.blob(x, r, cx, cy, rx * s, rx * s * (fente ? 0.62 : 1), CREAM, 0); K.blob(x, r, cx, cy, rx * 0.6 * s, rx * (fente ? 0.52 : 0.6) * s, iris, 2.4 * s); K.blob(x, r, cx, cy, rx * (fente ? 0.12 : pup) * s, rx * (fente ? 0.48 : pup) * s, NOIR, 0); };
      const C = [0.14, 0.375, 0.625, 0.86].map(q => q * W), Y = H * 0.44, deux = (cx, dx, dy, ...q) => { ye(cx - dx * s, Y - dy * s, ...q); ye(cx + dx * s, Y + dy * s, ...q); };
      deux(C[0], 20, 3, 15, YELLOW, 0.3); deux(C[1], 32, 0, 24, YELLOW, 0.26); deux(C[2], 32, 0, 30, YELLOW, 0.3); deux(C[3], 26, 3, 22, RED, 0.2, 1);
    }
    // ---------- les emojis : dessinés dans une boîte de ±50, traits épais, puis un liseré crème pour le thème sombre ----------
    const cadre = (c, k, dx, dy, fn) => { c.save(); c.scale(k, k); c.translate(dx, dy); fn(); c.restore(); };
    const oeilRond = (c, r, x, y, s, iris, pup, lw) => { K.blob(c, r, x, y, s, s, CREAM, lw); K.blob(c, r, x, y, s * 0.64, s * 0.64, iris, lw * 0.6); K.blob(c, r, x, y, s * (pup || 0.32), s * (pup || 0.32), INK, 0); };
    const E = {
      rat: (c, r) => cadre(c, 0.31, -282, -212, () => {   // la tête de la carte : museau à droite, bonnet de fou à deux pointes
        K.shape(c, r, [[176, 250], [214, 206], [286, 204], [340, 244], [410, 284], [400, 304], [330, 320], [230, 328], [184, 300]], FLESH, 13);
        K.blob(c, r, 204, 220, 38, 38, FLESH, 13); K.blob(c, r, 206, 222, 18, 18, RED, 0);
        K.shape(c, r, [[196, 222], [146, 150], [112, 134], [182, 120], [250, 196]], RED, 13); K.blob(c, r, 112, 134, 17, 17, YELLOW, 10);
        K.shape(c, r, [[236, 200], [262, 112], [322, 86], [306, 150], [306, 214]], BLUE, 13); K.blob(c, r, 324, 86, 17, 17, YELLOW, 10);
        oeilRond(c, r, 304, 254, 24, YELLOW, 0.34, 10); K.blob(c, r, 408, 292, 15, 14, INK, 0);
        K.line(c, r, [[330, 306], [362, 306], [384, 300]], 8, INK, 0.5); K.shape(c, r, [[340, 306], [347, 330], [358, 306]], CREAM, 6); }),
      toad: (c, r) => cadre(c, 0.268, -256, -282, () => {
        K.blob(c, r, 256, 340, 158, 98, GREEN, 15); K.line(c, r, [[118, 356], [190, 392], [256, 398], [322, 392], [394, 356]], 14, INK, 0.5);
        K.shape(c, r, [[192, 250], [178, 158], [222, 200], [256, 132], [290, 200], [334, 158], [320, 250]], YELLOW, 14); K.blob(c, r, 256, 222, 13, 13, RED, 8);
        oeilRond(c, r, 166, 268, 48, YELLOW, 0.34, 14); oeilRond(c, r, 346, 268, 48, YELLOW, 0.34, 14); K.blob(c, r, 236, 322, 7, 6, INK, 0); K.blob(c, r, 276, 322, 7, 6, INK, 0); }),
      owl: (c, r) => cadre(c, 0.292, -256, -214, () => {
        K.shape(c, r, [[156, 262], [136, 140], [204, 192], [256, 184], [308, 192], [376, 140], [356, 262], [342, 334], [256, 368], [170, 334]], FLESH, 14);
        K.shape(c, r, [[200, 194], [212, 146], [300, 146], [312, 194]], RED, 13); K.shape(c, r, [[218, 146], [256, 78], [294, 146]], YELLOW, 13);
        oeilRond(c, r, 206, 260, 50, YELLOW, 0.34, 13); oeilRond(c, r, 306, 260, 50, YELLOW, 0.34, 13); K.shape(c, r, [[236, 298], [256, 344], [276, 298]], YELLOW, 11); }),
      snake: (c, r) => cadre(c, 0.36, -344, -222, () => {
        const corps = [[300, 344], [268, 318], [262, 280], [290, 256], [330, 256]]; K.line(c, r, corps, 74, INK, 0); K.line(c, r, corps, 52, BLUE, 0); c.setLineDash([12, 24]); K.line(c, r, corps, 16, YELLOW, 0); c.setLineDash([]);
        K.line(c, r, [[418, 268], [446, 276], [470, 262]], 9, RED, 0.4); K.line(c, r, [[446, 276], [464, 294]], 9, RED, 0.4);
        K.shape(c, r, [[292, 236], [340, 212], [398, 224], [426, 258], [396, 292], [336, 300], [296, 284]], BLUE, 12); oeilRond(c, r, 360, 248, 24, YELLOW, 0.34, 9);
        K.shape(c, r, [[256, 208], [214, 176], [262, 156], [330, 152], [396, 164], [448, 200], [400, 218], [330, 212]], YELLOW, 11); K.shape(c, r, [[298, 160], [306, 108], [366, 112], [376, 166]], RED, 11); }),
      possessed: (c, r) => cadre(c, 0.60, -256, -374, () => {   // la capuche du possédé : un œil jaune, un œil rouge, et ce sourire
        K.shape(c, r, [[186, 448], [196, 340], [256, 294], [316, 340], [326, 448], [256, 462]], BLUE, 7); K.shape(c, r, [[256, 446], [326, 432], [326, 448], [256, 462]], RED, 4); K.blob(c, r, 256, 378, 44, 50, NOIR, 0);
        K.almond(c, r, 237, 368, 15, 10, YELLOW, 0, 0); K.almond(c, r, 277, 368, 17, 12, RED, 0, 1); K.line(c, r, [[232, 398], [256, 411], [280, 398]], 5, CREAM, 0.4); }),
      salem: (c, r) => cadre(c, 0.52, -256, -318, () => {
        K.shape(c, r, [[186, 312], [186, 224], [240, 278]], NOIR, 6); K.shape(c, r, [[326, 312], [326, 224], [272, 278]], NOIR, 6); K.shape(c, r, [[198, 284], [198, 250], [220, 276]], RED, 0); K.shape(c, r, [[314, 284], [314, 250], [292, 276]], RED, 0);
        K.blob(c, r, 256, 330, 78, 64, NOIR, 6); K.almond(c, r, 222, 322, 24, 17, YELLOW, -0.12, 1); K.almond(c, r, 290, 322, 24, 17, YELLOW, 0.12, 1); K.shape(c, r, [[248, 350], [264, 350], [256, 361]], RED, 0); K.line(c, r, [[238, 374], [256, 363], [274, 374]], 5, CREAM, 0.3); K.shape(c, r, [[246, 392], [266, 392], [270, 414], [256, 424], [242, 414]], RED, 5); }),
      the_eye: (c, r) => oeil(c, r, 0, 0, 34, true),
      angel: (c, r) => {   // la roue d'yeux du Paradis
        [-1, 1].forEach(m => [[30, -26, 48, -44], [34, -10, 54, -20], [34, 8, 52, 10]].forEach(q => K.shape(c, r, [[m * 20, q[1] * 0.4], [m * q[2], q[3]], [m * (q[2] - 4), q[3] + 14], [m * 22, q[1] * 0.4 + 14]], CREAM, 4)));
        K.blob(c, r, 0, 0, 32, 32, YELLOW, 5); K.blob(c, r, 0, 0, 21, 21, NUIT, 4); K.almond(c, r, 0, 0, 17, 11, RED, 0, 1); for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2 + 0.39; K.blob(c, r, Math.cos(a) * 26.5, Math.sin(a) * 26.5, 3, 3, NUIT, 0); }
        c.save(); c.translate(0, -42); c.scale(1, 0.34); K.blob(c, r, 0, 0, 17, 17, null, 8.5); c.restore(); c.save(); c.translate(0, -42); c.scale(1, 0.34); c.strokeStyle = YELLOW; c.lineWidth = 6; c.beginPath(); c.arc(0, 0, 17, 0, Math.PI * 2); c.stroke(); c.restore(); },
      tinfoil: (c, r) => {   // le chapeau d'aluminium : un cône froissé et son bord
        K.shape(c, r, [[-34, 20], [-20, -12], [-6, -44], [6, -46], [18, -14], [34, 20]], ETAIN, 5); K.shape(c, r, [[-6, -44], [6, -46], [18, -14], [34, 20], [10, 20], [4, -8]], '#8d979f', 0); K.shape(c, r, [[-46, 26], [-34, 12], [34, 12], [46, 26], [30, 36], [-30, 36]], '#d5dadd', 5);
        [[[-20, 10], [-8, -16]], [[-4, 8], [4, -26]], [[14, 8], [10, -10]], [[-30, 24], [-10, 22]], [[4, 28], [26, 22]]].forEach(l => K.line(c, r, l, 2.6, INK, 0.4)); },
      guilty: (c, r) => { K.grp(c, 0, 0, -0.08, 0, 0, 1, 1, () => { K.shape(c, r, [[-34, -44], [34, -44], [34, 44], [-34, 44]], CREAM, 5); K.line(c, r, [[-19, -20], [19, 20]], 13, RED, 0.6); K.line(c, r, [[19, -20], [-19, 20]], 13, RED, 0.6); }); },
      innocent: (c, r) => { K.grp(c, 0, 0, 0.08, 0, 0, 1, 1, () => { K.shape(c, r, [[-34, -44], [34, -44], [34, 44], [-34, 44]], CREAM, 5); K.line(c, r, [[-20, 2], [-6, 19], [21, -20]], 13, GREEN, 0.5); }); },
      coin: (c, r) => { K.blob(c, r, 0, 0, 43, 43, YELLOW, 6); K.blob(c, r, 0, 0, 33, 33, null, 3); K.almond(c, r, 0, 0, 24, 15, YELLOW, 0, 1); },
      ladder: (c, r) => { K.grp(c, 0, 0, 0.2, 0, 0, 1, 1, () => { const L = (pts, w) => { K.line(c, r, pts, w + 6, INK, 0.3); K.line(c, r, pts, w, YELLOW, 0.3); }; for (let i = 0; i < 5; i++) L([[-15, -32 + i * 17], [15, -32 + i * 17]], 5); L([[-16, -46], [-20, 46]], 7); L([[16, -46], [20, 46]], 7); }); },
      drink_me: (c, r) => {   // la fiole « Bois-moi »
        K.shape(c, r, [[-9, -30], [9, -30], [10, -14], [30, 8], [32, 34], [22, 46], [-22, 46], [-32, 34], [-30, 8], [-10, -14]], '#dfe9e2', 5); K.shape(c, r, [[-29, 16], [29, 16], [30, 33], [21, 43], [-21, 43], [-30, 33]], RED, 0); K.shape(c, r, [[-10, -46], [10, -46], [9, -28], [-9, -28]], '#c9a66b', 5); K.almond(c, r, 0, 27, 15, 9.5, YELLOW, 0, 1); },
      dagger: (c, r) => { K.grp(c, 0, 0, 0.62, 0, 0, 1, 1, () => { K.shape(c, r, [[-9, -4], [9, -4], [7, 34], [0, 50], [-7, 34]], CREAM, 5); K.shape(c, r, [[1, 0], [8, 0], [6, 33], [1, 44]], RED, 0); K.shape(c, r, [[-24, -13], [24, -13], [24, -3], [-24, -3]], YELLOW, 5); K.shape(c, r, [[-6, -40], [6, -40], [6, -13], [-6, -13]], BLUE, 5); K.blob(c, r, 0, -44, 8, 8, YELLOW, 4); }); },
      card: (c, r) => { K.grp(c, 0, 0, 0.12, 0, 0, 1, 1, () => { K.shape(c, r, [[-30, -46], [30, -46], [30, 46], [-30, 46]], CREAM, 5); K.shape(c, r, [[-22, -38], [22, -38], [22, 38], [-22, 38]], RED, 3); K.almond(c, r, 0, 0, 18, 12, YELLOW, 0, 1); [[-1, -1], [1, 1]].forEach(q => K.line(c, r, [[q[0] * 12, q[1] * 28], [q[0] * -12, q[1] * 28]], 3, CREAM, 0.2)); }); },
    };
    function vignette(nom, taille) {   // l'image finale : le dessin recentré, à la bonne taille, avec son liseré crème
      const S = 8, D = 160 * S, c = document.createElement('canvas'); c.width = c.height = D; const x = c.getContext('2d', { willReadFrequently: true }); x.translate(D / 2, D / 2); x.scale(S, S); E[nom](x, K.rnd(3300 + nom.length * 17));
      const d = x.getImageData(0, 0, D, D).data; let a = D, b = 0, e = D, f = 0; for (let j = 0; j < D; j += 2) for (let i = 0; i < D; i += 2) if (d[(j * D + i) * 4 + 3] > 20) { if (i < a) a = i; if (i > b) b = i; if (j < e) e = j; if (j > f) f = j; }
      const T = taille * 4, bord = T * 0.034, dispo = T - 2 * bord - 4, k = Math.min(dispo / (b - a), dispo / (f - e)), o = document.createElement('canvas'); o.width = o.height = T; const y = o.getContext('2d'); y.imageSmoothingQuality = 'high';
      const m = document.createElement('canvas'); m.width = m.height = T; const z = m.getContext('2d'); z.imageSmoothingQuality = 'high'; z.drawImage(c, a, e, b - a, f - e, (T - (b - a) * k) / 2, (T - (f - e) * k) / 2, (b - a) * k, (f - e) * k);
      for (let i = 0; i < 40; i++) y.drawImage(m, Math.cos(i / 40 * Math.PI * 2) * bord, Math.sin(i / 40 * Math.PI * 2) * bord); y.globalCompositeOperation = 'source-in'; y.fillStyle = '#f6eed6'; y.fillRect(0, 0, T, T); y.globalCompositeOperation = 'source-over'; y.drawImage(m, 0, 0);
      const q = document.createElement('canvas'); q.width = q.height = taille; const w = q.getContext('2d'); w.imageSmoothingQuality = 'high'; w.drawImage(o, 0, 0, taille, taille); return q;
    }
    window.autocollant = function (nom, f) {   // la carte sans son nom, coins arrondis, au centre d'un carré transparent de 320
      const k = 1.6, c = document.createElement('canvas'); c.width = 512 * k; c.height = 800 * k; const x = c.getContext('2d'); x.fillText = () => {}; x.beginPath(); x.roundRect(0, 0, c.width, c.height, 54); x.clip(); x.fillStyle = CREAM; x.fillRect(0, 0, c.width, c.height); x.scale(k, k); window.drawCard(nom, x, 'idle', f / 12, 0, f);
      const o = document.createElement('canvas'); o.width = o.height = 320; const y = o.getContext('2d'); y.imageSmoothingQuality = 'high'; y.drawImage(c, (320 - 312 * 0.64) / 2, 4, 312 * 0.64, 312); return o.toDataURL('image/png');
    };
    window.compose = function (J) {
      LANG = J.lang || 'fr'; K.steady(true); if (J.type === 'emoji') { const q = vignette(J.nom, J.w); K.steady(false); return q.toDataURL('image/png'); }
      const S = J.type === 'accueil' || J.type === 'langue' ? 1.5 : 2, W = J.w * S, H = J.h * S, c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d'), r = K.rnd(4242), u = H / 1080 * 1.7; x.imageSmoothingQuality = 'high';
      if (J.type === 'avatar') { const k = W / 236; x.save(); x.scale(k, k); x.translate(-138, -206); window.drawCard('colporteur', x, 'idle', 0.4, 0, 0); x.restore(); }
      else if (J.type === 'yeux') yeux(x, r, W, H);
      else if (J.type === 'accueil') {   // la même composition que la capsule principale de Steam
        page(x, W, H, [0.5, 0.17]); [[0.3, 0.2, 0.8], [0.72, 0.27, 0.65]].forEach(q => nuage(x, r, q[0] * W, q[1] * H, q[2] * u));
        [['roue', 0.1, 0.3, 0.44, -12], ['gabriel', 0.9, 0.3, 0.44, 12]].forEach(q => carte(x, q[0], q[1] * W, q[2] * H, q[3] * H, q[4]));
        echelle(x, r, W / 2, H * 0.3, H * 1.03, H * 0.025, H * 0.075, u); oeil(x, r, W / 2, H * 0.175, H * 0.15);
        [['rat', 0.23, 0.79, 0.42, -8], ['crapaud', 0.41, 0.8, 0.42, -3], ['hibou', 0.59, 0.8, 0.42, 3], ['serpent', 0.77, 0.79, 0.42, 8]].forEach(q => carte(x, q[0], q[1] * W, q[2] * H, q[3] * H, q[4]));
        halo(x, W / 2, H * 0.44, W * 0.7, H * 0.36); logo(x, W / 2, H * 0.44, W * 0.62);
      } else if (J.type === 'langue') {
        const cx = W * 0.785; page(x, W, H, [0.785, 0.2]); [[0.61, 0.13, 0.8], [0.945, 0.3, 0.7]].forEach(q => nuage(x, r, q[0] * W, q[1] * H, q[2] * u));
        echelle(x, r, cx, H * 0.3, H * 1.03, H * 0.022, H * 0.07, u * 0.9); oeil(x, r, cx, H * 0.185, H * 0.125);
        [['rat', 0.092, 0.5, 0.68, -5], ['crapaud', 0.228, 0.52, 0.68, -1.5], ['hibou', 0.365, 0.52, 0.68, 1.5], ['serpent', 0.501, 0.5, 0.68, 5]].forEach(q => carte(x, q[0], q[1] * W, q[2] * H, q[3] * H, q[4]));
        halo(x, cx, H * 0.64, W * 0.5, H * 0.72); halo(x, cx, H * 0.78, W * 0.44, H * 0.34); logo(x, cx, H * 0.5, W * 0.395); phrase(x, J.lang, 0, cx, H * 0.715, H * 0.094, W * 0.385, INK); phrase(x, J.lang, 1, cx, H * 0.845, H * 0.094, W * 0.385, '#b3341f');
      }
      K.steady(false); const o = document.createElement('canvas'); o.width = J.w; o.height = J.h; const y = o.getContext('2d'); y.imageSmoothingQuality = 'high'; y.drawImage(c, 0, 0, J.w, J.h); return J.jpg ? o.toDataURL('image/jpeg', 0.93) : o.toDataURL('image/png');
    };
  }, { imgs, NOMS: Object.fromEntries(LANGUES.slice(1).map(l => [l, noms(l)])), PHRASES });
  for (const k in JOBS) { if (seul && !seul.some(s => k === s || k.startsWith(s + '-') || k.startsWith(s + '/'))) continue; const d = await p.evaluate(J => window.compose(J), JOBS[k]), f = path.join(out, k + (JOBS[k].jpg ? '.jpg' : '.png')); fs.writeFileSync(f, Buffer.from(d.split(',')[1], 'base64')); console.log(path.basename(f), Math.round(fs.statSync(f).size / 1024) + ' Ko'); }
  // les autocollants : la carte au repos, douze images en une seconde, assemblées en PNG animé par ffmpeg (80 couleurs, moins de 200 Ko)
  if (!seul || seul.includes('autocollants')) for (const [carte, nom] of [['rat', 'rat'], ['crapaud', 'toad'], ['hibou', 'owl'], ['serpent', 'snake'], ['colporteur', 'salem']]) {
    const tmp = fs.mkdtempSync(path.join(require('os').tmpdir(), 'colle-')); fs.mkdirSync(path.join(out, 'autocollants'), { recursive: true });
    for (let f = 0; f < 12; f++) { const d = await p.evaluate(([n, f]) => window.autocollant(n, f), [carte, f]); fs.writeFileSync(path.join(tmp, String(f).padStart(2, '0') + '.png'), Buffer.from(d.split(',')[1], 'base64')); }
    require('child_process').execFileSync('ffmpeg', ['-v', 'error', '-y', '-framerate', '12', '-i', path.join(tmp, '%02d.png'), '-vf', 'split[a][b];[a]palettegen=max_colors=80:reserve_transparent=1[p];[b][p]paletteuse=dither=none:alpha_threshold=128', '-c:v', 'apng', '-pix_fmt', 'pal8', '-plays', '0', '-f', 'apng', path.join(out, 'autocollants', nom + '.png')]);
    fs.rmSync(tmp, { recursive: true }); console.log('autocollants/' + nom + '.png');
  }
  await b.close();
})();
