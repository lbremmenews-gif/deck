// L'essai au clic du jeu (UI/ClickTest.cs) sans Unity : sa souris et son clavier à lui, l'heure avance image par image, une photo à chaque capture.
//   nuage Clic --parle -deck-click-test <dossier> -deck-click-lots MJ [-deck-mj sacre,borgne]      (à lancer par clic.sh)
//   nuage Clic --parle -deck-solo-test <dossier> -deck-solo-grand [-deck-class crapaud]            (une partie entière, UI/SoloTest.cs : seul.sh)
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using Deck.UI;
public static partial class Plans
{
    public static IEnumerator Clic()
    {
        // la souris de la caméra ne sert pas : l'essai branche la sienne
        Moteur.EachFrame.Clear(); InputSystem.devices.Clear(); InputSystem.devices.Add(Mouse.current); InputSystem.devices.Add(Keyboard.current); Moteur.EachFrame.Add(InputSystem.Flush); Croise.Branche();
        // comme le jeu exporté lancé avec -deck-click-test, ou avec -deck-solo-test pour une partie entière (Net/OnlineGame.cs)
        bool seul = SoloTest.DirFromArgs() != null, grande = seul && SoloTest.GrandFromArgs();
        if (grande) Deck.Authority.ArcanaAuthority.GrandMapMode = true;
        GameLaunch.Solo(grande, seul ? SoloTest.ClassFromArgs() : SoloTest.SoloClass);
        Plateau.Partie(Graine, true);
        float max = Film.N("max", 3600), dit = 0f; var montre = System.Diagnostics.Stopwatch.StartNew();
        while (!Application.Fini && Time.unscaledTime < max)
        {
            yield return null;
            if (Time.unscaledTime > dit + 30f) { dit = Time.unscaledTime; Console.WriteLine("[HEURE] " + dit.ToString("0") + " s jouées en " + montre.Elapsed.TotalSeconds.ToString("0") + " s"); }
        }
        // dans une autre langue : les textes restés en français, et ceux qu'il a fallu rapetisser (UI/LocText.cs les écrit quand on quitte le jeu)
        System.IO.Directory.CreateDirectory(Application.persistentDataPath); LocBoot.DumpMissing();
        Console.WriteLine(Application.Fini ? "essai fini" : "! essai coupé à " + max + " s");
    }
}
