using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Deck.UI
{
    /// <summary>
    /// Effets sur l'image entière (24 décembre ; Loïc : « ajoute des effets de post processing ») : lueurs, couleurs, papier, bords, et aux gros
    /// coups une onde dans la page et l'encre décalée. Le calcul est dans Resources/Shaders/LivreImage.shader ; ici, l'ambiance de chaque
    /// endroit, le réglage du joueur et le passage dans le rendu (une passe ajoutée à la caméra principale, sans toucher aux scènes).
    /// Le curseur et les films, en surimpression, n'y passent pas. Jamais d'éclair blanc : rien ici n'éclaircit une page claire.
    /// Coupé pendant les essais « -deck- » (captures inchangées) sauf « -deck-image » ou ForceLevel.
    /// </summary>
    public sealed class ImageFx : MonoBehaviour
    {
        public enum Place { Book, Combat, Scene, Backrooms, Paradise }

        private struct Mood
        {
            public float halo, wash, sat, contrast, vignette, paper, grain, tint;
            public Vector3 shadow, light;
        }

        // mêmes nombres que Docs/maquette-vfx/effetsimage.json (à régler là-bas, sur des captures, puis à recopier)
        private static readonly Mood[] Moods =
        {
            // livre
            new Mood { halo = 1.1f, wash = 1.2f, sat = 1.18f, contrast = 0.16f, vignette = 0.12f, paper = 0.07f, grain = 0.02f, tint = 0.22f,
                shadow = new Vector3(0.54f, 0.47f, 0.47f), light = new Vector3(1f, 0.98f, 0.92f) },
            // combat
            new Mood { halo = 1.2f, wash = 1.2f, sat = 1.2f, contrast = 0.28f, vignette = 0.04f, paper = 0.07f, grain = 0.02f, tint = 0.28f,
                shadow = new Vector3(0.54f, 0.47f, 0.51f), light = new Vector3(1f, 0.975f, 0.91f) },
            // lieu
            new Mood { halo = 1.3f, wash = 1f, sat = 1.18f, contrast = 0.2f, vignette = 0f, paper = 0.055f, grain = 0.02f, tint = 0.18f,
                shadow = new Vector3(0.53f, 0.47f, 0.5f), light = new Vector3(1f, 0.985f, 0.93f) },
            // backrooms
            new Mood { halo = 1.1f, wash = 0.7f, sat = 1.06f, contrast = 0.1f, vignette = 0.06f, paper = 0.045f, grain = 0.045f, tint = 0.45f,
                shadow = new Vector3(0.52f, 0.54f, 0.4f), light = new Vector3(1f, 0.985f, 0.86f) },
            // paradis
            new Mood { halo = 1.3f, wash = 1.3f, sat = 1.2f, contrast = 0.28f, vignette = 0.1f, paper = 0.07f, grain = 0.026f, tint = 0.32f,
                shadow = new Vector3(0.56f, 0.46f, 0.49f), light = new Vector3(1f, 0.97f, 0.9f) },
        };

        // ------------------------------------------------------------------ réglage du joueur

        /// <summary>0 sans, 1 légers (couleurs et lueurs, sans grain, sans onde ni encre décalée), 2 pleins ; PlayerPrefs « effets_image ».</summary>
        public static int Level
        {
            get { if (_level < 0) _level = Mathf.Clamp(PlayerPrefs.GetInt("effets_image", 2), 0, 2); return _level; }
            set { _level = Mathf.Clamp(value, 0, 2); PlayerPrefs.SetInt("effets_image", _level); PlayerPrefs.Save(); }
        }
        private static int _level = -1;

        /// <summary>Essais : impose un niveau sans toucher au réglage du joueur (-1 : rien d'imposé).</summary>
        public static int ForceLevel = -1;
        public static bool DebugReady;
        /// <summary>Essais : nombre d'images passées par les effets.</summary>
        public static int DebugFrames;
        /// <summary>Essais : fige l'onde à cet âge (0 à 1), -1 = la vraie.</summary>
        public static float DebugPunchAge = -1f;

        private static bool _test;
        private static int Now => ForceLevel >= 0 ? ForceLevel : _test ? 0 : Level;

        // ------------------------------------------------------------------ ce que les écrans disent

        private static Place _place = Place.Book;
        private static float _placeAt = -10f, _ash;

        /// <summary>À redire à chaque image : où l'on est. Sans nouvelles depuis une demi-seconde, on est dans le Livre.</summary>
        public static void Here(Place place, float ash = 0f) { _place = place; _ash = ash; _placeAt = Time.unscaledTime; }

        private static Vector2 _punch;
        private static float _punchAt = -10f, _punchForce;
        private const float PunchLife = 0.5f;

        /// <summary>Un gros coup : la page gondole autour de ce point de la scène (1920 x 1080, y vers le bas). force : 0 à 1.</summary>
        public static void Punch(Vector2 stage, float force)
        {
            if (!Application.isPlaying || !Juice.ShakeOn || Juice.Calm || Juice.OffScreen || Now < 2) return;
            float left = _punchForce * Mathf.Clamp01(1f - (Time.unscaledTime - _punchAt) / PunchLife);
            if (force < left) return;
            _punch = new Vector2(stage.x / 1920f, 1f - stage.y / 1080f); _punchForce = Mathf.Clamp01(force); _punchAt = Time.unscaledTime;
        }

        // ------------------------------------------------------------------ mise en place

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            bool force = false; _test = false;
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (a == "-deck-image") force = true;
                else if (a != null && a.StartsWith("-deck-", StringComparison.Ordinal)) _test = true;
            }
            if (force) { _test = false; ForceLevel = 2; }
            var go = new GameObject("Effets sur l'image");
            DontDestroyOnLoad(go);
            go.AddComponent<ImageFx>();
        }

        private Material _mat;
        private Pass _pass;
        private Mood _m = Moods[0];
        private float _ashNow;

        private void OnEnable()
        {
            Shader s = Resources.Load<Shader>("Shaders/LivreImage");
            if (s == null || !s.isSupported) { Debug.Log("[IMAGE] shader LivreImage introuvable ou refusé par la carte graphique : pas d'effets"); return; }
            _mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            _pass = new Pass(_mat);
            DebugReady = true;
            RenderPipelineManager.beginCameraRendering += Inject;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Inject;
            DebugReady = false;
            if (_mat != null) Destroy(_mat);
            _mat = null; _pass = null;
        }

        private void Inject(ScriptableRenderContext context, Camera cam)
        {
            if (_pass == null || Now == 0 || cam == null || cam.cameraType != CameraType.Game || !cam.CompareTag("MainCamera")) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(_pass);
        }

        private static readonly int AId = Shader.PropertyToID("_FxA"), BId = Shader.PropertyToID("_FxB"), CId = Shader.PropertyToID("_FxC"),
            ShockId = Shader.PropertyToID("_FxShock"), ShadowId = Shader.PropertyToID("_FxShadow"), LightId = Shader.PropertyToID("_FxLight");

        private void LateUpdate()
        {
            if (_mat == null || Now == 0) return;
            float t = Time.unscaledTime;
            bool said = t - _placeAt < 0.5f;
            Mood w = Moods[said ? (int)_place : 0];
            float k = ForceLevel >= 0 ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 2.5f); // on glisse d'une ambiance à l'autre, sans à-coup
            _m.halo = Mathf.Lerp(_m.halo, w.halo, k); _m.wash = Mathf.Lerp(_m.wash, w.wash, k); _m.sat = Mathf.Lerp(_m.sat, w.sat, k);
            _m.contrast = Mathf.Lerp(_m.contrast, w.contrast, k); _m.vignette = Mathf.Lerp(_m.vignette, w.vignette, k); _m.paper = Mathf.Lerp(_m.paper, w.paper, k);
            _m.grain = Mathf.Lerp(_m.grain, w.grain, k); _m.tint = Mathf.Lerp(_m.tint, w.tint, k);
            _m.shadow = Vector3.Lerp(_m.shadow, w.shadow, k); _m.light = Vector3.Lerp(_m.light, w.light, k);
            _ashNow = Mathf.Lerp(_ashNow, said ? _ash : 0f, k);

            bool full = Now == 2;
            float age = DebugPunchAge >= 0f ? DebugPunchAge : (t - _punchAt) / PunchLife;
            bool punch = full && age >= 0f && age < 1f && _punchForce > 0f && !Juice.OffScreen;
            if (punch) age = Mathf.Floor(age * 12f) / 12f; // 24 images par seconde : la page bouge comme un dessin animé
            float left = punch ? (1f - age) * _punchForce : 0f;

            _mat.SetVector(AId, new Vector4(_m.halo, _m.sat, _m.contrast, _m.vignette));
            _mat.SetVector(BId, new Vector4(full ? _m.paper : 0f, full ? _m.grain : 0f, _m.tint, left > 0f ? 1.5f + 5f * left : 0f));
            _mat.SetVector(CId, new Vector4(_ashNow, _m.wash, full ? 1f : 0.7f, Mathf.Floor(t * 6f) % 64f));
            _mat.SetVector(ShockId, new Vector4(_punch.x, _punch.y, 0.04f + age * 0.8f, 0.017f * left));
            _mat.SetVector(ShadowId, _m.shadow); _mat.SetVector(LightId, _m.light);
        }

        // ------------------------------------------------------------------ la passe

        private sealed class Pass : ScriptableRenderPass
        {
            private static readonly int StepId = Shader.PropertyToID("_FxStep"), HaloId = Shader.PropertyToID("_FxHalo");
            private readonly Material _mat;

            private sealed class Data { public TextureHandle src, halo; public Material mat; }

            public Pass(Material mat)
            {
                _mat = mat;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true; // on lit l'image de la caméra : elle ne peut pas être l'écran lui-même
            }

            // le grand triangle, pas le maillage par défaut : c'est ce qu'attend « Vert » de Blit.hlsl
            private RenderGraphUtils.BlitMaterialParameters Blit(TextureHandle from, TextureHandle to, int pass) =>
                new RenderGraphUtils.BlitMaterialParameters(from, to, _mat, pass, null, RenderGraphUtils.FullScreenGeometryType.ProceduralTriangle);

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>();
                if (res.isActiveTargetBackBuffer || _mat == null) return;
                RenderTextureDescriptor screen = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
                TextureHandle src = res.activeColorTexture;

                TextureDesc full = graph.GetTextureDesc(src);
                full.name = "Livre : image"; full.clearBuffer = false; full.msaaSamples = MSAASamples.None;
                TextureDesc small = full;
                small.sizeMode = TextureSizeMode.Explicit; small.format = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
                small.filterMode = FilterMode.Bilinear; small.wrapMode = TextureWrapMode.Clamp;
                small.width = Mathf.Max(1, screen.width / 4); small.height = Mathf.Max(1, screen.height / 4); small.name = "Livre : quart";
                TextureHandle quarter = graph.CreateTexture(small);
                // le flou se fait toujours en 240 x 135 : la même lueur en 1080p, en 1440p et en 4K
                small.width = 240; small.height = 135;
                small.name = "Livre : lueur A"; TextureHandle a = graph.CreateTexture(small);
                small.name = "Livre : lueur B"; TextureHandle b = graph.CreateTexture(small);
                TextureHandle dst = graph.CreateTexture(full);
                _mat.SetVector(StepId, new Vector4(1f / 240f, 1f / 135f, 1f / Mathf.Max(1, screen.width), 1f / Mathf.Max(1, screen.height)));

                graph.AddBlitPass(Blit(src, quarter, 0), "Livre : ce qui rayonne");
                graph.AddBlitPass(Blit(quarter, a, 1), "Livre : flou 1");
                graph.AddBlitPass(Blit(a, b, 2), "Livre : flou 2");
                graph.AddBlitPass(Blit(b, a, 3), "Livre : flou 3");
                graph.AddBlitPass(Blit(a, b, 4), "Livre : flou 4");

                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass<Data>("Livre : image finale", out Data data))
                {
                    data.src = src; data.halo = b; data.mat = _mat;
                    builder.UseTexture(src, AccessFlags.Read);
                    builder.UseTexture(b, AccessFlags.Read);
                    builder.SetRenderAttachment(dst, 0, AccessFlags.Write);
                    builder.SetRenderFunc(static (Data d, RasterGraphContext ctx) =>
                    {
                        RTHandle image = d.src;
                        d.mat.SetTexture(HaloId, d.halo);
                        Blitter.BlitTexture(ctx.cmd, image, new Vector4(1f, 1f, 0f, 0f), d.mat, 5);
                    });
                }
                res.cameraColor = dst; // la suite du rendu part de l'image finie : pas de copie de retour
                DebugFrames++;
            }
        }
    }
}
