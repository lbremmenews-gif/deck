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
       # les pages demandées au navigateur
       ('public static void OpenURL(string s) { }', 'public static readonly List<string> Pages = new List<string>(); public static void OpenURL(string s) { Pages.Add(s); }'),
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

# un film : pas de vidéo ici. Il rate tout de suite, comme avant ; ou, si un essai donne une durée (Plans.Joueur.cs), c'est un écran d'encre qui dure ce temps-là
change('Divers.cs',
       ('public class VideoPlayer : Behaviour {', '''public class VideoPlayer : MonoBehaviour
    {
        public static float Duree; double _depart; void Update() { if (!isPlaying) return; time = Time.unscaledTime - _depart; frame = (long)(time * 30); if (time < length) return; isPlaying = false; loopPointReached?.Invoke(this); }'''),
       ('public void Prepare() { errorReceived?.Invoke(this, "pas de vidéo dans le nuage"); } public void Play() { isPlaying = true; }',
        'public void Prepare() { if (Duree <= 0f) { errorReceived?.Invoke(this, "pas de vidéo dans le nuage"); return; } length = Duree; frameRate = 30; isPrepared = true; prepareCompleted?.Invoke(this); } public void Play() { isPlaying = true; time = 0; frame = 0; _depart = Time.unscaledTime; }'))

# la mémoire : la caméra garde chaque image lue, avec ses réductions, et un essai de dix minutes montait à 8 Go. Ici, une image que rien n'a montrée
# depuis trois secondes est relâchée (elle sera relue ou repeinte au besoin), et une image rendue, refaite ou détruite par le jeu l'est aussi
change('Divers.cs',
       ('public override SKImage Picture { get { if (_file != null && _image == null)',
        '''int _vue; internal Func<SKImage> Refaire; static readonly List<Texture2D> Tenues = new List<Texture2D>(); void Tient(SKImage i) { if (_image == null) Tenues.Add(this); Peintre.Oublie(_image); _image = i; }
        /// <summary>Relâche les images que rien n'a montrées depuis trois secondes, quand on sait les relire ou les refaire, et celles que le jeu a détruites.</summary>
        public static void Menage()
        {
            Tenues.RemoveAll(t =>
            {
                if (!t.gone && (t._file == null && t.Refaire == null || t._bits != null || Film.Images - t._vue < 180)) return false;
                Peintre.Oublie(t._image); t._image = null; return true;
            });
            if (Film.Images % 300 == 0) { GC.Collect(); GC.WaitForPendingFinalizers(); }   // les photos et les toiles jetées : leur mémoire est hors de vue du ramasse-miettes, qui attendrait des Go
        }
        public void Rends() { if (_file != null && _bits == null) _vue = -1000; }   // Resources.UnloadAsset
        public override SKImage Picture { get { _vue = Film.Images; if (_image == null && Refaire != null && !gone) Tient(Refaire()); if (_file != null && _image == null)'''),
       ('b.SetImmutable(); _image = SKImage.FromBitmap(b); }', 'b.SetImmutable(); Tient(SKImage.FromBitmap(b)); }'),
       ('_image = SKImage.FromBitmap(_bits.Copy());', 'Tient(SKImage.FromBitmap(_bits.Copy()));'),
       ('FromImage(SKImage i, string n) => new Texture2D { _image = i, name = n, _w = i.Width, _h = i.Height };',
        'FromImage(SKImage i, string n) { var t = new Texture2D { name = n, _w = i.Width, _h = i.Height }; t.Tient(i); return t; }'),
       ('public static void UnloadAsset(Object o) { }', 'public static void UnloadAsset(Object o) { (o as Texture2D)?.Rends(); }'),
       ('internal void Touch() => _snap = null;', 'internal void Touch() { Peintre.Oublie(_snap); _snap = null; }'))
change('locart.py',   # une image aux mots traduits se repeint à partir de la française
       ('            using var to = SkiaSharp.SKSurface.Create(info);', '            SkiaSharp.SKImage Peindre() { using var to = SkiaSharp.SKSurface.Create(info);'),
       ('Texture2D t = Texture2D.FromImage(to.Snapshot(), french.name);', 'SkiaSharp.SKImage faite = to.Snapshot(); Resources.UnloadAsset(french); return faite; } Texture2D t = Texture2D.FromImage(Peindre(), french.name); t.Refaire = Peindre;'))
change('Peintre.cs',
       ('    static readonly Dictionary<(IntPtr, int, int), SKImage> small =',
        '''    /// <summary>Cette image ne sert plus : elle s'en va avec ses réductions et ses cartes à l'encre (une autre, rangée plus tard à la même adresse, montrerait les siennes).</summary>
    public static void Oublie(SKImage i)
    {
        if (i == null) return; foreach (var k in small.Keys.Where(k => k.Item1 == i.Handle).ToArray()) { small[k].Dispose(); small.Remove(k); }
        Encres.Oublie(i.Handle); i.Dispose();
    }
    static readonly Dictionary<(IntPtr, int, int), SKImage> small ='''))
