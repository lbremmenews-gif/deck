// Le Péage (case de combat, une fois sur trois) : des anges barrent la case derrière une barrière. Les réponses sont des choses du lieu :
// l'épée plantée dans le nuage (combattre), le tronc du péage (payer), et quatre sacs de pierres, un par joueur (le fardeau).
window.SCENES = window.SCENES || {};
window.SCENES.lieu_peage = S => {
  const { C, K } = S, G = window.CARTE;
  S.sansFiche();
  S.textes({
    name: 'Le Péage', mode: 'Public', vocal: false,
    text: "Des anges barrent la case. Le passage coûte 25 pièces chacun, ou 2 cartes mortes à un volontaire. Sinon, on se bat.",
    rules: "Vote à patte levée. Chaque sac désigne un joueur, qui portera le fardeau : 2 cartes mortes dans son jeu. Nul ne le porte sans l'avoir voté lui-même. En cas d'égalité, le Chef tranche.",
    options: [{ label: 'Combattre', text: 'Les anges attaquent : un combat ordinaire.' }, { label: 'Payer 25 pièces chacun', text: 'Pas de combat, pas de cartes non plus.' },
      { label: 'Le Rat', text: 'Porte le fardeau : 2 cartes mortes dans son jeu.' }, { label: 'Le Crapaud', text: 'Porte le fardeau : 2 cartes mortes dans son jeu.' }, { label: 'Le Hibou', text: 'Porte le fardeau : 2 cartes mortes dans son jeu.' }, { label: 'Le Serpent', text: 'Porte le fardeau : 2 cartes mortes dans son jeu.' }],
  });
  S.layout('objets');
  S.decor((x, r) => {
    G.ciel(S, x, { ground: 640, seed: 41, heure: 'matin', sx: 470, sy: 300 });
    [[180, 0.8], [760, 0.8], [470, 1.05]].forEach(a => S.P.ombre(x, a[0], 652, 110 * a[1], 16, 0.3, '#5a4a7a'));
    // trois anges derrière la barrière, sans hâte
    // les deux du bord, sans ailes déployées ; celui du milieu, ailes ouvertes, un peu en avant
    [[180, 330, 0.8], [760, 330, 0.8]].forEach(a => G.ange(S, x, r, a[0], a[1], a[2], { robe: 250, noWings: true }));
    G.ange(S, x, r, 470, 280, 1.05, { robe: 230 });
    // la barrière : deux poteaux, une barre rayée
    [190, 760].forEach(px => { G.reflet(S, x, r, [[px - 14, 420], [px + 14, 420], [px + 16, 650], [px - 16, 650]], ['#a89c88', '#f6efdf', '#c9bea8', '#8a7e6c'], [px - 16, 0, px + 16, 0], 4); G.reflet(S, x, r, K.ellipsePts(px, 414, 18, 12, 20), G.OR, [px - 14, 404, px + 14, 424], 3); });
    // la barre rayée, ronde : claire dessus, ombrée dessous
    const barre = [[176, 470], [776, 462], [778, 496], [178, 504]];
    S.P.portee(x, c => { c.beginPath(); barre.forEach((p, i) => i ? c.lineTo(p[0], p[1]) : c.moveTo(p[0], p[1])); c.fill(); }, 8, 22, 10, 0.25, '#2a2a50');
    G.reflet(S, x, r, barre, ['#fffaf0', '#efe4c8', '#b9ab8e'], [0, 464, 0, 502], 0);
    S.P.dans(x, r, barre, 0, () => { for (let i = 0; i < 6; i++) G.reflet(S, x, r, [[200 + i * 96, 460], [240 + i * 96, 459], [226 + i * 96, 508], [186 + i * 96, 509]], ['#e8604a', '#c2412b', '#7c2420'], [0, 462, 0, 504], 0); x.save(); x.globalAlpha = 0.5; S.K.line(x, r, [[180, 474], [772, 466]], 3, '#ffffff', 1); x.restore(); });
    K.shape(x, r, barre, null, 4);
    G.ecriteau(S, x, r, 470, 552, 230, 44, ['PÉAGE'], { size: 20, color: C.RED });
    [[170, 866], [750, 850], [130, 902], [330, 902], [530, 902], [730, 902]].forEach(q => S.P.ombre(x, q[0], q[1], 70, 12, 0.32, '#5a4a7a'));
    G.lumiere(S, x, { cx: 470, cy: 520 });
    S.support(x, r, 'pierre');
  });
  // l'épée plantée dans le nuage : combattre
  const sword = S.piece('epee', 690, 560, 120, 300, (x, r) => {
    S.P.ombre(x, 750, 850, 40, 7, 0.4, '#3a4a7a');
    G.reflet(S, x, r, [[742, 590], [758, 590], [762, 820], [750, 846], [738, 820]], G.METAL, [738, 0, 762, 0], 4);
    K.line(x, r, [[750, 600], [750, 812]], 1.6, C.INK, 0.3);
    G.reflet(S, x, r, [[706, 578], [794, 578], [794, 596], [706, 596]], G.OR, [0, 578, 0, 596], 4);
    G.reflet(S, x, r, [[742, 540], [758, 540], [758, 578], [742, 578]], ['#3e2414', '#8a5a36', '#4a2c1a'], [742, 0, 758, 0], 3.5); G.reflet(S, x, r, K.ellipsePts(750, 534, 12, 10, 18), G.OR, [740, 524, 760, 544], 3);
  });
  S.objet({ option: 0, piece: sword, tag: [740, 760, 270, 104], son: 'coup_1' });
  // le tronc du péage : payer
  const box = S.piece('tronc', 60, 510, 220, 370, (x, r) => {
    G.reflet(S, x, r, [[164, 680], [176, 680], [178, 860], [162, 860]], G.BOIS, [162, 0, 178, 0], 3);
    S.P.forme(x, r, [[96, 566], [244, 562], [250, 680], [90, 684]], '#b07a4a', '#5a3820', 5);
    S.P.forme(x, r, [[90, 600], [250, 597], [250, 612], [90, 615]], '#f0c552', '#a87a22', 3); S.P.forme(x, r, [[92, 652], [248, 650], [249, 664], [91, 667]], '#f0c552', '#a87a22', 3);
    K.shape(x, r, [[140, 580], [200, 579], [200, 590], [140, 591]], C.INK, 0);
    S.text(x, '25', 170, 638, 30, C.BRASS, { spacing: 2 });
    [[120, 556], [150, 552], [210, 554]].forEach(q => G.reflet(S, x, r, K.ellipsePts(q[0], q[1], 13, 5, 16), G.OR, [q[0], q[1] - 5, q[0], q[1] + 5], 2.5));
  });
  S.objet({ option: 1, piece: box, tag: [190, 760, 280, 104], son: 'or' });
  // quatre sacs de pierres, un par joueur : le fardeau
  [130, 330, 530, 730].forEach((cx, i) => {
    const sack = S.piece('sac_' + i, cx - 70, 790, 140, 120, (x, r) => {
      const sac = [[cx - 46, 900], [cx - 54, 856], [cx - 30, 820], [cx - 12, 812], [cx + 12, 812], [cx + 30, 820], [cx + 54, 856], [cx + 46, 900]];
      G.reflet(S, x, r, sac, ['#e2cfa4', '#b8a27c', '#7a6648'], [cx - 30, 812, cx + 30, 900], 4.5);
      S.P.dans(x, r, sac, 0, () => { x.save(); x.globalAlpha = 0.3; [-20, 0, 22].forEach(d => K.line(x, r, [[cx + d * 0.4, 822], [cx + d, 896]], 1.6, C.INK, 1.5)); x.restore(); });
      // le col, serré par une ficelle ; des pierres qui pèsent dedans
      G.reflet(S, x, r, [[cx - 14, 812], [cx - 20, 794], [cx + 20, 794], [cx + 14, 812]], ['#e2cfa4', '#9c8662'], [0, 794, 0, 812], 3);
      K.line(x, r, [[cx - 18, 814], [cx + 18, 812]], 4, '#7a4a2a', 0.3);
      [[cx - 8, 866, 10, 7], [cx + 14, 876, 8, 6]].forEach(q => G.reflet(S, x, r, K.ellipsePts(q[0], q[1], q[2], q[3], 16), ['#b4a88e', '#6e6452'], [q[0], q[1] - q[3], q[0], q[1] + q[3]], 2.5));
    });
    S.objet({ option: 2 + i, piece: sack, tag: [cx, 952, 180, 70], son: 'chaine', bob: i % 2 ? 2 : -2, bobT: 3.4, phase: i * 0.7 });
  });
  // les yeux des anges clignent, chacun à son rythme
  const lids = k => S.piece('paupieres_' + k, 130, 220, 680, 160, (x, r) => [[180, 330, 0.8], [470, 280, 1.05], [760, 330, 0.8]].forEach((a, i) => { if (i === k) G.ange(S, x, r, a[0], a[1], a[2], { noWings: true, noHalo: true, robe: 60, open: 0 }); }));
  [0, 1, 2].forEach(k => S.calque({ frames: ['', lids(k)], durees: [2.6 + k * 0.9, 0.16], phase: k * 1.3 }));
  G.vie(S, { sx: 470, sy: 300, ground: 640 });
  S.bruit('ange_elan', 7.5, 0.12, 2);
};
