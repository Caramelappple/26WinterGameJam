using System.Collections.Generic;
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

    private readonly List<int> _seeds = new();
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
        _seeds.Add(seed);
        TerrainData previous = _expanded;
        IslandGenerator generator = Generate(shape, seed);

        await lift.Rise(ground, _expanded, generator.NewLand, cameraRig, destroyCancellationToken);

        Destroy(previous);
        island.ReadGround();
        grass.Replant();
        cameraRig.Frame();
        lift.Release();
    }

    public void Write(SaveData data)
    {
        data.Stage = _index;
        data.Seeds.AddRange(_seeds);
    }

    //저장된 단계까지 솟는 연출 없이 다시 넓힌다
    public void Restore(int stage, IReadOnlyList<int> seeds)
    {
        while (_index < stage)
        {
            _index++;
            if (!Current.Shape) continue;

            int seed = seeds[_seeds.Count];
            _seeds.Add(seed);
            TerrainData previous = _expanded;
            Generate(Current.Shape, seed);
            ground.terrainData = _expanded;
            ground.GetComponent<TerrainCollider>().terrainData = _expanded;
            Destroy(previous);
            //있던 칸은 처음 읽은 높이를 쓰기 때문에 넓힐 때마다 읽는다
            island.ReadGround();
        }

        grass.Replant();
        cameraRig.Frame();
    }

    private IslandGenerator Generate(IslandShapeSO shape, int seed)
    {
        IslandGenerator generator = new(shape, ground.terrainData, ground.transform.position, island.Terrains);
        _expanded = generator.Create(seed);
        return generator;
    }
}
