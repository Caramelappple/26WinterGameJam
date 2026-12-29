using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Grid))]
public sealed class Island : MonoBehaviour
{
    private const float FootRadius = 0.35f;
    private const float RayMargin = 1f;

    [Tooltip("이 아래에 있는 콜라이더를 모두 땅으로 읽는다")]
    [SerializeField] private Transform ground;
    [SerializeField] private Transform water;
    [Tooltip("낮은 지형부터 순서대로 넣는다")]
    [SerializeField] private TerrainSO[] terrains;

    private readonly Dictionary<Vector2Int, IslandTile> _tiles = new();

    private Grid _grid;
    private Collider[] _colliders;
    private Bounds _bounds;

    public RectInt Area { get; private set; }
    public IReadOnlyList<TerrainSO> Terrains => terrains;
    public float WaterHeight => water.position.y;
    public IReadOnlyCollection<IslandTile> Tiles => _tiles.Values;

    private void Awake()
    {
        _grid = GetComponent<Grid>();
        _colliders = ground.GetComponentsInChildren<Collider>();
        ReadGround();
    }

    //원래 있던 칸은 건물이 쓰고 있어서 그대로 두고 새로 생긴 칸만 더한다
    public void ReadGround()
    {
        _bounds = _colliders[0].bounds;
        foreach (Collider part in _colliders)
            _bounds.Encapsulate(part.bounds);

        Vector2Int min = GetCell(_bounds.min);
        Area = new RectInt(min, GetCell(_bounds.max) - min + Vector2Int.one);
        CreateTiles();
    }

    public bool TryGetTile(Vector2Int cell, out IslandTile tile) => _tiles.TryGetValue(cell, out tile);

    public bool TryGetTile(Vector3 position, out IslandTile tile) => TryGetTile(GetCell(position), out tile);

    public bool IsLand(Vector3 position) => GetHeight(position) > WaterHeight;

    //바다 위면 수면 높이
    public float GetSurface(Vector3 position) => Mathf.Max(GetHeight(position), WaterHeight);

    private Vector2Int GetCell(Vector3 position) => (Vector2Int)_grid.WorldToCell(position);

    private void CreateTiles()
    {
        foreach (Vector2Int cell in Area.allPositionsWithin)
        {
            Vector3 center = _grid.GetCellCenterWorld((Vector3Int)cell);
            if (_tiles.ContainsKey(cell)) continue;

            center.y = GetHeight(center);
            if (center.y <= water.position.y) continue;

            _tiles.Add(cell, CreateTile(cell, center));
        }
    }

    private IslandTile CreateTile(Vector2Int cell, Vector3 center)
    {
        TerrainSO terrain = GetTerrain(center.y - water.position.y);
        float min = center.y;
        float max = center.y;

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                float height = GetHeight(center + new Vector3(x, 0f, z) * FootRadius);
                min = Mathf.Min(min, height);
                max = Mathf.Max(max, height);
            }
        }

        // 건물이 땅에 묻히지 않게 가장 높은 지점에 맞춘다
        center.y = max;
        return new IslandTile(cell, terrain, center, max - min);
    }

    // 땅이 없는 곳은 가장 낮은 높이로 본다
    private float GetHeight(Vector3 position)
    {
        float height = _bounds.min.y;
        position.y = _bounds.max.y + RayMargin;
        Ray ray = new(position, Vector3.down);

        foreach (Collider part in _colliders)
        {
            if (part.Raycast(ray, out RaycastHit hit, _bounds.size.y + RayMargin * 2f))
                height = Mathf.Max(height, hit.point.y);
        }

        return height;
    }

    private TerrainSO GetTerrain(float height)
    {
        TerrainSO highest = terrains[0];
        foreach (TerrainSO terrain in terrains)
        {
            if (height >= terrain.MinHeight)
                highest = terrain;
        }

        return highest;
    }
}
