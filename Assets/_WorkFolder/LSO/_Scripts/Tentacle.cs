using CombatSystem;
using UnityEngine;

// 크라켄은 포를 쏘는 대신 팔을 뻗어 때린다
public sealed class Tentacle : MonoBehaviour
{
    private const float AimHeight = 0.6f;

    [SerializeField] private LineRenderer arm;
    [SerializeField] private Transform root;
    [SerializeField] private float reachTime = 0.7f;
    [SerializeField] private float returnTime = 0.5f;
    [SerializeField] private float arcHeight = 1.6f;

    private HealthComponent _target;
    private float _damage;
    private float _time;
    private bool _isHit;

    private void Awake() => arm.enabled = false;

    private void OnDisable()
    {
        _target = null;
        arm.enabled = false;
    }

    private void Update()
    {
        if (!_target) return;

        _time += Time.deltaTime;
        if (!_isHit && _time >= reachTime)
        {
            _isHit = true;
            _target.TakeDamage(_damage);
            // 마지막 일격이면 패배 처리에서 이 팔이 꺼진다
            if (!_target) return;
        }

        float reach = _time < reachTime ? _time / reachTime : 1f - (_time - reachTime) / returnTime;
        if (reach <= 0f)
        {
            _target = null;
            arm.enabled = false;
            return;
        }

        Draw(Mathf.SmoothStep(0f, 1f, reach));
    }

    public void Strike(HealthComponent target, float damage)
    {
        _target = target;
        _damage = damage;
        _time = 0f;
        _isHit = false;
        Draw(0f);
        arm.enabled = true;
    }

    private void Draw(float reach)
    {
        Vector3 from = root.position;
        Vector3 to = _target.transform.position + Vector3.up * AimHeight;

        for (int i = 0; i < arm.positionCount; i++)
        {
            float t = i / (arm.positionCount - 1f) * reach;
            arm.SetPosition(i, Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arcHeight));
        }
    }
}
