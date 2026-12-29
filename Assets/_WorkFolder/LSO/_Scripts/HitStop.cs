using DG.Tweening;
using UnityEngine;

// 맞는 순간 시간을 아주 잠깐 멈춘다
public static class HitStop
{
    // 일시정지(0)와 구분하려고 0은 쓰지 않는다
    private const float Scale = 0.05f;
    private const float Duration = 0.04f;
    // 집중 사격 때 게임이 계속 느려지지 않게 쉬는 시간
    private const float Rest = 0.08f;

    private static float _readyTime;
    private static float _gameSpeed;

    public static void Play()
    {
        if (Time.timeScale < 1f || Time.unscaledTime < _readyTime) return;

        _readyTime = Time.unscaledTime + Duration + Rest;
        _gameSpeed = Time.timeScale;
        Time.timeScale = Scale;
        DOVirtual.DelayedCall(Duration, Resume);
    }

    // 그 사이에 일시정지했으면 그대로 둔다
    private static void Resume()
    {
        if (Time.timeScale == Scale)
            Time.timeScale = _gameSpeed;
    }
}
