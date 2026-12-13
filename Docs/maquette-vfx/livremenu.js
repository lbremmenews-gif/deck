// Le menu principal est le Livre (demande de Loïc, 12 décembre : « je voudrais que l'écran du menu principal soit le livre, qu'on clique
// sur l'œil pour ouvrir le livre et qu'on choisisse si on veut jouer seul ou à plusieurs »). Le livre est celui des films (cinematiques/
// livre.js : couverture bleue, double filet d'or, coins d'or à clou rouge, soleil, œil rouge au milieu, MELCHISEDEC en or).
// Puis, le soir du 12 : « quand on clique sur l'œil il faut qu'il s'ouvre comme un livre pour arriver sur le menu ». Le livre fermé a donc
// la taille d'UNE page du livre ouvert : sa couverture est la moitié droite du cadre (de x 960 à 1908, de y 12 à 1068), elle tourne autour
// du dos (x 960) et se pose à gauche, où son revers devient la page de gauche.
//   node livremenu.js <dossier Resources d'Unity> [dossier des maquettes]
// Écrit : Decors/menu_table.jpg (la table où le livre est posé, 1920 x 1080), Ui/livre_couverture.png (le plat de la couverture, 948 x 1056,
// fond transparent, l'œil sans sa pupille : elle est vivante dans le jeu), Ui/livre_tranche.png (l'épaisseur du livre fermé : le bloc des
// pages et le carton du dessous qui dépassent à droite et en bas, 980 x 1096, posée au même coin que la couverture), Ui/livre_pupille.png
// (160 x 160), Decors/livre_ouvert.png (le cadre du livre ouvert, 1920 x 1080, transparent au milieu : il se pose sur l'image de l'écran de
// démarrage, qui devient sa double page).
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
const HERE = __dirname, OUT = process.argv[2], MOCKS = process.argv[3];
if (!OUT) { console.log('usage : node livremenu.js <Resources> [maquettes]'); process.exit(1); }

