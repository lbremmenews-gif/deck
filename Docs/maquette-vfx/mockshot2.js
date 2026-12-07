// node mockshot2.js <sortie.png> <hotel|tribunal|evenement>
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const d = await p.evaluate(async ([paper, what]) => { const img = new Image(); img.src = paper; await img.decode(); const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d'); if (what === 'titre2') window.drawTitleMock2(x, img); else if (what === 'souvenirs2') window.drawRewardMock(x, img, true); else if (what === 'fin2') window.drawOverMock(x, img, true); else if (what === 'evenement2' || what === 'tribunal2') window.drawEventMock2(x, img, what === 'tribunal2' ? 'tribunal' : 'evenement'); else if (what.indexOf('hotel2') === 0) window.drawHotelMock2(x, img, what.slice(7) || 'hall'); else if (what.indexOf('carte2') === 0) window.drawMapMock2(x, img, what.slice(7) || 'jardin'); else if (what === 'mode' || what === 'mode_table') window.drawModeMock(x, img, what === 'mode' ? 'partie' : 'table'); else if (what.indexOf('perso_') === 0) window.drawHeroMock(x, img, what.slice(6)); else if (what === 'combat') window.drawCombatMock2(x, img, { lecteur: 'Égalité parfaite. On tire au sort. Comme pour le reste.' }); else if (what === 'combat_possede') window.drawCombatMock2(x, img, { traitor: true }); else if (what === 'hotel') window.drawHotelMock(x, img); else if (what === 'fin') window.drawOverMock(x, img); else if (what === 'titre') window.drawTitleMock(x, img); else if (what === 'table') window.drawTableMock(x, img); else window.drawVoteMock(x, img, what); return c.toDataURL('image/png'); }, [paper, process.argv[3] || 'hotel']);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64')); await b.close();
})();
