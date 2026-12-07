const $ = s => document.querySelector(s), el = (t, c, h) => { const e = document.createElement(t); if (c) e.className = c; if (h != null) e.innerHTML = h; return e; };
const sleep = ms => new Promise(r => setTimeout(r, ms / G.speed));
const CLASSES = ['crapaud', 'rat', 'hibou', 'serpent'];
const ROMAN = { crapaud: 'VII', rat: '0', hibou: 'V', serpent: 'I' };
const ROLE = { crapaud: 'Guerrier · Épée', rat: 'Bouffon · Denier', hibou: 'Prêtre · Coupe', serpent: 'Mage · Bâton' };
const PITCH = { crapaud: 'Encaisse, provoque, entaille.', rat: 'Endette, copie, encaisse le magot.', hibou: 'Soigne, purifie, fait avouer.', serpent: 'Brûle, hypnotise, précipite.' };
const STAGES = [{ enc: 'marge', label: 'I · Le Parvis' }, { enc: 'pendu', label: 'II · L\'Ophanim (élite)' }, { enc: 'lune', label: 'III · Gabriel (boss)' }];
const SVG = [
  '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M12 1l2.2 13h-4.4zM6 14h12v2.4H6zM10.8 16.4h2.4V22h-2.4z"/></svg>',
  '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M15.5 1.5c2.6.6 4.3 3 3.4 5.3L9.2 21.6c-1 1.5-3.4 1.6-4.8.6s-1.800-3-.8-4.500L13.300 3c.4-.9 1.200-1.500 2.200-1.500zM5 6l3 1-1 3-3-1zM17 14l3 1-1 3-3-1z"/></svg>',
  '<svg viewBox="0 0 24 24"><path fill="currentColor" d="M4 2h16c0 6-2.500 10-6.800 11v5.500H17V22H7v-3.500h3.800V13C6.500 12 4 8 4 2z"/></svg>',
  '<svg viewBox="0 0 24 24"><path fill="currentColor" fill-rule="evenodd" d="M12 1.500a10.500 10.500 0 110 21 10.500 10.500 0 010-21zm0 3.500a7 7 0 100 14 7 7 0 000-14zm-1.200 2.500h2.400v3.300h3.300v2.400h-3.300v3.300h-2.400v-3.300H7.500v-2.400h3.300z"/></svg>'];
