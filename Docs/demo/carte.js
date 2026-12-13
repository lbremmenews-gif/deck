// ---------- La grande carte (refonte du 2026-12-08 : plus de chapitres) ----------
// Une carte de 9 × 9 cases face cachée. La table part du centre et cherche la Porte que garde Melchisédech.
// Tous les 3 pas, on élit un Chef : il lit seul la distance dans la Lanterne et l'annonce. Le possédé ment.
const MAPK = { n: 9, mandate: 3, tribunal: 8, night: 16, doorMin: 5, doorMax: 7, hpBase: 88, hpStep: 3, dmgBase: 34, dmgStep: 1, finalStepHp: 2, nightHp: 25, trapHp: 6, trapBoss: 5 };
const REGIONS = [null, { name: 'L\'Échelle', tint: '#d9c98f' }, { name: 'Le Firmament', tint: '#b9c4d6' }, { name: 'Le Jardin', tint: '#b7cfa6' }, { name: 'La Mer de Verre', tint: '#bcd6d2' }, { name: 'La Cité aux Douze Portes', tint: '#d8c1a8' }, { name: 'Salem', tint: '#d6b9c4' }];
const MAPCOL = { rat: '#c43a1c', crapaud: '#2a7f66', hibou: '#a87908', serpent: '#294d85' };
const CASES = {
  depart: ['○', 'Le Réveil', 'Là où vous avez ouvert les yeux.'],
  combat: ['⚔', 'Combat', 'Des anges. Puis des cartes à choisir.'],
  elite: ['⚔⚔', 'Ange majeur', 'Un combat dur. Il paie mieux.'],
  event: ['?', 'Événement', 'Un choix à voter.'],
  nuee: ['·', 'Nuée', 'Rien. On passe, mais le pas compte.'],
  coffre: ['▣', 'Coffre', 'Une relique par joueur.'],
  hotel: ['H', 'Carole Hotel', 'Soin, amélioration, Veillée.'],
  gardien: ['◉', 'Gardien', 'Combat très dur. Puis le Conseil, et la vraie distance dite à tous.'],
  secret: ['△', 'Zone secrète', 'Loin de tout. Très payante.'],
  sacre: ['♛', 'Le Sacre', 'La table choisit UN héros, qui devient bien plus fort.'],
  cloche: ['♪', 'La Cloche', 'Elle sonne, et la Porte change de place.'],
  piege: ['✝', 'Autel du Prêtre', 'Un piège : la table saigne et Melchisédech se renforce.'],
  christ: ['✶', 'Le Christ cosmique', 'Un prophète. Il jure savoir où est la Porte. Il a raison une fois sur deux.'],
  bras: ['✂', 'Le Bras droit', 'Très rare. Un ange réclame un bras. La table décide lequel, ou refuse.'],
  repousse: ['❦', 'La Repousse', 'Ici, un bras arraché repousse.'],
  porte: ['∏', 'LA PORTE', 'Melchisédech la garde. Le combat final.']
};
const SECRETS = [['Agartha', 'Un escalier qui descend sous la carte. En bas, il fait jour. Quelqu\'un y a laissé de quoi tenir.'], ['Le Triangle', 'Une pièce à trois murs. Un œil peint au plafond, qui a l\'air de s\'ennuyer. Sur la table, des enveloppes à vos noms.'], ['Le Hangar', 'Un hangar. Des peaux pendues à des cintres, toutes à la même taille. Dans les poches, des choses utiles.'], ['Le Mur de Glace', 'Le bord. La carte s\'arrête, et derrière il n\'y a pas de derrière. Au pied du mur, un coffre que personne n\'a osé venir chercher.']];
const mD = (a, b) => Math.abs(a.x - b.x) + Math.abs(a.y - b.y);
const mCells = () => G.map.cells.flat();
const mAt = (x, y) => x >= 0 && y >= 0 && x < MAPK.n && y < MAPK.n ? G.map.cells[y][x] : null;
const mNb = c => [[0, -1], [1, 0], [0, 1], [-1, 0]].map(([dx, dy]) => mAt(c.x + dx, c.y + dy)).filter(Boolean);
const mPick = a => a[G.rng.next(a.length)];
const mDoorDist = () => mD(G.map.pos, G.map.door);
function mShuffle(a) { for (let i = a.length - 1; i > 0; i--) { const j = G.rng.next(i + 1); [a[i], a[j]] = [a[j], a[i]]; } return a; }
function CUR() { return G.map ? G.map.stage : STAGES[G.stage]; }

function genMap() {
  const n = MAPK.n, mid = (n - 1) / 2, cells = [];
  for (let y = 0; y < n; y++) { cells.push([]); for (let x = 0; x < n; x++) { const col = x < mid ? 0 : x > mid ? 1 : y % 2, row = y < 3 ? 0 : y < 6 ? 1 : 2; cells[y].push({ x, y, region: 1 + row * 2 + col, type: '', seen: false, done: false }); } }
  const all = cells.flat(), c0 = cells[mid][mid], free = () => all.filter(c => !c.type), far = (c, list, d) => list.every(o => mD(c, o) >= d);
  c0.type = 'depart'; c0.done = true; c0.seen = true;
  [[0, 0], [n - 1, 0], [0, n - 1], [n - 1, n - 1]].forEach(([x, y], i) => { cells[y][x].type = 'secret'; cells[y][x].secret = i; });
  const door = mPick(free().filter(c => mD(c, c0) >= MAPK.doorMin && mD(c, c0) <= MAPK.doorMax)); door.type = 'porte';
  const gard = []; for (let k = 0; k < 3; k++) { const c = mPick(free().filter(c => mD(c, c0) >= 3 && mD(c, c0) <= 5 && far(c, gard, 4) && mD(c, door) >= 2 && !gard.some(g => g.region === c.region))); if (!c) break; c.type = 'gardien'; c.enc = c.region === 6 ? 'ch4_main' : 'ch' + c.region + '_boss'; c.seen = true; gard.push(c); }
  const hot = []; for (let k = 0; k < 3; k++) { const c = mPick(free().filter(c => mD(c, c0) >= 2 && mD(c, c0) <= 5 && far(c, hot, 4))); if (!c) break; c.type = 'hotel'; c.seen = true; hot.push(c); }
  const put = (type, k, ok = () => true) => { for (let i = 0; i < k; i++) { const c = mPick(free().filter(ok)); if (c) c.type = type; } };
  put('coffre', 6, c => mD(c, c0) >= 2); put('sacre', 3, c => mD(c, c0) >= 2); put('cloche', 2, c => mD(c, c0) >= 3); put('piege', 5, c => mD(c, c0) >= 2); put('christ', 1, c => mD(c, c0) >= 2 && mD(c, c0) <= 4); all.filter(c => c.type === 'christ').forEach(c => { c.seen = true; }); if (G.forceBras || G.rng.next(5) === 0) put('bras', 1, c => mD(c, c0) >= (G.forceBras ? 1 : 2) && mD(c, c0) <= (G.forceBras ? 2 : 4));
  const rest = mShuffle(free()), nC = Math.round(rest.length * .5), nE = Math.round(rest.length * .3);
  rest.forEach((c, i) => { if (i < nC) { c.type = G.rng.next(100) < 15 ? 'elite' : 'combat'; c.enc = 'ch' + c.region + (c.type === 'elite' ? '_elite' : '_' + 'abc'[G.rng.next(3)]); } else c.type = i < nC + nE ? 'event' : 'nuee'; });
  // un piège se déguise : de loin, il a l'air d'une nuée ou d'un événement. Seul le possédé le voit tel qu'il est.
  all.filter(c => c.type === 'piege').forEach(c => { c.mask = G.rng.next(2) ? 'nuee' : 'event'; });
  const events = mShuffle(['balance', 'arc', 'reliquaire', 'guichet', 'pari', 'offrande', 'fez', 'garde', 't:consigne', 't:garde_manger', 't:etabli', 't:question']), pool = [];
  events.forEach((e, i) => { if (i % 2 === 0) pool.push('longuevue'); pool.push(e); });
  const m = { cells, pos: c0, door, steps: 0, since: 0, ann: [], sel: [], fog: false, tribDone: false, pool, hotels: 0, stage: { label: 'La grande carte' }, bonusHp: 0, note: '', slips: [], trail: [c0], moved: 0 };
  return m;
}
function mReveal() { const m = G.map; mNb(m.pos).forEach(c => { c.seen = true; }); m.pos.seen = true; }
// ce que le joueur voit d'une case : son vrai type, son déguisement, ou rien. Le possédé connaît toute la carte.
function mShown(c) { if (G.iAmPossessed) return c.type; if (!c.seen) return ''; if (c.type === 'piege' && !c.done) return c.mask; return c.type; }
// une case peut-elle encore être la Porte, aux yeux de la table ?
const mOpen = c => !c.done && (!c.seen || c.type === 'porte');
function mCands(list) { return mCells().filter(c => mOpen(c) && list.every(a => mD(c, a) === a.val)); }

