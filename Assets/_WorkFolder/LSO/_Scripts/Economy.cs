using System;
using System.Collections.Generic;
using DevLib.EventChannel;
using UnityEngine;

[RequireComponent(typeof(BuildSystem))]
public sealed class Economy : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private IntEventChannelSO coinChannel;
    [SerializeField] private IntEventChannelSO dayChannel;
    [SerializeField] private SynergySO[] synergies;

    [Header("수치")]
    [SerializeField] private int startCoins = 115;
    [SerializeField] private int baseIncome = 14;
    [SerializeField] private float refundRatio = 0.5f;

    private readonly List<Placement> _placements = new();
    private readonly List<SynergyLink> _links = new();

    private BuildSystem _buildSystem;

    public event Action OnChanged;

    public int Coins { get; private set; }
    public int Day { get; private set; } = 1;
    public int NextIncome { get; private set; }
    public IReadOnlyList<SynergyLink> Links => _links;
    public IReadOnlyList<Placement> Placements => _placements;
    public IReadOnlyList<SynergySO> Synergies => synergies;

    private void Awake()
    {
        _buildSystem = GetComponent<BuildSystem>();
        Coins = startCoins;
        NextIncome = baseIncome;
    }

    private void OnEnable()
    {
        _buildSystem.OnBuilt += HandleBuilt;
        _buildSystem.OnRemoved += HandleRemoved;
    }

    private void OnDisable()
    {
        _buildSystem.OnBuilt -= HandleBuilt;
        _buildSystem.OnRemoved -= HandleRemoved;
    }

    private void Start() => Notify();

    public int GetPrice(BuildingSO source)
    {
        int count = 0;
        foreach (Placement placement in _placements)
        {
            if (placement.Source == source)
                count++;
        }

        return Mathf.RoundToInt(source.Cost * Mathf.Pow(1f + source.CostGrowth, count));
    }

    public void Pay(int price) => Coins -= price;

    public void Spend(int price)
    {
        Coins -= price;
        Notify();
    }

    public void Earn(int amount)
    {
        Coins += amount;
        Notify();
    }

    public void CompleteRaid()
    {
        Day++;
        Earn(NextIncome);
    }

    //건물은 그대로 두고 날짜만 처음으로 돌린다
    public void StartStage()
    {
        Day = 1;
        if (NextIncome > 0) Sfx.Play(SfxId.Income);
        Earn(NextIncome);
    }

    public void Restore(int coins, int day)
    {
        Coins = coins;
        Day = day;
        Notify();
    }

    public BuildingStats GetStats(Building building)
        => SynergyNetwork.GetStats(new Placement(building.Source, building.Tile), _links);

    // 지었다고 가정하고 새로 생기는 연결, 늘어나는 수입, 지을 건물의 능력치를 구한다
    public BuildingStats Preview(BuildingSO source, IslandTile tile, List<SynergyLink> added, out int gain)
    {
        Placement placement = new(source, tile);
        List<Placement> placements = new(_placements) { placement };
        List<SynergyLink> links = new();
        SynergyNetwork.Connect(placements, synergies, links);

        added.Clear();
        foreach (SynergyLink link in links)
        {
            if (!_links.Exists(link.IsSame))
                added.Add(link);
        }

        gain = GetIncome(placements, links) - NextIncome;
        return SynergyNetwork.GetStats(placement, links);
    }

    // 범위 표시에 쓸 반경으로, 공격 사거리나 주는 시너지 중 가장 먼 것
    public float GetReach(BuildingSO source)
    {
        float reach = source.Range;
        foreach (SynergySO synergy in synergies)
        {
            if (synergy.Gives(source))
                reach = Mathf.Max(reach, synergy.Radius);
        }

        return reach;
    }

    private int GetIncome(List<Placement> placements, List<SynergyLink> links)
    {
        int total = baseIncome;
        foreach (Placement placement in placements)
            total += SynergyNetwork.GetStats(placement, links).Income;

        return total;
    }

    private void HandleBuilt(Building building)
    {
        _placements.Add(new Placement(building.Source, building.Tile));
        Refresh();
    }

    private void HandleRemoved(Building building)
    {
        _placements.RemoveAll(placement => placement.Source == building.Source && placement.Tile.Cell == building.Tile.Cell);
        int refund = Mathf.FloorToInt(building.Price * refundRatio);
        Coins += refund;
        if (refund > 0) Sfx.Play(SfxId.Coin);
        Refresh();
    }

    private void Refresh()
    {
        SynergyNetwork.Connect(_placements, synergies, _links);
        NextIncome = GetIncome(_placements, _links);
        Notify();
    }

    private void Notify()
    {
        coinChannel.Raise(Coins);
        dayChannel.Raise(Day);
        OnChanged?.Invoke();
    }
}
