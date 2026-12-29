using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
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
    private const float PunchScale = 0.3f;
    private const float PunchTime = 0.4f;

    [SerializeField] private Material debrisMaterial;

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

        return _economy.Coins < _economy.GetPrice(source) ? BuildResult.NotEnoughCoins : result;
    }

    public BuildResult TryBuild(IslandTile tile, BuildingSO source, Quaternion rotation)
    {
        BuildResult result = Evaluate(tile, source);
        if (result != BuildResult.Success) return result;

        int price = _economy.GetPrice(source);
        _economy.Pay(price);
        int previousLinks = _economy.Links.Count;
        Building building = Place(tile, source, rotation, price);
        Sfx.Play(SfxId.Build);
        if (_economy.Links.Count > previousLinks)
            Sfx.Play(SfxId.Synergy);

        building.transform.DOPunchScale(Vector3.one * PunchScale, PunchTime, 6, 0.5f).SetLink(building.gameObject);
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
        DisableColliders(ruin);

        await UniTask.Delay(TimeSpan.FromSeconds(DemolishDelay), cancellationToken: destroyCancellationToken);
        await Collapse.Play(ruin.gameObject, source.DebrisColors, debrisMaterial, destroyCancellationToken);

        tile.Release();
        if (price > 0) Sfx.Play(SfxId.Coin);
        _economy.Earn(price);
    }

    private Building Place(IslandTile tile, BuildingSO source, Quaternion rotation, int price)
    {
        Building building = Instantiate(source.Prefab, tile.Position, rotation, transform);
        building.Initialize(source, tile, price);
        tile.SetBuilding(building);
        OnBuilt?.Invoke(building);
        return building;
    }

    public bool TryRemove(IslandTile tile)
    {
        if (IsLocked || !tile.IsOccupied) return false;

        Building building = tile.Building;
        tile.ClearBuilding();
        OnRemoved?.Invoke(building);
        DisableColliders(building);
        Collapse.Fall(building.gameObject, building.Source.DebrisColors, debrisMaterial, destroyCancellationToken).Forget();
        return true;
    }

    private static void DisableColliders(Building building)
    {
        foreach (Collider body in building.GetComponentsInChildren<Collider>())
            body.enabled = false;
    }
}
