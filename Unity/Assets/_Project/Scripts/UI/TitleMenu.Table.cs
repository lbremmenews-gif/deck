using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La table à plusieurs, sur l'écran du choix des héros : en haut à gauche le code de la table et les joueurs,
    /// les vignettes prises par un autre sont grisées, la languette « prêt » dit qu'on est prêt.
    /// La partie part quand tout le monde est prêt ; les sièges vides sont tenus par des robots.
    /// </summary>
    public sealed partial class TitleMenu
    {
        public sealed class TableSeatInfo
        {
            public string label = "";
            public string cls = "";
            public bool ready;
            public bool me;
        }

        public event Action<string> TablePick;
        public event Action<bool> TableReady;
        public event Action TableLeave;
        /// <summary>Le joueur a écrit son nom (14 caractères au plus) : à envoyer à la table.</summary>
        public event Action<string> TableName;
        private TMP_InputField _nameField;
        public TMP_InputField DebugNameField => _nameField;

        private List<TableSeatInfo> _tableSeats;
        private string _tableCode = "", _tableStatus = "", _tableSig = "";

        public bool TableMode => _tableSeats != null;
        private bool MeReady => _tableSeats != null && _tableSeats.Any(s => s.me && s.ready);
        private TableSeatInfo TakenBy(string cls) => _tableSeats?.FirstOrDefault(s => !s.me && s.cls == cls);

        /// <summary>Affiche (ou met à jour) la table : appelé à chaque changement du salon.</summary>
        public void ShowTable(string code, List<TableSeatInfo> seats, string status)
        {
            var sb = new System.Text.StringBuilder(code).Append('|').Append(status).Append('|');
            foreach (TableSeatInfo s in seats) sb.Append(s.label).Append(s.cls).Append(s.ready).Append(s.me).Append(';');
            string sig = sb.ToString();
            bool first = _tableSeats == null || _current != Page.Hero;
            _tableSeats = seats;
            _tableCode = code ?? "";
            _tableStatus = status ?? "";
            TableSeatInfo me = seats.FirstOrDefault(s => s.me);
            if (me != null && !string.IsNullOrEmpty(me.cls)) { _cls = me.cls; _picked = true; }
            else if (first) { _picked = false; _cls = Classes.FirstOrDefault(c => TakenBy(c) == null && Profile.Open(c)) ?? _cls; }
            if (first) _shownCls = _cls;
            if (!first && sig == _tableSig) return;
            _tableSig = sig;
            SetVisible(true);
            Show(Page.Hero);
        }

        /// <summary>Quitte le mode table (retour au menu ordinaire).</summary>
        public void EndTable()
        {
            _tableSeats = null;
            _tableSig = "";
            _picked = false;
            if (_page != null) Show(Page.Title);
        }

        /// <summary>« Ton nom » : un champ sur la feuille de la table, rempli avec le nom gardé sur cette machine.</summary>
        private void NameField(TextMeshProUGUI like, float y)
        {
            bool hadFocus = _nameField != null && _nameField.isFocused;
            string draft = _nameField != null ? _nameField.text : PlayerPrefs.GetString("nom_joueur", "");
            TextMeshProUGUI lab = Txt(_page, "Ton nom", 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 2);
            PlaceTL(lab.rectTransform, 58, y + 4f, 110, 30);
            GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.name = "Ton nom";
            go.transform.SetParent(_page, false);
            var rt = (RectTransform)go.transform;
            PlaceTL(rt, 160, y, 260, 40);
            Image bg = go.GetComponent<Image>(); bg.sprite = null; bg.color = new Color(0.97f, 0.94f, 0.86f, 1f);
            UiKit.InkOutline(go, 2f);
            _nameField = go.GetComponent<TMP_InputField>();
            _nameField.characterLimit = 14;
            _nameField.lineType = TMP_InputField.LineType.SingleLine;
            _nameField.textComponent.font = like.font;
            _nameField.textComponent.fontSize = 22;
            _nameField.textComponent.color = UiKit.Ink;
            _nameField.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            if (_nameField.placeholder is TextMeshProUGUI ph) { ph.text = "écris ton nom"; ph.font = like.font; ph.fontSize = 20; ph.fontStyle = FontStyles.Italic; ph.color = UiKit.Muted; ph.alignment = TextAlignmentOptions.MidlineLeft; }
            _nameField.SetTextWithoutNotify(draft);
            _nameField.onEndEdit.AddListener(t => TableName?.Invoke(t));
            if (hadFocus) { _nameField.ActivateInputField(); _nameField.caretPosition = draft.Length; }
        }

        /// <summary>Pour le test : écrire un nom dans le champ, comme au clavier puis Entrée.</summary>
        public void DebugTypeName(string n) { if (_nameField != null) { _nameField.text = n; _nameField.onEndEdit.Invoke(n); } }

        private void DrawTableInfo()
        {
            Image paper = Img(_page, "panneau_chemin", "Table");
            PlaceTL(paper.rectTransform, 30, 24, 420, 92 + 44 * Mathf.Max(1, _tableSeats.Count) + 16 + 78);
            if (paper.sprite == null) paper.color = UiKit.Cream;
            TextMeshProUGUI k = Txt(_page, "TABLE", 18, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(k.rectTransform, 58, 40, 120, 30);
            TextMeshProUGUI code = Txt(_page, string.IsNullOrEmpty(_tableCode) ? "…" : _tableCode, 40, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 8);
            PlaceTL(code.rectTransform, 150, 30, 196, 56);
            code.enableAutoSizing = true; code.fontSizeMin = 22; code.fontSizeMax = 40;
            // Le code se copie d'un clic, pour le coller dans un message aux amis (retour des bêta-testeurs du 9 déc.).
            if (!string.IsNullOrEmpty(_tableCode))
            {
                Image copy = Img(_page, "bouton_creme", "Copier le code");
                PlaceTL(copy.rectTransform, 350, 38, 90, 40);
                if (copy.sprite == null) copy.color = UiKit.Cream;
                TextMeshProUGUI ct = Txt(copy.transform, "COPIER", 15, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
                Stretch(ct.rectTransform); ct.margin = new Vector4(4, 0, 4, 4);
                string toCopy = _tableCode;
                Clickable(copy, () => { GUIUtility.systemCopyBuffer = toCopy; Sfx.Play("clic"); if (ct != null) ct.text = "COPIÉ"; });
            }
            for (int i = 0; i < _tableSeats.Count; i++)
            {
                TableSeatInfo s = _tableSeats[i];
                float y = 112f + i * 44f;
                Image sign = Img(_page, string.IsNullOrEmpty(s.cls) ? "pastille_attente" : "signe_" + s.cls, "Écusson");
                Place(sign.rectTransform, 76, y, 36, 36);
                string who = s.label + (s.me ? " (toi)" : "");
                TextMeshProUGUI n = Txt(_page, who, 21, UiKit.Ink, s.me, TextAlignmentOptions.MidlineLeft);
                PlaceTL(n.rectTransform, 104, y - 15, 196, 30);
                TextMeshProUGUI st = Txt(_page, s.ready ? "prêt" : string.IsNullOrEmpty(s.cls) ? "choisit…" : "réfléchit", 18, s.ready ? UiKit.Green : UiKit.Muted, s.ready, TextAlignmentOptions.MidlineRight);
                PlaceTL(st.rectTransform, 296, y - 14, 118, 28);
                n.enableAutoSizing = true; n.fontSizeMin = 13; n.fontSizeMax = 21;
            }
            NameField(k, 112f + _tableSeats.Count * 44f + 6f);
            if (!string.IsNullOrEmpty(_tableStatus))
            {
                TextMeshProUGUI m = Txt(_page, _tableStatus, 19, UiKit.Red, false, TextAlignmentOptions.TopLeft);
                PlaceTL(m.rectTransform, 40, 112f + _tableSeats.Count * 44f + 102f, 520, 60);
                m.textWrappingMode = TextWrappingModes.Normal;
            }
        }
    }
}
