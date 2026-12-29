using System;
using System.Collections.Generic;
using DevLib.EventChannel;
using DevLib.InputSO;
using UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[RequireComponent(typeof(BuildSystem))]
public sealed class BuildController : MonoBehaviour
{
    private const float RayDistance = 200f;
    private const float ClickThreshold = 8f;
    private const float RotateStep = 90f;

    [Header("입력")]
    [SerializeField] private UIInputSO input;
    [SerializeField] private InputAction selectAction;
    [SerializeField] private InputAction removeAction;
    [SerializeField] private LayerMask groundMask = Physics.DefaultRaycastLayers;

    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private BuildGrid grid;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private BuildingSO[] buildings;
    [SerializeField] private StringEventChannelSO toastChannel;

    [Header("미리보기")]
    [SerializeField] private Material ghostMaterial;
    [SerializeField, Range(0f, 1f)] private float ghostAlpha = 0.45f;

    private BuildSystem _buildSystem;
    private Camera _camera;
    private BuildingSO _selected;
    private IslandTile _hovered;
    private bool _isHovering;
    private Vector2 _pointer;
    private Vector2 _pressPoint;
    private bool _isDragging;
    private IslandTile _notified;
    private Building _preview;
    private readonly List<Material> _ghosts = new();
    private float _yaw;

    public IReadOnlyList<BuildingSO> Buildings => buildings;

    public event Action<BuildingSO> OnSelected;
    public event Action<IslandTile> OnHovered;

    private void Awake()
    {
        _buildSystem = GetComponent<BuildSystem>();
        _camera = Camera.main;
    }

    private void OnEnable()
    {
        input.OnPointerMove += HandlePointerMove;
        input.OnPressClick += HandleClick;
        input.OnKeyPressRotate += HandleRotate;
        uiManager.CancelInterceptor = TryDeselect;
        _buildSystem.OnBuilt += HandleChanged;
        _buildSystem.OnRemoved += HandleChanged;
        selectAction.performed += HandleSelect;
        removeAction.performed += HandleRemovePress;
        removeAction.canceled += HandleRemoveRelease;
        selectAction.Enable();
        removeAction.Enable();
    }

    private void OnDisable()
    {
        input.OnPointerMove -= HandlePointerMove;
        input.OnPressClick -= HandleClick;
        input.OnKeyPressRotate -= HandleRotate;
        uiManager.CancelInterceptor = null;
        _buildSystem.OnBuilt -= HandleChanged;
        _buildSystem.OnRemoved -= HandleChanged;
        selectAction.performed -= HandleSelect;
        removeAction.performed -= HandleRemovePress;
        removeAction.canceled -= HandleRemoveRelease;
        selectAction.Disable();
        removeAction.Disable();
    }

    private void Update()
    {
        // 일시정지나 결과창이 열려 있으면 땅을 누를 수 없다
        _hovered = null;
        _isHovering = !uiManager.IsOpen && TryFindTile(out _hovered);

        if (_isHovering)
            grid.SetHover(_hovered);
        else
            grid.ClearHover();

        NotifyHover();
        UpdatePreview();
    }

    public void Select(BuildingSO source)
    {
        _selected = source;
        grid.Show(source);
        CreatePreview(source);
        OnSelected?.Invoke(source);
    }

    public void Deselect()
    {
        _selected = null;
        grid.Hide();
        DestroyPreview();
        OnSelected?.Invoke(null);
    }

    private bool TryDeselect()
    {
        if (!_selected) return false;

        Deselect();
        return true;
    }

    public static string GetMessage(BuildResult result) => result switch
    {
        BuildResult.Occupied => "이미 건물이 있습니다",
        BuildResult.TooSteep => "경사가 너무 가파릅니다",
        BuildResult.WrongTerrain => "이 지형에는 지을 수 없습니다",
        BuildResult.InBattle => "전투 중에는 지을 수 없습니다",
        _ => "코인이 부족합니다"
    };

