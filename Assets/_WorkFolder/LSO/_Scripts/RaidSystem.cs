using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DevLib.EventChannel;
using Systems;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class RaidSystem : MonoBehaviour
{
    private const float LaneWidth = 0.75f;
    private const float ShoreReach = 1.2f;
    private const float ShoreStep = 0.1f;
    private const float MinMissRadius = 1.2f;
    private const float MaxMissRadius = 2.2f;
    private const float SpreadJitter = 4f;
    private const int WaveScoreWeight = 200;
    private const int HealthScoreWeight = 30;
    private const int SynergyScoreWeight = 25;
    private const int GoldScoreWeight = 1;
    private const float StageClearTime = 2.5f;

    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private BuildSystem buildSystem;
    [SerializeField] private Economy economy;
    [SerializeField] private Lighthouse lighthouse;
    [SerializeField] private StageSystem stageSystem;

    [Header("습격")]
    [SerializeField] private PoolItemSO cannonball;

    [Header("채널")]
    [SerializeField] private IntEventChannelSO clearChannel;
    [SerializeField] private IntEventChannelSO failChannel;
    [SerializeField] private StringEventChannelSO toastChannel;

    private readonly List<Ship> _ships = new();
    private readonly List<Shot> _incoming = new();
    private readonly List<Turret> _turrets = new();
    // 다음 습격에서 배가 나오는 순서대로의 방향
    private readonly List<RaidDirection> _lineup = new();
    private readonly List<RaidDirection> _directions = new();

    private CancellationTokenSource _cancel;
    private int _index;
    //지난 스테이지들의 웨이브 수
    private int _clearedWaves;

    public event Action OnChanged;

    public bool IsBattle { get; private set; }
    public bool IsWon { get; private set; }
    public bool IsLost { get; private set; }
    public bool IsStageCleared { get; private set; }
    public bool IsReady => !IsBattle && !IsWon && !IsLost && !IsStageCleared;
    public RaidSO NextRaid => stageSystem.Current.Raids[_index];
    public int WaveCount => stageSystem.Current.Raids.Length;
    public IReadOnlyList<RaidDirection> NextDirections => _directions;

    private void Awake() => Plan();

    private void OnEnable() => lighthouse.Health.OnDead += HandleLost;

    private void OnDisable() => lighthouse.Health.OnDead -= HandleLost;

    private void OnDestroy() => _cancel?.Dispose();

    public void StartRaid()
    {
        if (!IsReady) return;

        IsBattle = true;
        buildSystem.IsLocked = true;
        RemoveShips();
        ArmTurrets();

        _cancel?.Dispose();
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        RunRaid(NextRaid, _cancel.Token).Forget();
        OnChanged?.Invoke();
    }

    private async UniTaskVoid RunRaid(RaidSO raid, CancellationToken token)
    {
        for (int i = 0; i < _lineup.Count; i++)
        {
            Spawn(raid.Ship, i);
            await UniTask.Delay(TimeSpan.FromSeconds(raid.SpawnInterval), cancellationToken: token);
        }

        await UniTask.WaitUntil(IsCleared, cancellationToken: token);
        // 결과 창이 뜨기 전에 마지막 배가 다 가라앉는 것까지 보여 준다
        if (_index == WaveCount - 1 && !stageSystem.HasNext)
            await UniTask.WaitUntil(() => _ships.TrueForAll(ship => !ship.gameObject.activeSelf), cancellationToken: token);

        Complete();
    }

    // 화살표와 안내가 실제 공격과 같도록 전투 전에 방향을 정해 둔다
    private void Plan()
    {
        RaidSO raid = NextRaid;
        _lineup.Clear();
        _directions.Clear();

        switch (raid.Approach)
        {
            case RaidApproach.Split:
                List<RaidDirection> pool = new() { RaidDirection.North, RaidDirection.East, RaidDirection.South, RaidDirection.West };
                foreach (int group in raid.Groups)
                {
                    int pick = Random.Range(0, pool.Count);
                    _directions.Add(pool[pick]);

                    for (int i = 0; i < group; i++)
                        _lineup.Add(pool[pick]);

                    pool.RemoveAt(pick);
                }

                break;
            case RaidApproach.Free:
                for (int i = 0; i < raid.ShipCount; i++)
                    _lineup.Add((RaidDirection)Random.Range(0, 4));

                _directions.AddRange(new[] { RaidDirection.North, RaidDirection.East, RaidDirection.South, RaidDirection.West });
                break;
            default:
                for (int i = 0; i < raid.ShipCount; i++)
                    _lineup.Add(raid.Direction);

                _directions.Add(raid.Direction);
                break;
        }
    }

    private void Spawn(ShipSO data, int index)
    {
        float angle = (int)_lineup[index] * 90f + GetSpread(data, index);
        Vector3 direction = GetHeading(angle);
        Vector3 anchor = GetAnchor(direction, data);
        Ship ship = Instantiate(data.Prefab, anchor + direction * data.SpawnDistance, Quaternion.identity, transform);
        ship.Sail(data, anchor);
        ship.OnFired += HandleFired;
        ship.OnSunk += HandleSunk;
        _ships.Add(ship);
    }

    // 같은 방향의 배들은 겹치지 않게 부채꼴로 고르게 벌린다
    private float GetSpread(ShipSO data, int index)
    {
        int order = 0;
        int total = 0;
        for (int i = 0; i < _lineup.Count; i++)
        {
            if (_lineup[i] != _lineup[index]) continue;

            if (i < index) order++;
            total++;
        }

        float even = total > 1 ? Mathf.Lerp(-data.AngleSpread, data.AngleSpread, order / (total - 1f)) : 0f;
        return even + Random.Range(-SpreadJitter, SpreadJitter);
    }

    public static Vector3 GetHeading(float angle) => Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

    // 뱃머리와 옆면이 땅에 닿으면 닿지 않을 때까지 더 먼 바다에 세운다
    public Vector3 GetAnchor(Vector3 direction, ShipSO data)
    {
        Vector3 origin = lighthouse.transform.position;
        origin.y = island.WaterHeight;

        float distance = GetCoastDistance(direction, LaneWidth) + data.AnchorDistance;
        float shore = GetShoreDistance(origin, direction, data.HalfSize.x) + data.HalfSize.y;
        return origin + direction * Mathf.Max(distance, shore);
    }

    // 배가 지나는 폭 안에서 물 위로 나온 가장 먼 땅끝까지의 거리. 먼 바다에서 안쪽으로 훑는다
    private float GetShoreDistance(Vector3 origin, Vector3 direction, float halfWidth)
    {
        Vector3 side = Vector3.Cross(Vector3.up, direction);
        float distance = GetCoastDistance(direction, halfWidth + ShoreReach) + ShoreReach;

        for (; distance > 0f; distance -= ShoreStep)
        {
            for (float offset = -halfWidth; offset <= halfWidth + ShoreStep; offset += ShoreStep)
            {
                if (island.IsLand(origin + direction * distance + side * Mathf.Min(offset, halfWidth)))
                    return distance + ShoreStep;
            }
        }

        return 0f;
    }

    // 진입선 위에서 등대로부터 가장 먼 땅까지의 거리
    private float GetCoastDistance(Vector3 direction, float laneWidth)
    {
        float farthest = 0f;
        foreach (IslandTile tile in island.Tiles)
        {
            Vector3 offset = tile.Position - lighthouse.transform.position;
            offset.y = 0f;

            float along = Vector3.Dot(offset, direction);
            if (along > farthest && (offset - direction * along).magnitude <= laneWidth)
                farthest = along;
        }

        return farthest;
    }

    private void ArmTurrets()
    {
        _turrets.Clear();
        _turrets.Add(lighthouse.Arm(_ships));
        foreach (IslandTile tile in island.Tiles)
        {
            if (!tile.IsOccupied || !tile.Building.TryGetComponent(out Turret turret)) continue;

            turret.Arm(tile.Building.Source, economy.GetStats(tile.Building), _ships, lighthouse.transform.position);
            _turrets.Add(turret);
        }
    }

    // 모든 배가 가라앉고 날아오던 포탄까지 사라져야 끝난다
    private bool IsCleared()
    {
        foreach (Ship ship in _ships)
        {
            if (ship.Health.IsAlive) return false;
        }

        foreach (Shot shot in _incoming)
        {
            if (shot.gameObject.activeSelf) return false;
        }

        return true;
    }

    private void Complete()
    {
        EndBattle();

        if (_index < WaveCount - 1)
        {
            _index++;
            Plan();
            buildSystem.IsLocked = false;
            economy.CompleteRaid();
        }
        else if (stageSystem.HasNext)
        {
            IsStageCleared = true;
            MoveStage().Forget();
        }
        else
        {
            IsWon = true;
            clearChannel.Raise(CalculateScore());
        }

        OnChanged?.Invoke();
    }

    private int CalculateScore()
    {
        int reachedWave = _clearedWaves + _index + 1;
        int healthScore = Mathf.RoundToInt(lighthouse.Health.CurrentHealth * HealthScoreWeight);
        return reachedWave * WaveScoreWeight + healthScore
            + economy.Links.Count * SynergyScoreWeight + economy.Coins * GoldScoreWeight;
    }

    //결과를 볼 시간을 준 뒤 섬을 넓히고 다음 스테이지를 시작한다
    private async UniTaskVoid MoveStage()
    {
        toastChannel.Raise($"STAGE {stageSystem.Number} CLEAR");
        await UniTask.Delay(TimeSpan.FromSeconds(StageClearTime), cancellationToken: destroyCancellationToken);
        RemoveShips();
        _clearedWaves += WaveCount;
        _index = 0;
        await stageSystem.Expand();

        Plan();
        lighthouse.Health.CurrentHealth = lighthouse.Health.MaxHealth;
        IsStageCleared = false;
        buildSystem.IsLocked = false;
        economy.StartStage();
        OnChanged?.Invoke();
    }

    private void EndBattle()
    {
        IsBattle = false;
        _incoming.Clear();

        foreach (Turret turret in _turrets)
            turret.Disarm();
    }

    private void RemoveShips()
    {
        foreach (Ship ship in _ships)
            Destroy(ship.gameObject);

        _ships.Clear();
    }

    private void HandleFired(Ship ship)
    {
        if (ship.TryGetComponent(out Tentacle tentacle))
        {
            tentacle.Strike(lighthouse.Health, ship.Source.Damage);
            return;
        }

        Shot shot = (Shot)PoolManager.Instance.Pop(cannonball.ItemName);
        if (Random.value < ship.Source.Accuracy)
            shot.Launch(ship.NextMuzzle(), lighthouse.Health, ship.Source.Damage);
        else
            shot.LaunchMiss(ship.NextMuzzle(), GetMissPoint());

        _incoming.Add(shot);
    }

    private Vector3 GetMissPoint()
    {
        Vector3 point = lighthouse.transform.position
            + GetHeading(Random.Range(0f, 360f)) * Random.Range(MinMissRadius, MaxMissRadius);
        point.y = island.WaterHeight;
        return point;
    }

    private void HandleSunk(Ship ship) => economy.Earn(ship.Source.Bounty);

    private void HandleLost()
    {
        _cancel.Cancel();
        IsLost = true;
        EndBattle();

        foreach (Ship ship in _ships)
        {
            ship.enabled = false;
            if (ship.TryGetComponent(out Tentacle tentacle))
                tentacle.enabled = false;
        }

        failChannel.Raise(CalculateScore());
        OnChanged?.Invoke();
    }
}
