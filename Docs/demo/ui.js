const $ = s => document.querySelector(s), el = (t, c, h) => { const e = document.createElement(t); if (c) e.className = c; if (h != null) e.innerHTML = h; return e; };
const sleep = ms => new Promise(r => setTimeout(r, ms / G.speed));
const CLASSES = ['crapaud', 'rat', 'hibou', 'serpent'], ORDER = ['hibou', 'crapaud', 'serpent', 'rat'];
const ROLE = { crapaud: 'Carapace · Entaille', rat: 'Babioles · Gage', hibou: 'Lumière et Ombre · Aveu', serpent: 'Mue · Brûlure' };
const esc = t => String(t).replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;'), short = n => n.replace(/^(L[ea]s? |L\')/, '');
const BASE_STAGES = [{ enc: 'marge', label: 'I · Le Parvis' }, { trial: 'consigne', label: 'Sur le chemin : La Consigne' }, { event: 'reliquaire', label: 'Sur le chemin : Le Reliquaire' }, { enc: 'choeur', label: 'II · Le Chœur' }, { slot: 'A' }, { event: 'archives', label: 'Sur le chemin : Les Archives' }, { hotel: true, tribunal: true, label: 'Le Carole Hotel : le tribunal' }, { event: 'pari', label: 'Devant la porte : Le Pari' }, { enc: 'main_de_dieu', label: 'III · La Main de Dieu (sous-boss)' }, { trial: 'question', label: 'Sur le chemin : La Question de la Taupe' }, { slot: 'B' }, { enc: 'lune', ease: 25, forbidden: true, label: 'IV · Gabriel (boss)' }, { hotel: true, last: true, label: 'Le Carole Hotel, dernière nuit' }, { event: 'fez', label: 'Sur le chemin : Le Fez' }, { final: true, label: 'V · La Salle du Trône' }];
const EVLABEL = { casiers: 'Sur le chemin : Les Deux Casiers', serrure: 'Sur le chemin : Le Trou de Serrure', guichet: 'Sur le chemin : Le Guichet', offrande: 'Sur le chemin : L\'Offrande', enlevement: 'Sur le chemin : L\'Enlèvement' };
// Le chemin d'une partie : deux événements tirés au sort, et, à peu près une partie sur cinq, L'Enlèvement en plus.
function buildStages(rnd, ovni) {
  const out = [];
  for (const st of BASE_STAGES) {
    if (st.slot) { const id = st.slot === 'A' ? (rnd() < .5 ? 'casiers' : 'serrure') : (rnd() < .5 ? 'guichet' : 'offrande'); out.push({ event: id, label: EVLABEL[id] }); }
    else out.push(Object.assign({}, st));
    if (st.event === 'reliquaire' && ovni) out.push({ event: 'enlevement', label: EVLABEL.enlevement });
  }
  return out;
}
let STAGES = buildStages(() => 0, false);
const KIND = { Attaque: 'Attaque', Parade: 'Parade', Pouvoir: 'Pouvoir', Malediction: 'Malédiction' };
const RAR = { Depart: 'Geste', Commune: 'Commune', PeuCommune: 'Peu commune', Rare: 'Rare', Legendaire: 'Légendaire', Mythique: 'Mythique', Jeton: 'Jeton', Interdit: 'Souvenir interdit' };
const CLSCOL = { crapaud: 0, serpent: 1, hibou: 2, rat: 3, accord: 2, '': 1 };
const ARCHFX = { carapace: 6, entaille: 4, riposte: 4, babioles: 2, enchainement: 2, gage: 2, veille: 9, benediction: 3, aveu: 3, mue: 1, brulure: 1, alambic: 1, accord: 3, louche: 0, base: 0 };
const G = { speed: 1, me: 0, seat: 0, tseat: -1, boss: false, hide: false, run: null, traitor: -1, stage: 0, c: null, cursor: 0, busy: true, sel: -1, pickFor: -1, voice: null, view: null, focus: null, fiole: -1, loucheFiole: [0, 0, 0, 0], secrets: [], history: [], frame: 0, party: null, rng: null, susp: [0, 0, 0, 0], clues: [], iAmPossessed: false };
const SVG = [
  '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 1l2.2 13h-4.4zM6 14h12v2.4H6zM10.8 16.4h2.4V22h-2.4z"/></svg>',
  '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M15.5 1.5c2.6.6 4.3 3 3.4 5.3L9.2 21.6c-1 1.5-3.4 1.6-4.8.6s-1.800-3-.8-4.500L13.300 3c.4-.9 1.200-1.500 2.200-1.500zM5 6l3 1-1 3-3-1zM17 14l3 1-1 3-3-1z"/></svg>',
  '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M4 2h16c0 6-2.500 10-6.800 11v5.500H17V22H7v-3.500h3.800V13C6.500 12 4 8 4 2z"/></svg>',
  '<svg viewBox="0 0 24 24"><path fill="currentColor" fill-rule="evenodd" d="M12 1.500a10.500 10.500 0 110 21 10.500 10.500 0 010-21zm0 3.500a7 7 0 100 14 7 7 0 000-14zm-1.200 2.500h2.400v3.300h3.300v2.400h-3.300v3.300h-2.400v-3.300H7.500v-2.400h3.300z"/></svg>'];
const SUITCOL = ['#294d85', '#c43a1c', '#2a7f66', '#d19a12'];

// ---------- dessins à l'encre (canvas 2D, redessinés 8 fois par seconde pour que le trait « tremble ») ----------
function n1(x, y) { const s = Math.sin(x * 127.1 + y * 311.7) * 43758.5453; return s - Math.floor(s); }
function sn(x, y) { const i = Math.floor(x), f = x - i, u = f * f * (3 - 2 * f); return n1(i, y) * (1 - u) + n1(i + 1, y) * u; }
function blob(ctx, cx, cy, rx, ry, seed, fr, amp = .16, steps = 40) {
  ctx.beginPath();
  for (let k = 0; k <= steps; k++) { const a = k / steps * Math.PI * 2, w = 1 + amp * (sn(k % steps * .45 + seed, fr * .7 + seed) - .5) * 2; const x = cx + Math.cos(a) * rx * w, y = cy + Math.sin(a) * ry * w; k ? ctx.lineTo(x, y) : ctx.moveTo(x, y); }
  ctx.closePath();
}
function eye(ctx, x, y, r, fr, seed) { ctx.fillStyle = '#f4ecd8'; ctx.beginPath(); ctx.ellipse(x, y, r, r * .8, 0, 0, 7); ctx.fill(); ctx.fillStyle = '#15120f'; const j = (n1(seed, fr) - .5) * r * .5; ctx.beginPath(); ctx.arc(x + j, y + j * .5, r * .38, 0, 7); ctx.fill(); }
function hatch(ctx, x0, y0, w, h, n, fr) { ctx.strokeStyle = 'rgba(244,236,216,.16)'; ctx.lineWidth = 1.2; for (let i = 0; i < n; i++) { const x = x0 + w * n1(i, fr + 3), y = y0 + h * n1(i + 9, fr); ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 14, y - 16); ctx.stroke(); } }
function drawFoe(cv, kind, seed, fr, state) {
  const ctx = cv.getContext('2d'), W = cv.width, H = cv.height, cx = W / 2, cy = H * .56, ink = '#15120f';
  ctx.clearRect(0, 0, W, H); ctx.lineJoin = 'round'; ctx.lineCap = 'round';
  ctx.fillStyle = 'rgba(21,18,15,.18)'; ctx.beginPath(); ctx.ellipse(cx, H * .93, W * .3, H * .04, 0, 0, 7); ctx.fill();
  ctx.fillStyle = ink; ctx.strokeStyle = ink;
  const legs = (n, y, len) => { ctx.lineWidth = 4; for (let i = 0; i < n; i++) { const x = cx + (i - (n - 1) / 2) * W * .11; ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + (n1(i, fr) - .5) * 14, y + len * .5, x + (i - (n - 1) / 2) * 5, y + len); ctx.stroke(); } };
  const teeth = (x0, x1, y, n, d) => { ctx.fillStyle = '#f4ecd8'; ctx.beginPath(); ctx.moveTo(x0, y); for (let i = 0; i <= n; i++) { const x = x0 + (x1 - x0) * i / n; ctx.lineTo(x, y + (i % 2 ? d : 0)); } ctx.lineTo(x1, y); ctx.closePath(); ctx.fill(); ctx.fillStyle = ink; };
  const halo = (x, y, r) => { ctx.strokeStyle = '#d19a12'; ctx.lineWidth = 4; ctx.beginPath(); ctx.ellipse(x, y + (n1(fr, 3) - .5) * 2, r, r * .3, 0, 0, 7); ctx.stroke(); ctx.strokeStyle = ink; };
  const wings = (pairs, span, lift, eyes) => { for (let sgn = -1; sgn <= 1; sgn += 2) for (let i = 0; i < pairs; i++) { const a = -.9 + i * (1.5 / Math.max(1, pairs - .2)) + (n1(i + sgn, fr) - .5) * .06, len = W * span * (1 - i * .13), x1 = cx + sgn * Math.cos(a) * len, y1 = cy - H * .08 + Math.sin(a) * len * lift * 1.6; ctx.fillStyle = ink; ctx.beginPath(); ctx.moveTo(cx + sgn * W * .06, cy - H * .12); ctx.quadraticCurveTo(cx + sgn * len * .5, y1 - H * .2, x1, y1); ctx.quadraticCurveTo(cx + sgn * len * .55, y1 + H * .1, cx + sgn * W * .06, cy + H * .04); ctx.fill(); ctx.strokeStyle = 'rgba(244,236,216,.3)'; ctx.lineWidth = 1.3; for (let k = 1; k < 5; k++) { ctx.beginPath(); ctx.moveTo(cx + sgn * len * .2 * k, cy - H * .06 + (y1 - cy) * .2 * k); ctx.lineTo(cx + sgn * len * .2 * k + sgn * 8, cy + H * .02 + (y1 - cy) * .2 * k + 9); ctx.stroke(); } if (eyes) for (let k = 1; k < 4; k++) eye(ctx, cx + sgn * len * .24 * k, cy - H * .09 + (y1 - cy) * .25 * k - H * .02, W * .024, fr, seed + i * 7 + k + sgn); } ctx.fillStyle = ink; ctx.strokeStyle = ink; };
  if (kind === 'rongeur') { wings(1, .36, .35, false); halo(cx, cy - H * .36, W * .12); legs(4, cy + H * .18, H * .17); blob(ctx, cx, cy, W * .27, H * .25, seed, fr); ctx.fill(); blob(ctx, cx - W * .2, cy - H * .24, W * .07, H * .09, seed + 1, fr); ctx.fill(); blob(ctx, cx + W * .2, cy - H * .24, W * .07, H * .09, seed + 2, fr); ctx.fill(); hatch(ctx, cx - W * .2, cy - H * .1, W * .4, H * .3, 9, fr); eye(ctx, cx - W * .09, cy - H * .07, W * .04, fr, seed); eye(ctx, cx + W * .09, cy - H * .07, W * .04, fr, seed + 5); eye(ctx, cx, cy - H * .16, W * .03, fr, seed + 8); teeth(cx - W * .16, cx + W * .16, cy + H * .05, 13, 12); }
  else if (kind === 'hurleur') { wings(2, .4, .4, true); legs(2, cy + H * .2, H * .16); blob(ctx, cx, cy - H * .02, W * .3, H * .31, seed, fr, .2); ctx.fill(); ctx.fillStyle = '#c43a1c'; blob(ctx, cx, cy + H * .03, W * .2, H * (.15 + .03 * n1(fr, 2)), seed + 3, fr, .1); ctx.fill(); ctx.fillStyle = ink; teeth(cx - W * .19, cx + W * .19, cy - H * .1, 11, 14); eye(ctx, cx - W * .1, cy - H * .22, W * .028, fr, seed); eye(ctx, cx + W * .1, cy - H * .22, W * .028, fr, seed + 4); }
  else if (kind === 'larve') { halo(cx + W * .23, cy - H * .08, W * .08); for (let i = 0; i < 4; i++) { blob(ctx, cx - W * .21 + i * W * .14, cy + H * .13 - Math.sin(i * 1.2 + fr * .8) * 7, W * (.1 + i * .012), H * .12, seed + i, fr); ctx.fill(); } eye(ctx, cx + W * .23, cy + H * .08, W * .035, fr, seed); ctx.strokeStyle = '#f4ecd8'; ctx.lineWidth = 1.5; for (let i = 0; i < 3; i++) { const x = cx - W * .14 + i * W * .14; ctx.beginPath(); ctx.moveTo(x, cy + H * .04); ctx.lineTo(x + 4, cy + H * .22); ctx.stroke(); } }
  else if (kind === 'gomme') { wings(1, .38, .3, true); ctx.save(); ctx.translate(cx, cy); ctx.rotate(-.12 + (n1(fr, 1) - .5) * .03); ctx.fillStyle = '#c9a39a'; ctx.fillRect(-W * .25, -H * .26, W * .5, H * .2); ctx.fillStyle = ink; ctx.fillRect(-W * .25, -H * .07, W * .5, H * .33); ctx.lineWidth = 3; ctx.strokeRect(-W * .25, -H * .26, W * .5, H * .52); ctx.restore(); eye(ctx, cx, cy + H * .06, W * .07, fr, seed); legs(2, cy + H * .26, H * .12); }
  else if (kind === 'ombre') { ctx.fillStyle = '#2a1340'; for (let i = 0; i < 3; i++) { blob(ctx, cx + (n1(i, fr) - .5) * 10, cy + H * .02 + i * 4, W * (.2 - i * .03), H * (.36 - i * .05), seed + i, fr, .32); ctx.globalAlpha = .6; ctx.fill(); } ctx.globalAlpha = 1; ctx.fillStyle = '#f4ecd8'; ctx.beginPath(); ctx.ellipse(cx - W * .07, cy - H * .12, W * .03, H * .05, .3, 0, 7); ctx.ellipse(cx + W * .07, cy - H * .12, W * .03, H * .05, -.3, 0, 7); ctx.fill(); }
  else if (kind === 'pendu') { ctx.lineWidth = 7; for (let i = 0; i < 3; i++) { ctx.save(); ctx.translate(cx, cy - H * .02); ctx.rotate(fr * .09 * (i % 2 ? -1 : 1) + i * 1.1); ctx.beginPath(); ctx.ellipse(0, 0, W * (.36 - i * .07), H * (.2 + i * .09), 0, 0, 7); ctx.stroke(); for (let k = 0; k < 9 - i * 2; k++) { const a = k / (9 - i * 2) * 6.283; eye(ctx, Math.cos(a) * W * (.36 - i * .07), Math.sin(a) * H * (.2 + i * .09), W * .027, fr, seed + k + i * 9); } ctx.restore(); } blob(ctx, cx, cy - H * .02, W * .1, H * .12, seed, fr, .1); ctx.fill(); eye(ctx, cx, cy - H * .02, W * .065, fr, seed + 40); ctx.fillStyle = '#c43a1c'; ctx.beginPath(); ctx.arc(cx, cy - H * .02, W * .014, 0, 7); ctx.fill(); }
  else if (kind === 'main_dieu') {
    // La main de l'écran du chemin : elle descend du haut de la page. Un doigt, un coup : celui qui joue ce tour est rouge et tendu ; repliés, ils restent courts.
    const n = state && state.fingers ? state.fingers : 5, fist = n <= 1, py = cy - H * .16, act = state && state.finger >= 0 && state.finger < 5 ? state.finger : -1;
    ctx.fillStyle = ink; ctx.beginPath(); ctx.moveTo(cx - W * .12, 0); ctx.lineTo(cx + W * .12, 0); ctx.lineTo(cx + W * .17, py); ctx.lineTo(cx - W * .17, py); ctx.closePath(); ctx.fill();
    blob(ctx, cx, py + H * .05, W * .25, H * .19, seed, fr, .05); ctx.fill();
    ctx.lineWidth = W * .072; ctx.strokeStyle = ink;
    for (let i = 0; i < 5; i++) {
      const up = !fist && i < n, a = (i - 2) * .24 + (n1(i, fr) - .5) * .03, bx = cx + (i - 2) * W * .098, by = py + H * .17, len = H * (up ? (i === 0 || i === 4 ? .27 : .36) + (i === act ? .07 : 0) : .07);
      ctx.strokeStyle = i === act ? '#c43a1c' : ink; ctx.beginPath(); ctx.moveTo(bx, by); ctx.lineTo(bx + Math.sin(a) * len, by + Math.cos(a) * len); ctx.stroke();
    }
    ctx.strokeStyle = ink; hatch(ctx, cx - W * .1, 0, W * .2, py, 6, fr);
    eye(ctx, cx, py + H * .04, W * .075, fr, seed + 5);
  }
  else if (kind === 'diable') {
    const turn = G.view && G.view.boss && G.view.boss.throne;
    ctx.lineWidth = 5; for (let i = 0; i < 2; i++) { ctx.save(); ctx.translate(cx, cy - H * .12); ctx.rotate(fr * (turn ? .17 : .03) * (i ? -1 : 1) + i); ctx.beginPath(); ctx.ellipse(0, 0, W * (.4 - i * .09), H * (.4 - i * .1), 0, 0, 7); ctx.stroke(); for (let k = 0; k < 8 - i * 2; k++) { const a = k / (8 - i * 2) * 6.283; eye(ctx, Math.cos(a) * W * (.4 - i * .09), Math.sin(a) * H * (.4 - i * .1), W * .024, fr, seed + k + i * 9); } ctx.restore(); }
    ctx.fillStyle = ink; ctx.fillRect(cx - W * .17, cy - H * .46, W * .34, H * .78); ctx.fillRect(cx - W * .24, cy + H * .1, W * .48, H * .24);
    ctx.beginPath(); ctx.moveTo(cx - W * .17, cy - H * .46); ctx.lineTo(cx, cy - H * .56); ctx.lineTo(cx + W * .17, cy - H * .46); ctx.fill();
    hatch(ctx, cx - W * .15, cy - H * .4, W * .3, H * .5, 8, fr);
    ctx.fillStyle = '#f4ecd8'; ctx.strokeStyle = ink; ctx.lineWidth = 3;
    ctx.beginPath(); ctx.moveTo(cx - W * .08, cy - H * .16); ctx.lineTo(cx + W * .08, cy - H * .16); ctx.lineTo(cx + W * .17, cy + H * .33); ctx.lineTo(cx - W * .17, cy + H * .33); ctx.closePath(); ctx.fill(); ctx.stroke();
    for (let sg = -1; sg <= 1; sg += 2) { ctx.beginPath(); ctx.moveTo(cx + sg * W * .07, cy - H * .15); ctx.quadraticCurveTo(cx + sg * W * .2, cy - H * .06, cx + sg * (W * .2 + (n1(fr, sg) - .5) * 4), cy + H * .2); ctx.lineTo(cx + sg * W * .13, cy + H * .18); ctx.lineTo(cx + sg * W * .085, cy - H * .02); ctx.closePath(); ctx.fill(); ctx.stroke(); ctx.fillStyle = '#c43a1c'; ctx.fillRect(cx + sg * W * .035 - W * .012, cy - H * .14, W * .024, H * .4); ctx.fillStyle = '#f4ecd8'; }
    ctx.fillStyle = '#c43a1c'; ctx.beginPath(); ctx.ellipse(cx, cy - H * .16, W * .05, H * .025, 0, 0, 7); ctx.fill(); ctx.stroke();
    eye(ctx, cx, cy - H * .27, W * .05, fr, seed + 77); ctx.fillStyle = '#c43a1c'; ctx.beginPath(); ctx.arc(cx, cy - H * .27, W * .012, 0, 7); ctx.fill(); ctx.fillStyle = ink;
    halo(cx, cy - H * .37, W * .07);
    if (G.fezBoss) drawFez(ctx, cx, cy - H * .345, W * .17, fr);
  }
  else { wings(3, .42, .5, true); halo(cx, H * .1, W * .13); blob(ctx, cx, cy - H * .02, W * .13, H * .34, seed, fr, .08, 50); ctx.fill(); for (let i = 0; i < 7; i++) eye(ctx, cx + (n1(i, seed) - .5) * W * .16, cy - H * .28 + i * H * .085, W * (.018 + .02 * n1(i, 4)), fr, seed + i); ctx.fillStyle = '#f4ecd8'; ctx.beginPath(); ctx.ellipse(cx, cy - H * .31, W * .05, H * .03, 0, 0, 7); ctx.fill(); ctx.fillStyle = ink; ctx.beginPath(); ctx.ellipse(cx, cy - H * .31, W * .012, H * .028, 0, 0, 7); ctx.fill(); }
  if (state && state.stunned) { ctx.strokeStyle = '#4b1f6e'; ctx.lineWidth = 3; ctx.beginPath(); for (let t = 0; t < 14; t += .3) { const r = t * 2.2, a = t + fr; const x = cx + Math.cos(a) * r, y = H * .16 + Math.sin(a) * r * .5; t ? ctx.lineTo(x, y) : ctx.moveTo(x, y); } ctx.stroke(); }
}
// Le fez : rouge, à gland noir. Dessiné sur la tête de celui que la table a coiffé.
function drawFez(ctx, x, y, s, fr) {
  const ink = '#15120f'; ctx.save(); ctx.lineJoin = 'round'; ctx.lineCap = 'round'; ctx.fillStyle = '#c43a1c'; ctx.strokeStyle = ink; ctx.lineWidth = Math.max(2, s * .12);
  ctx.beginPath(); ctx.moveTo(x - s * .5, y); ctx.lineTo(x - s * .36, y - s * .78); ctx.lineTo(x + s * .36, y - s * .78); ctx.lineTo(x + s * .5, y); ctx.closePath(); ctx.fill(); ctx.stroke();
  const sw = (n1(fr, 31) - .5) * s * .14; ctx.lineWidth = Math.max(1.5, s * .08); ctx.beginPath(); ctx.moveTo(x, y - s * .78); ctx.quadraticCurveTo(x + s * .5, y - s * .95, x + s * .62 + sw, y - s * .3); ctx.stroke();
  ctx.fillStyle = ink; ctx.beginPath(); ctx.ellipse(x + s * .62 + sw, y - s * .2, s * .07, s * .14, 0, 0, 7); ctx.fill(); ctx.restore();
}
// Le membre robot de l'enlevé (fer-blanc, voyant vert), et l'ancien membre resté par terre avec ses parasites.
function drawRobot(ctx, W, limb, fr) {
  const sx = limb % 2 === 0 ? -1 : 1, leg = limb >= 2, c = W / 2, x0 = c + sx * W * .3, y0 = c + (leg ? W * .16 : -W * .06), x1 = x0 + sx * W * .1, y1 = y0 + W * .1, x2 = x0 + sx * W * .05, y2 = y0 + W * .21;
  ctx.save(); ctx.lineCap = 'round'; ctx.lineJoin = 'round';
  for (const [col, lw] of [['#15120f', W * .11], ['#aebcbe', W * .06]]) { ctx.strokeStyle = col; ctx.lineWidth = lw; ctx.beginPath(); ctx.moveTo(x0, y0); ctx.lineTo(x1, y1); ctx.lineTo(x2, y2); ctx.stroke(); }
  ctx.fillStyle = '#15120f'; for (const [x, y] of [[x0, y0], [x1, y1]]) { ctx.beginPath(); ctx.arc(x, y, W * .034, 0, 7); ctx.fill(); }
  ctx.strokeStyle = '#15120f'; ctx.lineWidth = W * .03; const op = (fr % 8 < 4 ? .06 : .035) * W; ctx.beginPath(); ctx.moveTo(x2, y2); ctx.lineTo(x2 - op, y2 + W * .07); ctx.moveTo(x2, y2); ctx.lineTo(x2 + op, y2 + W * .07); ctx.stroke();
  ctx.fillStyle = fr % 6 < 3 ? '#5fe08a' : '#2a7f66'; ctx.beginPath(); ctx.arc(x0, y0, W * .02, 0, 7); ctx.fill();
  const tx = c - sx * W * .28, ty = c + W * .38; ctx.strokeStyle = '#15120f'; ctx.lineWidth = W * .075; ctx.beginPath(); ctx.moveTo(tx - W * .08, ty); ctx.lineTo(tx + W * .07, ty - W * .03); ctx.stroke();
  ctx.fillStyle = '#c43a1c'; for (let k = 0; k < 5; k++) { ctx.beginPath(); ctx.arc(tx - W * .08 + k * W * .04 + (n1(fr, k) - .5) * W * .03, ty - W * .05 - n1(k, fr) * W * .05, W * .014, 0, 7); ctx.fill(); }
  ctx.restore();
}
function drawHero(cv, cls, fr) {
  const ctx = cv.getContext('2d'), W = cv.width, c = W / 2, ink = '#15120f', si = DATA.classes[cls].suit;
  ctx.clearRect(0, 0, W, W); ctx.fillStyle = SUITCOL[si]; ctx.beginPath(); ctx.arc(c, c, W * .46, 0, 7); ctx.fill(); ctx.strokeStyle = ink; ctx.lineWidth = W * .035; ctx.stroke(); ctx.fillStyle = ink;
  if (cls === 'crapaud') { blob(ctx, c, c + W * .1, W * .33, W * .2, 3, fr, .08); ctx.fill(); blob(ctx, c - W * .15, c - W * .08, W * .1, W * .1, 4, fr, .08); ctx.fill(); blob(ctx, c + W * .15, c - W * .08, W * .1, W * .1, 5, fr, .08); ctx.fill(); eye(ctx, c - W * .15, c - W * .1, W * .06, fr, 1); eye(ctx, c + W * .15, c - W * .1, W * .06, fr, 2); ctx.strokeStyle = '#f4ecd8'; ctx.lineWidth = W * .03; ctx.beginPath(); ctx.moveTo(c - W * .2, c + W * .12); ctx.quadraticCurveTo(c, c + W * .2, c + W * .2, c + W * .12); ctx.stroke(); }
  else if (cls === 'rat') { ctx.beginPath(); ctx.moveTo(c - W * .28, c - W * .08); ctx.lineTo(c + W * .28, c - W * .08); ctx.lineTo(c, c + W * .34); ctx.closePath(); ctx.fill(); blob(ctx, c - W * .22, c - W * .16, W * .13, W * .13, 6, fr, .1); ctx.fill(); blob(ctx, c + W * .22, c - W * .16, W * .13, W * .13, 7, fr, .1); ctx.fill(); eye(ctx, c - W * .1, c + W * .02, W * .05, fr, 3); eye(ctx, c + W * .1, c + W * .02, W * .05, fr, 4); ctx.fillStyle = '#c43a1c'; ctx.beginPath(); ctx.arc(c, c + W * .32, W * .04, 0, 7); ctx.fill(); ctx.fillStyle = '#d19a12'; ctx.beginPath(); ctx.moveTo(c - W * .2, c - W * .3); ctx.lineTo(c, c - W * .44); ctx.lineTo(c + W * .2, c - W * .3); ctx.closePath(); ctx.fill(); ctx.stroke(); }
  else if (cls === 'hibou') { blob(ctx, c, c + W * .04, W * .28, W * .32, 8, fr, .06); ctx.fill(); ctx.beginPath(); ctx.moveTo(c - W * .26, c - W * .16); ctx.lineTo(c - W * .2, c - W * .4); ctx.lineTo(c - W * .06, c - W * .22); ctx.moveTo(c + W * .26, c - W * .16); ctx.lineTo(c + W * .2, c - W * .4); ctx.lineTo(c + W * .06, c - W * .22); ctx.fill(); eye(ctx, c - W * .12, c - W * .04, W * .1, fr, 5); eye(ctx, c + W * .12, c - W * .04, W * .1, fr, 6); ctx.fillStyle = '#d19a12'; ctx.beginPath(); ctx.moveTo(c - W * .04, c + W * .06); ctx.lineTo(c + W * .04, c + W * .06); ctx.lineTo(c, c + W * .16); ctx.fill(); }
  else { ctx.strokeStyle = ink; ctx.lineWidth = W * .13; ctx.lineCap = 'round'; ctx.beginPath(); ctx.moveTo(c - W * .2, c + W * .28); ctx.bezierCurveTo(c + W * .4, c + W * .26, c - W * .44, c - W * .02, c + W * .12, c - W * .2); ctx.stroke(); blob(ctx, c + W * .14, c - W * .22, W * .13, W * .1, 9, fr, .08); ctx.fill(); eye(ctx, c + W * .16, c - W * .24, W * .045, fr, 7); ctx.strokeStyle = '#c43a1c'; ctx.lineWidth = W * .025; ctx.beginPath(); ctx.moveTo(c + W * .26, c - W * .2); ctx.lineTo(c + W * .38, c - W * .16 + (n1(fr, 1) - .5) * 4); ctx.stroke(); }
  if (G.robotCls === cls) drawRobot(ctx, W, G.robotLimb, fr);
  if (G.fezCls === cls) { const at = { crapaud: [0, -.17], rat: [0, -.27], hibou: [0, -.27], serpent: [.14, -.3] }[cls]; drawFez(ctx, c + W * at[0], c + W * at[1], W * .26, fr); }
}

