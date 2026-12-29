using UnityEngine;

[CreateAssetMenu(fileName = "Island Shape", menuName = "SO/World/Island Shape", order = 5)]
public sealed class IslandShapeSO : ScriptableObject
{
    [field: Tooltip("0이면 판마다 다른 땅이 붙는다")]
    [field: SerializeField] public int Seed { get; private set; }

    [field: Header("해안")]
    [field: SerializeField, Range(5f, 13f)] public float Radius { get; private set; } = 7f;
    [field: Tooltip("섬을 이루는 덩어리 수. 많을수록 만과 곶이 늘어난다")]
    [field: SerializeField, Range(1, 6)] public int Lobes { get; private set; } = 3;
    [field: SerializeField, Range(0f, 4f)] public float Roughness { get; private set; } = 2f;
    [field: SerializeField] public Vector2 BeachWidth { get; private set; } = new(0.4f, 2.2f);

    [field: Header("고도")]
    [field: Tooltip("새 땅에서 언덕 이상인 땅의 비율")]
    [field: SerializeField, Range(0f, 0.8f)] public float HillRatio { get; private set; } = 0.35f;
    [field: Tooltip("새 땅에서 고원인 땅의 비율")]
    [field: SerializeField, Range(0f, 0.5f)] public float PlateauRatio { get; private set; } = 0.12f;

    [field: Header("바위")]
    [field: SerializeField] public Vector2Int Mountains { get; private set; } = new(3, 4);
    [field: Tooltip("바위산 반지름 (칸)")]
    [field: SerializeField] public Vector2 MountainRadius { get; private set; } = new(0.9f, 1.6f);
    [field: SerializeField] public Vector2 MountainHeight { get; private set; } = new(1.2f, 2.4f);
    [field: Tooltip("홀로 솟은 칸 수")]
    [field: SerializeField] public int Boulders { get; private set; } = 12;
}
