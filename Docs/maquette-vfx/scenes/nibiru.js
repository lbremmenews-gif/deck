// Nibiru (la planète qui doit détruire le monde, toujours la semaine prochaine) : un prophète debout sur un tonneau, une pancarte devant,
// une pancarte derrière, « LA FIN DU MONDE : MARDI », les dates d'avant toutes barrées. Une planète rouge grossit un peu dans le ciel.
// Les réponses : un gâteau aux bougies (faire la fête) et une pelle plantée dans un tas de terre (creuser un abri).
window.SCENES = window.SCENES || {};
window.SCENES.nibiru = S => {
  const { C, K, P } = S;
  S.layout('objets');
  S.sansFiche();
  S.decor((x, r) => {
    // la fin du monde, vue d'un terrain vague : le ciel vire au rouge, la ville est toute petite, la terre se fend
    P.ciel(x, 0, 730, [[0, '#1c1436'], [0.45, '#5a2a56'], [0.8, '#c2553a'], [1, '#f6a45a']]);
    P.etoiles(x, r, 110, 0, 0, 1920, 380);
    P.lueur(x, 710, 270, 640, '255,90,70', 0.5);
    [[1500, 420, 520, 70], [200, 520, 360, 50], [1000, 560, 300, 40]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], '#8a3a4a', 3, { ventre: '40,16,50', ventreA: 0.7 }));
    // la ville, au loin
    { const pts = [[-10, 730]]; let px = -10; const rr = K.rnd(14); while (px < 1930) { const w = 30 + rr() * 60, h = 20 + rr() * 90; pts.push([px, 730 - h], [px + w, 730 - h]); px += w; } pts.push([1930, 730]); P.forme(x, r, pts, '#3a1c3a', '#22102a', 2.5); for (let i = 0; i < 50; i++) { x.fillStyle = '#f6b45a'; x.fillRect(rr() * 1900, 670 + rr() * 50, 4, 5); } }
    P.brume(x, 620, 740, '255,140,90', 0, 0.35);
    // le terrain vague, craquelé
    P.forme(x, r, [[-10, 720], [1930, 700], [1930, 1090], [-10, 1090]], '#8a5a4a', '#2a1620', 6);
    for (let i = 0; i < 16; i++) { let px = r() * 1900, py = 760 + r() * 300; const pts = [[px, py]]; for (let k = 0; k < 4; k++) { px += 30 + r() * 50; py += r() * 30 - 15; pts.push([px, py]); } K.line(x, r, pts, 2, '#1c0c14', 1); }
    [[80, 720, 90], [820, 716, 70]].forEach(q => P.arbre(x, r, q[0], q[1], q[2], { mort: 1, bois: '#1c0c14', lw: 0 }));
    // le tonneau et le prophète
    x.save(); x.globalAlpha = 0.45; x.filter = 'blur(5px)'; P.poly(x, [[330, 760], [470, 760], [300, 1000], [80, 1000]], '#12060e'); x.restore();
    P.forme(x, r, [[330, 600], [470, 600], [470, 760], [330, 760]], '#8a5a36', '#3a2014', 6, [330, 0, 470, 0]); [630, 690].forEach(yy => K.line(x, r, [[330, yy], [470, yy]], 4, C.INK, 0.2));
    P.forme(x, r, [[372, 596], [380, 452], [420, 452], [428, 596]], '#e6dcc0', '#9a8a7a', 4);
    K.blob(x, r, 400, 420, 30, 32, '#d8c4a0', 4); K.shape(x, r, [[380, 380], [400, 330], [420, 380]], '#f1e7cf', 3);
    K.line(x, r, [[388, 600], [392, 540]], 8, C.INK, 0.2); K.line(x, r, [[412, 600], [408, 540]], 8, C.INK, 0.2);
    // la pancarte de devant
    P.forme(x, r, [[300, 450], [500, 450], [500, 560], [300, 560]], '#fbf2d8', '#dccba0', 5);
    S.text(x, 'LA FIN DU MONDE', 400, 470, 15, C.RED, { spacing: 1 });
    ['LUNDI', 'JEUDI', 'L\'AN 2000'].forEach((d, i) => { S.text(x, d, 340 + i * 54, 500, 11, C.INK, { max: 52 }); K.line(x, r, [[316 + i * 54, 500], [364 + i * 54, 500]], 2, C.RED, 0.2); });
    S.text(x, 'MARDI', 400, 534, 24, C.INK, { spacing: 3 });
    // la lumière : rouge, d'en haut à droite ; elle grossit
    P.lumiere(x, { ombre: '#1a0626', force: 0.56, feux: [{ x: 710, y: 270, r: 620, k: 1, c: '255,100,70', a: 0.3 }, { x: 400, y: 520, r: 360, k: 0.8 }, { x: 450, y: 860, r: 560, sy: 0.5, k: 0.75 }, { x: 1313, y: 560, r: 760, k: 0.7 }] });
    S.fiche(x);
    S.support(x, r, 'feuille');
    P.vignette(x, 0.55, 760, 560, 680, 1350, '14,2,14');
  });
  S.halo(710, 270, 300, { c: 'rouge', min: 0.4, T: 3.6 });
  { const cendre = k => S.piece('cendre_' + k, 0, 300, 880, 700, (x, r) => P.poussiere(x, K.rnd(70 + k), 10, 310, 870, 990, 34, '255,150,90', { min: 1, max: 3 }), { brut: 1 }); S.calque({ frames: [cendre(0)], bob: 60, bobT: 9, bx: -30, alphaMin: 0.2, alphaT: 4 }); S.calque({ frames: [cendre(1)], bob: 80, bobT: 12, bx: -40, alphaMin: 0.1, alphaT: 5, phase: 2 }); }
  // la planète rouge : elle grossit un peu, par politesse
  const planet = S.piece('planete', 560, 120, 300, 300, (x, r) => { K.blob(x, r, 710, 270, 110, 110, '#c84a3a', 6); K.blob(x, r, 680, 240, 30, 20, '#e0705a', 0); K.blob(x, r, 750, 300, 22, 16, '#a83a2a', 0); S.glow(x, 710, 270, 150, 0.25, '255,100,80'); });
  S.calque({ frames: [planet], alphaMin: 0.75, alphaT: 4, bob: -6, bobT: 4 });
  // le gâteau : faire la fête
  const cake = S.piece('gateau', 70, 740, 280, 160, (x, r) => { S.box(x, r, 110, 800, 310, 880, '#f1c4cf', 5); S.box(x, r, 100, 790, 320, 806, '#f6efdc', 4); [140, 180, 220, 260, 290].forEach(px => { K.line(x, r, [[px, 790], [px, 760]], 4, C.BLUE, 0.2); K.blob(x, r, px, 752, 5, 8, '#ffd04a', 2); }); });
  S.objet({ option: 0, piece: cake, tag: [210, 950, 330, 110], son: 'bonus' });
  // la pelle dans son tas de terre : creuser un abri
  const shovel = S.piece('pelle', 500, 620, 300, 280, (x, r) => { K.blob(x, r, 650, 860, 130, 40, '#4a3a2a', 5); K.line(x, r, [[640, 840], [700, 650]], 7, C.WOOD, 0.2); K.shape(x, r, [[610, 830], [670, 846], [660, 900], [612, 890]], '#9a9a9a', 4); K.line(x, r, [[686, 650], [716, 660]], 6, C.WOOD, 0.2); });
  S.objet({ option: 1, piece: shovel, tag: [640, 950, 330, 110], son: 'chemin' });
  S.bruit('grillons', 7, 0.2, 0);
};
