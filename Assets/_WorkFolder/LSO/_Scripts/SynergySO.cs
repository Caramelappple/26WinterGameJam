using UnityEngine;

public enum SynergyStat
{
    Income,
    Range,
    Damage,
    Delay,
    FirstHit
}

[CreateAssetMenu(fileName = "Synergy", menuName = "SO/World/Synergy", order = 2)]
public sealed class SynergySO : ScriptableObject
{
    [field: SerializeField] public BuildingSO Giver { get; private set; }
    [field: SerializeField] public BuildingSO Receiver { get; private set; }
    [field: Tooltip("칸 단위 거리")]
    [field: SerializeField] public float Radius { get; private set; }

    [field: Header("조건")]
    [field: Tooltip("켜면 주는 건물 대신 모든 공격 시설")]
    [field: SerializeField] public bool AnyGiver { get; private set; }
    [field: Tooltip("켜면 받는 건물 대신 모든 공격 시설")]
    [field: SerializeField] public bool AnyReceiver { get; private set; }
    [field: Tooltip("받는 건물 하나에 연결할 수 있는 수")]
    [field: SerializeField] public int Limit { get; private set; } = 1;
    [field: Tooltip("켜면 주는 건물 건너편에 짝 건물이 일직선으로 있어야 한다")]
    [field: SerializeField] public bool NeedsPartner { get; private set; }
    [field: SerializeField] public BuildingSO Partner { get; private set; }

    [field: Header("효과")]
    [field: SerializeField] public SynergyStat Stat { get; private set; }
    [field: Tooltip("Delay는 비율이라 -0.3이면 발사 간격이 30% 줄어든다")]
    [field: SerializeField] public float Amount { get; private set; }

    [field: Header("표시")]
    [field: SerializeField] public string Label { get; private set; }
    [field: SerializeField] public Color Color { get; private set; } = Color.white;

    public string Title => $"{GetName(AnyGiver, Giver)} → {GetName(AnyReceiver, Receiver)}";

    public bool Gives(BuildingSO source) => AnyGiver ? source.IsAttacker : source == Giver;

    public bool Receives(BuildingSO source) => AnyReceiver ? source.IsAttacker : source == Receiver;

    public bool HasRange(BuildingSO source) => Gives(source) || source == Receiver;

    private static string GetName(bool isAny, BuildingSO source) => isAny ? "공격 시설" : source.BuildingName;
}
