using DevLib.ServiceLocator;
using UnityEngine;
using UnityEngine.UI;

public sealed class IslandAudio : MonoBehaviour
{
    [SerializeField] private GameObject systemsPrefab;
    [SerializeField] private Button[] buttons;

    // 새소리의 난수가 섬 생성이나 명중 판정에 영향을 주지 않게 한다.
    private readonly System.Random _random = new();
    private DayCycle _cycle;
    private float _phaseTime;
    private float _birdWait;

    private void Start()
    {
        // Main을 거치지 않고 Island만 실행하는 경우에도 같은 믹서와 풀을 쓴다.
        if (!AudioService.Active)
            Instantiate(systemsPrefab, transform);

        foreach (Button button in buttons)
            button.onClick.AddListener(Click);

        Sfx.Play(SfxId.Ocean);
        Sfx.Play(SfxId.Grass);

        _cycle = DayCycle.Instance;
        _cycle.OnNightChanged += ChangeBirds;
        // 첫 아침은 전환 이벤트가 없어서 직접 부른다.
        ResetBirds(_cycle.IsNight);
    }

    private void Update()
    {
        _phaseTime += Time.deltaTime;
        if (!_cycle.IsNight && _phaseTime > _cycle.Data.MorningLength) return;

        _birdWait -= Time.deltaTime;
        if (_birdWait > 0f) return;

        Sfx.Play(_cycle.IsNight ? SfxId.Owl : SfxId.Seagull);
        _birdWait = Range(_cycle.Data.BirdInterval.x, _cycle.Data.BirdInterval.y);
    }

    private void OnDestroy()
    {
        if (_cycle) _cycle.OnNightChanged -= ChangeBirds;

        foreach (Button button in buttons)
            if (button) button.onClick.RemoveListener(Click);

        // Main의 오디오 풀은 섬을 떠난 뒤에도 살아 있다.
        Sfx.StopAll();
    }

    private static void Click() => Sfx.Play(SfxId.MenuClick);

    private void ChangeBirds(bool isNight)
    {
        ResetBirds(isNight);
        // 밤 전환은 해가 지기 시작할 때 알려 온다.
        if (isNight && _random.NextDouble() < _cycle.Data.CrowChance)
            Sfx.Play(SfxId.Crow);
    }

    // 부엉이의 첫 울음은 다 어두워진 뒤로 미룬다.
    private void ResetBirds(bool isNight)
    {
        _phaseTime = 0f;
        _birdWait = (isNight ? _cycle.Data.FadeTime : 0f) + Range(2f, 6f);
    }

    private float Range(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());
}
