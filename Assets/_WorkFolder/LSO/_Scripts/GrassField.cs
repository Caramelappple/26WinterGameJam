using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class GrassField : MonoBehaviour
{
    private const int Seed = 1207;
    private const int BladesPerClump = 3;
    private const int GrassLayer = 1;
    private const int HillLayer = 2;
    // 지형 셰이더의 Layer Sharpness와 같은 값
    private const float LayerSharpness = 6f;
    private const float MinGreen = 0.7f;
    private const float MinNormalY = 0.87f;
    private const float ShoreMargin = 0.12f;
    private const float SwayMargin = 0.5f;
    // 이 거리 안에서 땅이 꺾이거나 풀밭이 끝나면 심지 않는다
    private const float EdgeMargin = 0.16f;
    private const float EdgeHeightStep = 0.09f;
    private const int EdgeSamples = 8;
    //이보다 작은 풀밭에는 심지 않는다
    private const int MinLawnPoints = 200;

    private static readonly int CellMapId = Shader.PropertyToID("_CellMap");
    private static readonly int AreaId = Shader.PropertyToID("_Area");
    private static readonly int GroundTintId = Shader.PropertyToID("_GroundTint");
    private static readonly string[] GroundProperties =
    {
        "_GroundSaturation", "_LowBrightness", "_HighBrightness", "_HighHeight"
    };

    [SerializeField] private Island island;
    [SerializeField] private BuildSystem buildSystem;
    [SerializeField] private Material material;

    [Header("모양")]
    [Tooltip("한 칸에 심는 풀 포기 수")]
    [SerializeField] private int clumpsPerCell = 130;
    [SerializeField] private Vector2 bladeHeight = new(0.06f, 0.11f);
    [SerializeField] private float bladeWidth = 0.045f;

    private readonly List<Vector3> _vertices = new();
    private readonly List<Vector2> _roots = new();
    private readonly List<Vector3> _blades = new();
    private readonly List<int> _triangles = new();

    private Terrain _terrain;
    private float[,,] _weights;
    private bool[,] _lawn;
    private Mesh _mesh;
    private Material _material;
    private Texture2D _cellMap;
    private Color32[] _colors;

    // 등대가 Start에서 칸을 예약하므로 한 프레임 뒤에 심는다
    private IEnumerator Start()
    {
        yield return null;

        _terrain = island.GetComponentInChildren<Terrain>();
        CreateMaterial();
        CreateMesh();
        Refresh();

        buildSystem.OnBuilt += HandleChanged;
        buildSystem.OnRemoved += HandleRemoved;
    }

    private void OnDestroy()
    {
        buildSystem.OnBuilt -= HandleChanged;
        buildSystem.OnRemoved -= HandleRemoved;
        Destroy(_mesh);
        Destroy(_material);
        Destroy(_cellMap);
    }

    //넓어진 땅까지 다시 심는다
    public void Replant()
    {
        _vertices.Clear();
        _roots.Clear();
        _blades.Clear();
        _triangles.Clear();
        Destroy(_mesh);
        CreateMesh();
        Refresh();
    }

    private void HandleChanged(Building building) => Refresh();

    // OnRemoved는 타일을 비운 뒤에 불린다
    private void HandleRemoved(Building building) => Refresh();

    private void CreateMaterial()
    {
        RectInt area = island.Area;
        _colors = new Color32[area.width * area.height];
        _cellMap = new Texture2D(area.width, area.height, TextureFormat.RGBA32, false, true)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        _material = new Material(material);
        _material.SetTexture(CellMapId, _cellMap);
        _material.SetVector(AreaId, new Vector4(area.x, area.y, area.width, area.height));

        Material ground = _terrain.materialTemplate;
        _material.SetColor(GroundTintId, ground.GetColor("_AlbedoColor"));
        foreach (string property in GroundProperties)
            _material.SetFloat(property, ground.GetFloat(property));

        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = _material;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void CreateMesh()
    {
        TerrainData data = _terrain.terrainData;
        _weights = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);

        FindLawn();

        // 매번 같은 모양으로 심는다
        System.Random random = new(Seed);
        foreach (IslandTile tile in island.Tiles)
        {
            for (int i = 0; i < clumpsPerCell; i++)
            {
                Vector2 position = tile.Cell + new Vector2(Next(random), Next(random));
                AddClump(position, random);
            }
        }

        _mesh = new Mesh { name = "Grass", indexFormat = IndexFormat.UInt32 };
        _mesh.SetVertices(_vertices);
        _mesh.SetUVs(0, _roots);
        _mesh.SetUVs(1, _blades);
        _mesh.SetTriangles(_triangles, 0);

        // 바람에 밀려나도 화면에서 잘리지 않게
        Bounds bounds = _mesh.bounds;
        bounds.Expand(SwayMargin);
        _mesh.bounds = bounds;
        GetComponent<MeshFilter>().sharedMesh = _mesh;
    }

    private void AddClump(Vector2 position, System.Random random)
    {
        TerrainData data = _terrain.terrainData;
        Vector3 local = new Vector3(position.x, 0f, position.y) - _terrain.transform.position;
        float u = local.x / data.size.x;
        float v = local.z / data.size.z;
        if (u < 0f || u > 1f || v < 0f || v > 1f) return;

        int x = Mathf.RoundToInt(u * (_weights.GetLength(1) - 1));
        int z = Mathf.RoundToInt(v * (_weights.GetLength(0) - 1));
        if (!_lawn[z, x]) return;

        float height = data.GetInterpolatedHeight(u, v) + _terrain.transform.position.y;
        if (IsNearEdge(position, height)) return;

        GetGreen(x, z, out _, out float hill);

        // 군데군데 길고 짧은 무리가 생기게
        float patch = Mathf.PerlinNoise(position.x * 0.7f, position.y * 0.7f);
        float size = Mathf.Lerp(bladeHeight.x, bladeHeight.y, patch);
        Vector3 root = new(position.x, height, position.y);

        for (int i = 0; i < BladesPerClump; i++)
            AddBlade(root, size * Mathf.Lerp(0.75f, 1.2f, Next(random)), hill, random);
    }

    // 바위 턱에도 풀 레이어가 칠해져 있어서, 비탈에 끊기지 않고 넓게 이어진 풀밭만 남긴다
    private void FindLawn()
    {
        int depth = _weights.GetLength(0);
        int width = _weights.GetLength(1);
        bool[,] visited = new bool[depth, width];
        _lawn = new bool[depth, width];
        Stack<Vector2Int> open = new();

        for (int z = 0; z < depth; z++)
        {
            for (int x = 0; x < width; x++)
            {
                List<Vector2Int> region = new();
                open.Push(new Vector2Int(x, z));

                while (open.Count > 0)
                {
                    Vector2Int point = open.Pop();
                    if (point.x < 0 || point.x >= width || point.y < 0 || point.y >= depth) continue;
                    if (visited[point.y, point.x]) continue;

                    visited[point.y, point.x] = true;
                    if (!CanGrow(point.x, point.y)) continue;

                    region.Add(point);
                    open.Push(point + Vector2Int.right);
                    open.Push(point + Vector2Int.left);
                    open.Push(point + Vector2Int.up);
                    open.Push(point + Vector2Int.down);
                }

                if (region.Count < MinLawnPoints) continue;

                foreach (Vector2Int point in region)
                    _lawn[point.y, point.x] = true;
            }
        }
    }

    private bool CanGrow(int x, int z)
    {
        TerrainData data = _terrain.terrainData;
        float u = x / (float)(_weights.GetLength(1) - 1);
        float v = z / (float)(_weights.GetLength(0) - 1);
        if (data.GetInterpolatedNormal(u, v).y < MinNormalY) return false;

        float height = data.GetInterpolatedHeight(u, v) + _terrain.transform.position.y;
        if (height < island.WaterHeight + ShoreMargin) return false;

        GetGreen(x, z, out float green, out _);
        return green >= MinGreen;
    }

    // 잎이 해안 절벽이나 바위 쪽으로 삐져나오지 않게 둘레의 높이와 레이어를 살핀다
    private bool IsNearEdge(Vector2 position, float height)
    {
        TerrainData data = _terrain.terrainData;
        Vector3 origin = _terrain.transform.position;

        for (int i = 0; i < EdgeSamples; i++)
        {
            float angle = i * Mathf.PI * 2f / EdgeSamples;
            float u = (position.x + Mathf.Cos(angle) * EdgeMargin - origin.x) / data.size.x;
            float v = (position.y + Mathf.Sin(angle) * EdgeMargin - origin.z) / data.size.z;
            float side = data.GetInterpolatedHeight(u, v) + origin.y;
            if (Mathf.Abs(side - height) > EdgeHeightStep) return true;

            int x = Mathf.RoundToInt(Mathf.Clamp01(u) * (_weights.GetLength(1) - 1));
            int z = Mathf.RoundToInt(Mathf.Clamp01(v) * (_weights.GetLength(0) - 1));
            GetGreen(x, z, out float green, out _);
            if (green < MinGreen) return true;
        }

        return false;
    }

    // 지형 셰이더와 같은 방식으로 레이어 비율을 구한다
    private void GetGreen(int x, int z, out float green, out float hill)
    {
        float total = 0f;
        float grassWeight = 0f;
        float hillWeight = 0f;
        for (int layer = 0; layer < _weights.GetLength(2); layer++)
        {
            float weight = Mathf.Pow(_weights[z, x, layer], LayerSharpness);
            total += weight;
            if (layer == GrassLayer) grassWeight = weight;
            if (layer == HillLayer) hillWeight = weight;
        }

        green = total > 0f ? (grassWeight + hillWeight) / total : 0f;
        hill = green > 0f ? hillWeight / (grassWeight + hillWeight) : 0f;
    }

    // 아래 두 점과 끝 한 점으로 만든 삼각형 풀잎
    private void AddBlade(Vector3 root, float height, float hill, System.Random random)
    {
        int start = _vertices.Count;
        float angle = Next(random) * Mathf.PI * 2f;
        Vector3 side = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (bladeWidth * 0.5f);
        Vector3 lean = new Vector3(-side.z, 0f, side.x).normalized * (height * Mathf.Lerp(0.1f, 0.35f, Next(random)));
        Vector3 bottom = root + new Vector3(Next(random) - 0.5f, 0f, Next(random) - 0.5f) * 0.12f;

        AddVertex(bottom - side, root, 0f, hill);
        AddVertex(bottom + lean + Vector3.up * height, root, 1f, hill);
        AddVertex(bottom + side, root, 0f, hill);

        _triangles.Add(start);
        _triangles.Add(start + 1);
        _triangles.Add(start + 2);
    }

    private void AddVertex(Vector3 position, Vector3 root, float tip, float hill)
    {
        _vertices.Add(transform.InverseTransformPoint(position));
        _roots.Add(new Vector2(root.x, root.z));
        _blades.Add(new Vector3(tip, hill, root.y));
    }

    private void Refresh()
    {
        RectInt area = island.Area;
        foreach (IslandTile tile in island.Tiles)
        {
            bool isEmpty = !tile.IsOccupied && !tile.IsReserved;
            Vector2Int pixel = tile.Cell - area.min;
            _colors[pixel.y * area.width + pixel.x] = isEmpty ? Color.white : Color.black;
        }

        _cellMap.SetPixels32(_colors);
        _cellMap.Apply();
    }

    private static float Next(System.Random random) => (float)random.NextDouble();
}
