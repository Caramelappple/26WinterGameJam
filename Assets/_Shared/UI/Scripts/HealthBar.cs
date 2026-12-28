using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public sealed class HealthBar : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField] private Image fill;
        [SerializeField] private Image ghost;

        [Header("연출")]
        [SerializeField] private float ghostDelay = 0.3f;
        [SerializeField] private float ghostTime = 0.4f;

        public void Set(float current, float max)
        {
            float ratio = Mathf.Clamp01(current / max);
            fill.fillAmount = ratio;
            ghost.DOKill();

            if (ratio >= ghost.fillAmount)
            {
                ghost.fillAmount = ratio;
                return;
            }

            ghost.DOFillAmount(ratio, ghostTime).SetDelay(ghostDelay).SetLink(gameObject);
        }
    }
}
