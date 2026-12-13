// L'ouverture du Livre du menu principal, image par image, hors d'Unity (demande de Loïc, 12 décembre au soir : « quand on clique sur l'œil
// il faut qu'il s'ouvre comme un livre pour arriver sur le menu »). Même calcul que TitleMenu.Book.cs et BookLeaf.cs : le livre fermé a la
// taille d'une page ; on le tire devant soi, la couverture tourne autour du dos (x 960) en perspective et se pose à gauche, où son revers
// devient la page de gauche ; puis on se penche : le livre ouvert remplit l'écran.
//   node livreouvre.js <dossier Resources d'Unity> <dossier de sortie> [fps]
// Écrit : livre_ouvre_<n>.jpg (des images choisies), livre_ouvre_planche.jpg (planche de 12 images), livre_se_ferme_planche.jpg (la fermeture),
// livre_ouvre.mp4 (le livre fermé, l'ouverture, le menu, puis la fermeture par Échap ; si ffmpeg).
// Les voiles sombres sont mélangés comme dans le jeu (espace linéaire) : une ombre d'opacité a assombrit comme 1 - (1 - a)^(1/2,2) ici.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process');
const HERE = __dirname, RES = process.argv[2], OUT = process.argv[3], FPS = +(process.argv[4] || 30);
if (!RES || !OUT) { console.log('usage : node livreouvre.js <Resources> <sortie> [fps]'); process.exit(1); }

