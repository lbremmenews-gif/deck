// Les noms écrits dans les films (« LE RAT » au bas des cartes, « À VENDRE » sur l'affiche…) : où ils sont, image par image, pour que le jeu
// les réécrive dans la langue choisie (UI/FilmLabels.cs). Les films, eux, restent les mêmes pour tout le monde.
//   node noms.js                       tout refaire : les relevés, puis les mots
//   node noms.js fusion fin            seulement ces familles (fusion, fin, defaite, revelation, coup_d_etat, intro)
//   node noms.js mots                  seulement les mots, après un changement dans Docs/outils/langue/peints/mots.txt
// PARTS=4 devant : le nombre de relevés faits à la fois (un seul sinon). Compter un quart d'heure pour tout avec quatre, une heure sinon.
// Écrit dans Unity/Assets/_Project/Resources/Films : noms_<famille>.bytes (les places), noms.txt (les mots) et noms_<langue>.png (leur dessin).
//
// Comment : la même image est dessinée deux fois, une fois avec une barre pleine à la place de chaque mot, une fois sans rien. La différence dit,
// carreau par carreau, ce qui passe devant le mot. Une famille n'a qu'un relevé : les places ne dépendent pas des héros, seulement de leur rôle
// (P le possédé, A0 à A2 ses alliés dans l'ordre SEQ de victoire.js, S0 à S3 les quatre places de l'intro). Mais chaque animal a sa silhouette :
// quand un héros passe devant un mot, on refait l'image avec chacun de ceux qui peuvent tenir ce rôle, seul en scène, et chaque masque dit dans
// quels films il sert. À refaire quand un film bouge autrement.
const { chromium } = require('playwright'); const fs = require('fs'), os = require('os'), path = require('path'), zlib = require('zlib'), crypto = require('crypto'), { spawn } = require('child_process');
const HERE = __dirname, VFX = path.resolve(HERE, '..'), ROOT = path.resolve(HERE, '../../..'), PEINTS = path.join(ROOT, 'Docs/outils/langue/peints'), OUT = path.join(ROOT, 'Unity/Assets/_Project/Resources/Films');
const FPS = 24, COLS = 32, ROWS = 3, NX = 3, NY = 2, SMALL = 8, LANGS = ['en', 'es', 'it', 'de', 'ru', 'zh'], ROLES = ['P', 'A0', 'A1', 'A2', 'S0', 'S1', 'S2', 'S3'];   // SMALL : sous huit pixels, un nom ne se lit pas
const HEROES = { snake: 'SERPENT', toad: 'CRAPAUD', rat: 'RAT', owl: 'HIBOU', fish: 'POISSON', dog: 'CHIEN' };   // dans l'ordre où le nom d'un film les cite
const BASE = { party: 'snake,toad,rat,owl', poss: 'rat' }, WHO = { 'LE RAT': 'P', 'LE HIBOU': 'A0', 'LE SERPENT': 'A1', 'LE CRAPAUD': 'A2' };
const FAMILIES = {   // famille du jeu : [film de l'atelier, options, rôle de chaque héros]
  fusion: ['fusion', BASE, WHO], fin: ['victoire', BASE, WHO], defaite: ['defaite', BASE, WHO], revelation: ['revelation', BASE, WHO], coup_d_etat: ['coup_d_etat', { poss: 'rat' }, WHO],
  intro: ['intro', { party: BASE.party }, { 'LE SERPENT': 'S0', 'LE CRAPAUD': 'S1', 'LE RAT': 'S2', 'LE HIBOU': 'S3' }],
};
// les mots des films, et leur case dans l'image des mots (1024 × 512). Un nom de carte a 404 points de large, et s'écrit une lettre sur deux (« gap »,
// entre les lettres : cards.js et fusion.js n'ont pas la même espace) ; « lines » : les deux rangées vides, au-dessus et au-dessous des lettres, d'où
// le jeu tire le fond qui les recouvre (l'accent de NAPOLÉON touche presque le cadre : tout vient du dessous)
const CARDS = ['LE RAT', 'LE CRAPAUD', 'LE HIBOU', 'LE SERPENT', 'LE POISSON', 'LE CHIEN'], ANGELS = ['GABRIEL', 'LE SERAPHIN', 'LE CHERUBIN', 'LA ROUE', 'LE CHORISTE', 'LE CLAIRON', 'NAPOLÉON'];
const CELLS = CARDS.concat(ANGELS).map((s, i) => ({ s, x: i % 2 * 416, y: (i >> 1) * 56, w: 416, h: 56, k: 1, room: 404, gap: i < CARDS.length ? '\u200a' : ' ', font: 'bold 40px Georgia, "DejaVu Serif", serif', lines: s === 'NAPOLÉON' ? [18, 18] : [-27, 18] })).concat([
  { s: 'PRÉSIDENT À VIE', x: 416, y: 336, w: 480, h: 56, k: 2, font: 'bold 20px "DejaVu Serif", serif', lines: [-17.5, 12] },
  { s: 'À VENDRE', x: 0, y: 392, w: 400, h: 120, k: 1.25, font: 'bold 64px "MelTitre", "DejaVu Serif", serif', lines: [-47, 28] },
  { s: 'VENDU', x: 416, y: 392, w: 400, h: 120, k: 1.25, font: 'bold 64px "MelTitre", "DejaVu Serif", serif', lines: [-33, 27] }]);
