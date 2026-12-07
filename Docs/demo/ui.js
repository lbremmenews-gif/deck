const $ = s => document.querySelector(s), el = (t, c, h) => { const e = document.createElement(t); if (c) e.className = c; if (h != null) e.innerHTML = h; return e; };
const sleep = ms => new Promise(r => setTimeout(r, ms / G.speed));
const CLASSES = ['crapaud', 'rat', 'hibou', 'serpent'], ORDER = ['hibou', 'crapaud', 'serpent', 'rat'];
const ROLE = { crapaud: 'Carapace · Entaille', rat: 'Babioles · Gage', hibou: 'Veille · Aveu', serpent: 'Mue · Brûlure' };
const STAGES = [{ enc: 'marge', label: 'I · Le Parvis' }, { event: 'balance', label: 'Sur le chemin : La Balance' }, { enc: 'choeur', label: 'II · Le Chœur' }, { hotel: true, label: 'Le Carole Hotel' }, { enc: 'pendu', label: 'III · L\'Ophanim (élite)' }, { event: 'arc', label: 'Sur le chemin : L\'Arc' }, { enc: 'lune', label: 'IV · Gabriel (boss)' }];
const KIND = { Attaque: 'Attaque', Parade: 'Parade', Pouvoir: 'Pouvoir', Malediction: 'Malédiction' };
const RAR = { Depart: 'Geste', Commune: 'Commune', Rare: 'Rare', Legendaire: 'Légendaire', Jeton: 'Jeton' };
const CLSCOL = { crapaud: 0, serpent: 1, hibou: 2, rat: 3, accord: 2, '': 1 };
const ARCHFX = { carapace: 6, entaille: 4, riposte: 4, babioles: 2, enchainement: 2, gage: 2, veille: 9, benediction: 3, aveu: 3, mue: 1, brulure: 1, alambic: 1, accord: 3, louche: 0, base: 0 };
const G = { speed: 1, me: 0, traitor: -1, stage: 0, c: null, cursor: 0, busy: true, sel: -1, pickFor: -1, voice: null, view: null, focus: null, secrets: [], history: [], frame: 0, party: null, rng: null, susp: [0, 0, 0, 0], clues: [], iAmPossessed: false };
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
  else { wings(3, .42, .5, true); halo(cx, H * .1, W * .13); blob(ctx, cx, cy - H * .02, W * .13, H * .34, seed, fr, .08, 50); ctx.fill(); for (let i = 0; i < 7; i++) eye(ctx, cx + (n1(i, seed) - .5) * W * .16, cy - H * .28 + i * H * .085, W * (.018 + .02 * n1(i, 4)), fr, seed + i); ctx.fillStyle = '#f4ecd8'; ctx.beginPath(); ctx.ellipse(cx, cy - H * .31, W * .05, H * .03, 0, 0, 7); ctx.fill(); ctx.fillStyle = ink; ctx.beginPath(); ctx.ellipse(cx, cy - H * .31, W * .012, H * .028, 0, 0, 7); ctx.fill(); }
  if (state && state.stunned) { ctx.strokeStyle = '#4b1f6e'; ctx.lineWidth = 3; ctx.beginPath(); for (let t = 0; t < 14; t += .3) { const r = t * 2.2, a = t + fr; const x = cx + Math.cos(a) * r, y = H * .16 + Math.sin(a) * r * .5; t ? ctx.lineTo(x, y) : ctx.moveTo(x, y); } ctx.stroke(); }
}
function drawHero(cv, cls, fr) {
  const ctx = cv.getContext('2d'), W = cv.width, c = W / 2, ink = '#15120f', si = DATA.classes[cls].suit;
  ctx.clearRect(0, 0, W, W); ctx.fillStyle = SUITCOL[si]; ctx.beginPath(); ctx.arc(c, c, W * .46, 0, 7); ctx.fill(); ctx.strokeStyle = ink; ctx.lineWidth = W * .035; ctx.stroke(); ctx.fillStyle = ink;
  if (cls === 'crapaud') { blob(ctx, c, c + W * .1, W * .33, W * .2, 3, fr, .08); ctx.fill(); blob(ctx, c - W * .15, c - W * .08, W * .1, W * .1, 4, fr, .08); ctx.fill(); blob(ctx, c + W * .15, c - W * .08, W * .1, W * .1, 5, fr, .08); ctx.fill(); eye(ctx, c - W * .15, c - W * .1, W * .06, fr, 1); eye(ctx, c + W * .15, c - W * .1, W * .06, fr, 2); ctx.strokeStyle = '#f4ecd8'; ctx.lineWidth = W * .03; ctx.beginPath(); ctx.moveTo(c - W * .2, c + W * .12); ctx.quadraticCurveTo(c, c + W * .2, c + W * .2, c + W * .12); ctx.stroke(); }
  else if (cls === 'rat') { ctx.beginPath(); ctx.moveTo(c - W * .28, c - W * .08); ctx.lineTo(c + W * .28, c - W * .08); ctx.lineTo(c, c + W * .34); ctx.closePath(); ctx.fill(); blob(ctx, c - W * .22, c - W * .16, W * .13, W * .13, 6, fr, .1); ctx.fill(); blob(ctx, c + W * .22, c - W * .16, W * .13, W * .13, 7, fr, .1); ctx.fill(); eye(ctx, c - W * .1, c + W * .02, W * .05, fr, 3); eye(ctx, c + W * .1, c + W * .02, W * .05, fr, 4); ctx.fillStyle = '#c43a1c'; ctx.beginPath(); ctx.arc(c, c + W * .32, W * .04, 0, 7); ctx.fill(); ctx.fillStyle = '#d19a12'; ctx.beginPath(); ctx.moveTo(c - W * .2, c - W * .3); ctx.lineTo(c, c - W * .44); ctx.lineTo(c + W * .2, c - W * .3); ctx.closePath(); ctx.fill(); ctx.stroke(); }
  else if (cls === 'hibou') { blob(ctx, c, c + W * .04, W * .28, W * .32, 8, fr, .06); ctx.fill(); ctx.beginPath(); ctx.moveTo(c - W * .26, c - W * .16); ctx.lineTo(c - W * .2, c - W * .4); ctx.lineTo(c - W * .06, c - W * .22); ctx.moveTo(c + W * .26, c - W * .16); ctx.lineTo(c + W * .2, c - W * .4); ctx.lineTo(c + W * .06, c - W * .22); ctx.fill(); eye(ctx, c - W * .12, c - W * .04, W * .1, fr, 5); eye(ctx, c + W * .12, c - W * .04, W * .1, fr, 6); ctx.fillStyle = '#d19a12'; ctx.beginPath(); ctx.moveTo(c - W * .04, c + W * .06); ctx.lineTo(c + W * .04, c + W * .06); ctx.lineTo(c, c + W * .16); ctx.fill(); }
  else { ctx.strokeStyle = ink; ctx.lineWidth = W * .13; ctx.lineCap = 'round'; ctx.beginPath(); ctx.moveTo(c - W * .2, c + W * .28); ctx.bezierCurveTo(c + W * .4, c + W * .26, c - W * .44, c - W * .02, c + W * .12, c - W * .2); ctx.stroke(); blob(ctx, c + W * .14, c - W * .22, W * .13, W * .1, 9, fr, .08); ctx.fill(); eye(ctx, c + W * .16, c - W * .24, W * .045, fr, 7); ctx.strokeStyle = '#c43a1c'; ctx.lineWidth = W * .025; ctx.beginPath(); ctx.moveTo(c + W * .26, c - W * .2); ctx.lineTo(c + W * .38, c - W * .16 + (n1(fr, 1) - .5) * 4); ctx.stroke(); }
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

// ---------- rendu ----------
function build() {
  const c = G.c, foes = $('#foes'), heroes = $('#heroes'); foes.innerHTML = ''; heroes.innerHTML = '';
  for (const f of c.foes) {
    const d = el('div', 'foe' + (f.def.unstoppable ? ' boss' : '')); d.dataset.id = f.id;
    d.innerHTML = '<div class="intent"></div><div class="frame"><canvas width="240" height="197" data-foe="' + f.def.id + '" data-seed="' + (f.id * 3.7) + '"></canvas><div class="name">' + f.name + '</div></div><div class="bar"><i></i><b></b></div><div class="wheel">' + [0, 1, 2, 3].map(i => '<div class="q s' + i + '" title="' + SUIT_NAME[i] + ' : seuil ' + B.arcaneThreshold[i] + '">' + SVG[i] + '<span>0</span></div>').join('') + '</div><div class="tags"></div>';
    d.onclick = () => clickUnit(f.id); foes.append(d);
  }
  for (const h of c.heroes) {
    const d = el('div', 'hero' + (h.id === G.me ? ' me' : '')); d.dataset.id = h.id;
    d.innerHTML = '<div class="port"><canvas width="92" height="92" data-hero="' + h.cls.id + '"></canvas><div class="who"><b>' + h.name + (h.id === G.me ? ' (toi)' : '') + '</b><small>' + ROLE[h.cls.id] + '</small><small class="piles"></small></div></div><div class="bar"><i></i><b></b></div><div class="st"></div>';
    d.onclick = () => clickUnit(h.id); heroes.append(d);
  }
  $('#stageLabel').textContent = STAGES[G.stage].label;
  G.view = c.snap(); render();
}
function myCard() { return G.sel >= 0 ? G.c.heroes[G.me].hand[G.sel] : null; }
function targeting() { if (G.busy) return null; if (G.voice) return VOICES[G.voice].foe ? 'Enemy' : 'Hero'; const c = myCard(); return c ? c.def.aim : null; }
function render() {
  const v = G.view, c = G.c; if (!v) return; const tg = targeting(), team = c.teamSuits();
  v.f.forEach((s, i) => {
    const f = c.foes[i], d = document.querySelector('[data-id="' + s.id + '"]'); if (!d) return;
    d.classList.toggle('dead', s.hp <= 0); d.querySelector('.bar i').style.width = 100 * s.hp / f.maxHp + '%'; d.querySelector('.bar b').textContent = s.hp + ' / ' + f.maxHp + (s.armor ? '  +' + s.armor + ' armure' : '');
    const it = d.querySelector('.intent'), info = s.intent, sees = !info || !info.hidden || c.heroes[G.me].cls.id === 'hibou'; d.querySelector('canvas')._st = s;
    it.textContent = info ? (sees ? (info.hidden ? '👁 ' : '') + info.text : '? ? ?') : ''; it.className = 'intent' + (info && info.dmg && sees ? ' dmg' : '') + (s.stunned ? ' stun' : '') + (info && sees && info.target === G.me ? ' onme' : '');
    d.querySelectorAll('.q').forEach((q, k) => { const old = +q.dataset.v || 0; q.dataset.v = s.marks[k]; q.lastChild.textContent = s.marks[k] + '/' + B.arcaneThreshold[k]; q.classList.toggle('on', s.marks[k] >= B.arcaneThreshold[k]); q.classList.toggle('some', s.marks[k] > 0); q.classList.toggle('off', !team.includes(k)); if (s.marks[k] > old) { q.classList.remove('pulse'); void q.offsetWidth; q.classList.add('pulse'); } });
    d.querySelector('.wheel').classList.toggle('aligned', team.filter(k => s.marks[k] >= B.arcaneThreshold[k]).length >= team.length - 1 && s.hp > 0);
    d.querySelector('.tags').textContent = [s.stunned ? 'sonné' : '', s.weak ? 'affaibli ' + s.weak : '', s.force ? 'force +' + s.force : '', s.sap ? 'sapé −' + s.sap : '', s.exposed ? 'tenu : dégâts ×2' : '', s.relay ? 'relais prêt' : ''].filter(Boolean).join(' · ');
    d.classList.toggle('targetable', tg === 'Enemy' && s.hp > 0);
  });
  v.h.forEach((s, i) => {
    const h = c.heroes[i], d = document.querySelector('[data-id="' + s.id + '"]'); if (!d) return;
    d.classList.toggle('down', s.hp <= 0); d.classList.toggle('ended', s.ended && s.hp > 0); d.querySelector('.bar i').style.width = 100 * s.hp / h.maxHp + '%'; d.querySelector('.bar b').textContent = s.hp + ' / ' + h.maxHp;
    d.querySelector('.piles').textContent = '⚡' + s.energy + ' · main ' + s.hand.length + ' · pioche ' + s.draw + ' · mue ' + s.ex;
    d.querySelector('.st').textContent = [s.armor ? 'armure ' + s.armor : '', s.force ? 'force +' + s.force : '', s.thorns ? 'piquants ' + s.thorns : '', s.taunt ? 'provoque' : '', s.burnOnHit ? 'décoction' : '', s.powers.length ? s.powers.length + ' pouvoir' + (s.powers.length > 1 ? 's' : '') : ''].filter(Boolean).join(' · ');
    d.classList.toggle('targetable', (tg === 'Hero' || tg === 'Ally' || (tg === 'Other' && s.id !== G.me)) && (s.hp > 0 || (myCard() && myCard().def.fx.some(e => e.op === 'Revive'))));
  });
  renderHand();
}
function cardHtml(d, cost, text, up) {
  const col = SUITCOL[CLSCOL[d.cls] ?? 1], kw = [d.retain ? 'Veille' : '', d.exhaust && d.kind !== 'Malediction' ? 'Mue' : '', d.sly ? 'Ruse' : '', d.accord ? 'Accord' : ''].filter(Boolean);
  return '<div class="cost" style="background:' + col + '">' + (d.unplayable ? '✕' : d.costX ? 'X' : cost) + '</div><h3>' + d.name.replace(/^.* · /, '') + (up ? '+' : '') + '</h3><div class="kind">' + KIND[d.kind] + (d.rarity === 'Legendaire' ? ' · légendaire' : '') + '</div><p>' + text + '</p>' + (kw.length ? '<div class="gr">' + kw.map(k => '<span class="chip">' + k + '</span>').join('') + '</div>' : '');
}
function renderHand() {
  const me = G.c.heroes[G.me], v = G.view.h[G.me], hand = $('#hand'); hand.innerHTML = '';
  const live = !G.busy; hand.classList.toggle('many', v.hand.length > 6);
  v.hand.forEach((hc, i) => {
    const d0 = hc.c.def, ok = live && me.hp > 0 && !me.ended && !d0.unplayable && hc.cost <= v.energy, pickable = live && G.pickFor >= 0 && i !== G.pickFor;
    const d = el('div', 'card k' + d0.kind + (ok ? ' ready' : '') + (!ok && !pickable ? ' cool' : '') + (G.sel === i || G.pickFor === i ? ' sel' : '') + (d0.kind === 'Malediction' ? ' cursed' : '') + (pickable ? ' graftable' : '') + (d0.rarity === 'Legendaire' ? ' leg' : ''));
    d.tabIndex = 0; d.dataset.slot = i; d.innerHTML = cardHtml(d0, hc.cost, hc.text, hc.c.up) + (hc.c.kept > 0 && d0.retain ? '<div class="kept">gardée ' + hc.c.kept + ' tour' + (hc.c.kept > 1 ? 's' : '') + '</div>' : '');
    const go = () => clickCard(i); d.onclick = go; d.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); go(); } };
    hand.append(d);
  });
  $('#end').disabled = G.busy; $('#end').textContent = G.busy ? '…' : 'Fin du tour';
  $('#energy').innerHTML = '<b>' + v.energy + '</b><span>énergie</span>';
  $('#piles').textContent = 'Pioche ' + v.draw + ' · Défausse ' + v.disc + ' · Mue ' + v.ex;
  const vb = $('#voices'); vb.style.display = G.iAmPossessed ? '' : 'none';
  if (G.iAmPossessed) { vb.innerHTML = '<b>Tes Voix (' + v.voices + ')</b>'; for (const k in VOICES) { const b = el('button', 'vbtn' + (G.voice === k ? ' on' : ''), VOICES[k].name); b.title = VOICES[k].text; b.disabled = G.busy || v.voices <= 0; b.onclick = () => { G.voice = G.voice === k ? null : k; G.sel = -1; G.pickFor = -1; hint(); render(); }; vb.append(b); } }
}
function hint(t) { $('#hintLine').textContent = t || (G.voice ? 'Voix « ' + VOICES[G.voice].name + ' » : clique ' + (VOICES[G.voice].foe ? 'un ange.' : 'un héros.') + ' Personne ne saura que c\'est toi.' : G.pickFor >= 0 ? 'Clique la carte de ta main à sacrifier.' : G.sel >= 0 ? 'Clique la cible.' : HINT); }
function logLine(txt, cls) { const l = $('#log'), p = el('p', cls); p.textContent = txt; l.append(p); l.scrollTop = l.scrollHeight; }

