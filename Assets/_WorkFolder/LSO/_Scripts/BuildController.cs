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
    private Building _picked;
    private Lighthouse _pickedLighthouse;
    private IslandTile _hovered;
    private bool _isHovering;
    private Vector2 _pointer;
    private Vector2 _pressPoint;
    private bool _isDragging;
    private IslandTile _notified;
    private Building _preview;
    private readonly List<Material> _ghosts = new();
    private readonly List<RaycastResult> _clickHits = new();
    private float _yaw;

    public IReadOnlyList<BuildingSO> Buildings => buildings;

    public event Action<BuildingSO> OnSelected;
    public event Action<IslandTile> OnHovered;
    public event Action<Building> OnPicked;
    public event Action<Lighthouse> OnLighthousePicked;

    private bool CanInteract => !uiManager.IsOpen && !uiManager.IsHudHidden;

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
        _buildSystem.OnRemoved -= HandleChanged;
        selectAction.performed -= HandleSelect;
        removeAction.performed -= HandleRemovePress;
        removeAction.canceled -= HandleRemoveRelease;
        selectAction.Disable();
        removeAction.Disable();
    }

    private void Update()
    {
        _hovered = null;
        _isHovering = CanInteract && !EventSystem.current.IsPointerOverGameObject() && TryFindTile(out _hovered);

        if (_isHovering)
            grid.SetHover(_hovered);
        else
            grid.ClearHover();

        NotifyHover();
        UpdatePreview();
    }

    public void ToggleSelection(BuildingSO source)
    {
        if (!CanInteract) return;
        if (_selected == source)
        {
            Deselect();
            return;
        }

        Pick(null);
        _selected = source;
        grid.Show(source);
        CreatePreview(source);
        Sfx.Play(SfxId.Select);
        OnSelected?.Invoke(source);
    }

    public void Deselect()
    {
        Pick(null);
        if (!_selected) return;

        _selected = null;
        grid.Hide();
        DestroyPreview();
        OnSelected?.Invoke(null);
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
        if (!CanInteract) return;

        // 클릭 입력은 EventSystem의 이번 프레임 포인터 갱신보다 먼저 들어온다.
        EventSystem eventSystem = EventSystem.current;
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = _pointer }, _clickHits);
        if (_clickHits.Count > 0)
        {
            bool hitBuildingButton = _clickHits[0].gameObject.GetComponentInParent<BuildingButton>();
            _clickHits.Clear();
            if (!hitBuildingButton && _selected)
                Deselect();
            return;
        }

        bool isOnTile = TryFindTile(out IslandTile tile);
        if (!_selected || (isOnTile && (tile.IsOccupied || tile.Lighthouse)))
        {
            Deselect();
            Pick(isOnTile ? tile.Building : null, isOnTile ? tile.Lighthouse : null);
            return;
        }

        if (isOnTile)
        {
            BuildResult result = _buildSystem.TryBuild(tile, _selected, GetRotation());
            if (result == BuildResult.Success)
            {
                grid.Show(_selected);
                return;
            }

            Sfx.Play(SfxId.Invalid);
            toastChannel.Raise(GetMessage(result));
        }

        Deselect();
    }

    private void HandleRemovePress(InputAction.CallbackContext context)
    {
        _pressPoint = _pointer;
        _isDragging = false;
    }

    // 우클릭 드래그는 카메라 회전이라 끌었으면 아무것도 하지 않는다
    private void HandleRemoveRelease(InputAction.CallbackContext context)
    {
        if (!CanInteract || _isDragging) return;

        // 건물을 고른 상태의 우클릭은 삭제가 아니라 선택 해제다
        if (_selected)
        {
            Deselect();
            return;
        }

        if (_isHovering)
            _buildSystem.TryRemove(_hovered);
    }

    private void HandleSelect(InputAction.CallbackContext context)
    {
        int index = selectAction.GetBindingIndexForControl(context.control);
        if (index >= 0 && index < buildings.Length)
            ToggleSelection(buildings[index]);
    }

    private void HandleRotate(float direction)
    {
        if (!CanInteract || !_selected) return;

        _yaw = Mathf.Repeat(_yaw + direction * RotateStep, 360f);
        Sfx.Play(direction > 0f ? SfxId.RotateRight : SfxId.RotateLeft);
    }

    private Quaternion GetRotation() => Quaternion.Euler(0f, _yaw, 0f);

    private void CreatePreview(BuildingSO source)
    {
        DestroyPreview();
        _preview = Instantiate(source.Prefab, transform);
        foreach (Collider body in _preview.GetComponentsInChildren<Collider>())
            body.enabled = false;

        //미리보기에서는 연기 끄기
        foreach (ParticleSystem smoke in _preview.GetComponentsInChildren<ParticleSystem>())
            smoke.gameObject.SetActive(false);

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

    private void Pick(Building building, Lighthouse lighthouse = null)
    {
        if ((building && _picked != building) || (lighthouse && _pickedLighthouse != lighthouse))
            Sfx.Play(SfxId.Select);

        if (_picked != building)
        {
            _picked = building;
            OnPicked?.Invoke(building);
        }

        if (_pickedLighthouse == lighthouse) return;

        _pickedLighthouse = lighthouse;
        OnLighthousePicked?.Invoke(lighthouse);
    }

    private void HandleChanged(Building building)
    {
        if (building == _picked)
            Pick(null);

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
        Ray ray = _camera.ScreenPointToRay(_pointer);
        if (!Physics.Raycast(ray, out RaycastHit hit, RayDistance, groundMask)) return false;
        if (!hit.collider.TryGetComponent(out Building building)) return island.TryGetTile(hit.point, out tile);

        tile = building.Tile;
        return true;
    }
}
