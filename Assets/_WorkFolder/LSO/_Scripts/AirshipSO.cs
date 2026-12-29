using UnityEngine;

[CreateAssetMenu(fileName = "Airship", menuName = "SO/World/Airship", order = 6)]
public sealed class AirshipSO : ScriptableObject
{
    [field: SerializeField] public Airship Prefab { get; private set; }
    [field: SerializeField] public int Bounty { get; private set; } = 30;

    [field: Header("능력치")]
    [field: SerializeField] public float Health { get; private set; } = 1350f;
    [field: Tooltip("등대에서 먼 외곽에 있을 때 포탄에 맞을 확률")]
    [field: SerializeField, Range(0f, 1f)] public float FarHitChance { get; private set; } = 0.1f;
    [field: Tooltip("멈출 자리에서 이 거리 안에 들어오면 빗나가지 않는다")]
    [field: SerializeField] public float NearDistance { get; private set; } = 4f;

    [field: Header("이동")]
    [field: SerializeField] public float Speed { get; private set; } = 0.6f;
    [field: Tooltip("수면에서 잰 높이. 등대 꼭대기보다 높아야 한다")]
    [field: SerializeField] public float Height { get; private set; } = 6.5f;
    [field: Tooltip("해안에서 이만큼 먼 바다에 나타난다")]
    [field: SerializeField] public float SpawnDistance { get; private set; } = 11f;

    [field: Header("터질 때 나오는 열기구")]
    [field: SerializeField] public BalloonSO Balloon { get; private set; }
    [field: SerializeField] public int BalloonCount { get; private set; } = 3;
    [field: Tooltip("터진 곳에서 퍼져 나가는 거리")]
    [field: SerializeField] public float ScatterDistance { get; private set; } = 1.8f;
}
