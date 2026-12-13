using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// L'enveloppe du Carole Hotel (idée proposée à Loïc le 13 décembre au soir, sa réponse : « aller met ça » ; règles :
    /// Rules/Flow/ArcanaGame.Envelope.cs ; notice : Docs/CHEF.md). À chaque passage, chacun peut glisser UNE enveloppe de 25, 50 ou 100 pièces
    /// sous la porte d'un autre ; celui qui la reçoit l'apprend à l'oreille, sans nom ; en repartant, toute la table lit qui a reçu combien,
    /// jamais qui l'a glissée (l'avis « Les enveloppes », écrit par les règles).
    /// Dans le hall : le casier « COURRIER » au mur, entre le portrait et le tableau des clés (930, 206, 300 × 148). Un clic : le couloir
    /// des chambres (_hotelView 6), une porte par autre joueur (son signe et le numéro de sa chambre sur la plaque, son nom sur un carton),
    /// trois piles de pièces, et « GLISSER · 50 » : un clic, l'enveloppe file sous la porte choisie.
    /// Images : Docs/maquette-vfx/cinematiques/enveloppe.js (node rendu.js pieces enveloppe &lt;Decors&gt; &lt;Ui&gt;).
    /// Test au clic : lot TC.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _envPickSeat = -1, _envPickAmount = -1;   // la porte choisie (le siège), la somme choisie (l'index dans amounts)
        private float _envSentAt = -99f;                      // l'enveloppe vient de partir : elle file sous la porte (EnvSlide secondes)
        private int _envSentTo = -1;

        /// <summary>Pour le test : le casier est dans le hall ; le couloir est à l'écran ; le nombre de portes ; le bouton répond ; son libellé ;
        /// les enveloppes envoyées ; l'enveloppe file à l'écran ; le dernier murmure (« enveloppe_glissee », « enveloppe_recue »).</summary>
        public bool DebugEnvHall, DebugEnvScreen, DebugEnvButton, DebugEnvSliding;
        public int DebugEnvDoors, DebugEnvSends;
        public string DebugEnvLabel = "", DebugEnvWhisper = "";

        private const float EnvSlide = 1.1f;

        /// <summary>On quitte l'hôtel : rien de choisi au prochain passage.</summary>
        private void EnvelopeLeave() { _envPickSeat = -1; _envPickAmount = -1; _envSentAt = -99f; _envSentTo = -1; }

        // ------------------------------------------------------------------ dans le hall

        /// <summary>Le casier « COURRIER » au mur du hall ; une pastille rouge « +N » si une enveloppe m'est arrivée à ce passage.</summary>
        private void EnvelopeHall(F.FlowView f)
        {
            DebugEnvHall = false;
            F.EnvelopeV e = f.hotel?.envelope;
            if (e == null || !e.open) return;
            Image rack = ToyPiece(_phase, "enveloppe_casier", 930, 206, 300, 148);
            if (rack == null) return;
            DebugEnvHall = true;
            string tip = e.sent
                ? "Ton enveloppe est partie à ce passage : " + e.sentAmount + " pièces sous la porte " + (141 + e.sentTo) + ", chez " + SeatName(f, e.sentTo) + ". Personne ne saura qu'elle vient de toi."
                : "Glisse une enveloppe sous la porte d'un autre joueur : 25, 50 ou 100 pièces, une fois par passage. Il l'apprend à l'oreille, sans ton nom ; "
                  + "en repartant, toute la table lira qui a reçu combien, jamais de qui.";
            if (e.received > 0) tip += " Cette nuit, une enveloppe a glissé sous TA porte : " + e.received + " pièces. Tu ne sais pas de qui.";
            TipOnText(rack.rectTransform, "Le courrier du Carole Hotel", tip);
            if (!f.hotel.ready)
            {
                MakeClickable(rack, () => { _hotelView = 6; Sfx.Play("carte_pioche", 0.5f, 0.9f); Redraw(); });
                HoverLift.Add(rack, rack.rectTransform, new Vector2(0f, -3f));
                DebugTarget("enveloppe:casier", rack);
            }
            if (e.received > 0)
            {
                Image dot = Img(_phase, "pastille_nombre", "Enveloppe reçue");
                dot.color = UiKit.Red;
                Place(dot.rectTransform, 1214f, 222f, 52f, 34f);
                dot.raycastTarget = false;
                TextMeshProUGUI n = Txt(dot.rectTransform, "+" + e.received, 17, UiKit.Cream, true);
                n.enableAutoSizing = true; n.fontSizeMin = 11; n.fontSizeMax = 17;
                Local(n.rectTransform, 0, 0, 48, 30);
            }
        }

        // ------------------------------------------------------------------ le couloir des chambres

        private void DrawEnvelope(PlayerView v, F.FlowView f)
        {
            F.EnvelopeV e = f.hotel.envelope;
            DebugEnvScreen = false; DebugEnvButton = false; DebugEnvDoors = 0;
            if (e == null || !e.open) { _hotelView = 0; return; }
            DebugEnvScreen = true;
            if (!SceneBack(_phase, "enveloppe_couloir")) PaperVeil(_phase, 0.93f, 66f);
            RectTransform box = UiKit.Rect("Le couloir des chambres", _phase);
            PlaceTL(box, 0, 0, StageW, StageH);
            bool ready = f.hotel.ready;
            bool can = e.canSend && !ready;
            if (!can) { _envPickSeat = -1; _envPickAmount = -1; }

            // une porte par autre joueur, debout sur la moquette (son bas à y 680)
            List<F.SeatV> others = f.seats.Where(s => s.player != v.playerId).OrderBy(s => s.player).ToList();
            int n = others.Count;
            var doorAt = new Dictionary<int, float>();
            for (int i = 0; i < n; i++)
            {
                F.SeatV s = others[i];
                int seat = s.player;
                float cx = 960f + (i - (n - 1) * 0.5f) * 380f;
                doorAt[seat] = cx;
                bool picked = can && _envPickSeat == seat, mine = e.sent && e.sentTo == seat;
                // la porte choisie reste pleine, les autres pâlissent (un lavis derrière la porte ne laissait voir que deux
                // traînées jaunes de part et d'autre : 6e passage)
                bool dim = (e.sent && !mine) || (can && _envPickSeat >= 0 && !picked);
                Image door = ToyPiece(box, "enveloppe_porte", cx - 125f, 210f, 250f, 470f);
                if (door == null) { door = Img(box, "__aucun", "Porte"); door.sprite = null; door.color = new Color(0.48f, 0.18f, 0.15f, 1f); PlaceTL(door.rectTransform, cx - 125f, 210f, 250f, 470f); }
                door.name = "Porte de " + s.name;
                if (dim) door.color = new Color(1f, 1f, 1f, 0.6f);
                // la plaque de laiton : le signe du héros et le numéro de sa chambre (141 à 144 : la 145 est celle du Diable)
                Image sign = Img(box, "signe_" + s.classId, "Signe");
                sign.raycastTarget = false;
                if (sign.sprite != null) { sign.color = Color.white; Place(sign.rectTransform, cx - 26f, 338f, 40f, 40f); } else sign.gameObject.SetActive(false);
                TextMeshProUGUI num = Txt(box, (141 + seat).ToString(), 26, UiKit.Ink, true);
                num.raycastTarget = false;
                Place(num.rectTransform, cx + 22f, 339f, 64f, 40f);
                // le nom sur un carton, sur la moquette devant la porte (et, chez moi seul, ce que j'y ai glissé)
                Image tag = Img(box, "carton_note", "Nom");
                tag.raycastTarget = false;
                Place(tag.rectTransform, cx, 706f, mine ? 320f : 250f, 42f);   // « nom · 100 pièces » tient sans toucher les bords
                if (tag.sprite == null) tag.color = UiKit.Cream;
                TextMeshProUGUI nm = Txt(tag.rectTransform, mine ? s.name + "  ·  " + e.sentAmount + " pièces" : s.name, 19, picked || mine ? UiKit.Red : UiKit.Ink, picked || mine);
                nm.enableAutoSizing = true; nm.fontSizeMin = 12; nm.fontSizeMax = 19;
                nm.textWrappingMode = TextWrappingModes.NoWrap;
                Local(nm.rectTransform, 0, -1, mine ? 292 : 226, 34);
                if (can)
                {
                    MakeClickable(door, () => { _envPickSeat = seat; Sfx.Play("suite_porte", 0.25f, 1.25f); Redraw(); });
                    HoverLift.Add(door, door.rectTransform, new Vector2(0f, -6f));
                    DebugTarget("enveloppe:porte" + seat, door);
                }
                DebugEnvDoors++;
            }

            // l'enveloppe qui vient de partir : elle file sous la porte (la glissade est animée plus bas)
            float sentAt = _envSentAt;
            RectTransform fly = null;
            if (e.sent && Now - sentAt < EnvSlide && _envSentTo == e.sentTo && doorAt.ContainsKey(e.sentTo))
            {
                Image env = ToyPiece(box, "enveloppe", 450f, 695f, 220f, 150f);
                if (env != null) { env.raycastTarget = false; fly = env.rectTransform; }
            }

            // les trois piles de pièces (25, 50, 100), chacune sur son carton
            int gold = f.gold;
            for (int k = 0; k < e.amounts.Count && k < 3; k++)
            {
                int amount = e.amounts[k], kk = k;
                float px = 1040f + k * 170f;
                bool afford = gold >= amount, picked = can && _envPickAmount == k;
                if (picked)
                {
                    Image wash = Img(box, "lavis_jaune", "Somme choisie");
                    wash.raycastTarget = false;
                    if (wash.sprite != null) wash.color = Color.white; else wash.color = new Color(1f, 0.85f, 0.35f, 0.35f);
                    Place(wash.rectTransform, px, 806f, 160f, 124f);
                }
                Image pile = ToyPiece(box, "enveloppe_pieces_" + amount, px - 70f, 752f - (picked ? 6f : 0f), 140f, 105f);
                Image lab = Img(box, "carton_note", "Somme");
                Place(lab.rectTransform, px, 878f, 150f, 36f);
                if (lab.sprite == null) lab.color = UiKit.Cream;
                TextMeshProUGUI t = Txt(lab.rectTransform, amount + " pièces", 18, picked ? UiKit.Red : UiKit.Ink, picked);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                Local(t.rectTransform, 0, -1, 136, 30);
                if (!afford || !can)
                {
                    if (pile != null) pile.color = new Color(1f, 1f, 1f, 0.4f);
                    lab.color = new Color(lab.color.r, lab.color.g, lab.color.b, 0.55f);
                }
                if (pile != null && can && afford)
                {
                    MakeClickable(pile, () => { _envPickAmount = kk; Sfx.Play("or", 0.45f); Redraw(); });
                    HoverLift.Add(pile, pile.rectTransform, new Vector2(0f, -5f));
                    DebugTarget("enveloppe:somme" + amount, pile);
                }
                else if (pile != null) pile.raycastTarget = false;
            }

            // ce que ça fait, en clair, sur un carton
            Image help = Img(box, "carton_aide", "Carton de l'enveloppe");
            Place(help.rectTransform, 560f, 820f, 640f, 132f);
            if (help.sprite != null) help.color = Color.white;
            TextMeshProUGUI what = Txt(help.rectTransform, EnvelopeExplain(f, e, gold), 20, UiKit.Ink, false);
            what.textWrappingMode = TextWrappingModes.Normal;
            Local(what.rectTransform, 0, -2, 590, 110);
            what.enableAutoSizing = true; what.fontSizeMin = 14; what.fontSizeMax = 20;

            // le bouton : un clic, l'enveloppe part
            bool go = can && _envPickSeat >= 0 && _envPickAmount >= 0 && _envPickAmount < e.amounts.Count && gold >= e.amounts[_envPickAmount];
            string label = EnvelopeLabel(f, e, gold, go);
            Button send = KitButton(box, go ? "bouton_jaune" : "bouton_sombre", label, 1210f, 952f, 520f, 76f, label.Length > 24 ? 20 : 25, go ? UiKit.Ink : UiKit.Cream, () => EnvelopeSend(f));
            send.interactable = go;
            DebugEnvButton = go;
            DebugEnvLabel = label;
            if (go) DebugTarget("enveloppe:glisser", send.targetGraphic);

            // le titre et la languette du retour (comme devant le Manchot, le Diable et Napoléon)
            Image rib = Img(_phase, "ruban_titre", "Ruban");
            Place(rib.rectTransform, 960, 132, 520, 84);
            if (rib.sprite == null) rib.color = UiKit.Cream;
            TextMeshProUGUI title = Txt(rib.rectTransform, "L'ENVELOPPE", 26, UiKit.Ink, true, TextAlignmentOptions.Center, 6);
            Local(title.rectTransform, 0, -2, 440, 56);
            title.enableAutoSizing = true; title.fontSizeMin = 18; title.fontSizeMax = 26;
            Image back = Img(_phase, "languette_retour", "Retour");
            Place(back.rectTransform, 85, 950, 190, 120);
            if (back.sprite == null) back.color = UiKit.Red;
            MakeClickable(back, HotelBack);
            HoverLift.Add(back, back.rectTransform, new Vector2(8f, 0f));
            DebugTarget("enveloppe:retour", back);

            // la glissade : de la main (le carton) jusqu'à la fente sous la porte, en rapetissant, puis elle passe dessous
            if (fly != null && doorAt.TryGetValue(e.sentTo, out float tx))
            {
                Vector2 from = new Vector2(560f, 770f), to = new Vector2(tx, 668f);
                DebugEnvSliding = true;
                _mapAnim.Add((now, st) =>
                {
                    if (fly == null) return;
                    float k = Mathf.Clamp01((now - sentAt) / EnvSlide);
                    float m = Mathf.Clamp01(k / 0.75f), ease = 1f - (1f - m) * (1f - m);
                    Vector2 p = Vector2.Lerp(from, to, ease);
                    p.y -= Mathf.Sin(m * Mathf.PI) * 70f;   // une petite courbe, comme une lettre lancée sur la moquette
                    float sc = Mathf.Lerp(1f, 0.5f, ease);
                    fly.anchoredPosition = new Vector2(p.x, -p.y);   // ToyPiece : pivot au milieu
                    fly.localScale = new Vector3(sc, sc, 1f);
                    fly.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(-14f, 3f, ease));
                    Image im = fly.GetComponent<Image>();
                    if (im != null) im.color = new Color(1f, 1f, 1f, k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f);
                    if (k >= 1f) { DebugEnvSliding = false; fly.gameObject.SetActive(false); fly = null; Redraw(); }
                });
            }
            else DebugEnvSliding = false;
        }

        private static string SeatName(F.FlowView f, int seat)
        {
            F.SeatV s = f.seats.FirstOrDefault(x => x.player == seat);
            return s != null ? s.name : "?";
        }

        private string EnvelopeLabel(F.FlowView f, F.EnvelopeV e, int gold, bool go)
        {
            if (e.sent) return "C'EST GLISSÉ";
            if (f.hotel.ready) return "TU REPARS";
            if (!e.canSend) return e.amounts.Count > 0 && gold < e.amounts[0] ? "IL TE MANQUE " + (e.amounts[0] - gold) + " PIÈCE" + (e.amounts[0] - gold > 1 ? "S" : "") : "PLUS D'ENVELOPPE";
            if (_envPickSeat < 0 && _envPickAmount < 0) return "CHOISIS UNE PORTE ET UNE SOMME";
            if (_envPickSeat < 0) return "CHOISIS UNE PORTE";
            if (_envPickAmount < 0) return "CHOISIS UNE SOMME";
            return go ? "GLISSER  ·  " + e.amounts[_envPickAmount] + " PIÈCES" : "PAS ASSEZ DE PIÈCES";
        }

        /// <summary>Ce que fait l'enveloppe, en deux ou trois phrases sans jargon ; ce qui m'est arrivé à ce passage.</summary>
        private string EnvelopeExplain(F.FlowView f, F.EnvelopeV e, int gold)
        {
            string got = e.received > 0 ? " Cette nuit, une enveloppe a glissé sous ta porte : " + e.received + " pièces. Tu ne sais pas de qui." : "";
            if (e.sent) return "Ton enveloppe a glissé sous la porte " + (141 + e.sentTo) + ", chez " + SeatName(f, e.sentTo) + " : " + e.sentAmount + " pièces. Personne ne saura qu'elle vient de toi." + got;
            if (f.hotel.ready) return "Tu repars : plus d'enveloppe à ce passage." + got;
            if (!e.canSend) return "Il faut au moins " + (e.amounts.Count > 0 ? e.amounts[0] : 25) + " pièces pour remplir une enveloppe. Tu en as " + gold + "." + got;
            return "Choisis une porte et une somme : l'enveloppe part tout de suite. Celui qui la reçoit l'apprend à l'oreille, sans ton nom. En repartant, toute la table lira qui a reçu combien, jamais de qui." + got;
        }

        /// <summary>Un clic : l'enveloppe part chez l'hôte (IntentKind.Envelope, a = le siège, b = l'index de la somme) et file sous la porte.</summary>
        private void EnvelopeSend(F.FlowView f)
        {
            F.EnvelopeV e = f?.hotel?.envelope;
            if (e == null || !e.canSend || f.hotel.ready || _envPickSeat < 0 || _envPickAmount < 0 || _envPickAmount >= e.amounts.Count) return;
            int seat = _envPickSeat, k = _envPickAmount;
            _envSentAt = Now; _envSentTo = seat;
            _envPickSeat = -1; _envPickAmount = -1;
            Sfx.Play("carte_defausse", 0.7f, 0.85f);
            Sfx.Play("or", 0.4f, 1f, 0.15f);
            DebugEnvSends++;
            PlayFlow(FK.Envelope, seat, k);
        }

        /// <summary>Les lignes privées de l'enveloppe (« enveloppe_glissee » : la mienne est partie ; « enveloppe_recue » : une est arrivée) : à l'oreille.</summary>
        private void EnvelopeLines(IReadOnlyList<EventLine> newLines)
        {
            if (newLines == null) return;
            foreach (EventLine l in newLines)
            {
                if (l.kind != "enveloppe" || string.IsNullOrEmpty(l.text)) continue;
                ShowWhisper(l.text);
                DebugEnvWhisper = l.key ?? "";
                if (l.key == "enveloppe_recue") Sfx.Play("carte_defausse", 0.5f, 1.1f, 0.2f);
            }
        }
    }
}
