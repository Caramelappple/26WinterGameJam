using System.Collections.Generic;
using DevLib.SoundSystem.Runtime;
using UnityEngine;

// 프리팹과 라이브러리에 저장되는 번호이므로 새 효과음은 새 번호로 추가한다.
public enum SfxId
{
    Arrow = 0, Cannon = 1, Catapult = 2, EnemyHit = 3, Sink = 4, LighthouseHit = 5,
    Select = 6, RotateLeft = 7, RotateRight = 8, Build = 9, Invalid = 10, Synergy = 11,
    Repair = 12, Coin = 13, Income = 14, Victory = 15, Defeat = 16,
    MenuHover = 17, MenuClick = 18, Ocean = 19, Wind = 20, Grass = 21, RubbleCrash = 22,
    AirshipExplosion = 23, BombExplosion = 24, Seagull = 25, Crow = 26, Owl = 27
}

[CreateAssetMenu(menuName = "SO/Audio/SFX Library")]
public sealed class SfxLibrary : ScriptableObject
{
    [System.Serializable]
    public sealed class Entry
    {
        public SfxId sound;
        [Tooltip("여러 클립은 순서대로 재생한다. 반복음은 한 개만 지정한다.")]
        public SoundClipSO[] clips;
        [Min(0f), Tooltip("같은 효과음의 최소 재생 간격(초)")]
        public float interval;
    }

    [SerializeField] private Entry[] entries;
    public IReadOnlyList<Entry> Entries => entries;
}
