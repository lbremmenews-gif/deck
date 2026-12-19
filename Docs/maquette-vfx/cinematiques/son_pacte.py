# Le son des deux films du Pacte (pacte.js) : le Diable de la chambre 145 vend la place du possédé.
#   python3 son_pacte.py                → out/pacte.wav (le film de toute la table, le même pour chaque tablée)
#                                         et out/pacte_signe_<animal>.wav (le film de celui qui signe, un par héros : sa petite voix)
# Bruitages calés sur l'image, pas de musique du jeu : un couloir d'hôtel la nuit, des ronflements derrière les portes,
# le « pssst » du Diable, l'or qui tinte, la plume qui gratte, le contrat qui flambe, l'œil de Melchisédech.
import numpy as np
from son import *
from son_fusion import glisse, bourdon, nappe, gloup, corde, MI, NOTE
from son_intro import voix
from son_revelation import battement

TS = dict(ajar=0.45, hand=0.6, psst=0.7, startle=0.82, come=1.55, arrive=2.7, open=2.55, devil=2.62, roll=2.95, pay=3.3, quill=4.08, sign=4.25, signed=4.7,
          burn=4.75, ember=5.05, eye=5.35, whip=5.45, hook=5.9, laugh=6.25, bow=6.75, slam=7.0, turn=7.2, hide=7.45, glance=7.85, unslit=8.1, end=8.8)
TP = dict(off=[0.3, 0.5, 0.7], ajar=0.85, hand=1.0, psst=1.1, come=1.45, arrive=2.95, open=2.85, devil=2.95, roll=3.2, pay=3.55, quill=4.25, sign=4.4, signed=4.85,
          burn=4.9, ember=5.2, eye=5.45, snap=6.1, hook=6.55, pouch=6.85, catch=7.4, slam=7.65, melt=7.8, black=8.25, dawn=8.5, ask=9.05, wink=10.0, end=10.9)
DOOR, STOP, OLD, ROOMS = 1440, 1040, 330, [255, 525, 795]


def P(x): return float(np.clip((x - 960) / 960, -1, 1) * 0.8)


def psst(seed=0):
    """le « pssst » du Diable : un p soufflé, un long s qui siffle entre les dents, un t"""
    p = bande(bruit(0.04, seed), 300, 2500) * env(int(0.04 * SR), 0.002, 0.03)
    s = bande(bruit(0.5, seed + 1), 3800, 9500); n = len(s); t = np.arange(n) / n
    s = s * np.interp(t, [0, 0.12, 0.7, 1], [0, 1, 0.85, 0]) * (1 + 0.15 * np.sin(2 * np.pi * 11 * t * 0.5))
    tt = bande(bruit(0.03, seed + 2), 2500, 7000) * env(int(0.03 * SR), 0.001, 0.02)
    x = np.concatenate([p / np.abs(p).max() * 0.7, np.zeros(int(0.03 * SR)), s / np.abs(s).max(), np.zeros(int(0.05 * SR)), tt / np.abs(tt).max() * 0.6])
    return x / np.abs(x).max()


def rire(n=4, f=118, seed=0, dur=0.17):
    """le rire grave du Diable : « hé, hé, hé, hé », chaque coup un peu plus bas"""
    out = []
    for k in range(n):
        m = int(dur * SR); t = np.arange(m) / SR; ff = f * (1.0 - 0.06 * k) * (1 + 0.05 * np.sin(2 * np.pi * 7 * t))
        ph = np.cumsum(ff) / SR; saw = 2 * (ph % 1) - 1; x = bande(saw, 90, 1600, 0.4) * env(m, 0.01, 0.1)
        x = x + 0.4 * bande(bruit(dur, seed + k), 500, 2500) * env(m, 0.005, 0.08)
        out += [x / (np.abs(x).max() + 1e-9) * (1 - 0.12 * k), np.zeros(int(0.07 * SR))]
    x = np.concatenate(out); return x / np.abs(x).max()


def pince(f, dur=0.5):
    n = int(dur * SR); t = np.arange(n) / SR; ph = 2 * np.pi * f * t
    x = (np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph)) * np.exp(-t * 7) * np.minimum(1, t * 400); return x / np.abs(x).max()


def regard(monte=True):
    f0, f1 = (900, 1500) if monte else (1500, 900); return glisse(f0, f1, 0.07, 1.0, (1, 0.2), 0.005, 0.03)


