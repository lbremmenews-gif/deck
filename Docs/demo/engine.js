// Moteur du combat à deck, porté de Prototype/Rules/Arcana (C#). Mêmes règles, mêmes chiffres (DATA vient de `Sim arcanes json`).
const B = DATA.balance, SUIT_NAME = ['Entaille', 'Brûlure', 'Aveu', 'Gage'], FOE0 = 100;
const VOICES = { Murmure: { name: 'Murmure', text: 'Un ennemi gagne ' + B.murmureArmor + ' Armure.', foe: true }, FauxPas: { name: 'Faux Pas', text: 'Un ennemi gagne ' + B.fauxPasForce + ' Force.', foe: true }, Dissonance: { name: 'Parjure', text: 'Une Marque d\'un ennemi s\'efface : il faudra le marquer à nouveau.', foe: true }, Grippe: { name: 'Engourdissement', text: 'Un héros a 1 énergie de moins au prochain tour.', foe: false }, Malefice: { name: 'Stigmate', text: 'Un Stigmate sur la pioche d\'un héros.', foe: false } };
class Rng { constructor(s) { this.s = (s >>> 0) || 1; } next(n) { if (n <= 1) return 0; let t = this.s += 0x6D2B79F5; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return Math.floor(((t ^ t >>> 14) >>> 0) / 4294967296 * n); } }
const mk = (id, up) => ({ def: DATA.cards[id], up: !!up, kept: 0, bonus: 0, token: false, free: false, eph: false, perm: 0, uses: 0 });
const UPG = { Damage: 1, Armor: 1, Mark: 1, Heal: 1, TempForce: 1, Sap: 1, Force: 1, Thorns: 1, Drain: 1, Forge: 1, Flame: 1, Feed: 1, Pierce: 1 };
const RANK = { Commune: 1, PeuCommune: 2, Rare: 3, Legendaire: 4, Mythique: 5, Interdit: 5 }, TIERS = ['Commune', 'PeuCommune', 'Rare', 'Legendaire', 'Mythique'];
const canCopy = c => !!c && c.def.kind !== 'Malediction' && !c.eph && !c.def.fx.some(e => e.op === 'CopyPick' || e.op === 'CopyHand' || e.op === 'CopyAllyLast');
const RARITY_NAME = { Depart: 'Geste', Commune: 'Commune', PeuCommune: 'Peu commune', Rare: 'Rare', Legendaire: 'Légendaire', Mythique: 'Mythique', Interdit: 'Interdit', Jeton: 'Jeton' };
const CANDLE = ['rouge', 'blanc', 'noir'];

