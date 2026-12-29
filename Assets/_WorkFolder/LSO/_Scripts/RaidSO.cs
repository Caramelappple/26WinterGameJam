using UnityEngine;

public enum RaidDirection
{
    North,
    East,
    South,
    West
}

public enum RaidApproach
{
    // 정해진 한 방향
    Fixed,
    // 무작위로 고른 서로 다른 방향에 정해진 수씩
    Split,
    // 배마다 무작위 방향
    Free
}

[CreateAssetMenu(fileName = "Raid", menuName = "SO/World/Raid", order = 3)]
public sealed class RaidSO : ScriptableObject
{
    [field: SerializeField] public ShipSO Ship { get; private set; }
    [field: SerializeField] public float SpawnInterval { get; private set; } = 1.2f;
    [field: SerializeField] public RaidApproach Approach { get; private set; }

    [SerializeField] private RaidDirection direction;
    [Tooltip("Fixed와 Free에서 나오는 수")]
    [SerializeField] private int count = 1;
    [Tooltip("Split에서 방향별로 나오는 수. 최대 4칸")]
    [SerializeField] private int[] groups;

    [field: Header("열기구")]
    [field: SerializeField] public BalloonSO Balloon { get; private set; }
    [field: SerializeField] public int BalloonCount { get; private set; }
    [field: SerializeField] public float BalloonInterval { get; private set; } = 2f;

    [field: Header("비행선")]
    [field: Tooltip("비우면 나오지 않는다. 열기구와 같은 방향에서 온다")]
    [field: SerializeField] public AirshipSO Airship { get; private set; }

    [field: Header("안내")]
    [field: Tooltip("이 습격을 준비할 때 한 번 띄우는 안내")]
    [field: SerializeField] public string Notice { get; private set; }

    public RaidDirection Direction => direction;
    public int[] Groups => groups;
    public bool HasAir => BalloonCount > 0 || Airship;

    public int ShipCount
    {
        get
        {
            if (Approach != RaidApproach.Split) return count;

            int sum = 0;
            foreach (int group in groups)
                sum += group;

            return sum;
        }
    }
}
