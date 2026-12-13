// Film du passage d'un étage à l'autre (demande de Loïc, 12 déc. : « une nouvelle animation au passage d'un étage à l'autre »).
// Le jeu se passe dans le Livre : monter d'un étage, c'est tourner la page.
// 0 – 1,3 s    l'ancienne double page, en livre animé : les quatre héros à gauche ; à droite la Porte, son gardien couché. Elle s'ouvre.
// 1,3 – 3,2    un par un, ils courent, sautent dans la lumière de la Porte.
// 3,2 – 5,3    tout se replie à plat, la page se lève et se tourne.
// 5,3 – 7,2    le nouvel étage se déplie : son ciel en accordéon, ses découpes une à une, puis les quatre héros.
// 7,2 – 10,4   son numéro et son nom ; un détail de l'étage s'anime (un par lieu) ; fondu vers le papier de la carte.
// Options : party (les quatre héros de la tablée), theme (1 à 6 : le lieu d'arrivée), floor (le numéro de l'étage d'arrivée, 2 par défaut).
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, V = CN.V, A = CN.A, M = CN.M, Bk = CN.Bk, D = CN.D, K = CN.K, I = CN.I, E = CN.E, INK = C.INK;
  const { shape, blob, line, limb, dot, at, begin, hash, clamp, lerp, seg, TAU, mixc, rgba, almond, rays, ring, P3, plane, ell } = CN;
  const PW = Bk.PW, PD = Bk.PD, ss = Bk.ss, S = Math.sin, Co = Math.cos, HALF = Math.PI / 2;
  const T = { open: 0.75, run: 1.35, gap: 0.2, fold: 3.2, lift: 3.45, land: 5.3, sky: 5.3, pop: 5.55, heroes: 6.35, title: 7.2, beat: 7.9, out: 10.0, end: 10.4 };
  const Pa = CN.Pa = { T };
  const NAMES = Pa.NAMES = ['', "L'Échelle", 'Le Firmament', 'Le Jardin', 'La Mer de Verre', 'La Douane du Paradis', 'Salem'];
  const ROMAN = ['', 'I', 'II', 'III', 'IV', 'V', 'VI'];
  const U = fn => { const u = G.u; G.u = 1; try { fn(); } finally { G.u = u; } };
  const spring = d => d <= 0 ? 0 : 1 - Math.exp(-d * 13) * Co(d * 17);
  const HU = 1.7, HZ = 430, HXS = [990, 750, 510, 270];       // les héros : leur taille, leur profondeur, leur place (distance à la gouttière)
  const DOOR = { x: 820, z: 520, h: 430 };

  // ---------------------------------------------------------------- les ciels : un panorama par lieu (3000 × 600), plié en accordéon comme celui de la fin
  const SKY = ['', '#f6ecd0', '#cfd4d8', '#e4ecd2', '#d7e8e8', '#ecdfbf', '#45424d'];
  function sky(theme) {
    return CN.still('pciel' + theme, 3000, D.BH, x => {
      U(() => {
        const H = D.BH; x.fillStyle = SKY[theme]; x.fillRect(0, 0, 3000, H); begin(7000 + theme);
        const cloud = (cx, cy, w, col) => line([[cx - w, cy], [cx - w * 0.5, cy - w * 0.36], [cx, cy], [cx + w * 0.5, cy - w * 0.36], [cx + w, cy]], 2.6, col || '#b1a791', 0.8);
        if (theme === 1) { for (let i = 0; i < 13; i++) cloud(120 + i * 232 + (hash(i, 2, 1) - 0.5) * 120, 70 + hash(i, 2, 2) * 250, 46 + 30 * hash(i, 2, 3)); }
        if (theme === 2) {          // l'intérieur de la coupole : des arcs rivetés, des étoiles clouées
          for (let j = 0; j < 3; j++) { const pts = []; for (let i = 0; i <= 40; i++) { const k = i / 40; pts.push([k * 3000, 40 + j * 120 + 150 * Math.pow(Math.abs(k - 0.5) * 2, 2)]); } line(pts, j === 0 ? 5 : 3, '#6f7480', 1); pts.forEach((p, i) => { if (i % 2 === 0) blob(p[0], p[1] + 14, 4, 4, '#6f7480', 0, 8); }); }
          for (let i = 0; i < 34; i++) { const sx = 60 + hash(i, 4, 1) * 2880, sy = 250 + hash(i, 4, 2) * 300; CN.spark(sx, sy, 10 + 8 * hash(i, 4, 3), C.CREAM, 0.3); dot(sx, sy, 2.2); }
        }
        if (theme === 3) { for (let i = 0; i < 11; i++) cloud(160 + i * 270 + (hash(i, 5, 1) - 0.5) * 120, 80 + hash(i, 5, 2) * 200, 50 + 26 * hash(i, 5, 3), '#a9b48f'); shape([[0, 600], [0, 470], [3000, 470], [3000, 600]], '#7fa07a', 4); for (let i = 0; i < 60; i++) line([[i * 50 + 12, 470], [i * 50 + 12, 600]], 1.6, '#55775a', 0.4); }
        if (theme === 4) { for (let j = 0; j < 7; j++) line([[0, 300 + j * 44 + 6 * S(j)], [1000, 296 + j * 44], [2000, 304 + j * 44], [3000, 300 + j * 44]], 2.2, '#8fb0b6', 1); for (let i = 0; i < 9; i++) cloud(180 + i * 330 + (hash(i, 6, 1) - 0.5) * 120, 70 + hash(i, 6, 2) * 150, 50 + 26 * hash(i, 6, 3), '#9fb8ba'); }
        if (theme === 5) {          // la Cité : des immeubles à fenêtres, tous pareils
          for (let i = 0; i < 26; i++) { const bx = 20 + i * 116 + (hash(i, 7, 1) - 0.5) * 30, bw = 84 + 22 * hash(i, 7, 2), bh = 210 + 260 * hash(i, 7, 3); shape([[bx, 600], [bx, 600 - bh], [bx + bw, 600 - bh], [bx + bw, 600]], '#f3ead3', 3.2);
            for (let r = 0; r < Math.floor(bh / 36) - 1; r++) for (let q = 0; q < 3; q++) { const wx = bx + 12 + q * (bw - 24) / 3, wy = 600 - bh + 16 + r * 36; shape([[wx, wy], [wx + 12, wy], [wx + 12, wy + 18], [wx, wy + 18]], hash(i * 7 + q, r, 4) > 0.6 ? C.YELLOW : null, 1.6); } }
        }
        if (theme === 6) {          // la nuit de Salem : des rayons gravés, des étoiles
          for (let i = 0; i < 44; i++) { const a = i / 44 * TAU, r0 = 250 + 30 * (i % 2), r1 = 520 + 260 * hash(i, 3, 1); line([[1920 + Co(a) * r0, 190 + S(a) * r0], [1920 + Co(a) * r1, 190 + S(a) * r1]], 2.2, '#5d5966', 0.8); }
          for (let i = 0; i < 90; i++) { const sx = hash(i, 1, 1) * 3000, sy = hash(i, 1, 2) * 430 + 16, k = hash(i, 1, 3); if (Math.hypot(sx - 1920, sy - 190) < 240) continue; if (k > 0.8) CN.spark(sx, sy, 9 + 7 * hash(i, 1, 4), C.CREAM, 0.3); else blob(sx, sy, 2.6 + 2 * k, 2.6 + 2 * k, C.CREAM, 0, 8); }
        }
      });
    });
  }
  // un pan du ciel d'un lieu, de x0 à x1 dans le panorama (0 = le ciel de jour de l'ancien étage)
  function panel(theme, x0, x1) {
    if (!theme) return D.panel(x0, x1, 'jour');
    const c = G.ctx, w = x1 - x0, H = D.BH, e = x1 < 3000 ? 3 : 0; c.drawImage(sky(theme), x0, 0, w + e, H, 0, -H, w + e, H);
    U(() => { begin(1010 + Math.round(x0 / 50)); line([[0, -H], [w, -H]], 5, INK, 1.2); if (x0 % 1500 === 0) line([[0, 0], [0, -H]], 5, INK, 1.2); if (x1 % 1500 === 0) line([[w, 0], [w, -H]], 5, INK, 1.2); });
  }

  // ---------------------------------------------------------------- le sol de la page de droite, à la couleur du lieu (repère de l'image de la page : 1500 × 1000)
  const GROUND = ['', '#ecc85f', '#c3c9d0', '#b7cf9d', '#cbe2e6', '#e3d2ab', '#5b5566'];
  function ground(theme, t) {
    U(() => {
      const pts = [[0, 222]]; for (let i = 0; i <= 12; i++) pts.push([i * 118, 205 + (i % 2) * 26]); pts.push([1430, 240], [1430, 850]); for (let i = 12; i >= 0; i--) pts.push([i * 118, 850 + (i % 2) * 24]); pts.push([0, 846]);
      begin(7100 + theme); shape(pts, GROUND[theme], 5);
      const c = G.ctx; c.save(); CN.wpath(pts, true, 0); c.clip(); begin(7110 + theme);
      if (theme === 1) for (let j = 0; j < 9; j++) CN.hatch(40, 270 + j * 66, 1400, 276 + j * 66, 30, 22, -1.2, 2, '#b98f2c');
      if (theme === 2) for (let j = 0; j < 5; j++) line([[0, 300 + j * 120], [1430, 290 + j * 120]], 2, '#8f96a2', 1);
      if (theme === 3) for (let j = 0; j < 7; j++) shape([[0, 222 + j * 96], [1430, 222 + j * 96], [1430, 270 + j * 96], [0, 270 + j * 96]], '#a9c48e', 0);
      if (theme === 4) for (let i = 0; i < 16; i++) { const gx = 60 + hash(i, 8, 1) * 1300, gy = 260 + hash(i, 8, 2) * 540, l = 60 + 90 * hash(i, 8, 3); line([[gx, gy], [gx + l, gy - l * 0.5]], 5, '#f4fbfb', 0.6); line([[gx + 22, gy + 6], [gx + 22 + l * 0.5, gy + 6 - l * 0.25]], 2.4, '#f4fbfb', 0.6); }
      if (theme === 5) { for (let j = 0; j < 8; j++) line([[0, 230 + j * 84], [1430, 230 + j * 84]], 1.8, '#b9a67c', 0.6); for (let i = 0; i < 12; i++) line([[i * 124 + 30, 222], [i * 124 + 30, 860]], 1.8, '#b9a67c', 0.6); }
      if (theme === 6) for (let i = 0; i < 26; i++) line([[i * 60, 222], [i * 60 - 80, 860]], 1.6, '#48434f', 0.6);
      c.restore(); begin(7120 + theme); shape(pts, null, 5);
    });
  }

  // ---------------------------------------------------------------- les découpes des lieux (repère : le pied au milieu en 0, y vers le haut négatif)
  const R4 = (x, y, w, h, fill, lw) => shape([[x, y], [x + w, y], [x + w, y + h], [x, y + h]], fill, lw === undefined ? 4 : lw);
  const foot = w => shape([[-w, 3], [-w + 6, -8], [w - 6, -8], [w, 3]], '#e9dfc6', 3);
  const P = {};
  // 1. L'Échelle
  P.ladder = () => U(() => { begin(7201); foot(70); line([[-52, 0], [-34, -660]], 9, INK, 1); line([[52, 0], [34, -660]], 9, INK, 1); line([[-52, 0], [-34, -660]], 4, '#e9c98a', 1); line([[52, 0], [34, -660]], 4, '#e9c98a', 1);
    for (let i = 1; i < 12; i++) { const y = -i * 54, k = i / 12.2, w = lerp(52, 34, k); line([[-w, y], [w, y]], 8, INK, 0.8); line([[-w + 3, y], [w - 3, y]], 3.4, '#e9c98a', 0.8); } });
  P.wheat = (w, seed, t) => U(() => { begin(7210 + seed); shape([[0, 0], [0, -34], [w, -34], [w, 0]], '#d9b048', 4);
    const n = Math.round(w / 21); for (let i = 0; i < n; i++) { const x = 14 + i * (w - 28) / (n - 1), h = 96 + 70 * hash(i, seed, 1), sw = 16 * S(t * 2.6 + x * 0.012 + seed); line([[x, -30], [x + sw * 0.4, -30 - h * 0.5], [x + sw, -30 - h]], 3.4, INK, 0.5); blob(x + sw, -30 - h - 12, 8, 19, C.YELLOW, 2.8, 10); } });
  P.shoes = (hop) => U(() => { begin(7230); [-17, 17].forEach((dx, i) => { const y = -(hop || 0) * (i ? 0.6 : 1); shape([[dx - 14, y], [dx - 14, y - 22], [dx - 2, y - 24], [dx + 2, y - 12], [dx + 15, y - 10], [dx + 16, y]], i ? '#8f4a2f' : '#8f4a2f', 3.2); line([[dx - 12, y - 14], [dx - 3, y - 15]], 1.6, C.CREAM, 0.3); }); });
  P.cloudTop = () => U(() => { begin(7240); const pts = []; for (let i = 0; i <= 14; i++) { const a = Math.PI * (1 - i / 14); pts.push([Co(a) * 150, -40 - S(a) * 60 - 18 * (i % 2)]); } pts.push([150, 0], [-150, 0]); shape(pts, '#fbf6ea', 4); });
  // 2. Le Firmament
  P.triangle = (k, open, lx, smile) => U(() => { begin(7300 + Math.round(k * 10)); foot(40); R4(-8, -150 * k, 16, 150 * k, '#e9dfc6', 3.5);
    shape([[-120 * k, -150 * k], [120 * k, -150 * k], [0, -370 * k]], '#fbf6ea', 5.5);
    if (smile && open < 0.1) line([[-26 * k, -214 * k], [0, -204 * k], [26 * k, -214 * k]], 4, INK, 0.5);
    almond(0, -224 * k, 52 * k, 28 * k, C.RED, { open: open, slit: 1, lx: lx || 0, ly: 0.15, lashes: 1 }); });
  P.star = (h, seed, tw) => U(() => { begin(7320 + seed); line([[0, 0], [0, -h + 14]], 3, INK, 0.6); const r = 36 + 16 * hash(seed, 3, 1); CN.spark(0, -h, r * (1 + 0.14 * S(tw * 5 + seed)), seed % 3 ? C.CREAM : C.YELLOW, 0.2 + 0.1 * S(tw * 2 + seed)); dot(0, -h, 3); });
  // 3. Le Jardin
  P.hedge = (w, seed) => U(() => { begin(7400 + seed); shape([[0, 0], [0, -150], [w, -150], [w, 0]], C.GREEN, 5); for (let i = 0; i < Math.round(w / 34); i++) { const x = 18 + i * 34, y = -30 - 96 * hash(i, seed, 2); line([[x - 7, y], [x, y - 9], [x + 7, y]], 2.2, '#2f5437', 0.5); } line([[6, -150], [w - 6, -150]], 2.4, '#8fb88a', 0.3); });
  P.topiary = (kind) => U(() => { begin(7420 + kind); foot(34); R4(-9, -120, 18, 120, '#8f6a3f', 3.5); if (kind === 0) blob(0, -200, 96, 96, C.GREEN, 5, 30); else shape([[-92, -110], [92, -110], [0, -330]], C.GREEN, 5); for (let i = 0; i < 7; i++) { const x = -44 + hash(i, kind, 3) * 88, y = -150 - hash(i, kind, 4) * 90; line([[x - 7, y], [x, y - 9], [x + 7, y]], 2.2, '#2f5437', 0.5); } });
  // la fleur qui dépasse : cut (0..1 : la tête est tombée)
  P.flower = (cut, t) => U(() => { begin(7440); line([[0, 0], [2, -150]], 6, INK, 0.6); line([[0, 0], [2, -150]], 2.6, '#6f9d62', 0.6); shape([[2, -60], [30, -84], [8, -72]], '#6f9d62', 3);
    if (cut <= 0) { const sw = 4 * S(t * 3); line([[2, -150], [4 + sw, -236]], 6, INK, 0.6); line([[2, -150], [4 + sw, -236]], 2.6, '#6f9d62', 0.6); head(4 + sw, -252, 0); } });
  function head(x, y, rot) { at(x, y, rot, 1, () => { for (let i = 0; i < 6; i++) { const a = i / 6 * TAU; blob(Co(a) * 20, S(a) * 20, 15, 15, C.RED, 3, 12); } blob(0, 0, 12, 12, C.YELLOW, 3, 12); }); }
  P.shears = (k) => U(() => { begin(7460); foot(30); R4(-7, -150, 14, 150, '#e9dfc6', 3.5);       // k : 1 ouvertes, 0 fermées
    [-1, 1].forEach(sg => at(0, -150, sg * (0.1 + 0.5 * k), 1, () => { shape([[-9, 0], [-4, -168], [0, -182], [9, -150], [9, 0]], '#dfe3e6', 4); line([[0, -10], [0, -150]], 1.6, '#8d95a0', 0.3); at(0, 0, 0, 1, () => { ring(sg * 26, 44, 30, 17, sg < 0 ? C.RED : C.RED, 4); }); }));
    dot(0, -150, 6); });
  // 4. La Mer de Verre
  P.glassWave = (w, seed) => U(() => { begin(7500 + seed); const pts = [[0, 0]]; const n = Math.round(w / 90); for (let i = 0; i <= n; i++) { pts.push([i * w / n, -50 - (i % 2) * 44 - 20 * hash(i, seed, 1)]); } pts.push([w, 0]); shape(pts, '#b9d8de', 4.5); for (let i = 0; i < n; i++) line([[i * w / n + 24, -30], [i * w / n + 58, -52 - (i % 2 ? 0 : 20)]], 3.4, '#f4fbfb', 0.4); });
  P.shard = (h, seed) => U(() => { begin(7520 + seed); const w = h * 0.3; shape([[-w, 0], [-w * 0.3, -h], [w * 0.5, -h * 0.72], [w, 0]], '#e2f0f2', 5); line([[-w * 0.3, -h], [w * 0.1, 0]], 2.6, '#8fb0b6', 0.5); line([[w * 0.5, -h * 0.72], [w * 0.1, -h * 0.3]], 2.6, '#8fb0b6', 0.5); line([[-w * 0.55, -h * 0.3], [-w * 0.4, -h * 0.62]], 4, '#ffffff', 0.3); });
  // la glace : les reflets des quatre héros (bleutés), qui font le geste d'après
  P.mirror = (H, t, late) => U(() => { begin(7540); const c = G.ctx; foot(60); R4(-300, -372, 600, 360, INK, 4); R4(-284, -356, 568, 328, '#dff0f2', 0);
    const cv = CN.layer(() => { const x = G.ctx; H.forEach((n, i) => M.draw(n, { x: 96 + (3 - i) * 128, y: 316, u: 1.12, flip: true }, M.pose(n, late ? 'cheer' : 'idle', t - 0.6, (t - 0.6) * 13))); x.globalCompositeOperation = 'source-atop'; x.fillStyle = 'rgba(150,200,214,0.5)'; x.fillRect(0, 0, 600, 340); x.globalCompositeOperation = 'source-over'; }, 600, 340);
    c.drawImage(cv, 0, 0, 568, 328, -284, -356, 568, 328); CN.release(cv);
    begin(7541); line([[-240, -90], [-150, -330]], 9, '#ffffff', 0.4); line([[-200, -70], [-140, -230]], 4, '#ffffff', 0.4); line([[150, -60], [250, -320]], 6, '#ffffff', 0.4); R4(-284, -356, 568, 328, null, 4.5); });
  // 5. La Douane
  P.booth = (t) => U(() => { begin(7600); const c = G.ctx; R4(-220, -380, 440, 380, '#f3ead3', 5.5); R4(-200, -362, 400, 54, '#6f6a76', 4); c.fillStyle = '#fbf6ea'; c.font = '600 40px "MelTitre", Georgia, serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('G U I C H E T', 0, -334);
    R4(-170, -290, 340, 200, '#fbf6ea', 4.5); begin(7601); blob(0, -206, 52, 60, '#f3ead3', 4, 26); line([[-22, -208], [-8, -204]], 3.4, INK, 0.3); line([[8, -204], [22, -208]], 3.4, INK, 0.3); line([[-14, -178], [14, -178]], 3.4, INK, 0.4);
    blob(0, -98, 64, 13, '#4a4652', 3.4, 20); line([[-200, -70], [200, -70]], 3, INK, 0.6); });
  P.rope = () => U(() => { begin(7620); const xs = [0, 250, 500, 750]; for (let i = 0; i < 3; i++) { const pts = []; for (let k = 0; k <= 8; k++) { const q = k / 8; pts.push([xs[i] + 250 * q, -112 + 44 * 4 * q * (1 - q)]); } line(pts, 9, INK, 0.5); line(pts, 4.4, C.RED, 0.5); }
    xs.forEach(x => { line([[x, 0], [x, -112]], 10, INK, 0.5); line([[x, 0], [x, -112]], 4.5, '#4a4652', 0.5); blob(x, -120, 13, 13, C.YELLOW, 3.4, 14); blob(x, -2, 26, 7, '#4a4652', 3, 14); }); });
  P.ticket = (k) => U(() => { begin(7640); const c = G.ctx; foot(40); R4(-52, -210, 104, 210, '#f3ead3', 4.5); R4(-36, -192, 72, 56, '#6f6a76', 3.5); c.fillStyle = '#fbf6ea'; c.font = '700 34px "MelTexte", Georgia, serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('N°', 0, -163);
    R4(-22, -116, 44, 12, INK, 0); const l = 16 + 40 * (k || 0); R4(-18, -112, 36, l, '#fbf6ea', 3); if (k > 0.6) { c.fillStyle = INK; c.font = '700 22px "MelTexte", Georgia, serif'; c.fillText('7', 0, -112 + l - 16); } });
  P.stamp = () => U(() => { begin(7660); blob(0, -160, 34, 34, C.RED, 4.5, 20); R4(-15, -136, 30, 76, '#8f6a3f', 4); shape([[-56, -18], [-44, -64], [44, -64], [56, -18]], '#4a4652', 4.5); R4(-60, -18, 120, 18, C.RED, 4); });
  // 6. Salem
  P.table = (t) => U(() => { begin(7700); const w = 1040; shape([[0, 0], [0, -128], [w, -128], [w, 0]], '#fbf6ea', 5); const sc = [[0, -128]]; for (let i = 0; i <= 26; i++) sc.push([i * w / 26, -128 + (i % 2 ? 40 : 28)]); sc.push([w, -128]); shape(sc, '#e9dfc6', 3);
    for (let i = 0; i < 7; i++) { const x = 90 + i * 144; blob(x, -134, 44, 9, '#fbf6ea', 3.4, 18); blob(x, -136, 26, 5, null, 2, 14); if (i % 2 === 0) { R4(x + 58, -196, 12, 64, '#f3ead3', 3); const f = 1 + 0.2 * S(t * 11 + i * 2); shape([[x + 56, -198], [x + 64, -198 - 30 * f], [x + 72, -198]], C.YELLOW, 3); } else { shape([[x + 52, -128], [x + 56, -160], [x + 76, -160], [x + 80, -128]], C.RED, 3); } } });
  P.chair = (seed) => U(() => { begin(7720 + seed); shape([[-34, 0], [-34, -250], [0, -276], [34, -250], [34, 0]], '#2f2b36', 4.5); R4(-20, -224, 40, 90, '#45424d', 3); });
  P.lastDoor = (eye, lx) => U(() => { begin(7740); R4(-128, -452, 256, 452, INK, 4); R4(-112, -436, 224, 436, '#2f2b36', 0); R4(-112, -436, 224, 436, null, 4.5, true); R4(-86, -230, 172, 196, null, 3.4); dot(84, -220, 9);
    rays(0, -330, 50, 78, 92, 14, C.YELLOW, C.RED, 3, 0); blob(0, -330, 50, 50, '#1d1a23', 4, 26); almond(0, -330, 40, 22, '#d8392b', { open: eye, slit: 1, lx: lx || 0, lw: 0.9 }); });
  P.blackSun = (t) => U(() => { begin(7760); shape([[-14, 0], [14, 0], [10, -300], [-10, -300]], '#e9dfc6', 4); const cy = -430, r = 138; rays(0, cy, r * 0.96, r * 1.36, r * 1.62, 20, '#8f2f25', '#5a2733', 4, t * 0.12); blob(0, cy, r, r, '#1d1a23', 5, 44); });

  // ---------------------------------------------------------------- le nouvel étage : ses découpes (page de droite), avec leur ordre d'apparition
  // rend [{ x, z, h, d (retard), draw, o, y }] ; b = le temps depuis le « détail qui s'anime » (T.beat)
  function props(theme, t, b) {
    const L = [], add = (x, z, h, d, draw, o) => L.push(Object.assign({ x, z, h, d, draw }, o || {}));
    if (theme === 1) {
      add(160, 800, 150, 0.0, () => P.wheat(1240, 1, t)); add(60, 610, 150, 0.12, () => P.wheat(640, 2, t)); add(820, 560, 150, 0.2, () => P.wheat(600, 3, t));
      add(1010, 700, 980, 0.34, () => at(0, 0, 0, 1.4, () => { P.ladder(); at(0, -640, 0, 1, () => P.cloudTop()); }), { pl: [-224, 224], pn: 5 });
      [250, 440, 630, 820, 1010, 1200].forEach((x, i) => add(x, 250, 60, 0.5 + 0.06 * i, () => at(0, 0, 0, 2.3, () => P.shoes(14 * K.beat(b, 0.05 + 0.09 * i, 0.3)))));
      add(120, 360, 150, 0.44, () => P.wheat(300, 4, t));
    }
    if (theme === 2) {
      const look = -ss(0.5, 0.9, b);
      add(330, 700, 450, 0.1, () => P.triangle(1.2, ss(0.0, 0.25, b), look), { pl: [-152, 152], pn: 3 }); add(800, 800, 640, 0.0, () => P.triangle(1.7, ss(0.2, 0.5, b), look, true), { pl: [-212, 212], pn: 4 }); add(1240, 640, 400, 0.2, () => P.triangle(1.05, ss(0.4, 0.65, b), look), { pl: [-134, 134], pn: 3 });
      [[120, 500, 300], [570, 540, 400], [640, 330, 200], [1030, 480, 330], [1390, 400, 260], [300, 280, 170], [1150, 250, 190], [880, 220, 130], [130, 240, 110], [1400, 200, 120]].forEach((q, i) => add(q[0], q[1], q[2], 0.3 + 0.07 * i, () => P.star(q[2], i, t)));
    }
    if (theme === 3) {
      add(60, 820, 150, 0.0, () => P.hedge(560, 1)); add(700, 820, 150, 0.06, () => P.hedge(700, 2)); add(240, 600, 150, 0.14, () => P.hedge(420, 3)); add(1000, 600, 150, 0.2, () => P.hedge(400, 4));
      add(60, 330, 150, 0.3, () => P.hedge(380, 5)); add(1060, 300, 150, 0.36, () => P.hedge(340, 6));
      add(800, 640, 330, 0.26, () => P.topiary(1)); add(1300, 440, 300, 0.42, () => P.topiary(0));
      const cut = b > 0.62 ? 1 : 0;
      add(640, 400, 270, 0.5, () => { P.flower(cut, t); if (cut) { const q = b - 0.62, y = Math.min(0, -252 + 900 * q * q - 150 * q); if (y < -6) head(4 + 80 * q, y, q * 9); else head(4 + 80 * 0.6, -8, 5.4); } });
      add(770, 395, 340, 0.6, () => P.shears(1 - K.hump(b, 0.5, 0.62, 0.7, 1.0)), { o: 3 });
    }
    if (theme === 4) {
      add(0, 840, 110, 0.0, () => P.glassWave(760, 1)); add(740, 840, 110, 0.05, () => P.glassWave(700, 2)); add(760, 640, 110, 0.14, () => P.glassWave(640, 3)); add(840, 260, 110, 0.5, () => P.glassWave(480, 4));
      add(400, 520, 380, 0.22, () => P.mirror(I.HEROES, t, b > 0.95 && b < 1.75));
      [[1240, 600, 380], [820, 700, 250], [1390, 420, 230], [960, 420, 190], [1130, 330, 130]].forEach((q, i) => add(q[0], q[1], q[2], 0.28 + 0.08 * i, () => P.shard(q[2], i)));
    }
    if (theme === 5) {
      add(880, 600, 380, 0.0, () => P.booth(t)); add(330, 430, 130, 0.2, () => P.rope()); add(300, 700, 210, 0.12, () => P.ticket(ss(0.9, 1.3, b)));
      const sl = b < 0.3 ? -150 * E.out2(clamp(b / 0.3, 0, 1)) : b < 0.42 ? -150 * (1 - E.in3((b - 0.3) / 0.12)) : -14 * ss(0.5, 0.9, b);
      add(1290, 380, 260, 0.34, () => at(0, sl * 1.3, 0, 1.3, () => P.stamp()), { o: 3 });
    }
    if (theme === 6) {
      add(430, 870, 660, 0.0, () => P.blackSun(t), { pl: [-236, 236], pn: 3 }); add(1300, 800, 460, 0.12, () => P.lastDoor(ss(0.1, 0.4, b), -0.9 * ss(0.6, 0.9, b)), { pl: [-136, 136], pn: 2 });
      [330, 500, 670, 840, 1010].forEach((x, i) => add(x, 560, 280, 0.2 + 0.05 * i, () => P.chair(i)));
      add(200, 440, 200, 0.5, () => P.table(t));
      add(1090, 640, 350, 0.62, () => D.cardCut('melchisedech', 0.42, 0), { o: 2 });
    }
    return L;
  }
  // ce qui est tracé à plat sur la page de droite par le « détail » (le tampon de la Douane)
  function mark(theme, b) {
    if (theme === 5 && b > 0.42) U(() => { const c = G.ctx; c.save(); c.translate(1290, PD - 372); c.rotate(-0.2); c.scale(1.5, 1.5); c.globalAlpha = 0.9; begin(7680); ring(0, 0, 74, 62, C.RED, 0); c.fillStyle = C.RED; c.font = '700 44px "MelTexte", Georgia, serif'; c.textAlign = 'center'; c.textBaseline = 'middle'; c.fillText('ADMIS', 0, 2); c.restore(); });
  }

  // ---------------------------------------------------------------- la page qui tourne : une feuille souple, en bandes, autour de la gouttière
  // th de 0 (à plat à droite) à π (à plat à gauche) ; front = l'image de l'ancienne page de droite, back = celle de la nouvelle page de gauche
  function leaf(th, front, back) {
    const c = G.ctx, N = 16, w = PW / N, curl = 0.62 * S(th), pts = [[0, 0]], ang = [];
    for (let i = 0; i < N; i++) { const u = (i + 0.5) / N, a = clamp(th + curl * (u - 0.45), 0, Math.PI); ang.push(a); const p = pts[i]; pts.push([p[0] + w * Co(a), p[1] + w * S(a)]); }
    const idx = ang.map((a, i) => i).sort((i, j) => { const ki = -V.kx * (pts[i][0] + pts[i + 1][0]) - V.ky * (pts[i][1] + pts[i + 1][1]), kj = -V.kx * (pts[j][0] + pts[j + 1][0]) - V.ky * (pts[j][1] + pts[j + 1][1]); return kj - ki; });
    for (const i of idx) {
      const a = ang[i], nv = -S(a) * V.kx + Co(a) * V.ky, fr = nv > 0, p = fr ? pts[i] : pts[i + 1], O = P3(p[0], p[1], PD), sg = fr ? 1 : -1;
      c.save(); c.transform(sg * Co(a), -sg * S(a), -V.kx, V.ky, O[0], O[1]);
      c.drawImage(fr ? front : back, fr ? i * w : PW - (i + 1) * w, 0, w, PD, -0.6, 0, w + 1.2, PD);
      const sh = fr ? 0.34 * S(a) : 0.2 * S(a) + 0.04; c.fillStyle = 'rgba(21,19,26,' + sh.toFixed(3) + ')'; c.fillRect(-0.6, 0, w + 1.2, PD);
      c.restore();
    }
    // les bords de la feuille, à l'encre
    U(() => { begin(7900); const near = pts.map(p => P3(p[0], p[1], 0)), far = pts.map(p => P3(p[0], p[1], PD)); CN.withAmp(0.6, () => { line(near, 4.5, INK); line(far, 4.5, INK); line([near[N], far[N]], 4.5, INK); }); });
  }
  // l'ombre de la feuille sur les pages
  function leafShadow(th) {
    const c = G.ctx, a = 0.08 + 0.26 * S(th);
    if (th < HALF) plane([0, 0, PD], [1, 0, 0], [0, 0, -1], () => { const x1 = PW * Co(th) + 90; const g = c.createLinearGradient(0, 0, x1, 0); g.addColorStop(0, 'rgba(21,19,26,' + a + ')'); g.addColorStop(0.8, 'rgba(21,19,26,' + a * 0.7 + ')'); g.addColorStop(1, 'rgba(21,19,26,0)'); c.fillStyle = g; c.fillRect(0, 0, Math.min(PW, x1), PD); });
    else plane([-PW, 0, PD], [1, 0, 0], [0, 0, -1], () => { const x0 = PW + PW * Co(th) - 90; const g = c.createLinearGradient(PW, 0, x0, 0); g.addColorStop(0, 'rgba(21,19,26,' + a + ')'); g.addColorStop(0.8, 'rgba(21,19,26,' + a * 0.7 + ')'); g.addColorStop(1, 'rgba(21,19,26,0)'); c.fillStyle = g; c.fillRect(Math.max(0, x0), 0, PW - Math.max(0, x0), PD); });
  }

  // ---------------------------------------------------------------- le cartouche : le numéro de l'étage et son nom (repère de l'écran)
  function caption(c, t, floor, theme) {
    const k = K.pop(t, T.title, 0.42); if (k <= 0.01) return; const out = 1 - ss(T.out - 0.1, T.out + 0.25, t);
    const name = NAMES[theme].toUpperCase(), cx = 960, cy = 936;
    G.ctx = c; c.save(); c.globalAlpha = out; c.translate(cx, cy + (1 - k) * 60); c.scale(0.6 + 0.4 * k, 0.6 + 0.4 * k);
    U(() => {
      c.font = '600 76px "MelTitre", Georgia, serif'; const tw = c.measureText(name).width + (name.length - 1) * 7, w = Math.max(560, tw + 250), h = 132;
      c.fillStyle = 'rgba(21,19,26,0.22)'; c.fillRect(-w / 2 + 12, -h / 2 + 16, w, h);
      begin(7950); shape([[-w / 2, -h / 2], [w / 2, -h / 2], [w / 2 + 34, 0], [w / 2, h / 2], [-w / 2, h / 2], [-w / 2 - 34, 0]], theme === 6 ? '#2f2b36' : '#fbf6ea', 6);
      shape([[-w / 2 + 14, -h / 2 + 12], [w / 2 - 14, -h / 2 + 12], [w / 2 + 14, 0], [w / 2 - 14, h / 2 - 12], [-w / 2 + 14, h / 2 - 12], [-w / 2 - 14, 0]], null, 2.4, true, theme === 6 ? C.RED : C.RED);
      // la pastille du numéro, à cheval sur le bord gauche
      const px = -w / 2 + 78; begin(7951); blob(px, 0, 58, 58, C.RED, 6, 30); blob(px, 0, 46, 46, null, 2.4, 26);
      K.num(ROMAN[floor] || String(floor), px, -4, 60, { fill: '#fbf6ea', lw: 0, body: true, weight: '700' });
      // le nom, lettre à lettre
      const x0 = px + 76 + (w / 2 - 30 - (px + 76) - tw) / 2; let x = x0; c.textAlign = 'left'; c.textBaseline = 'middle'; c.fillStyle = theme === 6 ? '#fbf6ea' : INK;
      for (let i = 0; i < name.length; i++) { const kk = clamp((t - T.title - 0.16 - i * 0.022) / 0.14, 0, 1); c.globalAlpha = out * kk; c.fillText(name[i], x, 4 - (1 - E.out3(kk)) * 14); x += c.measureText(name[i]).width + 7; }
    });
    c.restore();
  }

  // les plumes du gardien, à plat sur l'ancienne page de droite (repère de l'image de la page)
  function feathers() { U(() => { begin(7850); [[1010, 560, 0.4, 60], [1330, 610, -0.7, 52], [1080, 760, 1.2, 46], [1370, 420, 0.2, 56], [960, 700, -0.3, 40], [1290, 760, 2.1, 44]].forEach(q => CN.feather(q[0], q[1], q[2], q[3], '#fbf6ea')); }); }

  // ---------------------------------------------------------------- le film
  window.FILMS = window.FILMS || {};
  window.FILMS.passage = { dur: T.end, fps: 24, draw(c, t, opt) {
    opt = opt || {}; I.setParty(opt); const H = I.HEROES, theme = clamp(Math.round(+opt.theme || 2), 1, 6), floor = Math.max(1, Math.round(+opt.floor || (theme === 6 ? 3 : 2)));
    G.amp = 2.0; G.step = 16; G.lwk = 1.36; G.ctx = c; G.u = 1;
    const push = ss(T.title - 0.4, T.out, t), turn = K.hump(t, T.fold - 0.2, T.lift + 0.5, T.land - 0.4, T.land + 0.5);
    V.kx = lerp(-0.26, -0.2, push); V.ky = lerp(0.5, 0.44, push);
    const go = ss(T.run - 0.2, T.fold - 0.3, t) * (1 - ss(T.fold - 0.2, T.lift + 0.2, t));
    const cam = { x: lerp(lerp(-30, 250, go), 185, push), y: lerp(60, 100, push) + 430 * turn, z: 430, zoom: lerp(lerp(0.565, 0.66, go), 0.715, push) * (1 - 0.2 * turn) };
    const sh = CN.shake(t - T.land, 5, 0.25); cam.sx = sh[0]; cam.sy = sh[1];
    if (theme === 5) { const s2 = CN.shake(t - T.beat - 0.42, 9, 0.3); cam.sx += s2[0]; cam.sy += s2[1]; }
    Bk.land(c, cam, {});
    const sp = [], old = t < T.lift, turning = t >= T.lift && t < T.land, neu = t >= T.land;
    const th = turning ? E.io2(seg(t, T.lift, T.land)) * Math.PI : 0, b = t - T.beat;
    const fold = ss(T.fold, T.lift, t), flop = D.flop(fold);

    // ------------------------------------------------ l'ancienne double page
    if (old) {
      for (let i = 0; i < 6; i++) {
        sp.push({ where: 'L', x: PW - i * 250, z: 990, h: D.BH, o: -1, pleat: HALF * ss(0, 0.9, fold), pw: [0, 250], draw: () => panel(0, i * 250, i * 250 + 250) });
        sp.push({ where: 'R', x: i * 250, z: 990, h: D.BH, o: -1, pleat: HALF * ss(0.1, 1, fold), pw: [0, 250], draw: () => panel(0, 1500 + i * 250, 1750 + i * 250) });
      }
      for (let i = 0; i < 3; i++) {
        sp.push({ where: 'L', x: PW - i * 500, z: 740, h: 110, tip: -flop, draw: () => D.clouds(500, 3 + i, 0) });
        sp.push({ where: 'R', x: i * 500, z: 740, h: 110, tip: -flop, draw: () => D.clouds(500, 7 + i, 0) });
      }
      // la Porte : elle s'ouvre, sa lumière bat à chaque héros qui la passe
      const open = E.out3(seg(t, T.open, T.open + 0.5)) * (1 - ss(T.fold - 0.25, T.fold, t));
      let pulse = 0; H.forEach((n, i) => { pulse = Math.max(pulse, K.beat(t, arrive(i) - 0.06, 0.3)); });
      sp.push({ where: 'R', x: DOOR.x, z: DOOR.z, h: DOOR.h, tip: -flop, draw: () => U(() => {
        if (open > 0.05 && fold < 0.05) { const cc = G.ctx; cc.save(); cc.globalAlpha = 0.5 * open + 0.4 * pulse; begin(7800); rays(0, -DOOR.h * 0.5, DOOR.h * 0.5, DOOR.h * (0.78 + 0.14 * pulse), DOOR.h * (0.9 + 0.2 * pulse), 18, '#fff3c4', C.YELLOW, 0, t * 0.5); cc.restore(); }
        K.door(0, 0, DOOR.h, { open: open, glow: open });
      }) });
      // le gardien de la Porte : sa carte est tombée, face contre la page
      sp.push({ where: 'A', z: 1e6, draw: () => plane([0, 0, PD], [1, 0, 0], [0, 0, -1], feathers) });
      sp.push({ where: 'R', x: 1190, z: 330, h: 330, tip: -HALF, draw: () => D.cardBack(0.4) });
      // les héros : debout sur leur pli, puis ils courent et sautent dans la Porte
      H.forEach((n, i) => {
        const t0 = T.run + (3 - i) * T.gap, x0 = -HXS[i], xs = DOOR.x - 210, tr = (xs - x0) / 2500, t1 = t0 + tr, t2 = t1 + 0.36;
        if (t < t0) sp.push({ where: 'L', x: HXS[i], z: HZ, h: 150, o: i, tip: 0, draw: () => { I.tab(n, HU); A.shadow(0, 4, 70, 0.14); M.draw(n, { x: 0, y: 0, u: HU }, M.pose(n, t > T.open + 0.25 ? 'cheer' : 'idle', t, t > T.open + 0.25 ? (t - T.open) * 13 : i * 2)); } });
        else if (t < t2) {
          const kr = clamp((t - t0) / tr, 0, 1), kl = clamp((t - t1) / 0.36, 0, 1), x = lerp(x0, xs, kr) + (DOOR.x - xs) * E.in2(kl), z = lerp(HZ, DOOR.z - 30, kr), y = 190 * E.arc(kl) * 0.9 + 60 * kl, sc = lerp(1, 0.55, E.in2(kl));
          sp.push({ where: 'W', x: x, y: y, z: z, h: 150, o: 5 + i, draw: () => { if (kl <= 0) A.shadow(0, 4, 70, 0.14); M.draw(n, { x: 0, y: 0, u: HU * sc, alpha: 1 - ss(0.72, 1, kl) }, M.pose(n, kl > 0 ? 'fly' : 'run', t, (t - t0) * 22)); } });
        }
      });
    }
    // ------------------------------------------------ la nouvelle double page (dessous pendant que la page tourne, puis seule)
    if (!old) {
      sp.push({ where: 'A', z: 1e6, draw: () => plane([0, 0, PD], [1, 0, 0], [0, 0, -1], () => { ground(theme, t); mark(theme, b); }) });
      const tp = t - T.pop;
      for (let i = 0; i < 6; i++) {
        const kL = E.out3(seg(t, T.sky + 0.06 * i, T.sky + 0.06 * i + 0.4)), kR = E.out3(seg(t, T.sky + 0.06 * i, T.sky + 0.06 * i + 0.4));
        if (neu) sp.push({ where: 'L', x: PW - (5 - i) * 250, z: 990, h: D.BH, o: -1, pleat: HALF * (1 - kL), pw: [0, 250], draw: () => panel(theme, (5 - i) * 250, (5 - i) * 250 + 250) });
        if (neu) sp.push({ where: 'R', x: i * 250, z: 990, h: D.BH, o: -1, pleat: HALF * (1 - kR), pw: [0, 250], draw: () => panel(theme, 1500 + i * 250, 1750 + i * 250) });
      }
      props(theme, t, b).forEach(q => { const up = neu ? spring(tp - q.d) : 0; if (q.pl) sp.push({ where: 'R', x: q.x, z: q.z, h: q.h, o: q.o || 0, pleat: Math.max(0, HALF * (1 - up)), pw: q.pl, pn: q.pn || 3, draw: q.draw }); else sp.push({ where: 'R', x: q.x, z: q.z, h: q.h, o: q.o || 0, tip: -HALF * (1 - up), draw: q.draw }); });
      if (neu) H.forEach((n, i) => {
        const t0 = T.heroes + i * 0.16, d = t - t0, up = spring(d), bt = b - 0.1 * i;
        let kind = d < 0.55 ? 'cheer' : 'look'; if (theme === 6 && b > 0.5) kind = 'ready'; else if (theme === 4 && b > 0.15) kind = b < 0.9 ? 'cheer' : 'idle'; else if (b > 1.0 && theme !== 6) kind = 'idle';
        sp.push({ where: 'L', x: HXS[i], z: HZ, h: 150, o: i, tip: -HALF * (1 - up), draw: () => { I.tab(n, HU); A.shadow(0, 4, 70, 0.14 * clamp(up, 0, 1)); M.draw(n, { x: 0, y: 0, u: HU }, d <= 0 ? M.pose(n, 'idle', 0, i * 2) : M.pose(n, kind, t, d * 13)); } });
      });
    }
    let front = null, back = null;
    if (turning) {
      front = CN.layer(() => { const x = G.ctx; x.drawImage(Bk.pageStill('R'), 0, 0); U(() => {
        for (let i = 0; i < 3; i++) { x.save(); x.translate(i * 500, PD - 740); D.clouds(500, 7 + i, 0); x.restore(); }
        x.save(); x.translate(DOOR.x, PD - DOOR.z); K.door(0, 0, DOOR.h, { open: 0, glow: 0 }); x.restore();
        feathers(); x.save(); x.translate(1190, PD - 330); D.cardBack(0.4); x.restore(); }); }, PW, PD);
      back = CN.layer(() => { const x = G.ctx; x.drawImage(Bk.pageStill('L'), 0, 0); U(() => H.forEach((n, i) => { x.save(); x.translate(PW - HXS[i], PD - HZ); I.tab(n, HU); M.draw(n, { x: 0, y: 0, u: HU }, M.pose(n, 'idle', 0, i * 2)); x.restore(); })); }, PW, PD);
    }
    Bk.draw(c, cam, { th: 0, sprites: sp, eye: 0, behind: () => Bk.tufts(cam, {}), front: () => { if (turning) { leafShadow(th); leaf(th, front, back); } } });
    if (front) CN.release(front); if (back) CN.release(back);
    V.kx = 0; V.ky = 0;
    if (theme === 6) CN.flash(c, '#15131a', 0.22 * ss(T.land, T.land + 1.2, t));
    caption(c, t, floor, theme);
    CN.flash(c, '#f1e7cf', 1 - ss(0.0, 0.35, t));
    CN.flash(c, '#f1e7cf', ss(T.out, T.end - 0.05, t));
    CN.finish(c);
  } };
  // l'instant où le héros de la place i passe la Porte
  function arrive(i) { const t0 = T.run + (3 - i) * T.gap, tr = (DOOR.x - 210 + HXS[i]) / 2500; return t0 + tr + 0.36; }
  Pa.arrive = arrive;
  // pour le son (son_passage.py) : les retards des découpes de chaque lieu, les heures où chaque place part et passe la Porte
  Pa.delays = theme => props(theme, 0, -1).map(q => +q.d.toFixed(3));
  Pa.times = () => ({ T, leave: [0, 1, 2, 3].map(i => +(T.run + (3 - i) * T.gap).toFixed(3)), arrive: [0, 1, 2, 3].map(i => +arrive(i).toFixed(3)) });
})();