// ---------- shaders ----------
let bg, fx; const FXS = []; let dark = 0, pulse = 0, t0 = performance.now();
function initGL() {
  bg = mkGL($('#bg'), BG_FRAG, false); fx = mkGL($('#fx'), FX_FRAG, true);
  for (let i = 0; i < 12; i++) FXS.push({ x: 0, y: 0, start: 0, type: -1, sc: 1, seed: 0 });
  if (fx) { fx.gl.enable(fx.gl.BLEND); fx.gl.blendFunc(fx.gl.ONE, fx.gl.ONE_MINUS_SRC_ALPHA); }
  const resize = () => { const d = Math.min(1.5, devicePixelRatio || 1); for (const c of [$('#bg'), $('#fx')]) { c.width = innerWidth * d; c.height = innerHeight * d; } };
  addEventListener('resize', resize); resize(); requestAnimationFrame(loop);
}
let fxi = 0;
function spawn(type, x, y, sc = 1) { const d = $('#fx').width / innerWidth; const f = FXS[fxi++ % 12]; f.x = x * d; f.y = (innerHeight - y) * d; f.start = (performance.now() - t0) / 1000; f.type = type; f.sc = sc; f.seed = Math.random() * 10; }
function loop(now) {
  const t = (now - t0) / 1000; dark *= .96; pulse *= .93;
  if (bg) { const g = bg.gl; g.viewport(0, 0, g.canvas.width, g.canvas.height); g.uniform2f(bg.u('uRes'), g.canvas.width, g.canvas.height); g.uniform1f(bg.u('uTime'), t); g.uniform1f(bg.u('uDark'), dark); g.uniform1f(bg.u('uPulse'), pulse); g.drawArrays(g.TRIANGLE_STRIP, 0, 4); }
  if (fx) { const g = fx.gl; g.viewport(0, 0, g.canvas.width, g.canvas.height); g.clearColor(0, 0, 0, 0); g.clear(g.COLOR_BUFFER_BIT); g.uniform2f(fx.u('uRes'), g.canvas.width, g.canvas.height); g.uniform1f(fx.u('uTime'), t);
    const A = new Float32Array(48), Bv = new Float32Array(48); FXS.forEach((f, i) => { A.set([f.x, f.y, f.start, t - f.start > 2 ? -1 : f.type], i * 4); Bv.set([f.sc, f.seed, 0, 0], i * 4); });
    g.uniform4fv(fx.u('uA'), A); g.uniform4fv(fx.u('uB'), Bv); g.drawArrays(g.TRIANGLE_STRIP, 0, 4); }
  const fr = Math.floor(t * 8); if (fr !== G.frame) { G.frame = fr; document.querySelectorAll('canvas[data-foe]').forEach(cv => drawFoe(cv, cv.dataset.foe, +cv.dataset.seed, fr, cv._st)); document.querySelectorAll('canvas[data-hero]').forEach(cv => drawHero(cv, cv.dataset.hero, fr)); }
  requestAnimationFrame(loop);
}
function center(id) { const e = document.querySelector('[data-id="' + id + '"]'); if (!e) return [innerWidth / 2, innerHeight / 2]; const r = (e.querySelector('canvas') || e).getBoundingClientRect(); return [r.left + r.width / 2, r.top + r.height / 2]; }
function floatTxt(id, txt, cls = '') { const [x, y] = center(id); const f = el('div', 'float ' + cls, txt); f.style.left = x + (Math.random() - .5) * 40 + 'px'; f.style.top = y - 10 + 'px'; document.body.append(f); setTimeout(() => f.remove(), 950); }
function banner(id, txt, cls = '') { const [x, y] = id < 0 ? [innerWidth / 2 - 135, innerHeight * .3] : center(id); const b = el('div', 'banner ' + cls, txt); b.style.left = x + 'px'; b.style.top = y - 60 + 'px'; document.body.append(b); setTimeout(() => b.remove(), 1050); }
function shake(big) { const a = $('#app'); a.classList.remove('shake', 'bigshake'); void a.offsetWidth; a.classList.add(big ? 'bigshake' : 'shake'); }
function flashCls(id, cls) { const e = document.querySelector('[data-id="' + id + '"]'); if (!e) return; e.classList.remove(cls); void e.offsetWidth; e.classList.add(cls); }

// ---------- sons (synthétisés : aucun fichier à charger) ----------
let AC = null, muted = false;
function audio() { if (!AC) { try { AC = new (window.AudioContext || window.webkitAudioContext)(); } catch (e) { AC = null; } } if (AC && AC.state === 'suspended') AC.resume(); }
function tone(f, d, type = 'sine', vol = .1, slide = 0, delay = 0) { const a = AC; if (!a || muted || G.speed > 3) return; const t = a.currentTime + delay, o = a.createOscillator(), g = a.createGain(); o.type = type; o.frequency.setValueAtTime(f, t); if (slide) o.frequency.exponentialRampToValueAtTime(Math.max(20, f * slide), t + d); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.0001, t + d); o.connect(g); g.connect(a.destination); o.start(t); o.stop(t + d + .03); }
function noise(d, vol = .12, freq = 1200, delay = 0) { const a = AC; if (!a || muted || G.speed > 3) return; const t = a.currentTime + delay, n = Math.floor(a.sampleRate * d), buf = a.createBuffer(1, n, a.sampleRate), ch = buf.getChannelData(0); for (let i = 0; i < n; i++) ch[i] = (Math.random() * 2 - 1) * (1 - i / n); const src = a.createBufferSource(), f = a.createBiquadFilter(), g = a.createGain(); src.buffer = buf; f.type = 'lowpass'; f.frequency.value = freq; g.gain.value = vol; src.connect(f); f.connect(g); g.connect(a.destination); src.start(t); }
const SFX = {
  card() { noise(.05, .07, 3200); tone(540, .05, 'triangle', .035, 1.5); },
  combo(n) { tone(392 * Math.pow(1.122, Math.min(n, 14)), .09, 'square', .03); },
  hit(n) { const b = Math.min(1, n / 40); noise(.08 + b * .12, .1 + b * .12, 1000 - b * 550); tone(150 - b * 70, .12 + b * .12, 'sine', .12 + b * .12, .5); },
  hurt() { noise(.16, .15, 480); tone(92, .22, 'sawtooth', .07, .6); },
  armor() { tone(880, .07, 'triangle', .05); tone(1320, .1, 'triangle', .035, 1, .04); },
  heal() { tone(523, .12, 'sine', .06); tone(784, .18, 'sine', .05, 1, .08); },
  mark(k) { tone([330, 392, 494, 587][k], .09, 'triangle', .05); },
  arcane() { [196, 247, 294, 392, 494, 588].forEach((f, i) => tone(f, 1.5 - i * .1, 'sawtooth', .05, 1, i * .1)); noise(1, .16, 380, .85); tone(55, 1.3, 'sine', .22, .5, .85); },
  voice() { tone(110, .8, 'sine', .09, .7); tone(117, .8, 'sine', .07, .7); noise(.5, .035, 300); },
  kill() { tone(233, .28, 'square', .05, .22); noise(.28, .11, 700); },
  seize() { tone(988, .1, 'square', .05); tone(1319, .28, 'square', .05, 1, .1); },
  power() { [392, 523, 659].forEach((f, i) => tone(f, .22, 'triangle', .05, 1, i * .06)); },
  win() { [392, 494, 588, 784].forEach((f, i) => tone(f, .4, 'triangle', .08, 1, i * .12)); },
  lose() { [294, 262, 220, 147].forEach((f, i) => tone(f, .55, 'sawtooth', .05, 1, i * .22)); }
};
// l'enchaînement du joueur en train de jouer : nombre de cartes et dégâts du tour
function comboShow(bump) {
  const e = $('#combo'), k = G.combo; if (!e) return; if (!k || k.who < 0 || (k.n < 2 && k.dmg < 20)) { e.className = ''; return; }
  const [x, y] = center(k.who); e.style.left = x + 'px'; e.style.top = y + 76 + 'px';
  e.innerHTML = (k.n >= 2 ? '<b>×' + k.n + '</b>' : '') + (k.dmg ? '<span>' + k.dmg + ' dégâts</span>' : '');
  e.className = 'on' + (k.n >= 8 || k.dmg >= 100 ? ' c3' : k.n >= 5 || k.dmg >= 50 ? ' c2' : ''); if (bump) { e.classList.remove('bump'); void e.offsetWidth; e.classList.add('bump'); }
}
function flyPrep(i, tid) {
  const e = document.querySelector('#hand .card[data-slot="' + i + '"]'); if (!e) return null; const r = e.getBoundingClientRect(), g = e.cloneNode(true);
  return () => { const [x, y] = tid >= 0 ? center(tid) : [innerWidth * .4, innerHeight * .32]; g.className = g.className.replace(' sel', '') + ' fly'; g.style.cssText = 'left:' + r.left + 'px;top:' + r.top + 'px;width:' + r.width + 'px;height:' + r.height + 'px'; document.body.append(g); void g.offsetWidth; g.style.transform = 'translate(' + (x - r.left - r.width / 2) + 'px,' + (y - r.top - r.height / 2) + 'px) scale(.2) rotate(' + (Math.random() * 30 - 15) + 'deg)'; g.style.opacity = '0'; setTimeout(() => g.remove(), 380); };
}
function recapHtml(c) {
  const st = G.stats; if (!st) return ''; const tot = st.dmg.reduce((a, b) => a + b, 0); if (!tot) return '';
  return '<p class="recap"><b>Dégâts infligés :</b> ' + c.heroes.map((h, i) => h.name.replace(/^L[ea] /, '') + ' <b>' + st.dmg[i] + '</b>').join(' · ') + (st.ga ? ' · Assauts généraux <b>' + st.ga + '</b>' : '') + '.' + (st.best > 0 ? ' Plus gros coup : <b>' + st.best + '</b> (' + c.heroes[st.bestWho].name + ').' : '') + (st.chain > 2 ? ' Plus long enchaînement : <b>×' + st.chain + '</b> (' + c.heroes[st.chainWho].name + ').' : '') + '</p>';
}

