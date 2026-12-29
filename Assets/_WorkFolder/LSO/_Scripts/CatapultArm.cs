using DG.Tweening;
using UnityEngine;

public sealed class CatapultArm : MonoBehaviour
{
    private const float ThrownAngle = 60f;
    private const float SwingTime = 0.1f;
    private const float ReturnTime = 0.35f;

    [SerializeField] private Transform arm;

    private Sequence _sequence;

    public void Throw()
    {
        _sequence?.Kill();
        arm.localRotation = Quaternion.identity;
        _sequence = DOTween.Sequence()
            .Append(arm.DOLocalRotate(new Vector3(ThrownAngle, 0f, 0f), SwingTime).SetEase(Ease.InQuad))
            .Append(arm.DOLocalRotate(Vector3.zero, ReturnTime).SetEase(Ease.OutQuad))
            .SetLink(gameObject);
    }
}
