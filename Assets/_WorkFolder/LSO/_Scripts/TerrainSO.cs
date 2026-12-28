using UnityEngine;

[CreateAssetMenu(fileName = "Terrain", menuName = "SO/World/Terrain", order = 0)]
public sealed class TerrainSO : ScriptableObject
{
    [field: SerializeField] public string TerrainName { get; private set; }
    [field: Tooltip("수면에서 이 높이 이상이면 이 지형이 된다")]
    [field: SerializeField] public float MinHeight { get; private set; }
    [field: Tooltip("이 지형에 지은 포탑의 사거리에 더한다")]
    [field: SerializeField] public float RangeBonus { get; private set; }
}
