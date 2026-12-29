using System;
using CombatSystem;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(HealthComponent), typeof(ShipMotion))]
public sealed class Ship : MonoBehaviour
{
    [Tooltip("번갈아 쏘는 포구. 비우면 배 위에서 쏜다")]
    [SerializeField] private Transform[] muzzles;
    [SerializeField] private float muzzleHeight = 0.4f;

    private Vector3 _anchor;
    private float _cooldown;
    private int _muzzle;
    private bool _isForgeHit;
    private GhostVeil _veil;
    private ShipMotion _motion;

    public event Action<Ship> OnFired;
    public event Action<Ship> OnSunk;

    public ShipSO Source { get; private set; }
    public HealthComponent Health { get; private set; }

    private void Awake()
    {
        Health = GetComponent<HealthComponent>();
        _motion = GetComponent<ShipMotion>();
        TryGetComponent(out _veil);
    }

    private void OnEnable() => Health.OnDead += HandleDead;

    private void OnDisable() => Health.OnDead -= HandleDead;

    private void Update()
    {
        if (transform.position != _anchor)
        {
            transform.position = Vector3.MoveTowards(transform.position, _anchor, Source.MoveSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.position, _anchor) > Source.FireLead) return;
        }

        _cooldown -= Time.deltaTime;
        if (_cooldown > 0f) return;

        _cooldown = Source.FireInterval;
        OnFired?.Invoke(this);
    }

    public void Sail(ShipSO source, Vector3 anchor)
    {
        Source = source;
        _anchor = anchor;
        _cooldown = Random.Range(source.MinFirstDelay, source.MaxFirstDelay);

        Health.SetMaxHealth(source.Health);
        Health.Revive();
        transform.rotation = Quaternion.LookRotation(anchor - transform.position);
        _motion.Rise(source.HalfSize);
    }

    public Vector3 NextMuzzle()
    {
        if (muzzles == null || muzzles.Length == 0) return transform.position + Vector3.up * muzzleHeight;

        _muzzle = (_muzzle + 1) % muzzles.Length;
        return muzzles[_muzzle].position;
    }

    // 피하면 투명해지고 그 포탄은 그대로 지나간다
    public bool TryDodge()
    {
        if (Random.value >= Source.DodgeChance) return false;

        if (_veil) _veil.Flicker();
        return true;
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

        // 가라앉는 동안에는 움직이거나 공격하지 않는다
        enabled = false;
        if (TryGetComponent(out Tentacle tentacle))
            tentacle.enabled = false;

        _motion.Sink();
    }
}
