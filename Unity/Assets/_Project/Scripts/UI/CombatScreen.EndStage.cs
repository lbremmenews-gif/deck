using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// La feuille de fin de partie sur la scène de théâtre (24 décembre, « trop austère ») : le rideau s'ouvre sur un fond sauge quand les restes
    /// l'emportent, vermillon quand c'est Melchisédech. À gauche, celui qui le portait ; à droite, une affiche par distinction, au bandeau
    /// de la couleur de son héros ; dessous, le meilleur tour de la table. La colonne des vies s'efface.
    /// Avant, le bandeau d'un premier écran disait déjà le même titre et la même phrase : il est retiré, le film mène droit ici.
    /// Maquette : Docs/maquette-vfx/finscene.js, qui lit les mesures Es… ci-dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float EsHeadY = 134f, EsTitleY = 228f, EsTextY = 300f, EsTop = 346f, EsH = 436f, EsHostX = 290f, EsHostW = 279f, EsHostLineY = 850f;
        // une distinction : sa place, puis ce qu'elle porte, depuis son bord haut
        private const float EsX = 1168f, EsW = 248f, EsStep = 264f, EsBand = 58f, EsCardX = -40f, EsCardY = 78f, EsCardW = 128f, EsCardH = 200f, EsMedalX = 76f, EsMedalY = 72f, EsMedalW = 84f, EsMedalH = 110f, EsNumY = 328f, EsLegendY = 392f;
        private const float EsBestX = 998f, EsBestY = 852f, EsBestW = 964f, EsStatsY = 936f, EsButtonX = 1662f, EsReplayY = 850f, EsQuitY = 930f, EsNoteY = 992f;
        private float _overShownAt = -1f;

        /// <summary>La couleur du bandeau d'un héros sur une affiche crème (récompenses, fin de partie).</summary>
        private static Color HeroBand(string cls) => Color.Lerp(ClassInk(cls), UiKit.Ink, cls == "hibou" ? 0.2f : 0.1f);

        private void DrawEndStage(F.FlowView f, F.OverV o, string head, bool restes)
        {
            if (_overShownAt < 0f) { _overShownAt = Now; if (restes) Confetti(); }
            if (_othersSig != "grille" && _v != null) DrawOthers(_v);   // la colonne des vies laisse la place au rideau
            int hue = restes ? 1 : NsRed;
            Stage(_phase, hue, EsTitleY, 52f);

            TitleRibbon(head, EsHeadY, 900, 76, restes ? UiKit.Ochre : UiKit.Cream, UiKit.Ink, 36);
            TextMeshProUGUI t = Txt(_phase, Caps(o.title), 74, UiKit.Cream, true, TextAlignmentOptions.Center, 6);
            Place(t.rectTransform, 960, EsTitleY, 1300, 92);
            t.enableAutoSizing = true; t.fontSizeMin = 34; t.fontSizeMax = 74; t.textWrappingMode = TextWrappingModes.NoWrap;
            Gothic(t, o.title);
            TextMeshProUGUI body = Txt(_phase, o.text, 25, UiKit.Cream, false, TextAlignmentOptions.Center);
            Place(body.rectTransform, 960, EsTextY, 1380, 40);
            body.enableAutoSizing = true; body.fontSizeMin = 16; body.fontSizeMax = 25; body.textWrappingMode = TextWrappingModes.NoWrap;

            EndHost(f, o);
            var list = o.awards.Where(a => a.key != "pretre" && a.key != "meilleur_tour").Take(5).ToList();
            for (int i = 0; i < list.Count; i++) EndAward(f, list[i], EsX + (i - (list.Count - 1) * 0.5f) * EsStep, _overShownAt + NsOpen * 0.6f + i * 0.12f);
            EndBest(o.awards.FirstOrDefault(a => a.key == "meilleur_tour"));

            TextMeshProUGUI stats = Txt(_phase, "Étages franchis : " + o.chaptersCleared + "    ·    Délivrances : " + o.exorcisms + "    ·    Erreurs du tribunal : " + o.wrongVerdicts,
                22, UiKit.Cream, false, TextAlignmentOptions.Center);
            Place(stats.rectTransform, EsBestX, EsStatsY, EsBestW, 36);
            stats.enableAutoSizing = true; stats.fontSizeMin = 14; stats.fontSizeMax = 22; stats.textWrappingMode = TextWrappingModes.NoWrap;

            // en ligne : tout le monde a REJOUER, et chacun revient à la même table, avec le même code (Loïc, 22 décembre)
            Action again = _seats.LocalSeats ? () => NewGameRequested?.Invoke() : _seats.Replay;
            if (again != null) KitButton(_phase, "bouton_jaune", "REJOUER", EsButtonX, EsReplayY, 270, 70, 28, UiKit.Ink, () => again());
            KitButton(_phase, "bouton_creme", "QUITTER", EsButtonX, EsQuitY, 200, 54, 21, UiKit.Ink, QuitToTitle);
            if (!_seats.LocalSeats && !string.IsNullOrEmpty(_seats.ReplayNote))
            {
                EndSlip(Deck.Rules.Loc.T(_seats.ReplayNote), EsButtonX, EsNoteY, 390, 44, 1f, true);
            }
            StageOpens(_phase, hue, 52f, _overShownAt);
        }

        /// <summary>Celui qui portait Melchisédech : sa grande carte tamponnée, et ce qu'il a fait de la partie.</summary>
        private void EndHost(F.FlowView f, F.OverV o)
        {
            if (o.possessedPlayer < 0) return;
            float cy = EsTop + EsH * 0.5f;
            BigCard(_phase, FlipNamed(ClassOf(f, o.possessedPlayer)), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, EsHostX, cy, EsHostW, EsH, 2f);
            Image stamp = Img(_phase, "tampon_ordonne", "L'ordonné");
            Place(stamp.rectTransform, EsHostX, cy + 20f, 344, 100);
            stamp.rectTransform.localEulerAngles = new Vector3(0, 0, 11f);
            stamp.raycastTarget = false;
            if (stamp.sprite == null) stamp.color = UiKit.Red;
            F.AwardV pretre = o.awards.FirstOrDefault(a => a.key == "pretre");
            if (pretre == null) return;
            // « Le Rat : 3 yeux ouverts, jamais pris. » : traduite entière, puis sans le nom (le chinois met « ： »)
            string line = Deck.Rules.Loc.T(pretre.text);
            int cut = line.IndexOfAny(new[] { ':', '：' });
            if (cut > 0) line = line.Substring(cut + 1).Trim();
            if (line.Length > 0) line = char.ToUpperInvariant(line[0]) + line.Substring(1);
            EndSlip(line, EsHostX, EsHostLineY, 390, 66, -1f, false);
        }

        /// <summary>Un mot, déjà traduit, sur un billet de papier : à même la scène, il passait sur le bord du rideau.</summary>
        private void EndSlip(string said, float cx, float cy, float w, float h, float tilt, bool green)
        {
            RectTransform paper = Ticket(_phase, "", "", "", cx, cy, w, h, tilt, null);
            TextMeshProUGUI t = Txt(paper, "", 21, green ? UiKit.Hex(0x2f6b45) : UiKit.Ink, green, TextAlignmentOptions.Center);
            LocText.PutShown(t, said);
            Local(t.rectTransform, 0f, 0f, w - 28f, h - 8f);
            t.textWrappingMode = TextWrappingModes.Normal; t.raycastTarget = false;
            t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 21;
        }

        /// <summary>Une distinction : le bandeau à la couleur du héros, sa carte et sa cocarde, le chiffre qui monte, ce qu'il compte.</summary>
        private void EndAward(F.FlowView f, F.AwardV a, float cx, float start)
        {
            string cls = a.player >= 0 ? ClassOf(f, a.player) : "";
            Image sheet = Img(_phase, "paquet_feuille", "Distinction " + a.title);
            if (sheet.sprite == null) sheet.color = UiKit.Cream;
            sheet.raycastTarget = false;
            RectTransform s = sheet.rectTransform;
            Place(s, cx, EsTop + EsH * 0.5f, EsW, EsH);
            const float top = -EsH * 0.5f;
            Image band = Img(s, "paquet_bandeau", "Bandeau"); band.raycastTarget = false; band.color = HeroBand(cls);
            Local(band.rectTransform, 0f, top + EsBand * 0.5f, EsW, EsBand);
            TextMeshProUGUI at = Txt(band.rectTransform, a.title, 21, UiKit.Cream, true, TextAlignmentOptions.Center, 2);
            Local(at.rectTransform, 0f, 1f, EsW - 26f, 34f);
            at.enableAutoSizing = true; at.fontSizeMin = 12; at.fontSizeMax = 21; at.textWrappingMode = TextWrappingModes.NoWrap; at.raycastTarget = false;

            if (cls.Length > 0)
            {
                RectTransform card = BigCard(s, FlipNamed(cls), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, 0f, 0f, EsCardW, EsCardH, 0f);
                Local(card, EsCardX, top + EsCardY + EsCardH * 0.5f, EsCardW, EsCardH);
            }
            Image coc = Img(s, "cocarde", "Cocarde"); coc.raycastTarget = false;
            Local(coc.rectTransform, EsMedalX, top + EsMedalY + EsMedalH * 0.5f, EsMedalW, EsMedalH);
            Image pic = Img(coc.rectTransform, AwardPicto(a.key), "Picto"); pic.raycastTarget = false;
            Local(pic.rectTransform, 0, -24f * EsMedalW / 130f, 34, 34);

            string legend = a.text, amount = a.amount.ToString(), sign = a.key == "moulin" ? "×" : "";
            int cut = legend.IndexOf(" : ", StringComparison.Ordinal);
            if (cut > 0) legend = legend.Substring(cut + 3);
            if (legend.StartsWith("×" + amount)) legend = legend.Substring(amount.Length + 1);
            else if (legend.StartsWith(amount)) legend = legend.Substring(amount.Length);
            legend = legend.Trim().TrimEnd('.');
            TextMeshProUGUI nt = Txt(s, sign + "0", 52, UiKit.Red, true, TextAlignmentOptions.Center);
            Local(nt.rectTransform, 0f, top + EsNumY, EsW - 30f, 62f);
            nt.enableAutoSizing = true; nt.fontSizeMin = 26; nt.fontSizeMax = 52; nt.textWrappingMode = TextWrappingModes.NoWrap; nt.raycastTarget = false;
            int goal = a.amount;
            _mapAnim.Add((now, st) =>
            {
                if (nt == null) return;
                float k = 1f - Mathf.Clamp01((now - start) / 0.9f);
                nt.text = sign + Mathf.RoundToInt(goal * (1f - k * k));
            });
            TextMeshProUGUI lt = Txt(s, legend, 20, UiKit.Ink, false, TextAlignmentOptions.Center);
            Local(lt.rectTransform, 0f, top + EsLegendY, EsW - 34f, 58f);
            lt.textWrappingMode = TextWrappingModes.Normal; lt.lineSpacing = 2f;
            lt.enableAutoSizing = true; lt.fontSizeMin = 13; lt.fontSizeMax = 20; lt.raycastTarget = false;
        }

        private void EndBest(F.AwardV best)
        {
            if (best == null) return;
            Image rib = Img(_phase, "ruban_titre", "Meilleur tour"); rib.raycastTarget = false;
            Place(rib.rectTransform, EsBestX, EsBestY, EsBestW, 68);
            if (rib.sprite == null) rib.color = UiKit.Cream;
            Image crown = Img(rib.rectTransform, "picto_couronne", "Couronne"); crown.raycastTarget = false;
            Local(crown.rectTransform, 84f - EsBestW * 0.5f, -2f, 40, 34);
            TextMeshProUGUI bt = Txt(rib.rectTransform, best.title, 23, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
            Local(bt.rectTransform, 124f + 150f - EsBestW * 0.5f, -1f, 300, 38);
            string txt = best.text.Length > 0 ? char.ToLowerInvariant(best.text[0]) + best.text.Substring(1) : "";
            TextMeshProUGUI bx = Txt(rib.rectTransform, txt.TrimEnd('.'), 22, UiKit.Ink, false, TextAlignmentOptions.MidlineRight);
            Local(bx.rectTransform, EsBestW * 0.5f - 96f - 205f, -1f, 410, 38);
            foreach (TextMeshProUGUI x in new[] { bt, bx }) { x.enableAutoSizing = true; x.fontSizeMin = 14; x.fontSizeMax = x.fontSize; x.textWrappingMode = TextWrappingModes.NoWrap; x.raycastTarget = false; }
        }
    }
}
