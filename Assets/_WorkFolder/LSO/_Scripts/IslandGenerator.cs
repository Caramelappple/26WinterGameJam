using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

//있는 섬은 그대로 두고 둘레에 칸 단위로 각진 새 땅을 만든다
public sealed class IslandGenerator
{
    private const int MaxAttempts = 30;
    private const int SeedStep = 7919;

    private const int Sea = -1;
    private const int Sand = 0;
    private const int Grass = 1;
    private const int Hill = 2;
    private const int Plateau = 3;
    private const int MaxStep = 2;

    private const float EdgeLimit = 10f;
    //칸 경계에서 두 높이가 섞이는 폭
    private const float BlendWidth = 0.62f;
    private const float EdgeWobble = 0.16f;
    private const float RockSlope = 0.75f;
    //옆 칸과 이만큼 벌어지면 발치까지 바위로 칠한다. 풀밭 해안(0.85)보다 크게
    private const float CliffDrop = 0.9f;
    private const float MinCellWeight = 0.02f;
    private const float RockHeight = 0.65f;
    private const float FootRadius = 0.35f;
    private const float FlatStep = 0.4f;

    //처음 섬이 쓰는 칸 높이와 같은 값
    private static readonly float[] Heights = { 0.2f, 0.6f, 1.2f, 1.9f, 2.7f, 3.5f, 4.2f };
    //육지에서 한 칸씩 멀어질 때의 바닥 높이
    private static readonly float[] Depths = { -0.25f, -0.7f, -1.3f };
    //모래, 풀밭, 언덕, 산 순서로 최소한 필요한 새 칸 수
    private static readonly int[] MinTiles = { 4, 10, 6, 4 };
    private static readonly Vector2Int[] Sides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    private readonly IslandShapeSO _shape;
    private readonly TerrainData _current;
    private readonly Vector3 _origin;
    private readonly IReadOnlyList<TerrainSO> _terrains;
    private readonly int _size;
    private readonly float _step;
    private readonly float[,] _old;
    private readonly float[,] _heights;
    private readonly float[,] _changes;
    private readonly float[,] _drops;

    private readonly int _cellCount;
    private readonly bool[,] _isOld;
    private readonly float[,] _oldCells;
    private readonly float[,] _cells;
    private readonly float[,] _coast;
    private readonly int[,] _levels;
    private readonly List<(Vector2 center, float radius)> _lobes = new();
    private readonly List<Vector2Int> _land = new();
    private readonly List<Vector3> _newLand = new();

    private Random _random;
    private Vector2 _offset;

    public IReadOnlyList<Vector3> NewLand => _newLand;
    public int[] TileCounts { get; } = new int[MinTiles.Length];

    public IslandGenerator(IslandShapeSO shape, TerrainData current, Vector3 origin, IReadOnlyList<TerrainSO> terrains)
    {
        _shape = shape;
        _current = current;
        _origin = origin;
        _terrains = terrains;
        _size = current.heightmapResolution;
        _step = current.size.x / (_size - 1);
        _old = current.GetHeights(0, 0, _size, _size);
        _heights = new float[_size, _size];
        _changes = new float[_size, _size];
        _drops = new float[_size, _size];

        _cellCount = Mathf.RoundToInt(current.size.x);
        _isOld = new bool[_cellCount, _cellCount];
        _oldCells = new float[_cellCount, _cellCount];
        _cells = new float[_cellCount, _cellCount];
        _coast = new float[_cellCount, _cellCount];
        _levels = new int[_cellCount, _cellCount];
        ReadIsland();
    }

    private void ReadIsland()
    {
        foreach (Vector2Int point in Grid(_size))
            _old[point.y, point.x] = _old[point.y, point.x] * _current.size.y + _origin.y;

        foreach (Vector2Int cell in Grid(_cellCount))
        {
            float height = Read(_old, GetCenter(cell));
            _oldCells[cell.y, cell.x] = height;
            _isOld[cell.y, cell.x] = height > 0f;
        }
    }

    public TerrainData Create(int seed)
    {
        for (int i = 0; i < MaxAttempts; i++)
        {
            if (TryShape(seed + i * SeedStep)) break;
        }

        return Bake();
    }

