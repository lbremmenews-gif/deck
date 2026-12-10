using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les jouets (demande de Loïc du 9 décembre : « je veux des éléments cliquables purement décoratifs : si on clique sur la sonnette
    /// entre le chat et la taupe du Carole Hotel, elle fait cling et s'anime ; trouve plein d'autres endroits où faire ça »).
    /// Un jouet ne change rien à la partie : un clic, un bruit, un mouvement, et il revient à sa place.
    /// Les pièces sont découpées par Docs/maquette-vfx/lieuxkit.js (Resources/Ui/jouet_*), les bruits par Audio/outils/bruitages.py.
    /// Sans son image, un jouet n'existe pas : l'écran reste complet sans lui.
    /// L'heure du clic est gardée par nom : un écran redessiné en plein mouvement le reprend où il en était.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>
        /// Squash : s'écrase et rebondit (sonnette). Swing : se balance à son clou (clé, tableau). Shake : frémit (plante).
        /// Hop : saute sur place (chat). Flicker : la lumière saute (enseigne). Glow : un halo s'allume par à-coups (applique).
        /// Blink : une paupière se ferme et se rouvre. Peek : apparaît un instant, puis s'efface.
        /// Flame : une flamme qui danse sans arrêt ; un clic la souffle, elle se rallume seule (avec une image : sa lueur, qui suit).
        /// Dark : un voile qui tombe tant que la flamme est éteinte.
        /// Pendulum : un balancier qui bat sans arrêt, plus fort après un clic. Strike : un marteau qui se lève et frappe.
        /// </summary>
        private enum ToyMove { Squash, Swing, Shake, Hop, Flicker, Glow, Blink, Peek, Flame, Dark, Pendulum, Strike, Flip }

        private readonly Dictionary<string, float> _toyAt = new Dictionary<string, float>();

        /// <summary>Le temps écoulé depuis le dernier clic sur ce jouet (très grand s'il n'a jamais été cliqué).</summary>
        private float ToyAge(string id, float now) => _toyAt.TryGetValue(id, out float at) ? now - at : 999f;

        /// <summary>Rend une image cliquable comme un jouet : le clic note l'heure et joue le bruit (sans le « clic » des vrais boutons).</summary>
        /// <summary>Pour le test : jouets cliqués, et le dernier.</summary>
        public int DebugToyClicks; public string DebugToyLast = "";
        private void ToyHit(Image zone, string id, string sound, float volume = 0.7f, string alsoWakes = null, float delay = 0f)
        {
            zone.raycastTarget = true;
            _toySound[id] = (sound, volume); // pour le jouet qui part tout seul (CombatScreen.Ambience.cs)
            var b = zone.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                _toyAt[id] = Now; DebugToyClicks++; DebugToyLast = id;
                if (alsoWakes != null) _toyAt[alsoWakes] = Now + 0.5f;
                Sfx.Varied(sound, volume, 0.05f, delay);
            });
        }

        /// <summary>Une zone invisible à cliquer, posée sur un morceau du décor (centre et taille, repère de la scène).</summary>
        private Image ToyZone(Transform parent, string id, float cx, float cy, float w, float h, string sound, float volume = 0.7f, string alsoWakes = null)
        {
            RectTransform rt = UiKit.Rect("Jouet " + id, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = new Color(1f, 1f, 1f, 0f);
            Place(rt, cx, cy, w, h);
            ToyHit(im, id, sound, volume, alsoWakes);
            return im;
        }

        /// <summary>La même zone, posée sur un objet qui bouge (une carte, la boule) : elle le suit. y : décalage vers le bas depuis le centre de l'objet.</summary>
        private void ToyZoneIn(RectTransform parent, string id, float w, float h, string sound, float volume = 0.7f, float y = 0f)
        {
            RectTransform rt = UiKit.Rect("Jouet " + id, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = new Color(1f, 1f, 1f, 0f);
            Local(rt, 0, y, w, h);
            ToyHit(im, id, sound, volume);
        }

        /// <summary>
        /// Pose une pièce découpée à sa place d'écran (coin haut gauche x, y ; taille w, h) et fixe son point d'attache
        /// (px, py : de 0 à 1 depuis le coin haut gauche de la pièce) : c'est autour de lui qu'elle tourne et s'écrase.
        /// Renvoie null si l'image manque.
        /// </summary>
        private Image ToyPiece(Transform parent, string sprite, float x, float y, float w, float h, float px = 0.5f, float py = 0.5f)
        {
            Image im = Img(parent, sprite, "Jouet " + sprite);
            if (im.sprite == null)
            {
                im.gameObject.SetActive(false);
                Destroy(im.gameObject);
                return null;
            }
            im.color = Color.white;
            RectTransform rt = im.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(px, 1f - py);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + px * w, -(y + py * h));
            return im;
        }

        /// <summary>Un rectangle de couleur unie (une paupière : la couleur du noir qui entoure l'œil).</summary>
        private Image ToyLid(Transform parent, float cx, float cy, float w, float h, Color c)
        {
            RectTransform rt = UiKit.Rect("Paupière", parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = c; im.raycastTarget = false;
            Place(rt, cx, cy, w, h);
            return im;
        }

        /// <summary>La flamme soufflée : 1 allumée, 0 éteinte. Elle s'éteint en un dixième de seconde, reste noire une seconde, puis reprend.</summary>
        private static float FlameLit(float t)
        {
            if (t < 0f || t >= 1.65f) return 1f;
            if (t < 0.12f) return 1f - t / 0.12f;
            if (t < 1.35f) return 0f;
            return (t - 1.35f) / 0.3f;
        }

        /// <summary>Fait vivre un jouet. amp : la force du mouvement (ou, pour Blink, le temps que l'œil reste fermé). speed : la vitesse du balancement.
        /// popup : le jouet est dans une fenêtre (menu Échap), qui vit plus longtemps que l'écran dessous : il s'anime jusqu'à ce qu'elle se ferme.</summary>
        private void ToyAnim(RectTransform rt, Graphic g, string id, ToyMove move, float amp = 1f, float speed = 1f, bool popup = false)
        {
            if (rt == null) return;
            if (!popup && IdleMove(move) && !_idleToys.Contains(id)) _idleToys.Add(id); // il pourra bouger seul de temps en temps
            Vector2 home = rt.anchoredPosition;
            float baseAlpha = g != null ? g.color.a : 1f;
            System.Action<float> pose = now =>
            {
                if (rt == null) return;
                float t = ToyAge(id, now);
                bool on = t >= 0f && t < 6f;
                switch (move)
                {
                    case ToyMove.Squash:
                    {
                        float s = on && t < 1.4f ? Mathf.Exp(-6f * t) * Mathf.Cos(34f * t) : 0f;
                        float r = on && t < 1.4f ? 3f * amp * Mathf.Exp(-5f * t) * Mathf.Sin(52f * t) : 0f;
                        rt.localScale = new Vector3(1f + 0.10f * amp * s, 1f - 0.22f * amp * s, 1f);
                        rt.localEulerAngles = new Vector3(0f, 0f, r);
                        break;
                    }
                    case ToyMove.Flip:
                    {
                        // le sablier se retourne : un demi-tour en 0,7 s. Son dessin est le même à l'endroit et à l'envers, il repose donc sans sauter.
                        float k = on && t < 0.7f ? t / 0.7f : 0f;
                        k = k * k * (3f - 2f * k);
                        rt.localEulerAngles = new Vector3(0f, 0f, -180f * k);
                        break;
                    }
                    case ToyMove.Swing:
                    {
                        float r = on ? 22f * amp * Mathf.Exp(-1.5f * t) * Mathf.Sin(11.9f * speed * t) : 0f;
                        rt.localEulerAngles = new Vector3(0f, 0f, r);
                        break;
                    }
                    case ToyMove.Shake:
                    {
                        float r = on && t < 1.5f ? 6f * amp * Mathf.Exp(-4f * t) * Mathf.Sin(46f * t) : 0f;
                        rt.localEulerAngles = new Vector3(0f, 0f, r);
                        break;
                    }
                    case ToyMove.Hop:
                    {
                        const float air = 0.34f;
                        float up = on && t < air ? 30f * amp * Mathf.Sin(Mathf.PI * t / air) : 0f;
                        float s = on && t >= air && t < 1.2f ? Mathf.Exp(-9f * (t - air)) * Mathf.Cos(30f * (t - air)) : 0f;
                        rt.anchoredPosition = new Vector2(home.x, home.y + up);
                        rt.localScale = new Vector3(1f + 0.06f * s, 1f - 0.12f * s, 1f);
                        break;
                    }
                    case ToyMove.Flicker:
                    case ToyMove.Glow:
                    {
                        if (g == null) break;
                        bool lit = Mathf.Sin(t * 83f) + Mathf.Sin(t * 47f + 1f) > 0.2f;
                        float a;
                        if (move == ToyMove.Flicker) a = on && t < 0.8f ? (lit ? baseAlpha : baseAlpha * 0.28f) : baseAlpha;
                        else a = on && t < 0.9f ? (lit ? 0.9f : 0.1f) * (1f - t / 0.9f) * amp : 0f;
                        Color c = g.color; c.a = a; g.color = c;
                        break;
                    }
                    case ToyMove.Blink:
                    {
                        const float shut = 0.07f, open = 0.16f;
                        float k = !on ? 0f : t < shut ? t / shut : t < shut + amp ? 1f : Mathf.Max(0f, 1f - (t - shut - amp) / open);
                        rt.localScale = new Vector3(1f, k, 1f);
                        break;
                    }
                    case ToyMove.Flame:
                    {
                        float k = FlameLit(t);
                        if (g != null)
                        {
                            Color c = g.color; c.a = baseAlpha * k * (0.88f + 0.12f * Mathf.Sin(now * 9f)); g.color = c;
                        }
                        else
                        {
                            rt.localScale = new Vector3(k * (1f + 0.05f * Mathf.Sin(now * 13f)), k * (1f + 0.08f * Mathf.Sin(now * 9f) + 0.05f * Mathf.Sin(now * 23f)), 1f);
                            rt.localEulerAngles = new Vector3(0f, 0f, 4f * Mathf.Sin(now * 5.3f));
                        }
                        break;
                    }
                    case ToyMove.Pendulum:
                    {
                        float push = on ? 14f * Mathf.Exp(-1.2f * t) : 0f;
                        rt.localEulerAngles = new Vector3(0f, 0f, (8f + push) * amp * Mathf.Sin(now * 3.3f));
                        break;
                    }
                    case ToyMove.Strike:
                    {
                        // le marteau se lève (0,09 s), frappe (0,06 s), puis rebondit un peu : le bruit part à 0,14 s (ToyHit, delay)
                        float r = 0f;
                        if (on && t < 0.09f) r = 20f * (t / 0.09f);
                        else if (on && t < 0.15f) r = 20f * (1f - (t - 0.09f) / 0.06f);
                        else if (on && t < 1f) r = 6f * Mathf.Exp(-9f * (t - 0.15f)) * Mathf.Abs(Mathf.Sin(38f * (t - 0.15f)));
                        rt.localEulerAngles = new Vector3(0f, 0f, r * amp);
                        break;
                    }
                    case ToyMove.Dark:
                    {
                        if (g == null) break;
                        Color c = g.color; c.a = baseAlpha * (1f - FlameLit(t)); g.color = c;
                        break;
                    }
                    case ToyMove.Peek:
                    {
                        if (g == null) break;
                        float a = !on ? 0f : t < 0.2f ? t / 0.2f : t < 1.1f ? 1f : Mathf.Max(0f, 1f - (t - 1.1f) / 0.5f);
                        Color c = g.color; c.a = a * amp; g.color = c;
                        break;
                    }
                }
            };
            pose(Now);
            if (popup) _fezAnim.Add(now => { if (rt == null) return false; pose(now); return true; });
            else _mapAnim.Add((now, st) => pose(now));
        }

        /// <summary>
        /// Le menu Échap est un carton « Ne pas déranger » pendu à une poignée (Resources/Ui/menu_carton, 760 x 960, Docs/maquette-vfx/lieux.js menuCarton).
        /// Le titre descend sous le trou ; un clic sur le trou, et le carton se balance. Sans l'image, le panneau crème reste tel quel.
        /// </summary>
        private void MenuHanger(RectTransform panel, float w, float h)
        {
            Sprite card = _art != null ? _art.Ui("menu_carton") : null;
            Image p = panel.GetComponent<Image>();
            if (card == null || p == null) return;
            p.sprite = card; p.color = Color.white;
            foreach (Outline o in panel.GetComponents<Outline>()) o.enabled = false;
            TMPro.TextMeshProUGUI title = panel.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (title != null)
            {
                title.text = "NE PAS DÉRANGER";
                LoadCardFonts();
                if (_cardTitleFont != null) { Gothic(title, "Ne pas déranger"); title.fontSize = 40f; title.fontSizeMax = 40f; }
                Local(title.rectTransform, 0, -h * 0.5f + 154f, w - 120f, 44f);
            }
            TMPro.TextMeshProUGUI sub = Txt(panel, "le monde attend dehors", 18, CountGrey, false);
            sub.fontStyle = TMPro.FontStyles.Italic;
            Local(sub.rectTransform, 0, -h * 0.5f + 184f, w - 120f, 24f);
            // le carton tourne autour de son trou : le point d'attache monte au trou, sans que le carton bouge
            const float holeY = 108f; // le carton commence à y 80 du panneau : le bandeau du narrateur (y 82 à 132 de l'écran) passe au-dessus de lui
            float pv = 1f - holeY / h;
            panel.pivot = new Vector2(0.5f, pv);
            panel.anchoredPosition += new Vector2(0f, (pv - 0.5f) * h);
            ToyZoneIn(panel, "carton", 100f, 56f, "cadre", 0.5f, -h * 0.5f + holeY);
            ToyAnim(panel, null, "carton", ToyMove.Swing, 0.1f, 0.45f, true);
        }

        /// <summary>
        /// Les jouets de la table de la grande carte (décor Resources/Decors/table_carte, Docs/maquette-vfx/lieux.js, tableCarte) :
        /// la bougie entre les deux feuilles (un clic la souffle, l'écran s'assombrit une seconde, elle se rallume) et les six punaises.
        /// Posés en dernier, devant le reste : rien d'autre n'occupe ces places.
        /// </summary>
        private void GridTableToys()
        {
            float[,] pins = { { 38f, 90f }, { 864f, 90f }, { 38f, 1000f }, { 864f, 1000f }, { 946f, 999f }, { 1882f, 999f } };
            for (int i = 0; i < 6; i++)
            {
                Image pin = ToyPiece(_phase, "jouet_punaise", pins[i, 0] - 13f, pins[i, 1] - 13f, 28, 28);
                if (pin == null) break;
                string id = "punaise" + i;
                ToyHit(pin, id, "carte_prise", 0.6f);
                ToyAnim(pin.rectTransform, null, id, ToyMove.Squash, 1.6f);
            }
            Image flame = ToyPiece(_phase, "jouet_flamme", 889, 664, 26, 44, 0.5f, 1f);
            if (flame == null) return;
            Image halo = ToyPiece(_phase, "jouet_halo", 902f - 260f, 690f - 260f, 520, 520);
            if (halo != null)
            {
                halo.color = new Color(1f, 1f, 1f, 0.3f);
                ToyAnim(halo.rectTransform, halo, "bougie", ToyMove.Flame);
            }
            flame.rectTransform.SetAsLastSibling();
            ToyAnim(flame.rectTransform, null, "bougie", ToyMove.Flame);
            ToyZone(_phase, "bougie", 902, 745, 64, 170, "souffle", 0.7f);
            Image dark = ToyLid(_phase, 960, 573, StageW + 400f, StageH + 400f, new Color(0.07f, 0.06f, 0.1f, 0.36f));
            ToyAnim(dark.rectTransform, dark, "bougie", ToyMove.Dark);
        }

        /// <summary>
        /// Les jouets d'un événement, dans la marge à gauche du livre (décor Resources/Decors/livre_lecteur, lieux.js, livreLecteur) :
        /// la carte du dessus du paquet saute, la plume remue dans l'encrier.
        /// </summary>
        private void BookToys()
        {
            Image top = ToyPiece(_phase, "jouet_carte_dos", 86, 466, 128, 178);
            if (top != null) { ToyHit(top, "paquet", "carte_pioche", 0.6f); ToyAnim(top.rectTransform, null, "paquet", ToyMove.Hop, 0.8f); }
            Image quill = ToyPiece(_phase, "jouet_plume", 96, 742, 150, 170, 54f / 150f, 160f / 170f);
            if (quill != null) { ToyHit(quill, "plume", "plume", 0.6f); ToyAnim(quill.rectTransform, null, "plume", ToyMove.Swing, 0.5f, 1.6f); }
        }

        /// <summary>
        /// Les jouets de la page du vote (décor Resources/Decors/page_vote, lieux.js, livreLecteur avec single), sous la carte de l'événement :
        /// le sablier qu'on retourne, l'encrier qui tinte.
        /// </summary>
        private void VotePageToys()
        {
            Image glass = ToyPiece(_phase, "jouet_sablier", 56, 850, 60, 96);
            if (glass != null) { ToyHit(glass, "sablier", "feuilles", 0.5f); ToyAnim(glass.rectTransform, null, "sablier", ToyMove.Flip); }
            Image ink = ToyPiece(_phase, "jouet_encrier", 134, 896, 80, 88, 0.5f, 0.95f);
            if (ink != null) { ToyHit(ink, "encrier", "verre", 0.5f); ToyAnim(ink.rectTransform, null, "encrier", ToyMove.Shake); }
        }

        /// <summary>
        /// Les jouets du tribunal (décor Resources/Decors/salle_tribunal, Docs/maquette-vfx/lieux.js, salleTribunal) : le balancier de la pendule,
        /// le marteau qui frappe son billot, la tasse sur sa soucoupe, l'applique. Posés sur le décor, à des places que rien d'autre n'occupe.
        /// </summary>
        private void TribunalToys()
        {
            Image bob = ToyPiece(_phase, "jouet_balancier", 1536, 206, 40, 96, 0.5f, 2f / 96f);
            if (bob != null)
            {
                ToyAnim(bob.rectTransform, null, "pendule", ToyMove.Pendulum);
                ToyZone(_phase, "pendule", 1556, 198, 104, 244, "tictac", 0.6f);
            }
            Image gavel = ToyPiece(_phase, "jouet_marteau", 180, 850, 200, 130, 0.1f, 108f / 130f);
            if (gavel != null) { ToyHit(gavel, "marteau", "marteau", 0.8f, null, 0.14f); ToyAnim(gavel.rectTransform, null, "marteau", ToyMove.Strike); }
            Image cup = ToyPiece(_phase, "jouet_tasse", 1680, 836, 120, 100, 0.5f, 0.92f);
            if (cup != null) { ToyHit(cup, "tasse", "tasse", 0.6f); ToyAnim(cup.rectTransform, null, "tasse", ToyMove.Squash, 0.5f); }
            Image halo = ToyPiece(_phase, "jouet_halo", 1760f - 150f, 256f - 150f, 300, 300);
            if (halo != null)
            {
                ToyAnim(halo.rectTransform, halo, "applique_salle", ToyMove.Glow);
                ToyZone(_phase, "applique_salle", 1760, 268, 64, 84, "neon", 0.3f);
            }
        }

        /// <summary>
        /// Les chambres des indices (Resources/Decors/chambre_*, Docs/maquette-vfx/lieux.js chambre). Tous leurs objets tiennent dans la marge
        /// gauche (x 16 à 200, sous les barres de vie), où ces écrans n'écrivent rien ; la fenêtre de la Veillée est entre l'avis et l'onglet sombre.
        /// La Veillée : on frappe au carreau et deux yeux viennent voir, le tableau se balance, la lampe grésille, le réveil sonne.
        /// </summary>
        private void VigilToys()
        {
            Image eyes = ToyPiece(_phase, "jouet_yeux", 1520, 191, 40, 34);
            if (eyes != null)
            {
                ToyAnim(eyes.rectTransform, eyes, "carreau", ToyMove.Peek);
                ToyZone(_phase, "carreau", 1603, 157, 158, 134, "verre", 0.5f);
            }
            Image frame = ToyPiece(_phase, "jouet_portrait", 48, 322, 124, 180, 0.547f, 0.068f);
            if (frame != null) { ToyHit(frame, "tableau_chambre", "cadre", 0.6f); ToyAnim(frame.rectTransform, null, "tableau_chambre", ToyMove.Swing, 0.3f, 0.6f); }
            Image halo = ToyPiece(_phase, "jouet_halo", 72f - 150f, 809f - 150f, 300, 300);
            if (halo != null)
            {
                ToyAnim(halo.rectTransform, halo, "lampe_chevet", ToyMove.Glow);
                ToyZone(_phase, "lampe_chevet", 72, 822, 72, 88, "neon", 0.3f);
            }
            Image clock = ToyPiece(_phase, "jouet_reveil", 112, 796, 64, 72, 0.5f, 1f);
            if (clock != null) { ToyHit(clock, "reveil", "sonnette", 0.45f); ToyAnim(clock.rectTransform, null, "reveil", ToyMove.Shake, 1.6f); }
        }

        /// <summary>Le coffre et l'insigne : les deux appliques grésillent, la pièce d'or du coffre saute et tinte.</summary>
        private void RelicWallToys()
        {
            float[,] lamps = { { 96f, 400f }, { 1824f, 400f } };
            for (int k = 0; k < 2; k++)
            {
                Image halo = ToyPiece(_phase, "jouet_halo", lamps[k, 0] - 150f, lamps[k, 1] - 156f, 300, 300);
                if (halo == null) break;
                string id = "applique_reliques" + k;
                ToyAnim(halo.rectTransform, halo, id, ToyMove.Glow);
                ToyZone(_phase, id, lamps[k, 0], lamps[k, 1] + 6f, 64, 84, "neon", 0.3f);
            }
            Image coin = ToyPiece(_phase, "jouet_piece", 150, 792, 64, 64, 0.5f, 1f);
            if (coin != null) { ToyHit(coin, "piece_coffre", "or", 0.6f); ToyAnim(coin.rectTransform, null, "piece_coffre", ToyMove.Hop, 1.2f); }
        }

        /// <summary>Le Conseil : posés sur le tapis, sous « Conseil n° », la cloche de table qu'on agite et la bougie qu'on souffle.</summary>
        private void CouncilToys()
        {
            Image bell = ToyPiece(_phase, "jouet_cloche", 1556, 190, 70, 100, 0.5f, 0.92f);
            if (bell != null) { ToyHit(bell, "cloche_conseil", "sonnette", 0.6f); ToyAnim(bell.rectTransform, null, "cloche_conseil", ToyMove.Swing, 0.5f, 1.3f); }
            Image flame = ToyPiece(_phase, "jouet_flamme", 1787, 164, 26, 44, 0.5f, 1f);
            if (flame != null)
            {
                ToyAnim(flame.rectTransform, null, "bougie_conseil", ToyMove.Flame);
                Image halo = ToyPiece(_phase, "jouet_halo", 1800f - 130f, 200f - 130f, 260, 260);
                if (halo != null) { Color c = halo.color; c.a = 0.3f; halo.color = c; ToyAnim(halo.rectTransform, halo, "bougie_conseil", ToyMove.Flame); }
                ToyZone(_phase, "bougie_conseil", 1800, 232, 64, 140, "souffle", 0.6f);
            }
        }

        /// <summary>Le Bagage : trois étiquettes pendues à leur tringle, sur le mur, entre l'avis du titre et la colonne des joueurs (x 1450 à 1650), qui se balancent.</summary>
        private void BagToys()
        {
            float[] xs = { 1480f, 1550f, 1620f };
            for (int i = 0; i < xs.Length; i++)
            {
                Image tag = ToyPiece(_phase, "jouet_etiquette_" + i, xs[i] - 22f, 150f, 44f, 100f, 0.5f, 0f);
                if (tag == null) continue;
                string id = "etiquette" + i;
                ToyHit(tag, id, "carte_prise", 0.5f);
                ToyAnim(tag.rectTransform, null, id, ToyMove.Swing, 0.7f, 0.7f + 0.08f * i);
            }
        }

        /// <summary>Les dépositions : le clapet de la boîte claque, la plume remue dans l'encrier, le tampon saute et retombe.</summary>
        private void DepositionToys()
        {
            Image flap = ToyPiece(_phase, "jouet_clapet", 62, 384, 96, 30, 0.5f, 0.1f);
            if (flap != null) { ToyHit(flap, "clapet", "toc", 0.6f); ToyAnim(flap.rectTransform, null, "clapet", ToyMove.Squash, 2.4f); }
            Image quill = ToyPiece(_phase, "jouet_plume", 30, 652, 150, 170, 54f / 150f, 160f / 170f);
            if (quill != null) { ToyHit(quill, "plume_depot", "plume", 0.6f); ToyAnim(quill.rectTransform, null, "plume_depot", ToyMove.Swing, 0.5f, 1.6f); }
            Image stamp = ToyPiece(_phase, "jouet_tampon", 128, 804, 56, 76, 0.5f, 1f);
            if (stamp != null) { ToyHit(stamp, "tampon", "toc", 0.8f, null, 0.32f); ToyAnim(stamp.rectTransform, null, "tampon", ToyMove.Hop, 0.8f); }
        }

        /// <summary>Les épreuves, dans la réserve : l'applique grésille, on frappe au trou de souris et deux yeux y viennent, le bocal tinte.</summary>
        private void TrialToys()
        {
            Image halo = ToyPiece(_phase, "jouet_halo", 110f - 150f, 414f - 150f, 300, 300);
            if (halo != null)
            {
                ToyAnim(halo.rectTransform, halo, "applique_reserve", ToyMove.Glow);
                ToyZone(_phase, "applique_reserve", 110, 426, 64, 84, "neon", 0.3f);
            }
            Image eyes = ToyPiece(_phase, "jouet_yeux", 92, 574, 40, 34);
            if (eyes != null)
            {
                ToyAnim(eyes.rectTransform, eyes, "trou_souris", ToyMove.Peek);
                ToyZone(_phase, "trou_souris", 112, 588, 64, 50, "toc", 0.5f);
            }
            Image jar = ToyPiece(_phase, "jouet_bocal", 56, 792, 64, 92, 0.5f, 1f);
            if (jar != null) { ToyHit(jar, "bocal", "verre", 0.6f); ToyAnim(jar.rectTransform, null, "bocal", ToyMove.Shake, 1.2f); }
        }

        /// <summary>
        /// Les jouets du hall du Carole Hotel, posés sur le décor (derrière les cartes) : le tableau qui se balance, la plante, les 21 clés
        /// du tableau des clés, l'œil du casier 112 et celui du fond du couloir qui clignent, les trois appliques, les portes où l'on frappe
        /// (et quelque chose regarde alors par la porte ouverte). La sonnette et l'enseigne sont posées par DrawHotelV2 (elles sont devant).
        /// Les places sont celles de Docs/maquette-vfx/lieux.js (hotelHall).
        /// </summary>
        private void HallToys()
        {
            Color night = UiKit.Hex(0x1d1a23);
            Image frame = ToyPiece(_phase, "jouet_portrait", 776, 192, 124, 180, 0.547f, 0.068f);
            if (frame != null) { ToyHit(frame, "tableau", "cadre", 0.7f); ToyAnim(frame.rectTransform, null, "tableau", ToyMove.Swing, 0.3f, 0.6f); }
            Image plant = ToyPiece(_phase, "jouet_plante", 826, 470, 160, 250, 0.5f, 0.96f);
            if (plant != null) { ToyHit(plant, "plante", "feuilles", 0.6f); ToyAnim(plant.rectTransform, null, "plante", ToyMove.Shake); }

            // le tableau des clés : 9 casiers sur 3 rangs à partir de (1290, 110), 56 x 74 chacun ; six chambres sont prises
            int[] gone = { 103, 108, 112, 117, 121, 126 };
            for (int n = 101; n <= 127; n++)
            {
                if (System.Array.IndexOf(gone, n) >= 0) continue;
                int i = (n - 101) % 9, j = (n - 101) / 9;
                float x = 1290f + i * 56f, y = 110f + j * 74f;
                Image key = ToyPiece(_phase, i % 3 == 1 ? "jouet_cle_pale" : "jouet_cle", x + 14f, y + 21f, 28, 38, 0.5f, 4f / 38f);
                if (key == null) break;
                string id = "cle" + n;
                ToyZone(_phase, id, x + 28f, y + 37f, 52, 70, "cles", 0.5f);
                ToyAnim(key.rectTransform, null, id, ToyMove.Swing, 1f, 1f + (n % 5) * 0.06f);
            }
            // l'œil du casier 112, puis celui du fond du couloir : une paupière de la couleur du noir
            Image lid = ToyLid(_phase, 1430, 228, 36, 26, night);
            ToyZone(_phase, "oeil112", 1430, 221, 52, 70, "paupiere", 0.6f);
            ToyAnim(lid.rectTransform, null, "oeil112", ToyMove.Blink, 0.3f);
            Image far = ToyLid(_phase, 513, 410, 44, 30, night);
            ToyZone(_phase, "oeil_couloir", 513, 412, 64, 130, "paupiere", 0.8f);
            ToyAnim(far.rectTransform, null, "oeil_couloir", ToyMove.Blink, 1.3f);

            // les deux premières portes : on frappe. Une demi-seconde après, deux yeux regardent par la porte restée ouverte, plus loin.
            Image eyes = ToyPiece(_phase, "jouet_yeux", 548, 392, 28, 24);
            if (eyes != null)
            {
                ToyAnim(eyes.rectTransform, eyes, "porte_noire", ToyMove.Peek);
                ToyZone(_phase, "porte_gauche", 399, 442, 34, 340, "toc", 0.7f, "porte_noire");
                ToyZone(_phase, "porte_droite", 627, 442, 34, 340, "toc", 0.7f, "porte_noire");
                ToyZone(_phase, "porte_noire", 575, 435, 18, 190, "murmure", 0.35f);
            }

            // les trois appliques : la lumière monte d'un coup et grésille
            float[,] lamps = { { 86f, 300f }, { 730f, 290f }, { 1856f, 300f } };
            for (int k = 0; k < 3; k++)
            {
                Image halo = ToyPiece(_phase, "jouet_halo", lamps[k, 0] - 165f, lamps[k, 1] - 172f, 330, 330);
                if (halo == null) break;
                string id = "applique" + k;
                ToyAnim(halo.rectTransform, halo, id, ToyMove.Glow);
                ToyZone(_phase, id, lamps[k, 0], lamps[k, 1] + 6f, 64, 84, "neon", 0.3f);
            }
        }
    }
}
