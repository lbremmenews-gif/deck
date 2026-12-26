using System.Collections.Generic;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Traduit le journal de la partie en sensations : un son par événement, secousses, arrêts sur image, mots tamponnés,
    /// compteur d'enchaînement, jingles, voix off. Un seul appel par ligne de journal : Feel.OnLine(ligne, rectDeLUnité, délai).
    /// Le délai est le temps qui reste avant que le coup ne tombe à l'écran (0 si l'écran n'anime pas la ligne).
    /// </summary>
    public static class Feel
    {
        /// <summary>Même forme que CombatScreen.TryUnitRect : centre et taille d'une unité, en coordonnées de scène.</summary>
        public delegate bool UnitRect(int id, out Vector2 center, out Vector2 size);

        /// <summary>Le dernier « GROS COUP » ou « ÉNORME » écrit, en temps réel.</summary>
        private static float _bigWordAt = -10f;

        /// <summary>Après un combat : qui a fait quoi (à montrer sur l'écran des souvenirs). Vidé au combat suivant.</summary>
        public static readonly List<string> Recap = new List<string>();

        private static int _marksThisCard;

        public static void OnLine(EventLine l, UnitRect rect, float delay = 0f)
        {
            if (l == null || string.IsNullOrEmpty(l.kind)) return;
            Vector2 c = default, size = default;
            bool hasTarget = rect != null && l.targetId >= 0 && rect(l.targetId, out c, out size);
            switch (l.kind)
            {
                // ---------------- le combat ----------------
                case "CombatStarted": Recap.Clear(); Juice.ClearChains(); Sfx.Play("melange", 0.8f); break;
                case "RoundStarted": Juice.ClearChains(); Sfx.Play("debut_tour", 0.7f); break;
                case "MonsterTurn": Juice.ClearChains(); Sfx.Play("ange_elan", 0.7f); break;
                case "TurnEnded": Sfx.Play("fin_tour", 0.6f); break;
                case "CardPlayed": _marksThisCard = 0; Sfx.Varied("carte_jouee", 0.9f); break;
                case "Drawn": case "CardDrawn": Sfx.Varied("carte_pioche", 0.5f, 0.1f); break;
                case "Discarded": case "Exhausted": Sfx.Varied("carte_defausse", 0.5f, 0.1f); break;
                case "Damaged":
                    {
                        int amount = l.amount;
                        bool onHero = l.vfx == "coup_ange" || l.vfx == "stigmate";
                        Juice.After(delay, () =>
                        {
                            Sfx.Hit(amount, onHero);
                            if (amount <= 0) return;
                            Juice.Shake(Mathf.Min(3f + amount * 0.45f, 13f), 0.25f);
                            if (amount >= 8) Juice.HitStop(amount >= 16 ? 0.06f : 0.035f);
                            if (onHero && amount >= 10) Juice.Flash(UiKit.Red, 0.14f, 0.18f);
                        });
                        // La Gueule du Serpent : l'ange est avalé tout rond (il tombe juste après)
                        if (l.vfx == "gobe" && hasTarget)
                        {
                            Vector2 at = new Vector2(c.x, c.y + size.y * 0.18f); // sur la carte avalée : au-dessus, il y a sa bulle d'intention
                            Juice.After(delay, () => { Juice.Word("GOBÉ", at, UiKit.Green, 60f); Sfx.Play("morsure", 0.9f); Juice.HitStop(0.1f); });
                        }
                        break;
                    }
                case "Blocked": Sfx.Varied("armure", 0.7f, 0.06f, delay); break;
                case "Healed":
                    // un soin qui ne rend rien le dit (retour de Loïc : la carte avait l'air cassée) ; pourquoi : la bulle « Vie en entrant » de la barre
                    if (l.amount <= 0 && l.vfx == "soin")
                    {
                        if (hasTarget) { Vector2 at = new Vector2(c.x, c.y - size.y * 0.12f); Juice.After(delay, () => Juice.Word("RIEN À SOIGNER", at, UiKit.Ochre, 40f)); }
                        break;
                    }
                    Sfx.Play("soin", 0.8f, 1f, delay); break;
                case "Marked": Sfx.Presage(_marksThisCard++, delay); break;
                case "MarksConsumed": Sfx.Play("presages_effaces", 0.8f, 1f, delay); break;
                case "Buffed":
                    {
                        // le familier du Serpent a ses propres bruits, calés sur ses gestes (CombatScreen.Familiar)
                        if (l.vfx == null || !l.vfx.StartsWith("familier_") && l.vfx != "mouton") Sfx.Play("bonus", 0.7f, 1f, delay);   // un mouton prend le coup : il bêle
                        // Les états (Ventre, Couteau planté) ont déjà leur mot sur la pastille : ici seulement ce qui n'a pas d'état.
                        // « bouchee » vers un autre que soi-même : un gardien trop gros, à qui le Serpent arrache une Bouchée.
                        string w = null; Color wc = UiKit.Green;
                        if (l.vfx == "bouchee" && l.targetId != l.sourceId) { w = "UNE BOUCHÉE"; wc = UiKit.Red; }
                        else if (l.vfx == "rodage") { w = "RODÉE"; wc = UiKit.Ochre; }
                        else if (l.vfx == "couteau_revient") { w = "LE COUTEAU REVIENT"; wc = UiKit.Ink; }
                        else if (l.vfx == "peau_repousse") { w = "LA PEAU REPOUSSE" + (l.amount > 0 ? " : " + l.amount : ""); wc = UiKit.Green; }
                        if (w != null && hasTarget)
                        {
                            Vector2 at = new Vector2(c.x, c.y - size.y * 0.12f); // sur la carte : au-dessus, il y a les bulles d'intention des anges voisins
                            Juice.After(delay, () => Juice.Word(w, at, wc, 40f));
                        }
                        break;
                    }
                case "Weakened": case "Cursed": Sfx.Play("malus", 0.6f, 1f, delay); break;
                case "Seized":
                    Sfx.Play("malus", 0.6f, 1f, delay);
                    // la Saisie : le Gage a rattrapé les PV, l'ange tombe tout de suite (il peut arriver au milieu du tour des héros)
                    if (l.vfx == "saisie" && hasTarget)
                    {
                        Vector2 at = new Vector2(c.x, c.y - size.y * 0.5f - 40f);
                        Juice.After(delay, () => { Juice.Word("SAISI", at, UiKit.Ochre, 56f); Juice.HitStop(0.08f); });
                    }
                    break;
                case "Stunned": Sfx.Play("etourdi", 0.7f, 1f, delay); break;
                case "Voice": Sfx.Play("murmure", 0.8f); break;
                case "Revived": Sfx.Play("heros_releve", 0.8f, 1f, delay); break;
                case "FoeDied": Juice.After(delay, () => { Sfx.Play("mort_ange", 0.9f); Juice.Shake(7f, 0.3f); }); break;
                case "Downed":
                    Juice.After(delay, () => { Sfx.Play("heros_tombe"); Juice.Shake(14f, 0.45f); Juice.HitStop(0.1f); Juice.Flash(UiKit.Red, 0.28f, 0.3f); });
                    break;
                case "GrandArcane":
                    Juice.After(delay, () =>
                    {
                        Sfx.Play("grand_arcane");
                        if (hasTarget) Juice.StampAt("ASSAUT GÉNÉRAL", c, UiKit.Red, 62f, -18f); else Juice.Stamp("ASSAUT GÉNÉRAL", UiKit.Red, 150f);
                        Juice.Flash(UiKit.Cream, 0.5f, 0.3f);
                        Juice.HitStop(0.16f);
                        Juice.Shake(34f, 0.8f); // la plus forte secousse du jeu
                    });
                    break;

                // ---------------- les moments forts (calculés par le déroulé, les mêmes pour toute la table) ----------------
                case "ressenti": Thrill(l, rect, hasTarget, c, size, delay); break;

                // ---------------- le reste de la partie ----------------
                case "jingle":
                    if (!MusicPlayer.Jingle(l.key))
                        Sfx.Play(l.key == "jingle_victoire" ? "victoire" : l.key == "jingle_defaite" ? "defaite" : l.key == "jingle_possession" ? "possession" : "marteau");
                    break;
                case "lecteur": Narrator.Say(l.key, l.text, l.amount / 10f); break;
                case "or": Sfx.Play("or"); break;
                case "dime": Sfx.Play("dime"); break;
                case "indice": Sfx.Play("indice"); break;
                case "hotel": Sfx.Play("hotel_cloche"); break;
                case "tribunal": Sfx.Play("tribunal"); break;
                case "evenement": Sfx.Play("vote_ouvert", 0.8f); break;
                case "vote": Sfx.Play("vote_resultat"); break;
                case "chapitre": Sfx.Play("etape"); break;
                case "delivrance": Sfx.Play("heros_releve"); break;
                case "tresor": Sfx.Play("or"); break;   // La Carte au trésor : le coffre est trouvé
                case "prison": Sfx.Play("chaine"); break;        // la prison de Guantanamen se ferme
                case "prison_ouvre": Sfx.Play("cles"); break;
                case "chats":            // La Boîte de Schrödinger : ils sortent tous à la fois
                    Sfx.Play("miaou", 0.8f); Sfx.Play("mini_passager_miaou", 0.6f, 0.8f, 0.35f); Sfx.Play("miaou", 0.5f, 1.4f, 0.7f); break;
                case "chats_partent": Sfx.Play("mini_passager_miaou", 0.5f, 0.9f); break;
            }
        }

        private static void Thrill(EventLine l, UnitRect rect, bool hasTarget, Vector2 c, Vector2 size, float delay)
        {
            Vector2 ac = default, asz = default;
            bool hasActor = rect != null && l.sourceId >= 0 && rect(l.sourceId, out ac, out asz);
            Vector2 under = hasActor ? new Vector2(ac.x, ac.y + asz.y * 0.5f + 96f) : default;
            switch (l.key)
            {
                case "enchainement":
                    Sfx.Chain(l.amount);
                    if (hasActor) Juice.Chain(l.sourceId, under, l.amount, -1);
                    if (!string.IsNullOrEmpty(l.text))
                    {
                        Juice.Stamp(l.text, l.amount >= 8 ? UiKit.Red : UiKit.Ochre, l.amount >= 8 ? 130f : 110f);
                        Sfx.Play("palier");
                        Juice.Shake(l.amount >= 8 ? 10f : 6f, 0.3f);
                    }
                    break;
                case "degats_tour":
                    {
                        int id = l.sourceId, total = l.amount;
                        if (hasActor) Juice.After(delay, () => Juice.Chain(id, under, -1, total));
                        break;
                    }
                case "carnage":
                    Juice.After(delay, () => { Juice.Stamp("CARNAGE", UiKit.Red, 160f); Sfx.Play("carnage"); Juice.Shake(16f, 0.5f); Juice.Flash(UiKit.Cream, 0.4f, 0.25f); });
                    break;
                case "gros_coup":
                    {
                        bool giant = l.vfx == "geant";
                        Vector2 at = hasTarget ? new Vector2(c.x, c.y - size.y * 0.5f - 40f) : new Vector2(960f, 300f);
                        Juice.After(delay, () =>
                        {
                            // un coup sur tous les anges : un seul mot, les autres se posaient sur les nombres (24 décembre)
                            bool again = Time.unscaledTime - _bigWordAt < 0.6f;
                            if (!again) { _bigWordAt = Time.unscaledTime; Juice.Word(giant ? "ÉNORME" : "GROS COUP", at, UiKit.Ochre, giant ? 64f : 46f); }
                            Juice.HitStop(giant ? 0.14f : 0.09f);
                            Juice.Shake(giant ? 20f : 13f, giant ? 0.5f : 0.35f);
                            Juice.Flash(UiKit.Cream, giant ? 0.45f : 0.3f, 0.2f);
                            if (l.amount < 25) Sfx.Play("gros_coup", 0.9f);
                        });
                        break;
                    }
                case "coup_de_grace":
                    {
                        Vector2 at = hasTarget ? new Vector2(c.x, c.y + size.y * 0.28f) : new Vector2(960f, 420f); // sous le nombre des dégâts, plus dessus
                        Juice.After(delay, () => { Juice.Word("COUP DE GRÂCE", at, UiKit.Red, 50f); Sfx.Play("coup_de_grace"); Juice.HitStop(0.12f); Juice.Shake(10f, 0.35f); });
                        break;
                    }
                case "double":
                    Juice.After(delay, () => { Juice.Stamp(l.text, UiKit.Red, 140f); Sfx.Play("carnage"); Juice.Shake(14f, 0.4f); });
                    break;
                case "bilan_tour": Juice.Ribbon(l.text); break;
                case "record": Juice.Stamp("RECORD DE LA TABLE : " + l.amount, UiKit.Ochre, 84f); Sfx.Play("record"); break;
                case "rempart": Juice.Stamp("REMPART", UiKit.Blue, 130f); Sfx.Play("rempart"); break;
                case "recap": case "recap_gros_coup": case "recap_enchainement":
                    if (!string.IsNullOrEmpty(l.text)) Recap.Add(l.text);
                    break;
            }
        }
    }
}