    //지을 땅이 모자라면 false
    public bool TryShape(int seed)
    {
        _random = new Random(seed);
        _offset = new Vector2(Range(0f, 5000f), Range(0f, 5000f));

        ShapeCoast();
        FindLand();
        if (_land.Count == 0) return false;

        StackLand();
        AddMountains();
        AddBoulders();
        LimitSteps();
        SetCells();
        SetHeights();
        return CountTiles();
    }

    private void ShapeCoast()
    {
        _lobes.Clear();
        _lobes.Add((Vector2.zero, _shape.Radius * 0.55f));

        float turn = Range(0f, 360f);
        for (int i = 0; i < _shape.Lobes; i++)
        {
            float angle = turn + (i + Range(-0.3f, 0.3f)) * 360f / _shape.Lobes;
            float radius = _shape.Radius * Range(0.42f, 0.58f);
            _lobes.Add((Turn(angle) * (_shape.Radius - radius), radius));
        }

        foreach (Vector2Int cell in Grid(_cellCount))
        {
            Vector2 position = GetCenter(cell);
            Vector2 warp = new(Fbm(position, 0.22f, 1) - 0.5f, Fbm(position, 0.22f, 2) - 0.5f);
            Vector2 bent = position + warp * (_shape.Roughness * 2f);

            float coast = float.MinValue;
            foreach ((Vector2 center, float radius) in _lobes)
                coast = Mathf.Max(coast, radius - Vector2.Distance(bent, center));

            coast += (Fbm(position, 0.7f, 3) - 0.5f) * _shape.Roughness;
            _coast[cell.y, cell.x] = Mathf.Min(coast, EdgeLimit - Mathf.Max(Mathf.Abs(position.x), Mathf.Abs(position.y)));
        }
    }

    //원래 섬에서 이어진 칸만 땅이 된다
    private void FindLand()
    {
        _land.Clear();
        Stack<Vector2Int> open = new();
        foreach (Vector2Int cell in Grid(_cellCount))
        {
            _levels[cell.y, cell.x] = _isOld[cell.y, cell.x] ? GetLevel(_oldCells[cell.y, cell.x]) : Sea;
            if (_isOld[cell.y, cell.x]) open.Push(cell);
        }

        while (open.Count > 0)
        {
            Vector2Int cell = open.Pop();
            foreach (Vector2Int side in Sides)
            {
                Vector2Int next = cell + side;
                if (!IsInside(next) || _levels[next.y, next.x] != Sea || _coast[next.y, next.x] <= 0f) continue;

                _levels[next.y, next.x] = Sand;
                _land.Add(next);
                open.Push(next);
            }
        }
    }

    private void StackLand()
    {
        List<float> altitudes = new();
        foreach (Vector2Int cell in _land)
            altitudes.Add(GetAltitude(cell));

        altitudes.Sort();
        float hill = altitudes[(int)((altitudes.Count - 1) * (1f - _shape.HillRatio))];
        float plateau = altitudes[(int)((altitudes.Count - 1) * (1f - _shape.PlateauRatio))];

        foreach (Vector2Int cell in _land)
        {
            float beach = Mathf.InverseLerp(0.3f, 0.7f, Fbm(GetCenter(cell), 0.25f, 6));
            if (_coast[cell.y, cell.x] < Mathf.Lerp(_shape.BeachWidth.x, _shape.BeachWidth.y, beach)) continue;

            float altitude = GetAltitude(cell);
            _levels[cell.y, cell.x] = altitude > plateau ? Plateau : altitude > hill ? Hill : Grass;
        }
    }

    //안쪽으로 갈수록 높아진다
    private float GetAltitude(Vector2Int cell)
    {
        Vector2 position = GetCenter(cell);
        return Noise(position, 0.17f, 4) + Noise(position, 0.45f, 10) * 0.25f + Mathf.Min(_coast[cell.y, cell.x], 3f) * 0.06f;
    }

