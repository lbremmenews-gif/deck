// Aperçu d'un mini-jeu en film, sans Unity : une partie jouée par des robots (Sim minijeux trace) et l'écran tel que CombatScreen.Live*.cs le pose.
//   dotnet Deck.Sim.dll minijeux trace ouija 3 2 > trace.json ; node minijeuxfilm.js trace.json <siège> sortie.mp4 [image seule en secondes, sinon le film]
// Mêmes mesures que le C# : si l'un change, l'autre aussi. Les bruits du jeu sont mêlés au film.
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), cp = require('child_process');
const RES = path.resolve(__dirname, '../../Unity/Assets/_Project/Resources'), ART = path.resolve(__dirname, '../../Unity/Assets/_Project/Art');
const [, , traceF, seatS, out, still] = process.argv; const seat = +seatS, tr = JSON.parse(fs.readFileSync(traceF)), W = 1280, H = 720, FPS = 30, BRIEF = 4.5;
const HEROES = ['crapaud', 'rat', 'hibou', 'serpent'], NAMES = ['CRAPAUD', 'RAT', 'HIBOU', 'SERPENT'];
// Les textes et les mesures de la consigne viennent du jeu : ArcanaGame.Live.cs (titre, étapes, gestes, lot) et CombatScreen.LiveBrief.cs (« Lb… », la souris de chaque geste, la couleur).
const CS = path.resolve(__dirname, '../../Unity/Assets/_Project/Scripts'), REGLES = fs.readFileSync(CS + '/Rules/Flow/ArcanaGame.Live.cs', 'utf8'), FEUILLE = fs.readFileSync(CS + '/UI/CombatScreen.LiveBrief.cs', 'utf8');
const T = (() => {
  const m = new RegExp('\\{ "' + tr.id + '", new LiveText \\{ Title = "([^"]+)",\\s+Rule = "([^"]+)",\\s+Hand = "([^"]+)"').exec(REGLES), look = new RegExp('\\{ "' + tr.id + '", \\("(\\w+)", 0x(\\w{6})\\) \\}').exec(FEUILLE), coupe = q => q.split(/(?<=\.)\s+/);
  const lot = (new RegExp('case "' + tr.id + '": return ([^;]+);').exec(REGLES) || /default: return ([^;]+);/.exec(REGLES))[1], K = new Proxy({}, { get: (_, n) => +new RegExp('\\b' + n + ' = (\\d+)').exec(REGLES)[1] });
  return { titre: m[1], etapes: coupe(m[2]), gestes: coupe(m[3]), main: m[3], lot: new Function('LiveK', 'return ' + lot)(K), souris: look[1].toLowerCase(), teinte: '#' + look[2], C: Object.fromEntries([...FEUILLE.matchAll(/\b(Lb[A-Z]\w*) = ([\d.]+)f/g)].map(q => [q[1], +q[2]])) };
})();
(async () => {
  const b64 = f => fs.readFileSync(f).toString('base64');
  const F = { Titre: 'MelchisedecTitre-SemiBold.ttf', Texte: 'MelchisedecTexte-Medium.ttf', Gras: 'MelchisedecTexte-Bold.ttf', Serif: 'DejaVuSerif.ttf', SerifB: 'DejaVuSerif-Bold.ttf' };
  let css = ''; for (const k in F) css += '@font-face{font-family:"' + k + '";src:url(data:font/ttf;base64,' + b64(path.join(ART, 'Fonts', F[k])) + ');}\n';
  const imgs = {}, needed = f => f.startsWith('mini_' + tr.id) || f.startsWith('mini_bulle') || f.startsWith('mini_garde_lignes') || (tr.id === 'ouija' && f.startsWith('mini_flamme')) || (['radio', 'chambre', 'seau', 'chaine', 'tricycle'].includes(tr.id) && f.startsWith('mini_ouija_patte')) || (['etables', 'machin', 'passager', 'cube', 'bois', 'chaine', 'tricycle'].includes(tr.id) && /^(lien_rond_|mini_rond)/.test(f)) || (tr.id === 'chaine' && f.startsWith('mini_lueur')) || (tr.id === 'bois' && f.startsWith('mini_cassette_neige'));   // seulement les images de ce jeu
  for (const f of fs.readdirSync(RES + '/Ui')) if (needed(f) && f.endsWith('.png')) imgs[f.slice(0, -4)] = 'data:image/png;base64,' + b64(RES + '/Ui/' + f);
  for (const f of fs.readdirSync(RES + '/Decors')) if (needed(f) && f.endsWith('.jpg')) imgs[f.slice(0, -4)] = 'data:image/jpeg;base64,' + b64(RES + '/Decors/' + f);
  for (const h of HEROES) imgs['carte_' + h] = 'data:image/png;base64,' + b64(ART + '/Placeholders/carte_' + h + '.png');
  for (const n of ['paquet_feuille', 'paquet_bandeau', 'consigne_rond', 'ruban_titre', 'souris_g', 'souris_t', 'souris_m', 'souris_d', 'souris_n']) imgs[n] = 'data:image/png;base64,' + b64([RES + '/Ui/', ART + '/UI/'].map(d => d + n + '.png').find(q => fs.existsSync(q)));
  imgs.visee_point = 'data:image/png;base64,' + b64(ART + '/UI/visee_point.png'); imgs.bouton_rouge = 'data:image/png;base64,' + b64(ART + '/UI/bouton_rouge.png');
  const ouvre = async () => {
  const b = await chromium.launch(), p = await b.newPage({ viewport: { width: W, height: H } });
  p.on('pageerror', e => console.log('ERR', e.message)); p.on('console', m => { if (m.type() === 'error') console.log('ERR', m.text()); });
  await p.setContent('<html><head><style>' + css + 'body{margin:0}</style></head><body><canvas id=c width=' + W + ' height=' + H + '></canvas></body></html>');
  for (const f of ['minijeuxfilm2.js', 'minijeuxfilm3.js', 'minijeuxfilm4.js', 'minijeuxfilm5.js', 'minijeuxfilm6.js', 'minijeuxfilm7.js', 'minijeuxfilm8.js', 'minijeuxfilm9.js', 'minijeuxfilm10.js', 'minijeuxfilm11.js', 'minijeuxfilm12.js', 'tricycle3d.js', 'minijeuxfilm13.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  await p.evaluate(async ([imgs, tr, seat, HEROES, NAMES, T, fonts, W, BRIEF, FPS]) => {
    await Promise.all(fonts.map(f => document.fonts.load('30px "' + f + '"')));
    const I = {}; for (const k in imgs) { const im = new Image(); im.src = imgs[k]; await im.decode(); I[k] = im; }
    const cv = document.getElementById('c'), c = cv.getContext('2d', { alpha: false }), K = W / 1920;
    const INK = '#1d1a23', CREAM = '#f3ead0', OCRE = '#d9a531', RED = '#c73d2b', HOT = '#f0624a', TAU = Math.PI * 2, cl = (v, a, b) => Math.max(a, Math.min(b, v)), lerp = (a, b, t) => a + (b - a) * t, toward = (a, b, d) => a < b ? Math.min(b, a + d) : Math.max(b, a - d);
    const box = (x, y, w, h, f) => { c.fillStyle = f; c.fillRect(x, y, w, h); };
    const obox = (x, y, w, h, f, lw) => { box(x - lw, y - lw, w + 2 * lw, h + 2 * lw, INK); box(x, y, w, h, f); };
    // la pièce posée comme ToyPiece : coin (x, y), taille, point d'attache, échelle, angle
    const piece = (n, x, y, w, h, px = 0.5, py = 0.5, s = 1, rot = 0, sx = 1, filter) => { c.save(); c.translate(x + px * w, y + py * h); c.rotate(rot); c.scale(s * sx, s); if (filter) c.filter = filter; c.drawImage(I[n], -px * w, -py * h, w, h); c.restore(); };
    const wrap = (s, w) => { const o = []; for (const par of s.split('\n')) { let l = ''; for (const m of par.split(/(?<!\u00a0) (?![?!:;»])/)) { if (l && c.measureText(l + ' ' + m).width > w) { o.push(l); l = m; } else l = l ? l + ' ' + m : m; } o.push(l); } return o; };
    const txt = (s, x, y, w, h, size, col, o = {}) => {
      if (!s) return; let z = size, ls; const f = o.font || (o.thin ? 'Serif' : 'SerifB');
      for (; ; z -= 1) { c.font = (o.it ? 'italic ' : '') + z + 'px "' + f + '"'; ls = o.one ? [s] : wrap(s, w); if ((ls.length * z * 1.2 <= h + 4 && ls.every(l => c.measureText(l).width <= w)) || z < 11) break; }
      c.fillStyle = col; c.textBaseline = 'middle'; c.textAlign = o.al || 'center'; const X = o.al === 'left' ? x : o.al === 'right' ? x + w : x + w / 2;
      ls.forEach((l, i) => { const Y = y + h / 2 + (i - (ls.length - 1) / 2) * z * 1.2; if (o.stroke) { c.lineWidth = o.stroke; c.strokeStyle = INK; c.lineJoin = 'round'; c.strokeText(l, X, Y); } c.fillText(l, X, Y); });
    };
    const id = tr.id, G = window.S = { sounds: [], shakeAt: -9, amp: 0, scareAt: -99, popAt: -9, lid: 0, dark: [0, 0], slide: [0, 0], was: [false, false, false], seenAt: [-9, -9, -9], beam: 0, offA: 0, old: {}, barks: {}, bubAt: {}, count: -1, left: -1, overAt: -1 };
    const snd = (t, n, v = 1, r = 1) => G.sounds.push([t, n, v, r]), shake = (t, a) => { G.shakeAt = t; G.amp = a; };
    const isNew = (k, v) => { const o = G.old[k]; G.old[k] = v; return o !== undefined && v > o; };
    const spot = l => { const u = (l % 13 - 6) / 6; return [960 + 640 * u, (l < 13 ? 440 : 610) + 70 * u * u]; };
    const CB = [[92, 535], [124, 725], [84, 907]];
    const candles = (now, lit) => CB.forEach((q, i) => { const on = i >= 3 - lit; piece(on ? 'mini_ouija_bougie_1' : 'mini_ouija_bougie_0', q[0] - 45, q[1] - 174, 90, 180); if (on) { c.save(); c.translate(q[0], q[1] - 105); c.scale(1, 1 + 0.08 * Math.sin(now * 5 + i)); c.drawImage(I['mini_flamme_' + ((Math.floor(now * 9) + i) % 3)], -60, -112, 120, 150); c.restore(); } });
    const angel = (k, side, d) => { const t = 1 - cl(d / 100, 0, 1), s = 2.1 / (1 + d / 100 * 11), g = lerp(0.42, 1, cl((s - 0.17) * 1.8, 0, 1)); c.save(); c.beginPath(); c.rect(side * 960, 0, 960, 1080); c.clip(); piece('mini_statue_' + k, 480 + side * 960 - 380, 420 + (548 + 262 * t) * s - 960, 760, 960, 0.5, 1, s, 0, 1, 'brightness(' + g.toFixed(2) + ')'); c.restore(); };
    const timer = (cx, cy, v, t) => { if (v.over) return; obox(cx - 62, cy - 38, 124, 76, '#0d0a12', 3); const n = Math.ceil(v.left); if (G.left > n && n <= 10 && n > 0 && !v.over) snd(t, 'tictac', 0.4); G.left = n; txt('' + n, cx - 62, cy - 36, 124, 76, 48, n <= 10 ? HOT : CREAM); };
    const lidCol = { crapaud: '#183624', rat: '#413a37', hibou: '#44403e', serpent: '#0d192f' };
    const CAMS = ['LE HALL', "L'ESCALIER", 'LA BUANDERIE', 'LE BAZAR'];

    const strip = (now, v, brief) => {
      box(0, 984, 1920, 96, '#0d0a12'); box(0, 984, 1920, 4, OCRE);
      for (let s = 0; s < 4; s++) {
        const x = s * 480; c.drawImage(I['carte_' + HEROES[s]], x + 18, 994, 52, 81); const me = s === seat, b = v && v.barks.find(k => k.seat === s);
        if (brief !== undefined) { const r = brief > 1 + s * 0.7; txt(NAMES[s] + (me ? ' (TOI)' : ''), x + 88, 1000, 370, 36, 24, me ? OCRE : CREAM, { al: 'left', one: 1 }); txt(r ? 'EST PRÊT' : 'LIT LA CONSIGNE', x + 88, 1036, 370, 28, 17, me ? OCRE : CREAM, { al: 'left', one: 1 }); continue; }
        if (!b) { txt(NAMES[s] + (me ? ' (TOI)' : ''), x + 88, 1006, 370, 50, 24, me ? OCRE : CREAM, { al: 'left', one: 1 }); continue; }
        if (G.barks[s] !== b.serial) { G.barks[s] = b.serial; G.bubAt[s] = now; snd(now, 'mini_cri', 0.6, 0.85 + 0.13 * s); }
        const u = cl((now - G.bubAt[s]) / 0.16, 0, 1), k = 0.6 + 0.4 * u + 0.12 * Math.sin(u * Math.PI); c.save(); c.translate(x + 76 + 63, 978 + 99); c.scale(k, k); c.drawImage(I.mini_bulle, -63, -99, 396, 99); txt(b.text, -49, -93, 366, 62, 25, INK, { font: 'SerifB', one: 1 }); c.restore();
      }
    };
    const world = (now, fn) => { const s = (now - G.shakeAt) / 0.45, a = s >= 0 && s < 1 ? G.amp * (1 - s) : 0; c.save(); c.translate(a * Math.sin(now * 71), a * Math.cos(now * 57)); c.drawImage(I['mini_' + id], 0, 0); fn(); c.restore(); };
    const teintes = {}, teinte = (n, col) => { const k = n + col; if (teintes[k]) return teintes[k]; const im = I[n], m = document.createElement('canvas'); m.width = im.width; m.height = im.height; const g = m.getContext('2d'); g.drawImage(im, 0, 0); g.globalCompositeOperation = 'multiply'; g.fillStyle = col; g.fillRect(0, 0, m.width, m.height); g.globalCompositeOperation = 'destination-in'; g.drawImage(im, 0, 0); return teintes[k] = m; };
    const pop = now => { // le mot est sur un ruban, à sa largeur, sans sortir de l'écran (LivePopBuild)
      const u = (now - G.popAt) / 1.1; if (u < 0 || u >= 1) return; c.font = '68px "SerifB"'; const w = Math.max(260, c.measureText(G.popT).width + 5 * G.popT.length + 190), half = w * 0.55 + 20, k = u < 0.12 ? 0.5 + 0.65 * u / 0.12 : 1.15 - 0.15 * cl((u - 0.12) / 0.15, 0, 1);
      c.save(); c.globalAlpha = 1 - cl((u - 0.75) / 0.25, 0, 1); c.translate(cl(G.popX, half, 1920 - half), Math.max(150, G.popY - 60 * u)); c.scale(k, k); c.drawImage(teinte('ruban_titre', G.popC), -w / 2, -64, w, 128); c.letterSpacing = '5px'; txt(G.popT, -w / 2, -66, w, 128, 68, parseInt(G.popC.slice(3, 5), 16) > 127 ? INK : CREAM, { one: 1 }); c.letterSpacing = '0px'; c.restore();
    };
    const doPop = (t, x, y, s, col) => { G.popAt = t; G.popX = x; G.popY = y; G.popT = s; G.popC = col; };

    const ouija = (now, v) => {
      const o = v.ouija; let dx, dy;
      world(now, () => {
        candles(now, o.candles); const j = o.shake * 7, x = dx = o.x + j * Math.sin(now * 47), y = dy = o.y + j * Math.cos(now * 39);
        for (let s = 0; s < 4; s++) { const rel = (s - seat + 4) % 4, h = HEROES[s], tip = h === 'serpent' ? 0.45 : 0.5, b = 3 * Math.sin(now * 1.9 + s * 1.7), q = [[x + 40 + b, y + 66, 0], [x - 62, y + 6 + b, Math.PI / 2], [x - 8 + b, y - 66, Math.PI], [x + 62, y + 6 + b, -Math.PI / 2]][rel]; piece('mini_ouija_patte_' + h, q[0] - tip * 200, q[1] - 0.11 * 262, 200, 262, tip, 0.11, 1, q[2]); }
        piece('mini_ouija_goutte', x - 93.5, y - 216 * 130 / 300, 187, 216, 0.5, 130 / 300, 1, cl((o.x - (G.px === undefined ? o.x : G.px)) * 0.02, -0.24, 0.24)); G.px = o.x;
        if (o.dwell > 0.02) for (let i = 0; i < Math.ceil(o.dwell * 16); i++) { const a = i / 16 * TAU; c.fillStyle = RED; c.beginPath(); c.arc(x + Math.sin(a) * 52, y - Math.cos(a) * 52, 6, 0, TAU); c.fill(); }
        box(-40, -40, 2000, 1160, 'rgba(8,5,15,' + (3 - o.candles) * 0.2 + ')');
      });
      txt('« ' + o.question + ' »', 300, 74, 1320, 62, 42, CREAM, { thin: 1, it: 1 });
      for (let i = 0; i < 6; i++) { const done = i < o.done, kn = o.known[i] === '1', k = i === o.done && !v.over ? 1.08 + 0.05 * Math.sin(now * 6) : 1, x = 960 + (i - 2.5) * 94; c.save(); c.translate(x, 189); c.scale(k, k); box(-42, -47, 84, 94, INK); box(-37, -42, 74, 84, done ? OCRE : kn || v.over ? CREAM : '#4a4252'); txt(o.slots[i], -42, -43, 84, 90, 58, done ? INK : kn ? RED : v.over ? INK : '#9a90a4', { font: 'Titre' }); c.restore(); }
      if (!v.over && v.t >= 0) { box(610, 244, 700, 44, 'rgba(13,10,18,0.82)'); txt(o.mine ? "C'est ta lettre : clique-la pour la souffler." : "Quelqu'un d'autre connaît cette lettre. Écoute.", 620, 244, 680, 44, 25, CREAM, { one: 1 }); }
      if (isNew('stamp', o.stamp)) { const q = spot(o.stampLetter); doPop(now, q[0], q[1], String.fromCharCode(65 + o.stampLetter), o.stampOk ? OCRE : HOT); if (o.stampOk) { snd(now, 'mini_lettre', 0.9, 0.9 + 0.06 * o.done); shake(now, 5); } else { snd(now, 'mini_souffle'); shake(now, 20); } }
      pop(now); timer(1790, 122, v, now);
      const m = v.barks.find(k => k.seat === seat); // la main du joueur : elle clique la lettre qu'elle souffle
    };
    const statue = (now, v) => {
      const s = v.statue, side = s.side, open = v.over || s.open; G.lid = toward(G.lid, open ? 1 : 0, (open ? 6 : 9) / FPS);
      world(now, () => {
        for (let k = 0; k < 2; k++) { const d = v.over ? (k ? s.dist1 : s.dist0) : s.open && side === k ? s.dist : -1, pose = v.over ? (d < 25 ? 2 : 1) : s.pose; if (d >= 0 && !(v.over && s.touched === k)) angel(pose, k, Math.max(d, 3)); G.dark[k] = toward(G.dark[k], v.over || k === side ? 0 : 0.9, 7 / FPS); if (G.dark[k] > 0) box(k * 1036, 0, 884, 1080, 'rgba(8,5,13,' + G.dark[k] + ')'); }
        if (v.over && s.touched >= 0) { const u = cl((now - G.scareAt) / 0.3, 0, 1), k = lerp(0.7, 2.6, u * u), x = lerp(s.touched ? 1440 : 480, 960, u); piece('mini_statue_2', x - 380, 420 - 0.17 * 960, 760, 960, 0.5, 0.17, k); }
      });
      const droop = open && !v.over && s.wet < 0.3 ? (0.3 - s.wet) * 0.9 + 0.03 * Math.sin(now * 23) : 0, e = cl(G.lid - droop, 0, 1), L = lidCol[HEROES[seat]];
      if (HEROES[seat] === 'serpent') { box(-5 - 990 * e, 0, 970, 1080, L); box(953 - 990 * e, 0, 12, 1080, INK); box(955 + 990 * e, 0, 970, 1080, L); box(955 + 990 * e, 0, 12, 1080, INK); }
      else { box(0, -5 - 570 * e, 1920, 550, L); box(0, 533 - 570 * e, 1920, 12, INK);  box(0, 535 + 570 * e, 1920, 550, L); box(0, 535 + 570 * e, 1920, 12, INK); for (let i = 0; i < 17; i++) { const u = (i - 8) / 8; c.save(); c.translate(960 + 900 * u, 539 - 570 * e); c.rotate(-34 * u * Math.PI / 180); box(-5, 0, 10, 46 + 16 * (1 - u * u), INK); c.restore(); } }
      if (G.lid < 0.2 && !v.over) { ['COULOIR\nDE GAUCHE', 'COULOIR\nDE DROITE'].forEach((q, k) => txt(q, 180 + 960 * k, 600, 600, 130, 46, k === side ? OCRE : 'rgba(255,255,255,0.28)')); txt(s.forced ? 'Tes yeux piquent trop. Laisse-les se reposer.' : G.opened ? '' : 'Garde le clic enfoncé pour ouvrir les yeux.', 460, 250, 1000, 60, 34, CREAM); }
      if (v.over) return; c.save(); c.translate(960, 812); c.scale(1, lerp(0.1, 1, G.lid)); c.drawImage(I.mini_statue_oeil, -108, -60, 216, 120); c.restore();
      box(832, 890, 256, 30, INK); box(837, 895, 246 * s.wet, 20, s.wet < 0.3 || s.forced ? '#e0452f' : '#5b8fd6');
      if (!v.over && v.t >= 0) { box(700, 926, 520, 40, 'rgba(13,10,18,0.85)'); txt('Clic droit : ' + (s.open ? '« Je ferme ! »' : side ? '« Je prends la droite ! »' : '« Je prends la gauche ! »'), 705, 926, 510, 40, 22, CREAM, { one: 1 }); }
      if (s.open) G.opened = true; if (isNew('sc', s.scrape)) snd(now, 'mini_pierre', 0.75, 0.9 + 0.2 * Math.abs(Math.sin(now * 9))); if (isNew('op', s.open ? 1 : 0)) snd(now, 'paupiere', 0.35);
      timer(960, 440, v, now);
    };
    const plan = (g) => {
      const X = 560, Y = 772, xs = [28, 184, 478, 634]; txt('PAR OÙ ELLES ARRIVENT', X, Y + 19, 800, 28, 18, RED);
      for (let i = 0; i < 4; i++) { const mine = i === g.cam, s = g.cams.indexOf(i); obox(X + xs[i], Y + 52, 138, 96, mine ? '#f3d27a' : '#e3d8bd', 3); txt(CAMS[i], X + xs[i] + 3, Y + 56, 132, 34, 17, INK, { one: 1 }); txt(mine ? 'TOI' : s >= 0 ? NAMES[s][0] + NAMES[s].slice(1).toLowerCase() : 'Personne', X + xs[i] + 4, Y + 90, 130, 50, 20, mine ? RED : INK, { thin: !mine, one: 1 }); }
      obox(X + 350, Y + 52, 100, 96, '#3b2f3a', 3); txt('VOUS', X + 350, Y + 52, 100, 96, 24, CREAM); txt('›', X + 159, Y + 76, 32, 44, 36, INK); txt('‹', X + 609, Y + 76, 32, 44, 36, INK);
      box(X + 331, Y + 46, 11, 108, g.left ? RED : '#b9ac8f'); box(X + 458, Y + 46, 11, 108, g.right ? RED : '#b9ac8f'); txt(g.left ? 'FERMÉE' : 'OUVERTE', X + 276, Y + 152, 120, 24, 15, g.left ? RED : INK); txt(g.right ? 'FERMÉE' : 'OUVERTE', X + 404, Y + 152, 120, 24, 15, g.right ? RED : INK);
    };
    const garde = (now, v) => {
      const g = v.garde, dead = g.battery <= 0, gr = '#b9d8bf';
      world(now, () => {
        c.save(); c.beginPath(); c.rect(510, 116, 900, 556); c.clip(); c.translate(510, 116); c.drawImage(I['mini_garde_cam_' + g.cam], 0, 0);
        let noise = 0; for (let m = 0; m < 3; m++) { const on = g.seen.includes(m) && !dead; if (on !== G.was[m]) { G.was[m] = on; G.seenAt[m] = now; if (on) snd(now, 'mini_neige', 0.6); } noise = Math.max(noise, 1 - (now - G.seenAt[m]) / 0.35); if (!on) continue; const beat = Math.floor((now - G.seenAt[m]) / 1.4), near = g.cam === 1 || g.cam === 2, sc = (near ? 0.92 : 0.68) + 0.05 * (beat % 3); piece('mini_garde_masque_' + m, 220 + 230 * m + 26 * (beat % 3) - 210, (near ? 590 : 520) - 560, 420, 560, 0.5, 1, sc, 0, beat % 2 ? -1 : 1, 'saturate(0.7) brightness(0.86)'); }
        if (isNew('fl', g.flashed)) { G.beam = 0.42; snd(now, 'mini_flash', 0.8); doPop(now, 960, 400, 'CHASSÉE !', OCRE); }
        G.beam = toward(G.beam, 0, 1.6 / FPS); box(0, 0, 900, 556, 'rgba(255,230,158,' + G.beam + ')'); c.globalAlpha = cl(0.5 + 0.5 * noise, 0, 1); c.drawImage(I.mini_garde_lignes, noise > 0 ? 22 * Math.sin(now * 90) : 0, 8 * Math.sin(now * 3)); c.globalAlpha = 1;
        G.offA = toward(G.offA, dead ? 0.94 : 0, 4 / FPS); box(0, 0, 900, 556, 'rgba(8,10,10,' + G.offA + ')');
        box(0, 496, 900, 60, 'rgba(13,23,20,0.78)'); txt('CAMÉRA ' + (g.cam + 1) + ' : ' + CAMS[g.cam], 26, 14, 520, 44, 30, gr, { al: 'left', one: 1 }); const h = cl(Math.floor(Math.max(0, v.t) / 45 * 6), 0, 6); txt(h ? h + ' H' : 'MINUIT', 640, 14, 234, 44, 34, gr, { al: 'right', one: 1 });
        if (g.scratching && !v.over && (now * 3) % 2 < 1.4) txt('On gratte à une porte…', 100, 440, 700, 50, 34, HOT, { stroke: 8 }); txt('BATTERIE', 26, 500, 130, 40, 20, gr, { al: 'left', one: 1 }); box(160, 508, 210, 24, INK); box(164, 512, 202 * cl(g.battery / 100, 0, 1), 16, g.battery < 25 ? HOT : gr);
        txt(g.flash <= 0 ? 'FLASH PRÊT' : 'FLASH : ' + Math.ceil(g.flash * 9) + ' S', 390, 500, 220, 40, 20, gr, { one: 1 }); txt('INTRUSIONS : ' + g.hits + ' / 3', 620, 500, 254, 40, 20, g.hits ? HOT : gr, { al: 'right', one: 1 }); if (dead && !v.over) txt('PLUS DE BATTERIE', 50, 230, 800, 90, 54, HOT); c.restore();
        [g.left, g.right].forEach((shut, d) => { const x = [70, 1530][d]; G.slide[d] = toward(G.slide[d], shut ? 1 : 0, (shut ? 7 : 4) / FPS); c.save(); c.beginPath(); c.rect(x, 190, 320, 660); c.clip(); c.drawImage(I.mini_garde_porte, x, 190 - 40 - 636 * (1 - G.slide[d])); c.restore(); c.drawImage(I['mini_garde_bouton_' + (shut ? 1 : 0)], x + 80, 864); });
        plan(g); c.drawImage(I.bouton_rouge, 780, 675, 330, 62); txt(g.scratching && !g.seen.length && (g.cam === 1 || g.cam === 2) ? (g.cam === 1 ? 'PORTE GAUCHE !' : 'PORTE DROITE !') : 'ELLE EST LÀ !', 780, 672, 326, 60, 25, CREAM, { one: 1 });
        if (isNew('hits', g.hits)) { G.scareAt = now; shake(now, 36); snd(now, 'foire_bouh'); snd(now, 'mini_neige', 0.9, 0.7); }
        const u = (now - G.scareAt) / 1.1; if (u >= 0 && u < 1 && g.scare >= 0) { const k = cl(u / 0.16, 0, 1), gone = cl((u - 0.72) / 0.28, 0, 1); piece('mini_garde_masque_' + g.scare, 960 - 210, 500 + 1300 * gone * gone - 0.42 * 560, 420, 560, 0.5, 0.42, 0.5 + 1.9 * k * k); }
      });
      if (isNew('door', g.door)) { snd(now, 'mini_rideau', 0.8); shake(now, 5); } if (isNew('scr', g.scratch)) snd(now, 'mini_gratte', 0.9); if (isNew('kn', g.knock)) { snd(now, 'toc', 1, 0.7); shake(now, 9); }
      pop(now);
    };
    const outils = { c, I, G, seat, tr, teinte, HEROES, NAMES, FPS, box, obox, piece, txt, snd, shake, isNew, doPop, pop, timer, world, cl, lerp, toward, INK, CREAM, OCRE, RED, HOT }, E2 = [window.ecrans2, window.ecrans3, window.ecrans4, window.ecrans5, window.ecrans6, window.ecrans7, window.ecrans8, window.ecrans9, window.ecrans10, window.ecrans11, window.ecrans12, window.ecrans13].map(f => f(outils)[id]).find(e => e);
    const level = v => E2 ? v.level : id === 'ouija' ? (v.ouija.done >= 6 ? 2 : v.ouija.done >= 4 ? 1 : 0) : id === 'statue' ? (v.statue.touched >= 0 ? 0 : Math.min(v.statue.dist0, v.statue.dist1) >= 34 ? 2 : 1) : v.garde.hits === 0 ? 2 : v.garde.hits === 1 ? 1 : 0;
    const words = v => { const l = level(v); return E2 ? E2.words(v) : id === 'ouija' ? [l === 2 ? '« ' + v.ouija.slots + ' »' : "L'ESPRIT S'EN VA", l === 2 ? "L'esprit a répondu. Il tient parole." : v.ouija.candles <= 0 ? "La dernière bougie vient de s'éteindre." : "Il n'a pas eu le temps de finir son mot."] : id === 'statue' ? [l === 0 ? 'ELLE VOUS A TOUCHÉS' : 'VOUS AVEZ TENU', l === 0 ? 'Personne ne regardait à ' + (v.statue.touched ? 'droite.' : 'gauche.') : l === 2 ? "Elles n'ont presque pas bougé." : 'Elles étaient tout près.'] : [v.garde.hits >= 3 ? 'TROIS INTRUSIONS' : 'SIX HEURES', l === 2 ? "Personne n'est entré cette nuit." : v.garde.hits >= 3 ? "La garde s'arrête là." : v.garde.hits === 1 ? 'Une mascotte est entrée cette nuit.' : 'Deux mascottes sont entrées cette nuit.']; };
    const banner = (a, b, k = 1, y = 0) => { c.save(); c.translate(0, y); box(0, 400, 1920, 236, 'rgba(13,10,18,0.86)'); box(0, 400, 1920, 5, OCRE); box(0, 631, 1920, 5, OCRE); c.save(); c.translate(960, 478); c.scale(k, k); txt(a, -800, -64, 1600, 128, 96, CREAM, { one: 1 }); c.restore(); txt(b, 260, 542, 1400, 76, 30, CREAM, { thin: 1 }); c.restore(); };
    const brief = now => {
      world(now, () => {
        if (E2) E2.brief(now); else if (id === 'ouija') { candles(now, 3); c.drawImage(I.mini_ouija_goutte, 640, 720, 187, 216); } else if (id === 'statue') { angel(0, 0, 60); angel(0, 1, 60); } else { c.drawImage(I.mini_garde_cam_0, 510, 116); piece('mini_garde_masque_0', 780, 206, 340, 453); c.drawImage(I.mini_garde_lignes, 510, 116); }
      });
      // la feuille : les mêmes lignes que LiveBriefSheet
      const C = T.C, x = C.LbX, w = C.LbW, h = C.LbBand + C.LbPad + 3 * C.LbStep + C.LbGap + T.gestes.length * C.LbHand + C.LbPrize + C.LbFoot; let y = 66 + (984 - 66 - h) / 2;
      box(x + 10, y + 14, w, h, 'rgba(0,0,0,0.4)'); c.drawImage(I.paquet_feuille, x, y, w, h); c.drawImage(teinte('paquet_bandeau', T.teinte), x, y, w, C.LbBand); txt(T.titre, x + 34, y + 16, w - 68, C.LbBand - 32, 56, CREAM, { font: 'Titre', one: 1 }); y += C.LbBand + C.LbPad;
      T.etapes.forEach((q, i) => { c.drawImage(teinte('consigne_rond', T.teinte), x + 34, y + C.LbStep / 2 - 30, 60, 60); txt('' + (i + 1), x + 34, y + C.LbStep / 2 - 29, 60, 60, 30, CREAM); txt(q, x + 116, y + 2, w - 150, C.LbStep - 4, 27, INK, { al: 'left', thin: 1 }); y += C.LbStep; }); box(x + 34, y + C.LbGap / 2 - 1, w - 68, 3, INK); y += C.LbGap;
      T.gestes.forEach((q, i) => { c.drawImage(I['souris_' + T.souris[i]], x + 33, y + C.LbHand / 2 - 33, 62, 66); txt(q, x + 116, y + 2, w - 150, C.LbHand - 4, 25, INK, { al: 'left', thin: 1 }); y += C.LbHand; });
      obox(x + 34, y + 10, w - 68, C.LbPrize - 20, '#f0c04a', 4); txt('SI VOUS RÉUSSISSEZ', x + 44, y + 16, w - 88, 28, 19, '#8f2a1c'); txt(T.lot, x + 44, y + 44, w - 88, 40, 28, INK, { one: 1 }); y += C.LbPrize;
      if (now < 1 + seat * 0.7) { c.drawImage(I.bouton_rouge, x + w / 2 - 180, y + 12, 360, 84); txt('PRÊT', x + w / 2 - 180, y + 10, 360, 84, 36, CREAM); } else txt('On attend les autres…', x + 44, y + 26, w - 88, 56, 27, INK, { thin: 1 });
      strip(now, null, now);
    };
    window.frame = i => {
      c.setTransform(K, 0, 0, K, 0, 0); box(0, 0, 1920, 1080, '#0d0a12'); const now = i / FPS, nB = Math.round(BRIEF * FPS);
      if (i === 0) snd(0, 'mini_entree', 0.8); if (i < nB) { brief(now); box(0, 0, 1920, 64, '#0d0a12'); return; }
      const v = tr.frames[Math.min(tr.frames.length - 1, i - nB)][seat]; if (v.over && G.overAt < 0) { G.overAt = now; const l = level(v); if (id === 'statue' && l === 0) { G.scareAt = now; shake(now, 34); snd(now, 'mini_cri_pierre'); } else if (id === 'ouija' && l === 0) shake(now, 16); else if (id === 'cassette') snd(now, 'mini_decroche', 1, 0.8); else if (id === 'radio' && l === 2) snd(now, 'mini_porte_forte', 1); else if (id === 'chambre' && l === 2) snd(now, 'mini_chambre_ouvre', 1); else if (id === 'champ' && l === 0) snd(now, 'mini_champ_meuh', 1); else if (id === 'pape' && l !== 1) snd(now, l ? 'mini_foule_oh' : 'mini_foule_hou', 0.9); snd(now + 0.9, l === 2 ? 'foire_or' : l === 1 ? 'foire_medaille' : 'foire_rate', 0.8); }
      (E2 ? E2.draw : id === 'ouija' ? ouija : id === 'statue' ? statue : garde)(now, v); strip(now, v); if (E2 && E2.after) E2.after(v); box(0, 0, 1920, 64, '#0d0a12');
      if (v.t < 0) { const n = cl(Math.ceil(-v.t), 1, 3); if (n !== G.count) { G.count = n; snd(now, 'tictac', 0.6, 0.8); } banner('' + n, T.main, 1 + 0.25 * cl(1 - (n + v.t), 0, 1)); } else { if (G.count > 0) { G.count = 0; snd(now, 'foire_partez', 0.8); } if (v.over && now - G.overAt > 0.9) banner(...words(v), 1, id === 'zone51' ? -328 : 312); }
    };
    window.total = Math.round(BRIEF * FPS) + tr.frames.length;
  }, [imgs, tr, seat, HEROES, NAMES, T, Object.keys(F), W, BRIEF, FPS]);
  return [b, p]; };
  const [b, p] = await ouvre(), total = await p.evaluate(() => window.total);
  // avancer sans peindre : l'état du jeu suit, les écrans lourds se taisent (G.saute)
  const avance = (p, a, n) => p.evaluate(([a, n]) => { window.S.saute = true; for (let i = a; i < a + n; i++) window.frame(i); window.S.saute = false; }, [a, n]);
  const grab = async (p, a, n) => p.evaluate(([a, n]) => { const o = []; for (let i = a; i < a + n; i++) { window.frame(i); o.push(document.getElementById('c').toDataURL('image/jpeg', 0.9)); } return o; }, [a, n]);
  if (still !== undefined) { const at = [...new Set(still.split(',').map(s => Math.round(+s * FPS)))].sort((a, b) => a - b).filter(i => i < total); let i = 0; for (const n of at) { await avance(p, i, n - i); i = n + 1; const [d] = await grab(p, n, 1); fs.writeFileSync(out.replace(/\.\w+$/, '') + '_' + (n / FPS) + '.jpg', Buffer.from(d.split(',')[1], 'base64')); } await b.close(); return; }
  // le film, en trois morceaux peints en même temps, puis mis bout à bout
  const mute = out + '.muet.mp4', PARTS = total > 600 ? 3 : 1, bornes = Array.from({ length: PARTS + 1 }, (_, k) => Math.round(total * k / PARTS)), pages = [[b, p]].concat(await Promise.all(Array.from({ length: PARTS - 1 }, ouvre)));
  await Promise.all(pages.map(async ([, p], n) => {
    const ff = cp.spawn('ffmpeg', ['-y', '-loglevel', 'error', '-f', 'image2pipe', '-c:v', 'mjpeg', '-r', '' + FPS, '-i', '-', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '22', '-pix_fmt', 'yuv420p', out + '.' + n + '.mp4']); await avance(p, 0, bornes[n]);
    for (let i = bornes[n]; i < bornes[n + 1]; i += 20) for (const d of await grab(p, i, Math.min(20, bornes[n + 1] - i))) if (!ff.stdin.write(Buffer.from(d.split(',')[1], 'base64'))) await new Promise(r => ff.stdin.once('drain', r));
    ff.stdin.end(); await new Promise(r => ff.on('close', r));
  }));
  fs.writeFileSync(out + '.liste.txt', pages.map((_, n) => "file '" + path.resolve(out + '.' + n + '.mp4') + "'").join('\n')); cp.execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-f', 'concat', '-safe', '0', '-i', out + '.liste.txt', '-c', 'copy', mute]); pages.forEach((_, n) => fs.rmSync(out + '.' + n + '.mp4')); fs.rmSync(out + '.liste.txt');
  fs.writeFileSync(out + '.sons.json', JSON.stringify(await pages[PARTS - 1][1].evaluate(() => window.S.sounds))); for (const q of pages) await q[0].close();
  // les bruits, posés à leur heure ; dessous, la musique du jeu quand il en a une à lui
  const mus = RES + '/Audio/Musique/mini_' + tr.id + '.ogg', musique = fs.existsSync(mus); if (musique) cp.execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-i', mus, '-ac', '1', '-ar', '44100', out + '.mus.wav']);
  cp.execFileSync('python3', ['-c', `
import json,sys,wave,numpy as np
S=44100;ev=json.load(open(sys.argv[1]));N=int(float(sys.argv[2])*S)+S;o=np.zeros(N)
for t,n,v,r in ev:
    w=wave.open(sys.argv[3]+'/'+n+'.wav');x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
    if w.getnchannels()==2:x=x[::2]
    x=np.interp(np.arange(0,len(x),r*w.getframerate()/S),np.arange(len(x)),x)*v*0.5;i=int(t*S);m=min(len(x),N-i);o[i:i+m]+=x[:max(m,0)]
if len(sys.argv)>5:
    w=wave.open(sys.argv[5]);x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768;o+=0.55*np.resize(x,N)
w=wave.open(sys.argv[4],'wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(S);w.writeframes((np.tanh(o)*32000).astype('<i2').tobytes())`, out + '.sons.json', '' + total / FPS, RES + '/Audio/Sons', out + '.wav'].concat(musique ? [out + '.mus.wav'] : []));
  cp.execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-i', mute, '-i', out + '.wav', '-c:v', 'copy', '-c:a', 'aac', '-b:a', '128k', '-shortest', '-movflags', '+faststart', out]);
  [mute, out + '.wav', out + '.sons.json', out + '.mus.wav'].forEach(f => fs.rmSync(f, { force: true })); console.log(out, (total / FPS).toFixed(1) + ' s');
})();