const SUITCOL = ['#294d85', '#c43a1c', '#2a7f66', '#d19a12'];
const G = { speed: 1, me: 0, traitor: -1, stage: 0, c: null, cursor: 0, busy: true, sel: -1, view: null, grafting: null, focus: null, secrets: [], frame: 0, floats: [] };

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
  const ctx = cv.getContext('2d'), W = cv.width, c = W / 2, ink = '#15120f', si = SUITS.indexOf(DATA.classes[cls].Suit);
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
    const d = el('div', 'foe' + (f.def.Unstoppable ? ' boss' : '')); d.dataset.id = f.id;
    d.innerHTML = '<div class="intent"></div><div class="frame"><canvas width="240" height="197" data-foe="' + f.def.Id + '" data-seed="' + (f.id * 3.7) + '"></canvas><div class="name">' + f.name + '</div></div><div class="bar"><i></i><b></b></div><div class="wheel">' + [0, 1, 2, 3].map(i => '<div class="q s' + i + '" title="' + SUIT_STATUS[i] + ' (' + SUIT_NAME[i] + ')">' + SVG[i] + '<span>0</span></div>').join('') + '</div><div class="tags"></div>';
    d.onclick = () => clickUnit(f.id); foes.append(d);
  }
  for (const h of c.heroes) {
    const d = el('div', 'hero' + (h.pid === G.me ? ' me' : '')); d.dataset.id = h.id;
    d.innerHTML = '<div class="port"><canvas width="92" height="92" data-hero="' + h.cls.Id + '"></canvas><div class="who"><b>' + h.name + (h.pid === G.me ? ' (toi)' : '') + '</b><small>' + ROLE[h.cls.Id] + '</small><div class="pips">' + h.slots.map(s => '<div class="pip" title="' + s.card.Name + '"></div>').join('') + '</div></div></div><div class="bar"><i></i><b></b></div><div class="st"></div>';
    d.onclick = () => clickUnit(h.id); heroes.append(d);
  }
  $('#stageLabel').textContent = STAGES[G.stage].label;
  G.view = c.snap(); render();
}
function render() {
  const v = G.view, c = G.c; if (!v) return;
  v.f.forEach((s, i) => {
    const f = c.foes[i], d = document.querySelector('[data-id="' + s.id + '"]'); if (!d) return;
    d.classList.toggle('dead', s.hp <= 0); d.querySelector('.bar i').style.width = 100 * s.hp / f.maxHp + '%'; d.querySelector('.bar b').textContent = s.hp + ' / ' + f.maxHp + (s.armor ? '  +' + s.armor + ' armure' : '');
    const it = d.querySelector('.intent'), info = s.intent; d.querySelector('canvas')._st = s;
    if (info) { const to = info.to > 0 ? c.find(info.to) : null; it.textContent = info.icon === 'atk' ? 'Attaque ' + (to ? to.name : '?') + ' : ' + info.text : info.icon === 'all' ? 'Attaque : ' + info.text : info.text; it.className = 'intent' + (info.dmg ? ' dmg' : '') + (s.stunned ? ' stun' : ''); }
    const team = c.heroes.map(h => SUITS.indexOf(h.cls.Suit));
    d.querySelectorAll('.q').forEach((q, k) => { const old = +q.lastChild.textContent; q.lastChild.textContent = s.suits[k]; q.classList.toggle('on', s.suits[k] >= B.ArcaneThreshold); q.classList.toggle('some', s.suits[k] > 0); if (s.suits[k] > old) { q.classList.remove('pulse'); void q.offsetWidth; q.classList.add('pulse'); } });
    d.querySelector('.wheel').classList.toggle('aligned', team.every(k => s.suits[k] >= B.ArcaneThreshold));
    d.querySelector('.tags').textContent = [s.stunned ? 'hypnotisé' : '', s.weak ? 'affaibli -' + s.weak + ' %' : '', s.str ? 'force +' + s.str : ''].filter(Boolean).join(' · ');
    d.classList.toggle('targetable', targeting() === 'Enemy' && s.hp > 0);
  });
  v.h.forEach((s, i) => {
    const h = c.heroes[i], d = document.querySelector('[data-id="' + s.id + '"]'); if (!d) return;
    d.classList.toggle('down', s.hp <= 0); d.querySelector('.bar i').style.width = 100 * s.hp / h.maxHp + '%'; d.querySelector('.bar b').textContent = s.hp + ' / ' + h.maxHp;
    d.querySelectorAll('.pip').forEach((p, k) => { p.className = 'pip' + (s.cursed[k] ? ' c' : s.cds[k] <= 0 ? ' r' : ''); p.textContent = s.cds[k] > 0 ? s.cds[k] : ''; });
    d.querySelector('.st').textContent = [s.armor ? 'armure ' + s.armor : '', s.taunt ? 'provoque' : '', s.rage ? 'rage ' + s.rage : '', s.empower ? 'coup +' + s.empower : '', s.ward ? 'protégé' : ''].filter(Boolean).join(' · ');
    d.classList.toggle('targetable', targeting() === 'Ally' && s.hp > 0);
  });
  renderHand();
}
function targeting() { if (G.busy || G.sel < 0) return null; return G.c.heroOf(G.me).slots[G.sel].card.Target; }
function renderHand() {
  const me = G.c.heroOf(G.me), v = G.view.h[G.c.heroes.indexOf(me)], hand = $('#hand'); hand.innerHTML = '';
  me.slots.forEach((s, i) => {
    const cd = v.cds[i], ready = cd <= 0 && !G.busy && me.hp > 0 && !me.ended, si = SUITS.indexOf(me.cls.Suit);
    const gs = v.grafts[i].map(id => DATA.grafts[id]);
    const canG = G.grafting && G.c.canGraft(s, G.grafting.g);
    const d = el('div', 'card' + (ready ? ' ready' : '') + (cd > 0 ? ' cool' : '') + (G.sel === i ? ' sel' : '') + (v.cursed[i] ? ' cursed' : '') + (canG ? ' graftable' : ''));
    d.tabIndex = 0; d.dataset.slot = i;
    d.innerHTML = '<div class="top"><span>' + (s.card.IsUltimate ? ROMAN[me.cls.Id] : ['i', 'ii', 'iii'][i] || '') + '</span><span title="Recharge">↻ ' + G.c.effCd(s) + (G.c.effCd(s) > 1 ? ' tours' : ' tour') + '</span></div><h3>' + s.card.Name.replace(/^.* · /, '') + '</h3><div class="glyph" style="color:' + SUITCOL[si] + '">' + SVG[si] + '</div><p>' + s.card.Text + '</p>' +
      (gs.length ? '<div class="gr">' + gs.map(g => '<span class="chip" title="' + g.Text + '">' + g.Name + '</span>').join('') + '</div>' : '') +
      '<p class="pas"><b>' + s.card.PassiveName + '.</b> ' + s.card.PassiveText + '</p>' + (cd > 0 ? '<div class="cd"><b>' + cd + '</b><span>' + (cd > 1 ? 'tours' : 'tour') + '</span></div>' : '');
    const go = () => clickCard(i); d.onclick = go; d.onkeydown = e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); go(); } };
    hand.append(d);
  });
  $('#end').disabled = G.busy; $('#end').textContent = G.busy ? '…' : 'Fin du tour';
}
function logLine(txt, cls) { const l = $('#log'), p = el('p', cls); p.textContent = txt; l.append(p); l.scrollTop = l.scrollHeight; }

