using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// 유령선이 포탄을 피할 때 잠깐 투명해지고, 나타나고 사라질 때도 서서히 바뀐다
public sealed class GhostVeil : MonoBehaviour
{
    private static readonly int AlbedoColor = Shader.PropertyToID("_AlbedoColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly int ZWrite = Shader.PropertyToID("_ZWrite");

    [Tooltip("이 아래의 렌더러가 모두 투명해진다. 재질에는 _AlbedoColor(MK Toon)가 있고 투명을 지원해야 한다")]
    [SerializeField] private Transform model;
    [Tooltip("피할 때 남는 진하기. 1이면 원래 모습")]
    [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.12f;
    [SerializeField] private float fadeTime = 0.6f;

    private readonly List<Material> _materials = new();
    private readonly List<Color> _colors = new();
    private readonly List<Color> _glows = new();
    private Tween _tween;

    private void Awake()
    {
        foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
        {
            foreach (Material material in part.materials)
            {
                // URP가 투명 재질의 깊이 쓰기를 저장할 때 꺼 버려서, 배 안쪽이 비치지 않게 여기서 켠다
                material.SetFloat(ZWrite, 1f);
                _materials.Add(material);
                _colors.Add(material.GetColor(AlbedoColor));
                _glows.Add(material.GetColor(EmissionColor));
            }
        }
    }

    private void OnDestroy()
    {
        foreach (Material material in _materials)
            Destroy(material);
    }

    public void Appear(float time) => Fade(0f, 1f, time, Ease.InOutSine);

    public void Vanish(float time) => Fade(1f, 0f, time, Ease.InOutSine);

    public void Flicker() => Fade(fadedAlpha, 1f, fadeTime, Ease.InQuad);

    private void Fade(float from, float to, float time, Ease ease)
    {
        _tween?.Kill();
        Apply(from);
        _tween = DOVirtual.Float(from, to, time, Apply)
            .SetEase(ease)
            .SetLink(gameObject);
    }

    // 0이면 보이지 않고 1이면 원래 모습
    private void Apply(float opacity)
    {
        for (int i = 0; i < _materials.Count; i++)
        {
            Color color = _colors[i];
            color.a *= opacity;
            _materials[i].SetColor(AlbedoColor, color);
            // 발광은 투명도를 따르지 않아서 같이 줄인다
            _materials[i].SetColor(EmissionColor, _glows[i] * opacity);
        }
    }
}
