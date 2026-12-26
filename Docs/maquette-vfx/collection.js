// node collection.js <sortie.png> <catalogue.json> [classe] : maquette 1920 × 1080 de l'écran « Collection » (onglets à l'encre, vraies faces de cartes rangées par rareté)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path');
(async () => {
  const cat = JSON.parse(fs.readFileSync(process.argv[3], 'utf8')), cls = process.argv[4] || 'rat';
  const b = await chromium.launch(); const p = await b.newPage(); p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  for (const f of ['cards.js', 'cardart.js', 'ui.js']) await p.addScriptTag({ path: path.resolve(__dirname, f) });
  const paper = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, 'out/paper_0.png')).toString('base64');
  const d = await p.evaluate(async ([paper, cat, cls]) => {
    const K = window.inkKit, img = new Image(); img.src = paper; await img.decode();
    const c = document.createElement('canvas'); c.width = 1920; c.height = 1080; const x = c.getContext('2d');
    const SERIF = 'Georgia, "DejaVu Serif", serif', INK = K.INK, COL = { rat: K.RED, crapaud: K.GREEN, hibou: '#d49a16', serpent: K.BLUE };
    x.fillStyle = K.CREAM; x.fillRect(0, 0, 1920, 1080); x.globalAlpha = 0.55; x.drawImage(img, 0, 0, 1920, 1080); x.globalAlpha = 1;
    const r = K.rnd(41);
    // titre et sortie
    x.fillStyle = INK; x.textBaseline = 'alphabetic'; x.font = 'bold 54px ' + SERIF; x.fillText('Collection', 76, 92);
    x.font = 'italic 22px ' + SERIF; x.textAlign = 'right'; x.globalAlpha = 0.7; x.fillText('Échap : refermer', 1844, 84); x.globalAlpha = 1; x.textAlign = 'left';
    // onglets : des mots soulignés d'un trait, pas de boutons
    const tabs = [['Rat', 'rat'], ['Crapaud', 'crapaud'], ['Hibou', 'hibou'], ['Serpent', 'serpent'], ['Pour tous', ''], ['Melchisédech', ''], ['Reliques', ''], ['Fioles', ''], ['Anges', ''], ['Lexique', '']];
    let tx = 76; x.font = '28px ' + SERIF;
    tabs.forEach((t, i) => { const on = t[1] === cls, w = x.measureText(t[0]).width;
      x.font = (on ? 'bold ' : '') + '28px ' + SERIF; x.globalAlpha = on ? 1 : 0.62; x.fillStyle = INK; x.fillText(t[0], tx, 152); x.globalAlpha = 1;
      if (on) K.line(x, K.rnd(7 + i), [[tx - 6, 166], [tx + w * 0.5, 169], [tx + w + 14, 165]], 6, COL[cls], 1.2);
      tx += w + 58; x.font = '28px ' + SERIF; });
    K.line(x, r, [[76, 184], [700, 186], [1300, 183], [1844, 185]], 1.6, INK, 1.2);
    // la classe en une ligne
    const h = cat.classes[cls]; x.fillStyle = INK; x.font = 'bold 24px ' + SERIF; const head = h.name + '  ·  ' + h.hp + ' PV  ·  ' + h.mechanic; x.fillText(head, 76, 226);
    x.font = 'italic 22px ' + SERIF; x.globalAlpha = 0.8; x.fillText(h.innateName + ' : ' + h.innateText, 76 + x.measureText(head).width * 1.12 + 40, 226); x.globalAlpha = 1;
    // les cartes, de la plus courante à la plus rare
    const order = ['Depart', 'Commune', 'PeuCommune', 'Rare', 'Legendaire', 'Mythique', 'Interdit', 'Jeton'], names = { Depart: 'Départ', Commune: 'Communes', PeuCommune: 'Peu communes', Rare: 'Rares', Legendaire: 'Légendaires', Mythique: 'Mythiques', Interdit: 'Souvenir interdit', Jeton: 'Jetons' };
    const T = { Attaque: 'Attaque', Parade: 'Parade', Pouvoir: 'Pouvoir' };
    const cards = Object.values(cat.cards).filter(k => k.cls === cls && k.kind !== 'Malediction');
    const k = 0.5, cw = 384 * k, ch = 600 * k, gap = 26, cols = 8; let y = 262, seed = 3;
    for (const rar of order) {
      const list = cards.filter(q => q.rarity === rar).sort((a, b2) => a.cost - b2.cost || a.name.localeCompare(b2.name)); if (!list.length) continue;
      if (y > 1080) break;
      x.fillStyle = INK; x.font = 'bold 22px ' + SERIF; x.fillText(names[rar], 76, y); const tw = x.measureText(names[rar]).width;
      const cnt = list.length + (list.length > 1 ? ' cartes' : ' carte');
      x.font = 'italic 20px ' + SERIF; x.globalAlpha = 0.6; x.fillText(cnt, 76 + tw + 16, y); x.globalAlpha = 1; const lx = 76 + tw + 16 + x.measureText(cnt).width + 22;
      K.line(x, K.rnd(seed + 90), [[lx, y - 7], [900, y - 5], [1844, y - 8]], 1.1, INK, 1); y += 16;
      if (rar === 'Depart') { // à droite des cartes de départ : ce que fait la classe, écrit comme une note
        x.save(); x.fillStyle = INK; x.globalAlpha = 0.85; const words = h.mechanicText.split(' '), X0 = 76 + list.length * (cw + gap) + 60, W = 1844 - X0;
        const wrap = fs2 => { x.font = 'italic ' + fs2 + 'px ' + SERIF; const out = []; let line = ''; for (const w of words) { if (line && x.measureText(line + w).width > W) { out.push(line); line = ''; } line += w + ' '; } out.push(line); return out; };
        let fs2 = 26, lines = wrap(fs2); while (fs2 > 16 && lines.length * fs2 * 1.45 > 215) { fs2 -= 1; lines = wrap(fs2); }
        let ts = 30; x.font = 'bold ' + ts + 'px ' + SERIF; const ttl = 'Sa façon de jouer : ' + h.mechanic; while (ts > 18 && x.measureText(ttl).width > W) { ts -= 1; x.font = 'bold ' + ts + 'px ' + SERIF; }
        x.fillText(ttl, X0, y + 50); x.font = 'italic ' + fs2 + 'px ' + SERIF; let ly = y + 50 + fs2 * 1.7;
        lines.forEach(l => { x.fillText(l, X0, ly); ly += fs2 * 1.45; }); ly -= fs2 * 1.45;
        K.line(x, K.rnd(77), [[X0 - 26, y + 22], [X0 - 28, y + 150], [X0 - 25, ly + 16]], 4, COL[cls], 1.2); x.restore(); }
      list.forEach((cd, i) => { const cx = 76 + (i % cols) * (cw + gap), cy = y + Math.floor(i / cols) * (ch + 22); if (cy > 1080) return;
        x.save(); x.translate(cx, cy); x.scale(k, k);
        window.inkUI.cardFace(x, { id: cd.id, cls: cd.cls, cost: cd.costX ? 'X' : cd.cost, title: cd.name, type: T[cd.kind] || 'Ruse', glyph: 'epee', text: cd.text.replace(/\{0\}|\{p\}/g, cd.fx && cd.fx[0] ? cd.fx[0].n : 6).replace(/\{1\}/g, cd.fx && cd.fx[1] ? cd.fx[1].n : 2).replace(/\{2\}/g, cd.fx && cd.fx[2] ? cd.fx[2].n : 2) }, seed++);
        x.restore(); });
      y += Math.ceil(list.length / cols) * (ch + 22) + 36;
    }
    // la page continue plus bas : un fondu de papier et une petite flèche
    const g = x.createLinearGradient(0, 980, 0, 1080); g.addColorStop(0, 'rgba(239,230,208,0)'); g.addColorStop(1, 'rgba(239,230,208,0.96)'); x.fillStyle = g; x.fillRect(0, 980, 1920, 100);
    K.line(x, K.rnd(5), [[940, 1040], [960, 1058], [980, 1040]], 4, INK, 0.8);
    return c.toDataURL('image/png');
  }, [paper, cat, cls]);
  fs.writeFileSync(process.argv[2], Buffer.from(d.split(',')[1], 'base64')); await b.close(); console.log('ok');
})();
