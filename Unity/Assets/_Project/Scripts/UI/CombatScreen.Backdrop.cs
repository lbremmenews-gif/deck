using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les fonds de combat peints (demande de Loïc du 12 décembre : « le fond dans les combats aussi, tout le jeu doit être plus beau »).
    /// Avant : du papier pâle et un décor au trait presque effacé. Chaque combat a maintenant son lieu peint :
    /// Resources/Decors/fond_combat_&lt;rencontre&gt;.jpg (1920 x 1080). Depuis le 13 décembre (Loïc : « c'est laid… il y a plein de choses
    /// derrière les cartes »), le combat se joue dans le Livre de l'intro (Docs/maquette-vfx/fondslivre.js) : la double page ouverte sur
    /// la table, le ciel du lieu peint en haut des pages et dans le pli, rien derrière les cartes, la page nue sous les PV, la main sur la
    /// table sombre. La planche animée au trait n'est plus posée par-dessus. Quelques grains passent dans la lumière (BackdropLife).
    /// Sans image, l'ancien décor reste.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Faux : on garde le papier et les planches au trait (secours).</summary>
        public static bool PaintedFights = true;
        /// <summary>Le fond peint à l'écran (« ch3_boss », « main », « final »…), vide s'il n'y en a pas.</summary>
        public string DebugFightBack = "";
        public int DebugFightBackGrains;

        private RawImage _fightBack;
        private Texture2D _fightBackTex;
        private string _fightBackKey = "", _fightBackMiss = "";

        // Devant la Porte d'un étage, la rencontre s'appelle « _carte » : on retrouve son lieu par son nom.
        private static readonly Dictionary<string, string> FightBackByName = new Dictionary<string, string>
        {
            { "Les Glaneurs", "ch1_a" }, { "Le Rappel", "ch1_b" }, { "La Moisson", "ch1_c" }, { "L'Ophanim", "ch1_elite" }, { "Gabriel", "ch1_boss" },
            { "Les Veilleurs", "ch2_a" }, { "L'Écluse", "ch2_b" }, { "Les Luminaires", "ch2_c" }, { "Le Pendu", "ch2_elite" }, { "La Lune", "ch2_boss" },
            { "Les Jardiniers", "ch3_a" }, { "Le Verger", "ch3_b" }, { "L'Allée des Noms", "ch3_c" }, { "L'Amoureux", "ch3_elite" }, { "Le Vivant", "ch3_boss" },
            { "La Main de Dieu", "main" }, { "Les Reflets", "ch4_a" }, { "Les Harpes", "ch4_b" }, { "Les Braises", "ch4_c" }, { "La Vigie", "ch4_elite" }, { "Le Séraphin", "ch4_boss" },
            { "Le Guichet", "ch5_a" }, { "Les Silos", "ch5_b" }, { "Le Greffe", "ch5_c" }, { "La Papesse", "ch5_elite" }, { "La Justice", "ch5_boss" },
            { "La Table Mise", "ch6_a" }, { "La Page Blanche", "ch6_b" }, { "Les Vêtements Vides", "ch6_c" }, { "La Tablée", "ch6_elite" }, { "Melchisédech", "ch6_boss" },
        };

        /// <summary>Tests (lot FD) : impose ce fond au combat à l'écran, quel qu'il soit ; vide : le fond du combat.</summary>
        public static string DebugForceFightBack = "";
        /// <summary>Les 33 fonds peints, dans l'ordre du jeu (lot FD).</summary>
        public static readonly string[] FightBackKeys =
        {
            "ch1_a", "ch1_b", "ch1_c", "ch1_elite", "ch1_boss", "ch2_a", "ch2_b", "ch2_c", "ch2_elite", "ch2_boss",
            "ch3_a", "ch3_b", "ch3_c", "ch3_elite", "ch3_boss", "main", "ch4_a", "ch4_b", "ch4_c", "ch4_elite", "ch4_boss",
            "ch5_a", "ch5_b", "ch5_c", "ch5_elite", "ch5_boss", "ch6_a", "ch6_b", "ch6_c", "ch6_elite", "ch6_boss", "revelation", "final",
        };

        /// <summary>Le nom du fond peint du combat en cours, vide hors combat.</summary>
        private string FightBackKey()
        {
            if (DebugForceFightBack.Length > 0) return DebugForceFightBack;
            F.FlowView f = Flow;
            if (f == null || f.combat == null) return "";
            if (InRevelation(f)) return "revelation";
            if (f.combat.final) return "final";
            string id = f.combat.encounterId ?? "";
            if (id == "ch4_main" || id == "main_de_dieu") return "main";
            if (id == "final" || id == "diable") return "final";
            if (id.Length > 3 && id[0] == 'c' && id[1] == 'h' && char.IsDigit(id[2]) && id[3] == '_') return id;
            return FightBackByName.TryGetValue(f.combat.encounterName ?? "", out string named) ? named : "";
        }

        /// <summary>Pose (ou retire) le fond peint du combat. Rend vrai s'il est à l'écran : l'ancien décor au trait n'est alors pas posé.</summary>
        private bool UpdateFightBack(bool combat)
        {
            string key = combat && PaintedFights ? FightBackKey() : "";
            // Après le combat (souvenirs, fin de partie), la scène reste dessous sous un voile : le lieu reste aussi.
            if (combat && PaintedFights && key.Length == 0 && _fightBackKey.Length > 0 && (Flow == null || Flow.combat == null || string.IsNullOrEmpty(Flow.combat.encounterId))) key = _fightBackKey;
            if (key.Length > 0 && key == _fightBackMiss) key = "";
            if (key != _fightBackKey)
            {
                Texture2D t = key.Length > 0 ? Resources.Load<Texture2D>("Decors/fond_combat_" + key) : null;
                if (key.Length > 0 && t == null) { _fightBackMiss = key; key = ""; }
                if (key != _fightBackKey)
                {
                    if (_fightBack != null) DestroyNow(_fightBack.gameObject);
                    _fightBack = null;
                    if (_fightBackTex != null && _fightBackTex != t) Resources.UnloadAsset(_fightBackTex);
                    _fightBackTex = t;
                    _fightBackKey = key;
                    DebugFightBackGrains = 0;
                    if (t != null)
                    {
                        RectTransform rt = UiKit.Rect("Fond peint " + key, _chapterLayer);
                        _fightBack = rt.gameObject.AddComponent<RawImage>();
                        _fightBack.texture = t;
                        _fightBack.color = Color.white;
                        _fightBack.raycastTarget = false;
                        PlaceTL(rt, 0, 0, StageW, StageH);
                        rt.SetAsFirstSibling();
                        if (AmbienceOn && _art != null)
                        {
                            BackdropLife life = BackdropLife.Make(rt, _art.Ui("fond_grain"), _art.Ui("fond_eclat"), key);
                            if (life != null) DebugFightBackGrains = life.Count;
                        }
                    }
                }
            }
            DebugFightBack = _fightBackKey;
            return _fightBack != null;
        }
    }
}
