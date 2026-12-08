// ---------- L'enquête : procès-verbaux, pistes, épingles, épreuves, Veillée, registre, dépositions (porté de Prototype/Rules/Flow/ArcanaGame.Clues.cs) ----------
// Tout ce qui est ici se joue avant le tribunal. Rien ne désigne le possédé d'un coup : des fiches privées, parfois retouchées, et ce que chacun veut bien en dire.
const IK = { painPrice: 5, maxPains: 3, troncHeal: 12, ropeAll: 12, ropeThief: 25, ropeHurt: 6, sown: 3, maxBons: 2 };
function K() { if (!G.k || G.k.run !== G.run) G.k = { run: G.run, dmg: [0, 0, 0, 0], fights: [], pins: [-1, -1, -1, -1], said: [], turn: G.rng.next(4), gold: [30, 30, 30, 30], bons: [0, 0, 0, 0], fiches: [[], [], [], []], night: 0, seals: 0, register: null }; return G.k; }
const kName = i => DATA.classes[G.party[i].cls].name + (i === G.me ? ' (toi)' : ''), kN = i => DATA.classes[G.party[i].cls].name;
function crumb() { /* les miettes ont disparu le 8 décembre : Loïc ne les trouvait pas claires */ }
// ----- Les pistes -----
// Après chaque combat gagné : un procès-verbal public, et une piste vraie glissée à un seul joueur. Elle dit où le possédé n'est pas dans ce procès-verbal.
const STATS = [['dégâts', 'porté le plus de dégâts', 'porté le moins de dégâts'], ['cartes jouées', 'joué le plus de cartes', 'joué le moins de cartes'], ['PV perdus', 'perdu le plus de PV', 'perdu le moins de PV']];
function pisteCleared(f, stat, form) {
  if (!f) return null; const v = f.s[stat], o = [0, 1, 2, 3].sort((a, b) => v[b] - v[a]);
  if (form === 0) return v[o[0]] > v[o[1]] ? [o[0]] : null; if (form === 1) return v[o[3]] < v[o[2]] ? [o[3]] : null;
  if (form === 2) return v[o[1]] > v[o[2]] ? [o[2], o[3]].sort() : null; return v[o[2]] < v[o[1]] ? [o[0], o[1]].sort() : null;
}
// toutes les pistes qu'on peut écrire sur un combat ; truth : 1 seulement les vraies, -1 seulement celles qui écartent le possédé, 0 toutes
function pistesOf(f, truth, who) {
  const out = []; for (let st = 0; st < STATS.length; st++) for (let fo = 0; fo < 4; fo++) { const cl = pisteCleared(f, st, fo); if (!cl) continue; const hit = cl.includes(G.traitor); if ((truth === 1 && hit) || (truth === -1 && !hit)) continue; if (truth === 1 && who !== G.traitor && cl.every(i => i === who)) continue; out.push({ kind: 3, stat: st, form: fo, fight: f.n, cl, w: fo < 2 ? 2 : 1 }); }
  return out;
}
function drawPiste(list) { if (!list.length) return null; let r = G.rng.next(list.reduce((a, x) => a + x.w, 0)), i = 0; while (r >= list[i].w) { r -= list[i].w; i++; } return list[i]; }
function pisteText(f) {
  const head = 'Combat n° ' + f.fight + ' : ';
  if (f.form < 2) return head + 'le possédé n\'est pas celui qui a ' + STATS[f.stat][f.form === 0 ? 1 : 2] + '.';
  return head + 'le possédé est l\'un des deux qui ont ' + STATS[f.stat][f.form === 2 ? 1 : 2] + '.';
}
const clearedBy = f => f.kind === 3 ? f.cl : f.kind === 1 ? (f.ans === 0 ? [f.a, f.b] : [0, 1, 2, 3].filter(i => i !== f.a && i !== f.b)) : [];
function pvHtml(f) { return '<table class="pv"><tr><th>Combat n° ' + f.n + '</th>' + STATS.map(x => '<th>' + x[0] + '</th>').join('') + '</tr>' + [0, 1, 2, 3].map(i => '<tr><td>' + kName(i) + '</td>' + STATS.map((x, st) => '<td>' + f.s[st][i] + '</td>').join('') + '</tr>').join('') + '</table>'; }
// le tableau d'enquête : ce que mon carnet écarte, ce qui s'est dit, qui soupçonne qui
function boardHtml() {
  const k = K(); k.notes = k.notes || [false, false, false, false];
  return '<table class="pv board"><tr><th>Joueur</th><th>Ta note</th><th>Soupçonné par</th></tr>' + [0, 1, 2, 3].map(i => { const by = [0, 1, 2, 3].filter(j => k.pins[j] === i);
    return '<tr' + (i === G.me ? ' class="me"' : '') + '><td>' + kName(i) + '</td><td>' + (i === G.me ? '·' : '<button class="note' + (k.notes[i] ? ' on' : '') + '" data-note="' + i + '">' + (k.notes[i] ? 'écarté' : 'à noter') + '</button>') + '</td><td>' + (by.length ? by.map(kN).join(', ') : 'personne') + '</td></tr>'; }).join('') + '</table>';
}
function wireNotes(p) { p.querySelectorAll('[data-note]').forEach(b => { b.onclick = () => { const k = K(), i = +b.dataset.note; k.notes[i] = !k.notes[i]; b.classList.toggle('on', k.notes[i]); b.textContent = k.notes[i] ? 'écarté' : 'à noter'; }; }); }
// les robots épinglent : un loyal celui que son carnet et ce qui s'est dit désignent nettement ; le possédé suit la meute
function botPins() {
  const k = K();
  for (let i = 0; i < 4; i++) { if (i === G.me) continue; const o = [0, 1, 2, 3].filter(j => j !== i);
    if (i === G.traitor) { const hot = o.map(j => [k.pins.filter((x, w) => x === j && w !== i).length, j]).sort((a, b) => b[0] - a[0])[0]; k.pins[i] = hot[0] > 0 ? hot[1] : k.fights.length < 2 ? -1 : o[(i + k.night) % 3]; continue; }
    const r = o.map(j => [clueScore(i, j, []), j]).sort((a, b) => b[0] - a[0]); k.pins[i] = r[0][0] >= 3 && r[0][0] - r[1][0] >= 1.5 ? r[0][1] : -1; }
}
function noteFight(c) {
  if (c.boss) return; const k = K(), st = G.stats || {};
  c.heroes.forEach((h, i) => { k.dmg[i] += (st.dmg || [])[i] || 0; k.gold[i] += 10; });
  k.fights.push({ n: k.fights.length + 1, s: [(st.dmg || [0, 0, 0, 0]).slice(), (st.cards || [0, 0, 0, 0]).slice(), c.heroes.map((h, i) => Math.max(0, G.party[i].hp - Math.max(0, h.hp)))], holder: -1 });
}
// l'écran d'après combat : procès-verbal, piste, ce que le porteur en dit, tableau, épingle
function enquete() {
  return new Promise(res => {
    const k = K(), f = k.fights[k.fights.length - 1], T = G.traitor, [ov, p] = overlay('');
    const most = Math.max(...[0, 1, 2, 3].map(i => k.pins.filter(x => x === i).length)), tops = [0, 1, 2, 3].filter(i => k.pins.filter(x => x === i).length === most), shun = most >= 2 && tops.length === 1 ? tops[0] : -1;
    let holder = k.turn % 4; if (holder === shun) holder = (holder + 1) % 4; k.turn = holder + 1;
    const piste = drawPiste(pistesOf(f, 1, holder)); if (piste) { f.holder = holder; piste.night = k.night; k.fiches[holder].push(piste); }
    const head = '<h2>L\'enquête</h2><p class="clue">Après chaque combat, la Taupe affiche le procès-verbal, et glisse une piste à un seul d\'entre vous. La piste dit toujours vrai. Celui qui la reçoit la répète... ou raconte autre chose.</p>' + pvHtml(f);
    // sous les portes : une fois sur deux la Taupe glisse une vraie piste à quelqu'un ; le possédé (robot) en glisse une fausse un combat sur deux
    k.shares = k.shares || [1, 1, 1, 1]; k.plants = k.plants || 0; const news = [];
    const slip = (to, x, from) => { if (!x) return; const c = Object.assign({}, x, { night: k.night }); if (from != null) c.from = from; else c.slipped = true; k.fiches[to].push(c); if (to === G.me) news.push(c); };
    if (!G.rng.next(2)) { let to = G.rng.next(4); if (to === f.holder) to = (to + 1) % 4; slip(to, drawPiste(pistesOf(f, 1, to))); }
    if (!G.iAmPossessed && (k.fights.length + 1 >> 1) > k.plants) { k.plants++; const o = [0, 1, 2, 3].filter(i => i !== T), lies = pistesOf(f, -1, T); slip(o[G.rng.next(3)], drawPiste(lies.length ? lies : pistesOf(f, 0, T))); }
    // les robots loyaux montrent parfois une piste sûre (une fois par chapitre)
    for (let i = 0; i < 4; i++) { if (i === G.me || i === T || !k.shares[i] || G.rng.next(3)) continue; const sure = k.fiches[i].filter(x => x.kind === 3 && !x.nightly && !x.slipped && x.from == null).pop(); if (!sure) continue; const o = [0, 1, 2, 3].filter(j => j !== i); k.shares[i]--; slip(o[G.rng.next(3)], sure, i); }
    const board = () => {
      botPins();
      p.innerHTML = '<h2>Le tableau d\'enquête</h2><p>Lis tes pistes contre les procès-verbaux, et note toi-même qui tu écartes (clique « à noter » : toi seul le vois). ' + (shun >= 0 ? '' : 'Celui que la table soupçonne le plus (deux épingles au moins) ne reçoit plus de piste.') + '</p>' + boardHtml() + k.fights.slice(-3).map(pvHtml).join('') + (k.said.length ? '<h3>Ce qui s\'est dit</h3><div class="fiches">' + k.said.slice(-4).map(x => ficheHtml(x.f, kName(x.who) + ' dit')).join('') + '</div>' : '') + (news.length ? '<h3>Du nouveau dans ton carnet</h3><p>Une fiche « sous la porte » vient de la Taupe... ou du possédé : elle peut être fausse. Une fiche « montrée par » un joueur est la copie exacte de la sienne.</p><div class="fiches">' + news.map(x => ficheHtml(x)).join('') + '</div>' : '') + carnetHtml() + '<div id="acts" class="picks small"></div><p><b>Épingle ton soupçon</b> (tout le monde le voit) :</p><div class="picks small" id="pins"></div>';
      const acts = p.querySelector('#acts'), mine = k.fiches[G.me];
      if (k.shares[G.me] > 0 && mine.length) { const b = el('button', 'pick opt', '<b>Montrer une fiche</b><small>Une fois par chapitre : un joueur reçoit la copie exacte d\'une de tes fiches. La table voit le geste, pas la fiche.</small>'); b.onclick = () => { p.innerHTML = '<h2>Montrer une fiche</h2><p>Laquelle ?</p><div class="fiches"></div><button class="ghost" id="back">Retour</button>'; p.querySelector('#back').onclick = board; mine.forEach(x => { const bt = el('button', 'fichebtn', ficheHtml(x)); bt.onclick = () => { p.innerHTML = '<h2>Montrer une fiche</h2><p>À qui ?</p><div class="picks"></div>'; pickOne(p, who => { k.shares[G.me]--; k.fiches[who].push(Object.assign({}, x, { from: x.from != null ? x.from : G.me })); board(); }); }; p.querySelector('.fiches').append(bt); }); }; acts.append(b); }
      if (G.iAmPossessed && (k.fights.length + 1 >> 1) > k.plants) { const b = el('button', 'pick opt', '<b>Glisser une fausse piste</b><small>Sous la porte d\'un joueur. Elle doit coller à un procès-verbal ; il ne saura pas d\'où elle vient.</small>'); b.onclick = () => { p.innerHTML = '<h2>Glisser une fausse piste</h2><p class="poss">Chez qui ?</p><div class="picks"></div>'; pickOne(p, who => { p.innerHTML = '<h2>Glisser une fausse piste</h2>' + k.fights.slice(-2).map(pvHtml).join('') + '<p class="poss">Laquelle ? Celles marquées « ment » t\'écartent, toi.</p><div class="fiches"></div>'; [].concat(...k.fights.slice(-2).map(fi => pistesOf(fi, 0, G.me))).forEach(x => { const bt = el('button', 'fichebtn', ficheHtml(x, x.cl.includes(G.me) ? 'ment' : 'dit vrai')); bt.onclick = () => { k.plants++; k.fiches[who].push(Object.assign({}, x, { night: k.night, slipped: true })); board(); }; p.querySelector('.fiches').append(bt); }); }); }; acts.append(b); }
      wireNotes(p); const box = p.querySelector('#pins'); [0, 1, 2, 3].filter(i => i !== G.me).forEach(i => { const b = el('button', 'pick opt' + (k.pins[G.me] === i ? ' on' : ''), '<b>' + kN(i) + '</b><small>' + (k.pins[G.me] === i ? 'déjà épinglé' : 'je le soupçonne') + '</small>'); b.onclick = () => { k.pins[G.me] = i; ov.remove(); res(); }; box.append(b); });
      const n = el('button', 'pick opt', '<b>Personne</b><small>je n\'épingle pas</small>'); n.onclick = () => { k.pins[G.me] = -1; ov.remove(); res(); }; box.append(n);
    };
    if (!piste) { p.innerHTML = head + '<p>La Taupe a balayé, et n\'a rien trouvé cette fois.</p><button class="ghost" id="next">Voir le tableau</button>'; p.querySelector('#next').onclick = board; return; }
    if (holder === G.me) {
      const lies = G.iAmPossessed ? pistesOf(f, 0, G.me).filter(x => x.cl.includes(G.me) || true).filter(x => !(x.stat === piste.stat && x.form === piste.form)) : [];
      p.innerHTML = head + '<p><b>La Taupe te glisse la piste, à toi.</b> Toute la table sait que tu l\'as. Elle seule est sûre : garde-la dans ton carnet.</p><div class="fiches">' + ficheHtml(piste) + '</div><p>Que dis-tu à la table ?</p><div class="picks small"></div>';
      const box = p.querySelector('.picks'), say = x => { if (x) k.said.push({ who: G.me, f: x }); board(); };
      const t = el('button', 'pick opt', '<b>La vérité</b><small>Je lis ma piste à voix haute.</small>'); t.onclick = () => say(piste);
      const z = el('button', 'pick opt', '<b>Me taire</b><small>Je la garde pour moi.</small>'); z.onclick = () => say(null); box.append(t, z);
      lies.slice(0, 3).forEach(x => { const b = el('button', 'pick opt', '<b>Mentir</b><small>' + pisteText(x) + '</small>'); b.onclick = () => say(x); box.append(b); });
      return;
    }
    // un robot la reçoit : un loyal la répète ; le possédé, une fois sur deux, en raconte une qui l'écarte lui-même (si le procès-verbal le permet)
    let told = piste; if (holder === T && G.rng.next(2)) { const self = pistesOf(f, -1, holder); if (self.length) told = drawPiste(self); }
    k.said.push({ who: holder, f: told });
    p.innerHTML = head + '<p><b>La Taupe glisse la piste à ' + kN(holder) + '.</b> Tu ne la vois pas. Voici ce qu\'il en dit à la table :</p><div class="fiches">' + ficheHtml(told, kName(holder) + ' dit') + '</div><p>Lis-la contre le procès-verbal pour trouver de qui elle parle. Ce qu\'il dit doit coller aux chiffres ; mais s\'il est possédé, il a pu choisir une autre phrase qui colle aussi.</p><button class="ghost" id="next">Voir le tableau</button>';
    p.querySelector('#next').onclick = board;
  });
}
function ficheText(f) {
  if (f.kind === 3) return pisteText(f);
  if (f.kind === 0) return f.ans === 2 ? 'Entre ' + kN(f.a) + ' et ' + kN(f.b) + ' : autant de miettes chez l\'un que chez l\'autre.' : 'Entre ' + kN(f.a) + ' et ' + kN(f.b) + ' : c\'est ' + kN(f.ans === 0 ? f.a : f.b) + ' qui a laissé le plus de miettes.';
  if (f.kind === 1) return f.ans === 1 ? kN(f.a) + ' ou ' + kN(f.b) + ' : l\'un des deux sent le pain.' : 'Ni ' + kN(f.a) + ' ni ' + kN(f.b) + ' ne sent le pain.';
  return 'Au Tronc, ' + kN(f.a) + ' a glissé ' + (f.ans === 0 ? 'sa patte vide' : f.ans + ' pain' + (f.ans > 1 ? 's' : '')) + '.';
}
const ficheTitle = f => ['La Pesée', 'Le Flair', 'Le Témoin', 'La Piste'][f.kind] + (f.nightly ? ' (de nuit)' : '') + (f.slipped ? ' (sous la porte)' : '');
const ficheHtml = (f, who) => '<div class="fiche k' + f.kind + (f.slipped ? ' slipped' : '') + '">' + (who == null && f.from != null ? '<span class="who">montrée par ' + kN(f.from) + '</span>' : '') + (who != null ? '<span class="who">' + who + '</span>' : '') + '<b>' + ficheTitle(f) + '</b><span>' + ficheText(f) + '</span></div>';
function heroPick(i, sub) { return el('button', 'pick', '<canvas width="168" height="168" data-hero="' + G.party[i].cls + '"></canvas><b>' + kName(i) + '</b><small>' + (sub || ROLE[G.party[i].cls]) + '</small>'); }
function bonLine() { const k = K(); return '<p class="bons">Bons pour la Taupe : ' + [0, 1, 2, 3].map(i => kN(i) + ' ' + k.bons[i]).join(' · ') + '.</p>'; }
function giveBon(i) { const k = K(); k.bons[i] = Math.min(IK.maxBons, k.bons[i] + 1); }
// choisir deux joueurs (allowMe : peut-on se compter dedans)
function pickTwo(p, allowMe, done) {
  const box = p.querySelector('.picks'); box.innerHTML = ''; const sel = [];
  G.party.forEach((q, i) => { if (!allowMe && i === G.me) return; const b = heroPick(i); b.onclick = () => { if (sel.includes(i)) { sel.splice(sel.indexOf(i), 1); b.classList.remove('on'); return; } sel.push(i); b.classList.add('on'); if (sel.length === 2) done(sel[0], sel[1]); }; box.append(b); });
}
function pickOne(p, done, sub) { const box = p.querySelector('.picks'); box.innerHTML = ''; G.party.forEach((q, i) => { if (i === G.me) return; const b = heroPick(i, sub); b.onclick = () => done(i); box.append(b); }); }

