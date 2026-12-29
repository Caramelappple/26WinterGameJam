using UnityEngine;

public sealed class HookSway : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private Transform rope;
    [SerializeField] private Transform hook;
    [Tooltip("줄이 매달린 지점. 줄의 부모 기준")]
    [SerializeField] private Vector3 pivot;

    [Header("바람")]
    [SerializeField] private Vector3 windDirection = new(1f, 0f, 0.4f);
    [Tooltip("바람에 밀려 기울어 있는 각도")]
    [SerializeField] private float leanAngle = 2f;
    [Tooltip("바람 방향으로 흔들리는 각도")]
    [SerializeField] private float swayAngle = 6f;
    [Tooltip("옆으로 흔들리는 각도")]
    [SerializeField] private float sideAngle = 2.5f;
    [SerializeField] private float swaySpeed = 1.8f;

    private float _offset;

    private void Awake() => _offset = Random.value * 100f;

    private void Update()
    {
        float time = Time.time * swaySpeed + _offset;
        float gust = Mathf.Lerp(0.5f, 1f, Mathf.PerlinNoise1D(time * 0.2f));
        float sway = (leanAngle + Mathf.Sin(time) * swayAngle) * gust;
        float side = Mathf.Sin(time * 0.73f) * sideAngle * gust;

        Vector3 wind = rope.parent.InverseTransformDirection(windDirection.normalized);
        Vector3 up = rope.parent.InverseTransformDirection(Vector3.up);
        Quaternion rotation = Quaternion.AngleAxis(sway, Vector3.Cross(wind, up)) * Quaternion.AngleAxis(side, wind);

        Swing(rope, rotation);
        Swing(hook, rotation);
    }

    private void Swing(Transform part, Quaternion rotation) =>
        part.SetLocalPositionAndRotation(pivot - rotation * pivot, rotation);
}
