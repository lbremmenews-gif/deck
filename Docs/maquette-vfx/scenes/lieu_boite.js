// « La Boîte de Schrödinger » (Loïc, 26 décembre) : l'expérience du chat mort et vivant, dans un vieux laboratoire. Une boîte ronronne sous la
// lampe ; son couvercle se soulève, deux yeux regardent. À côté, un rouleau de ruban adhésif sur un tabouret. On clique la boîte (l'ouvrir) ou le
// ruban (la refermer). Il y a déjà des chats partout, si on regarde bien : sur le tableau, dans le bocal, à la fenêtre, dans un tiroir.
window.SCENES = window.SCENES || {};
window.SCENES.lieu_boite = S => {
  const { C, K, P } = S, G = window.CARTE, L = window.LABO, { at, rect, OR, GRIS, NUIT } = L, INK = C.INK;
  S.sansFiche();
  S.textes({
    name: 'La Boîte de Schrödinger', mode: 'Public', vocal: false,
    text: "Dans un vieux laboratoire, une boîte ronronne. L'étiquette : « Chat mort et vivant. Ne pas vérifier. »",
    rules: 'À égalité, le Chef tranche.',
    options: [{ label: 'Ouvrir la boîte', text: 'Juste pour voir.' }, { label: 'Refermer la boîte', text: "Trois tours de ruban adhésif, et on n'en parle plus." }]
  });
  S.layout('objets');
  const BX = 362, SOL = 938;   // le milieu de la boîte, le sol devant elle

  S.decor((x, r) => {
    L.decor(S, x, r, { trou: true });
    // le bocal où il fait noir (ses yeux sont une pièce), et une fiole
    L.bocal(S, x, r, 146, 508, 92, 136, '#201c30', 388, '#2f7a55');
    // le trou d'un tiroir, sous la paillasse : deux yeux y attendent
    P.forme(x, r, rect(1692, 822, 1890, 916), '#17142a', '#0f0d1c', 5);
    // sur la paillasse : le microscope, la cornue
    { P.ombre(x, 1626, 690, 70, 9, 0.4, L.OMBRE); P.forme(x, r, [[1582, 688], [1590, 670], [1664, 670], [1674, 688]], '#4b4660', '#2c2840', 4.5); G.reflet(S, x, r, [[1642, 672], [1660, 672], [1668, 612], [1650, 580], [1634, 588], [1648, 616]], ['#7d7688', '#e8e4f0', '#5c566c'], [1634, 0, 1668, 0], 4.5); P.forme(x, r, rect(1592, 640, 1650, 650), '#5c566c', '#2c2840', 4); at(x, 1626, 600, 0.42, 1, () => { G.reflet(S, x, r, rect(-13, -56, 13, 34), G.OR, [-13, 0, 13, 0], 4.5); G.reflet(S, x, r, rect(-9, -72, 9, -56), G.METAL, [-9, 0, 9, 0], 4); }); }
    { L.fiole(S, x, r, 1770, 690, 1.12, 'rgba(210,84,140,0.8)'); L.bocal(S, x, r, 1868, 690, 70, 92, 'rgba(110,190,120,0.8)', 636, '#e8b23c'); }

    // l'expérience : le compteur, le poison, le marteau armé au-dessus ; un fil part dans la boîte
    P.chainette(x, r, 58, 752, 196, 806, 34, 9, INK); P.chainette(x, r, 58, 752, 196, 806, 34, 4, '#c2412b');
    G.reflet(S, x, r, rect(78, 638, 90, 776), G.METAL, [78, 0, 90, 0], 4); P.forme(x, r, rect(72, 766, 146, 778), '#5c566c', '#2c2840', 4);
    // des empreintes : quelqu'un est déjà sorti
    [[606, 974, 0.9], [668, 1002, 0.95], [742, 984, 1], [812, 1010, 1.05], [892, 990, 1.1], [966, 1014, 1.12]].forEach((q, i) => L.empreinte(x, r, q[0], q[1], q[2], 1.5 + (i % 2 ? 0.14 : -0.1), '#2a2136', 0.62));
    P.ombre(x, BX + 6, SOL + 4, 262, 26, 0.55, L.OMBRE); P.ombre(x, 772, 940, 108, 15, 0.45, L.OMBRE);
    L.lumiere(S, x);
    S.support(x, r, 'feuille');
  });

  // ---------- la lampe, qui balance
  S.calque({ frames: [L.lampe(S)], rot: 1.4, rotT: 5.2, py: 0 });

  // ---------- le compteur et son aiguille qui s'affole, le poison sous le marteau
  const compteur = k => S.piece('compteur_' + k, -6, 690, 96, 92, (x, r) => { P.forme(x, r, rect(6, 716, 74, 774), '#e8b23c', '#b5761f', 4.5); K.blob(x, r, 40, 740, 23, 17, '#fffaf0', 3.6); K.line(x, r, [[40, 752], [40 + [-15, 4, 16][k], 730]], 3.4, '#c2412b', 0.1); K.blob(x, r, 40, 753, 3.4, 3.4, INK, 0); [[18, 766, '#c2412b'], [62, 766, '#4f7f55']].forEach(q => K.blob(x, r, q[0], q[1], 3.6, 3.6, q[2], 2)); K.line(x, r, [[24, 716], [24, 702], [56, 702], [56, 716]], 6.5, INK, 0.2); });
  { const c = [0, 1, 2].map(compteur); S.calque({ frames: [c[0], c[1], c[0], c[2], c[1], c[2], c[0]], durees: [0.9, 0.12, 0.5, 0.1, 0.16, 0.24, 0.7], sons: ['', 'foire_tic', '', 'foire_tic', '', 'foire_tic', ''], volume: 0.12 }); }
  const marteau = S.piece('marteau', 34, 588, 112, 80, (x, r) => { K.line(x, r, [[86, 648], [120, 620]], 12, INK, 0.2); K.line(x, r, [[86, 648], [120, 620]], 5.5, '#a06a3e', 0.2); at(x, 119, 620, -0.66, 1, () => G.reflet(S, x, r, rect(-10, -18, 10, 18), G.METAL, [0, -18, 0, 18], 4.2)); K.blob(x, r, 84, 650, 7, 7, '#e8b23c', 3.5); });
  S.calque({ frames: [marteau], rot: 3, rotT: 1.7, px: 0.446, py: 0.775 });
  const poison = S.piece('poison', 88, 690, 60, 92, (x, r) => { L.fiole(S, x, r, 118, 770, 0.7, 'rgba(120,200,90,0.9)'); L.crane(x, r, 118, 755, 0.72); });
  S.calque({ frames: [poison] });

  // ---------- les yeux du bocal, ceux du tiroir : ils clignent chacun à leur heure
  const yeux = (nom, cx, cy, e, rad, o) => { const f = k => S.piece(nom + '_' + k, cx - e - rad - 8, cy - rad - 8, (e + rad + 8) * 2, rad * 2 + 16, (x, r) => [-1, 1].forEach(s => { if (k === 'clos') K.line(x, r, [[cx + s * e - rad * 0.8, cy], [cx + s * e, cy + rad * 0.3], [cx + s * e + rad * 0.8, cy]], 4, '#cfc6da', 0.2); else window.cardCats.oeil(x, r, cx + s * e, cy, rad, { iris: o.iris || C.YELLOW, pup: 1.1, lx: k === 'g' ? -1.3 : k === 'd' ? 1.3 : 0, ly: k === 'b' ? 1 : 0 }); })); const [m, g, d, z] = ['m', 'g', 'd', 'clos'].map(f); S.calque({ frames: [m, z, m, g, d, z], durees: o.durees, phase: o.phase || 0 }); };
  yeux('bocal', 146, 448, 19, 13, { durees: [2.2, 0.13, 1.4, 1.1, 0.9, 0.13], phase: 0.7 });
  yeux('tiroir', 1790, 868, 25, 16, { durees: [1.6, 0.13, 2.6, 0.8, 1.2, 0.13], phase: 2.1, iris: '#8fd08a' });

  // ---------- le chat noir, couché sur le tableau ; sa queue bat devant
  const qn = S.piece('queue_tableau', 560, 118, 110, 180, (x, r) => L.queue(x, r, [[636, 138], [612, 168], [606, 208], [622, 240], [604, 264]], 15, NUIT));
  S.calque({ frames: [qn], rot: 7, rotT: 3.1, px: 0.69, py: 0.11 });
  const noir = k => S.piece('perche_' + k, 580, 10, 250, 176, (x, r) => L.perche(x, r, 706, 148, 1.02, { col: NUIT, clair: C.CREAM, dort: k === 1 }));
  { const a = noir(0), b = noir(1); S.calque({ frames: [a, b, a, b], durees: [2.7, 0.14, 1.9, 2.4] }); }

  // ---------- le chat roux regarde la lune ; sa queue pend sous l'appui
  const roux = S.piece('fenetre', 1670, 380, 150, 190, (x, r) => L.deDos(x, r, 1744, 556, 1, { col: OR, raies: 1 }));
  S.calque({ frames: [roux] });
  const qr = S.piece('queue_fenetre', 1720, 536, 110, 160, (x, r) => L.queue(x, r, [[1764, 552], [1784, 584], [1778, 622], [1758, 650], [1772, 676]], 14, OR, 1));
  S.calque({ frames: [qr], rot: 8, rotT: 2.6, px: 0.4, py: 0.1, phase: 1 });

  // ---------- la boîte : le couvercle soulevé par une tête, une patte sur le bord, un trou d'où sort la queue
  const boite = S.piece('boite', 126, 490, 480, 470, (x, r) => {
    const face = [[176, 662], [548, 662], [540, 936], [184, 936]];
    // le noir du dedans, puis la tête qui pousse le couvercle
    K.shape(x, r, [[182, 664], [182, 600], [542, 548], [542, 664]], '#14101f', 5);
    // dans le noir, on devine le front roux qui pousse
    x.save(); K.wobblyPath(x, [[184, 664], [184, 606], [542, 554], [542, 664]], r, 0, true); x.clip(); P.forme(x, r, K.ellipsePts(364, 652, 104, 84, 30), '#46281f', '#33201f', 0); [[348, 582, 352, 600], [364, 578, 364, 598], [380, 576, 376, 596]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[2], q[3]]], 6, '#1d1218', 0.3)); x.restore();
    P.forme(x, r, face, L.CARTON[0], L.CARTON[1], 6);
    P.dans(x, r, face, 0, () => { P.brume(x, 662, 694, '70,34,20', 0.4, 0); const g = x.createLinearGradient(176, 0, 548, 0); g.addColorStop(0, 'rgba(90,46,24,0)'); g.addColorStop(0.7, 'rgba(90,46,24,0)'); g.addColorStop(1, 'rgba(90,46,24,0.36)'); x.fillStyle = g; x.fillRect(170, 650, 390, 300); x.save(); x.globalAlpha = 0.22; [[216, 730, 60], [300, 900, 90], [452, 890, 56], [198, 846, 44]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[0] + q[2], q[1] + 1]], 2.4, '#5b2f16', 0.6)); x.restore(); });
    // le ruban du milieu, décollé
    P.forme(x, r, [[334, 662], [392, 662], [394, 760], [382, 750], [370, 764], [356, 752], [338, 762]], '#f4dca0', '#d8b46a', 4);
    // les tampons : un cœur, une tête de mort, le chat entre les deux. Tout est dit, sans un mot
    const tampon = (fn, cx, cy, rot) => at(x, cx, cy, rot, 1, () => { x.save(); x.globalAlpha = 0.86; fn(); x.restore(); });
    tampon(() => { K.shape(x, r, [[0, 21], [-22, -2], [-20, -17], [-9, -20], [0, -10], [9, -20], [20, -17], [22, -2]], '#b8352a', 0); }, 246, 842, -0.1);
    tampon(() => K.line(x, r, [[-10, 24], [10, -24]], 6, '#b8352a', 0.4), 290, 842, 0);
    tampon(() => { K.shape(x, r, [[-17, -4], [-13, -18], [0, -23], [13, -18], [17, -4], [12, 7], [8, 8], [8, 20], [-8, 20], [-8, 8], [-12, 7]], '#b8352a', 0); [-6.5, 6.5].forEach(d => K.blob(x, r, d, -5, 4.2, 5, '#dcae70', 0)); K.line(x, r, [[0, 11], [0, 18]], 2.6, '#dcae70', 0.1); }, 334, 842, 0.08);
    K.shape(x, r, [[206, 802], [374, 800], [376, 884], [208, 886]], null, 0); x.save(); x.globalAlpha = 0.86; x.lineWidth = 5; x.strokeStyle = '#b8352a'; K.wobblyPath(x, [[208, 804], [372, 800], [375, 882], [210, 886]], r, 2.4, true); x.stroke(); x.restore();
    // les trous d'air, et le grand trou de la queue
    [[462, 720], [490, 742], [462, 764]].forEach(q => K.blob(x, r, q[0], q[1], 7.5, 7.5, '#2a1a18', 3)); K.shape(x, r, [[478, 812], [500, 800], [522, 812], [528, 838], [512, 860], [486, 856], [472, 836]], '#1b1220', 4.5);
    // les pattes sur le bord, le couvercle posé sur les oreilles
    [252, 470].forEach(cx => L.patte(x, r, cx, 664, 20, 14, OR));
    P.forme(x, r, [[144, 602], [574, 540], [582, 574], [152, 638]], '#f0c98c', '#c4915a', 6); P.forme(x, r, [[160, 578], [554, 522], [574, 542], [144, 604]], '#dcae70', '#e9c184', 5);
    K.shape(x, r, [[322, 556], [380, 548], [394, 566], [330, 576]], '#f4dca0', 3.6); P.forme(x, r, [[330, 576], [394, 566], [399, 600], [387, 595], [374, 607], [357, 600], [338, 612]], '#f4dca0', '#d8b46a', 3.6);
  });
  S.objet({ option: 0, piece: boite, son: 'miaou', bob: 0 });
  // les yeux dans la fente : ils regardent la table, l'un puis l'autre, et clignent
  const fente = k => S.piece('fente_' + k, 280, 590, 176, 74, (x, r) => { x.save(); x.beginPath(); x.rect(186, 560, 352, 101); x.clip(); [323, 407].forEach((e, i) => { const y = 639 - i * 5; if (k === 'clos') K.line(x, r, [[e - 16, y], [e, y + 5], [e + 16, y]], 4.5, '#d8c9a0', 0.2); else window.cardCats.oeil(x, r, e, y, 21, { iris: '#ffd23c', pup: 1.12, lx: k === 'g' ? -1.4 : k === 'd' ? 1.4 : 0 }); }); x.restore(); });
  { const [m, g, d, z] = ['m', 'g', 'd', 'clos'].map(fente); S.calque({ frames: [m, z, m, d, g, z, m], durees: [1.9, 0.12, 1.2, 1, 1.2, 0.12, 1.4], sons: ['', 'paupiere', '', '', '', 'paupiere', ''], volume: 0.1, devant: true }); }
  // la queue, par le trou
  const qb = S.piece('queue_boite', 480, 690, 170, 170, (x, r) => { L.queue(x, r, [[500, 836], [548, 846], [588, 820], [596, 776], [574, 742]], 19, OR, 1); });
  S.calque({ frames: [qb], rot: 9, rotT: 2.3, px: 0.14, py: 0.86, devant: true });

  // ---------- le ruban adhésif, sur son tabouret
  const ruban = S.piece('ruban', 668, 636, 208, 312, (x, r) => {
    [[704, 800, 688, 936], [840, 800, 856, 936], [748, 800, 742, 918], [798, 800, 804, 918]].forEach((q, i) => { const c = i > 1 ? ['#5b3a22', '#7a4f2e', '#4a2e1a'] : ['#7a4f2e', '#c78a52', '#7a4f2e']; G.reflet(S, x, r, [[q[0] - 8, q[1]], [q[0] + 8, q[1]], [q[2] + 7, q[3]], [q[2] - 7, q[3]]], c, [Math.min(q[0], q[2]) - 8, 0, Math.max(q[0], q[2]) + 8, 0], 4.5); });
    K.line(x, r, [[696, 872], [848, 872]], 13, INK, 0.3); K.line(x, r, [[696, 872], [848, 872]], 6, '#a06a3e', 0.3);
    P.forme(x, r, K.ellipsePts(772, 792, 92, 20, 34), '#c78a52', '#8a5a34', 5); P.forme(x, r, K.ellipsePts(772, 784, 92, 20, 34), '#e0a868', '#c08048', 4.5);
    // le rouleau, debout, un peu de biais ; un bout de ruban pend devant
    K.wobblyPath(x, K.ellipsePts(786, 716, 62, 64, 36), r, 1.6, true); { const g = x.createLinearGradient(724, 650, 850, 780); g.addColorStop(0, '#c98d2e'); g.addColorStop(1, '#8f5a1c'); x.fillStyle = g; } x.fill(); x.lineWidth = 5; x.strokeStyle = INK; x.stroke();
    K.wobblyPath(x, K.ellipsePts(764, 716, 62, 64, 36), r, 1.6, true); { const g = x.createLinearGradient(702, 650, 826, 780); g.addColorStop(0, '#ffe79a'); g.addColorStop(0.5, '#f0bd4a'); g.addColorStop(1, '#cf8f2c'); x.fillStyle = g; } x.fill(); x.lineWidth = 5; x.stroke();
    x.save(); x.globalAlpha = 0.45; [54, 47].forEach(q => { x.lineWidth = 2; K.wobblyPath(x, K.ellipsePts(764, 716, q, q + 2, 30), r, 1.2, true); x.stroke(); }); x.restore();
    P.forme(x, r, K.ellipsePts(764, 716, 36, 38, 28), '#c99057', '#8f5e34', 4.5); P.forme(x, r, K.ellipsePts(770, 716, 28, 32, 26), '#7d5030', '#5f3b22', 4);
    P.forme(x, r, [[708, 742], [716, 764], [712, 812], [714, 846], [704, 838], [694, 850], [686, 840], [690, 800], [696, 756]], '#ffe79a', '#dba23a', 4.5);
  });
  S.objet({ option: 1, piece: ruban, son: 'mini_machin_papier', bob: 0 });

  // ---------- la poussière dans la lumière, et les bruits : ça ronronne
  S.partage('scene_poudre', 110, 380, 520, 560, { bob: 24, bobT: 13, bx: 22, alphaMin: 0.35, alphaT: 5 });
  S.halo(350, 392, 150, { c: 'or', min: 0.55, T: 3.4, sy: 0.7 });
  S.bruit('mini_passager_ronron', 7.5, 0.5, 0.4); S.bruit('mini_passager_miaou', 17, 0.12, 6);
};