// ---------- lecture animée des événements ----------
const CLSFX = { crapaud: 4, rat: 2, hibou: 3, serpent: 1 };
async function flush() {
  const c = G.c; G.busy = true;
  while (G.cursor < c.log.length) {
    const e = c.log[G.cursor++]; G.view = e.snap; if (e.secret) G.secrets.push(STAGES[G.stage].label + ', tour ' + e.snap.round + ' : ' + e.secret + ' → ' + e.text);
    const actor = e.actor >= 0 ? c.find(e.actor) : null, tgt = e.target >= 0 ? c.find(e.target) : null, [x, y] = e.target >= 0 ? center(e.target) : [innerWidth / 2, innerHeight * .4]; let wait = 0;
    switch (e.k) {
      case 'RoundStarted': logLine('Tour ' + e.amount, 'r'); wait = 250; break;
      case 'CardPlayed': { const d = DATA.cards[e.card]; logLine(e.text, d.louche ? 'sh' : d.accord ? 'ac' : ''); flashCls(e.actor, 'active'); if (e.actor !== G.me || d.accord || d.rarity === 'Legendaire') banner(e.actor, d.name.replace(/^.* · /, ''), d.accord ? 're' : ''); if (d.rarity === 'Legendaire') { pulse = .8; spawn(7, x, y, .55); } if (d.accord && tgt && tgt.hero && tgt !== actor) link(e.actor, e.target); wait = e.actor === G.me ? 120 : 330; break; }
      case 'Damaged': { const hero = tgt.hero; if (e.amount > 0) floatTxt(e.target, '-' + e.amount, e.amount >= 30 ? 'big' : ''); if (e.credit) floatTxt(e.target, e.credit, 'credit'); flashCls(e.target, 'hit');
        const ty = e.vfx === 'burn_tick' || e.vfx === 'epidemie' || e.vfx === 'combustion' ? 1 : e.vfx === 'verrues' ? 4 : actor && actor.hero ? (ARCHFX[(DATA.cards[e.vfx] || {}).arch] ?? CLSFX[actor.cls.id]) : 0; spawn(ty === 9 ? 3 : ty, x, y, hero ? 1.1 : e.amount >= 30 ? 1.6 : e.amount >= 12 ? 1.2 : .8); if (ty !== 0 && e.amount >= 14) spawn(0, x, y, 1.2);
        if (hero) { shake(e.amount >= 18); logLine(e.text); } else if (e.amount >= 25) shake(false); if (e.vfx === 'burn_tick' || e.vfx === 'verrues' || e.vfx === 'grand_arcane_echo') logLine(e.text); wait = hero ? 360 : e.vfx === 'babiole' ? 110 : 190; break; }
      case 'MarkApplied': spawn([4, 1, 3, 2][e.suit], x, y, .7); wait = 120; break;
      case 'ArmorGained': spawn(6, x, y, tgt.hero ? 1 : 1.3); floatTxt(e.target, '+' + e.amount, 'arm'); if (!tgt.hero) logLine(e.text); wait = 90; break;
      case 'Healed': spawn(3, x, y); floatTxt(e.target, '+' + e.amount, 'heal'); if (!tgt.hero) logLine(e.text, 'sh'); wait = 150; break;
      case 'Stunned': spawn(8, x, y, 1.4); banner(e.target, 'Sonné'); logLine(e.text); wait = 420; break;
      case 'Weakened': if (e.vfx === 'langue') { spawn(4, x, y, 1.5); banner(e.target, 'Tenu : dégâts ×2', 're'); logLine(e.text, 'ac'); wait = 420; } else { spawn(8, x, y, .8); wait = 150; } break;
      case 'Taunting': spawn(6, x, y, 1.25); logLine(e.text, 'ac'); wait = 250; break;
      case 'Buffed': if (e.vfx === 'relais' || e.vfx === 'ruse' || e.vfx === 'decoction' || e.vfx === 'veillee' || e.vfx === 'tapage') { banner(e.target >= 0 ? e.target : -1, e.vfx === 'relais' ? 'Relais !' : e.vfx === 'ruse' ? 'Ruse !' : e.vfx === 'decoction' ? 'Décoction' : e.vfx === 'veillee' ? 'Veillée' : 'Tapage', e.vfx === 'tapage' ? 'sh' : 're'); logLine(e.text, e.vfx === 'tapage' ? 'sh' : 'ac'); wait = 380; } else if (e.vfx === 'pouvoir') { spawn(9, x, y, 1.4); logLine(e.text, 'gt'); wait = 300; } else { spawn(9, x, y); if (e.amount) floatTxt(e.target, '+' + e.amount + (e.vfx === 'energie' ? ' ⚡' : e.vfx === 'force' ? ' force' : ''), 'arm'); wait = 180; } break;
      case 'GrandArcane': logLine(e.text, 'ga'); $('#stamp').className = ''; void $('#stamp').offsetWidth; $('#stamp').className = 'on'; spawn(7, x, y, 1); pulse = 1.6; shake(true); await sleep(900); for (let k = 0; k < 4; k++) spawn(k === 0 ? 4 : k, x + (Math.random() - .5) * 120, y + (Math.random() - .5) * 90, 1.6); wait = 700; break;
      case 'Seized': spawn(2, x, y, 2.2); banner(e.target, 'Saisi !', 're'); logLine(e.text, 'ga'); pulse = .8; wait = 700; break;
      case 'Voice': case 'Purged': dark = 1; spawn(5, x, y, 1.7); banner(e.target, e.k === 'Purged' ? 'Tout s\'efface' : 'Une voix…', 'sh'); logLine(e.text, 'sh'); wait = 900; break;
      case 'Cursed': spawn(5, x, y, 1); logLine(e.text, 'sh'); wait = 350; break;
      case 'MarksConsumed': spawn(0, x, y, 1.6); banner(e.target, 'Présages dévorés', 'sh'); logLine(e.text, 'sh'); wait = 500; break;
      case 'CardAdded': if (e.vfx === 'passe') { link(e.actor, e.target); banner(e.target, 'Le Grelot !', 're'); logLine(e.text, 'ac'); wait = 450; } break;
      case 'Exhausted': if (e.actor >= 0) { const [hx, hy] = center(e.actor); spawn(1, hx, hy, .5); } wait = 40; break;
      case 'FoeDied': spawn(0, x, y, 2.2); spawn(0, x + 30, y - 20, 1.5); logLine(e.text); wait = 420; break;
      case 'Downed': logLine(e.text, 'sh'); shake(true); wait = 500; break;
      case 'Revived': spawn(3, x, y, 2); banner(e.target, 'Relevé !', 're'); logLine(e.text, 'ac'); wait = 450; break;
      case 'MonsterTurn': logLine('Les anges agissent.', 'r'); wait = 350; break;
    }
    render(); if (wait) await sleep(wait);
  }
  G.view = c.snap(); G.busy = c.over; render();
}
function link(a, b) { const [x1, y1] = center(a), [x2, y2] = center(b), l = el('div', 'link'), len = Math.hypot(x2 - x1, y2 - y1); l.style.cssText = 'left:' + x1 + 'px;top:' + y1 + 'px;width:' + len + 'px;transform:rotate(' + Math.atan2(y2 - y1, x2 - x1) + 'rad)'; document.body.append(l); setTimeout(() => l.remove(), 900); }

