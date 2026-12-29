using UI;
using UnityEngine;

//처음 플레이할 때만 튜토리얼 창을 띄운다
public sealed class TutorialPopup : MonoBehaviour
{
    private const string SeenKey = SaveStorage.TutorialSeenKey;

    [Header("연결")]
    [SerializeField] private UIManager manager;
    [SerializeField] private UIPanel panel;

    private void OnEnable() => panel.OnClosed += MarkSeen;

    private void OnDisable() => panel.OnClosed -= MarkSeen;

    private void Start()
    {
        if (!PlayerPrefs.HasKey(SeenKey))
            manager.Open(panel);
    }

    //닫기 전에 게임을 끄면 다음에 다시 보여준다
    private void MarkSeen()
    {
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.Save();
    }
}
