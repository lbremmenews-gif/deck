// Vérifie que les boucles de repos des cartes animées se referment sans saut (demande de Loïc du 13 décembre : « des loops parfaites »).
//   node outils/boucles.js [cartes|evenements|melchisedech|familiers|tout] [noms séparés par des virgules] [seuil]
// Pour chaque planche :
//   couture : l'image « une boucle plus tard » (12 images = 1 s pour une carte et Melchisédech fusionné, 36 images = 2π s pour une carte
//             d'événement), tracé compris, comparée à l'image 0. Écart moyen par pixel (0 à 255) et nombre de pixels qui diffèrent de plus de 8.
//             Une boucle parfaite donne 0 : le jeu repasse de la dernière image à la première comme d'une image à la suivante.
//   pas      : le mouvement d'une image à la suivante dans l'ordre où le jeu les joue (… 10, 11, 0, 1 …), tracé figé pour ne voir que ce qui bouge.
//             « retour » = le pas 11 → 0 rapporté au pas médian ; les pas anormaux (plus de seuil × la médiane) sont listés :
//             un clignement, une lampe qui s'allume, le marteau qui tremble en sont ; un objet qui saute ou toute la carte qui tremble, non.
//   bord     : les pas où le cadre de la carte bouge alors que le tracé est figé. Le cadre est dessiné après l'image (card()) : s'il bouge,
//             quelque chose a usé plus ou moins de hasard à cette image (une forme sautée, un œil fermé dessiné autrement) et tout le trait
//             de la carte tremble d'un coup. Aucun pas ne doit apparaître ici.
// Les familiers du Serpent n'ont que les pas (leur boucle calme 0–7 est écrite en sinus de f / 8 tours, elle se referme par construction).
// Sortie : une ligne par planche ; code de retour 1 si une couture n'est pas nulle.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
const VFX = path.resolve(__dirname, '..'), CIN = path.join(VFX, 'cinematiques');
(async () => {
  const what = process.argv[2] || 'tout', pick = process.argv[3] && process.argv[3] !== '-' ? process.argv[3].split(',') : null, TH = +(process.argv[4] || 2.2);
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.join(VFX, 'cards.js') });
  await p.addScriptTag({ path: path.join(VFX, 'familiersanim.js') });
  const wantFu = what === 'melchisedech' || what === 'tout';
  if (wantFu) for (const f of ['moteur.js', 'acteurs.js', 'gestes.js', 'fusion.js']) await p.addScriptTag({ path: path.join(CIN, f) });
  const res = await p.evaluate(([what, pick, TH]) => {
    const c = document.createElement('canvas'); c.width = 512; c.height = 800; const x = c.getContext('2d', { willReadFrequently: true });
    const grab = (w, h, draw) => { if (c.width !== w) c.width = w; if (c.height !== h) c.height = h; x.setTransform(1, 0, 0, 1, 0, 0); x.globalAlpha = 1; x.clearRect(0, 0, w, h); draw(); return x.getImageData(0, 0, w, h).data; };
    const mad = (a, b) => { let s = 0; for (let i = 0; i < a.length; i += 4) s += Math.abs(a[i] - b[i]) + Math.abs(a[i + 1] - b[i + 1]) + Math.abs(a[i + 2] - b[i + 2]) + Math.abs(a[i + 3] - b[i + 3]); return s / (a.length / 4) / 4; };
    // l'écart sur les deux bandes du cadre (x < 34 et x > 478) : rien n'y bouge, seul le tremblé du cadre peut y changer
    const edge = (a, b, w) => { let s = 0, n = 0; for (let i = 0; i < a.length; i += 4) { const px = (i / 4) % w; if (px >= 34 && px < w - 34) continue; s += Math.abs(a[i] - b[i]) + Math.abs(a[i + 1] - b[i + 1]) + Math.abs(a[i + 2] - b[i + 2]); n++; } return s / Math.max(n, 1) / 3; };
    const big = (a, b) => { let n = 0; for (let i = 0; i < a.length; i += 4) if (Math.max(Math.abs(a[i] - b[i]), Math.abs(a[i + 1] - b[i + 1]), Math.abs(a[i + 2] - b[i + 2]), Math.abs(a[i + 3] - b[i + 3])) > 8) n++; return n; };
    // fr(k, boil) : l'image k (k = N pour « une boucle plus tard »), boil = tracé réel ou figé
    const study = (name, N, fr, seam) => {
      const still = []; for (let k = 0; k < N; k++) still.push(fr(k, false));
      const steps = []; for (let k = 0; k < N; k++) steps.push(mad(still[k], still[(k + 1) % N]));
      const sorted = steps.slice().sort((a, b) => a - b), med = sorted[Math.floor(N / 2)];
      const odd = []; steps.forEach((s, k) => { const lab = k + '→' + ((k + 1) % N); if (med > 0.02 && s > TH * med && s > 0.3) odd.push(lab + ' ×' + (s / med).toFixed(1)); else if (med <= 0.02 && s > 0.3) odd.push(lab + ' ' + s.toFixed(2)); });
      const edges = []; if (seam) for (let k = 0; k < N; k++) if (edge(still[k], still[(k + 1) % N], 512) > 0.05) edges.push(k + '→' + ((k + 1) % N));
      const out = { name, med: +med.toFixed(3), wrap: +(steps[N - 1] / Math.max(med, 1e-6)).toFixed(2), odd, edges };
      if (seam) { const a = fr(N, true), z = fr(0, true); out.seam = +mad(a, z).toFixed(3); out.px = big(a, z); }
      return out;
    };
    const out = [];
    const want = k => what === 'tout' || what === k;
    if (want('cartes') || want('evenements')) {
      const flips = window.cardNames.concat(window.fezNames || [], window.demonNames || [], window.forgeNames || [], window.prisonNames || [], window.robotNames || [], window.shadowNames || []).filter((n, i, a) => a.indexOf(n) === i && n.indexOf('evt_') !== 0);
      const evts = (window.eventNames || []).map(n => 'evt_' + n);
      let names = (want('cartes') ? flips : []).concat(want('evenements') ? evts : []);
      if (pick) names = names.filter(n => pick.indexOf(n) >= 0);
      for (const name of names) {
        const evt = name.indexOf('evt_') === 0, N = evt ? 36 : 12, L = evt ? Math.PI * 2 : 1, per = evt ? 3 : 4;
        out.push(study(name, N, (k, real) => grab(512, 800, () => window.drawCard(name, x, 'idle', k / N * L, 0, real ? Math.floor(k / per) % 3 : 0)), true));
      }
    }
    if (want('melchisedech') && window.CN && window.CN.Fu) {
      const FR = { snake: 'serpent', toad: 'crapaud', rat: 'rat', owl: 'hibou', fish: 'poisson', dog: 'chien' };
      for (const an in FR) {
        const name = 'melchisedech_' + FR[an]; if (pick && pick.indexOf(name) < 0) continue;
        out.push(study(name, 12, k => grab(512, 800, () => { const G = window.CN.G; G.ctx = x; G.u = 1; G.lwk = 1; G.t = k / 12; G.boil = 0; G.loop = 1; try { window.CN.Fu.card(an, window.CN.Fu.idle(k / 12), { k: 1 }); } finally { G.loop = 0; } }), true));
      }
    }
    if (want('familiers') && window.famAnim) {
      const A = window.famAnim;
      for (const id of A.names) { if (pick && pick.indexOf(id) < 0) continue;
        const r = study('familier_' + id, 8, k => grab(A.frame, A.frame, () => A.draw(x, id, 'repos', k % 8, 0)), false);
        r.boil = [0, 1, 2, 3, 4, 5, 6, 7].map(g => Math.floor(g / 2) % 4).join('');   // le tracé de la boucle calme (voir famAnim.draw)
        out.push(r); }
    }
    return out;
  }, [what, pick, TH]);
  let bad = 0;
  for (const r of res) {
    if (r.seam !== undefined && (r.px > 0 || r.seam > 0.02)) bad++;
    console.log([r.name.padEnd(26), r.seam !== undefined ? 'couture ' + String(r.seam).padStart(6) + ' (' + String(r.px).padStart(5) + ' px)' : 'couture   (par construction)', ' pas médian', String(r.med).padStart(6), ' retour', String(r.wrap).padStart(5), r.boil ? ' tracés ' + r.boil : '', r.odd.length ? '  pas anormaux : ' + r.odd.join(' ') : '', r.edges && r.edges.length ? '  CADRE QUI BOUGE : ' + r.edges.join(' ') : ''].join(' '));
  }
  console.log(res.length + ' planches, ' + (bad ? bad + ' coutures à reprendre' : 'toutes les coutures sont nulles'));
  await b.close(); process.exit(bad ? 1 : 0);
})();
