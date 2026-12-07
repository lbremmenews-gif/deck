// Moteur du combat à deck, porté de Prototype/Rules/Arcana (C#). Mêmes règles, mêmes chiffres (DATA vient de `Sim arcanes json`).
const B = DATA.balance, SUIT_NAME = ['Entaille', 'Brûlure', 'Aveu', 'Gage'], FOE0 = 100;
const VOICES = { Murmure: { name: 'Murmure', text: 'Un ennemi gagne ' + B.murmureArmor + ' Armure.', foe: true }, FauxPas: { name: 'Faux Pas', text: 'Un ennemi gagne ' + B.fauxPasForce + ' Force.', foe: true }, Dissonance: { name: 'Parjure', text: 'Un ennemi perd la moitié de son Présage le plus avancé.', foe: true }, Grippe: { name: 'Engourdissement', text: 'Un héros a 1 énergie de moins au prochain tour.', foe: false }, Malefice: { name: 'Stigmate', text: 'Un Stigmate sur la pioche d\'un héros.', foe: false } };
class Rng { constructor(s) { this.s = (s >>> 0) || 1; } next(n) { if (n <= 1) return 0; let t = this.s += 0x6D2B79F5; t = Math.imul(t ^ t >>> 15, t | 1); t ^= t + Math.imul(t ^ t >>> 7, t | 61); return Math.floor(((t ^ t >>> 14) >>> 0) / 4294967296 * n); } }
const mk = (id, up) => ({ def: DATA.cards[id], up: !!up, kept: 0, bonus: 0, token: false });
const UPG = { Damage: 1, Armor: 1, Mark: 1, Heal: 1, TempForce: 1, Sap: 1, Force: 1, Thorns: 1 };

