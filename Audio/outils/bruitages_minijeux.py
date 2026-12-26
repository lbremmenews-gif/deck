#!/usr/bin/env python3
"""Les bruits des événements en mini-jeux (demande de Loïc du 24 déc.) : la planche qui grave une lettre, la bougie soufflée, la pierre qui racle,
le cri de la statue, la neige de la télévision, le rideau de fer, ce qui gratte à la porte ; la bande, le téléphone et sa voix, le noir, le projecteur,
le cactus en carton ; la voix d'enfant qui compte à la radio, le clavier et son alarme, le discours du Pape, la foule ; les mots à l'envers de la Chambre Rouge ; la vache et l'appareil photo du champ ;
l'anneau de pierre, l'eau et la tôle de la Porte des Étables ; le treuil, le sang qui bondit et le bocal du Machin ;
le canard, les cadenas et la colle de Seau ; le chat, la chose et le bip du Passager en Trop ; les portes, les pièges et la botte du Casse-Tête ;
la brindille, la caméra et la règle d'Au Coin du Bois ; la neige, les émissions et les chaises de la Chaîne Fantôme ;
les roues, la sonnette, les jumelles et la soupe de Pas Très Brillant ; l'orgue en os, la pierre ronde, la marée et la pancarte du Trésor du Borgne ;
la flûte de saule, les rubans, la ronde qui souffle et l'ours de Midsommeil ; le troupeau, l'enseigne, la corde, la tondeuse et la tempête de MAnon.
Mêmes outils que bruitages_foire.py (numpy seul), et espeak-ng pour les chiffres (apt-get install -y espeak-ng) : sans lui, ils sont laissés tels quels.
Usage : python3 Audio/outils/bruitages_minijeux.py Unity/Assets/_Project/Resources/Audio/Sons"""
import os, shutil, subprocess, sys, tempfile, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bruitages_foire import SR, t, env, decay, ton, bruit, filtre, glisse, pose, echo, cloche, orgue, ecrire, meta

S = {}
# l'entrée : une porte qui grince, puis trois coups de cloche d'hôtel dans le grave
grince = filtre(np.sign(np.sin(2 * np.pi * np.cumsum(38 + 26 * np.sin(2 * np.pi * 0.7 * t(1.1)) ** 2) / SR)) * (0.6 + 0.4 * np.sin(2 * np.pi * 3 * t(1.1))), 500, 2600)
S['mini_entree'] = pose(2.6, [(0.0, env(grince, 0.1, 0.3), 0.5), (0.9, cloche(196, 1.5, 0.6), 0.7), (1.25, cloche(185, 1.3, 0.6), 0.6)])
# quelqu'un crie : une syllabe de dessin animé (l'écran change la hauteur pour chacun)
S['mini_cri'] = pose(0.32, [(0.0, env(filtre(glisse(250, 390, 0.12, (1, 0.8, 0.6, 0.5, 0.3)), 250, 2600), 0.01, 0.04), 0.9), (0.11, env(filtre(glisse(400, 300, 0.18, (1, 0.8, 0.6, 0.5, 0.3)), 300, 2400), 0.01, 0.1), 0.9)])
# une lettre se grave : le bois brûle, une note juste
S['mini_lettre'] = pose(1.0, [(0.0, env(filtre(bruit(0.35, 101), 1800, 9000) * decay(0.35, 0.09)), 0.5), (0.04, cloche(659, 0.9, 0.3), 0.6), (0.14, cloche(988, 0.8, 0.28), 0.5)])
# la bougie : un souffle, puis un accord faux
S['mini_souffle'] = pose(1.3, [(0.0, env(filtre(bruit(0.6, 102), 200, 2400) * np.sin(np.pi * np.linspace(0, 1, int(0.6 * SR))) ** 2, 0.05, 0.2), 0.9), (0.35, orgue(110, 0.85, faux=0.01) + orgue(117, 0.85), 0.3)])
# de la pierre racle le tapis
racle = filtre(bruit(0.9, 103), 60, 900) * (0.55 + 0.45 * np.sign(np.sin(2 * np.pi * 11 * t(0.9) + 2 * np.sin(2 * np.pi * 2 * t(0.9)))))
S['mini_pierre'] = pose(1.0, [(0.0, env(racle, 0.06, 0.2), 1.0), (0.0, env(filtre(bruit(0.9, 104), 1200, 3200) * np.linspace(0.2, 0.5, int(0.9 * SR)), 0.1, 0.25), 0.25)])
# la statue est là
S['mini_cri_pierre'] = pose(1.8, [(0.0, env(filtre(glisse(620, 980, 0.35, (1, 0.9, 0.8, 0.6, 0.4)) + glisse(655, 1040, 0.35, (1, 0.8, 0.6)), 300, 7000), 0.005, 0.05), 0.5),
                                  (0.33, env(filtre(glisse(980, 420, 1.2, (1, 0.9, 0.7, 0.5)) + glisse(1040, 450, 1.2, (1, 0.8, 0.6)), 250, 6000) * decay(1.2, 0.5), 0.005, 0.3), 0.5),
                                  (0.0, env(glisse(90, 38, 1.2) * decay(1.2, 0.4)), 1.0), (0.0, env(filtre(bruit(0.2, 105), 100, 6000) * decay(0.2, 0.05)), 0.8)])
# la télévision : un souffle de neige
S['mini_neige'] = env(filtre(bruit(0.45, 106), 900, 9000) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 23 * t(0.45)))) * decay(0.45, 0.2), 0.003, 0.1)
# le rideau de fer : des lames qui défilent, un choc
S['mini_rideau'] = pose(0.8, [(k * 0.035, env(filtre(bruit(0.05, 110 + k), 500, 5000) * decay(0.05, 0.012)), 0.5 + 0.03 * k) for k in range(9)]
                             + [(0.33, env(glisse(130, 55, 0.3) * decay(0.3, 0.09)), 1.0), (0.33, env(filtre(bruit(0.2, 120), 300, 4000) * decay(0.2, 0.04)), 0.7), (0.33, ton(410, 0.4, 0.09, (1, 0.7, 0.5)), 0.2)])
# des ongles sur du bois
S['mini_gratte'] = pose(1.1, [(d + k * 0.018, env(filtre(bruit(0.09, 130 + k + int(d * 50)), 1200, 6500) * decay(0.09, 0.03), 0.004, 0.03), 0.6) for d in (0.0, 0.34, 0.62) for k in range(6)])
# la lampe : un déclic, un sifflement qui monte
S['mini_flash'] = pose(0.9, [(0.0, env(filtre(bruit(0.04, 140), 1000, 9000) * decay(0.04, 0.008)), 1.0), (0.03, env(glisse(2400, 5200, 0.8) * decay(0.8, 0.35), 0.02, 0.2), 0.16)])

# ---- lot 2 : la Cassette Maudite, l'Effet Mandela, Zone 51
# la bande démarre : la trappe avale la cassette, deux déclics, le moteur prend sa vitesse
S['mini_bande'] = pose(1.5, [(0.0, env(filtre(bruit(0.12, 201), 200, 2600) * decay(0.12, 0.03)), 0.8), (0.16, env(filtre(bruit(0.05, 202), 800, 6000) * decay(0.05, 0.01)), 0.9), (0.3, env(filtre(bruit(0.05, 203), 500, 5000) * decay(0.05, 0.012)), 1.0),
                             (0.34, env(glisse(60, 118, 1.1, (1, 0.6, 0.45, 0.3)), 0.15, 0.4), 0.35), (0.34, env(filtre(bruit(1.1, 204), 2500, 9000) * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * t(1.1))), 0.2, 0.4), 0.14)])
# une image saute à la suivante
S['mini_saut'] = pose(0.35, [(0.0, env(filtre(bruit(0.16, 205), 1200, 9500) * decay(0.16, 0.05)), 0.7), (0.0, env(glisse(880, 160, 0.14, (1, 0.5)) * decay(0.14, 0.05)), 0.35), (0.12, env(filtre(bruit(0.2, 206), 3000, 9500) * decay(0.2, 0.06)), 0.3)])
# le téléphone : un marteau entre deux timbres, une vieille sonnerie de bakélite
timbre = sum(a * ton(f, 0.95, 0.5, (1, 0.35)) for f, a in ((1180, 1.0), (1415, 0.9), (2790, 0.35), (3320, 0.3)))
S['mini_telephone'] = env(timbre * (0.35 + 0.65 * np.abs(np.sin(2 * np.pi * 11.5 * t(0.95)))) + 0.25 * filtre(bruit(0.95, 207), 2500, 8000) * (np.sin(2 * np.pi * 23 * t(0.95)) > 0.6), 0.005, 0.18)
# on décroche : le combiné, le fourreau, puis le souffle de la ligne
S['mini_decroche'] = pose(0.8, [(0.0, env(filtre(bruit(0.07, 208), 400, 4200) * decay(0.07, 0.018)), 1.0), (0.09, env(filtre(bruit(0.06, 209), 700, 6000) * decay(0.06, 0.014)), 0.8), (0.14, env(filtre(bruit(0.6, 210), 300, 3000), 0.1, 0.3), 0.16)])
# la voix au bout du fil : elle parle, mais ce ne sont pas des mots (deux formants qui changent de voyelle, un souffle, la ligne)
def voix(d, f0, graine):
    n = int(d * SR); r = np.random.default_rng(graine); k = 7; out = np.zeros(n)
    hauteur = f0 * (1 + 0.05 * np.interp(np.linspace(0, k, n), np.arange(k + 1), r.uniform(-1, 1, k + 1)) - 0.12 * np.linspace(0, 1, n)); ph = 2 * np.pi * np.cumsum(hauteur) / SR
    src = sum(np.sin(h * ph) / h for h in range(1, 22)) + 0.35 * bruit(d, graine + 1)
    for i in range(k):
        a, b = int(i * n / k), int((i + 1) * n / k); lo = 0 if i == 0 else int(0.012 * SR); seg = src[max(0, a - lo):b]; f1, f2 = [(310, 2100), (640, 1150), (430, 800), (520, 1750), (300, 900), (720, 1300)][r.integers(6)]
        v = filtre(seg, f1 * 0.8, f1 * 1.25) + 0.7 * filtre(seg, f2 * 0.88, f2 * 1.14); m = len(v); e = np.minimum(1, np.minimum(np.arange(m) / (0.03 * SR), (m - np.arange(m)) / (0.05 * SR))); out[max(0, a - lo):b] += v * e * (0.5 if r.random() < 0.2 else 1)
    return out / max(1e-6, np.abs(out).max())
S['mini_voix'] = env(echo(filtre(voix(1.5, 92, 211), 300, 3200), 0.13, 3, 0.35)[:int(1.9 * SR)], 0.03, 0.4)
# le noir : l'interrupteur, et tout ce qui ronronnait s'arrête
S['mini_noir'] = pose(1.4, [(0.0, env(filtre(bruit(0.05, 220), 500, 7000) * decay(0.05, 0.01)), 1.0), (0.02, env(glisse(180, 34, 1.2, (1, 0.6, 0.4, 0.2)) * decay(1.2, 0.5)), 0.8)])
# la lumière revient en tremblant : trois claquements de néon, un ronflement
S['mini_lumiere'] = pose(0.9, [(x, env(filtre(bruit(0.05, 221 + i), 1500, 9500) * decay(0.05, 0.012)), 0.8) for i, x in enumerate((0.0, 0.09, 0.22))] + [(0.22, env(ton(100, 0.6, 0.5, (1, 0.8, 0.6, 0.5, 0.4, 0.3)), 0.02, 0.4), 0.22), (0.22, cloche(1320, 0.5, 0.2), 0.2)])
# le projecteur : un contacteur, un transformateur, un moteur qui tourne
S['mini_projecteur'] = pose(1.7, [(0.0, env(glisse(120, 50, 0.22) * decay(0.22, 0.07)), 1.0), (0.0, env(filtre(bruit(0.14, 230), 300, 5200) * decay(0.14, 0.03)), 0.9), (0.05, env(ton(100, 1.6, 1.5, (1, 0.7, 0.8, 0.3, 0.4)), 0.02, 0.5), 0.3), (0.05, env(glisse(210, 330, 1.6, (1, 0.4)), 0.3, 0.5), 0.12)])
# pris dans la lumière : deux coups de sirène
S['mini_sirene'] = pose(1.1, [(x, env(glisse(430, 760, 0.26, (1, 0.7, 0.5, 0.35)), 0.02, 0.03), 0.55) for x in (0.0, 0.5)] + [(x + 0.26, env(glisse(760, 430, 0.22, (1, 0.7, 0.5, 0.35)), 0.01, 0.05), 0.5) for x in (0.0, 0.5)])
# le guetteur voit bouger le garde : une corde pincée, sèche, à l'oreille
S['mini_alerte'] = pose(0.6, [(0.0, env(glisse(520, 780, 0.09, (1, 0.6, 0.4))), 0.8), (0.1, env(ton(1040, 0.4, 0.12, (1, 0.5, 0.3)) + ton(1100, 0.4, 0.12, (1, 0.5)), 0.003, 0.15), 0.6)])
# le cactus en carton se plante ; un pas dans le sable
S['mini_cactus'] = pose(0.4, [(0.0, env(filtre(bruit(0.09, 240), 250, 1900) * decay(0.09, 0.03)), 1.0), (0.03, env(glisse(240, 130, 0.12, (1, 0.5)) * decay(0.12, 0.04)), 0.7), (0.1, env(ton(180, 0.25, 0.07, (1, 0.6, 0.2)) * (1 + 0.6 * np.sin(2 * np.pi * 17 * t(0.25)))), 0.35)])
S['mini_pas'] = pose(0.16, [(0.0, env(filtre(bruit(0.12, 241), 500, 3800) * decay(0.12, 0.03), 0.004, 0.03), 0.8), (0.0, env(glisse(120, 70, 0.08) * decay(0.08, 0.02)), 0.6)])

# ---- lot 3 : la Radio des Nombres, le Direct du Pape Reptilien
# la boîte à musique de l'indicatif : huit notes à elle, la dernière fausse
S['mini_boite'] = pose(3.4, [(k * 0.31 + (0.12 if k == 7 else 0), cloche(f, 1.1, 0.34) + 0.25 * env(filtre(bruit(1.1, 301 + k), 3000, 9000) * decay(1.1, 0.01)), 0.5) for k, f in enumerate((1175, 1397, 1760, 1568, 1397, 1047, 1175, 1109))])
# entre les stations : le souffle, des craquements, un sifflet qui glisse
S['mini_souffle_radio'] = pose(1.15, [(0.0, env(filtre(bruit(1.15, 310), 500, 5200) * (0.75 + 0.25 * np.sin(2 * np.pi * 3.3 * t(1.15))), 0.12, 0.25), 0.55), (0.0, env(glisse(1900, 700, 1.1), 0.2, 0.4), 0.07)] + [(x, env(filtre(bruit(0.03, 311 + i), 900, 8000) * decay(0.03, 0.006)), 0.8) for i, x in enumerate((0.13, 0.34, 0.39, 0.77))])
# une touche du clavier, puis l'alarme quand elle est fausse
S['mini_touche'] = pose(0.3, [(0.0, env(filtre(bruit(0.05, 320), 700, 6500) * decay(0.05, 0.01)), 1.0), (0.0, env(glisse(210, 90, 0.08) * decay(0.08, 0.03)), 0.8), (0.1, env(filtre(bruit(0.04, 321), 1200, 7000) * decay(0.04, 0.008)), 0.5), (0.02, ton(1480, 0.2, 0.05), 0.25)])
S['mini_alarme'] = pose(1.2, [(x, env(ton(f, 0.27, None, (1, 0.8, 0.7, 0.5, 0.4, 0.3)), 0.01, 0.04), 0.5) for x, f in ((0.0, 466), (0.28, 370), (0.56, 466), (0.84, 370))])
# le crayon note un chiffre
S['mini_crayon'] = pose(0.5, [(x, env(filtre(bruit(d, 330 + i), 1800, 7500) * (0.6 + 0.4 * np.sin(2 * np.pi * 31 * t(d))), 0.02, 0.04), 0.7) for i, (x, d) in enumerate(((0.0, 0.14), (0.17, 0.1), (0.3, 0.17)))])
# la porte du bunker : un verrou, le volant qui tourne, le battant qui grince, un souffle
S['mini_porte_forte'] = pose(2.6, [(0.0, env(glisse(110, 42, 0.4) * decay(0.4, 0.12)), 1.0), (0.0, env(filtre(bruit(0.12, 340), 300, 4500) * decay(0.12, 0.03)), 0.8)] + [(0.35 + 0.13 * k, env(filtre(bruit(0.05, 341 + k), 800, 5200) * decay(0.05, 0.012)), 0.55) for k in range(6)]
                                  + [(1.2, env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(46 + 18 * np.sin(2 * np.pi * 0.6 * t(1.2))) / SR)), 250, 1900), 0.2, 0.4), 0.35), (1.2, env(filtre(bruit(1.3, 349), 80, 700), 0.3, 0.6), 0.5)])
# la caméra refait le point : le même bruit quand la peau glisse et quand il ne se passe rien, il ne trahit rien
S['mini_point'] = pose(0.4, [(0.0, env(glisse(1300, 1750, 0.11, (1, 0.5, 0.3)), 0.01, 0.03), 0.4), (0.15, env(glisse(1700, 1450, 0.09, (1, 0.5, 0.3)), 0.01, 0.03), 0.35), (0.27, env(filtre(bruit(0.03, 350), 1500, 8000) * decay(0.03, 0.006)), 0.6)])
# le gros bouton rouge
S['mini_gros_bouton'] = pose(0.5, [(0.0, env(glisse(150, 48, 0.2) * decay(0.2, 0.07)), 1.0), (0.0, env(filtre(bruit(0.05, 351), 400, 5000) * decay(0.05, 0.012)), 0.8), (0.05, env(ton(120, 0.4, 0.14, (1, 0.8, 0.6, 0.5, 0.3))), 0.35)])
# la photo part à l'antenne : l'obturateur, le moteur
S['mini_photo'] = pose(0.8, [(0.0, env(filtre(bruit(0.04, 352), 1000, 9500) * decay(0.04, 0.008)), 1.0), (0.08, env(filtre(bruit(0.05, 353), 700, 7000) * decay(0.05, 0.012)), 0.9), (0.14, env(glisse(300, 620, 0.5, (1, 0.6, 0.5, 0.3)) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 38 * t(0.5)))), 0.02, 0.1), 0.25)])
# une langue de lézard : un sifflement qui tremble
S['mini_mue'] = pose(0.9, [(0.0, env(filtre(bruit(0.85, 354), 3500, 10500) * (0.55 + 0.45 * np.sin(2 * np.pi * 19 * t(0.85))), 0.08, 0.35), 0.8), (0.0, env(filtre(bruit(0.2, 355), 1200, 3000) * decay(0.2, 0.06)), 0.3)])
# la foule sur la place : trente gorges, une seule voyelle ; elle s'étonne, ou elle hue
def foule(d, f0, f1, formants, graine, n=30):
    r = np.random.default_rng(graine); out = np.zeros(int((d + 0.35) * SR))
    for _ in range(n):
        k = r.uniform(0.75, 1.9); dd = d * r.uniform(0.75, 1.0); x = env(glisse(f0 * k, f1 * k * r.uniform(0.94, 1.06), dd, (1, 0.8, 0.7, 0.6, 0.5, 0.4, 0.3)) * (1 + 0.1 * np.sin(2 * np.pi * r.uniform(4, 7) * t(dd))), 0.08, 0.25); a = int(r.uniform(0, 0.3) * SR); out[a:a + len(x)] += x * r.uniform(0.4, 1)
    out += 0.8 * bruit(d + 0.35, graine + 1)[:len(out)] * np.hanning(len(out)); return sum(g * filtre(out, lo, hi) for lo, hi, g in formants)
S['mini_foule_oh'] = env(echo(foule(0.9, 150, 128, ((350, 620, 1.0), (760, 1050, 0.7), (2300, 2700, 0.12)), 360), 0.11, 2, 0.35), 0.03, 0.4)
S['mini_foule_hou'] = env(echo(foule(1.5, 165, 112, ((250, 420, 1.0), (620, 860, 0.5), (2100, 2500, 0.06)), 362), 0.13, 2, 0.35), 0.06, 0.5)
# le discours, dans les haut-parleurs de la place : on reconnaît le ton, pas les mots
S['mini_discours'] = env(echo(filtre(voix(2.3, 104, 364), 250, 2600), 0.21, 3, 0.45)[:int(3.0 * SR)], 0.05, 0.6)

# la voix d'enfant qui récite les chiffres, dans la langue du joueur : espeak-ng, poussé vers l'aigu, passé dans un vieux haut-parleur
CHIFFRES = {'fr': 'un deux trois quatre cinq six sept huit neuf', 'en': 'one two three four five six seven eight nine', 'es': 'uno dos tres cuatro cinco seis siete ocho nueve', 'it': 'uno due tre quattro cinque sei sette otto nove',
            'de': 'eins zwei drei vier fünf sechs sieben acht neun', 'ru': 'один два три четыре пять шесть семь восемь девять', 'zh': '一 二 三 四 五 六 七 八 九'}