    //꼭대기에서 계단처럼 내려오는 바위산
    private void AddMountains()
    {
        int count = _random.Next(_shape.Mountains.x, _shape.Mountains.y + 1);
        List<(Vector2 center, float radius)> placed = new();

        for (int i = 0; i < count; i++)
        {
            float radius = Range(_shape.MountainRadius);
            int peak = GetLevel(Heights[Grass] + Range(_shape.MountainHeight));
            if (!TryFindSpot(radius, placed, out Vector2 center)) continue;

            placed.Add((center, radius));
            foreach (Vector2Int cell in _land)
            {
                Vector2 position = GetCenter(cell);
                float far = Vector2.Distance(position, center) / radius + (Noise(position, 0.9f, 9) - 0.5f) * 0.7f;
                if (far > 1f) continue;

                int level = Mathf.RoundToInt(Mathf.Lerp(peak, Hill, far));
                _levels[cell.y, cell.x] = Mathf.Max(_levels[cell.y, cell.x], level);
            }
        }
    }

    private bool TryFindSpot(float radius, List<(Vector2 center, float radius)> placed, out Vector2 center)
    {
        center = default;
        for (int i = 0; i < 60; i++)
        {
            Vector2Int cell = _land[_random.Next(_land.Count)];
            if (_coast[cell.y, cell.x] < 1f) continue;

            Vector2 spot = GetCenter(cell);
            center = spot;
            if (!placed.Exists(other => Vector2.Distance(spot, other.center) < radius + other.radius)) return true;
        }

        return false;
    }

    //홀로 솟은 칸
    private void AddBoulders()
    {
        for (int i = 0; i < _shape.Boulders; i++)
        {
            Vector2Int cell = _land[_random.Next(_land.Count)];
            int level = _levels[cell.y, cell.x] + _random.Next(1, MaxStep + 1);
            _levels[cell.y, cell.x] = Mathf.Min(level, Heights.Length - 1);
        }
    }

    //옆 칸과 너무 벌어지면 칸이 평평하지 않아 건물을 못 짓는다
    private void LimitSteps()
    {
        bool isChanged = true;
        while (isChanged)
        {
            isChanged = false;
            foreach (Vector2Int cell in _land)
            {
                foreach (Vector2Int side in Sides)
                {
                    Vector2Int next = cell + side;
                    int level = _levels[next.y, next.x];
                    if (level == Sea) continue;

                    //원래 섬 옆은 한 단만 높여서 있던 건물이 묻히지 않게
                    int limit = level + (_isOld[next.y, next.x] ? 1 : MaxStep);
                    if (_levels[cell.y, cell.x] <= limit) continue;

                    _levels[cell.y, cell.x] = limit;
                    isChanged = true;
                }
            }
        }
    }

    private void SetCells()
    {
        foreach (Vector2Int cell in Grid(_cellCount))
        {
            int level = _levels[cell.y, cell.x];
            float height = _oldCells[cell.y, cell.x];
            if (level == Sea)
                height = Mathf.Max(height, GetDepth(cell));
            else if (!_isOld[cell.y, cell.x])
                height = Heights[level];

            _cells[cell.y, cell.x] = height;
        }
    }

    private float GetDepth(Vector2Int cell)
    {
        for (int ring = 1; ring < Depths.Length; ring++)
        {
            for (int z = -ring; z <= ring; z++)
            {
                for (int x = -ring; x <= ring; x++)
                {
                    Vector2Int next = cell + new Vector2Int(x, z);
                    if (Mathf.Abs(x) + Mathf.Abs(z) <= ring && IsInside(next) && _levels[next.y, next.x] != Sea) return Depths[ring - 1];
                }
            }
        }

        return Depths[^1];
    }

    private void SetHeights()
    {
        _newLand.Clear();
        foreach (Vector2Int point in Grid(_size))
        {
            Vector2 position = GetPosition(point);
            float height = Blend(position, out float change, out float drop);
            float old = _old[point.y, point.x];
            //바뀐 칸에서 멀어지면 원래 땅 그대로
            height = Mathf.Lerp(old, Mathf.Max(old, height), change * 4f);
            _heights[point.y, point.x] = height;
            _changes[point.y, point.x] = change;
            _drops[point.y, point.x] = drop;

            if (height > 0f && old <= 0f)
                _newLand.Add(new Vector3(position.x, height, position.y));
        }
    }

