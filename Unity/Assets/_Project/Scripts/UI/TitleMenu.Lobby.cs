using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La feuille de la table à plusieurs, à gauche de la fiche du héros (24 décembre) : le code, les quatre sièges avec le portrait
    /// de chacun, son nom à écrire, la rangée Steam. Un siège libre montre le robot qui le tiendra.
    /// Images (siege_vide, siege_pret) et maquette : Docs/maquette-vfx/salon.js, qui lit les mesures Lb… ci-dessous.
    /// </summary>
    public sealed partial class TitleMenu
    {
        private const float LbX = 28f, LbY = 30f, LbW = 420f, LbPad = 28f;   // finit à x 448 : la fiche du héros commence à x 466
        private const float LbHead = 38f, LbCode = 84f, LbRule = 124f, LbSeat = 176f, LbStep = 82f, LbName = 494f;
        private const float LbLeft = LbX + LbPad, LbRight = LbX + LbW - LbPad;
        private const int LbSeats = 4;

        private void DrawTableInfo()
        {
            string steamRow = SteamRow != null ? SteamRow() : null;
            bool billet = _art != null && _art.Ui("billet_papier") != null;
            Image paper = Img(_page, billet ? "billet_papier" : "panneau_chemin", "Table");
            float h = LbName + 88f + (steamRow != null ? 60f : 0f);   // au plus y 672 : la languette Retour commence à y 746
            if (billet) paper.type = Image.Type.Sliced;
            PlaceTL(paper.rectTransform, LbX - 8f, LbY - 8f, LbW + 16f, h + 18f);
            if (paper.sprite == null) paper.color = UiKit.Cream;

            DrawTableCode();
            LobbyRule(LbY + LbRule);
            for (int i = 0; i < Mathf.Max(LbSeats, _tableSeats.Count); i++) DrawTableSeat(i < _tableSeats.Count ? _tableSeats[i] : null, LbY + LbSeat + i * LbStep);
            LobbyRule(LbY + LbName - 20f);

            TextMeshProUGUI lab = Txt(_page, "Ton nom", 19, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(lab.rectTransform, LbLeft, LbY + LbName + 8f, 104f, 36f);
            if (_nameField == null) BuildNameField(lab);
            PlaceTL((RectTransform)_nameField.transform, LbLeft + 104f, LbY + LbName + 4f, LbRight - LbLeft - 104f, 44f);

            if (steamRow != null) DrawSteamRow(steamRow, LbY + LbName + 68f);
            float below = LbY + h + 16f;
            if (!string.IsNullOrEmpty(_tableStatus)) below += DrawTableStatus(below) + 12f;
            // il manque du monde ? Le Discord du jeu, à droite de la languette Retour
            PlaceTL(DiscordButton(_page, DiscordPlate.Lobby), LbX + LbW - DcSmallW, below, DcSmallW, DcSmallH);
        }

        /// <summary>Le code, en grand ; il se copie d'un clic, pour le coller dans un message aux amis (retour des bêta-testeurs du 9 décembre).</summary>
        private void DrawTableCode()
        {
            TextMeshProUGUI k = Txt(_page, "CODE DE LA TABLE", 17, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 3);
            PlaceTL(k.rectTransform, LbLeft, LbY + LbHead - 15f, 300f, 30f);
            TextMeshProUGUI code = Txt(_page, string.IsNullOrEmpty(_tableCode) ? "…" : _tableCode, 46, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(code.rectTransform, LbLeft, LbY + LbCode - 31f, 226f, 62f);
            code.textWrappingMode = TextWrappingModes.NoWrap;
            code.enableAutoSizing = true; code.fontSizeMin = 24; code.fontSizeMax = 46;
            if (string.IsNullOrEmpty(_tableCode)) return;
            string toCopy = _tableCode;
            TextMeshProUGUI ct = null;
            ct = LobbyButton("bouton_creme", "COPIER", "Copier le code", LbRight - 118f, LbY + LbCode - 27f, 118f, 54f, () => { GUIUtility.systemCopyBuffer = toCopy; Sfx.Play("clic"); if (ct != null) ct.text = "COPIÉ"; });
        }

        /// <summary>Un siège : le portrait du héros choisi, le nom, où il en est. Vide : le robot qui le tiendra.</summary>
        private void DrawTableSeat(TableSeatInfo s, float cy)
        {
            const float textX = LbLeft + 76f;
            Color green = UiKit.Hex(0x3d6a45);
            bool chosen = s != null && !string.IsNullOrEmpty(s.cls);
            Image face = Img(_page, chosen ? "vignette_" + s.cls : "siege_vide", "Portrait");
            Place(face.rectTransform, LbLeft + 30f, cy, 60f, 73f);
            if (face.sprite == null) face.color = UiKit.Cream;
            if (s == null)
            {
                TextMeshProUGUI bot = Txt(_page, "Un robot", 21, UiKit.Muted, false, TextAlignmentOptions.MidlineLeft);
                PlaceTL(bot.rectTransform, textX, cy - 18f, 220f, 36f);
                return;
            }
            if (!chosen)
            {
                // quelqu'un est assis mais n'a pas choisi : une carte de papier à la place du robot
                face.sprite = null; face.color = UiKit.Hex(0xeadfc3); face.rectTransform.sizeDelta = new Vector2(54f, 66f);
                UiKit.InkOutline(face.gameObject, 3f);
                Image wait = Img(_page, "pastille_attente", "Attend");
                if (wait.sprite != null) Place(wait.rectTransform, LbLeft + 30f, cy, 36f, 36f); else wait.enabled = false;
            }
            float room = LbRight - textX - (s.ready ? 48f : 0f);
            TextMeshProUGUI n = Txt(_page, s.label + (s.me ? " (toi)" : ""), 23, UiKit.Ink, s.me, TextAlignmentOptions.MidlineLeft);
            PlaceTL(n.rectTransform, textX, cy - 31f, room, 34f);
            n.textWrappingMode = TextWrappingModes.NoWrap; n.enableAutoSizing = true; n.fontSizeMin = 14; n.fontSizeMax = 23;
            string hero = chosen && _cat != null && _cat.Classes.TryGetValue(s.cls, out Deck.Rules.Arcana.HeroClass hc) ? hc.Name : "";
            string state = s.away ? "lit la fin de la partie…" : s.ready ? (hero.Length > 0 ? hero + ", prêt" : "prêt") : hero.Length > 0 ? hero : "choisit son héros…";
            TextMeshProUGUI st = Txt(_page, state, 19, s.ready && !s.away ? green : UiKit.Muted, s.ready && !s.away, TextAlignmentOptions.MidlineLeft);
            PlaceTL(st.rectTransform, textX, cy, room, 30f);
            st.textWrappingMode = TextWrappingModes.NoWrap; st.enableAutoSizing = true; st.fontSizeMin = 14; st.fontSizeMax = 19;
            if (!s.ready || s.away) return;
            Image ok = Img(_page, "siege_pret", "Coche prêt");
            if (ok.sprite != null) Place(ok.rectTransform, LbRight - 20f, cy, 40f, 40f); else ok.enabled = false;
        }

        /// <summary>Steam : inviter un ami (fenêtre de Steam, ou la liste du jeu) ; l'hôte ouvre sa table au public ou la garde aux amis.</summary>
        private void DrawSteamRow(string row, float y)
        {
            bool host = row != "invite", open = row == "public";
            float w = host ? (LbRight - LbLeft - 12f) * 0.5f : LbRight - LbLeft;
            LobbyButton("bouton_creme", "INVITER", "Inviter (Steam)", LbLeft, y, w, 48f, () => { Sfx.Play("clic"); TableInvite?.Invoke(); });
            if (host) LobbyButton(open ? "bouton_jaune" : "bouton_creme", open ? "PUBLIQUE" : "ENTRE AMIS", "Table publique (Steam)", LbRight - w, y, w, 48f, () => { Sfx.Play("clic"); TablePublicToggle?.Invoke(); });
        }

        /// <summary>Un message de la table (une erreur) : sur son papier, sous la feuille ; écrit à même le fond, il se perdait.</summary>
        private float DrawTableStatus(float y)
        {
            Image strip = Img(_page, null, "Message"); strip.color = UiKit.Cream; UiKit.InkOutline(strip.gameObject, 3f);
            TextMeshProUGUI m = Txt(_page, _tableStatus, 18, UiKit.Red, true, TextAlignmentOptions.Center);
            m.textWrappingMode = TextWrappingModes.Normal; m.enableAutoSizing = true; m.fontSizeMin = 12; m.fontSizeMax = 18;
            float room = Mathf.Min(64f, 738f - y);   // la languette Retour commence à y 746
            PlaceTL(strip.rectTransform, LbX, y, LbW, room);
            PlaceTL(m.rectTransform, LbX + 14f, y + 4f, LbW - 28f, room - 8f);
            return room;
        }

        private void LobbyRule(float y)
        {
            Image rule = Img(_page, null, "Trait"); rule.raycastTarget = false; rule.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.6f);
            PlaceTL(rule.rectTransform, LbLeft, y, LbRight - LbLeft, 2f);
        }

        private TextMeshProUGUI LobbyButton(string sprite, string label, string name, float x, float y, float w, float h, System.Action click)
        {
            Image b = Img(_page, sprite, name);
            if (b.sprite == null) b.color = UiKit.Cream;
            PlaceTL(b.rectTransform, x, y, w, h);
            TextMeshProUGUI t = Txt(b.transform, label, 18, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
            Stretch(t.rectTransform); t.margin = new Vector4(6, 0, 6, 5);
            t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 18;
            Clickable(b, click);
            return t;
        }
    }
}