// ---------- rendu ----------
function build() {
  const c = G.c, foes = $('#foes'), heroes = $('#heroes'); foes.innerHTML = ''; heroes.innerHTML = '';
  for (const f of c.foes) foeDom(f);
  for (const h of c.heroes) {
    const d = el('div', 'hero' + (h.id === G.seat ? ' me' : '')); d.dataset.id = h.id;
    d.innerHTML = '<div class="port"><canvas width="92" height="92" data-hero="' + h.cls.id + '"></canvas><div class="who"><b>' + h.name + (h.id === G.seat ? ' (toi)' : '') + '</b><small>' + ROLE[h.cls.id] + (h.robot >= 0 ? ' · <b>' + LIMB[h.robot] + ' robot</b>' : '') + '</small><small class="piles"></small></div></div><div class="bar"><i></i><em class="notch"></em><b></b></div><div class="fam" style="display:none"></div><div class="st"></div><div class="rel"></div>';
    d.onclick = () => clickUnit(h.id); heroes.append(d);
  }
  $('#stageLabel').textContent = STAGES[G.stage].label;
  if (G.run && G.party && c.round <= 1) { const seen = new Set(); for (const f of c.foes) if (f.def.ruleName && !seen.has(f.def.id)) { seen.add(f.def.id); logLine(f.def.name + ' · ' + f.def.ruleName + ' : ' + f.def.rule, 'ru'); } }
  G.view = c.snap(); render();
}
function foeDom(f) {
  if (document.querySelector('[data-id="' + f.id + '"]')) return; const d = el('div', 'foe' + (f.def.unstoppable ? ' boss' : '')); d.dataset.id = f.id;
  d.innerHTML = '<div class="intent"></div><div class="frame"><canvas width="240" height="197" data-foe="' + f.def.id + '" data-seed="' + (f.id * 3.7) + '"></canvas><div class="name">' + f.name + '</div></div><div class="bar"><u></u><i></i><b></b></div><div class="sts"></div>' + (f.def.ruleName ? '<div class="rule" title="' + esc(f.def.rule) + '"><b>' + f.def.ruleName + '</b><span></span></div>' : '') + '<div class="tags"></div>';
  d.onclick = () => clickUnit(f.id); $('#foes').append(d);
}
function myFiole() { return G.fiole >= 0 && G.seat >= 0 ? G.c.heroes[G.seat].fioles[G.fiole] : null; }
function myCard() { return G.sel >= 0 && G.seat >= 0 ? G.c.heroes[G.seat].hand[G.sel] : null; }
function targeting() { if (G.busy) return null; if (G.boss) return G.sel >= 0 ? 'Hero' : null; if (myFiole()) return myFiole().aim === 'Enemy' ? 'Enemy' : 'Hero'; if (G.voice) return VOICES[G.voice].foe ? 'Enemy' : 'Hero'; const c = myCard(); return c ? c.def.aim : null; }
function render() {
  const v = G.view, c = G.c; if (!v) return; const tg = targeting(), team = [...new Set(v.h.filter(x => x.hp > 0).map(x => c.heroes[x.id].cls.suit))];
  v.f.forEach((s, i) => {
    const f = c.foes[i], d = document.querySelector('[data-id="' + s.id + '"]'); if (!d) return;
    d.classList.toggle('dead', s.hp <= 0); d.querySelector('.bar i').style.width = d.querySelector('.bar u').style.width = 100 * s.hp / f.maxHp + '%'; d.querySelector('.bar b').textContent = s.hp + ' / ' + f.maxHp + (s.armor ? '  +' + s.armor + ' armure' : ''); { const bar = d.querySelector('.bar'); let gm = bar.querySelector('.notch.gage'); const g = s.hp > 0 ? s.marks[3] : 0; if (g > 0) { if (!gm) { gm = document.createElement('em'); gm.className = 'notch gage'; bar.appendChild(gm); } gm.style.left = Math.min(100, 100 * g / f.maxHp) + '%'; gm.style.display = ''; gm.title = 'Gage ' + g + ' : à ' + g + ' PV ou moins, il est saisi.'; } else if (gm) gm.style.display = 'none'; } { const bar = d.querySelector('.bar'); let nt = bar.querySelector('.notch'); const me = G.c.heroes[G.seat], lim = me && me.hp > 0 && me.deck.some(q => q.def.fx.some(e => e.op === 'Gobble')) ? G.c.gobbleLimit(me, f) : 0; if (lim > 0 && s.hp > 0) { if (!nt) { nt = document.createElement('em'); nt.className = 'notch gob'; bar.appendChild(nt); } nt.style.left = 100 * lim / f.maxHp + '%'; nt.style.display = ''; bar.title = s.hp <= lim ? 'Assez bas : Gobe-le pour l\'avaler tout rond.' : 'À ' + lim + ' PV ou moins, tu peux l\'avaler tout rond.'; d.classList.toggle('gobable', s.hp <= lim); } else { if (nt) nt.style.display = 'none'; d.classList.remove('gobable'); } }
    const it = d.querySelector('.intent'), info = s.intent, hib = G.seat >= 0 && c.power(c.heroes[G.seat], 'RevealIntents') > 0, sees = !info || !info.hidden || hib; d.querySelector('canvas')._st = s;
    if (s.plays) { const all = G.boss || hib; it.innerHTML = s.plays.length ? s.plays.map(q => '<div' + (q.dmg && (all || !q.hidden) ? ' class="d"' : '') + '>' + (q.hidden && !all ? '? ? ? <small>carte face cachée</small>' : (q.hidden ? '👁 ' : '') + '<b>' + q.name + '</b> : ' + q.text) + '</div>').join('') : (v.boss && v.boss.announcing ? 'Il choisit…' : ''); it.className = 'intent multi' + (G.seat >= 0 && s.plays.some(q => (all || !q.hidden) && q.target === G.seat) ? ' onme' : ''); }
    else { it.textContent = info ? (sees ? (info.hidden ? '👁 ' : '') + info.text : '? ? ?') : ''; it.className = 'intent' + (info && info.dmg && sees ? ' dmg' : '') + (s.stunned ? ' stun' : '') + (info && sees && info.target === G.seat ? ' onme' : ''); }
    d.querySelector('.sts').innerHTML = s.st.map(stChip).join('');
    const ru = d.querySelector('.rule span'); if (ru) ru.textContent = s.rule ? ' · ' + s.rule : '';
    d.querySelector('.tags').textContent = [s.plays && v.boss.throne ? 'les roues tournent' : '', s.plays && v.boss.shields ? 'Sceau du Silence : ' + v.boss.shields : ''].filter(Boolean).join(' · ');
    d.classList.toggle('targetable', tg === 'Enemy' && s.hp > 0);
  });
  v.h.forEach((s, i) => {
    const h = c.heroes[i], d = document.querySelector('[data-id="' + s.id + '"]'); if (!d) return;
    d.classList.toggle('down', s.hp <= 0); d.classList.toggle('ended', s.ended && s.hp > 0); d.querySelector('.bar i').style.width = 100 * s.hp / h.maxHp + '%'; d.querySelector('.bar b').textContent = s.hp + ' / ' + h.maxHp; { const nt = d.querySelector('.bar .notch'), bar = d.querySelector('.bar'); const show = B.healOnlyFightWounds && h.startHp < h.maxHp; if (nt) { nt.style.display = show ? '' : 'none'; nt.style.left = 100 * h.startHp / h.maxHp + '%'; } bar.title = show ? 'Le trait : ta vie en entrant dans ce combat (' + h.startHp + '). Une carte de soin ne remonte pas plus haut. La vie perdue avant ne revient qu\'au Carole Hotel, par une fiole ou un événement.' : 'La vie perdue ne revient pas après le combat : seulement au Carole Hotel, par une fiole ou un événement.'; }
    d.querySelector('.piles').textContent = '⚡' + s.energy + ' · main ' + s.hand.length + ' · pioche ' + s.draw + ' · mue ' + s.ex;
    d.classList.toggle('shadow', !!s.shadow); d.classList.toggle('shown', !!s.shown); d.classList.toggle('jailed', s.jailed > 0); const fm = d.querySelector('.fam'); if (fm) { fm.style.display = s.familiar ? '' : 'none'; if (s.familiar) { fm.title = s.familiar.name + ' : ' + s.familiar.text + ' ' + DATA.familiarRule; fm.innerHTML = '<b>' + short(s.familiar.name) + '</b> ' + s.familiar.hp + '/' + s.familiar.maxHp + ' · morsure ' + s.familiar.bite; } }
    d.querySelector('.rel').innerHTML = s.relics.map(id => { const r = DATA.relics[id]; return '<span class="relic' + (r.louche ? ' louche' : '') + (r.insigne ? ' ins' : '') + '" title="' + esc(r.name + ' : ' + r.text) + '">' + short(r.name) + '</span>'; }).join('') + (s.fioles.length ? '<span class="flk" title="' + esc(s.fioles.map(id => DATA.fioles[id].name + ' : ' + DATA.fioles[id].text).join('\n')) + '">fioles ×' + s.fioles.length + '</span>' : '');
    d.querySelector('.st').innerHTML = (s.armor ? '<span class="stt arm" title="L\'Armure pare les coups des anges. Elle tombe au début de ton prochain tour, sauf ce qu\'une carte fait garder."><b>' + s.armor + '</b> Armure</span>' : '') + s.st.filter(q => q.id !== 'armure_gardee' || s.armor > 0).map(stChip).join('') + '<small>' + [h.cls.id === 'hibou' && !s.shadow ? 'en Lumière' : '', s.shown ? 'VISÉ PAR LA MAIN' : '', s.forge ? 'épée ' + (B.swordDamage + s.forge) : '', s.candles && s.candles.length ? 'cierges ' + s.candles.map(q => CANDLE[q.kind] + (q.kind === 2 ? ' ' + q.charge : '')).join(', ') + (s.flame ? ' (flamme +' + s.flame + ')' : '') : '', s.powers.length ? s.powers.length + ' pouvoir' + (s.powers.length > 1 ? 's' : '') : ''].filter(Boolean).join(' · ') + '</small>';
    d.classList.toggle('targetable', (tg === 'Hero' || tg === 'Ally' || (tg === 'Other' && s.id !== G.seat)) && (s.hp > 0 || (myFiole() ? myFiole().fx.some(e => e.op === 'Revive') : (myCard() && myCard().def.fx.some(e => e.op === 'Revive')))));
  });
  renderHand(); renderDime();
}
// Un état, écrit en clair : le chiffre en gros, le nom, et la phrase sous le doigt.
function stChip(q) { return '<span class="stt ' + (q.bad ? 'bad' : 'good') + ' k' + q.id + '" title="' + esc(q.name + (q.n ? ' ' + q.n : '') + ' : ' + q.text) + '">' + (q.n ? '<b>' + q.n + '</b> ' : '') + q.name + '</span>'; }
function cardHtml(d, cost, text, up) {
  const col = SUITCOL[CLSCOL[d.cls] ?? 1], kw = [d.retain ? 'Veille' : '', d.exhaust && d.kind !== 'Malediction' ? 'Mue' : '', d.sly ? 'Ruse' : '', d.ethereal ? 'Éphémère' : '', d.accord ? 'Accord' : ''].filter(Boolean);
  return '<div class="cost" style="background:' + col + '">' + (d.unplayable ? '✕' : d.costX ? 'X' : cost) + '</div><h3>' + d.name.replace(/^.* · /, '') + (up ? '+' : '') + '</h3><div class="kind">' + KIND[d.kind] + (RANK[d.rarity] >= 2 && d.rarity !== 'Interdit' ? ' · <span class="rr r' + d.rarity + '">' + RAR[d.rarity].toLowerCase() + '</span>' : '') + '</div><p>' + text + '</p>' + (kw.length ? '<div class="gr">' + kw.map(k => '<span class="chip">' + k + '</span>').join('') + '</div>' : '');
}
function renderDime() {
  const e = $('#dime'), r = G.run; if (!e || !r) return; e.innerHTML = 'Dîme <b>' + r.gauge + '</b>' + (G.iAmPossessed ? ' · ta bourse <b>' + r.dime + '</b>' : '');
  e.title = 'La jauge de la Dîme, visible de tous : ce que le possédé a gagné depuis le début (1 par combat sans être démasqué, 1 de plus quand il réussit son objectif secret, 2 quand un innocent est condamné). Elle recule d\'un cran quand il est démasqué.';
}
function renderBossHand() {
  const v = G.view.boss, hand = $('#hand'); hand.innerHTML = ''; if ($('#fioles')) $('#fioles').style.display = 'none'; const live = !G.busy && v.announcing; hand.classList.toggle('many', v.hand.length > 6);
  v.hand.forEach((hc, i) => {
    const c = hc.c, ok = live && c.cost <= v.energy, kind = c.op === 'Attack' || c.op === 'AttackAll' ? 'Attaque' : c.op === 'Armor' || c.op === 'HealAllies' ? 'Parade' : 'Pouvoir';
    const d = el('div', 'card bosscard k' + kind + (ok ? ' ready' : ' cool') + (G.sel === i ? ' sel' : '')); d.tabIndex = 0; d.dataset.slot = i;
    d.innerHTML = '<div class="cost" style="background:#4b1f6e">' + c.cost + '</div><h3>' + c.name + '</h3><div class="kind">Melchisédech' + (c.target ? ' · vise un héros' : '') + '</div><p>' + hc.text + (c.flavor ? '<br><i>' + c.flavor + '</i>' : '') + '</p>' + (c.exhaust ? '<div class="gr"><span class="chip">Mue</span></div>' : '');
    const go = () => bossClick(i); d.onclick = go; d.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); go(); } }; hand.append(d);
  });
  $('#end').disabled = !live; $('#end').textContent = live ? 'J\'ai parlé' : '…';
  $('#energy').innerHTML = '<b>' + v.energy + '</b><span>énergie</span>'; $('#piles').textContent = 'Pioche ' + v.draw + ' · Défausse ' + v.disc;
  const vb = $('#voices'); vb.style.display = ''; vb.innerHTML = '<b>Le Trône</b>';
  const b = el('button', 'vbtn' + (G.hide ? ' on' : ''), G.hide ? 'La prochaine carte sera face cachée' : 'Poser la prochaine face cachée (' + v.hiddenLeft + ')'); b.title = 'Une carte par tour peut être posée face cachée : la table voit qu\'il y a une carte, pas laquelle. Seul le Hibou la lit.'; b.disabled = !live || v.hiddenLeft <= 0; b.onclick = () => { G.hide = !G.hide; render(); }; vb.append(b);
}
function renderHand() {
  if (G.boss && G.view.boss) return renderBossHand();
  const me = G.c.heroes[G.seat], v = G.view.h[G.seat], hand = $('#hand'); hand.innerHTML = '';
  const live = !G.busy; hand.classList.toggle('many', v.hand.length > 6);
  v.hand.forEach((hc, i) => {
    const d0 = hc.c.def, ok = live && me.hp > 0 && !me.ended && !d0.unplayable && hc.cost <= v.energy && !(d0.needsEmptyDraw && me.draw.length > 0), pickable = live && G.pickFor >= 0 && i !== G.pickFor;
    const d = el('div', 'card k' + d0.kind + (ok ? ' ready' : '') + (!ok && !pickable ? ' cool' : '') + (G.sel === i || G.pickFor === i ? ' sel' : '') + (d0.kind === 'Malediction' ? ' cursed' : '') + (pickable ? ' graftable' : '') + (d0.rarity === 'Legendaire' ? ' leg' : '') + (d0.rarity === 'Mythique' ? ' myth' : '') + (hc.c.eph ? ' eph' : '') + (G.c.shadowNote(me, hc.c) ? ' omb' : ''));
    d.tabIndex = 0; d.dataset.slot = i; const om = G.c.shadowNote(me, hc.c); d.innerHTML = cardHtml(d0, hc.cost, om ? hc.text + '<b class="om">' + om + '</b>' : hc.text, hc.c.up) + (hc.c.kept > 0 && d0.retain ? '<div class="kept">gardée ' + hc.c.kept + ' tour' + (hc.c.kept > 1 ? 's' : '') + '</div>' : '') + (hc.c.eph ? '<div class="kept">copie</div>' : '');
    const go = () => clickCard(i); d.onclick = go; d.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); go(); } };
    hand.append(d);
  });
  $('#end').disabled = G.busy; $('#end').textContent = G.busy ? '…' : 'Fin du tour';
  $('#energy').innerHTML = '<b>' + v.energy + '</b><span>énergie</span>';
  $('#piles').textContent = 'Pioche ' + v.draw + ' · Défausse ' + v.disc + ' · Mue ' + v.ex;
  const fb = $('#fioles'); if (fb) { fb.style.display = me.fioles.length ? '' : 'none'; fb.innerHTML = '<b>Tes fioles (' + me.fioles.length + ' / ' + B.fioleSlots + ')</b>'; me.fioles.forEach((f, i) => { const b = el('button', 'fbtn' + (G.fiole === i ? ' on' : '') + (f.louche ? ' louche' : ''), short(f.name)); b.title = f.text + (f.aim === 'Enemy' ? ' (à lancer sur un ange)' : f.aim === 'Ally' ? ' (à boire, ou à tendre à un allié)' : '') + ' Gratuite, une seule fois.'; b.disabled = G.busy || me.hp <= 0 || me.ended; b.onclick = () => clickFiole(i); fb.append(b); }); }
  const vb = $('#voices'), poss = G.iAmPossessed && !G.c.boss; vb.style.display = poss ? '' : 'none';
  if (poss) { vb.innerHTML = '<b>Tes Voix (' + v.voices + ')</b>'; for (const k in VOICES) { const b = el('button', 'vbtn' + (G.voice === k ? ' on' : ''), VOICES[k].name); b.title = VOICES[k].text; b.disabled = G.busy || v.voices <= 0; b.onclick = () => { G.voice = G.voice === k ? null : k; G.sel = -1; G.pickFor = -1; hint(); render(); }; vb.append(b); } const o = G.run && G.run.objective; if (o) vb.append(el('small', 'obj', '<b>Objectif secret : ' + o.name + '.</b> ' + o.text + ' Réussi : 1 Dîme de plus.')); }
}
function hint(t) { $('#hintLine').textContent = t || (myFiole() ? 'Fiole « ' + short(myFiole().name) + ' » : clique ' + (myFiole().aim === 'Enemy' ? 'un ange.' : 'un héros (toi compris).') : G.boss ? (G.sel >= 0 ? 'Clique le héros visé.' : 'Tu tiens Melchisédech. Pose tes cartes : la table les voit, puis joue, puis elles s\'appliquent. Clique « J\'ai parlé » quand tu as fini.') : G.voice ? 'Voix « ' + VOICES[G.voice].name + ' » : clique ' + (VOICES[G.voice].foe ? 'un ange.' : 'un héros.') + ' Personne ne saura que c\'est toi.' : G.pickFor >= 0 ? 'Clique la carte de ta main ' + pickVerb(G.c.heroes[G.seat].hand[G.pickFor]) + '.' : G.sel >= 0 ? 'Clique la cible.' : HINT); }
function logLine(txt, cls) { const l = $('#log'), p = el('p', cls); p.textContent = txt; l.append(p); l.scrollTop = l.scrollHeight; }

