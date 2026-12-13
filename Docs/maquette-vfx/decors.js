// Un décor par combat : trente scènes, une par rencontre des six chapitres (identifiant « ch3_elite »).
// Même main que le reste : papier, gros trait tremblé, peu d'aplats, lavis légers, un détail qui dérange, une note du Complotiste.
// window.inkUI.fightDecor(ctx, 'ch1_a', phi, f) dessine sur une scène de 1920 x 1080, dans la bande y 62 à 720 (derrière les héros et les anges).
// phi (0 à 1) fait vivre le décor en boucle ; f change le tremblé du trait d'une image à l'autre.
(function () {
  'use strict';
  const K = window.inkKit, { INK, CREAM, RED, GREEN, BLUE, YELLOW, FLESH } = K;
  const SERIF = 'Georgia, "DejaVu Serif", serif', TAU = Math.PI * 2, GREY = '#45424d', PALE = '#f7f1e0';
  const PLACE = { 1: 'echelle', 2: 'firmament', 3: 'jardin', 4: 'mer', 5: 'cite', 6: 'salem' };

  function fightDecor(ctx, id, phi, f) {
    const m = /^ch(\d)_(\w+)$/.exec(id); if (!m) return false;
    const ch = +m[1], slot = m[2], place = PLACE[ch];
    const r = K.rnd(4001 + ch * 97 + slot.charCodeAt(0) * 13 + 431 * ((f || 0) % 2)), rs = K.rnd(977 + ch * 31 + slot.length);
    const s1 = Math.sin(TAU * phi), s2 = Math.sin(TAU * phi * 2), c1 = Math.cos(TAU * phi);
    const A = a => { ctx.globalAlpha = a; };
    const open = (ph0, len) => { const d = ((phi - ph0) % 1 + 1) % 1; return d < len ? 1 : 0.12; };
    const rect = (x, y, w, h, fill, lw) => K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], fill, lw);
    const quad = (pts, fill, lw) => K.shape(ctx, r, pts, fill, lw);
    const ln = (pts, lw, col, amp) => K.line(ctx, r, pts, lw, col || INK, amp == null ? 1 : amp);
    const eye = (x, y, w, col, ph, len, rot) => K.almond(ctx, r, x, y, w, w * 0.58, col || RED, rot || 0, 1, open(ph || 0, len || 0.7));
    const wash = (x0, y0, x1, y1, col, a0, a1) => { const g = ctx.createLinearGradient(x0, y0, x1, y1); g.addColorStop(0, col + hex(a0)); g.addColorStop(1, col + hex(a1)); ctx.save(); ctx.globalAlpha = 1; ctx.globalCompositeOperation = 'multiply'; ctx.fillStyle = g; ctx.fillRect(0, 62, 1920, 660); ctx.restore(); };
    const hex = a => ('0' + Math.round(Math.max(0, Math.min(1, a)) * 255).toString(16)).slice(-2);
    const note = (txt, x, y, rot, size) => { ctx.save(); ctx.globalAlpha = 0.82; ctx.translate(x, y); ctx.rotate(rot || 0); ctx.font = 'italic ' + (size || 24) + 'px ' + SERIF; ctx.fillStyle = RED; ctx.textAlign = 'left'; ctx.fillText(txt, 0, 0); ctx.restore(); };
    const label = (txt, x, y, size, col, rot) => { ctx.save(); ctx.translate(x, y); ctx.rotate(rot || 0); ctx.font = 'bold ' + size + 'px ' + SERIF; ctx.fillStyle = col || INK; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(txt, 0, 0); ctx.restore(); };
    const plaque = (txt, x, y, size, post) => { ctx.save(); ctx.font = 'bold ' + size + 'px ' + SERIF; const w = ctx.measureText(txt).width / 2 + 18; ctx.restore(); if (post) { ln([[x - w + 14, y + size], [x - w + 14, y + size + post]], 3, INK, 0.5); ln([[x + w - 14, y + size], [x + w - 14, y + size + post]], 3, INK, 0.5); } rect(x - w, y - size, w * 2, size * 2, CREAM, 3); label(txt, x, y + 1, size); };
    const thread = pts => { ctx.save(); ctx.globalAlpha = 0.7; K.line(ctx, r, pts, 2.5, RED, 0.6); pts.forEach(p => K.blob(ctx, r, p[0], p[1], 5, 5, RED, 0)); ctx.restore(); };
    const cloud = (cx, cy, k) => { const p = []; for (let q = 0; q < 4; q++) for (let j = 0; j <= 5; j++) { const a = Math.PI + Math.PI * j / 5; p.push([cx + (q * 56 + 28 + Math.cos(a) * 28) * k, cy + Math.sin(a) * (22 + (q % 2) * 12) * k]); } p.push([cx + 224 * k, cy + 4]); p.unshift([cx, cy + 4]); K.shape(ctx, r, p, PALE, 3); };
    const wheat = (x0, x1, y, h, n, amp) => { for (let i = 0; i < n; i++) { const x = x0 + (x1 - x0) * (i + rs() * 0.8) / n, hh = h * (0.7 + rs() * 0.5), sw = (amp || 10) * Math.sin(TAU * phi + x * 0.011); ln([[x, y], [x + sw * 0.4, y - hh * 0.5], [x + sw, y - hh]], 2, INK, 0.4); K.blob(ctx, r, x + sw, y - hh - 7, 4, 10, YELLOW, 1.5); } };
    const ladder = (ax, ay, bx, by, half, step, lw) => { const L = Math.hypot(bx - ax, by - ay), dx = (bx - ax) / L, dy = (by - ay) / L, nx = -dy, ny = dx; for (let u = step * 0.6; u < L; u += step) { const x = ax + dx * u, y = ay + dy * u; ln([[x - nx * half, y - ny * half], [x + nx * half, y + ny * half]], lw, INK, 0.6); } [-1, 1].forEach(sg => ln([[ax + nx * half * sg, ay + ny * half * sg], [bx + nx * half * sg, by + ny * half * sg]], lw * 1.4, INK, 0.8)); };
    const robe = (x, y, k, col, sway) => { const sw = (sway || 0) * 8; quad([[x - 26 * k, y], [x + 26 * k, y], [x + 40 * k + sw, y + 120 * k], [x - 40 * k + sw, y + 120 * k]], col || PALE, 3.5); quad([[x - 26 * k, y + 6 * k], [x - 62 * k + sw * 0.5, y + 56 * k], [x - 48 * k + sw * 0.5, y + 64 * k], [x - 22 * k, y + 32 * k]], col || PALE, 3); quad([[x + 26 * k, y + 6 * k], [x + 62 * k + sw * 0.5, y + 56 * k], [x + 48 * k + sw * 0.5, y + 64 * k], [x + 22 * k, y + 32 * k]], col || PALE, 3); };
    const shoes = (x, y, k) => [0, 26].forEach(d => quad([[x + d * k - 12 * k, y - 14 * k], [x + d * k - 2 * k, y - 14 * k], [x + d * k, y - 4 * k], [x + d * k + 14 * k, y], [x + d * k + 16 * k, y + 8 * k], [x + d * k - 12 * k, y + 8 * k]], INK, 2));
    const star = (x, y, k) => { K.rays(ctx, r, x, y, 8 * k, 24 * k, 16 * k, 10, YELLOW, YELLOW, 2); K.blob(ctx, r, x, y, 9 * k, 9 * k, PALE, 2); K.blob(ctx, r, x, y, 2.5 * k, 2.5 * k, INK, 0); };
    const tree = (x, y, k, fruit) => { quad([[x - 9 * k, y], [x - 6 * k, y - 120 * k], [x + 6 * k, y - 120 * k], [x + 9 * k, y]], PALE, 3.5); [[0, -176, 62], [-44, -136, 44], [44, -138, 44]].forEach(c => K.blob(ctx, r, x + c[0] * k, y + c[1] * k + 2 * s1, c[2] * k, c[2] * k * 0.86, PALE, 4)); if (fruit) [[-30, -150], [18, -190], [40, -128], [-6, -120]].forEach((p, i) => { ln([[x + p[0] * k, y + p[1] * k - 14 * k], [x + p[0] * k, y + p[1] * k]], 1.5, RED, 0.2); K.blob(ctx, r, x + p[0] * k, y + p[1] * k + 6 * k + 2 * Math.sin(TAU * phi + i), 8 * k, 8 * k, RED, 2); }); };
    const harp = (x, y, k, lean) => { ctx.save(); ctx.translate(x, y); ctx.rotate(lean || 0); quad([[-8 * k, 0], [-4 * k, -190 * k], [6 * k, -190 * k], [8 * k, 0]], PALE, 3.5); const p = []; for (let j = 0; j <= 8; j++) { const u = j / 8; p.push([4 * k + 92 * k * Math.sin(u * Math.PI * 0.62), -188 * k + 150 * k * u * u]); } K.line(ctx, r, p, 5, INK, 0.8); K.line(ctx, r, [[p[8][0], p[8][1]], [6 * k, -6 * k]], 5, INK, 0.8); K.blob(ctx, r, 0, -196 * k, 9 * k, 9 * k, YELLOW, 3); ctx.restore(); };
    const ember = (x, y, k, ph) => { const g = 0.6 + 0.4 * Math.sin(TAU * (phi + (ph || 0))); ctx.save(); ctx.globalAlpha *= 0.4 * g; K.blob(ctx, r, x, y, 30 * k, 22 * k, RED, 0); ctx.restore(); K.blob(ctx, r, x, y, 13 * k, 10 * k, RED, 2.5); K.blob(ctx, r, x - 3 * k, y - 2 * k, 5 * k, 4 * k, YELLOW, 0); };
    const crack = (x, y, n, len) => { for (let i = 0; i < n; i++) { const a = TAU * (i + rs() * 0.6) / n, p = [[x, y]]; let cx = x, cy = y; for (let j = 1; j <= 4; j++) { cx += Math.cos(a) * len / 4 + (rs() - 0.5) * 14; cy += Math.sin(a) * len / 9 + (rs() - 0.5) * 6; p.push([cx, cy]); } ln(p, 2, INK, 0.6); } };
    const building = (x, y, w, h, lit) => { rect(x, y - h, w, h, PALE, 3); for (let yy = y - h + 16; yy < y - 20; yy += 30) for (let xx = x + 12; xx < x + w - 16; xx += 26) { ctx.save(); ctx.globalAlpha *= 0.8; K.shape(ctx, r, [[xx, yy], [xx + 12, yy], [xx + 12, yy + 16], [xx, yy + 16]], lit ? YELLOW : null, 1.5); ctx.restore(); } };
    const arch = (x, y, w, h, fill) => quad([[x - w, y], [x - w, y - h * 0.6], [x - w * 0.6, y - h * 0.9], [x, y - h], [x + w * 0.6, y - h * 0.9], [x + w, y - h * 0.6], [x + w, y]], fill, 3.5);
    const chair = (x, y, k) => { rect(x - 20 * k, y - 96 * k, 40 * k, 60 * k, PALE, 3); rect(x - 24 * k, y - 38 * k, 48 * k, 10 * k, PALE, 3); ln([[x - 20 * k, y - 28 * k], [x - 22 * k, y]], 4, INK, 0.4); ln([[x + 20 * k, y - 28 * k], [x + 22 * k, y]], 4, INK, 0.4); };
    const table = (x0, x1, y, depth) => { quad([[x0, y], [x1, y], [x1 + depth, y + 28], [x0 - depth, y + 28]], PALE, 4); quad([[x0 - depth, y + 28], [x1 + depth, y + 28], [x1 + depth - 8, y + 96], [x0 - depth + 8, y + 96]], PALE, 4); K.hatch(ctx, r, x0, y + 50, x1, y + 52, 26, 30, 1.5); };
    const pencil = pts => { ctx.save(); ctx.globalAlpha *= 0.55; ctx.strokeStyle = GREY; ctx.lineWidth = 1.4; ctx.setLineDash([14, 9]); ctx.beginPath(); pts.forEach((p, i) => i ? ctx.lineTo(p[0], p[1]) : ctx.moveTo(p[0], p[1])); ctx.stroke(); ctx.restore(); };

    ctx.save(); ctx.beginPath(); ctx.rect(0, 62, 1920, 660); ctx.clip();

    // ================= I · L'ÉCHELLE : une page lignée, des blés, des vêtements à plat =================
    if (ch === 1) {
      wash(0, 62, 0, 720, '#b98f2e', 0.0, 0.13);
      A(0.16); for (let y = 110; y < 700; y += 54) K.line(ctx, rs, [[0, y], [1920, y]], 2, BLUE, 0.5);
      A(0.22); K.line(ctx, rs, [[150, 62], [150, 720]], 2.5, RED, 0.5);
      A(0.4); ln([[0, 598], [300, 584], [640, 596], [1000, 580], [1400, 594], [1920, 582]], 3, INK, 2);
      if (slot === 'a') {
        A(0.6); wheat(0, 1920, 706, 120, 70);
        A(0.55); ladder(980, 760, 1004, 30, 44, 60, 5);
        A(0.7); [[610, 690], [690, 698], [770, 688], [1180, 696], [1260, 690]].forEach((p, i) => shoes(p[0], p[1], 1.1));
        A(0.6); robe(420, 250, 1.1, PALE, s1); ln([[300, 240], [560, 244]], 2.5, INK, 1.5); robe(540, 252, 0.8, PALE, -s1);
        A(0.4); cloud(1300 + 14 * s1, 200, 1.1); cloud(1620 - 10 * s1, 300, 0.7);
        A(0.8); eye(1410 + 14 * s1, 196, 26, RED, 0.2, 0.4);
        note('personne n\'a monté.', 1090, 132, 0.03);
      } else if (slot === 'b') {
        A(0.6); wheat(0, 1920, 706, 100, 60);
        A(0.65); [[900, 706, 930, 250], [1100, 706, 1070, 250]].forEach(p => ln([[p[0], p[1]], [p[2], p[3]]], 7, INK, 1)); ln([[905, 600], [1095, 480]], 4, INK, 1); ln([[1095, 600], [905, 480]], 4, INK, 1); ln([[925, 380], [1078, 300]], 4, INK, 1); ln([[1076, 380], [922, 300]], 4, INK, 1);
        rect(880, 180, 240, 76, PALE, 4); quad([[860, 180], [1140, 180], [1000, 104]], PALE, 4);
        ctx.save(); ctx.translate(1000, 222); ctx.rotate(0.08 * s1); quad([[-12, -22], [12, -22], [70, 34], [-70, 34]], YELLOW, 4); K.blob(ctx, r, 0, 36, 70, 12, INK, 0); eye(0, 4, 20, RED, 0.3, 0.5); ctx.restore();
        A(0.5); [0, 1, 2].forEach(i => { const u = ((phi + i / 3) % 1); ctx.save(); ctx.globalAlpha = 0.5 * (1 - u); K.ring(ctx, r, 1000, 256, 90 + 260 * u, 30 + 80 * u, 84 + 260 * u, 26 + 80 * u, INK, 0); ctx.restore(); });
        A(0.6); [[420, 300], [520, 240], [1480, 260], [1590, 330]].forEach((p, i) => { ctx.save(); ctx.translate(p[0] + 8 * Math.sin(TAU * phi + i), p[1]); ln([[-22, 0], [-8, -10 - 6 * s2], [0, 0], [8, -10 - 6 * s2], [22, 0]], 3, INK, 0.4); ctx.restore(); });
        A(0.8); plaque('RAPPEL', 420, 470, 18, 150);
        note('personne ne vient.', 1180, 150, -0.03);
      } else if (slot === 'c') {
        A(0.6); wheat(0, 820, 706, 130, 34); for (let x = 860; x < 1920; x += 36) ln([[x, 706], [x + 4, 690]], 2, INK, 0.3);
        A(0.6); [[1010, 690], [1180, 684], [1360, 692]].forEach(p => { quad([[p[0] - 30, p[1]], [p[0] - 8, p[1] - 100], [p[0] + 8, p[1] - 100], [p[0] + 30, p[1]]], YELLOW, 3.5); ln([[p[0] - 16, p[1] - 56], [p[0] + 16, p[1] - 56]], 3, RED, 0.4); });
        A(0.6); [[330, 0.9, 1], [1560, 1.1, -1], [1760, 0.6, 1], [700, 0.5, -1]].forEach(e => { const x = e[0], k = e[1]; ln([[x, 700], [x, 700 - 300 * k]], 6, INK, 0.6); ln([[x - 90 * k, 700 - 250 * k], [x + 90 * k, 700 - 250 * k]], 5, INK, 0.6); robe(x, 700 - 262 * k, k, PALE, e[2] * s1); K.blob(ctx, r, x, 700 - 290 * k, 22 * k, 24 * k, PALE, 3.5); });
        A(0.65); ctx.save(); ctx.translate(960, 470); ctx.rotate(-0.5 + 0.06 * s1); ln([[0, 220], [0, -150]], 7, INK, 0.5); quad([[0, -150], [150, -196], [250, -150], [150, -164]], PALE, 4); ctx.restore();
        A(0.4); cloud(300 - 12 * s1, 190, 0.9); A(0.5); rect(1200, 150, 520, 26, PALE, 0);
        note('ils n\'ont laissé que les habits.', 1100, 250, 0.02);
      } else if (slot === 'elite') {
        A(0.55); wheat(0, 1920, 706, 110, 64);
        A(0.6); for (let k = 0; k < 4; k++) K.ring(ctx, r, 1000, 640, 560 - k * 120, 78 - k * 16, 548 - k * 120, 72 - k * 16, INK, 0);
        A(0.5); for (let i = 0; i < 12; i++) { const a = TAU * i / 12 + TAU * phi / 12; eye(1000 + 500 * Math.cos(a), 640 + 70 * Math.sin(a), 13, RED, i / 12, 0.6); }
        A(0.5); rect(260, 170, 760, 34, PALE, 0); rect(1100, 250, 600, 22, PALE, 0);
        A(0.6); ctx.save(); ctx.translate(1000 + 20 * s1, 230); K.ring(ctx, r, 0, 0, 96, 26, 60, 10, YELLOW, 4); K.blob(ctx, r, 0, -18, 36, 22, PALE, 4); ctx.globalAlpha = 0.14; quad([[-30, 20], [30, 20], [200, 400], [-200, 400]], YELLOW, 0); ctx.restore();
        thread([[420, 400], [640, 330], [1000, 250]]); note('vu du dessus, c\'est un œil.', 300, 420, -0.04);
      } else {
        A(0.5); ladder(960, 760, 990, 300, 60, 64, 6);
        A(0.65); quad([[860, 330], [870, 120], [900, 96], [900, 70], [940, 70], [940, 96], [990, 96], [990, 70], [1030, 70], [1030, 96], [1080, 96], [1080, 70], [1110, 70], [1110, 96], [1130, 120], [1140, 330]], PALE, 5); arch(1000, 330, 34, 90, GREY); rect(930, 150, 30, 44, GREY, 3); rect(1040, 150, 30, 44, GREY, 3);
        A(0.8); ln([[1210, 62], [1150, 120], [1196, 128], [1110, 210]], 6, YELLOW, 0.5); quad([[1060, 96], [1150, 60], [1180, 110], [1120, 150]], YELLOW, 4);
        A(0.65); [[760, 250, 0.5], [1250, 300, -0.6]].forEach((p, i) => { ctx.save(); ctx.translate(p[0], p[1] + 30 * ((phi + i * 0.5) % 1)); ctx.rotate(p[2] + 0.2 * s1); robe(0, 0, 0.9, PALE, 0); ctx.restore(); });
        A(0.7); for (let i = 0; i < 26; i++) { const x = 80 + (i * 263) % 1780, y = 100 + (i * 149) % 300; if (Math.abs(x - 1000) < 220) continue; eye(x, y, 12 + (i % 3) * 5, i % 4 ? RED : BLUE, (i * 0.137) % 1, 0.75, (i % 5 - 2) * 0.1); }
        A(0.4); wheat(0, 1920, 712, 60, 50, 6);
        note('ne crains point.', 1300, 520, 0.02, 28);
      }
    }

    // ================= II · LE FIRMAMENT : une coupole, des étoiles clouées, l'eau derrière la vitre =================
    if (ch === 2) {
      wash(0, 62, 0, 720, '#2f4a8a', 0.2, 0.03);
      const dome = x => 90 + 0.00012 * (x - 960) * (x - 960);
      A(0.5); { const p = []; for (let x = -20; x <= 1940; x += 80) p.push([x, dome(x)]); ln(p, 6, INK, 2); const q = p.map(v => [v[0], v[1] - 22]); A(0.3); ln(q, 2.5, BLUE, 1.5); for (let x = 30; x <= 1890; x += 100) K.blob(ctx, r, x, dome(x) + 12, 4, 4, INK, 0); }
      A(0.3); for (let k = 0; k < 3; k++) { const p = []; for (let x = 0; x <= 1920; x += 60) p.push([x, 72 + k * 8 + 4 * Math.sin(x * 0.02 + TAU * phi + k)]); ln(p, 2, BLUE, 0.4); }
      A(0.4); ln([[0, 700], [1920, 700]], 3, INK, 1.5);
      const nails = pts => pts.forEach((st, i) => { const x0 = st[0], y0 = dome(x0), a = 0.08 * Math.sin(TAU * phi + i * 1.7), x = x0 + Math.sin(a) * st[1], y = y0 + Math.cos(a) * st[1]; A(0.5); ln([[x0, y0], [x, y]], 2, INK, 0.4); A(0.78); if (st[2]) star(x, y + 16, st[2]); else { K.blob(ctx, r, x0, y0 + 10, 7, 7, INK, 0); } });
      if (slot === 'a') {
        nails([[190, 110, 1], [430, 160, 0.8], [700, 90, 1.1], [1260, 130, 0.9], [1500, 80, 1], [1760, 150, 0.8], [330, 0, 0], [1620, 0, 0]]);
        A(0.7); [[560, 300, 0.9, 0.1], [1000, 240, 1.3, 0.4], [1440, 310, 0.9, 0.7]].forEach(d => { ln([[d[0], dome(d[0])], [d[0], d[1] - 80 * d[2]]], 2, INK, 0.4); quad([[d[0], d[1] - 84 * d[2]], [d[0] + 96 * d[2], d[1] + 70 * d[2]], [d[0] - 96 * d[2], d[1] + 70 * d[2]]], PALE, 5); eye(d[0], d[1] + 22 * d[2], 30 * d[2], RED, d[3], 0.8); });
        A(0.6); rect(880, 560, 240, 140, PALE, 4); ln([[880, 600], [1120, 600]], 2.5, INK, 1); label('VEILLEURS', 1000, 582, 15);
        note('ils ne dorment jamais. j\'ai compté.', 1180, 520, -0.03);
      } else if (slot === 'b') {
        nails([[250, 120, 0.9], [1650, 110, 0.9], [520, 0, 0]]);
        A(0.65); rect(700, 200, 600, 500, null, 6); for (let x = 760; x < 1300; x += 60) ln([[x, 206], [x, 696]], 3, INK, 1);
        A(0.35); for (let k = 0; k < 9; k++) { const p = []; for (let x = 706; x <= 1294; x += 42) p.push([x, 240 + k * 50 + 5 * Math.sin(x * 0.03 + TAU * phi + k)]); ln(p, 2, BLUE, 0.3); }
        A(0.55); quad([[790, 420 + 6 * s1], [900, 400 + 6 * s1], [906, 420 + 6 * s1], [796, 440 + 6 * s1]], PALE, 3); [0, 1].forEach(j => { ln([[820 + j * 40, 414 + 6 * s1], [826 + j * 40, 426 + 6 * s1]], 2, INK, 0.2); ln([[830 + j * 40, 412 + 6 * s1], [836 + j * 40, 424 + 6 * s1]], 2, INK, 0.2); });
        A(0.8); K.ring(ctx, r, 1000, 450, 70, 70, 52, 52, PALE, 4); [0, 1, 2, 3].forEach(i => { const a = TAU * i / 4 + 0.3 * s1; ln([[1000 + 52 * Math.cos(a), 450 + 52 * Math.sin(a)], [1000 - 52 * Math.cos(a), 450 - 52 * Math.sin(a)]], 4, INK, 0.3); }); K.blob(ctx, r, 1000, 450, 16, 16, RED, 3);
        A(0.8); plaque('PROMESSE TENUE', 1000, 580, 17); K.blob(ctx, r, 1000, 624, 20, 16, RED, 3);
        A(0.7); { const y = 300 + 300 * phi; quad([[1340, y - 12], [1348, y + 2], [1340, y + 10], [1332, y + 2]], BLUE, 2); }
        note('NE PLUS OUVRIR. voir promesse.', 1330, 250, 0.04);
      } else if (slot === 'c') {
        nails([[300, 0, 0], [760, 0, 0], [1180, 0, 0], [1700, 0, 0], [520, 140, 0.9], [1440, 120, 1]]);
        A(0.65); [[360, 700, 420, 300, 1], [1560, 700, 1500, 280, -1], [1000, 700, 1000, 380, 0]].forEach((p, i) => { ln([[p[0], p[1]], [p[2], p[3]]], 6, INK, 0.8); ln([[p[0] - 50, 700], [p[0] + 50, 700]], 6, INK, 0.5); ctx.save(); ctx.translate(p[2], p[3]); ctx.rotate(p[4] * 0.5 + 0.06 * Math.sin(TAU * phi + i)); rect(-44, -40, 88, 70, GREY, 4); K.blob(ctx, r, 0, -6, 26, 22, YELLOW, 3); ctx.globalAlpha = 0.12; quad([[-30, 30], [30, 30], [220, 460], [-220, 460]], YELLOW, 0); ctx.restore(); });
        A(0.7); ln([[1240, 700], [1280, 210]], 5, INK, 0.8); K.blob(ctx, r, 1284, 170, 62, 62, PALE, 5); K.blob(ctx, r, 1306, 160, 46, 50, CREAM, 0); eye(1262, 172, 18, BLUE, 0.4, 0.6);
        A(0.6); [[640, 300], [860, 250]].forEach(p => { K.blob(ctx, r, p[0], p[1], 9, 9, INK, 0); ln([[p[0], p[1] + 10], [p[0] - 2, p[1] + 60]], 1.5, INK, 0.3); });
        note('c\'est peint. grattez, vous verrez.', 560, 520, -0.03);
      } else if (slot === 'elite') {
        nails([[300, 100, 0.9], [640, 0, 0], [1380, 130, 0.9], [1680, 90, 1]]);
        A(0.7); ln([[1000, dome(1000)], [1000 + 16 * s1, 330]], 5, INK, 0.5); quad([[985 + 16 * s1, 320], [1015 + 16 * s1, 320], [1012 + 16 * s1, 350], [988 + 16 * s1, 350]], YELLOW, 3);
        // tout le décor à l'envers : une maison, un arbre, une échelle, pendus au plafond
        A(0.55); ctx.save(); ctx.translate(0, 0); [[420, 1], [1560, 0.8]].forEach(h => { const x = h[0], k = h[1], y = dome(x) + 4; rect(x - 70 * k, y, 140 * k, 110 * k, PALE, 4); quad([[x - 86 * k, y + 110 * k], [x + 86 * k, y + 110 * k], [x, y + 180 * k]], PALE, 4); rect(x - 16 * k, y, 32 * k, 50 * k, GREY, 3); rect(x + 28 * k, y + 50 * k, 26 * k, 26 * k, YELLOW, 2.5); }); ctx.restore();
        A(0.55); { const x = 760, y = dome(760); quad([[x - 8, y], [x - 5, y + 110], [x + 5, y + 110], [x + 8, y]], PALE, 3.5); K.blob(ctx, r, x, y + 160, 54, 48, PALE, 4); } ladder(1250, dome(1250), 1230, 330, 26, 40, 4);
        A(0.5); for (let i = 0; i < 6; i++) { const x = 300 + i * 260, y = 420 + ((phi * 200 + i * 60) % 260); quad([[x, y + 12], [x + 8, y - 2], [x, y - 10], [x - 8, y - 2]], BLUE, 2); }
        A(0.8); plaque('IL A DIT CE QU\'IL A VU', 1000, 600, 16);
        note('en bas, c\'est en haut.', 1290, 500, 0.05);
      } else {
        nails([[220, 130, 0.9], [520, 0, 0], [1500, 0, 0], [1730, 110, 0.9]]);
        A(0.7); ln([[1010, 706], [1000, 400]], 7, INK, 0.8); K.blob(ctx, r, 1000, 250, 170, 170, PALE, 6);
        { const ph = (phi * 2) % 2, off = ph < 1 ? ph : 2 - ph; ctx.save(); ctx.globalAlpha = 0.55; K.blob(ctx, r, 1000 + 120 * (1 - off * 2), 250, 150, 166, GREY, 0); ctx.restore(); }
        A(0.75); eye(950, 230, 30, BLUE, 0.2, 0.55); eye(1056, 240, 24, RED, 0.6, 0.5); ln([[960, 320], [1000, 334], [1044, 318]], 3, INK, 1);
        A(0.6); [[600, 690, 1], [1400, 690, -1]].forEach(d => { ctx.save(); ctx.translate(d[0], d[1]); ctx.scale(d[2], 1); quad([[-50, 0], [-44, -50], [-10, -60], [30, -110 - 8 * s2], [44, -76], [30, -60], [44, 0]], PALE, 4); ln([[30, -110 - 8 * s2], [36, -150 - 8 * s2]], 2, INK, 0.3); ctx.restore(); });
        A(0.7); quad([[1210, 700], [1200, 640], [1290, 640], [1280, 700]], PALE, 4); ln([[1200, 640], [1245, 600], [1290, 640]], 3, INK, 0.5); { const y = dome(1245) + 520 * phi; if (y < 630) quad([[1245, y - 10], [1252, y + 2], [1245, y + 9], [1238, y + 2]], BLUE, 2); } eye(1245, 668, 16, RED, 0.5, 0.3);
        note('dans le seau, quelque chose a éclos.', 1320, 610, -0.02);
      }
    }

    // ================= III · LE JARDIN : trop bien tenu =================
    if (ch === 3) {
      wash(0, 62, 0, 720, '#5d8a5f', 0.02, 0.2);
      A(0.4); ln([[0, 640], [1920, 640]], 3, INK, 1.5); for (let x = 20; x < 1920; x += 26) ln([[x, 704], [x + 3, 692 - (x % 3) * 2]], 1.6, GREEN, 0.2);
      if (slot === 'a') {
        A(0.6); { const p = [[-20, 640]]; for (let x = 0; x <= 1920; x += 120) p.push([x, 430]); p.push([1940, 640]); quad([[-20, 640], [-20, 430], [1940, 430], [1940, 640]], PALE, 5); K.hatch(ctx, r, 20, 470, 1900, 480, 90, 60, 1.5); }
        A(0.7); [[300, 0.2], [760, 0.5], [1240, 0.1], [1640, 0.8]].forEach(e => eye(e[0], 530, 22, RED, e[1], 0.45));
        A(0.7); ctx.save(); ctx.translate(1000, 560); ctx.rotate(0.06 * s1); [0.5 + 0.2 * s2, -0.5 - 0.2 * s2].forEach(a => { ctx.save(); ctx.rotate(a); quad([[-6, 0], [-16, -220], [0, -260], [16, -220], [6, 0]], PALE, 4); ctx.restore(); }); K.blob(ctx, r, 0, 0, 14, 14, RED, 3); [1, -1].forEach(sg => K.ring(ctx, r, sg * 40, 80, 26, 44, 16, 32, INK, 0)); ctx.restore();
        A(0.6); ln([[60, 380], [1860, 380]], 2, RED, 0.3); [60, 1860].forEach(x => ln([[x, 640], [x, 360]], 4, INK, 0.4));
        A(0.5); for (let i = 0; i < 9; i++) { const x = 200 + i * 190, y = 390 + ((phi * 240 + i * 53) % 240); quad([[x, y], [x + 8, y + 5], [x, y + 11], [x - 7, y + 5]], GREEN, 1.5); }
        A(0.8); plaque('TOUT À LA MÊME HAUTEUR', 1000, 250, 17, 110);
        note('eux aussi, on les a taillés.', 1300, 330, 0.03);
      } else if (slot === 'b') {
        A(0.6); [[260, 640, 1.2], [620, 640, 0.9], [1380, 640, 0.9], [1720, 640, 1.2], [940, 640, 0.6]].forEach(t => tree(t[0], t[1], t[2], true));
        A(0.65); ladder(1040, 690, 1110, 330, 30, 46, 5); ladder(1180, 690, 1110, 330, 30, 46, 5);
        A(0.7); quad([[820, 700], [806, 650], [900, 650], [886, 700]], PALE, 4); [[830, 640], [856, 634], [878, 642]].forEach(p => K.blob(ctx, r, p[0], p[1], 10, 10, RED, 2)); ln([[820, 620], [830, 560], [800, 520]], 2, INK, 1);
        A(0.6); { const y = 380 + 250 * ((phi * 1) % 1); K.blob(ctx, r, 1500, y, 9, 9, RED, 2); }
        A(0.8); plaque('NE TOUCHEZ À RIEN', 420, 250, 17, 120);
        note('les fruits tombent. ils les raccrochent.', 1180, 250, -0.03);
      } else if (slot === 'c') {
        A(0.5); quad([[820, 700], [1100, 700], [1010, 360], [990, 360]], PALE, 3); ln([[960, 700], [1000, 360]], 1.5, INK, 0.5);
        A(0.7); [['rat', 620, 690, 1.3], ['crapaud', 1340, 690, 1.3], ['hibou', 760, 560, 0.9], ['serpent', 1220, 560, 0.9], ['    ', 880, 470, 0.6], ['MOI', 1120, 470, 0.6]].forEach((p, i) => { const k = p[3]; ln([[p[1], p[2]], [p[1], p[2] - 90 * k]], 5 * k, INK, 0.4); ctx.save(); ctx.translate(p[1], p[2] - 110 * k); ctx.rotate((i % 2 ? 1 : -1) * 0.04); rect(-70 * k, -26 * k, 140 * k, 52 * k, PALE, 3.5); label(p[0], 0, -4 * k, 22 * k, i === 5 ? RED : INK); ln([[-40 * k, 14 * k], [40 * k, 14 * k]], 2, GREY, 2); ln([[-36 * k, 18 * k], [36 * k, 12 * k]], 2, GREY, 2); ctx.restore(); });
        A(0.55); tree(240, 640, 1.2); tree(1700, 640, 1.2); tree(1000, 380, 0.3);
        A(0.7); eye(240, 430, 22, RED, 0.2, 0.4); eye(1700, 430, 22, RED, 0.7, 0.4);
        note('sous chaque nom, un autre.', 1300, 300, 0.03);
      } else if (slot === 'elite') {
        A(0.55); [[200, 640, 1.3], [520, 640, 0.8], [1480, 640, 0.8], [1780, 640, 1.3]].forEach(t => tree(t[0], t[1], t[2]));
        A(0.7); quad([[960, 700], [970, 300], [1040, 300], [1050, 700]], PALE, 5); K.hatch(ctx, r, 986, 340, 1000, 680, 9, 22, 0.4);
        ctx.save(); ctx.translate(1006, 420); ctx.rotate(-0.5); ln([[0, 0], [-220, 0]], 5, INK, 0.3); quad([[-220, -16], [-180, 0], [-220, 16], [-250, 0]], RED, 3); ctx.restore();
        K.shape(ctx, r, K.ellipsePts(1005, 520, 20, 26, 20), null, 3); K.shape(ctx, r, [[1005, 500], [990, 478], [1005, 488], [1020, 478]], RED, 2.5);
        A(0.75); [[760, 696, -0.3], [1000, 704, 0], [1240, 696, 0.3]].forEach((p, i) => { ctx.save(); ctx.translate(p[0], p[1]); ctx.rotate(p[2] + 0.1 * Math.sin(TAU * phi + i)); quad([[0, 0], [-30, -30], [-12, -34], [0, -60], [12, -34], [30, -30]], GREEN, 3); ctx.restore(); });
        A(0.5); pencil([[700, 690], [700, 420], [820, 420], [820, 690]]); pencil([[940, 690], [940, 400], [1060, 400], [1060, 690]]); pencil([[1180, 690], [1180, 420], [1300, 420], [1300, 690]]);
        note('il vise encore où ils se tenaient.', 1220, 280, 0.03);
      } else {
        A(0.55); [[180, 640, 1.2], [1760, 640, 1.2]].forEach(t => tree(t[0], t[1], t[2], true));
        A(0.65); [[660, 700, 660, 250], [1340, 700, 1340, 250]].forEach(p => { rect(p[0] - 34, p[3], 68, p[1] - p[3], PALE, 5); rect(p[0] - 46, p[3] - 26, 92, 26, PALE, 4); K.hatch(ctx, r, p[0] - 20, p[3] + 30, p[0] - 10, p[1] - 20, 12, 24, 0.4); }); { const p = []; for (let j = 0; j <= 10; j++) { const a = Math.PI + Math.PI * j / 10; p.push([1000 + 340 * Math.cos(a), 250 + 150 * Math.sin(a)]); } ln(p, 6, INK, 1.5); }
        A(0.8); ctx.save(); ctx.translate(1000, 470); ctx.rotate(TAU * phi); [0, 1, 2, 3].forEach(i => { ctx.save(); ctx.rotate(TAU * i / 4); quad([[-9, -20], [0, -230], [9, -20]], i % 2 ? YELLOW : RED, 3.5); ctx.restore(); }); K.blob(ctx, r, 0, 0, 22, 22, PALE, 4); ctx.restore(); eye(1000, 470, 16, RED, 0.1, 0.8);
        A(0.7); quad([[800, 700], [806, 640], [900, 640], [906, 700]], PALE, 4); K.hatch(ctx, r, 816, 650, 890, 652, 6, 30, 1.5); { const p = []; for (let j = 0; j <= 8; j++) { const a = Math.PI + Math.PI * j / 8; p.push([853 + 76 * Math.cos(a), 640 + 110 * Math.sin(a)]); } ln(p, 3, BLUE, 0.6); ln([[777, 640], [777, 700]], 3, BLUE, 0.4); ln([[929, 640], [929, 700]], 3, BLUE, 0.4); } label('PIÈCE N° 1', 853, 716, 13);
        A(0.6); K.blob(ctx, r, 1180, 692, 70, 14, null, 2.5);
        note('un rond où rien ne repousse.', 1270, 680, -0.02);
      }
    }

    // ================= IV · LA MER DE VERRE : une vitre à perte de vue =================
    if (ch === 4) {
      wash(0, 62, 0, 720, '#2f4a8a', 0.03, 0.16);
      A(0.45); ln([[0, 400], [960, 396], [1920, 400]], 3.5, INK, 1.5);
      [450, 520, 600, 680].forEach((y, k) => { A(0.18); ln([[0, y], [960, y + 3], [1920, y]], 2.5, BLUE, 1); A(0.5); for (let j = 0; j < 7; j++) { const x = ((j * 300 + phi * 300 * (k % 2 ? 1 : -1) + k * 90) % 2100 + 2100) % 2100 - 90; ln([[x, y - 5], [x + 54 + k * 14, y - 5]], 2.5, PALE, 0.4); } });
      if (slot === 'a') {
        // les reflets : quatre grandes silhouettes debout, tête en bas sous l'horizon, en retard d'un geste
        A(0.5); [[380, RED, 0], [700, GREEN, 0.2], [1300, YELLOW, 0.4], [1620, BLUE, 0.6]].forEach(e => { const sw = 14 * Math.sin(TAU * (phi - e[2])); ctx.save(); ctx.translate(e[0], 404); quad([[-40, 0], [40, 0], [56 + sw, 200], [-56 + sw, 200]], e[1], 4); K.blob(ctx, r, sw * 1.2, 236, 34, 38, PALE, 4); ln([[-40, 30], [-90 + sw, 120]], 6, INK, 0.5); ln([[40, 30], [90 + sw, 120]], 6, INK, 0.5); ctx.restore(); });
        A(0.75); [[380, 0], [700, 0.2], [1300, 0.4], [1620, 0.6]].forEach(e => { ctx.save(); ctx.translate(e[0], 404); quad([[-14, 0], [14, 0], [10, -44], [-10, -44]], INK, 0); K.blob(ctx, r, 0, -54, 12, 12, INK, 0); ctx.restore(); });
        A(0.6); crack(1000, 560, 9, 300);
        A(0.8); plaque('SILENCE', 1000, 240, 18, 150);
        note('il est plus grand que moi. il est debout.', 1150, 330, 0.02);
      } else if (slot === 'b') {
        A(0.65); [[200, 420, 0.8, -0.05], [420, 470, 1.1, 0.04], [700, 430, 0.8, 0.02], [1000, 520, 1.5, -0.03], [1320, 440, 0.9, 0.05], [1560, 480, 1.1, -0.04], [1780, 420, 0.8, 0.03]].forEach((h, i) => harp(h[0], h[1], h[2], h[3] + 0.015 * Math.sin(TAU * phi + i)));
        A(0.7); [[840, 690], [900, 696], [1150, 692]].forEach((p, i) => { K.blob(ctx, r, p[0], p[1] - 18, 26, 22, PALE, 3.5); for (let k = 0; k < 4; k++) ln([[p[0] - 22 + k * 4, p[1] - 30 + k * 8], [p[0] + 22 - k * 3, p[1] - 26 + k * 7]], 1.5, INK, 0.6); ln([[p[0] + 24, p[1] - 14], [p[0] + 60 + 10 * s1, p[1] - 4]], 1.5, INK, 0.6); });
        A(0.8); plaque('CORDES : RANGÉES', 1000, 230, 16, 0);
        note('elles jouent quand même. écoutez.', 1200, 320, -0.03);
      } else if (slot === 'c') {
        A(0.75); [[300, 500, 1.3, 0], [620, 610, 1.8, 0.3], [1000, 480, 1.1, 0.6], [1340, 620, 2, 0.1], [1660, 520, 1.4, 0.8], [840, 670, 1, 0.5], [1500, 430, 0.8, 0.2]].forEach(e => ember(e[0], e[1], e[2], e[3]));
        A(0.6); crack(620, 610, 8, 260); crack(1340, 620, 9, 300);
        A(0.6); for (let i = 0; i < 7; i++) { const x = 300 + i * 220, u = (phi + i * 0.17) % 1; ctx.save(); ctx.globalAlpha = 0.5 * (1 - u); ln([[x, 380 - 120 * u], [x + 10 * Math.sin(u * 9), 350 - 120 * u], [x - 6, 320 - 120 * u]], 2, GREY, 0.5); ctx.restore(); }
        A(0.55); K.blob(ctx, r, 1000, 190, 90, 26, PALE, 3.5); K.blob(ctx, r, 1180, 230, 60, 18, PALE, 3);
        note('du feu sous la glace. depuis toujours.', 1160, 330, 0.03);
      } else if (slot === 'elite') {
        A(0.65); rect(860, 210, 280, 190, PALE, 5); quad([[840, 210], [1160, 210], [1000, 130]], PALE, 5); rect(930, 260, 140, 80, GREY, 4); eye(1000, 300, 34, RED, 0.2, 0.7);
        A(0.6); for (let row = 0; row < 3; row++) for (let i = 0; i < 9; i++) { const x = 260 + i * 60 + row * 20, y = 470 + row * 70; for (let k = 0; k < 4; k++) ln([[x + k * 9, y], [x + k * 9 + 2, y + 34]], 2.5, INK, 0.3); if (!(row === 2 && i > 5)) ln([[x - 6, y + 26], [x + 36, y + 8]], 2.5, INK, 0.3); }
        A(0.7); ctx.save(); ctx.translate(1360, 660); ctx.rotate(0.5); rect(-60, -20, 60, 40, GREY, 3.5); rect(0, -20, 60, 40, GREY, 3.5); K.blob(ctx, r, -60, 0, 8, 22, PALE, 3); K.blob(ctx, r, 60, 0, 8, 22, PALE, 3); ctx.restore();
        A(0.65); for (let i = 0; i < 9; i++) { const x = 1250 + (i * 71) % 560, y = 420 + (i * 37) % 150; quad([[x, y - 26], [x + 22, y + 12], [x - 22, y + 12]], PALE, 3); eye(x, y, 9, RED, i / 9, 0.8); }
        note('le dernier paquet n\'est pas fini.', 300, 440, -0.02);
      } else {
        A(0.6); ctx.save(); ctx.translate(1000, 400); [-1, 1].forEach(sg => [0.35, 0.8, 1.25].forEach((a, i) => { ctx.save(); ctx.rotate(sg * (a + 0.05 * Math.sin(TAU * phi + i))); quad([[0, 0], [-34, -260], [0, -330], [34, -260]], PALE, 4.5); for (let j = 0; j < 5; j++) ln([[-18, -60 - j * 44], [0, -84 - j * 44], [18, -60 - j * 44]], 2, INK, 0.4); ctx.restore(); })); K.blob(ctx, r, 0, -40, 50, 60, PALE, 5); eye(0, -50, 30, RED, 0.2, 0.25); ctx.restore();
        A(0.75); quad([[860, 700], [880, 620], [1120, 620], [1140, 700]], GREY, 4); [[930, 612, 0], [1000, 606, 0.3], [1070, 612, 0.6]].forEach(e => ember(e[0], e[1], 1.3, e[2])); for (let i = 0; i < 4; i++) { const u = (phi + i * 0.25) % 1; ctx.save(); ctx.globalAlpha = 0.5 * (1 - u); ln([[940 + i * 40, 590 - 90 * u], [950 + i * 40 + 8 * Math.sin(u * 8), 560 - 90 * u]], 2, GREY, 0.4); ctx.restore(); }
        A(0.6); { const hx = 1400, hy = 610; K.blob(ctx, r, hx, hy, 40, 34, FLESH, 4); for (let i = 0; i < 4; i++) K.blob(ctx, r, hx - 34 + i * 23, hy - 50, 10, 24, FLESH, 3.5); K.blob(ctx, r, hx + 52, hy - 6, 20, 10, FLESH, 3.5); crack(hx, hy, 6, 150); }
        note('ton péché est expié.', 1180, 250, 0.03, 28);
      }
    }

    // ================= V · LA CITÉ AUX DOUZE PORTES : or pâle, guichets, registres =================
    if (ch === 5) {
      wash(0, 62, 0, 720, '#c9a13a', 0.14, 0.03);
      A(0.4); ln([[0, 640], [1920, 640]], 3, INK, 1.5);
      const skyline = () => { A(0.4); [[40, 200, 90], [150, 320, 110], [280, 240, 80], [1500, 280, 100], [1620, 380, 120], [1760, 230, 100]].forEach((b, i) => building(b[0], 640, b[2], b[1], (i + Math.floor(phi * 4)) % 2 === 0)); };
      if (slot === 'a') {
        skyline();
        A(0.7); rect(780, 270, 440, 370, PALE, 5); rect(830, 330, 340, 190, null, 4); ln([[830, 520], [1170, 520]], 5, INK, 0.5); K.blob(ctx, r, 1000, 500, 44, 12, GREY, 3); rect(800, 286, 400, 30, GREY, 3); label('GUICHET UNIQUE', 1000, 301, 16, CREAM);
        A(0.6); K.blob(ctx, r, 1000, 400, 44, 50, null, 3); eye(1000, 396, 22, RED, 0.3, 0.2);
        A(0.7); [[420, 0], [560, 1], [700, 2]].forEach(p => { ln([[p[0], 700], [p[0], 560]], 6, INK, 0.4); K.blob(ctx, r, p[0], 552, 12, 12, YELLOW, 3); K.blob(ctx, r, p[0], 702, 26, 8, INK, 0); }); [[420, 560], [560, 700]].forEach(p => { const q = []; for (let j = 0; j <= 6; j++) q.push([p[0] + (p[1] - p[0]) * j / 6, 566 + 26 * Math.sin(Math.PI * j / 6)]); ln(q, 4, RED, 0.6); });
        A(0.75); rect(1300, 430, 110, 200, PALE, 4); rect(1320, 450, 70, 50, GREY, 3); label('N°', 1355, 474, 20, CREAM); { const y = 520 + 36 * phi; rect(1336, y, 38, 54, PALE, 2.5); } label('4 000 000 000', 1355, 600, 11);
        A(0.8); plaque('ESSUYEZ VOS PATTES', 1000, 210, 16, 0);
        note('motif de la visite : retour à l\'envoyeur.', 1260, 380, -0.03);
      } else if (slot === 'b') {
        A(0.65); [[260, 1.2], [620, 0.9], [1000, 1.4], [1380, 0.9], [1740, 1.2]].forEach((s, si) => { const x = s[0], k = s[1], top = 640 - 420 * k; rect(x - 90 * k, top, 180 * k, 420 * k, PALE, 5); quad([[x - 90 * k, top], [x + 90 * k, top], [x, top - 80 * k]], YELLOW, 4.5); for (let row = 0; row < 5; row++) for (let col = 0; col < 3; col++) { const ex = x - 50 * k + col * 50 * k, ey = top + 50 * k + row * 70 * k; ln([[ex - 16 * k, ey], [ex, ey + 8 * k], [ex + 16 * k, ey]], 2.5, INK, 0.4); if (si === 2 && row === 2 && col === 1) eye(ex, ey, 16 * k, RED, 0.6, 0.12); } });
        A(0.7); ln([[340, 300], [540, 320]], 2, INK, 1.5); [0.3, 0.6].forEach((u, i) => { const x = 340 + 200 * u, y = 302 + 20 * u; quad([[x - 20, y], [x + 20, y + 4], [x + 22 + 5 * s1, y + 44], [x - 18 + 5 * s1, y + 40]], PALE, 2.5); });
        A(0.6); { const y = 300 + 300 * phi; quad([[1180, y - 10], [1187, y + 2], [1180, y + 9], [1173, y + 2]], BLUE, 2); }
        A(0.8); plaque('NE PAS RÉVEILLER', 1000, 690, 15, 0);
        note('il essuiera toute larme.', 1160, 180, 0.03);
      } else if (slot === 'c') {
        A(0.6); for (let row = 0; row < 5; row++) { const y = 150 + row * 100; ln([[60, y + 86], [1860, y + 86]], 4, INK, 1); for (let i = 0; i < 44; i++) { const x = 70 + i * 41, h = 56 + ((i * 7 + row * 13) % 5) * 6, lean = (i * 5 + row) % 9 === 0 ? 0.2 : 0; ctx.save(); ctx.translate(x + 16, y + 86); ctx.rotate(lean); K.shape(ctx, r, [[-15, 0], [-15, -h], [15, -h], [15, 0]], (i + row) % 7 === 0 ? YELLOW : (i * 3 + row) % 11 === 0 ? RED : PALE, 2.5); ln([[-8, -h + 12], [8, -h + 12]], 1.5, INK, 0.2); ctx.restore(); } }
        [80, 1840].forEach(x => { A(0.6); ln([[x - 20, 150], [x - 20, 640]], 5, INK, 0.5); });
        A(0.7); ladder(1010 + 60 * s1, 700, 960 + 60 * s1, 130, 34, 52, 5); K.blob(ctx, r, 985 + 60 * s1, 706, 12, 12, INK, 0); K.blob(ctx, r, 1040 + 60 * s1, 706, 12, 12, INK, 0);
        A(0.7); ctx.save(); ctx.translate(620, 600); ctx.rotate(-0.06); quad([[-150, 0], [0, 14], [0, 110], [-150, 96]], PALE, 4); quad([[150, 0], [0, 14], [0, 110], [150, 96]], PALE, 4); for (let k = 0; k < 6; k++) { ln([[-136, 16 + k * 13], [-14, 28 + k * 13]], 2, INK, 0.3); ln([[14, 28 + k * 13], [136, 16 + k * 13]], 2, k % 2 ? INK : RED, 0.3); } ctx.restore();
        note('des pages entières. rayées.', 1180, 620, 0.02);
      } else if (slot === 'elite') {
        skyline();
        A(0.65); for (let i = 0; i < 6; i++) { const x = 440 + i * 224; arch(x, 640, 76, 420, null); }
        A(0.7); quad([[880, 700], [900, 520], [1100, 520], [1120, 700]], PALE, 5); ctx.save(); ctx.translate(1000, 500); quad([[-190, -40], [0, -14], [0, 60], [-190, 34]], PALE, 4.5); quad([[190, -40], [0, -14], [0, 60], [190, 34]], PALE, 4.5); for (let k = 0; k < 5; k++) { ln([[-170, -22 + k * 13], [-16, -2 + k * 13]], 2, k === 2 ? RED : INK, 0.3); ln([[16, -2 + k * 13], [170, -22 + k * 13]], 2, INK, 0.3); } { const fl = 0.5 + 0.5 * s1; quad([[0, -14], [120 * fl, -70 - 30 * (1 - fl)], [130 * fl, 0 - 20 * (1 - fl)], [0, 60]], PALE, 3); } ctx.restore();
        A(0.75); ln([[1000, 62], [1000, 250]], 3, INK, 0.3); quad([[950, 300], [970, 250], [1030, 250], [1050, 300]], YELLOW, 4); ctx.save(); ctx.globalAlpha = 0.14; quad([[950, 300], [1050, 300], [1260, 640], [740, 640]], YELLOW, 0); ctx.restore();
        note('ouvert à votre page.', 1180, 420, 0.03, 28);
      } else {
        skyline();
        A(0.7); ln([[1000, 700], [1000, 150]], 9, INK, 0.5); ctx.save(); ctx.translate(1000, 190); ctx.rotate(0.07 * s1); ln([[-520, 0], [520, 0]], 8, INK, 0.5); [-520, 520].forEach(x => { ln([[x, 0], [x - 90, 190]], 2.5, INK, 0.3); ln([[x, 0], [x + 90, 190]], 2.5, INK, 0.3); quad([[x - 120, 190], [x + 120, 190], [x + 80, 230], [x - 80, 230]], YELLOW, 4.5); }); eye(-520, 176, 22, RED, 0.3, 0.5); K.blob(ctx, r, 520, 168, 30, 22, PALE, 3.5); ctx.restore(); K.blob(ctx, r, 1000, 190, 22, 22, YELLOW, 4);
        A(0.65); for (let i = 0; i < 12; i++) { const x = 260 + i * 128 + (i > 5 ? 0 : 0); if (Math.abs(x - 1000) < 80) continue; chair(x, 640, 0.9); }
        A(0.75); quad([[900, 700], [915, 580], [1085, 580], [1100, 700]], PALE, 5); rect(900, 566, 200, 18, GREY, 3);
        note('il n\'est pas contre vous. il est au dossier.', 1160, 470, -0.02);
      }
    }

    // ================= VI · SALEM : presque plus rien sur la page =================
    if (ch === 6) {
      wash(0, 62, 0, 720, '#8a8478', 0.0, 0.08);
      A(0.6); pencil([[0, 640], [1920, 640]]); pencil([[1000, 300], [0, 720]]); pencil([[1000, 300], [1920, 720]]); pencil([[1000, 300], [500, 720]]); pencil([[1000, 300], [1500, 720]]);
      if (slot === 'a') {
        A(0.7); table(200, 1720, 500, 60);
        A(0.65); for (let i = 0; i < 9; i++) { const x = 300 + i * 165; K.blob(ctx, r, x, 512, 34, 10, PALE, 3); ln([[x - 50, 500], [x - 50, 524]], 2.5, INK, 0.3); ln([[x + 50, 500], [x + 50, 524]], 2.5, INK, 0.3); if (i % 2 === 0) { quad([[x - 12, 470], [x + 12, 470], [x + 8, 500], [x - 8, 500]], RED, 3); } else K.blob(ctx, r, x, 484, 30, 16, YELLOW, 3.5); }
        A(0.6); for (let i = 0; i < 8; i++) { const x = 380 + i * 165; chair(x, 500, 1); K.blob(ctx, r, x, 452, 22, 9, i === 3 ? RED : BLUE, 2.5); }
        A(0.5); for (let i = 0; i < 3; i++) { const x = 620 + i * 330; for (let j = -1; j <= 1; j += 2) { const p = []; for (let q = 0; q <= 5; q++) p.push([x + j * 11 + 6 * Math.sin(TAU * phi + q * 1.1 + i), 460 - q * 14]); ln(p, 2, GREY, 0.4); } }
        A(0.8); plaque('C\'EST PRÊT', 1000, 220, 18, 0);
        note('un coussin à ma taille. quelqu\'un y a pensé.', 1160, 320, 0.02);
      } else if (slot === 'b') {
        A(0.7); pencil([[300, 640], [300, 200], [760, 200], [760, 640]]); pencil([[300, 200], [530, 100], [760, 200]]); pencil([[1240, 640], [1240, 260], [1640, 260], [1640, 640]]); pencil([[1100, 640], [1100, 420], [1180, 420], [1180, 640]]);
        A(0.75); ctx.save(); ctx.translate(980 + 160 * s1, 560); ctx.rotate(-0.3); rect(-70, -30, 140, 60, PALE, 4.5); rect(-70, -30, 50, 60, BLUE, 4); ctx.restore();
        A(0.65); for (let i = 0; i < 16; i++) { const x = 760 + (i * 53) % 480, y = 610 + (i * 17) % 60; ln([[x, y], [x + 10, y - 4], [x + 16, y + 3]], 2.5, GREY, 0.6); }
        A(0.5); rect(820, 300, 400, 150, PALE, 0);
        A(0.7); eye(1020, 376, 26, RED, 0.4, 0.3);
        note('ils en ont laissé un.', 1240, 380, 0.03); note('la gomme a oublié', 520, 520, -0.04);
      } else if (slot === 'c') {
        A(0.65); ln([[160, 200], [1760, 200]], 5, INK, 1.5); [160, 1760].forEach(x => ln([[x, 640], [x, 190]], 6, INK, 0.5));
        A(0.65); [[360, 1.4, GREY], [640, 1, PALE], [1000, 1.7, PALE], [1360, 1, RED], [1620, 1.3, PALE]].forEach((h, i) => { const x = h[0], k = h[1]; ln([[x, 200], [x, 226]], 3, INK, 0.2); ln([[x - 40 * k, 248], [x, 226], [x + 40 * k, 248]], 3.5, INK, 0.4); robe(x, 244, k * 1.5, h[2], Math.sin(TAU * phi + i)); if (i === 2) { K.blob(ctx, r, x, 250, 24, 10, YELLOW, 3); eye(x, 330, 18, RED, 0.5, 0.3); } });
        A(0.75); [[420, 690, 0.7], [1000, 696, 0.6], [1080, 690, 0.6], [1500, 694, 0.7]].forEach(p => shoes(p[0], p[1], p[2]));
        note('trop grands. tous.', 1180, 600, 0.03);
      } else if (slot === 'elite') {
        A(0.7); table(120, 1800, 480, 80);
        A(0.65); K.blob(ctx, r, 1000, 462, 90, 34, YELLOW, 4.5); ln([[940, 452], [1060, 452]], 2, INK, 1); ln([[950, 470], [1050, 470]], 2, INK, 1); quad([[1180, 420], [1220, 420], [1212, 484], [1188, 484]], RED, 4); quad([[770, 440], [810, 440], [806, 484], [774, 484]], PALE, 4); ctx.save(); ctx.translate(880, 480); ctx.rotate(-0.2 + 0.1 * s1); quad([[0, -6], [120, -10], [150, 0], [120, 6], [0, 6]], PALE, 3); rect(-50, -8, 50, 16, GREY, 3); ctx.restore();
        A(0.6); for (let i = 0; i < 7; i++) { const x = 250 + i * 240; if (i === 3) continue; chair(x, 478, 1.1); K.blob(ctx, r, x, 360, 30, 34, PALE, 4); ln([[x - 12, 372], [x + 12, 372]], 2, INK, 1.5); }
        // sous la table : les dessins au crayon de couleur
        A(0.75); ctx.save(); ctx.translate(1000, 640); ln([[-70, 40], [-70, -10], [-30, -40], [10, -10], [10, 40], [-70, 40]], 3, RED, 2); K.blob(ctx, r, 70, -30, 20, 20, null, 3); for (let i = 0; i < 8; i++) { const a = TAU * i / 8; ln([[70 + 26 * Math.cos(a), -30 + 26 * Math.sin(a)], [70 + 38 * Math.cos(a), -30 + 38 * Math.sin(a)]], 2.5, YELLOW, 1); } K.blob(ctx, r, -130, -10, 12, 12, null, 3); ln([[-130, 2], [-130, 34], [-144, 52]], 3, BLUE, 2); ln([[-130, 34], [-116, 52]], 3, BLUE, 2); ln([[-148, 14], [-112, 14]], 3, BLUE, 2); ctx.restore();
        note('il a eu trois ans très longtemps.', 1150, 690, -0.02);
      } else {
        A(0.5); K.rays(ctx, r, 1000, 330, 150, 220 + 10 * s2, 260 + 12 * s2, 24, PALE, YELLOW, 2.5);
        A(0.7); quad([[880, 200], [1120, 200], [1140, 560], [860, 560]], PALE, 7); quad([[910, 236], [1090, 236], [1104, 530], [896, 530]], null, 3.5); K.blob(ctx, r, 880, 196, 16, 16, RED, 4); K.blob(ctx, r, 1120, 196, 16, 16, RED, 4); rect(830, 560, 340, 44, YELLOW, 6); ln([[856, 604], [850, 700]], 9, INK, 0.5); ln([[1144, 604], [1150, 700]], 9, INK, 0.5);
        A(0.75); quad([[830, 500], [866, 500], [856, 660 + 6 * s1], [806, 654 + 6 * s1]], RED, 4.5); quad([[1134, 500], [1170, 500], [1194, 654 - 6 * s1], [1144, 660 - 6 * s1]], RED, 4.5);
        { const sw = 9 * s1; ln([[960, 604], [956 + sw, 650]], 9, FLESH, 0.3); ln([[1040, 604], [1044 - sw, 650]], 9, FLESH, 0.3); K.blob(ctx, r, 956 + sw, 656, 12, 8, FLESH, 3.5); K.blob(ctx, r, 1044 - sw, 656, 12, 8, FLESH, 3.5); }
        A(0.6); [[620, 1], [1380, 1]].forEach((w, i) => { K.ring(ctx, r, w[0], 600, 90, 90, 72, 72, PALE, 4); for (let k = 0; k < 8; k++) { const a = TAU * k / 8 + TAU * phi / 8 * (i ? 1 : -1); ln([[w[0] + 20 * Math.cos(a), 600 + 20 * Math.sin(a)], [w[0] + 72 * Math.cos(a), 600 + 72 * Math.sin(a)]], 3, INK, 0.3); eye(w[0] + 81 * Math.cos(a), 600 + 81 * Math.sin(a), 8, RED, k / 8, 0.7, a); } });
        A(0.6); chair(1290, 560, 1.6);
        A(0.8); plaque('C\'EST PRÊT', 420, 250, 17, 0);
        note('à sa droite, un siège vide.', 1330, 380, 0.03);
      }
    }
    ctx.restore(); ctx.globalAlpha = 1;
    return true;
  }

  window.inkUI = window.inkUI || {};
  window.inkUI.fightDecor = fightDecor;
  window.inkUI.fightDecorIds = (function () { const a = []; for (let ch = 1; ch <= 6; ch++) ['a', 'b', 'c', 'elite', 'boss'].forEach(s => a.push('ch' + ch + '_' + s)); return a; })();
})();