def flamme(dur, seed=0):
    """le contrat qui flambe : un souffle de feu et des crépitements"""
    n = int(dur * SR); t = np.arange(n) / SR; x = bande(bruit(dur, seed), 200, 3000) * (0.6 + 0.4 * np.sin(2 * np.pi * 5 * t))
    r = rng(seed + 1)
    for i in range(int(dur * 40)):
        c = declic(r.uniform(1500, 4000), 0.03, int(r.integers(1, 10 ** 6)), metal=False) * r.uniform(0.2, 0.8); i0 = int(r.uniform(0, dur - 0.04) * SR); x[i0:i0 + len(c)] += c[:n - i0]
    x = x * env(n, 0.05, dur * 0.5); return x / np.abs(x).max()


def tintement(seed=0):
    """une pièce d'or qui tombe dans une paume (ou dans une bourse)"""
    try: c = son('manchot_piece')
    except Exception: c = cloche(2600, 0.3, (1, 2.4, 3.9), (1, 0.4, 0.2))
    return c


def nuit(M, dur, gain=0.04, seed=0):
    """le fond : le souffle d'un couloir la nuit"""
    v = bande(bruit(dur, 900 + seed), 140, 1100); M.add(0, v / np.abs(v).max(), gain=gain)


def pacte_commun(M, T, hx_arrive, voixd=None, pv=0.0):
    """ce qui est pareil dans les deux films : la porte, le Diable, le contrat, l'or, la plume, le feu, l'œil"""
    pd = P(DOOR)
    # la porte s'entrouvre ; la main fait « viens » ; « pssst »
    M.add(T['ajar'] - 0.02, grincement(0.45, 230, 300, 901), gain=0.16, pan=pd)
    M.add(T['psst'], psst(902), gain=0.42, pan=pd - 0.1); M.add(T['psst'] + 0.85, psst(905), gain=0.28, pan=pd - 0.1)
    M.add(T['psst'] + 0.04, declic(NOTE(24), 0.06, 903, metal=False), gain=0.08, pan=pd - 0.2)
    # il vient sur la pointe des pieds
    d = T['arrive'] - T['come']; M.add(T['come'], pas(int(d * 4.2), d, 904, f=320), gain=0.12, pan=P((hx_arrive + 600) / 2))
    # la porte s'ouvre en grand : la lumière rouge, le Diable
    t = T['open']; M.add(t, grincement(0.42, 160, 120, 910), gain=0.22, pan=pd); M.add(t + 0.05, souffle(0.6, 300, 1600, 911, pic=0.3), gain=0.18, pan=pd)
    M.add(t + 0.1, choc(0.6, 70, 40, 912, 0.2), gain=0.18, pan=pd)
    dur = T['slam'] - t; n = int(dur * SR); tt = np.arange(n) / SR
    M.add(t + 0.05, bourdon(dur, MI / 8, 913) * np.interp(tt, [0, 0.3, dur - 0.2, dur], [0, 1, 1, 0]), gain=0.12, pan=pd * 0.5)
    M.add(t + 0.2, nappe(dur - 0.2, [NOTE(-12), NOTE(-9), NOTE(-6)], 4.5, 914) * np.interp(np.arange(int((dur - 0.2) * SR)) / SR, [0, 0.5, dur - 0.6, dur - 0.2], [0, 1, 0.8, 0]), gain=0.04, pan=pd * 0.5)
    M.add(T['devil'] + 0.15, rire(2, 112, 915, 0.15), gain=0.22, pan=pd)
    # le contrat se déroule
    t = T['roll']; M.add(t, papier(0.4, 920), gain=0.2, pan=pd - 0.15); M.add(t + 0.3, declic(NOTE(12), 0.08, 921, metal=False), gain=0.1, pan=pd - 0.15)
    # il paie : dix-huit pièces qui tintent dans la paume, puis le compte rond
    for i in range(18):
        tk = T['pay'] + i / 18 * 0.75 * (T['quill'] - 0.05 - T['pay']) / 1.28 * 1.28 + 0.32 * (T['quill'] - 0.05 - T['pay']) / 1.28
        M.add(tk, tintement(i), gain=0.16 + 0.06 * (i % 3 == 0), rate=0.9 + 0.2 * ((i * 7) % 5) / 5, pan=P(DOOR + 120))
    M.add(T['quill'] - 0.12, son('or'), gain=0.35, pan=P(DOOR + 120))
    # la plume signe seule
    t = T['sign']; M.add(T['quill'], souffle(0.25, 900, 3000, 930, pic=0.4), gain=0.1, pan=pd - 0.2)
    M.add(t, son('plume'), gain=0.4, pan=pd - 0.2)
    s = bande(bruit(T['signed'] - t, 931), 2500, 8000); m = len(s); s = s * (0.4 + 0.6 * np.abs(np.sin(2 * np.pi * 9 * np.arange(m) / SR))) * env(m, 0.01, 0.06)
    M.add(t, s / np.abs(s).max(), gain=0.14, pan=pd - 0.2)
    # signé : il flambe
    t = T['signed']; M.add(t, choc(0.5, 140, 60, 940, 0.4), gain=0.25, pan=pd - 0.15); M.add(t + 0.02, souffle(0.5, 400, 4000, 941, pic=0.2), gain=0.3, pan=pd - 0.15)
    M.add(t + 0.05, son('feu'), gain=0.3, pan=pd - 0.15); M.add(t + 0.05, flamme(T['ember'] + 0.2 - t, 942), gain=0.22, pan=pd - 0.15)
    # la braise monte et allume l'œil
    t = T['ember']; M.add(t, glisse(NOTE(0) * 2, NOTE(19) * 2, 0.35, 1.2, (1, 0.25)), gain=0.06, pan=pd - 0.3); M.add(t, scintille(0.45, 943, 1800, 5000, 9), gain=0.08, pan=pd - 0.3)


