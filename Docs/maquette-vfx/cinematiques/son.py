# Le son des cinématiques : une table de mixage en numpy (44,1 kHz, stéréo), les bruitages du jeu, et quelques sons fabriqués
# (souffles, grondement, choc sourd, déclic, scintillement, papier, oiseaux). Chaque film a sa liste d'événements (son_<film>.py).
import subprocess, numpy as np, os

SR = 44100
SONS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Unity/Assets/_Project/Resources/Audio/Sons')
MUSIQUE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Unity/Assets/_Project/Resources/Audio/Musique')
_cache = {}


def load(path, mono=False):
    key = (path, mono)
    if key not in _cache:
        raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', path, '-f', 'f32le', '-ac', '1' if mono else '2', '-ar', str(SR), '-'], capture_output=True).stdout
        a = np.frombuffer(raw, dtype=np.float32).astype(np.float64)
        _cache[key] = a if mono else a.reshape(-1, 2)
    return _cache[key]


def son(name): return load(os.path.join(SONS, name + '.wav'), mono=True)
def musique(name): return load(os.path.join(MUSIQUE, name + '.ogg'))


def rng(seed): return np.random.default_rng(seed)


def bande(x, lo, hi, doux=0.25):
    """filtre passe-bande par FFT, aux bords adoucis"""
    n = len(x); X = np.fft.rfft(x); f = np.fft.rfftfreq(n, 1 / SR); g = np.ones_like(f)
    if lo: g *= 1 / (1 + (lo / np.maximum(f, 1e-6)) ** (2 / doux))
    if hi: g *= 1 / (1 + (f / hi) ** (2 / doux))
    return np.fft.irfft(X * g, n)


def env(n, a=0.01, r=0.1, forme=1.0):
    """enveloppe : montée a (s), descente r (s) jusqu'à la fin"""
    t = np.arange(n) / SR; e = np.minimum(1, t / max(a, 1e-4)); d = np.clip((n / SR - t) / max(r, 1e-4), 0, 1); return e * d ** forme


def bruit(dur, seed=0): return rng(seed).standard_normal(int(dur * SR))


def souffle(dur, f0=300, f1=2400, seed=1, q=0.9, pic=0.5):
    """un souffle qui passe : bruit dont la couleur glisse de f0 à f1, en cloche (pic = où il culmine)"""
    n = int(dur * SR); x = bruit(dur, seed); t = np.arange(n) / n
    # glissement : on mélange quatre bandes dont le poids se déplace
    out = np.zeros(n); fs = np.geomspace(f0, f1, 6)
    for i, f in enumerate(fs):
        w = np.exp(-((t * (len(fs) - 1) - i) ** 2) / 0.9); out += bande(x, f / (1 + q), f * (1 + q)) * w
    e = np.exp(-((t - pic) ** 2) / (2 * 0.2 ** 2)); e *= np.minimum(1, t / 0.05) * np.minimum(1, (1 - t) / 0.08)
    out *= e; return out / (np.abs(out).max() + 1e-9)


def grondement(dur, seed=2, lo=24, hi=95):
    n = int(dur * SR); x = bande(bruit(dur, seed), lo, hi, 0.35); t = np.arange(n) / SR
    x *= 0.75 + 0.25 * np.sin(2 * np.pi * 0.9 * t + 1) * np.sin(2 * np.pi * 0.37 * t)
    return x / (np.abs(x).max() + 1e-9)


def choc(dur=1.6, f0=95, f1=34, seed=3, claque=0.6):
    """un choc sourd : un sinus qui tombe, plus un claquement de bruit au début"""
    n = int(dur * SR); t = np.arange(n) / SR; f = f1 + (f0 - f1) * np.exp(-t * 9); ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) * np.exp(-t * 3.2) + 0.5 * np.sin(ph * 2.01) * np.exp(-t * 7)
    c = bande(bruit(dur, seed), 60, 2600) * np.exp(-t * 26) * claque + bande(bruit(dur, seed + 1), 30, 400) * np.exp(-t * 6) * 0.5
    x = x + c; x *= np.minimum(1, t / 0.002); return x / (np.abs(x).max() + 1e-9)


