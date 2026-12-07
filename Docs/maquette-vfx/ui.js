// Interface du combat dessinée dans le même trait que les cartes (tarot minimaliste).
// Sert à deux choses : composer la maquette de l'écran de combat, et exporter le kit d'images pour Unity.
(function () {
  const K = window.inkKit, { INK, CREAM, RED, GREEN, BLUE, YELLOW, FLESH } = K;
  const SERIF = 'Georgia, "DejaVu Serif", serif';
  const CLASS = { rat: RED, crapaud: GREEN, hibou: YELLOW, serpent: BLUE, neutre: '#d8cdb0', malediction: '#45424d' };

  function at(ctx, x, y, k, fn) { ctx.save(); ctx.translate(x, y); ctx.scale(k, k); fn(); ctx.restore(); }
  function text(ctx, str, x, y, size, opt) {
    opt = opt || {}; ctx.save();
    ctx.fillStyle = opt.color || INK; ctx.textAlign = opt.align || 'center'; ctx.textBaseline = 'middle';
    let s = size; ctx.font = (opt.plain ? '' : 'bold ') + s + 'px ' + SERIF; try { ctx.letterSpacing = (opt.spacing || 0) + 'px'; } catch (e) {}
    if (opt.max) while (ctx.measureText(str).width > opt.max && s > 8) { s -= 1; ctx.font = (opt.plain ? '' : 'bold ') + s + 'px ' + SERIF; }
    ctx.fillText(str, x, y); ctx.restore();
  }
  function wrap(ctx, str, x, y, size, maxW, lh) {
    ctx.save(); ctx.font = size + 'px ' + SERIF; ctx.fillStyle = INK; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    const words = str.split(' '); const lines = []; let cur = '';
    words.forEach(w => { const t = cur ? cur + ' ' + w : w; if (ctx.measureText(t).width > maxW && cur) { lines.push(cur); cur = w; } else cur = t; }); if (cur) lines.push(cur);
    lines.forEach((l, i) => ctx.fillText(l, x, y + (i - (lines.length - 1) / 2) * lh)); ctx.restore();
  }

  // ---------- pictogrammes (dessinés dans une boîte de ±50) ----------
  const G = {
    epee: (c, r) => { c.rotate(0.6); K.shape(c, r, [[-7, -40], [0, -54], [7, -40], [8, 12], [-8, 12]], CREAM, 5); K.line(c, r, [[0, -40], [0, 8]], 2, INK, 1); K.shape(c, r, [[-26, 12], [26, 12], [26, 21], [-26, 21]], YELLOW, 5); K.shape(c, r, [[-5, 21], [5, 21], [5, 42], [-5, 42]], RED, 4); K.blob(c, r, 0, 47, 7, 7, YELLOW, 4); },
    bouclier: (c, r) => { K.shape(c, r, [[-36, -38], [36, -38], [36, 4], [0, 46], [-36, 4]], BLUE, 6); K.shape(c, r, [[-36, -38], [0, -38], [0, 46], [-36, 4]], CREAM, 4); K.blob(c, r, 0, -6, 10, 10, YELLOW, 4); },
    oeil: (c, r) => { K.almond(c, r, 0, 0, 44, 26, RED, 0, 1); },
    goutte: (c, r) => { K.shape(c, r, [[0, -46], [24, 2], [20, 30], [0, 42], [-20, 30], [-24, 2]], GREEN, 6); K.line(c, r, [[-10, 8], [-8, 24]], 3, CREAM, 1); },
    flamme: (c, r) => { K.shape(c, r, [[2, -48], [22, -10], [32, 18], [16, 44], [-16, 44], [-32, 18], [-14, -4], [-6, -24]], RED, 6); K.shape(c, r, [[0, -8], [12, 14], [10, 32], [-10, 32], [-14, 16]], YELLOW, 4); },
    crane: (c, r) => { K.shape(c, r, [[-20, 12], [20, 12], [16, 40], [-16, 40]], CREAM, 5); K.blob(c, r, 0, -10, 34, 30, CREAM, 6); K.blob(c, r, -13, -8, 9, 10, INK, 0); K.blob(c, r, 13, -8, 9, 10, INK, 0); K.shape(c, r, [[-4, 8], [0, 0], [4, 8]], INK, 1); for (let i = -1; i <= 1; i++) K.line(c, r, [[i * 9, 22], [i * 9, 38]], 2.5, INK, 0); },
    coeur: (c, r) => { K.shape(c, r, [[0, 42], [-40, 2], [-36, -26], [-16, -36], [0, -18], [16, -36], [36, -26], [40, 2]], RED, 6); K.line(c, r, [[-24, -14], [-18, -22]], 3, CREAM, 1); },
    eclair: (c, r) => { K.shape(c, r, [[10, -48], [-24, 4], [-2, 4], [-12, 48], [26, -10], [4, -10]], YELLOW, 6); },
    main: (c, r) => { K.grp(c, 0, 30, -0.35, 0, 0, 1, 1, () => K.shape(c, r, [[-18, -34], [18, -34], [18, 30], [-18, 30]], CREAM, 5)); K.grp(c, 0, 30, 0.0, 4, -4, 1, 1, () => K.shape(c, r, [[-18, -34], [18, -34], [18, 30], [-18, 30]], CREAM, 5)); K.grp(c, 0, 30, 0.35, 8, 0, 1, 1, () => { K.shape(c, r, [[-18, -34], [18, -34], [18, 30], [-18, 30]], CREAM, 5); K.blob(c, r, 0, -4, 8, 8, RED, 3); }); },
    couronne: (c, r) => { K.shape(c, r, [[-36, 28], [-42, -26], [-18, -4], [0, -40], [18, -4], [42, -26], [36, 28]], YELLOW, 6); K.blob(c, r, 0, 10, 7, 7, RED, 3); K.blob(c, r, -20, 12, 5, 5, BLUE, 3); K.blob(c, r, 20, 12, 5, 5, BLUE, 3); },
    etoile: (c, r) => { const p = []; for (let i = 0; i < 16; i++) { const a = i / 16 * Math.PI * 2 - Math.PI / 2, l = i % 2 ? 16 : (i % 4 ? 30 : 46); p.push([Math.cos(a) * l, Math.sin(a) * l]); } K.shape(c, r, p, YELLOW, 5); },
    fleche: (c, r) => { K.shape(c, r, [[0, -44], [30, -6], [12, -6], [12, 42], [-12, 42], [-12, -6], [-30, -6]], GREEN, 6); },
    inconnu: (c, r) => { K.blob(c, r, 0, 0, 40, 40, CREAM, 6); text(c, '?', 0, 4, 56); },
    croc: (c, r) => { for (let i = -1; i <= 1; i++) { K.shape(c, r, [[i * 26 - 10, -40], [i * 26 + 8, -40], [i * 26 + 2, 44]], CREAM, 5); } K.line(c, r, [[-44, -40], [44, -40]], 6, RED, 1.5); },
  };
  function glyph(ctx, name, x, y, k, seed) { at(ctx, x, y, k, () => (G[name] || G.etoile)(ctx, K.rnd(seed || 7))); }

  // ---------- carte à jouer (dessinée en 384 x 600) ----------
  function cardFrame(ctx, cls, seed) {
    const r = K.rnd(seed || 3);
    K.shape(ctx, r, [[6, 6], [378, 6], [378, 594], [6, 594]], CREAM, 9);
    K.shape(ctx, r, [[26, 78], [358, 78], [358, 306], [26, 306]], CLASS[cls] || CLASS.neutre, 5);
    K.hatch(ctx, r, 40, 290, 344, 290, 22, 12, -1.2);
    K.shape(ctx, r, [[26, 336], [358, 336], [358, 572], [26, 572]], null, 3);
    K.shape(ctx, r, [[112, 288], [272, 288], [272, 324], [112, 324]], CREAM, 4);
    K.blob(ctx, r, 48, 46, 36, 36, YELLOW, 7);
  }
  function cardFace(ctx, d, seed) {
    cardFrame(ctx, d.cls, seed);
    if (d.cls === 'malediction') { ctx.save(); ctx.globalAlpha = 0.0; ctx.restore(); }
    glyph(ctx, d.glyph, 192, 190, 1.9, (seed || 3) + 11);
    text(ctx, String(d.cost), 48, 49, 44);
    text(ctx, d.title.toUpperCase(), 222, 46, 30, { max: 250, spacing: 2 });
    text(ctx, d.type.toUpperCase(), 192, 307, 15, { spacing: 3, max: 150 });
    wrap(ctx, d.text, 192, 454, 25, 300, 32);
  }
  function cardBack(ctx, seed) {
    const r = K.rnd(seed || 5);
    K.shape(ctx, r, [[6, 6], [378, 6], [378, 594], [6, 594]], CREAM, 9);
    K.shape(ctx, r, [[30, 30], [354, 30], [354, 570], [30, 570]], BLUE, 5);
    for (let i = 0; i < 9; i++) for (let j = 0; j < 14; j++) if ((i + j) % 2 === 0) K.shape(ctx, r, [[48 + i * 36, 62 + j * 38 - 14], [48 + i * 36 + 12, 62 + j * 38], [48 + i * 36, 62 + j * 38 + 14], [48 + i * 36 - 12, 62 + j * 38]], null, 2);
    K.blob(ctx, r, 192, 300, 78, 78, CREAM, 6); K.almond(ctx, r, 192, 300, 56, 34, RED, 0, 1);
  }

  // ---------- éléments d'interface ----------
  function energyOrb(ctx, x, y, k, label) {
    at(ctx, x, y, k, () => { const r = K.rnd(21); K.rays(ctx, r, 0, 0, 70, 98, 112, 20, YELLOW, RED, 3); K.blob(ctx, r, 0, 0, 74, 74, YELLOW, 8); K.blob(ctx, r, 0, 0, 56, 56, CREAM, 4); if (label) text(ctx, label, 0, 4, 52); });
  }
  function pile(ctx, x, y, k, count, kind) {
    at(ctx, x, y, k, () => {
      const r = K.rnd(kind === 'defausse' ? 31 : 33);
      for (let i = 2; i >= 0; i--) K.grp(ctx, 0, 0, (kind === 'defausse' ? 0.10 : -0.06) * i, -i * 7, i * 5, 1, 1, () => { K.shape(ctx, r, [[-52, -78], [52, -78], [52, 78], [-52, 78]], i === 0 ? (kind === 'defausse' ? '#d8cdb0' : BLUE) : CREAM, 6); });
      if (kind === 'defausse') K.line(ctx, r, [[-28, -30], [28, 30]], 5, INK, 2), K.line(ctx, r, [[28, -30], [-28, 30]], 5, INK, 2); else K.almond(ctx, r, 0, 0, 30, 18, RED, 0, 1);
      if (count !== undefined) { K.blob(ctx, r, 46, 70, 30, 30, CREAM, 6); text(ctx, String(count), 46, 73, 34); }
    });
  }
  function button(ctx, x, y, w, h, label, fill, seed) {
    const r = K.rnd(seed || 41);
    K.shape(ctx, r, [[x + 6, y + 10], [x + w + 6, y + 10], [x + w + 6, y + h + 10], [x + 6, y + h + 10]], INK, 0);
    K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], fill || YELLOW, 7);
    if (label) text(ctx, label, x + w / 2, y + h / 2 + 2, h * 0.36, { spacing: 3, max: w - 40 });
  }
  function hpBar(ctx, x, y, w, h, frac, label, seed) {
    const r = K.rnd(seed || 51);
    K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], CREAM, 0);
    if (frac > 0.02) K.shape(ctx, r, [[x, y], [x + w * frac, y], [x + w * frac, y + h], [x, y + h]], RED, 0);
    K.shape(ctx, r, [[x, y], [x + w, y], [x + w, y + h], [x, y + h]], null, 5);
    if (label) { ctx.save(); ctx.lineWidth = 5; ctx.strokeStyle = CREAM; ctx.font = 'bold ' + (h * 0.78) + 'px ' + SERIF; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.strokeText(label, x + w / 2, y + h / 2 + 1); ctx.restore(); text(ctx, label, x + w / 2, y + h / 2 + 1, h * 0.78); }
  }
  function badge(ctx, name, x, y, k, value, seed) {
    glyph(ctx, name, x, y, k, seed);
    if (value !== undefined) { ctx.save(); ctx.lineWidth = 6; ctx.strokeStyle = CREAM; ctx.font = 'bold ' + (46 * k) + 'px ' + SERIF; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.strokeText(String(value), x, y + 2 * k); ctx.restore(); text(ctx, String(value), x, y + 2 * k, 46 * k); }
  }
  function intent(ctx, x, y, k, name, value) {
    const wide = value !== undefined && String(value).length > 2, hw = wide ? 100 : 64;
    at(ctx, x, y, k, () => { const r = K.rnd(61); K.shape(ctx, r, [[-hw, -40], [hw, -40], [hw, 34], [14, 34], [0, 54], [-14, 34], [-hw, 34]], CREAM, 6); });
    if (name !== 'none_') glyph(ctx, name, x - (value !== undefined ? (wide ? 62 : 26) * k : 0), y - 3 * k, 0.62 * k, 63);
    if (value !== undefined) text(ctx, String(value), x + (wide ? 26 : 30) * k, y - 1 * k, (wide ? 40 : 44) * k, { color: RED });
  }
  // Décor du combat. Plus d'aplat : du papier, un soleil gravé, une ligne d'horizon à l'encre,
  // et en bas soit un lavis de fusain ('fusain'), soit une table sombre ('table').
  function decor(ctx, Wd, Hd, variant) {
    const r = K.rnd(71);
    // soleil gravé au fond
    at(ctx, 995, 300, 0.8, () => { K.rays(ctx, r, 0, 0, 92, 150, 190, 28, CREAM, CREAM, 3); K.blob(ctx, r, 0, 0, 96, 96, CREAM, 5); for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2; K.line(ctx, r, [[Math.cos(a) * 70, Math.sin(a) * 70], [Math.cos(a) * 88, Math.sin(a) * 88]], 2.5, INK, 0); } });
    if (variant === 'table') {
      const pts = [[-20, 724]]; for (let x = 0; x <= Wd + 40; x += 160) pts.push([x, 722 + 5 * Math.sin(x * 0.011)]); pts.push([Wd + 20, Hd + 20], [-20, Hd + 20]);
      K.shape(ctx, r, pts, '#1d1a23', 6);
      K.line(ctx, r, [[30, 744], [Wd - 30, 744]], 2.5, CREAM, 2);
      ctx.save(); ctx.globalAlpha = 0.16; ctx.strokeStyle = CREAM; ctx.lineWidth = 1.6; for (let i = 0; i < 150; i++) { const x = r() * Wd, y = 760 + r() * 320, l = 16 + r() * 30; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + l, y - l * 0.35); ctx.stroke(); } ctx.restore();
    } else {
      // lavis de fusain qui monte du bas
      const g = ctx.createLinearGradient(0, 690, 0, Hd); g.addColorStop(0, 'rgba(21,19,26,0)'); g.addColorStop(0.35, 'rgba(21,19,26,0.16)'); g.addColorStop(1, 'rgba(21,19,26,0.62)');
      ctx.save(); ctx.globalCompositeOperation = 'multiply'; ctx.fillStyle = g; ctx.fillRect(0, 690, Wd, Hd - 690); ctx.restore();
      ctx.save(); ctx.globalAlpha = 0.5; ctx.strokeStyle = INK; ctx.lineCap = 'round';
      for (let i = 0; i < 520; i++) { const y = 720 + Math.pow(r(), 0.7) * 360, x = r() * Wd, l = 20 + r() * 46; ctx.lineWidth = 1 + r() * 1.6; ctx.globalAlpha = 0.10 + 0.34 * (y - 720) / 360 * r(); ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + l, y - l * 0.32); ctx.stroke(); }
      ctx.restore();
    }
    // ligne d'horizon : un trait d'encre, un second plus fin, un œil au milieu
    if (variant !== 'table') {
      K.line(ctx, r, [[40, 700], [500, 696], [900, 702]], 4, INK, 2.5); K.line(ctx, r, [[1020, 702], [1500, 697], [1880, 701]], 4, INK, 2.5);
      K.line(ctx, r, [[90, 712], [860, 713]], 1.8, INK, 1.5); K.line(ctx, r, [[1060, 713], [1830, 712]], 1.8, INK, 1.5);
      K.almond(ctx, r, 960, 702, 34, 18, RED, 0, 1);
      // ombres hachurées sous les cartes
      K.hatch(ctx, r, 70, 664, 880, 668, 60, 22, 2.6); K.hatch(ctx, r, 1110, 668, 1730, 664, 46, 22, 2.6);
    }
  }

  window.inkUI = { glyph, glyphs: Object.keys(G), cardFrame, cardFace, cardBack, energyOrb, pile, button, hpBar, badge, intent, decor, text, at, CLASS };

  // ---------- maquette complète de l'écran de combat (1920 x 1080) ----------
  window.drawCombatMock = function (ctx, paperImg, opt) {
    opt = opt || {}; const Wd = 1920, Hd = 1080;
    if (paperImg) ctx.drawImage(paperImg, 0, 0, Wd, Hd); else { ctx.fillStyle = '#eadfc4'; ctx.fillRect(0, 0, Wd, Hd); }
    decor(ctx, Wd, Hd, opt.decor);
    const dark = opt.decor === 'table', lab = dark ? CREAM : INK;
    const one = document.createElement('canvas'); one.width = 512; one.height = 800; const ox = one.getContext('2d');
    const shadow = (x, y, w, h, rot) => { ctx.save(); ctx.translate(x + w / 2 + 10, y + h / 2 + 12); ctx.rotate(rot || 0); ctx.globalAlpha = 0.28; ctx.fillStyle = INK; ctx.fillRect(-w / 2, -h / 2, w, h); ctx.restore(); };
    const put = (name, x, y, w, rot, mode, tl) => { const h = w * 800 / 512; window.drawCard(name, ox, mode || 'idle', 0.3, tl || 0, 0); shadow(x, y, w, h, rot); ctx.save(); ctx.translate(x + w / 2, y + h / 2); ctx.rotate(rot || 0); ctx.drawImage(one, -w / 2, -h / 2, w, h); ctx.restore(); return h; };

    // héros (à gauche)
    const heroes = [['rat', 'Loïc', 34, 40, 5, 1], ['crapaud', 'Inès', 60, 60, 6, 0], ['hibou', 'Sam', 31, 40, 0, 0], ['serpent', 'Noé', 40, 40, 0, 0]];
    heroes.forEach((h, i) => {
      const w = 178, x = 64 + i * 208, y = 196 + (i % 2) * 30, hh = w * 800 / 512;
      if (h[5]) { const r = K.rnd(81); K.shape(ctx, r, [[x - 12, y - 12], [x + w + 12, y - 12], [x + w + 12, y + hh + 12], [x - 12, y + hh + 12]], YELLOW, 6); }
      put(h[0], x, y, w, (i - 1.5) * 0.012, i === 0 ? 'attack' : 'idle', 1.0);
      text(ctx, h[1].toUpperCase() + (h[5] ? '  (TOI)' : ''), x + w / 2, y - 30, 20, { spacing: 2 });
      hpBar(ctx, x + 4, y + hh + 16, w - 8, 26, h[2] / h[3], h[2] + ' / ' + h[3], 90 + i);
      if (h[4]) badge(ctx, 'bouclier', x - 4, y + hh + 28, 0.56, h[4], 95 + i);
      if (i === 2) badge(ctx, 'crane', x + 26, y + hh + 74, 0.40, 1, 99);
      if (i === 1) badge(ctx, 'flamme', x + 26, y + hh + 74, 0.40, 2, 98);
      if (i > 0) { const r = K.rnd(110 + i); K.blob(ctx, r, x + w - 8, y + 6, 17, 17, i === 3 ? CREAM : GREEN, 5); if (i !== 3) K.line(ctx, r, [[x + w - 16, y + 6], [x + w - 10, y + 13], [x + w, y - 3]], 4, CREAM, 0.5); }
    });
    // ennemis (à droite)
    const foes = [['affame', 'Chérubin affamé', 52, 68, 'epee', 13, 232], ['seraphin', 'Le Séraphin', 80, 80, 'flamme', '7 ×4', 256]];
    foes.forEach((f, i) => {
      const w = f[6], x = 1120 + i * 330, y = 196 - i * 16, hh = w * 800 / 512;
      put(f[0], x, y, w, (i ? 0.02 : -0.015), i ? 'attack' : 'idle', 1.2);
      intent(ctx, x + w / 2, y - 56, 0.92, f[4], f[5]);
      text(ctx, f[1].toUpperCase(), x + w / 2, y + hh + 26, 21, { spacing: 2 });
      hpBar(ctx, x + 10, y + hh + 46, w - 20, 28, f[2] / f[3], f[2] + ' / ' + f[3], 120 + i);
      if (i === 0) badge(ctx, 'goutte', x + 30, y + hh + 104, 0.42, 3, 125);
    });

    // bandeau du haut
    const r0 = K.rnd(131);
    K.shape(ctx, r0, [[-10, -10], [1930, -10], [1930, 74], [-10, 74]], CREAM, 6);
    text(ctx, 'CHAPITRE 1  ·  L\'ÉCHELLE', 40, 36, 24, { align: 'left', spacing: 3 });
    text(ctx, 'COMBAT 2 / 4   ·   TOUR 3', 590, 36, 20, { align: 'left', spacing: 2, plain: 1 });
    glyph(ctx, 'oeil', 990, 34, 0.5, 133); text(ctx, 'CORRUPTION', 1028, 36, 20, { align: 'left', spacing: 2 });
    hpBar(ctx, 1250, 22, 230, 26, 0.3, '3 / 10', 135);
    ['CARTE', 'DECK', 'MENU'].forEach((l, i) => { const x = 1560 + i * 118; K.shape(ctx, r0, [[x, 14], [x + 104, 14], [x + 104, 58], [x, 58]], i === 0 ? YELLOW : CREAM, 4); text(ctx, l, x + 52, 37, 18, { spacing: 2 }); });

    // main en éventail (en bas)
    const hand = [
      { cls: 'rat', cost: 1, title: 'Pichenette', type: 'Attaque', glyph: 'croc', text: 'Inflige 5 dégâts.' },
      { cls: 'rat', cost: 1, title: 'Marque du fou', type: 'Attaque', glyph: 'oeil', text: 'Inflige 3 dégâts. Pose 1 Marque.' },
      { cls: 'rat', cost: 2, title: 'Coup bas', type: 'Attaque', glyph: 'epee', text: 'Inflige 9 dégâts. Pioche 1 carte.' },
      { cls: 'rat', cost: 1, title: 'Esquive', type: 'Compétence', glyph: 'bouclier', text: 'Gagne 5 de bouclier.' },
      { cls: 'neutre', cost: 0, title: 'Babiole', type: 'Compétence', glyph: 'etoile', text: 'Gagne 1 énergie. Épuise.' },
      { cls: 'malediction', cost: 1, title: 'Doute', type: 'Malédiction', glyph: 'crane', text: 'Injouable tant que tu hésites. Coûte 1 de plus ce tour.' },
    ];
    const face = document.createElement('canvas'); face.width = 384; face.height = 600; const fx = face.getContext('2d');
    const n = hand.length, cx = 960, hover = 2;
    const drawHand = (i, raised) => {
      const d = hand[i], t = i - (n - 1) / 2, w = raised ? 262 : 190, h = w * 600 / 384;
      const x = cx + t * 164, y = raised ? 636 : 818 + t * t * 9, rot = raised ? 0 : t * 0.07;
      fx.clearRect(0, 0, 384, 600); cardFace(fx, d, 3 + i);
      ctx.save(); ctx.translate(x, y + h / 2); ctx.rotate(rot);
      ctx.globalAlpha = 0.28; ctx.fillStyle = INK; ctx.fillRect(-w / 2 + 10, -h / 2 + 12, w, h); ctx.globalAlpha = 1;
      if (raised) { const r = K.rnd(141); K.shape(ctx, r, [[-w / 2 - 10, -h / 2 - 10], [w / 2 + 10, -h / 2 - 10], [w / 2 + 10, h / 2 + 10], [-w / 2 - 10, h / 2 + 10]], YELLOW, 5); }
      ctx.drawImage(face, -w / 2, -h / 2, w, h); ctx.restore();
    };
    for (let i = 0; i < n; i++) if (i !== hover || opt.bare) drawHand(i, false);
    // flèche de visée, de la carte levée vers l'ennemi
    if (!opt.bare) { const r = K.rnd(151); const p = []; for (let k = 0; k <= 14; k++) { const u = k / 14; const x = 940 + (1150 - 940) * u - 40 * Math.sin(u * Math.PI), y = 632 + (470 - 632) * u - 70 * Math.sin(u * Math.PI); p.push([x, y]); }
      for (let k = 0; k < p.length - 2; k++) { const s = 6 + k * 0.7; K.blob(ctx, r, p[k][0], p[k][1], s, s, RED, 4); }
      const e = p[p.length - 1], b = p[p.length - 2], a = Math.atan2(e[1] - b[1], e[0] - b[0]);
      at(ctx, e[0], e[1], 1, () => { ctx.rotate(a + Math.PI / 2); K.shape(ctx, r, [[0, -44], [34, 14], [0, 2], [-34, 14]], RED, 6); }); }
    if (!opt.bare) drawHand(hover, true);

    // énergie, pioche (à gauche), défausse et fin de tour (à droite)
    energyOrb(ctx, 150, 880, 1.0, '2/3');
    pile(ctx, 110, 1010, 0.62, 14, 'pioche'); text(ctx, 'PIOCHE', 210, 1040, 16, { spacing: 2, align: 'left', color: lab });
    pile(ctx, 1800, 1000, 0.62, 6, 'defausse'); text(ctx, 'DÉFAUSSE', 1716, 1040, 16, { spacing: 2, align: 'right', color: lab });
    button(ctx, 1560, 846, 300, 84, 'FIN DU TOUR', YELLOW, 161);
    if (opt.traitor !== false) { const r = K.rnd(171); K.shape(ctx, r, [[1560, 762], [1860, 762], [1860, 824], [1560, 824]], '#45424d', 6); glyph(ctx, 'oeil', 1598, 793, 0.40, 173); text(ctx, 'POUVOIRS MAUDITS · 3', 1742, 795, 17, { color: CREAM, spacing: 2, max: 210 }); }
    // journal replié
    { const r = K.rnd(181); K.shape(ctx, r, [[40, 94], [430, 94], [430, 140], [40, 140]], CREAM, 4); text(ctx, 'Sam joue Prière sur Loïc  ·  +6 bouclier', 235, 118, 17, { plain: 1 }); }
  };
  // ---------- maquette : butin après un combat ----------
  window.drawRewardMock = function (ctx, paperImg) {
    const Wd = 1920, Hd = 1080, U = window.inkUI;
    window.drawCombatMock(ctx, paperImg, { decor: 'table', bare: true });
    ctx.save(); ctx.globalAlpha = 0.72; ctx.fillStyle = '#1d1a23'; ctx.fillRect(0, 74, Wd, Hd); ctx.restore();
    const r = K.rnd(201);
    K.shape(ctx, r, [[560, 120], [1360, 120], [1320, 163], [1360, 206], [560, 206], [600, 163]], CREAM, 6);
    text(ctx, 'BUTIN', 960, 150, 34, { spacing: 10 }); text(ctx, 'Choisis une carte à ajouter à ton deck', 960, 186, 20, { plain: 1 });
    const offers = [
      { cls: 'rat', cost: 1, title: 'Croc-en-jambe', type: 'Attaque', glyph: 'croc', text: 'Inflige 6 dégâts. La cible perd 2 de force ce tour.' },
      { cls: 'rat', cost: 0, title: 'Tour de passe-passe', type: 'Compétence', glyph: 'main', text: 'Pioche 2 cartes, puis défausse 1 carte.' },
      { cls: 'neutre', cost: 2, title: 'Vieille relique', type: 'Pouvoir', glyph: 'couronne', text: 'Au début de ton tour, gagne 2 de bouclier.' },
    ];
    const face = document.createElement('canvas'); face.width = 384; face.height = 600; const fx = face.getContext('2d');
    offers.forEach((d, i) => {
      const w = i === 1 ? 372 : 330, h = w * 600 / 384, x = 960 + (i - 1) * 420 - w / 2, y = 560 - h / 2 + (i === 1 ? -10 : 0);
      fx.clearRect(0, 0, 384, 600); U.cardFace(fx, d, 13 + i);
      ctx.save(); ctx.translate(x + w / 2, y + h / 2); ctx.rotate((i - 1) * 0.03);
      if (i === 1) K.shape(ctx, K.rnd(141), [[-w / 2 - 12, -h / 2 - 12], [w / 2 + 12, -h / 2 - 12], [w / 2 + 12, h / 2 + 12], [-w / 2 - 12, h / 2 + 12]], YELLOW, 6);
      ctx.drawImage(face, -w / 2, -h / 2, w, h); ctx.restore();
    });
    U.button(ctx, 810, 920, 300, 76, 'PASSER', CREAM, 211);
    text(ctx, 'Les autres choisissent en même temps. Personne ne voit ta carte.', 960, 1036, 19, { plain: 1, color: CREAM });
    ['Inès', 'Sam', 'Noé'].forEach((n, i) => { const x = 1560 + i * 110; K.blob(ctx, K.rnd(220 + i), x, 150, 17, 17, i === 0 ? GREEN : CREAM, 5); if (i === 0) K.line(ctx, r, [[x - 8, 150], [x - 2, 157], [x + 8, 141]], 4, CREAM, 0.5); text(ctx, n.toUpperCase(), x, 186, 16, { color: CREAM, spacing: 2 }); });
  };


  // Décor de la carte d'un chapitre, imprimé en fond (trait fin, peu contrasté) : le lieu doit se reconnaître.
  // time : le décor vit (nuages qui glissent, blés qui ondulent, petits anges qui grimpent), à 12 images par seconde.
  function mapBackdrop(ctx, place, time) {
    const live = time !== undefined, t = live ? Math.floor(time * 12) / 12 : 0, f = live ? Math.floor(time * 5) : 0;
    const r = K.rnd(401 + 977 * (f % 3)), rl = K.rnd(402);
    ctx.save(); ctx.beginPath(); ctx.rect(84, 78, 1752, 928); ctx.clip();
    if (place === 'echelle') {
      // page lignée : les lignes sont des barreaux
      ctx.globalAlpha = 0.13; for (let y = 176; y < 1000; y += 46) K.line(ctx, r, [[90, y], [960, y + 2], [1830, y]], 2, BLUE, 1.5);
      // nuages au trait, qui glissent lentement
      ctx.globalAlpha = 0.42;
      [[330, 300, 1.2, 9], [1500, 250, 1.0, -6], [1210, 640, 0.8, 12], [640, 470, 0.7, -8], [1650, 760, 0.9, 7], [240, 800, 0.8, -10]].forEach((c, i) => { const cx = ((c[0] + c[3] * t * 4 + 300) % 2100 + 2100) % 2100 - 300, cy = c[1] + 5 * Math.sin(t * 0.9 + i); const p = []; for (let k = 0; k < 4; k++) for (let j = 0; j <= 5; j++) { const a = Math.PI + Math.PI * j / 5; p.push([cx + (k * 56 + 28 + Math.cos(a) * 28) * c[2], cy + Math.sin(a) * (22 + (k % 2) * 12) * c[2]]); } p.push([cx + 224 * c[2], cy + 4]); p.unshift([cx, cy + 4]); K.shape(ctx, r, p, CREAM, 3); K.line(ctx, r, [[cx + 20 * c[2], cy + 16], [cx + 190 * c[2], cy + 16]], 2, INK, 1); });
      // les échelles ; la grande sort par le haut du cadre, des anges minuscules y grimpent
      const lad = (ax, ay, bx, by, half, step, lw, alpha, climbers) => {
        const L = Math.hypot(bx - ax, by - ay), dx = (bx - ax) / L, dy = (by - ay) / L, nx = -dy, ny = dx;
        ctx.globalAlpha = alpha;
        for (let u = step * 0.6; u < L; u += step) { const x = ax + dx * u, y = ay + dy * u; K.shape(ctx, r, [[x - nx * half, y - ny * half - lw * 0.6], [x + nx * half, y + ny * half - lw * 0.6], [x + nx * half, y + ny * half + lw * 0.6], [x - nx * half, y - ny * half + lw * 0.6]], CREAM, lw * 0.5); }
        [-1, 1].forEach(sg => { const ox = nx * half * sg, oy = ny * half * sg, w = lw * 1.3; K.shape(ctx, r, [[ax + ox - nx * w, ay + oy - ny * w], [bx + ox - nx * w, by + oy - ny * w], [bx + ox + nx * w, by + oy + ny * w], [ax + ox + nx * w, ay + oy + ny * w]], CREAM, lw * 0.6); });
        (climbers || []).forEach((c, i) => {
          // un barreau à la fois, avec un petit sursaut
          const prog = live ? t * c[1] + c[0] : c[0], rung = Math.floor(prog), fr = prog - rung, hop = Math.min(1, fr * 3), u = ((rung + hop) * step + step * 0.6) % (L + 80), up = c[2];
          const x = ax + dx * (up ? u : L - u) + nx * c[3], y = ay + dy * (up ? u : L - u) + ny * c[3] - 10 * Math.sin(hop * Math.PI), k = c[4], fl = live ? 0.5 * Math.sin(t * 9 + i) : 0.2;
          ctx.globalAlpha = Math.min(1, alpha + 0.3);
          ctx.save(); ctx.translate(x, y); ctx.scale(k, k);
          ctx.save(); ctx.rotate(-0.5 - fl); K.shape(ctx, r, [[-6, -4], [-40, -18], [-46, -4], [-30, 6], [-8, 6]], CREAM, 3); ctx.restore();
          ctx.save(); ctx.rotate(0.5 + fl); K.shape(ctx, r, [[6, -4], [40, -18], [46, -4], [30, 6], [8, 6]], CREAM, 3); ctx.restore();
          K.shape(ctx, r, [[-11, -6], [11, -6], [15, 26], [-15, 26]], c[5], 3);
          K.blob(ctx, r, 0, -16, 11, 11, CREAM, 3); K.almond(ctx, r, 0, -16, 7, 4, RED, 0, 1);
          K.ring(ctx, r, 0, -32, 12, 4, 8, 1.5, YELLOW, 2);
          ctx.restore();
        });
      };
      lad(150, 1040, 250, 620, 26, 34, 4, 0.30);
      lad(1500, 1060, 1640, 420, 34, 40, 5, 0.34, [[3, 0.9, false, 0, 0.6, RED]]);
      lad(520, 1080, 1250, 20, 96, 74, 9, 0.55, [[1.2, 1.3, true, -40, 1.0, BLUE], [6.5, 1.0, true, 44, 0.9, RED], [10.1, 1.6, false, 10, 0.8, BLUE]]);
      // --- dérangeant : une main immense tient le haut de l'échelle, ses doigts pianotent ---
      ctx.globalAlpha = 0.9;
      for (let i = 0; i < 4; i++) { const fx = 1118 + i * 44, tap = live ? 10 * Math.max(0, Math.sin(t * 2.2 - i * 0.7)) : 0, len = 86 + (i === 1 || i === 2 ? 16 : 0) - tap;
        K.shape(ctx, r, [[fx - 17, 70], [fx + 17, 70], [fx + 19, 78 + len * 0.55], [fx + 12, 78 + len], [fx - 12, 78 + len], [fx - 19, 78 + len * 0.55]], FLESH, 4);
        K.line(ctx, r, [[fx - 10, 78 + len * 0.5], [fx + 10, 78 + len * 0.5]], 2, INK, 1); K.shape(ctx, r, [[fx - 9, 78 + len - 20], [fx + 9, 78 + len - 20], [fx + 8, 78 + len - 4], [fx - 8, 78 + len - 4]], CREAM, 2); }
      // une chaussure tombe de là-haut, de temps en temps
      if (live) { const ph = (t % 6.5) / 6.5; if (ph < 0.45) { const u = ph / 0.45, x = 1210 - 640 * u + 60 * Math.sin(u * 9), y = 120 + 900 * u * u; ctx.globalAlpha = 0.85; ctx.save(); ctx.translate(x, y); ctx.rotate(u * 14); K.shape(ctx, r, [[-20, -22], [-2, -22], [0, -4], [24, 2], [26, 14], [-20, 14]], INK, 3); ctx.restore(); } }
      // un œil s'ouvre dans un nuage, puis dans les blés
      { const op = live ? ((t % 5) < 1.6 ? 1 : 0.1) : 1, op2 = live ? (((t + 2.5) % 7) < 1.2 ? 1 : 0.1) : 0.1; ctx.globalAlpha = 0.8; K.almond(ctx, r, 1296, 640, 26, 14, RED, 0, 1, op); K.almond(ctx, r, 372, 952, 20, 11, RED, 0, 1, op2); }
      // --- complotiste : une roue d'yeux plane comme une soucoupe et aspire un épi ---
      { const sx = 300 + (live ? 50 * Math.sin(t * 0.5) : 0), sy = 748 + (live ? 8 * Math.sin(t * 1.3) : 0); ctx.globalAlpha = 0.8;
        ctx.save(); ctx.globalAlpha = 0.28; K.shape(ctx, r, [[sx - 22, sy + 16], [sx + 22, sy + 16], [sx + 60, sy + 250], [sx - 60, sy + 250]], YELLOW, 0); ctx.restore();
        for (let k = 0; k < 6; k++) { const yy = sy + 40 + ((k * 40 + (live ? t * 60 : 0)) % 210); K.line(ctx, r, [[sx - 8 - (yy - sy) * 0.12, yy], [sx + 8 + (yy - sy) * 0.12, yy]], 2, INK, 1); }
        { const u = live ? (t % 4) / 4 : 0.5, ey = sy + 230 - 190 * u; ctx.save(); ctx.translate(sx, ey); ctx.rotate(u * 5); K.line(ctx, r, [[0, 22], [0, -14]], 2.5, INK, 0.5); K.shape(ctx, r, [[0, -14], [-8, -26], [-1, -30]], YELLOW, 2); K.shape(ctx, r, [[0, -14], [8, -26], [1, -30]], YELLOW, 2); ctx.restore(); }
        K.ring(ctx, r, sx, sy, 78, 22, 50, 9, YELLOW, 4); K.blob(ctx, r, sx, sy - 14, 30, 18, CREAM, 4);
        for (let k = 0; k < 5; k++) K.almond(ctx, r, sx - 56 + k * 28, sy + 2 + (k % 2) * 3, 8, 5, RED, 0, 0, live ? ((t * 2 + k) % 5 < 4 ? 1 : 0.1) : 1); }
      // un ange passe en laissant deux traînées
      { const ax = live ? 1900 - ((t * 90) % 2300) : 1380, ay = 190 + (live ? 10 * Math.sin(t * 2) : 0); ctx.globalAlpha = 0.55;
        K.line(ctx, r, [[ax + 20, ay - 7], [ax + 560, ay - 16]], 5, CREAM, 2); K.line(ctx, r, [[ax + 20, ay + 7], [ax + 560, ay + 2]], 5, CREAM, 2);
        K.line(ctx, r, [[ax + 20, ay - 12], [ax + 560, ay - 21]], 1.5, INK, 1.5); K.line(ctx, r, [[ax + 20, ay + 12], [ax + 560, ay + 7]], 1.5, INK, 1.5);
        ctx.globalAlpha = 0.85; K.shape(ctx, r, [[ax - 26, ay], [ax, ay - 9], [ax + 22, ay], [ax, ay + 9]], BLUE, 3); K.shape(ctx, r, [[ax - 2, ay - 6], [ax + 16, ay - 30], [ax + 24, ay - 8]], CREAM, 3); K.shape(ctx, r, [[ax - 2, ay + 6], [ax + 16, ay + 30], [ax + 24, ay + 8]], CREAM, 3); K.blob(ctx, r, ax - 26, ay, 8, 8, CREAM, 3); }
      // la ficelle rouge du Complotiste : punaises, fils, notes dans la marge
      { ctx.globalAlpha = 0.9; const sw = live ? 4 * Math.sin(t * 1.6) : 0; const pins = [[1668, 812], [1560, 300], [1206, 196], [392, 742]];
        const str = (a, b, sag) => { const p = []; for (let k = 0; k <= 8; k++) { const u = k / 8; p.push([a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u + (sag + sw) * Math.sin(u * Math.PI)]); } K.line(ctx, r, p, 2.2, RED, 0.8); };
        str(pins[0], pins[1], 26); str(pins[1], pins[2], 18); str(pins[2], pins[3], 40);
        pins.forEach(p => { K.blob(ctx, r, p[0], p[1], 7, 7, RED, 2.5); });
        const note = (txt, x, y, rot) => { ctx.save(); ctx.translate(x, y); ctx.rotate(rot); ctx.font = 'italic 22px ' + SERIF; ctx.fillStyle = RED; ctx.textAlign = 'left'; ctx.fillText(txt, 0, 0); ctx.restore(); };
        note('ils fabriquent les nuages', 1500, 356, -0.06); K.line(ctx, r, K.ellipsePts(1560, 258, 150, 62, 22), 2, RED, 3);
        note('qui tient l\'échelle ?', 1296, 150, 0.05); note('ça n\'aspire pas que le blé', 100, 706, -0.05); note('13 barreaux. toujours 13.', 890, 986, -0.03); }
      // chaussures laissées sur les barreaux
      ctx.globalAlpha = 0.7;
      [[668, 868, 0.5], [842, 610, -0.4], [1012, 366, 0.7]].forEach(sh => { ctx.save(); ctx.translate(sh[0], sh[1]); ctx.rotate(sh[2]); K.shape(ctx, r, [[-20, -22], [-2, -22], [0, -4], [24, 2], [26, 14], [-20, 14]], sh[2] > 0.6 ? RED : INK, 3); K.line(ctx, r, [[-20, 8], [26, 8]], 2, CREAM, 0.5); ctx.restore(); });
      // blés au pied de l'échelle, qui ondulent
      ctx.globalAlpha = 0.75;
      for (let i = 0; i < 46; i++) { const x = 100 + i * 38 + rl() * 20, h = 60 + rl() * 70, lean = (rl() - 0.5) * 30 + (live ? 16 * Math.sin(t * 1.7 + x * 0.006) : 0); if (x > 420 && x < 640) continue; K.line(ctx, r, [[x, 1006], [x + lean * 0.4, 1006 - h * 0.6], [x + lean, 1006 - h]], 2.5, INK, 1); for (let k = 0; k < 4; k++) { const yy = 1006 - h + k * 11, xx = x + lean * (1 - k * 0.12); K.shape(ctx, r, [[xx, yy], [xx - 9, yy - 12], [xx - 2, yy - 16]], YELLOW, 2); K.shape(ctx, r, [[xx, yy], [xx + 9, yy - 12], [xx + 2, yy - 16]], YELLOW, 2); } }
    }
    ctx.restore(); ctx.globalAlpha = 1;
  }

  // ---------- maquette : carte du chapitre ----------
  window.drawMapMock = function (ctx, paperImg, time) {
    const Wd = 1920, Hd = 1080, U = window.inkUI, live = time !== undefined, T = live ? Math.floor(time * 12) / 12 : 0;
    if (paperImg) ctx.drawImage(paperImg, 0, 0, Wd, Hd);
    const r = K.rnd(301 + 977 * (live ? Math.floor(time * 5) % 3 : 0));
    K.shape(ctx, r, [[-10, -10], [1930, -10], [1930, 74], [-10, 74]], CREAM, 6);
    text(ctx, 'CHAPITRE 1  ·  L\'ÉCHELLE', 40, 36, 24, { align: 'left', spacing: 3 });
    glyph(ctx, 'oeil', 990, 34, 0.5, 133); text(ctx, 'CORRUPTION', 1028, 36, 20, { align: 'left', spacing: 2 }); U.hpBar(ctx, 1250, 22, 230, 26, 0.3, '3 / 10', 135);
    ['CARTE', 'DECK', 'MENU'].forEach((l, i) => { const x = 1560 + i * 118; K.shape(ctx, r, [[x, 14], [x + 104, 14], [x + 104, 58], [x, 58]], i === 0 ? YELLOW : CREAM, 4); text(ctx, l, x + 52, 37, 18, { spacing: 2 }); });
    // cadre de tarot autour de la carte
    K.shape(ctx, r, [[60, 110], [1860, 110], [1860, 1030], [60, 1030]], null, 8); K.shape(ctx, r, [[80, 130], [1840, 130], [1840, 1010], [80, 1010]], null, 3);
    mapBackdrop(ctx, 'echelle', time);
    // étapes : colonnes de gauche (départ) à droite (gardien)
    const cols = [[['depart', 560]], [['combat', 380], ['combat', 720]], [['inconnu', 300], ['combat', 540], ['hotel', 800]], [['elite', 400], ['inconnu', 700]], [['hotel', 320], ['combat', 560], ['inconnu', 820]], [['boss', 560]]];
    const X = i => 220 + i * 296, pos = (i, j) => [X(i), cols[i][j][1] + 20];
    const links = [[0, 0, 1, 0], [0, 0, 1, 1], [1, 0, 2, 0], [1, 0, 2, 1], [1, 1, 2, 1], [1, 1, 2, 2], [2, 0, 3, 0], [2, 1, 3, 0], [2, 1, 3, 1], [2, 2, 3, 1], [3, 0, 4, 0], [3, 0, 4, 1], [3, 1, 4, 1], [3, 1, 4, 2], [4, 0, 5, 0], [4, 1, 5, 0], [4, 2, 5, 0]];
    const done = { '0,0,1,0': 1 }, open = { '1,0,2,0': 1, '1,0,2,1': 1 };
    links.forEach(l => { const a = pos(l[0], l[1]), b = pos(l[2], l[3]), key = l.join(','), n = Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 26);
      for (let k = 2; k < n - 1; k++) { const u = k / n, x = a[0] + (b[0] - a[0]) * u, y = a[1] + (b[1] - a[1]) * u + 10 * Math.sin(u * Math.PI);
        if (done[key]) K.blob(ctx, r, x, y, 7, 7, RED, 3); else if (open[key]) { const on = live ? ((k - Math.floor(T * 6)) % 4 + 4) % 4 === 0 : false; K.blob(ctx, r, x, y, on ? 9 : 6, on ? 9 : 6, on ? RED : YELLOW, 3); } else K.blob(ctx, r, x, y, 3.5, 3.5, INK, 0); } });
    const names = { depart: ['fleche', 'DÉPART'], combat: ['epee', 'COMBAT'], inconnu: ['inconnu', 'MYSTÈRE'], hotel: ['coeur', 'CAROLE HOTEL'], elite: ['crane', 'ÉLITE'], boss: ['couronne', 'GARDIEN'] };
    cols.forEach((c, i) => c.forEach((nd, j) => { const p = pos(i, j), big = nd[0] === 'boss', rad = big ? 74 : 50, here = i === 1 && j === 0, can = i === 2 && j < 2, past = i === 0;
      if (can) { ctx.save(); ctx.translate(p[0], p[1]); ctx.rotate(T * 0.5); const pu = 4 * Math.sin(T * 3 + j * 2); K.rays(ctx, r, 0, 0, rad + 4, rad + 22 + pu, rad + 30 + pu, 18, YELLOW, YELLOW, 2.5); ctx.restore(); }
      K.blob(ctx, r, p[0], p[1], rad, rad, here ? YELLOW : (big ? RED : CREAM), 7);
      if (nd[0] === 'boss') K.almond(ctx, r, p[0], p[1], 52, 30, RED, 0, 1, live && (T % 3.2) > 3.0 ? 0.1 : 1); else glyph(ctx, names[nd[0]][0], p[0], p[1], big ? 1.0 : 0.66, 310 + i * 7 + j);
      if (past) K.line(ctx, r, [[p[0] - 30, p[1] + 26], [p[0] + 30, p[1] - 26]], 6, RED, 2);
      { const ly = p[1] + rad + (can ? 50 : 28), lbl = names[nd[0]][1]; ctx.save(); ctx.font = 'bold 17px ' + SERIF; try { ctx.letterSpacing = '2px'; } catch (e) {} const lw2 = ctx.measureText(lbl).width / 2 + 14; ctx.restore();
        K.shape(ctx, K.rnd(330 + i * 7 + j), [[p[0] - lw2, ly - 15], [p[0] + lw2, ly - 15], [p[0] + lw2, ly + 15], [p[0] - lw2, ly + 15]], CREAM, 3);
        text(ctx, lbl, p[0], ly + 1, 17, { spacing: 2 }); }
      if (here) { const one = document.createElement('canvas'); one.width = 512; one.height = 800; ['rat', 'crapaud', 'hibou', 'serpent'].forEach((n, k) => { window.drawCard(n, one.getContext('2d'), 'idle', 0.3, 0, 0); ctx.save(); ctx.translate(p[0] - 66 + k * 44, p[1] - 118 + (live ? 5 * Math.sin(T * 2.4 + k * 1.3) : 0)); ctx.rotate((k - 1.5) * 0.08); ctx.drawImage(one, -26, -40, 52, 81); ctx.restore(); }); }
    }));
    // zone secrète : une étape hors du chemin, sombre, reliée par des tirets à peine visibles
    { const a = pos(4, 2), q = [1668, 876], n = 9; for (let k = 2; k < n - 1; k++) { const u = k / n, x = a[0] + (q[0] - a[0]) * u, y = a[1] + (q[1] - a[1]) * u - 14 * Math.sin(u * Math.PI); K.line(ctx, r, [[x - 7, y - 1], [x + 7, y + 1]], 3, '#45424d', 1); }
      K.blob(ctx, r, q[0], q[1], 52, 52, '#45424d', 7);
      K.shape(ctx, r, [[q[0], q[1] - 34], [q[0] + 36, q[1] + 24], [q[0] - 36, q[1] + 24]], YELLOW, 4); K.almond(ctx, r, q[0], q[1] + 4, 17, 10, RED, 0, 1);
      const lbl = 'LA FABRIQUE DE NUAGES'; ctx.save(); ctx.font = 'bold 17px ' + SERIF; try { ctx.letterSpacing = '2px'; } catch (e) {} const lw2 = ctx.measureText(lbl).width / 2 + 14; ctx.restore();
      K.shape(ctx, K.rnd(377), [[q[0] - lw2, q[1] + 65], [q[0] + lw2, q[1] + 65], [q[0] + lw2, q[1] + 95], [q[0] - lw2, q[1] + 95]], '#45424d', 3); text(ctx, lbl, q[0], q[1] + 81, 17, { spacing: 2, color: CREAM });
      text(ctx, 'zone secrète', q[0], q[1] + 114, 16, { plain: 1 }); }
    // vote du chemin
    K.shape(ctx, r, [[112, 156], [700, 156], [700, 238], [112, 238]], CREAM, 6);
    text(ctx, 'CHOISISSEZ LE CHEMIN', 406, 182, 22, { spacing: 4 }); text(ctx, 'Chacun vote. En cas d\'égalité, le sort décide.   Votes : 2 / 4', 406, 215, 18, { plain: 1 });
  };
})();
