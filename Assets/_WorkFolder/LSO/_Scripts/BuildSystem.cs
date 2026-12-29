using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public enum BuildResult
{
    Success,
    Occupied,
    TooSteep,
    WrongTerrain,
    NotEnoughCoins,
    InBattle
}

[RequireComponent(typeof(Economy))]
public sealed class BuildSystem : MonoBehaviour
{
    //새 섬을 본 뒤에 무너지게
    private const float DemolishDelay = 1.2f;

    public event Action<Building> OnBuilt;
    public event Action<Building> OnRemoved;

    private Economy _economy;

    public bool IsLocked { get; set; }

    private void Awake() => _economy = GetComponent<Economy>();

    public BuildResult Check(IslandTile tile, BuildingSO source)
    {
        if (tile.IsOccupied || tile.IsReserved) return BuildResult.Occupied;
        if (source.IsTooSteep(tile.Slope)) return BuildResult.TooSteep;

        return source.CanStandOn(tile.Terrain) ? BuildResult.Success : BuildResult.WrongTerrain;
    }

    // Check는 격자 색칠에도 쓰여서 코인 검사는 여기서 따로 한다
    public BuildResult Evaluate(IslandTile tile, BuildingSO source)
    {
        if (IsLocked) return BuildResult.InBattle;

        BuildResult result = Check(tile, source);
        if (result != BuildResult.Success) return result;

        return _economy.Coins < source.Cost ? BuildResult.NotEnoughCoins : result;
    }

    public BuildResult TryBuild(IslandTile tile, BuildingSO source, Quaternion rotation)
    {
        BuildResult result = Evaluate(tile, source);
        if (result != BuildResult.Success) return result;

        _economy.Pay(source.Cost);
        Place(tile, source, rotation, source.Cost);
        return BuildResult.Success;
    }

    //섬이 넓어져 지형이 안 맞게 된 건물은 철거하고 전액 돌려준다
    public void Restore(IslandTile tile, BuildingSO source, Quaternion rotation, int price)
    {
        if (source.CanStandOn(tile.Terrain))
            Place(tile, source, rotation, price);
        else
            Demolish(tile, source, rotation, price).Forget();
    }

    //무너지는 동안은 칸을 막고, 다 무너지면 돌려준다
    private async UniTaskVoid Demolish(IslandTile tile, BuildingSO source, Quaternion rotation, int price)
    {
        tile.Reserve();
        Building ruin = Instantiate(source.Prefab, tile.Position, rotation, transform);
        foreach (Collider body in ruin.GetComponentsInChildren<Collider>())
            body.enabled = false;

        await UniTask.Delay(TimeSpan.FromSeconds(DemolishDelay), cancellationToken: destroyCancellationToken);
        await Collapse.Play(ruin.gameObject, destroyCancellationToken);

        tile.Release();
        _economy.Earn(price);
    }

    private void Place(IslandTile tile, BuildingSO source, Quaternion rotation, int price)
    {
        Building building = Instantiate(source.Prefab, tile.Position, rotation, transform);
        building.Initialize(source, tile, price);
        tile.SetBuilding(building);
        OnBuilt?.Invoke(building);
    }

    public bool TryRemove(IslandTile tile)
    {
        if (IsLocked || !tile.IsOccupied) return false;

        Building building = tile.Building;
        tile.ClearBuilding();
        OnRemoved?.Invoke(building);
        Destroy(building.gameObject);
        return true;
    }
}
