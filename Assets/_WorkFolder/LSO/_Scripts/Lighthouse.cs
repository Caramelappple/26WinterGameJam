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
        //타일 높이는 옆 산비탈의 가장 높은 지점이라 그대로 쓰면 받침이 뜬다
        transform.position = new Vector3(tile.Position.x, transform.position.y, tile.Position.z);
    }

    public void Repair()
    {
        if (!CanRepair) return;

        economy.Spend(repairCost);
        Health.CurrentHealth += repairAmount;
    }
}
