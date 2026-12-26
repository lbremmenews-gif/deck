// Les événements en mini-jeux, lot 13 (demande de Loïc du 24 décembre 2026, 13 h 20) : Pas Très Brillant, clin d'œil à Shining. Suite de minijeux12.js.
// Export : minijeuxkit.js. Écrans : CombatScreen.LiveGames13.cs. Règles : Rules/Flow/LiveGame13.cs.
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, COBALT = '#2f55a4', OCRE = '#e3a83c', SAUGE = '#86a97c', TAU = Math.PI * 2, PI = Math.PI;
  const lerp = (a, b, t) => a + (b - a) * t, pol = (cx, cy, q, a) => [cx + Math.cos(a) * q, cy + Math.sin(a) * q];
  const at = (c, dx, dy, s, fn, rot) => { c.save(); c.translate(dx, dy); if (rot) c.rotate(rot); if (s) c.scale(s, s); fn(); c.restore(); };
  const arc = (cx, cy, rx, ry, a0, a1, n) => { const pts = []; for (let i = 0; i <= (n || 14); i++) { const a = a0 + (a1 - a0) * i / (n || 14); pts.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return pts; };
  const rond = (cx, cy, rx, ry, n) => K.ellipsePts(cx, cy, rx, ry || rx, n || 36), ferme = p => p.concat([p[0], p[1]]);
  const alpha = (c, a, fn) => { c.save(); c.globalAlpha = a; fn(); c.restore(); };
  const lisse = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n; i++) { const a = p[(i + n - 1) % n], b = p[i], d = p[(i + 1) % n], e = p[(i + 2) % n]; for (let k = 0; k < (m || 5); k++) { const t = k / (m || 5), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } return o; };
  const fil = (p, m) => { const o = [], n = p.length; for (let i = 0; i < n - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Math.min(n - 1, i + 2)]; for (let k = 0; k < (m || 6); k++) { const t = k / (m || 6), f = j => 0.5 * (2 * b[j] + (d[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * d[j] - e[j]) * t * t + (3 * b[j] - a[j] - 3 * d[j] + e[j]) * t * t * t); o.push([f(0), f(1)]); } } o.push(p[n - 1]); return o; };
  const degrade = (c, x0, y0, x1, y1, ...s) => { const g = c.createLinearGradient(x0, y0, x1, y1); s.forEach((q, i) => g.addColorStop(i / (s.length - 1), q)); return g; };
  const arrondi = (x0, y0, x1, y1, q, n) => [].concat(arc(x1 - q, y0 + q, q, q, -PI / 2, 0, n || 8), arc(x1 - q, y1 - q, q, q, 0, PI / 2, n || 8), arc(x0 + q, y1 - q, q, q, PI / 2, PI, n || 8), arc(x0 + q, y0 + q, q, q, PI, PI * 1.5, n || 8));
  const chemin = (c, pts) => { c.beginPath(); pts.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.closePath(); };
  const dedans = (c, pts, fn) => { c.save(); chemin(c, pts); c.clip(); fn(); c.restore(); };
  const carre = (x, y, w, h) => [[x, y], [x + w, y], [x + w, y + h], [x, y + h]];
  const grain = c => P.matiere(c, { atop: true, pigment: 0.34, grain: 0.5 });

  // ================================================================== LE COULOIR, EN MORCEAUX DE PAPIER PEINT
  // Tout est à plat : l'écran le met en perspective. Un couloir fait 2 de large et 2,3 de haut ; 512 points pour 1.
  const teinter = (c, pigment, force) => {   // le grain du papier, sur une image de n'importe quelle taille : retourné en miroir, il se répète sans couture
    const w = c.canvas.width, h = c.canvas.height, p = P.pigmentTex(11), x2 = w / 2, y2 = h / 2; c.save(); c.setTransform(1, 0, 0, 1, 0, 0); c.globalCompositeOperation = 'multiply'; c.globalAlpha = pigment;
    [[1, 1], [-1, 1], [1, -1], [-1, -1]].forEach(q => { c.save(); c.translate(q[0] > 0 ? 0 : w, q[1] > 0 ? 0 : h); c.scale(q[0], q[1]); c.drawImage(p, 0, 0, 1900, 1060, 0, 0, x2, y2); c.restore(); }); c.restore();
    for (let y = 0; y < h; y += 1000) for (let x = 0; x < w; x += 1900) { const m = P.mk(Math.min(1900, w - x), Math.min(1000, h - y), k => { k.fillStyle = '#fff'; k.fillRect(0, 0, 1900, 1000); P.matiere(k, { pigment: 0, grain: force }); }); c.save(); c.globalCompositeOperation = 'multiply'; c.drawImage(m, x, y); c.restore(); }
  };
  const U = 512, HM = 1176, LAITON = '#d8a437', BOISERIE = '#f3e8cc', PLINTHE = '#5a3027', NUIT = '#1c1424';

  // la moquette : des hexagones emboîtés, et dans chacun un œil ; pareille à l'endroit et à l'envers. 2 sur 2.
  function moquette(c, r) {
    const S = 1024, w = 256, h = 256, C0 = '#b8402c', C1 = '#e0953a', C2 = '#4b1d23', hexa = (x, y, k) => [[x, y - 0.655 * h * k], [x + w / 2 * k, y - 0.335 * h * k], [x + w / 2 * k, y + 0.335 * h * k], [x, y + 0.655 * h * k], [x - w / 2 * k, y + 0.335 * h * k], [x - w / 2 * k, y - 0.335 * h * k]];
    c.fillStyle = C2; c.fillRect(0, 0, S, S);
    for (let j = 0; j < 5; j++) for (let i = -1; i < 5; i++) {
      const x = i * w + (j % 2 ? w / 2 : 0), y = j * h, g = K.rnd(12100 + ((i + 8) % 4) * 4 + j % 4), e = 64;
      K.shape(c, g, hexa(x, y, 0.965), C1, 0); K.shape(c, g, hexa(x, y, 0.8), C2, 0); K.shape(c, g, hexa(x, y, 0.68), C0, 0);
      c.save(); c.translate(x, y); c.beginPath(); c.moveTo(-e, 0); c.quadraticCurveTo(0, -80, e, 0); c.quadraticCurveTo(0, 80, -e, 0); c.closePath(); c.fillStyle = C1; c.fill(); c.lineWidth = 7; c.strokeStyle = C2; c.stroke(); c.restore();
      K.blob(c, g, x, y, 25, 27, C2, 0); K.blob(c, g, x, y, 7, 8, '#f3c878', 0);
    }
    // les deux bords du chemin, contre les plinthes
    [0, 1].forEach(s => { const x = s ? S - 62 : 0; c.fillStyle = C2; c.fillRect(x, 0, 62, S); c.fillStyle = C1; c.fillRect(s ? x + 14 : x + 36, 0, 12, S); });
    teinter(c, 0.25, 0.45);
  }

  // le parquet ciré : des lames en chevrons, du miel et de la lumière ; pareil à l'endroit et à l'envers. 2 sur 2.
  function parquet(c, r) {
    const S = 1024, TONS = ['#cd8d46', '#b87436', '#dca45e', '#ab6a33', '#d39550', '#c27f3f'], w = S / 5, h = S / 12, a = 2 * h; c.fillStyle = '#c4843f'; c.fillRect(0, 0, S, S);
    for (let col = 0; col < 5; col++) for (let j = -3; j < 13; j++) {
      const x0 = col * w, d = col % 2 ? -1 : 1, y = j * h, n = (j + 12) % 12, g = K.rnd(12200 + col * 12 + n), t = TONS[[0, 3, 1, 4, 2, 5, 0, 1, 4, 3, 5, 2, 1, 0, 4][(n * 5 + col * 4) % 15]], y0 = y + (d > 0 ? 0 : a), y1 = y + (d > 0 ? a : 0);
      K.shape(c, g, [[x0, y0], [x0 + w, y1], [x0 + w, y1 + h], [x0, y0 + h]], t, 3.4);
      alpha(c, 0.32, () => [0.3, 0.66].forEach(q => { const u = q + 0.12 * (g() - 0.5); K.line(c, g, [[x0 + 14, lerp(y0, y1, 14 / w) + h * u], [x0 + w - 14, lerp(y0, y1, 1 - 14 / w) + h * u]], 2.4, '#7d4a26', 1.4); }));
    }
    [0, 1].forEach(s => { const x = s ? S - 50 : 0; c.fillStyle = '#8b5128'; c.fillRect(x, 0, 50, S); c.fillStyle = INK; c.fillRect(s ? x : x + 45, 0, 5, S); });
    teinter(c, 0.22, 0.4);
  }

  // le plafond : des caissons de plâtre, une boule de verre tous les 4. 2 sur 4 (256 points pour 1).
  function plafond(c, r) {
    const q = 256; c.fillStyle = '#efe2c3'; c.fillRect(0, 0, 512, 1024);
    [0, 1, 2, 3, 4].forEach(j => { const y = j * q - 106, g = K.rnd(12250 + j % 4); K.shape(c, g, carre(54, y, 404, 212), '#e3d3ae', 4); K.shape(c, g, carre(74, y + 20, 364, 172), '#eadbb8', 2.6); });
    c.fillStyle = '#d9c79f'; c.fillRect(0, 0, 26, 1024); c.fillRect(486, 0, 26, 1024); [26, 486].forEach(x => { c.fillStyle = INK; c.fillRect(x - 1.5, 0, 3, 1024); });
    P.halo(c, 256, 512, 230, '255,240,190', 0.85); K.blob(c, r, 256, 512, 66, 66, LAITON, 5); K.blob(c, r, 256, 512, 50, 50, '#fff6d8', 4);
    teinter(c, 0.2, 0.35);
  }

  // le mur nu : la corniche, le papier rayé, la boiserie, la plinthe
  function pan(c, r, w) {
    c.fillStyle = '#f0dfb6'; c.fillRect(0, 0, w, HM);
    for (let i = 0; i < w / 64; i++) { if (i % 2) { c.fillStyle = '#e4c98f'; c.fillRect(i * 64, 0, 64, HM); } }
    for (let i = 0; i <= w / 64; i++) { c.fillStyle = 'rgba(120,70,40,0.35)'; c.fillRect(i * 64 - 1.5, 0, 3, HM); }
    for (let i = 0; i < w / 128; i++) for (let j = 0; j < 8; j++) { const x = i * 128 + 32, y = 96 + j * 88 + (i % 2 ? 44 : 0), g = K.rnd(12300 + (i % 16) * 9 + j); if (y > 730) continue; alpha(c, 0.62, () => { K.line(c, g, arc(x, y - 5, 15, 9, 0.2, PI - 0.2, 7), 3.6, '#a8552f', 0.4); [-1, 0, 1].forEach(k => K.line(c, g, [[x + k * 8, y + 5], [x + k * 11, y + 13]], 3, '#a8552f', 0.3)); }); }
    // la corniche
    c.fillStyle = '#f7eed6'; c.fillRect(0, 0, w, 46); c.fillStyle = '#dcc99e'; c.fillRect(0, 26, w, 9); c.fillStyle = INK; c.fillRect(0, 44, w, 5);
    // la cimaise et les panneaux
    c.fillStyle = BOISERIE; c.fillRect(0, 768, w, HM - 768); c.fillStyle = '#fbf3dd'; c.fillRect(0, 768, w, 26); c.fillStyle = INK; c.fillRect(0, 764, w, 5); c.fillRect(0, 792, w, 3.4);
    for (let i = 0; i < w / 256; i++) { const x = i * 256 + 26; K.shape(c, K.rnd(12350 + i % 8), carre(x, 822, 204, 252), '#e6d7b2', 4); K.shape(c, K.rnd(12360 + i % 8), carre(x + 20, 842, 164, 212), BOISERIE, 2.8); }
    c.fillStyle = PLINTHE; c.fillRect(0, HM - 72, w, 72); c.fillStyle = '#7a4636'; c.fillRect(0, HM - 72, w, 12); c.fillStyle = INK; c.fillRect(0, HM - 76, w, 5);
  }

  // une porte de chambre, et toujours le même numéro ; une lumière rouge dessous. cx : son milieu. trou : quelqu'un a cassé un panneau, quelqu'un regarde.
  function porte(c, r, cx, col, trou) {
    const w = 440, x = cx - w / 2, y = 176, h = HM - y; K.shape(c, r, carre(x - 40, y - 42, w + 80, h + 42), '#f7eed6', 6); K.shape(c, r, carre(x - 22, y - 24, w + 44, h + 24), '#dcc99e', 3); c.fillStyle = INK; c.fillRect(x - 4, y - 4, w + 8, h + 4);
    K.shape(c, r, carre(x, y, w, h - 16), degrade(c, x, y, x + w, HM, col[0], col[1]), 5);
    [[x + 40, y + 46, 160, 330], [x + 240, y + 46, 160, 330], [x + 40, y + 590, 160, 330], [x + 240, y + 590, 160, 330]].forEach((q, i) => { K.shape(c, r, carre(...q), col[1], 4); K.shape(c, r, carre(q[0] + 18, q[1] + 18, q[2] - 36, q[3] - 36), col[2], 3); });
    // la plaque, la poignée, le judas
    K.shape(c, r, arrondi(cx - 86, y + 418, cx + 86, y + 512, 16), LAITON, 5); c.save(); c.font = '700 76px "Titre", "Cinzel", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = INK; c.fillText('145', cx, y + 468); c.restore();
    K.blob(c, r, x + w - 42, y + 552, 25, 25, INK, 0); K.blob(c, r, x + w - 42, y + 550, 20, 20, LAITON, 0); K.blob(c, r, x + w - 48, y + 544, 6, 6, '#fff2c4', 0);
    // la lumière rouge, sous la porte et sur le seuil
    c.fillStyle = '#ff5a36'; c.fillRect(x + 6, HM - 17, w - 12, 17); c.save(); c.beginPath(); c.rect(x, HM - 190, w, 190); c.clip(); P.halo(c, cx, HM - 4, 260, '255,84,48', 0.75, 0.55); c.restore();
    if (trou) {
      const T = lisse([[x + 36, y + 70], [x + 92, y + 44], [x + 128, y + 82], [x + 196, y + 58], [x + 206, y + 150], [x + 188, y + 214], [x + 214, y + 292], [x + 150, y + 330], [x + 108, y + 306], [x + 52, y + 344], [x + 58, y + 250], [x + 26, y + 196], [x + 52, y + 138]], 2); K.shape(c, r, T, '#120c18', 6);
      dedans(c, T, () => { P.halo(c, x + 122, y + 196, 130, '255,96,56', 0.5); P.oeil(c, r, x + 124, y + 196, 66, '#e0502f', 1, { lw: 6, dx: 0.12 }); }); [[[x + 36, y + 70], [x + 4, y + 40]], [[x + 206, y + 150], [x + 236, y + 132]], [[x + 52, y + 344], [x + 24, y + 384]], [[x + 150, y + 330], [x + 166, y + 372]]].forEach(q => K.line(c, r, q, 5, INK, 2));
    }
  }
  const PORTES = { verte: ['#6f9470', '#56795c', '#658a68'], brune: ['#9a5a3a', '#7b432d', '#8c5034'] };

  // une applique : deux tulipes de verre, et leur clarté sur le papier
  function applique(c, r, x, y) {
    P.halo(c, x, y - 40, 250, '255,238,176', 0.9, 1.1); K.shape(c, r, lisse([[x - 17, y - 8], [x + 17, y - 8], [x + 12, y + 44], [x, y + 62], [x - 12, y + 44]]), LAITON, 5);
    [-1, 1].forEach(s => { K.line(c, r, fil([[x, y + 30], [x + s * 26, y + 40], [x + s * 44, y + 18], [x + s * 44, y - 6]]), 13, INK, 0.5); K.line(c, r, fil([[x, y + 30], [x + s * 26, y + 40], [x + s * 44, y + 18], [x + s * 44, y - 6]]), 6, LAITON, 0.5); K.shape(c, r, lisse([[x + s * 44 - 19, y - 4], [x + s * 44 - 31, y - 60], [x + s * 44, y - 52], [x + s * 44 + 31, y - 60], [x + s * 44 + 19, y - 4]]), '#fff4cc', 5); });
  }

  // un petit cadre ; k : ce qu'on y voit (0 l'hôtel sous la neige, 1 un lapin en nœud papillon, 2 un labyrinthe)
  function tableau(c, r, x, y, w, h, k) {
    P.ombre(c, x + w / 2 + 8, y + h + 6, w * 0.6, 22, 0.3); K.shape(c, r, carre(x, y, w, h), LAITON, 6); K.shape(c, r, carre(x + 16, y + 16, w - 32, h - 32), k === 1 ? '#7fa08a' : '#8fb0c8', 4); const X = x + w / 2, Y = y + h / 2;
    dedans(c, carre(x + 18, y + 18, w - 36, h - 36), () => {
      if (k === 0) { K.shape(c, r, [[x, Y + 6], [X - 50, Y - 46], [X - 8, Y - 8], [X + 44, Y - 58], [x + w, Y], [x + w, y + h], [x, y + h]], '#dfe6e4', 4); K.shape(c, r, [[X - 58, Y + 44], [X - 58, Y + 6], [X - 30, Y - 14], [X, Y + 4], [X + 30, Y - 14], [X + 58, Y + 6], [X + 58, Y + 44]], '#b9543a', 4); for (let i = 0; i < 5; i++) { c.fillStyle = i === 3 ? '#ffd86b' : INK; c.fillRect(X - 46 + i * 20, Y + 16, 9, 13); } }
      else if (k === 1) { [-1, 1].forEach(s => K.shape(c, r, lisse([[X + s * 8, Y - 14], [X + s * 6, Y - 62], [X + s * 22, Y - 66], [X + s * 26, Y - 12]]), CREAM, 4)); K.blob(c, r, X, Y + 8, 34, 32, CREAM, 4); [-1, 1].forEach(s => K.blob(c, r, X + s * 13, Y + 2, 4, 6, INK, 0)); K.blob(c, r, X, Y + 14, 4, 3, RED, 0); K.shape(c, r, lisse([[X - 48, y + h], [X - 34, Y + 44], [X + 34, Y + 44], [X + 48, y + h]]), COBALT, 4); K.shape(c, r, [[X - 20, Y + 36], [X, Y + 46], [X + 20, Y + 36], [X + 20, Y + 58], [X, Y + 48], [X - 20, Y + 58]], RED, 3.4); }
      else { c.fillStyle = '#5f8a5a'; c.fillRect(x, y, w, h); for (let q = 0; q < 4; q++) { const d = 14 + q * 17, xx = x + 18 + d, yy = y + 18 + d, ww = w - 36 - 2 * d, hh = h - 36 - 2 * d; if (ww > 8 && hh > 8) K.line(c, r, q % 2 ? [[xx + ww * 0.6, yy], [xx + ww, yy], [xx + ww, yy + hh], [xx, yy + hh], [xx, yy], [xx + ww * 0.35, yy]] : [[xx, yy + hh * 0.35], [xx, yy], [xx + ww, yy], [xx + ww, yy + hh], [xx, yy + hh], [xx, yy + hh * 0.6]], 6, '#e9e2c4', 0.8); } }
    });
  }

  // les deux murs, 4 de long, vus de face. Le mur de gauche : la porte à 2, l'applique à 3,25 ; celui de droite : la porte à 3, l'applique à 1,75 (compté depuis le départ du couloir, donc de droite à gauche).
  function murGauche(c, r) { pan(c, r, 4 * U); tableau(c, r, 90, 330, 210, 250, 0); applique(c, r, 3.42 * U, 470); porte(c, r, 2.05 * U, PORTES.verte); teinter(c, 0.26, 0.42); }
  function murDroit(c, r) { pan(c, r, 4 * U); tableau(c, r, 4 * U - 330, 330, 240, 200, 2); applique(c, r, (4 - 1.72) * U, 470); porte(c, r, (4 - 3.02) * U, PORTES.brune); teinter(c, 0.26, 0.42); }

  // ================================================================== LE FOND DU COULOIR (2 sur 2,3)
  // le portrait du fondateur : un ange à un seul œil, en habit de soirée ; il regarde du côté g (-1 à gauche, 1 à droite)
  function portrait(c, r, g) {
    pan(c, r, 2 * U); const x0 = 212, y0 = 86, w = 600, h = 700, X = 512; P.halo(c, X, y0 + 20, 430, '255,238,176', 0.7, 0.8);
    c.save(); c.globalAlpha = 0.35; c.fillStyle = '#3a2016'; c.fillRect(x0 + 14, y0 + 22, w, h); c.restore();
    // le cadre doré, ses coins, ses perles
    K.shape(c, r, carre(x0, y0, w, h), degrade(c, x0, y0, x0 + w, y0 + h, '#f0c55a', '#c98d2c', '#e7b548'), 7); K.shape(c, r, carre(x0 + 30, y0 + 30, w - 60, h - 60), '#a8702a', 5); K.shape(c, r, carre(x0 + 46, y0 + 46, w - 92, h - 92), LAITON, 4);
    [[x0, y0], [x0 + w, y0], [x0, y0 + h], [x0 + w, y0 + h]].forEach(q => { K.blob(c, r, q[0], q[1], 40, 40, '#f0c55a', 6); K.blob(c, r, q[0], q[1], 22, 22, RED, 4); }); for (let i = 1; i < 9; i++) [y0 + 15, y0 + h - 15].forEach(y => K.blob(c, r, x0 + w * i / 9, y, 7, 7, '#fbe6a8', 2.6)); for (let i = 1; i < 10; i++) [x0 + 15, x0 + w - 15].forEach(x => K.blob(c, r, x, y0 + h * i / 10, 7, 7, '#fbe6a8', 2.6));
    const x1 = x0 + 62, y1 = y0 + 62, W2 = w - 124, H2 = h - 124, T = carre(x1, y1, W2, H2); K.shape(c, r, T, degrade(c, 0, y1, 0, y1 + H2, '#7c2f2c', '#4a1c22'), 5);
    dedans(c, T, () => {
      // l'auréole et ses rayons, les ailes repliées, l'habit, le nœud, le visage : un seul œil
      for (let i = 0; i < 18; i++) { const a = i / 18 * TAU, p = pol(X, 380, 172, a), q = pol(X, 380, i % 2 ? 232 : 262, a), t = 0.05; K.shape(c, r, [pol(X, 380, 172, a - t), q, pol(X, 380, 172, a + t)], '#f0c55a', 3); } K.blob(c, r, X, 380, 172, 172, '#f0c55a', 5); K.blob(c, r, X, 380, 150, 150, '#dba23a', 3);
      [-1, 1].forEach(s => { for (let k = 4; k >= 0; k--) K.shape(c, r, lisse([[X + s * (92 + k * 18), 600 + k * 14], [X + s * (150 + k * 24), 500 + k * 34], [X + s * (220 + k * 12), 560 + k * 44], [X + s * (196 + k * 14), 720 + k * 24], [X + s * 110, 760]]), k % 2 ? '#e7ddc4' : '#fbf3dd', 4.6); });
      K.shape(c, r, lisse([[X - 190, y1 + H2 + 40], [X - 168, 640], [X - 92, 578], [X + 92, 578], [X + 168, 640], [X + 190, y1 + H2 + 40]]), '#23314f', 6); K.shape(c, r, [[X - 58, 572], [X, 720], [X + 58, 572]], '#fbf3dd', 5); [-1, 1].forEach(s => K.shape(c, r, [[X + s * 58, 566], [X + s * 104, 594], [X + s * 60, 660], [X + s * 6, 726]], '#314468', 4.6));
      [-1, 1].forEach(s => K.shape(c, r, [[X, 604], [X + s * 66, 566], [X + s * 70, 640]], RED, 5)); K.blob(c, r, X, 604, 18, 20, RED, 4.6);
      // sa tête est un œil : l'iris roule du côté où il regarde ; une paupière, trois cils, une moustache
      const R = 138, Y = 398, B = rond(X, Y, R, R, 44); K.shape(c, r, B, degrade(c, X - R, 0, X + R, 0, '#fffaf0', '#fffaf0', '#e9dcc0'), 7); dedans(c, B, () => { const x = X + g * 58; K.blob(c, r, x, Y + 4, 66 - 6, 68, COBALT, 6); for (let k = 0; k < 14; k++) K.line(c, r, [pol(x, Y + 4, 34, k / 14 * TAU), pol(x, Y + 4, 54, k / 14 * TAU)], 3.4, '#7d9cd8', 0.3); K.blob(c, r, x + g * 6, Y + 4, 31, 35, INK, 0); K.blob(c, r, x + g * 6 - 12, Y - 12, 10, 11, '#fff', 0); K.shape(c, r, [[X - R - 10, Y - R - 10], [X + R + 10, Y - R - 10], [X + R + 10, Y - 62], [X + 60, Y - 84], [X, Y - 90], [X - 60, Y - 84], [X - R - 10, Y - 62]], '#dba23a', 6); });
      [-1, 0, 1].forEach(k => K.line(c, r, [[X + k * 74, Y - 84 + Math.abs(k) * 7], [X + k * 88, Y - 58 + Math.abs(k) * 5]], 6, INK, 0.4)); [-1, 1].forEach(s => K.shape(c, r, lisse([[X, Y + 88], [X + s * 34, Y + 78], [X + s * 74, Y + 96], [X + s * 108, Y + 74], [X + s * 92, Y + 112], [X + s * 44, Y + 116], [X, Y + 102]]), INK, 0));
      alpha(c, 0.16, () => { c.fillStyle = '#fff'; chemin(c, [[x1, y1], [x1 + 150, y1], [x1 + 20, y1 + H2], [x1, y1 + H2]]); c.fill(); });
    });
    // la petite lampe du tableau, une console et un vase de plumes
    K.line(c, r, [[X, y0 + 4], [X, y0 - 24]], 9, INK, 0.3); K.shape(c, r, arrondi(X - 130, y0 - 40, X + 130, y0 - 14, 12), LAITON, 5); teinter(c, 0.26, 0.42);
  }

  // la sortie : deux battants vitrés, la nuit et la neige derrière, un panneau vert avec une bête qui court
  function sortie(c, r) {
    pan(c, r, 2 * U); const x0 = 112, y0 = 214, w = 800; K.shape(c, r, carre(x0 - 44, y0 - 46, w + 88, HM - y0 + 60), '#f7eed6', 7); K.shape(c, r, carre(x0 - 20, y0 - 22, w + 40, HM - y0 + 40), '#dcc99e', 4);
    [0, 1].forEach(k => {
      const x = x0 + k * w / 2; K.shape(c, r, carre(x, y0, w / 2, HM - y0 - 6), RED, 7); const g = carre(x + 52, y0 + 56, w / 2 - 104, 560); K.shape(c, r, g, degrade(c, 0, y0, 0, y0 + 620, '#1d2c55', '#41609c', '#dfe7ee'), 6);
      dedans(c, g, () => { K.shape(c, r, lisse([[x, y0 + 700], [x, y0 + 520], [x + 130, y0 + 486], [x + 260, y0 + 530], [x + 400, y0 + 500], [x + 400, y0 + 700]]), '#f4f3ec', 5); for (let i = 0; i < 46; i++) K.blob(c, r, x + 52 + r() * 300, y0 + 60 + r() * 520, 4 + 5 * r(), 4 + 5 * r(), '#fdfbf2', 0); });
      K.line(c, r, [[x + w / 4, y0 + 58], [x + w / 4, y0 + 614]], 9, INK, 0.4); K.line(c, r, [[x + 54, y0 + 330], [x + w / 2 - 54, y0 + 330]], 9, INK, 0.4);
      K.shape(c, r, carre(x + 52, y0 + 706, w / 2 - 104, 170), '#a8352a', 5); const b = k ? x + 26 : x + w / 2 - 26; K.line(c, r, [[b, y0 + 560], [b, y0 + 760]], 24, INK, 0.3); K.line(c, r, [[b, y0 + 562], [b, y0 + 758]], 13, LAITON, 0.3);
    });
    P.halo(c, 512, 108, 330, '120,235,150', 0.75, 0.7); K.shape(c, r, arrondi(322, 40, 702, 156, 14), '#2c8a55', 7);
    // la bête qui court vers la porte : tout en blanc, avec une queue
    at(c, 420, 98, 1, () => { const B = '#f6f3e4'; K.blob(c, r, 26, -28, 13, 13, B, 0); K.shape(c, r, [[16, -36], [12, -50], [25, -41]], B, 0); K.line(c, r, [[16, -14], [-6, 10]], 20, B, 0.4); K.line(c, r, fil([[14, -12], [36, -2], [50, -14]]), 9, B, 0.3); K.line(c, r, fil([[10, -10], [-14, -14], [-24, 4]]), 9, B, 0.3); K.line(c, r, fil([[-6, 10], [16, 22], [12, 44]]), 10, B, 0.3); K.line(c, r, fil([[-6, 10], [-22, 28], [-46, 26]]), 10, B, 0.3); K.line(c, r, fil([[-10, 8], [-40, 0], [-52, -20], [-70, -16]]), 6, B, 0.4); });
    K.shape(c, r, [[540, 84], [606, 84], [606, 62], [652, 98], [606, 134], [606, 112], [540, 112]], '#f6f3e4', 0); teinter(c, 0.24, 0.4);
  }

  // le panneau pendu au plafond, au bout du couloir (660 sur 388, soit 1,5 sur 0,88) : la même bête, et une grosse flèche ; dessiné tourné à droite, l'écran le retourne
  function fleche(c, r) {
    P.halo(c, 330, 236, 320, '120,235,150', 0.8, 0.62); [120, 540].forEach(x => { K.line(c, r, [[x, -10], [x, 110]], 17, INK, 0.3); K.line(c, r, [[x, -10], [x, 110]], 8, LAITON, 0.3); });
    K.shape(c, r, arrondi(26, 104, 634, 372, 26), '#2c8a55', 11); K.shape(c, r, arrondi(48, 126, 612, 350, 16), '#37a267', 0); const B = '#fbf8e8';
    at(c, 176, 236, 1.72, () => { K.blob(c, r, 26, -28, 13, 13, B, 0); K.shape(c, r, [[16, -36], [12, -50], [25, -41]], B, 0); K.line(c, r, [[16, -14], [-6, 10]], 20, B, 0.4); K.line(c, r, fil([[14, -12], [36, -2], [50, -14]]), 9, B, 0.3); K.line(c, r, fil([[10, -10], [-14, -14], [-24, 4]]), 9, B, 0.3); K.line(c, r, fil([[-6, 10], [16, 22], [12, 44]]), 10, B, 0.3); K.line(c, r, fil([[-6, 10], [-22, 28], [-46, 26]]), 10, B, 0.3); K.line(c, r, fil([[-10, 8], [-40, 0], [-52, -20], [-66, -16]]), 6, B, 0.4); });
    K.shape(c, r, [[306, 198], [448, 198], [448, 138], [594, 238], [448, 338], [448, 278], [306, 278]], B, 8); grain(c);
  }

  // l'ascenseur : la cage (0), fermé (1 : le même, les deux portes par-dessus) ; les portes s'ouvrent en glissant, l'écran les pose à part
  const CAGE = { x: 192, y: 250, w: 640, h: HM - 250 };
  function ascenseur(c, r) {
    pan(c, r, 2 * U); const { x, y, w, h } = CAGE; K.shape(c, r, carre(x - 74, y - 150, w + 148, h + 160), degrade(c, 0, y, 0, HM, '#a8352a', '#7c2622'), 7); K.shape(c, r, carre(x - 50, y - 126, w + 100, h + 140), '#c9452f', 4); K.shape(c, r, carre(x - 20, y - 22, w + 40, h + 40), LAITON, 6);
    // le cadran : une demi-roue, trois étages, l'aiguille tout en bas
    const X = 512, Y = y - 30; K.shape(c, r, arc(X, Y, 150, 104, PI, TAU, 26), '#f6ecd0', 6); [1, 2, 3].forEach((n, i) => { const p = [X + Math.cos(PI + PI * (0.18 + 0.32 * i)) * 112, Y + Math.sin(PI + PI * (0.18 + 0.32 * i)) * 74]; c.save(); c.font = '700 40px "Titre", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = INK; c.fillText('' + n, p[0], p[1]); c.restore(); }); K.line(c, r, [[X, Y - 4], [X - 82, Y - 28]], 9, RED, 0.3); K.blob(c, r, X, Y - 6, 13, 13, INK, 0);
    c.fillStyle = INK; c.fillRect(x - 5, y - 5, w + 10, h + 5); c.fillStyle = degrade(c, x, 0, x + w, 0, '#241418', '#43211f', '#241418'); c.fillRect(x, y, w, h); alpha(c, 0.8, () => { for (let i = 0; i < 5; i++) K.line(c, r, [[x + 60 + i * 130, y + 6], [x + 90 + i * 115, y + h]], 5, '#160c10', 1); }); K.blob(c, r, X, y + 40, 92, 17, '#ffe9a8', 4); P.halo(c, X, y + 40, 330, '255,226,150', 0.5);
    // le bouton d'appel, sous une petite plaque
    K.shape(c, r, arrondi(880, 640, 944, 760, 12), LAITON, 5); K.blob(c, r, 912, 676, 17, 17, '#ff6a45', 4); K.blob(c, r, 912, 724, 17, 17, '#f6ecd0', 4); teinter(c, 0.24, 0.4);
  }
  // une porte de l'ascenseur (s : -1 la gauche, 1 la droite), laquée, avec un œil doré coupé en deux par la fente
  function battant(c, r, s) {
    const w = 320, h = CAGE.h, m = s < 0 ? w : 0; K.shape(c, r, carre(0, 0, w, h), degrade(c, 0, 0, w, 0, s < 0 ? '#b98a3a' : '#e8bb55', s < 0 ? '#e8bb55' : '#b98a3a'), 7); K.shape(c, r, carre(26, 30, w - 52, h - 66), '#a8352a', 5);
    dedans(c, carre(0, 0, w, h), () => {
      for (let i = 0; i < 9; i++) { const a = -PI / 2 + (i - 4) * 0.36; K.shape(c, r, [pol(m, 420, 176, a - 0.05), pol(m, 420, 300, a), pol(m, 420, 176, a + 0.05)], '#e8bb55', 3.4); const b = PI / 2 + (i - 4) * 0.36; K.shape(c, r, [pol(m, 420, 176, b - 0.05), pol(m, 420, 300, b), pol(m, 420, 176, b + 0.05)], '#e8bb55', 3.4); }
      c.save(); c.beginPath(); c.moveTo(m - 190, 420); c.quadraticCurveTo(m, 220, m + 190, 420); c.quadraticCurveTo(m, 620, m - 190, 420); c.closePath(); c.fillStyle = '#f0c55a'; c.fill(); c.lineWidth = 7; c.strokeStyle = INK; c.stroke(); c.restore(); K.blob(c, r, m, 420, 82, 86, '#a8352a', 6); K.blob(c, r, m, 420, 38, 42, INK, 0);
    });
    K.line(c, r, [[m, 0], [m, h]], 9, INK, 0.3); P.matiere(c, { atop: true, pigment: 0.3, grain: 0.45 });
  }

  // ================================================================== CE QU'ON CROISE
  // le chariot à linge : un sac bleu, des serviettes, un plumeau, et quelqu'un dedans
  function chariot(c, r) {   // 560 sur 730
    c.translate(8, 88);
    P.ombre(c, 270, 612, 230, 24, 0.5); [[92, 588], [448, 588], [150, 566], [392, 566]].forEach((q, i) => { K.blob(c, r, q[0], q[1], i < 2 ? 30 : 24, i < 2 ? 30 : 24, INK, 0); K.blob(c, r, q[0], q[1], i < 2 ? 14 : 10, i < 2 ? 14 : 10, '#cfc4ac', 0); });
    const barre = (p, l) => { K.line(c, r, p, l + 9, INK, 0.5); K.line(c, r, p, l, LAITON, 0.5); }; barre([[78, 560], [462, 560]], 13); barre([[70, 556], [70, 150]], 13); barre([[470, 556], [470, 150]], 13);
    // les serviettes et ce qui dépasse
    K.line(c, r, fil([[396, 190], [430, 96], [448, 30]]), 15, INK, 0.4); K.line(c, r, fil([[396, 190], [430, 96], [448, 30]]), 7, '#a5633a', 0.4); for (let k = 0; k < 9; k++) { const a = -PI / 2 + 0.25 + (k - 4) * 0.42; K.shape(c, r, lisse([[448, 40], pol(448, 40, 62, a - 0.2), pol(448, 40, 84, a), pol(448, 40, 62, a + 0.2)]), k % 2 ? OCRE : '#f0c55a', 4.4); }
    K.shape(c, r, lisse([[92, 214], [100, 120], [168, 92], [230, 108], [246, 214]]), '#fbf3dd', 6); [[104, 182, 238], [108, 150, 236]].forEach(q => K.line(c, r, fil([[q[0], q[1]], [170, q[1] - 12], [q[2], q[1] + 2]]), 4.6, '#c9b88f', 1)); K.shape(c, r, lisse([[222, 220], [230, 76], [300, 54], [366, 80], [376, 220]]), '#f3e3c4', 6); [[232, 184, 372], [234, 148, 370], [238, 112, 366]].forEach(q => K.line(c, r, fil([[q[0], q[1]], [300, q[1] - 13], [q[2], q[1]]]), 4.6, '#c9a86f', 1));
    // le vaporisateur
    K.shape(c, r, lisse([[120, 116], [116, 62], [160, 62], [156, 116]]), SAUGE, 5); K.shape(c, r, [[126, 62], [126, 40], [104, 40], [104, 26], [158, 26], [158, 62]], RED, 5);
    // le sac, ses plis, l'œil de l'hôtel, et deux vrais yeux dans la fente
    K.shape(c, r, lisse([[60, 196], [270, 214], [480, 196], [470, 420], [436, 548], [270, 566], [104, 548], [70, 420]], 4), degrade(c, 60, 0, 480, 0, '#3f68b8', COBALT, '#24407c'), 7); K.shape(c, r, lisse([[52, 176], [270, 196], [488, 176], [490, 216], [270, 238], [50, 216]], 4), '#fbf3dd', 6); [[128, 250, 140, 536], [214, 262, 218, 552], [330, 262, 324, 552], [416, 250, 402, 536]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 4.4, '#1f3568', 1.4));
    P.oeil(c, r, 270, 392, 82, '#c9452f', 1, { lw: 7 }); [-1, 0, 1].forEach(k => K.line(c, r, [[270 + k * 52, 344 - (k ? 0 : 12)], [270 + k * 70, 314 - (k ? 0 : 14)]], 7, INK, 0.4)); grain(c);
  }

  // le plateau du room-service : la cloche est soulevée, et ça regarde
  function plateau(c, r) {
    P.ombre(c, 210, 262, 200, 20, 0.5); K.blob(c, r, 210, 246, 196, 32, '#8d99a8', 6); K.blob(c, r, 210, 238, 184, 25, '#c7d2da', 4); K.blob(c, r, 196, 226, 116, 17, '#5d2a22', 4);
    [-1, 1].forEach(s => P.oeil(c, r, 196 + s * 36, 210, 23, '#e0502f', 1, { lw: 4.6 })); c.save(); c.translate(196, 206); c.rotate(-0.12); K.shape(c, r, arc(0, -4, 124, 128, PI, TAU, 22).concat([[132, 2], [-132, 2]]), degrade(c, -120, 0, 120, 0, '#eef3f4', '#b3c0cc', '#7d8b9c'), 6.4); K.line(c, r, arc(0, -4, 98, 102, PI * 1.12, PI * 1.42, 9), 8, '#ffffff', 0.5); K.line(c, r, [[-126, -8], [128, -8]], 5, INK, 0.5); K.blob(c, r, 0, -140, 17, 17, LAITON, 5.4); c.restore();
    // un verre, une serviette pliée, la note
    K.shape(c, r, lisse([[336, 196], [340, 140], [390, 140], [394, 196], [366, 212]]), '#dfeaf0', 5); K.shape(c, r, lisse([[342, 176], [388, 176], [390, 196], [366, 208], [340, 196]]), '#c9452f', 0); K.line(c, r, [[365, 212], [365, 236]], 6, INK, 0.2); K.shape(c, r, [[40, 238], [76, 196], [112, 240]], '#fbf3dd', 5); grain(c);
  }

  // Salem, le chat du bazar (minijeux9.js) : très long, il dort d'une plinthe à l'autre
  const NOIR = '#14111c', JOUR = '#f3ca55';
  const oreilles = (c, r, x, y, k) => [-1, 1].forEach(s => { K.shape(c, r, [[x + s * 13 * k, y - 26 * k], [x + s * 39 * k, y - 60 * k], [x + s * 38 * k, y - 8 * k]], NOIR, 5); K.shape(c, r, [[x + s * 20 * k, y - 26 * k], [x + s * 35 * k, y - 46 * k], [x + s * 33 * k, y - 14 * k]], RED, 0); });
  const museau = (c, r, x, y, k) => { K.shape(c, r, [[x - 6 * k, y + 9 * k], [x + 6 * k, y + 9 * k], [x, y + 16 * k]], RED, 0); [-1, 1].forEach(s => [[4, 1], [12, 9]].forEach(q => K.line(c, r, [[x + s * 17 * k, y + (10 + q[0] * 0.3) * k], [x + s * 47 * k, y + (q[0] + q[1] * 0.6) * k]], 2.6 * k, '#efe6cc', 0.3))); };
  const cravate = (c, r, x, y, k, a) => at(c, x, y, k, () => { K.shape(c, r, [[-7, 0], [7, 0], [5, 10], [-5, 10]], '#e2553f', 3); K.shape(c, r, [[-5, 10], [5, 10], [10, 40], [0, 52], [-10, 40]], '#e2553f', 3); }, a || 0);
  function salemLong(c, r) {   // 1400 sur 330 : la largeur du couloir
    P.ombre(c, 700, 306, 690, 22, 0.55); const p = (x, y) => K.line(c, r, fil([[x, y - 30], [x - 22, y], [x - 72, y + 6]]), 40, NOIR, 0.6);
    K.line(c, r, fil([[1240, 250], [1330, 236], [1376, 170], [1340, 112], [1288, 128]]), 52, INK, 0.5); K.line(c, r, fil([[1240, 250], [1330, 236], [1376, 170], [1340, 112], [1288, 128]]), 42, NOIR, 0.5); [330, 1120].forEach(x => { p(x, 288); p(x + 96, 288); });
    // le corps : une saucisse, une bosse où il respire, trois rayures de lumière
    K.shape(c, r, lisse([[190, 236], [250, 168], [420, 150], [620, 160], [820, 142], [1040, 134], [1210, 158], [1282, 226], [1240, 292], [1000, 304], [700, 300], [400, 304], [230, 298]]), NOIR, 7); [[420, 172, 640, 178], [760, 164, 980, 154], [1060, 154, 1180, 176]].forEach(q => K.line(c, r, fil([[q[0], q[1]], [(q[0] + q[2]) / 2, Math.min(q[1], q[3]) - 8], [q[2], q[3]]]), 7, '#3a3350', 0.8));
    // la tête posée sur les pattes, la cravate de travers, un œil qui dort
    cravate(c, r, 268, 250, 1.9, 1.25); const k = 2.35, x = 170, y = 196; oreilles(c, r, x, y, k); K.shape(c, r, lisse([[x - 38 * k, y - 10 * k], [x - 22 * k, y - 28 * k], [x + 22 * k, y - 28 * k], [x + 38 * k, y - 10 * k], [x + 32 * k, y + 16 * k], [x, y + 30 * k], [x - 32 * k, y + 16 * k]]), NOIR, 6);
    [-1, 1].forEach(s => K.line(c, r, arc(x + s * 16 * k, y - 6 * k, 11 * k, 8 * k, 0.2, PI - 0.2, 8), 5.4 * k, JOUR, 0.3)); museau(c, r, x, y, k); K.blob(c, r, x + 52, y + 44, 26, 24, 'rgba(190,222,238,0.75)', 4); K.blob(c, r, x + 44, y + 36, 7, 6, '#ffffff', 0); grain(c);
  }
  function salemSaut(c, r) {   // réveillé en sursaut : à la verticale, tout gonflé
    const patte = p => { K.line(c, r, fil(p), 40, INK, 0.5); K.line(c, r, fil(p), 30, NOIR, 0.5); }, pic = []; for (let i = 0; i <= 26; i++) { const t = i / 26, a = PI + t * PI, q = i % 2 ? 1.16 : 1; pic.push([330 + Math.cos(a) * 190 * q, 250 + Math.sin(a) * 118 * q]); }
    patte([[190, 270], [120, 330], [58, 330]]); patte([[230, 290], [190, 370], [136, 398]]); patte([[430, 290], [470, 370], [530, 398]]); patte([[470, 260], [550, 310], [612, 300]]); const q = [[150, 230], [70, 190], [48, 110], [80, 40]]; K.line(c, r, fil(q), 74, INK, 5); K.line(c, r, fil(q), 62, NOIR, 6);
    K.shape(c, r, pic.concat([[500, 320], [420, 340], [240, 340], [160, 316]]), NOIR, 6); cravate(c, r, 452, 236, 1.8, -0.9); const k = 2, x = 486, y = 176; oreilles(c, r, x, y, k); K.shape(c, r, lisse([[x - 38 * k, y - 10 * k], [x - 22 * k, y - 28 * k], [x + 22 * k, y - 28 * k], [x + 38 * k, y - 10 * k], [x + 32 * k, y + 16 * k], [x, y + 30 * k], [x - 32 * k, y + 16 * k]]), NOIR, 6);
    [-1, 1].forEach(s => { K.blob(c, r, x + s * 16 * k, y - 4 * k, 13 * k, 14 * k, JOUR, 0); K.blob(c, r, x + s * 16 * k, y - 4 * k, 3.4 * k, 4.4 * k, INK, 0); }); museau(c, r, x, y, k); K.shape(c, r, lisse([[x - 24, y + 34], [x + 24, y + 34], [x + 18, y + 64], [x - 18, y + 64]]), '#b9352c', 4); [[600, 120, 640, 96], [610, 170, 660, 172], [388, 60, 366, 22]].forEach(z => K.line(c, r, [[z[0], z[1]], [z[2], z[3]]], 9, INK, 0.5)); grain(c);
  }

  // ================================================================== LES JUMELLES : les filles du fondateur, un œil pour tête, un nœud, un bavoir, une cuillère
  function cuillere(c, r, x, y, k, a) { at(c, x, y, k, () => { K.line(c, r, [[0, 0], [0, -92]], 15, INK, 0.3); K.line(c, r, [[0, 0], [0, -92]], 7, '#cfd8dc', 0.3); K.blob(c, r, 0, -122, 25, 34, '#cfd8dc', 5); K.blob(c, r, -7, -130, 7, 13, '#ffffff', 0); }, a); }
  function tomate(c, r, x, y, k) { K.blob(c, r, x, y, 27 * k, 24 * k, RED, 4); [-1, 0, 1].forEach(q => K.shape(c, r, [[x - 6 * k, y - 18 * k], [x + q * 20 * k, y - 27 * k - (q ? 0 : 10 * k)], [x + 6 * k, y - 18 * k]], '#5f8a4e', 3)); }
  // la tête : g, où elle regarde ; clin : 0 ouvert, 1 fermé
  function teteJumelle(c, r, x, y, R, o) {
    const g = o.g || 0, h = o.h || 0; K.line(c, r, ferme(rond(x, y - R - 58, 66, 17, 26)), 15, INK, 0.4); K.line(c, r, ferme(rond(x, y - R - 58, 66, 17, 26)), 7, '#f0c55a', 0.4);
    const B = rond(x, y, R, R, 40); K.shape(c, r, B, degrade(c, x - R, 0, x + R, 0, '#fffaf0', '#fffaf0', '#e6d8bb'), 7); dedans(c, B, () => { const X = x + g * R * 0.4, Y = y + 4 + h * R * 0.3; K.blob(c, r, X, Y, R * 0.46, R * 0.5, '#8fb0d8', 5.4); K.blob(c, r, X, Y, R * 0.24, R * 0.28, INK, 0); K.blob(c, r, X - R * 0.1, Y - R * 0.14, R * 0.08, R * 0.09, '#ffffff', 0); const p = lerp(y - R * 0.55, y + R * 0.5, o.clin || 0); K.shape(c, r, [[x - R - 9, y - R - 9], [x + R + 9, y - R - 9], [x + R + 9, p - 9], [x + R * 0.4, p + 3], [x, p + 7], [x - R * 0.4, p + 3], [x - R - 9, p - 9]], '#f3d9b0', 6); });
    const p = lerp(y - R * 0.55, y + R * 0.5, o.clin || 0); [-1, 0, 1].forEach(k => K.line(c, r, [[x + k * R * 0.52, p + 2 - Math.abs(k) * 4], [x + k * R * 0.66, p + 21 - Math.abs(k) * 7]], 6, INK, 0.3));
    [-1, 1].forEach(s => K.shape(c, r, lisse([[x + R * 0.42 * 0, y - R + 4], [x + s * 30, y - R - 28], [x + s * 74, y - R - 34], [x + s * 78, y - R + 16], [x + s * 32, y - R + 18]]), RED, 5)); K.blob(c, r, x, y - R - 2, 16, 15, '#a8352a', 5);
  }
  // une jumelle debout, de face ; (x, y) : entre ses pieds ; s : de quel côté elle tient sa cuillère
  function jumelle(c, r, x, y, s, o) {
    o = o || {}; [-1, 1].forEach(q => { K.shape(c, r, lisse([[x + q * 62, y - 392], [x + q * 150, y - 446], [x + q * 176, y - 380], [x + q * 150, y - 318], [x + q * 66, y - 326]]), '#fbf3dd', 5); [0, 1].forEach(k => K.line(c, r, [[x + q * (88 + k * 6), y - 350 - k * 26], [x + q * (150 - k * 4), y - 346 - k * 34]], 4, '#cbb98f', 0.6)); });
    [-1, 1].forEach(q => { K.line(c, r, [[x + q * 34, y - 150], [x + q * 34, y - 24]], 34, INK, 0.3); K.line(c, r, [[x + q * 34, y - 150], [x + q * 34, y - 24]], 24, '#fbf3dd', 0.3); K.shape(c, r, lisse([[x + q * 12, y - 34], [x + q * 60, y - 34], [x + q * 78, y - 4], [x + q * 14, y - 2]]), INK, 0); });
    // le bras qui donne la main à l'autre, la robe, sa ceinture, le bavoir et sa tomate
    K.line(c, r, fil([[x - s * 58, y - 372], [x - s * 104, y - 300], [x - s * 116, y - 232]]), 35, INK, 0.4); K.line(c, r, fil([[x - s * 58, y - 372], [x - s * 104, y - 300], [x - s * 116, y - 232]]), 25, '#f3d9b0', 0.4);
    K.shape(c, r, lisse([[x - 58, y - 408], [x + 58, y - 408], [x + 74, y - 300], [x + 132, y - 128], [x, y - 108], [x - 132, y - 128], [x - 74, y - 300]], 4), degrade(c, x - 130, 0, x + 130, 0, '#a9c4e4', '#8fb0d8', '#7698c6'), 7); [-1, 0, 1].forEach(q => K.line(c, r, [[x + q * 34, y - 272], [x + q * 72, y - 122]], 4.4, '#4d6f9f', 1)); K.shape(c, r, lisse([[x - 76, y - 306], [x + 76, y - 306], [x + 80, y - 272], [x - 80, y - 272]], 3), '#e79aa0', 5);
    [-1, 1].forEach(q => K.blob(c, r, x + q * 66, y - 380, 34, 31, '#a9c4e4', 5.4)); K.shape(c, r, lisse([[x - 58, y - 420], [x + 58, y - 420], [x + 62, y - 318], [x, y - 296], [x - 62, y - 318]], 4), '#fffaf0', 5.4); tomate(c, r, x, y - 356, 1);
    const main = [x + s * 126, y - 330 - 70 * (o.leve || 0)]; K.line(c, r, fil([[x + s * 70, y - 374], [x + s * 116, y - 340], main]), 35, INK, 0.4); K.line(c, r, fil([[x + s * 70, y - 374], [x + s * 116, y - 340], main]), 25, '#f3d9b0', 0.4); cuillere(c, r, main[0], main[1] + 16, 1.05, s * (0.16 + 0.2 * (o.leve || 0))); K.blob(c, r, main[0], main[1], 20, 19, '#f3d9b0', 5);
    at(c, x, y - 418, 1, () => teteJumelle(c, r, 0, -100, 102, o), (o.penche || 0) * s);
  }
  // les deux, main dans la main (660 sur 800) ; k : 0 droites, 1 la tête penchée, la cuillère levée
  function jumelles(c, r, k) {
    P.ombre(c, 330, 776, 300, 24, 0.55); [-1, 1].forEach(s => jumelle(c, K.rnd(12030), 330 + s * 132, 772, s, k ? { penche: 0.13, leve: 0.8, g: -s * 0.25 } : {})); K.blob(c, r, 330, 540, 27, 24, '#f3d9b0', 6); K.line(c, r, [[330, 522], [330, 558]], 4.6, INK, 0.4); grain(c);
  }

  // le dîner (1240 sur 920) : la nappe d'un mur à l'autre, la soupière, cinq bols, et elles derrière ; k : la cuillère en bas ou en l'air
  function diner(c, r, k) {
    const X = 620, Y = 620; P.ombre(c, X, 890, 610, 24, 0.55); [-1, 1].forEach(s => { c.save(); c.beginPath(); c.rect(0, 0, 1240, Y + 40); c.clip(); at(c, X + s * 318, 0, 1.36, () => jumelle(c, K.rnd(12034), 0, 716, s, k ? { penche: 0.1, leve: 1.1, g: -s * 0.3, h: 0.2 } : { penche: -0.06, leve: 0.35, g: -s * 0.1 })); c.restore(); });
    // le dessus, la nappe et ses plis, une guirlande d'yeux fermés
    K.shape(c, r, [[74, Y], [1166, Y], [1216, Y + 58], [24, Y + 58]], '#fffaf0', 7); K.shape(c, r, lisse([[24, Y + 56], [330, Y + 62], [X, Y + 58], [910, Y + 62], [1216, Y + 56], [1226, 852], [1130, 874], [1030, 850], [930, 876], [820, 852], [710, 878], [600, 852], [490, 876], [380, 850], [270, 876], [160, 852], [60, 874], [14, 848]], 4), degrade(c, 0, Y, 0, 880, '#fbf3dd', '#e6d8b4'), 7);
    [90, 236, 402, 560, 700, 850, 1000, 1150].forEach((x, i) => K.line(c, r, fil([[x, Y + 74], [x + (i % 2 ? 9 : -9), Y + 150], [x + (i % 2 ? -6 : 8), 852]]), 5, '#c9b88f', 1.2)); for (let i = 0; i < 9; i++) { const x = 110 + i * 128, y = Y + 118; K.line(c, r, arc(x, y, 27, 17, 0.2, PI - 0.2, 8), 7, RED, 0.5); [-1, 0, 1].forEach(q => K.line(c, r, [[x + q * 15, y + 18], [x + q * 20, y + 31]], 5.4, RED, 0.3)); }
    const bol = (x, y, s) => { K.shape(c, r, arc(x, y, 62 * s, 46 * s, 0, PI, 14), '#8fb0d8', 6); K.blob(c, r, x, y, 62 * s, 15 * s, '#fffaf0', 5); K.blob(c, r, x, y, 49 * s, 10 * s, '#d8402a', 0); }; [150, 356, 884, 1090].forEach(x => bol(x, Y + 8, 1)); bol(X, Y + 34, 0.94);
    // la soupière, sa louche, sa vapeur ; deux bougies
    K.shape(c, r, lisse([[X - 150, Y - 96], [X + 150, Y - 96], [X + 128, Y - 6], [X + 70, Y + 22], [X - 70, Y + 22], [X - 128, Y - 6]], 4), degrade(c, X - 150, 0, X + 150, 0, '#fffaf0', '#f3e3c4', '#d6c197'), 7); K.blob(c, r, X, Y - 98, 152, 30, '#fffaf0', 6); K.blob(c, r, X, Y - 98, 130, 21, '#d8402a', 4); [-1, 1].forEach(s => K.line(c, r, arc(X + s * 150, Y - 56, 28, 28, s > 0 ? -PI / 2 : PI / 2, s > 0 ? PI / 2 : PI * 1.5, 9), 13, INK, 0.4)); K.line(c, r, fil([[X + 40, Y - 98], [X + 90, Y - 190], [X + 128, Y - 214]]), 17, INK, 0.4); K.line(c, r, fil([[X + 40, Y - 98], [X + 90, Y - 190], [X + 128, Y - 214]]), 8, '#cfd8dc', 0.4);
    P.oeil(c, r, X, Y - 38, 50, COBALT, 1, { lw: 6 }); [-1, 1].forEach(s => { const x = X + s * 196; K.shape(c, r, [[x - 34, Y + 26], [x + 34, Y + 26], [x + 14, Y + 6], [x - 14, Y + 6]], LAITON, 5); K.shape(c, r, carre(x - 13, Y - 124, 26, 132), '#fffaf0', 5); P.halo(c, x, Y - 160, 120, '255,220,120', 0.75); K.shape(c, r, lisse([[x, Y - 196], [x + 17, Y - 152], [x, Y - 128], [x - 17, Y - 152]]), '#ffcf5a', 4.6); });
    alpha(c, 0.6, () => [-60, 0, 60].forEach((d, i) => K.line(c, r, fil([[X + d, Y - 122], [X + d + 16, Y - 160 - i * 6], [X + d - 12, Y - 204], [X + d + 10, Y - 250 + i * 8]]), 9, '#fff6e2', 1))); grain(c);
  }

  // ================================================================== LA SOUPE
  const LETTRES = 'ASOPMEZTRBIU'; const PATE = '#f8e2ac';
  function nouille(c, r, l, x, y, k, a) { c.save(); c.translate(x, y); c.rotate(a); c.font = '700 ' + k + 'px "Titre", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.lineJoin = 'round'; c.lineWidth = k * 0.2; c.strokeStyle = INK; c.strokeText(l, 0, 0); c.lineWidth = k * 0.06; c.strokeStyle = PATE; c.strokeText(l, 0, 0); c.fillStyle = PATE; c.fillText(l, 0, 0); c.restore(); }
  const crouton = (c, r, x, y, k, a) => at(c, x, y, k, () => { K.shape(c, r, [[-24, -18], [18, -26], [27, 14], [-16, 24]], OCRE, 5); K.shape(c, r, [[-24, -18], [18, -26], [8, -10], [-30, -2]], '#f3cf7c', 4); }, a);
  const basilic = (c, r, x, y, k, a) => at(c, x, y, k, () => { K.shape(c, r, lisse([[0, -34], [21, -8], [16, 24], [0, 34], [-16, 24], [-21, -8]]), '#6f9a5c', 5); K.line(c, r, [[0, -24], [0, 26]], 3.6, INK, 0.5); }, a);
  // la vague, de face, d'un mur à l'autre (1024 sur 900) ; k : deux images. Elle a une cuillère, une clé de chambre et un canard en plastique.
  function vagueSoupe(c, r, k) {
    const W = 1024, H = 900, d = k ? 1 : -1, crete = []; for (let i = 0; i <= 32; i++) { const x = -20 + i * 33, y = 176 + 40 * Math.sin(i * 0.42 + (k ? 1.7 : 0)) + 15 * Math.sin(i * 0.95 + (k ? 0.6 : 2)); crete.push([x, y]); }
    K.shape(c, r, crete.concat([[W + 20, H + 20], [-20, H + 20]]), degrade(c, 0, 120, 0, H, '#ee5a37', '#d8402a', '#a62a20'), 9);
    // les crêtes roulées, et leur mousse
    const rouleau = (x, y, q, s) => { K.shape(c, r, lisse([[x - s * 150 * q, y + 70 * q], [x - s * 96 * q, y - 48 * q], [x + s * 10 * q, y - 96 * q], [x + s * 96 * q, y - 44 * q], [x + s * 88 * q, y + 28 * q], [x + s * 32 * q, y + 34 * q], [x + s * 40 * q, y - 6 * q], [x + s * 4 * q, y - 26 * q], [x - s * 40 * q, y + 18 * q], [x - s * 40 * q, y + 92 * q]]), '#f0693f', 8); K.line(c, r, fil([[x - s * 84 * q, y - 20 * q], [x - s * 10 * q, y - 70 * q], [x + s * 62 * q, y - 34 * q]]), 11 * q, '#ffd9b0', 0.6); for (let i = 0; i < 4; i++) K.blob(c, r, x + s * (70 + i * 15) * q, y + (40 + i * 20) * q, (12 - 2 * i) * q, (12 - 2 * i) * q, '#ffd9b0', 4); };
    rouleau(190 + 30 * d, 250, 1.25, 1); rouleau(560 - 26 * d, 214, 1.05, -1); rouleau(850 + 22 * d, 270, 1.2, 1);
    // les rides, puis tout ce qui flotte
    for (let j = 0; j < 5; j++) { const y = 430 + j * 98 + 10 * d; K.line(c, r, fil(Array.from({ length: 12 }, (_, i) => [i * 96 - 20, y + 20 * Math.sin(i * 1.3 + j * 2 + (k ? 1.4 : 0))])), 8, j % 2 ? '#8f2219' : '#f47a4c', 1); }
    const g = K.rnd(12050); for (let i = 0; i < 17; i++) { const x = 60 + (i * 211 + 40 * g()) % 910, y = 370 + (i * 137) % 470 + 16 * d * (i % 2 ? 1 : -1); nouille(c, r, LETTRES[i % 12], x, y, 62 + 30 * g(), (g() - 0.5) * 1.5 + 0.12 * d); }
    [[130, 560, 1, 0.3], [450, 420, 1.1, -0.4], [770, 610, 1.05, 0.7], [920, 420, 0.9, 0.1], [300, 780, 1.1, 1.1]].forEach(q => crouton(c, r, q[0], q[1] + 12 * d, q[2] * 1.15, q[3] + 0.1 * d)); [[330, 540, 1.1, 0.8], [660, 480, 1, -0.7], [860, 760, 1.2, 0.4], [90, 750, 1, -1]].forEach(q => basilic(c, r, q[0], q[1] - 10 * d, q[2] * 1.15, q[3]));
    // le canard, la clé
    at(c, 610 + 10 * d, 300 - 14 * d, 1.25, () => { K.shape(c, r, lisse([[-62, 6], [-20, -10], [34, -8], [66, -26], [58, 26], [10, 44], [-44, 34]]), '#f3ca3c', 6); K.blob(c, r, -34, -36, 34, 32, '#f3ca3c', 6); K.shape(c, r, [[-62, -40], [-96, -30], [-62, -20]], '#e2703a', 5); K.blob(c, r, -44, -42, 6, 7, INK, 0); K.line(c, r, arc(14, 8, 24, 16, 0.1, PI - 0.1, 8), 5, '#a87a18', 0.4); }, 0.08 * d);
    at(c, 210, 640 + 12 * d, 1.2, () => { K.line(c, r, [[0, 0], [92, 0]], 19, INK, 0.3); K.line(c, r, [[0, 0], [92, 0]], 9, LAITON, 0.3); K.shape(c, r, [[66, 4], [66, 28], [78, 28], [78, 14], [92, 14], [92, 4]], LAITON, 4); K.shape(c, r, arrondi(-104, -30, -10, 30, 12), COBALT, 5); c.save(); c.font = '700 36px "Titre", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = CREAM; c.fillText('145', -57, 2); c.restore(); }, -0.3 + 0.1 * d); grain(c);
  }
  // une giclée, contre l'écran ; k : 0 à 2
  function giclee(c, r, k) {
    const X = 180, Y = 180, n = 9, p = []; for (let i = 0; i < n; i++) { const a = i / n * TAU + 0.16 * (r() - 0.5), q = 104 + 46 * r(), d = 0.13 + 0.05 * r(); [[-0.3, 74], [-d * 0.62, q * 0.82], [-d, q], [0, q + 19], [d, q], [d * 0.62, q * 0.82]].forEach(z => p.push(pol(X, Y, z[1], a + z[0]))); } K.shape(c, r, lisse(p, 3), degrade(c, 0, 40, 0, 320, '#f0693f', '#d8402a', '#a62a20'), 7); K.line(c, r, arc(X - 12, Y - 10, 44, 38, PI * 1.05, PI * 1.6, 8), 9, '#ffd9b0', 0.5);
    for (let i = 0; i < 6; i++) { const q = pol(X, Y, 146 + 18 * r(), r() * TAU); K.blob(c, r, q[0], q[1], 7 + 7 * r(), 7 + 7 * r(), '#d8402a', 5); } if (k === 1) nouille(c, r, 'O', X + 8, Y + 6, 74, 0.3); else if (k === 2) basilic(c, r, X, Y + 4, 1.1, 0.8); else crouton(c, r, X, Y + 4, 1.1, 0.4); grain(c);
  }

  // ================================================================== LE TRICYCLE, VU DE LA SELLE
  const CHROME = '#dfe4e2', tube = (c, r, p, w, col) => { K.line(c, r, p, w + 11, INK, 0.4); K.line(c, r, p, w, col, 0.4); };
  const rubans = (c, r, x, y, s) => [[RED, 0], ['#fbf3dd', 1], [OCRE, 2], ['#fbf3dd', 3], [SAUGE, 4]].forEach(q => { const d = (q[1] - 2) * 17; tube(c, r, fil([[x, y], [x + s * 22 + d * 0.6, y + 44], [x + d + s * 8, y + 92 + (q[1] % 2) * 15], [x + d * 1.5 + s * 26, y + 132 + (q[1] % 2) * 12]]), 8, q[0]); });
  function poignee(c, r, s, tire) {   // s : -1 la gauche (bleue), 1 la droite (rouge)
    const X = 500, a = [X + s * 296, 196], b = [X + s * 440, 262]; tube(c, r, [a, b], 47, s < 0 ? (tire ? '#5f8fe6' : COBALT) : (tire ? '#ff6e4d' : RED)); for (let i = 1; i < 6; i++) { const x = lerp(a[0], b[0], i / 6), y = lerp(a[1], b[1], i / 6); K.line(c, r, [[x + s * 9, y - 22], [x - s * 9, y + 21]], 5, INK, 0.3); } K.line(c, r, [[a[0] + s * 6, a[1] - 13], [b[0] - s * 8, b[1] - 14]], 6, 'rgba(255,255,255,0.45)', 0.3);
  }
  // le guidon (1000 sur 520), tourné autour du bas de la fourche (500, 470) ; la roue et le garde-boue vont avec
  function guidon(c, r) {
    const X = 500; K.shape(c, r, lisse([[X - 52, 520], [X - 58, 300], [X - 40, 232], [X, 214], [X + 40, 232], [X + 58, 300], [X + 52, 520]], 4), '#1b1822', 7); for (let i = 0; i < 6; i++) K.line(c, r, [[X - 50, 300 + i * 40], [X, 284 + i * 40], [X + 50, 300 + i * 40]], 5, '#4b4456', 0.5);
    [-1, 1].forEach(s => tube(c, r, fil([[X + s * 34, 176], [X + s * 82, 300], [X + s * 86, 520]]), 21, CHROME)); K.shape(c, r, lisse([[X - 84, 520], [X - 78, 318], [X - 50, 250], [X, 230], [X + 50, 250], [X + 78, 318], [X + 84, 520], [X + 50, 520], [X + 46, 336], [X, 292], [X - 46, 336], [X - 50, 520]], 3), RED, 7); K.line(c, r, fil([[X - 64, 500], [X - 60, 330], [X - 36, 274], [X, 258], [X + 36, 274], [X + 60, 330], [X + 64, 500]]), 8, '#ffb59c', 0.5);
    [-1, 1].forEach(s => rubans(c, r, X + s * 446, 268, s)); tube(c, r, fil([[X - 440, 262], [X - 300, 198], [X - 176, 128], [X, 108], [X + 176, 128], [X + 300, 198], [X + 440, 262]]), 28, CHROME); K.line(c, r, fil([[X - 280, 180], [X - 170, 119], [X, 99], [X + 170, 119], [X + 280, 180]]), 6, '#ffffff', 0.4); [-1, 1].forEach(s => { poignee(c, r, s, false); K.blob(c, r, X + s * 446, 265, 27, 30, '#fbf3dd', 6); });
    // la potence, la lampe vue de dos, la sonnette
    K.shape(c, r, lisse([[X - 40, 96], [X + 40, 96], [X + 46, 226], [X - 46, 226]], 3), RED, 7); K.blob(c, r, X, 88, 84, 72, SAUGE, 7); K.line(c, r, arc(X, 88, 58, 48, PI * 1.08, PI * 1.62, 9), 9, '#c3dcb6', 0.5); K.blob(c, r, X, 96, 19, 18, LAITON, 5); K.line(c, r, arc(X, 88, 84, 72, PI * 1.13, PI * 1.87, 14), 13, LAITON, 0.4); [0, 1, 2].forEach(i => K.line(c, r, [[X - 22 + i * 22, 130], [X - 22 + i * 22, 144]], 6, INK, 0.3));
    tube(c, r, fil([[X + 190, 146], [X + 232, 158], [X + 252, 146]]), 9, CHROME); K.shape(c, r, arc(X + 178, 126, 50, 60, PI, TAU, 16).concat([[X + 236, 138], [X + 120, 138]]), LAITON, 7); K.line(c, r, arc(X + 178, 124, 33, 40, PI * 1.08, PI * 1.45, 8), 7, '#fff0b8', 0.4); K.line(c, r, [[X + 126, 124], [X + 230, 124]], 4.6, INK, 0.4); K.blob(c, r, X + 178, 62, 9, 9, CHROME, 5); grain(c);
  }
  function lueurPoignee(c, r) {   // 260 sur 200 : la poignée qu'on tire s'allume
    P.halo(c, 130, 100, 128, '255,222,120', 0.95, 0.75); for (let i = 0; i < 10; i++) { const a = i / 10 * TAU + 0.2; K.line(c, r, [pol(130, 100, 74, a), pol(130, 100, 98, a)].map(p => [130 + (p[0] - 130) * 1.15, 100 + (p[1] - 100) * 0.86]), 8, INK, 0.3); K.line(c, r, [pol(130, 100, 76, a), pol(130, 100, 96, a)].map(p => [130 + (p[0] - 130) * 1.15, 100 + (p[1] - 100) * 0.86]), 3.6, '#ffe28a', 0.3); }
  }
  function pedale(c, r, lum) { tube(c, r, [[95, 66], [95, 146]], 15, CHROME); K.shape(c, r, arrondi(18, 28, 172, 88, 14), lum ? '#fff0a8' : OCRE, 7); [44, 76, 108, 140].forEach(x => K.line(c, r, [[x, 40], [x, 76]], 7, INK, 0.3)); K.shape(c, r, carre(24, 48, 14, 22), '#ff7a50', 3.4); K.shape(c, r, carre(152, 48, 14, 22), '#ff7a50', 3.4); grain(c); }

  // le tricycle entier (620 sur 500), de trois quarts : pour l'affiche, les fins et le compte rendu ; nu : sans roues ni pédales, elles tournent à part (au combat)
  function roue(c, r, x, y, q) { K.blob(c, r, x, y, q, q, '#1b1822', 7); K.blob(c, r, x, y, q * 0.76, q * 0.76, '#fbf3dd', 5); for (let i = 0; i < 9; i++) K.line(c, r, [[x, y], pol(x, y, q * 0.74, i / 9 * TAU + 0.2)], 5, INK, 0.3); K.blob(c, r, x, y, q * 0.2, q * 0.2, LAITON, 5); }
  function manivelle(c, r, x, y, a) { const p = pol(x, y, 52, a); tube(c, r, [[x, y], p], 12, CHROME); return p; }
  function patin(c, r, x, y) { K.shape(c, r, carre(x - 36, y - 13, 72, 26), OCRE, 6); }
  function tricycle(c, r, nu) {
    c.translate(20, 0); if (!nu) { P.ombre(c, 310, 468, 270, 22, 0.5); roue(c, r, 492, 406, 60); }
    c.save(); if (nu) { c.beginPath(); c.rect(0, 0, 600, 500); c.arc(170, 340, 128, 0, TAU, true); c.clip(); } tube(c, r, [[180, 178], [342, 330], [512, 372]], 27, RED); c.restore(); if (!nu) { roue(c, r, 170, 340, 124); [0.7, 0.7 + PI].forEach(a => patin(c, r, ...manivelle(c, r, 170, 340, a))); }
    K.shape(c, r, lisse([[36, 300], [66, 226], [130, 190], [204, 192], [268, 226], [304, 300], [276, 304], [246, 250], [196, 222], [138, 220], [88, 252], [62, 304]], 3), RED, 7); tube(c, r, [[172, 336], [196, 150]], 19, CHROME); if (!nu) roue(c, r, 398, 416, 64); K.shape(c, r, lisse([[330, 352], [342, 316], [470, 316], [500, 350], [488, 366], [340, 368]], 4), COBALT, 7); tube(c, r, [[414, 324], [410, 276]], 14, CHROME); K.shape(c, r, lisse([[320, 262], [344, 236], [440, 232], [500, 214], [512, 248], [470, 282], [350, 288]], 4), OCRE, 7); K.line(c, r, fil([[346, 254], [410, 252], [480, 240]]), 6, '#fbe0a0', 0.6);
    tube(c, r, fil([[96, 96], [130, 130], [196, 138], [262, 130], [318, 108]]), 19, CHROME); [[96, 96, 66, 66, COBALT, -1], [318, 108, 356, 84, RED, 1]].forEach(q => { rubans(c, r, q[2], q[3], q[5]); tube(c, r, [[q[0], q[1]], [q[2], q[3]]], 29, q[4]); }); K.blob(c, r, 190, 112, 44, 42, SAUGE, 7); K.blob(c, r, 178, 110, 26, 30, '#fff4c4', 5); K.blob(c, r, 262, 104, 25, 23, CHROME, 6); grain(c);
  }

  // ses morceaux qui tournent : la grande roue et ses manivelles (270 sur 270), une petite roue (150 sur 150), une pédale (90 sur 44) ; et le bout du rouleau de moquette (170 sur 170)
  function grandeRoue(c, r) { roue(c, r, 135, 135, 124); [0.7, 0.7 + PI].forEach(a => manivelle(c, r, 135, 135, a)); grain(c); }
  function petiteRoue(c, r) { roue(c, r, 75, 75, 64); grain(c); }
  function petitPatin(c, r) { patin(c, r, 45, 22); grain(c); }
  function boutRouleau(c, r) { K.blob(c, r, 85, 85, 76, 76, '#8a3a2a', 7); const s = []; for (let i = 0; i <= 60; i++) { const a = i / 60 * TAU * 2.6; s.push(pol(85, 85, 10 + 54 * i / 60, a)); } K.line(c, r, s, 7.5, '#e0953a', 0.5); grain(c); }

  // la pancarte pendue à la poignée de la porte (330 sur 440) ; k : la commande qu'on tient (0 la gauche, 1 la droite, 2 et 3 une pédale, 4 les deux), avec son dessin ; en bas, la place du texte
  function pancarte(c, r, k) {
    const col = [COBALT, RED, OCRE, OCRE, OCRE][k], X = 165; K.shape(c, r, arrondi(18, 60, 312, 428, 26), '#fbf3dd', 7); c.save(); c.beginPath(); c.rect(0, 0, 330, 236); c.clip(); K.shape(c, r, arrondi(18, 60, 312, 300, 26), col, 7); c.restore(); K.line(c, r, [[20, 236], [310, 236]], 7, INK, 0.5); K.blob(c, r, X, 66, 45, 45, '#fbf3dd', 7);
    c.save(); c.globalCompositeOperation = 'destination-out'; c.beginPath(); c.arc(X, 66, 31, 0, TAU); c.fill(); c.restore(); K.line(c, r, ferme(rond(X, 66, 31, 31, 24)), 6, INK, 0.4);
    const Y = 174, B = '#fffaf0'; if (k < 2) { const s = k ? 1 : -1; tube(c, r, [[X - s * 104, Y + 26], [X - s * 4, Y - 2]], 34, k ? '#ff7f5e' : '#5f8fe6'); [0, 1, 2].forEach(i => K.line(c, r, [[X - s * (84 - i * 27), Y + 6 - i * 7], [X - s * (78 - i * 27), Y + 35 - i * 7]], 5, INK, 0.3)); K.shape(c, r, [[X + s * 24, Y - 24], [X + s * 62, Y - 24], [X + s * 62, Y - 48], [X + s * 112, Y - 4], [X + s * 62, Y + 40], [X + s * 62, Y + 16], [X + s * 24, Y + 16]], B, 6); }
    else [0, 1].forEach(q => {   // les deux pédales, vues de la selle : la mienne est allumée, et une flèche dit d'appuyer
      const x = X + (q * 2 - 1) * 66, on = k === 4 || k === 2 + q, y = on ? Y + 26 : Y + 14;
      if (on) { P.halo(c, x, y, 84, '255,250,220', 0.95, 0.8); for (let i = 0; i < 9; i++) { const a = i / 9 * TAU + 0.35; if (Math.sin(a) > -0.75 && Math.sin(a) < 0.55) K.line(c, r, [[x + Math.cos(a) * 60, y + Math.sin(a) * 42], [x + Math.cos(a) * 74, y + Math.sin(a) * 54]], 6, B, 0.3); } }
      K.shape(c, r, arrondi(x - 45, y - 17, x + 45, y + 17, 8), on ? '#fff0a8' : '#c98d2c', 6); [-26, -9, 9, 26].forEach(d => K.line(c, r, [[x + d, y - 9], [x + d, y + 9]], 5, INK, 0.3));
      if (on) K.shape(c, r, [[x - 12, y - 78], [x + 12, y - 78], [x + 12, y - 52], [x + 28, y - 52], [x, y - 24], [x - 28, y - 52], [x - 12, y - 52]], B, 5);
    });
    P.matiere(c, { atop: true, pigment: 0.3, grain: 0.45 });
  }

  // le rétroviseur (260 sur 500) : le cercle, son pied ; ce qu'on y voit est posé dessous
  function retro(c, r) { tube(c, r, fil([[130, 226], [124, 320], [96, 420], [40, 520]]), 17, CHROME); K.line(c, r, ferme(rond(130, 126, 106, 106, 44)), 27, INK, 0.5); K.line(c, r, ferme(rond(130, 126, 106, 106, 44)), 15, CHROME, 0.5); K.line(c, r, arc(130, 126, 106, 106, PI * 1.05, PI * 1.45, 12), 6, '#ffffff', 0.4); alpha(c, 0.28, () => { dedans(c, rond(130, 126, 96, 96), () => { c.fillStyle = '#ffffff'; chemin(c, [[30, 60], [110, 20], [150, 20], [40, 150]]); c.fill(); }); }); }

  // la course, en haut de l'écran : un bout de moquette, l'ascenseur, la sortie, un petit tricycle, la tête de la soupe
  function bandeau(c, r) { K.shape(c, r, arrondi(6, 6, 994, 50, 10), '#4b1d23', 6); dedans(c, arrondi(9, 9, 991, 47, 8), () => { for (let i = 0; i < 24; i++) { const x = 22 + i * 42; K.shape(c, r, [[x - 19, 28], [x - 10, 12], [x + 10, 12], [x + 19, 28], [x + 10, 44], [x - 10, 44]], i % 2 ? '#b8402c' : '#c9502f', 0); K.line(c, r, ferme([[x - 19, 28], [x - 10, 12], [x + 10, 12], [x + 19, 28], [x + 10, 44], [x - 10, 44]]), 3, '#e0953a', 0.3); K.blob(c, r, x, 28, 7, 4.4, '#e0953a', 0); K.blob(c, r, x, 28, 2.6, 3, '#4b1d23', 0); } }); }
  function petitAscenseur(c, r) { K.shape(c, r, carre(7, 7, 76, 96), RED, 6); K.shape(c, r, carre(19, 25, 26, 74), LAITON, 4.4); K.shape(c, r, carre(45, 25, 26, 74), LAITON, 4.4); K.shape(c, r, arc(45, 21, 17, 11, PI, TAU, 9), '#fbf3dd', 3.4); }
  function petiteSortie(c, r) { K.shape(c, r, carre(7, 7, 76, 96), '#2c8a55', 6); K.shape(c, r, carre(20, 22, 50, 77), degrade(c, 0, 20, 0, 100, '#2b3f74', '#dfe7ee'), 4.4); [[32, 36], [52, 46], [38, 58], [58, 66]].forEach(q => K.blob(c, r, q[0], q[1], 4, 4, '#ffffff', 0)); K.blob(c, r, 60, 70, 4.4, 4.4, LAITON, 3); }
  function petitTricycle(c, r) { at(c, 2, 4, 0.17, () => tricycle(c, r)); }
  function teteSoupe(c, r) { K.shape(c, r, lisse([[2, 14], [34, 8], [62, 22], [74, 46], [60, 40], [50, 44], [58, 58], [44, 74], [2, 74]], 4), '#e04a2e', 5.4); K.line(c, r, fil([[12, 22], [36, 20], [54, 32]]), 6, '#ffd9b0', 0.4); }

  // les images du compte rendu (300 sur 300) : un bout de moquette roulé, un bol, une poignée tirée au mauvais moment
  function rouleauMoquette(c, r) {
    P.ombre(c, 150, 268, 126, 16, 0.5); const T = lisse([[40, 120], [230, 72], [272, 176], [250, 222], [72, 262]], 3); K.shape(c, r, T, '#4b1d23', 6); dedans(c, T, () => { for (let j = 0; j < 4; j++) for (let i = -1; i < 5; i++) { const x = 40 + i * 66 + (j % 2) * 33 + j * 8, y = 92 + j * 52 - i * 12, h = q => [[x, y - 34 * q], [x + 32 * q, y - 18 * q], [x + 32 * q, y + 18 * q], [x, y + 34 * q], [x - 32 * q, y + 18 * q], [x - 32 * q, y - 18 * q]]; K.shape(c, r, h(1), '#e0953a', 0); K.shape(c, r, h(0.8), '#4b1d23', 0); K.shape(c, r, h(0.66), '#b8402c', 0); K.blob(c, r, x, y, 13, 7, '#e0953a', 0); K.blob(c, r, x, y, 5, 5.4, '#4b1d23', 0); } }); K.line(c, r, ferme(T), 6, INK, 0.6);
    K.blob(c, r, 56, 190, 40, 74, '#8a3a2a', 6); K.line(c, r, arc(56, 190, 24, 50, 0, TAU * 0.8, 18), 6, '#e0953a', 0.5); K.line(c, r, arc(56, 190, 10, 26, 0.6, TAU * 0.8, 14), 6, '#e0953a', 0.5); grain(c);
  }
  function bolSoupe(c, r) { P.ombre(c, 150, 262, 112, 15, 0.5); K.shape(c, r, arc(150, 150, 122, 104, 0, PI, 22), degrade(c, 28, 0, 272, 0, '#a9c4e4', '#8fb0d8', '#6d8fbd'), 7); K.shape(c, r, [[112, 250], [188, 250], [198, 270], [102, 270]], '#8fb0d8', 6); K.blob(c, r, 150, 150, 122, 34, '#fffaf0', 7); K.blob(c, r, 150, 152, 102, 24, '#d8402a', 5); nouille(c, r, 'M', 106, 150, 34, -0.2); nouille(c, r, 'E', 150, 158, 34, 0.3); nouille(c, r, 'S', 190, 148, 34, -0.1); basilic(c, r, 132, 144, 0.42, 1.2); alpha(c, 0.65, () => [-44, 0, 44].forEach((d, i) => K.line(c, r, fil([[150 + d, 108], [160 + d, 84], [142 + d, 60], [152 + d, 34 + i * 6]]), 9, '#fff2dc', 0.8))); at(c, 214, 154, 0.9, () => { K.line(c, r, [[0, 0], [54, -112]], 17, INK, 0.3); K.line(c, r, [[0, 0], [54, -112]], 8, '#cfd8dc', 0.3); }); K.line(c, r, arc(150, 176, 70, 44, 0.5, PI - 0.5, 12), 7, '#fffaf0', 0.4); grain(c); }
  function poigneeSeule(c, r) {
    c.translate(34, 24); c.scale(0.8, 0.8);
    const X = 172, Y = 112, e = []; for (let i = 0; i < 22; i++) e.push(pol(X, Y, i % 2 ? 62 : 112 + 14 * (i % 4 ? 1 : -1), i / 22 * TAU - 0.2)); K.shape(c, r, e, '#f3ca3c', 7); K.shape(c, r, e.map(p => [lerp(X, p[0], 0.62), lerp(Y, p[1], 0.62)]), '#fff6d2', 0);
    P.ombre(c, 150, 276, 104, 12, 0.4); rubans(c, r, 62, 168, -1); tube(c, r, [[176, 118], [262, 74]], 26, CHROME); tube(c, r, [[62, 168], [186, 112]], 50, RED); [0.16, 0.34, 0.52, 0.7, 0.88].forEach(t => { const x = lerp(62, 186, t), y = lerp(168, 112, t); K.line(c, r, [[x - 9, y - 22], [x + 9, y + 21]], 5.4, INK, 0.3); }); grain(c);
  }

  // ================================================================== LES QUATRE TABLEAUX (1920 sur 1080)
  // l'affiche : l'ascenseur, sa flaque, le tricycle qui attend. Les battants sont posés par l'écran : ils tremblent. cv : le couloir, peint par tricycle3d.js, l'horizon au même endroit.
  const AFFICHE = { x: 640, y: 430, z: 1.42 };
  function affiche(c, r, cv) {
    c.drawImage(cv, AFFICHE.x - cv.width / 2, 0); const s = 960 / (AFFICHE.z + 1), sol = 430 + 0.62 * s, x0 = AFFICHE.x - 0.625 * s;
    dedans(c, carre(x0, sol - 1.8125 * s, 1.25 * s, 1.8125 * s), () => at(c, x0 - 10, sol - 1.05 * s, (1.25 * s + 20) / 1024, () => vagueSoupe(c, r, 0)));
    // la flaque passe sous les portes et vient vers nous
    const F = lisse([[x0 + 26, sol - 8], [x0 + 0.62 * s, sol - 12], [x0 + 1.25 * s - 26, sol - 8], [x0 + 1.25 * s + 24, sol + 26], [930, sol + 62], [1002, sol + 116], [990, sol + 168], [912, sol + 178], [862, sol + 204], [838, sol + 262], [770, sol + 280], [716, sol + 240], [668, sol + 246], [630, sol + 296], [560, sol + 292], [528, sol + 236], [470, sol + 212], [404, sol + 208], [372, sol + 160], [410, sol + 112], [x0 - 14, sol + 64], [x0 - 18, sol + 26]], 6);
    c.save(); c.translate(0, 8); K.shape(c, r, F, '#7a1d17', 0); c.restore(); K.shape(c, r, F, degrade(c, 0, sol, 0, sol + 280, '#e04a2e', '#c9361f'), 8); K.line(c, r, fil([[x0 + 40, sol + 54], [600, sol + 74], [760, sol + 60]]), 10, '#ff9a70', 1); K.line(c, r, fil([[500, sol + 170], [640, sol + 196], [780, sol + 168]]), 8, '#ff9a70', 1);
    [['S', 560, 110, 66, -0.3], ['O', 700, 150, 74, 0.2], ['U', 830, 118, 62, 0.4], ['P', 612, 222, 80, 0.1], ['E', 748, 216, 70, -0.4]].forEach(q => nouille(c, r, q[0], q[1], sol + q[2], q[3], q[4])); crouton(c, r, 470, sol + 150, 1.3, 0.4); basilic(c, r, 880, sol + 162, 1.3, 1); crouton(c, r, 660, sol + 92, 0.9, -0.5);
    at(c, 20, 470, 0.94, () => tricycle(c, K.rnd(12063))); P.lumiere(c, { ombre: '#2a1a34', force: 0.32, feux: [{ x: 640, y: 420, r: 900, k: 1, c: '255,220,160', a: 0.16 }, { x: 320, y: 760, r: 520, k: 0.8 }] });
  }

  // dehors : la vague a gelé dans la porte, les jumelles restent à la fenêtre
  function dehors(c, r) {
    P.ciel(c, 0, 700, [[0, '#17234a'], [0.55, '#2f55a4'], [1, '#8fb0d8']]); P.etoiles(c, K.rnd(12090), 150, 0, 60, 1920, 470); P.halo(c, 1560, 210, 300, '255,246,214', 0.55); K.blob(c, r, 1560, 210, 82, 82, '#fbf3dd', 7); K.blob(c, r, 1590, 190, 18, 16, '#e6d8b4', 0); K.blob(c, r, 1532, 236, 24, 20, '#e6d8b4', 0);
    K.shape(c, r, [[620, 640], [900, 330], [1010, 420], [1230, 210], [1420, 430], [1530, 370], [1920, 610], [1920, 760], [620, 760]], '#4a6ba8', 7); [[[900, 330], [856, 380], [884, 404], [916, 384], [946, 414], [962, 380]], [[1230, 210], [1146, 290], [1186, 336], [1226, 300], [1266, 346], [1310, 303]], [[1530, 370], [1494, 390], [1520, 420], [1558, 402], [1590, 414]]].forEach(q => K.shape(c, r, q, '#fbf9f2', 6));
    // le labyrinthe : des haies sous la neige
    for (let j = 0; j < 4; j++) { const y = 560 + j * 34; for (let i = 0; i < 9; i++) { if ((i * 3 + j * 5) % 7 === 2) continue; const x = 1130 + i * 92 - j * 26, w = 88 + j * 6; K.shape(c, r, carre(x, y, w, 46 + j * 5), '#3f6b52', 5); K.shape(c, r, lisse([[x - 4, y + 12], [x + 4, y - 9], [x + w / 2, y - 13], [x + w - 4, y - 9], [x + w + 4, y + 12], [x + w / 2, y + 15]], 3), '#fbf9f2', 5); } }
    // l'hôtel : la façade, deux fenêtres où elles regardent, l'enseigne de la bête qui court
    K.shape(c, r, [[-20, 40], [770, 40], [770, 760], [-20, 760]], degrade(c, 0, 0, 770, 0, '#a8493a', '#c65f45'), 8); for (let j = 0; j < 17; j++) for (let i = 0; i < 7; i++) if ((i * 5 + j * 3) % 4 === 1) K.shape(c, r, carre(20 + i * 112 + (j % 2) * 40, 90 + j * 40, 62, 22), 'rgba(90,30,30,0.22)', 0);
    K.shape(c, r, [[-20, 26], [810, 26], [786, 84], [-20, 84]], '#7c3a30', 7); K.shape(c, r, lisse([[-30, 60], [-30, -10], [820, -10], [826, 40], [760, 52], [700, 34], [600, 58], [500, 36], [380, 56], [260, 36], [140, 56], [40, 36]], 4), '#fbf9f2', 7);
    [[66, -0.28], [588, 0.28]].forEach((q, i) => { const x = q[0], y = 176; K.shape(c, r, carre(x - 14, y - 14, 150, 218), '#f3e3c4', 6); K.shape(c, r, carre(x, y, 122, 190), '#ffd86b', 5); dedans(c, carre(x, y, 122, 190), () => { P.halo(c, x + 61, y + 60, 130, '255,244,190', 0.8); at(c, x + 61, y + 330, 0.52, () => jumelle(c, K.rnd(12034), 0, 0, i ? 1 : -1, { g: i ? 0.7 : 0.7, h: 0.7, clin: 0.28 })); }); K.line(c, r, [[x + 61, y], [x + 61, y + 190]], 6, INK, 0.3); K.shape(c, r, lisse([[x - 22, y + 204], [x - 18, y + 186], [x + 60, y + 180], [x + 142, y + 186], [x + 146, y + 204]], 3), '#fbf9f2', 5); });
    // la porte grande ouverte, et la vague, prise d'un coup : du givre, des glaçons
    K.shape(c, r, carre(226, 214, 328, 520), '#f7eed6', 7); K.shape(c, r, carre(246, 234, 288, 500), '#ffcf7a', 5); [-1, 1].forEach(s => K.shape(c, r, [[390 + s * 144, 234], [390 + s * 196, 262], [390 + s * 196, 760], [390 + s * 144, 734]], RED, 6));
    const V = lisse([[252, 742], [250, 430], [290, 330], [370, 296], [470, 316], [560, 380], [648, 420], [742, 520], [716, 560], [650, 520], [612, 560], [650, 640], [760, 700], [820, 772], [700, 792], [500, 790], [320, 786]], 5); K.shape(c, r, V, degrade(c, 260, 0, 800, 0, '#d8402a', '#e8785a', '#f2a48c'), 9);
    dedans(c, V, () => { [['S', 330, 420, 60, 0.2], ['O', 430, 380, 66, -0.3], ['U', 470, 520, 72, 0.3], ['P', 352, 560, 64, -0.2], ['E', 590, 660, 66, 0.4], ['A', 420, 680, 60, 0.1], ['Z', 690, 742, 50, -0.3]].forEach(q => nouille(c, r, ...q)); crouton(c, r, 552, 470, 1.2, 0.3); basilic(c, r, 520, 610, 1.3, 0.7); [[280, 380, 420, 330, 560, 410], [300, 640, 420, 620, 560, 700], [560, 560, 600, 600, 700, 690]].forEach(q => K.line(c, r, fil([[q[0], q[1]], [q[2], q[3]], [q[4], q[5]]]), 13, 'rgba(255,255,255,0.7)', 1)); });
    [[290, 332, 40], [344, 304, 56], [410, 304, 48], [486, 330, 64], [560, 392, 52], [630, 424, 70], [700, 484, 58], [736, 530, 46]].forEach(q => K.shape(c, r, [[q[0] - 13, q[1]], [q[0] + 13, q[1]], [q[0] + 1, q[1] + q[2]]], '#e6f1f8', 5)); K.line(c, r, fil([[262, 420], [300, 334], [372, 300], [470, 320], [560, 384], [650, 424], [738, 516]]), 13, '#ffffff', 1.4);
    // la neige, nos traces, le tricycle ; il fume un peu
    K.shape(c, r, lisse([[-40, 760], [200, 744], [420, 772], [700, 782], [900, 748], [1200, 728], [1500, 742], [1960, 716], [1960, 1140], [-40, 1140]], 5), degrade(c, 0, 720, 0, 1080, '#fbf9f2', '#cfdcea'), 8); [[0, 0], [54, 8], [104, 18]].forEach(q => K.line(c, r, fil([[800 + q[0] * 0.3, 772 + q[1] * 0.5], [900, 770 + q[1]], [1020, 742 + q[1]], [1150, 700 + q[1] * 0.9]]), 6, '#a9bdd4', 1)); at(c, 1120, 330, 0.84, () => tricycle(c, K.rnd(12063)));
    K.shape(c, r, lisse([[1130, 728], [1240, 706], [1420, 716], [1600, 704], [1700, 726], [1560, 744], [1300, 746]], 4), '#fbf9f2', 0); P.matiere(c, { pigment: 0.3, grain: 0.5 }); L.vignette(c, 0.3);
  }

  // le hall : la soupe est entrée avec nous, tout flotte ; Salem est au sec
  function hall(c, r) {
    c.fillStyle = degrade(c, 0, 0, 0, 1080, '#e8c98a', '#c9925a'); c.fillRect(0, 0, 1920, 1080); for (let i = 0; i < 16; i++) { c.fillStyle = i % 2 ? '#dcb673' : '#efd7a2'; c.fillRect(i * 120, 0, 120, 640); c.fillStyle = 'rgba(90,50,30,0.3)'; c.fillRect(i * 120 - 1.5, 0, 3, 640); }
    K.shape(c, r, carre(-20, 40, 1960, 62), '#f7eed6', 6); [180, 960, 1740].forEach(x => { K.shape(c, r, carre(x - 52, 96, 104, 620), '#a8352a', 7); K.shape(c, r, carre(x - 30, 112, 60, 600), '#c65f45', 4); K.shape(c, r, carre(x - 74, 92, 148, 44), LAITON, 6); });
    // les clés, toutes les mêmes ; le comptoir ; la sonnette ; Salem
    K.shape(c, r, carre(300, 190, 520, 270), '#7b432d', 7); for (let j = 0; j < 3; j++) for (let i = 0; i < 7; i++) { const x = 316 + i * 71, y = 206 + j * 83; K.shape(c, r, carre(x, y, 62, 72), '#4f2a20', 4); if ((i + j * 2) % 5 !== 3) { K.line(c, r, [[x + 31, y + 12], [x + 31, y + 30]], 6, LAITON, 0.3); K.shape(c, r, arrondi(x + 16, y + 30, x + 46, y + 60, 6), COBALT, 3.4); c.save(); c.font = '700 15px "Titre", serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillStyle = CREAM; c.fillText('145', x + 31, y + 46); c.restore(); } }
    K.shape(c, r, carre(250, 520, 640, 300), degrade(c, 0, 520, 0, 800, '#9a5a3a', '#6d3d2a'), 8); K.shape(c, r, carre(226, 496, 690, 44), '#c98a45', 7); [290, 500, 710].forEach(x => K.shape(c, r, carre(x, 566, 150, 200), '#7b432d', 5)); K.shape(c, r, arc(760, 494, 42, 40, PI, TAU, 14).concat([[806, 498], [714, 498]]), LAITON, 6); K.blob(c, r, 760, 450, 9, 8, INK, 0);
    at(c, 356, 306, 1.42, () => { const M = window.minijeux; M.salemPassager(c, K.rnd(12092), 0); });
    // la sortie, tout près : un battant ouvert, la neige
    at(c, 1100, 128, 0.62, () => { const cv = P.mk(1024, HM, x => sortie(x, K.rnd(12007))); c.drawImage(cv, 92, 30, 840, HM - 30, 0, 0, 840, HM - 30); }); P.halo(c, 1360, 330, 460, '200,226,255', 0.35);
    // le lustre, de travers
    K.line(c, r, [[960, 100], [986, 210]], 9, INK, 0.5); at(c, 990, 216, 1, () => { K.shape(c, r, lisse([[-150, 0], [150, 0], [104, 46], [-104, 46]], 3), LAITON, 7); [-120, -60, 0, 60, 120].forEach(x => { K.shape(c, r, carre(x - 9, -52, 18, 52), '#fffaf0', 4.6); P.halo(c, x, -70, 74, '255,226,130', 0.8); K.shape(c, r, lisse([[x, -92], [x + 12, -66], [x, -52], [x - 12, -66]]), '#ffcf5a', 4); }); }, 0.14);
    // la soupe : jusqu'aux genoux du comptoir
    const S = []; for (let i = 0; i <= 26; i++) S.push([-40 + i * 78, 672 + 15 * Math.sin(i * 1.05) + 9 * Math.sin(i * 2.3)]); K.shape(c, r, fil(S, 4).concat([[1990, 1140], [-40, 1140]]), degrade(c, 0, 660, 0, 1080, '#ee5a37', '#d8402a', '#9c271d'), 9);
    for (let j = 0; j < 5; j++) { const y = 726 + j * 74; K.line(c, r, fil(Array.from({ length: 14 }, (_, i) => [i * 150 - 20, y + 11 * Math.sin(i * 1.4 + j * 2)])), 8, j % 2 ? '#8f2219' : '#f58a5c', 1); }
    c.save(); c.beginPath(); c.rect(0, 0, 1920, 700); c.clip(); at(c, 1330, 872, 0.78, () => tricycle(c, K.rnd(12063)), -2.86); c.restore(); K.line(c, r, fil([[840, 706], [980, 694], [1120, 704], [1330, 696]]), 11, '#ffd9b0', 1);
    [['S', 120, 720, 84, -0.3], ['O', 560, 712, 76, 0.2], ['U', 1440, 700, 90, 0.3], ['P', 1800, 712, 84, -0.2], ['E', 690, 990, 80, 0.4], ['A', 300, 1000, 92, 0.1], ['T', 1560, 1000, 84, -0.3], ['Z', 1180, 1010, 80, 0.2]].forEach(q => nouille(c, r, ...q)); [[420, 716, 1.6, 0.3], [1640, 716, 1.7, -0.4], [980, 1000, 1.6, 0.6]].forEach(q => crouton(c, r, ...q)); [[60, 1000, 1.5, 1], [1330, 1000, 1.4, -0.8]].forEach(q => basilic(c, r, ...q));
    at(c, 1010, 650, 1.35, () => { K.shape(c, r, lisse([[-62, 6], [-20, -10], [34, -8], [66, -26], [58, 26], [10, 44], [-44, 34]]), '#f3ca3c', 6); K.blob(c, r, -34, -36, 34, 32, '#f3ca3c', 6); K.shape(c, r, [[-62, -40], [-96, -30], [-62, -20]], '#e2703a', 5); K.blob(c, r, -44, -42, 6, 7, INK, 0); K.line(c, r, arc(14, 8, 24, 16, 0.1, PI - 0.1, 8), 5, '#a87a18', 0.4); }, 0.06);
    P.matiere(c, { pigment: 0.32, grain: 0.5 }); L.vignette(c, 0.34);
  }

  // dans le bol : elles se penchent, la cuillère descend. L'écran y pose les héros, sur leurs croûtons.
  function fond(c, r) {
    c.fillStyle = degrade(c, 0, 0, 0, 420, '#7c2f2c', '#a8493a'); c.fillRect(0, 0, 1920, 1080); for (let i = 0; i < 13; i++) { c.fillStyle = i % 2 ? 'rgba(255,220,160,0.08)' : 'rgba(0,0,0,0)'; c.fillRect(i * 160, 0, 80, 520); } [[250, 0], [1670, 0]].forEach(q => P.halo(c, q[0], 150, 420, '255,214,130', 0.5));
    [-1, 1].forEach(s => at(c, 960 + s * 500, 640, 1, () => jumelle(c, K.rnd(12034), 0, 560, s, { g: -s * 0.62, h: 0.85, penche: -0.1 }))); [-1, 1].forEach(s => at(c, 960 + s * 420, 270, 1, () => teteJumelle(c, K.rnd(12035), 0, 0, 176, { g: -s * 0.45, h: 0.75 }), -s * 0.12));
    // le bord du bol, puis la soupe ; tout est grand
    K.shape(c, r, arc(960, 560, 1080, 190, 0, TAU, 60), '#a9c4e4', 10); K.shape(c, r, arc(960, 566, 1010, 158, 0, TAU, 60), '#fffaf0', 8); const S = arc(960, 600, 985, 150, 0, TAU, 60); K.shape(c, r, S.concat([[1945, 600]]), '#e04a2e', 8); c.fillStyle = degrade(c, 0, 600, 0, 1080, '#e04a2e', '#c9361f', '#8f2219'); c.fillRect(0, 640, 1920, 440); K.shape(c, r, [[-30, 600], [0, 600], [0, 1100], [-30, 1100]], INK, 0);
    for (let j = 0; j < 6; j++) { const y = 560 + j * 92; K.line(c, r, fil(Array.from({ length: 12 }, (_, i) => [i * 180 - 20, y + 13 * Math.sin(i * 1.5 + j * 2)])), 9, j % 2 ? '#a62a20' : '#f58a5c', 1); }
    // la cuillère géante
    at(c, 960, 650, 1, () => { K.line(c, r, fil([[10, -62], [26, -340], [56, -700]]), 76, INK, 0.6); K.line(c, r, fil([[10, -62], [26, -340], [56, -700]]), 58, '#cfd8dc', 0.6); K.line(c, r, fil([[26, -92], [40, -340], [68, -690]]), 11, '#ffffff', 0.5); K.blob(c, r, -20, -14, 176, 74, '#cfd8dc', 9); K.blob(c, r, -26, -20, 138, 50, '#e8785a', 6); });
    [['S', 180, 690, 150, -0.3], ['O', 1700, 680, 160, 0.3], ['U', 620, 1000, 150, 0.2], ['P', 1330, 1010, 150, -0.2]].forEach(q => nouille(c, r, ...q)); [[1530, 610, 1.7, 0.6], [90, 1000, 2.4, -0.4], [980, 1000, 2, 0.5]].forEach(q => basilic(c, r, ...q)); P.matiere(c, { pigment: 0.32, grain: 0.5 }); L.vignette(c, 0.36);
  }
  function radeau(c, r) { K.blob(c, r, 130, 96, 124, 30, 'rgba(120,28,20,0.55)', 0); K.shape(c, r, lisse([[18, 52], [60, 26], [204, 22], [246, 54], [232, 92], [128, 108], [26, 90]], 4), OCRE, 7); K.shape(c, r, lisse([[18, 52], [60, 26], [204, 22], [246, 54], [140, 70]], 4), '#f3cf7c', 6); [[80, 44], [130, 38], [182, 46], [124, 56]].forEach(q => K.blob(c, r, q[0], q[1], 9, 5, '#c98a3a', 0)); grain(c); }

  Object.assign(window.minijeux, { AFFICHE, afficheTricycle: affiche, dehorsTricycle: dehors, hallTricycle: hall, fondDuBol: fond, radeauCrouton: radeau, guidonTricycle: guidon, lueurPoignee, pedaleTricycle: pedale, poigneeTricycle: poignee, tricycleEntier: tricycle, grandeRoueTricycle: grandeRoue, petiteRoueTricycle: petiteRoue, patinTricycle: petitPatin, boutRouleau, pancarteTricycle: pancarte, retroTricycle: retro, bandeauTricycle: bandeau, petitAscenseur, petiteSortie, petitTricycle, teteSoupe, rouleauMoquette, bolSoupe, poigneeSeule, flecheTricycle: fleche, nouille, crouton, basilic, jumelleTricycle: jumelle, chariotTricycle: chariot, plateauTricycle: plateau, salemLong, salemSaut, jumellesTricycle: jumelles, dinerTricycle: diner, vagueSoupe, gicleeTricycle: giclee, portraitTricycle: portrait, sortieTricycle: sortie, ascenseurTricycle: ascenseur, battantTricycle: battant, moquette, parquet, plafondTricycle: plafond, murGauche, murDroit, TRICYCLE: { U, HM, CAGE } });
})();