const cell = {}; CELLS.forEach((c, i) => { cell[c.s] = c; c.i = i; c.raw = c.gap ? c.s.split('').join(c.gap) : c.s; });

// ---------------------------------------------------------------- les films d'une famille, et qui y tient chaque rôle
/// Tous ses films, dans l'ordre de leur bit (pack) : la fin de leur nom dans le jeu, leurs options dans l'atelier.
function films(family) {
  const all = Object.keys(HEROES), low = h => HEROES[h].toLowerCase(), out = []; if (family === 'coup_d_etat') return all.map(h => ({ name: low(h), opt: { poss: h } }));
  for (let m = 0; m < 64; m++) {
    const p = all.filter((_, i) => m >> i & 1); if (p.length !== 4) continue; const k = p.map(low).join('-'), party = p.join(',');
    if (family === 'intro') out.push({ name: k, opt: { party } }); else for (const h of p) out.push({ name: k + '_' + low(h), opt: { party, poss: h } });
  }
  return out;
}
/// Dans la page : la distribution de chaque film, comme l'atelier la fait. « late » : le rôle se place autrement à la fin, quand c'est le troisième
/// allié qui emportera la Taupe (allyAt de victoire.js, après 14,6 s).
const casting = ([family, opts]) => opts.map(o => {
  if (family === 'coup_d_etat') return { P: o.poss }; if (family === 'intro') return Object.fromEntries(CN.I.seats(CN.I.partyOf(o)).map((h, i) => ['S' + i, h]));
  const c = CN.Vi.castOf(o); return { P: c.poss, A0: c.allies[0], A1: c.allies[1], A2: c.allies[2], late: family === 'fin' && c.ci === 2 };
});
const LATE = Math.floor((14.6 + 2.7) * FPS);
/// Les doublures : pour chaque rôle, chaque héros qui peut le tenir, un film où il le tient, et les bits de tous ces films.
function understudies(F, who) {
  const M = new Map(), add = (k, r, i, from, to) => { let v = M.get(k); if (!v) M.set(k, v = { role: r, hero: who[i][r], opt: F[i].opt, bits: new Set(), from, to }); v.bits.add(i); };
  F.forEach((_, i) => { for (const r in who[i]) if (r !== 'late') { const k = r + who[i][r], two = who.some(w => w.late) && (r === 'A0' || r === 'A2'); add(k, r, i, 0, two ? LATE : 1e9); if (two) add(k + who[i].late, r, i, LATE, 1e9); } });
  return [...M.values()];
}

