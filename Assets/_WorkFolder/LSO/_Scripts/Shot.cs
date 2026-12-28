using System;
using CombatSystem;
using Systems;
using UnityEngine;

public sealed class Shot : MonoBehaviour, IPoolable
{
    [SerializeField] private PoolItemSO item;
    [SerializeField] private float speed = 10f;
    [SerializeField] private float aimHeight = 0.3f;

    private HealthComponent _target;
    private float _damage;
    private Action<HealthComponent> _onHit;

    public PoolItemSO Item => item;
    public GameObject GameObject => gameObject;

    private void Update()
    {
        // 씬을 다시 불러오면 풀에 남은 포탄의 목표가 사라진다
        if (!_target || !_target.IsAlive)
        {
            PoolManager.Instance.Push(this);
            return;
        }

        Vector3 aim = _target.transform.position + Vector3.up * aimHeight;
        transform.position = Vector3.MoveTowards(transform.position, aim, speed * Time.deltaTime);
        if (transform.position != aim) return;

        _target.TakeDamage(_damage);
        _onHit?.Invoke(_target);
        PoolManager.Instance.Push(this);
    }

    public void Launch(Vector3 from, HealthComponent target, float damage, Action<HealthComponent> onHit = null)
    {
        transform.position = from;
        _target = target;
        _damage = damage;
        _onHit = onHit;
    }

    public void ResetItem()
    {
        _target = null;
        _onHit = null;
    }
}
