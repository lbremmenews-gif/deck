// Le découpage : chaque plan, de temps en temps (1 temps = 25 images).
(function () {
  const TR = window.TR, CN = window.CN, C = CN.col, G = CN.G, E = CN.E, D = TR.D, L = TR.L, { clamp, lerp, seg, kf, hash, TAU } = CN;
  // ================================================================ OUVERTURE (0 à 14)
  const PX = [390, 770, 1150, 1530], PY = 790;
  // 0 à 3 : l'œil s'ouvre dès la première image
  TR.plan({ a: 0, b: 3, nom: 'oeil', dessine: (c, q) => {
    const f = q.f; c.fillStyle = D.NOIR; c.fillRect(0, 0, 1920, 1080); const op = f < 9 ? 0.16 + 0.9 * E.back(seg(f, 0, 9)) : kf(f, [[9, 1.06], [14, 1], [30, 1], [33, 0.05, E.in2], [36, 1, E.out2], [75, 1]]);
    const lx = kf(f, [[0, 0], [18, 0], [22, -0.95, E.out3], [30, -0.95], [37, -0.95], [41, 0.95, E.out3], [54, 0.95], [58, 0, E.out3]]), ly = kf(f, [[0, 0], [54, 0], [58, 0.95, E.out3]]), fe = kf(f, [[0, 0.62], [10, 0.62], [17, 0.17, E.out3], [58, 0.17], [64, 0.1]]);
    // plongée : l'œil file vers le haut et rapetisse
    const k = E.in3(seg(f, 63, 75)), s = lerp(1.02, 0.42, k) * (1 + 0.02 * Math.sin(f * 0.09)), y = lerp(560, 270, k); D.halo(c, 960, y, 1100 * s, C.RED, 0.22 * seg(f, 0, 8)); D.oeil(c, 960, y, s, { open: op, lx, ly, fente: fe, rayons: E.back(seg(f, 3, 14)) }); } });
  // 3 à 7 : quatre paires d'yeux, le fil rouge en choisit une
  const LUM = [3, 3.25, 3.5, 3.75]; const visee = [[4, 0], [4.5, 1], [5, 2], [5.5, 3], [6, 2]];
  TR.plan({ a: 3, b: 7, nom: 'choix', dessine: (c, q) => {
    const t = 3 + q.b, f = q.f; c.fillStyle = D.NOIR; c.fillRect(0, 0, 1920, 1080); let cible = -1, x = 960, prev = 960; visee.forEach(([b, i]) => { if (t >= b) { prev = cible < 0 ? 960 : PX[cible]; cible = i; const e = E.out4(seg(t, b, b + 0.26)); x = lerp(prev, PX[i], e); } });
    const pris = t >= 6 ? TR.choc((t - 6) * 25, 26) : 0, rouge = t >= 6 ? 1 - E.in2(seg(t, 6.72, 6.98)) : 0, [sx, sy] = t >= 6 ? TR.sec((t - 6) * 25, 26, 16, 3) : [0, 0]; c.save(); c.translate(sx, sy);
    const lx = clamp((x - 960) / 640, -1, 1); D.halo(c, 960, 270, 560, C.RED, 0.2 + 0.2 * pris); if (t >= 6) D.halo(c, PX[2], PY, 420, '#e2341d', 0.75 * rouge);
    if (t >= 4) D.fil(c, 960 + lx * 118, 330, x, PY - 78, 40 * Math.sin(t * 9) * (1 - rouge) + 20, 6 + 5 * pris);
    D.oeil(c, 960, 270, 0.42 * (1 + 0.05 * pris), { open: t >= 6 ? 1.05 : 0.92 + 0.05 * Math.sin(t * 5), lx: t < 4 ? 0 : lx, ly: 0.95, fente: t >= 6 ? 0.09 : 0.17, rayons: 1 });
    PX.forEach((X, i) => { if (t < LUM[i]) return; const e = E.back2(seg(t, LUM[i], LUM[i] + 0.3)), dt = Math.abs(x - X), peur = t >= 4 && dt < 150 && !(i === 2 && t >= 6); const cl = !peur && ((f + i * 31) % 97) < 5; const r = i === 2 ? rouge : 0; D.yeux(c, X, PY + (r ? -14 * pris : 0), { k: e * 1.3 * (1 + 0.16 * (i === 2 ? pris : 0)), open: peur ? 0.05 : cl ? 0.05 : 1, lx: t < 4 ? 0 : clamp((x - X) / 420, -1, 1), ly: t < 4 ? -0.8 : -0.75, rouge: r }); });
    c.restore(); } });
  // 7 à 14 : le bonneteau, six échanges. L'élue part de la place 3 et finit à la place 2 (celle du Crapaud).
  const TOURS = [[7.5, 1, 2, 3], [8.5, 0.95, 0, 3], [9.45, 0.85, 0, 1], [10.3, 0.75, 1, 3], [11.05, 0.65, 2, 3], [11.7, 0.6, 1, 2]];
  // suit qui est où : place[i] = paire à la place i ; la paire 2 est l'élue
  const mel = TR.melange = t => { const pos = [0, 1, 2, 3].map(i => [PX[i], PY, 0, 0]); const at = [0, 1, 2, 3]; TOURS.forEach(([b, d, i, j]) => { const u = seg(t, b, b + d); if (u <= 0) return; const p = at[i], r = at[j]; if (u >= 1) { at[i] = r; at[j] = p; return; } const e = E.io3(u), h = Math.sin(Math.PI * e) * (60 + 32 * (j - i)), v = Math.sin(Math.PI * u); pos[p] = [lerp(PX[i], PX[j], e), PY - h, v, 1]; pos[r] = [lerp(PX[j], PX[i], e), PY + h * 0.72, v, -1]; pos[p].m = pos[r].m = 1; }); at.forEach((p, i) => { if (!pos[p].m) pos[p] = [PX[i], PY, 0, 0]; }); return { pos, at }; };
  TR.plan({ a: 7, b: 14, nom: 'melange', dessine: (c, q) => {
    const t = 7 + q.b; c.fillStyle = D.NOIR; c.fillRect(0, 0, 1920, 1080); const ferme = E.in3(seg(t, 7, 7.32)); if (ferme < 1) { D.halo(c, 960, 270, 560, C.RED, 0.2 * (1 - ferme)); D.oeil(c, 960, 270 - 120 * ferme, 0.42, { open: 1 - ferme, lx: 0, ly: 0.9, fente: 0.17, rayons: 1 - ferme }); }
    const m = mel(t), av = mel(t - 0.05), av2 = mel(t - 0.1); m.pos.forEach((p, i) => { [[av2, 0.16], [av, 0.3]].forEach(([o, al]) => { if (p[2] > 0.25) { c.save(); c.globalAlpha = al * p[2]; D.yeux(c, o.pos[i][0], o.pos[i][1], { k: 1.3, sq: 0.1 * p[2] }); c.restore(); } }); });
    const fin = t >= 12.75, clin = fin && t < 12.95; m.pos.forEach((p, i) => { const cl = clin || (!p.m && !fin && ((q.f + i * 37) % 83) < 4);
      // les échanges finis, chacun lorgne son voisin, l'un après l'autre, puis tous te regardent
      const pl = m.at.indexOf(i), louche = (pl % 2 ? -0.95 : 0.95) * E.out3(seg(t, 13.02 + pl * 0.07, 13.16 + pl * 0.07)) * (1 - E.out3(seg(t, 13.66, 13.8))); D.yeux(c, p[0], p[1], { k: 1.3 + 0.1 * (p[3] > 0 ? p[2] : -p[2]), open: cl ? 0.05 : 1, lx: p.m ? p[3] * 0.5 * p[2] : louche, ly: fin ? 0 : 0.1, sq: 0.12 * p[2] }); });
    // le texte, sur deux lignes, mot à mot puis d'un coup
    const TX = { police: 'MelTexte', trait: 0 }; const mot = (s, x, y, ta, b, o) => { const e = seg(t, b, b + 0.28); if (e <= 0) return; const [sx, sy] = TR.sec((t - b) * 25 - 2, 10, 9, b); TR.lettres(s, x + sx, y + sy, ta, Object.assign({}, TX, { k: lerp(1.7, 1, E.out4(e)), alpha: seg(e, 0, 0.3) }, o || {})); };
    if (t < 11.75) { mot(L('ONE OF THEM', "L'UN D'EUX"), 960, 175, 168, 7.3); mot(L('IS LYING TO YOU.', 'TE MENT.'), 960, 395, L(196, 220), 8.5, { col: C.RED }); }
    else mot(L('FIND OUT WHO.', 'TROUVE-LE.'), 960, 300, L(220, 250), 11.75);
  } });
})();
