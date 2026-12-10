// node facesheet.js <sortie.png> <cartes.json> [ids séparés par des virgules] [colonnes] : planche de cartes entières (cadre de classe + illustration + texte)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const all = JSON.parse(fs.readFileSync(process.argv[3], 'utf8')); const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'familiersanim.js', 'cardart.js', 'ui.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const have = await p.evaluate(() => window.cardArtNames), ids = process.argv[4] && process.argv[4] !== '-' ? process.argv[4].split(',') : have;
  const cards = ids.map(id => all.find(c => c.id === id)).filter(Boolean), cols = parseInt(process.argv[5] || '6', 10);
  const d = await p.evaluate(([cards, cols]) => { const k = 0.75, cw = 384 * k + 16, ch = 600 * k + 16, c = document.createElement('canvas'); c.width = cols * cw + 16; c.height = Math.ceil(cards.length / cols) * ch + 16; const x = c.getContext('2d'); x.fillStyle = '#cfc6ae'; x.fillRect(0, 0, c.width, c.height);
    const T = { A: 'Attaque', P: 'Parade', W: 'Pouvoir' };
    cards.forEach((cd, i) => { x.save(); x.translate(16 + (i % cols) * cw, 16 + Math.floor(i / cols) * ch); x.scale(k, k); window.inkUI.cardFace(x, { id: cd.id, cls: cd.cls, cost: cd.cost < 0 ? 'X' : cd.cost, title: cd.name, type: T[cd.kind] || 'Ruse', glyph: 'epee', text: cd.text.replace(/\{0\}|\{p\}/g, '6').replace(/\{1\}/g, '2') }, 3 + i); x.restore(); });
    return c.toDataURL('image/png'); }, [cards, cols]);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64')); await b.close(); console.log(cards.length + ' cartes');
})();