def chiffre(mot, langue, graine):
    with tempfile.TemporaryDirectory() as d:
        f = os.path.join(d, 'x.wav'); subprocess.run(['espeak-ng', '-v', {'zh': 'cmn', 'en': 'en-us'}.get(langue, langue) + '+f4', '-p', '88', '-s', '118', '-w', f, mot], check=True)
        with wave.open(f) as w: sr = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float64) / 32768
    fort = np.nonzero(np.abs(x) > 0.02)[0]; x = x[max(0, fort[0] - 200):fort[-1] + 600]; n = int(len(x) / sr / 1.2 * SR)   # lu 1,2 fois plus vite : une petite gorge
    x = np.interp(np.arange(n) * 1.2 * sr / SR, np.arange(len(x)), x); d = n / SR + 0.32; x = filtre(np.tanh(3 * x / max(1e-6, np.abs(x).max())), 420, 3400)
    return pose(d, [(0.06, env(x, 0.004, 0.03), 0.9), (0.0, env(filtre(bruit(d, graine), 700, 5000), 0.03, 0.15), 0.05), (0.0, env(filtre(bruit(0.03, graine + 1), 900, 7000) * decay(0.03, 0.006)), 0.35)])
if shutil.which('espeak-ng'):
    for i, (l, mots) in enumerate(CHIFFRES.items()):
        for k, mot in enumerate(mots.split()): S['mini_chiffre_%d%s' % (k + 1, '' if l == 'fr' else '_' + l)] = chiffre(mot, l, 400 + 20 * i + k)

# ---- lot 4 : la Chambre Rouge
# la lumière vacille : l'arc électrique, le ronflement qui s'éteint puis revient
S['mini_chambre_vacille'] = pose(1.3, [(x, env(filtre(bruit(d, 501 + i), 1400, 9000) * (np.sin(2 * np.pi * 50 * t(d)) > -0.2) * decay(d, d * 0.5)), 0.6) for i, (x, d) in enumerate(((0.0, 0.16), (0.2, 0.07), (0.86, 0.12)))]
                                    + [(0.0, env(glisse(104, 60, 0.4, (1, 0.7, 0.6, 0.4, 0.4, 0.3)), 0.01, 0.2), 0.4), (0.84, env(glisse(58, 100, 0.42, (1, 0.7, 0.6, 0.4, 0.4, 0.3)), 0.1, 0.15), 0.4)])
# un double s'assoit : une cymbale à l'envers, le cuir qui grince, une note de contrebasse trop basse
S['mini_chambre_double'] = pose(2.0, [(0.0, env((filtre(bruit(0.75, 505), 2500, 11000) * decay(0.75, 0.22))[::-1], 0.01, 0.01), 0.55), (0.76, env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(70 + 60 * np.sin(2 * np.pi * 1.6 * t(0.4)) ** 2) / SR)), 350, 1900) * decay(0.4, 0.2), 0.02, 0.1), 0.3),
                                      (0.76, env(glisse(74, 65.4, 1.2, (1, 0.7, 0.45, 0.25, 0.12)) * decay(1.2, 0.5), 0.004, 0.2), 1.0), (0.76, env(filtre(bruit(0.1, 506), 80, 900) * decay(0.1, 0.03)), 0.7)])
# le rideau avance d'un pli : les anneaux sur la tringle, le velours
S['mini_chambre_rideau'] = pose(0.75, [(0.03 + 0.05 * k + 0.012 * (k % 3), env(ton(2100 + 340 * (k % 4), 0.16, 0.035, (1, 0.6, 0.3))), 0.22) for k in range(9)] + [(0.0, env(filtre(bruit(0.7, 508), 250, 3200) * np.sin(np.pi * np.linspace(0, 1, int(0.7 * SR))) ** 1.5, 0.05, 0.2), 0.6)])
# un mot juste, un mot faux : deux lames de vibraphone ; la seconde fois, le même accord part à l'envers
def lame(f, n, tau): return env((ton(f, n, tau, (1, 0.0, 0.0, 0.28)) + 0.12 * ton(f * 10, n, tau * 0.12)) * (0.8 + 0.2 * np.sin(2 * np.pi * 5.2 * t(n))), 0.003, 0.1)
S['mini_chambre_juste'] = pose(1.2, [(0.0, lame(587.3, 1.1, 0.5), 0.6), (0.09, lame(880.0, 1.1, 0.5), 0.6), (0.18, lame(1174.7, 1.0, 0.45), 0.45)])
S['mini_chambre_faux'] = pose(1.3, [(0.0, (lame(277.2, 0.8, 0.3) + lame(293.7, 0.8, 0.3) + lame(415.3, 0.8, 0.3))[::-1], 0.6), (0.8, env(glisse(110, 58, 0.45, (1, 0.6, 0.3)) * decay(0.45, 0.15)), 0.8)])
# la main touche une chose que personne n'a dite : elle s'engourdit
S['mini_chambre_crampe'] = env(filtre(bruit(0.4, 510), 300, 2600) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 31 * t(0.4)))) * decay(0.4, 0.14), 0.004, 0.1)
# le rideau s'ouvre pour de bon : une longue glissade d'anneaux, le vent dans les sapins, une chouette
S['mini_chambre_ouvre'] = pose(3.6, [(0.05 * k + 0.0009 * k * k, env(ton(1900 + 410 * (k % 5), 0.18, 0.04, (1, 0.6, 0.3))), 0.2) for k in range(24)] + [(0.0, env(filtre(bruit(1.5, 512), 250, 3000) * np.sin(np.pi * np.linspace(0, 1, int(1.5 * SR))) ** 1.2, 0.1, 0.4), 0.6),
                                     (0.9, env(filtre(bruit(2.6, 513), 180, 1100) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.55 * t(2.6))), 0.6, 0.9), 0.5)] + [(x, env(glisse(f, f * 0.94, d, (1, 0.12)) * (1 + 0.05 * np.sin(2 * np.pi * 7 * t(d))), 0.05, 0.12), 0.35) for x, f, d in ((1.7, 392, 0.26), (2.05, 392, 0.16), (2.27, 392, 0.55))])

# les huit mots, dits à l'envers dans la langue du joueur : la voix est réverbérée d'abord, puis la bande est retournée (l'écho arrive avant le mot)
CHOSES = {'fr': 'la lampe|le café|la tarte|la bûche|le disque|la chouette|la bague|le miroir', 'en': 'the lamp|the coffee|the pie|the log|the record|the barn owl|the ring|the mirror',
          'es': 'la lámpara|el café|la tarta|el tronco|el disco|la lechuza|el anillo|el espejo', 'it': 'la lampada|il caffè|la torta|il tronco|il disco|la civetta|l\'anello|lo specchio',
          'de': 'die Lampe|der Kaffee|der Kuchen|der Baumstamm|die Platte|der Uhu|der Ring|der Spiegel', 'ru': 'лампа|кофе|пирог|бревно|пластинка|филин|кольцо|зеркало', 'zh': '台灯|咖啡|樱桃派|木头|唱片|标本|戒指|镜子'}
def envers(mot, langue, graine):
    with tempfile.TemporaryDirectory() as d:
        f = os.path.join(d, 'x.wav'); subprocess.run(['espeak-ng', '-v', {'zh': 'cmn', 'en': 'en-us'}.get(langue, langue) + '+m3', '-p', '30', '-s', '112', '-w', f, mot], check=True)
        with wave.open(f) as w: sr = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float64) / 32768
    fort = np.nonzero(np.abs(x) > 0.02)[0]; x = x[max(0, fort[0] - 200):fort[-1] + 800]; n = int(len(x) / sr * SR); x = np.interp(np.arange(n) * sr / SR, np.arange(len(x)), x)
    x = filtre(np.tanh(2.2 * x / max(1e-6, np.abs(x).max())), 90, 5200); q = 0.6; salle = filtre(bruit(q, graine), 200, 3800) * decay(q, 0.16); salle /= np.sqrt(np.sum(salle ** 2)); m = len(x) + len(salle)
    y = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(salle, m), m); y = 0.55 * y / max(1e-6, np.abs(y).max()); y[:len(x)] += 0.8 * x / max(1e-6, np.abs(x).max()); y = y[:int(len(x) + 0.42 * SR)]
    return env(y[::-1], 0.12, 0.05)
if shutil.which('espeak-ng'):
    for i, (l, mots) in enumerate(CHOSES.items()):
        for k, mot in enumerate(mots.split('|')): S['mini_envers_%d%s' % (k, '' if l == 'fr' else '_' + l)] = envers(mot, l, 600 + 20 * i + k)

# ---- lot 5 : Aux Frontières du Champ
# une vache : la bouche fermée, puis ouverte, puis elle se lasse
def meuh(d, f0, graine):
    n = int(d * SR); u = np.linspace(0, 1, n); f = f0 * np.interp(u, [0, 0.16, 0.5, 0.82, 1], [0.84, 1.0, 1.08, 0.94, 0.7]) * (1 + 0.012 * np.sin(2 * np.pi * 6.3 * t(d)[:n]) * u); ph = 2 * np.pi * np.cumsum(f) / SR
    src = sum(np.sin(h * ph) / h ** 0.8 for h in range(1, 26)) + 0.22 * bruit(d, graine)[:n]; ouvre = np.interp(u, [0, 0.14, 0.34, 0.75, 1], [0, 0.05, 1, 0.8, 0])
    return env(np.tanh(0.5 * (1.1 * filtre(src, 90, 420) + ouvre * (0.9 * filtre(src, 430, 820) + 0.5 * filtre(src, 900, 1500) + 0.16 * filtre(src, 2200, 3000)))), 0.09, 0.28)
S['mini_champ_meuh'] = env(echo(meuh(1.25, 128, 701), 0.17, 2, 0.22), 0.02, 0.3)
# quelque chose écarte le blé
S['mini_champ_froisse'] = pose(0.75, [(0.05 * k + 0.016 * (k * 7 % 5), env(filtre(bruit(0.12, 710 + k), 2200 + 260 * (k % 4), 9500) * decay(0.12, 0.035), 0.012, 0.05), 0.35 + 0.25 * np.sin(np.pi * k / 11)) for k in range(12)])
# la photo sort : le moteur, le papier qui glisse, le claquement
S['mini_champ_polaroid'] = pose(0.95, [(0.0, env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(np.interp(t(0.62), [0, 0.1, 0.62], [70, 128, 118])) / SR)) * (0.7 + 0.3 * np.sin(2 * np.pi * 31 * t(0.62))), 240, 3400), 0.02, 0.05), 0.4), (0.08, env(filtre(bruit(0.52, 731), 2600, 9000) * np.linspace(0.3, 0.8, int(0.52 * SR)), 0.05, 0.08), 0.2), (0.62, env(filtre(bruit(0.05, 732), 700, 7000) * decay(0.05, 0.01)), 0.9), (0.66, ton(880, 0.2, 0.04, (1, 0.4)), 0.15)])
# le flash est rechargé : le sifflement qui monte, un petit timbre
S['mini_champ_prete'] = pose(0.7, [(0.0, env(glisse(2600, 6400, 0.42) * np.linspace(0.2, 1, int(0.42 * SR)), 0.05, 0.03), 0.1), (0.42, ton(1568, 0.26, 0.09, (1, 0.3)), 0.4)])
# on se passe l'appareil : la courroie qui siffle, la main qui l'attrape, un hibou qui n'est pas dans le jeu
S['mini_champ_echange'] = pose(1.5, [(0.0, env(filtre(bruit(0.42, 741), 500, 4200) * np.sin(np.pi * np.linspace(0, 1, int(0.42 * SR))) ** 2, 0.05, 0.1), 0.7), (0.4, env(filtre(bruit(0.09, 742), 200, 3000) * decay(0.09, 0.02)), 1.0), (0.41, ton(196, 0.16, 0.04, (1, 0.5, 0.3)), 0.5)] + [(x, env(glisse(f, f * 0.93, d, (1, 0.14)), 0.05, 0.1), 0.35) for x, f, d in ((0.72, 349, 0.2), (1.0, 349, 0.38))])

# ---- lot 6 : la Porte des Étables
# l'anneau de pierre tourne : un roulement sourd, des grains, un cran
S['mini_etables_tourne'] = pose(0.62, [(0.0, env(filtre(bruit(0.6, 801), 45, 420) * (0.62 + 0.38 * np.sin(2 * np.pi * 12.5 * t(0.6))), 0.09, 0.22), 1.0), (0.0, env(filtre(bruit(0.6, 802), 900, 3600) * (0.4 + 0.6 * np.abs(np.sin(2 * np.pi * 21 * t(0.6)))), 0.1, 0.25), 0.13), (0.2, env(ton(74, 0.32, 0.09, (1, 0.6, 0.3))), 0.5)])
# la mâchoire du haut se referme : un vérin, deux déclics
S['mini_etables_machoire'] = pose(0.62, [(0.0, env(glisse(210, 340, 0.4, (1, 0.7, 0.5, 0.4, 0.3)) * (0.7 + 0.3 * np.sin(2 * np.pi * 43 * t(0.4))), 0.03, 0.06), 0.2), (0.0, env(filtre(bruit(0.42, 805), 1500, 5200), 0.06, 0.12), 0.18), (0.38, env(filtre(bruit(0.05, 806), 700, 6200) * decay(0.05, 0.011)), 0.8), (0.47, env(filtre(bruit(0.05, 807), 500, 5200) * decay(0.05, 0.012)), 0.9)])
# un signe est engagé : le poids de la pierre, le métal qui sonne, la vapeur
S['mini_etables_clac'] = pose(1.3, [(0.0, env(glisse(128, 40, 0.6) * decay(0.6, 0.17)), 1.0), (0.0, env(filtre(bruit(0.12, 810), 250, 6200) * decay(0.12, 0.022)), 0.95), (0.012, sum(g * ton(f, 1.0, q, (1, 0.25)) for f, q, g in ((311, 0.24, 1.0), (468, 0.17, 0.7), (741, 0.12, 0.5), (1187, 0.07, 0.3))), 0.3), (0.12, env(filtre(bruit(0.9, 811), 3200, 10500) * decay(0.9, 0.26), 0.02, 0.3), 0.2)])
# un signe faux : le courant tombe
S['mini_etables_rate'] = pose(1.2, [(0.0, env(ton(92, 0.42, None, (1, 0.9, 0.8, 0.7, 0.6, 0.5)), 0.004, 0.06), 0.5), (0.0, env(filtre(bruit(0.1, 815), 200, 4200) * decay(0.1, 0.03)), 0.7), (0.38, env(glisse(310, 42, 0.75, (1, 0.6, 0.4, 0.25)) * decay(0.75, 0.34), 0.004, 0.2), 0.75)])
# trop tard : une horloge avale sa dernière seconde
S['mini_etables_tard'] = pose(1.0, [(0.0, env(filtre(bruit(0.04, 818), 1200, 7000) * decay(0.04, 0.008)), 0.8), (0.14, env(glisse(262, 196, 0.35, (1, 0.7, 0.5, 0.3)), 0.01, 0.08), 0.42), (0.46, env(glisse(208, 139, 0.5, (1, 0.7, 0.5, 0.3)) * decay(0.5, 0.25), 0.01, 0.12), 0.46)])
# la tablette change de main : la pierre glisse, puis se pose
S['mini_etables_tablette'] = pose(0.7, [(0.0, env(filtre(bruit(0.32, 820), 500, 3600) * (0.6 + 0.4 * np.sin(2 * np.pi * 27 * t(0.32))), 0.03, 0.08), 0.5), (0.3, env(glisse(190, 82, 0.2) * decay(0.2, 0.055)), 1.0), (0.3, env(filtre(bruit(0.1, 821), 300, 3000) * decay(0.1, 0.02)), 0.8), (0.42, env(filtre(bruit(0.06, 822), 400, 2600) * decay(0.06, 0.014)), 0.4)])
# les gyrophares s'allument : deux coups de corne de sous-sol
S['mini_etables_alarme'] = pose(1.5, [(x, env(filtre(glisse(f * 0.93, f, 0.5, (1, 0.9, 0.8, 0.7, 0.6, 0.5, 0.4)), 180, 1900), 0.03, 0.09), 0.5) for x, f in ((0.0, 233), (0.62, 233))])
# la vague : l'eau se retire, puis la porte la recrache ; des bulles longtemps après
_v = np.random.default_rng(830)
S['mini_etables_vague'] = pose(3.4, [(0.0, env((filtre(bruit(0.34, 831), 300, 4200) * decay(0.34, 0.12))[::-1], 0.01, 0.01), 0.6), (0.33, env(glisse(96, 27, 1.4) * decay(1.4, 0.42)), 1.0), (0.33, env(filtre(bruit(1.9, 832), 90, 1500) * decay(1.9, 0.5), 0.01, 0.4), 0.95), (0.33, env(filtre(bruit(2.4, 833), 1800, 10500) * decay(2.4, 0.46), 0.015, 0.5), 0.55)]
                                 + [(0.6 + 2.3 * _v.random() ** 0.8, env(glisse(fr, fr * _v.uniform(1.5, 2.3), 0.07) * decay(0.07, 0.022), 0.002, 0.02), 0.22) for fr in _v.uniform(260, 900, 34)])
# quelqu'un saute dedans
S['mini_etables_goutte'] = pose(0.8, [(0.0, env(glisse(240, 820, 0.13) * decay(0.13, 0.06), 0.004, 0.03), 1.0), (0.02, env(filtre(bruit(0.5, 840), 900, 7800) * decay(0.5, 0.11), 0.01, 0.2), 0.45), (0.16, env(glisse(420, 980, 0.07) * decay(0.07, 0.03), 0.003, 0.02), 0.45), (0.27, env(glisse(560, 1240, 0.05) * decay(0.05, 0.02), 0.003, 0.02), 0.28)])
# la machine à laver : le tambour qui cogne, l'eau, puis la petite cloche
S['mini_etables_lessive'] = pose(3.3, [(0.27 * k, env(glisse(92, 50, 0.2) * decay(0.2, 0.07)), 0.75 if k % 2 else 1.0) for k in range(10)] + [(0.0, env(ton(50, 2.8, None, (1, 0.8, 0.5, 0.35, 0.2)) * (0.75 + 0.25 * np.sin(2 * np.pi * 3.7 * t(2.8))), 0.25, 0.5), 0.3), (0.0, env(filtre(bruit(2.8, 850), 350, 2600) * (0.45 + 0.55 * np.sin(2 * np.pi * 1.85 * t(2.8)) ** 2), 0.2, 0.5), 0.4), (2.72, cloche(1568, 0.55, 0.22), 0.55)])
# l'iris : les lames glissent l'une sur l'autre, et se rejoignent
S['mini_etables_iris'] = pose(1.5, [(0.0, env(filtre(bruit(0.44, 860), 1200, 8200) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 34 * t(0.44)))) * np.linspace(0.4, 1, int(0.44 * SR)), 0.03, 0.03), 0.6), (0.0, env(glisse(520, 1500, 0.44, (1, 0.6, 0.5)), 0.05, 0.03), 0.16), (0.43, env(filtre(bruit(0.14, 861), 250, 6800) * decay(0.14, 0.028)), 1.0), (0.43, env(glisse(140, 52, 0.4) * decay(0.4, 0.12)), 0.9), (0.44, sum(g * ton(f, 1.0, q, (1,)) for f, q, g in ((392, 0.3, 1.0), (623, 0.22, 0.8), (1003, 0.15, 0.6), (1571, 0.1, 0.4))), 0.26)])
# bong : une tête contre la tôle
S['mini_etables_bong'] = pose(1.5, [(0.0, env(filtre(bruit(0.05, 870), 200, 3600) * decay(0.05, 0.01)), 0.7), (0.0, sum(g * ton(f, 1.4, q, (1,)) for f, q, g in ((98, 0.55, 1.0), (167, 0.42, 0.75), (251, 0.33, 0.55), (384, 0.22, 0.4), (559, 0.14, 0.25))) * (1 + 0.35 * np.sin(2 * np.pi * 7.5 * t(1.4)) * decay(1.4, 0.4)), 0.62), (0.0, env(glisse(150, 70, 0.14) * decay(0.14, 0.05)), 0.8)])

# ---- lot 7 : le Machin (la station du mur de glace)
# le treuil : la chaîne passe cran par cran, puis le bloc pend
S['mini_machin_treuil'] = pose(1.25, [(0.055 * k, env(filtre(bruit(0.05, 900 + k), 900, 7200) * decay(0.05, 0.007), 0.001, 0.01) + 0.35 * ton(1180 + 60 * (k % 3), 0.05, 0.014, (1, 0.5)), 0.42 + 0.02 * k) for k in range(15)]
                                  + [(0.0, env(glisse(74, 58, 0.85, (1, 0.6, 0.4)) * (0.7 + 0.3 * np.sin(2 * np.pi * 18 * t(0.85))), 0.05, 0.1), 0.35), (0.84, env(glisse(120, 54, 0.32) * decay(0.32, 0.09)), 0.9), (0.86, env(filtre(glisse(900, 640, 0.3, (1, 0.7, 0.4)) * (0.5 + 0.5 * np.sin(2 * np.pi * 37 * t(0.3))), 500, 4200), 0.03, 0.15), 0.12)])
