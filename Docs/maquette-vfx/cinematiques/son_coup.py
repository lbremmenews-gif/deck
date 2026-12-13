# Le son du film « Coup d'État » (coup.js) : les bruits du jeu (Resources/Audio/Sons), posés sur les repères du film.
#   python3 son_coup.py   → out/coup_d_etat.wav (le même pour chaque héros)
import os, wave, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
SONS = os.path.join(HERE, '../../../Unity/Assets/_Project/Resources/Audio/Sons')
SR, DUR = 44100, 6.6

def load(n):
    w = wave.open(os.path.join(SONS, n + '.wav')); sr, ch, sw = w.getframerate(), w.getnchannels(), w.getsampwidth()
    a = np.frombuffer(w.readframes(w.getnframes()), dtype={2: np.int16, 4: np.int32}[sw]).astype(np.float32) / (32768.0 if sw == 2 else 2147483648.0)
    if ch > 1: a = a.reshape(-1, ch).mean(axis=1)
    if sr != SR: a = np.interp(np.arange(0, len(a) * SR / sr) * sr / SR, np.arange(len(a)), a).astype(np.float32)
    return a

mix = np.zeros(int(SR * DUR), np.float32)
def put(n, t, g=1.0, rate=1.0):
    a = load(n)
    if rate != 1.0: a = np.interp(np.arange(0, len(a), rate), np.arange(len(a)), a).astype(np.float32)
    i = int(t * SR); j = min(len(mix), i + len(a)); mix[i:j] += g * a[:j - i]

put('carte_jouee', 0.55, 0.8)                                      # la carte de l'acheteur se pose
for k in range(7): put('manchot_piece', 1.05 + k * 0.12, 0.55, 1.0 + 0.04 * (k % 3))   # la pluie d'or
put('coup_1', 2.0, 0.9)                                            # le tampon « VENDU »
put('souffle', 2.6, 0.6, 1.2)                                      # la couronne s'envole
put('suite_couronne', 3.25, 0.9)                                   # elle se pose
put('suite_fanfare', 3.4, 0.85)                                    # la fanfare de mirliton
put('vote_resultat', 3.5, 0.45)                                    # la pluie de bulletins
put('vent', 3.9, 0.25)                                             # le parachute doré
# fondu de fin, niveau visé (rms 0,12 à 0,15 sur les passages actifs)
n = len(mix); f = np.ones(n, np.float32); e = int(SR * 0.45); f[-e:] = np.linspace(1, 0, e)
mix *= f
act = mix[int(SR * 1.0):int(SR * 5.0)]
rms = float(np.sqrt(np.mean(act ** 2))); mix *= 0.115 / max(rms, 1e-6)
mix = np.tanh(mix * 1.1) / np.tanh(1.1)
os.makedirs(os.path.join(HERE, 'out'), exist_ok=True)
out = os.path.join(HERE, 'out', 'coup_d_etat.wav')
w = wave.open(out, 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
s = (np.clip(mix, -1, 1) * 32767).astype(np.int16); w.writeframes(np.stack([s, s], 1).tobytes()); w.close()
print(out, 'rms', round(float(np.sqrt(np.mean(mix[int(SR):int(SR*5)] ** 2))), 3), 'crête', round(float(np.abs(mix).max()), 3))
