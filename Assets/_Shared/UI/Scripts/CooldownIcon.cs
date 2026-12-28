using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class CooldownIcon : MonoBehaviour
    {
        [SerializeField] private Image overlay;

        public bool IsCooling => overlay.fillAmount > 0f;

        public void Play(float duration)
        {
            overlay.DOKill();
            overlay.fillAmount = 1f;
            overlay.DOFillAmount(0f, duration).SetEase(Ease.Linear).SetLink(gameObject);
        }
    }
}