def oeil(M, t, pe):
    M.add(t - 0.05, son('murmure'), gain=0.38, pan=pe); M.add(t, son('paupiere'), gain=0.5, pan=pe); M.add(t + 0.05, son('presage'), gain=0.3, pan=pe)
    M.add(t + 0.03, cloche(NOTE(-12) * 2, 1.5, (1, 2.0, 3.01, 4.2), (1, 0.4, 0.2, 0.1)), gain=0.17, pan=pe)


def prise(M, t, pp, n=None):
    """le fil le prend : la possession, le cœur qui cogne, les cornes qui poussent"""
    M.duck(t - 0.02, depth=0.5, a=0.02, hold=0.05, r=0.3)
    M.add(t - 0.02, declic(3300, 0.1, 950), gain=0.4, pan=pp); M.add(t, corde(520, 0.3), gain=0.35, pan=pp)
    M.add(t + 0.02, son('possession'), gain=0.42, pan=pp)
    for k in (0, 1): M.add(t + 0.1 + 0.05 * k, glisse(NOTE(3) * (1 + 0.5 * k), NOTE(15) * (1 + 0.5 * k), 0.28, 0.7), gain=0.08, pan=pp - 0.1 + 0.2 * k)
    gr = bande(bruit(0.45, 951), 70, 420) * env(int(0.45 * SR), 0.05, 0.2) * (0.6 + 0.4 * np.sin(2 * np.pi * 23 * np.arange(int(0.45 * SR)) / SR))
    M.add(t + 0.08, gr / np.abs(gr).max(), gain=0.24, pan=pp)
    if n:
        vx = voix(n, 3); M.add(t + 0.12, vx, gain=0.32, rate=0.62, pan=pp); M.add(t + 0.13, echo(vx, 0.09, 3, 0.4), gain=0.12, rate=0.5, pan=pp)
    M.add(t + 0.3, battement(0.8, 1), gain=0.5, pan=pp); M.add(t + 0.95, battement(0.6, 2), gain=0.35, pan=pp)


def claque(M, t, pd):
    M.duck(t - 0.02, depth=0.7, a=0.02, hold=0.02, r=0.2)
    M.add(t, choc(1.0, 110, 40, 960, 0.9), gain=0.75, pan=pd); M.add(t, echo(choc(0.5, 160, 60, 961, 0.6), 0.12, 3, 0.4), gain=0.3, pan=pd)
    M.add(t + 0.01, son('toc'), gain=0.4, rate=0.8, pan=pd)


