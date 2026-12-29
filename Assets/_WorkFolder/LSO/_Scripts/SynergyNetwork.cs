using System.Collections.Generic;
using UnityEngine;

public readonly struct Placement
{
    public readonly BuildingSO Source;
    public readonly IslandTile Tile;

    public Placement(BuildingSO source, IslandTile tile)
    {
        Source = source;
        Tile = tile;
    }
}

public readonly struct SynergyLink
{
    public readonly SynergySO Synergy;
    public readonly Placement From;
    public readonly Placement To;

    public SynergyLink(SynergySO synergy, Placement from, Placement to)
    {
        Synergy = synergy;
        From = from;
        To = to;
    }

    public bool IsSame(SynergyLink other)
        => Synergy == other.Synergy && From.Tile == other.From.Tile && To.Tile == other.To.Tile;
}

public readonly struct BuildingStats
{
    public readonly int Income;
    public readonly float Range;
    public readonly float Damage;
    public readonly float Delay;
    public readonly float FirstHit;

    public BuildingStats(int income, float range, float damage, float delay, float firstHit)
    {
        Income = income;
        Range = range;
        Damage = damage;
        Delay = delay;
        FirstHit = firstHit;
    }
}

public static class SynergyNetwork
{
    // 받는 건물마다 시너지 종류별로 가까운 순서대로 제한 수만큼 연결한다
    public static void Connect(List<Placement> placements, SynergySO[] synergies, List<SynergyLink> links)
    {
        links.Clear();

        foreach (Placement receiver in placements)
        {
            foreach (SynergySO synergy in synergies)
            {
                if (!synergy.Receives(receiver.Source)) continue;

                for (int i = 0; i < synergy.Limit; i++)
                {
                    if (!TryFindGiver(receiver, synergy, placements, links, out Placement giver)) break;

                    links.Add(new SynergyLink(synergy, giver, receiver));
                }
            }
        }
    }

    public static BuildingStats GetStats(Placement target, List<SynergyLink> links)
    {
        BuildingSO source = target.Source;
        float income = source.Income;
        float range = source.Range > 0f ? source.Range + target.Tile.Terrain.RangeBonus : 0f;
        float damage = source.Damage;
        float delay = source.Delay;
        float firstHit = 0f;

        foreach (SynergyLink link in links)
        {
            if (link.To.Tile != target.Tile) continue;

            float amount = link.Synergy.Amount;
            switch (link.Synergy.Stat)
            {
                case SynergyStat.Income:
                    income += amount;
                    break;
                case SynergyStat.Range:
                    range += amount;
                    break;
                case SynergyStat.Damage:
                    damage += amount;
                    break;
                case SynergyStat.Delay:
                    delay *= 1f + amount;
                    break;
                case SynergyStat.FirstHit:
                    firstHit += amount;
                    break;
            }
        }

        return new BuildingStats(Mathf.RoundToInt(income), range, damage, delay, firstHit);
    }

    private static bool TryFindGiver(Placement receiver, SynergySO synergy, List<Placement> placements, List<SynergyLink> links, out Placement giver)
    {
        giver = default;
        float nearest = float.MaxValue;

        foreach (Placement placement in placements)
        {
            if (!synergy.Gives(placement.Source) || placement.Tile == receiver.Tile) continue;
            if (IsLinked(links, synergy, placement, receiver)) continue;
            if (synergy.NeedsPartner && !HasPartner(receiver, placement, synergy.Partner, placements)) continue;

            float distance = Vector2Int.Distance(placement.Tile.Cell, receiver.Tile.Cell);
            if (distance > synergy.Radius || distance >= nearest) continue;

            nearest = distance;
            giver = placement;
        }

        return nearest < float.MaxValue;
    }

    private static bool IsLinked(List<SynergyLink> links, SynergySO synergy, Placement giver, Placement receiver)
    {
        SynergyLink candidate = new(synergy, giver, receiver);
        foreach (SynergyLink link in links)
        {
            if (link.IsSame(candidate)) return true;
        }

        return false;
    }

    // 짝 건물, 주는 건물, 받는 건물이 연속한 세 칸을 일직선으로 차지해야 한다
    private static bool HasPartner(Placement receiver, Placement giver, BuildingSO partner, List<Placement> placements)
    {
        Vector2Int step = giver.Tile.Cell - receiver.Tile.Cell;
        if (step.sqrMagnitude != 1) return false;

        foreach (Placement placement in placements)
        {
            if (placement.Source == partner && placement.Tile.Cell == giver.Tile.Cell + step) return true;
        }

        return false;
    }
}