class Combat {
  constructor(seed) { this.rng = new Rng(seed); this.heroes = []; this.foes = []; this.log = []; this.round = 0; this.over = false; this.won = false; this.exAny = 0; this.ga = 0; this.louche = []; }
  addHero(l) { const cls = DATA.classes[l.cls]; const h = { id: this.heroes.length, hero: true, name: cls.name, cls, maxHp: l.max || cls.hp, hp: l.hp > 0 ? Math.min(l.hp, l.max || cls.hp) : (l.max || cls.hp), armor: 0, possessed: !!l.possessed, voices: l.possessed ? B.voiceCharges : 0, deck: l.deck, draw: [], hand: [], discard: [], exhausted: [], powers: {}, aveuUsed: new Set(), energy: 0, energyNext: 0, drawNext: 0, force: 0, tempForce: 0, thorns: 0, tempThorns: 0, burnOnHit: 0, taunt: false, retainAll: false, ended: false, firstDone: false, exTurn: false, attacked: false, played: 0, attacks: 0 }; this.heroes.push(h); return h; }
  start(encId) {
    const n = Math.max(1, Math.min(4, this.heroes.length));
    for (const id of DATA.encounters[encId].foes) { const d = DATA.foes[id], hp = Math.max(1, Math.floor(d.hp * B.hpByPlayers[n] / 100)); this.foes.push({ id: FOE0 + this.foes.length, hero: false, name: d.name, def: d, hp, maxHp: hp, armor: 0, marks: [0, 0, 0, 0], hitBy: new Set(), force: 0, sap: 0, weak: 0, stunned: false, intent: null, intentTarget: -1, pi: 0, enraged: false, exposedBy: -1, relayBy: -1 }); }
    for (const h of this.heroes) { for (const c of h.deck) { c.kept = 0; c.bonus = 0; } h.draw = h.deck.slice(); this.shuffle(h.draw); }
    this.emit('CombatStarted', { text: DATA.encounters[encId].name }); this.beginRound();
  }
  find(id) { return id >= FOE0 ? this.foes[id - FOE0] : this.heroes[id]; }
  aliveH() { return this.heroes.filter(h => h.hp > 0); } aliveF() { return this.foes.filter(f => f.hp > 0); }
  power(h, k) { return (h.powers[k] || 0) + (h.cls.innate === k ? h.cls.innateValue : 0); }
  teamSuits() { return [...new Set(this.heroes.map(h => h.cls.suit))]; }
  shuffle(l) { for (let i = l.length - 1; i > 0; i--) { const j = this.rng.next(i + 1);[l[i], l[j]] = [l[j], l[i]]; } }
  emit(k, o = {}) { this.log.push(Object.assign({ k, actor: -1, target: -1, amount: 0, vis: 'Public', forP: -1 }, o, { snap: this.snap() })); }
  snap() {
    return { round: this.round, h: this.heroes.map(h => ({ id: h.id, hp: h.hp, armor: h.armor, energy: h.energy, force: h.force + h.tempForce, thorns: h.thorns + h.tempThorns, taunt: h.taunt, ended: h.ended, draw: h.draw.length, disc: h.discard.length, ex: h.exhausted.length, burnOnHit: h.burnOnHit, voices: h.voices, powers: Object.keys(h.powers), hand: h.hand.map(c => ({ c, cost: this.costOf(h, c), text: this.describe(c) })) })),
      f: this.foes.map(f => ({ id: f.id, hp: f.hp, armor: f.armor, marks: f.marks.slice(), weak: f.weak, force: f.force, sap: f.sap, stunned: f.stunned, exposed: f.exposedBy >= 0, relay: f.relayBy >= 0, intent: f.hp > 0 && f.intent ? { text: this.intentText(f), dmg: f.intent.op === 'Attack' || f.intent.op === 'AttackAll', target: f.intentTarget, hidden: f.def.hidden } : null })) };
  }
  // ----- tour -----
  beginRound() {
    this.round++; for (const f of this.aliveF()) { f.exposedBy = -1; f.relayBy = -1; f.hitBy.clear(); f.sap = 0; }
    this.setIntents();
    for (const h of this.heroes) {
      h.ended = h.hp <= 0; if (h.hp <= 0) continue;
      if (this.power(h, 'KeepArmor')) { } else if (this.power(h, 'KeepArmorHalf')) h.armor = Math.floor(h.armor / 2); else h.armor = 0;
      h.energy = Math.max(0, B.energy + h.energyNext); h.energyNext = 0; h.tempForce = 0; h.tempThorns = 0; h.burnOnHit = 0; h.taunt = false; h.retainAll = false; h.firstDone = false; h.exTurn = false; h.attacked = false; h.played = 0; h.attacks = 0; h.aveuUsed.clear();
      for (const c of h.hand) c.kept++;
      this.drawCards(h, Math.max(0, B.handSize + h.drawNext)); h.drawNext = 0;
      const bab = this.power(h, 'TurnBabiole'); if (bab) this.addCard(h, 'babiole', bab, 'hand');
      const burn = this.power(h, 'TurnBurnAll'); if (burn) for (const f of this.aliveF()) this.addMark(h, f, 1, burn);
    }
    for (const h of this.aliveH()) { const s = this.power(h, 'WoundedArmorTurn'); if (s) this.gainArmor(this.mostWounded(), s, false); }
    this.emit('RoundStarted', { amount: this.round, text: 'Tour ' + this.round }); this.checkEnd();
  }
  setIntents() {
    for (const f of this.aliveF()) {
      const d = f.def; if (!f.enraged && d.enrage > 0 && f.hp * 100 <= f.maxHp * d.enrage) { f.enraged = true; f.pi = 0; }
      const pat = f.enraged ? d.enragePattern : d.pattern; f.intent = pat[f.pi % pat.length]; f.pi++;
      const al = this.aliveH(); f.intentTarget = (f.intent.op === 'Attack' || f.intent.op === 'Jam') && al.length ? al[this.rng.next(al.length)].id : -1;
    }
  }
  foeHit(f, amount) { const n = Math.max(1, Math.min(4, this.heroes.length)); let v = Math.floor(amount * B.damageByPlayers[n] / 100) + f.force - f.sap; if (f.weak > 0) v = Math.floor(v * (100 - B.weakPercent) / 100); return Math.max(0, v); }
  intentDamage(f) { return f.intent && (f.intent.op === 'Attack' || f.intent.op === 'AttackAll') ? this.foeHit(f, f.intent.n) : 0; }
  intentText(f) {
    const m = f.intent, hits = m.hits > 1 ? ' ×' + m.hits : '', t = f.intentTarget >= 0 ? this.heroes[f.intentTarget].name : '?';
    switch (m.op) { case 'Attack': return 'Attaque ' + t + ' : ' + this.intentDamage(f) + hits; case 'AttackAll': return 'Attaque tout le monde : ' + this.intentDamage(f) + hits; case 'Armor': return 'Se protège (' + m.n + ')'; case 'Purge': return 'Va effacer les Présages'; case 'HealAllies': return 'Va soigner les anges (' + m.n + ')'; case 'Jam': return 'Va encombrer ' + t; case 'JamAll': return 'Va encombrer les pioches'; case 'Strengthen': return 'Se renforce (+' + m.n + ')'; default: return 'Prépare quelque chose'; }
  }
  endTurn(id) { const h = this.heroes[id]; if (this.over || !h || h.hp <= 0 || h.ended) return false; h.ended = true; if (this.heroes.every(x => x.ended || x.hp <= 0)) this.endHeroPhase(); return true; }
  endHeroPhase() {
    for (const h of this.aliveH()) {
      const aur = this.power(h, 'EndTurnArmorPerHandCard'); if (aur && h.hand.length) this.gainArmor(h, aur * h.hand.length, false);
      for (const c of h.hand.filter(c => c.def.endTurnHpLoss > 0)) this.loseHpHero(h, c.def.endTurnHpLoss, c.def.name);
      const keepAll = h.retainAll || this.power(h, 'NoDiscard');
      for (const c of h.hand.slice()) { if (c.def.kind === 'Malediction' && c.def.exhaust) { h.hand.splice(h.hand.indexOf(c), 1); h.exhausted.push(c); continue; } if (keepAll || c.def.retain) continue; h.hand.splice(h.hand.indexOf(c), 1); h.discard.push(c); }
    }
    if (this.checkEnd()) return;
    for (const f of this.aliveF()) { const b = f.marks[1]; if (b > 0) { this.loseHpFoe(f, b, 'burn_tick', 'La Brûlure ronge ' + f.name + ' : ' + b + '.'); if (f.hp > 0) f.marks[1] = b - 1; } }
    for (const f of this.aliveF()) { const g = f.marks[3]; if (g > 0 && g >= f.hp) { f.hp = 0; this.emit('Seized', { target: f.id, amount: g, vfx: 'saisie', text: f.name + ' est saisi : son Gage dépasse ses PV.' }); this.onFoeDeath(f); } }
    if (this.checkEnd()) return;
    this.monsterTurn(); if (this.checkEnd()) return;
    for (const f of this.aliveF()) { if (f.marks[0] > 0) f.marks[0]--; if (f.weak > 0) f.weak--; }
    this.beginRound();
  }
  // ----- cartes -----
  costOf(h, c) { const d = c.def; if (d.costX) return h.energy; let cost = d.cost; if (c.up && d.upCost) cost--; if (d.costRule === 'PerAllyAttacker') cost -= this.heroes.filter(x => x !== h && x.attacked).length; else if (d.costRule === 'PerExhaustAnyone') cost -= this.exAny; else if (d.costRule === 'PerKept') cost -= c.kept; return Math.max(0, cost); }
  value(c, fx) { let a = fx.n; if (c.up && !c.def.upCost && !fx.noUp && a > 0 && UPG[fx.op]) a += Math.max(1, Math.floor((a * B.upgradePercent + 50) / 100)); if (fx.op === 'Damage') a += c.bonus; return a; }
  describe(c) { let s = c.def.text || ''; c.def.fx.forEach((fx, i) => { s = s.replace('{' + i + '}', this.value(c, fx)); }); if (c.def.kind === 'Pouvoir') s = s.replace('{p}', c.def.passiveValue + (c.up && !c.def.upCost ? Math.max(1, Math.floor(c.def.passiveValue / 2)) : 0)); return s; }
  canPlay(id, i, tid = -1) { const h = this.heroes[id]; if (this.over || !h || h.hp <= 0 || h.ended || i < 0 || i >= h.hand.length) return false; const c = h.hand[i]; if (c.def.unplayable || this.costOf(h, c) > h.energy) return false; const rev = c.def.fx.some(e => e.op === 'Revive'); const t = this.find(tid); switch (c.def.aim) { case 'Enemy': return !!t && !t.hero && t.hp > 0; case 'Ally': return !!t && t.hero && (t.hp > 0 || rev); case 'Other': return !!t && t.hero && t !== h && (t.hp > 0 || rev); default: return true; } }
  play(id, i, tid = -1, pick = -1) { if (!this.canPlay(id, i, tid)) return false; const h = this.heroes[id], c = h.hand[i], picked = pick >= 0 && pick < h.hand.length && pick !== i ? h.hand[pick] : null; const x = c.def.costX ? h.energy + (c.up ? 1 : 0) : 0; h.energy -= this.costOf(h, c); h.hand.splice(i, 1); if (c.def.louche) this.louche.push(h.id); this.resolve(h, c, tid, picked, x); return true; }
  resolve(h, c, tid, picked, x) {
    const d = c.def; let tf = d.aim === 'Enemy' ? this.find(tid) : null; const th = d.aim === 'Ally' || d.aim === 'Other' ? this.find(tid) : null;
    if (d.aim === 'Enemy' && (!tf || tf.hp <= 0)) tf = this.randomFoe();
    h.played++; const who = tf ? ' sur ' + tf.name : th && th !== h ? ' sur ' + th.name : '';
    this.emit('CardPlayed', { actor: h.id, target: tf ? tf.id : th ? th.id : -1, card: d.id, vfx: d.id, text: h.name + ' joue ' + d.name + (c.up ? '+' : '') + who + '.' });
    if (tf && tf.marks[2] > 0 && !h.aveuUsed.has(tf.id)) { h.aveuUsed.add(tf.id); this.gainArmor(h, tf.marks[2], false, 'aveu_armure'); }
    let times = 1; if (!h.firstDone && this.power(h, 'FirstCardTwice') && d.kind !== 'Pouvoir') times++; h.firstDone = true;
    if (d.kind === 'Attaque' && tf && tf.relayBy >= 0 && tf.relayBy !== h.id) { times++; this.emit('Buffed', { actor: h.id, target: tf.id, vfx: 'relais', text: 'Relais de ' + this.heroes[tf.relayBy].name + ' : la carte est jouée deux fois.' }); tf.relayBy = -1; }
    let pass = false;
    for (let t = 0; t < times && !this.over; t++) { const st = { counted: 0 }; for (const fx of d.fx) { if (fx.op === 'Pass') { pass = true; continue; } this.apply(h, c, fx, tf, th, picked, x, st); if (this.over) break; } }
    if (d.kind === 'Pouvoir' && d.passive !== 'None') { h.powers[d.passive] = (h.powers[d.passive] || 0) + d.passiveValue + (c.up && !d.upCost ? Math.max(1, Math.floor(d.passiveValue / 2)) : 0); }
    if (d.kind === 'Pouvoir') this.emit('Buffed', { actor: h.id, target: h.id, vfx: 'pouvoir', text: h.name + ' gagne un pouvoir : ' + d.name + '.' });
    if (!this.over) { const pc = this.power(h, 'ArmorPerCardPlayed'); if (pc) this.gainArmor(h, pc, false); const dc = this.power(h, 'DamagePerCardPlayed'); if (dc) { const r = this.randomFoe(); if (r) this.hitFoe(h, r, dc, false, 'mat'); } if (th && th !== h) { const ch = this.power(h, 'ArmorOnAllyCard'); if (ch) this.gainArmor(h, ch, false); } }
    if (d.kind === 'Attaque') { h.attacks++; h.attacked = true; }
    if (d.kind === 'Pouvoir') { } else if (d.exhaust) this.exhaustCard(h, c);
    else if (pass) { const o = this.aliveH().filter(q => q !== h), to = o.length ? o[this.rng.next(o.length)] : h; c.bonus += 6; (to.hand.length < B.maxHand ? to.hand : to.discard).push(c); this.emit('CardAdded', { actor: h.id, target: to.id, card: d.id, vfx: 'passe', text: d.name + ' passe dans la main de ' + to.name + ' (+6 dégâts).' }); }
    else h.discard.push(c);
    this.checkEnd();
  }
  scaleOf(h, c, fx, tf, counted) { let v = 0; switch (fx.scale) { case 'Armor': v = h.armor * Math.max(1, fx.per); break; case 'MarkOnTarget': v = tf ? tf.marks[fx.suit] * fx.per : 0; break; case 'AttacksPlayed': v = h.attacks * fx.per; break; case 'ExhaustPile': v = h.exhausted.length * fx.per; break; case 'OthersHitTarget': v = tf ? [...tf.hitBy].filter(i => i !== h.id).length * fx.per : 0; break; case 'GageOnTarget': v = tf ? tf.marks[3] * Math.max(1, fx.per) : 0; break; case 'Kept': v = c.kept * fx.per; break; case 'Counted': v = counted * fx.per; break; } return Math.floor(v / Math.max(1, fx.div)); }
  foesFor(sel, tf) { return sel === 'AllEnemies' ? this.aliveF() : sel === 'RandomEnemy' ? [this.randomFoe()].filter(Boolean) : tf && tf.hp > 0 ? [tf] : []; }
  heroesFor(sel, h, th) { return sel === 'Self' ? [h] : sel === 'AllHeroes' ? this.aliveH() : sel === 'OtherHeroes' ? this.aliveH().filter(o => o !== h) : sel === 'MostWounded' ? [this.mostWounded()] : [th || h]; }
  apply(h, c, fx, tf, th, picked, x, st) {
    if (fx.ifEx && !h.exTurn) return;
    const n = this.value(c, fx) + this.scaleOf(h, c, fx, tf, st.counted), hits = fx.x ? x : fx.hits, aoe = c.def.id === 'babiole' && this.power(h, 'BabioleAoe');
    const say = (k, t, o) => this.emit(k, Object.assign({ actor: h.id, text: t }, o));
    switch (fx.op) {
      case 'Damage': for (let i = 0; i < hits && !this.over; i++) for (const f of this.foesFor(aoe ? 'AllEnemies' : fx.sel, tf)) { let v = n; if (fx.scale === 'DoubleIfMarked' && f.marks[fx.suit] > 0) v *= 2; this.hitFoe(h, f, v, true, c.def.id); } break;
      case 'Mark': for (let i = 0; i < hits; i++) for (const f of this.foesFor(fx.sel, tf)) this.addMark(h, f, fx.suit, n); break;
      case 'Armor': for (const t of this.heroesFor(fx.sel, h, th)) this.gainArmor(t, n, t === h); break;
      case 'Heal': for (const t of this.heroesFor(fx.sel, h, th)) this.heal(t, n); break;
      case 'Draw': for (const t of this.heroesFor(fx.sel, h, th)) this.drawCards(t, n); break;
      case 'Energy': for (const t of this.heroesFor(fx.sel, h, th)) { t.energy += n; say('Buffed', t.name + ' gagne ' + n + ' énergie.', { target: t.id, amount: n, vfx: 'energie' }); } break;
      case 'Force': for (const t of this.heroesFor(fx.sel, h, th)) { t.force += n; say('Buffed', t.name + ' gagne ' + n + ' Force.', { target: t.id, amount: n, vfx: 'force' }); } break;
      case 'TempForce': for (const t of this.heroesFor(fx.sel, h, th)) { t.tempForce += n; say('Buffed', t.name + ' gagne ' + n + ' Force pour ce tour.', { target: t.id, amount: n, vfx: 'force' }); } break;
      case 'Sap': for (const f of this.foesFor(fx.sel, tf)) { f.sap += n; say('Weakened', f.name + ' perd ' + n + ' Force ce tour.', { target: f.id, amount: n, vfx: 'sape' }); } break;
      case 'FoeForce': for (const f of this.foesFor(fx.sel, tf)) f.force += n; say('Buffed', 'Les anges gagnent ' + n + ' Force.', { vfx: 'tapage' }); break;
      case 'Weak': for (const f of this.foesFor(fx.sel, tf)) { f.weak += n; say('Weakened', f.name + ' est Affaibli (' + f.weak + ').', { target: f.id, vfx: 'affaibli' }); } break;
      case 'Thorns': h.thorns += n; break; case 'TempThorns': h.tempThorns += n; break;
      case 'Taunt': h.taunt = true; say('Taunting', h.name + ' attire les coups.', { target: h.id, vfx: 'provocation' }); break;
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
      case 'Revive': if (th && th.hp <= 0) { th.hp = Math.max(1, Math.floor(th.maxHp * fx.n / 100)); th.ended = true; say('Revived', th.name + ' se relève.', { target: th.id, vfx: 'resurrection' }); } else if (th) this.heal(th, Math.max(1, Math.floor(th.maxHp * fx.n / 200))); break;
    }
  }
  randomFoe() { const a = this.aliveF(); return a.length ? a[this.rng.next(a.length)] : null; }
  mostWounded() { return this.aliveH().sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp)[0]; }
  autoPick(h, forDiscard) { return h.hand.find(c => c.def.kind === 'Malediction') || (forDiscard && h.hand.find(c => c.def.sly)) || h.hand.slice().sort((a, b) => (a.def.rarity === 'Depart' ? 0 : 1) - (b.def.rarity === 'Depart' ? 0 : 1))[0]; }
  discardFromHand(h, p, tf) { h.hand.splice(h.hand.indexOf(p), 1); if (p.def.sly && !p.def.unplayable) { this.emit('Buffed', { actor: h.id, target: h.id, card: p.def.id, vfx: 'ruse', text: 'Ruse : ' + p.def.name + ' se joue toute seule.' }); this.resolve(h, p, p.def.aim === 'Enemy' ? (tf && tf.hp > 0 ? tf.id : (this.randomFoe() || {}).id) : h.id, null, 0); } else h.discard.push(p); }
  exhaustCard(h, c) { h.exhausted.push(c); this.exAny++; this.emit('Exhausted', { actor: h.id, target: h.id, card: c.def.id, vfx: 'mue' }); const a = this.power(h, 'ArmorOnExhaust'); if (a) this.gainArmor(h, a, false); const d = this.power(h, 'DrawOnExhaust'); if (d) this.drawCards(h, d); if (!h.exTurn) { h.exTurn = true; const f = this.power(h, 'DrawOnFirstExhaust'); if (f) this.drawCards(h, f); } }
  drawCards(h, n) { if (h.hp <= 0) return; for (let i = 0; i < n; i++) { if (h.hand.length >= B.maxHand) break; if (!h.draw.length) { if (!h.discard.length) break; h.draw = h.discard; h.discard = []; this.shuffle(h.draw); } h.hand.push(h.draw.pop()); } }
  addCard(h, id, n, pile) { if (h.hp <= 0) return; for (let i = 0; i < n; i++) { const c = mk(id); c.token = true; if (pile === 'hand') (h.hand.length < B.maxHand ? h.hand : h.discard).push(c); else h[pile].push(c); } }
  // ----- dégâts -----
  previewHit(h, f, c, amount) { let v = amount + h.force + h.tempForce + f.marks[0]; if (c && c.def.id === 'babiole') v += this.power(h, 'BabioleBonus'); if (f.exposedBy >= 0 && f.exposedBy !== h.id) v *= 2; return Math.max(0, v); }
  hitFoe(h, f, amount, attack, vfx) {
    if (f.hp <= 0) return; let v = amount, credit = '';
    if (attack) { const base = amount + h.force + h.tempForce + (vfx === 'babiole' ? this.power(h, 'BabioleBonus') : 0); v = base + f.marks[0]; if (f.marks[0] > 0) credit = '+' + f.marks[0] + ' Entaille'; if (f.exposedBy >= 0 && f.exposedBy !== h.id) { credit = '×2 grâce à ' + this.heroes[f.exposedBy].name; v *= 2; } f.hitBy.add(h.id); }
    v = Math.max(0, v); const blocked = Math.min(f.armor, v); f.armor -= blocked; const dealt = v - blocked; f.hp = Math.max(0, f.hp - dealt);
    this.emit('Damaged', { actor: h.id, target: f.id, amount: dealt, vfx, credit, text: f.name + ' subit ' + dealt + '.' });
    if (attack && f.hp > 0 && h.burnOnHit > 0) this.addMark(h, f, 1, h.burnOnHit);
    if (f.hp <= 0) this.onFoeDeath(f);
  }
  loseHpFoe(f, n, vfx, text) { if (f.hp <= 0 || n <= 0) return; f.hp = Math.max(0, f.hp - n); this.emit('Damaged', { target: f.id, amount: n, vfx, text }); if (f.hp <= 0) this.onFoeDeath(f); }
  loseHpHero(h, n, why) { if (h.hp <= 0 || n <= 0) return; h.hp = Math.max(0, h.hp - n); this.emit('Damaged', { target: h.id, amount: n, vfx: 'stigmate', text: h.name + ' perd ' + n + ' PV (' + why + ').' }); if (h.hp <= 0) this.down(h); }
  onFoeDeath(f) { f.marks = [0, 0, 0, 0]; this.emit('FoeDied', { target: f.id, vfx: 'mort', text: f.name + ' tombe.' }); }
  down(h) { h.armor = 0; h.ended = true; this.emit('Downed', { target: h.id, vfx: 'chute', text: h.name + ' tombe à terre.' }); }
  gainArmor(h, n, own, vfx = 'armure') { if (!h || h.hp <= 0 || n <= 0) return; h.armor += n; this.emit('ArmorGained', { target: h.id, amount: n, vfx, text: h.name + ' gagne ' + n + ' Armure.' }); if (!own) return; const j = this.power(h, 'OnArmorGainDamage'); if (j) { const r = this.randomFoe(); if (r) this.hitFoe(h, r, j, false, 'maree'); } if (this.power(h, 'ShareArmorHalf') && n >= 2) for (const o of this.aliveH().filter(o => o !== h)) this.gainArmor(o, Math.floor(n / 2), false); }
  heal(h, n) { if (h.hp <= 0 || n <= 0) return; const v = Math.min(n, h.maxHp - h.hp); h.hp += v; this.emit('Healed', { target: h.id, amount: v, vfx: 'soin', text: h.name + ' récupère ' + v + ' PV.' }); }
  addMark(h, f, s, n) { if (f.hp <= 0 || n <= 0) return; f.marks[s] += n; this.emit('MarkApplied', { actor: h ? h.id : -1, target: f.id, amount: n, suit: s, vfx: 'marque', text: f.name + ' : +' + n + ' ' + SUIT_NAME[s] + ' (' + f.marks[s] + ').' }); this.checkArcane(f); }
  consume(h, f) { const t = f.marks.reduce((a, b) => a + b, 0); if (!t) return; f.marks = [0, 0, 0, 0]; this.emit('MarksConsumed', { actor: h.id, target: f.id, amount: t, vfx: 'devore', text: 'Les Présages de ' + f.name + ' sont effacés par ' + h.name + '.' }); }
  arcaneReady(f, except) { return this.teamSuits().every(s => s === except || f.marks[s] >= B.arcaneThreshold[s]); }
  checkArcane(f) {
    const suits = this.teamSuits(); if (suits.length < 2 || f.hp <= 0 || !suits.every(s => f.marks[s] >= B.arcaneThreshold[s])) return;
    const total = suits.reduce((a, s) => a + f.marks[s], 0); for (const s of suits) f.marks[s] = 0; this.ga++;
    const dmg = Math.floor(total * B.arcaneDamagePerMark * suits.length / 2);
    if (f.def.unstoppable) f.weak += B.arcaneWeakTurns; else f.stunned = true;
    this.emit('GrandArcane', { target: f.id, amount: dmg, vfx: 'grand_arcane', text: 'GRAND ARCANE sur ' + f.name + ' : ' + dmg + ' dégâts.' });
    for (const o of this.aliveF().filter(o => o !== f)) this.loseHpFoe(o, Math.floor(dmg / 2), 'grand_arcane_echo', o.name + ' est pris dans l\'éclat : ' + Math.floor(dmg / 2) + '.');
    this.loseHpFoe(f, dmg, 'grand_arcane', f.name + ' subit ' + dmg + '.');
    for (const h of this.aliveH()) { this.heal(h, B.arcaneHeal); this.drawCards(h, 1); }
  }
  checkEnd() { if (this.over) return true; if (!this.aliveF().length) { this.over = true; this.won = true; this.emit('Victory', { text: 'Victoire.' }); } else if (!this.aliveH().length) { this.over = true; this.won = false; this.emit('Defeat', { text: 'Défaite.' }); } return this.over; }
  // ----- anges -----
  monsterTurn() {
    this.emit('MonsterTurn', { text: 'Les anges agissent.' });
    for (const f of this.aliveF()) {
      if (this.over) return; if (f.hp <= 0) continue; f.armor = 0;
      if (f.stunned) { f.stunned = false; this.emit('Stunned', { target: f.id, vfx: 'etourdi', text: f.name + ' est sonné et perd son tour.' }); continue; }
      const m = f.intent;
      switch (m.op) {
        case 'Attack': { let t = this.heroes[f.intentTarget]; const ta = this.aliveH().find(h => h.taunt); if (ta) t = ta; if (!t || t.hp <= 0) { const a = this.aliveH(); t = a[this.rng.next(a.length)]; } for (let i = 0; i < m.hits && t && t.hp > 0 && f.hp > 0; i++) this.hitHero(f, t, this.foeHit(f, m.n)); break; }
        case 'AttackAll': for (let i = 0; i < m.hits; i++) for (const t of this.aliveH()) if (f.hp > 0) this.hitHero(f, t, this.foeHit(f, m.n)); break;
        case 'Armor': f.armor += m.n; this.emit('ArmorGained', { target: f.id, amount: m.n, vfx: 'armure', text: f.name + ' se protège (' + m.n + ').' }); break;
        case 'Purge': for (const o of this.aliveF()) o.marks = [0, 0, 0, 0]; this.emit('Purged', { actor: f.id, target: f.id, vfx: 'purge', text: f.name + ' efface tous les Présages.' }); break;
        case 'HealAllies': for (const o of this.aliveF()) { const v = Math.min(m.n, o.maxHp - o.hp); if (v > 0) { o.hp += v; this.emit('Healed', { target: o.id, amount: v, vfx: 'soin', text: o.name + ' est soigné de ' + v + '.' }); } } break;
        case 'Jam': { const t = this.heroes[f.intentTarget]; if (t && t.hp > 0) this.jam(t, Math.max(1, m.n), f.name); break; }
        case 'JamAll': for (const t of this.aliveH()) this.jam(t, Math.max(1, m.n), f.name); break;
        case 'Strengthen': f.force += m.n; this.emit('Buffed', { target: f.id, amount: m.n, vfx: 'force', text: f.name + ' se renforce (+' + m.n + ').' }); break;
        case 'Shadow': this.shadowMove(); break;
      }
    }
  }
  jam(t, n, by) { this.addCard(t, 'parasite', n, 'discard'); this.emit('Cursed', { target: t.id, amount: n, vfx: 'parasite', text: by + ' glisse un Membre fantôme dans la défausse de ' + t.name + '.' }); }
  hitHero(f, t, amount) { const blocked = Math.min(t.armor, amount); t.armor -= blocked; const dealt = amount - blocked; t.hp = Math.max(0, t.hp - dealt); this.emit('Damaged', { actor: f.id, target: t.id, amount: dealt, blocked, vfx: 'coup_ange', text: f.name + ' frappe ' + t.name + ' : ' + dealt + (blocked ? ' (' + blocked + ' parés)' : '') + '.' }); const th = t.thorns + t.tempThorns; if (th > 0) this.loseHpFoe(f, th, 'verrues', f.name + ' se pique : ' + th + '.'); if (t.hp <= 0) this.down(t); }
  // ----- voix -----
  useVoice(id, op, tid) { const h = this.heroes[id]; if (this.over || !h || !h.possessed || h.voices <= 0 || h.hp <= 0) return false; if (!this.doVoice(op, tid, h)) return false; h.voices--; return true; }
  shadowMove() { const ops = Object.keys(VOICES); for (let i = 0; i < 6; i++) { const op = ops[this.rng.next(ops.length)]; const a = this.aliveH(), t = VOICES[op].foe ? this.randomFoe() : a[this.rng.next(a.length)]; if (t && this.doVoice(op, t.id, null)) return; } }
  doVoice(op, tid, by) {
    const t = this.find(tid); if (!t || t.hp <= 0 || VOICES[op].foe === !!t.hero) return false; const secret = by ? by.name + ' (' + VOICES[op].name + ')' : null; const E = (text, amount) => this.emit('Voice', { target: t.id, amount, vfx: 'voix', text, secret });
    switch (op) {
      case 'Murmure': t.armor += B.murmureArmor; E('Une voix murmure : ' + t.name + ' gagne ' + B.murmureArmor + ' Armure.'); return true;
      case 'FauxPas': t.force += B.fauxPasForce; E('Une voix encourage ' + t.name + ' : +' + B.fauxPasForce + ' Force.'); return true;
      case 'Dissonance': { if (!t.marks.some(m => m > 0)) return false; let b = 0; for (let i = 1; i < 4; i++) if (t.marks[i] * B.arcaneThreshold[b] > t.marks[b] * B.arcaneThreshold[i]) b = i; const cut = Math.ceil(t.marks[b] / 2); t.marks[b] -= cut; E('Une voix se parjure : ' + t.name + ' perd ' + cut + ' ' + SUIT_NAME[b] + '.'); return true; }
      case 'Grippe': t.energyNext -= 1; E('Une voix engourdit ' + t.name + ' : 1 énergie de moins au prochain tour.'); return true;
      case 'Malefice': this.addCard(t, 'stigmate', 1, 'draw'); E('Une voix marque ' + t.name + ' : un Stigmate sur sa pioche.'); return true;
    }
    return false;
  }
}

