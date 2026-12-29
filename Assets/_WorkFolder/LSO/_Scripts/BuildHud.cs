using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.UI;

public sealed class BuildHud : MonoBehaviour
{
    private const int SlotsPerPage = 5;
    private const float RingTime = 0.4f;
    private const float HurtPunch = 0.35f;
    private const float HurtTime = 0.3f;
    private const float ArrowShift = 6f;
    private const float ArrowTime = 0.5f;
    private const float HiddenIconAlpha = 0.35f;
    private const float IconFadeTime = 0.1f;
#if UNITY_EDITOR
    private const int MaxGameSpeed = 5;
#else
    private const int MaxGameSpeed = 3;
#endif

    [Header("연결")]
    [SerializeField] private Economy economy;
    [SerializeField] private BuildSystem buildSystem;
    [SerializeField] private BuildController controller;
    [SerializeField] private UIManager uiManager;

    [Header("UI 표시")]
    [SerializeField] private CanvasGroup hudContents;
    [SerializeField] private UnityEngine.UI.Button hudToggleButton;
    [SerializeField] private SynergyView synergyView;
    [SerializeField] private UnityEngine.UI.Button lineToggleButton;
    [SerializeField] private Graphic lineIcon;
    [SerializeField] private Button speedButton;
    [SerializeField] private TMP_Text speedLabel;

    [Header("건설 바")]
    [SerializeField] private BuildingButton buttonPrefab;
    [SerializeField] private Transform slotRow;
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;

    [Header("상단")]
    [SerializeField] private TMP_Text coinLabel;
    [SerializeField] private TMP_Text incomeLabel;
    [SerializeField] private TMP_Text waveLabel;

    [Header("정보창")]
    [SerializeField] private GameObject infoPanel;
    [SerializeField] private Image infoIcon;
    [SerializeField] private TMP_Text infoLabel;

    [Header("습격")]
    [SerializeField] private RaidSystem raidSystem;
    [SerializeField] private StageSystem stageSystem;
    [SerializeField] private Button dayButton;
    [SerializeField] private TMP_Text dayLabel;
    [SerializeField] private RectTransform dayArrows;
    [SerializeField] private StageClearBanner clearBanner;

    [Header("등대")]
    [SerializeField] private Lighthouse lighthouse;
    [SerializeField] private Button repairButton;
    [SerializeField] private TMP_Text healthLabel;
    [SerializeField] private TMP_Text repairLabel;
    [SerializeField] private Image healthRing;
    [SerializeField] private Color hurtColor = new(1f, 0.25f, 0.2f);
    [SerializeField] private Image cooldownRing;

    private readonly List<SynergyLink> _added = new();
    private readonly List<BuildingButton> _buttons = new();
    private readonly StringBuilder _text = new();

    private BuildingSO _selected;
    private IslandTile _hovered;
    private Building _picked;
    private Lighthouse _pickedLighthouse;
    private Tween _arrowTween;
    private Graphic _arrowGraphic;
    private int _page;
    private int _gameSpeed = 1;

    private void Awake()
    {
        _arrowGraphic = dayArrows.GetComponent<Graphic>();
        CreateButtons();
        ShowPage(0);
    }

    private void CreateButtons()
    {
        IReadOnlyList<BuildingSO> buildings = controller.Buildings;

        for (int i = 0; i < buildings.Count; i++)
        {
            BuildingButton button = Instantiate(buttonPrefab, slotRow);
            button.Initialize(buildings[i], i % SlotsPerPage > 0);
            _buttons.Add(button);
        }
    }

    private void ShowPage(int page)
    {
        int lastPage = (_buttons.Count - 1) / SlotsPerPage;
        _page = Mathf.Clamp(page, 0, lastPage);

        for (int i = 0; i < _buttons.Count; i++)
            _buttons[i].gameObject.SetActive(i / SlotsPerPage == _page);

        prevButton.interactable = _page > 0;
        nextButton.interactable = _page < lastPage;
    }