// Une carte pont (arch2) appartient à deux styles : elle compte pour la Maîtrise des deux.
const inStyle = (d, st) => !!st && (d.arch === st || d.arch2 === st);
class Combat {
  constructor(seed) { this.rng = new Rng(seed); this.heroes = []; this.foes = []; this.log = []; this.round = 0; this.over = false; this.won = false; this.exAny = 0; this.ga = 0; this.louche = []; this.boss = null; this.hpBonus = 0; this.forceBonus = 0; this.guardArmor = 0; this.extraFoes = []; this.hpLost = 0; this.downed = new Set(); this.elite = false; this.ease = 0; this.bell = -1; this.dime = 0; this.voiceShield = -1; this.playedRound = []; this.turnDraw = false; this.zeroPlay = false; this.encHp = 100; this.encDmg = 100; this.wagerHp = 0; this.wagerDmg = 0; this.cardsRound = 0; this.fedFoe = -1; this.fedRound = -1; this.fiole = false; this.fiolesUsed = []; this.loucheFiole = []; }
  addHero(l) { const cls = DATA.classes[l.cls], sp = Bag.progress(l); const h = { masteryStyle: sp.style, mastery: sp.level, styleCards: sp.count, masteryUsed: false, id: this.heroes.length, hero: true, name: cls.name, cls, maxHp: l.max || cls.hp, hp: l.hp > 0 ? Math.min(l.hp, l.max || cls.hp) : (l.max || cls.hp), startHp: l.hp > 0 ? Math.min(l.hp, l.max || cls.hp) : (l.max || cls.hp), armor: 0, possessed: !!l.possessed, robot: l.robot == null ? -1 : l.robot, voices: l.possessed ? B.voiceCharges + (l.voiceDelta || 0) : 0, deck: l.deck, draw: [], hand: [], discard: [], exhausted: [], powers: {}, aveuUsed: new Set(), forge: 0, echo: 0, created: 0, candles: [], flame: 0, energy: 0, energyNext: 0, drawNext: 0, force: 0, tempForce: 0, thorns: 0, tempThorns: 0, burnOnHit: 0, taunt: false, sealed: false, heldBy: -1, cut: [], retainAll: false, ended: false, firstDone: false, exTurn: false, attacked: false, played: 0, attacks: 0, guardedBy: -1, shadow: false, shadowPlays: 0, formSwitched: false, familiar: null, heldUp: 0, jailed: 0, jailBreak: 0, load: l, belly: l.belly || 0, swallowed: 0, bitRound: -1, skinRound: -1, relics: (l.relics || []).map(id => DATA.relics[id]).filter(Boolean), fioles: (l.fioles || []).map(id => DATA.fioles[id]).filter(Boolean) }; this.heroes.push(h); return h; }
  start(encId) {
    const enc = DATA.encounters[encId]; this.elite = !!(enc.elite || enc.boss); this.tier = enc.boss ? 2 : enc.elite ? 1 : 0; this.encHp = enc.hpPct || 100; this.encDmg = enc.dmgPct || 100;
    for (const id of enc.foes.concat(this.extraFoes)) this.addFoe(id);
    this.prepareHeroes();
    this.emit('CombatStarted', { text: enc.name });
    if (this.hpBonus > 0) this.emit('Dime', { amount: this.hpBonus, vfx: 'dime_benir', text: 'Quelqu\'un a payé la Dîme : les anges ont ' + this.hpBonus + ' % de PV en plus.' });
    if (this.forceBonus > 0) this.emit('Dime', { amount: this.forceBonus, vfx: 'dime_aiguiser', text: 'Quelqu\'un a payé la Dîme : les anges frappent plus fort (+' + this.forceBonus + ' Force).' });
    if (this.extraFoes.length) this.emit('Dime', { amount: this.extraFoes.length, vfx: 'dime_renfort', text: 'Quelqu\'un a payé la Dîme : un ange de plus vous attendait.' });
    if (this.guardArmor > 0 && this.foes.some(f => f.def.unstoppable)) this.emit('Dime', { amount: this.guardArmor, vfx: 'dime_sacre', text: 'Quelqu\'un a payé la Dîme : le gardien est sacré (' + this.guardArmor + ' Armure).' });
    if (this.wagerHp > 0) this.emit('Wager', { amount: this.wagerHp, vfx: 'pari', text: 'Le Pari est tenu : les anges ont ' + this.wagerHp + ' % de PV en plus et frappent ' + this.wagerDmg + ' % plus fort.' });
    this.beginRound();
  }
  addFoe(id, hpOverride = 0) {
    const n = Math.max(1, Math.min(4, this.heroes.length)), d = DATA.foes[id]; let hp = hpOverride > 0 ? hpOverride : Math.max(1, Math.floor(Math.floor(Math.floor(d.hp * B.hpByPlayers[n] / 100) * B.foeHp / 100) * this.encHp / 100)); hp = Math.floor(Math.floor(hp * (100 + this.hpBonus + this.wagerHp) / 100) * (100 - this.ease) / 100);
    const f = { id: FOE0 + this.foes.length, hero: false, name: d.name, def: d, hp, maxHp: hp, armor: d.unstoppable ? this.guardArmor : 0, marks: [0, 0, 0, 0], tagged: [false, false, false, false], shape: null, bound: -1, mode: -1, cage: 0, flinch: false, hitBy: new Set(), force: this.forceBonus, sap: 0, weak: 0, stunned: false, intent: null, intentTarget: -1, pi: 0, enraged: false, exposedBy: -1, relayBy: -1, counter: 0, hitRound: false, bigHit: 0, bigHitBy: -1, summons: 0 };
    this.foes.push(f); if (d.trait === 'MilleYeux') f.counter = this.eyeCount(); if (d.trait === 'CinqDoigts') f.counter = 5; return f;
  }
  prepareHeroes() { for (const h of this.heroes) { for (const c of h.deck) { c.kept = 0; c.bonus = 0; } h.draw = h.deck.slice(); this.shuffle(h.draw); this.relicsPrepare(h); } }
  // ----- le combat final : Melchisédech est tenu par le possédé (ArcanaFinal.cs) -----
  startFinal(bl) {
    const F = DATA.final, n = Math.max(1, Math.min(4, this.heroes.length)); this.elite = true; this.encHp = 100; this.encDmg = (DATA.bag && DATA.bag.finalShortDmg) || 100;
    const hp = Math.max(1, Math.floor(Math.floor(Math.floor(F.hp * F.hpByHeroes[n] / 100) * bl.hpPct / 100) * B.foeHp / 100));
    const unit = this.addFoe('diable', hp); unit.force += bl.force; for (const id of bl.escort) this.addFoe(id);
    this.boss = { unit, draw: DATA.bossDeck.concat(bl.extraCards).map(id => DATA.bossCards[id]), hand: [], discard: [], exhausted: [], committed: [], energy: 0, energyMax: F.energy, handSize: F.hand + bl.extraDraw, hiddenLeft: 0, firstTurnEnergy: bl.firstTurnEnergy, shields: bl.shields, announcing: false, throne: false };
    this.shuffle(this.boss.draw); this.prepareHeroes();
    this.emit('CombatStarted', { text: 'Melchisédech' });
    for (const note of bl.notes) this.emit('Seal', { target: unit.id, vfx: 'sceau', text: note });
    // Le Fez porté par un loyal : la table commence mieux, et le porteur lit les cartes face cachée.
    for (const h of this.heroes) { h.energyNext += bl.tableEnergy || 0; h.drawNext += bl.tableDraw || 0; if (bl.tableHeal > 0 && h.hp > 0) h.hp = Math.min(h.maxHp, h.hp + bl.tableHeal); }
    const fz = this.heroes[bl.fezHero]; if (fz) fz.reveal = 1;
    for (const note of bl.tableNotes || []) this.emit('Fez', { target: bl.fezHero, vfx: 'fez', text: note });
    this.beginRound();
  }
  get announcing() { return !!this.boss && this.boss.announcing && !this.over; }
  bossBeginAnnounce() {
    const s = this.boss, F = DATA.final;
    if (!s.throne && s.unit.hp * 100 <= s.unit.maxHp * F.throneBelow) { s.throne = true; s.energyMax++; for (let i = 0; i < F.throneCards; i++) s.draw.push(DATA.bossCards[F.throneCard]); this.shuffle(s.draw); this.emit('Throne', { target: s.unit.id, amount: 1, vfx: 'trone', text: 'Les roues du Trône tournent : Melchisédech gagne 1 énergie par tour.' }); }
    s.energy = s.energyMax + (this.round === 1 ? s.firstTurnEnergy : 0); s.hiddenLeft = F.hidden; s.committed = [];
    for (let i = 0; i < s.handSize; i++) { if (!s.draw.length) { if (!s.discard.length) break; s.draw = s.discard; s.discard = []; this.shuffle(s.draw); } s.hand.push(s.draw.pop()); }
    s.announcing = true; this.emit('BossThinks', { actor: s.unit.id, text: 'Melchisédech choisit ce qu\'il va faire.' });
  }
  bossCardText(c) { const v = c.op === 'Attack' || c.op === 'AttackAll' ? this.foeHit(this.boss.unit, c.n) : c.n; return (c.text || '').replace('{0}', v); }
  bossCanPlay(i, tid = -1, hidden = false) { const s = this.boss; if (!s || !this.announcing || i < 0 || i >= s.hand.length) return false; const c = s.hand[i]; if (c.cost > s.energy || (hidden && s.hiddenLeft <= 0)) return false; if (c.target) { const t = this.heroes[tid]; if (!t || t.hp <= 0) return false; } return true; }
  bossPlay(i, tid = -1, hidden = false) {
    if (!this.bossCanPlay(i, tid, hidden)) return false; const s = this.boss, c = s.hand[i]; s.hand.splice(i, 1); s.energy -= c.cost; if (hidden) s.hiddenLeft--;
    const target = c.target ? tid : -1; s.committed.push({ card: c, target, hidden });
    this.emit('BossPlay', { actor: s.unit.id, target, card: c.id, hidden, text: hidden ? 'Melchisédech pose une carte face cachée.' : 'Melchisédech annonce « ' + c.name + ' » : ' + this.moveText(s.unit, c, target) + '.', real: 'Melchisédech annonce « ' + c.name + ' » : ' + this.moveText(s.unit, c, target) + '.' });
    return true;
  }
  bossCommit() { const s = this.boss; if (!s || !this.announcing) return false; s.discard.push(...s.hand); s.hand = []; s.announcing = false; this.emit('BossSpoke', { actor: s.unit.id, text: 'Melchisédech a parlé. À la table de jouer.' }); return true; }
  bossResolve() { const s = this.boss; for (const p of s.committed.slice()) { if (this.over || s.unit.hp <= 0) break; this.emit('BossCard', { actor: s.unit.id, target: p.target, card: p.card.id, text: 'Melchisédech : « ' + p.card.name + ' ».' }); this.doMove(s.unit, p.card, p.target); (p.card.exhaust ? s.exhausted : s.discard).push(p.card); } s.committed = []; }
  moveText(f, m, target) {
    const hits = m.hits > 1 ? ' ×' + m.hits : '', t = target >= 0 && this.heroes[target] ? this.heroes[target].name : '?';
    switch (m.op) { case 'Attack': return 'attaque ' + t + ' pour ' + this.foeHit(f, m.n) + hits; case 'AttackAll': return 'attaque tout le monde pour ' + this.foeHit(f, m.n) + hits; case 'Armor': return 'se protège (' + m.n + ')'; case 'Purge': return 'va effacer les Marques'; case 'HealAllies': return 'va se soigner (' + m.n + ')'; case 'Strengthen': return 'se renforce (+' + m.n + ')'; case 'Stigma': return 'va marquer ' + t + ' (' + m.n + ' Stigmate' + (m.n > 1 ? 's' : '') + ')'; case 'Numb': return 'va engourdir ' + t + ' (' + m.n + ' énergie de moins)'; case 'NumbAll': return 'va engourdir toute la table (' + m.n + ' énergie de moins chacun)'; case 'Dissonance': return 'va effacer la Marque la plus avancée'; default: return 'prépare quelque chose'; }
  }
  find(id) { return id >= FOE0 ? this.foes[id - FOE0] : this.heroes[id]; }
  aliveH() { return this.heroes.filter(h => h.hp > 0); } aliveF() { return this.foes.filter(f => f.hp > 0); }
  power(h, k) { return (h.powers[k] || 0) + (h.cls.innate === k ? h.cls.innateValue : 0) + (k === 'RevealIntents' && h.reveal ? 1 : 0); }
  teamSuits() { return [...new Set(this.heroes.map(h => h.cls.suit))]; }
  shuffle(l) { for (let i = l.length - 1; i > 0; i--) { const j = this.rng.next(i + 1);[l[i], l[j]] = [l[j], l[i]]; } }
  emit(k, o = {}) { if (o.text) o.text = o.text.replace(/ de Le /g, ' du ').replace(/ de Les /g, ' des ').replace(/ à Le /g, ' au ').replace(/ à Les /g, ' aux '); this.log.push(Object.assign({ k, actor: -1, target: -1, amount: 0, vis: 'Public', forP: -1 }, o, { snap: this.snap() })); }
  snap() {
    return { round: this.round, h: this.heroes.map(h => ({ st: this.statusesOfHero(h), id: h.id, hp: h.hp, armor: h.armor, energy: h.energy, force: h.force + h.tempForce, thorns: h.thorns + h.tempThorns, taunt: h.taunt, ended: h.ended, draw: h.draw.length, disc: h.discard.length, ex: h.exhausted.length, burnOnHit: h.burnOnHit, voices: h.voices, forge: h.forge, flame: h.flame, shadow: h.shadow, shadowPlays: h.shadowPlays, guardedBy: h.guardedBy, familiar: h.familiar ? { id: h.familiar.def.id, name: h.familiar.def.name, hp: h.familiar.hp, maxHp: h.familiar.maxHp, bite: this.biteOf(h.familiar), burn: h.familiar.def.burn, all: h.familiar.def.all, text: h.familiar.def.text } : null, shown: this.isShown(h), jailed: h.jailed, jailBreak: h.jailBreak, relics: h.relics.map(r => r.id), fioles: h.fioles.map(q => q.id), slots: this.candleSlots(h), candles: h.candles.map(q => ({ kind: q.kind, charge: q.charge })), powers: Object.keys(h.powers), hand: h.hand.map(c => ({ c, cost: this.costOf(h, c), text: this.describe(c) })) })),
      f: this.foes.map(f => ({ st: f.hp > 0 ? this.statusesOfFoe(f) : [], id: f.id, hp: f.hp, armor: f.armor, marks: f.marks.slice(), tagged: f.tagged.slice(), missing: f.hp > 0 ? this.assaultMissing(f) : [], weak: f.weak, force: f.force, sap: f.sap, stunned: f.stunned, exposed: f.exposedBy >= 0, relay: f.relayBy >= 0, rule: this.ruleState(f), fingers: f.def.trait === 'CinqDoigts' ? this.fingers(f) : 0, finger: this.finger(f), cage: f.cage, intent: f.hp > 0 && f.intent && !(this.boss && this.boss.unit === f) ? { text: this.intentText(f), dmg: f.intent.op === 'Attack' || f.intent.op === 'AttackAll', target: f.intentTarget, hidden: f.def.hidden } : null, plays: this.boss && this.boss.unit === f && f.hp > 0 ? this.boss.committed.map(p => ({ name: p.card.name, text: this.moveText(f, p.card, p.target), dmg: p.card.op === 'Attack' || p.card.op === 'AttackAll', target: p.target, hidden: p.hidden })) : null })),
      boss: this.boss ? { energy: this.boss.energy, energyMax: this.boss.energyMax, draw: this.boss.draw.length, disc: this.boss.discard.length, hiddenLeft: this.boss.hiddenLeft, announcing: this.announcing, shields: this.boss.shields, throne: this.boss.throne, hand: this.boss.hand.map(c => ({ c, text: this.bossCardText(c) })) } : null };
  }
  // ----- tour -----
  beginRound() {
    this.round++; this.playedRound = []; for (const f of this.aliveF()) { f.exposedBy = -1; f.relayBy = -1; f.hitBy.clear(); f.sap = 0; }
    this.setIntents();
    for (const h of this.heroes) {
      h.ended = h.hp <= 0; if (h.hp <= 0) continue;
      { const keeper = this.power(h, 'KeepArmor') ? 'KeepArmor' : this.power(h, 'KeepArmorHalf') ? 'KeepArmorHalf' : null; if (keeper === 'KeepArmorHalf') h.armor = Math.floor(h.armor / 2); else if (!keeper) h.armor = 0;
        h.keptArmor = h.armor; h.keptBy = null; if (h.armor > 0) { const cd = h.deck.find(c => c.def.passive === keeper), rl = (h.relics || []).find(r => r.fx.some(e => e.passive === keeper)); h.keptBy = cd ? cd.def.name : rl ? rl.name : h.cls.innateName; this.emit('ArmorKept', { target: h.id, amount: h.armor, vfx: 'armure_gardee', text: h.name + ' garde ' + h.armor + ' Armure (' + h.keptBy + (keeper === 'KeepArmorHalf' ? ' : la moitié reste' : ' : tout reste') + ').' }); } }
      const keptE = this.power(h, 'KeepEnergy') && this.round > 1 ? h.energy : 0; h.energy = Math.max(0, B.energy + h.energyNext + keptE); if (this.power(h, 'LowHpEnergy') && h.hp * 2 <= h.maxHp) h.energy += this.power(h, 'LowHpEnergy'); h.energyNext = 0; h.echo = 0; h.created = 0; h.tempForce = 0; h.tempThorns = 0; h.burnOnHit = 0; h.taunt = false; h.guardedBy = -1; h.formSwitched = false; h.sealed = false; h.heldBy = -1; h.retainAll = false; h.firstDone = false; h.exTurn = false; h.attacked = false; h.played = 0; h.attacks = 0; h.swallowed = 0; h.aveuUsed.clear();
      for (const c of h.hand) c.kept++;
      this.turnDraw = true; this.drawCards(h, Math.max(0, B.handSize + h.drawNext)); this.turnDraw = false; h.drawNext = 0; h.masteryUsed = false;
      if (this.round === 1 && h.mastery >= 1) { const mine = h.draw.filter(c => inStyle(c.def, h.masteryStyle) && c.def.rarity !== 'Depart'); if (mine.length) { const got = mine[this.rng.next(mine.length)]; h.draw.splice(h.draw.indexOf(got), 1); h.hand.push(got); } this.emit('Mastery', { target: h.id, amount: h.mastery, vfx: 'maitrise', text: h.name + ' maîtrise « ' + DATA.styles[h.masteryStyle].name + ' » (' + h.styleCards + ' cartes) : une carte de ce style vient en plus dans sa main' + (h.mastery >= 2 ? ', et la première qu\'il joue à chaque tour coûte 1 de moins.' : '.') }); }
      const tfo = this.power(h, 'TurnForge'); if (tfo) this.doForge(h, tfo);
      const bab = this.power(h, 'TurnBabiole'); if (bab) this.addCard(h, 'babiole', bab, 'hand');
      const burn = this.power(h, 'TurnBurnAll'); if (burn) for (const f of this.aliveF()) this.addMark(h, f, 1, burn);
      if (this.power(h, 'TurnSummon') && !h.familiar) this.summon(h, 'couleuvre');
      this.relicsOnTurn(h);
    }
    for (const h of this.aliveH()) { const s = this.power(h, 'WoundedArmorTurn'); if (s) this.gainArmor(this.mostWounded(), s, false); }
    this.emit('RoundStarted', { amount: this.round, text: 'Tour ' + this.round }); if (!this.checkEnd() && this.boss && this.boss.unit.hp > 0) this.bossBeginAnnounce();
  }
  setIntents() {
    this.cardsRound = 0; for (const f of this.aliveF()) { if (f.def.trait === 'MilleYeux') f.counter = this.eyeCount(); f.hitRound = false; f.bigHit = 0; f.bigHitBy = -1; }
    for (const f of this.aliveF()) {
      if (this.boss && this.boss.unit === f) { f.intent = null; f.intentTarget = -1; continue; }
      const d = f.def; if (!f.enraged && d.enrage > 0 && f.hp * 100 <= f.maxHp * d.enrage) { f.enraged = true; f.pi = 0; }
      const pat = f.enraged ? d.enragePattern : d.pattern; f.intent = pat[f.pi % pat.length]; f.pi++; f.shape = f.intent;
      const al = this.aliveH(); f.intentTarget = (f.intent.op === 'Attack' || f.intent.op === 'Jam' || f.intent.op === 'Point') && al.length ? al[this.rng.next(al.length)].id : -1;
      this.planFinger(f);
    }
  }
  foeHit(f, amount) { const n = Math.max(1, Math.min(4, this.heroes.length)); let v = Math.floor(Math.floor(Math.floor(Math.floor(amount * B.damageByPlayers[n] / 100) * B.foeDamage / 100) * this.encDmg / 100) * (this.easeDmg || 100) / 100) + f.force - f.sap + this.traitHitBonus(f); if (this.wagerDmg > 0) v = Math.floor(v * (100 + this.wagerDmg) / 100); if (f.weak > 0) v = Math.floor(v * (100 - B.weakPercent) / 100); return Math.max(0, v); }
  intentDamage(f) { return f.intent && (f.intent.op === 'Attack' || f.intent.op === 'AttackAll') ? this.foeHit(f, f.intent.n) : 0; }
  intentText(f) {
    const m = f.intent, hits = m.hits > 1 ? ' ×' + m.hits : '', t = f.intentTarget >= 0 ? this.heroes[f.intentTarget].name : '?';
    if (f.def.trait === 'CinqDoigts') {
      if (m.op === 'Wait') return 'Secoue ses doigts : son coup est annulé';
      if (m.op === 'Point') return "L'Index va enfermer " + t + ' : il ne jouera plus tant que la table n\'aura pas blessé la Main de ' + this.cageSize(f) + ' (' + B.cageTurns + ' tours au plus)';
      if (m.op === 'Armor') return "L'Annulaire serre son anneau : " + m.n + ' Armure et +1 Force';
      if (m.op === 'Attack' || m.op === 'AttackAll') { const v = this.foeHit(f, m.n), k = f.def.pattern.indexOf(m); if (k === 0) return 'Le Pouce écrase ' + t + ' : ' + v; if (k === 2) return 'Le Majeur balaie toute la table : ' + v; if (k === 4) return "L'Auriculaire donne " + m.hits + ' pichenettes à ' + t + ' : ' + v + ' ×' + m.hits; return m.op === 'AttackAll' ? 'Abat le poing sur toute la table : ' + v : "L'Index pique " + t + ' : ' + v; }
    }
    switch (m.op) { case 'Attack': return 'Attaque ' + t + ' : ' + this.intentDamage(f) + hits; case 'AttackAll': return 'Attaque tout le monde : ' + this.intentDamage(f) + hits; case 'Armor': return 'Se protège (' + m.n + ')'; case 'Purge': return 'Va effacer les Marques'; case 'HealAllies': return 'Va soigner les anges (' + m.n + ')'; case 'Jam': return 'Va encombrer ' + t; case 'JamAll': return 'Va encombrer les pioches'; case 'Strengthen': return 'Se renforce (+' + m.n + ')'; default: return 'Prépare quelque chose'; }
  }
  endTurn(id) { const h = this.heroes[id]; if (this.over || this.announcing || !h || h.hp <= 0 || h.ended) return false; h.ended = true; if (this.heroes.every(x => x.ended || x.hp <= 0 || x.jailed > 0)) { for (const j of this.heroes) if (j.hp > 0) j.ended = true; this.endHeroPhase(); } return true; }
  endHeroPhase() {
    if (this.standingSuits().length > 1) for (const id of new Set(this.aliveF().map(f => this.assaultMissing(f)).filter(m => m.length === 1).map(m => m[0]))) this.heroes[id].heldUp++;
    for (const h of this.aliveH()) {
      const aur = this.power(h, 'EndTurnArmorPerHandCard'); if (aur && h.hand.length) this.gainArmor(h, aur * h.hand.length, false);
      for (const c of h.hand.filter(c => c.def.endTurnHpLoss > 0)) this.loseHpHero(h, c.def.endTurnHpLoss, c.def.name);
      const keepAll = h.retainAll || this.power(h, 'NoDiscard');
      for (const c of h.hand.filter(c => c.eph || c.def.ethereal)) { h.hand.splice(h.hand.indexOf(c), 1); if (c.eph) this.emit('Exhausted', { actor: h.id, target: h.id, card: c.def.id, vfx: 'copie_fin' }); else this.exhaustCard(h, c); }
      for (const c of h.hand.slice()) { if (c.def.kind === 'Malediction' && c.def.exhaust) { h.hand.splice(h.hand.indexOf(c), 1); h.exhausted.push(c); continue; } if (keepAll || c.def.retain) continue; h.hand.splice(h.hand.indexOf(c), 1); h.discard.push(c); }
      if (h.hp > 0 && h.candles.length) this.candlesAct(h, this.power(h, 'CandleOnKept') && h.hand.filter(c => c.def.kind !== 'Malediction').length >= 2 ? 2 : 1);
      if (!this.over && h.hp > 0 && h.familiar) this.familiarBite(h, null, this.power(h, 'FamiliarTwice') ? 2 : 1);
      if (this.over) return;
    }
    if (this.checkEnd()) return;
    for (const j of this.heroes.filter(x => x.jailed > 0)) { if (--j.jailed > 0 && j.hp > 0) continue; j.jailed = 0; for (const f of this.foes) f.cage = 0; if (j.hp > 0) this.emit('Freed', { target: j.id, vfx: 'relache', text: 'La Main rouvre les doigts : ' + j.name + ' retombe sur la table.' }); }
    for (const f of this.aliveF()) { const b = f.marks[1]; if (b > 0) { this.loseHpFoe(f, b, 'burn_tick', 'La Brûlure ronge ' + f.name + ' : ' + b + '.'); if (f.hp > 0 && !this.aliveH().some(x => this.power(x, 'BurnNoDecay'))) f.marks[1] = b - 1; } }
    for (const f of this.aliveF()) { const g = f.marks[3]; if (g > 0 && g >= f.hp) { f.hp = 0; this.emit('Seized', { target: f.id, amount: g, vfx: 'saisie', text: f.name + ' est saisi : son Gage dépasse ses PV.' }); this.onFoeDeath(f); } }
    if (this.checkEnd()) return;
    this.foesActing = true; this.monsterTurn(); this.foesActing = false; if (this.checkEnd()) return;
    for (const f of this.aliveF()) { if (f.marks[0] > 0) f.marks[0]--; if (f.marks[2] > 0) f.marks[2] = Math.max(0, f.marks[2] - (DATA.bag.aveuDecay || 0)); if (f.weak > 0) f.weak--; }
    this.beginRound();
  }
  // ----- cartes -----
  masteryApplies(h, c) { return h.mastery >= 2 && !h.masteryUsed && !c.def.costX && inStyle(c.def, h.masteryStyle) && c.def.rarity !== 'Depart' && this.baseCost(h, c) > 0; }
  costOf(h, c) { const cost = this.baseCost(h, c); return this.masteryApplies(h, c) ? cost - 1 : cost; }
  baseCost(h, c) { const d = c.def; if (d.costX) return h.energy; if (c.free || (d.id === 'epee' && this.power(h, 'SwordFree'))) return 0; let cost = d.cost; if (c.up && d.upCost) cost--; if (d.costRule === 'PerAllyAttacker') cost -= this.heroes.filter(x => x !== h && x.attacked).length; else if (d.costRule === 'PerExhaustAnyone') cost -= this.exAny; else if (d.costRule === 'PerKept') cost -= c.kept; return Math.max(0, cost); }
  value(c, fx) { let a = fx.n; if (c.up && !c.def.upCost && !fx.noUp && a > 0 && UPG[fx.op]) a += Math.max(1, Math.floor((a * B.upgradePercent + 50) / 100)); if (fx.op === 'Damage' || fx.op === 'Drain') a += c.bonus + (c.perm || 0); return a; }
  describe(c) { let s = c.def.text || ''; c.def.fx.forEach((fx, i) => { s = s.replace('{' + i + '}', this.value(c, fx)); }); if (c.def.kind === 'Pouvoir') s = s.replace('{p}', c.def.passiveValue + (c.up && !c.def.upCost ? Math.max(1, Math.floor(c.def.passiveValue / 2)) : 0)); if (c.def.breakIn > 0) s = c.up ? s.replace(/ Rodage : [^.]*\./, ' Rodée.') : s + ' (' + (c.uses || 0) + ' sur ' + c.def.breakIn + ')'; return s; }
  canPlay(id, i, tid = -1) { const h = this.heroes[id]; if (this.over || this.announcing || !h || h.hp <= 0 || h.ended || i < 0 || i >= h.hand.length) return false; const c = h.hand[i]; if (c.def.unplayable || h.jailed > 0 || this.costOf(h, c) > h.energy || (c.def.needsEmptyDraw && h.draw.length > 0)) return false; if (c.def.fx.some(e => e.op === 'GiveCard') && !h.hand.some(o => o !== c && o.def.kind !== 'Malediction' && !o.ephemeral && o.def.id !== 'epee') && !(h.possessed && h.hand.some(o => o !== c && o.def.kind === 'Malediction'))) return false; const cap = this.cardCap(); if (cap && this.cardsRound >= cap) return false; const rev = c.def.fx.some(e => e.op === 'Revive'); const t = this.find(tid); switch (c.def.aim) { case 'Enemy': return !!t && !t.hero && t.hp > 0; case 'Ally': return !!t && t.hero && (t.hp > 0 || rev) && !(t.sealed && t !== h); case 'Other': return !!t && t.hero && t !== h && (t.hp > 0 || rev) && !t.sealed; default: return true; } }
  play(id, i, tid = -1, pick = -1) { if (!this.canPlay(id, i, tid)) return false; const h = this.heroes[id], c = h.hand[i], picked = pick >= 0 && pick < h.hand.length && pick !== i ? h.hand[pick] : null; const x = c.def.costX ? h.energy + (c.up ? 1 : 0) : 0; const cost = this.costOf(h, c); if (this.masteryApplies(h, c)) h.masteryUsed = true; h.energy -= cost; h.hand.splice(i, 1); if (c.def.louche) this.louche.push(h.id); this.zeroPlay = cost === 0 && !c.def.costX; this.resolve(h, c, tid, picked, x); this.zeroPlay = false; if (!this.over && h.hp <= 0 && this.heroes.every(o => o.ended || o.hp <= 0)) this.endHeroPhase(); return true; }
  resolve(h, c, tid, picked, x) {
    const d = c.def; let tf = d.aim === 'Enemy' ? this.find(tid) : null; const th = d.aim === 'Ally' || d.aim === 'Other' ? this.find(tid) : null;
    if (d.aim === 'Enemy' && (!tf || tf.hp <= 0)) tf = this.randomFoe();
    h.played++; if (h.shadow) h.shadowPlays++; const who = tf ? ' sur ' + tf.name : th && th !== h ? ' sur ' + th.name : '';
    this.emit('CardPlayed', { actor: h.id, target: tf ? tf.id : th ? th.id : -1, card: d.id, vfx: d.id, text: h.name + ' joue ' + d.name + (c.up ? '+' : '') + who + '.' });
    this.cardsRound++; { const cap = this.cardCap(); if (cap && this.cardsRound === cap) this.emit('Cursed', { actor: this.withTrait('DouzeYeux')[0].id, amount: cap, vfx: 'douze_yeux', text: 'La roue a fait son tour : plus personne ne peut jouer de carte ce tour.' }); }
    if (tf && tf.marks[2] > 0 && !h.aveuUsed.has(tf.id)) { h.aveuUsed.add(tf.id); this.gainArmor(h, tf.marks[2], false, 'aveu_armure'); }
    let times = 1; if (!h.firstDone && this.power(h, 'FirstCardTwice') && d.kind !== 'Pouvoir') times++; h.firstDone = true;
    if (h.echo > 0 && d.kind !== 'Pouvoir') { times++; h.echo--; this.emit('Buffed', { actor: h.id, target: h.id, vfx: 'bis', text: 'Bis : ' + d.name + ' est jouée deux fois.' }); }
    if (this.zeroPlay && this.power(h, 'ZeroTwice') && d.kind !== 'Pouvoir') times++;
    if (d.id === 'epee' && this.power(h, 'SwordTwice')) times++;
    this.zeroPlay = false; if (!c.eph && d.kind !== 'Malediction') this.playedRound.push([h.id, c]);
    if (d.kind === 'Attaque' && tf && tf.relayBy >= 0 && tf.relayBy !== h.id) { times++; this.emit('Buffed', { actor: h.id, target: tf.id, vfx: 'relais', text: 'Relais de ' + this.heroes[tf.relayBy].name + ' : la carte est jouée deux fois.' }); tf.relayBy = -1; }
    let pass = false;
    for (let t = 0; t < times && !this.over; t++) { const st = { counted: 0 }; for (const fx of d.fx) { if (fx.op === 'Pass') { pass = true; continue; } this.apply(h, c, fx, tf, th, picked, x, st); if (this.over) break; } }
    if (d.kind === 'Pouvoir' && d.passive !== 'None') { h.powers[d.passive] = (h.powers[d.passive] || 0) + d.passiveValue + (c.up && !d.upCost ? Math.max(1, Math.floor(d.passiveValue / 2)) : 0); }
    if (d.kind === 'Pouvoir') this.emit('Buffed', { actor: h.id, target: h.id, vfx: 'pouvoir', text: h.name + ' gagne un pouvoir : ' + d.name + '.' });
    if (!this.over) { const pc = this.power(h, 'ArmorPerCardPlayed'); if (pc) this.gainArmor(h, pc, false); const dc = this.power(h, 'DamagePerCardPlayed'); if (dc) { const r = this.randomFoe(); if (r) this.hitFoe(h, r, dc, false, 'mat'); } if (th && th !== h) { const ch = this.power(h, 'ArmorOnAllyCard'); if (ch) this.gainArmor(h, ch, false); } const hv = this.power(h, 'HeavyArmor'); if (hv && (d.cost >= 2 || x >= 2)) this.gainArmor(h, hv, false); for (const kf of this.aliveF().filter(o => o.knifeBy === h.id && o.knifeCard !== c)) this.hitFoe(h, kf, kf.knife, false, 'couteau'); }
    if (d.breakIn > 0 && !c.up && !c.eph && !c.token) { c.uses = (c.uses || 0) + 1; if (c.uses >= d.breakIn) { c.up = true; this.emit('Buffed', { actor: h.id, target: h.id, card: d.id, vfx: 'rodage', text: d.name + ' est rodée : elle est améliorée pour le reste de la partie.' }); } }
    if (d.kind === 'Attaque') { h.attacks++; h.attacked = true; }
    if (d.kind === 'Pouvoir') { } else if (c.eph) this.emit('Exhausted', { actor: h.id, target: h.id, card: d.id, vfx: 'copie_fin' }); else if (d.exhaust) this.exhaustCard(h, c);
    else if (pass) { const o = this.aliveH().filter(q => q !== h), to = o.length ? o[this.rng.next(o.length)] : h; c.bonus += 6; (to.hand.length < B.maxHand ? to.hand : to.discard).push(c); this.emit('CardAdded', { actor: h.id, target: to.id, card: d.id, vfx: 'passe', text: d.name + ' passe dans la main de ' + to.name + ' (+6 dégâts).' }); }
    else h.discard.push(c);
    this.checkEnd();
  }
  scaleOf(h, c, fx, tf, counted) { let v = 0; switch (fx.scale) { case 'Armor': v = h.armor * Math.max(1, fx.per); break; case 'MarkOnTarget': v = tf ? tf.marks[fx.suit] * fx.per : 0; break; case 'AttacksPlayed': v = h.attacks * fx.per; break; case 'ExhaustPile': v = h.exhausted.length * fx.per; break; case 'OthersHitTarget': v = tf ? [...tf.hitBy].filter(i => i !== h.id).length * fx.per : 0; break; case 'GageOnTarget': v = tf ? tf.marks[3] * Math.max(1, fx.per) : 0; break; case 'Kept': v = c.kept * fx.per; break; case 'Counted': v = counted * fx.per; break; case 'Forge': v = h.forge * Math.max(1, fx.per); break; case 'CreatedThisTurn': v = h.created * fx.per; break; case 'MissingHp': v = (h.maxHp - h.hp) * Math.max(1, fx.per); break; case 'AlliesEnded': v = this.heroes.filter(o => o !== h && o.hp > 0 && o.ended).length * fx.per; break; case 'SuitsOnTarget': v = tf ? tf.marks.filter(m => m > 0).length * fx.per : 0; break; case 'Dime': v = Math.min(B.dimeScaleCap, this.dime) * fx.per; break; case 'Belly': v = h.belly * fx.per; break; } return Math.floor(v / Math.max(1, fx.div)); }
  foesFor(sel, tf) { return sel === 'AllEnemies' ? this.aliveF() : sel === 'RandomEnemy' ? [this.randomFoe()].filter(Boolean) : tf && tf.hp > 0 ? [tf] : []; }
  heroesFor(sel, h, th) { return sel === 'Self' ? [h] : sel === 'AllHeroes' ? this.aliveH() : sel === 'OtherHeroes' ? this.aliveH().filter(o => o !== h) : sel === 'MostWounded' ? [this.mostWounded()].filter(Boolean) : [th || h]; }
  apply(h, c, fx, tf, th, picked, x, st) {
    if (fx.ifEx && !h.exTurn) return;
    if (fx.ifFirst && !this.playsFirst(h)) return;
    if (fx.ifShadow && !h.shadow) return;
    const n = this.value(c, fx) + this.scaleOf(h, c, fx, tf, st.counted), hits = fx.x ? x : fx.hits, sword = c.def.id === 'epee', aoe = (c.def.id === 'babiole' && this.power(h, 'BabioleAoe')) || (sword && this.power(h, 'SwordAoe'));
    const say = (k, t, o) => this.emit(k, Object.assign({ actor: h.id, text: t }, o));
    switch (fx.op) {
      case 'Damage': case 'Drain': for (let i = 0; i < hits && !this.over; i++) for (const f of this.foesFor(aoe ? 'AllEnemies' : fx.sel, tf)) { let v = n; if (fx.scale === 'DoubleIfMarked' && f.marks[fx.suit] > 0) v *= 2; const dealt = this.hitFoe(h, f, v, !this.fiole, c.def.vfx || c.def.id); if (fx.op === 'Drain' && dealt > 0) this.heal(h, dealt); if (sword && f.hp > 0 && this.power(h, 'SwordGash')) this.addMark(h, f, 0, this.power(h, 'SwordGash')); if (f.hp <= 0 && c.def.killGrow > 0 && !c.token) { c.perm = (c.perm || 0) + c.def.killGrow; say('Buffed', c.def.name + ' grandit pour toute la partie : +' + c.def.killGrow + ' dégâts.', { target: h.id, vfx: 'trophee' }); } } break;
      case 'LoseHp': for (const t of this.heroesFor(fx.sel, h, th)) { const hb = t.hp; this.loseHpHero(t, fx.n, c.def.name); if (t === h) h.selfBled = (h.selfBled || 0) + hb - t.hp; const bf = t === h && h.hp > 0 ? this.power(h, 'BleedForce') : 0; if (bf) { h.force += bf; say('Buffed', h.name + ' gagne ' + bf + ' Force (Sang Chaud).', { target: h.id, amount: bf, vfx: 'force' }); } } break;
      case 'Forge': this.doForge(h, n); break;
      case 'Recall': this.recallSword(h); break;
      case 'EchoNext': h.echo += Math.max(1, fx.n); say('Buffed', 'La prochaine carte de ' + h.name + ' sera jouée deux fois.', { target: h.id, vfx: 'bis' }); break;
      case 'CopyPick': { const p = picked && h.hand.includes(picked) && canCopy(picked) ? picked : this.autoPickBest(h); if (p) this.copyToHand(h, p); break; }
      case 'CopyHand': for (const p of h.hand.filter(canCopy)) this.copyToHand(h, p); break;
      case 'CopyAllyLast': { const last = this.lastAllyCard(h); if (last && canCopy(last)) this.copyToHand(h, last); else this.drawCards(h, 1); break; }
      case 'GiveCard': { if (!th || th === h || th.hp <= 0) break; const p = picked && h.hand.includes(picked) ? picked : this.autoPickGive(h); if (!p) break; h.hand.splice(h.hand.indexOf(p), 1); (th.hand.length < B.maxHand ? th.hand : th.discard).push(p); say('CardAdded', h.name + ' glisse une carte à ' + th.name + '.', { target: th.id, vfx: 'passe' }); this.emit('CardAdded', { actor: h.id, target: th.id, card: p.def.id, vis: 'Private', forP: th.id, text: h.name + ' t\'a glissé ' + p.def.name + '.' }); break; }
      case 'Light': for (let i = 0; i < Math.max(1, fx.n); i++) this.light(h, fx.candle); break;
      case 'Blow': for (let i = 0; i < Math.max(1, fx.n) && !this.over; i++) this.blow(h, tf); break;
      case 'CandlesAct': this.candlesAct(h, Math.max(1, fx.n)); break;
      case 'Flame': h.flame += n; say('Buffed', 'Les cierges de ' + h.name + ' brûlent plus fort (+' + n + ' Flamme).', { target: h.id, amount: n, vfx: 'flamme' }); break;
      case 'ExhaustCurses': for (const p of h.hand.filter(q => q.def.kind === 'Malediction')) { h.hand.splice(h.hand.indexOf(p), 1); this.exhaustCard(h, p); st.counted++; } break;
      case 'TakeCurses': if (th) for (const p of th.hand.filter(q => q.def.kind === 'Malediction')) { th.hand.splice(th.hand.indexOf(p), 1); th.exhausted.push(p); st.counted++; say('Exhausted', h.name + ' prend sur lui : ' + p.def.name + ' quitte la main de ' + th.name + '.', { target: th.id, card: p.def.id, vfx: 'mue' }); } break;
      case 'VoiceShield': this.voiceShield = this.round; say('Buffed', 'Silence dans les rangs : jusqu\'au prochain tour, aucune Voix ne porte.', { vfx: 'silence_rangs' }); break;
      case 'Mark': for (let i = 0; i < hits; i++) for (const f of this.foesFor(fx.sel, tf)) this.addMark(h, f, fx.suit, n); break;
      case 'Armor': if (h.shadow && !this.fiole) { this.shadowStrike(h, fx, tf, n); break; } for (const t of this.heroesFor(fx.sel, h, th)) this.gainArmor(t, n, t === h && !this.fiole); break;
      case 'Heal': if (h.shadow && !this.fiole) { this.shadowStrike(h, fx, tf, n); break; } for (const t of this.heroesFor(fx.sel, h, th)) this.heal(t, n); break;
      case 'Form': this.setForm(h, fx.n); break;
      case 'Summon': this.summon(h, fx.card); break;
      case 'Bite': if (!h.familiar) { if (fx.card) this.summon(h, fx.card); } else if (fx.x) { if (x > 0) this.familiarBite(h, tf, x); } else this.familiarBite(h, tf, Math.max(1, fx.n)); break;
      case 'Feed': if (!h.familiar) { if (fx.card) this.summon(h, fx.card); } else this.feed(h, n, fx.per); break;
      case 'Devour': this.devour(h); break;
      case 'Gobble': for (const gf of (fx.sel === 'AllEnemies' ? this.aliveF() : tf && tf.hp > 0 ? [tf] : [])) this.gobble(h, gf); break;
      case 'Swallow': this.swallow(h); break;
      case 'Knife': if (tf && tf.hp > 0) { for (const o of this.foes) if (o.knifeCard === c) { o.knifeBy = -1; o.knifeCard = null; } tf.knifeBy = h.id; tf.knife = n; tf.knifeCard = c; say('Buffed', h.name + ' plante son couteau dans ' + tf.name + ' : ' + n + ' dégâts à chaque carte qu\'il joue.', { target: tf.id, card: c.def.id, amount: n, vfx: 'couteau_plante' }); } break;
      case 'Draw': for (const t of this.heroesFor(fx.sel, h, th)) this.drawCards(t, n); break;
      case 'Energy': for (const t of this.heroesFor(fx.sel, h, th)) { t.energy += n; say('Buffed', t.name + ' gagne ' + n + ' énergie.', { target: t.id, amount: n, vfx: 'energie' }); } break;
      case 'Force': for (const t of this.heroesFor(fx.sel, h, th)) { t.force += n; say('Buffed', t.name + ' gagne ' + n + ' Force.', { target: t.id, amount: n, vfx: 'force' }); } break;
      case 'TempForce': for (const t of this.heroesFor(fx.sel, h, th)) { t.tempForce += n; say('Buffed', t.name + ' gagne ' + n + ' Force pour ce tour.', { target: t.id, amount: n, vfx: 'force' }); } break;
      case 'Sap': for (const f of this.foesFor(fx.sel, tf)) { f.sap += n; say('Weakened', f.name + ' perd ' + n + ' Force ce tour.', { target: f.id, amount: n, vfx: 'sape' }); } break;
      case 'FoeForce': for (const f of this.foesFor(fx.sel, tf)) f.force += n; say('Buffed', 'Les anges gagnent ' + n + ' Force.', { vfx: 'tapage' }); break;
      case 'Weak': for (const f of this.foesFor(fx.sel, tf)) { f.weak += n; say('Weakened', f.name + ' est Affaibli (' + f.weak + ').', { target: f.id, vfx: 'affaibli' }); } break;
      case 'Thorns': h.thorns += n; break; case 'TempThorns': h.tempThorns += n; break;
      case 'Taunt': if (fx.sel === 'Target') { if (!th || th === h || th.hp <= 0) break; th.guardedBy = h.id; say('Taunting', h.name + ' se met devant ' + th.name + ' : il encaisse à sa place ce tour.', { target: th.id, vfx: 'provocation' }); break; } h.taunt = true; say('Taunting', h.name + ' se met devant tout le monde : il encaisse tous les coups.', { target: h.id, vfx: 'provocation' }); break;
      case 'AddCard': for (const t of this.heroesFor(fx.sel, h, th)) this.addCard(t, fx.card, n, 'hand'); break;
      case 'DiscardPick': for (let i = 0; i < fx.n && h.hand.length; i++) { const p = i === 0 && picked && h.hand.includes(picked) ? picked : this.autoPick(h, true); this.discardFromHand(h, p, tf); st.counted++; } break;
      case 'DiscardHand': for (const p of h.hand.slice()) { this.discardFromHand(h, p, tf); st.counted++; } break;
      case 'ExhaustPick': for (let i = 0; i < fx.n && h.hand.length; i++) { const p = i === 0 && picked && h.hand.includes(picked) ? picked : this.autoPick(h, false); h.hand.splice(h.hand.indexOf(p), 1); this.exhaustCard(h, p); st.counted++; } break;
      case 'ExhaustRandom': if (h.hand.length) { const p = h.hand[this.rng.next(h.hand.length)]; h.hand.splice(h.hand.indexOf(p), 1); this.exhaustCard(h, p); st.counted++; } break;
      case 'ExhaustHand': for (const p of h.hand.slice()) { h.hand.splice(h.hand.indexOf(p), 1); this.exhaustCard(h, p); st.counted++; } break;
      case 'DoubleArmor': this.gainArmor(h, h.armor, true); break;
      case 'GiveArmorEqual': if (th) this.gainArmor(th, h.armor, false); break;
      case 'Expose': if (tf) { tf.exposedBy = h.id; say('Weakened', tf.name + ' est tenu : il subit le double des dégâts des autres joueurs ce tour.', { target: tf.id, vfx: 'langue' }); } break;
      case 'Relay': if (tf) tf.relayBy = h.id; break;
      case 'Decoction': if (th) { th.burnOnHit += fx.n; say('Buffed', 'Les Attaques de ' + th.name + ' posent ' + fx.n + ' Brûlures ce tour.', { target: th.id, vfx: 'decoction' }); } break;
      case 'DoubleMark': if (tf && tf.marks[fx.suit] > 0) this.addMark(h, tf, fx.suit, tf.marks[fx.suit]); break;
      case 'TriggerBurn': for (const f of this.aliveF()) if (f.marks[1] > 0) this.loseHpFoe(f, f.marks[1], 'epidemie', 'La Brûlure de ' + f.name + ' se déclenche : ' + f.marks[1] + '.'); break;
      case 'BurnExplode': if (tf && tf.marks[1] > 0) { const b = tf.marks[1]; tf.marks[1] = 0; say('MarksConsumed', 'La Brûlure de ' + tf.name + ' part en fumée.', { target: tf.id, amount: b, vfx: 'combustion' }); this.hitFoe(h, tf, b * Math.max(1, fx.per), false, 'combustion'); } break;
      case 'ConsumeMarks': if (tf) this.consume(h, tf); break;
      case 'ClearMarksAll': for (const f of this.aliveF()) this.consume(h, f); break;
      case 'CashGage': if (tf && tf.marks[3] > 0) { const g = tf.marks[3]; tf.marks[3] = 0; say('MarksConsumed', h.name + ' empoche le Gage de ' + tf.name + '.', { target: tf.id, amount: g, vfx: 'main_basse' }); this.gainArmor(h, g, true); } break;
      case 'RetainHand': for (const t of this.heroesFor(fx.sel, h, th)) t.retainAll = true; break;
      case 'DrawNext': for (const t of this.heroesFor(fx.sel, h, th)) t.drawNext += fx.n; say('Buffed', 'Au prochain tour : ' + fx.n + ' cartes de plus pour tous.', { vfx: 'veillee' }); break;
      case 'DrawLessNext': for (const t of this.heroesFor(fx.sel, h, th)) t.drawNext -= fx.n; say('Cursed', 'Les alliés de ' + h.name + ' piocheront ' + fx.n + ' carte de moins.', { vfx: 'tapage' }); break;
      case 'EnergyNext': for (const t of this.heroesFor(fx.sel, h, th)) t.energyNext += fx.n; break;
      case 'HealWoundedAny': { const w = [...this.aliveH(), ...this.aliveF()].filter(f => f.hp < f.maxHp).sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0]; if (w && w.hero) this.heal(w, n); else if (w) { const v = Math.min(n, w.maxHp - w.hp); w.hp += v; say('Healed', w.name + ' est soigné de ' + v + '.', { target: w.id, amount: v, vfx: 'soin' }); } break; }
      case 'LoseArmor': for (const t of this.heroesFor(fx.sel, h, th)) t.armor = Math.max(0, t.armor - fx.n); say('Cursed', 'Les alliés de ' + h.name + ' perdent ' + fx.n + ' Armure.', { vfx: 'tapage' }); break;
      case 'Seal': h.sealed = true; say('Buffed', h.name + ' ferme la porte : ce tour, ses alliés ne peuvent rien jouer sur lui.', { target: h.id, vfx: 'porte' }); break;
      case 'HoldHand': if (th && th !== h) { th.heldBy = h.id; say('Buffed', h.name + ' tient la main de ' + th.name + ' : ce tour, il ne peut pas tomber.', { target: th.id, vfx: 'moufle' }); } break;
      case 'Bell': this.bell = this.round; say('Cursed', 'La cloche sonne : jusqu\'au prochain tour, chaque attaque ennemie frappe tous les héros.', { vfx: 'cloche' }); break;
      case 'HalveHp': if (tf && tf.hp > 0) { const cut = Math.max(1, Math.floor(tf.hp * (tf.def.unstoppable ? Math.floor(fx.n / 2) : fx.n) / 100)); this.loseHpFoe(tf, cut, 'neuf_heures', tf.name + ' est coupé : ' + cut + ' PV.'); } break;
      case 'Pierce': for (const f of this.foesFor(fx.sel, tf).slice()) this.loseHpFoe(f, n, 'rayon_laser', f.name + ' perd ' + n + ' PV : le rayon passe à travers son Armure.'); break;
      case 'Lift': if (tf && tf.hp > 0) { if (tf.def.unstoppable) { tf.weak += fx.n; say('Ovni', tf.name + ' est trop lourd pour le rayon : il est Affaibli (' + tf.weak + ').', { target: tf.id, vfx: 'rayon_tracteur', amount: 0 }); } else { tf.stunned = true; say('Ovni', tf.name + ' est soulevé du sol : il perd son prochain coup.', { target: tf.id, vfx: 'rayon_tracteur', amount: 1 }); } } break;
      case 'Probe': if (th) { const seen = th.hand.map(q => q.def.name + (q.up ? '+' : '')); say('Ovni', 'La Sonde montre la main de ' + th.name + ' : ' + (seen.length ? seen.join(', ') : 'rien') + '.', { target: th.id, vfx: 'sonde', seen }); } break;
      case 'Signal': if (tf && tf.hp > 0) { say('Ovni', 'Le Signal : ' + tf.name + ' reçoit les quatre Marques d\'un coup.', { target: tf.id, vfx: 'signal' }); for (const s of [0, 1, 2, 3]) if (tf.hp > 0) this.addMark(h, tf, s, Math.max(1, fx.n || 3)); } break;
      case 'CutCard': { const pool = h.deck.filter(q => q !== c && !h.cut.includes(q)); if (!pool.length) break; const lost = pool[this.rng.next(pool.length)]; h.cut.push(lost); for (const pile of ['draw', 'hand', 'discard', 'exhausted']) { const i = h[pile].indexOf(lost); if (i >= 0) h[pile].splice(i, 1); } say('Cursed', lost.def.name + ' est coupée du deck de ' + h.name + ' : elle ne reviendra pas de la partie.', { target: h.id, vfx: 'coupe' }); break; }
      case 'Revive': if (th && th.hp <= 0) { th.hp = Math.max(1, Math.floor(th.maxHp * fx.n / 100)); if (B.healOnlyFightWounds && !this.fiole) th.hp = Math.max(1, Math.min(th.hp, th.startHp)); th.ended = true; say('Revived', th.name + ' se relève.', { target: th.id, vfx: 'resurrection' }); } else if (th) this.heal(th, Math.max(1, Math.floor(th.maxHp * fx.n / 200))); break;
    }
  }
  // ----- qui encaisse (Provocation, La Porte) -----
  guardian(h) { if (!h) return null; const g = h.guardedBy >= 0 ? this.heroes[h.guardedBy] : null; if (g && g.hp > 0 && g !== h) return g; return this.aliveH().find(x => x.taunt) || h; }
  // ----- les deux formes du Hibou -----
  shadowTargets(h, fx, tf) { if (fx.sel === 'AllHeroes' || fx.sel === 'OtherHeroes' || this.power(h, 'ShadowAoe')) return this.aliveF(); const f = tf && tf.hp > 0 ? tf : this.weakestFoe(); return f ? [f] : []; }
  shadowAmount(n) { return Math.floor(n * B.shadowPercent / 100); }
  shadowNote(h, c) { if (!h) return null; let sh = h.shadow; const parts = []; for (const fx of c.def.fx) { if (fx.op === 'Form') { sh = fx.n === 2 ? !sh : fx.n === 1; continue; } if (!sh || (fx.op !== 'Armor' && fx.op !== 'Heal')) continue; const all = fx.sel === 'AllHeroes' || fx.sel === 'OtherHeroes' || this.power(h, 'ShadowAoe'); parts.push(this.shadowAmount(this.value(c, fx)) + ' dégâts ' + (all ? 'à tous les anges' : 'à un ange')); } return parts.length ? 'En Ombre : ' + parts.join(', puis ') + '.' : null; }
  shadowStrike(h, fx, tf, n) { for (const f of this.shadowTargets(h, fx, tf)) if (!this.over) this.hitFoe(h, f, this.shadowAmount(n), true, 'ombre'); }
  setForm(h, mode) {
    const shadow = mode === 2 ? !h.shadow : mode === 1; if (shadow === h.shadow) return; h.shadow = shadow;
    if (shadow) { h.shadowPlays = 0; this.emit('Buffed', { actor: h.id, target: h.id, amount: 1, vfx: 'forme_ombre', text: h.name + ' passe en Ombre : l\'Armure et les soins de ses cartes deviennent des dégâts.' }); }
    else { const dawn = h.shadowPlays * B.dawnArmorPerCard; h.shadowPlays = 0; this.emit('Buffed', { actor: h.id, target: h.id, amount: dawn, vfx: 'forme_lumiere', text: h.name + ' revient en Lumière' + (dawn > 0 ? ' : ' + dawn + ' Armure pour chaque héros.' : '.') }); if (dawn > 0) for (const t of this.aliveH()) this.gainArmor(t, dawn, false); }
    const fe = this.power(h, 'FormEnergy'); if (fe > 0 && !h.formSwitched) { h.energy += fe; this.emit('Buffed', { actor: h.id, target: h.id, amount: fe, vfx: 'energie', text: h.name + ' gagne ' + fe + ' énergie (Pénombre).' }); this.drawCards(h, 1); }
    h.formSwitched = true;
  }
  // ----- la règle propre à chaque ange (ArcanaTraits.cs ; ici les six anges de la démo) -----
  withTrait(t) { return this.foes.filter(f => f.hp > 0 && f.def.trait === t); }
  eyeCount() { return 1 + Math.max(1, this.aliveH().length); }
  cardCap() { const o = this.withTrait('DouzeYeux')[0]; return o ? o.def.traitValue * Math.max(1, this.aliveH().length) : 0; }
  traitHitBonus(f) { let b = 0; for (const o of this.withTrait('Rappel')) if (o !== f) b += o.def.traitValue; return b; }
  ruleState(f) { if (f.hp <= 0) return ''; switch (f.def.trait) { case 'MilleYeux': return f.counter > 0 ? 'Yeux ouverts : ' + f.counter : 'Tous ses yeux sont fermés'; case 'DouzeYeux': return 'Cartes de la table : ' + this.cardsRound + ' / ' + this.cardCap(); case 'NoteTenue': return f.hitRound ? 'Souffle coupé' : 'Tient sa note'; case 'CinqDoigts': { const n = this.fingers(f), k = this.finger(f), j = this.heroes.find(x => x.hp > 0 && x.jailed > 0); return (n > 1 ? 'Doigts levés : ' + n : 'Poing fermé') + (k >= 0 && k < 5 ? '. Ce tour : ' + FINGERS[k] : '') + (j ? '. ' + j.name + ' est enfermé : encore ' + f.cage + ' dégâts pour le libérer (' + j.jailed + ' tour' + (j.jailed > 1 ? 's' : '') + ' au plus)' : ''); } case 'Echo': return f.bigHit > 0 ? 'Répétera ' + Math.floor(f.bigHit * f.def.traitValue / 100) + ' à ' + this.heroes[f.bigHitBy].name : ''; default: return ''; } }
  checkSummons(f) { const d = f.def; if (!d.summonPct || !d.summonId || f.hp <= 0 || this.over) return; const lost = Math.floor((f.maxHp - f.hp) * 100 / Math.max(1, f.maxHp)); while (f.summons < (d.summonOnce ? 1 : Math.floor(99 / d.summonPct)) && lost >= d.summonPct * (f.summons + 1)) { f.summons++; for (let i = 0; i < Math.max(1, d.summonCount); i++) { if (this.aliveF().length >= 5) break; const n = this.addFoe(d.summonId); this.emit('Summoned', { actor: f.id, target: n.id, vfx: 'renfort', text: f.name + ' appelle : ' + n.name + ' arrive.' }); } } }
  traitBeforeMove(f) {
    const d = f.def;
    if (d.trait === 'CinqDoigts') { this.refreshFingers(f); if (f.flinch) { this.emit('Flinch', { target: f.id, vfx: 'doigt_secoue', text: f.name + ' secoue ses doigts : elle ne fait rien ce tour.' }); return false; } const k = this.finger(f); if (k >= 0 && k < 5) this.emit('Finger', { actor: f.id, target: f.intentTarget, amount: k, vfx: 'doigt_' + FKEYS[k], text: f.name + ' joue ' + FINGERS[k] + '.' }); return true; }
    if (d.trait === 'Echo') { const t = this.heroes[f.bigHitBy], back = Math.floor(f.bigHit * d.traitValue / 100); if (t && t.hp > 0 && back > 0) { this.emit('Cursed', { actor: f.id, target: t.id, amount: back, vfx: 'echo', text: f.name + ' répète le plus gros coup du tour : ' + back + ' pour ' + t.name + '.' }); this.hitHero(f, t, back); } return f.hp > 0; }
    if (d.trait === 'NoteTenue' && !f.hitRound) { const w = this.aliveF().filter(o => o.hp < o.maxHp).sort((a, b) => Math.floor(a.hp * 100 / a.maxHp) - Math.floor(b.hp * 100 / b.maxHp))[0]; if (w) { const v = Math.min(Math.floor(d.traitValue * this.encHp / 100), w.maxHp - w.hp); w.hp += v; this.emit('Healed', { actor: f.id, target: w.id, amount: v, vfx: 'note_tenue', text: f.name + ' a tenu sa note : ' + w.name + ' récupère ' + v + '.' }); } }
    return true;
  }
  // ----- la Main de Dieu (ArcanaTraits.cs) -----
  fingers(f) { return Math.max(1, 5 - Math.floor((f.maxHp - f.hp) * 5 / Math.max(1, f.maxHp))); }
  // La Main de Dieu : un doigt par tour, dans l'ordre, chacun son coup (le schéma de l'ange, dans le même ordre).
  finger(f) { return f.def.trait !== 'CinqDoigts' || f.hp <= 0 || f.flinch ? -1 : this.fingers(f) <= 1 ? 5 : Math.max(0, f.mode); }
  freeH() { return this.heroes.filter(h => h.hp > 0 && !(h.jailed > 0)); }
  cageSize(f) { return Math.max(1, Math.floor(f.maxHp * B.cagePercent / 100)); }
  fingerTarget(f, k) { const free = this.freeH(); if (!free.length) return null; if (k === 0) return free.slice().sort((a, b) => b.hp - a.hp || a.id - b.id)[0]; if (k === 4) return free.slice().sort((a, b) => a.hp - b.hp || a.id - b.id)[0]; if (k === 1) { const o = free.filter(h => h.id !== f.bound); return o.length ? o[this.rng.next(o.length)] : free[0]; } return null; }
  planFinger(f) { if (f.def.trait !== 'CinqDoigts' || f.hp <= 0) return; f.flinch = false; const n = this.fingers(f); f.mode = f.mode + 1 < n ? f.mode + 1 : 0; const t = n > 1 ? this.fingerTarget(f, f.mode) : null; f.intentTarget = t ? t.id : -1; this.refreshFingers(f); }
  isShown(t) { return !!t && this.freeH().length > 1 && this.foes.some(f => f.hp > 0 && f.def.trait === 'CinqDoigts' && !f.flinch && f.intent && f.intent.op === 'Attack' && f.intentTarget === t.id); }
  refreshFingers(f) {
    if (f.def.trait !== 'CinqDoigts' || f.hp <= 0) return; const n = this.fingers(f);
    while (f.counter > n) {
      f.counter--; const folded = f.counter, cancel = !!f.shape && !this.foesActing && !f.flinch && f.mode === folded; if (cancel) f.flinch = true;
      this.emit('Fingers', { target: f.id, amount: f.counter, cancel, vfx: f.counter > 1 ? 'doigt_replie' : 'poing', text: f.name + ' replie ' + FINGERS[folded] + (f.counter > 1 ? '' : ' et ferme le poing') + '.' + (cancel ? ' Son coup est annulé.' : '') });
      if (folded === 1) this.releaseAll("L'Index se replie : {0} est libre.");
    }
    if (!f.shape) return;
    if (f.flinch) { f.intent = { op: 'Wait', n: 0, hits: 1 }; f.intentTarget = -1; return; }
    if (n <= 1) { f.intent = { op: 'AttackAll', n: f.def.traitValue, hits: 1 }; f.intentTarget = -1; return; }
    const k = Math.max(0, Math.min(f.mode, n - 1)); let m = f.def.pattern[k];
    if (m.op === 'Attack' || m.op === 'Point') {
      let t = this.heroes[f.intentTarget]; if (!t || t.hp <= 0 || t.jailed > 0) t = this.fingerTarget(f, k); f.intentTarget = t ? t.id : -1;
      if (m.op === 'Point' && this.freeH().length < 2) m = { op: 'Attack', n: f.def.pattern[4].n, hits: 1 };
    } else f.intentTarget = -1;
    f.intent = m;
  }
  cageDamage(by, f, dealt) { if (f.def.trait !== 'CinqDoigts' || !(f.cage > 0) || dealt <= 0) return; if (!this.heroes.some(h => h.hp > 0 && h.jailed > 0)) { f.cage = 0; return; } if (by && !(by.jailed > 0)) by.jailBreak += Math.min(dealt, f.cage); f.cage -= dealt; if (f.cage <= 0) this.releaseAll('La prise cède : {0} est libre, et il peut jouer.'); }
  releaseAll(text) { for (const f of this.foes) f.cage = 0; for (const h of this.heroes) if (h.jailed > 0) { h.jailed = 0; if (h.hp > 0) this.emit('Freed', { target: h.id, vfx: 'libere', text: text.replace('{0}', h.name) }); } }
  // ----- les familiers du Serpent (ArcanaFamiliars.cs) -----
  biteOf(q) { return q.def.bite + q.bonus; }
  summon(h, id) { const def = DATA.familiars[id || 'couleuvre']; if (!h || h.hp <= 0 || !def) return; const bonus = h.familiar ? h.familiar.bonus + 1 : 0; h.familiar = { def, hp: def.hp, maxHp: def.hp, bonus }; this.emit('Familiar', { actor: h.id, target: h.id, amount: def.hp, card: def.id, vfx: 'familier_' + def.id, text: h.name + ' invoque ' + def.name + ' (' + def.hp + ' PV, Morsure ' + this.biteOf(h.familiar) + ').' }); }
  feed(h, hp, bite) { const q = h && h.familiar; if (!q || (hp <= 0 && bite <= 0)) return; q.maxHp += Math.max(0, hp); q.hp += Math.max(0, hp); q.bonus += Math.max(0, bite); this.emit('Familiar', { actor: h.id, target: h.id, amount: hp, card: q.def.id, vfx: 'familier_nourri', text: q.def.name + ' est nourri' + (hp > 0 ? ' : +' + hp + ' PV' : '') + (bite > 0 ? (hp > 0 ? ', +' : ' : +') + bite + ' Morsure' : '') + ' (' + q.hp + ' PV, Morsure ' + this.biteOf(q) + ').' }); }
  familiarBite(h, tf, times) {
    const q = h && h.familiar; if (!q) return;
    for (let i = 0; i < Math.max(1, times) && !this.over && h.familiar === q; i++) {
      let prey = q.def.all ? this.aliveF() : []; if (!q.def.all) { const f = tf && tf.hp > 0 ? tf : this.weakestFoe(); if (f) prey = [f]; } if (!prey.length) return;
      this.emit('Familiar', { actor: h.id, target: prey[0].id, amount: this.biteOf(q), card: q.def.id, vfx: 'familier_mord', text: q.def.name + ' mord' + (q.def.all ? ' tous les anges.' : ' ' + prey[0].name + '.') });
      for (const f of prey) { if (this.over) break; this.hitFoe(h, f, this.biteOf(q), false, 'morsure_familier'); if (f.hp > 0 && q.def.burn > 0) this.addMark(h, f, 1, q.def.burn); if (f.hp > 0 && q.def.weak > 0) { f.weak += q.def.weak; this.emit('Weakened', { actor: h.id, target: f.id, amount: q.def.weak, vfx: 'faible', text: f.name + ' est Affaibli.' }); } }
    }
  }
  devour(h) { const q = h && h.familiar; if (!q) return; h.familiar = null; this.emit('Familiar', { actor: h.id, target: h.id, amount: q.hp, card: q.def.id, vfx: 'familier_avale', text: h.name + ' ravale ' + q.def.name + '.' }); this.heal(h, q.hp); this.swallow(h); }
  // « Gober » : le Serpent avale tout rond un ange à qui il reste un tiers de sa vie ou moins. Un gardien est trop gros : une bouchée par tour.
  gobbleLimit(h, f) { return !f || f.def.unstoppable ? 0 : Math.floor(f.maxHp * B.gobblePercent / 100); }
  gobble(h, f) {
    if (!f || f.hp <= 0 || this.over) return false;
    if (f.def.unstoppable) { if (!B.gobbleBite || h.bitRound === this.round || h.hp <= 0) return false; h.bitRound = this.round; this.addCard(h, 'bouchee', 1, 'hand'); this.emit('Buffed', { actor: h.id, target: f.id, card: 'bouchee', vfx: 'bouchee', text: f.name + ' est trop gros pour être avalé : ' + h.name + ' lui arrache une Bouchée.' }); return true; }
    if (f.hp > this.gobbleLimit(h, f)) return false;
    this.emit('Damaged', { actor: h.id, target: f.id, amount: f.hp, vfx: 'gobe', text: h.name + ' avale ' + f.name + ' tout rond.' });
    f.armor = 0; f.hp = 0; this.onFoeDeath(f);
    if (h.hp > 0) { this.addCard(h, 'bouchee', 1, 'hand'); this.emit('Buffed', { actor: h.id, target: h.id, card: 'bouchee', vfx: 'bouchee', text: 'Une Bouchée arrive dans la main de ' + h.name + '.' }); }
    return true;
  }
  swallow(h) { h.swallowed++; h.belly = Math.min(B.bellyMax, h.belly + 1); if (h.load) h.load.belly = h.belly; this.emit('Buffed', { actor: h.id, target: h.id, amount: h.belly, vfx: 'ventre', text: h.name + ' avale une Bouchée : Ventre ' + h.belly + '.' }); const aoe = this.power(h, 'SwallowAoe'); if (aoe) for (const sf of this.aliveF()) this.hitFoe(h, sf, aoe, false, 'digestion'); const dr = this.power(h, 'SwallowDraw'); if (dr && !this.over) this.drawCards(h, dr); }
  familiarAbsorb(f, t, dealt) { const q = t.familiar; if (!q || dealt <= 0) return dealt; const took = Math.min(q.hp, dealt); q.hp -= took; this.emit('Familiar', { actor: f.id, target: t.id, amount: took, card: q.def.id, vfx: 'familier_encaisse', text: q.def.name + ' prend le coup à la place de ' + t.name + ' : ' + took + (q.hp > 0 ? ' (' + q.hp + ' PV restants).' : '.') }); if (q.hp <= 0) { t.familiar = null; this.emit('Familiar', { actor: f.id, target: t.id, card: q.def.id, vfx: 'familier_tombe', text: q.def.name + ' tombe.' }); } return dealt - took; }
  // ----- reliques (ArcanaRelics.cs) -----
  relicsPrepare(h) { for (const r of h.relics) for (const e of r.fx) { if (e.kind === 'Passive') h.powers[e.passive] = (h.powers[e.passive] || 0) + e.n; else if (e.kind === 'StartDraw' || e.kind === 'TurnDraw') h.drawNext += e.n; else if (e.kind === 'StartEnergy') h.energyNext += e.n; else if (e.kind === 'Voices' && h.possessed) h.voices += e.n; } }
  relicsOnTurn(h) {
    for (const r of h.relics) for (const e of r.fx) {
      if (this.over || h.hp <= 0) return; const first = this.round === 1;
      switch (e.kind) {
        case 'StartArmor': if (first) this.gainArmor(h, e.n, false); break;
        case 'StartArmorWounded': if (first) this.gainArmor(this.mostWounded() || h, e.n, false); break;
        case 'StartForce': if (first) { h.force += e.n; this.emit('Buffed', { actor: h.id, target: h.id, amount: e.n, vfx: 'force', text: h.name + ' gagne ' + e.n + ' Force (' + r.name + ').' }); } break;
        case 'StartMarkAll': if (first) for (const f of this.aliveF()) this.addMark(h, f, h.cls.suit, e.n); break;
        case 'StartBurnAll': if (first) for (const f of this.aliveF()) this.addMark(h, f, 1, e.n); break;
        case 'StartForge': if (first) this.doForge(h, e.n); break;
        case 'StartCandle': if (first) this.light(h, e.n); break;
        case 'StartBabioles': if (first) this.addCard(h, 'babiole', e.n, 'hand'); break;
        case 'StartEcho': if (first) { h.echo += e.n; this.emit('Buffed', { actor: h.id, target: h.id, vfx: 'bis', text: 'La première carte de ' + h.name + ' sera jouée deux fois (' + r.name + ').' }); } break;
        case 'StartCurseAlly': if (first) { const o = this.aliveH().filter(q => q !== h); if (!o.length) break; const t = o[this.rng.next(o.length)]; this.addCard(t, e.card || 'stigmate', e.n, 'draw'); this.emit('Cursed', { actor: h.id, target: t.id, vfx: 'relique_louche', text: r.name + ' de ' + h.name + ' sonne : une Malédiction se glisse dans la pioche de ' + t.name + '.' }); } break;
        case 'TurnArmor': this.gainArmor(h, e.n, false); break;
        case 'TurnLowHpArmor': if (h.hp * 2 <= h.maxHp) this.gainArmor(h, e.n, false); break;
        case 'TurnEnergy': if (e.every <= 1 || this.round % e.every === 0) { h.energy += e.n; if (e.every > 1) this.emit('Buffed', { actor: h.id, target: h.id, amount: e.n, vfx: 'energie', text: h.name + ' gagne ' + e.n + ' énergie (' + r.name + ').' }); } break;
        case 'TurnDraw': h.drawNext += e.n; break;
      }
    }
  }
  relicsOnArcane() { for (const h of this.aliveH()) for (const r of h.relics) for (const e of r.fx) { if (this.over) return; if (e.kind === 'ArcaneArmorAll') for (const t of this.aliveH()) this.gainArmor(t, e.n, false); else if (e.kind === 'ArcaneEnergyAll') for (const t of this.aliveH()) { t.energy += e.n; this.emit('Buffed', { actor: h.id, target: t.id, amount: e.n, vfx: 'energie', text: t.name + ' gagne ' + e.n + ' énergie (' + r.name + ').' }); } } }
  // ----- fioles (ArcanaFioles.cs) : gratuites, à usage unique, à boire, à tendre à un allié ou à lancer -----
  canUseFiole(id, slot, tid = -1) { const h = this.heroes[id]; if (this.over || this.announcing || !h || h.hp <= 0 || h.ended || h.jailed > 0 || slot < 0 || slot >= h.fioles.length) return false; const f = h.fioles[slot], t = this.find(tid); if (f.aim === 'Enemy') return !!t && !t.hero && t.hp > 0; if (f.aim === 'Ally') return !!t && !!t.hero && (t.hp > 0 || f.fx.some(e => e.op === 'Revive')) && !(t.sealed && t !== h); return true; }
  useFiole(id, slot, tid = -1) {
    if (!this.canUseFiole(id, slot, tid)) return false; const h = this.heroes[id], f = h.fioles[slot]; h.fioles.splice(slot, 1);
    const tf = f.aim === 'Enemy' ? this.find(tid) : null, dr = f.aim === 'Ally' ? this.find(tid) : h;
    const how = f.aim === 'Enemy' ? h.name + ' lance ' + f.name + ' sur ' + tf.name + '.' : dr !== h ? h.name + ' fait boire ' + f.name + ' à ' + dr.name + '.' : f.aim === 'Ally' ? h.name + ' boit ' + f.name + '.' : h.name + ' débouche ' + f.name + '.';
    this.emit('Fiole', { actor: h.id, target: tf ? tf.id : dr.id, vfx: f.louche ? 'fiole_louche' : 'fiole', fiole: f.id, text: how });
    this.fiolesUsed.push([h.id, f.id]); if (f.louche) this.loucheFiole.push(h.id);
    const inst = { def: { id: 'fiole_' + f.id, name: f.name, fx: f.fx, vfx: 'fiole', cost: 0 }, up: false, kept: 0, bonus: 0, token: true, perm: 0 }, st = { counted: 0 };
    this.fiole = true;
    try { for (const fx of f.fx) { if (this.over) break; if (fx.op === 'Revive') { if (dr.hp <= 0) { dr.hp = Math.max(1, Math.floor(dr.maxHp * fx.n / 100)); dr.ended = true; this.emit('Revived', { actor: dr.id, target: dr.id, amount: dr.hp, vfx: 'resurrection', text: dr.name + ' se relève.' }); } else this.heal(dr, Math.max(1, Math.floor(dr.maxHp * fx.n / 200))); continue; } this.apply(dr, inst, Object.assign({ scale: 'None', per: 0, div: 1, x: false, noUp: true }, fx), tf, dr, null, 0, st); } } finally { this.fiole = false; }
    this.checkEnd(); if (!this.over && h.hp <= 0 && this.heroes.every(o => o.ended || o.hp <= 0)) this.endHeroPhase();
    return true;
  }
  // ----- la refonte : Forge, Double, Cierges (ArcanaPlans.cs) -----
  playsFirst(h) { return !this.heroes.some(o => o !== h && o.played > 0); }
  candleSlots(h) { return B.candleSlots + this.power(h, 'CandleSlot'); }
  lastAllyCard(h) { let best = null; const worth = c => c.def.cost * 10 + (RANK[c.def.rarity] || 0); for (const [who, c] of this.playedRound) { if (who === h.id || !canCopy(c) || c.def.costX) continue; if (!best || worth(c) >= worth(best)) best = c; } return best; }
  doForge(h, n) { if (h.hp <= 0 || n <= 0) return; h.forge += n; const has = [...h.hand, ...h.draw, ...h.discard].some(c => c.def.id === 'epee'); this.emit('Buffed', { actor: h.id, target: h.id, amount: n, vfx: 'forge', text: h.name + ' forge : L\'Épée gagne ' + n + ' dégâts (' + (B.swordDamage + h.forge) + ').' }); if (!has) this.addCard(h, 'epee', 1, 'hand'); }
  recallSword(h) { const s = [...h.draw, ...h.discard].find(c => c.def.id === 'epee'); if (!s) { if (!h.hand.some(c => c.def.id === 'epee')) this.addCard(h, 'epee', 1, 'hand'); return; } if (h.hand.length >= B.maxHand) return; for (const p of [h.draw, h.discard]) { const i = p.indexOf(s); if (i >= 0) p.splice(i, 1); } h.hand.push(s); this.emit('CardAdded', { target: h.id, amount: 1, card: 'epee', vfx: 'rappel', text: 'L\'Épée revient dans la main de ' + h.name + '.' }); }
  created(h, n) { h.created += n; const a = this.power(h, 'CreateArmor'); if (a) this.gainArmor(h, a * n, false); }
  copyToHand(h, src) { if (h.hand.length >= B.maxHand) return; const c = mk(src.def.id, src.up); c.token = true; c.free = true; c.eph = true; h.hand.push(c); this.emit('CardAdded', { actor: h.id, target: h.id, amount: 1, card: src.def.id, vfx: 'copie', text: h.name + ' reçoit une copie de ' + src.def.name + ' : elle coûte 0 et disparaît à la fin du tour.' }); this.created(h, 1); }
  autoPickBest(h) { return h.hand.filter(c => canCopy(c) && !c.def.costX).sort((a, b) => (b.def.cost * 10 + (RANK[b.def.rarity] || 0)) - (a.def.cost * 10 + (RANK[a.def.rarity] || 0)))[0] || null; }
  autoPickGive(h) { if (h.possessed) { const cu = h.hand.find(c => c.def.kind === 'Malediction'); if (cu) return cu; } return h.hand.filter(c => c.def.kind !== 'Malediction' && !c.eph && c.def.id !== 'epee').sort((a, b) => ((this.costOf(h, b) > h.energy ? 1 : 0) - (this.costOf(h, a) > h.energy ? 1 : 0)) || b.def.cost - a.def.cost)[0] || null; }
  weakestFoe() { return this.aliveF().sort((a, b) => a.hp - b.hp)[0] || null; }
  light(h, kind) { if (h.candles.length >= this.candleSlots(h)) this.blow(h, null, true); h.candles.push({ kind, charge: kind === 2 ? B.blackStart : 0 }); this.emit('Buffed', { actor: h.id, target: h.id, amount: kind, vfx: 'cierge_' + CANDLE[kind], text: h.name + ' allume un cierge ' + CANDLE[kind] + '.' }); }
  candlesAct(h, times) { for (let t = 0; t < times && !this.over; t++) for (const q of h.candles.slice()) { if (this.over) break; if (q.kind === 0) { const f = this.weakestFoe(); if (f) this.hitFoe(h, f, B.redCandle + h.flame, false, 'cierge_rouge'); } else if (q.kind === 1) this.gainArmor(this.mostWounded(), B.whiteCandle + h.flame, false, 'cierge_blanc'); else q.charge += B.blackGrow + h.flame; } }
  blow(h, tf, forced) { if (!h.candles.length) return; const q = h.candles.shift(); if (!forced && this.power(h, 'EternalCandles')) h.candles.push(q); this.emit('Buffed', { actor: h.id, target: h.id, amount: q.kind, vfx: 'souffle_' + CANDLE[q.kind], text: h.name + ' souffle un cierge ' + CANDLE[q.kind] + '.' }); if (q.kind === 0) { const f = tf && tf.hp > 0 ? tf : this.weakestFoe(); if (f) this.hitFoe(h, f, (B.redCandle + h.flame) * B.blowFactor, false, 'souffle_rouge'); } else if (q.kind === 1) { const w = this.mostWounded(); if (w) this.heal(w, B.whiteCandleHeal + h.flame); } else { for (const f of this.aliveF()) this.hitFoe(h, f, q.charge, false, 'souffle_noir'); q.charge = B.blackStart; } }
  randomFoe() { const a = this.aliveF(); return a.length ? a[this.rng.next(a.length)] : null; }
  mostWounded() { return this.aliveH().sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0]; }
  autoPick(h, forDiscard) { return h.hand.find(c => c.def.kind === 'Malediction') || (forDiscard && h.hand.find(c => c.def.sly)) || h.hand.slice().sort((a, b) => (a.def.rarity === 'Depart' ? 0 : 1) - (b.def.rarity === 'Depart' ? 0 : 1))[0]; }
  discardFromHand(h, p, tf) { h.hand.splice(h.hand.indexOf(p), 1); if (p.def.sly && !p.def.unplayable) { this.emit('Buffed', { actor: h.id, target: h.id, card: p.def.id, vfx: 'ruse', text: 'Ruse : ' + p.def.name + ' se joue toute seule.' }); this.resolve(h, p, p.def.aim === 'Enemy' ? (tf && tf.hp > 0 ? tf.id : (this.randomFoe() || {}).id) : h.id, null, 0); } else h.discard.push(p); }
  exhaustCard(h, c) { h.exhausted.push(c); this.exAny++; this.emit('Exhausted', { actor: h.id, target: h.id, card: c.def.id, vfx: 'mue' }); const a = this.power(h, 'ArmorOnExhaust'); if (a) this.gainArmor(h, a, false); if (h.familiar && this.power(h, 'ExhaustFeeds')) this.feed(h, 0, this.power(h, 'ExhaustFeeds')); const d = this.power(h, 'DrawOnExhaust'); if (d) this.drawCards(h, d); const ou = this.power(h, 'ExhaustDamageAll'); if (ou) for (const f of this.aliveF()) this.hitFoe(h, f, ou, false, 'ouroboros'); if (!h.exTurn) { h.exTurn = true; const f = this.power(h, 'DrawOnFirstExhaust'); if (f) this.drawCards(h, f); } }
  // « La peau repousse » : le Serpent n'a plus rien à piocher ; ses cartes Muées (pas les jetons ni les pouvoirs) reviennent dans sa défausse.
  skinRegrows(h) { if (!B.skinRegrows || h.cls.id !== 'serpent') return false; const back = h.exhausted.filter(q => !q.token && !q.eph && q.def.kind !== 'Pouvoir' && q.def.kind !== 'Malediction' && q.def.rarity !== 'Jeton'); if (!back.length) return false; h.exhausted = h.exhausted.filter(q => !back.includes(q)); h.discard.push(...back); this.emit('Buffed', { actor: h.id, target: h.id, amount: back.length, vfx: 'peau_repousse', text: 'La peau repousse : ' + back.length + ' carte' + (back.length > 1 ? 's' : '') + ' Muée' + (back.length > 1 ? 's reviennent' : ' revient') + ' dans le jeu de ' + h.name + '.' }); return true; }
  drawCards(h, n) { if (h.hp <= 0) return; let drawn = 0; for (let i = 0; i < n; i++) { if (h.hand.length >= B.maxHand) break; if (!h.draw.length) { if (!h.discard.length && !this.skinRegrows(h)) break; h.draw = h.discard; h.discard = []; this.shuffle(h.draw); } h.hand.push(h.draw.pop()); drawn++; } const dd = this.turnDraw ? 0 : this.power(h, 'DrawDamage'); for (let i = 0; i < drawn && dd && !this.over; i++) { const r = this.randomFoe(); if (r) this.hitFoe(h, r, dd, false, 'doigts'); } }
  addCard(h, id, n, pile) { if (h.hp <= 0) return; for (let i = 0; i < n; i++) { const c = mk(id); c.token = true; if (pile === 'hand') (h.hand.length < B.maxHand ? h.hand : h.discard).push(c); else h[pile].push(c); } if (pile === 'hand') this.created(h, n); }
  // ----- dégâts -----
  previewHit(h, f, c, amount) { let v = amount + h.force + h.tempForce + f.marks[0]; if (c && c.def.id === 'babiole') v += this.power(h, 'BabioleBonus'); if (f.exposedBy >= 0 && f.exposedBy !== h.id) v *= 2; return Math.max(0, v); }
  hitFoe(h, f, amount, attack, vfx) {
    if (f.hp <= 0) return 0; let v = amount, credit = '';
    if (attack) { const base = amount + h.force + h.tempForce + (vfx === 'babiole' ? this.power(h, 'BabioleBonus') : 0); v = base + f.marks[0]; if (f.marks[0] > 0) credit = '+' + f.marks[0] + ' Entaille'; if (f.exposedBy >= 0 && f.exposedBy !== h.id) { credit = '×2 grâce à ' + this.heroes[f.exposedBy].name; v *= 2; } f.hitBy.add(h.id); }
    v = Math.max(0, v);
    if (attack && v > 0 && f.def.trait === 'MilleYeux' && f.counter > 0) { f.counter--; this.emit('Weakened', { actor: h.id, target: f.id, amount: f.counter, vfx: 'oeil_ferme', text: f.counter > 0 ? 'Un œil de ' + f.name + ' se ferme. Il en reste ' + f.counter + '.' : 'Le dernier œil de ' + f.name + ' se ferme : frappez.' }); if (v > f.def.traitValue) { v = f.def.traitValue; credit = 'plafonné : un œil veillait'; } }
    const blocked = Math.min(f.armor, v); f.armor -= blocked; const dealt = v - blocked; f.hp = Math.max(0, f.hp - dealt);
    this.emit('Damaged', { actor: h.id, target: f.id, amount: dealt, vfx, credit, text: f.name + ' subit ' + dealt + '.' });
    if (attack) { f.hitRound = true; if (dealt > f.bigHit) { f.bigHit = dealt; f.bigHitBy = h.id; } }
    if (attack && f.hp > 0 && h.burnOnHit > 0) this.addMark(h, f, 1, h.burnOnHit);
    if (attack && f.hp > 0 && vfx === 'babiole' && this.power(h, 'BabioleGage')) this.addMark(h, f, 3, this.power(h, 'BabioleGage'));
    if (f.hp <= 0) this.onFoeDeath(f); else { this.trySeize(f); if (f.hp > 0 && !this.over) { this.cageDamage(h, f, dealt); this.refreshFingers(f); this.checkSummons(f); } }
    return dealt;
  }
  loseHpFoe(f, n, vfx, text) { if (f.hp <= 0 || n <= 0) return; f.hp = Math.max(0, f.hp - n); this.emit('Damaged', { target: f.id, amount: n, vfx, text }); if (f.hp <= 0) this.onFoeDeath(f); else { this.cageDamage(null, f, n); this.refreshFingers(f); } }
  loseHpHero(h, n, why) { if (h.hp <= 0 || n <= 0) return; if (n >= h.hp && this.holder(h)) n = h.hp - 1; if (n <= 0) return; this.hpLost += Math.min(n, h.hp); h.hp = Math.max(0, h.hp - n); this.emit('Damaged', { target: h.id, amount: n, vfx: 'stigmate', text: h.name + ' perd ' + n + ' PV (' + why + ').' }); if (h.hp <= 0) this.down(h); }
  onFoeDeath(f) { const left = f.marks, tags = f.tagged, carried = left.reduce((a, b) => a + b, 0); f.marks = [0, 0, 0, 0]; f.tagged = [false, false, false, false]; this.emit('FoeDied', { target: f.id, vfx: 'mort', text: f.name + ' tombe.' }); if (f.knifeBy >= 0 && f.knifeCard) { const ow = this.heroes[f.knifeBy], kn = f.knifeCard; f.knifeBy = -1; f.knifeCard = null; const at = ow ? ow.exhausted.indexOf(kn) : -1; if (ow && ow.hp > 0 && at >= 0) { ow.exhausted.splice(at, 1); ow.hand.push(kn); this.emit('Buffed', { actor: ow.id, target: ow.id, card: kn.def.id, vfx: 'couteau_revient', text: 'Le couteau revient dans la main de ' + ow.name + '.' }); } } if (this.aliveF().some(o => o !== f)) this.relicsOnArcane(); if ((!carried && !tags.some(Boolean)) || this.over) return; const next = this.aliveF().filter(o => o !== f).sort((a, b) => b.marks.reduce((p, q) => p + q, 0) - a.marks.reduce((p, q) => p + q, 0) || b.hp - a.hp)[0]; if (!next) return; for (let i = 0; i < 4; i++) { next.marks[i] += left[i]; next.tagged[i] = next.tagged[i] || tags[i]; } this.emit('Jump', { target: next.id, amount: carried, vfx: 'saut', text: 'Ce qui était écrit sur ' + f.name + ' change de ligne : ses Marques sautent sur ' + next.name + '.' }); this.checkArcane(next); }
  down(h) { h.armor = 0; h.ended = true; h.familiar = null; h.jailed = 0; this.downed.add(h.id); this.emit('Downed', { target: h.id, vfx: 'chute', text: h.name + ' tombe à terre.' }); if (this.aliveH().length && !this.freeH().length) this.releaseAll('Plus personne ne lui tient tête : la Main lâche {0}.'); }
  gainArmor(h, n, own, vfx = 'armure') { if (!h || h.hp <= 0 || n <= 0) return; h.armor += n; this.emit('ArmorGained', { target: h.id, amount: n, vfx, text: h.name + ' gagne ' + n + ' Armure.' }); if (!own) return; const j = this.power(h, 'OnArmorGainDamage'); if (j) { const r = this.randomFoe(); if (r) this.hitFoe(h, r, j, false, 'maree'); } if (this.power(h, 'ShareArmorHalf') && n >= 2) for (const o of this.aliveH().filter(o => o !== h)) this.gainArmor(o, Math.floor(n / 2), false); }
  healRoom(h, fiole) { if (!h) return 0; const top = B.healOnlyFightWounds && !fiole && h.startHp != null ? Math.max(h.hp, Math.min(h.maxHp, h.startHp)) : h.maxHp; return Math.max(0, top - h.hp); }
  heal(h, n) { if (!h || h.hp <= 0 || n <= 0) return; const room = this.healRoom(h, this.fiole), v = Math.min(n, room); h.hp += v; this.emit('Healed', { target: h.id, amount: v, vfx: 'soin', text: v > 0 || h.hp >= h.maxHp ? h.name + ' récupère ' + v + ' PV.' : h.name + ' n\'a pas de blessure de ce combat à refermer.' }); }
  addMark(h, f, s, n) { if (f.hp <= 0 || n <= 0) return; if (this.boss && this.boss.unit === f && this.boss.shields > 0) { this.boss.shields--; this.emit('Purged', { actor: f.id, target: f.id, vfx: 'sceau_silence', text: 'Le Sceau du Silence avale la Marque (' + SUIT_NAME[s] + '). Encore ' + this.boss.shields + '.' }); return; } f.marks[s] += n; f.tagged[s] = true; this.emit('MarkApplied', { actor: h ? h.id : -1, target: f.id, amount: n, suit: s, vfx: 'marque', text: f.name + ' : +' + n + ' ' + SUIT_NAME[s] + ' (' + f.marks[s] + ').' }); this.checkArcane(f); if (s === 3) this.trySeize(f); }
  // La Saisie tout de suite : dès que le Gage d'un ange atteint ses PV, après un coup ou un Gage posé, il tombe.
  trySeize(f) { if (!B.seizeNow || f.hp <= 0 || this.over) return; const g = f.marks[3]; if (g <= 0 || g < f.hp) return; f.hp = 0; this.emit('Seized', { target: f.id, amount: g, vfx: 'saisie', text: f.name + ' est saisi : son Gage dépasse ses PV.' }); this.onFoeDeath(f); }
  consume(h, f) { const t = f.marks.reduce((a, b) => a + b, 0); if (!t && !f.tagged.some(Boolean)) return; f.marks = [0, 0, 0, 0]; f.tagged = [false, false, false, false]; this.emit('MarksConsumed', { actor: h.id, target: f.id, amount: t, vfx: 'devore', text: 'Les Marques de ' + f.name + ' sont effacées par ' + h.name + '.' }); }
  standingSuits() { return [...new Set(this.freeH().map(h => h.cls.suit))]; }
  arcaneReady(f, except) { return this.standingSuits().every(s => s === except || f.tagged[s]); }
  assaultMissing(f) { return []; }
  // Tout ce qu'un ange ou un héros porte, prêt à écrire : { id, name, n, bad, text }, malus d'abord.
  statusesOfFoe(f) {
    const l = [], put = (id, name, n, bad, text) => l.push({ id, name, n, bad, text }), pl = n => n > 1 ? 's' : '', [cut, burn, vow, pawn] = f.marks;
    if (f.stunned) put('sonne', 'Sonné', 0, true, 'Il perd son prochain coup.');
    if (f.knifeBy >= 0 && this.heroes[f.knifeBy]) put('couteau', 'Couteau planté', f.knife, true, 'Chaque carte que joue ' + this.heroes[f.knifeBy].name + ' lui fait perdre ' + f.knife + ' PV. Quand il tombe, le couteau revient dans sa main.');
    if (f.weak > 0) put('affaibli', 'Affaibli', f.weak, true, 'Ses coups font ' + B.weakPercent + ' % de dégâts en moins, encore ' + f.weak + ' tour' + pl(f.weak) + '.');
    if (cut > 0) put('entaille', 'Entaille', cut, true, 'Chaque coup qu\'il reçoit fait +' + cut + ' dégât' + pl(cut) + '. Baisse de 1 par tour.');
    if (burn > 0) put('brulure', 'Brûlure', burn, true, 'À la fin du tour, il perd ' + burn + ' PV, puis la Brûlure baisse de 1.');
    if (vow > 0) put('aveu', 'Aveu', vow, true, 'La première carte que chaque héros joue sur lui à chaque tour donne ' + vow + ' Armure à ce héros. Baisse de ' + (DATA.bag.aveuDecay || 0) + ' par tour.');
    if (pawn > 0) put('gage', 'Gage', pawn, true, 'À la fin du tour, s\'il lui reste ' + pawn + ' PV ou moins, il tombe.');
    if (f.exposedBy >= 0 && this.heroes[f.exposedBy]) put('expose', 'Tenu', 0, true, 'Ce tour, il subit le double des dégâts des autres joueurs que ' + this.heroes[f.exposedBy].name + '.');
    if (f.relayBy >= 0 && this.heroes[f.relayBy]) put('relais', 'Relais', 0, true, 'La prochaine Attaque d\'un autre joueur que ' + this.heroes[f.relayBy].name + ' sur lui est jouée deux fois.');
    if (f.sap > 0) put('sape', 'Sapé', f.sap, true, 'Chacun de ses coups fait ' + f.sap + ' dégât' + pl(f.sap) + ' de moins.');
    if (f.force > 0) put('force', 'Force', f.force, false, 'Chacun de ses coups fait +' + f.force + ' dégât' + pl(f.force) + '.');
    return l;
  }
  statusesOfHero(h) {
    const l = [], put = (id, name, n, bad, text) => l.push({ id, name, n, bad, text }), pl = n => n > 1 ? 's' : '', who = id => this.heroes[id] ? this.heroes[id].name : '';
    if (h.belly > 0) put('ventre', 'Ventre', h.belly, false, 'Bouchées avalées depuis le début de la partie (' + B.bellyMax + ' au plus). Crochet et Le Boa frappent plus fort avec lui.');
    if (h.jailed > 0) put('enferme', 'Enfermé', h.jailed, true, 'Il ne joue aucune carte et ne reçoit aucun coup, encore ' + h.jailed + ' tour' + pl(h.jailed) + ' si personne ne le libère.');
    if (h.sealed) put('scelle', 'Derrière la Porte', 0, true, 'Ce tour, ses alliés ne peuvent rien jouer sur lui.');
    if (h.isolated) put('isole', 'Isolé', 0, true, 'Au prochain tour, il sera séparé de ses alliés.');
    if (h.energyNext < 0) put('energie', 'Engourdi', -h.energyNext, true, 'Au prochain tour : ' + -h.energyNext + ' énergie de moins.');
    if (h.drawNext < 0) put('pioche', 'Main courte', -h.drawNext, true, 'Au prochain tour : ' + -h.drawNext + ' carte' + pl(-h.drawNext) + ' de moins.');
    const force = h.force + h.tempForce, thorns = h.thorns + h.tempThorns;
    if (force > 0) put('force', 'Force', force, false, 'Chacune de ses attaques fait +' + force + ' dégât' + pl(force) + (h.tempForce > 0 ? ' (dont ' + h.tempForce + ' pour ce tour seulement).' : '.'));
    if (thorns > 0) put('epines', 'Piquants', thorns, false, 'Qui le frappe subit ' + thorns + ' dégât' + pl(thorns) + (h.tempThorns > 0 && !h.thorns ? ', ce tour.' : '.'));
    if (h.taunt) put('provocation', 'Provocation', 0, false, 'Ce tour, il encaisse les coups des anges à la place de l\'allié qu\'il protège.');
    if (h.guardedBy >= 0 && h.guardedBy !== h.id && who(h.guardedBy)) put('protege', 'Protégé', 0, false, 'Ce tour, ' + who(h.guardedBy) + ' encaisse les coups à sa place.');
    if (h.heldBy >= 0 && h.heldBy !== h.id && who(h.heldBy)) put('main_tenue', 'Main tenue', 0, false, 'Ce tour, le coup qui le ferait tomber va à ' + who(h.heldBy) + '.');
    if (h.burnOnHit > 0) put('brulure_coups', 'Coups brûlants', h.burnOnHit, false, 'Ce tour, chacune de ses attaques pose ' + h.burnOnHit + ' Brûlure' + pl(h.burnOnHit) + '.');
    if (h.echoNext > 0) put('bis', 'Bis', h.echoNext, false, h.echoNext > 1 ? 'Ses ' + h.echoNext + ' prochaines cartes sont jouées deux fois.' : 'Sa prochaine carte est jouée deux fois.');
    if (h.shadow) put('ombre', 'En Ombre', 0, false, 'L\'Armure et les soins de ses cartes deviennent des dégâts, jusqu\'à ce qu\'il revienne en Lumière.');
    if (h.energyNext > 0) put('energie', 'Élan', h.energyNext, false, 'Au prochain tour : ' + h.energyNext + ' énergie de plus.');
    if (h.drawNext > 0) put('pioche', 'Main pleine', h.drawNext, false, 'Au prochain tour : ' + h.drawNext + ' carte' + pl(h.drawNext) + ' de plus.');
    if (h.keptArmor > 0 && h.keptBy) put('armure_gardee', 'Armure gardée', h.keptArmor, false, h.keptArmor + ' Armure gardée du tour d\'avant (' + h.keptBy + ').');
    if (h.mastery > 0 && h.masteryStyle) put('maitrise', 'Maîtrise', h.mastery, false, '« ' + DATA.styles[h.masteryStyle].name + ' » (' + h.styleCards + ' cartes) : une carte de ce style en plus au début du combat' + (h.mastery >= 2 ? ', et la première qu\'il joue à chaque tour coûte 1 de moins' + (h.masteryUsed ? ' (déjà prise ce tour).' : '.') : '.'));
    return l;
  }
  halveBestMark(f) { let best = -1; for (let i = 0; i < 4; i++) { if (!f.marks[i] && !f.tagged[i]) continue; if (best < 0 || (f.tagged[i] && !f.tagged[best]) || (f.tagged[i] === f.tagged[best] && f.marks[i] > f.marks[best])) best = i; } if (best < 0) return [0, 0]; const cut = Math.floor((f.marks[best] + 1) / 2); f.marks[best] -= cut; f.tagged[best] = false; return [cut, best]; }
  checkArcane(f) {
    return; // l'Assaut général est retiré du jeu (décision de Loïc du 8 décembre) : les Marques gardent chacune leur effet, rien de plus.
    const suits = this.standingSuits(); if (suits.length < 2 || f.hp <= 0 || !suits.every(s => f.tagged[s])) return;
    f.tagged = [false, false, false, false];
    if (this.boss && this.boss.unit === f && this.boss.shields > 0) { this.boss.shields--; this.emit('Purged', { actor: f.id, target: f.id, vfx: 'sceau_silence', text: 'Le Sceau du Silence étouffe l\'Assaut général. Il ne servira qu\'une fois.' }); return; }
    this.ga++;
    const dmg = Math.max(1, Math.floor(f.maxHp * (f.def.unstoppable ? B.assaultBossPercent : B.assaultPercent) / 100));
    this.emit('GrandArcane', { target: f.id, amount: dmg, vfx: 'grand_arcane', text: 'ASSAUT GÉNÉRAL sur ' + f.name + ' : ' + dmg + ' dégâts. Chaque héros pioche ' + B.assaultDraw + ' carte et gagne ' + B.assaultEnergy + ' énergie.' });
    if (f.def.unstoppable) f.weak += B.arcaneWeakTurns; else f.stunned = true;
    this.loseHpFoe(f, dmg, 'grand_arcane', null);
    for (const h of this.aliveH()) { if (B.arcaneHeal > 0) this.heal(h, B.arcaneHeal); this.drawCards(h, B.assaultDraw); if (h.ended) h.energyNext += B.assaultEnergy; else h.energy += B.assaultEnergy; }
    this.relicsOnArcane();
  }
  checkEnd() { if (this.over) return true; if (!this.aliveF().length) { this.over = true; this.won = true; this.emit('Victory', { text: 'Victoire.' }); } else if (!this.aliveH().length) { this.over = true; this.won = false; this.emit('Defeat', { text: 'Défaite.' }); } return this.over; }
  // ----- anges -----
  monsterTurn() {
    this.emit('MonsterTurn', { text: 'Les anges agissent.' });
    for (const f of this.aliveF()) this.checkSummons(f);
    for (const f of this.aliveF()) {
      if (this.over) return; if (f.hp <= 0) continue; f.armor = 0;
      if (f.stunned) { f.stunned = false; this.emit('Stunned', { target: f.id, vfx: 'etourdi', text: f.name + ' est sonné et perd son tour.' }); continue; }
      if (this.boss && this.boss.unit === f) { this.bossResolve(); continue; }
      if (!this.traitBeforeMove(f) || f.hp <= 0 || this.over) continue;
      const done = f.intent; this.doMove(f, done, f.intentTarget);
      if (f.def.trait === 'CinqDoigts' && done && done.op === 'Armor' && f.hp > 0) { f.force += 1; this.emit('Buffed', { target: f.id, amount: 1, vfx: 'force', text: f.name + ' se renforce (+1).' }); }
    }
  }
  doMove(f, m, target) {
    if (!m) return;
    {
      switch (m.op) {
        case 'Attack': { if (this.bell === this.round) { for (let i = 0; i < m.hits; i++) for (const t of this.aliveH()) if (f.hp > 0) this.hitHero(f, t, this.foeHit(f, m.n)); break; } let t = this.heroes[target]; if (!t || t.hp <= 0 || t.jailed > 0) { const a = this.freeH(); t = a[this.rng.next(a.length)]; } for (let i = 0; i < m.hits && t && t.hp > 0 && f.hp > 0; i++) { const g = this.guardian(t); if (g.hp > 0) this.hitHero(f, g, this.foeHit(f, m.n)); } break; }
        case 'AttackAll': for (let i = 0; i < m.hits; i++) for (const t of this.freeH()) { const g = this.guardian(t); if (f.hp > 0 && g.hp > 0) this.hitHero(f, g, this.foeHit(f, m.n)); } break;
        case 'Armor': f.armor += m.n; this.emit('ArmorGained', { target: f.id, amount: m.n, vfx: 'armure', text: f.name + ' se protège (' + m.n + ').' }); break;
        case 'Purge': { const all = f.def.unstoppable; for (const o of this.aliveF()) { o.marks = o.marks.map(v => all ? 0 : v - Math.ceil(v / 2)); o.tagged = [false, false, false, false]; } this.emit('Purged', { actor: f.id, target: f.id, vfx: 'purge', text: f.name + (all ? ' efface toutes les Marques.' : ' gomme. Dessous, on lit encore la moitié des Marques, mais il faut marquer à nouveau.') }); break; }
        case 'Point': { let j = this.heroes[target]; if (!j || j.hp <= 0 || j.jailed > 0) j = this.fingerTarget(f, 1); if (!j || this.freeH().length < 2) { this.emit('Cursed', { actor: f.id, vfx: 'montre_du_doigt', text: f.name + ' cherche qui désigner, et ne trouve personne.' }); break; } j.jailed = B.cageTurns; f.bound = j.id; f.cage = this.cageSize(f); this.emit('Pointed', { actor: f.id, target: j.id, amount: f.cage, vfx: 'enferme', text: f.name + ' désigne ' + j.name + " de l'Index et referme les doigts sur lui : enfermé, il ne joue plus aucune carte et ne reçoit plus aucun coup. Blessez la Main de " + f.cage + ' pour le libérer ; sinon elle le garde ' + B.cageTurns + ' tours.' }); break; }
        case 'HealAllies': for (const o of this.aliveF()) { const v = Math.min(m.n, o.maxHp - o.hp); if (v > 0) { o.hp += v; this.emit('Healed', { target: o.id, amount: v, vfx: 'soin', text: o.name + ' est soigné de ' + v + '.' }); } } break;
        case 'Jam': { const t = this.heroes[target]; if (t && t.hp > 0) this.jam(t, Math.max(1, m.n), f.name); break; }
        case 'JamAll': for (const t of this.aliveH()) this.jam(t, Math.max(1, m.n), f.name); break;
        case 'Strengthen': f.force += m.n; this.emit('Buffed', { target: f.id, amount: m.n, vfx: 'force', text: f.name + ' se renforce (+' + m.n + ').' }); break;
        case 'Shadow': this.shadowMove(); break;
        case 'Stigma': { const t = this.heroes[target]; if (!t || t.hp <= 0) break; const k = Math.max(1, m.n); this.addCard(t, 'stigmate', k, 'draw'); this.emit('Cursed', { actor: f.id, target: t.id, amount: k, vfx: 'stigmate', text: f.name + ' marque ' + t.name + ' : ' + k + ' Stigmate' + (k > 1 ? 's' : '') + ' sur sa pioche.' }); break; }
        case 'NumbAll': { const k = Math.max(1, m.n); for (const t of this.aliveH()) t.energyNext -= k; this.emit('Cursed', { actor: f.id, amount: k, vfx: 'voix_grippe', text: f.name + ' engourdit toute la table : ' + k + ' énergie de moins au prochain tour.' }); break; }
        case 'Numb': { const t = this.heroes[target]; if (!t || t.hp <= 0) break; const k = Math.max(1, m.n); t.energyNext -= k; this.emit('Cursed', { actor: f.id, target: t.id, amount: k, vfx: 'voix_grippe', text: f.name + ' engourdit ' + t.name + ' : ' + k + ' énergie de moins au prochain tour.' }); break; }
        case 'Dissonance': { if (!f.marks.some(x => x > 0) && !f.tagged.some(Boolean)) break; const [cut, b] = this.halveBestMark(f); this.emit('MarksConsumed', { actor: f.id, target: f.id, amount: cut, vfx: 'voix_parjure', text: f.name + ' efface sa Marque « ' + SUIT_NAME[b] + ' »' + (cut > 0 ? ' (' + cut + ' en moins).' : '.') }); break; }
      }
    }
  }
  jam(t, n, by) { this.addCard(t, 'parasite', n, 'discard'); this.emit('Cursed', { target: t.id, amount: n, vfx: 'parasite', text: by + ' glisse un Membre fantôme dans la défausse de ' + t.name + '.' }); }
  holder(t) { const o = t.heldBy >= 0 && t.heldBy !== t.id ? this.heroes[t.heldBy] : null; return o && o.hp > 0 && o.heldBy < 0 ? o : null; }
  hitHero(f, t, amount) { if (t.jailed > 0) return; const ho = this.holder(t); if (ho && amount - Math.min(t.armor, amount) - (t.familiar ? t.familiar.hp : 0) >= t.hp) { this.emit('Buffed', { actor: ho.id, target: t.id, vfx: 'moufle', text: ho.name + ' tient la main de ' + t.name + ' : le coup est pour lui.' }); return this.hitHero(f, ho, amount); } const blocked = Math.min(t.armor, amount); t.armor -= blocked; const dealt = this.familiarAbsorb(f, t, amount - blocked); t.hp = Math.max(0, t.hp - dealt); this.hpLost += dealt; this.emit('Damaged', { actor: f.id, target: t.id, amount: dealt, blocked, vfx: 'coup_ange', text: f.name + ' frappe ' + t.name + ' : ' + dealt + (blocked ? ' (' + blocked + ' parés)' : '') + '.' }); const th = t.thorns + t.tempThorns; if (th > 0) this.loseHpFoe(f, th, 'verrues', f.name + ' se pique : ' + th + '.'); const gash = this.power(t, 'HitGash'); if (gash > 0 && f.hp > 0) this.addMark(t, f, 0, gash); { const skin = t.hp > 0 ? t.hand.reduce((a, q) => a + (q.def.handThorns > 0 ? q.def.handThorns + (q.up ? 2 : 0) : 0), 0) : 0; if (skin > 0) { if (f.hp > 0) this.loseHpFoe(f, skin, 'peau_de_crapaud', f.name + ' se brûle les doigts sur la Peau de Crapaud : ' + skin + '.'); if (t.skinRound !== this.round) { t.skinRound = this.round; t.force += 1; this.emit('Buffed', { actor: t.id, target: t.id, amount: 1, vfx: 'force', text: t.name + ' gagne 1 Force (Peau de Crapaud).' }); } } } if (dealt > 0 && f.hp > 0 && f.def.trait === 'Faim' && !(this.fedFoe === f.id && this.fedRound === this.round)) { this.fedFoe = f.id; this.fedRound = this.round; f.force += f.def.traitValue; this.emit('Buffed', { target: f.id, amount: f.def.traitValue, vfx: 'faim', text: f.name + ' a goûté : +' + f.def.traitValue + ' Force.' }); } const grudge = dealt > 0 && t.hp > 0 ? this.power(t, 'HurtForge') : 0; if (grudge > 0) this.doForge(t, grudge); const ra = dealt > 0 && t.hp > 0 ? this.power(t, 'HurtForce') : 0; if (ra) { t.force += ra; this.emit('Buffed', { actor: t.id, target: t.id, amount: ra, vfx: 'force', text: t.name + ' gagne ' + ra + ' Force (Rancune).' }); } if (t.hp <= 0) this.down(t); }
  // ----- voix -----
  useVoice(id, op, tid) { const h = this.heroes[id]; if (this.over || this.announcing || !h || !h.possessed || h.voices <= 0 || h.hp <= 0) return false; if (this.voiceShield === this.round) { h.voices--; this.emit('Voice', { vfx: 'silence_rangs', text: 'Une Voix s\'est levée. Le silence l\'a couverte.' }); return true; } if (!this.doVoice(op, tid, h)) return false; h.voices--; return true; }
  shadowMove() { const ops = Object.keys(VOICES); for (let i = 0; i < 6; i++) { const op = ops[this.rng.next(ops.length)]; const a = this.aliveH(), t = VOICES[op].foe ? this.randomFoe() : a[this.rng.next(a.length)]; if (t && this.doVoice(op, t.id, null)) return; } }
  doVoice(op, tid, by) {
    const t = this.find(tid); if (!t || t.hp <= 0 || VOICES[op].foe === !!t.hero) return false; const secret = by ? by.name + ' (' + VOICES[op].name + ')' : null; const E = (text, amount) => this.emit('Voice', { target: t.id, amount, vfx: 'voix', text, secret });
    switch (op) {
      case 'Murmure': t.armor += B.murmureArmor; E('Une voix murmure : ' + t.name + ' gagne ' + B.murmureArmor + ' Armure.'); return true;
      case 'FauxPas': t.force += B.fauxPasForce; E('Une voix encourage ' + t.name + ' : +' + B.fauxPasForce + ' Force.'); return true;
      case 'Dissonance': { if (!t.marks.some(m => m > 0) && !t.tagged.some(Boolean)) return false; const [cut, b] = this.halveBestMark(t); E('Une voix se parjure : la Marque « ' + SUIT_NAME[b] + ' » de ' + t.name + ' s\'efface' + (cut > 0 ? ' (' + cut + ' en moins).' : '.')); return true; }
      case 'Grippe': t.energyNext -= 1; E('Une voix engourdit ' + t.name + ' : 1 énergie de moins au prochain tour.'); return true;
      case 'Malefice': this.addCard(t, 'stigmate', 1, 'draw'); E('Une voix marque ' + t.name + ' : un Stigmate sur sa pioche.'); return true;
    }
    return false;
  }
}

