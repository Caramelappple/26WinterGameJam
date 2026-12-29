using UnityEngine;

[CreateAssetMenu(fileName = "Ship", menuName = "SO/World/Ship", order = 4)]
public sealed class ShipSO : ScriptableObject
{
    [field: SerializeField] public Ship Prefab { get; private set; }
    [field: SerializeField] public int Bounty { get; private set; } = 6;
    [field: Tooltip("HUD에서 수를 셀 때 붙이는 말")]
    [field: SerializeField] public string Unit { get; private set; } = "척";

    [field: Header("능력치")]
    [field: SerializeField] public float Health { get; private set; } = 30f;
    [field: SerializeField] public float Damage { get; private set; } = 1f;
    [field: Tooltip("포탄이 등대에 맞을 확률")]
    [field: SerializeField, Range(0f, 1f)] public float Accuracy { get; private set; } = 1f;
    [field: Tooltip("날아온 포탄을 투명해져 피할 확률")]
    [field: SerializeField, Range(0f, 1f)] public float DodgeChance { get; private set; }

    [field: Header("이동")]
    [field: SerializeField] public float MoveSpeed { get; private set; } = 2f;
    [field: Tooltip("정박 지점에서 이만큼 더 먼 바다에 나타난다")]
    [field: SerializeField] public float SpawnDistance { get; private set; } = 6f;
    [field: Tooltip("진입선의 가장 먼 땅에서 이만큼 떨어져 멈춘다")]
    [field: SerializeField] public float AnchorDistance { get; private set; } = 1f;
    [field: Tooltip("배 중심에서 옆(x)과 뱃머리(y)까지의 거리. 이만큼 땅과 떨어져 멈춘다")]
    [field: SerializeField] public Vector2 HalfSize { get; private set; } = new(0.3f, 0.6f);
    [field: Tooltip("진입 방향에서 좌우로 벌어지는 최대 각도")]
    [field: SerializeField] public float AngleSpread { get; private set; } = 25f;

    [field: Header("공격")]
    [field: Tooltip("정박 지점까지 이만큼 남으면 다가가면서 공격을 시작한다")]
    [field: SerializeField, Min(0f)] public float FireLead { get; private set; }
    [field: SerializeField] public float MinFirstDelay { get; private set; } = 0.2f;
    [field: SerializeField] public float MaxFirstDelay { get; private set; } = 1.5f;
    [field: SerializeField] public float FireInterval { get; private set; } = 1.5f;
}