def declic(f=1900, dur=0.12, seed=4, metal=True):
    n = int(dur * SR); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f * t) * np.exp(-t * 60) + (0.6 * np.sin(2 * np.pi * f * 2.76 * t) * np.exp(-t * 45) + 0.4 * np.sin(2 * np.pi * f * 5.4 * t) * np.exp(-t * 70) if metal else 0)
    x = x + bande(bruit(dur, seed), 1500, 9000) * np.exp(-t * 200) * 0.8
    return x / (np.abs(x).max() + 1e-9)


def cloche(f=880, dur=1.2, part=(1, 2.01, 2.99, 4.2), poids=(1, 0.5, 0.3, 0.15)):
    n = int(dur * SR); t = np.arange(n) / SR; x = np.zeros(n)
    for p, w in zip(part, poids): x += w * np.sin(2 * np.pi * f * p * t) * np.exp(-t * (3 + p * 1.3))
    x *= np.minimum(1, t / 0.003); return x / (np.abs(x).max() + 1e-9)


def scintille(dur, seed=5, f0=1400, f1=5200, n=26, monte=True):
    """une pluie de petites cloches, de plus en plus aiguës"""
    N = int(dur * SR); x = np.zeros(N); r = rng(seed)
    gamme = [0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24]
    for i in range(n):
        k = i / max(1, n - 1); t0 = k * (dur - 0.5) + r.uniform(-0.03, 0.03); t0 = max(0, t0)
        base = f0 * (f1 / f0) ** (k if monte else r.uniform(0, 1)); semi = gamme[r.integers(0, len(gamme))]; f = base * 2 ** ((semi % 12) / 12) / 1.3
        c = cloche(f, 0.5, (1, 2.0, 3.01), (1, 0.35, 0.12)) * (0.5 + 0.5 * r.uniform())
        i0 = int(t0 * SR); m = min(len(c), N - i0)
        if m > 0: x[i0:i0 + m] += c[:m]
    return x / (np.abs(x).max() + 1e-9)


def papier(dur=0.4, seed=6):
    n = int(dur * SR); t = np.arange(n) / SR; x = bande(bruit(dur, seed), 900, 7000)
    flap = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * (18 + 30 * t) * t)); x *= flap * env(n, 0.01, dur * 0.7, 1.5)
    return x / (np.abs(x).max() + 1e-9)


def oiseau(seed=7, f=3200):
    r = rng(seed); out = np.zeros(int(0.5 * SR)); pos = 0
    for i in range(r.integers(2, 5)):
        d = r.uniform(0.05, 0.09); n = int(d * SR); t = np.arange(n) / n; ff = f * (1 + 0.25 * np.sin(np.pi * t) * r.uniform(0.5, 1.2)) * r.uniform(0.9, 1.15)
        c = np.sin(2 * np.pi * np.cumsum(ff) / SR) * np.sin(np.pi * t) ** 2
        if pos + n < len(out): out[pos:pos + n] += c
        pos += n + int(r.uniform(0.02, 0.05) * SR)
    return out / (np.abs(out).max() + 1e-9)


def grincement(dur=1.2, f0=70, f1=110, seed=8):
    """un grincement grave (la charnière d'un très gros livre) : dents de scie qui hésitent"""
    n = int(dur * SR); t = np.arange(n) / n; r = rng(seed)
    f = f0 + (f1 - f0) * t + 6 * np.sin(2 * np.pi * 3.1 * t * dur) + 4 * np.cumsum(r.standard_normal(n)) / np.sqrt(n)
    ph = np.cumsum(f) / SR; saw = 2 * (ph % 1) - 1; x = bande(saw, 60, 1800, 0.4)
    stick = 0.55 + 0.45 * np.sign(np.sin(2 * np.pi * (5 + 9 * t) * t * dur)); x *= stick * np.sin(np.pi * t) ** 0.6
    return x / (np.abs(x).max() + 1e-9)