# un bout de papier qu'on arrache et qu'on plaque sur la table
S['mini_machin_papier'] = pose(0.36, [(0.0, env(filtre(bruit(0.16, 920), 2200, 10500) * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 44 * t(0.16)))) * np.linspace(0.3, 1, int(0.16 * SR)), 0.01, 0.02), 0.6), (0.17, env(filtre(bruit(0.1, 921), 300, 3200) * decay(0.1, 0.02)), 0.95), (0.17, env(glisse(210, 120, 0.09) * decay(0.09, 0.025)), 0.5)])
# un médaillon posé au bord de la coupelle : le verre répond
S['mini_machin_jeton'] = pose(0.5, [(0.0, env(filtre(bruit(0.03, 925), 1200, 8000) * decay(0.03, 0.006)), 0.8), (0.0, sum(g * ton(f, 0.45, q, (1,)) for f, q, g in ((1460, 0.1, 1.0), (2790, 0.07, 0.55), (4320, 0.04, 0.3))), 0.32), (0.0, env(glisse(260, 170, 0.07) * decay(0.07, 0.02)), 0.6)])
# le fil de cuivre rougit : une flamme bleue qui prend, et qui souffle
S['mini_machin_chauffe'] = pose(1.7, [(0.0, env(filtre(bruit(0.05, 930), 1500, 9000) * decay(0.05, 0.01)), 0.6), (0.1, env(filtre(bruit(0.5, 931), 60, 700) * decay(0.5, 0.12), 0.01, 0.2), 1.0), (0.14, env(filtre(bruit(1.45, 932), 700, 6200) * (0.72 + 0.28 * np.sin(2 * np.pi * 31 * t(1.45))) * np.linspace(0.5, 1, int(1.45 * SR)), 0.1, 0.25), 0.34), (0.2, env(glisse(620, 1280, 1.3, (1, 0.3)), 0.3, 0.25), 0.07)])
# du sang normal : pschit, et rien d'autre
S['mini_machin_pschit'] = pose(1.3, [(0.0, env(filtre(bruit(1.2, 935), 2400, 11000) * decay(1.2, 0.26) * (0.6 + 0.4 * filtre(bruit(1.2, 936), 5, 60)), 0.002, 0.3), 0.8), (0.0, env(filtre(bruit(0.2, 937), 400, 2600) * decay(0.2, 0.05)), 0.6)]
                                  + [(0.12 + 0.09 * k, env(glisse(300 + 40 * (k % 4), 520 + 50 * (k % 3), 0.05) * decay(0.05, 0.018), 0.003, 0.02), 0.2 - 0.015 * k) for k in range(9)])
# le sang bondit : un bruit de ventouse, un cri de souris en colère, six petits pas sur la table
_c = t(0.62); _cri = np.sin(2 * np.pi * np.cumsum(1150 + 520 * np.sin(2 * np.pi * 1.1 * _c) + 210 * np.sign(np.sin(2 * np.pi * 26 * _c))) / SR)
S['mini_machin_bond'] = pose(2.6, [(0.0, env(glisse(130, 560, 0.13, (1, 0.7, 0.4)), 0.004, 0.02), 0.8), (0.1, env(filtre(bruit(0.16, 940), 300, 3800) * decay(0.16, 0.035)), 1.0), (0.1, env(glisse(170, 48, 0.4) * decay(0.4, 0.12)), 1.0), (0.2, env(filtre(np.tanh(2.2 * _cri) + 0.5 * np.sign(_cri), 700, 6500) * (0.6 + 0.4 * np.sin(2 * np.pi * 39 * _c)), 0.02, 0.14), 0.42)]
                                 + [(0.98 + 0.1 * k, env(filtre(bruit(0.05, 945 + k), 500, 3600) * decay(0.05, 0.011)) + env(glisse(300, 190, 0.05) * decay(0.05, 0.015)), 0.36) for k in range(7)]
                                 + [(1.84, env(glisse(240, 900, 0.5, (1, 0.5, 0.25)) * (0.7 + 0.3 * np.sin(2 * np.pi * 24 * t(0.5))), 0.03, 0.12), 0.32)])
# en bocal : le verre, le couvercle qu'on visse, et quelqu'un qui proteste là-dedans
S['mini_machin_bocal'] = pose(1.35, [(0.0, sum(g * ton(f, 0.8, q, (1,)) for f, q, g in ((612, 0.12, 1.0), (1490, 0.1, 0.8), (2560, 0.07, 0.5), (3880, 0.04, 0.3))), 0.5), (0.0, env(glisse(180, 82, 0.2) * decay(0.2, 0.05)), 0.9)]
                                  + [(0.16 + 0.075 * k, env(filtre(bruit(0.07, 955 + k), 1100, 5200) * np.hanning(int(0.07 * SR)), 0.01, 0.01), 0.5) for k in range(5)] + [(0.56, env(filtre(bruit(0.05, 961), 300, 4200) * decay(0.05, 0.01)), 0.8), (0.66, env(filtre(glisse(420, 300, 0.42, (1, 0.8, 0.6, 0.4)) * (0.5 + 0.5 * np.sin(2 * np.pi * 9 * t(0.42))), 150, 900), 0.03, 0.12), 0.4)])
# réussi : la tempête tombe d'un coup, trois clochettes de givre
S['mini_machin_calme'] = pose(3.4, [(0.0, env(filtre(bruit(1.9, 965), 250, 1600) * np.linspace(1, 0, int(1.9 * SR)) ** 1.6 * (0.7 + 0.3 * np.sin(2 * np.pi * 1.7 * t(1.9))), 0.05, 0.3), 0.6)] + [(0.7 + d, cloche(f, 2.0, 0.55), g) for d, f, g in ((0.0, 1319, 0.3), (0.3, 1568, 0.27), (0.62, 1976, 0.27), (1.16, 2637, 0.2))])
# raté : le disjoncteur tombe, et la station avec
S['mini_machin_noir'] = pose(1.9, [(0.0, env(filtre(bruit(0.08, 970), 300, 6000) * decay(0.08, 0.014)), 1.0), (0.0, env(glisse(140, 60, 0.3) * decay(0.3, 0.08)), 1.0), (0.05, env(glisse(118, 24, 1.6, (1, 0.7, 0.5, 0.35, 0.2)) * np.linspace(1, 0.1, int(1.6 * SR)), 0.01, 0.4), 0.55), (0.28, env(filtre(bruit(0.06, 971), 800, 7000) * decay(0.06, 0.01)), 0.5)])
# quelqu'un respire, juste derrière
_s = lambda d, lo, hi, g: env(filtre(bruit(d, g), lo, hi) * np.sin(np.pi * np.linspace(0, 1, int(d * SR)) ** 0.8) ** 1.5, 0.05, 0.15)
S['mini_machin_souffle'] = pose(2.9, [(0.0, _s(0.95, 500, 2300, 975), 0.45), (1.15, _s(1.45, 180, 1100, 976), 0.75), (1.15, _s(1.45, 90, 260, 977) * (0.6 + 0.4 * np.sin(2 * np.pi * 22 * t(1.45))), 0.6)])
# à moitié : une cuillère dans une tasse, et quelqu'un qui boit très bruyamment
S['mini_machin_the'] = pose(2.0, [(0.16 * k, sum(g * ton(f * (1 + 0.012 * (k % 3)), 0.4, q, (1,)) for f, q, g in ((2210, 0.09, 1.0), (3520, 0.06, 0.6), (5230, 0.035, 0.35))), 0.34) for k in range(5)] + [(1.02, env(filtre(bruit(0.62, 980), 700, 4200) * (0.35 + 0.65 * np.abs(np.sin(2 * np.pi * 17 * t(0.62)))) * np.linspace(0.2, 1, int(0.62 * SR)), 0.05, 0.04), 0.6), (1.72, env(glisse(320, 190, 0.12, (1, 0.5)) * decay(0.12, 0.04)), 0.5)])

# ---- lot 8 : Seau (la salle de bains)
_goutte = lambda f, d=0.07: env(glisse(f * 0.72, f * 1.55, d) * decay(d, d * 0.35), 0.002, 0.02)
_anneau = lambda k, d=0.3: sum(g * ton(f * (1 + 0.013 * (k % 5)), d, q, (1,)) for f, q, g in ((2350, 0.05, 1.0), (3780, 0.04, 0.8), (5460, 0.025, 0.5)))
# on plonge la patte : un petit plouf, trois gouttes
S['mini_seau_prise'] = pose(0.5, [(0.0, env(filtre(bruit(0.2, 1001), 700, 5200) * decay(0.2, 0.05), 0.004, 0.05), 0.55), (0.0, env(glisse(300, 620, 0.09) * decay(0.09, 0.04)), 0.5)] + [(0.14 + 0.08 * k, _goutte(900 + 260 * k), 0.4 - 0.08 * k) for k in range(3)])
# l'objet retombe dans l'eau
S['mini_seau_plouf'] = pose(0.8, [(0.0, env(glisse(230, 78, 0.26) * decay(0.26, 0.09)), 1.0), (0.0, env(filtre(bruit(0.4, 1003), 260, 3600) * decay(0.4, 0.1), 0.004, 0.1), 0.8)] + [(0.18 + 0.07 * k, env(glisse(240 + 50 * (k % 3), 460 + 60 * (k % 4), 0.06) * decay(0.06, 0.03)), 0.35 - 0.05 * k) for k in range(5)])
# l'objet part sur le carrelage : il tape, il rebondit, il glisse
S['mini_seau_jette'] = pose(0.85, [(d, env(filtre(bruit(0.09, 1006 + k), 260, 3400) * decay(0.09, 0.014)) + 0.7 * env(glisse(250 - 20 * k, 130, 0.09) * decay(0.09, 0.028)), g) for k, (d, g) in enumerate(((0.05, 1.0), (0.25, 0.6), (0.38, 0.38), (0.47, 0.22)))]
                                + [(0.46, env(filtre(bruit(0.34, 1012), 1400, 6500) * np.linspace(1, 0.1, int(0.34 * SR)), 0.02, 0.15), 0.14)])
# le canard : il n'était pas d'accord
_coin = lambda f, d: env(filtre(np.tanh(3 * glisse(f, f * 1.42, d * 0.45, (1, 0.8, 0.6))), 700, 6800), 0.006, 0.02)
S['mini_seau_coin'] = pose(0.42, [(0.0, _coin(860, 0.16), 0.55), (0.075, env(filtre(np.tanh(3 * glisse(1240, 780, 0.1, (1, 0.8, 0.6))), 700, 6800), 0.004, 0.05), 0.55), (0.2, _coin(700, 0.12), 0.4), (0.255, env(filtre(np.tanh(3 * glisse(990, 620, 0.1, (1, 0.8, 0.6))), 600, 6000), 0.004, 0.06), 0.4)])
# une clé vole : un souffle, et le trousseau qui sonne
S['mini_seau_lance'] = pose(0.75, [(0.0, env(filtre(bruit(0.42, 1015), 500, 3800) * np.sin(np.pi * np.linspace(0, 1, int(0.42 * SR))) ** 2, 0.02, 0.1), 0.5)] + [(0.04 + 0.075 * k, _anneau(k), 0.2 + 0.05 * (k % 2)) for k in range(6)])
# le cadenas saute : la clé tourne, l'anse claque, la chaîne tombe maillon après maillon
S['mini_seau_ouvre'] = pose(1.7, [(0.0, env(filtre(bruit(0.04, 1020), 1600, 9000) * decay(0.04, 0.008)), 0.7), (0.09, env(filtre(bruit(0.04, 1021), 1200, 8000) * decay(0.04, 0.008)), 0.7), (0.2, env(filtre(bruit(0.06, 1022), 500, 7000) * decay(0.06, 0.012)), 1.0), (0.2, ton(1320, 0.5, 0.1, (1, 0.6, 0.4)), 0.4), (0.24, cloche(1175, 1.2, 0.35), 0.3), (0.36, cloche(1760, 1.2, 0.35), 0.28)]
                                + [(0.5 + d, _anneau(k + 2, 0.2) + 0.8 * env(filtre(bruit(0.2, 1025 + k), 900, 5200) * decay(0.2, 0.02)), 0.34 - 0.02 * k) for k, d in enumerate((0.0, 0.07, 0.12, 0.2, 0.25, 0.33, 0.44, 0.47, 0.62, 0.7))])
# un coup de bois, un rire de marionnette : ils servent à d'autres bruits
_bois = lambda f: env(ton(f, 0.12, 0.018, (1, 0.7, 0.5, 0.3)) + 0.9 * np.pad(filtre(bruit(0.03, int(f)), 700, 5200) * decay(0.03, 0.006), (0, int(0.12 * SR) - int(0.03 * SR))), 0.001, 0.03)
_he = lambda f, k: env(filtre(np.sign(glisse(f, f * 0.84, 0.1, (1,))) * 0.6 + 0.3 * bruit(0.1, 1050 + k), 620, 1150) + 0.8 * filtre(np.sign(glisse(f, f * 0.84, 0.1, (1,))), 1700, 2500), 0.008, 0.04)
# le dentier : il claque en sautant, et il mord ; le savon file à l'autre bout ; la marionnette vide son sac dans la baignoire (26 décembre)
def _dent(g, h=1.0): return env(filtre(bruit(0.03, g), 1500 * h, 8500) * decay(0.03, 0.005)) + 0.7 * ton(1180 * h, 0.03, 0.009, (1, 0.6, 0.3))
S['mini_seau_dents'] = pose(0.42, [(d, _dent(1100 + k, 1 + 0.06 * (k % 2)), g) for k, (d, g) in enumerate(((0.0, 0.7), (0.08, 0.5), (0.16, 0.65), (0.24, 0.45)))] + [(0.0, env(glisse(260, 540, 0.16) * decay(0.16, 0.06)), 0.35)])
S['mini_seau_mord'] = pose(0.95, [(0.0, _dent(1110, 0.8), 1.0), (0.0, env(filtre(bruit(0.07, 1111), 300, 3800) * decay(0.07, 0.014)), 0.9), (0.0, env(glisse(320, 110, 0.14) * decay(0.14, 0.05)), 0.8), (0.1, env(filtre(np.tanh(3 * glisse(520, 1040, 0.13, (1, 0.8, 0.6, 0.4))), 420, 5200), 0.006, 0.04), 0.5), (0.24, env(filtre(np.tanh(3 * glisse(1040, 610, 0.26, (1, 0.8, 0.6, 0.4))) * (0.75 + 0.25 * np.sin(2 * np.pi * 17 * t(0.26))), 420, 5200), 0.006, 0.12), 0.45)])
S['mini_seau_glisse'] = pose(0.6, [(0.0, env(filtre(np.tanh(2 * glisse(420, 1500, 0.3, (1, 0.5, 0.3))) + 0.25 * bruit(0.3, 1120), 500, 6000) * np.linspace(1, 0.4, int(0.3 * SR)), 0.01, 0.06), 0.4), (0.3, env(glisse(420, 180, 0.12) * decay(0.12, 0.04)), 0.7), (0.3, env(filtre(bruit(0.16, 1121), 400, 4200) * decay(0.16, 0.04)), 0.5), (0.42, _goutte(1100), 0.4)])
S['mini_seau_sac'] = pose(1.25, [(0.0, env(filtre(bruit(0.4, 1130), 900, 5200) * np.sin(np.pi * np.linspace(0, 1, int(0.4 * SR))), 0.04, 0.1), 0.45)] + [(0.22 + 0.055 * k, env(glisse(250 - 9 * (k * 5 % 11), 95, 0.12) * decay(0.12, 0.035)) + 0.6 * env(filtre(bruit(0.12, 1131 + k), 260 + 40 * (k % 4), 3800) * decay(0.12, 0.02)), 0.75 - 0.035 * k) for k in range(12)])
# le seau penche encore : son anse grince
_g = t(0.95); _gr = np.tanh(3 * np.sin(2 * np.pi * np.cumsum(610 + 150 * np.sin(2 * np.pi * 0.85 * _g) + 26 * np.sign(np.sin(2 * np.pi * 31 * _g))) / SR))
S['mini_seau_grince'] = env(filtre(_gr * (0.55 + 0.45 * np.sin(2 * np.pi * 31 * _g)) * np.sin(np.pi * np.linspace(0, 1, len(_g))) ** 0.7, 500, 5600), 0.06, 0.2) * 0.5
# SPLAF : toute la colle d'un coup, puis ce qui en reste
S['mini_seau_splaf'] = pose(2.0, [(0.0, env(filtre(bruit(0.5, 1070), 90, 3000) * decay(0.5, 0.11), 0.004, 0.1), 1.0), (0.0, env(glisse(210, 42, 0.5) * decay(0.5, 0.15)), 1.0), (0.05, env(filtre(bruit(0.35, 1071), 1200, 6500) * decay(0.35, 0.07)), 0.5)]
                                + [(0.34 + d, env(glisse(f, f * 1.9, 0.09, (1, 0.5)) * decay(0.09, 0.04)) + 0.4 * env(filtre(bruit(0.09, 1075 + k), 400, 2600) * decay(0.09, 0.02)), 0.42 - 0.03 * k) for k, (d, f) in enumerate(((0.0, 170), (0.16, 240), (0.27, 150), (0.5, 210), (0.78, 130), (1.05, 260), (1.32, 160)))])
# les plumes : un oreiller qui crève, un froufrou, et trois anges qui chantent un peu faux
_ch = lambda f, d: env(filtre(sum(np.sign(np.sin(2 * np.pi * np.cumsum(f * (1 + e) * (1 + 0.006 * np.sin(2 * np.pi * 5.1 * t(d) + 40 * e))) / SR)) for e in (-0.006, 0.0, 0.007)), 560, 1250), 0.35, 0.7)
S['mini_seau_plumes'] = pose(3.2, [(0.0, env(filtre(bruit(0.25, 1080), 150, 2200) * decay(0.25, 0.06)), 0.9), (0.05, env(filtre(bruit(2.4, 1081), 2400, 9000) * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 6.5 * t(2.4)))) * np.linspace(1, 0.05, int(2.4 * SR)), 0.05, 0.5), 0.26)]
                                 + [(0.5 + 0.12 * k, _ch(f, 2.3 - 0.12 * k), 0.16) for k, f in enumerate((349, 440, 519))])
# la porte : les verrous un par un, les gonds, et la lumière du couloir
S['mini_seau_porte'] = pose(3.4, [(0.17 * k, env(filtre(bruit(0.05, 1090 + k), 400, 6500) * decay(0.05, 0.01)) + 0.6 * ton(420 + 60 * k, 0.12, 0.03, (1, 0.7, 0.5))[:int(0.05 * SR)], 0.8) for k in range(4)]
                                + [(0.8, env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(70 + 46 * np.sin(2 * np.pi * 0.45 * t(1.1))) / SR)), 420, 2400) * (0.5 + 0.5 * np.sin(2 * np.pi * 17 * t(1.1))), 0.12, 0.35), 0.34), (0.8, env(glisse(96, 52, 0.7) * decay(0.7, 0.25)), 0.5)]
                                + [(1.35 + 0.13 * k, cloche(f, 1.9, 0.5), 0.26) for k, f in enumerate((784, 988, 1175, 1568))])
# à moitié : la marionnette boude, deux notes de trombone bouché
_wa = lambda f, d: env(filtre(np.tanh(2 * glisse(f, f * 0.93, d, (1, 0.8, 0.7, 0.5, 0.4, 0.3))) * (0.62 + 0.38 * np.sin(2 * np.pi * 4.6 * t(d) - 1.2)), 260, 1700), 0.04, 0.16)
S['mini_seau_boude'] = pose(1.9, [(0.0, _wa(233, 0.5), 0.6), (0.55, _wa(185, 1.05), 0.62), (1.66, _bois(330), 0.6)])

# ---- lot 9 : Le Passager en Trop
# une gorge de chat : des harmoniques, et une bouche qui change de forme pendant le cri (hauteurs et formants donnés par points : [moment de 0 à 1, valeur])
def gorge(d, haut, f1, f2, graine, souffle=0.12, tremble=0.0):
    n = int(d * SR); u = np.linspace(0, 1, n); q = lambda pts: np.interp(u, [p[0] for p in pts], [p[1] for p in pts]); r = np.random.default_rng(graine)
    h = q(haut) * (1 + 0.012 * np.interp(u, np.linspace(0, 1, 9), r.uniform(-1, 1, 9)) + tremble * np.sin(2 * np.pi * 27 * u * d)); ph = 2 * np.pi * np.cumsum(h) / SR
    src = sum(np.sin(ph * k) * k ** -0.7 for k in range(1, 15)) + souffle * 6 * bruit(d, graine + 1)[:n]; T = int(0.04 * SR); w = np.hanning(T); fr = np.fft.rfftfreq(T, 1 / SR); out = np.zeros(n + T); src = np.pad(src, (0, T)); a, b = q(f1), q(f2)
    for i in range(0, n, T // 4):
        g = np.exp(-((fr - a[i]) / (0.22 * a[i])) ** 2) + 0.75 * np.exp(-((fr - b[i]) / (0.16 * b[i])) ** 2) + 0.3 * np.exp(-((fr - 3900) / 700) ** 2) + 0.03; out[i:i + T] += np.fft.irfft(np.fft.rfft(src[i:i + T] * w) * g, T) * 0.5
    return out[:n] / max(1e-6, np.abs(out[:n]).max())
_tole = lambda k, g=1.0: env(filtre(bruit(0.2, 1200 + k), 300, 5200) * decay(0.2, 0.02)) + g * sum(q * ton(f * (1 + 0.017 * (k % 4)), 0.2, a, (1,)) for f, a, q in ((236, 0.09, 0.8), (571, 0.06, 0.5), (1103, 0.035, 0.35), (1874, 0.02, 0.2)))
# l'œuf s'ouvre : trois craquements, quelque chose de mouillé, et un petit rire
S['mini_passager_oeuf'] = pose(1.9, [(d, env(filtre(bruit(0.06, 1100 + k), 1100, 8800) * decay(0.06, 0.009)) + 0.4 * ton(1500 + 330 * k, 0.06, 0.008), 0.75) for k, d in enumerate((0.0, 0.17, 0.29))]
                                  + [(0.42, env(filtre(glisse(160, 330, 0.4, (1, 0.7, 0.5)) * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 15 * t(0.4)))) + 0.7 * bruit(0.4, 1105), 180, 2400), 0.05, 0.1), 0.5)]
                                  + [(0.98 + 0.13 * k, gorge(0.11, [[0, 760 + 90 * (k % 2)], [1, 610]], [[0, 700], [1, 520]], [[0, 1900], [1, 1500]], 1110 + k, 0.2), 0.42 - 0.05 * k) for k in range(5)])
