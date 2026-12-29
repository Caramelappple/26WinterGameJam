using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 버튼의 색 전환은 그래픽 하나만 바꾸므로, 아이콘은 여기서 같이 바꾼다
public sealed class SelectTint : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Graphic icon;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = Color.white;

    private void OnDisable() => icon.color = normalColor;

    public void OnSelect(BaseEventData eventData) => icon.color = selectedColor;

    public void OnDeselect(BaseEventData eventData) => icon.color = normalColor;
}
