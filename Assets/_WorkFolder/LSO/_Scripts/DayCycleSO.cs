using UnityEngine;

[CreateAssetMenu(fileName = "Day Cycle", menuName = "SO/World/Day Cycle", order = 9)]
public sealed class DayCycleSO : ScriptableObject
{
    [field: Header("시간(초)")]
    [field: SerializeField, Min(1f)] public float DayLength { get; private set; } = 90f;
    [field: SerializeField, Min(1f)] public float NightLength { get; private set; } = 90f;
    [field: Tooltip("낮과 밤이 서로 바뀌는 데 걸리는 시간")]
    [field: SerializeField, Min(0.1f)] public float FadeTime { get; private set; } = 8f;

    [field: Header("새소리")]
    [field: Tooltip("낮이 시작되고 갈매기가 우는 시간(초)")]
    [field: SerializeField, Min(0f)] public float MorningLength { get; private set; } = 45f;
    [field: Tooltip("갈매기와 부엉이가 다시 울기까지 걸리는 최소, 최대 시간(초)")]
    [field: SerializeField] public Vector2 BirdInterval { get; private set; } = new(12f, 25f);
    [field: Tooltip("노을이 질 때 까마귀가 울 확률")]
    [field: SerializeField, Range(0f, 1f)] public float CrowChance { get; private set; } = 0.3f;

    //낮의 색은 씬에 설정된 값을 그대로 쓴다
    [field: Header("밤")]
    [field: SerializeField] public Color NightSun { get; private set; } = new(0.42f, 0.55f, 0.95f);
    [field: SerializeField, Min(0f)] public float NightSunIntensity { get; private set; } = 0.35f;
    [field: SerializeField] public Color NightAmbient { get; private set; } = new(0.16f, 0.2f, 0.36f);
    [field: SerializeField] public Color NightFog { get; private set; } = new(0.07f, 0.12f, 0.24f);

    [field: Header("노을")]
    [field: SerializeField] public Color DuskSun { get; private set; } = new(1f, 0.6f, 0.38f);
    [field: SerializeField] public Color DuskFog { get; private set; } = new(0.95f, 0.62f, 0.5f);
    [field: SerializeField, Range(0f, 1f)] public float DuskStrength { get; private set; } = 0.6f;
}