function kit() {
  const K = window.inkKit, P = window.PEINTURE || window.P, TAU = Math.PI * 2;
  const INK = '#15131a', CREAM = '#efe4c8', RED = '#c2412b', BLUE = '#2b4f8f', DEEP = '#23407a', GOLD = '#e0ac35', PAGE = '#f3ead3', EDGE = '#e4d9bd';
  const mk = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; if (draw) draw(c.getContext('2d')); return c; };
  const sh = (x, r, pts, fill, lw, col, amp) => { K.wobblyPath(x, pts, r, amp === undefined ? 1.6 : amp, true); if (fill) { x.fillStyle = fill; x.fill(); } if (lw) { x.lineWidth = lw; x.strokeStyle = col || INK; x.lineJoin = 'round'; x.lineCap = 'round'; x.stroke(); } };
  const ln = (x, r, pts, lw, col, amp) => K.line(x, r, pts, lw, col || INK, amp === undefined ? 1.2 : amp);
  const rect = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];
  const circ = (cx, cy, rx, ry, n) => K.ellipsePts(cx, cy, rx, ry === undefined ? rx : ry, n || 40);
  const grain = (x, w, h, a) => { if (window.__papier) { x.save(); x.globalCompositeOperation = 'overlay'; x.globalAlpha = a; x.drawImage(window.__papier, 0, 0, w, h); x.restore(); } };

  // ---------- la table : des planches sombres, une flaque de lumière chaude où le livre est posé
  function table() {
    const W = 1920, H = 1080;
    return mk(W, H, x => {
      const r = K.rnd(8123);
      x.fillStyle = '#2a1d17'; x.fillRect(0, 0, W, H);
      // les planches, en long, chacune sa teinte et ses veines
      let y = -20; let i = 0;
      while (y < H) {
        const h = 150 + r() * 70, t = 0.5 + r() * 0.5;
        x.fillStyle = 'rgb(' + Math.round(50 + t * 22) + ',' + Math.round(33 + t * 14) + ',' + Math.round(25 + t * 9) + ')'; x.fillRect(0, y, W, h);
        x.save(); x.beginPath(); x.rect(0, y, W, h); x.clip();
        for (let k = 0; k < 16; k++) { x.globalAlpha = 0.07 + r() * 0.12; const vy = y + r() * h, bend = (r() - 0.5) * 30; ln(x, r, [[-10, vy], [W * 0.3, vy + bend * 0.4], [W * 0.62, vy + bend], [W + 10, vy + bend * 0.3]], 1 + r() * 2.4, r() < 0.5 ? '#150d0a' : '#7a5236', 2.5); }
        if (r() < 0.7) { const kx = 200 + r() * 1500, ky = y + h * (0.3 + r() * 0.4); x.globalAlpha = 0.3; for (let q = 0; q < 4; q++) sh(x, r, circ(kx, ky, 26 - q * 6, 12 - q * 2.6, 18), null, 1.6, '#150d0a', 1.4); }
        x.restore();
        x.save(); x.globalAlpha = 0.75; ln(x, r, [[-10, y], [W * 0.5, y + (r() - 0.5) * 3], [W + 10, y]], 4.5, '#120b09', 0.8); x.globalAlpha = 0.14; ln(x, r, [[-10, y + 4], [W + 10, y + 4]], 1.6, '#b98a5a', 0.6); x.restore();
        // un joint de planche et deux clous
        const jx = 180 + r() * 1560; x.save(); x.globalAlpha = 0.6; ln(x, r, [[jx, y + 2], [jx + 3, y + h - 2]], 3, '#120b09', 0.6); x.globalAlpha = 0.55; [-22, 22].forEach(d => { x.fillStyle = '#0e0908'; x.beginPath(); x.arc(jx + d, y + 26, 4.5, 0, TAU); x.arc(jx + d, y + h - 26, 4.5, 0, TAU); x.fill(); }); x.restore();
        y += h; i++;
      }
      // la lumière : une bougie hors champ, en haut à gauche ; le livre est dans sa flaque
      const g = x.createRadialGradient(820, 470, 80, 900, 520, 1150); g.addColorStop(0, 'rgba(255,196,120,0.30)'); g.addColorStop(0.45, 'rgba(255,170,90,0.10)'); g.addColorStop(1, 'rgba(255,150,70,0)');
      x.save(); x.globalCompositeOperation = 'screen'; x.fillStyle = g; x.fillRect(0, 0, W, H); x.restore();
      const v = x.createRadialGradient(960, 540, 420, 960, 540, 1250); v.addColorStop(0, 'rgba(8,5,8,0)'); v.addColorStop(1, 'rgba(8,5,8,0.78)'); x.fillStyle = v; x.fillRect(0, 0, W, H);
      grain(x, W, H, 0.5);
    });
  }

  // ---------- la couverture, comme dans les films, à la taille d'une page du livre ouvert
  // FACE : le plat (948 x 1056 ; son coin haut gauche est au point (960, 12) du livre ouvert : le dos est son bord gauche) ; ex, ey : le centre
  // de l'œil sur le plat ; sun : le rayon du soleil (là où l'on peut cliquer) ; TR : la tranche, posée au même coin.
  const FACE = { W: 948, H: 1056, ex: 489, ey: 446, sun: 236, k: 0.88, title: 56 };
  const TR = { W: 980, H: 1096 };
  function coverArt(x, r, x0, y0, x1, y1, ex, ey, o) {
    o = o || {};
    const w = x1 - x0, h = y1 - y0, k = o.k || 1;
    sh(x, r, rect(x0, y0, x1, y1), BLUE, 0, null, 2);
    // le cuir : plus sombre vers les bords, un peu de matière
    x.save(); K.wobblyPath(x, rect(x0, y0, x1, y1), K.rnd(5), 2, true); x.clip();
    const g = x.createRadialGradient(ex, ey, 120, ex, ey, Math.max(w, h) * 0.75); g.addColorStop(0, 'rgba(120,160,230,0.22)'); g.addColorStop(0.5, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(8,10,30,0.45)'); x.fillStyle = g; x.fillRect(x0, y0, w, h);
    if (window.__papier) { x.globalCompositeOperation = 'overlay'; x.globalAlpha = 0.55; x.drawImage(window.__papier, x0, y0, w, h); x.globalCompositeOperation = 'source-over'; x.globalAlpha = 1; }
    // le dos : une bande plus sombre à gauche, ses nerfs
    const sp = x.createLinearGradient(x0, 0, x0 + 70, 0); sp.addColorStop(0, 'rgba(8,10,30,0.55)'); sp.addColorStop(0.7, 'rgba(8,10,30,0.18)'); sp.addColorStop(1, 'rgba(8,10,30,0)'); x.fillStyle = sp; x.fillRect(x0, y0, 70, h);
    x.restore();
    x.save(); x.globalAlpha = 0.55; ln(x, r, [[x0 + 58, y0 + 8], [x0 + 60, y1 - 8]], 3, '#101a3a', 0.8); x.restore();
    // double filet d'or
    const m1 = 46, m2 = 68;
    sh(x, r, rect(x0 + m1 + 34, y0 + m1, x1 - m1, y1 - m1), null, 8, GOLD, 1.4);
    sh(x, r, rect(x0 + m2 + 34, y0 + m2, x1 - m2, y1 - m2), null, 3, GOLD, 1);
    // les coins d'or à clou rouge
    const cs = o.corner || 138;
    [[x0, y0, 1, 1], [x1, y0, -1, 1], [x1, y1, -1, -1], [x0, y1, 1, -1]].forEach(q => {
      sh(x, r, [[q[0], q[1]], [q[0] + q[2] * cs, q[1]], [q[0], q[1] + q[3] * cs]], GOLD, 5, INK, 1.2);
      K.blob(x, r, q[0] + q[2] * cs * 0.29, q[1] + q[3] * cs * 0.29, 11, 11, RED, 3.5);
    });
    // le soleil : rayons d'or et de rouge, l'anneau, le disque de nuit
    for (let i = 0; i < 24; i++) {
      const a = TAU * i / 24 - Math.PI / 2, l = (i % 2 ? 248 : 276) * k, wv = 0.07;
      sh(x, r, [[ex + Math.cos(a - wv) * 196 * k, ey + Math.sin(a - wv) * 196 * k], [ex + Math.cos(a) * l, ey + Math.sin(a) * l], [ex + Math.cos(a + wv) * 196 * k, ey + Math.sin(a + wv) * 196 * k]], i % 2 ? RED : GOLD, 4, INK, 0.8);
    }
    sh(x, r, circ(ex, ey, 200 * k), GOLD, 5, INK, 1.4);
    sh(x, r, circ(ex, ey, 172 * k), DEEP, 4.5, INK, 1.4);
    // l'œil : l'amande crème et ses cils ; la pupille est posée par le jeu
    const ew = 128 * Math.max(k, 0.94), eh = 70 * Math.max(k, 0.94), top = [], bot = [];
    for (let i = 0; i <= 12; i++) { const t = i / 12, a = Math.PI * t; top.push([ex - ew + 2 * ew * t, ey - Math.sin(a) * eh]); bot.push([ex + ew - 2 * ew * t, ey + Math.sin(a) * eh * 0.9]); }
    for (let i = 1; i < 8; i++) { const t = i / 8, a = Math.PI * t, px = ex - ew + 2 * ew * t, py = ey - Math.sin(a) * eh, nx = (t - 0.5) * 0.9, l = 20 + Math.sin(a) * 12; ln(x, r, [[px, py - 3], [px + nx * l, py - l]], 4.5, INK, 0.5); }
    sh(x, r, top.concat(bot.slice(1, -1)), CREAM, 6, INK, 1);
    if (o.pupil) x.drawImage(pupil(), ex - 80 + (o.lx || 0), ey - 80 + (o.ly || 0));
    // le titre, en or cerné d'encre
    const label = 'MELCHISEDEC'.split('').join(' ');
    x.save(); x.font = 'bold ' + (o.title || 72) + 'px "SerifB", Georgia, serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.lineJoin = 'round'; x.lineWidth = 10 * (o.title || 72) / 72; x.strokeStyle = INK;
    const ty = o.ty === undefined ? y1 - 124 : o.ty, tx = ex + (o.tdx === undefined ? 14 * k : o.tdx); x.strokeText(label, tx, ty); x.fillStyle = GOLD; x.fillText(label, tx, ty); x.restore();
    // le contour du carton
    sh(x, r, rect(x0, y0, x1, y1), null, 6, INK, 2);
  }
  function pupil() {
    return mk(160, 160, x => {
      const r = K.rnd(77);
      K.blob(x, r, 80, 80, 54, 56, '#d8392b', 5);
      x.save(); x.globalAlpha = 0.35; sh(x, r, circ(80, 80, 40, 42, 26), null, 3, '#7c1a12', 1); x.restore();
      sh(x, r, [[80, 30], [93, 80], [80, 130], [67, 80]], INK, 0, null, 0.8);
      x.save(); x.globalAlpha = 0.85; K.blob(x, r, 60, 56, 8, 8, CREAM, 0); x.restore();
    });
  }
  // le plat : le carton seul, sans ombre ni tranche (il tourne autour du dos ; ce qui reste sur la table est dessiné à part)
  function face() {
    const F = FACE;
    return mk(F.W, F.H, x => {
      const r = K.rnd(660);
      // le contour ondule de quelques pixels : il reste dans l'image
      coverArt(x, r, 4, 4, F.W - 4, F.H - 4, F.ex, F.ey, { k: F.k, title: F.title, ty: F.H - 168, tdx: 4, corner: 126 });
    });
  }
  // l'épaisseur du livre fermé, vue un peu de biais : le bloc des pages et le carton du dessous dépassent à droite et en bas du plat
  // (même coin que le plat ; ce qui est dessous le plat ne se voit pas)
  function tranche() {
    const F = FACE;
    return mk(TR.W, TR.H, x => {
      const r = K.rnd(661);
      sh(x, r, rect(6, 10, F.W + 26, F.H + 34), DEEP, 5, INK, 1.6);
      sh(x, r, rect(14, 14, F.W + 16, F.H + 22), EDGE, 4, INK, 1.2);
      x.save(); x.globalAlpha = 0.5; for (let i = 1; i < 5; i++) { ln(x, r, [[F.W - 2 + 4 * i, 22], [F.W - 1 + 4 * i, F.H + 16]], 1.3, '#9d927a', 0.5); ln(x, r, [[26, F.H - 4 + 5 * i], [F.W + 10, F.H - 3 + 5 * i]], 1.3, '#9d927a', 0.5); } x.restore();
    });
  }

  // ---------- le cadre du livre ouvert : la table au bord, le carton bleu, la tranche des pages, la pliure, les marges rouges
  function openFrame() {
    const W = 1920, H = 1080;
    return mk(W, H, x => {
      const r = K.rnd(9917), T = table();
      const bx0 = 14, by0 = 12, bx1 = W - 14, by1 = H - 12;           // le carton
      const px0 = 40, py0 = 30, px1 = W - 40, py1 = H - 34;           // les pages
      // dehors : la table
      x.drawImage(T, 0, 0);
      x.save(); x.globalAlpha = 0.55; x.filter = 'blur(10px)'; x.fillStyle = '#050307'; x.fillRect(bx0 - 4, by0 + 6, bx1 - bx0 + 12, by1 - by0 + 10); x.restore();
      sh(x, r, rect(bx0, by0, bx1, by1), BLUE, 5, INK, 1.4);
      // la tranche des pages : à gauche, à droite et en bas
      sh(x, r, rect(px0 - 14, py0 - 6, px1 + 14, py1 + 12), EDGE, 3.5, INK, 1);
      x.save(); x.globalAlpha = 0.5; for (let k = 1; k < 4; k++) { ln(x, r, [[px0 - 14 + k * 3.6, py0], [px0 - 14 + k * 3.6, py1 + 6]], 1.1, '#9d927a', 0.4); ln(x, r, [[px1 + 14 - k * 3.6, py0], [px1 + 14 - k * 3.6, py1 + 6]], 1.1, '#9d927a', 0.4); ln(x, r, [[px0, py1 + k * 3.2], [px1, py1 + k * 3.2]], 1.1, '#9d927a', 0.4); } x.restore();
      // les pages : un trou, par où se voit l'image
      x.save(); x.globalCompositeOperation = 'destination-out'; K.wobblyPath(x, rect(px0, py0, px1, py1), K.rnd(31), 1.2, true); x.fillStyle = '#000'; x.fill(); x.restore();
      // sur les pages : l'ombre de la pliure, celle des bords, le trait du pli, les marges rouges
      x.save(); K.wobblyPath(x, rect(px0, py0, px1, py1), K.rnd(31), 1.2, true); x.clip();
      const gx = W / 2, gg = x.createLinearGradient(gx - 110, 0, gx + 110, 0);
      gg.addColorStop(0, 'rgba(21,19,26,0)'); gg.addColorStop(0.32, 'rgba(21,19,26,0.07)'); gg.addColorStop(0.45, 'rgba(21,19,26,0.22)'); gg.addColorStop(0.5, 'rgba(21,19,26,0.42)'); gg.addColorStop(0.55, 'rgba(21,19,26,0.22)'); gg.addColorStop(0.68, 'rgba(21,19,26,0.07)'); gg.addColorStop(1, 'rgba(21,19,26,0)');
      x.fillStyle = gg; x.fillRect(gx - 110, 0, 220, H);
      [[px0, 1], [px1, -1]].forEach(q => { const e = x.createLinearGradient(q[0], 0, q[0] + q[1] * 46, 0); e.addColorStop(0, 'rgba(21,19,26,0.26)'); e.addColorStop(1, 'rgba(21,19,26,0)'); x.fillStyle = e; x.fillRect(Math.min(q[0], q[0] + q[1] * 46), 0, 46, H); });
      [[py0, 1], [py1, -1]].forEach(q => { const e = x.createLinearGradient(0, q[0], 0, q[0] + q[1] * 34); e.addColorStop(0, 'rgba(21,19,26,0.2)'); e.addColorStop(1, 'rgba(21,19,26,0)'); x.fillStyle = e; x.fillRect(0, Math.min(q[0], q[0] + q[1] * 34), W, 34); });
      x.globalAlpha = 0.5; ln(x, r, [[gx, py0 + 2], [gx + 1, H * 0.5], [gx, py1 - 2]], 2, INK, 0.6);
      x.globalAlpha = 0.75; ln(x, r, [[px0 + 44, py0 + 16], [px0 + 46, py1 - 16]], 2.5, RED, 0.8); 
      // la marge de droite passe SOUS l'étiquette « ILS NOUS REGARDENT » épinglée sur la page (image du titre, y 150 à 202 à cet endroit)
      ln(x, r, [[px1 - 44, py0 + 16], [px1 - 44, 147]], 2.5, RED, 0.8); ln(x, r, [[px1 - 44, 205], [px1 - 46, py1 - 16]], 2.5, RED, 0.8);
      x.restore();
      sh(x, r, rect(px0, py0, px1, py1), null, 3.5, INK, 1.2);
      // le signet rouge qui sort du bas, près du pli
      sh(x, r, [[gx + 36, py1 - 4], [gx + 62, py1 - 4], [gx + 62, py1 + 40], [gx + 49, py1 + 30], [gx + 36, py1 + 40]], RED, 3.5, INK, 0.8);
    });
  }

  // ---------- maquettes
  const mocks = {
    menu_livre_ferme: () => mk(1920, 1080, x => {
      // la pose du jeu (TitleMenu.Book.cs) : échelle 0,82, le coin (960, 12) du livre ouvert en (ClosedOx, ClosedOy - 0,82 * 528)
      const s = 0.82, ox = 960 - s * 486, oy = 520, X = v => ox + s * (v - 960), Y = v => oy + s * (v - 540);
      x.drawImage(table(), 0, 0);
      x.save(); x.globalAlpha = 0.5; x.filter = 'blur(18px)'; x.fillStyle = '#050307'; x.fillRect(X(960) + 8, Y(12) + 14, s * (FACE.W + 30), s * (FACE.H + 40)); x.restore();
      x.drawImage(tranche(), X(960), Y(12), s * TR.W, s * TR.H);
      x.drawImage(face(), X(960), Y(12), s * FACE.W, s * FACE.H);
      x.drawImage(pupil(), X(960 + FACE.ex) - 80 * s + 10, Y(12 + FACE.ey) - 80 * s + 4, 160 * s, 160 * s);
      x.fillStyle = 'rgba(239,228,200,0.8)'; x.font = 'italic 24px "Serif", Georgia, serif'; x.textAlign = 'center'; x.fillText('Clique sur l\'œil pour ouvrir le Livre.', 960, 1036);
    }),
    menu_livre_ouvert: () => mk(1920, 1080, x => {
      x.fillStyle = PAGE; x.fillRect(0, 0, 1920, 1080); if (window.__titre) x.drawImage(window.__titre, 40, 30, 1840, 1016);
      x.drawImage(openFrame(), 0, 0);
      const cx = 500; x.fillStyle = INK; x.textAlign = 'center'; x.textBaseline = 'middle';
      x.font = 'bold 76px "SerifB", Georgia, serif'; try { x.letterSpacing = '7px'; } catch (e) {} x.fillText('MELCHISEDEC', cx, 310); try { x.letterSpacing = '0px'; } catch (e) {}
      x.fillRect(cx - 390, 394, 310, 4); x.fillRect(cx + 80, 394, 310, 4);
      x.font = '27px "Serif", Georgia, serif'; x.fillText('Quatre montent au Paradis. L\'un d\'eux ment.', cx, 448);
      ['JOUER SEUL', 'JOUER À PLUSIEURS', 'COLLECTION', 'RÉGLAGES', 'QUITTER'].forEach((w, i) => { x.fillStyle = i ? INK : RED; x.font = 'bold ' + (i ? 34 : 40) + 'px "SerifB", Georgia, serif'; x.fillText(w, cx, 590 + i * 58); });
    }),
  };
  window.LIVREMENU = { pieces: { menu_table: table, livre_couverture: face, livre_tranche: tranche, livre_pupille: pupil, livre_ouvert: openFrame }, mocks, FACE, TR };
}