// ---------- le Chef et la Lanterne ----------
function mSusp() {
  const m = G.map;
  for (const a of m.ann) { if (a.sure || a.old || a.by < 0) continue; for (const b of m.ann) { if (b === a || b.old || b.epoch !== a.epoch) continue; const key = m.ann.indexOf(b); a.seenC = a.seenC || {}; if (a.seenC[key]) continue; if (!mCells().some(c => mD(c, a) === a.val && mD(c, b) === b.val)) { a.seenC[key] = 1; if (b.sure) G.susp[a.by] += 2; else if (a.by !== b.by && b.by >= 0) G.susp[a.by] += .8; } } }
}
async function election(first) {
  const m = G.map, z = CZ(), old = z.chief, names = [0, 1, 2, 3].map(kN);
  const mine = await new Promise(res => {
    const [ov, p] = overlay('<h2>L\'élection du Chef</h2><p class="clue">' + (first ? 'Vous vous réveillez au milieu d\'une carte. Par terre, une lanterne. Elle ne s\'allume que pour une seule patte à la fois.' : 'Trois pas de plus. La lanterne s\'est éteinte chez ' + (old >= 0 ? names[old] : 'personne') + '. Il faut la confier à quelqu\'un.') + '</p><p>Le Chef regarde <b>seul</b> dans la Lanterne : elle lui montre à combien de pas se trouve Melchisédech. Puis il le dit à voix haute. Rien ne l\'oblige à dire vrai. Vote pour un autre que toi' + (old >= 0 ? ' : ' + (old === G.me ? 'tu ne peux pas être réélu tout de suite' : names[old] + ' ne peut pas être réélu tout de suite') : '') + '.</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Si tu tiens la Lanterne, tu annonces le chiffre que tu veux.</p>' : '') + '<div class="picks"></div>');
    G.party.forEach((q, i) => { if (i === G.me || i === old) return; const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + q.cls + '"></canvas><b>' + names[i] + '</b><small>' + (m.ann.filter(a => a.by === i && !a.sure).length ? 'déjà Chef ' + m.ann.filter(a => a.by === i && !a.sure).length + ' fois' : 'jamais Chef') + '</small>'); b.onclick = () => { ov.remove(); res(i); }; p.querySelector('.picks').append(b); });
  });
  const votes = [0, 1, 2, 3].map(i => { if (i === G.me) return mine; const c = [0, 1, 2, 3].filter(j => j !== i && j !== old); if (i === G.traitor) return mPick(c); let b = c[0], bs = 1e9; for (const j of c) { const s = G.susp[j] + G.rng.next(16) / 10 - (j === G.me && mine >= 0 ? .2 : 0); if (s < bs) { bs = s; b = j; } } return b; });
  const tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++); const max = Math.max(...tally), tied = [0, 1, 2, 3].filter(i => tally[i] === max), chief = mPick(tied);
  z.chief = chief; m.since = 0; G.run.dime++; G.run.gauge++; renderDime();
  // le possédé (ordinateur) brouille parfois la Lanterne d'un Chef honnête
  if (!G.iAmPossessed && chief !== G.traitor && G.run.dime >= 3 && G.rng.next(100) < 50) { m.fog = true; G.run.dime -= 3; }
  await new Promise(res => { const [ov, p] = overlay('<h2>Le Chef : ' + kName(chief) + '</h2><p>' + [0, 1, 2, 3].map(i => '<b>' + kName(i) + '</b> vote pour ' + names[votes[i]]).join(' · ') + '.</p><p>Voix : ' + names.map((n, i) => n + ' ' + tally[i]).join(' · ') + '.' + (tied.length > 1 ? ' Égalité : la courte paille a tranché.' : '') + '</p><p class="clue">' + (chief === G.me ? 'On te tend la Lanterne.' : names[chief] + ' prend la Lanterne, se tourne, et regarde dedans.') + '</p><button class="ghost" id="next">Continuer</button>'); p.querySelector('#next').onclick = () => { ov.remove(); res(); }; });
  await lantern(chief);
}
async function lantern(chief) {
  const m = G.map, truth = mDoorDist(); let read = truth;
  if (m.fog && chief !== G.traitor) { read = truth - 2 >= 1 && G.rng.next(2) ? truth - 2 : truth + 2; m.fog = false; G.secrets.push('La Lanterne de ' + kN(chief) + ' a été brouillée au pas ' + m.steps + ' : elle montrait ' + read + ' au lieu de ' + truth + '.'); }
  let val;
  if (chief === G.me) val = await new Promise(res => {
    let v = read; const [ov, p] = overlay('');
    const draw = () => { p.innerHTML = '<h2>La Lanterne</h2><p class="clue">Tu es seul à voir. Dans le verre, un chiffre tracé à la suie.</p><p class="lantern"><b>' + read + '</b> pas</p><p>C\'est ce que la Lanterne te montre. Dis à la table le chiffre que tu veux : le jeu l\'écrira sur la carte, à ton nom.</p>' + (G.iAmPossessed ? '<p class="poss">Un bon mensonge reste plausible : décale de 2 pas plutôt que de 1, et envoie-les du mauvais côté.</p>' : '') + '<p class="stepper"><button class="ghost" id="less">−</button> <b id="val">' + v + '</b> <button class="ghost" id="more">+</button></p><button class="ghost" id="next">Annoncer « ' + v + ' pas »</button>'; p.querySelector('#less').onclick = () => { v = Math.max(1, v - 1); draw(); }; p.querySelector('#more').onclick = () => { v = Math.min(16, v + 1); draw(); }; p.querySelector('#next').onclick = () => { ov.remove(); res(v); }; };
    draw();
  });
  else if (chief === G.traitor && G.rng.next(100) < 75) { const opts = [truth + 2, truth - 2, truth + 4].filter(v => v >= 1 && mCands(m.ann.filter(a => a.sure && !a.old).concat([{ x: m.pos.x, y: m.pos.y, val: v }])).length); val = opts.length ? mPick(opts) : truth; }
  else val = read;
  if (chief === G.traitor && val !== truth) G.secrets.push(kN(chief) + ', Chef au pas ' + m.steps + ', a annoncé ' + val + ' alors que la Lanterne montrait ' + truth + '.');
  m.ann.push({ x: m.pos.x, y: m.pos.y, by: chief, val, step: m.steps, sure: false, epoch: m.moved }); mSusp(); SFX.card();
  m.note = (m.note && m.note.includes('Porte a changé') ? m.note + '<br>' : '') + '<b>' + kName(chief) + '</b> lève la Lanterne : « Melchisédech est à <b>' + val + ' pas</b>. »';
}

