// Images de la page Steam (21 décembre) : capsules, bibliothèque, icônes, dans la DA du Livre.
// Tout est dessiné ici avec les cartes de cards.js (tarot en aplats) sur la page du Livre (ciel en dégradé, papier, marge rouge),
// l'échelle qui monte vers l'œil de Melchisedec, et le logo imprimé du jeu (Resources/Ui/logo_titre.png).
// Règles de Steam : sur les capsules, rien d'autre que le titre ; le héros de bibliothèque, aucun texte ; le logo de bibliothèque sur fond transparent.
//   node steam.js <dossier de sortie>          LANGUE=en (es, it, de, ru, zh) : le nom des cartes dans cette langue, pris dans les mots peints du jeu
//                                              (Docs/outils/langue/peints/mots.txt de ce dépôt, ou d'un autre : DEPOT=/chemin)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = (f, mime) => 'data:' + mime + ';base64,' + fs.readFileSync(f).toString('base64');
const ONLY = process.argv[3] ? process.argv[3].split(',') : null;
const LANG = process.env.LANGUE || 'fr';
// { 'L E   R A T': 'T H E   R A T', … } : cards.js écrit les noms avec une espace entre les lettres
function noms() {
  const f = path.join(process.env.DEPOT || path.resolve(HERE, '../..'), 'Docs/outils/langue/peints/mots.txt'), k = ['fr', 'en', 'es', 'it', 'de', 'ru', 'zh'].indexOf(LANG), o = {};
  for (const c of fs.readFileSync(f, 'utf8').split('\n').filter(l => l && l[0] !== '#').map(l => l.split('\t')))
    if (c[0].length > 2 && !c[0].includes('|') && c[k] && c[k] !== '=') o[c[0].split('').join(' ')] = c[k].replace(/\^[\d.]+$/, '').split('').join(' ');
  return o;
}

