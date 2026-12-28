using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(Selectable))]
    public sealed class HoverSelect : MonoBehaviour, IPointerEnterHandler
    {
        private Selectable _selectable;

        private void Awake() => _selectable = GetComponent<Selectable>();

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_selectable.IsInteractable()) return;

            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
