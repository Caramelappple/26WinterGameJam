using System.Collections.Generic;
using CombatSystem;
using UnityEngine;

[RequireComponent(typeof(HealthComponent))]
public sealed class Lighthouse : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private Economy economy;
    [SerializeField] private RaidSystem raidSystem;

    [Header("수리")]
    [SerializeField] private int repairCost = 12;
    [SerializeField, Min(0)] private int repairCostPerStage = 6;
    [SerializeField] private float repairAmount = 6f;
    [SerializeField, Min(0.1f)] private float battleCooldown = 5f;
    [SerializeField, Min(0f)] private float cooldownPerStage = 1f;

    [Header("공격")]
    [SerializeField] private BuildingSO source;
    [SerializeField] private Turret turret;

    private float _readyTime;

    [field: SerializeField] public HealthComponent Health { get; private set; }
    public BuildingSO Source => source;
    public IslandTile Tile { get; private set; }
    public BuildingStats Stats => new(0, source.Range, source.Damage, source.Delay, 0f);
    public int RepairCost => repairCost + (raidSystem.StageNumber - 1) * repairCostPerStage;
    public float RepairAmount => repairAmount;
    public float RepairCooldown => battleCooldown + (raidSystem.StageNumber - 1) * cooldownPerStage;
    // 0에서 시작해 1이 되면 다시 수리할 수 있다
    public float CooldownProgress => Mathf.Clamp01(1f - (_readyTime - Time.time) / RepairCooldown);
    public bool CanRepair => CooldownProgress >= 1f && Health.CurrentHealth < Health.MaxHealth && economy.Coins >= RepairCost;

    private void OnEnable() => raidSystem.OnChanged += HandleRaidChanged;

    private void OnDisable() => raidSystem.OnChanged -= HandleRaidChanged;

    private void HandleRaidChanged()
    {
        if (!raidSystem.IsBattle)
            _readyTime = 0f;
    }

    private void Start()
    {
        island.TryGetTile(transform.position, out IslandTile tile);
        tile.SetLighthouse(this);
        Tile = tile;
        //타일 높이는 옆 산비탈의 가장 높은 지점이라 그대로 쓰면 받침이 뜬다
        transform.position = new Vector3(tile.Position.x, transform.position.y, tile.Position.z);
    }

    public Turret Arm(IReadOnlyList<Enemy> enemies)
    {
        turret.Arm(source, Stats, enemies, transform.position);
        return turret;
    }

    public void Repair()
    {
        if (!CanRepair) return;

        // 코인과 체력이 바뀌며 HUD가 갱신되므로 쿨타임을 먼저 건다
        if (raidSystem.IsBattle)
            _readyTime = Time.time + RepairCooldown;

        economy.Spend(RepairCost);
        Health.CurrentHealth += repairAmount;
        Sfx.Play(SfxId.Repair);
    }
}