// Chaque image : taille finale, sur-échantillonnage, et la composition.
// cards : [nom, x, y, hauteur, rotation en degrés] (x, y = centre de la carte, en fraction de la largeur / hauteur)
const JOBS = {
  capsule_entete_920x430: { w: 920, h: 430, logo: [0.39, 0.19, 0.68], eye: [0.865, 0.27, 0.2], ladder: true, string: 3, clouds: [[0.62, 0.42, 0.55], [0.6, 0.93, 0.5]],
    cards: [['rat', 0.12, 0.7, 0.56, -8], ['crapaud', 0.3, 0.73, 0.56, -3], ['hibou', 0.48, 0.73, 0.56, 3], ['serpent', 0.66, 0.7, 0.56, 8]] },
  capsule_petite_462x174: { w: 462, h: 174, logo: [0.5, 0.5, 0.96], eye: null, ladder: false, cards: [], faint: true },
  capsule_principale_1232x706: { w: 1232, h: 706, logo: [0.5, 0.43, 0.6], eye: [0.5, 0.17, 0.155], ladder: true, string: 2, clouds: [[0.3, 0.2, 0.8], [0.72, 0.27, 0.65]],
    angels: [['roue', 0.1, 0.3, 0.44, -12], ['gabriel', 0.9, 0.3, 0.44, 12]],
    cards: [['rat', 0.23, 0.79, 0.42, -8], ['crapaud', 0.41, 0.8, 0.42, -3], ['hibou', 0.59, 0.8, 0.42, 3], ['serpent', 0.77, 0.79, 0.42, 8]] },
  capsule_verticale_748x896: { w: 748, h: 896, logo: [0.5, 0.1, 0.9], eye: [0.5, 0.36, 0.135], ladder: true, string: 3, clouds: [[0.17, 0.3, 0.7], [0.84, 0.42, 0.6]],
    cards: [['rat', 0.2, 0.66, 0.28, -8], ['crapaud', 0.8, 0.66, 0.28, 8], ['hibou', 0.31, 0.87, 0.28, -4], ['serpent', 0.69, 0.87, 0.28, 4]] },
  bibliotheque_capsule_600x900: { w: 600, h: 900, logo: [0.5, 0.1, 0.92], eye: [0.5, 0.36, 0.15], ladder: true, string: 0, clouds: [[0.18, 0.28, 0.6], [0.83, 0.44, 0.5]],
    cards: [['rat', 0.22, 0.66, 0.27, -8], ['crapaud', 0.78, 0.66, 0.27, 8], ['hibou', 0.32, 0.87, 0.27, -4], ['serpent', 0.68, 0.87, 0.27, 4]] },
  bibliotheque_entete_920x430: 'capsule_entete_920x430',
  bibliotheque_heros_3840x1240: { w: 3840, h: 1240, s: 1, logo: null, sansTexte: true, eye: [0.5, 0.12, 0.17], ladder: true, string: 1, clouds: [[0.36, 0.2, 1.6], [0.64, 0.42, 1.3]],
    angels: [['roue', 0.14, 0.36, 0.5, -10], ['seraphin', 0.27, 0.3, 0.44, -4], ['cherubin', 0.73, 0.3, 0.44, 4], ['gabriel', 0.86, 0.36, 0.5, 10]],
    cards: [['rat', 0.38, 0.6, 0.44, -6], ['crapaud', 0.46, 0.62, 0.44, -2], ['hibou', 0.54, 0.62, 0.44, 2], ['serpent', 0.62, 0.6, 0.44, 6]] },
  fond_de_page_1438x810: { w: 1438, h: 810, logo: null, eye: [0.5, 0.06, 0.2], ladder: true, quiet: true, cards: [] },
  // pour la bande-annonce : une page nue (cartons) et l'image de fin
  bande_carton_1920x1080: { w: 1920, h: 1080, s: 1, logo: null, eye: null, ladder: false, clouds: [[0.2, 0.18, 1.1], [0.82, 0.8, 0.9]], cards: [] },
  bande_fin_1920x1080: { w: 1920, h: 1080, s: 1, logo: [0.5, 0.45, 0.56], eye: [0.5, 0.16, 0.13], ladder: true, string: 0, clouds: [[0.3, 0.2, 1.1], [0.72, 0.28, 0.9]],
    angels: [['roue', 0.1, 0.32, 0.42, -12], ['gabriel', 0.9, 0.32, 0.42, 12]],
    cards: [['rat', 0.26, 0.86, 0.36, -8], ['crapaud', 0.42, 0.88, 0.36, -3], ['hibou', 0.58, 0.88, 0.36, 3], ['serpent', 0.74, 0.86, 0.36, 8]] },
  icone_communaute_184x184: { w: 184, h: 184, s: 4, icon: true },
  icone_client_256: { w: 256, h: 256, s: 4, icon: true },
  // photo de profil des réseaux et du Discord : l'œil plus serré, pour se lire dans un rond de 40 px
  photo_de_profil_1024: { w: 1024, h: 1024, s: 2, icon: 0.354 },
};

