using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DevLib.EventChannel;
using DevLib.InputSO;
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
    private const float SpreadJitter = 1f;
    //배 폭의 몇 배 간격으로 세울지
    private const float ShipGap = 1.25f;
    private const int WaveScoreWeight = 200;
    private const int HealthScoreWeight = 30;
    private const int SynergyScoreWeight = 25;
    private const int GoldScoreWeight = 1;
    private const float StageClearTime = 2.5f;
    private const float HoverRadius = 0.6f;

    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private BuildSystem buildSystem;
    [SerializeField] private Economy economy;
    [SerializeField] private Lighthouse lighthouse;
    [SerializeField] private StageSystem stageSystem;
    [SerializeField] private CameraRig cameraRig;
    [SerializeField] private UIInputSO input;

    [Header("습격")]
    [SerializeField] private PoolItemSO cannonball;

    [Header("채널")]
    [SerializeField] private IntEventChannelSO clearChannel;
    [SerializeField] private IntEventChannelSO failChannel;
    [SerializeField] private StringEventChannelSO toastChannel;

    private readonly List<Enemy> _enemies = new();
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
    public event Action<int> OnStageCleared;

    public bool IsBattle { get; private set; }
    public bool IsWon { get; private set; }
    public bool IsLost { get; private set; }
    public bool IsStageCleared { get; private set; }
    public bool IsReady => !IsBattle && !IsWon && !IsLost && !IsStageCleared;
    public RaidSO NextRaid => stageSystem.Current.Raids[_index];
    public int WaveCount => stageSystem.Current.Raids.Length;
    public int StageNumber => stageSystem.Number;
    public IReadOnlyList<RaidDirection> NextDirections => _directions;
    public RaidDirection BalloonDirection { get; private set; }

    private void Awake() => Plan();

    private void OnEnable()
    {
        lighthouse.Health.OnDead += HandleLost;
        //에디터에서만 쓰는 개발용 키
        if (Application.isEditor)
            input.OnKeyPressSkipStage += SkipStage;
    }

    private void OnDisable()
    {
        lighthouse.Health.OnDead -= HandleLost;
        input.OnKeyPressSkipStage -= SkipStage;
    }

    private void OnDestroy() => _cancel?.Dispose();

    public void StartRaid()
    {
        if (!IsReady) return;

        IsBattle = true;
        Sfx.Play(SfxId.Wind);
        buildSystem.IsLocked = true;
        RemoveEnemies();
        ArmTurrets();

        _cancel?.Dispose();
        _cancel = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        RunRaid(NextRaid, _cancel.Token).Forget();
        OnChanged?.Invoke();
    }

    public void Write(SaveData data)
    {
        data.Wave = _index;
        data.ClearedWaves = _clearedWaves;
        data.Lineup.AddRange(_lineup);
        data.Directions.AddRange(_directions);
        data.BalloonDirection = BalloonDirection;
    }

    //방향까지 되돌려야 다시 켜서 습격 방향을 바꿀 수 없다
    public void Restore(SaveData data)
    {
        _index = data.Wave;
        _clearedWaves = data.ClearedWaves;
        _lineup.Clear();
        _lineup.AddRange(data.Lineup);
        _directions.Clear();
        _directions.AddRange(data.Directions);
        BalloonDirection = data.BalloonDirection;
        OnChanged?.Invoke();
    }

    private void SkipStage()
    {
        if (IsWon || IsLost || IsStageCleared || !stageSystem.HasNext) return;

        _cancel?.Cancel();
        foreach (Shot shot in _incoming)
        {
            if (shot.gameObject.activeSelf)
                PoolManager.Instance.Push(shot);
        }

        EndBattle();
        buildSystem.IsLocked = true;
        IsStageCleared = true;
        EnterNextStage().Forget();
        OnChanged?.Invoke();
    }

    private async UniTaskVoid RunRaid(RaidSO raid, CancellationToken token)
    {
        if (raid.Airship)
            SpawnAirship(raid.Airship);

        await UniTask.WhenAll(SpawnShips(raid, token), SpawnBalloons(raid, token));
        await UniTask.WaitUntil(IsCleared, cancellationToken: token);
        // 결과 창이 뜨기 전에 마지막 배가 다 가라앉는 것까지 보여 준다
        if (_index == WaveCount - 1 && !stageSystem.HasNext)
            await UniTask.WaitUntil(() => _enemies.TrueForAll(enemy => !enemy.gameObject.activeSelf), cancellationToken: token);

        Complete();
    }

    private async UniTask SpawnShips(RaidSO raid, CancellationToken token)
    {
        for (int i = 0; i < _lineup.Count; i++)
        {
            Spawn(raid.Ship, i);
            await UniTask.Delay(TimeSpan.FromSeconds(raid.SpawnInterval), cancellationToken: token);
        }
    }

    private async UniTask SpawnBalloons(RaidSO raid, CancellationToken token)
    {
        for (int i = 0; i < raid.BalloonCount; i++)
        {
            SpawnBalloon(raid, i);
            await UniTask.Delay(TimeSpan.FromSeconds(raid.BalloonInterval), cancellationToken: token);
        }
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

                if (raid.ShipCount > 0)
                    _directions.Add(raid.Direction);
                break;
        }

        BalloonDirection = PickBalloonDirection();
    }

    //배가 없는 방향을 먼저 고른다
    private RaidDirection PickBalloonDirection()
    {
        List<RaidDirection> pool = new() { RaidDirection.North, RaidDirection.East, RaidDirection.South, RaidDirection.West };
        if (_directions.Count < pool.Count)
            pool.RemoveAll(_directions.Contains);

        return pool[Random.Range(0, pool.Count)];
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
        _enemies.Add(ship);
    }

    private void SpawnBalloon(RaidSO raid, int index)
    {
        BalloonSO data = raid.Balloon;
        int count = raid.BalloonCount;
        float spread = count > 1 ? Mathf.Lerp(-data.AngleSpread, data.AngleSpread, index / (count - 1f)) : 0f;
        Vector3 direction = GetHeading((int)BalloonDirection * 90f + spread);
        //여러 대면 등대 위에서 조금씩 어긋나게
        Vector3 stop = lighthouse.transform.position;
        if (count > 1)
            stop += GetHeading(index * 360f / count) * HoverRadius;

        Vector3 position = GetCoast(direction) + direction * data.SpawnDistance;
        //화면 밖 상공에서 수직으로 내려온다
        Vector3 from = position + Vector3.up * Mathf.Max(cameraRig.GetHiddenHeight(position), data.HighHeight);
        LaunchBalloon(data, position, stop, from);
    }

    private void LaunchBalloon(BalloonSO data, Vector3 position, Vector3 stop, Vector3 from)
    {
        Balloon balloon = Instantiate(data.Prefab, position, Quaternion.identity, transform);
        balloon.OnSunk += HandleSunk;
        balloon.OnBombed += cameraRig.Shake;
        balloon.Fly(data, lighthouse, island, stop, from);
        _enemies.Add(balloon);
    }

    private void SpawnAirship(AirshipSO data)
    {
        Vector3 direction = GetHeading((int)BalloonDirection * 90f);
        Vector3 position = GetCoast(direction) + direction * data.SpawnDistance;
        Airship airship = Instantiate(data.Prefab, position, Quaternion.identity, transform);
        airship.OnSunk += HandleSunk;
        airship.OnBurst += HandleBurst;
        airship.Fly(data, island, lighthouse.transform.position);
        _enemies.Add(airship);
    }

    private void HandleBurst(Airship airship)
    {
        if (!IsBattle) return;

        cameraRig.Shake();
        AirshipSO data = airship.Source;
        Vector3 from = airship.transform.position;
        for (int i = 0; i < data.BalloonCount; i++)
        {
            Vector3 heading = GetHeading(airship.transform.eulerAngles.y + i * 360f / data.BalloonCount);
            Vector3 stop = lighthouse.transform.position + heading * HoverRadius;
            LaunchBalloon(data.Balloon, from + heading * data.ScatterDistance, stop, from);
        }
    }

    // 같은 방향의 배들은 겹치지 않을 만큼만 부채꼴로 고르게 벌린다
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

        Vector3 offset = GetAnchor(GetHeading((int)_lineup[index] * 90f), data) - lighthouse.transform.position;
        offset.y = 0f;
        float step = data.HalfSize.x * 2f * ShipGap / offset.magnitude * Mathf.Rad2Deg;
        float spread = Mathf.Min(step * (total - 1) * 0.5f, data.AngleSpread);

        float even = total > 1 ? Mathf.Lerp(-spread, spread, order / (total - 1f)) : 0f;
        return even + Random.Range(-SpreadJitter, SpreadJitter);
    }

    public static Vector3 GetHeading(float angle) => Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

    public Vector3 GetCoast(Vector3 direction)
    {
        Vector3 origin = lighthouse.transform.position;
        origin.y = island.WaterHeight;
        return origin + direction * GetCoastDistance(direction, LaneWidth);
    }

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
        _turrets.Add(lighthouse.Arm(_enemies));
        foreach (IslandTile tile in island.Tiles)
        {
            if (!tile.IsOccupied || !tile.Building.TryGetComponent(out Turret turret)) continue;

            turret.Arm(tile.Building.Source, economy.GetStats(tile.Building), _enemies, lighthouse.transform.position);
            _turrets.Add(turret);
        }
    }

    // 모든 배가 가라앉고 날아오던 포탄까지 사라져야 끝난다
    private bool IsCleared()
    {
        foreach (Enemy enemy in _enemies)
        {
            if (!enemy.IsCleared) return false;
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
            if (!string.IsNullOrEmpty(NextRaid.Notice))
                toastChannel.Raise(NextRaid.Notice);
        }
        else if (stageSystem.HasNext)
        {
            IsStageCleared = true;
            MoveStage().Forget();
        }
        else
        {
            IsWon = true;
            Sfx.Play(SfxId.Victory);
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
        OnStageCleared?.Invoke(stageSystem.Number);
        await UniTask.Delay(TimeSpan.FromSeconds(StageClearTime), cancellationToken: destroyCancellationToken);
        await EnterNextStage();
    }

    private async UniTask EnterNextStage()
    {
        RemoveEnemies();
        _clearedWaves += WaveCount;
        _index = 0;
        Sfx.Play(SfxId.RubbleCrash);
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
        Sfx.StopLoop(SfxId.Wind);
        _incoming.Clear();

        foreach (Turret turret in _turrets)
            turret.Disarm();
    }

    private void RemoveEnemies()
    {
        foreach (Enemy enemy in _enemies)
            Destroy(enemy.gameObject);

        _enemies.Clear();
    }

    private void HandleFired(Ship ship)
    {
        if (ship.TryGetComponent(out Tentacle tentacle))
        {
            tentacle.Strike(lighthouse.Health, ship.Source.Damage);
            return;
        }

        Shot shot = (Shot)PoolManager.Instance.Pop(cannonball.ItemName);
        Sfx.Play(SfxId.Cannon);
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

    private void HandleSunk(Enemy enemy)
    {
        Sfx.Play(SfxId.Sink);
        economy.Earn(enemy.Bounty);
    }

    private void HandleLost()
    {
        _cancel.Cancel();
        IsLost = true;
        EndBattle();

        foreach (Enemy enemy in _enemies)
        {
            enemy.enabled = false;
            if (enemy.TryGetComponent(out Tentacle tentacle))
                tentacle.enabled = false;
        }

        Sfx.Play(SfxId.Defeat);
        failChannel.Raise(CalculateScore());
        OnChanged?.Invoke();
    }
}
