// Les signes de la Porte des Étables (minijeux6.js) : quarante signes gravés, en dix familles de quatre qui se ressemblent, et le signe d'ici.
// Chaque signe est une liste de traits dans un carré de 100 x 100 (y vers le bas) ; un trait est une suite de points, un point tout seul est un gros point.
// Les mêmes traits servent partout : les images de l'anneau (minijeux6.js), le dessin des robots dans l'eau, et la façon dont ils reconnaissent
// celui d'un joueur. `node signes.js` écrit la table des règles : Rules/Flow/LiveSigns.cs, dans les deux arbres.
(function (root) {
  const TAU = Math.PI * 2, rad = d => d * Math.PI / 180;
  // pas : la finesse des arcs, en degrés ; 24 pour les règles (peu de points), 7 pour les images
  const faire = pas => {
  const L = (...p) => { const o = []; for (let i = 0; i < p.length; i += 2) o.push([p[i], p[i + 1]]); return o; };                    // une ligne brisée
  const A = (cx, cy, rx, ry, a0, a1) => { const n = Math.max(5, Math.ceil(Math.abs(a1 - a0) / pas)), o = []; for (let i = 0; i <= n; i++) { const a = rad(a0 + (a1 - a0) * i / n); o.push([cx + Math.cos(a) * rx, cy + Math.sin(a) * ry]); } return o; };
  const C = (cx, cy, r, ry) => A(cx, cy, r, ry || r, -90, 270);                                                                        // un rond
  const S = (cx, cy, r0, r1, tours, a0) => { const n = Math.ceil(tours * 336 / pas), o = []; for (let i = 0; i <= n; i++) { const u = i / n, a = rad(a0) + TAU * tours * u, r = r0 + (r1 - r0) * u; o.push([cx + Math.cos(a) * r, cy + Math.sin(a) * r]); } return o; };
  const Q = (...p) => { const k = L(...p), o = []; for (let i = 0; i < k.length - 1; i++) { const a = k[Math.max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Math.min(k.length - 1, i + 2)]; for (let j = 0; j < 5; j++) { const t = j / 5, f = m => 0.5 * (2 * b[m] + (c[m] - a[m]) * t + (2 * a[m] - 5 * b[m] + 4 * c[m] - d[m]) * t * t + (3 * b[m] - a[m] - 3 * c[m] + d[m]) * t * t * t); o.push([f(0), f(1)]); } } o.push(k[k.length - 1]); return o; };
  const D = (x, y) => [[x, y]];                                                                                                         // un gros point
  const miroir = t => t.map(s => s.map(p => [100 - p[0], p[1]])), envers = t => t.map(s => s.map(p => [p[0], 100 - p[1]]));

  const coquille = S(56, 48, 3, 27, 2.25, 200), pied = Q(10, 80, 30, 86, 60, 85, 92, 82);
  const verres = [C(27, 50, 18), C(73, 50, 18), A(50, 48, 6, 6, 180, 360)];
  const tige = L(50, 20, 50, 94), corps = C(48, 50, 34, 17);
  const triangle = L(50, 12, 88, 82, 12, 82, 50, 12), chaise = [L(24, 10, 24, 92), L(24, 54, 76, 54, 76, 92)];
  const dome = [A(50, 52, 34, 34, 180, 360)], oeil = [C(50, 52, 24), D(50, 52)], patte = C(50, 66, 25, 20);
  const SIGNES = [
    // la spirale : l'escargot
    ['escargot', 'cornes', [coquille, Q(8, 60, 12, 74, 24, 84, 60, 85, 92, 82), L(8, 60, 2, 40), L(8, 60, 18, 40), D(2, 38), D(18, 38)]],
    ['escargot', 'poils', [coquille, pied, L(44, 18, 38, 4), L(57, 16, 57, 2), L(70, 19, 77, 5)]],
    ['escargot', 'chapeau', [coquille, pied, L(34, 21, 80, 21, 57, 1, 34, 21)]],
    ['escargot', 'pattes', [coquille, L(12, 80, 92, 80), L(22, 80, 18, 97), L(42, 80, 38, 97), L(62, 80, 66, 97), L(82, 80, 86, 97)]],
    // deux ronds : les lunettes
    ['lunettes', 'branches', [...verres, L(9, 50, 0, 30), L(91, 50, 100, 30)]],
    ['lunettes', 'croix', [...verres, L(17, 40, 37, 60), L(37, 40, 17, 60)]],
    ['lunettes', 'points', [...verres, D(27, 50), D(73, 50)]],
    ['lunettes', 'manche', [...verres, L(91, 50, 91, 97)]],
    // une tige : la fourchette, le cactus
    ['tige', 'fourchette', [L(50, 8, 50, 94), Q(24, 8, 24, 32, 32, 44, 50, 46, 68, 44, 76, 32, 76, 8)]],
    ['tige', 'cactus', [L(50, 8, 50, 94), L(50, 62, 24, 62, 24, 38), L(50, 46, 76, 46, 76, 22)]],
    ['tige', 'antenne', [L(50, 8, 50, 94), L(18, 14, 82, 14), L(27, 32, 73, 32), L(36, 50, 64, 50)]],
    ['tige', 'fontaine', [L(50, 14, 50, 94), Q(50, 14, 30, 8, 18, 24, 16, 48), Q(50, 14, 70, 8, 82, 24, 84, 48)]],
    // un corps allongé : le poisson, la saucisse, la soucoupe
    ['long', 'poisson', [corps, L(80, 45, 98, 30, 98, 70, 80, 55), D(28, 46)]],
    ['long', 'grill', [corps, L(34, 38, 26, 62), L(52, 34, 44, 66), L(70, 38, 62, 62), L(82, 50, 96, 50), L(14, 50, 2, 50)]],
    ['long', 'jambes', [corps, L(36, 66, 36, 90, 24, 90), L(60, 66, 60, 90, 48, 90)]],
    ['long', 'coupole', [corps, A(48, 36, 17, 20, 180, 360), L(48, 16, 48, 4)]],
    // un triangle
    ['triangle', 'oeil', [triangle, C(50, 60, 13), D(50, 60)]],
    ['triangle', 'jambes', [L(50, 4, 82, 66, 18, 66, 50, 4), L(36, 66, 36, 92, 24, 92), L(64, 66, 64, 92, 76, 92)]],
    ['triangle', 'pizza', [triangle, D(50, 40), D(38, 66), D(62, 66)]],
    ['triangle', 'cornet', [L(18, 42, 82, 42, 50, 98, 18, 42), A(50, 42, 26, 32, 180, 360)]],
    // une chaise
    ['chaise', 'droite', chaise],
    ['chaise', 'gauche', miroir(chaise)],
    ['chaise', 'boule', [...chaise, C(52, 36, 16)]],
    ['chaise', 'envers', envers(chaise)],
    // une ligne qui se tortille : le ver, l'éclair
    ['zigzag', 'eclair', [L(60, 4, 32, 34, 62, 44, 34, 74), L(34, 74, 34, 95), L(34, 95, 52, 86), L(34, 74, 34, 95)]],
    ['zigzag', 'ver', [L(50, 28, 28, 42, 72, 56, 28, 70, 72, 84, 50, 96), C(50, 16, 12)]],
    ['zigzag', 'serpent', [Q(50, 26, 28, 38, 50, 52, 72, 66, 50, 80, 28, 92), C(50, 14, 12)]],
    ['zigzag', 'ressort', [L(20, 8, 80, 8), L(50, 8, 26, 22, 74, 36, 26, 50, 74, 64, 26, 78, 50, 92), L(20, 92, 80, 92)]],
    // un dôme : le chapeau, la cloche, le parapluie, la méduse
    ['dome', 'chapeau', [...dome, L(2, 52, 98, 52)]],
    ['dome', 'cloche', [...dome, L(12, 52, 88, 52), C(50, 66, 9), L(50, 18, 50, 6)]],
    ['dome', 'parapluie', [...dome, L(16, 52, 84, 52), Q(50, 52, 50, 84, 58, 94, 68, 84)]],
    ['dome', 'meduse', [...dome, L(16, 52, 84, 52), Q(28, 52, 20, 64, 34, 76, 26, 92), Q(50, 52, 42, 64, 56, 76, 48, 92), Q(72, 52, 64, 64, 78, 76, 70, 92)]],
    // un rond et son point : l'œil
    ['oeil', 'cils', [...oeil, L(34, 28, 26, 12), L(50, 24, 50, 6), L(66, 28, 74, 12)]],
    ['oeil', 'soleil', [...oeil, ...[0, 45, 90, 135, 180, 225, 270, 315].map(a => L(50 + Math.cos(rad(a)) * 32, 52 + Math.sin(rad(a)) * 32, 50 + Math.cos(rad(a)) * 46, 52 + Math.sin(rad(a)) * 46))]],
    ['oeil', 'larme', [...oeil, Q(50, 76, 42, 90, 50, 98, 58, 90, 50, 76)]],
    ['oeil', 'ailes', [...oeil, Q(26, 46, 14, 26, 2, 24, 4, 44, 26, 58), Q(74, 46, 86, 26, 98, 24, 96, 44, 74, 58)]],
    // une patte
    ['patte', 'deux', [patte, C(36, 28, 10, 13), C(64, 28, 10, 13)]],
    ['patte', 'trois', [patte, C(22, 36, 9, 11), C(50, 24, 9, 11), C(78, 36, 9, 11)]],
    ['patte', 'griffes', [patte, L(26, 42, 14, 18), L(50, 38, 50, 10), L(74, 42, 86, 18)]],
    ['patte', 'vague', [C(50, 34, 25, 20), Q(12, 74, 24, 64, 38, 74, 50, 84, 62, 74, 76, 64, 88, 74)]]
  ];
  // l'origine : l'hôtel, sous la lune. Il s'engage tout seul, à la fin
  const ICI = [L(22, 94, 22, 40, 78, 40, 78, 94, 22, 94), L(16, 40, 50, 14, 84, 40), L(42, 94, 42, 70, 58, 70, 58, 94), D(36, 54), D(64, 54), A(88, 14, 9, 9, 60, 300)];
  return { SIGNES, ICI };
  };
  const { SIGNES, ICI } = faire(24), o = { SIGNES, ICI, fins: faire(7), familles: [...new Set(SIGNES.map(s => s[0]))] };
  if (typeof module === 'undefined' || !module.exports) { root.signes = o; return; }
  module.exports = o; if (require.main !== module) return;
  // la table des règles : quatre chiffres par point (x puis y, de 00 à 99), une espace entre deux traits
  const fs = require('fs'), path = require('path'), n = v => String(Math.max(0, Math.min(99, Math.round(v)))).padStart(2, '0');
  const mot = t => t.map(s => s.map(p => n(p[0]) + n(p[1])).join('')).join(' ');
  const cs = `using System.Collections.Generic;

namespace Deck.Rules.Flow
{
    /// Les signes de la Porte des Étables (LiveGame6.cs) : dix familles de quatre signes qui se ressemblent, et le signe d'ici.
    /// Écrit par Docs/maquette-vfx/signes.js (node signes.js), qui dessine aussi leurs images : ne pas corriger à la main.
    public static class LiveSigns
    {
        public const int Count = ${SIGNES.length}, PerFamily = 4, Here = ${SIGNES.length};
        private static readonly string[] Table =
        {
${SIGNES.map((s, i) => '            "' + mot(s[2]) + '", // ' + i + ' ' + s[0] + ', ' + s[1]).join('\n')}
            "${mot(ICI)}" // ${SIGNES.length} ici
        };

        /// Les traits d'un signe, dans un carré de 100 x 100, y vers le bas : pour chaque trait, x et y de chaque point, à la suite.
        public static List<float[]> Strokes(int sign)
        {
            var o = new List<float[]>();
            foreach (string s in Table[sign].Split(' '))
            {
                var p = new float[s.Length / 2];
                for (int i = 0; i < p.Length; i++) p[i] = (s[2 * i] - '0') * 10 + (s[2 * i + 1] - '0');
                o.Add(p);
            }
            return o;
        }
    }
}
`;
  for (const d of ['../../Prototype/Rules/Flow', '../../Unity/Assets/_Project/Scripts/Rules/Flow']) fs.writeFileSync(path.resolve(__dirname, d, 'LiveSigns.cs'), cs);
})(typeof window !== 'undefined' ? window : globalThis);
