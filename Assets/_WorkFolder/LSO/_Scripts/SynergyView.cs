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
    private readonly List<LineRenderer> _rangeRings = new();

    private LineRenderer _ring;
    private Building _picked;
    private Lighthouse _pickedLighthouse;
    private BuildingSO _selected;
    private IslandTile _hovered;
    private bool _isLineHidden;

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
        controller.OnPicked += HandlePicked;
        controller.OnLighthousePicked += HandleLighthousePicked;
    }

    private void OnDisable()
    {
        economy.OnChanged -= Redraw;
        controller.OnSelected -= HandleSelected;
        controller.OnHovered -= HandleHovered;
        controller.OnPicked -= HandlePicked;
        controller.OnLighthousePicked -= HandleLighthousePicked;
    }

    public bool ToggleLines()
    {
        _isLineHidden = !_isLineHidden;
        Redraw();
        return _isLineHidden;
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

    private void HandlePicked(Building building)
    {
        _picked = building;
        Redraw();
    }

    private void HandleLighthousePicked(Lighthouse lighthouse)
    {
        _pickedLighthouse = lighthouse;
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
        DrawRanges();
    }

    private void Draw(IReadOnlyList<SynergyLink> links, List<LineRenderer> lines, LineRenderer prefab)
    {
        while (lines.Count < links.Count)
            lines.Add(Instantiate(prefab, transform));

        for (int i = 0; i < lines.Count; i++)
        {
            bool isShown = !_isLineHidden && i < links.Count;
            lines[i].gameObject.SetActive(isShown);
            if (isShown)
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

        DrawCircle(_ring, _hovered.Position, reach);
    }

    private void DrawRanges()
    {
        int count = 0;
        if (_pickedLighthouse)
            DrawRange(count++, _pickedLighthouse.Tile, _pickedLighthouse.Stats.Range, ringPrefab.startColor);

        if (_picked)
        {
            float range = economy.GetStats(_picked).Range;
            if (range > 0f)
                DrawRange(count++, _picked.Tile, range, ringPrefab.startColor);

            foreach (SynergySO synergy in economy.Synergies)
            {
                if (synergy.HasRange(_picked.Source))
                    DrawRange(count++, _picked.Tile, synergy.Radius, synergy.Color);
            }
        }

        for (int i = count; i < _rangeRings.Count; i++)
            _rangeRings[i].gameObject.SetActive(false);
    }

    private void DrawRange(int index, IslandTile tile, float radius, Color color)
    {
        if (index == _rangeRings.Count)
            _rangeRings.Add(Instantiate(ringPrefab, transform));

        LineRenderer line = _rangeRings[index];
        line.gameObject.SetActive(true);
        line.startColor = color;
        line.endColor = color;
        DrawCircle(line, tile.Position, radius);
    }

    private static void DrawCircle(LineRenderer line, Vector3 position, float radius)
    {
        Vector3 center = position + Vector3.up * RingHeight;
        line.positionCount = RingSegments;

        for (int i = 0; i < RingSegments; i++)
        {
            float angle = i * Mathf.PI * 2f / RingSegments;
            line.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
        }
    }
}
