using UnityEngine;

[CreateAssetMenu(fileName = "Stage", menuName = "SO/World/Stage", order = 4)]
public sealed class StageSO : ScriptableObject
{
    [field: Tooltip("이 스테이지에서 섬에 붙는 땅. 비우면 넓어지지 않는다")]
    [field: SerializeField] public IslandShapeSO Shape { get; private set; }
    [field: SerializeField] public RaidSO[] Raids { get; private set; }
}
