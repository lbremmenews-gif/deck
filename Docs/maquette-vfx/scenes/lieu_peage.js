// Le Péage (case de combat, une fois sur trois) : des anges barrent la case derrière une barrière. Les réponses sont des choses du lieu :
// l'épée plantée dans le nuage (combattre), le tronc du péage (payer), et quatre sacs de pierres, un par joueur (le fardeau).
window.SCENES = window.SCENES || {};
window.SCENES.lieu_peage = S => {
  const { C, K } = S, G = window.CARTE;
  S.sansFiche();
  S.textes({
    name: 'Le Péage', mode: 'Public', vocal: false,
    text: "Des anges barrent la case, sans hâte. Ils laissent passer contre 25 pièces par tête, ou si l'un de vous accepte de porter 2 cartes mortes dans son jeu jusqu'à la fin. Sinon, on se bat. Nul ne porte le fardeau sans l'avoir voté lui-même.",
    rules: "Vote à patte levée. Un sac = le fardeau pour ce joueur : 2 cartes mortes dans son jeu, jusqu'à la fin. Nul ne le porte sans l'avoir voté lui-même. À égalité, le Chef tranche.",
    options: [{ label: 'Combattre', text: 'Les anges attaquent : un combat ordinaire.' }, { label: 'Payer 25 pièces chacun', text: 'Pas de combat, pas de cartes non plus.' },
      { label: 'Le Rat', text: '' }, { label: 'Le Crapaud', text: '' }, { label: 'Le Hibou', text: '' }, { label: 'Le Serpent', text: '' }],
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
    [190, 760].forEach(px => { K.shape(x, r, [[px - 14, 420], [px + 14, 420], [px + 16, 650], [px - 16, 650]], '#e8dfc8', 4); K.blob(x, r, px, 414, 18, 12, C.BRASS, 3); });
    K.shape(x, r, [[176, 470], [776, 462], [778, 496], [178, 504]], C.CREAM, 4);
    for (let i = 0; i < 6; i++) K.shape(x, r, [[200 + i * 96, 468], [240 + i * 96, 467], [226 + i * 96, 501], [186 + i * 96, 502]], C.RED, 0);
    K.shape(x, r, [[176, 470], [776, 462], [778, 496], [178, 504]], null, 4);
    G.ecriteau(S, x, r, 470, 552, 230, 44, ['PÉAGE'], { size: 20, color: C.RED });
    [[170, 866], [750, 850], [130, 902], [330, 902], [530, 902], [730, 902]].forEach(q => S.P.ombre(x, q[0], q[1], 70, 12, 0.32, '#5a4a7a'));
    G.lumiere(S, x, { cx: 470, cy: 520 });
    S.support(x, r, 'pierre');
  });
  // l'épée plantée dans le nuage : combattre
  const sword = S.piece('epee', 690, 560, 120, 300, (x, r) => {
    K.shape(x, r, [[742, 590], [758, 590], [762, 820], [750, 846], [738, 820]], '#dfe4e8', 4);
    K.line(x, r, [[750, 600], [750, 812]], 1.6, C.INK, 0.3);
    K.shape(x, r, [[706, 578], [794, 578], [794, 596], [706, 596]], C.BRASS, 4);
    K.shape(x, r, [[742, 540], [758, 540], [758, 578], [742, 578]], '#7a4a2a', 3.5); K.blob(x, r, 750, 534, 12, 10, C.BRASS, 3);
  });
  S.objet({ option: 0, piece: sword, tag: [740, 760, 270, 104], son: 'coup_1' });
  // le tronc du péage : payer
  const box = S.piece('tronc', 60, 510, 220, 370, (x, r) => {
    K.line(x, r, [[170, 680], [170, 860]], 12, '#5b3f2a', 0.2);
    S.P.forme(x, r, [[96, 566], [244, 562], [250, 680], [90, 684]], '#9a6a40', '#5a3820', 5);
    K.shape(x, r, [[140, 586], [200, 585], [200, 594], [140, 595]], C.INK, 0);
    S.text(x, '25', 170, 638, 30, C.BRASS, { spacing: 2 });
    [[120, 556], [150, 552], [210, 554]].forEach(q => K.blob(x, r, q[0], q[1], 13, 5, C.BRASS, 2.5));
  });
  S.objet({ option: 1, piece: box, tag: [190, 760, 280, 104], son: 'or' });
  // quatre sacs de pierres, un par joueur : le fardeau
  [130, 330, 530, 730].forEach((cx, i) => {
    const sack = S.piece('sac_' + i, cx - 70, 790, 140, 120, (x, r) => {
      K.shape(x, r, [[cx - 46, 900], [cx - 54, 856], [cx - 30, 820], [cx - 12, 812], [cx + 12, 812], [cx + 30, 820], [cx + 54, 856], [cx + 46, 900]], '#b8a27c', 4.5);
      K.line(x, r, [[cx - 16, 816], [cx + 16, 816]], 4, C.INK, 0.3);
      K.blob(x, r, cx - 8, 866, 10, 7, '#8d7f66', 2.5); K.blob(x, r, cx + 14, 876, 8, 6, '#8d7f66', 2.5);
    });
    S.objet({ option: 2 + i, piece: sack, tag: [cx, 952, 180, 70], son: 'chaine', bob: i % 2 ? 2 : -2, bobT: 3.4, phase: i * 0.7 });
  });
  // les yeux des anges clignent, chacun à son rythme
  const lids = k => S.piece('paupieres_' + k, 130, 220, 680, 160, (x, r) => [[180, 330, 0.8], [470, 280, 1.05], [760, 330, 0.8]].forEach((a, i) => { if (i === k) G.ange(S, x, r, a[0], a[1], a[2], { noWings: true, noHalo: true, robe: 60, open: 0 }); }));
  [0, 1, 2].forEach(k => S.calque({ frames: ['', lids(k)], durees: [2.6 + k * 0.9, 0.16], phase: k * 1.3 }));
  G.vie(S, { sx: 470, sy: 300, ground: 640 });
  S.bruit('ange_elan', 7.5, 0.12, 2);
};
