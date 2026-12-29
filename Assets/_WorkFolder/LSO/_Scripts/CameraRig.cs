using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class CameraRig : MonoBehaviour
{
    private const float ZoomStep = 0.12f;
    private const float TopPitch = 90f;
    private const float DragThreshold = 8f;
    private const float ShakeStrength = 0.15f;
    private const float ShakeTime = 0.3f;
    private const float HiddenMargin = 3f;

    [Header("입력")]
    [SerializeField] private InputAction moveAction;
    [SerializeField] private InputAction zoomAction;
    [SerializeField] private InputAction dragAction;
    [SerializeField] private InputAction lookAction;
    [SerializeField] private InputAction topViewAction;
    [SerializeField] private InputAction focusAction;

    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private Camera view;

    [Header("조작")]
    [Tooltip("1초에 화면 높이의 몇 배만큼 움직일지")]
    [SerializeField] private float moveSpeed = 0.8f;
    [SerializeField] private float smoothing = 10f;
    [SerializeField] private float dragSpeed = 0.25f;
    [SerializeField] private float pitch = 35f;
    [SerializeField] private float minPitch = 20f;
    [SerializeField] private float distance = 30f;
    [SerializeField] private float minZoom = 2.5f;
    [SerializeField] private float maxZoom = 9f;
    [Tooltip("이보다 큰 섬은 크기에 맞춰 멀리서 본다")]
    [SerializeField] private float framedRadius = 7f;

    private Vector3 _center;
    private float _radius;
    private Vector3 _targetPosition;
    private float _yaw;
    private float _targetYaw;
    private float _dragLength;
    private float _pitch;
    private float _targetPitch;
    private float _baseZoom;
    private float _startZoom;
    private float _targetZoom;
    private float _shake;

    //배속과 상관없이 같은 속도로 움직인다
    private static float DeltaTime => Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;

    private void Awake()
    {
        _targetPosition = transform.position;
        _yaw = transform.eulerAngles.y;
        _targetYaw = _yaw;
        _pitch = pitch;
        _targetPitch = pitch;
        _baseZoom = view.orthographicSize;
    }

    private void OnEnable()
    {
        topViewAction.performed += HandleTopView;
        focusAction.performed += HandleFocus;
        moveAction.Enable();
        zoomAction.Enable();
        dragAction.Enable();
        lookAction.Enable();
        topViewAction.Enable();
        focusAction.Enable();
    }

    private void OnDisable()
    {
        topViewAction.performed -= HandleTopView;
        focusAction.performed -= HandleFocus;
        moveAction.Disable();
        zoomAction.Disable();
        dragAction.Disable();
        lookAction.Disable();
        topViewAction.Disable();
        focusAction.Disable();
    }

    private void Start() => Frame();

    //섬 전체가 보이게 맞춘다
    public void Frame()
    {
        Vector2 min = island.Area.max;
        Vector2 max = island.Area.min;

        foreach (IslandTile tile in island.Tiles)
        {
            min = Vector2.Min(min, tile.Cell);
            max = Vector2.Max(max, tile.Cell + Vector2Int.one);
        }

        Vector2 center = (min + max) * 0.5f;
        _center = new Vector3(center.x, transform.position.y, center.y);
        _radius = Mathf.Max(max.x - min.x, max.y - min.y) * 0.5f;
        _startZoom = _baseZoom * Mathf.Max(1f, _radius / framedRadius);
        _targetZoom = _startZoom;
    }

    public void Shake() => Shake(ShakeStrength);

    //약한 흔들림이 진행 중인 센 흔들림을 덮지 않는다
    public void Shake(float strength) => _shake = Mathf.Max(_shake, strength);

    //그 자리에서 화면에 안 보이게 되는 높이
    public float GetHiddenHeight(Vector3 position)
    {
        Transform eye = view.transform;
        Vector3 offset = position - eye.position;
        float above = (view.orthographicSize + HiddenMargin - Vector3.Dot(offset, eye.up)) / Mathf.Max(eye.up.y, 0.01f);
        //위에서 내려다볼 때는 카메라보다 높으면 안 보인다
        float behind = (HiddenMargin + Vector3.Dot(offset, eye.forward)) / -eye.forward.y;
        return Mathf.Min(above, behind);
    }

    private void Update()
    {
        Drag();
        Move();
        Zoom();
        Follow();
    }

    private void HandleTopView(InputAction.CallbackContext context)
        => _targetPitch = _targetPitch < TopPitch ? TopPitch : pitch;

    private void HandleFocus(InputAction.CallbackContext context)
    {
        _targetPosition = _center;
        _targetZoom = _startZoom;
    }

    private void Drag()
    {
        if (!dragAction.IsPressed())
        {
            _dragLength = 0f;
            return;
        }

        Vector2 delta = lookAction.ReadValue<Vector2>();
        _dragLength += delta.magnitude;
        if (_dragLength <= DragThreshold) return;

        delta *= dragSpeed;
        Rotate(delta.x);
        _targetPitch = Mathf.Clamp(_targetPitch - delta.y, minPitch, TopPitch);
    }

    // 화면을 옮겨 놓은 상태에서도 섬 중심을 축으로 돈다
    private void Rotate(float angle)
    {
        _targetYaw += angle;
        _targetPosition = _center + Quaternion.Euler(0f, angle, 0f) * (_targetPosition - _center);
    }

    private void Move()
    {
        Vector2 movement = moveAction.ReadValue<Vector2>();
        Vector3 direction = Quaternion.Euler(0f, _targetYaw, 0f) * new Vector3(movement.x, 0f, movement.y);
        _targetPosition += direction * (_targetZoom * 2f * moveSpeed * DeltaTime);
        _targetPosition = _center + Vector3.ClampMagnitude(_targetPosition - _center, _radius);
    }

    private void Zoom()
    {
        float scroll = zoomAction.ReadValue<float>();
        if (scroll == 0f || EventSystem.current.IsPointerOverGameObject()) return;

        _targetZoom = Mathf.Clamp(_targetZoom * (1f - Mathf.Sign(scroll) * ZoomStep), minZoom, maxZoom);
    }

    private void Follow()
    {
        float ratio = 1f - Mathf.Exp(-smoothing * DeltaTime);
        transform.position = Vector3.Lerp(transform.position, _targetPosition, ratio);
        _yaw = Mathf.Lerp(_yaw, _targetYaw, ratio);
        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

        //멀리 볼 때 화면 아래가 잘리지 않게
        _targetPitch = Mathf.Max(_targetPitch, Mathf.Atan(_targetZoom / distance) * Mathf.Rad2Deg);
        _pitch = Mathf.Lerp(_pitch, _targetPitch, ratio);
        Quaternion tilt = Quaternion.Euler(_pitch, 0f, 0f);
        _shake = Mathf.MoveTowards(_shake, 0f, ShakeStrength / ShakeTime * Time.deltaTime);
        //일시정지 중에는 흔들림이 줄지 않아서 그대로 두면 계속 떨린다
        Vector3 offset = Time.deltaTime > 0f ? Random.insideUnitCircle * _shake : Vector2.zero;
        view.transform.SetLocalPositionAndRotation(tilt * (Vector3.back * distance + offset), tilt);
        view.orthographicSize = Mathf.Lerp(view.orthographicSize, _targetZoom, ratio);
    }
}
