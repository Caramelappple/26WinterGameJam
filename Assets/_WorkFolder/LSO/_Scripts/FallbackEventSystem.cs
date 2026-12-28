using UnityEngine;
using UnityEngine.EventSystems;

public sealed class FallbackEventSystem : MonoBehaviour
{
    [SerializeField] private GameObject eventSystem;

    // Main을 거치지 않고 Island를 바로 플레이할 때만 켠다
    private void Start()
    {
        if (!EventSystem.current) eventSystem.SetActive(true);
    }
}