// ---------- l'écran de la carte ----------
const mAnnCol = a => a.sure ? '#15120f' : a.by < 0 ? '#d19a12' : MAPCOL[G.party[a.by].cls];
function mArrow(a, b) { return b.y < a.y ? '↑' : b.y > a.y ? '↓' : b.x < a.x ? '←' : '→'; }
function mBotVote(i, mine) {
  const m = G.map, nb = mNb(m.pos), team = G.party.reduce((a, x) => a + x.hp / x.max, 0) / 4;
  if (i === G.traitor && G.rng.next(100) < 65) { const trap = nb.find(c => c.type === 'piege' && !c.done); if (trap && G.rng.next(2)) return trap; return nb.slice().sort((a, b) => mD(b, m.door) - mD(a, m.door) + (G.rng.next(3) - 1) * .4)[0]; }
  if (i !== G.traitor && mine && G.susp[G.me] < 2 && G.rng.next(100) < 35) return mine;
  let list = m.ann.filter(a => !a.old && (a.sure || (a.by < 0 ? G.rng.next(2) : G.susp[a.by] < 2) || a.by === i)), cands = i === G.traitor ? [m.door] : mCands(list);
  while (!cands.length && list.some(a => !a.sure)) { list.splice(list.findIndex(a => !a.sure), 1); cands = mCands(list); }
  if (!cands.length) cands = mCells().filter(mOpen);
  let best = nb[0], bs = 1e9;
  for (const c of nb) { const t = c.seen ? (c.type === 'piege' && !c.done ? c.mask : c.type) : ''; let s = cands.reduce((a, k) => a + mD(c, k), 0) / cands.length + G.rng.next(10) / 10; if (c.done) s += .6; if (t === 'hotel' && !c.done) s -= team < .6 ? 2.5 : .3; if (t === 'gardien' && !c.done) s += team < .7 ? 2.5 : -.4; if (t === 'coffre' || t === 'sacre') s -= .8; if (t === 'repousse' && G.party.some(q => q.lostArm)) s -= 3; if (t === 'elite') s += team < .7 ? 1.2 : 0; if (t === 'porte') s -= m.steps < 6 ? -1.5 : 3; if (s < bs) { bs = s; best = c; } }
  return best;
}
function mapScreen() {
  return new Promise(res => {
    const m = G.map, z = CZ(), [ov, p] = overlay(''); ov.classList.add('mapov'); p.classList.add('mappanel'); let voted = null;
    const draw = () => {
      const nb = mNb(m.pos), sel = m.sel.map(i => m.ann[i]).filter(Boolean), cands = sel.length ? mCands(sel) : [], left = MAPK.mandate - m.since;
      let grid = '';
      for (const c of mCells()) {
        const t = mShown(c), here = c === m.pos, adj = nb.includes(c) && !voted, k = t ? CASES[t] : null, anns = m.ann.filter(a => a.x === c.x && a.y === c.y);
        grid += '<button class="mc' + (t ? ' t-' + t : ' fog') + (G.iAmPossessed && !c.seen ? ' veiled' : '') + (c.done ? ' done' : '') + (here ? ' here' : '') + (adj ? ' adj' : '') + (cands.includes(c) ? ' cand' : '') + (voted && voted.win === c ? ' voted' : '') + (m.trail.includes(c) && !here ? ' trail' : '') + '" data-x="' + c.x + '" data-y="' + c.y + '" style="--tint:' + REGIONS[c.region].tint + '"' + (adj ? '' : ' tabindex="-1"') + ' title="' + esc(REGIONS[c.region].name + (k ? ' · ' + k[1] + ' : ' + k[2] : ' · case face cachée') + (c.done && c !== m.pos ? ' (déjà vidée)' : '')) + '">' + (k ? '<i>' + k[0] + '</i><small>' + (t === 'secret' ? SECRETS[c.secret][0] : k[1]) + '</small>' : '') + (here ? '<span class="pawns">' + G.party.map(q => '<u style="background:' + MAPCOL[q.cls] + '"></u>').join('') + '</span>' : '') + anns.map((a, j) => '<span class="flag' + (a.sure ? ' sure' : '') + (a.old ? ' old' : '') + '" style="--c:' + mAnnCol(a) + ';--j:' + j + '">' + a.val + '</span>').join('') + '</button>';
      }
      const reg = m.ann.map((a, i) => '<label class="ann' + (a.old ? ' old' : '') + '"><input type="checkbox" data-a="' + i + '"' + (m.sel.includes(i) ? ' checked' : '') + (a.old ? ' disabled' : '') + '><span class="dot" style="background:' + mAnnCol(a) + '"></span> pas ' + a.step + ' · ' + (a.sure ? '<b>Gardien vaincu</b> : ' + a.val + ' pas, <b>c\'est sûr</b>' : a.by < 0 ? '<b>Le Christ cosmique</b> jure : ' + a.val + ' pas' : '<b>' + kN(a.by) + '</b> annonce ' + a.val + ' pas') + (a.old ? ' <i>(avant que la Porte bouge)</i>' : '') + '</label>').join('');
      const poss = G.iAmPossessed ? '<div class="poss coups"><b>Tu es le possédé.</b> Tu connais toute la carte : la Porte est à <b>' + mDoorDist() + '</b> pas, et tu vois les Autels cachés. Les cases grisées sont celles que la table ne voit pas encore. Ta bourse : <b>' + G.run.dime + '</b> Dîme.<div>' + [['fog', 'Brouiller la Lanterne', 3, 'Le prochain Chef lira un chiffre faux de 2 pas, sans le savoir.', m.fog], ['amb', 'Embuscade', 1, 'Un ange de plus au prochain combat.', false], ['slip', 'Fausse piste', 1, 'Une fiche glissée sous une porte : la table soupçonnera le joueur de ton choix.', false], ['move', 'Déplacer la Porte', 3, 'La Porte glisse de 2 cases. Tout le monde entend le sol trembler : les anciennes annonces ne valent plus rien, et on élit aussitôt un nouveau Chef.', false]].map(([id, n, cost, txt, on]) => '<button class="ghost" data-coup="' + id + '" title="' + esc(txt) + '"' + (G.run.dime < cost || on || voted ? ' disabled' : '') + '>' + n + ' · ' + cost + (on ? ' (posé)' : '') + '</button>').join('') + '</div></div>' : '';
      let voteHtml = '';
      if (voted) { const votes = voted.votes, groups = {}; votes.forEach((c, i) => { const key = mArrow(m.pos, c); (groups[key] = groups[key] || []).push(kName(i)); }); voteHtml = '<p class="votes"><b>Le vote :</b> ' + Object.keys(groups).map(k => k + ' ' + groups[k].join(', ')).join(' · ') + '.' + (voted.tie ? ' <b>Égalité : ' + voted.tie + '</b>' : '') + '</p><button class="ghost big" id="go">Marcher ' + mArrow(m.pos, voted.win) + '</button>'; }
      p.innerHTML = '<div class="mapwrap"><div class="mapgrid" style="--n:' + MAPK.n + '">' + grid + '</div><div class="mapside"><h2>La grande carte</h2><p class="mapstat"><span>Pas <b>' + m.steps + '</b> / ' + MAPK.night + '</span><span>Chef : <b>' + (z.chief >= 0 ? kName(z.chief) : 'personne') + '</b></span><span>Élection dans <b>' + left + '</b> pas</span></p><p class="mapstat"><span>' + REGIONS[m.pos.region].name + '</span><span>Éveil : anges à <b>' + (MAPK.hpBase + MAPK.hpStep * m.steps) + ' %</b></span><span>' + (m.tribDone ? 'Tribunal tenu' : 'Tribunal au pas ' + MAPK.tribunal) + '</span></p>' + (m.note ? '<p class="mapnote">' + m.note + '</p>' : '') + m.slips.map(s => '<p class="slip">' + s + '</p>').join('') + poss + '<h3>Le registre des annonces</h3><p class="small">Coche une ou plusieurs annonces : les cases où la Porte peut être, si elles sont vraies, s\'allument' + (sel.length ? ' (<b>' + cands.length + '</b> case' + (cands.length > 1 ? 's' : '') + ')' : '') + '. Le jeu ne dit pas qui croire.</p><div class="anns">' + (reg || '<i>Aucune annonce.</i>') + '</div>' + (voted ? voteHtml : '<p class="votes"><b>Où va-t-on ?</b> Clique une des cases voisines pour voter. On voit ce qu\'elles sont. La majorité l\'emporte, le Chef tranche les égalités.</p>') + '<p class="small hp">' + G.party.map((q, i) => kN(i) + ' ' + q.hp + '/' + q.max + ' PV · ' + q.deck.length + ' cartes' + (q.lostArm ? ' · <b>sans bras</b>' : '')).join(' &nbsp; ') + '</p></div></div>';
      p.querySelectorAll('.mc.adj').forEach(b => { b.onclick = () => cast(mAt(+b.dataset.x, +b.dataset.y)); });
      p.querySelectorAll('[data-a]').forEach(cb => { cb.onchange = () => { const i = +cb.dataset.a; if (cb.checked) m.sel.push(i); else m.sel = m.sel.filter(k => k !== i); draw(); }; });
      p.querySelectorAll('[data-coup]').forEach(b => { b.onclick = () => coup(b.dataset.coup); });
      const go = p.querySelector('#go'); if (go) go.onclick = () => { ov.remove(); res(voted.win); };
    };
    const cast = mine => {
      const votes = [0, 1, 2, 3].map(i => i === G.me ? mine : mBotVote(i, mine)), cnt = new Map(); votes.forEach(c => cnt.set(c, (cnt.get(c) || 0) + 1));
      const max = Math.max(...cnt.values()), tied = [...cnt.keys()].filter(c => cnt.get(c) === max); let win = tied[0], tie = '';
      if (tied.length > 1) { if (z.chief >= 0 && tied.includes(votes[z.chief])) { win = votes[z.chief]; tie = 'le Chef (' + kN(z.chief) + ') tranche.'; } else { win = mPick(tied); tie = 'la courte paille tranche.'; } }
      voted = { votes, win, tie }; SFX.card(); draw();
    };
    const coup = async id => {
      const r = G.run;
      if (id === 'fog') { r.dime -= 3; m.fog = true; }
      else if (id === 'amb') { r.dime--; r.pending.push('renfort'); G.secrets.push('Tu as tendu une embuscade au pas ' + m.steps + '.'); }
      else if (id === 'move') { r.dime -= 3; moveDoor('Le sol a tremblé. Quelque part, des roues ont tourné : <b>la Porte a changé de place.</b> Les annonces d\'avant ne valent plus rien.'); G.secrets.push('Tu as déplacé la Porte au pas ' + m.steps + '.'); }
      else if (id === 'slip') { const who = await new Promise(done => { const [o2, p2] = overlay('<h2>Fausse piste</h2><p class="poss">Tu glisses une fiche sous une porte. Elle dira du mal de qui ?</p><div class="picks"></div>'); G.party.forEach((q, i) => { if (i === G.me) return; const b = el('button', 'pick', '<canvas width="168" height="168" data-hero="' + q.cls + '"></canvas><b>' + kN(i) + '</b>'); b.onclick = () => { o2.remove(); done(i); }; p2.querySelector('.picks').append(b); }); }); r.dime--; G.susp[who] += 1.5; G.secrets.push('Tu as glissé une fausse piste contre ' + kN(who) + ' au pas ' + m.steps + '.'); }
      dark = .8; renderDime(); draw();
    };
    draw();
  });
}
function moveDoor(text) {
  const m = G.map, opts = mCells().filter(c => c !== m.door && !c.done && c !== m.pos && ['combat', 'event', 'nuee'].includes(c.type) && mD(c, m.door) === 2 && mD(c, m.pos) >= 2);
  if (!opts.length) { m.note = 'Le sol a tremblé, puis plus rien. La Porte n\'a pas bougé.'; return; }
  const to = mPick(opts), old = m.door; old.type = 'nuee'; to.type = 'porte'; to.enc = null; to.seen = false; m.door = to; m.moved++;
  m.ann.forEach(a => { a.old = true; }); m.sel = []; m.since = MAPK.mandate; m.note = text; shake(true); dark = 1;
}