(async () => {
  const out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => console.log(m.text()));
  const F = { 'DejaVu Serif': 'DejaVuSerif-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";font-weight:bold;src:url(' + b64(path.join(UNITY, 'Art/Fonts', F[k]), 'font/ttf') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  await p.evaluate(async () => { await document.fonts.load('bold 40px "DejaVu Serif"'); await document.fonts.ready; });
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  if (LANG !== 'fr') await p.evaluate(noms => {
    const P = CanvasRenderingContext2D.prototype, ecrit = P.fillText;
    P.fillText = function (s, x, y) {
      const n = noms[String(s).replace(/\u200a/g, ' ')]; if (!n) return ecrit.apply(this, arguments);
      const t = s.includes('\u200a') ? n.split('').map((q, i) => i % 2 ? '\u200a' : q).join('') : n;   // les héros : des espaces fines
      const w = this.measureText(t).width; this.save(); this.translate(x, y); if (w > 404) this.scale(404 / w, 404 / w); ecrit.call(this, t, 0, 0); this.restore();
    };
  }, noms());
  const imgs = { papier: b64(path.join(HERE, 'outils/papier.png'), 'image/png'), logo: b64(path.join(UNITY, 'Resources/Ui/logo_titre.png'), 'image/png') };
  await p.evaluate(async imgs => {
    const im = {}; for (const k in imgs) { const i = new Image(); i.src = imgs[k]; await i.decode(); im[k] = i; } window.IM = im;
    const K = window.inkKit, INK = K.INK, CREAM = K.CREAM, RED = K.RED, YELLOW = K.YELLOW, BLUE = K.BLUE;
    let J_ICON = false; const SKY0 = '#7fb2b4', SKY1 = '#b9d3c4', SAND = '#efe2bd';
    // la page du Livre : ciel en dégradé, papier, lignes, marge rouge
    function page(x, W, H, opt) {
      const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, SKY0); g.addColorStop(0.55, SKY1); g.addColorStop(1, SAND);
      x.fillStyle = g; x.fillRect(0, 0, W, H);
      // le grain du papier, en mosaïque à l'échelle 1920 (ne jamais lire hors de papier.png)
      x.save(); x.globalCompositeOperation = 'multiply'; x.globalAlpha = 0.55; const ps = Math.max(W / 1920, H / 1080);
      for (let yy = 0; yy < H; yy += 1080 * ps) for (let xx = 0; xx < W; xx += 1920 * ps) x.drawImage(im.papier, 0, 0, 1920, 1080, xx, yy, 1920 * ps, 1080 * ps);
      x.restore();
      // rayons de lumière très doux derrière l'œil
      if (opt.eye) { const [ex, ey, er] = opt.eye; const cx = ex * W, cy = ey * H, R = Math.max(W, H);
        x.save(); x.globalAlpha = 0.13; x.fillStyle = '#fff6d8';
        for (let i = 0; i < 18; i++) { const a = Math.PI * 0.08 + i / 18 * Math.PI * 0.84, d = 0.035; x.beginPath(); x.moveTo(cx, cy); x.lineTo(cx + Math.cos(a - d) * R, cy + Math.sin(a - d) * R); x.lineTo(cx + Math.cos(a + d) * R, cy + Math.sin(a + d) * R); x.fill(); }
        x.restore(); }
      // lignes du cahier
      const u = H / 1080 * 1.0, step = Math.max(14, 38 * Math.min(W / 1920 * 1.6, H / 1080 * 1.6));
      x.save(); x.strokeStyle = 'rgba(60,90,110,0.13)'; x.lineWidth = Math.max(1, 1.4 * u * 1.5);
      for (let y = step * 1.5; y < H; y += step) { x.beginPath(); x.moveTo(0, y); x.lineTo(W, y); x.stroke(); }
      x.restore();
      // la marge rouge
      if (!opt.icon) { x.save(); x.strokeStyle = 'rgba(200,70,50,0.55)'; x.lineWidth = Math.max(1.5, 2.2 * Math.min(W / 1920, H / 1080) * 1.6); const mx = Math.min(W, H) * 0.06; x.beginPath(); x.moveTo(mx, 0); x.lineTo(mx, H); x.stroke(); x.restore(); }
      // vignette chaude
      const v = x.createRadialGradient(W / 2, H * 0.45, Math.min(W, H) * 0.35, W / 2, H * 0.5, Math.max(W, H) * 0.75);
      v.addColorStop(0, 'rgba(60,35,10,0)'); v.addColorStop(1, 'rgba(60,35,10,0.28)'); x.fillStyle = v; x.fillRect(0, 0, W, H);
    }
    // nuages au trait
    function cloud(x, r, cx, cy, s) {
      const pts = [], n = 4; for (let i = 0; i < n; i++) { const bx = cx + (i - (n - 1) / 2) * 52 * s; for (let k = 0; k <= 6; k++) { const a = Math.PI + Math.PI * k / 6; pts.push([bx + Math.cos(a) * 30 * s, cy + Math.sin(a) * 26 * s]); } }
      pts.push([cx + n * 26 * s + 6 * s, cy]); pts.push([cx - n * 26 * s - 6 * s, cy]);
      K.shape(x, r, pts, CREAM, 4.2 * s);
    }
    // l'œil de Melchisedec : soleil d'or et de rouge, anneau bleu, amande crème, iris rouge fendu
    function eye(x, r, cx, cy, R) {
      const s = R / 100;
      K.rays(x, r, cx, cy, 98 * s, J_ICON ? 158 * s : 168 * s, J_ICON ? 132 * s : 138 * s, 24, YELLOW, RED, 4 * s);
      K.blob(x, r, cx, cy, 100 * s, 100 * s, YELLOW, 5 * s);
      K.blob(x, r, cx, cy, 82 * s, 82 * s, '#233f78', 4.5 * s);
      for (let i = 0; i < 7; i++) { const a = -Math.PI / 2 + (i - 3) * 0.24; K.line(x, r, [[cx + Math.cos(a) * 44 * s, cy - 10 * s + Math.sin(a) * 40 * s], [cx + Math.cos(a) * 60 * s, cy - 10 * s + Math.sin(a) * 56 * s]], 3.5 * s, INK, 1); }
      K.almond(x, r, cx, cy + 4 * s, 66 * s, 32 * s, RED, 0, 1);
      K.blob(x, r, cx - 9 * s, cy - 7 * s, 5 * s, 5 * s, '#fff2df', 0);
    }
    // l'échelle, de l'œil jusqu'au sol, en perspective
    function ladder(x, r, cx, top, bot, w0, w1, s) {
      const L = (t, side) => [cx + side * (w0 + (w1 - w0) * t), top + (bot - top) * t];
      K.line(x, r, [L(0, -1), L(1, -1)], 5 * s, INK, 1.5); K.line(x, r, [L(0, 1), L(1, 1)], 5 * s, INK, 1.5);
      for (let i = 1; i < 22; i++) { const t = Math.pow(i / 22, 1.15); K.line(x, r, [L(t, -1), L(t, 1)], 3.2 * s, INK, 1); }
    }
    // une carte de tarot, avec son ombre portée
    function card(x, name, cx, cy, hgt, rotDeg, sc) {
      const k = hgt / 800;
      x.save(); x.translate(cx, cy); x.rotate(rotDeg * Math.PI / 180);
      x.save(); x.shadowColor = 'rgba(30,15,5,0.42)'; x.shadowBlur = 26 * k * 2; x.shadowOffsetX = 10 * k; x.shadowOffsetY = 16 * k;
      x.fillStyle = CREAM; x.fillRect(-256 * k, -400 * k, 512 * k, 800 * k); x.restore();
      x.scale(k, k); x.translate(-256, -400);
      if (SANS_TEXTE) x.fillText = () => {};
      window.drawCard(name, x, 'idle', 0.4, 0, 0); delete x.fillText; x.restore();
    }
    // le fil rouge du tableau d'enquête : de l'œil à la carte du suspect, épinglé
    function redString(x, r, ax, ay, bx, by, s) {
      const mx = (ax + bx) / 2, my = (ay + by) / 2 + Math.abs(bx - ax) * 0.08;
      x.save(); x.strokeStyle = '#b8321f'; x.lineWidth = 3.2 * s; x.lineCap = 'round'; x.beginPath(); x.moveTo(ax, ay); x.quadraticCurveTo(mx, my, bx, by); x.stroke(); x.restore();
      K.blob(x, r, bx, by, 9 * s, 9 * s, RED, 2.5 * s); K.blob(x, r, bx - 2.5 * s, by - 2.5 * s, 2.5 * s, 2.5 * s, '#f3c9b8', 0);
    }
    let SANS_TEXTE = false;   // le héros de la bibliothèque Steam ne doit contenir aucun texte, même pas le nom des cartes
    window.compose = function (J) { J_ICON = !!J.icon; SANS_TEXTE = !!J.sansTexte;
      const S = J.s || 2, W = J.w * S, H = J.h * S;
      const c = document.createElement('canvas'); c.width = W; c.height = H; const x = c.getContext('2d');
      const r = K.rnd(4242); K.steady(true);
      page(x, W, H, J);
      const u = Math.min(W / 1920, H / 1080) * 1.6;   // épaisseur du trait proportionnée à l'image
      if (J.icon) {
        eye(x, r, W / 2, H / 2, W * (J.icon === true ? 0.29 : J.icon));
      } else {
        (J.clouds || (J.faint ? [] : [[0.16, 0.33, 0.9], [0.86, 0.42, 0.75]])).forEach(q => cloud(x, r, q[0] * W, q[1] * H, q[2] * u));
        if (J.angels) J.angels.forEach(a => { x.save(); x.globalAlpha = 0.92; card(x, a[0], a[1] * W, a[2] * H, a[3] * H, a[4]); x.restore(); });
        if (J.ladder && J.eye) ladder(x, r, J.eye[0] * W, J.eye[1] * H + J.eye[2] * Math.min(W, H) * 0.9, H * 1.02, Math.min(W, H) * 0.025, Math.min(W, H) * 0.075, u);
        if (J.eye) eye(x, r, J.eye[0] * W, J.eye[1] * H, J.eye[2] * Math.min(W, H));
        const cs = J.cards || [];
        cs.forEach(cd => card(x, cd[0], cd[1] * W, cd[2] * H, cd[3] * H, cd[4]));
        if (J.string && cs[J.string - 1] && J.eye) { const cd = cs[J.string - 1]; const ch = cd[3] * H;
          redString(x, r, J.eye[0] * W, J.eye[1] * H + J.eye[2] * Math.min(W, H) * 0.3, cd[1] * W + ch * 0.2, cd[2] * H - ch * 0.47, u); }
        if (J.logo) {
          const [lx, ly, lw] = J.logo, w = lw * W, h = w * 480 / 2000;
          // un halo de papier sous le logo pour qu'il se lise sur le ciel
          x.save(); x.translate(lx * W, ly * H); x.scale(1, h * 0.75 / (w * 0.55)); const g = x.createRadialGradient(0, 0, 0, 0, 0, w * 0.55);
          g.addColorStop(0, 'rgba(246,238,214,0.62)'); g.addColorStop(0.65, 'rgba(246,238,214,0.35)'); g.addColorStop(1, 'rgba(246,238,214,0)');
          x.fillStyle = g; x.beginPath(); x.arc(0, 0, w * 0.55, 0, Math.PI * 2); x.fill(); x.restore();
          x.drawImage(im.logo, lx * W - w / 2, ly * H - h / 2, w, h);
        }
      }
      K.steady(false);
      // réduction à la taille finale (bonne qualité)
      const o = document.createElement('canvas'); o.width = J.w; o.height = J.h; const y = o.getContext('2d'); y.imageSmoothingQuality = 'high'; y.drawImage(c, 0, 0, J.w, J.h);
      return o.toDataURL('image/png');
    };
    window.logoTransparent = function () {
      const c = document.createElement('canvas'); c.width = 1280; c.height = 1280 * 480 / 2000; const x = c.getContext('2d'); x.imageSmoothingQuality = 'high';
      x.drawImage(im.logo, 0, 0, c.width, c.height); return c.toDataURL('image/png');
    };
  }, imgs);
  for (const k in JOBS) {
    if (ONLY && !ONLY.includes(k)) continue;
    const J = typeof JOBS[k] === 'string' ? JOBS[JOBS[k]] : JOBS[k];
    const d = await p.evaluate(J => window.compose(J), J);
    fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(d.split(',')[1], 'base64')); console.log(k);
  }
  if (!ONLY || ONLY.includes('logo')) { const d = await p.evaluate(() => window.logoTransparent()); fs.writeFileSync(path.join(out, 'bibliotheque_logo_1280.png'), Buffer.from(d.split(',')[1], 'base64')); console.log('logo'); }
  await b.close();
})();
