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
  function fiche(x, r) {
    const { x0, vu, y0, x1, y1 } = FICHE;
    drop(x, vu, y0, x1, y1, 0.5, 12);
    K.shape(x, r, [[x0, y0 + 2], [x1, y0], [x1 - 2, y1], [x0 + 2, y1 - 2]], paperFill(x, vu, y0, x1, y1, '#f1e8d2'), 5);
    [[vu + 40, y0 + 2, -0.6], [x1 - 40, y0, 0.6]].forEach(t => { x.save(); x.translate(t[0], t[1]); x.rotate(t[2]); x.globalAlpha = 0.85; K.shape(x, r, [[-34, -12], [34, -12], [34, 12], [-34, 12]], '#d9cfae', 3); x.restore(); });
  }

  // ---------- les grandes cartes de choix, au milieu de l'écran (demande de Loïc, 22 décembre : « mettre les choix des events au milieu de
  // l'écran, pas en bas en petit »). Les mêmes mesures que le jeu (CombatScreen.Scenes.cs, ChoiceSlots). L'image du haut est une fenêtre sur le lieu,
  // cadrée sur la chose de la réponse (scene_<id>_vue_<option>.jpg) ; dessous, le nom en gros, puis ce que la réponse fait.
  const CHOIX = { w: [0, 470, 470, 400, 350, 310, 266], gap: [0, 0, 40, 34, 28, 24, 20], cy: 610, h: 470, pad: 20, pic: 232 };
  const choixSlots = n => { n = Math.max(1, Math.min(6, n)); const w = CHOIX.w[n], g = CHOIX.gap[n]; return Array.from({ length: n }, (_, k) => ({ x: 960 + (k - (n - 1) / 2) * (w + g), y: CHOIX.cy, w, h: CHOIX.h })); };
  const SIGNES = [[502, 75, 916, 259], [862, 941, 596, 44]];
  function carteChoix(w, dark) {
    const h = CHOIX.h, m = 16;   // m : la marge de l'ombre, tout autour
    return mk(w + 2 * m, h + 2 * m, x => {
      const r = K.rnd(6100 + w + (dark ? 7 : 0)); x.translate(m, m);
      x.save(); x.globalAlpha = 0.5; x.filter = 'blur(7px)'; x.fillStyle = '#0e0a18'; x.fillRect(5, 8, w - 4, h - 2); x.restore();
      K.shape(x, r, [[3, 4], [w - 4, 2], [w - 2, h - 5], [4, h - 3]], dark ? C.NIGHT : paperFill(x, 0, 0, w, h, '#f7efdb'), 7);
      K.shape(x, r, [[11, 12], [w - 12, 11], [w - 11, h - 13], [12, h - 12]], null, 2);
      const yy = CHOIX.pad + CHOIX.pic + 76, c = w / 2;   // le filet sous le nom, avec son losange
      x.save(); x.globalAlpha = 0.85; K.line(x, r, [[c - w * 0.3, yy], [c - 14, yy]], 2.5, dark ? RED : '#b8402c', 0.4); K.line(x, r, [[c + 14, yy], [c + w * 0.3, yy]], 2.5, dark ? RED : '#b8402c', 0.4);
      K.shape(x, r, [[c, yy - 7], [c + 7, yy], [c, yy + 7], [c - 7, yy]], RED, 2); x.restore();
    });
  }
  // la fenêtre d'une réponse : le lieu sans son enseigne, ses pièces, et la chose au milieu
  function vue(full, o, w) {
    const pw = w - 2 * CHOIX.pad, ph = CHOIX.pic, a = pw / ph, c = o.cadre;
    let vh = Math.max(c.h * 1.22, c.w * 1.16 / a, 200); vh = Math.min(vh, 560); const vw = vh * a;
    const x0 = Math.max(0, Math.min(1920 - vw, c.x - vw / 2)), y0 = Math.max(0, Math.min(1080 - vh, c.y - vh / 2));
    return mk(Math.round(pw * 1.5), Math.round(ph * 1.5), x => { x.imageSmoothingQuality = 'high'; x.drawImage(full, x0, y0, vw, vh, 0, 0, pw * 1.5, ph * 1.5);
      const g = x.createRadialGradient(pw * 0.75, ph * 0.75, ph * 0.55, pw * 0.75, ph * 0.75, pw * 0.95); g.addColorStop(0, 'rgba(20,14,24,0)'); g.addColorStop(1, 'rgba(20,14,24,0.38)'); x.fillStyle = g; x.fillRect(0, 0, pw * 1.5, ph * 1.5);
      const r = K.rnd(6300 + o.option * 7 + w); K.shape(x, r, [[3, 3], [pw * 1.5 - 3, 3], [pw * 1.5 - 3, ph * 1.5 - 3], [3, ph * 1.5 - 3]], null, 8); });
  }
  // une chose du lieu que la rangée de cartes cache pour plus d'un tiers ne se montre plus derrière (elle est déjà sur sa carte) : pas de bout qui dépasse
  function cachee(q, n) {
    const a = choixSlots(n), x0 = a[0].x - a[0].w / 2, x1 = a[a.length - 1].x + a[0].w / 2, y0 = CHOIX.cy - CHOIX.h / 2, y1 = y0 + CHOIX.h;
    const aire = (X0, Y0, X1, Y1) => Math.max(0, Math.min(X1, q.x + q.w / 2) - Math.max(X0, q.x - q.w / 2)) * Math.max(0, Math.min(Y1, q.y + q.h / 2) - Math.max(Y0, q.y - q.h / 2));
    return (aire(x0, y0, x1, y1) + aire(500, 72, 1420, 336)) / (q.w * q.h) > 0.33;
  }
  // le cadre visible d'une pièce (sans ses marges transparentes), en coordonnées de l'écran
  function cadre(cv, o) {
    const s = 4, w = Math.ceil(cv.width / s), h = Math.ceil(cv.height / s), d = mk(w, h, x => x.drawImage(cv, 0, 0, w, h)).getContext('2d').getImageData(0, 0, w, h).data;
    let a = w, b = h, c = -1, e = -1; for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) if (d[(j * w + i) * 4 + 3] > 60) { if (i < a) a = i; if (i > c) c = i; if (j < b) b = j; if (j > e) e = j; }
    if (c < 0) return { x: o.x, y: o.y, w: o.w, h: o.h };
    const X = o.x - o.w / 2, Y = o.y - o.h / 2; return { x: X + (a + c + 1) * s / 2, y: Y + (b + e + 1) * s / 2, w: (c - a + 1) * s, h: (e - b + 1) * s };
  }

  // ---------- les pièces partagées par tous les lieux : flammes (4 images), halos de lumière
  const HALOS = { feu: '255,186,96', froid: '186,206,255', vert: '150,255,170', rouge: '255,90,70', or: '255,226,150', blanc: '255,250,235', rose: '255,150,200' };
  let _commun = null;
  function commun() {
    if (_commun) return _commun; _commun = {};
    for (let k = 0; k < 4; k++) _commun['scene_flamme_' + k] = mk(64, 100, x => P.flamme(x, 32, 94, 14, 84, k));
    Object.keys(HALOS).forEach(n => { _commun['scene_halo_' + n] = mk(256, 256, x => P.halo(x, 128, 128, 128, HALOS[n], 0.6)); });
    _commun.scene_rais = mk(512, 512, x => { const r = K.rnd(5); x.filter = 'blur(5px)'; for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2 + r() * 0.2, w = 0.03 + r() * 0.05, L = 250; const g = x.createRadialGradient(256, 256, 20, 256, 256, L); g.addColorStop(0, 'rgba(255,244,200,' + (0.3 + r() * 0.25) + ')'); g.addColorStop(1, 'rgba(255,244,200,0)'); x.fillStyle = g; x.beginPath(); x.moveTo(256, 256); x.lineTo(256 + Math.cos(a - w) * L, 256 + Math.sin(a - w) * L); x.lineTo(256 + Math.cos(a + w) * L, 256 + Math.sin(a + w) * L); x.closePath(); x.fill(); } });
    _commun.scene_poudre = mk(512, 512, x => P.poussiere(x, K.rnd(9), 20, 20, 492, 492, 60, '255,240,190', { min: 1, max: 3.2 }));
    _commun.scene_nuage = mk(512, 192, x => P.cumulus(x, K.rnd(4), 256, 170, 470, 120, '#fbf8ee', 5, { ventre: '200,170,180', ventreA: 0.45 }));
    CHOIX.w.forEach((w, n) => { if (n > 1) { _commun['scene_choix_' + n] = carteChoix(w, false); _commun['scene_choix_sombre_' + n] = carteChoix(w, true); } });
    return _commun;
  }

  // ---------- l'assemblage d'un lieu
  window.SCENES = window.SCENES || {};
  // film : en secondes ; rend aussi les images de la maquette à 12 images par seconde (pour un petit film à montrer)
  function build(id, ev, wantMock, film) {
    const pieces = {}, vues = {}, canv = Object.assign({}, commun()), spec = { id: id, layout: 'objets', decor: 'scene_' + id, objets: [], calques: [] };
    let decor = null, decorInfo = null, decorNu = null, nue = false, peint = 'jeu', aSupport = false;
    const KINDS = { pierre: 'pierre', parchemin: 'parchemin', panneau: 'bois', fiche: 'fiche', feuille: 'feuille' };
    const api = {
      C, K, L, P, mk, box, text, wrap, glow, vignette, sky, shadow, drop, enseigne, bande, ev,
      // les textes de la maquette, pour un lieu qui n'est pas un événement voté (le Christ cosmique) : à appeler en premier
      textes: o => { if (o.more) o.options[o.more[0]] = o.more[1]; ev = o; api.ev = o; },
      // le support du texte, aussi haut qu'il le faut pour les textes de l'événement
      // peint : « jeu » (l'enseigne du haut, comme les votes « heros », et le cartel de la ligne du bas), « info » (la feuille à droite, pour le compte
      // rendu d'un lieu de la carte), « nu » (rien : pour les fenêtres des cartes de choix). o.y1 : un lieu de compte rendu seul, toujours à droite.
      support: (x, r, kind, o) => { aSupport = !(o && o.y1); if (peint === 'nu') return;
        if (o && o.y1 || peint === 'info') return support(x, r, kind, Object.assign({ y1: sheetBottom(ev) }, o || {}));
        enseigne(x, r, KINDS[kind] || 'feuille', o); api.cartel(x, r); },
      layout: v => { spec.layout = v; },
      decor: fn => { const peindre = quoi => { peint = quoi; const c = mk(1920, 1080, x => { const r = K.rnd(9000 + id.length * 31 + id.charCodeAt(0)); fn(x, r); if (!nue && quoi !== 'nu') fiche(x, K.rnd(77)); P.matiere(x, { seed: 11 + id.length, pigment: 0.3, grain: 0.6 }); }); peint = 'jeu'; return c; };
        decor = peindre('jeu'); if (aSupport) { decorNu = peindre('nu'); if (id === 'christ' || id.indexOf('lieu_') === 0) { decorInfo = peindre('info'); spec.decorInfo = 'scene_' + id + '_info'; } } return decor; },
      // la fiche des PV, pour un lieu qui la pose lui-même avant sa lumière (sansFiche d'abord)
      fiche: x => { if (peint !== 'nu') fiche(x, K.rnd(77)); },
      // un lieu qui garde sa colonne des PV nue (à appeler avant decor)
      sansFiche: () => { nue = true; },
      // une pièce : dessinée en coordonnées de l'écran, découpée dans le cadre (x0, y0, w, h)
      piece: (name, x0, y0, w, h, fn, o) => {
        const full = 'scene_' + id + '_' + name;
        const cv = mk(w, h, x => { x.translate(-x0, -y0); fn(x, K.rnd(7000 + name.length * 13 + name.charCodeAt(0))); if (!(o && o.brut)) P.matiere(x, { atop: 1, ox: x0, oy: y0, seed: 11 + id.length, pigment: 0.3, grain: 0.6 }); });
        pieces[full] = cv.toDataURL('image/png'); canv[full] = cv;
        return { name: full, x0, y0, w, h };
      },
      objet: (o) => { const p = o.piece; spec.objets.push({ option: o.option, sprite: p.name, x: p.x0 + p.w / 2, y: p.y0 + p.h / 2, w: p.w, h: p.h,
        vue: '', bob: o.bob || 0, bobT: o.bobT || 3, phase: o.phase || 0, son: o.son || '' }); },
      calque: (o) => { const p = o.frames.find(f => f && f.name) || o.box; const bx = o.box || p;
        spec.calques.push({ frames: o.frames.map(f => f ? f.name : ''), durees: o.durees || [], sons: o.sons || [], volume: o.volume === undefined ? 0.4 : o.volume,
          x: bx.x0 + bx.w / 2, y: bx.y0 + bx.h / 2, w: bx.w, h: bx.h, px: o.px === undefined ? 0.5 : o.px, py: o.py === undefined ? 0.5 : o.py,
          rot: o.rot || 0, rotT: o.rotT || 4, bob: o.bob || 0, bobT: o.bobT || 3, bx: o.bx || 0, alphaMin: o.alphaMin === undefined ? 1 : o.alphaMin, alphaT: o.alphaT || 3,
          phase: o.phase || 0, devant: !!o.devant }); },
      // le cartel : un bandeau de papier sous la ligne d'attente des votes « heros » (écrite en gris à y 962 : illisible sur un sol sombre)
      cartel: (x, r, o) => { o = o || {}; const x0 = o.x0 || 846, x1 = o.x1 || 1474, y0 = 938, y1 = 988; drop(x, x0, y0, x1, y1, 0.45, 8);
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
    if (spec.objets.length && decorNu) {
      // les fenêtres des cartes de choix, à la largeur que prend la carte quand toutes les réponses sont là
      const w = CHOIX.w[Math.min(6, spec.objets.length)];
      // le bulletin en plus du possédé ne se voit que sur sa propre carte : jamais dans la fenêtre d'une autre réponse
      const plein = avec => mk(1920, 1080, x => { x.drawImage(decorNu, 0, 0); spec.calques.filter(c => !c.devant).forEach(c => drawCalque(x, c, canv, 0.9)); spec.objets.filter(o => avec || o.option !== -9).forEach(o => x.drawImage(canv[o.sprite], o.x - o.w / 2, o.y - o.h / 2, o.w, o.h)); spec.calques.filter(c => c.devant).forEach(c => drawCalque(x, c, canv, 0.9)); });
      const tous = plein(true), publics = plein(false);
      spec.objets.forEach(o => { const q = cadre(canv[o.sprite], o); o.cache = o.option === -9 || cachee(q, spec.objets.length); o.vue = 'scene_' + id + '_vue_' + (o.option === -9 ? 'extra' : o.option); const cv = vue(o.option === -9 ? tous : publics, { option: o.option, cadre: q }, w); canv[o.vue] = cv; vues[o.vue] = cv.toDataURL('image/jpeg', 0.9); });
    }
    const out = { decor: decor.toDataURL('image/jpeg', 0.95), decorInfo: decorInfo ? decorInfo.toDataURL('image/jpeg', 0.95) : null, pieces, vues, spec };   // JPEG : voir scenes.js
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
  function mock(spec, decor, canv, ev, t) {
    ev = ev || { name: spec.id, text: '', rules: '', options: [], mode: 'Secret' };
    return mk(1920, 1080, x => {
      x.drawImage(decor, 0, 0);
      spec.calques.filter(c => !c.devant).forEach(c => drawCalque(x, c, canv, t));
      spec.objets.filter(o => !o.cache).forEach(o => { const dy = o.bob ? o.bob * Math.sin((t + o.phase) * Math.PI * 2 / o.bobT) : 0; x.drawImage(canv[o.sprite], o.x - o.w / 2, o.y - o.h / 2 + dy, o.w, o.h); });
      spec.calques.filter(c => c.devant).forEach(c => drawCalque(x, c, canv, t));
      // l'enseigne et le cartel repassent par-dessus les pièces qui bougent (le jeu fait pareil, SceneSignOver)
      if (spec.objets.length || spec.layout === 'heros') SIGNES.forEach(q => x.drawImage(decor, q[0], q[1], q[2], q[3], q[0], q[1], q[2], q[3]));
      const vis = spec.objets.map(o => ({ o, opt: o.option === -9 ? ev.extra : ev.options[o.option] })).filter(v => v.opt), n = Math.min(6, vis.length);
      vis.sort((a, b) => (a.o.option === -9 ? 99 : a.o.option) - (b.o.option === -9 ? 99 : b.o.option));
      choixSlots(n).slice(0, vis.length).forEach((c, k) => {
        const { o, opt } = vis[k], dark = o.option === -9, X = c.x - c.w / 2, Y = c.y - c.h / 2, pw = c.w - 2 * CHOIX.pad;
        x.drawImage(canv['scene_choix_' + (dark ? 'sombre_' : '') + n], X - 16, Y - 16);
        x.drawImage(canv[o.vue], X + CHOIX.pad, Y + CHOIX.pad, pw, CHOIX.pic);
        { const m = mk(1, 1).getContext('2d'), W = c.w - 44, yn = Y + CHOIX.pad + CHOIX.pic + 40; let z = 34; m.font = z + 'px ' + SERIFB; while (z > 26 && m.measureText(opt.label).width > W) { z--; m.font = z + 'px ' + SERIFB; }
          if (m.measureText(opt.label).width <= W) text(x, opt.label, c.x, yn, z, dark ? CREAM : INK);
          else { while (z > 14 && wrap(m, opt.label, 0, 0, W, z, z * 1.1, INK, { bold: 1 }) > 62) z--; const hh = wrap(m, opt.label, 0, 0, W, z, z * 1.1, INK, { bold: 1 }); wrap(x, opt.label, X + 22, yn - hh / 2, W, z, z * 1.1, dark ? CREAM : INK, { bold: 1 }); } }
        if (opt.text && opt.label.toLowerCase().indexOf(opt.text.toLowerCase()) < 0) {
          const top = CHOIX.pad + CHOIX.pic + 92, room = CHOIX.h - top - 22; let size = 25; const m = mk(1, 1).getContext('2d');
          while (size > 14 && wrap(m, opt.text, 0, 0, c.w - 60, size, size * 1.2) > room) size--;
          const hh = wrap(m, opt.text, 0, 0, c.w - 60, size, size * 1.2); wrap(x, opt.text, X + 30, Y + top + (room - hh) / 2, c.w - 60, size, size * 1.2, dark ? CREAM : '#3e362d'); if (size < 20) console.log('  petit : ' + spec.id + ' ' + opt.label + ' ' + size);
        }
      });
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
