using DG.Tweening;
using UnityEngine;

public sealed class ShipWheel : MonoBehaviour
{
    [Header("회전")]
    [Tooltip("한 번에 도는 각도")]
    [SerializeField] private float minTurn = 60f;
    [SerializeField] private float maxTurn = 300f;
    [Tooltip("1초에 도는 평균 각도")]
    [SerializeField] private float turnSpeed = 150f;
    [Tooltip("다음 회전까지 쉬는 최대 시간")]
    [SerializeField] private float maxPause = 0.5f;

    private void Start() => Turn();

    private void Turn()
    {
        float angle = Random.Range(minTurn, maxTurn);
        float side = Random.value < 0.5f ? -1f : 1f;

        transform.DOLocalRotate(Vector3.up * (angle * side), angle / turnSpeed, RotateMode.LocalAxisAdd)
            .SetEase(Ease.InOutSine)
            .SetDelay(Random.Range(0f, maxPause))
            .SetLink(gameObject)
            .OnComplete(Turn);
    }
}
