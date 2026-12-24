// L'Enlèvement (CombatScreen.Abduction.cs) : la campagne la nuit, puis la même éclairée par la soucoupe. 24 décembre : la scène se jouait sur un écran noir et vide.
//   node enlevement.js <Assets/_Project/Resources | -> [maquette.png]
//   Decors/enlevement_nuit.jpg, Decors/enlevement_rayon.jpg (le même cadre : les vaches se réveillent), Ui/enlevement_faisceau.png, Ui/enlevement_brin.png
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), crypto = require('crypto');
const RES = path.resolve(__dirname, '../../Unity/Assets/_Project/Resources'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [out, sortie] = process.argv.slice(2), b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<body></body>'); for (const f of ['cards.js', 'peinture.js']) await p.addScriptTag({ path: path.join(__dirname, f) });
  const r = await p.evaluate(async ({ ovni, carte }) => {
    const K = window.inkKit, D = window.peinture, INK = '#15131a', W = 1920, H = 1080, TAU = Math.PI * 2;
    const L = (x, r, q, w, c, a) => K.line(x, r, q, w, c || INK, a === undefined ? 1 : a), F = (x, r, q, c0, c1, w) => D.forme(x, r, q, c0, c1, w === undefined ? 6 : w), rond = (x, r, a, c, q, s, c0, c1, w) => F(x, r, K.ellipsePts(a, c, q, s, 30), c0, c1, w);
    const toile = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d')]; };

    // une vache : elle dort couchée, ou se lève, les yeux ronds, face à la lumière (sens = 1 : elle regarde à droite)
    const vache = (x, r, a, c, k, sens, lit) => { x.save(); x.translate(a, c); x.scale(k * sens, k); const blanc = lit ? '#fbf6e2' : '#c4c0cf', ombre = lit ? '#cfd8a8' : '#8d8aa6', rose = lit ? '#f0a49a' : '#a87a92';
      if (lit) [[-52, 1], [-30, 1], [34, 1], [54, 1]].forEach(q => F(x, r, [[q[0] - 6, 20], [q[0] + 6, 20], [q[0] + 5, 66], [q[0] - 5, 66]], blanc, ombre, 4.5)); else F(x, r, [[-60, 52], [70, 50], [84, 62], [-66, 64]], blanc, ombre, 4.5);
      const dy = lit ? 0 : 26; L(x, r, [[-70, -14 + dy], [-92, 10 + dy], [-86, 34 + dy]], 5); rond(x, r, 0, 2 + dy, 74, 36, blanc, ombre, 6); K.blob(x, r, -30, -10 + dy, 20, 14, INK, 0); K.blob(x, r, 14, 12 + dy, 16, 11, INK, 0); K.blob(x, r, 40, -16 + dy, 10, 8, INK, 0);
      const hx = lit ? 86 : 88, hy = lit ? -38 : 30; F(x, r, [[hx - 26, hy - 20], [hx - 48, hy - 28], [hx - 42, hy - 8]], blanc, ombre, 4); F(x, r, [[hx + 22, hy - 22], [hx + 44, hy - 32], [hx + 38, hy - 10]], blanc, ombre, 4);
      L(x, r, [[hx - 14, hy - 26], [hx - 20, hy - 46]], 6, '#d8c090'); L(x, r, [[hx + 12, hy - 27], [hx + 18, hy - 47]], 6, '#d8c090'); rond(x, r, hx, hy, 29, 31, blanc, ombre, 5.5); rond(x, r, hx + 3, hy + 21, 22, 14, rose, rose, 4.5); K.blob(x, r, hx - 5, hy + 20, 3, 4, INK, 0); K.blob(x, r, hx + 11, hy + 20, 3, 4, INK, 0);
      if (lit) [-12, 12].forEach(q => { rond(x, r, hx + q, hy - 8, 9.5, 11, '#ffffff', '#ffffff', 3.5); K.blob(x, r, hx + q + 1, hy - 13, 3.6, 4.2, INK, 0); }); else [-12, 12].forEach(q => L(x, r, [[hx + q - 7, hy - 7], [hx + q, hy - 3], [hx + q + 7, hy - 7]], 4));
      x.restore(); };

    const scene = lit => { const [c, x] = toile(W, H), r = K.rnd(8101); K.setAmp(1.6); const m = (nuit, jour) => lit ? jour : nuit;
      D.ciel(x, 0, 700, lit ? [[0, '#173a4c'], [0.55, '#2f7468'], [1, '#9cc46a']] : [[0, '#1c1a44'], [0.55, '#40356f'], [1, '#a35a78']], 0, W); D.etoiles(x, r, 240, 0, 0, W, 560, lit ? '#e8ffd8' : '#ffeec4');
      D.lune(x, r, 1610, 190, 82, { nuit: m('#2a2656', '#235058'), fill: m('#fbe8b4', '#f2f4c0') });
      [[300, 210, 420, 96], [1280, 330, 360, 80], [520, 420, 260, 60]].forEach(q => D.cumulus(x, r, ...q, m('#6a5590', '#5f9a80'), 5, { ventre: lit ? '20,70,70' : '40,24,80', ventreA: 0.5 }));
      D.collines(x, r, 640, 120, [0.5, 0.9, 0.4, 0.7, 0.2, 0.6, 1, 0.5, 0.8], m('#5c4278', '#4f8a5c'), m('#43305f', '#336a50'), 6, W);
      // la ferme rouge et son silo ; à gauche, l'éolienne
      F(x, r, [[1500, 720], [1500, 560], [1530, 510], [1600, 474], [1670, 510], [1700, 560], [1700, 720]], m('#8a3448', '#d8553c'), m('#5c2440', '#9a3a34'), 7); F(x, r, [[1480, 566], [1522, 500], [1600, 458], [1678, 500], [1720, 566], [1692, 560], [1664, 520], [1600, 488], [1536, 520], [1508, 560]], m('#3a2c58', '#4a4a5c'), m('#2c2246', '#34344a'), 5);
      F(x, r, [[1556, 720], [1556, 620], [1644, 620], [1644, 720]], m('#5c2440', '#8f3630'), m('#451b34', '#6a2628'), 5); L(x, r, [[1558, 622], [1642, 718]], 5, m('#c4a8b8', '#f6ead0')); L(x, r, [[1642, 622], [1558, 718]], 5, m('#c4a8b8', '#f6ead0')); F(x, r, [[1580, 548], [1620, 548], [1620, 590], [1580, 590]], '#f8cf5a', '#f0a83c', 5); L(x, r, [[1600, 548], [1600, 590]], 3.5);
      F(x, r, [[1740, 720], [1740, 520], [1752, 490], [1790, 474], [1828, 490], [1840, 520], [1840, 720]], m('#8f86a8', '#d8dcc0'), m('#5f5880', '#8aa088'), 7); [560, 620, 680].forEach(y => L(x, r, [[1742, y], [1838, y]], 3.5));
      L(x, r, [[196, 730], [226, 450]], 8); L(x, r, [[264, 730], [234, 450]], 8); [[204, 660, 256], [210, 600, 250], [217, 540, 243]].forEach(q => L(x, r, [[q[0], q[1]], [q[2], q[1]]], 5)); for (let i = 0; i < 8; i++) { const a = i / 8 * TAU + 0.2; F(x, r, [[230 + Math.cos(a - 0.1) * 22, 444 + Math.sin(a - 0.1) * 22], [230 + Math.cos(a - 0.2) * 82, 444 + Math.sin(a - 0.2) * 82], [230 + Math.cos(a + 0.2) * 82, 444 + Math.sin(a + 0.2) * 82], [230 + Math.cos(a + 0.1) * 22, 444 + Math.sin(a + 0.1) * 22]], m('#b8a8c0', '#f2ecc8'), m('#7c7098', '#b8c89a'), 4); } rond(x, r, 230, 444, 15, 15, '#c2412b', '#8a2a24', 5);
      [[420, 712, 150], [520, 720, 110], [1390, 716, 130]].forEach(q => D.arbre(x, r, q[0], q[1], q[2], { fill: m('#3f3566', '#3f8a54'), fill2: m('#4c4076', '#57a262'), bois: m('#2a2140', '#4a3428'), lw: 6 }));
      // les blés, rang après rang, et le rond couché au milieu
      for (let k = 0; k < 6; k++) { const y = 716 + k * 62 + k * k * 3; D.collines(x, r, y, 22, [0.4, 0.8, 0.3, 0.6, 0.9, 0.5, 0.7].map((q, i) => (q + k * 0.37 + i * 0.1) % 1), k % 2 ? m('#7a5a72', '#d8c04c') : m('#6a4c6c', '#bcae44'), k % 2 ? m('#5e4464', '#a89a3c') : m('#543c5e', '#8f8a38'), 5, W);
        for (let i = 0; i < 44; i++) { const a = r() * W, c = y + 34 + r() * 26, h = 24 + k * 5; const dans = Math.hypot((a - 960) / 420, (c - 930) / 100) < 1.05; if (dans) continue; const t = (r() - 0.5) * 12; L(x, r, [[a, c], [a + t, c - h]], 4, m('#3a2a4c', '#6a5a24'), 0.4); rond(x, r, a + t, c - h - 7, 5, 10, m('#a8829a', '#f6de74'), m('#8a688a', '#d8b04a'), 3); } }
      [[400, 92], [330, 74], [250, 56], [150, 33]].forEach((q, i) => rond(x, r, 960, 930, q[0], q[1], i % 2 ? m('#6a4c6c', '#a8a040') : m('#94708a', '#ecdc78'), i % 2 ? m('#5e4464', '#8f8a38') : m('#7c5c7c', '#d0be58'), 5));
      for (let i = 0; i < 40; i++) { const a = i / 40 * TAU, d = 0.12; L(x, r, [[960 + Math.cos(a) * 345, 930 + Math.sin(a) * 77], [960 + Math.cos(a + d) * 384, 930 + Math.sin(a + d) * 88]], 3.5, m('#4a3454', '#8a7c30'), 0.5); }
      [0, 1, 2, 3].forEach(i => { const a = i * TAU / 4 + 0.6; rond(x, r, 960 + Math.cos(a) * 520, 930 + Math.sin(a) * 96, 46, 12, m('#94708a', '#ecdc78'), m('#7c5c7c', '#d0be58'), 4.5); });
      vache(x, r, 408, 806, 1.02, 1, lit); vache(x, r, 1510, 836, 1.1, -1, lit); vache(x, r, 176, 990, 1.35, 1, lit);
      // la barrière, tout devant à droite, et sa boîte aux lettres
      [[1650, 1010], [1770, 996], [1890, 984]].forEach(q => F(x, r, [[q[0] - 12, 1090], [q[0] - 12, q[1] - 90], [q[0], q[1] - 106], [q[0] + 12, q[1] - 90], [q[0] + 12, 1090]], m('#7a6488', '#c89a64'), m('#54426a', '#8a6040'), 6)); [[950, 924], [1006, 980]].forEach(q => F(x, r, [[1610, q[0]], [1930, q[1] - 10], [1930, q[1] + 14], [1610, q[0] + 24]], m('#8a7298', '#d8ac74'), m('#64507a', '#a07048'), 6));
      // la lumière : la nuit garde ses couleurs ; sous la soucoupe tout verdit et les bords s'éteignent
      const g = x.createRadialGradient(960, 800, 260, 960, 640, 1250); g.addColorStop(0, 'rgba(12,30,40,0)'); g.addColorStop(1, lit ? 'rgba(10,34,44,.62)' : 'rgba(18,12,44,.42)'); x.fillStyle = g; x.fillRect(0, 0, W, H);
      if (lit) { x.globalCompositeOperation = 'soft-light'; const h = x.createRadialGradient(960, 900, 40, 960, 860, 620); h.addColorStop(0, 'rgba(214,255,120,.8)'); h.addColorStop(1, 'rgba(214,255,120,0)'); x.fillStyle = h; x.fillRect(0, 0, W, H); x.globalCompositeOperation = 'source-over'; }
      return c; };

    // le faisceau : un cône net, en trois lames, avec ses rais ; 760 x 740, la trappe en haut au milieu
    const [f, y] = toile(760, 740), rf = K.rnd(8200); K.setAmp(1.2);
    [[92, 340, .34], [62, 232, .4], [30, 118, .5]].forEach(q => { y.fillStyle = `rgba(196,240,96,${q[2]})`; y.beginPath(); y.moveTo(380 - q[0], 0); y.lineTo(380 + q[0], 0); y.lineTo(380 + q[1], 690); y.ellipse(380, 690, q[1], q[1] * 0.13, 0, 0, Math.PI); y.closePath(); y.fill(); });
    [-1, 1].forEach(s => L(y, rf, [[380 + s * 92, 0], [380 + s * 340, 690]], 5, 'rgba(244,255,200,.75)', 0.6));
    const fin = y.createLinearGradient(0, 0, 0, 740); fin.addColorStop(0, 'rgba(0,0,0,0)'); fin.addColorStop(1, 'rgba(0,0,0,.35)'); y.globalCompositeOperation = 'destination-out'; y.fillStyle = fin; y.fillRect(0, 0, 760, 740); y.globalCompositeOperation = 'source-over';
    // un brin de blé, arraché par la lumière
    const [e, z] = toile(48, 96), re = K.rnd(8300); L(z, re, [[24, 90], [22, 40]], 5, INK, 0.5); L(z, re, [[24, 88], [22, 42]], 2.5, '#d8b04a', 0.3); [[24, 14], [15, 26], [32, 27], [16, 40], [31, 42]].forEach(q => rond(z, re, q[0], q[1], 7, 9, '#f6de74', '#d8a83c', 3));

    const n = scene(false), l = scene(true); let mock = null;
    { const o = new Image(); o.src = ovni; await o.decode(); const k = new Image(); k.src = carte; await k.decode(); const [m, v] = toile(1920, 2160); v.drawImage(n, 0, 0); v.drawImage(l, 0, 1080); v.drawImage(f, 580, 1080 + 235); const q = 300, qh = q * 1.5633; v.fillStyle = '#f4ead0'; v.fillRect(810, 1080 + 456, q, qh); v.drawImage(k, 0, 0, k.width, k.height, 818, 1080 + 464, q - 16, qh - 16);
      [[-130, 620, .4], [170, 700, -.5], [120, 430, .8], [-90, 380, -.3], [200, 850, .2]].forEach(b => { v.save(); v.translate(960 + b[0], 1080 + b[1]); v.rotate(b[2]); v.drawImage(e, -18, -36, 36, 72); v.restore(); }); v.drawImage(o, 660, 1080 + 20, 600, 300);
      v.fillStyle = INK; v.fillRect(576, 1080 + 957, 768, 62); v.fillStyle = '#f4ead0'; v.fillRect(580, 1080 + 961, 760, 54); v.fillStyle = INK; v.font = 'italic 32px serif'; v.textAlign = 'center'; v.fillText('La soucoupe emporte le Rat.', 960, 1080 + 998); mock = m.toDataURL('image/jpeg', .9); }
    return { d: { enlevement_nuit: n.toDataURL('image/jpeg', .88), enlevement_rayon: l.toDataURL('image/jpeg', .88) }, u: { enlevement_faisceau: f.toDataURL(), enlevement_brin: e.toDataURL() }, mock };
  }, { ovni: b64(path.join(RES, 'Ovni/soucoupe.png')), carte: b64(process.env.CARTE || path.join(RES, 'Ui/heros_affiche.png')) }); await b.close();
  const buf = u => Buffer.from(u.split(',')[1], 'base64'), meta = (f, modele) => { if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(RES, modele + '.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex'))); };
  if (out !== '-') { for (const k in r.d) { const f = path.join(out, 'Decors', k + '.jpg'); fs.writeFileSync(f, buf(r.d[k])); meta(f, 'Decors/scene_enlevement.jpg'); console.log(k, Math.round(buf(r.d[k]).length / 1024) + ' Ko'); } for (const k in r.u) { const f = path.join(out, 'Ui', k + '.png'); fs.writeFileSync(f, buf(r.u[k])); meta(f, 'Ui/heros_affiche.png'); } }
  if (sortie) fs.writeFileSync(sortie, buf(r.mock));
})();
