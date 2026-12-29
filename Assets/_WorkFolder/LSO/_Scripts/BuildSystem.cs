using System;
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

        Building building = Instantiate(source.Prefab, tile.Position, rotation, transform);
        building.Initialize(source, tile, source.Cost);
        tile.SetBuilding(building);
        OnBuilt?.Invoke(building);
        return BuildResult.Success;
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