    private void ShowPrevPage() => ShowPage(_page - 1);

    private void ShowNextPage() => ShowPage(_page + 1);

    private void OnEnable()
    {
        economy.OnChanged += Refresh;
        controller.OnSelected += HandleSelected;
        controller.OnHovered += HandleHovered;
        controller.OnPicked += HandlePicked;
        controller.OnLighthousePicked += HandleLighthousePicked;
        dayButton.onClick.AddListener(raidSystem.StartRaid);
        repairButton.onClick.AddListener(lighthouse.Repair);
        prevButton.onClick.AddListener(ShowPrevPage);
        nextButton.onClick.AddListener(ShowNextPage);
        hudToggleButton.onClick.AddListener(ToggleHud);
        lineToggleButton.onClick.AddListener(ToggleLines);
        speedButton.onClick.AddListener(ChangeSpeed);
        raidSystem.OnChanged += Refresh;
        raidSystem.OnStageCleared += clearBanner.Show;
        lighthouse.Health.OnHealthChanged += HandleHealthChanged;
        lighthouse.Health.OnDamaged += HandleDamaged;

        foreach (BuildingButton button in _buttons)
            button.OnClicked += controller.ToggleSelection;
    }

    private void OnDisable()
    {
        economy.OnChanged -= Refresh;
        controller.OnSelected -= HandleSelected;
        controller.OnHovered -= HandleHovered;
        controller.OnPicked -= HandlePicked;
        controller.OnLighthousePicked -= HandleLighthousePicked;
        dayButton.onClick.RemoveListener(raidSystem.StartRaid);
        repairButton.onClick.RemoveListener(lighthouse.Repair);
        prevButton.onClick.RemoveListener(ShowPrevPage);
        nextButton.onClick.RemoveListener(ShowNextPage);
        hudToggleButton.onClick.RemoveListener(ToggleHud);
        lineToggleButton.onClick.RemoveListener(ToggleLines);
        speedButton.onClick.RemoveListener(ChangeSpeed);
        raidSystem.OnChanged -= Refresh;
        raidSystem.OnStageCleared -= clearBanner.Show;
        lighthouse.Health.OnHealthChanged -= HandleHealthChanged;
        lighthouse.Health.OnDamaged -= HandleDamaged;

        foreach (BuildingButton button in _buttons)
            button.OnClicked -= controller.ToggleSelection;
    }

    private void Start()
    {
        MoveArrows();
        Refresh();
    }

    private void ToggleHud()
    {
        bool isHidden = !uiManager.IsHudHidden;
        uiManager.SetHudHidden(isHidden);
        hudContents.alpha = isHidden ? 0f : 1f;
        hudContents.interactable = !isHidden;
        hudContents.blocksRaycasts = !isHidden;

        if (isHidden)
            controller.Deselect();
    }

    // 꺼진 상태는 아이콘을 흐리게 해서 알려준다
    private void ToggleLines() => lineIcon.CrossFadeAlpha(synergyView.ToggleLines() ? HiddenIconAlpha : 1f, IconFadeTime, true);

    private void ChangeSpeed()
    {
        _gameSpeed = _gameSpeed % MaxGameSpeed + 1;
        uiManager.SetGameSpeed(_gameSpeed);
        speedLabel.text = $"x{_gameSpeed}";
    }