change('Encres.cs',
       ('    static readonly Dictionary<(IntPtr, float, float, int, float, float), SKImage> Cartes =',
        '''    public static void Oublie(IntPtr image) { foreach (var k in Cartes.Keys.Where(k => k.Item1 == image).ToArray()) { Cartes[k].Dispose(); Cartes.Remove(k); } }
    static readonly Dictionary<(IntPtr, float, float, int, float, float), SKImage> Cartes ='''))
change('Programme.cs', ('Moteur.Frame(1f / Ips); Images++;', 'Moteur.Frame(1f / Ips); if (++Images % 30 == 0) Texture2D.Menage();'))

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
       ('bool Ok(Block b) => b.size2.y', 'bool Ok(Block b) => !b.cut && b.size2.y'),
       # où chaque ligne est écrite, pour trouver les textes qui se touchent (Croise.cs)
       ('        public TMP_TextInfo textInfo { get {',
        '''        /// <summary>Ce qui est peint, dans la langue du jeu.</summary>
        internal string Ecrit => _text;
        /// <summary>La place de chaque ligne peinte, du pied au sommet des capitales, dans le repère du texte (y vers le haut), et ce qu'elle dit.</summary>
        internal List<(SKRect, string)> Boites()
        {
            var tout = new List<(SKRect, string)>(); Rect r = rectTransform.rect; Block b = Laid(); (float sx, int vy) = Al(alignment); float left = r.x + margin.x, w = r.width - margin.x - margin.z, y = Top(b, r, vy);
            bool clip = overflowMode == TextOverflowModes.Truncate || overflowMode == TextOverflowModes.Masking || overflowMode == TextOverflowModes.Ellipsis;
            for (int li = 0; li < b.lines.Count; li++)
            {
                Line l = b.lines[li]; y += l.asc; if (clip && li > 0 && y + l.desc > -r.y + 2f) break; float ox = left + (w - l.width) * (l.al.HasValue ? Al(l.al.Value).sx : sx), x0 = 1e9f, x1 = -1e9f, haut = 0f; var dit = new StringBuilder();
                foreach (Bit t in l.bits) { dit.Append(t.s); if (t.ink.a < 0.3f || string.IsNullOrWhiteSpace(t.s)) continue; x0 = MathF.Min(x0, ox + t.x); x1 = MathF.Max(x1, ox + t.x + t.w); haut = MathF.Max(haut, t.size * 0.7f + t.dy); }
                if (x1 > x0) tout.Add((new SKRect(x0, -y, x1, -y + haut), dit.ToString())); y += l.desc + b.size * lineSpacing * 0.01f;
            }
            return tout;
        }
        public TMP_TextInfo textInfo { get {'''))
# une copie posée nulle part : la table du jeu en ligne
change('Objets.cs', ('(T)(Object)new Material(m) : throw new NotImplementedException("Instantiate " + typeof(T));', '(T)(Object)new Material(m) : Instantiate(o, null, false);'))
# les succès Steam du Poisson et du Chien : ici non plus, personne ne les reçoit
change('Vapeur.cs', ('public static void GameOver(object f, bool online) { }', 'public static void GameOver(object f, bool online) { } public static void Heroes() { }'))
# les films du trailer jouaient l'ancien Pape (bêta 15), dont le bouton se rechargeait ; celui de la bêta 16 n'attend plus
change('Plans.Lieux.cs', (' && v.pape.cool <= 0f', ''))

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

    if os.path.basename(chemin) == 'NetTable.cs':   # joueurs.sh --graine 12 : la même partie à chaque fois
        avant = 'ulong seed = (ulong)(uint)Guid'
        if texte.count(avant) != 1:
            sys.exit(f'{chemin} : la graine de la partie en ligne a changé de place')
        texte = texte.replace(avant, 'ulong seed = Film.O("graine") != null ? (ulong)Film.N("graine", 0f) : (ulong)(uint)Guid')
        avant = 'int forced = -1;'   # --possede 1 : ce siège-là est le possédé (0 : l'hôte), sans argument « -deck- »
        if texte.count(avant) != 1:
            sys.exit(f'{chemin} : le possédé forcé de la partie en ligne a changé de place')
        texte = texte.replace(avant, 'int forced = (int)Film.N("possede", -1f);')
    texte, combien = re.subn(r'\[Rpc\(SendTo\.(?P<vers>\w+)\)\]\s*private void (?P<nom>\w+)\((?P<args>[^)]*)\)\s*(?:=>(?P<ligne>[^;]*;)|\{)', appel, texte)
    if '[Rpc' in texte:
        sys.exit(f'{chemin} : un [Rpc] que adapte.py ne sait pas lire')
    with open(os.path.join(DOSSIER, 'EnLigne_' + os.path.basename(chemin)), 'w', encoding='utf-8') as f:
        f.write('#define DISABLESTEAMWORKS\n' + texte)
