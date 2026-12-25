// Les mots peints dans les dessins du jeu, dans une autre langue. À charger devant n'importe quel outil de dessin de Docs/maquette-vfx,
// qui ne change pas et ne sait rien des langues :
//   LANGUE=en node -r <ce fichier> scenes.js <dossier Resources> - pigeons
// Chaque mot que l'outil peint (fillText, strokeText) est remplacé par sa traduction, lue dans mots.txt, au même endroit. Plus long que la
// place qu'il a (colonne « place »), il rapetisse. Un mot absent de mots.txt reste en français. VUS=<fichier.json> range tous les mots vus :
// c'est la liste de ce qu'il faut traduire. LANGUE=vide n'écrit aucun mot : refaire.py trouve ainsi où ils sont.
const fs = require('fs'), path = require('path'), Module = require('module');
const LANGUE = process.env.LANGUE || '', VUS = process.env.VUS || '', LOC = path.resolve(__dirname, '../../../../Unity/Assets/_Project/Resources/Loc');
const CODES = ['en', 'es', 'it', 'de', 'ru', 'zh'];

const mots = {}, k = CODES.indexOf(LANGUE);
for (const l of fs.readFileSync(path.join(__dirname, 'mots.txt'), 'utf8').split('\n')) {
  if (!l || l[0] === '#') continue;
  const c = l.split('\t'), t = c[k + 1], q = /\^([\d.]+)$/.exec(t || '');      // « 蜕皮^0.8 » : ce mot-là, un peu plus petit
  mots[c[0]] = { t: k < 0 || t === undefined || t === '=' ? null : q ? t.slice(0, q.index) : t, taille: q ? parseFloat(q[1]) : 1, place: parseFloat(c[7]) || 1 };
}
// le chinois n'est dans aucune police des dessins ; le russe manque à celles du Moyen Âge
const POLICES = LANGUE === 'zh' ? { Mots: 'chinois.ttf' } : LANGUE === 'ru' ? { Mots: 'cyrillique_gras.ttf' } : {};
const polices = Object.keys(POLICES).map(n => [n, fs.readFileSync(path.join(LOC, 'Polices', POLICES[n])).toString('base64')]);

function poser({ mots, langue }) {
  if (window.__peints) return; window.__peints = 1; window.__vus = window.__vus || {};
  const P = CanvasRenderingContext2D.prototype, fill = P.fillText, stroke = P.strokeText, mesure = P.measureText, dernier = new WeakMap(), ETIQUETTE = 404, HAUT = 24, GRAND = langue === 'zh' ? 1.2 : 1;   // le chinois est court : il grandit un peu, là où le mot français tenait
  const ou = () => { const m = /maquette-vfx\/((?:scenes\/)?(?!cards\.js|scenekit|lieux\.js|ui\.js|peinture)[\w-]+\.js)/.exec(new Error().stack || ''); return m ? m[1] : ''; };
  // « L E   R A T » : le nom écrit au bas d'une carte, une lettre sur deux
  const nom = s => { if (s.length < 5 || s.length % 2 === 0 || !/[ \u2009\u200a]/.test(s[1])) return null; let n = s[0]; for (let i = 1; i < s.length; i += 2) { if (s[i] !== s[1]) return null; n += s[i + 1]; } return n; };
  const chercher = s => {
    const n = nom(s), m = n || s, o = n ? 'cartes' : ou(), e = mots[o + '|' + m] || mots[m];
    if (!e && (!/[A-Za-zÀ-ÿœŒ]{2}/.test(m) || /^[IVXLC]+$/.test(m))) return null;   // un chiffre romain est le même partout
    window.__vus[o + '|' + m] = (window.__vus[o + '|' + m] || 0) + 1;
    return { t: e ? e.t : null, taille: e ? e.taille : 1, place: e ? e.place : 1, nom: !!n };
  };
  const police = c => { if (langue !== 'zh' && langue !== 'ru') return; const f = c.font; if (f.indexOf('Mots') < 0) { const i = f.lastIndexOf('px '); c.font = f.slice(0, i + 3) + (langue === 'zh' ? '"Mots", ' + f.slice(i + 3) : f.slice(i + 3) + ', "Mots"'); } };
  P.measureText = function (s) {
    const e = chercher(String(s)); if (!e || e.t === null || langue === 'vide') return mesure.call(this, s);
    if (e.nom) return { width: 0 };      // l'outil garde sa grande taille : c'est « peindre » qui serre le nom
    const avant = this.font; dernier.set(this, s + avant); police(this); const m = mesure.call(this, e.t); this.font = avant; return m;
  };
  const peindre = vrai => function (s, x, y, max) {
    const e = chercher(String(s)); if (e && langue === 'vide') return;
    if (!e || e.t === null) return max === undefined ? vrai.call(this, s, x, y) : vrai.call(this, s, x, y, max);
    const avant = this.font, tient = dernier.get(this) === s + avant; let t = e.t, z = 1;
    if (e.nom) {
      // un nom long serre d'abord ses lettres, puis rapetisse
      police(this); for (const b of [String(s)[1], '\u2009', '\u200a', '']) { t = e.t.split('').join(b); z = Math.min(langue === 'zh' ? 1.1 : 1, ETIQUETTE / mesure.call(this, t).width); if (z >= (b === '\u200a' ? 0.7 : 0.8)) break; }
    } else {
      // l'outil a déjà mesuré ce mot pour le faire tenir (« max » de scenekit.js) : rien à faire
      const large = mesure.call(this, String(s)).width; police(this); const w = mesure.call(this, t).width;
      if (!tient) z = Math.min(GRAND, (e.place < 1 ? large * e.place : Math.max(large * e.place * 1.02, large + 4)) / w); else if (large > w) z = Math.min(GRAND, large / w);
      z *= e.taille;
    }
    let bas = 0; if (e.nom) { const m = mesure.call(this, t); bas = Math.max(0, z * m.actualBoundingBoxAscent - HAUT); bas = Math.min(bas, HAUT - 2 - z * m.actualBoundingBoxDescent); }   // un accent ou un signe chinois ne sort pas de l'étiquette
    this.save(); this.translate(x, y + bas); this.scale(z, z); vrai.call(this, t, 0, 0);
    // un trait autour du chinois, de la même encre : sinon ses signes fins pâlissent à côté des lettres grasses
    if (langue === 'zh' && vrai === fill && !e.nom) { this.strokeStyle = this.fillStyle; this.lineJoin = 'round'; this.lineWidth = 0.03 * parseFloat(/([\d.]+)px/.exec(this.font)[1]); stroke.call(this, t, 0, 0); }
    this.restore(); this.font = avant;
  };
  P.fillText = peindre(fill); P.strokeText = peindre(stroke);
}

