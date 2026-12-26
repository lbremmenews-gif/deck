// « Les trois yeux de Melchisédech » : les maquettes de la refonte du possédé (13 décembre ; la première version, « Finis ton assiette »,
// a été refusée par Loïc : « trop complexe, je veux quelque chose de plus simple et plus impactant »). Même main que la page noire
// (ombrekit.js), qu'on réutilise pour la feuille. window.YEUX.mocks : nom -> fonction qui rend un canvas 1920 x 1080.
// Les images (médaillons des héros, captures) arrivent dans window.__img.
(function () {
  const K = window.inkKit, TAU = Math.PI * 2, O = window.OMBRE;
  const CREAM = '#efe4c8', RED = '#c2412b', OCHRE = '#e0ac35', NIGHT = '#17141d', BLOOD = '#8a281d', DIM = '#b9ac8f', INK = '#2a2433';
  const SERIF = '"Serif", Georgia, serif', SERIFB = '"SerifB", Georgia, serif', TITRE = '"Titre", Georgia, serif', FRAK = '"Frak", Georgia, serif';
  const IMG = n => window.__img[n];
  const mk = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; if (draw) draw(c.getContext('2d')); return c; };
  const sh = (x, r, pts, fill, lw, col, amp) => { K.wobblyPath(x, pts, r, amp === undefined ? 2 : amp, true); if (fill) { x.fillStyle = fill; x.fill(); } if (lw) { x.lineWidth = lw; x.strokeStyle = col || CREAM; x.lineJoin = 'round'; x.lineCap = 'round'; x.stroke(); } };
  const bl = (x, r, cx, cy, rx, ry, fill, lw, col) => sh(x, r, K.ellipsePts(cx, cy, rx, ry, 30), fill, lw, col);
  const ln = (x, r, pts, lw, col, amp) => K.line(x, r, pts, lw, col || CREAM, amp === undefined ? 1.5 : amp);
  const rect = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];
  function text(x, s, cx, cy, size, color, o) {
    o = o || {}; x.save(); x.fillStyle = color || CREAM; x.textAlign = o.align || 'center'; x.textBaseline = 'middle';
    let z = size; const fam = o.font || (o.plain || o.italic ? SERIF : SERIFB); const f = () => (o.italic ? 'italic ' : '') + z + 'px ' + fam;
    x.font = f(); try { x.letterSpacing = (o.spacing || 0) + 'px'; } catch (e) {}
    if (o.max) while (x.measureText(s).width > o.max && z > 8) { z--; x.font = f(); }
    x.fillText(s, cx, cy); x.restore();
  }
  // texte en paragraphe ; align 'left' ou 'center' ; renvoie la hauteur écrite
  function wrap(x, s, x0, y0, w, size, lh, color, o) {
    o = o || {}; x.save(); x.font = (o.italic ? 'italic ' : '') + size + 'px ' + (o.font || (o.bold ? SERIFB : SERIF)); x.fillStyle = color || CREAM; x.textBaseline = 'top';
    x.textAlign = o.align === 'center' ? 'center' : 'left';
    const lines = []; let cur = '';
    (s || '').split(' ').forEach(wd => { const t = cur ? cur + ' ' + wd : wd; if (x.measureText(t).width > w && cur) { lines.push(cur); cur = wd; } else cur = t; }); if (cur) lines.push(cur);
    lines.forEach((l, i) => x.fillText(l, o.align === 'center' ? x0 + w / 2 : x0, y0 + i * lh)); x.restore(); return lines.length * lh;
  }
  function eye(x, r, cx, cy, w, o) {
    o = o || {}; const h = w * 0.56;
    const top = [], bot = []; for (let k = 0; k <= 10; k++) { const t = k / 10, a = Math.PI * t; top.push([cx - w + 2 * w * t, cy - Math.sin(a) * h]); bot.push([cx + w - 2 * w * t, cy + Math.sin(a) * h * 0.86]); }
    sh(x, r, top.concat(bot.slice(1, -1)), o.white || CREAM, 0, null, 1);
    bl(x, r, cx + (o.look || 0) * h * 0.3, cy, h * 0.74, h * 0.8, o.iris || RED, 0);
    sh(x, r, [[cx + (o.look || 0) * h * 0.3, cy - h * 0.66], [cx + (o.look || 0) * h * 0.3 + h * 0.2, cy], [cx + (o.look || 0) * h * 0.3, cy + h * 0.66], [cx + (o.look || 0) * h * 0.3 - h * 0.2, cy]], NIGHT, 0, null, 0.6);
    K.wobblyPath(x, top.concat(bot.slice(1, -1)), r, 1, true); x.lineWidth = o.lw || Math.max(3, w * 0.085); x.strokeStyle = o.line || NIGHT; x.lineJoin = 'round'; x.stroke();
  }

  // ---------- un sceau de cire (comme ceux de la page noire)
  function seal(seed, art, size) {
    return mk(220, 220, x => {
      const r = K.rnd(seed), pts = []; for (let k = 0; k < 22; k++) { const a = TAU * k / 22, rr = 92 + (r() - 0.5) * 16 + (k % 5 === 0 ? 8 : 0); pts.push([110 + Math.cos(a) * rr, 112 + Math.sin(a) * rr]); }
      x.save(); x.globalAlpha = 0.55; x.filter = 'blur(6px)'; sh(x, r, pts.map(q => [q[0] + 4, q[1] + 8]), '#000', 0); x.restore();
      sh(x, r, pts, BLOOD, 0);
      x.save(); K.wobblyPath(x, pts, r, 2, true); x.clip();
      const g = x.createRadialGradient(84, 78, 10, 110, 112, 112); g.addColorStop(0, 'rgba(226,96,70,0.95)'); g.addColorStop(0.55, 'rgba(176,52,38,0.6)'); g.addColorStop(1, 'rgba(90,20,16,0)'); x.fillStyle = g; x.fillRect(0, 0, 220, 220);
      x.restore();
      sh(x, r, pts, null, 5, '#2a0c0a');
      x.save(); x.globalAlpha = 0.55; bl(x, r, 110, 112, 74, 74, null, 2.5, '#f2b8a0'); x.restore();
      x.save(); x.globalAlpha = 0.35; ln(x, r, [[58, 62], [78, 46], [104, 38]], 5, '#ffd9c8', 0.8); x.restore();
      x.save(); x.translate(110, 112); art(x, r); x.restore();
    });
  }
  // ---------- une bulle de murmure, à l'encre rouge (la tête est à (tx, ty))
  function whisper(x, r, x0, y0, w, h, tx, ty, lines) {
    const pts = rect(x0, y0, x0 + w, y0 + h);
    x.save(); x.globalAlpha = 0.5; x.filter = 'blur(6px)'; sh(x, r, pts.map(q => [q[0] + 5, q[1] + 8]), '#000', 0); x.restore();
    const bx = Math.max(x0 + 40, Math.min(x0 + w - 40, tx));
    const tail = ty < y0 ? [[bx - 18, y0 + 2], [tx, ty], [bx + 18, y0 + 2]] : [[bx - 18, y0 + h - 2], [tx, ty], [bx + 18, y0 + h - 2]];
    sh(x, r, tail, BLOOD, 4, CREAM, 0.8); sh(x, r, pts, BLOOD, 4, CREAM, 1.5); sh(x, r, tail.map((q, i) => i === 1 ? [q[0], q[1] + (ty < y0 ? 6 : -6)] : [q[0], q[1] + (ty < y0 ? 5 : -5)]), BLOOD, 0, null, 0.5);
    x.save(); K.wobblyPath(x, pts, r, 1.5, true); x.clip(); const g = x.createLinearGradient(0, y0, 0, y0 + h); g.addColorStop(0, 'rgba(255,170,140,0.18)'); g.addColorStop(1, 'rgba(0,0,0,0.12)'); x.fillStyle = g; x.fillRect(x0, y0, w, h); x.restore();
    eye(x, r, x0 + 40, y0 + h / 2, 20, { line: CREAM, lw: 2.5, white: '#e9dcc0' });
    lines.forEach((l, i) => text(x, l[0], x0 + 78, y0 + h / 2 + (i - (lines.length - 1) / 2) * 30, l[1] || 22, CREAM, { align: 'left', italic: 1, max: w - 96 }));
  }


  // ---------- un œil fermé (la paupière en arc, les cils vers le bas) ; scar : recousu, perdu pour toujours
  function closedEye(x, r, cx, cy, w, o) {
    o = o || {}; const h = w * 0.36, pts = [];
    for (let k = 0; k <= 12; k++) { const t = k / 12; pts.push([cx - w + 2 * w * t, cy + Math.sin(Math.PI * t) * h]); }
    ln(x, r, pts, o.lw || Math.max(3, w * 0.09), o.line || CREAM, 1.2);
    for (let k = 2; k <= 10; k += 2) { const t = k / 12, px = cx - w + 2 * w * t, py = cy + Math.sin(Math.PI * t) * h, dx = (t - 0.5) * 0.9; ln(x, r, [[px, py + 2], [px + dx * w * 0.25, py + w * 0.26]], Math.max(2, w * 0.05), o.line || CREAM, 0.6); }
    if (o.scar) {
      ln(x, r, [[cx - w * 0.9, cy - w * 0.62], [cx + w * 0.86, cy + w * 0.66]], Math.max(4, w * 0.11), BLOOD, 1.4);
      for (let k = 1; k <= 5; k++) { const t = k / 6, px = cx - w * 0.9 + w * 1.76 * t, py = cy - w * 0.62 + w * 1.28 * t; ln(x, r, [[px - w * 0.13, py + w * 0.1], [px + w * 0.13, py - w * 0.1]], Math.max(2.5, w * 0.055), '#e8c9b8', 0.4); }
      x.save(); x.globalAlpha = 0.85; sh(x, r, K.ellipsePts(cx + w * 0.2, cy + w * 0.6, w * 0.07, w * 0.14, 10), BLOOD, 0, null, 0.6); x.restore();
    }
  }
  // ---------- une porte en arc (« Déplacer la Porte », 13 décembre au soir) ; ajar : entrouverte, la lumière passe ; strike : barrée (déjà faite)
  function door(x, r, cx, cy, w, h, o) {
    o = o || {}; const x0 = cx - w / 2, x1 = cx + w / 2, y0 = cy - h / 2, y1 = cy + h / 2, ya = y0 + w / 2, line = o.line || CREAM;
    const pts = [[x0, y1], [x0, ya]]; for (let k = 1; k < 12; k++) { const a = Math.PI + Math.PI * k / 12; pts.push([cx + Math.cos(a) * w / 2, ya + Math.sin(a) * w / 2]); } pts.push([x1, ya], [x1, y1]);
    const lw = o.lw || Math.max(2.4, w * 0.075);
    if (o.ajar) {
      sh(x, r, pts, null, 0); x.save(); K.wobblyPath(x, pts, r, 1, true); x.clip();
      const g = x.createLinearGradient(x0, 0, x1, 0); g.addColorStop(0, '#f6e7b8'); g.addColorStop(1, OCHRE); x.fillStyle = g; x.fillRect(x0 - 4, y0 - 4, w + 8, h + 8);
      const lx = x0 + w * 0.64; x.fillStyle = o.fill || INK; x.beginPath(); x.moveTo(x0 - 4, y0 - 4); x.lineTo(lx, y0 - 4); x.lineTo(lx, y1 + 4); x.lineTo(x0 - 4, y1 + 4); x.fill();
      x.restore();
      ln(x, r, [[x0 + w * 0.64, ya - w * 0.36], [x0 + w * 0.64, y1]], lw * 0.8, line, 0.6);
      bl(x, r, x0 + w * 0.5, cy + h * 0.06, Math.max(1.6, w * 0.05), Math.max(1.6, w * 0.05), line, 0);
      for (let k = 0; k < 3; k++) ln(x, r, [[x1 + w * 0.12, cy - h * 0.22 + k * h * 0.2], [x1 + w * 0.42, cy - h * 0.3 + k * h * 0.26]], Math.max(1.6, lw * 0.6), 'rgba(224,172,53,0.85)', 0.5);
    } else {
      sh(x, r, pts, o.fill || NIGHT, 0);
      ln(x, r, [[cx, ya - w * 0.3], [cx, y1 - 2]], Math.max(1.4, lw * 0.5), line, 0.5);
      bl(x, r, cx + w * 0.16, cy + h * 0.06, Math.max(1.6, w * 0.05), Math.max(1.6, w * 0.05), line, 0);
    }
    sh(x, r, pts, null, lw, line, 1);
    ln(x, r, [[x0 - w * 0.22, y1 + lw * 0.4], [x1 + w * 0.22, y1 + lw * 0.4]], lw, line, 0.8);
    if (o.strike) ln(x, r, [[x0 - w * 0.18, y0 + h * 0.06], [x1 + w * 0.18, y1 - h * 0.04]], Math.max(3, lw * 1.2), RED, 1);
  }
  // un halo qui bat derrière l'œil prêt
  function halo(x, cx, cy, R, col) {
    const g = x.createRadialGradient(cx, cy, R * 0.15, cx, cy, R); g.addColorStop(0, col || 'rgba(224,172,53,0.55)'); g.addColorStop(1, 'rgba(224,172,53,0)');
    x.fillStyle = g; x.beginPath(); x.arc(cx, cy, R, 0, TAU); x.fill();
  }
  function rays(x, r, cx, cy, r0, r1, n, col, lw) { for (let k = 0; k < n; k++) { const a = TAU * k / n + 0.2; ln(x, r, [[cx + Math.cos(a) * r0, cy + Math.sin(a) * r0], [cx + Math.cos(a) * r1, cy + Math.sin(a) * r1]], lw || 3, col || OCHRE, 0.5); } }

  // ===================== (a) la page noire du possédé : ses trois yeux, et le murmure
  const YEUX = [
    ['L\'Œil qui frappe', 'EN COMBAT', 'Ce tour-ci, les anges font double dégâts au héros de ton choix. Toi compris, si ça t\'arrange.', 'pret', 1],
    ['L\'Œil qui réveille', 'EN COMBAT', 'Un ange blessé, au choix, regagne la moitié de la vie qu\'il a perdue.', 'ferme'],
    ['L\'Œil qui piège', 'SUR LA CARTE', 'Une case voisine devient un piège : un ange majeur, ou un mystère gâché. La table voit l\'ancienne case.', 'perdu'],
  ];
  const ETAT = { pret: ['PRÊT', OCHRE, 'à ouvrir quand tu veux'], ferme: ['DÉJÀ OUVERT', DIM, 'revient à l\'étage suivant'], perdu: ['PERDU', '#d98a76', 'pour toujours'] };
  function mockPage() {
    return mk(1920, 1080, x => {
      const r = K.rnd(5);
      if (IMG('fond_combat')) { x.drawImage(IMG('fond_combat'), 0, 0, 1920, 1080); x.fillStyle = 'rgba(23,20,29,0.80)'; x.fillRect(0, 0, 1920, 1080); }
      else { x.fillStyle = '#cfc4a8'; x.fillRect(0, 0, 1920, 1080); x.fillStyle = 'rgba(29,26,35,0.78)'; x.fillRect(0, 0, 1920, 1080); }
      x.drawImage(O.pieces.ombre_page(), 210, 80);
      const X = v => 960 + v, Y = v => 540 + v;
      text(x, 'ONGLET', X(-34), Y(-350), 30, CREAM, { spacing: 7, align: 'right' }); text(x, 'SOMBRE', X(34), Y(-353), 30, CREAM, { spacing: 7, align: 'left' });
      text(x, 'Toi seul vois', X(-34), Y(-316), 16, DIM, { italic: 1, align: 'right' }); text(x, 'cette page.', X(34), Y(-319), 16, DIM, { italic: 1, align: 'left' });
      // ---- page de gauche : les trois yeux
      text(x, 'TES TROIS YEUX', X(-680), Y(-270), 15, RED, { spacing: 4, align: 'left' });
      text(x, 'chacun une fois par étage', X(-70), Y(-270), 14, DIM, { italic: 1, align: 'right' });
      YEUX.forEach((e, i) => {
        const cy = -168 + i * 150, ex = X(-604), ey = Y(cy + 6), st = ETAT[e[3]];
        if (e[3] === 'pret') { halo(x, ex, ey, 92); rays(x, K.rnd(60 + i), ex, ey, 70, 90, 14, 'rgba(224,172,53,0.7)', 3); eye(x, K.rnd(50 + i), ex, ey, 54, { line: CREAM, lw: 5, white: '#efe4c8' }); }
        else closedEye(x, K.rnd(50 + i), ex, ey - 6, 50, { line: e[3] === 'perdu' ? '#8f8276' : DIM, scar: e[3] === 'perdu' });
        if (e[4]) { x.save(); x.globalAlpha = 0.95; bl(x, K.rnd(40 + i), ex, ey, 78, 78, null, 4, RED); x.restore(); }
        const dim = e[3] !== 'pret';
        text(x, e[0], X(-520), Y(cy - 40), 24, dim ? DIM : CREAM, { align: 'left' });
        text(x, st[0], X(-70), Y(cy - 40), 13, st[1], { align: 'right', spacing: 2 });
        text(x, e[1], X(-520), Y(cy - 13), 11, dim ? DIM : STEELC, { align: 'left', spacing: 2 });
        text(x, st[2], X(-70), Y(cy - 13), 12, DIM, { align: 'right', italic: 1 });
        wrap(x, e[2], X(-520), Y(cy + 2), 450, 16, 22, dim ? DIM : CREAM);
      });
      x.drawImage(O.pieces.ombre_filet(), X(-690), Y(258), 640, 20);
      wrap(x, 'À la Porte, un œil qui n\'a pas servi se referme pour rien. Au nouvel étage, ceux qui te restent se rouvrent.', X(-680), Y(290), 610, 16, 23, DIM, { italic: 1 });
      // ---- page de droite : le murmure, et ce que sait la table
      text(x, 'LE MURMURE', X(60), Y(-270), 15, RED, { spacing: 4, align: 'left' });
      text(x, 'il te souffle le bon moment', X(680), Y(-270), 14, DIM, { italic: 1, align: 'right' });
      whisper(x, K.rnd(9), X(70), Y(-236), 610, 116, X(46), Y(-92), [['Maintenant. L\'Œil qui frappe sur le Crapaud :', 21], ['les anges vont lui faire 14, et 28 avec l\'œil.', 21], ['Il n\'a que 22 PV.', 21]]);
      text(x, 'CE QUE SAIT LA TABLE', X(60), Y(-62), 15, RED, { spacing: 4, align: 'left' });
      const RULES = [
        'Toute la table voit l\'œil s\'ouvrir, et ce qu\'il fait.',
        'Personne ne sait qui l\'a voulu.',
        'Si on te démasque, Melchisédech perd un œil pour toujours.',
        'Au dernier combat, il ouvre une dernière fois ceux qui lui restent.',
      ];
      RULES.forEach((t, i) => {
        const yy = Y(-20 + i * 58);
        eye(x, K.rnd(70 + i), X(84), yy + 12, 14, { line: CREAM, lw: 2, white: '#e9dcc0' });
        wrap(x, t, X(114), yy, 560, 18, 25, i === 1 ? OCHRE : CREAM, { bold: i === 1 });
      });
      text(x, 'Aide assez pour qu\'on te croie. Ouvre les yeux quand ça fait mal.', X(370), Y(272), 16, DIM, { italic: 1 });
      // fermer
      sh(x, r, rect(X(-100), Y(374), X(100), Y(438)), CREAM, 5, NIGHT); text(x, 'FERMER', X(0), Y(407), 20, NIGHT, { spacing: 3 });
    });
  }
  const STEELC = '#9fb0c4';

  // ===================== (b) ce que voit toute la table : l'Œil qui frappe s'ouvre sur le Crapaud
  function mockFrappe() {
    return mk(1920, 1080, x => {
      const r = K.rnd(29);
      if (IMG('fond_combat')) x.drawImage(IMG('fond_combat'), 0, 0, 1920, 1080);
      x.save(); x.globalAlpha = 0.22; x.fillStyle = BLOOD; x.fillRect(0, 0, 1920, 1080); x.restore();
      const v = x.createRadialGradient(150, 560, 160, 150, 560, 1500); v.addColorStop(0, 'rgba(0,0,0,0)'); v.addColorStop(1, 'rgba(30,0,0,0.55)'); x.fillStyle = v; x.fillRect(0, 0, 1920, 1080);
      // l'œil de Melchisédech s'ouvre dans le ciel, au-dessus de la table, et regarde le Crapaud
      const ex = 560, ey = 236;
      halo(x, ex, ey, 190, 'rgba(194,65,43,0.55)');
      rays(x, K.rnd(31), ex, ey, 120, 170, 18, 'rgba(239,228,200,0.75)', 4);
      eye(x, r, ex, ey, 96, { line: NIGHT, lw: 7, white: CREAM, look: -1 });
      // son regard tombe sur le Crapaud : un faisceau rouge
      x.save(); x.globalAlpha = 0.28; sh(x, K.rnd(33), [[ex - 70, ey + 40], [ex + 10, ey + 50], [228, 700], [50, 700]], RED, 0, null, 3); x.restore();
      x.save(); x.setLineDash([20, 12]); ln(x, K.rnd(34), [[ex - 40, ey + 54], [300, 420]], 6, RED, 1); x.restore();
      // la cible : le Crapaud, cerclé de rouge, avec la pastille de l'état et le « × 2 »
      x.save(); x.globalAlpha = 0.95; sh(x, K.rnd(35), rect(46, 414, 234, 700), null, 8, RED, 3); x.restore();
      bl(x, K.rnd(36), 232, 418, 44, 44, RED, 5, NIGHT); text(x, '×2', 232, 420, 34, CREAM);
      bl(x, K.rnd(37), 140, 742, 22, 22, NIGHT, 3, RED); eye(x, K.rnd(38), 140, 742, 13, { line: CREAM, lw: 2, white: CREAM });
      // le bandeau que tout le monde lit
      sh(x, r, rect(700, 70, 1520, 186), CREAM, 4, NIGHT, 1.5);
      text(x, 'L\'ŒIL QUI FRAPPE', 1110, 104, 28, RED, { spacing: 5 });
      text(x, 'Ce tour-ci, les anges font double dégâts au Crapaud.', 1110, 140, 22, NIGHT, { max: 780 });
      text(x, 'Quelqu\'un, à cette table, l\'a voulu.', 1110, 168, 20, NIGHT, { italic: 1, max: 780 });
    });
  }

  // ===================== les pièces pour Unity (Resources/Ui, fond transparent) : node yeux.js <maquettes> [échelle] <Resources/Ui>
  // oeil_pret / oeil_ferme / oeil_perdu / oeil_vise (180) : les trois états d'un œil sur la page noire, et l'anneau rouge de l'œil soufflé ;
  // oeil_puce (48) : la puce des lignes « ce que sait la table » ; oeil_barre_<ouvert|ferme|perdu> (72) : les yeux de la barre du haut, sur un rond de nuit ;
  // etat_mauvais_oeil (128) : la pastille de l'état ; oeil_ciel_rouge / oeil_ciel_or (420 x 300) : l'œil qui s'ouvre dans le ciel du combat ;
  // oeil_murmure (660 x 150) : la bulle rouge du murmure, sans texte ; porte_prete / porte_faite (180) : « Déplacer la Porte » sur la page noire ;
  // porte_barre / porte_barre_faite (72) : la même sur un rond de nuit (bouton de la carte, ligne vue de toute la table).
  const PIECES = {
    oeil_pret: () => mk(180, 180, x => { halo(x, 90, 90, 86); rays(x, K.rnd(60), 90, 90, 64, 82, 14, 'rgba(224,172,53,0.7)', 3); eye(x, K.rnd(50), 90, 90, 48, { line: CREAM, lw: 4.5, white: '#efe4c8' }); }),
    oeil_ferme: () => mk(180, 180, x => closedEye(x, K.rnd(51), 90, 82, 46, { line: DIM })),
    oeil_perdu: () => mk(180, 180, x => closedEye(x, K.rnd(52), 90, 82, 46, { line: '#8f8276', scar: true })),
    oeil_vise: () => mk(180, 180, x => bl(x, K.rnd(40), 90, 90, 76, 76, null, 4.5, RED)),
    oeil_puce: () => mk(48, 48, x => eye(x, K.rnd(70), 24, 25, 16, { line: CREAM, lw: 2.2, white: '#e9dcc0' })),
    oeil_barre_ouvert: () => mk(72, 72, x => { bl(x, K.rnd(80), 36, 36, 32, 32, NIGHT, 3, CREAM); eye(x, K.rnd(81), 36, 37, 20, { line: CREAM, lw: 2.4, white: '#efe4c8' }); }),
    oeil_barre_ferme: () => mk(72, 72, x => { bl(x, K.rnd(82), 36, 36, 32, 32, NIGHT, 3, DIM); closedEye(x, K.rnd(83), 36, 31, 19, { line: DIM, lw: 3 }); }),
    oeil_barre_perdu: () => mk(72, 72, x => { bl(x, K.rnd(84), 36, 36, 32, 32, NIGHT, 3, '#8f8276'); closedEye(x, K.rnd(85), 36, 31, 19, { line: '#8f8276', lw: 3, scar: true }); }),
    porte_prete: () => mk(180, 180, x => { halo(x, 90, 90, 86); rays(x, K.rnd(61), 90, 90, 66, 84, 14, 'rgba(224,172,53,0.7)', 3); door(x, K.rnd(62), 82, 90, 54, 92, { ajar: true }); }),
    porte_faite: () => mk(180, 180, x => door(x, K.rnd(63), 90, 90, 54, 92, { line: DIM })),
    porte_barre: () => mk(72, 72, x => { bl(x, K.rnd(86), 36, 36, 32, 32, NIGHT, 3, CREAM); door(x, K.rnd(87), 33, 37, 22, 36, { ajar: true, lw: 2.2 }); }),
    porte_barre_faite: () => mk(72, 72, x => { bl(x, K.rnd(88), 36, 36, 32, 32, NIGHT, 3, DIM); door(x, K.rnd(89), 36, 37, 22, 36, { line: DIM, lw: 2.2, strike: true }); }),
    etat_mauvais_oeil: () => mk(128, 128, x => { rays(x, K.rnd(90), 64, 64, 48, 60, 10, RED, 5); eye(x, K.rnd(91), 64, 66, 44, { line: NIGHT, lw: 6.5, white: CREAM }); }),
    oeil_ciel_rouge: () => mk(420, 300, x => { halo(x, 210, 150, 148, 'rgba(194,65,43,0.55)'); rays(x, K.rnd(31), 210, 150, 104, 142, 18, 'rgba(239,228,200,0.75)', 4); eye(x, K.rnd(29), 210, 150, 84, { line: NIGHT, lw: 7, white: CREAM, look: -1 }); }),
    oeil_ciel_or: () => mk(420, 300, x => { halo(x, 210, 150, 148, 'rgba(224,172,53,0.6)'); rays(x, K.rnd(32), 210, 150, 104, 142, 18, 'rgba(239,228,200,0.8)', 4); eye(x, K.rnd(30), 210, 150, 84, { line: NIGHT, lw: 7, white: CREAM, iris: OCHRE }); }),
    oeil_murmure: () => mk(660, 150, x => { const r = K.rnd(9), x0 = 16, y0 = 12, w = 624, h = 120, pts = rect(x0, y0, x0 + w, y0 + h);
      x.save(); x.globalAlpha = 0.5; x.filter = 'blur(6px)'; sh(x, r, pts.map(q => [q[0] + 5, q[1] + 8]), '#000', 0); x.restore();
      sh(x, r, pts, BLOOD, 4, CREAM, 1.5);
      x.save(); K.wobblyPath(x, pts, r, 1.5, true); x.clip(); const g = x.createLinearGradient(0, y0, 0, y0 + h); g.addColorStop(0, 'rgba(255,170,140,0.18)'); g.addColorStop(1, 'rgba(0,0,0,0.12)'); x.fillStyle = g; x.fillRect(x0, y0, w, h); x.restore();
      eye(x, r, x0 + 42, y0 + h / 2, 22, { line: CREAM, lw: 2.5, white: '#e9dcc0' }); }),
  };
  window.YEUX = { mocks: { les_trois_yeux_page_noire: mockPage, oeil_qui_frappe_vu_par_la_table: mockFrappe }, pieces: PIECES, closedEye, eye };
})();
