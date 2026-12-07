// Cartes provisoires dessinées en code, pour la maquette des effets uniquement.
// Les vraies illustrations viendront plus tard ; ici on veut juste une base encre + aplats façon tarot.
(function () {
  const W = 512, H = 800;
  const INK = '#15131a', CREAM = '#efe4c8', RED = '#c2412b', GREEN = '#4f7d55';
  let BLUE = '#2b4f8f', YELLOW = '#e0ac35', FLESH = '#eac39a';

  function rnd(seed) { let s = seed; return () => { s = (s * 16807) % 2147483647; return s / 2147483647; }; }

  // Trait à la main : on découpe le segment et on le fait trembler un peu.
  function wobblyPath(ctx, pts, r, amp, closed, keep) {
    if (!keep) ctx.beginPath();
    const n = pts.length;
    for (let i = 0; i < (closed ? n : n - 1); i++) {
      const a = pts[i], b = pts[(i + 1) % n];
      const steps = Math.max(2, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 14));
      for (let k = 0; k <= steps; k++) {
        const t = k / steps;
        const x = a[0] + (b[0] - a[0]) * t + (r() - 0.5) * amp;
        const y = a[1] + (b[1] - a[1]) * t + (r() - 0.5) * amp;
        if (i === 0 && k === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      }
    }
    if (closed) ctx.closePath();
  }

  let AMP = 2.2;
  function shape(ctx, r, pts, fill, lw, closed) {
    wobblyPath(ctx, pts, r, AMP, closed !== false);
    if (fill) { ctx.fillStyle = fill; ctx.fill(); }
    if (lw) { ctx.lineWidth = lw; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.lineCap = 'round'; ctx.stroke(); }
  }

  function ellipsePts(cx, cy, rx, ry, n, a0, a1) {
    const pts = []; a0 = a0 || 0; a1 = a1 === undefined ? Math.PI * 2 : a1;
    for (let i = 0; i < n; i++) { const a = a0 + (a1 - a0) * i / n; pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); }
    return pts;
  }

  function blob(ctx, r, cx, cy, rx, ry, fill, lw) { shape(ctx, r, ellipsePts(cx, cy, rx, ry, 28), fill, lw); }

  function hatch(ctx, r, x0, y0, x1, y1, n, len, ang) {
    ctx.strokeStyle = INK; ctx.lineWidth = 1.6; ctx.lineCap = 'round';
    for (let i = 0; i < n; i++) {
      const t = i / (n - 1), x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t, l = len * (0.6 + r() * 0.6);
      ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + Math.cos(ang) * l, y + Math.sin(ang) * l); ctx.stroke();
    }
  }

  function frame(ctx, r, numeral, name, sky) {
    ctx.fillStyle = CREAM; ctx.fillRect(0, 0, W, H);
    ctx.fillStyle = sky; ctx.fillRect(40, 96, W - 80, H - 208);
    shape(ctx, r, [[18, 18], [W - 18, 18], [W - 18, H - 18], [18, H - 18]], null, 9);
    shape(ctx, r, [[40, 96], [W - 40, 96], [W - 40, H - 112], [40, H - 112]], null, 4);
    shape(ctx, r, [[40, 40], [W - 40, 40], [W - 40, 96], [40, 96]], null, 4);
    shape(ctx, r, [[40, H - 112], [W - 40, H - 112], [W - 40, H - 42], [40, H - 42]], null, 4);
    ctx.fillStyle = INK; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.font = 'bold 38px Georgia, "DejaVu Serif", serif'; ctx.fillText(numeral, W / 2, 70);
    ctx.font = 'bold 40px Georgia, "DejaVu Serif", serif'; ctx.fillText(name.split('').join(' '), W / 2, H - 76);
  }

  function ground(ctx, r, color) {
    shape(ctx, r, [[42, 600], [150, 572], [300, 590], [470, 566], [470, H - 114], [42, H - 114]], color, 4);
    hatch(ctx, r, 70, 640, 440, 650, 22, 22, 0.5);
    for (let i = 0; i < 5; i++) { const x = 80 + i * 84 + r() * 20; shape(ctx, r, [[x, 606], [x + 6, 584], [x + 12, 606]], GREEN, 3); }
  }

  function sun(ctx, r, cx, cy, rad, color) {
    for (let i = 0; i < 16; i++) {
      const a = i / 16 * Math.PI * 2, l = i % 2 ? rad * 1.9 : rad * 1.5;
      shape(ctx, r, [[cx + Math.cos(a - 0.12) * rad, cy + Math.sin(a - 0.12) * rad], [cx + Math.cos(a) * l, cy + Math.sin(a) * l], [cx + Math.cos(a + 0.12) * rad, cy + Math.sin(a + 0.12) * rad]], i % 2 ? RED : YELLOW, 2.5);
    }
    blob(ctx, r, cx, cy, rad, rad, color, 4);
  }

  function eye(ctx, r, cx, cy, rad, iris, pup) {
    blob(ctx, r, cx, cy, rad, rad, CREAM, 5);
    blob(ctx, r, cx, cy, rad * 0.62, rad * 0.62, iris, 3);
    blob(ctx, r, cx + rad * 0.08, cy, rad * (pup || 0.3), rad * (pup || 0.3), INK, 0);
  }

  // Une partie du dessin qui bouge : pivot, rotation, décalage, étirement.
  function grp(ctx, px, py, ang, dx, dy, sx, sy, fn) {
    ctx.save(); ctx.translate(px + (dx || 0), py + (dy || 0)); ctx.rotate(ang || 0); ctx.scale(sx || 1, sy || 1); ctx.translate(-px, -py); fn(); ctx.restore();
  }
  // Pose d'une carte : an = élan avant le coup, st = coup porté (retombe vite), act = effet tenu,
  // hop = petit sursaut, t = temps local, f = numéro d'image (le trait « bout » sur 3 variantes).
  const Z = { an: 0, st: 0, act: 0, hop: 0, t: 0, f: 0 };
  const ss = (a, b, x) => { const t = Math.max(0, Math.min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
  function poseAt(t, f) {
    const hit = ss(0.80, 0.92, t);
    return { an: ss(0.30, 0.72, t) * (1 - ss(0.78, 0.90, t)), st: hit * (1 - ss(1.5, 2.3, t)), act: hit * (1 - ss(2.9, 3.6, t)),
             hop: t > 0.92 ? Math.exp(-(t - 0.92) * 4.5) : hit, t: t, f: f || 0 };
  }

  function rat(ctx, P) {
    P = P || Z; const sd = 11 + 977 * (P.f % 3);
    const r = rnd(sd); frame(ctx, r, '0', 'LE RAT', '#f1e7cf'); ground(ctx, r, YELLOW);
    grp(ctx, 396, 168, P.act * P.t * 1.6, 0, 0, 1, 1, () => sun(ctx, r, 396, 168, 26 + 5 * P.act, YELLOW));
    grp(ctx, 250, 622, -0.07 * P.an + 0.10 * P.st, -12 * P.an + 16 * P.st, 0, 1, 1, () => {
      // queue qui fouette
      const tw = 30 * P.st - 12 * P.an;
      const tail = [[190, 560], [120, 590], [84 - tw, 540 - tw * 0.6], [110 - tw * 1.4, 470 + tw * 0.4], [150 - tw, 500 - tw * 0.3]];
      wobblyPath(ctx, tail, r, 3, false); ctx.lineWidth = 9; ctx.strokeStyle = INK; ctx.stroke();
      wobblyPath(ctx, tail, rnd(sd), 3, false); ctx.lineWidth = 4; ctx.strokeStyle = FLESH; ctx.stroke();
      // jambes
      shape(ctx, r, [[214, 520], [204, 604], [176, 610], [176, 622], [236, 622], [246, 524]], RED, 5);
      shape(ctx, r, [[268, 524], [276, 606], [252, 612], [252, 624], [312, 624], [304, 520]], BLUE, 5);
      // corps
      shape(ctx, r, [[196, 330], [320, 330], [344, 440], [330, 540], [190, 540], [176, 440]], BLUE, 6);
      shape(ctx, r, [[258, 330], [320, 330], [344, 440], [330, 540], [258, 540]], RED, 4);
      hatch(ctx, r, 200, 380, 200, 520, 12, 26, 0.15);
      for (let i = 0; i < 4; i++) blob(ctx, r, 258, 362 + i * 46, 7, 7, YELLOW, 3);
      // bras et baluchon : il l'abat comme une massue
      grp(ctx, 322, 356, -0.40 * P.an + 0.5 * P.st, 0, 0, 1, 1, () => {
        shape(ctx, r, [[322, 356], [398, 300], [410, 316], [336, 392]], YELLOW, 5);
        wobblyPath(ctx, [[420, 330], [330, 150]], r, 2, false); ctx.lineWidth = 7; ctx.strokeStyle = INK; ctx.stroke();
        blob(ctx, r, 322, 150, 34, 30, FLESH, 5); hatch(ctx, r, 300, 140, 340, 140, 6, 22, 1.4);
      });
      grp(ctx, 196, 356, 0.35 * P.an - 0.55 * P.st, 0, 0, 1, 1, () => shape(ctx, r, [[196, 356], [128, 420], [142, 436], [206, 392]], YELLOW, 5));
      // tête
      grp(ctx, 258, 326, -0.10 * P.an + 0.12 * P.st, 0, 0, 1, 1, () => {
        shape(ctx, r, [[176, 250], [214, 206], [286, 204], [340, 244], [404, 284], [396, 300], [330, 318 + 10 * P.st], [230, 326], [184, 300]], FLESH, 6);
        blob(ctx, r, 206, 214, 34, 34, FLESH, 6); blob(ctx, r, 208, 216, 18, 18, RED, 3);
        eye(ctx, r, 300, 252, 17 + 5 * P.st, P.st > 0.5 ? RED : YELLOW, 0.3 - 0.12 * P.st);
        blob(ctx, r, 402, 290, 9, 9, INK, 0);
        ctx.lineWidth = 2; ctx.strokeStyle = INK;
        for (let i = -2; i <= 2; i++) { ctx.beginPath(); ctx.moveTo(376, 294); ctx.lineTo(430 + r() * 16, 290 + i * (13 + 6 * P.st)); ctx.stroke(); }
        wobblyPath(ctx, [[330, 308 + 8 * P.st], [362, 306], [384, 298]], r, 1.5, false); ctx.lineWidth = 3; ctx.stroke();
        shape(ctx, r, [[344, 306], [348, 322 + 8 * P.st], [356, 306]], CREAM, 2.5);
        // bonnet de fou : les pointes retombent avec un temps de retard
        grp(ctx, 190, 226, -0.30 * P.st + 0.15 * P.an, 0, 0, 1, 1, () => { shape(ctx, r, [[190, 226], [150, 150], [112, 130], [176, 132], [236, 196]], RED, 6); blob(ctx, r, 108, 128, 11, 11, YELLOW, 4); });
        grp(ctx, 262, 200, -0.35 * P.st + 0.18 * P.an, 0, 0, 1, 1, () => { shape(ctx, r, [[236, 196], [262, 118], [306, 96], [296, 150], [300, 206]], BLUE, 6); blob(ctx, r, 310, 92, 11, 11, YELLOW, 4); });
      });
    });
  }

  function toad(ctx, P) {
    P = P || Z; const r = rnd(23 + 977 * (P.f % 3)); frame(ctx, r, 'VII', 'LE CRAPAUD', '#f1e7cf'); ground(ctx, r, YELLOW);
    // pattes arrière
    blob(ctx, r, 140, 560, 78, 52, GREEN, 6); blob(ctx, r, 372, 560, 78, 52, GREEN, 6);
    shape(ctx, r, [[70, 596], [44, 622], [84, 614], [100, 628], [124, 612], [160, 624], [170, 600]], GREEN, 5);
    shape(ctx, r, [[342, 600], [352, 624], [388, 612], [412, 628], [428, 614], [468, 622], [442, 596]], GREEN, 5);
    const puff = 0.24 * P.act * (1 + 0.10 * Math.sin(P.t * 9));
    grp(ctx, 256, 604, 0, 0, 0, 1 + 0.05 * P.an - 0.015 * P.act, 1 - 0.07 * P.an + 0.035 * P.act, () => {
      // corps, et la gorge qui se gonfle
      blob(ctx, r, 256, 470, 150, 130, GREEN, 7);
      blob(ctx, r, 256, 510 - 8 * P.act, 96 * (1 + puff), 84 * (1 + puff), FLESH, 4);
      hatch(ctx, r, 180, 500, 330, 500, 16, 30, 1.7);
      // armure
      shape(ctx, r, [[150, 420], [362, 420], [344, 470], [168, 470]], RED, 5);
      for (let i = 0; i < 6; i++) blob(ctx, r, 178 + i * 31, 444, 7, 7, YELLOW, 3);
      // pattes avant
      shape(ctx, r, [[150, 470], [116, 560], [96, 590], [130, 584], [146, 598], [166, 582], [188, 590], [180, 500]], GREEN, 6);
      shape(ctx, r, [[344, 462], [398, 478], [404, 510 - 30 * P.act], [352, 520], [330, 496]], GREEN, 6);
      // tête
      blob(ctx, r, 256, 330, 156, 96, GREEN, 7);
      wobblyPath(ctx, [[120, 350], [190, 384 + 10 * P.act], [256, 390 + 14 * P.act], [322, 384 + 10 * P.act], [392, 350]], r, 2, false); ctx.lineWidth = 6; ctx.strokeStyle = INK; ctx.stroke();
      blob(ctx, r, 226, 316, 5, 4, INK, 0); blob(ctx, r, 286, 316, 5, 4, INK, 0);
      const er = 40 - 5 * P.an + 6 * P.act;
      eye(ctx, r, 170, 262, er, YELLOW, 0.3 - 0.1 * P.act); eye(ctx, r, 342, 262, er, YELLOW, 0.3 - 0.1 * P.act);
      const rw = rnd(5);
      for (let i = 0; i < 14; i++) blob(ctx, r, 130 + rw() * 250, 300 + rw() * 60, 5 + rw() * 5, 5 + rw() * 4, null, 2.5);
      // couronne qui saute
      grp(ctx, 256, 232, -0.12 * P.hop * P.st, 0, 10 * P.an - 26 * P.hop * (P.st > 0 ? 1 : 0), 1, 1, () => {
        shape(ctx, r, [[196, 232], [186, 160], [222, 196], [256, 140], [290, 196], [326, 160], [316, 232]], YELLOW, 6);
        blob(ctx, r, 256, 208, 9, 9, RED, 3); blob(ctx, r, 214, 214, 6, 6, BLUE, 3); blob(ctx, r, 298, 214, 6, 6, BLUE, 3);
      });
      // épée, devant le crapaud : il prend son élan puis la dresse
      grp(ctx, 376, 506, 0.22 * P.an - 0.07 * P.act, 0, 16 * P.an - 30 * P.act, 1, 1, () => {
        shape(ctx, r, [[366, 196], [386, 196], [392, 452], [360, 452]], CREAM, 6);
        wobblyPath(ctx, [[376, 214], [376, 442]], r, 1.5, false); ctx.lineWidth = 2.5; ctx.strokeStyle = INK; ctx.stroke();
        shape(ctx, r, [[366, 196], [376, 150], [386, 196]], CREAM, 6);
        hatch(ctx, r, 380, 230, 384, 430, 14, 7, 0.2);
        shape(ctx, r, [[322, 452], [430, 452], [430, 474], [322, 474]], YELLOW, 6);
        shape(ctx, r, [[365, 474], [387, 474], [387, 548], [365, 548]], RED, 5);
        blob(ctx, r, 376, 560, 13, 13, YELLOW, 5);
        // patte qui serre la poignée
        shape(ctx, r, [[346, 486], [360, 480], [394, 482], [408, 492], [408, 520], [394, 532], [358, 532], [344, 520]], GREEN, 6);
        ctx.lineWidth = 3; ctx.strokeStyle = INK;
        for (let i = 0; i < 3; i++) { ctx.beginPath(); ctx.moveTo(350, 496 + i * 11); ctx.lineTo(402, 494 + i * 11); ctx.stroke(); }
      });
    });
  }

  function owl(ctx, P) {
    P = P || Z; const sd = 37 + 977 * (P.f % 3);
    const r = rnd(sd); frame(ctx, r, 'V', 'LE HIBOU', '#f1e7cf'); ground(ctx, r, YELLOW);
    // colonnes
    shape(ctx, r, [[62, 140], [108, 140], [108, 600], [62, 600]], BLUE, 5); shape(ctx, r, [[404, 140], [450, 140], [450, 600], [404, 600]], BLUE, 5);
    hatch(ctx, r, 70, 160, 70, 590, 30, 30, 0); hatch(ctx, r, 412, 160, 412, 590, 30, 30, 0);
    shape(ctx, r, [[52, 118], [118, 118], [118, 142], [52, 142]], YELLOW, 5); shape(ctx, r, [[394, 118], [460, 118], [460, 142], [394, 142]], YELLOW, 5);
    // auréole qui jaillit derrière lui
    if (P.act > 0.03) { const R = 150 * P.act; for (let i = 0; i < 18; i++) { const a = i / 18 * Math.PI * 2 + P.t * 0.5, l = (i % 2 ? 1.0 : 0.78) * R; shape(ctx, r, [[256 + Math.cos(a - 0.17) * 60, 262 + Math.sin(a - 0.17) * 60], [256 + Math.cos(a) * (60 + l), 262 + Math.sin(a) * (60 + l)], [256 + Math.cos(a + 0.17) * 60, 262 + Math.sin(a + 0.17) * 60]], i % 2 ? RED : YELLOW, 2.5); } }
    // manteau qui s'ouvre
    const w = 22 * P.act - 10 * P.an;
    shape(ctx, r, [[176, 330], [336, 330], [398 + w, 520], [380 + w, 604], [132 - w, 604], [114 - w, 520]], RED, 7);
    shape(ctx, r, [[222, 340], [290, 340], [316, 604], [196, 604]], CREAM, 5);
    for (let row = 0; row < 6; row++) for (let i = 0; i < 3; i++) {
      const x = 226 + i * 30 + (row % 2) * 8, y = 372 + row * 38 + 5 * P.act * Math.sin(P.t * 10 + row * 1.3);
      wobblyPath(ctx, [[x - 12, y], [x, y + 14], [x + 12, y]], r, 1.5, false); ctx.lineWidth = 3; ctx.strokeStyle = INK; ctx.stroke();
    }
    hatch(ctx, r, 130, 520, 190, 590, 10, 30, 1.2); hatch(ctx, r, 330, 590, 384, 520, 10, 30, 1.9);
    // crosse levée
    grp(ctx, 152, 610, 0.05 * P.an - 0.06 * P.act, 0, 10 * P.an - 30 * P.act, 1, 1, () => {
      const cr = [[152, 610], [152, 250], [150, 214], [176, 196], [198, 216], [186, 240], [170, 232]];
      wobblyPath(ctx, cr, r, 2, false); ctx.lineWidth = 9; ctx.strokeStyle = INK; ctx.stroke();
      wobblyPath(ctx, cr, rnd(sd), 2, false); ctx.lineWidth = 4; ctx.strokeStyle = YELLOW; ctx.stroke();
      shape(ctx, r, [[124, 440], [176, 424], [184, 452], [132, 470]], FLESH, 5);
    });
    // tête : elle penche pendant l'élan, puis se redresse d'un coup, les yeux grands ouverts
    grp(ctx, 256, 330, 0.30 * P.an, 0, -8 * P.act, 1, 1, () => {
      shape(ctx, r, [[160, 250], [146, 150], [204, 196], [256, 186], [308, 196], [366, 150], [352, 250], [340, 320], [256, 350], [172, 320]], FLESH, 7);
      if (P.an > 0.55) {
        blob(ctx, r, 210, 256, 44, 44, FLESH, 5); blob(ctx, r, 302, 256, 44, 44, FLESH, 5);
        line(ctx, r, [[176, 258], [210, 272], [244, 258]], 5, INK, 1.5); line(ctx, r, [[268, 258], [302, 272], [336, 258]], 5, INK, 1.5);
      } else {
        eye(ctx, r, 210, 256, 44 + 5 * P.act, P.act > 0.4 ? RED : YELLOW, 0.3 - 0.14 * P.act); eye(ctx, r, 302, 256, 44 + 5 * P.act, P.act > 0.4 ? RED : YELLOW, 0.3 - 0.14 * P.act);
      }
      blob(ctx, r, 210, 256, 54 + 5 * P.act, 54 + 5 * P.act, null, 2.5); blob(ctx, r, 302, 256, 54 + 5 * P.act, 54 + 5 * P.act, null, 2.5);
      shape(ctx, r, [[240, 288], [256, 330 + 6 * P.act], [272, 288]], YELLOW, 5);
      // tiare
      grp(ctx, 256, 192, 0, 0, -20 * P.hop * (P.act > 0 ? 1 : 0), 1, 1, () => {
        shape(ctx, r, [[206, 192], [216, 150], [296, 150], [306, 192]], RED, 6);
        shape(ctx, r, [[220, 150], [228, 116], [284, 116], [292, 150]], YELLOW, 6);
        shape(ctx, r, [[234, 116], [256, 84], [278, 116]], RED, 6);
        blob(ctx, r, 256, 76, 8 + 5 * P.act, 8 + 5 * P.act, YELLOW, 3);
      });
    });
  }

  function snake(ctx, P) {
    P = P || Z; const sd = 53 + 977 * (P.f % 3);
    const r = rnd(sd); frame(ctx, r, 'I', 'LE SERPENT', '#f1e7cf'); ground(ctx, r, YELLOW);
    const hop = P.hop * (P.act > 0 ? 1 : 0);
    // table
    shape(ctx, r, [[70, 470], [442, 470], [442, 500], [70, 500]], FLESH, 6);
    shape(ctx, r, [[96, 500], [118, 500], [112, 604], [100, 604]], FLESH, 5); shape(ctx, r, [[394, 500], [416, 500], [412, 604], [400, 604]], FLESH, 5);
    hatch(ctx, r, 84, 478, 430, 478, 30, 16, 1.2);
    // objets qui sautent sur la table
    grp(ctx, 119, 470, -0.2 * hop, 0, -22 * hop, 1, 1, () => shape(ctx, r, [[104, 470], [98, 430], [140, 430], [134, 470]], YELLOW, 5));
    blob(ctx, r, 180, 456 - 30 * hop, 14, 14, RED, 4); blob(ctx, r, 216, 460 - 18 * hop, 10, 10, BLUE, 4);
    grp(ctx, 384, 470, 0.15 * hop, 0, -14 * hop, 1, 1, () => shape(ctx, r, [[360, 470], [372, 420], [396, 420], [408, 470]], BLUE, 5));
    // corps enroulé : la tête recule, puis frappe
    const hx = -20 * P.an + 26 * P.st, hy = 8 * P.an - 4 * P.st;
    const body = [[256, 470], [330, 452], [356, 400], [318, 356], [236, 352], [176, 316], [178, 250], [236 + hx * 0.4, 214 + hy * 0.4], [300 + hx, 222 + hy], [330 + hx, 260 + hy]];
    wobblyPath(ctx, body, r, 2, false); ctx.lineWidth = 62; ctx.strokeStyle = INK; ctx.lineCap = 'round'; ctx.lineJoin = 'round'; ctx.stroke();
    wobblyPath(ctx, body, rnd(sd), 2, false); ctx.lineWidth = 48; ctx.strokeStyle = BLUE; ctx.stroke();
    // les écailles coulent le long du corps
    ctx.setLineDash([10, 22]); ctx.lineDashOffset = -P.act * P.t * 46; wobblyPath(ctx, body, rnd(sd), 2, false); ctx.lineWidth = 20; ctx.strokeStyle = YELLOW; ctx.stroke(); ctx.setLineDash([]); ctx.lineDashOffset = 0;
    hatch(ctx, r, 300, 372, 348, 440, 8, 18, 0.3); hatch(ctx, r, 186, 262, 190, 310, 6, 18, 0.2);
    // tête
    grp(ctx, 330, 250, 0.10 * P.st - 0.08 * P.an, hx, hy, 1, 1, () => {
      if (P.st > 0.3) shape(ctx, r, [[336, 288], [392, 284], [414, 262], [404, 300 + 14 * P.st], [344, 306 + 10 * P.st]], RED, 5);
      shape(ctx, r, [[296, 232], [340, 214], [396, 226], [420, 256], [392, 286], [336, 292], [300, 276]], BLUE, 7);
      if (P.st > 0.3) { shape(ctx, r, [[384, 284], [390, 304], [398, 282]], CREAM, 2.5); shape(ctx, r, [[362, 288], [367, 304], [374, 287]], CREAM, 2.5); }
      eye(ctx, r, 356, 246, 17 + 4 * P.act, P.act > 0.4 ? RED : YELLOW, 0.3 - 0.1 * P.act);
      blob(ctx, r, 404, 250, 3.5, 3.5, INK, 0);
      const tl = 1 + 0.9 * P.st;
      wobblyPath(ctx, [[418, 262], [418 + 34 * tl, 268], [418 + 52 * tl, 252]], r, 1.5, false); ctx.lineWidth = 4; ctx.strokeStyle = RED; ctx.stroke();
      wobblyPath(ctx, [[418 + 34 * tl, 268], [418 + 50 * tl, 284]], r, 1.5, false); ctx.stroke();
      // chapeau du bateleur, en retard sur la tête
      grp(ctx, 330, 190, -0.16 * hop, -10 * P.st * hop, -20 * hop, 1, 1, () => {
        shape(ctx, r, [[262, 208], [222, 176], [262, 150], [330, 150], [392, 164], [440, 196], [398, 216], [330, 210]], YELLOW, 6);
        shape(ctx, r, [[300, 156], [310, 118], [362, 122], [372, 162]], RED, 6);
      });
    });
    // baguette : l'étincelle grossit et tourne
    grp(ctx, 150, 250, -0.20 * P.an + 0.30 * P.st, 0, 0, 1, 1, () => {
      wobblyPath(ctx, [[150, 250], [96, 160]], r, 2, false); ctx.lineWidth = 8; ctx.strokeStyle = INK; ctx.stroke();
      const sr = 10 + 8 * P.act, n = 6 + (P.act > 0.5 ? 6 : 0);
      for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2 + P.act * P.t * 3, l0 = sr + 8, l1 = sr + 20 + 22 * P.act * (i % 2 ? 1 : 0.5); ctx.beginPath(); ctx.moveTo(92 + Math.cos(a) * l0, 152 + Math.sin(a) * l0); ctx.lineTo(92 + Math.cos(a) * l1, 152 + Math.sin(a) * l1); ctx.lineWidth = 2.5 + P.act; ctx.strokeStyle = INK; ctx.stroke(); }
      blob(ctx, r, 92, 152, sr, sr, P.act > 0.4 ? RED : YELLOW, 4);
    });
  }

  // ---------- Bestiaire du Paradis, le possédé et Melchisédech (même trait, mêmes aplats) ----------
  function line(ctx, r, pts, lw, color, amp) {
    wobblyPath(ctx, pts, r, amp === undefined ? 2 : amp, false);
    ctx.lineWidth = lw; ctx.strokeStyle = color || INK; ctx.lineCap = 'round'; ctx.lineJoin = 'round'; ctx.stroke();
  }
  function limb(ctx, r, pts, lw, color) { line(ctx, r, pts, lw + 5, INK, 0); line(ctx, r, pts, lw, color, 0); }

  // Œil en amande qui fixe le joueur.
  function almond(ctx, r, cx, cy, w, h, iris, rot, slit, open) {
    ctx.save(); ctx.translate(cx, cy); ctx.rotate(rot || 0);
    const old = AMP; AMP = Math.min(2.2, w * 0.06);
    if (open !== undefined && open < 0.25) { line(ctx, r, [[-w, 0], [-w * 0.5, h * 0.35], [w * 0.5, h * 0.35], [w, 0]], Math.max(2.5, w * 0.13), INK, AMP); AMP = old; ctx.restore(); return; }
    const k = open === undefined ? 1 : Math.min(1.25, open);
    shape(ctx, r, [[-w, 0], [-w * 0.55, -h * 0.8 * k], [0, -h * k], [w * 0.55, -h * 0.8 * k], [w, 0], [w * 0.55, h * 0.8 * k], [0, h * k], [-w * 0.55, h * 0.8 * k]], CREAM, Math.max(2.5, w * 0.13));
    blob(ctx, r, 0, 0, h * 0.8, h * 0.8 * Math.min(1, k), iris, Math.max(1.5, w * 0.07));
    if (slit) blob(ctx, r, 0, 0, h * 0.17, h * 0.62 * Math.min(1, k), INK, 0); else blob(ctx, r, 0, 0, h * 0.36, h * 0.36 * Math.min(1, k), INK, 0);
    AMP = old; ctx.restore();
  }
  // Clignement : chaque œil a son rythme ; pendant l'action, tous restent grands ouverts.
  function blink(P, i) {
    if (!P.t && !P.f) return 1;
    const ph = (P.t * 0.55 + (i * 0.618) % 1) % 1;
    return ph > 0.9 ? 0 : 1 + 0.2 * P.act;
  }

  function feather(ctx, r, x, y, ang, len, wid, fill, lw, iris) {
    const dx = Math.cos(ang), dy = Math.sin(ang), px = -dy, py = dx;
    const P = (t, s) => [x + dx * len * t + px * wid * s, y + dy * len * t + py * wid * s];
    shape(ctx, r, [P(0, 0.35), P(0.35, 1), P(0.8, 0.85), P(1, 0), P(0.8, -0.85), P(0.35, -1), P(0, -0.35)], fill, lw || 5);
    if (iris) { const c = P(0.66, 0); almond(ctx, r, c[0], c[1], wid * 0.66, wid * 0.42, iris, ang + Math.PI / 2, 0, blink(CUR, Math.round(ang * 7 + len))); }
    else line(ctx, r, [P(0.2, 0), P(0.86, 0)], 2, INK, 1);
  }
  let CUR = Z;
  function fan(ctx, r, x, y, a0, a1, n, len0, len1, wid, fills, lw, iris) {
    for (let i = 0; i < n; i++) {
      const t = n > 1 ? i / (n - 1) : 0;
      feather(ctx, r, x, y, (a0 + (a1 - a0) * t) * Math.PI / 180, len0 + (len1 - len0) * t, wid, fills[i % fills.length], lw, iris);
    }
  }
  function rays(ctx, r, cx, cy, r0, r1, r2, n, c1, c2, lw) {
    const half = Math.PI / n * 0.62;
    for (let i = 0; i < n; i++) {
      const a = i / n * Math.PI * 2, l = i % 2 ? r2 : r1;
      shape(ctx, r, [[cx + Math.cos(a - half) * r0, cy + Math.sin(a - half) * r0], [cx + Math.cos(a) * l, cy + Math.sin(a) * l], [cx + Math.cos(a + half) * r0, cy + Math.sin(a + half) * r0]], i % 2 ? c2 : c1, lw || 2.5);
    }
  }
  function ring(ctx, r, cx, cy, rxo, ryo, rxi, ryi, fill, lw) {
    wobblyPath(ctx, ellipsePts(cx, cy, rxo, ryo, 40), r, 2.2, true);
    wobblyPath(ctx, ellipsePts(cx, cy, rxi, ryi, 32), r, 2.2, true, true);
    ctx.fillStyle = fill; ctx.fill('evenodd');
    ctx.lineWidth = lw; ctx.strokeStyle = INK; ctx.lineJoin = 'round'; ctx.stroke();
  }
  function clouds(ctx, r, y0) {
    const row = (y, step, off) => {
      const pts = [[30, H]];
      for (let x = 30 - off; x < 490; x += step) for (let k = 0; k <= 5; k++) { const a = Math.PI + Math.PI * k / 5; pts.push([x + step / 2 + Math.cos(a) * step / 2, y + Math.sin(a) * step * 0.42]); }
      pts.push([490, H]); shape(ctx, r, pts, CREAM, 5);
    };
    row(y0, 78, 22); hatch(ctx, r, 60, y0 + 14, 452, y0 + 14, 24, 13, 1.2);
    row(y0 + 38, 62, 0); hatch(ctx, r, 70, y0 + 54, 440, y0 + 54, 20, 13, 1.2);
  }
  function card(ctx, seed, numeral, name, sky, draw) {
    const r = rnd(seed + 977 * (CUR.f % 3));
    ctx.fillStyle = CREAM; ctx.fillRect(0, 0, W, H);
    ctx.fillStyle = sky; ctx.fillRect(40, 96, W - 80, H - 208);
    ctx.save(); ctx.beginPath(); ctx.rect(40, 96, W - 80, H - 208); ctx.clip(); draw(r); ctx.restore();
    shape(ctx, r, [[18, 18], [W - 18, 18], [W - 18, H - 18], [18, H - 18]], null, 9);
    shape(ctx, r, [[40, 96], [W - 40, 96], [W - 40, H - 112], [40, H - 112]], null, 4);
    shape(ctx, r, [[40, 40], [W - 40, 40], [W - 40, 96], [40, 96]], null, 4);
    shape(ctx, r, [[40, H - 112], [W - 40, H - 112], [W - 40, H - 42], [40, H - 42]], null, 4);
    ctx.fillStyle = INK; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    if (numeral) { ctx.font = 'bold 38px Georgia, "DejaVu Serif", serif'; ctx.fillText(numeral, W / 2, 70); }
    else almond(ctx, r, W / 2, 68, 30, 15, RED, 0, true);
    const label = name.split('').join(' '); let size = 40;
    do { ctx.font = 'bold ' + size + 'px Georgia, "DejaVu Serif", serif'; size -= 2; } while (ctx.measureText(label).width > 404 && size > 18);
    ctx.fillStyle = INK; ctx.fillText(label, W / 2, H - 76);
  }

  function gabriel(ctx, P) {
    P = CUR = P || Z; const fl = 5 * Math.sin(P.t * 3) * (P.t ? 1 : 0) + 10 * P.act - 6 * P.an;
    card(ctx, 71, 'XX', 'GABRIEL', '#f1e7cf', r => {
      rays(ctx, r, 256, 226, 58, 98 + 30 * P.act, 124 + 40 * P.act, 18, YELLOW, RED); blob(ctx, r, 256, 226, 62, 62, YELLOW, 5);
      fan(ctx, r, 214, 344, 140 - fl * 0.3, 255 + fl, 7, 120, 190, 25, [CREAM], 5, BLUE);
      fan(ctx, r, 298, 344, 40 + fl * 0.3, -75 - fl, 7, 120, 190, 25, [CREAM], 5, BLUE);
      // robe couverte d'yeux
      shape(ctx, r, [[204, 322], [308, 322], [334, 470], [356, 700], [156, 700], [178, 470]], BLUE, 6);
      const re = rnd(9);
      [[256, 404, 34, 20, RED, 1], [212, 462, 17, 10, YELLOW], [300, 456, 17, 10, YELLOW], [240, 506, 20, 12, YELLOW], [290, 520, 16, 10, YELLOW], [198, 546, 17, 10, YELLOW],
       [256, 566, 21, 13, RED, 1], [318, 566, 16, 10, YELLOW], [218, 598, 16, 10, YELLOW], [296, 604, 18, 11, YELLOW], [226, 372, 12, 7, YELLOW], [288, 368, 12, 7, YELLOW]]
        .forEach((e, i) => almond(ctx, r, e[0], e[1], e[2], e[3], P.act > 0.5 ? RED : e[4], (re() - 0.5) * 0.5, e[5] || P.act > 0.5, blink(P, i)));
      // bras gauche qui pend, main aux doigts trop longs
      shape(ctx, r, [[206, 328], [182, 336], [136, 440], [160, 452], [216, 374]], YELLOW, 5);
      const fk = 1 + 0.45 * P.act + 0.06 * Math.sin(P.t * 5) * (P.t ? 1 : 0);
      [[134, 470, 118, 540], [142, 474, 134, 552], [150, 476, 150, 558], [158, 474, 166, 550], [164, 468, 180, 534]].forEach(f => limb(ctx, r, [[f[0], f[1]], [f[0] + (f[2] - f[0]) * fk, f[1] + (f[3] - f[1]) * fk]], 5, FLESH));
      blob(ctx, r, 148, 458, 19, 19, FLESH, 5); almond(ctx, r, 148, 458, 11, 7, RED, 0, 1, blink(P, 31));
      // tête sans visage : un seul œil
      blob(ctx, r, 256, 240, 42, 50, FLESH, 6);
      almond(ctx, r, 252, 228, 26, 16, RED, 0, P.act > 0.5, 1 + 0.25 * P.act - 0.7 * P.an);
      // trompette du Jugement : elle sonne
      grp(ctx, 266, 264, 0.10 * P.an - 0.06 * P.act, 0, 0, 1, 1, () => {
        if (P.act > 0.05) for (let i = 0; i < 5; i++) { const a = -0.95 + i * 0.28, l0 = 40, l1 = 40 + 46 * P.act * (i % 2 ? 1 : 0.7); line(ctx, r, [[452 + Math.cos(a) * l0, 172 + Math.sin(a) * l0], [452 + Math.cos(a) * l1, 172 + Math.sin(a) * l1]], 4, INK, 1); }
        shape(ctx, r, [[262, 258], [268, 272], [420, 198], [414, 184]], YELLOW, 5);
        const bl = 1 + 0.22 * P.act;
        shape(ctx, r, [[406, 176], [430, 210], [430 + 40 * bl, 210 - 8 * bl], [406 + 34 * bl, 176 - 38 * bl]], YELLOW, 6);
        blob(ctx, r, 456, 170, 9, 30, INK, 0);
        shape(ctx, r, [[372, 222], [410, 204], [420, 276 + 6 * Math.sin(P.t * 6)], [396, 260], [382, 286 + 6 * Math.sin(P.t * 6 + 1)]], RED, 5);
        almond(ctx, r, 396, 240, 10, 6, YELLOW, 1.2);
        shape(ctx, r, [[300, 326], [328, 334], [366, 252], [344, 238]], YELLOW, 5);
        blob(ctx, r, 354, 238, 14, 14, FLESH, 5);
      });
      clouds(ctx, r, 612);
    });
  }

  function wheel(ctx, P) {
    P = CUR = P || Z;
    card(ctx, 83, 'X', 'LA ROUE', '#f1e7cf', r => {
      const cx = 256, cy = 362, sp = P.t * 0.5 + P.act * P.t * 1.2, fl = (P.f % 2) * 10 * (P.t ? 1 : 0);
      rays(ctx, r, cx, cy, 150, 198 + fl + 20 * P.act, 226 - fl + 26 * P.act, 24, RED, YELLOW);
      ring(ctx, r, cx, cy, 78, 190, 48, 160, BLUE, 6);
      for (let i = 0; i < 12; i++) { const a = (i + 0.5) / 12 * Math.PI * 2 - sp * 0.7; almond(ctx, r, cx + Math.cos(a) * 63, cy + Math.sin(a) * 175, 13, 8, YELLOW, Math.atan2(175 * Math.cos(a), -63 * Math.sin(a)), 0, blink(P, i)); }
      for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2 + 0.39 + sp; limb(ctx, r, [[cx + Math.cos(a) * 50, cy + Math.sin(a) * 50], [cx + Math.cos(a) * 118, cy + Math.sin(a) * 118]], 5, RED); }
      ring(ctx, r, cx, cy, 152, 152, 114, 114, YELLOW, 7);
      for (let i = 0; i < 12; i++) { const a = i / 12 * Math.PI * 2 + sp; almond(ctx, r, cx + Math.cos(a) * 133, cy + Math.sin(a) * 133, 16, 10, P.act > 0.5 ? RED : BLUE, a + Math.PI / 2, 0, blink(P, i + 12)); }
      blob(ctx, r, cx, cy, 62 + 6 * P.act, 62 + 6 * P.act, INK, 0);
      almond(ctx, r, cx, cy, 52 + 6 * P.act, 33, RED, 0, 1, 1 + 0.25 * P.act - 0.85 * P.an);
      clouds(ctx, r, 618);
    });
  }

  function seraph(ctx, P) {
    P = CUR = P || Z; const fl = 4 * Math.sin(P.t * 4) * (P.t ? 1 : 0), op = 30 * P.act - 6 * P.an;
    card(ctx, 97, 'XIV', 'LE SERAPHIN', '#f1e7cf', r => {
      rays(ctx, r, 256, 356, 150, 186 + 24 * P.act, 206 + 30 * P.act, 28, YELLOW, P.act > 0.5 ? RED : YELLOW, 2.5);
      blob(ctx, r, 256, 356, 154, 154, YELLOW, 5);
      // ailes du milieu, déployées, un œil par plume
      fan(ctx, r, 238, 380, 162 - fl, 200 + fl, 3, 170, 196, 30, [RED], 5, YELLOW);
      fan(ctx, r, 274, 380, 18 + fl, -20 - fl, 3, 170, 196, 30, [RED], 5, YELLOW);
      // pieds nus, puis les ailes du bas qui les cachent mal
      const kick = 8 * Math.sin(P.t * 5) * (P.t ? 1 : 0);
      shape(ctx, r, [[236, 580], [252, 580], [252, 650 + kick], [216, 662 + kick], [214, 646 + kick], [236, 638 + kick]], FLESH, 5);
      shape(ctx, r, [[276, 580], [260, 580], [260, 650 - kick], [296, 662 - kick], [298, 646 - kick], [276, 638 - kick]], FLESH, 5);
      fan(ctx, r, 244, 400, 124 + fl, 101, 3, 196, 226, 31, [RED], 5);
      fan(ctx, r, 268, 400, 56 - fl, 79, 3, 196, 226, 31, [RED], 5);
      // tête dans l'ombre : un œil, des dents
      blob(ctx, r, 256, 262, 44, 58, INK, 0);
      almond(ctx, r, 256, 240, 21, 13, P.act > 0.5 ? RED : YELLOW, 0, P.act > 0.5, 1 + 0.25 * P.act);
      const mo = 12 * P.act;
      shape(ctx, r, [[237 - mo * 0.4, 280], [275 + mo * 0.4, 280], [271 + mo * 0.3, 297 + mo], [241 - mo * 0.3, 297 + mo]], CREAM, 2.5);
      for (let i = 1; i < 6; i++) line(ctx, r, [[237 + i * 6.3, 281], [237 + i * 6.3, 296 + mo]], 1.6, INK, 0);
      if (mo > 3) line(ctx, r, [[238, 289 + mo * 0.5], [274, 289 + mo * 0.5]], 2, INK, 0);
      // ailes du haut : presque refermées sur le visage, elles s'écartent quand il frappe
      fan(ctx, r, 238, 368, 232 - op, 254 - op * 0.9, 3, 226, 214, 30, [RED], 5);
      fan(ctx, r, 274, 368, 308 + op, 286 + op * 0.9, 3, 226, 214, 30, [RED], 5);
      blob(ctx, r, 256, 382, 32, 32, YELLOW, 5); almond(ctx, r, 256, 382, 21, 13, RED, Math.PI / 2, 1, blink(P, 3));
      clouds(ctx, r, 664);
    });
  }

  function cherub(ctx, P) {
    P = CUR = P || Z; const fl = 5 * Math.sin(P.t * 3.5) * (P.t ? 1 : 0) + 8 * P.act, bob = 4 * Math.sin(P.t * 2.5) * (P.t ? 1 : 0);
    card(ctx, 109, 'XXI', 'LE CHERUBIN', '#f1e7cf', r => {
      blob(ctx, r, 256, 266, 132, 132, YELLOW, 5);
      fan(ctx, r, 212, 376, 185 - fl * 0.4, 245 + fl, 5, 150, 195, 25, [CREAM], 5);
      fan(ctx, r, 300, 376, -5 + fl * 0.4, -65 - fl, 5, 150, 195, 25, [CREAM], 5);
      fan(ctx, r, 214, 392, 142, 106, 4, 150, 205, 27, [CREAM], 5, BLUE);
      fan(ctx, r, 298, 392, 38, 74, 4, 150, 205, 27, [CREAM], 5, BLUE);
      // jambes droites, sabots de veau
      [[226, 250], [262, 286]].forEach(l => {
        shape(ctx, r, [[l[0], 540], [l[1], 540], [l[1], 612], [l[0], 612]], FLESH, 5);
        shape(ctx, r, [[l[0] - 5, 612], [l[1] + 5, 612], [l[1] + 7, 636], [l[0] - 7, 636]], INK, 3);
        line(ctx, r, [[(l[0] + l[1]) / 2, 618], [(l[0] + l[1]) / 2, 634]], 2.5, CREAM, 0);
      });
      shape(ctx, r, [[206, 372], [306, 372], [328, 550], [184, 550]], BLUE, 6);
      shape(ctx, r, [[197, 446], [315, 446], [318, 468], [194, 468]], YELLOW, 5);
      // aigle (en haut)
      ctx.save(); ctx.translate(0, -bob - 10 * P.act);
      shape(ctx, r, [[232, 168], [240, 146], [250, 162], [258, 142], [266, 162], [278, 148], [280, 170]], CREAM, 4);
      blob(ctx, r, 256, 194, 37, 34, CREAM, 6);
      shape(ctx, r, [[262, 194], [302, 198], [290, 218], [282, 207], [262, 210]], YELLOW, 4);
      almond(ctx, r, 248, 186, 10, 6, YELLOW, 0.25); line(ctx, r, [[234, 174], [262, 182]], 4, INK, 1);
      if (P.act > 0.3) shape(ctx, r, [[262, 210], [296, 214 + 16 * P.act], [284, 226 + 16 * P.act], [262, 220]], YELLOW, 4);
      ctx.restore();
      // lion (à gauche)
      ctx.save(); ctx.translate(-bob - 8 * P.act, 0);
      rays(ctx, r, 176, 290, 40, 66 + 16 * P.act, 60 + 16 * P.act, 14, RED, RED, 3);
      blob(ctx, r, 176, 290, 45, 43, YELLOW, 6);
      almond(ctx, r, 160, 280, 9, 6, RED, 0); almond(ctx, r, 188, 280, 9, 6, RED, 0);
      shape(ctx, r, [[164, 296], [184, 296], [174, 308]], INK, 2);
      line(ctx, r, [[174, 308], [174, 316]], 3, INK, 0); line(ctx, r, [[160, 322], [174, 316], [188, 322]], 3, INK, 1);
      if (P.act > 0.3) { shape(ctx, r, [[160, 318], [188, 318], [184, 318 + 16 * P.act], [164, 318 + 16 * P.act]], INK, 2); shape(ctx, r, [[164, 318], [168, 326], [172, 318]], CREAM, 1.5); shape(ctx, r, [[176, 318], [180, 326], [184, 318]], CREAM, 1.5); }
      ctx.restore();
      // bœuf (à droite)
      ctx.save(); ctx.translate(bob + 8 * P.act, 0);
      shape(ctx, r, [[312, 262], [296, 244], [292, 212], [306, 236], [322, 250]], CREAM, 5);
      shape(ctx, r, [[354, 262], [370, 244], [374, 212], [360, 236], [344, 250]], CREAM, 5);
      blob(ctx, r, 334, 290, 44, 42, RED, 6);
      almond(ctx, r, 318, 280, 9, 6, YELLOW, 0); almond(ctx, r, 350, 280, 9, 6, YELLOW, 0);
      blob(ctx, r, 334, 310, 25, 16, FLESH, 4); blob(ctx, r, 325, 310, 3.5, 4.5, INK, 0); blob(ctx, r, 343, 310, 3.5, 4.5, INK, 0);
      ctx.restore();
      // homme (au centre), orbites vides
      blob(ctx, r, 256, 284, 44, 58, FLESH, 6);
      blob(ctx, r, 240, 274, 9, 11, INK, 0); blob(ctx, r, 272, 274, 9, 11, INK, 0);
      blob(ctx, r, 241, 276, 2.5 + 3 * P.act, 2.5 + 3 * P.act, P.act > 0.5 ? RED : YELLOW, 0); blob(ctx, r, 273, 276, 2.5 + 3 * P.act, 2.5 + 3 * P.act, P.act > 0.5 ? RED : YELLOW, 0);
      line(ctx, r, [[256, 272], [256, 300], [249, 303]], 3, INK, 1);
      line(ctx, r, [[228 - 6 * P.act, 310 - 4 * P.act], [242, 322 + 4 * P.act], [270, 322 + 4 * P.act], [284 + 6 * P.act, 310 - 4 * P.act]], 3.5, INK, 1);
      blob(ctx, r, 228, 300, 5, 5, RED, 0); blob(ctx, r, 284, 300, 5, 5, RED, 0);
      // mains jointes
      shape(ctx, r, [[243, 404], [256, 378], [269, 404], [265, 440], [247, 440]], FLESH, 5); line(ctx, r, [[256, 386], [256, 438]], 2.5, INK, 0);
      clouds(ctx, r, 652);
    });
  }

  function mini(ctx, r, kind, x, y, fill) {
    const old = AMP; AMP = 1.2;
    if (kind === 0) { shape(ctx, r, [[x - 13, y], [x - 15, y - 34], [x - 13, y - 48], [x - 5, y - 39], [x + 5, y - 39], [x + 13, y - 48], [x + 15, y - 34], [x + 13, y]], fill, 3.5); }
    if (kind === 1) { limb(ctx, r, [[x - 12, y - 6], [x - 30, y - 2], [x - 34, y - 16]], 3, fill); shape(ctx, r, [[x - 12, y], [x - 14, y - 24], [x - 4, y - 38], [x + 12, y - 34], [x + 24, y - 25], [x + 10, y - 19], [x + 12, y]], fill, 3.5); blob(ctx, r, x - 6, y - 40, 7, 7, fill, 3.5); }
    if (kind === 2) { blob(ctx, r, x - 10, y - 27, 7, 7, fill, 3.5); blob(ctx, r, x + 10, y - 27, 7, 7, fill, 3.5); blob(ctx, r, x, y - 13, 23, 14, fill, 3.5); }
    if (kind === 3) { limb(ctx, r, [[x - 16, y - 5], [x + 9, y - 6], [x + 10, y - 19], [x - 8, y - 22], [x - 6, y - 37], [x + 12, y - 39]], 7, fill); }
    AMP = old;
  }

  function melchisedech(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0;
    card(ctx, 131, null, 'MELCHISEDECH', BLUE, r => {
      const rs = rnd(4);
      for (let i = 0; i < 14; i++) { const x = 60 + rs() * 392, y = 110 + rs() * 250, s = (4 + rs() * 5) * (1 + 0.5 * live * Math.sin(P.t * 4 + i * 1.7)); shape(ctx, r, [[x, y - s * 2], [x + s * 0.5, y - s * 0.5], [x + s * 2, y], [x + s * 0.5, y + s * 0.5], [x, y + s * 2], [x - s * 0.5, y + s * 0.5], [x - s * 2, y], [x - s * 0.5, y - s * 0.5]], YELLOW, 2); }
      for (let i = 0; i < 36; i++) { const a = i / 36 * Math.PI * 2 + P.t * 0.15, l = (i % 2 ? 150 : 128) + 40 * P.act; line(ctx, r, [[256 + Math.cos(a) * 92, 214 + Math.sin(a) * 92], [256 + Math.cos(a) * l, 214 + Math.sin(a) * l]], 2.5, CREAM, 0); }
      blob(ctx, r, 256, 214, 82, 82, YELLOW, 5);
      // sol : les quatre âmes, minuscules
      shape(ctx, r, [[30, 652], [150, 646], [300, 654], [490, 644], [490, 700], [30, 700]], YELLOW, 4);
      // bras trop longs
      shape(ctx, r, [[202, 328], [108, 404], [122, 428], [216, 372]], RED, 6);
      shape(ctx, r, [[310, 328], [404, 404], [390, 428], [296, 372]], RED, 6);
      // robe
      shape(ctx, r, [[196, 318], [316, 318], [350, 470], [378, 606], [342, 590], [312, 616], [284, 592], [256, 618], [228, 592], [200, 616], [170, 590], [134, 606], [162, 470]], RED, 7);
      shape(ctx, r, [[234, 322], [278, 322], [290, 574], [256, 600], [222, 574]], CREAM, 5);
      for (let i = 0; i < 3; i++) almond(ctx, r, 256, 388 + i * 64, 17, 10, P.act > 0.5 ? RED : YELLOW, 0, P.act > 0.5, blink(P, i));
      hatch(ctx, r, 176, 480, 190, 570, 9, 26, 1.35); hatch(ctx, r, 336, 480, 322, 570, 9, 26, 1.8);
      // cou, tête : paupières closes, sourire, troisième œil ouvert
      shape(ctx, r, [[245, 256], [267, 256], [270, 326], [242, 326]], FLESH, 5);
      blob(ctx, r, 256, 224, 35, 45, CREAM, 6);
      // au repos les paupières sont closes ; quand il agit, tout s'ouvre
      if (P.act > 0.4) { almond(ctx, r, 243, 224, 9, 6, RED, 0, 1); almond(ctx, r, 269, 224, 9, 6, RED, 0, 1); }
      else { line(ctx, r, [[235, 222], [243, 229], [251, 222]], 3, INK, 1); line(ctx, r, [[261, 222], [269, 229], [277, 222]], 3, INK, 1); }
      line(ctx, r, [[236 - 4 * P.act, 242 - 2 * P.act], [256, 254 + 4 * P.act], [276 + 4 * P.act, 242 - 2 * P.act]], 3, INK, 1);
      almond(ctx, r, 256, 202, 11 + 3 * P.act, 7, RED, Math.PI / 2, 1, blink(P, 5));
      shape(ctx, r, [[222, 190], [210, 126], [236, 158], [256, 108], [276, 158], [302, 126], [290, 190]], YELLOW, 6);
      blob(ctx, r, 256, 168, 7, 7, RED, 3); blob(ctx, r, 232, 174, 5, 5, BLUE, 2.5); blob(ctx, r, 280, 174, 5, 5, BLUE, 2.5);
      // main droite : le calice qui déborde
      limb(ctx, r, [[386, 376], [386, 440 + (30 + 40 * live * ((P.t * 0.7) % 1))]], 4, RED); limb(ctx, r, [[420, 380], [422, 410 + (30 + 50 * live * ((P.t * 0.7 + 0.5) % 1))]], 4, RED);
      shape(ctx, r, [[376, 360], [432, 360], [420, 398], [388, 398]], YELLOW, 5);
      blob(ctx, r, 404, 360, 28, 7, RED, 3.5);
      shape(ctx, r, [[399, 398], [409, 398], [409, 414], [399, 414]], YELLOW, 4);
      blob(ctx, r, 404, 420, 17, 15, CREAM, 5);
      // main gauche : les fils
      const hx = 108, hy = 420;
      [[-18, 16], [-9, 24], [0, 27], [9, 24], [18, 16]].forEach(f => limb(ctx, r, [[hx + f[0] * 0.5, hy + 6], [hx + f[0], hy + f[1] + 16]], 5, CREAM));
      blob(ctx, r, hx, hy, 17, 15, CREAM, 5);
      const tx = 204 + live * 5 * Math.sin(P.t * 6) * (0.3 + P.act), ty = 648 - 16 * P.act - 10 * P.hop * (P.act > 0 ? 1 : 0);
      [[-18, 32, -14, -30], [-9, 40, -4, -44], [0, 43, 4, -40], [9, 40, 16, -30], [18, 32, 22, -20]].forEach(f => line(ctx, r, [[hx + f[0], hy + f[1]], [tx + f[2], ty + f[3]]], 2, CREAM, 0));
      mini(ctx, r, 0, 100, 650, CREAM); mini(ctx, r, 1, tx, ty, RED); mini(ctx, r, 2, 318, 652, CREAM); mini(ctx, r, 3, 420, 648, CREAM);
      blob(ctx, r, tx + 4, ty - 30, 2.6, 2.6, YELLOW, 0);
    });
  }

  function possessed(ctx, P) {
    P = CUR = P || Z; const live = P.t ? 1 : 0, sway = 0.035 * Math.sin(P.t * 2.2) * live + 0.05 * P.st;
    card(ctx, 151, 'XV', 'LE POSSEDE', '#f1e7cf', r => {
      ground(ctx, r, YELLOW);
      // l'ombre n'est pas la sienne
      { const g = 12 * P.act; shape(ctx, r, [[262, 612], [340, 596 - g], [404, 604 - g], [404, 590 - g * 2], [414, 600 - g * 1.5], [422, 584 - g * 2.4], [430, 600 - g * 1.5], [440, 588 - g * 2], [440, 608 - g], [462, 622], [440, 644], [330, 646]], INK, 0); }
      // la main qui descend du haut de la carte
      shape(ctx, r, [[190, 90], [322, 90], [318, 132], [194, 132]], RED, 6);
      [[206, 250], [231, 262], [256, 268], [281, 262], [306, 250]].forEach(f => shape(ctx, r, [[f[0] - 9, 186], [f[0] + 9, 186], [f[0] + 7, f[1]], [f[0] - 7, f[1]]], FLESH, 5));
      shape(ctx, r, [[200, 130], [312, 130], [320, 176], [300, 200], [212, 200], [192, 176]], FLESH, 6);
      almond(ctx, r, 256, 164, 28, 17, RED, 0, 1, blink(P, 2));
      ctx.save(); ctx.translate(256, 300); ctx.rotate(sway); ctx.translate(-256, -300);
      // fils
      [[206, 252, 164, 448], [231, 264, 216, 398], [256, 270, 256, 304], [281, 264, 296, 398], [306, 252, 348, 446]].forEach(f => line(ctx, r, [[f[0], f[1]], [f[2], f[3]]], 2, INK, 0));
      // poignard dans le dos
      shape(ctx, r, [[346, 462], [362, 462], [357, 548], [352, 548]], CREAM, 4);
      shape(ctx, r, [[336, 454], [372, 454], [372, 464], [336, 464]], YELLOW, 4);
      // cape et capuche
      shape(ctx, r, [[298, 398], [350, 436], [338, 458], [292, 436]], BLUE, 6);
      blob(ctx, r, 350, 446, 13, 13, FLESH, 5);
      shape(ctx, r, [[214, 606], [212, 620], [192, 626], [246, 626], [246, 606]], INK, 3); shape(ctx, r, [[266, 606], [266, 626], [320, 626], [300, 620], [298, 606]], INK, 3);
      shape(ctx, r, [[210, 390], [302, 390], [342, 606], [170, 606]], BLUE, 7);
      shape(ctx, r, [[256, 420], [300, 400], [342, 606], [256, 606]], RED, 4);
      hatch(ctx, r, 196, 470, 184, 580, 10, 28, 0.2);
      shape(ctx, r, [[204, 404], [212, 332], [256, 300], [300, 332], [308, 404], [256, 422]], BLUE, 7);
      blob(ctx, r, 256, 366, 33, 37, INK, 0);
      almond(ctx, r, 242, 358, 10, 6.5, P.act > 0.5 ? RED : YELLOW, 0, P.act > 0.5, blink(P, 7)); almond(ctx, r, 271, 358, 10 + 3 * P.act, 6.5 + 2 * P.act, RED, 0, 1);
      line(ctx, r, [[240, 380], [256, 389], [272, 380]], 3, CREAM, 1);
      // la main qui salue
      grp(ctx, 220, 420, 0.35 * Math.sin(P.t * 7) * live * (1 - P.act), 0, 0, 1, 1, () => { shape(ctx, r, [[214, 402], [158, 452], [174, 472], [228, 438]], BLUE, 6); blob(ctx, r, 162, 450, 14, 14, FLESH, 5); });
      ctx.restore();
    });
  }

  // mono = true : les anges passent en noir et gris, seuls les yeux restent rouges.
  // time (secondes) : les cartes vivent (clignements, ailes) et attaquent chacune à leur tour.
  // boss = true : Melchisédech ouvre les yeux à 3,3 s et les garde ouverts (cinématique d'apparition).
  window.buildMonsterAtlas = function (mono, time, canvas, boss) {
    const list = [gabriel, wheel, seraph, cherub, melchisedech, possessed];
    const keep = [BLUE, YELLOW, FLESH];
    const atlas = canvas || document.createElement('canvas'); atlas.width = W * list.length; atlas.height = H;
    const ctx = atlas.getContext('2d');
    list.forEach((draw, i) => {
      if (mono && i < 4) { BLUE = '#45424d'; YELLOW = '#aaa391'; FLESH = '#d8cfba'; } else { BLUE = keep[0]; YELLOW = keep[1]; FLESH = keep[2]; }
      let P = Z;
      if (time !== undefined && time !== null) { let t = Math.floor(((time + 4 - i * 0.6) % 4) * 12) / 12; if (boss && i === 4) t = time < 2.4 ? 0 : Math.min(time - 2.4, 2.6); P = poseAt(t, Math.floor(time * 5)); P.t = Math.floor(time * 12) / 12 + 0.001; P.lt = t; }
      ctx.save(); ctx.translate(i * W, 0); ctx.beginPath(); ctx.rect(0, 0, W, H); ctx.clip(); draw(ctx, P); ctx.restore();
    });
    BLUE = keep[0]; YELLOW = keep[1]; FLESH = keep[2]; CUR = Z;
    return atlas;
  };

  // time (secondes) : chaque carte joue son animation, décalée comme dans la maquette des effets.
  // Sans time : cartes au repos.
  window.buildCardAtlas = function (time, canvas) {
    const atlas = canvas || document.createElement('canvas'); atlas.width = W * 4; atlas.height = H;
    const ctx = atlas.getContext('2d');
    [rat, toad, owl, snake].forEach((draw, i) => {
      let P = Z;
      if (time !== undefined && time !== null) { const t = Math.floor(((time + i * 0.35) % 4) * 12) / 12; P = poseAt(t, Math.floor(time * 5)); }
      ctx.save(); ctx.translate(i * W, 0); ctx.beginPath(); ctx.rect(0, 0, W, H); ctx.clip(); draw(ctx, P); ctx.restore();
    });
    return atlas;
  };
  // Dessine une seule carte dans une pose donnée (pour exporter des planches d'images vers Unity).
  // mode 'idle' : la carte vit sans attaquer ; mode 'attack' : tl = temps local de l'action (0 à 4 s).
  const ALL = { rat: rat, crapaud: toad, hibou: owl, serpent: snake, gabriel: gabriel, roue: wheel, seraphin: seraph, cherubin: cherub, melchisedech: melchisedech, possede: possessed };
  window.cardNames = Object.keys(ALL);
  window.drawCard = function (name, ctx, mode, time, tl, f) {
    let P;
    if (mode === 'attack') { P = poseAt(tl, f); if (window.cardNames.indexOf(name) > 3) P.t = time + 0.001; }
    else P = { an: 0, st: 0, act: 0, hop: 0, t: time + 0.001, f: f };
    ctx.save(); ctx.beginPath(); ctx.rect(0, 0, W, H); ctx.clip(); ALL[name](ctx, P); ctx.restore(); CUR = Z;
  };
  window.cardPoseAt = poseAt;
  // Boîte à outils du trait, pour dessiner l'interface dans le même style (ui.js).
  window.inkKit = { W: W, H: H, rnd: rnd, wobblyPath: wobblyPath, shape: shape, blob: blob, line: line, limb: limb, almond: almond, hatch: hatch, rays: rays, ring: ring, ellipsePts: ellipsePts, grp: grp,
    setAmp: v => { AMP = v; }, INK: INK, CREAM: CREAM, RED: RED, GREEN: GREEN, BLUE: BLUE, YELLOW: YELLOW, FLESH: FLESH };
})();
