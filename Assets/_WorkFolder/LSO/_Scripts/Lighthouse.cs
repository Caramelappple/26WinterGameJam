using CombatSystem;
using UnityEngine;

[RequireComponent(typeof(HealthComponent))]
public sealed class Lighthouse : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private Economy economy;

    [Header("수리")]
    [SerializeField] private int repairCost = 12;
    [SerializeField] private float repairAmount = 6f;

    [field: SerializeField] public HealthComponent Health { get; private set; }
    public int RepairCost => repairCost;
    public float RepairAmount => repairAmount;
    public bool CanRepair => Health.CurrentHealth < Health.MaxHealth && economy.Coins >= repairCost;

    private void Start()
    {
        island.TryGetTile(transform.position, out IslandTile tile);
        tile.Reserve();
        transform.position = tile.Position;
    }

    public void Repair()
    {
        if (!CanRepair) return;

        economy.Spend(repairCost);
        Health.CurrentHealth += repairAmount;
    }
}