# le bip : deux notes très courtes, et la coque qui répond
_b = env(ton(1244, 0.085, None, (1, 0.12)), 0.004, 0.05); _b2 = env(ton(1864, 0.05, None, (1, 0.1)), 0.003, 0.035)
S['mini_passager_bip'] = pose(0.85, [(0.0, _b, 0.9), (0.055, _b2, 0.35)] + [(0.13 * k, filtre(_b, 500, 1700), 0.3 * 0.5 ** k) for k in range(1, 5)] + [(0.0, env(glisse(82, 60, 0.12) * decay(0.12, 0.05)), 0.4)])
# l'écran s'allume : un ronflement, un sifflement, un clic
S['mini_passager_ecran'] = pose(0.9, [(0.0, env(filtre(bruit(0.04, 1120), 900, 7000) * decay(0.04, 0.008)), 0.8), (0.02, env(ton(100, 0.8, 0.4, (1, 0.7, 0.5, 0.35, 0.2)), 0.02, 0.3), 0.3), (0.04, env(glisse(3100, 5200, 0.5) * decay(0.5, 0.2), 0.05, 0.2), 0.1), (0.1, _b, 0.35)])
# un pas dans le couloir : la semelle, la grille
S['mini_passager_pas'] = pose(0.3, [(0.0, env(glisse(170, 82, 0.09) * decay(0.09, 0.025)), 0.9), (0.0, _tole(1, 0.7), 0.35)])
# Salem : il s'en va, il crache, il se laisse prendre, il file entre les pattes, il ronronne
S['mini_passager_miaou'] = pose(0.75, [(0.0, env(gorge(0.62, [[0, 520], [0.25, 760], [0.6, 700], [1, 470]], [[0, 380], [0.3, 980], [0.7, 820], [1, 430]], [[0, 2500], [0.3, 1700], [0.7, 1250], [1, 900]], 1130), 0.03, 0.16), 0.9)])
S['mini_passager_crache'] = pose(1.0, [(0.0, env(filtre(bruit(0.75, 1135), 2300, 9500) * np.interp(np.linspace(0, 1, int(0.75 * SR)), [0, 0.12, 0.5, 1], [0.1, 1, 0.7, 0]), 0.01, 0.2), 0.8), (0.02, env(gorge(0.5, [[0, 330], [0.3, 410], [1, 230]], [[0, 700], [1, 900]], [[0, 2200], [1, 1800]], 1136, 0.7, 0.05), 0.03, 0.2), 0.4)])
S['mini_passager_attrape'] = pose(0.95, [(0.0, env(filtre(bruit(0.12, 1140), 300, 3600) * decay(0.12, 0.03)), 0.7), (0.05, env(gorge(0.34, [[0, 430], [0.35, 880], [1, 640]], [[0, 500], [0.4, 900], [1, 600]], [[0, 1700], [1, 2100]], 1141, 0.15, 0.03), 0.02, 0.1), 0.85), (0.45, cloche(1175, 0.45, 0.14), 0.22), (0.53, cloche(1568, 0.42, 0.14), 0.22)])
S['mini_passager_glisse'] = pose(0.95, [(0.0, env(gorge(0.4, [[0, 620], [0.3, 1050], [1, 700]], [[0, 700], [1, 900]], [[0, 2300], [1, 1500]], 1145, 0.2), 0.01, 0.1), 0.7), (0.16, env(glisse(420, 1750, 0.32, (1, 0.25)), 0.02, 0.06), 0.4)] + [(0.45 + 0.06 * k, env(filtre(bruit(0.05, 1146 + k), 700, 5000) * decay(0.05, 0.01)), 0.5 - 0.06 * k) for k in range(6)])
_r = t(2.2); _souf = 0.55 + 0.45 * np.sin(2 * np.pi * 0.9 * _r - 1.2); S['mini_passager_ronron'] = env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(25 + 3 * _souf) / SR)) * bruit(2.2, 1150), 60, 900) * _souf + 0.5 * filtre(np.sign(np.sin(2 * np.pi * np.cumsum(25 + 3 * _souf) / SR)), 40, 420) * _souf, 0.15, 0.5) * 0.6
# la chose saute au visage : un claquement mouillé, puis quelqu'un parle dedans
S['mini_passager_colle'] = pose(1.6, [(0.0, env(glisse(260, 900, 0.1, (1, 0.5)), 0.01, 0.02), 0.35), (0.1, env(filtre(bruit(0.16, 1160), 200, 4200) * decay(0.16, 0.03)), 1.0), (0.1, env(glisse(190, 66, 0.25) * decay(0.25, 0.07)), 0.9)]
                                   + [(0.42 + 0.27 * k, env(filtre(gorge(0.22, [[0, 210 + 40 * k], [0.5, 270 + 40 * k], [1, 200]], [[0, 330], [1, 300]], [[0, 900], [1, 800]], 1161 + k, 0.1), 80, 700), 0.03, 0.06), 0.7) for k in range(4)])
# on la décolle : elle s'étire, et POP ; elle est vexée
S['mini_passager_decolle'] = pose(1.15, [(0.0, env(filtre(glisse(150, 520, 0.34, (1, 0.8, 0.6, 0.4)) * (0.45 + 0.55 * np.abs(np.sin(2 * np.pi * 24 * t(0.34)))), 200, 2800) * np.linspace(0.3, 1, int(0.34 * SR)), 0.03, 0.02), 0.5), (0.34, env(glisse(760, 190, 0.09) * decay(0.09, 0.03)), 1.0), (0.34, env(filtre(bruit(0.07, 1170), 500, 6000) * decay(0.07, 0.012)), 0.7)]
                                     + [(0.5, env(gorge(0.42, [[0, 1150], [0.2, 1500], [1, 820]], [[0, 1200], [1, 900]], [[0, 2600], [1, 2000]], 1171, 0.15, 0.04), 0.01, 0.15), 0.4)])
# des pattes dans un conduit : beaucoup de pattes
S['mini_passager_conduit'] = pose(1.3, [(0.0, _tole(3, 1.2), 0.8)] + [(0.16 + 0.062 * k + 0.012 * (k % 3), filtre(_tole(4 + k), 250, 2600), 0.4 * (1 - k / 17)) for k in range(16)])
# le sas : l'air s'échappe, la porte se cale
S['mini_passager_sas'] = pose(1.0, [(0.0, env(filtre(bruit(0.55, 1180), 1400, 8500) * np.linspace(1, 0.2, int(0.55 * SR)), 0.01, 0.15), 0.42), (0.42, _tole(9, 1.3), 0.8), (0.42, env(glisse(120, 58, 0.25) * decay(0.25, 0.07)), 0.9)])
# le départ approche : deux cornes, l'une un peu trop haute
_c = lambda f, d: env(filtre(np.tanh(1.6 * sum(np.sin(2 * np.pi * f * k * (1 + e) * t(d)) / k for e in (-0.004, 0.005) for k in range(1, 8))), 160, 2400), 0.03, 0.09)
S['mini_passager_alarme'] = pose(1.15, [(0.0, _c(277, 0.46), 0.5), (0.5, _c(196, 0.5), 0.5)])
# la navette s'en va : un allumage, un long souffle grave, et le vide
S['mini_passager_depart'] = pose(3.6, [(0.0, env(filtre(bruit(0.05, 1190), 700, 6000) * decay(0.05, 0.01)), 0.8), (0.14, env(filtre(bruit(0.4, 1191), 90, 3500) * decay(0.4, 0.09)), 1.0), (0.14, env(filtre(bruit(3.1, 1192), 45, 900) * np.interp(np.linspace(0, 1, int(3.1 * SR)), [0, 0.12, 0.5, 1], [0.5, 1, 0.6, 0]), 0.05, 0.8), 0.95), (0.14, env(glisse(74, 128, 2.6, (1, 0.6, 0.4, 0.2)) * decay(2.6, 1.1), 0.1, 0.8), 0.4), (0.3, env(filtre(bruit(2.4, 1193), 2500, 9500) * decay(2.4, 0.7), 0.1, 0.8), 0.2)])

# ---- lot 10 : le Casse-Tête (Cube). Un jouet de plastique, gros comme une maison
# un cran du jouet : deux morceaux de plastique creux qui se cognent (k : lequel, g : la part de creux)
_cran = lambda k, g=1.0, f=1.0: env(filtre(bruit(0.12, 1300 + k), 900, 6200) * decay(0.12, 0.007)) + g * sum(q * ton(h * f * (1 + 0.013 * (k % 5)), 0.12, a, (1,)) for h, a, q in ((310, 0.03, 0.9), (690, 0.02, 0.6), (1420, 0.012, 0.35)))
_masse = lambda k, d=0.4, f=96: env(glisse(f, f * 0.45, d) * decay(d, d * 0.3)) + 0.6 * env(filtre(bruit(d, 1320 + k), 90, 1500) * decay(d, d * 0.12))
# une porte s'ouvre : la roue fait trois crans, l'air siffle, la plaque rentre dans le mur
S['mini_cube_porte'] = pose(1.0, [(0.0, _cran(1), 0.55), (0.09, _cran(2), 0.6), (0.18, _cran(3), 0.7), (0.24, env(filtre(bruit(0.4, 1330), 1500, 8800) * np.linspace(1, 0.1, int(0.4 * SR)), 0.01, 0.15), 0.3), (0.24, env(filtre(bruit(0.42, 1331), 120, 1100) * (0.7 + 0.3 * np.sin(2 * np.pi * 27 * t(0.42))), 0.03, 0.05), 0.7), (0.64, _masse(1, 0.3, 120), 0.9), (0.64, _cran(4, 1.4, 0.7), 0.6)])
# la salle tremble : tous les crans jouent en même temps
S['mini_cube_tremble'] = pose(0.75, [(0.045 * k + 0.006 * (k * 7 % 5), _cran(10 + k, 0.7, 0.8 + 0.05 * (k % 4)), 0.16 + 0.03 * k) for k in range(14)] + [(0.0, env(filtre(bruit(0.72, 1340), 50, 420) * np.linspace(0.2, 1, int(0.72 * SR)), 0.05, 0.08), 0.6)])
# elle roule : de la pierre, puis quatre gros crans, et elle se cale
S['mini_cube_roule'] = pose(1.25, [(0.0, env(filtre(bruit(0.8, 1345), 60, 700) * (0.6 + 0.4 * np.sin(2 * np.pi * np.cumsum(np.linspace(9, 22, int(0.8 * SR))) / SR)), 0.05, 0.1), 1.0), (0.0, env(glisse(88, 176, 0.8, (1, 0.5, 0.35, 0.2)), 0.08, 0.1), 0.35)]
                                 + [(d, _cran(30 + k, 1.3, 0.62 + 0.07 * k), 0.75) for k, d in enumerate((0.12, 0.31, 0.48, 0.63))] + [(0.8, _masse(2, 0.42, 110), 1.0), (0.8, _cran(36, 1.6, 0.55), 0.9)])
# une porte fait de l'œil : une paupière, une étincelle
S['mini_cube_oeil'] = pose(0.6, [(0.0, env(filtre(glisse(900, 300, 0.05) + 0.6 * bruit(0.05, 1350), 300, 4000) * decay(0.05, 0.015)), 0.5), (0.06, cloche(1976, 0.5, 0.13), 0.42), (0.11, cloche(2637, 0.45, 0.12), 0.34)])
# la croix : deux coups de pinceau
S['mini_cube_croix'] = pose(0.4, [(d, env(filtre(bruit(0.13, 1355 + k), 1100, 7200) * np.linspace(0.4, 1, int(0.13 * SR)), 0.015, 0.03), 0.8) for k, d in enumerate((0.0, 0.17))])
# la botte part : on souffle, elle tourne dans l'air
S['mini_cube_botte'] = pose(0.65, [(0.0, env(gorge(0.16, [[0, 230], [1, 180]], [[0, 520], [1, 420]], [[0, 1200], [1, 1000]], 1360, 0.4), 0.01, 0.06), 0.55)] + [(0.05 + 0.13 * k, env(filtre(bruit(0.12, 1361 + k), 350, 2400) * np.sin(np.pi * np.linspace(0, 1, int(0.12 * SR))) ** 2), 0.55 - 0.08 * k) for k in range(4)])
# elle retombe et rien ne bouge : elle rebondit deux fois, et un grillon s'étonne
_gri = env(ton(4300, 0.045, None, (1, 0.3)) * np.sin(np.pi * np.linspace(0, 1, int(0.045 * SR))), 0.004, 0.01)
S['mini_cube_rien'] = pose(1.75, [(d, _masse(5 + k, 0.2, 150 - 10 * k), g) for k, (d, g) in enumerate(((0.0, 1.0), (0.2, 0.55), (0.31, 0.3)))] + [(0.8 + 0.4 * j + 0.062 * k, _gri, 0.2 - 0.05 * j) for j in range(2) for k in range(4)])
# le froid : un souffle qui descend, et la glace prend, de plus en plus vite
S['mini_cube_froid'] = pose(1.5, [(0.0, env(filtre(bruit(0.7, 1370), 1600, 9500) * np.interp(np.linspace(0, 1, int(0.7 * SR)), [0, 0.15, 1], [0.1, 1, 0.1]), 0.01, 0.3), 0.6), (0.0, env(glisse(1500, 260, 0.6, (1, 0.4)) * decay(0.6, 0.3), 0.02, 0.2), 0.22)]
                                + [(0.22 + 0.5 * (k / 15) ** 0.6, env(filtre(bruit(0.05, 1371 + k), 2600, 9800) * decay(0.05, 0.006)) + 0.5 * ton(2300 + 420 * (k * 5 % 7), 0.05, 0.012), 0.42) for k in range(15)] + [(0.76, cloche(2093, 0.7, 0.16) + cloche(2217, 0.7, 0.14), 0.4), (0.76, _cran(40, 0.6, 1.8), 0.7)])
# la presse : deux plaques, et ce qui était au milieu
S['mini_cube_presse'] = pose(1.45, [(0.0, env(filtre(glisse(70, 210, 0.2, (1, 0.6, 0.4)), 60, 1600), 0.02, 0.02), 0.6), (0.2, _masse(9, 0.5, 118), 1.0), (0.2, _tole(2, 1.4), 0.9), (0.2, _cran(41, 1.6, 0.6), 0.9)]
                                 + [(0.42, env(glisse(150, 460, 0.5, (1, 0.5, 0.25)) * (0.55 + 0.45 * np.sin(2 * np.pi * np.cumsum(np.linspace(15, 5, int(0.5 * SR))) / SR)) * decay(0.5, 0.25), 0.01, 0.15), 0.5), (0.98, _cran(42, 1.2, 1.1), 0.5), (1.1, _cran(43, 1.1, 1.3), 0.34)])
# la grille : trois fils qui passent, un silence, et neuf petits cubes par terre
_fil = lambda f: env(glisse(f, f * 1.7, 0.16, (1, 0.7, 0.5, 0.4, 0.3)) * decay(0.16, 0.05), 0.002, 0.05) + 0.5 * env(filtre(bruit(0.16, int(f)), 3000, 9800) * decay(0.16, 0.03))
S['mini_cube_grille'] = pose(1.6, [(d, _fil(f), 0.42) for d, f in ((0.0, 1300), (0.1, 1600), (0.2, 1950))] + [(0.62 + d, _cran(50 + k, 1.2, 0.9 + 0.11 * (k * 4 % 7)), 0.75 - 0.05 * k) for k, d in enumerate((0.0, 0.07, 0.11, 0.2, 0.25, 0.34, 0.41, 0.52, 0.66))])
# on passe dans la salle suivante : un saut, l'air, et le sol
S['mini_cube_salle'] = pose(1.05, [(0.0, env(filtre(bruit(0.62, 1380), 220, 2600) * np.sin(np.pi * np.linspace(0, 1, int(0.62 * SR)) ** 0.8) ** 2), 0.9), (0.0, env(glisse(130, 300, 0.5, (1, 0.35)), 0.1, 0.2), 0.22), (0.6, _masse(11, 0.3, 130), 0.75), (0.6, _cran(60, 1.2, 0.75), 0.55), (0.7, _cran(61, 1, 0.95), 0.3)])
# des doigts énormes tournent le jouet : un quart de tour bien huilé, et le clac qu'on connaît tous
S['mini_cube_tour'] = pose(1.2, [(0.0, env(filtre(bruit(0.5, 1385), 500, 3600) * (0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(np.linspace(20, 34, int(0.5 * SR))) / SR)), 0.04, 0.05), 0.55)] + [(0.05 + 0.065 * k, _cran(62 + k, 0.7, 1.2), 0.24) for k in range(7)] + [(0.52, _cran(70, 2.0, 0.6), 1.0), (0.52, _masse(12, 0.3, 140), 0.8), (0.56, _cran(71, 1.5, 0.75), 0.6)])
# dehors : tout s'éloigne d'un coup, le ciel s'ouvre, et ça sort en bouchons de champagne
S['mini_cube_dehors'] = pose(2.9, [(0.0, env(filtre(bruit(0.75, 1390), 260, 5200) * np.linspace(0.1, 1, int(0.75 * SR)) ** 2, 0.05, 0.05), 0.6), (0.0, env(glisse(660, 110, 0.75, (1, 0.4)), 0.05, 0.1), 0.25), (0.75, _masse(13, 0.5, 120), 0.8)]
                                 + [(0.78, env(sum(orgue(f, 1.9, faux=0.004) for f in (294, 370, 440, 587)), 0.12, 0.9), 0.13)] + [(0.95 + 0.17 * k, env(glisse(300 + 60 * k, 900 + 120 * k, 0.07) * decay(0.07, 0.03)) + 0.5 * env(filtre(bruit(0.07, 1391 + k), 600, 5000) * decay(0.07, 0.01)), 0.8) for k in range(4)])

