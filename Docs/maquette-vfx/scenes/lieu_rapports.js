// Les comptes rendus de la grande carte (écran MapInfo) et ses avis (Un ange majeur, le Trésor…), chacun dans son lieu : la chose à gauche,
// ce qui s'est passé sur la feuille de droite (le jeu l'écrit : CombatScreen.MapScenes.cs). Pas de réponses à cliquer, seulement CONTINUER.
// La Nuit tombe n'a pas de lieu : elle a été retirée du jeu (fil prototype, 2e7f781).
// Les choses sont peintes (peinture.js) : un dégradé dans chaque aplat, le côté loin du soleil dans l'ombre, une ombre au sol, des reflets.
window.SCENES = window.SCENES || {};
(() => {
  const rapport = (id, name, text, kind, draw, more) => {
    window.SCENES[id] = S => {
      const { C, K } = S, G = window.CARTE;
      S.sansFiche();
      S.textes({ name, mode: 'Info', vocal: false, text, rules: '', options: [] });
      S.layout('objets');
      S.decor((x, r) => { draw(S, x, r, C, K, G); S.support(x, r, kind, { y1: 700 }); });
      if (more) more(S, C, K, G);
      if (id !== 'lieu_ange' && id !== 'lieu_nuee') G.vie(S, { sansRais: 1 });
    };
  };
  const ell = (cx, cy, rx, ry, n) => window.inkKit.ellipsePts(cx, cy, rx, ry, n || 32);
  const INK = '#15131a';
  // un aplat à plusieurs couleurs le long d'un axe (le métal, le bois rond, la pierre qui tourne vers la lumière)
  function reflet(S, x, r, pts, stops, g, lw) {
    S.K.wobblyPath(x, pts, r, 2.2, true);
    const gr = x.createLinearGradient(g[0], g[1], g[2], g[3]); stops.forEach((c, i) => gr.addColorStop(Array.isArray(c) ? c[0] : i / (stops.length - 1), Array.isArray(c) ? c[1] : c));
    x.fillStyle = gr; x.fill(); if (lw) { x.lineWidth = lw; x.strokeStyle = INK; x.lineJoin = 'round'; x.lineCap = 'round'; x.stroke(); }
  }
  // une planche, un pied, un poteau : un quadrilatère de bois, plus clair du côté du soleil
  const BOIS = ['#3e2a1c', '#8a6240', '#5b3f2a'];
  const poteau = (S, x, r, xa, ya, xb, yb, w0, w1, lw) => reflet(S, x, r, [[xa - w0, ya], [xa + w0, ya], [xb + w1, yb], [xb - w1, yb]], BOIS, [Math.min(xa, xb) - w0, 0, Math.max(xa, xb) + w0, 0], lw === undefined ? 4 : lw);
  const OR = ['#fff0a6', '#f0c552', '#a87a22'];

  // ---------- L'Autel du Prêtre : un autel de pierre blanche, une nappe, un pain encore tiède… et, au pied, une mâchoire de fer
  rapport('lieu_autel', "L'Autel du Prêtre", "Ce n'était pas ce que vous pensiez. Un autel, du pain encore tiède. Chacun perd 6 PV. Melchisédech gagne 5 % de PV pour le combat final. Cet autel était là avant vous : ce n'est pas un sabotage du possédé.", 'pierre',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 760, seed: 51, heure: 'braise', sx: 440, sy: 560 });
      P.lueur(x, 440, 600, 380, '255,190,120', 0.32);
      P.ombre(x, 452, 908, 320, 34, 0.6, '40,10,20');
      // le bloc de pierre : la face dans le contre-jour, plus sombre en bas ; quelques joints
      const bloc = [[224, 640], [656, 640], [640, 900], [240, 900]];
      P.forme(x, r, bloc, '#e9dfcb', '#8f7f7a', 6);
      P.dans(x, r, bloc, 0, () => { P.brume(x, 640, 900, '70,20,40', 0, 0.3); P.rayon(x, [[440, 640], [520, 640], [480, 900], [400, 900]], '255,220,180', 0.18, 20);
        x.save(); x.globalAlpha = 0.35; [[240, 780, 640, 780], [430, 640, 426, 780], [330, 780, 334, 900], [540, 780, 544, 900]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 2, INK, 1.5)); x.restore(); });
      // au pied : la gueule. Un fond noir rouge, des dents de fer
      P.forme(x, r, [[246, 842], [634, 842], [630, 900], [250, 900]], '#3a1622', '#120810', 0);
      for (let i = 0; i < 9; i++) P.forme(x, r, [[262 + i * 40, 900], [282 + i * 40, 852], [302 + i * 40, 900]], '#f4f1ea', '#8a909a', 3);
      for (let i = 0; i < 8; i++) P.forme(x, r, [[282 + i * 40, 842], [302 + i * 40, 874], [322 + i * 40, 842]], '#d9dce2', '#7a808a', 2.5);
      K.line(x, r, [[246, 842], [634, 842]], 4, INK, 0.3); K.line(x, r, [[250, 900], [630, 900]], 6, INK, 0.2);
      // la table de l'autel, la nappe et sa bande rouge
      P.forme(x, r, [[190, 610], [690, 610], [694, 646], [186, 646]], '#fbf6ea', '#c9baa6', 5);
      const nappe = [[208, 646], [672, 646], [652, 760], [600, 744], [540, 768], [470, 742], [400, 770], [330, 744], [260, 768], [226, 752]];
      P.forme(x, r, nappe, '#f8efdc', '#c7b192', 4);
      P.dans(x, r, nappe, 0, () => { x.save(); x.globalAlpha = 0.4; [300, 370, 510, 580].forEach(px => K.line(x, r, [[px, 650], [px + (px < 440 ? -6 : 6), 750]], 1.8, '#8a6a4a', 2)); x.restore(); });
      P.forme(x, r, [[432, 648], [450, 648], [452, 770], [430, 770]], '#d04a32', '#7c2420', 2.5);
      // le pain, rond, entaillé, doré dessus
      P.ombre(x, 446, 610, 90, 10, 0.5, '60,20,20');
      reflet(S, x, r, ell(440, 588, 76, 33), ['#f7cf8a', '#d08a44', '#7e4620'], [440, 555, 440, 621], 5);
      [[[394, 580], [418, 572]], [[434, 570], [462, 566]], [[474, 576], [492, 586]]].forEach(l => { K.line(x, r, l, 6, '#f6dcae', 0.4); K.line(x, r, l, 2.5, INK, 0.4); });
      // deux cierges
      [260, 620].forEach(px => { P.ombre(x, px, 612, 26, 5, 0.45); P.bougie(x, r, px, 610, 120, 24, '#f6efdc'); });
      G.lumiere(S, x, { cx: 440, cy: 620, feux: [{ x: 260, y: 470, r: 150, k: 0.5, c: '255,190,110', a: 0.3 }, { x: 620, y: 470, r: 150, k: 0.5, c: '255,190,110', a: 0.3 }] });
    },
    (S, C, K) => {
      [260, 620].forEach((px, i) => { S.halo(px, 466, 70, { c: 'feu', phase: i * 0.4 }); S.flamme(px, 492, 34, { k: i * 2, phase: i * 0.3 }); });
      const steam = k => S.piece('fumee_' + k, 360, 430, 160, 150, (x, r) => [[410, 0], [440, 1], [470, 0]].forEach((q, i) => { const d = (k + i) % 2 ? 9 : -9; K.line(x, r, [[q[0], 556], [q[0] + d, 530], [q[0] - d, 500], [q[0], 470]], 3.5, '#ffffff', 1); }));
      S.calque({ frames: [steam(0), steam(1)], durees: [0.7, 0.7], alphaMin: 0.3, alphaT: 2.8 });
      S.bruit('feu', 6, 0.1, 1);
    });

  // ---------- Le Pain rompu : une table mise pour un seul, un pain rompu, une coupe renversée, une chaise reculée. Quelqu'un a déjà mangé ici.
  rapport('lieu_pain', 'Le Pain rompu', "Une table mise, un pain rompu, encore tiède. L'un de vous a déjà mangé ici. Le possédé vient de retrouver un sabotage déjà usé. Il ne lui en reste que 1 pour toute la partie.", 'feuille',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 780, seed: 53, heure: 'soir', sx: 440, sy: 580 });
      P.ombre(x, 446, 906, 360, 30, 0.5, '70,30,60'); P.ombre(x, 826, 906, 74, 12, 0.5, '70,30,60');
      // les pieds de la table
      [[200, -10], [690, 10]].forEach(l => poteau(S, x, r, l[0], 700, l[0] + l[1], 902, 7, 6));
      // le plateau et sa nappe à carreaux
      const plateau = [[150, 640], [740, 640], [770, 720], [120, 720]];
      P.forme(x, r, plateau, '#fdf8ee', '#e2d3b8', 5);
      P.dans(x, r, plateau, 0, () => { x.save(); x.globalAlpha = 0.28; for (let i = 0; i < 9; i++) K.line(x, r, [[150 + i * 74, 640], [122 + i * 81, 720]], 7, C.RED, 0.3); [664, 690].forEach(yy => K.line(x, r, [[120, yy], [770, yy]], 6, C.RED, 0.3)); x.restore(); });
      const pan = [[120, 720], [770, 720], [760, 760], [700, 744], [640, 766], [560, 746], [480, 768], [400, 746], [320, 766], [240, 746], [130, 762]];
      P.forme(x, r, pan, '#efe4cc', '#bba88a', 4);
      P.dans(x, r, pan, 0, () => { x.save(); x.globalAlpha = 0.22; for (let i = 0; i < 9; i++) K.line(x, r, [[124 + i * 81, 720], [124 + i * 81, 770]], 7, C.RED, 0.3); x.restore(); });
      // l'assiette, la coupe renversée et le vin qui coule, les miettes
      P.ombre(x, 304, 668, 76, 12, 0.35, '70,30,60');
      reflet(S, x, r, ell(300, 662, 70, 16), ['#ffffff', '#e6dfd2', '#bfb4a2'], [300, 646, 300, 678], 3.5); K.blob(x, r, 300, 662, 44, 9, null, 1.4);
      P.forme(x, r, [[560, 664], [640, 660], [700, 672], [660, 684], [580, 682]], 'rgba(124,36,32,0.85)', 'rgba(90,20,24,0.9)', 0);
      reflet(S, x, r, [[560, 650], [620, 640], [626, 660], [566, 668]], OR, [560, 640, 566, 668], 3); reflet(S, x, r, ell(548, 656, 12, 10, 18), OR, [536, 646, 560, 666], 3);
      [[350, 668], [372, 674], [410, 664], [262, 670], [460, 676], [486, 668]].forEach(q => K.blob(x, r, q[0], q[1], 4, 2.5, '#c98a48', 1.2));
      // le pain, rompu en deux : la croûte dorée, la mie claire
      reflet(S, x, r, [[260, 648], [282, 618], [318, 610], [330, 640], [316, 660], [276, 664]], ['#f2c27a', '#c98a48', '#7e4620'], [270, 610, 300, 664], 4); P.forme(x, r, [[318, 612], [330, 640], [324, 644], [312, 618]], '#fbecc8', '#e2c590', 2);
      reflet(S, x, r, [[400, 662], [404, 630], [436, 616], [462, 626], [470, 650], [446, 668]], ['#f2c27a', '#c98a48', '#7e4620'], [430, 616, 440, 668], 4); P.forme(x, r, [[404, 630], [418, 626], [414, 660], [400, 662]], '#fbecc8', '#e2c590', 2);
      // la chaise, reculée
      poteau(S, x, r, 790, 480, 780, 902, 5, 5); poteau(S, x, r, 860, 500, 850, 902, 5, 5);
      P.forme(x, r, [[770, 700], [870, 700], [872, 724], [768, 724]], '#9a7048', '#5b3f2a', 4);
      [540, 600].forEach(yy => P.forme(x, r, [[790, yy - 4], [858, yy + 2], [858, yy + 10], [790, yy + 4]], '#9a7048', '#5b3f2a', 3));
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      const steam = k => S.piece('fumee_' + k, 360, 470, 160, 150, (x, r) => [[410, 0], [440, 1]].forEach((q, i) => { const d = (k + i) % 2 ? 8 : -8; K.line(x, r, [[q[0], 610], [q[0] + d, 580], [q[0] - d, 550], [q[0], 520]], 3.5, '#ffffff', 1); }));
      S.calque({ frames: [steam(0), steam(1)], durees: [0.8, 0.8], alphaMin: 0.3, alphaT: 3 });
      const fly = k => S.piece('mouche_' + k, 330, 540, 200, 120, (x, r) => { const fx = 380 + k * 70, fy = 590 - (k % 2) * 30; K.blob(x, r, fx, fy, 5, 4, C.INK, 0); K.blob(x, r, fx - 4, fy - 6, 5, 3, '#ffffff', 1); K.blob(x, r, fx + 4, fy - 6, 5, 3, '#ffffff', 1); });
      S.calque({ frames: [fly(0), fly(1), fly(2), fly(1)], durees: [0.3, 0.3, 0.3, 0.3], sons: ['', '', '', ''] });
      S.bruit('tasse', 9, 0.1, 2);
    });

  // ---------- Un ange majeur : le possédé l'a lâché sur la case. Il est là, immense, couvert d'yeux, et il attend.
  rapport('lieu_ange', 'Un ange majeur', "Ce n'était pas la case que vous pensiez : le possédé y avait lâché un ange majeur. « Lâcher un ange majeur » ne sert qu'une fois par partie : c'est fait.", 'feuille',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 800, seed: 55, heure: 'braise', sx: 440, sy: 330, nu: 1 });
      P.lueur(x, 440, 420, 460, '255,120,90', 0.3);
      P.ombre(x, 440, 812, 230, 26, 0.6, '30,6,16');
      G.ange(S, x, r, 440, 330, 2.05, { robe: 230, iris: C.RED });
      // le bas de la robe se perd dans le nuage
      [[330, 826, 220, 58], [540, 830, 240, 64]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], G.HEURES.braise.cloud, 3.5, { ventre: G.HEURES.braise.ombreN, ventreA: 0.45 }));
      G.lumiere(S, x, { cx: 440, cy: 420, r: 560, force: 0.56, vignette: 0.6 });
    },
    (S, C, K, G) => {
      const lids = S.piece('paupieres', 330, 220, 230, 230, (x, r) => G.ange(S, x, r, 440, 330, 2.05, { noWings: true, noHalo: true, robe: 40, open: 0, iris: C.RED }));
      S.calque({ frames: ['', lids], durees: [3.2, 0.18], sons: ['', 'paupiere'], volume: 0.25 });
      S.bruit('ange_elan', 7, 0.18, 2);
    });

  // ---------- Le Trésor : la croix disait vrai, un coffre ouvert dans un trou du nuage, la lumière qui en monte
  rapport('lieu_tresor', 'Le Trésor', 'La croix disait vrai : un coffre, sous le nuage. Chacun se soigne de 8 PV et améliore une carte. La table ouvre le coffre : une relique.', 'parchemin',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 740, seed: 57, heure: 'or', sx: 440, sy: 540 });
      // le trou creusé dans le nuage, sombre dedans, et le nuage retourné tout autour
      reflet(S, x, r, ell(440, 862, 300, 52), ['#3a2414', '#7a5634', '#c9a878'], [440, 810, 440, 914], 4);
      // la lèvre du trou : le nuage est épais
      { const lev = []; for (let k = 0; k <= 20; k++) { const a = k / 20 * Math.PI; lev.push([440 + Math.cos(a) * 300, 862 + Math.sin(a) * 52]); } K.line(x, r, lev, 12, '#fff3d6', 0.6); }
      // la croix rouge, peinte à côté
      [[[700, 900], [760, 944]], [[760, 900], [700, 944]]].forEach(l => { K.line(x, r, l, 14, '#7c2420', 0.3); K.line(x, r, l, 9, '#d04a32', 0.3); });
      // le couvercle, ouvert : on voit son dedans, sombre
      reflet(S, x, r, [[280, 720], [300, 600], [580, 600], [600, 720]], ['#2e1c10', '#5e3c22', '#7a4e2c'], [0, 600, 0, 720], 5);
      [340, 540].forEach(xx => reflet(S, x, r, [[xx - 7, 604], [xx + 7, 604], [xx + 7, 716], [xx - 7, 716]], ['#a87a22', '#f0c552', '#7a5418'], [xx - 7, 0, xx + 7, 0], 2.5));
      // la lumière qui monte du coffre
      [[-1, 0.9], [-0.35, 1], [0.3, 1], [0.95, 0.85]].forEach((q, i) => P.rayon(x, [[440 + q[0] * 110, 700], [440 + q[0] * 110 + 60, 700], [440 + q[0] * 260 + 50, 360 - i * 10], [440 + q[0] * 250 - 40, 360]], '255,236,160', 0.32 * q[1], 16, [0, 700, 0, 380]));
      P.lueur(x, 440, 690, 280, '255,226,130', 0.55);
      // l'or, en tas, qui déborde
      P.forme(x, r, [[296, 716], [584, 716], [570, 690], [520, 672], [440, 664], [360, 674], [310, 690]], '#fff2b0', '#d9a531', 4);
      [[350, 690], [400, 680], [460, 684], [520, 678], [560, 692], [430, 668], [480, 700], [330, 706]].forEach(q => reflet(S, x, r, ell(q[0], q[1], 16, 7, 18), OR, [q[0], q[1] - 7, q[0], q[1] + 7], 2.5));
      // la caisse : planches, ferrures, serrure
      P.ombre(x, 446, 868, 190, 18, 0.55, '50,26,10');
      const caisse = [[280, 720], [600, 720], [590, 862], [290, 862]];
      P.forme(x, r, caisse, '#a8744a', '#5a361e', 6);
      P.dans(x, r, caisse, 0, () => { x.save(); x.globalAlpha = 0.45; [766, 812].forEach(yy => K.line(x, r, [[280, yy], [600, yy]], 2.2, INK, 1.5)); x.restore(); P.brume(x, 720, 862, '40,20,8', 0, 0.3); });
      [340, 540].forEach(xx => reflet(S, x, r, [[xx - 8, 722], [xx + 8, 722], [xx + 8, 860], [xx - 8, 860]], ['#a87a22', '#f6d36a', '#7a5418'], [xx - 8, 0, xx + 8, 0], 2.5));
      reflet(S, x, r, [[422, 738], [458, 738], [458, 780], [422, 780]], OR, [422, 738, 458, 780], 3); K.blob(x, r, 440, 756, 5, 7, INK, 0); K.line(x, r, [[440, 760], [440, 772]], 3, INK, 0.2);
      G.lumiere(S, x, { cx: 440, cy: 640, feux: [{ x: 440, y: 690, r: 260, k: 0.8, c: '255,226,140', a: 0.3 }] });
    },
    (S, C, K) => {
      S.halo(440, 680, 200, { c: 'or', min: 0.5, T: 2.4 });
      const glint = k => S.piece('eclat_' + k, 260, 560, 360, 160, (x, r) => [[340, 650], [470, 620], [560, 660]].forEach((q, i) => { if (i === k) { S.P.halo(x, q[0], q[1], 30, '255,250,220', 0.8); K.line(x, r, [[q[0] - 16, q[1]], [q[0] + 16, q[1]]], 3, '#ffffff', 0.2); K.line(x, r, [[q[0], q[1] - 16], [q[0], q[1] + 16]], 3, '#ffffff', 0.2); } }));
      S.calque({ frames: [glint(0), '', glint(1), '', glint(2), ''], durees: [0.25, 0.6, 0.25, 0.7, 0.25, 0.9], sons: ['or', '', '', '', '', ''], volume: 0.12 });
    });

  // ---------- La Carte au trésor : un parchemin cloué à un piquet planté dans le nuage, une croix rouge, un chemin
  rapport('lieu_carte_tresor', 'La Carte au trésor', "Un parchemin cloué au nuage, une croix à l'encre rouge. Elle est à 5 pas d'ici, marquée sur la carte de tous.", 'feuille',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 760, seed: 59, heure: 'matin', sx: 440, sy: 560 });
      P.ombre(x, 470, 904, 120, 14, 0.45, '52,64,106');
      poteau(S, x, r, 440, 520, 446, 900, 8, 9, 4);
      // le pied du piquet, enfoncé dans un bourrelet de nuage
      [[420, 900, 40, 16], [466, 904, 34, 14]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[3], '#fbf6ea', 3));
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      const P = S.P;
      const map = S.piece('parchemin', 230, 300, 430, 330, (x, r) => {
        P.ombre(x, 450, 470, 200, 150, 0.25, '30,30,60');
        const feuille = [[260, 330], [630, 324], [624, 590], [254, 598]];
        P.forme(x, r, feuille, '#f8ecc8', '#d4b984', 5);
        P.dans(x, r, feuille, 0, () => { x.save(); x.globalCompositeOperation = 'multiply'; const g = x.createRadialGradient(442, 462, 120, 442, 462, 250); g.addColorStop(0, 'rgba(255,255,255,0)'); g.addColorStop(1, 'rgba(150,100,50,0.55)'); x.fillStyle = g; x.fillRect(240, 310, 410, 300); x.restore(); });
        [[262, 330], [630, 326]].forEach(q => K.blob(x, r, q[0], q[1], 14, 10, '#d9c69a', 3));
        // le plateau en cases, le chemin, la croix
        x.save(); x.globalAlpha = 0.35; for (let i = 0; i < 5; i++) for (let j = 0; j < 4; j++) S.box(x, r, 300 + i * 58, 370 + j * 50, 350 + i * 58, 412 + j * 50, null, 1.2); x.restore();
        const path = [[320, 560], [360, 520], [420, 520], [470, 470], [540, 450], [580, 400]];
        x.save(); x.setLineDash([10, 9]); for (let i = 0; i < path.length - 1; i++) K.line(x, r, [path[i], path[i + 1]], 3.5, INK, 0.4); x.restore();
        K.blob(x, r, 320, 560, 7, 7, INK, 0);
        [[[564, 384], [596, 416]], [[596, 384], [564, 416]]].forEach(l => K.line(x, r, l, 7, C.RED, 0.3));
        // une petite rose des vents, au coin
        K.shape(x, r, [[300, 352], [306, 372], [300, 392], [294, 372]], C.RED, 1.6); K.shape(x, r, [[280, 372], [300, 366], [320, 372], [300, 378]], '#5b3f2a', 1.6);
        reflet(S, x, r, ell(445, 330, 8, 8, 14), ['#e6e2da', '#8a8478'], [438, 322, 452, 338], 2.5);
      });
      S.calque({ frames: [map], rot: 1.6, rotT: 3.2, px: 0.5, py: 0.08, sons: [], durees: [] });
      S.bruit('feuilles', 6, 0.15, 1);
    });

  // ---------- Le Gardien parle : le gardien de l'étage, vaincu, assis dans le nuage, ailes tombantes, auréole cassée. Un seul œil s'ouvre, et la vérité.
  const GX = 400, GY = 540, GK = 1.5, GR = 0.16;
  rapport('lieu_gardien', 'Le Gardien parle', "Le Gardien tombé dit la vérité : la Porte de l'étage est à 3 pas d'ici. Cette distance est sûre. Elle est inscrite sur la carte.", 'pierre',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 720, seed: 61, heure: 'soir', sx: 440, sy: 520 });
      P.ombre(x, 420, 800, 300, 40, 0.5, '70,30,70');
      x.save(); x.translate(GX, GY); x.rotate(GR); x.scale(GK, GK);
      // les ailes tombent jusqu'au nuage, plumes froissées
      [-1, 1].forEach(m => {
        P.forme(x, r, [[m * 26, 40], [m * 84, 22], [m * 132, 74], [m * 150, 176], [m * 122, 236], [m * 64, 214], [m * 34, 118]], '#fbf7ee', '#c9bfd6', 4);
        [0, 1, 2].forEach(i => K.line(x, r, [[m * (60 + i * 22), 70 + i * 8], [m * (74 + i * 18), 196 + i * 6]], 2, C.INK, 0.4));
      });
      x.restore();
      x.save(); x.translate(GX, GY); x.rotate(GR); G.ange(S, x, r, 0, 0, GK, { noWings: true, noHalo: true, robe: 150, open: 0 }); x.restore();
      [[280, 822, 230, 56], [500, 826, 250, 62]].forEach(q => P.cumulus(x, r, q[0], q[1], q[2], q[3], G.HEURES.soir.cloud, 3.5, { ventre: G.HEURES.soir.ombreN, ventreA: 0.45 }));
      // l'auréole tombée, cassée, qui luit encore un peu
      P.lueur(x, 660, 860, 110, '255,214,120', 0.35, 0.5);
      x.save(); x.translate(660, 860); x.rotate(-0.3); K.ring(x, r, 0, 0, 52, 14, 40, 8, C.YELLOW, 3); x.restore();
      K.line(x, r, [[650, 842], [668, 880]], 7, G.CLOUD, 0.2);
      // une plume arrachée
      P.ombre(x, 200, 896, 60, 8, 0.35);
      P.forme(x, r, [[150, 880], [230, 840], [246, 852], [166, 892]], '#ffffff', '#d6cfe0', 3); K.line(x, r, [[150, 890], [246, 846]], 1.6, C.INK, 0.3);
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      // l'œil du milieu s'ouvre de temps en temps : c'est lui qui parle
      const eye = k => S.piece('oeil_' + k, GX - 60, GY - 60, 120, 110, (x, r) => { x.save(); x.translate(GX, GY); x.rotate(GR); x.scale(GK, GK); K.almond(x, r, 0, -4, 15, 9.3, C.BLUE, 0, false, [0, 0.6, 1][k]); x.restore(); });
      S.calque({ frames: [eye(0), eye(1), eye(2), eye(2), eye(1)], durees: [2.6, 0.1, 1.6, 0.4, 0.1], sons: ['', 'paupiere', '', '', ''], volume: 0.2 });
      S.halo(660, 860, 80, { c: 'or', min: 0.3, T: 3, sy: 0.5 });
      S.bruit('murmure', 7, 0.15, 3);
    });

  // ---------- La Porte (et la Porte de l'étage) : une porte immense, debout sur le nuage, de la lumière dessous et par la fente
  rapport('lieu_porte', 'La Porte de l\'étage', "Elle est là. Derrière, l'étage suivant. Devant, quelqu'un vous attend.", 'pierre',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 860, seed: 63, heure: 'azur', sx: 440, sy: 660 });
      P.portee(x, c => { c.beginPath(); c.moveTo(210, 880); c.lineTo(210, 300); c.lineTo(440, 190); c.lineTo(670, 300); c.lineTo(670, 880); c.fill(); }, 26, 18, 18, 0.3, '#1c3464');
      // le chambranle de pierre
      const cadre = [[210, 880], [210, 300], [440, 190], [670, 300], [670, 880]];
      P.forme(x, r, cadre, '#f4ecdc', '#a89c8e', 6);
      P.dans(x, r, cadre, 0, () => { x.save(); x.globalAlpha = 0.4; for (let j = 0; j < 7; j++) { const yy = 360 + j * 80; K.line(x, r, [[212, yy], [250, yy]], 2, INK, 1); K.line(x, r, [[630, yy + 40], [668, yy + 40]], 2, INK, 1); } x.restore(); P.brume(x, 600, 880, '28,52,100', 0, 0.25); });
      // deux battants de bois sombre, en planches
      [-1, 1].forEach(m => {
        const bat = m < 0 ? [[250, 880], [250, 320], [440, 230], [440, 880]] : [[440, 880], [440, 230], [630, 320], [630, 880]];
        reflet(S, x, r, bat, m < 0 ? ['#4a3024', '#7a5640', '#5e4030'] : ['#5e4030', '#6a4b3a', '#3e2820'], [m < 0 ? 250 : 440, 0, m < 0 ? 440 : 630, 0], 5);
        P.dans(x, r, bat, 0, () => { x.save(); x.globalAlpha = 0.4; [1, 2, 3].forEach(k => { const xx = 440 + m * k * 48; K.line(x, r, [[xx, 240], [xx, 878]], 2, INK, 1.5); }); x.restore(); P.brume(x, 230, 880, '20,12,8', 0.3, 0); });
      });
      // la fente du milieu laisse passer la lumière
      P.forme(x, r, [[436, 236], [444, 236], [444, 878], [436, 878]], '#fff6d0', '#ffe9a0', 0);
      P.lueur(x, 440, 560, 120, '255,236,170', 0.55, 3.2);
      K.line(x, r, [[434, 238], [434, 878]], 2.5, INK, 0.2); K.line(x, r, [[446, 238], [446, 878]], 2.5, INK, 0.2);
      // les grands clous, la lumière sur leur dôme
      for (let j = 0; j < 6; j++) [-1, 1].forEach(m => [0, 1].forEach(i => { const cx = 440 + m * (60 + i * 80), cy = 380 + j * 86; reflet(S, x, r, ell(cx, cy, 8, 8, 14), OR, [cx - 6, cy - 6, cx + 6, cy + 6], 2.5); }));
      [-1, 1].forEach(m => { reflet(S, x, r, ell(440 + m * 26, 600, 12, 12, 18), OR, [440 + m * 26 - 10, 590, 440 + m * 26 + 10, 610], 3); K.ring(x, r, 440 + m * 26, 630, 18, 5, 14, 4, C.BRASS, 2.5); });
      // deux marches devant la porte
      P.forme(x, r, [[190, 880], [690, 880], [704, 906], [176, 906]], '#efe6d4', '#b3a692', 5);
      P.forme(x, r, [[160, 906], [720, 906], [736, 936], [144, 936]], '#e6dcc8', '#a79a86', 5);
      // la lumière qui coule sous la porte, sur les marches
      P.rayon(x, [[254, 880], [626, 880], [740, 1000], [140, 1000]], '255,236,170', 0.28, 12, [0, 880, 0, 1000]);
      G.lumiere(S, x, { cx: 440, cy: 560, feux: [{ x: 440, y: 880, r: 260, k: 0.6, sy: 0.4, c: '255,236,170', a: 0.25 }] });
    },
    (S, C, K) => {
      const light = S.piece('lumiere', 200, 820, 480, 120, (x, r) => { S.P.halo(x, 440, 880, 200, '255,236,170', 0.6, 0.3); x.fillStyle = 'rgba(255,244,200,0.9)'; x.fillRect(254, 872, 372, 7); });
      S.calque({ frames: [light], alphaMin: 0.35, alphaT: 2.6, devant: true });
      S.halo(440, 560, 110, { c: 'blanc', min: 0.35, T: 3.4, sy: 3 });
      S.bruit('vent', 8, 0.15, 2);
    });

  // ---------- La Cloche : une cloche de bronze sous un petit toit, dans un portique de bois, qui sonne toute seule
  rapport('lieu_cloche', 'La Cloche', "La cloche sonne. Quelque part, la Porte a bougé de 2 cases. Toutes les annonces d'avant ne valent plus rien. On élit un nouveau Chef.", 'feuille',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 820, seed: 65, heure: 'matin', sx: 440, sy: 620 });
      [[222, 870], [658, 870]].forEach(q => P.ombre(x, q[0], q[1], 70, 12, 0.45, '52,64,106'));
      P.ombre(x, 446, 880, 150, 16, 0.3, '52,64,106');
      // le portique : deux poteaux écartés, une poutre, un petit toit de tuiles
      [[250, -30], [630, 30]].forEach(p => poteau(S, x, r, p[0], 300, p[0] + p[1], 864, 9, 10, 5));
      [[250, 1], [630, -1]].forEach(p => P.forme(x, r, [[p[0] + p[1] * 4, 330], [p[0] + p[1] * 70, 316], [p[0] + p[1] * 70, 330], [p[0] + p[1] * 8, 400]], '#8a6240', '#4e3422', 3.5));
      P.forme(x, r, [[210, 280], [670, 280], [670, 316], [210, 316]], '#9a7048', '#4e3422', 5);
      P.forme(x, r, [[190, 282], [440, 214], [690, 282]], '#c2412b', '#6e221e', 5);
      P.dans(x, r, [[190, 282], [440, 214], [690, 282]], 0, () => { x.save(); x.globalAlpha = 0.35; [250, 320, 390, 490, 560, 630].forEach(xx => K.line(x, r, [[xx, 282], [440 + (xx - 440) * 0.4, 230]], 2, INK, 1)); x.restore(); });
      G.lumiere(S, x, { cx: 440, cy: 560 });
    },
    (S, C, K) => {
      const P = S.P;
      const bell = S.piece('cloche', 300, 300, 280, 360, (x, r) => {
        K.line(x, r, [[440, 314], [440, 352]], 6, C.INK, 0.2);
        const corps = [[400, 350], [480, 350], [500, 420], [520, 540], [560, 590], [320, 590], [360, 540], [380, 420]];
        reflet(S, x, r, corps, [[0, '#5e3e12'], [0.28, '#d6a446'], [0.42, '#fbe2a0'], [0.58, '#c08a2e'], [1, '#4a3010']], [320, 0, 560, 0], 6);
        P.dans(x, r, corps, 0, () => P.brume(x, 350, 590, '30,16,4', 0.35, 0));
        K.line(x, r, [[346, 560], [534, 560]], 3, C.INK, 0.3); K.line(x, r, [[382, 430], [498, 430]], 2, C.INK, 0.3); K.line(x, r, [[372, 470], [508, 470]], 1.6, C.INK, 0.3);
        reflet(S, x, r, ell(440, 620, 20, 20, 18), ['#c9a060', '#6a4a20'], [428, 606, 452, 636], 4);
      });
      S.calque({ frames: [bell], rot: 12, rotT: 2.4, px: 0.5, py: 0.04, sons: [], durees: [] });
      S.bruit('hotel_cloche', 2.4, 0.18, 0);
    });

  // ---------- Case faussée : le sol sonne creux. Un trou dans le nuage, et le fantôme de la Porte qui a sauté ailleurs
  rapport('lieu_faussee', 'Case faussée', "Le possédé avait faussé cette case. La Porte a sauté ailleurs sur la carte. Toutes les annonces d'avant ne valent plus rien. « Fausser une case » ne sert qu'une fois par partie : c'est fait.", 'feuille',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 700, seed: 67, heure: 'braise', sx: 440, sy: 500 });
      // le trou : on voit la paroi du fond, éclairée, et le noir en dessous
      reflet(S, x, r, ell(440, 820, 224, 56), ['#7a4a50', '#2a1820', '#060408'], [440, 764, 440, 876], 5);
      P.dans(x, r, ell(440, 820, 224, 56), 0, () => { x.save(); x.globalAlpha = 0.5; [[300, 786, 300, 830], [380, 772, 384, 820], [520, 774, 516, 818], [590, 790, 594, 826]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 1.8, '#1a0e12', 1)); x.restore(); });
      // le bord du nuage, cassé : des mottes autour
      { const lev = []; for (let k = 0; k <= 20; k++) { const a = k / 20 * Math.PI; lev.push([440 + Math.cos(a) * 224, 820 + Math.sin(a) * 56]); } K.line(x, r, lev, 11, '#ecd6c0', 0.6); }
      [[200, 794, 300, 770], [690, 796, 600, 760], [440, 760, 470, 716]].forEach(l => K.line(x, r, [[l[0], l[1]], [(l[0] + l[2]) / 2 + 6, (l[1] + l[3]) / 2 - 4], [l[2], l[3]]], 3, C.INK, 0.6));
      // le fantôme de la Porte, pâle, en pointillé
      x.save(); { const g = x.createLinearGradient(0, 380, 0, 790); g.addColorStop(0, 'rgba(255,242,220,0.22)'); g.addColorStop(0.7, 'rgba(255,242,220,0.1)'); g.addColorStop(1, 'rgba(255,242,220,0)'); x.fillStyle = g; } x.beginPath(); x.moveTo(340, 790); x.lineTo(340, 440); x.lineTo(440, 380); x.lineTo(540, 440); x.lineTo(540, 790); x.closePath(); x.fill(); x.restore();
      P.lueur(x, 440, 600, 160, '255,226,200', 0.25, 1.6);
      x.save(); x.setLineDash([14, 12]); x.strokeStyle = '#f6e6d0'; x.lineWidth = 4; x.beginPath(); x.moveTo(340, 790); x.lineTo(340, 440); x.lineTo(440, 380); x.lineTo(540, 440); x.lineTo(540, 790); x.stroke(); x.restore();
      // la flèche : elle est partie par là
      [[[560, 480], [700, 380], [780, 330]]].forEach(l => { K.line(x, r, l, 9, '#5a1418', 0.4); K.line(x, r, l, 5, '#e05a3c', 0.4); });
      P.forme(x, r, [[770, 310], [808, 318], [786, 352]], '#e05a3c', '#a33020', 2.5);
      [[600, 500, 630, 470], [620, 520, 660, 494]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 2.5, '#f6e6d0', 0.4));
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      const dust = k => S.piece('poussiere_' + k, 260, 700, 360, 140, (x, r) => { for (let i = 0; i < 7; i++) K.blob(x, r, 300 + i * 46 + k * 6, 790 - ((i * 13 + k * 17) % 50), 5, 4, '#d9c8b4', 1.2); });
      S.calque({ frames: [dust(0), dust(1), dust(2)], durees: [0.5, 0.5, 0.5], alphaMin: 0.3, alphaT: 1.5 });
      S.bruit('toc', 5, 0.2, 1);
    });

  // ---------- La nuée : une nuée vide, personne à combattre. Des cartes de départ abandonnées flottent dans la brume.
  rapport('lieu_nuee', 'La nuée', 'Une nuée vide. Personne à combattre : chacun trie son jeu. 3 cartes améliorées, 1 carte de départ laissée dans la nuée.', 'feuille',
    (S, x, r, C, K, G) => {
      const P = S.P;
      const hh = G.heure('gris'); P.ciel(x, 0, 1080, hh.ciel); P.lueur(x, 440, 300, 700, '255,250,230', 0.5);
      // des bancs de brume les uns derrière les autres
      [[1500, 360, 640, 150], [300, 300, 520, 120], [900, 470, 700, 170]].forEach((f, i) => P.cumulus(x, r, f[0], f[1], f[2], f[3], P.mix(hh.loin, '#ffffff', 0.2 + i * 0.15), 2.5, { ventre: hh.ombreN, ventreA: 0.4 }));
      P.brume(x, 300, 600, '230,232,228', 0, 0.5); P.brume(x, 600, 800, '230,232,228', 0.5, 0);
      x.save(); x.globalAlpha = 0.55; G.nuage(S, x, 520, 69, { fill: '#f7f3ea', open: true, flat: true }); x.restore();
      P.brume(x, 420, 860, '240,240,234', 0, 0.6);
      G.nuage(S, x, 860, 71, {});
      G.ville(S, x, 2, 1700, 990);
      G.lumiere(S, x, { cx: 440, cy: 560 });
    },
    (S, C, K) => {
      const P = S.P;
      [[260, 460, -0.2], [470, 400, 0.15], [640, 520, -0.1]].forEach((c, i) => {
        const card = S.piece('carte_' + i, c[0] - 80, c[1] - 90, 160, 200, (x, r) => {
          P.ombre(x, c[0] + 10, c[1] + 86, 56, 10, 0.25, '60,64,90');
          x.save(); x.translate(c[0], c[1]); x.rotate(c[2]);
          P.forme(x, r, [[-46, -70], [46, -70], [46, 70], [-46, 70]], '#fbf6ea', '#d9cfba', 4);
          P.forme(x, r, [[-36, -58], [36, -58], [36, 10], [-36, 10]], '#c9d2d8', '#8e9aa6', 2);
          K.blob(x, r, 0, -24, 14, 14, ['#c2412b', '#3f6b8e', '#d9a531'][i], 2);
          K.line(x, r, [[-30, 34], [30, 34]], 2, C.INK, 0.3); K.line(x, r, [[-30, 48], [20, 48]], 2, C.INK, 0.3);
          x.restore();
        });
        S.calque({ frames: [card], bob: 10 + i * 3, bobT: 3.4 + i * 0.6, rot: 4, rotT: 4.4 + i, phase: i * 0.9 });
      });
      S.bruit('vent', 8, 0.15, 2);
    });

  // ---------- La Repousse : une source tiède dans le nuage, une vasque de pierre, une eau claire qui fume
  rapport('lieu_repousse', 'La Repousse', 'Une source tiède. Le Crapaud y plonge l\'épaule. Son bras repousse. Il retrouve toute son énergie.', 'parchemin',
    (S, x, r, C, K, G) => {
      const P = S.P;
      G.ciel(S, x, { rapport: 1, ground: 700, seed: 73, heure: 'matin', sx: 440, sy: 500 });
      P.ombre(x, 450, 870, 330, 40, 0.45, '52,64,106');
      // la margelle de pierre, l'eau, la paroi intérieure dans l'ombre
      reflet(S, x, r, ell(440, 800, 300, 80), ['#f6efdc', '#d8ccb0', '#9c8e78'], [440, 720, 440, 880], 6);
      reflet(S, x, r, ell(440, 794, 262, 62), ['#3e6e78', '#6fa8b0', '#bfe6e2'], [440, 732, 440, 856], 4);
      P.dans(x, r, ell(440, 794, 262, 62), 0, () => { P.brume(x, 732, 772, '30,50,60', 0.35, 0); P.lueur(x, 440, 812, 200, '230,255,250', 0.45, 0.3); });
      [[360, 790, 60], [470, 806, 90], [540, 784, 40]].forEach(q => { K.blob(x, r, q[0], q[1], q[2], q[2] * 0.18, null, 1.4); x.save(); x.globalAlpha = 0.6; K.line(x, r, [[q[0] - q[2] * 0.5, q[1] - q[2] * 0.12], [q[0] + q[2] * 0.2, q[1] - q[2] * 0.16]], 2.5, '#ffffff', 0.5); x.restore(); });
      // la petite colonne d'où coule la source
      reflet(S, x, r, [[420, 700], [460, 700], [470, 762], [410, 762]], ['#a89a84', '#efe6d2', '#8a7c68'], [410, 0, 470, 0], 4);
      reflet(S, x, r, ell(440, 696, 30, 10, 20), ['#fbf6ea', '#d8ccb0'], [440, 686, 440, 706], 3);
      G.lumiere(S, x, { cx: 440, cy: 620, feux: [{ x: 440, y: 800, r: 260, k: 0.5, sy: 0.4, c: '200,240,235', a: 0.25 }] });
    },
    (S, C, K) => {
      const steam = k => S.piece('vapeur_' + k, 220, 540, 440, 240, (x, r) => [300, 380, 460, 540, 600].forEach((px, i) => { const d = (k + i) % 2 ? 10 : -10; K.line(x, r, [[px, 760], [px + d, 720], [px - d, 680], [px + d, 640], [px, 600]], 4, '#ffffff', 1); }));
      S.calque({ frames: [steam(0), steam(1)], durees: [0.9, 0.9], alphaMin: 0.25, alphaT: 3.2 });
      const drop = k => S.piece('goutte_' + k, 420, 700, 40, 90, (x, r) => K.blob(x, r, 440, 714 + k * 24, 4 + k, 6 + k, '#9fd0d4', 2));
      S.calque({ frames: [drop(0), drop(1), drop(2), ''], durees: [1.4, 0.2, 0.12, 1.6], sons: ['', '', 'goutte', ''], volume: 0.3 });
    });
})();
