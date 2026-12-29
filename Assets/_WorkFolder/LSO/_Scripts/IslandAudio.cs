using DevLib.ServiceLocator;
using UnityEngine;
using UnityEngine.UI;

public sealed class IslandAudio : MonoBehaviour
{
    [SerializeField] private GameObject systemsPrefab;
    [SerializeField] private Button[] buttons;

    private void Start()
    {
        // Main을 거치지 않고 Island만 실행하는 경우에도 같은 믹서와 풀을 쓴다.
        if (!AudioService.Active)
            Instantiate(systemsPrefab, transform);

        foreach (Button button in buttons)
            button.onClick.AddListener(Click);

        Sfx.Play(SfxId.Ocean);
        Sfx.Play(SfxId.Grass);
    }

    private void OnDestroy()
    {
        foreach (Button button in buttons)
            if (button) button.onClick.RemoveListener(Click);

        // Main의 오디오 풀은 섬을 떠난 뒤에도 살아 있다.
        Sfx.StopAll();
    }

    private static void Click() => Sfx.Play(SfxId.MenuClick);
}