// ---------- lecture animée des événements ----------
const CLSFX = { crapaud: 4, rat: 2, hibou: 3, serpent: 1 };
async function flush() {
  const c = G.c; G.busy = true;
  while (G.cursor < c.log.length) {
    const e = c.log[G.cursor++]; G.view = e.snap; if (e.secret) G.secrets.push('Tour ' + e.snap.round + ' (' + STAGES[G.stage].label + ') : ' + e.secret + ' → ' + e.text);
    const actor = c.find(e.realActor || e.actor), [x, y] = e.target > 0 ? center(e.target) : [innerWidth / 2, innerHeight / 2]; let wait = 0;
    switch (e.k) {
      case 'RoundStarted': logLine('Tour ' + e.amount, 'r'); wait = 250; break;
      case 'PowerActivated': logLine(e.text); if (e.actor > 0) { flashCls(e.actor, 'active'); banner(e.actor, DATA.cards[e.vfx].Name.replace(/^.* · /, '')); } else banner(-1, 'Quelqu\'un : ' + DATA.cards[e.vfx].Name, 'sh');
        if (actor && actor.pid === G.me) { const cd = document.querySelector('.card[data-slot="' + e.amount + '"]'); if (cd) cd.classList.add('play'); } wait = 420; break;
      case 'Damaged': { const hero = c.find(e.target).hero; if (e.amount > 0) floatTxt(e.target, '-' + e.amount, e.amount >= 30 ? 'big' : ''); flashCls(e.target, 'hit');
        const ty = e.vfx === 'burn' ? 1 : e.vfx === 'debt' ? 2 : e.vfx === 'hit' && actor ? CLSFX[actor.cls.Id] : 0; spawn(ty, x, y, hero ? 1.1 : e.amount >= 30 ? 1.6 : 1); if (ty !== 0 && e.amount >= 12) spawn(0, x, y, 1.2);
        if (hero) { shake(e.amount >= 18); if (e.amount > 0) logLine(e.text); } else if (e.amount >= 25) shake(false); wait = hero ? 380 : 230; break; }
      case 'SuitApplied': spawn([4, 1, 3, 2][['suit_epee', 'suit_baton', 'suit_coupe', 'suit_denier'].indexOf(e.vfx)], x, y, .7); wait = 150; break;
      case 'ArmorGained': if (e.vfx === 'armor') { spawn(6, x, y); floatTxt(e.target, '+' + e.amount, 'arm'); wait = 110; } else if (e.vfx !== 'empower') { logLine(e.text); wait = 110; } break;
      case 'Healed': spawn(3, x, y); if (e.target > 0 && c.find(e.target).hero) floatTxt(e.target, '+' + e.amount, 'heal'); else logLine(e.text); wait = 170; break;
      case 'Stunned': case 'Weakened': if (e.vfx === 'stun') { spawn(8, x, y, 1.4); banner(e.target, 'Hypnose'); logLine(e.text); wait = 450; } break;
      case 'Taunting': spawn(6, x, y, 1.25); logLine(e.text); wait = 250; break;
      case 'IntentSwapped': spawn(2, x, y, 1.3); banner(e.target, 'Bonneteau !'); logLine(e.text); wait = 600; break;
      case 'Reaction': banner(e.target, e.text.split(/ [:(]/)[0], 're'); logLine(e.text, 're'); spawn({ forge: 1, contagion: 1, encens: 3, sacrement: 6, rancon: 2, simonie: 2, tierce: 0 }[e.vfx] || 0, x, y, 1.3); pulse = .5; wait = 520; break;
      case 'GrandArcane': logLine(e.text, 'ga'); $('#stamp').className = ''; void $('#stamp').offsetWidth; $('#stamp').className = 'on'; spawn(7, x, y, 1); pulse = 1.6; shake(true); await sleep(900); for (let k = 0; k < 4; k++) spawn(k === 0 ? 4 : k, x + (Math.random() - .5) * 120, y + (Math.random() - .5) * 90, 1.6); wait = 800; break;
      case 'ShadowStruck': case 'Cursed': case 'Purged': dark = 1; spawn(5, x, y, 1.7); banner(e.target, e.k === 'Purged' ? 'Tout s\'efface' : 'Une voix…', 'sh'); logLine(e.text, 'sh'); wait = 950; break;
      case 'DebtCollected': spawn(2, x, y, 1.8); banner(e.target, 'Encaissé : ' + e.amount); logLine(e.text); wait = 380; break;
      case 'SuitsConsumed': spawn(0, x, y, 1.4); logLine(e.text, 'sh'); wait = 420; break;
      case 'FoeDied': spawn(0, x, y, 2.2); spawn(0, x + 30, y - 20, 1.5); logLine(e.text); wait = 420; break;
      case 'Downed': logLine(e.text, 'sh'); shake(true); wait = 500; break;
      case 'DeathWarded': spawn(3, x, y, e.target > 0 ? 1.5 : 3); logLine(e.text, 're'); if (e.vfx === 'ward_save') banner(e.target, 'Sauvé !', 're'); wait = 400; break;
      case 'Cleansed': case 'CooldownChanged': spawn(9, x, y); logLine(e.text); wait = 220; break;
      case 'GraftTaken': spawn(9, x, y, 1.3); logLine(e.text, 'gt'); wait = 380; break;
      case 'ShopOpened': logLine(e.text, 're'); wait = 200; break;
      case 'Resolution': wait = 200; break;
      case 'MonsterTurn': logLine('Les monstres agissent.', 'r'); wait = 350; break;
      case 'Error': logLine(e.text); break;
    }
    render(); if (wait) await sleep(wait);
  }
  G.view = c.snap(); G.busy = false; render();
}

// ---------- déroulé ----------
function order() { return G.c.heroes.slice().sort((a, b) => ORDER.indexOf(a.cls.Id) - ORDER.indexOf(b.cls.Id)); }
async function botsPlay(before) {
  const c = G.c, mine = ORDER.indexOf(c.heroOf(G.me).cls.Id);
  for (const h of order()) { const k = ORDER.indexOf(h.cls.Id); if (h.pid === G.me || (before ? k > mine : k < mine) || h.hp <= 0 || h.ended || c.over) continue; Bot.turn(c, h, h.pid === G.traitor, G.focus); c.endTurn(h.pid); await flush(); }
}
async function roundStart() {
  const c = G.c; G.focus = null; G.sel = -1; await flush(); if (c.over) return finish();
  if (c.shopOpen) { for (const h of c.aliveH()) if (h.pid !== G.me && h.offer.length) Bot.shop(c, h, h.pid === G.traitor); await flush(); const me = c.heroOf(G.me); if (me.hp > 0 && me.offer.length) await playerShop(me); }
  await botsPlay(true); if (c.over) return finish();
  if (c.heroOf(G.me).hp <= 0) return endTurn();
  G.busy = false; render();
}
async function endTurn() {
  if (G.busy && G.c.heroOf(G.me).hp > 0) return; const c = G.c; G.busy = true; G.sel = -1; render();
  await botsPlay(false); if (!c.over) c.endTurn(G.me); await flush(); if (c.over) return finish(); roundStart();
}
function clickCard(i) {
  if (G.grafting) { const c = G.c, s = c.heroOf(G.me).slots[i]; if (!c.canGraft(s, G.grafting.g)) return; c.chooseGraft(G.me, G.grafting.i, i); const done = G.grafting.done; G.grafting = null; flush().then(done); return; }
  if (G.busy) return; const me = G.c.heroOf(G.me), s = me.slots[i]; if (s.cd > 0 || me.ended) return;
  const t = s.card.Target; if (t === 'Enemy' || t === 'Ally') { G.sel = G.sel === i ? -1 : i; const fs = G.c.aliveF(); if (G.sel >= 0 && t === 'Enemy' && fs.length === 1) return act(i, fs[0].id); render(); return; }
  act(i, -1);
}
function clickUnit(id) { if (G.busy || G.sel < 0) return; const u = G.c.find(id), t = targeting(); if ((t === 'Enemy') === !!u.hero || u.hp <= 0) return; act(G.sel, id); }
async function act(i, tid) { const c = G.c; G.sel = -1; const t = c.find(tid); if (t && !t.hero) G.focus = t; const err = c.activate(G.me, i, tid); if (err) { logLine(err); return; } await flush(); if (c.over) finish(); }
function playerShop(me) {
  return new Promise(res => {
    const ov = el('div', 'overlay'), p = el('div', 'panel'); ov.append(p);
    p.innerHTML = '<h2>Le Colporteur</h2><p>Choisis un pouvoir à greffer sur une de tes cartes (2 greffes au plus par carte). Tout le monde verra ce que tu as pris.</p><div class="picks"></div><button class="ghost" id="skip">Ne rien prendre</button>';
    me.offer.forEach((g, i) => { const b = el('button', 'pick ' + g.Rarity, '<span class="rar">' + { Commune: 'Commune', Rare: 'Rare', Legendaire: 'Légendaire' }[g.Rarity] + '</span><b>' + g.Name + '</b><small>' + g.Text + '</small>'); b.disabled = !me.slots.some(s => G.c.canGraft(s, g)); if (b.disabled) b.style.opacity = .4;
      b.onclick = () => { ov.remove(); G.grafting = { g, i, done: res }; $('#hintLine').textContent = 'Clique la carte qui reçoit « ' + g.Name + ' ».'; render(); }; p.querySelector('.picks').append(b); });
    p.querySelector('#skip').onclick = () => { ov.remove(); res(); }; document.body.append(ov);
  }).then(() => { $('#hintLine').textContent = HINT; });
}
const HINT = 'Posez 2 de chaque Présage (Entaille, Brûlure, Aveu, Dette) sur un même monstre : Grand Arcane en fin de tour.';
async function finish() {
  const c = G.c; await sleep(500);
  if (c.phase === 'victory' && G.stage < STAGES.length - 1) {
    const lo = c.loadouts(); for (const l of lo) { const h = c.heroOf(l.pid); l.hp = h.hp <= 0 ? Math.floor(l.maxHp / 4) : Math.min(l.maxHp, h.hp + Math.floor(l.maxHp * .3)); }
    const ov = el('div', 'overlay'), p = el('div', 'panel', '<h2>Victoire</h2><p>Combat gagné en ' + c.round + ' tours, ' + c.ga + ' Grand' + (c.ga > 1 ? 's' : '') + ' Arcane' + (c.ga > 1 ? 's' : '') + '. Le groupe se repose au camp (+30 % PV, les héros à terre se relèvent). Les greffes sont conservées.</p><button class="ghost" id="next">Combat suivant : ' + STAGES[G.stage + 1].label + '</button>'); ov.append(p); document.body.append(ov);
    p.querySelector('#next').onclick = () => { ov.remove(); G.stage++; startCombat(lo); };
  } else vote(c.phase === 'victory');
}
function vote(won) {
  const c = G.c, ov = el('div', 'overlay'), p = el('div', 'panel'); ov.append(p);
  p.innerHTML = '<h2>' + (won ? 'Gabriel est tombé.' : 'Le groupe est tombé.') + '</h2><p>Melchisédech parlait par la bouche d\'un de tes trois compagnons. Lequel ?</p><div class="picks"></div>';
  for (const h of c.heroes.filter(h => h.pid !== G.me)) { const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + h.cls.Id + '"></canvas><b>' + h.name + '</b><small>' + ROLE[h.cls.Id] + '</small>'); b.onclick = () => reveal(ov, p, h, won); p.querySelector('.picks').append(b); }
  document.body.append(ov);
}
function reveal(ov, p, pick, won) {
  const t = G.c.heroOf(G.traitor), ok = pick === t; dark = ok ? 0 : 1.5; pulse = ok ? 1.5 : 0; shake(true);
  p.innerHTML = '<h2>' + (ok ? 'Démasqué : c\'était le ' + t.name + '.' : 'Raté. C\'était le ' + t.name + '.') + '</h2><p>' + (ok ? 'Bien vu.' : 'Tu as accusé le ' + pick.name + ', qui était innocent.') + ' Voici tout ce que le traître a fait dans ton dos :</p><ul class="reveal">' + (G.secrets.length ? G.secrets.map(s => '<li>' + s + '</li>').join('') : '<li>Aucun pouvoir d\'ombre utilisé : il s\'est contenté de mal jouer.</li>') + '</ul><p>Il a aussi posé ses Présages sur le mauvais monstre une fois sur deux, et pris les greffes pièges quand le Colporteur lui en proposait. La Voix sans Bouche (le monstre) produit les mêmes effets que lui : c\'est ce qui lui sert d\'alibi.</p><button class="ghost" id="again">Rejouer</button>';
  p.querySelector('#again').onclick = () => { ov.remove(); title(); };
}
function startCombat(loadouts) {
  const c = new Combat((Math.random() * 1e9) | 0, G.traitor); G.c = c; G.cursor = 0; G.sel = -1; G.grafting = null;
  logLine(STAGES[G.stage].label, 'ga'); for (const l of loadouts) c.addHero(l); c.start(DATA.encounters[STAGES[G.stage].enc].Foes); build(); roundStart();
}
function title() {
  const ov = el('div', 'overlay'), p = el('div', 'panel'); ov.append(p);
  p.innerHTML = '<h2>Melchisédech : le combat</h2><p>Quatre animaux montent à l\'assaut du Paradis. Quatre cartes chacun, toujours en main. Chaque carte a un pouvoir qui se recharge et un passif. Trois combats t\'attendent. Tes trois compagnons sont joués par l\'ordinateur, et l\'un d\'eux est possédé par Melchisédech.</p><div class="rules"><div><b>Présages.</b> Chaque classe pose le sien sur les monstres : Entaille (Crapaud), Brûlure (Serpent), Aveu (Hibou), Dette (Rat).</div><div><b>Grand Arcane.</b> 2 de chaque Présage sur le même monstre en fin de tour : explosion, dégâts à tous, monstre sonné.</div><div><b>Colporteur.</b> Tous les 3 tours, chacun greffe un pouvoir sur une carte. Certaines greffes sont des pièges.</div><div><b>Le possédé.</b> Il vise à côté, prend les mauvaises greffes, et des voix anonymes sabotent le groupe. À la fin, tu votes.</div></div><p><b>Choisis ton animal :</b></p><div class="picks"></div>';
  CLASSES.forEach((cls, i) => { const k = DATA.classes[cls]; const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + cls + '"></canvas><b>' + k.Name + '</b><small>' + k.Arcana + ' · ' + ROLE[cls] + '</small><small>' + PITCH[cls] + '</small>');
    b.onclick = () => { ov.remove(); G.me = i; const others = [0, 1, 2, 3].filter(x => x !== i); G.traitor = others[Math.floor(Math.random() * 3)]; G.stage = 0; G.secrets = []; $('#log').innerHTML = ''; startCombat(CLASSES.map((c2, pid) => { const kk = DATA.classes[c2]; return { pid, cls: c2, hp: kk.MaxHp, maxHp: kk.MaxHp, slots: kk.Cards.map(x => ({ card: x, grafts: [] })) }; })); };
    p.querySelector('.picks').append(b); });
  document.body.append(ov);
}
addEventListener('DOMContentLoaded', () => {
  initGL(); $('#end').onclick = endTurn; $('#hintLine').textContent = HINT;
  $('#speed').onclick = e => { G.speed = G.speed === 1 ? 2.5 : 1; e.target.textContent = G.speed === 1 ? 'Vitesse ×1' : 'Vitesse ×2,5'; };
  // décor d'attente derrière l'écran-titre : un combat prêt, pour que la page ne soit jamais vide
  G.me = 0; G.traitor = 3; G.c = new Combat(7, 3); CLASSES.forEach((c2, pid) => { const kk = DATA.classes[c2]; G.c.addHero({ pid, cls: c2, hp: kk.MaxHp, maxHp: kk.MaxHp, slots: kk.Cards.map(x => ({ card: x, grafts: [] })) }); }); G.c.start(DATA.encounters.marge.Foes); G.cursor = G.c.log.length; build();
  title();
});
