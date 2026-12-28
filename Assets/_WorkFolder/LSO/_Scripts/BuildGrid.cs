using System;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public sealed class BuildGrid : MonoBehaviour
{
    private const float VolumeHeight = 20f;

    private static readonly int CellMapId = Shader.PropertyToID("_CellMap");
    private static readonly int AreaId = Shader.PropertyToID("_Area");
    private static readonly int HoverId = Shader.PropertyToID("_Hover");

    [SerializeField] private Island island;
    [SerializeField] private BuildSystem buildSystem;
    [SerializeField] private Color validColor = new(1f, 0.9f, 0.54f);
    [SerializeField] private Color invalidColor = new(0.95f, 0.34f, 0.3f);

    private MeshRenderer _renderer;
    private Material _material;
    private Texture2D _cellMap;
    private Color[] _colors;

    private void Start()
    {
        RectInt area = island.Area;
        _colors = new Color[area.width * area.height];
        _cellMap = new Texture2D(area.width, area.height, TextureFormat.RGBA32, false, true)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        _renderer = GetComponent<MeshRenderer>();
        _renderer.enabled = false;
        _material = _renderer.material;
        _material.SetTexture(CellMapId, _cellMap);
        _material.SetVector(AreaId, new Vector4(area.x, area.y, area.width, area.height));

        transform.position = new Vector3(area.center.x, 0f, area.center.y);
        transform.localScale = new Vector3(area.width, VolumeHeight, area.height);
    }

    private void OnDestroy()
    {
        Destroy(_material);
        Destroy(_cellMap);
    }

    public void Show(BuildingSO source)
    {
        Array.Clear(_colors, 0, _colors.Length);

        foreach (IslandTile tile in island.Tiles)
        {
            bool canBuild = buildSystem.Check(tile, source) == BuildResult.Success;
            Color color = canBuild ? validColor : invalidColor;
            // 알파로 지을 수 있는 칸(1)과 없는 칸(0.5)을 구분해 셰이더에 넘긴다
            color.a = canBuild ? 1f : 0.5f;
            Vector2Int pixel = tile.Cell - island.Area.min;
            _colors[pixel.y * island.Area.width + pixel.x] = color;
        }

        _cellMap.SetPixels(_colors);
        _cellMap.Apply();
        _renderer.enabled = true;
    }

    public void Hide() => _renderer.enabled = false;

    public void SetHover(IslandTile tile) => _material.SetVector(HoverId, new Vector4(tile.Cell.x, tile.Cell.y, 1f));

    public void ClearHover() => _material.SetVector(HoverId, Vector4.zero);
}
