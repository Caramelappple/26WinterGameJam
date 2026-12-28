using DevLib.InputSO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class TabView : MonoBehaviour, IFirstSelect
    {
        private const float CurrentScale = 1.3f;
        private static readonly Color DimColor = new(1f, 1f, 1f, 0.35f);

        [Header("탭")]
        [SerializeField] private GameObject[] pages;
        [SerializeField] private string[] titles;
        [SerializeField] private Selectable[] defaults;
        [SerializeField] private Image[] icons;

        [Header("연결")]
        [SerializeField] private UIInputSO input;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;

        private CanvasGroup _canvasGroup;
        private int _index;

        public Selectable FirstSelected => defaults[_index].IsInteractable() ? defaults[_index] : nextButton;

        private void Awake() => _canvasGroup = GetComponent<CanvasGroup>();

        private void OnEnable()
        {
            prevButton.onClick.AddListener(ShowPrev);
            nextButton.onClick.AddListener(ShowNext);
            input.OnKeyPressPrevTab += HandlePrevKey;
            input.OnKeyPressNextTab += HandleNextKey;
            Refresh();
        }

        private void OnDisable()
        {
            prevButton.onClick.RemoveListener(ShowPrev);
            nextButton.onClick.RemoveListener(ShowNext);
            input.OnKeyPressPrevTab -= HandlePrevKey;
            input.OnKeyPressNextTab -= HandleNextKey;
        }

        public void ShowPrev() => Move(-1);

        public void ShowNext() => Move(1);

        private void HandlePrevKey()
        {
            if (!_canvasGroup.interactable) return;

            ShowPrev();
            SelectDefault();
        }

        private void HandleNextKey()
        {
            if (!_canvasGroup.interactable) return;

            ShowNext();
            SelectDefault();
        }

        private void Move(int step)
        {
            _index = (_index + step + pages.Length) % pages.Length;
            Refresh();
        }

        private void SelectDefault() => EventSystem.current.SetSelectedGameObject(FirstSelected.gameObject);

        private void Refresh()
        {
            for (int i = 0; i < pages.Length; i++)
            {
                bool current = i == _index;
                pages[i].SetActive(current);
                icons[i].color = current ? Color.white : DimColor;
                icons[i].transform.localScale = Vector3.one * (current ? CurrentScale : 1f);
            }

            titleText.text = titles[_index];
        }
    }
}
