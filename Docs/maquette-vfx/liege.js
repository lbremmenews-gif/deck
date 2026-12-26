// Le tableau d'enquête (24 décembre, « trop austère ») : un vrai panneau de liège cadré de bois, des papiers punaisés et une ficelle rouge.
//   Resources/Decors/tableau_liege.png. Mesures des fiches : UI/CombatScreen.Inquiry.cs (Bo…), lues ici.
//   node liege.js <Resources/Decors | -> [maquette.png <capture unity_tableau_enquete en 1920x1080>]
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project'), b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [out, preview, shot] = process.argv.slice(2), C = {}, cs = fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.Inquiry.cs'), 'utf8');
  for (const m of cs.matchAll(/\b(Bo[A-Z]\w*) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const ext = preview ? { shot: b64(shot), pun: b64(path.join(UNITY, 'Resources/Ui/fiche_punaise.png')) } : {};
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf', Titre: 'MelchisedecTitre-SemiBold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(__dirname, 'cards.js') });
  const files = await p.evaluate(async ({ C, ext }) => {
    const K = window.inkKit, im = {}, INK = '#15131a', CREAM = '#f3e8cd', RED = '#c2412b', BLUE = '#2b4f8f', OCHRE = '#e0a92e', SAGE = '#4f7d55';
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d'), box = (l, t, r, b) => [[l, t], [r, t], [r, b], [l, b]];
    // le liège : un aplat chaud et ses grains, plus clairs et plus sombres
    x.fillStyle = '#c9924f'; x.fillRect(0, 0, 1920, 1080); const r = K.rnd(5401);
    for (let i = 0; i < 1500; i++) { const px = r() * 1920, py = r() * 1080, w = 5 + r() * 11, h = 3 + r() * 5; x.save(); x.translate(px, py); x.rotate(r() * 3.14); x.fillStyle = i % 3 ? '#c08a48' : '#d1a060'; x.beginPath(); x.ellipse(0, 0, w, h, 0, 0, 7); x.fill(); x.restore(); }
    // le cadre de bois, ses veines et ses coins coupés d'onglet
    const W = 44; x.fillStyle = '#7d4c2b'; x.beginPath(); x.rect(0, 0, 1920, 1080); x.rect(W, W, 1920 - 2 * W, 1080 - 2 * W); x.fill('evenodd');
    x.fillStyle = 'rgba(21,19,26,.22)'; x.fillRect(W, W, 1920 - 2 * W, 14); x.fillRect(W, W, 14, 1080 - 2 * W);
    K.setAmp(1.4); [14, 29].forEach((d, k) => { K.wobblyPath(x, box(d, d, 1920 - d, 1080 - d), K.rnd(5410 + k), 2.2, true); x.strokeStyle = '#5f371d'; x.lineWidth = 3; x.stroke(); });
    K.wobblyPath(x, box(W, W, 1920 - W, 1080 - W), K.rnd(5420), 1.6, true); x.strokeStyle = INK; x.lineWidth = 7; x.stroke();
    [[0, 0, W, W], [1920, 0, 1920 - W, W], [0, 1080, W, 1080 - W], [1920, 1080, 1920 - W, 1080 - W]].forEach((q, i) => K.line(x, K.rnd(5430 + i), [[q[0], q[1]], [q[2], q[3]]], 5, INK, 1));
    // un papier punaisé : sa petite ombre, sa feuille, sa punaise
    const punaise = (px, py, col) => { x.fillStyle = 'rgba(21,19,26,.25)'; x.beginPath(); x.arc(px + 4, py + 6, 11, 0, 7); x.fill(); x.fillStyle = col; x.beginPath(); x.arc(px, py, 11, 0, 7); x.fill(); x.lineWidth = 4; x.strokeStyle = INK; x.stroke(); x.fillStyle = 'rgba(255,255,255,.6)'; x.beginPath(); x.arc(px - 3, py - 4, 3, 0, 7); x.fill(); };
    const papier = (px, py, w, h, a, col, pin, fn, s) => { x.save(); x.translate(px, py); x.rotate(a); x.fillStyle = 'rgba(21,19,26,.22)'; x.fillRect(-w / 2 + 6, -h / 2 + 8, w, h); K.shape(x, K.rnd(s), box(-w / 2, -h / 2, w / 2, h / 2), col, 4.5); fn(); punaise(0, -h / 2 + 12, pin); x.restore(); };
    // en haut à gauche : un plan du Paradis et sa croix ; une silhouette « ? »
    papier(186, 118, 186, 104, -.06, CREAM, BLUE, () => { K.line(x, K.rnd(5501), [[-70, 28], [-40, 8], [-14, 24], [16, -6], [44, 12]], 3.5, INK, 2); x.setLineDash([8, 7]); K.line(x, K.rnd(5502), [[-66, -14], [-20, -4], [26, 26], [58, 20]], 3, RED, 1); x.setLineDash([]); K.line(x, K.rnd(5503), [[54, -22], [74, -2]], 5, RED, 1); K.line(x, K.rnd(5504), [[74, -22], [54, -2]], 5, RED, 1); }, 5500);
    papier(372, 112, 88, 100, .07, OCHRE, RED, () => { x.fillStyle = INK; x.beginPath(); x.arc(0, -4, 17, 0, 7); x.fill(); x.beginPath(); x.ellipse(0, 40, 30, 22, 0, Math.PI, 0); x.fill(); x.fillStyle = CREAM; x.font = '24px "SerifB"'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText('?', 0, -3); }, 5510);
    // en haut à droite : l'œil, et un mot griffonné
    papier(1562, 114, 146, 100, .05, CREAM, SAGE, () => { x.beginPath(); x.moveTo(-50, 8); x.quadraticCurveTo(0, -34, 50, 8); x.quadraticCurveTo(0, 48, -50, 8); x.fillStyle = '#fff8e6'; x.fill(); x.lineWidth = 4; x.strokeStyle = INK; x.stroke(); x.fillStyle = RED; x.beginPath(); x.arc(0, 7, 15, 0, 7); x.fill(); x.stroke(); x.fillStyle = INK; x.beginPath(); x.arc(0, 7, 6, 0, 7); x.fill(); }, 5520);
    papier(1742, 108, 128, 82, -.05, '#dfe3d2', RED, () => { [0, 1, 2].forEach(k => K.line(x, K.rnd(5531 + k), [[-46, -6 + k * 16], [-10, -10 + k * 16], [18, -4 + k * 16], [[46, 34, 12][k], -8 + k * 16]], 3, k === 1 ? RED : INK, 2)); }, 5530);
    // la ficelle rouge, tendue de papier en papier et derrière les fiches des joueurs
    const fil = (pts, s) => { x.save(); x.translate(3, 6); K.line(x, K.rnd(s), pts, 5, 'rgba(21,19,26,.25)', 1); x.restore(); K.line(x, K.rnd(s), pts, 5, RED, 1); };
    const Y = C.BoTop + 20, sag = (a, b, d) => { const o = []; for (let k = 0; k <= 12; k++) { const u = k / 12; o.push([a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u + d * 4 * u * (1 - u)]); } return o; };
    fil(sag([186, 80], [372, 72], 16), 5541); fil(sag([1562, 76], [1742, 76], 14), 5542); fil(sag([96, 262], [650, Y], 26), 5543); fil(sag([650, Y], [1214, 276], 26), 5544); punaise(96, 262, OCHRE); punaise(1214, 276, BLUE);
    const res = { tableau_liege: c.toDataURL() };
    if (im.shot) {
      const m = document.createElement('canvas'); m.width = 1920; m.height = 1080; const y = m.getContext('2d'), S = im.shot; y.drawImage(c, 0, 0); y.textBaseline = 'middle';
      const t = (s, px, py, sz, f, al, col) => { y.font = sz + 'px "' + f + '"'; y.textAlign = al || 'center'; y.fillStyle = col || INK; y.fillText(s, px, py); };
      t("Le tableau d'enquête", 960, 180, 64, 'Titre'); t('Clic gauche : tu l\'écartes, pour toi seul. Clic droit : tu épingles ton soupçon, vu de tous.', 650, C.BoHintY, 21, 'Serif'); t('Échap : refermer', 1786, 186, 21, 'Serif', 'right');
      y.lineWidth = 7; y.strokeStyle = INK; y.beginPath(); y.moveTo(1819, 171); y.lineTo(1849, 201); y.moveTo(1849, 171); y.lineTo(1819, 201); y.stroke();
      const step = 236, x0 = 650 - step * 1.5, noms = ['Toi', 'Le Crapaud', 'Le Hibou', 'Le Serpent'], src = [212, 448, 684, 920];
      noms.forEach((n, i) => { const cx = x0 + i * step; y.fillStyle = 'rgba(21,19,26,.22)'; y.fillRect(cx - C.BoPaperW / 2 + 7, C.BoTop + 9, C.BoPaperW, C.BoPaperH); y.fillStyle = INK; y.fillRect(cx - C.BoPaperW / 2 - 3, C.BoTop - 3, C.BoPaperW + 6, C.BoPaperH + 6); y.fillStyle = '#f8f0da'; y.fillRect(cx - C.BoPaperW / 2, C.BoTop, C.BoPaperW, C.BoPaperH);
        y.drawImage(S, src[i], 316, 164, 250, cx - 82, C.BoCardY - 125, 164, 250); t(n, cx, C.BoNameY, 28, 'SerifB'); y.drawImage(im.pun, cx - 16, C.BoTop - 12, 32, 32 * im.pun.height / im.pun.width); });
      t('Lis tes fiches contre les procès-verbaux, puis note ici qui tu écartes.', 650, 752, 24, 'Serif'); t('Ton carnet', 150, 834, 34, 'SerifB', 'left'); y.fillRect(150, 855, 930, 3); y.drawImage(im.pun, 1524, 288, 34, 34 * im.pun.height / im.pun.width);
      y.drawImage(S, 146, 866, 312, 146, 146, 872, 312, 146); y.drawImage(S, 1228, 292, 626, 654, 1228, 292, 626, 654); res.__vue = m.toDataURL();
    }
    return res;
  }, { C, ext });
  await b.close();
  for (const [n, u] of Object.entries(files)) { const data = Buffer.from(u.split(',')[1], 'base64'); if (n === '__vue') { fs.writeFileSync(preview, data); continue; } if (out === '-') continue; const f = path.join(out, n + '.png'); fs.writeFileSync(f, data);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(UNITY, 'Resources/Decors/salle_tribunal.png.meta'), 'utf8').replace(/^guid: \w+/m, 'guid: ' + crypto.randomBytes(16).toString('hex'))); }
})();
