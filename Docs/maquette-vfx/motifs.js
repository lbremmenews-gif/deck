// Le motif de chaque étage (demande de Loïc, 9 décembre : « chaque étage doit avoir son identité propre »).
// Un petit dessin au trait blanc, sur fond transparent : Unity le teinte (crème très pâle sur les cases face cachée de la carte,
// encre sur la pancarte de l'étage). Un motif = une seule idée lisible.
//   1 L'Échelle : une échelle · 2 Le Firmament : une étoile clouée · 3 Le Jardin : une feuille
//   4 La Mer de Verre : des vagues · 5 La Douane du Paradis : un tampon · 6 Salem : une coupe (la table est mise)
//   node motifs.js <dossier>            exporte motif_etage_1.png … motif_etage_6.png (128 x 128)
//   node motifs.js <dossier> <planche>  et une planche d'aperçu sur fond sombre et sur papier
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2], sheet = process.argv[3]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, U = window.inkUI, res = {};
    const WH = '#ffffff', LW = 7;
    const mk = (name, fn) => { const c = document.createElement('canvas'); c.width = 128; c.height = 128; const x = c.getContext('2d'); U.at(x, 64, 64, 1.12, () => fn(x, K.rnd(31))); res[name] = c.toDataURL('image/png'); };
    const L = (c, r, pts, lw, amp) => K.line(c, r, pts, lw || LW, WH, amp === undefined ? 1.2 : amp);
    const loop = (cx, cy, rx, ry, n) => { const a = []; for (let i = 0; i <= n; i++) { const t = i / n * Math.PI * 2; a.push([cx + Math.cos(t) * rx, cy + Math.sin(t) * ry]); } return a; };
    // 1. l'échelle : deux montants, quatre barreaux
    mk('motif_etage_1', (c, r) => {
      L(c, r, [[-17, -44], [-19, 44]]); L(c, r, [[17, -44], [19, 44]]);
      [-28, -9, 10, 29].forEach(y => L(c, r, [[-18, y], [18, y]], 6));
    });
    // 2. l'étoile clouée : cinq branches, un clou au milieu
    mk('motif_etage_2', (c, r) => {
      const pts = []; for (let i = 0; i <= 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, l = i % 2 ? 17 : 42; pts.push([Math.cos(a) * l, 2 + Math.sin(a) * l]); }
      L(c, r, pts, LW, 0.8);
      c.beginPath(); c.arc(0, 2, 5, 0, Math.PI * 2); c.fillStyle = WH; c.fill();
    });
    // 3. la feuille : une amande penchée, sa nervure, sa tige
    mk('motif_etage_3', (c, r) => {
      c.save(); c.rotate(-0.6);
      const up = [], dn = []; for (let i = 0; i <= 12; i++) { const t = i / 12, x = -40 + t * 76, w = Math.sin(t * Math.PI) * 24; up.push([x, -w]); dn.push([x, w]); }
      L(c, r, up.concat(dn.reverse()), LW, 0.8);
      L(c, r, [[-52, 0], [26, 0]], 5, 0.8);
      L(c, r, [[-14, 0], [-2, -11]], 4, 0.5); L(c, r, [[-14, 0], [-2, 11]], 4, 0.5); L(c, r, [[4, 0], [14, -9]], 4, 0.5); L(c, r, [[4, 0], [14, 9]], 4, 0.5);
      c.restore();
    });
    // 4. la mer : trois vagues l'une sous l'autre
    mk('motif_etage_4', (c, r) => {
      [-24, 0, 24].forEach((y, k) => { const pts = []; for (let i = 0; i <= 24; i++) { const t = i / 24, x = -44 + t * 88; pts.push([x, y + Math.sin(t * Math.PI * 4 + k * 1.1) * 8]); } L(c, r, pts, LW, 0.6); });
    });
    // 5. le tampon : un pommeau, un manche, une semelle, et la marque qu'il laisse
    mk('motif_etage_5', (c, r) => {
      L(c, r, loop(0, -30, 13, 13, 20), LW, 0.6);
      L(c, r, [[-6, -17], [-9, 6]], 6, 0.6); L(c, r, [[6, -17], [9, 6]], 6, 0.6);
      L(c, r, [[-30, 8], [30, 8], [34, 26], [-34, 26], [-30, 8]], LW, 0.8);
      L(c, r, [[-36, 42], [36, 42]], 6, 0.8);
    });
    // 6. la coupe : la table est mise
    mk('motif_etage_6', (c, r) => {
      const cup = []; for (let i = 0; i <= 14; i++) { const t = i / 14 * Math.PI; cup.push([-Math.cos(t) * 28, -30 + Math.sin(t) * 34]); }
      L(c, r, [[-28, -30]].concat(cup).concat([[28, -30], [-28, -30]]), LW, 0.6);
      L(c, r, [[0, 4], [0, 30]], LW, 0.4);
      L(c, r, [[-24, 40], [-8, 31], [8, 31], [24, 40], [-24, 40]], LW, 0.6);
    });
    return res;
  }).catch(e => { console.log('ERR', e.message); return {}; });
  for (const k of Object.keys(files)) fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(files[k].split(',')[1], 'base64'));
  console.log(Object.keys(files).length + ' images');
  if (sheet) {
    // aperçu : chaque motif sur une case face cachée à la couleur de son étage (pâle, comme dans le jeu), puis à l'encre sur papier
    const hex = ['#b9a07a', '#7f9fc4', '#7fae7a', '#6fb3b0', '#c79a5a', '#b8736a'];
    const names = ["L'Échelle", 'Le Firmament', 'Le Jardin', 'La Mer de Verre', 'La Douane du Paradis', 'Salem'];
    const mixc = (a, bb, t) => '#' + [0, 2, 4].map(i => Math.round(parseInt(a.substr(1 + i, 2), 16) * (1 - t) + parseInt(bb.substr(1 + i, 2), 16) * t).toString(16).padStart(2, '0')).join('');
    let html = '<html><body style="margin:0;background:#1d1a23;font-family:DejaVu Serif,serif">';
    html += '<div style="display:flex;gap:12px;padding:16px">';
    for (let i = 0; i < 6; i++) {
      const bg = mixc('#3a3640', hex[i], 0.4);
      html += '<div style="text-align:center;color:#f1e7cf;font-size:15px"><div style="width:152px;height:152px;background:' + bg + ';display:flex;align-items:center;justify-content:center"><img src="' + files['motif_etage_' + (i + 1)] + '" style="width:76px;height:76px;opacity:0.2"></div>'
        + '<div style="width:152px;height:152px;background:#e6dfcc;margin-top:12px;display:flex;align-items:center;justify-content:center"><img src="' + files['motif_etage_' + (i + 1)] + '" style="width:76px;height:76px;filter:brightness(0);opacity:0.85"></div><div style="margin-top:6px">' + names[i] + '</div></div>';
    }
    html += '</div></body></html>';
    await p.setViewportSize({ width: 16 * 2 + 152 * 6 + 12 * 5, height: 380 });
    await p.setContent(html);
    await p.screenshot({ path: sheet });
  }
  await b.close();
})();
