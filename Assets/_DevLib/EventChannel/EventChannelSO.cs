using System;
using UnityEngine;

namespace DevLib.EventChannel
{
    [CreateAssetMenu(fileName = "Event channel", menuName = "Lib/Event/Void", order = 0)]
    public sealed class EventChannelSO : ScriptableObject
    {
        public event Action OnRaised;

        public void Raise() => OnRaised?.Invoke();
    }
}
