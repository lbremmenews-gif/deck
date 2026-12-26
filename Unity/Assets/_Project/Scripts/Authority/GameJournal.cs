using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Deck.Authority
{
    /// <summary>
    /// La sauvegarde d'une partie en cours (demande de Loïc du 21 décembre, préparation Steam).
    ///
    /// Le moteur est déterministe : même graine, mêmes gestes dans le même ordre, même partie. Plutôt que de photographier tout l'état
    /// du moteur (des centaines de champs, qui bougent chaque jour), la sauvegarde garde la graine, la table de départ et la liste de
    /// tous les gestes reçus par l'hôte (intentions des joueurs, gestes des robots, temps écoulé de la boule, annonce automatique de
    /// Melchisédech). Reprendre = refaire une partie neuve avec la même graine et rejouer ces gestes, en un instant et sans écran.
    /// Une empreinte (vies, pièces, phase de chacun) vérifie à la relecture qu'on est bien revenu au même endroit.
    ///
    /// Limite assumée : une sauvegarde ne se relit qu'avec la même version du jeu (le tampon build.txt) : une règle changée entre
    /// deux versions referait une autre partie.
    /// </summary>
    public sealed class GameJournal
    {
        public const string Magic = "MELCHISEDEC-SAUVEGARDE 1";

        public string build = "";
        public ulong seed;
        public bool full = true;
        public int forcedPossessed = -1;
        public List<string> classes = new List<string>();
        public List<string> names = new List<string>();
        public bool grandMap, clues = true, relics = true, council = true, eyes = true, oldChief, oldFloors, softBlows, bags = true;
        public int pages, pagesOverride = -1;
        public List<string> recentEvents;   // null : pas de mémoire des événements
        public int lecteurFrequency = 2;
        public string check = "";           // l'empreinte de la partie au moment de l'écriture
        public string mode = "";            // « solo » ou « en_ligne » (qui la reprend)
        public int localSeat = -1;          // le siège de celui qui a écrit la sauvegarde (le joueur en solo, l'hôte en ligne)
        public string savedAt = "";         // la date de l'écriture, pour l'écran « Reprendre »
        /// <summary>Faux si la partie a touché aux réglages d'essai (cartes imposées, Fez) : elle ne se sauvegarde pas.</summary>
        public bool saveable = true;

        /// <summary>Les gestes, dans l'ordre : « S joueur sorte a b c d s1 s2 », « B siège », « T » (boule), « A » (annonce auto), « L résultat » (mini-jeu fini).</summary>
        public readonly List<string> steps = new List<string>();

        public int Count => steps.Count;

        /// <summary>Vrai si ce siège a déjà fait un geste (« S joueur … », ou « B siège » quand l'essai joue à sa place) dans cette partie.</summary>
        public bool PlayedBy(int seat) => steps.Exists(s => s == "B " + seat || s.StartsWith("S " + seat + " ", StringComparison.Ordinal));

        public void AddSubmit(PlayerIntent i)
        {
            if (i == null) return;
            steps.Add("S " + i.playerId + " " + i.kind + " " + i.a + " " + i.b + " " + i.c + " " + i.d + " " + B64(i.s1) + " " + B64(i.s2));
        }

        public void AddBot(int seat) => steps.Add("B " + seat);
        public void AddBall() => steps.Add("T");
        public void AddAutoBoss() => steps.Add("A");
        public void AddLive(string code) => steps.Add("L " + code);

        // ---------------------------------------------------------------- texte

        private static string B64(string s) => string.IsNullOrEmpty(s) ? "-" : Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
        private static string UnB64(string s) => s == "-" || string.IsNullOrEmpty(s) ? "" : Encoding.UTF8.GetString(Convert.FromBase64String(s));
        private static string Bit(bool b) => b ? "1" : "0";

        public string Write()
        {
            var sb = new StringBuilder();
            sb.Append(Magic).Append('\n');
            sb.Append("build=").Append(B64(build)).Append('\n');
            sb.Append("seed=").Append(seed.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("full=").Append(Bit(full)).Append('\n');
            sb.Append("forced=").Append(forcedPossessed).Append('\n');
            sb.Append("classes=").Append(string.Join(",", classes)).Append('\n');
            var nb = new List<string>(); foreach (string n in names) nb.Add(B64(n));
            sb.Append("names=").Append(string.Join(",", nb)).Append('\n');
            sb.Append("flags=").Append(Bit(grandMap)).Append(Bit(clues)).Append(Bit(relics)).Append(Bit(council)).Append(Bit(eyes))
              .Append(Bit(oldChief)).Append(Bit(oldFloors)).Append(Bit(softBlows)).Append(Bit(bags)).Append('\n');
            sb.Append("pages=").Append(pages).Append(',').Append(pagesOverride).Append('\n');
            sb.Append("recent=").Append(recentEvents == null ? "-" : B64(string.Join("\n", recentEvents))).Append('\n');
            sb.Append("lecteur=").Append(lecteurFrequency).Append('\n');
            sb.Append("check=").Append(check).Append('\n');
            sb.Append("mode=").Append(mode).Append('\n');
            sb.Append("local=").Append(localSeat).Append('\n');
            sb.Append("date=").Append(B64(savedAt)).Append('\n');
            sb.Append("---\n");
            foreach (string s in steps) sb.Append(s).Append('\n');
            return sb.ToString();
        }

        /// <summary>Relit une sauvegarde. Null (et la raison) si le texte n'en est pas une.</summary>
        public static GameJournal Read(string text, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(text)) { error = "fichier vide"; return null; }
            string[] lines = text.Replace("\r", "").Split('\n');
            if (lines.Length < 2 || lines[0] != Magic) { error = "ce n'est pas une sauvegarde de Melchisedec"; return null; }
            var j = new GameJournal();
            int k = 1;
            try
            {
                for (; k < lines.Length && lines[k] != "---"; k++)
                {
                    int eq = lines[k].IndexOf('=');
                    if (eq <= 0) continue;
                    string key = lines[k].Substring(0, eq), v = lines[k].Substring(eq + 1);
                    switch (key)
                    {
                        case "build": j.build = UnB64(v); break;
                        case "seed": j.seed = ulong.Parse(v, CultureInfo.InvariantCulture); break;
                        case "full": j.full = v == "1"; break;
                        case "forced": j.forcedPossessed = int.Parse(v, CultureInfo.InvariantCulture); break;
                        case "classes": j.classes = new List<string>(v.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)); break;
                        case "names": j.names = new List<string>(); foreach (string n in v.Split(',')) j.names.Add(UnB64(n)); break;
                        case "flags":
                            j.grandMap = v[0] == '1'; j.clues = v[1] == '1'; j.relics = v[2] == '1'; j.council = v[3] == '1'; j.eyes = v[4] == '1';
                            j.oldChief = v[5] == '1'; j.oldFloors = v[6] == '1'; j.softBlows = v[7] == '1'; j.bags = v[8] == '1';
                            break;
                        case "pages": { string[] p = v.Split(','); j.pages = int.Parse(p[0], CultureInfo.InvariantCulture); j.pagesOverride = p.Length > 1 ? int.Parse(p[1], CultureInfo.InvariantCulture) : -1; break; }
                        case "recent": j.recentEvents = v == "-" ? null : new List<string>(UnB64(v).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)); break;
                        case "lecteur": j.lecteurFrequency = int.Parse(v, CultureInfo.InvariantCulture); break;
                        case "check": j.check = v; break;
                        case "mode": j.mode = v; break;
                        case "local": j.localSeat = int.Parse(v, CultureInfo.InvariantCulture); break;
                        case "date": j.savedAt = UnB64(v); break;
                    }
                }
                for (k++; k < lines.Length; k++) if (lines[k].Length > 0) j.steps.Add(lines[k]);
            }
            catch (Exception e) { error = "ligne " + (k + 1) + " illisible (" + e.Message + ")"; return null; }
            if (j.classes.Count == 0) { error = "aucun héros dans la sauvegarde"; return null; }
            return j;
        }

        /// <summary>Un geste « S … » relu en intention.</summary>
        public static PlayerIntent ParseSubmit(string step)
        {
            string[] p = step.Split(' ');
            return new PlayerIntent
            {
                playerId = int.Parse(p[1], CultureInfo.InvariantCulture), kind = int.Parse(p[2], CultureInfo.InvariantCulture),
                a = int.Parse(p[3], CultureInfo.InvariantCulture), b = int.Parse(p[4], CultureInfo.InvariantCulture),
                c = int.Parse(p[5], CultureInfo.InvariantCulture), d = int.Parse(p[6], CultureInfo.InvariantCulture),
                s1 = UnB64(p[7]), s2 = UnB64(p[8]),
            };
        }
    }
}
