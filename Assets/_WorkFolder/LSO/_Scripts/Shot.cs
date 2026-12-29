using System;
using CombatSystem;
using Systems;
using UnityEngine;

public sealed class Shot : MonoBehaviour, IPoolable
{
    [SerializeField] private PoolItemSO item;
    [SerializeField] private float speed = 10f;
    [SerializeField] private float aimHeight = 0.3f;
    [Tooltip("날아가는 거리에 비례한 포물선 높이")]
    [SerializeField] private float arcRatio = 0.25f;

    private HealthComponent _target;
    private float _damage;
    private Action<HealthComponent> _onHit;

    private Vector3 _from;
    //포물선 높이를 뺀 직선 위의 위치
    private Vector3 _line;
    private Vector3 _point;
    private bool _isMiss;

    public PoolItemSO Item => item;
    public GameObject GameObject => gameObject;

    private void Update()
    {
        if (_isMiss)
        {
            FlyPast();
            return;
        }

        // 씬을 다시 불러오면 풀에 남은 포탄의 목표가 사라진다
        if (!_target || !_target.IsAlive)
        {
            PoolManager.Instance.Push(this);
            return;
        }

        Vector3 aim = _target.transform.position + Vector3.up * aimHeight;
        if (!Fly(aim)) return;

        // 회피한 배는 추가 피해와 범위 피해도 받지 않는다
        if (!_target.TryGetComponent(out Enemy enemy) || !enemy.TryDodge())
        {
            _target.TakeDamage(_damage);
            _onHit?.Invoke(_target);
        }

        PoolManager.Instance.Push(this);
    }

    public void Launch(Vector3 from, HealthComponent target, float damage, Action<HealthComponent> onHit = null)
    {
        transform.position = from;
        _from = from;
        _line = from;
        _target = target;
        _damage = damage;
        _onHit = onHit;
        _isMiss = false;
        Face(GetDirection(target.transform.position + Vector3.up * aimHeight));
    }

    // 빗나간 포탄은 바다에 떨어지고 피해가 없다
    public void LaunchMiss(Vector3 from, Vector3 point)
    {
        transform.position = from;
        _from = from;
        _line = from;
        _point = point;
        _isMiss = true;
        Face(GetDirection(point));
    }

    private void FlyPast()
    {
        if (Fly(_point))
            PoolManager.Instance.Push(this);
    }

    //목표가 움직여도 도착할 때 높이가 0이 된다
    private bool Fly(Vector3 aim)
    {
        //가파른 구간에서 빨라지지 않게 기울기만큼 덜 나아간다
        Vector3 direction = GetDirection(aim);
        Face(direction);
        _line = Vector3.MoveTowards(_line, aim, speed / direction.magnitude * Time.deltaTime);
        float passed = Vector3.Distance(_from, _line);
        float left = Vector3.Distance(_line, aim);
        if (left <= 0f)
        {
            transform.position = aim;
            return true;
        }

        float total = passed + left;
        float height = 4f * arcRatio * passed * left / total;
        transform.position = _line + Vector3.up * height;
        return false;
    }

    //포물선 기울기를 더한 진행 방향
    private Vector3 GetDirection(Vector3 aim)
    {
        float passed = Vector3.Distance(_from, _line);
        float left = Vector3.Distance(_line, aim);
        float slope = 4f * arcRatio * (left - passed) / (passed + left);
        return (aim - _line).normalized + Vector3.up * slope;
    }

    private void Face(Vector3 direction) => transform.rotation = Quaternion.LookRotation(direction);

    public void ResetItem()
    {
        _target = null;
        _onHit = null;
        _isMiss = false;
    }
}
