using UnityEngine;

public sealed class IslandTile
{
    public Vector2Int Cell { get; }
    public TerrainSO Terrain { get; }
    public Vector3 Position { get; }
    public float Slope { get; }
    public Building Building { get; private set; }
    public bool IsReserved { get; private set; }
    public Lighthouse Lighthouse { get; private set; }

    public bool IsOccupied => Building;

    public IslandTile(Vector2Int cell, TerrainSO terrain, Vector3 position, float slope)
    {
        Cell = cell;
        Terrain = terrain;
        Position = position;
        Slope = slope;
    }

    public void SetBuilding(Building building) => Building = building;

    public void ClearBuilding() => Building = null;

    public void Reserve() => IsReserved = true;

    public void SetLighthouse(Lighthouse lighthouse)
    {
        Lighthouse = lighthouse;
        Reserve();
    }

    public void Release() => IsReserved = false;
}
