using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

public sealed class TiltShiftFeature : ScriptableRendererFeature
{
    [SerializeField] private Shader shader;

    private Material _material;
    private TiltShiftPass _pass;

    public override void Create()
    {
        CoreUtils.Destroy(_material);
        if (!shader) return;

        _material = CoreUtils.CreateEngineMaterial(shader);
        _pass = new TiltShiftPass(_material)
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing,
            requiresIntermediateTexture = true
        };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (!_material) return;
        if (renderingData.cameraData.cameraType != CameraType.Game) return;
        if (!renderingData.cameraData.postProcessEnabled) return;
        if (!VolumeManager.instance.stack.GetComponent<TiltShift>().IsActive()) return;

        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing) => CoreUtils.Destroy(_material);

    private sealed class TiltShiftPass : ScriptableRenderPass
    {
        private static readonly int RadiusId = Shader.PropertyToID("_Radius");
        private static readonly int CenterId = Shader.PropertyToID("_Center");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static readonly int HeightId = Shader.PropertyToID("_Height");
        private static readonly int FalloffId = Shader.PropertyToID("_Falloff");

        private readonly Material _material;

        public TiltShiftPass(Material material) => _material = material;

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            TiltShift settings = VolumeManager.instance.stack.GetComponent<TiltShift>();
            _material.SetFloat(RadiusId, settings.radius.value);
            _material.SetFloat(CenterId, settings.center.value);
            _material.SetFloat(WidthId, settings.width.value);
            _material.SetFloat(HeightId, settings.height.value);
            _material.SetFloat(FalloffId, settings.falloff.value);

            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            TextureHandle source = resources.activeColorTexture;

            TextureDesc desc = renderGraph.GetTextureDesc(source);
            desc.name = "TiltShift";
            desc.clearBuffer = false;
            TextureHandle horizontal = renderGraph.CreateTexture(desc);
            TextureHandle vertical = renderGraph.CreateTexture(desc);

            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, horizontal, _material, 0), "TiltShift Horizontal");
            renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(horizontal, vertical, _material, 1), "TiltShift Vertical");
            resources.cameraColor = vertical;
        }
    }
}
