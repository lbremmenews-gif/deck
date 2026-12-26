// Les menus sans Unity : la scène du menu, celle de l'essai en ligne. Deux essais, que menu.sh lance ensemble.
//   nuage Menu --parle -deck-title-shots <dossier>   l'essai des menus qui est dans le jeu (UI/TitleMenu.cs) : chaque page, la Collection, les notes, les héros
//   nuage Menu --parle [--langue de]                 un vrai lancement, à la souris, du message du vocal jusqu'à la table ; le bouton du Discord à chaque arrêt
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Deck.Net;
using Deck.UI;

public static partial class Plans { public static IEnumerator Menu() => Menus.Joue(); }

public static class Menus
{
    private static int _bons, _rates;
    private static bool Juge(bool ok, string quoi) { if (ok) _bons++; else _rates++; Console.WriteLine("[MENU] " + (ok ? "OK     " : "ÉCHEC  ") + quoi); return ok; }

    private static TitleMenu Titre => UnityEngine.Object.FindFirstObjectByType<TitleMenu>();
    private static string Page => typeof(TitleMenu).GetField("_current", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Titre).ToString();
    private static RectTransform Objet(string nom) => Moteur.All<RectTransform>(false).LastOrDefault(r => r.name == nom);
    private static RectTransform Mot(string dit) => Moteur.All<TextMeshProUGUI>(false).LastOrDefault(t => t.text == dit)?.rectTransform;

    public static IEnumerator Joue()
    {
        Ligne.Branche();
        Ligne.Accueil();
        float max = Film.N("max", 900);
        if (TitleMenu.ShotsDirFromArgs() == null) { IEnumerator visite = Visite(); while (visite.MoveNext() && Time.unscaledTime < max) yield return visite.Current; }
        else while (!Application.Fini && Time.unscaledTime < max) yield return null;
        System.IO.Directory.CreateDirectory(Application.persistentDataPath); LocBoot.DumpMissing();
        if (Time.unscaledTime >= max) Juge(false, "essai coupé à " + max + " s");
        Croise.Bilan();
        Console.WriteLine("[MENU] fin : " + _bons + " OK, " + _rates + " échecs, " + Moteur.Errors + " erreurs du jeu");
    }

    /// <summary>Ce que fait un joueur qui ouvre le jeu et crée une table.</summary>
    private static IEnumerator Visite()
    {
        yield return 1.5f;
        Juge(Page == "Discord", "au lancement, le message du vocal (page " + Page + ")");
        yield return Discord("1_vocal");
        yield return Clique(Objet("C'est compris"), "C'EST COMPRIS");
        yield return 1f;
        if (Page == "Notes") { Film.Photo("2_notes"); yield return Clique(Mot("C'EST LU"), "C'EST LU"); yield return 1f; }
        Juge(Page == "Cover", "puis les notes de la bêta, puis le Livre fermé (page " + Page + ")");
        yield return Discord("3_couverture");
        yield return Va(Ecran(TitleMenu.DebugCoverEye)); yield return Clic();
        yield return 4f;
        Juge(Page == "Title", "un clic sur l'œil ouvre le Livre (page " + Page + ")");
        yield return Discord("4_accueil");
        yield return Clique(Objet("Choix JOUER À PLUSIEURS"), "JOUER À PLUSIEURS");
        yield return 1f;
        Juge(Page == "Table", "« Jouer à plusieurs » (page " + Page + ")");
        yield return Discord("5_table");
        yield return Clique(Mot("CRÉER"), "CRÉER");
        yield return new Func<bool>(() => NetTable.Instance != null && Titre.Visible && Titre.TableMode);
        yield return 1f;
        Juge(Titre.TableMode && Page == "Hero", "le salon, avec son code (page " + Page + ")");
        yield return Discord("6_salon");
    }

    /// <summary>Le bouton « Rejoindre le Discord » de la page : la vraie souris le trouve, la page d'invitation s'ouvre, et rien d'autre ne bouge.</summary>
    private static IEnumerator Discord(string ou)
    {
        RectTransform b = Objet("Bouton Discord");
        if (!Juge(b != null, ou + " : le bouton du Discord est là")) yield break;
        TextMeshProUGUI mot = b.GetComponentInChildren<TextMeshProUGUI>();
        string avant = mot.text, page = Page; int demandes = DiscordLink.Asked, ouvertes = Application.Pages.Count;
        Film.Photo(ou);
        yield return Va(Milieu(b)); yield return Clic(); yield return Clic();   // un double clic n'ouvre qu'une page
        yield return 0.2f;
        bool une = DiscordLink.Asked == demandes + 1 && Application.Pages.Count == ouvertes + 1 && Application.Pages.Last() == DiscordLink.Url;
        Juge(une && mot.text != avant && Page == page, ou + " : au clic, l'invitation s'ouvre une fois (" + string.Join(", ", Application.Pages.Skip(ouvertes)) + "), le bouton dit « " + mot.text + " », la page reste " + Page);
        Film.Photo(ou + "_clique");
        yield return 4.5f;
        Juge(mot != null && mot.text == avant, ou + " : puis il redevient « " + (mot != null ? mot.text : "?") + " »");
    }

    // ------------------------------------------------------------------ la main du joueur

    private static Vector2 _main = new Vector2(960f, 40f);
    private static Vector2 Milieu(RectTransform r) => RectTransformUtility.WorldToScreenPoint(Plateau.Cam, r.TransformPoint(r.rect.center));
    /// <summary>Un point de la page du menu (depuis le coin haut gauche) sur l'écran.</summary>
    private static Vector2 Ecran(Vector2 p) => new Vector2(p.x, 1080f - p.y);
    private static void Souris(bool bas) { var m = new MouseState { position = _main }; InputSystem.QueueStateEvent(Mouse.current, bas ? m.WithButton(MouseButton.Left) : m); }
    private static IEnumerator Va(Vector2 but) { Vector2 de = _main; for (int k = 1; k <= 12; k++) { _main = Vector2.Lerp(de, but, k / 12f); Souris(false); yield return null; } yield return 0.15f; }
    private static IEnumerator Clic() { for (int k = 0; k < 8; k++) { Souris(k >= 1 && k < 5); yield return null; } }
    private static IEnumerator Clique(RectTransform r, string quoi)
    {
        if (!Juge(r != null, "« " + quoi + " » est là")) yield break;
        yield return Va(Milieu(r)); yield return Clic();
    }
}
