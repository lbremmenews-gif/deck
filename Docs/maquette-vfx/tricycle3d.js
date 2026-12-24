// Les couloirs de Pas Très Brillant, en vraie perspective, sans moteur 3D : l'écran est coupé en tranches debout (les murs) et couchées (le sol, le plafond).
// Le même calcul est dans CombatScreen.LiveGames13.cs (LtCast, LtFloor…) : si l'un change, l'autre aussi. Sert au film (minijeuxfilm13.js) et aux images du rétroviseur (minijeuxkit.js).
// Le repère d'un couloir : x en travers (-1 à 1), z dans sa longueur ; z = 0 au milieu du carrefour d'où il part, z = L au milieu du carrefour où il arrive. 2,3 de haut ; l'œil est à 0,62.
(function () {
  const F = 960, HC = 0.62, TOP = 2.3, U = 512, MARGE = 1130, cl = (v, a, b) => Math.max(a, Math.min(b, v)), mod = (a, n) => ((a % n) + n) % n;
  /// Les murs qu'on peut voir. o : { L, g, old, last, first } : g, le côté d'où on vient (0 : on part de l'ascenseur) ; old, la longueur du couloir d'avant.
  /// Un mur : k ('x' ou 'z'), où (at), de a à b ; tex ; u = u0 + s * (la place le long du mur), en mètres ; room : -1 le couloir d'avant, 0 celui-ci, 1 le suivant.
  function murs(o) {
    const { L, g, old } = o, w = [], m = (k, pos, a, b, tex, u0, s, room) => w.push({ k, at: pos, a, b, tex, u0, s, room });
    m('x', -1, g ? 1 : -1, L - 1, 'g', 0, 1, 0); m('x', 1, g ? 1 : -1, L - 1, 'd', 0, -1, 0); m('z', L + 1, -1, 1, 'fond', 1, 1, 0);
    if (!o.last) { m('z', L - 1, 1, L + 30, 'd', 0, -1, 1); m('z', L + 1, 1, L + 30, 'g', 0, 1, 1); m('z', L - 1, -L - 30, -1, 'g', 0, -1, 1); m('z', L + 1, -L - 30, -1, 'd', 0, 1, 1); }
    if (!g) { m('z', -1, -1, 1, 'ascenseur', 1, -1, 0); return w; }
    m('x', -g, -1, 1, 'avant', 1, g, -1);   // le portrait du couloir d'avant
    const a = g > 0 ? 1 : 1 - old, b = g > 0 ? old - 1 : -1; m('z', -g, a, b, 'g', old, -g, -1); m('z', g, a, b, 'd', -old, g, -1);   // le couloir d'avant
    m('x', g, -old - 30, -1, g > 0 ? 'g' : 'd', 0, g > 0 ? -1 : 1, 0); m('x', -g, -old - 30, -1, g > 0 ? 'd' : 'g', 0, g > 0 ? 1 : -1, 0);   // l'autre bras du carrefour
    return w;
  }
  /// Le premier mur que rencontre la colonne X (en points depuis le milieu de l'écran) : { t : la profondeur, w : le mur, u } ; cam : { x, z, a : où on regarde, en radians, 0 = droit devant, dans le sens des aiguilles }.
  function vise(ws, cam, X) {
    const dx = Math.cos(cam.a) * X / F + Math.sin(cam.a), dz = -Math.sin(cam.a) * X / F + Math.cos(cam.a); let best = null, bt = 1e9;
    for (const w of ws) { const d = w.k === 'x' ? dx : dz; if (Math.abs(d) < 1e-6) continue; const t = (w.at - (w.k === 'x' ? cam.x : cam.z)) / d; if (t <= 0.02 || t >= bt) continue; const q = w.k === 'x' ? cam.z + t * dz : cam.x + t * dx; if (q < w.a || q > w.b) continue; bt = t; best = w; best.q = q; }
    return best && { t: bt, w: best, u: best.u0 + best.s * best.q, n: Math.sqrt(1 + X * X / F / F) };
  }
  /// La clarté à cette distance ; lampe : 0 à 1, au milieu de l'écran.
  const clarte = (d, X, lampe) => cl(Math.max(1.14 - d / 16, (lampe || 0) * (1.25 - d / 34) * Math.exp(-X * X / 2 / 330 / 330)), 0.07, 1);

  // ------------------------------------------------------------------ ce qui suit n'est que pour le film : peindre ces tranches sur un canvas
  const NUIT = [28, 20, 36], rips = {};
  // l'image et ses réductions, en large et en haut séparément
  function rip(name, im) {
    if (rips[name]) return rips[name]; const o = []; for (let i = 0; i < 6; i++) { o.push([]); for (let j = 0; j < 6; j++) { const c = document.createElement('canvas'); c.width = Math.max(1, im.width >> i); c.height = Math.max(1, im.height >> j); const x = c.getContext('2d'); x.imageSmoothingQuality = 'high'; const from = j ? o[i][j - 1] : i ? o[i - 1][j] : im; x.drawImage(from, 0, 0, from.width, from.height, 0, 0, c.width, c.height); o[i].push(c); } } return rips[name] = o;
  }
  const datas = {}; function data(name, im) { if (datas[name]) return datas[name]; const r = rip(name, im); return datas[name] = [0, 1, 2, 3, 4, 5].map(i => { const c = r[i][i]; return { w: c.width, h: c.height, d: new Uint32Array(c.getContext('2d').getImageData(0, 0, c.width, c.height).data.buffer) }; }); }
  /// Peint le couloir. I : les images ; o : murs(o) + { wax, waxNext, waxOld, look, lookOld, lampe, teintes: [avant, ici, après], decals : des images collées sur un mur, { wall, room, img, u, w, y, h, a0, a1 } en mètres, a0 à a1 le bout d'image } ; k : l'échelle du canvas ; y0 : l'horizon. Rend la profondeur du mur de chaque colonne.
  function couloir(c, I, cam, o, k, y0) {
    const MG = o.marge || MARGE, W = Math.round(2 * MG * k), H = Math.round(1080 * k), ws = murs(o), f = F * k, Y0 = y0 * k, img = couloir.img && couloir.img.width === W ? couloir.img : (couloir.img = new ImageData(W, H)), px = new Uint32Array(img.data.buffer), ca = Math.cos(cam.a), sa = Math.sin(cam.a), seau = c.canvas;
    // 1. le sol et le plafond, ligne par ligne
    const sol = n => data(n ? 'sol_1' : 'sol_0', I['mini_tricycle_sol_' + (n ? 1 : 0)]), pl = data('plafond', I.mini_tricycle_plafond), S = [sol(o.waxOld), sol(o.wax), sol(o.waxNext)], N = new Float32Array(W), G = new Float32Array(W); for (let i = 0; i < W; i++) { const X = i / k - MG; N[i] = Math.sqrt(1 + X * X / F / F); }
    for (let y = 0; y < H; y++) {
      const bas = y + 0.5 > Y0, dy = Math.abs(y + 0.5 - Y0), hh = bas ? HC : TOP - HC, sub = cl(Math.ceil((f * hh / dy) / (dy) * 1.0 * 0.9), 1, 6); if (dy < 2) { px.fill(0xff24141c, y * W, y * W + W); continue; }
      const t0 = f * hh / dy, step = t0 / f, lev = cl(Math.floor(Math.log2(step * (bas ? U : U / 2) * 0.9 + 0.5)), 0, 5); if (t0 > 60) { px.fill(0xff24141c, y * W, y * W + W); continue; }
      for (let i = 0; i < W; i++) {
        let R = 0, V = 0, B = 0; const X = (i + 0.5) / k - MG;
        for (let q = 0; q < sub; q++) {
          const t = f * hh / (dy + (sub > 1 ? (q + 0.5) / sub - 0.5 : 0)), x = cam.x + t * (ca * X / F + sa), z = cam.z + t * (-sa * X / F + ca); let u, v, m = 1;
          if (z >= o.L - 1 && !o.last) { u = z - o.L; v = -x; m = 2; } else if (o.g && x * o.g > 1 && z > -1 && z < 1) { u = o.g * z; v = o.old - o.g * x; m = 0; } else { u = x; v = z; }
          const T = bas ? S[m][lev] : pl[lev], tx = bas ? mod(Math.floor((u + 1) * T.w / 2), T.w) : mod(Math.floor((u + 1) * T.w / 2), T.w), ty = bas ? mod(Math.floor(-v * T.h / 2), T.h) : mod(Math.floor(-v * T.h / 4), T.h), p = T.d[ty * T.w + tx]; R += p & 255; V += p >> 8 & 255; B += p >> 16 & 255;
          if (bas) { const e = Math.abs(z - (o.L - 1)) < 0.045 && x > -1 && x < 1 && !o.last || o.g && Math.abs(x * o.g - 1) < 0.045 && z > -1 && z < 1; if (e) { R += 216 - (p & 255); V += 164 - (p >> 8 & 255); B += 55 - (p >> 16 & 255); } }
        }
        const b = clarte(t0 * N[i], X, o.lampe), a = 1 - b, n = b / sub; px[y * W + i] = 0xff000000 | (B * n + NUIT[2] * a) << 16 | (V * n + NUIT[1] * a) << 8 | (R * n + NUIT[0] * a);
      }
    }
    c.putImageData(img, 0, 0);
    // 2. les murs, tranche par tranche
    const D = new Float32Array(Math.ceil(W / 2)), PAS = 2, tex = w => w.tex === 'g' || w.tex === 'd' ? ['mur_' + w.tex, 4] : w.tex === 'fond' ? [o.last ? 'sortie' : 'portrait_' + (o.look < 0 ? 'g' : 'd'), 2] : w.tex === 'avant' ? ['portrait_' + (o.lookOld < 0 ? 'g' : 'd'), 2] : [w.tex, 2], refl = [];
    for (let i = 0; i < W; i += PAS) {
      const X = (i + PAS / 2) / k - MG, h = vise(ws, cam, X); if (!h) { D[i / PAS] = 1e9; continue; } D[i / PAS] = h.t; const a = vise([h.w], cam, X - PAS / 2 / k), b = vise([h.w], cam, X + PAS / 2 / k), [name, len] = tex(h.w), im = I['mini_tricycle_' + name], up = im.width / len, r = rip(name, im);
      let u0 = (a ? a.u : h.u) * up, u1 = (b ? b.u : h.u) * up; if (u1 < u0) { const q = u0; u0 = u1; u1 = q; } const y1 = Y0 + f * HC / h.t, y2 = Y0 - f * (TOP - HC) / h.t, hi = cl(Math.floor(Math.log2((u1 - u0) / PAS + 0.3)), 0, 5), hj = cl(Math.floor(Math.log2(im.height / (y1 - y2) + 0.3)), 0, 5), T = r[hi][hj];
      const s = 1 << hi, x0 = cl(mod(u0, im.width) / s, 0, T.width - 0.5), w1 = cl((u1 - u0) / s, 0.5, T.width - x0), B = clarte(h.t * h.n, X, o.lampe), tt = o.teintes && o.teintes[h.w.room + 1];
      c.drawImage(T, x0, 0, w1, T.height, i, y2, PAS, y1 - y2); if (tt) { c.globalCompositeOperation = 'multiply'; c.fillStyle = tt; c.fillRect(i, y2, PAS, y1 - y2); c.globalCompositeOperation = 'source-over'; }
      if (o.wax && h.w.room === 0 && h.w.tex !== 'ascenseur') { const deb = h.w.tex === 'fond' ? Y0 + f * HC / (h.t - 2 / Math.max(0.2, Math.abs(ca))) : y1; if (h.w.tex !== 'fond' || deb > y1) refl.push([T, x0, w1, i, y1, y2, deb, B, tt]); }
      (o.decals || []).forEach(d => { if (d.wall !== h.w.tex || d.room !== h.w.room) return; const q = (h.u - d.u) / d.w; if (q < 0 || q >= 1) return; const e = I[d.img], z = f / h.t, l = d.a0 === undefined ? 0 : d.a0, m = d.a1 === undefined ? 1 : d.a1; c.drawImage(e, Math.min(e.width - 1, (l + (m - l) * q) * e.width), 0, Math.max(1, Math.min(e.width, (u1 - u0) / up / d.w * (m - l) * e.width)), e.height, i, Y0 - (d.y + d.h - HC) * z, PAS, d.h * z); });
      if (B < 1) { c.fillStyle = 'rgba(28,20,36,' + (1 - B).toFixed(3) + ')'; c.fillRect(i, y2 - 0.5, PAS, y1 - y2 + 1); }
    }
    // 3. le parquet ciré rend ce qu'il voit
    refl.forEach(q => { const [T, x0, w1, i, y1, y2, deb, B] = q, h = (y1 - y2) * 0.55; c.save(); c.beginPath(); c.rect(i, deb, PAS, H); c.clip(); c.globalAlpha = 0.2 * B; c.translate(0, y1); c.scale(1, -1); c.drawImage(T, x0, T.height * 0.45, w1, T.height * 0.55, i, -h, PAS, h); c.restore(); });
    return D;
  }
  /// Où tombe un point du couloir : { x (depuis le milieu), y (0 = l'horizon), s : points pour 1, t : sa profondeur, d : sa distance }
  function point(cam, x, z, y) { const dx = x - cam.x, dz = z - cam.z, t = dx * Math.sin(cam.a) + dz * Math.cos(cam.a), l = dx * Math.cos(cam.a) - dz * Math.sin(cam.a); return { x: F * l / t, y: F * (HC - (y || 0)) / t, s: F / t, t, d: Math.hypot(dx, dz) }; }
  window.tricycle3d = { F, HC, TOP, MARGE, murs, vise, clarte, couloir, point, cl, mod };
})();