// ---------------------------------------------------------------- dans la page : suivre chaque mot, de toile en toile
function hook(bars) {   // bars : la barre de chaque mot (largeur, au-dessus, au-dessous) ; rien : pas de mots
  const P = CanvasRenderingContext2D.prototype, words = new WeakMap(), fill = P.fillText, stroke = P.strokeText, draw = P.drawImage, clear = P.clearRect;
  const mul = (A, B) => [A[0] * B[0] + A[2] * B[1], A[1] * B[0] + A[3] * B[1], A[0] * B[2] + A[2] * B[3], A[1] * B[2] + A[3] * B[3], A[0] * B[4] + A[2] * B[5] + A[4], A[1] * B[4] + A[3] * B[5] + A[5]];
  const at = c => { const m = c.getTransform(); return [m.a, m.b, m.c, m.d, m.e, m.f]; };
  // « L E   R A T », avec des espaces fines ou des vraies : le mot sans son écartement
  const plain = s => { s = s.replace(/[\u2009\u200a]/g, ''); return /^\S( +\S)+$/.test(s) ? s.split(/ {2,}/).map(w => w.replace(/ /g, '')).join(' ') : s.replace(/ +/g, ' '); };
  const isWord = s => /[A-Za-zÀ-ÿ]{3}/.test(s.replace(/ /g, '')) && !/^[IVXL ]+$/.test(s);
  P.fillText = function (s, x, y) {
    const n = plain(String(s)); if (!isWord(n)) return fill.apply(this, arguments);
    const w = this.measureText(s).width, z = parseFloat(/([\d.]+)px/.exec(this.font)[1]), cx = this.textAlign === 'center' ? x : /right|end/.test(this.textAlign) ? x - w / 2 : x + w / 2;
    let l = words.get(this.canvas); if (!l) words.set(this.canvas, l = []);
    l.push({ s: n, m: mul(at(this), [1, 0, 0, 1, cx, y]), w, z, a: this.globalAlpha });
    if (bars && bars[n]) { const [r, up, down] = bars[n]; this.fillRect(cx - r / 2, y - up, r, up + down); }
  };
  P.strokeText = function (s) { if (!isWord(plain(String(s)))) stroke.apply(this, arguments); };
  P.drawImage = function (im, ...q) {
    const l = im instanceof HTMLCanvasElement ? words.get(im) : null;
    if (l && l.length && im !== this.canvas) {
      let sx = 0, sy = 0, sw = im.width, sh = im.height, dx, dy, dw, dh;
      if (q.length >= 8) [sx, sy, sw, sh, dx, dy, dw, dh] = q; else { [dx, dy, dw, dh] = q; if (dw === undefined) { dw = im.width; dh = im.height; } }
      const M = mul(at(this), [dw / sw, 0, 0, dh / sh, dx - sx * dw / sw, dy - sy * dh / sh]); let n = words.get(this.canvas); if (!n) words.set(this.canvas, n = []);
      for (const e of l) if (e.m[4] >= sx && e.m[5] >= sy && e.m[4] <= sx + sw && e.m[5] <= sy + sh) n.push({ ...e, m: mul(M, e.m), a: e.a * this.globalAlpha, cut: e.cut || q.length >= 8 && sw < e.w * Math.hypot(e.m[0], e.m[1]) * 0.9 });
    }
    return draw.call(this, im, ...q);
  };
  P.clearRect = function (x, y, w, h) { if (Math.abs(this.getTransform().a) * w >= this.canvas.width * 0.99) words.delete(this.canvas); return clear.call(this, x, y, w, h); };
  for (const k of ['width', 'height']) { const d = Object.getOwnPropertyDescriptor(HTMLCanvasElement.prototype, k); Object.defineProperty(HTMLCanvasElement.prototype, k, { get: d.get, set(v) { words.delete(this); d.set.call(this, v); } }); }
  const pixels = () => window._cv.getContext('2d').getImageData(0, 0, 1920, 1080).data;
  // les héros : « only » dit lequel se dessine (null : aucun) ; on note où ils sont tous
  let only = null, seen = null;
  const watch = () => ['draw', 'hat'].forEach(k => {
    const M = window.CN.M, real = M[k]; M[k] = function (n, ...a) {
      if (k === 'draw') { const p = a[0], u = p.u || 1, m = mul(at(window.CN.G.ctx), [1, 0, 0, 1, p.x, p.y - 70 * u]); seen.push({ n, x: m[4], y: m[5], r: 210 * u * Math.hypot(m[0], m[1]) }); }
      if (only === n) return real.apply(this, arguments);
    };
  });
  window.__draw = (f, t, o, hero) => { if (!seen) watch(); const c = window._cv; only = hero || null; seen = []; words.delete(c); window.renderAt(f, t, o); return { words: words.get(c) || [], heroes: seen }; };
  // les couleurs de l'image en des points donnés, trois octets par point
  window.__probe = pts => { const d = pixels(); let s = ''; for (let i = 0; i < pts.length; i += 2) { const x = pts[i], y = pts[i + 1], k = (y * 1920 + x) * 4; s += x < 0 || y < 0 || x > 1919 || y > 1079 ? '\0\0\0' : String.fromCharCode(d[k], d[k + 1], d[k + 2]); } return btoa(s); };
  // les bandes noires du cinéma : ce qui reste du film entre elles
  window.__between = () => { const d = pixels(), dark = y => [3, 400, 960, 1500, 1916].every(x => { const k = (y * 1920 + x) * 4; return d[k] < 60 && d[k + 1] < 60 && d[k + 2] < 72; }); let a = 0, b = 1080; while (a < 400 && dark(a)) a++; while (b > 680 && dark(b - 1)) b--; return a < 12 && b > 1068 || a >= 400 || b <= 680 ? [0, 1080] : [a, b]; };
}
/// La page de rendu.js, avec nos crochets posés avant le premier trait.
async function open(bars) {
  const src = fs.readFileSync(path.join(HERE, 'rendu.js'), 'utf8'), a = src.indexOf('const FILES'), z = src.indexOf('const save =');
  const spy = { launch: async o => { const b = await chromium.launch(o), fresh = b.newPage.bind(b); b.newPage = async q => { const p = await fresh(q), set = p.setContent.bind(p); p.setContent = async (h, y) => { await set(h, y); await p.evaluate(hook, bars); }; return p; }; return b; } };
  return new Function('chromium', 'fs', 'path', 'HERE', 'VFX', src.slice(a, z) + '\nreturn open;')(spy, fs, path, HERE, VFX)();
}
const call = (P, fn, ...a) => P.p.evaluate(([fn, a]) => window[fn](...a), [fn, a]);

