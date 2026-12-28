using UnityEngine;

public sealed class Compass : MonoBehaviour
{
    [SerializeField] private RectTransform[] marks;

    private Transform _rig;

    private void Awake() => _rig = FindAnyObjectByType<CameraRig>().transform;

    private void LateUpdate()
    {
        transform.localRotation = Quaternion.Euler(0f, 0f, _rig.eulerAngles.y);

        foreach (RectTransform mark in marks)
            mark.rotation = Quaternion.identity;
    }
}
