// « Où aller ? » refait (Loïc, 19 décembre : « c'est pas clair ici que les joueurs doivent cliquer sur la boussole pour choisir où
// aller, rends ça plus clair et aussi la page est moche, rends ça beau, étonne-moi »).
// Une boussole vivante : un œil au milieu qui suit la main du joueur, une aiguille aimantée par la souris, et quatre panneaux
// fléchés (NORD, EST, SUD, OUEST) qui se cliquent comme des écriteaux.
//   boussole_cadran        le cadran (320 x 320, rendu en x 2), sans aiguille, le milieu vide pour l'œil ;
//   boussole_aiguille      l'aiguille seule, pointe rouge vers le haut, même toile (elle tourne autour du centre) ;
//   boussole_oeil          le blanc de l'œil (84 x 84) ; boussole_pupille : l'iris et la pupille (34 x 34) ;
//   boussole_paupiere      l'œil fermé, le temps d'un clignement (84 x 84) ;
//   panneau_dir_<d>        l'écriteau fléché d'une direction (0 nord, 1 est, 2 sud, 3 ouest) ; nord et sud 200 x 66, est et ouest 236 x 64 ;
//   panneau_dir_rouge_<d>  le lavis rouge de l'écriteau qu'on montre ou qu'on survole (même toile) ;
//   panneau_dir_barre_<d>  la rature d'un écriteau qui mène hors de la carte (même toile) ;
//   fleche_courbe          la flèche rouge tracée à la main, de la consigne vers la boussole (96 x 72).
//   node boussole.js <Resources/Ui> [aperçu.png]      (écrit aussi les .meta, copiés sur celui de jouet_salem.png)
const { chromium } = require('playwright'); const fs = require('fs'), path = require('path'), crypto = require('crypto');
(async () => {
  const outU = process.argv[2], preview = process.argv[3];
  const b = await chromium.launch(); const p = await b.newPage();
  p.on('pageerror', e => console.log('ERR', e.message));
  await p.setContent('<html><body></body></html>');
  await p.addScriptTag({ path: path.resolve(__dirname, 'cards.js') });
  const files = await p.evaluate((wantPreview) => {
    const K = window.inkKit, INK = K.INK, RED = K.RED, CREAM = K.CREAM, YELLOW = K.YELLOW;
    const S = 2, res = {};
    const mk = (name, w, h, fn) => { const c = document.createElement('canvas'); c.width = w * S; c.height = h * S; const x = c.getContext('2d'); x.scale(S, S); fn(x); res[name] = c; };
    const C = 160, R = 150;
    const pol = (a, rad) => [C + Math.cos(a) * rad, C + Math.sin(a) * rad];
    // une pointe de la rose : deux moitiés, l'une sombre, l'autre claire, de r0 à len
    const point = (c, r, a, r0, len, w, dark) => {
      const u = [Math.cos(a), Math.sin(a)], n = [-u[1], u[0]];
      const base = [C + u[0] * r0, C + u[1] * r0], tip = [C + u[0] * len, C + u[1] * len];
      const s1 = [C + u[0] * (r0 + (len - r0) * 0.16) + n[0] * w, C + u[1] * (r0 + (len - r0) * 0.16) + n[1] * w];
      const s2 = [C + u[0] * (r0 + (len - r0) * 0.16) - n[0] * w, C + u[1] * (r0 + (len - r0) * 0.16) - n[1] * w];
      K.shape(c, r, [base, s2, tip], CREAM, 2.2); K.shape(c, r, [base, s1, tip], dark, 2.2);
    };
    mk('boussole_cadran', 320, 320, c => {
      const r = K.rnd(4210);
      // le fond du cadran : un papier un peu plus chaud que la page, cerclé deux fois
      c.globalAlpha = 0.55; K.blob(c, r, C, C, R * 0.93, R * 0.93, '#e6d3a4', 0); c.globalAlpha = 1;
      K.line(c, r, K.ellipsePts(C, C, R * 0.95, R * 0.95, 60), 3.2, INK, 1.2);
      K.line(c, r, K.ellipsePts(C, C, R * 0.86, R * 0.86, 56), 1.4, INK, 1);
      K.line(c, r, K.ellipsePts(C, C, R * 0.6, R * 0.6, 44), 1.6, INK, 1);
      // les graduations entre les deux cercles du bord : une longue tous les quatre crans, un point rouge aux huit vents
      for (let i = 0; i < 64; i++) {
        const a = i * Math.PI / 32;
        if (i % 8 === 0) { const q = pol(a, R * 0.905); K.blob(c, r, q[0], q[1], 3.1, 3.1, RED, 1.2); continue; }
        const l = i % 4 === 0 ? 0.075 : i % 2 === 0 ? 0.05 : 0.028;
        K.line(c, r, [pol(a, R * 0.86), pol(a, R * (0.86 + l))], 1.3, INK, 0.25);
      }
      // seize petites dents sur le cercle du dedans
      for (let i = 0; i < 16; i++) { const a = i * Math.PI / 8 + Math.PI / 16; K.line(c, r, [pol(a, R * 0.6), pol(a, R * 0.66)], 1.2, INK, 0.25); }
      // la rose : quatre pointes moyennes en biais, quatre grandes ; le milieu reste vide (l'œil s'y pose)
      for (let d = 0; d < 4; d++) point(c, r, -Math.PI / 4 + d * Math.PI / 2, R * 0.2, R * 0.56, 11, '#8d8674');
      for (let d = 0; d < 4; d++) point(c, r, -Math.PI / 2 + d * Math.PI / 2, R * 0.2, R * 0.84, 15, INK);
      // l'anneau du milieu, où dort l'œil
      K.blob(c, r, C, C, R * 0.235, R * 0.235, CREAM, 2.6);
    });
    mk('boussole_aiguille', 320, 320, c => {
      const r = K.rnd(4220);
      // la pointe rouge (vers le haut) et la queue à l'encre, de part et d'autre de l'œil ; un croissant au bout de la queue
      const r0 = R * 0.27;
      // un liseré clair dessous : l'aiguille se lit aussi quand elle passe sur une pointe sombre de la rose
      c.strokeStyle = CREAM; c.lineWidth = 9; c.lineJoin = 'round';
      [[[C - 12, C - r0], [C, C - R * 0.82], [C + 12, C - r0]], [[C - 9, C + r0], [C, C + R * 0.58], [C + 9, C + r0]]].forEach(q => { c.beginPath(); c.moveTo(q[0][0], q[0][1]); c.lineTo(q[1][0], q[1][1]); c.lineTo(q[2][0], q[2][1]); c.closePath(); c.stroke(); });
      K.shape(c, r, [[C - 12, C - r0], [C, C - R * 0.82], [C + 12, C - r0]], RED, 2.8);
      K.line(c, r, [[C, C - r0 - 4], [C, C - R * 0.68]], 1.4, '#7c2418', 0.2);
      K.shape(c, r, [[C - 9, C + r0], [C, C + R * 0.58], [C + 9, C + r0]], INK, 2.4);
      K.line(c, r, K.ellipsePts(C, C + R * 0.66, 8, 8, 14, Math.PI * 0.1, Math.PI * 0.9), 2.4, INK, 0.3);
    });
    mk('boussole_oeil', 84, 84, c => {
      const r = K.rnd(4230);
      // une amande : paupière du haut plus bombée, coins pointus
      const top = [], bot = [];
      for (let i = 0; i <= 12; i++) { const t = i / 12, x = 8 + t * 68; top.push([x, 42 - Math.sin(t * Math.PI) * 21]); bot.push([x, 42 + Math.sin(t * Math.PI) * 15]); }
      K.shape(c, r, top.concat(bot.reverse()), '#f8f1de', 2.8);
    });
    mk('boussole_pupille', 34, 34, c => {
      const r = K.rnd(4231);
      K.blob(c, r, 17, 17, 13, 13, RED, 2.2); K.blob(c, r, 17, 17, 6, 6, INK, 0);
      c.fillStyle = '#f8f1de'; c.beginPath(); c.arc(12.5, 12, 2.6, 0, Math.PI * 2); c.fill();
    });
    mk('boussole_paupiere', 84, 84, c => {
      const r = K.rnd(4232);
      const top = [], bot = [];
      for (let i = 0; i <= 12; i++) { const t = i / 12, x = 8 + t * 68; top.push([x, 42 - Math.sin(t * Math.PI) * 21]); bot.push([x, 42 + Math.sin(t * Math.PI) * 15]); }
      K.shape(c, r, top.concat(bot.slice().reverse()), '#e6d3a4', 2.8);
      // la fente de l'œil fermé et trois cils
      K.line(c, r, bot.slice(1, 12), 2.6, INK, 0.3);
      [[26, 57, 22, 64], [42, 59, 42, 67], [58, 57, 62, 64]].forEach(q => K.line(c, r, [[q[0], q[1]], [q[2], q[3]]], 2, INK, 0.2));
    });
    // les écriteaux : un rectangle de papier dont un bout est taillé en pointe, vers là où il mène
    const plate = d => {
      if (d === 1) return [[5, 6], [196, 5], [231, 32], [196, 59], [5, 58]];
      if (d === 3) return [[231, 6], [40, 5], [5, 32], [40, 59], [231, 58]];
      if (d === 0) return [[6, 61], [5, 30], [100, 4], [195, 30], [194, 61]];
      return [[6, 5], [5, 36], [100, 62], [195, 36], [194, 5]];
    };
    const size = d => d % 2 === 0 ? [200, 66] : [236, 64];
    for (let d = 0; d < 4; d++) {
      const [w, h] = size(d), pts = plate(d);
      mk('panneau_dir_' + d, w, h, c => {
        const r = K.rnd(4240 + d);
        // l'ombre portée, puis le papier, puis un filet à l'intérieur et le clou
        c.globalAlpha = 0.22; K.shape(c, r, pts.map(q => [q[0] + 2.5, q[1] + 3]), INK, 0); c.globalAlpha = 1;
        K.shape(c, r, pts, '#f6ecd2', 3);
        const cx = w / 2, cy = h / 2, inner = pts.map(q => [cx + (q[0] - cx) * 0.93, cy + (q[1] - cy) * 0.82]);
        K.line(c, r, inner.concat([inner[0]]), 1.1, '#8d8674', 0.5);
        const nail = d === 1 ? [18, 32] : d === 3 ? [218, 32] : d === 0 ? [100, 17] : [100, 49];
        K.blob(c, r, nail[0], nail[1], 3.2, 3.2, INK, 0);
      });
      mk('panneau_dir_rouge_' + d, w, h, c => { const r = K.rnd(4250 + d); c.globalAlpha = 0.5; K.shape(c, r, pts, RED, 0); c.globalAlpha = 1; });
      mk('panneau_dir_barre_' + d, w, h, c => { const r = K.rnd(4260 + d);
        K.line(c, r, [[w * 0.2, h * 0.24], [w * 0.8, h * 0.78]], 4.5, INK, 1.5); K.line(c, r, [[w * 0.2, h * 0.78], [w * 0.8, h * 0.24]], 4.5, INK, 1.5); });
    }
    mk('fleche_courbe', 96, 72, c => {
      const r = K.rnd(4270);
      // part d'en haut à gauche, s'arrondit, pique en bas à droite
      const pts = []; for (let i = 0; i <= 14; i++) { const t = i / 14; pts.push([10 + t * 66 + Math.sin(t * Math.PI) * 6, 10 + t * t * 46 + t * 4]); }
      K.line(c, r, pts, 4.6, RED, 0.8);
      K.line(c, r, [[58, 58], [80, 62], [78, 38]], 4.6, RED, 0.6);
    });
    const out = {};
    for (const k in res) out[k] = res[k].toDataURL('image/png');
    if (wantPreview) {
      // la zone de la page (x 950 à 1880, y 296 à 660 du jeu), à l'échelle 1,5 : chacun a montré une direction sauf moi
      const Z = 1.5, c = document.createElement('canvas'); c.width = 930 * Z; c.height = 380 * Z; const x = c.getContext('2d');
      x.scale(Z, Z); x.translate(-950, -290);
      x.fillStyle = '#e9dfc6'; x.fillRect(950, 290, 930, 380);
      const img = (n, cx, cy, w, h, rot) => { x.save(); x.translate(cx, cy); if (rot) x.rotate(rot); x.drawImage(res[n], -w / 2, -h / 2, w, h); x.restore(); };
      const txt = (s, px, py, sz, col, al, st) => { x.font = (st || 'bold') + ' ' + sz + 'px Georgia, serif'; x.fillStyle = col; x.textAlign = al || 'center'; x.textBaseline = 'middle'; x.fillText(s, px, py); };
      const RX = 1415, RY = 478, D = 210;
      img('boussole_cadran', RX, RY, D, D); img('boussole_aiguille', RX, RY, D, D, Math.PI / 2 * 0.86);
      img('boussole_oeil', RX, RY, 54, 54); img('boussole_pupille', RX + 5, RY + 1, 20, 20);
      const names = ['NORD', 'EST', 'SUD', 'OUEST'], caps = ['déjà traversée', 'seul le Chef la voit', 'le bord de la carte', 'Carole Hotel'];
      const pos = [[RX, 335], [RX + 105 + 14 + 118, RY], [RX, 621], [RX - 105 - 14 - 118, RY]];
      for (let d = 0; d < 4; d++) {
        const w = d % 2 === 0 ? 200 : 236, h = d % 2 === 0 ? 66 : 64;
        img('panneau_dir_' + d, pos[d][0], pos[d][1], w, h);
        if (d === 1) img('panneau_dir_rouge_' + d, pos[d][0], pos[d][1], w, h);
        if (d === 2) img('panneau_dir_barre_' + d, pos[d][0], pos[d][1], w, h);
        const col = d === 1 ? RED : d === 2 ? '#8d8674' : INK;
        if (d === 0) txt(names[d], pos[d][0], pos[d][1] + 11, 24, col); else if (d === 2) txt(names[d], pos[d][0], pos[d][1] - 11, 24, col);
        else if (d === 1) txt(names[d], pos[d][0] - 86, pos[d][1], 26, col, 'left'); else txt(names[d], pos[d][0] + 86, pos[d][1], 26, col, 'right');
        if (d % 2 === 0) txt(caps[d], pos[d][0] + 112, pos[d][1] + (d === 0 ? 8 : -8), 18, d === 2 ? '#8d8674' : INK, 'left', 'italic');
        else txt(caps[d], d === 1 ? pos[d][0] - 112 : pos[d][0] + 112, pos[d][1] + 50, 18, INK, d === 1 ? 'left' : 'right', 'italic');
      }
      // les sceaux de ceux qui montrent l'est (dans l'écriteau) et le nord (à gauche de l'écriteau) : des ronds, pour l'aperçu
      [[pos[1][0] + 4, RY], [pos[1][0] + 34, RY]].forEach(q => { x.fillStyle = '#4f7d55'; x.beginPath(); x.arc(q[0], q[1], 13, 0, 7); x.fill(); x.strokeStyle = INK; x.lineWidth = 2; x.stroke(); });
      x.fillStyle = '#2b4f8f'; x.beginPath(); x.arc(RX - 100 - 12 - 13, 343, 13, 0, 7); x.fill(); x.stroke();
      // la consigne, en haut à gauche, surlignée ; la flèche vers la boussole
      txt('À TOI :', 1062, 322, 22, RED);
      x.globalAlpha = 0.42; x.fillStyle = YELLOW; x.fillRect(952, 340, 222, 30); x.globalAlpha = 1;
      txt('CLIQUE UNE DIRECTION', 1062, 356, 17, INK);
      img('fleche_courbe', 1150, 404, 80, 60);
      txt('Tu peux aussi cliquer une case', 952, 574, 16, '#8d8674', 'left', 'italic'); txt('voisine, sur la carte.', 952, 596, 16, '#8d8674', 'left', 'italic');
      txt('3 sur 4 ont montré une direction.', 1868, 566, 16, '#8d8674', 'right', 'italic'); txt('La majorité l\'emporte.', 1868, 588, 16, '#8d8674', 'right', 'italic');
      out['apercu'] = c.toDataURL('image/png');
    }
    return out;
  }, !!preview);
  await b.close();
  const model = fs.readFileSync(path.join(outU, 'jouet_salem.png.meta'), 'utf8');
  for (const k in files) {
    const buf = Buffer.from(files[k].split(',')[1], 'base64');
    if (k === 'apercu') { fs.writeFileSync(preview, buf); continue; }
    const f = path.join(outU, k + '.png'); fs.writeFileSync(f, buf);
    if (!fs.existsSync(f + '.meta')) fs.writeFileSync(f + '.meta', model.replace(/^guid: .*$/m, 'guid: ' + crypto.randomBytes(16).toString('hex')));
  }
  console.log(Object.keys(files).length, 'images');
})();
