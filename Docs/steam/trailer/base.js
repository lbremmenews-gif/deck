// Le trailer : temps, prises du jeu, lettres. 144 temps par minute : 1 temps = 25 images à 60 images par seconde.
(function () {
  const CN = window.CN, G = CN.G, C = CN.col, E = CN.E, { clamp, lerp, seg, TAU, hash } = CN;
  const TR = window.TR = { B: 25, IPS: 60, W: 1920, H: 1080, plans: [], fr: window.LANGUE === 'fr' };
  const L = TR.L = (en, fr) => TR.fr ? fr : en;
  // ---------------------------------------------------------------- les prises du jeu (images 1080p rangées par la caméra du nuage)
  // LENT=1.5 : les prises tournées au ralenti (une image et demie par image d'origine) ; les numéros des plans restent ceux des prises d'origine, même entre deux images
  const V = window.LENT || 0; TR.ronde = V ? x => x : Math.round;
  const imgs = {}; TR.url = (prise, n) => 'http://prises.local/' + prise + '/' + window.LANGUE + '/' + String(V ? Math.round(n * V) : n).padStart(5, '0') + '.jpg';
  TR.retouches = {}; // prise -> fonction (image, numéro) qui retouche ses images (mots peints dans un décor)
  TR.charge = async u => { if (imgs[u]) return; const i = new Image(); i.src = u; try { await i.decode(); const fn = TR.retouches[u.split('/')[3]]; imgs[u] = fn ? fn(i, parseInt(u.split('/')[5]) / (V || 1)) : i; } catch (e) { imgs[u] = null; console.log('LOG manque ' + u); } const k = Object.keys(imgs); if (k.length > 24) delete imgs[k[0]]; };
  // o : x, y (point de la prise au centre), z (grossissement), r (rotation), sx, sy (secousse)
  TR.jeu = (c, prise, n, o) => { o = o || {}; const i = imgs[TR.url(prise, n)]; if (!i) { c.fillStyle = '#402'; c.fillRect(0, 0, 1920, 1080); c.fillStyle = '#fff'; c.font = '60px sans-serif'; c.fillText(prise + ' ' + n, 100, 200); return; } const z = o.z || 1; c.save(); c.translate(960 + (o.sx || 0), 540 + (o.sy || 0)); if (o.r) c.rotate(o.r); c.scale(z, z); c.translate(-(o.x === undefined ? 960 : o.x), -(o.y === undefined ? 540 : o.y)); c.imageSmoothingQuality = 'high'; c.drawImage(i, 0, 0, 1920, 1080); c.restore(); };
  // ---------------------------------------------------------------- le film : une liste de plans [début, fin] en temps
  // plan : { a, b, nom, prises: q => [[prise, image], …], dessine: (c, q) } ; q = { f image dans le plan, n nombre d'images, b temps écoulés, u 0..1, F image du film }
  TR.plan = p => TR.plans.push(p);
  // calque : dessiné par-dessus les plans, à travers les coupes ; mêmes q que pour un plan
  TR.calques = []; TR.calque = p => TR.calques.push(p);
  TR.a = F => { const t = F / TR.B; for (const p of TR.plans) if (t >= p.a - 1e-6 && t < p.b - 1e-6) { const f0 = Math.round(p.a * TR.B), n = Math.round(p.b * TR.B) - f0; return [p, { f: F - f0, n, b: (F - f0) / TR.B, u: (F - f0) / Math.max(1, n - 1), F, t: (F - f0) / TR.IPS }]; } return null; };
  const cv = CN.canvas(1920, 1080);
  TR.rend = async F => {
    const x = cv.getContext('2d'); x.setTransform(1, 0, 0, 1, 0, 0); x.globalAlpha = 1; x.globalCompositeOperation = 'source-over'; x.filter = 'none'; x.fillStyle = '#0d0b10'; x.fillRect(0, 0, 1920, 1080); G.ctx = x; G.u = 1; G.lwk = 1; G.amp = 2; G.step = 17; G.boil = 0; G.t = F / 60;
    const r = TR.a(F); if (r) { const [p, q] = r; if (p.prises) await Promise.all(p.prises(q).map(k => TR.charge(TR.url(k[0], k[1])))); p.dessine(x, q); } const t = F / TR.B; for (const p of TR.calques) if (t >= p.a - 1e-6 && t < p.b - 1e-6) { const f0 = Math.round(p.a * TR.B), n = Math.round(p.b * TR.B) - f0; G.ctx = x; G.u = 1; G.lwk = 1; p.dessine(x, { f: F - f0, n, b: (F - f0) / TR.B, u: (F - f0) / Math.max(1, n - 1), F, t: (F - f0) / TR.IPS }); } if (TR.dessus) { G.ctx = x; G.u = 1; G.lwk = 1; TR.dessus(x, F); } return cv;
  };
  TR.jpg = async (F, q) => (await TR.rend(F)).toDataURL('image/jpeg', q || 0.93);
  TR.planche = async (ts, cols, w) => { const h = Math.round(w * 9 / 16), rows = Math.ceil(ts.length / cols), s = CN.canvas(cols * w, rows * h), x = s.getContext('2d'); x.imageSmoothingQuality = 'high'; for (let i = 0; i < ts.length; i++) { const c = await TR.rend(Math.round(ts[i] * TR.B)), X = (i % cols) * w, Y = Math.floor(i / cols) * h; x.drawImage(c, X, Y, w, h); x.fillStyle = 'rgba(0,0,0,.6)'; x.fillRect(X, Y, 54, 18); x.fillStyle = '#fff'; x.font = '13px monospace'; x.fillText(ts[i].toFixed(2), X + 4, Y + 14); } return s.toDataURL('image/jpeg', 0.88); };
  // ---------------------------------------------------------------- outils de mouvement
  // choc : 1 à l'impact puis s'éteint vite (en images)
  TR.choc = (f, d) => f < 0 || f > (d || 12) ? 0 : Math.pow(1 - f / (d || 12), 2);
  TR.sec = (f, amp, d, g) => { const k = TR.choc(f, d || 14) * amp; const h = Math.floor(f / 2); return [(hash(h, g || 1, 9) - 0.5) * 2 * k, (hash(h, g || 1, 19) - 0.5) * 2 * k]; };
  // ---------------------------------------------------------------- les lettres
  // mot en capitales, contour d'encre épais, ombre portée franche ; o : police, taille, col, ombre (couleur), rot, align, esp (interlettre), k (échelle)
  const typo = s => s.replace(/'/g, '\u2019'); // l'apostrophe de l'imprimeur
  TR.larg = (s, taille, o) => { o = o || {}; s = typo(s); const c = G.ctx; c.save(); c.font = taille + 'px ' + (o.police || 'MelTitre'); c.letterSpacing = (o.esp || 0) + 'px'; const w = c.measureText(s).width - (o.esp || 0); c.restore(); return w; };
  TR.lettres = (s, x, y, taille, o) => { o = o || {}; s = typo(s); const c = G.ctx; if (window.MUET) return; c.save(); c.translate(x, y); if (o.rot) c.rotate(o.rot); const k = o.k === undefined ? 1 : o.k; c.scale(k * (o.kx || 1), k); if (o.alpha !== undefined) c.globalAlpha *= o.alpha; c.font = taille + 'px ' + (o.police || 'MelTitre'); c.letterSpacing = (o.esp || 0) + 'px'; c.textAlign = 'left'; c.textBaseline = 'alphabetic'; c.lineJoin = 'round'; const w = c.measureText(s).width - (o.esp || 0), dx = o.align === 'g' ? 0 : o.align === 'd' ? -w : -w / 2, dy = taille * 0.34; const e = o.trait === undefined ? taille * 0.13 : o.trait; if (o.ombre) { const d = o.dec || taille * 0.07; c.fillStyle = c.strokeStyle = o.ombre; c.lineWidth = e; if (e) c.strokeText(s, dx + d, dy + d); c.fillText(s, dx + d, dy + d); } if (e) { c.strokeStyle = o.enc || C.INK; c.lineWidth = e; c.strokeText(s, dx, dy); } c.fillStyle = o.col || C.CREAM; c.fillText(s, dx, dy); c.restore(); return w; };
})();