// ---------- joueurs automatiques (même logique que ArcanaBot.cs) ----------
const FINGERS = ['le Pouce', "l'Index", 'le Majeur', "l'Annulaire", "l'Auriculaire"], FKEYS = ['pouce', 'index', 'majeur', 'annulaire', 'auriculaire'];

const Bot = {
  rawIncoming(k, h, sees) { if (h.jailed > 0) return 0; let tot = 0; for (const f of k.aliveF()) { if (f.stunned) continue; if (k.boss && k.boss.unit === f) { for (const p of k.boss.committed) { if (p.hidden && !sees) { tot += 4; continue; } const m = p.card; if (m.op !== 'Attack' && m.op !== 'AttackAll') continue; const d = k.foeHit(f, m.n) * m.hits; if (m.op === 'AttackAll' || k.bell === k.round || p.target === h.id) tot += d; } continue; } const m = f.intent; if (!m || (m.op !== 'Attack' && m.op !== 'AttackAll')) continue; if (f.def.hidden && !sees) { tot += 3; continue; } const d = k.intentDamage(f) * m.hits; if (m.op === 'AttackAll' || k.bell === k.round || f.intentTarget === h.id) tot += d; } return tot; },
  // ce qui le vise, plus ce qui vise ceux devant qui il s'est mis ; rien s'il est lui-même couvert
  incoming(k, h) { const sees = !!k.power(h, 'RevealIntents'); let tot = 0; for (const x of k.aliveH()) if (k.guardian(x) === h) tot += Bot.rawIncoming(k, x, sees); return tot; },
  shadowScore(k, h, c, fx, tf, n) { let s = 0; for (const f of k.shadowTargets(h, fx, tf)) { const per = k.previewHit(h, f, c, k.shadowAmount(n)); s += Math.min(per, f.hp + f.armor) + (per >= f.hp + f.armor ? 6 : 0); } return s; },
  armorValue(k, t, n) { if (!t || t.hp <= 0) return -5; const need = Math.max(0, Bot.incoming(k, t) - t.armor), used = Math.min(n, need), keep = k.power(t, 'KeepArmor') ? .8 : k.power(t, 'KeepArmorHalf') ? .45 : .08; return used * 1.15 + (n - used) * keep; },
  summonValue(k, h, id) { const d = DATA.familiars[id || 'couleuvre']; if (!d) return 0; const nf = k.aliveF().length, bites = (d.bite + d.burn * 1.5 + d.weak * 4) * (d.all ? nf : 1) * (k.round <= 3 ? 2.5 : 1.5); if (!h.familiar) return d.hp * .8 + bites; const q = h.familiar; return Math.max(1.5, (d.hp - q.hp) * .8 + bites - (k.biteOf(q) + q.def.burn * 1.5) * (q.def.all ? nf : 1) * 2 + 3); },
  markValue(k, f, s, n, tr) { if (!f || f.hp <= 0) return 0; const nh = k.aliveH().length; let v = s === 0 ? n * 2.2 * Math.min(4, nh) / 2 : s === 1 ? n * (f.hp > 25 ? 1.7 : .8) : s === 2 ? n * 1.4 * nh / 2 : n * (f.marks[3] + n >= f.hp ? 2.5 : .75); return v; },
  score(k, h, c, tid, tr) {
    const d = c.def, tf = d.aim === 'Enemy' ? k.find(tid) : null, th = d.aim === 'Ally' || d.aim === 'Other' ? k.find(tid) : null; let s = 0; const x = d.costX ? h.energy : 0; if (d.costX && !x) return -10; let counted = 0; const nh = k.aliveH().length;
    for (const fx of d.fx) {
      if (fx.ifEx && !h.exTurn) continue; const n = k.value(c, fx), hits = fx.x ? x : fx.hits;
      switch (fx.op) {
        case 'Damage': case 'Drain': { const foes = fx.sel === 'AllEnemies' || (d.id === 'babiole' && k.power(h, 'BabioleAoe')) || (d.id === 'epee' && k.power(h, 'SwordAoe')) ? k.aliveF() : fx.sel === 'RandomEnemy' ? k.aliveF().slice(0, 1) : tf ? [tf] : []; for (const f of foes) { let amt = n + (fx.scale === 'Counted' ? counted * fx.per : k.scaleOf(h, c, fx, f, counted)); if (fx.scale === 'DoubleIfMarked' && f.marks[fx.suit] > 0) amt *= 2; const per = k.previewHit(h, f, c, amt); s += Math.min(per * hits, f.hp + f.armor); if (per * hits >= f.hp + f.armor) s += 6 + (k.intentDamage(f) ? k.intentDamage(f) * f.intent.hits * .6 : 2); if (h.burnOnHit) s += hits * h.burnOnHit; if (fx.op === 'Drain') s += Math.min(per * hits, h.maxHp - h.hp) * 1.2; } if (fx.scale === 'Kept' && d.retain && fx.per >= 5 && c.kept < 2) s -= 6; else if (fx.scale === 'Kept' && d.retain && c.kept < 1 && k.round < 3) s -= 2; break; }
        case 'Mark': for (const f of (fx.sel === 'AllEnemies' ? k.aliveF() : fx.sel === 'RandomEnemy' ? k.aliveF().slice(0, 1) : tf ? [tf] : [])) s += Bot.markValue(k, f, fx.suit, (n + k.scaleOf(h, c, fx, f, 0)) * hits, tr); break;
        case 'Armor': { if (h.shadow) { s += Bot.shadowScore(k, h, c, fx, tf, n); break; } const amt = n + (fx.scale === 'Kept' ? c.kept * fx.per : fx.scale === 'Counted' ? counted * fx.per : fx.scale === 'Dime' ? Math.min(B.dimeScaleCap, k.dime) * fx.per : 0); if (fx.sel === 'Self') s += Bot.armorValue(k, h, amt); else if (fx.sel === 'AllHeroes') s += k.aliveH().reduce((a, t) => a + Bot.armorValue(k, t, amt), 0); else s += tr ? (th && !Bot.incoming(k, th) ? 6 : 1) : Bot.armorValue(k, th || h, amt); if (fx.scale === 'Kept' && c.kept < 1 && Bot.incoming(k, h) <= h.armor) s -= 3; break; }
        case 'Heal': { if (h.shadow) { s += Bot.shadowScore(k, h, c, fx, tf, n); break; } const t = th || h; s += t.hp > 0 ? Math.min(n, k.healRoom(t)) * 1.4 : -5; break; }
        case 'Draw': s += (fx.scale === 'Counted' ? counted : n) * 2.4 * (fx.sel === 'AllHeroes' ? nh : 1) - (fx.sel === 'Target' && th && (th.ended || th.hp <= 0) ? 6 : 0); break;
        case 'Energy': if (fx.sel === 'Self') s += n * 3.2 + (h.hand.length <= 1 ? -6 : 0); else if (fx.sel === 'AllHeroes') s += k.aliveH().filter(t => !t.ended && t.hand.length).length * n * 2.6; else s += th && th.hp > 0 && !th.ended && th.hand.length > 1 ? n * 3.6 : tr ? 5 : -5; break;
        case 'Force': { const t = fx.sel === 'Self' ? h : th; s += t && t.hp > 0 ? n * (k.round <= 3 ? 5.5 : 3) * (t.cls.id === 'rat' ? 1.5 : 1) : -5; break; }
        case 'TempForce': s += th && th.hp > 0 && !th.ended ? n * (1.2 + th.hand.filter(q => q.def.kind === 'Attaque').length * .9) : tr ? 4 : -5; break;
        case 'Sap': for (const f of (fx.sel === 'AllEnemies' ? k.aliveF() : tf ? [tf] : [])) if (k.intentDamage(f) && !f.stunned) s += Math.min(n, k.intentDamage(f)) * f.intent.hits * (f.intent.op === 'AttackAll' ? nh : 1) * .9; break;
        case 'Weak': if (tf && k.intentDamage(tf) && !tf.weak) s += k.intentDamage(tf) * tf.intent.hits * .3 + 1; break;
        case 'Thorns': s += n * (k.round <= 3 ? 4 : 2); break; case 'TempThorns': s += Bot.incoming(k, h) > 0 ? fx.n * 1.5 : 0; break;
        case 'Taunt': { let saved = 0; for (const o of (fx.sel === 'Target' ? (th && th !== h ? [th] : []) : k.aliveH().filter(o => o !== h))) if (o.hp > 0 && k.guardian(o) === o) saved += Math.max(0, Bot.incoming(k, o) - o.armor); const spare = h.armor + 8 - Bot.incoming(k, h); s += saved <= 0 ? -3 : Math.min(saved, Math.max(0, spare) + Math.max(0, h.hp - 25) * .4) * (tr ? .2 : 1); break; }
        case 'Form': { const to = fx.n === 2 ? !h.shadow : fx.n === 1; if (to === h.shadow) break; const lack = Math.max(0, Bot.incoming(k, h) - h.armor), soft = h.hand.filter(q => q !== c && q.def.fx.some(e => e.op === 'Armor' || e.op === 'Heal') && k.costOf(h, q) <= h.energy).length; if (to) s += tr ? 3 : (h.hp - lack > h.maxHp * .45 ? 2 + soft * 3.5 : -6); else s += h.shadowPlays * B.dawnArmorPerCard * 1.6 + (h.hp - lack < h.maxHp * .4 ? 6 : 0) - (soft > 0 && h.shadowPlays < 2 && h.hp > h.maxHp * .6 ? 4 : 0); if (k.power(h, 'FormEnergy') && !h.formSwitched) s += 5; break; }
        case 'AddCard': s += (n + (fx.scale === 'Counted' ? counted : 0)) * 3.6 * (fx.sel === 'AllHeroes' ? k.aliveH().filter(t => !t.ended).length * .8 : 1); break;
        case 'DiscardPick': s += h.hand.some(q => q.def.kind === 'Malediction') ? 1 : -1; counted++; break;
        case 'DiscardHand': counted += h.hand.length - 1; s -= (h.hand.length - 1) * (h.energy > 0 ? 1.5 : .2); break;
        case 'ExhaustPick': s += h.hand.length > 1 ? (h.hand.some(q => q.def.kind === 'Malediction') ? 4 : .5) : -3; counted++; break;
        case 'ExhaustRandom': s += h.hand.length > 1 ? -1 : 0; break; case 'ExhaustHand': counted += h.hand.length - 1; s -= h.hand.length - 1; break;
        case 'DoubleArmor': s += Bot.armorValue(k, h, h.armor) + (h.hand.some(q => q.def.fx.some(e => e.scale === 'Armor')) ? h.armor * .8 : 0); break;
        case 'GiveArmorEqual': s += tr ? 2 : Bot.armorValue(k, th, h.armor); break;
        case 'Expose': s += tf ? Math.min(tf.hp, 10 * k.aliveH().filter(o => o !== h && !o.ended).length) * .9 : 0; break;
        case 'Relay': s += k.aliveH().some(o => o !== h && !o.ended) ? 7 : 0; break;
        case 'Decoction': s += th && th.hp > 0 && !th.ended ? th.hand.filter(q => q.def.kind === 'Attaque').length * 3.2 : -5; break;
        case 'DoubleMark': s += tf ? Bot.markValue(k, tf, fx.suit, tf.marks[fx.suit], tr) : 0; break;
        case 'TriggerBurn': s += k.aliveF().reduce((a, f) => a + Math.min(f.hp, f.marks[1]), 0); break;
        case 'RetainHand': s += 1; break; case 'DrawNext': s += fx.n * 2.2 * nh; break; case 'EnergyNext': s += fx.n * 3; break;
        case 'Revive': s += th && th.hp <= 0 ? 40 : th ? Math.min(Math.floor(th.maxHp * fx.n / 200), k.healRoom(th)) * 1.2 : 0; break;
        case 'ConsumeMarks': s += (tf ? tf.marks.reduce((a, b) => a + b, 0) : 0) * (tr ? 1.5 : -2.5) + (tr ? 6 : 0); break;
        case 'ClearMarksAll': s += k.aliveF().reduce((a, f) => a + f.marks.reduce((p, q) => p + q, 0), 0) * (tr ? 1.5 : -2.5) + (tr ? 6 : 0); break;
        case 'CashGage': s += tf ? (tr ? tf.marks[3] + 4 : Bot.armorValue(k, h, tf.marks[3]) - tf.marks[3] * .8) : 0; break;
        case 'BurnExplode': s += tf ? Math.min(tf.hp, tf.marks[1] * 2) - (tr ? -6 : tf.marks[1] * 1.7) : 0; break;
        case 'FoeForce': s += tr ? 8 : -k.aliveF().length * 6; break;
        case 'HoldHand': s += th && th.hp > 0 && Bot.incoming(k, th) - th.armor >= th.hp ? (tr ? -5 : 34) : 0; break;
        case 'Bell': s -= (tr ? -1 : 1) * k.aliveH().reduce((a, o) => a + Math.max(0, k.aliveF().filter(f => !f.stunned && f.intent && f.intent.op === 'Attack').reduce((p, f) => p + k.intentDamage(f) * f.intent.hits, 0) - o.armor), 0) * .5; break;
        case 'HalveHp': if (tf) s += Math.floor(tf.hp * (tf.def.unstoppable ? Math.floor(fx.n / 2) : fx.n) / 100) * (tf.hp > 60 ? 1 : .3); break;
        case 'CutCard': s -= 5; break;
        case 'Pierce': s += k.aliveF().reduce((a, f) => a + Math.min(f.hp, n) + (f.hp <= n ? 6 : 0), 0); break;
        case 'Lift': if (tf && !tf.stunned && k.intentDamage(tf)) s += k.intentDamage(tf) * tf.intent.hits * (tf.def.unstoppable ? .4 : 1.2) * (tr ? .2 : 1); else s -= 4; break;
        case 'Probe': s += 1; break;
        case 'Signal': s += tf ? 12 * (tr ? .2 : 1) : -6; break;
        case 'Forge': s += n * (k.round <= 3 ? 2.4 : 1.4) + (h.forge === 0 ? 4 : 0); break;
        case 'Summon': s += Bot.summonValue(k, h, fx.card); break;
        case 'Bite': if (!h.familiar) s += fx.card ? Bot.summonValue(k, h, fx.card) : -6; else s += (fx.x ? x : Math.max(1, fx.n)) * (k.biteOf(h.familiar) + h.familiar.def.burn * 1.5) * (h.familiar.def.all ? k.aliveF().length : 1); break;
        case 'Gobble': { let bit = false; for (const gf of (fx.sel === 'AllEnemies' ? k.aliveF() : tf ? [tf] : [])) { let pre = 0; for (const e of d.fx) { if (e === fx) break; if (e.op === 'Damage') pre += (k.value(c, e) + h.force + h.tempForce) * Math.max(1, e.hits); } const lim = k.gobbleLimit(h, gf), after = gf.hp - Math.max(0, pre - gf.armor); if (gf.def.unstoppable) { if (B.gobbleBite && h.bitRound !== k.round && !bit) { s += 8; bit = true; } } else if (after > 0 && after <= lim) s += 9 + after * .6; } break; }
        case 'Swallow': s += 2 + k.power(h, 'SwallowAoe') * k.aliveF().length * .9 + k.power(h, 'SwallowDraw') * 2.4; break;
        case 'Knife': if (tf) s += tf.knifeBy === h.id ? -6 : fx.n * (2 + Math.min(4, h.hand.length)) * (tf.hp >= 30 ? 1 : .5) + (k.round <= 2 ? 3 : 0); break;
        case 'Feed': if (!h.familiar) s += fx.card ? Bot.summonValue(k, h, fx.card) : d.id === 'bouchee' ? 0 : -6; else s += n * .55 + fx.per * (k.round <= 3 ? 4.5 : 2.5) * (h.familiar.def.all ? 2 : 1); break;
        case 'Devour': s += !h.familiar ? -8 : Math.min(h.familiar.hp, k.healRoom(h)) * 1.1 - 7 - k.biteOf(h.familiar); break;
        case 'Recall': s += h.hand.some(q => q.def.id === 'epee') ? -6 : h.forge > 0 ? 5 + h.forge * .4 : 1; break;
        case 'EchoNext': { const left = h.energy - k.costOf(h, c), nx = h.hand.filter(q => q !== c && !q.def.unplayable && q.def.kind !== 'Pouvoir' && k.costOf(h, q) <= left).sort((a, b) => b.def.cost - a.def.cost)[0]; s += !nx || h.echo > 0 ? -8 : 5 + nx.def.cost * 5; break; }
        case 'CopyPick': { const p = k.autoPickBest(h); s += !p || p === c ? -8 : 3 + p.def.cost * 5.5; break; }
        case 'CopyHand': s += h.hand.filter(q => q !== c && canCopy(q)).length * 6 - 4; break;
        case 'CopyAllyLast': { const p = k.lastAllyCard(h); s += !p ? 2.4 : 4 + p.def.cost * 5.5; break; }
        case 'GiveCard': { const p = k.autoPickGive(h), useful = p && th && th.hp > 0 && !th.ended && k.costOf(h, p) > h.energy; s += tr ? (p && p.def.kind === 'Malediction' ? 9 : 1) : useful ? 2.5 : -4; break; }
        case 'Light': s += (h.candles.length < k.candleSlots(h) ? 1 : .5) * (fx.candle === 0 ? 8 : 7) * (k.round <= 3 ? 1.3 : .9); break;
        case 'Blow': if (!h.candles.length) s -= 2; else if (k.power(h, 'EternalCandles')) s += 10; else { const q = h.candles[0]; s += q.kind === 2 ? (q.charge >= 14 ? q.charge * k.aliveF().length * .7 - 6 : -6) : tf && q.kind === 0 && tf.hp <= (B.redCandle + h.flame) * B.blowFactor + 3 ? 8 : -5; } break;
        case 'CandlesAct': s += h.candles.length * fx.n * 5 - 3; break;
        case 'Flame': s += n * (1.5 + h.candles.length * 1.6) * (k.round <= 3 ? 1.3 : .8); break;
        case 'ExhaustCurses': counted = h.hand.filter(q => q.def.kind === 'Malediction').length; s += counted > 0 ? counted * 3 : -4; break;
        case 'TakeCurses': counted = th ? th.hand.filter(q => q.def.kind === 'Malediction').length : 0; s += tr ? 0 : counted * 4 - (counted === 0 && Bot.incoming(k, h) <= h.armor ? 3 : 0); break;
        case 'VoiceShield': s += tr ? -6 : k.round <= 2 ? 1 : 3; break;
        case 'LoseHp': if (fx.sel === 'Self') s -= fx.n * (h.hp <= fx.n + 6 ? 30 : h.hp * 3 <= h.maxHp ? 2.2 : .9) - k.power(h, 'BleedForce') * 5; break;
        case 'LoseArmor': s += tr ? 5 : -k.aliveH().filter(o => o !== h).reduce((a, o) => a + Math.min(o.armor, fx.n), 0) * 1.2; break;
        case 'DrawLessNext': s += tr ? 6 : -fx.n * 2.4 * (nh - 1); break;
        case 'HealWoundedAny': { const w = [...k.aliveH(), ...k.aliveF()].filter(f => f.hp < f.maxHp).sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0]; if (w && w.hero) s += Math.min(n, w.maxHp - w.hp) * 1.4; else if (w) s += tr ? 10 : -Math.min(n, w.maxHp - w.hp); break; }
      }
    }
    if (d.kind === 'Pouvoir' && d.passive !== 'None') s += (k.round <= 2 ? 11 : k.round <= 5 ? 7 : 3) + d.cost * 1.5;
    if (tf && tf.marks[2] > 0 && !h.aveuUsed.has(tf.id)) s += Bot.armorValue(k, h, tf.marks[2]);
    return s;
  },
  best(k, h, tr, focus) {
    let best = .5, bi = -1, bt = -1;
    h.hand.forEach((c, i) => { if (c.def.unplayable || k.costOf(h, c) > h.energy) return; const ts = c.def.aim === 'Enemy' ? k.aliveF() : c.def.aim === 'Ally' ? k.heroes : c.def.aim === 'Other' ? k.heroes.filter(o => o !== h) : [{ id: -1 }]; for (const t of ts) { if (!k.canPlay(h.id, i, t.id)) continue; let s = Bot.score(k, h, c, t.id, tr) - 1.2 * k.costOf(h, c) + k.rng.next(100) / 400; if (!tr && focus && t.id === focus.id && focus.hp > 0) s += 2.5; if (!tr && t.cage > 0 && c.def.kind === 'Attaque') s += 4; if (s > best) { best = s; bi = i; bt = t.id; } } });
    return bi < 0 ? null : [bi, bt];
  },
  leak(k, x) { return x.hp > 0 ? Math.max(0, Bot.incoming(k, x) - x.armor) : 0; },
  inDanger(k, x) { const l = Bot.leak(k, x); return x.hp > 0 && (l >= x.hp || (l >= 8 && (x.hp - l) * 100 < x.maxHp * 30)); },
  fioleScore(k, h, f, tid, big, full) {
    const th = f.aim === 'Ally' ? k.find(tid) : null, tf = f.aim === 'Enemy' ? k.find(tid) : null; let s = 0;
    if (full && k.round === 1 && !f.rare) s += .6 + (10 - f.note) / 20;
    for (const fx of f.fx) switch (fx.op) {
      case 'Revive': if (th && th.hp <= 0) s += 6; else if (th && th.hp * 100 < th.maxHp * 25) s += 1.2; break;
      case 'Heal': if (th && th.hp > 0 && th.maxHp - th.hp >= fx.n && th.hp * 100 < th.maxHp * 45) s += 1.5 + (100 - Math.floor(th.hp * 100 / th.maxHp)) / 50; break;
      case 'Armor': if (fx.sel === 'AllHeroes') { const saved = k.aliveH().reduce((a, x) => a + Math.min(fx.n, Bot.leak(k, x)), 0); if (k.aliveH().some(x => Bot.inDanger(k, x)) && saved >= fx.n * 2) s += 1.5 + saved / 12; } else if (th && Bot.inDanger(k, th)) s += 1.5 + Math.min(fx.n, Bot.leak(k, th)) / 6; break;
      case 'Sap': { const hit = k.aliveF().filter(x => k.intentDamage(x) > 0).length; if (hit && k.aliveH().some(x => Bot.inDanger(k, x))) s += 1.4 + hit * .5; break; }
      case 'Weak': if (tf && big && k.intentDamage(tf) >= 8) s += 1.2 + k.intentDamage(tf) / 20; break;
      case 'Damage': if (fx.sel === 'AllEnemies') { const kills = k.aliveF().filter(x => x.hp + x.armor <= fx.n).length; if (kills) s += 1.2 + kills; else if (big && k.aliveF().length >= 2) s += 1.1; } else if (tf) { if (tf.hp + tf.armor <= fx.n && tf.hp >= Math.floor(fx.n / 3)) s += 2 + k.intentDamage(tf) / 10; else if (big && k.round >= 2) s += 1.05 + tf.hp / 400; } break;
      case 'Mark': if (tf && big && k.round <= 2) s += .4 + tf.maxHp / 300; break;
      case 'Energy': case 'Draw': case 'EchoNext': if (th === h && big && k.round <= 2 && h.hand.length >= 3) s += .6; else if (fx.sel === 'AllHeroes' && big && k.round <= 2) s += .3; break;
      case 'Force': if (th === h && big && k.round === 1) s += 1.3; break;
      case 'LoseHp': if (th && th.hp * 100 < th.maxHp * 60) s -= 5; break;
      case 'AddCard': case 'FoeForce': s -= .9; break;
    }
    return s;
  },
  // une fiole à utiliser, ou null : [emplacement, cible]
  fiole(k, h, tr) {
    if (k.over || k.announcing || h.hp <= 0 || h.ended || !h.fioles.length) return null; const big = k.elite, full = h.fioles.length >= B.fioleSlots; let best = 0, slot = -1, target = -1;
    h.fioles.forEach((f, i) => { const ts = f.aim === 'Enemy' ? k.aliveF() : f.aim === 'Ally' ? k.heroes : [{ id: -1 }]; for (const t of ts) { if (!k.canUseFiole(h.id, i, t.id)) continue; let s; if (tr && f.louche) s = f.aim === 'Ally' ? (t !== h && t.hp > 0 ? 2 + (100 - Math.floor(t.hp * 100 / t.maxHp)) / 50 : 0) : 2; else { s = Bot.fioleScore(k, h, f, t.id, big, !tr && full); if (tr && s < 2.5) s = 0; } if (s > best) { best = s; slot = i; target = t.id; } } });
    return slot < 0 || best < 1 ? null : [slot, target];
  },
  pickRelic(party, i, offers, tr, rng) { const can = offers.filter(r => Run.canUse(party, i, r)); if (!can.length) return null; return can.sort((a, b) => ((tr ? (b.louche ? 20 : 0) : (b.louche ? -20 : 0)) + b.note + (b.cls ? 1.5 : 0)) - ((tr ? (a.louche ? 20 : 0) : (a.louche ? -20 : 0)) + a.note + (a.cls ? 1.5 : 0)) || rng.next(3) - 1)[0].id; },
  voice(k, h) {
    if (h.voices <= 0 || k.rng.next(100) >= 55) return; const sum = f => f.marks.reduce((a, b) => a + b, 0), near = k.aliveF().filter(f => sum(f) >= 4).sort((a, b) => sum(b) - sum(a))[0];
    if (near && k.useVoice(h.id, 'Dissonance', near.id)) return;
    const al = k.aliveH().filter(o => o !== h), r = k.rng.next(4); if (r === 0 && al.length) k.useVoice(h.id, 'Grippe', al[k.rng.next(al.length)].id); else if (r === 1 && al.length) k.useVoice(h.id, 'Malefice', al[k.rng.next(al.length)].id); else { const st = k.aliveF().sort((a, b) => b.hp - a.hp)[0]; if (st) k.useVoice(h.id, r === 2 ? 'FauxPas' : 'Murmure', st.id); }
  },
  // une carte de Melchisédech à poser, ou null : [index, cible, face cachée]
  bossBest(k) {
    const s = k.boss, alive = k.aliveH(); if (!s || !k.announcing || !alive.length) return null;
    const weak = alive.slice().sort((a, b) => a.hp + a.armor - b.hp - b.armor)[0]; let best = -1, bs = .5, bt = -1;
    s.hand.forEach((c, i) => {
      if (c.cost > s.energy) return; let sc = 0, target = c.target ? weak.id : -1;
      switch (c.op) {
        case 'Attack': { const d = k.foeHit(s.unit, c.n) * c.hits, already = s.committed.filter(p => p.target === weak.id && p.card.op === 'Attack').reduce((a, p) => a + k.foeHit(s.unit, p.card.n) * p.card.hits, 0); sc = d + (d + already >= weak.hp + weak.armor ? 25 : 0); break; }
        case 'AttackAll': sc = k.foeHit(s.unit, c.n) * c.hits * alive.length * .85; break;
        case 'Armor': sc = c.n * .45; break;
        case 'Strengthen': sc = k.round <= 4 ? 34 : 10; break;
        case 'HealAllies': sc = s.unit.maxHp - s.unit.hp >= c.n ? 38 : 0; break;
        case 'Dissonance': { const lit = s.unit.tagged.filter(Boolean).length; sc = lit >= 2 ? 22 : lit > 0 || s.unit.marks.some(x => x > 0) ? 6 : 0; break; }
        case 'Purge': sc = s.unit.marks.reduce((a, b) => a + b, 0) * 2.2; break;
        case 'Stigma': sc = 11; target = alive[k.rng.next(alive.length)].id; break;
        case 'NumbAll': sc = 13 * alive.length; break;
        case 'Numb': sc = 13; target = alive.slice().sort((a, b) => b.hand.length - a.hand.length)[0].id; break;
        default: sc = 5;
      }
      sc = sc / (Math.max(1, c.cost) * .6 + .4) + k.rng.next(100) / 100; if (sc > bs) { bs = sc; best = i; bt = target; }
    });
    if (best < 0) return null; const c = s.hand[best];
    return [best, bt, s.hiddenLeft > 0 && (c.op === 'Attack' || c.op === 'AttackAll') && k.rng.next(100) < 50];
  },
  boss(k) { let g = 0, b; while (k.announcing && g++ < 20 && (b = Bot.bossBest(k))) if (!k.bossPlay(b[0], b[1], b[2])) break; k.bossCommit(); },
  // Le paquet que prend un robot : celui dont les cartes lui plaisent le plus (son style d'abord) ; le possédé aime celui où traîne une carte louche.
  pickPack(packs, deck, tr, rng) { let best = null, bs = -1e9; for (const p of packs) { let s = rng.next(100) / 40; for (const d of p.cards) { let v = 3.5 + (RANK[d.rarity] || 0) * 1.6; if (d.louche) v = tr ? 30 : -30; if (d.accord) v += 1; v += Math.min(3, deck.filter(c => c.def.arch === d.arch && c.def.rarity !== 'Depart').length) * 1.2; if (d.kind === 'Pouvoir' && deck.some(c => c.def.id === d.id)) v -= 5; s += v; } if (p.mine) s += 3; if (s > bs) { bs = s; best = p; } } return best; },
  pickReward(offers, deck, tr, rng) { let best = null, bs = 0; for (const d of offers) { let s = 3.5 + (RANK[d.rarity] || 0) * 1.6; if (d.louche) s = tr ? 12 : -10; if (d.accord) s += 1; s += Math.min(3, deck.filter(c => c.def.arch === d.arch && c.def.rarity !== 'Depart').length) * 1.2; if (d.kind === 'Pouvoir' && deck.some(c => c.def.id === d.id)) s -= 5; s += rng.next(100) / 40; if (s > bs) { bs = s; best = d; } } return best; }
};
const PITY = {};
function rarityOdds(key, tier) { const odds = (tier >= 2 ? B.rarityBoss : tier === 1 ? B.rarityElite : B.rarityNormal).slice(), shift = Math.min(odds[0], (PITY[key] || 0) * B.rarityPity); odds[0] -= shift; odds[2] += shift; return odds; }
// Trois souvenirs de la classe. Plus c'est rare, plus c'est dur à obtenir ; tier : 0 combat ordinaire, 1 élite, 2 boss.
function rollOffers(cls, rng, tier = 0, key = cls, extra = 0, style = null) {
  const loot = DATA.classes[cls].loot.map(id => DATA.cards[id]), clean = loot.filter(d => !d.louche), louche = loot.filter(d => d.louche), out = [], odds = rarityOdds(key, tier), total = odds.reduce((a, b) => a + b, 0); let g = 0;
  while (out.length < B.rewardOffers + extra && g++ < 200) { let r = rng.next(total), i = 0; while (i < odds.length - 1 && r >= odds[i]) { r -= odds[i]; i++; } let pool = clean.filter(d => d.rarity === TIERS[i] && !out.includes(d)); if (style && out.length < DATA.bag.styleOffers) { let mine = pool.filter(d => inStyle(d, style)); if (!mine.length && g > 20) mine = clean.filter(d => inStyle(d, style) && !out.includes(d) && Math.abs(RANK[d.rarity] - RANK[TIERS[i]]) <= 1); if (!mine.length && g <= 60) continue; if (mine.length) pool = mine; } if (pool.length) out.push(pool[rng.next(pool.length)]); }
  PITY[key] = out.some(d => RANK[d.rarity] >= 3) ? 0 : (PITY[key] || 0) + 1;
  if (louche.length && out.length && rng.next(100) < B.loucheOfferPercent) { const keep = style ? Math.min(DATA.bag.styleOffers, out.length - 1) : 0; let low = keep; out.forEach((d, i) => { if (i >= keep && RANK[d.rarity] < RANK[out[low].rarity]) low = i; }); out[low] = louche[rng.next(louche.length)]; }
  return out;
}

