using System;
using UnityEngine;

namespace DevLib.EventChannel
{
    [CreateAssetMenu(fileName = "String channel", menuName = "Lib/Event/String", order = 2)]
    public sealed class StringEventChannelSO : ScriptableObject
    {
        public event Action<string> OnRaised;

        public void Raise(string message) => OnRaised?.Invoke(message);
    }
}