def signe(n):
    T = TS; dur = T['end']; M = Mix(dur); nuit(M, dur, 0.035)
    r = son('ronflement'); M.add(0.1, r[:int(min(len(r), 3.0 * SR))], gain=0.1, pan=P(ROOMS[1])); M.add(3.4, r[:int(min(len(r), 2.4 * SR))], gain=0.07, pan=P(ROOMS[0]))
    M.add(0.15, son('tictac'), gain=0.25, pan=-0.6)
    # il sursaute, regarde partout
    t = T['startle']; ph = P(470)
    M.add(t, voix(n, 1), gain=0.32, rate=1.15, pan=ph); M.add(t, glisse(900, 1500, 0.12, 1.0, (1, 0.3)), gain=0.06, pan=ph)
    for k, tk in enumerate((t + 0.3, t + 0.55, t + 0.75)): M.add(tk, regard(k % 2 == 0), gain=0.09, pan=ph + (0.2 if k % 2 else -0.2))
    pacte_commun(M, T, STOP)
    M.add(T['pay'] + 0.05, voix(n, 7), gain=0.18, rate=0.9, pan=P(STOP))                       # un petit soupir : c'est cher
    pe = P(1000); oeil(M, T['eye'], pe)
    # le fil arraché à quelqu'un d'autre (hors de la page, à gauche), qui fouette l'air
    t = T['whip']; M.add(t - 0.05, declic(3600, 0.1, 970), gain=0.3, pan=-0.95); M.add(t - 0.05, corde(600, 0.25), gain=0.25, pan=-0.95)
    M.add(t, souffle(T['hook'] - t + 0.05, 600, 5000, 971, pic=0.85), gain=0.32, pan=-0.3)
    prise(M, T['hook'], P(STOP), n)
    # le Diable rit, salue ; la porte claque
    M.add(T['laugh'], rire(4, 108, 980), gain=0.36, pan=P(DOOR)); M.add(T['laugh'] + 0.05, echo(rire(4, 108, 980), 0.1, 3, 0.4), gain=0.1, pan=P(DOOR))
    M.add(T['bow'], souffle(0.3, 400, 1200, 981, pic=0.5), gain=0.1, pan=P(DOOR))
    claque(M, T['slam'], P(DOOR))
    # il repart sur la pointe des pieds ; ses cornes disparaissent dans une bouffée ; il se retourne, l'œil rouge, et sourit
    d = T['glance'] - T['turn']; M.add(T['turn'], pas(int(d * 4.5), d, 990, f=320), gain=0.11, pan=P(STOP - 120))
    M.add(T['hide'], souffle(0.4, 1500, 500, 991, pic=0.2), gain=0.2, pan=P(STOP - 80)); M.add(T['hide'] + 0.02, gloup(400, 0.1), gain=0.12, pan=P(STOP - 80))
    t = T['glance']; M.add(t, scintille(0.3, 992, 2600, 5200, 5), gain=0.08, pan=P(STOP - 250)); M.add(t + 0.02, voix(n, 9), gain=0.22, rate=0.8, pan=P(STOP - 250))
    M.add(T['unslit'] - 0.04, son('paupiere'), gain=0.22, rate=1.3, pan=P(STOP - 250))
    M.add(t + 0.1, cloche(NOTE(-12) * 2, 1.0, (1, 2.0, 3.01, 4.2), (1, 0.4, 0.2, 0.1)), gain=0.1, pan=0)
    return M


