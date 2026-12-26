using TMPro;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Les images et matériaux de la DA utilisés par l'interface greybox (remplis par la scène).
    /// Sans eux, l'interface reste fonctionnelle en simples aplats.
    /// </summary>
    public sealed class GreyboxArt : MonoBehaviour
    {
        public Material paper;     // Deck/PaperBackground
        public Material cardInk;   // Deck/CardInk
        public Material vfx;       // Deck/PowerVfx

        public Texture2D rat, crapaud, hibou, serpent;
        public Texture2D gabriel, roue, seraphin, cherubin, melchisedech, possede;

        [Tooltip("Entracte entre les combats : matériau Deck/AngelEyes (l'ange aux yeux).")]
        public Material angel;

        [Tooltip("Cinématique de la possession : matériau Deck/Possession (planche des héros), phrases du traître et des loyaux.")]
        public Material possession;
        public Texture2D possessionTextTraitor, possessionTextLoyal;

        [Header("Écran de combat")]
        public TMP_FontAsset font, fontBold;
        public Sprite[] uiSprites = new Sprite[0];
        public Texture2D[] cardArt = new Texture2D[0];
        [Tooltip("Ancienne table sombre sous la main (par défaut : la scène au fusain, sol hachuré).")]
        public bool tableSombre;

        /// <summary>Une pièce d'interface par son nom (Art/UI/nom.png), ses mots dans la langue du jeu (LocArt), ou null.</summary>
        public Sprite Ui(string name)
        {
            if (uiSprites != null)
                foreach (Sprite s in uiSprites) if (s != null && s.name == name) return LocArt.Of(s);
            // Pièces ajoutées sans refaire la scène (cadres et écussons du Poisson et du Chien) : Resources/Ui/nom.png, importées en sprite.
            if (string.IsNullOrEmpty(name)) return null;
            if (!UiExtras.TryGetValue(name, out Sprite extra)) { extra = LocArt.LoadSprite("Ui/" + name); UiExtras[name] = extra; }
            return extra;
        }

        private static readonly System.Collections.Generic.Dictionary<string, Sprite> UiExtras = LocArt.Cache<string, Sprite>();

        /// <summary>La carte fixe d'un nom (carte_nom), ou null. Son nom est écrit en français : pour la montrer, LocArt.Of.</summary>
        public Texture2D Card(string name)
        {
            if (cardArt == null) return null;
            foreach (Texture2D t in cardArt) if (t != null && t.name == "carte_" + name) return t;
            return null;
        }

        /// <summary>La carte du Paradis d'un ennemi d'après son identifiant de définition (bestiaire du combat à deck).</summary>
        public string MonsterCardName(string defId, int unitId, bool boss)
        {
            switch ((defId ?? "").ToLowerInvariant())
            {
                case "rongeur": return "affame";
                case "hurleur": return "clairon";
                case "larve": return "choriste";
                case "gomme": return "greffier";
                case "ombre": return "voix";
                case "pendu": return "roue";
                case "lune": return "gabriel";
                case "diable": return "melchisedech";
                case "gardien": return "melchisedech";
                case "delta": return "delta";
                case "le_pendu": return "pendu";
                case "amoureux": return "amoureux";
                case "papesse": return "papesse";
                case "tablee": return "tablee";
                case "la_lune": return "lune";
                case "justice": return "justice";
                case "epouvantail": return "epouvantail";
                case "moissonneur": return "moissonneur";
                case "eclusier": return "eclusier";
                case "luminaire": return "luminaire";
                case "jardinier": return "jardinier";
                case "raccrocheur": return "raccrocheur";
                case "piquet": return "piquet";
                case "reflet": return "reflet";
                case "harpe": return "harpe";
                case "braise": return "braise";
                case "guetteur": return "guetteur";
                case "guichetier": return "guichetier";
                case "tamponneur": return "tamponneur";
                case "oeil": return "oeil_ferme";
                case "main_dieu": return "main";
                case "convive": return "convive";
                case "blanc": return "blanc";
                case "scribe": return "greffier";
                case "vivant": return "cherubin";
                case "seraphin": return "seraphin";
                case "cherubin": return "cherubin";
            }
            if (boss) return "melchisedech";
            string[] others = { "gabriel", "roue", "seraphin", "cherubin" };
            return others[((unitId % 4) + 4) % 4];
        }

        // 13 décembre (« jeu trop lourd ») : les planches des cartes, des événements et des décors de chapitre ne sont plus
        // posées dans la scène (près d'1 Go d'images chargées dès l'ouverture du jeu) : elles sont rangées dans Resources
        // (CardFlips, Decors) et lues à la demande par Extra. Les listes ci-dessous restent vides, sauf scène ancienne.

        [Tooltip("Décors animés des chapitres (Resources/Decors/decor_carte_*.png, decor_combat_*.png ; Art/Decors avant le 13 décembre).")]
        public Texture2D[] decors = new Texture2D[0];

        /// <summary>La planche de décor d'un chapitre : Decor("carte", "echelle"), ou null.</summary>
        public Texture2D Decor(string kind, string chapterId)
        {
            if (string.IsNullOrEmpty(chapterId)) return null;
            string want = "decor_" + kind + "_" + chapterId;
            if (decors != null)
                foreach (Texture2D t in decors) if (t != null && t.name == want) return LocArt.Of(t);
            return Extra("Decors/" + want);
        }

        [Tooltip("Cartes animees des evenements (Resources/CardFlips/evt_*.png, 6 x 6 ; Art/Cards avant le 13 décembre).")]
        public Texture2D[] events = new Texture2D[0];

        public Texture2D EventSheet(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (events != null)
                foreach (Texture2D t in events) if (t != null && t.name == "evt_" + id) return LocArt.Of(t);
            // Planches rangées dans Resources/CardFlips (13 décembre) ; cartes ajoutées sans refaire la scène (Les Backrooms) :
            // Resources/CardArt/evt_<id>.png
            return Extra("CardFlips/evt_" + id) ?? Extra("CardArt/evt_" + id);
        }

        [Tooltip("Planches d'animation (Resources/CardFlips/flip_*.png ; Art/Cards avant le 13 décembre).")]
        public Texture2D[] flips = new Texture2D[0];

        /// <summary>La planche animée qui correspond à une carte fixe (carte_rat → flip_rat), ou null.</summary>
        public Texture2D FlipFor(Texture2D card)
        {
            if (card == null || flips == null) return null;
            string key = "flip_" + card.name.Replace("carte_", "");
            foreach (Texture2D f in flips) if (f != null && f.name == key) return LocArt.Of(f);
            // les héros à débloquer : leurs planches sont dans Resources/CardFlips (aucune scène à refaire)
            return Extra("CardFlips/" + key);
        }

        private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Extras = LocArt.Cache<string, Texture2D>();

        /// <summary>Une image chargée par son nom dans Resources (gardée en mémoire), ses mots dans la langue du jeu (LocArt), ou null.</summary>
        public static Texture2D Extra(string path)
        {
            if (!Extras.TryGetValue(path, out Texture2D t)) { t = LocArt.Load(path); Extras[path] = t; }
            return t;
        }

        /// <summary>Les héros, dans l'ordre de leur numéro d'effet (HeroCard) : les quatre d'entrée, puis les deux à débloquer.</summary>
        public static readonly string[] HeroIds = { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" };

        /// <summary>Carte d'un héros d'après le nom de sa classe (affiché ou identifiant).</summary>
        public Texture2D HeroCard(string className, out int vfxKind)
        {
            string c = (className ?? "").ToLowerInvariant();
            if (c.StartsWith("le ")) c = c.Substring(3);
            if (c.StartsWith("rat")) c = "bouffon"; else if (c.StartsWith("crapaud")) c = "guerrier"; else if (c.StartsWith("hibou")) c = "pretre"; else if (c.StartsWith("serpent")) c = "mage";
            if (c.StartsWith("bouffon")) { vfxKind = 0; return LocArt.Of(rat); }
            if (c.StartsWith("guerrier")) { vfxKind = 1; return LocArt.Of(crapaud); }
            if (c.StartsWith("pr")) { vfxKind = 2; return LocArt.Of(hibou); }
            if (c.StartsWith("mage")) { vfxKind = 3; return LocArt.Of(serpent); }
            // les héros à débloquer (demande de Loïc du 9 décembre) : le Poisson et le Chien
            if (c.StartsWith("poisson")) { vfxKind = 4; return Extra("Heroes/carte_poisson"); }
            if (c.StartsWith("chien")) { vfxKind = 5; return Extra("Heroes/carte_chien"); }
            vfxKind = -1;
            return null;
        }

        /// <summary>Carte du Paradis d'un ennemi : le boss final est Melchisédech, les autres sont répartis de façon stable.</summary>
        public Texture2D EnemyCard(int unitId, string name, bool boss)
        {
            if (boss) return melchisedech;
            switch (((unitId % 4) + 4) % 4)
            {
                case 0: return gabriel;
                case 1: return roue;
                case 2: return seraphin;
                default: return cherubin;
            }
        }
    }
}
