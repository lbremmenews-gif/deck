// ---------- Le Conseil (porté de Prototype/Rules/Flow/ArcanaGame.Council.cs) ----------
// Après chaque gardien vaincu, avant le Carole Hotel : le Bilan, le Chef, les Atouts, la Réquisition, le Soupçon.
// Tout y est public, sauf deux choses : l'Atout que le possédé a piégé, et la Dîme qu'il touche quand la table surveille le mauvais joueur.
const CZK = { slacker: 3, pinsToWatch: 2, minDeck: 6 };
const CZ_STATS = [['dmg', 'dégâts'], ['help', 'aide donnée'], ['hurt', 'PV perdus'], ['idle', 'énergie laissée'], ['cards', 'cartes jouées']];
const zero4 = () => [0, 0, 0, 0];
function CZ() { if (!G.cz || G.cz.run !== G.run) { const pool = DATA.atouts.slice(); for (let i = pool.length - 1; i > 0; i--) { const j = G.rng.next(i + 1); [pool[i], pool[j]] = [pool[j], pool[i]]; } G.cz = { run: G.run, n: 0, chief: -1, watched: -1, pool, t: { dmg: zero4(), help: zero4(), hurt: zero4(), idle: zero4(), cards: zero4() }, tie: '' }; } return G.cz; }
function noteConseil(c) { if (c.boss) return; const z = CZ(), st = G.stats || {}; c.heroes.forEach((h, i) => { z.t.dmg[i] += (st.dmg || [])[i] || 0; z.t.cards[i] += (st.cards || [])[i] || 0; z.t.help[i] += h.help || 0; z.t.idle[i] += h.idle || 0; z.t.hurt[i] += Math.max(0, G.party[i].hp - Math.max(0, h.hp)); }); }
// le Chef tranche les égalités des votes publics (Fez, Tour de Garde, Reliquaire, et tous ceux du Conseil)
function tieBreak(tied, votes) { const z = CZ(); z.tie = ''; if (tied.length < 2) return tied[0]; if (z.chief >= 0 && tied.includes(votes[z.chief])) { z.tie = 'chef'; return votes[z.chief]; } z.tie = 'paille'; return tied[G.rng.next(tied.length)]; }
function tieText() { const z = CZ(); return z.tie === 'chef' ? ' Égalité : le Chef (' + kN(z.chief) + ') tranche.' : z.tie === 'paille' ? ' Égalité : la courte paille a tranché.' : ''; }
const czSusp = (i, j) => clueScore(i, j, []) + G.susp[j] * .5;
const czRank = c => ({ Depart: 0, Commune: 1, PeuCommune: 2, Rare: 3, Legendaire: 4, Mythique: 5, Atout: 4 })[c.def.rarity] || 0;
const czTakeable = (owner, c) => c.def.kind !== 'Malediction' && c.def.rarity !== 'Interdit' && G.party[owner].deck.length > CZK.minDeck;
const czTidy = t => t.replace(/(^|[\s>])à (<b>)?Le /g, '$1au $2').replace(/(^|[\s>])de (<b>)?Le /g, '$1du $2').replace(/(^|[\s>])À (<b>)?Le /g, '$1Au $2');
const czRule = t => '<div class="regle"><b>La règle.</b> ' + t + '</div>';
const czSteps = k => '<ol class="czsteps">' + ['Le Bilan', 'Le Chef', 'Les Atouts', 'La Réquisition', 'Le Soupçon'].map((s, i) => '<li class="' + (i === k ? 'on' : i < k ? 'done' : '') + '">' + s + '</li>').join('') + '</ol>';
const czVotes = (votes, verb) => '<ul class="czvotes">' + votes.map((v, i) => '<li><b>' + kName(i) + '</b> ' + (v < 0 ? 'ne désigne personne' : verb + ' <b>' + kName(v) + '</b>') + '</li>').join('') + '</ul>';
function czCard(id, up) { const d = DATA.cards[id]; return '<div class="card k' + d.kind + ' atout">' + cardHtml(d, d.cost, G.c.describe({ def: d, up: !!up, bonus: 0, kept: 0 }), up) + '</div>'; }
function czTitles(z) {
  const solo = (a, min) => { const m = Math.max(...a); return m >= min && a.filter(x => x === m).length === 1 ? a.indexOf(m) : -1; };
  return { heavy: solo(z.t.dmg, 1), kind: solo(z.t.help, 1), slack: solo(z.t.idle, CZK.slacker) };
}
// un vote public pour un joueur : chacun désigne un AUTRE joueur. Rend [élu, votes].
function czElect(mine, allowed, botChoice) {
  const z = CZ(), votes = G.party.map((q, i) => i === G.me ? mine : botChoice(i, allowed.filter(j => j !== i)));
  const tally = zero4(); votes.forEach(v => { if (v >= 0) tally[v]++; }); const max = Math.max(...tally), tied = [0, 1, 2, 3].filter(i => tally[i] === max && allowed.includes(i));
  return [tieBreak(tied, votes), votes, tally];
}
const czPick = (list, score) => list.length ? list.map(j => [score(j) + G.rng.next(100) / 200, j]).sort((a, b) => b[0] - a[0])[0][1] : -1;

