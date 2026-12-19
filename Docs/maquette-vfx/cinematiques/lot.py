# Rend toutes les versions des films, une par tablée (et par possédé pour la fusion et la fin), avec leur son.
#   python3 lot.py                  → tout (on peut l'arrêter et le relancer : ce qui est fini n'est pas refait)
#   python3 lot.py intro            → seulement les intros (ou : fusion, fin, revelation, delivrance, defaite, passage, pacte, pacte_signe, porte ; ces sept-là ne sont pas dans « tout »)
#   python3 lot.py tout serpent-crapaud-rat-hibou   → seulement cette tablée
# Sortie : lot/intro_<tablée>.mp4, lot/fusion_<tablée>_<possédé>.mp4, lot/fin_<tablée>_<possédé>.mp4
# <tablée> : ses classes dans l'ordre serpent, crapaud, rat, hibou, poisson, chien, jointes par « - ».
# Avant : python3 son_intro.py toutes ; python3 son_fusion.py ; python3 son_victoire.py porteur_devant ; python3 son_victoire.py porteur_milieu ; python3 son_revelation.py tous ; python3 son_delivrance.py tous ; python3 son_defaite.py tous ; python3 son_passage.py toutes ; python3 son_pacte.py ; python3 son_porte.py toutes
import itertools, json, os, subprocess, sys, time

ICI = os.path.dirname(os.path.abspath(__file__)); os.chdir(ICI)
TOUS = ['snake', 'toad', 'rat', 'owl', 'fish', 'dog']
CLASSE = dict(snake='serpent', toad='crapaud', rat='rat', owl='hibou', fish='poisson', dog='chien')
BASE = ['snake', 'toad', 'rat', 'owl']
SEQ = ['owl', 'snake', 'fish', 'dog', 'toad', 'rat']          # comme victoire.js : l'ordre des alliés
CARRY = ['toad', 'dog', 'owl', 'rat', 'snake', 'fish']        # qui porte la Taupe : le premier présent
CRF = os.environ.get('CRF', '34'); PRESET = os.environ.get('PRESET', 'slow')   # réglage des films du jeu. Le CRF 37 essayé le 13 déc. (« jeu trop lourd ») a été refusé par Loïc : grain du papier perdu
PASSAGES = [(2, 1), (2, 2), (2, 3), (2, 4), (2, 5), (3, 6)]   # (étage d'arrivée, lieu) : le jeu a trois étages (GrandMapRules.Floors), le dernier est Salem
SORTIE = os.path.join(ICI, 'lot'); os.makedirs(SORTIE, exist_ok=True)
JOURNAL = os.path.join(SORTIE, 'journal.txt')


def cle(party): return '-'.join(CLASSE[n] for n in TOUS if n in party)


def porteur(party, poss):
    allies = [n for n in SEQ if n != poss and n in party]; c = [n for n in CARRY if n in allies][0]
    return 'porteur_devant' if allies.index(c) == 1 else 'porteur_milieu'


def travaux(quoi='tout', seule=None):
    parties = [list(p) for p in itertools.combinations(TOUS, 4)]
    parties.sort(key=lambda p: (p != BASE, sum(n in ('fish', 'dog') for n in p)))      # les quatre héros de base d'abord, puis le Poisson ou le Chien seul, puis les deux
    out = []
    for p in parties:
        k = cle(p)
        if seule and k != seule: continue
        opt = {'party': ','.join(p)}
        if quoi in ('tout', 'intro'): out.append(('intro_%s' % k, 'intro', opt, 'out/intro_%s.wav' % k))
        if quoi == 'pacte': out.append(('pacte_%s' % k, 'pacte', opt, 'out/pacte.wav'))      # le Pacte vu par toute la table : une version par tablée (les quatre à l'aube)
        if quoi == 'porte':      # la Porte qui change de place : par tablée, la version de l'œil (possédé, pacte, case faussée) et celle de la Cloche
            out.append(('porte_%s' % k, 'porte', opt, 'out/porte_%s.wav' % k)); out.append(('porte_cloche_%s' % k, 'porte', dict(opt, cause='cloche'), 'out/porte_cloche_%s.wav' % k))
        if quoi == 'passage':      # le passage d'un étage à l'autre : une version par étage d'arrivée (étage 2 : un des cinq premiers lieux ; étage 3 : Salem)
            for etage, lieu in PASSAGES: out.append(('passage_%s_%d_%d' % (k, etage, lieu), 'passage', dict(opt, floor=etage, theme=lieu), 'out/passage_%s_%d.wav' % (k, lieu)))
        for poss in p:
            o = dict(opt, poss=poss)
            if quoi in ('tout', 'fusion'): out.append(('fusion_%s_%s' % (k, CLASSE[poss]), 'fusion', o, 'out/fusion.wav'))
            if quoi in ('tout', 'fin'): out.append(('fin_%s_%s' % (k, CLASSE[poss]), 'victoire', o, 'out/victoire_%s.wav' % porteur(p, poss)))
            if quoi == 'revelation': out.append(('revelation_%s_%s' % (k, CLASSE[poss]), 'revelation', o, 'out/revelation_%s.wav' % poss))
            if quoi == 'defaite': out.append(('defaite_%s_%s' % (k, CLASSE[poss]), 'defaite', o, 'out/defaite_w%d.wav' % sum(n in ('toad', 'rat') for n in p if n != poss)))
            if quoi == 'delivrance': out.append(('delivrance_%s_%s' % (k, CLASSE[poss]), 'delivrance', o, 'out/delivrance_%s_%s.wav' % (k, poss)))
    if quoi == 'pacte_signe' and not seule:      # le Pacte vu par celui qui signe : une version par héros (lui seul à l'image)
        for h in TOUS: out.append(('pacte_signe_%s' % CLASSE[h], 'pacte_signe', {'party': ','.join([x for x in BASE if x != h][:3] + [h]), 'poss': h}, 'out/pacte_signe_%s.wav' % h))
    return out


