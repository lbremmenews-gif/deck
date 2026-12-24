// Le carton du bazar de Salem (24 décembre) : l'article survolé, en grand, au lieu de tous les articles expliqués en petit.
//   node bazar.js <maquette.png> <capture du bazar 1920x1080> <vignette: nom d'image> <nom> <phrase (| = à la ligne)> [<état> <dessous> <encre>]
// Mêmes mesures que UI/CombatScreen.ShopCounter.cs (Sc…), lues dans ce fichier. Seul le carton est redessiné, le reste vient de la capture.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const UNITY = path.resolve(__dirname, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64');
const find = n => ['Resources/Ui', 'Art/UI', 'Resources/Fioles'].map(d => path.join(UNITY, d, n + '.png')).find(f => fs.existsSync(f));
(async () => {
  const [out, shot, pic, name, line, head = '', sub = '', ink = '#c2412b'] = process.argv.slice(2), C = {};
  for (const m of fs.readFileSync(path.join(UNITY, 'Scripts/UI/CombatScreen.ShopCounter.cs'), 'utf8').matchAll(/\b(Sc\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const X = 722 - C.ScW / 2, Y = C.ScY - C.ScH / 2, font = (n, f) => `@font-face{font-family:${n};src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`;
  const at = (cx, cy, w, h, css, html) => `<div style="position:absolute;left:${cx - w / 2}px;top:${cy - h / 2}px;width:${w}px;height:${h}px;${css}">${html}</div>`;
  const mid = 'display:flex;align-items:center;white-space:nowrap;', low = line.length < 48 && !line.includes('|') ? 14 : 0, wide = head ? C.ScTextW : C.ScW - C.ScTextX - 60;
  const html = `<style>${font('S', 'DejaVuSerif.ttf')}${font('SB', 'DejaVuSerif-Bold.ttf')}body{margin:0;width:1920px;height:1080px;position:relative;background:url(${b64(shot)});color:#15131a}</style>
  <div style="position:absolute;left:${X}px;top:${Y}px;width:${C.ScW}px;height:${C.ScH}px"><img src="${b64(find('carton_aide'))}" style="position:absolute;width:100%;height:100%">
  ${at(C.ScPicX, C.ScH / 2, C.ScPicS, C.ScPicS, '', `<img src="${b64(find(pic))}" style="width:100%;height:100%;object-fit:contain">`)}
  ${at(C.ScTextX + C.ScTextW / 2, C.ScNameY + low, C.ScTextW, 46, mid + 'font:34px SB', name)}
  ${at(C.ScTextX + wide / 2, C.ScDescY + low, wide, 70, 'font:23px/31px S', line.replace(/\|/g, '<br>'))}
  ${head ? at(C.ScRuleX, C.ScH / 2, 3, C.ScH - 64, 'background:#15131a47', '') + at(C.ScBuyX, C.ScH / 2 - (sub ? 18 : 0), C.ScBuyW, 36, mid + `justify-content:center;font:26px SB;color:${ink}`, head) + at(C.ScBuyX, C.ScH / 2 + 20, C.ScBuyW, 30, mid + 'justify-content:center;font:20px S', sub) : ''}</div>`;
  const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 1920, height: 1080 } });
  await p.setContent(html); await p.evaluate(() => document.fonts.ready); await p.screenshot({ path: out }); await b.close();
})();
