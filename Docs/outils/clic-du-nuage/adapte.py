#!/usr/bin/env python3
"""adapte.py <dossier> : donne à une COPIE de la caméra du nuage (Docs/outils/camera-du-nuage) ce qui lui manque pour l'essai au clic du jeu.

La caméra filme : elle n'a pas besoin de la souris virtuelle, des photos d'écran ni du niveau du son. L'essai au clic (UI/ClickTest.cs), si.
Rien n'est changé dans le dossier de la caméra lui-même : clic.sh travaille sur sa copie. Si la caméra a changé et qu'un morceau n'est plus là,
le script s'arrête et dit lequel : c'est ici qu'il faut le réécrire.
"""
import os
import sys

DOSSIER = sys.argv[1]


def change(fichier, *paires):
    chemin = os.path.join(DOSSIER, fichier)
    with open(chemin, encoding='utf-8') as f:
        texte = f.read()
    for avant, apres in paires:
        if texte.count(avant) != 1:
            sys.exit(f"{fichier} : la caméra a changé, morceau trouvé {texte.count(avant)} fois au lieu d'une : {avant[:110]}")
        texte = texte.replace(avant, apres)
    with open(chemin, 'w', encoding='utf-8') as f:
        f.write(texte)


# la souris et le clavier que l'essai fabrique : leurs gestes arrivent au début de l'image suivante, comme dans Unity
change('Interface.cs',
       ('public static void QueueStateEvent<T>(InputDevice d, T s, double t = -1) where T : struct { }',
        '''public static readonly List<Action> Queue = new List<Action>();
        /// <summary>Les gestes envoyés pendant une image arrivent au début de la suivante, comme dans Unity.</summary>
        public static void Flush() { foreach (Action a in Queue.ToArray()) a(); Queue.Clear(); }
        public static void QueueStateEvent<T>(InputDevice d, T s, double t = -1) where T : struct
        {
            Queue.Add(() =>
            {
                if (!d.enabled) return;
                if (d is Mouse m && s is LowLevel.MouseState ms)
                {
                    m.delta.v = ms.position - m.position.v; m.position.v = ms.position; m.scroll.v = ms.scroll;
                    m.leftButton.Set((ms.buttons & 1) != 0); m.rightButton.Set((ms.buttons & 2) != 0); m.middleButton.Set((ms.buttons & 4) != 0);
                    Mouse.current = m;
                }
                else if (d is Keyboard k && s is LowLevel.KeyboardState ks) { k.Hold(ks.keys); Keyboard.current = k; }
            });
        }'''),
       ('public static T AddDevice<T>(string n = null) where T : InputDevice => Activator.CreateInstance<T>();',
        '''public static T AddDevice<T>(string n = null) where T : InputDevice
        {
            T d = Activator.CreateInstance<T>(); d.name = n ?? typeof(T).Name; devices.Add(d);
            if (d is Mouse m) Mouse.current = m; if (d is Keyboard k) Keyboard.current = k; return d;
        }'''),
       ('public static void EnableDevice(InputDevice d) { }', 'public static void EnableDevice(InputDevice d) { d.enabled = true; }'),
       ('public static void DisableDevice(InputDevice d, bool k = false) { }', 'public static void DisableDevice(InputDevice d, bool k = false) { d.enabled = false; }'),
       ('public MouseState WithButton(MouseButton b, bool s = true) => this; }',
        'public MouseState WithButton(MouseButton b, bool s = true) { MouseState q = this; ushort bit = (ushort)(1 << (int)b); q.buttons = (ushort)(s ? buttons | bit : buttons & ~bit); return q; } }'),
       ('public struct KeyboardState { public KeyboardState(params Key[] k) { } }',
        'public struct KeyboardState { public Key[] keys; public KeyboardState(params Key[] k) { keys = k; } }'),
       ('public void MakeCurrent() => current = this; public event Action<char> onTextInput;',
        '''internal void Hold(Key[] on)
        {
            foreach (var q in k.ToArray()) if (q.Key != Key.None) q.Value.Set(on != null && Array.IndexOf(on, q.Key) >= 0);
            if (on != null) foreach (Key q in on) this[q].Set(true); this[Key.None].Set(on != null && on.Length > 0);
        }
        public void MakeCurrent() => current = this; public event Action<char> onTextInput;'''))

change('Divers.cs',
       # les photos : la caméra du jeu peint l'écran quand l'essai la prend (en JPEG sous un nom en .png : dix fois plus vite)
       ('public void Render() { } }', 'public void Render() { if (targetTexture != null) targetTexture.Vue = Peintre.Paint().Copy(); } }'),
       ('public class RenderTexture : Texture { public SKSurface Sheet;', 'public class RenderTexture : Texture { public SKBitmap Vue; public SKSurface Sheet;'),
       ('public void ReadPixels(Rect r, int x, int y, bool m = false) { }',
        '''bool _photo; internal static Texture2D Photo(SKBitmap b) => new Texture2D { _w = b.Width, _h = b.Height, _image = SKImage.FromBitmap(b), _photo = true };
        public void ReadPixels(Rect r, int x, int y, bool m = false) { SKBitmap v = RenderTexture.active?.Vue; if (v == null) return; _bits = null; _dirty = false; _image = SKImage.FromBitmap(v); _photo = true; }'''),
       ('public byte[] EncodeToPNG() => Picture.Encode(SKEncodedImageFormat.Png, 100).ToArray();',
        'public byte[] EncodeToPNG() => (_photo ? Picture.Encode(SKEncodedImageFormat.Jpeg, 90) : Picture.Encode(SKEncodedImageFormat.Png, 100)).ToArray();'),
       ('public static Texture2D CaptureScreenshotAsTexture() => null;', 'public static Texture2D CaptureScreenshotAsTexture() => Texture2D.Photo(Peintre.Paint().Copy());'),
       # le niveau de sortie : pas de vrai son ici, mais le volume de la source la plus forte qui joue en ce moment
       ('public static void GetOutputData(float[] d, int c) { }',
        '''public static void GetOutputData(float[] d, int c)
        {
            float v = 0f; foreach (AudioSource s in Moteur.All<AudioSource>(false)) if (s.enabled && !s.mute && s.isPlaying) v = Math.Max(v, s.volume);
            for (int i = 0; i < d.Length; i++) d[i] = (i % 2 == 0 ? 0.1f : -0.1f) * v * volume;
        }'''))
