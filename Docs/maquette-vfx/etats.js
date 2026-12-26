// Pastilles d'état lisibles (retour de Loïc, 8 décembre : « on ne voit pas bien les débuffs »).
// Un picto par état (128 x 128) et deux fonds de pastille (malus, bonus), dans le trait du jeu.
//   node etats.js <dossier>          exporte les PNG (fond transparent) pour Unity/Assets/_Project/Art/UI
//   node etats.js <dossier> planche  ajoute planche_etats.png : les pastilles à leur taille d'écran, pour juger la lisibilité
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const out = process.argv[2]; fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') }); await p.addScriptTag({ path: path.resolve(__dirname, 'ui.js') });
  const files = await p.evaluate((sheet) => {
    const K = window.inkKit, U = window.inkUI, res = {};
    const { CREAM, RED, BLUE, YELLOW, GREEN, INK } = K;
    // La tête du hibou en Ombre, seule : la pastille « Désigné » et, en grand, le sceau posé sur la carte de l'ange
    const owlSeal = (c, r) => {
      K.shape(c, r, [[-34, 26], [-44, -36], [-22, -16], [22, -16], [44, -36], [34, 26], [0, 44]], '#23202a', 6);
      for (const sd of [-1, 1]) { K.blob(c, r, sd * 16, 2, 15, 15, CREAM, 4); K.blob(c, r, sd * 16, 2, 9, 9, RED, 0); K.blob(c, r, sd * 16, 2, 3.4, 3.4, INK, 0); }
      K.shape(c, r, [[-6, 14], [6, 14], [0, 32]], YELLOW, 3);
    };
    const PALE_RED = '#f4cdbd', PALE_GREEN = '#d6e6c9', GREY = '#9aa3ad';
    // ---------- les pictos, dessinés dans une boîte de ±50 ----------
    const G = {
      // Entaille (Crapaud) : une plaie rouge recousue de trois points
      entaille: (c, r) => { K.grp(c, 0, 0, -0.6, 0, 0, 1, 1, () => { K.shape(c, r, [[-44, 0], [-10, -12], [44, 0], [-10, 12]], RED, 6); for (let i = -1; i <= 1; i++) K.line(c, r, [[i * 22, -24], [i * 22, 24]], 5, INK, 1); }); },
      // Brûlure (Serpent) : une flamme
      brulure: (c, r) => { K.shape(c, r, [[2, -48], [22, -10], [32, 18], [16, 44], [-16, 44], [-32, 18], [-14, -4], [-6, -24]], RED, 6); K.shape(c, r, [[0, -8], [12, 14], [10, 32], [-10, 32], [-14, 16]], YELLOW, 4); },
      // Aveu (Hibou) : une bulle de parole avec trois points
      aveu: (c, r) => { K.shape(c, r, [[-44, -34], [44, -34], [44, 16], [0, 16], [-22, 44], [-18, 16], [-44, 16]], CREAM, 6); for (let i = -1; i <= 1; i++) K.blob(c, r, i * 22, -9, 6.5, 6.5, INK, 0); },
      // Gage (Rat) : une pièce avec son étiquette de mise en gage
      gage: (c, r) => { K.blob(c, r, -6, 4, 36, 36, YELLOW, 6); K.blob(c, r, -6, 4, 20, 20, null, 4); K.line(c, r, [[20, -22], [40, -44]], 4, INK, 1); K.shape(c, r, [[30, -50], [50, -46], [46, -26], [28, -32]], RED, 4); },
      // Force : un poing rouge levé
      force: (c, r) => { K.shape(c, r, [[-16, 46], [-16, 4], [16, 4], [16, 46]], RED, 6); K.shape(c, r, [[-30, 8], [-30, -34], [-14, -40], [-12, -44], [4, -46], [6, -42], [20, -42], [30, -34], [30, 8]], RED, 6); K.line(c, r, [[-12, -38], [-12, -14]], 4, INK, 1); K.line(c, r, [[5, -40], [5, -14]], 4, INK, 1); K.line(c, r, [[-30, -10], [20, -10]], 4, INK, 1); },
      // Affaibli : une épée cassée en deux
      affaibli: (c, r) => { K.grp(c, 0, 0, 0.5, 0, 0, 1, 1, () => { K.shape(c, r, [[-8, 14], [-8, -8], [0, -2], [8, -10], [8, 14]], GREY, 5); K.shape(c, r, [[-26, 14], [26, 14], [26, 23], [-26, 23]], YELLOW, 5); K.shape(c, r, [[-5, 23], [5, 23], [5, 44], [-5, 44]], GREY, 4); }); K.grp(c, 14, -30, 1.25, 0, 0, 1, 1, () => K.shape(c, r, [[-7, 16], [0, 22], [7, 14], [6, -14], [0, -26], [-6, -14]], GREY, 5)); },
      // Sonné : trois étoiles qui tournent autour de la tête
      sonne: (c, r) => { const star = (x, y, k) => { const pts = []; for (let i = 0; i < 10; i++) { const a = i / 10 * Math.PI * 2 - Math.PI / 2, l = (i % 2 ? 9 : 21) * k; pts.push([x + Math.cos(a) * l, y + Math.sin(a) * l]); } K.shape(c, r, pts, YELLOW, 4.5); }; K.line(c, r, [[-40, 18], [-16, 34], [16, 34], [40, 18]], 4, INK, 1); star(-28, -4, 1); star(26, -8, 1.05); star(0, -30, 0.9); },
      // Tenu (la langue du Crapaud) : une cible, il subit le double
      expose: (c, r) => { K.blob(c, r, 0, 0, 42, 42, CREAM, 6); K.blob(c, r, 0, 0, 27, 27, RED, 5); K.blob(c, r, 0, 0, 10, 10, CREAM, 4); },
      // Enfermé : une cage
      enferme: (c, r) => { K.shape(c, r, [[-36, -30], [36, -30], [36, 42], [-36, 42]], CREAM, 6); for (let i = -1; i <= 1; i++) K.line(c, r, [[i * 18, -30], [i * 18, 42]], 6, INK, 1); K.shape(c, r, [[-12, -30], [-12, -44], [12, -44], [12, -30]], null, 5); },
      // Provocation : un écu au milieu d'un viseur (il prend les coups)
      provocation: (c, r) => { K.shape(c, r, [[-34, -38], [34, -38], [34, 4], [0, 44], [-34, 4]], BLUE, 6); K.line(c, r, [[-16, -8], [-2, 8], [20, -20]], 7, CREAM, 1); },
      // Relais : deux flèches qui se suivent en rond (la prochaine attaque d'un autre est jouée deux fois)
      relais: (c, r) => { K.shape(c, r, [[-40, -6], [-40, -30], [14, -30], [14, -44], [42, -20], [14, 2], [14, -10], [-20, -10], [-20, -6]], YELLOW, 5); K.shape(c, r, [[40, 8], [40, 32], [-14, 32], [-14, 46], [-42, 22], [-14, 0], [-14, 12], [20, 12], [20, 8]], RED, 5); },
      // Sapé : deux chevrons rouges vers le bas (ses coups font moins mal)
      sape: (c, r) => { for (let k = 0; k < 2; k++) K.shape(c, r, [[-34, -36 + k * 36], [0, -8 + k * 36], [34, -36 + k * 36], [34, -18 + k * 36], [0, 12 + k * 36], [-34, -18 + k * 36]], GREY, 5); },
      // Derrière la Porte : une porte fermée
      scelle: (c, r) => { K.shape(c, r, [[-28, -42], [28, -42], [28, 44], [-28, 44]], YELLOW, 6); K.shape(c, r, [[-16, -30], [16, -30], [16, -4], [-16, -4]], null, 4); K.shape(c, r, [[-16, 8], [16, 8], [16, 32], [-16, 32]], null, 4); K.blob(c, r, 18, 2, 5, 5, INK, 0); },
      // Isolé : un mur entre lui et les autres
      isole: (c, r) => { K.blob(c, r, -30, 6, 13, 13, CREAM, 5); K.shape(c, r, [[-8, -44], [8, -44], [8, 44], [-8, 44]], GREY, 6); K.line(c, r, [[-8, -14], [8, -14]], 3, INK, 0); K.line(c, r, [[-8, 14], [8, 14]], 3, INK, 0); K.blob(c, r, 30, -8, 9, 9, CREAM, 4); K.blob(c, r, 32, 18, 9, 9, CREAM, 4); },
      // Piquants : une boule hérissée
      epines: (c, r) => { const pts = []; for (let i = 0; i < 20; i++) { const a = i / 20 * Math.PI * 2, l = i % 2 ? 22 : 46; pts.push([Math.cos(a) * l, Math.sin(a) * l]); } K.shape(c, r, pts, GREEN, 5); K.blob(c, r, 0, 0, 12, 12, CREAM, 3); },
      // Main tenue : une moufle
      main_tenue: (c, r) => { K.shape(c, r, [[-22, 44], [-22, -10], [-16, -40], [16, -40], [24, -10], [24, 44]], RED, 6); K.shape(c, r, [[24, -4], [42, -18], [46, 2], [24, 20]], RED, 5); K.shape(c, r, [[-26, 28], [28, 28], [28, 46], [-26, 46]], CREAM, 5); },
      // Bis : « ×2 »
      // Déjà-vu (Les Backrooms) : deux portes jaunes, exactement la même, l'une derrière l'autre
      deja_vu: (c, r) => { K.shape(c, r, [[-4, 30], [-4, -46], [40, -46], [40, 30]], CREAM, 5); K.shape(c, r, [[-38, 46], [-38, -30], [8, -30], [8, 46]], YELLOW, 6); K.blob(c, r, -2, 10, 5.5, 5.5, INK, 0); K.blob(c, r, 32, -6, 4, 4, INK, 0); },
      bis: (c, r) => { K.blob(c, r, 0, 0, 44, 44, YELLOW, 6); U.text(c, '×2', 0, 4, 50); },
      // En Ombre : une lune noire
      ombre: (c, r) => { K.blob(c, r, 0, 0, 42, 42, INK, 4); K.blob(c, r, 16, -8, 30, 30, CREAM, 0); },
      // Maîtrise : une médaille à ruban
      maitrise: (c, r) => { K.shape(c, r, [[-22, -46], [-4, -46], [6, -12], [-10, -6]], BLUE, 5); K.shape(c, r, [[22, -46], [4, -46], [-6, -12], [10, -6]], RED, 5); K.blob(c, r, 0, 14, 30, 30, YELLOW, 6); K.blob(c, r, 0, 14, 14, 14, CREAM, 4); },
      // Un bras en moins : la carte du héros, un coin arraché à l'épaule (pas d'énergie un tour sur deux)
      bras_droit: (c, r) => { K.shape(c, r, [[-36, -40], [-2, -40], [6, -26], [-4, -16], [10, -6], [28, 0], [28, 46], [-36, 46]], CREAM, 6); K.line(c, r, [[-2, -40], [6, -26], [-4, -16], [10, -6], [28, 0]], 4, RED, 1); K.shape(c, r, [[16, -48], [44, -48], [46, -20], [34, -24], [24, -34]], GREY, 5); K.line(c, r, [[-22, 14], [10, 14]], 4, INK, 1); K.line(c, r, [[-22, 28], [10, 28]], 4, INK, 1); },
      // Bulles (Poisson) : trois bulles en l'air, elles éclateront au début de son prochain tour
      bulles: (c, r) => { const TEAL = '#8fd0d6'; K.blob(c, r, -14, 14, 30, 30, TEAL, 6); K.blob(c, r, -24, 4, 8, 8, CREAM, 0); K.blob(c, r, 28, -18, 17, 17, TEAL, 5); K.blob(c, r, 23, -23, 5, 5, CREAM, 0); K.blob(c, r, 30, 30, 10, 10, TEAL, 4); },
      // Glissant (Poisson) : une goutte, le prochain coup d'ange passe à côté
      glissant: (c, r) => { const TEAL = '#3f8f9a'; K.shape(c, r, [[0, -46], [20, -12], [31, 14], [22, 37], [0, 46], [-22, 37], [-31, 14], [-20, -12]], TEAL, 6); K.line(c, r, [[-15, 12], [-10, 26], [0, 31]], 5, CREAM, 1); },
      // Croc (Chien) : une dent pointue sous la gencive, ce que vaut chacune de ses morsures
      croc: (c, r) => { K.shape(c, r, [[-24, -30], [24, -30], [19, 2], [5, 46], [-3, 46], [-17, 2]], CREAM, 6); K.shape(c, r, [[-40, -46], [40, -46], [40, -26], [-40, -26]], RED, 6); },
      // Proie (Chien) : une empreinte de patte rouge sur l'ange qu'il traque
      // Ventre (Serpent) : un ventre de serpent rond et plein, bleu étoilé, les Bouchées avalées depuis le début de la partie
      ventre: (c, r) => { K.blob(c, r, 0, 4, 44, 38, BLUE, 6); for (const [x, y] of [[-18, -10], [14, -16], [2, 8], [24, 6], [-22, 10]]) K.blob(c, r, x, y, 5, 5, YELLOW, 0); },
      // Couteau planté (Rat) : un couteau planté droit, une goutte rouge au pied de la lame
      couteau: (c, r) => { K.grp(c, 0, 0, 0.35, 0, 0, 1, 1, () => { K.shape(c, r, [[-9, -48], [9, -48], [9, -14], [-9, -14]], RED, 5); K.shape(c, r, [[-20, -14], [20, -14], [20, -6], [-20, -6]], INK, 3); K.shape(c, r, [[-9, -6], [9, -6], [9, 26], [0, 42], [-9, 26]], CREAM, 5); }); K.blob(c, r, 22, 40, 7, 9, RED, 3); },
      proie: (c, r) => { K.shape(c, r, [[0, -4], [20, 4], [32, 24], [22, 42], [0, 36], [-22, 42], [-32, 24], [-20, 4]], RED, 6); for (const [x, y, k] of [[-34, -12, 1], [-13, -34, 1.1], [13, -34, 1.1], [34, -12, 1]]) K.blob(c, r, x, y, 9.5 * k, 12 * k, RED, 5); },
      // Neuf vies (La Boîte de Schrödinger) : une tête de chat roux, les yeux grands ouverts. Il vient de retomber sur ses pattes
      neuf_vies: (c, r) => { const OR = '#e8943a'; [-1, 1].forEach(s => { K.shape(c, r, [[s * 8, -16], [s * 34, -46], [s * 44, 4]], OR, 6); K.shape(c, r, [[s * 20, -18], [s * 32, -32], [s * 35, -8]], RED, 0); }); K.blob(c, r, 0, 10, 45, 34, OR, 6); [-9, 0, 9].forEach(x => K.line(c, r, [[x, -22], [x * 0.8, -10]], 4, INK, 0.3)); [-18, 18].forEach(x => { K.blob(c, r, x, 6, 13, 13, YELLOW, 4); K.blob(c, r, x, 6, 6, 7, INK, 0); }); K.shape(c, r, [[-6, 20], [6, 20], [0, 28]], RED, 2.5); },
      // Ange désigné (Hibou en Ombre) : la tête du hibou noir, deux yeux rouges ; sa prochaine carte tombera sur cet ange
      designe: (c, r) => owlSeal(c, r)
    };
    // Le casque (message du lancement : « il faut être en vocal sur Discord pour jouer »)
    const casque = (c, r) => { const arc = []; for (let i = 0; i <= 10; i++) { const a = Math.PI + i / 10 * Math.PI; arc.push([Math.cos(a) * 36, 4 + Math.sin(a) * 42]); } K.line(c, r, arc, 8, INK, 1); K.shape(c, r, [[-48, 0], [-28, 0], [-28, 36], [-48, 36]], RED, 6); K.shape(c, r, [[28, 0], [48, 0], [48, 36], [28, 36]], RED, 6); K.line(c, r, [[-38, 36], [-34, 47], [-10, 47]], 5, INK, 1); K.blob(c, r, -4, 47, 7, 7, YELLOW, 4); };
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w; c.height = h; const x = c.getContext('2d'); fn(x); res[name] = c.toDataURL('image/png'); };
    const glyph = (x, name, cx, cy, k, seed) => U.at(x, cx, cy, k, () => G[name](x, K.rnd(seed || 7)));
    Object.keys(G).forEach(g => mk('etat_' + g, 128, 128, x => glyph(x, g, 64, 64, 1.05, 7)));
    mk('picto_casque', 128, 128, x => U.at(x, 64, 62, 1.05, () => casque(x, K.rnd(7))));
    // ---------- les cases de la grande carte (refonte du 8 décembre) : nuée, coffre, zone secrète, cloche, Autel du Prêtre ----------
    const CASES = {
      nuee: (c, r) => { K.blob(c, r, -22, 10, 24, 19, CREAM, 6); K.blob(c, r, 6, -8, 28, 26, CREAM, 6); K.blob(c, r, 30, 12, 20, 17, CREAM, 6); K.blob(c, r, -22, 10, 19, 14, CREAM, 0); K.blob(c, r, 6, -6, 23, 21, CREAM, 0); K.blob(c, r, 28, 12, 15, 12, CREAM, 0); K.blob(c, r, 4, 12, 30, 12, CREAM, 0); K.line(c, r, [[-34, 27], [40, 27]], 6, INK, 1); },
      coffre: (c, r) => { K.shape(c, r, [[-40, -6], [40, -6], [40, 38], [-40, 38]], YELLOW, 6); K.shape(c, r, [[-40, -6], [-32, -36], [32, -36], [40, -6]], RED, 6); K.shape(c, r, [[-9, -14], [9, -14], [9, 8], [-9, 8]], CREAM, 4); K.blob(c, r, 0, -3, 3.5, 3.5, INK, 0); },
      secret: (c, r) => { K.shape(c, r, [[0, -46], [46, 38], [-46, 38]], BLUE, 6); K.blob(c, r, 0, 6, 11, 11, CREAM, 4); K.shape(c, r, [[-6, 12], [6, 12], [10, 30], [-10, 30]], CREAM, 4); },
      cloche: (c, r) => { K.shape(c, r, [[-10, -38], [10, -38], [24, -10], [28, 20], [42, 32], [-42, 32], [-28, 20], [-24, -10]], YELLOW, 6); K.blob(c, r, 0, 40, 8, 8, INK, 0); K.blob(c, r, 0, -43, 6, 6, INK, 0); K.line(c, r, [[-24, 12], [24, 12]], 4, INK, 1); },
      autel: (c, r) => { K.shape(c, r, [[-32, 6], [32, 6], [32, 42], [-32, 42]], GREY, 6); K.shape(c, r, [[-46, -8], [46, -8], [46, 8], [-46, 8]], CREAM, 6); K.shape(c, r, [[-12, -8], [12, -8], [12, 30], [0, 20], [-12, 30]], RED, 5); for (const x of [-30, 30]) { K.shape(c, r, [[x - 5, -30], [x + 5, -30], [x + 5, -8], [x - 5, -8]], YELLOW, 4); K.blob(c, r, x, -40, 5, 8, RED, 3); } },
    };
    Object.keys(CASES).forEach(g => mk('case_' + g, 128, 128, x => U.at(x, 64, 64, 1.05, () => CASES[g](x, K.rnd(11)))));
    // ---------- le faux Christ cosmique (demande de Loïc, 8 décembre) : une caricature dessinée, sans nom ni photo ----------
    // Silhouette seule : crâne dégarni, longs cheveux gris, robe blanche, bras levés, une auréole tenue par un fil de fer.
    const FLESH = '#e8b89a';
    const star4 = (c, r, x, y, k, col) => K.shape(c, r, [[x, y - 10 * k], [x + 3 * k, y - 3 * k], [x + 10 * k, y], [x + 3 * k, y + 3 * k], [x, y + 10 * k], [x - 3 * k, y + 3 * k], [x - 10 * k, y], [x - 3 * k, y - 3 * k]], col || YELLOW, 2.5);
    const haloRing = (c, r, x, y, rx, ry, lw) => { const e = []; for (let i = 0; i <= 16; i++) { const a = i / 16 * Math.PI * 2; e.push([x + Math.cos(a) * rx, y + Math.sin(a) * ry]); } K.line(c, r, e, lw + 4, INK, 1); K.line(c, r, e, lw, YELLOW, 1); };
    // La tête (retours de Loïc du 8 et du 9 décembre : « la tête ne correspond pas à la silhouette, les cheveux ne sont pas conformes ») :
    // un très haut crâne en œuf, nu et luisant jusqu'aux oreilles ; les cheveux gris ne partent que de l'arrière, sous la ligne des
    // oreilles, et tombent longs et raides ; une barbe grise taillée court. Le dessin se lit à la silhouette avant les traits.
    // spread : 0 = cheveux qui tombent (debout), 1 = cheveux étalés en éventail sur l'oreiller (couché). L : longueur des mèches.
    const HAIR = '#c9ccd1', HAIR2 = '#aeb3ba';
    const christHead = (c, r, x, y, k, L, spread) => U.at(c, x, y, k, () => {
      L = L || 1; spread = spread || 0;
      // la masse des cheveux, derrière la tête, depuis le bas de l'arrière du crâne
      [-1, 1].forEach(m => {
        if (spread) {
          // couché : étalés sur l'oreiller, de chaque côté, à hauteur des oreilles, en mèches qui ondulent
          K.shape(c, r, [[m * 15, -6], [m * 30, -14], [m * 46, -16], [m * 58, -8], [m * 52, 0], [m * 60, 10], [m * 48, 20], [m * 32, 18], [m * 18, 14]], HAIR, 3.2);
          for (let i = 0; i < 3; i++) K.line(c, r, [[m * 20, -4 + i * 7], [m * 34, -8 + i * 9], [m * (48 + (i % 2) * 4), -8 + i * 11]], 1.6, INK, 0.55);
        } else {
          // debout : deux longues mèches raides, étroites, qui tombent derrière les épaules
          const low = 30 + 40 * L;
          K.shape(c, r, [[m * 13, 4], [m * 22, 2], [m * 27, 20], [m * 29, low * 0.72], [m * 26, low], [m * 19, low * 0.94], [m * 16, low * 0.62], [m * 14, 22]], HAIR, 3.2);
          K.line(c, r, [[m * 21, 10], [m * 23, low * 0.5], [m * 22, low * 0.85]], 1.5, INK, 0.55);
        }
      });
      // le crâne : haut, en œuf, nu jusqu'aux oreilles
      K.blob(c, r, 0, -6, 19, 27, FLESH, 5);
      // deux oreilles, et juste dessous les premières mèches (rien au-dessus)
      [-1, 1].forEach(m => { K.blob(c, r, m * 19, 2, 4, 6, FLESH, 3); K.shape(c, r, [[m * 15, 6], [m * 21, 7], [m * 24, 16], [m * 19, 22], [m * 15, 14]], HAIR, 2.6); });
      // le reflet du crâne
      K.line(c, r, [[-9, -26], [-2, -30], [6, -29]], 3, CREAM, 1);
      K.line(c, r, [[-12, -18], [-10, -23]], 2.2, CREAM, 1);
      // sourcils hauts, yeux fermés de bienheureux
      [-1, 1].forEach(m => { K.line(c, r, [[m * 12, -8], [m * 7, -11], [m * 3, -9]], 2.2, INK, 0.9); K.line(c, r, [[m * 11, -2], [m * 7, 1], [m * 3, -2]], 2.5, INK, 1); });
      // la barbe grise, courte, qui prend les joues et le menton ; la moustache ; la bouche qui sourit dedans
      K.shape(c, r, [[-17, 6], [-12, 14], [-6, 16], [0, 15], [6, 16], [12, 14], [17, 6], [16, 18], [10, 28], [0, 33], [-10, 28], [-16, 18]], HAIR, 3.2);
      K.shape(c, r, [[-9, 12], [-3, 9], [0, 11], [3, 9], [9, 12], [4, 14], [0, 13], [-4, 14]], HAIR2, 2.2);
      K.line(c, r, [[-4, 18], [0, 20], [4, 18]], 2.2, INK, 1);
      K.line(c, r, [[0, -3], [-2, 6], [1, 7]], 2, INK, 0.8);
    });
    CASES.christ = (c, r) => { haloRing(c, r, 0, -44, 22, 7, 5); K.line(c, r, [[14, -26], [20, -40]], 3, INK, 1); christHead(c, r, 0, -6, 1.15, 0.55, 0); star4(c, r, -44, -26, 0.8); star4(c, r, 46, 44, 0.6); };
    mk('case_christ', 128, 128, x => U.at(x, 64, 66, 0.98, () => CASES.christ(x, K.rnd(11))));
    // La carte. Retours de Loïc : 9 décembre « le mettre sur un lit avec des petits singes qui tournent et dansent autour de lui » ;
    // 10 décembre « il faut qu'il soit debout sur le lit avec les singes autour de lui ». Le lit vu du pied, l'édredon rouge étoilé ;
    // lui debout dessus, pieds nus, robe blanche, les deux bras levés en V, l'auréole tenue par un fil de fer. Les singes sont des
    // images à part (singe_danse_a, singe_danse_b) que le jeu fait danser en rond autour de ses jambes, sur le lit.
    const BED = '#c58f3e', ROBE = '#f7f2e6';
    const christCard = (c, r) => {
      K.shape(c, r, [[-92, -152], [92, -152], [92, 152], [-92, 152]], CREAM, 6);
      K.shape(c, r, [[-78, -138], [78, -138], [78, 108], [-78, 108]], BLUE, 4);
      [[-64, -80, 0.7], [-66, -44, 0.5], [68, -38, 0.5], [-30, -122, 0.5]].forEach(q => star4(c, r, q[0], q[1], q[2]));
      // une petite planète à anneau, à droite, entre son bras et le bord (rien ne la touche)
      K.blob(c, r, 62, -66, 7, 7, RED, 3); K.line(c, r, [[50, -62], [74, -69]], 2.5, CREAM, 1);
      // la tête de lit, derrière lui : une planche de bois entre deux montants à boules
      K.shape(c, r, [[-58, 6], [58, 6], [58, 40], [-58, 40]], BED, 5);
      K.line(c, r, [[-50, 16], [50, 16]], 2, INK, 0.35);
      [-1, 1].forEach(m => { K.shape(c, r, [[m * 56, -4], [m * 66, -4], [m * 66, 46], [m * 56, 46]], BED, 4); K.blob(c, r, m * 61, -9, 6, 6, YELLOW, 3); });
      // le matelas sous l'édredon : le dessus en perspective, puis l'édredon qui retombe devant en vagues
      K.shape(c, r, [[-58, 36], [58, 36], [70, 58], [-70, 58]], RED, 5);
      K.blob(c, r, -40, 40, 15, 5, CREAM, 3.5);
      K.shape(c, r, [[-70, 56], [70, 56], [70, 88], [52, 96], [34, 90], [16, 97], [0, 91], [-16, 97], [-34, 90], [-52, 96], [-70, 88]], RED, 5);
      [[-48, 72, 0.5], [-18, 78, 0.45], [22, 70, 0.5], [50, 80, 0.45], [36, 46, 0.35]].forEach(q => star4(c, r, q[0], q[1], q[2], YELLOW));
      // les pieds du lit
      [-1, 1].forEach(m => K.shape(c, r, [[m * 56, 94], [m * 64, 94], [m * 64, 104], [m * 56, 104]], BED, 3.5));
      // lui, debout au milieu du lit. D'abord les deux pieds nus qui s'enfoncent dans l'édredon
      [-1, 1].forEach(m => K.blob(c, r, m * 10, 50, 8, 4.5, FLESH, 3));
      K.line(c, r, [[-24, 53], [-12, 56], [0, 54], [12, 56], [24, 53]], 2, INK, 0.5);
      // la robe blanche, longue, qui s'évase jusqu'aux pieds
      K.shape(c, r, [[-16, -62], [16, -62], [22, -40], [28, 10], [32, 46], [18, 49], [0, 46], [-18, 49], [-32, 46], [-28, 10], [-22, -40]], ROBE, 5);
      K.line(c, r, [[-6, -20], [-10, 40]], 2, INK, 0.35); K.line(c, r, [[8, -10], [12, 40]], 2, INK, 0.35);
      // une ceinture de corde
      K.line(c, r, [[-24, -18], [0, -14], [24, -18]], 3, YELLOW, 1); K.line(c, r, [[4, -15], [2, 4]], 2.5, YELLOW, 1);
      // la tête, cheveux raides derrière les épaules ; l'auréole au-dessus, tenue par un fil de fer planté derrière lui
      K.line(c, r, [[22, -78], [26, -104], [20, -126]], 2.5, INK, 1);
      christHead(c, r, 0, -86, 1.0, 0.75, 0);
      haloRing(c, r, 0, -130, 22, 6, 4);
      // 10 décembre, Loïc : « il faut aussi que le Christ cosmique joue de la flûte de Pan ». Deux bras pliés dans les larges manches
      // (deux, pas un de plus), les deux mains qui tiennent la flûte à la bouche, posée devant la barbe ; trois notes s'envolent.
      [-1, 1].forEach(m => K.shape(c, r, [[m * 14, -60], [m * 27, -58], [m * 40, -40], [m * 38, -28], [m * 28, -30], [m * 24, -48], [m * 18, -52]], ROBE, 4.5));
      const PAN = '#d9a441';
      const tubes = [12, 15, 18, 21, 24, 27, 30];
      tubes.forEach((len, i) => { const x = -21 + i * 6; K.shape(c, r, [[x, -72], [x + 6, -72], [x + 6, -72 + len], [x, -72 + len]], PAN, 2.4); K.blob(c, r, x + 3, -72, 1.6, 1.1, INK, 0); });
      K.line(c, r, [[-22, -63], [22, -63]], 3, RED, 1);
      [-1, 1].forEach(m => { K.blob(c, r, m * 25, -55, 7, 7.5, FLESH, 3.5); K.line(c, r, [[m * 21, -62], [m * 19, -55]], 2, INK, 0.8); });
      const note = (x, y, k) => { K.blob(c, r, x, y, 4.2 * k, 3.2 * k, INK, 0); K.line(c, r, [[x + 3.6 * k, y], [x + 3.6 * k, y - 15 * k], [x + 10 * k, y - 11 * k]], 2.4, INK, 1); };
      note(42, -90, 1); note(54, -108, 0.85); note(63, -124, 0.7);
      // le bas de la carte : trois étoiles, comme une note qu'il se serait donnée
      [-26, 0, 26].forEach(x => star4(c, r, x, 130, 0.9));
    };
    mk('carte_christ', 400, 640, x => U.at(x, 200, 320, 2.0, () => christCard(x, K.rnd(23))));
    // Un petit singe qui danse (deux images : bras en l'air, puis une jambe levée). Brun, masque crème, longue queue en crosse.
    const MONK = '#8a5a36', MFACE = '#e8c9a0';
    const monkey = (c, r, pose) => {
      // la queue
      K.line(c, r, pose ? [[10, 22], [30, 18], [38, 2], [32, -8], [26, -2]] : [[-10, 22], [-30, 20], [-38, 4], [-32, -6], [-26, 0]], 5, MONK, 1);
      // les jambes
      if (pose) { K.line(c, r, [[-6, 24], [-10, 44]], 8, MONK, 1); K.line(c, r, [[6, 24], [20, 30], [24, 20]], 8, MONK, 1); }
      else { K.line(c, r, [[-6, 24], [-14, 44]], 8, MONK, 1); K.line(c, r, [[6, 24], [14, 44]], 8, MONK, 1); }
      // le corps
      K.blob(c, r, 0, 12, 14, 17, MONK, 4);
      K.blob(c, r, 0, 15, 8, 10, MFACE, 0);
      // les bras
      if (pose) { K.line(c, r, [[-10, 2], [-26, -12], [-30, -30]], 7, MONK, 1); K.line(c, r, [[10, 2], [26, 10], [36, 4]], 7, MONK, 1); }
      else { K.line(c, r, [[-10, 2], [-24, -14], [-22, -34]], 7, MONK, 1); K.line(c, r, [[10, 2], [24, -14], [22, -34]], 7, MONK, 1); }
      // la tête : oreilles rondes, masque crème, deux yeux, un sourire
      [-1, 1].forEach(m => { K.blob(c, r, m * 17, -22, 7, 7, MONK, 3); K.blob(c, r, m * 17, -22, 3.5, 3.5, MFACE, 0); });
      K.blob(c, r, 0, -22, 16, 15, MONK, 4);
      K.blob(c, r, 0, -18, 11, 10, MFACE, 0);
      [-1, 1].forEach(m => K.blob(c, r, m * 5, -22, 2.4, 2.8, INK, 0));
      K.line(c, r, [[-5, -14], [0, -11], [5, -14]], 2.2, INK, 1);
    };
    mk('singe_danse_a', 128, 128, x => U.at(x, 64, 62, 1.15, () => monkey(x, K.rnd(5), 0)));
    mk('singe_danse_b', 128, 128, x => U.at(x, 64, 62, 1.15, () => monkey(x, K.rnd(6), 1)));
    // Le Trésor (« La Carte au trésor », fil grande carte, 9 décembre au soir) : un parchemin roulé et une croix rouge dessus
    CASES.tresor = (c, r) => {
      K.shape(c, r, [[-40, -30], [40, -36], [44, 30], [-36, 36]], CREAM, 6);
      K.blob(c, r, -40, -30, 7, 9, CREAM, 4); K.blob(c, r, 44, 30, 7, 9, CREAM, 4);
      K.line(c, r, [[-26, 18], [-12, 6], [2, 12], [14, -2]], 3, INK, 0.5);
      K.line(c, r, [[8, -20], [32, 6]], 9, RED, 1); K.line(c, r, [[32, -20], [8, 6]], 9, RED, 1);
    };
    mk('case_tresor', 128, 128, x => U.at(x, 64, 64, 1.05, () => CASES.tresor(x, K.rnd(13))));
    // La Clé (« La prison de Guantanamen », 24 décembre) : une grosse clé d'or, et au bout de sa ficelle une étiquette rayée comme le pyjama
    CASES.cle = (c, r) => {
      K.line(c, r, [[-22, -10], [-34, 10], [-30, 22]], 3.5, INK, 0.5);
      K.shape(c, r, [[-46, 20], [-16, 22], [-18, 50], [-47, 47]], CREAM, 5);
      [30, 39].forEach(y => K.line(c, r, [[-43, y], [-21, y + 1]], 4.5, INK, 0.3));
      K.grp(c, 0, 0, 0.72, 0, 0, 1, 1, () => {
        K.shape(c, r, [[-8, -7], [50, -7], [50, 7], [-8, 7]], YELLOW, 5.5);
        K.shape(c, r, [[24, 5], [33, 5], [33, 22], [24, 22]], YELLOW, 5); K.shape(c, r, [[40, 5], [50, 5], [50, 27], [40, 27]], YELLOW, 5);
        K.blob(c, r, -28, 0, 25, 25, YELLOW, 6); K.blob(c, r, -28, 0, 10, 10, CREAM, 5);
      });
    };
    mk('case_cle', 128, 128, x => U.at(x, 64, 64, 1.05, () => CASES.cle(x, K.rnd(17))));
    // La cage du prisonnier en combat (« La prison de Guantanamen » ; Loïc, 24 décembre : « ça serait bien qu'en combat, on voit que la personne
    // soit emprisonnée »). Quatre morceaux, que CombatScreen.Prison.cs assemble autour de sa carte : le bâti (572 x 956 : la carte 512 x 800 posée
    // en 30, 130), un barreau (posé quatre ou cinq fois, là où il ne cache pas les yeux du héros, et qui peut trembler tout seul), le cadenas
    // et la pancarte rouge. Le mot « EN PRISON » est écrit par le jeu, jamais dans l'image (il se traduit).
    const IRON = '#a9b2b9', IRON2 = '#dfe5e9', RIVET = '#5a616a';
    const beam = (x, r, a, b, w) => { K.line(x, r, [a, b], w + 11, INK, 0.7); K.line(x, r, [a, b], w, IRON, 0.7);
      const h = Math.abs(a[1] - b[1]) < Math.abs(a[0] - b[0]), o = w * 0.24, e = 16; K.line(x, r, h ? [[a[0] + e, a[1] - o], [b[0] - e, b[1] - o]] : [[a[0] - o, a[1] + e], [b[0] - o, b[1] - e]], w * 0.16, IRON2, 0.5); };
    mk('prison_cage', 572, 956, x => {
      const r = K.rnd(29), X = v => v + 30, Y = v => v + 130;
      // le rouleau d'auréoles en guise de barbelés, comme sur le grillage de Guantanamen ; il passe derrière la traverse du haut
      for (let i = 0; i < 13; i++) { const cx = X(4 + i * 42), pts = K.ellipsePts(cx, Y(-44), 31, 33, 20).concat([[cx + 31, Y(-44)]]);
        K.line(x, r, pts, 12, INK, 0.8); K.line(x, r, pts, 5.5, YELLOW, 0.8); }
      for (let i = 0; i < 12; i++) { const cx = X(25 + i * 42), cy = Y(i % 2 ? -66 : -60); K.line(x, r, [[cx - 9, cy - 10], [cx + 9, cy + 10]], 4.5, INK, 0.3); K.line(x, r, [[cx + 9, cy - 10], [cx - 9, cy + 10]], 4.5, INK, 0.3); }
      // les montants, le socle, la traverse au-dessus du nom, puis la traverse du haut
      beam(x, r, [X(-6), Y(-6)], [X(-6), Y(812)], 21); beam(x, r, [X(518), Y(-6)], [X(518), Y(812)], 21);
      beam(x, r, [X(-6), Y(676)], [X(518), Y(674)], 17); beam(x, r, [X(-14), Y(812)], [X(526), Y(812)], 19); beam(x, r, [X(-14), Y(-8)], [X(526), Y(-8)], 21);
      [[-6, -8], [518, -8], [-6, 675], [518, 675], [-6, 812], [518, 812], [170, -8], [342, -8], [130, 675], [382, 675]].forEach(q => K.blob(x, r, X(q[0]), Y(q[1]), 6.5, 6.5, RIVET, 3.2));
    });
    mk('prison_barre', 44, 712, x => { const r = K.rnd(31);
      K.line(x, r, [[22, 12], [23, 700]], 28, INK, 0.7); K.line(x, r, [[22, 12], [23, 700]], 17, IRON, 0.7); K.line(x, r, [[18, 34], [19, 680]], 3.6, IRON2, 0.5); });
    // une chaîne passée autour des barreaux du milieu, et le gros cadenas qui la ferme : il reste au-dessus du nom
    mk('prison_cadenas', 300, 190, x => { const r = K.rnd(37);
      for (let i = 0; i < 11; i++) { const u = i / 10, cx = 16 + 268 * u, cy = 26 + 34 * Math.sin(Math.PI * u), flat = i % 2; const pts = K.ellipsePts(cx, cy, flat ? 15 : 17, flat ? 5 : 10, 16).concat([[cx + (flat ? 15 : 17), cy]]);
        K.line(x, r, pts, 13, INK, 0.4); K.line(x, r, pts, 5.5, IRON, 0.4); }
      [[21, INK], [10, IRON]].forEach(([w, c]) => K.line(x, r, [[122, 116], [122, 72], [134, 54], [166, 54], [178, 72], [178, 116]], w, c, 0.5));
      K.shape(x, r, [[100, 104], [200, 102], [203, 178], [98, 180]], YELLOW, 8); K.line(x, r, [[111, 116], [189, 114]], 4, '#f6d98a', 0.5);
      K.blob(x, r, 150, 132, 9.5, 10.5, INK, 0); K.line(x, r, [[150, 136], [150, 160]], 9, INK, 0.3); });
    mk('prison_pancarte', 480, 132, x => { const r = K.rnd(41);
      K.shape(x, r, [[14, 20], [466, 14], [468, 114], [12, 118]], RED, 10); K.shape(x, r, [[29, 34], [451, 28], [453, 100], [27, 104]], null, 0);
      x.save(); x.strokeStyle = CREAM; x.lineWidth = 4; x.beginPath(); [[30, 35], [450, 29], [452, 99], [28, 103]].forEach((q, i) => i ? x.lineTo(q[0], q[1]) : x.moveTo(q[0], q[1])); x.closePath(); x.stroke(); x.restore();
      [[44, 68], [436, 64]].forEach(q => K.blob(x, r, q[0], q[1], 8, 8, IRON, 4)); });
    // la petite grille posée sur l'écusson du prisonnier, dans la colonne des joueurs (44 x 44 à l'écran)
    mk('prison_grille', 96, 96, x => { const r = K.rnd(43);
      [22, 48, 74].forEach(bx => K.line(x, r, [[bx, 10], [bx, 86]], 15, INK, 0.6)); [14, 82].forEach(y => K.line(x, r, [[9, y], [87, y]], 16, INK, 0.6));
      [22, 48, 74].forEach(bx => K.line(x, r, [[bx, 12], [bx, 84]], 7, IRON2, 0.4)); [14, 82].forEach(y => K.line(x, r, [[10, y], [86, y]], 7.5, IRON2, 0.4)); });
    // ---------- le Conclave (Chef de l'étage, demande de Loïc du 13 décembre au soir) : une petite chapelle fermée à clé, sa cheminée
    // crache la fumée blanche (on revote pour le Chef). Murs crème, toit rouge, porte en ogive avec sa serrure, trois bouffées blanches.
    CASES.conclave = (c, r) => {
      // les murs, hauts et étroits, et le toit pointu
      K.shape(c, r, [[-28, 2], [28, 2], [28, 46], [-28, 46]], CREAM, 6);
      K.shape(c, r, [[-38, 6], [0, -24], [38, 6]], RED, 6);
      // le clocheton sur le faîte : sa cloche jaune, sa flèche
      K.shape(c, r, [[-9, -20], [9, -20], [9, -38], [-9, -38]], CREAM, 4);
      K.blob(c, r, 0, -29, 4, 5, YELLOW, 2);
      K.shape(c, r, [[-13, -36], [0, -54], [13, -36]], RED, 4);
      // la cheminée sur le pan droit, devant le toit, et la fumée blanche qui monte en grossissant
      K.shape(c, r, [[20, -10], [29, -10], [29, 4], [20, 4]], GREY, 4);
      K.blob(c, r, 27, -19, 6, 5, CREAM, 3); K.blob(c, r, 35, -30, 8, 7, CREAM, 3); K.blob(c, r, 44, -43, 10, 8, CREAM, 3);
      // la porte en ogive, fermée, sa serrure
      K.shape(c, r, [[-11, 46], [-11, 26], [-7, 17], [0, 12], [7, 17], [11, 26], [11, 46]], '#3a2b2c', 5);
      K.blob(c, r, 5, 34, 2.6, 2.6, YELLOW, 0);
    };
    mk('case_conclave', 128, 128, x => U.at(x, 64, 66, 1.05, () => CASES.conclave(x, K.rnd(17))));
    // ---------- la soucoupe de « L'Enlèvement » (Resources/Ovni/soucoupe.png) : fer-blanc, hublots jaunes, la trappe vert acide dessous ----------
    const TIN = '#b9c2c4', TIN2 = '#8b979b', ALIEN = '#a6d13c', GLASS = '#d7e7e4';
    const saucer = (c, r) => {
      K.line(c, r, [[0, -86], [0, -110]], 5, INK, 1); K.blob(c, r, 0, -114, 8, 8, RED, 4);
      K.shape(c, r, [[-74, -22], [-66, -54], [-40, -78], [0, -88], [40, -78], [66, -54], [74, -22]], GLASS, 6);
      K.line(c, r, [[-44, -60], [-28, -72]], 4, CREAM, 1);
      K.shape(c, r, [[-112, 28], [112, 28], [84, 58], [-84, 58]], TIN2, 6);
      K.blob(c, r, 0, 58, 44, 9, ALIEN, 4);
      K.shape(c, r, [[-236, 4], [-150, -30], [150, -30], [236, 4], [150, 34], [-150, 34]], TIN, 6);
      K.line(c, r, [[-196, -8], [196, -8]], 3, INK, 0.25);
      [-152, -76, 0, 76, 152].forEach((x, i) => K.blob(c, r, x, 6, 13, 13, i % 2 ? ALIEN : YELLOW, 4));
    };
    mk('ovni_soucoupe', 512, 256, x => U.at(x, 256, 150, 1.0, () => saucer(x, K.rnd(31))));
    // ---------- la déchirure (un héros a donné son bras : un bout de sa carte est arraché à l'épaule, il revient à la Repousse) ----------
    // Posée sur le bord droit de la carte : le trou sombre, une frange de papier déchiré, le trait d'encre.
    const tearPts = [[62, -46], [30, -52], [14, -36], [-2, -42], [-14, -22], [-32, -18], [-22, 0], [-36, 14], [-16, 22], [-8, 42], [10, 34], [24, 50], [62, 46]];
    const tear = (c, r) => { K.shape(c, r, tearPts, CREAM, 5); K.shape(c, r, tearPts.map(([x, y]) => [62 + (x - 62) * 0.8, y * 0.8]), '#2a2630', 3); };
    mk('carte_dechirure', 256, 256, x => U.at(x, 124, 128, 2.0, () => tear(x, K.rnd(5))));
    // ---------- le sceau de l'ange désigné (Resources/Ui/designe_sceau) : une tache d'encre violette hérissée, la tête du hibou dedans ----------
    mk('designe_sceau', 256, 256, x => {
      const r = K.rnd(23), pts = []; for (let i = 0; i < 28; i++) { const a = i / 28 * Math.PI * 2, d = i % 2 ? 88 : 112 + 9 * r(); pts.push([128 + Math.cos(a) * d, 128 + Math.sin(a) * d]); }
      K.shape(x, r, pts, '#5a3f96', 7);
      K.line(x, r, K.ellipsePts(128, 128, 78, 78, 24).concat([[206, 128]]), 4, '#c9b8ea', 0.4);
      U.at(x, 128, 124, 1.55, () => owlSeal(x, K.rnd(29)));
    });
    // ---------- les fonds de pastille (184 x 92 : posés à 92 x 46 à l'écran) ----------
    const pill = (x, fill, edge, seed) => {
      const r = K.rnd(seed);
      K.shape(x, r, [[18, 8], [166, 8], [178, 22], [178, 70], [166, 84], [18, 84], [6, 70], [6, 22]], fill, 7);
      // un liseré de couleur juste sous le trait d'encre : rouge = malus, bleu = bonus, lisible même sans regarder le picto
      K.line(x, r, [[20, 77], [164, 77]], 6, edge, 1);
    };
    mk('etat_fond_malus', 184, 92, x => pill(x, PALE_RED, RED, 311));
    mk('etat_fond_bonus', 184, 92, x => pill(x, PALE_GREEN, GREEN, 313));
    if (sheet) {
      // ---------- planche : les pastilles à leur taille d'écran, sur le papier du jeu ----------
      const W = 1500, H = 430;
      mk('planche_etats', W, H, x => {
        x.fillStyle = '#e9e2cf'; x.fillRect(0, 0, W, H);
        const draw = (name, n, label, malus, cx, cy, k) => {
          const w = 92 * k, h = 46 * k;
          x.save(); x.translate(cx - w / 2, cy - h / 2); x.scale(w / 184, h / 92); pill(x, malus ? PALE_RED : PALE_GREEN, malus ? RED : GREEN, malus ? 311 : 313); x.restore();
          glyph(x, name, cx - 20 * k, cy - 1 * k, 0.36 * k, 7);
          x.save(); x.font = 'bold ' + (27 * k) + 'px Georgia, serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.lineWidth = 5 * k; x.strokeStyle = '#f1e7cf'; x.strokeText(String(n), cx + 22 * k, cy); x.fillStyle = INK; x.fillText(String(n), cx + 22 * k, cy); x.restore();
          x.save(); x.font = 'bold ' + (13 * k) + 'px Georgia, serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = malus ? '#a8321f' : '#356a3d'; x.fillText(label.toUpperCase(), cx, cy + 36 * k); x.restore();
        };
        const all = [['entaille', 3, 'Entaille', 1], ['brulure', 4, 'Brûlure', 1], ['aveu', 2, 'Aveu', 1], ['gage', 8, 'Gage', 1], ['affaibli', 2, 'Affaibli', 1], ['sonne', 1, 'Sonné', 1], ['expose', 2, 'Tenu', 1], ['sape', 2, 'Sapé', 1], ['relais', 1, 'Relais', 1], ['enferme', 2, 'Enfermé', 1], ['scelle', 1, 'Porte', 1], ['isole', 1, 'Isolé', 1]];
        const good = [['force', 3, 'Force', 0], ['provocation', 1, 'Provocation', 0], ['epines', 2, 'Piquants', 0], ['main_tenue', 1, 'Main tenue', 0], ['bis', 1, 'Bis', 0], ['ombre', 1, 'En Ombre', 0], ['maitrise', 1, 'Maîtrise', 0]];
        good.forEach((a, i) => draw(a[0], a[1], a[2], a[3], 80 + i * 122, 360, 1));
        all.forEach((a, i) => draw(a[0], a[1], a[2], a[3], 80 + i * 122, 70, 1));
        all.forEach((a, i) => draw(a[0], a[1], a[2], a[3], 110 + i * 122, 260, 2 * 0.62 + (i < 0 ? 0 : 0)));
      });
    }
    return res;
  }, process.argv[3] === 'planche').catch(e => { console.log('ERR', e.message); return {}; });
  for (const k of Object.keys(files)) fs.writeFileSync(path.join(out, k + '.png'), Buffer.from(files[k].split(',')[1], 'base64'));
  console.log(Object.keys(files).length + ' images');
  await b.close();
})();
