using DG.Tweening;
using UnityEngine;

//건물이 한꺼번에 무너져도 트윈 자리가 모자라지 않게 미리 잡아둔다
public static class TweenCapacity
{
    private const int Tweeners = 500;
    private const int Sequences = 200;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Reserve() => DOTween.SetTweensCapacity(Tweeners, Sequences);
}
