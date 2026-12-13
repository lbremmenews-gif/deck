// Le grand livre animé : le monde du jeu est un livre en relief, posé sur la Terre.
// Repère du monde : x vers la droite (la gouttière du livre est en x = 0), y vers le haut (0 = le dessus des pages),
// z vers le fond (0 = le bord avant des pages). Un héros fait 150 de haut, une page 1500 de long sur 1000 de profondeur.
// Vue cavalière (CN.V.kx, CN.V.ky) : à (0, 0) on voit la scène de face, comme une scène de théâtre ; quand ky monte, la caméra s'élève.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, V = CN.V, A = CN.A, INK = C.INK;
  const { shape, blob, line, at, begin, P3, hash, clamp, lerp, E, TAU, mixc, ell, almond, rays, ring } = CN;
  const Bk = CN.Bk = { PW: 1500, PD: 1000, TH: 90, COV: 16, RIM: 24, ZFAR: 5200 };
  const PW = Bk.PW, PD = Bk.PD, TH = Bk.TH, COV = Bk.COV, RIM = Bk.RIM, YE = Bk.YE = -(TH + COV);
  const PAGE = '#f3ead3', EDGE = '#e9dfc6', COVER = C.BLUE, GOLD = C.YELLOW;
  const pr = p => P3(p[0], p[1], p[2]);
  function poly(pts, fill, lw, stroke) { const u = G.u; G.u = 1; shape(pts.map(pr), fill, lw, true, stroke); G.u = u; }
  function seg(pts, lw, col, amp) { const u = G.u; G.u = 1; line(pts.map(pr), lw, col, amp); G.u = u; }
  Bk.poly = poly; Bk.seg = seg;
  // un point du demi-livre de droite, tourné de th autour de la gouttière : d le long de la page, z en profondeur, h au-dessus de la page
  const R = Bk.R = (th, d, z, h) => [d * Math.cos(th) - (h || 0) * Math.sin(th), d * Math.sin(th) + (h || 0) * Math.cos(th), z];
  const ss = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  Bk.ss = ss;

  // ---------------------------------------------------------------- caméra
  Bk.camera = function (c, cam, fn) { const p = P3(cam.x || 0, cam.y || 0, cam.z || 0), zo = cam.zoom || 1; c.save(); c.translate(CN.W / 2 + (cam.sx || 0), CN.H / 2 + (cam.sy || 0)); if (cam.rot) c.rotate(cam.rot); c.scale(zo, zo); c.translate(-p[0], -p[1]); try { fn(); } finally { c.restore(); } };
  // où tombe à l'écran un point du monde
  Bk.screen = function (cam, x, y, z) { const p = P3(cam.x || 0, cam.y || 0, cam.z || 0), q = P3(x, y, z), zo = cam.zoom || 1; return [(q[0] - p[0]) * zo + CN.W / 2 + (cam.sx || 0), (q[1] - p[1]) * zo + CN.H / 2 + (cam.sy || 0)]; };

  // ---------------------------------------------------------------- la Terre et le ciel
  // o.colour (0 : une page blanche, quelques traits d'encre ; 1 : l'ocre et le vert sont revenus), o.wipe (x du monde jusqu'où la couleur est revenue), o.sky
  Bk.land = function (c, cam, o) {
    o = o || {}; const zo = cam.zoom || 1, p = P3(cam.x || 0, cam.y || 0, cam.z || 0), col = o.colour || 0;
    CN.paper(c, o.sky);
    const sy = y => (y - p[1]) * zo + CN.H / 2 + (cam.sy || 0), sx = x => (x - p[0]) * zo + CN.W / 2 + (cam.sx || 0);
    const hy = sy(P3(0, YE, Bk.ZFAR)[1]);
    const hill = x => 46 * Math.sin(x / 760) + 26 * Math.sin(x / 330 + 1.3) + 12 * Math.sin(x / 141 + 0.4);
    if (hy < CN.H + 80) {
      const pts = []; for (let X = -60; X <= CN.W + 60; X += 48) { const wx = (X - CN.W / 2 - (cam.sx || 0)) / zo + p[0] - V.kx * Bk.ZFAR; pts.push([X, hy - hill(wx) * zo]); }
      const u = G.u; G.u = 1; const o2 = G.ctx; G.ctx = c;
      if (col > 0.01) { c.save(); c.globalAlpha = col; begin(801); CN.withAmp(0, () => shape(pts.concat([[CN.W + 60, CN.H + 60], [-60, CN.H + 60]]), mixc('#ecd9a0', '#e3b54a', 0.75), 0)); c.restore(); }
      begin(802); line(pts, 4.5, INK, 1.6);
      G.ctx = o2; G.u = u;
    } else if (col > 0.01) { c.save(); c.globalAlpha = col; c.fillStyle = mixc('#ecd9a0', '#e3b54a', 0.75); c.fillRect(0, 0, CN.W, CN.H); c.restore(); }
  };
  // les touffes d'herbe et les cailloux du sol (dans le repère de la caméra). o.colour : les touffes verdissent
  Bk.tufts = function (cam, o) {
    o = o || {}; const zo = cam.zoom || 1, col = o.colour || 0, c = G.ctx, u0 = G.u; G.u = 1;
    for (let i = -16; i <= 16; i++) for (let j = -4; j <= 15; j++) {
      const x = i * 270 + (hash(i, j, 1) - 0.5) * 190, z = j * 250 + (hash(i, j, 2) - 0.5) * 170;
      if (x > -PW - 110 && x < 110 + (o.open === false ? 0 : PW) && z > -90 && z < PD + 90) continue;   // sous le livre
      const s = Bk.screen(cam, x, YE, z); if (s[0] < -60 || s[0] > CN.W + 60 || s[1] < -60 || s[1] > CN.H + 60) continue;
      const q = P3(x, YE, z), kind = hash(i, j, 3), h = 15 + 12 * hash(i, j, 4);
      c.save(); c.translate(q[0], q[1]); begin(900 + ((i + 20) * 31 + j + 6));
      if (kind < 0.72) {
        const g = clamp(col * 1.6 - hash(i, j, 5) * 0.6, 0, 1);
        if (g > 0.02) { const k = E.back(g); shape([[-9, 0], [-5, -h * 0.9 * k], [-1, 0]], C.GREEN, 2.6); shape([[-3, 0], [2, -h * 1.35 * k], [7, 0]], C.GREEN, 2.6); shape([[5, 0], [10, -h * 0.8 * k], [13, 0]], C.GREEN, 2.6); }
        else { line([[-6, 0], [-9, -h * 0.7]], 2.6, INK, 0.5); line([[0, 0], [1, -h]], 2.6, INK, 0.5); line([[6, 0], [10, -h * 0.6]], 2.6, INK, 0.5); }
      } else if (kind < 0.9) blob(0, -4, 11 + 6 * hash(i, j, 6), 5, col > 0.5 ? '#cfc2a2' : null, 2.6, 12);
      else { line([[-16, 0], [-6, -2], [6, 1], [18, -1]], 2.2, INK, 0.6); }
      c.restore();
    }
    G.u = u0;
  };

  // ---------------------------------------------------------------- les images fixes : pages, couverture
  function scribbles(x0, x1, y, seed, lw) { let x = x0; let i = 0; while (x < x1 - 30) { const w = 34 + hash(seed, i, 1) * 96, e = Math.min(x1, x + w); line([[x, y + (hash(seed, i, 2) - 0.5) * 3], [(x + e) / 2, y + (hash(seed, i, 3) - 0.5) * 4], [e, y + (hash(seed, i, 4) - 0.5) * 3]], lw || 3, '#3a3540', 0.9); x = e + 20 + hash(seed, i, 5) * 16; i++; } }
  // une page vue de dessus : x de la tranche (0) vers la gouttière (PW) pour la page de gauche, l'inverse à droite ; y du fond (0) vers l'avant (PD)
  Bk.pageStill = function (side) {
    return CN.still('page' + side, PW, PD, x => {
      const L = side === 'L', u = G.u; G.u = 1; x.fillStyle = PAGE; x.fillRect(0, 0, PW, PD);
      begin(L ? 610 : 640);
      // l'image de la page : le sol où se tiennent les découpes (ocre côté héros, nuage côté Paradis)
      if (L) { shape([[70, 240], [420, 205], [800, 232], [1180, 200], [1500, 222], [1500, 850], [1100, 868], [640, 846], [240, 872], [70, 846]], '#e3b54a', 5); CN.hatch(160, 420, 1380, 440, 26, 30, 0.5, 2.4); CN.hatch(220, 660, 1420, 690, 24, 30, 0.5, 2.4); }
      else { const pts = [[0, 222]]; for (let i = 0; i <= 12; i++) pts.push([i * 118, 205 + (i % 2) * 26]); pts.push([1430, 240], [1430, 850]); for (let i = 12; i >= 0; i--) pts.push([i * 118, 850 + (i % 2) * 24]); pts.push([0, 846]); shape(pts, '#fbf6ea', 5); for (let i = 0; i < 9; i++) { const cx = 150 + (i % 3) * 430 + (hash(i, 7, 1) - 0.5) * 120, cy = 330 + Math.floor(i / 3) * 190; line([[cx - 60, cy], [cx - 30, cy - 18], [cx, cy], [cx + 30, cy - 18], [cx + 60, cy]], 2.6, '#a9a091', 0.8); } }
      // les lignes du texte, sous l'image et au-dessus
      for (let j = 0; j < 3; j++) scribbles(L ? 110 : 60, L ? 1440 : 1390, 900 + j * 34, (L ? 11 : 29) + j);
      for (let j = 0; j < 3; j++) scribbles(L ? 110 : 60, L ? 1440 : 1390, 66 + j * 40, (L ? 51 : 77) + j);
      // la marge rouge, côté tranche, et l'ombre de la gouttière
      line(L ? [[78, 20], [80, PD - 20]] : [[PW - 78, 20], [PW - 80, PD - 20]], 3, C.RED, 0.8);
      const g = x.createLinearGradient(L ? PW - 90 : 90, 0, L ? PW : 0, 0); g.addColorStop(0, 'rgba(21,19,26,0)'); g.addColorStop(1, 'rgba(21,19,26,0.22)'); x.fillStyle = g; x.fillRect(L ? PW - 90 : 0, 0, 90, PD);
      G.u = u;
    });
  };
  // la couverture, vue de dessus : x de la tranche (0) vers le dos, y du fond vers l'avant. Sans l'œil, qui est vivant.
  const CW = PW + RIM, CH = PD + 2 * RIM;
  Bk.coverStill = function () {
    return CN.still('couverture', CW, CH, x => {
      const u = G.u; G.u = 1; x.fillStyle = COVER; x.fillRect(0, 0, CW, CH); begin(660);
      line([[52, 52], [CW - 40, 52], [CW - 40, CH - 52], [52, CH - 52], [52, 52]], 9, GOLD, 1.2);
      line([[76, 76], [CW - 64, 76], [CW - 64, CH - 76], [76, CH - 76], [76, 76]], 3.5, GOLD, 1);
      [[0, 0, 1, 1], [CW, 0, -1, 1], [CW, CH, -1, -1], [0, CH, 1, -1]].forEach(q => { shape([[q[0], q[1]], [q[0] + q[2] * 170, q[1]], [q[0], q[1] + q[3] * 170]], GOLD, 6); blob(q[0] + q[2] * 48, q[1] + q[3] * 48, 13, 13, C.RED, 4, 14); });
      const cx = CW / 2, cy = 450;
      rays(cx, cy, 236, 286, 318, 24, GOLD, C.RED, 5, 0);
      ring(cx, cy, 240, 206, GOLD, 6); blob(cx, cy, 206, 206, '#23407a', 5, 50);
      // le titre
      x.font = 'bold 112px Georgia, "DejaVu Serif", serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; const label = 'MELCHISEDEC'.split('').join(' ');
      x.lineJoin = 'round'; x.lineWidth = 12; x.strokeStyle = INK; x.strokeText(label, cx, 880); x.fillStyle = GOLD; x.fillText(label, cx, 880);
      G.u = u;
    });
  };
  // l'œil de la couverture (au milieu du soleil) : open de 0 à 1, regard lx, ly
  Bk.coverEye = function (open, lx, ly) { begin(690); almond(CW / 2, 450, 150, 80, '#d8392b', { open: open, slit: 1, lashes: 1, lx: lx || 0, ly: ly || 0, lw: 0.9, white: C.CREAM }); };

  // ---------------------------------------------------------------- les deux moitiés du livre
  const plane = CN.plane;
  function leftHalf() {
    const c = G.ctx;
    begin(700);
    // le carton de couverture, plus large que les pages
    if (V.ky > 0.01) poly([[-PW - RIM, -TH, -RIM], [0, -TH, -RIM], [0, -TH, PD + RIM], [-PW - RIM, -TH, PD + RIM]], COVER, 4);
    if (V.kx < -0.01) poly([[-PW - RIM, -TH, -RIM], [-PW - RIM, -TH, PD + RIM], [-PW - RIM, YE, PD + RIM], [-PW - RIM, YE, -RIM]], '#23407a', 4);
    poly([[-PW - RIM, -TH, -RIM], [0, -TH, -RIM], [0, YE, -RIM], [-PW - RIM, YE, -RIM]], COVER, 4);
    // le bloc des pages : la tranche de gauche, la tranche de devant
    begin(710);
    if (V.kx < -0.01) { poly([[-PW, 0, 0], [-PW, 0, PD], [-PW, -TH, PD], [-PW, -TH, 0]], '#ddd2b6', 4); for (let i = 1; i < 5; i++) seg([[-PW, -TH * i / 5, 8], [-PW, -TH * i / 5, PD - 8]], 1.6, '#aba086', 0.6); }
    poly([[-PW, 0, 0], [0, 0, 0], [0, -TH, 0], [-PW, -TH, 0]], EDGE, 4);
    for (let i = 1; i < 5; i++) seg([[-PW + 8, -TH * i / 5, 0], [-6, -TH * i / 5, 0]], 1.6, '#aba086', 0.6);
    // le dessus : la page
    if (V.ky > 0.01) { plane([-PW, 0, PD], [1, 0, 0], [0, 0, -1], () => c.drawImage(Bk.pageStill('L'), 0, 0)); begin(720); poly([[-PW, 0, 0], [0, 0, 0], [0, 0, PD], [-PW, 0, PD]], null, 4); }
  }
  // la moitié de droite, tournée de th (0 : à plat, ouverte ; π : rabattue sur la gauche, le livre est fermé)
  function rightHalf(th, part, o) {
    const c = G.ctx, e1 = [Math.cos(th), Math.sin(th), 0], n = [-Math.sin(th), Math.cos(th), 0], v = [V.kx, V.ky, -1];
    const nv = n[0] * v[0] + n[1] * v[1], ev = e1[0] * v[0] + e1[1] * v[1], inner = nv > 0.004, outer = nv < -0.004, B = -(TH + COV);
    const boardTip = () => { if (ev > 0.004) poly([R(th, PW + RIM, -RIM, -TH), R(th, PW + RIM, PD + RIM, -TH), R(th, PW + RIM, PD + RIM, B), R(th, PW + RIM, -RIM, B)], '#23407a', 4); };
    const boardFront = () => poly([R(th, 0, -RIM, -TH), R(th, PW + RIM, -RIM, -TH), R(th, PW + RIM, -RIM, B), R(th, 0, -RIM, B)], COVER, 4);
    const blockTip = () => { if (ev > 0.004) { poly([R(th, PW, 0, 0), R(th, PW, PD, 0), R(th, PW, PD, -TH), R(th, PW, 0, -TH)], '#ddd2b6', 4); for (let i = 1; i < 5; i++) seg([R(th, PW, 8, -TH * i / 5), R(th, PW, PD - 8, -TH * i / 5)], 1.6, '#aba086', 0.6); } };
    const blockFront = () => { poly([R(th, 0, 0, 0), R(th, PW, 0, 0), R(th, PW, 0, -TH), R(th, 0, 0, -TH)], EDGE, 4); for (let i = 1; i < 5; i++) seg([R(th, 6, 0, -TH * i / 5), R(th, PW - 8, 0, -TH * i / 5)], 1.6, '#aba086', 0.6); };
    if (part === 'under') {          // ce qui se dessine avant les découpes : la page ouverte, vue de dessus
      if (!inner) return false;
      // le carton ne dépasse des pages que par ses bords : celui de devant, celui du bout
      begin(730); poly([R(th, 0, -RIM, -TH), R(th, PW + RIM, -RIM, -TH), R(th, PW + RIM, 0, -TH), R(th, 0, 0, -TH)], COVER, 4); poly([R(th, PW, -RIM, -TH), R(th, PW + RIM, -RIM, -TH), R(th, PW + RIM, PD + RIM, -TH), R(th, PW, PD + RIM, -TH)], COVER, 4);
      boardTip(); boardFront(); begin(740); blockTip(); blockFront();
      const O = R(th, 0, PD, 0); plane(O, e1, [0, 0, -1], () => c.drawImage(Bk.pageStill('R'), 0, 0)); begin(750); poly([R(th, 0, 0, 0), R(th, PW, 0, 0), R(th, PW, PD, 0), R(th, 0, PD, 0)], null, 4);
      return true;
    }
    if (part === 'over') {           // ce qui se dessine par-dessus tout : le couvercle vu de dehors
      if (inner) return false;
      begin(740); blockTip(); blockFront(); begin(730); boardTip(); boardFront();
      if (outer) {
        const O = R(th, PW + RIM, PD + RIM, B); plane(O, [-e1[0], -e1[1], 0], [0, 0, -1], () => { c.drawImage(Bk.coverStill(), 0, 0); const u = G.u; G.u = 1; Bk.coverEye(o.eye || 0, o.lx, o.ly); if (o.coverExtra) o.coverExtra(); G.u = u; });
        begin(760); poly([R(th, 0, -RIM, B), R(th, PW + RIM, -RIM, B), R(th, PW + RIM, PD + RIM, B), R(th, 0, PD + RIM, B)], null, 5);
      }
      return true;
    }
  }
  // le dos du livre : le coin de toile entre les deux moitiés, vu par la tranche de devant
  function spine(th) {
    if (th < 0.02) return; const r = TH + COV, pts = [[0, 0, -RIM]]; const n = Math.max(3, Math.round(th / 0.14));
    for (let i = 0; i <= n; i++) { const a = -Math.PI / 2 + th * i / n; pts.push([r * Math.cos(a), r * Math.sin(a), -RIM]); }
    begin(770); poly(pts, '#23407a', 4);
  }

  // ---------------------------------------------------------------- la scène entière
  // S : { th, sprites: [{ where: 'L' | 'R' | 'W', x (ou d sur sa page), y, z, h, fold, draw }], eye, noBook, shadow, behind(), front() }
  Bk.draw = function (c, cam, S) {
    const th = S.th || 0, e1 = [Math.cos(th), Math.sin(th)], nv = -Math.sin(th) * V.kx + Math.cos(th) * V.ky, inner = nv > 0.004;
    Bk.camera(c, cam, () => {
      if (S.behind) S.behind();
      if (!S.noBook) {
        leftHalf(); spine(th);
        rightHalf(th, 'under', S);
        // l'ombre du couvercle sur la page de gauche
        if (th > Math.PI / 2 && V.ky > 0.01) { const x0 = Math.max(-PW, PW * Math.cos(th)); c.save(); c.globalAlpha = 0.1 + 0.3 * ss(Math.PI / 2, Math.PI, th); CN.withAmp(0, () => poly([[x0, 0, 0], [0, 0, 0], [0, 0, PD], [x0, 0, PD]], INK, 0)); c.restore(); }
      }
      // Les découpes. Celles qui ont un « tip » sont des cartons collés sur la page par un pli, au pied : elles basculent autour de ce pli
      // (tip en radians : vers nous si positif, 0 = debout, π/2 = couchée à plat) et se dessinent dans leur vrai plan, recto ou verso.
      const all = (S.sprites || []).filter(s => !(s.where === 'R' && nv < -0.004 && !S.noBook)), zc = S.zcut === undefined ? 330 : S.zcut;
      all.forEach(s => { if (s.pleat !== undefined && s.tip === undefined) s.tip = 0; if (s.tip !== undefined) { const n = s.where === 'R' ? [-Math.sin(th), Math.cos(th)] : [0, 1]; s._n = n; s._face = Math.cos(s.tip) - Math.sin(s.tip) * (n[0] * V.kx + n[1] * V.ky); } });
      const byZ = (a, b) => (b.z - a.z) || ((a.o || 0) - (b.o || 0)), lying = s => s.tip !== undefined && s._face < 0;
      const order = l => l.filter(s => !lying(s) && s.z > zc).sort(byZ).concat(l.filter(lying).sort((a, b) => (a.z - b.z) || ((a.o || 0) - (b.o || 0))), l.filter(s => !lying(s) && s.z <= zc).sort(byZ));
      // passé la verticale, la page de droite est derrière tout ce qui tient sur celle de gauche
      const list = th > Math.PI / 2 && !S.noBook ? order(all.filter(s => s.where === 'R')).concat(order(all.filter(s => s.where !== 'R'))) : order(all);
      for (const s of list) {
        c.save();
        if (s.where === 'A') { s.draw(s, 1); c.restore(); continue; }                // « A » : la découpe se place elle-même, dans le repère du monde
        if (s.tip !== undefined) {
          const n = s._n, e1 = s.where === 'R' ? [Math.cos(th), -Math.sin(th)] : [1, 0];
          let O = s.where === 'R' ? pr(R(th, s.x, s.z, s.y || 0)) : P3(s.where === 'L' ? -s.x : s.x, s.where === 'L' ? (s.y || 0) : (s.y === undefined ? YE : s.y), s.z);
          // sous le couvercle, tout s'assombrit
          const dark = s.where === 'L' && th > Math.PI / 2 && !S.noBook && s.x < -PW * Math.cos(th) + 120 ? 1 - 0.16 * ss(Math.PI / 2, Math.PI, th) : 1;
          const lit = lum => { c.filter = lum < 0.985 ? 'brightness(' + lum.toFixed(3) + ')' : 'none'; };
          if (s.pleat !== undefined && s.pleat > 0.0005) {
            // un carton plié en accordéon (s.pn plis, haut de s.h, large de s.pw[0] à s.pw[1]) : il se tasse sur place, un pli vers nous, un pli vers le fond
            const np = s.pn || 4, hs = s.h / np, cs = Math.cos(s.pleat), sn = Math.sin(s.pleat), nvs = n[0] * V.kx + n[1] * V.ky, x0 = s.pw[0], x1 = s.pw[1], al = clamp(s.pleat * 5, 0, 1);
            for (let k = 0; k < np; k++) {
              const fw = k % 2 === 0, sg = fw ? sn : -sn, B = [-n[0] * cs + V.kx * sg, n[1] * cs - V.ky * sg], face = cs - sg * nvs;
              c.save(); c.transform(e1[0], e1[1], B[0], B[1], O[0], O[1]); c.translate(0, k * hs);
              c.beginPath(); c.rect(x0 - 4, -(k + 1) * hs - (k === np - 1 ? 8 : 1.5), x1 - x0 + 8, hs + (k === np - 1 ? 8 : 1.5) + (k === 0 ? 8 : 1.5)); c.clip();   // un rien de recouvrement : pas de fente entre deux plis
              lit(dark * (face < 0 ? 0.74 : fw ? 1 - 0.3 * sn : 1));
              if (Math.abs(face) > 0.012) {
                s.draw(s, 1);
                // le carton : ses bords, et le pli qui le relie au pan du dessous
                if (al > 0.02) { c.globalAlpha *= al; c.strokeStyle = INK; c.lineCap = 'round'; c.lineWidth = 3.2; c.beginPath(); c.moveTo(x0, -k * hs); c.lineTo(x0, -(k + 1) * hs); c.moveTo(x1, -k * hs); c.lineTo(x1, -(k + 1) * hs); c.stroke();
                  if (k > 0) { c.lineWidth = fw ? 2.2 : 3.2; c.beginPath(); c.moveTo(x0, -k * hs); c.lineTo(x1, -k * hs); c.stroke(); } }
              }
              c.restore();
              O = [O[0] - hs * B[0], O[1] - hs * B[1]];
            }
            c.restore(); continue;
          }
          const cs = Math.cos(s.tip), sn = Math.sin(s.tip);
          c.transform(e1[0], e1[1], -n[0] * cs + V.kx * sn, n[1] * cs - V.ky * sn, O[0], O[1]);
          // l'ombre : un carton qui penche vers nous montre sa face au sol
          lit(dark * (s._face >= 0 ? 1 - 0.2 * Math.max(0, sn) : 0.95));
          if (Math.abs(s._face) > 0.012) { if (s._face < 0 && s.back) s.back(s); else s.draw(s, 1); }
          c.restore(); continue;
        }
        let fold = s.fold === undefined ? 1 : s.fold;
        if (s.where === 'R') { const g = P3(0, 0, s.z); c.translate(g[0], g[1]); c.rotate(-th); c.translate(s.x, -(s.y || 0)); }
        else if (s.where === 'L') { const p = P3(-s.x, s.y || 0, s.z); c.translate(p[0], p[1]); if (th > Math.PI / 2 && s.h && !S.noBook && !s.free) fold = Math.min(fold, clamp((s.x - (s.hx || 0)) * Math.tan(Math.PI - th) / s.h, 0, 1)); }
        else { const p = P3(s.x, s.y === undefined ? YE : s.y, s.z); c.translate(p[0], p[1]); }
        if (fold < 0.999) c.scale(1, Math.max(0.002, fold));
        if (fold > 0.004) s.draw(s, fold);
        c.restore();
      }
      if (!S.noBook) rightHalf(th, 'over', S);
      if (S.front) S.front();
    });
  };

  // ---------------------------------------------------------------- film d'essai : on tourne autour du livre et on le ferme
  window.FILMS = window.FILMS || {};
  window.FILMS.livre = { dur: 8, fps: 24, draw(c, t, opt) {
    const k = ss(0.5, 3, t); V.kx = -0.3 * k; V.ky = 0.45 * k; const th = ss(3.5, 7.5, t) * Math.PI;
    const cam = { x: lerp(150, -200, k), y: lerp(170, 120, k), z: lerp(0, 500, k), zoom: lerp(1.9, 0.52, k) };
    G.ctx = c; Bk.land(c, cam, { colour: opt.colour || 0 });
    const sp = [];
    A.HEROES.forEach((n, i) => sp.push({ where: 'L', x: 120 + i * 150, z: 320, h: 150, free: true, draw: () => A.hero(n, 0, 0, 1, {}) }));
    sp.push({ where: 'R', x: 300, z: 600, h: 300, fold: 1 - ss(0.3, 1.2, th), draw: () => { begin(5); shape([[-80, 0], [-80, -300], [80, -300], [80, 0]], C.RED, 4); } });
    sp.push({ where: 'L', x: 900, z: 600, h: 300, draw: () => { begin(6); shape([[-80, 0], [-80, -300], [80, -300], [80, 0]], C.GREEN, 4); } });
    Bk.draw(c, cam, { th, sprites: sp, behind: () => Bk.tufts(cam, {}) });
    CN.finish(c);
  } };
})();