// ---------- entrer dans une case ----------
async function mInfo(title, html, btn = 'Continuer') { return new Promise(res => { const [ov, p] = overlay('<h2>' + title + '</h2>' + html + '<button class="ghost" id="next">' + btn + '</button>'); p.querySelector('#next').onclick = () => { ov.remove(); res(); }; }); }
function mSlips() {
  const m = G.map; if (G.iAmPossessed) return;
  const inno = [0, 1, 2, 3].filter(i => i !== G.me && i !== G.traitor);
  if (G.rng.next(100) < 14 && inno.length) m.slips.push('Sous ta porte, une fiche sans signature : « Le possédé n\'est pas ' + kN(mPick(inno)) + '. »');
  else if (G.traitor !== G.me && G.run.dime >= 2 && G.rng.next(100) < 16) { G.run.dime--; m.slips.push('Sous ta porte, une fiche sans signature : « Le possédé n\'est pas ' + kN(G.traitor) + '. »'); G.secrets.push(kN(G.traitor) + ' t\'a glissé une fausse piste au pas ' + m.steps + '.'); }
  if (m.slips.length > 3) m.slips.shift();
}
async function carteTurn() {
  const m = G.map; $('#stageLabel').textContent = 'La grande carte · pas ' + m.steps + ' / ' + MAPK.night; renderDime();
  if (m.steps >= MAPK.night) return nightFalls();
  if (m.steps >= MAPK.tribunal && !m.tribDone) { m.tribDone = true; await mInfo('Mi-chemin', '<p class="clue">Huit pas. Une cloche de petit-déjeuner, sans hôtel autour. Par terre, quatre fiches et un crayon.</p><p>C\'est le seul tribunal de la partie. Après lui, le possédé ne changera plus.</p>', 'Ouvrir le tribunal'); await tribunal(); }
  if (m.since >= MAPK.mandate) await election(false);
  const to = await mapScreen();
  m.pos = to; m.steps++; m.since++; m.trail.push(to); m.note = ''; mReveal(); mSlips();
  // le possédé (ordinateur) tend parfois une embuscade, ou déplace la Porte quand la table s'en approche
  if (!G.iAmPossessed) { if ((to.type === 'combat' || to.type === 'elite' || to.type === 'gardien') && !to.done && G.run.dime >= 2 && G.rng.next(100) < 35) { G.run.dime--; G.run.pending.push('renfort'); } else if (G.run.dime >= 3 && mDoorDist() <= 2 && to.type !== 'porte' && G.rng.next(100) < 60) { G.run.dime -= 3; moveDoor('Le sol a tremblé. Quelque part, des roues ont tourné : <b>la Porte a changé de place.</b> Les annonces d\'avant ne valent plus rien. Quelqu\'un a payé pour ça.'); G.secrets.push(kN(G.traitor) + ' a déplacé la Porte au pas ' + m.steps + '.'); } }
  return enterCase(to);
}
function mEnc(c) { const base = DATA.encounters[c.enc], s = G.map.steps, g = c.type === 'gardien'; DATA.encounters._carte = Object.assign({}, base, { hpPct: MAPK.hpBase + MAPK.hpStep * s, dmgPct: MAPK.dmgBase + MAPK.dmgStep * s, chest: g || base.chest }); return '_carte'; }
async function enterCase(c) {
  const m = G.map, t = c.type, R = REGIONS[c.region].name;
  if (c.done) return carteTurn();
  if (t === 'combat' || t === 'elite' || t === 'gardien') {
    const base = DATA.encounters[c.enc];
    await mInfo((t === 'gardien' ? 'Le Gardien : ' : '') + base.name, '<p class="clue">' + R + '. ' + base.backdrop + '</p><p>' + (t === 'gardien' ? 'Un Gardien. S\'il tombe, la table tient Conseil, et la vraie distance jusqu\'à Melchisédech est dite à tous.' : t === 'elite' ? 'Un ange majeur. Il frappe fort et paie mieux.' : 'Des anges vous barrent la route.') + ' L\'Éveil en est au pas ' + m.steps + ' : les anges ont ' + (MAPK.hpBase + MAPK.hpStep * m.steps) + ' % de leurs PV.</p>', 'Se battre');
    m.stage = { enc: mEnc(c), label: R + ' · ' + base.name, ease: t === 'gardien' ? 20 : 0, cell: c }; return startCombat();
  }
  if (t === 'porte') return doorFound();
  if (t === 'nuee') { m.note = 'Une nuée. Rien ici. Le pas compte quand même.'; }
  else if (t === 'coffre') await new Promise(res => { const [ov, p] = overlay(''); chestScreen(ov, p, '<h2>Un coffre</h2><p class="clue">' + R + '. Un coffre posé là, pas fermé. Dedans, c\'est rangé par tailles.</p>', res); });
  else if (t === 'hotel') { m.hotels++; healAll(B.hotelHealPercent, true); upgradeBots(); await pickUpgrade('Le Carole Hotel', 'Une enseigne au néon qui grésille, au milieu de rien. Une taupe tient le comptoir et ne pose pas de questions. Tout le monde se repose (+' + B.hotelHealPercent + ' % PV). Choisis une de tes cartes à améliorer.'); await epreuve(m.hotels % 2 ? 'tronc' : 'corde'); await veillee(false); }
  else if (t === 'secret') { const s = SECRETS[c.secret]; await mInfo(s[0], '<p class="clue">' + s[1] + '</p><p>Une zone secrète : un coffre, et pour chacun une carte de boss à choisir.</p>'); await new Promise(res => { const [ov, p] = overlay(''); chestScreen(ov, p, '<h2>' + s[0] + '</h2>', res); }); G.party.forEach((q, i) => { if (i === G.me) return; const d = Bot.pickReward(rollOffers(q.cls, G.rng, 2, 'p' + i), q.deck, i === G.traitor, G.rng); if (d) q.deck.push(mk(d.id)); }); await pickSouvenir(s[0], 'Choisis une carte. Ici, elles sont plus rares qu\'ailleurs.', 2); }
  else if (t === 'sacre') await sacre(R);
  else if (t === 'cloche') { await mInfo('La Cloche', '<p class="clue">' + R + '. Une cloche d\'école pendue à rien. Le Hibou dit qu\'il ne faut pas. Quelqu\'un a déjà tiré la corde.</p><p>Elle sonne. Loin d\'ici, on entend des roues.</p>'); moveDoor('La Cloche a sonné : <b>la Porte a changé de place.</b> Les annonces d\'avant ne valent plus rien. Le possédé, lui, sait déjà où elle est.'); }
  else if (t === 'piege') { G.party.forEach(q => { q.hp = Math.max(1, q.hp - MAPK.trapHp); }); m.bonusHp += MAPK.trapBoss; dark = 1.2; shake(true); await mInfo('L\'Autel du Prêtre', '<p class="clue">' + R + '. De loin, ça avait l\'air de ' + (c.mask === 'nuee' ? 'rien' : 'quelque chose d\'intéressant') + '. De près, c\'est une table basse, du pain, du vin, et quatre coussins à vos tailles.</p><p><b>C\'était un piège.</b> Chacun perd ' + MAPK.trapHp + ' PV, et Melchisédech aura ' + MAPK.trapBoss + ' % de PV en plus au combat final.</p><p>Le possédé voyait cet autel depuis le début. Qui a voté pour venir ici ?</p>'); }
  else if (t === 'christ') await christ(R);
  else if (t === 'bras') await brasDroit(R);
  else if (t === 'repousse') await repousse(R);
  else if (t === 'event') await runEvent(m.pool.length ? m.pool.shift() : 'longuevue', R);
  c.done = true; return carteTurn();
}
async function runEvent(id, R) {
  if (id === 'longuevue') return longueVue(R);
  if (id.startsWith('t:')) return epreuve(id.slice(2));
  if (id === 'garde') return gardeVote(); if (id === 'fez') return fezVote(); if (id === 'reliquaire') return reliquaireVote(); if (id === 'guichet') return guichetVote(); if (id === 'pari') return pariVote(); if (id === 'offrande') return offrandeVote();
  return eventVote(id);
}
// La Longue-Vue : la route ou la puissance. Vote public.
function longueVue(R) {
  return new Promise(res => {
    const m = G.map, [ov, p] = overlay('<h2>La Longue-Vue</h2><p class="clue">' + R + '. Une longue-vue de fête foraine, vissée au sol. Elle marche avec une carte, pas avec une pièce.</p><p><b>Vote à main levée.</b> Soit la table regarde dedans et apprend une chose vraie sur la Porte. Soit elle démonte la longue-vue, et chacun y gagne une carte peu commune ou mieux.</p>' + (G.iAmPossessed ? '<p class="poss">Tu sais déjà où est la Porte. Mieux vaut qu\'ils ne regardent pas.</p>' : '') + '<div class="picks"></div>');
    const cast = async mine => {
      const votes = [0, 1, 2, 3].map(i => i === G.me ? mine : i === G.traitor ? 1 : G.rng.next(100) < 65 ? 0 : 1), n0 = votes.filter(v => v === 0).length, tied = n0 === 2, win = tied ? (CZ().chief >= 0 ? votes[CZ().chief] : G.rng.next(2)) : n0 > 2 ? 0 : 1;
      let out = '<h2>La Longue-Vue</h2><p>' + [0, 1, 2, 3].map(i => '<b>' + kName(i) + '</b> : ' + (votes[i] ? 'démonter' : 'regarder')).join(' · ') + '.' + (tied ? ' Égalité : le Chef tranche.' : '') + '</p>';
      if (win === 0) { const d = m.door, pos = m.pos, facts = []; if (d.y !== pos.y) facts.push('La Porte est plus ' + (d.y < pos.y ? 'haut' : 'bas') + ' que cette case.'); if (d.x !== pos.x) facts.push('La Porte est plus à ' + (d.x < pos.x ? 'gauche' : 'droite') + ' que cette case.'); facts.push('La Porte se trouve dans la région « ' + REGIONS[d.region].name + ' ».'); const f = mPick(facts); m.note = 'Vu dans la Longue-Vue au pas ' + m.steps + ', et c\'est sûr : ' + f; out += '<p><b>Vous regardez.</b> ' + f + '</p><p>C\'est vrai, et tout le monde l\'a vu.</p>'; pulse = 1; }
      else { G.party.forEach((q, i) => { if (i === G.me) return; const d = Bot.pickReward(rollOffers(q.cls, G.rng, 1, 'p' + i), q.deck, i === G.traitor, G.rng); if (d) q.deck.push(mk(d.id)); }); out += '<p><b>Vous la démontez.</b> Des lentilles, du laiton, de quoi faire. Chacun choisit une carte.</p>'; }
      p.innerHTML = out + '<button class="ghost" id="next">Continuer</button>'; p.querySelector('#next').onclick = async () => { ov.remove(); if (win === 1) await pickSouvenir('Les pièces de la Longue-Vue', 'Choisis une carte.', 1); res(); };
    };
    [['Regarder dedans', 'Une chose vraie sur la Porte, dite à tous.'], ['La démonter', 'Une carte peu commune ou mieux pour chacun.']].forEach((o, k) => { const b = el('button', 'pick opt', '<b>' + o[0] + '</b><small>' + o[1] + '</small>'); b.onclick = () => cast(k); p.querySelector('.picks').append(b); });
  });
}
// Le faux Christ cosmique : un témoin de plus, qui n'est pas un joueur, et qui se trompe une fois sur deux.
async function christ(R) {
  const m = G.map, truth = mDoorDist(), ok = G.rng.next(2) === 0, val = ok ? truth : (truth - 2 >= 1 && G.rng.next(2) ? truth - 2 : truth + 2);
  m.ann.push({ x: m.pos.x, y: m.pos.y, by: -2, val, step: m.steps, sure: false, epoch: m.moved }); healAll(6);
  if (!ok) G.secrets.push('Le Christ cosmique s\'est trompé au pas ' + m.steps + ' : il a juré ' + val + ', c\'était ' + truth + '.');
  setTimeout(drawChrist, 30);
  await mInfo('Le Christ cosmique', '<canvas id="christcv" class="christcv" width="220" height="280"></canvas><p class="clue">' + R + '. Une silhouette en poncho, pieds nus, une flûte de Pan autour du cou. Le crâne nu qui brille, et de longs cheveux qui tombent tout autour jusqu\'aux épaules. On ne voit pas bien quelle bête c\'est. Il vous attendait. Il attend tout le monde. Il dit qu\'il est le Grand Monarque, que c\'est écrit, qu\'il a un garage à soucoupes sous une montagne et que l\'énergie, là, vous la sentez ?</p><p>Il pose une patte sur chacun de vous : <b>tout le monde récupère 6 PV</b>. Puis il ferme les yeux, joue trois notes fausses, et jure sur le cosmos :</p><p class="lantern"><b>' + val + '</b> pas</p><p>« La Porte. Je l\'ai vue en vision. » Son chiffre est noté sur la carte, en doré. <b>Il a raison une fois sur deux</b>, et il y croit toujours.</p>' + (G.iAmPossessed ? '<p class="poss">Tu connais la vraie distance : ' + truth + ' pas. ' + (ok ? 'Il a raison. Fais-le passer pour un fou.' : 'Il se trompe. Défends-le.') + '</p>' : ''), 'Le remercier quand même');
  m.note = 'Le Christ cosmique jure que Melchisédech est à <b>' + val + ' pas</b>. Il a raison une fois sur deux.';
}
function drawChrist() {
  const cv = document.getElementById('christcv'); if (!cv) return; const x = cv.getContext('2d'), W = 220, H = 280, ink = '#15120f';
  x.fillStyle = '#f1e2a6'; x.fillRect(0, 0, W, H); x.strokeStyle = ink; x.lineWidth = 5; x.strokeRect(4, 4, W - 8, H - 8); x.lineWidth = 1.5; x.strokeRect(12, 12, W - 24, H - 24);
  // l'auréole : un cercle d'étoiles et une soucoupe
  x.strokeStyle = '#d19a12'; x.lineWidth = 3; x.beginPath(); x.arc(110, 104, 74, Math.PI * 1.08, Math.PI * 1.92); x.stroke();
  x.fillStyle = '#c43a1c'; for (let i = 0; i < 9; i++) { const a = Math.PI * (1.1 + i * .1), px = 110 + Math.cos(a) * 86, py = 104 + Math.sin(a) * 86; x.beginPath(); for (let k = 0; k < 8; k++) { const r = k % 2 ? 2 : 6, b = k * Math.PI / 4; x.lineTo(px + Math.cos(b) * r, py + Math.sin(b) * r); } x.fill(); }
  x.fillStyle = ink; x.beginPath(); x.ellipse(176, 40, 16, 5, -.2, 0, 7); x.fill(); x.beginPath(); x.arc(175, 37, 6, Math.PI, 0); x.fill();
  // le poncho
  x.fillStyle = ink; x.beginPath(); x.moveTo(20, 268); x.lineTo(52, 196); x.quadraticCurveTo(110, 168, 168, 196); x.lineTo(200, 268); x.closePath(); x.fill();
  x.strokeStyle = '#f1e2a6'; x.lineWidth = 3; x.beginPath(); for (let i = 0; i <= 12; i++) x.lineTo(34 + i * 12.6, 236 + (i % 2 ? -9 : 9)); x.stroke();
  x.strokeStyle = '#c43a1c'; x.beginPath(); for (let i = 0; i <= 12; i++) x.lineTo(34 + i * 12.6, 252 + (i % 2 ? -7 : 7)); x.stroke();
  // les longs cheveux, derrière
  x.fillStyle = ink; x.beginPath(); x.moveTo(62, 100); x.bezierCurveTo(40, 120, 44, 170, 34, 214); x.bezierCurveTo(60, 222, 76, 206, 84, 186); x.lineTo(136, 186); x.bezierCurveTo(144, 206, 160, 222, 186, 214); x.bezierCurveTo(176, 170, 180, 120, 158, 100); x.closePath(); x.fill();
  // la tête et le crâne dégarni
  x.fillStyle = '#8a7358'; x.beginPath(); x.ellipse(110, 112, 43, 56, 0, 0, 7); x.fill(); x.fillRect(96, 160, 28, 30);
  // les cheveux qui repartent des tempes, le dessus reste nu
  x.fillStyle = ink; x.beginPath(); x.moveTo(69, 92); x.bezierCurveTo(58, 104, 60, 150, 70, 178); x.bezierCurveTo(78, 150, 76, 118, 80, 96); x.closePath(); x.fill();
  x.beginPath(); x.moveTo(151, 92); x.bezierCurveTo(162, 104, 160, 150, 150, 178); x.bezierCurveTo(142, 150, 144, 118, 140, 96); x.closePath(); x.fill();
  x.strokeStyle = '#f4ecd8'; x.lineWidth = 4; x.lineCap = 'round'; x.beginPath(); x.arc(110, 112, 46, Math.PI * 1.3, Math.PI * 1.48); x.stroke(); x.beginPath(); x.arc(110, 112, 46, Math.PI * 1.54, Math.PI * 1.58); x.stroke();
  // les yeux fermés, le sourire de celui qui sait
  x.strokeStyle = ink; x.lineWidth = 2.5; x.beginPath(); x.arc(94, 112, 7, .15 * Math.PI, .85 * Math.PI); x.stroke(); x.beginPath(); x.arc(126, 112, 7, .15 * Math.PI, .85 * Math.PI); x.stroke(); x.beginPath(); x.arc(110, 136, 12, .2 * Math.PI, .8 * Math.PI); x.stroke();
  // la flûte de Pan
  for (let i = 0; i < 6; i++) { x.fillStyle = '#f4ecd8'; x.strokeStyle = ink; x.lineWidth = 1.5; x.fillRect(86 + i * 8, 196, 7, 34 - i * 4); x.strokeRect(86 + i * 8, 196, 7, 34 - i * 4); }
  x.fillStyle = '#c43a1c'; x.fillRect(84, 202, 52, 4);
}
// Le Bras droit : très rare. La table donne le bras d'un joueur, ou refuse. Sans bras : pas d'énergie un tour sur deux,
// jusqu'à ce que la table marche sur la Repousse, une case qui apparaît alors quelque part. Le possédé sait où.
function brasDroit(R) {
  return new Promise(res => {
    const m = G.map, names = [0, 1, 2, 3].map(kN), [ov, p] = overlay('<h2>Le Bras droit</h2><p class="clue">' + R + '. Un ange sans visage, une nappe blanche, un plateau vide. Il attend. Sur le plateau, gravé : « À SA DROITE ». Il ne veut pas un bras. Il veut le droit.</p><p><b>Vote à main levée.</b> Si la table donne le bras d\'un joueur, <b>chacun reçoit une relique et améliore deux cartes</b>. Celui qui a donné son bras n\'a <b>aucune énergie un tour sur deux</b>, jusqu\'à la fin. Sa carte est arrachée à l\'épaule.</p><p>Quelque part sur la carte, une case fera repousser ce bras. La table ne saura pas où. Le possédé, si.</p>' + (G.iAmPossessed ? '<p class="poss">Fais donner le bras du plus fort. Ensuite, tiens-les loin de la Repousse.</p>' : '') + '<div class="picks"></div><button class="ghost" id="skip">Refuser : on ne donne rien</button>');
    const cast = async mine => {
      const votes = [0, 1, 2, 3].map(i => { if (i === G.me) return mine; if (i === G.traitor) return mPick([0, 1, 2, 3].filter(j => j !== i)); let b = -1, bs = 1.4; for (let j = 0; j < 4; j++) { if (j === i) continue; const s = G.susp[j] + G.rng.next(10) / 10; if (s > bs) { bs = s; b = j; } } return b < 0 && G.rng.next(100) < 45 ? mPick([0, 1, 2, 3].filter(j => j !== i)) : b; });
      const tally = [0, 0, 0, 0, 0]; votes.forEach(v => tally[v < 0 ? 4 : v]++); const max = Math.max(...tally), tied = [0, 1, 2, 3, 4].filter(i => tally[i] === max), w = tied.length === 1 ? tied[0] : (CZ().chief >= 0 && tied.includes(votes[CZ().chief] < 0 ? 4 : votes[CZ().chief]) ? (votes[CZ().chief] < 0 ? 4 : votes[CZ().chief]) : mPick(tied));
      let out = '<h2>Le Bras droit</h2><p>' + [0, 1, 2, 3].map(i => '<b>' + kName(i) + '</b> : ' + (votes[i] < 0 ? 'refuse' : 'le bras de ' + names[votes[i]])).join(' · ') + '.' + (tied.length > 1 ? ' Égalité : ' + (CZ().chief >= 0 ? 'le Chef tranche.' : 'la courte paille.') : '') + '</p>';
      if (w === 4) { out += '<p><b>La table refuse.</b> L\'ange replie sa nappe. Il n\'a pas l\'air déçu. Il n\'a pas l\'air.</p>'; p.innerHTML = out + '<button class="ghost" id="next">Continuer</button>'; p.querySelector('#next').onclick = () => { ov.remove(); res(); }; return; }
      const q = G.party[w]; q.lostArm = true; G.history.push(names[w] + ' a donné son bras droit au pas ' + m.steps + '.'); dark = 1.3; shake(true);
      const spots = mCells().filter(c => !c.done && !c.seen && ['combat', 'event', 'nuee'].includes(c.type) && mD(c, m.pos) >= 3 && mD(c, m.pos) <= 6), to = spots.length ? mPick(spots) : null; if (to) { to.type = 'repousse'; to.enc = null; }
      upgradeBots(); upgradeBots();
      out += '<p><b>' + kName(w) + ' pose son bras droit sur le plateau.</b> Ça ne fait pas mal. C\'est ça qui fait peur. ' + (w === G.me ? 'Tu n\'auras' : 'Il n\'aura') + ' aucune énergie un tour sur deux.</p><p>Chacun reçoit une relique et améliore deux cartes.</p><p class="clue">Quelque part sur la carte, quelque chose s\'est mis à pousser.</p>';
      p.innerHTML = out + '<button class="ghost" id="next">Continuer</button>';
      p.querySelector('#next').onclick = async () => { ov.remove(); await new Promise(r2 => { const [o2, p2] = overlay(''); chestScreen(o2, p2, '<h2>Ce que l\'ange laisse</h2>', r2); }); for (let k = 0; k < 2; k++) await pickUpgrade('Le Bras droit', 'Choisis une de tes cartes à améliorer (' + (k + 1) + ' sur 2).'); m.note = names[w] + ' n\'a plus de bras droit. <b>Une case de la carte le fera repousser</b> : la table ne sait pas laquelle.'; res(); };
    };
    heroPicks(p, cast); p.querySelector('#skip').onclick = () => cast(-1);
  });
}
async function repousse(R) {
  const i = G.party.findIndex(q => q.lostArm);
  if (i < 0) return mInfo('La Repousse', '<p class="clue">' + R + '. Un pot de terre, vide. Rien n\'y pousse plus.</p>');
  G.party[i].lostArm = false; G.history.push(kN(i) + ' a retrouvé son bras au pas ' + G.map.steps + '.'); pulse = 1.4; SFX.win();
  await mInfo('La Repousse', '<p class="clue">' + R + '. Un pot de terre. Dedans, cinq doigts qui dépassent, comme des asperges. Ils bougent quand on approche.</p><p><b>' + kName(i) + ' retrouve son bras droit.</b> Il est un peu plus neuf que l\'autre. Sa carte est recollée, et il a de nouveau son énergie à chaque tour.</p>');
}
// Le Sacre : la table renforce UN héros. Si c'est le possédé, tout est perdu pour elle au combat final.
function sacre(R) {
  return new Promise(res => {
    const names = [0, 1, 2, 3].map(kN), [ov, p] = overlay('<h2>Le Sacre</h2><p class="clue">' + R + '. Une petite couronne en carton doré, posée sur un tabouret. Une seule.</p><p><b>Vote à main levée.</b> Celui que la table couronne gagne <b>12 PV max</b>, se soigne en entier, et améliore <b>ses deux meilleures cartes</b>. Un seul héros. Si vous couronnez le possédé, tout cela se retournera contre vous devant la Porte.</p>' + (G.iAmPossessed ? '<p class="poss">Fais-toi couronner.</p>' : '') + '<div class="picks"></div>');
    const cast = mine => {
      const votes = [0, 1, 2, 3].map(i => { if (i === G.me) return mine; if (i === G.traitor) return i; let b = 0, bs = 1e9; for (let j = 0; j < 4; j++) { const s = G.susp[j] + G.rng.next(20) / 10 - (j === i ? .5 : 0); if (s < bs) { bs = s; b = j; } } return b; });
      const tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++); const max = Math.max(...tally), tied = [0, 1, 2, 3].filter(i => tally[i] === max), win = tieBreak(tied, votes), q = G.party[win];
      q.max += 12; q.hp = q.max; let ups = 0; for (const cd of q.deck.filter(c => !c.up && c.def.kind !== 'Malediction').sort((a, b) => (b.def.rarity !== 'Depart') - (a.def.rarity !== 'Depart'))) { if (ups >= 2) break; cd.up = true; ups++; }
      G.history.push(names[win] + ' a été couronné au Sacre.'); pulse = 1.2; SFX.win();
      p.innerHTML = '<h2>Le Sacre</h2><p>' + [0, 1, 2, 3].map(i => '<b>' + kName(i) + '</b> couronne ' + names[votes[i]]).join(' · ') + '.' + tieText() + '</p><p><b>' + kName(win) + ' porte la couronne.</b> +12 PV max, soigné en entier, deux cartes améliorées.</p><p class="clue">Elle lui va. C\'est ce qui inquiète.</p><button class="ghost" id="next">Continuer</button>'; p.querySelector('#next').onclick = () => { ov.remove(); res(); };
    };
    heroPicks(p, cast);
  });
}

