// ---------- Les indices : épreuves, miettes, Veillée, registre, dépositions (porté de Prototype/Rules/Flow/ArcanaGame.Clues.cs) ----------
// Tout ce qui est ici se joue avant le tribunal. Rien ne désigne le possédé d'un coup : des fiches privées, parfois retouchées, et ce que chacun veut bien en dire.
const IK = { painPrice: 5, maxPains: 3, troncHeal: 12, ropeAll: 12, ropeThief: 25, ropeHurt: 6, sown: 3, maxBons: 2 };
function K() { if (!G.k || G.k.run !== G.run) G.k = { run: G.run, crumbs: [0, 0, 0, 0], dmg: [0, 0, 0, 0], gold: [30, 30, 30, 30], bons: [0, 0, 0, 0], fiches: [[], [], [], []], night: 0, seals: 0, register: null }; return G.k; }
const kName = i => DATA.classes[G.party[i].cls].name + (i === G.me ? ' (toi)' : ''), kN = i => DATA.classes[G.party[i].cls].name;
function crumb(i, n) { const k = K(); if (i >= 0) k.crumbs[i] = Math.max(0, k.crumbs[i] + n); }
// après chaque combat gagné : ce que chacun a laissé derrière lui
function noteFight(c) {
  if (c.boss) return; const k = K(), seen = new Set();
  for (const id of c.louche) if (!seen.has(id)) { seen.add(id); crumb(id, 1); }
  c.heroes.forEach((h, i) => { k.dmg[i] += G.stats.dmg[i] || 0; k.gold[i] += 10; if (i === G.traitor) crumb(i, Math.min(2, Math.max(0, B.voiceCharges - h.voices))); if (h.hp <= 0) crumb(i, 1); });
  const min = Math.min(...G.stats.dmg), last = [0, 1, 2, 3].filter(i => G.stats.dmg[i] === min); if (last.length === 1) crumb(last[0], 1);
  const bought = G.run.seals.length + G.run.pending.length; if (bought > k.seals) crumb(G.traitor, bought - k.seals); k.seals = bought;
}
function ficheText(f) {
  if (f.kind === 0) return f.ans === 2 ? 'Entre ' + kN(f.a) + ' et ' + kN(f.b) + ' : autant de miettes chez l\'un que chez l\'autre.' : 'Entre ' + kN(f.a) + ' et ' + kN(f.b) + ' : c\'est ' + kN(f.ans === 0 ? f.a : f.b) + ' qui a laissé le plus de miettes.';
  if (f.kind === 1) return f.ans === 1 ? kN(f.a) + ' ou ' + kN(f.b) + ' : l\'un des deux sent le pain.' : 'Ni ' + kN(f.a) + ' ni ' + kN(f.b) + ' ne sent le pain.';
  return 'Au Tronc, ' + kN(f.a) + ' a glissé ' + (f.ans === 0 ? 'sa patte vide' : f.ans + ' pain' + (f.ans > 1 ? 's' : '')) + '.';
}
const ficheTitle = f => ['La Pesée', 'Le Flair', 'Le Témoin'][f.kind];
const ficheHtml = (f, who) => '<div class="fiche k' + f.kind + '">' + (who != null ? '<span class="who">' + who + '</span>' : '') + '<b>' + ficheTitle(f) + '</b><span>' + ficheText(f) + '</span></div>';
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
    const [ov, p] = overlay('<h2>Le Tronc</h2><p class="clue">Un tronc d\'église vissé au mur du couloir, fente vers le haut. Sur l\'étiquette, de la main de la Taupe : « Pour ceux qui restent. »</p><p><b>Épreuve, micros ouverts.</b> Chacun y glisse en secret de 0 à 3 pains (' + IK.painPrice + ' pièces le pain ; tu as ' + k.gold[G.me] + ' pièces). S\'il y en a <b>' + goal + ' ou plus</b>, toute la table récupère ' + IK.troncHeal + ' PV et le plus généreux gagne un <b>bon pour la Taupe</b> (une question de plus cette nuit). Sinon, tout est perdu et la Dîme monte. Tu verras la patte de ton voisin de gauche, ' + kN(left) + ', et de lui seul.</p>' + (G.iAmPossessed ? '<p class="poss">Tu es le possédé. Une patte vide laisse une miette, et ton voisin de droite la verra. Mais un tronc qui échoue fait monter ta Dîme. Et un bon, pour toi, c\'est un tour de plus cette nuit.</p>' : '') + '<div class="picks"></div>');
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
      p.innerHTML = '<h2>Au fond du puits</h2><p>Voix reçues : ' + [0, 1, 2, 3].map(i => kN(i) + ' ' + tally[i]).join(' · ') + '. Tu descends avec ' + kN(two.find(i => i !== G.me)) + '. Le sac est là. La corde aussi.</p>' + (G.iAmPossessed ? '<p class="poss">Lâcher laisse deux miettes devant ta porte, mais l\'autre ne pourra jamais prouver que c\'était toi.</p>' : '') + '<div class="picks"></div>';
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
      p.innerHTML = '<h2>' + S.title + '</h2><p>Voix reçues : ' + [0, 1, 2, 3].map(i => kN(i) + ' ' + tally[i]).join(' · ') + '. Tu y vas avec ' + kN(two[1 - me]) + '. Tu plonges la patte dans le sac et tu tires deux jetons. Pose-en un.</p>' + (hands[me].includes(1) ? '' : '<p class="clue">Deux Cendres. Tu n\'as pas le choix, et personne ne te croira.</p>') + (G.iAmPossessed ? '<p class="poss">Poser une Cendre alors que tu avais un Pain laisse deux miettes devant ta porte. Une Cendre forcée n\'en laisse pas.</p>' : '') + '<div class="picks"></div>';
      hands[me].forEach((t, n) => { const b = el('button', 'pick opt', tile(t)); b.onclick = () => finish(n); p.querySelector('.picks').append(b); });
    };
    G.party.forEach((q, i) => { const b = heroPick(i); b.onclick = () => go(i); p.querySelector('.picks').append(b); });
  });
}