// ----- Les épreuves -----
function epreuve(id) { return id === 'tronc' ? tronc() : id === 'corde' ? corde() : SAC[id] ? sac(id) : question(); }
function tronc() {
  return new Promise(res => {
    const k = K(), goal = 6, max = Math.min(IK.maxPains, Math.floor(k.gold[G.me] / IK.painPrice)), left = (G.me + 1) % 4;
    const [ov, p] = overlay('<h2>Le Tronc</h2><p class="clue">Un tronc d\'église vissé au mur du couloir, fente vers le haut. Sur l\'étiquette, de la main de la Taupe : « Pour ceux qui restent. »</p><p><b>Épreuve, micros ouverts.</b> Chacun y glisse en secret de 0 à 3 pains (' + IK.painPrice + ' pièces le pain ; tu as ' + k.gold[G.me] + ' pièces). S\'il y en a <b>' + goal + ' ou plus</b>, toute la table récupère ' + IK.troncHeal + ' PV et le plus généreux gagne un <b>bon pour la Taupe</b> (une question de plus cette nuit). Sinon, tout est perdu et la Dîme monte. Tu verras la patte de ton voisin de gauche, ' + kN(left) + ', et de lui seul.</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Une patte vide, ton voisin de droite la verra. Mais un tronc qui échoue fait monter ta Dîme. Et un bon, pour toi, c\'est un tour de plus cette nuit.</p>' : '') + '<div class="picks"></div>');
    const cast = mine => {
      const give = G.party.map((q, i) => i === G.me ? mine : i === G.traitor ? (G.rng.next(2) ? 0 : 3) : (G.rng.next(6) ? 2 : 1));
      const total = give.reduce((a, b) => a + b, 0), top = Math.max(...give), ok = total >= goal; let out = '<h2>Le Tronc</h2><p>La Taupe secoue le tronc et compte au bruit : <b>' + total + ' pain' + (total > 1 ? 's' : '') + '</b> (il en fallait ' + goal + '). Elle ne dit pas qui a mis quoi.</p>';
      give.forEach((g, i) => { k.gold[i] -= g * IK.painPrice; if (g === 0) crumb(i, 1); k.fiches[i].push({ kind: 2, a: (i + 1) % 4, b: -1, ans: give[(i + 1) % 4], night: k.night + 1 }); });
      if (ok) { healAll(IK.troncHeal); const best = [0, 1, 2, 3].filter(i => give[i] === top); best.forEach(giveBon); out += '<p><b>Le pain est partagé.</b> Chacun récupère ' + IK.troncHeal + ' PV. ' + (best.length > 1 ? 'Les plus généreux' : 'Le plus généreux') + ' : ' + best.map(kName).join(', ') + '. Un bon pour la Taupe.</p>'; pulse = 1; }
      else { G.run.gauge++; G.run.dime++; out += '<p><b>Pas assez.</b> Le tronc garde tout, et la Dîme monte d\'un cran. Quelqu\'un a gardé ses pattes dans ses poches.</p>'; dark = .8; }
      out += '<div class="fiches">' + ficheHtml(k.fiches[G.me][k.fiches[G.me].length - 1]) + '</div><p>Toi seul as vu cette patte-là. Garde la fiche : tu pourras la déposer au tribunal. Ou en déposer une autre.</p>' + bonLine();
      p.innerHTML = out + '<button class="ghost" id="next">Continuer</button>'; p.querySelector('#next').onclick = () => { ov.remove(); renderDime(); res(); };
    };
    for (let n = 0; n <= IK.maxPains; n++) { const b = el('button', 'pick opt', '<b>' + (n ? n + ' pain' + (n > 1 ? 's' : '') : 'Rien') + '</b><small>' + (n ? n * IK.painPrice + ' pièces' : 'Tu gardes tout.') + '</small>'); b.disabled = n > max; b.onclick = () => cast(n); p.querySelector('.picks').append(b); }
  });
}
function corde() {
  return new Promise(res => {
    const k = K();
    const [ov, p] = overlay('<h2>La Corde</h2><p class="clue">Un puits dans la cour du Carole. Au fond, un sac. La Taupe tend une corde : « Il en faut deux. Attachés l\'un à l\'autre. Je ne regarderai pas. »</p><p><b>Épreuve, micros ouverts.</b> Désigne un joueur : les deux plus nommés descendent. Au fond, chacun choisit en secret. <b>Tenir</b> : si les deux tiennent, le sac remonte (' + IK.ropeAll + ' pièces pour chacun, un bon pour chacun des deux). <b>Lâcher</b> : le sac est pour toi seul (' + IK.ropeThief + ' pièces), la corde brûle les deux (' + IK.ropeHurt + ' PV), et la table ne saura pas lequel a lâché.</p><div class="picks"></div>');
    const down = mine => {
      const votes = G.party.map((q, i) => i === G.me ? mine : G.rng.next(4)), tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++);
      const two = [0, 1, 2, 3].sort((a, b) => tally[b] * 10 + G.rng.next(10) - tally[a] * 10 - G.rng.next(10)).slice(0, 2), mineIn = two.includes(G.me);
      const finish = myChoice => {
        const drop = two.map(i => i === G.me ? myChoice : i === G.traitor ? G.rng.next(2) === 0 : G.rng.next(8) === 0);
        let out = '<h2>La Corde</h2><p>' + kName(two[0]) + ' et ' + kName(two[1]) + ' sont descendus.</p>';
        if (!drop[0] && !drop[1]) { k.gold = k.gold.map(g => g + IK.ropeAll); two.forEach(giveBon); out += '<p><b>La corde a tenu.</b> Le sac remonte : ' + IK.ropeAll + ' pièces pour chacun, et un bon pour chacun des deux.</p>'; pulse = 1; }
        else {
          two.forEach((i, n) => { G.party[i].hp = Math.max(1, G.party[i].hp - IK.ropeHurt); if (drop[n]) crumb(i, 2); });
          if (drop[0] && drop[1]) { G.run.gauge++; G.run.dime++; out += '<p><b>Les deux ont lâché.</b> Le sac est resté au fond, et la Dîme monte d\'un cran.</p>'; }
          else { k.gold[two[drop[0] ? 0 : 1]] += IK.ropeThief; out += '<p><b>La corde a lâché d\'un côté.</b> Le sac n\'est pas remonté pour la table. Les deux reviennent les pattes brûlées (' + IK.ropeHurt + ' PV chacun). Chacun des deux sait ce qu\'il a fait. À eux de le dire.</p>'; }
          dark = .8;
        }
        if (mineIn) { const me = two.indexOf(G.me), o = drop[1 - me]; out += '<p class="clue">Toi seul le sais : ' + (drop[me] ? 'tu as lâché' + (o ? ', et l\'autre aussi.' : '. Le sac est à toi.') : o ? 'tu as tenu, et ' + kN(two[1 - me]) + ' a lâché. Par gourmandise, ou pour autre chose.' : 'tu as tenu, l\'autre aussi.') + '</p>'; }
        p.innerHTML = out + bonLine() + '<button class="ghost" id="next">Continuer</button>'; p.querySelector('#next').onclick = () => { ov.remove(); renderDime(); res(); };
      };
      if (!mineIn) return finish(false);
      p.innerHTML = '<h2>Au fond du puits</h2><p>Voix reçues : ' + [0, 1, 2, 3].map(i => kN(i) + ' ' + tally[i]).join(' · ') + '. Tu descends avec ' + kN(two.find(i => i !== G.me)) + '. Le sac est là. La corde aussi.</p>' + (G.iAmPossessed ? '<p class="poss">Si tu lâches, l\'autre ne pourra jamais prouver que c\'était toi.</p>' : '') + '<div class="picks"></div>';
      [['Tenir', 'Si l\'autre tient aussi, le sac remonte pour toute la table.', false], ['Lâcher', 'Le sac est pour toi seul. La corde brûle les deux.', true]].forEach(o => { const b = el('button', 'pick opt', '<b>' + o[0] + '</b><small>' + o[1] + '</small>'); b.onclick = () => finish(o[2]); p.querySelector('.picks').append(b); });
    };
    G.party.forEach((q, i) => { const b = heroPick(i); b.onclick = () => down(i); p.querySelector('.picks').append(b); });
  });
}
function question() {
  const k = K(), max = Math.max(...k.dmg), tops = [0, 1, 2, 3].filter(i => k.dmg[i] === max); if (max <= 0 || tops.length !== 1) return tronc();
  return new Promise(res => {
    const ans = tops[0], [ov, p] = overlay('<h2>La Question de la Taupe</h2><p class="clue">Elle ne voit rien, mais elle compte tout. Elle pose son balai et demande, sans se retourner :</p><p><b>« Qui a frappé les anges le plus fort depuis la dernière nuit au Carole ? »</b></p><p>Chacun écrit un nom en secret. Ceux qui ont le bon gagnent un bon pour la Taupe. Il fallait regarder jouer les autres.</p><div class="picks"></div>');
    G.party.forEach((q, i) => { const b = heroPick(i); b.onclick = () => {
      const right = [0, 1, 2, 3].filter(j => (j === G.me ? i : G.rng.next(10) < 5 ? ans : G.rng.next(4)) === ans); right.forEach(giveBon);
      p.innerHTML = '<h2>La Question de la Taupe</h2><p>La Taupe répond : <b>' + kName(ans) + '</b>. ' + [0, 1, 2, 3].sort((a, b) => k.dmg[b] - k.dmg[a]).map(j => kN(j) + ' ' + k.dmg[j]).join(' · ') + '.</p><p>' + (right.length ? 'Ils avaient regardé : ' + right.map(kName).join(', ') + '. Un bon pour la Taupe.' : 'Personne n\'avait regardé. Pas de bon.') + '</p>' + bonLine() + '<button class="ghost" id="next">Continuer</button>';
      p.querySelector('#next').onclick = () => { ov.remove(); res(); };
    }; p.querySelector('.picks').append(b); });
  });
}

