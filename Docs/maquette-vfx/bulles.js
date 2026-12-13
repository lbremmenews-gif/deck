// node bulles.js <sortie.png> : maquette des bulles d'explication des mots-clés (carte survolée, bulles à côté). Textes : lexique.json, tiré de FlowGlossary.cs.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const all = JSON.parse(fs.readFileSync(path.resolve(__dirname, 'cartes.json'), 'utf8')), lex = JSON.parse(fs.readFileSync(path.resolve(__dirname, 'lexique.json'), 'utf8'));
  const b = await chromium.launch(); const p = await b.newPage({ deviceScaleFactor: 1 });
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'cardart.js', 'ui.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const pick = [['feu_follet', ['ephemere', 'brulure']], ['main_sur_la_garde', ['epee', 'forge']]].map(q => [all.find(c => c.id === q[0]) || all.find(c => c.name === 'Main sur la Garde'), q[1].map(id => lex.find(k => k.id === id))]);
  const d = await p.evaluate(async ([paper, pick]) => {
    const K = window.inkKit, img = new Image(); img.src = paper; await img.decode();
    const c = document.createElement('canvas'); c.width = 1600; c.height = 820; const x = c.getContext('2d');
    x.drawImage(img, 0, 0, 1600, 820); x.fillStyle = 'rgba(21,19,26,0.10)'; x.fillRect(0, 0, 1600, 820);
    const T = { A: 'Attaque', P: 'Parade', W: 'Pouvoir' }, COL = { rat: K.RED, crapaud: K.GREEN, hibou: '#b8860b', serpent: K.BLUE };
    const wrap = (str, w, font) => { x.font = font; const out = []; let line = ''; str.split(' ').forEach(wd => { const t = line ? line + ' ' + wd : wd; if (x.measureText(t).width > w && line) { out.push(line); line = wd; } else line = t; }); if (line) out.push(line); return out; };
    pick.forEach(([cd, keys], i) => {
      const ox = 40 + i * 770, oy = 70;
      const one = document.createElement('canvas'); one.width = 384; one.height = 600; const fx = one.getContext('2d');
      window.inkUI.cardFace(fx, { id: cd.id, cls: cd.cls, cost: cd.cost, title: cd.name, type: T[cd.kind] || 'Parade', glyph: 'epee', text: cd.text.replace(/\{0\}|\{p\}/g, '4').replace(/\{1\}/g, '2') }, 3 + i);
      x.save(); x.globalAlpha = 0.25; x.fillStyle = K.INK; x.fillRect(ox + 12, oy + 14, 384 * 1.1, 600 * 1.1); x.restore();
      x.drawImage(one, ox, oy, 384 * 1.1, 600 * 1.1);
      let y = oy + 6; const bx = ox + 384 * 1.1 + 22, bw = 318;
      keys.forEach((k, j) => {
        const lines = wrap(k.text, bw - 36, '19px Georgia, serif'), h = 54 + lines.length * 25 + 14, r = K.rnd(31 + i * 7 + j);
        x.save(); x.globalAlpha = 0.22; x.fillStyle = K.INK; x.fillRect(bx + 6, y + 7, bw, h); x.restore();
        K.shape(x, r, [[bx, y], [bx + bw, y + 1], [bx + bw - 1, y + h], [bx + 1, y + h - 1]], K.CREAM, 4);
        const col = COL[k.classId] || K.INK;
        K.shape(x, r, [[bx + 4, y + 4], [bx + 12, y + 4], [bx + 12, y + h - 5], [bx + 4, y + h - 5]], col, 0);
        x.font = 'bold 23px Georgia, serif'; x.textAlign = 'left'; x.textBaseline = 'middle'; x.fillStyle = col; try { x.letterSpacing = '1.5px'; } catch (e) {}
        x.fillText(k.name.toUpperCase(), bx + 26, y + 28); try { x.letterSpacing = '0px'; } catch (e) {}
        K.line(x, r, [[bx + 26, y + 46], [bx + bw - 18, y + 46]], 2, K.INK, 0.4);
        x.font = '19px Georgia, serif'; x.fillStyle = K.INK; lines.forEach((l, n) => x.fillText(l, bx + 26, y + 66 + n * 25));
        y += h + 14;
      });
    });
    x.font = 'italic 21px Georgia, serif'; x.textAlign = 'center'; x.fillStyle = K.INK; x.fillText('Carte survolée : ses mots-clés s\'expliquent à côté. Même bulle au survol d\'une icône d\'état (Armure, Force, Brûlure…).', 800, 778);
    return c.toDataURL('image/png'); }, [paper, pick]);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64')); await b.close(); console.log('ok');
})();