(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error' || m.type() === 'log') console.log(m.text()); });
  const UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
  const fonts = path.join(UNITY, 'Art/Fonts'), F = { Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, F[k])).toString('base64') + ');}\n';
  await p.setContent('<html><head><style>' + css + '</style></head><body style="margin:0"></body></html>');
  await p.evaluate(async names => { await Promise.all(names.map(n => document.fonts.load('30px "' + n + '"'))); await document.fonts.ready; }, Object.keys(F));
  const img = async (name, file) => p.evaluate(async a => { const i = new Image(); i.src = a.src; await i.decode(); window[a.name] = i; }, { name, src: 'data:image/png;base64,' + fs.readFileSync(file).toString('base64') });
  await img('__papier', path.join(HERE, 'outils/papier.png'));
  await img('__titre', [path.join(UNITY, 'Resources/Decors/fond_titre.png'), path.join(UNITY, 'Art/Decors/fond_titre.png')].find(f => fs.existsSync(f))); // rangé dans Resources/Decors le 13 décembre
  for (const f of ['cards.js', 'ui.js', 'peinture.js']) await p.addScriptTag({ path: path.join(HERE, f) });
  await p.evaluate('(' + kit.toString() + ')()');
  const meta = (file, model) => { if (fs.existsSync(file + '.meta') || !fs.existsSync(model)) return; fs.writeFileSync(file + '.meta', fs.readFileSync(model, 'utf8').replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex'))); };
  const save = async (name, file, type, q) => { const d = await p.evaluate(a => window.LIVREMENU.pieces[a.n]().toDataURL(a.t, a.q), { n: name, t: type, q }); fs.writeFileSync(file, Buffer.from(d.split(',')[1], 'base64')); };
  const D = path.join(OUT, 'Decors'), U = path.join(OUT, 'Ui');
  await save('menu_table', path.join(D, 'menu_table.jpg'), 'image/jpeg', 0.9); meta(path.join(D, 'menu_table.jpg'), path.join(D, 'scene_champ.jpg.meta'));
  await save('livre_ouvert', path.join(D, 'livre_ouvert.png'), 'image/png'); meta(path.join(D, 'livre_ouvert.png'), path.join(D, 'livre_marges.png.meta'));
  await save('livre_couverture', path.join(U, 'livre_couverture.png'), 'image/png'); meta(path.join(U, 'livre_couverture.png'), path.join(U, 'porte_neon.png.meta'));
  await save('livre_tranche', path.join(U, 'livre_tranche.png'), 'image/png'); meta(path.join(U, 'livre_tranche.png'), path.join(U, 'porte_neon.png.meta'));
  await save('livre_pupille', path.join(U, 'livre_pupille.png'), 'image/png'); meta(path.join(U, 'livre_pupille.png'), path.join(U, 'porte_neon.png.meta'));
  console.log('5 pièces ; le plat de la couverture : ' + JSON.stringify(await p.evaluate(() => window.LIVREMENU.FACE)));
  if (MOCKS) {
    fs.mkdirSync(MOCKS, { recursive: true });
    for (const m of await p.evaluate(() => Object.keys(window.LIVREMENU.mocks))) { const d = await p.evaluate(m => window.LIVREMENU.mocks[m]().toDataURL('image/jpeg', 0.9), m); fs.writeFileSync(path.join(MOCKS, m + '.jpg'), Buffer.from(d.split(',')[1], 'base64')); }
  }
  await b.close();
})();
