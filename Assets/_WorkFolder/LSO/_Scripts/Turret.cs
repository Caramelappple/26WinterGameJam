using System.Collections.Generic;
using CombatSystem;
using Systems;
using UnityEngine;

public sealed class Turret : MonoBehaviour
{
    [SerializeField] private PoolItemSO shot;
    [SerializeField] private float muzzleHeight = 1f;

    private IReadOnlyList<Ship> _ships;
    private BuildingSO _source;
    private BuildingStats _stats;
    private Vector3 _guarded;
    private float _cooldown;

    private void Update()
    {
        _cooldown -= Time.deltaTime;
        if (_cooldown > 0f || !TryFindTarget(out Ship target)) return;

        _cooldown = _stats.Delay;
        Shot bullet = (Shot)PoolManager.Instance.Pop(shot.ItemName);
        bullet.Launch(transform.position + Vector3.up * muzzleHeight, target.Health, _stats.Damage, HandleHit);
    }

    public void Arm(BuildingSO source, BuildingStats stats, IReadOnlyList<Ship> ships, Vector3 guarded)
    {
        _source = source;
        _stats = stats;
        _ships = ships;
        _guarded = guarded;
        _cooldown = 0f;
        enabled = true;
    }

    public void Disarm() => enabled = false;

    private void HandleHit(HealthComponent target)
    {
        if (_stats.FirstHit > 0f && target.GetComponent<Ship>().TryTakeForgeHit())
            target.TakeDamage(_stats.FirstHit);

        if (_source.SplashRadius <= 0f) return;

        foreach (Ship ship in _ships)
        {
            if (!ship.Health.IsAlive || ship.Health == target || GetDistance(target.transform.position, ship.transform.position) > _source.SplashRadius || ship.TryDodge()) continue;

            ship.Health.TakeDamage(_source.SplashDamage);
        }
    }

    // 사거리 안에서 우선순위가 가장 높은 배를 고른다
    private bool TryFindTarget(out Ship target)
    {
        target = null;
        float best = float.MaxValue;

        foreach (Ship ship in _ships)
        {
            if (!ship.Health.IsAlive || GetDistance(transform.position, ship.transform.position) > _stats.Range) continue;

            float score = GetScore(ship);
            if (score >= best) continue;

            best = score;
            target = ship;
        }

        return target;
    }

    // 점수가 낮은 배부터 쏜다
    private float GetScore(Ship ship) => _source.Priority switch
    {
        TargetPriority.LowestHealth => ship.Health.CurrentHealth,
        TargetPriority.Farthest => -GetDistance(_guarded, ship.transform.position),
        _ => GetDistance(_guarded, ship.transform.position)
    };

    private static float GetDistance(Vector3 from, Vector3 to)
        => Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
}