// ---------------------------------------------------------------- les mots : leur dessin dans chaque langue, et la place des lettres françaises
/// mots.txt : le mot français et ses six traductions (« = » le garde), puis la place qu'il a.
function table() {
  const T = {}; for (const l of fs.readFileSync(path.join(PEINTS, 'mots.txt'), 'utf8').split('\n')) {
    if (!l || l[0] === '#') continue; const c = l.split('\t'), k = c[0].split('|').pop(); if (c.length < 7 || !cell[k]) continue;
    T[k] = { to: c.slice(1, 7).map(x => x === '=' ? k : x.replace(/\^[\d.]+$/, '')), place: parseFloat(c[7]) || 1 };
  }
  for (const c of CELLS) if (!T[c.s]) throw new Error('mots.txt n’a pas de ligne pour ' + c.s); return T;
}
async function blank() {
  const b = await chromium.launch(), p = await b.newPage(); await p.setContent('<html><body></body></html>');
  await p.evaluate(async f => { const t = new FontFace('MelTitre', 'url(data:font/ttf;base64,' + f + ')'); await t.load(); document.fonts.add(t); await document.fonts.load('bold 40px "DejaVu Serif"'); }, fs.readFileSync(path.join(ROOT, 'Unity/Assets/_Project/Art/Fonts/MelchisedecTitre-SemiBold.ttf')).toString('base64'));
  return { b, p };
}
/// Une image des mots en blanc ; traduire.js, chargé devant, les met dans la langue demandée (LANGUE=ru).
async function drawWords(file, lang) {
  const T = table(), P = await blank(), k = LANGS.indexOf(lang);
  const alpha = Buffer.from(await P.p.evaluate(cells => {
    const c = document.createElement('canvas'); c.width = 1024; c.height = 512; const x = c.getContext('2d'); x.fillStyle = '#fff'; x.textAlign = 'center'; x.textBaseline = 'middle';
    for (const e of cells) { x.save(); x.beginPath(); x.rect(e.x, e.y, e.w, e.h); x.clip(); x.translate(e.x + e.w / 2, e.y + e.h / 2); x.scale(e.k, e.k); x.font = e.font; x.fillText(e.raw, 0, 0); x.restore(); }
    const d = x.getImageData(0, 0, 1024, 512).data; let s = ''; for (let i = 3; i < d.length; i += 4) s += String.fromCharCode(d[i]); return btoa(s);
  }, CELLS.filter(c => T[c.s].to[k] !== c.s).map(c => lang === 'zh' && !c.gap ? { ...c, font: c.font.replace('bold ', '') } : c)), 'base64');   // en gras, les signes chinois se bouchent
  await P.b.close(); const raw = Buffer.alloc(512 * (1 + 1024 * 4), 255); for (let y = 0; y < 512; y++) { raw[y * 4097] = 0; for (let x = 0; x < 1024; x++) raw[y * 4097 + 4 + x * 4] = alpha[y * 1024 + x]; }
  const crc = b => { let c, r = -1; for (const v of b) { c = (r ^ v) & 255; for (let i = 0; i < 8; i++) c = c & 1 ? c >>> 1 ^ 0xedb88320 : c >>> 1; r = r >>> 8 ^ c; } return (r ^ -1) >>> 0; };
  const part = (n, d) => { const h = Buffer.alloc(4), t = Buffer.concat([Buffer.from(n), d]), e = Buffer.alloc(4); h.writeUInt32BE(d.length); e.writeUInt32BE(crc(t)); return Buffer.concat([h, t, e]); }, head = Buffer.from([0, 0, 4, 0, 0, 0, 2, 0, 8, 6, 0, 0, 0]);
  fs.writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), part('IHDR', head), part('IDAT', zlib.deflateSync(raw, { level: 9 })), part('IEND', Buffer.alloc(0))]));
}
/// Les lettres françaises, autour du centre du mot (demi-largeur, au-dessus, au-dessous) : ce que le jeu doit recouvrir.
async function measure() {
  const P = await blank(), r = await P.p.evaluate(cells => { const x = document.createElement('canvas').getContext('2d'); x.textAlign = 'center'; x.textBaseline = 'middle'; return cells.map(e => {
    let z = parseFloat(/([\d.]+)px/.exec(e.font)[1]); x.font = e.font; while (e.room && x.measureText(e.raw).width > e.room && z > 18) { z -= 2; x.font = e.font.replace(/[\d.]+px/, z + 'px'); }   // comme cards.js
    const m = x.measureText(e.raw); return [m.width / 2, m.actualBoundingBoxAscent, m.actualBoundingBoxDescent].map(v => Math.round(v * 10) / 10); }); }, CELLS);
  await P.b.close(); return r;
}