// ----- La Veillée -----
function answer(asker, kind, a, b, lie) {
  const k = K(); let ans;
  if (kind === 1) ans = ((a === G.traitor || b === G.traitor) !== lie) ? 1 : 0;
  else { ans = k.crumbs[a] > k.crumbs[b] ? 0 : k.crumbs[b] > k.crumbs[a] ? 1 : 2; if (lie) ans = ans === 0 ? 1 : ans === 1 ? 0 : G.rng.next(2); }
  const f = { kind, a, b, ans, night: k.night }; k.fiches[asker].push(f); return f;
}
function carnetHtml() { const f = K().fiches[G.me]; return f.length ? '<h3>Ton carnet</h3><div class="fiches">' + f.map(x => ficheHtml(x)).join('') + '</div>' : ''; }
function veillee(toTribunal = true) {
  return new Promise(res => {
    const k = K(), asks = [], tricks = [], [ov, p] = overlay(''); let flairs = k.bons[G.me], nTricks = G.iAmPossessed ? 1 + k.bons[G.me] : 0;
    const morning = () => {
      k.night++; const retouched = new Set(), T = G.traitor;
      if (!G.iAmPossessed) { const others = [0, 1, 2, 3].filter(i => i !== T); for (let n = 0; n < 1 + k.bons[T]; n++) tricks.push([G.rng.next(3), others[G.rng.next(3)]]); }
      for (const [t, who] of tricks) { if (t === 0) crumb(who, IK.sown); else if (t === 1) k.crumbs[T] = Math.floor(k.crumbs[T] / 2); else retouched.add(who); }
      k.bons[T] = 0; let ink = false; const mine = [];
      for (let i = 0; i < 4; i++) {
        const lie = retouched.has(i), others = [0, 1, 2, 3].filter(j => j !== i), list = i === G.me ? asks : i === T ? [] : [[0, others[G.rng.next(3)], others[(G.rng.next(2) + 1 + others.indexOf(others[0])) % 3]]].concat(k.bons[i] > 0 ? [[1, others[0], others[1 + G.rng.next(2)]]] : []);
        for (const [kind, a, b] of list) { if (a === b) continue; const f = answer(i, kind, a, b, lie); ink = ink || lie; if (i === G.me) mine.push(f); }
        if (i !== T) k.bons[i] = Math.max(0, k.bons[i] - list.filter(x => x[0] === 1).length);
      }
      const total = k.crumbs.reduce((a, b) => a + b, 0), min = Math.min(...k.crumbs), clean = [0, 1, 2, 3].filter(i => k.crumbs[i] === min);
      k.register = { ink, total, clean: clean.length === 1 ? clean[0] : -1 };
      p.innerHTML = '<h2>Au matin</h2><p class="clue">Sous ta porte, glissé pendant la nuit. Personne d\'autre ne le lit.</p><div class="fiches">' + (mine.length ? mine.map(f => ficheHtml(f)).join('') : '<p>Tu n\'as rien demandé. La Taupe ne t\'a rien glissé.</p>') + '</div><h3>Le registre de la Taupe</h3><p>Affiché dans le hall, pour tout le monde :</p><ul class="reveal">' + [0, 1, 2, 3].map(i => '<li>' + kName(i) + ' : ' + k.dmg[i] + ' dégâts aux anges' + (G.louche[i] ? ', ' + G.louche[i] + ' carte' + (G.louche[i] > 1 ? 's' : '') + ' louche' + (G.louche[i] > 1 ? 's' : '') : '') + '.</li>').join('') + '<li>' + (total ? 'La Taupe a passé le balai : <b>' + total + ' miette' + (total > 1 ? 's' : '') + '</b> dans l\'hôtel.' : 'La Taupe a passé le balai : pas une miette. Il s\'est tenu tranquille.') + '</li><li>' + (k.register.clean >= 0 ? 'Le palier le plus propre : celui de <b>' + kName(k.register.clean) + '</b>.' : 'Aucun palier n\'est plus propre que les autres.') + '</li>' + (ink ? '<li><b>Il y a de l\'encre fraîche sur une fiche</b> : cette nuit, quelqu\'un en a retouché. Une fiche, quelque part, dit le contraire de la vérité.</li>' : '') + '</ul><button class="ghost" id="next">' + (toTribunal ? 'Descendre au tribunal' : 'Reprendre la route') + '</button>';
      p.querySelector('#next').onclick = () => { if (!toTribunal) afterVerdict(false); ov.remove(); res(); };
    };
    const step = () => {
      const head = '<h2>La Veillée</h2><p class="clue">La nuit, au Carole, les couloirs craquent. La Taupe est à son comptoir. Elle répond à une question par tête, et à une de plus par bon.</p>';
      if (nTricks > tricks.length) {
        p.innerHTML = head + '<p class="poss"><b>Tu es le possédé : ton tour de la nuit' + (nTricks > 1 ? ' (' + (tricks.length + 1) + ' sur ' + nTricks + ')' : '') + '.</b> Tu as ' + k.crumbs[G.me] + ' miette' + (k.crumbs[G.me] > 1 ? 's' : '') + ' devant ta porte.</p><div class="picks"></div>';
        [['Semer', IK.sown + ' miettes de plus devant la porte d\'un autre.', 0], ['S\'essuyer', 'La moitié de tes miettes disparaît.', 1], ['Retoucher', 'Cette nuit, les fiches d\'un joueur diront le contraire. La table saura qu\'une fiche a été retouchée, pas laquelle.', 2]].forEach(o => { const b = el('button', 'pick opt', '<b>' + o[0] + '</b><small>' + o[1] + '</small>'); b.onclick = () => { if (o[2] === 1) { tricks.push([1, G.me]); return step(); } p.innerHTML = head + '<p class="poss"><b>' + o[0] + '.</b> Chez qui ?</p><div class="picks"></div>'; pickOne(p, who => { tricks.push([o[2], who]); step(); }); }; p.querySelector('.picks').append(b); });
        return;
      }
      if (!asks.some(a => a[0] === 0)) {
        p.innerHTML = head + '<p><b>La Pesée (gratuite).</b> Choisis deux joueurs : la Taupe te dira lequel des deux a laissé le plus de miettes. Une Voix, un achat à la Dîme, une corde lâchée, une carte louche, une patte vide au Tronc : tout ça laisse des miettes. Être le moins utile d\'un combat aussi.</p><div class="picks"></div>';
        return pickTwo(p, true, (a, b) => { asks.push([0, a, b]); step(); });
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
function weigh(f, c) { const inP = f.a === c || f.b === c; if (f.kind === 1) return f.ans === 1 ? (inP ? 2 : -3) : (inP ? -3 : 1.5); if (f.kind === 0) return f.ans === 2 || !inP ? 0 : ((f.ans === 0 ? f.a : f.b) === c ? 1 : -1); return f.a === c && f.ans === 0 ? 1 : 0; }
// ce que le robot « i » pense de « c », avec ses fiches (elles comptent double) et les dépositions des autres
function clueScore(i, c, depo) { const k = K(); let s = 0; for (const f of k.fiches[i]) s += 2 * weigh(f, c); depo.forEach((f, d) => { if (f && d !== i && d !== c) s += weigh(f, c); }); if (k.register && k.register.clean === c) s -= .5; return s; }
function depositions() {
  return new Promise(res => {
    const k = K(), mine = k.fiches[G.me];
    const reveal = my => {
      const depo = G.party.map((q, i) => { if (i === G.me) return my; const o = [0, 1, 2, 3].filter(j => j !== i);
        if (i === G.traitor) { if (!G.rng.next(4)) return null; const a = o[G.rng.next(3)], b = o.filter(j => j !== a)[G.rng.next(2)]; return { kind: 1, a, b, ans: 1 }; }
        const best = k.fiches[i].slice().sort((x, y) => (y.kind === 1 ? 100 : y.kind === 2 && y.ans === 0 ? 50 : 0) + y.night - (x.kind === 1 ? 100 : x.kind === 2 && x.ans === 0 ? 50 : 0) - x.night)[0]; return best || null; });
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
      [['Le Flair', 'Deux autres joueurs, et « l\'un des deux sent le pain » ou « ni l\'un ni l\'autre ».', 1], ['La Pesée', 'Deux joueurs, et lequel a laissé le plus de miettes.', 0]].forEach(o => { const b = el('button', 'pick opt', '<b>' + o[0] + '</b><small>' + o[1] + '</small>'); b.onclick = () => {
        p.innerHTML = '<h2>' + o[0] + '</h2><p>Sur quels deux joueurs ?</p><div class="picks"></div>';
        pickTwo(p, o[2] === 0, (a, b2) => { p.innerHTML = '<h2>' + o[0] + '</h2><p>Et que dit-elle ?</p><div class="fiches"></div>'; (o[2] === 1 ? [1, 0] : [0, 1, 2]).forEach(ans => { const f = { kind: o[2], a, b: b2, ans, night: k.night }, bt = el('button', 'fichebtn', ficheHtml(f)); bt.onclick = () => reveal(f); p.querySelector('.fiches').append(bt); }); });
      }; p.querySelector('.picks').append(b); });
    };
    home();
  });
}
function depoHtml(depo) { return '<h3>Les fiches retournées</h3><div class="fiches">' + depo.map((f, i) => f ? ficheHtml(f, kName(i)) : '<div class="fiche none"><span class="who">' + kName(i) + '</span><b>Rien à déclarer</b></div>').join('') + '</div>' + (K().register && K().register.ink ? '<p><b>Encre fraîche :</b> une fiche de cette nuit a été retouchée. Et celui qui est possédé a pu écrire la sienne.</p>' : '<p>Trois de ces fiches viennent de la Taupe. Celui qui est possédé a pu écrire la sienne.</p>'); }
function afterVerdict(exorcised) { const k = K(); k.crumbs = [0, 0, 0, 0]; k.dmg = [0, 0, 0, 0]; k.register = null; if (exorcised) k.fiches = [[], [], [], []]; }
// Raccourci de l'écran-titre : essayer les indices sans jouer les combats. On invente deux combats plausibles, puis on joue tout ce qui précède un tribunal.
async function cluesShortcut() {
  const k = K(), r = G.rng; $('#stageLabel').textContent = 'Le Carole Hotel';
  k.dmg = [0, 1, 2, 3].map(() => 40 + r.next(70)); G.stats = { dmg: k.dmg.slice() }; k.gold = k.gold.map(g => g + 20);
  k.crumbs = [0, 1, 2, 3].map(i => i === G.traitor ? 2 + r.next(3) : r.next(3)); G.party.forEach(q => { q.hp = Math.floor(q.max * .7); });
  await epreuve('garde_manger'); await epreuve('question'); await epreuve('corde'); await epreuve('tronc'); await veillee(); await tribunal(false);
  G.party.forEach(q => { q.hp = q.max; });
}
