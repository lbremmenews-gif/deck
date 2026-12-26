// 13. « Quand la lumière s'allume, tu es un cactus. » : la Zone 51. Un seul joueur a les jumelles ; c'est le traître.
(function () {
  const V = window.V, CN = window.CN, C = CN.col, E = CN.E, L = V.L, { seg, lerp, mixc } = CN;
  const A = 0, B = 165, CC = 290, DD = 555, EE = 775, FIN = 905, N = FIN + 135;
  const P = [[A, 'zone51', 980, { cx: 0.45, z: 1.06 }], [B, 'zone51', 425, { cx: 0.32, z: 1.06 }], [CC, 'zone51', 640, { cx: 0.40, z: 1.0 }], [DD, 'zone51', 1230, { cx: 0.46, z: 1.06 }], [EE, 'zone51', 2570, { cx: 0.76, z: 1.06 }]];
  // quand la lumière est allumée, dans la prise
  const LUM = [[1035, 1185], [470, 545], [775, 925], [1345, 1475]];
  const lum = f => { const q = V.plan(P, f); return LUM.some(([a, b]) => q.n >= a && q.n < b) ? 1 : 0; };
  const VU = { hibou: [[B + 48, B + 125], [DD + 150, EE]], serpent: [[DD + 150, EE]] };
  const peur = { pupille: 0.55, bouche: 0.4, sourire: 0, lourd: 0 }, calme = { pupille: 1, bouche: 0, sourire: 0.4, lourd: 0.1 };
  const K = {
    rat: [[0, { lx: 0.4 }], [52, { lx: 0, pupille: 0.8, lourd: 0 }], [B, { lx: 0.6 }], [B + 55, { lx: 0.9 }], [CC, { lx: 0, ly: -0.4, lourd: 0.35 }], [CC + 118, { pupille: 0.5, lourd: 0, ly: 0 }], [CC + 126, { bouche: 1, sourire: 0, d: 4 }], [CC + 160, { bouche: 0, sourire: 0.4, pupille: 1 }], [DD, { lx: 0.3, ly: 0 }], [DD + 150, { lx: 1, pupille: 0.7 }], [EE, { lx: 0.7, ly: 0.2, lourd: 0.35, sourire: 0 }]],
    crapaud: [[0, { lx: -0.2 }], [52, { lx: 0, lourd: 0 }], [B, { lx: 0.2, lourd: 0.1 }], [CC, { lx: -0.8 }], [DD, { lx: 0, sourire: 0.6, lourd: 0.3 }], [DD + 40, { lx: 0.9 }], [DD + 80, { lx: -0.9 }], [DD + 112, { lx: 0, sourire: 1.05, mechant: 0.8 }], [DD + 158, { sourire: 1.15, mechant: 1 }], [EE, { lx: 0, sourire: 1.1, mechant: 0, lourd: 0.3 }]],
    hibou: [[0, { lx: -0.4 }], [52, { lx: 0 }], [B + 48, peur], [CC, calme], [CC + 4, { lx: -0.9 }], [DD, { lx: 0 }], [DD + 150, peur], [EE, { pupille: 1, bouche: 0, sourire: 0, lourd: 0.45, lx: -0.9 }]],
    serpent: [[0, { lx: 0.2 }], [52, { lx: -0.2, lourd: 0 }], [CC, { lx: -0.9 }], [DD, { lx: 0 }], [DD + 150, peur], [EE, { pupille: 1, bouche: 0, sourire: 0, lourd: 0.45, lx: -0.9 }]]
  };
  const T = [[0, B, [[L('WHEN THE LIGHT COMES ON,', 'QUAND LA LUMIÈRE S’ALLUME,'), {}], [L('YOU’RE A CACTUS.', 'TU ES UN CACTUS.'), { fond: C.GREEN, col: C.CREAM, k: 1.1 }]]], [B, CC, [[L('YOU MOVE? YOU GO BACK.', 'TU BOUGES ? TU RECULES.'), { fond: C.RED, col: C.CREAM }]]], [CC, DD, [[L('ONE PLAYER GETS THE BINOCULARS.', 'UN SEUL A LES JUMELLES.'), {}], [L('He tells you when to stop.', 'C’est lui qui crie « Stop ! ».'), { fond: C.YELLOW, k: 0.9 }]], { pas: 46 }], [DD, EE, [[L('UNLESS HE’S THE TRAITOR.', 'SAUF SI C’EST LE TRAÎTRE.'), { fond: C.RED, col: C.CREAM, k: 1.05 }]]], [EE, FIN, [[L('GUESS WHO MADE IT.', 'DEVINE QUI EST ARRIVÉ.'), {}]]]];
  V.film('cactus', { images: N, prises: f => f < FIN ? V.prises(P)(f) : [], dessine: (c, f) => {
    c.fillStyle = '#3a2f63'; c.fillRect(0, 0, 1080, 1920); const l = lum(f); const [sx, sy] = [V.sec(f, B + 50, 16, 12), V.sec(f, DD + 152, 22, 16)].reduce((a, b) => [a[0] + b[0], a[1] + b[1]], [0, 0]); c.save(); c.translate(sx, sy);
    if (f < FIN) V.fenetre(c, P, f, 0, 626, 1080, 1294);
    if (f < FIN) V.webcams(c, f, K, { par: (n, g, i, R) => { const vu = (VU[n] || []).some(([a, b]) => g >= a && g < b), q = V.plan(P, g), a = vu ? 0 : LUM.reduce((m, [d, e]) => Math.max(m, seg(q.n, d - 2 + i * 2, d + 8 + i * 2) * (1 - seg(q.n, e, e + 4))), 0); return Object.assign({ fond: vu ? ['#ff5a3c', '#8d1f1a'] : l ? ['#f1d27a', '#d9a93f'] : undefined, surimp: x => { V.cactus(x, n, R[0], R[1], R[2], R[3], a, g); } }, n === 'crapaud' && g > DD + 170 && g < EE ? { demon: seg(g, DD + 170, DD + 178) * 0.5 } : {}, { cligne: l && !vu ? 0 : undefined }); } }); c.restore();
    if (f > CC + 124 && f < CC + 168) V.bulle(c, 'STOP!', 330, 700, 84, 150, 560, f, CC + 124, { fin: CC + 168, fond: C.YELLOW }); V.titres(c, T, f); V.final(c, f, FIN, N, K, 'crapaud', { fond: '#3a2f63' }); V.grain(c, 0.42); V.noir(c, f, N);
  }, sons: () => [[0, 'choc', -4, 0, 0, 0.8, { taille: 0.4 }], [55, 'tampon', -3, 0, 2], [B, 'tampon', -1, 0, -2, 0, { rouge: 1 }], [CC, 'tampon', -3, 0, 0], [CC + 46, 'tampon', -4, 0, 2], [CC + 124, 'couic', -2, -0.6, 3], [DD, 'tampon', 1, 0, -4, 0, { rouge: 1, gros: 1 }], [DD + 170, 'coassement', -3, -0.2, -5], [EE, 'tampon', -2, 0, 0], [EE + 50, 'coassement', -3, -0.2, 0]].concat(V.sonsCarton(FIN, N)),
    jeu: P.map((q, i) => [q[1], q[0], q[2], q[2] + ((P[i + 1] || [FIN])[0] - q[0]), 1, {}, -1]), musique: [['jeu:zone_secrete', 0, 0, FIN + 4, -5, 0.02, 0.1], ['mus:b.wav', 166 * 25 / 60, FIN, N, -4, 0.01, 0.3]] });
})();