# ---- lot 11 : Au Coin du Bois
_feuilles = lambda k, d=0.3, g=1.0: sum(np.pad(env(filtre(bruit(0.05, 1500 + 40 * k + j), 1800, 8200) * decay(0.05, 0.009), 0.001, 0.02), (int(d * SR * u), max(0, int(d * SR) - int(d * SR * u))))[:int(d * SR) + int(0.05 * SR)] * g * (1 - 0.6 * u) for j, u in enumerate((0.0, 0.11, 0.17, 0.33, 0.41, 0.58, 0.79)))
_brindille = lambda k, f=1.0, g=1.0: env(filtre(bruit(0.09, 1550 + k), 1300, 9000) * decay(0.09, 0.0045) + 0.8 * ton(720 * f, 0.09, 0.011, (1, 0.7, 0.5, 0.35)) + 0.5 * ton(1730 * f, 0.09, 0.006, (1, 0.6)), 0.0005, 0.03) * g
# crac : le talon, la branche qui casse en deux fois, et les feuilles
S['mini_bois_crac'] = pose(0.95, [(0.0, env(glisse(130, 62, 0.16) * decay(0.16, 0.05)), 0.7), (0.0, _brindille(1, 0.8, 1.2), 1.0), (0.035, _brindille(2, 1.15), 0.8), (0.052, _brindille(3, 0.95), 0.7), (0.11, _brindille(4, 1.5), 0.4), (0.09, _feuilles(1, 0.42), 0.5)])
# la caméra vole : elle tourne sur elle-même, sa dragonne tinte ; puis deux pattes la rattrapent
S['mini_bois_lance'] = pose(0.62, [(0.075 * k, env(filtre(bruit(0.11, 1590 + k), 420 + 60 * k, 3000) * np.sin(np.pi * np.linspace(0, 1, int(0.11 * SR))) ** 2), 0.7 - 0.06 * k) for k in range(6)] + [(d, _anneau(k), 0.11) for k, d in enumerate((0.08, 0.21, 0.37))])
S['mini_bois_attrape'] = pose(0.42, [(0.0, env(filtre(bruit(0.1, 1600), 500, 5200) * decay(0.1, 0.016)), 0.9), (0.0, env(glisse(250, 140, 0.09) * decay(0.09, 0.03)), 0.7), (0.03, _cran(80, 0.6, 1.5), 0.4), (0.085, _cran(81, 0.5, 1.9), 0.25)])
# on se retourne dans son sac : la toile, puis la fermeture qui coince
S['mini_bois_tourne'] = pose(0.5, [(0.0, env(filtre(bruit(0.34, 1605), 900, 6800) * np.sin(np.pi * np.linspace(0, 1, int(0.34 * SR)) ** 0.7) ** 1.5 * (0.7 + 0.3 * np.sin(2 * np.pi * 23 * t(0.34))), 0.02, 0.08), 0.7), (0.24, env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(np.linspace(95, 190, int(0.12 * SR))) / SR)) * bruit(0.12, 1606), 2200, 8800), 0.01, 0.04), 0.4)])
# la tête tourne : une flûte à coulisse qui descend en rond
_v = t(1.25); S['mini_bois_tournis'] = env((np.sin(2 * np.pi * np.cumsum(np.linspace(980, 330, len(_v)) * (1 + 0.11 * np.sin(2 * np.pi * np.cumsum(np.linspace(8.5, 3.2, len(_v))) / SR))) / SR)) + 0.14 * filtre(bruit(1.25, 1608), 700, 2600), 0.02, 0.3) * 0.55
# bouh : c'est elle qui crie, et toutes ses brindilles s'entrechoquent
S['mini_bois_bouh'] = pose(1.25, [(0.0, env(gorge(0.62, [[0, 520], [0.18, 1180], [0.55, 1020], [1, 640]], [[0, 420], [0.3, 760], [1, 520]], [[0, 2500], [0.4, 2900], [1, 2100]], 1610, 0.22, 0.05), 0.008, 0.16), 1.0)] + [(0.05 + 0.047 * k, _brindille(10 + k, 1.2 + 0.23 * (k * 5 % 4)), 0.34 - 0.012 * k) for k in range(15)] + [(0.0, _bois(520), 0.6)])
# personne : un grillon, un silence, et le champignon fait « ploc »
S['mini_bois_personne'] = pose(1.5, [(0.42 * j + 0.062 * k, _gri, 0.24 - 0.05 * j) for j in range(2) for k in range(4)] + [(0.98, env(glisse(210, 520, 0.09, (1, 0.25)) * decay(0.09, 0.04), 0.003, 0.03), 0.8), (1.14, env(glisse(180, 400, 0.08, (1, 0.2)) * decay(0.08, 0.035), 0.003, 0.03), 0.35)])
# elle s'enfuit : deux jambes de bois, de plus en plus vite, de plus en plus loin
S['mini_bois_fuit'] = pose(1.35, [(1.1 * (k / 13) ** 0.86, _bois(430 if k % 2 else 350), 0.95 * (1 - k / 15)) for k in range(13)] + [(1.1 * (k / 13) ** 0.86, _feuilles(3 + k, 0.1), 0.3 * (1 - k / 15)) for k in range(0, 13, 2)])
# la règle sur le bureau, et la cloche de la cour qu'on secoue
S['mini_bois_regle'] = pose(0.9, [(0.0, env(filtre(bruit(0.12, 1640), 700, 9500) * decay(0.12, 0.007)), 1.2), (0.0, env(glisse(190, 120, 0.2) * decay(0.2, 0.05)), 0.8), (0.0, ton(610, 0.35, 0.05, (1, 0.6, 0.45, 0.2)), 0.5)] + [(0.045 + 0.021 * k, env(filtre(bruit(0.04, 1641 + k), 1200, 6000) * decay(0.04, 0.005)), 0.45 * 0.78 ** k) for k in range(12)])
S['mini_bois_coin'] = pose(1.7, [(d, cloche(f, 0.9, 0.2) + 0.3 * env(filtre(bruit(0.9, 1660 + k), 3000, 9000) * decay(0.9, 0.006)), 0.42) for k, (d, f) in enumerate(((0.0, 1480), (0.13, 1397), (0.27, 1480), (0.4, 1397), (0.55, 1480), (0.72, 1397)))])
# elle confisque un bout du film : la bande repart en arrière, et la cassette claque
_v = t(0.85); _rem = np.sin(2 * np.pi * np.cumsum(np.interp(_v, [0, 0.2, 0.7, 0.85], [420, 1500, 2300, 900]) * (1 + 0.16 * np.sign(np.sin(2 * np.pi * 27 * _v)) + 0.07 * np.sin(2 * np.pi * 11 * _v))) / SR)
S['mini_bois_rembobine'] = pose(1.15, [(0.0, env(filtre(np.tanh(2 * _rem) + 0.6 * bruit(0.85, 1670), 700, 5200) * (0.7 + 0.3 * np.sin(2 * np.pi * 27 * _v)), 0.03, 0.08), 0.42), (0.86, _cran(82, 1.2, 0.8), 0.9), (0.95, _cran(83, 0.8, 1.1), 0.5)])
# on crie « derrière toi ! » : deux cordes graves pincées, et une troisième qui reste en l'air
_pz = lambda f, d, tau: env(np.tanh(1.3 * sum(a * np.sin(2 * np.pi * f * k * t(d)) * np.exp(-t(d) / (tau / (0.6 + 0.4 * k))) for k, a in ((1, 0.9), (2, 0.8), (3, 0.55), (4, 0.35), (5, 0.2)))), 0.002, 0.05)
S['mini_bois_derriere'] = pose(1.0, [(0.0, _pz(146.8, 0.3, 0.12), 0.8), (0.14, _pz(146.8, 0.3, 0.12), 0.8), (0.28, _pz(207.7, 0.7, 0.32), 0.95), (0.28, _pz(415.3, 0.7, 0.22), 0.4)])
# la caméra se retourne vers ton nez : un petit moteur, deux bips contents
S['mini_bois_selfie'] = pose(0.85, [(0.0, env(glisse(260, 540, 0.32, (1, 0.7, 0.5, 0.35)) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 46 * t(0.32)))), 0.02, 0.05), 0.3), (0.33, _cran(84, 0.7, 1.4), 0.5), (0.44, env(ton(1568, 0.09, None, (1, 0.15)), 0.004, 0.03), 0.5), (0.58, env(ton(2093, 0.13, None, (1, 0.15)), 0.004, 0.05), 0.5)])
# la bande tourne, la bande s'arrête : un bip, un déclic
S['mini_bois_rec'] = pose(0.2, [(0.0, _cran(85, 0.5, 1.6), 0.4), (0.02, env(ton(1318, 0.1, None, (1, 0.12)), 0.004, 0.04), 0.5)])
S['mini_bois_stop'] = pose(0.2, [(0.0, _cran(86, 0.6, 1.2), 0.6), (0.03, env(ton(880, 0.08, None, (1, 0.12)), 0.004, 0.04), 0.35)])
# ses doigts : dix petites branches qui se plient, et elle se racle la gorge
S['mini_bois_doigts'] = pose(1.35, [(0.05 * k + 0.012 * (k * 3 % 4), _brindille(50 + k, 0.9 + 0.17 * (k * 7 % 5)), 0.24 + 0.02 * k) for k in range(10)] + [(0.0, env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(44 + 26 * np.sin(2 * np.pi * 1.3 * t(0.55)) ** 2) / SR)), 420, 2400), 0.05, 0.15), 0.24),
                                    (0.56, env(gorge(0.17, [[0, 250], [1, 232]], [[0, 300], [1, 280]], [[0, 1000], [1, 900]], 1690, 0.35, 0.02), 0.012, 0.05), 0.85), (0.83, env(gorge(0.34, [[0, 262], [0.4, 285], [1, 214]], [[0, 310], [1, 270]], [[0, 1050], [1, 850]], 1692, 0.3, 0.02), 0.012, 0.12), 0.95)])
# la craie copie une lettre
S['mini_bois_craie'] = pose(0.24, [(0.0, _bois(1250), 0.3), (0.015, env(filtre(bruit(0.09, 1695), 2300, 8800) * (0.6 + 0.4 * np.sin(2 * np.pi * 62 * t(0.09))), 0.006, 0.03), 0.5), (0.12, env(filtre(bruit(0.07, 1696), 2600, 9200), 0.006, 0.03), 0.32)])
# la caméra tombe dans les feuilles, rebondit, et filme encore
S['mini_bois_tombe'] = pose(1.2, [(d, _masse(20 + k, 0.22, 165 - 12 * k), g) for k, (d, g) in enumerate(((0.0, 1.0), (0.24, 0.55), (0.37, 0.3)))] + [(d, _cran(87 + k, 1.2, 0.8 + 0.1 * k), g) for k, (d, g) in enumerate(((0.0, 0.9), (0.05, 0.4), (0.24, 0.5), (0.37, 0.25)))] + [(d, _feuilles(20 + k, 0.36), g) for k, (d, g) in enumerate(((0.02, 0.6), (0.26, 0.4), (0.4, 0.3)))])
S['mini_bois_neige'] = pose(0.75, [(0.0, env(filtre(bruit(0.7, 1700), 1000, 9000) * (0.65 + 0.35 * np.sign(np.sin(2 * np.pi * 25 * t(0.7)))) * np.interp(t(0.7), [0, 0.45, 0.7], [1, 0.7, 0]), 0.004, 0.1), 0.55), (0.0, env(ton(100, 0.6, 0.3, (1, 0.7, 0.5, 0.4, 0.3)), 0.01, 0.2), 0.16)])
# au coin, elle renifle, deux fois, et elle boude
S['mini_bois_renifle'] = pose(1.75, [(d, env(filtre(bruit(0.17, 1710 + k), 900, 4200) * np.linspace(0.2, 1, int(0.17 * SR)) ** 1.5, 0.02, 0.03), g) for k, (d, g) in enumerate(((0.0, 0.6), (0.24, 0.8)))] + [(0.62, env(gorge(0.62, [[0, 470], [0.2, 540], [1, 300]], [[0, 330], [1, 290]], [[0, 1300], [1, 950]], 1715, 0.28, 0.06), 0.02, 0.2), 0.8), (1.4, env(filtre(bruit(0.14, 1716), 1000, 4000) * np.linspace(0.2, 1, int(0.14 * SR)), 0.02, 0.03), 0.4)])

# ---- lot 12 : la Chaîne Fantôme
# la neige d'une vieille télé (un souffle haché par le balayage), le verre bombé sous une patte, et le haut-parleur de quinze centimètres d'où sortent les émissions
_neige = lambda d, g, lo=900, hi=8200: filtre(bruit(d, 1800 + g), lo, hi) * (0.62 + 0.38 * np.sign(np.sin(2 * np.pi * 50 * t(d))))
_verre = lambda f, d=0.25: env(ton(f, d, 0.05, (1, 0.0, 0.3)) + 0.5 * ton(f * 2.32, d, 0.03, (1,)) + 0.25 * ton(f * 4.25, d, 0.014, (1,)), 0.001, 0.05)
_hp = lambda x: filtre(np.tanh(1.4 * x), 240, 4300)
_om = lambda f, d: env(sum(a * np.sin(2 * np.pi * f * k * t(d) + 0.12 * k * np.sin(2 * np.pi * 6.4 * t(d))) for k, a in ((1, 1.0), (2, 0.6), (3, 0.22), (4, 0.34), (6, 0.12))), 0.008, 0.05)
# « hop » : un bouchon, le drap qui claque trois fois, et deux notes contentes
S['mini_chaine_pop'] = pose(1.15, [(0.0, env(glisse(150, 760, 0.075, (1, 0.35)) * decay(0.075, 0.05), 0.001, 0.02), 1.2), (0.0, env(filtre(bruit(0.05, 1820), 600, 7000) * decay(0.05, 0.008)), 0.8), (0.03, env(_neige(0.3, 1) * decay(0.3, 0.09), 0.002, 0.1), 0.35)]
                                 + [(0.07 + 0.075 * k, env(filtre(bruit(0.09, 1821 + k), 180, 2300) * np.sin(np.pi * np.linspace(0, 1, int(0.09 * SR)) ** 0.5) ** 2, 0.004, 0.03), 0.75 - 0.17 * k) for k in range(3)]
                                 + [(0.1, cloche(784, 0.9, 0.26), 0.42), (0.21, cloche(1174.7, 0.9, 0.3), 0.42)])
# un numéro s'allume : une grosse touche de bakélite, l'ampoule, le transformateur
S['mini_chaine_bouton'] = pose(0.55, [(0.0, _cran(90, 1.3, 0.8), 1.0), (0.045, _cran(91, 0.8, 1.25), 0.6), (0.05, env(ton(100, 0.45, 0.2, (1, 0.7, 0.6, 0.4, 0.3)), 0.01, 0.15), 0.2), (0.05, cloche(1568, 0.45, 0.12), 0.22)])
# la molette : deux crans
S['mini_chaine_clac'] = pose(0.3, [(0.0, _cran(92, 1.6, 0.55), 1.0), (0.0, _masse(60, 0.14, 150), 0.6), (0.085, _cran(93, 1.4, 0.65), 0.8), (0.09, env(ton(1210, 0.18, 0.05, (1, 0.4, 0.3)), 0.002, 0.05), 0.12)])
# ce que passe chaque chaîne : la météo et son petit orgue ; la soupe qui bout, et une trompette bouchée ; le téléachat et sa caisse ; la course d'escargots, sonnée au ralenti ; l'avis de recherche ; la mire
S['mini_chaine_image_0'] = pose(1.5, [(0.0, _hp(pose(1.4, [(x, _om(f, d), 0.4) for x, f, d in ((0.0, 523.3, 0.12), (0.13, 659.3, 0.12), (0.26, 784.0, 0.12), (0.39, 880.0, 0.12), (0.52, 784.0, 0.55))] + [(0.52, _om(f, 0.55), 0.2) for f in (329.6, 523.3)])), 0.75), (0.55, env(filtre(bruit(0.9, 1830), 420, 1500) * np.sin(np.pi * np.linspace(0, 1, int(0.9 * SR))) ** 2, 0.1, 0.3), 0.3)])
S['mini_chaine_image_1'] = pose(1.5, [(0.02 + 0.105 * k + 0.03 * (k * 5 % 3), _goutte(230 + 47 * (k * 7 % 6), 0.1), 0.5) for k in range(13)] + [(0.0, env(filtre(bruit(1.4, 1831), 200, 900) * (0.7 + 0.3 * np.sin(2 * np.pi * 9 * t(1.4))), 0.1, 0.4), 0.12), (0.25, _hp(_wa(392, 0.32)), 0.5), (0.62, _hp(_wa(311.1, 0.6)), 0.5)])
S['mini_chaine_image_2'] = pose(1.5, [(0.085 * k, lame(f, 0.7, 0.3), 0.42) for k, f in enumerate((523.3, 659.3, 784.0, 1046.5, 1318.5))] + [(0.62, _cran(94, 1.2, 0.9), 0.6), (0.68, cloche(2093, 0.8, 0.3) + 0.8 * cloche(2637, 0.8, 0.26), 0.32), (0.74, env(filtre(bruit(0.16, 1832), 500, 3500) * decay(0.16, 0.05)), 0.4)])
def _lent(f, d, k): return _hp(env(sum(np.tanh(1.3 * np.sin(2 * np.pi * np.cumsum(f * h * (1 - 0.012 * k - 0.05 * (t(d) / d) ** 2 * k / 3)) / SR)) * a for h, a in ((1, 1.0), (2, 0.55), (3, 0.4), (4, 0.2))), 0.02, 0.06))
S['mini_chaine_image_3'] = pose(1.55, [(x, _lent(f, d, k), 0.4) for k, (x, f, d) in enumerate(((0.0, 392.0, 0.12), (0.13, 523.3, 0.13), (0.28, 659.3, 0.16), (0.47, 784.0, 0.22), (0.73, 659.3, 0.7)))] + [(0.5, env(foule(0.7, 170, 150, ((350, 620, 1.0), (760, 1050, 0.6)), 1833, 14), 0.15, 0.4) * 0.12, 0.6)])
S['mini_chaine_image_4'] = pose(1.6, [(0.0, _hp(orgue(220, 0.7) + 0.8 * orgue(261.6, 0.7) + 0.7 * orgue(329.6, 0.7)), 0.4), (0.7, _hp(orgue(207.7, 0.85) + 0.8 * orgue(246.9, 0.85) + 0.7 * orgue(329.6, 0.85, 5.5, 0.006)), 0.42), (0.0, env(filtre(bruit(1.5, 1834), 260, 900), 0.3, 0.6), 0.1)] + [(x, _bois(980), 0.25) for x in (0.05, 0.55, 1.05)])
S['mini_chaine_image_5'] = pose(1.2, [(0.0, _hp(env(ton(1000, 1.1, None, (1, 0.05, 0.08)), 0.01, 0.04)), 0.4), (0.0, env(ton(100, 1.15, None, (1, 0.6, 0.5, 0.3)), 0.02, 0.05), 0.12)])
# une chaise de plus sur la pile ; elle sort de la télé en ressort de matelas ; elle sautille sur ses quatre pieds
S['mini_chaine_chaise'] = pose(0.55, [(0.0, _bois(395), 0.9), (0.0, _masse(61, 0.16, 170), 0.5), (0.07, _bois(520), 0.7), (0.12, _bois(445), 0.55), (0.2, _bois(560), 0.35), (0.25, _bois(480), 0.25), (0.02, env(filtre(np.sign(glisse(210, 260, 0.22, (1,))), 700, 2400) * np.linspace(1, 0.2, int(0.22 * SR)), 0.02, 0.08), 0.1)])
_boing = lambda f, d: env(np.sin(2 * np.pi * np.cumsum(f * (1 + 0.42 * np.exp(-t(d) / 0.16) * np.sin(2 * np.pi * 15 * t(d))) * (1 + 0.5 * t(d))) / SR) + 0.4 * np.sin(4 * np.pi * np.cumsum(f * (1 + 0.42 * np.exp(-t(d) / 0.16) * np.sin(2 * np.pi * 15 * t(d))) * (1 + 0.5 * t(d))) / SR), 0.003, 0.2) * decay(d, d * 0.45)
S['mini_chaine_chaise_sort'] = pose(1.0, [(0.0, env(_neige(0.26, 2) * decay(0.26, 0.07), 0.001, 0.08), 0.8), (0.0, _masse(62, 0.25, 130), 0.9), (0.03, _boing(196, 0.75), 0.55)] + [(0.05 + 0.09 * k, _bois(360 + 61 * (k * 3 % 5)), 0.55 - 0.06 * k) for k in range(6)])
S['mini_chaine_sautille'] = pose(0.3, [(0.0, _bois(430), 0.9), (0.022, _bois(505), 0.6), (0.0, _masse(63, 0.1, 190), 0.5), (0.05, env(glisse(640, 980, 0.1, (1, 0.5, 0.3)), 0.01, 0.05), 0.16)])
# l'ange tout nu se sauve : douze petits pieds sur un tapis
S['mini_chaine_pieds'] = pose(1.35, [(sum(0.125 - 0.0035 * j for j in range(k)), env(filtre(bruit(0.05, 1840 + k), 500, 3400) * decay(0.05, 0.011)) + 0.8 * env(glisse(330 + 60 * (k % 2), 210, 0.05) * decay(0.05, 0.016), 0.001, 0.01), 0.85 - 0.05 * k) for k in range(12)])
# il se moque : cinq « hou », dans un drap, par le haut-parleur de la télé
S['mini_chaine_rire'] = env(echo(filtre(pose(1.15, [(x, env(gorge(d, [[0, f * 0.86], [0.35, f * 1.08], [1, f]], [[0, 340], [1, 360]], [[0, 820], [1, 900]], 1850 + k, 0.24, 0.03), 0.02, 0.05), 0.9) for k, (x, d, f) in enumerate(((0.0, 0.13, 392), (0.17, 0.13, 415), (0.34, 0.13, 440), (0.51, 0.13, 466), (0.68, 0.4, 554)))]), 260, 3600), 0.09, 3, 0.35)[:int(1.4 * SR)], 0.004, 0.25)
# le jus : l'étincelle, le ronflement de la prise, et ça crépite
S['mini_chaine_jus'] = pose(0.75, [(0.0, env(filtre(bruit(0.03, 1860), 1500, 10500) * decay(0.03, 0.006)), 0.7), (0.0, env(filtre(np.sign(np.sin(2 * np.pi * 100 * t(0.55) + 1.5 * np.sin(2 * np.pi * 13 * t(0.55)))) * (0.6 + 0.4 * bruit(0.55, 1861)), 380, 5200) * decay(0.55, 0.2), 0.001, 0.15), 1.0), (0.0, env(glisse(2600, 380, 0.16, (1, 0.6, 0.4)) * decay(0.16, 0.06)), 0.3)]
                               + [(0.05 + 0.058 * k + 0.02 * (k * 5 % 3), env(filtre(bruit(0.02, 1862 + k), 2200, 10500) * decay(0.02, 0.003)), 0.8 - 0.06 * k) for k in range(10)])
# une patte se pose dans la neige ; une patte se pose sur quelqu'un (l'écran monte d'un cran pour chaque patte de plus)
S['mini_chaine_patte'] = pose(0.24, [(0.0, _verre(262, 0.2), 0.7), (0.0, env(filtre(bruit(0.05, 1880), 300, 2600) * decay(0.05, 0.014)), 0.6), (0.01, env(_neige(0.16, 3, 1800, 7000) * decay(0.16, 0.05), 0.002, 0.05), 0.22)])
S['mini_chaine_touche'] = pose(0.5, [(0.0, _verre(440, 0.3), 0.8), (0.0, env(filtre(bruit(0.05, 1881), 300, 3200) * decay(0.05, 0.012)), 0.6), (0.02, lame(659.3, 0.45, 0.16), 0.5), (0.03, env(gorge(0.13, [[0, 420], [1, 640]], [[0, 360], [1, 420]], [[0, 900], [1, 1100]], 1882, 0.2, 0.02), 0.01, 0.04), 0.4)])
# « Ici ! » : on toque deux fois au carreau, et le doigt couine
S['mini_chaine_ici'] = pose(0.5, [(0.0, _verre(988, 0.2), 0.9), (0.11, _verre(988, 0.25), 1.0), (0.0, env(filtre(bruit(0.02, 1884), 1200, 6000) * decay(0.02, 0.004)), 0.5), (0.11, env(filtre(bruit(0.02, 1885), 1200, 6000) * decay(0.02, 0.004)), 0.5), (0.2, _coin(1180, 0.16), 0.14)])
# quelque chose glisse derrière la neige : le souffle se creuse, et presque un mot
S['mini_chaine_souffle'] = pose(0.75, [(0.0, env(sum(g * filtre(bruit(0.7, 1886 + k), lo, hi) * np.exp(-((t(0.7) - c_) / 0.12) ** 2) for k, (lo, hi, c_, g) in enumerate(((380, 760, 0.2, 1.0), (700, 1250, 0.34, 0.9), (1150, 2100, 0.46, 0.6), (420, 820, 0.52, 0.7)))), 0.04, 0.12), 0.9), (0.08, env(glisse(311, 262, 0.5, (1, 0.12)) * np.sin(np.pi * np.linspace(0, 1, int(0.5 * SR))) ** 2, 0.05, 0.1), 0.14)])
# une main sort de l'écran : la neige gonfle, cinq doigts tâtent le verre par-dehors, et ça repart d'un coup
S['mini_chaine_main'] = pose(2.85, [(0.0, env(_neige(2.55, 4, 700, 6500) * np.interp(t(2.55), [0, 0.9, 2.3, 2.55], [0.05, 0.8, 0.45, 0.0]), 0.05, 0.05), 0.3), (0.2, env(glisse(82, 124, 1.0, (1, 0.6, 0.4, 0.2)) * np.sin(np.pi * np.linspace(0, 1, SR)) ** 2, 0.1, 0.2), 0.45)]
                                + [(1.02 + 0.06 * k + 0.012 * (k * 3 % 4), _verre(520 + 70 * (k * 2 % 5), 0.16), 0.45) for k in range(5)] + [(1.55 + 0.075 * k, _verre(560 + 60 * (k * 3 % 4), 0.16), 0.4) for k in range(4)] + [(0.95 + 0.05 * k, _brindille(80 + k, 0.8 + 0.09 * k), 0.22) for k in range(4)]
                                + [(1.92, _coin(700, 0.24), 0.12), (2.38, env(filtre(bruit(0.2, 1890), 400, 5200) * np.linspace(0.2, 1, int(0.2 * SR)) ** 2, 0.02, 0.01), 0.55), (2.58, env(glisse(260, 620, 0.06, (1, 0.4)) * decay(0.06, 0.04), 0.001, 0.02), 0.9)])
