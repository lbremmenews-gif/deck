// Reliques et fioles de la Collection rangées sur des étagères (24 décembre), comme un cabinet de curiosités.
//   etagere_niche 1768 x 186 : le mur peint d'une étagère (blanc cassé et losanges gris : Unity le teinte) ; etagere_planche 1816 x 52 : la planche ;
//   etagere_etiquette 424 x 154 (en double) : l'étiquette de papier pendue sous la planche ; etagere_drap 170 x 170 (en double) : une chose pas encore gagnée, sous son drap.
//   node etageres.js <Resources/Ui | -> [maquette.png [reliques | fioles [défilement en px [capture d'un onglet de la Collection]]]]
// Mêmes mesures que DrawItems (UI/CombatScreen.Shelves.cs, lues dans ce fichier) ; noms et textes : dotnet run --project Prototype/Sim -- objets.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto'), { execFileSync } = require('child_process');
const HERE = __dirname, UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
const b64 = f => 'data:image/' + (f.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(f).toString('base64');
(async () => {
  const [outU, preview, kind = 'reliques', scroll = '0', shot] = process.argv.slice(2), relic = kind !== 'fioles';
  const cs = path.join(UNITY, 'Scripts/UI/CombatScreen.Shelves.cs'), C = {};
  if (fs.existsSync(cs)) for (const m of fs.readFileSync(cs, 'utf8').matchAll(/\b(Sh\w+) = (-?[\d.]+)f/g)) C[m[1]] = +m[2];
  const ext = { paper: b64(path.join(HERE, 'outils/papier.png')) }; let items = [];
  if (preview) {
    const txt = execFileSync('dotnet', ['run', '--project', path.resolve(HERE, '../../Prototype/Sim'), '-c', 'Release', '--', 'objets'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] });
    items = txt.split('\n').map(l => l.split('|')).filter(l => l[0] === (relic ? 'relique' : 'fiole'));
    items.forEach(i => { const f = path.join(UNITY, 'Resources', relic ? 'Relics' : 'Fioles', i[1] + '.png'); if (fs.existsSync(f)) ext['o_' + i[1]] = b64(f); else console.log('introuvable :', i[1]); });
    if (shot) ext.shot = b64(shot);
  }
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }), p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  const F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  await p.setContent('<style>' + Object.entries(F).map(([k, f]) => `@font-face{font-family:"${k}";src:url(data:font/ttf;base64,${fs.readFileSync(path.join(UNITY, 'Art/Fonts', f)).toString('base64')})}`).join('') + '</style>');
  await p.evaluate(async n => { await Promise.all(n.map(x => document.fonts.load('30px "' + x + '"'))); }, Object.keys(F));
  await p.addScriptTag({ path: path.join(HERE, 'cards.js') });
  const files = await p.evaluate(async ({ ext, items, relic, scroll, C, wantPreview }) => {
    const K = window.inkKit, { INK, RED } = K, im = {}, res = {}, box = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]];
    for (const k in ext) { const i = new Image(); i.src = ext[k]; await i.decode(); im[k] = i; }
    const mk = (name, w, h, s, fn) => { const c = document.createElement('canvas'); c.width = w * s; c.height = h * s; const x = c.getContext('2d'); x.scale(s, s); fn(x); res[name] = c; };
    mk('etagere_niche', 1768, 186, 1, c => {
      const e = box(4, 4, 1760, 178); K.setAmp(1.8); K.shape(c, K.rnd(9501), e, '#ffffff', 0);
      c.save(); K.wobblyPath(c, e, K.rnd(9501), 1.8, true); c.clip();
      const r = K.rnd(9502); c.strokeStyle = 'rgba(60,40,20,0.13)'; c.lineWidth = 2.2;                       // papier peint : des losanges, un point au milieu
      for (let i = -1; i < 40; i++) for (let j = -1; j < 5; j++) { const x = i * 46 + (j % 2 ? 23 : 0), y = j * 46 + 8, q = () => (r() - 0.5) * 3; c.beginPath(); c.moveTo(x + q(), y - 15 + q()); c.lineTo(x + 10 + q(), y + q()); c.lineTo(x + q(), y + 15 + q()); c.lineTo(x - 10 + q(), y + q()); c.closePath(); c.stroke(); }
      const g = c.createLinearGradient(0, 0, 0, 186); g.addColorStop(0, 'rgba(40,24,10,0.34)'); g.addColorStop(0.22, 'rgba(40,24,10,0.05)'); g.addColorStop(0.75, 'rgba(40,24,10,0)'); g.addColorStop(1, 'rgba(40,24,10,0.2)'); c.fillStyle = g; c.fillRect(0, 0, 1768, 186);
      c.restore(); K.shape(c, K.rnd(9501), e, null, 5); K.setAmp(2.2);
    });
    mk('etagere_planche', 1816, 52, 1, c => {
      K.setAmp(1.8); const e = box(5, 5, 1806, 28);
      c.save(); c.shadowColor = 'rgba(40,24,10,0.5)'; c.shadowBlur = 9; c.shadowOffsetY = 8; K.shape(c, K.rnd(9503), e, '#a9713c', 0); c.restore();
      c.save(); K.wobblyPath(c, e, K.rnd(9503), 1.8, true); c.clip(); c.fillStyle = '#c98f4e'; c.fillRect(0, 0, 1816, 14);                        // le dessus prend la lumière
      const r = K.rnd(9504); c.strokeStyle = 'rgba(40,20,8,0.45)'; c.lineWidth = 1.6; for (let i = 0; i < 46; i++) { const x = r() * 1780, y = 17 + r() * 13, l = 24 + r() * 80; c.beginPath(); c.moveTo(x, y); c.quadraticCurveTo(x + l / 2, y + (r() - 0.5) * 5, x + l, y); c.stroke(); }
      c.restore(); K.shape(c, K.rnd(9503), e, null, 4.5); [28, 908, 1788].forEach((x, i) => K.blob(c, K.rnd(9505 + i), x, 23, 4, 4, INK, 0)); K.setAmp(2.2);
    });
    mk('etagere_etiquette', 424, 154, 2, c => {
      K.setAmp(1.4); const e = box(6, 14, 412, 132);
      c.save(); c.shadowColor = 'rgba(40,24,10,0.32)'; c.shadowBlur = 8; c.shadowOffsetY = 5; K.shape(c, K.rnd(9510), e, '#f5ecd3', 0); c.restore();
      K.shape(c, K.rnd(9510), e, '#f5ecd3', 3); [34, 390].forEach((x, i) => { K.line(c, K.rnd(9511 + i), [[x, 0], [x, 24]], 2.4, INK, 1); K.blob(c, K.rnd(9513 + i), x, 25, 4.5, 4.5, RED, 2.4); }); K.setAmp(2.2);
    });
    mk('etagere_drap', 170, 170, 2, c => {
      K.setAmp(1.6); const pts = [[24, 158], [34, 112], [40, 66], [58, 34], [84, 24], [112, 33], [130, 62], [136, 110], [147, 158], [128, 150], [112, 160], [92, 151], [72, 160], [50, 150]];
      K.shape(c, K.rnd(9520), pts, '#ded5c2', 5); [[[60, 60], [54, 106], [50, 142]], [[86, 48], [90, 100], [92, 142]], [[112, 58], [120, 104], [127, 142]]].forEach((l, i) => K.line(c, K.rnd(9521 + i), l, 2.6, 'rgba(21,19,26,0.55)', 1.4)); K.setAmp(2.2);
    });
    if (wantPreview && C.ShStep) mk('apercu', 1920, 1080, 1, x => {
      x.fillStyle = '#efe0b8'; x.fillRect(0, 0, 1920, 1080); if (im.shot) x.drawImage(im.shot, 0, 0, 1920, 1080); x.drawImage(im.paper, 60, 210, 1800, 860, 0, 192, 1920, 888); x.fillStyle = 'rgba(247,232,196,0.5)'; x.fillRect(0, 192, 1920, 888);
      x.save(); x.beginPath(); x.rect(0, 196, 1920, 884); x.clip(); x.translate(0, 196 - scroll);
      const put = (i, px, py, w, h) => i && x.drawImage(i, px, py, w, h), font = (s, f) => x.font = s + 'px "' + f + '"'; x.textAlign = 'center'; x.textBaseline = 'middle';
      const wrap = (s, w) => { const out = []; let l = ''; for (const q of s.split(' ')) { const t = l ? l + ' ' + q : q; if (x.measureText(t).width > w && l) { out.push(l); l = q; } else l = t; } out.push(l); return out; };
      const tint = document.createElement('canvas'); tint.width = 1768; tint.height = 186; const t = tint.getContext('2d'); t.drawImage(res.etagere_niche, 0, 0); t.globalCompositeOperation = 'multiply'; t.fillStyle = relic ? '#dba380' : '#a9c2a0'; t.fillRect(0, 0, 1768, 186); t.globalCompositeOperation = 'destination-in'; t.drawImage(res.etagere_niche, 0, 0);
      const rows = Math.ceil(items.length / 4);
      for (let r = 0; r < rows; r++) { const y = C.ShTop + r * C.ShStep; put(tint, 76, y, 1768, C.ShNicheH); put(res.etagere_planche, 52, y + C.ShPlankY, 1816, 52); }
      items.forEach((it, i) => {
        const cx = 76 + 442 * (i % 4) + 221, y = C.ShTop + Math.floor(i / 4) * C.ShStep, shut = i === items.length - 1; const S = C.ShIcon;
        if (shut) put(res.etagere_drap, cx - S / 2, y + C.ShFoot - S * 0.94, S, S); else put(im['o_' + it[1]], cx - S / 2, y + C.ShFoot - S * 0.94, S, S);
        put(res.etagere_etiquette, cx - 212, y + C.ShTagY, 424, C.ShTagH);
        x.fillStyle = INK; font(25, 'SerifB'); let s = 25; while (x.measureText(it[2]).width > 350) font(--s, 'SerifB'); x.fillText(shut ? 'Page V du Livre' : it[2], cx, y + C.ShTagY + 40);
        s = 21; let L; do { font(s, 'Serif'); L = wrap(shut ? 'Une relique à gagner.' : it[3], 384); if (L.length * s * 1.17 <= 82) break; s -= 0.5; } while (s > 13); L.forEach((l, q) => x.fillText(l, cx, y + C.ShTagY + 97 + (q - (L.length - 1) / 2) * s * 1.17));
      });
      x.restore();
    });
    return Object.fromEntries(Object.entries(res).map(([k, c]) => [k, c.toDataURL('image/png')]));
  }, { ext, items, relic, scroll: +scroll, C, wantPreview: !!preview });
  await b.close();
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    if (outU === '-') continue;
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
})();
