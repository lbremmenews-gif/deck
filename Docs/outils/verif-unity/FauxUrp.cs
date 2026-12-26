// Faux types d'URP 17 (Unity 6) pour la vérification hors Unity : seulement ce que UI/ImageFx.cs utilise, avec les signatures de la vraie
// bibliothèque. Ces signatures sont recopiées à la main : Unity garde le dernier mot.
using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine.Rendering
{
    public enum MSAASamples { None = 1, MSAA2x = 2, MSAA4x = 4, MSAA8x = 8 }
    public class RTHandle { }
    public class RasterCommandBuffer { }
    public abstract class ContextItem { public abstract void Reset(); }
    public class ContextContainer { public T Get<T>() where T : ContextItem, new() => new T(); }
    public static class Blitter { public static void BlitTexture(RasterCommandBuffer cmd, RTHandle source, Vector4 scaleBias, Material material, int pass) { } }
}

namespace UnityEngine.Rendering.RenderGraphModule
{
    [Flags] public enum AccessFlags { None = 0, Read = 1, Write = 2 }
    public enum TextureSizeMode { Explicit, Scale, Functor }
    public struct TextureHandle { public static implicit operator RTHandle(TextureHandle t) => null; public static implicit operator Texture(TextureHandle t) => null; }
    public struct TextureDesc
    {
        public TextureSizeMode sizeMode; public int width, height; public GraphicsFormat format; public FilterMode filterMode; public TextureWrapMode wrapMode;
        public MSAASamples msaaSamples; public bool clearBuffer; public string name;
    }
    public struct RasterGraphContext { public RasterCommandBuffer cmd; }
    public delegate void BaseRenderFunc<PassData, ContextType>(PassData data, ContextType renderGraphContext) where PassData : class, new();
    public interface IRasterRenderGraphBuilder : IDisposable
    {
        void UseTexture(in TextureHandle input, AccessFlags flags = AccessFlags.Read);
        void SetRenderAttachment(TextureHandle tex, int index, AccessFlags flags = AccessFlags.Write);
        void SetRenderFunc<PassData>(BaseRenderFunc<PassData, RasterGraphContext> renderFunc) where PassData : class, new();
    }
    public class RenderGraph
    {
        public TextureDesc GetTextureDesc(in TextureHandle texture) => default;
        public TextureHandle CreateTexture(in TextureDesc desc) => default;
        public IRasterRenderGraphBuilder AddRasterRenderPass<PassData>(string passName, out PassData passData) where PassData : class, new() { passData = new PassData(); return null; }
    }
}

namespace UnityEngine.Rendering.RenderGraphModule.Util
{
    public static class RenderGraphUtils
    {
        public enum FullScreenGeometryType { Mesh, ProceduralTriangle, ProceduralQuad }
        public struct BlitMaterialParameters { public BlitMaterialParameters(TextureHandle source, TextureHandle destination, Material material, int shaderPass, MaterialPropertyBlock mpb, FullScreenGeometryType geometry = FullScreenGeometryType.Mesh) { } }
        public static void AddBlitPass(this RenderGraph graph, BlitMaterialParameters blitParameters, string passName = "Blit Pass Utility w. Material") { }
    }
}

namespace UnityEngine.Rendering.Universal
{
    public enum RenderPassEvent { AfterRenderingTransparents = 500, BeforeRenderingPostProcessing = 550, AfterRenderingPostProcessing = 600 }
    public class UniversalResourceData : ContextItem { public bool isActiveTargetBackBuffer => false; public RenderGraphModule.TextureHandle activeColorTexture => default; public RenderGraphModule.TextureHandle cameraColor { get; set; } public override void Reset() { } }
    public class UniversalCameraData : ContextItem { public RenderTextureDescriptor cameraTargetDescriptor; public override void Reset() { } }
    public abstract class ScriptableRenderPass
    {
        public RenderPassEvent renderPassEvent { get; set; }
        public bool requiresIntermediateTexture { get; set; }
        public virtual void RecordRenderGraph(RenderGraphModule.RenderGraph renderGraph, ContextContainer frameData) { }
    }
    public abstract class ScriptableRenderer { public void EnqueuePass(ScriptableRenderPass pass) { } }
    public class UniversalAdditionalCameraData : MonoBehaviour { public ScriptableRenderer scriptableRenderer => null; }
    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => null; }
}