// Les deux envoyés : chacun tire deux jetons (Pain ou Cendre) et en pose un. La table voit les jetons, pas les mains.
const SAC = {
  garde_manger: { title: 'Le Garde-Manger', place: 'Une porte de cave, deux serrures. Derrière, le garde-manger du Carole. La Taupe donne une clef à chacun des deux et retourne à son balai.', good: '15 pièces pour chacun', bad: 'un Membre fantôme (une carte qui ne sert à rien) dans le deck de chacun', curse: 'parasite' },
  consigne: { title: 'La Consigne', place: 'La consigne de l\'hôtel. Des valises que personne n\'est venu reprendre, chacune à l\'odeur d\'un autre animal.', good: 'une carte d\'une autre classe pour chacun', bad: 'un Stigmate (2 PV perdus quand il reste en main) dans le deck de chacun', curse: 'stigmate' },
  etabli: { title: 'L\'Établi', place: 'Un établi sous une bâche, des outils qui ne sont à personne.', good: 'une carte améliorée pour chacun', bad: 'un Stigmate (2 PV perdus quand il reste en main) dans le deck de chacun', curse: 'stigmate' }
};
function sac(id) {
  return new Promise(res => {
    const k = K(), S = SAC[id], tile = t => '<b>' + (t ? 'Pain' : 'Cendre') + '</b><small>' + (t ? S.good : S.bad) + '.</small>';
    const [ov, p] = overlay('<h2>' + S.title + '</h2><p class="clue">' + S.place + '</p><p><b>Épreuve à deux envoyés, micros ouverts.</b> Désigne un joueur : les deux plus nommés y vont. Chacun tire deux jetons d\'un sac, sans les montrer, et en pose un. <b>Chaque Pain posé</b> : ' + S.good + '. <b>Chaque Cendre posée</b> : ' + S.bad + '. La table verra les deux jetons posés, pas qui a posé lequel. Et celui qui ne tire que des Cendres n\'a pas le choix.</p><div class="picks"></div>');
    const go = mine => {
      const votes = G.party.map((q, i) => i === G.me ? mine : G.rng.next(4)), tally = [0, 0, 0, 0]; votes.forEach(v => tally[v]++);
      const two = [0, 1, 2, 3].sort((a, b) => tally[b] * 10 + G.rng.next(10) - tally[a] * 10 - G.rng.next(10)).slice(0, 2), hands = two.map(() => [G.rng.next(100) < 40 ? 0 : 1, G.rng.next(100) < 40 ? 0 : 1]), me = two.indexOf(G.me);
      const finish = async myTile => {
        const played = two.map((i, n) => { const h = hands[n]; if (i === G.me) return h[myTile]; const hasP = h.includes(1), hasA = h.includes(0); const t = i === G.traitor ? (hasA && (G.rng.next(3) || !hasP) ? 0 : 1) : (hasP ? 1 : 0); if (t === 0 && hasP) crumb(i, 2); return t; });
        if (me >= 0 && played[me] === 0 && hands[me].includes(1)) crumb(G.me, 2);
        const pains = played[0] + played[1], ashes = 2 - pains; let up = 0;
        for (let n = 0; n < pains; n++) { if (id === 'garde_manger') k.gold = k.gold.map(g => g + 15); else if (id === 'consigne') G.party.forEach((q, i) => { const o = CLASSES.filter(c => c !== q.cls), d = rollOffers(o[G.rng.next(3)], G.rng).find(x => !x.louche); if (d) q.deck.push(mk(d.id)); }); else { upgradeBots(); up++; } }
        for (let n = 0; n < ashes; n++) G.party.forEach(q => q.deck.push(mk(S.curse)));
        let out = '<h2>' + S.title + '</h2><p>' + kName(two[0]) + ' et ' + kName(two[1]) + ' y sont allés. Sur la table : <b>' + (pains === 2 ? 'deux Pains' : ashes === 2 ? 'deux Cendres' : 'un Pain et une Cendre') + '</b>.</p>' + (pains ? '<p>' + (pains === 2 ? 'Deux fois : ' : '') + S.good + '.</p>' : '') + (ashes ? '<p>' + (ashes === 2 ? 'Deux fois : ' : '') + S.bad + '.</p>' : '');
        out += '<p>' + (ashes === 0 ? 'Personne n\'a rien à expliquer.' : ashes === 2 ? 'Deux Cendres. Ou deux mauvais tirages. Chacun des deux sait ce qu\'il avait en main.' : 'L\'un des deux a posé la Cendre. Il n\'avait peut-être que ça. Chacun des deux sait ce qu\'il avait en main, et dira ce qu\'il voudra.') + '</p>';
        if (ashes) dark = .8; else pulse = 1;
        p.innerHTML = out + '<button class="ghost" id="next">Continuer</button>'; p.querySelector('#next').onclick = async () => { ov.remove(); for (let n = 0; n < up; n++) await pickUpgrade(S.title, 'Choisis une de tes cartes à améliorer.'); res(); };
      };
      if (me < 0) return finish(0);
      p.innerHTML = '<h2>' + S.title + '</h2><p>Voix reçues : ' + [0, 1, 2, 3].map(i => kN(i) + ' ' + tally[i]).join(' · ') + '. Tu y vas avec ' + kN(two[1 - me]) + '. Tu plonges la patte dans le sac et tu tires deux jetons. Pose-en un.</p>' + (hands[me].includes(1) ? '' : '<p class="clue">Deux Cendres. Tu n\'as pas le choix, et personne ne te croira.</p>') + (G.iAmPossessed ? '<p class="poss">La table verra la Cendre, pas ta main : tu pourras dire que tu n\'avais que ça.</p>' : '') + '<div class="picks"></div>';
      hands[me].forEach((t, n) => { const b = el('button', 'pick opt', tile(t)); b.onclick = () => finish(n); p.querySelector('.picks').append(b); });
    };
    G.party.forEach((q, i) => { const b = heroPick(i); b.onclick = () => go(i); p.querySelector('.picks').append(b); });
  });
}