// ---------- déroulé du combat ----------
function order() { return G.c.heroes.slice().sort((a, b) => ORDER.indexOf(a.cls.id) - ORDER.indexOf(b.cls.id)); }
async function botTurn(h) {
  const c = G.c, tr = h.id === G.traitor, r = c.round; if (tr) { Bot.voice(c, h); await flush(); }
  let n = 0; while (!c.over && c.round === r && !h.ended && h.hp > 0 && n++ < 40) { const b = Bot.best(c, h, tr, G.focus); if (!b) break; c.play(h.id, b[0], b[1]); await flush(); }
  if (!c.over && c.round === r) c.endTurn(h.id);
}
async function botsPlay(before) {
  const c = G.c, mine = ORDER.indexOf(c.heroes[G.me].cls.id), r = c.round;
  for (const h of order()) { const k = ORDER.indexOf(h.cls.id); if (h.id === G.me || (before ? k > mine : k < mine) || h.hp <= 0 || h.ended || c.over || c.round !== r) continue; await botTurn(h); await flush(); }
}
async function roundStart() {
  const c = G.c; G.focus = null; G.sel = -1; G.pickFor = -1; G.voice = null; await flush(); if (c.over) return finish();
  await botsPlay(true); if (c.over) return finish();
  if (c.heroes[G.me].hp <= 0) return endTurn(true);
  G.busy = false; hint(); render();
}
async function endTurn(force) {
  if (G.busy && force !== true) return; const c = G.c, r = c.round; G.busy = true; G.sel = -1; G.pickFor = -1; G.voice = null; render();
  await botsPlay(false); if (!c.over && c.round === r) c.endTurn(G.me); await flush(); if (c.over) return finish(); roundStart();
}
function needsPick(c) { return c.def.fx.some(e => e.op === 'DiscardPick' || e.op === 'ExhaustPick'); }
function clickCard(i) {
  if (G.busy) return; const c = G.c, me = c.heroes[G.me], card = me.hand[i]; if (!card || me.ended) return;
  if (G.pickFor >= 0) { if (i === G.pickFor) { G.pickFor = -1; hint(); render(); return; } const p = G.pickFor; G.pickFor = -1; return act(p, -1, i); }
  G.voice = null; if (card.def.unplayable || c.costOf(me, card) > me.energy) return;
  const t = card.def.aim;
  if (t !== 'None') { G.sel = G.sel === i ? -1 : i; const fs = c.aliveF(); if (G.sel >= 0 && t === 'Enemy' && fs.length === 1) return act(i, fs[0].id); hint(); render(); return; }
  if (needsPick(card) && me.hand.length > 1) { G.pickFor = i; G.sel = -1; hint(); render(); return; }
  act(i, -1);
}
function clickUnit(id) {
  if (G.busy) return; const c = G.c, u = c.find(id);
  if (G.voice) { const k = G.voice; G.voice = null; if (c.useVoice(G.me, k, id)) { G.susp[G.me] += .5; flush().then(() => { hint(); if (c.over) finish(); }); } else { hint(); render(); } return; }
  if (G.sel < 0) return; const t = myCard().def.aim; if ((t === 'Enemy') === !!u.hero) return; act(G.sel, id);
}
async function act(i, tid, pick = -1) { const c = G.c; G.sel = -1; const t = tid >= 0 ? c.find(tid) : null; if (t && !t.hero) G.focus = t; if (!c.play(G.me, i, tid, pick)) { hint(); render(); return; } await flush(); hint(); if (c.over) finish(); }
const HINT = 'Clique une carte, puis sa cible. Un ennemi qui porte les quatre Présages à leur seuil déclenche le Grand Arcane.';