// ---------- joueurs automatiques (même logique que ArcanaBot.cs) ----------
const Bot = {
  incoming(k, h) { let tot = 0; const anyT = k.aliveH().some(x => x.taunt); for (const f of k.aliveF()) { const m = f.intent; if (f.stunned || !m || (m.op !== 'Attack' && m.op !== 'AttackAll')) continue; if (f.def.hidden && !k.power(h, 'RevealIntents')) { tot += 3; continue; } const d = k.intentDamage(f) * m.hits; if (m.op === 'AttackAll') tot += d; else if (anyT ? h.taunt : f.intentTarget === h.id) tot += d; } return tot; },
  armorValue(k, t, n) { if (!t || t.hp <= 0) return -5; const need = Math.max(0, Bot.incoming(k, t) - t.armor), used = Math.min(n, need), keep = k.power(t, 'KeepArmor') ? .8 : k.power(t, 'KeepArmorHalf') ? .45 : .08; return used * 1.15 + (n - used) * keep; },
  markValue(k, f, s, n, tr) { if (!f || f.hp <= 0) return 0; const nh = k.aliveH().length; let v = s === 0 ? n * 2.2 * Math.min(4, nh) / 2 : s === 1 ? n * (f.hp > 25 ? 1.7 : .8) : s === 2 ? n * 1.4 * nh / 2 : n * (f.marks[3] + n >= f.hp ? 2.5 : .75); const th = B.arcaneThreshold[s]; if (f.marks[s] < th && f.marks[s] + n >= th && k.arcaneReady(f, s) && k.teamSuits().length > 1) v += tr ? -30 : 30; else if (!tr && f.marks[s] < th) v = v * 1.25 + 3 * k.teamSuits().filter(o => o !== s && f.marks[o] > 0).length; return v; },
  score(k, h, c, tid, tr) {
    const d = c.def, tf = d.aim === 'Enemy' ? k.find(tid) : null, th = d.aim === 'Ally' || d.aim === 'Other' ? k.find(tid) : null; let s = 0; const x = d.costX ? h.energy : 0; if (d.costX && !x) return -10; let counted = 0; const nh = k.aliveH().length;
    for (const fx of d.fx) {
      if (fx.ifEx && !h.exTurn) continue; const n = k.value(c, fx), hits = fx.x ? x : fx.hits;
      switch (fx.op) {
        case 'Damage': { const foes = fx.sel === 'AllEnemies' || (d.id === 'babiole' && k.power(h, 'BabioleAoe')) ? k.aliveF() : fx.sel === 'RandomEnemy' ? k.aliveF().slice(0, 1) : tf ? [tf] : []; for (const f of foes) { let amt = n + (fx.scale === 'Counted' ? counted * fx.per : k.scaleOf(h, c, fx, f, counted)); if (fx.scale === 'DoubleIfMarked' && f.marks[fx.suit] > 0) amt *= 2; const per = k.previewHit(h, f, c, amt); s += Math.min(per * hits, f.hp + f.armor); if (per * hits >= f.hp + f.armor) s += 6 + (k.intentDamage(f) ? k.intentDamage(f) * f.intent.hits * .6 : 2); if (h.burnOnHit) s += hits * h.burnOnHit; } if (fx.scale === 'Kept' && c.kept < 2 && d.retain) s -= 6; break; }
        case 'Mark': for (const f of (fx.sel === 'AllEnemies' ? k.aliveF() : fx.sel === 'RandomEnemy' ? k.aliveF().slice(0, 1) : tf ? [tf] : [])) s += Bot.markValue(k, f, fx.suit, (n + k.scaleOf(h, c, fx, f, 0)) * hits, tr); break;
        case 'Armor': { const amt = n + (fx.scale === 'Kept' ? c.kept * fx.per : 0); if (fx.sel === 'Self') s += Bot.armorValue(k, h, amt); else if (fx.sel === 'AllHeroes') s += k.aliveH().reduce((a, t) => a + Bot.armorValue(k, t, amt), 0); else s += tr ? (th && !Bot.incoming(k, th) ? 6 : 1) : Bot.armorValue(k, th || h, amt); if (fx.scale === 'Kept' && c.kept < 1 && Bot.incoming(k, h) <= h.armor) s -= 3; break; }
        case 'Heal': { const t = th || h; s += t.hp > 0 ? Math.min(n, t.maxHp - t.hp) * 1.4 : -5; break; }
        case 'Draw': s += (fx.scale === 'Counted' ? counted : n) * 2.4 * (fx.sel === 'AllHeroes' ? nh : 1) - (fx.sel === 'Target' && th && (th.ended || th.hp <= 0) ? 6 : 0); break;
        case 'Energy': if (fx.sel === 'Self') s += n * 3.2 + (h.hand.length <= 1 ? -6 : 0); else if (fx.sel === 'AllHeroes') s += k.aliveH().filter(t => !t.ended && t.hand.length).length * n * 2.6; else s += th && th.hp > 0 && !th.ended && th.hand.length > 1 ? n * 3.6 : tr ? 5 : -5; break;
        case 'Force': { const t = fx.sel === 'Self' ? h : th; s += t && t.hp > 0 ? n * (k.round <= 3 ? 5.5 : 3) * (t.cls.id === 'rat' ? 1.5 : 1) : -5; break; }
        case 'TempForce': s += th && th.hp > 0 && !th.ended ? n * (1.2 + th.hand.filter(q => q.def.kind === 'Attaque').length * .9) : tr ? 4 : -5; break;
        case 'Sap': for (const f of (fx.sel === 'AllEnemies' ? k.aliveF() : tf ? [tf] : [])) if (k.intentDamage(f) && !f.stunned) s += Math.min(n, k.intentDamage(f)) * f.intent.hits * (f.intent.op === 'AttackAll' ? nh : 1) * .9; break;
        case 'Weak': if (tf && k.intentDamage(tf) && !tf.weak) s += k.intentDamage(tf) * tf.intent.hits * .3 + 1; break;
        case 'Thorns': s += n * (k.round <= 3 ? 4 : 2); break; case 'TempThorns': s += Bot.incoming(k, h) > 0 ? fx.n * 1.5 : 0; break;
        case 'Taunt': s += k.aliveH().filter(o => o !== h).reduce((a, o) => a + Math.max(0, Bot.incoming(k, o) - o.armor - Math.max(0, o.hp - 12)) * .5, 0) + 1; break;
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
        case 'Revive': s += th && th.hp <= 0 ? 40 : th ? Math.min(Math.floor(th.maxHp * fx.n / 200), th.maxHp - th.hp) * 1.2 : 0; break;
        case 'ConsumeMarks': s += (tf ? tf.marks.reduce((a, b) => a + b, 0) : 0) * (tr ? 1.5 : -2.5) + (tr ? 6 : 0); break;
        case 'ClearMarksAll': s += k.aliveF().reduce((a, f) => a + f.marks.reduce((p, q) => p + q, 0), 0) * (tr ? 1.5 : -2.5) + (tr ? 6 : 0); break;
        case 'CashGage': s += tf ? (tr ? tf.marks[3] + 4 : Bot.armorValue(k, h, tf.marks[3]) - tf.marks[3] * .8) : 0; break;
        case 'BurnExplode': s += tf ? Math.min(tf.hp, tf.marks[1] * 2) - (tr ? -6 : tf.marks[1] * 1.7) : 0; break;
        case 'FoeForce': s += tr ? 8 : -k.aliveF().length * 6; break;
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
    h.hand.forEach((c, i) => { if (c.def.unplayable || k.costOf(h, c) > h.energy) return; const ts = c.def.aim === 'Enemy' ? k.aliveF() : c.def.aim === 'Ally' ? k.heroes : c.def.aim === 'Other' ? k.heroes.filter(o => o !== h) : [{ id: -1 }]; for (const t of ts) { if (!k.canPlay(h.id, i, t.id)) continue; let s = Bot.score(k, h, c, t.id, tr) - 1.2 * k.costOf(h, c) + k.rng.next(100) / 400; if (!tr && focus && t.id === focus.id && focus.hp > 0) s += 2.5; if (s > best) { best = s; bi = i; bt = t.id; } } });
    return bi < 0 ? null : [bi, bt];
  },
  voice(k, h) {
    if (h.voices <= 0 || k.rng.next(100) >= 55) return; const suits = k.teamSuits(), near = k.aliveF().sort((a, b) => suits.filter(s => b.marks[s] >= B.arcaneThreshold[s]).length - suits.filter(s => a.marks[s] >= B.arcaneThreshold[s]).length)[0];
    if (near && suits.filter(s => near.marks[s] >= B.arcaneThreshold[s]).length >= Math.max(1, suits.length - 2) && k.useVoice(h.id, 'Dissonance', near.id)) return;
    const al = k.aliveH().filter(o => o !== h), r = k.rng.next(4); if (r === 0 && al.length) k.useVoice(h.id, 'Grippe', al[k.rng.next(al.length)].id); else if (r === 1 && al.length) k.useVoice(h.id, 'Malefice', al[k.rng.next(al.length)].id); else { const st = k.aliveF().sort((a, b) => b.hp - a.hp)[0]; if (st) k.useVoice(h.id, r === 2 ? 'FauxPas' : 'Murmure', st.id); }
  },
  pickReward(offers, deck, tr, rng) { let best = null, bs = 0; for (const d of offers) { let s = d.rarity === 'Legendaire' ? 9 : d.rarity === 'Rare' ? 7 : 5; if (d.louche) s = tr ? 12 : -10; if (d.accord) s += 1; s += Math.min(3, deck.filter(c => c.def.arch === d.arch && c.def.rarity !== 'Depart').length) * 1.2; if (d.kind === 'Pouvoir' && deck.some(c => c.def.id === d.id)) s -= 5; s += rng.next(100) / 40; if (s > bs) { bs = s; best = d; } } return best; }
};
function rollOffers(cls, rng) {
  const loot = DATA.classes[cls].loot.map(id => DATA.cards[id]), clean = loot.filter(d => !d.louche), louche = loot.filter(d => d.louche), out = []; let g = 0;
  while (out.length < B.rewardOffers && g++ < 100) { const r = rng.next(100), rar = r < 60 ? 'Commune' : r < 93 ? 'Rare' : 'Legendaire', pool = clean.filter(d => d.rarity === rar && !out.includes(d)); if (pool.length) out.push(pool[rng.next(pool.length)]); }
  if (louche.length && rng.next(100) < B.loucheOfferPercent) out[rng.next(out.length)] = louche[rng.next(louche.length)]; else if (DATA.neutral.length && rng.next(100) < B.accordOfferPercent) out[rng.next(out.length)] = DATA.cards[DATA.neutral[rng.next(DATA.neutral.length)]];
  return out;
}
