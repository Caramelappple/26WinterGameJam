using System.Collections.Generic;
using CombatSystem;
using DG.Tweening;
using Systems;
using UnityEngine;

public sealed class Turret : MonoBehaviour
{
    private const float MissSide = 1.2f;
    private const float MissBeyond = 2f;
    private const float TurnSpeed = 720f;
    private const float RecoilDistance = 0.1f;
    private const float RecoilTime = 0.22f;

    [SerializeField] private PoolItemSO shot;
    [SerializeField] private SfxId fireSound = SfxId.Arrow;
    [SerializeField] private float muzzleHeight = 1f;
    [SerializeField] private Transform head;
    [SerializeField] private CatapultArm catapultArm;

    private IReadOnlyList<Enemy> _enemies;
    private BuildingSO _source;
    private BuildingStats _stats;
    private Vector3 _guarded;
    private float _cooldown;

    private void Update()
    {
        _cooldown -= Time.deltaTime;
        if (!TryFindTarget(out Enemy target)) return;

        if (head) LookAt(target.transform.position);
        if (_cooldown > 0f) return;

        _cooldown = _stats.Delay;
        if (head) Recoil();
        if (catapultArm) catapultArm.Throw();
        Shot bullet = (Shot)PoolManager.Instance.Pop(shot.ItemName);
        Sfx.Play(fireSound);
        Vector3 muzzle = transform.position + Vector3.up * muzzleHeight;
        if (Random.value > target.HitChance)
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

    private void LookAt(Vector3 point)
    {
        Vector3 direction = point - head.position;
        direction.y = 0f;
        Quaternion look = Quaternion.LookRotation(direction);
        head.rotation = Quaternion.RotateTowards(head.rotation, look, TurnSpeed * Time.deltaTime);
    }

    private void Recoil()
    {
        head.DOKill(true);
        head.DOPunchPosition(head.localRotation * Vector3.back * RecoilDistance, RecoilTime, 1, 0f).SetLink(head.gameObject);
    }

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
            if (GetDistance(target.transform.position, enemy.transform.position) > _source.SplashRadius) continue;
            if (Random.value > enemy.HitChance || enemy.TryDodge()) continue;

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
