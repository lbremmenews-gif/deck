// 31. « Ne cligne pas » : du jeu pur. La statue du couloir n'avance que si personne ne la regarde ; le Crapaud a promis de garder la gauche. 1 temps = 60 images (la musique du mini-jeu bat à la seconde).
(function () {
  const V = window.V, TR = window.TR, CN = window.CN, C = CN.col, E = CN.E, D = TR.D, L = V.L, INK = C.INK, { clamp, lerp, seg, hash } = CN;
  const PR = 'p_statue', U = 1920;
  // le déroulé : un temps par seconde
  const t = { clin1: 60, ouvre1: 90, clin2: 150, ouvre2: 180, avance: 240, personne: 270, regarde: 300, tour: 348, crapaud: 408, duel: 468, noir: 612, crap: 712, ouvre3: 792, cri: 800, large: 860, tard: 906, expres: 966, carton: 1044 }, A = V.appel(t.carton, [['06a', 20, { clic: 1 }], ['06b', 12]], { reste: 48 }), CLIGNE = V.mot(A.S, '06b', 1) + 17, N = A.N;
  // le couloir de gauche, plein écran
  const couloir = (c, n, z, dx, dy) => V.jeu(c, PR, n, -24 + (dx || 0), -40 + (dy || 0), 1128, 2000, { z: 1.108 * (z || 1), cx: 463 / U, cy: 532 / 1080 });
  // les images du jeu, plan par plan : [début, prise, première image]
  const nMain = f => f < t.clin1 ? 144 + f : f < t.ouvre1 ? 204 + f - t.clin1 : f < t.clin2 ? 234 + f - t.ouvre1 : f < t.ouvre2 ? 366 + f - t.clin2 : f < t.duel ? 396 + (f - t.ouvre2) * 0.7 : f < t.noir ? 504 + f - t.duel : f < t.ouvre3 ? Math.min(664, 648 + f - t.noir) : f < t.large ? Math.min(941, 880 + f - t.ouvre3) : Math.min(1058, 950 + (f - t.large) * 0.72);
  const nLigne = f => Math.round(520 + (f - t.tour) * 0.5); // les quatre cases des joueurs, quand le Crapaud vient de promettre
  const PLEINS = [[t.avance, 'p_plein_main'], [t.personne, 'p_plein_visage'], [t.regarde, 'p_plein_oeil']], plein = f => { let r = null; for (const q of PLEINS) if (f >= q[0] && f < t.tour) r = q; return r; };
  const BANDES = [['p_visage', 0, 116, -1], ['p_oeil', 24, 700, 1], ['p_mains', 48, 1284, -1]];
  // la ligne d'un joueur, prise dans la barre du bas du jeu (quatre cases de 480 de large)
  const ligne = (c, n, i, y, f, f0, k) => { const e = seg(f, f0, f0 + 7); if (e <= 0) return; const w = 1010 * (k || 1), h = w * 84 / 478, x = 540 - w / 2 + (1 - E.out4(e)) * (i % 2 ? 1200 : -1200); c.fillStyle = INK; c.fillRect(x - 9, y - 9, w + 18, h + 18); V.jeu(c, PR, n, x, y, w, h, { z: (w / (478 * 2)) / Math.max(w / 3840, h / 2160), cx: (480 * i + 1 + 239) / U, cy: (996 + 42) / 1080 }); };
  const sec = f => [[t.ouvre1, 16], [t.ouvre2, 30], [t.avance, 9], [t.personne, 9], [t.regarde, 9], [t.crapaud, 12], [t.duel + 7, 12], [t.duel + 31, 12], [t.duel + 55, 12], [t.cri, 44], [t.large, 16], [t.tard, 10], [t.expres, 14], [t.carton, 14], [CLIGNE + 3, 44]].reduce((a, [q, k]) => { const s = V.sec(f, q, k, k > 40 ? 34 : 14); return [a[0] + s[0], a[1] + s[1]]; }, [0, 0]);
  V.film('statue', { images: N, appel: A,
    prises: f => { const n = nMain(f), p = plein(f), r = [[PR, n]]; if (p) r[0] = [p[1], 398 + f - p[0]]; if (f >= t.duel && f < t.noir) { r.length = 0; for (const b of BANDES) if (f >= t.duel + b[1]) r.push([b[0], 504 + f - t.duel]); if (f < t.duel + 60) r.push([PR, 504 + f - t.duel]); } if (f >= CLIGNE) { r.length = 0; r.push([PR, Math.min(941, 888 + f - CLIGNE)]); } else if (f >= t.large) r.push([PR, 938]); if (f >= t.tour && f < t.duel) r.push([PR, nLigne(f)]); return r; },
    dessine: (c, f) => {
      const [sx, sy] = sec(f), n = nMain(f), p = plein(f); c.save(); c.translate(sx, sy);
      if (p) { const e = f - p[0]; const m = p[1] === 'p_plein_oeil' ? 6 : 28; V.jeu(c, p[1], 398 + e, -m, -m * 1.78, 1080 + 2 * m, 1920 + 3.56 * m, { z: lerp(1.16, 1, E.out4(seg(e, 0, 8))) }); }
      else if (f < t.duel) { const z = f >= t.ouvre2 ? lerp(1.5, 1, E.out4(seg(f, t.ouvre2, t.ouvre2 + 12))) : f >= t.ouvre1 ? lerp(1.2, 1, E.out4(seg(f, t.ouvre1, t.ouvre1 + 10))) : 1; couloir(c, n, z, 0, 0);
        if (f >= t.tour) { const a = E.out4(seg(f, t.tour, t.tour + 8)); c.fillStyle = 'rgba(13,11,16,' + 0.55 * a + ')'; c.fillRect(-60, -60, 1200, 2040); for (let i = 0; i < 4; i++) { const v = f >= t.crapaud && i === 1; if (!v) { c.globalAlpha = f >= t.crapaud ? 0.45 : 1; ligne(c, nLigne(f), i, 790 + i * 200, f, t.tour + 6 + i * 9); c.globalAlpha = 1; } } if (f >= t.crapaud) ligne(c, nLigne(f), 1, 980, f, t.crapaud - 30, lerp(1.22, 1.05, E.out4(seg(f, t.crapaud, t.crapaud + 9)))); } }
      else if (f < t.noir) { if (f < t.duel + 60) couloir(c, n, 1.02); c.fillStyle = f < t.duel + 60 ? 'rgba(13,11,16,.72)' : '#0d0b10'; c.fillRect(-60, -60, 1200, 2040); // le duel : ses yeux, ton œil, ses mains
        BANDES.forEach(([q, d, y, sg]) => { const e = f - t.duel - d; if (e < 0) return; const x = sg * 1300 * (1 - E.out4(seg(e, 0, 8))), u = seg(f, t.duel + 72, t.noir), pas = Math.floor((f - t.duel - 72) / 12), z = 1.03 + (u > 0 ? 0.06 * (pas + 1) : 0) + 0.04 * (u > 0 ? 1 - seg((f - t.duel - 72) % 12, 0, 6) : 0); c.fillStyle = C.CREAM; c.fillRect(x - 60, y - 10, 1200, 540); V.jeu(c, q, 504 + f - t.duel, x - 60, y, 1200, 520, { z, cy: q === 'p_oeil' ? 0.5 : 0.46 }); }); }
      else if (f < t.large) { const cri = f >= t.cri, e = f - t.cri; if (!cri) couloir(c, n, 1); else V.jeu(c, PR, n, -60, -70, 1200, 2060, { z: 0.9 * lerp(1.75, 1.06, E.out4(seg(e, 0, 9))) * (1 + 0.012 * Math.sin(e * 2.3)), cx: 960 / U, cy: 640 / 1080 }); if (cri && e < 5) { c.fillStyle = e % 4 < 2 ? 'rgba(255,60,40,.55)' : 'rgba(255,250,230,.35)'; c.fillRect(-60, -60, 1200, 2040); } }
      else if (f >= CLIGNE) { const e = f - CLIGNE; V.jeu(c, PR, Math.min(941, 888 + e), -60, -70, 1200, 2060, { z: 0.9 * lerp(1.75, 1.06, E.out4(seg(e, 3, 12))) * (1 + 0.012 * Math.sin(e * 2.3) * (1 - seg(e, 20, 40))), cx: 960 / U, cy: 640 / 1080 }); }
      else { V.jeu(c, PR, 938, -60, -70, 1200, 2060, { z: 1.25, cx: 960 / U, cy: 640 / 1080 }); c.fillStyle = 'rgba(13,11,16,.8)'; c.fillRect(-60, -60, 1200, 2040); // l'écran entier du jeu, tel quel
        const k = lerp(1.12, 1, E.out4(seg(f, t.large, t.large + 9))), w = 1080 * k, h = 607.5 * k, y = 560; c.fillStyle = C.CREAM; c.fillRect(540 - w / 2 - 20, y - 10, w + 40, h + 20); V.jeu(c, PR, n, 540 - w / 2, y, w, h, { z: 1 }); if (f >= t.tard && f < A.f0 + 4) ligne(c, n, 1, 1226, f, t.tard, lerp(1.22, 1.03, E.out4(seg(f, t.tard + 4, t.tard + 13)))); }
      c.restore();
      // les mots
      const m = (s, a, b, y, ta, o) => { if (f >= a && f < b) V.mots(c, s, 540, y, ta, f, a, Object.assign({ large: 980 }, o)); };
      if (f < t.clin1 + 7) { V.mots(c, L('DON’T', 'NE'), 540, L(330, 330), L(200, 170), f, null, { large: 980 }); V.mots(c, L('_BLINK._', '_CLIGNE PAS._'), 540, L(540, 510), L(270, 190), f, null, { large: 1000 }); }
      m(L('WAIT. DID IT JUST', 'ATTENDS. ELLE VIENT DE'), t.ouvre1 + 10, t.clin2 + 6, 420, L(118, 104), { k0: 1.1 }); m(L('MOV—', 'BOU—'), t.ouvre1 + 36, t.clin2 + 6, 580, 150);
      m(L('_OH NO._', '_OH NON._'), t.ouvre2 + 6, t.avance, 1560, 190);
      m(L('IT ONLY *MOVES*', 'ELLE N’*AVANCE*'), t.avance, t.personne, 1500, 140); m(L('WHEN *NO ONE*', 'QUE SI *PERSONNE*'), t.personne, t.regarde, 1500, 140); m(L('IS *LOOKING.*', 'NE LA *REGARDE.*'), t.regarde, t.tour, 380, 140);
      m(L('SO YOU TAKE TURNS.', 'ALORS ON SE RELAIE.'), t.tour, t.crapaud, 560, 124); m(L('GOOD. *THANKS, TOAD.*', 'PARFAIT. *MERCI, CRAPAUD.*'), t.crapaud + 4, t.duel, 560, 124);
      if (f >= t.duel && f < t.noir) { m(L('YOUR EYES DRY OUT.', 'TES YEUX SÈCHENT.'), t.duel + 26, t.duel + 72, 668, 104, { trait: 26 }); m(L('DON’T.', 'NE'), t.duel + 72, t.noir, 668, 150); m(L('_BLINK._', '_CLIGNE PAS._'), t.duel + 96, t.noir, 1252, L(190, 160)); }
      m(L('AAAH…', 'AAAH…'), t.noir + 16, t.noir + 52, 800, 150); m(L('SO MUCH BETTER.', 'ÇA FAIT DU BIEN.'), t.noir + 52, t.crap, 800, 124); m(L('…TOAD?', '…CRAPAUD ?'), t.crap, t.ouvre3 + 4, 800, 150);
      m(L('*TOAD.*', '*CRAPAUD.*'), t.large + 6, t.tard, 400, 170); m(L('NOW HE TELLS YOU.', 'C’EST MAINTENANT QU’IL LE DIT.'), t.tard + 8, t.expres, 400, 124); m(L('_ON PURPOSE?_', '_IL L’A FAIT EXPRÈS ?_'), t.expres, t.carton, 400, 170);
      V.paupieres(c, f < CLIGNE ? E.in2(seg(f, CLIGNE - 6, CLIGNE - 1)) : 1 - E.out3(seg(f, CLIGNE + 2, CLIGNE + 8))); V.souhait(c, f, A, { y: 250, b: 1470, sy: 1300 });
      V.grain(c, 0.28);
    },
    sons: () => { const s = []; const sn = (f, nom, g, pano, demi, d, o) => s.push([Math.round(f), nom, g || 0, pano || 0, demi || 0, d || 0, o || {}]);
      sn(0, 'sourd', -1, 0, 0); sn(t.ouvre1 + 2, 'choc', -3, 0, -2, 1.1, { taille: 0.7 }); sn(t.ouvre1 + 36, 'tic', -4); sn(t.ouvre2 + 2, 'choc', 4, 0, -4, 1.8, { taille: 1, baisse: 4 }); sn(t.ouvre2 + 2, 'braam', -3, 0, 0, 1.3);
      [[t.avance, 0], [t.personne, 2], [t.regarde, 4]].forEach(([f, d]) => sn(f, 'choc', -4, 0, d - 3, 0.7, { taille: 0.4 })); [0, 1, 2, 3].forEach(i => sn(t.tour + 6 + i * 9, 'glisse', -7, i % 2 ? 0.5 : -0.5, i, 0.2)); sn(t.crapaud, 'jeu:mini_cri', 3, 0, -2); sn(t.crapaud + 4, 'pop', -4);
      BANDES.forEach(([, d], i) => { sn(t.duel + d, 'glisse', -3, i % 2 ? 0.6 : -0.6, -i, 0.25); sn(t.duel + d + 6, 'choc', 0, 0, -i * 2, 1, { taille: 0.65 }); }); for (let i = 0; i < 6; i++) sn(t.duel + 72 + i * 12, 'tambour', -4 + i, 0, i * 0.5); sn(t.noir - 46, 'aspire', 0, 0, 0, 0.75);
      // dans le noir : la pierre qui racle, de plus en plus près
      [[34, -11], [66, -8], [92, -5], [114, -2], [132, 1], [147, 3], [160, 5], [171, 6]].forEach(([d, g], i) => sn(t.noir + d, 'jeu:mini_pierre', g, (i % 2 ? 0.3 : -0.3) * (1 - i / 8), -i * 0.4)); sn(t.cri, 'jeu:mini_cri_pierre', 7, 0, 0); sn(t.cri, 'choc', 5, 0, -5, 2.2, { taille: 1, baisse: 6 }); sn(t.cri, 'rugit', 0, 0, 2, 1.1);
      sn(t.large, 'claque', -4, 0, -4); sn(t.tard, 'jeu:mini_cri', 5, 0, -1); sn(t.tard + 5, 'pop', -2, 0, -3); sn(t.expres, 'choc', 1, 0, -5, 1.4, { taille: 0.8 }); sn(CLIGNE - 6, 'oeil_ferme', 0, 0, -3, 0.2); sn(CLIGNE + 2, 'jeu:mini_cri_pierre', 6, 0, 0); sn(CLIGNE + 2, 'choc', 4, 0, -5, 1.8, { taille: 1, baisse: 6 }); sn(CLIGNE + 2, 'rugit', -2, 0, 2, 0.9); return s; },
    jeu: () => [[PR, 0, 144, 204, 1, { mini_cri: null }, 0], [PR, t.clin1, 204, 234, 1, { mini_cri: null }, 4], [PR, t.ouvre1, 234, 294, 1, { mini_cri: null, mini_pierre: null }, 3], [PR, t.clin2, 366, 396, 1, { mini_cri: null }, 5], [PR, t.ouvre2, 396, 420, 1, { mini_cri: null }, 3], [PR, t.noir, 645, 664, 1, { mini_cri: null, mini_pierre: null }, 6]],
    musique: () => [['jeu:zone_secrete', 0.5, 0, t.ouvre2 - 2, -3, 0.0, 0.05], ['jeu:zone_secrete', 0.5 + (t.ouvre2 + 30) / 60, t.ouvre2 + 30, t.noir, -3, 0.25, 0.04], ['jeu:zone_secrete', 24.5, t.carton, N, -4, 0.02, 0.3]] });
})();
