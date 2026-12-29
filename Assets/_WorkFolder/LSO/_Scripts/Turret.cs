using System.Collections.Generic;
using CombatSystem;
using Systems;
using UnityEngine;

public sealed class Turret : MonoBehaviour
{
    private const float MissSide = 1.2f;
    private const float MissBeyond = 2f;

    [SerializeField] private PoolItemSO shot;
    [SerializeField] private float muzzleHeight = 1f;

    private IReadOnlyList<Enemy> _enemies;
    private BuildingSO _source;
    private BuildingStats _stats;
    private Vector3 _guarded;
    private float _cooldown;

    private void Update()
    {
        _cooldown -= Time.deltaTime;
        if (_cooldown > 0f || !TryFindTarget(out Enemy target)) return;

        _cooldown = _stats.Delay;
        Shot bullet = (Shot)PoolManager.Instance.Pop(shot.ItemName);
        Vector3 muzzle = transform.position + Vector3.up * muzzleHeight;
        if (!_source.AirOnly && Random.value > target.HitChance)
            bullet.LaunchMiss(muzzle, GetMissPoint(muzzle, target.transform.position));
        else
            bullet.Launch(muzzle, target.Health, _stats.Damage, HandleHit);
    }

    public void Arm(BuildingSO source, BuildingStats stats, IReadOnlyList<Enemy> enemies, Vector3 guarded)
    {
        _source = source;
        _stats = stats;
        _enemies = enemies;
        _guarded = guarded;
        _cooldown = 0f;
        enabled = true;
    }

    public void Disarm() => enabled = false;

    //옆을 스쳐 지나간 곳
    private static Vector3 GetMissPoint(Vector3 from, Vector3 target)
    {
        Vector3 direction = (target - from).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
        return target + direction * MissBeyond + side * (Random.value < 0.5f ? -MissSide : MissSide);
    }

    private void HandleHit(HealthComponent target)
    {
        Enemy hit = target.GetComponent<Enemy>();
        if (_stats.FirstHit > 0f && hit.TryTakeForgeHit())
            target.TakeDamage(_stats.FirstHit);

        if (_source.SplashRadius <= 0f) return;

        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsTargetable || enemy == hit || enemy.IsHigh != hit.IsHigh) continue;
            if (GetDistance(target.transform.position, enemy.transform.position) > _source.SplashRadius || enemy.TryDodge()) continue;

            enemy.Health.TakeDamage(_source.SplashDamage);
        }
    }

    // 사거리 안에서 우선순위가 가장 높은 배를 고른다
    private bool TryFindTarget(out Enemy target)
    {
        target = null;
        float best = float.MaxValue;

        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsTargetable || GetDistance(transform.position, enemy.transform.position) > _stats.Range) continue;
            if (_source.AirOnly && !enemy.IsAir) continue;
            //고공은 다른 적이 없을 때만
            if (target && enemy.IsHigh && !target.IsHigh) continue;

            float score = GetScore(enemy);
            bool isLower = target && target.IsHigh && !enemy.IsHigh;
            if (!isLower && score >= best) continue;

            best = score;
            target = enemy;
        }

        return target;
    }

    // 점수가 낮은 배부터 쏜다
    private float GetScore(Enemy enemy) => _source.Priority switch
    {
        TargetPriority.LowestHealth => enemy.Health.CurrentHealth,
        TargetPriority.Farthest => -GetDistance(_guarded, enemy.transform.position),
        _ => GetDistance(_guarded, enemy.transform.position)
    };

    private static float GetDistance(Vector3 from, Vector3 to)
        => Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
}