// ---------- lecture animée des événements ----------
const CLSFX = { crapaud: 4, rat: 2, hibou: 3, serpent: 1 };
async function flush() {
  const c = G.c; G.busy = true;
  while (G.cursor < c.log.length) {
    const e = c.log[G.cursor++]; G.view = e.snap; if (e.secret) G.secrets.push(STAGES[G.stage].label + ', tour ' + e.snap.round + ' : ' + e.secret + ' → ' + e.text);
    const actor = e.actor >= 0 ? c.find(e.actor) : null, tgt = e.target >= 0 ? c.find(e.target) : null, [x, y] = e.target >= 0 ? center(e.target) : [innerWidth / 2, innerHeight * .4]; let wait = 0;
    switch (e.k) {
      case 'RoundStarted': logLine('Tour ' + e.amount, 'r'); G.combo = { who: -1, n: 0, dmg: 0 }; comboShow(); wait = 250; break;
      case 'CardPlayed': { const d = DATA.cards[e.card]; logLine(e.text, d.louche ? 'sh' : d.accord ? 'ac' : ''); flashCls(e.actor, 'active'); if (!G.combo || G.combo.who !== e.actor) G.combo = { who: e.actor, n: 0, dmg: 0 }; const k = G.combo; k.n++; SFX.card(); if (k.n >= 2) SFX.combo(k.n); if (G.stats && k.n > G.stats.chain) { G.stats.chain = k.n; G.stats.chainWho = e.actor; } if (k.n === 5 || k.n === 8) { banner(-1, (k.n === 5 ? 'Enchaînement ×5' : 'Déchaînement ×8'), 're'); pulse = Math.max(pulse, k.n === 5 ? .5 : .9); } comboShow(true); if (e.actor !== G.seat || d.accord || d.rarity === 'Legendaire') banner(e.actor, d.name.replace(/^.* · /, ''), d.accord ? 're' : ''); if (d.rarity === 'Legendaire') { pulse = .8; spawn(7, x, y, .55); } if (d.accord && tgt && tgt.hero && tgt !== actor) link(e.actor, e.target); wait = e.actor === G.seat ? 120 : 330; break; }
      case 'Damaged': { const hero = tgt.hero; if (e.amount > 0) floatTxt(e.target, '-' + e.amount, e.amount >= 30 ? 'big' : ''); if (hero) { if (e.amount > 0) SFX.hurt(); else SFX.armor(); } else SFX.hit(e.amount);
        if (!hero && actor && actor.hero && G.stats) { const st = G.stats, k = G.combo; st.dmg[e.actor] += e.amount; if (e.amount > st.best) { st.best = e.amount; st.bestWho = e.actor; } if (k && k.who === e.actor) { const was = k.dmg; k.dmg += e.amount; if (was < 100 && k.dmg >= 100) { banner(-1, 'Carnage : 100 dégâts en un tour', 're'); pulse = Math.max(pulse, .9); } comboShow(true); } } else if (!hero && G.stats && (e.vfx === 'grand_arcane' || e.vfx === 'grand_arcane_echo')) G.stats.ga += e.amount;
        if (!hero && e.amount >= 25) pulse = Math.max(pulse, .45); if (e.credit) floatTxt(e.target, e.credit, 'credit'); flashCls(e.target, 'hit');
        const ty = e.vfx === 'burn_tick' || e.vfx === 'epidemie' || e.vfx === 'combustion' ? 1 : e.vfx === 'verrues' ? 4 : actor && actor.hero ? (ARCHFX[(DATA.cards[e.vfx] || {}).arch] ?? CLSFX[actor.cls.id]) : 0; spawn(ty === 9 ? 3 : ty, x, y, hero ? 1.1 : e.amount >= 30 ? 1.6 : e.amount >= 12 ? 1.2 : .8); if (ty !== 0 && e.amount >= 14) spawn(0, x, y, 1.2);
        if (hero) { shake(e.amount >= 18); logLine(e.text); } else if (e.amount >= 25) shake(false); if (e.vfx === 'burn_tick' || e.vfx === 'verrues' || e.vfx === 'grand_arcane_echo') logLine(e.text); wait = hero ? 360 : e.vfx === 'babiole' ? 110 : 190; break; }
      case 'MarkApplied': spawn([4, 1, 3, 2][e.suit], x, y, .7); SFX.mark(e.suit); wait = 120; break;
      case 'ArmorGained': SFX.armor(); spawn(6, x, y, tgt.hero ? 1 : 1.3); floatTxt(e.target, '+' + e.amount, 'arm'); if (!tgt.hero) logLine(e.text); wait = 90; break;
      case 'Healed': SFX.heal(); spawn(3, x, y); floatTxt(e.target, '+' + e.amount, 'heal'); if (!tgt.hero) { logLine(e.text, 'sh'); if (e.vfx === 'note_tenue') banner(e.actor, 'Note tenue', 'sh'); } wait = e.vfx === 'note_tenue' ? 420 : 150; break;
      case 'Stunned': spawn(8, x, y, 1.4); banner(e.target, 'Sonné'); logLine(e.text); wait = 420; break;
      case 'Weakened': if (e.vfx === 'oeil_ferme') { spawn(8, x, y, .9); floatTxt(e.target, e.amount > 0 ? 'œil fermé' : 'plus un œil', 'credit'); if (e.amount === 0) { banner(e.target, 'Tous ses yeux sont fermés', 're'); logLine(e.text, 'ac'); } wait = 160; } else if (e.vfx === 'langue') { spawn(4, x, y, 1.5); banner(e.target, 'Tenu : dégâts ×2', 're'); logLine(e.text, 'ac'); wait = 420; } else { spawn(8, x, y, .8); wait = 150; } break;
      case 'Taunting': spawn(6, x, y, 1.25); logLine(e.text, 'ac'); wait = 250; break;
      case 'Buffed': if (e.vfx === 'forme_ombre' || e.vfx === 'forme_lumiere') { const sh = e.vfx === 'forme_ombre'; if (sh) { dark = 1; SFX.voice(); } else { pulse = .9; SFX.power(); } spawn(sh ? 5 : 3, x, y, 1.5); banner(e.target, sh ? 'Ombre' : 'Lumière', sh ? 'sh' : 're'); logLine(e.text, sh ? 'sh' : 'ac'); wait = 480; } else if (e.vfx === 'faim') { spawn(0, x, y, .9); floatTxt(e.target, '+' + e.amount + ' force', 'credit'); logLine(e.text, 'sh'); wait = 260; } else if (e.vfx === 'relais' || e.vfx === 'ruse' || e.vfx === 'decoction' || e.vfx === 'veillee' || e.vfx === 'tapage') { banner(e.target >= 0 ? e.target : -1, e.vfx === 'relais' ? 'Relais !' : e.vfx === 'ruse' ? 'Ruse !' : e.vfx === 'decoction' ? 'Décoction' : e.vfx === 'veillee' ? 'Veillée' : 'Tapage', e.vfx === 'tapage' ? 'sh' : 're'); logLine(e.text, e.vfx === 'tapage' ? 'sh' : 'ac'); wait = 380; } else if (e.vfx === 'forge' || e.vfx === 'bis' || e.vfx === 'trophee' || e.vfx === 'flamme' || e.vfx === 'silence_rangs' || (e.vfx || '').startsWith('cierge_') || (e.vfx || '').startsWith('souffle_')) { spawn(9, x, y, 1.1); if (e.vfx === 'bis' || e.vfx === 'trophee' || e.vfx === 'silence_rangs' || e.vfx.startsWith('souffle_')) banner(e.target >= 0 ? e.target : -1, e.vfx === 'bis' ? 'Bis !' : e.vfx === 'trophee' ? 'Trophée !' : e.vfx === 'silence_rangs' ? 'Silence !' : 'Soufflé', 're'); logLine(e.text, 'ac'); wait = 240; } else if (e.vfx === 'pouvoir') { SFX.power(); spawn(9, x, y, 1.4); logLine(e.text, 'gt'); wait = 300; } else { spawn(9, x, y); if (e.amount) floatTxt(e.target, '+' + e.amount + (e.vfx === 'energie' ? ' ⚡' : e.vfx === 'force' ? ' force' : ''), 'arm'); wait = 180; } break;
      case 'GrandArcane': SFX.arcane(); logLine(e.text, 'ga'); $('#stamp').className = ''; void $('#stamp').offsetWidth; $('#stamp').className = 'on'; spawn(7, x, y, 1); pulse = 1.6; shake(true); await sleep(900); for (let k = 0; k < 4; k++) spawn(k === 0 ? 4 : k, x + (Math.random() - .5) * 120, y + (Math.random() - .5) * 90, 1.6); wait = 700; break;
      case 'Familiar': { const fa = DATA.familiars[e.card] || {}; if (e.vfx === 'familier_mord') { SFX.hit(8); if (actor) link(e.actor, e.target); spawn(1, x, y, 1); wait = 220; } else if (e.vfx === 'familier_encaisse') { SFX.armor(); floatTxt(e.target, short(fa.name || 'familier') + ' −' + e.amount, 'arm'); logLine(e.text, 'ac'); wait = 260; } else if (e.vfx === 'familier_tombe') { banner(e.target, short(fa.name || 'Le familier') + ' tombe', 'sh'); logLine(e.text, 'sh'); wait = 420; } else if (e.vfx === 'familier_nourri') { SFX.heal(); floatTxt(e.target, 'nourri', 'heal'); logLine(e.text, 'ac'); wait = 200; } else { SFX.power(); spawn(3, x, y, 1.3); banner(e.target, e.vfx === 'familier_avale' ? 'Ravalé' : (fa.name || 'Familier') + ' !', 're'); logLine(e.text, 'ac'); wait = 480; } break; }
      case 'Fingers': SFX.kill(); pulse = Math.max(pulse, .7); spawn(0, x, y, 1.8); shake(false); banner(e.target, e.cancel ? 'Doigt replié : son coup est annulé !' : e.amount > 1 ? 'Un doigt se replie : ' + e.amount + ' restants' : 'Le poing se ferme', e.cancel || e.amount > 1 ? 're' : 'sh'); logLine(e.text, 'ga'); wait = e.cancel ? 900 : 650; break;
      case 'Pointed': SFX.voice(); dark = 1; if (actor) link(e.actor, e.target); spawn(5, x, y, 1.6); banner(e.target, 'Enfermé', 'sh'); logLine(e.text, 'sh'); wait = 1000; break;
      case 'Freed': SFX.power(); pulse = Math.max(pulse, .8); spawn(3, x, y, 1.4); banner(e.target, e.vfx === 'libere' ? 'Libéré !' : 'Relâché', 're'); logLine(e.text, 'ac'); wait = 700; break;
      case 'Finger': banner(e.actor, FINGERS[e.amount].replace(/^l[e']\s?/, '').replace(/^./, ch => ch.toUpperCase()), 'sh'); logLine(e.text, 'sh'); wait = 420; break;
      case 'Flinch': spawn(8, x, y, 1.2); banner(e.target, 'Coup annulé'); logLine(e.text, 'ac'); wait = 500; break;
      case 'Ovni': { const key = e.vfx; SFX.arcane(); pulse = Math.max(pulse, .9); spawn(key === 'sonde' ? 9 : 7, x, y, 1.3); if (actor && e.target !== e.actor) link(e.actor, e.target);
        banner(e.target, key === 'rayon_tracteur' ? (e.amount ? 'Soulevé : il perd son coup' : 'Trop lourd : Affaibli') : key === 'sonde' ? 'Sa main est montrée à tous' : 'Le Signal', 're'); logLine(e.text, 'ga');
        if (key === 'sonde') { const b = el('div', 'probe', '<b>La Sonde : la main de ' + (tgt ? tgt.name : '') + '</b><span>' + (e.seen && e.seen.length ? e.seen.join(' · ') : 'rien') + '</span>'); document.body.append(b); setTimeout(() => b.remove(), 5200 / G.speed); }
        wait = key === 'sonde' ? 1400 : 650; break; }
      case 'Mastery': banner(e.target, 'Maîtrise', 'ga'); logLine(e.text, 'ga'); wait = 500; break;
      case 'ArmorKept': floatTxt(e.target, 'garde ' + e.amount, 'arm'); logLine(e.text, 'ac'); wait = 200; break;
      case 'Seized': SFX.seize(); spawn(2, x, y, 2.2); banner(e.target, 'Saisi !', 're'); logLine(e.text, 'ga'); pulse = .8; wait = 700; break;
      case 'Voice': case 'Purged': SFX.voice(); dark = 1; spawn(5, x, y, 1.7); banner(e.target, e.vfx === 'sceau_silence' ? 'Marque avalée' : e.k === 'Purged' ? 'Tout s\'efface' : 'Une voix…', 'sh'); logLine(e.text, 'sh'); wait = 900; break;
      case 'Cursed': spawn(5, x, y, 1); logLine(e.text, 'sh'); if (e.vfx === 'douze_yeux') banner(-1, 'La roue a fait son tour', 'sh'); else if (e.vfx === 'echo') banner(e.actor, 'Écho', 'sh'); wait = e.vfx === 'douze_yeux' ? 700 : 350; break;
      case 'MarksConsumed': spawn(0, x, y, 1.6); banner(e.target, 'Marques effacées', 'sh'); logLine(e.text, 'sh'); wait = 500; break;
      case 'CardAdded': if (e.vis === 'Private') { if (e.forP === G.seat) { logLine(e.text, 'ac'); wait = 300; } } else if (e.vfx === 'passe') { link(e.actor, e.target); banner(e.target, e.card === 'grelot' ? 'Le Grelot !' : 'Passe-passe', 're'); logLine(e.text, 'ac'); wait = 450; } else if (e.vfx === 'copie' || e.vfx === 'rappel') { logLine(e.text, 'ac'); wait = 200; } break;
      case 'Exhausted': if (e.actor >= 0) { const [hx, hy] = center(e.actor); spawn(1, hx, hy, .5); } wait = 40; break;
      case 'FoeDied': SFX.kill(); pulse = Math.max(pulse, .5); spawn(0, x, y, 2.2); spawn(0, x + 30, y - 20, 1.5); logLine(e.text); wait = 420; break;
      case 'Downed': logLine(e.text, 'sh'); shake(true); wait = 500; break;
      case 'Revived': spawn(3, x, y, 2); banner(e.target, 'Relevé !', 're'); logLine(e.text, 'ac'); wait = 450; break;
      case 'MonsterTurn': logLine(c.boss ? 'Melchisédech agit.' : 'Les anges agissent.', 'r'); G.combo = { who: -1, n: 0, dmg: 0 }; comboShow(); wait = 350; break;
      case 'Jump': spawn(7, x, y, .5); banner(e.target, 'Les Marques sautent', 're'); logLine(e.text, 'ac'); SFX.mark(3); wait = 420; break;
      case 'Fiole': { const f = DATA.fioles[e.fiole]; SFX.heal(); logLine(e.text, f.louche ? 'sh' : 'ac'); banner(e.actor, short(f.name), f.louche ? 'sh' : 're'); if (tgt && e.actor !== e.target) link(e.actor, e.target); spawn(f.louche ? 5 : 9, x, y, 1.2); wait = 480; break; }
      case 'Summoned': foeDom(tgt); SFX.voice(); dark = .8; banner(e.actor, 'Il appelle', 'sh'); logLine(e.text, 'sh'); wait = 600; break;
      case 'Wager': pulse = 1; SFX.seize(); banner(-1, 'Le Pari est tenu', 'sh'); logLine(e.text, 'sh'); wait = 900; break;
      case 'Dime': SFX.voice(); dark = 1.2; banner(-1, 'Quelqu\'un a payé la Dîme', 'sh'); logLine(e.text, 'sh'); wait = 1100; break;
      case 'Fez': pulse = 1; SFX.card(); banner(-1, 'Le Fez', 'sh'); logLine(e.text, 'sh'); wait = 900; break;
      case 'Seal': dark = .8; spawn(5, x, y, 1.3); logLine(e.text, 'sh'); wait = 650; break;
      case 'Throne': SFX.arcane(); dark = 1.5; pulse = 1.2; shake(true); spawn(7, x, y, .8); banner(e.target, 'Les roues du Trône tournent', 'sh'); logLine(e.text, 'ga'); wait = 1200; break;
      case 'BossThinks': wait = G.boss ? 0 : 350; break;
      case 'BossPlay': { const all = G.boss || (G.seat >= 0 && c.power(c.heroes[G.seat], 'RevealIntents') > 0); logLine(e.hidden && all ? '👁 Face cachée. ' + e.real : e.text, 'sh'); if (e.target >= 0 && (!e.hidden || all)) spawn(5, x, y, .6); wait = G.boss ? 100 : 560; break; }
      case 'BossSpoke': logLine(e.text, 'r'); wait = 300; break;
      case 'BossCard': SFX.voice(); banner(e.actor, DATA.bossCards[e.card].name, 'sh'); logLine(e.text, 'sh'); dark = Math.max(dark, .5); wait = 480; break;
    }
    render(); if (wait) await sleep(wait);
  }
  G.view = c.snap(); G.busy = c.over; render();
}
function link(a, b) { const [x1, y1] = center(a), [x2, y2] = center(b), l = el('div', 'link'), len = Math.hypot(x2 - x1, y2 - y1); l.style.cssText = 'left:' + x1 + 'px;top:' + y1 + 'px;width:' + len + 'px;transform:rotate(' + Math.atan2(y2 - y1, x2 - x1) + 'rad)'; document.body.append(l); setTimeout(() => l.remove(), 900); }

// ---------- déroulé du combat ----------
function order() { return G.c.heroes.slice().sort((a, b) => ORDER.indexOf(a.cls.id) - ORDER.indexOf(b.cls.id)); }
async function botTurn(h) {
  const c = G.c, tr = h.id === G.tseat, r = c.round; if (tr) { Bot.voice(c, h); await flush(); }
  let n = 0; while (!c.over && c.round === r && !h.ended && h.hp > 0 && n++ < 40) { const fl = Bot.fiole(c, h, tr); if (fl) { c.useFiole(h.id, fl[0], fl[1]); await flush(); continue; } const b = Bot.best(c, h, tr, G.focus); if (!b) break; c.play(h.id, b[0], b[1]); await flush(); }
  if (!c.over && c.round === r) c.endTurn(h.id);
}
async function botsPlay(before) {
  const c = G.c, mine = G.seat < 0 ? 99 : ORDER.indexOf(c.heroes[G.seat].cls.id), r = c.round;
  const list = order(); if (!before) list.sort((a, b) => (a.jailed > 0 ? 1 : 0) - (b.jailed > 0 ? 1 : 0));
  for (const h of list) { const k = ORDER.indexOf(h.cls.id); if (h.id === G.seat || (before && (k > mine || h.jailed > 0)) || h.hp <= 0 || h.ended || c.over || c.round !== r) continue; await botTurn(h); await flush(); }
}
async function roundStart() {
  const c = G.c; G.focus = null; G.sel = -1; G.pickFor = -1; G.voice = null; G.fiole = -1; G.hide = false; await flush(); if (c.over) return finish();
  if (c.announcing) {
    if (G.boss) { G.busy = false; hint(); render(); return; }
    let b; while (c.announcing && (b = Bot.bossBest(c)) && c.bossPlay(b[0], b[1], b[2])) await flush();
    c.bossCommit(); await flush();
  }
  tableTurn();
}
async function tableTurn() {
  const c = G.c, r = c.round; await botsPlay(true); await flush(); if (c.over) return finish();
  if (G.seat < 0) return roundStart();
  if (c.heroes[G.seat].hp <= 0) return endTurn(true);
  // Enfermé : les alliés jouent d'abord. S'ils te libèrent, tu joues ; sinon ton tour finit avec le leur.
  if (c.heroes[G.seat].jailed > 0) { await botsPlay(false); await flush(); if (c.over) return finish(); if (c.round !== r) return roundStart(); if (c.heroes[G.seat].jailed > 0 || c.heroes[G.seat].ended) return endTurn(true); G.busy = false; hint('Libéré ! Tes alliés ont fait céder la Main : à toi de jouer.'); render(); return; }
  G.busy = false; hint(); render();
}
// ----- quand c'est toi qui tiens Melchisédech -----
function bossClick(i) {
  if (G.busy) return; const c = G.c, card = c.boss.hand[i]; if (!card || card.cost > c.boss.energy) return;
  if (card.target) { G.sel = G.sel === i ? -1 : i; const al = c.aliveH(); if (G.sel >= 0 && al.length === 1) return bossAct(i, al[0].id); hint(); render(); return; }
  bossAct(i, -1);
}
async function bossAct(i, tid) { const c = G.c, hide = G.hide && c.boss.hiddenLeft > 0, fly = flyPrep(i, c.boss.unit.id); G.sel = -1; if (c.bossPlay(i, tid, hide)) { G.hide = false; SFX.card(); if (fly) fly(); } await flush(); hint(); }
async function bossDone() { if (G.busy) return; const c = G.c; G.busy = true; G.sel = -1; G.hide = false; render(); c.bossCommit(); await flush(); tableTurn(); }
async function endTurn(force) {
  if (G.busy && force !== true) return; const c = G.c, r = c.round; G.busy = true; G.sel = -1; G.pickFor = -1; G.voice = null; G.fiole = -1; render();
  await botsPlay(false); if (!c.over && c.round === r && !c.heroes[G.seat].ended) c.endTurn(G.seat); await flush(); if (c.over) return finish(); roundStart();
}
function needsPick(c) { return c.def.fx.some(e => e.op === 'DiscardPick' || e.op === 'ExhaustPick' || e.op === 'CopyPick' || e.op === 'GiveCard'); }
function pickVerb(c) { const o = c && c.def.fx.find(e => e.op === 'CopyPick' || e.op === 'GiveCard' || e.op === 'DiscardPick'); return !o ? 'à sacrifier' : o.op === 'CopyPick' ? 'à copier' : o.op === 'GiveCard' ? 'à glisser à un allié' : 'à défausser'; }
function clickFiole(i) {
  if (G.busy || G.boss) return; const c = G.c, me = c.heroes[G.seat], f = me.fioles[i]; if (!f || me.ended || me.hp <= 0) return; G.sel = -1; G.pickFor = -1; G.voice = null;
  if (f.aim === 'None') { G.fiole = -1; if (c.useFiole(G.seat, i, -1)) flush().then(() => { hint(); if (c.over) finish(); }); return; }
  G.fiole = G.fiole === i ? -1 : i; hint(); render();
}
function clickCard(i) {
  if (G.busy || G.boss) return; const c = G.c, me = c.heroes[G.seat], card = me.hand[i]; if (!card || me.ended) return; G.fiole = -1;
  if (G.pickFor >= 0) { if (i === G.pickFor) { G.pickFor = -1; hint(); render(); return; } const p = G.pickFor; G.pickFor = -1; if (me.hand[p].def.aim !== 'None') { G.picked = i; G.sel = p; hint(); render(); return; } return act(p, -1, i); }
  G.voice = null; G.picked = -1; if (card.def.unplayable || c.costOf(me, card) > me.energy || (card.def.needsEmptyDraw && me.draw.length > 0)) return;
  if (needsPick(card) && me.hand.length > 1 && card.def.aim !== 'None') { G.pickFor = i; G.sel = -1; hint(); render(); return; }
  const t = card.def.aim;
  if (t !== 'None') { G.sel = G.sel === i ? -1 : i; const fs = c.aliveF(); if (G.sel >= 0 && t === 'Enemy' && fs.length === 1) return act(i, fs[0].id); hint(); render(); return; }
  if (needsPick(card) && me.hand.length > 1) { G.pickFor = i; G.sel = -1; hint(); render(); return; }
  act(i, -1);
}
function clickUnit(id) {
  if (G.busy) return; const c = G.c, u = c.find(id);
  if (G.boss) { if (G.sel >= 0 && u.hero && u.hp > 0) bossAct(G.sel, id); return; }
  if (G.fiole >= 0) { const i = G.fiole; G.fiole = -1; if (c.useFiole(G.seat, i, id)) flush().then(() => { hint(); if (c.over) finish(); }); else { hint(); render(); } return; }
  if (G.voice) { const k = G.voice; G.voice = null; if (c.useVoice(G.seat, k, id)) { G.susp[G.me] += .5; flush().then(() => { hint(); if (c.over) finish(); }); } else { hint(); render(); } return; }
  if (G.sel < 0) return; const t = myCard().def.aim; if ((t === 'Enemy') === !!u.hero) return; const pk = G.picked >= 0 ? G.picked : -1; G.picked = -1; act(G.sel, id, pk);
}
async function act(i, tid, pick = -1) { const c = G.c; G.sel = -1; const t = tid >= 0 ? c.find(tid) : null; if (t && !t.hero) G.focus = t; const fly = flyPrep(i, tid); if (!c.play(G.seat, i, tid, pick)) { hint(); render(); return; } if (fly) fly(); await flush(); hint(); if (c.over) finish(); }
const SUITWHO = ['du Crapaud', 'du Serpent', 'du Hibou', 'du Rat'];
const HINT = 'Clique une carte, puis sa cible. Les anges frappent tout le monde, et ton Armure tombe au début de ton tour. Passe la souris sur une pastille pour lire ce qu\'elle fait.';

// ---------- entre les combats ----------
function overlay(html) { const ov = el('div', 'overlay'), p = el('div', 'panel', html); ov.append(p); document.body.append(ov); return [ov, p]; }
function cardPick(d, up) { const b = el('button', 'pick cardpick ' + d.rarity + (d.louche ? ' louche' : ''), '<div class="card k' + d.kind + '">' + cardHtml(d, d.cost - (up && d.upCost ? 1 : 0), G.c.describe({ def: d, up: !!up, bonus: 0, kept: 0 }), up) + '</div><span class="rar">' + rarLine(d) + '</span>'); return b; }
function rarLine(d) { const sn = Bag.styleName(d), mine = G.party && G.party[G.me] && sn && d.cls === G.party[G.me].cls && inStyle(d, Bag.styleOf(G.party[G.me])); return (d.arch === 'ovni' ? 'OVNI' : RAR[d.rarity]) + (d.accord ? ' · carte d\'Accord' : '') + (sn ? ' · ' + sn : '') + (mine ? ' <i class="mine">ton style</i>' : ''); }
function offersFor(i, tier, extra) { const q = G.party[i]; return rollOffers(q.cls, G.rng, tier, 'p' + i, extra == null ? Run.relicSum(G.party, i, 'ExtraOffer') : extra, Bag.styleOf(q)); }
// La Maîtrise, dite en une phrase : où j'en suis, et ce que donnent les deux paliers.
// La vie est rare (demande de Loïc) : on montre où en est la table, et on dit d'où la vie peut encore venir.
function lifeLine(c) { if (B.healAfterFightPercent > 0) return ''; const bl = c && c.bled ? c.bled.map((b, i) => b[0] > 0 ? DATA.classes[G.party[i].cls].name + ' : sang versé ' + b[0] + ', rendu ' + b[1] : '').filter(Boolean) : []; return '<p class="life"><b>Vie de la table</b> : ' + G.party.map(q => DATA.classes[q.cls].name + ' ' + q.hp + ' / ' + q.max).join(' · ') + '.' + (bl.length ? ' <b>' + bl.join(' · ') + '</b> (la moitié des PV payés par tes propres cartes te revient ; jamais les coups des anges).' : '') + ' <b>La vie perdue ne revient pas</b> après un combat : seulement au Carole Hotel, par une fiole ou un événement. Plus la table traîne, plus elle arrive usée devant Melchisédech.</p>'; }
function masteryLine(p) { const m = Bag.progress(p), K = DATA.bag; return ' <b>La Maîtrise</b> : avec ' + K.masteryFirst + ' cartes d\'un même style, une carte de ce style vient en plus dans ta main au début de chaque combat ; avec ' + K.masterySecond + ', la première que tu joues à chaque tour coûte 1 de moins.' + (m.style ? ' Tu en es à <b>' + m.count + ' carte' + (m.count > 1 ? 's' : '') + ' de « ' + m.name + ' »</b>' + (m.level === 2 ? ' : Maîtrise complète.' : m.level === 1 ? ' : premier palier atteint.' : '.') : ''); }
// « Va avec : … » : les cartes du deck qui donnent ce que la carte cherche, ou cherchent ce qu'elle donne (mêmes règles que ArcanaLinks.cs).
function goesWith(d, deck, max = 3) {
  const bond = o => o.id === d.id ? 0 : (d.gives || []).filter(t => (o.wants || []).includes(t)).length + (o.gives || []).filter(t => (d.wants || []).includes(t)).length, seen = new Set(), out = [];
  for (const c of deck) { const o = c.def; if (o.kind === 'Malediction' || seen.has(o.id)) continue; seen.add(o.id); const n = bond(o); if (n > 0) out.push({ o, n }); }
  out.sort((x, y) => (y.o.rarity === 'Depart' ? 0 : 1) - (x.o.rarity === 'Depart' ? 0 : 1) || y.n - x.n || x.o.name.localeCompare(y.o.name));
  return out.slice(0, max).map(x => x.o);
}
function goesWithLine(d, deck) { const w = goesWith(d, deck); return w.length ? '<span class="with">Va avec : ' + w.map(o => o.name).join(', ') + '.</span>' : ''; }
function packsFor(i, tier, extra) { const q = G.party[i]; return rollPacks(q.cls, G.rng, tier, 'p' + i, extra == null ? Run.relicSum(G.party, i, 'ExtraOffer') : extra, Bag.styleOf(q)); }
// Le Troc : le souvenir choisi s'ajoute au deck, ou prend la place d'une carte de départ.
function keepOrSwap(d) {
  return new Promise(res => {
    const me = G.party[G.me], seen = {}, rows = []; me.deck.forEach((c, i) => { if (c.def.rarity !== 'Depart') return; const k = c.def.id + (c.up ? '+' : ''); if (!seen[k]) { seen[k] = { at: i, n: 0, c }; rows.push(seen[k]); } seen[k].n++; });
    if (!rows.length || !DATA.bag.swap) { me.deck.push(mk(d.id)); return res(); }
    const [ov, p] = overlay('<h2>' + d.name + '</h2><p><b>Le Troc.</b> Mets ce souvenir <b>à la place d\'une carte de base</b> : ton deck reste petit, et tu repioches plus souvent tes bonnes cartes. Ou ajoute-le simplement. Ton deck compte ' + me.deck.length + ' cartes.</p><div class="picks"></div>');
    rows.sort((a, b) => b.n - a.n); const box = p.querySelector('.picks');
    for (const r of rows) { const b = el('button', 'pick opt', '<span class="rar">à la place de</span><b>' + r.c.def.name + (r.c.up ? '+' : '') + '</b><small>' + G.c.describe({ def: r.c.def, up: r.c.up, bonus: 0, kept: 0 }) + '</small><small>Tu en as ' + r.n + '.</small>'); b.onclick = () => { Bag.swap(me, d, r.at); ov.remove(); res(); }; box.append(b); }
    const add = el('button', 'pick opt', '<span class="rar">sans rien retirer</span><b>L\'ajouter</b><small>Ton deck passe à ' + (me.deck.length + 1) + ' cartes.</small>'); add.onclick = () => { me.deck.push(mk(d.id)); ov.remove(); res(); }; box.append(add);
  });
}
async function finish() {
  const c = G.c; if (G.fin === c) return; G.fin = c; G.busy = true; render(); await sleep(500);
  if (c.boss) return ending(c.won);
  for (const id of c.louche) { G.susp[id] += 2; G.louche[id]++; }
  for (const id of c.loucheFiole) { G.susp[id] += 1.5; G.loucheFiole[id]++; }
  if (c.won) noteFight(c);
  c.bled = [];
  c.heroes.forEach((h, i) => { const before = Math.min(h.maxHp, Math.max(1, h.hp) + Math.floor(h.maxHp * B.healAfterFightPercent / 100) + c.power(h, 'HealAfterFight') + Run.relicSum(G.party, i, 'HealAfter')); G.party[i].hp = Math.min(h.maxHp, before + (c.won ? Math.floor((h.selfBled || 0) * (B.selfBleedReturnPercent || 0) / 100) : 0)); c.bled.push([h.selfBled || 0, G.party[i].hp - before]); if (i !== G.me && i === G.traitor && h.voices < B.voiceCharges) G.susp[i] += .5; });
  if (!c.won) return ending(false);
  const rep = Run.after(G.run, c, G.traitor); renderDime();
  c.heroes.forEach((h, i) => { for (const lost of h.cut) { const k = G.party[i].deck.indexOf(lost); if (k >= 0) G.party[i].deck.splice(k, 1); } });
  const drops = Run.fiolesAfter(G.run, G.party, c, G.rng), tier = Math.min(2, (c.tier || 0) + (c.wagerHp > 0 ? 1 : 0));
  G.party.forEach((p, i) => { if (i === G.me) return; Bag.takePack(p, Bot.pickPack(packsFor(i, tier), p.deck, i === G.traitor, G.rng), null, i === G.traitor); });
  await souvenir(c, drops, tier);
  const encD = DATA.encounters[STAGES[G.stage].enc] || {};
  if (encD.chest) await new Promise(res => { const [ov, p] = overlay(''); chestScreen(ov, p, '<h2>Ce qu\'elle tenait dans son poing</h2><p>' + encD.name + ' est tombée. Dans sa paume ouverte, il y avait de quoi continuer.</p>', res); });
  if (encD.insigne) await insigneScreen(encD.name);
  if (STAGES[G.stage].forbidden) await forbidden();
  const next = STAGES.slice(G.stage + 1).find(x => x.enc || x.final);
  if (G.iAmPossessed) await dimeShop(rep, !!next.final); else Run.botBuy(G.run, G.rng);
  G.stage++; while (!STAGES[G.stage].enc && !STAGES[G.stage].final) { const st = STAGES[G.stage]; $('#stageLabel').textContent = st.label; if (st.hotel) await hotel(st); else if (st.trial) await epreuve(st.trial); else if (st.event === 'garde') await gardeVote(); else if (st.event === 'fez') await fezVote(); else if (st.event === 'reliquaire') await reliquaireVote(); else if (st.event === 'guichet') await guichetVote(); else if (st.event === 'pari') await pariVote(); else if (st.event === 'offrande') await offrandeVote(); else if (st.event === 'archives') await archivesVote(); else if (st.event === 'casiers') await casiersVote(); else if (st.event === 'serrure') await serrureVote(); else if (st.event === 'enlevement') await enlevementVote(); else await eventVote(st.event); renderDime(); G.stage++; }
  startCombat();
}
// Le souvenir interdit : un par héros, une seule fois par partie, tard. Les autres ne voient qu'une carte face cachée.
const FORBID = { crapaud: 'Tu gardais une porte. Derrière, on frappait. On t\'avait dit de ne pas ouvrir. Tu n\'as pas ouvert. Tu es un très bon garde.', rat: 'Il riait trop fort, au premier rang. Ce jour-là, tu lui tenais la main. Ensuite tu tenais une moufle. Tu la tiens encore.', hibou: 'Tu as senti que ça venait. Tu as sonné la cloche. Ils sont tous venus. Ça a été plus simple pour tout le monde.', serpent: 'À neuf heures, tu l\'as sciée en deux, comme tous les soirs. Elle ne s\'est pas relevée. Dans la salle non plus, personne. Tu as salué quand même.' };
function giveForbidden() { G.party.forEach(q => { const id = DATA.classes[q.cls].forbidden; if (id && !q.deck.some(c => c.def.id === id)) q.deck.push(mk(id)); }); }
function forbidden() {
  return new Promise(res => {
    giveForbidden(); const me = G.party[G.me], d = DATA.cards[DATA.classes[me.cls].forbidden]; dark = 1.2; SFX.voice();
    const [ov, p] = overlay('<h2>Le souvenir interdit</h2><p class="clue">Il ferme ses yeux, un par un. Quatre restent ouverts une seconde de plus. Chacun ramasse le sien. Personne ne montre ce qu\'il a trouvé.</p><p class="poss">' + FORBID[me.cls] + '</p><div class="picks"></div><p>Cette carte rejoint ton deck. Elle est très forte, et elle coûte ce qu\'elle raconte. Tes compagnons ont reçu la leur : tu n\'en verras que le dos, et l\'effet.</p><button class="ghost" id="next">La garder</button>');
    const b = cardPick(d); b.disabled = true; b.style.flex = '0 0 210px'; b.style.margin = '0 auto'; p.querySelector('.picks').append(b);
    p.querySelector('#next').onclick = () => { ov.remove(); res(); };
  });
}
// La boutique secrète du possédé. Personne d'autre ne voit cet écran.
function dimeShop(rep, finalNext, intro) {
  return new Promise(res => {
    const r = G.run, [ov, p] = overlay(''); p.classList.add('dimeshop');
    const draw = () => {
      p.innerHTML = '<h2>La Dîme</h2><p class="poss">' + (intro || 'Un combat de plus sans être démasqué : <b>+1 Dîme</b>. Objectif secret « ' + rep.objective.name + ' » : ' + (rep.done ? '<b>réussi, +1 Dîme</b>.' : 'manqué.')) + ' Ta bourse : <b>' + r.dime + '</b>.</p><p>Personne ne voit cet écran. Un coup de pouce aux anges s\'annonce au prochain combat par « Quelqu\'un a payé la Dîme », sans nom. Les Sceaux ne se montrent qu\'au combat final, quand tu tiendras Melchisédech. Ce que tu gardes compte aussi : chaque Dîme non dépensée lui donne 1 % de PV.</p>' + (r.seals.length || r.pending.length ? '<p>Déjà payé : ' + r.seals.concat(r.pending).map(id => Run.buyOf(id).name).join(', ') + '.</p>' : '') + '<div class="picks shop"></div><button class="ghost" id="next">Continuer</button>';
      for (const b of Run.shop(r)) { if (finalNext && !b.seal) continue; const bt = el('button', 'pick opt', '<b>' + b.name + '</b><small>' + b.text + '</small><span class="rar">' + b.cost + ' Dîme' + (b.seal ? ' · Sceau' : '') + '</span>'); bt.disabled = b.cost > r.dime; bt.onclick = () => { if (Run.buy(r, b.id)) { dark = .8; renderDime(); draw(); } }; p.querySelector('.picks').append(bt); }
      p.querySelector('#next').onclick = () => { ov.remove(); res(); };
    };
    draw();
  });
}
// « Le Tri » : ce que dit l'écran des paquets sur les cartes qui sortent.
function sortLine(me) { const K = DATA.bag, need = Bag.sortCount(me), auto = K.packRemove - need; if (!need) return auto > 1 ? auto + ' cartes de base en sortent' : 'une carte de base en sort'; return (auto > 0 ? auto + ' carte' + (auto > 1 ? 's' : '') + ' de base en sort' + (auto > 1 ? 'ent' : '') + ', et ' : '') + 'tu choisis ' + (need > 1 ? need + ' cartes' : 'une carte') + ' à sortir (le Tri)'; }
// L'écran du Tri : le deck et les cartes du paquet ; on en désigne « need ». Rend les places choisies, null (le jeu choisit) ou false (retour).
function pickSort(me, pack, need) {
  return new Promise(res => {
    const [ov, p] = overlay('<h2>Le Tri</h2><p>Tu prends « ' + pack.name + ' » : ses ' + pack.cards.length + ' cartes entrent. Ton deck n\'a plus de cartes de base en double : <b>choisis ' + (need > 1 ? need + ' cartes' : 'une carte') + ' à sortir</b>, dans ton deck ou dans le paquet. Ton deck s\'affine au lieu de gonfler.</p><p class="sortn"></p><p><button class="ghost" id="ok">Sortir ces cartes</button> <button class="ghost" id="auto">Laisser le jeu choisir</button> <button class="ghost" id="back">Revenir aux paquets</button></p><div class="picks small"></div>');
    const chosen = new Set(), n0 = me.deck.length, all = me.deck.map((c, i) => ({ d: c.def, up: c.up, i, nw: false })).concat(pack.cards.map((d, k) => ({ d, up: false, i: n0 + k, nw: true })));
    const upd = () => { p.querySelector('.sortn').innerHTML = 'Choisies : <b>' + chosen.size + ' / ' + need + '</b>'; p.querySelector('#ok').disabled = chosen.size !== need; };
    for (const x of all) { if (x.d.kind === 'Malediction') continue; const b = cardPick(x.d, x.up); if (x.nw) b.classList.add('newcard'); b.onclick = () => { if (chosen.has(x.i)) { chosen.delete(x.i); b.classList.remove('cut'); } else if (chosen.size < need) { chosen.add(x.i); b.classList.add('cut'); } upd(); }; p.querySelector('.picks').append(b); }
    upd();
    p.querySelector('#ok').onclick = () => { if (chosen.size !== need) return; ov.remove(); res([...chosen]); };
    p.querySelector('#auto').onclick = () => { ov.remove(); res(null); };
    p.querySelector('#back').onclick = () => { ov.remove(); res(false); };
  });
}
function souvenir(c, drops = [], tier = c.tier || 0) {
  return new Promise(res => {
    const names = G.party.map(q => DATA.classes[q.cls].name), me = G.party[G.me], packs = packsFor(G.me, tier); SFX.win();
    const fl = drops.length ? '<p class="recap"><b>Fioles trouvées :</b> ' + drops.map(d => (d.player === G.me ? 'toi' : names[d.player]) + ' : <span title="' + esc(DATA.fioles[d.id].text) + '"><b>' + short(DATA.fioles[d.id].name) + '</b></span>' + (d.passedBy >= 0 ? ' (' + (d.passedBy === G.me ? 'tes poches étaient' : 'les poches de ' + names[d.passedBy] + ' étaient') + ' pleines)' : '')).join(' · ') + '.</p>' : '';
    const [ov, p] = overlay('<h2>Victoire</h2><p>Combat gagné en ' + c.round + ' tours' + (c.ga ? ', ' + c.ga + (c.ga > 1 ? ' Assauts généraux' : ' Assaut général') : '') + '. Choisis <b>un paquet</b> : ses ' + DATA.bag.packSize + ' cartes rejoignent ton deck pour le reste de la partie, et <b>' + sortLine(me) + '</b>. Ton deck compte ' + me.deck.length + ' cartes.' + masteryLine(me) + (c.wagerHp > 0 ? ' <b>Pari gagné</b> : les cartes sont un niveau au-dessus.' : '') + '</p>' + lifeLine(c) + recapHtml(c) + fl + '<div class="packs"></div><button class="ghost" id="skip">Ne rien prendre</button>');
    for (const k of packs) {
      const list = '<ul class="pack">' + k.cards.map(d => '<li class="' + d.rarity + (d.louche ? ' louche' : '') + '"><b>' + d.name + '</b><span class="rar">' + (d.arch === 'ovni' ? 'OVNI' : RAR[d.rarity]) + (d.accord ? ' · carte d\'Accord' : '') + (d.louche ? ' · louche' : '') + (d.arch2 && DATA.styles[d.arch2] ? ' · pont : ' + Bag.styleName(d) : '') + '</span>(' + d.cost + ') ' + G.c.describe({ def: d, up: false, bonus: 0, kept: 0 }) + goesWithLine(d, me.deck) + '</li>').join('') + '</ul>';
      const have = k.style ? me.deck.filter(c => inStyle(c.def, k.style) && c.def.rarity !== 'Depart').length : 0, K = DATA.bag, after = have + k.cards.filter(d => inStyle(d, k.style)).length;
      const goal = !k.style ? '' : '<small class="goal">Tu as ' + have + ' carte' + (have > 1 ? 's' : '') + ' de ce style. Avec ce paquet : <b>' + after + '</b>' + (after >= K.masterySecond ? (have >= K.masterySecond ? ' (Maîtrise complète).' : ' : <b>second palier de Maîtrise</b>.') : after >= K.masteryFirst ? (have >= K.masteryFirst ? ' sur ' + K.masterySecond + ' pour le second palier.' : ' : <b>premier palier de Maîtrise</b>.') : ' sur ' + K.masteryFirst + ' pour la Maîtrise.') + '</small>';
      const b = el('button', 'pick opt bag take' + (k.mine ? ' mine' : ''), '<span class="rar">' + (k.mine ? 'ton style' : k.style ? 'un autre style' : 'un peu de tout') + '</span><b>' + k.name + '</b><small>' + k.text + '</small>' + goal + list);
      b.onclick = async () => { if (ov.dataset.busy) return; const need = Bag.sortCount(me); let sort = null; if (need > 0) { ov.dataset.busy = '1'; ov.style.display = 'none'; sort = await pickSort(me, k, need); ov.style.display = ''; delete ov.dataset.busy; if (sort === false) return; } const gone = Bag.takePack(me, k, sort, false); logLine('Tu prends le paquet « ' + k.name + ' » : ' + k.cards.map(d => d.name).join(', ') + '.' + (gone.length ? ' ' + gone.map(d => d.name).join(', ') + (gone.length > 1 ? ' quittent' : ' quitte') + ' ton deck.' : ''), 'ac'); ov.remove(); res(); };
      p.querySelector('.packs').append(b);
    }
    p.querySelector('#skip').onclick = () => { ov.remove(); res(); };
  });
}
function healAll(n, pct) { G.party.forEach(p => { p.hp = Math.min(p.max, p.hp + (pct ? Math.floor(p.max * n / 100) : n)); }); }
function upgradeBots() { G.party.forEach((p, i) => { if (i === G.me) return; const ok = c => !c.up && c.def.kind !== 'Malediction', cd = p.deck.find(c => ok(c) && c.def.rarity !== 'Depart') || p.deck.find(ok); if (cd) cd.up = true; }); }
function pickUpgrade(h2, txt) {
  return new Promise(res => {
    const [ov, p] = overlay('<h2>' + h2 + '</h2><p>' + txt + '</p><div class="picks small"></div>'); const seen = new Set(); let n = 0;
    for (const cd of G.party[G.me].deck) { if (cd.up || seen.has(cd.def.id) || cd.def.kind === 'Malediction') continue; seen.add(cd.def.id); n++; const b = cardPick(cd.def, true); b.onclick = () => { cd.up = true; ov.remove(); res(); }; p.querySelector('.picks').append(b); }
    if (!n) { ov.remove(); res(); }
  });
}
async function hotel(st) {
  const last = !!st.last; healAll(B.hotelHealPercent, true); G.party.forEach((p, i) => { p.hp = Math.min(p.max, p.hp + Run.relicSum(G.party, i, 'HotelHeal')); }); upgradeBots();
  await pickUpgrade(last ? 'Le Carole Hotel, dernière nuit' : 'Le Carole Hotel', (last ? 'La même taupe, le même comptoir. Elle vous rend vos clefs sans demander vos noms. Derrière l\'hôtel, il n\'y a plus que la Salle du Trône. ' : 'Un hôtel délabré, tenu par une taupe qui ne pose pas de questions. ') + 'Tout le monde se repose (+30 % PV). Choisis une de tes cartes à améliorer.');
  await epreuve(last ? 'corde' : 'tronc');
  await veillee(!!st.tribunal);
  if (st.tribunal) await tribunal();
}

// ---------- événements votés ----------
const EVENTS = {
  balance: { title: 'La Balance', mode: 'Vote à bulletin secret', text: 'Une balance plus grande que vous. Deux plateaux vides. Un écriteau : « Posez un caillou. Un seul. » Derrière, quelqu\'un d\'immense attend, les bras croisés, sans vous regarder.',
    opts: [['Plateau de gauche', 'Tout le monde récupère 8 PV.'], ['Plateau de droite', 'Tout le monde améliore une carte et perd 4 PV max.']],
    rule: 'Seul le décompte s\'affiche : les cailloux ne sont pas signés. En cas d\'égalité, c\'est le plateau où se trouve le possédé qui descend.',
    poss: 'Tu es le possédé : à deux contre deux, ton plateau l\'emporte. Mais toute la table saura alors de quel côté tu étais.' },
  arc: { title: 'L\'Arc', mode: 'Vote à l\'unanimité', text: 'Un arc-en-ciel est tombé assez bas pour qu\'on le touche. C\'est la seule chose vraiment en couleurs que vous ayez vue depuis longtemps. Il est tiède, comme une promesse qu\'on tient encore.',
    opts: [['En détacher un morceau', 'Si les quatre le veulent : tout le monde améliore deux cartes.'], ['Se contenter de le toucher', 'Tout le monde récupère 6 PV.']],
    rule: 'Vote secret. Le morceau ne se détache que si les quatre bulletins disent oui. Le décompte s\'affiche, pas les noms.',
    poss: 'Tu es le possédé : un seul « contre » suffit à tout bloquer, et rien ne dit que c\'est le tien.' }
};
function eventVote(id) {
  return new Promise(res => {
    const ev = EVENTS[id];
    const [ov, p] = overlay('<h2>' + ev.title + '</h2><p class="clue">' + ev.text + '</p><p><b>' + ev.mode + '.</b> ' + ev.rule + '</p>' + (G.iAmPossessed ? '<p class="poss">' + ev.poss + '</p>' : '') + '<div class="picks"></div>');
    const cast = async mine => {
      const votes = G.party.map((q, i) => { if (i === G.me) return mine; const low = q.hp < q.max * .65, team = G.party.reduce((a, x) => a + x.hp / x.max, 0) / 4 < .65;
        if (id === 'balance') return i === G.traitor ? (team ? 1 : 0) : (low ? 0 : 1);
        return i === G.traitor ? (G.rng.next(10) < 7 ? 1 : 0) : (G.rng.next(10) < 1 ? 1 : 0); });
      const n = [votes.filter(v => v === 0).length, votes.filter(v => v === 1).length]; let win, out = '<h2>' + ev.title + '</h2>', up = 0;
      if (id === 'balance') {
        const tie = n[0] === n[1]; win = tie ? votes[G.traitor] : n[0] > n[1] ? 0 : 1;
        out += '<p>Décompte : gauche ' + n[0] + ', droite ' + n[1] + '. Les cailloux ne sont pas signés.</p>';
        if (tie) { out += '<p><b>Égalité.</b> Le plateau de ' + (win ? 'droite' : 'gauche') + ' descend quand même. « L\'un de vous pèse plus lourd qu\'il n\'en a l\'air. »</p><p>Toute la table vient d\'apprendre que le possédé a posé son caillou à ' + (win ? 'droite' : 'gauche') + '.</p>'; G.clues.push('À la Balance, il y a eu égalité : le possédé avait voté « ' + (win ? 'droite' : 'gauche') + ' ».'); dark = 1; }
        if (win === 0) { healAll(8); out += '<p>Tout le monde récupère 8 PV.</p>'; } else { G.party.forEach(q => { q.max -= 4; q.hp = Math.min(q.hp, q.max); }); upgradeBots(); up = 1; out += '<p>Tout le monde améliore une carte et perd 4 PV max.</p>'; }
      } else {
        win = n[1] === 0 ? 0 : 1; out += '<p>Décompte : ' + n[0] + ' pour, ' + n[1] + ' contre.</p>';
        if (win === 0) { upgradeBots(); upgradeBots(); up = 2; out += '<p><b>Unanimité.</b> Il en reste six couleurs. Personne ne recomptera. Tout le monde améliore deux cartes.</p>'; pulse = 1.2; }
        else { healAll(6); out += '<p><b>Il manquait ' + (n[1] > 1 ? n[1] + ' voix' : 'une voix') + '.</b> Personne ne la réclame. Tout le monde récupère 6 PV.</p><p>Quelqu\'un a dit non. Il a peut-être juste trouvé ça mal.</p>'; G.clues.push('À l\'Arc, ' + n[1] + ' bulletin' + (n[1] > 1 ? 's ont' : ' a') + ' bloqué le meilleur gain du chemin.'); dark = .6; }
      }
      p.innerHTML = out + '<button class="ghost" id="next">Continuer</button>';
      p.querySelector('#next').onclick = async () => { ov.remove(); for (let k = 0; k < up; k++) await pickUpgrade(ev.title, 'Choisis une de tes cartes à améliorer' + (up > 1 ? ' (' + (k + 1) + ' sur ' + up + ').' : '.')); res(); };
    };
    ev.opts.forEach((o, k) => { const b = el('button', 'pick opt', '<b>' + o[0] + '</b><small>' + o[1] + '</small>'); b.onclick = () => cast(k); p.querySelector('.picks').append(b); });
  });
}
// Le Fez : une seule fois par partie. La table coiffe un joueur ; rien ne se passe sur le moment. Au combat final, le fez sert le camp de celui qui le porte.
function fezVote() {
  return new Promise(res => {
    const names = G.party.map(q => DATA.classes[q.cls].name), Z = DATA.final.fez, pc = DATA.bossCards[Z.bossCard];
    const good = 'chaque héros commence avec ' + Z.tableEnergy + ' énergie et ' + Z.tableDraw + ' carte de plus, et le porteur lit les cartes que Melchisédech pose face cachée', bad = 'Melchisédech reçoit ' + Z.bossCards + ' cartes « ' + pc.name + ' » (toute la table perd 1 énergie au tour suivant), ' + Z.bossEnergy + ' énergie de plus au premier tour et ' + Z.bossHp + ' % de PV en plus';
    const [ov, p] = overlay('<h2>Le Fez</h2><p class="clue">Un portemanteau, tout seul, au milieu du chemin. Dessus, un fez rouge à gland noir. Dans la coiffe, une étiquette cousue : « Ne se prête pas. Ne se rend pas. » Il n\'y en a qu\'un, et il faut bien que quelqu\'un le porte. Sur le portemanteau, quelqu\'un a écrit : « ILS PORTENT TOUS LE MÊME CHAPEAU. » Dessous, griffé à hauteur de rat : « IL M\'ALLAIT BIEN. »</p><p><b>Une seule fois par partie, micros ouverts.</b> Chacun désigne celui qui portera le fez. Il le garde jusqu\'au bout, et rien ne se passe aujourd\'hui. Au combat final, le fez sert le camp de celui qui le porte.</p><ul class="reveal"><li><b>S\'il est resté loyal :</b> ' + good + '.</li><li><b>S\'il est possédé ce jour-là :</b> ' + bad + '.</li></ul><p>Le tribunal est passé : plus personne ne sera jugé. Il te reste ton carnet de fiches pour choisir la bonne tête.</p>' + carnetHtml() + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Fais-toi coiffer : plus personne ne peut te démasquer, et le fez travaillera pour toi.</p>' : '') + '<div class="picks"></div>');
    const cast = mine => {
      const votes = G.party.map((q, i) => { if (i === G.me) return mine; if (i === G.traitor) return G.rng.next(10) < 6 ? i : (i + 1 + G.rng.next(3)) % 4; if (G.rng.next(100) < 35) return i; let b = -1, bs = 1e9; for (let j = 0; j < 4; j++) { if (j === i) continue; const sc = G.susp[j] + G.rng.next(30) / 10; if (sc < bs) { bs = sc; b = j; } } return b; });
      const tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++); const max = Math.max(...tally), tied = [0, 1, 2, 3].filter(i => tally[i] === max), who = tied[G.rng.next(tied.length)];
      G.run.fez = who; G.fezCls = G.party[who].cls; SFX.card();
      p.innerHTML = '<h2>Le Fez</h2><p>Voix reçues : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + '.' + (tied.length > 1 ? ' Égalité : la courte paille a tranché.' : '') + '</p><div class="picks"><div class="pick"><canvas width="168" height="168" data-hero="' + G.party[who].cls + '"></canvas><b>' + names[who] + (who === G.me ? ' (toi)' : '') + '</b><small>porte le fez</small></div></div><p><b>' + (who === G.me ? 'Tu le coiffes.' : names[who] + ' le coiffe.') + '</b> Il lui va très bien. C\'est ce qui inquiète. Rien d\'autre ne se passe : on saura au combat final pour qui il travaillait.</p>' + (who === G.me && !G.iAmPossessed ? '<p class="clue">Toi seul le lis : « Il ne tombe pas sur tes yeux. C\'est la première fois que quelque chose est à ta taille. »</p>' : '') + (G.iAmPossessed ? '<p class="poss">' + (who === G.me ? '« Il te va. Garde-le pour le jour où tu changeras d\'habits. » Ils t\'ont coiffé. Si tu tiens jusqu\'au bout sans être démasqué, ' + bad + '.' : 'Le fez est sur une autre tête. Si elle reste loyale jusqu\'au bout, ' + good + '.') + '</p>' : '') + '<button class="ghost" id="next">Reprendre la route</button>';
      p.querySelector('#next').onclick = () => { ov.remove(); res(); };
    };
    G.party.forEach((q, i) => { const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + q.cls + '"></canvas><b>' + names[i] + (i === G.me ? ' (toi)' : '') + '</b><small>' + ROLE[q.cls] + '</small>'); b.onclick = () => cast(i); p.querySelector('.picks').append(b); });
  });
}
function gardeVote() {
  return new Promise(res => {
    const names = G.party.map(q => DATA.classes[q.cls].name);
    const [ov, p] = overlay('<h2>Le Tour de Garde</h2><p class="clue">La nuit tombe d\'un coup, comme un rideau. Il faut que l\'un de vous veille pendant que les autres dorment. Choisissez bien à qui vous tournez le dos.</p><p><b>Vote de confiance, micros ouverts.</b> Chacun désigne celui qui montera la garde. Les autres dorment et récupèrent 10 PV ; celui qui veille ne récupère rien. Si la table confie la nuit au possédé, il ouvre la porte aux anges. Vous ne le saurez pas : au prochain combat, vous lirez seulement « Quelqu\'un a payé la Dîme », comme pour n\'importe quel achat du possédé.</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Si c\'est toi qu\'ils choisissent, les anges du prochain combat auront 15 % de PV en plus et +1 Force, sans que cela te coûte une Dîme, et rien ne te désignera.</p>' : '') + carnetHtml() + '<div class="picks"></div>');
    const cast = mine => {
      const votes = G.party.map((q, i) => { if (i === G.me) return mine; if (i === G.traitor) return G.rng.next(10) < 6 ? i : (i + 1 + G.rng.next(3)) % 4; let b = -1, bs = 1e9; for (let j = 0; j < 4; j++) { const sc = G.susp[j] + G.rng.next(30) / 10 + (j === i ? .8 : 0); if (sc < bs) { bs = sc; b = j; } } return b; });
      const tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++); const max = Math.max(...tally), tied = [0, 1, 2, 3].filter(i => tally[i] === max), who = tied[G.rng.next(tied.length)];
      G.party.forEach((q, i) => { if (i !== who) q.hp = Math.min(q.max, q.hp + 10); });
      const open = who === G.traitor; if (open) G.run.pending.push('benir', 'aiguiser');
      p.innerHTML = '<h2>Le Tour de Garde</h2><p>Voix reçues : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + '.' + (tied.length > 1 ? ' Égalité : la courte paille a tranché.' : '') + '</p><p><b>' + (who === G.me ? 'C\'est toi qui veilles.' : names[who] + ' monte la garde.') + '</b> Les autres dorment et récupèrent 10 PV. Tout le monde dort, sauf un. Au matin, rien n\'a l\'air d\'avoir bougé.</p>' + (G.iAmPossessed ? '<p class="poss">' + (open ? 'Ils t\'ont tourné le dos. Tu as ouvert la porte : au prochain combat, les anges auront 15 % de PV en plus et +1 Force. La table lira seulement « Quelqu\'un a payé la Dîme ».' : 'Ce n\'est pas toi qui veilles. Rien à faire cette nuit.') + '</p>' : '') + '<button class="ghost" id="next">Reprendre la route</button>';
      p.querySelector('#next').onclick = () => { ov.remove(); res(); };
    };
    G.party.forEach((q, i) => { const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + q.cls + '"></canvas><b>' + names[i] + (i === G.me ? ' (toi)' : '') + '</b><small>' + ROLE[q.cls] + '</small>'); b.onclick = () => cast(i); p.querySelector('.picks').append(b); });
  });
}
// ---------- les événements qui paient : Reliquaire (coffre de reliques), Guichet, Pari, Offrande ----------
function heroPicks(p, cast, skipMe) { const names = G.party.map(q => DATA.classes[q.cls].name); G.party.forEach((q, i) => { if (skipMe && i === G.me) return; const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + q.cls + '"></canvas><b>' + names[i] + (i === G.me ? ' (toi)' : '') + '</b><small>' + ROLE[q.cls] + '</small>'); b.onclick = () => cast(i); p.querySelector('.picks').append(b); }); }
function trustVotes(mine) { return G.party.map((q, i) => { if (i === G.me) return mine; if (i === G.traitor) return G.rng.next(10) < 6 ? i : (i + 1 + G.rng.next(3)) % 4; let b = -1, bs = 1e9; for (let j = 0; j < 4; j++) { const sc = G.susp[j] + G.rng.next(30) / 10 + (j === i ? .8 : 0); if (sc < bs) { bs = sc; b = j; } } return b; }); }
function relicHtml(r) { return '<b>' + r.name + '</b><small>' + r.text + '</small><span class="rar">' + (r.louche ? 'relique louche' : r.insigne ? 'insigne' : r.cls ? 'réservée : ' + DATA.classes[r.cls].name : 'relique') + '</span>'; }
function chestScreen(ov, p, head, res) {
  const names = G.party.map(q => DATA.classes[q.cls].name), chest = Run.openChest(G.party, G.rng); pulse = 1; SFX.win();
  p.innerHTML = head + '<p><b>Le coffre.</b> Une relique par joueur. Elle reste sur toi toute la partie et tout le monde la voit. Dis laquelle tu veux : si deux joueurs veulent la même, la courte paille tranche, et le perdant prend une de celles qui restent.</p><div class="picks relics"></div><button class="ghost" id="skip">Prendre ce qui restera</button>';
  const done = mine => {
    const w = {}; G.party.forEach((q, i) => { w[i] = i === G.me ? mine : Bot.pickRelic(G.party, i, chest, i === G.traitor, G.rng); }); const out = Run.resolveChest(G.party, chest, w, G.rng); SFX.card();
    p.innerHTML = '<h2>Le partage</h2><ul class="reveal">' + out.map(o => { const r = o.relic && DATA.relics[o.relic]; if (!r) { const q = G.party[o.player]; q.hp = Math.min(q.max, q.hp + 10); } if (r && r.louche && o.player !== G.me) G.susp[o.player] += 1; return '<li><b>' + (o.player === G.me ? 'Toi' : names[o.player]) + ' :</b> ' + (r ? '<span class="relic' + (r.louche ? ' louche' : '') + '">' + r.name + '</span> ' + r.text : 'plus rien à sa taille dans le coffre : 10 PV à la place.') + (o.lost ? ' <i>(voulait la même qu\'un autre, a perdu à la courte paille)</i>' : o.contested ? ' <i>(disputée, gagnée à la courte paille)</i>' : '') + '</li>'; }).join('') + '</ul><p>Les reliques s\'affichent sous chaque héros pendant les combats : passe la souris dessus pour les relire.</p><button class="ghost" id="next">Reprendre la route</button>';
    p.querySelector('#next').onclick = () => { ov.remove(); res(); };
  };
  chest.forEach(r => { const b = el('button', 'pick opt relicpick' + (r.louche ? ' louche' : ''), relicHtml(r)); b.disabled = !Run.canUse(G.party, G.me, r); b.onclick = () => done(r.id); p.querySelector('.picks').append(b); });
  p.querySelector('#skip').onclick = () => done(null);
}
// Après un boss : chacun choisit un insigne (une relique plus forte), sans vote.
function insigneScreen(name) {
  return new Promise(res => {
    G.party.forEach((q, i) => { if (i === G.me) return; const id = Bot.pickRelic(G.party, i, Run.insigneOffers(G.party, i, G.rng), i === G.traitor, G.rng); if (id) Run.giveRelic(G.party, i, id); });
    const offers = Run.insigneOffers(G.party, G.me, G.rng); if (!offers.length) return res(); pulse = 1; SFX.win();
    const [ov, p] = overlay('<h2>Les insignes</h2><p>' + name + ' est tombé. Chacun choisit un insigne : une relique plus forte que les autres, gardée toute la partie. Tes compagnons choisissent le leur de leur côté.</p><div class="picks relics"></div>');
    offers.forEach(r => { const b = el('button', 'pick opt relicpick', relicHtml(r)); b.onclick = () => { Run.giveRelic(G.party, G.me, r.id); SFX.card(); ov.remove(); res(); }; p.querySelector('.picks').append(b); });
  });
}
function reliquaireVote() {
  return new Promise(res => {
    const E = DATA.events.reliquaire, names = G.party.map(q => DATA.classes[q.cls].name), cost = B.spoilCost;
    const [ov, p] = overlay('<h2>' + E.name + '</h2><p class="clue">' + E.text + '</p><p><b>Vote de confiance, micros ouverts.</b> Chacun désigne celui qui ouvre.</p><ul class="reveal"><li><b>S\'il ouvre pour de bon :</b> c\'est un coffre. Une relique par joueur, gardée toute la partie.</li><li><b>Mais il peut le trouver vide.</b> Le possédé le fait exprès (cela lui coûte ' + cost + ' Dîme). Un innocent le rate par maladresse ' + E.mishap + ' fois sur 100.</li><li>Dans les deux cas, la table lit exactement la même phrase.</li></ul>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Fais-toi désigner : tu pourras trouver le reliquaire vide' + (G.run.dime >= cost ? '' : ' (il te faudrait ' + cost + ' Dîme, tu n\'en as pas encore)') + '. Un innocent maladroit aurait donné la même chose.</p>' : '') + carnetHtml() + '<div class="picks"></div>');
    const cast = mine => {
      const votes = trustVotes(mine), tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++); const max = Math.max(...tally), tied = [0, 1, 2, 3].filter(i => tally[i] === max), who = tied[G.rng.next(tied.length)];
      const head = '<h2>' + E.name + '</h2><p>Voix reçues : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + '.' + (tied.length > 1 ? ' Égalité : la courte paille a tranché.' : '') + '</p><p><b>' + (who === G.me ? 'C\'est toi qui ouvres.' : names[who] + ' ouvre.') + '</b></p>';
      const empty = paid => {
        if (paid) G.run.dime -= cost; G.susp[who] += 1.5; G.clues.push('Au Reliquaire, ' + names[who] + ' a ouvert et l\'a trouvé vide.'); dark = 1; SFX.voice();
        p.innerHTML = head + '<p>' + E.spoiled.result + '</p><p><b>Pas de relique, pour personne.</b> Exprès ou par maladresse : rien ne le dit.</p>' + (who === G.me && !paid ? '<p class="clue">Tes pattes ont glissé. Ce n\'était pas voulu, mais personne n\'est obligé de te croire.</p>' : '') + (G.iAmPossessed ? '<p class="poss">' + (paid ? 'Tu as payé ' + cost + ' Dîme. Il t\'en reste ' + G.run.dime + '.' : 'Tu n\'y es pour rien, et cela t\'arrange bien.') + '</p>' : '') + '<button class="ghost" id="next">Reprendre la route</button>';
        p.querySelector('#next').onclick = () => { ov.remove(); renderDime(); res(); };
      };
      const open = () => chestScreen(ov, p, head + '<p>' + E.options[0].result + '</p>', res);
      if (who === G.traitor) {
        if (who !== G.me) return G.run.dime >= cost && G.rng.next(100) < 60 ? empty(true) : open();
        if (G.run.dime < cost) return open();
        p.innerHTML = head + '<p class="poss">Tout le monde te regarde ouvrir. Toi seul vois ce qu\'il y a dedans. Ta bourse : ' + G.run.dime + ' Dîme.</p><div class="picks"></div>';
        [['L\'ouvrir pour de bon', 'Le coffre apparaît : une relique par joueur, toi compris.', () => open()], ['Le trouver vide', 'Tu paies ' + cost + ' Dîme. Personne n\'a de relique. La table lira la même phrase que pour un innocent maladroit.', () => empty(true)]].forEach(o => { const b = el('button', 'pick opt', '<b>' + o[0] + '</b><small>' + o[1] + '</small>'); b.onclick = o[2]; p.querySelector('.picks').append(b); });
        return;
      }
      return G.rng.next(100) < E.mishap ? empty(false) : open();
    };
    heroPicks(p, cast);
  });
}
// Le Guichet : dénoncer a un prix, et rien de public ne dit jamais si la table a visé juste.
function guichetVote() {
  return new Promise(res => {
    const E = DATA.events.guichet, names = G.party.map(q => DATA.classes[q.cls].name);
    const [ov, p] = overlay('<h2>' + E.name + '</h2><p class="clue">' + E.text + '</p><p><b>Bulletin secret, micros ouverts.</b></p><ul class="reveal"><li>Chacun écrit en secret le nom de celui qu\'il croit possédé, ou coche « personne ».</li><li>Un joueur dénoncé <b>2 fois ou plus</b> reçoit une Malédiction (Stigmate) dans son deck.</li><li>S\'il était vraiment possédé : sa bourse secrète <b>perd 1 Dîme</b>. Bon pour la table.</li><li>S\'il était innocent : la bourse du possédé <b>gagne 1 Dîme</b>. Bon pour Melchisédech.</li><li>Le guichet ne dit jamais si vous avez visé juste, ni qui a écrit quoi. Vous voyez seulement combien de fois chacun a été dénoncé.</li></ul>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Écris le nom d\'un innocent : s\'il est dénoncé deux fois, il est maudit et ta bourse gagne 1 Dîme. Si c\'est toi qu\'ils dénoncent, tu perds 1 Dîme, et toi seul le sauras.</p>' : '') + carnetHtml() + '<div class="picks"></div><button class="ghost" id="skip">Cocher « personne »</button>');
    const cast = mine => {
      const votes = G.party.map((q, i) => { if (i === G.me) return mine; const tr = i === G.traitor; let b = -1, bs = tr ? -1 : 1.6; for (let j = 0; j < 4; j++) { if (j === i) continue; const sc = G.susp[j] + G.rng.next(tr ? 20 : 5) / (tr ? 10 : 2); if (sc > bs) { bs = sc; b = j; } } return b; });
      const tally = [0, 0, 0, 0]; votes.forEach(v => { if (v >= 0) tally[v]++; }); const named = [0, 1, 2, 3].filter(i => tally[i] >= 2); let whisper = '';
      let out = '<h2>' + E.name + '</h2><p>Dénonciations reçues : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + ' · « personne » ' + votes.filter(v => v < 0).length + '.</p>';
      for (const i of named) {
        G.party[i].deck.push(mk('stigmate')); const was = i === G.traitor; G.run.dime = was ? Math.max(0, G.run.dime - 1) : G.run.dime + 1; G.susp[i] += .5; G.clues.push('Au Guichet, ' + names[i] + ' a été dénoncé ' + tally[i] + ' fois.');
        out += '<p><b>' + (i === G.me ? 'Tu as été dénoncé ' : names[i] + ' a été dénoncé ') + tally[i] + ' fois</b> : une Malédiction (Stigmate) entre dans ' + (i === G.me ? 'ton' : 'son') + ' deck.</p>';
        whisper += (was ? 'C\'est toi qu\'ils ont dénoncé : ta bourse perd 1 Dîme. ' : 'Ils ont dénoncé un innocent : ta bourse gagne 1 Dîme. ');
      }
      if (named.length) { out += '<p>Le guichet a transmis. Si c\'était le possédé, sa bourse perd 1 Dîme ; si c\'était un innocent, elle en gagne 1. <b>Le guichet ne dit pas lequel.</b></p>'; dark = .8; SFX.voice(); }
      else out += '<p><b>Personne n\'a été dénoncé deux fois.</b> Le formulaire retourne sous la vitre. Rien ne change.</p>';
      if (G.iAmPossessed && whisper) out += '<p class="poss">Toi seul le lis. ' + whisper + 'Il t\'en reste ' + G.run.dime + '.</p>';
      p.innerHTML = out + '<button class="ghost" id="next">Reprendre la route</button>'; p.querySelector('#next').onclick = () => { ov.remove(); renderDime(); res(); };
    };
    heroPicks(p, cast, true); p.querySelector('#skip').onclick = () => cast(-1);
  });
}
// Le Pari : vote public juste avant un combat. Plus dur, mieux payé.
function pariVote() {
  return new Promise(res => {
    const E = DATA.events.pari, names = G.party.map(q => DATA.classes[q.cls].name), team = G.party.reduce((a, x) => a + x.hp / x.max, 0) / 4;
    const opts = [['Tenir le Pari', 'Au prochain combat, les anges ont ' + B.wagerHp + ' % de PV en plus et frappent ' + B.wagerDamage + ' % plus fort. Si vous gagnez : les souvenirs sont tirés un niveau au-dessus.'], ['Passer', 'Rien ne change.']];
    const [ov, p] = overlay('<h2>' + E.name + '</h2><p class="clue">' + E.text + '</p><p><b>Vote à patte levée, micros ouverts.</b> Tout le monde voit qui vote quoi. À deux contre deux, c\'est le côté du possédé qui l\'emporte. La table est à ' + Math.round(team * 100) + ' % de ses PV.</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Pousse au risque quand la table est blessée, mais le vote est public : à deux contre deux, ton côté gagne, et la table saura que le possédé en était.</p>' : '') + '<div class="picks"></div>');
    const cast = mine => {
      const votes = G.party.map((q, i) => { if (i === G.me) return mine; if (i === G.traitor) return team < .7 || G.rng.next(10) < 4 ? 0 : 1; const v = team > .72 ? 0 : 1; return G.rng.next(100) < 15 ? 1 - v : v; });
      const side = k => names.filter((n, i) => votes[i] === k).map((n, i) => n).join(', ') || 'personne', n0 = votes.filter(v => v === 0).length, tie = n0 === 2, win = tie ? votes[G.traitor] : n0 > 2 ? 0 : 1;
      if (win === 0) { G.run.wager = true; pulse = 1; SFX.seize(); } else SFX.card();
      if (tie) G.clues.push('Au Pari, il y a eu égalité : le possédé avait voté « ' + (win ? 'passer' : 'tenir') + ' » (' + side(win) + ').');
      if (team < .6) votes.forEach((v, i) => { if (v === 0 && i !== G.me) G.susp[i] += .7; });
      p.innerHTML = '<h2>' + E.name + '</h2><p>Pour tenir : ' + side(0) + '. Pour passer : ' + side(1) + '.</p>' + (tie ? '<p><b>Égalité.</b> Le chat regarde l\'un de vous un peu trop longtemps, puis tranche : « ' + (win ? 'on passe' : 'pari tenu') + ' ». Le possédé était de ce côté-là.</p>' : '') + '<p>' + E.options[win].result + ' <b>' + (win ? 'Le prochain combat ne change pas.' : 'Pari tenu : au prochain combat, les anges ont ' + B.wagerHp + ' % de PV en plus et frappent ' + B.wagerDamage + ' % plus fort. Gagnez, et les souvenirs seront un niveau au-dessus.') + '</b></p><button class="ghost" id="next">Pousser la porte</button>';
      p.querySelector('#next').onclick = () => { ov.remove(); res(); };
    };
    opts.forEach((o, k) => { const b = el('button', 'pick opt', '<b>' + o[0] + '</b><small>' + o[1] + '</small>'); b.onclick = () => cast(k); p.querySelector('.picks').append(b); });
  });
}
// ---------- le Bagage : un bonus de départ, choisi parmi trois (ArcanaBag.cs) ----------
function bagScreen() {
  return new Promise(res => {
    const names = G.party.map(q => DATA.classes[q.cls].name);
    G.party.forEach((q, i) => { if (i !== G.me) Bag.take(G.party, i, Bag.botPick(Bag.offers(G.party, i, G.rng), i === G.traitor, G.rng), G.rng); });
    const offers = Bag.offers(G.party, G.me, G.rng);
    const [ov, p] = overlay('<h2>Le Bagage</h2><p class="clue">Avant de monter, chacun fait son sac. Il n\'y a de place que pour une chose.</p><p>Tu pars avec 5 attaques et 5 armures toutes simples. Choisis <b>un</b> bagage : c\'est ton premier paquet, il donne une direction à ton deck. Ensuite, chaque combat gagné t\'offre un paquet de ' + DATA.bag.packSize + ' cartes, dont un toujours de ton style.' + masteryLine(G.party[G.me]) + '</p><div class="picks"></div><p class="recap">Tes compagnons ont déjà fait leur sac : ' + G.party.map((q, i) => i === G.me ? null : names[i] + ' a pris « ' + (Bag.offers(G.party, i, G.rng).find(o => o.id === q.bag) || {}).name + ' »').filter(Boolean).join(' · ') + '.</p>');
    for (const o of offers) {
      const list = o.cards.length ? '<ul class="pack">' + [...new Set(o.cards)].map(id => { const d = DATA.cards[id], n = o.cards.filter(x => x === id).length; return '<li><b>' + (n > 1 ? n + ' × ' : '') + d.name + '</b> (' + d.cost + ') ' + G.c.describe({ def: d, up: false, bonus: 0, kept: 0 }) + '</li>'; }).join('') + '</ul>' : '';
      const b = el('button', 'pick opt bag', '<span class="rar">' + (o.kind === 'Style' ? 'un style' : 'une surprise') + '</span><b>' + o.name + '</b><small>' + o.text + '</small>' + list);
      b.onclick = () => { Bag.take(G.party, G.me, o, G.rng); logLine('Ton bagage : ' + o.name + '.', 'ac'); ov.remove(); res(); }; p.querySelector('.picks').append(b);
    }
  });
}
// ---------- l'enquête ou la puissance du deck : Les Archives, Les Deux Casiers, Le Trou de Serrure ----------
const beforeCourt = () => G.stage < STAGES.findIndex(x => x.tribunal);
// Une piste vraie : une fiche « Le Flair » sur deux joueurs tirés au sort, glissée dans le carnet de ceux qui la reçoivent.
function truePiste(to) { const a = G.rng.next(4); let b = G.rng.next(3); if (b >= a) b++; let f = null; for (const i of to) f = answer(i, 1, a, b, false); return f; }
function archivesVote() {
  return new Promise(res => {
    const E = DATA.events.archives, names = G.party.map(q => DATA.classes[q.cls].name), early = beforeCourt();
    const [ov, p] = overlay('<h2>' + E.name + '</h2><p class="clue">' + E.text + '</p><p><b>L\'enquête ou la puissance.</b> ' + E.rules + ' Tout le monde voit qui vote quoi. À deux contre deux, c\'est le côté du possédé qui l\'emporte.' + (early ? ' <b>Le tribunal est encore devant vous.</b>' : '') + '</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Une piste lue par toute la table, personne ne peut la déformer : éloigne-les des dossiers, sans que ça se voie trop.</p>' : '') + carnetHtml() + '<div class="picks"></div>');
    const cast = mine => {
      const votes = G.party.map((q, i) => i === G.me ? mine : i === G.traitor ? (G.rng.next(10) < 8 ? 1 : 0) : (early && G.rng.next(100) < 60 ? 0 : 1));
      const side = k => names.filter((n, i) => votes[i] === k).join(', ') || 'personne', n0 = votes.filter(v => v === 0).length, tie = n0 === 2, win = tie ? votes[G.traitor] : n0 > 2 ? 0 : 1;
      let out = '<h2>' + E.name + '</h2><p>Pour lire les dossiers : ' + side(0) + '. Pour vider les tiroirs : ' + side(1) + '.</p>' + (tie ? '<p><b>Égalité.</b> Un classeur tombe tout seul du bon côté. Le possédé était de ce côté-là.</p>' : '') + '<p>' + E.options[win].result + '</p>';
      if (tie) G.clues.push('Aux Archives, il y a eu égalité : le possédé avait voté « ' + E.options[win].label + ' » (' + side(win) + ').');
      if (win === 0) { const f = truePiste([0, 1, 2, 3]); G.clues.push('Aux Archives, toute la table a lu : ' + ficheText(f)); out += '<p><b>Toute la table lit la même piste. Elle est vraie.</b></p><div class="fiches">' + ficheHtml(f) + '</div>'; SFX.power(); pulse = .8; }
      else { G.party.forEach((q, i) => { if (i === G.me) return; const d = Bot.pickReward(offersFor(i, 1, 0), q.deck, i === G.traitor, G.rng); if (d) Bag.botTake(q, d); }); upgradeBots(); out += '<p><b>Chacun choisit un souvenir d\'élite et améliore une carte.</b> Les dossiers resteront fermés.</p>'; SFX.win(); if (early) votes.forEach((v, i) => { if (v === 1 && i !== G.me) G.susp[i] += .4; }); }
      p.innerHTML = out + '<button class="ghost" id="next">Continuer</button>';
      p.querySelector('#next').onclick = async () => { ov.remove(); if (win === 1) { await pickSouvenir(E.name, 'Dans les tiroirs du bas : choisis un souvenir d\'élite.', 1); await pickUpgrade(E.name, 'Choisis une de tes cartes à améliorer.'); } res(); };
    };
    E.options.forEach((o, k) => { const b = el('button', 'pick opt', '<span class="rar">' + (k ? 'la puissance' : 'l\'enquête') + '</span><b>' + o.label + '</b><small>' + o.text + '</small>'); b.onclick = () => cast(k); p.querySelector('.picks').append(b); });
  });
}
function casiersVote() {
  return new Promise(res => {
    const E = DATA.events.casiers, early = beforeCourt();
    const [ov, p] = overlay('<h2>' + E.name + '</h2><p class="clue">' + E.text + '</p><p><b>L\'enquête ou la puissance, chacun pour soi.</b> ' + E.rules + (early ? ' <b>Le tribunal est encore devant vous.</b>' : '') + '</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé : la piste ne t\'apprendrait rien. Prends la malle, et dis que tu as pris l\'enveloppe si ça t\'arrange.</p>' : '') + carnetHtml() + '<div class="picks"></div>');
    const cast = mine => {
      const votes = G.party.map((q, i) => i === G.me ? mine : i === G.traitor ? 1 : (early && G.rng.next(100) < 50 ? 0 : 1)), n0 = votes.filter(v => v === 0).length; let mineF = null;
      votes.forEach((v, i) => { if (v === 0) { const f = truePiste([i]); if (i === G.me) mineF = f; } else if (i !== G.me) { const d = Bot.pickReward(offersFor(i, 2, 0), G.party[i].deck, i === G.traitor, G.rng); if (d) Bag.botTake(G.party[i], d); } });
      G.clues.push('Aux Deux Casiers : ' + n0 + ' enveloppe' + (n0 > 1 ? 's' : '') + ' et ' + (4 - n0) + ' malle' + (4 - n0 > 1 ? 's' : '') + '. On ne sait pas qui a pris quoi.'); SFX.card();
      p.innerHTML = '<h2>' + E.name + '</h2><p>Enveloppes prises : <b>' + n0 + '</b>. Malles prises : <b>' + (4 - n0) + '</b>. La Taupe ne dit pas qui a pris quoi.</p>' + (mineF ? '<p><b>Dans ton enveloppe, pour toi seul. Elle est vraie.</b></p><div class="fiches">' + ficheHtml(mineF) + '</div><p>Elle est dans ton carnet. À toi de la répéter à la table, ou de te taire.</p>' : '<p>Ta malle t\'attend.</p>') + '<button class="ghost" id="next">Continuer</button>';
      p.querySelector('#next').onclick = async () => { ov.remove(); if (mine === 1) await pickSouvenir(E.name, 'Dans ta malle : choisis un souvenir de boss.', 2); res(); };
    };
    E.options.forEach((o, k) => { const b = el('button', 'pick opt', '<span class="rar">' + (k ? 'la puissance' : 'l\'enquête') + '</span><b>' + o.label + '</b><small>' + o.text + '</small>'); b.onclick = () => cast(k); p.querySelector('.picks').append(b); });
  });
}
function serrureVote() {
  return new Promise(res => {
    const E = DATA.events.serrure, names = G.party.map(q => DATA.classes[q.cls].name);
    const [ov, p] = overlay('<h2>' + E.name + '</h2><p class="clue">' + E.text + '</p><p><b>Vote de confiance, micros ouverts.</b> ' + E.rules + '</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. S\'ils t\'envoient écouter, la piste est perdue pour eux, et tu leur raconteras ce que tu veux.</p>' : '') + carnetHtml() + '<div class="picks"></div>');
    const cast = mine => {
      const votes = trustVotes(mine), tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++); const max = Math.max(...tally), tied = [0, 1, 2, 3].filter(i => tally[i] === max), who = tied[G.rng.next(tied.length)];
      const f = truePiste([who]), before = G.party[G.me].deck.slice(); let lost = null;
      G.party.forEach((q, i) => { if (i === who) return; Bag.dropBasics(q, 1); if (i !== G.me) { const ok = c => !c.up && c.def.kind !== 'Malediction', cd = q.deck.find(c => ok(c) && c.def.rarity !== 'Depart') || q.deck.find(ok); if (cd) cd.up = true; } });
      if (who !== G.me) lost = before.find(c => !G.party[G.me].deck.includes(c)); SFX.card();
      p.innerHTML = '<h2>' + E.name + '</h2><p>Voix reçues : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + '.' + (tied.length > 1 ? ' Égalité : la courte paille a tranché.' : '') + '</p><p><b>' + (who === G.me ? 'C\'est toi qui écoutes.' : names[who] + ' colle son œil à la serrure.') + '</b> ' + E.options[0].result + '</p>'
        + (who === G.me ? '<p><b>Ce que tu as entendu, pour toi seul. C\'est vrai.</b></p><div class="fiches">' + ficheHtml(f) + '</div><p>Les autres ont retiré une carte de base et amélioré une carte. Toi, non.</p>' : '<p>' + names[who] + ' a entendu quelque chose : à lui de le répéter, ou de mentir.</p><p>' + (lost ? 'Une carte de base quitte ton deck : <b>' + lost.def.name + '</b>. ' : '') + 'Tu améliores une carte.</p>') + '<button class="ghost" id="next">Continuer</button>';
      p.querySelector('#next').onclick = async () => { ov.remove(); if (who !== G.me) await pickUpgrade(E.name, 'Choisis une de tes cartes à améliorer.'); res(); };
    };
    heroPicks(p, cast);
  });
}
// ---------- L'Enlèvement : à peu près une partie sur cinq. Le désigné revient avec un membre robot et des cartes OVNI. ----------
function showCard(d) { return '<div class="cardpick ' + d.rarity + '"><div class="card k' + d.kind + '">' + cardHtml(d, d.cost, G.c.describe({ def: d, up: false, bonus: 0, kept: 0 }), false) + '</div><span class="rar">' + rarLine(d) + '</span></div>'; }
function enlevementVote() {
  return new Promise(res => {
    const E = DATA.events.enlevement, names = G.party.map(q => DATA.classes[q.cls].name); dark = 1; SFX.voice();
    const [ov, p] = overlay('<h2>' + E.name + '</h2><p class="clue">' + E.text + '</p><p><b>Vote de confiance, micros ouverts.</b> ' + E.rules + '</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Si c\'est toi qui montes, ces cartes ne serviront jamais la table.</p>' : '') + '<div class="picks"></div>');
    const cast = mine => {
      const votes = trustVotes(mine), tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++); const max = Math.max(...tally), tied = [0, 1, 2, 3].filter(i => tally[i] === max), who = tied[G.rng.next(tied.length)], q = G.party[who], me = who === G.me;
      const got = Bag.abduct(q, G.rng); G.robotCls = q.cls; G.robotLimb = q.robot; dark = 1.4; pulse = 1; SFX.arcane();
      G.clues.push('À L\'Enlèvement, ' + names[who] + ' est monté dans la lumière et en est revenu avec un ' + LIMB[q.robot] + ' robot.');
      const limb = me ? LIMBS[q.robot].replace(/^son /, 'ton ').replace(/^sa /, 'ta ') : LIMBS[q.robot];
      p.innerHTML = '<h2>' + E.name + '</h2><p>Voix reçues : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + '.' + (tied.length > 1 ? ' Égalité : la lumière a choisi.' : '') + '</p><p><b>' + (me ? 'C\'est toi qui montes.' : names[who] + ' monte.') + '</b> ' + E.options[0].result + '</p><div class="abduct"><canvas width="168" height="168" data-hero="' + q.cls + '"></canvas><p>' + (me ? 'Tu reviens' : names[who] + ' revient') + ' au matin, posé au milieu du chemin comme un colis. Il ' + (me ? 'te' : 'lui') + ' manque ' + limb + ' ; à la place, quelque chose en fer-blanc qui bourdonne. L\'ancien traîne derrière, plein de petites choses qui bougent.</p></div><p><b>Dans ' + (me ? 'ton' : 'son') + ' deck, pour le reste de la partie :</b></p><div class="picks small">' + got.concat('parasite').map(id => showCard(DATA.cards[id])).join('') + '</div><button class="ghost" id="next">Reprendre la route</button>';
      p.querySelector('#next').onclick = () => { ov.remove(); res(); };
    };
    heroPicks(p, cast);
  });
}
// L'Offrande : chacun donne ou garde en secret. On sait combien d'enveloppes manquent, jamais lesquelles.
function pickSouvenir(title, txt, tier) {
  return new Promise(res => {
    const offers = offersFor(G.me, tier, 0), [ov, p] = overlay('<h2>' + title + '</h2><p>' + txt + '</p><div class="picks"></div><button class="ghost" id="skip">Ne rien prendre</button>');
    for (const d of offers) { const b = cardPick(d); b.onclick = async () => { ov.remove(); await keepOrSwap(d); res(); }; p.querySelector('.picks').append(b); }
    p.querySelector('#skip').onclick = () => { ov.remove(); res(); };
  });
}
function offrandeVote() {
  return new Promise(res => {
    const E = DATA.events.offrande, T = E.tiers, KEEP = 12;
    const [ov, p] = overlay('<h2>' + E.name + '</h2><p class="clue">' + E.text + '</p><p><b>Enveloppes secrètes, micros ouverts.</b> Chacun donne ou garde sans que personne le voie. On saura combien d\'enveloppes manquent, jamais lesquelles.</p><ul class="reveal">' + T.map(t => '<li><b>' + t.label + ' :</b> ' + t.text + '</li>').join('') + '</ul>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Une seule enveloppe gardée fait déjà tomber la grosse récompense, et un loyal gourmand peut l\'avoir fait aussi.</p>' : '') + '<div class="picks"></div>');
    const cast = mine => {
      const votes = G.party.map((q, i) => { if (i === G.me) return mine; if (i === G.traitor) return G.rng.next(100) < 65 ? 1 : 0; return (q.hp < q.max * .4 && G.rng.next(100) < 35) || G.rng.next(100) < 6 ? 1 : 0; });
      const kept = votes.filter(v => v === 1).length, tier = Math.min(2, kept); G.party.forEach((q, i) => { if (votes[i] === 1) q.hp = Math.min(q.max, q.hp + KEEP); });
      if (kept) G.clues.push('À l\'Offrande, ' + kept + ' enveloppe' + (kept > 1 ? 's ont' : ' a') + ' manqué dans le tronc.');
      if (tier === 0) { healAll(15); G.party.forEach((q, i) => { if (i === G.me) return; const d = Bot.pickReward(offersFor(i, 2, 0), q.deck, i === G.traitor, G.rng); if (d) Bag.botTake(q, d); }); pulse = 1.2; SFX.win(); }
      else if (tier === 1) { upgradeBots(); SFX.card(); } else { G.run.dime++; G.run.gauge++; dark = 1; SFX.voice(); }
      p.innerHTML = '<h2>' + E.name + '</h2><p>Enveloppes dans le tronc : <b>' + (4 - kept) + ' sur 4</b>.' + (kept ? ' On ne saura pas ' + (kept > 1 ? 'lesquelles manquent.' : 'laquelle manque.') : '') + '</p><p><b>' + T[tier].label + '.</b> ' + T[tier].result + ' ' + T[tier].text + '</p>' + (mine === 1 ? '<p class="clue">Tu as gardé la tienne : tu récupères ' + KEEP + ' PV.</p>' : '') + '<button class="ghost" id="next">Continuer</button>';
      p.querySelector('#next').onclick = async () => { ov.remove(); renderDime(); if (tier === 0) await pickSouvenir(E.name, 'Le tronc rend plus qu\'il n\'a reçu. Choisis un souvenir de boss : il rejoint ton deck.', 2); else if (tier === 1) await pickUpgrade(E.name, 'Le tronc rend la monnaie. Choisis une de tes cartes à améliorer.'); res(); };
    };
    [['Donner', 'Tu glisses ton enveloppe dans le tronc.'], ['Garder', 'Tu récupères ' + KEEP + ' PV tout de suite. Chaque enveloppe gardée fait baisser la récompense de tous.']].forEach((o, k) => { const b = el('button', 'pick opt', '<b>' + o[0] + '</b><small>' + o[1] + '</small>'); b.onclick = () => cast(k); p.querySelector('.picks').append(b); });
  });
}
function tribunal(last) {
  return depositions().then(depo => new Promise(res => {
    const names = G.party.map(p => DATA.classes[p.cls].name);
    const [ov, p] = overlay('<h2>Le tribunal</h2><p class="clue">« De la mesure dont vous mesurez. » Dans la salle du petit-déjeuner du Carole, chacun trouve une fiche accrochée à sa poignée de porte. Sous « thé ou café », une ligne : « Qui ? »</p><p>Melchisédech parle par la bouche de l\'un d\'entre vous. Écris un nom, ou rien : ici, personne ne voit qui écrit. Il faut 3 voix sur le même nom pour condamner. Si vous trouvez le possédé, il est délivré, et Melchisédech entre dans un autre : sa Dîme est coupée en deux et son Règne repart de zéro. Si vous condamnez un innocent, il le paie, et la Dîme monte de 2.' + ' <b>Il n\'y a qu\'un seul tribunal dans toute la partie : celui-ci.</b> Celui qui sera possédé en sortant d\'ici tiendra Melchisédech au combat final.' + '</p>' + (G.iAmPossessed ? '<p class="poss">C\'est toi que Melchisédech habite. Vote comme un innocent, et fais condamner quelqu\'un d\'autre.</p>' : '') + '<p>Ce que la table a vu : ' + (G.loucheFiole.some(s => s > 0) ? names.map((n, i) => G.loucheFiole[i] ? n + ' a servi ' + G.loucheFiole[i] + ' fiole' + (G.loucheFiole[i] > 1 ? 's' : '') + ' louche' + (G.loucheFiole[i] > 1 ? 's' : '') : null).filter(Boolean).join(' ; ') + '. ' : '') + (G.louche.some(s => s > 0) ? names.map((n, i) => G.louche[i] ? n + ' a joué ' + G.louche[i] + ' carte' + (G.louche[i] > 1 ? 's' : '') + ' louche' + (G.louche[i] > 1 ? 's' : '') : null).filter(Boolean).join(' ; ') + '.' : 'aucune carte louche jouée, seulement des voix sans auteur.') + ' ' + G.clues.join(' ') + '</p>' + depoHtml(depo) + '<div class="picks"></div><button class="ghost" id="skip">M\'abstenir</button>');
    const cast = mine => {
      const votes = [-1, -1, -1, -1];
      for (let i = 0; i < 4; i++) { if (i === G.me) { votes[i] = mine; continue; } let bp = -1, bs = i === G.traitor ? -1 : 2.4; for (let j = 0; j < 4; j++) { if (j === i || (i === G.traitor && j === G.traitor)) continue; const s = G.susp[j] * .5 + G.rng.next(4) * .6 + (i === G.traitor ? depo.reduce((t, f, d) => t + (f && d !== j ? weigh(f, j) : 0), 0) : clueScore(i, j, depo)) * .7; if (s > bs) { bs = s; bp = j; } } votes[i] = bp; }
      const old0 = G.traitor;
      const tally = [0, 0, 0, 0]; votes.forEach(v => { if (v >= 0) tally[v]++; }); const max = Math.max(...tally), who = tally.filter(t => t === max).length === 1 && max * 2 > 4 ? tally.indexOf(max) : -1;
      let out = '<h2>Le verdict</h2><p>Voix reçues : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + ' · abstentions ' + votes.filter(v => v < 0).length + '.</p>';
      out = out.replace('<p>', '<p>La Taupe a compté. Elle n\'a pas pu lire les écritures. '); if (who < 0) out += votes.every(v => v < 0) ? '<p><b>Vous n\'avez jugé personne.</b> C\'est noté en votre faveur. C\'est noté aussi dans l\'autre colonne.</p>' : '<p><b>Pas de majorité.</b> Deux voix ne font pas un jugement. Elles font un soupçon. Le possédé est toujours parmi vous.</p>';
      else if (who === G.traitor) {
        const old = G.traitor, others = [0, 1, 2, 3].filter(i => i !== old); G.traitor = others[G.rng.next(3)]; G.history.push(names[old] + ' était possédé jusqu\'au Carole Hotel, puis délivré.'); G.susp = [0, 0, 0, 0]; G.louche = [0, 0, 0, 0]; G.loucheFiole = [0, 0, 0, 0]; G.clues = []; afterVerdict(true); healAll(B.hotelHealPercent, true); Run.exorcise(G.run);
        const wasMe = old === G.me; G.iAmPossessed = G.traitor === G.me;
        out += '<p><b>Le sort est levé.</b> ' + (wasMe ? 'Tu es démasqué, et délivré. Tu tousses. Quelque chose est sorti. Tu as de nouveau faim, comme les autres : tu joues maintenant pour la table.' : names[old] + ' était bien possédé. Il est délivré. Il tousse. Quelque chose est sorti. La table se repose encore (+30 % PV).') + '</p><p>Ça a roulé sous une porte. Vous n\'avez pas vu laquelle. Le sort est retombé' + (G.iAmPossessed ? '.' : (wasMe ? ' sur un autre.' : '. Pas sur toi. Pas sur celui qui tousse.')) + '</p>' + (G.iAmPossessed ? '<p class="poss"><b>Sur toi, cette fois.</b> Ouvre la bouche. C\'est encore tiède. Tu es le possédé. Tu gagnes si la table tombe. Tu as 3 Voix par combat : personne ne saura qu\'elles viennent de toi. Tu hérites de la moitié de la Dîme (' + G.run.dime + ') et des Sceaux déjà payés.' + (G.run.fez === G.me ? ' Et tu portes le fez. Le chapeau est resté. Ce qu\'il y a dessous a changé. Au combat final, il travaillera pour toi.' : '') + '</p>' : '<p>La Dîme recule d\'un cran.</p>');
        dark = 1.5; shake(true);
      } else { Run.wrongVerdict(G.run); G.party[who].deck.push(mk('opprobre')); G.history.push(names[who] + ' a été condamné à tort au Carole Hotel.'); out += '<p><b>Vous avez chassé un innocent au désert.</b> ' + (who === G.me ? 'C\'était toi. ' : names[who] + ' n\'était pas possédé. ') + (who === G.me ? 'Tu reçois' : 'Il reçoit') + ' l\'Opprobre, une carte injouable qui reste collée en main. ' + (G.iAmPossessed ? 'Tu n\'as rien eu à faire. Ils jugent très bien tout seuls.' : 'Le vrai possédé n\'a rien eu à faire.') + ' La Dîme monte de 2.</p>'; dark = 1; }
      if (who !== old0) afterVerdict(false); p.innerHTML = out + '<button class="ghost" id="next">Reprendre la route</button>'; p.querySelector('#next').onclick = () => { ov.remove(); renderDime(); res(); };
    };
    G.party.forEach((q, i) => { if (i === G.me) return; const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + q.cls + '"></canvas><b>' + names[i] + '</b><small>' + ROLE[q.cls] + '</small>'); b.onclick = () => cast(i); p.querySelector('.picks').append(b); });
    p.querySelector('#skip').onclick = () => cast(-1);
  }));
}
function ending(won) {
  const names = G.party.map(p => DATA.classes[p.cls].name), tname = names[G.traitor], iWin = G.iAmPossessed ? !won : won, fin = !!G.c.boss, r = G.run;
  dark = iWin ? 0 : 1.5; pulse = iWin ? 1.5 : 0; shake(true); if (iWin) SFX.win(); else SFX.lose(); $('#combo').className = '';
  const mine = G.iAmPossessed
    ? (won ? 'Tu tenais Melchisédech, et ils t\'ont délivré malgré toi. Tu tousses. Tu as de nouveau faim, comme les autres. La table gagne la partie.' : fin ? 'Tu tenais Melchisédech. Les trois sont tombés devant le Trône. <b>Tu gagnes la partie.</b>' : 'Tu étais le possédé, et la table est tombée avant d\'atteindre le Trône. <b>Tu gagnes la partie.</b>')
    : (won ? '<b>Vous gagnez la partie.</b> ' + tname + ' tenait Melchisédech : il est délivré. Derrière vous, le Paradis s\'effondre sans faire de bruit.' : fin ? 'Vous avez perdu. ' + tname + ' tenait Melchisédech, et il gagne la partie.' : 'Vous avez perdu avant d\'atteindre le Trône. Le possédé était <b>' + tname + '</b> : il gagne la partie.');
  const [ov, p] = overlay('<h2>' + (won ? 'Melchisédech est tombé.' : fin ? 'Melchisédech n\'est pas tombé.' : 'La table est tombée.') + '</h2><p>' + mine + '</p>' + recapHtml(G.c) + (G.history.length ? '<ul class="reveal">' + G.history.map(x => '<li>' + x + '</li>').join('') + '</ul>' : '') + '<p>La Dîme du possédé : jauge à ' + r.gauge + (r.seals.length ? ', Sceaux payés : ' + r.seals.map(id => Run.buyOf(id).name).join(', ') : ', aucun Sceau payé') + '.</p><p>Tout ce que les Voix ont fait dans le dos de la table :</p><ul class="reveal">' + (G.secrets.length ? G.secrets.map(x => '<li>' + x + '</li>').join('') : '<li>Aucune Voix lancée par un joueur.</li>') + '</ul><p>Les Voix du monstre « Voix sans Bouche » ne sont pas dans cette liste : sur le moment, rien ne les distingue de celles du possédé.</p><button class="ghost" id="again">Rejouer</button>');
  p.querySelector('#again').onclick = () => { ov.remove(); title(); };
}
function startCombat() {
  const st = STAGES[G.stage], c = new Combat((Math.random() * 1e9) | 0); G.c = c; c.dime = G.run ? G.run.gauge : 0; G.cursor = 0; G.sel = -1; G.pickFor = -1; G.voice = null; G.hide = false; G.stats = { dmg: [0, 0, 0, 0], best: 0, bestWho: -1, ga: 0, chain: 0, chainWho: -1 }; G.combo = { who: -1, n: 0, dmg: 0 };
  $('#stageLabel').textContent = st.label; logLine(st.label, 'ga');
  if (st.final) return startFinal(c);
  G.seat = G.me; G.tseat = G.traitor; G.boss = false;
  G.party.forEach((p, i) => c.addHero({ cls: p.cls, hp: p.hp, max: p.max, deck: p.deck, robot: p.robot, possessed: i === G.traitor, voiceDelta: i === G.traitor ? G.run.voiceDelta : 0, relics: p.relics, fioles: p.fioles }));
  Run.prepare(G.run, c, DATA.encounters[st.enc], G.rng); c.ease = st.ease || 0; if (!G.run.fights && !DATA.encounters[st.enc].boss) { c.ease = Math.max(c.ease, 100 - DATA.bag.firstFightHp); c.easeDmg = DATA.bag.firstFightDamage; logLine('Premier combat : les anges sont encore engourdis.', 'ga'); } G.run.fights = (G.run.fights || 0) + 1; if (G.run.wager) { c.wagerHp = B.wagerHp; c.wagerDmg = B.wagerDamage; G.run.wager = false; }
  if (G.iAmPossessed) logLine('Ton objectif secret : ' + G.run.objective.name + '. ' + G.run.objective.text, 'sh');
  c.start(st.enc); build(); roundStart();
}
// Le combat final : le possédé quitte la table et tient Melchisédech. Les trois autres l'affrontent.
async function startFinal(c) {
  G.run.hostRelics = G.party[G.traitor].relics.length; const names = G.party.map(p => DATA.classes[p.cls].name), map = [0, 1, 2, 3].filter(i => i !== G.traitor), bl = Run.loadout(G.run, G.traitor, G.party[G.traitor].cls, DATA.bag.finalShortHp || 100, names);
  bl.fezHero = bl.fezPlayer >= 0 ? map.indexOf(bl.fezPlayer) : -1; G.fezBoss = G.run.fez >= 0 && G.run.fez === G.traitor;
  G.boss = G.iAmPossessed; G.tseat = -1; G.seat = G.boss ? -1 : map.indexOf(G.me);
  map.forEach(i => { const q = G.party[i]; c.addHero({ cls: q.cls, hp: q.hp, max: q.max, deck: q.deck, robot: q.robot, relics: q.relics, fioles: q.fioles }); });
  dark = 1.5;
  await new Promise(res => {
    const hib = !G.boss && G.party[G.me].cls === 'hibou', myFez = !G.boss && bl.fezPlayer === G.me;
    const [ov, p] = overlay('<h2>La Salle du Trône</h2><p class="clue">Au bout de la table, une chaise haute. Dessus, les habits du prêtre, pliés avec soin. L\'un de vous s\'avance sans qu\'on l\'ait appelé, et les passe. Ils lui vont.</p>' + (G.boss
      ? '<p class="poss"><b>C\'est toi.</b> Tu quittes la table : tu tiens Melchisédech, seul contre les trois autres. À chaque tour, tu poses tes cartes <b>avant</b> eux : ils voient ce qui les attend, sauf une carte par tour que tu peux poser face cachée. Tes cartes s\'appliquent après leur tour. Sous la moitié de tes PV, les roues du Trône tournent : 1 énergie de plus par tour et deux cartes nouvelles. Tu gagnes si les trois tombent.</p>'
      : '<p><b>C\'était ' + names[G.traitor] + '.</b> Il quitte la table : c\'est lui qui tient Melchisédech, à trois contre un. Il pose ses cartes avant vous : vous voyez ce qui vous attend, sauf une carte par tour, posée face cachée' + (hib ? ' (toi, le Hibou, tu la lis quand même)' : myFez ? ' (toi, sous le fez, tu la lis quand même)' : '') + '. Sous la moitié de ses PV, il devient plus dangereux. Faites-le tomber pour le délivrer.</p>')
      + '<p>Ce que Melchisédech emporte de toute la partie :</p><ul class="reveal">' + (bl.notes.length ? bl.notes.map(x => '<li>' + x + '</li>').join('') : '<li>Rien. Le possédé a été démasqué trop tard pour régner, et n\'a payé aucun Sceau.</li>') + '</ul>' + (bl.tableNotes.length ? '<p>Ce que la table emporte :</p><ul class="reveal">' + bl.tableNotes.map(x => '<li>' + x + '</li>').join('') + '</ul>' : '') + '<button class="ghost" id="next">' + (G.boss ? 'Passer les habits' : 'Entrer') + '</button>');
    p.querySelector('#next').onclick = () => { ov.remove(); res(); };
  });
  c.startFinal(bl); build(); roundStart();
}
// Raccourci vers le combat final : quatre combats déjà gagnés, souvenirs et améliorations choisis par l'ordinateur.
async function shortcut() {
  const r = G.run;
  G.party.forEach((q, i) => { for (let k = 0; k < 4; k++) Bag.takePack(q, Bot.pickPack(packsFor(i, k === 3 ? 2 : k === 2 ? 1 : 0, 0), q.deck, false, G.rng)); for (let k = 0; k < 2; k++) { const ok = c => !c.up && c.def.kind !== 'Malediction', cd = q.deck.find(c => ok(c) && c.def.rarity !== 'Depart') || q.deck.find(ok); if (cd) cd.up = true; } q.hp = Math.floor(q.max * .85); });
  { const chest = Run.openChest(G.party, G.rng), w = {}; G.party.forEach((q, i) => { w[i] = Bot.pickRelic(G.party, i, chest, false, G.rng); }); Run.resolveChest(G.party, chest, w, G.rng); G.party.forEach(q => { q.fioles.push(Run.fioleRoll(G.rng).id); }); }
  giveForbidden(); r.reign = 4; r.dime = 6; r.gauge = 6; G.stage = STAGES.findIndex(x => x.final); $('#stageLabel').textContent = STAGES[G.stage].label; renderDime();
  await fezVote();
  if (G.iAmPossessed) await dimeShop(null, true, 'Tu as régné quatre combats sans être démasqué.'); else Run.botBuy(r, G.rng);
}
function newParty() { return CLASSES.map(cls => ({ cls, hp: DATA.classes[cls].hp, max: DATA.classes[cls].hp, deck: DATA.classes[cls].starter.map(id => mk(id)), relics: [], fioles: [] })); }
function title() {
  let poss = false;
  const [ov, p] = overlay('<h2>Melchisédech : le combat</h2><p>Quatre animaux montent à l\'assaut du Paradis. Chacun a son deck : tu pioches 5 cartes par tour, tu as 3 énergies, et tu gagnes de nouvelles cartes après chaque combat. Tes trois compagnons sont joués par l\'ordinateur. L\'un des quatre est possédé par Melchisédech. <b>Au bout du chemin, le possédé quitte la table et tient Melchisédech lui-même</b>, à trois contre un.</p><div class="rules"><div><b>Parer.</b> Les anges frappent toute la table à chaque tour, et ton Armure tombe au début de ton tour suivant. Chaque ange a sa règle, écrite sous son nom.</div><div><b>Marques.</b> Chaque héros pose la sienne sur les anges : Entaille (les coups font +1), Brûlure (ronge à chaque tour), Aveu (protège qui frappe), Gage (saisit l\'ennemi quand il dépasse ses PV).</div><div><b>Assaut général.</b> Un ange marqué par les quatre héros perd ' + B.assaultPercent + ' % de ses PV, il est sonné, et chacun pioche 1 carte et gagne 1 énergie. Les quatre cases sous l\'ange disent qui a déjà marqué.</div><div><b>Familier.</b> Le Serpent invoque une créature qui mord à la fin du tour et prend les coups à sa place.</div><div><b>Ton deck.</b> Avant de monter, tu choisis un Bagage : il lance ton style. Après chaque combat, un souvenir de ce style t\'est toujours proposé, et tu peux le mettre à la place d\'une carte de base.</div><div><b>Accords.</b> Certaines cartes servent un allié ou comptent sur lui. L\'ordre dans lequel la table joue fait les combos.</div><div><b>Le possédé.</b> Des voix sans auteur sabotent la table, et des cartes louches traînent dans les récompenses. Un seul tribunal dans la partie, au Carole Hotel du milieu.</div><div><b>Reliques et fioles.</b> Les combats sont durs. Ce sont les événements votés qui paient : reliques gardées toute la partie, fioles à boire ou à tendre à un allié. Le possédé peut gâcher ces récompenses.</div><div><b>La Dîme.</b> Plus le possédé reste caché, plus il s\'enrichit. Il paie en secret pour renforcer les anges, ou des Sceaux pour le combat final.</div></div><p><b>Choisis ton animal :</b></p><div class="picks"></div><label class="toggle"><input type="checkbox" id="poss"> Je veux jouer le possédé (tu gagnes si la table tombe, et tu tiendras Melchisédech à la fin)</label><label class="toggle"><input type="checkbox" id="ovni"> Faire venir la soucoupe à coup sûr (sinon, « L\'Enlèvement » n\'arrive qu\'à peu près une partie sur cinq)</label><label class="toggle"><input type="checkbox" id="skip"> Aller tout de suite au combat final (la route est jouée d\'avance)</label><label class="toggle"><input type="checkbox" id="clues"> Essayer tout de suite les indices : quatre épreuves, la Veillée, les dépositions et le tribunal (comme si deux combats venaient d\'être joués)</label>');
  CLASSES.forEach((cls, i) => { const k = DATA.classes[cls]; const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + cls + '"></canvas><b>' + k.name + '</b><small>' + k.arcana + '</small><small><b>' + k.mechanic + '.</b> ' + k.mechanicText + '</small><small><i>' + k.innateName + ' : ' + k.innateText + '</i></small>');
    b.onclick = async () => { poss = p.querySelector('#poss').checked; const skip = p.querySelector('#skip').checked; const tryClues = p.querySelector('#clues').checked, ovni = p.querySelector('#ovni').checked || Math.random() * 100 < DATA.bag.abductionPercent; ov.remove(); STAGES = buildStages(Math.random, ovni); G.robotCls = null; G.robotLimb = -1; G.me = i; G.seat = i; G.boss = false; const others = [0, 1, 2, 3].filter(x => x !== i); G.traitor = poss ? i : others[Math.floor(Math.random() * 3)]; G.iAmPossessed = poss; G.stage = 0; G.secrets = []; G.history = []; G.clues = []; G.fin = null; G.louche = [0, 0, 0, 0]; G.loucheFiole = [0, 0, 0, 0]; G.fiole = -1; G.susp = [0, 0, 0, 0]; G.rng = new Rng((Math.random() * 1e9) | 0); G.party = newParty(); G.run = Run.fresh(); G.run.first = G.traitor; G.tseat = G.traitor; $('#log').innerHTML = ''; renderDime(); await bagScreen(); if (tryClues) await cluesShortcut(); if (skip) await shortcut(); startCombat(); };
    p.querySelector('.picks').append(b); });
}
addEventListener('DOMContentLoaded', () => {
  initGL(); $('#end').onclick = () => G.boss ? bossDone() : endTurn(); G.run = Run.fresh(); addEventListener('pointerdown', audio, true); addEventListener('keydown', audio, true);
  $('#mute').onclick = e => { muted = !muted; e.target.textContent = muted ? 'Son : non' : 'Son : oui'; }; $('#hintLine').textContent = HINT;
  $('#speed').onclick = e => { G.speed = G.speed === 1 ? 2.5 : 1; e.target.textContent = G.speed === 1 ? 'Vitesse ×1' : 'Vitesse ×2,5'; };
  // décor d'attente derrière l'écran-titre : un combat prêt, pour que la page ne soit jamais vide
  G.me = 0; G.traitor = 3; G.louche = [0, 0, 0, 0]; G.party = newParty(); G.rng = new Rng(7); G.c = new Combat(7); G.party.forEach((q, i) => G.c.addHero({ cls: q.cls, hp: q.hp, deck: q.deck, possessed: i === 3 })); G.c.start('marge'); G.cursor = G.c.log.length; build();
  title();
});
