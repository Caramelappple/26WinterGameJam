using DG.Tweening;
using UnityEngine;

//밤이 되면 켜지고 아침이 되면 꺼지는 불빛
public sealed class NightLight : MonoBehaviour
{
    private const float FadeTime = 1.2f;

    [Tooltip("프리팹에서 꺼 둬야 건물 메시와 합쳐지지 않는다")]
    [SerializeField] private GameObject lamp;
    [SerializeField] private Light[] lights;
    [Tooltip("건물마다 다르게 켜지도록 늦추는 최대 시간")]
    [SerializeField, Min(0f)] private float maxDelay = 4f;

    private DayCycle _cycle;
    private float[] _intensities;
    private float _power;
    private Tween _fade;

    private void Awake()
    {
        _intensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            _intensities[i] = lights[i].intensity;
    }

    private void Start()
    {
        _cycle = DayCycle.Instance;
        _cycle.OnNightChanged += Switch;
        if (_cycle.IsNight)
            Switch(true);
    }

    private void OnDestroy()
    {
        if (_cycle)
            _cycle.OnNightChanged -= Switch;
    }

    private void Switch(bool isNight)
    {
        _fade?.Kill();
        _fade = DOVirtual.Float(_power, isNight ? 1f : 0f, FadeTime, SetPower)
            .SetDelay(Random.Range(0f, maxDelay))
            .SetLink(gameObject);
    }

    private void SetPower(float power)
    {
        _power = power;
        lamp.SetActive(power > 0f);
        for (int i = 0; i < lights.Length; i++)
            lights[i].intensity = _intensities[i] * power;
    }
}
