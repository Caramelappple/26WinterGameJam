using System;
using CombatSystem;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(HealthComponent))]
public sealed class Ship : MonoBehaviour
{
    private ShipSO _source;
    private Vector3 _anchor;
    private float _cooldown;
    private bool _isForgeHit;

    public event Action<Ship> OnFired;
    public event Action<Ship> OnSunk;

    public HealthComponent Health { get; private set; }
    public float ShotDamage { get; private set; }

    private void Awake() => Health = GetComponent<HealthComponent>();

    private void OnEnable() => Health.OnDead += HandleDead;

    private void OnDisable() => Health.OnDead -= HandleDead;

    private void Update()
    {
        if (transform.position != _anchor)
        {
            transform.position = Vector3.MoveTowards(transform.position, _anchor, _source.MoveSpeed * Time.deltaTime);
            return;
        }

        _cooldown -= Time.deltaTime;
        if (_cooldown > 0f) return;

        _cooldown = _source.FireInterval;
        OnFired?.Invoke(this);
    }

    public void Sail(ShipSO source, RaidSO raid, Vector3 anchor)
    {
        _source = source;
        _anchor = anchor;
        _cooldown = Random.Range(source.MinFirstDelay, source.MaxFirstDelay);
        ShotDamage = raid.ShotDamage;

        Health.SetMaxHealth(raid.ShipHealth);
        Health.Revive();
        transform.rotation = Quaternion.LookRotation(anchor - transform.position);
    }

    // 대장간의 추가 피해는 배 한 척에 한 번만 들어간다
    public bool TryTakeForgeHit()
    {
        if (_isForgeHit) return false;

        _isForgeHit = true;
        return true;
    }

    private void HandleDead()
    {
        OnSunk?.Invoke(this);
        gameObject.SetActive(false);
    }
}
