using UnityEngine;

//파도에 흔들리는 병. 병 안의 물은 병이 움직인 만큼 출렁인다
public sealed class IntroBottle : MonoBehaviour
{
    private const float MaxStep = 1f / 30f;
    private const float BobStiffness = 14f;
    private const float BobDamping = 2.5f;
    private const float TiltStiffness = 16f;
    private const float TiltDamping = 2f;
    //물은 병보다 빠르게 출렁이고 천천히 잦아든다
    private const float WaterStiffness = 49f;
    private const float WaterDamping = 1.7f;
    private const float MaxSlope = 0.25f;

    private static readonly int SlopeId = Shader.PropertyToID("_Slope");
    private static readonly int AgitationId = Shader.PropertyToID("_Agitation");
    private static readonly int PhaseId = Shader.PropertyToID("_Phase");

    [SerializeField] private Renderer liquid;
    [SerializeField] private float bobHeight = 0.08f;
    [Tooltip("주둥이가 오르내리는 각도")]
    [SerializeField] private float tiltAngle = 5f;

    [Header("큰 파도")]
    [Tooltip("다음 파도가 치기까지의 시간 범위")]
    [SerializeField] private Vector2 surgeInterval = new(1.2f, 3.5f);
    [SerializeField] private float surgeLift = 0.35f;
    [SerializeField] private float surgeSpin = 20f;

    [Header("물")]
    [Tooltip("병이 기우는 힘이 물에 전해지는 정도")]
    [SerializeField] private float slosh = 3f;

    private MaterialPropertyBlock _block;
    private Vector3 _origin;
    private float _time;
    private float _nextSurge;
    private float _height;
    private float _heightSpeed;
    private float _angle;
    private float _spin;
    private Vector2 _slope;
    private Vector2 _slopeSpeed;
    private float _agitation;
    private float _phase;

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _origin = transform.position;
        _nextSurge = Random.Range(surgeInterval.x, surgeInterval.y);
    }

    private void Update()
    {
        float step = Mathf.Min(Time.deltaTime, MaxStep);
        if (step <= 0f) return;

        _time += step;
        if (_time >= _nextSurge) Surge();

        _heightSpeed += ((GetSwell(0f) * bobHeight - _height) * BobStiffness - _heightSpeed * BobDamping) * step;
        _height += _heightSpeed * step;

        float push = (GetSwell(7f) * tiltAngle - _angle) * TiltStiffness - _spin * TiltDamping;
        _spin += push * step;
        _angle += _spin * step;

        transform.SetPositionAndRotation(_origin + Vector3.up * _height, Quaternion.Euler(0f, 0f, _angle));
        Slosh(push * Mathf.Deg2Rad, step);
    }

    //주기가 반복되지 않게 노이즈로 만든 -1에서 1 사이의 잔물결
    private float GetSwell(float seed)
        => Mathf.Clamp((Mathf.PerlinNoise(_time * 0.6f, seed) - 0.5f) * 2f
                       + (Mathf.PerlinNoise(_time * 1.3f, seed + 3f) - 0.5f), -1f, 1f);

    private void Surge()
    {
        float power = Random.Range(0.5f, 1f);
        _heightSpeed += surgeLift * power;
        _spin += surgeSpin * power * (Random.value < 0.5f ? -1f : 1f);
        //앞뒤로 흔들리는 것은 화면에 덜 보여서 물에만 약하게 준다
        _slopeSpeed.y += Random.Range(-0.4f, 0.4f) * power;
        _nextSurge = _time + Random.Range(surgeInterval.x, surgeInterval.y);
    }

    private void Slosh(float tiltPush, float step)
    {
        Vector2 force = new(-tiltPush * slosh, 0f);
        _slopeSpeed += (force - _slope * WaterStiffness - _slopeSpeed * WaterDamping) * step;
        _slope = Vector2.ClampMagnitude(_slope + _slopeSpeed * step, MaxSlope);

        //많이 출렁일수록 잔물결이 커지고 빨라진다
        float target = 0.3f + _slopeSpeed.magnitude * 1.5f;
        _agitation = Mathf.Lerp(_agitation, target, step * 4f);
        _phase += (2f + _agitation * 3f) * step;

        _block.SetVector(SlopeId, _slope);
        _block.SetFloat(AgitationId, _agitation);
        _block.SetFloat(PhaseId, _phase);
        liquid.SetPropertyBlock(_block);
    }
}