// ---------- entre les combats ----------
function overlay(html) { const ov = el('div', 'overlay'), p = el('div', 'panel', html); ov.append(p); document.body.append(ov); return [ov, p]; }
function cardPick(d, up) { const b = el('button', 'pick cardpick ' + d.rarity + (d.louche ? ' louche' : ''), '<div class="card k' + d.kind + '">' + cardHtml(d, d.cost - (up && d.upCost ? 1 : 0), G.c.describe({ def: d, up: !!up, bonus: 0, kept: 0 }), up) + '</div><span class="rar">' + RAR[d.rarity] + (d.accord ? ' · carte d\'Accord' : '') + '</span>'); return b; }
async function finish() {
  const c = G.c; if (G.fin === c) return; G.fin = c; G.busy = true; render(); await sleep(500);
  for (const id of c.louche) { G.susp[id] += 2; G.louche[id]++; }
  c.heroes.forEach((h, i) => { G.party[i].hp = Math.min(h.maxHp, Math.max(1, h.hp) + Math.floor(h.maxHp * B.healAfterFightPercent / 100)); if (i !== G.me && i === G.traitor && h.voices < B.voiceCharges) G.susp[i] += .5; });
  if (!c.won) return ending(false);
  if (G.stage >= STAGES.length - 1) return ending(true);
  G.party.forEach((p, i) => { if (i === G.me) return; const d = Bot.pickReward(rollOffers(p.cls, G.rng), p.deck, i === G.traitor, G.rng); if (d) p.deck.push(mk(d.id)); });
  await souvenir(c);
  G.stage++; while (!STAGES[G.stage].enc) { $('#stageLabel').textContent = STAGES[G.stage].label; if (STAGES[G.stage].hotel) await hotel(); else await eventVote(STAGES[G.stage].event); G.stage++; }
  startCombat();
}
function souvenir(c) {
  return new Promise(res => {
    const offers = rollOffers(G.party[G.me].cls, G.rng);
    const [ov, p] = overlay('<h2>Victoire</h2><p>Combat gagné en ' + c.round + ' tours' + (c.ga ? ', ' + c.ga + ' Grand' + (c.ga > 1 ? 's' : '') + ' Arcane' + (c.ga > 1 ? 's' : '') : '') + '. Choisis un souvenir : il rejoint ton deck pour le reste de la partie. Tes compagnons choisissent le leur de leur côté.</p><div class="picks"></div><button class="ghost" id="skip">Ne rien prendre</button>');
    for (const d of offers) { const b = cardPick(d); b.onclick = () => { G.party[G.me].deck.push(mk(d.id)); ov.remove(); res(); }; p.querySelector('.picks').append(b); }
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
async function hotel() {
  healAll(B.hotelHealPercent, true); upgradeBots();
  await pickUpgrade('Le Carole Hotel', 'Un hôtel délabré, tenu par une taupe qui ne pose pas de questions. Tout le monde se repose (+30 % PV). Choisis une de tes cartes à améliorer.');
  await tribunal();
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
function tribunal() {
  return new Promise(res => {
    const names = G.party.map(p => DATA.classes[p.cls].name);
    const [ov, p] = overlay('<h2>Le tribunal</h2><p class="clue">« De la mesure dont vous mesurez. » Dans la salle du petit-déjeuner du Carole, chacun trouve une fiche accrochée à sa poignée de porte. Sous « thé ou café », une ligne : « Qui ? »</p><p>Melchisédech parle par la bouche de l\'un d\'entre vous. Écris un nom, ou rien : ici, personne ne voit qui écrit. Il faut 3 voix sur le même nom pour condamner. Si vous trouvez le possédé, il est délivré, et Melchisédech entre dans un autre. Si vous condamnez un innocent, il le paie.</p>' + (G.iAmPossessed ? '<p class="poss">C\'est toi que Melchisédech habite. Vote comme un innocent, et fais condamner quelqu\'un d\'autre.</p>' : '') + '<p>Ce que la table a vu : ' + (G.louche.some(s => s > 0) ? names.map((n, i) => G.louche[i] ? n + ' a joué ' + G.louche[i] + ' carte' + (G.louche[i] > 1 ? 's' : '') + ' louche' + (G.louche[i] > 1 ? 's' : '') : null).filter(Boolean).join(' ; ') + '.' : 'aucune carte louche jouée, seulement des voix sans auteur.') + ' ' + G.clues.join(' ') + '</p><div class="picks"></div><button class="ghost" id="skip">M\'abstenir</button>');
    const cast = mine => {
      const votes = [-1, -1, -1, -1];
      for (let i = 0; i < 4; i++) { if (i === G.me) { votes[i] = mine; continue; } let bp = -1, bs = i === G.traitor ? -1 : 2.4; for (let j = 0; j < 4; j++) { if (j === i || (i === G.traitor && j === G.traitor)) continue; const s = G.susp[j] + G.rng.next(4) * .8 + (j === G.traitor ? 1 : 0); if (s > bs) { bs = s; bp = j; } } votes[i] = bp; }
      const tally = [0, 0, 0, 0]; votes.forEach(v => { if (v >= 0) tally[v]++; }); const max = Math.max(...tally), who = tally.filter(t => t === max).length === 1 && max * 2 > 4 ? tally.indexOf(max) : -1;
      let out = '<h2>Le verdict</h2><p>Voix reçues : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + ' · abstentions ' + votes.filter(v => v < 0).length + '.</p>';
      out = out.replace('<p>', '<p>La Taupe a compté. Elle n\'a pas pu lire les écritures. '); if (who < 0) out += votes.every(v => v < 0) ? '<p><b>Vous n\'avez jugé personne.</b> C\'est noté en votre faveur. C\'est noté aussi dans l\'autre colonne.</p>' : '<p><b>Pas de majorité.</b> Deux voix ne font pas un jugement. Elles font un soupçon. Le possédé est toujours parmi vous.</p>';
      else if (who === G.traitor) {
        const old = G.traitor, others = [0, 1, 2, 3].filter(i => i !== old); G.traitor = others[G.rng.next(3)]; G.history.push(names[old] + ' était possédé jusqu\'au Carole Hotel, puis délivré.'); G.susp = [0, 0, 0, 0]; G.louche = [0, 0, 0, 0]; G.clues = []; healAll(B.hotelHealPercent, true);
        const wasMe = old === G.me; G.iAmPossessed = G.traitor === G.me;
        out += '<p><b>Le sort est levé.</b> ' + (wasMe ? 'Tu es démasqué, et délivré. Tu tousses. Quelque chose est sorti. Tu as de nouveau faim, comme les autres : tu joues maintenant pour la table.' : names[old] + ' était bien possédé. Il est délivré. Il tousse. Quelque chose est sorti. La table se repose encore (+30 % PV).') + '</p><p>Ça a roulé sous une porte. Vous n\'avez pas vu laquelle. Le sort est retombé' + (G.iAmPossessed ? '.' : (wasMe ? ' sur un autre.' : '. Pas sur toi. Pas sur celui qui tousse.')) + '</p>' + (G.iAmPossessed ? '<p class="poss"><b>Sur toi, cette fois.</b> Ouvre la bouche. C\'est encore tiède. Tu es le possédé. Tu gagnes si la table tombe. Tu as 3 Voix par combat : personne ne saura qu\'elles viennent de toi.</p>' : '');
        dark = 1.5; shake(true);
      } else { G.party[who].deck.push(mk('opprobre')); G.history.push(names[who] + ' a été condamné à tort au Carole Hotel.'); out += '<p><b>Vous avez chassé un innocent au désert.</b> ' + (who === G.me ? 'C\'était toi. ' : names[who] + ' n\'était pas possédé. ') + (who === G.me ? 'Tu reçois' : 'Il reçoit') + ' l\'Opprobre, une carte injouable qui reste collée en main. ' + (G.iAmPossessed ? 'Tu n\'as rien eu à faire. Ils jugent très bien tout seuls.' : 'Le vrai possédé n\'a rien eu à faire.') + '</p>'; dark = 1; }
      p.innerHTML = out + '<button class="ghost" id="next">Reprendre la route</button>'; p.querySelector('#next').onclick = () => { ov.remove(); res(); };
    };
    G.party.forEach((q, i) => { if (i === G.me) return; const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + q.cls + '"></canvas><b>' + names[i] + '</b><small>' + ROLE[q.cls] + '</small>'); b.onclick = () => cast(i); p.querySelector('.picks').append(b); });
    p.querySelector('#skip').onclick = () => cast(-1);
  });
}
function ending(won) {
  const names = G.party.map(p => DATA.classes[p.cls].name), tname = names[G.traitor], iWin = G.iAmPossessed ? !won : won;
  dark = iWin ? 0 : 1.5; pulse = iWin ? 1.5 : 0; shake(true);
  const [ov, p] = overlay('<h2>' + (won ? 'Gabriel est tombé.' : 'La table est tombée.') + '</h2><p>' + (G.iAmPossessed ? (won ? 'Tu étais le possédé, et ils ont gagné malgré toi.' : 'Tu étais le possédé. Melchisédech te remercie.') : (won ? 'Vous avez gagné. ' : 'Vous avez perdu. ') + 'À la fin, le possédé était <b>' + tname + '</b>.') + '</p>' + (G.history.length ? '<ul class="reveal">' + G.history.map(s => '<li>' + s + '</li>').join('') + '</ul>' : '') + '<p>Tout ce que les Voix ont fait dans le dos de la table :</p><ul class="reveal">' + (G.secrets.length ? G.secrets.map(s => '<li>' + s + '</li>').join('') : '<li>Aucune Voix lancée par un joueur.</li>') + '</ul><p>Les Voix du monstre « Voix sans Bouche » ne sont pas dans cette liste : sur le moment, rien ne les distingue de celles du possédé.</p><button class="ghost" id="again">Rejouer</button>');
  p.querySelector('#again').onclick = () => { ov.remove(); title(); };
}
function startCombat() {
  const c = new Combat((Math.random() * 1e9) | 0); G.c = c; G.cursor = 0; G.sel = -1; G.pickFor = -1; G.voice = null;
  logLine(STAGES[G.stage].label, 'ga'); G.party.forEach((p, i) => c.addHero({ cls: p.cls, hp: p.hp, max: p.max, deck: p.deck, possessed: i === G.traitor })); c.start(STAGES[G.stage].enc); build(); roundStart();
}
function newParty() { return CLASSES.map(cls => ({ cls, hp: DATA.classes[cls].hp, max: DATA.classes[cls].hp, deck: DATA.classes[cls].starter.map(id => mk(id)) })); }
function title() {
  let poss = false;
  const [ov, p] = overlay('<h2>Melchisédech : le combat</h2><p>Quatre animaux montent à l\'assaut du Paradis. Chacun a son deck : tu pioches 5 cartes par tour, tu as 3 énergies, et tu gagnes de nouvelles cartes après chaque combat. Tes trois compagnons sont joués par l\'ordinateur. L\'un des quatre est possédé par Melchisédech.</p><div class="rules"><div><b>Présages.</b> Chaque classe pose le sien : Entaille (les coups font +1), Brûlure (ronge à chaque tour), Aveu (protège qui frappe), Gage (saisit l\'ennemi quand il dépasse ses PV).</div><div><b>Grand Arcane.</b> Les quatre Présages à leur seuil sur le même ange : tout éclate.</div><div><b>Accords.</b> Certaines cartes servent un allié ou comptent sur lui. L\'ordre dans lequel la table joue fait les combos.</div><div><b>Le possédé.</b> Des voix sans auteur sabotent la table, et des cartes louches traînent dans les récompenses. Au Carole Hotel, tribunal.</div></div><p><b>Choisis ton animal :</b></p><div class="picks"></div><label class="toggle"><input type="checkbox" id="poss"> Je veux jouer le possédé (tu gagnes si la table tombe)</label>');
  CLASSES.forEach((cls, i) => { const k = DATA.classes[cls]; const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + cls + '"></canvas><b>' + k.name + '</b><small>' + k.arcana + '</small><small><b>' + k.mechanic + '.</b> ' + k.mechanicText + '</small><small><i>' + k.innateName + ' : ' + k.innateText + '</i></small>');
    b.onclick = () => { poss = p.querySelector('#poss').checked; ov.remove(); G.me = i; const others = [0, 1, 2, 3].filter(x => x !== i); G.traitor = poss ? i : others[Math.floor(Math.random() * 3)]; G.iAmPossessed = poss; G.stage = 0; G.secrets = []; G.history = []; G.clues = []; G.fin = null; G.louche = [0, 0, 0, 0]; G.susp = [0, 0, 0, 0]; G.rng = new Rng((Math.random() * 1e9) | 0); G.party = newParty(); $('#log').innerHTML = ''; startCombat(); };
    p.querySelector('.picks').append(b); });
}
addEventListener('DOMContentLoaded', () => {
  initGL(); $('#end').onclick = () => endTurn(); $('#hintLine').textContent = HINT;
  $('#speed').onclick = e => { G.speed = G.speed === 1 ? 2.5 : 1; e.target.textContent = G.speed === 1 ? 'Vitesse ×1' : 'Vitesse ×2,5'; };
  // décor d'attente derrière l'écran-titre : un combat prêt, pour que la page ne soit jamais vide
  G.me = 0; G.traitor = 3; G.louche = [0, 0, 0, 0]; G.party = newParty(); G.rng = new Rng(7); G.c = new Combat(7); G.party.forEach((q, i) => G.c.addHero({ cls: q.cls, hp: q.hp, deck: q.deck, possessed: i === 3 })); G.c.start('marge'); G.cursor = G.c.log.length; build();
  title();
});
