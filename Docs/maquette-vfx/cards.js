// Cartes provisoires dessinées en code, pour la maquette des effets uniquement.
// Les vraies illustrations viendront plus tard ; ici on veut juste une base encre + aplats façon tarot.
(function () {
  const W = 512, H = 800;
  const INK = '#15131a', CREAM = '#efe4c8', RED = '#c2412b', BLUE = '#2b4f8f', YELLOW = '#e0ac35', FLESH = '#eac39a', GREEN = '#4f7d55';

  function rnd(seed) { let s = seed; return () => { s = (s * 16807) % 2147483647; return s / 2147483647; }; }

  // Trait à la main : on découpe le segment et on le fait trembler un peu.
  function wobblyPath(ctx, pts, r, amp, closed) {
    ctx.beginPath();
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

  function shape(ctx, r, pts, fill, lw, closed) {
    wobblyPath(ctx, pts, r, 2.2, closed !== false);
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

  function eye(ctx, r, cx, cy, rad, iris) {
    blob(ctx, r, cx, cy, rad, rad, CREAM, 5);
    blob(ctx, r, cx, cy, rad * 0.62, rad * 0.62, iris, 3);
    blob(ctx, r, cx + rad * 0.08, cy, rad * 0.3, rad * 0.3, INK, 0);
  }

  function rat(ctx) {
    const r = rnd(11); frame(ctx, r, '0', 'LE RAT', '#f1e7cf'); ground(ctx, r, YELLOW);
    sun(ctx, r, 396, 168, 26, YELLOW);
    // queue
    wobblyPath(ctx, [[190, 560], [120, 590], [84, 540], [110, 470], [150, 500]], r, 3, false); ctx.lineWidth = 9; ctx.strokeStyle = INK; ctx.stroke();
    wobblyPath(ctx, [[190, 560], [120, 590], [84, 540], [110, 470], [150, 500]], rnd(11), 3, false); ctx.lineWidth = 4; ctx.strokeStyle = FLESH; ctx.stroke();
    // jambes
    shape(ctx, r, [[214, 520], [204, 604], [176, 610], [176, 622], [236, 622], [246, 524]], RED, 5);
    shape(ctx, r, [[268, 524], [276, 606], [252, 612], [252, 624], [312, 624], [304, 520]], BLUE, 5);
    // corps
    shape(ctx, r, [[196, 330], [320, 330], [344, 440], [330, 540], [190, 540], [176, 440]], BLUE, 6);
    shape(ctx, r, [[258, 330], [320, 330], [344, 440], [330, 540], [258, 540]], RED, 4);
    hatch(ctx, r, 200, 380, 200, 520, 12, 26, 0.15);
    for (let i = 0; i < 4; i++) blob(ctx, r, 258, 362 + i * 46, 7, 7, YELLOW, 3);
    // bras et baluchon
    shape(ctx, r, [[322, 356], [398, 300], [410, 316], [336, 392]], YELLOW, 5);
    wobblyPath(ctx, [[420, 330], [330, 150]], r, 2, false); ctx.lineWidth = 7; ctx.strokeStyle = INK; ctx.stroke();
    blob(ctx, r, 322, 150, 34, 30, FLESH, 5); hatch(ctx, r, 300, 140, 340, 140, 6, 22, 1.4);
    shape(ctx, r, [[196, 356], [128, 420], [142, 436], [206, 392]], YELLOW, 5);
    // tête
    shape(ctx, r, [[176, 250], [214, 206], [286, 204], [340, 244], [404, 284], [396, 300], [330, 318], [230, 326], [184, 300]], FLESH, 6);
    blob(ctx, r, 206, 214, 34, 34, FLESH, 6); blob(ctx, r, 208, 216, 18, 18, RED, 3);
    eye(ctx, r, 300, 252, 17, YELLOW);
    blob(ctx, r, 402, 290, 9, 9, INK, 0);
    ctx.lineWidth = 2; ctx.strokeStyle = INK;
    for (let i = -2; i <= 2; i++) { ctx.beginPath(); ctx.moveTo(376, 294); ctx.lineTo(430 + r() * 16, 290 + i * 13); ctx.stroke(); }
    wobblyPath(ctx, [[330, 308], [362, 306], [384, 298]], r, 1.5, false); ctx.lineWidth = 3; ctx.stroke();
    shape(ctx, r, [[344, 306], [348, 322], [356, 306]], CREAM, 2.5);
    // bonnet de fou
    shape(ctx, r, [[190, 226], [150, 150], [112, 130], [176, 132], [236, 196]], RED, 6);
    shape(ctx, r, [[236, 196], [262, 118], [306, 96], [296, 150], [300, 206]], BLUE, 6);
    blob(ctx, r, 108, 128, 11, 11, YELLOW, 4); blob(ctx, r, 310, 92, 11, 11, YELLOW, 4);
  }

  function toad(ctx) {
    const r = rnd(23); frame(ctx, r, 'VII', 'LE CRAPAUD', '#f1e7cf'); ground(ctx, r, YELLOW);
    // pattes arrière
    blob(ctx, r, 140, 560, 78, 52, GREEN, 6); blob(ctx, r, 372, 560, 78, 52, GREEN, 6);
    shape(ctx, r, [[70, 596], [44, 622], [84, 614], [100, 628], [124, 612], [160, 624], [170, 600]], GREEN, 5);
    shape(ctx, r, [[342, 600], [352, 624], [388, 612], [412, 628], [428, 614], [468, 622], [442, 596]], GREEN, 5);
    // corps
    blob(ctx, r, 256, 470, 150, 130, GREEN, 7);
    blob(ctx, r, 256, 510, 96, 84, FLESH, 4);
    hatch(ctx, r, 180, 500, 330, 500, 16, 30, 1.7);
    // armure
    shape(ctx, r, [[150, 420], [362, 420], [344, 470], [168, 470]], RED, 5);
    for (let i = 0; i < 6; i++) blob(ctx, r, 178 + i * 31, 444, 7, 7, YELLOW, 3);
    // pattes avant
    shape(ctx, r, [[150, 470], [116, 560], [96, 590], [130, 584], [146, 598], [166, 582], [188, 590], [180, 500]], GREEN, 6);
    shape(ctx, r, [[344, 462], [398, 478], [404, 510], [352, 520], [330, 496]], GREEN, 6);
    // tête
    blob(ctx, r, 256, 330, 156, 96, GREEN, 7);
    wobblyPath(ctx, [[120, 350], [190, 384], [256, 390], [322, 384], [392, 350]], r, 2, false); ctx.lineWidth = 6; ctx.strokeStyle = INK; ctx.stroke();
    blob(ctx, r, 226, 316, 5, 4, INK, 0); blob(ctx, r, 286, 316, 5, 4, INK, 0);
    eye(ctx, r, 170, 262, 40, YELLOW); eye(ctx, r, 342, 262, 40, YELLOW);
    const rw = rnd(5);
    for (let i = 0; i < 14; i++) blob(ctx, r, 130 + rw() * 250, 300 + rw() * 60, 5 + rw() * 5, 5 + rw() * 4, null, 2.5);
    // couronne
    shape(ctx, r, [[196, 232], [186, 160], [222, 196], [256, 140], [290, 196], [326, 160], [316, 232]], YELLOW, 6);
    blob(ctx, r, 256, 208, 9, 9, RED, 3); blob(ctx, r, 214, 214, 6, 6, BLUE, 3); blob(ctx, r, 298, 214, 6, 6, BLUE, 3);
    // épée, devant le crapaud, tenue dans sa patte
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
  }

  function owl(ctx) {
    const r = rnd(37); frame(ctx, r, 'V', 'LE HIBOU', '#f1e7cf'); ground(ctx, r, YELLOW);
    // colonnes
    shape(ctx, r, [[62, 140], [108, 140], [108, 600], [62, 600]], BLUE, 5); shape(ctx, r, [[404, 140], [450, 140], [450, 600], [404, 600]], BLUE, 5);
    hatch(ctx, r, 70, 160, 70, 590, 30, 30, 0); hatch(ctx, r, 412, 160, 412, 590, 30, 30, 0);
    shape(ctx, r, [[52, 118], [118, 118], [118, 142], [52, 142]], YELLOW, 5); shape(ctx, r, [[394, 118], [460, 118], [460, 142], [394, 142]], YELLOW, 5);
    // manteau
    shape(ctx, r, [[176, 330], [336, 330], [398, 520], [380, 604], [132, 604], [114, 520]], RED, 7);
    shape(ctx, r, [[222, 340], [290, 340], [316, 604], [196, 604]], CREAM, 5);
    for (let row = 0; row < 6; row++) for (let i = 0; i < 3; i++) {
      const x = 226 + i * 30 + (row % 2) * 8, y = 372 + row * 38;
      wobblyPath(ctx, [[x - 12, y], [x, y + 14], [x + 12, y]], r, 1.5, false); ctx.lineWidth = 3; ctx.strokeStyle = INK; ctx.stroke();
    }
    hatch(ctx, r, 130, 520, 190, 590, 10, 30, 1.2); hatch(ctx, r, 330, 590, 384, 520, 10, 30, 1.9);
    // crosse
    wobblyPath(ctx, [[152, 610], [152, 250], [150, 214], [176, 196], [198, 216], [186, 240], [170, 232]], r, 2, false); ctx.lineWidth = 9; ctx.strokeStyle = INK; ctx.stroke();
    wobblyPath(ctx, [[152, 610], [152, 250], [150, 214], [176, 196], [198, 216], [186, 240], [170, 232]], rnd(37), 2, false); ctx.lineWidth = 4; ctx.strokeStyle = YELLOW; ctx.stroke();
    shape(ctx, r, [[124, 440], [176, 424], [184, 452], [132, 470]], FLESH, 5);
    // tête
    shape(ctx, r, [[160, 250], [146, 150], [204, 196], [256, 186], [308, 196], [366, 150], [352, 250], [340, 320], [256, 350], [172, 320]], FLESH, 7);
    eye(ctx, r, 210, 256, 44, YELLOW); eye(ctx, r, 302, 256, 44, YELLOW);
    blob(ctx, r, 210, 256, 54, 54, null, 2.5); blob(ctx, r, 302, 256, 54, 54, null, 2.5);
    shape(ctx, r, [[240, 288], [256, 330], [272, 288]], YELLOW, 5);
    // tiare
    shape(ctx, r, [[206, 192], [216, 150], [296, 150], [306, 192]], RED, 6);
    shape(ctx, r, [[220, 150], [228, 116], [284, 116], [292, 150]], YELLOW, 6);
    shape(ctx, r, [[234, 116], [256, 84], [278, 116]], RED, 6);
    blob(ctx, r, 256, 76, 8, 8, YELLOW, 3);
  }

  function snake(ctx) {
    const r = rnd(53); frame(ctx, r, 'I', 'LE SERPENT', '#f1e7cf'); ground(ctx, r, YELLOW);
    // table
    shape(ctx, r, [[70, 470], [442, 470], [442, 500], [70, 500]], FLESH, 6);
    shape(ctx, r, [[96, 500], [118, 500], [112, 604], [100, 604]], FLESH, 5); shape(ctx, r, [[394, 500], [416, 500], [412, 604], [400, 604]], FLESH, 5);
    hatch(ctx, r, 84, 478, 430, 478, 30, 16, 1.2);
    // objets
    shape(ctx, r, [[104, 470], [98, 430], [140, 430], [134, 470]], YELLOW, 5);
    blob(ctx, r, 180, 456, 14, 14, RED, 4); blob(ctx, r, 216, 460, 10, 10, BLUE, 4);
    shape(ctx, r, [[360, 470], [372, 420], [396, 420], [408, 470]], BLUE, 5);
    // corps enroulé
    const body = [[256, 470], [330, 452], [356, 400], [318, 356], [236, 352], [176, 316], [178, 250], [236, 214], [300, 222], [330, 260]];
    wobblyPath(ctx, body, r, 2, false); ctx.lineWidth = 62; ctx.strokeStyle = INK; ctx.lineCap = 'round'; ctx.lineJoin = 'round'; ctx.stroke();
    wobblyPath(ctx, body, rnd(53), 2, false); ctx.lineWidth = 48; ctx.strokeStyle = BLUE; ctx.stroke();
    ctx.setLineDash([10, 22]); wobblyPath(ctx, body, rnd(53), 2, false); ctx.lineWidth = 20; ctx.strokeStyle = YELLOW; ctx.stroke(); ctx.setLineDash([]);
    hatch(ctx, r, 300, 372, 348, 440, 8, 18, 0.3); hatch(ctx, r, 186, 262, 190, 310, 6, 18, 0.2);
    // tête
    shape(ctx, r, [[296, 232], [340, 214], [396, 226], [420, 256], [392, 286], [336, 292], [300, 276]], BLUE, 7);
    eye(ctx, r, 356, 246, 17, YELLOW);
    blob(ctx, r, 404, 250, 3.5, 3.5, INK, 0);
    wobblyPath(ctx, [[418, 262], [452, 268], [470, 252]], r, 1.5, false); ctx.lineWidth = 4; ctx.strokeStyle = RED; ctx.stroke();
    wobblyPath(ctx, [[452, 268], [468, 284]], r, 1.5, false); ctx.stroke();
    // chapeau du bateleur
    shape(ctx, r, [[262, 208], [222, 176], [262, 150], [330, 150], [392, 164], [440, 196], [398, 216], [330, 210]], YELLOW, 6);
    shape(ctx, r, [[300, 156], [310, 118], [362, 122], [372, 162]], RED, 6);
    // baguette
    wobblyPath(ctx, [[150, 250], [96, 160]], r, 2, false); ctx.lineWidth = 8; ctx.strokeStyle = INK; ctx.stroke();
    blob(ctx, r, 92, 152, 10, 10, YELLOW, 4);
    for (let i = 0; i < 6; i++) { const a = i / 6 * Math.PI * 2; ctx.beginPath(); ctx.moveTo(92 + Math.cos(a) * 18, 152 + Math.sin(a) * 18); ctx.lineTo(92 + Math.cos(a) * 30, 152 + Math.sin(a) * 30); ctx.lineWidth = 2.5; ctx.strokeStyle = INK; ctx.stroke(); }
  }

  window.buildCardAtlas = function () {
    const atlas = document.createElement('canvas'); atlas.width = W * 4; atlas.height = H;
    const ctx = atlas.getContext('2d');
    [rat, toad, owl, snake].forEach((draw, i) => { ctx.save(); ctx.translate(i * W, 0); ctx.beginPath(); ctx.rect(0, 0, W, H); ctx.clip(); draw(ctx); ctx.restore(); });
    return atlas;
  };
})();