async function conseil() {
  const z = CZ(), k = K(), T = () => G.traitor, lines = []; z.n++;
  const ask = build => new Promise(res => { const [ov, p] = overlay(''); p.classList.add('conseil'); build(p, v => { ov.remove(); res(v); }); });
  const next = (p, done, label) => { const b = el('button', 'ghost', label || 'Continuer'); b.id = 'next'; b.onclick = () => done(); p.append(b); };
  const heroBtn = (i, sub) => el('button', 'pick', '<canvas width="168" height="168" data-hero="' + G.party[i].cls + '"></canvas><b>' + kN(i) + '</b><small>' + sub + '</small>');
  const head = (st, title, flavor) => czSteps(st) + '<h2>' + title + '</h2>' + (flavor ? '<p class="clue">' + flavor + '</p>' : '');

  // ----- 0. Le Bilan -----
  const ti = czTitles(z);
  if (ti.heavy >= 0) k.gold[ti.heavy] += B.titleGold; if (ti.kind >= 0) k.gold[ti.kind] += B.titleGold;
  await ask((p, done) => {
    const best = a => { const m = Math.max(...a); return a.map(x => x === m && m > 0); };
    const marks = CZ_STATS.map(s => best(z.t[s[0]]));
    const title = (w, name, why, effect) => '<div class="cztitle' + (w < 0 ? ' none' : '') + '"><span>' + name + '</span><b>' + (w < 0 ? 'personne' : kName(w)) + '</b><small>' + (w < 0 ? 'Égalité, ou rien à signaler.' : why + ' ' + effect) + '</small></div>';
    p.innerHTML = czTidy(head(0, 'Le Conseil : le Bilan', 'Le gardien est tombé. Avant de pousser la porte du Carole Hotel, la table s\'assoit par terre et fait ses comptes. Tout le monde parle. Personne n\'est obligé de dire vrai.') + czRule('Voici ce que chacun a fait depuis le dernier Conseil. Trois titres sont remis d\'office. Ensuite la table vote, à main levée : un <b>Chef</b>, puis deux cartes rares à <b>donner</b>, puis un joueur à <b>surveiller</b>.')
      + '<table class="pv"><tr><th>Ce chapitre</th>' + CZ_STATS.map(s => '<th>' + s[1] + '</th>').join('') + '</tr>' + [0, 1, 2, 3].map(i => '<tr' + (i === G.me ? ' class="me"' : '') + '><td>' + kName(i) + '</td>' + CZ_STATS.map((s, c) => '<td>' + (marks[c][i] ? '<b>' + z.t[s[0]][i] + '</b>' : z.t[s[0]][i]) + '</td>').join('') + '</tr>').join('') + '</table>'
      + '<div class="cztitles">' + title(ti.heavy, 'La Main lourde', 'Le plus de dégâts.', '+' + B.titleGold + ' pièces.') + title(ti.kind, 'La Bonne Âme', 'Le plus d\'Armure et de soins donnés aux autres.', '+' + B.titleGold + ' pièces.') + title(ti.slack, 'Le Tire-au-flanc', 'Le plus d\'énergie laissée sans la jouer.', 'Il ne peut pas être élu Chef à ce Conseil.') + '</div>');
    next(p, done, 'Vu');
  });
  [['heavy', 'La Main lourde'], ['kind', 'La Bonne Âme'], ['slack', 'Le Tire-au-flanc']].forEach(x => { if (ti[x[0]] >= 0) lines.push(x[1] + ' : ' + kN(ti[x[0]]) + '.'); });

  // ----- 1. Le Chef -----
  const worth = j => (z.t.dmg[j] + z.t.help[j]) / 40;
  const cands = [0, 1, 2, 3].filter(i => i !== ti.slack), old = z.chief;
  const [chief, cv, ct] = await ask((p, done) => {
    p.innerHTML = czTidy(head(1, 'Le Conseil : le Chef', 'Il faut quelqu\'un pour trancher. Ce n\'est pas forcément le plus fort. C\'est celui à qui la table veut bien tourner le dos.') + czRule('Chacun lève la patte pour un <b>autre</b> joueur. Le Chef le reste jusqu\'au prochain Conseil. Il a deux pouvoirs : <b>il tranche toutes les égalités</b> des votes publics, et il a droit à <b>une Réquisition</b> : prendre une carte dans le jeu d\'un joueur pour la donner à un autre.' + (ti.slack >= 0 ? ' ' + kN(ti.slack) + ', Tire-au-flanc, ne peut pas être élu.' : '')) + (G.iAmPossessed ? '<p class="poss">Si tu es élu, la Réquisition est à toi : tu pourras retirer sa meilleure carte à quelqu\'un, « pour le bien de la table ».</p>' : '') + '<p><b>Pour qui lèves-tu la patte ?</b></p><div class="picks"></div>');
    cands.filter(i => i !== G.me).forEach(i => { const b = heroBtn(i, z.t.dmg[i] + ' dégâts · ' + z.t.help[i] + ' d\'aide' + (i === old ? ' · Chef sortant' : '')); b.onclick = () => done(czElect(i, cands, (bot, opts) => bot === T() ? opts[G.rng.next(opts.length)] : czPick(opts, j => worth(j) - czSusp(bot, j) * 2))); p.querySelector('.picks').append(b); });
  });
  z.chief = chief;
  await ask((p, done) => {
    p.innerHTML = czTidy(head(1, 'Le Chef : ' + kName(chief)) + czVotes(cv, 'lève la patte pour') + '<p>Voix : ' + [0, 1, 2, 3].map(i => kN(i) + ' ' + ct[i]).join(' · ') + '.' + tieText() + '</p><p><b>' + (chief === G.me ? 'Tu es le Chef.' : kN(chief) + ' est le Chef.') + '</b> Jusqu\'au prochain Conseil, ' + (chief === G.me ? 'tu tranches' : 'il tranche') + ' les égalités, et la Réquisition est à ' + (chief === G.me ? 'toi' : 'lui') + '.</p>');
    next(p, done);
  });
  lines.push(czTidy('Chef : ' + kN(chief) + '.'));

  // ----- 2. Les Atouts -----
  const offer = []; while (offer.length < B.atoutsPerCouncil && z.pool.length) offer.push(z.pool.shift());
  let trap = -1;
  if (G.iAmPossessed && G.run.dime >= B.trapCost) trap = await ask((p, done) => {
    p.innerHTML = czTidy(head(2, 'Les Atouts : ton piège') + '<p class="poss"><b>Toi seul vois cet écran.</b> Pour ' + B.trapCost + ' Dîme, tu peux piéger un des deux Atouts avant qu\'il soit donné. La première fois qu\'il sera joué, il ne fera rien et chaque héros perdra ' + B.trapHpLoss + ' PV. Personne ne saura lequel, ni que tu l\'as fait... jusqu\'à ce qu\'il saute. Ta bourse : ' + G.run.dime + ' Dîme.</p><div class="picks"></div>');
    offer.forEach((id, i) => { const b = el('button', 'pick cardpick', czCard(id) + '<span class="rar">Piéger celui-ci (' + B.trapCost + ' Dîme)</span>'); b.onclick = () => { G.run.dime -= B.trapCost; renderDime(); done(i); }; p.querySelector('.picks').append(b); });
    const n = el('button', 'pick opt', '<b>Ne rien piéger</b><small>Je garde ma Dîme.</small>'); n.onclick = () => done(-1); p.querySelector('.picks').append(n);
  });
  else if (!G.iAmPossessed && G.run.dime >= B.trapCost && G.rng.next(2)) { trap = G.rng.next(offer.length); G.run.dime -= B.trapCost; }
  const got = [];
  for (let a = 0; a < offer.length; a++) {
    const id = offer[a], d = DATA.cards[id], elig = [0, 1, 2, 3].filter(i => !got.includes(i));
    const [w, av, at] = await ask((p, done) => {
      p.innerHTML = czTidy(head(2, 'Le Conseil : les Atouts (' + (a + 1) + ' sur ' + offer.length + ')', a === 0 ? 'Le gardien gardait ça. Ce ne sont les cartes d\'aucun de vous quatre : ce sont des Atouts.' : '') + czRule('Un Atout n\'appartient à aucune classe et change la façon de jouer de toute la table. La table le <b>donne</b> à un joueur : chacun vote pour un <b>autre</b> que lui. Personne n\'en reçoit deux au même Conseil. Égalité : le Chef tranche. <b>Attention : au combat final, le possédé quitte la table. Tout ce qui est dans son jeu est perdu.</b>') + (G.iAmPossessed && trap === a ? '<p class="poss">C\'est celui que tu as piégé.</p>' : '') + '<div class="czatout">' + czCard(id) + '<div><p><b>À qui la table donne-t-elle « ' + d.name + ' » ?</b></p><div class="picks small"></div></div></div>');
      elig.filter(i => i !== G.me).forEach(i => { const b = heroBtn(i, G.party[i].deck.length + ' cartes · ' + G.party[i].hp + ' PV'); b.onclick = () => done(czElect(i, elig, (bot, opts) => bot === T() ? opts[G.rng.next(opts.length)] : czPick(opts, j => worth(j) * .5 - czSusp(bot, j) * 2))); p.querySelector('.picks').append(b); });
    });
    got.push(w); const inst = mk(id); if (trap === a) inst.trapped = true; G.party[w].deck.push(inst);
    await ask((p, done) => {
      p.innerHTML = czTidy(head(2, '« ' + d.name + ' » va à ' + kName(w)) + czVotes(av, 'donne à') + '<p>Voix : ' + [0, 1, 2, 3].map(i => kN(i) + ' ' + at[i]).join(' · ') + '.' + tieText() + '</p><p><b>' + (w === G.me ? 'L\'Atout entre dans ton jeu.' : 'L\'Atout entre dans le jeu de ' + kN(w) + '.') + '</b> ' + (w === G.me ? 'Tu le piocheras comme tes autres cartes.' : 'À lui de montrer ce qu\'il en fait.') + '</p>' + (G.iAmPossessed && trap === a ? '<p class="poss">Il est piégé. ' + (w === G.me ? 'Tu peux le jouer au pire moment, et t\'en étonner.' : 'Attends qu\'il le joue.') + '</p>' : ''));
      next(p, done);
    });
    lines.push(czTidy('« ' + d.name + ' » donné à ' + kN(w) + '.'));
  }

  // ----- 3. La Réquisition -----
  const others = [0, 1, 2, 3].filter(i => i !== chief);
  let req = null;
  if (chief === G.me) req = await ask((p, done) => {
    let sel = null;
    const draw = () => {
      p.innerHTML = czTidy(head(3, 'Le Conseil : la Réquisition', 'Les trois autres posent leur jeu à plat devant toi. Tu peux te servir. Une fois.') + czRule('Toi seul agis. Tu peux prendre <b>une</b> carte dans le jeu d\'un joueur et la donner à un <b>autre</b> joueur. Jamais dans ton jeu, jamais pour toi. Pas de Malédiction, pas de souvenir interdit, et un jeu garde toujours plus de ' + CZK.minDeck + ' cartes. Toute la table voit ce que tu fais. Tu peux aussi ne rien prendre.') + (G.iAmPossessed ? '<p class="poss">Retire sa meilleure carte à celui qui porte la table, et donne-la à quelqu\'un qui n\'en fera rien. Trouve une bonne raison à dire à voix haute.</p>' : ''));
      others.forEach(o => { const row = el('div', 'czdeck', '<b>' + kN(o) + '</b><small>' + G.party[o].deck.length + ' cartes</small>'); G.party[o].deck.slice().sort((x, y) => czRank(y) - czRank(x)).forEach(c => { const hid = c.def.rarity === 'Interdit', b = el('button', 'czchip r' + c.def.rarity + (sel && sel.c === c ? ' on' : ''), hid ? 'carte face cachée' : c.def.name + (c.up ? '+' : '')); b.title = hid ? 'Un souvenir interdit : on ne le prend pas.' : G.c.describe(c); b.disabled = !czTakeable(o, c); b.onclick = () => { sel = { from: o, c }; draw(); }; row.append(b); }); p.append(row); });
      if (sel) p.append(el('p', 'czsel', '<b>' + sel.c.def.name + (sel.c.up ? '+' : '') + '</b> (' + KIND[sel.c.def.kind].toLowerCase() + ', coût ' + sel.c.def.cost + ') : ' + G.c.describe(sel.c)));
      const foot = el('div', 'picks small');
      if (sel) others.filter(o => o !== sel.from).forEach(o => { const b = el('button', 'pick opt', czTidy('<b>Donner à ' + kN(o) + '</b><small>« ' + sel.c.def.name + (sel.c.up ? '+' : '') + ' », prise à ' + kN(sel.from) + '</small>')); b.onclick = () => done({ from: sel.from, to: o, c: sel.c }); foot.append(b); });
      else foot.append(el('p', null, 'Clique une carte pour la choisir.'));
      const n = el('button', 'pick opt', '<b>Ne rien prendre</b><small>Je laisse les jeux comme ils sont.</small>'); n.id = 'skip'; n.onclick = () => done(null); foot.append(n); p.append(foot);
    };
    draw();
  });
  else {
    const bestOf = o => G.party[o].deck.filter(c => czTakeable(o, c)).sort((x, y) => czRank(y) - czRank(x) || (y.up ? 1 : 0) - (x.up ? 1 : 0))[0];
    if (chief === T()) { if (G.rng.next(3) < 2) { const from = others[G.rng.next(others.length)], c = bestOf(from), to = others.filter(o => o !== from)[G.rng.next(2)]; if (c) req = { from, to, c }; } }
    else { const r = others.map(j => [czSusp(chief, j), j]).sort((x, y) => y[0] - x[0]); if (r[0][0] >= 3 && r[0][0] - r[1][0] >= 1.5) { const from = r[0][1], c = bestOf(from), to = r[r.length - 1][1]; if (c) req = { from, to, c }; } }
  }
  if (req) { const dk = G.party[req.from].deck, i = dk.indexOf(req.c); if (i >= 0) { dk.splice(i, 1); G.party[req.to].deck.push(req.c); } else req = null; }
  const reqName = req ? '« ' + req.c.def.name + (req.c.up ? '+' : '') + ' »' : '';
  if (chief !== G.me) await ask((p, done) => {
    p.innerHTML = czTidy(head(3, 'Le Conseil : la Réquisition', 'Chacun pose son jeu à plat. ' + kN(chief) + ' passe derrière vous, les mains dans le dos.') + czRule('Le Chef peut prendre <b>une</b> carte dans le jeu d\'un joueur et la donner à un <b>autre</b> joueur, jamais à lui-même. Toute la table le voit faire.')
      + (req ? '<div class="czatout">' + czCard(req.c.def.id, req.c.up) + '<div><p><b>' + kN(chief) + ' prend ' + reqName + ' à ' + kName(req.from) + ' et la donne à ' + kName(req.to) + '.</b></p><p>' + (req.from === G.me ? 'Elle n\'est plus dans ton jeu. Demande-lui pourquoi, à voix haute.' : req.to === G.me ? 'Elle est dans ton jeu, maintenant. Quelqu\'un va t\'en vouloir.' : 'Un Chef honnête retire une bonne carte à celui qu\'il croit possédé. Un Chef possédé fait exactement le même geste.') + '</p></div></div>' : '<p><b>' + kN(chief) + ' ne prend rien.</b> Les jeux restent comme ils sont.</p>'));
    next(p, done);
  });
  lines.push(czTidy(req ? 'Réquisition : ' + kN(chief) + ' prend ' + reqName + ' à ' + kN(req.from) + ' pour ' + kN(req.to) + '.' : 'Réquisition : ' + kN(chief) + ' ne prend rien.'));

  // ----- 4. Le Soupçon -----
  const mine = await ask((p, done) => {
    p.innerHTML = czTidy(head(4, 'Le Conseil : le Soupçon', 'Dernière question avant l\'hôtel. La Taupe tient une boîte d\'épingles.') + czRule('Chacun épingle un joueur, ou personne. Celui qui reçoit le plus d\'épingles, <b>avec au moins ' + CZK.pinsToWatch + '</b>, passe <b>sous surveillance</b> jusqu\'au prochain Conseil : en combat, toute la table voit sa main. Égalité : l\'épingle du Chef l\'emporte. <b>Si la table ne surveille pas le possédé, il touche ' + B.councilDime + ' Dîme en secret.</b>') + (G.iAmPossessed ? '<p class="poss">Fais surveiller quelqu\'un d\'autre que toi, ou personne : tu touches ' + B.councilDime + ' Dîme.</p>' : '') + '<p><b>Qui épingles-tu ?</b></p><div class="picks small"></div>');
    [0, 1, 2, 3].filter(i => i !== G.me).forEach(i => { const b = el('button', 'pick opt', '<b>' + kN(i) + '</b><small>' + (k.pins[G.me] === i ? 'déjà épinglé par toi' : 'je le soupçonne') + '</small>'); b.onclick = () => done(i); p.querySelector('.picks').append(b); });
    const n = el('button', 'pick opt', '<b>Personne</b><small>je n\'épingle pas</small>'); n.id = 'skip'; n.onclick = () => done(-1); p.querySelector('.picks').append(n);
  });
  k.pins[G.me] = mine; botPins();
  const pc = zero4(); k.pins.forEach(v => { if (v >= 0) pc[v]++; }); const pm = Math.max(...pc), tops = [0, 1, 2, 3].filter(i => pc[i] === pm);
  z.watched = pm < CZK.pinsToWatch ? -1 : tops.length === 1 ? tops[0] : z.chief >= 0 && tops.includes(k.pins[z.chief]) ? k.pins[z.chief] : -1;
  const paid = z.watched !== T(); if (paid) G.run.dime += B.councilDime;
  lines.push(czTidy(z.watched >= 0 ? 'Sous surveillance : ' + kN(z.watched) + '.' : 'Personne sous surveillance.'));
  await ask((p, done) => {
    p.innerHTML = czTidy(head(5, 'Le Conseil est levé') + czVotes(k.pins, 'épingle') + '<p><b>' + (z.watched < 0 ? 'Personne ne passe sous surveillance.' : z.watched === G.me ? 'Tu passes sous surveillance.' : kN(z.watched) + ' passe sous surveillance.') + '</b> ' + (z.watched < 0 ? (pm >= CZK.pinsToWatch ? 'Égalité, et le Chef n\'a épinglé aucun des deux.' : 'Il fallait au moins ' + CZK.pinsToWatch + ' épingles sur le même joueur.') : 'Jusqu\'au prochain Conseil, toute la table voit ' + (z.watched === G.me ? 'ta' : 'sa') + ' main en combat.') + '</p>'
      + (G.iAmPossessed ? '<p class="poss">' + (paid ? 'Ils ne te surveillent pas : +' + B.councilDime + ' Dîme dans ta bourse. La jauge publique ne bouge pas.' : 'Ils te surveillent. Pas de Dîme, et ta main se joue à découvert.') + '</p>' : '')
      + '<h3>Ce que ce Conseil a décidé</h3><ul class="czvotes">' + lines.map(l => '<li>' + l + '</li>').join('') + '</ul>');
    next(p, done, 'Pousser la porte du Carole Hotel');
  });
  G.history.push('Conseil n° ' + z.n + ' : ' + lines.slice(-4).join(' '));
  z.t = { dmg: zero4(), help: zero4(), hurt: zero4(), idle: zero4(), cards: zero4() }; renderDime();
}

// Essayer le Conseil tout de suite : un chapitre inventé, puis un combat pour jouer son Atout.
async function conseilShortcut() {
  const z = CZ(), k = K(), r = G.rng; $('#stageLabel').textContent = 'Le Conseil';
  G.party.forEach((q, i) => { q.hp = Math.floor(q.max * .8); for (const id of DATA.classes[q.cls].loot.filter(x => (RANK[DATA.cards[x].rarity] || 0) >= 2).slice(i, i + 3)) q.deck.push(mk(id)); });
  CZ_STATS.forEach(s => { z.t[s[0]] = [0, 1, 2, 3].map(() => s[0] === 'dmg' ? 80 + r.next(90) : s[0] === 'help' ? r.next(40) : s[0] === 'hurt' ? 10 + r.next(30) : s[0] === 'idle' ? r.next(6) : 18 + r.next(14)); });
  G.run.dime = Math.max(G.run.dime, 2); G.run.gauge = Math.max(G.run.gauge, 2); renderDime();
  await conseil();
  // l'Atout reçu (ou donné) arrive vite en main : il est mis en haut des jeux
  G.czTop = true;
}