def table():
    T = TP; dur = T['end']; M = Mix(dur); nb = T['black']
    v = bande(bruit(dur, 905), 140, 1100); tt = np.arange(len(v)) / SR; M.add(0, v / np.abs(v).max() * np.interp(tt, [0, 0.3, nb - 0.3, nb, dur], [0, 1, 1, 0.2, 0.6]), gain=0.035)
    # les lumières s'éteignent derrière les portes ; on ronfle
    for i, t in enumerate(T['off']): M.add(t, declic(1200 + 150 * i, 0.06, 1000 + i, metal=False), gain=0.16, pan=P(ROOMS[i]))
    r = son('ronflement'); M.add(0.75, r[:int(min(len(r), 3.5 * SR))], gain=0.1, pan=P(ROOMS[1])); M.add(3.0, r[:int(min(len(r), 3.0 * SR))], gain=0.07, pan=P(ROOMS[2]))
    M.add(0.4, son('tictac'), gain=0.22, pan=-0.6)
    pacte_commun(M, T, STOP)
    pe = P(880); oeil(M, T['eye'], pe)
    # l'ancien possédé : son cœur cogne, rouge ; le fil casse, ses cornes sautent ; délivré
    M.add(T['eye'] + 0.2, battement(0.6, 3), gain=0.35, pan=P(OLD))
    t = T['snap']; po = P(OLD)
    M.duck(t - 0.02, depth=0.5, a=0.02, hold=0.04, r=0.3)
    M.add(t - 0.1, souffle(0.2, 1500, 6500, 1010, pic=0.7), gain=0.3, pan=po); M.add(t, declic(3300, 0.1, 1011), gain=0.45, pan=po); M.add(t, corde(480, 0.3), gain=0.4, pan=po)
    M.add(t, son('coup_1'), gain=0.25, rate=1.7, pan=po); M.add(t + 0.04, son('soin'), gain=0.35, pan=po)
    for k in (0, 1):
        tk = t + 0.05 * k; s_ = 1 if k else -1
        M.add(tk, gloup(700 + 120 * k, 0.07), gain=0.15, pan=po + 0.15 * s_); M.add(tk + 0.7, declic(820, 0.16, 1012 + k, metal=False), gain=0.3, pan=po + 0.15 * s_)
    M.add(t + 0.15, souffle(0.6, 300, 900, 1014, pic=0.3), gain=0.12, pan=po)                    # il souffle : délivré
    # le fil fouette l'air et prend celui qui a signé
    M.add(t + 0.05, souffle(T['hook'] - t, 600, 5000, 1015, pic=0.85), gain=0.3, pan=P((OLD + STOP) / 2))
    prise(M, T['hook'], P(STOP))
    # le Diable rit, lance la bourse ; elle tinte dans les mains de l'ancien
    M.add(T['snap'] + 0.05, rire(4, 108, 1020), gain=0.32, pan=P(DOOR)); M.add(T['snap'] + 0.1, echo(rire(4, 108, 1020), 0.1, 3, 0.4), gain=0.09, pan=P(DOOR))
    M.add(T['pouch'], souffle(T['catch'] - T['pouch'], 500, 2500, 1021, pic=0.5), gain=0.16, pan=P((DOOR + OLD) / 2))
    for k in range(3): M.add(T['pouch'] + 0.03 * k, tintement(30 + k), gain=0.1, rate=1.1 - 0.1 * k, pan=P(DOOR))
    M.add(T['catch'], choc(0.2, 200, 90, 1022, 0.6), gain=0.2, pan=po)
    for k in range(4): M.add(T['catch'] + 0.02 + 0.03 * k, tintement(40 + k), gain=0.13, rate=0.95 + 0.07 * k, pan=po)
    claque(M, T['slam'], P(DOOR))
    # la nuit les avale ; le noir
    M.add(T['melt'], souffle(0.6, 1800, 300, 1030, pic=0.2), gain=0.16); M.add(T['black'] - 0.2, choc(0.8, 70, 34, 1031, 0.2), gain=0.22)
    # l'aube : la cloche de l'hôtel, des regards de travers, le « ? » ; un œil rouge cligne dans la serrure de la 145
    t = T['dawn']; M.add(t + 0.1, son('hotel_cloche'), gain=0.25, pan=-0.2)
    n = int(1.8 * SR); M.add(t, nappe(1.8, [NOTE(12), NOTE(16), NOTE(19)], 3.0, 1040) * np.interp(np.arange(n) / SR, [0, 0.4, 1.2, 1.8], [0, 1, 0.6, 0]), gain=0.03)
    for i, x in enumerate([150, 365, 585, 800]):
        for k in range(6):
            tk = t + (k * np.pi - 1.9 * i) / 4.2
            if t + 0.05 <= tk < dur - 0.4: M.add(tk, regard(k % 2 == 0), gain=0.07, pan=P(x))
    t = T['ask']; M.add(t, papier(0.2, 1041), gain=0.14, pan=P(480)); M.add(t + 0.1, pince(NOTE(0)), gain=0.2, pan=P(480)); M.add(t + 0.26, pince(NOTE(6)), gain=0.22, pan=P(480))
    t = T['wink']; M.add(t, gloup(150, 0.16), gain=0.16, pan=P(DOOR)); M.add(t + 0.04, declic(NOTE(24) * 2, 0.1, 1042), gain=0.08, pan=P(DOOR))
    M.add(t + 0.08, rire(2, 104, 1043, 0.12), gain=0.14, pan=P(DOOR))
    M.add(t + 0.3, cloche(NOTE(-12) * 2, 1.4, (1, 2.0, 3.01, 4.2), (1, 0.4, 0.2, 0.1)), gain=0.14, pan=0)
    return M


def ecrire(M, sortie, dur, gain=1.45):
    n = len(M.buf); tt = np.arange(n) / SR; M.buf *= gain * np.clip((dur - 0.02 - tt) / 0.4, 0, 1)[:, None]; M.write(sortie, niveau=0.8)


if __name__ == '__main__':
    ecrire(table(), 'out/pacte.wav', TP['end'])
    for n in ['snake', 'toad', 'rat', 'owl', 'fish', 'dog']: ecrire(signe(n), 'out/pacte_signe_%s.wav' % n, TS['end'])