    private void MoveArrows()
    {
        float x = dayArrows.anchoredPosition.x;
        dayArrows.anchoredPosition += Vector2.left * ArrowShift;
        _arrowTween = dayArrows.DOAnchorPosX(x + ArrowShift, ArrowTime)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    // 쿨타임은 끝나도 이벤트가 없어서 매 프레임 확인한다
    private void Update() => RefreshRepair();

    private void RefreshRepair()
    {
        cooldownRing.fillAmount = lighthouse.CooldownProgress;
        repairButton.interactable = !raidSystem.IsLost && lighthouse.CanRepair;
    }

    private void HandleSelected(BuildingSO source)
    {
        _selected = source;

        int index = _buttons.FindIndex(button => button.Source == source);
        if (index >= 0)
            ShowPage(index / SlotsPerPage);

        Refresh();
    }

    private void HandleHovered(IslandTile tile)
    {
        _hovered = tile;
        RefreshInfo();
    }

    private void HandlePicked(Building building)
    {
        _picked = building;
        RefreshInfo();
    }

    private void HandleLighthousePicked(Lighthouse picked)
    {
        _pickedLighthouse = picked;
        RefreshInfo();
    }

    private void Refresh()
    {
        foreach (BuildingButton button in _buttons)
            button.Refresh(economy.GetPrice(button.Source), button.Source == _selected);

        RefreshEconomy();
        RefreshRaid();
        RefreshLighthouse();
        RefreshInfo();
    }

    private void HandleHealthChanged(float before, float current, float max) => RefreshLighthouse();

    //체력 숫자가 붉게 튄다
    private void HandleDamaged(float damage)
    {
        healthLabel.transform.DOKill(true);
        healthLabel.transform.DOPunchScale(Vector3.one * HurtPunch, HurtTime).SetLink(gameObject);
        healthLabel.DOKill(true);
        healthLabel.DOColor(hurtColor, HurtTime * 0.5f).SetLoops(2, LoopType.Yoyo).SetLink(gameObject);
    }

    private void RefreshEconomy()
    {
        coinLabel.text = economy.Coins.ToString();
        incomeLabel.text = $"+{economy.NextIncome}";
        waveLabel.text = $"STAGE {stageSystem.Number}   WAVE {economy.Day} / {raidSystem.WaveCount}";
    }

    private void RefreshRaid()
    {
        bool isReady = raidSystem.IsReady;
        dayButton.interactable = isReady;
        dayLabel.text = GetRaidText();

        // 글자와 화살표는 버튼의 타겟 그래픽이 아니라서 같은 색을 직접 입힌다
        ColorBlock colors = dayButton.colors;
        Color tint = (isReady ? colors.normalColor : colors.disabledColor) * colors.colorMultiplier;
        dayLabel.CrossFadeColor(tint, colors.fadeDuration, true, true);
        _arrowGraphic.CrossFadeColor(tint, colors.fadeDuration, true, true);

        // 왕복의 중간 지점이 화살표의 원래 위치
        if (isReady)
            _arrowTween?.Play();
        else
            _arrowTween?.Goto(ArrowTime * 0.5f);
    }

    private string GetRaidText()
    {
        if (raidSystem.IsWon) return "VICTORY";
        if (raidSystem.IsLost) return "DEFEAT";
        if (raidSystem.IsStageCleared) return "STAGE CLEAR";

        return raidSystem.IsBattle ? "IN BATTLE" : "START WAVE";
    }

    private void RefreshLighthouse()
    {
        RefreshRepair();
        healthLabel.text = $"{lighthouse.Health.CurrentHealth:0}/{lighthouse.Health.MaxHealth:0}";
        healthRing.DOKill();
        healthRing.DOFillAmount(lighthouse.Health.CurrentHealth / lighthouse.Health.MaxHealth, RingTime).SetLink(gameObject);

        bool isDamaged = lighthouse.Health.CurrentHealth < lighthouse.Health.MaxHealth;
        repairLabel.text = isDamaged ? $"수리 {lighthouse.RepairCost} 코인 (+{lighthouse.RepairAmount:0})" : "";
    }

    // 고른 건물, 지어진 건물, 배치 미리보기, 선택한 건물 순으로 보여준다
    private void RefreshInfo()
    {
        Building building = _picked ? _picked : _hovered?.Building;
        BuildingSO source = _pickedLighthouse ? _pickedLighthouse.Source : building ? building.Source : _selected;
        infoPanel.SetActive(source);
        if (!source) return;

        infoIcon.sprite = source.Icon;
        infoIcon.enabled = source.Icon;
        _text.Clear();

        if (_pickedLighthouse)
            WriteLighthouse();
        else if (building)
            WriteBuilding(building);
        else if (_hovered is not null)
            WritePreview();
        else
            WriteSelected();

        infoLabel.text = _text.ToString();
    }

    private void WriteSelected()
    {
        _text.Append($"{_selected.BuildingName}\n");
        WriteStats(_selected, new BuildingStats(_selected.Income, _selected.Range, _selected.Damage, _selected.Delay, 0f));
        WriteDescription(_selected);
        WriteSynergies(_selected);
    }

    private void WriteLighthouse()
    {
        BuildingSO source = _pickedLighthouse.Source;
        _text.Append($"{source.BuildingName} · {_pickedLighthouse.Tile.Terrain.TerrainName}\n");
        WriteStats(source, _pickedLighthouse.Stats);
        WriteDescription(source);
    }

    private void WriteBuilding(Building building)
    {
        _text.Append($"{building.Source.BuildingName} · {building.Tile.Terrain.TerrainName}\n");
        WriteStats(building.Source, economy.GetStats(building));
        WriteDescription(building.Source);
        WriteSynergies(building.Source, showRange: building == _picked);
    }

    private void WriteSynergies(BuildingSO source, bool showRange = false, bool showNewConnections = false)
    {
        foreach (SynergySO synergy in economy.Synergies)
        {
            // 시너지는 효과를 주는 건물에 표시하고, 주는 쪽이 공격 시설 전체면 받는 건물에 표시한다.
            BuildingSO owner = synergy.AnyGiver ? synergy.Receiver : synergy.Giver;
            if (owner != source) continue;

            string color = ColorUtility.ToHtmlStringRGB(synergy.Color);
            _text.Append($"\n<color=#{color}>{synergy.Label}");
            if (showRange)
                _text.Append($" (범위 {synergy.Radius:0.#})");
            if (synergy.Limit > 1)
                _text.Append($" (최대 {synergy.Limit}기)");
            if (showNewConnections)
            {
                int connections = 0;
                foreach (SynergyLink link in _added)
                {
                    if (link.Synergy == synergy)
                        connections++;
                }

                if (connections > 1)
                    _text.Append($" (연결 {connections}개)");
            }

            _text.Append("</color>");
        }
    }

    private void WriteDescription(BuildingSO source)
    {
        if (source.CostGrowth > 0f)
            _text.Append($"\n지을 때마다 가격 +{source.CostGrowth * 100f:0}%");

        if (!string.IsNullOrEmpty(source.Description))
            _text.Append($"\n{source.Description}");
    }

    private void WritePreview()
    {
        _text.Append($"{_selected.BuildingName} · {_hovered.Terrain.TerrainName}\n");

        BuildResult result = buildSystem.Evaluate(_hovered, _selected);
        if (result != BuildResult.Success)
        {
            _text.Append($"<color=#FFB29E>{BuildController.GetMessage(result)}</color>");
            return;
        }

        BuildingStats stats = economy.Preview(_selected, _hovered, _added, out _);
        WriteStats(_selected, stats);
        WriteDescription(_selected);
        WriteSynergies(_selected, showNewConnections: true);
    }

    private void WriteStats(BuildingSO source, BuildingStats stats)
    {
        if (!source.IsAttacker)
        {
            _text.Append($"하루 수입 {stats.Income:+0;-0;+0}");
            int synergyIncome = stats.Income - source.Income;
            if (synergyIncome != 0)
                _text.Append($" (시너지 {synergyIncome:+0;-0})");
            return;
        }

        _text.Append($"사거리 {stats.Range:0.0} · 피해 {stats.Damage:0}\n{stats.Delay:0.00}초마다 발사");

        if (source.SplashRadius > 0f)
            _text.Append($"\n주변 피해 {source.SplashDamage:0} (반경 {source.SplashRadius:0.#})");

        if (stats.FirstHit > 0f)
            _text.Append($"\n첫 타격 +{stats.FirstHit:0}");
    }
}
