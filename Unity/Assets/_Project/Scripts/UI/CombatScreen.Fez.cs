using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le Fez, à l'écran : la carte du porteur coiffée (combat, hôtel, Melchisédech au combat final), la petite pièce fez.png
    /// posée de travers sur l'écusson du porteur (lignes des autres, ma barre du haut, barres de vote), l'envol du fez quand
    /// la table a désigné, et le souffle : une ligne privée, pour son seul destinataire, sur une bande de papier en bas.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _fezSeat = -1;
        private bool _fezOnBoss;
        private Image _fezTop;
        private int _fezSeen = -2;
        private bool _wasFezEvent;
        private RectTransform _whisperRt;
        private readonly List<System.Func<float, bool>> _fezAnim = new List<System.Func<float, bool>>();

        private void TickFez(float now)
        {
            for (int i = _fezAnim.Count - 1; i >= 0; i--) if (!_fezAnim[i](now)) _fezAnim.RemoveAt(i);
            // la consigne du révélé et ce qui s'annonce en haut (le Lecteur, un œil qui s'ouvre, une bande de papier, la bulle de Salem) ne se
            // montrent jamais ensemble (CombatScreen.Flow.cs)
            if (_bossCapRt != null)
            {
                bool show = !(Narrator.Showing && !Narrator.Bottom) && _eyeStripRt == null && !_paperStrips.Exists(b => b != null) && !(_guideBubble != null && _guideTop);
                if (_bossCapRt.gameObject.activeSelf != show) _bossCapRt.gameObject.SetActive(show);
            }
            TickEntryNotes();
        }

        // ------------------------------------------------------------------ Le bicorne de Napoléon (le Chef à vie)
        // Demande de Loïc du 19 décembre : « je veux que celui qui achète le fait d'être chef auprès de Napoléon ait ce genre de chapeau-là de
        // Napoléon sur sa tête, comme tu l'as fait pour le Fez ». Règle : FlowView.bicorne (le siège du Chef à vie), SeatV.bicorne.
        // Planches Resources/CardFlips/flip_<classe>_bicorne (lues à la demande). Sur la carte, le bicorne passe avant le Fez et le membre robot ;
        // la pièce Resources/Ui/bicorne.png se pose sur l'écusson du Chef à vie (lignes des autres, ma barre du haut, barres de vote).

        private int _bicorneSeat = -1;
        private Image _bicorneTop;
        /// <summary>Pour le test : cartes de héros dessinées avec le bicorne, et pièces « bicorne » posées sur un écusson, depuis le début.</summary>
        public int DebugBicorneCards, DebugBicorneBadges;

        private bool WearsBicorne(UnitView u, string kind) => kind == "h" && _bicorneSeat >= 0 && u != null && u.playerId == _bicorneSeat;

        private Texture2D BicorneVariant(Texture2D flip)
        {
            if (flip == null) return null;
            string key = flip.name + "_bicorne";
            if (_art != null && _art.flips != null) foreach (Texture2D t in _art.flips) if (t != null && t.name == key) return t;
            return GreyboxArt.Extra("CardFlips/" + key);
        }

        private bool SeatHasBicorne(string classId)
        {
            F.FlowView f = Flow;
            if (f == null || f.bicorne < 0 || string.IsNullOrEmpty(classId)) return false;
            return f.seats.Any(s => s.bicorne && s.classId == classId);
        }

        /// <summary>La pièce bicorne.png, un peu de travers, sur le haut d'un écusson de taille « size » (centre cx, cy ; repères du parent).</summary>
        private Image BicorneBadge(RectTransform parent, float cx, float cy, float size, bool local)
        {
            Image bc = Img(parent, "bicorne", "Bicorne");
            float s = size * 1.25f;
            if (local) Local(bc.rectTransform, cx, cy - size * 0.30f, s, s);
            else Place(bc.rectTransform, cx, cy - size * 0.30f, s, s);
            bc.rectTransform.localEulerAngles = new Vector3(0, 0, 6f);
            DebugBicorneBadges++;
            return bc;
        }

        /// <summary>Le chapeau d'un écusson : le bicorne du Chef à vie passe avant le Fez (un seul chapeau par tête).</summary>
        private void HatBadge(RectTransform parent, string classId, float cx, float cy, float size, bool local)
        {
            if (SeatHasBicorne(classId)) BicorneBadge(parent, cx, cy, size, local);
            else if (SeatHasFez(classId)) FezBadge(parent, cx, cy, size, local);
        }

        private bool WearsFez(UnitView u, string kind)
        {
            if (_fezSeat < 0 || u == null) return false;
            if (kind == "h") return !_fezOnBoss && u.playerId == _fezSeat && u.playerId != _bicorneSeat;   // le bicorne passe avant
            if (kind == "m") return _fezOnBoss;
            return false;
        }

        private Texture2D FezVariant(Texture2D flip)
        {
            if (flip == null || _art == null || _art.flips == null) return null;
            string key = flip.name + "_fez";
            foreach (Texture2D t in _art.flips) if (t != null && t.name == key) return t;
            return GreyboxArt.Extra("CardFlips/" + key); // le Poisson et le Chien au fez : planches de Resources/CardFlips
        }

        // ------------------------------------------------------------------ L'Enlèvement : le membre robot
        // Demande de Loïc du 8 décembre : un héros enlevé par l'ovni revient avec un membre robot, visible sur sa carte jusqu'à la fin.
        // Planches Art/Cards/flip_<classe>_robot<0..3> (0 bras gauche, 1 bras droit, 2 jambe gauche, 3 jambe droite ; le Serpent n'a que
        // le bout de la queue : robot0 ; le Hibou n'a pas de planche 1 ; le Poisson, sa queue : robot0 ; le Chien, ses quatre pattes : 0 à 3,
        // planches de Resources/RobotFlips faites le 9 décembre à la demande de Loïc). Sans planche pour ce membre : celle du membre 0.

        private readonly Dictionary<int, int> _robotLimbs = new Dictionary<int, int>();
        /// <summary>Pour le test : cartes de héros dessinées avec leur membre robot depuis le début de la partie.</summary>
        public int DebugRobotCards;

        // Les planches robot (Resources/RobotFlips, 12 planches, ~140 Mo) ne sont plus dans la bibliothèque toujours chargée :
        // lues à la demande quand un héros a vraiment un membre robot, relâchées quand plus personne n'en a (fin de partie).
        private static readonly Dictionary<string, Texture2D> _robotCache = LocArt.Cache<string, Texture2D>();

        private Texture2D RobotSheet(string name)
        {
            if (_robotCache.TryGetValue(name, out Texture2D t)) return t;
            t = LocArt.Load("RobotFlips/" + name);
            _robotCache[name] = t;
            return t;
        }

        private Texture2D RobotVariant(Texture2D flip, int limb)
        {
            if (flip == null) return null;
            return RobotSheet(flip.name + "_robot" + limb) ?? RobotSheet(flip.name + "_robot0");
        }

        private void ReleaseRobotSheets()
        {
            if (_robotCache.Count == 0) return;
            foreach (Texture2D t in _robotCache.Values) LocArt.Free(t);
            _robotCache.Clear();
        }

        /// <summary>Pour le test : les planches « _robot » chargées et la mémoire qu'elles prennent (octets).</summary>
        public long DebugRobotFlipBytes(out int count)
        {
            count = 0; long bytes = 0;
            foreach (Texture2D t in _robotCache.Values)
                if (t != null) { count++; long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); if (b <= 0) b = (long)UnityEngine.Experimental.Rendering.GraphicsFormatUtility.ComputeMipmapSize(t.width, t.height, t.graphicsFormat); bytes += b; }
            return bytes;
        }
        private bool SeatHasFez(string classId)
        {
            F.FlowView f = Flow;
            if (f == null || f.fez < 0 || string.IsNullOrEmpty(classId)) return false;
            return f.seats.Any(s => s.fez && s.classId == classId);
        }

        /// <summary>La pièce fez.png, de travers, sur le haut d'un écusson de taille « size » (centre cx, cy ; repères du parent).</summary>
        private Image FezBadge(RectTransform parent, float cx, float cy, float size, bool local)
        {
            Image fz = Img(parent, "fez", "Fez");
            float s = size * 0.95f;
            if (local) Local(fz.rectTransform, cx + size * 0.22f, cy - size * 0.42f, s, s);
            else Place(fz.rectTransform, cx + size * 0.22f, cy - size * 0.42f, s, s);
            fz.rectTransform.localEulerAngles = new Vector3(0, 0, -14f);
            return fz;
        }

        private void UpdateFezTop(PlayerView v)
        {
            if (_banner == null || _signImg == null) return;
            bool life = v != null && v.hasFlow && v.flow != null && v.flow.bicorne >= 0 && v.flow.bicorne == v.playerId;
            bool on = !life && v != null && v.hasFlow && v.flow != null && v.flow.fez >= 0 && v.flow.fez == v.playerId;
            if (_bicorneTop == null)
            {
                _bicorneTop = BicorneBadge(_banner, 44, 32, 52, false);
                _bicorneTop.name = "Mon bicorne";
                Place(_bicorneTop.rectTransform, 47, 13, 44, 44);   // plus petit et plus haut que sur les autres écussons : on reconnaît encore son héros
                DebugBicorneBadges--;   // celle-ci est posée d'avance, cachée
            }
            if (life && !_bicorneTop.gameObject.activeSelf) DebugBicorneBadges++;
            _bicorneTop.gameObject.SetActive(life);
            if (_fezTop == null)
            {
                _fezTop = FezBadge(_banner, 44, 32, 52, false);
                _fezTop.name = "Mon fez";
            }
            _fezTop.gameObject.SetActive(on);
        }

        /// <summary>Où se trouve l'écusson d'un joueur dans la barre (le mien en haut, les autres en lignes à gauche).</summary>
        private Vector2 SeatSignPos(F.FlowView f, int me, int seat)
        {
            if (seat == me) return new Vector2(44, 32);
            int i = 0;
            foreach (F.SeatV s in f.seats)
            {
                if (s.player == me) continue;
                if (s.player == seat) return new Vector2(36, 100f + i * 50f);
                i++;
            }
            return new Vector2(960, 540);
        }

        /// <summary>Appelé à chaque vue : souffle privé, envol du fez au résultat du vote.</summary>
        private void DrawFez(PlayerView v, F.FlowView f, IReadOnlyList<EventLine> newLines, bool animate)
        {
            UpdateFezTop(v);
            if (newLines != null)
                foreach (EventLine l in newLines)
                    if (l.kind == "souffle" && !string.IsNullOrEmpty(l.text)) ShowWhisper(l.text);
            if (f == null) return;
            bool fezEvent = v.phase == "Event" && f.evt != null && f.evt.id == "fez";
            if (_fezSeen == -2) _fezSeen = f.fez;
            if (f.fez >= 0 && _fezSeen < 0 && (_wasFezEvent || fezEvent)) FezFlight(f, v.playerId);
            _fezSeen = f.fez;
            _wasFezEvent = fezEvent;
        }

        /// <summary>Pour le test (lot L) : envols du fez commencés, et le héros sur la carte duquel le dernier s'est posé (vide : pas encore, ou il a volé vers l'écusson).</summary>
        public int DebugFezFlights;
        public string DebugFezLanded = "";

        /// <summary>Le milieu du fez sur la carte de chaque héros, en part de sa largeur et de sa hauteur (planches flip_&lt;classe&gt;_fez).</summary>
        private static readonly Dictionary<string, Vector2> FezHeads = new Dictionary<string, Vector2>
        {
            ["rat"] = new Vector2(0.46f, 0.215f), ["crapaud"] = new Vector2(0.50f, 0.23f), ["hibou"] = new Vector2(0.50f, 0.19f),
            ["serpent"] = new Vector2(0.77f, 0.23f), ["poisson"] = new Vector2(0.57f, 0.39f), ["chien"] = new Vector2(0.50f, 0.19f),
        };

        /// <summary>
        /// Le fez a choisi sa tête. Le compte rendu du vote s'ouvre dans la même vue : le temps de le voir, et le chapeau tombe d'en haut sur la carte du
        /// porteur, et la carte le garde. Avant, une grande carte (evt_fez_vide) se posait une seconde sur le compte rendu : elle cachait deux héros et
        /// la moitié de la phrase (partie entière en allemand du 26 décembre). Sans compte rendu, il vole jusqu'à l'écusson du porteur.
        /// </summary>
        private void FezFlight(F.FlowView f, int me)
        {
            if (_topStage == null) return;
            F.SeatV who = f.seats.FirstOrDefault(s => s.player == f.fez);
            if (who == null) return;
            RectTransform layer = UiKit.Rect("Envol du fez", _topStage);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = new Vector2(StageW, StageH);
            layer.anchoredPosition = Vector2.zero;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0f;
            DebugFezFlights++;
            DebugFezLanded = "";
            Image hat = Img(layer, "fez", "Fez qui s'envole");
            Vector2 sign = SeatSignPos(f, me, f.fez) + new Vector2(10f, -18f);
            float born = Now, start = born + 0.55f;
            RectTransform card = null;
            bool looked = false, onCard = false, landed = false;
            _fezAnim.Add(now =>
            {
                if (layer == null) return false;
                if (!looked)
                {
                    looked = true;
                    if (NoticeOpen && _noticeLayer != null) foreach (Transform c in _noticeLayer) if (c.name == "Compte rendu : " + who.name) card = (RectTransform)c;
                    onCard = card != null;
                    if (!onCard) start = born + 0.2f;
                }
                if (onCard && card == null) { Destroy(layer.gameObject); return false; }   // la page est déjà refermée
                float k = (now - start) / 0.6f;
                if (k < 0f) return true;
                float e = Mathf.Clamp01(k);
                if (onCard)
                {
                    Vector2 head = FezHeads.TryGetValue(who.classId, out Vector2 h) ? h : new Vector2(0.5f, 0.2f);
                    float worn = card.rect.width * 0.225f / 0.795f;   // le chapeau remplit 79,5 % de son image, un peu plus bas que son milieu
                    Vector3 l = _stage.InverseTransformPoint(card.TransformPoint(new Vector3((head.x - 0.5f) * card.rect.width, (0.5f - head.y) * card.rect.height, 0f)));
                    var to = new Vector2(l.x + StageW * 0.5f, StageH * 0.5f - l.y - worn * 0.0875f);
                    float drop = e * e;
                    float size = Mathf.Lerp(150f, worn, drop);
                    Place(hat.rectTransform, to.x + Mathf.Sin(e * Mathf.PI * 2f) * 34f * (1f - e), Mathf.Lerp(-120f, to.y, drop), size, size);
                    hat.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(e * Mathf.PI * 3f) * 16f * (1f - e * 0.6f));
                    cg.alpha = 1f;
                    if (k >= 1f && !landed) { landed = true; Sfx.Play("carte_prise", 0.8f); FezWorn(card, who.classId, hat); DebugFezLanded = who.classId; }
                    float pop = Mathf.Clamp01((k - 1f) / 0.5f);
                    card.localScale = Vector3.one * (1f + Mathf.Sin(pop * Mathf.PI) * 0.07f);
                    if (k < 1.5f) return true;
                    card.localScale = Vector3.one;
                    Destroy(layer.gameObject);
                    return false;
                }
                float ease = 1f - Mathf.Pow(1f - e, 3f);
                Vector2 from = new Vector2(590, 300), p = Vector2.Lerp(from, sign, ease);
                p.y -= Mathf.Sin(e * Mathf.PI) * 140f;
                float s = Mathf.Lerp(190f, 50f, ease);
                if (k > 1f && k < 1.5f) s *= 1f + Mathf.Sin((k - 1f) / 0.5f * Mathf.PI) * 0.18f; // petit rebond
                Place(hat.rectTransform, p.x, p.y, s, s);
                hat.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Lerp(0f, -14f, ease) + Mathf.Sin(e * Mathf.PI * 2f) * 12f);
                cg.alpha = k > 2.2f ? Mathf.Clamp01(1f - (k - 2.2f) / 0.4f) : 1f;
                if (k >= 1f && !landed) { landed = true; Sfx.Play("carte_prise", 0.8f); }
                if (k > 2.7f) { Destroy(layer.gameObject); return false; }
                return true;
            });
        }

        /// <summary>Le fez est posé : la carte du compte rendu passe à la planche du héros coiffé ; sans elle, le chapeau reste collé à la carte.</summary>
        private void FezWorn(RectTransform card, string classId, Image hat)
        {
            SheetPlayer sheet = card.GetComponentInChildren<SheetPlayer>();
            Texture2D worn = FezVariant(FlipNamed(classId));
            if (sheet != null && worn != null) { sheet.GetComponent<RawImage>().texture = worn; hat.enabled = false; }
            else hat.transform.SetParent(card, true);
        }

        /// <summary>Le souffle : une ligne pour moi seul, en italique, sur une bande de papier, 6 secondes : en bas au milieu, ou en haut pendant un combat.</summary>
        private void ShowWhisper(string text)
        {
            // Hors combat (événement, coffre, insigne, carte…) : tout en bas, sur la même bande que le Lecteur, une réplique à la fois.
            if (Narrator.Bottom) BottomStrip(text, 6f, "murmure", ref _whisperRt);
            else PaperStrip(text, 126f, true, 6f, "murmure", ref _whisperRt); // En combat, à la place du Lecteur, en haut : plus bas, la bande couvrait la carte levée de la main (revue 46).
        }

        private RectTransform _newsRt;
        /// <summary>Pour l'essai : le dernier mot de la table, et sa bande sur la scène (vide quand elle est partie ou qu'elle attend).</summary>
        public string DebugNews = "";
        public Rect DebugNewsRect => _newsRt != null && _newsRt.TryGetComponent(out CanvasGroup cg) && cg.alpha > 0.5f ? StageRectOf(_newsRt) : new Rect();

        /// <summary>
        /// Un mot de la table en ligne (« Marie ne répond plus : un robot joue à sa place. », « Action refusée. ») : une bande de papier, à la place du
        /// Lecteur, puis il s'en va. Avant (revue PC du 26 décembre), il s'écrivait en petit sous les fiches des alliés, à moitié caché, et rien ne l'effaçait.
        /// </summary>
        private void TableNews(string text)
        {
            if (string.IsNullOrEmpty(text) || _topStage == null) return;
            DebugNews = text;
            float seconds = text.Length < 24 ? 2.6f : 5.5f;
            if (Narrator.Bottom) BottomStrip(text, seconds, null, ref _newsRt, true);
            else PaperStrip(text, 126f, true, seconds, null, ref _newsRt, true);
        }

        /// <summary>Les bandes de papier du haut de l'écran, dans l'ordre : la première se lit, les autres attendent leur tour, cachées.</summary>
        private readonly List<RectTransform> _paperStrips = new List<RectTransform>();

        /// <summary>Celles du bas de l'écran, hors combat : pareil, et la phrase du Lecteur attend avec elles (Narrator.LowBusy).</summary>
        private readonly List<RectTransform> _lowStrips = new List<RectTransform>();

        /// <summary>
        /// Une réplique sur une seule bande tout en bas de l'écran (1500 × 56), comme le Lecteur hors combat. Une seule à la fois : deux bandes se posaient
        /// l'une sur l'autre (« +15 pièces. Elles sont tièdes. » sur la phrase du Lecteur, partie du 26 décembre). La suivante attend, cachée, et celle qui
        /// se lit ne reste alors que le temps de la lire. first : elle répond à un clic, elle passe devant.
        /// </summary>
        private void BottomStrip(string text, float seconds, string sound, ref RectTransform slot, bool first = false)
        {
            if (_topStage == null) return;
            if (slot != null) Destroy(slot.gameObject);
            RectTransform strip = UiKit.Rect("Souffle", _topStage);
            strip.anchorMin = strip.anchorMax = new Vector2(0f, 1f);
            strip.pivot = new Vector2(0.5f, 0.5f);
            slot = strip;
            Narrator.Paper(strip);
            TextMeshProUGUI t = Txt(strip, text, 22, UiKit.Ink, false, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Italic;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 22;
            float wide = 0f;
            void Shape()
            {
                float w = Narrator.AtFair ? 690f : 1500f;   // on sort de la fête foraine pendant qu'elle se lit : elle reprend sa largeur
                if (w == wide) return;
                wide = w;
                strip.sizeDelta = new Vector2(w, 56f);
                strip.anchoredPosition = new Vector2(Narrator.AtFair ? 775f : 960f, -1048f);
                Local(t.rectTransform, 0, 0, w - 40f, 50f);
                t.fontSizeMax = 22f;
                Typo.PutVerses(t, text, (w - 40f) * 0.98f, 19f, 2);
            }
            Shape();
            var cg = strip.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false; cg.alpha = 0f;
            float start = Now, last = Now, read = Mathf.Min(seconds, 1.4f + text.Length / 16f);
            bool heard = false;
            if (first) _lowStrips.Insert(0, strip); else _lowStrips.Add(strip);
            Narrator.LowBusy = true;
            _fezAnim.Add(now =>
            {
                _lowStrips.RemoveAll(s => s == null);
                if (strip == null) return false;
                // un film ou une page passe devant, la bulle de Salem est posée là, ou une autre bande se lit : celle-ci attend
                if (_popupOpen || _colOpen || Narrator.Behind || Narrator.YieldLow || (_lowStrips.Count > 0 && _lowStrips[0] != strip)) { cg.alpha = 0f; start += Mathf.Max(0f, now - last); last = now; return true; }
                last = now;
                float k = now - start;
                if (!Narrator.Bottom)
                {
                    // un combat commence : ici, elle couvrirait la main. Pas encore lue, elle se relit en haut
                    Destroy(strip.gameObject); _lowStrips.Remove(strip);
                    if (k < read * 0.7f) { RectTransform again = null; PaperStrip(text, 126f, true, seconds, heard ? null : sound, ref again); }
                    return false;
                }
                if (!heard) { heard = true; if (sound != null) Sfx.Play(sound, 0.7f); }
                Shape();
                Narrator.LowBusy = true;
                if (k > read - 0.5f && k < seconds - 0.5f && (Narrator.Waits || _lowStrips.Count > 1)) { start = now - (seconds - 0.5f); k = seconds - 0.5f; }   // on attend derrière elle
                cg.alpha = k < 0.3f ? k / 0.3f : k > seconds - 0.5f ? Mathf.Clamp01(1f - (k - seconds + 0.5f) / 0.5f) : 1f;
                if (k > seconds) { Destroy(strip.gameObject); return false; }
                return true;
            });
        }

        private RectTransform _fezNoteRt;

        /// <summary>Au combat final, la note d'entrée du Fez (comme celles des sceaux) : une bande de papier sous la barre du haut.</summary>
        private readonly Queue<string> _entryNotes = new Queue<string>();
        private bool NoticeOpen
        {
            get
            {
                // une page qu'on vient de refermer garde ses enfants, éteints, jusqu'à la fin de l'image (UiKit.Clear)
                if (_noticeLayer != null)
                    for (int i = 0; i < _noticeLayer.childCount; i++) if (_noticeLayer.GetChild(i).gameObject.activeSelf) return true;
                return false;
            }
        }

        /// <summary>Notes d'entrée du combat final (Fez, sceaux) : une à la fois, et seulement quand aucun compte rendu n'est ouvert.</summary>
        private void ShowFezNote(string text) { if (!string.IsNullOrEmpty(text)) _entryNotes.Enqueue(text); }

        /// <summary>Pour le test : notes d'entrée jetées parce qu'on n'était pas (ou plus) au combat final.</summary>
        public int DebugEntryNotesDropped;

        private void TickEntryNotes()
        {
            // Ces notes n'appartiennent qu'au combat final. Vu sur les captures du 8 décembre : après un combat final, celles qui restaient
            // en file ressortaient sur la grande carte et dans les combats de la partie suivante, par-dessus la ligne des joueurs.
            bool final = _v != null && _v.phase == "Combat" && !_v.over && _v.hasFlow && _v.flow != null && _v.flow.combat != null && _v.flow.combat.final;
            if (!final)
            {
                DebugEntryNotesDropped += _entryNotes.Count;
                _entryNotes.Clear();
                if (_fezNoteRt != null) { Destroy(_fezNoteRt.gameObject); _fezNoteRt = null; DebugEntryNotesDropped++; }
                return;
            }
            if (_entryNotes.Count == 0 || _fezNoteRt != null || NoticeOpen) return;
            if (Narrator.Showing && !Narrator.Bottom) return; // le Lecteur parle en haut de l'écran : la note attend, les deux bandes ne se touchent pas
            PaperStrip(_entryNotes.Dequeue(), 200f, false, 7f, null, ref _fezNoteRt);
        }

        private RectTransform _trapRt;
        private const float TrapY = 172f;
        /// <summary>L'écran où l'avis « Atout piégé » est apparu, et l'écran montré maintenant (DrawPhase) : l'avis ne passe pas sur l'écran suivant.</summary>
        private string _trapPhaseKey, _phaseKeyNow = "";

        /// <summary>
        /// Appelé à chaque vue (DrawPhase). Quand on change d'écran, l'avis « Atout piégé » s'en va : il restait 7 s et se posait sur le titre
        /// de l'écran suivant (« UNE AMÉLIORATION OFFERTE », « LE MANCHOT », captures du 12 décembre).
        /// </summary>
        private void TrapFollowsScreen(PlayerView v)
        {
            string key = v == null ? "" : v.phase + "|" + v.over + "|" + (v.hasFlow && v.flow != null ? v.flow.phase.ToString() : "");
            if (_trapRt != null && !string.IsNullOrEmpty(_trapPhaseKey) && key != _trapPhaseKey) { Destroy(_trapRt.gameObject); _trapRt = null; }
            if (_flockRt != null && key != _phaseKeyNow) { Destroy(_flockRt.gameObject); _flockRt = null; }   // l'avis des moutons aussi
            _phaseKeyNow = key;
        }
        /// <summary>Tests : le dernier avis « Atout piégé » montré à l'écran (vide : aucun).</summary>
        public string DebugTrapNotice = "";

        /// <summary>
        /// Un Atout piégé par le possédé saute : la carte ne fait pas son effet et chaque héros perd des PV. Sans cet avis, rien ne le disait
        /// à l'écran et la carte semblait ne pas marcher (retour de Loïc du 11 décembre : « Les Vases communicants n'a pas fonctionné »).
        /// Toute la table le voit : une bande de papier sous la barre du haut, avec la phrase des règles.
        /// </summary>
        /// <summary>Tests : montre l'avis « Atout piégé » tout de suite et rend la place de sa bande (sur la scène 1920 x 1080, y vers le bas).</summary>
        public Rect DebugShowTrap(string text) { TrapNotice(text, Now); return _trapRt == null ? new Rect() : new Rect(960f - _trapRt.sizeDelta.x * 0.5f, TrapY - _trapRt.sizeDelta.y * 0.5f, _trapRt.sizeDelta.x, _trapRt.sizeDelta.y); }

        private void TrapNotice(string text, float at)
        {
            if (string.IsNullOrEmpty(text)) return;
            At(at, () =>
            {
                DebugTrapNotice = text;
                _trapPhaseKey = _phaseKeyNow;
                if (Application.isPlaying) { Juice.Shake(6f, 0.25f); Juice.Flash(UiKit.Red, 0.12f, 0.12f); }
                PaperStrip(text, TrapY, false, 7f, null, ref _trapRt); // plus haut que les notes (200) : la bande ne touche pas les bulles des anges (haut vers 241)
            });
        }

        private void PaperStrip(string text, float y, bool italic, float seconds, string sound, ref RectTransform slot, bool first = false)
        {
            if (_topStage == null) return;
            if (slot != null) Destroy(slot.gameObject);
            RectTransform strip = UiKit.Rect("Souffle", _topStage);
            strip.anchorMin = strip.anchorMax = new Vector2(0f, 1f);
            strip.pivot = new Vector2(0.5f, 0.5f);
            float sw = italic ? 980f : 1100f;   // de x 410 à 1510 : les fiches des alliés s'arrêtent à 400
            strip.anchoredPosition = new Vector2(960, -y);
            slot = strip;
            Image paper = Img(strip, "panneau_chemin", "Papier");
            UiKit.Stretch(paper.rectTransform);
            if (paper.sprite == null) paper.color = UiKit.Cream;
            TextMeshProUGUI t = Txt(strip, text, italic ? 24 : 21, UiKit.Ink, false, TextAlignmentOptions.Center);
            if (italic) t.fontStyle = FontStyles.Italic;
            t.textWrappingMode = TextWrappingModes.Normal;
            // Marges de 70 px (les bords déchirés du papier mangent 30 px) : le texte revient à la ligne et la bandelette grandit en hauteur.
            float tw = sw - 140f, th = t.Measure(text, tw, 0f).y;
            float sh = Mathf.Max(italic ? 86f : 100f, th + 40f);
            strip.sizeDelta = new Vector2(sw, sh);
            if (!italic) strip.anchoredPosition = new Vector2(960, -(y + sh * 0.5f - 50f));
            Local(t.rectTransform, 0, 0, tw, th + 4f);
            var cg = strip.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            if (sound != null) Sfx.Play(sound, 0.7f);
            float start = Now, last = Now;
            if (first) _paperStrips.Insert(0, strip); else _paperStrips.Add(strip); // elle répond à un clic (« Action refusée. ») : elle passe devant
            _fezAnim.Add(now =>
            {
                if (strip == null) return false;
                // une page ouverte (menu, réglages, pioche, carte, Collection) : la bande passait par-dessus son titre ; elle s'efface et attend.
                // Pareil quand le bandeau d'un œil est là, ou une autre bande arrivée avant elle : une seule à la fois en haut de l'écran.
                _paperStrips.RemoveAll(s => s == null);
                if (_popupOpen || _colOpen || _eyeStripRt != null || _paperStrips[0] != strip) { cg.alpha = 0f; start += Mathf.Max(0f, now - last); last = now; return true; }
                last = now;
                // en combat, la phrase du Lecteur (« Quelqu'un vient de toucher à quelque chose. ») et les tampons ont la même place : ils attendent aussi
                Narrator.Yield = true; Juice.TakeBand();
                float k = now - start;
                cg.alpha = k < 0.3f ? k / 0.3f : k > seconds - 0.5f ? Mathf.Clamp01(1f - (k - seconds + 0.5f) / 0.5f) : 1f;
                if (k > seconds) { Destroy(strip.gameObject); return false; }
                return true;
            });
        }
    }
}