function kit() {
  // ---------------------------------------------------------------- les mêmes nombres que TitleMenu.Book.cs
  const B = window.BOOK = {
    FaceW: 948, FaceH: 1056, FaceX0: 960, FaceY0: 12, EyeX: 489, EyeY: 446,      // le plat de la couverture, son coin, l'œil sur le plat
    TrW: 980, TrH: 1096,                                                       // la tranche du livre fermé, au même coin
    ClosedS: 0.82, ClosedOx: 960 - 0.82 * 486, ClosedOy: 520,                    // le livre fermé sur la table
    Persp: 3200,                                                               // la caméra, à 3 200 px au-dessus du livre
    Slide: [0, 0.5], Flip: [0.18, 1.25], Zoom: [1.15, 1.65], End: 1.7,           // l'ouverture, en secondes
    CZoom: 0.4, CFlip: [0.2, 1.1], CSlide: 0.9, CEnd: 1.35,                       // la fermeture (Échap)
    Cols: 24,
  };
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v)), lerp = (a, b, t) => a + (b - a) * t;
  const ss = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  // la couverture se lève doucement, passe la verticale, puis tombe : elle se pose avec un peu de vitesse
  const flipEase = u => 0.5 * u * u * (3 - 2 * u) + 0.5 * (1 - Math.cos(u * Math.PI / 2));
  B.pose = t => {
    const a = ss(B.Slide[0], B.Slide[1], t), u = clamp((t - B.Flip[0]) / (B.Flip[1] - B.Flip[0]), 0, 1), z = ss(B.Zoom[0], B.Zoom[1], t);
    return { ox: lerp(B.ClosedOx, 960, a), oy: lerp(B.ClosedOy, 540, a), s: lerp(B.ClosedS, 1, z), th: Math.PI * flipEase(u), landed: u >= 1, z };
  };
  // la fermeture : on se redresse, la couverture revient de la gauche et retombe sur la page de droite, le livre retourne au milieu
  B.poseClose = t => {
    const z = 1 - ss(0, B.CZoom, t), u = clamp((t - B.CFlip[0]) / (B.CFlip[1] - B.CFlip[0]), 0, 1), a = 1 - ss(B.CSlide, B.CEnd, t);
    return { ox: lerp(B.ClosedOx, 960, a), oy: lerp(B.ClosedOy, 540, a), s: lerp(B.ClosedS, 1, z), th: Math.PI * (1 - flipEase(u)), landed: u <= 0, z };
  };
  // un point du livre ouvert (x, y) à l'écran
  B.stage = (P, x, y) => [P.ox + P.s * (x - 960), P.oy + P.s * (y - 540)];
  // un point de la couverture : d depuis le dos, y en hauteur ; tournée de th autour du dos, vue en perspective
  B.leafPoint = (P, d, y) => {
    const c = Math.cos(P.th), sn = Math.sin(P.th), X = 960 + d * c, Z = d * sn, f = B.Persp / Math.max(1, B.Persp - Z);
    return B.stage(P, 960 + (X - 960) * f, 540 + (y - 540) * f);
  };

  // ---------------------------------------------------------------- dessin
  const W = 1920, H = 1080;
  const mk = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; };
  const lin = a => 1 - Math.pow(1 - a, 1 / 2.2);   // une ombre noire d'opacité a, mélangée en espace linéaire
  // la double page telle que le jeu la montre, livre ouvert (repère 1920 x 1080) : le fond peint réduit dans les pages, la pupille, le cadre
  let bodyCv = null;
  function body() {
    if (bodyCv) return bodyCv;
    const c = mk(W, H), x = c.getContext('2d');
    x.drawImage(window.__fond, 40, 30, 1840, 1016);
    const kx = 1840 / 1920, ky = 1016 / 1080; x.drawImage(window.__tpup, 40 + (1470 - 44) * kx, 30 + (214 - 44) * ky, 88 * kx, 88 * ky);
    x.drawImage(window.__frame, 0, 0);
    return bodyCv = c;
  }
  // le menu sur la page de gauche, comme le jeu l'écrit une fois le Livre ouvert (il apparaît en 0,3 s)
  function menu(x, a) {
    if (a <= 0) return;
    const INK = '#15131a', RED = '#c2412b', cx = 500;
    x.save(); x.globalAlpha = a; x.fillStyle = INK; x.textAlign = 'center'; x.textBaseline = 'middle';
    x.font = 'bold 76px "SerifB", Georgia, serif'; try { x.letterSpacing = '7px'; } catch (e) {} x.fillText('MELCHISEDEC', cx, 310); try { x.letterSpacing = '0px'; } catch (e) {}
    x.fillRect(cx - 390, 394, 310, 4); x.fillRect(cx + 80, 394, 310, 4);
    x.font = '27px "Serif", Georgia, serif'; x.fillText('Quatre montent au Paradis. L\'un d\'eux ment.', cx, 448);
    ['JOUER SEUL', 'JOUER À PLUSIEURS', 'COLLECTION', 'RÉGLAGES', 'QUITTER'].forEach((w, i) => { x.fillStyle = i ? INK : RED; x.font = 'bold ' + (i ? 34 : 40) + 'px "SerifB", Georgia, serif'; x.fillText(w, cx, 590 + i * 58); });
    x.restore();
  }
  // la pièce douce du jeu (64 x 64, bord de 31 px, étirée en neuf morceaux, bord affiché de 62 px), noire, d'opacité a
  function soft(x, rx, ry, rw, rh, a) {
    const n = 64, b = 31, t = mk(n, n), tx = t.getContext('2d'), im = tx.createImageData(n, n);
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const ex = Math.min(i + 0.5, n - i - 0.5) / (n * 0.5), ey = Math.min(j + 0.5, n - j - 0.5) / (n * 0.5);
      const s1 = v => { v = clamp(v * 1.15, 0, 1); return v * v * (3 - 2 * v); };
      im.data[(j * n + i) * 4 + 3] = Math.round(255 * lin(a * s1(ex) * s1(ey)));
    }
    tx.putImageData(im, 0, 0);
    const d = 62, xs = [rx, rx + d, rx + rw - d, rx + rw], ys = [ry, ry + d, ry + rh - d, ry + rh], us = [0, b, n - b, n];
    for (let j = 0; j < 3; j++) for (let i = 0; i < 3; i++) if (xs[i + 1] > xs[i] && ys[j + 1] > ys[j]) x.drawImage(t, us[i], us[j], us[i + 1] - us[i], us[j + 1] - us[j], xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
  }
  // un triangle de texture (comme la carte graphique : interpolation affine dans chaque triangle)
  function tri(x, img, p0, p1, p2, t0, t1, t2) {
    const det = (t1[0] - t0[0]) * (t2[1] - t0[1]) - (t2[0] - t0[0]) * (t1[1] - t0[1]);
    if (Math.abs(det) < 1e-6) return;
    const a = ((p1[0] - p0[0]) * (t2[1] - t0[1]) - (p2[0] - p0[0]) * (t1[1] - t0[1])) / det, b = ((p1[1] - p0[1]) * (t2[1] - t0[1]) - (p2[1] - p0[1]) * (t1[1] - t0[1])) / det;
    const c = ((p2[0] - p0[0]) * (t1[0] - t0[0]) - (p1[0] - p0[0]) * (t2[0] - t0[0])) / det, d = ((p2[1] - p0[1]) * (t1[0] - t0[0]) - (p1[1] - p0[1]) * (t2[0] - t0[0])) / det;
    const e = p0[0] - a * t0[0] - c * t0[1], f = p0[1] - b * t0[0] - d * t0[1];
    // le triangle, élargi d'un demi-pixel (pas de fente entre deux triangles voisins)
    const cx = (p0[0] + p1[0] + p2[0]) / 3, cy = (p0[1] + p1[1] + p2[1]) / 3, g = q => { const dx = q[0] - cx, dy = q[1] - cy, l = Math.hypot(dx, dy) || 1; return [q[0] + dx / l * 1.2, q[1] + dy / l * 1.2]; };
    const q0 = g(p0), q1 = g(p1), q2 = g(p2);
    x.save(); x.beginPath(); x.moveTo(q0[0], q0[1]); x.lineTo(q1[0], q1[1]); x.lineTo(q2[0], q2[1]); x.closePath(); x.clip();
    x.setTransform(a, b, c, d, e, f); x.drawImage(img, 0, 0); x.restore();
  }
  // la carte graphique (WebGL), pour dessiner les triangles comme le jeu : sans fente entre eux, interpolation affine dans chacun
  let GL = null;
  function gl() {
    if (GL !== null) return GL;
    const cv = mk(W, H), g = cv.getContext('webgl', { premultipliedAlpha: true, preserveDrawingBuffer: true, antialias: true });
    if (!g) return GL = false;
    const sh = (type, src) => { const o = g.createShader(type); g.shaderSource(o, src); g.compileShader(o); return o; };
    const pr = g.createProgram();
    g.attachShader(pr, sh(g.VERTEX_SHADER, 'attribute vec2 p; attribute vec2 t; varying vec2 v; uniform vec2 r; void main(){ v = t; gl_Position = vec4(p.x / r.x * 2.0 - 1.0, 1.0 - p.y / r.y * 2.0, 0.0, 1.0); }'));
    g.attachShader(pr, sh(g.FRAGMENT_SHADER, 'precision mediump float; varying vec2 v; uniform sampler2D s; uniform float l; void main(){ vec4 c = texture2D(s, v); gl_FragColor = vec4(c.rgb * l, c.a); }'));
    g.linkProgram(pr); g.useProgram(pr);
    g.pixelStorei(g.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true);
    g.enable(g.BLEND); g.blendFunc(g.ONE, g.ONE_MINUS_SRC_ALPHA);
    g.uniform2f(g.getUniformLocation(pr, 'r'), W, H);
    const buf = g.createBuffer(); g.bindBuffer(g.ARRAY_BUFFER, buf);
    const ap = g.getAttribLocation(pr, 'p'), at = g.getAttribLocation(pr, 't');
    g.enableVertexAttribArray(ap); g.enableVertexAttribArray(at);
    g.vertexAttribPointer(ap, 2, g.FLOAT, false, 16, 0); g.vertexAttribPointer(at, 2, g.FLOAT, false, 16, 8);
    return GL = { cv, g, pr, tex: new Map(), l: g.getUniformLocation(pr, 'l') };
  }
  function glLeaf(x, P, img, L, lum) {
    const G = gl(); if (!G) return false;
    const g = G.g;
    let t = G.tex.get(img);
    if (!t) { t = g.createTexture(); g.bindTexture(g.TEXTURE_2D, t); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA, g.RGBA, g.UNSIGNED_BYTE, img); [g.TEXTURE_WRAP_S, g.TEXTURE_WRAP_T].forEach(k => g.texParameteri(g.TEXTURE_2D, k, g.CLAMP_TO_EDGE)); [g.TEXTURE_MIN_FILTER, g.TEXTURE_MAG_FILTER].forEach(k => g.texParameteri(g.TEXTURE_2D, k, g.LINEAR)); G.tex.set(img, t); }
    g.bindTexture(g.TEXTURE_2D, t);
    g.uniform1f(G.l, lum);
    const N = B.Cols, v = [];
    const pt = (d, y, u, vv) => { const q = B.leafPoint(P, d, y); return [q[0], q[1], u / img.width, vv / img.height]; };
    for (let i = 0; i < N; i++) {
      const k0 = i / N, k1 = (i + 1) / N, d0 = lerp(L.d0, L.d1, k0), d1 = lerp(L.d0, L.d1, k1), u0 = lerp(L.u0, L.u1, k0), u1 = lerp(L.u0, L.u1, k1);
      const a = pt(d0, L.y0, u0, L.v0), b = pt(d0, L.y1, u0, L.v1), c = pt(d1, L.y0, u1, L.v0), e = pt(d1, L.y1, u1, L.v1);
      v.push(...a, ...b, ...e, ...a, ...e, ...c);   // les deux triangles de la colonne, comme BookLeaf
    }
    g.viewport(0, 0, W, H); g.clearColor(0, 0, 0, 0); g.clear(g.COLOR_BUFFER_BIT);
    g.bufferData(g.ARRAY_BUFFER, new Float32Array(v), g.STREAM_DRAW);
    g.drawArrays(g.TRIANGLES, 0, v.length / 4);
    x.drawImage(G.cv, 0, 0);
    return true;
  }
  // une pièce posée sur la couverture (BookLeaf) : de d0 à d1 depuis le dos, de y0 à y1 ; u0, u1, v0, v1 en pixels de l'image ; lum : son éclairage
  function leaf(x, P, img, L, lum) {
    if (glLeaf(x, P, img, L, lum)) return;
    let src = img;
    if (lum < 0.995) { src = mk(img.width, img.height); const sx = src.getContext('2d'); sx.filter = 'brightness(' + lum.toFixed(3) + ')'; sx.drawImage(img, 0, 0); }
    const N = B.Cols, top = [], bot = [];
    for (let i = 0; i <= N; i++) { const k = i / N, d = lerp(L.d0, L.d1, k); top.push([B.leafPoint(P, d, L.y0), [lerp(L.u0, L.u1, k), L.v0]]); bot.push([B.leafPoint(P, d, L.y1), [lerp(L.u0, L.u1, k), L.v1]]); }
    for (let i = 0; i < N; i++) { tri(x, src, top[i][0], bot[i][0], bot[i + 1][0], top[i][1], bot[i][1], bot[i + 1][1]); tri(x, src, top[i][0], bot[i + 1][0], top[i + 1][0], top[i][1], bot[i + 1][1], top[i + 1][1]); }
  }

  B.frame = function (t, closing) {
    if (closing && t >= B.CEnd) return B.frame(0);
    const P = closing ? B.poseClose(t) : B.pose(t), c = mk(W, H), x = c.getContext('2d'), th = P.th, cs = Math.cos(th), sn = Math.sin(th);
    x.drawImage(window.__table, 0, 0);
    const done = !closing && t >= B.End;
    if (done) { x.drawImage(body(), 0, 0); menu(x, clamp((t - B.End) / 0.3, 0, 1)); return c; }
    // l'ombre du livre sur la table : la page de droite (et sa tranche), puis la couverture à mesure qu'elle se pose à gauche
    const lx = 960 - B.FaceW * Math.max(0, -cs), sh0 = B.stage(P, lx, 12), sh1 = B.stage(P, 1908 + 26, 1068 + 34);
    const shA = 0.62 * (1 - ss(0.55, 1, P.z));
    if (shA > 0.01) soft(x, sh0[0] - 40 + 10 * P.s, sh0[1] - 40 + 18 * P.s, sh1[0] - sh0[0] + 80, sh1[1] - sh0[1] + 80, shA);
    // la tranche du livre fermé (elle s'efface pendant que la couverture tombe à gauche)
    const trA = 1 - ss(0.5, 0.95, th / Math.PI);
    if (trA > 0.01) { const p = B.stage(P, B.FaceX0, B.FaceY0); x.save(); x.globalAlpha = trA; x.drawImage(window.__tranche, p[0], p[1], B.TrW * P.s, B.TrH * P.s); x.restore(); }
    // la double page : la page de droite seule tant que la couverture n'est pas posée (découpée au carton), puis tout le livre
    const k0 = B.stage(P, P.landed ? 11 : 960, 9), k1 = B.stage(P, 1909, 1071);
    x.save(); x.beginPath(); x.rect(k0[0], k0[1], k1[0] - k0[0], k1[1] - k0[1]); x.clip();
    x.setTransform(P.s, 0, 0, P.s, P.ox - 960 * P.s, P.oy - 540 * P.s); x.drawImage(body(), 0, 0); x.restore();
    if (!P.landed) {
      // l'ombre de la couverture levée sur la page de droite : sombre au pied du dos, jusqu'où porte la lumière (venue d'en haut à gauche)
      const reach = Math.min(1906, 960 + B.FaceW * (cs + 0.5 * sn)), ca = 0.6 * ss(0, 0.22, th / Math.PI) * (1 - ss(0.5, 0.66, th / Math.PI));
      if (ca > 0.01 && reach > 970) {
        const p0 = B.stage(P, 960, 12), p1 = B.stage(P, reach, 1068), g = x.createLinearGradient(p0[0], 0, p1[0], 0);
        for (let i = 0; i <= 8; i++) { const v = i / 8, a = ca * (1 - v * v * (3 - 2 * v)); g.addColorStop(v, 'rgba(0,0,0,' + lin(a).toFixed(4) + ')'); }
        x.fillStyle = g; x.fillRect(p0[0], p0[1], p1[0] - p0[0], p1[1] - p0[1]);
      }
      if (cs >= 0) {
        // le plat, puis la pupille, plus sombres à mesure que la couverture se détourne de la lumière
        const lum = 0.6 + 0.4 * cs;
        leaf(x, P, window.__face, { d0: 0, d1: B.FaceW, y0: B.FaceY0, y1: B.FaceY0 + B.FaceH, u0: 0, u1: window.__face.width, v0: 0, v1: window.__face.height }, lum);
        leaf(x, P, window.__pupil, { d0: B.EyeX - 80, d1: B.EyeX + 80, y0: B.FaceY0 + B.EyeY - 80, y1: B.FaceY0 + B.EyeY + 80, u0: 0, u1: 160, v0: 0, v1: 160 }, lum);
      } else {
        // le revers : la moitié gauche de la double page (le fond peint dans la page, le cadre par-dessus), de plus en plus clair en se posant
        const lum = 0.8 + 0.2 * -cs;
        leaf(x, P, window.__fond, { d0: 0, d1: 920, y0: 30, y1: 1046, u0: 960, u1: 0, v0: 0, v1: 1080 }, lum);
        leaf(x, P, window.__frame, { d0: 0, d1: 946, y0: 12, y1: 1068, u0: 960, u1: 14, v0: 12, v1: 1068 }, lum);
      }
    }
    return c;
  };
  B.closed = function () {
    // le livre fermé, la pupille au milieu, et la phrase : l'image d'avant le clic
    const c = B.frame(0), x = c.getContext('2d');
    x.fillStyle = 'rgba(239,228,200,0.8)'; x.font = 'italic 24px "Serif", Georgia, serif'; x.textAlign = 'center'; x.fillText('Clique sur l\'œil pour ouvrir le Livre.', 960, 1038);
    return c;
  };
}

