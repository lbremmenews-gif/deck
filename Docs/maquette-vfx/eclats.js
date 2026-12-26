// eclats.js : deux petits effets de carte. À charger après cards.js. window.eclatNames ; window.drawEclat(ctx, nom, image 0..11).
// Repère : cadre 640 x 800, fond transparent, la carte occupe x 195..445, y 275..665 (centre 320 x 470). 12 images, 15 par seconde, temps fort à l'image 3.
// eclat_rare : une carte peu commune ou plus rare apparaît (butin, comptoir). Dessiné en blanc cerné d'encre : Unity le teinte à la couleur de la rareté.
// amelioration : une carte est améliorée. Dessiné en or.
(function () {
  const K = window.inkKit, INK = K.INK, YELLOW = K.YELLOW, CX = 320, CY = 470;
  const key = (f, ks) => { if (f <= ks[0][0]) return ks[0][1]; for (let i = 1; i < ks.length; i++) if (f <= ks[i][0]) { const a = ks[i - 1], b = ks[i]; return a[1] + (b[1] - a[1]) * (f - a[0]) / (b[0] - a[0]); } return ks[ks.length - 1][1]; };
  const fade = (ctx, a, fn) => { if (a <= 0.01) return; ctx.save(); ctx.globalAlpha *= Math.min(1, a); fn(); ctx.restore(); };
  // étoile à quatre branches
  const star4 = (ctx, r, x, y, s, col, rot) => { const pts = []; for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2 + (rot || 0), d = i % 2 ? s * 0.3 : s; pts.push([x + Math.cos(a) * d, y + Math.sin(a) * d]); } K.shape(ctx, r, pts, col, Math.max(2.5, s * 0.12)); };
  // rayon : un triangle fin qui part du bord de la carte
  const ray = (ctx, r, ang, d0, d1, w, col) => { const c = Math.cos(ang), s = Math.sin(ang), px = -s, py = c, ex = 1, ey = 1.45; // ellipse : la carte est plus haute que large
    K.shape(ctx, r, [[CX + c * d0 * ex + px * w, CY + s * d0 * ey + py * w], [CX + c * d1 * ex, CY + s * d1 * ey], [CX + c * d0 * ex - px * w, CY + s * d0 * ey - py * w]], col, 4); };
  const D = {};
  D.eclat_rare = (ctx, f) => { const W = '#ffffff';
    const grow = key(f, [[0, 0.15], [3, 1], [6, 1.08], [11, 1.12]]), a = key(f, [[0, 1], [5, 1], [9, 0.5], [11, 0]]);
    fade(ctx, a, () => { for (let i = 0; i < 14; i++) { const ang = i / 14 * Math.PI * 2 + 0.11 + f * 0.012, long = i % 2 ? 0.72 : 1; ray(ctx, K.rnd(10 + i), ang, 138, 138 + 150 * grow * long, (i % 2 ? 9 : 14) * Math.min(1, grow + 0.3), W); } });
    // l'anneau d'encre qui cerne la carte au tout début
    fade(ctx, key(f, [[0, 1], [2, 0.8], [4, 0]]), () => K.blob(ctx, K.rnd(40), CX, CY, 150 + f * 14, 218 + f * 18, null, 7 - f));
    // les étoiles : elles sautent à l'image 3, scintillent, puis montent en s'effaçant
    const S = [[-178, -214, 34, 0], [182, -196, 40, 1], [-196, 40, 26, 2], [200, 86, 30, 3], [-120, 250, 28, 4], [128, 244, 22, 5], [0, -262, 30, 2], [-214, -70, 20, 5], [222, -60, 22, 4]];
    S.forEach((q, i) => { const born = 2 + (q[3] % 3), t = f - born; if (t < 0) return; const pop = key(t, [[0, 0.2], [1, 1.25], [2, 0.9], [4, 1], [9, 0.7]]), tw = 1 + 0.18 * Math.sin((f + i) * 2.1), al = key(f, [[0, 1], [7, 1], [11, 0]]);
      fade(ctx, al, () => star4(ctx, K.rnd(60 + i), CX + q[0] * (1 + t * 0.012), CY + q[1] - t * 5, q[2] * pop * tw, W, 0.2 * Math.sin(i + f * 0.3))); });
  };
  D.amelioration = (ctx, f) => {
    // un trait de lumière traverse la carte en biais
    const sw = key(f, [[0, -1], [5, 1.1]]);
    if (f <= 5) fade(ctx, key(f, [[0, 0.9], [4, 0.9], [5, 0]]), () => { ctx.save(); ctx.beginPath(); ctx.rect(195, 275, 250, 390); ctx.clip(); const x = CX + sw * 230; K.shape(ctx, K.rnd(3), [[x - 26, 255], [x + 30, 255], [x - 70, 690], [x - 126, 690]], 'rgba(255,246,214,0.92)', 0); K.shape(ctx, K.rnd(4), [[x + 52, 255], [x + 66, 255], [x - 34, 690], [x - 48, 690]], 'rgba(255,246,214,0.8)', 0); ctx.restore(); });
    // le « + » se tamponne en haut à droite à l'image 3
    const k = key(f, [[0, 0], [2, 0], [3, 1.5], [4, 0.95], [5, 1.05], [11, 1]]), al = key(f, [[0, 1], [8, 1], [11, 0]]);
    if (k > 0) fade(ctx, al, () => { const x = 436, y = 286; K.blob(ctx, K.rnd(20), x, y, 44 * k, 44 * k, YELLOW, 6); K.line(ctx, K.rnd(21), [[x - 22 * k, y], [x + 22 * k, y]], 9 * k, INK, 0.4); K.line(ctx, K.rnd(22), [[x, y - 22 * k], [x, y + 22 * k]], 9 * k, INK, 0.4); });
    // des étincelles autour du tampon, puis de petits « + » qui montent le long de la carte
    if (f >= 3) fade(ctx, key(f, [[3, 1], [6, 0.8], [8, 0]]), () => { for (let i = 0; i < 9; i++) { const an = i / 9 * Math.PI * 2 + 0.3, d0 = 56 + (f - 3) * 13, d1 = d0 + 26; K.line(ctx, K.rnd(30 + i), [[436 + Math.cos(an) * d0, 286 + Math.sin(an) * d0], [436 + Math.cos(an) * d1, 286 + Math.sin(an) * d1]], 5, INK, 0.3); } });
    [[214, 600, 0], [300, 640, 1], [392, 610, 2], [250, 520, 3], [420, 500, 2]].forEach((q, i) => { const t = f - 3 - q[2] * 0.7; if (t < 0) return; const y = q[1] - t * 20, s = 13 * key(t, [[0, 0.3], [1, 1.2], [3, 1]]); fade(ctx, key(t, [[0, 1], [4, 1], [7, 0]]), () => { K.line(ctx, K.rnd(50 + i), [[q[0] - s, y], [q[0] + s, y]], 7, YELLOW, 0.3); K.line(ctx, K.rnd(55 + i), [[q[0], y - s], [q[0], y + s]], 7, YELLOW, 0.3); K.line(ctx, K.rnd(60 + i), [[q[0] - s, y], [q[0] + s, y]], 2, INK, 0.3); K.line(ctx, K.rnd(65 + i), [[q[0], y - s], [q[0], y + s]], 2, INK, 0.3); }); });
  };
  window.eclatNames = Object.keys(D); window.drawEclat = (ctx, name, f) => D[name](ctx, f);
})();