def note(s):
    line = time.strftime('%H:%M:%S ') + s; print(line, flush=True)
    with open(JOURNAL, 'a') as f: f.write(line + '\n')


def rendre(nom, film, opt):
    d = os.path.join(ICI, 'frames', 'lot_' + nom); subprocess.run(['rm', '-rf', d]); os.makedirs(d)
    ps = [subprocess.Popen(['node', 'rendu.js', 'video', film, d, '', '', str(p), '4', json.dumps(opt)], stdout=subprocess.PIPE, stderr=subprocess.STDOUT) for p in range(4)]
    logs = [p.communicate()[0].decode(errors='replace') for p in ps]
    err = [l for l in '\n'.join(logs).splitlines() if l.strip() and not l.startswith('images')]
    if err: note('  ' + nom + ' : ' + ' | '.join(err[:3]))
    return d, len([f for f in os.listdir(d) if f.endswith('.jpg')])


def encoder(nom, d, wav):
    tmp = os.path.join(SORTIE, nom + '.part.mp4'); fin = os.path.join(SORTIE, nom + '.mp4')
    cmd = ['ffmpeg', '-v', 'error', '-y', '-framerate', '24', '-i', os.path.join(d, '%05d.jpg'), '-i', wav,
           '-c:v', 'libx264', '-preset', PRESET, '-tune', 'animation', '-crf', CRF, '-pix_fmt', 'yuv420p', '-profile:v', 'high', '-level', '4.1', '-g', '240',
           '-c:a', 'aac', '-b:a', '128k', '-shortest', '-movflags', '+faststart', '-f', 'mp4', tmp]
    p = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    def finir():
        o = p.communicate()[0].decode(errors='replace').strip()
        if p.returncode == 0 and os.path.getsize(tmp) > 10000: os.replace(tmp, fin); note('  fait %s (%.1f Mo)' % (nom, os.path.getsize(fin) / 1e6))
        else: note('  ÉCHEC encodage %s : %s' % (nom, o[:300]))
        subprocess.run(['rm', '-rf', d])
    return finir


if __name__ == '__main__':
    quoi = sys.argv[1] if len(sys.argv) > 1 else 'tout'; seule = sys.argv[2] if len(sys.argv) > 2 else None
    jobs = [j for j in travaux(quoi, seule) if not os.path.exists(os.path.join(SORTIE, j[0] + '.mp4'))]
    for j in jobs:
        if not os.path.exists(j[3]): sys.exit('son absent : ' + j[3])
    note('lot : %d films à faire (CRF %s, %s)' % (len(jobs), CRF, PRESET))
    attente = None; t0 = time.time()
    for i, (nom, film, opt, wav) in enumerate(jobs):
        ti = time.time(); d, n = rendre(nom, film, opt); note('%d/%d %s : %d images en %.0f s' % (i + 1, len(jobs), nom, n, time.time() - ti))
        if attente: attente()                     # l'encodage du film d'avant tournait pendant le rendu de celui-ci
        attente = encoder(nom, d, wav)
    if attente: attente()
    note('lot fini en %.0f min' % ((time.time() - t0) / 60))
