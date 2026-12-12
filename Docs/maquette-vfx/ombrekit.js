// Les dessins de la page noire du possédé (voir ombre.js). Même main que les cartes (inkKit), mais à l'envers : papier d'encre,
// trait crème, aplats rares (rouge, ocre, bleu gris). window.OMBRE.pieces : nom -> fonction qui rend un canvas.
(function () {
  const K = window.inkKit, P = window.peinture, TAU = Math.PI * 2;
  if (window.__papier) P.setPapier(window.__papier);
  const CREAM = '#efe4c8', RED = '#c2412b', OCHRE = '#e0ac35', NIGHT = '#17141d', NIGHT2 = '#2a2433', BLOOD = '#8a281d', STEEL = '#7d8fa6', DIM = '#b9ac8f';
  const SERIF = '"Serif", Georgia, serif', SERIFB = '"SerifB", Georgia, serif';
  const mk = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; if (draw) draw(c.getContext('2d')); return c; };
  // une forme tremblée : aplat, puis trait de la couleur voulue (K.shape ne trace qu'à l'encre)
  const sh = (x, r, pts, fill, lw, col, amp) => { K.wobblyPath(x, pts, r, amp === undefined ? 2 : amp, true); if (fill) { x.fillStyle = fill; x.fill(); } if (lw) { x.lineWidth = lw; x.strokeStyle = col || CREAM; x.lineJoin = 'round'; x.lineCap = 'round'; x.stroke(); } };
  const bl = (x, r, cx, cy, rx, ry, fill, lw, col) => sh(x, r, K.ellipsePts(cx, cy, rx, ry, 26), fill, lw, col);
  const ln = (x, r, pts, lw, col, amp) => K.line(x, r, pts, lw, col || CREAM, amp === undefined ? 1.5 : amp);
  const rect = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];
  function text(x, s, cx, cy, size, color, o) {
    o = o || {}; x.save(); x.fillStyle = color || CREAM; x.textAlign = o.align || 'center'; x.textBaseline = 'middle';
    let z = size; const f = () => (o.italic ? 'italic ' : '') + z + 'px ' + (o.plain || o.italic ? SERIF : SERIFB);
    x.font = f(); try { x.letterSpacing = (o.spacing || 0) + 'px'; } catch (e) {}
    if (o.max) while (x.measureText(s).width > o.max && z > 8) { z--; x.font = f(); }
    x.fillText(s, cx, cy); x.restore();
  }
  function wrap(x, s, x0, y0, w, size, lh, color, o) {
    o = o || {}; x.save(); x.font = (o.italic ? 'italic ' : '') + size + 'px ' + (o.bold ? SERIFB : SERIF); x.fillStyle = color || CREAM; x.textBaseline = 'top'; x.textAlign = 'left';
    const lines = []; let cur = '';
    (s || '').split(' ').forEach(wd => { const t = cur ? cur + ' ' + wd : wd; if (x.measureText(t).width > w && cur) { lines.push(cur); cur = wd; } else cur = t; }); if (cur) lines.push(cur);
    lines.forEach((l, i) => x.fillText(l, x0, y0 + i * lh)); x.restore(); return lines.length * lh;
  }
  // l'œil de Melchisédech : amande crème, iris rouge, pupille fendue
  function eye(x, r, cx, cy, w, o) {
    o = o || {}; const h = w * 0.56;
    const top = [], bot = []; for (let k = 0; k <= 10; k++) { const t = k / 10, a = Math.PI * t; top.push([cx - w + 2 * w * t, cy - Math.sin(a) * h]); bot.push([cx + w - 2 * w * t, cy + Math.sin(a) * h * 0.86]); }
    sh(x, r, top.concat(bot.slice(1, -1)), o.white || CREAM, 0, null, 1);
    bl(x, r, cx, cy, h * 0.74, h * 0.8, o.iris || RED, 0);
    sh(x, r, [[cx, cy - h * 0.66], [cx + h * 0.2, cy], [cx, cy + h * 0.66], [cx - h * 0.2, cy]], NIGHT, 0, null, 0.6);
    x.save(); x.globalAlpha = 0.8; bl(x, r, cx - h * 0.3, cy - h * 0.34, h * 0.13, h * 0.13, CREAM, 0); x.restore();
    K.wobblyPath(x, top.concat(bot.slice(1, -1)), r, 1, true); x.lineWidth = o.lw || Math.max(3, w * 0.085); x.strokeStyle = o.line || NIGHT; x.lineJoin = 'round'; x.stroke();
  }

  // ---------- la feuille d'encre : bords à la main, papier sombre qui n'a pas pris partout pareil, double filet crème, marges rouges
  function sheet(w, h, o) {
    o = o || {};
    return mk(w, h, x => {
      const r = K.rnd(o.seed || 7), m = 10;
      const edge = []; const step = 90;
      for (let px = m; px < w - m; px += step) edge.push([px, m + (r() - 0.5) * 5]);
      for (let py = m; py < h - m; py += step) edge.push([w - m + (r() - 0.5) * 5, py]);
      for (let px = w - m; px > m; px -= step) edge.push([px, h - m + (r() - 0.5) * 5]);
      for (let py = h - m; py > m; py -= step) edge.push([m + (r() - 0.5) * 5, py]);
      K.wobblyPath(x, edge, r, 2.5, true); x.save(); x.clip();
      // le papier : plus clair au cœur de chaque page
      x.fillStyle = '#141118'; x.fillRect(0, 0, w, h);
      const pages = o.gutter ? [[w * 0.25, h * 0.5], [w * 0.75, h * 0.5]] : [[w * 0.5, h * 0.5]];
      pages.forEach(c => { const g = x.createRadialGradient(c[0], c[1], 40, c[0], c[1], Math.max(w / pages.length, h) * 0.62); g.addColorStop(0, 'rgba(58,48,70,0.95)'); g.addColorStop(0.6, 'rgba(38,32,48,0.6)'); g.addColorStop(1, 'rgba(20,17,24,0)'); x.fillStyle = g; x.fillRect(0, 0, w, h); });
      // une lueur rouge très basse qui monte du bas (la braise sous la page)
      const gb = x.createLinearGradient(0, h * 0.62, 0, h); gb.addColorStop(0, 'rgba(140,40,30,0)'); gb.addColorStop(1, 'rgba(140,40,30,0.16)'); x.fillStyle = gb; x.fillRect(0, 0, w, h);
      // la matière : le grain du papier de l'intro, et des taches de pigment
      x.save(); x.globalCompositeOperation = 'soft-light'; x.globalAlpha = 0.5; x.drawImage(P.pigmentTex(o.seed || 23), 0, 0, w, h); x.restore();
      if (window.__papier) { x.save(); x.globalCompositeOperation = 'overlay'; x.globalAlpha = 0.5; x.drawImage(window.__papier, 0, 0, w, h); x.restore(); }
      // La tête de la double page (retour de Loïc, 12 décembre : « il faut que ça donne l'impression d'être écrit entre les deux pages,
      // pas que ça survole ») : l'œil, ses rayons et ses filets sont tracés à l'encre DANS le papier, une moitié sur chaque page, avec le
      // léger décalage d'un dessin qui passe d'une page à l'autre ; l'ombre de la pliure passe ensuite par-dessus, comme sur le reste.
      if (o.gutter && o.eye !== false) {
        const ex = w / 2, ey = m + 52;
        [[-1, 1.5], [1, -1.5]].forEach(q => {
          const r2 = K.rnd(4242);
          x.save(); x.beginPath(); x.rect(q[0] < 0 ? 0 : ex, 0, w / 2, 220); x.clip(); x.translate(0, q[1]);
          x.save(); x.globalAlpha = 0.78; for (let k = 0; k < 13; k++) { const a = Math.PI + Math.PI * (k + 0.5) / 13, l0 = 46, l1 = k % 2 ? 62 : 74; ln(x, r2, [[ex + Math.cos(a) * l0 * 1.5, ey + Math.sin(a) * l0 * 0.9], [ex + Math.cos(a) * l1 * 1.5, ey + Math.sin(a) * l1 * 0.9]], 2.2, k % 2 ? OCHRE : CREAM, 0.5); } x.restore();
          x.save(); x.globalAlpha = 0.9; eye(x, r2, ex, ey, 46, { line: CREAM, lw: 3, white: 'rgba(233,220,192,0.13)' }); x.restore();
          [-1, 1].forEach(sd => { x.save(); x.globalAlpha = 0.62; ln(x, r2, [[ex + sd * 110, ey], [ex + sd * 330, ey]], 2, CREAM, 0.8); sh(x, r2, [[ex + sd * 340, ey - 6], [ex + sd * 346, ey], [ex + sd * 340, ey + 6], [ex + sd * 334, ey]], CREAM, 0); x.restore(); });
          x.restore();
        });
      }
      // la pliure
      if (o.gutter) {
        const gx = w / 2, gg = x.createLinearGradient(gx - 90, 0, gx + 90, 0);
        gg.addColorStop(0, 'rgba(0,0,0,0)'); gg.addColorStop(0.3, 'rgba(0,0,0,0.14)'); gg.addColorStop(0.44, 'rgba(0,0,0,0.4)'); gg.addColorStop(0.5, 'rgba(0,0,0,0.66)'); gg.addColorStop(0.56, 'rgba(0,0,0,0.4)'); gg.addColorStop(0.7, 'rgba(0,0,0,0.14)'); gg.addColorStop(1, 'rgba(0,0,0,0)');
        x.fillStyle = gg; x.fillRect(gx - 90, 0, 180, h);
        x.save(); x.globalAlpha = 0.28; ln(x, r, [[gx, 96], [gx, h - 100]], 1.5, CREAM, 0.6); x.restore();
      }
      // les bords brunis
      const v = x.createRadialGradient(w / 2, h / 2, Math.min(w, h) * 0.45, w / 2, h / 2, Math.max(w, h) * 0.72); v.addColorStop(0, 'rgba(0,0,0,0)'); v.addColorStop(1, 'rgba(0,0,0,0.5)'); x.fillStyle = v; x.fillRect(0, 0, w, h);
      x.restore();
      // le cadre du tarot, à l'envers : gros filet crème, puis filet fin
      x.save(); x.globalAlpha = 0.92; sh(x, r, edge, null, 5, CREAM, 2); x.restore();
      x.save(); x.globalAlpha = 0.5; sh(x, r, rect(m + 16, m + 16, w - m - 16, h - m - 16), null, 1.8, CREAM, 1.2); x.restore();
      // les marges rouges du livre
      x.save(); x.globalAlpha = 0.8; ln(x, r, [[m + 40, m + 34], [m + 40, h - m - 34]], 2.5, RED, 1); ln(x, r, [[w - m - 40, m + 34], [w - m - 40, h - m - 34]], 2.5, RED, 1); x.restore();
      // les coins : un petit losange crème
      [[m + 16, m + 16], [w - m - 16, m + 16], [w - m - 16, h - m - 16], [m + 16, h - m - 16]].forEach(c => sh(x, r, [[c[0], c[1] - 9], [c[0] + 9, c[1]], [c[0], c[1] + 9], [c[0] - 9, c[1]]], NIGHT, 2.5, CREAM, 0.6));
      // l'œil en tête de page, sur ses rayons
      if (o.eye !== false && !o.gutter) {
        const ex = w / 2, ey = m + 52;
        x.save(); x.globalAlpha = 0.9; for (let k = 0; k < 13; k++) { const a = Math.PI + Math.PI * (k + 0.5) / 13, l0 = 46, l1 = k % 2 ? 62 : 74; ln(x, r, [[ex + Math.cos(a) * l0 * 1.5, ey + Math.sin(a) * l0 * 0.9], [ex + Math.cos(a) * l1 * 1.5, ey + Math.sin(a) * l1 * 0.9]], 2.5, k % 2 ? OCHRE : CREAM, 0.5); } x.restore();
        eye(x, r, ex, ey, 44, { line: CREAM, lw: 3.5, white: '#e9dcc0' });
        [-1, 1].forEach(s => { x.save(); x.globalAlpha = 0.7; ln(x, r, [[ex + s * 110, ey], [ex + s * 330, ey]], 2, CREAM, 0.8); sh(x, r, [[ex + s * 340, ey - 6], [ex + s * 346, ey], [ex + s * 340, ey + 6], [ex + s * 334, ey]], CREAM, 0); x.restore(); });
      }
    });
  }

  // ---------- la carte de tarot noire d'un objectif (300 x 460)
  function objCard(seed, numeral, name, art) {
    return mk(300, 460, x => {
      const r = K.rnd(seed);
      x.save(); x.globalAlpha = 0.5; x.filter = 'blur(5px)'; x.fillStyle = '#000'; x.fillRect(16, 20, 276, 432); x.restore();
      sh(x, r, rect(8, 8, 288, 448), '#1d1924', 0);
      const g = x.createRadialGradient(148, 210, 20, 148, 210, 250); g.addColorStop(0, 'rgba(70,54,84,0.9)'); g.addColorStop(1, 'rgba(24,20,30,0)'); x.fillStyle = g; x.fillRect(8, 8, 280, 440);
      if (window.__papier) { x.save(); x.globalCompositeOperation = 'overlay'; x.globalAlpha = 0.45; x.drawImage(window.__papier, 0, 0, 300, 460, 8, 8, 280, 440); x.restore(); }
      sh(x, r, rect(8, 8, 288, 448), null, 6, CREAM);
      x.save(); x.globalAlpha = 0.75; sh(x, r, rect(21, 21, 275, 435), null, 2, CREAM, 1.2); x.restore();
      // le haut : le chiffre, ou l'œil
      if (numeral) text(x, numeral, 148, 50, 26, CREAM, { spacing: 3 }); else eye(x, r, 148, 50, 20, { line: CREAM, lw: 2.5 });
      x.save(); x.globalAlpha = 0.6; ln(x, r, [[40, 74], [256, 74]], 1.6, CREAM, 0.8); x.restore();
      // le dessin
      x.save(); x.translate(148, 222); art(x, r); x.restore();
      // le cartouche du nom
      sh(x, r, rect(30, 372, 266, 418), '#0f0d13', 3, CREAM, 1.2);
      text(x, name, 148, 396, 21, CREAM, { spacing: 4, max: 216 });
    });
  }
  // un petit personnage naïf : tête ronde, robe en trapèze
  const bonhomme = (x, r, cx, cy, k, fill, rot) => { x.save(); x.translate(cx, cy); x.rotate(rot || 0); sh(x, r, [[-14 * k, -6 * k], [14 * k, -6 * k], [26 * k, 56 * k], [-26 * k, 56 * k]], fill || CREAM, 4 * Math.min(1, k), CREAM); bl(x, r, 0, -24 * k, 17 * k, 17 * k, fill || CREAM, 0); ln(x, r, [[-16 * k, 6 * k], [-40 * k, -14 * k]], 5 * k, fill || CREAM, 0.6); ln(x, r, [[16 * k, 6 * k], [40 * k, -14 * k]], 5 * k, fill || CREAM, 0.6); x.restore(); };
  const drop = (x, r, cx, cy, k, col) => sh(x, r, [[cx, cy - 16 * k], [cx + 9 * k, cy + 2 * k], [cx + 6 * k, cy + 11 * k], [cx, cy + 14 * k], [cx - 6 * k, cy + 11 * k], [cx - 9 * k, cy + 2 * k]], col || RED, 0, null, 0.8);
  const ART = {
    // La Chute : quelqu'un tombe de l'échelle, la tête la première
    chute: (x, r) => {
      ln(x, r, [[-96, 132], [-70, -128]], 6); ln(x, r, [[-44, 132], [-22, -128]], 6);
      [[-90, 92], [-84, 44], [-78, -4]].forEach(q => ln(x, r, [[q[0], q[1]], [q[0] + 50, q[1] - 4]], 5));
      ln(x, r, [[-72, -52], [-52, -62]], 5); ln(x, r, [[-36, -70], [-24, -58]], 5);   // le barreau cassé
      ln(x, r, [[-66, -100], [-18, -104]], 5);
      bonhomme(x, r, 46, 28, 1.25, CREAM, Math.PI * 0.86);
      [[18, -112, 26], [52, -124, 40], [86, -108, 26]].forEach(q => ln(x, r, [[q[0], q[1]], [q[0] - 3, q[1] + q[2]]], 4, RED, 0.6));
      ln(x, r, [[-116, 134], [116, 134]], 5);
      for (let k = 0; k < 7; k++) { const a = Math.PI + Math.PI * (k + 0.5) / 7; ln(x, r, [[62 + Math.cos(a) * 12, 130 + Math.sin(a) * 8], [62 + Math.cos(a) * (k % 2 ? 26 : 36), 130 + Math.sin(a) * (k % 2 ? 18 : 26)]], 3.5, OCHRE, 0.5); }
    },
    // La Lenteur : un sablier qui ne coule presque pas, un escargot dessus
    lenteur: (x, r) => {
      ln(x, r, [[-64, -86], [64, -86]], 8); ln(x, r, [[-64, 124], [64, 124]], 8);
      sh(x, r, [[-50, -82], [50, -82], [46, -34], [8, 16], [46, 70], [50, 120], [-50, 120], [-46, 70], [-8, 16], [-46, -34]], '#241f2d', 5, CREAM);
      sh(x, r, [[-42, -64], [42, -64], [38, -36], [4, 8], [-4, 8], [-38, -36]], OCHRE, 0);
      sh(x, r, [[-10, 116], [10, 116], [4, 106], [-4, 106]], OCHRE, 0);
      ln(x, r, [[0, 12], [0, 104]], 2, OCHRE, 0.4); bl(x, r, 0, 60, 3, 3, OCHRE, 0);
      // l'escargot
      sh(x, r, [[-66, -92], [-10, -92], [-2, -104], [-58, -108]], CREAM, 0);
      bl(x, r, -30, -120, 24, 22, OCHRE, 4, CREAM); const sp = []; for (let k = 0; k <= 22; k++) { const a = k / 22 * TAU * 1.6, rr = 18 - k * 0.72; sp.push([-30 + Math.cos(a) * rr, -120 + Math.sin(a) * rr]); } ln(x, r, sp, 2.5, NIGHT, 0.3);
      ln(x, r, [[-4, -102], [8, -128]], 3.5); ln(x, r, [[-2, -100], [20, -118]], 3.5); bl(x, r, 9, -131, 3.5, 3.5, CREAM, 0); bl(x, r, 22, -120, 3.5, 3.5, CREAM, 0);
      x.save(); x.globalAlpha = 0.5; [[-100, -92], [-86, -92]].forEach(q => bl(x, r, q[0], q[1], 3, 2, CREAM, 0)); x.restore();
    },
    // La Sourdine : un clairon bouché
    silence: (x, r) => {
      x.save(); x.rotate(-0.22);
      sh(x, r, [[-110, -14], [10, -18], [70, -62], [78, 62], [10, 18], [-110, 14]], OCHRE, 5, CREAM);
      sh(x, r, [[-128, -20], [-108, -20], [-108, 20], [-128, 20]], CREAM, 0);
      [-60, -34, -8].forEach(px => { ln(x, r, [[px, -16], [px, -34]], 5); bl(x, r, px, -38, 7, 5, CREAM, 0); });
      // le bouchon
      sh(x, r, [[72, -44], [112, -34], [112, 34], [74, 46]], RED, 4, CREAM); ln(x, r, [[112, -12], [128, -30]], 4); ln(x, r, [[112, 10], [130, 22]], 4);
      x.restore();
      // les notes qui ne sortent pas : barrées
      [[-84, -84], [-48, -96]].forEach(q => { x.save(); x.globalAlpha = 0.6; bl(x, r, q[0], q[1], 9, 7, CREAM, 0); ln(x, r, [[q[0] + 8, q[1]], [q[0] + 8, q[1] - 30]], 3); x.restore(); });
      ln(x, r, [[-108, -128], [-28, -74]], 6, RED, 1); ln(x, r, [[-108, -74], [-28, -128]], 6, RED, 1);
      x.save(); x.globalAlpha = 0.6; ln(x, r, [[-110, 118], [110, 118]], 3); x.restore();
      text(x, 'chut.', -52, 96, 24, DIM, { italic: 1 });
    },
    // La Saignée : un cœur percé d'un robinet, un bol dessous
    saignee: (x, r) => {
      const H = [[0, -58], [24, -96], [62, -108], [96, -84], [100, -34], [62, 20], [0, 74], [-62, 20], [-100, -34], [-96, -84], [-62, -108], [-24, -96]];
      sh(x, r, H.map(q => [q[0] * 0.92, q[1] * 0.92 - 16]), RED, 5, CREAM);
      x.save(); x.globalAlpha = 0.35; sh(x, r, [[-70, -96], [-40, -106], [-30, -84], [-64, -70]], CREAM, 0); x.restore();
      // le robinet
      sh(x, r, [[34, -8], [74, -8], [74, 8], [60, 8], [60, 24], [46, 24], [46, 8], [34, 8]], STEEL, 4, CREAM); ln(x, r, [[54, -8], [54, -26]], 4); ln(x, r, [[40, -28], [68, -28]], 5);
      drop(x, r, 53, 50, 1); drop(x, r, 53, 84, 0.8);
      // le bol
      sh(x, r, [[-10, 108], [116, 108], [100, 140], [6, 140]], CREAM, 0); sh(x, r, [[0, 108], [106, 108], [102, 118], [4, 118]], RED, 0); sh(x, r, [[-10, 108], [116, 108], [100, 140], [6, 140]], null, 4, CREAM);
      x.save(); x.globalAlpha = 0.6; ln(x, r, [[-116, 142], [116, 142]], 3); x.restore();
    },
    // L'Indemne : il pleut rouge sur tout le monde, sauf sous son parapluie
    indemne: (x, r) => {
      for (let i = 0; i < 26; i++) { const px = -118 + r() * 236, py = -130 + r() * 250; if (Math.abs(px) < 74 && py > -70) continue; ln(x, r, [[px, py], [px - 5, py + 20]], 3.5, RED, 0.4); }
      const top = []; for (let k = 0; k <= 12; k++) { const a = Math.PI + Math.PI * k / 12; top.push([Math.cos(a) * 92, -34 + Math.sin(a) * 70]); }
      const scal = [[92, -34], [62, -46], [30, -34], [0, -46], [-30, -34], [-62, -46], [-92, -34]];
      sh(x, r, top.concat(scal.slice(1, -1)), STEEL, 5, CREAM);
      ln(x, r, [[0, -104], [0, -116]], 5); ln(x, r, [[0, -44], [0, 46]], 4.5);
      [-46, 46].forEach(px => { x.save(); x.globalAlpha = 0.5; ln(x, r, [[0, -102], [px, -38]], 2); x.restore(); });
      bonhomme(x, r, 0, 62, 1.15, CREAM);
      bl(x, r, -6, 32, 2.5, 2.5, NIGHT, 0); bl(x, r, 6, 32, 2.5, 2.5, NIGHT, 0); ln(x, r, [[-6, 41], [0, 44], [6, 41]], 2, NIGHT, 0.3);
      x.save(); x.globalAlpha = 0.6; ln(x, r, [[-116, 132], [116, 132]], 3); x.restore();
    },
    // le dos : un grand œil fermé (aucun objectif pour l'instant)
    dos: (x, r) => {
      for (let k = 0; k < 16; k++) { const a = TAU * k / 16; x.save(); x.globalAlpha = 0.6; ln(x, r, [[Math.cos(a) * 74, Math.sin(a) * 74], [Math.cos(a) * (k % 2 ? 96 : 112), Math.sin(a) * (k % 2 ? 96 : 112)]], 3, k % 2 ? OCHRE : CREAM, 0.6); x.restore(); }
      ln(x, r, [[-60, -4], [-30, 16], [0, 22], [30, 16], [60, -4]], 6); [[-44, 12, -52, 30], [-16, 22, -18, 42], [16, 22, 18, 42], [44, 12, 52, 30]].forEach(q => ln(x, r, [[q[0], q[1]], [q[2], q[3]]], 4));
      text(x, 'il attend.', 0, 122, 20, DIM, { italic: 1 });
    },
  };
  const OBJ = [['chute', 'I', 'LA CHUTE'], ['lenteur', 'II', 'LA LENTEUR'], ['silence', 'III', 'LA SOURDINE'], ['saignee', 'IV', 'LA SAIGNÉE'], ['indemne', 'V', 'L\'INDEMNE']];

  // ---------- les sceaux de cire des sabotages (220 x 220)
  function seal(seed, art) {
    return mk(220, 220, x => {
      const r = K.rnd(seed), pts = []; for (let k = 0; k < 22; k++) { const a = TAU * k / 22, rr = 92 + (r() - 0.5) * 16 + (k % 5 === 0 ? 8 : 0); pts.push([110 + Math.cos(a) * rr, 112 + Math.sin(a) * rr]); }
      x.save(); x.globalAlpha = 0.55; x.filter = 'blur(6px)'; sh(x, r, pts.map(q => [q[0] + 4, q[1] + 8]), '#000', 0); x.restore();
      sh(x, r, pts, BLOOD, 0);
      x.save(); K.wobblyPath(x, pts, r, 2, true); x.clip();
      const g = x.createRadialGradient(84, 78, 10, 110, 112, 112); g.addColorStop(0, 'rgba(226,96,70,0.95)'); g.addColorStop(0.55, 'rgba(176,52,38,0.6)'); g.addColorStop(1, 'rgba(90,20,16,0)'); x.fillStyle = g; x.fillRect(0, 0, 220, 220);
      x.restore();
      sh(x, r, pts, null, 5, '#2a0c0a');
      x.save(); x.globalAlpha = 0.55; bl(x, r, 110, 112, 74, 74, null, 2.5, '#f2b8a0'); x.restore();
      x.save(); x.globalAlpha = 0.35; ln(x, r, [[58, 62], [78, 46], [104, 38]], 5, '#ffd9c8', 0.8); x.restore();
      x.save(); x.translate(110, 112); art(x, r); x.restore();
    });
  }
  const SEAL = {
    // Gâter : une pomme croquée, un ver
    0: (x, r) => {
      sh(x, r, [[-4, -34], [-30, -44], [-50, -20], [-48, 16], [-28, 44], [-4, 40], [20, 46], [44, 20], [28, 6], [36, -12], [46, -24], [26, -44]], '#3a1210', 5, CREAM);
      ln(x, r, [[-2, -36], [4, -56]], 5); sh(x, r, [[6, -54], [26, -66], [30, -50]], CREAM, 0);
      ln(x, r, [[-26, 4], [-14, -6], [-2, 6], [10, -4]], 6, OCHRE, 0.6); bl(x, r, 13, -7, 5, 5, OCHRE, 0);
    },
    // Lâcher un ange majeur : la cage est ouverte, un œil ailé en sort
    1: (x, r) => {
      sh(x, r, [[-52, 48], [-52, -8], [-38, -34], [-16, -44], [6, -34], [20, -8], [20, 48]], null, 5, CREAM);
      [-34, -16, 2].forEach(px => ln(x, r, [[px, -30 - (px === -16 ? 12 : 0)], [px, 48]], 3.5)); ln(x, r, [[-58, 50], [26, 50]], 6);
      ln(x, r, [[20, -4], [40, 14], [40, 52]], 4);   // la porte ouverte
      eye(x, r, 36, -34, 17, { line: CREAM, lw: 2.5 });
      ln(x, r, [[20, -40], [4, -58], [16, -48], [8, -66]], 3.5); ln(x, r, [[52, -40], [68, -58], [56, -48], [64, -66]], 3.5);
    },
    // Fausser la Porte : une porte, et la flèche qui la montre ailleurs
    2: (x, r) => {
      sh(x, r, [[-44, 52], [-44, -40], [-22, -58], [0, -40], [0, 52]], '#3a1210', 5, CREAM); bl(x, r, -10, 8, 4, 4, OCHRE, 0);
      ln(x, r, [[-22, -30], [-22, 40]], 2.5, CREAM, 0.5);
      ln(x, r, [[14, 30], [30, 30], [44, 14], [44, -22]], 6, OCHRE, 0.8); sh(x, r, [[30, -20], [44, -44], [58, -20]], OCHRE, 0);
      ln(x, r, [[12, -4], [26, 10]], 4, CREAM, 0.5); ln(x, r, [[26, -4], [12, 10]], 4, CREAM, 0.5);
    },
    // Troubler la boule : la boule de voyance, une volute dedans
    3: (x, r) => {
      sh(x, r, [[-34, 34], [34, 34], [44, 56], [-44, 56]], '#3a1210', 5, CREAM);
      bl(x, r, 0, -8, 46, 46, '#3a1210', 5, CREAM);
      const sp = []; for (let k = 0; k <= 26; k++) { const a = k / 26 * TAU * 1.7 + 0.6, rr = 4 + k * 1.25; sp.push([Math.cos(a) * rr, -8 + Math.sin(a) * rr]); } ln(x, r, sp, 4.5, OCHRE, 0.5);
      x.save(); x.globalAlpha = 0.7; ln(x, r, [[-30, -30], [-20, -42]], 4, CREAM, 0.4); x.restore();
    },
  };

  const pieces = {
    ombre_page: () => sheet(1500, 920, { gutter: 1, seed: 7 }),
    ombre_feuille: () => sheet(1000, 640, { seed: 19 }),
    ombre_objectif_dos: () => objCard(31, '', 'TON OBJECTIF', ART.dos),
    // « FAIT » : un ruban crème en travers d'un sceau qui a servi
    ombre_fait: () => mk(220, 220, x => { const r = K.rnd(5); x.translate(110, 112); x.rotate(-0.3); x.save(); x.globalAlpha = 0.5; x.filter = 'blur(3px)'; x.fillStyle = '#000'; x.fillRect(-92, -16, 190, 40); x.restore(); sh(x, r, [[-98, -20], [98, -20], [86, 0], [98, 20], [-98, 20], [-86, 0]], CREAM, 4, NIGHT); text(x, 'FAIT', 0, 1, 24, NIGHT, { spacing: 8 }); }),
    // la Dîme : trois pièces en pile, une debout, l'œil frappé dessus
    ombre_dime: () => mk(160, 160, x => {
      const r = K.rnd(11);
      x.save(); x.globalAlpha = 0.5; x.filter = 'blur(5px)'; bl(x, r, 84, 140, 60, 10, '#000', 0); x.restore();
      [[70, 126], [76, 110], [68, 94]].forEach(q => { sh(x, r, K.ellipsePts(q[0], q[1] + 8, 46, 14, 22), '#a8741c', 4, NIGHT); sh(x, r, K.ellipsePts(q[0], q[1], 46, 14, 22), OCHRE, 4, NIGHT); });
      bl(x, r, 104, 62, 40, 40, OCHRE, 5, NIGHT); x.save(); x.globalAlpha = 0.5; bl(x, r, 104, 62, 30, 30, null, 2, '#8a5a12'); x.restore();
      eye(x, r, 104, 62, 19, { white: '#f7e2a4', line: NIGHT, lw: 2.5 });
      x.save(); x.globalAlpha = 0.6; ln(x, r, [[78, 40], [88, 30]], 4, '#fff3c8', 0.4); x.restore();
    }),
    // un filet : trait crème, losange au milieu
    ombre_filet: () => mk(640, 20, x => { const r = K.rnd(3); x.globalAlpha = 0.6; ln(x, r, [[8, 10], [300, 10]], 2, CREAM, 0.8); ln(x, r, [[340, 10], [632, 10]], 2, CREAM, 0.8); x.globalAlpha = 0.9; sh(x, r, [[320, 3], [328, 10], [320, 17], [312, 10]], RED, 0); }),
    // le bouton « ONGLET SOMBRE » : un signet d'encre qui pend du bandeau (392 x 88, posé à 196 x 44)
    ombre_onglet: () => mk(392, 88, x => {
      const r = K.rnd(13);
      sh(x, r, [[14, 16], [384, 16], [384, 84], [14, 84]], '#000', 0);
      sh(x, r, [[6, 6], [376, 6], [376, 74], [6, 74]], '#1d1924', 0);
      const g = x.createLinearGradient(0, 6, 0, 74); g.addColorStop(0, 'rgba(90,70,110,0.5)'); g.addColorStop(1, 'rgba(20,16,26,0)'); x.fillStyle = g; x.fillRect(8, 8, 366, 64);
      sh(x, r, [[6, 6], [376, 6], [376, 74], [6, 74]], null, 6, CREAM);
      x.save(); x.globalAlpha = 0.85; ln(x, r, [[18, 62], [364, 62]], 3, RED, 0.8); x.restore();
    }),
  };
  OBJ.forEach((o, i) => { pieces['ombre_objectif_' + o[0]] = () => objCard(41 + i * 7, o[1], o[2], ART[o[0]]); });
  [0, 1, 2, 3].forEach(i => { pieces['ombre_sceau_' + i] = () => seal(61 + i * 5, SEAL[i]); });

  // ---------- maquettes (pour juger à l'œil ; le jeu écrit lui-même les textes)
  const SAB = [['Gâter', 'une fois', 'Un événement voisin, ou le Trésor s\'il est voisin, devient un Autel du Prêtre : chacun y perd des PV et Melchisédech se renforce. La table voit toujours l\'ancienne case.'],
    ['Lâcher un ange majeur', 'fait', 'Une case voisine devient un combat de mini-boss. La table voit toujours l\'ancienne case.'],
    ['Fausser la Porte', 'une fois', 'Si la table entre sur cette case voisine, la Porte saute au hasard ailleurs sur la carte.'],
    ['Troubler la boule', 'encore 2 fois', 'La prochaine fois qu\'un autre que toi lit la boule de voyance, elle ment de 2 pas, sans qu\'il le sache. Deux fois par partie.']];
  function mockPage(obj) {
    return mk(1920, 1080, x => {
      x.fillStyle = '#cfc4a8'; x.fillRect(0, 0, 1920, 1080); x.fillStyle = 'rgba(29,26,35,0.78)'; x.fillRect(0, 0, 1920, 1080);
      x.drawImage(pieces.ombre_page(), 210, 80);
      const X = v => 960 + v, Y = v => 540 + v;
      text(x, 'ONGLET', X(-34), Y(-350), 30, CREAM, { spacing: 7, align: 'right' }); text(x, 'SOMBRE', X(34), Y(-353), 30, CREAM, { spacing: 7, align: 'left' });
      text(x, 'Toi seul vois', X(-34), Y(-316), 16, DIM, { italic: 1, align: 'right' }); text(x, 'cette page.', X(34), Y(-319), 16, DIM, { italic: 1, align: 'left' });
      // page de gauche
      text(x, 'TON OBJECTIF SECRET', X(-680), Y(-270), 15, RED, { spacing: 4, align: 'left' });
      x.drawImage(obj ? pieces['ombre_objectif_' + obj[0]]() : pieces.ombre_objectif_dos(), X(-685), Y(-250), 204, 313);
      if (obj) {
        text(x, obj[3], X(-455), Y(-222), 30, CREAM, { align: 'left' });
        wrap(x, obj[4], X(-455), Y(-196), 400, 19, 26, CREAM);
        text(x, 'Réussi sans te trahir : ta Dîme monte de 1.', X(-455), Y(-36), 15, OCHRE, { italic: 1, align: 'left' });
      } else wrap(x, 'Tu en reçois un au début de chaque combat.', X(-455), Y(-196), 400, 19, 26, DIM, { italic: 1 });
      x.drawImage(pieces.ombre_filet(), X(-690), Y(84), 640, 20);
      text(x, 'TA DÎME', X(-680), Y(122), 15, RED, { spacing: 4, align: 'left' });
      x.drawImage(pieces.ombre_dime(), X(-690), Y(138), 104, 104);
      text(x, '3', X(-574), Y(192), 56, OCHRE, { align: 'left' });
      wrap(x, 'Elle monte de 1 à chaque Chef élu, à chaque Conseil qui ne te surveille pas, à chaque objectif réussi. Dépense-en 1 pour piéger un Atout ou gâcher un événement. Ce que tu gardes renforce Melchisédech au dernier combat.', X(-505), Y(140), 450, 15, 20.5, CREAM);
      x.drawImage(pieces.ombre_filet(), X(-690), Y(256), 640, 20);
      text(x, 'POUR LE DERNIER COMBAT', X(-680), Y(292), 15, RED, { spacing: 4, align: 'left' });
      wrap(x, '• Règne de 2 combats sans être démasqué : +10 % de PV.', X(-680), Y(310), 620, 15, 21, CREAM);
      wrap(x, '• Dîme non dépensée (3) : +9 % de PV.', X(-680), Y(331), 620, 15, 21, CREAM);
      // page de droite
      text(x, 'TES SABOTAGES', X(60), Y(-270), 15, RED, { spacing: 4, align: 'left' });
      text(x, 'sur la carte, pendant le vote de direction', X(680), Y(-270), 14, DIM, { italic: 1, align: 'right' });
      SAB.forEach((s, i) => {
        const cy = -180 + i * 132, done = s[1] === 'fait';
        x.save(); if (done) x.globalAlpha = 0.45; x.drawImage(pieces['ombre_sceau_' + i](), X(52), Y(cy - 55), 110, 110); x.restore();
        if (done) x.drawImage(pieces.ombre_fait(), X(52), Y(cy - 55), 110, 110);
        text(x, s[0], X(180), Y(cy - 36), 22, done ? DIM : CREAM, { align: 'left' });
        text(x, s[1].toUpperCase(), X(680), Y(cy - 36), 13, done ? DIM : OCHRE, { align: 'right', spacing: 2 });
        wrap(x, s[2], X(180), Y(cy - 18), 500, 15, 20.5, done ? DIM : CREAM);
      });
      // fermer
      const r = K.rnd(2); sh(x, r, rect(X(-100), Y(374), X(100), Y(438)), CREAM, 5, NIGHT); text(x, 'FERMER', X(0), Y(407), 20, NIGHT, { spacing: 3 });
    });
  }
  const mocks = {
    ombre_onglet_combat: () => mockPage(['saignee', 'IV', 'LA SAIGNÉE', 'La Saignée', 'Que la table perde au moins 30 % de ses PV pendant ce combat.']),
    ombre_onglet_carte: () => mockPage(null),
    ombre_pieces: () => mk(1920, 1080, x => {
      x.fillStyle = '#cfc4a8'; x.fillRect(0, 0, 1920, 1080);
      OBJ.forEach((o, i) => x.drawImage(pieces['ombre_objectif_' + o[0]](), 30 + i * 312, 30));
      x.drawImage(pieces.ombre_objectif_dos(), 30 + 5 * 312, 30);
      [0, 1, 2, 3].forEach(i => x.drawImage(pieces['ombre_sceau_' + i](), 30 + i * 240, 520));
      x.drawImage(pieces['ombre_sceau_1'](), 30 + 4 * 240, 520); x.drawImage(pieces.ombre_fait(), 30 + 4 * 240, 520);
      x.drawImage(pieces.ombre_dime(), 1260, 540); x.drawImage(pieces.ombre_onglet(), 1460, 560); text(x, 'ONGLET SOMBRE', 1460 + 190, 560 + 40, 26, CREAM, { spacing: 3 });
      x.drawImage(pieces.ombre_filet(), 30, 780); x.drawImage(pieces.ombre_feuille(), 700, 760, 500, 320);
    }),
  };
  window.OMBRE = { pieces, mocks };
})();
