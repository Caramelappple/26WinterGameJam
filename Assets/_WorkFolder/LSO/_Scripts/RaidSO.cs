using UnityEngine;

public enum RaidDirection
{
    North,
    East,
    South,
    West
}

[CreateAssetMenu(fileName = "Raid", menuName = "SO/World/Raid", order = 3)]
public sealed class RaidSO : ScriptableObject
{
    [field: SerializeField] public RaidDirection Direction { get; private set; }
    [field: SerializeField] public int ShipCount { get; private set; }
    [field: SerializeField] public float ShipHealth { get; private set; }
    [field: SerializeField] public float SpawnInterval { get; private set; }
    [field: SerializeField] public float ShotDamage { get; private set; }
}