// ---------- après un combat, la Porte, la Nuit ----------
async function carteAfterCombat() {
  const m = G.map, c = m.stage.cell; c.done = true;
  if (c.type === 'gardien') {
    await conseil(); m.since = 0; const truth = mDoorDist();
    m.ann.push({ x: m.pos.x, y: m.pos.y, by: -1, val: truth, step: m.steps, sure: true, epoch: m.moved }); mSusp();
    await mInfo('Ce que le Gardien savait', '<p class="clue">En tombant, il a regardé dans une direction. Vous avez compté.</p><p><b>Melchisédech est à ' + truth + ' pas d\'ici.</b> Celui-là, tout le monde l\'a vu : c\'est le seul chiffre sûr. Comparez-le aux annonces des Chefs.</p>');
    G.run.dime++; G.run.gauge++; await lantern(CZ().chief);
  }
  return carteTurn();
}
async function doorFound() {
  const m = G.map; m.stage = { final: true, label: 'La Porte' };
  await mInfo('La Porte', '<p class="clue">Une porte de service, peinte de la couleur du mur. Dessous, de la lumière, et l\'odeur de la pluie sur de la terre. Devant, une chaise haute.</p><p>Vous l\'avez trouvée en <b>' + m.steps + ' pas</b>. Melchisédech a ' + (MAPK.finalStepHp * m.steps + m.bonusHp) + ' % de PV en plus (' + MAPK.finalStepHp + ' % par pas' + (m.bonusHp ? ', et ' + m.bonusHp + ' % pris aux Autels' : '') + ').</p>', 'S\'avancer');
  m.bonusHp += MAPK.finalStepHp * m.steps; return toFinal();
}
async function nightFalls() {
  const m = G.map; m.stage = { final: true, label: 'La Nuit' }; dark = 1.5; shake(true);
  await mInfo('La Nuit tombe', '<p class="clue">Seize pas. Quelqu\'un éteint. Vous n\'avez pas trouvé la Porte : c\'est elle qui vient. On entend une chaise haute qu\'on traîne.</p><p>Melchisédech vient vous chercher lui-même, avec <b>' + (MAPK.finalStepHp * m.steps + m.bonusHp + MAPK.nightHp) + ' % de PV en plus</b>.</p>', 'Faire face');
  m.bonusHp += MAPK.finalStepHp * m.steps + MAPK.nightHp; return toFinal();
}
async function toFinal() {
  if (G.iAmPossessed) await dimeShop(null, true, 'La Dîme que tu as gardée devient la force de Melchisédech : paie tes Sceaux maintenant.'); else Run.botBuy(G.run, G.rng);
  startCombat();
}

// ---------- départ ----------
function discordGate() { return mInfo('Avant de jouer', '<p class="discord"><b>Ce jeu se joue en vocal.</b></p><p>On y ment, on s\'y accuse, on y vote à voix haute. Sans la voix des autres, il ne se passe rien.</p><p>Le jeu n\'a pas encore son propre vocal : <b>rejoins tes amis dans un salon vocal Discord avant de lancer la partie.</b></p>', 'Nous sommes en vocal'); }
async function carteStart() {
  G.map = genMap(); mReveal(); CZ();
  if (G.iAmPossessed) await mInfo('Tu es le possédé', '<p class="poss">Melchisédech parle par ta bouche. <b>Tu connais toute la carte</b> : la Porte, les Autels cachés, chaque case, même celles que la table n\'a pas encore retournées. Fais perdre du temps à la table, mène-la sur de fausses pistes, et garde de la Dîme pour le combat final : c\'est toi qui tiendras Melchisédech.</p>');
  await election(true); carteTurn();
}