# on éteint : le gros bouton, l'image qui s'écrase, l'électricité qui reste dans le verre
S['mini_chaine_eteint'] = pose(1.7, [(0.0, _cran(95, 1.6, 0.6), 1.0), (0.0, _masse(64, 0.3, 120), 0.9), (0.03, env(glisse(5200, 160, 0.42, (1, 0.35)) * decay(0.42, 0.16), 0.002, 0.08), 0.3), (0.06, env(filtre(bruit(1.2, 1891), 2400, 9500) * decay(1.2, 0.26), 0.01, 0.4), 0.28)]
                                  + [(0.3 + 0.09 * k + 0.05 * (k * 5 % 4), env(filtre(bruit(0.012, 1892 + k), 2500, 10500) * decay(0.012, 0.002)), 0.45 - 0.03 * k) for k in range(12)])
# la télé avale les meubles : tout est aspiré, le bois s'entrechoque de plus en plus haut, elle déglutit, et elle rote
_asp = t(1.15); S['mini_chaine_avale'] = pose(2.5, [(0.0, env(sum(filtre(bruit(1.15, 1905 + k), lo, hi) * np.exp(-((_asp - c_) / 0.3) ** 2) for k, (lo, hi, c_) in enumerate(((120, 420, 0.3), (380, 1100, 0.6), (900, 2800, 0.85), (2200, 7000, 1.05)))), 0.05, 0.03), 0.8), (0.0, env(glisse(48, 330, 1.12, (1, 0.6, 0.4, 0.2)) * np.linspace(0.2, 1, int(1.12 * SR)), 0.05, 0.02), 0.4)]
                                  + [(0.18 + 0.94 * (1 - (1 - k / 11) ** 1.4), _bois(300 + 58 * k), 0.4 + 0.02 * k) for k in range(12)]
                                  + [(1.16, env(glisse(420, 95, 0.16, (1, 0.5, 0.2)) * decay(0.16, 0.09), 0.004, 0.04), 1.0), (1.36, env(glisse(300, 80, 0.14, (1, 0.5, 0.2)) * decay(0.14, 0.08), 0.004, 0.04), 0.7),
                                     (1.72, env(gorge(0.6, [[0, 92], [0.4, 116], [1, 70]], [[0, 480], [0.5, 620], [1, 420]], [[0, 1050], [0.5, 1180], [1, 900]], 1910, 0.3, 0.12), 0.02, 0.14), 0.95)])

# ---- Pas Très Brillant : un tricycle, un hôtel, et une vague de soupe à la tomate
_timbre = lambda f, d=0.5: env(ton(f, d, 0.16, (1, 0.35)) + 0.7 * ton(f * 1.262, d, 0.12, (1, 0.3)) + 0.35 * ton(f * 2.71, d, 0.05, (1,)), 0.001, 0.08)   # le petit chapeau d'une sonnette
_glou = lambda f, d=0.12: env(glisse(f * 0.8, f * 2.1, d, (1, 0.35)) * np.sin(np.pi * np.linspace(0, 1, int(d * SR)) ** 0.7), 0.004, 0.03)   # une bulle épaisse qui remonte et crève
_fourchette = lambda k, d=0.4: env(sum(a * ton(f * (1 + 0.031 * (k * 3 % 7)), d, q, (1,)) for f, q, a in ((2140, 0.11, 0.7), (3370, 0.09, 1.0), (5120, 0.05, 0.6), (7350, 0.025, 0.35))) + 0.8 * np.pad(filtre(bruit(0.012, 2400 + k), 2500, 11000), (0, int(d * SR) - int(0.012 * SR))), 0.0005, 0.06)
# les roues, une demi-seconde à la fois (l'écran les enchaîne, les bords se recouvrent) : sourdes sur la moquette, creuses sur le parquet, une latte après l'autre
_creux = lambda f, k: env(ton(f, 0.11, 0.022, (1, 0.6, 0.45, 0.2)) + 0.8 * np.pad(filtre(bruit(0.03, 2420 + k), 260, 3000) * decay(0.03, 0.007), (0, int(0.11 * SR) - int(0.03 * SR))), 0.001, 0.03)
# le rouleau de moquette qui se déroule (au combat d'après) : un froufrou qui ralentit, tour après tour, et le bout qui retombe
_v = t(0.95); _tours = np.cumsum(np.interp(_v, [0, 0.95], [17, 6])) / SR; S['mini_tricycle_deroule'] = pose(1.15, [(0.0, env(filtre(bruit(0.95, 2900), 160, 1500) * (0.35 + 0.65 * np.abs(np.sin(np.pi * _tours)) ** 1.6) * np.interp(_v, [0, 0.12, 0.7, 0.95], [0.5, 1, 0.75, 0.2]) + 0.35 * filtre(bruit(0.95, 2901), 1500, 5200) * np.abs(np.sin(np.pi * _tours)) ** 4, 0.03, 0.12), 0.8), (0.9, _masse(78, 0.16, 150), 0.7), (0.9, env(filtre(bruit(0.14, 2902), 200, 1800) * decay(0.14, 0.03)), 0.6)])
S['mini_tricycle_tapis'] = env(pose(0.62, [(0.0, filtre(bruit(0.62, 2415), 70, 420), 1.0), (0.0, filtre(bruit(0.62, 2416), 420, 1100) * (0.6 + 0.4 * np.sin(2 * np.pi * 6.4 * t(0.62))), 0.35), (0.27, _coin(1510, 0.16), 0.12)]), 0.12, 0.12)
S['mini_tricycle_parquet'] = pose(0.62, [(0.0, env(filtre(bruit(0.62, 2417), 110, 900) * (0.7 + 0.3 * np.sin(2 * np.pi * 19 * t(0.62))) + 0.5 * filtre(bruit(0.62, 2418), 900, 2600) * (0.55 + 0.45 * np.sin(2 * np.pi * 31 * t(0.62))), 0.12, 0.12), 0.5)] + [(0.02 + 0.125 * i + d, _creux(f * (1 + 0.04 * (i * 3 % 4)), 2 * i + j), g) for i in range(4) for j, (d, f, g) in enumerate(((0.0, 214, 1.0), (0.034, 262, 0.7)))])
# la pédale : le pignon, et un petit grincement de selle
S['mini_tricycle_pedale'] = pose(0.26, [(0.0, _cran(100, 0.8, 1.25), 0.8), (0.055, _cran(101, 0.6, 1.5), 0.55), (0.0, _masse(70, 0.12, 170), 0.5), (0.03, env(filtre(np.sign(glisse(330, 410, 0.12, (1,))), 700, 2600) * (0.5 + 0.5 * np.sin(2 * np.pi * 37 * t(0.12))), 0.02, 0.04), 0.14)])
# la sonnette : le pouce, deux fois
S['mini_tricycle_sonnette'] = pose(1.15, [(x + 0.043 * k, _timbre(1865 * (1.0 if k % 2 else 1.012), 0.55), 0.42 - 0.03 * k) for x in (0.0, 0.31) for k in range(6)] + [(x + 0.02 * k, _cran(102 + k, 0.4, 2.0), 0.16) for x in (0.0, 0.31) for k in range(8)])
# les pattes changent de commande : la pancarte se retourne, on se bouscule, chacun attrape la sienne
S['mini_tricycle_change'] = pose(0.62, [(0.0, env(filtre(bruit(0.2, 2430), 700, 5200) * np.sin(np.pi * np.linspace(0, 1, int(0.2 * SR)) ** 0.8) ** 2, 0.02, 0.05), 0.6), (0.17, env(filtre(bruit(0.08, 2431), 280, 3800) * decay(0.08, 0.016)), 1.0), (0.17, _masse(71, 0.13, 210), 0.6)]
                                          + [(0.22 + 0.055 * k, env(filtre(bruit(0.05, 2432 + k), 380, 2300) * decay(0.05, 0.012)), 0.45 - 0.07 * k) for k in range(4)] + [(0.2, cloche(988, 0.4, 0.12), 0.2)])
# le virage : le caoutchouc qui crie, et tout ce qui se décroche un peu sur un vieux tricycle
_v = t(0.55); S['mini_tricycle_virage'] = pose(0.85, [(0.0, env(filtre(np.tanh(2.4 * np.sin(2 * np.pi * np.cumsum(np.interp(_v, [0, 0.1, 0.45, 0.55], [760, 1130, 980, 820]) * (1 + 0.035 * np.sign(np.sin(2 * np.pi * 43 * _v)))) / SR)) + 0.5 * bruit(0.55, 2440), 620, 4200), 0.05, 0.14), 0.5)]
                                          + [(0.05 + 0.07 * k + 0.02 * (k * 3 % 2), _cran(110 + k, 0.7, 1.3 + 0.1 * (k * 2 % 3)), 0.32) for k in range(6)] + [(0.52, _masse(72, 0.18, 130), 0.7), (0.5, _timbre(1865, 0.3), 0.12)])
# on frotte le mur : la plinthe racle, et les boiseries défilent
S['mini_tricycle_frotte'] = pose(0.42, [(0.0, env(filtre(bruit(0.42, 2445), 320, 3300) * (0.45 + 0.55 * np.sign(np.sin(2 * np.pi * 33 * t(0.42) + 2 * np.sin(2 * np.pi * 5 * t(0.42))))), 0.05, 0.1), 0.6)] + [(0.05 + 0.11 * k, _bois(300 + 40 * (k % 2)), 0.6) for k in range(3)])
# BADABOUM : le chariot de ménage. La tôle, le seau, et toutes les savonnettes de l'étage
S['mini_tricycle_boum'] = pose(1.75, [(0.0, _masse(73, 0.35, 125), 1.0), (0.0, _tole(41), 0.8), (0.11, _tole(43, 0.8), 0.6), (0.27, _tole(46, 0.9), 0.45), (0.3, env(ton(412, 0.7, 0.2, (1, 0.0, 0.5, 0.0, 0.3)) * (0.7 + 0.3 * np.sin(2 * np.pi * 8 * t(0.7)))), 0.28)]
                                        + [(0.16 + 0.095 * k * (1 - 0.02 * k) + 0.03 * (k * 5 % 3), _bois(560 + 74 * (k * 4 % 7)), 0.62 - 0.042 * k) for k in range(13)] + [(0.34, env(filtre(bruit(0.5, 2450), 1700, 8000) * decay(0.5, 0.16), 0.02, 0.1), 0.2)])
# DZING : la cloche du service d'étage tombe du plateau, et tourne sur son bord comme une pièce, de plus en plus vite
_v = t(1.62); _bord = 0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(np.interp(_v, [0, 0.25, 1.35], [3.2, 5.5, 21])) / SR)
S['mini_tricycle_cloche'] = pose(1.8, [(0.0, _fourchette(9, 0.3), 0.5), (0.0, env(sum(a * ton(f, 1.62, q, (1,)) for f, a, q in ((655, 0.8, 0.8), (1390, 0.8, 0.7), (2470, 0.55, 0.45), (3890, 0.3, 0.3))) * (1 - 0.7 * _bord) * np.interp(_v, [0, 1.2, 1.4, 1.62], [1, 0.62, 0.04, 0]), 0.001, 0.05), 0.75), (1.4, _cran(120, 1.2, 1.4), 0.5), (0.1, _fourchette(12), 0.2), (0.2, _fourchette(15), 0.16)])
# MRAOU : Salem dormait. Le bond, le cri, les griffes sur le parquet, et ce qu'il en pense
S['mini_tricycle_salem'] = pose(1.35, [(0.0, env(gorge(0.52, [[0, 430], [0.2, 880], [0.6, 760], [1, 390]], [[0, 420], [0.25, 1050], [0.7, 880], [1, 460]], [[0, 1900], [0.3, 1750], [1, 1050]], 2455, 0.16, 0.05), 0.015, 0.08), 1.0), (0.5, env(filtre(bruit(0.42, 2456), 2300, 9000) * np.sin(np.pi * np.linspace(0, 1, int(0.42 * SR)) ** 0.5), 0.02, 0.2), 0.34)]
                                         + [(0.5 + 0.062 * k, env(filtre(bruit(0.025, 2457 + k), 1300, 7000) * decay(0.025, 0.005)), 0.5 - 0.04 * k) for k in range(9)])
# AÏE, LE MUR : le mur, le ressort de la selle, le cadre du fondateur qui se balance à son clou
S['mini_tricycle_mur'] = pose(1.7, [(0.0, _masse(74, 0.45, 110), 1.0), (0.0, env(filtre(bruit(0.16, 2470), 200, 3600) * decay(0.16, 0.035)), 0.9), (0.02, _tole(48, 0.7), 0.5), (0.06, _boing(172, 0.9), 0.5), (0.03, _timbre(1865, 0.4), 0.2)]
                                       + [(0.5 + 0.2 * k, env(filtre(np.sign(glisse(210 + 40 * (k % 2), 260 + 40 * (k % 2), 0.13, (1,))), 500, 2100), 0.03, 0.05), 0.17 - 0.03 * k) for k in range(5)])
# les jumelles : l'air dont on se moque dans toutes les cours de récréation, à deux voix qui ne tombent pas tout à fait ensemble
def _duo(notes, graine):
    x = np.zeros(int(2.7 * SR))
    for v, (faux, retard) in enumerate(((1.0, 0.0), (1.026, 0.022))):
        h = 0.0
        for k, (f, d) in enumerate(notes):
            y = env(gorge(d * 0.92, [[0, f * faux * 0.95], [0.16, f * faux * 1.01], [1, f * faux * (0.985 if k < 4 else 0.94)]], [[0, 300], [0.2, 640], [1, 560]], [[0, 1250], [0.25, 1450], [1, 1350]], graine + 10 * v + k, 0.2, 0.012), 0.03, 0.05 if k < 4 else 0.4)
            i = int((h + retard) * SR); x[i:i + len(y)] += y; h += d
    return x
S['mini_tricycle_jumelles'] = pose(2.9, [(0.0, echo(filtre(_duo(((587.3, 0.25), (493.9, 0.25), (659.3, 0.3), (587.3, 0.25), (493.9, 0.95)), 2480), 260, 5200), 0.14, 3, 0.33)[:int(2.9 * SR)], 0.6)])
# les couverts : quatre fourchettes, un couteau qu'on affûte, et une cuillère qui tape au bord de l'assiette
S['mini_tricycle_couverts'] = pose(1.5, [(x, _fourchette(k), g) for k, (x, g) in enumerate(((0.0, 0.5), (0.09, 0.4), (0.16, 0.5), (0.31, 0.35)))] + [(0.46, env(filtre(bruit(0.34, 2508), 3200, 10500) * np.linspace(0.25, 1, int(0.34 * SR)) ** 2 + 0.25 * glisse(3100, 4700, 0.34, (1, 0.4)) * np.linspace(0, 1, int(0.34 * SR)), 0.03, 0.03), 0.42), (0.8, _fourchette(20, 0.6), 0.45), (1.0, _verre(1320, 0.3), 0.6), (1.16, _verre(1320, 0.3), 0.5)])
# la soupe, tout près : elle clapote, elle glougloute, les vermicelles s'entrechoquent
_v = t(1.75); S['mini_tricycle_soupe'] = env(pose(1.75, [(0.0, filtre(bruit(1.75, 2510), 90, 620) * (0.55 + 0.3 * np.sin(2 * np.pi * 1.15 * _v) + 0.15 * np.sin(2 * np.pi * 3.3 * _v)), 0.75), (0.0, filtre(bruit(1.75, 2511), 620, 2100) * (0.5 + 0.5 * np.sin(2 * np.pi * 1.15 * _v - 0.9)) ** 2, 0.3)]
                                         + [(0.06 + 0.115 * k + 0.05 * (k * 5 % 3), _glou(118 + 34 * (k * 7 % 6), 0.1 + 0.015 * (k % 4)), 0.95 - 0.1 * (k * 3 % 4)) for k in range(14)] + [(0.1 + 0.19 * k + 0.04 * (k * 3 % 4), _bois(1150 + 130 * (k * 3 % 5)), 0.12) for k in range(8)]), 0.2, 0.3)
# l'ascenseur : une petite cloche polie, les deux portes, et quelque chose qui pousse derrière
S['mini_tricycle_ascenseur'] = pose(1.75, [(0.0, cloche(1174.7, 1.2, 0.42), 0.6), (0.3, env(filtre(bruit(0.75, 2515), 160, 1500) * (0.7 + 0.3 * np.sin(2 * np.pi * 14 * t(0.75))) * np.sin(np.pi * np.linspace(0, 1, int(0.75 * SR)) ** 0.7), 0.05, 0.1), 0.55), (0.3, env(glisse(74, 128, 0.75, (1, 0.7, 0.5, 0.3)), 0.1, 0.15), 0.3), (1.02, _tole(50, 0.5), 0.5), (1.02, _masse(75, 0.25, 120), 0.6), (0.7, env(filtre(bruit(1.0, 2516), 60, 480) * np.linspace(0, 1, SR) ** 2, 0.1, 0.03), 0.8)])
# elle déborde : le souffle, la masse, et l'éclaboussure qui retombe en vermicelles
_v = t(2.3); S['mini_tricycle_flot'] = pose(2.6, [(0.0, env(sum(filtre(bruit(2.3, 2520 + k), lo, hi) * np.exp(-((_v - c_) / l) ** 2) for k, (lo, hi, c_, l) in enumerate(((60, 260, 0.45, 0.55), (180, 900, 0.5, 0.42), (700, 3200, 0.55, 0.3), (2400, 8500, 0.62, 0.2), (150, 700, 1.35, 0.5)))), 0.05, 0.4), 0.85), (0.12, env(glisse(120, 44, 0.9, (1, 0.6, 0.35)) * decay(0.9, 0.35), 0.05, 0.2), 0.8)]
                                         + [(0.75 + 0.085 * k + 0.03 * (k * 5 % 3), _glou(130 + 41 * (k * 5 % 7), 0.12), 0.85 - 0.04 * k) for k in range(15)] + [(0.7 + 0.06 * k + 0.03 * (k * 7 % 4), _bois(980 + 190 * (k * 5 % 6)), 0.32 - 0.012 * k) for k in range(20)])
# la sortie : la barre de secours, les deux battants contre le mur, et le froid qui entre
S['mini_tricycle_sortie'] = pose(1.5, [(0.0, _cran(125, 1.6, 0.7), 1.0), (0.05, _tole(52, 0.6), 0.6), (0.16, _masse(76, 0.35, 115), 1.0), (0.16, env(filtre(bruit(0.2, 2530), 180, 2600) * decay(0.2, 0.045)), 0.8), (0.23, _masse(77, 0.3, 135), 0.7), (0.2, env(filtre(bruit(1.25, 2531), 420, 3600) * np.sin(np.pi * np.linspace(0, 1, int(1.25 * SR)) ** 0.5) ** 2, 0.08, 0.5), 0.4)])
# le vent de la montagne, qui siffle dans les cheminées de l'hôtel
_v = t(3.4); _raf = 0.5 + 0.34 * np.sin(2 * np.pi * 0.42 * _v - 0.9) + 0.16 * np.sin(2 * np.pi * 1.13 * _v)
S['mini_tricycle_vent'] = env(sum(filtre(bruit(3.4, 2535 + k), lo, hi) * np.clip(_raf, 0.05, 1) ** q * a for k, (lo, hi, a, q) in enumerate(((160, 480, 0.7, 1.0), (480, 1150, 0.9, 2.2), (1150, 2900, 0.7, 3.6)))) + 0.3 * np.sin(2 * np.pi * np.cumsum(560 + 330 * _raf + 9 * np.sin(2 * np.pi * 5 * _v)) / SR) * _raf ** 3, 0.5, 1.2)
# la soupe gèle : un craquement qui court, de plus en plus haut, et un glaçon qui tinte
S['mini_tricycle_gele'] = pose(1.9, [(1.15 * (k / 26) ** 0.62, env(filtre(bruit(0.03, 2540 + k), 1500 + 130 * k, 11000) * decay(0.03, 0.0035)) + 0.5 * env(ton(1250 + 118 * k, 0.03, 0.007, (1, 0.5))), 0.8 - 0.014 * k) for k in range(27)] + [(0.0, env(filtre(bruit(1.1, 2570), 3800, 10500) * np.linspace(0, 1, int(1.1 * SR)) ** 2, 0.05, 0.05), 0.12), (1.16, _verre(1568, 0.6), 0.7), (1.17, ton(3136, 0.7, 0.22, (1, 0.3)), 0.3), (1.3, _verre(2093, 0.5), 0.4)])

