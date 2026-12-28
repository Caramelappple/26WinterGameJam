using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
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
        private static readonly int FocusDistanceId = Shader.PropertyToID("_FocusDistance");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static readonly int FalloffId = Shader.PropertyToID("_Falloff");
        private static readonly int DepthId = Shader.PropertyToID("_TiltShiftDepth");

        private readonly Material _material;

        public TiltShiftPass(Material material) => _material = material;

        private sealed class PassData
        {
            public TextureHandle Color;
            public TextureHandle Depth;
            public Material Material;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            TiltShift settings = VolumeManager.instance.stack.GetComponent<TiltShift>();
            _material.SetFloat(RadiusId, settings.radius.value);
            _material.SetFloat(FocusDistanceId, settings.focusDistance.value);
            _material.SetFloat(WidthId, settings.width.value);
            _material.SetFloat(FalloffId, settings.falloff.value);

            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            TextureHandle source = resources.activeColorTexture;

            TextureDesc desc = renderGraph.GetTextureDesc(source);
            desc.name = "TiltShift";
            desc.clearBuffer = false;
            TextureHandle destination = renderGraph.CreateTexture(desc);

            using (var builder = renderGraph.AddRasterRenderPass("TiltShift", out PassData data))
            {
                // 뎁스 복사본에는 물이 없어서 뎁스 버퍼를 직접 읽는다
                data.Color = source;
                data.Depth = resources.activeDepthTexture;
                data.Material = _material;

                builder.UseTexture(data.Color);
                builder.UseTexture(data.Depth);
                builder.SetRenderAttachment(destination, 0);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (PassData pass, RasterGraphContext context) =>
                {
                    context.cmd.SetGlobalTexture(DepthId, pass.Depth);
                    Blitter.BlitTexture(context.cmd, pass.Color, new Vector4(1f, 1f, 0f, 0f), pass.Material, 0);
                });
            }

            resources.cameraColor = destination;
        }
    }
}
