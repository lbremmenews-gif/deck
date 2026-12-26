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
    /// Le familier du Serpent (couleuvre, hydre, basilic) : debout sur la carte du Serpent, au-dessus du cartouche du nom, contre le bord
    /// côté anges, haut comme 40 % de la carte ; toute sa case reste dans la carte, morsure comprise (rien sur le nom, la carte voisine ni
    /// l'œil du milieu : retour du PC du 10 décembre). Une petite barre de PV et « Morsure N » sous la carte, sa bulle au survol. Chaque bête est animée image par image : Resources/Familiers/planche_&lt;id&gt;.png,
    /// 8 × 8 cases de 256 × 256 (pieds en 128 × 226), dessinées par Docs/maquette-vfx/familiersanim.js et exportées par familiers.js.
    /// Cases : 0–7 repos (boucle calme, 8 i/s), 8–15 fioriture (de temps en temps, au début d'une boucle), 16–27 apparition,
    /// 28–37 morsure (les crocs claquent à l'image 5), 38–43 coup reçu, 44–51 nourri, 52–63 mort (la dernière case est vide) ; 12 i/s.
    /// Effets : il apparaît (l'ancien s'efface s'il est remplacé), mord (les coups « crocs » sur les anges tombent quand les crocs claquent),
    /// est nourri (chiffre vert), encaisse et tombe (à l'instant où le coup de l'ange arrive), est ravalé (il glisse dans la gueule).
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float FamFps = 12f, FamIdleFps = 8f;
        private const int FamGrid = 8, FamBiteSnap = 5;
        /// <summary>Du début de la morsure au claquement des crocs.</summary>
        private const float FamBiteLead = FamBiteSnap / FamFps;
        /// <summary>Les gestes : première case de la planche, nombre d'images.</summary>
        private static readonly Dictionary<string, Vector2Int> FamClips = new Dictionary<string, Vector2Int>
        {
            { "fioriture", new Vector2Int(8, 8) }, { "arrive", new Vector2Int(16, 12) }, { "mord", new Vector2Int(28, 10) },
            { "touche", new Vector2Int(38, 6) }, { "nourri", new Vector2Int(44, 8) }, { "mort", new Vector2Int(52, 12) },
        };
        private static readonly Dictionary<string, Texture2D> FamSheets = new Dictionary<string, Texture2D>();

        private sealed class FamW
        {
            public int heroId;
            public float lift; // le familier se tient au-dessus du nom de la carte (pieds à 16 % du bas) ; ses étiquettes restent sous la carte
            public string id;
            public RectTransform root, body, labels;
            public RawImage img;
            public CanvasGroup group;
            public Texture2D sheet;
            public float size;
            public F.FamiliarV last; public int hits, shownHp = -1; // ses PV descendent à l'impact, comme ceux des héros : coups en route, PV montrés
            public Vector2 home; public float homeW, homeH; // sa place sur la carte du héros (gardée si la carte du héros s'en va)
            public float showAt;                       // caché jusqu'à son apparition
            public string clip; public float clipAt;   // le geste en cours (null : au repos)
            public float idleAt, nextFlourish;         // départ de la boucle de repos, prochaine fioriture
            public float biteFree = -10f, hurtAt = -10f, leaveAt = -10f, goingAt = -10f;
            public float cutAt = float.MaxValue;       // un autre sort à sa place à cette heure : il s'efface, quoi qu'il soit en train de faire
            public float fallAt = -1f;                 // son héros est tombé (carte couchée) depuis : il s'efface avec elle
            public int frame = -1;
            public bool leaving, going, dying, swallowed, mute; // mute : son héros n'est plus là, ses mots non plus
        }

        private readonly Dictionary<int, FamW> _familiars = new Dictionary<int, FamW>();

        /// <summary>Le bas (y de scène) des étiquettes « PV / Morsure » du familier posé sur ce héros ; -1 s'il n'en a pas.
        /// Le compteur d'enchaînement du héros passe dessous (revue PC 26 : « 23 dégâts » s'écrivait sur « Morsure 3 · Brûlure 1 »).</summary>
        private float FamLabelsBottom(int heroId)
        {
            float bottom = -1f;
            foreach (FamW fw in _familiars.Values)
                if (fw != null && fw.heroId == heroId && fw.labels != null)
                    bottom = Mathf.Max(bottom, fw.home.y + fw.size * 0.5f + 40f + fw.lift + 18f + 10f);
            return bottom;
        }

        /// <summary>Le familier de ce héros se lit encore (« PV », « Morsure ») : il est là, ou il attend le coup qui le tue ou le ravale.</summary>
        private bool FamLabelsShown(int heroId) => _familiars.TryGetValue(heroId, out FamW fw) && fw != null && fw.root != null && fw.labels != null && !fw.mute && (!fw.leaving || Now < fw.leaveAt);

        /// <summary>Apparitions prévues par le lot en cours (héros → heure) : le nouveau familier est posé, caché, jusqu'à cette heure.</summary>
        private readonly Dictionary<int, float> _famArrive = new Dictionary<int, float>();

        /// <summary>Pour le test : nombre de familiers à l'écran, le dernier effet joué, les morsures, l'image et la planche du premier.</summary>
        public int DebugFamiliars => _familiars.Count(kv => kv.Value.root != null && !kv.Value.leaving);
        public string DebugFamiliarFx = "";
        public int DebugFamiliarBites;
        public int DebugFamiliarFrame => FirstFamiliar()?.frame ?? -1;
        public string DebugFamiliarId => FirstFamiliar()?.id ?? "";
        /// <summary>Pour le test : le geste en cours du premier familier (« repos » sinon) et le nombre de coups d'ange qu'il a pris pour de vrai.</summary>
        public string DebugFamiliarClip => FirstFamiliar()?.clip ?? "repos";
        public int DebugFamiliarHurts;
        /// <summary>Pour le test : les morsures de familier écrites par les règles dans le journal de ce siège (animées ou non).</summary>
        public int DebugFamiliarBiteLines { get { int n = 0; foreach (EventLine l in _log) if (l.vfx == "familier_mord") n++; return n; } }
        public string DebugFamiliarSheet => FirstFamiliar()?.sheet != null ? FirstFamiliar().sheet.name : "";
        /// <summary>Pour le test : les familiers qu'on voit, partants compris (celui d'un combat fini n'a rien à faire dans le suivant).</summary>
        public int DebugFamiliarsSeen
        {
            get
            {
                int n = 0;
                foreach (Transform t in _pets) if (t.gameObject.activeSelf && t.GetComponent<CanvasGroup>().alpha > 0.05f) n++;
                return n;
            }
        }
        private FamW FirstFamiliar() => _familiars.Values.FirstOrDefault(w => w.root != null && !w.leaving);

        /// <summary>Pour le test et les captures : chaque familier à l'écran joue ce geste tout de suite (arrive, mord, touche, nourri, mort, fioriture).</summary>
        public void DebugPlayFamiliar(string clip)
        {
            foreach (FamW fw in _familiars.Values)
                if (fw.root != null && !fw.leaving) { fw.showAt = Mathf.Min(fw.showAt, Now); PlayFam(fw, clip); }
        }

        /// <summary>Pour le test : la case du premier familier et la carte de son héros (x, y en haut à gauche, y vers le bas), et le haut du cartouche du nom.</summary>
        public Rect DebugFamiliarBox { get { FamW fw = FirstFamiliar(); return fw == null ? new Rect() : new Rect(fw.home.x - fw.size * 0.5f, fw.home.y - fw.size * 0.5f, fw.size, fw.size); } }
        public Rect DebugFamiliarCard { get { FamW fw = FirstFamiliar(); return fw == null || !_unitsById.TryGetValue(fw.heroId, out UnitW uw) ? new Rect() : new Rect(uw.center.x - uw.w * 0.5f, uw.center.y - uw.h * 0.5f, uw.w, uw.h); } }
        public float DebugFamiliarFeet { get { FamW fw = FirstFamiliar(); return fw == null ? 0f : fw.home.y + fw.size * (226f / 256f - 0.5f); } }

        /// <summary>La case du familier (son dessin de 256 × 256) : 40 % de la hauteur de la carte de son héros, plus petite chez un allié.</summary>
        private static float FamiliarSize(UnitW uw) => uw.h * 0.4f / 0.86f * (uw.mine ? 1f : 0.8f);
        /// <summary>Le familier se tient au-dessus du cartouche du nom (14 % de la hauteur de la carte) : ses pieds à 16 % du bas.</summary>
        private static float FamiliarLift(UnitW uw) => uw.h * 0.16f;

        private static Texture2D FamSheet(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!FamSheets.TryGetValue(id, out Texture2D t) || t == null) { t = Resources.Load<Texture2D>("Familiers/planche_" + id); FamSheets[id] = t; }
            return t;
        }

        /// <summary>Après FlowHeroes : pose, met à jour ou retire le familier de chaque héros.</summary>
        private void UpdateFamiliars(F.FlowView f)
        {
            var seen = new HashSet<int>();
            DebugOpenHands = 0;
            if (f != null && f.combat != null)
                foreach (F.HeroV h in f.combat.heroes)
                {
                    if (_unitsById.TryGetValue(h.id, out UnitW su) && su.root != null) { ShownMark(su, h); JailMark(su, h, f); CellMark(su, h); OpenMark(su, h, su.mine); }
                    if (!h.hasFamiliar || h.familiar == null || string.IsNullOrEmpty(h.familiar.id) || !_unitsById.TryGetValue(h.id, out UnitW uw) || uw.root == null) continue;
                    seen.Add(h.id);
                    // vu d'un autre siège, son héros n'a plus la même taille : le familier est refait à la sienne
                    if (_familiars.TryGetValue(h.id, out FamW old) && old.root != null && Mathf.Abs(old.size - FamiliarSize(uw)) > 1f) { DestroyNow(old.root.gameObject); _familiars.Remove(h.id); }
                    if (!_familiars.TryGetValue(h.id, out FamW fw) || fw.root == null || fw.id != h.familiar.id || fw.leaving || fw.going)
                    {
                        // un nouveau familier : il sort à l'heure de son effet ; sans effet (écran repris en plein combat), il est là, au repos
                        bool arrives = _famArrive.TryGetValue(h.id, out float show);
                        if (!arrives) show = Now;
                        _famArrive.Remove(h.id);
                        if (fw != null && fw.root != null)
                        {
                            // remplacé : il s'efface quand le nouveau sort, que le coup qui l'a tué soit encore en file ou que sa mort se joue encore (les deux
                            // restaient l'un sur l'autre)
                            fw.cutAt = Mathf.Min(fw.cutAt, show);
                            if (!fw.dying && !fw.swallowed) { fw.leaveAt = fw.leaving ? Mathf.Min(fw.leaveAt, show) : show; fw.leaving = true; }
                        }
                        fw = MakeFamiliar(h, uw, show, arrives);
                        _familiars[h.id] = fw;
                    }
                    else _famArrive.Remove(h.id); // le même revient (une deuxième Couleuvre) : son effet rejoue l'apparition sur lui
                    FamiliarLabels(fw, h.familiar);
                }
            foreach (int k in _familiars.Keys.ToList())
            {
                FamW fw = _familiars[k];
                if (seen.Contains(k)) continue;
                if (fw.root == null) { _familiars.Remove(k); continue; }
                if (fw.leaving) continue; // il finit de mourir, de s'effacer ou d'être ravalé
                fw.leaving = true;
                // parti avec un effet prévu (mort, ravalé) : l'effet le fera partir ; sinon (fin de combat) il s'efface, sauf si l'effet arrive entre-temps
                fw.leaveAt = fw.going ? Mathf.Max(Now, fw.goingAt) + 2f : Now + 2.5f;
                // son héros n'est plus là (combat fini, révélation) : ses mots partent tout de suite, ils s'écrivaient sur « UNE OMBRE » (24 décembre)
                if (!fw.going) fw.mute = true;
            }
            foreach (int k in _famArrive.Keys.ToList()) if (_famArrive[k] < Now - 5f) _famArrive.Remove(k);
        }

        private FamW MakeFamiliar(F.HeroV h, UnitW uw, float show, bool arrives)
        {
            var fw = new FamW { heroId = h.id, id = h.familiar.id, sheet = FamSheet(h.familiar.id), showAt = show };
            fw.size = FamiliarSize(uw);
            fw.lift = FamiliarLift(uw); // sur la carte, au-dessus du nom : ses étiquettes restent sous la carte
            fw.root = UiKit.Rect("Familier " + h.familiar.name, _pets);
            fw.root.anchorMin = fw.root.anchorMax = new Vector2(0f, 1f);
            fw.root.pivot = new Vector2(0.5f, 0.5f);
            fw.root.sizeDelta = new Vector2(fw.size, fw.size + 60f);
            fw.group = fw.root.gameObject.AddComponent<CanvasGroup>();
            fw.group.alpha = show > Now ? 0f : 1f;
            fw.body = UiKit.Rect("Corps", fw.root);
            Local(fw.body, 0, 0, fw.size, fw.size);
            fw.img = fw.body.gameObject.AddComponent<RawImage>();
            fw.img.texture = fw.sheet;
            fw.img.raycastTarget = true;
            if (fw.sheet == null) fw.img.color = new Color(0.3f, 0.45f, 0.35f, 1f);
            else fw.img.uvRect = new Rect(0f, 1f - 1f / FamGrid, 1f / FamGrid, 1f / FamGrid);
            // il sort de terre (de son œuf, de son trou) à l'heure de son effet ; la boucle de repos prend la suite
            if (arrives) { fw.clip = "arrive"; fw.clipAt = show; }
            fw.idleAt = arrives ? show + FamClips["arrive"].y / FamFps : Now - Random.Range(0f, 1f);
            fw.nextFlourish = fw.idleAt + Random.Range(2.5f, 5f);
            string nm = h.familiar.name, tx = h.familiar.text;
            TipOnText(fw.body, nm, tx, "serpent");
            var fx = new Fx { rt = fw.root, t0 = Now, life = 1e6f };
            fx.tick = (ff, t) => TickFamiliar(fw);
            _fxList.Add(fx);
            return fw;
        }

        private void FamiliarLabels(FamW fw, F.FamiliarV q)
        {
            fw.last = q;
            if (fw.hits == 0 || fw.shownHp < 0) fw.shownHp = q.hp;
            int shown = Mathf.Clamp(fw.shownHp, 0, Mathf.Max(1, q.maxHp));
            DestroyChildren(fw.root, "Étiquettes");
            RectTransform lab = UiKit.Rect("Étiquettes", fw.root);
            fw.labels = lab;
            Local(lab, 0, 0, fw.size, fw.size + 60f);
            // sous la ligne des barres de PV des héros (elles passent juste sous les pieds du familier), pas dessus
            float barW = Mathf.Max(70f, fw.size * 0.62f), y = fw.size * 0.5f + 40f + fw.lift;
            Image bg = Img(lab, "__aucun", "Fond"); bg.sprite = null; bg.color = UiKit.Ink; Local(bg.rectTransform, 0, y, barW + 4f, 12f);
            Image back = Img(lab, "__aucun", "Vide"); back.sprite = null; back.color = UiKit.Cream; Local(back.rectTransform, 0, y, barW, 8f);
            float r = Mathf.Clamp01(shown / (float)Mathf.Max(1, q.maxHp));
            Image fill = Img(lab, "__aucun", "Plein"); fill.sprite = null; fill.color = UiKit.Red; Local(fill.rectTransform, -barW * (1f - r) * 0.5f, y, barW * r, 8f);
            TextMeshProUGUI hp = Txt(lab, shown + "/" + q.maxHp, 14, UiKit.Ink, true, TextAlignmentOptions.Center);
            InkHalo.Add(hp, 1.6f, UiKit.Cream);
            hp.alignment = TextAlignmentOptions.Left;
            Local(hp.rectTransform, barW * 0.5f + 8f + 30f, y, 60f, 16f);
            string bite = "Morsure " + q.bite + (q.burn > 0 ? " · Brûlure " + q.burn : "") + (q.all ? " · tous" : "");
            TextMeshProUGUI b = Txt(lab, bite, 15, UiKit.Ink, true, TextAlignmentOptions.Center);
            InkHalo.Add(b, 1.6f, UiKit.Cream);
            Local(b.rectTransform, 0, y + 18f, fw.size + 70f, 20f);
            TipOnWord(b.rectTransform, "morsure_familier");
            foreach (Graphic g in lab.GetComponentsInChildren<Graphic>()) if (g != b) g.raycastTarget = false;
        }

        private void PlayFam(FamW fw, string clip)
        {
            if (!FamClips.ContainsKey(clip)) return;
            fw.clip = clip;
            fw.clipAt = Now;
        }

        /// <summary>La case de la planche à montrer maintenant : le geste en cours, sinon la boucle de repos (et parfois la fioriture).</summary>
        private static int FamFrame(FamW fw, float now)
        {
            if (fw.clip != null && FamClips.TryGetValue(fw.clip, out Vector2Int c))
            {
                float t = now - fw.clipAt;
                if (t >= 0f)
                {
                    int n = Mathf.FloorToInt(t * FamFps);
                    if (n < c.y) return c.x + n;
                    if (fw.clip == "mort" && fw.dying) return c.x + c.y - 1; // vide : il n'est plus là
                    // geste fini : la boucle de repos repart de sa première image (chaque geste finit sur la pose de repos)
                    fw.idleAt = fw.clipAt + c.y / FamFps;
                    fw.clip = null;
                    fw.nextFlourish = fw.idleAt + Random.Range(3f, 6.5f);
                }
                else if (fw.clip == "arrive") return c.x;
            }
            else if (now >= fw.nextFlourish && !fw.leaving)
            {
                // la fioriture part au début d'une boucle : les deux commencent et finissent sur la même pose
                float loop = 8f / FamIdleFps;
                fw.clip = "fioriture";
                fw.clipAt = fw.idleAt + Mathf.Ceil((now - fw.idleAt) / loop) * loop;
                fw.nextFlourish = float.MaxValue;
            }
            int i = Mathf.FloorToInt(Mathf.Max(0f, now - fw.idleAt) * FamIdleFps);
            return i % 8;
        }

        private void TickFamiliar(FamW fw)
        {
            if (fw.root == null) return;
            if (!_unitsById.TryGetValue(fw.heroId, out UnitW uw) || uw.root == null)
            {
                if (!fw.leaving) { fw.leaving = true; fw.leaveAt = Now; }
            }
            float now = Now;
            // sur la carte de son héros : les pieds (128 × 226 de la case de 256) juste au-dessus du cartouche du nom, la case entière contre
            // le bord côté anges, 4 px en dedans. Le dessin ne sort jamais de sa case (4 px de marge), même quand il mord.
            if (uw != null && uw.root != null)
            {
                Vector2 c = new Vector2(uw.root.anchoredPosition.x, -uw.root.anchoredPosition.y);
                fw.home = new Vector2(c.x + uw.w * 0.5f - fw.size * 0.5f - 4f, c.y + uw.h * 0.5f - fw.lift - fw.size * (226f / 256f - 0.5f));
                fw.homeW = uw.w; fw.homeH = uw.h;
            }
            // son héros tombe : la carte se couche, il ne reste pas debout dans le vide ; il revient si le héros est relevé
            if (uw != null && uw.fallen) { if (fw.fallAt < 0f) fw.fallAt = now; }
            else fw.fallAt = -1f;
            float x = fw.home.x, y = fw.home.y, ww = fw.homeW, hh = fw.homeH;
            float s = 1f, alpha = now < fw.showAt ? 0f : 1f, dx = 0f, dy = 0f;
            if (fw.fallAt >= 0f) alpha *= 1f - Mathf.Clamp01((now - fw.fallAt) / 0.3f);
            int frame = FamFrame(fw, now); // la morsure : c'est le dessin qui se jette vers les anges, la case ne bouge pas
            // coup reçu : le dessin recule ; une teinte rouge passe
            Color tint = Color.white;
            float tu = now - fw.hurtAt;
            if (tu >= 0f && tu < 0.3f) tint = Color.Lerp(new Color(1f, 0.6f, 0.55f), Color.white, tu / 0.3f);
            if (fw.sheet == null) tint = new Color(0.3f, 0.45f, 0.35f, 1f);
            if (fw.leaving)
            {
                float tl = now - fw.leaveAt;
                if (fw.dying)
                {
                    // la planche joue sa mort (âme qui monte, tas de pierres…) ; sa dernière case est vide
                    if (tl >= FamClips["mort"].y / FamFps + 0.05f) { DestroyNow(fw.root.gameObject); fw.root = null; return; }
                }
                else if (fw.swallowed)
                {
                    if (tl >= 0f)
                    {
                        float u = Mathf.Clamp01(tl / 0.55f), e = u * u;
                        dx = Mathf.Lerp(0f, -ww * 0.4f, e); dy = Mathf.Lerp(0f, -hh * 0.35f, e); s = 1f - e * 0.8f;
                        alpha *= 1f - Mathf.Clamp01((u - 0.6f) / 0.4f);
                        if (u >= 1f) { DestroyNow(fw.root.gameObject); fw.root = null; return; }
                    }
                }
                else if (tl >= 0f)
                {
                    // remplacé, ou parti sans effet (fin de combat) : il s'efface
                    float u = Mathf.Clamp01(tl / 0.35f);
                    alpha *= 1f - u; s = 1f - 0.15f * u;
                    if (u >= 1f) { DestroyNow(fw.root.gameObject); fw.root = null; return; }
                }
            }
            if (now >= fw.cutAt)
            {
                float u = Mathf.Clamp01((now - fw.cutAt) / 0.35f);
                alpha *= 1f - u;
                if (u >= 1f) { DestroyNow(fw.root.gameObject); fw.root = null; return; }
            }
            fw.root.anchoredPosition = new Vector2(x + dx, -(y + dy));
            fw.body.localScale = new Vector3(s, s, 1f);
            if (fw.sheet != null && frame != fw.frame)
            {
                int col = frame % FamGrid, row = frame / FamGrid;
                fw.img.uvRect = new Rect(col / (float)FamGrid, 1f - (row + 1) / (float)FamGrid, 1f / FamGrid, 1f / FamGrid);
            }
            fw.frame = frame;
            fw.img.color = tint;
            // ses étiquettes (PV, Morsure) partent dès qu'il meurt, s'efface ou est ravalé
            if (fw.labels != null) fw.labels.gameObject.SetActive(!fw.mute && (!fw.leaving || now < fw.leaveAt));
            fw.group.alpha = alpha;
            fw.group.blocksRaycasts = alpha > 0.5f;
        }

        private static bool IsFamiliarFx(EventLine l) => !string.IsNullOrEmpty(l.vfx) && l.vfx.StartsWith("familier_");

        /// <summary>
        /// Le familier qu'on voit sur ce héros. Celui qui attend encore son heure pour sortir n'en est pas : l'effet de celui d'avant (son apparition, le coup
        /// qui le tue) n'est pas pour lui, il le faisait sortir trop tôt, sur l'autre (26 décembre).
        /// </summary>
        private FamW CurrentFamiliar(int heroId) => _familiars.TryGetValue(heroId, out FamW fw) && fw.root != null && Now >= fw.showAt - 0.02f ? fw : null;

        /// <summary>
        /// Un effet de familier qui commence à « at » ; rend l'heure où il porte (la morsure : quand les crocs claquent).
        /// Le familier concerné est celui qui est là, sauf si un nouveau doit sortir plus tôt dans ce lot : on le cherche alors à l'heure dite.
        /// </summary>
        private float FamiliarFx(EventLine l, float at)
        {
            string v = l.vfx;
            int owner = v == "familier_mord" ? l.sourceId : l.targetId;
            int amount = l.amount;
            FamW cur = !_famArrive.ContainsKey(owner) && _familiars.TryGetValue(owner, out FamW f0) && f0.root != null && !f0.leaving ? f0 : null;
            switch (v)
            {
                case "familier_mord":
                {
                    float start = at;
                    if (cur != null) { start = Mathf.Max(at, cur.biteFree); cur.biteFree = start + 0.75f; } // mord deux fois : la seconde après la première
                    float snap = start + FamBiteLead;
                    At(start, () =>
                    {
                        DebugFamiliarFx = v; DebugFamiliarBites++;
                        FamW fw = cur != null && cur.root != null ? cur : CurrentFamiliar(owner);
                        if (fw == null || fw.leaving) return;
                        PlayFam(fw, "mord");
                    });
                    At(snap, () => Sfx.Play("morsure", 0.7f));
                    return snap;
                }
                case "familier_nourri":
                    At(at, () =>
                    {
                        DebugFamiliarFx = v;
                        FamW fw = cur != null && cur.root != null ? cur : CurrentFamiliar(owner);
                        if (fw == null || fw.leaving) return;
                        PlayFam(fw, "nourri");
                        if (amount > 0) FamNumber(FamPos(fw), "+" + amount, UiKit.Green);
                        Sfx.Play("bonus", 0.6f, 1.2f);
                    });
                    return at;
                case "familier_encaisse":
                    if (cur != null) cur.hits++;
                    At(at, () =>
                    {
                        DebugFamiliarFx = v;
                        if (cur != null)
                        {
                            cur.hits = Mathf.Max(0, cur.hits - 1);
                            cur.shownHp = Mathf.Max(0, cur.shownHp - amount);
                            if (cur.root != null && !cur.leaving && cur.last != null) FamiliarLabels(cur, cur.last);
                        }
                        FamW fw = cur != null ? cur : CurrentFamiliar(owner);
                        if (fw == null || fw.root == null) return; // déjà remplacé : le coup n'est pas pour le nouveau
                        if (!fw.dying && !fw.swallowed) { PlayFam(fw, "touche"); DebugFamiliarHurts++; }
                        fw.hurtAt = Now;
                        FamNumber(FamPos(fw), "-" + amount, UiKit.Red);
                        Sfx.Hit(amount, true);
                    });
                    return at;
                case "familier_tombe":
                case "familier_avale":
                    if (cur != null) { cur.going = true; cur.goingAt = at; }
                    At(at, () =>
                    {
                        DebugFamiliarFx = v;
                        FamW fw = cur != null ? cur : CurrentFamiliar(owner);
                        if (fw == null || fw.root == null || fw.dying || fw.swallowed) return;
                        fw.leaving = true; fw.leaveAt = Now; fw.showAt = Mathf.Min(fw.showAt, Now);
                        if (v == "familier_tombe") { fw.dying = true; PlayFam(fw, "mort"); Sfx.Play("heros_tombe", 0.5f, 1.4f); }
                        else { fw.swallowed = true; PlayFam(fw, "touche"); Sfx.Play("bonus", 0.6f, 0.8f); }
                    });
                    return at;
                default:
                    // familier_couleuvre / _hydre / _basilic : il sort de terre. Le nouveau est posé (caché) juste après ce lot, par UpdateFamiliars.
                    _famArrive[owner] = at;
                    At(at, () =>
                    {
                        DebugFamiliarFx = v;
                        FamW fw = CurrentFamiliar(owner);
                        if (fw == null || fw.leaving) return;
                        PlayFam(fw, "arrive");
                        fw.idleAt = Now + FamClips["arrive"].y / FamFps;
                        Sfx.Play("bonus", 0.7f, 1.1f);
                    });
                    return at;
            }
        }

        /// <summary>Le coup pris par le familier (et sa mort) attendait le coup de l'ange qui le porte : il part à son impact.</summary>
        private void FlushFamiliarHits(List<EventLine> wait, int heroId, float at)
        {
            for (int i = 0; i < wait.Count; i++)
            {
                EventLine w = wait[i];
                if (heroId >= 0 && w.targetId != heroId) continue;
                if (w.vfx == "mouton") SheepLeaps(w, at); else FamiliarFx(w, at + (w.vfx == "familier_tombe" ? 0.1f : 0f));
                wait.RemoveAt(i--);
            }
        }

        private static Vector2 FamPos(FamW fw) => new Vector2(fw.root.anchoredPosition.x, -fw.root.anchoredPosition.y);

        private void FamNumber(Vector2 at, string text, Color col)
        {
            RectTransform rt = UiKit.Rect("Chiffre du familier " + text, _fx);
            Place(rt, at.x, at.y - 30f, 160f, 60f);
            TextMeshProUGUI t = Txt(rt, text, 40, InkHalo.Bright(col), true, TextAlignmentOptions.Center);
            InkHalo.Add(t, 3f, UiKit.Ink);
            UiKit.Stretch(t.rectTransform);
            float y0 = at.y - 30f;
            var fx = new Fx { rt = rt, t0 = Now, life = 0.9f };
            fx.tick = (ff, s) => { if (rt == null) return; rt.anchoredPosition = new Vector2(at.x, -(y0 - s * 50f)); t.alpha = 1f - Mathf.Clamp01((s - 0.5f) / 0.4f); };
            _fxList.Add(fx);
        }
    }
}