# ---- Le Trésor du Borgne : un orgue en os, une pierre ronde, la marée qui monte, et une pancarte
_hz = lambda q: 440.0 * 2 ** (('C C# D D# E F F# G G# A A# B'.split().index(q[:-1]) - 9) / 12 + int(q[-1]) - 4)
def _grotte(x, d, part=0.3, tau=0.24, graine=2911):   # la grotte répond
    n = int(d * SR); y = np.zeros(n); y[:min(n, len(x))] = x[:n]; r = filtre(bruit(1.0, graine), 180, 3600) * decay(1.0, tau); r /= np.sqrt(np.sum(r ** 2)); return y + part * np.fft.irfft(np.fft.rfft(y, 2 * n) * np.fft.rfft(r, 2 * n), 2 * n)[:n]
def _os(f, d, chute=0.0, souffle=0.14):   # un tuyau taillé dans un os : il crachote, il sonne creux, et l'air tremble un peu
    z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 + 0.003 * np.sin(2 * np.pi * 5.3 * z + f)) * (1 - 0.03 * np.exp(-z / 0.022)) * (1 - chute * (z / d) ** 2)) / SR
    return env(sum(a * np.sin(k * ph) for k, a in ((1, 1.0), (2, 0.34), (3, 0.5), (4, 0.12), (5, 0.24), (7, 0.1), (9, 0.05))) + souffle * filtre(bruit(d, 2912 + int(f) % 40), 0.8 * f, min(9000, 5 * f)) * (0.35 + 3 * np.exp(-z / 0.03)), 0.014, 0.16)
_touche = lambda k: env(filtre(bruit(0.05, 2955 + k), 900, 6500) * decay(0.05, 0.006), 0.001, 0.02) + 0.7 * np.pad(_bois(980 + 60 * (k % 3)), (0, 0))[:int(0.05 * SR)]   # une dent qui s'enfonce
# un bon morceau : neuf accords, une marche plus haut chaque fois. Le dernier ouvre la porte, et il est en majeur.
_marches = ('D3 A3 D4', 'C#3 A3 E4', 'D3 A3 F4', 'C3 G3 C4 G4', 'F3 A3 C4 A4', 'G3 D4 G4 A#4', 'A3 F4 A4 C5', 'A3 E4 G4 C#5', 'D3 A3 D4 F#4 A4 D5')
for _k, _m in enumerate(_marches):
    _q = _m.split(); _d = 0.62 if _k < 8 else 1.5
    S['mini_borgne_accord_%d' % _k] = _grotte(pose(_d + 0.1, [(0.007 * j, _os(_hz(q), _d - 0.01 * j), (0.62 if j == len(_q) - 1 else 0.4) / (1 + 0.06 * len(_q))) for j, q in enumerate(_q)] + [(0.0, _touche(_k), 0.5), (0.02, _touche(_k + 5), 0.3), (_d - 0.02, _touche(_k + 9), 0.16)]), 1.35 if _k < 8 else 2.5)
# un mauvais : quatre dents à côté, et le soufflet qui se vide
S['mini_borgne_faux'] = _grotte(pose(1.3, [(0.004 * j, _os(_hz(q) * e, 1.15, 0.13 + 0.02 * j, 0.3), 0.36) for j, (q, e) in enumerate((('D3', 1.0), ('D#3', 1.012), ('G#3', 0.99), ('A3', 1.0), ('A#3', 1.02), ('E4', 0.985)))] + [(0.0, _touche(20), 0.6), (0.35, env(filtre(bruit(0.85, 2970), 240, 2100) * np.linspace(1, 0, int(0.85 * SR)) ** 1.4 * (0.6 + 0.4 * np.sin(2 * np.pi * 13 * t(0.85))), 0.1, 0.2), 0.5)]), 1.8)
# une dalle s'en va : la pierre craque, elle bascule, et l'eau la prend
S['mini_borgne_dalle'] = _grotte(pose(1.6, [(0.0, env(filtre(bruit(0.1, 2971), 420, 5600) * decay(0.1, 0.018)), 1.0), (0.05, env(filtre(bruit(0.07, 2972), 700, 6500) * decay(0.07, 0.01)), 0.6), (0.0, _masse(80, 0.42, 104), 1.0), (0.04, env(filtre(bruit(0.42, 2973), 90, 760) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 21 * t(0.42)))) * decay(0.42, 0.2), 0.02, 0.1), 0.7)]
                                              + [(0.07 + 0.045 * k, _bois(330 + 90 * (k * 3 % 5)), 0.3 - 0.03 * k) for k in range(6)] + [(0.36, env(filtre(bruit(0.75, 2974), 260, 3400) * decay(0.75, 0.17), 0.012, 0.2), 0.75), (0.36, env(glisse(150, 58, 0.3) * decay(0.3, 0.1)), 0.7)] + [(0.52 + 0.075 * k, _glou(230 + 60 * (k * 3 % 4)), 0.4 - 0.06 * k) for k in range(5)]), 1.8, 0.22)
# le bec du perroquet sur le bois : sec, et il se compte
S['mini_borgne_toc'] = pose(0.2, [(0.0, _bois(610), 1.0), (0.0, _bois(1240), 0.45), (0.0, env(ton(205, 0.1, 0.022, (1, 0.4)), 0.001, 0.03), 0.6)])
# le papier : une page qu'on retourne ; et le morceau qui s'envole
S['mini_borgne_papier'] = pose(0.32, [(0.0, env(filtre(bruit(0.17, 2976), 1500, 8800) * np.sin(np.pi * np.linspace(0, 1, int(0.17 * SR)) ** 0.7) ** 2 * (0.7 + 0.3 * np.sin(2 * np.pi * 41 * t(0.17))), 0.01, 0.03), 0.8), (0.14, env(filtre(bruit(0.05, 2977), 900, 7000) * decay(0.05, 0.009)), 1.0), (0.14, env(ton(190, 0.09, 0.02, (1, 0.4)), 0.001, 0.03), 0.5)])
S['mini_borgne_vole'] = pose(0.46, [(0.0, env(filtre(bruit(0.4, 2978), 700, 5200) * np.sin(np.pi * np.linspace(0, 1, int(0.4 * SR)) ** 0.8) ** 1.5 * (0.45 + 0.55 * np.abs(np.sin(np.pi * np.cumsum(np.linspace(26, 15, int(0.4 * SR))) / SR))), 0.02, 0.06), 0.9), (0.0, env(filtre(bruit(0.05, 2979), 1600, 9000) * decay(0.05, 0.01)), 0.5)])
# la pierre ronde avance d'un cran
_roule = lambda d, g, a, b: filtre(bruit(d, g), 70, 950) * (0.3 + 0.7 * np.abs(np.sin(np.pi * np.cumsum(np.linspace(a, b, int(d * SR))) / SR)) ** 1.5) + 0.3 * filtre(bruit(d, g + 1), 950, 3600) * np.abs(np.sin(np.pi * np.cumsum(np.linspace(a, b, int(d * SR))) / SR)) ** 5
S['mini_borgne_meule'] = _grotte(pose(0.95, [(0.0, env(_roule(0.72, 2981, 17, 8), 0.06, 0.16), 0.85), (0.7, _masse(82, 0.22, 122), 0.8), (0.7, env(filtre(bruit(0.06, 2983), 300, 3400) * decay(0.06, 0.012)), 0.6)]), 1.15, 0.2)
# la porte est ouverte : la pierre s'en va pour de bon, et tout l'orgue s'en mêle
S['mini_borgne_porte'] = _grotte(pose(2.5, [(0.0, env(_roule(1.25, 2985, 9, 25), 0.1, 0.2), 0.8), (1.2, _masse(84, 0.5, 104), 1.0), (1.2, env(filtre(bruit(0.16, 2987), 260, 4200) * decay(0.16, 0.03)), 0.8)]
                                              + [(0.0 + 0.018 * j, _os(_hz(q), 1.75 - 0.018 * j), 0.2) for j, q in enumerate(('D3', 'A3', 'D4', 'F#4', 'A4', 'D5', 'F#5', 'A5'))] + [(0.03 * k, _touche(30 + k), 0.22) for k in range(10)] + [(1.22 + 0.05 * k, _bois(420 + 70 * (k * 3 % 5)), 0.26 - 0.03 * k) for k in range(6)]), 3.0, 0.32)
# la pancarte : les cordes filent, elle s'arrête net, elle se balance. Une pièce roule, tombe. C'était la seule.
_sou = lambda k, d=0.26: env(sum(a * ton(f * (1 + 0.012 * (k * 5 % 7)), d, q, (1,)) for f, q, a in ((3310, 0.06, 0.8), (5470, 0.045, 1.0), (8020, 0.02, 0.45))), 0.0005, 0.06)
S['mini_borgne_pancarte'] = _grotte(pose(3.2, [(0.0, env(filtre(bruit(0.34, 2989), 900, 5200) * np.linspace(0.3, 1, int(0.34 * SR)) + 0.35 * glisse(1500, 420, 0.34, (1, 0.3)), 0.03, 0.02), 0.45), (0.34, _masse(86, 0.34, 132), 1.0), (0.34, _bois(196), 1.0), (0.35, _bois(262), 0.8), (0.36, _tole(60, 0.3), 0.12)]
                                                 + [(0.62 + 0.36 * k, env(filtre(np.sign(glisse(150 + 34 * (k % 2), 205 + 34 * (k % 2), 0.2, (1,))), 420, 1900), 0.05, 0.08), 0.15 - 0.035 * k) for k in range(3)] + [(1.25 + 0.95 * (1 - (1 - k / 15) ** 1.8), _sou(k), 0.42 - 0.015 * k) for k in range(16)] + [(2.42, _os(_hz('F3'), 0.2, 0.02, 0.4), 0.2), (2.66, _os(_hz('E3'), 0.42, 0.09, 0.5), 0.2)]), 3.5, 0.3)
# une patte tape deux fois sur la planche d'un ami
S['mini_borgne_montre'] = pose(0.3, [(x, env(ton(f, 0.1, 0.026, (1, 0.5, 0.2)), 0.001, 0.03) + 0.5 * env(filtre(bruit(0.1, 2992 + k), 400, 3200) * decay(0.1, 0.008)), g) for k, (x, f, g) in enumerate(((0.0, 262, 0.8), (0.115, 294, 1.0)))])
# la marée : une vague entre dans la grotte, et se retire
_v = t(2.7); S['mini_borgne_maree'] = env(sum(a * filtre(bruit(2.7, 2995 + k), lo, hi) * np.exp(-((_v - c_) / l) ** 2) for k, (lo, hi, c_, l, a) in enumerate(((140, 520, 0.9, 0.55, 0.8), (400, 1700, 1.1, 0.42, 0.7), (1500, 6200, 1.3, 0.3, 0.45), (900, 3800, 1.95, 0.42, 0.3)))), 0.2, 0.5)
# plouf : l'eau prend tout le monde, et l'orgue continue de jouer, mais en bulles
_v = t(1.5); _bulle = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * np.cumsum(7 + 3 * np.sin(2 * np.pi * 0.9 * _v)) / SR))
S['mini_borgne_plouf'] = pose(3.3, [(0.0, env(filtre(bruit(0.9, 3001), 170, 2600) * decay(0.9, 0.22), 0.006, 0.2), 1.0), (0.0, env(glisse(170, 44, 0.5) * decay(0.5, 0.17)), 1.0), (0.12, env(filtre(bruit(1.0, 3002), 1600, 8000) * decay(1.0, 0.24), 0.04, 0.3), 0.4)] + [(0.35 + 0.082 * k + 0.03 * (k * 5 % 3), _glou(150 + 47 * (k * 5 % 7)), 0.6 - 0.022 * k) for k in range(22)]
                                              + [(1.5 + 0.26 * j, env(filtre(_os(_hz(q), 0.5, 0.03, 0.05) * (0.25 + 0.75 * _bulle[:int(0.5 * SR)]), 90, 760), 0.03, 0.1), 0.55) for j, q in enumerate(('D3', 'E3', 'F3', 'G3', 'A3'))])

# ---- Midsommeil : une flûte de saule, une ronde qui respire ensemble, des rubans, et quelqu'un dans un ours
_soie = lambda d, g, lo, hi, p=1.0: env(filtre(bruit(d, g), lo, hi) * np.sin(np.pi * np.linspace(0, 1, int(d * SR)) ** p) ** 2, 0.004, 0.03)   # de l'étoffe, ou des feuilles, qui passent
def _saule(f, d, vers=None, souffle=0.22):   # une flûte de saule : pas de trous, que des harmoniques ; elle chuinte, puis elle siffle
    z = t(d); h = f * (vers / f if vers else 1.0) ** (z / d) * (1 - 0.06 * np.exp(-z / 0.016)) * (1 + 0.007 * np.sin(2 * np.pi * 5.8 * z) * np.clip(z / 0.15, 0, 1)); ph = 2 * np.pi * np.cumsum(h) / SR
    return env(np.sin(ph) + 0.24 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph) + souffle * filtre(bruit(d, 3200 + int(f) % 31), 0.8 * f, min(12000, 3.2 * f)) * (0.45 + 2.4 * np.exp(-z / 0.022)), 0.008, 0.05)
_grelot = lambda k, d=0.3: env(sum(a * ton(f * (1 + 0.021 * (k * 4 % 9)), d, q, (1,)) for f, q, a in ((2870, 0.07, 0.9), (4390, 0.05, 1.0), (6720, 0.03, 0.4))), 0.0008, 0.08)
def _archet(f, d, monte=0.05, souffle=0.05):   # une vielle à clefs : une corde qu'on frotte, et toutes celles qui vibrent dessous
    z = t(d); ph = 2 * np.pi * np.cumsum(f * (1 + 0.0035 * np.sin(2 * np.pi * 5.6 * z + f) * np.clip(z / 0.2, 0, 1))) / SR; x = sum(np.sin(k * ph) / k ** 0.85 for k in range(1, 17) if k * f < 11000)
    return env(filtre(x, 220, 820) + 0.8 * filtre(x, 960, 1900) + 0.5 * filtre(x, 2500, 3700) + 0.35 * filtre(x, 90, 220) + souffle * filtre(bruit(d, 3231 + int(f) % 17), 1400, 7000), monte, 0.12)
# hop : la jupe se soulève, les sabots quittent l'herbe ; il retombe
S['mini_sacre_saut'] = pose(0.3, [(0.0, _soie(0.2, 3240, 1100, 6200, 0.6), 0.3), (0.0, env(glisse(205, 455, 0.13, (1, 0.35, 0.1)) * decay(0.13, 0.075), 0.004, 0.04), 0.85), (0.0, _bois(330), 0.22)])
S['mini_sacre_pose'] = pose(0.24, [(0.0, _masse(88, 0.16, 122), 0.9), (0.0, env(filtre(bruit(0.13, 3242), 1700, 8200) * decay(0.13, 0.028), 0.002, 0.03), 0.4), (0.012, _bois(250), 0.3)])
# la guirlande passe sous les pattes : des feuilles, des pétales, trois grelots
_v = t(0.6); S['mini_sacre_passe'] = env(sum(a * filtre(bruit(0.6, 3243 + k), lo, hi) * np.exp(-((_v - c_) / l) ** 2) for k, (lo, hi, c_, l, a) in enumerate(((420, 1500, 0.2, 0.09, 0.9), (1500, 4200, 0.25, 0.085, 0.75), (4200, 10000, 0.29, 0.09, 0.45)))) * (0.75 + 0.25 * np.sin(2 * np.pi * 34 * _v)), 0.03, 0.15) + pose(0.6, [(0.13 + 0.055 * k, _grelot(k, 0.25), 0.16) for k in range(4)])
# fauché : la guirlande lui prend les pattes, une fleur s'envole, la flûte tombe avec lui, et sa carte claque dans l'herbe
S['mini_sacre_chute'] = pose(1.0, [(0.0, _soie(0.16, 3250, 700, 5200, 0.7), 0.55), (0.02, env(glisse(620, 1650, 0.06, (1, 0.3)) * decay(0.06, 0.04), 0.002, 0.02), 0.45), (0.03, _saule(1470, 0.36, 430), 0.42), (0.3, _masse(89, 0.32, 96), 1.0), (0.3, env(filtre(bruit(0.1, 3251), 380, 4400) * decay(0.1, 0.02), 0.001, 0.03), 0.8)]
                                    + [(0.36 + 0.05 * k, env(filtre(bruit(0.05, 3252 + k), 700, 4800) * decay(0.05, 0.012)), 0.3 - 0.055 * k) for k in range(5)] + [(0.42 + 0.07 * k, _grelot(k + 3, 0.25), 0.1) for k in range(3)])
# demi-tour : cinq harmoniques qui montent, la quatrième fausse, comme sur toutes les flûtes de saule
S['mini_sacre_flute'] = pose(1.0, [(x, _saule(587.33 * q, d), g) for x, q, d, g in ((0.0, 1.5, 0.1, 0.6), (0.085, 2.0, 0.1, 0.7), (0.17, 2.5, 0.1, 0.8), (0.255, 2.75, 0.12, 0.85), (0.36, 3.0, 0.5, 1.0))] + [(0.36, _saule(587.33 * 2, 0.45), 0.25)])
# la seconde guirlande se déroule, de plus en plus vite, et toute la ronde fait « hé »
_v = t(1.0); _tours = 0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(np.linspace(9, 30, len(_v))) / SR)
S['mini_sacre_deux'] = pose(2.0, [(0.0, env(filtre(bruit(1.0, 3260), 700, 6800) * (0.2 + 0.8 * _tours) * np.linspace(0.35, 1, len(_v)), 0.03, 0.1), 0.6)] + [(0.93 * (1 - (1 - k / 14) ** 0.6), _bois(420 + 26 * k), 0.3) for k in range(14)] + [(0.98, _masse(90, 0.5, 104), 1.0), (0.98, env(filtre(bruit(0.2, 3261), 300, 5200) * decay(0.2, 0.035)), 0.5)]
                                   + [(1.0, foule(0.42, 205, 262, ((360, 560, 1.0), (1750, 2350, 0.55), (2500, 3000, 0.18)), 3262, 18), 0.055)] + [(1.0 + 0.06 * k, _grelot(k + 7), 0.2) for k in range(6)])
# on tire un ruban : il se tend d'un coup, il claque, il vibre
S['mini_sacre_ruban'] = pose(0.55, [(0.0, _soie(0.1, 3270, 1800, 9000, 1.6), 0.45), (0.0, env(glisse(250, 690, 0.09, (1, 0.5, 0.25)), 0.004, 0.012), 0.6), (0.085, env(filtre(bruit(0.05, 3271), 1300, 9500) * decay(0.05, 0.008), 0.0006, 0.02), 1.0),
                                     (0.088, env(ton(690, 0.42, 0.1, (1, 0.55, 0.35, 0.15)) * (0.7 + 0.3 * np.sin(2 * np.pi * 31 * t(0.42))), 0.001, 0.12), 0.75), (0.088, env(ton(345, 0.3, 0.07, (1, 0.4)), 0.002, 0.1), 0.45)])
# sauvé de justesse : deux verres ; rien au bout du ruban : une bobine qui tourne à vide
S['mini_sacre_sauve'] = pose(0.55, [(0.0, _verre(1174.7, 0.3), 0.7), (0.09, _verre(1762, 0.42), 1.0), (0.09, ton(881, 0.4, 0.09, (1, 0.2)), 0.3), (0.15, _grelot(2, 0.3), 0.12)])
S['mini_sacre_vide'] = pose(0.3, [(0.0, _bois(236), 0.8), (0.07, _bois(210), 0.5), (0.0, _soie(0.2, 3275, 320, 1700, 0.8), 0.5), (0.13, _bois(188), 0.3)])
# il s'endort : trois lames de boîte à musique, il ronfle, il siffle
_v = t(0.62); _rale = filtre(np.maximum(0, np.sin(2 * np.pi * np.cumsum(np.linspace(23, 31, len(_v))) / SR)) ** 3 * (0.7 * bruit(0.62, 3280) + np.sign(np.sin(2 * np.pi * 92 * _v))), 130, 1250) * np.linspace(0.25, 1, len(_v))
S['mini_sacre_dodo'] = pose(2.1, [(0.2 * k, env(ton(f, 0.9, 0.24, (1, 0.0, 0.0, 0.3)) + 0.3 * ton(f * 5.4, 0.9, 0.03), 0.001, 0.2), 0.34) for k, f in enumerate((880, 739.99, 587.33))] + [(0.5, env(_rale, 0.06, 0.05), 0.75), (1.18, env(filtre(bruit(0.75, 3281), 500, 2600) * np.sin(np.pi * np.linspace(0, 1, int(0.75 * SR)) ** 0.6) ** 2, 0.03, 0.2), 0.32), (1.2, _saule(1480, 0.62, 905, 0.4), 0.2)])
# toute la ronde inspire, puis souffle, ensemble
def _haleine(d, graine, bandes, n=12):   # douze gorges, une seule respiration
    r = np.random.default_rng(graine); o = np.zeros(int((d + 0.2) * SR))
    for k in range(n):
        dd = d * r.uniform(0.82, 1.0); u = np.linspace(0, 1, int(dd * SR)); x = sum(g * filtre(bruit(dd, graine + 10 + k), lo * r.uniform(0.94, 1.06), hi * r.uniform(0.94, 1.06)) for lo, hi, g in bandes) * np.sin(np.pi * u ** 0.42) ** 1.6; a = int(r.uniform(0, 0.09) * SR); o[a:a + len(x)] += x[:len(o) - a]
    return o / np.abs(o).max()