    private void HandlePointerMove(Vector2 position)
    {
        _pointer = position;
        _isDragging |= Vector2.Distance(_pressPoint, _pointer) > ClickThreshold;
    }

    private void HandleClick()
    {
        if (!_isHovering || !_selected) return;

        BuildResult result = _buildSystem.TryBuild(_hovered, _selected, GetRotation());
        if (result != BuildResult.Success)
            toastChannel.Raise(GetMessage(result));
    }

    private void HandleRemovePress(InputAction.CallbackContext context)
    {
        _pressPoint = _pointer;
        _isDragging = false;
    }

    // 우클릭 드래그는 카메라 회전이라 끌었으면 아무것도 하지 않는다
    private void HandleRemoveRelease(InputAction.CallbackContext context)
    {
        if (_isDragging || uiManager.IsOpen) return;
        // 건물을 고른 상태의 우클릭은 삭제가 아니라 선택 해제다
        if (TryDeselect() || !_isHovering) return;

        _buildSystem.TryRemove(_hovered);
    }

    private void HandleSelect(InputAction.CallbackContext context)
    {
        if (uiManager.IsOpen) return;

        int index = selectAction.GetBindingIndexForControl(context.control);
        if (index < buildings.Length)
            Select(buildings[index]);
    }

    private void HandleRotate(float direction)
    {
        if (uiManager.IsOpen || !_selected) return;

        _yaw = Mathf.Repeat(_yaw + direction * RotateStep, 360f);
    }

    private Quaternion GetRotation() => Quaternion.Euler(0f, _yaw, 0f);

    private void CreatePreview(BuildingSO source)
    {
        DestroyPreview();
        _preview = Instantiate(source.Prefab, transform);
        foreach (Collider body in _preview.GetComponentsInChildren<Collider>())
            body.enabled = false;

        foreach (Renderer part in _preview.GetComponentsInChildren<Renderer>())
            ApplyGhost(part);

        _preview.gameObject.SetActive(false);
    }

    private void ApplyGhost(Renderer part)
    {
        Material[] materials = part.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
        {
            Color color = materials[i].color;
            color.a = ghostAlpha;

            Material ghost = new(ghostMaterial) { color = color, mainTexture = materials[i].mainTexture };
            _ghosts.Add(ghost);
            materials[i] = ghost;
        }

        part.sharedMaterials = materials;
        part.shadowCastingMode = ShadowCastingMode.Off;
    }

    private void DestroyPreview()
    {
        if (_preview)
            Destroy(_preview.gameObject);

        // Destroy는 늦게 처리돼서 비우지 않으면 같은 프레임의 Update가 해제된 미리보기를 다시 쓴다
        _preview = null;

        foreach (Material ghost in _ghosts)
            Destroy(ghost);

        _ghosts.Clear();
    }

    private void UpdatePreview()
    {
        if (!_preview) return;

        bool isVisible = _isHovering && _buildSystem.Check(_hovered, _selected) == BuildResult.Success;
        _preview.gameObject.SetActive(isVisible);
        if (isVisible)
            _preview.transform.SetPositionAndRotation(_hovered.Position, GetRotation());
    }

    private void HandleChanged(Building building)
    {
        if (_selected)
            grid.Show(_selected);
    }

    private void NotifyHover()
    {
        IslandTile tile = _isHovering ? _hovered : null;
        if (tile == _notified) return;

        _notified = tile;
        OnHovered?.Invoke(tile);
    }

    private bool TryFindTile(out IslandTile tile)
    {
        tile = null;
        if (EventSystem.current.IsPointerOverGameObject()) return false;

        Ray ray = _camera.ScreenPointToRay(_pointer);
        if (!Physics.Raycast(ray, out RaycastHit hit, RayDistance, groundMask)) return false;
        if (!hit.collider.TryGetComponent(out Building building)) return island.TryGetTile(hit.point, out tile);

        tile = building.Tile;
        return true;
    }
}
