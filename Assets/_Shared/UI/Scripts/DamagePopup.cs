using DG.Tweening;
using Systems;
using TMPro;
using UnityEngine;

namespace UI
{
    public sealed class DamagePopup : MonoBehaviour, IPoolable
    {
        [Header("연결")]
        [SerializeField] private PoolItemSO poolItem;
        [SerializeField] private TextMeshPro label;

        [Header("연출")]
        [SerializeField] private float rise = 1f;
        [SerializeField] private float lifeTime = 0.8f;

        public PoolItemSO Item => poolItem;
        public GameObject GameObject => gameObject;

        public void ResetItem()
        {
            transform.DOKill();
            transform.localScale = Vector3.one;
            label.alpha = 1f;
        }

        public void Show(Vector3 position, int damage) => Show(position, damage.ToString(), Color.white);

        public void Show(Vector3 position, string message, Color color)
        {
            transform.position = position;
            label.text = message;
            label.color = color;

            DOTween.Sequence()
                .Append(transform.DOPunchScale(Vector3.one * 0.5f, 0.2f))
                .Join(transform.DOMoveY(position.y + rise, lifeTime).SetEase(Ease.OutCubic))
                .Insert(lifeTime * 0.5f, DOTween.To(() => label.alpha, alpha => label.alpha = alpha, 0f, lifeTime * 0.5f))
                .SetTarget(transform)
                .OnComplete(() => PoolManager.Instance.Push(this));
        }
    }
}
