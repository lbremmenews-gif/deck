// node fontmock.js <sortie.png> <dossier des polices> : essais de polices médiévales sur de vraies cartes (cadre + illustration du jeu).
// Chaque ligne est un jeu de polices : titre (avec sa lettrine rouge), bandeau du genre, texte de l'effet, coût.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const dir = process.argv[3];
const FONTS = {
  GrenzeR: 'Grenze-Regular.ttf', GrenzeM: 'Grenze-Medium.ttf', GrenzeS: 'Grenze-SemiBold.ttf', GrenzeB: 'Grenze-Bold.ttf',
  GotM: 'GrenzeGotisch-Medium.ttf', GotS: 'GrenzeGotisch-SemiBold.ttf', GotB: 'GrenzeGotisch-Bold.ttf', GotK: 'GrenzeGotisch-Black.ttf',
  TexR: 'Texturina-Regular.ttf', TexM: 'Texturina-Medium.ttf', TexB: 'Texturina-Bold.ttf',
  MelT: 'MelchisedecTexte-Medium.ttf', MelB: 'MelchisedecTexte-Bold.ttf', MelTitre: 'MelchisedecTitre-SemiBold.ttf',
  Cook: 'UnifrakturCook-Bold.ttf', Mag: 'UnifrakturMaguntia-Book.ttf', Uncial: 'UncialAntiqua-Regular.ttf', AlmB: 'Almendra-Bold.ttf', Fell: 'IMFeENrm28P.ttf', Pirata: 'PirataOne-Regular.ttf', Eagle: 'EagleLake-Regular.ttf', MedSharp: 'MedievalSharp.ttf'
};
const SETS = JSON.parse(process.argv[4] || 'null') || [
  { label: 'A', title: 'GotS', init: 'GotB', type: 'GrenzeS', body: 'GrenzeM', cost: 'GrenzeB' },
  { label: 'B', title: 'Cook', init: 'Mag', type: 'TexM', body: 'TexM', cost: 'TexB' },
  { label: 'C', title: 'Uncial', init: 'Uncial', type: 'GrenzeS', body: 'GrenzeM', cost: 'GrenzeB' }
];
// 5e argument : un fichier JSON de cartes ({ id, cls, cost, name ou title, type ou kind, text }) ; 6e : nombre de colonnes (grille, premier jeu de polices seulement)
const CARD_FILE = process.argv[5], COLS = parseInt(process.argv[6] || '0', 10);
const KIND = { A: 'Attaque', P: 'Parade', W: 'Pouvoir' };
const DEFAULT_CARDS = [
  { id: 'croche_patte', cls: 'rat', cost: 0, title: 'Croche-Patte', type: 'Attaque', text: '3 dégâts. Affaibli 1.' },
  { id: 'entourloupe', cls: 'rat', cost: 1, title: 'Entourloupe', type: 'Parade', text: 'Pioche 3. Défausse 1.' },
  { id: 'faux_jumeau', cls: 'rat', cost: 1, title: 'Faux Jumeau', type: 'Parade', text: 'Copie une carte de ta main (ni une copie, ni une carte qui copie). La copie coûte 0 et disparaît à la fin du tour.' },
  { id: 'langue_collante', cls: 'crapaud', cost: 2, title: 'Langue Collante', type: 'Attaque', text: 'Attire un ange : 9 dégâts, et il te frappe en premier.' },
  { id: 'longue_veille', cls: 'hibou', cost: 1, title: 'Longue Veille', type: 'Pouvoir', text: 'Au début de ton tour, allume un cierge blanc.' }
];
const CARDS = CARD_FILE ? JSON.parse(fs.readFileSync(CARD_FILE, 'utf8')).map(c => ({ id: c.id, cls: c.cls, cost: c.cost < 0 ? 'X' : c.cost, title: c.title || c.name, type: c.type || KIND[c.kind] || 'Ruse', text: c.text })) : DEFAULT_CARDS;
(async () => {
  const b = await chromium.launch(); const p = await b.newPage({ deviceScaleFactor: 1 });
  p.on('pageerror', e => console.log('ERR', e.message));
  let css = '';
  const find = f => { for (const d of fs.readdirSync(dir)) { const q = path.join(dir, d); if (fs.statSync(q).isDirectory()) { if (fs.existsSync(path.join(q, f))) return path.join(q, f); } else if (d === f) return q; } return null; };
  for (const k in FONTS) { const f = find(FONTS[k]); if (!f) { console.log('police absente', FONTS[k]); continue; } css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(f).toString('base64') + ');}\n'; }
  await p.setContent('<html><head><style>' + css + '</style></head><body></body></html>');
  for (const f of ['cards.js', 'cardart.js', 'ui.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(FONTS));
  const d = await p.evaluate(([SETS, CARDS, COLS]) => {
    const K = window.inkKit, U = window.inkUI, INK = K.INK, RED = K.RED;
    if (COLS > 0) SETS = SETS.slice(0, 1);
    const k = 1.0, cw = 384 * k + 24, ch = 600 * k + 24, left = COLS > 0 ? 12 : 70, perRow = COLS > 0 ? COLS : CARDS.length, rowsN = COLS > 0 ? Math.ceil(CARDS.length / COLS) : SETS.length;
    const c = document.createElement('canvas'); c.width = left + perRow * cw + 12; c.height = rowsN * ch + 12; const x = c.getContext('2d');
    x.fillStyle = '#cfc6ae'; x.fillRect(0, 0, c.width, c.height);
    const fit = (str, font, size, max, spacing) => { let s = size; x.font = s + 'px "' + font + '"'; try { x.letterSpacing = (spacing || 0) + 'px'; } catch (e) {} while (x.measureText(str).width > max && s > 8) { s -= 1; x.font = s + 'px "' + font + '"'; } return s; };
    function title(str, cx, cy, size, max, S) {
      // la lettrine : la première lettre, plus grande, en rouge, cernée d'encre ; le reste du nom en noir
      const first = str[0], rest = str.slice(1), kI = S.initK || 1.55;
      let s = size + 1, wI, wR;
      do { s -= 1; x.font = (s * kI) + 'px "' + S.init + '"'; wI = x.measureText(first).width; x.font = s + 'px "' + S.title + '"'; wR = x.measureText(rest).width; } while ((S.box ? (S.box === true ? 46 : S.box) + 7 : wI + 2) + wR > max && s > 10);
      x.save(); x.textAlign = 'left'; x.textBaseline = 'alphabetic'; const base = cy + s * 0.34;
      if (S.plainTitle) {
        // le nom en entier dans l'écriture des titres, sans lettrine (retour de Loïc : « j'aime pas dans le titre »)
        let ps = size + 1, pw; do { ps -= 1; x.font = ps + 'px "' + S.title + '"'; pw = x.measureText(str).width; } while (pw > max && ps > 10);
        x.fillStyle = INK; x.fillText(str, cx - pw / 2, cy + ps * 0.34);
      } else if (S.box) {
        // la lettrine dans son carré enluminé : fond rouge, lettre crème, quatre points d'or
        const bs = S.box === true ? 46 : S.box, gap = 7, tot = bs + gap + wR, x0 = cx - tot / 2, r = K.rnd(str.length * 7 + 3);
        K.shape(x, r, [[x0, cy - bs / 2], [x0 + bs, cy - bs / 2], [x0 + bs, cy + bs / 2], [x0, cy + bs / 2]], RED, 3.5);
        [[5, 5], [bs - 5, 5], [5, bs - 5], [bs - 5, bs - 5]].forEach(q => K.blob(x, r, x0 + q[0], cy - bs / 2 + q[1], 2.2, 2.2, K.YELLOW, 0));
        const fs2 = bs * 0.92; x.font = fs2 + 'px "' + S.init + '"'; const wi = x.measureText(first).width; x.fillStyle = K.CREAM; x.lineWidth = 2.5; x.strokeStyle = INK; x.lineJoin = 'round';
        x.strokeText(first, x0 + (bs - wi) / 2, cy + fs2 * 0.31); x.fillText(first, x0 + (bs - wi) / 2, cy + fs2 * 0.31);
        x.font = s + 'px "' + S.title + '"'; x.fillStyle = INK; x.fillText(rest, x0 + bs + gap, base);
      } else {
        const x0 = cx - (wI + wR + 2) / 2;
        x.font = (s * kI) + 'px "' + S.init + '"'; x.lineWidth = 3; x.strokeStyle = INK; x.lineJoin = 'round'; x.strokeText(first, x0, base + s * 0.08); x.fillStyle = RED; x.fillText(first, x0, base + s * 0.08);
        x.font = s + 'px "' + S.title + '"'; x.fillStyle = INK; x.fillText(rest, x0 + wI + 2, base);
      }
      x.restore();
    }
    function body(str, cx, cy, size, maxW, lh, S) {
      x.save(); x.fillStyle = INK; x.textBaseline = 'alphabetic';
      const words = str.split(' '); let lines = [];
      const lead = /^[A-ZÀ-Ý]/.test(str);   // une lettrine seulement si le texte commence par une majuscule
      const W = t => { x.font = size + 'px "' + S.body + '"'; return x.measureText(t).width; };
      // un texte long rapetisse jusqu'à tenir dans le cartouche (comme dans le jeu)
      const k0 = lh / size;
      for (;;) { lines = []; let cur = ''; words.forEach(w => { const t = cur ? cur + ' ' + w : w; if (W(t) > maxW - (lines.length === 0 && lead ? size * 0.5 : 0) && cur) { lines.push(cur); cur = w; } else cur = t; }); if (cur) lines.push(cur);
        if (lines.length * size * k0 <= 214 || size <= 15) break; size -= 1; }
      lh = size * k0; x.font = size + 'px "' + S.body + '"';
      lines.forEach((l, i) => {
        const y = cy + (i - (lines.length - 1) / 2) * lh + size * 0.34;
        if (i === 0 && lead) {
          const f = l[0], r = l.slice(1); x.font = (size * 1.7) + 'px "' + S.init + '"'; const wf = x.measureText(f).width; const wr = W(r); const x0 = cx - (wf + wr) / 2;
          x.textAlign = 'left'; x.font = (size * 1.7) + 'px "' + S.init + '"'; x.fillStyle = RED; x.fillText(f, x0, y + size * 0.1); x.font = size + 'px "' + S.body + '"'; x.fillStyle = INK; x.fillText(r, x0 + wf + 1, y);
        } else { x.textAlign = 'center'; x.font = size + 'px "' + S.body + '"'; x.fillStyle = INK; x.fillText(l, cx, y); }
      });
      x.restore();
    }
    SETS.forEach((S, row) => {
      if (!COLS) { x.fillStyle = INK; x.font = 'bold 44px Georgia'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(S.label, left / 2, 12 + row * ch + 300 * k); }
      CARDS.forEach((cd, i) => {
        x.save(); x.translate(left + (COLS > 0 ? i % COLS : i) * cw, 12 + (COLS > 0 ? Math.floor(i / COLS) : row) * ch); x.scale(k, k);
        U.cardFrame(x, cd.cls, 3 + i);
        x.save(); x.translate(30, 80); window.drawCardArt(x, cd.id); x.restore(); K.shape(x, K.rnd(8 + i), [[112, 288], [272, 288], [272, 324], [112, 324]], K.CREAM, 4);
        // le coût
        x.save(); x.font = (S.costSize || 46) + 'px "' + S.cost + '"'; x.fillStyle = INK; x.textAlign = 'center'; x.textBaseline = 'alphabetic'; x.fillText(String(cd.cost), 48, 49 + (S.costSize || 46) * 0.33); x.restore();
        title(cd.title, 222, 46, S.titleSize || 36, 250, S);
        // le bandeau du genre
        x.save(); const ty = S.typeCaps === false ? cd.type : cd.type.toUpperCase(); const ts = fit(ty, S.type, S.typeSize || 17, 150, S.typeSpacing === undefined ? 3 : S.typeSpacing); x.fillStyle = INK; x.textAlign = 'center'; x.textBaseline = 'alphabetic'; x.fillText(ty, 192, 307 + ts * 0.34); x.restore(); try { x.letterSpacing = '0px'; } catch (e) {}
        body(cd.text, 192, 454, S.bodySize || 27, 300, S.bodyLh || 33, S);
        x.restore();
      });
    });
    return c.toDataURL('image/png');
  }, [SETS, CARDS, COLS]);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64'));
  await b.close(); console.log('ok');
})();
