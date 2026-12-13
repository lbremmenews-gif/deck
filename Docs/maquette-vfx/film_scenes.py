#!/usr/bin/env python3
"""Un petit film des lieux d'événements, avec leurs bruits, pour les montrer sans lancer le jeu.
  FILM=4 node scenes.js <Resources> <maquettes> [ids]      (rend les images, 12 par seconde)
  python3 film_scenes.py <Resources> <maquettes> <film.mp4> [ids]
Les bruits partent comme dans le jeu (CombatScreen.Scenes.cs, SceneLayers) : au début de chaque étape qui en a un, sauf la toute première image."""
import sys, os, json, glob, wave, subprocess, tempfile
import numpy as np

SR, FPS = 44100, 12

def step_of(c, t):
    d = c['durees']
    if not d or len(c['frames']) <= 1: return 0
    total = sum(max(0.01, x) for x in d); u = ((t + c['phase']) % total + total) % total
    for k, x in enumerate(d):
        u -= max(0.01, x)
        if u < 0: return min(k, len(c['frames']) - 1)
    return len(c['frames']) - 1

def wav(path):
    with wave.open(path) as w: return np.frombuffer(w.readframes(w.getnframes()), dtype='<i2').astype(float) / 32767

def track(res, spec, dur, t0):
    out = np.zeros(int(SR * (dur + 3)))
    for c in spec['calques']:
        if not any(c.get('sons', [])): continue
        last = step_of(c, t0)
        for i in range(1, int(dur * 200)):
            t = i / 200; s = step_of(c, t0 + t)
            if s != last and s < len(c['sons']) and c['sons'][s]:
                x = wav(os.path.join(res, 'Audio', 'Sons', c['sons'][s] + '.wav')) * c['volume']
                j = int(t * SR); out[j:j + len(x)] += x[:len(out) - j]
            last = s
    return out[:int(SR * dur)]

def main(res, mocks, film, ids):
    if not ids: ids = sorted(os.path.basename(d)[5:] for d in glob.glob(os.path.join(mocks, 'film_*')) if os.path.isdir(d))
    tmp = tempfile.mkdtemp(); parts = []
    for id in ids:
        frames = sorted(glob.glob(os.path.join(mocks, 'film_' + id, '*.jpg')))
        if not frames: print('pas d images pour', id); continue
        spec = json.load(open(os.path.join(res, 'Scenes', 'scene_' + id + '.json')))
        dur = len(frames) / FPS
        tf = os.path.join(mocks, 'film_' + id, 't0.txt')
        a = track(res, spec, dur, float(open(tf).read()) if os.path.exists(tf) else 0.0)
        n = min(len(a), int(SR * 0.4)); a[-n:] *= np.linspace(1, 0, n)
        a = np.clip(a * 1.6, -1, 1)
        wp = os.path.join(tmp, id + '.wav')
        with wave.open(wp, 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((a * 32767).astype('<i2').tobytes())
        mp = os.path.join(tmp, id + '.mp4')
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-framerate', str(FPS), '-i', os.path.join(mocks, 'film_' + id, '%03d.jpg'), '-i', wp,
                        '-vf', 'scale=1280:720,fps=24,fade=t=in:st=0:d=0.25,fade=t=out:st=%.2f:d=0.25' % (dur - 0.25), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '22',
                        '-c:a', 'aac', '-b:a', '128k', '-shortest', mp], check=True)
        parts.append(mp); print(id, '%.1f s' % dur)
    lst = os.path.join(tmp, 'liste.txt')
    open(lst, 'w').write(''.join("file '%s'\n" % p for p in parts))
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'concat', '-safe', '0', '-i', lst, '-c', 'copy', film], check=True)
    print('film :', film)

if __name__ == '__main__': main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:])