def pas(n_pas, dur, seed=9, f=180):
    """des pas pressés : de petits chocs mats"""
    N = int(dur * SR); x = np.zeros(N); r = rng(seed)
    for i in range(n_pas):
        t0 = (i + r.uniform(-0.15, 0.15)) / n_pas * dur; c = choc(0.09, f * r.uniform(0.8, 1.3), f * 0.5, seed + i, 0.9) * r.uniform(0.5, 1)
        i0 = int(max(0, t0) * SR); m = min(len(c), N - i0)
        if m > 0: x[i0:i0 + m] += c[:m]
    return x / (np.abs(x).max() + 1e-9)


def echo(x, retard=0.11, n=4, perte=0.45, hi=2500):
    """une petite salle : quelques retours assourdis"""
    out = np.concatenate([x, np.zeros(int(retard * n * SR) + 1)]); src = x
    for i in range(1, n + 1):
        src = bande(src, 0, hi) * perte; i0 = int(retard * i * SR); out[i0:i0 + len(src)] += src
    return out


class Mix:
    def __init__(self, dur):
        self.buf = np.zeros((int(dur * SR) + SR, 2)); self.dur = dur

    def add(self, t, x, gain=1.0, pan=0.0, rate=1.0, fin=None, fout=None):
        """pose le son x (mono ou stéréo) à l'instant t ; pan de -1 (gauche) à 1 ; rate : vitesse (hauteur)"""
        x = np.asarray(x, dtype=np.float64)
        if rate != 1.0:
            n = int(len(x) / rate); idx = np.arange(n) * rate
            x = np.stack([np.interp(idx, np.arange(len(x)), x[:, c]) for c in range(2)], 1) if x.ndim == 2 else np.interp(idx, np.arange(len(x)), x)
        if x.ndim == 1:
            l = np.cos((pan + 1) * np.pi / 4) * 1.414; r = np.sin((pan + 1) * np.pi / 4) * 1.414; x = np.stack([x * l, x * r], 1)
        x = x * gain
        if fin: k = min(len(x), int(fin * SR)); x[:k] *= np.linspace(0, 1, k)[:, None]
        if fout: k = min(len(x), int(fout * SR)); x[-k:] *= np.linspace(1, 0, k)[:, None]
        i0 = int(t * SR)
        if i0 < 0: x = x[-i0:]; i0 = 0
        m = min(len(x), len(self.buf) - i0)
        if m > 0: self.buf[i0:i0 + m] += x[:m]

    def duck(self, t, depth=0.5, a=0.02, hold=0.2, r=0.5, piste=None):
        """baisse une piste (par défaut tout le mélange) autour de t"""
        b = self.buf if piste is None else piste; n = len(b); tt = np.arange(n) / SR - t
        g = np.ones(n); m = (tt > -a) & (tt < hold + r)
        e = np.where(tt < 0, 1 + tt / a, np.where(tt < hold, 1, 1 - (tt - hold) / r)); g[m] = 1 - depth * np.clip(e[m], 0, 1)
        b *= g[:, None]

    def write(self, path, niveau=0.89):
        b = self.buf[:int(self.dur * SR)].copy()
        # limiteur doux, puis mise à niveau
        b = np.tanh(b * 1.15) / 1.15; pk = np.abs(b).max()
        if pk > niveau: b *= niveau / pk
        k = int(0.02 * SR); b[-k:] *= np.linspace(1, 0, k)[:, None]
        raw = (b * 32767).astype('<i2').tobytes()
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 's16le', '-ar', str(SR), '-ac', '2', '-i', '-', path], input=raw, check=True)
        rms = np.sqrt((b ** 2).mean()); print(path, 'pic %.2f rms %.3f' % (np.abs(b).max(), rms))
