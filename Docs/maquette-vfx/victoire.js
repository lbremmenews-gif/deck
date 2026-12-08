// L'écran « Victoire » et son procès-verbal, refaits (retour de Loïc, 8 décembre : « trop laid, rends ça plus beau, vraiment, et plus clair »).
//   node victoire.js <dossier>            exporte les images pv_*.png (fond transparent) pour Unity/Assets/_Project/Art/UI
//   node victoire.js <dossier> maquette   ajoute maquette_victoire.png : l'écran entier, 1920 x 1080, pour juger la mise en page
// Les positions de la maquette sont celles de CombatScreen.Victory.cs (repère de la scène, 1920 x 1080).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const paperPath = path.resolve(__dirname, 'out/paper_0.png');
  const paper = fs.existsSync(paperPath) ? 'data:image/png;base64,' + fs.readFileSync(paperPath).toString('base64') : '';
  const files = await p.evaluate(async ([paper, mock]) => {
    const K = window.inkKit, U = window.inkUI, res = {};
    const { CREAM, RED, BLUE, YELLOW, GREEN, INK } = K;
    const SHEET = '#f8f2e0', PALE = '#f1dc9c', GREYINK = '#6e675b', DARKRED = '#8a2c22';
    const SERIF = '"DejaVu Serif", Georgia, serif';
    const rect = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]];
    const star4 = (c, r, x, y, k, col) => K.shape(c, r, [[x, y - 10 * k], [x + 3 * k, y - 3 * k], [x + 10 * k, y], [x + 3 * k, y + 3 * k], [x, y + 10 * k], [x - 3 * k, y + 3 * k], [x - 10 * k, y], [x - 3 * k, y - 3 * k]], col || YELLOW, 2.5);
    const cv = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
    const mk = (name, w, h, fn) => { const c = cv(w, h); fn(c.getContext('2d')); res[name] = c.toDataURL('image/png'); return c; };

    // ---------- les images ----------
    // la feuille du procès-verbal : papier clair, cerne d'encre, filet intérieur, une petite étoile à chaque coin
    const FW = 1360, FH = 520;
    const feuille = mk('pv_feuille', FW, FH, c => {
      const r = K.rnd(611);
      K.shape(c, r, rect(7, 7, FW - 14, FH - 14), SHEET, 6);
      K.shape(c, r, rect(22, 22, FW - 44, FH - 44), null, 1.8);
      [[22, 22], [FW - 22, 22], [22, FH - 22], [FW - 22, FH - 22]].forEach(q => { K.blob(c, r, q[0], q[1], 13, 13, SHEET, 0); star4(c, r, q[0], q[1], 1.0); });
    });
    // le tampon rouge « COMBAT N° k » (le texte est écrit par le jeu)
    const tampon = mk('pv_tampon', 250, 80, c => {
      const r = K.rnd(73); c.globalAlpha = 0.9;
      K.shape(c, r, rect(6, 6, 238, 68), null, 5); c.strokeStyle = RED;
      K.line(c, r, rect(6, 6, 238, 68).concat([[6, 6]]), 5, RED, 1.2); K.line(c, r, rect(15, 15, 220, 50).concat([[15, 15]]), 2, RED, 1);
    });
    // la bande claire sous la ligne du joueur qui regarde l'écran
    const toi = mk('pv_toi', 1300, 72, c => { const r = K.rnd(29); c.globalAlpha = 0.75; K.shape(c, r, rect(4, 5, 1292, 62), PALE, 0); });
    // une barre pleine, blanche (le jeu la teinte et l'étire) et son rail
    const barre = mk('pv_barre', 240, 18, c => { const r = K.rnd(17); K.shape(c, r, rect(2, 3, 236, 12), '#ffffff', 0); });
    // le billet plié que la Taupe glisse : papier, pliure, un point de cire rouge
    const billet = mk('pv_billet', 96, 68, c => {
      const r = K.rnd(41);
      K.shape(c, r, rect(8, 8, 80, 52), CREAM, 4);
      K.line(c, r, [[8, 8], [48, 36], [88, 8]], 2.5, INK, 0.6);
      K.blob(c, r, 48, 38, 8, 8, RED, 2.5);
    });
    // la bulle de la Taupe : un billet large, avec une pointe à gauche vers sa carte
    const BW = 980, BH = 200;
    const bulle = mk('pv_bulle', BW, BH, c => {
      const r = K.rnd(57);
      K.shape(c, r, [[40, 8], [BW - 8, 8], [BW - 8, BH - 8], [40, BH - 8], [40, 124], [8, 100], [40, 84]], SHEET, 5);
    });
    // un filet d'encre avec un losange au milieu, pour séparer
    const filet = mk('pv_filet', 600, 24, c => { const r = K.rnd(91); K.line(c, r, [[6, 12], [270, 12]], 2.5, INK, 0.8); K.line(c, r, [[330, 12], [594, 12]], 2.5, INK, 0.8); K.shape(c, r, [[300, 3], [312, 12], [300, 21], [288, 12]], YELLOW, 2.5); });

    if (!mock) return res;

    // ---------- la maquette de l'écran entier ----------
    const c = cv(1920, 1080), x = c.getContext('2d');
    if (paper) { const img = new Image(); img.src = paper; await img.decode(); x.drawImage(img, 0, 0, 1920, 1080); } else { x.fillStyle = '#e6dfcc'; x.fillRect(0, 0, 1920, 1080); }
    const T = (s, px, py, size, o) => { o = o || {}; x.save(); x.fillStyle = o.color || INK; x.textAlign = o.align || 'center'; x.textBaseline = 'middle'; x.font = (o.italic ? 'italic ' : '') + (o.plain ? '' : 'bold ') + size + 'px ' + SERIF; try { x.letterSpacing = (o.spacing || 0) + 'px'; } catch (e) {} if (o.rot) { x.translate(px, py); x.rotate(o.rot); x.fillText(s, 0, 0); } else x.fillText(s, px, py); x.restore(); };
    U.topBar(x, { cls: 'hibou', hp: 72, hpMax: 72, gold: 5, dime: 1, dimeMax: 36, room: 'epee', step: 3, chapter: 'PAS 3  ·  L\'ÉCHELLE', deck: 13, mates: [] });
    // le ruban
    const rr = K.rnd(511);
    U.at(x, 960 - 320, 120 - 38, 640 / 780, () => K.shape(x, rr, [[20, 10], [756, 10], [726, 42], [756, 74], [20, 74], [50, 42]], YELLOW, 6));
    T('VICTOIRE', 960, 121, 46, { spacing: 10 });
    T('Les anges retombent en papier. La vie perdue ne revient pas : seulement au Carole Hotel, par une fiole ou un événement.', 960, 188, 21, { italic: true, plain: true });
    U.glyph(x, 'coeur', 408, 122, 0.36, 7); T('282 / 288', 434, 112, 26, { align: 'left' }); T('vie de la table', 434, 139, 16, { align: 'left', italic: true, plain: true, color: GREYINK });
    K.blob(x, K.rnd(131), 1349, 122, 14, 14, YELLOW, 3.5); T('+5 PIÈCES', 1376, 123, 25, { align: 'left', spacing: 4 });

    // la feuille
    const SX = 280, SY = 220;
    x.save(); x.globalAlpha = 0.18; x.fillStyle = INK; x.fillRect(SX + 16, SY + 18, FW - 14, FH - 14); x.restore();
    x.drawImage(feuille, SX, SY);
    T('Procès-verbal', SX + 56, SY + 62, 40, { align: 'left' });
    T('ce que chacun a fait pendant ce combat', SX + 60, SY + 100, 20, { align: 'left', italic: true, plain: true, color: GREYINK });
    x.save(); x.translate(SX + FW - 190, SY + 70); x.rotate(-0.07); x.drawImage(tampon, -125, -40); x.restore();
    T('COMBAT N° 1', SX + FW - 190, SY + 70, 24, { color: RED, spacing: 3, rot: -0.07 });
    // colonnes
    const heads = [['epee', 'DÉGÂTS', RED, 'aux anges'], ['bouclier', 'AIDE', GREEN, 'donnée aux autres'], ['coeur', 'PV PERDUS', DARKRED, ''], ['main', 'CARTES', BLUE, 'jouées'], ['eclair', 'ÉNERGIE', YELLOW, 'non dépensée']];
    const nameW = 300, pisteW = 120, x0 = SX + 30, colW = (FW - 60 - nameW - pisteW) / heads.length;
    const headY = SY + 152, row0 = SY + 262, rowH = 58;
    heads.forEach((h, i) => {
      const cx = x0 + nameW + colW * (i + 0.5);
      if (h[0] === 'carte') U.at(x, cx, headY, 0.36, () => K.shape(x, K.rnd(7), rect(-28, -40, 56, 80), CREAM, 6));
      else U.glyph(x, h[0], cx, headY, 0.36, 7);
      T(h[1], cx, headY + 32, 17, { spacing: 2 });
      if (h[3]) T(h[3], cx, headY + 53, 15, { italic: true, plain: true, color: GREYINK });
    });
    const px = x0 + nameW + colW * heads.length + pisteW / 2;
    x.drawImage(billet, px - 25, headY - 18, 50, 35); T('PISTE', px, headY + 32, 17, { spacing: 2 });
    T('de la Taupe', px, headY + 53, 15, { italic: true, plain: true, color: GREYINK });
    K.line(x, K.rnd(3), [[x0 + 6, headY + 74], [SX + FW - 36, headY + 74]], 3, INK, 0.8);
    const rows = [['rat', 'Le Rat', [66, 0, 32, 21, 0]], ['crapaud', 'Le Crapaud', [25, 0, 49, 12, 3]], ['hibou', 'Toi', [75, 0, 15, 14, 3]], ['serpent', 'Le Serpent', [62, 0, 4, 15, 2]]];
    const maxs = heads.map((h, i) => Math.max(1, ...rows.map(r => r[2][i])));
    rows.forEach((r, i) => {
      const ry = row0 + i * rowH;
      if (r[1] === 'Toi') x.drawImage(toi, SX + 30, ry - 36);
      K.blob(x, K.rnd(60 + i), x0 + 46, ry, 23, 23, U.CLASS[r[0]], 4); U.classSign(x, K.rnd(61), r[0], x0 + 46, ry, 1.25);
      T(r[1], x0 + 86, ry, 27, { align: 'left' });
      r[2].forEach((v, k) => {
        const cx = x0 + nameW + colW * (k + 0.5);
        T(String(v), cx - 52, ry, 28, { align: 'right' });
        // la barre : à droite du nombre, longueur selon la plus grande valeur de la colonne
        x.save(); x.globalAlpha = 0.25; x.fillStyle = INK; x.fillRect(cx - 40, ry - 1, 110, 2); x.restore();
        if (v > 0) { const w = Math.max(8, 110 * v / maxs[k]); const t = cv(240, 18), tx = t.getContext('2d'); tx.drawImage(barre, 0, 0); tx.globalCompositeOperation = 'source-in'; tx.fillStyle = heads[k][2]; tx.fillRect(0, 0, 240, 18); x.drawImage(t, cx - 40, ry - 7, w, 14); }
      });
      if (i < rows.length - 1) { x.save(); x.globalAlpha = 0.35; x.fillStyle = GREYINK; x.fillRect(x0 + 6, ry + rowH / 2 - 1, FW - 72, 1.5); x.restore(); }
    });
    // le billet posé dans la colonne « piste », sur la ligne de celui qui l'a reçu
    x.save(); x.translate(px, row0); x.rotate(0.12); x.drawImage(billet, -36, -25, 72, 51); x.restore();

    // la Taupe et ce qu'elle a fait
    const one = cv(512, 800); window.drawCard('taupe', one.getContext('2d'), 'idle', 0.3, 0, 0);
    x.save(); x.translate(420, 884); x.rotate(-0.05); x.globalAlpha = 0.22; x.fillStyle = INK; x.fillRect(-75 + 8, -117 + 10, 150, 234); x.globalAlpha = 1; x.drawImage(one, -75, -117, 150, 234); x.restore();
    x.save(); x.globalAlpha = 0.16; x.fillStyle = INK; x.fillRect(530 + 48, 788 + 16, BW - 48, BH - 16); x.restore();
    x.drawImage(bulle, 530, 786);
    T('La Taupe a glissé une piste au Rat.', 600, 848, 31, { align: 'left' });
    T('À lui de la dire à voix haute… ou de mentir.', 600, 898, 23, { align: 'left', italic: true, plain: true });
    T('Ce qu\'il dira se vérifie sur le procès-verbal.', 600, 932, 23, { align: 'left', italic: true, plain: true });
    // la languette « suite »
    x.save(); x.translate(0, 950); U.edgeTab(x, K.rnd(951), 1, 0, RED, 'suite'); x.restore();
    T('suite', 1846, 1028, 19, { plain: true });
    res['maquette_victoire'] = c.toDataURL('image/png');
    return res;
  }, [paper, process.argv[3] === 'maquette']).catch(e => { console.log('ERR', e.message); return {}; });
  Object.keys(files).forEach(k => fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(files[k].split(',')[1], 'base64')));
  console.log(Object.keys(files).join(' '));
  await b.close();
})();
