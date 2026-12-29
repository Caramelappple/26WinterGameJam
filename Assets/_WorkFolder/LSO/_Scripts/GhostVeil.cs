using DG.Tweening;
using UnityEngine;

// 유령선이 포탄을 피할 때 잠깐 투명해진다
public sealed class GhostVeil : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.12f;
    [SerializeField] private float fadeTime = 0.6f;

    private MaterialPropertyBlock _block;
    private Tween _tween;
    private Renderer[] _parts;

    // 모델을 갈아 끼워도 따로 연결할 것이 없게 직접 모은다. 재질에는 _BaseColor가 있고 투명을 지원해야 한다
    private void Awake() => _parts = GetComponentsInChildren<Renderer>();

    public void Flicker()
    {
        _tween?.Kill();
        _tween = DOVirtual.Float(0f, 1f, fadeTime, Apply)
            .SetEase(Ease.InQuad)
            .SetLink(gameObject);
    }

    // 0이면 가장 투명하고 1이면 원래 모습
    private void Apply(float progress)
    {
        _block ??= new MaterialPropertyBlock();
        foreach (Renderer part in _parts)
        {
            Color color = part.sharedMaterial.GetColor(BaseColor);
            color.a = Mathf.Lerp(fadedAlpha, color.a, progress);
            _block.SetColor(BaseColor, color);
            part.SetPropertyBlock(_block);
        }
    }
}
