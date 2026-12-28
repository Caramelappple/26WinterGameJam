using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class BuildingButton : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private BuildingSO source;
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject highlight;

    private Button _button;

    public event Action<BuildingSO> OnClicked;

    public BuildingSO Source => source;

    private void Awake() => _button = GetComponent<Button>();

    private void OnEnable() => _button.onClick.AddListener(HandleClick);

    private void OnDisable() => _button.onClick.RemoveListener(HandleClick);

    public void Refresh(bool isSelected)
    {
        label.text = $"{source.BuildingName}\n{source.Cost} 코인";
        highlight.SetActive(isSelected);
    }

    private void HandleClick() => OnClicked?.Invoke(source);
}