(async () => {
  const b = await chromium.launch({ args: ['--force-color-profile=srgb'] }); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => console.log(m.text()));
  const UNITY = path.resolve(HERE, '../../Unity/Assets/_Project');
  const fonts = path.join(UNITY, 'Art/Fonts');
  const face = (n, f) => '@font-face{font-family:"' + n + '";src:url(data:font/ttf;base64,' + fs.readFileSync(path.join(fonts, f)).toString('base64') + ');}';
  await p.setContent('<html><head><style>' + face('Serif', 'DejaVuSerif.ttf') + face('SerifB', 'DejaVuSerif-Bold.ttf') + '</style></head><body style="margin:0"></body></html>');
  await p.evaluate(async () => { await document.fonts.load('24px "Serif"'); await document.fonts.load('bold 40px "SerifB"'); });
  const img = async (name, file) => p.evaluate(async a => { const i = new Image(); i.src = a.src; await i.decode(); window[a.name] = i; }, { name, src: 'data:image/' + (file.endsWith('.jpg') ? 'jpeg' : 'png') + ';base64,' + fs.readFileSync(file).toString('base64') });
  await img('__table', path.join(RES, 'Decors/menu_table.jpg'));
  await img('__frame', path.join(RES, 'Decors/livre_ouvert.png'));
  await img('__face', path.join(RES, 'Ui/livre_couverture.png'));
  await img('__tranche', path.join(RES, 'Ui/livre_tranche.png'));
  await img('__pupil', path.join(RES, 'Ui/livre_pupille.png'));
  await img('__fond', path.join(UNITY, 'Art/Decors/fond_titre.png'));
  await img('__tpup', path.join(UNITY, 'Art/UI/titre_pupille.png'));
  await p.evaluate('(' + kit.toString() + ')()');
  fs.mkdirSync(OUT, { recursive: true });
  const grab = async (expr, file, q) => { const d = await p.evaluate(e => eval(e).toDataURL('image/jpeg', 0.9), expr); fs.writeFileSync(file, Buffer.from(d.split(',')[1], 'base64')); };
  // des images choisies, et la planche
  const picks = [0, 0.15, 0.3, 0.45, 0.6, 0.72, 0.84, 0.96, 1.08, 1.2, 1.4, 2.1];
  await grab('BOOK.closed()', path.join(OUT, 'livre_ouvre_00.jpg'));
  for (let i = 1; i < picks.length; i++) await grab('BOOK.frame(' + picks[i] + ')', path.join(OUT, 'livre_ouvre_' + String(i).padStart(2, '0') + '.jpg'));
  const sheet = await p.evaluate(picks => {
    const c = document.createElement('canvas'); c.width = 4 * 480; c.height = 3 * 270; const x = c.getContext('2d');
    picks.forEach((t, i) => { const f = i === 0 ? BOOK.closed() : BOOK.frame(t); x.drawImage(f, (i % 4) * 480, Math.floor(i / 4) * 270, 480, 270); x.fillStyle = 'rgba(0,0,0,0.6)'; x.fillRect((i % 4) * 480, Math.floor(i / 4) * 270, 64, 24); x.fillStyle = '#fff'; x.font = '16px sans-serif'; x.fillText(t.toFixed(2) + ' s', (i % 4) * 480 + 6, Math.floor(i / 4) * 270 + 17); });
    return c.toDataURL('image/jpeg', 0.88);
  }, picks);
  fs.writeFileSync(path.join(OUT, 'livre_ouvre_planche.jpg'), Buffer.from(sheet.split(',')[1], 'base64'));
  const csheet = await p.evaluate(() => {
    const ts = [0, 0.2, 0.35, 0.5, 0.62, 0.72, 0.82, 0.92, 1.02, 1.1, 1.22, 1.35];
    const c = document.createElement('canvas'); c.width = 4 * 480; c.height = 3 * 270; const x = c.getContext('2d');
    ts.forEach((t, i) => { x.drawImage(BOOK.frame(t, true), (i % 4) * 480, Math.floor(i / 4) * 270, 480, 270); x.fillStyle = 'rgba(0,0,0,0.6)'; x.fillRect((i % 4) * 480, Math.floor(i / 4) * 270, 64, 24); x.fillStyle = '#fff'; x.font = '16px sans-serif'; x.fillText(t.toFixed(2) + ' s', (i % 4) * 480 + 6, Math.floor(i / 4) * 270 + 17); });
    return c.toDataURL('image/jpeg', 0.88);
  });
  fs.writeFileSync(path.join(OUT, 'livre_se_ferme_planche.jpg'), Buffer.from(csheet.split(',')[1], 'base64'));
  // l'animation : une demi-seconde de livre fermé, l'ouverture, une demi-seconde de livre ouvert
  try {
    const tmp = fs.mkdtempSync(path.join(require('os').tmpdir(), 'livre-'));
    const n0 = Math.round(FPS * 0.5), n1 = Math.ceil(FPS * 1.7), n2 = Math.round(FPS * 0.6);
    let k = 0;
    for (let i = 0; i < n0; i++) await grab('BOOK.closed()', path.join(tmp, String(k++).padStart(4, '0') + '.jpg'));
    for (let i = 0; i <= n1; i++) await grab('BOOK.frame(' + (i / FPS) + ')', path.join(tmp, String(k++).padStart(4, '0') + '.jpg'));
    for (let i = 0; i < n2 * 2; i++) await grab('BOOK.frame(9)', path.join(tmp, String(k++).padStart(4, '0') + '.jpg'));
    const n3 = Math.ceil(FPS * 1.35);
    for (let i = 0; i <= n3; i++) await grab('BOOK.frame(' + (i / FPS) + ', true)', path.join(tmp, String(k++).padStart(4, '0') + '.jpg'));
    for (let i = 0; i < n0; i++) await grab('BOOK.closed()', path.join(tmp, String(k++).padStart(4, '0') + '.jpg'));
    execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-framerate', String(FPS), '-i', path.join(tmp, '%04d.jpg'), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', path.join(OUT, 'livre_ouvre.mp4')]);
    fs.rmSync(tmp, { recursive: true, force: true });
  } catch (e) { console.log('pas de film : ' + e.message); }
  await b.close();
  console.log('fait : ' + OUT);
})();
