using System.Collections.Generic;
using UnityEngine;

public sealed class SynergyView : MonoBehaviour
{
    private const int ArcSegments = 16;
    private const int RingSegments = 64;
    private const float LinkHeight = 0.25f;
    private const float ArcHeight = 0.8f;
    private const float RingHeight = 0.1f;

    [Header("연결")]
    [SerializeField] private Economy economy;
    [SerializeField] private BuildSystem buildSystem;
    [SerializeField] private BuildController controller;

    [Header("선")]
    [SerializeField] private LineRenderer linkPrefab;
    [SerializeField] private LineRenderer previewPrefab;
    [SerializeField] private LineRenderer ringPrefab;

    private readonly List<LineRenderer> _linkLines = new();
    private readonly List<LineRenderer> _previewLines = new();
    private readonly List<SynergyLink> _added = new();

    private LineRenderer _ring;
    private BuildingSO _selected;
    private IslandTile _hovered;

    private void Awake()
    {
        _ring = Instantiate(ringPrefab, transform);
        _ring.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        economy.OnChanged += Redraw;
        controller.OnSelected += HandleSelected;
        controller.OnHovered += HandleHovered;
    }

    private void OnDisable()
    {
        economy.OnChanged -= Redraw;
        controller.OnSelected -= HandleSelected;
        controller.OnHovered -= HandleHovered;
    }

    private void HandleSelected(BuildingSO source)
    {
        _selected = source;
        Redraw();
    }

    private void HandleHovered(IslandTile tile)
    {
        _hovered = tile;
        Redraw();
    }

    private void Redraw()
    {
        bool canPreview = _selected && _hovered is not null && buildSystem.Evaluate(_hovered, _selected) == BuildResult.Success;

        _added.Clear();
        if (canPreview)
            economy.Preview(_selected, _hovered, _added, out _);

        Draw(economy.Links, _linkLines, linkPrefab);
        Draw(_added, _previewLines, previewPrefab);
        DrawRing();
    }

    private void Draw(IReadOnlyList<SynergyLink> links, List<LineRenderer> lines, LineRenderer prefab)
    {
        while (lines.Count < links.Count)
            lines.Add(Instantiate(prefab, transform));

        for (int i = 0; i < lines.Count; i++)
        {
            lines[i].gameObject.SetActive(i < links.Count);
            if (i < links.Count)
                DrawArc(lines[i], links[i]);
        }
    }

    // 산에 가려지지 않게 위로 휘어 그린다
    private static void DrawArc(LineRenderer line, SynergyLink link)
    {
        Vector3 from = link.From.Tile.Position + Vector3.up * LinkHeight;
        Vector3 to = link.To.Tile.Position + Vector3.up * LinkHeight;
        line.startColor = link.Synergy.Color;
        line.endColor = link.Synergy.Color;
        line.positionCount = ArcSegments + 1;

        for (int i = 0; i <= ArcSegments; i++)
        {
            float ratio = (float)i / ArcSegments;
            float lift = Mathf.Sin(ratio * Mathf.PI) * ArcHeight;
            line.SetPosition(i, Vector3.Lerp(from, to, ratio) + Vector3.up * lift);
        }
    }

    private void DrawRing()
    {
        float reach = _selected && _hovered is not null ? economy.GetReach(_selected) : 0f;
        _ring.gameObject.SetActive(reach > 0f);
        if (reach <= 0f) return;

        // 포탑은 지형 보너스까지 더한 사거리를 보여준다
        if (_selected.Range > 0f && !_hovered.IsOccupied)
            reach = economy.Preview(_selected, _hovered, _added, out _).Range;

        Vector3 center = _hovered.Position + Vector3.up * RingHeight;
        _ring.positionCount = RingSegments;

        for (int i = 0; i < RingSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSegments;
            _ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * reach);
        }
    }
}
