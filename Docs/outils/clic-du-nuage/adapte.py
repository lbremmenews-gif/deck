#!/usr/bin/env python3
"""adapte.py <dossier> <dépôt du jeu> : donne à une COPIE de la caméra du nuage (Docs/outils/camera-du-nuage) ce qui lui manque pour les essais.

La caméra filme : elle n'a pas besoin de la souris virtuelle, des photos d'écran ni du niveau du son. L'essai au clic (UI/ClickTest.cs), si.
Elle ne connaît pas non plus le jeu en ligne (Scripts/Net) : l'essai en ligne en prend une copie, dont les messages passent par Reseau.cs.
Rien n'est changé dans le dossier de la caméra lui-même : clic.sh travaille sur sa copie. Si la caméra a changé et qu'un morceau n'est plus là,
le script s'arrête et dit lequel : c'est ici qu'il faut le réécrire.
"""
import glob
import os
import re
import sys

DOSSIER, DEPOT = sys.argv[1:3]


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
        public void ReadPixels(Rect r, int x, int y, bool m = false)
        {
            RenderTexture a = RenderTexture.active; if (a == null) return;
            if (a.Vue != null) { _bits = null; _dirty = false; _image = SKImage.FromBitmap(a.Vue); _photo = true; return; }
            _bits = new SKBitmap(new SKImageInfo(_w, _h, SKColorType.Rgba8888, SKAlphaType.Unpremul, Srgb)); _dirty = true;   // une toile du jeu, relue en entier ou en partie
            a.Picture.ReadPixels(_bits.Info, _bits.GetPixels(), _bits.RowBytes, (int)r.x, a.height - (int)r.yMax);
        }'''),
       # les mots peints dans les images (lot MP) : relire un morceau d'image, retrouver les images à l'écran
       ('public static void Blit(Texture a, RenderTexture b, Vector2 s, Vector2 o) => Blit(a, b);',
        '''public static void Blit(Texture a, RenderTexture b, Vector2 s, Vector2 o)
        {
            if (a == null || b == null) return; float w = a.width, h = a.height; using var p = new SKPaint { BlendMode = SKBlendMode.Src };
            b.Sheet.Canvas.DrawImage(a.Picture, new SKRect(o.x * w, (1f - o.y - s.y) * h, (o.x + s.x) * w, (1f - o.y) * h), new SKRect(0, 0, b.width, b.height), new SKSamplingOptions(SKFilterMode.Linear), p); b.Touch();
        }'''),
       ('public static T[] FindObjectsOfTypeAll<T>() where T : Object => new T[0];', 'public static T[] FindObjectsOfTypeAll<T>() where T : Object => Moteur.All<T>(true).ToArray();'),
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

# la JsonUtility de la caméra garde tout ; celle d'Unity oublie ce qu'elle ne sait pas écrire (Json.cs)
with open(os.path.join(DOSSIER, 'Divers.cs'), encoding='utf-8') as f:
    ligne = re.search(r'public static class JsonUtility \{.*?\} \} (?=public static class ScreenCapture)', f.read())
if not ligne:
    sys.exit('Divers.cs : la JsonUtility de la caméra a changé')
change('Divers.cs', (ligne.group(0), ''))
change('Plateau.cs', ('    static void Depart(', '    public static void Depart('),
       ('art.possession = new Material(Shader.Find("Deck/Possession"));', 'art.possession = new Material(Shader.Find("Deck/Possession")) { mainTexture = Tex("Cinematics/atlas_heros.png") };'))
# un texte qui s'ajuste rapetisse jusqu'à ce que son mot le plus long tienne sur une ligne ; TextMeshPro ne coupe un mot que s'il n'a pas le choix
change('Texte.cs',
       ('public float gTop, gBot; public int count; }', 'public float gTop, gBot; public int count; public bool cut; }'),
       ('{ Flush(); Break(); }   // un mot plus large que la place : coupé là', '{ block.cut = true; Flush(); Break(); }   // un mot plus large que la place : coupé là'),
       ('bool Ok(Block b) => b.size2.y', 'bool Ok(Block b) => !b.cut && b.size2.y'))
# une copie posée nulle part : la table du jeu en ligne
change('Objets.cs', ('(T)(Object)new Material(m) : throw new NotImplementedException("Instantiate " + typeof(T));', '(T)(Object)new Material(m) : Instantiate(o, null, false);'))

# le jeu en ligne : ses scripts, avec les messages de la table qui passent par Fil.Ici (Reseau.cs), et sans Steam
for chemin in sorted(glob.glob(os.path.join(DEPOT, 'Unity/Assets/_Project/Scripts/Net/*.cs'))):
    with open(chemin, encoding='utf-8-sig') as f:
        texte = f.read()

    def appel(m):
        noms = [a.split('=')[0].split()[-1] for a in m['args'].split(',')]
        if noms[-1] != 'rpc':
            sys.exit(f"{chemin} : {m['nom']} n'a pas « RpcParams rpc » en dernier, l'essai ne saurait pas l'envoyer")
        envoi = f"if (!Fil.Ici(this, {', '.join(['nameof(' + m['nom'] + ')', 'SendTo.' + m['vers'], 'ref rpc'] + noms[:-1])})) return; "
        corps = '{ ' + envoi + m['ligne'].strip() + ' }' if m['ligne'] else '{ ' + envoi
        return f"private void {m['nom']}({m['args']}) {corps}"

    texte, combien = re.subn(r'\[Rpc\(SendTo\.(?P<vers>\w+)\)\]\s*private void (?P<nom>\w+)\((?P<args>[^)]*)\)\s*(?:=>(?P<ligne>[^;]*;)|\{)', appel, texte)
    if '[Rpc' in texte:
        sys.exit(f'{chemin} : un [Rpc] que adapte.py ne sait pas lire')
    with open(os.path.join(DOSSIER, 'EnLigne_' + os.path.basename(chemin)), 'w', encoding='utf-8') as f:
        f.write('#define DISABLESTEAMWORKS\n' + texte)
