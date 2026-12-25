// La scène du jeu (ce que fait GreyboxSceneBuilder dans l'éditeur Unity), refaite depuis les mêmes fichiers.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using UnityEngine; using Deck.UI;
public static class Plateau
{
    static string A => Resources.Root + "Art/";
    static Texture2D Tex(string f) { string p = A + f; return File.Exists(p) ? Texture2D.File(p) : null; }
    public static GreyboxArt Art(GameObject host)
    {
        var art = host.AddComponent<GreyboxArt>();
        art.paper = new Material(Shader.Find("Deck/PaperBackground")); art.paper.SetFloat("_Scale", 1f); art.paper.SetFloat("_Vignette", 0.55f);
        art.vfx = new Material(Shader.Find("Deck/PowerVfx"));
        art.cardInk = new Material(Shader.Find("Deck/CardInk")); art.cardInk.SetFloat("_Boil", 0.006f); art.cardInk.SetFloat("_Eat", 0f); art.cardInk.SetFloat("_Shadow", 0.55f); art.cardInk.SetVector("_EatGlow", new Vector4(0.35f, 0.75f, 1f, 1f));
        art.angel = new Material(Shader.Find("Deck/AngelEyes")); art.possession = new Material(Shader.Find("Deck/Possession"));
        Texture2D T(string n) => Tex("Placeholders/carte_" + n + ".png");
        art.rat = T("rat"); art.crapaud = T("crapaud"); art.hibou = T("hibou"); art.serpent = T("serpent"); art.gabriel = T("gabriel"); art.roue = T("roue"); art.seraphin = T("seraphin"); art.cherubin = T("cherubin"); art.melchisedech = T("melchisedech"); art.possede = T("possede");
        art.possessionTextTraitor = Tex("Cinematics/texte_sort.png"); art.possessionTextLoyal = Tex("Cinematics/texte_loyal.png");
        art.font = TMPro.TMP_FontAsset.Named("DejaVuSerif SDF"); art.fontBold = TMPro.TMP_FontAsset.Named("DejaVuSerif-Bold SDF");
        art.uiSprites = Directory.GetFiles(A + "UI", "*.png").OrderBy(f => f, StringComparer.Ordinal).Select(Resources.SpriteFile).ToArray();
        art.cardArt = Directory.GetFiles(A + "Placeholders", "carte_*.png").OrderBy(f => f, StringComparer.Ordinal).Select(Texture2D.File).ToArray();
        string[] G(string dir, string pat) => Directory.Exists(A + dir) ? Directory.GetFiles(A + dir, pat, SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).ToArray() : new string[0];
        art.flips = G("Cards", "flip_*.png").Select(Texture2D.File).ToArray(); art.events = G("Cards", "evt_*.png").Select(Texture2D.File).ToArray(); art.decors = G("Decors", "*.png").Select(Texture2D.File).ToArray();
        return art;
    }
    static void Depart(RuntimeInitializeLoadType when)
    {
        foreach (Type t in typeof(LocalGameController).Assembly.GetTypes()) if (t.Namespace != null && t.Namespace.StartsWith("Deck") && t.Name != "WindowRescue" && t.Name != "FrameMeter" && t.Name != "FramePace")
            foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                var a = m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>(); if (a == null || a.when != when) continue;
                try { m.Invoke(null, null); } catch (Exception x) { Debug.LogError("départ " + t.Name + "." + m.Name + " : " + (x.InnerException ?? x)); }
            }
    }
    public static LocalGameController Jeu; public static Camera Cam;
    static void Scene()
    {
        Depart(RuntimeInitializeLoadType.SubsystemRegistration); Depart(RuntimeInitializeLoadType.BeforeSceneLoad);
        var c = new GameObject("Caméra"); Cam = c.AddComponent<Camera>(); Cam.orthographic = true; Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = new Color(0.11f, 0.10f, 0.12f); c.transform.position = new Vector3(0, 0, -10); c.tag = "MainCamera"; Camera.main = Cam;
        if (UnityEngine.Object.FindFirstObjectByType<AudioListener>() == null) c.AddComponent<AudioListener>();
        var es = new GameObject("EventSystem"); es.AddComponent<UnityEngine.EventSystems.EventSystem>(); es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
    }
    /// <summary>Le menu principal, comme au lancement du jeu (lancer avec « -deck-film » : ni page Discord, ni notes de mise à jour).</summary>
    public static TitleMenu Accueil() { Scene(); var g = new GameObject("Accueil"); GreyboxArt art = Art(g); var t = g.AddComponent<TitleMenu>(); t.Build(Cam, art); Depart(RuntimeInitializeLoadType.AfterSceneLoad); return t; }
    /// <summary>Ouvre la scène de la partie avec une graine donnée.</summary>
    public static LocalGameController Partie(int seed, bool robots, Action<LocalGameController> avant = null)
    {
        Scene();
        var g = new GameObject("Partie locale"); g.SetActive(false); Jeu = g.AddComponent<LocalGameController>(); Jeu.uiCamera = Cam; Jeu.art = Art(g); Jeu.seed = seed; Jeu.botsForOtherSeats = robots; Jeu.fullGame = true; avant?.Invoke(Jeu); g.SetActive(true);
        Depart(RuntimeInitializeLoadType.AfterSceneLoad); return Jeu;
    }
}
