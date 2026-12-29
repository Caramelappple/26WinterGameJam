using Cysharp.Threading.Tasks;
using UnityEngine;

//습격과 습격 사이의 상태를 저장하고, 저장이 있으면 그 자리에서 이어 시작한다
public sealed class RunSaver : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private Island island;
    [SerializeField] private BuildSystem buildSystem;
    [SerializeField] private BuildController buildController;
    [SerializeField] private Economy economy;
    [SerializeField] private Lighthouse lighthouse;
    [SerializeField] private RaidSystem raidSystem;
    [SerializeField] private StageSystem stageSystem;

    private bool _isDirty;

    private async UniTaskVoid Start()
    {
        //등대가 자리를 잡고 풀이 심어진 뒤에 되돌린다
        await UniTask.DelayFrame(2, cancellationToken: destroyCancellationToken);
        if (SaveStorage.TryRead(out SaveData data))
            Load(data);

        //되돌리기 전에 구독하면 처음 상태가 저장을 덮어쓴다
        economy.OnChanged += MarkDirty;
        raidSystem.OnChanged += MarkDirty;
        lighthouse.Health.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDestroy()
    {
        economy.OnChanged -= MarkDirty;
        raidSystem.OnChanged -= MarkDirty;
        lighthouse.Health.OnHealthChanged -= HandleHealthChanged;
    }

    //값이 다 바뀐 뒤에 쓰려고 프레임 끝에 모아서 저장한다
    private void LateUpdate()
    {
        if (!_isDirty) return;

        _isDirty = false;
        if (raidSystem.IsWon || raidSystem.IsLost)
            SaveStorage.Delete();
        else if (raidSystem.IsReady)
            Save();
    }

    private void MarkDirty() => _isDirty = true;

    private void HandleHealthChanged(float before, float current, float max) => MarkDirty();

    private void Save()
    {
        SaveData data = new()
        {
            Coins = economy.Coins,
            Health = lighthouse.Health.CurrentHealth
        };
        stageSystem.Write(data);
        raidSystem.Write(data);

        foreach (Placement placement in economy.Placements)
        {
            Building building = placement.Tile.Building;
            data.Buildings.Add(new BuildingSave
            {
                Name = placement.Source.name,
                Cell = placement.Tile.Cell,
                Yaw = building.transform.eulerAngles.y,
                Price = building.Price
            });
        }

        SaveStorage.Write(data);
    }

    // 건물이 설 땅이 있어야 해서 섬부터 넓힌다
    private void Load(SaveData data)
    {
        stageSystem.Restore(data.Stage, data.Seeds);

        foreach (BuildingSave saved in data.Buildings)
        {
            BuildingSO source = FindBuilding(saved.Name);
            if (source && island.TryGetTile(saved.Cell, out IslandTile tile))
                buildSystem.Restore(tile, source, Quaternion.Euler(0f, saved.Yaw, 0f), saved.Price);
        }

        economy.Restore(data.Coins, data.Wave + 1);
        lighthouse.Health.CurrentHealth = data.Health;
        raidSystem.Restore(data);
    }

    private BuildingSO FindBuilding(string buildingName)
    {
        foreach (BuildingSO source in buildController.Buildings)
        {
            if (source.name == buildingName) return source;
        }

        return null;
    }
}