// ----- La Veillée -----
function answer(asker, kind, a, b, lie) {
  const k = K();
  if (kind === 1) { const f = { kind, a, b, ans: ((a === G.traitor || b === G.traitor) !== lie) ? 1 : 0, night: k.night, nightly: true }; k.fiches[asker].push(f); return f; }
  // une piste de plus sur le combat n° a ; retouchée, elle écarte le possédé
  const order = k.fights.slice().sort((x, y) => (x.n === a ? -1 : y.n === a ? 1 : y.n - x.n)), has = x => k.fiches[asker].some(f => f.kind === 3 && f.fight === x.fight && f.stat === x.stat && f.form === x.form);
  for (const lying of lie ? [true, false] : [false]) for (const fi of order) { const x = drawPiste(pistesOf(fi, lying ? -1 : 1, asker).filter(y => !has(y))); if (x) { x.night = k.night; x.nightly = true; x.lied = lying; k.fiches[asker].push(x); return x; } }
  return null;
}
function carnetHtml() { const f = K().fiches[G.me]; return f.length ? '<h3>Ton carnet</h3><div class="fiches">' + f.map(x => ficheHtml(x)).join('') + '</div>' : ''; }
function veillee(toTribunal = true) {
  return new Promise(res => {
    const k = K(), asks = [], tricks = [], [ov, p] = overlay(''); let flairs = k.bons[G.me], nTricks = G.iAmPossessed ? 1 + k.bons[G.me] : 0;
    const morning = () => {
      k.night++; const retouched = new Set(), T = G.traitor;
      if (!G.iAmPossessed) { const others = [0, 1, 2, 3].filter(i => i !== T); for (let n = 0; n < 1 + k.bons[T]; n++) tricks.push([2, others[G.rng.next(3)]]); }
      for (const [t, who] of tricks) retouched.add(who);
      k.bons[T] = 0; let ink = false; const mine = [];
      for (let i = 0; i < 4; i++) {
        const lie = retouched.has(i), others = [0, 1, 2, 3].filter(j => j !== i), list = i === G.me ? asks : i === T ? [] : (k.fights.length ? [[0, k.fights[G.rng.next(k.fights.length)].n, -1]] : []).concat(k.bons[i] > 0 ? [[1, others[0], others[1 + G.rng.next(2)]]] : []);
        for (const [kind, a, b] of list) { const f = answer(i, kind, a, b, lie); if (!f) continue; ink = ink || (kind === 1 ? lie : !!f.lied); if (i === G.me) mine.push(f); }
        if (i !== T) k.bons[i] = Math.max(0, k.bons[i] - list.filter(x => x[0] === 1).length);
      }
      k.register = { ink }; k.shares = [1, 1, 1, 1];
      p.innerHTML = '<h2>Au matin</h2><p class="clue">Sous ta porte, glissé pendant la nuit. Personne d\'autre ne le lit.</p><div class="fiches">' + (mine.length ? mine.map(f => ficheHtml(f)).join('') : '<p>Tu n\'as rien demandé. La Taupe ne t\'a rien glissé.</p>') + '</div><h3>Le registre de la Taupe</h3><p>Affiché dans le hall, pour tout le monde :</p><ul class="reveal">' + [0, 1, 2, 3].map(i => '<li>' + kName(i) + ' : ' + k.dmg[i] + ' dégâts aux anges' + (G.louche[i] ? ', ' + G.louche[i] + ' carte' + (G.louche[i] > 1 ? 's' : '') + ' louche' + (G.louche[i] > 1 ? 's' : '') : '') + '.</li>').join('') + (ink ? '<li><b>Il y a de l\'encre fraîche sur une fiche</b> : cette nuit, le possédé a retouché les fiches de quelqu\'un. Une fiche « de nuit », quelque part, ment. Les pistes d\'après combat, elles, restent sûres.</li>' : '') + '</ul><button class="ghost" id="next">' + (toTribunal ? 'Descendre au tribunal' : 'Reprendre la route') + '</button>';
      p.querySelector('#next').onclick = () => { if (!toTribunal) afterVerdict(false); ov.remove(); res(); };
    };
    const step = () => {
      const head = '<h2>La Veillée</h2><p class="clue">La nuit, au Carole, les couloirs craquent. La Taupe est à son comptoir. Chacun lui demande une piste de plus sur un combat de son choix, et un Flair par bon.</p>';
      if (nTricks > tricks.length) {
        p.innerHTML = head + '<p class="poss"><b>Tu es le possédé : ton tour de la nuit' + (nTricks > 1 ? ' (' + (tricks.length + 1) + ' sur ' + nTricks + ')' : '') + '.</b> Retouche les fiches d\'un joueur : cette nuit, sa piste t\'écartera, toi. La table saura qu\'une fiche a été retouchée, pas laquelle. Chez qui ?</p><div class="picks"></div>';
        pickOne(p, who => { tricks.push([2, who]); step(); });
        return;
      }
      if (!asks.some(a => a[0] === 0) && k.fights.length) {
        p.innerHTML = head + '<p><b>Une piste de plus (gratuite).</b> Choisis un combat : la Taupe te glisse une nouvelle piste sur celui-là. Attention : une piste de nuit peut avoir été retouchée par le possédé.</p>' + k.fights.slice(-4).map(pvHtml).join('') + '<div class="picks small"></div>';
        k.fights.slice(-4).forEach(f => { const b = el('button', 'pick opt', '<b>Combat n° ' + f.n + '</b><small>une piste sur ce combat</small>'); b.onclick = () => { asks.push([0, f.n, -1]); step(); }; p.querySelector('.picks').append(b); });
        return;
      }
      if (!G.iAmPossessed && flairs > 0) {
        p.innerHTML = head + '<p><b>Le Flair (' + flairs + ' bon' + (flairs > 1 ? 's' : '') + ').</b> Choisis deux autres joueurs : la Taupe te dira si l\'un des deux sent le pain. Elle ne dira pas lequel.</p><div class="picks"></div>';
        return pickTwo(p, false, (a, b) => { flairs--; asks.push([1, a, b]); step(); });
      }
      morning();
    };
    step();
  });
}

