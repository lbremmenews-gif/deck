// 21. « J'ai oublié de cocher UNE case » : le râleur se moque des blocs gris, le développeur en rajoute, puis il trouve la case « Art ». Mise en scène : les blocs sont fabriqués pour la blague.
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, L = V.L, INK = C.INK, { clamp, lerp, seg, kf, hash, TAU, mixc } = CN;
  const S = V.suite('21-case', [['pilules', 4], ['okay', 7], ['rude', 4], ['quatre', 9], ['lequel', 5], ['lejeu', 3], ['ange', 6], ['cube', 16], ['ailes', 5], ['yeux', 9], ['fine', 7], ['plus1', 12], ['plus2', 4], ['plus3', 3], ['stop', -8], ['@fige', 0, { d: 34 }], ['attends', 0], ['ca', 14], ['@clic', 14, { d: 10 }], ['@noir', 0, { d: 42 }], ['oh', 6], ['mieux', 10], ['joueurs', 8], ['cartes', 3], ['troppp', 3], ['ami', 22], ['toujours', 6], ['beau', 30], ['@carton', 4, { d: 70 }]]);
  const t = S.t, fin = S.fin, N = S.N, X = [-2.25, -0.75, 0.75, 2.25];
  // un saut : hauteur et écrasement d'une capsule, d images de long, à partir de l'image a
  const saut = (f, a, d, h) => { const u = (f - a) / d; if (u < 0 || u > 1.4) return [0, 1]; if (u > 1) return [0, 1 - 0.22 * Math.sin((u - 1) / 0.4 * Math.PI)]; return [h * 4 * u * (1 - u), 1 + 0.12 * Math.sin(u * Math.PI)]; };
  const CHOC = V.mot(S, 'ange', 2);                                   // le cube touche le sol sur « ANGEL! »
  const PLUS = [t.plus1 + 8, t.plus2 + 6, t.plus3 + 4];
  const yeux = f => f < t.fine + 6 ? 0 : f < PLUS[0] ? Math.min(1, (f - t.fine - 6) / 5) : f < PLUS[1] ? 1 + 7 * seg(f, PLUS[0], PLUS[0] + 34) : f < PLUS[2] ? 8 + 52 * E.io2(seg(f, PLUS[1], PLUS[1] + 50)) : 60 + (V.NYEUX - 60) * E.in2(seg(f, PLUS[2], fin.stop - 20));
  // le compteur d'images s'effondre, et l'image avec : le temps de la scène avance par à-coups
  const fps = f => f < PLUS[1] ? 144 : kf(f, [[PLUS[1], 144], [PLUS[1] + 50, 58], [PLUS[2] + 40, 24], [t.stop + 40, 9], [fin.stop, 3]]);
  const saccade = f => { const a = t.stop + 6; if (f < a) return f; let x = a; while (true) { const pas = f < a + 40 ? 5 : f < a + 75 ? 10 : 20, y = x + pas; if (y > f) return x; x = y; } };
  const CAM = [ // [image, x, y, z, cible x, y, z, angle] ; « / » dans la 9e case : coupe franche
    [0, 1.2, 1.7, 12.2, 0, 1.0, 0, 44], [t.okay - 2, 0.4, 1.8, 11.2, 0, 1.05, 0, 44],
    [t.okay, -2.6, 1.3, 5.6, -0.4, 1.2, 0, 44, 1], [t.quatre - 6, -2.1, 1.3, 5.2, -0.4, 1.25, 0, 44],
    [t.quatre - 4, 4.6, 2.2, 9.4, 0.2, 0.9, 0, 44, 1], [t.quatre + 70, 1.0, 2.0, 9.8, 0, 0.9, 0, 46], [V.mot(S, 'quatre', 3) - 4, -2.4, 1.7, 9.0, 0, 0.95, 0, 46],
    [V.mot(S, 'quatre', 3), 0, 1.5, 7.4, 0, 1.15, 0, 50, 1], [t.lequel - 3, 0, 1.45, 6.7, 0, 1.15, 0, 50],
    [t.lequel - 2, 0, 2.1, 12.2, 0, 1.0, 0, 44, 1], [t.lejeu - 1, 0.3, 2.1, 12.0, 0, 1.0, 0, 44], [t.lejeu, 2.8, 0.7, 7.2, 0.2, 1.7, 0, 50, 1], [t.ange - 2, 2.4, 0.7, 6.8, 0.2, 1.7, 0, 50],
    [t.ange, -1.6, 1.7, 16.2, 0, 2.6, -1.6, 44, 1], [CHOC, -0.6, 1.8, 16.0, 0, 2.7, -1.6, 44], [t.cube - 1, 0, 1.9, 15.4, 0, 2.6, -1.6, 44],
    [t.cube, 0, 1.55, 11.0, 0, 2.2, -1.6, 44, 1], [t.ailes - 2, 0, 1.55, 10.4, 0, 2.2, -1.6, 44],
    [t.ailes, 1.8, 1.5, 14.6, 0, 2.7, -1.6, 46, 1], [t.yeux - 2, 0.8, 1.6, 14.0, 0, 2.8, -1.6, 46],
    [t.yeux, -0.4, 1.7, 11.4, 0, 2.3, -1.6, 44, 1], [t.fine - 2, 0, 1.7, 10.2, 0, 2.2, -1.6, 44], [t.plus1 - 2, 0, 1.75, 9.6, 0, 2.0, -1.6, 44],
    [t.plus1, -1.4, 2.0, 9.4, 0, 1.9, -1.6, 44, 1], [t.plus2 - 1, -0.8, 1.9, 9.0, 0, 1.9, -1.6, 44], [t.plus2, 1.7, 2.6, 10.4, 0, 2.0, -1.6, 46, 1], [t.plus3 - 1, 1.2, 2.4, 10.0, 0, 2.0, -1.6, 46],
    [t.plus3, 0, 2.3, 13.0, 0, 2.3, -1.6, 48, 1], [fin.stop, 0, 2.2, 10.2, 0, 2.2, -1.6, 50], [N, 0, 2.2, 10.2, 0, 2.2, -1.6, 50]];
  const cam = f => { let i = 0; while (i < CAM.length - 1 && f >= CAM[i + 1][0]) i++; const a = CAM[i], b = CAM[i + 1]; if (!b || b[8]) return a.slice(1, 8); const u = E.io2(seg(f, a[0], b[0])); return a.slice(1, 8).map((v, j) => lerp(v, b[j + 1], u)); };
  const etat = F => {
    const f = saccade(F), Q = cam(F), e = { cam: Q, caps: [] }, chute = [2, 9, 6, 14];
    for (let i = 0; i < 4; i++) {
      let [y, s] = [0, 1], tourne = 0, penche = 0, avant = 0, x = X[i], z = 0;
      if (f < t.okay) { const u = (f - chute[i]) / 11; if (u < 1) { y = lerp(9, 0, E.in2(clamp(u, 0, 1))); s = 1.18; } else { s = 1 - 0.34 * Math.exp(-(f - chute[i] - 11) / 6) * Math.cos((f - chute[i] - 11) * 0.6); } penche = 0.05 * Math.sin(f * 0.1 + i * 2) * seg(f, 40, 60); }
      else if (f < t.quatre - 4) { tourne = lerp(0, -0.42, E.back(seg(f, t.okay + 3 * i, t.okay + 3 * i + 9))); avant = -0.1 * seg(f, t.okay, t.okay + 9); const r = seg(f, t.rude + 1, t.rude + 6); avant += 0.16 * E.back(r); s = 1 - 0.1 * Math.sin(r * Math.PI); }
      else if (f < t.lequel - 2) { const a = V.mot(S, 'quatre', 1) - 2 + i * 7; [y, s] = saut(f, a, 16, 0.9); if (f >= V.mot(S, 'quatre', 3) - 2) { [y, s] = [0, 1]; penche = 0.012 * Math.sin(f * 1.9 + i * 1.7); } }
      else if (f < t.lejeu) { const u = f - t.lequel; tourne = [1.2, -1.2, 1.2, -1.2][i] * E.io2(seg(u, 2 + 2 * i, 12 + 2 * i)) * (1 - 2 * E.io2(seg(u, 28 + i, 38 + i))); }
      else if (f < t.ange) { [y, s] = saut(f, t.lejeu + 14 + (i % 2) * 5, 20, 1.5); if (!y) [y, s] = saut(f, t.lejeu + 42 + (i % 2) * 5, 18, 0.8); }
      else { z = 2.1; x = [-3.0, -1.55, 1.55, 3.0][i]; tourne = Math.PI + [-0.55, -0.3, 0.3, 0.55][i] * (f < CHOC ? 1 : 1); if (f < CHOC) { avant = -0.24 * seg(f, t.ange + 8, t.ange + 26); } else { const [yy, ss] = saut(f, CHOC + 1 + i % 2, 24 + 3 * i, 1.7); y = yy; s = ss; penche = [-1, 1, -1, 1][i] * 0.3 * Math.sin(clamp((f - CHOC) / (24 + 3 * i), 0, 1) * Math.PI); }
        if (f >= t.cube) tourne = lerp(tourne, [0.35, 0.18, -0.18, -0.35][i], E.back(seg(f, t.cube + 26 + 2 * i, t.cube + 38 + 2 * i))); if (f >= t.ailes) tourne = Math.PI + [-0.5, -0.25, 0.25, 0.5][i]; if (f >= t.plus3) { const p = 14 - i, k = ((f - t.plus3 + i * 5) % p) / p; y = 1.0 * 4 * k * (1 - k); s = 1 + 0.15 * Math.sin(k * TAU); tourne = Math.PI + 1.6 * Math.sin(f * 0.3 + i * 2); } if (f >= fin.stop) { y = 0.3 * i; tourne = 0.2 * i; } }
      // la quatrième n'est pas comme les autres : quand tout le monde regarde l'ange, elle nous regarde (indice à trouver)
      if (i === 2 && f >= t.ailes + 20 && f < t.plus3) tourne = 0;
      e.caps.push({ x, y, z, tourne, penche, tasse: s, avant });
    }
    if (f >= t.ange) {
      const u = (f - CHOC + 13) / 13, y0 = u < 1 ? lerp(15, 0, E.in2(clamp(u, 0, 1))) : 0, r = f - CHOC; let y = y0, s = r < 0 ? 1.1 : 1 - 0.3 * Math.exp(-r / 7) * Math.cos(r * 0.5), penche = 0, av = 0; const vol = f >= t.ailes ? E.io2(seg(f, t.ailes + 24, t.ailes + 50)) * (1 - E.in2(seg(f, t.yeux + 40, t.yeux + 52))) : 0; y += vol * (0.95 + 0.22 * Math.sin(f * 0.24)); penche = vol * 0.07 * Math.sin(f * 0.17); if (f >= t.yeux + 52 && f < t.yeux + 80) s = 1 - 0.18 * Math.exp(-(f - t.yeux - 52) / 6) * Math.cos((f - t.yeux - 52) * 0.6); if (f >= t.fine + 6 && f < t.plus1) { const q = f - t.fine - 6; av = -0.1 * Math.exp(-q / 7) * Math.cos(q * 0.6); }
      const k = [t.plus1, t.plus2, t.plus3].reduce((a, b) => a + Math.max(0, f >= b + 6 ? Math.exp(-(f - b - 6) / 8) : 0), 0); s *= 1 - 0.1 * k; const fou = seg(f, t.plus3, fin.stop); e.cube = { x: 0, y, z: -1.6, tasse: s, penche: penche + 0.05 * fou * Math.sin(f * 0.9), avant: av, tourne: 0.05 * Math.sin(f * 0.05) };
      const a = f < t.ailes ? 0 : E.back(seg(f, V.mot(S, 'ailes', 1) - 4, V.mot(S, 'ailes', 1) + 8)); e.ailes = { u: a, bat: f < t.yeux + 40 ? 0.15 + 0.5 * Math.sin((f - t.ailes) * 0.42) * (vol * 0.7 + 0.3) : lerp(0.15, -0.5, E.back(seg(f, t.yeux + 40, t.yeux + 54))) + 0.08 * Math.sin(f * 0.1) };
      const h = f - CHOC - 14; e.halo = h < 0 ? { u: 0 } : { u: 1, y: y + (h < 9 ? lerp(8, 3.75, E.in2(h / 9)) : 3.75 + 0.22 * Math.exp(-(h - 9) / 10) * Math.abs(Math.cos((h - 9) * 0.3))), penche: 0.06 * Math.sin(f * 0.13) + 0.3 * Math.exp(-Math.max(0, h - 9) / 12) * Math.sin(h * 0.5) };
    } else e.cube = { vu: false };
    e.yeux = yeux(f); e.fou = clamp(seg(f, PLUS[1], PLUS[2]) * 0.4 + seg(f, PLUS[2], fin.stop) * 0.6, 0, 1) * (f < fin.stop ? 1 : 0); e.regard = f < PLUS[0] ? [0.36 * Math.sin((f - t.fine) * 0.16), -0.1] : [0, 0];
    const m = V.mot(S, 'quatre', 3); e.rouge = f >= m && f < t.lequel - 2 ? (f - m < 4 || f - m > 9 ? 1 : 0.2) : 0; return e;
  };
  // les secousses de toute l'image
  const SEC = [[13, 7], [16, 7], [t.rude + 2, 9], [V.mot(S, 'quatre', 3), 16], [CHOC, 34], [t.yeux + 52, 14], [t.fine + 6, 16], [t.plus1 + 8, 8], [t.plus2 + 6, 14], [t.plus3 + 4, 22]];
  V.film('case', { images: N, S, prises: () => [], dessine: (c, F) => {
    if (F < t.noir) { const [sx, sy] = SEC.reduce((p, q) => { const s = V.sec(F, q[0], q[1], 16); return [p[0] + s[0], p[1] + s[1]]; }, [0, 0]); c.save(); c.translate(540 + sx, 960 + sy); c.scale(1.03, 1.03); c.translate(-540, -960); V.blocs(c, etat(F)); c.restore();
      const montre = F >= t.attends - 8; if (montre) { c.fillStyle = 'rgba(12,12,16,' + 0.55 * seg(F, t.attends - 8, t.attends + 4) + ')'; c.fillRect(0, 0, 1080, 1920); }
      V.editeur(c, F, { fps: fps(F) + (fps(F) > 100 ? 3 * Math.sin(F * 0.7) : 0), fpsK: 1 + 0.5 * seg(F, PLUS[2], fin.stop) }); const cc = (id, texte, likes, f1) => V.comm(c, F, t[id] - 3, { brut: 1, qui: 'crapaud', nom: L('Toad', 'Crapaud'), texte, likes, y: 420, fin: f1 }); cc('pilules', L(['your game looks like', 'a box of pills'], ['ton jeu ressemble à', 'une boîte de pilules']), L('1 like (his own)', '1 j’aime (le sien)'), t.okay + 4); cc('lequel', L('which one??', 'lequel ??'), L('1 like (his own)', '1 j’aime (le sien)'), t.lejeu); cc('cube', L('that’s a cube.', 'c’est un cube.'), L('2 likes (both his)', '2 j’aime (les siens)'), t.ailes); cc('yeux', L('angels have eyes', 'un ange, ça a des yeux'), L('3 likes (all his)', '3 j’aime (les siens)'), t.fine);
      if (montre) { const cl = F >= t.clic + 2; V.inspecteur(c, F, t.attends - 8, { titre: L('Game Settings', 'Réglages du jeu'), y: 560, survol: F >= t.ca + 20 ? 3 : -1, cases: [[L('Physics', 'Physique'), 1], [L('Cards', 'Cartes'), 1], [L('Betrayal', 'Trahison'), 1], [L('Art', 'Dessins'), cl]] }); const u = E.io3(seg(F, t.ca - 6, t.ca + 28)); V.curseur(c, lerp(900, 176, u), lerp(1560, 560 + 118 + 3 * 122 + 60, u) - 90 * Math.sin(u * Math.PI), 2.6, F >= t.clic && F < t.clic + 5); } }
    else if (F < t.oh) V.ecran(c, F, t.noir, t.oh - t.noir, null);
    else { c.fillStyle = '#234'; c.fillRect(0, 0, 1080, 1920); }
    V.sous(c, F, S, { brut: F < t.noir, y: F < t.noir ? (F >= t.attends - 8 ? 1420 : 1400) : 1400, ta: 108 });
  } });
})();
