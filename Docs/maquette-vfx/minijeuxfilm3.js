// Les écrans du lot 3 pour l'aperçu en film (minijeuxfilm.js) : la Radio des Nombres, le Direct du Pape Reptilien.
// Mêmes mesures que UI/CombatScreen.LiveGames3.cs : si l'un change, l'autre aussi. k : les outils de minijeuxfilm.js.
window.ecrans3 = k => {
  const { c, I, G, seat, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT } = k;
  const rond = (x, y, q, f) => { c.fillStyle = f; c.beginPath(); c.arc(x, y, q, 0, 7); c.fill(); };

  // ------------------------------------------------------------------ la Radio des Nombres
  const MOTS = ['', 'UN', 'DEUX', 'TROIS', 'QUATRE', 'CINQ', 'SIX', 'SEPT', 'HUIT', 'NEUF'], LED = '#86e0b4';
  const keyAt = i => [1555 + (i % 3 - 1) * 146, 480 + (Math.floor(i / 3) - 1) * 124];
  const oeil = (x, y, w, f) => { c.drawImage(I.mini_radio_oeil_0, x - w / 2, y - w / 2, w, w); if (f <= 0) return; c.save(); c.beginPath(); c.moveTo(x, y); const a = Math.PI / 2 + (1 - f) * Math.PI; c.arc(x, y, w / 2, a, a + f * Math.PI * 2); c.closePath(); c.clip(); c.drawImage(I.mini_radio_oeil_1, x - w / 2, y - w / 2, w, w); c.restore(); };
  const aiguille = u => { const x = 170 + 900 * u; box(x - 7, 426, 14, 214, INK); box(x - 4, 429, 8, 208, RED); rond(x, 426, 13, INK); rond(x, 426, 9, RED); };
  const poupee = (now, say, t) => piece('mini_radio_poupee', 142, 82, 252, 336, 0.5, 0.86, 1 + (say ? 0.03 * Math.abs(Math.sin(now * 13)) : 0), (say ? 2.4 * Math.sin(now * 26) : 1.2 * Math.sin(now * 1.3) + t * 1.5 * Math.sin(now * 40)) * Math.PI / 180);
  const alarmes = (n, now, jam) => [1425, 1555, 1685].forEach((x, i) => { const on = i < n && !(jam && i === n - 1 && now * 5 % 1 < 0.45); c.drawImage(I['mini_radio_alarme_' + (on ? 1 : 0)], x - 50, 742, 100, 106); });
  const touches = (r, now, fl) => { for (let i = 0; i < 9; i++) { const q = keyAt(i), me = r.keys[i] === '2', other = r.keys[i] === '1', hot = fl && fl.key === i + 1 && now - fl.at < 0.45, d = me || hot ? 7 : 0; const f = r.jam > 0 ? 'brightness(0.62) saturate(1.6) hue-rotate(-14deg)' : hot ? (fl.ok ? 'sepia(1) saturate(3) hue-rotate(60deg)' : 'sepia(1) saturate(6) hue-rotate(-40deg)') : me || other ? 'sepia(0.55) saturate(2.4)' : undefined; piece('mini_radio_touche', q[0] - 65, q[1] - 55 + d, 130, 110, 0.5, 0.5, 1, 0, 1, f); txt('' + (i + 1), q[0] - 50, q[1] - 50 + d, 100, 90, 62, r.jam > 0 ? '#6d2a24' : INK, { font: 'Titre' }); } };
  const radio = (now, v) => {
    const r = v.radio, say = r.saying > 0 && !v.over, n = r.length, W = 64; G.fl = G.fl || { at: -9 };
    if (isNew('st', r.stamp)) { G.fl = { at: now, key: r.stampKey, ok: r.stampOk }; const q = keyAt(r.stampKey - 1); if (r.stampOk) { snd(now, 'mini_touche', 1); snd(now, 'mini_lettre', 0.7, 0.9 + 0.07 * r.typed.length); doPop(now, 1555, 250, '' + r.stampKey, OCRE); } else { snd(now, 'mini_alarme', 0.9); shake(now, 18); doPop(now, 1490, 430, 'ALARME !', HOT); } }
    world(now, () => {
      oeil(620, 350, 106, r.done || v.over ? 0 : lerp(0.2, 1, r.tune)); aiguille(r.needle); poupee(now, say, r.done ? 0 : r.tune);
      // ce que dit la poupée : le chiffre, et ce qu'il reste à écouter
      if (say) { txt('' + r.saying, 410 + 5 * Math.sin(now * 31), 96, 260, 140, 136, CREAM, { font: 'Titre', stroke: 20 }); txt(MOTS[r.saying], 410, 214, 260, 44, 34, OCRE, { stroke: 9, one: 1 }); box(440, 262, 200, 16, INK); box(443, 265, 194 * r.hear, 10, OCRE); }
      else if (!r.done && !v.over && r.tune > 0.05) { c.save(); c.globalAlpha = 0.4 + 0.6 * r.tune; txt('KCHHH…', 410 + 6 * Math.sin(now * 53), 130, 260, 90, 50, CREAM, { stroke: 12, one: 1 }); c.restore(); }
      // la feuille : les places du code, et ce que j'ai noté
      const t = v.t < 0 ? '' : r.done ? 'Dis tes deux chiffres aux autres, avec leur place.' : say ? 'Ne bouge plus : la voix parle.' : r.tune > 0.05 ? "Tu chauffes : l'œil vert se ferme." : 'Garde le clic sur le cadran, et cherche la voix.'; txt(t, 150, 720, 920, 50, 31, say ? RED : INK, { one: 1 });
      for (let i = 0; i < n; i++) { const x = 620 + (i - (n - 1) / 2) * 108, cur = i === r.typed.length && !v.over, k = r.pos.indexOf(i), typed = i < r.typed.length; box(x - 48, 776, 96, 112, cur ? RED : INK); box(x - 43, 781, 86, 102, typed ? '#d9cfb4' : '#fffdf4'); txt((i + 1) + '', x - 42, 779, 34, 28, 20, '#8a8278', { one: 1 }); if (k >= 0) { const u = k === r.pos.length - 1 ? cl((now - (G.note || -9)) / 0.4, 0, 1) : 1, z = 1 + 1.1 * (1 - u) * (1 - u); c.save(); c.translate(x, 835); c.scale(z, z); txt('' + r.digits[k], -42, -45, 84, 90, 70, RED, { font: 'Titre' }); c.restore(); } else if (r.code) txt(r.code[i], x - 42, 792, 84, 88, 54, '#7a5a9c', { font: 'Titre' }); else if (typed) txt(r.typed[i], x - 42, 792, 84, 88, 54, '#8a8278', { font: 'Titre' }); }
      // la porte : le code tapé, la place qui manque, les touches, les doigts, les alarmes. Quand elle s'ouvre, tout part avec le battant.
      const op = v.over && v.level === 2 ? cl((now - G.overAt - 0.25) / 0.9, 0, 1) : 0, sx = 1 - 0.95 * op * op * (3 - 2 * op); c.save();
      if (op > 0) { c.drawImage(I.mini_radio_ouverte, 1222, 128); c.beginPath(); c.rect(1200, 100, 720, 884); c.clip(); c.translate(1872, 0); c.scale(sx, 1); c.translate(-1872, 0); c.save(); c.beginPath(); c.roundRect(1246, 126, 628, 826, 34); c.clip(); c.drawImage(I.mini_radio, 0, 0, 1920, 1080); box(1240, 120, 640, 840, 'rgba(10,14,16,' + 0.45 * op + ')'); c.restore(); }
      if (op < 1) {
      for (let i = 0; i < n; i++) { const x = 1555 + (i - (n - 1) / 2) * W; box(x - 27, 162, 54, 64, '#1a2a26'); if (i < r.typed.length) txt(r.typed[i], x - 27, 160, 54, 66, 50, LED, { font: 'Titre' }); else if (i === r.typed.length && !v.over && r.jam <= 0 && now * 2 % 1 < 0.6) box(x - 20, 212, 40, 7, LED); }
      if (r.jam > 0) { box(1290, 154, 530, 80, 'rgba(160,26,20,' + (0.45 + 0.35 * Math.sin(now * 20)) + ')'); }
      const s = v.over || v.t < 0 ? '' : r.jam > 0 ? 'Le clavier est bloqué.' : r.typed.length === 0 ? 'Il manque le 1er chiffre.' : 'Il manque le ' + (r.typed.length + 1) + 'e chiffre.'; txt(s, 1290, 248, 530, 40, 28, INK, { one: 1 });
      touches(r, now, G.fl);
      for (let i = 0; i < 9; i++) { if (r.keys[i] === '0') { G['fk' + i] = 0; continue; } const q = keyAt(i), u = cl((now - (G['fk' + i] = G['fk' + i] || now)) / 0.14, 0, 1), dy = 60 * (1 - u); if (r.keys[i] === '1') piece('mini_radio_gant', q[0] - 12, q[1] - 6 + dy, 86, 112, 0.43, 0.1, 1, -0.2 + 0.04 * Math.sin(now * 9)); else piece('mini_ouija_patte_' + HEROES[seat], q[0] - 75 + 20, q[1] + 8 - 0.11 * 184 + dy, 140, 184, 0.5, 0.11, 1, 0.06); }
      alarmes(r.strikes, now, r.jam > 0); }
      c.restore();
    });
    if (r.keys !== G.keys) { if (G.keys !== undefined && [...r.keys].some((q, i) => q !== '0' && G.keys[i] === '0')) snd(now, 'clic', 0.8, 0.8); G.keys = r.keys; }
    if (v.t >= 0 && !G.boite) { G.boite = 1; snd(now, 'mini_boite', 0.45); }
    // le souffle de la radio, plus fort quand on est loin ; la voix, une fois par seconde
    if (v.t >= 0 && !v.over && !r.done && !(now - G.sf < 0.95)) { G.sf = now; snd(now, 'mini_souffle_radio', 0.12 + 0.3 * (1 - r.tune)); }
    if (say && !(now - G.dit < 1.05)) { G.dit = now; snd(now, 'mini_chiffre_' + r.saying, 1); } if (!say) G.dit = -9;
    if (isNew('no', r.pos.length)) { snd(now, 'mini_crayon', 0.8); G.note = now; }
    if (!v.over && v.t >= 0) { box(1300, 942, 510, 40, 'rgba(13,10,18,0.85)'); txt('Clic droit sur une touche : crier ce chiffre.', 1305, 942, 500, 40, 23, CREAM, { one: 1 }); }
    pop(now); timer(84, 122, v, now);
  };

  // ------------------------------------------------------------------ le Direct du Pape Reptilien
  const CAMS = ["L'ŒIL", 'LA MAIN', 'LA BOUCHE', 'LA MITRE'];
  const DIT = ['Mes frères, mes sœurs, gardons notre sang-froid.', 'On dit des choses sur moi. Cela glisse sur ma peau.', 'Aimez-vous les uns les autres. Surtout les mouches.', 'Il fait un peu frais, ici. Quelqu\'un a une lampe chauffante ?', 'Je n\'ai pas changé. J\'ai seulement mué.', 'Ne cherchez pas la petite bête. Je l\'ai mangée.', 'Le Malin a la langue fourchue. La mienne est au repos.', 'Heureux les cœurs tièdes, car ils ont une bouillotte.', 'Je ne rampe devant personne. Enfin, pas en public.', 'Allez en paix, et laissez la lumière allumée.'];
  const tele = (x, y, w, h, fn) => { c.save(); c.beginPath(); c.rect(x, y, w, h); c.clip(); c.translate(x, y); fn(); c.restore(); };
  const plan = (n, w, h, z, dx, dy, a) => { if (a <= 0) return; c.save(); c.globalAlpha = a; c.drawImage(I[n], w / 2 - w * z / 2 + dx, h / 2 - h * z / 2 + dy, w * z, h * z); c.restore(); };
  const doigts = (now, n, lit) => { for (let i = 0; i < n; i++) { const x = 1434 + (i - (n - 1) / 2) * 140, on = lit && lit[i] >= 0; piece(on ? 'mini_pape_ampoule_1' : 'mini_pape_ampoule_0', x - 36, 770, 72, 96, 0.5, 1, on ? 1 + 0.16 * cl(1 - lit[i] / 0.25, 0, 1) : 1); box(x - 32, 864, 64, 96, i === seat ? OCRE : INK); c.drawImage(I['carte_' + HEROES[i]], x - 28, 868, 56, 88); } };
  const pape = (now, v) => {
    const p = v.pape, n = v.pape.lit.length; G.air = G.air || { at: -9 };
    const mk = p.reel.length; if (isNew('st', p.stamp)) { G.air = { at: now, kind: p.stampKind, cam: p.stampCam }; if (p.stampKind === 1) { doPop(now, 1455, 220, 'PREUVE !', OCRE); snd(now, 'mini_photo', 1); snd(now + 0.1, 'mini_foule_oh', 0.7); snd(now + 0.15, 'mini_mue', 0.7); shake(now, 6); } else { doPop(now, 1455, 220, 'SCANDALE !', HOT); snd(now, 'mini_foule_hou', 0.9); shake(now, 14); } }
    if (isNew('mi', mk) && p.reel[mk - 1] === '-') snd(now, 'foire_faux', 0.35);
    world(now, () => {
      // ma caméra : toujours la même image, et par moments autre chose
      tele(100, 120, 900, 556, () => { const z = 1.05 + 0.012 * Math.sin(now * 0.7), dx = 9 * Math.sin(now * 0.9), dy = 6 * Math.cos(now * 1.1), a = p.what ? cl(p.u / 0.1, 0, 1) * cl((1 - p.u) / 0.12, 0, 1) : 0, j = p.what ? 3 * Math.sin(now * 37) : 0; plan('mini_pape_cam_' + p.cam + '0', 900, 556, z, dx, dy, 1); if (p.what) plan('mini_pape_cam_' + p.cam + p.what, 900, 556, z, dx + j, dy, a); c.drawImage(I.mini_garde_lignes, 0, 8 * Math.sin(now * 3)); box(0, 500, 900, 56, 'rgba(8,13,13,0.72)'); txt('CAMÉRA ' + (p.cam + 1) + ' : ' + CAMS[p.cam], 26, 506, 420, 44, 30, CREAM, { al: 'left', one: 1 }); txt('Personne d\'autre ne voit cette image.', 420, 506, 454, 44, 24, '#b9d8bf', { al: 'right', one: 1 }); });
      // l'antenne : le balcon, ou ce que la table vient de montrer au monde
      const since = now - G.air.at, on = since < 1.7; tele(1110, 150, 690, 426, () => { if (on) plan('mini_pape_cam_' + G.air.cam + (G.air.kind ? 1 : 0), 690, 426, 1.02 + 0.1 * since, 0, 0, 1); else plan('mini_pape_antenne_' + (v.over ? 0 : Math.floor(now * 2.6) % 5 < 3 ? Math.floor(now * 2.6) % 2 : 0), 690, 426, 1.02, 0, 0, 1); c.drawImage(I.mini_garde_lignes, 0, 0, 690, 426);
        if (on) { c.save(); c.globalAlpha = cl(0.75 - since * 2.4, 0, 0.75); box(0, 0, 690, 426, G.air.kind ? '#ffe9b0' : '#c73d2b'); c.restore(); } const l = on ? (G.air.kind ? 'Le monde entier a vu.' : 'Le monde entier a vu un vieux monsieur lire.') : v.t < 0 ? '' : '« ' + DIT[p.line % DIT.length] + ' »'; if (l) { box(0, 346, 690, 80, 'rgba(8,8,13,0.84)'); txt(l, 20, 350, 650, 72, 27, on ? (G.air.kind ? OCRE : HOT) : CREAM, { thin: !on }); } });
      if (G.line !== p.line && v.t >= 0 && !v.over) { G.line = p.line; snd(now, 'mini_discours', 0.5, 0.96 + 0.05 * (p.line % 3)); } if (p.what && G.what !== p.what) snd(now, 'mini_point', 0.5); G.what = p.what;
      // la pellicule : une case par occasion
      for (let i = 0; i < 6; i++) { const x = 150 + i * 100; if (i < mk && p.reel[i] !== '-') { c.drawImage(I['mini_pape_cam_' + p.reel[i] + '1'], 172, 0, 556, 556, x, 806, 92, 92); } else if (i < mk) { c.save(); c.translate(x + 46, 852); [-1, 1].forEach(d => { c.save(); c.rotate(d * Math.PI / 4); box(-38, -6, 76, 12, RED); c.restore(); }); c.restore(); } else txt('' + (i + 1), x, 806, 92, 92, 44, 'rgba(243,234,208,0.3)', { font: 'Titre' }); }
      [0, 1, 2].forEach(i => c.drawImage(I['mini_pape_voyant_' + (i < p.scandals ? 1 : 0)], 1372 + i * 68, 628, 70, 70));
      const down = p.cool > 0.8; c.drawImage(I['mini_pape_bouton_' + (down ? 1 : 0)], 960 - 140, 852 - 126, 280, 227); if (isNew('press', p.cool > 0.8 ? 1 : 0)) snd(now, 'mini_gros_bouton', 0.9);
      p.lit.forEach((q, s) => { const w = q >= 0; if (w && !G['lit' + s] && s !== seat) snd(now, 'clic', 0.7, 0.7 + 0.12 * s); G['lit' + s] = w; }); doigts(now, n, p.lit);
      txt('Il faut ' + p.need + ' clics presque ensemble.', 1156, 731, 556, 30, 24, OCRE, { one: 1 });
    });
    if (!v.over && v.t >= 0) { box(640, 942, 640, 40, 'rgba(13,10,18,0.85)'); txt('Clic : passer à l\'antenne. Clic droit : crier « Maintenant ! ».', 648, 942, 624, 40, 24, CREAM, { one: 1 }); }
    pop(now); timer(1730, 662, v, now);
  };

  return {
    radio: { draw: radio, brief: now => { oeil(620, 350, 106, 0.5 + 0.3 * Math.sin(now * 1.4)); aiguille(0.5 + 0.28 * Math.sin(now * 0.9)); poupee(now, false, 0); touches({ keys: '000000000', jam: 0 }, now); alarmes(0, now); },
      words: v => [v.level === 2 ? "LA PORTE S'OUVRE" : v.radio.strikes >= 3 ? 'TROIS ALARMES' : 'LA VOIX SE TAIT', v.level === 2 ? 'Derrière, il y a la même pièce, et la même radio.' : v.radio.strikes >= 3 ? 'Le clavier ne répond plus.' : 'Le code est resté incomplet.'] },
    pape: { draw: pape, brief: now => { tele(100, 120, 900, 556, () => { plan('mini_pape_cam_00', 900, 556, 1.05, 0, 0, 1); plan('mini_pape_cam_01', 900, 556, 1.05, 0, 0, cl(Math.sin(now * 1.6) * 3 - 1, 0, 1)); c.drawImage(I.mini_garde_lignes, 0, 0); }); c.drawImage(I.mini_pape_bouton_0, 820, 726, 280, 227); },
      words: v => [v.pape.scandals >= 3 ? 'ANTENNE COUPÉE' : v.level === 2 ? 'LE MONDE A VU' : v.level === 1 ? "L'IMAGE ÉTAIT FLOUE" : 'IL A FINI SON DISCOURS', v.level === 2 ? 'Le Vatican parle d\'un problème d\'éclairage.' : v.level === 1 ? 'La moitié du monde y croit déjà.' : v.pape.scandals >= 3 ? 'Trois scandales, et la foule se lève.' : "Personne n'a rien remarqué."] }
  };
};
