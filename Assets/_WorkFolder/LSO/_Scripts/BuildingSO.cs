using System.Collections.Generic;
using UnityEngine;

public enum TargetPriority
{
    NearestLighthouse,
    LowestHealth,
    Farthest
}

[CreateAssetMenu(fileName = "Building", menuName = "SO/World/Building", order = 1)]
public sealed class BuildingSO : ScriptableObject
{
    [field: SerializeField] public string BuildingName { get; private set; }
    [field: SerializeField] public Building Prefab { get; private set; }
    [field: SerializeField] public Sprite Icon { get; private set; }
    [field: SerializeField, TextArea] public string Description { get; private set; }
    [field: Tooltip("무너질 때 흩어지는 파편 색")]
    [field: SerializeField] public Color[] DebrisColors { get; private set; }

    [field: Header("경제")]
    [field: SerializeField] public int Cost { get; private set; }
    [field: Tooltip("같은 건물을 지을 때마다 가격이 오르는 비율. 0이면 그대로")]
    [field: SerializeField, Min(0f)] public float CostGrowth { get; private set; }
    [field: SerializeField] public int Income { get; private set; }

    [field: Header("전투")]
    [field: Tooltip("0이면 공격하지 않는 건물")]
    [field: SerializeField] public float Range { get; private set; }
    [field: SerializeField] public float Damage { get; private set; }
    [field: SerializeField] public float Delay { get; private set; }
    [field: SerializeField] public TargetPriority Priority { get; private set; }
    [field: Tooltip("켜면 열기구와 비행선만 쏜다")]
    [field: SerializeField] public bool AirOnly { get; private set; }
    [field: Tooltip("0이면 광역 피해가 없다")]
    [field: SerializeField] public float SplashRadius { get; private set; }
    [field: SerializeField] public float SplashDamage { get; private set; }

    [Header("배치")]
    [SerializeField] private float maxSlope = 0.4f;
    [SerializeField] private List<TerrainSO> terrains = new();

    public bool IsAttacker => Range > 0f;

    public bool CanStandOn(TerrainSO terrain) => terrains.Contains(terrain);

    public bool IsTooSteep(float slope) => slope > maxSlope;
}