const bar = (c, T, M) => c.room || Math.round(M[c.i][0] * 2 * T[c.s].place);   // la place d'un mot : toute la largeur qu'il pourrait prendre

// ---------------------------------------------------------------- le relevé d'un bout de film
/// Un mot sur une image : son encre, et, s'il n'est pas entièrement dégagé, son masque. Le masque a COLS colonnes : ce qu'on voit de chaque carreau du
/// mot (ROWS rangées, de 0 caché à 3 dégagé), puis si le fond est bien là, au-dessus et au-dessous (cell.lines). Rien si le mot ne se lit pas.
/// « ref » : le même mot sans aucun héros ; on ne rend alors que le masque, ou rien s'il n'a pas changé.
function look(k0, pts, pa, pb, top, bottom, half, ref) {
  const per = ROWS * NY + 4, at = (c, r) => k0 + c * per + r, rgb = (b, k) => [b[k * 3], b[k * 3 + 1], b[k * 3 + 2]], wide = k => pts[k * 2] >= 0 && pts[k * 2] < 1920, high = k => (top === 0 ? pts[k * 2 + 1] >= 0 : pts[k * 2 + 1] > top + 5) && (bottom === 1080 ? pts[k * 2 + 1] < 1080 : pts[k * 2 + 1] < bottom - 6);   // le bord des bandes noires ondule
  const cells = [], over = (c, r, f) => { for (let x = 0; x < NX; x++) for (let y = 0; y < NY; y++) f(at(c * NX + x, r * NY + y)); }, each = f => { for (let c = 0; c < COLS; c++) for (let r = 0; r < ROWS; r++) f(c, r, c * ROWS + r); };
  each((c, r, i) => { let d = 0, n = 0; over(c, r, k => { if (wide(k) && high(k)) { n++; const a = rgb(pa, k), b = rgb(pb, k); d += Math.abs(a[0] - b[0]) + Math.abs(a[1] - b[1]) + Math.abs(a[2] - b[2]); } }); cells[i] = n ? d / n : -1; });
  const best = ref ? ref.best : [...cells].sort((a, b) => b - a)[3]; if (best < 40) return null;   // caché, ou effacé dans un fondu
  const see = cells.map(d => d < 0 ? 1 : d / best), ink = [[], [], []], paper = Array.from({ length: COLS }, () => []); let off = 0, n = 0;
  if (!ref) each((c, r, i) => { if (cells[i] >= 0 && see[i] > 0.9) over(c, r, k => { if (wide(k) && high(k)) { rgb(pa, k).forEach((v, q) => ink[q].push(v)); paper[c].push(rgb(pb, k)); } }); });
  const mid = l => l.sort((a, b) => a - b)[l.length >> 1], near = ref ? ref.near : paper.map((_, c) => { for (let d = 3; d < COLS * 2; d *= 2) { const l = paper.slice(Math.max(0, c - d), c + d + 1).flat(); if (l.length > 5) return [0, 1, 2].map(q => mid(l.map(v => v[q]))); } return null; });
  const clean = [0, 1].map(j => Array.from({ length: COLS }, (_, c) => { const p = near[c]; for (let x = 0; x < NX * 2; x++) { const k = at(c * NX + (x >> 1), ROWS * NY + j * 2 + (x & 1)); if (!wide(k)) return -1; if (!high(k) || !p || rgb(pb, k).some((v, q) => Math.abs(v - p[q]) > 26)) return 0; } return 1; }));
  const q = see.map(v => v > 0.85 ? 3 : v > 0.55 ? 2 : v > 0.2 ? 1 : 0), all = [q, clean.map(l => l.map(v => v > 0 ? 1 : 0))]; if (ref) return String(all) === String(ref.all) ? null : all;
  // l'écart entre le vrai fond et celui que le jeu mettra à sa place (FilmLabels.Cover)
  const from = c => { for (let d = 0; d < COLS; d++) for (const x of [c - d, c + d]) for (const j of [0, 1]) if (x >= 0 && x < COLS && clean[j][x] > 0) return [x, j]; return null; };
  each((c, r, i) => { const f = from(c); if (!f || Math.abs((c + 0.5) / COLS - 0.5) > half || cells[i] < 0 || see[i] <= 0.9) return; over(c, r, k => { if (!wide(k) || !high(k)) return; const s = rgb(pb, at(f[0] * NX, ROWS * NY + f[1] * 2)), b = rgb(pb, k); off += Math.abs(s[0] - b[0]) + Math.abs(s[1] - b[1]) + Math.abs(s[2] - b[2]); n += 3; }); });
  const whole = q.every(v => v === 3) && clean.every(l => l.every(v => v));   // hors de l'image (-1), rien ne se voit : ce n'est pas un défaut
  return { ink: ink.map(mid), masks: whole ? [] : [['*', all]], off: n ? off / n : -1, best, near, all };
}
async function survey(family, part, parts) {
  const [film, opt] = FAMILIES[family], T = table(), M = await measure(), bars = {}, off = {}, odd = [], frames = []; for (const c of CELLS) bars[c.s] = [bar(c, T, M), M[c.i][1], M[c.i][2]];
  const [A, B] = await Promise.all([open(bars), open(null)]), n = await A.p.evaluate(f => Math.round(window.FILMS[f].dur * 24), film);
  const F = films(family), who = await A.p.evaluate(casting, [family, F.map(f => f.opt)]), cast = who[F.findIndex(f => Object.keys(opt).every(k => f.opt[k] === opt[k]))], actors = understudies(F, who);
  for (let i = part; i < n; i += parts) {
    const S = await call(A, '__draw', film, i / FPS, opt), W = S.words.filter(e => cell[e.s] && !e.cut && e.a > 0.02 && e.z * Math.hypot(e.m[2], e.m[3]) >= SMALL && e.m[4] > -160 && e.m[4] < 2080 && e.m[5] > -40 && e.m[5] < 1120); if (!W.length) continue;
    await call(B, '__draw', film, i / FPS, opt); const [top, bottom] = await call(B, '__between'), pts = [], put = (m, u, v) => pts.push(Math.round(m[0] * u + m[2] * v + m[4] - 0.5), Math.round(m[1] * u + m[3] * v + m[5] - 0.5));
    for (const e of W) {
      const [room, up, down] = bars[e.s]; if (Math.abs(e.w / 2 - M[cell[e.s].i][0]) > 2) throw new Error(e.s + ' : ' + e.w + ' de large dans le film ' + film + ', ' + M[cell[e.s].i][0] * 2 + ' dans CELLS');
      for (let c = 0; c < COLS * NX; c++) { const u = ((c + 0.5) / (COLS * NX) - 0.5) * room; for (let r = 0; r < ROWS * NY; r++) put(e.m, u, -up + (up + down) * (r + 0.5) / (ROWS * NY)); for (const v of cell[e.s].lines) for (const d of [-0.25, 0.25]) put(e.m, u + d * room / (COLS * NX), v); }   // le fond, deux fois plus serré : un fil s'y verrait
    }
    const probe = async () => (await Promise.all([call(A, '__probe', pts), call(B, '__probe', pts)])).map(s => Buffer.from(s, 'base64')), [pa, pb] = await probe(), list = [], per = ROWS * NY + 4;
    W.forEach((e, j) => {
      const k0 = j * COLS * NX * per, w = look(k0, pts, pa, pb, top, bottom, M[cell[e.s].i][0] / bars[e.s][0]); if (!w) return;
      const same = list.findIndex(o => o.e.s === e.s && Math.hypot(o.e.m[4] - e.m[4], o.e.m[5] - e.m[5]) < 3); if (same >= 0) list.splice(same, 1);   // la même carte dessinée deux fois
      list.push({ e, k0, ...w }); if (w.off >= 0) { const g = off[e.s] = off[e.s] || [0, 0]; g[0] += w.off; g[1]++; if (w.off > 15) odd.push([Math.round(w.off), e.s, i]); }
    });
    if (!list.length) continue;
    // les héros assez près d'un mot pour passer devant : chacune de leurs doublures, seule en scène
    const reach = (h, { e }) => { const x = e.m[0] * bars[e.s][0] / 2, y = e.m[1] * bars[e.s][0] / 2, dx = h.x - e.m[4], dy = h.y - e.m[5], k = Math.max(-1, Math.min(1, (dx * x + dy * y) / (x * x + y * y || 1))); return Math.hypot(dx - k * x, dy - k * y) < h.r; };
    const close = new Set(S.heroes.filter(h => list.some(w => reach(h, w))).map(h => h.n));
    for (const v of actors) if (close.has(cast[v.role]) && i >= v.from && i < v.to) {
      await Promise.all([A, B].map(P => call(P, '__draw', film, i / FPS, v.opt, v.hero))); const [qa, qb] = await probe();
      for (const w of list) { const m = look(w.k0, pts, qa, qb, top, bottom, 0, w); if (!m) continue; const twin = w.masks.find(o => o[0] !== '*' && String(o[1]) === String(m)); if (twin) twin[0] = [...new Set([...twin[0], ...v.bits])]; else w.masks.push([[...v.bits], m]); }
    }
    frames.push([i, top, bottom, list.map(w => [w.e.s, w.e.m.map(v => Math.round(v * 1e4) / 1e4), w.ink, w.masks])]);
  }
  await A.b.close(); await B.b.close(); return { n, off, odd, frames };
}

