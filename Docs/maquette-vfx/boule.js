// La boule de voyance du Chef (demande de Loïc, 9 décembre : « une espèce d'animation de boule de voyance que le joueur doit
// cliquer »). Pièces séparées pour l'animer dans Unity : le socle, le verre, la brume (qui tourne), le reflet, un éclat.
//   node boule.js <dossier>     exporte les PNG (fond transparent) pour Unity/Assets/_Project/Art/UI
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const files = await p.evaluate(() => {
    const K = window.inkKit, U = window.inkUI, res = {};
    const { CREAM, RED, BLUE, YELLOW, INK } = K;
    const GLASS = '#c9d4f2', MIST = '#f6f1e2';
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/png'); };
    // tout est dessiné dans une boîte de ±50 ; le verre : un rond de rayon 38 centré en (0, -8)
    const socle = (c, r, lw) => {
      K.shape(c, r, [[-30, 32], [30, 32], [38, 47], [-38, 47]], YELLOW, lw);
      K.shape(c, r, [[-20, 22], [20, 22], [25, 33], [-25, 33]], RED, lw);
      K.line(c, r, [[-26, 40], [26, 40]], lw * 0.6, INK, 0.6);
    };
    // le verre : un rond presque régulier (le tremblé habituel, grossi 2,3 fois, en faisait un caillou)
    const verre = (c, r, lw, amp) => {
      c.beginPath();
      for (let i = 0; i <= 48; i++) { const a = i / 48 * Math.PI * 2, l = 38 + Math.sin(a * 3 + 1.2) * (amp || 0.5) + Math.sin(a * 7 + 0.4) * (amp || 0.5) * 0.6; const x = Math.cos(a) * l, y = -8 + Math.sin(a) * l; if (i === 0) c.moveTo(x, y); else c.lineTo(x, y); }
      c.closePath(); c.fillStyle = GLASS; c.fill(); c.lineWidth = lw; c.strokeStyle = INK; c.lineJoin = 'round'; c.stroke();
    };
    const brume = (c, r) => {
      // trois volutes claires qui tiennent dans un rond de rayon 30 : elles tournent autour du centre sans sortir du verre
      for (let k = 0; k < 3; k++) {
        const a0 = k * Math.PI * 2 / 3, pts = [];
        for (let i = 0; i <= 10; i++) { const t = i / 10, a = a0 + t * 2.4, l = 6 + t * 21; pts.push([Math.cos(a) * l, Math.sin(a) * l]); }
        for (let i = 10; i >= 0; i--) { const t = i / 10, a = a0 + t * 2.4 + 0.5 - t * 0.38, l = 3 + t * 15; pts.push([Math.cos(a) * l, Math.sin(a) * l]); }
        K.shape(c, r, pts, MIST, 0);
      }
    };
    const reflet = (c, r, lw) => {
      const arc = []; for (let i = 0; i <= 8; i++) { const a = Math.PI * (1.08 + 0.36 * i / 8); arc.push([Math.cos(a) * 28, -8 + Math.sin(a) * 28]); }
      K.line(c, r, arc, lw * 1.5, CREAM, 0.8);
      K.blob(c, r, 15, -31, 3.2, 3.2, CREAM, 0);
    };
    const eclat = (c, r, x, y, k, col, lw) => K.shape(c, r, [[x, y - 10 * k], [x + 3 * k, y - 3 * k], [x + 10 * k, y], [x + 3 * k, y + 3 * k], [x, y + 10 * k], [x - 3 * k, y + 3 * k], [x - 10 * k, y], [x - 3 * k, y - 3 * k]], col, lw);
    // les pièces de la grande boule : 256 x 256, trait fin (elle s'affiche vers 300 px)
    const big = (name, fn) => mk(name, 256, 256, x => U.at(x, 128, 132, 2.3, () => fn(x, K.rnd(13))));
    big('boule_socle', (c, r) => socle(c, r, 2.6));
    big('boule_verre', (c, r) => verre(c, r, 2.6));
    mk('boule_brume', 256, 256, x => U.at(x, 128, 128, 3.6, () => brume(x, K.rnd(13))));   // centrée : elle tourne sur elle-même
    big('boule_reflet', (c, r) => reflet(c, r, 2.6));
    // les rayons autour du verre (ils battent quand la boule attend le clic du Chef) : centrés sur le verre, comme la brume
    mk('boule_rayons', 256, 256, x => U.at(x, 128, 128, 2.3, () => { const r = K.rnd(21); for (let i = 0; i < 12; i++) { const a = i / 12 * Math.PI * 2 + 0.13; if (Math.sin(a) > 0.55) continue; /* pas de rayon derrière le socle */ const l0 = 43.5, l1 = i % 2 ? 50 : 54, w = 0.075; K.shape(x, r, [[Math.cos(a - w) * l0, Math.sin(a - w) * l0], [Math.cos(a) * l1, Math.sin(a) * l1], [Math.cos(a + w) * l0, Math.sin(a + w) * l0]], YELLOW, 1.1); } }));
    // la lueur : un rond blanc qui remplit le verre (teinté dans Unity : éclair crème quand la boule s'éclaire, violet quand elle est troublée)
    big('boule_lueur', (c, r) => { c.beginPath(); c.arc(0, -8, 35.6, 0, Math.PI * 2); c.fillStyle = '#ffffff'; c.fill(); });
    mk('boule_eclat', 128, 128, x => U.at(x, 64, 64, 5, () => eclat(x, K.rnd(5), 0, 0, 1, YELLOW, 1.2)));
    // le petit picto (128 x 128, trait des autres pictos)
    mk('picto_boule', 128, 128, x => U.at(x, 64, 66, 1.12, () => { const r = K.rnd(13); socle(x, r, 6); verre(x, r, 6, 1.1); x.save(); x.translate(0, -8); x.scale(1.15, 1.15); brume(x, r); x.restore(); reflet(x, r, 3.4); }));
    return res;
  }).catch(e => { console.log('ERR', e.message); return {}; });
  for (const k of Object.keys(files)) fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(files[k].split(',')[1], 'base64'));
  console.log(Object.keys(files).length + ' images');
  await b.close();
})();
