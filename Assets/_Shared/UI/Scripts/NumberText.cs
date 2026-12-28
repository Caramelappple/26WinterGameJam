using DG.Tweening;
using TMPro;
using UnityEngine;

namespace UI
{
    public sealed class NumberText : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private TMP_Text label;
        [SerializeField] private string format = "{0:N0}";

        [Header("연출")]
        [SerializeField] private float countTime = 0.5f;
        [SerializeField] private float punch = 0.2f;

        private int _shown;

        public void Set(int amount)
        {
            DOTween.Kill(this);
            DOTween.To(() => _shown, Show, amount, countTime)
                .SetTarget(this)
                .SetUpdate(true)
                .SetLink(gameObject);

            label.transform.DOKill(true);
            label.transform.DOPunchScale(Vector3.one * punch, 0.25f).SetUpdate(true).SetLink(gameObject);
        }

        private void Show(int amount)
        {
            _shown = amount;
            label.text = string.Format(format, amount);
        }
    }
}