S['mini_sacre_souffle'] = pose(1.9, [(0.0, _haleine(0.34, 3290, ((1500, 2600, 1.0), (3200, 6200, 0.8)))[::-1], 0.32), (0.44, _haleine(1.15, 3310, ((420, 760, 1.0), (950, 1350, 0.8), (2300, 3100, 0.28))), 1.0), (0.46, foule(0.75, 118, 96, ((420, 720, 1.0), (900, 1300, 0.45)), 3330, 14), 0.03)])
# la fin : trois notes d'élan, un grand accord ouvert, la ronde qui chante, et les sabots
S['mini_sacre_fin'] = pose(4.0, [(0.12 * k, _archet(f, 0.15, 0.012), 0.3) for k, f in enumerate((440, 493.88, 554.37))] + [(0.36 + 0.012 * j, _archet(f, 3.4, 0.03) * np.clip((3.4 - t(3.4)) / 2.2, 0, 1) ** 1.3, g) for j, (f, g) in enumerate(((146.83, 0.32), (220, 0.3), (293.66, 0.3), (369.99, 0.2), (440, 0.24), (587.33, 0.3)))]
                                  + [(0.4, foule(2.0, 293.66 / 1.32, 293.66 / 1.32, ((620, 980, 1.0), (1050, 1420, 0.7), (2500, 3000, 0.15)), 3340, 22), 0.035)] + [(0.36, _masse(91, 0.5, 98), 0.8), (0.36, env(filtre(bruit(0.08, 3341), 800, 7000) * decay(0.08, 0.012)), 0.5)]
                                  + [(0.36 + 0.4348 * k, _bois(300 + 40 * (k % 2)), 0.45) for k in range(1, 5)] + [(0.4 + 0.075 * k, _grelot(k + 1, 0.4), 0.16) for k in range(14)])
# la couronne tombe sur sa tête : trente kilos de fleurs et de laiton
S['mini_sacre_couronne'] = pose(1.4, [(0.0, _masse(92, 0.36, 110), 1.0), (0.0, _tole(74, 0.7), 0.5), (0.0, cloche(392, 1.1, 0.26), 0.35), (0.004, env(filtre(bruit(0.16, 3345), 500, 5200) * decay(0.16, 0.035)), 0.5), (0.03, env(glisse(330, 235, 0.16, (1, 0.5, 0.3)) * decay(0.16, 0.09), 0.01, 0.05), 0.35)] + [(0.16 + 0.085 * k, _verre(f, 0.5), 0.3) for k, f in enumerate((1174.7, 1480, 1762, 2349))] + [(0.2 + 0.06 * k, _soie(0.12, 3346 + k, 1800, 8200), 0.14) for k in range(6)])
# l'ours : une couture grince, puis quelqu'un, là-dedans, pose une question
S['mini_sacre_ours'] = pose(1.6, [(0.0, env(glisse(820, 1420, 0.07, (1, 0.4)), 0.008, 0.02), 0.4), (0.075, env(glisse(1380, 760, 0.11, (1, 0.4)), 0.008, 0.04), 0.35), (0.0, _soie(0.22, 3355, 1200, 5200), 0.16),
                                   (0.36, env(filtre(gorge(0.42, [(0, 148), (0.6, 142), (1, 136)], [(0, 300), (1, 340)], [(0, 760), (1, 820)], 3356, 0.1), 90, 760), 0.04, 0.12), 0.9), (0.86, env(filtre(gorge(0.5, [(0, 140), (0.45, 165), (1, 262)], [(0, 300), (0.6, 420), (1, 380)], [(0, 780), (1, 980)], 3358, 0.1), 90, 860), 0.04, 0.14), 1.0)])

# ---- MAnon : un meeting de moutons, un porte-voix qui siffle, un orgue de prêcheur, une tondeuse, et une tempête d'une seule goutte
def _bele(f0, d, graine, fin=0.86, bat=8.6):   # un mouton : « bê », la voix dans le nez, et la glotte qui bat
    z = t(d); u = z / d; x = gorge(d, [(0, f0 * 0.84), (0.14, f0 * 1.05), (0.6, f0), (1, f0 * fin)], [(0, 380), (0.14, 700), (0.85, 640), (1, 430)], [(0, 1250), (0.14, 1830), (0.85, 1720), (1, 1300)], graine, 0.05)[:len(z)]
    return env(x * (1 - 0.78 * (0.5 - 0.5 * np.cos(2 * np.pi * bat * np.maximum(0, z - 0.07) * (1 + 0.12 * u))) ** 0.8), 0.012, min(0.12, d / 3))
def _troupeau(d, n, graine, flou=0.16):   # tout le troupeau, jamais tout à fait ensemble
    r = np.random.default_rng(graine); return pose(d + flou + 0.1, [(r.uniform(0, flou), _bele(r.choice((262, 294, 330, 349, 392, 440, 523)) * r.uniform(0.97, 1.03), d * r.uniform(0.75, 1.0), graine + 3 * k, r.uniform(0.8, 0.95), r.uniform(7.4, 9.8)), r.uniform(0.4, 1.0)) for k in range(n)])
def _preche(notes, d, chute=0.0, graine=3400):   # l'orgue du prêcheur : trois tirettes, et la cabine qui tourne
    z = t(d); o = np.zeros(len(z)); c_ = 2 * np.pi * np.cumsum(6.7 * (1 - 0.6 * chute * z / d)) / SR
    for j, f in enumerate(notes):
        ph = 2 * np.pi * np.cumsum(f * (1 - chute * 0.16 * (z / d) ** 1.6) * (1 + 0.005 * np.sin(c_ + j))) / SR; o += 0.6 * np.sin(ph / 2) + np.sin(ph) + 0.75 * np.sin(1.5 * ph) + 0.5 * np.sin(2 * ph) + 0.35 * np.sin(3 * ph) + 0.22 * np.sin(4 * ph)
    return env((np.tanh(0.5 * o) * (1 + 0.2 * np.sin(c_ + 1))) + 0.3 * np.pad(filtre(bruit(0.02, graine), 1500, 9000) * decay(0.02, 0.004), (0, len(z) - int(0.02 * SR))), 0.006, 0.12)
S['mini_manon_bele'] = _bele(349, 0.62, 3401)
S['mini_manon_troupeau'] = env(echo(_troupeau(0.95, 13, 3410), 0.12, 2, 0.24), 0.01, 0.3)
# un ordre s'affiche : le porte-voix siffle, l'écran claque, et trois notes de gare, dont la dernière est fausse
S['mini_manon_ordre'] = pose(1.15, [(0.0, env(glisse(1900, 2650, 0.2, (1, 0.25)) * np.linspace(0.3, 1, int(0.2 * SR)), 0.03, 0.02), 0.14), (0.0, env(filtre(bruit(0.05, 3420), 500, 6000) * decay(0.05, 0.01)), 0.7), (0.17, env(filtre(bruit(0.07, 3421), 250, 3800) * decay(0.07, 0.014)), 1.0), (0.17, _masse(77, 0.2, 130), 0.55)]
                                      + [(0.2 + 0.13 * k, cloche(f, 0.7, 0.2), 0.5) for k, f in enumerate((783.99, 659.25, 554.37))])
# la patte se lève, ou se repose : une manche de laine
S['mini_manon_patte'] = pose(0.28, [(0.0, _soie(0.2, 3425, 700, 4200, 0.7), 0.7), (0.02, env(glisse(260, 520, 0.12, (1, 0.3)) * decay(0.12, 0.06), 0.004, 0.04), 0.4)])
# un coup de sabot sur l'estrade
S['mini_manon_sabot'] = pose(0.26, [(0.0, _masse(75, 0.2, 165), 0.9), (0.0, _bois(392), 0.8), (0.004, env(filtre(bruit(0.05, 3427), 600, 5200) * decay(0.05, 0.008)), 0.6)])
# l'enseigne tourne comme une roue de foire : une languette claque à chaque demi-tour. Puis elle s'arrête net, et toute sa tôle vibre
S['mini_manon_tic'] = pose(0.12, [(0.0, env(filtre(bruit(0.03, 3500), 1500, 9000) * decay(0.03, 0.004)), 0.8), (0.0, _bois(932), 0.7)])
S['mini_manon_clonk'] = pose(1.05, [(0.0, _masse(87, 0.4, 126), 1.0), (0.0, _tole(88, 0.85), 0.75), (0.0, cloche(233.08, 0.95, 0.24), 0.5), (0.0, env(filtre(bruit(0.05, 3502), 700, 8000) * decay(0.05, 0.009)), 0.8), (0.12, _bois(220), 0.4), (0.21, _bois(233), 0.2)])
# un M : trois notes qui montent, l'orgue est content. Un W : un trombone et sa sourdine, deux notes qui s'assoient
def _wa(f0, f1, d, graine):
    z = t(d); u = z / d; ph = 2 * np.pi * np.cumsum(f0 + (f1 - f0) * u ** 2 + 5 * np.sin(2 * np.pi * 6.2 * z) * np.clip(u * 2 - 0.4, 0, 1)) / SR; x = sum(np.sin(k * ph) / k ** 0.8 for k in range(1, 18)) + 0.05 * bruit(d, graine)[:len(z)]
    w = np.sin(np.pi * np.clip(u * 1.15, 0, 1)) ** 1.3; return env(filtre(x, 180, 720) * (1 - 0.6 * w) + filtre(x, 520, 2700) * w, 0.015, 0.09)
S['mini_manon_m'] = pose(0.95, [(0.0, _preche((392.0, 493.88), 0.1), 0.55), (0.1, _preche((493.88, 587.33), 0.1), 0.6), (0.2, _preche((392.0, 493.88, 587.33, 783.99), 0.6), 0.85), (0.2, cloche(1567.98, 0.6, 0.2), 0.35), (0.22, _verre(2349.3, 0.3), 0.2)])
S['mini_manon_w'] = pose(1.0, [(0.0, _wa(277.18, 261.63, 0.27, 3505), 0.8), (0.29, _wa(233.08, 184.99, 0.66, 3506), 1.0), (0.29, _wa(116.54, 92.5, 0.66, 3507), 0.4)])
# elle grince : elle va se retourner, ou pas
S['mini_manon_grince'] = pose(0.5, [(0.0, env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(np.interp(t(0.42), [0, 0.18, 0.42], [82, 150, 255])) / SR)) * (0.6 + 0.4 * np.sin(2 * np.pi * 17 * t(0.42))), 480, 3600), 0.04, 0.05), 0.8), (0.0, _bois(311), 0.3), (0.2, _bois(330), 0.2)])
# quelqu'un a tiré la corde : elle file, la poulie couine… et la chasse d'eau part
S['mini_manon_corde'] = env(pose(1.7, [(0.0, _soie(0.2, 3510, 500, 3600, 0.7), 0.8), (0.04, env(filtre(np.sign(glisse(720, 1240, 0.16, (1,))), 700, 4200), 0.02, 0.03), 0.3), (0.17, _masse(89, 0.16, 170), 0.6), (0.17, _tole(90, 0.3), 0.35), (0.24, env(filtre(bruit(1.4, 3512), 240, 2300) * np.interp(t(1.4), [0, 0.08, 0.5, 1.4], [0, 1, 0.75, 0]), 0.02, 0.3), 0.55)]
                                        + [(0.4 + 0.085 * k, env(glisse(260 - 9 * k + 60 * (k * 3 % 4), 150 - 5 * k + 40 * (k * 5 % 3), 0.09, (1, 0.35)) * decay(0.09, 0.05), 0.006, 0.02), 0.5 - 0.03 * k) for k in range(12)]), 0.002, 0.25)
# le troupeau regarde le ciel : « ooooh »
S['mini_manon_ciel'] = env(echo(pose(1.1, [(0.03 * (k * 3 % 5), env(gorge(0.95, [(0, f * 0.82), (0.4, f * 1.12), (1, f * 0.96)], [(0, 360), (0.4, 480), (1, 400)], [(0, 720), (0.4, 860), (1, 760)], 3520 + 3 * k, 0.06), 0.08, 0.3), 0.8) for k, f in enumerate((220, 277.2, 329.6, 392, 440))]), 0.11, 2, 0.24), 0.01, 0.3)
# des paupières de poupée : clic, clac
S['mini_manon_yeux'] = pose(0.3, [(0.0, _bois(622), 0.8), (0.075, _bois(466), 0.9), (0.0, _soie(0.1, 3530, 1500, 6000, 0.6), 0.25)])
# « Réveillez-vous ! » : un réveil à deux timbres
S['mini_manon_reveil'] = env(sum(a * ton(f, 0.75, 0.5, (1, 0.35)) for f, a in ((1864.7, 1.0), (2217.5, 0.9), (4186, 0.25))) * (0.25 + 0.75 * np.abs(np.sin(2 * np.pi * 13.5 * t(0.75)))) + 0.4 * filtre(bruit(0.75, 3532), 2600, 9000) * (np.sin(2 * np.pi * 27 * t(0.75)) > 0.55), 0.003, 0.14)
# le traître : l'accord des vieux films, et tout le monde se retourne
S['mini_manon_traitre'] = pose(1.0, [(0.0, _preche((146.83, 174.61, 207.65), 0.13), 0.55), (0.17, _preche((146.83, 207.65, 246.94, 349.23), 0.75), 0.9), (0.17, _masse(91, 0.36, 92), 0.8), (0.17, env(filtre(bruit(0.4, 3535), 3000, 10000) * decay(0.4, 0.12)), 0.22)])
# la caisse : on achète la casquette
S['mini_manon_caisse'] = pose(0.95, [(0.0, env(filtre(bruit(0.05, 3540), 700, 6500) * decay(0.05, 0.01)), 0.9), (0.05, _bois(262), 0.5), (0.1, cloche(2093, 0.8, 0.3), 0.8), (0.1, cloche(2637, 0.7, 0.24), 0.4), (0.13, _tole(93, 0.35), 0.4)] + [(0.24 + 0.055 * k, _verre(2489 + 370 * (k * 3 % 4), 0.14), 0.3 - 0.035 * k) for k in range(6)])
# on tourne sur soi : un sifflet à coulisse
S['mini_manon_siffle'] = pose(0.75, [(0.0, env(glisse(520, 1560, 0.3, (1, 0.12)) + 0.06 * bruit(0.3, 3545), 0.02, 0.02), 0.7), (0.3, env(glisse(1560, 480, 0.36, (1, 0.12)) + 0.06 * bruit(0.36, 3546), 0.01, 0.1), 0.7)])
# c'était bien M : l'orgue monte, une ampoule s'allume. C'était W : l'orgue s'assoit sur ses touches
S['mini_manon_vrai'] = pose(1.35, [(0.0, _preche((261.63, 329.63, 392.0), 0.17), 0.55), (0.17, _preche((293.66, 369.99, 440.0), 0.17), 0.6), (0.34, _preche((349.23, 440.0, 523.25, 698.46), 0.95), 0.8), (0.34, cloche(1396.9, 0.9, 0.3), 0.3), (0.36, _verre(2093, 0.4), 0.25)])
S['mini_manon_faux'] = pose(1.3, [(0.0, _preche((349.23, 415.3, 523.25), 0.2), 0.6), (0.2, _preche((329.63, 392.0, 466.16, 493.88), 1.05, 1.0), 0.85), (0.2, _masse(74, 0.3, 92), 0.5)])
S['mini_manon_casse'] = pose(0.75, [(0.0, env(filtre(bruit(0.05, 3440), 1500, 11000) * decay(0.05, 0.008)), 1.0), (0.0, env(glisse(900, 180, 0.08) * decay(0.08, 0.03)), 0.5)] + [(0.03 + 0.045 * k + 0.02 * (k * 5 % 3), _verre(2300 + 410 * (k * 3 % 5), 0.16), 0.42 - 0.045 * k) for k in range(8)] + [(0.05, env(ton(100, 0.3, 0.09, (1, 0.8, 0.7, 0.6, 0.5)) * (bruit(0.3, 3441) > -0.2), 0.002, 0.1), 0.22)])
# la tondeuse passe : elle démarre, elle mord dans la laine, elle s'en va
_v = t(1.15); _f = np.interp(_v, [0, 0.1, 0.3, 0.42, 0.75, 0.86, 1.15], [70, 124, 121, 96, 93, 122, 76]); _bz = np.sign(np.sin(2 * np.pi * np.cumsum(_f) / SR)) + 0.5 * np.sin(4 * np.pi * np.cumsum(_f) / SR)
S['mini_manon_tonte'] = env(0.5 * filtre(_bz, 180, 5200) * np.interp(_v, [0, 0.08, 1.0, 1.15], [0, 1, 0.9, 0]) + 0.5 * filtre(bruit(1.15, 3445), 1400, 6500) * np.interp(_v, [0.28, 0.4, 0.74, 0.86], [0, 1, 1, 0]) * (0.6 + 0.4 * np.sin(2 * np.pi * 41 * _v)), 0.01, 0.12)
S['mini_manon_touffe'] = pose(0.4, [(0.0, env(filtre(bruit(0.2, 3447), 300, 2600) * decay(0.2, 0.045), 0.006, 0.08), 0.9), (0.0, env(glisse(420, 170, 0.12, (1, 0.3)) * decay(0.12, 0.05), 0.003, 0.03), 0.6), (0.06, env(glisse(1500, 2400, 0.09, (1, 0.2)) * decay(0.09, 0.05), 0.01, 0.03), 0.16)])
# le lapin rebondit : un ressort, et sa montre
S['mini_manon_lapin'] = pose(0.3, [(0.0, env(glisse(330, 760, 0.13, (1, 0.4, 0.15)) * decay(0.13, 0.08), 0.004, 0.04), 0.6), (0.0, _masse(79, 0.08, 180), 0.35), (0.1, env(filtre(bruit(0.02, 3449), 3200, 9000) * decay(0.02, 0.003)), 0.5)])
# « la tempête arrive » : le vent se lève, un grondement
_v = t(2.6); S['mini_manon_tempete'] = env(sum(a * filtre(bruit(2.6, 3460 + k), lo, hi) * (0.35 + 0.65 * np.sin(np.pi * np.clip(_v / 2.6, 0, 1)) ** 1.4 * (0.7 + 0.3 * np.sin(2 * np.pi * (0.9 + 0.4 * k) * _v + k))) for k, (lo, hi, a) in enumerate(((160, 460, 1.0), (420, 900, 0.7), (900, 1700, 0.35)))) + pose(2.6, [(1.25, env(filtre(bruit(1.3, 3465), 30, 170) * decay(1.3, 0.4) * (0.7 + 0.3 * np.sin(2 * np.pi * 5 * t(1.3))), 0.05, 0.4), 2.2)])[:len(_v)], 0.35, 0.6)
# et il tombe une goutte. Une seule.
S['mini_manon_goutte'] = env(echo(pose(0.5, [(0.0, env(glisse(620, 1750, 0.07, (1, 0.12)) * decay(0.07, 0.045), 0.002, 0.012), 1.0), (0.055, env(glisse(1500, 900, 0.12, (1, 0.1)) * decay(0.12, 0.05), 0.004, 0.04), 0.35), (0.0, _verre(2093, 0.3), 0.14)]), 0.19, 3, 0.36), 0.001, 0.3)
# le M bascule : la tôle grince, il tombe tête en bas, il se balance, et ses ampoules tintent
S['mini_manon_bascule'] = pose(2.6, [(0.0, env(filtre(np.sign(np.sin(2 * np.pi * np.cumsum(np.interp(t(0.62), [0, 0.3, 0.62], [66, 104, 240])) / SR)) * (0.6 + 0.4 * np.sin(2 * np.pi * 13 * t(0.62))), 420, 3300), 0.08, 0.05), 0.35), (0.3, env(filtre(bruit(0.42, 3470), 300, 2600) * np.sin(np.pi * np.linspace(0, 1, int(0.42 * SR)) ** 2) ** 2, 0.05, 0.03), 0.6), (0.68, _masse(83, 0.6, 104), 1.0), (0.68, _tole(84, 1.0), 0.9), (0.68, cloche(185, 1.8, 0.6), 0.6), (0.69, cloche(277.2, 1.5, 0.4), 0.35)]
                                         + [(0.72 + 0.05 * k, _verre(1760 + 233 * (k * 3 % 7), 0.2), 0.3 - 0.022 * k) for k in range(12)] + [(1.25 + 0.42 * k, env(filtre(np.sign(glisse(180 + 30 * (k % 2), 236 + 30 * (k % 2), 0.22, (1,))), 420, 1900), 0.05, 0.08), 0.13 - 0.035 * k) for k in range(3)])
# le troupeau adore : trois fois, en mesure, et il tape du sabot
S['mini_manon_adore'] = env(echo(pose(2.7, [(0.62 * k, _troupeau(0.42, 13, 3480 + 40 * k, 0.05), 0.9 + 0.08 * k) for k in range(3)] + [(0.62 * k + 0.31 * j, _masse(85 + j, 0.2, 128), 0.6) for k in range(3) for j in range(2)] + [(1.86, _troupeau(0.7, 13, 3620, 0.12), 0.9)]), 0.1, 2, 0.22), 0.004, 0.4)

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'; seul = sys.argv[2] if len(sys.argv) > 2 else ''   # un mot en plus : seulement les bruits dont le nom le contient
    for k, x in S.items():
        if seul not in k: continue
        f = os.path.join(out, k + '.wav'); x = np.asarray(x, dtype=np.float64); kk = int(0.03 * SR); x[-kk:] *= np.linspace(1, 0, kk)
        ecrire(f, x); meta(f, os.path.join(out, 'manchot_piece.wav.meta')); print(k, '%.2f s' % (len(x) / SR))