// ---------------------------------------------------------------- les fichiers du jeu
/// noms_<famille>.bytes : version (2), nombre de films (1), et par film la fin de son nom (sa longueur sur 1 octet, puis ses lettres) ; nombre
/// d'images (2 octets), puis par image : son numéro, le haut et le bas du film entre les bandes noires (2 octets chacun), le nombre de mots (1),
/// et par mot : la case de noms.txt, ou 100 + le rôle (1), le centre en huitièmes de point et les deux axes en 4096es (6 × 2 octets), l'encre (3),
/// le nombre de masques (1), puis les masques : les films où il sert, à 1 bit (8 octets), les carreaux, colonne par colonne, à 2 bits (24), le fond
/// du dessus et celui du dessous, à 1 bit par colonne (4 et 4). Dans un film, un carreau est aussi caché que le dit le pire de ses masques.
function pack(family, frames) {
  const who = FAMILIES[family][2], out = [], short = v => { const b = Buffer.alloc(2); b.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(v)))); out.push(b); };
  const bits = (l, n) => { const b = Buffer.alloc(Math.ceil(l.length * n / 8)); l.forEach((v, i) => { b[i * n >> 3] |= v << (i * n & 7); }); out.push(b); };
  const F = films(family); out.push(Buffer.from([2, F.length])); for (const f of F) out.push(Buffer.from([f.name.length]), Buffer.from(f.name)); short(frames.length);
  for (const [i, top, bottom, list] of frames) {
    short(i); short(top); short(bottom); out.push(Buffer.from([list.length]));
    for (const [s, m, ink, masks] of list) {
      out.push(Buffer.from([who[s] ? 100 + ROLES.indexOf(who[s]) : cell[s].i])); short(m[4] * 8); short(m[5] * 8); for (let q = 0; q < 4; q++) short(m[q] * 4096); out.push(Buffer.from([...ink, masks.length]));
      for (const [where, mask] of masks) { bits(Array.from({ length: 64 }, (_, i) => where === '*' || where.includes(i) ? 1 : 0), 1); bits(mask[0], 2); bits(mask[1][0], 1); bits(mask[1][1], 1); }
    }
  }
  return Buffer.concat(out);
}
/// Le .meta d'un fichier neuf (celui d'un fichier déjà là ne change jamais : c'est son nom pour Unity).
function meta(file) {
  if (fs.existsSync(file + '.meta')) return; const id = crypto.createHash('md5').update('Resources/Films/' + path.basename(file)).digest('hex');
  if (/\.png$/.test(file)) fs.writeFileSync(file + '.meta', fs.readFileSync(path.join(OUT, '../Peints/en_a.png.meta'), 'utf8').replace(/guid: \w+/, 'guid: ' + id).replace('enableMipMap: 0', 'enableMipMap: 1').replace('alphaIsTransparency: 0', 'alphaIsTransparency: 1').replace('textureCompression: 2', 'textureCompression: 1'));
  else fs.writeFileSync(file + '.meta', 'fileFormatVersion: 2\nguid: ' + id + '\n' + (file === OUT ? 'folderAsset: yes\nDefaultImporter:' : 'TextScriptImporter:') + '\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');
}
const run = (args, env) => new Promise((ok, no) => spawn(process.execPath, args, { stdio: 'inherit', env: { ...process.env, ...env } }).on('exit', c => c ? no(new Error('échec : ' + args.slice(-5).join(' '))) : ok()));
const save = (name, data) => { const f = path.join(OUT, name); fs.writeFileSync(f, data); meta(f); };

