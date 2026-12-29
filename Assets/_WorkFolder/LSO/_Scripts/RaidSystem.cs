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
    private const float CannonHeight = 0.4f;

    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private BuildSystem buildSystem;
    [SerializeField] private Economy economy;
    [SerializeField] private Lighthouse lighthouse;

    [Header("습격")]
    [SerializeField] private RaidSO[] raids;
    [SerializeField] private ShipSO shipData;
    [SerializeField] private PoolItemSO cannonball;

    [Header("채널")]
    [SerializeField] private IntEventChannelSO clearChannel;
    [SerializeField] private IntEventChannelSO failChannel;

    private readonly List<Ship> _ships = new();
    private readonly List<Shot> _incoming = new();
    private readonly List<Turret> _turrets = new();

    private CancellationTokenSource _cancel;
    private int _index;

    public event Action OnChanged;

    public bool IsBattle { get; private set; }
    public bool IsWon { get; private set; }
    public bool IsLost { get; private set; }
    public RaidSO NextRaid => raids[_index];
    public int WaveCount => raids.Length;

    private void OnEnable() => lighthouse.Health.OnDead += HandleLost;

    private void OnDisable() => lighthouse.Health.OnDead -= HandleLost;

    private void OnDestroy() => _cancel?.Dispose();

    public void StartRaid()
    {
        if (IsBattle || IsWon || IsLost) return;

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
        for (int i = 0; i < raid.ShipCount; i++)
        {
            Spawn(raid);
            await UniTask.Delay(TimeSpan.FromSeconds(raid.SpawnInterval), cancellationToken: token);
        }

        await UniTask.WaitUntil(IsCleared, cancellationToken: token);
        Complete();
    }

    private void Spawn(RaidSO raid)
    {
        float angle = (int)raid.Direction * 90f + Random.Range(-shipData.AngleSpread, shipData.AngleSpread);
        Vector3 direction = GetHeading(angle);
        Vector3 anchor = GetAnchor(direction);
        Ship ship = Instantiate(shipData.Prefab, anchor + direction * shipData.SpawnDistance, Quaternion.identity, transform);
        ship.Sail(shipData, raid, anchor);
        ship.OnFired += HandleFired;
        ship.OnSunk += HandleSunk;
        _ships.Add(ship);
    }

    public static Vector3 GetHeading(float angle) => Quaternion.Euler(0f, angle, 0f) * Vector3.forward;

    public Vector3 GetAnchor(Vector3 direction)
    {
        Vector3 origin = lighthouse.transform.position;
        origin.y = island.WaterHeight;

        return origin + direction * (GetCoastDistance(direction) + shipData.AnchorDistance);
    }

    // 진입선 위에서 등대로부터 가장 먼 땅까지의 거리
    private float GetCoastDistance(Vector3 direction)
    {
        float farthest = 0f;
        foreach (IslandTile tile in island.Tiles)
        {
            Vector3 offset = tile.Position - lighthouse.transform.position;
            offset.y = 0f;

            float along = Vector3.Dot(offset, direction);
            if (along > farthest && (offset - direction * along).magnitude <= LaneWidth)
                farthest = along;
        }

        return farthest;
    }

    private void ArmTurrets()
    {
        _turrets.Clear();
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

        if (_index < raids.Length - 1)
        {
            _index++;
            buildSystem.IsLocked = false;
            economy.CompleteRaid();
        }
        else
        {
            IsWon = true;
            clearChannel.Raise(Mathf.CeilToInt(lighthouse.Health.CurrentHealth));
        }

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
        Shot shot = (Shot)PoolManager.Instance.Pop(cannonball.ItemName);
        shot.Launch(ship.transform.position + Vector3.up * CannonHeight, lighthouse.Health, ship.ShotDamage);
        _incoming.Add(shot);
    }

    private void HandleSunk(Ship ship) => economy.Earn(shipData.Bounty);

    private void HandleLost()
    {
        _cancel.Cancel();
        IsLost = true;
        EndBattle();

        foreach (Ship ship in _ships)
            ship.enabled = false;

        failChannel.Raise(0);
        OnChanged?.Invoke();
    }
}
