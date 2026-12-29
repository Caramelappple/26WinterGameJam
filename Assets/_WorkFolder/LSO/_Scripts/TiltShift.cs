using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[Serializable, VolumeComponentMenu("LSO/Tilt Shift")]
[SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
public sealed class TiltShift : VolumeComponent, IPostProcessComponent
{
    public ClampedFloatParameter radius = new(0f, 0f, 30f);
    public ClampedFloatParameter center = new(0.5f, 0f, 1f);
    [Tooltip("초점이 맞는 타원의 가로 반지름, 화면 너비 기준")]
    public ClampedFloatParameter width = new(0.45f, 0.01f, 1f);
    [Tooltip("초점이 맞는 타원의 세로 반지름, 화면 높이 기준")]
    public ClampedFloatParameter height = new(0.4f, 0.01f, 1f);
    [Tooltip("타원 밖으로 흐려지는 폭, 타원 크기 기준")]
    public ClampedFloatParameter falloff = new(0.4f, 0.01f, 1f);

    public bool IsActive() => radius.value > 0f;
}
