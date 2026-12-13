// Les mentions du bazar de Salem (demande de Loïc du 12 décembre : « les mentions dans le shop de Salem ne sont pas claires et c'est
// vraiment laid, embellis ça et rends ça plus clair »). Avant : un rond rouge avec « mention VORACE » dedans, l'effet en tout petit, en gris,
// perdu dans une ligne en bas de l'écran. Maintenant chaque mention est une fiche de papier posée sur l'étagère : son tampon dessiné à
// gauche (un dessin par mention), son nom, ce qu'elle fait, et « à tamponner sur une de tes cartes ». Pièces ajoutées à window.OMBRE
// (exportées par ombre.js) : fiche_mention, mention_vive, mention_lourde, mention_veilleuse, mention_marquee, mention_vorace, mention_brouillonne.
(function () {
  const K = window.inkKit, TAU = Math.PI * 2, O = window.OMBRE;
  const CREAM = '#efe4c8', RED = '#c2412b', INK = '#15131a', PAPER = '#f4ead0';
  const mk = (w, h, draw) => { const c = document.createElement('canvas'); c.width = w; c.height = h; if (draw) draw(c.getContext('2d')); return c; };
  const sh = (x, r, pts, fill, lw, col, amp) => { K.wobblyPath(x, pts, r, amp === undefined ? 1.6 : amp, true); if (fill) { x.fillStyle = fill; x.fill(); } if (lw) { x.lineWidth = lw; x.strokeStyle = col || RED; x.lineJoin = 'round'; x.lineCap = 'round'; x.stroke(); } };
  const ln = (x, r, pts, lw, col, amp) => K.line(x, r, pts, lw, col || RED, amp === undefined ? 1.2 : amp);
  const circ = (cx, cy, rad, n) => K.ellipsePts(cx, cy, rad, rad, n || 30);

  // la fiche : un bout de papier à carreaux fins, déchiré à droite, tenu par une punaise ; la place du tampon est à gauche
  function fiche() {
    const W = 400, H = 156;
    return mk(W, H, x => {
      const r = K.rnd(733);
      const pts = [[10, 10], [372, 8]]; for (let k = 0; k <= 8; k++) pts.push([372 + (k % 2 ? 14 : 4), 8 + k * 16.5]); pts.push([10, 142]);
      x.save(); x.globalAlpha = 0.45; x.filter = 'blur(5px)'; x.fillStyle = '#05040a'; x.beginPath(); pts.forEach((p, i) => i ? x.lineTo(p[0] + 5, p[1] + 7) : x.moveTo(p[0] + 5, p[1] + 7)); x.closePath(); x.fill(); x.restore();
      const g = x.createLinearGradient(0, 0, 0, H); g.addColorStop(0, '#f8efd8'); g.addColorStop(1, '#eadcb8');
      K.wobblyPath(x, pts, r, 1.4, true); x.fillStyle = g; x.fill();
      // les carreaux, à peine
      x.save(); K.wobblyPath(x, pts, r, 1.4, true); x.clip(); x.globalAlpha = 0.1; x.strokeStyle = '#2b4f8f'; x.lineWidth = 1;
      for (let gx = 22; gx < 390; gx += 16) { x.beginPath(); x.moveTo(gx, 0); x.lineTo(gx, H); x.stroke(); } for (let gy = 22; gy < 150; gy += 16) { x.beginPath(); x.moveTo(0, gy); x.lineTo(W, gy); x.stroke(); }
      x.restore();
      K.wobblyPath(x, pts, r, 1.4, true); x.lineWidth = 4; x.strokeStyle = INK; x.lineJoin = 'round'; x.stroke();
      // le filet rouge du haut, les pointillés au-dessus de la dernière ligne
      ln(x, r, [[140, 40], [356, 38]], 2, RED, 0.8);
      x.save(); x.setLineDash([5, 6]); x.strokeStyle = '#8a7f6a'; x.lineWidth = 1.6; x.beginPath(); x.moveTo(140, 116); x.lineTo(356, 116); x.stroke(); x.restore();
      // la punaise
      x.save(); x.globalAlpha = 0.35; x.fillStyle = '#05040a'; x.beginPath(); x.arc(27, 27, 8, 0, TAU); x.fill(); x.restore();
      K.blob(x, r, 24, 23, 8, 8, RED, 3); x.save(); x.globalAlpha = 0.7; x.fillStyle = '#ffd9c8'; x.beginPath(); x.arc(21.5, 20.5, 2.4, 0, TAU); x.fill(); x.restore();
    });
  }

  // un tampon : deux cercles rouges, le dessin au milieu, l'encre qui n'a pas pris partout
  function stamp(seed, art) {
    return mk(150, 150, x => {
      const r = K.rnd(seed);
      x.save(); x.translate(75, 75); x.rotate(-0.12 + r() * 0.1); x.translate(-75, -75);
      sh(x, r, circ(75, 75, 64), null, 6.5, RED, 1.2); sh(x, r, circ(75, 75, 54), null, 2.2, RED, 1);
      for (let k = 0; k < 24; k++) { const a = TAU * k / 24; x.fillStyle = RED; x.beginPath(); x.arc(75 + Math.cos(a) * 59, 75 + Math.sin(a) * 59, 1.3, 0, TAU); x.fill(); }
      art(x, r);
      x.restore();
      // l'usure du caoutchouc
      x.save(); x.globalCompositeOperation = 'destination-out';
      for (let i = 0; i < 150; i++) { x.globalAlpha = 0.35 + r() * 0.5; x.beginPath(); x.arc(r() * 150, r() * 150, 0.6 + r() * 1.7, 0, TAU); x.fill(); }
      for (let i = 0; i < 5; i++) { x.globalAlpha = 0.5; x.lineWidth = 1 + r() * 1.5; x.beginPath(); const sx = r() * 150, sy = r() * 150; x.moveTo(sx, sy); x.lineTo(sx + 14 + r() * 26, sy + (r() - 0.5) * 8); x.stroke(); }
      x.restore();
    });
  }
  const word = (x, s, cx, cy, size) => { x.save(); x.fillStyle = RED; x.font = 'bold ' + size + 'px "SerifB", Georgia, serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText(s, cx, cy); x.restore(); };
  const ART = {
    // Vive : coûte 1 de moins — un éclair, « −1 »
    vive: (x, r) => { sh(x, r, [[82, 30], [50, 80], [70, 80], [58, 120], [100, 64], [78, 64], [92, 30]], RED, 0, null, 1); word(x, '−1', 104, 100, 24); },
    // Lourde : +3 dégâts ou Armure — un poids, « +3 »
    lourde: (x, r) => { sh(x, r, circ(75, 46, 11, 16), null, 5, RED, 0.8); sh(x, r, [[52, 58], [98, 58], [110, 112], [40, 112]], RED, 0, null, 1.2); x.save(); x.fillStyle = PAPER; x.font = 'bold 30px "SerifB", Georgia, serif'; x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillText('+3', 75, 88); x.restore(); },
    // Veilleuse : reste en main d'un tour à l'autre — une bougie qui ne s'éteint pas
    veilleuse: (x, r) => { sh(x, r, [[63, 72], [87, 72], [87, 112], [63, 112]], RED, 0, null, 1); sh(x, r, [[52, 112], [98, 112], [98, 120], [52, 120]], RED, 0, null, 1);
      sh(x, r, [[75, 30], [86, 52], [75, 66], [64, 52]], RED, 0, null, 0.8); x.save(); x.fillStyle = PAPER; x.beginPath(); x.ellipse(75, 55, 3.4, 6, 0, 0, TAU); x.fill(); x.restore();
      [[-0.9, 1], [0.9, 1], [-1.5, 0.6], [1.5, 0.6]].forEach(q => { const a = -Math.PI / 2 + q[0]; ln(x, r, [[75 + Math.cos(a) * 26, 50 + Math.sin(a) * 26], [75 + Math.cos(a) * (26 + 10 * q[1]), 50 + Math.sin(a) * (26 + 10 * q[1])]], 3, RED, 0.5); }); },
    // Marquée : toujours en main au début d'un combat (demande de Loïc du 13 décembre) — une main de trois cartes en éventail,
    // celle du milieu levée, pleine, marquée d'un œil (avant : une cible, quand la mention posait 1 Marque)
    marquee: (x, r) => {
      const card = (rot, lift, fill) => { x.save(); x.translate(75, 114); x.rotate(rot); sh(x, r, [[-17, -56 - lift], [17, -56 - lift], [17, -6 - lift], [-17, -6 - lift]], fill, 4.5, RED, 0.7); x.restore(); };
      card(-0.42, 0, PAPER); card(0.42, 0, PAPER); card(0, 10, RED);
      const top = [], bot = []; for (let k = 0; k <= 8; k++) { const t = k / 8, a = Math.PI * t; top.push([63 + 24 * t, 73 - Math.sin(a) * 8]); bot.push([87 - 24 * t, 73 + Math.sin(a) * 7]); }
      sh(x, r, top.concat(bot.slice(1, -1)), PAPER, 0, null, 0.4); sh(x, r, circ(75, 73, 4.2, 12), RED, 0, null, 0.3); },
    // Vorace : +6 dégâts, dévore les Marques — une gueule ouverte
    vorace: (x, r) => { const up = [[36, 70]], lo = [[36, 80]]; for (let k = 0; k < 6; k++) { up.push([43 + k * 12.6, k % 2 ? 70 : 70], [49.3 + k * 12.6, 86]); lo.push([49.3 + k * 12.6 - 6.3, 64 + 0], [49.3 + k * 12.6, 80]); }
      sh(x, r, [[34, 72], [44, 40], [75, 30], [106, 40], [116, 72]].concat([[110, 72], [103, 88], [96, 72], [89, 88], [82, 72], [75, 88], [68, 72], [61, 88], [54, 72], [47, 88], [40, 72]]), RED, 0, null, 0.8);
      sh(x, r, [[38, 96], [45, 82], [52, 96], [59, 82], [66, 96], [73, 82], [80, 96], [87, 82], [94, 96], [101, 82], [108, 96], [112, 96], [104, 116], [75, 122], [46, 116]], RED, 0, null, 0.8);
      x.save(); x.fillStyle = PAPER; x.beginPath(); x.arc(58, 52, 4.5, 0, TAU); x.arc(92, 52, 4.5, 0, TAU); x.fill(); x.restore(); },
    // Brouillonne : coûte 1 de moins, cible au hasard — un dé qui roule
    brouillonne: (x, r) => { x.save(); x.translate(72, 80); x.rotate(-0.3); sh(x, r, [[-26, -26], [26, -26], [26, 26], [-26, 26]], null, 5, RED, 1.2); [[-13, -13], [13, 13], [0, 0], [13, -13], [-13, 13]].forEach(q => { x.fillStyle = RED; x.beginPath(); x.arc(q[0], q[1], 4.4, 0, TAU); x.fill(); }); x.restore();
      ln(x, r, [[100, 36], [110, 30]], 3.5, RED, 0.4); ln(x, r, [[106, 48], [118, 46]], 3.5, RED, 0.4); ln(x, r, [[32, 112], [22, 118]], 3.5, RED, 0.4); word(x, '?', 106, 106, 30); },
  };
  O.pieces.fiche_mention = fiche;
  Object.keys(ART).forEach((k, i) => { O.pieces['mention_' + k] = () => stamp(911 + i * 13, ART[k]); });

  // ---------- le grain des panneaux de papier (fenêtres, plaques, comptes rendus) : jusqu'ici un aplat crème tout nu. Une image
  // transparente, posée par-dessus l'aplat et étirée à sa taille : des taches chaudes très douces, les bords un peu brunis, quelques fibres.
  // Rien d'opaque : le texte du panneau reste aussi lisible qu'avant (au plus 14 % de brun, et seulement tout au bord).
  function grain() {
    const S = 512;
    return mk(S, S, x => {
      const r = K.rnd(4127);
      x.save(); x.filter = 'blur(22px)';
      for (let i = 0; i < 46; i++) { x.globalAlpha = 0.03 + r() * 0.05; x.fillStyle = r() < 0.75 ? '#8b683c' : '#fff8e6'; x.beginPath(); x.ellipse(r() * S, r() * S, 30 + r() * 90, 20 + r() * 60, r() * TAU, 0, TAU); x.fill(); }
      x.restore();
      [[0, 0, 0, 70], [0, S, 0, S - 70], [0, 0, 70, 0], [S, 0, S - 70, 0]].forEach(q => { const g = x.createLinearGradient(q[0], q[1], q[2], q[3]); g.addColorStop(0, 'rgba(122,86,42,0.14)'); g.addColorStop(0.45, 'rgba(122,86,42,0.04)'); g.addColorStop(1, 'rgba(122,86,42,0)'); x.fillStyle = g; x.fillRect(0, 0, S, S); });
      for (let i = 0; i < 260; i++) { x.globalAlpha = 0.03 + r() * 0.05; x.strokeStyle = '#6d5230'; x.lineWidth = 0.8; const sx = r() * S, sy = r() * S, a = r() * TAU, l = 4 + r() * 12; x.beginPath(); x.moveTo(sx, sy); x.lineTo(sx + Math.cos(a) * l, sy + Math.sin(a) * l * 0.4); x.stroke(); }
    });
  }
  O.pieces.papier_panneau = grain;
  O.mocks.papier_panneau = () => mk(1300, 520, x => {
    x.fillStyle = '#2b2733'; x.fillRect(0, 0, 1300, 520);
    [[40, 'avant'], [670, 'après']].forEach((q, i) => {
      x.fillStyle = '#efe4c8'; x.fillRect(q[0], 60, 590, 400); if (i) x.drawImage(grain(), q[0], 60, 590, 400);
      x.lineWidth = 5; x.strokeStyle = INK; x.strokeRect(q[0], 60, 590, 400);
      x.fillStyle = INK; x.textAlign = 'center'; x.textBaseline = 'middle'; x.font = 'bold 30px "SerifB", Georgia, serif'; x.fillText('JOURNAL', q[0] + 295, 110);
      x.font = 'italic 22px "Serif", Georgia, serif'; x.fillText('Dans l\'urne : 4 pour « Plateau de gauche ».', q[0] + 295, 220); x.fillText('Elle penche à gauche. Chacun récupère 8 PV.', q[0] + 295, 256);
      x.fillStyle = '#cfc6ae'; x.font = '16px "Serif", Georgia, serif'; x.fillText(q[1], q[0] + 295, 490); });
  });

  // ---------- la maquette de l'armoire : deux fiches, comme le jeu les pose
  const M = [['vorace', 'Vorace', '+6 dégâts. Dévore les Marques de la cible.'], ['vive', 'Vive', 'Coûte 1 de moins.'], ['lourde', 'Lourde', '+3 dégâts ou Armure.'], ['veilleuse', 'Veilleuse', 'Reste en main d\'un tour à l\'autre.'], ['marquee', 'Marquée', 'Toujours en main au début d\'un combat.'], ['brouillonne', 'Brouillonne', 'Coûte 1 de moins. La cible est tirée au hasard.']];
  O.mocks.bazar_mentions = () => mk(1290, 560, x => {
    x.fillStyle = '#2b2733'; x.fillRect(0, 0, 1290, 560);
    M.forEach((m, i) => { const ox = 20 + (i % 3) * 425, oy = 40 + Math.floor(i / 3) * 250;
      x.drawImage(fiche(), ox, oy); x.drawImage(O.pieces['mention_' + m[0]](), ox + 14, oy + 18, 116, 116);
      x.fillStyle = RED; x.font = 'bold 12px "SerifB", Georgia, serif'; x.textBaseline = 'middle'; try { x.letterSpacing = '4px'; } catch (e) {} x.fillText('MENTION', ox + 142, oy + 26); try { x.letterSpacing = '0px'; } catch (e) {}
      x.fillStyle = INK; x.font = 'bold 27px "SerifB", Georgia, serif'; x.fillText(m[1], ox + 142, oy + 60);
      x.font = '15px "Serif", Georgia, serif'; const words = m[2].split(' '); let cur = '', ly = oy + 86; words.forEach(w => { const t = cur ? cur + ' ' + w : w; if (x.measureText(t).width > 216 && cur) { x.fillText(cur, ox + 142, ly); ly += 18; cur = w; } else cur = t; }); x.fillText(cur, ox + 142, ly);
      x.fillStyle = '#6f6559'; x.font = 'italic 11px "Serif", Georgia, serif'; x.fillText('à tamponner sur une carte', ox + 142, oy + 130);
      x.fillStyle = INK; x.fillRect(ox + 300, oy + 118, 94, 40); x.fillStyle = '#e0ac35'; x.fillRect(ox + 303, oy + 121, 88, 34); x.fillStyle = INK; x.font = 'bold 24px "SerifB", Georgia, serif'; x.fillText('45', ox + 330, oy + 139); });
  });
})();