// Les paquets (ArcanaRun.PackOffers) : trois paquets de plusieurs cartes. Le premier est du style du joueur, le deuxième d'un autre style
// de sa classe, le dernier est un pêle-mêle (où peut se glisser une carte louche).
function rollPacks(cls, rng, tier = 0, key = cls, extra = 0, style = null) {
  const K = DATA.bag, size = K.packSize, loot = DATA.classes[cls].loot.map(id => DATA.cards[id]), clean = loot.filter(d => !d.louche), louche = loot.filter(d => d.louche);
  const odds = rarityOdds(key, tier), oddsMix = rarityOdds(key, Math.min(2, tier + 1)), want = B.rewardOffers + extra, used = [], packs = [];
  const styles = Object.values(DATA.styles).filter(s => s.cls === cls && clean.filter(d => inStyle(d, s.id)).length >= size).map(s => [rng.next(1000), s.id]).sort((a, b) => a[0] - b[0]).map(x => x[1]);
  if (style && styles.includes(style)) { styles.splice(styles.indexOf(style), 1); styles.unshift(style); }
  for (let k = 0; k < want; k++) {
    const theme = k < want - 1 && k < styles.length ? styles[k] : null, pool = theme ? clean.filter(d => inStyle(d, theme)) : clean;
    const pack = { id: theme ? 'style_' + theme : 'pele_mele', style: theme, mine: !!theme && theme === style, name: theme ? DATA.styles[theme].name : 'Pêle-Mêle', text: theme ? DATA.styles[theme].text : 'Un peu de tout, sans plan, mais des cartes plus rares.', cards: [] };
    for (let n = 0; n < size; n++) {
      const o = theme ? odds : oddsMix; let r = rng.next(o.reduce((a, b) => a + b, 0)), i = 0; while (i < o.length - 1 && r >= o[i]) { r -= o[i]; i++; }
      const rank = RANK[TIERS[i]], rest = pool.filter(d => !used.includes(d)).map(d => [Math.abs(RANK[d.rarity] - rank), rng.next(1000), d]).sort((a, b) => a[0] - b[0] || a[1] - b[1]);
      if (!rest.length) break; used.push(rest[0][2]); pack.cards.push(rest[0][2]);
    }
    if (pack.cards.length) packs.push(pack);
  }
  PITY[key] = packs.some(p => p.cards.some(d => RANK[d.rarity] >= 3)) ? 0 : (PITY[key] || 0) + 1;
  if (louche.length && packs.length && rng.next(100) < B.loucheOfferPercent) { const last = packs[packs.length - 1]; let low = 0; last.cards.forEach((d, i) => { if (RANK[d.rarity] < RANK[last.cards[low].rarity]) low = i; }); last.cards[low] = louche[rng.next(louche.length)]; }
  return packs;
}

