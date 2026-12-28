using System;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[Serializable, VolumeComponentMenu("LSO/Tilt Shift")]
[SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
public sealed class TiltShift : VolumeComponent, IPostProcessComponent
{
    public ClampedFloatParameter radius = new(0f, 0f, 30f);
    public ClampedFloatParameter center = new(0.5f, 0f, 1f);
    public ClampedFloatParameter width = new(0.15f, 0f, 0.5f);
    public ClampedFloatParameter falloff = new(0.3f, 0.01f, 0.5f);

    public bool IsActive() => radius.value > 0f;
}
