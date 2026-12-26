// 1. « Pas moi. » : qui nous a trahis ? Quatre cadres, trois menteurs possibles, un accusé. Un temps = 25 images (la musique du duel, 144 par minute).
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, L = V.L, INK = C.INK, { clamp, lerp, seg, kf, mixc } = CN; const COUL = TR.COUL;
  const ORD = ['rat', 'crapaud', 'hibou', 'serpent'], Y0 = 316, HB = 322;
  const DIT = [62, 87, 112, 162], COND = 250, TOMBE = 287, FAUX = 331, OUVRE = 387, ROUGE = 443, FIN = 495, A = V.appel(FIN, [['01a', 20, { clic: 1 }], ['01b', 8]], { reste: 34 }), N = A.N, CLIN = A.fin['01b'] + 4;
  // les regards, façon western : l'un vers l'autre, puis tous sur le Serpent
  const LX = { rat: [[0, 0], [14, 0], [17, 0.9], [34, 0.9], [37, -0.8], [50, -0.8], [54, 0.2], [146, 0.2], [150, 0.4]], crapaud: [[0, 0], [22, 0], [25, -0.9], [42, -0.9], [45, 0.9], [72, 0.9], [76, 0]], hibou: [[0, 0], [30, 0], [33, 0.9], [52, 0.9], [55, -0.9], [96, -0.9], [100, 0]], serpent: [[0, 0.2], [40, 0.2], [43, -0.9], [60, -0.9], [63, 0.3], [140, 0.3], [143, -0.8], [152, -0.8], [155, 0.5]] };
  const LY = { rat: [[0, 0], [140, 0], [144, 1], [TOMBE + 14, 1], [TOMBE + 24, 1.1]], crapaud: [[0, 0], [142, 0], [146, 1], [TOMBE + 24, 1.1], [OUVRE - 8, 1], [OUVRE, 0]], hibou: [[0, 0], [144, 0], [148, 1], [TOMBE + 24, 1.1]], serpent: [[0, 0], [150, 0], [156, -0.9], [COND - 6, -0.9], [COND, -0.4]] };
  const cadre = (c, i, f, y, h, o) => {
    const n = ORD[i], sg = i % 2 ? 1 : -1, yc = y + Math.min(h, HB * 1.12) / 2, pli = 9, bas = i === 3 ? 60 : 0; D.clip(c, [[-20, y - pli * sg], [1100, y + pli * sg], [1100, y + h - pli * sg + bas], [-20, y + h + pli * sg + bas]], () => {
      const co = o.co || COUL[n]; D.rayons(c, i % 2 ? 760 : 320, yc, 18, co[0], co[1], i + f * 0.003, 1900); const p = { lx: kf(f, LX[n]), ly: kf(f, LY[n]), souffle: f * 0.09 + i, h: 0.2 * Math.sin(f * 0.1), sourire: 0.5, cligne: { rat: (f > 56 && f < 60) || (f > 204 && f < 208), crapaud: (f > 80 && f < 84) || (f > 190 && f < 194), hibou: (f > 106 && f < 110) || (f > 214 && f < 218), serpent: f > 176 && f < 181 }[n] ? 1 : 0, tete: 0 };
      if (n === 'rat') TR.pose(c, n, 286, yc + 62, 0.68, Object.assign(p, { lourd: 0.3 })); else if (n === 'crapaud') TR.pose(c, n, 772, yc + 118, 0.70, Object.assign(p, { lourd: 0.12, sourire: 0.25 })); else if (n === 'hibou') TR.pose(c, n, 330, yc + 40, 0.70, Object.assign(p, { lourd: 0.2 }));
      else { const peur = E.back(seg(f, COND, COND + 8)); TR.pose(c, n, 860, yc + 60 + 12 * peur, 0.98, Object.assign(p, { miroir: 1, lx: -p.lx, lourd: f > 158 ? 0.04 : 0.32, langue: 0, sourire: f > COND ? 0 : 0.4, pupille: f > COND ? 0.5 : f > 158 ? 0.7 : 1, bouche: 0.42 * peur, corps: TR.corps(f * 0.05) })); if (f > 176) { const g = seg(f, 176, 232); c.save(); c.translate(690, yc - 84 + 190 * E.in2(g)); c.scale(0.8, 0.8); if (g < 1) TR.H.forme(c, [[0, -44, 1], [26, 6], [0, 34], [-26, 6]], '#bfe0e6', 9); c.restore(); } }
    });
    c.strokeStyle = INK; c.lineWidth = 18; c.beginPath(); c.moveTo(-20, y - pli * sg); c.lineTo(1100, y + pli * sg); c.stroke();
  };
  V.film('pas-moi', { images: N, appel: A, dessine: (c, f) => {
    const [sx, sy] = [V.sec(f, COND, 30, 16), V.sec(f, 162, 14, 12), V.sec(f, ROUGE, 20, 16)].reduce((a, b) => [a[0] + b[0], a[1] + b[1]], [0, 0]); c.save(); c.translate(sx, sy); const ouvre = E.io3(seg(f, OUVRE, OUVRE + 24));
    if (ouvre < 1) {
      c.fillStyle = D.NOIR; c.fillRect(-50, -50, 1180, 2020);
      ORD.forEach((n, i) => { const ar = seg(f, [-16, -13, -10, -7][i], [-7, -4, -1, 3][i]), dx = (i % 2 ? 1 : -1) * 1200 * (1 - E.back(ar)); let y = Y0 + i * HB, h = i === 3 ? 1920 - y : HB; if (i === 3 && f >= TOMBE) { const g = seg(f, TOMBE, TOMBE + 24); y += 60 * E.back(seg(g, 0, 0.3)) + 1300 * E.in3(seg(g, 0.25, 1)); } if (f >= TOMBE + 24) { /* les trois qui restent prennent la place */ const g = E.back(seg(f, TOMBE + 26 + i * 3, TOMBE + 42 + i * 3)); if (i < 3) { const hh = lerp(HB, 535, g); y = Y0 + i * hh; h = i === 2 ? 1920 - y : hh; } }
        if (i === 1 && ouvre > 0) { y = lerp(y, -20, ouvre); h = lerp(h, 1960, ouvre); } else if (ouvre > 0) y += (i < 1 ? -1 : 1) * 1300 * ouvre;
        c.save(); c.translate(dx, 0); if (!(i === 1 && ouvre > 0)) cadre(c, i, f, y, h, {}); c.restore(); });
      if (ouvre > 0) { c.save(); const y = lerp(Y0 + 535, -20, ouvre), h = lerp(535, 1960, ouvre); c.beginPath(); c.rect(-20, y, 1120, h); c.clip(); visage(c, f, lerp(772, 540, ouvre), lerp(Y0 + 535 + 298, 1030, ouvre), lerp(0.70, 1.14, ouvre)); c.restore(); c.strokeStyle = INK; c.lineWidth = 18; c.beginPath(); c.moveTo(-20, y); c.lineTo(1100, y); c.moveTo(-20, y + h); c.lineTo(1100, y + h); c.stroke(); }
      const non = L('NOT ME.', 'PAS MOI.'), T = (s, i, ta, x, col, dy) => V.gros(c, s, x, Y0 + HB * i + HB / 2 + 6 + (dy || 0), ta, f, DIT[i], { rot: i % 2 ? 0.03 : -0.03, col, fort: 12, large: 440, fin: i === 3 ? COND + 14 : TOMBE + 26 }); T(non, 0, 122, 836); T(non, 1, 122, 250); T(non, 2, 122, 776); T(L('…WHAT?', '…QUOI ?'), 3, 146, 268, C.RED, -78);
      if (f < TOMBE + 24) { c.save(); if (f >= TOMBE) { const g = seg(f, TOMBE, TOMBE + 24); c.translate(0, 60 * E.back(seg(g, 0, 0.3)) + 1300 * E.in3(seg(g, 0.25, 1))); } V.tampon(c, L('GUILTY', 'COUPABLE'), 560, Y0 + HB * 3 + 178, 132, f, COND, { rot: -0.1 }); c.restore(); }
    } else visage(c, f, 540, 1030 + 56 * E.io2(seg(f, FIN - 8, FIN + 12)), 1.14);
    c.restore();
    // le titre : la question, puis la vérité
    if (f < COND + 20) V.titre(c, [[L('WHO BETRAYED US?', 'QUI NOUS A TRAHIS ?'), { fin: COND + 18 }]], 540, 206, 116, f, null); if (f >= FAUX) V.titre(c, [[L("IT WASN'T HIM.", "CE N'ÉTAIT PAS LUI."), { fond: C.RED, col: C.CREAM, fin: FIN - 2 }]], 540, 206, 122, f, FAUX);
    V.souhait(c, f, A, { y: 190, b: 1490, sy: 1254 }); V.grain(c, 0.5);
  }, sons: [
    [0, 'choc', -1, 0, 0, 1.2, { taille: 0.5, salle: 0.2 }], [3, 'volets', -8, 0, 0, 0.5, {}], [16, 'regard', -9, -0.5, 0], [25, 'regard', -9, 0.4, 2], [35, 'regard', -9, -0.4, 4], [45, 'regard', -9, 0.4, 5],
    [62, 'couic', -3, -0.4, 0], [62, 'tampon', -1, -0.3, 0], [87, 'coassement', -3, 0.4, 0], [87, 'tampon', -1, 0.3, -2], [112, 'hulule', -4, -0.4, 0], [112, 'tampon', -1, -0.3, 1], [148, 'regard', -7, 0, -3], [162, 'tampon', 2, 0.2, -4, 0, { rouge: 1, gros: 1 }], [178, 'goutte', -5, 0.3, 0], [232, 'goutte', -4, 0.3, -5],
    [COND, 'tampon', 5, 0, -5, 0, { rouge: 1, gros: 1, baisse: 4 }], [COND, 'jeu:accuse', 0, 0, 0], [COND, 'choc', 0, 0, 0, 1.2, { taille: 0.7 }], [TOMBE, 'jeu:mini_borgne_porte', -4, 0, 0], [TOMBE + 6, 'glisse', -4, 0, 0, 0.5, {}], [TOMBE + 44, 'sourd', -2, 0, -4], [FAUX, 'tampon', 2, 0, -2, 0, { rouge: 1 }], [FAUX + 14, 'grillon', -14, 0.5, 0, 0.7],
    [OUVRE + 8, 'souffle', -5, 0, 0, 0.7, {}], [ROUGE, 'choc', 4, 0, -2, 2.4, { taille: 1, baisse: 4 }], [ROUGE + 4, 'rugit', -4, 0, -3], [CLIN + 1, 'oeil_cligne', -4, 0.4, 0, 0.24, {}]],
    musique: [['mus:b.wav', 96 * 25 / 60, 0, COND, -2, 0.0, 0.03], ['mus:b.wav', (166) * 25 / 60, ROUGE, N, -3, 0.01, 0.25]] });
  // « c'était pas moi » : il regarde ailleurs, puis il revient pour le clin d'œil
  function innocent(f) { const a = A.t['01b'] - 5; return E.io2(seg(f, a, a + 6)) * (1 - E.io2(seg(f, A.fin['01b'] - 6, A.fin['01b']))); }
  // le Crapaud en gros plan : il sourit, l'ombre pousse des cornes, puis ses yeux virent au rouge
  function visage(c, f, x, y, k) { const r = E.io2(seg(f, OUVRE + 18, OUVRE + 44)), rouge = seg(f, ROUGE, ROUGE + 8), z = lerp(1, 1.05, E.out4(seg(f, ROUGE, ROUGE + 9))); D.rayons(c, 540, y - 60, 18, mixc(COUL.crapaud[0], '#7a1d24', rouge), mixc(COUL.crapaud[1], INK, rouge), 0.1 + f * 0.004, 2200); c.save(); c.translate(540, y + 130); c.scale(1.25, 1.25); V.ombre(c, 'crapaud', f, r, 'rgba(13,11,16,' + 0.75 * r + ')'); c.restore();
    const o = { souffle: f * 0.1, sourire: lerp(0.95, 1.12, r) * E.io2(seg(f, OUVRE - 4, OUVRE + 10)) + 0.25 * (1 - E.io2(seg(f, OUVRE - 4, OUVRE + 10))), dents: lerp(0, 1, E.back(seg(f, OUVRE + 16, OUVRE + 32))), lourd: kf(f, [[0, 0.12], [OUVRE, 0.26], [OUVRE + 22, 0.26], [OUVRE + 30, 0]]), lx: -1.1 * innocent(f), ly: -0.7 * innocent(f), demon: rouge * 0.55, mechant: r, bouche: 0.8 * V.bouche(A.S, 'crapaud', f) }; TR.pose(c, 'crapaud', x, y, k * z, o); if (f > CLIN && f < CLIN + 14) { c.save(); c.beginPath(); c.rect(540, 0, 540, 1920); c.clip(); TR.pose(c, 'crapaud', x, y, k * z, Object.assign({}, o, { cligne: 1 })); c.restore(); } }
})();
