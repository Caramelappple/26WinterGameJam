using UnityEngine;

[CreateAssetMenu(fileName = "Ship", menuName = "SO/World/Ship", order = 4)]
public sealed class ShipSO : ScriptableObject
{
    [field: SerializeField] public Ship Prefab { get; private set; }
    [field: SerializeField] public int Bounty { get; private set; } = 6;

    [field: Header("이동")]
    [field: SerializeField] public float MoveSpeed { get; private set; } = 2f;
    [field: Tooltip("정박 지점에서 이만큼 더 먼 바다에 나타난다")]
    [field: SerializeField] public float SpawnDistance { get; private set; } = 6f;
    [field: Tooltip("해안에서 이만큼 떨어져 멈춘다")]
    [field: SerializeField] public float AnchorDistance { get; private set; } = 1.2f;
    [field: Tooltip("진입 방향에서 좌우로 벌어지는 각도")]
    [field: SerializeField] public float AngleSpread { get; private set; } = 25f;

    [field: Header("포격")]
    [field: SerializeField] public float MinFirstDelay { get; private set; } = 0.2f;
    [field: SerializeField] public float MaxFirstDelay { get; private set; } = 1.8f;
    [field: SerializeField] public float FireInterval { get; private set; } = 3.1f;
}
