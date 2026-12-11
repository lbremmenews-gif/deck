// Les comptes rendus de la grande carte (écran MapInfo) et ses avis (Un ange majeur, le Trésor…), chacun dans son lieu : la chose à gauche,
// ce qui s'est passé sur la feuille de droite (le jeu l'écrit : CombatScreen.MapScenes.cs). Pas de réponses à cliquer, seulement CONTINUER.
// La Nuit tombe n'a pas de lieu : elle a été retirée du jeu (fil prototype, 2e7f781).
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

  // ---------- L'Autel du Prêtre : un autel de pierre blanche, une nappe, un pain encore tiède… et, sous la nappe, des dents
  rapport('lieu_autel', "L'Autel du Prêtre", "Ce n'était pas ce que vous pensiez. Un autel, du pain encore tiède. Chacun perd 6 PV. Melchisédech gagne 5 % de PV pour le combat final. Cet autel était là avant vous : ce n'est pas un sabotage du possédé.", 'pierre',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 760, seed: 51, heure: 'braise', sx: 440, sy: 560 });
      S.glow(x, 440, 600, 320, 0.3, '255,210,140');
      // l'autel
      K.shape(x, r, [[220, 640], [660, 640], [640, 900], [240, 900]], '#ece4d2', 6);
      K.shape(x, r, [[190, 610], [690, 610], [690, 646], [190, 646]], '#f4eee0', 5);
      // la nappe, et ce qu'il y a dessous : une mâchoire de fer
      K.shape(x, r, [[210, 646], [670, 646], [650, 760], [600, 744], [540, 766], [470, 742], [400, 768], [330, 744], [260, 766], [228, 750]], C.CREAM, 4);
      K.line(x, r, [[440, 650], [440, 760]], 6, C.RED, 0.3);
      for (let i = 0; i < 9; i++) K.shape(x, r, [[262 + i * 40, 900], [282 + i * 40, 856], [302 + i * 40, 900]], '#c9ccd0', 3);
      K.line(x, r, [[250, 900], [630, 900]], 6, C.INK, 0.2);
      // le pain, rond, entaillé
      K.blob(x, r, 440, 590, 74, 32, '#c98a48', 5); K.line(x, r, [[396, 580], [418, 574]], 3, C.INK, 0.4); K.line(x, r, [[436, 572], [462, 568]], 3, C.INK, 0.4); K.line(x, r, [[474, 578], [490, 586]], 3, C.INK, 0.4);
      // deux cierges
      [[260, 610], [620, 610]].forEach(q => { K.shape(x, r, [[q[0] - 12, q[1] - 120], [q[0] + 12, q[1] - 120], [q[0] + 12, q[1]], [q[0] - 12, q[1]]], '#fbf6ea', 3.5); K.line(x, r, [[q[0], q[1] - 120], [q[0], q[1] - 132]], 2, C.INK, 0.2); });
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      const flame = k => S.piece('flammes_' + k, 220, 440, 440, 70, (x, r) => [260, 620].forEach(px => { K.shape(x, r, [[px - 9 - k * 2, 488], [px - 3, 462 - k * 6], [px, 452 - k * 8], [px + 5, 466 - k * 4], [px + 9 + k, 488]], C.YELLOW, 2.5); K.blob(x, r, px, 482, 4, 5, '#e8842c', 0); }));
      S.calque({ frames: [flame(0), flame(1), flame(2), flame(1)], durees: [0.18, 0.14, 0.2, 0.16] });
      const steam = k => S.piece('fumee_' + k, 360, 430, 160, 150, (x, r) => [[410, 0], [440, 1], [470, 0]].forEach((q, i) => { const d = (k + i) % 2 ? 9 : -9; K.line(x, r, [[q[0], 560], [q[0] + d, 530], [q[0] - d, 500], [q[0], 470]], 3.5, '#ffffff', 1); }));
      S.calque({ frames: [steam(0), steam(1)], durees: [0.7, 0.7], alphaMin: 0.3, alphaT: 2.8 });
      S.bruit('feu', 6, 0.1, 1);
    });

  // ---------- Le Pain rompu : une table mise pour un seul, un pain rompu, une chaise reculée. Quelqu'un a déjà mangé ici.
  rapport('lieu_pain', 'Le Pain rompu', "Une table mise, un pain rompu, encore tiède. L'un de vous a déjà mangé ici. Le possédé vient de retrouver un sabotage déjà usé. Il ne lui en reste que 1 pour toute la partie.", 'feuille',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 780, seed: 53, heure: 'soir', sx: 440, sy: 580 });
      // la table et sa nappe
      [[200, 900], [690, 900]].forEach(l => K.line(x, r, [[l[0], 700], [l[0] + (l[0] < 400 ? -10 : 10), l[1]]], 10, '#5b3f2a', 0.2));
      K.shape(x, r, [[150, 640], [740, 640], [770, 720], [120, 720]], '#f4eee0', 5);
      for (let i = 0; i < 8; i++) K.line(x, r, [[150 + i * 80, 646], [126 + i * 86, 716]], 1.6, C.RED, 0.3);
      K.shape(x, r, [[120, 720], [770, 720], [760, 760], [700, 744], [640, 766], [560, 746], [480, 768], [400, 746], [320, 766], [240, 746], [130, 762]], '#f4eee0', 4);
      // une assiette, une coupe renversée, les miettes
      K.blob(x, r, 300, 662, 70, 16, '#fbf8f0', 3.5); K.blob(x, r, 300, 662, 44, 9, null, 1.4);
      K.shape(x, r, [[560, 650], [620, 640], [626, 660], [566, 668]], C.BRASS, 3); K.blob(x, r, 548, 656, 12, 10, C.BRASS, 3);
      [[350, 668], [372, 674], [410, 664], [262, 670], [460, 676], [486, 668]].forEach(q => K.blob(x, r, q[0], q[1], 4, 2.5, '#c98a48', 1.2));
      // le pain, rompu en deux
      K.shape(x, r, [[260, 648], [282, 618], [318, 610], [330, 640], [316, 660], [276, 664]], '#c98a48', 4); K.shape(x, r, [[318, 612], [330, 640], [324, 644], [312, 618]], '#f1dcb0', 2);
      K.shape(x, r, [[400, 662], [404, 630], [436, 616], [462, 626], [470, 650], [446, 668]], '#c98a48', 4); K.shape(x, r, [[404, 630], [418, 626], [414, 660], [400, 662]], '#f1dcb0', 2);
      // la chaise, reculée
      K.line(x, r, [[790, 480], [780, 900]], 9, '#5b3f2a', 0.2); K.line(x, r, [[860, 500], [850, 900]], 9, '#5b3f2a', 0.2);
      K.shape(x, r, [[770, 700], [870, 700], [872, 724], [768, 724]], '#7a5a3a', 4); K.line(x, r, [[790, 540], [858, 548]], 6, '#7a5a3a', 0.2); K.line(x, r, [[790, 600], [858, 606]], 6, '#7a5a3a', 0.2);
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
      G.ciel(S, x, { ground: 800, seed: 55, heure: 'braise', sx: 440, sy: 330, nu: 1 });
      x.save(); x.globalAlpha = 0.5; S.glow(x, 440, 420, 420, 0.5, '255,120,90'); x.restore();
      G.ange(S, x, r, 440, 330, 2.05, { robe: 230, iris: C.RED });
      G.lumiere(S, x, { cx: 440, cy: 420, r: 560, force: 0.56, vignette: 0.6 });
    },
    (S, C, K, G) => {
      const lids = S.piece('paupieres', 330, 220, 230, 230, (x, r) => G.ange(S, x, r, 440, 330, 2.05, { noWings: true, noHalo: true, robe: 40, open: 0, iris: C.RED }));
      S.calque({ frames: ['', lids], durees: [3.2, 0.18], sons: ['', 'paupiere'], volume: 0.25 });
      S.bruit('ange_elan', 7, 0.18, 2);
    });

  // ---------- Le Trésor : la croix disait vrai, un coffre ouvert sous le nuage, qui brille
  rapport('lieu_tresor', 'Le Trésor', 'La croix disait vrai : un coffre, sous le nuage. Chacun se soigne de 8 PV et améliore une carte. La table ouvre le coffre : une relique.', 'parchemin',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 740, seed: 57, heure: 'or', sx: 440, sy: 540 });
      S.glow(x, 440, 640, 280, 0.5, '255,220,120');
      // le trou dans le nuage et la croix rouge à côté
      K.blob(x, r, 440, 860, 300, 50, '#d9ccb0', 4);
      K.line(x, r, [[700, 900], [760, 940]], 10, C.RED, 0.3); K.line(x, r, [[760, 900], [700, 940]], 10, C.RED, 0.3);
      // le coffre ouvert
      K.shape(x, r, [[280, 720], [600, 720], [590, 860], [290, 860]], '#8a5a36', 6);
      K.shape(x, r, [[280, 720], [300, 600], [580, 600], [600, 720]], '#7a4a2a', 5);
      [340, 540].forEach(xx => K.line(x, r, [[xx, 604], [xx, 858]], 6, C.BRASS, 0.3));
      K.shape(x, r, [[296, 716], [584, 716], [570, 690], [310, 690]], C.YELLOW, 4);
      [[350, 690], [400, 684], [460, 688], [520, 682], [560, 692], [430, 676]].forEach(q => K.blob(x, r, q[0], q[1], 16, 7, C.BRASS, 2.5));
      S.box(x, r, 424, 740, 456, 776, C.BRASS, 3);
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      const glint = k => S.piece('eclat_' + k, 260, 560, 360, 160, (x, r) => [[340, 650], [470, 620], [560, 660]].forEach((q, i) => { if (i === k) { K.line(x, r, [[q[0] - 16, q[1]], [q[0] + 16, q[1]]], 3, '#ffffff', 0.2); K.line(x, r, [[q[0], q[1] - 16], [q[0], q[1] + 16]], 3, '#ffffff', 0.2); } }));
      S.calque({ frames: [glint(0), '', glint(1), '', glint(2), ''], durees: [0.25, 0.6, 0.25, 0.7, 0.25, 0.9], sons: ['or', '', '', '', '', ''], volume: 0.12 });
    });

  // ---------- La Carte au trésor : un parchemin cloué à un piquet planté dans le nuage, une croix rouge, un chemin en pointillé
  rapport('lieu_carte_tresor', 'La Carte au trésor', "Un parchemin cloué au nuage, une croix à l'encre rouge. Elle est à 5 pas d'ici, marquée sur la carte de tous.", 'feuille',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 760, seed: 59, heure: 'matin', sx: 440, sy: 560 });
      K.line(x, r, [[440, 520], [446, 900]], 14, '#5b3f2a', 0.2);
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      const map = S.piece('parchemin', 230, 300, 430, 330, (x, r) => {
        K.shape(x, r, [[260, 330], [630, 324], [624, 590], [254, 598]], '#efe0b8', 5);
        [[262, 330], [630, 326]].forEach(q => K.blob(x, r, q[0], q[1], 14, 10, '#d9c69a', 3));
        // le plateau en pointillé, le chemin, la croix
        x.save(); x.globalAlpha = 0.4; for (let i = 0; i < 5; i++) for (let j = 0; j < 4; j++) S.box(x, r, 300 + i * 58, 370 + j * 50, 350 + i * 58, 412 + j * 50, null, 1.2); x.restore();
        const path = [[320, 560], [360, 520], [420, 520], [470, 470], [540, 450], [580, 400]];
        for (let i = 0; i < path.length - 1; i++) K.line(x, r, [path[i], path[i + 1]], 3, C.INK, 0.4);
        K.line(x, r, [[566, 386], [594, 414]], 6, C.RED, 0.3); K.line(x, r, [[594, 386], [566, 414]], 6, C.RED, 0.3);
        K.blob(x, r, 445, 330, 7, 7, '#9a8f80', 2.5);
      });
      S.calque({ frames: [map], rot: 1.6, rotT: 3.2, px: 0.5, py: 0.08, sons: [], durees: [] });
      S.bruit('feuilles', 6, 0.15, 1);
    });

  // ---------- Le Gardien parle : le gardien de l'étage, vaincu, assis dans le nuage, ailes tombantes, auréole cassée. Un seul œil s'ouvre, et la vérité.
  const GX = 400, GY = 540, GK = 1.5, GR = 0.16;
  rapport('lieu_gardien', 'Le Gardien parle', "Le Gardien tombé dit la vérité : la Porte de l'étage est à 3 pas d'ici. Cette distance est sûre. Elle est inscrite sur la carte.", 'pierre',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 720, seed: 61, heure: 'soir', sx: 440, sy: 520 });
      x.save(); x.translate(GX, GY); x.rotate(GR); x.scale(GK, GK);
      // les ailes tombent jusqu'au nuage
      [-1, 1].forEach(m => {
        K.shape(x, r, [[m * 26, 40], [m * 84, 22], [m * 132, 74], [m * 150, 176], [m * 122, 236], [m * 64, 214], [m * 34, 118]], '#f7f2e6', 4);
        [0, 1, 2].forEach(i => K.line(x, r, [[m * (60 + i * 22), 70 + i * 8], [m * (74 + i * 18), 196 + i * 6]], 2, C.INK, 0.4));
      });
      x.restore();
      x.save(); x.translate(GX, GY); x.rotate(GR); G.ange(S, x, r, 0, 0, GK, { noWings: true, noHalo: true, robe: 150, open: 0 }); x.restore();
      // l'auréole tombée, cassée en deux
      x.save(); x.translate(660, 860); x.rotate(-0.3); K.ring(x, r, 0, 0, 52, 14, 40, 8, C.YELLOW, 3); x.restore();
      K.line(x, r, [[650, 842], [668, 880]], 7, G.CLOUD, 0.2);
      // une plume arrachée
      K.shape(x, r, [[150, 880], [230, 840], [246, 852], [166, 892]], '#fbf8f0', 3); K.line(x, r, [[150, 890], [246, 846]], 1.6, C.INK, 0.3);
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      // l'œil du milieu s'ouvre de temps en temps : c'est lui qui parle
      const eye = k => S.piece('oeil_' + k, GX - 60, GY - 60, 120, 110, (x, r) => { x.save(); x.translate(GX, GY); x.rotate(GR); x.scale(GK, GK); K.almond(x, r, 0, -4, 15, 9.3, C.BLUE, 0, false, [0, 0.6, 1][k]); x.restore(); });
      S.calque({ frames: [eye(0), eye(1), eye(2), eye(2), eye(1)], durees: [2.6, 0.1, 1.6, 0.4, 0.1], sons: ['', 'paupiere', '', '', ''], volume: 0.2 });
      S.bruit('murmure', 7, 0.15, 3);
    });

  // ---------- La Porte (et la Porte de l'étage) : une porte immense, debout sur le nuage, de la lumière dessous
  rapport('lieu_porte', 'La Porte de l\'étage', "Elle est là. Derrière, l'étage suivant. Devant, quelqu'un vous attend.", 'pierre',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 860, seed: 63, heure: 'azur', sx: 440, sy: 660 });
      // la porte : chambranle, deux battants, de grands clous
      K.shape(x, r, [[210, 880], [210, 300], [440, 190], [670, 300], [670, 880]], '#e8dfc8', 6);
      K.shape(x, r, [[250, 880], [250, 320], [440, 230], [630, 320], [630, 880]], '#6a4b3a', 5);
      K.line(x, r, [[440, 232], [440, 878]], 4, C.INK, 0.2);
      for (let j = 0; j < 6; j++) [-1, 1].forEach(m => [0, 1].forEach(i => K.blob(x, r, 440 + m * (60 + i * 80), 380 + j * 86, 7, 7, C.BRASS, 2.5)));
      [-1, 1].forEach(m => K.blob(x, r, 440 + m * 22, 600, 12, 12, C.BRASS, 3));
      G.lumiere(S, x, { cx: 440, cy: 560 });
    },
    (S, C, K) => {
      const light = S.piece('lumiere', 200, 820, 480, 120, (x, r) => { S.glow(x, 440, 880, 200, 0.6, '255,236,170'); x.fillStyle = 'rgba(255,240,190,0.85)'; x.fillRect(254, 872, 372, 8); });
      S.calque({ frames: [light], alphaMin: 0.35, alphaT: 2.6, devant: true });
      S.bruit('vent', 8, 0.15, 2);
    });

  // ---------- La Cloche : une cloche de bronze dans un portique de bois, qui sonne toute seule
  rapport('lieu_cloche', 'La Cloche', "La cloche sonne. Quelque part, la Porte a bougé de 2 cases. Toutes les annonces d'avant ne valent plus rien. On élit un nouveau Chef.", 'feuille',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 820, seed: 65, heure: 'matin', sx: 440, sy: 620 });
      // le portique
      [[250, 300], [630, 300]].forEach(p => K.line(x, r, [[p[0], p[1]], [p[0] + (p[0] < 400 ? -30 : 30), 860]], 16, '#5b3f2a', 0.2));
      K.shape(x, r, [[210, 280], [670, 280], [670, 314], [210, 314]], '#7a5a3a', 5);
      G.lumiere(S, x, { cx: 440, cy: 560 });
    },
    (S, C, K) => {
      const bell = S.piece('cloche', 300, 300, 280, 360, (x, r) => {
        K.line(x, r, [[440, 312], [440, 350]], 6, C.INK, 0.2);
        K.shape(x, r, [[400, 350], [480, 350], [500, 420], [520, 540], [560, 590], [320, 590], [360, 540], [380, 420]], '#b9862a', 6);
        K.line(x, r, [[350, 560], [530, 560]], 3, C.INK, 0.3); K.line(x, r, [[380, 430], [500, 430]], 2, C.INK, 0.3);
        K.blob(x, r, 440, 620, 20, 20, '#7a5a3a', 4);
      });
      S.calque({ frames: [bell], rot: 12, rotT: 2.4, px: 0.5, py: 0.04, sons: [], durees: [] });
      S.bruit('hotel_cloche', 2.4, 0.18, 0);
    });

  // ---------- Case faussée : le sol sonne creux. Une dalle de nuage fendue, un trou, et l'empreinte de la Porte qui a sauté ailleurs
  rapport('lieu_faussee', 'Case faussée', "Le possédé avait faussé cette case. La Porte a sauté ailleurs sur la carte. Toutes les annonces d'avant ne valent plus rien. « Fausser une case » ne sert qu'une fois par partie : c'est fait.", 'feuille',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 700, seed: 67, heure: 'braise', sx: 440, sy: 500 });
      // la fente et le trou
      K.blob(x, r, 440, 820, 220, 54, '#2c2a33', 5);
      [[230, 790, 320, 760], [660, 790, 580, 752], [440, 770, 470, 720]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 3, C.INK, 0.6));
      // l'empreinte de la Porte, en pointillé, et la flèche vers ailleurs
      x.save(); x.setLineDash([14, 12]); x.strokeStyle = C.INK; x.lineWidth = 4; x.beginPath(); x.moveTo(340, 760); x.lineTo(340, 440); x.lineTo(440, 380); x.lineTo(540, 440); x.lineTo(540, 760); x.stroke(); x.restore();
      K.line(x, r, [[560, 480], [700, 380], [780, 330]], 5, C.RED, 0.4); K.shape(x, r, [[770, 312], [806, 318], [786, 350]], C.RED, 2);
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      const dust = k => S.piece('poussiere_' + k, 260, 700, 360, 140, (x, r) => { for (let i = 0; i < 7; i++) K.blob(x, r, 300 + i * 46 + k * 6, 790 - ((i * 13 + k * 17) % 50), 5, 4, '#bdb2a0', 1.2); });
      S.calque({ frames: [dust(0), dust(1), dust(2)], durees: [0.5, 0.5, 0.5], alphaMin: 0.3, alphaT: 1.5 });
      S.bruit('toc', 5, 0.2, 1);
    });

  // ---------- La nuée : une nuée vide, personne à combattre. Des cartes de départ abandonnées flottent dans la brume.
  rapport('lieu_nuee', 'La nuée', 'Une nuée vide. Personne à combattre : chacun trie son jeu. 3 cartes améliorées, 1 carte de départ laissée dans la nuée.', 'feuille',
    (S, x, r, C, K, G) => {
      const hh = G.heure('gris'); S.P.ciel(x, 0, 1080, hh.ciel); S.P.lueur(x, 440, 300, 700, '255,250,230', 0.5);
      x.save(); x.globalAlpha = 0.55; G.nuage(S, x, 520, 69, { fill: '#f7f3ea', open: true, flat: true }); x.restore();
      G.nuage(S, x, 860, 71, {});
      G.lumiere(S, x, { cx: 440, cy: 560 });
    },
    (S, C, K) => {
      [[260, 460, -0.2], [470, 400, 0.15], [640, 520, -0.1]].forEach((c, i) => {
        const card = S.piece('carte_' + i, c[0] - 70, c[1] - 90, 140, 180, (x, r) => { x.save(); x.translate(c[0], c[1]); x.rotate(c[2]); K.shape(x, r, [[-46, -70], [46, -70], [46, 70], [-46, 70]], '#f4eee0', 4); K.shape(x, r, [[-36, -58], [36, -58], [36, 10], [-36, 10]], '#d9cfba', 2); K.line(x, r, [[-30, 34], [30, 34]], 2, C.INK, 0.3); K.line(x, r, [[-30, 48], [20, 48]], 2, C.INK, 0.3); x.restore(); });
        S.calque({ frames: [card], bob: 10 + i * 3, bobT: 3.4 + i * 0.6, rot: 4, rotT: 4.4 + i, phase: i * 0.9 });
      });
      S.bruit('vent', 8, 0.15, 2);
    });

  // ---------- La Repousse : une source tiède dans le nuage, une vasque de pierre, de la vapeur
  rapport('lieu_repousse', 'La Repousse', 'Une source tiède. Le Crapaud y plonge l\'épaule. Son bras repousse. Il retrouve toute son énergie.', 'parchemin',
    (S, x, r, C, K, G) => {
      G.ciel(S, x, { ground: 700, seed: 73, heure: 'matin', sx: 440, sy: 500 });
      K.blob(x, r, 440, 800, 300, 80, '#d8ccb0', 6);
      K.blob(x, r, 440, 790, 260, 60, '#8fc0c4', 4);
      [[360, 786, 60], [470, 800, 90], [540, 780, 40]].forEach(q => K.blob(x, r, q[0], q[1], q[2], q[2] * 0.18, null, 1.4));
      K.shape(x, r, [[420, 700], [460, 700], [470, 760], [410, 760]], '#d8ccb0', 4); K.blob(x, r, 440, 696, 30, 10, '#e6dcc4', 3);
      G.lumiere(S, x, { cx: 440, cy: 620 });
    },
    (S, C, K) => {
      const steam = k => S.piece('vapeur_' + k, 220, 540, 440, 240, (x, r) => [300, 380, 460, 540, 600].forEach((px, i) => { const d = (k + i) % 2 ? 10 : -10; K.line(x, r, [[px, 760], [px + d, 720], [px - d, 680], [px + d, 640], [px, 600]], 4, '#ffffff', 1); }));
      S.calque({ frames: [steam(0), steam(1)], durees: [0.9, 0.9], alphaMin: 0.25, alphaT: 3.2 });
      const drop = k => S.piece('goutte_' + k, 420, 700, 40, 90, (x, r) => K.blob(x, r, 440, 714 + k * 24, 4 + k, 6 + k, '#8fc0c4', 2));
      S.calque({ frames: [drop(0), drop(1), drop(2), ''], durees: [1.4, 0.2, 0.12, 1.6], sons: ['', '', 'goutte', ''], volume: 0.3 });
    });
})();
