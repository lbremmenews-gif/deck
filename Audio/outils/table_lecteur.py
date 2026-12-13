#!/usr/bin/env python3
"""Écrit la table des répliques du Lecteur pour l'hôte du jeu, à partir de Audio/voix_off.json (fil musique et voix off).
Usage : python3 Audio/outils/table_lecteur.py Audio/voix_off.json Unity/Assets/_Project/Scripts/Authority/LecteurTable.cs"""
import json, sys
src, out = sys.argv[1], sys.argv[2]
d = json.load(open(src, encoding='utf-8'))
def q(s): return '"' + s.replace('\\', '\\\\').replace('"', '\\"').replace('\n', ' ') + '"'
L = ['// Fichier écrit par Audio/outils/table_lecteur.py à partir de Audio/voix_off.json. Ne pas modifier à la main.',
     'namespace Deck.Authority', '{', '    public static class LecteurTable', '    {',
     '        /// Un déclencheur : id, priorité (3 passe toujours, 2 si le Lecteur se tait, 1 respecte le temps de repos), chance sur 100.',
     '        public sealed class Trigger { public string id; public int priority; public int chance; public Line[] lines; }',
     '        /// Une réplique : id = nom du fichier son (Resources/Audio/VoixOff/<id>), text = sous-titre, four = seulement à quatre joueurs.',
     '        public sealed class Line { public string id; public string text; public bool four; }', '',
     '        public static readonly Trigger[] All =', '        {']
n = 0
for t in d['declencheurs']:
    L.append('            new Trigger { id = %s, priority = %d, chance = %d, lines = new[]' % (q(t['id']), t['priorite'], t['chance']))
    L.append('            {')
    for r in t['repliques']:
        n += 1
        L.append('                new Line { id = %s, four = %s, text = %s },' % (q(r['id']), 'true' if r.get('table_de_quatre') else 'false', q(r['texte'])))
    L.append('            } },')
L += ['        };', '    }', '}', '']
open(out, 'w', encoding='utf-8').write('\n'.join(L))
print(len(d['declencheurs']), 'déclencheurs,', n, 'répliques')