async function main(what) {
  fs.mkdirSync(OUT, { recursive: true }); meta(OUT); const only = what.filter(w => w !== 'mots'), parts = +(process.env.PARTS || 1), tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'noms-'));
  for (const f of only.length ? only : what.length ? [] : Object.keys(FAMILIES)) {
    const files = Array.from({ length: parts }, (_, p) => path.join(tmp, f + '_' + p + '.json')), t = Date.now();
    await Promise.all(files.map((o, p) => run([__filename, '--bout', f, String(p), String(parts), o]))); const R = files.map(o => JSON.parse(fs.readFileSync(o, 'utf8'))), frames = R.flatMap(r => r.frames).sort((a, b) => a[0] - b[0]), data = pack(f, frames), off = {};
    for (const r of R) for (const s in r.off) { const g = off[s] = off[s] || [0, 0]; g[0] += r.off[s][0]; g[1] += r.off[s][1]; } save('noms_' + f + '.bytes', data);
    console.log(f + ' : ' + frames.length + ' images sur ' + R[0].n + ' portent un nom, ' + Math.round(data.length / 1024) + ' Ko, ' + Math.round((Date.now() - t) / 1000) + ' s. Écart du fond qui recouvre les lettres, sur 255 : ' + Object.keys(off).map(s => s + ' ' + (off[s][0] / off[s][1]).toFixed(1)).join(', '));
    const odd = R.flatMap(r => r.odd).sort((a, b) => b[0] - a[0]); if (odd.length) console.log('  à regarder (' + odd.length + ') : ' + odd.slice(0, 12).map(o => o[1] + ' image ' + o[2] + ' (' + o[0] + ')').join(', '));
  }
  if (only.length) return; const T = table(), M = await measure();
  save('noms.txt', '# Écrit par Docs/maquette-vfx/cinematiques/noms.js. Le mot des films et ses traductions ; sa case dans noms_<langue>.png (x, y, largeur, hauteur,\n'
    + '# points par unité) ; la largeur observée, puis les lettres françaises à recouvrir (demi-largeur, au-dessus, au-dessous) ; les deux rangées d\'où vient le fond.\n'
    + ['# fr', ...LANGS, 'case', 'lettres', 'fond'].join('\t') + '\n'
    + CELLS.map(c => [c.s, ...T[c.s].to, [c.x, c.y, c.w, c.h, c.k].join(' '), [bar(c, T, M), ...M[c.i]].join(' '), c.lines.join(' ')].join('\t')).join('\n') + '\n');
  for (const l of LANGS) { const f = path.join(tmp, 'noms_' + l + '.png'); await run(['-r', path.join(PEINTS, 'traduire.js'), __filename, '--dessin', f, l], { LANGUE: l }); save('noms_' + l + '.png', fs.readFileSync(f)); }
  console.log('mots : ' + CELLS.length + ', dans ' + LANGS.length + ' langues'); fs.rmSync(tmp, { recursive: true });
}
(async () => {
  const [mode, ...a] = process.argv.slice(2);
  if (mode === '--dessin') await drawWords(...a);
  else if (mode === '--bout') fs.writeFileSync(a[3], JSON.stringify(await survey(a[0], +a[1], +a[2])));
  else await main(process.argv.slice(2));
})().catch(e => { console.log('ERR', e); process.exit(1); });
