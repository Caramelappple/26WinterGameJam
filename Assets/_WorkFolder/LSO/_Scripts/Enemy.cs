using System;
using CombatSystem;
using UnityEngine;

[RequireComponent(typeof(HealthComponent))]
public abstract class Enemy : MonoBehaviour
{
    private bool _isForgeHit;

    public event Action<Enemy> OnSunk;

    public HealthComponent Health { get; private set; }
    public abstract int Bounty { get; }
    public virtual bool IsTargetable => Health.IsAlive;
    public virtual bool IsAir => false;
    public virtual bool IsHigh => false;
    public virtual float HitChance => 1f;
    public virtual bool IsCleared => !Health.IsAlive;

    protected virtual void Awake() => Health = GetComponent<HealthComponent>();

    private void OnEnable() => Health.OnDead += HandleDead;

    private void OnDisable() => Health.OnDead -= HandleDead;

    public virtual bool TryDodge() => false;

    // 대장간의 추가 피해는 배 한 척에 한 번만 들어간다
    public bool TryTakeForgeHit()
    {
        if (_isForgeHit) return false;

        _isForgeHit = true;
        return true;
    }

    protected abstract void Die();

    private void HandleDead()
    {
        OnSunk?.Invoke(this);

        // 가라앉는 동안에는 움직이거나 공격하지 않는다
        enabled = false;
        Die();
    }
}