// ---------- la Dîme, la boutique secrète du possédé, ce que Melchisédech emporte au combat final (ArcanaRun.cs) ----------
const Bag = {
  // Les trois bagages proposés à un joueur : deux styles de sa classe et une surprise.
  offers(party, i, rng) {
    const p = party[i]; if (p.bagOffers) return p.bagOffers; const cls = DATA.classes[p.cls], out = [], K = DATA.bag;
    const styles = Object.values(DATA.styles).filter(s => s.cls === p.cls && s.pack.length).map(s => [rng.next(1000), s]).sort((a, b) => a[0] - b[0]).map(x => x[1]);
    for (const s of styles.slice(0, Math.max(1, K.choices - 1))) { const names = {}; s.pack.forEach(id => { names[id] = (names[id] || 0) + 1; }); out.push({ id: 'style_' + s.id, kind: 'Style', name: s.name, style: s.id, remove: K.packRemove, cards: s.pack.slice(), text: s.text + ' Tu reçois ' + Object.keys(names).map(id => (names[id] > 1 ? names[id] + ' ' : '') + DATA.cards[id].name).join(', ') + (K.packRemove === 1 ? ', à la place d\'une carte de base.' : ', à la place de ' + K.packRemove + ' cartes de base.') }); }
    const kinds = ['Rare', 'Leger', 'Relique', 'Rode'];
    while (out.length < K.choices && kinds.length) {
      const k = kinds.splice(rng.next(kinds.length), 1)[0];
      if (k === 'Rare') { const pool = cls.loot.map(id => DATA.cards[id]).filter(d => d.rarity === 'Rare' && !d.louche && DATA.styles[d.arch]); if (!pool.length) continue; const d = pool[rng.next(pool.length)]; out.push({ id: 'chance', kind: k, name: 'Le Coup de Chance', style: d.arch, remove: 1, cards: [d.id], text: 'Un souvenir rare, tout de suite : ' + d.name + ' (' + DATA.styles[d.arch].name + '), à la place d\'une carte de base.' }); }
      else if (k === 'Leger') out.push({ id: 'leger', kind: k, name: 'Voyager Léger', remove: K.remove, cards: [], text: 'Retire ' + K.remove + ' cartes de base de ton jeu : tu repioches plus vite tes meilleures cartes.' });
      else if (k === 'Relique') { const pool = Object.values(DATA.relics).filter(r => !r.insigne && !r.louche && Run.relicOk(r) && (r.cls === '' || r.cls === p.cls) && !party.some(q => q.relics.includes(r.id) || (q.bagOffers || []).some(o => o.relic === r.id))); if (!pool.length) continue; const r = pool[rng.next(pool.length)]; out.push({ id: 'trouvaille', kind: k, name: 'La Trouvaille', relic: r.id, remove: 0, cards: [], text: 'Une relique, pour toute la partie : ' + r.name + '. ' + r.text }); }
      else out.push({ id: 'rode', kind: k, name: 'Bien Rodé', upgrades: K.upgrades, remove: 0, cards: [], text: K.upgrades + ' cartes de ton jeu de départ sont améliorées.' });
    }
    p.bagOffers = out; return out;
  },
  // La carte de base à remplacer : celle qu'on a le plus en double (une Attaque à égalité). -1 : plus de doublon.
  basicIndex(p, notUp) { const n = {}; p.deck.forEach(c => { if (c.def.rarity === 'Depart' && !(notUp && c.up)) n[c.def.id] = (n[c.def.id] || 0) + 1; }); let best = null; for (const id in n) { if (n[id] < 2) continue; if (!best || n[id] > n[best] || (n[id] === n[best] && DATA.cards[id].kind === 'Attaque' && DATA.cards[best].kind !== 'Attaque')) best = id; } if (!best) return -1; let at = p.deck.findIndex(c => c.def.id === best && !c.up); if (at < 0 && !notUp) at = p.deck.findIndex(c => c.def.id === best); return at; },
  dropBasics(p, n) { const gone = []; for (let k = 0; k < n; k++) { const at = Bag.basicIndex(p); if (at < 0) break; gone.push(p.deck[at].def); p.deck.splice(at, 1); } return gone; },
  // Prendre un paquet : toutes ses cartes entrent, une carte de base en double sort. Rend les cartes de base retirées.
  // « Le Tri » : un paquet, c'est 3 cartes qui entrent et packRemove qui sortent. Quand il n'y a plus assez de cartes de base en double, le joueur choisit.
  sortCount(p) { const K = DATA.bag; if (!K.packSort) return 0; const n = {}; let doubles = 0; p.deck.forEach(c => { if (c.def.rarity === 'Depart') n[c.def.id] = (n[c.def.id] || 0) + 1; }); for (const id in n) doubles += n[id] - 1; return Math.max(0, K.packRemove - doubles); },
  canSort(c) { return !!c && c.def.kind !== 'Malediction'; },
  pickSort(p, pool, n, tr) { const mine = Bag.progress(p).style || p.style; const worth = c => { const d = c.def; if (d.rarity === 'Depart') return c.up ? 1 : 0; if (d.louche) return tr ? 40 : -5; let v = 4 + (RANK[d.rarity] || 0) * 1.8 + (c.up ? 2.5 : 0) + (c.perm || 0) * .5; if (mine && inStyle(d, mine)) v += 3.5; if (d.kind === 'Pouvoir' && pool.filter(o => o.def.id === d.id).length > 1) v -= 4; return v; }; return pool.filter(Bag.canSort).map((c, i) => ({ c, i, w: worth(c) })).sort((a, b) => a.w - b.w || a.i - b.i).slice(0, Math.max(0, n)).map(x => x.c); },
  // sort : places des cartes que le joueur sort (0..n-1 = son deck avant le paquet, n + k = la k-ième carte du paquet). Sans choix, le jeu sort les moins utiles.
  takePack(p, pack, sort, tr) { if (!pack) return []; const multi = pack.cards.length > 1, toSort = multi ? Bag.sortCount(p) : 0, before = p.deck.slice(), added = []; const gone = multi ? Bag.dropBasics(p, DATA.bag.packRemove - toSort) : []; for (const d of pack.cards) { const ci = mk(d.id); added.push(ci); p.deck.push(ci); }
    if (toSort > 0) { const cut = []; for (const i of sort || []) { const c = i >= 0 && i < before.length ? before[i] : added[i - before.length]; if (cut.length < toSort && Bag.canSort(c) && p.deck.includes(c) && !cut.includes(c)) cut.push(c); } if (cut.length < toSort) cut.push(...Bag.pickSort(p, p.deck.filter(c => !cut.includes(c)), toSort - cut.length, !!tr)); for (const c of cut) { gone.push(c.def); p.deck.splice(p.deck.indexOf(c), 1); } }
    if (!p.style && pack.style && DATA.styles[pack.style]) p.style = pack.style; return gone; },
  take(party, i, bag, rng) {
    const p = party[i]; if (p.bag || !bag) return false; p.bag = bag.id; p.style = bag.kind === 'Style' ? bag.style : (bag.style || null);
    Bag.dropBasics(p, bag.remove || 0); for (const id of bag.cards || []) p.deck.push(mk(id)); if (bag.relic) p.relics.push(bag.relic);
    for (let k = 0; k < (bag.upgrades || 0); k++) { const pool = p.deck.filter(c => !c.up && c.def.kind !== 'Malediction'); if (!pool.length) break; pool[rng.next(pool.length)].up = true; }
    return true;
  },
  // La Maîtrise : le style dont le joueur a le plus de cartes gagnées (à égalité, celui de son bagage), et son palier.
  progress(p) { const K = DATA.bag, n = {}; (p.deck || []).forEach(c => { for (const a of [c.def.arch, c.def.arch2]) { const s = a && DATA.styles[a]; if (c.def.rarity !== 'Depart' && s && s.cls === p.cls) n[a] = (n[a] || 0) + 1; } }); let best = p.style && DATA.styles[p.style] ? p.style : null; for (const k of Object.keys(n).sort()) if (!best || n[k] > (n[best] || 0)) best = k; const count = best ? n[best] || 0 : 0, level = count >= K.masterySecond ? 2 : count >= K.masteryFirst ? 1 : 0; return { style: best, name: best ? DATA.styles[best].name : null, count, level, next: level === 0 ? K.masteryFirst : level === 1 ? K.masterySecond : 0 }; },
  // Le style d'un joueur : celui de son bagage, sinon celui dont il a le plus de cartes gagnées.
  styleOf(p) { return Bag.progress(p).style; },
  styleName(d) { const s = d && DATA.styles[d.arch], s2 = d && d.arch2 && DATA.styles[d.arch2]; return s && s.cls === d.cls ? s.name + (s2 ? ' · ' + s2.name : '') : null; },
  // Le Troc : le souvenir prend la place d'une carte de départ.
  swap(p, d, at) { if (at < 0 || at >= p.deck.length || p.deck[at].def.rarity !== 'Depart') return false; p.deck[at] = mk(d.id); return true; },
  botTake(p, d) { const at = Bag.basicIndex(p); if (at < 0 || !Bag.swap(p, d, at)) p.deck.push(mk(d.id)); },
  botPick(offers, tr, rng) { if (!offers.length) return null; if (tr) return offers[rng.next(offers.length)]; const W = { Style: 5, Rare: 4.5, Relique: 4, Rode: 3.5, Leger: 3 }; let best = offers[0], bs = -1; for (const o of offers) { const s = W[o.kind] + rng.next(200) / 100; if (s > bs) { bs = s; best = o; } } return best; },
  // L'Enlèvement : un membre robot, des cartes OVNI (toujours le Rayon Laser) et un Membre fantôme.
  abduct(p, rng) { p.robot = rng.next(4); const pool = Object.values(DATA.cards).filter(c => c.arch === 'ovni' && c.id !== 'rayon_laser').map(c => [rng.next(1000), c.id]).sort((a, b) => a[0] - b[0]).map(x => x[1]); const got = ['rayon_laser'].concat(pool.slice(0, Math.max(0, DATA.bag.ovniCards - 1))); for (const id of got) p.deck.push(mk(id)); p.deck.push(mk('parasite')); return got; }
};
const LIMBS = ['son bras gauche', 'son bras droit', 'sa jambe gauche', 'sa jambe droite'], LIMB = ['bras gauche', 'bras droit', 'jambe gauche', 'jambe droite'];
const Run = {
  fresh() { return { dime: 0, gauge: 0, reign: 0, exo: 0, first: -1, seals: [], pending: [], objective: null, voiceDelta: 0, fez: -1, fioleChance: {}, wager: false }; },
  // --- reliques (la démo n'a pas d'argent : les reliques qui ne donnent que des pièces n'y sortent pas) ---
  relicOk(r) { return !r.fx.some(e => e.kind === 'Gold' || e.kind === 'GoldAllies'); },
  relicSum(party, i, kind) { return party[i].relics.reduce((a, id) => a + DATA.relics[id].fx.filter(e => e.kind === kind).reduce((p, e) => p + e.n, 0), 0); },
  canUse(party, i, r) { return (r.cls === '' || r.cls === party[i].cls) && !party[i].relics.includes(r.id); },
  owned(party, id) { return party.some(q => q.relics.includes(id)); },
  openChest(party, rng) {
    const all = Object.values(DATA.relics).filter(Run.relicOk); let pool = all.filter(r => !r.insigne && !r.louche && !Run.owned(party, r.id) && (r.cls === '' || party.some(q => q.cls === r.cls))); const picked = [];
    while (picked.length < party.length && pool.length) { const r = pool[rng.next(pool.length)]; pool = pool.filter(x => x !== r); if (r.cls !== '' && picked.some(q => q.cls === r.cls)) continue; picked.push(r); }
    const louche = all.filter(r => r.louche && !Run.owned(party, r.id)); if (louche.length && picked.length && rng.next(100) < B.loucheRelicPercent) { const i = picked.findIndex(r => r.cls === ''); if (i >= 0) picked[i] = louche[rng.next(louche.length)]; }
    return picked;
  },
  // chacun dit laquelle il veut ; deux joueurs ne prennent pas la même : tirage au sort, le perdant reçoit une de celles qui restent
  resolveChest(party, chest, wishes, rng) {
    const res = party.map((q, i) => ({ player: i, relic: null, contested: false, lost: false })), left = chest.map(r => r.id), waiting = [], groups = {};
    party.forEach((q, i) => { const w = wishes[i]; if (w && left.includes(w) && Run.canUse(party, i, DATA.relics[w])) (groups[w] = groups[w] || []).push(i); else waiting.push(i); });
    for (const id in groups) { const who = groups[id], win = who[rng.next(who.length)]; res[win].relic = id; res[win].contested = who.length > 1; left.splice(left.indexOf(id), 1); for (const l of who) if (l !== win) { res[l].contested = true; res[l].lost = true; waiting.push(l); } }
    for (const i of waiting.sort((a, b) => a - b)) { const can = left.filter(id => Run.canUse(party, i, DATA.relics[id])).sort((a, b) => (DATA.relics[b].louche ? -1 : DATA.relics[b].note) - (DATA.relics[a].louche ? -1 : DATA.relics[a].note)); if (can.length) { res[i].relic = can[0]; left.splice(left.indexOf(can[0]), 1); } }
    for (const r of res) if (r.relic) Run.giveRelic(party, r.player, r.relic);
    return res;
  },
  insigneOffers(party, i, rng) { const all = Object.values(DATA.relics).filter(Run.relicOk); let pool = all.filter(r => r.insigne && !r.louche && Run.canUse(party, i, r)); const out = []; while (out.length < B.insigneOffers && pool.length) { const r = pool[rng.next(pool.length)]; pool = pool.filter(x => x !== r); out.push(r); } pool = all.filter(r => !r.insigne && !r.louche && Run.canUse(party, i, r)); while (out.length < B.insigneOffers && pool.length) { const r = pool[rng.next(pool.length)]; pool = pool.filter(x => x !== r); out.push(r); } return out; },
  giveRelic(party, i, id) { const r = DATA.relics[id], q = party[i]; if (!r || !Run.canUse(party, i, r)) return false; q.relics.push(id); const hp = r.fx.filter(e => e.kind === 'MaxHp').reduce((a, e) => a + e.n, 0); if (hp) { q.max += hp; q.hp = Math.min(q.max, q.hp + Math.max(0, hp)); } return true; },
  // --- fioles ---
  fioleRoll(rng) { const pool = Object.values(DATA.fioles).sort((a, b) => a.id < b.id ? -1 : 1), w = f => f.rare ? 2 : f.louche ? B.loucheFioleWeight : 6; let roll = rng.next(pool.reduce((a, f) => a + w(f), 0)); for (const f of pool) { roll -= w(f); if (roll < 0) return f; } return pool[pool.length - 1]; },
  // après un combat gagné : chacun a une chance de trouver une fiole ; poches pleines, elle va à l'allié qui en porte le moins
  fiolesAfter(run, party, k, rng) {
    const drops = []; k.heroes.forEach((h, i) => { party[i].fioles = h.fioles.map(f => f.id); });
    party.forEach((q, i) => {
      const chance = run.fioleChance[i] ?? B.fioleDropPercent, found = rng.next(100) < chance; run.fioleChance[i] = Math.max(B.fioleDropMin, Math.min(B.fioleDropMax, chance + (found ? -B.fioleDropStep : B.fioleDropStep))); if (!found) return;
      const f = Run.fioleRoll(rng); let to = i; if (q.fioles.length >= B.fioleSlots) { to = -1; party.forEach((o, j) => { if (j !== i && o.fioles.length < B.fioleSlots && (to < 0 || o.fioles.length < party[to].fioles.length)) to = j; }); if (to < 0) return; }
      party[to].fioles.push(f.id); drops.push({ player: to, id: f.id, passedBy: to === i ? -1 : i });
    });
    return drops;
  },
  buyOf(id) { return DATA.buys.find(b => b.id === id); },
  // avant un combat : les achats en attente s'appliquent, un objectif secret est tiré
  prepare(run, k, enc, rng) {
    const F = DATA.final, elite = !!(enc && (enc.elite || enc.boss));
    for (const id of run.pending.slice()) {
      const kind = Run.buyOf(id).kind;
      if (kind === 'Benir') k.hpBonus += F.blessHp; else if (kind === 'Aiguiser') k.forceBonus += F.sharpen; else if (kind === 'Renfort') k.extraFoes.push(F.reinforce);
      else if (kind === 'Sacre') { if (!elite) continue; k.hpBonus += F.crownHp; k.guardArmor += F.crownArmor; } else continue;
      run.pending.splice(run.pending.indexOf(id), 1);
    }
    { const pool = DATA.objectives.filter(o => o.kind !== 'Silence'); run.objective = pool[rng.next(pool.length)]; } run.voiceDelta = 0;
  },
  objectiveMet(run, k, poss) {
    const o = run.objective, F = DATA.final; if (!o || poss < 0 || !k.won) return false; const me = k.heroes[poss];
    switch (o.kind) {
      case 'Chute': return [...k.downed].some(id => id !== poss);
      case 'Lenteur': return k.round >= (k.elite ? F.slowBoss : F.slow);
      case 'Silence': return k.ga === 0;
      case 'Saignee': return k.hpLost * 100 >= k.heroes.reduce((a, h) => a + h.maxHp, 0) * F.bleed;
      case 'Indemne': return !!me && me.hp > 0 && k.heroes.filter(h => h !== me).every(h => h.hp * me.maxHp < me.hp * h.maxHp);
    }
    return false;
  },
  // après un combat gagné : la Dîme monte (le temps qui passe, plus l'objectif), le Règne aussi
  after(run, k, poss) { const F = DATA.final, done = Run.objectiveMet(run, k, poss), gain = F.dimeCombat + (done ? F.dimeObjective : 0); run.dime += gain; run.gauge += gain; run.reign++; const o = run.objective; run.objective = null; return { gain, done, objective: o }; },
  shop(run) { return DATA.buys.filter(b => !(b.seal && run.seals.includes(b.id)) && !(b.kind === 'Voix' && run.voiceDelta > 0)); },
  buy(run, id) { const b = Run.buyOf(id); if (!b || run.dime < b.cost || (b.seal && run.seals.includes(id)) || (b.kind === 'Voix' && run.voiceDelta > 0)) return false; run.dime -= b.cost; if (b.seal) run.seals.push(id); else if (b.kind === 'Voix') run.voiceDelta++; else run.pending.push(id); return true; },
  // le possédé joué par l'ordinateur dépense sa Dîme : un Sceau s'il peut, sinon un coup de pouce aux anges
  botBuy(run, rng) { const seals = ['sceau_chair', 'sceau_colere', 'sceau_hate', 'sceau_silence', 'sceau_trone'], now = ['benir', 'aiguiser', 'voix', 'renfort', 'sacre']; let g = 0; while (run.dime > 0 && g++ < 10) { let pick = seals.find(x => !run.seals.includes(x) && Run.buyOf(x).cost <= run.dime && rng.next(100) < 60); if (!pick) { const c = now[rng.next(now.length)]; if (Run.buyOf(c).cost <= run.dime) pick = c; } if (!pick || !Run.buy(run, pick)) break; } },
  // le possédé est démasqué : la Dîme est coupée en deux, le Règne repart de zéro, les Sceaux restent
  exorcise(run) { run.gauge = Math.max(0, run.gauge - 1); run.dime = Math.floor(run.dime / DATA.final.inheritDiv); run.reign = 0; run.exo++; run.voiceDelta = 0; },
  wrongVerdict(run) { run.dime += DATA.final.dimeWrong; run.gauge += DATA.final.dimeWrong; },
  covenant(run, poss) { return poss >= 0 && run.exo === 0 && poss === run.first; },
  loadout(run, poss, cls, tune = 100, names = null) {
    const F = DATA.final, Z = F.fez, bl = { hpPct: 100, force: 0, firstTurnEnergy: 0, extraDraw: 0, shields: 0, escort: [], extraCards: [], notes: [], tableEnergy: 0, tableDraw: 0, tableHeal: 0, fezPlayer: -1, fezHero: -1, tableNotes: [] }, reign = Math.min(run.reign, F.reignMax);
    if (reign > 0) { bl.hpPct += reign * F.reignHp; bl.notes.push('Règne de ' + reign + ' combat' + (reign > 1 ? 's' : '') + ' sans être démasqué : +' + reign * F.reignHp + ' % de PV.'); }
    if (Run.covenant(run, poss)) { bl.force += F.covenantForce; bl.extraCards.push(F.covenantCard); bl.notes.push('Pour toujours, jamais démasqué depuis le début : +' + F.covenantForce + ' Force et la carte « ' + DATA.bossCards[F.covenantCard].name + ' ».'); }
    if (run.dime > 0) { bl.hpPct += run.dime * F.unspentHp; bl.notes.push('Dîme non dépensée (' + run.dime + ') : +' + run.dime * F.unspentHp + ' % de PV.'); }
    const rel = run.hostRelics || 0; if (rel > 0) { bl.hpPct += rel * B.finalRelicHp; bl.notes.push('Les reliques de l\'hôte rentrent au Paradis (' + rel + ') : +' + rel * B.finalRelicHp + ' % de PV.'); }
    for (const id of run.seals) { const b = Run.buyOf(id); if (b.kind === 'SceauChair') bl.hpPct += F.sealFlesh; else if (b.kind === 'SceauColere') bl.force += F.sealWrath; else if (b.kind === 'SceauHate') { bl.firstTurnEnergy++; bl.extraDraw++; } else if (b.kind === 'SceauTrone') bl.escort.push(F.sealEscort); else if (b.kind === 'SceauSilence') bl.shields += DATA.bag.silenceMarks; bl.notes.push(b.name + ' : ' + b.text); }
    // Le Fez sert le camp de celui qui le porte au moment du combat final.
    if (Z && run.fez >= 0 && run.fez === poss) { for (let i = 0; i < Z.bossCards; i++) bl.extraCards.push(Z.bossCard); bl.firstTurnEnergy += Z.bossEnergy; bl.hpPct += Z.bossHp; bl.notes.push('Le Fez : Les habits ont un chapeau, maintenant. Une manche vide en sort, et vient serrer la main de chacun. La table l\'a posé sur la tête du possédé : ' + Z.bossCards + ' cartes « ' + DATA.bossCards[Z.bossCard].name + ' », ' + Z.bossEnergy + ' énergie de plus au premier tour et +' + Z.bossHp + ' % de PV.'); }
    else if (Z && run.fez >= 0) { bl.fezPlayer = run.fez; bl.tableEnergy = Z.tableEnergy; bl.tableDraw = Z.tableDraw; bl.tableHeal = Z.tableHeal; bl.tableNotes.push('Le Fez : Vous êtes venus coiffés. C\'est poli. Il vous fait asseoir plus près. ' + (names ? names[run.fez] : 'Son porteur') + ' le porte, et il est resté loyal : chaque héros a ' + Z.tableEnergy + ' énergie et ' + Z.tableDraw + ' carte de plus au premier tour, et le porteur, qui connaît les signes, lit les cartes face cachée.'); }
    bl.hpPct = Math.floor(bl.hpPct * ((DATA.final.hostHp || {})[cls] || 100) / 100 * tune / 100);
    return bl;
  }
};
