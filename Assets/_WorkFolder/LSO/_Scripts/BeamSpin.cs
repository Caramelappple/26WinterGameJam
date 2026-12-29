using UnityEngine;

public sealed class BeamSpin : MonoBehaviour
{
    [Tooltip("1초에 도는 각도")]
    [SerializeField] private float speed = 24f;

    private void Update() => transform.Rotate(0f, speed * Time.deltaTime, 0f, Space.World);
}
