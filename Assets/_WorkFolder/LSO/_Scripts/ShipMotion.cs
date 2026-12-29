using DG.Tweening;
using UnityEngine;

// 바다에서 솟아오르는 등장과 물에 잠기는 침몰. 이동하는 배는 두고 Model만 움직인다
public sealed class ShipMotion : MonoBehaviour
{
    // 배가 사라진 뒤 물방울이 다 떨어질 때까지
    private const float DropTime = 0.8f;

    [Header("연결")]
    [SerializeField] private Transform model;
    [SerializeField] private ParticleSystem spray;

    [Header("등장")]
    [SerializeField] private float riseTime = 1.2f;
    [SerializeField] private float riseDepth = 1.6f;
    [Tooltip("뱃머리를 이만큼 들고 솟아오른다")]
    [SerializeField] private float risePitch = 30f;

    [Header("침몰")]
    [SerializeField] private float sinkTime = 2f;
    [SerializeField] private float sinkDepth = 1.6f;
    [Tooltip("앞이나 뒤로 고꾸라질 때의 각도")]
    [SerializeField, Range(0f, 85f)] private float sinkPitch = 70f;
    [Tooltip("옆으로 넘어갈 때의 각도. 90을 넘으면 뒤집힌다")]
    [SerializeField] private float sinkRoll = 115f;

    [Header("물방울")]
    [Tooltip("1초에 튀는 수")]
    [SerializeField] private float sprayRate = 60f;

    private Vector2 _halfSize;
    private float _sprayCount;
    private Sequence _tween;
    private GhostVeil _veil;

    private void Awake() => TryGetComponent(out _veil);

    public void Rise(Vector2 halfSize)
    {
        _halfSize = halfSize;
        model.localPosition = Vector3.down * riseDepth;
        model.localRotation = Quaternion.Euler(-risePitch, 0f, 0f);
        if (_veil) _veil.Appear(riseTime);

        _tween = DOTween.Sequence()
            .Append(model.DOLocalMoveY(0f, riseTime).SetEase(Ease.InOutSine))
            .Join(model.DOLocalRotate(Vector3.zero, riseTime).SetEase(Ease.OutBack))
            .OnUpdate(Splash)
            .SetLink(gameObject);
    }

    // 다 가라앉으면 스스로 꺼진다
    public void Sink()
    {
        _tween?.Kill();
        if (_veil) _veil.Vanish(sinkTime);

        // 배마다 앞뒤, 양옆, 대각선 중 아무 쪽으로나 넘어간다
        float heading = Random.value * Mathf.PI * 2f;
        Vector3 tilt = new(Mathf.Cos(heading) * sinkPitch, 0f, Mathf.Sin(heading) * sinkRoll);

        // 넘어가면서 동시에 가라앉는다. 물에 잠기기 전에 넘어가는 게 보이도록 회전을 앞쪽에서 빠르게 한다
        _tween = DOTween.Sequence()
            .Append(model.DOLocalRotate(tilt, sinkTime).SetEase(Ease.OutSine))
            .Join(model.DOLocalMoveY(-sinkDepth, sinkTime).SetEase(Ease.InSine))
            .InsertCallback(sinkTime, () => model.gameObject.SetActive(false))
            .AppendInterval(DropTime)
            .OnUpdate(Splash)
            .OnComplete(() => gameObject.SetActive(false))
            .SetLink(gameObject);
    }

    // 선체 둘레의 수면에서 튄다
    private void Splash()
    {
        if (!model.gameObject.activeSelf) return;

        _sprayCount += sprayRate * Time.deltaTime;
        ParticleSystem.EmitParams drop = new();
        for (; _sprayCount >= 1f; _sprayCount--)
        {
            Vector2 side = Random.insideUnitCircle.normalized * _halfSize;
            drop.position = transform.TransformPoint(side.x, 0f, side.y);
            spray.Emit(drop, 1);
        }
    }
}
