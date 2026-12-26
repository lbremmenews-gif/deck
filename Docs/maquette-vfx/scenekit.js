// La boîte à outils des lieux des événements (scenes.js) : supports du texte, enseigne, bande des cartes, étiquettes des réponses,
// et l'assemblage d'un lieu (décor + pièces + description JSON + maquette). Même trait que les cartes (inkKit de cards.js, lieux.js).
(function () {
  const K = window.inkKit, L = window.lieux, P = window.peinture;
  if (window.__papier) P.setPapier(window.__papier);
  const INK = K.INK, CREAM = K.CREAM, RED = K.RED, GREEN = K.GREEN, BLUE = K.BLUE, YELLOW = K.YELLOW, FLESH = K.FLESH;
  const C = { INK, CREAM, RED, GREEN, BLUE, YELLOW, FLESH, PAPER: '#f1e7cf', NIGHT: '#1d1a23', NIGHT2: '#2c2a33', STONE: '#ded3b8', STONE2: '#b9ac8f',
    WOOD: '#7a5a3a', WOOD2: '#5b3f2a', DARK: '#0c0a10', BRASS: '#d9a531', SKY: '#e9dcc0', GREY: '#6f6559', SAGE: '#9fb097', ORANGE: '#e8842c', PURPLE: '#6a4b7a' };
  const SERIF = '"Serif", Georgia, serif', SERIFB = '"SerifB", Georgia, serif';
  const mk = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; if (draw) draw(c.getContext('2d')); return c; };
  const box = (x, r, x0, y0, x1, y1, fill, lw) => K.shape(x, r, [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], fill, lw);
  function text(x, s, cx, cy, size, color, o) {
    o = o || {}; x.save(); x.fillStyle = color || INK; x.textAlign = o.align || 'center'; x.textBaseline = 'middle';
    let z = size; const f = () => (o.italic ? 'italic ' : '') + z + 'px ' + (o.plain || o.italic ? SERIF : SERIFB);
    x.font = f(); try { x.letterSpacing = (o.spacing || 0) + 'px'; } catch (e) {}
    if (o.max) while (x.measureText(s).width > o.max && z > 8) { z--; x.font = f(); }
    if (o.rot) { x.translate(cx, cy); x.rotate(o.rot); x.fillText(s, 0, 0); } else x.fillText(s, cx, cy);
    x.restore();
  }
  // rend la hauteur prise ; o.align 'left' : x0 est le bord gauche
  function wrap(x, s, x0, y0, w, size, lh, color, o) {
    o = o || {}; x.save(); x.font = (o.italic ? 'italic ' : '') + size + 'px ' + (o.bold ? SERIFB : SERIF); x.fillStyle = color || INK; x.textBaseline = 'top';
    x.textAlign = o.align || 'center';
    const lines = []; let cur = '';
    (s || '').split(' ').forEach(wd => { const t = cur ? cur + ' ' + wd : wd; if (x.measureText(t).width > w && cur) { lines.push(cur); cur = wd; } else cur = t; }); if (cur) lines.push(cur);
    lines.forEach((l, i) => x.fillText(l, o.align === 'left' ? x0 : x0 + w / 2, y0 + i * lh));
    x.restore(); return lines.length * lh;
  }
  const shadow = (x, a, fn) => { x.save(); x.globalAlpha = a; fn(); x.restore(); };
  // l'ombre douce d'une feuille posée dans le lieu (floue, décalée vers le bas à droite)
  const drop = (x, x0, y0, x1, y1, a, flou) => { x.save(); x.globalAlpha = a === undefined ? 0.5 : a; x.filter = 'blur(' + (flou || 14) + 'px)'; x.fillStyle = '#0e0a18'; x.fillRect(x0 + 8, y0 + 14, x1 - x0, y1 - y0); x.restore(); };
  // le papier d'un support : plus clair au centre, un peu bruni vers les bords
  const paperFill = (x, x0, y0, x1, y1, base) => { const g = x.createRadialGradient((x0 + x1) / 2, (y0 + y1) / 2, 80, (x0 + x1) / 2, (y0 + y1) / 2, Math.max(x1 - x0, y1 - y0) * 0.75); g.addColorStop(0, base || '#f5ecd6'); g.addColorStop(1, P.mix(base || '#f5ecd6', '#b89c6a', 0.3)); return g; };
  function glow(x, cx, cy, rad, a, col) {
    x.save(); const g = x.createRadialGradient(cx, cy, 2, cx, cy, rad); g.addColorStop(0, 'rgba(' + (col || '255,230,150') + ',' + a + ')'); g.addColorStop(1, 'rgba(' + (col || '255,230,150') + ',0)');
    x.fillStyle = g; x.fillRect(cx - rad, cy - rad, rad * 2, rad * 2); x.restore();
  }
  function vignette(x, a, cx, cy, r0, r1, col) {
    x.save(); const g = x.createRadialGradient(cx, cy, r0, cx, cy, r1); g.addColorStop(0, 'rgba(' + (col || '29,26,35') + ',0)'); g.addColorStop(1, 'rgba(' + (col || '29,26,35') + ',' + a + ')');
    x.fillStyle = g; x.fillRect(0, 0, 1920, 1080); x.restore();
  }
  // un dégradé vertical (ciel)
  function sky(x, y0, y1, c0, c1) { const g = x.createLinearGradient(0, y0, 0, y1); g.addColorStop(0, c0); g.addColorStop(1, c1); x.fillStyle = g; x.fillRect(0, y0, 1920, y1 - y0); }

  // ---------- les supports du texte (mise en page « objets ») : une zone claire de x 900 à 1726, y 160 à 976 au moins
  const SUP = { x0: 884, y0: 150, x1: 1742, y1: 986 };
  // le bas du support, d'après les textes de l'événement (le même calcul que le jeu : EventHeader, RuleBox, BallotCount, la ligne du bas)
  function sheetBottom(ev) {
    if (!ev) return SUP.y1;
    const m = mk(1, 1).getContext('2d');
    let size = 26; if (wrap(m, ev.text, 0, 0, 780, 26, 26 * 1.3) > 5.4 * 26 * 1.3) size = 22;
    let y = 254 + Math.min(210, wrap(m, ev.text, 0, 0, 780, size, size * 1.3));
    if (ev.rules) y += 14 + 14 + 26 + 4 + Math.min(150, wrap(m, ev.rules, 0, 0, 740, 18, 23)) + 12;
    return Math.max(600, Math.min(SUP.y1, Math.min(y + 130, 900) + 70));
  }
  function support(x, r, kind, o) {
    o = o || {}; const { x0, y0 } = SUP, x1 = SUP.x1, y1 = o.y1 || SUP.y1;
    drop(x, x0, y0, x1, y1, o.ombre === undefined ? 0.55 : o.ombre, 18);
    if (kind === 'pierre') {
      box(x, r, x0, y0, x1, y1, paperFill(x, x0, y0, x1, y1, o.fill || '#e9dfc7'), 7);
      box(x, r, x0 + 18, y0 + 18, x1 - 18, y1 - 18, null, 2.5);
      [[x0 + 18, y0 + 18], [x1 - 18, y0 + 18], [x1 - 18, y1 - 18], [x0 + 18, y1 - 18]].forEach(q => K.blob(x, r, q[0], q[1], 9, 9, o.stud || C.STONE2, 3));
      for (let i = 0; i < 7; i++) { const yy = y0 + 60 + r() * (y1 - y0 - 120), xx = r() < 0.5 ? x0 + 30 + r() * 20 : x1 - 50 - r() * 20; K.line(x, r, [[xx, yy], [xx + 8 + r() * 10, yy + 6 + r() * 10]], 1.6, C.STONE2, 0.5); }
    } else if (kind === 'parchemin') {
      // le rouleau du haut reste au-dessus du titre (le jeu l'écrit de y 157 à 227 : retour du PC, Arc et Champ)
      box(x, r, x0 + 10, y0 - 6, x1 - 10, y1 - 26, paperFill(x, x0, y0, x1, y1, o.fill || C.PAPER), 5);
      [y0 - 12, y1 - 18].forEach((yy, i) => { K.shape(x, r, [[x0 - 14, yy - 22], [x1 + 14, yy - 22], [x1 + 14, yy + 22], [x0 - 14, yy + 22]], '#e2d3ae', 5);
        K.blob(x, r, x0 - 14, yy, 12, 22, '#cdbb92', 4); K.blob(x, r, x1 + 14, yy, 12, 22, '#cdbb92', 4); K.line(x, r, [[x0, yy + (i ? -8 : 8)], [x1, yy + (i ? -8 : 8)]], 1.6, C.STONE2, 0.5); });
    } else if (kind === 'panneau') {
      box(x, r, x0 - 14, y0 - 14, x1 + 14, y1 + 14, o.wood || C.WOOD, 7);
      for (let i = 0; i < 6; i++) K.line(x, r, [[x0 - 6, y0 + 20 + i * 150], [x0 + 6, y0 + 40 + i * 150]], 2, C.WOOD2, 0.4);
      box(x, r, x0 + 6, y0 + 6, x1 - 6, y1 - 6, paperFill(x, x0, y0, x1, y1, o.fill || C.PAPER), 4);
      [[x0 - 2, y0 - 2], [x1 + 2, y0 - 2], [x1 + 2, y1 + 2], [x0 - 2, y1 + 2]].forEach(q => K.blob(x, r, q[0], q[1], 6, 6, '#9a8f80', 2.5));
    } else if (kind === 'fiche') {
      box(x, r, x0, y0, x1, y1, paperFill(x, x0, y0, x1, y1, o.fill || '#f3ead4'), 6);
      shadow(x, 0.18, () => { for (let yy = y0 + 70; yy < y1 - 20; yy += 34) { x.fillStyle = BLUE; x.fillRect(x0 + 20, yy, x1 - x0 - 40, 1.5); } x.fillStyle = RED; x.fillRect(x0 + 50, y0 + 10, 2, y1 - y0 - 20); });
    } else {   // feuille scotchée
      K.shape(x, r, [[x0, y0], [x1, y0 + 2], [x1 - 2, y1], [x0 + 2, y1 - 2]], paperFill(x, x0, y0, x1, y1, o.fill || C.PAPER), 6);
      [[x0, y0, -0.7], [x1, y0 + 2, 0.7], [x1 - 2, y1, -0.7], [x0 + 2, y1 - 2, 0.7]].forEach(t => { x.save(); x.translate(t[0], t[1]); x.rotate(t[2]); x.globalAlpha = 0.85; K.shape(x, r, [[-44, -15], [44, -15], [44, 15], [-44, 15]], '#d9cfae', 3); x.restore(); });
    }
  }
  // ---------- l'enseigne du haut (mise en page « heros ») : claire de x 510 à 1410, y 80 à 256
  function enseigne(x, r, kind, o) {
    o = o || {};
    const x0 = 500, y0 = 72, x1 = 1420, y1 = 336;   // le jeu écrit le titre à y 122, la phrase de y 162 à 290, les bulletins à y 308
    if (kind === 'feuille' || kind === 'fiche') {
      drop(x, x0, y0, x1, y1, 0.55, 16);
      K.shape(x, r, [[x0, y0], [x1, y0 + 2], [x1 - 2, y1 + 2], [x0 + 2, y1]], paperFill(x, x0, y0, x1, y1, o.fill || (kind === 'fiche' ? '#f3ead4' : C.PAPER)), 6);
      if (kind === 'fiche') shadow(x, 0.18, () => { for (let yy = y0 + 84; yy < y1 - 14; yy += 34) { x.fillStyle = BLUE; x.fillRect(x0 + 16, yy, x1 - x0 - 32, 1.5); } });
      [[x0, y0, -0.7], [x1, y0 + 2, 0.7], [x1 - 2, y1 + 2, -0.7], [x0 + 2, y1, 0.7]].forEach(t => { x.save(); x.translate(t[0], t[1]); x.rotate(t[2]); x.globalAlpha = 0.85; K.shape(x, r, [[-40, -14], [40, -14], [40, 14], [-40, 14]], '#d9cfae', 3); x.restore(); });
    } else if (kind === 'bois') {
      [[600, -10, 600, y0 + 4], [1320, -10, 1320, y0 + 4]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 4, INK, 0.3));
      drop(x, x0 - 12, y0 - 12, x1 + 12, y1 + 12, 0.55, 16);
      box(x, r, x0 - 12, y0 - 12, x1 + 12, y1 + 12, o.wood || C.WOOD, 6);
      box(x, r, x0 + 4, y0 + 4, x1 - 4, y1 - 4, paperFill(x, x0, y0, x1, y1, o.fill || C.PAPER), 4);
    } else if (kind === 'pierre') {
      drop(x, x0, y0, x1, y1, 0.55, 16);
      box(x, r, x0, y0, x1, y1, paperFill(x, x0, y0, x1, y1, o.fill || '#e9dfc7'), 6); box(x, r, x0 + 14, y0 + 14, x1 - 14, y1 - 14, null, 2);
    } else {   // parchemin pendu à deux ficelles
      [[620, -10, 640, y0 + 14], [1300, -10, 1280, y0 + 14]].forEach(l => K.line(x, r, [[l[0], l[1]], [l[2], l[3]]], 3, INK, 0.3));
      drop(x, x0, y0, x1, y1 + 10, 0.5, 16);
      // le rouleau du bas passe sous la ligne des bulletins (y 297 à 320 : retour du PC, Couronnement, Enlèvement, Trou)
      box(x, r, x0 + 6, y0 + 10, x1 - 6, y1 + 4, paperFill(x, x0, y0, x1, y1, o.fill || C.PAPER), 5);
      [y0 + 8, y1 + 10].forEach(yy => { K.shape(x, r, [[x0 - 10, yy - 13], [x1 + 10, yy - 13], [x1 + 10, yy + 13], [x0 - 10, yy + 13]], '#e2d3ae', 4); K.blob(x, r, x0 - 10, yy, 8, 13, '#cdbb92', 3); K.blob(x, r, x1 + 10, yy, 8, 13, '#cdbb92', 3); });
    }
  }
  // ---------- la bande où se tiennent les cartes (mise en page « heros ») : claire derrière les noms (y 736 à 770)
  function bande(x, r, kind, o) {
    o = o || {};
    P.ombre(x, 1035, 806, 640, 30, o.ombre === undefined ? 0.5 : o.ombre);
    if (kind === 'planches') {
      P.forme(x, r, [[470, 690], [1600, 690], [1600, 800], [470, 800]], o.fill || '#d9a868', P.mix(o.fill || '#d9a868', '#5b3f2a', 0.45), 6, [0, 764, 0, 806]);   // l'ombre seulement au bord de devant : la ligne des noms (y 751) reste claire
      // les joints des planches tombent entre les noms des cartes (x 625, 895, 1165, 1435), jamais dedans (retour du PC)
      [560, 760, 1030, 1300, 1530].forEach(jx => K.line(x, r, [[jx, 694], [jx + 6, 796]], 2.2, C.WOOD2, 0.5));
      K.line(x, r, [[474, 724], [1596, 722]], 2, C.WOOD2, 0.5);
      P.forme(x, r, [[470, 800], [1600, 800], [1592, 818], [478, 818]], '#5b3f2a', '#2c1c14', 5);
    } else if (kind === 'tapis') {
      P.forme(x, r, [[500, 690], [1570, 690], [1600, 800], [470, 800]], o.fill || '#b8402c', P.mix(o.fill || '#b8402c', '#30101c', 0.5), 6);
      K.shape(x, r, [[520, 702], [1552, 702], [1576, 788], [494, 788]], null, 2.5);
      P.forme(x, r, [[560, 728], [1520, 728], [1530, 774], [550, 774]], o.inner || '#f1dfb4', P.mix(o.inner || '#f1dfb4', '#a8844a', 0.35), 3, [0, 764, 0, 806]);
      for (let i = 0; i < 38; i++) { K.line(x, r, [[472 + i * 2.2, 800], [468 + i * 2.2, 814]], 1.6, C.INK, 0); K.line(x, r, [[1598 - i * 2.2, 800], [1602 - i * 2.2, 814]], 1.6, C.INK, 0); }
    } else if (kind === 'dalle') {
      P.forme(x, r, [[480, 690], [1590, 690], [1590, 800], [480, 800]], o.fill || '#e6dcc2', P.mix(o.fill || '#e6dcc2', '#6a5c50', 0.4), 6, [0, 764, 0, 806]);
      [760, 1030, 1300].forEach(jx => K.line(x, r, [[jx, 692], [jx + 4, 798]], 2.2, C.STONE2, 0.4));
      P.forme(x, r, [[480, 800], [1590, 800], [1582, 822], [488, 822]], '#8d8170', '#4c4652', 5);
    } else {   // herbe rase et un sentier clair
      P.forme(x, r, [[470, 700], [1600, 696], [1610, 800], [460, 804]], o.fill || '#ecdfb0', P.mix(o.fill || '#ecdfb0', '#8a7a4a', 0.4), 5, [0, 764, 0, 806]);
    }
  }

  // ---------- la fiche des PV : la colonne des PV des autres (x 0 à 490, y 66 à 270) s'écrit en encre sombre ; sur un décor de nuit ou chargé,
  // elle devenait illisible (retour du PC, 10 déc. : Archives, Enlèvement, Tour de Garde, Offrande, Reliquaire). Une feuille claire, scotchée.
  // La feuille sort de l'écran à gauche (x0 négatif) : elle n'a plus de bord gauche visible, et les fioles des autres
  // joueurs, collées au bord de l'écran (x 6 à 20), ne sont plus à cheval sur un trait. « vu » est l'ancien bord (12) :
  // l'ombre, le dégradé du papier et le ruban restent calés dessus, pour qu'un nouvel export ressemble aux 37 décors
  // du jeu, qui ont été retouchés à la main le 12 décembre (voir le README).
  const FICHE = { x0: -16, vu: 12, y0: 58, x1: 494, y1: 280 };
  // 24 décembre : les autres joueurs ont chacun leur étiquette de papier (CombatScreen.Others.cs), plus étroite que cette feuille : elle dépassait,
  // vide, entre les étiquettes et l'enseigne (revue 46). Elle ne se peint plus ; AVEC_FICHE la remet.
  const AVEC_FICHE = false;
  function fiche(x, r) {
    if (!AVEC_FICHE) return;
    const { x0, vu, y0, x1, y1 } = FICHE;
    drop(x, vu, y0, x1, y1, 0.5, 12);
    K.shape(x, r, [[x0, y0 + 2], [x1, y0], [x1 - 2, y1], [x0 + 2, y1 - 2]], paperFill(x, vu, y0, x1, y1, '#f1e8d2'), 5);
    [[vu + 40, y0 + 2, -0.6], [x1 - 40, y0, 0.6]].forEach(t => { x.save(); x.translate(t[0], t[1]); x.rotate(t[2]); x.globalAlpha = 0.85; K.shape(x, r, [[-34, -12], [34, -12], [34, 12], [-34, 12]], '#d9cfae', 3); x.restore(); });
  }

  // ---------- les choix (Loïc, 23 décembre : « on ne voit plus les décors depuis que tu as mis les choix en gros, je n'aime pas ça »)
  // Le lieu est en pleine lumière et rien ne le couvre : ses choses à choisir sont dans le décor, à gauche. Une colonne de papier se tient dans la
  // moitié vide, à mi-hauteur : le titre, le récit, une plaque par réponse, la règle, le vocal. Aucune image en double : la chose est dans le lieu.
  // Les mêmes mesures que le jeu (CombatScreen.Scenes.cs, SceneColumn) : changer les deux ensemble.
  const COL = { cx: 1250, w: 580, haut: 74, bas: 1010, titre: 76, recit: { 1: 56, 2: 92, 3: 120 }, plaque: 140, basse: 104, pas: 16, air: 24, vocal: 75, gage: 38,
    regle: { 0: 58, 1: 96, 2: 126, 3: 162, 4: 188 }, groupe: 344, tete: 86, hw: 128, hh: 200, hg: 12 };
  const TEINTES = { bleu: ['#28508f', '#1d3d73'], rouge: ['#c2412b', '#9c3122'], vert: ['#4f7f55', '#3a6342'], ocre: ['#e0ab35', '#c48c22'], nuit: ['#3a2f4a', '#292136'] };
  const ORDRE = ['bleu', 'rouge', 'vert', 'ocre'], ROMAINS = ['I', 'II', 'III', 'IV', 'V', 'VI'];
  const PM = 16, PZ = 1.5;   // la marge de l'ombre autour d'un papier, et la finesse du dessin
  // un papier de la colonne : bord d'encre, filet dedans, ombre douce. teinte : une plaque de réponse, avec son bandeau de couleur et son soleil
  function papier(w, h, teinte, graine) {
    const nuit = teinte === 'nuit', col = TEINTES[teinte];
    const c = mk((w + 2 * PM) * PZ, (h + 2 * PM) * PZ, x => {
      const r = K.rnd(6300 + graine); x.scale(PZ, PZ); x.translate(PM, PM);
      K.shape(x, r, [[2, 3], [w - 3, 2], [w - 2, h - 3], [3, h - 2]], nuit ? '#241d30' : paperFill(x, 0, 0, w, h, '#f6edd8'), 5);
      if (col) {
        const b = 112, cx = 8 + b / 2, cy = h / 2;
        x.save(); x.beginPath(); x.rect(9, 9, b, h - 18); x.clip(); x.fillStyle = col[0]; x.fillRect(0, 0, b + 20, h);
        x.fillStyle = col[1]; for (let i = 0; i < 14; i++) { const a = i / 14 * Math.PI * 2 + 0.1, e = a + Math.PI / 14; x.beginPath(); x.moveTo(cx, cy); x.lineTo(cx + Math.cos(a) * 160, cy + Math.sin(a) * 160); x.lineTo(cx + Math.cos(e) * 160, cy + Math.sin(e) * 160); x.fill(); }
        const S = [], D = [], R = 33; for (let i = 0; i < 32; i++) { const a = i / 32 * Math.PI * 2, q = i % 2 ? R + 2 : R + (i % 4 ? 8 : 12); S.push([cx + Math.cos(a) * q, cy + Math.sin(a) * q]); } for (let i = 0; i < 28; i++) { const a = i / 28 * Math.PI * 2; D.push([cx + Math.cos(a) * (R - 2), cy + Math.sin(a) * (R - 2)]); }
        K.shape(x, r, S, nuit ? '#8d7bb0' : teinte === 'ocre' ? '#c2412b' : '#e0ab35', 2.2); K.shape(x, r, D, nuit ? '#cfc3e2' : '#f6edd8', 2.2); x.restore();
        K.shape(x, r, [[9, 9], [9 + b, 10], [8 + b, h - 9], [10, h - 10]], null, 3.5);
        K.shape(x, r, [[b + 18, 11], [w - 11, 10], [w - 10, h - 11], [b + 18, h - 10]], null, 1.6);
      } else K.shape(x, r, [[10, 10], [w - 11, 10], [w - 10, h - 11], [11, h - 10]], null, 1.6);
      P.matiere(x, { atop: 1, seed: 31 + graine, pigment: 0.25, grain: 0.5 });
    });
    return mk(c.width, c.height, x => { x.save(); x.scale(PZ, PZ); x.translate(PM, PM); x.globalAlpha = 0.5; x.filter = 'blur(' + 7 * PZ + 'px)'; x.fillStyle = '#07040c'; x.fillRect(5, 8, w - 8, h - 6); x.restore(); x.drawImage(c, 0, 0); });
  }

  // Le rang des héros (Loïc, 24 décembre : « le rendre plus pro ») : l'enseigne peinte dans chaque décor, la feuille vide derrière la colonne des PV et
  // le cartel du bas ont laissé la place au même ruban et au même papier que la colonne des choix, posés par le jeu au-dessus des cartes.
  // Les mêmes mesures que le jeu (CombatScreen.VoteCards.cs, RangHead) : changer les deux ensemble.
  const RANG = { cx: 1030, w: 900, ruban: 660, haut: { 1: 108, 2: 138, 3: 168, 4: 200 }, titre: 112, papier: 136, texte: 840, ligne: 31 };
  // la carte « Personne » : une urne sur des rayons, à la taille des cartes des héros. Sa face est unie sous la fente : le jeu en repose un
  // morceau par-dessus le bulletin pour qu'il s'y glisse (DrawBallot)
  function personne() {
    const w = 200, h = 312, c = mk((w + 2 * PM) * PZ, (h + 2 * PM) * PZ, x => {
      const r = K.rnd(6399); x.scale(PZ, PZ); x.translate(PM, PM);
      K.shape(x, r, [[2, 3], [w - 3, 2], [w - 2, h - 3], [3, h - 2]], '#f6edd8', 5);
      x.save(); x.beginPath(); x.rect(13, 13, w - 26, 209); x.clip(); x.fillStyle = '#e0ab35'; x.fillRect(0, 0, w, 230); x.fillStyle = '#cf9427';
      for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2 + 0.1, e = a + Math.PI / 16; x.beginPath(); x.moveTo(100, 130); x.lineTo(100 + Math.cos(a) * 220, 130 + Math.sin(a) * 220); x.lineTo(100 + Math.cos(e) * 220, 130 + Math.sin(e) * 220); x.fill(); } x.restore();
      K.shape(x, r, [[13, 13], [w - 13, 14], [w - 14, 222], [14, 221]], null, 3);
      // l'urne : le couvercle et sa fente, la caisse, un œil fermé, deux pieds
      K.shape(x, r, [[52, 200], [68, 200], [66, 214], [54, 214]], '#1d3d73', 3.5); K.shape(x, r, [[132, 200], [148, 200], [146, 214], [134, 214]], '#1d3d73', 3.5);
      K.shape(x, r, [[38, 92], [162, 92], [163, 203], [37, 203]], '#28508f', 4.5);
      K.shape(x, r, [[34, 70], [166, 70], [172, 98], [28, 98]], '#3a66ab', 4.5);
      K.shape(x, r, [[44, 82], [156, 82], [156, 90], [44, 90]], INK, 1);
      K.line(x, r, [[76, 172], [88, 182], [100, 185], [112, 182], [124, 172]], 4, CREAM, 0.4); [[80, 180, 74, 188], [93, 187, 90, 195], [107, 187, 110, 195], [120, 180, 126, 188]].forEach(q => K.line(x, r, [[q[0], q[1]], [q[2], q[3]]], 3.2, CREAM, 0.2));
      K.shape(x, r, [[13, 232], [w - 13, 231], [w - 14, h - 14], [14, h - 13]], null, 1.8);
      P.matiere(x, { atop: 1, seed: 93, pigment: 0.25, grain: 0.5 });
    });
    return mk(c.width, c.height, x => { x.save(); x.scale(PZ, PZ); x.translate(PM, PM); x.globalAlpha = 0.5; x.filter = 'blur(' + 7 * PZ + 'px)'; x.fillStyle = '#07040c'; x.fillRect(5, 8, w - 8, h - 6); x.restore(); x.drawImage(c, 0, 0); });
  }

  // une lueur qui s'éteint en douceur avant le bord de sa pièce, au lieu d'y être coupée net : [haut, droite, bas, gauche], en points
  function eteindre(x, x0, y0, w, h, doux) {
    x.save(); x.globalCompositeOperation = 'destination-out';
    const bord = (ax, ay, bx, by, rx, ry, rw, rh) => { const g = x.createLinearGradient(ax, ay, bx, by); for (let i = 0; i <= 8; i++) { const t = i / 8; g.addColorStop(t, 'rgba(0,0,0,' + (1 - t * t * (3 - 2 * t)) + ')'); } x.fillStyle = g; x.fillRect(rx, ry, rw, rh); };
    const [ht, dr, bs, ga] = doux;
    if (ht) bord(x0, y0, x0, y0 + ht, x0, y0, w, ht);
    if (dr) bord(x0 + w, y0, x0 + w - dr, y0, x0 + w - dr, y0, dr, h);
    if (bs) bord(x0, y0 + h, x0, y0 + h - bs, x0, y0 + h - bs, w, bs);
    if (ga) bord(x0, y0, x0 + ga, y0, x0, y0, ga, h);
    x.restore();
  }

  // ---------- les pièces partagées par tous les lieux : flammes (4 images), halos de lumière
  const HALOS = { feu: '255,186,96', froid: '186,206,255', vert: '150,255,170', rouge: '255,90,70', or: '255,226,150', blanc: '255,250,235', rose: '255,150,200' };
  // les mesures d'un compte rendu (CombatScreen.ReportColumn.cs) : les changer ensemble
  const COMPTE = { cx: 1313, w: 800, ruban: 720, hauts: [120, 165, 225, 305, 410], milieu: 450, corps: 32 };
  let _commun = null;
  function commun() {
    if (_commun) return _commun; _commun = {};
    for (let k = 0; k < 4; k++) _commun['scene_flamme_' + k] = mk(64, 100, x => P.flamme(x, 32, 94, 14, 78, k));   // la plus haute des quatre monte à 87 : sa pointe reste dans l'image
    Object.keys(HALOS).forEach(n => { _commun['scene_halo_' + n] = mk(256, 256, x => P.halo(x, 128, 128, 128, HALOS[n], 0.6)); });
    _commun.scene_rais = mk(512, 512, x => { const r = K.rnd(5); x.filter = 'blur(5px)'; for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2 + r() * 0.2, w = 0.03 + r() * 0.05, L = 250; const g = x.createRadialGradient(256, 256, 20, 256, 256, L); g.addColorStop(0, 'rgba(255,244,200,' + (0.3 + r() * 0.25) + ')'); g.addColorStop(1, 'rgba(255,244,200,0)'); x.fillStyle = g; x.beginPath(); x.moveTo(256, 256); x.lineTo(256 + Math.cos(a - w) * L, 256 + Math.sin(a - w) * L); x.lineTo(256 + Math.cos(a + w) * L, 256 + Math.sin(a + w) * L); x.closePath(); x.fill(); } });
    _commun.scene_poudre = mk(512, 512, x => P.poussiere(x, K.rnd(9), 20, 20, 492, 492, 60, '255,240,190', { min: 1, max: 3.2 }));
    _commun.scene_nuage = mk(512, 192, x => P.cumulus(x, K.rnd(4), 256, 170, 470, 120, '#fbf8ee', 5, { ventre: '200,170,180', ventreA: 0.45 }));
    Object.keys(TEINTES).forEach((t, i) => { _commun['scene_plaque_' + t] = papier(COL.w, COL.plaque, t, i); });
    ['bleu', 'ocre'].forEach((t, i) => { _commun['scene_plaque_basse_' + t] = papier(COL.w, COL.basse, t, 10 + i); });
    _commun.scene_plaque_heros = papier(COL.w, COL.groupe, null, 20);
    [1, 2, 3].forEach(n => { _commun['scene_billet_recit_' + n] = papier(COL.w - 60, COL.recit[n] + 20, null, 30 + n); });
    // les votes où l'on désigne un joueur : la feuille sous le ruban du titre (une par nombre de lignes), et la carte « Personne »
    Object.keys(RANG.haut).forEach(n => { _commun['scene_billet_rang_' + n] = papier(RANG.w, RANG.haut[n], null, 40 + +n); });
    _commun.scene_carte_personne = personne();
    Object.keys(COL.regle).forEach(n => { _commun['scene_billet_regle_' + n] = papier(COL.w, COL.regle[n], null, 22 + +n); });
    // la feuille d'un compte rendu, sous le ruban de son titre : une image par hauteur, le jeu prend la plus proche
    COMPTE.hauts.forEach((h, i) => { _commun['scene_compte_' + (i + 1)] = papier(COMPTE.w, h, null, 60 + i); });
    return _commun;
  }

  // ---------- l'assemblage d'un lieu
  window.SCENES = window.SCENES || {};
  // film : en secondes ; rend aussi les images de la maquette à 12 images par seconde (pour un petit film à montrer)
  function build(id, ev, wantMock, film) {
    const pieces = {}, canv = Object.assign({}, commun()), spec = { id: id, layout: 'objets', decor: 'scene_' + id, objets: [], calques: [], colonne: COL.cx };
    let decor = null, decorInfo = null, nue = false, peint = 'jeu', aSupport = false;
    const heros = () => spec.layout === 'heros';
    // la pénombre des lieux où l'on désigne un joueur, allégée de moitié (Loïc : les décors en pleine lumière)
    const JOUR = 0.5, clair = Object.assign({}, P, {
      lumiere: (x, o) => P.lumiere(x, heros() ? Object.assign({}, o, { force: (o.force === undefined ? 0.6 : o.force) * JOUR, haut: (o.haut || 0) * JOUR, bas: (o.bas || 0) * JOUR }) : o),
      vignette: (x, a, ...q) => P.vignette(x, heros() ? a * JOUR : a, ...q) });
    const api = {
      C, K, L, P: clair, mk, box, text, wrap, glow, vignette, sky, shadow, drop, bande, ev,
      // l'enseigne du haut : le jeu pose maintenant son ruban et son papier (RANG)
      enseigne: (x, r, kind, o) => { if (!heros()) enseigne(x, r, kind, o); },
      // les textes de la maquette, pour un lieu qui n'est pas un événement voté (le Christ cosmique) : à appeler en premier
      textes: o => { if (o.more) o.options[o.more[0]] = o.more[1]; ev = o; api.ev = o; },
      // le support du texte, aussi haut qu'il le faut pour les textes de l'événement
      // peint : « jeu » (l'enseigne du haut, comme les votes « heros », et le cartel de la ligne du bas), « info » (la feuille à droite, pour le compte
      // rendu d'un lieu de la carte), « nu » (rien : pour les fenêtres des cartes de choix). o.y1 : un lieu de compte rendu seul, toujours à droite.
      // (24 décembre : la feuille ne se peint plus dans le lieu, le jeu pose la sienne à la mesure du texte, CombatScreen.ReportColumn.cs)
      support: (x, r, kind, o) => { aSupport = !(o && o.y1); },
      // ce qu'on peint : « jeu », « nu » ou « info » (le même lieu une fois l'affaire réglée : la barrière du Péage est levée)
      vue: () => peint,
      layout: v => { spec.layout = v; },
      // où se tient la colonne des choix quand la place habituelle couvrirait une chose du lieu : son milieu
      colonne: cx => { spec.colonne = cx; },
      decor: fn => { const peindre = quoi => { peint = quoi; const c = mk(1920, 1080, x => { const r = K.rnd(9000 + id.length * 31 + id.charCodeAt(0)); fn(x, r); if (!nue && quoi !== 'nu') fiche(x, K.rnd(77)); P.matiere(x, { seed: 11 + id.length, pigment: 0.3, grain: 0.6 }); }); peint = 'jeu'; return c; };
        decor = peindre('jeu'); if (aSupport) { decor = peindre('nu'); if (id === 'christ' || id.indexOf('lieu_') === 0) { decorInfo = peindre('info'); spec.decorInfo = 'scene_' + id + '_info'; } } return decor; },
      // la fiche des PV, pour un lieu qui la pose lui-même avant sa lumière (sansFiche d'abord)
      fiche: x => { if (peint !== 'nu' && !heros()) fiche(x, K.rnd(77)); },
      // un lieu qui garde sa colonne des PV nue (à appeler avant decor)
      sansFiche: () => { nue = true; },
      // une pièce : dessinée en coordonnées de l'écran, découpée dans le cadre (x0, y0, w, h)
      // o.doux : [haut, droite, bas, gauche], la largeur sur laquelle une lueur ou une brume s'éteint avant ce bord (coupée net, elle se lit comme un rectangle)
      piece: (name, x0, y0, w, h, fn, o) => {
        const full = 'scene_' + id + '_' + name;
        const cv = mk(w, h, x => { x.translate(-x0, -y0); fn(x, K.rnd(7000 + name.length * 13 + name.charCodeAt(0))); if (!(o && o.brut)) P.matiere(x, { atop: 1, ox: x0, oy: y0, seed: 11 + id.length, pigment: 0.3, grain: 0.6 }); if (o && o.doux) eteindre(x, x0, y0, w, h, o.doux); });
        pieces[full] = cv.toDataURL('image/png'); canv[full] = cv;
        return { name: full, x0, y0, w, h };
      },
      // une chose à choisir : elle reste dans le lieu, et sa plaque est dans la colonne
      objet: (o) => { const p = o.piece; spec.objets.push({ option: o.option, sprite: p.name, x: p.x0 + p.w / 2, y: p.y0 + p.h / 2, w: p.w, h: p.h, bob: o.bob || 0, bobT: o.bobT || 3, phase: o.phase || 0, son: o.son || '' }); },
      calque: (o) => { const p = o.frames.find(f => f && f.name) || o.box; const bx = o.box || p;
        spec.calques.push({ frames: o.frames.map(f => f ? f.name : ''), durees: o.durees || [], sons: o.sons || [], volume: o.volume === undefined ? 0.4 : o.volume,
          x: bx.x0 + bx.w / 2, y: bx.y0 + bx.h / 2, w: bx.w, h: bx.h, px: o.px === undefined ? 0.5 : o.px, py: o.py === undefined ? 0.5 : o.py,
          rot: o.rot || 0, rotT: o.rotT || 4, bob: o.bob || 0, bobT: o.bobT || 3, bx: o.bx || 0, alphaMin: o.alphaMin === undefined ? 1 : o.alphaMin, alphaT: o.alphaT || 3,
          phase: o.phase || 0, devant: !!o.devant }); },
      // le cartel : un bandeau de papier sous la ligne d'attente des votes « heros » (écrite en gris à y 962 : illisible sur un sol sombre)
      cartel: (x, r, o) => { if (heros()) return; o = o || {}; const x0 = o.x0 || 846, x1 = o.x1 || 1474, y0 = 938, y1 = 988; drop(x, x0, y0, x1, y1, 0.45, 8);
        K.shape(x, r, [[x0 + 14, y0], [x1 - 14, y0 + 1], [x1, (y0 + y1) / 2], [x1 - 14, y1], [x0 + 14, y1 - 1], [x0, (y0 + y1) / 2]], paperFill(x, x0, y0, x1, y1, '#f1e8d2'), 4); },
      // une flamme qui danse (pièces partagées) : cx, by = le pied de la flamme, h = sa hauteur
      flamme: (cx, by, h, o) => { o = o || {}; const w = h * 0.64; api.calque({ frames: [0, 1, 2, 3].map(k => ({ name: 'scene_flamme_' + (k + (o.k || 0)) % 4 })), durees: [0.16, 0.13, 0.17, 0.12],
        box: { x0: cx - w / 2, y0: by - h * 0.94, w: w, h: h }, phase: o.phase || 0, devant: o.devant }); },
      // une pièce partagée posée telle quelle (scene_rais, scene_poudre, scene_nuage) : mêmes options qu'un calque
      partage: (nom, x0, y0, w, h, o) => api.calque(Object.assign({}, o || {}, { frames: [{ name: nom }], box: { x0: x0, y0: y0, w: w, h: h } })),
      // un halo de lumière qui respire (pièce partagée) : couleur parmi feu, froid, vert, rouge, or, blanc, rose
      halo: (cx, cy, rad, o) => { o = o || {}; api.calque({ frames: [{ name: 'scene_halo_' + (o.c || 'feu') }], box: { x0: cx - rad, y0: cy - rad * (o.sy || 1), w: rad * 2, h: rad * 2 * (o.sy || 1) },
        alphaMin: o.min === undefined ? 0.55 : o.min, alphaT: o.T || 1, phase: o.phase || 0, devant: o.devant, bob: o.bob, bobT: o.bobT, bx: o.bx }); },
      // un calque qui ne montre rien : seulement un bruit, de temps en temps
      bruit: (son, every, volume, phase) => { spec.calques.push({ frames: ['', ''], durees: [0.2, every - 0.2], sons: [son, ''], volume: volume || 0.3, x: 0, y: 0, w: 1, h: 1,
        px: 0.5, py: 0.5, rot: 0, rotT: 4, bob: 0, bobT: 3, bx: 0, alphaMin: 1, alphaT: 3, phase: phase || 0, devant: false }); },
    };
    window.SCENES[id](api);
    const out = { decor: decor.toDataURL('image/jpeg', 0.95), decorInfo: decorInfo ? decorInfo.toDataURL('image/jpeg', 0.95) : null, pieces, spec };   // JPEG : voir scenes.js
    if (wantMock) out.mock = mock(spec, decor, canv, ev, 0.9).toDataURL('image/png');
    if (wantMock && film > 0) {
      // le film commence à l'instant où il se passe le plus de choses (le plus de bruits dans la fenêtre)
      const hits = t0 => { let n = 0; spec.calques.forEach(c => { if (!c.sons.some(Boolean)) return; let last = stepOf(c, t0);
        for (let t = t0 + 0.01; t < t0 + film - 0.6; t += 0.01) { const k = stepOf(c, t); if (k !== last && c.sons[k]) n++; last = k; } }); return n; };
      let best = 0, bestN = -1; for (let t0 = 0; t0 < 12; t0 += 0.25) { const n = hits(t0); if (n > bestN) { bestN = n; best = t0; } }
      out.filmT0 = best; out.film = [];
      for (let i = 0; i < Math.round(film * 12); i++) out.film.push(mock(spec, decor, canv, ev, best + i / 12).toDataURL('image/jpeg', 0.86));
    }
    return out;
  }

  // ---------- la maquette : ce que le jeu pose, à l'instant t
  function stepOf(c, t) {
    if (!c.durees.length || c.frames.length <= 1) return 0;
    const total = c.durees.reduce((a, d) => a + Math.max(0.01, d), 0); let u = (((t + c.phase) % total) + total) % total;
    for (let k = 0; k < c.durees.length; k++) { u -= Math.max(0.01, c.durees[k]); if (u < 0) return Math.min(k, c.frames.length - 1); }
    return c.frames.length - 1;
  }
  function drawCalque(x, c, canv, t) {
    const f = c.frames[stepOf(c, t)]; if (!f || !canv[f]) return;
    const s = v => Math.sin((t + c.phase) * Math.PI * 2 / v);
    const a = c.alphaMin < 1 ? c.alphaMin + (1 - c.alphaMin) * (0.5 + 0.5 * s(c.alphaT)) : 1;
    const rot = c.rot ? c.rot * s(c.rotT) : 0, w = c.bobT > 0 ? s(c.bobT) : 0;
    const x0 = c.x - c.w / 2 + c.bx * w, y0 = c.y - c.h / 2 + c.bob * w, px = x0 + c.px * c.w, py = y0 + c.py * c.h;
    x.save(); x.globalAlpha = a; x.translate(px, py); x.rotate(rot * Math.PI / 180); x.translate(-px, -py); x.drawImage(canv[f], x0, y0, c.w, c.h); x.restore();
  }
  const TITRE = '"Titre", "SerifB"', TEXTE = '"Texte", "Serif"';
  // écrit s sur des lignes d'au plus w, centrées en cx ; milieu : y est le milieu du pavé ; rend la hauteur
  function pave(x, s, cx, y, w, h, z0, zmin, lh, police, color, milieu) {
    s = s.replace(/(\d) /g, '$1\u00a0').replace(/ (\S{1,7})$/, '\u00a0$1');
    x.save(); let L = [], z = z0; for (; z >= zmin; z--) { x.font = z + 'px ' + police; L = []; let cur = ''; s.replace(/ ([:;!?»])/g, '\u00a0$1').replace(/« /g, '«\u00a0').split(' ').forEach(m => { const t = cur ? cur + ' ' + m : m; if (cur && x.measureText(t).width > w) { L.push(cur); cur = m; } else cur = t; }); if (cur) L.push(cur); if (L.length * z * lh <= h && L.every(l => x.measureText(l).width <= w)) break; }
    x.fillStyle = color; x.textAlign = 'center'; x.textBaseline = 'middle'; const H = L.length * z * lh, y0 = milieu ? y - H / 2 : y; L.forEach((l, i) => x.fillText(l, cx, y0 + (i + 0.5) * z * lh)); x.restore(); return { h: H, z };
  }
  // la règle sans la phrase qui dit seulement comment on vote : la ligne du bas le dit déjà (CombatScreen.Scenes.cs, ShortRule)
  const COMMENT = ['En secret.', 'À patte levée.', 'Vote secret.', 'Vote à patte levée.', 'Vote à patte levée, pour toute la table.', 'Chacun choisit pour soi, en secret.'];
  // ni les phrases déjà écrites, mot pour mot, sur une plaque
  const regleCourte = (s, dits) => { s = s || ''; COMMENT.forEach(c => { if (s.indexOf(c) === 0) s = s.slice(c.length).trim(); });
    return s.split(/(?<=[.!])\s+(?=[A-ZÀÂÇÉÈÊÎÔŒ])/).filter(p => !(dits || []).some(d => d.trim().toLowerCase() === p.trim().toLowerCase())).join(' '); };
  const lignes = (s, z, w) => { const x = mk(1, 1).getContext('2d'); x.font = z + 'px ' + TEXTE; let n = 1, cur = ''; s.split(' ').forEach(m => { const t = cur ? cur + ' ' + m : m; if (cur && x.measureText(t).width > w) { n++; cur = m; } else cur = t; }); return n; };
  // la hauteur de chaque morceau de la colonne, centrée dans l'écran (CombatScreen.Scenes.cs, SceneColumn)
  function colonne(ordinaires, heros, regle, vocal, recit) {
    const nr = Math.min(3, lignes(recit || '', 23, COL.w - 110)), hr = COL.recit[nr];
    const nl = regle ? Math.min(4, lignes(regle, 23, COL.w - 56)) : 0, ph = heros && ordinaires ? COL.basse : COL.plaque, rh = COL.regle[nl];
    const choix = ordinaires * ph + (heros ? COL.groupe : 0) + (ordinaires + (heros ? 1 : 0) - 1) * COL.pas;
    const total = COL.titre + hr + COL.air + choix + COL.air + rh + (vocal ? 14 + COL.vocal : 0);
    // une colonne très pleine se resserre au lieu de descendre
    const air = COL.air - Math.min(16, Math.max(0, (total - (COL.bas - COL.haut)) / 2)), tout = total - (COL.air - air) * 2;
    let y = COL.haut + Math.max(0, (COL.bas - COL.haut - tout) / 2); const o = { nl, ph, rh, nr, hr, titre: y + COL.titre / 2, recit: y + COL.titre }; y += COL.titre + hr + air;
    o.choix = y; y += choix + air; o.regle = y; y += rh; o.vocal = y + 14 + COL.vocal / 2; o.bas = y + (vocal ? 14 + COL.vocal : 0); return o;
  }
  function mockChoix(x, spec, canv, ev, t) {
    const vis = spec.objets.map(o => ({ o, opt: o.option === -9 ? ev.extra : ev.options[o.option] })).filter(v => v.opt), g = ev.groupe, r = K.rnd(9);
    vis.sort((a, b) => (a.o.option === -9 ? 99 : a.o.option) - (b.o.option === -9 ? 99 : b.o.option));
    const isH = v => g && v.o.option >= g.de && v.o.option <= g.a, H = vis.filter(isH), avant = H.length ? vis.findIndex(isH) : vis.length, regle = regleCourte(ev.rules, vis.map(v => v.opt.text || '')), q = colonne(vis.length - H.length, H.length, regle, ev.vocal, ev.text), X = spec.colonne, L = X - COL.w / 2;
    const pose = (nom, cx, y, w, h) => x.drawImage(canv[nom], cx - w / 2 - PM, y - PM, w + 2 * PM, h + 2 * PM);
    const V = window.__vote ? vis[1].o.option : -99;
    const signes = ['rat', 'crapaud', 'hibou', 'serpent'].map(n => window.__signes[n]);
    // sur la chose d'un joueur, le signe de son héros
    if (q.bas > COL.bas + 1) console.log('  colonne trop haute : ' + spec.id + ' ' + q.bas);
    H.forEach((v, k) => { if (signes[k]) x.drawImage(signes[k], v.o.x - 27, v.o.y + (g.dy || 0) - 27, 54, 54); });
    // la colonne : le récit glissé sous le ruban du titre
    pose('scene_billet_recit_' + q.nr, X, q.recit - 20, COL.w - 60, q.hr + 20); pave(x, ev.text || '', X, q.recit + q.hr / 2 + 1, COL.w - 110, q.hr - 14, 23, 17, 1.18, TEXTE, '#4a4038', 1);
    { const W = COL.w / 2 + 6, y = q.titre, h = 38; K.shape(x, r, [[X - W, y - h], [X + W, y - h], [X + W - 22, y], [X + W, y + h], [X - W, y + h], [X - W + 22, y]], RED, 5); let z = 46; x.save(); x.fillStyle = CREAM; x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = z + 'px ' + TITRE; while (x.measureText(ev.name).width > COL.w - 90) { z--; x.font = z + 'px ' + TITRE; } x.fillText(ev.name, X, y + 1); x.restore(); }
    let y = q.choix, ord = 0;
    const plaque = v => { const nuit = v.o.option === -9, te = nuit ? 'nuit' : q.ph === COL.basse ? ['bleu', 'ocre'][ord] : ORDRE[ord], h = q.ph, pris = V === v.o.option, terne = V > -99 && !pris;
      if (pris) { x.fillStyle = '#e8c25a'; x.fillRect(L - 7, y - 7, COL.w + 14, h + 14); } if (terne) x.filter = 'brightness(0.72)';
      pose('scene_plaque_' + (q.ph === COL.basse ? 'basse_' : '') + te, X, y, COL.w, h);
      text(x, nuit ? '+1' : ROMAINS[ord], L + 64, y + h / 2 + 2, 28, INK);
      const tx = L + 130 + (COL.w - 142) / 2, tw = COL.w - 142 - 34, court = !v.opt.text; pave(x, v.opt.label, tx, court ? y + h / 2 : y + (h > 120 ? 38 : 34), tw, 44, 36, 22, 0.95, TITRE, nuit ? CREAM : INK, 1);
      if (v.opt.text) { const z = pave(x, v.opt.text, tx, y + (h > 120 ? 92 : 72), tw, h > 120 ? 70 : 40, 23, 16, 1.1, TEXTE, nuit ? CREAM : '#2f2822', 1).z; if (z < 19) console.log('  petit : ' + spec.id + ' ' + v.opt.label + ' ' + z); }
      x.filter = 'none'; if (pris) { x.save(); x.translate(L + COL.w - 96, y + h + 2); x.rotate(-0.05); x.fillStyle = RED; x.fillRect(-84, -19, 168, 38); text(x, 'TON CHOIX', 0, 1, 20, CREAM, { spacing: 3 }); x.restore(); }
      ord++; y += h + COL.pas; };
    vis.slice(0, avant).forEach(plaque);
    if (H.length) { pose('scene_plaque_heros', X, y, COL.w, COL.groupe); pave(x, g.titre, X, y + 36, COL.w - 60, 40, 32, 20, 1, TITRE, INK, 1); if (g.texte) pave(x, g.texte, X, y + 66, COL.w - 50, 26, 21, 15, 1, TEXTE, '#9c3122', 1);
      H.forEach((v, k) => { const cx = X + (k - (H.length - 1) / 2) * (COL.hw + COL.hg), pris = V === v.o.option; if (pris) { x.fillStyle = '#e8c25a'; x.fillRect(cx - COL.hw / 2 - 5, y + COL.tete - 5, COL.hw + 10, COL.hh + 10); } x.drawImage(window.__heros[k], 0, 0, 384, 600, cx - COL.hw / 2, y + COL.tete, COL.hw, COL.hh); pave(x, v.opt.label, cx, y + COL.tete + COL.hh + 24, COL.hw + 6, 28, 22, 12, 1, TEXTE, INK, 1); });
      y += COL.groupe + COL.pas; }
    vis.slice(avant + H.length).forEach(plaque);
    pose('scene_billet_regle_' + q.nl, X, q.regle, COL.w, q.rh); const pied = q.regle + q.rh - 29;
    if (regle) { const z = pave(x, regle, X, q.regle + 12 + (q.rh - 58) / 2, COL.w - 56, q.rh - 60 + 8, 23, 16, 1.14, TEXTE, INK, 1).z; if (z < 20) console.log('  règle petite : ' + spec.id + ' ' + z); }
    const sec = !(ev.mode === 'Public' || ev.mode === 'Designate'); x.save(); x.font = '19px ' + TEXTE; x.fillStyle = '#8a3a2a'; x.textBaseline = 'middle'; x.fillText(sec ? 'Vote secret : personne ne verra ton choix.' : 'À patte levée : tout le monde verra ton choix.', L + 26, pied); x.restore();
    for (let i = 0; i < 4; i++) box(x, r, L + COL.w - 142 + i * 30, pied - 9, L + COL.w - 118 + i * 30, pied + 9, i < 1 ? '#c2412b' : null, 2.2);
    if (ev.vocal) { const c = q.vocal; K.shape(x, r, [[X - 235, c - 36], [X + 235, c - 36], [X + 215, c], [X + 235, c + 37], [X - 235, c + 37], [X - 215, c]], RED, 5); text(x, 'VOCAL OUVERT', X - 40, c + 1, 23, CREAM, { spacing: 5 }); text(x, '0:' + String(ev.secs || 30).padStart(2, '0'), X + 160, c + 1, 23, CREAM); }
    // la vie des autres, telle que le jeu la pose (OthersVeil) : seulement pour voir ce qu'elle couvre
    // (les lieux de la carte n'ont pas la colonne des PV)
    if (window.__voile && spec.id.indexOf('lieu_') !== 0) { x.save(); x.globalAlpha = 0.94; x.drawImage(window.__voile, -36, 52, 296, 224); x.restore(); [['crapaud', 76], ['hibou', 66], ['serpent', 88]].forEach((v, i) => { const yy = 100 + i * 66; if (window.__signes[v[0]]) x.drawImage(window.__signes[v[0]], 16, yy - 20, 40, 40); box(x, r, 64, yy - 8, 174, yy + 8, RED, 2); text(x, v[1] + '/' + v[1], 180, yy, 16, INK, { align: 'left' }); }); }
  }
  // un vote où l'on désigne un joueur (CombatScreen.VoteCards.cs, RangHead et VoteCards)
  function mockRang(x, canv, ev) {
    const r = K.rnd(9), X = RANG.cx, pose = (nom, cx, y, w, h) => x.drawImage(canv[nom], cx - w / 2 - PM, y - PM, w + 2 * PM, h + 2 * PM);
    const recit = ev.text || '', regle = regleCourte(ev.rules, []); let z = 25, a = 0, b = 0;
    for (; z >= 17; z--) { a = recit ? lignes(recit, z, RANG.texte) : 0; b = regle ? lignes(regle, z, RANG.texte) : 0; if (a + b <= 4) break; }
    const n = Math.max(1, Math.min(4, a + b)), h = RANG.haut[n], y0 = RANG.papier, lh = RANG.ligne;
    if (z < 21) console.log('  petit : ' + ev.id + ' ' + z);
    pose('scene_billet_rang_' + n, X, y0, RANG.w, h);
    pave(x, recit, X, y0 + 26, RANG.texte, a * lh, z, 15, lh / z, TEXTE, regle ? '#4a4038' : INK); if (regle) pave(x, regle, X, y0 + 26 + a * lh, RANG.texte, b * lh, z, 15, lh / z, TEXTE, INK);
    const W = RANG.ruban / 2, y = RANG.titre; K.shape(x, r, [[X - W, y - 38], [X + W, y - 38], [X + W - 22, y], [X + W, y + 38], [X - W, y + 38], [X - W + 22, y]], RED, 5);
    let t = 46; x.save(); x.fillStyle = CREAM; x.textAlign = 'center'; x.textBaseline = 'middle'; do x.font = t-- + 'px ' + TITRE; while (x.measureText(ev.name).width > RANG.ruban - 90); x.fillText(ev.name, X, y + 1); x.restore();
    const pied = y0 + h - 27, L = X - RANG.w / 2; x.save(); x.font = '19px ' + TEXTE; x.fillStyle = '#8a3a2a'; x.textBaseline = 'middle'; x.fillText(ev.mode === 'Secret' ? 'Personne ne voit le nom que tu écris.' : "À patte levée. En cas d'égalité, le sort décide.", L + 30, pied); x.restore();
    for (let i = 0; i < 4; i++) box(x, r, L + RANG.w - 146 + i * 30, pied - 9, L + RANG.w - 122 + i * 30, pied + 9, i < 1 ? '#c2412b' : null, 2.2);
    (window.__heros || []).forEach((im, i) => { const cx = X + (i - 1.5) * 270; x.save(); x.translate(cx, 565); x.rotate((i % 2 ? 0.7 : -0.6) * Math.PI / 180); x.drawImage(im, 0, 0, 384, 600, -100, -156, 200, 312); x.restore(); text(x, ['Le Rat', 'Le Crapaud', 'Le Hibou', 'Le Serpent'][i], cx, 751, 21, INK); });
    if (ev.id !== 'cene') { pose('scene_carte_personne', 1725, 565 - 156, 200, 312); text(x, 'PERSONNE', 1725, 565 + 92, 20, INK, { spacing: 3 }); text(x, 'tu ne nommes personne', 1725, 565 + 122, 16, INK, { plain: 1, max: 168 }); }
    if (ev.vocal) { K.shape(x, r, [[X - 235, 832], [X + 235, 832], [X + 215, 868], [X + 235, 905], [X - 235, 905], [X - 215, 868]], RED, 5); text(x, 'VOCAL OUVERT', X - 40, 869, 23, CREAM, { spacing: 5 }); text(x, '0:' + String(ev.secs || 30).padStart(2, '0'), X + 160, 869, 23, CREAM); }
    if (window.__voile) { x.save(); x.globalAlpha = 0.94; x.drawImage(window.__voile, -36, 52, 296, 224); x.restore(); }
  }
  // un compte rendu : le ruban du titre, la feuille à la mesure du texte, CONTINUER dessous
  function mockCompte(x, canv, ev) {
    const Q = COMPTE, r = K.rnd(9), th = pave(mk(1, 1).getContext('2d'), ev.text, Q.cx, 0, Q.w - 100, 420, Q.corps, 19, 1.26, TEXTE, INK, 0).h, h = Math.max(120, th + 66), tout = 76 + h - 22 + 26 + 72, y = Math.max(96, Q.milieu - tout / 2);
    const i = Q.hauts.reduce((b, v, k) => Math.abs(v - h) < Math.abs(Q.hauts[b] - h) ? k : b, 0); x.drawImage(canv['scene_compte_' + (i + 1)], Q.cx - Q.w / 2 - PM, y + 54 - PM, Q.w + 2 * PM, h + 2 * PM);
    pave(x, ev.text, Q.cx, y + 54 + 14 + h / 2, Q.w - 100, 420, Q.corps, 19, 1.26, TEXTE, INK, 1);
    const W = Q.ruban / 2, c = y + 38; K.shape(x, r, [[Q.cx - W, c - 38], [Q.cx + W, c - 38], [Q.cx + W - 22, c], [Q.cx + W, c + 38], [Q.cx - W, c + 38], [Q.cx - W + 22, c]], RED, 5); pave(x, ev.name, Q.cx, c + 2, Q.ruban - 90, 50, 46, 26, 1, TITRE, CREAM, 1);
    const b = y + 54 + h + 26 + 36; box(x, r, Q.cx - 150, b - 36, Q.cx + 150, b + 36, '#e8b83a', 5); text(x, 'CONTINUER', Q.cx, b + 9, 24, INK, { spacing: 4 });
  }
  function mock(spec, decor, canv, ev, t) {
    ev = ev || { name: spec.id, text: '', rules: '', options: [], mode: 'Secret' };
    return mk(1920, 1080, x => {
      x.drawImage(decor, 0, 0);
      spec.calques.filter(c => !c.devant).forEach(c => drawCalque(x, c, canv, t));
      spec.objets.filter(o => o.option !== -9).forEach(o => x.drawImage(canv[o.sprite], o.x - o.w / 2, o.y - o.h / 2, o.w, o.h));
      spec.calques.filter(c => c.devant).forEach(c => drawCalque(x, c, canv, t));
      if (spec.layout === 'objets' && spec.objets.length && ev.mode !== 'Info') return mockChoix(x, spec, canv, ev, t);
      if (spec.layout === 'heros') return mockRang(x, canv, ev);
      if (ev.mode === 'Info') return mockCompte(x, canv, ev);
      const n = 0;
      const r = K.rnd(9);
      const ribbon = (cx, cy, label) => { K.shape(x, r, [[cx - 235, cy - 36], [cx + 235, cy - 36], [cx + 215, cy], [cx + 235, cy + 37], [cx - 235, cy + 37], [cx - 215, cy]], RED, 5);
        text(x, label, cx - 40, cy + 1, 23, CREAM, { spacing: 5 }); text(x, '0:' + String(ev.secs || 30).padStart(2, '0'), cx + 160, cy + 1, 23, CREAM); };
      if (spec.layout === 'objets' && !n) {
        if (ev.vocal) ribbon(1310, 108, 'VOCAL OUVERT');
        text(x, ev.name || spec.id, 1310, 192, 50, RED, { max: 820 });
        let size = 26; x.font = size + 'px ' + SERIF;
        const h0 = wrap(mk(1, 1).getContext('2d'), ev.text, 920, 0, 780, 26, 34, INK);
        if (h0 > 5.4 * 26 * 1.3) size = 22;
        let y = 254 + Math.min(210, wrap(x, ev.text, 920, 254, 780, size, size * 1.3, INK));
        if (ev.rules) { const th = Math.min(150, wrap(mk(1, 1).getContext('2d'), ev.rules, 942, 0, 740, 18, 23, INK)); const h = 14 + 26 + 4 + th + 12, top = y + 14;
          x.fillStyle = INK; x.fillRect(920, top, 780, h); x.fillStyle = '#f1ead7'; x.fillRect(922, top + 2, 776, h - 4); x.fillStyle = RED; x.fillRect(922, top + 2, 6, h - 4);
          text(x, 'LA RÈGLE', 942, top + 28, 19, RED, { align: 'left', spacing: 4 }); wrap(x, ev.rules, 942, top + 48, 740, 18, 23, INK, { align: 'left' }); y = top + h; }
        if (ev.mode === 'Info') {  // un compte rendu (écran MapInfo, avis) : rien à voter, seulement CONTINUER
          const by = Math.min(y + 70, 760); box(x, r, 1170, by - 34, 1450, by + 34, INK, 3); text(x, 'CONTINUER', 1310, by + 9, 24, CREAM, { spacing: 4 });
          return;
        }
      } else {
        text(x, ev.name || spec.id, 960, 122, 56, INK, { max: 860 });
        // le récit en gris et en italique, un filet rouge, la règle bien droite (CombatScreen.VoteCards.cs, DesignateText)
        const m = mk(1, 1).getContext('2d'); let size = 22, ha = 0, hb = 0; const gap = ev.text && ev.rules ? 13 : 0;
        for (; size >= 14; size--) { ha = ev.text ? wrap(m, ev.text, 0, 0, 872, size - 2, (size - 2) * 1.2, INK, { italic: 1 }) : 0; hb = ev.rules ? wrap(m, ev.rules, 0, 0, 872, size, size * 1.2) : 0; if (ha + hb + gap <= 134) break; }
        if (ev.text) wrap(x, ev.text, 524, 158, 872, size - 2, (size - 2) * 1.2, C.GREY, { italic: 1 });
        if (gap) { x.fillStyle = RED; x.fillRect(928, 158 + ha + 5, 64, 3); }
        if (ev.rules) wrap(x, ev.rules, 524, 158 + ha + gap, 872, size, size * 1.2, INK);
        if (size < 18) console.log('  règle petite : ' + spec.id + ' ' + size);
        text(x, 'Bulletins : 1 / 4', 910, 308, 20, C.GREY, { spacing: 2 });
        for (let i = 0; i < 4; i++) box(x, r, 1062 + i * 30, 299, 1088 + i * 30, 318, i < 1 ? CREAM : null, 2.5);
        if (spec.layout === 'heros') {
        const heroes = ['carte_rat', 'carte_crapaud', 'carte_hibou', 'carte_serpent'], names = ['Le Rat', 'Le Crapaud', 'Le Hibou', 'Le Serpent'];
        heroes.forEach((h, i) => { const cx = 1030 + (i - 1.5) * 270; try { L.putCard(x, h.replace('carte_', ''), cx - 100, 565 - 156, 200, (i % 2 ? 0.7 : -0.6) * Math.PI / 180); } catch (e) { box(x, r, cx - 100, 409, cx + 100, 721, CREAM, 4); }
          text(x, names[i], cx, 751, 21, i === 0 ? C.GREY : INK, { italic: i === 0 }); });
        box(x, r, 1610, 430, 1840, 700, '#cfc6b0', 5); text(x, 'PERSONNE', 1725, 605, 20, INK, { spacing: 3 });
        }
        if (ev.vocal) ribbon(960, n ? 896 : 842, 'VOCAL OUVERT');
        text(x, n ? (ev.mode === 'Public' || ev.mode === 'Designate' ? 'Clique ta réponse. Tout le monde verra ton choix.' : 'Clique ta réponse. Personne ne voit laquelle.') : ev.mode === 'Secret' ? 'Personne ne voit le nom que tu écris.' : 'En cas d\'égalité, le sort décide.', 1160, 962, 19, C.GREY, { italic: 1, max: 620 });
      }
    });
  }

  window.SK = { build, C, shared: () => { const o = {}, c = commun(); Object.keys(c).forEach(k => { o[k] = c[k].toDataURL('image/png'); }); return o; } };
})();
