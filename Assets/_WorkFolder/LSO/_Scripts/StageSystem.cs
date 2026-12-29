using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class StageSystem : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private Terrain ground;
    [SerializeField] private Island island;
    [SerializeField] private GrassField grass;
    [SerializeField] private CameraRig cameraRig;
    [SerializeField] private IslandLift lift;
    [SerializeField] private StageSO[] stages;

    private int _index;
    //넓힌 지형은 에셋이 아니라서 직접 지운다
    private TerrainData _expanded;

    public StageSO Current => stages[_index];
    public int Number => _index + 1;
    public bool HasNext => _index < stages.Length - 1;

    private void OnDestroy() => Destroy(_expanded);

    //지금 섬 둘레에 새 땅을 붙인다
    public async UniTask Expand()
    {
        _index++;
        IslandShapeSO shape = Current.Shape;
        if (!shape) return;

        int seed = shape.Seed != 0 ? shape.Seed : Random.Range(1, int.MaxValue / 2);
        IslandGenerator generator = new(shape, ground.terrainData, ground.transform.position, island.Terrains);
        TerrainData previous = _expanded;
        _expanded = generator.Create(seed);

        await lift.Rise(ground, _expanded, generator.NewLand, cameraRig, destroyCancellationToken);

        Destroy(previous);
        island.ReadGround();
        grass.Replant();
        cameraRig.Frame();
        lift.Release();
    }
}
