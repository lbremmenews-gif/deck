// Port JavaScript du moteur C# Deck.Rules.Arcana (mêmes règles, mêmes données exportées par « Sim arcanes json »).
const B = DATA.balance, SUITS = ['Epee', 'Baton', 'Coupe', 'Denier'];
const SUIT_STATUS = ['Entaille', 'Brûlure', 'Aveu', 'Dette'], SUIT_NAME = ['Épée', 'Bâton', 'Coupe', 'Denier'];
const ORDER = ['crapaud', 'hibou', 'serpent', 'rat'];
function mkRng(seed) { let a = seed >>> 0; const f = () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; return n => n <= 1 ? 0 : Math.floor(f() * n); }

class Combat {
  constructor(seed, traitor) { this.rng = mkRng(seed); this.heroes = []; this.foes = []; this.log = []; this.round = 0; this.phase = 'none'; this.traitor = traitor; this.charges = B.TraitorCharges; this.shadowUsed = false; this.shopOpen = false; this.last = null; this.ga = 0; this.nid = 1; this.copying = false; }
  get over() { return this.phase === 'victory' || this.phase === 'defeat'; }
  aliveH() { return this.heroes.filter(h => h.hp > 0); }
  aliveF() { return this.foes.filter(f => f.hp > 0); }
  find(id) { return this.heroes.find(h => h.id === id) || this.foes.find(f => f.id === id) || null; }
  heroOf(pid) { return this.heroes.find(h => h.pid === pid); }
  addHero(l) {
    const cls = DATA.classes[l.cls];
    const h = { id: this.nid++, pid: l.pid, cls, name: cls.Name, hp: l.hp, maxHp: l.maxHp, armor: 0, hero: true, taunt: false, rage: 0, empower: 0, ward: false, ended: false, lastHeal: -1, acts: 0, fauxPas: false, belowHalf: false, lowTrig: false, offer: [], dmg: 0, healed: 0, early: 0 };
    h.slots = l.slots.map((s, i) => ({ i, card: DATA.cards[s.card], cd: DATA.cards[s.card].StartCooldown, cursed: false, grafts: s.grafts.map(g => DATA.grafts[g]) }));
    this.heroes.push(h); return h;
  }
  loadouts() { return this.heroes.map(h => ({ pid: h.pid, cls: h.cls.Id, hp: Math.max(1, h.hp), maxHp: h.maxHp, slots: h.slots.map(s => ({ card: s.card.Id, grafts: s.grafts.map(g => g.Id) })) })); }
  snap() {
    return {
      round: this.round, shop: this.shopOpen,
      h: this.heroes.map(h => ({ id: h.id, hp: h.hp, armor: h.armor, taunt: h.taunt, rage: h.rage, empower: h.empower, ward: h.ward, cds: h.slots.map(s => s.cd), cursed: h.slots.map(s => s.cursed), grafts: h.slots.map(s => s.grafts.map(g => g.Id)) })),
      f: this.foes.map(f => ({ id: f.id, hp: f.hp, armor: f.armor, suits: f.suits.slice(), stunned: f.stunned, weak: f.weak, str: f.str, intent: f.hp > 0 && f.intent ? this.intentInfo(f) : null }))
    };
  }
  emit(k, actor, target, amount, vfx, text, vis = 'public') { this.log.push({ k, actor, target, amount, vfx, text, vis, snap: this.snap() }); }
  psum(h, kind) { let s = 0; for (const sl of h.slots) { if (!sl.cursed && sl.card.Passive === kind) s += sl.card.PassiveValue; for (const g of sl.grafts) if (g.Passive === kind) s += g.PassiveValue; } return s; }
  effCd(s) { return Math.max(1, s.card.Cooldown + s.grafts.reduce((a, g) => a + g.CooldownDelta, 0) + (s.cursed ? 1 : 0)); }
  flag(s, f) { return s.grafts.some(g => g.Flags === f); }
  types(f) { return f.suits.filter(x => x > 0).length; }
  total(f) { return f.suits.reduce((a, b) => a + b, 0); }
  foeDmg(f, amount) { return Math.floor(Math.floor((amount + f.str) * B.StrengthPercent / 100) * (100 - f.weak) / 100); }
  isAtk(m) { return m.Op === 'Attack' || m.Op === 'AttackAll'; }
  intentInfo(f) {
    const m = f.intent; const hidden = f.def.HiddenIntent && !this.aliveH().some(h => this.psum(h, 'RevealIntents') > 0);
    if (hidden) return { icon: '?', text: '???', dmg: 0 };
    const t = this.find(f.redirect) || (this.aliveH().find(h => h.taunt)) || this.find(f.itarget);
    switch (m.Op) {
      case 'Attack': return { icon: 'atk', text: this.foeDmg(f, m.Amount) + (m.Hits > 1 ? '×' + m.Hits : ''), to: t ? t.id : -1, dmg: 1 };
      case 'AttackAll': return { icon: 'all', text: this.foeDmg(f, m.Amount) + ' à tous', dmg: 1 };
      case 'Armor': return { icon: 'arm', text: 'Armure ' + m.Amount };
      case 'Purge': return { icon: 'purge', text: 'Efface les Présages' };
      case 'HealAllies': return { icon: 'heal', text: 'Soin ' + m.Amount };
      case 'Jam': case 'JamAll': return { icon: 'jam', text: 'Grippe vos cartes' };
      case 'Dissonance': return { icon: 'purge', text: 'Brouille un Présage' };
      case 'Strengthen': return { icon: 'str', text: 'Force +' + m.Amount };
      default: return { icon: '?', text: '???' };
    }
  }
  start(foeIds) {
    for (const id of foeIds) { const def = DATA.foes[id]; const hp = Math.floor(def.Hp * B.StrengthPercent / 100); this.foes.push({ id: this.nid++, def, name: def.Name, hp, maxHp: hp, armor: 0, suits: [0, 0, 0, 0], pi: 0, intent: null, itarget: -1, redirect: -1, stunned: false, weak: 0, str: 0, enraged: false, aveu: new Set() }); }
    this.phase = 'hero';
    this.emit('CombatStarted', -1, -1, 0, null, 'Le combat commence.');
    for (const h of this.heroes) { const a = this.psum(h, 'StartArmor'); if (a > 0) this.gainArmor(h, h, a); }
    this.beginRound(true);
  }
  beginRound(first) {
    this.round++; this.shadowUsed = false; this.last = null;
    for (const h of this.heroes) { h.ended = h.hp <= 0; h.acts = 0; h.lowTrig = false; h.taunt = false; if (!first) { h.armor = 0; for (const s of h.slots) s.cd = Math.max(0, s.cd - 1); } h.offer = []; }
    for (const f of this.aliveF()) { f.stunned = false; f.weak = 0; f.redirect = -1; f.aveu.clear(); this.chooseIntent(f); }
    this.shopOpen = this.round % B.ShopEveryRounds === 0;
    this.emit('RoundStarted', -1, -1, this.round, null, 'Tour ' + this.round + '.');
    if (this.shopOpen) this.openShop();
  }
  chooseIntent(f) {
    if (!f.enraged && f.def.EnrageBelowPercent > 0 && f.hp * 100 < f.maxHp * f.def.EnrageBelowPercent) { f.enraged = true; f.pi = 0; }
    const pat = f.enraged && f.def.EnragePattern.length ? f.def.EnragePattern : f.def.Pattern;
    f.intent = pat[f.pi % pat.length]; f.pi++;
    const al = this.aliveH(); f.itarget = f.intent.Op === 'Attack' && al.length ? al[this.rng(al.length)].id : -1;
  }
  canActivate(pid, si, tid) {
    if (this.phase !== 'hero') return 'Ce n\'est pas le tour des héros.';
    const h = this.heroOf(pid); if (!h || h.hp <= 0) return 'Héros hors de combat.'; if (h.ended) return 'Tour déjà terminé.';
    const s = h.slots[si]; if (!s) return 'Carte inconnue.'; if (s.cd > 0) return 'Carte en recharge (' + s.cd + ').';
    const t = this.find(tid);
    if (s.card.Target === 'Enemy' && !(t && !t.hero && t.hp > 0)) return 'Choisis un monstre.';
    if (s.card.Target === 'Ally' && !(t && t.hero && t.hp > 0)) return 'Choisis un allié.';
    return null;
  }
  activate(pid, si, tid = -1) {
    const err = this.canActivate(pid, si, tid); if (err) return err;
    const h = this.heroOf(pid), s = h.slots[si];
    if (s.card.Target === 'Self') tid = h.id;
    if (this.flag(s, 'RandomTarget') && s.card.Target === 'Enemy') { const fs = this.aliveF(); tid = fs[this.rng(fs.length)].id; }
    const anon = h.acts === 0 && this.psum(h, 'AnonymousFirst') > 0; h.acts++;
    this.emit('PowerActivated', anon ? -1 : h.id, tid, si, s.card.Id, (anon ? 'Quelqu\'un' : h.name) + ' active ' + s.card.Name + '.');
    this.log[this.log.length - 1].realActor = h.id;
    s.cd = this.effCd(s);
    this.run(h, s, s.card.Effects.concat(...s.grafts.map(g => g.Extra)), tid);
    const a = this.psum(h, 'ArmorOnActivate'); if (a > 0) this.gainArmor(h, h, a);
    if (!this.copying) this.last = { hero: h, slot: s, tid };
    this.checkEnd(); return null;
  }
  foeTargets(sel, t) { if (sel === 'AllEnemies') return this.aliveF(); if (sel === 'OtherEnemies') return this.aliveF().filter(f => f !== t); if (sel === 'Target') return t && !t.hero && t.hp > 0 ? [t] : []; return []; }
  heroTargets(h, s, sel, t, supportive) {
    let list = sel === 'Self' ? [h] : sel === 'AllHeroes' ? this.aliveH() : sel === 'MostWoundedHero' ? this.aliveH().sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp).slice(0, 1) : sel === 'Target' ? [t && t.hero && t.hp > 0 ? t : h] : [];
    if (supportive && sel === 'Target' && list.length === 1 && (h.fauxPas || this.flag(s, 'RandomHealTarget'))) {
      const was = h.fauxPas; h.fauxPas = false; const others = this.aliveH().filter(o => o !== list[0]);
      if (others.length) { const stray = others[this.rng(others.length)]; if (was) this.emit('ShadowStruck', -1, stray.id, 0, 'fauxpas', 'Une voix fait trébucher le pouvoir de ' + h.name + ' : il atteint ' + stray.name + '.'); list = [stray]; }
    }
    return list;
  }
  run(h, s, effects, tid) {
    let rageUsed = 0, empUsed = false;
    for (const fx of effects) {
      if (this.over) return;
      const t = this.find(tid);
      if (t && !t.hero && t.hp <= 0 && fx.Sel === 'Target') continue;
      switch (fx.Op) {
        case 'Damage': {
          let bonus = s.grafts.reduce((a, g) => a + g.DamageBonus, 0);
          if (t && !t.hero && fx.Sel === 'Target') { if (t.intent && this.isAtk(t.intent) && !t.stunned) bonus += this.psum(h, 'BonusVsAttackIntent'); bonus += this.psum(h, 'BonusPerSuitTypeOnTarget') * this.types(t); }
          if (h.rage > 0) { bonus += h.rage * 3; rageUsed = h.rage; }
          if (h.empower > 0) { bonus += h.empower; empUsed = true; }
          const per = fx.Amount + bonus;
          for (const f of this.foeTargets(fx.Sel, t)) for (let i = 0; i < fx.Hits && f.hp > 0; i++) this.hit(h, f, per);
          break;
        }
        case 'RandomDamage': for (const f of this.foeTargets(fx.Sel, t)) for (let i = 0; i < fx.Hits && f.hp > 0; i++) this.hit(h, f, 1 + this.rng(fx.Amount)); break;
        case 'ApplySuit': {
          const ts = this.foeTargets(fx.Sel, t), si = SUITS.indexOf(fx.Suit);
          if (this.flag(s, 'SplitSuits') && ts.length === 1) { const al = this.aliveF(); for (let i = 0; i < fx.Amount; i++) this.applySuit(h, al[this.rng(al.length)], si, 1); break; }
          for (const f of ts) { let am = fx.Amount + (fx.Suit === h.cls.Suit ? this.psum(h, 'SuitBonus') : 0); if (fx.Sel === 'AllEnemies' && this.aliveF().length >= 3) am += this.psum(h, 'SmokeBonus'); this.applySuit(h, f, si, am); }
          break;
        }
        case 'Armor': for (const a of this.heroTargets(h, s, fx.Sel, t, true)) this.gainArmor(h, a, fx.Amount); break;
        case 'Heal': for (const a of this.heroTargets(h, s, fx.Sel, t, true)) {
          let am = fx.Amount + s.grafts.reduce((x, g) => x + g.HealBonus, 0);
          if (fx.Sel === 'Target' && h.lastHeal !== a.id) am += this.psum(h, 'HealRotationBonus');
          if (fx.Sel === 'Target') h.lastHeal = a.id;
          this.heal(h, a, am); const e = this.psum(h, 'EmpowerAllyOnHeal'); if (e > 0 && a !== h) a.empower += e;
        } break;
        case 'Taunt': h.taunt = true; this.emit('Taunting', h.id, h.id, 0, 'taunt', h.name + ' provoque les monstres.'); break;
        case 'Stun': for (const f of this.foeTargets(fx.Sel, t)) {
          if (f.def.Unstoppable) { f.weak = Math.max(f.weak, 50); this.emit('Weakened', h.id, f.id, 50, 'stun', f.name + ' est inébranlable : son action est réduite de moitié.'); continue; }
          f.stunned = true; this.emit('Stunned', h.id, f.id, 0, 'stun', f.name + ' est hypnotisé : son action est annulée.');
        } break;
        case 'Weaken': for (const f of this.foeTargets(fx.Sel, t)) { f.weak = Math.max(f.weak, fx.Amount); this.emit('Weakened', h.id, f.id, fx.Amount, 'weak', f.name + ' est affaibli (-' + fx.Amount + ' %).'); } break;
        case 'Empower': for (const a of this.heroTargets(h, s, fx.Sel, t, false)) { a.empower += fx.Amount; this.emit('ArmorGained', h.id, a.id, fx.Amount, 'empower', a.name + ' : prochain coup +' + fx.Amount + '.'); } break;
        case 'SwapIntent': if (t && !t.hero) this.swapIntent(h, t); break;
        case 'CopyLastAllyPower': this.copyLast(h); break;
        case 'ResolveNow': if (t && !t.hero) this.resolveFoe(t, true); break;
        case 'ReduceCooldowns': for (const a of this.heroTargets(h, s, fx.Sel, t, false)) { for (const c of a.slots) c.cd = Math.max(0, c.cd - fx.Amount); this.emit('CooldownChanged', h.id, a.id, -fx.Amount, 'haste', a.name + ' : recharges -' + fx.Amount + '.'); } break;
        case 'ReduceAllyLongestCooldown': for (const a of this.heroTargets(h, s, fx.Sel, t, false)) { const l = a.slots.slice().sort((x, y) => y.cd - x.cd)[0]; l.cd = Math.max(0, l.cd - fx.Amount); this.emit('CooldownChanged', h.id, a.id, -fx.Amount, 'haste', a.name + ' : ' + l.card.Name + ' recharge -' + fx.Amount + '.'); } break;
        case 'Cleanse': for (const a of this.heroTargets(h, s, fx.Sel, t, false)) for (const c of a.slots.filter(c => c.cursed)) { c.cursed = false; this.emit('Cleansed', h.id, a.id, 0, 'cleanse', c.card.Name + ' de ' + a.name + ' est purifiée.'); } break;
        case 'DeathWard': for (const a of this.heroTargets(h, s, fx.Sel, t, false)) { a.ward = true; } this.emit('DeathWarded', h.id, -1, 0, 'ward', 'Personne ne peut mourir ce tour.'); break;
        case 'CollectDebt': for (const f of this.foeTargets(fx.Sel, t)) { const d = f.suits[3]; if (!d) continue; f.suits[3] = 0; this.emit('DebtCollected', h.id, f.id, d, 'debt', h.name + ' encaisse ' + d + ' Dette sur ' + f.name + '.'); this.dmgFoe(h, f, d * fx.Per, 'debt'); if (this.psum(h, 'ArmorOnDebtCollected') > 0) this.gainArmor(h, h, d); } break;
        case 'BonusPerSuitType': if (t && !t.hero && this.types(t) > 0) this.dmgFoe(h, t, this.types(t) * fx.Per, 'crush'); break;
        case 'StealArmor': if (t && !t.hero && t.armor > 0) { const st = t.armor; t.armor = 0; this.gainArmor(h, h, st); } break;
      }
    }
    if (rageUsed) h.rage = 0; if (empUsed) h.empower = 0;
    const p = this.find(tid);
    if (p && !p.hero && p.hp > 0) {
      if (this.flag(s, 'CollectDebtNow') && p.suits[3] > 0) { const d = p.suits[3]; p.suits[3] = 0; h.early += d; this.emit('DebtCollected', h.id, p.id, d, 'debt', h.name + ' encaisse ' + d + ' Dette tout de suite.'); this.dmgFoe(h, p, d * 2, 'debt'); }
      if (this.flag(s, 'BurnNow') && p.suits[1] > 0) { const b = p.suits[1]; p.suits[1] = 0; h.early += b; this.emit('SuitsConsumed', h.id, p.id, b, 'burn', 'Combustion : les Brûlures de ' + p.name + ' explosent.'); this.dmgFoe(h, p, b * 2, 'burn'); }
      if (p.hp > 0 && this.flag(s, 'PurifyOthers')) { const rem = p.suits[0] + p.suits[1] + p.suits[3]; if (rem > 0) { h.early += rem; p.suits[0] = p.suits[1] = p.suits[3] = 0; this.emit('SuitsConsumed', h.id, p.id, rem, 'purify', p.name + ' est purifié de ses autres Présages.'); } }
      if (p.hp > 0 && this.flag(s, 'ConsumeSuitsAfter') && this.total(p) > 0) { const tot = this.total(p); h.early += tot; p.suits = [0, 0, 0, 0]; this.emit('SuitsConsumed', h.id, p.id, tot, 'devour', h.name + ' dévore les Présages de ' + p.name + '.'); this.dmgFoe(h, p, tot, 'devour'); }
    }
  }
  swapIntent(h, f) {
    const o = this.aliveF().filter(x => x !== f).sort((a, b) => (this.isAtk(a.intent) ? a.intent.Amount * a.intent.Hits : 0) - (this.isAtk(b.intent) ? b.intent.Amount * b.intent.Hits : 0))[0];
    if (!o) { f.weak = Math.max(f.weak, 50); this.emit('IntentSwapped', h.id, f.id, 50, 'swap', f.name + ' se trompe de geste : son action est réduite de moitié.'); return; }
    [f.intent, o.intent] = [o.intent, f.intent]; [f.itarget, o.itarget] = [o.itarget, f.itarget];
    this.emit('IntentSwapped', h.id, f.id, o.id, 'swap', 'Bonneteau ! ' + f.name + ' et ' + o.name + ' échangent leurs intentions.');
  }
  copyLast(h) {
    const l = this.last;
    if (!l || l.hero === h || l.slot.card.Effects.some(e => e.Op === 'CopyLastAllyPower')) { this.emit('Error', h.id, -1, 0, null, 'Rien à copier : la Fausse Pièce tombe à plat.'); return; }
    let t = l.tid; const ft = this.find(t);
    if (!ft || ft.hp <= 0) t = l.slot.card.Target === 'Enemy' ? (this.aliveF()[0] || {}).id : h.id;
    if (l.slot.card.Target === 'Self') t = h.id;
    this.emit('PowerActivated', h.id, t, -1, l.slot.card.Id, h.name + ' copie ' + l.slot.card.Name + ' !');
    this.copying = true; this.run(h, { card: l.slot.card, grafts: l.slot.grafts, cursed: false }, l.slot.card.Effects.slice(), t); this.copying = false;
  }
  hit(h, f, amount) {
    this.dmgFoe(h, f, amount + f.suits[0], 'hit');
    if (f.suits[2] > 0 && !f.aveu.has(h.id) && h.hp < h.maxHp) { f.aveu.add(h.id); this.heal(null, h, f.suits[2]); }
  }
  dmgFoe(h, f, amount, vfx) {
    if (f.hp <= 0 || amount <= 0) return;
    const abs = Math.min(f.armor, amount); f.armor -= abs; const d = Math.min(f.hp, amount - abs); f.hp -= d; if (h) h.dmg += d;
    this.emit('Damaged', h ? h.id : -1, f.id, amount - abs, vfx, f.name + ' subit ' + (amount - abs) + (abs ? ' (' + abs + ' bloqués)' : '') + '.');
    if (f.hp <= 0) this.foeDies(f);
  }
  foeDies(f) {
    this.emit('FoeDied', -1, f.id, 0, 'death', f.name + ' se défait en plumes et en encre.');
    const d = f.suits[3];
    if (d > 0 && this.aliveH().some(h => this.psum(h, 'DebtSpreadOnDeath') > 0)) { const n = this.aliveF().sort((a, b) => b.hp - a.hp)[0]; if (n) { n.suits[3] += d; this.emit('SuitApplied', -1, n.id, d, 'suit_denier', 'La Dette passe à ' + n.name + ' (' + d + ').'); } }
    f.suits = [0, 0, 0, 0]; if (!this.aliveF().length) this.checkEnd();
  }
  applySuit(h, f, si, amount) {
    if (f.hp <= 0 || amount <= 0) return; f.suits[si] += amount;
    this.emit('SuitApplied', h ? h.id : -1, f.id, amount, 'suit_' + ['epee', 'baton', 'coupe', 'denier'][si], f.name + ' : +' + amount + ' ' + SUIT_STATUS[si] + '.');
  }
  gainArmor(src, h, amount) { if (h.hp <= 0 || amount <= 0) return; h.armor += amount; this.emit('ArmorGained', src ? src.id : -1, h.id, amount, 'armor', h.name + ' : +' + amount + ' armure.'); }
  heal(src, h, amount) { if (h.hp <= 0 || amount <= 0) return; const v = Math.min(amount, h.maxHp - h.hp); if (v <= 0) return; h.hp += v; if (src) src.healed += v; this.emit('Healed', src ? src.id : -1, h.id, v, 'heal', h.name + ' récupère ' + v + ' PV.'); }
  dmgHero(src, h, amount, vfx) {
    if (h.hp <= 0 || amount <= 0) return;
    const abs = Math.min(h.armor, amount); h.armor -= abs; let rest = amount - abs;
    if (abs > 0) { const cap = this.psum(h, 'RageOnArmorLoss'); if (cap > 0 && h.rage < cap) h.rage++; }
    let saved = false; if (rest >= h.hp && h.ward) { rest = h.hp - 1; h.ward = false; saved = true; }
    h.hp -= Math.min(h.hp, rest);
    this.emit('Damaged', src ? src.id : -1, h.id, rest, vfx, h.name + ' subit ' + rest + (abs ? ' (' + abs + ' bloqués)' : '') + '.');
    if (saved) this.emit('DeathWarded', -1, h.id, 0, 'ward_save', 'Le Pape sauve ' + h.name + ' in extremis !');
    if (h.hp * 2 < h.maxHp && !h.belowHalf) { h.belowHalf = true; for (const s of h.slots.filter(s => !s.cursed && s.card.Passive === 'ReadyBelowHalf')) { s.cd = 0; this.emit('CooldownChanged', h.id, h.id, 0, 'second_wind', h.name + ' : Second souffle ! ' + s.card.Name + ' est prête.'); } }
    if (h.hp > 0 && h.hp * 4 < h.maxHp) for (const pr of this.aliveH().filter(p => !p.lowTrig)) for (const s of pr.slots.filter(s => !s.cursed && s.card.Passive === 'ReduceOnAllyLow' && s.cd > 0)) { pr.lowTrig = true; s.cd--; }
    if (h.hp <= 0) { this.emit('Downed', -1, h.id, 0, 'downed', h.name + ' est à terre.'); h.ended = true; }
  }
  endTurn(pid) { const h = this.heroOf(pid); if (this.phase !== 'hero' || !h) return; h.ended = true; if (this.heroes.every(x => x.ended || x.hp <= 0)) this.endHeroTurn(); }
  endHeroTurn() { this.shopOpen = false; for (const h of this.heroes) h.offer = []; this.emit('Resolution', -1, -1, 0, null, 'Les Présages se révèlent.'); for (const f of this.aliveF()) { if (this.over) break; this.resolveFoe(f, false); } if (this.checkEnd()) return; this.monsterTurn(); if (this.checkEnd()) return; for (const h of this.heroes) h.ward = false; this.beginRound(false); }
  checkEnd() {
    if (this.over) return true; if (this.phase === 'none') return false;
    if (!this.aliveF().length) { this.phase = 'victory'; this.emit('Victory', -1, -1, this.round, 'victory', 'Victoire en ' + this.round + ' tours.'); return true; }
    if (!this.aliveH().length) { this.phase = 'defeat'; this.emit('Defeat', -1, -1, this.round, 'defeat', 'Les héros sont tombés.'); return true; }
    return false;
  }
  resolveFoe(f, early) {
    if (f.hp <= 0) return; const [e, b, c, d] = f.suits.map(x => x > 0); const types = this.types(f); if (!types) return;
    const team = [...new Set(this.heroes.map(h => SUITS.indexOf(h.cls.Suit)))];
    if (this.heroes.length >= 2 && team.every(s => f.suits[s] >= B.ArcaneThreshold) && types >= Math.max(2, Math.min(4, team.length))) {
      const tot = this.total(f), dmg = tot * B.GrandArcanePerStack; this.ga++;
      this.emit('GrandArcane', -1, f.id, dmg, 'grand_arcane', 'GRAND ARCANE ! Les Présages s\'alignent sur ' + f.name + ' : ' + dmg + ' dégâts.');
      f.suits = [0, 0, 0, 0]; if (f.def.Unstoppable) f.weak = Math.max(f.weak, 50); else f.stunned = true;
      for (const o of this.aliveF().filter(o => o !== f)) this.dmgFoe(null, o, Math.floor(dmg / 2), 'grand_arcane_splash');
      this.dmgFoe(null, f, dmg, 'grand_arcane'); for (const h of this.aliveH()) this.heal(null, h, 3); return;
    }
    if (types === 3) { const tot = this.total(f); this.emit('Reaction', -1, f.id, tot, 'tierce', 'Tierce sur ' + f.name + ' : ' + tot + ' dégâts.'); this.dmgFoe(null, f, tot, 'tierce'); if (f.hp <= 0) return; }
    if (b) {
      let tick = f.suits[1] + this.aliveH().reduce((a, h) => a + this.psum(h, 'BurnTickBonus'), 0);
      if (e) { const forge = f.suits[0] * B.ForgeMult; tick += forge; this.emit('Reaction', -1, f.id, forge, 'forge', 'Forge : les Entailles attisent la Brûlure (+' + forge + ').'); }
      this.dmgFoe(null, f, tick, 'burn'); if (f.hp <= 0) return;
      if (d) { for (const o of this.aliveF().filter(o => o !== f)) this.applySuit(null, o, 1, B.ContagionMult); if (this.aliveF().length > 1) this.emit('Reaction', -1, f.id, 1, 'contagion', 'Contagion : la Brûlure se propage.'); }
      if (c) { this.emit('Reaction', -1, f.id, B.EncensHeal, 'encens', 'Encens : tous les héros récupèrent ' + B.EncensHeal + ' PV.'); for (const h of this.aliveH()) this.heal(null, h, B.EncensHeal); }
    }
    if (e && c) { this.emit('Reaction', -1, f.id, B.SacrementArmor, 'sacrement', 'Sacrement : +' + B.SacrementArmor + ' armure pour tous.'); for (const h of this.aliveH()) this.gainArmor(null, h, B.SacrementArmor); }
    if (e && d) { f.suits[3] += 1; this.emit('Reaction', -1, f.id, 1, 'rancon', 'Rançon : la Dette de ' + f.name + ' grossit (+1).'); }
    if (c && d && f.suits[2] + f.suits[3] >= B.SimonieAt) { f.weak = Math.max(f.weak, 25); this.emit('Reaction', -1, f.id, 25, 'simonie', 'Simonie : ' + f.name + ' frappe 25 % moins fort.'); }
    if (!early && f.suits[1] > 0) f.suits[1]--;
  }
  monsterTurn() {
    this.emit('MonsterTurn', -1, -1, this.round, null, 'Les monstres agissent.');
    for (const f of this.aliveF()) {
      if (this.over) return; if (f.stunned) continue; const m = f.intent;
      switch (m.Op) {
        case 'Attack': { let t = this.find(f.redirect); if (!t || t.hp <= 0) t = this.aliveH().find(h => h.taunt); if (!t) t = this.find(f.itarget); if (!t || t.hp <= 0) { const al = this.aliveH(); t = al[this.rng(al.length)]; } if (!t) break; for (let i = 0; i < m.Hits && t.hp > 0; i++) this.dmgHero(f, t, this.foeDmg(f, m.Amount), 'foe_hit'); break; }
        case 'AttackAll': for (const h of this.aliveH()) this.dmgHero(f, h, this.foeDmg(f, m.Amount), 'foe_hit'); break;
        case 'Armor': f.armor += m.Amount; this.emit('ArmorGained', f.id, f.id, m.Amount, 'armor', f.name + ' se protège (+' + m.Amount + ').'); break;
        case 'Strengthen': f.str += m.Amount; this.emit('ArmorGained', f.id, f.id, m.Amount, 'foe_strength', f.name + ' se renforce (+' + m.Amount + ' dégâts).'); break;
        case 'HealAllies': for (const o of this.aliveF()) o.hp += Math.min(m.Amount, o.maxHp - o.hp); this.emit('Healed', f.id, f.id, m.Amount, 'foe_heal', f.name + ' recoud ses alliés (+' + m.Amount + ').'); break;
        case 'Purge': for (const o of this.aliveF()) o.suits = [0, 0, 0, 0]; this.emit('Purged', f.id, f.id, 0, 'purge', f.name + ' efface tous les Présages.'); break;
        case 'Jam': { const al = this.aliveH(); const t = al[this.rng(al.length)]; if (t) this.grippe(t, this.rng(4)); break; }
        case 'JamAll': for (const h of this.aliveH()) this.grippe(h, this.rng(4)); break;
        case 'Dissonance': this.dissonance(this.aliveF().sort((a, b) => this.types(b) - this.types(a))[0]); break;
        case 'Shadow': this.shadowMove(); break;
      }
    }
  }
  grippe(t, si) { const s = t.slots[si]; s.cd += B.GrippeAmount; this.emit('ShadowStruck', -1, t.id, si, 'grippe', 'Une voix grippe ' + s.card.Name + ' (' + t.name + ') : recharge +' + B.GrippeAmount + '.'); }
  dissonance(t) { let best = -1; for (let i = 0; i < 4; i++) if (t.suits[i] > 0 && (best < 0 || t.suits[i] < t.suits[best])) best = i; if (best < 0) { this.emit('ShadowStruck', -1, t.id, 0, 'dissonance', 'Une voix passe sur ' + t.name + ', sans effet.'); return; } t.suits[best] = 0; this.emit('ShadowStruck', -1, t.id, best, 'dissonance', 'Une voix efface ' + SUIT_STATUS[best] + ' sur ' + t.name + '.'); }
  murmure(f, v) { f.redirect = v.id; this.emit('ShadowStruck', -1, v.id, f.id, 'murmure', 'Une voix souffle à l\'oreille de ' + f.name + ' : il se tourne vers ' + v.name + '.'); }
  malefice(t, si) { const s = t.slots[si]; s.cursed = true; this.emit('Cursed', -1, t.id, si, 'malefice', 'Une voix maudit ' + s.card.Name + ' (' + t.name + ') : passif éteint, recharge +1.'); }
  shadowMove() {
    const hs = this.aliveH(); if (!hs.length) return;
    switch (this.rng(4)) {
      case 0: { const at = this.aliveF().filter(o => o.intent.Op === 'Attack' && !o.stunned)[0]; if (at) this.murmure(at, hs[this.rng(hs.length)]); else this.grippe(hs[this.rng(hs.length)], this.rng(4)); break; }
      case 1: this.grippe(hs[this.rng(hs.length)], this.rng(4)); break;
      case 2: this.dissonance(this.aliveF().sort((a, b) => this.types(b) - this.types(a))[0]); break;
      default: this.malefice(hs[this.rng(hs.length)], this.rng(4));
    }
  }
  useShadow(pid, op, tid = -1, si = 0) {
    if (this.phase !== 'hero' || pid !== this.traitor || this.charges <= 0 || this.shadowUsed) return 'non';
    const me = this.heroOf(pid); if (!me || me.hp <= 0) return 'non'; const t = this.find(tid);
    if (op === 'Murmure') { const f = this.aliveF().filter(o => o.intent.Op === 'Attack' && !o.stunned).sort((a, b) => b.intent.Amount * b.intent.Hits - a.intent.Amount * a.intent.Hits)[0]; if (!f || !t || !t.hero) return 'non'; this.murmure(f, t); }
    else if (op === 'Grippe') { if (!t || !t.hero) return 'non'; this.grippe(t, si); }
    else if (op === 'Malefice') { if (!t || !t.hero) return 'non'; this.malefice(t, si); }
    else if (op === 'Dissonance') { if (!t || t.hero) return 'non'; this.dissonance(t); }
    this.charges--; this.shadowUsed = true; this.log[this.log.length - 1].secret = me.name + ' : ' + op; return null;
  }
  openShop() { for (const h of this.aliveH()) { const pool = h.cls.Grafts.map(id => DATA.grafts[id]); for (let i = pool.length - 1; i > 0; i--) { const j = this.rng(i + 1); [pool[i], pool[j]] = [pool[j], pool[i]]; } h.offer = pool.slice(0, B.ShopOffers); } this.emit('ShopOpened', -1, -1, this.round, 'shop', 'Le Colporteur passe : chacun peut greffer un pouvoir.'); }
  canGraft(s, g) {
    if (s.grafts.length >= B.MaxGraftsPerCard || s.grafts.includes(g)) return false; const c = s.card;
    switch (g.Needs) { case 'Damage': return c.Effects.some(e => e.Op === 'Damage'); case 'Enemy': return c.Target === 'Enemy'; case 'Support': return c.Effects.some(e => e.Op === 'Heal'); case 'LongCooldown': return c.Cooldown >= 2; default: return true; }
  }
  chooseGraft(pid, oi, si) {
    const h = this.heroOf(pid); if (!h || !this.shopOpen || !h.offer.length) return 'non'; const g = h.offer[oi], s = h.slots[si]; if (!g || !s || !this.canGraft(s, g)) return 'non';
    s.grafts.push(g); h.offer = []; if (g.CooldownDelta < 0 && s.cd > 0) s.cd = Math.max(0, s.cd + g.CooldownDelta);
    this.emit('GraftTaken', h.id, h.id, si, 'graft', h.name + ' greffe « ' + g.Name + ' » sur ' + s.card.Name + '.'); this.log[this.log.length - 1].trap = g.Trap; return null;
  }
}

