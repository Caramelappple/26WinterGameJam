using System;
using UnityEngine;

namespace DevLib.EventChannel
{
    [CreateAssetMenu(fileName = "Int channel", menuName = "Lib/Event/Int", order = 3)]
    public sealed class IntEventChannelSO : ScriptableObject
    {
        public event Action<int> OnRaised;

        public void Raise(int amount) => OnRaised?.Invoke(amount);
    }
}