// ----- Les dépositions -----
function weigh(f, c) { if (f.kind === 3) return f.cl.includes(c) ? -3 : 1; const inP = f.a === c || f.b === c; if (f.kind === 1) return f.ans === 1 ? (inP ? 2 : -3) : (inP ? -3 : 1.5); if (f.kind === 0) return f.ans === 2 || !inP ? 0 : ((f.ans === 0 ? f.a : f.b) === c ? 1 : -1); return f.a === c && f.ans === 0 ? 1 : 0; }
// ce que le robot « i » pense de « c », avec ses fiches (elles comptent double) et les dépositions des autres
function clueScore(i, c, depo) { const k = K(); let s = 0; for (const f of k.fiches[i]) s += (f.slipped ? .7 : f.nightly ? 1 : 2.5) * weigh(f, c); depo.forEach((f, d) => { if (f && d !== i && d !== c) s += weigh(f, c); }); for (const x of k.said) if (x.who !== i && x.who !== c) s += .8 * weigh(x.f, c); return s; }
function depositions() {
  return new Promise(res => {
    const k = K(), mine = k.fiches[G.me];
    const reveal = my => {
      const depo = G.party.map((q, i) => { if (i === G.me) return my; const o = [0, 1, 2, 3].filter(j => j !== i);
        if (i === G.traitor) { if (!G.rng.next(4)) return null; const self = [].concat(...k.fights.map(fi => pistesOf(fi, -1, i))); if (self.length && G.rng.next(2)) return drawPiste(self); const a = o[G.rng.next(3)], b = o.filter(j => j !== a)[G.rng.next(2)]; return { kind: 1, a, b, ans: 1 }; }
        const best = k.fiches[i].slice().sort((x, y) => (y.kind === 1 ? 100 : y.kind === 3 ? 80 : y.kind === 2 && y.ans === 0 ? 50 : 0) + y.night - (x.kind === 1 ? 100 : x.kind === 3 ? 80 : x.kind === 2 && x.ans === 0 ? 50 : 0) - x.night)[0]; return best || null; });
      ov.remove(); res(depo);
    };
    const [ov, p] = overlay('');
    const home = () => {
      p.innerHTML = '<h2>Les dépositions</h2><p class="clue">Avant le vote, chacun pose une fiche sur la table du petit-déjeuner, face cachée. On les retourne toutes ensemble.</p><p>Pose une de tes fiches, telle quelle. Ou écris-en une toi-même : sur la table, rien ne distingue une vraie d\'une fausse. Ou ne pose rien.</p><div class="fiches"></div><div class="picks"></div>';
      const box = p.querySelector('.fiches'); mine.forEach(f => { const b = el('button', 'fichebtn', ficheHtml(f)); b.onclick = () => reveal(f); box.append(b); }); if (!mine.length) box.innerHTML = '<p>Ton carnet est vide.</p>';
      const w = el('button', 'pick opt', '<b>Écrire une fiche</b><small>Elle dira ce que tu veux.</small>'); w.onclick = forge; const n = el('button', 'pick opt', '<b>Rien à déclarer</b><small>Tu gardes ce que tu sais.</small>'); n.onclick = () => reveal(null); p.querySelector('.picks').append(w, n);
    };
    const forge = () => {
      p.innerHTML = '<h2>Écrire une fiche</h2><p>Quel genre ?</p><div class="picks"></div><button class="ghost" id="back">Retour</button>'; p.querySelector('#back').onclick = home;
      const fl = el('button', 'pick opt', '<b>Le Flair</b><small>Deux autres joueurs, et « l\'un des deux sent le pain » ou « ni l\'un ni l\'autre ».</small>');
      fl.onclick = () => { p.innerHTML = '<h2>Le Flair</h2><p>Sur quels deux joueurs ?</p><div class="picks"></div>'; pickTwo(p, false, (a, b2) => { p.innerHTML = '<h2>Le Flair</h2><p>Et que dit-elle ?</p><div class="fiches"></div>'; [1, 0].forEach(ans => { const f = { kind: 1, a, b: b2, ans, night: k.night }, bt = el('button', 'fichebtn', ficheHtml(f)); bt.onclick = () => reveal(f); p.querySelector('.fiches').append(bt); }); }); };
      p.querySelector('.picks').append(fl);
      k.fights.slice(-3).forEach(fi => { const b = el('button', 'pick opt', '<b>Une piste, combat n° ' + fi.n + '</b><small>N\'importe quelle phrase qui colle au procès-verbal.</small>'); b.onclick = () => { p.innerHTML = '<h2>Une piste, combat n° ' + fi.n + '</h2>' + pvHtml(fi) + '<p>Laquelle ?</p><div class="fiches"></div>'; pistesOf(fi, 0, G.me).forEach(x => { x.night = k.night; const bt = el('button', 'fichebtn', ficheHtml(x)); bt.onclick = () => reveal(x); p.querySelector('.fiches').append(bt); }); }; p.querySelector('.picks').append(b); });
    };
    home();
  });
}
function depoHtml(depo) { return '<h3>Les fiches retournées</h3><div class="fiches">' + depo.map((f, i) => f ? ficheHtml(f, kName(i)) : '<div class="fiche none"><span class="who">' + kName(i) + '</span><b>Rien à déclarer</b></div>').join('') + '</div>' + (K().register && K().register.ink ? '<p><b>Encre fraîche :</b> une fiche de cette nuit a été retouchée. Et celui qui est possédé a pu écrire la sienne.</p>' : '<p>Trois de ces fiches viennent de la Taupe. Celui qui est possédé a pu écrire la sienne.</p>'); }
function afterVerdict(exorcised) { const k = K(); k.dmg = [0, 0, 0, 0]; k.register = null; if (exorcised) { k.fiches = [[], [], [], []]; k.pins = [-1, -1, -1, -1]; k.said = []; k.notes = [false, false, false, false]; } }
// Raccourci de l'écran-titre : essayer les indices sans jouer les combats. On invente deux combats plausibles, puis on joue tout ce qui précède un tribunal.
async function cluesShortcut() {
  const k = K(), r = G.rng; $('#stageLabel').textContent = 'Le Carole Hotel';
  G.party.forEach(q => { q.hp = Math.floor(q.max * .7); }); k.gold = k.gold.map(g => g + 20);
  // deux combats inventés : le premier a déjà donné sa piste à un robot, le second se joue sous tes yeux
  for (let n = 0; n < 2; n++) { const d = [0, 1, 2, 3].map(() => 30 + r.next(60)); k.dmg = k.dmg.map((x, i) => x + d[i]); G.stats = { dmg: k.dmg.slice() }; k.fights.push({ n: n + 1, s: [d, [0, 1, 2, 3].map(() => 6 + r.next(9)), [0, 1, 2, 3].map(() => r.next(22))], holder: -1 });
    if (n === 0) { const h = [0, 1, 2, 3].filter(i => i !== G.me)[r.next(3)], x = drawPiste(pistesOf(k.fights[0], 1, h)); if (x) { x.night = 0; k.fights[0].holder = h; k.fiches[h].push(x); k.said.push({ who: h, f: x }); k.turn = G.me; } } }
  await enquete();
  await epreuve('garde_manger'); await epreuve('question'); await epreuve('corde'); await epreuve('tronc'); await veillee(); await tribunal(false);
  G.party.forEach(q => { q.hp = q.max; });
}
