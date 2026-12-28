using DG.Tweening;
using TMPro;
using UnityEngine;

namespace UI
{
    public sealed class InteractPrompt : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private Transform view;
        [SerializeField] private TMP_Text label;

        [Header("문구")]
        [SerializeField] private string message = "E 누르기";

        private void Awake()
        {
            label.text = message;
            view.gameObject.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            view.gameObject.SetActive(true);
            view.DOKill();
            view.localScale = Vector3.zero;
            view.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetLink(view.gameObject);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            view.gameObject.SetActive(false);
        }
    }
}
