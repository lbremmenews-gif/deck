// node framesheet.js <sortie.png> : les cartes des quatre classes côte à côte, en grand puis en éventail comme dans la main
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const d = await p.evaluate(async (paper) => { const img = new Image(); img.src = paper; await img.decode(); const U = window.inkUI;
    const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d'); x.drawImage(img, 0, 0, 1920, 1080);
    const cards = [
      { cls: 'crapaud', cost: 1, title: 'Coup de tête', type: 'Attaque', glyph: 'epee', text: '8 dégâts. Entaille 1.' },
      { cls: 'rat', cost: 0, title: 'Babiole', type: 'Attaque', glyph: 'epee', text: '4 dégâts. Mue.' },
      { cls: 'hibou', cost: 1, title: 'Confession', type: 'Ruse', glyph: 'oeil', text: 'Un allié gagne 6 Armure. Aveu.' },
      { cls: 'serpent', cost: 2, title: 'Morsure', type: 'Attaque', glyph: 'croc', text: '10 dégâts. Brûlure 3.' },
      { cls: 'neutre', cost: 2, title: 'Vieille relique', type: 'Pouvoir', glyph: 'couronne', text: 'Au début de ton tour, 2 Armure.' },
      { cls: 'malediction', cost: 1, title: 'Doute', type: 'Malédiction', glyph: 'crane', text: 'Injouable. Reste en main.' } ];
    const face = document.createElement('canvas'); face.width = 384; face.height = 600; const fx = face.getContext('2d');
    cards.forEach((d, i) => { fx.clearRect(0, 0, 384, 600); U.cardFace(fx, d, 13 + i); x.drawImage(face, 40 + i * 314, 40, 300, 469); });
    // en éventail, comme dans la main : on ne voit que le haut
    const hand = [0, 0, 1, 1, 2, 2, 3, 3, 4, 5];
    hand.forEach((k, i) => { fx.clearRect(0, 0, 384, 600); U.cardFace(fx, cards[k], 30 + i); x.save(); x.translate(330 + i * 140 + 100, 830 + Math.abs(i - 4.5) * 9 + 156); x.rotate((i - 4.5) * 0.035); x.drawImage(face, -100, -156, 200, 312); x.restore(); });
    return c.toDataURL('image/png'); }, paper);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64')); await b.close();
})();