    //칸 안은 평평하고 경계에서만 옆 칸과 섞인다
    private float Blend(Vector2 position, out float change, out float drop)
    {
        Vector2 wobble = new(GetWobble(position, 11) - 0.5f, GetWobble(position, 12) - 0.5f);
        Vector2 local = position + wobble * EdgeWobble - new Vector2(_origin.x + 0.5f, _origin.z + 0.5f);
        Vector2Int corner = Vector2Int.FloorToInt(local);
        float right = Ease(local.x - corner.x);
        float top = Ease(local.y - corner.y);

        float height = 0f;
        change = 0f;
        drop = 0f;
        for (int z = 0; z <= 1; z++)
        {
            for (int x = 0; x <= 1; x++)
            {
                int cellX = Mathf.Clamp(corner.x + x, 0, _cellCount - 1);
                int cellZ = Mathf.Clamp(corner.y + z, 0, _cellCount - 1);
                float weight = (x == 0 ? 1f - right : right) * (z == 0 ? 1f - top : top);
                height += _cells[cellZ, cellX] * weight;
                if (_cells[cellZ, cellX] > _oldCells[cellZ, cellX])
                    change += weight;

                //대각선 칸은 빼고 맞닿은 칸끼리만 잰다
                if (weight < MinCellWeight) continue;
                if (x == 0 && right * (z == 0 ? 1f - top : top) >= MinCellWeight)
                    drop = Mathf.Max(drop, GetDrop(cellX, cellZ, cellX + 1, cellZ));
                if (z == 0 && top * (x == 0 ? 1f - right : right) >= MinCellWeight)
                    drop = Mathf.Max(drop, GetDrop(cellX, cellZ, cellX, cellZ + 1));
            }
        }

        return height;
    }

    //시드와 상관없이 같아야 단계를 넘겨도 앞서 만든 경계와 어긋나지 않는다
    private static float GetWobble(Vector2 position, int channel)
        => Mathf.PerlinNoise(position.x * 1.1f + channel * 131f, position.y * 1.1f + channel * 57f);

    private float GetDrop(int x, int z, int nextX, int nextZ)
    {
        nextX = Mathf.Min(nextX, _cellCount - 1);
        nextZ = Mathf.Min(nextZ, _cellCount - 1);
        return Mathf.Abs(_cells[z, x] - _cells[nextZ, nextX]);
    }

    private static float Ease(float ratio) => Mathf.SmoothStep(0f, 1f, (ratio - 0.5f) / BlendWidth + 0.5f);

    private bool CountTiles()
    {
        System.Array.Clear(TileCounts, 0, TileCounts.Length);
        foreach (Vector2Int cell in _land)
        {
            Vector2 center = GetCenter(cell);
            float height = Read(_heights, center);
            if (GetFootStep(center, height) <= FlatStep)
                TileCounts[GetLayer(height)]++;
        }

        for (int i = 0; i < MinTiles.Length; i++)
        {
            if (TileCounts[i] < MinTiles[i]) return false;
        }

        return true;
    }

