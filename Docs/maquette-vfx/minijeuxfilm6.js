// Les écrans du lot 6 pour l'aperçu en film (minijeuxfilm.js) : La Porte des Étables.
// Mêmes mesures que UI/CombatScreen.LiveGames6.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans6 = k => {
  const { c, I, G, seat, tr, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const TAU = Math.PI * 2, RAD = Math.PI / 180, douce = u => u * u * (3 - 2 * u), nom = s => NAMES[s][0] + NAMES[s].slice(1).toLowerCase();

  // ------------------------------------------------------------------ La Porte des Étables
  const CX = 960, CY = 532, SIGNE = 333, CHEV = 436, JETON = 226, CHEVRONS = [-120, -80, -40, 40, 80, 120], ICI = 40, BRUN = '#4a3218';
  // les images blanches, teintées une fois
  const teintes = {}, teinte = (n, col) => { const k = n + col; if (teintes[k]) return teintes[k]; const im = I[n], m = document.createElement('canvas'); m.width = im.width; m.height = im.height; const x = m.getContext('2d'); x.drawImage(im, 0, 0); x.globalCompositeOperation = 'source-in'; x.fillStyle = col; x.fillRect(0, 0, m.width, m.height); return teintes[k] = m; };
  // teinter comme Unity : la couleur multiplie, le noir du trait reste noir
  const fondu = (n, col) => { const k = n + col + '*'; if (teintes[k]) return teintes[k]; const im = I[n], m = document.createElement('canvas'); m.width = im.width; m.height = im.height; const x = m.getContext('2d'); x.drawImage(im, 0, 0); x.globalCompositeOperation = 'multiply'; x.fillStyle = col; x.fillRect(0, 0, m.width, m.height); x.globalCompositeOperation = 'destination-in'; x.drawImage(im, 0, 0); return teintes[k] = m; };
  const signe = (k, x, y, w, col, rot = 0, a = 1, n = 'mini_etables_signe_') => { c.save(); c.globalAlpha *= a; c.translate(x, y); c.rotate(rot); c.drawImage(teinte(n === 'mini_etables_signe_' ? n + k : n, col), -w / 2, -w / 2, w, w); c.restore(); };
  const jeton = (s, x, y, w, rot = 0) => { c.save(); c.translate(x, y); c.rotate(rot); c.drawImage(I['lien_rond_' + HEROES[s]], -w / 2, -w / 2, w, w); c.restore(); };   // le médaillon des liens
  // les cases de l'ardoise : deux colonnes, et la dernière, celle d'ici
  const kase = (i, need) => i >= need ? [1705, need > 4 ? 712 : 646] : [i % 2 ? 1768 : 1642, (need > 4 ? 344 : 366) + (need > 4 ? 122 : 130) * (i >> 1)];
  const onde = (u, a) => { if (u <= 0 || u >= 1) return; c.save(); c.globalAlpha = a * (1 - u); const w = 540 * (0.12 + 0.86 * u); c.drawImage(I.mini_etables_onde, CX - w / 2, CY - w / 2, w, w); c.restore(); };
  // le dessin dans l'eau : un trait crème qui luit, et que l'eau oublie
  const encre = ink => {
    for (const [w, col, a] of [[26, '#8fd0e0', 0.22], [12, '#fff6d8', 1]]) for (let i = 0; i < ink.length; i += 3) {
      const x = Math.abs(ink[i]), y = ink[i + 1], o = a * cl((36 - ink[i + 2]) / 11, 0, 1); if (o <= 0) continue; c.globalAlpha = o; c.strokeStyle = c.fillStyle = col; c.lineWidth = w; c.lineCap = 'round';
      const seul = ink[i] < 0 && (i + 3 >= ink.length || ink[i + 3] < 0); if (seul) { c.beginPath(); c.arc(x, y, w * 0.62, 0, TAU); c.fill(); } else if (ink[i] > 0 && i) { c.beginPath(); c.moveTo(Math.abs(ink[i - 3]), ink[i - 2]); c.lineTo(x, y); c.stroke(); }
    }
    c.globalAlpha = 1;
  };
  const porte = (now, a, o) => {   // l'eau et ce qu'on y voit, le cadre, l'anneau, les chevrons, la mâchoire, le pied
    c.save(); c.translate(CX, CY); c.rotate(now * 0.05); c.drawImage(I.mini_etables_eau, -270, -270); c.restore(); for (let i = 0; i < 3; i++) onde((now * 0.21 + i / 3) % 1, 0.5); onde((now - (G.ondeAt || -9)) / 0.9, 1);
    if (o.dedans) o.dedans(); c.drawImage(I.mini_etables_cadre, CX - 480, CY - 480); c.save(); c.translate(CX, CY); c.rotate(a.angle * RAD); c.drawImage(I.mini_etables_anneau, -412, -412); c.restore();
    a.ring.forEach((s, i) => { const t = (a.angle + 30 * i) * RAD, x = CX + Math.sin(t) * SIGNE, y = CY - Math.cos(t) * SIGNE, mine = a.hands[seat] === i, some = a.hands.includes(i); if (some) { c.save(); c.globalAlpha = mine ? 1 : 0.6; c.drawImage(fondu('mini_rond', mine ? OCRE : CREAM), x - 67, y - 67, 134, 134); c.restore(); } signe(s, x, y, mine ? 118 : 110, a.address.includes(s) ? 'rgba(90,64,30,0.45)' : INK, t); });
    CHEVRONS.forEach((d, i) => { const on = i < o.lit, u = cl((now - (G.chevAt || [])[i]) / 0.5 || 1, 0, 1), t = d * RAD; c.save(); c.translate(CX + Math.sin(t) * CHEV, CY - Math.cos(t) * CHEV); c.rotate(t); const s = 1 + 0.3 * Math.sin(u * Math.PI) * (on ? 1 : 0); c.scale(s, s); c.drawImage(I['mini_etables_chevron_' + (on ? 1 : 0)], -55, -48); c.restore(); });
    const j = a.jaw; if (j > 0.01) { c.lineWidth = 17; c.strokeStyle = INK; c.beginPath(); c.arc(CX, CY - SIGNE, 68, -Math.PI / 2, -Math.PI / 2 + TAU * j); c.stroke(); c.lineWidth = 9; c.strokeStyle = HOT; c.stroke(); } const jy = 74 + 18 * douce(j) + (o.haut ? 14 : 0); c.drawImage(I.mini_etables_machoire_0, CX - 105, jy - 62); if (j > 0 || o.haut) { c.save(); c.globalAlpha = o.haut ? 1 : j; c.drawImage(I.mini_etables_machoire_1, CX - 105, jy - 62); c.restore(); }
    c.drawImage(I.mini_etables_socle, 650, 932); txt('PORTE DES ÉT···LES', 816, 942, 288, 42, 25, INK, { one: 1 });
  };
  const gyros = (now, on) => { if (!on) return; [[452, 112, 0], [1468, 112, 1]].forEach(q => { const a = 0.5 + 0.5 * Math.sin(now * 7 + q[2] * Math.PI), g = c.createRadialGradient(q[0], q[1], 0, q[0], q[1], 300); g.addColorStop(0, 'rgba(255,92,60,' + 0.62 * a + ')'); g.addColorStop(0.3, 'rgba(240,70,50,' + 0.28 * a + ')'); g.addColorStop(1, 'rgba(240,70,50,0)'); c.fillStyle = g; c.fillRect(q[0] - 300, q[1] - 300, 600, 600); }); };
  const textes = () => { txt('ESSUYEZ\nVOS PATTES', 1326, 908, 106, 54, 19, INK); txt('OBJETS TROUVÉS', 1582, 906, 224, 52, 25, INK, { one: 1 }); };
  const ardoise = (now, a, over, level) => {
    txt("L'ADRESSE", 1560, 240, 290, 54, 40, CREAM, { one: 1, font: 'Titre' });
    for (let i = 0; i <= a.need; i++) { const q = kase(i, a.need), next = i === a.good && !over, s = next ? 1 + 0.05 * Math.sin(now * 6) : 1; signe(0, q[0], q[1], 108 * s, i === a.need ? OCRE : next ? '#ffffff' : '#c9c8b4', 0, i === a.need ? 0.9 : next ? 1 : 0.75, 'mini_etables_case'); const vol = i === a.good - 1 && G.volAt !== undefined && now - G.volAt < 0.75; if (i < a.good && !vol) signe(a.address[i], q[0], q[1], 92, CREAM); if (i === a.need && over && level === 2 && now - G.overAt > 0.25) { const u = cl((now - G.overAt - 0.25) / 0.25, 0, 1); signe(ICI, q[0], q[1], 92 * (1.5 - 0.5 * u), OCRE, 0, u); } }
  };
  const tablette = (now, a, over) => {
    const u = cl((now - (G.tabAt === undefined ? -9 : G.tabAt)) / 0.42, 0, 1), t = u < 0.5 ? G.tellerOld : a.teller, voir = u < 0.5 ? G.signOld : a.sign, sx = Math.max(0.03, Math.abs(Math.cos(u * Math.PI))), saut = -40 * Math.sin(u * Math.PI);
    piece(voir >= 0 ? 'mini_etables_tablette' : 'mini_etables_tablette_dos', 226 - 165, 566 - 200 + saut, 330, 400, 0.5, 0.5, 1, -0.035 + 0.012 * Math.sin(now * 1.3), sx);
    if (voir >= 0) { c.save(); c.translate(226, 548 + saut); c.rotate(-0.035 + 0.012 * Math.sin(now * 1.3)); c.scale(sx, 1); c.drawImage(teinte('mini_etables_signe_' + voir, BRUN), -112, -112, 224, 224); c.restore(); }
    else if (sx > 0.5) { c.save(); c.translate(226, 566 + 92 + saut); c.rotate(-0.085); c.scale(sx, 1); txt('PRÊT DU MUSÉE', -98, -36, 196, 34, 22, INK, { one: 1 }); txt('À rendre avant 1923', -98, -4, 196, 34, 20, RED, { one: 1, thin: 1 }); c.restore(); }
    if (over || t < 0 || a.teller < 0) return; const moi = t === seat;
    obox(58, 246, 336, 104, '#f1ead7', 4); jeton(t, 104, 298, 84); txt(moi ? 'À TOI LA TABLETTE' : NAMES[t] + ' A LA TABLETTE', 154, 250, 234, 52, 25, moi ? RED : INK, { one: 1 }); txt(moi ? "Décris-le, ou dessine-le dans l'eau." : "Écoute, et tourne l'anneau.", 154, 298, 234, 48, 19, INK, { thin: 1 });
    if (voir >= 0 && !moi) { obox(268, 372, 118, 30, RED, 3); txt('TOI, TU VOIS', 270, 372, 114, 31, 15, CREAM, { one: 1 }); }
    box(74, 772, 304, 24, INK); box(79, 777, 294 * a.turnLeft, 14, a.turnLeft < 0.3 ? HOT : OCRE);
  };
  const chute = (x) => x < 0 ? 0 : x > 1 ? 1 : x;
  const etables = (now, v) => {
    const a = v.etables, over = v.over, lit = a.need > 4 ? a.good : a.good + (a.need > 4 ? 0 : 2), pret = a.good >= a.need - (a.need > 4 ? 3 : 2); G.chevAt = G.chevAt || [];
    if (G.teller === undefined) { G.teller = G.tellerOld = a.teller; G.sign = G.signOld = -1; }
    if (a.teller >= 0 && a.turn !== G.turn) { G.tellerOld = G.teller; G.signOld = G.sign; G.teller = a.teller; G.sign = a.sign; if (G.turn !== undefined || v.t >= 0) { G.tabAt = now; snd(now + 0.12, 'mini_etables_tablette', 0.7); } G.turn = a.turn; }
    if (isNew('es', a.stamp)) {
      G.stampAt = now; if (a.stampKind === 1) { G.volAt = now; G.ondeAt = now; G.chevAt[lit - 1] = now + 0.05; snd(now, 'mini_etables_clac', 0.95); snd(now + 0.1, 'mini_chambre_juste', 0.7, 0.9 + 0.05 * a.good); shake(now, 9); if (!over) doPop(now + 0.05, CX, 330, 'ENGAGÉ !', OCRE); if (a.good === a.need - (a.need > 4 ? 3 : 2)) snd(now + 0.5, 'mini_etables_alarme', 0.5); }
      else { snd(now, a.stampKind ? 'mini_etables_tard' : 'mini_etables_rate', 0.85); shake(now, a.stampKind ? 6 : 15); doPop(now, CX, 330, a.stampKind ? 'TROP TARD !' : 'RATÉ !', HOT); }
    }
    if (!over && Math.abs(a.speed) > 14 && now - (G.tourneAt || -9) > 0.36) { G.tourneAt = now; snd(now, 'mini_etables_tourne', cl(Math.abs(a.speed) / 60, 0.2, 0.8), 0.85 + Math.abs(a.speed) / 300); }
    if (a.jaw > 0.02 && !(G.jaw > 0.02)) snd(now, 'mini_etables_machoire', 0.6); G.jaw = a.jaw;
    const w = over ? now - G.overAt : -1;
    if (over && !G.fin) { G.fin = 1; if (v.level === 2) { snd(now + 0.25, 'mini_etables_clac', 1, 0.8); snd(now + 0.55, 'mini_etables_vague', 1); for (let s = 0; s < 4; s++) snd(now + 1.95 + 0.34 * s, 'mini_etables_goutte', 0.8, 0.9 + 0.07 * s); } else if (v.level === 1) { snd(now + 0.2, 'mini_etables_lessive', 0.9); } else { snd(now + 0.1, 'mini_etables_iris', 0.95); for (let s = 0; s < 4; s++) { snd(now + 1.02 + 0.36 * s, 'mini_etables_bong', 0.95, 1.08 - 0.09 * s); } } }
    if (over && v.level === 0) for (let s = 0; s < 4; s++) if (w > 1.02 + 0.36 * s && !(G.bong > s)) { G.bong = s + 1; shake(now, 9); }
    world(now, () => {
      gyros(now, pret || over && v.level === 2); textes();
      porte(now, a, { lit: over && v.level === 2 ? 6 : lit, haut: over && v.level === 2 && w > 0.25, dedans: () => {
        if (!over) { encre(a.ink); if (a.rest > 0 && a.stampKind !== 1 && a.stamp > 0) { const u = cl((now - G.stampAt) / 0.2, 0, 1); c.save(); c.globalAlpha = u; txt("C'ÉTAIT", CX - 160, 356, 320, 60, 40, CREAM, { one: 1 }); signe(a.stampTrue, CX, 548, 236 * (1.25 - 0.25 * u), OCRE); c.restore(); }
          if (a.teller === seat && !a.ink.length && v.t >= 0 && a.rest <= 0) { c.save(); c.globalAlpha = 0.55 + 0.25 * Math.sin(now * 4); txt('Dessine ici', CX - 150, CY - 30, 300, 60, 34, CREAM, { one: 1, thin: 1 }); c.restore(); } return; }
        if (v.level === 2 && w > 0.75) { c.save(); c.globalAlpha = cl((w - 0.75) / 0.35, 0, 1); c.drawImage(I.mini_etables_etable, CX - 270, CY - 270); c.restore(); onde(((w - 0.8) * 0.5) % 1, 0.6); for (let s = 0; s < 4; s++) { const m = (w - 1.5 - 0.34 * s) / 0.5; if (m <= 0 || m >= 1) continue; const e = m * m; jeton(s, lerp(960 + (s - 1.5) * 190, 960 + (s - 1.5) * 26, m), lerp(830, 600, m) - 190 * Math.sin(m * Math.PI), 96 * (1.25 - 1.05 * e), m * 5); } }
        if (v.level === 1 && w > 0.15) { c.save(); c.globalAlpha = cl((w - 0.15) / 0.3, 0, 1); c.save(); c.translate(CX, CY); c.rotate(w * 4.2); c.drawImage(I.mini_etables_lessive, -270, -270); c.restore(); c.drawImage(I.mini_etables_joint, CX - 270 + 2 * Math.sin(now * 55), CY - 270 + 2 * Math.cos(now * 47)); c.restore(); }
        if (v.level === 0 && w > 0.1) { const n = w < 0.24 ? '_2' : w < 0.38 ? '_1' : ''; c.drawImage(I['mini_etables_iris' + n], CX - 270, CY - 270); [[-92, -84], [98, -52], [-70, 92], [92, 96]].forEach((q, s) => { const m = w - 0.8 - 0.36 * s; if (m > 0.22) c.drawImage(I['mini_etables_bosse_' + HEROES[s]], CX + q[0] - 82, CY + q[1] - 82, 164, 164); }); }
      } });
      if (over && v.level === 0) [[-92, -84], [98, -52], [-70, 92], [92, 96]].forEach((q, s) => { const m = w - 0.8 - 0.36 * s; if (m <= 0 || m > 1.1) return; if (m < 0.22) { const u = m / 0.22; jeton(s, lerp(960 + (s - 1.5) * 240, CX + q[0], u), lerp(1060, CY + q[1], u), 118 - 22 * u, 0); } else { const u = m - 0.22; jeton(s, CX + q[0] + (s % 2 ? 90 : -90) * u, CY + q[1] - 160 * u + 1150 * u * u, 96, (s % 2 ? 5 : -5) * u); } });
      if (over && v.level === 2 && w > 0.55 && w < 1.35) { const u = w - 0.55, s = u < 0.24 ? 0.1 + 1.12 * Math.sin(u / 0.24 * Math.PI / 2) : 1.22 * (1 - douce(cl((u - 0.24) / 0.5, 0, 1))); if (s > 0.02) { c.save(); c.translate(CX, CY); c.rotate(u * 0.5); c.scale(s, s); c.drawImage(I.mini_etables_vague, -450, -450); c.restore(); } }
      // qui pousse quoi : le jeton au bord de l'eau, sous le signe
      if (!over) for (let i = 0; i < 12; i++) { const qui = a.hands.map((h, s) => h === i ? s : -1).filter(s => s >= 0); qui.forEach((s, n) => { const t = (a.angle + 30 * i) * RAD + (n - (qui.length - 1) / 2) * 0.27; jeton(s, CX + Math.sin(t) * JETON, CY - Math.cos(t) * JETON, 62); }); }
      if (a.cross >= 0 && !over) { const t = (a.angle + 30 * a.cross) * RAD, x = CX + Math.sin(t) * SIGNE, y = CY - Math.cos(t) * SIGNE, u = cl(a.crossU / 0.1, 0, 1), s = 1.6 - 0.6 * u; c.save(); c.globalAlpha = Math.min(1, (1 - a.crossU) * 4); c.translate(x, y); c.scale(s, s); [[17, INK], [10, HOT]].forEach(q => { c.lineWidth = q[0]; c.strokeStyle = q[1]; c.lineCap = 'round'; c.beginPath(); c.moveTo(-42, -42); c.lineTo(42, 42); c.moveTo(42, -42); c.lineTo(-42, 42); c.stroke(); }); c.restore(); }
      tablette(now, a, over); ardoise(now, a, over, v.level);
      // le signe engagé vole jusqu'à l'ardoise
      const f = now - (G.volAt === undefined ? -9 : G.volAt); if (f >= 0 && f < 0.75 && a.good > 0) { const u = douce(cl((f - 0.12) / 0.6, 0, 1)), q = kase(a.good - 1, a.need); signe(a.address[a.good - 1], lerp(CX, q[0], u), lerp(CY - SIGNE, q[1], u) - 120 * Math.sin(u * Math.PI), lerp(150, 92, u), u < 0.35 ? HOT : CREAM, u * TAU); }
    });
    pop(now); timer(1790, 122, v, now);
  };
  return {
    etables: { draw: etables, brief: now => { const a = { ring: [0, 17, 5, 30, 8, 36, 13, 22, 2, 33, 26, 38], angle: now * 9, hands: [-1, -1, -1, -1], address: [], jaw: 0, need: 6, good: 0 }; textes(); porte(now, a, { lit: 0, dedans: () => {} }); piece('mini_etables_tablette', 226 - 165, 566 - 200, 330, 400, 0.5, 0.5, 1, -0.035); signe(5, 226, 548, 224, BRUN, -0.035); },
      words: v => v.level === 2 ? ['VOUS ÊTES PASSÉS', "De l'autre côté, il y a une étable. Et une soucoupe garée dedans."] : v.level === 1 ? ['MAUVAISE ADRESSE', 'Vous sortez par une machine à laver. Tout est propre.'] : ['PORTE FERMÉE', "Quelqu'un l'avait fermée de l'autre côté."] }
  };
};
