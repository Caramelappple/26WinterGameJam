using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class BuildingButton : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject divider;
    [SerializeField] private GameObject highlight;

    private Button _button;

    public event Action<BuildingSO> OnClicked;

    public BuildingSO Source { get; private set; }

    private void Awake() => _button = GetComponent<Button>();

    private void OnEnable() => _button.onClick.AddListener(HandleClick);

    private void OnDisable() => _button.onClick.RemoveListener(HandleClick);

    public void Initialize(BuildingSO source, bool hasDivider)
    {
        Source = source;
        icon.sprite = source.Icon;
        divider.SetActive(hasDivider);
    }

    public void Refresh(int price, bool isSelected)
    {
        label.text = price.ToString();
        highlight.SetActive(isSelected);
    }

    private void HandleClick() => OnClicked?.Invoke(Source);
}