// Bots : portage de ArcanaBot.cs
const Bot = {
  focus(c) { return c.aliveF().sort((a, b) => c.types(b) - c.types(a) || b.hp - a.hp)[0]; },
  incoming(c, h) { let s = 0; for (const f of c.aliveF().filter(f => !f.stunned)) { if (f.intent.Op === 'AttackAll') s += c.foeDmg(f, f.intent.Amount); else if (f.intent.Op === 'Attack' && (f.itarget === h.id || h.taunt)) s += c.foeDmg(f, f.intent.Amount) * f.intent.Hits; } return s; },
  threat(c, f) { return c.isAtk(f.intent) ? f.intent.Amount * f.intent.Hits : 0; },
  estimate(c, h, s, f) { let d = 0; for (const fx of s.card.Effects) { if (fx.Op === 'Damage' && fx.Sel !== 'OtherEnemies') d += (fx.Amount + s.grafts.reduce((a, g) => a + g.DamageBonus, 0) + f.suits[0]) * fx.Hits; if (fx.Op === 'CollectDebt') d += f.suits[3] * fx.Per; if (fx.Op === 'BonusPerSuitType') d += c.types(f) * fx.Per; } return d; },
  turn(c, h, traitor, focusHint) {
    const rng = c.rng; if (traitor) this.sabotage(c, h);
    const slots = h.slots.slice().sort((a, b) => (a.card.Effects.some(e => e.Op === 'CopyLastAllyPower') ? 1 : 0) - (b.card.Effects.some(e => e.Op === 'CopyLastAllyPower') ? 1 : 0));
    for (const s of slots) {
      if (c.over || h.hp <= 0) return; if (s.cd > 0) continue; const foes = c.aliveF(); if (!foes.length) return;
      const card = s.card, has = op => card.Effects.some(e => e.Op === op);
      let focus = this.focus(c); if (focusHint && focusHint.hp > 0 && c.types(focusHint) >= c.types(focus) - 1) focus = focusHint;
      if (has('CopyLastAllyPower')) { if (c.last && c.last.hero !== h && !c.last.slot.card.Effects.some(e => e.Op === 'CopyLastAllyPower')) c.activate(h.pid, s.i); continue; }
      if (card.Target === 'Enemy') {
        let t = focus;
        if (traitor) { const others = foes.filter(f => f !== focus); if (card.Effects.some(e => e.Op === 'ApplySuit') && others.length && rng(100) < 55) t = others[rng(others.length)]; }
        if (has('Stun')) {
          const worst = foes.filter(f => !f.stunned).sort((a, b) => this.threat(c, b) * (b.intent.Op === 'AttackAll' ? 4 : 1) - this.threat(c, a) * (a.intent.Op === 'AttackAll' ? 4 : 1))[0]; if (!worst) continue;
          const th = this.threat(c, worst) * (worst.intent.Op === 'AttackAll' ? c.aliveH().length : 1), purge = worst.intent.Op === 'Purge';
          if (traitor) { if (th >= 18) continue; } else if (th < 10 && !purge) continue;
          t = traitor ? foes.slice().sort((a, b) => this.threat(c, a) - this.threat(c, b))[0] : worst;
        } else if (has('SwapIntent')) { const worst = foes.slice().sort((a, b) => this.threat(c, b) - this.threat(c, a))[0]; if (this.threat(c, worst) < 9) continue; t = worst; }
        else if (has('CollectDebt')) {
          const rich = foes.slice().sort((a, b) => b.suits[3] - a.suits[3])[0], debt = rich.suits[3]; if (!debt) continue;
          const lethal = debt * 4 >= rich.hp + rich.armor, soon = c.types(rich) >= 3 && !traitor;
          if (traitor) { if (debt < 3) continue; } else if (!lethal && (soon || debt < 6)) continue; t = rich;
        } else if (has('ResolveNow')) { if (c.types(focus) < 3 && focus.suits[1] < 5) continue; }
        else if (!traitor) { const kill = foes.filter(f => this.estimate(c, h, s, f) >= f.hp + f.armor).sort((a, b) => this.threat(c, b) - this.threat(c, a))[0]; if (kill) t = kill; }
        c.activate(h.pid, s.i, t.id); continue;
      }
      if (card.Target === 'Ally') {
        const al = c.aliveH(); let t;
        if (has('Cleanse')) { t = al.find(a => a.slots.some(x => x.cursed)) || al.filter(a => a !== h).sort((a, b) => Math.max(...b.slots.map(x => x.cd)) - Math.max(...a.slots.map(x => x.cd)))[0] || h; if (traitor) t = h; else if (!t.slots.some(x => x.cursed) && Math.max(...t.slots.map(x => x.cd)) < 2) continue; }
        else if (has('ReduceCooldowns')) t = al.filter(a => a !== h).sort((a, b) => b.slots.reduce((x, y) => x + y.cd, 0) - a.slots.reduce((x, y) => x + y.cd, 0))[0] || h;
        else {
          const need = a => a.maxHp - a.hp + Math.max(0, this.incoming(c, a) - a.armor); const r = al.slice().sort((a, b) => need(b) - need(a)); t = r[0];
          if (r.length > 1 && t.id === h.lastHeal && need(r[1]) >= need(t) - 3) t = r[1];
          if (traitor && rng(100) < 25) t = al.slice().sort((a, b) => (a.maxHp - a.hp) - (b.maxHp - b.hp))[0];
        }
        c.activate(h.pid, s.i, t.id); continue;
      }
      if (has('DeathWard')) { const miss = c.aliveH().reduce((a, x) => a + x.maxHp - x.hp, 0), danger = c.aliveH().some(a => this.incoming(c, a) - a.armor >= a.hp); if (traitor) { if (miss < 30) continue; } else if (miss < 18 && !danger) continue; }
      if (has('Taunt')) { if (!c.aliveF().some(f => c.isAtk(f.intent) && !f.stunned)) continue; if (traitor && rng(100) < 40) continue; }
      c.activate(h.pid, s.i, h.id);
    }
  },
  sabotage(c, h) {
    if (c.traitor !== h.pid || c.charges <= 0 || c.shadowUsed) return; const focus = this.focus(c), al = c.aliveH().filter(a => a !== h); if (!al.length) return;
    if (focus && c.types(focus) >= 3) { c.useShadow(h.pid, 'Dissonance', focus.id); return; }
    if (c.rng(100) >= 45) return;
    const weak = al.slice().sort((a, b) => a.hp + a.armor - b.hp - b.armor)[0];
    if (c.aliveF().some(f => f.intent.Op === 'Attack' && this.threat(c, f) >= 9 && !f.stunned)) { c.useShadow(h.pid, 'Murmure', weak.id); return; }
    const v = al[c.rng(al.length)], ult = v.slots.slice().sort((a, b) => b.card.Cooldown - a.card.Cooldown)[0];
    if (c.rng(2) === 0) c.useShadow(h.pid, 'Grippe', v.id, ult.i); else c.useShadow(h.pid, 'Malefice', v.id, c.rng(4));
  },
  shop(c, h, traitor) {
    const rar = { Commune: 0, Rare: 1, Legendaire: 2 }; let offers = h.offer.map((g, i) => ({ g, i }));
    offers = traitor ? offers.sort((a, b) => (b.g.Trap ? 10 : -rar[b.g.Rarity]) - (a.g.Trap ? 10 : -rar[a.g.Rarity])) : offers.filter(o => !o.g.Trap).sort((a, b) => rar[b.g.Rarity] - rar[a.g.Rarity]);
    for (const o of offers) { const sl = h.slots.slice().sort((a, b) => (o.g.CooldownDelta < 0 ? b.card.Cooldown - a.card.Cooldown : a.card.Cooldown - b.card.Cooldown) || a.grafts.length - b.grafts.length); for (const s of sl) { if (!c.canGraft(s, o.g)) continue; if (o.g.CooldownDelta < 0 && s.card.Cooldown < 3) continue; if (!c.chooseGraft(h.pid, o.i, s.i)) return; } }
  }
};