// un outil lancé pour une langue n'écrit jamais dans le jeu ; les cartes qu'il y lit (CARTES=<dossier>) sont celles de cette langue
const JEU = path.resolve(__dirname, '../../../../Unity/Assets') + path.sep, ecrit = fs.writeFileSync, lit = fs.readFileSync;
if (LANGUE) {
  fs.writeFileSync = function (f, ...q) { if (typeof f === 'string' && path.resolve(f).startsWith(JEU)) return; return ecrit.call(this, f, ...q); };
  fs.readFileSync = function (f, ...q) { if (process.env.CARTES && typeof f === 'string' && /Placeholders[\\/]carte_\w+\.png$/.test(f)) { const g = path.join(process.env.CARTES, path.basename(f)); if (fs.existsSync(g)) f = g; } return lit.call(this, f, ...q); };
}

const pages = [];
async function habiller(p) {
  if (!LANGUE) return;
  await p.evaluate(poser, { mots, langue: LANGUE });
  if (polices.length) await p.evaluate(async l => { for (const [n, b] of l) { const f = new FontFace(n, 'url(data:font/ttf;base64,' + b + ')'); await f.load(); document.fonts.add(f); } }, polices);
}
const charge = Module._load;
Module._load = function (nom) {
  const m = charge.apply(this, arguments);
  if (nom !== 'playwright' || m.__peints) return m;
  m.__peints = 1; const lance = m.chromium.launch.bind(m.chromium);
  m.chromium.launch = async o => {
    const b = await lance(o), neuve = b.newPage.bind(b), ferme = b.close.bind(b);
    b.newPage = async q => {
      const p = await neuve(q), contenu = p.setContent.bind(p); pages.push(p); await habiller(p);
      p.setContent = async (h, z) => { await contenu(h, z); await habiller(p); };
      return p;
    };
    b.close = async () => {
      if (VUS) { const v = {}; for (const p of pages) { try { Object.assign(v, await p.evaluate(() => window.__vus || {})); } catch (e) {} } const old = fs.existsSync(VUS) ? JSON.parse(fs.readFileSync(VUS, 'utf8')) : {}; fs.writeFileSync(VUS, JSON.stringify(Object.assign(old, v), null, 1)); }
      return ferme();
    };
    return b;
  };
  return m;
};
