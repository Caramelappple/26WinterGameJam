using System.IO;
using DevLib.EventChannel;
using DevLib.InputSO;
using DevLib.SoundSystem.Runtime;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

//새 게임을 시작하면 인트로 영상을 보여준다. 끝나거나 건너뛰면 게임 씬을 부른다
public sealed class IntroCutscene : MonoBehaviour
{
    //씬 로더의 페이드가 끝나기 전에 부른 씬은 버려져서 그동안은 건너뛰지 못한다
    private const float SkipDelay = 1f;

    [Header("씬")]
    [SerializeField] private StringEventChannelSO loadChannel;
    [SerializeField] private string gameScene;
    [SerializeField] private UIInputSO input;

    [Header("영상")]
    [SerializeField] private VideoPlayer video;
    [SerializeField] private RawImage screen;
    [Tooltip("StreamingAssets 안의 파일 이름. 영상에는 소리가 없고 페이드 인과 아웃이 들어 있다")]
    [SerializeField] private string videoFile = "Intro.mp4";

    [Header("갈매기")]
    [SerializeField] private SoundClipSO[] gulls;
    [SerializeField] private float gullInterval = 2.5f;

    private RenderTexture _texture;
    private float _startedAt;
    private float _nextGull;
    private int _gullIndex;
    private bool _isDone;

    private void Awake()
    {
        //첫 장면이 준비되기 전에는 뒤의 검은 배경만 보인다
        screen.enabled = false;
        //WebGL은 VideoClip을 재생하지 못해서 주소로 읽는다
        video.source = VideoSource.Url;
        //게임 속도나 일시정지와 상관없이 흘러가야 한다
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        video.url = Path.Combine(Application.streamingAssetsPath, videoFile);
    }

    private void OnEnable()
    {
        input.OnKeyHoldSkip += Skip;
        video.prepareCompleted += HandlePrepared;
        video.loopPointReached += HandleEnded;
        video.errorReceived += HandleError;
    }

    private void OnDisable()
    {
        input.OnKeyHoldSkip -= Skip;
        video.prepareCompleted -= HandlePrepared;
        video.loopPointReached -= HandleEnded;
        video.errorReceived -= HandleError;
    }

    private void Start()
    {
        _startedAt = Time.unscaledTime;
        Sfx.Play(SfxId.Ocean);
        video.Prepare();
    }

    private void Update()
    {
        if (gulls.Length == 0 || Time.unscaledTime < _nextGull) return;

        Sfx.Play(gulls[_gullIndex]);
        _gullIndex = (_gullIndex + 1) % gulls.Length;
        _nextGull = Time.unscaledTime + gullInterval;
    }

    private void OnDestroy()
    {
        if (_texture != null) _texture.Release();
        //갈매기처럼 긴 소리가 게임 씬까지 이어지지 않게 모두 끊는다
        Sfx.StopAll();
    }

    private void HandlePrepared(VideoPlayer player)
    {
        _texture = new RenderTexture((int)player.width, (int)player.height, 0);
        //새 텍스처에 남은 값이 첫 프레임 전에 비치지 않게 검게 지운다
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = _texture;
        GL.Clear(false, true, Color.black);
        RenderTexture.active = previous;

        player.targetTexture = _texture;
        screen.texture = _texture;
        screen.enabled = true;
        player.Play();
    }

    private void HandleEnded(VideoPlayer player) => Finish();

    //영상을 못 읽어도 게임은 시작해야 한다
    private void HandleError(VideoPlayer player, string message)
    {
        Debug.LogWarning($"인트로 영상 재생 실패: {message}");
        DOVirtual.DelayedCall(SkipDelay, Finish).SetLink(gameObject);
    }

    private void Skip()
    {
        if (Time.unscaledTime - _startedAt < SkipDelay) return;

        Finish();
    }

    private void Finish()
    {
        if (_isDone) return;

        _isDone = true;
        loadChannel.Raise(gameScene);
    }
}
