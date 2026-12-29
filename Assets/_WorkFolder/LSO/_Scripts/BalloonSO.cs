using UnityEngine;

[CreateAssetMenu(fileName = "Balloon", menuName = "SO/World/Balloon", order = 5)]
public sealed class BalloonSO : ScriptableObject
{
    [field: SerializeField] public Balloon Prefab { get; private set; }
    [field: SerializeField] public int Bounty { get; private set; } = 8;

    [field: Header("능력치")]
    [field: SerializeField] public float Health { get; private set; } = 180f;
    [field: Tooltip("고공에 있을 때 포탄에 맞을 확률")]
    [field: SerializeField, Range(0f, 1f)] public float HighHitChance { get; private set; } = 0.1f;

    [field: Header("이동")]
    [field: Tooltip("나타나서 자리를 잡을 때까지 걸리는 시간")]
    [field: SerializeField] public float EnterTime { get; private set; } = 2.5f;
    [field: SerializeField] public float HighSpeed { get; private set; } = 1.5f;
    [field: SerializeField] public float LowSpeed { get; private set; } = 0.7f;
    [field: Tooltip("수면에서 잰 높이")]
    [field: SerializeField] public float HighHeight { get; private set; } = 6f;
    [field: Tooltip("수면에서 잰 높이. 등대 꼭대기보다 높아야 한다")]
    [field: SerializeField] public float LowHeight { get; private set; } = 4f;
    [field: Tooltip("등대에서 이 거리 안에 들어오면 내려온다")]
    [field: SerializeField] public float DescendDistance { get; private set; } = 4f;
    [field: Tooltip("해안에서 이만큼 먼 바다에 나타난다")]
    [field: SerializeField] public float SpawnDistance { get; private set; } = 4f;
    [field: Tooltip("진입 방향에서 좌우로 벌어지는 각도")]
    [field: SerializeField] public float AngleSpread { get; private set; } = 25f;

    [field: Header("폭탄")]
    [field: SerializeField] public float Damage { get; private set; } = 4f;
    [field: Tooltip("등대 위에서 격추됐을 때 주는 피해")]
    [field: SerializeField] public float LastDamage { get; private set; } = 2f;
    [field: SerializeField] public float FirstDelay { get; private set; } = 1f;
    [field: SerializeField] public float DropInterval { get; private set; } = 4f;
}