    private float GetFootStep(Vector2 center, float height)
    {
        float min = height;
        float max = height;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                float side = Read(_heights, center + new Vector2(x, z) * FootRadius);
                min = Mathf.Min(min, side);
                max = Mathf.Max(max, side);
            }
        }

        return max - min;
    }

    private TerrainData Bake()
    {
        TerrainData data = new()
        {
            name = "Expanded Island",
            heightmapResolution = _size,
            alphamapResolution = _current.alphamapResolution,
            baseMapResolution = _current.baseMapResolution,
            terrainLayers = _current.terrainLayers
        };
        data.size = _current.size;

        float[,] heights = new float[_size, _size];
        foreach (Vector2Int point in Grid(_size))
            heights[point.y, point.x] = (_heights[point.y, point.x] - _origin.y) / data.size.y;

        data.SetHeights(0, 0, heights);
        data.SetAlphamaps(0, 0, Paint(data.alphamapResolution, data.alphamapLayers));
        return data;
    }

    private float[,,] Paint(int resolution, int layers)
    {
        float[,,] weights = _current.GetAlphamaps(0, 0, resolution, resolution);
        float[,,] painted = (float[,,])weights.Clone();
        float scale = (_size - 1f) / (resolution - 1f);

        foreach (Vector2Int pixel in Grid(resolution))
        {
            Vector2Int point = Vector2Int.RoundToInt((Vector2)pixel * scale);
            if (_changes[point.y, point.x] <= 0f) continue;

            int layer = IsRock(point) ? layers - 1 : GetLayer(_heights[point.y, point.x]);
            for (int i = 0; i < layers; i++)
                painted[pixel.y, pixel.x, i] = i == layer ? 1f : 0f;
        }

        //새로 칠한 곳만 옆과 섞어 경계의 계단을 없앤다
        foreach (Vector2Int pixel in Grid(resolution))
        {
            Vector2Int point = Vector2Int.RoundToInt((Vector2)pixel * scale);
            if (_changes[point.y, point.x] <= 0f) continue;

            for (int i = 0; i < layers; i++)
                weights[pixel.y, pixel.x, i] = GetAverage(painted, pixel, i, resolution);
        }

        return weights;
    }

    private bool IsRock(Vector2Int point)
    {
        if (GetSlope(point) <= RockSlope) return false;

        return _heights[point.y, point.x] > RockHeight || _drops[point.y, point.x] > CliffDrop;
    }

    private static float GetAverage(float[,,] map, Vector2Int pixel, int layer, int resolution)
    {
        float total = 0f;
        for (int z = -1; z <= 1; z++)
        {
            for (int x = -1; x <= 1; x++)
                total += map[Mathf.Clamp(pixel.y + z, 0, resolution - 1), Mathf.Clamp(pixel.x + x, 0, resolution - 1), layer];
        }

        return total / 9f;
    }

    private int GetLayer(float height)
    {
        int layer = 0;
        for (int i = 0; i < _terrains.Count; i++)
        {
            if (height >= _terrains[i].MinHeight)
                layer = i;
        }

        return layer;
    }

    //가장 가까운 칸 높이
    private static int GetLevel(float height)
    {
        int level = 0;
        for (int i = 1; i < Heights.Length; i++)
        {
            if (Mathf.Abs(Heights[i] - height) < Mathf.Abs(Heights[level] - height))
                level = i;
        }

        return level;
    }

    private float GetSlope(Vector2Int point)
    {
        int x = Mathf.Clamp(point.x, 1, _size - 2);
        int z = Mathf.Clamp(point.y, 1, _size - 2);
        float slopeX = _heights[z, x + 1] - _heights[z, x - 1];
        float slopeZ = _heights[z + 1, x] - _heights[z - 1, x];
        return new Vector2(slopeX, slopeZ).magnitude / (_step * 2f);
    }

    private static IEnumerable<Vector2Int> Grid(int size)
    {
        for (int z = 0; z < size; z++)
        {
            for (int x = 0; x < size; x++)
                yield return new Vector2Int(x, z);
        }
    }

    private bool IsInside(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < _cellCount && cell.y < _cellCount;

    private Vector2 GetCenter(Vector2Int cell) => new(_origin.x + cell.x + 0.5f, _origin.z + cell.y + 0.5f);

    private Vector2 GetPosition(Vector2Int point) => new(_origin.x + point.x * _step, _origin.z + point.y * _step);

    private float Read(float[,] map, Vector2 position)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt((position.x - _origin.x) / _step), 0, _size - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt((position.y - _origin.z) / _step), 0, _size - 1);
        return map[z, x];
    }

    private float Range(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());

    private float Range(Vector2 range) => Range(range.x, range.y);

    private static Vector2 Turn(float angle) => new(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

    private float Noise(Vector2 position, float scale, int channel)
        => Mathf.PerlinNoise(position.x * scale + _offset.x + channel * 131f, position.y * scale + _offset.y + channel * 57f);

    private float Fbm(Vector2 position, float scale, int channel)
        => Noise(position, scale, channel) * 0.57f
            + Noise(position, scale * 2.1f, channel + 20) * 0.29f
            + Noise(position, scale * 4.3f, channel + 40) * 0.14f;
}
